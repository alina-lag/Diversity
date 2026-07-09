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
	// Manager — только логика
	// class TentacleManager

	// Tentacle — только состояние
	//class Tentacle

	// Graphics — ТОЛЬКО рендер
	//class TentacleGraphics
	public class SparklerTentacles : Limb, Explosion.IReactToExplosions
	{
		public class TentacleGripStick : AbstractPhysicalObject.AbstractObjectStick
		{
			public int tentacleIndex;

			public TentacleGripStick(AbstractPhysicalObject player, AbstractPhysicalObject heldObject, int tentacleIndex) : base(player, heldObject) { this.tentacleIndex = tentacleIndex; }

			public override string SaveToString(int roomIndex) => $"{roomIndex}<stkA>tentacleGrip<stkA>{A.ID}<stkA>{B.ID}<stkA>{tentacleIndex}";

			public static TentacleGripStick FromString(string[] splt, Room room)
			{
				if (splt.Length < 6) return null;

				EntityID aID = EntityID.FromString(splt[2]);
				EntityID bID = EntityID.FromString(splt[3]);
				int tentacleIdx = int.Parse(splt[4]);

				AbstractPhysicalObject a = null;
				AbstractPhysicalObject b = null;

				for (int i = 0; i < room.abstractRoom.entities.Count; i++)
				{
					if (room.abstractRoom.entities[i] is AbstractPhysicalObject phys)
					{
						if (phys.ID == aID) a = phys;
						if (phys.ID == bID) b = phys;
					}
				}

				if (a != null && b != null) return new TentacleGripStick(a, b, tentacleIdx);
				return null;
			}
		}
		public enum TentacleMode
		{
			Idle,
			Reaching,
			Grabbing,
			Holding,
			AttachedToTerrain,
			Retracting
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

		private GraphicsModule pg;
		private Player player => pg.owner as Player;
		internal int firstSprite;
		private Vector2 mouseTarget;

		private new Vector2[] pos;
		private new Vector2[] lastPos;
		private new Vector2[] vel;

		private int segments = 12;
		private float segLength = 6f;
		public SparklerTentacles[] tentacles;
		private TriangleMesh mesh;
		private float thickness = 3f;
		public int tentacleIndex;
		public new TentacleMode mode;

		public Vector2 targetPos;
		public bool hasTarget;
		public float grabTime; // This is counted in real seconds, not ticks, it seems
		public PhysicalObject heldObject;
		public BodyChunk grabChunk;
		private Dictionary<PhysicalObject, float[]> originalMasses = new Dictionary<PhysicalObject, float[]>();
		private SharedPhysics.TerrainCollisionData scratchTerrainCollisionData;

		public bool isGrippingTerrain = false;
		public Vector2 gripPos;
		public Vector2 terrainStuckPos;
		public float attachedTime;
		public float detachCooldown;
		public float idealLength = 70f;
		public float elastic;
		public float requestedRopeLength;

		private float targetTremorIntensity = 0f;
		private float currentTremorIntensity = 0f;
		public int SpriteCount => 1;

		public SparklerTentacles(GraphicsModule ow, BodyChunk con, int num, float rd, float sfFric, float aFric, int firstSprite) : base(ow, con, num, rd, sfFric, aFric, 7f, 0.5f)
		{
			this.pg = ow;

			this.firstSprite = firstSprite;
			pos = new Vector2[segments];
			lastPos = new Vector2[segments];
			vel = new Vector2[segments];

			Vector2 start = BasePos(1f);

			for (int i = 0; i < segments; i++)
			{
				pos[i] = start;
				lastPos[i] = start;
				vel[i] = Vector2.zero;
			}
		}
		private Vector2 BasePos(float ts)
		{
			if (pg == null || pg.owner == null) return Vector2.zero;

			Player p = pg.owner as Player;
			if (p == null || p.bodyChunks == null || p.bodyChunks.Length < 2) return Vector2.zero;

			Vector2 body = Vector2.Lerp(p.bodyChunks[1].lastPos, p.bodyChunks[1].pos, ts);
			Vector2 head = Vector2.Lerp(p.bodyChunks[0].lastPos, p.bodyChunks[0].pos, ts);
			Vector2 dir = Custom.DirVec(body, head);

			return body - dir * 8f;
		}

		public override void Update()
		{
			if (pg == null || pg.owner == null || firstSprite < 0) return;
			Player p = pg.owner as Player;
			if (p == null || p.room == null) return;

			base.Update();
			if (tentacleIndex == 0 && Random.value < 0.01f) Plugin.Logger?.LogDebug($"Tentacle {tentacleIndex} tip pos: {pos[pos.Length - 1]}");

			bool isWeak = IsInWeakState();
			targetTremorIntensity = isWeak ? 1f : GetTremorIntensity() * 0.5f;
			currentTremorIntensity = Mathf.Lerp(currentTremorIntensity, targetTremorIntensity, 0.1f);
			Vector2 basePos = BasePos(1f);

			for (int i = 0; i < segments; i++)
			{
				lastPos[i] = pos[i];
				vel[i].y -= 0.3f * p.room.gravity;
				vel[i] += p.bodyChunks[1].vel * 0.02f;

				if (targetTremorIntensity > 0f)
				{
					float jitter = targetTremorIntensity * 0.5f;
					vel[i].x += (Random.value - 0.5f) * jitter;
					vel[i].y += (Random.value - 0.5f) * jitter;
				}

				pos[i] += vel[i];
				vel[i] *= 0.98f;

				if (i == 0)
				{
					pos[i] = basePos;
					vel[i] = Vector2.zero;
				}
				else
				{
					Vector2 toPrev = pos[i - 1] - pos[i];
					float dist = toPrev.magnitude;
					if (dist > 0f)
					{
						Vector2 correction = toPrev.normalized * (dist - segLength);
						pos[i] += correction * 0.5f;
						pos[i - 1] -= correction * 0.5f;
					}
				}
			}

			//UpdateInput();
			UpdateSlackPhysics();
			//UpdateExtras();
			//UpdateSentience();

			// Добавляем волновое движение с учётом интенсивности
			for (int i = 1; i < segments; i++)
			{
				float waveSpeed = 5f + targetTremorIntensity * 3f;
				float waveAmp = 0.2f + targetTremorIntensity * 1.0f;

				float wave = Mathf.Sin(Time.time * waveSpeed + i * 0.5f) * waveAmp;
				pos[i] += Custom.PerpendicularVector(pos[i] - pos[i - 1]) * wave;
			}
			if ((targetTremorIntensity > 0.7f && Random.value < 0.01f) || Random.value < 0.001f)
			{
				int randomSeg = Random.Range(1, segments);
				vel[randomSeg] += Custom.RNV() * targetTremorIntensity * 2f;
			}
		}
		private void UpdateSlackPhysics()
		{
			float segLength = 10f;

			for (int i = 0; i < tentacles.Length; i++)
			{
				var t = tentacles[i];
				if (t == null) continue;

				for (int j = 1; j < t.tentacles.Length; j++)
				{
					float tNorm = (float)j / t.pos.Length;

					t.lastPos[j] = t.pos[j];
					t.pos[j] += t.vel[j];
					t.vel[j] -= t.player.mainBodyChunk.vel * Mathf.InverseLerp(4f, 0f, j) * 0.8f;

					if (player.room.PointSubmerged(t.pos[j]))
					{
						t.vel[j] *= Custom.LerpMap(t.vel[j].magnitude, 1f, 10f, 1f, 0.5f, Mathf.Lerp(1.4f, 0.4f, tNorm));
						t.vel[j] += Custom.RNV() * 0.2f;
						continue;
					}

					t.vel[j] *= 0.999f;
					t.vel[j].y -= player.room.gravity * 0.6f;

					SharedPhysics.TerrainCollisionData cd = scratchTerrainCollisionData.Set(t.pos[j], t.lastPos[j], t.vel[j], 1f, new IntVector2(0, 0), false);

					cd = SharedPhysics.HorizontalCollision(player.room, cd);
					cd = SharedPhysics.VerticalCollision(player.room, cd);
					cd = SharedPhysics.SlopesVertically(player.room, cd);

					t.pos[j] = cd.pos;
					t.vel[j] = cd.vel;

					Vector2 dir = (t.pos[j] - t.pos[j - 1]);
					float dist = dir.magnitude;

					if (dist > 0f)
					{
						Vector2 norm = dir / dist;
						float diff = segLength - dist;

						t.pos[j] += norm * diff * 0.5f;
						t.vel[j] += norm * diff * 0.5f;

						t.pos[j - 1] -= norm * diff * 0.5f;
						t.vel[j - 1] -= norm * diff * 0.5f;
					}
					if (j > 1)
					{
						Vector2 dir2 = (t.pos[j] - t.pos[j - 2]);
						float dist2 = dir2.magnitude;

						if (dist2 > 0f)
						{
							Vector2 norm2 = dir2 / dist2;

							t.vel[j] += norm2 * 0.2f;
							t.vel[j - 1] -= norm2 * 0.2f;
						}
					}
				}

				for (int iter = 0; iter < 3; iter++)
				{
					for (int j = 1; j < t.pos.Length; j++)
					{
						Vector2 dir = t.pos[j] - t.pos[j - 1];
						float dist = dir.magnitude;

						if (dist > 0f)
						{
							Vector2 norm = dir / dist;
							float diff = segLength - dist;

							t.pos[j] += norm * diff * 0.5f;
							t.pos[j - 1] -= norm * diff * 0.5f;
						}
					}
				}
			}
		}
		private void UpdateInput()
		{
			if (player.room?.game?.cameras?[0] == null) return;

			Vector2 mouseScreenPos = Input.mousePosition;
			Vector2 camPos = player.room.game.cameras[0].pos;
			mouseTarget = camPos + mouseScreenPos;

			if (!player.Consious)
			{
				UpdateSlackPhysics();
				for (int i = 0; i < pos.Length; i++)
				{
					tentacles[i].hasTarget = false;
					tentacles[i].targetPos = Vector2.zero;
				}
				return;
			}

			//UpdateTentacleGrip();

			float totalDist = Vector2.Distance(pos[0], pos[pos.Length - 1]);
			if (totalDist > idealLength)
			{
				Vector2 dir = (pos[pos.Length - 1] - pos[0]).normalized;
				pos[pos.Length - 1] = pos[0] + dir * idealLength;
			}

			for (int i = 0; i < tentacles.Length; i++)
			{
				if (tentacles[i] == null) continue;

				if (tentacles[i].heldObject == null && tentacles[i].mode != TentacleMode.AttachedToTerrain)
				{
					float distanceToTarget = Vector2.Distance(player.mainBodyChunk.pos, mouseTarget);
					float maxReach = tentacles[i].idealLength * 0.9f;
					if (distanceToTarget <= maxReach) tentacles[i].SetTarget(mouseTarget);
					else
					{
						Vector2 direction = (mouseTarget - player.mainBodyChunk.pos).normalized;
						Vector2 limitedTarget = player.mainBodyChunk.pos + direction * maxReach;
						tentacles[i].SetTarget(limitedTarget);
					}
				}
			}
		}
		private void UpdateExtras()
		{
			// Unglue the pos from one another
			if (!player.Consious)
			{
				foreach (var otherTentacle in tentacles)
				{
					if (otherTentacle != this)
					{
						for (int j = 0; j < pos.Length; j++)
						{
							for (int k = 0; k < otherTentacle.pos.Length - 2; k++)
							{
								float dist = Vector2.Distance(pos[j], otherTentacle.pos[k]);
								float minDist = rad + otherTentacle.rad;

								if (dist < minDist)
								{
									Vector2 pushDir = (pos[j] - otherTentacle.pos[k]).normalized;
									float pushForce = (minDist - dist) * 0.05f;

									pos[j] += pushDir * pushForce;
									vel[j] += pushDir * pushForce * 0.5f;
									otherTentacle.pos[k] -= pushDir * pushForce;
									otherTentacle.vel[k] -= pushDir * pushForce * 0.5f;
								}
							}
						}
					}
				}
			}
		}
		private void UpdateSentience()
		{
			if (detachCooldown > 0) detachCooldown--;

			// Don't hold items that are held by player
			if (mode == TentacleMode.Holding && heldObject != null && player.GetCat()?.tentacleManager != null)
			{
				bool heldByOtherTentacle = false;
				foreach (var otherTentacle in tentacles)
				{
					if (otherTentacle != null && otherTentacle != this && otherTentacle.heldObject == heldObject)
					{
						heldByOtherTentacle = true;
						break;
					}
				}
				if (heldByOtherTentacle)
				{
					Plugin.Logger?.LogDebug($"Object {heldObject} is held by another tentacle, releasing");
					ReleaseObject();
				}
			}

			// Hold player in place, IK rig involved
			if (mode == TentacleMode.AttachedToTerrain && heldObject == null)
			{
				attachedTime++;
				pos[pos.Length - 1] = terrainStuckPos;
				vel[vel.Length - 1] = Vector2.zero;

				for (int j = pos.Length - 2; j >= 0; j--)
				{
					Vector2 dirToNext = (pos[j + 1] - pos[j]).normalized;
					float desiredDist = idealLength / (pos.Length - 1);
					Vector2 targetPos = pos[j + 1] - dirToNext * desiredDist;
					pos[j] = Vector2.Lerp(pos[j], targetPos, 0.3f);
					vel[j] = (pos[j] - lastPos[j]) * 0.5f;
				}

				float num = 1f;
				Vector2 dirToBase = Custom.DirVec(player.bodyChunks[1].pos, terrainStuckPos);
				float currentLength = Vector2.Distance(player.bodyChunks[1].pos, terrainStuckPos);

				if (currentLength > idealLength * 1.5f)
				{
					Plugin.Logger?.LogDebug($"Tentacle {tentacleIndex} stretched too far, releasing");
					Detach();
					return;
				}

				if (requestedRopeLength > idealLength) requestedRopeLength = Mathf.Max(idealLength, requestedRopeLength - 2f);

				float pullStrength = (currentLength - requestedRopeLength) * 0.3f * (1f - elastic);
				if (pullStrength > 0)
				{
					player.bodyChunks[1].vel += dirToBase * pullStrength * num;
					player.bodyChunks[1].pos += dirToBase * pullStrength * num * 0.5f;
					for (int c = 0; c < player.bodyChunks.Length; c++) if (player.bodyChunks[c] != player.bodyChunks[1]) player.bodyChunks[c].vel += dirToBase * pullStrength * num * 0.7f;
				}

				if (player.input[0].y > 0) requestedRopeLength = Mathf.Max(10f, requestedRopeLength - 3f);
				if (player.input[0].y < 0) requestedRopeLength = Mathf.Min(idealLength, requestedRopeLength + 3f);

				requestedRopeLength = Mathf.Clamp(requestedRopeLength, 10f, idealLength);
				elastic = Mathf.Max(0f, elastic - 0.05f);
			}
			else if (mode == TentacleMode.Retracting)
			{
				if (Vector2.Distance(pos[pos.Length - 1], player.bodyChunks[1].pos) < 50f) mode = TentacleMode.Idle;
				if (requestedRopeLength > idealLength) requestedRopeLength = Mathf.Max(idealLength, requestedRopeLength - 5f);
			}

			if (hasTarget)
			{
				SolveTentacleIK(targetPos);
				MoveToTarget(targetPos);
			}

			// Tentacle length curve to be more arm-like
			for (int i = 1; i < pos.Length - 1; i++)
			{
				Vector2 prev = pos[i - 1];
				Vector2 next = pos[i + 1];
				Vector2 mid = (prev + next) * 0.5f;

				pos[i] = Vector2.Lerp(pos[i], mid, 0.1f);
				pos[i] += Custom.RNV() * 0.05f;
			}

			// Electrocute player if tentacles in electrogrid
			if (player.room != null)
			{
				for (int segIdx = 0; segIdx < pos.Length; segIdx++)
				{
					Vector2 segmentPos = pos[segIdx];

					for (int i = 0; i < player.room.zapCoils.Count; i++)
					{
						ZapCoil zapCoil = player.room.zapCoils[i];
						if (zapCoil.turnedOn > 0.5f && zapCoil.GetFloatRect.Vector2Inside(segmentPos))
						{
							zapCoil.TriggerZap(segmentPos, 4f);
							player.mainBodyChunk.vel = Custom.DegToVec(Custom.AimFromOneVectorToAnother(segmentPos, player.mainBodyChunk.pos)).normalized * 12f;
							Detach();
							player.room.AddObject(new ZapCoil.ZapFlash(player.mainBodyChunk.pos, 10f));
							player.Die();
							return;
						}
					}
				}
				if (mode == TentacleMode.AttachedToTerrain)
				{
					for (int i = 0; i < player.room.zapCoils.Count; i++)
					{
						ZapCoil zapCoil = player.room.zapCoils[i];
						if (zapCoil.turnedOn > 0.5f && zapCoil.GetFloatRect.Vector2Inside(terrainStuckPos))
						{
							zapCoil.TriggerZap(terrainStuckPos, 4f);
							player.mainBodyChunk.vel = Custom.DegToVec(Custom.AimFromOneVectorToAnother(terrainStuckPos, player.mainBodyChunk.pos)).normalized * 12f;
							Detach();
							player.room.AddObject(new ZapCoil.ZapFlash(player.mainBodyChunk.pos, 10f));
							player.Die();
							return;
						}
					}
				}

				if (HelpingHand.HelperMethods.IsModAvailable("RegionKit")) CheckCGElectricArcContact(player);
			}

			UpdateModeBehavior();
		}
		private void UpdateHolding()
		{
			if (heldObject != null && grabChunk != null)
			{
				if (heldObject.slatedForDeletetion || heldObject.room != player.room)
				{
					RestoreOriginalMasses(heldObject);
					ReleaseObject(true);
					return;
				}

				Vector2 tipPos = pos[pos.Length - 1];

				if (!originalMasses.ContainsKey(heldObject))
				{
					float[] masses = new float[heldObject.bodyChunks.Length];
					for (int i = 0; i < heldObject.bodyChunks.Length; i++) masses[i] = heldObject.bodyChunks[i].mass;
					originalMasses[heldObject] = masses;
				}

				for (int i = 0; i < heldObject.bodyChunks.Length; i++) heldObject.bodyChunks[i].mass = 0.001f;

				float holdAngle;
				if (player.flipDirection > 0) holdAngle = 70f;
				else holdAngle = 110f;

				Vector2 holdDirection = Custom.DegToVec(holdAngle);
				Vector2 holdPos = tipPos + holdDirection * 5f;

				//Дополнительно выравниваем сегменты по прямой линии
				for (int i = 1; i < pos.Length; i++)
				{
					vel[i] *= 0.1f;

					if (i > 1)
					{
						Vector2 dirToTip = (tipPos - pos[0]).normalized;
						float targetDist = idealLength * i / (pos.Length - 1);
						Vector2 targetPos = pos[0] + dirToTip * targetDist;

						pos[i] = Vector2.Lerp(pos[i], targetPos, 0.3f);
					}
				}

				grabChunk.vel = Vector2.zero;
				grabChunk.pos = holdPos;
				grabChunk.mass = 0;

				if (heldObject is Creature creature)
				{
					for (int i = 0; i < creature.bodyChunks.Length; i++)
					{
						if (creature.bodyChunks[i] != grabChunk)
						{
							float distToTip = Vector2.Distance(creature.bodyChunks[i].pos, tipPos);
							if (distToTip > 30f)
							{
								Vector2 dirToTip = (tipPos - creature.bodyChunks[i].pos).normalized;
								creature.bodyChunks[i].vel += dirToTip * (distToTip - 30f) * 0.5f;
							}
							float distToGrab = Vector2.Distance(creature.bodyChunks[i].pos, grabChunk.pos);
							if (distToGrab > 15f)
							{
								Vector2 dirToGrab = (grabChunk.pos - creature.bodyChunks[i].pos).normalized;
								creature.bodyChunks[i].vel += dirToGrab * (distToGrab - 15f) * 0.3f;
							}
						}
					}
				}

				if (Vector2.Distance(tipPos, grabChunk.pos) > 150f && !player.inShortcut)
				{
					RestoreOriginalMasses(heldObject);
					ReleaseObject(true);
				}
			}
		}
		private void UpdateModeBehavior()
		{
			switch (mode)
			{
				case TentacleMode.Idle:
					vel[pos.Length - 1] += Custom.RNV() * 0.2f;
					break;

				case TentacleMode.Reaching:
					if (hasTarget) SolveTentacleIK(targetPos);
					break;

				case TentacleMode.Holding:
					UpdateHolding();
					HoldObject();
					break;
			}
		}
		private void UpdateTentacleGrip()
		{
			bool anyAttached = false;
			for (int k = 0; k < tentacles.Length; k++)
			{
				if (tentacles[k].mode == TentacleMode.AttachedToTerrain)
				{
					anyAttached = true;
					break;
				}
			}
			if (mode == TentacleMode.AttachedToTerrain && IsInWeakState())
			{
				Detach();
				return;
			}

			if (player.input[0].jmp && player.wantToJump > 0 && HelpingHand.HelperMethods.DefaultState(player))
			{
				if (anyAttached)
				{
					for (int i = 0; i < tentacles.Length; i++)
					{
						if (attachedTime < 40) continue;
						if (mode == TentacleMode.AttachedToTerrain)
						{
							Detach();
							Vector2 releaseDir = (terrainStuckPos - player.mainBodyChunk.pos).normalized;
							float num = Mathf.Lerp(1f, 1.15f, player.Adrenaline);
							if (player.grasps[0] != null && player.HeavyCarry(player.grasps[0].grabbed) && !(player.grasps[0].grabbed is Cicada))
							{
								num += Mathf.Min(Mathf.Max(0f, player.grasps[0].grabbed.TotalMass - 0.2f) * 1.5f, 1.3f);
							}
							player.bodyChunks[0].vel += releaseDir * 9f * num;
							player.bodyChunks[1].vel += releaseDir * 8f * num;
							player.bodyChunks[0].vel = Vector2.ClampMagnitude(player.bodyChunks[0].vel, 11f);
							player.bodyChunks[1].vel = Vector2.ClampMagnitude(player.bodyChunks[0].vel, 10f);
							player.jumpBoost = 8f;
						}
					}
				}
				else
				{
					int attachedCount = 0;
					foreach (var t in tentacles) if (t.mode == TentacleMode.AttachedToTerrain) attachedCount++;

					int maxAttachableAtOnce = Math.Min(3, pos.Length - attachedCount);

					for (int i = 0; i < pos.Length && maxAttachableAtOnce > 0; i++)
					{
						if (detachCooldown > 0) continue;

						if (heldObject == null)
						{
							Vector2 directionToMouse = (mouseTarget - player.mainBodyChunk.pos).normalized;
							Vector2 bestAttachPos = FindBestAttachPointInDirection(directionToMouse, idealLength * 0.9f);
							if (bestAttachPos != Vector2.zero)
							{
								AttachToTerrain(bestAttachPos);
								maxAttachableAtOnce--;
							}
						}
					}
				}
			}
		}
		private void SolveTentacleIK(Vector2 target)
		{
			int tip = pos.Length - 1;

			Vector2 toTarget = target - pos[tip];
			vel[tip] += toTarget.normalized * 1.5f;

			for (int i = tip - 1; i >= 0; i--)
			{
				Vector2 dir = (pos[i + 1] - pos[i]).normalized;
				float desiredDist = idealLength / (pos.Length - 1);
				Vector2 targetPos = pos[i + 1] - dir * desiredDist;

				pos[i] = Vector2.Lerp(pos[i], targetPos, 0.25f);
				vel[i] += (pos[i] - lastPos[i]) * 0.3f;
			}
		}
		public void AttachToTerrain(Vector2 attachPos)
		{
			if (attachPos == Vector2.zero)
			{
				Plugin.Logger?.LogError($"Attempted to attach tentacle {tentacleIndex} to zero position");
				return;
			}

			terrainStuckPos = attachPos;
			mode = TentacleMode.AttachedToTerrain;
			attachedTime = 0;

			int attachedCount = 0;
			foreach (var t in pos) if (mode == TentacleMode.AttachedToTerrain) attachedCount++;

			float baseLength = Vector2.Distance(player.bodyChunks[1].pos, attachPos);

			pos[pos.Length - 1] = attachPos;
			vel[vel.Length - 1] = Vector2.zero;

			player.room?.PlaySound(SoundID.Tube_Worm_Tongue_Hit_Terrain, attachPos);
			Plugin.Logger?.LogDebug($"Tentacle {tentacleIndex} attached to terrain at {attachPos} (attached: {attachedCount})");
		}
		public void Detach()
		{
			if (mode == TentacleMode.AttachedToTerrain) player.room?.PlaySound(SoundID.Tube_Worm_Detach_Tongue_Terrain, terrainStuckPos);

			mode = TentacleMode.Retracting;
			hasTarget = false;
			isGrippingTerrain = false;
			detachCooldown = 40f;
		}

		private void CheckCGElectricArcContact(Player player)
		{
			if (player.room == null || player == null) return;

			for (int i = 0; i < player.room.updateList.Count; i++)
			{
				var obj = player.room.updateList[i];
				if (CGElectricArcHelper.IsSpark(obj))
				{
					var start = CGElectricArcHelper.GetSparkStart(obj);
					var stop = CGElectricArcHelper.GetSparkStop(obj);
					var nodes = CGElectricArcHelper.GetSparkNodes(obj);

					if (start == null || stop == null) continue;

					bool tentacleInArc = false;

					for (int segIdx = 0; segIdx < pos.Length; segIdx++)
					{
						Vector2 segmentPos = pos[segIdx];

						if (Vector2.Distance(segmentPos, start.Value) < 50f || Vector2.Distance(segmentPos, stop.Value) < 50f)
						{
							tentacleInArc = true;
							break;
						}
						foreach (var node in nodes)
						{
							var nodePos = CGElectricArcHelper.GetNodePos(node);
							if (nodePos != null && Vector2.Distance(segmentPos, nodePos.Value) < 40f)
							{
								tentacleInArc = true;
								break;
							}
						}

						if (tentacleInArc) break;
					}

					if (!tentacleInArc && mode == TentacleMode.AttachedToTerrain)
					{
						if (Vector2.Distance(terrainStuckPos, start.Value) < 50f || Vector2.Distance(terrainStuckPos, stop.Value) < 50f) tentacleInArc = true;
						if (!tentacleInArc)
						{
							foreach (var node in nodes)
							{
								var nodePos = CGElectricArcHelper.GetNodePos(node);
								if (nodePos != null && Vector2.Distance(terrainStuckPos, nodePos.Value) < 40f)
								{
									tentacleInArc = true;
									break;
								}
							}
						}
					}

					if (tentacleInArc)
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

			Vector2 knockbackDir = Custom.DirVec(player.mainBodyChunk.pos, terrainStuckPos);
			player.mainBodyChunk.vel += knockbackDir * 12f;
			player.Stun(40);

			Detach();
			player.Die();
			for (int j = 0; j < 8; j++) player.room.AddObject(new ZapCoil.ZapFlash(player.mainBodyChunk.pos + Custom.RNV() * 20f * UnityEngine.Random.value, 5f * UnityEngine.Random.value));
		}

		public void Explosion(Explosion explosion)
		{
			float num = Mathf.Lerp(explosion.rad, Mathf.Min(explosion.rad, 90f), 0.5f);
			if (Custom.DistLess(player.firstChunk.pos, explosion.pos, num * 3f))
			{
				float num2 = Vector2.Distance(player.firstChunk.pos, explosion.pos);
				if (!player.room.VisualContact(player.firstChunk.pos, explosion.pos)) num2 *= 4f;

				if (num2 < explosion.rad * 0.5f) ReleaseObject(true);
			}
		}

		public void SetTarget(Vector2 worldPos)
		{
			targetPos = worldPos;
			hasTarget = true;
			if (mode == TentacleMode.Idle || mode == TentacleMode.Reaching) mode = TentacleMode.Reaching;
		}
		private void MoveToTarget(Vector2 target)
		{
			if (player.room == null) return;

			Vector2 tip = pos[pos.Length - 1];
			Vector2 dir = (target - tip);

			float maxForce = 2.5f;

			if (dir.magnitude > 1f) vel[pos.Length - 1] += dir.normalized * maxForce;
		}

		public void SwitchToGrabbing()
		{
			if (mode == TentacleMode.Reaching && hasTarget) mode = TentacleMode.Grabbing;
		}
		private void TryGrabObjectAt(Vector2 position)
		{
			if (player.room == null) return;
			if (heldObject != null) return;

			Vector2 tipPos = pos[pos.Length - 1];
			float closestDist = 50f;
			PhysicalObject closestObj = null;
			BodyChunk closestChunk = null;

			for (int i = 0; i < player.room.physicalObjects.Length; i++)
			{
				for (int j = 0; j < player.room.physicalObjects[i].Count; j++)
				{
					PhysicalObject obj = player.room.physicalObjects[i][j];
					if (obj == null) continue;
					if (obj == player || obj == player) continue;

					bool inPlayerHands = false;
					for (int g = 0; g < player.grasps.Length; g++)
					{
						if (player.grasps[g]?.grabbed == obj)
						{
							inPlayerHands = true;
							break;
						}
					}
					if (inPlayerHands) continue;

					if (obj is Spear spear && (spear.stuckInWall != null || spear.stuckInObject != null || spear.stuckInAppendage != null)) continue;
					if (obj is SeedCob or Oracle or Overseer or VoidSpawn or SilkNeedle || ModManager.Watcher && (obj is Prince)) continue;
					var creature = obj as Creature;

					if (creature != null)
					{
						if (creature is Overseer or DaddyLongLegs or GarbageWorm || creature.Template.type == MoreSlugcatsEnums.CreatureTemplateType.HunterDaddy ||
						ModManager.Watcher && (creature is FireSprite or Rattler || (creature is Barnacle barnacle && barnacle.hasShell) ||
						(creature is BoxWorm worm && worm.CanMove))) continue;
					}


					bool alreadyHeld = false;
					foreach (var t in tentacles)
					{
						if (t != null && t != this && t.heldObject == obj)
						{
							alreadyHeld = true;
							break;
						}
					}
					if (alreadyHeld) continue;

					for (int k = 0; k < obj.bodyChunks.Length; k++)
					{
						float dist = Vector2.Distance(tipPos, obj.bodyChunks[k].pos);
						if (dist < closestDist && dist < obj.bodyChunks[k].rad + 20f)
						{
							closestDist = dist;
							closestObj = obj;
							closestChunk = obj.bodyChunks[k];
						}
					}
				}
			}

			if (closestObj != null)
			{
				List<Creature> previousGrabbers = new List<Creature>();

				if (closestObj.grabbedBy != null)
				{
					for (int i = 0; i < closestObj.grabbedBy.Count; i++)
					{
						var grasp = closestObj.grabbedBy[i];
						if (grasp == null || grasp.grabber == null) continue;
						if (grasp.grabber == player as Player) continue;

						bool actuallyHolding = false;
						if (grasp.grabber.grasps != null)
						{
							for (int j = 0; j < grasp.grabber.grasps.Length; j++)
							{
								if (grasp.grabber.grasps[j]?.grabbed == closestObj)
								{
									actuallyHolding = true;
									break;
								}
							}
						}

						if (actuallyHolding && !previousGrabbers.Contains(grasp.grabber)) previousGrabbers.Add(grasp.grabber);
					}
				}

				GrabObject(closestObj, closestChunk);
				bool isTheft = false;

				foreach (var grabber in previousGrabbers)
				{
					if (grabber is Scavenger scavenger)
					{
						bool notLiked = false;

						Tracker.CreatureRepresentation creatureRepresentation = scavenger.AI?.tracker?.RepresentationForCreature(player.abstractCreature, addIfMissing: false);

						if (creatureRepresentation == null || creatureRepresentation.dynamicRelationship == null)
						{
							int playerNumber = (player.abstractCreature.state as PlayerState)?.playerNumber ?? 0;
							float like = player.abstractCreature.world.game.session.creatureCommunities.LikeOfPlayer(
								CreatureCommunities.CommunityID.Scavengers, player.abstractCreature.world.RegionNumber, playerNumber);

							if (like < 50f) notLiked = true;
						}
						else notLiked = creatureRepresentation.dynamicRelationship.currentRelationship.type == CreatureTemplate.Relationship.Type.Afraid ||
										creatureRepresentation.dynamicRelationship.currentRelationship.type == CreatureTemplate.Relationship.Type.Attacks ||
										creatureRepresentation.dynamicRelationship.currentRelationship.type == CreatureTemplate.Relationship.Type.Antagonizes ||
										creatureRepresentation.dynamicRelationship.currentRelationship.type == CreatureTemplate.Relationship.Type.StayOutOfWay ||
										creatureRepresentation.dynamicRelationship.currentRelationship.type == CreatureTemplate.Relationship.Type.Uncomfortable ||
										creatureRepresentation.dynamicRelationship.currentRelationship.type == CreatureTemplate.Relationship.Type.AgressiveRival;

						if (notLiked)
						{
							isTheft = true;
							break;
						}
					}
					else
					{
						isTheft = true;
						break;
					}
				}

				if (isTheft) foreach (var grabber in previousGrabbers) if (grabber?.room != null) grabber.room.socialEventRecognizer.Theft(closestObj, player, grabber);

				player.room?.PlaySound(PickAppropriatePickupSound(closestObj), tipPos);
			}
			else mode = TentacleMode.Reaching;
		}
		public void GrabObject(PhysicalObject obj, BodyChunk chunk)
		{
			if (obj == null || chunk == null) return;

			heldObject = obj;
			grabChunk = chunk;
			mode = TentacleMode.Holding;
			grabTime = Time.time;

			if (player.abstractCreature != null && obj.abstractPhysicalObject != null)
			{
				bool alreadyExists = false;
				foreach (var stick in player.abstractCreature.stuckObjects)
				{
					if (stick is TentacleGripStick tgs && tgs.A == player.abstractCreature && tgs.B == obj.abstractPhysicalObject && tgs.tentacleIndex == tentacleIndex)
					{
						alreadyExists = true;
						break;
					}
				}

				if (!alreadyExists) new TentacleGripStick(player.abstractCreature, obj.abstractPhysicalObject, tentacleIndex);
			}

			Plugin.Logger?.LogDebug($"Tentacle {tentacleIndex} grabbed {obj}");
		}
		private void HoldObject()
		{
			if (heldObject == null || grabChunk == null)
			{
				mode = TentacleMode.Idle;
				return;
			}

			if (IsInWeakState()) ReleaseObject(true);
		}

		public bool IsInWeakState()
		{
			if (player == null) return false;
			if (player.room != null) return false;

			bool isSpasming = false;
			for (int i = 0; i < player.room.updateList.Count; i++)
			{
				if (player.room.updateList[i] is CreatureSpasmer spasmer)
				{
					try
					{
						var critField = typeof(CreatureSpasmer).GetField("crit", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
						if (critField != null)
						{
							Creature target = critField.GetValue(spasmer) as Creature;
							if (target == player)
							{
								isSpasming = true;
								break;
							}
						}
					}
					catch { }
				}
			}

			if (player.dead || player.Stunned || isSpasming ||
				(Random.value < 0.5f && (player.exhausted || player.lungsExhausted || player.gourmandExhausted)) ||
				(Random.value < 0.3f && (player.saintWeakness > 10 || player.Wounded || player.Malnourished))) return true;

			return false;
		}
		private float GetTremorIntensity()
		{
			if (player == null) return 0f;

			float intensity = 0f;

			if (player.exhausted) intensity += 0.3f;
			if (player.lungsExhausted) intensity += 0.2f;
			if (player.gourmandExhausted) intensity += 0.25f;
			if (player.Wounded) intensity += 0.4f;
			if (player.Malnourished) intensity += 0.2f;
			if (player.saintWeakness > 0) intensity += Mathf.Min(0.5f, player.saintWeakness / 20f);
			if (player.mushroomEffect > 0f) intensity += player.mushroomEffect * 0.5f;
			if (player.State is PlayerState state && state.permanentDamageTracking > 0) intensity += Mathf.Min(0.6f, (float)state.permanentDamageTracking);
			if (player.aerobicLevel > 0.7f) intensity += (player.aerobicLevel - 0.7f) * 1.5f;

			intensity += Random.value * 0.1f;

			return Mathf.Clamp01(intensity);
		}

		private void RestoreOriginalMasses(PhysicalObject obj)
		{
			if (originalMasses.TryGetValue(obj, out float[] masses))
			{
				for (int i = 0; i < obj.bodyChunks.Length && i < masses.Length; i++) obj.bodyChunks[i].mass = masses[i];
				originalMasses.Remove(obj);
			}
		}
		public void ReleaseObject(bool releaseAllGrasps = false)
		{
			if (heldObject != null)
			{
				RestoreOriginalMasses(heldObject);

				if (player.abstractCreature != null)
				{
					for (int i = player.abstractCreature.stuckObjects.Count - 1; i >= 0; i--)
					{
						if (player.abstractCreature.stuckObjects[i] is TentacleGripStick tgs)
						{
							if (tgs.A == player.abstractCreature && tgs.B == heldObject.abstractPhysicalObject && tgs.tentacleIndex == tentacleIndex)
							{
								player.abstractCreature.stuckObjects[i].Deactivate();
								break;
							}
							else if (releaseAllGrasps && tgs.A == player.abstractCreature && tgs.B == heldObject.abstractPhysicalObject)
							{
								player.abstractCreature.stuckObjects[i].Deactivate();
							}
						}
					}
				}
			}

			heldObject = null;
			grabChunk = null;
			mode = TentacleMode.Idle;
			grabTime = 0f;
		}
		private SoundID PickAppropriateThrowSound(PhysicalObject obj)
		{
			if (obj is ScavengerBomb) return SoundID.Slugcat_Throw_Bomb;
			if (obj is Creature) return SoundID.Slugcat_Throw_Creature;
			if (obj is FlareBomb) return SoundID.Slugcat_Throw_Flare_Bomb;
			if (obj is Rock) return SoundID.Slugcat_Throw_Rock;
			if (obj is PuffBall) return SoundID.Slugcat_Throw_Puffball;
			if (obj is Spear) return SoundID.Slugcat_Throw_Spear;
			return SoundID.Dart_Maggot_Whizz_By;
		}
		private SoundID PickAppropriatePickupSound(PhysicalObject obj)
		{
			if (obj is ScavengerBomb) return SoundID.Slugcat_Pick_Up_Bomb;
			if (obj is Creature) return SoundID.Slugcat_Pick_Up_Creature;
			if (obj is FlareBomb) return SoundID.Slugcat_Pick_Up_Flare_Bomb;
			if (obj is FlyLure) return SoundID.Slugcat_Pick_Up_Fly_Lure;
			if (obj is Rock) return SoundID.Slugcat_Pick_Up_Rock;
			if (obj is PuffBall) return SoundID.Slugcat_Pick_Up_Puffball;
			if (obj is Spear) return SoundID.Slugcat_Pick_Up_Spear;
			if (obj is VultureMask) return SoundID.Vulture_Mask_Pick_Up;
			return SoundID.Daddy_And_Bro_Tentacle_Grab_Creature;
		}

		private Vector2 FindBestAttachPointInDirection(Vector2 direction, float maxDistance)
		{
			Vector2 startPos = player.mainBodyChunk.pos;
			Vector2 bestPos = Vector2.zero;
			float bestScore = -1f;

			for (float dist = 10f; dist <= maxDistance; dist += 10f)
			{
				Vector2 checkPos = startPos + direction * dist;
				IntVector2 tilePos = player.room.GetTilePosition(checkPos);

				if (player.room.GetTile(tilePos).Terrain != Room.Tile.TerrainType.Air && player.room.GetTile(tilePos).Terrain != Room.Tile.TerrainType.ShortcutEntrance ||
				   !player.room.GetTile(tilePos).AnyWater || player.room.GetTile(tilePos).AnyBeam)
				{
					Vector2 attachPos = Custom.RestrictInRect(checkPos, player.room.TileRect(tilePos).Shrink(5f));
					float score = 1f / (dist + 0.1f);

					if (score > bestScore && player.room.VisualContact(startPos, attachPos))
					{
						bestScore = score;
						bestPos = attachPos;
					}
				}
			}

			return bestPos;
		}
		private Vector2 FindBestAttachPointInRadius(float maxDistance)
		{
			Vector2 startPos = player.mainBodyChunk.pos;
			Vector2 bestPos = Vector2.zero;
			float bestScore = -1f;

			for (float angle = 0; angle < 360; angle += 30f)
			{
				Vector2 dir = Custom.DegToVec(angle);

				for (float dist = 20f; dist <= maxDistance; dist += 20f)
				{
					Vector2 checkPos = startPos + dir * dist;
					IntVector2 tilePos = player.room.GetTilePosition(checkPos);

					if (player.room.GetTile(tilePos).Terrain != Room.Tile.TerrainType.Air && player.room.GetTile(tilePos).Terrain != Room.Tile.TerrainType.ShortcutEntrance ||
					   !player.room.GetTile(tilePos).AnyWater || player.room.GetTile(tilePos).AnyBeam)
					{
						Vector2 attachPos = Custom.RestrictInRect(checkPos, player.room.TileRect(tilePos).Shrink(5f));

						float angleDiff = Mathf.Abs(Mathf.DeltaAngle(angle, Custom.VecToDeg(mouseTarget - startPos)));
						float score = 1f / (dist + 0.1f) * Mathf.Lerp(1f, 0.2f, angleDiff / 180f);

						if (score > bestScore && player.room.VisualContact(startPos, attachPos))
						{
							bestScore = score;
							bestPos = attachPos;
						}
					}
				}
			}

			return bestPos;
		}

		public void InitiateSprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam)
		{
			if (firstSprite < 0 || firstSprite >= sLeaser.sprites.Length)
			{
				Plugin.Logger?.LogError($"Invalid firstSprite index: {firstSprite} in SparklerTentacles (tentacle {tentacleIndex})");
				return;
			}

			mesh = TriangleMesh.MakeLongMesh(segments, false, true);
			mesh.verticeColors = new Color[segments * 4];
			mesh.shader = rCam.room.game.rainWorld.Shaders["Basic"];
			sLeaser.sprites[firstSprite] = mesh;

			Plugin.Logger?.LogDebug($"Initiated tentacle {tentacleIndex} with firstSprite {firstSprite}, segments {segments}, vertices {mesh.vertices.Length}");
		}
		public void DrawSprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, float ts, Vector2 camPos)
		{
			try
			{
				if (firstSprite < 0) return;
				if (player == null || player.room == null) return;
				if (firstSprite >= sLeaser.sprites.Length || sLeaser.sprites[firstSprite] == null) return;
				if (mesh == null)
				{
					mesh = sLeaser.sprites[firstSprite] as TriangleMesh;
					if (mesh == null) return;
				}
				if (mesh.vertices == null) return;
				int requiredVertices = segments * 4;
				if (mesh.vertices.Length < requiredVertices) return;
				if (mesh.verticeColors == null || mesh.verticeColors.Length < requiredVertices) return;
				if (pos == null || lastPos == null)
				{
					Plugin.Logger?.LogError($"pos or lastPos is null for tentacle {tentacleIndex}");
					return;
				}
				if (pos.Length < segments || lastPos.Length < segments)
				{
					Plugin.Logger?.LogError($"pos.Length={pos.Length} < segments={segments}");
					return;
				}

				Vector2 basePos = BasePos(ts);
				RoomPalette palette = rCam.currentPalette;
				Color playerColor = player.ShortCutColor();

				for (int j = 0; j < segments - 1; j++)
				{
					int vertIndex = j * 4;
					if (vertIndex + 3 >= mesh.vertices.Length) break;

					Vector2 p0 = (j == 0) ? basePos : Vector2.Lerp(lastPos[j], pos[j], ts);
					Vector2 p1 = Vector2.Lerp(lastPos[j + 1], pos[j + 1], ts);

					Vector2 delta = p1 - p0;
					if (delta.sqrMagnitude < 0.0001f) delta = Vector2.up;

					Vector2 dir = delta.normalized;
					Vector2 perp = Custom.PerpendicularVector(dir);

					float progress = j / (float)(segments - 1);
					float width = Mathf.Lerp(thickness, thickness * 0.4f, progress);

					Vector2 v0 = p0 - perp * width * 0.5f - camPos;
					Vector2 v1 = p0 + perp * width * 0.5f - camPos;
					Vector2 v2 = p1 - perp * width * 0.5f - camPos;
					Vector2 v3 = p1 + perp * width * 0.5f - camPos;

					mesh.MoveVertice(vertIndex + 0, v0);
					mesh.MoveVertice(vertIndex + 1, v1);
					mesh.MoveVertice(vertIndex + 2, v2);
					mesh.MoveVertice(vertIndex + 3, v3);

					Color segmentColor = Color.Lerp(playerColor, palette.blackColor, progress * 0.5f);

					if (player.GetCat()?.burningCat > 0f)
					{
						float burnPulse = Mathf.Sin(Time.time * 30f) * 0.5f + 0.5f;
						segmentColor = Color.Lerp(segmentColor, Color.Lerp(Color.white, Color.magenta, burnPulse), 0.7f);
					}

					if (targetTremorIntensity > 0f) segmentColor = Color.Lerp(segmentColor, Color.red, targetTremorIntensity * 0.3f);

					for (int v = 0; v < 4; v++) mesh.verticeColors[vertIndex + v] = segmentColor;
				}
			}
			catch (Exception ex)
			{
				Plugin.Logger?.LogError($"DrawSprites exception for tentacle {tentacleIndex}: {ex.Message}\n{ex.StackTrace}");
			}
		}
		public void AddToContainer(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, FContainer cont)
		{
			if (firstSprite < 0 || firstSprite >= sLeaser.sprites.Length) return;
			if (cont == null) cont = rCam.ReturnFContainer("Background");

			var sprite = sLeaser.sprites[firstSprite];
			if (sprite != null)
			{
				sprite.RemoveFromContainer();
				cont.AddChild(sprite);
				Plugin.Logger?.LogDebug($"Added tentacle {tentacleIndex} sprite {firstSprite} to container");
			}
			else Plugin.Logger?.LogError($"Sprite at index {firstSprite} is null for tentacle {tentacleIndex}");
		}

		public void Destroy()
		{
			if (player.abstractCreature != null)
			{
				for (int i = player.abstractCreature.stuckObjects.Count - 1; i >= 0; i--)
				{
					var stuck = player.abstractCreature.stuckObjects[i];
					if (stuck is AbstractPhysicalObject.CreatureGripStick gripStick && gripStick.A == player.abstractCreature && gripStick.grasp < pos.Length)
					{
						player.abstractCreature.stuckObjects.RemoveAt(i);
					}
				}
			}
			if (mesh != null) mesh = null;
			for (int i = 0; i < tentacles.Length; i++) tentacles[i] = null;
		}
	}

	public class SparklerTentaclesManager : UpdatableAndDeletable
	{
		private GraphicsModule pg;
		private Player player => pg.owner as Player;
		public SparklerTentacles[] tentacles;
		public int tentacleCount = 6;
		private Vector2 mouseTarget;
		private int lastThrownTentacleIndex = -1;
		private SharedPhysics.TerrainCollisionData scratchTerrainCollisionData;

		public SparklerTentaclesManager(GraphicsModule owner, BodyChunk chunk, int count)
		{
			this.pg = owner;
			tentacles = new SparklerTentacles[count];

			for (int i = 0; i < count; i++)
			{
				tentacles[i] = new SparklerTentacles(owner, chunk, i, 10f, 0.5f, 0.5f, -1);
				tentacles[i].tentacles = tentacles;
				tentacles[i].tentacleIndex = i;
			}
		}
		public void Update()
		{
			foreach (var t in tentacles) t?.Update();
		}
	}
}