using MoreSlugcats;
using RWCustom;
using Smoke;
using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Diversity
{
	public class SmokeSystems
	{
		public class KillerGas : PositionedSmokeEmitter
		{
			public float killRadius;
			private SparkManager sparkManager;
			private InsectCoordinator insects;
			private int lifetimeCounter;
			private int lifetimeMax;
			public class KillerGasSegment : HyrbidSmokeSegment
			{
				private Vector2 driftDir;

				public int age;

				public float power;

				private Color fogCol;

				public override void Reset(SmokeSystem newOwner, Vector2 pos, Vector2 vel, float lifeTime)
				{
					base.Reset(newOwner, pos, vel, lifeTime);
					driftDir = Custom.RNV();
					age = 0;
					power = 0f;
				}

				public override void Update(bool eu)
				{
					base.Update(eu);
					age++;
					vel += driftDir * Mathf.Sin(Mathf.InverseLerp(0.55f, 0.75f, life) * (float)Math.PI) * 0.6f * power;
				}

				public override void WindAndDrag(Room rm, ref Vector2 v, Vector2 p)
				{
					if (v.magnitude > 0f) v *= 0.5f + 0.5f / Mathf.Pow(v.magnitude, 0.5f);

					v += SmokeSystem.PerlinWind(p, rm) * 2f;
					if (!rm.readyForAI || rm.aimap.getTerrainProximity(p) >= 3)
					{
						return;
					}

					int terrainProximity = rm.aimap.getTerrainProximity(p);
					Vector2 vector = default(Vector2);
					for (int i = 0; i < 8; i++)
					{
						if (rm.aimap.getTerrainProximity(p + Custom.eightDirections[i].ToVector2() * 20f) > terrainProximity)
						{
							vector += Custom.eightDirections[i].ToVector2();
						}
					}

					v += Vector2.ClampMagnitude(vector, 1f) * 0.035f;
				}

				public override float ConDist(float timeStacker) => Custom.LerpMap(Mathf.Lerp(lastLife, life, timeStacker), 1f, 0.7f, 4f, 20f, 3f) * power;

				public override float MyRad(float timeStacker) =>
					Mathf.Min(Custom.LerpMap(Mathf.Lerp(lastLife, life, timeStacker), 1f, 0.7f, 4f, 20f, 3f) +
					Mathf.Sin(Mathf.InverseLerp(0.7f, 0f, Mathf.Lerp(lastLife, life, timeStacker)) *
					(float)Math.PI) * 8f, 5f + 25f * power) * (2f - MyOpactiy(timeStacker));

				public override float MyOpactiy(float timeStacker)
				{
					if (resting) return 0f;

					return Mathf.InverseLerp(0f, 0.7f, Mathf.Lerp(lastLife, life, timeStacker)) *
						Mathf.Lerp(Custom.LerpMap(Vector2.Distance(Vector2.Lerp(lastPos, pos, timeStacker),
						NextPos(timeStacker)), 20f, 250f, 1f, 0f, 1.5f), 1f,
						Mathf.InverseLerp(0.9f, 1f, Mathf.Lerp(lastLife, life, timeStacker)))
						* (0.5f + 0.5f * Mathf.InverseLerp(0.2f, 0.4f, power));
				}

				public override Color MyColor(float timeStacker) => KillerGasColor(Mathf.InverseLerp(1f, 5f + 15f * power, (float)age + timeStacker));

				public Color KillerGasColor(float x)
				{
					if (x < 0.8f)
					{
						return Color.Lerp(new Color(0.0f, 0.8f, 0.8f), new Color(0.2f, 1f, 0.9f), Mathf.InverseLerp(0f, 0.5f, x));
					}

					return Color.Lerp(new Color(0.2f, 1f, 0.9f), new Color(0f, 0.9f, 0.9f), Mathf.InverseLerp(0.8f, 1f, x) * 0.5f);
				}

				public override void ApplyPalette(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, RoomPalette palette)
				{
					base.ApplyPalette(sLeaser, rCam, palette);
					fogCol = Color.Lerp(palette.blackColor, palette.fogColor, 0.5f);
				}

				public override void InitiateSprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam)
				{
					base.InitiateSprites(sLeaser, rCam);
					sLeaser.sprites[0].shader = rCam.room.game.rainWorld.Shaders["SmokeTrail"];
					sLeaser.sprites[1].shader = rCam.room.game.rainWorld.Shaders["FireSmoke"];
					sLeaser.sprites[2].shader = rCam.room.game.rainWorld.Shaders["FireSmoke"];
				}

				public override void HybridDraw(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, float timeStacker,
					Vector2 camPos, Vector2 Apos, Vector2 Bpos, Color Acol, Color Bcol, float Arad, float Brad)
				{
					base.HybridDraw(sLeaser, rCam, timeStacker, camPos, Apos, Bpos, Acol, Bcol, Arad, Brad);
					sLeaser.sprites[1].scale = Arad * (2f - Acol.a) / 4f;
					sLeaser.sprites[1].alpha = Mathf.Pow(Acol.a, 0.6f) * (0.5f + 0.5f * Mathf.InverseLerp(0.2f, 0.4f, power));
					Acol.a = 1f;
					sLeaser.sprites[1].color = Acol;
					sLeaser.sprites[2].scale = Brad * (2f - Bcol.a) / 4f;
					sLeaser.sprites[2].alpha = Mathf.Pow(Bcol.a, 0.6f) * (0.5f + 0.5f * Mathf.InverseLerp(0.2f, 0.4f, power));
					Bcol.a = 1f;
					sLeaser.sprites[2].color = Bcol;
				}
			}

			public class SparkManager
			{
				private Room room;
				private KillerGas gas;
				private List<UpdatableAndDeletable> sparks = new List<UpdatableAndDeletable>();

				public SparkManager(Room room, KillerGas gas)
				{
					this.room = room;
					this.gas = gas;
				}

				public void UpdateSparks(int particleCount, Vector2 gasPos, float radius)
				{
					int desiredSparkCount = Mathf.Clamp(particleCount / 2, 1, 220);

					while (sparks.Count < desiredSparkCount)
					{
						Vector2 randomPos = gasPos + Custom.RNV() * Random.Range(0f, radius);
						Vector2 vel = Custom.RNV() * Random.Range(0.5f, 2.5f);
						var spark = new Spark(randomPos, vel, new Color(0.9f, 0.95f, 1f), null, 10, 30);
						sparks.Add(spark);
						room.AddObject(spark);
						if (Random.value < 0.1f)
						{
							var spark2 = new Spark(randomPos, vel * 2f, new Color(1f, 1f, 1f), null, 20, 50);
							sparks.Add(spark2);
							room.AddObject(spark2);
						}
					}

					for (int i = sparks.Count - 1; i >= 0; i--)
					{
						if (i >= desiredSparkCount)
						{
							sparks[i].Destroy();
							sparks.RemoveAt(i);
						}
					}
				}

				public void RemoveAllSparks()
				{
					foreach (var s in sparks) s.Destroy();
					sparks.Clear();
				}
			}

			public class BigKillerGas : CosmeticSprite
			{
				public class KillerGasVisionObscurer : VisionObscurer
				{
					private BigKillerGas bigKillerGas;

					public KillerGasVisionObscurer(Vector2 pos, BigKillerGas bigKillerGas) : this(pos, bigKillerGas, 0) { }
					public KillerGasVisionObscurer(Vector2 pos, BigKillerGas bigKillerGas, int rippleLayer) : base(pos, bigKillerGas.rad, 280f, 1f, rippleLayer)
					{
						this.bigKillerGas = bigKillerGas;
					}

					public override void Update(bool eu)
					{
						base.Update(eu);
						obscureFac = Mathf.InverseLerp(0.1f, 0.8f, bigKillerGas.alpha);
						rad = bigKillerGas.Rad(1f) * 0.55f;
						pos = bigKillerGas.pos;
						if (UnityEngine.Random.value < bigKillerGas.alpha && room.abstractRoom.creatures.Count > 0)
						{
							AbstractCreature abstractCreature = room.abstractRoom.creatures[UnityEngine.Random.Range(0, room.abstractRoom.creatures.Count)];
							if (abstractCreature.realizedCreature != null && (abstractCreature.rippleLayer == bigKillerGas.smoke.rippleLayer
								|| abstractCreature.rippleBothSides)
								&& Custom.DistLess(abstractCreature.realizedCreature.mainBodyChunk.pos, pos, rad * Mathf.Pow(bigKillerGas.alpha, 0.6f) / 2f))
							{
								abstractCreature.realizedCreature.Blind((int)(bigKillerGas.alpha * (float)room.abstractRoom.creatures.Count * 10f));
							}
						}

						if (bigKillerGas.slatedForDeletetion)
						{
							Destroy();
						}
					}
				}

				private float rad;
				private float lastRad;
				private KillerGas smoke;
				private float independent;
				private float alpha;
				private float lastAlpha;
				private float size;
				private int age;

				private KillerGasVisionObscurer visObsc;

				public float Rad(float timeStacker) => Mathf.Lerp(lastRad, rad, timeStacker) * Mathf.Lerp(500f, 600f, size);

				public BigKillerGas(Vector2 pos, KillerGas smoke, float size)
				{
					base.pos = pos;
					lastPos = pos;
					this.smoke = smoke;
					this.size = size;
					rad = 0f;
					lastRad = 0f;
				}

				public override void Update(bool eu)
				{
					base.Update(eu);
					lastRad = rad;
					rad = Custom.LerpAndTick(rad, 1f, 0.01f, 1f / Mathf.Lerp(75f, 620f, rad));
					lastAlpha = alpha;
					independent = Mathf.Min(1f, independent + 1f / 90f);
					alpha = Mathf.Pow(rad, 0.5f) * Mathf.InverseLerp(Mathf.Lerp(1600f, 800f, size), 250f, age);
					Vector2 b = pos;
					float num = 1f;
					for (int i = 0; i < smoke.particles.Count; i++)
					{
						float num2 = Mathf.Sin(smoke.particles[i].life * (float)Math.PI);
						b += smoke.particles[i].pos * num2;
						num += num2;
					}

					b /= num;
					age++;
					pos = Vector2.Lerp(pos, b, 0.15f * Mathf.InverseLerp(1f, 0.5f, independent) * Mathf.InverseLerp(150f, 0f, Vector2.Distance(pos, b)));
					if (visObsc == null)
					{
						visObsc = new KillerGasVisionObscurer(pos, this, smoke.rippleLayer);
						room.AddObject(visObsc);
					}

					if (alpha <= 0.01f && lastAlpha <= 0.01f) Destroy();
				}

				public override void InitiateSprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam)
				{
					base.InitiateSprites(sLeaser, rCam);
					sLeaser.sprites = new FSprite[1];
					sLeaser.sprites[0] = new FSprite("Futile_White");
					sLeaser.sprites[0].shader = rCam.game.rainWorld.Shaders["HazerHaze"];
					AddToContainer(sLeaser, rCam, rCam.ReturnFContainer("Water"));
				}

				public override void ApplyPalette(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, RoomPalette palette) => base.ApplyPalette(sLeaser, rCam, palette);

				public override void DrawSprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, float timeStacker, Vector2 camPos)
				{
					base.DrawSprites(sLeaser, rCam, timeStacker, camPos);
					sLeaser.sprites[0].x = Mathf.Lerp(lastPos.x, pos.x, timeStacker) - camPos.x;
					sLeaser.sprites[0].y = Mathf.Lerp(lastPos.y, pos.y, timeStacker) - camPos.y;
					sLeaser.sprites[0].alpha = Mathf.Lerp(lastAlpha, alpha, timeStacker);
					sLeaser.sprites[0].color = new Color(Mathf.InverseLerp(Mathf.Lerp(1600f, 800f, size), 250f, (float)age + timeStacker), 0f, 0f);
					sLeaser.sprites[0].scaleX = Rad(timeStacker) * 1.35f / 16f;
					sLeaser.sprites[0].scaleY = Rad(timeStacker) / 16f;
				}
			}

			public int rippleLayer;

			public KillerGas(Room room, Vector2 pos) : base(DiversityEnums.SmokeTypes.KillerHaze, room, pos, 2, 0f, autoSpawn: true, -1f, -1)
			{
				killRadius = 150f;
				lifetimeCounter = 0;
				lifetimeMax = 1000;
				sparkManager = new SparkManager(room, this);
				insects = room.insectCoordinator;
			}

			protected override SmokeSystemParticle CreateParticle() => new KillerGasSegment();

			public override void Update(bool eu)
			{
				base.Update(eu);
				for (int i = 0; i < particles.Count; i++)
				{
					if (!(PushPow(i) > 0f))
					{
						continue;
					}

					for (int num = i - 1; num >= 0; num--)
					{
						if (Custom.DistLess(particles[i].pos, particles[num].pos, 60f))
						{
							float num2 = PushPow(num) / (PushPow(i) + PushPow(num));
							Vector2 b = (particles[i].vel + particles[num].vel) / 2f;
							float num3 = Mathf.InverseLerp(60f, 30f, Vector2.Distance(particles[i].pos, particles[num].pos));
							particles[i].vel = Vector2.Lerp(particles[i].vel, b, num2 * num3);
							particles[num].vel = Vector2.Lerp(particles[num].vel, b, (1f - num2) * num3);
						}
					}
				}
				lifetimeCounter++;

				if (lifetimeCounter >= lifetimeMax || particles.Count == 0)
				{
					sparkManager.RemoveAllSparks();
					Destroy();
					return;
				}

				sparkManager.UpdateSparks(particles.Count, pos, killRadius);

				foreach (var ac in room.abstractRoom.creatures)
				{
					var creature = ac.realizedCreature;
					if (creature == null || creature.dead || creature.Submersion > 0.3f
					 || creature is Player player && player.SlugCatClass != DiversityEnums.SlugcatStatsName.Tinkerer
					 || creature.Template.type == MoreSlugcatsEnums.CreatureTemplateType.SlugNPC) continue;

					float distance = Vector2.Distance(pos, creature.mainBodyChunk.pos);
					if (distance <= killRadius)
					{
						if (creature is InsectoidCreature insectoid)
						{
							float poisonGain = 0.02f * Mathf.Pow(lifetimeCounter, 4f) / Mathf.Lerp(creature.TotalMass, 1f, 0.15f);
							insectoid.poison += poisonGain;

							if (insectoid.poison >= 1f)
							{
								if (insectoid.State is HealthState healthState)
								{
									healthState.health -= 0.01f * Mathf.Pow(lifetimeCounter, 4f) / Mathf.Lerp(creature.TotalMass, 1f, 0.15f);
								}
								else
								{
									creature.Die();
								}
							}

							creature.Stun(Mathf.RoundToInt(25f * Random.value * lifetimeCounter / Mathf.Lerp(creature.TotalMass, 1f, 0.15f)));
						}
					}

					if (Custom.DistLess(pos, creature.mainBodyChunk.pos, creature.mainBodyChunk.rad + 20f))
					{
						if (UnityEngine.Random.value < lifetimeCounter / (float)lifetimeMax)
						{
							creature.Die();
						}
						else
						{
							creature.Stun(UnityEngine.Random.Range(10, 120));
						}
					}
				}

				List<UpdatableAndDeletable> updateList = room.updateList;
				for (int k = 0; k < updateList.Count; k++)
				{
					var obj = updateList[k];
					if (obj is LocustSystem locust)
					{
						locust.KillInRadius(pos, killRadius + 70f);
						locust.AddAvoidancePoint(pos, killRadius + 200f, 20);
					}
					else if (obj is SporePlant sporePlant)
					{
						sporePlant.PuffBallSpores(pos, killRadius);
					}
					else if (obj is SporePlant.AttachedBee bee && Custom.DistLess(pos, bee.firstChunk.pos, killRadius + 20f))
					{
						bee.life -= 0.5f;
					}
				}

				List<CosmeticInsect> list = insects?.allInsects;
				if (list != null)
				{
					for (int l = 0; l < list.Count; l++)
					{
						CosmeticInsect insect = list[l];
						if (Custom.DistLess(insect.pos, pos, killRadius + 70f) &&
							!room.PointSubmerged(insect.pos))
						{
							insect.alive = false;
						}
					}
				}
			}

			public float PushPow(int i)
			{
				if (particles[i] is KillerGasSegment seg) return Mathf.InverseLerp(0.65f, 0.85f, seg.life) * seg.power;
				return 0f;
			}

			public void EmitSmoke(Vector2 vel, float power)
			{
				if (AddParticle(pos, vel * power, Custom.LerpMap(power, 0.3f, 0f, Mathf.Lerp(20f, 60f, UnityEngine.Random.value),
					Mathf.Lerp(60f, 100f, UnityEngine.Random.value))) is KillerGasSegment KillerGasSegment) KillerGasSegment.power = power;
			}

			public void EmitBigSmoke(float size) => room.AddObject(new BigKillerGas(pos, this, size));
		}
		public class SmokeBreath : CosmeticSprite
		{
			public Vector2 velo;
			public float life;
			public float lifeTime;
			public float startAlpha;
			public Color color;

			public SmokeBreath(Vector2 position, Vector2 velocity, float lifeTime, Color color)
			{
				pos = position;
				lastPos = position;
				velo = velocity;
				life = lifeTime;
				this.lifeTime = lifeTime;
				this.color = color;
			}

			public override void Update(bool eu)
			{
				base.Update(eu);
				pos += velo;
				velo -= velo * 0.1f;
				startAlpha = 1f;
				life -= 1f;
				if (life <= 0f)
				{
					Destroy();
				}
			}

			public override void InitiateSprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam)
			{
				sLeaser.sprites = new FSprite[1];
				if (UnityEngine.Random.value < 0.2f)
				{
					sLeaser.sprites[0] = new FSprite("Futile_White");
					sLeaser.sprites[0].shader = rCam.room.game.rainWorld.Shaders["FlatLight"];
					startAlpha = 0.5f;
				}
				else
				{
					sLeaser.sprites[0] = new FSprite("Pebble" + UnityEngine.Random.Range(1, 10));
					sLeaser.sprites[0].shader = rCam.room.game.rainWorld.Shaders["HologramBothSides"];
				}

				sLeaser.sprites[0].rotation = UnityEngine.Random.value * 360f;
				sLeaser.sprites[0].color = color;
				AddToContainer(sLeaser, rCam, rCam.ReturnFContainer("ForegroundLights"));
			}

			public override void DrawSprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, float timeStacker, Vector2 camPos)
			{
				Vector2 vector = Vector2.Lerp(lastPos, pos, timeStacker) - camPos;
				sLeaser.sprites[0].x = vector.x;
				sLeaser.sprites[0].y = vector.y;
				sLeaser.sprites[0].alpha = Mathf.Lerp(0f, startAlpha, (life - timeStacker) / lifeTime);
				base.DrawSprites(sLeaser, rCam, timeStacker, camPos);
			}
		}
		public class FruitFire : CosmeticSprite
		{
			public float lifeTime;
			public float life;
			public float lastLife;
			private float baseLifeTime;
			private float chargeMultiplier = 1f;
			public Color fireColor;
			private LightSource flatLightSource;
			private LightSource[] lightSources;
			private Vector2[] getToPositions;
			private float[] getToRads;
			private float currentLife = 1f;
			private float lastCurrentLife = 1f;

			public FruitFire(Room placedInRoom, PhysicalObject placedObject, Vector2 pos, float chargeMultiplier, Color color)
			{
				base.pos = pos;
				this.fireColor = color;
				lastPos = pos;
				vel = Custom.RNV() * 1.5f * Random.value;
				life = 1f;
				baseLifeTime = 400f;
				this.chargeMultiplier = chargeMultiplier;
				lifeTime = baseLifeTime * chargeMultiplier;
				lightSources = new LightSource[3];
				getToPositions = new Vector2[lightSources.Length];
				getToRads = new float[lightSources.Length];

				for (int i = 0; i < lightSources.Length; i++)
				{
					lightSources[i] = new LightSource((placedObject == null ? pos : placedObject.firstChunk.pos), environmentalLight: false, fireColor, this);
					placedInRoom.AddObject(lightSources[i]);
					lightSources[i].setAlpha = 1f;
				}

				flatLightSource = new LightSource((placedObject == null ? pos : placedObject.firstChunk.pos), environmentalLight: false, fireColor, this);
				flatLightSource.flat = true;
				placedInRoom.AddObject(flatLightSource);
			}

			public override void Update(bool eu)
			{
				base.Update(eu);
				vel *= 0.8f;
				vel.y += 0.4f;
				vel += Custom.RNV() * Random.value * 0.5f;
				lastLife = life;
				life -= 1f / lifeTime;
				if (life < 0f)
				{
					Destroy();
				}

				lastCurrentLife = currentLife;
				currentLife = Mathf.Max(0f, currentLife - 0.001f);

				if (currentLife <= 0f)
				{
					Destroy();
					return;
				}

				for (int i = 0; i < lightSources.Length; i++)
				{
					if (Random.value < 0.2f)
					{
						getToPositions[i] = Custom.RNV() * 50f * Random.value;
					}
					if (Random.value < 0.2f)
					{
						getToRads[i] = Mathf.Lerp(50f, Mathf.Lerp(400f, 200f, (float)i / (float)(lightSources.Length - 1)), Mathf.Pow(Random.value, 0.5f));
					}

					lightSources[i].setPos = Vector2.Lerp(lightSources[i].Pos, pos + getToPositions[i], 0.2f);
					lightSources[i].setRad = Mathf.Lerp(lightSources[i].Rad, getToRads[i], 0.2f) * currentLife;
					lightSources[i].setAlpha = currentLife * Mathf.Lerp(0.7f, 1f, Random.value);
				}

				float lifeFactor = Mathf.Lerp(lastCurrentLife, currentLife, 0.5f);
				flatLightSource.setAlpha = Mathf.Lerp(0.1f, 0.4f, Random.value) * lifeFactor;
				flatLightSource.setRad = Mathf.Lerp(20f, 35f, Random.value) * lifeFactor;
				flatLightSource.setPos = pos;
			}

			public override void InitiateSprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam)
			{
				sLeaser.sprites = new FSprite[1];
				sLeaser.sprites[0] = new FSprite("deerEyeB");
				sLeaser.sprites[0].shader = Custom.rainWorld.Shaders["Basic"];
				AddToContainer(sLeaser, rCam, null);
				base.InitiateSprites(sLeaser, rCam);
			}

			public override void DrawSprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, float timeStacker, Vector2 camPos)
			{
				sLeaser.sprites[0].x = Mathf.Lerp(lastPos.x, pos.x, timeStacker) - camPos.x;
				sLeaser.sprites[0].y = Mathf.Lerp(lastPos.y, pos.y, timeStacker) - camPos.y;
				float num = Mathf.Lerp(lastLife, life, timeStacker);
				sLeaser.sprites[0].scale = num * (0.5f + 0.5f * chargeMultiplier);

				float hue = Mathf.Lerp(fireColor.r, fireColor.r + 10f, num);
				float saturation = 1f;
				float lightness = Mathf.Lerp(0.5f, 1f, Mathf.Pow(num, 2f));

				sLeaser.sprites[0].color = Custom.HSL2RGB(hue, saturation, lightness);
				base.DrawSprites(sLeaser, rCam, timeStacker, camPos);
			}

			public void UpdateLife(float newLife)
			{
				currentLife = Mathf.Clamp01(newLife);
			}
		}
		public class SlowDownSmoke : PositionedSmokeEmitter
		{
			public class SlowDownSmokeSegment : HyrbidSmokeSegment
			{
				private Vector2 driftDir;
				public int age;
				public float power;

				public override void Reset(SmokeSystem newOwner, Vector2 pos, Vector2 vel, float lifeTime)
				{
					base.Reset(newOwner, pos, vel, lifeTime);
					driftDir = Custom.RNV();
					age = 0;
					power = 0f;
				}

				public override void Update(bool eu)
				{
					base.Update(eu);
					age++;
					vel += driftDir * Mathf.Sin(Mathf.InverseLerp(0.55f, 0.75f, life) * (float)Math.PI) * 0.6f * power;
				}

				public override void WindAndDrag(Room rm, ref Vector2 v, Vector2 p)
				{
					if (v.magnitude > 0f) v *= 0.5f + 0.5f / Mathf.Pow(v.magnitude, 0.5f);

					v += SmokeSystem.PerlinWind(p, rm) * 2f;
					if (!rm.readyForAI || rm.aimap.getTerrainProximity(p) >= 3) return;

					int terrainProximity = rm.aimap.getTerrainProximity(p);
					Vector2 vector = default(Vector2);
					for (int i = 0; i < 8; i++)
					{
						if (rm.aimap.getTerrainProximity(p + Custom.eightDirections[i].ToVector2() * 20f) > terrainProximity)
						{
							vector += Custom.eightDirections[i].ToVector2();
						}
					}

					v += Vector2.ClampMagnitude(vector, 1f) * 0.035f;
				}

				public override float ConDist(float timeStacker) => Custom.LerpMap(Mathf.Lerp(lastLife, life, timeStacker), 1f, 0.7f, 4f, 20f, 3f) * power;

				public override float MyRad(float timeStacker)
				{
					return Mathf.Min(Custom.LerpMap(Mathf.Lerp(lastLife, life, timeStacker), 1f, 0.7f, 4f, 20f, 3f)
						+ Mathf.Sin(Mathf.InverseLerp(0.7f, 0f, Mathf.Lerp(lastLife, life, timeStacker))
						* (float)Math.PI) * 8f, 5f + 25f * power) * (2f - MyOpactiy(timeStacker));
				}

				public override float MyOpactiy(float timeStacker)
				{
					if (resting) return 0f;

					return Mathf.InverseLerp(0f, 0.7f, Mathf.Lerp(lastLife, life, timeStacker))
						* Mathf.Lerp(Custom.LerpMap(Vector2.Distance(Vector2.Lerp(lastPos, pos, timeStacker),
						NextPos(timeStacker)), 20f, 250f, 1f, 0f, 1.5f), 1f,
						Mathf.InverseLerp(0.9f, 1f, Mathf.Lerp(lastLife, life, timeStacker)))
						* (0.5f + 0.5f * Mathf.InverseLerp(0.2f, 0.4f, power));
				}

				public override Color MyColor(float timeStacker) => VultureSmokeColor(Mathf.InverseLerp(1f, 5f + 15f * power, (float)age + timeStacker));

				public Color VultureSmokeColor(float x)
				{
					Color rgb = HSLColor.Lerp(new HSLColor(0.5555f, 0.5f, 0.8f), new HSLColor(0.528f, 0.5f, 0.15f), x).rgb;
					Color b = Color.Lerp(new HSLColor(0.5555f, 0.5f, 0.8f).rgb, new HSLColor(0.528f, 0.5f, 0.15f).rgb, x);
					return Color.Lerp(rgb, b, 0.3f);
				}

				public override void InitiateSprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam)
				{
					base.InitiateSprites(sLeaser, rCam);
					sLeaser.sprites[0].shader = rCam.room.game.rainWorld.Shaders["SmokeTrail"];
					sLeaser.sprites[1].shader = rCam.room.game.rainWorld.Shaders["FireSmoke"];
					sLeaser.sprites[2].shader = rCam.room.game.rainWorld.Shaders["FireSmoke"];
				}

				public override void HybridDraw(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, float timeStacker, Vector2 camPos, Vector2 Apos, Vector2 Bpos, Color Acol, Color Bcol, float Arad, float Brad)
				{
					base.HybridDraw(sLeaser, rCam, timeStacker, camPos, Apos, Bpos, Acol, Bcol, Arad, Brad);
					sLeaser.sprites[1].scale = Arad * (2f - Acol.a) / 8f;
					sLeaser.sprites[1].alpha = Mathf.Pow(Acol.a, 0.6f) * (0.5f + 0.5f * Mathf.InverseLerp(0.2f, 0.4f, power));
					Acol.a = 1f;
					sLeaser.sprites[1].color = Acol;
					sLeaser.sprites[2].scale = Brad * (2f - Bcol.a) / 8f;
					sLeaser.sprites[2].alpha = Mathf.Pow(Bcol.a, 0.6f) * (0.5f + 0.5f * Mathf.InverseLerp(0.2f, 0.4f, power));
					Bcol.a = 1f;
					sLeaser.sprites[2].color = Bcol;
				}
			}

			public SlowDownSmoke(Room room, Vector2 pos, Creature critter)
				: base(DiversityEnums.SmokeTypes.SlowDownSmoke, room, pos, 5, 0f, autoSpawn: false, -1f, -1) { }
			protected override SmokeSystemParticle CreateParticle() => new SlowDownSmokeSegment();

			public override void Update(bool eu)
			{
				base.Update(eu);
				for (int i = 0; i < particles.Count; i++)
				{
					if (!(PushPow(i) > 0f)) continue;

					for (int num = i - 1; num >= 0; num--)
					{
						if (Custom.DistLess(particles[i].pos, particles[num].pos, 60f))
						{
							float num2 = PushPow(num) / (PushPow(i) + PushPow(num));
							Vector2 b = (particles[i].vel + particles[num].vel) / 2f;
							float num3 = Mathf.InverseLerp(60f, 30f, Vector2.Distance(particles[i].pos, particles[num].pos));
							particles[i].vel = Vector2.Lerp(particles[i].vel, b, num2 * num3);
							particles[num].vel = Vector2.Lerp(particles[num].vel, b, (1f - num2) * num3);
						}
					}
				}
			}

			private float PushPow(int i)
			{
				if (particles[i] is SlowDownSmokeSegment seg) return Mathf.InverseLerp(0.65f, 0.85f, particles[i].life) * (particles[i] as SlowDownSmokeSegment).power;
				return 0f;
			}

			public void EmitSmoke(Vector2 vel, float power)
			{
				for (int i = 0; i < 3; i++)
				{
					Vector2 offsetVel = vel + Custom.RNV() * power * 2f;
					float offsetPower = power * Random.Range(0.8f, 1.2f);

					if (AddParticle(pos + Custom.RNV() * 5f, offsetVel, Custom.LerpMap(offsetPower, 0.3f, 0f, Mathf.Lerp(40f, 80f, UnityEngine.Random.value),
						Mathf.Lerp(80f, 120f, UnityEngine.Random.value))) is SlowDownSmokeSegment newVultureSmokeSegment)
					{
						newVultureSmokeSegment.power = offsetPower;
					}
				}
			}
		}
	}
}