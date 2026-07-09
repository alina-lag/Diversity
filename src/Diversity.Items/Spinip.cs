using BepInEx.Logging;
using Noise;
using RWCustom;
using System;
using System.Collections.Generic;
using UnityEngine;
using Watcher;
using Color = UnityEngine.Color;
using Random = UnityEngine.Random;
using Vector2 = UnityEngine.Vector2;

namespace Diversity
{
	public class Spinip : PhysicalObject, IDrawable
	{
		private class Petal : CosmeticSprite
		{
			private float size;

			private float length;

			private float width;

			private Color color1;

			private Color color2;

			private float rotation;

			private float life;

			private float lifeDecrease;

			private float sine;

			private bool leaf;

			public override void InitiateSprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam)
			{
				base.InitiateSprites(sLeaser, rCam);
				if (!leaf)
				{
					sLeaser.sprites = new FSprite[2];
					for (int i = 0; i < 2; i++)
					{
						sLeaser.sprites[i] = new FSprite("SnailShell" + ((i == 0) ? "A" : "B"));
						sLeaser.sprites[i].scaleX = size * 0.35f * width;
						sLeaser.sprites[i].scaleY = 0.4f * size * length;
					}

					sLeaser.sprites[0].color = color1;
					sLeaser.sprites[1].color = color2;
				}
				else
				{
					sLeaser.sprites = new FSprite[1];
					sLeaser.sprites[0] = new FSprite("Cicada0body");
					sLeaser.sprites[0].scaleX = size * 0.7f * width;
					sLeaser.sprites[0].scaleY = 0.55f * size * length;
					sLeaser.sprites[0].anchorY = 0.5f;
					sLeaser.sprites[0].color = color1;
				}

				AddToContainer(sLeaser, rCam, null);
			}

			public override void Update(bool eu)
			{
				base.Update(eu);
				life -= lifeDecrease;
				lifeDecrease *= 1.02f;
				if (life <= 0f)
				{
					Destroy();
				}

				sine += 0.005f;
				vel.y = Mathf.Lerp(vel.y, leaf ? (-1f) : (-0.5f), 0.05f);
				vel.x += Mathf.Sin(sine * (float)Math.PI) * (leaf ? 0.025f : 0.05f);
				vel.x *= 0.96f;
				vel.y *= 0.96f;
				rotation += 1.5f + Mathf.Sin(sine * (float)Math.PI);
			}

			public override void DrawSprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, float timeStacker, Vector2 camPos)
			{
				base.DrawSprites(sLeaser, rCam, timeStacker, camPos);
				for (int i = 0; i < (leaf ? 1 : 2); i++)
				{
					sLeaser.sprites[i].SetPosition(pos - camPos);
					sLeaser.sprites[i].rotation = rotation;
					sLeaser.sprites[i].scaleX = size * (leaf ? 0.7f : 0.35f) * width * life;
				}
			}

			public Petal(Vector2 pos, Vector2 vel, Color color1, Color color2, float size, float length, float width, bool leaf)
			{
				this.leaf = leaf;
				base.pos = pos;
				lastPos = pos;
				base.vel = vel;
				this.size = size;
				this.length = length;
				this.width = width;
				this.color1 = color1;
				this.color2 = color2;
				rotation = UnityEngine.Random.Range(45f, 135f);
				life = 1f;
				sine = UnityEngine.Random.value;
				lifeDecrease = UnityEngine.Random.Range(0.00025f, 0.001f) * (this.leaf ? 0.25f : 1f);
			}
		}
		private class ThreadPart
		{
			public Spinip owner;
			public Vector2 pos;
			public Vector2 lastPos;
			public Vector2 vel;
			public float rad;
			private SharedPhysics.TerrainCollisionData scratchTerrainCollisionData;

			public ThreadPart(Spinip owner)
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
					vel += correction * elasticMovement * 0.5f;
				}

				Vector2 toPoint = pnt - pos;
				if (toPoint.magnitude > 0.1f)
				{
					vel += toPoint.normalized * 0.1f * elasticMovement;
				}
			}
		}

		private float size;
		private Vector2 lookPoint;
		private Vector2 lookDir;
		private Color dropColor1;
		private Color dropColor2;
		private Color dropColor3;
		public float flip;
		public float lastFlip;
		private int totalSprites;
		private ThreadPart[][] threads;
		private int threadCount;
		private int segmentsPerThread;
		private SimpleBodyPart[] mandibles;
		private int mandibleCount = 4;
		private float[] petals;
		private float petalLength;
		private float petalWidth;
		private float petalOffset;
		private float flinch;
		private int closeCounter;
		private int hideCounter;
		private float[] mandibleTargetAngles;
		private float[] mandibleCurrentAngles;
		private float[] baseMandibleAngles;
		private SimpleBodyPart[] flyLures;
		private int flyLureCount = 3;
		private float[] lureOscillations;
		private int soundCounter;
		private int spiderLureCounter;
		private int attackCooldown;
		private bool isAttacking;
		private int attackCounter;
		private int stuporCounter;
		private static bool Overwhelmed;
		public int threadLengthBonus = 1;
		public float scale = 1f;
		public bool forShow = false;
		public bool threadsOnly = false;
		public float rad = 100f;
		public float glowFactor = 0.6f;
		public Color plantColor;
		public int MandibleSprite(int mandible) => 1 + mandible * 2;
		public int ThreadSprite(int thread, int segment) => 1 + (mandibleCount * 2) + thread * segmentsPerThread + segment;
		public int PetalSprite(int petal, int specialPetal) => 1 + (mandibleCount * 2) + (threadCount * segmentsPerThread) + petal * 2 + specialPetal;
		public int LureSprite(int lure) => 1 + (mandibleCount * 2) + (threadCount * segmentsPerThread) + (petals.Length * 2) + lure * 2;

		public Spinip(AbstractPhysicalObject abstractPhysicalObject) : base(abstractPhysicalObject)
		{
			base.bodyChunks = new BodyChunk[1];
			base.bodyChunks[0] = new BodyChunk(this, 0, new Vector2(0f, 0f), 8f, 0.2f);
			bodyChunkConnections = new BodyChunkConnection[0];
			base.gravity = 0f;
			collisionLayer = 0;
			canBeHitByWeapons = true;
			InitializePlant(1f, false, false, 1, 0.6f);

			var abstractSpinip = abstractPhysicalObject as SpinipAbstract;
			if (abstractSpinip != null)
			{
				UpdateParameters(abstractSpinip.scale, abstractSpinip.forShow, abstractSpinip.threadsOnly,
								abstractSpinip.threadLengthBonus, abstractSpinip.glowFactor, abstractSpinip.plantColor);
			}
		}
		public Spinip(AbstractPhysicalObject abstractPhysicalObject, float scale, bool decorative, bool onlyThreads, float glowFactor, int threadLength = 1) : base(abstractPhysicalObject)
		{
			base.bodyChunks = new BodyChunk[1];
			base.bodyChunks[0] = new BodyChunk(this, 0, new Vector2(0f, 0f), 8f, 0.2f);
			bodyChunkConnections = new BodyChunkConnection[0];
			base.gravity = 0f;
			collisionLayer = 0;
			canBeHitByWeapons = true;

			InitializePlant(scale, decorative, onlyThreads, threadLength, glowFactor);
		}

		private void InitializePlant(float scale, bool decorative, bool onlyThreads, int threadLength, float glowFactor)
		{
			this.scale = scale;
			this.forShow = decorative;
			this.threadsOnly = onlyThreads;
			this.threadLengthBonus = threadLength;
			this.glowFactor = glowFactor;

			if (abstractPhysicalObject is SpinipAbstract abstractSpinip)
			{
				abstractSpinip.scale = scale;
				abstractSpinip.forShow = decorative;
				abstractSpinip.threadsOnly = onlyThreads;
				abstractSpinip.threadLengthBonus = threadLength;
				abstractSpinip.glowFactor = glowFactor;
			}
			UnityEngine.Random.State state = UnityEngine.Random.state;
			UnityEngine.Random.InitState(abstractPhysicalObject.ID.RandomSeed);

			threadCount = UnityEngine.Random.Range(7, 10);
			segmentsPerThread = UnityEngine.Random.Range(6, 8) + threadLengthBonus;
			size = UnityEngine.Random.Range(0.85f, 1.25f) * scale;

			lookDir = new Vector2(0f, -1f);
			mandibles = new SimpleBodyPart[mandibleCount];
			mandibleTargetAngles = new float[mandibleCount];
			mandibleCurrentAngles = new float[mandibleCount];
			baseMandibleAngles = new float[mandibleCount];

			float startAngle = 180f;
			float endAngle = 90f;
			float angleStep = (endAngle - startAngle) / (mandibleCount - 1);
			for (int i = 0; i < mandibleCount; i++)
			{
				mandibles[i] = new SimpleBodyPart(Vector2.zero, 2f * scale, 0.5f);
				baseMandibleAngles[i] = startAngle + angleStep * i;
				mandibleTargetAngles[i] = baseMandibleAngles[i];
				mandibleCurrentAngles[i] = baseMandibleAngles[i];
			}

			petals = new float[(!(UnityEngine.Random.value < 0.15f)) ? 8 : ((UnityEngine.Random.value < 0.5f) ? 7 : 9)];
			petalLength = UnityEngine.Random.Range(1.3f, 1.5f);
			petalWidth = UnityEngine.Random.Range(1.3f, 1.5f);
			petalOffset = UnityEngine.Random.Range(-90f, 90f);

			threads = new ThreadPart[threadCount][];
			for (int i = 0; i < threadCount; i++)
			{
				threads[i] = new ThreadPart[segmentsPerThread];
				for (int j = 0; j < segmentsPerThread; j++)
				{
					threads[i][j] = new ThreadPart(this);
					threads[i][j].rad = Mathf.Lerp(1.5f, 0.5f, j / (float)(segmentsPerThread - 1)) * scale;
				}
			}

			flyLures = new SimpleBodyPart[flyLureCount];
			lureOscillations = new float[flyLureCount];
			for (int i = 0; i < flyLureCount; i++)
			{
				flyLures[i] = new SimpleBodyPart(Vector2.zero, 1f * scale, 0.3f);
				lureOscillations[i] = UnityEngine.Random.value * 100f;
			}

			UnityEngine.Random.state = state;
			totalSprites = 1 + (mandibleCount * 2) + (threadCount * segmentsPerThread) + (petals.Length * 2) + (flyLureCount * 2);
		}
		public void UpdateParameters(float newScale, bool newForShow, bool newThreadsOnly, int newThreadLength, float newGlowFactor, Color newPlantColor = default)
		{
			bool needsReset = (scale != newScale || threadLengthBonus != newThreadLength || threadsOnly != newThreadsOnly || glowFactor != newGlowFactor || plantColor != newPlantColor);
			scale = newScale;
			forShow = newForShow;
			threadsOnly = newThreadsOnly;
			threadLengthBonus = newThreadLength;
			glowFactor = newGlowFactor;
			if (newPlantColor != default) plantColor = newPlantColor;

			if (float.IsNaN(newScale) || float.IsInfinity(newScale))
			{
				Plugin.Logger?.Log(LogLevel.Error, "Invalid scale value!");
				return;
			}

			if (needsReset)
			{
				float radiusScale = Mathf.Clamp(rad / 100f, 0.1f, 3f);
				size = UnityEngine.Random.Range(0.85f, 1.25f) * scale * radiusScale;

				for (int i = 0; i < mandibleCount; i++) mandibles[i].rad = 2f * scale * radiusScale;
				for (int i = 0; i < threadCount; i++)
				{
					for (int j = 0; j < segmentsPerThread; j++) threads[i][j].rad = Mathf.Lerp(1.5f, 0.5f, j / (float)(segmentsPerThread - 1)) * scale * radiusScale;
				}
				for (int i = 0; i < flyLureCount; i++) flyLures[i].rad = 1f * scale * radiusScale;

				ResetParts();
			}
		}
		private void ResetParts()
		{
			for (int i = 0; i < threadCount; i++)
			{
				float angle = 180f + 180f * (i / (float)threadCount);
				Vector2 baseDir = Custom.DegToVec(angle);
				for (int j = 0; j < segmentsPerThread; j++)
				{
					float progress = j / (float)(segmentsPerThread - 1);
					float curve = Mathf.Sin(progress * Mathf.PI) * 10f * scale;
					float segmentLength = (15f + j * (6f + threadLengthBonus * 0.8f)) * scale * Mathf.Clamp(rad / 100f, 0.5f, 2f);
					Vector2 segmentDir = (baseDir * (1f - progress * 0.3f) + Vector2.down * progress * 0.7f).normalized;
					Vector2 segmentPos = base.firstChunk.pos + segmentDir * segmentLength;
					segmentPos += Custom.RotateAroundOrigo(Vector2.right * curve, angle);
					threads[i][j].pos = segmentPos;
					threads[i][j].lastPos = segmentPos;
					threads[i][j].vel *= 0f;
				}
			}

			for (int i = 0; i < mandibleCount; i++)
			{
				Vector2 targetPos = base.firstChunk.pos + Custom.DegToVec(baseMandibleAngles[i]) * 4f * size;
				mandibles[i].pos = targetPos;
				mandibles[i].lastPos = targetPos;
				mandibles[i].vel *= 0f;
			}

			for (int i = 0; i < flyLureCount; i++)
			{
				float angle = 360f * (i / (float)flyLureCount) + 45f;
				Vector2 targetPos = base.firstChunk.pos + Custom.DegToVec(angle) * 12f * size;
				flyLures[i].pos = targetPos;
				flyLures[i].lastPos = targetPos;
				flyLures[i].vel *= Vector2.zero;
			}
		}

		public override void PlaceInRoom(Room placeRoom)
		{
			base.PlaceInRoom(placeRoom);
			base.firstChunk.HardSetPosition(placeRoom.MiddleOfTile(abstractPhysicalObject.pos));
			lookPoint = base.firstChunk.pos;
			ResetParts();
		}
		public void SetPosition(Vector2 newPos)
		{
			if (firstChunk != null) firstChunk.HardSetPosition(newPos);
			if (abstractPhysicalObject != null) abstractPhysicalObject.pos = room.GetWorldCoordinate(newPos);
		}

		private bool IsInsectForLuring(AbstractCreature abstractCreature)
		{
			return abstractCreature.creatureTemplate.type == CreatureTemplate.Type.SpitterSpider ||
				   abstractCreature.creatureTemplate.type == CreatureTemplate.Type.BigSpider ||
				   abstractCreature.creatureTemplate.type == CreatureTemplate.Type.CicadaA ||
				   abstractCreature.creatureTemplate.type == CreatureTemplate.Type.CicadaB ||
				   abstractCreature.creatureTemplate.type == CreatureTemplate.Type.Spider ||
				   abstractCreature.creatureTemplate.type == CreatureTemplate.Type.Fly ||
				   abstractCreature.creatureTemplate.type == DLCSharedEnums.CreatureTemplateType.MotherSpider ||
				   ModManager.Watcher &&
				   (abstractCreature.creatureTemplate.type == WatcherEnums.CreatureTemplateType.SmallMoth ||
				   abstractCreature.creatureTemplate.type == WatcherEnums.CreatureTemplateType.BigMoth);
		}
		private bool IsSmallInsect(UpdatableAndDeletable upd) => upd is SporePlant.AttachedBee or SporePlant.Bee or CosmeticInsect || (ModManager.Watcher && upd is LocustSystem);

		private void KillInsectsInRadius()
		{
			if (forShow) return;
			if (Overwhelmed) return;
			float killRadius = 50f;

			List<AbstractCreature> creaturesToProcess = new List<AbstractCreature>();
			if (room.abstractRoom.creatures != null)
			{
				creaturesToProcess.AddRange(room.abstractRoom.creatures);
			}

			foreach (var abstractCreature in creaturesToProcess)
			{
				if (abstractCreature.realizedCreature != null && !abstractCreature.realizedCreature.dead &&
					IsInsectForLuring(abstractCreature) && Custom.DistLess(base.firstChunk.pos, abstractCreature.realizedCreature.firstChunk.pos, killRadius))
				{
					if (abstractCreature.creatureTemplate.type == CreatureTemplate.Type.Spider ||
						abstractCreature.creatureTemplate.type == CreatureTemplate.Type.Fly)
					{
						abstractCreature.realizedCreature.Die();
						abstractCreature.LoseAllStuckObjects();
						abstractCreature.realizedObject?.RemoveFromRoom();
						if (abstractCreature.Room != null)
						{
							abstractCreature.Room.RemoveEntity(abstractCreature);
						}
					}
					else
					{
						var healthState = abstractCreature.state as HealthState;
						if (healthState != null)
						{
							healthState.health -= 0.15f;
						}
					}
				}
			}

			List<UpdatableAndDeletable> updatablesToProcess = new List<UpdatableAndDeletable>();
			for (int ui = 0; ui < room.updateList.Count; ui++)
			{
				updatablesToProcess.Add(room.updateList[ui]);
			}

			foreach (var upd in updatablesToProcess)
			{
				if (IsSmallInsect(upd) && Custom.DistLess(base.firstChunk.pos, GetUpdatablePosition(upd), killRadius))
				{
					switch (upd)
					{
						case SporePlant.AttachedBee stuckBee:
							stuckBee.life = 0f;
							break;
						case SporePlant.Bee bee:
							bee.life = 0f;
							break;
						case CosmeticInsect insect:
							insect.alive = false;
							break;
						case LocustSystem locust when ModManager.Watcher:
							locust.KillInRadius(base.firstChunk.pos, killRadius);
							break;
					}
				}
			}

			room.PlaySound(SoundID.Big_Spider_Slash_Creature, base.firstChunk, false, 0.7f, 0.8f);
			room.InGameNoise(new InGameNoise(base.firstChunk.pos, 100f, this, 0.75f));
		}

		private Vector2 GetUpdatablePosition(UpdatableAndDeletable upd)
		{
			return upd switch
			{
				SporePlant.AttachedBee bee => bee.attachedPos,
				SporePlant.Bee bee => bee.pos,
				CosmeticInsect insect => insect.pos,
				_ => base.firstChunk.pos,
			};
		}

		private bool CheckForCloseInsects()
		{
			if (forShow) return false;
			if (Overwhelmed) return false;
			float attackRadius = 40f;

			if (room.abstractRoom.creatures != null)
			{
				foreach (var abstractCreature in room.abstractRoom.creatures)
				{
					if (abstractCreature.realizedCreature != null && !abstractCreature.realizedCreature.dead &&
						IsInsectForLuring(abstractCreature) && Custom.DistLess(base.firstChunk.pos, abstractCreature.realizedCreature.firstChunk.pos, attackRadius)) return true;
				}
			}

			for (int ui = 0; ui < room.updateList.Count; ui++)
			{
				var upd = room.updateList[ui];
				if (IsSmallInsect(upd) && Custom.DistLess(base.firstChunk.pos, GetUpdatablePosition(upd), attackRadius)) return true;
			}

			return false;
		}
		private void CheckForPuffBallEffect()
		{
			if (forShow) return;
			if (Overwhelmed) return;

			for (int i = 0; i < room.updateList.Count; i++)
			{
				var upd = room.updateList[i];
				if (upd is SporeCloud puffBall)
				{
					float distanceToBall = Vector2.Distance(base.firstChunk.pos, puffBall.pos);
					if (distanceToBall < 80f)
					{
						ApplyStupor(distanceToBall);
						return;
					}
				}
			}
		}

		private void ApplyStupor(float distance)
		{
			float durationMultiplier = Mathf.InverseLerp(80f, 10f, distance);
			stuporCounter = (int)Mathf.Lerp(40f, 120f, durationMultiplier);
			Overwhelmed = true;

			if (UnityEngine.Random.value < 0.75f)
			{
				for (int k = 0; k < 5; k++)
				{
					room.AddObject(new Spark(base.firstChunk.pos, Custom.RNV() * UnityEngine.Random.value * 10f, new Color(0.7f, 0.5f, 1f), null, 5, 10));
				}
			}
		}
		private void UpdateStupor()
		{
			if (Overwhelmed)
			{
				stuporCounter--;

				if (UnityEngine.Random.value < 0.3f)
				{
					base.firstChunk.pos += Custom.RNV() * UnityEngine.Random.value * 2f;
				}

				if (stuporCounter <= 0)
				{
					Overwhelmed = false;
					if (UnityEngine.Random.value < 0.75f)
					{
						room.PlaySound(SoundID.Mouse_Squeak, base.firstChunk, false, 0.5f, 1.5f);
					}
				}
			}
		}
		private void UpdateAttack()
		{
			if (forShow) return;
			if (Overwhelmed) return;
			if (attackCooldown > 0)
			{
				attackCooldown--;
				return;
			}
			if (!isAttacking && CheckForCloseInsects())
			{
				isAttacking = true;
				attackCounter = 15;
				attackCooldown = Random.Range(1, 10);
			}
			if (isAttacking)
			{
				attackCounter--;
				if (attackCounter == 8)
				{
					KillInsectsInRadius();
				}
				if (attackCounter <= 0)
				{
					isAttacking = false;
					for (int i = 0; i < mandibleCount; i++)
					{
						mandibleTargetAngles[i] = baseMandibleAngles[i];
					}
				}
			}
		}

		private void HandleRoomChange()
		{
			try
			{
				if (room != null && room.game != null && room.game.cameras != null)
				{
					foreach (var camera in room.game.cameras) if (camera != null) camera.ReplaceDrawable(this, null);
				}
			}
			catch (Exception ex)
			{
				Plugin.Logger?.Log(LogLevel.Error, $"Error handling room change: {ex.Message}");
			}
		}

		public override void Update(bool eu)
		{
			try
			{
				if (room == null || room.abstractRoom == null)
				{
					base.Update(eu);
					return;
				}
				if (abstractPhysicalObject != null && abstractPhysicalObject.Room != null && abstractPhysicalObject.Room.realizedRoom != room)
				{
					HandleRoomChange();
					return;
				}
				base.firstChunk.pos = room.MiddleOfTile(abstractPhysicalObject.pos.Tile);
				base.firstChunk.vel *= 0f;
				base.Update(eu);

				if (!forShow)
				{
					CheckForPuffBallEffect();
					UpdateStupor();
					UpdateAttack();
				}

				PhysicalObject detectedObject = null;
				float closestDist = 200f;
				closeCounter = Mathf.Max(closeCounter - 1, 0);
				hideCounter = Mathf.Max(hideCounter - 1, 0);
				flinch = Mathf.Max(flinch - 0.5f, 0f);

				bool hasCloseCreature = false;
				bool hasInsect = false;

				if (!forShow && room.abstractRoom.entities != null)
				{
					foreach (var entity in room.abstractRoom.entities)
					{
						if (entity is AbstractCreature abstractCreature && abstractCreature.realizedCreature != null &&
							!abstractCreature.realizedCreature.inShortcut &&
							room.VisualContact(base.firstChunk.pos, abstractCreature.realizedCreature.firstChunk.pos))
						{
							float dist = Vector2.Distance(base.firstChunk.pos, abstractCreature.realizedCreature.firstChunk.pos);

							if (IsInsectForLuring(abstractCreature))
							{
								hasInsect = true;
							}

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
				if (!forShow && !Overwhelmed)
				{
					soundCounter--;
					if (soundCounter <= 0 && (!hasCloseCreature || hasInsect) && UnityEngine.Random.value < 0.02f)
					{
						room.PlaySound(SoundID.Fly_Lure_Ruffled_By_Fly, base.firstChunk, false, 0.7f, 1.2f);
						room.InGameNoise(new InGameNoise(base.firstChunk.pos, 100f, this, 0.5f));
						soundCounter = UnityEngine.Random.Range(40, 120);
					}

					spiderLureCounter--;
					if (spiderLureCounter <= 0 && room.abstractRoom.creatures != null)
					{
						foreach (var abstractCreature in room.abstractRoom.creatures)
						{
							if (IsInsectForLuring(abstractCreature) && abstractCreature.realizedCreature != null)
							{
								var insect = abstractCreature.realizedCreature;

								if (Custom.DistLess(insect.firstChunk.pos, base.firstChunk.pos, 400f) && room.VisualContact(insect.firstChunk.pos, base.firstChunk.pos))
								{
									if (insect.abstractCreature.abstractAI != null)
									{
										WorldCoordinate fruitCoord = room.GetWorldCoordinate(firstChunk.pos);
										bool isReachable = insect.abstractCreature.abstractAI.RealAI.pathFinder.CoordinateReachableAndGetbackable(fruitCoord) ||
														   insect.abstractCreature.abstractAI.RealAI.pathFinder.CoordinateReachableAndGetbackable(fruitCoord + new IntVector2(0, -1)) ||
														   insect.abstractCreature.abstractAI.RealAI.pathFinder.CoordinateReachableAndGetbackable(fruitCoord + new IntVector2(0, -2));
										float threatLevel = insect.abstractCreature.abstractAI.RealAI.threatTracker.ThreatOfArea(fruitCoord, true);

										if (isReachable && threatLevel < 0.55f)
										{
											if (insect.abstractCreature.abstractAI.RealAI.threatTracker.ThreatOfArea(insect.room.GetWorldCoordinate(this.firstChunk.pos), true) < 0.55f)
											{
												insect.abstractCreature.abstractAI.SetDestination(new WorldCoordinate(
													base.abstractPhysicalObject.pos.room,
													base.abstractPhysicalObject.pos.x,
													base.abstractPhysicalObject.pos.y,
													base.abstractPhysicalObject.pos.abstractNode));
											}
										}
									}
								}
							}
						}
						spiderLureCounter = UnityEngine.Random.Range(80, 200);
					}

					if (detectedObject != null)
					{
						lookPoint = detectedObject.firstChunk.pos;
						bool objectIsClose = closestDist < 100f;
						closeCounter = UnityEngine.Random.Range(15, 30);

						if (objectIsClose && detectedObject is Weapon weapon && weapon.mode == Weapon.Mode.Thrown) flinch = UnityEngine.Random.Range(30, 60);
					}
				}
				if (!threadsOnly)
				{
					for (int i = 0; i < mandibleCount; i++)
					{
						mandibles[i].Update();
						float baseAngle = baseMandibleAngles[i];
						float flinchEffect = 0f;

						if (forShow) mandibleCurrentAngles[i] = baseMandibleAngles[i];
						else
						{
							if (Overwhelmed)
							{
								mandibleTargetAngles[i] = baseAngle + Mathf.Sin(Time.time * 5f + i) * 30f;
								mandibleCurrentAngles[i] = Mathf.Lerp(mandibleCurrentAngles[i], mandibleTargetAngles[i], 0.1f);
							}
							else if (isAttacking)
							{
								float attackOffset = 45f;

								if (baseAngle < 270f) mandibleTargetAngles[i] = baseAngle + attackOffset;
								else mandibleTargetAngles[i] = baseAngle - attackOffset;
								mandibleCurrentAngles[i] = Mathf.Lerp(mandibleCurrentAngles[i], mandibleTargetAngles[i], 0.4f);
							}
							else
							{
								if (flinch > 0f) flinchEffect = Mathf.Sin(flinch * 0.5f + i) * 15f;
								else if (closeCounter > 0)
								{
									float lookAngle = Custom.VecToDeg(lookDir);
									lookAngle = Mathf.Clamp(lookAngle, 180f, 360f);
									float angleDiff = Mathf.DeltaAngle(baseAngle, lookAngle);
									flinchEffect = Mathf.Clamp(angleDiff * 0.3f, -20f, 20f);
								}
								mandibleTargetAngles[i] = baseAngle + flinchEffect;
								mandibleCurrentAngles[i] = Mathf.Lerp(mandibleCurrentAngles[i], mandibleTargetAngles[i], 0.2f);
							}

							Vector2 targetPos = base.bodyChunks[0].pos + Custom.DegToVec(mandibleCurrentAngles[i]) * 6f * size;
							mandibles[i].ConnectToPoint(targetPos, 1f, false, 0.95f, base.bodyChunks[0].vel, 0.98f, 0.6f);
						}
					}
				}

				for (int i = 0; i < threadCount; i++)
				{
					float baseAngle = 180f + 180f * (i / (float)threadCount);
					Vector2 baseDir = Custom.DegToVec(baseAngle);

					if (segmentsPerThread > 0)
					{
						threads[i][0].Update();

						float baseSegmentLength = 15f;
						Vector2 targetPos = base.firstChunk.pos + baseDir * baseSegmentLength;
						Vector2 toTarget = targetPos - threads[i][0].pos;
						threads[i][0].vel += toTarget * 0.2f;
						threads[i][0].vel.y -= 0.01f;
					}

					for (int j = 1; j < segmentsPerThread; j++)
					{
						threads[i][j].Update();
						float desiredDist = 3f;
						Vector2 toPrev = threads[i][j - 1].pos - threads[i][j].pos;
						float currentDist = toPrev.magnitude;

						if (currentDist > 0f)
						{
							Vector2 desiredPos = threads[i][j - 1].pos - toPrev.normalized * desiredDist;
							Vector2 correction = (desiredPos - threads[i][j].pos) * 0.3f;
							threads[i][j].vel += correction;
						}

						threads[i][j].vel.y -= 0.1f * (1f + j * 0.2f);
						threads[i][j].vel *= 0.655f;

						if (threads[i][j].vel.magnitude > 5f) threads[i][j].vel = threads[i][j].vel.normalized * 5f;
					}
				}

				if (room != null)
				{
					for (int i = 0; i < threadCount; i++)
					{
						for (int j = 0; j < segmentsPerThread; j++)
						{
							var segment = threads[i][j];

							foreach (var abstractCreature in room.abstractRoom.creatures)
							{
								if (abstractCreature.realizedCreature != null && !abstractCreature.realizedCreature.dead)
								{
									var creature = abstractCreature.realizedCreature;
									foreach (var chunk in creature.bodyChunks)
									{
										if (Custom.DistLess(segment.pos, chunk.pos, chunk.rad + segment.rad + 5f))
										{
											Vector2 push = chunk.vel * 0.1f;
											segment.vel += push;

											for (int k = Mathf.Max(0, j - 2); k <= j; k++) threads[i][k].vel += push * 0.45f;
											break;
										}
									}
								}
							}

							for (int ui = 0; ui < room.updateList.Count; ui++)
							{
								var upd = room.updateList[ui];
								if (upd is Weapon weapon && weapon.mode == Weapon.Mode.Thrown)
								{
									foreach (var chunk in weapon.bodyChunks)
									{
										if (Custom.DistLess(segment.pos, chunk.pos, chunk.rad + segment.rad + 3f))
										{
											segment.vel += chunk.vel * 0.2f;
											break;
										}
									}
								}
							}
						}
					}
				}
				if (!threadsOnly)
				{
					for (int i = 0; i < flyLureCount; i++)
					{
						flyLures[i].Update();
						lureOscillations[i] += 0.1f;

						float baseAngle = 360f * (i / (float)flyLureCount) + 45f;
						float oscillation = Overwhelmed ? Mathf.Sin(lureOscillations[i] * 3f) * 8f : Mathf.Sin(lureOscillations[i]) * 3f;
						float currentAngle = baseAngle + oscillation;

						Vector2 targetPos = base.bodyChunks[0].pos + Custom.DegToVec(currentAngle) * 10f * size;
						flyLures[i].ConnectToPoint(targetPos, 8f, false, 0.2f, base.bodyChunks[0].vel, 0.3f, 0.05f);
					}

					if (lookDir.magnitude == 0f) lookDir = new Vector2(0f, -1f);
					lookDir = Vector2.Lerp(lookDir, Custom.DirVec(base.firstChunk.pos, lookPoint), 0.1f);
				}
			}
			catch (Exception ex) { Plugin.Logger?.Log(LogLevel.Error, $"Error in Spinip.Update: {ex.Message}"); }
		}

		public override void HitByWeapon(Weapon weapon)
		{
			base.HitByWeapon(weapon);
			if (forShow) return;
			flinch = 120f;

			for (int i = 0; i < threadCount; i++) for (int j = 0; j < segmentsPerThread; j++) threads[i][j].vel += Custom.RNV() * UnityEngine.Random.value * 10f;
			room.PlaySound(SoundID.Fly_Lure_Ruffled_By_Fly, base.firstChunk, false, 1.3f, 1.5f);
			room.InGameNoise(new InGameNoise(base.firstChunk.pos, 300f, this, 0.75f));
		}

		public void InitiateSprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam)
		{
			if (totalSprites <= 0) Plugin.Logger?.LogError($"Invalid totalSprites: {totalSprites}");

			sLeaser.sprites = new FSprite[totalSprites];
			sLeaser.sprites[0] = new FSprite("Circle20");
			sLeaser.sprites[0].scale = size;
			sLeaser.sprites[0].isVisible = !threadsOnly;

			for (int i = 0; i < mandibleCount; i++)
			{
				int spriteIndex = MandibleSprite(i);
				if (spriteIndex >= totalSprites)
				{
					Plugin.Logger?.LogError($"MandibleSprite index {spriteIndex} out of bounds (total: {totalSprites})");
					continue;
				}
				sLeaser.sprites[spriteIndex] = new FSprite("SpiderLeg0A");
				sLeaser.sprites[spriteIndex].scale = 2f * scale;
				sLeaser.sprites[spriteIndex].isVisible = !threadsOnly;
				sLeaser.sprites[spriteIndex + 1] = new CustomFSprite("SpiderLeg0B");
				sLeaser.sprites[spriteIndex + 1].scale = 2f * scale;
				sLeaser.sprites[spriteIndex + 1].isVisible = !threadsOnly;
			}
			for (int i = 0; i < threadCount; i++)
			{
				for (int j = 0; j < segmentsPerThread; j++)
				{
					int spriteIndex = ThreadSprite(i, j);
					if (spriteIndex >= totalSprites)
					{
						Plugin.Logger?.LogError($"ThreadSprite index {spriteIndex} out of bounds (total: {totalSprites})");
						continue;
					}
					sLeaser.sprites[spriteIndex] = new FSprite("LizardScaleA1");
					sLeaser.sprites[spriteIndex].anchorY = 0f;
				}
			}
			for (int i = 0; i < petals.Length; i++)
			{
				for (int j = 0; j < 2; j++)
				{
					int spriteIndex = PetalSprite(i, j);
					if (spriteIndex >= totalSprites)
					{
						Plugin.Logger?.LogError($"PetalSprite index {spriteIndex} out of bounds (total: {totalSprites})");
						continue;
					}
					sLeaser.sprites[spriteIndex] = new FSprite("SnailShell" + ((j == 0) ? "A" : "B"));
					sLeaser.sprites[spriteIndex].scaleX = size * 0.35f * petalWidth;
					sLeaser.sprites[spriteIndex].scaleY = 0.4f * size * petalLength;
					sLeaser.sprites[spriteIndex].anchorY = 0.25f;
					sLeaser.sprites[spriteIndex].isVisible = !threadsOnly;
				}
			}
			for (int i = 0; i < flyLureCount; i++)
			{
				int spriteIndex = MandibleSprite(i);
				if (spriteIndex >= totalSprites)
				{
					Plugin.Logger?.LogError($"LureSprite index {spriteIndex} out of bounds (total: {totalSprites})");
					continue;
				}
				sLeaser.sprites[spriteIndex] = new FSprite("Circle20");
				sLeaser.sprites[spriteIndex].scale = 0.4f * scale;
				sLeaser.sprites[spriteIndex].isVisible = !threadsOnly;
				sLeaser.sprites[spriteIndex + 1] = new FSprite("Circle20");
				sLeaser.sprites[spriteIndex + 1].scale = 0.2f * scale;
				sLeaser.sprites[spriteIndex + 1].isVisible = !threadsOnly;
			}

			AddToContainer(sLeaser, rCam, null);
		}
		public void DrawSprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, float timeStacker, Vector2 camPos)
		{
			if (base.slatedForDeletetion || room == null || rCam.room != room || this.room == null)
			{
				try
				{
					if (sLeaser != null && sLeaser.sprites != null)
					{
						for (int i = 0; i < sLeaser.sprites.Length; i++) if (sLeaser.sprites[i] != null) sLeaser.sprites[i].RemoveFromContainer();
						sLeaser.sprites = null;
					}
				}
				catch (Exception ex) { Plugin.Logger?.Log(LogLevel.Error, $"Error in Spinip DrawSprites cleanup: {ex.Message}"); }
				return;
			}
			if (sLeaser?.sprites == null || base.bodyChunks == null || base.bodyChunks.Length == 0 ||
				base.bodyChunks[0] == null || mandibles == null || threads == null || flyLures == null)
			{
				Plugin.Logger?.Log(LogLevel.Debug, "[DrawSprites Spinip] Critical components are null, skipping draw");
				return;
			}

			try
			{
				Vector2 bodyPos = Vector2.Lerp(base.bodyChunks[0].lastPos, base.bodyChunks[0].pos, timeStacker);
				RoomPalette palette = rCam.currentPalette;
				if (sLeaser.sprites[0] != null)
				{
					sLeaser.sprites[0].isVisible = !threadsOnly;
					sLeaser.sprites[0].x = bodyPos.x - camPos.x;
					sLeaser.sprites[0].y = bodyPos.y - camPos.y;
					sLeaser.sprites[0].color = Overwhelmed ?
						Color.Lerp(Color.Lerp(new Color(0.5f, 0.3f, 0.6f), plantColor, 0.5f), palette.blackColor, glowFactor) :
						Color.Lerp(Color.Lerp(new Color(0.3f, 0.2f, 0.1f), plantColor, 0.5f), palette.blackColor, glowFactor);
				}

				for (int i = 0; i < mandibleCount; i++)
				{
					if (mandibles[i] == null) continue;
					if (MandibleSprite(i) >= sLeaser.sprites.Length || MandibleSprite(i) + 1 >= sLeaser.sprites.Length) continue;

					Vector2 mandiblePos = Vector2.Lerp(mandibles[i].lastPos, mandibles[i].pos, timeStacker);
					Vector2 attachPoint = bodyPos;

					float flipDir = Mathf.Sign(mandibleCurrentAngles[i] - 180f);
					Vector2 middlePoint = Custom.InverseKinematic(attachPoint, mandiblePos, 6f, 6f, flipDir);

					if (sLeaser.sprites[MandibleSprite(i)] != null)
					{
						sLeaser.sprites[MandibleSprite(i)].isVisible = !threadsOnly;
						sLeaser.sprites[MandibleSprite(i)].x = attachPoint.x - camPos.x;
						sLeaser.sprites[MandibleSprite(i)].y = attachPoint.y - camPos.y;
						sLeaser.sprites[MandibleSprite(i)].rotation = Custom.AimFromOneVectorToAnother(attachPoint, middlePoint);
						sLeaser.sprites[MandibleSprite(i)].scaleY = Vector2.Distance(attachPoint, middlePoint) / sLeaser.sprites[MandibleSprite(i)].element.sourcePixelSize.y;
						sLeaser.sprites[MandibleSprite(i)].anchorY = 0f;
						sLeaser.sprites[MandibleSprite(i)].scaleX = -flipDir;
						sLeaser.sprites[MandibleSprite(i)].color = palette.blackColor;

						if (sLeaser.sprites[MandibleSprite(i) + 1] != null)
						{
							if (sLeaser.sprites[MandibleSprite(i) + 1] is CustomFSprite mandibleTip)
							{
								mandibleTip.isVisible = !threadsOnly;
								Vector2 perp = Custom.PerpendicularVector(middlePoint, mandiblePos);
								float width = 4.5f * size;
								mandibleTip.MoveVertice(0, mandiblePos + perp * width - camPos);
								mandibleTip.MoveVertice(1, mandiblePos - perp * width - camPos);
								mandibleTip.MoveVertice(2, middlePoint - perp * width * 0.5f - camPos);
								mandibleTip.MoveVertice(3, middlePoint + perp * width * 0.5f - camPos);
								Color baseColor = Overwhelmed ?
									Color.Lerp(Color.Lerp(new Color(0.5f, 0.3f, 0.6f), plantColor, 0.5f), palette.blackColor, glowFactor) :
									Color.Lerp(Color.Lerp(new Color(0.3f, 0.2f, 0.1f), plantColor, 0.5f), palette.blackColor, glowFactor);
								Color tipColor = Overwhelmed ?
									Color.Lerp(Color.Lerp(new Color(0.8f, 0.6f, 0.9f), plantColor, 0.5f), palette.blackColor, glowFactor) :
									Color.Lerp(Color.Lerp(new Color(0.5f, 0.4f, 0.3f), plantColor, 0.5f), palette.blackColor, glowFactor);
								mandibleTip.verticeColors[0] = tipColor;
								mandibleTip.verticeColors[1] = tipColor;
								mandibleTip.verticeColors[2] = baseColor;
								mandibleTip.verticeColors[3] = baseColor;
							}
						}
					}
				}
				for (int i = 0; i < threadCount; i++)
				{
					Vector2 currentSegmentPos = bodyPos;
					for (int j = 0; j < segmentsPerThread; j++)
					{
						if (threads[i] == null || threads[i][j] == null) continue;
						if (sLeaser.sprites[ThreadSprite(i, j)] == null) continue;

						if (sLeaser.sprites[ThreadSprite(i, j)] != null)
						{
							Vector2 segmentPos = Vector2.Lerp(threads[i][j].lastPos, threads[i][j].pos, timeStacker);
							sLeaser.sprites[ThreadSprite(i, j)].x = currentSegmentPos.x - camPos.x;
							sLeaser.sprites[ThreadSprite(i, j)].y = currentSegmentPos.y - camPos.y;
							sLeaser.sprites[ThreadSprite(i, j)].rotation = Custom.AimFromOneVectorToAnother(currentSegmentPos, segmentPos);
							sLeaser.sprites[ThreadSprite(i, j)].scaleY = Vector2.Distance(currentSegmentPos, segmentPos) / sLeaser.sprites[ThreadSprite(i, j)].element.sourcePixelSize.y;

							float thicknessGradient = 1f - (j / (float)(segmentsPerThread - 1));
							sLeaser.sprites[ThreadSprite(i, j)].scaleX = Mathf.Lerp(1f, 3f, thicknessGradient) * scale;

							float colorGradient = j / (float)(segmentsPerThread - 1);
							Color threadColor = Overwhelmed ?
								Color.Lerp(Color.Lerp(new Color(0.3f, 0.1f, 0.4f), plantColor, 0.5f), palette.blackColor, colorGradient * 0.6f) :
								Color.Lerp(Color.Lerp(new Color(0.1f, 0.3f, 0.1f), plantColor, 0.5f), palette.blackColor, colorGradient * 0.6f);
							sLeaser.sprites[ThreadSprite(i, j)].color = threadColor;

							currentSegmentPos = segmentPos;
						}
					}
				}
				for (int i = 0; i < petals.Length; i++)
				{
					for (int l = 0; l < 2; l++)
					{
						int spriteIndex = PetalSprite(i, l);
						if (spriteIndex >= sLeaser.sprites.Length || sLeaser.sprites[spriteIndex] == null) continue;

						sLeaser.sprites[spriteIndex].isVisible = !threadsOnly;
						sLeaser.sprites[spriteIndex].color = (l == 0) ? dropColor1 : dropColor2;

						float angle = 360f * (i / (float)petals.Length) + petalOffset;
						sLeaser.sprites[spriteIndex].SetPosition(base.firstChunk.pos + Custom.DegToVec(angle) * 6f * size - camPos);
						sLeaser.sprites[spriteIndex].rotation = angle;
						sLeaser.sprites[spriteIndex].scaleX = size * 0.35f * petalWidth;
						sLeaser.sprites[spriteIndex].scaleY = 0.4f * size * petalLength;
					}
				}
				for (int i = 0; i < flyLureCount; i++)
				{
					Vector2 lurePos = Vector2.Lerp(flyLures[i].lastPos, flyLures[i].pos, timeStacker);

					if (sLeaser.sprites[LureSprite(i)] != null)
					{
						sLeaser.sprites[LureSprite(i)].isVisible = !threadsOnly;
						sLeaser.sprites[LureSprite(i)].x = lurePos.x - camPos.x;
						sLeaser.sprites[LureSprite(i)].y = lurePos.y - camPos.y;
						sLeaser.sprites[LureSprite(i)].color = Overwhelmed ?
							Color.Lerp(Color.Lerp(new Color(0.8f, 0.3f, 1f), plantColor, 0.5f), palette.fogColor, glowFactor) :
							Color.Lerp(Color.Lerp(new Color(1f, 0.9f, 0.3f), plantColor, 0.5f), palette.fogColor, glowFactor);
					}

					if (sLeaser.sprites[LureSprite(i) + 1] != null)
					{
						sLeaser.sprites[LureSprite(i) + 1].isVisible = !threadsOnly;
						sLeaser.sprites[LureSprite(i) + 1].x = lurePos.x - camPos.x;
						sLeaser.sprites[LureSprite(i) + 1].y = lurePos.y - camPos.y;
						sLeaser.sprites[LureSprite(i) + 1].color = Overwhelmed ?
							Color.Lerp(Color.Lerp(new Color(1f, 0.3f, 0f), plantColor, 0.5f), palette.blackColor, glowFactor) :
							Color.Lerp(Color.Lerp(new Color(1f, 0.5f, 0f), plantColor, 0.5f), palette.blackColor, glowFactor);
					}
				}
			}
			catch (Exception ex)
			{
				Plugin.Logger?.Log(LogLevel.Error, $"Error in Spinip.DrawSprites: {ex.Message}");

				try { if (sLeaser?.sprites != null) for (int i = 0; i < sLeaser.sprites.Length; i++) if (sLeaser.sprites[i] != null) sLeaser.sprites[i].isVisible = false; }
				catch (Exception cleanupEx) { Plugin.Logger?.Log(LogLevel.Error, $"Error in Spinip.DrawSprites error cleanup: {cleanupEx.Message}"); }
			}
		}
		public void ApplyPalette(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, RoomPalette palette)
		{
			dropColor1 = Color.Lerp(Color.Lerp(Color.Lerp((new Color(1f, 1f, 1f) - palette.texture.GetPixel(30, 2)).CloneWithNewAlpha(1f), palette.blackColor, 0.3f), rCam.PixelColorAtCoordinate(base.firstChunk.pos), 0.1f), palette.blackColor, rCam.room.Darkness(base.firstChunk.pos));
			dropColor2 = Color.Lerp(Color.Lerp(Color.Lerp(palette.texture.GetPixel(30, 2), palette.blackColor, 0.3f), rCam.PixelColorAtCoordinate(base.firstChunk.pos), 0.1f), palette.blackColor, rCam.room.Darkness(base.firstChunk.pos));
			dropColor3 = Color.Lerp(Color.Lerp(rCam.PixelColorAtCoordinate(base.firstChunk.pos), palette.blackColor, 0.25f * 0.35f), palette.blackColor, rCam.room.Darkness(base.firstChunk.pos));
		}
		public void AddToContainer(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, FContainer newContatiner)
		{
			try
			{
				if (newContatiner == null)
				{
					newContatiner = rCam.ReturnFContainer("Background");
				}

				if (newContatiner == null)
				{
					Plugin.Logger?.Log(LogLevel.Warning, "AddToContainer: FContainer is null");
					return;
				}

				if (sLeaser?.sprites == null)
				{
					Plugin.Logger?.Log(LogLevel.Warning, "AddToContainer: sLeaser or sprites is null");
					return;
				}

				for (int i = 0; i < sLeaser.sprites.Length; i++)
				{
					if (sLeaser.sprites[i] != null)
					{
						newContatiner.AddChild(sLeaser.sprites[i]);
					}
					else
					{
						Plugin.Logger?.Log(LogLevel.Warning, $"AddToContainer: Sprite at index {i} is null");
					}
				}
			}
			catch (Exception ex)
			{
				Plugin.Logger?.Log(LogLevel.Error, $"AddToContainer error: {ex.Message}");
			}
		}

		public override void Destroy()
		{
			try
			{
				if (room != null && room.game != null && room.game.cameras != null)
				{
					for (int i = 0; i < room.game.cameras.Length; i++)
					{
						var camera = room.game.cameras[i];
						if (camera == null) continue;
						camera.ReplaceDrawable(this, null);
					}
				}

				ClearAllComponentReferences();
			}
			catch (Exception ex)
			{
				Plugin.Logger?.Log(LogLevel.Error, $"Error in Spinip.Destroy: {ex.Message}");
			}

			base.Destroy();
		}
		private void ClearAllComponentReferences()
		{
			try
			{
				if (threads != null)
				{
					for (int i = 0; i < threads.Length; i++) threads[i] = null;
					threads = null;
				}
				if (mandibles != null)
				{
					for (int i = 0; i < mandibles.Length; i++) mandibles[i] = null;
					mandibles = null;
				}
				if (flyLures != null)
				{
					for (int i = 0; i < flyLures.Length; i++) flyLures[i] = null;
					flyLures = null;
				}

				mandibleTargetAngles = null;
				mandibleCurrentAngles = null;
				baseMandibleAngles = null;
				lureOscillations = null;
				petals = null;
			}
			catch (Exception ex) { Plugin.Logger?.Log(LogLevel.Error, $"Error clearing component references: {ex.Message}"); }
		}
	}
}