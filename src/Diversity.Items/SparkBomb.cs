using BepInEx.Logging;
using MoreSlugcats;
using Noise;
using RWCustom;
using System.Collections.Generic;
using UnityEngine;
using static Creature;

namespace Diversity
{
    public class SparkBomb : FlareBomb
    {
        public SparkBomb(AbstractPhysicalObject a, World world) : base(a, world)
        {
            color = Color.Lerp(new Color(1f, 1f, 1f), Custom.hexToColor("6E1E2B"), 0.25f);
        }
        public BodyChunk stuckInChunk => stuckInObject.bodyChunks[stuckInChunkIndex];
        public PhysicalObject stuckInObject;
        private int stuckInChunkIndex;
        public Vector2? stuckInWall;
        private InsectCoordinator smallInsects;

		public override void PlaceInRoom(Room placeRoom)
		{
			base.PlaceInRoom(placeRoom);
			base.firstChunk.HardSetPosition(placeRoom.MiddleOfTile(abstractPhysicalObject.pos));
		}

		public override bool HitSomething(SharedPhysics.CollisionResult result, bool eu)
        {
            var type = CollisionHelper.GetCollisionType(result);

            switch (type)
            {
                case SimpleCollisionType.Creature:
                    if (result.obj is Creature creature && !creature.dead
                        && creature.abstractCreature.creatureTemplate.type != CreatureTemplate.Type.Slugcat
                        && creature.abstractCreature.creatureTemplate.type != MoreSlugcatsEnums.CreatureTemplateType.SlugNPC)
                    {
                        creature.Stun(360);
                        if (creature is not BigEel && !CheckElectricCreature(creature))
                        {
                            creature.Violence(firstChunk, Custom.DirVec(firstChunk.pos, creature.firstChunk.pos) * 5f, creature.firstChunk, null, Creature.DamageType.Electric, 1f, 10f);
                            room.AddObject(new CreatureSpasmer(creature, false, creature.stun));
                        }

                        stuckInObject = creature;
                        stuckInChunkIndex = result.chunk.index;
                        ChangeMode(Mode.StuckInCreature);

                        firstChunk.vel = Vector2.zero;
                        firstChunk.pos = result.chunk.pos;
                        firstChunk.MoveWithOtherObject(eu, result.chunk, Vector2.zero);
                        return true;
                    }
                    break;

                case SimpleCollisionType.Terrain:
                    stuckInWall = firstChunk.pos;
                    ChangeMode(Mode.StuckInWall);

                    firstChunk.vel = Vector2.zero;
                    firstChunk.pos = room.MiddleOfTile(firstChunk.pos);
                    return true;
            }

            return base.HitSomething(result, eu);
        }

        public bool CheckElectricCreature(Creature otherObject)
        {
            if (otherObject is not Centipede && otherObject is not BigJellyFish) return otherObject is Inspector;
            return true;
        }

        public override void ChangeMode(Mode newMode)
        {
            if (newMode == mode) return;
            if (mode == Mode.StuckInCreature) stuckInObject = null;
            if (newMode == Mode.StuckInWall) stuckInWall = room.MiddleOfTile(stuckInWall.Value);
            if (newMode != Mode.StuckInWall && newMode != Mode.StuckInCreature) stuckInWall = null;
            mode = newMode;
        }

        public override void TerrainImpact(int chunk, IntVector2 direction, float speed, bool firstContact)
        {
            base.TerrainImpact(chunk, direction, speed, firstContact);
            if (!firstContact || mode != Mode.Free || grabbedBy.Count != 0) return;

            stuckInWall = firstChunk.pos;
            ChangeMode(Mode.StuckInWall);
        }

        public void Tossed(Creature tosser)
        {
            thrownBy = tosser;
            if (mode == Mode.Free) return;
            ChangeMode(Mode.Free);
        }

		private void ElectricExplosion()
		{
			Vector2 pos = firstChunk.pos;
			room.PlaySound(SoundID.Zapper_Zap, firstChunk, false, 1f, 1f + Random.value * 0.5f);
			room.PlaySound(SoundID.Firecracker_Bang, firstChunk);
			room.InGameNoise(new InGameNoise(pos, 800f, this, 1f));

			AbstractCreature thrower = thrownBy?.abstractCreature;

			room.AddObject(new Explosion(room, this, pos, 5, 200f, 0f, 5f, 0.1f, 0.5f, thrownBy, 0.5f, 0f, 0f));
			room.AddObject(new ShockWave(pos, 200f, 0.08f, 6));
			room.AddObject(new Explosion.ExplosionLight(pos, 400f, 1.3f, 6, new Color(0.7f, 1f, 1f)));

			for (int i = 0; i < 25; i++)
			{
				Vector2 dir = Custom.RNV();
				room.AddObject(new Spark(pos + dir * Random.value * 20f, dir * Mathf.Lerp(4f, 18f, Random.value), Color.cyan, null, 6, 30));
			}

			List<Weapon> listWeapon = new List<Weapon>();
			List<UpdatableAndDeletable> updateList = room.updateList;
			Vector2 pos2 = firstChunk.pos;

			if (room.physicalObjects != null)
			{
				foreach (var objects in room.physicalObjects)
				{
					if (objects == null) continue;
					foreach (var obj in objects)
					{
						if (obj is Weapon weapon) if (Custom.Dist(pos2, firstChunk.pos) < 300f) listWeapon.Add(weapon);
						if (obj is Creature creature && !creature.dead)
						{
							if (creature.firstChunk == null) continue;

							float dist = Vector2.Distance(pos2, creature.firstChunk.pos);
							float factor = Mathf.InverseLerp(200f, 20f, dist);
							float dmg = Mathf.Lerp(0.5f, 2f, factor);
							int stun = Mathf.RoundToInt(Mathf.Lerp(120f, 420f, factor));
							float pushForce = Mathf.Lerp(10f, 30f, factor);
							bool visualCheck = dist < 150f || (thrower != null && room.VisualContact(thrower.pos, creature.abstractCreature.pos));

							if (dist < 250f && visualCheck)
							{
								if (!(Custom.Dist(pos2, creature.firstChunk.pos) < 200f) || (!(Custom.Dist(pos2, creature.firstChunk.pos) < 60f) &&
									 !room.VisualContact(firstChunk.pos, creature.firstChunk.pos)))
									continue;

								creature.Violence(firstChunk, firstChunk.vel, creature.firstChunk, null, Creature.DamageType.Electric, dmg, 0f);
								creature.Stun(stun);

								if (thrownBy != null)
								{
									room.socialEventRecognizer.WeaponAttack(null, thrownBy, creature, true);
									creature.SetKillTag(thrower);
								}

								creature.firstChunk.vel += (creature.firstChunk.pos - pos2).normalized * pushForce;

								if (creature is Scavenger) (creature as Scavenger).HeavyStun(stun);
							}
						}
					}
				}
			}

			if (updateList != null)
			{
				foreach (var upd in updateList)
				{
					if (upd == null) continue;

					if (upd is SporePlant spore)
					{
						spore.PuffBallSpores(pos2, 150f);
					}
					else if (upd is SporePlant.AttachedBee bee)
					{
						if (bee.firstChunk != null && Custom.DistLess(pos2, bee.firstChunk.pos, 300f))
							bee.life -= 5f;
					}
					else if (upd is SporePlant.Bee normalBee)
					{
						if (Custom.DistLess(pos2, normalBee.pos, 300f))
							normalBee.lifeTime = 0.05f;
					}
					else if (upd is CosmeticInsect insect)
					{
						if (Custom.DistLess(pos2, insect.pos, 300f))
							insect.alive = false;
					}
				}
			}

			if (smallInsects != null && smallInsects.allInsects != null)
			{
				for (int n = 0; n < smallInsects.allInsects.Count; n++)
				{
					if (smallInsects.allInsects[n] != null &&
						Custom.DistLess(pos2, smallInsects.allInsects[n].pos, 300f))
					{
						smallInsects.allInsects[n].alive = false;
					}
				}
			}

			if (ModManager.Watcher && updateList != null)
			{
				foreach (var upd in updateList)
				{
					if (upd is LocustSystem locust)
					{
						locust.KillInRadius(pos2, 300f);
						locust.AddAvoidancePoint(pos2, 400f, 280);
					}
				}
			}

			foreach (Weapon weapon in listWeapon)
			{
				ChangeMode(Mode.Thrown);
				firstChunk.vel = Custom.DegToVec(Custom.AimFromOneVectorToAnother(pos2, firstChunk.pos)) * 20f;
				SetRandomSpin();

				switch (weapon)
				{
					case ScavengerBomb bomb:
						bomb.Explode(null);
						break;
					case ExplosiveSpear spear:
						if (!spear.exploded) spear.Explode();
						break;
					case FlareBomb flare:
						flare.StartBurn();
						break;
					case PuffBall puff:
						puff.Explode();
						break;
					case FirecrackerPlant fire:
						fire.Ignite();
						break;
					case SingularityBomb singly:
						singly.ignited = true;
						singly.activateSingularity = true;
						break;
				}
			}

			room.AddObject(new SparkBombAfterglow(room, pos, 600));
		}

		public override void Update(bool eu)
        {
            base.Update(eu);

            if (burning > 1f)
            {
                ElectricExplosion();
                Destroy();
                return;
            }

            if (mode == Mode.StuckInCreature && stuckInObject != null)
            {
                firstChunk.vel = stuckInObject.bodyChunks[stuckInChunkIndex].vel;
                firstChunk.MoveWithOtherObject(eu, stuckInObject.bodyChunks[stuckInChunkIndex], Vector2.zero);

                if (stuckInObject.slatedForDeletetion) ChangeMode(Mode.Free);
            }
            else if (mode == Mode.StuckInWall && stuckInWall.HasValue)
            {
                firstChunk.pos = stuckInWall.Value;
                firstChunk.vel *= 0f;
            }

            if (burning > 0f)
            {
                burning += 1f / 60f;
                lastFlickerDir = flickerDir;
                flickerDir = Custom.DegToVec(Random.value * 360f) * 50f * LightIntensity;
                lastFlashAlpha = flashAplha;
                flashAplha = Mathf.Pow(Random.value, 0.3f) * LightIntensity;
                lastFlashRad = flashRad;
                flashRad = Mathf.Pow(Random.value, 0.3f) * LightIntensity * 200f * 16f;

                for (int i = 0; i < room.abstractRoom.creatures.Count; i++)
                {
                    var acr = room.abstractRoom.creatures[i];
                    if (acr.realizedCreature == null) continue;
                    if (acr.rippleLayer != abstractPhysicalObject.rippleLayer && !acr.rippleBothSides && !abstractPhysicalObject.rippleBothSides) continue;

                    var cr = acr.realizedCreature;
                    bool near = Custom.DistLess(firstChunk.pos, cr.mainBodyChunk.pos, LightIntensity * 600f)
                             || (Custom.DistLess(firstChunk.pos, cr.mainBodyChunk.pos, LightIntensity * 1600f)
                             && room.VisualContact(firstChunk.pos, cr.mainBodyChunk.pos));

                    if (!near) continue;

                    if (acr.creatureTemplate.type == CreatureTemplate.Type.Spider && !cr.dead)
                    {
                        cr.firstChunk.vel += Custom.DegToVec(Random.value * 360f) * Random.value * 8f;
                        cr.Die();
                    }
                    else if (acr.creatureTemplate.type == CreatureTemplate.Type.BigSpider)
                    {
                        (cr as BigSpider).poison = 1.2f;
                        (cr as BigSpider).State.health -= Random.value * 0.4f;
                        cr.Stun(Random.Range(20, 30));
                        if (thrownBy != null) cr.SetKillTag(thrownBy.abstractCreature);
                    }
                    else if (cr is InsectoidCreature insect)
                    {
                        insect.poison = 1.2f;
                        cr.Stun(Random.Range(20, 30));
                        if (thrownBy != null) cr.SetKillTag(thrownBy.abstractCreature);
                    }

                    cr.Blind((int)Custom.LerpMap(Vector2.Distance(firstChunk.pos, cr.VisionPoint), 80f, 800f, 600f, 40f));
                }
            }
        }
    }

    public class SparkBombAfterglow : UpdatableAndDeletable
    {
        private LightSource light;
        private LightningMachine lightning;
        private int timer;
        private readonly int maxTime;
        private readonly Vector2 pos;

        public SparkBombAfterglow(Room room, Vector2 pos, int duration = 160)
        {
            this.room = room;
            this.pos = pos;
            this.maxTime = duration;

            light = new LightSource(pos, false, Color.cyan, this)
            {
                setRad = 300f,
                setAlpha = 0.9f,
                requireUpKeep = true,
                color = Color.cyan,
            };
            room.AddObject(light);

            lightning = new LightningMachine(pos, pos + Custom.RNV() * 30f, pos + Custom.RNV() * 20f, 0f, false, true, 0.3f, 1f, 1f)
            {
                volume = 0.6f,
                impactType = 3,
                lightningType = 0.7f,
                color = Color.cyan,
            };

            room.AddObject(lightning);
        }

        public override void Update(bool eu)
        {
            base.Update(eu);
            timer++;

            if (light != null)
            {
                light.setRad = Mathf.Lerp(500f, 100f, (float)timer / maxTime);
                light.setAlpha = Mathf.Lerp(0.9f, 0f, (float)timer / maxTime);
            }

            if (timer % 15 == 0)
            {
                EmitSparksAndDamage();

                if (lightning != null)
                {
                    lightning.startPoint = pos;
                    lightning.endPoint = pos + Custom.RNV() * 50f;
                    lightning.chance = Mathf.Lerp(0.7f, 0f, (float)timer / maxTime);
                }
            }

            if (timer > maxTime)
            {
                if (light != null)
                {
                    light.slatedForDeletetion = true;
                    light = null;
                }
                if (lightning != null)
                {
                    lightning.Destroy();
                    lightning = null;
                }
                slatedForDeletetion = true;
            }
        }

        private void EmitSparksAndDamage()
        {
            for (int i = 0; i < 10; i++)
            {
                Vector2 dir = Custom.RNV();
                room.AddObject(new Spark(pos + dir * Random.value * 40f, dir * Mathf.Lerp(2f, 10f, Random.value), Color.cyan, null, 5, 20));
            }

            float radius = light?.setRad ?? 200f;
            foreach (AbstractCreature acr in room.abstractRoom.creatures)
            {
                if (acr.realizedCreature is Creature cr && !cr.dead
                        && cr.abstractCreature.creatureTemplate.type != CreatureTemplate.Type.Slugcat
                        && cr.abstractCreature.creatureTemplate.type != MoreSlugcatsEnums.CreatureTemplateType.SlugNPC)
                {
                    if (Custom.DistLess(cr.firstChunk.pos, pos, radius))
                    {
                        cr.Violence(null, null, cr.firstChunk, null, Creature.DamageType.Electric, 0.25f, 0f);
                    }
                }
            }
        }
    }

    public enum SimpleCollisionType
    {
        None,
        Terrain,
        Creature,
        Appendage
    }

    public static class CollisionHelper
    {
        /// <summary>
        /// Определяет тип коллизии на основе CollisionResult.
        /// </summary>
        public static SimpleCollisionType GetCollisionType(SharedPhysics.CollisionResult result)
        {
            if (!result.hitSomething) return SimpleCollisionType.None;

            if (result.obj != null)
            {
                if (result.chunk != null) return SimpleCollisionType.Creature;
                if (result.onAppendagePos != null) return SimpleCollisionType.Appendage;
            }

            return SimpleCollisionType.Terrain;
        }

        /// <summary>
        /// Проверка столкновения с существами (bodyChunks + appendages).
        /// </summary>
        public static SharedPhysics.CollisionResult CheckCreatureCollision
            (Room room, Vector2 lastPos, ref Vector2 pos, float rad, int collisionLayer,
            PhysicalObject exemptObject = null, SharedPhysics.IProjectileTracer tracer = null)
        {
            return SharedPhysics.TraceProjectileAgainstBodyChunks(tracer, room, lastPos, ref pos, rad, collisionLayer, exemptObject, hitAppendages: true);
        }

        /// <summary>
        /// Проверка столкновения с террейном.
        /// </summary>
        public static SharedPhysics.CollisionResult CheckTerrainCollision(Room room, Vector2 lastPos, Vector2 pos, float rad, bool goThroughFloors = false)
        {
            return SharedPhysics.CollisionResultTraceTerrainCollision(room, pos, lastPos, rad, goThroughFloors);
        }

        /// <summary>
        /// Проверка любого столкновения (сначала с существом, потом с террейном).
        /// </summary>
        public static SharedPhysics.CollisionResult CheckAnyCollision
            (Room room, Vector2 lastPos, ref Vector2 pos, float rad, int collisionLayer,
            PhysicalObject exemptObject = null, SharedPhysics.IProjectileTracer tracer = null, bool goThroughFloors = false)
        {
            var creatureHit = CheckCreatureCollision(room, lastPos, ref pos, rad, collisionLayer, exemptObject, tracer);
            if (creatureHit.hitSomething) return creatureHit;

            return CheckTerrainCollision(room, lastPos, pos, rad, goThroughFloors);
        }

        /// <summary>
        /// Удобный метод: вернуть просто тип коллизии (None, Terrain, Creature, Appendage).
        /// </summary>
        public static SimpleCollisionType GetCollisionType
            (Room room, Vector2 lastPos, ref Vector2 pos, float rad, int collisionLayer,
            PhysicalObject exemptObject = null, SharedPhysics.IProjectileTracer tracer = null, bool goThroughFloors = false)
        {
            var result = CheckAnyCollision(room, lastPos, ref pos, rad, collisionLayer, exemptObject, tracer, goThroughFloors);
            return GetCollisionType(result);
        }
    }
}