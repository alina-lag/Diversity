using MoreSlugcats;
using RWCustom;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Watcher;
using Random = UnityEngine.Random;

namespace Diversity
{
	public class SilkNeedle : Weapon, IDrawable
	{
		public new class Mode : ExtEnum<Mode>
		{
			public static readonly Mode Free = new Mode("Free", register: true);
			public static readonly Mode Shot = new Mode("Shot", register: true);
			public static readonly Mode StuckInChunk = new Mode("StuckInChunk", register: true);
			public static readonly Mode StuckInTerrain = new Mode("StuckInTerrain", register: true);
			public Mode(string value, bool register = false) : base(value, register) { }
		}
		public class SilkNeedleStick : AbstractPhysicalObject.AbstractObjectStick
		{
			public SilkNeedleStick(AbstractPhysicalObject maggot, AbstractPhysicalObject stickIn) : base(maggot, stickIn) { }

			public override string SaveToString(int roomIndex) => roomIndex + "<stkA>gripStk<stkA>" + A.ID.ToString() + "<stkA>" + B.ID.ToString();
		}
		public class Umbilical : CosmeticSprite
		{
			public Vector2[,] points;
			internal SilkNeedle needle;
			private Player player;

			private Color fogColor;
			private Color threadCol;
			private Color blackColor;

			private bool needleEndDetached = false;

			public Umbilical(Room room, SilkNeedle needle, Player player, Vector2 shootVel)
			{
				base.room = room;
				this.needle = needle;
				this.player = player;
				points = new Vector2[UnityEngine.Random.Range(7, 12), 4];
				for (int i = 0; i < points.GetLength(0); i++)
				{
					points[i, 0] = player.mainBodyChunk.pos + Custom.RNV();
					points[i, 1] = player.mainBodyChunk.pos;
					points[i, 2] = shootVel * 0.3f * UnityEngine.Random.value + Custom.RNV() * UnityEngine.Random.value * 1.5f;
					points[i, 3] = new Vector2(200f, Mathf.Lerp(300f, 500f, Mathf.Pow(UnityEngine.Random.value, 0.3f)));
				}
			}

			private float LifeOfSegment(int i)
			{
				if (i > 0) return Mathf.Min(points[i, 3].x, points[i - 1, 3].x);
				return points[i, 3].x;
			}

			public override void Update(bool eu)
			{
				base.Update(eu);
				if (needle == null || needle.slatedForDeletetion || player == null)
				{
					Destroy();
					return;
				}

				bool needleEndAttached = needle.Stuck && !needle.slatedForDeletetion && needle.isSucking;
				if (!needleEndAttached && !needleEndDetached) needleEndDetached = true;

				// Обновление физики для всех точек, КРОМЕ закрепленных концов
				for (int i = 1; i < points.GetLength(0) - 1; i++)
				{
					if (LifeOfSegment(i) <= 0f) continue;
					points[i, 1] = points[i, 0];
					points[i, 0] += points[i, 2];
					points[i, 2] *= 0.95f;
					points[i, 2].y -= (1 - room.gravity) * (LifeOfSegment(i) / 200f);
				}
				// Применяем ограничения расстояния (verlet integration)
				for (int iteration = 0; iteration < 3; iteration++)
				{
					if (LifeOfSegment(0) > 0f && player?.mainBodyChunk != null)
					{
						points[0, 0] = player.mainBodyChunk.pos;
						points[0, 2] = Vector2.zero;
					}

					if (!needleEndDetached && needleEndAttached && LifeOfSegment(points.GetLength(0) - 1) > 0f)
					{
						points[points.GetLength(0) - 1, 0] = needle.firstChunk.pos;
						points[points.GetLength(0) - 1, 2] = Vector2.zero;
					}

					for (int i = 0; i < points.GetLength(0) - 1; i++)
					{
						if (LifeOfSegment(i) <= 0f || LifeOfSegment(i + 1) <= 0f) continue;

						Vector2 dir = points[i + 1, 0] - points[i, 0];
						float dist = dir.magnitude;

						if (dist > 0.001f)
						{
							float error = dist - 7f;
							Vector2 correction = dir.normalized * (error * 0.5f);

							if (i > 0 || LifeOfSegment(0) <= 0f)
							{
								points[i, 0] += correction * 0.2f;
								points[i, 2] += correction * 0.2f * 0.5f;
							}
							if (i + 1 < points.GetLength(0) - 1 || needleEndDetached)
							{
								points[i + 1, 0] -= correction * 0.2f;
								points[i + 1, 2] -= correction * 0.2f * 0.5f;
							}
						}
					}
				}

				for (int i = 1; i < points.GetLength(0) - 1; i++)
				{
					if (LifeOfSegment(i) <= 0f) continue;

					if (room.GetTile(points[i, 0]).Solid)
					{
						SharedPhysics.TerrainCollisionData cd = new SharedPhysics.TerrainCollisionData(points[i, 0], points[i, 1], points[i, 2], 1f, default, true);

						cd = SharedPhysics.HorizontalCollision(room, cd);
						cd = SharedPhysics.VerticalCollision(room, cd);

						points[i, 0] = cd.pos;
						points[i, 2] = cd.vel * 0.5f;
					}
				}

				if (needle.suckTimer == 1f) room.PlaySound(SoundID.Bullet_Drip_Strike, needle.firstChunk.pos, 1f, 1.5f);
				if (needleEndDetached && !needle.isSucking)
				{
					for (int i = 0; i < points.GetLength(0); i++)
					{
						points[i, 3].x = Mathf.Lerp(points[i, 3].x, 0f, 0.05f);
						if (points[i, 3].x <= 1f)
						{
							Destroy();
							return;
						}
					}
				}
			}

			public override void InitiateSprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam)
			{
				sLeaser.sprites = new FSprite[1];
				TriangleMesh mesh = TriangleMesh.MakeLongMesh(points.GetLength(0), false, true);
				mesh.verticeColors = new Color[points.GetLength(0) * 4];
				sLeaser.sprites[0] = mesh;
				AddToContainer(sLeaser, rCam, null);
			}
			public override void DrawSprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, float timeStacker, Vector2 camPos)
			{
				if (needle == null)
				{
					sLeaser.CleanSpritesAndRemove();
					return;
				}

				Vector2 start = LifeOfSegment(0) > 0f && player != null
					? Vector2.Lerp(player.mainBodyChunk.lastPos, player.mainBodyChunk.pos, timeStacker) : Vector2.Lerp(points[0, 1], points[0, 0], timeStacker);

				float prevWidth = 0f;

				for (int i = 0; i < points.GetLength(0); i++)
				{
					float t = Mathf.InverseLerp(0f, points.GetLength(0) - 1, i);
					float life = LifeOfSegment(i);
					if (i < points.GetLength(0) - 1) life = Mathf.Min(life, LifeOfSegment(i + 1));

					float width = 0.01f * life;
					Vector2 point = Vector2.Lerp(points[i, 1], points[i, 0], timeStacker);

					if (i == 0 && LifeOfSegment(0) > 0f) point = start;
					else if (i == points.GetLength(0) - 1 && LifeOfSegment(i) > 0f && needle.Stuck) point = Vector2.Lerp(needle.firstChunk.lastPos, needle.firstChunk.pos, timeStacker);

					Vector2 perp = Custom.PerpendicularVector((point - start).normalized);
					var mesh = sLeaser.sprites[0] as TriangleMesh;
					Vector2 mid = (start + point) / 2f;

					mesh.MoveVertice(i * 4 + 0, mid - perp * (width + prevWidth) * 0.25f - camPos);
					mesh.MoveVertice(i * 4 + 1, mid + perp * (width + prevWidth) * 0.25f - camPos);
					mesh.MoveVertice(i * 4 + 2, point - perp * width * 0.5f - camPos);
					mesh.MoveVertice(i * 4 + 3, point + perp * width * 0.5f - camPos);

					Color color = Color.Lerp(
						new Color(0.95f, 0.3f, 0.2f),   // Красный у рта
						new Color(0.8f, 0.5f, 0.3f),    // Тёмно-золотой у иглы
						t);

					if (room.Darkness(point) > 0.2f) color = Color.Lerp(color, blackColor, room.DarknessOfPoint(rCam, point));
					for (int j = 0; j < 4; j++) mesh.verticeColors[i * 4 + j] = color;

					start = point;
					prevWidth = width;
				}

				if (slatedForDeletetion || room != rCam.room) sLeaser.CleanSpritesAndRemove();
			}
			public override void ApplyPalette(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, RoomPalette palette)
			{
				blackColor = palette.blackColor;
				fogColor = palette.fogColor;
				threadCol = Color.Lerp(threadCol, palette.fogColor, 0.2f);
			}

			public override void Destroy()
			{
				base.Destroy();
				needle = null;
				player = null;
			}
		}
		private static class CGElectricArcHelper
		{
			private static Type _sparkType;
			private static Type _arcType;
			private static bool _typesResolved = false;

			static CGElectricArcHelper()
			{
				try
				{
					var assembly = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name.Contains("CGElectricArcs") || a.GetTypes().Any(t => t.Name == "CGElectricArcs"));

					if (assembly != null)
					{
						_arcType = assembly.GetTypes().FirstOrDefault(t => t.Name == "CGElectricArc");
						_sparkType = assembly.GetTypes().FirstOrDefault(t => t.Name == "Spark" && t.DeclaringType?.Name == "CGElectricArc");

						_typesResolved = _arcType != null && _sparkType != null;

						if (_typesResolved) Plugin.Logger?.LogDebug("CGElectricArc types resolved successfully");
					}
				}
				catch (Exception e) { Plugin.Logger?.LogError($"Failed to resolve CGElectricArc types: {e}"); }
			}

			public static bool IsSpark(object obj)
			{
				return _typesResolved && obj != null && _sparkType.IsAssignableFrom(obj.GetType());
			}
			public static Vector2? GetSparkStart(object spark)
			{
				if (!_typesResolved || spark == null) return null;

				try
				{
					var field = _sparkType.GetField("start", BindingFlags.Public | BindingFlags.Instance);
					if (field != null && field.GetValue(spark) is Vector2 start) return start;

					var prop = _sparkType.GetProperty("start", BindingFlags.Public | BindingFlags.Instance);
					if (prop != null && prop.GetValue(spark) is Vector2 startProp) return startProp;
				}
				catch (Exception e) { Plugin.Logger?.LogError($"Error getting spark start: {e}"); }

				return null;
			}
			public static Vector2? GetSparkStop(object spark)
			{
				if (!_typesResolved || spark == null) return null;

				try
				{
					var field = _sparkType.GetField("stop", BindingFlags.Public | BindingFlags.Instance);
					if (field != null && field.GetValue(spark) is Vector2 stop) return stop;

					var prop = _sparkType.GetProperty("stop", BindingFlags.Public | BindingFlags.Instance);
					if (prop != null && prop.GetValue(spark) is Vector2 stopProp) return stopProp;
				}
				catch (Exception e) { Plugin.Logger?.LogError($"Error getting spark stop: {e}"); }

				return null;
			}
			public static object[] GetSparkNodes(object spark)
			{
				if (!_typesResolved || spark == null) return Array.Empty<object>();

				try
				{
					var field = _sparkType.GetField("nodes", BindingFlags.NonPublic | BindingFlags.Instance);
					if (field != null && field.GetValue(spark) is Array nodes) return nodes.Cast<object>().ToArray();
				}
				catch (Exception e) { Plugin.Logger?.LogError($"Error getting spark nodes: {e}"); }

				return Array.Empty<object>();
			}
			public static Vector2? GetNodePos(object node)
			{
				if (node == null) return null;

				try
				{
					var field = node.GetType().GetField("pos", BindingFlags.Public | BindingFlags.Instance);
					if (field != null && field.GetValue(node) is Vector2 pos) return pos;
				}
				catch (Exception e) { Plugin.Logger?.LogError($"Error getting node pos: {e}"); }

				return null;
			}
		}

		private int meshSegs = 9;
		public Creature shotBy;

		public Vector2[,] body;
		private Vector2 wiggleDir;
		private Vector2 wiggleGetToDir;
		public Vector2 stuckPos;
		public Vector2 stuckDir;
		public Vector2 needleDir;
		public Vector2 lastSilkNeedleDir;

		public new Mode mode;
		public BodyChunk stuckInChunk;
		private SharedPhysics.TerrainCollisionData scratchTerrainCollisionData;
		private float darkness;
		private float lastDarkness;
		private float sizeFac;
		private Color redColor;

		public int damageCounter;
		public int suckTimer = 0;
		public bool isSucking = false;
		private float[,] originalSquirmData;
		public bool hasFedOnCreature = false;
		public Color fedBloodColor = new Color(0.7f, 0.1f, 0.1f);

		public List<PlacedObject> noSpearStickZones;
		public bool Stuck => mode == Mode.StuckInTerrain || mode == Mode.StuckInChunk;

		public Vector2 StuckInChunkPos(BodyChunk chunk)
		{
			if (chunk.owner is Player && chunk.owner.graphicsModule != null) return (chunk.owner.graphicsModule as PlayerGraphics).drawPositions[chunk.index, 0];
			return chunk.pos;
		}

		public SilkNeedle(AbstractPhysicalObject abstrObj, World world) : base(abstrObj, world)
		{
			UnityEngine.Random.State state = UnityEngine.Random.state;
			UnityEngine.Random.InitState(abstractPhysicalObject.ID.RandomSeed);
			sizeFac = Custom.ClampedRandomVariation(0.8f, 0.2f, 0.5f);
			UnityEngine.Random.state = state;
			base.bodyChunks = new BodyChunk[1];
			base.bodyChunks[0] = new BodyChunk(this, 0, default(Vector2), 2.6f * sizeFac, 0.1f);
			bodyChunkConnections = new BodyChunkConnection[0];
			base.airFriction = 0.999f;
			base.gravity = 0.5f;
			bounce = 0.1f;
			surfaceFriction = 0.3f;
			collisionLayer = 0;
			base.waterFriction = 1f;
			base.buoyancy = 0.97f;
			base.canBeHitByWeapons = true;
			base.CollideWithObjects = true;
			body = new Vector2[2, 3];
			damageCounter = 80;
			ResetBody(Custom.RNV());
			wiggleGetToDir = Custom.RNV() * UnityEngine.Random.value;
			wiggleDir = wiggleGetToDir;
			mode = Mode.Free;
			needleDir = Custom.RNV();
			lastSilkNeedleDir = needleDir;
			noSpearStickZones = new List<PlacedObject>();
		}

		public void ResetBody(Vector2 dr)
		{
			for (int i = 0; i < body.GetLength(0); i++)
			{
				body[i, 0] = firstChunk.pos - dr * i * 2f;
				body[i, 1] = body[i, 0];
				body[i, 2] *= 0f;
			}
		}
		public void Shoot(Vector2 pos, Vector2 dir, Creature shotBy)
		{
			base.firstChunk.HardSetPosition(pos);
			base.firstChunk.vel = dir * 100f;
			base.firstChunk.lastPos = pos;
			base.firstChunk.lastLastPos = pos;

			ResetBody(dir);
			for (int i = 0; i < body.GetLength(0); i++) body[i, 1] = body[i, 0];
			ChangeMode(Mode.Shot);

			this.shotBy = shotBy;
			needleDir = dir;
			lastSilkNeedleDir = dir;

			room.PlaySound(SoundID.Dart_Maggot_Whizz_By, base.firstChunk);
			if (shotBy is Player) room.AddObject(new Umbilical(room, this, shotBy as Player, base.firstChunk.vel));
			for (int num = UnityEngine.Random.Range(0, 5); num >= 0; num--)
			{
				room.AddObject(new WaterDrip(pos, dir * UnityEngine.Random.value * 15f + Custom.RNV() * UnityEngine.Random.value * 5f, waterColor: false));
			}
		}
		public void ChangeMode(Mode newMode)
		{
			base.CollideWithTerrain = newMode == Mode.Free;
			mode = newMode;
		}

		public override void Update(bool eu)
		{
			if (room == null) return;

			if (mode != Mode.StuckInChunk && hasFedOnCreature) hasFedOnCreature = false;

			lastSilkNeedleDir = needleDir;
			canBeHitByWeapons = mode != Mode.StuckInChunk;

			if (isSucking && mode == Mode.StuckInChunk)
			{
				suckTimer--;
				if (suckTimer <= 0) isSucking = false;
			}

			if (mode != Mode.Shot)
			{
				base.Update(eu);
				NormalUpdate();
			}

			if (mode == Mode.Shot) ShotUpdate();
			else if (mode == Mode.StuckInChunk)
			{
				needleDir = Custom.RotateAroundOrigo(stuckDir, Custom.VecToDeg(stuckInChunk.Rotation));
				base.firstChunk.pos = StuckInChunkPos(stuckInChunk) + Custom.RotateAroundOrigo(stuckPos, Custom.VecToDeg(stuckInChunk.Rotation));
				base.firstChunk.vel *= 0f;
				if (damageCounter > 0)
				{
					damageCounter--;
					int num = 0;
					for (int i = 0; i < stuckInChunk.owner.abstractPhysicalObject.stuckObjects.Count; i++)
					{
						if (stuckInChunk.owner.abstractPhysicalObject.stuckObjects[i] is SilkNeedleStick) num++;
					}
					if (stuckInChunk.owner is Creature creature) creature.stun = Math.Max(creature.stun, 40 * (2 + 3 * Custom.IntClamp(num, 1, 5)));
				}
			}
			else if (mode == Mode.StuckInTerrain)
			{
				needleDir = stuckDir;
				base.firstChunk.pos = stuckPos;
				base.firstChunk.vel *= 0f;
			}

			if (mode == Mode.StuckInChunk && (stuckInChunk.owner.slatedForDeletetion || stuckInChunk.owner == null)) Unstuck();

			if (!Stuck && (base.firstChunk.pos.x < -100f || base.firstChunk.pos.x > room.PixelWidth + 100f || base.firstChunk.pos.y < -100f)) Destroy();
		}

		public override void HitByWeapon(Weapon weapon)
		{
			base.HitByWeapon(weapon);
			if (mode == Mode.Shot)
			{
				ChangeMode(Mode.Free);
				base.firstChunk.vel = Vector2.Lerp(base.firstChunk.vel, weapon.firstChunk.vel, 0.6f);
			}
		}

		public void ShotUpdate()
		{
			base.firstChunk.lastLastPos = base.firstChunk.lastPos;
			base.firstChunk.lastPos = base.firstChunk.pos;
			for (int i = 0; i < body.GetLength(0); i++)
			{
				body[i, 1] = body[i, 0];
				body[i, 2] = base.firstChunk.vel * 0.5f;
			}

			body[0, 0] = Vector2.Lerp(body[0, 0], (base.firstChunk.lastPos + base.firstChunk.pos) / 2f,
				Mathf.InverseLerp(0f, 50f, Vector2.Distance((base.firstChunk.lastPos + base.firstChunk.pos) / 2f, body[0, 0])));
			body[1, 0] = Vector2.Lerp(body[1, 0], (base.firstChunk.lastLastPos + base.firstChunk.lastPos) / 2f,
				Mathf.InverseLerp(0f, 50f, Vector2.Distance((base.firstChunk.lastLastPos + base.firstChunk.lastPos) / 2f, body[1, 0])));

			Vector2 pos = base.firstChunk.pos;
			Vector2 vector = base.firstChunk.pos + base.firstChunk.vel;
			needleDir = Custom.DirVec(pos, vector);
			FloatRect? floatRect = SharedPhysics.ExactTerrainRayTrace(room, pos, vector);
			Vector2 vector2 = default(Vector2);
			if (floatRect.HasValue) vector2 = new Vector2(floatRect.Value.left, floatRect.Value.bottom);
			Vector2 pos2 = vector;
			SharedPhysics.CollisionResult collisionResult = SharedPhysics.TraceProjectileAgainstBodyChunks(null, room, pos, ref pos2, 1f, 1, shotBy, hitAppendages: false);
			if (floatRect.HasValue && collisionResult.chunk != null)
			{
				if (Vector2.Distance(pos, vector2) < Vector2.Distance(pos, collisionResult.collisionPoint)) collisionResult.chunk = null;
				else floatRect = null;
			}

			if (floatRect.HasValue)
			{
				if (Vector2.Dot(Custom.DirVec(pos, vector), new Vector2(floatRect.Value.right, floatRect.Value.top)) > 0.5f)
				{
					stuckPos = vector2 + Custom.DirVec(vector, pos) * 15f;
					stuckDir = Custom.DirVec(pos, vector);
					base.firstChunk.pos = stuckPos;
					room.PlaySound(SoundID.Dart_Maggot_Stick_In_Wall, base.firstChunk);
					ChangeMode(Mode.StuckInTerrain);
				}
				else
				{
					if (floatRect.Value.right != 0f) base.firstChunk.vel.x = Mathf.Abs(base.firstChunk.vel.x) * Mathf.Sign(floatRect.Value.right) * -1f;
					if (floatRect.Value.top != 0f) base.firstChunk.vel.y = Mathf.Abs(base.firstChunk.vel.y) * Mathf.Sign(floatRect.Value.top) * -1f;

					base.firstChunk.pos = vector2 + Custom.DirVec(vector, pos) * 15f;
					room.PlaySound(SoundID.Dart_Maggot_Bounce_Off_Wall, base.firstChunk);
					ChangeMode(Mode.Free);
				}
			}
			else if (collisionResult.chunk != null)
			{
				IntVector2 tilePos = room.GetTilePosition(firstChunk.pos);
				base.firstChunk.pos = collisionResult.collisionPoint + Custom.DirVec(vector, pos) * 11f;
				stuckPos = Custom.RotateAroundOrigo(base.firstChunk.pos - StuckInChunkPos(collisionResult.chunk), 0f - Custom.VecToDeg(collisionResult.chunk.Rotation));
				stuckDir = Custom.RotateAroundOrigo(Custom.DirVec(pos, vector), 0f - Custom.VecToDeg(collisionResult.chunk.Rotation));
				stuckInChunk = collisionResult.chunk;
				if (stuckInChunk.owner is Creature creature && creature != null)
				{
					Player player = shotBy as Player;
					creature.Violence(base.firstChunk, Custom.DirVec(pos, vector) * 3f, stuckInChunk, null, Creature.DamageType.Stab, 0.07f, 0);

					suckTimer = 100;
					isSucking = true;
					if (!hasFedOnCreature)
					{
						fedBloodColor = GetCreatureBloodColor(creature);
						hasFedOnCreature = true;
					}

					if (ModManager.Watcher)
					{
						if (creature is Tardigrade tard)
						{
							if (tard.State is Tardigrade.TardigradeState tardState)
							{
								float juice = tardState.juice;
								if (juice > 0f && shotBy != null)
								{
									juice = Mathf.Max(juice - (1f - shotBy.injectedPoison), 0f);
									Color targetColor = (tard.BitesLeft == 3) ? tard.iVars.secondaryColor : tard.iVars.bodyColor;
									Vector3 colorVector = Custom.RGB2HSL(targetColor);

									room.AddObject(new PoisonInjecter(shotBy, 0.22f, (10f + Random.value * 8f) * ((tard.BitesLeft == 3) ? 1f : 4.4f),
										new HSLColor(colorVector.x, Mathf.Lerp(colorVector.y, 1f, 0.5f), 0.5f).rgb));
								}
							}
						}
						if (creature is Lizard lizard && shotBy != null)
						{
							if (lizard.Template?.type == WatcherEnums.CreatureTemplateType.BasiliskLizard)
							{
								shotBy.InjectPoison(0.0125f, Color.Lerp(lizard.effectColor, new Color(0.5f, 0.5f, 0.5f), 0.025f));
							}
						}
					}
					if (DiversityOptions.Needle_food.Value && creature?.State != null && player != null) if (creature.State.meatLeft > 0 && player.FoodInStomach < player.MaxFoodInStomach) NeedleFeedOnCreature(creature);

					creature.SetKillTag(shotBy.abstractCreature);
					if (creature.room?.socialEventRecognizer != null) creature.room.socialEventRecognizer.WeaponAttack(this, shotBy, creature, true);
				}
				else if (stuckInChunk.owner is Weapon weapon)
				{
					room.PlaySound(SoundID.Spear_Bounce_Off_Creauture_Shell, base.firstChunk);
					weapon.Thrown(shotBy, weapon.firstChunk.pos, weapon.firstChunk.pos, tilePos, 1f, true);
				}
				else stuckInChunk.vel += Custom.DirVec(pos, vector) * 3f / stuckInChunk.mass;

				if (shotBy.room != null)
				{
					if (noSpearStickZones.Count > 0 && UnityEngine.Random.value < 0.1f)
					{
						for (int k = 0; k < noSpearStickZones.Count; k++)
						{
							if (Custom.DistLess(pos, noSpearStickZones[k].pos, (noSpearStickZones[k].data as PlacedObject.ResizableObjectData).Rad))
							{
								Unstuck();
								break;
							}
						}
					}
					for (int i = 0; i < shotBy.room.zapCoils.Count; i++)
					{
						ZapCoil zapCoil = shotBy.room.zapCoils[i];
						if (zapCoil.turnedOn > 0.5f && zapCoil.GetFloatRect.Vector2Inside(stuckInChunk.pos))
						{
							zapCoil.TriggerZap(stuckInChunk.pos, 4f);
							shotBy.mainBodyChunk.vel = Custom.DegToVec(Custom.AimFromOneVectorToAnother(stuckInChunk.pos, shotBy.mainBodyChunk.pos)).normalized * 12f;
							Unstuck();
							shotBy.room.AddObject(new ZapCoil.ZapFlash(shotBy.mainBodyChunk.pos, 10f));
							shotBy.Die();
						}
					}
					if (HelpingHand.HelperMethods.IsModAvailable("RegionKit")) if (mode == Mode.StuckInChunk || mode == Mode.Shot || UmbilicalExists())
							if (shotBy is Player player) CheckCGElectricArcContact(shotBy as Player);
				}
				new SilkNeedleStick(abstractPhysicalObject, stuckInChunk.owner.abstractPhysicalObject);
				room.PlaySound(SoundID.Dart_Maggot_Stick_In_Creature, base.firstChunk);
				ChangeMode(Mode.StuckInChunk);
			}
			else base.firstChunk.pos += base.firstChunk.vel;

			base.firstChunk.vel.y -= base.gravity;
			if (base.firstChunk.vel.magnitude < 30f) ChangeMode(Mode.Free);
		}
		private bool UmbilicalExists()
		{
			if (room == null) return false;
			for (int i = 0; i < room.updateList.Count; i++) if (room.updateList[i] is Umbilical umbilical && umbilical.needle == this) return true;
			return false;
		}
		private void CheckCGElectricArcContact(Player player)
		{
			if (room == null || player == null) return;

			for (int i = 0; i < room.updateList.Count; i++)
			{
				var obj = room.updateList[i];

				if (CGElectricArcHelper.IsSpark(obj))
				{
					var start = CGElectricArcHelper.GetSparkStart(obj);
					var stop = CGElectricArcHelper.GetSparkStop(obj);
					var nodes = CGElectricArcHelper.GetSparkNodes(obj);

					if (start == null || stop == null) continue;

					float distToNeedle = Vector2.Distance(start.Value, firstChunk.pos);
					float distToStop = Vector2.Distance(stop.Value, firstChunk.pos);
					bool needleInArc = false;

					if (distToNeedle < 50f || distToStop < 50f) needleInArc = true;

					if (!needleInArc)
					{
						foreach (var node in nodes)
						{
							var nodePos = CGElectricArcHelper.GetNodePos(node);
							if (nodePos != null && Vector2.Distance(nodePos.Value, firstChunk.pos) < 40f)
							{
								needleInArc = true;
								break;
							}
						}
					}

					if (!needleInArc)
					{
						for (int j = 0; j < room.updateList.Count; j++)
						{
							if (room.updateList[j] is Umbilical umbilical && umbilical.needle == this)
							{
								for (int k = 0; k < umbilical.points.GetLength(0); k++)
								{
									Vector2 point = umbilical.points[k, 0];
									if (Vector2.Distance(point, start.Value) < 40f || Vector2.Distance(point, stop.Value) < 40f)
									{
										needleInArc = true;
										break;
									}
									foreach (var node in nodes)
									{
										var nodePos = CGElectricArcHelper.GetNodePos(node);
										if (nodePos != null && Vector2.Distance(point, nodePos.Value) < 40f)
										{
											needleInArc = true;
											break;
										}
									}

									if (needleInArc) break;
								}
							}
							if (needleInArc) break;
						}
					}

					if (needleInArc)
					{
						ApplyArcEffectsToPlayer(player);
						try
						{
							var breakMethod = obj.GetType().GetMethod("Break", BindingFlags.Public | BindingFlags.Instance);
							breakMethod?.Invoke(obj, null);
						}
						catch { }

						break;
					}
				}
			}
		}
		private void ApplyArcEffectsToPlayer(Player player)
		{
			if (player == null || player.room == null) return;

			Vector2 shockPos = player.mainBodyChunk.pos;

			player.room.AddObject(new ZapCoil.ZapFlash(shockPos, 10f));
			player.room.PlaySound(SoundID.Zapper_Zap, shockPos, 1f, 1f);

			Vector2 knockbackDir = Custom.DirVec(player.mainBodyChunk.pos, firstChunk.pos);
			player.mainBodyChunk.vel += knockbackDir * 12f;
			player.Stun(40);

			if (isSucking)
			{
				isSucking = false;
				suckTimer = 0;
			}

			for (int i = 0; i < room.updateList.Count; i++)
			{
				if (room.updateList[i] is Umbilical umbilical && umbilical.needle == this)
				{
					umbilical.Destroy();
					break;
				}
			}

			Unstuck();
			player.Die();
			for (int j = 0; j < 8; j++) player.room.AddObject(new ZapCoil.ZapFlash(player.mainBodyChunk.pos + Custom.RNV() * 20f * UnityEngine.Random.value, 5f * UnityEngine.Random.value));
		}
		public void NormalUpdate()
		{
			for (int i = 0; i < body.GetLength(0); i++)
			{
				body[i, 1] = body[i, 0];
				body[i, 0] += body[i, 2];
				body[i, 2] *= base.airFriction;
				body[i, 2].y -= base.gravity;
			}

			for (int j = 0; j < body.GetLength(0); j++)
			{
				SharedPhysics.TerrainCollisionData cd = scratchTerrainCollisionData.Set(body[j, 0], body[j, 1], body[j, 2],
					(2.5f - (float)j * 0.5f) * sizeFac, default(IntVector2), base.firstChunk.goThroughFloors);
				cd = SharedPhysics.VerticalCollision(room, cd);
				cd = SharedPhysics.HorizontalCollision(room, cd);
				cd = SharedPhysics.SlopesVertically(room, cd);
				body[j, 0] = cd.pos;
				body[j, 2] = cd.vel;
				if (cd.contactPoint.y < 0)
				{
					body[j, 2].x *= 0.4f;
				}

				if (j == 0)
				{
					Vector2 vector = Custom.DirVec(body[j, 0], base.firstChunk.pos) * (Vector2.Distance(body[j, 0], base.firstChunk.pos) - 5f * sizeFac);
					body[j, 0] += vector * 0.5f;
					body[j, 2] += vector * 0.5f;
					base.firstChunk.pos -= vector * 0.5f;
					base.firstChunk.vel -= vector * 0.5f;
				}
				else
				{
					Vector2 vector = Custom.DirVec(body[j, 0], body[j - 1, 0]) * (Vector2.Distance(body[j, 0], body[j - 1, 0]) - 5f * sizeFac);
					body[j, 0] += vector * 0.5f;
					body[j, 2] += vector * 0.5f;
					body[j - 1, 0] -= vector * 0.5f;
					body[j - 1, 2] -= vector * 0.5f;
				}
			}

			float num = Mathf.Pow(Mathf.InverseLerp(0.25f, -0.75f, Vector2.Dot((base.firstChunk.pos - body[0, 0]).normalized, (body[0, 0] - body[1, 0]).normalized)), 2f);
			base.firstChunk.vel += Custom.DirVec(body[1, 0], base.firstChunk.pos) * num * 1.5f * sizeFac;
			base.firstChunk.pos += Custom.DirVec(body[1, 0], base.firstChunk.pos) * num * 1.5f * sizeFac;
			body[1, 2] -= Custom.DirVec(body[1, 0], base.firstChunk.pos) * num * 1.5f * sizeFac;
			body[1, 0] -= Custom.DirVec(body[1, 0], base.firstChunk.pos) * num * 1.5f * sizeFac;
			if (UnityEngine.Random.value < 30f) wiggleGetToDir = Custom.RNV() * UnityEngine.Random.value;

			wiggleGetToDir += Custom.RNV() * UnityEngine.Random.value * 0.05f;
			wiggleDir = Custom.MoveTowards(wiggleDir, wiggleGetToDir, 0.02f);
			if (Stuck)
			{
				body[0, 2] -= (wiggleDir * 2.3f + needleDir * 1.2f) * sizeFac;
				body[1, 2] += wiggleDir * 4.6f * sizeFac;
			}
			else
			{
				base.firstChunk.vel += wiggleDir * 2.3f * sizeFac;
				body[0, 2] -= wiggleDir * 4.6f * sizeFac;
				body[1, 2] += wiggleDir * 2.3f * sizeFac;
				needleDir = (needleDir + Custom.DirVec(body[0, 0], base.firstChunk.pos) * 0.2f).normalized;
			}

			//if (Stuck && stuckInChunk == null && UnityEngine.Random.value < 1f / Mathf.Lerp(240f, 80f, 0.5f + 0.5f)) Unstuck();
		}
		public void NeedleFeedOnCreature(Creature creature)
		{
			if (creature == null || creature.room == null || shotBy == null) return;

			Player player = shotBy as Player;
			if (player == null || player.room == null) return;

			float totalMass = creature.TotalMass;
			float meatPoints = creature.abstractCreature.creatureTemplate.meatPoints;
			float baseDamage = 0.075f / (16f * Mathf.Max(1f, totalMass));
			float killChance = Mathf.Lerp(0.1f, 0.01f, Mathf.InverseLerp(0.5f, 5f, totalMass));
			var healthState = creature.State as HealthState;

			if (creature.State is HealthState)
			{
				healthState.health -= baseDamage;
				if (totalMass > 2f) healthState.health -= baseDamage;
			}

			if (creature.State.meatLeft > 0)
			{
				if (totalMass < 1f)
				{
					if (Random.value < killChance * 3f)
					{
						player.AddFood(creature.State.meatLeft);
						creature.State.meatLeft = 0;
						if (!creature.dead)
						{
							healthState.health = 0;
							creature.Die();
						}
					}
					else
					{
						player.AddFood(1);
						creature.State.meatLeft--;
					}
				}
				else if (totalMass < 3f)
				{
					int meatToTake = Mathf.Min(2, creature.State.meatLeft);
					player.AddFood(meatToTake);
					creature.State.meatLeft -= meatToTake;
					if (Random.value < killChance && creature.State.meatLeft == 0)
					{
						healthState.health = 0;
						creature.Die();
					}
				}
				else
				{
					int meatToTake = Mathf.Min(3, creature.State.meatLeft);
					player.AddFood(meatToTake);
					creature.State.meatLeft -= meatToTake;
					if (meatPoints > 5f) player.AddQuarterFood();
				}
			}

			Plugin.Logger?.LogDebug($"Hit {creature} with needle. Mass: {totalMass}, Meat left: {creature.State.meatLeft}");
		}
		public override void HitSomethingWithoutStopping(PhysicalObject obj, BodyChunk chunk, Appendage appendage)
		{
			if (!DiversityOptions.Needle_food.Value) return;
			if (obj.abstractPhysicalObject.rippleLayer != abstractPhysicalObject.rippleLayer && !obj.abstractPhysicalObject.rippleBothSides && !abstractPhysicalObject.rippleBothSides) return;
			Player player = shotBy as Player;

			if (obj is Fly or Spider or Leech or SmallNeedleWorm || (obj as Creature).abstractCreature.creatureTemplate.type == CreatureTemplate.Type.SmallCentipede ||
				ModManager.Watcher && (obj is Frog or Rat || obj is SandGrub sand && !sand.Big))
			{
				if (!(obj as Creature).dead && UmbilicalExists())
				{
					if (room.game.IsStorySession)
					{
						room?.game?.GetStorySession?.playerSessionRecords?[(player.abstractCreature.state as PlayerState).playerNumber].AddEat(obj);
						player.AddQuarterFood();
					}
					else player.AddFood(1);
					(obj as Creature).Die();
				}
			}

			if (!UmbilicalExists()) return;
			if (obj is Mushroom)
			{
				player.mushroomCounter += 320;
				obj.Destroy();
			}
			if (obj is KarmaFlower)
			{
				if (player.room.game.session is StoryGameSession && !(player.room.game.session as StoryGameSession).saveState.deathPersistentSaveData.reinforcedKarma)
				{
					(player.room.game.session as StoryGameSession).saveState.deathPersistentSaveData.reinforcedKarma = true;
					for (int i = 0; i < player.room.game.cameras.Length; i++)
					{
						if (player.room.game.cameras[i].followAbstractCreature == player.abstractCreature || ModManager.CoopAvailable)
						{
							if (player.room.game.cameras[i].hud != null) player.room.game.cameras[i].hud.karmaMeter.reinforceAnimation = 0;
							break;
						}
					}
				}
				obj.Destroy();
			}
			if (obj is JellyFish jello) jello.dead = true;
			if (obj is EggBugEgg or FlareBomb or SlimeMold || obj.abstractPhysicalObject.type == DLCSharedEnums.AbstractObjectType.Seed ||
				(ModManager.Watcher && (obj.abstractPhysicalObject.type == WatcherEnums.AbstractObjectType.FireSpriteLarva)))
			{
				player.AddFood(1);
				obj.Destroy();
			}
			if (obj is GlowWeed weed) weed.bites += 1;
			if (obj is FireEgg egg) egg.bites += 1;
			if (obj is VultureGrub grub)
			{
				player.AddFood(1);
				grub.Die();
			}
			if (obj is PuffBall puff) puff.Explode();
			if (ModManager.Watcher && obj is DangleFruit rotfruit && rotfruit.AbstrConsumable.rotted)
			{
				if (UnityEngine.Random.value < 0.3f) player.Stun(120);
				else if (UnityEngine.Random.value < 0.65f) player.Stun(60);
				obj.Destroy();
			}

			if (obj is not OracleSwarmer) return;

			room.PlaySound(SoundID.Centipede_Shock, obj.firstChunk, loop: false, 1f, 1.5f + UnityEngine.Random.value);

			if (room.game.IsStorySession)
			{
				room?.game?.GetStorySession?.playerSessionRecords?[(player.abstractCreature.state as PlayerState).playerNumber].AddEat(obj);
				player.AddQuarterFood();
				player.AddQuarterFood();
			}
			else player.AddFood(1);

			player.glowing = true;
			if (room.game.session is StoryGameSession) (room.game.session as StoryGameSession).saveState.theGlow = true;
			Color color = Color.white;
			if (obj is SSOracleSwarmer)
			{
				color = Custom.HSL2RGB(((obj as SSOracleSwarmer).color.x > 0.5f) ?
					Custom.LerpMap((obj as SSOracleSwarmer).color.x, 0.5f, 1f, 2f / 3f, 0.99722224f) :
					(2f / 3f), 1f, Mathf.Lerp(0.75f, 0.9f, (obj as SSOracleSwarmer).color.y));
			}
			room.AddObject(new Spark(obj.firstChunk.pos, Custom.RNV() * 60f * UnityEngine.Random.value, color, null, 20, 50));
			obj.Destroy();

			foreach (AbstractCreature creature in room.abstractRoom.creatures)
			{
				if (ModManager.DLCShared && creature != null && creature.creatureTemplate.type == DLCSharedEnums.CreatureTemplateType.Inspector &&
					creature.realizedCreature != null && player != null && (creature.realizedCreature as Inspector).AI.VisualContact(player.firstChunk) &&
					(creature.realizedCreature as Inspector).AI.VisualContact(base.firstChunk))
				{
					Custom.Log("Inspector saw neuron eaten!");
					(creature.realizedCreature as Inspector).AI.preyTracker.AddPrey
						((creature.realizedCreature as Inspector).AI.tracker.RepresentationForCreature(player.abstractCreature, addIfMissing: true));
				}
			}
		}

		public void Unstuck()
		{
			hasFedOnCreature = false;

			if (stuckInChunk != null)
			{
				base.firstChunk.vel = stuckInChunk.vel + Custom.RNV() * UnityEngine.Random.value * 2f;
				stuckInChunk = null;
			}
			else base.firstChunk.vel = Custom.RNV() * UnityEngine.Random.value * 2f;

			for (int num = abstractPhysicalObject.stuckObjects.Count - 1; num >= 0; num--)
			{
				if (abstractPhysicalObject.stuckObjects[num] is SilkNeedleStick && abstractPhysicalObject.stuckObjects[num].A == abstractPhysicalObject)
				{
					abstractPhysicalObject.stuckObjects[num].Deactivate();
				}
			}

			ChangeMode(Mode.Free);
		}

		public override void Destroy()
		{
			base.Destroy();
			for (int num = abstractPhysicalObject.stuckObjects.Count - 1; num >= 0; num--) abstractPhysicalObject.stuckObjects[num].Deactivate();
		}

		public override void TerrainImpact(int chunk, IntVector2 direction, float speed, bool firstContact)
		{
			base.TerrainImpact(chunk, direction, speed, firstContact);
			if (speed > 6f && firstContact) room.PlaySound(SoundID.Dart_Maggot_Bounce_Off_Wall, base.firstChunk, loop: false, Mathf.InverseLerp(4f, 20f, speed), 1f);
		}

		public override void PlaceInRoom(Room placeRoom)
		{
			base.PlaceInRoom(placeRoom);
			base.bodyChunks[0].HardSetPosition(placeRoom.MiddleOfTile(abstractPhysicalObject.pos));
			ResetBody(Custom.RNV());
		}
		public override void NewRoom(Room newRoom)
		{
			base.NewRoom(newRoom);
			ResetBody(Custom.RNV());
			noSpearStickZones.Clear();
			for (int i = 0; i < newRoom.roomSettings.placedObjects.Count; i++)
			{
				if (newRoom.roomSettings.placedObjects[i].type == PlacedObject.Type.NoSpearStickZone)
				{
					noSpearStickZones.Add(newRoom.roomSettings.placedObjects[i]);
				}
			}
		}

		public static Dictionary<string, Color> customColorsVanilla = new Dictionary<string, Color>
		{
			{ "PinkLizard", new Color(0.5f, 0f, 0.07f) },
			{ "GreenLizard", new Color(0.5f, 0.1f, 0f) },
			{ "BlueLizard", new Color(0.5f, 0f, 0.12f) },
			{ "YellowLizard", new Color(0.55f, 0.09f, 0f) },
			{ "WhiteLizard", new Color(0.5f, 0f, 0f) },
			{ "RedLizard", new Color(0.7f, 0f, 0f) },
			{ "BlackLizard", new Color(0.4f, 0f, 0f) },
			{ "Salamander", new Color(0.6f, 0.09f, 0.09f) },
			{ "CyanLizard", new Color(0.5f, 0f, 0.05f) },
			{ "Fly", new Color(0.5f, 0.43f, 0.07f) },
			{ "Snail", new Color(0.52f, 0.5f, 0.07f) },
			{ "GarbageWorm", new Color(0.5f, 0.43f, 0.07f) },
			{ "Spider", new Color(0.5f, 0.43f, 0.07f) },
			{ "TubeWorm", new Color(0.5f, 0.43f, 0.07f) },
			{ "DaddyLongLegs", new Color(0f, 0.2f, 0.8f) },
			{ "BrotherLongLegs", new Color(0.55f, 0.5f, 0.07f) },
			{ "TentaclePlant", new Color(0.4f, 0.2f, 0f) },
			{ "VultureGrub", new Color(0.5f, 0.43f, 0.07f) },
			{ "EggBug", new Color(0.43f, 0.58f, 0.33f) },
			{ "BigSpider", new Color(0.5f, 0.13f, 0.07f) },
			{ "SpitterSpider", new Color(0.5f, 0.13f, 0.07f) },
			{ "SmallNeedleWorm", new Color(0.84f, 0.43f, 0.39f) },
			{ "BigNeedleWorm", new Color(0.84f, 0.43f, 0.39f) },
			{ "KingVulture", new Color(0.5f, 0.03f, 0.07f) },
			{ "Hazer", new Color(0f, 0.5f, 0.51f) },
			{ "Jellyfish", new Color(0f, 0.5f, 0.51f) },
			{ "TerrorLongLegs", new Color(0.4f, 0f, 0.76f) },
			{ "AquaCenti", new Color(0f, 0.5f, 0.51f) },
			{ "Inspector", new Color(0f, 0.63f, 0.67f) },
			{ "BigJelly", new Color(0.85f, 0.8f, 0.8f) },
			{ "TrainLizard", new Color(0.5f, 0f, 0.15f) },
		};
		public static Dictionary<string, Color> customColorsWatcher = new Dictionary<string, Color>
		{
			{ "DrillCrab", new Color(0.12f, 0.05f, 0.04f) },
			{ "Barnacle", new Color(0.5f, 0.1f, 0f) },
			{ "SandGrub", new Color(0.5f, 0.43f, 0.07f) },
			{ "BigSandGrub", new Color(0.5f, 0.43f, 0.07f) },
			{ "BigMoth", new Color(0.8f, 0.8f, 0.76f) },
			{ "SmallMoth", new Color(0.8f, 0.8f, 0.76f) },
			{ "BoxWorm", new Color(0.5f, 0.43f, 0.07f) },
			{ "FireSprite", new Color(0.8f, 0.5f, 0f) },
			{ "Rattler", new Color(0.3f, 0f, 0.7f) },
			{ "Loach", new Color(0.85f, 0.8f, 0.8f) },
			{ "RotLoach", new Color(0.3f, 0f, 0.7f) },
			{ "BlizzardLizard", new Color(0.8f, 0.8f, 0.8f) },
			{ "BasiliskLizard", new Color(0.3f, 0.2f, 0.1f) },
			{ "IndigoLizard", new Color(0.2f, 0f, 0.8f) },
			{ "Rat", new Color(0.5f, 0f, 0.15f) },
			{ "Frog", new Color(0.5f, 0f, 0.15f) },
		};
		private static Color GetCreatureBloodColor(Creature creature)
		{
			if (creature == null) return new Color(0.7f, 0.1f, 0.1f);

			if (HelpingHand.HelperMethods.IsModAvailable("LeeMoriya.Blood"))
			{
				try
				{
					string creatureType = creature.abstractCreature.creatureTemplate.type.ToString();
					var bloodModType = Type.GetType("BloodMod, Blood");
					if (bloodModType != null)
					{
						var colorsField = bloodModType.GetField("creatureColors", BindingFlags.Public | BindingFlags.Static);
						if (colorsField != null && colorsField.GetValue(null) is Dictionary<string, Color> creatureColors)
						{
							if (creatureColors.TryGetValue(creatureType, out Color bloodColor)) return bloodColor;
						}
					}
				}
				catch (Exception ex) { Plugin.Logger?.LogError($"Error getting blood color from BloodMod: {ex}"); }
			}

			string typeStr = creature.Template.type.ToString();
			if (ModManager.Watcher)
			{
				if (customColorsWatcher.TryGetValue(typeStr, out Color watcherColor)) return watcherColor;
				if (creature is Tardigrade tard) return tard.iVars.bodyColor;
			}
			if (customColorsVanilla.TryGetValue(typeStr, out Color vanillaColor)) return vanillaColor;

			if (creature is InsectoidCreature) return new Color(0.5f, 0.43f, 0.07f);

			return new Color(0.7f, 0.1f, 0.1f);
		}

		public override void InitiateSprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam)
		{
			sLeaser.sprites = new FSprite[2];
			TriangleMesh mainMesh = TriangleMesh.MakeLongMesh(meshSegs, pointyTip: false, customColor: true);
			mainMesh.verticeColors = new Color[meshSegs * 4];
			sLeaser.sprites[0] = mainMesh;

			TriangleMesh innerMesh = TriangleMesh.MakeLongMesh(meshSegs - 3, pointyTip: false, customColor: true);
			innerMesh.verticeColors = new Color[(meshSegs - 3) * 4];
			sLeaser.sprites[1] = innerMesh;

			AddToContainer(sLeaser, rCam, null);
		}
		public override void DrawSprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, float timeStacker, Vector2 camPos)
		{
			if (sLeaser.sprites == null || sLeaser.sprites.Length < 2 || sLeaser.sprites[0] == null || sLeaser.sprites[1] == null) return;
			if (room == null || rCam == null || firstChunk == null)
			{
				sLeaser.CleanSpritesAndRemove();
				return;
			}

			Vector2 needleTipPos = Vector2.Lerp(base.firstChunk.lastPos, base.firstChunk.pos, timeStacker);
			Vector2 needleMidPos = Vector2.Lerp(body[0, 1], body[0, 0], timeStacker);
			Vector2 needleBasePos = Vector2.Lerp(body[1, 1], body[1, 0], timeStacker);
			Vector2 needleDirection = -Vector3.Slerp(lastSilkNeedleDir, needleDir, timeStacker);
			Vector2 tipToMidDir = Custom.DirVec(needleTipPos, needleMidPos);
			Vector2 midToBaseDir = Custom.DirVec(needleMidPos, needleBasePos);

			if (room != null)
			{
				lastDarkness = darkness;
				darkness = room.DarknessOfPoint(rCam, needleMidPos);
				if (darkness != lastDarkness) ApplyPalette(sLeaser, rCam, rCam.currentPalette);
			}

			needleTipPos -= needleDirection * 7f * sizeFac;

			Vector2 baseSegmentPos = needleTipPos - needleDirection * 18f;
			Vector2 prevSegmentPos = baseSegmentPos;
			float prevSackThickness = 0f;
			float bodyThickness = Custom.LerpMap(Vector2.Distance(needleTipPos, needleMidPos) + Vector2.Distance(needleMidPos, needleBasePos), 20f, 140f, 1f, 0.3f, 2f);

			Vector2 sackSagDir = Custom.DegToVec(-45f);

			TriangleMesh mainMesh = sLeaser.sprites[0] as TriangleMesh;
			TriangleMesh innerMesh = sLeaser.sprites[1] as TriangleMesh;

			if (mainMesh == null || innerMesh == null) return;

			if (mainMesh.verticeColors == null || mainMesh.verticeColors.Length < meshSegs * 4) mainMesh.verticeColors = new Color[meshSegs * 4];
			if (innerMesh.verticeColors == null || innerMesh.verticeColors.Length < (meshSegs - 3) * 4) innerMesh.verticeColors = new Color[(meshSegs - 3) * 4];

			// Remember, the "inner" part shows more than the outer one, the outer part is thinner

			Color effectBloodColor = new Color(0.7f, 0.1f, 0.1f);
			if (isSucking && stuckInChunk?.owner is Creature victim) effectBloodColor = GetCreatureBloodColor(victim);
			else if (hasFedOnCreature) effectBloodColor = fedBloodColor;

			bool isPlayerBurning = (shotBy as Player)?.GetCat().burningCat > 0f;
			float burnPulse = isPlayerBurning ? Mathf.Sin(Time.time * 30f) * 0.5f + 0.5f : 0f;

			for (int i = 0; i < meshSegs; i++)
			{
				float segmentProgress = Mathf.InverseLerp(1f, meshSegs - 1, i);

				float currentSackThickness;
				if (i < 2) currentSackThickness = (0.5f + (float)i) * sizeFac;
				else currentSackThickness = Custom.LerpMap(segmentProgress, 0.5f, 1f, Mathf.Lerp(3f, 2.5f, segmentProgress), 1f, 3f) * bodyThickness * sizeFac;

				Vector2 currentSegmentPos;
				if (i == 0) currentSegmentPos = needleTipPos - needleDirection * 4f;
				else if (segmentProgress < 0.5f)
				{
					// Первая половина: от кончика к середине
					float t = segmentProgress * 2f; // 0-1 для первой половины
					currentSegmentPos = Custom.Bezier(needleTipPos, needleTipPos + needleDirection * 2f, needleMidPos, needleMidPos - tipToMidDir * 4f, t);
				}
				else
				{
					// Вторая половина: от середины к основанию
					float t = (segmentProgress - 0.5f) * 2f; // 0-1 для второй половины
					currentSegmentPos = Custom.Bezier(needleMidPos, needleMidPos + tipToMidDir * 4f, needleBasePos, needleBasePos, t);
				}

				Vector2 nextSegmentPos = currentSegmentPos;
				Vector2 perpToPrev = Custom.PerpendicularVector(nextSegmentPos, prevSegmentPos);
				Vector2 perpToCurrent = Custom.PerpendicularVector(currentSegmentPos, baseSegmentPos);

				int vertexIndex = i * 4;

				if (vertexIndex + 3 < mainMesh.vertices.Length)
				{
					Vector2 midPoint = (baseSegmentPos + currentSegmentPos) / 2f;
					float totalThickness = currentSackThickness + prevSackThickness;

					mainMesh.MoveVertice(vertexIndex + 0, midPoint - perpToCurrent * totalThickness * 0.25f - camPos);
					mainMesh.MoveVertice(vertexIndex + 1, midPoint + perpToCurrent * totalThickness * 0.25f - camPos);
					mainMesh.MoveVertice(vertexIndex + 2, currentSegmentPos - perpToCurrent * currentSackThickness * 0.5f - camPos);
					mainMesh.MoveVertice(vertexIndex + 3, currentSegmentPos + perpToCurrent * currentSackThickness * 0.5f - camPos);
				}
				if (i > 1 && i < meshSegs - 1)
				{
					int innerIndex = (i - 2) * 4;
					float innerThickness = Mathf.Lerp(0.2f, 0.5f, Mathf.Sin((float)Math.PI * Mathf.Pow(Mathf.InverseLerp(2f, meshSegs - 2, i), 0.5f)));

					if (innerIndex + 3 < innerMesh.vertices.Length)
					{
						Vector2 innerBase = baseSegmentPos + sackSagDir * prevSackThickness * innerThickness;
						Vector2 innerCurrent = currentSegmentPos + sackSagDir * currentSackThickness * innerThickness;
						Vector2 innerMid = (innerBase + innerCurrent) / 2f;
						float innerTotalThickness = currentSackThickness + prevSackThickness;

						innerMesh.MoveVertice(innerIndex + 0, innerMid - perpToCurrent * innerTotalThickness * 0.25f * innerThickness - camPos);
						innerMesh.MoveVertice(innerIndex + 1, innerMid + perpToCurrent * innerTotalThickness * 0.25f * innerThickness - camPos);
						innerMesh.MoveVertice(innerIndex + 2, innerCurrent - perpToCurrent * currentSackThickness * innerThickness - camPos);
						innerMesh.MoveVertice(innerIndex + 3, innerCurrent + perpToCurrent * currentSackThickness * innerThickness - camPos);
					}
				}

				ApplyColorsToSegment(i, mainMesh, innerMesh, effectBloodColor, isPlayerBurning, burnPulse);

				baseSegmentPos = currentSegmentPos;
				prevSegmentPos = nextSegmentPos;
				prevSackThickness = currentSackThickness;
			}

			if (base.slatedForDeletetion || room != rCam.room) sLeaser.CleanSpritesAndRemove();
		}
		private void ApplyColorsToSegment(int i, TriangleMesh mainMesh, TriangleMesh innerMesh, Color bloodColor, bool isPlayerBurning, float burnPulse)
		{
			float colorProgress = (float)i / (float)(meshSegs - 1);

			Color mainColor = Color.Lerp(new Color(0.8f, 0.75f, 0.75f), new Color(0.75f, 0.6f, 0.5f), colorProgress);
			Color innerColor = Color.Lerp(new Color(1f, 1f, 1f), new Color(0.95f, 0.8f, 0.55f), colorProgress);

			if (isPlayerBurning) mainColor = Color.Lerp(mainColor, Color.Lerp(Color.white, Color.magenta, burnPulse), 0.7f);
			else if (darkness > 0f) mainColor = Color.Lerp(mainColor, Color.black, darkness);

			if (isSucking)
			{
				float wavePos = 1f - (suckTimer / 100f);
				float distanceToWave = Mathf.Abs(colorProgress - wavePos);
				float waveIntensity = Mathf.Exp(-distanceToWave * distanceToWave * 10f);
				float pulse = Mathf.Sin(Time.time * 20f + i) * 0.2f + 0.8f;
				float bloodAmount = waveIntensity * pulse * (1f - colorProgress * 0.5f);

				mainColor = Color.Lerp(mainColor, bloodColor, bloodAmount);
				innerColor = Color.Lerp(innerColor, bloodColor, bloodAmount);

				if (distanceToWave < 0.1f)
				{
					float whiteFactor = 0.3f * (1f - distanceToWave * 10f);
					mainColor = Color.Lerp(mainColor, Color.white, whiteFactor);
					innerColor = Color.Lerp(innerColor, Color.white, whiteFactor);
				}
			}
			else if (hasFedOnCreature || isSucking)
			{
				mainColor = Color.Lerp(mainColor, bloodColor, 0.35f);
				innerColor = bloodColor;
			}

			for (int j = 0; j < 4; j++)
			{
				int idx = i * 4 + j;
				if (idx < mainMesh.verticeColors.Length) mainMesh.verticeColors[idx] = mainColor;
			}
			if (i > 1 && i < meshSegs - 1)
			{
				for (int j = 0; j < 4; j++)
				{
					int idx = (i - 2) * 4 + j;
					if (idx < innerMesh.verticeColors.Length) innerMesh.verticeColors[idx] = innerColor;
				}
			}
		}
		public override void ApplyPalette(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, RoomPalette palette)
		{
			redColor = Color.Lerp(new Color(0.95f, 0.8f, 0.55f), palette.fogColor, 0.2f);
			Color a = new Color(1f, 0f, 0f);
			Color color = new Color(1f, 1f, 1f);

			if (darkness > 0f)
			{
				redColor = Color.Lerp(redColor, palette.blackColor, darkness);
				a = Color.Lerp(a, palette.blackColor, darkness);
				color = Color.Lerp(color, palette.blackColor, Mathf.Pow(darkness, 1.5f));
			}

			for (int i = 0; i < (sLeaser.sprites[0] as TriangleMesh).verticeColors.Length; i++)
			{
				float value = Mathf.InverseLerp(0f, (sLeaser.sprites[0] as TriangleMesh).verticeColors.Length - 1, i);
				(sLeaser.sprites[0] as TriangleMesh).verticeColors[i] = Color.Lerp(a, redColor, 0.25f + Mathf.InverseLerp(0f, 0.2f + 0.8f, value) * 0.75f);
			}

			(sLeaser.sprites[0] as TriangleMesh).verticeColors[0] = color;
		}
		public override void AddToContainer(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, FContainer newContatiner)
		{
			if (newContatiner == null) newContatiner = rCam.ReturnFContainer("Items");
			for (int i = 0; i < sLeaser.sprites.Length; i++)
			{
				sLeaser.sprites[i].RemoveFromContainer();
				newContatiner.AddChild(sLeaser.sprites[i]);
			}
		}
	}
}