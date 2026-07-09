using Noise;
using RWCustom;
using UnityEngine;
using Color = UnityEngine.Color;
using Vector2 = UnityEngine.Vector2;

namespace Diversity
{
    public class Rose : PhysicalObject, IDrawable
    {
        private class ThreadPart
        {
            public Rose owner;
            public Vector2 pos;
            public Vector2 lastPos;
            public Vector2 vel;
            public float rad;
            private SharedPhysics.TerrainCollisionData scratchTerrainCollisionData;

            public ThreadPart(Rose owner)
            {
                this.owner = owner;
                pos = owner.firstChunk.pos;
                lastPos = owner.firstChunk.pos;
                vel *= 0f;
                rad = 1f;
                scratchTerrainCollisionData = new SharedPhysics.TerrainCollisionData();
            }

            public void Update()
            {
                lastPos = pos;
                pos += vel;
                vel *= 0.9f;
                vel.y -= 0.1f;

                if (owner.room != null)
                {
                    SharedPhysics.TerrainCollisionData cd = scratchTerrainCollisionData.Set(pos, lastPos, vel, rad, new IntVector2(0, 0), false);
                    cd = SharedPhysics.VerticalCollision(owner.room, cd);
                    cd = SharedPhysics.HorizontalCollision(owner.room, cd);
                    pos = cd.pos;
                    vel = cd.vel;
                }
            }
        }
        private class SimpleBodyPart
        {
            public Vector2 pos;
            public Vector2 lastPos;
            public Vector2 vel;
            public float rad;
            public float mass;

            public SimpleBodyPart(Vector2 startPos, float radius, float bodyMass)
            {
                pos = startPos;
                lastPos = startPos;
                vel = Vector2.zero;
                rad = radius;
                mass = bodyMass;
            }

            public void Update()
            {
                lastPos = pos;
                pos += vel;
                vel *= 0.9f;
            }

            public void ConnectToPoint(Vector2 pnt, float connectionRad, bool push, float elasticMovement, Vector2 hostVel, float hostWeight, float deatachResistance)
            {
                Vector2 direction = pnt - pos;
                float distance = direction.magnitude;

                if (distance > connectionRad)
                {
                    Vector2 correction = direction.normalized * (distance - connectionRad);
                    pos += correction * elasticMovement;
                    vel += correction * elasticMovement;
                }
            }
        }

        private float size;
        private Vector2 lookPoint;
        private Vector2 lookDir;
        private int totalSprites;
        private ThreadPart[][] threads;
        private int threadCount = 6;
        private int segmentsPerThread = 4;
        private SimpleBodyPart[] mandibles;
        private int mandibleCount = 4;
        private float flinch;
        private int closeCounter;
        private int hideCounter;
        private float[] mandibleTargetAngles;
        private float[] mandibleCurrentAngles;
        private SimpleBodyPart[] flyLures;
        private int flyLureCount = 3;
        private float[] lureOscillations;
        private int soundCounter;

        public Rose(AbstractPhysicalObject abstractPhysicalObject) : base(abstractPhysicalObject)
        {
            base.bodyChunks = new BodyChunk[1];
            base.bodyChunks[0] = new BodyChunk(this, 0, new Vector2(0f, 0f), 8f, 0.2f);
            bodyChunkConnections = new BodyChunkConnection[0];
            base.gravity = 0f;
            collisionLayer = 0;
            canBeHitByWeapons = true;

            UnityEngine.Random.State state = UnityEngine.Random.state;
            UnityEngine.Random.InitState(abstractPhysicalObject.ID.RandomSeed);

            size = UnityEngine.Random.Range(0.85f, 1.25f);

            mandibles = new SimpleBodyPart[mandibleCount];
            mandibleTargetAngles = new float[mandibleCount];
            mandibleCurrentAngles = new float[mandibleCount];
            for (int i = 0; i < mandibleCount; i++)
            {
                mandibles[i] = new SimpleBodyPart(Vector2.zero, 2f, 0.5f);
                mandibleTargetAngles[i] = 360f * (i / (float)mandibleCount);
                mandibleCurrentAngles[i] = mandibleTargetAngles[i];
            }

            threads = new ThreadPart[threadCount][];
            for (int i = 0; i < threadCount; i++)
            {
                threads[i] = new ThreadPart[segmentsPerThread];
                for (int j = 0; j < segmentsPerThread; j++)
                {
                    threads[i][j] = new ThreadPart(this);
                    threads[i][j].rad = Mathf.Lerp(1.5f, 0.5f, j / (float)(segmentsPerThread - 1));
                }
            }

            flyLures = new SimpleBodyPart[flyLureCount];
            lureOscillations = new float[flyLureCount];
            for (int i = 0; i < flyLureCount; i++)
            {
                flyLures[i] = new SimpleBodyPart(Vector2.zero, 1f, 0.3f);
                lureOscillations[i] = UnityEngine.Random.value * 100f;
            }

            UnityEngine.Random.state = state;
            totalSprites = 1 + (mandibleCount * 2) + (threadCount * segmentsPerThread) + (flyLureCount * 2);
        }

        public override void PlaceInRoom(Room placeRoom)
        {
            base.PlaceInRoom(placeRoom);
            base.firstChunk.HardSetPosition(placeRoom.MiddleOfTile(abstractPhysicalObject.pos));
            lookPoint = base.firstChunk.pos;
            ResetParts();
        }

        private void ResetParts()
        {
            for (int i = 0; i < threadCount; i++)
            {
                float angle = 360f * (i / (float)threadCount);
                Vector2 baseDir = Custom.DegToVec(angle);

                for (int j = 0; j < segmentsPerThread; j++)
                {
                    float segmentLength = 15f + j * 8f;
                    threads[i][j].pos = base.firstChunk.pos + baseDir * segmentLength;
                    threads[i][j].lastPos = threads[i][j].pos;
                    threads[i][j].vel *= 0f;
                }
            }

            for (int i = 0; i < flyLureCount; i++)
            {
                float angle = 360f * (i / (float)flyLureCount) + 45f;
                Vector2 targetPos = base.firstChunk.pos + Custom.DegToVec(angle) * 12f * size;
                flyLures[i].pos = targetPos;
                flyLures[i].lastPos = targetPos;
                flyLures[i].vel *= 0f;
            }
        }

        public override void Update(bool eu)
        {
            base.firstChunk.pos = room.MiddleOfTile(abstractPhysicalObject.pos.Tile);
            base.firstChunk.vel *= 0f;
            base.Update(eu);

            PhysicalObject detectedObject = null;
            float closestDist = 200f;
            closeCounter = Mathf.Max(closeCounter - 1, 0);
            hideCounter = Mathf.Max(hideCounter - 1, 0);
            flinch = Mathf.Max(flinch - 0.5f, 0f);

            bool hasCloseCreature = false;
            bool hasInsect = false;

            if (room.abstractRoom.entities != null)
            {
                foreach (var entity in room.abstractRoom.entities)
                {
                    if (entity is AbstractCreature abstractCreature && abstractCreature.realizedCreature != null &&
                        !abstractCreature.realizedCreature.inShortcut &&
                        room.VisualContact(base.firstChunk.pos, abstractCreature.realizedCreature.firstChunk.pos))
                    {
                        float dist = Vector2.Distance(base.firstChunk.pos, abstractCreature.realizedCreature.firstChunk.pos);

                        if (dist < 300f) hasCloseCreature = true;

                        if (dist < closestDist)
                        {
                            detectedObject = abstractCreature.realizedCreature;
                            closestDist = dist;
                        }
                    }
                    else if (entity is AbstractPhysicalObject abstractPhysObj && abstractPhysObj.realizedObject != null &&
                             abstractPhysObj.realizedObject is Weapon weapon && weapon.mode == Weapon.Mode.Thrown)
                    {
                        float dist = Vector2.Distance(base.firstChunk.pos, weapon.firstChunk.pos);
                        if (dist < closestDist / 2f)
                        {
                            detectedObject = weapon;
                            closestDist = dist;
                        }
                    }
                }
            }

            soundCounter--;
            if (soundCounter <= 0 && (!hasCloseCreature || hasInsect) && UnityEngine.Random.value < 0.02f)
            {
                room.PlaySound(SoundID.Fly_Lure_Ruffled_By_Fly, base.firstChunk, false, 0.7f, 1.2f);
                room.InGameNoise(new InGameNoise(base.firstChunk.pos, 100f, this, 0.5f));
                soundCounter = UnityEngine.Random.Range(40, 120);
            }

            if (detectedObject != null)
            {
                lookPoint = detectedObject.firstChunk.pos;
                bool objectIsClose = closestDist < 100f;
                closeCounter = UnityEngine.Random.Range(15, 30);

                if (objectIsClose && detectedObject is Weapon weapon && weapon.mode == Weapon.Mode.Thrown)
                {
                    flinch = UnityEngine.Random.Range(30, 60);
                }
            }

            for (int i = 0; i < mandibleCount; i++)
            {
                mandibles[i].Update();

                float baseAngle = 360f * (i / (float)mandibleCount);
                float flinchEffect = 0f;

                if (flinch > 0f)
                {
                    flinchEffect = Mathf.Sin(flinch * 0.5f + i) * 20f;
                }
                else if (closeCounter > 0)
                {
                    float lookAngle = Custom.VecToDeg(lookDir);
                    float angleDiff = Mathf.DeltaAngle(baseAngle, lookAngle);
                    flinchEffect = Mathf.Clamp(angleDiff * 0.5f, -30f, 30f);
                }

                mandibleTargetAngles[i] = baseAngle + flinchEffect;
                mandibleCurrentAngles[i] = Mathf.Lerp(mandibleCurrentAngles[i], mandibleTargetAngles[i], 0.2f);
                Vector2 targetPos = base.bodyChunks[0].pos + Custom.DegToVec(mandibleCurrentAngles[i]) * 18f * size;
                mandibles[i].ConnectToPoint(targetPos, 12f, false, 0.3f, base.bodyChunks[0].vel, 0.5f, 0.1f);
            }

            for (int i = 0; i < threadCount; i++)
            {
                Vector2 baseDir = Custom.DegToVec(360f * (i / (float)threadCount));

                for (int j = 0; j < segmentsPerThread; j++)
                {
                    threads[i][j].Update();

                    float segmentLength = 15f + j * 8f;
                    Vector2 targetPos = base.firstChunk.pos + baseDir * segmentLength;

                    if (flinch > 0f)
                    {
                        float effectStrength = flinch / 60f;
                        float flinchStrength = Mathf.Pow(1f - (j / (float)(segmentsPerThread - 1)), 2f);
                        Vector2 effectDir = Custom.RNV() * UnityEngine.Random.value;
                        targetPos += effectDir * flinchStrength * 8f * effectStrength;
                    }

                    Vector2 toTarget = targetPos - threads[i][j].pos;
                    threads[i][j].vel += toTarget * 0.1f;

                    if (j > 0)
                    {
                        Vector2 toPrev = threads[i][j - 1].pos - threads[i][j].pos;
                        float desiredDist = 8f;
                        if (toPrev.magnitude > desiredDist)
                        {
                            Vector2 correction = toPrev.normalized * (toPrev.magnitude - desiredDist) * 0.5f;
                            threads[i][j].vel += correction;
                            threads[i][j - 1].vel -= correction;
                        }
                    }
                }
            }

            for (int i = 0; i < flyLureCount; i++)
            {
                flyLures[i].Update();
                lureOscillations[i] += 0.1f;

                float baseAngle = 360f * (i / (float)flyLureCount) + 45f;
                float oscillation = Mathf.Sin(lureOscillations[i]) * 3f;
                float currentAngle = baseAngle + oscillation;

                Vector2 targetPos = base.bodyChunks[0].pos + Custom.DegToVec(currentAngle) * 10f * size;
                flyLures[i].ConnectToPoint(targetPos, 8f, false, 0.2f, base.bodyChunks[0].vel, 0.3f, 0.05f);
            }

            lookDir = Vector2.Lerp(lookDir, Custom.DirVec(base.firstChunk.pos, lookPoint), 0.1f);
        }

        public override void HitByWeapon(Weapon weapon)
        {
            base.HitByWeapon(weapon);
            flinch = 120f;

            for (int i = 0; i < threadCount; i++)
            {
                for (int j = 0; j < segmentsPerThread; j++)
                {
                    threads[i][j].vel += Custom.RNV() * UnityEngine.Random.value * 10f;
                }
            }
            room.PlaySound(SoundID.Fly_Lure_Ruffled_By_Fly, base.firstChunk, false, 1f, 1.5f);
            room.InGameNoise(new InGameNoise(base.firstChunk.pos, 300f, this, 0.75f));
        }

        // Da freaking Kraken
        public void InitiateSprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam)
        {
            sLeaser.sprites = new FSprite[totalSprites];

            // Основное тело - простой спрайт как в рабочей версии
            sLeaser.sprites[0] = new FSprite("Circle20");
            sLeaser.sprites[0].scale = size * 0.8f;

            // Мандибулы
            for (int i = 0; i < mandibleCount; i++)
            {
                int baseIndex = 1 + i * 2;
                sLeaser.sprites[baseIndex] = new FSprite("SpiderLeg0A");
                sLeaser.sprites[baseIndex + 1] = new CustomFSprite("SpiderLeg0B");
            }

            // Нити
            int threadStartIndex = 1 + mandibleCount * 2;
            for (int i = 0; i < threadCount; i++)
            {
                for (int j = 0; j < segmentsPerThread; j++)
                {
                    int spriteIndex = threadStartIndex + i * segmentsPerThread + j;
                    sLeaser.sprites[spriteIndex] = new FSprite("LizardScaleA1");
                    sLeaser.sprites[spriteIndex].anchorY = 0f;
                }
            }

            // Приманки
            int lureStartIndex = threadStartIndex + threadCount * segmentsPerThread;
            for (int i = 0; i < flyLureCount; i++)
            {
                int baseIndex = lureStartIndex + i * 2;
                sLeaser.sprites[baseIndex] = new FSprite("Circle20");
                sLeaser.sprites[baseIndex].scale = 0.4f;
                sLeaser.sprites[baseIndex + 1] = new FSprite("Circle20");
                sLeaser.sprites[baseIndex + 1].scale = 0.2f;
            }

            AddToContainer(sLeaser, rCam, null);
        }

        public void DrawSprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, float timeStacker, Vector2 camPos)
        {
            if (base.slatedForDeletetion || sLeaser.sprites == null)
            {
                sLeaser.CleanSpritesAndRemove();
                return;
            }

            Vector2 bodyPos = Vector2.Lerp(base.bodyChunks[0].lastPos, base.bodyChunks[0].pos, timeStacker);
            RoomPalette palette = rCam.currentPalette;

            // Тело - простой спрайт
            sLeaser.sprites[0].x = bodyPos.x - camPos.x;
            sLeaser.sprites[0].y = bodyPos.y - camPos.y;
            sLeaser.sprites[0].color = Color.Lerp(new Color(0.3f, 0.2f, 0.1f), palette.blackColor, 0.4f);

            // Мандибулы - простой подход как в рабочей версии
            for (int i = 0; i < mandibleCount; i++)
            {
                if (mandibles[i] == null) continue;
                int baseIndex = 1 + i * 2;
                Vector2 mandiblePos = Vector2.Lerp(mandibles[i].lastPos, mandibles[i].pos, timeStacker);

                // Основание мандибулы
                sLeaser.sprites[baseIndex].x = bodyPos.x - camPos.x;
                sLeaser.sprites[baseIndex].y = bodyPos.y - camPos.y;
                sLeaser.sprites[baseIndex].rotation = Custom.AimFromOneVectorToAnother(bodyPos, mandiblePos);
                sLeaser.sprites[baseIndex].scaleY = Vector2.Distance(bodyPos, mandiblePos) / sLeaser.sprites[baseIndex].element.sourcePixelSize.y;
                sLeaser.sprites[baseIndex].anchorY = 0f;
                sLeaser.sprites[baseIndex].color = palette.blackColor;

                // Кончик мандибулы
                sLeaser.sprites[baseIndex + 1].x = mandiblePos.x - camPos.x;
                sLeaser.sprites[baseIndex + 1].y = mandiblePos.y - camPos.y;
                sLeaser.sprites[baseIndex + 1].color = palette.blackColor;
            }

            // Нити - правильное направление
            int threadStartIndex = 1 + mandibleCount * 2;
            for (int i = 0; i < threadCount; i++)
            {
                Vector2 currentSegmentPos = bodyPos; // Начинаем от тела

                for (int j = 0; j < segmentsPerThread; j++)
                {
                    if (threads[i] == null || threads[i][j] == null) continue;
                    int spriteIndex = threadStartIndex + i * segmentsPerThread + j;
                    if (sLeaser.sprites[spriteIndex] == null) continue;

                    Vector2 segmentPos = Vector2.Lerp(threads[i][j].lastPos, threads[i][j].pos, timeStacker);

                    sLeaser.sprites[spriteIndex].x = currentSegmentPos.x - camPos.x;
                    sLeaser.sprites[spriteIndex].y = currentSegmentPos.y - camPos.y;
                    sLeaser.sprites[spriteIndex].rotation = Custom.AimFromOneVectorToAnother(currentSegmentPos, segmentPos);
                    sLeaser.sprites[spriteIndex].scaleY = Vector2.Distance(currentSegmentPos, segmentPos) / sLeaser.sprites[spriteIndex].element.sourcePixelSize.y;
                    sLeaser.sprites[spriteIndex].color = Color.Lerp(new Color(0.1f, 0.3f, 0.1f), palette.blackColor, 0.3f);

                    currentSegmentPos = segmentPos; // Переходим к следующему сегменту
                }
            }

            // Приманки
            int lureStartIndex = threadStartIndex + threadCount * segmentsPerThread;
            for (int i = 0; i < flyLureCount; i++)
            {
                int baseIndex = lureStartIndex + i * 2;
                Vector2 lurePos = Vector2.Lerp(flyLures[i].lastPos, flyLures[i].pos, timeStacker);

                sLeaser.sprites[baseIndex].x = lurePos.x - camPos.x;
                sLeaser.sprites[baseIndex].y = lurePos.y - camPos.y;
                sLeaser.sprites[baseIndex].color = Color.Lerp(new Color(0.7f, 0.1f, 0f), palette.fogColor, 0.3f);

                sLeaser.sprites[baseIndex + 1].x = lurePos.x - camPos.x;
                sLeaser.sprites[baseIndex + 1].y = lurePos.y - camPos.y;
                sLeaser.sprites[baseIndex + 1].color = Color.Lerp(new Color(0.9f, 0.2f, 1f), palette.blackColor, 0.5f);
            }
        }

        // Da mfking flower
        //public void InitiateSprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam)
        //{
        //    sLeaser.sprites = new FSprite[totalSprites];

        //    if (sLeaser.sprites == null || sLeaser.sprites.Length != totalSprites)
        //    {
        //        Plugin.Logger?.LogError("Sprite array initialization failed!");
        //        return;
        //    }

        //    sLeaser.sprites[0] = TriangleMesh.MakeLongMesh(7, pointyTip: false, customColor: false);
        //    if (sLeaser.sprites[0] == null)
        //    {
        //        Plugin.Logger?.LogError("Failed to create TriangleMesh for body!");
        //        return;
        //    }

        //    sLeaser.sprites[0].shader = rCam.game.rainWorld.Shaders["JaggedSquare"];
        //    sLeaser.sprites[0].alpha = 0.85f;
        //    sLeaser.sprites[0].scale = 1170f;

        //    for (int i = 0; i < mandibleCount; i++)
        //    {
        //        int baseIndex = 1 + i * 2;
        //        sLeaser.sprites[baseIndex] = new FSprite("SpiderLeg0A");
        //        sLeaser.sprites[baseIndex].scale = 2f;
        //        sLeaser.sprites[baseIndex + 1] = new CustomFSprite("SpiderLeg0B");
        //        sLeaser.sprites[baseIndex + 1].scale = 2f;

        //        if (sLeaser.sprites[baseIndex] == null || sLeaser.sprites[baseIndex + 1] == null)
        //        {
        //            Plugin.Logger?.LogError($"Failed to create mandible sprites for index {i}");
        //        }
        //    }

        //    int threadStartIndex = 1 + mandibleCount * 2;
        //    for (int i = 0; i < threadCount; i++)
        //    {
        //        for (int j = 0; j < segmentsPerThread; j++)
        //        {
        //            int spriteIndex = threadStartIndex + i * segmentsPerThread + j;
        //            sLeaser.sprites[spriteIndex] = new FSprite("LizardScaleA1");
        //            sLeaser.sprites[spriteIndex].scale = 4f;
        //        }
        //    }

        //    int lureStartIndex = threadStartIndex + threadCount * segmentsPerThread;
        //    for (int i = 0; i < flyLureCount; i++)
        //    {
        //        int baseIndex = lureStartIndex + i * 2;
        //        sLeaser.sprites[baseIndex] = new FSprite("Circle20");
        //        sLeaser.sprites[baseIndex].scale = 0.4f;
        //        sLeaser.sprites[baseIndex + 1] = new FSprite("Circle20");
        //        sLeaser.sprites[baseIndex + 1].scale = 0.2f;
        //    }

        //    AddToContainer(sLeaser, rCam, null);
        //}

        //public void DrawSprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, float timeStacker, Vector2 camPos)
        //{
        //    if (base.slatedForDeletetion || sLeaser.sprites == null)
        //    {
        //        sLeaser.CleanSpritesAndRemove();
        //        return;
        //    }

        //    Vector2 bodyPos = Vector2.Lerp(base.bodyChunks[0].lastPos, base.bodyChunks[0].pos, timeStacker);
        //    RoomPalette palette = rCam.currentPalette;

        //    sLeaser.sprites[0].x = bodyPos.x - camPos.x;
        //    sLeaser.sprites[0].y = bodyPos.y - camPos.y;
        //    sLeaser.sprites[0].color = Color.Lerp(new Color(0.3f, 0.2f, 0.1f), palette.blackColor, 0.4f);

        //    for (int i = 0; i < mandibleCount; i++)
        //    {
        //        if (mandibles[i] == null) continue;
        //        int baseIndex = 1 + i * 2;
        //        Vector2 mandiblePos = Vector2.Lerp(mandibles[i].lastPos, mandibles[i].pos, timeStacker);

        //        sLeaser.sprites[baseIndex].x = bodyPos.x - camPos.x;
        //        sLeaser.sprites[baseIndex].y = bodyPos.y - camPos.y;
        //        sLeaser.sprites[baseIndex].rotation = Custom.AimFromOneVectorToAnother(bodyPos, mandiblePos);
        //        sLeaser.sprites[baseIndex].color = Color.Lerp(new Color(0.3f, 0.2f, 0.1f), palette.blackColor, 0.4f);
        //        sLeaser.sprites[baseIndex + 1].x = mandiblePos.x - camPos.x;
        //        sLeaser.sprites[baseIndex + 1].y = mandiblePos.y - camPos.y;
        //        sLeaser.sprites[baseIndex + 1].color = Color.Lerp(new Color(0.3f, 0.2f, 0.1f), palette.blackColor, 0.4f);
        //    }

        //    int threadStartIndex = 1 + mandibleCount * 2;
        //    for (int i = 0; i < threadCount; i++)
        //    {
        //        Vector2 currentSegmentPos = bodyPos;
        //        for (int j = 0; j < segmentsPerThread; j++)
        //        {
        //            if (threads[i] == null || threads[i][j] == null) continue;
        //            int spriteIndex = threadStartIndex + i * segmentsPerThread + j;
        //            Vector2 segmentPos = Vector2.Lerp(threads[i][j].lastPos, threads[i][j].pos, timeStacker);

        //            sLeaser.sprites[spriteIndex].x = currentSegmentPos.x - camPos.x;
        //            sLeaser.sprites[spriteIndex].y = currentSegmentPos.y - camPos.y;
        //            sLeaser.sprites[spriteIndex].rotation = Custom.AimFromOneVectorToAnother(currentSegmentPos, segmentPos);
        //            sLeaser.sprites[spriteIndex].color = Color.Lerp(new Color(0.1f, 0.3f, 0.1f), palette.blackColor, 0.3f);

        //            currentSegmentPos = segmentPos;
        //        }
        //    }

        //    int lureStartIndex = threadStartIndex + threadCount * segmentsPerThread;
        //    for (int i = 0; i < flyLureCount; i++)
        //    {
        //        int baseIndex = lureStartIndex + i * 2;
        //        Vector2 lurePos = Vector2.Lerp(flyLures[i].lastPos, flyLures[i].pos, timeStacker);

        //        sLeaser.sprites[baseIndex].x = lurePos.x - camPos.x;
        //        sLeaser.sprites[baseIndex].y = lurePos.y - camPos.y;
        //        sLeaser.sprites[baseIndex].color = Color.Lerp(new Color(0.7f, 0.1f, 0f), palette.fogColor, 0.3f);

        //        sLeaser.sprites[baseIndex + 1].x = lurePos.x - camPos.x;
        //        sLeaser.sprites[baseIndex + 1].y = lurePos.y - camPos.y;
        //        sLeaser.sprites[baseIndex + 1].color = Color.Lerp(new Color(0.9f, 0.2f, 1f), palette.blackColor, 0.5f);
        //    }
        //}

        public void ApplyPalette(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, RoomPalette palette)
        {
        }

        public void AddToContainer(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, FContainer newContatiner)
        {
            if (newContatiner == null)
            {
                newContatiner = rCam.ReturnFContainer("Background");
            }

            for (int i = 0; i < sLeaser.sprites.Length; i++)
            {
                newContatiner.AddChild(sLeaser.sprites[i]);
            }
        }
    }
}