using System.Collections.Generic;
using UnityEngine;

namespace Diversity
{
    public class VoidGlow : UpdatableAndDeletable, IDrawable
    {
        private List<FSprite> VoidSprites = new();
        public RoomCamera.SpriteLeaser targetLeaser;
        public PhysicalObject targetObject;
        private RoomCamera rCam;
        private Color glowColor;
        private bool active;
        private bool fading;
        private float fadeSpeed;
        private float pulseSpeed = 1.5f;
        private float pulseAmplitude = 0.15f;
        public float alpha;
        private float targetAlpha;
        private float baseAlpha;
        public float radius;
        private float fadeLerpSpeed = 0.08f;
        private float currentPulsePhase;
        private float calculatedRadius;
        private bool useCalculatedSize = true;

        public VoidGlow(Room room, RoomCamera.SpriteLeaser sourceLeaser, Color color, float alpha = 0.8f)
        {
            base.room = room;
            targetLeaser = sourceLeaser;
            glowColor = color;
            this.alpha = alpha;
            this.baseAlpha = alpha;
            RegisterWithCameras();
        }

        public VoidGlow(Room room, PhysicalObject obj, Color color, float radius = 50f, float alpha = 0.4f)
        {
            base.room = room;
            targetObject = obj;
            glowColor = color;
            this.alpha = alpha;
            this.baseAlpha = alpha;
            this.radius = radius;

            CalculateSizeBasedOnCreature();
            RegisterWithCameras();
        }

        private void CalculateSizeBasedOnCreature()
        {
            if (targetObject == null) return;

            calculatedRadius = radius;

            if (targetObject is Creature creature)
            {
                float baseSize = 0f;
                int chunkCount = 0;

                foreach (var chunk in creature.bodyChunks)
                {
                    baseSize += chunk.rad;
                    chunkCount++;
                }

                if (chunkCount > 0)
                {
                    baseSize /= chunkCount;
                }

                float sizeMultiplier = 1f;

                if (creature.Template.type == CreatureTemplate.Type.Fly ||
                    creature.Template.type == CreatureTemplate.Type.Spider)
                {
                    sizeMultiplier = 0.5f;
                }
                else if (creature.Template.type == CreatureTemplate.Type.LanternMouse ||
                         creature.Template.type == CreatureTemplate.Type.Snail ||
                         creature.Template.type == CreatureTemplate.Type.Scavenger)
                {
                    sizeMultiplier = 1f;
                }
                else if (creature.Template.type == CreatureTemplate.Type.Vulture ||
                         creature.Template.type == CreatureTemplate.Type.KingVulture ||
                         creature.Template.type == CreatureTemplate.Type.RedLizard)
                {
                    sizeMultiplier = 2f;
                }
                else if (creature.Template.type == CreatureTemplate.Type.MirosBird ||
                         creature.Template.type == CreatureTemplate.Type.BrotherLongLegs ||
                         creature.Template.type == CreatureTemplate.Type.DaddyLongLegs)
                {
                    sizeMultiplier = 3f;
                }

                calculatedRadius = Mathf.Clamp(baseSize * sizeMultiplier * 8f, 20f, 400f);
            }
            else
            {
                calculatedRadius = radius;
            }
        }

        private void RegisterWithCameras()
        {
            if (room?.game?.cameras == null) return;
            foreach (var cam in room.game.cameras)
            {
                if (cam != null)
                {
                    var fakeLeaser = new RoomCamera.SpriteLeaser(this, cam);
                    cam.NewObjectInRoom(this);
                }
            }
        }

        public void InitiateSprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam)
        {
            this.rCam = rCam;
            sLeaser.sprites = new FSprite[2];

            sLeaser.sprites[0] = new FSprite("Futile_White")
            {
                shader = rCam.game.rainWorld.Shaders["FlatLight"],
                color = glowColor,
                alpha = 0f
            };
            sLeaser.sprites[1] = new FSprite("Futile_White")
            {
                shader = rCam.game.rainWorld.Shaders["FlatLightBehindTerrain"],
                color = glowColor,
                alpha = 0f
            };

            AddToContainer(sLeaser, rCam, null);
        }

        public void Activate()
        {
            active = true;
            fading = false;
            alpha = baseAlpha;
            targetAlpha = baseAlpha;
        }

        public void Deactivate()
        {
            active = false;
            StartFadeOut(0.015f);
        }

        public void StartFadeOut(float speed = 0.015f)
        {
            fading = true;
            fadeSpeed = speed;
            fadeLerpSpeed = speed * 2f;
            targetAlpha = 0f;
        }

        public override void Update(bool eu)
        {
            base.Update(eu);

            if (ShouldBeDestroyed())
            {
                StartFadeOut(0.015f);
                return;
            }

            currentPulsePhase += pulseSpeed * 0.1f;
            if (currentPulsePhase > Mathf.PI * 2f) currentPulsePhase -= Mathf.PI * 2f;

            if (active && targetObject != null && !fading)
            {
                UpdateActivityBasedOnDistance();
            }

            alpha = Mathf.Lerp(alpha, targetAlpha, fadeLerpSpeed);

            if (fading && alpha <= 0.01f)
            {
                Destroy();
            }
        }

        private void UpdateActivityBasedOnDistance()
        {
            float minDistance = float.MaxValue;
            Player closestPlayer = null;

            foreach (var player in room.game.Players)
            {
                if (player.realizedCreature is Player realizedPlayer && VoidSpace.IsVoided(realizedPlayer))
                {
                    float dist = Vector2.Distance(targetObject.firstChunk.pos, realizedPlayer.firstChunk.pos);
                    if (dist < minDistance)
                    {
                        minDistance = dist;
                        closestPlayer = realizedPlayer;
                    }
                }
            }

            if (closestPlayer != null && minDistance < 800f)
            {
                if (!active) Activate();
                float distanceFactor = 1f - Mathf.Pow(minDistance / 800f, 2f);
                targetAlpha = baseAlpha * distanceFactor;

                if (Time.frameCount % 45 == 0 && UnityEngine.Random.value < 0.3f)
                {
                    CreateAbsorptionEffect();
                }
            }
            else
            {
                if (active) StartFadeOut(0.02f);
            }
        }

        private void CreateAbsorptionEffect()
        {
            if (room == null || targetObject == null) return;

            Vector2 effectPos = targetObject.firstChunk.pos;
            var absorptionCircle = new EnhancedVoidSpawnAbsorptionCircle(effectPos, calculatedRadius * 0.3f, 10f, glowColor, glowColor, 2f);
            room.AddObject(absorptionCircle);
        }

        public void DrawSprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, float timeStacker, Vector2 camPos)
        {
            if (sLeaser.sprites == null || sLeaser.sprites.Length == 0) return;

            if (targetObject == null || fading || targetObject.slatedForDeletetion)
            {
                foreach (var spr in sLeaser.sprites)
                {
                    spr.alpha = Mathf.Lerp(spr.alpha, 0f, 0.1f);
                }
                return;
            }

            if (targetObject != null)
            {
                var chunk = targetObject.firstChunk ?? targetObject.bodyChunks[0];
                Vector2 pos = Vector2.Lerp(chunk.lastPos, chunk.pos, timeStacker);
                Vector2 drawPos = pos - camPos;

                float pulse = 1f + Mathf.Sin(currentPulsePhase) * pulseAmplitude;
                float currentAlpha = alpha * pulse;
                float currentRadius = useCalculatedSize ? calculatedRadius : radius;

                var flatSprite = sLeaser.sprites[0];
                flatSprite.x = drawPos.x;
                flatSprite.y = drawPos.y;
                flatSprite.alpha = Mathf.Lerp(flatSprite.alpha, currentAlpha, 0.1f);
                flatSprite.scale = currentRadius / 8f;
                flatSprite.color = glowColor;

                var nonFlatSprite = sLeaser.sprites[1];
                nonFlatSprite.x = drawPos.x;
                nonFlatSprite.y = drawPos.y;
                nonFlatSprite.alpha = Mathf.Lerp(nonFlatSprite.alpha, currentAlpha * 0.7f, 0.1f);
                nonFlatSprite.scale = (currentRadius * 2f) / 8f;
                nonFlatSprite.color = glowColor;
            }
        }

        public void ApplyPalette(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, RoomPalette palette) { }

        public void AddToContainer(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, FContainer container)
        {
            container ??= rCam.ReturnFContainer("GrabShaders");

            foreach (var s in sLeaser.sprites)
            {
                s.RemoveFromContainer();
                container.AddChild(s);
            }
        }

        public override void Destroy()
        {
            foreach (var sprite in VoidSprites)
            {
                if (sprite != null)
                {
                    sprite.isVisible = false;
                    sprite.alpha = 0f;
                    sprite.RemoveFromContainer();
                }
            }
            VoidSprites.Clear();
            targetLeaser = null;
            targetObject = null;
            rCam = null;
            base.Destroy();
        }

        private bool ShouldBeDestroyed()
        {
            if (targetObject == null) return true;
            if (targetObject.slatedForDeletetion) return true;
            if (targetObject.room == null || targetObject.room != room) return true;
            if (targetObject is VoidSpawn || targetObject is VoidSpawnMinion) return true;
            if (targetObject is Player player && !VoidSpace.IsVoided(player)) return true;
            return false;
        }
    }
}