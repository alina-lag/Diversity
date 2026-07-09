using BepInEx.Logging;
using MoreSlugcats;
using RWCustom;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Watcher;

namespace Diversity
{
	public class VoidSpawnMinion : PhysicalObject, IProvideWarmth
	{
		float IProvideWarmth.warmth => RainWorldGame.DefaultHeatSourceWarmth * 0.15f;
		Room IProvideWarmth.loadedRoom => room;
		float IProvideWarmth.range => 350f * (sizeFac / 3f);
		Vector2 IProvideWarmth.Position() { return base.firstChunk.pos; }
		private AbstractCreature ownerCreature;
		private Creature currentThreat = null;
		internal Creature forcedTarget = null;
		private bool IHaveDementia = false;
		private float urgency = 0f;
		private int urgencyTimer = 0;
		private int attackCooldown = 0;
		private int feedingCooldown = 0;
		private int forgetTargetTimer = 0;
		private int nutritionFromDamage = 0;
		internal int forcedTargetPersistence = 0;
		private int threatAssessmentCooldown = 0;
		private int continuousAttackCounter = 0;
		private int attackSequenceTimer = 0;
		private float baseSwimSpeed;
		internal Color commandEffectColor = Color.white;
		private Dictionary<Creature, int> targetCooldowns = new Dictionary<Creature, int>();
		private Dictionary<Creature, int> forgottenTargets = new Dictionary<Creature, int>();
		private List<AdvancedThreatAssessment.ThreatData> currentThreats = new List<AdvancedThreatAssessment.ThreatData>();

		public abstract class Behavior
		{
			public VoidSpawnMinion owner;

			public virtual Vector2 SwimTowards => owner.mainBody[0].pos;

			public Behavior(VoidSpawnMinion owner)
			{
				this.owner = owner;
			}
		}

		public class FollowPlayer : Behavior
		{
			public override Vector2 SwimTowards
			{
				get
				{
					Player player = null;
					float num = 0f;
					foreach (AbstractCreature player3 in owner.room.game.Players)
					{
						Player player2 = null;
						if (player3.realizedCreature != null)
						{
							player2 = player3.realizedCreature as Player;
						}

						if (player2 != null && player2.room != null && player2.room.abstractRoom.index == owner.room.abstractRoom.index)
						{
							float num2 = Vector2.Distance(owner.firstChunk.pos, player2.mainBodyChunk.pos);
							if (player == null || num2 < num)
							{
								player = player2;
								num = num2;
							}
						}
					}

					if (player != null)
					{
						if (player.standingInWarpPointProtectionTime > 0 || player.warpPointCooldown > 0)
						{
							return owner.mainBody[0].pos + Custom.DirVec(player.mainBodyChunk.pos, owner.mainBody[0].pos) * 400f;
						}

						return player.mainBodyChunk.pos;
					}

					return new Vector2(owner.mainBody[0].pos.x, owner.mainBody[1].pos.y);
				}
			}

			public FollowPlayer(VoidSpawnMinion owner, Room room)
				: base(owner)
			{
			}
		}

		public class CircleSwarm : Behavior
		{
			public float currentDegree;

			public Vector2 currentCenter;

			private int currentDirection;

			public Vector2 variance;

			public float boredom;

			public int boredomTickCheck = 90;

			public Vector2 positionPlusVariance
			{
				get
				{
					float num = 1f;
					if (Mathf.Abs(Custom.eightDirections[currentDirection].x) == 1 && Mathf.Abs(Custom.eightDirections[currentDirection].y) == 1)
					{
						num = 0.75f;
					}

					return variance + Custom.IntVector2ToVector2(Custom.eightDirections[currentDirection]) * 165f * num;
				}
			}

			public override Vector2 SwimTowards
			{
				get
				{
					using (List<AbstractCreature>.Enumerator enumerator = owner.room.game.Players.GetEnumerator())
					{
						if (enumerator.MoveNext())
						{
							AbstractCreature current = enumerator.Current;
							Player player = null;
							if (current.realizedCreature != null)
							{
								player = current.realizedCreature as Player;
							}

							if (player != null && player.room != null && player.room.abstractRoom.index == owner.room.abstractRoom.index)
							{
								if (Custom.DistLess(owner.firstChunk.pos, player.mainBodyChunk.pos + positionPlusVariance, 45f))
								{
									currentDirection++;
									if (currentDirection >= Custom.eightDirections.Length)
									{
										currentDirection = 0;
									}

									GetNewVariance();
								}

								return player.mainBodyChunk.pos + positionPlusVariance;
							}

							owner.behavior = new BezierSwarm(owner, owner.room);
							return owner.mainBody[0].pos;
						}
					}

					return Vector2.zero;
				}
			}

			public CircleSwarm(VoidSpawnMinion owner, Room room)
				: base(owner)
			{
				currentDirection = UnityEngine.Random.Range(0, 7);
				GetNewVariance();
			}

			public void GetNewVariance()
			{
				variance = new Vector2(UnityEngine.Random.Range(-45f, 45f), UnityEngine.Random.Range(-45f, 45f));
			}

			public void GetNewCenter()
			{
				_ = UnityEngine.Random.value;
				_ = 0.5f;
			}
		}

		public class BezierSwarm : Behavior
		{
			public Vector2[] BezierPoints = new Vector2[4];

			public float currentT;

			public bool hasBezierPoints;

			public int followingAmount;

			public bool isFollowing;

			public Vector2 variance;

			public BezierSwarm leader;

			public float interestInPlayer;

			public override Vector2 SwimTowards
			{
				get
				{
					if (BezierPoints == null || !hasBezierPoints)
					{
						GetNewBezier();
						return owner.firstChunk.pos;
					}

					Vector2 vector = Custom.Bezier(BezierPoints[0], BezierPoints[1], BezierPoints[2], BezierPoints[3], currentT);
					foreach (AbstractCreature player2 in owner.room.game.Players)
					{
						Player player = null;
						if (player2.realizedCreature != null)
						{
							player = player2.realizedCreature as Player;
						}

						if (player != null && Custom.DistLess(player.firstChunk.pos, owner.mainBody[0].pos, 150f))
						{
							interestInPlayer = Mathf.Clamp01(interestInPlayer + 0.01f);
							if (UnityEngine.Random.value < interestInPlayer)
							{
								owner.behavior = new FollowPlayer(owner, owner.room);
								return owner.mainBody[0].pos;
							}
						}
						else
						{
							interestInPlayer = Mathf.Clamp01(interestInPlayer - 0.005f);
						}
					}

					if (Custom.DistLess(owner.firstChunk.pos, vector + variance, 35f))
					{
						if (currentT < 1f)
						{
							variance = new Vector2(UnityEngine.Random.Range(-100, 100), UnityEngine.Random.Range(-100, 100));
							currentT += 0.1f;
						}
						else
						{
							GetNewBezier();
						}
					}

					return vector + variance;
				}
			}

			public BezierSwarm(VoidSpawnMinion owner, Room room) : base(owner)
			{
				variance = new Vector2(UnityEngine.Random.Range(-150, 150), UnityEngine.Random.Range(-150, 150));
			}

			public void GetNewBezier()
			{
				if (followingAmount < 0)
				{
					if (leader != null)
					{
						BezierPoints = leader.BezierPoints;
						return;
					}

					foreach (VoidSpawnMinion voidSpawn in owner.voidMinionSpawns)
					{
						if (voidSpawn.behavior is BezierSwarm)
						{
							BezierSwarm bezierSwarm = voidSpawn.behavior as BezierSwarm;
							if (bezierSwarm.hasBezierPoints && !bezierSwarm.isFollowing && bezierSwarm.followingAmount < 10 && (BezierPoints == null || (BezierPoints != null && bezierSwarm.BezierPoints[0] != BezierPoints[0])))
							{
								leader = bezierSwarm;
								isFollowing = true;
								bezierSwarm.followingAmount++;
								BezierPoints = new Vector2[4];
								BezierPoints = bezierSwarm.BezierPoints;
								hasBezierPoints = true;
								currentT = 0f;
								return;
							}
						}
					}
				}

				if (owner.mainBody[0].pos == Vector2.zero)
				{
					return;
				}

				foreach (AbstractCreature player2 in owner.room.game.Players)
				{
					Player player = null;
					if (player2.realizedCreature != null)
					{
						player = player2.realizedCreature as Player;
					}

					if (player != null && player.room != null && player.room.abstractRoom.index == owner.room.abstractRoom.index && !Custom.DistLess(player.firstChunk.pos, owner.mainBody[0].pos, 75f))
					{
						currentT = 0f;
						BezierPoints = new Vector2[4];
						BezierPoints[0] = owner.mainBody[0].pos;
						BezierPoints[1] = owner.mainBody[0].pos + new Vector2(UnityEngine.Random.Range(-1000f, 1000f), UnityEngine.Random.Range(-200f, 1000f));
						BezierPoints[2] = player.firstChunk.pos + new Vector2(UnityEngine.Random.Range(-350f, 350f), UnityEngine.Random.Range(-200f, 600f));
						BezierPoints[3] = player.firstChunk.pos;
						hasBezierPoints = true;
						break;
					}

					bool num = owner.room.PixelWidth / 2f < owner.mainBody[0].pos.x;
					currentT = 0f;
					BezierPoints = new Vector2[4];
					BezierPoints[0] = owner.mainBody[0].pos;
					BezierPoints[1] = owner.mainBody[0].pos + new Vector2(UnityEngine.Random.Range(-1000f, 1000f), UnityEngine.Random.Range(-200f, 1000f));
					if (num)
					{
						Vector2 vector = new Vector2(UnityEngine.Random.Range(0f, owner.room.PixelWidth / 2f), owner.room.PixelHeight / 2f);
						BezierPoints[2] = new Vector2(Mathf.Clamp(vector.x + UnityEngine.Random.Range(0f, 1000f), 0f, owner.room.PixelWidth), Mathf.Clamp(vector.y + UnityEngine.Random.Range(-500f, 500f), 0f, owner.room.PixelHeight));
						BezierPoints[3] = vector;
					}
					else
					{
						Vector2 vector2 = new Vector2(UnityEngine.Random.Range(owner.room.PixelWidth / 2f, owner.room.PixelWidth), owner.room.PixelHeight / 2f);
						BezierPoints[2] = new Vector2(Mathf.Clamp(vector2.x + UnityEngine.Random.Range(-1000f, 0f), 0f, owner.room.PixelWidth), Mathf.Clamp(vector2.y + UnityEngine.Random.Range(-500f, 500f), 0f, owner.room.PixelHeight));
						BezierPoints[3] = vector2;
					}
				}

				isFollowing = false;
			}
		}

		public class ThreatCircleSwarm : Behavior
		{
			public Creature threat;
			public Vector2 currentCenter;
			private int currentDirection;
			public Vector2 variance;
			public Vector2 positionPlusVariance
			{
				get
				{
					float num = 1f;
					if (Mathf.Abs(Custom.eightDirections[currentDirection].x) == 1 && Mathf.Abs(Custom.eightDirections[currentDirection].y) == 1)
					{
						num = 0.75f;
					}
					return variance + Custom.IntVector2ToVector2(Custom.eightDirections[currentDirection]) * 60f * num;
				}
			}

			public override Vector2 SwimTowards
			{
				get
				{
					if (threat == null || threat.dead || threat.room != owner.room)
					{
						owner.behavior = new FollowPlayer(owner, owner.room);
						return owner.mainBody[0].pos;
					}

					currentCenter = threat.firstChunk.pos;

					if (Custom.DistLess(owner.firstChunk.pos, currentCenter + positionPlusVariance, 35f))
					{
						currentDirection++;
						if (currentDirection >= Custom.eightDirections.Length)
						{
							currentDirection = 0;
						}
						GetNewVariance();
					}
					return currentCenter + positionPlusVariance;
				}
			}

			public ThreatCircleSwarm(VoidSpawnMinion owner, Room room, Creature threat)
				: base(owner)
			{
				this.threat = threat;
				currentDirection = UnityEngine.Random.Range(0, 7);
				GetNewVariance();
			}

			public void GetNewVariance()
			{
				variance = new Vector2(UnityEngine.Random.Range(-25f, 25f), UnityEngine.Random.Range(-25f, 25f));
			}
		}

		public class AdvancedThreatAssessment
		{
			public class ThreatData
			{
				public Creature creature;
				public float baseThreat;
				public float distanceFactor;
				public float speedFactor;
				public float relativeSpeedFactor;
				public float aggressionFactor;
				public float totalThreat;
				public Vector2 predictedPosition;
				public float timeToReachPlayer;
			}

			public static List<ThreatData> AssessThreats(Player player, Room room, Vector2 assessorPosition)
			{
				var threats = new List<ThreatData>();

				if (player?.room?.abstractRoom?.entities == null) return threats;

				foreach (var entity in room.abstractRoom.entities)
				{
					try
					{
						if (entity is AbstractCreature abstractCreature &&
							abstractCreature.realizedCreature != null)
						{
							var creature = abstractCreature.realizedCreature;

							if (creature == null || creature == player || creature.dead) continue;
							if (!IsValidThreat(creature, player) || HelpingHand.HelperMethods.ThreatAsesser.DontTouchAtAll(creature, null)
								|| !HelpingHand.HelperMethods.ThreatAsesser.FriendlyFire(creature)) continue;

							var threatData = CalculateThreatData(creature, player, room, assessorPosition);
							if (threatData?.totalThreat > 0.1f) threats.Add(threatData);
						}
					}
					catch (Exception e)
					{
						UnityEngine.Debug.LogWarning($"Error assessing threat for entity: {e.Message}");
						continue;
					}
				}
				return threats.OrderByDescending(t => t?.totalThreat ?? 0f).ToList();
			}

			private static ThreatData CalculateThreatData(Creature creature, Player player, Room room, Vector2 assessorPosition)
			{
				var data = new ThreatData { creature = creature };

				data.baseThreat = creature.Template.dangerousToPlayer;

				float distToPlayer = Vector2.Distance(creature.DangerPos, player.mainBodyChunk.pos);
				data.distanceFactor = Mathf.Pow(Mathf.InverseLerp(800f, 100f, distToPlayer), 0.7f);

				float creatureSpeed = creature.firstChunk.vel.magnitude;
				data.speedFactor = Mathf.InverseLerp(2f, 15f, creatureSpeed);

				Vector2 toPlayer = player.mainBodyChunk.pos - creature.DangerPos;
				float dotProduct = Vector2.Dot(creature.firstChunk.vel.normalized, toPlayer.normalized);

				data.relativeSpeedFactor = Mathf.Clamp01((dotProduct + 1f) / 2f);
				data.aggressionFactor = GetAggressionFactor(creature, player);
				data.predictedPosition = PredictFuturePosition(creature, player, 1.5f);
				data.timeToReachPlayer = CalculateTimeToReachPlayer(creature, player);
				data.totalThreat = CalculateTotalThreat(data, player);

				return data;
			}

			private static float GetAggressionFactor(Creature creature, Player player)
			{
				float aggression = 1f;

				if (creature.abstractCreature.abstractAI != null && creature.abstractCreature.abstractAI.RealAI != null)
				{
					aggression = creature.abstractCreature.abstractAI.RealAI.CurrentPlayerAggression(player.abstractCreature);
				}

				if (creature is Lizard lizard)
				{
					if (lizard.AI != null && lizard.AI.focusCreature?.representedCreature == player.abstractCreature) aggression = Mathf.Max(aggression, 0.8f);
				}
				else if (creature is Scavenger scavenger)
				{
					if (scavenger.abstractCreature.personality.aggression > 0.5f) aggression = Mathf.Max(aggression, scavenger.abstractCreature.personality.aggression);
				}
				else if (creature is Vulture vulture)
				{
					if (vulture.AI.focusCreature?.representedCreature == player.abstractCreature) aggression = Mathf.Max(aggression, 0.9f);
				}

				return aggression;
			}

			private static Vector2 PredictFuturePosition(Creature creature, Player player, float timeAhead)
			{
				Vector2 currentPos = creature.DangerPos;
				Vector2 velocity = creature.firstChunk.vel;
				Vector2 predictedPos = currentPos + velocity * timeAhead;

				if (creature.abstractCreature.abstractAI != null)
				{
					Vector2 toPlayer = player.mainBodyChunk.pos - currentPos;
					float pursuitStrength = GetAggressionFactor(creature, player);
					predictedPos += toPlayer.normalized * pursuitStrength * 2f;
				}

				return predictedPos;
			}

			private static float CalculateTimeToReachPlayer(Creature creature, Player player)
			{
				float distance = Vector2.Distance(creature.DangerPos, player.mainBodyChunk.pos);
				float approachSpeed = Vector2.Dot(creature.firstChunk.vel, (player.mainBodyChunk.pos - creature.DangerPos).normalized);

				approachSpeed = Mathf.Max(approachSpeed, 1f);
				return distance / approachSpeed;
			}

			private static float CalculateTotalThreat(ThreatData data, Player player)
			{
				float threat = data.baseThreat;

				threat *= data.distanceFactor;
				threat *= 1f + data.speedFactor * 0.5f;
				threat *= 1f + data.relativeSpeedFactor * 0.8f;
				threat *= data.aggressionFactor;

				if (data.timeToReachPlayer < 2f) threat *= 2f;
				else if (data.timeToReachPlayer < 5f) threat *= 1.5f;
				if (PriorityTargetSystem.IsPriorityTarget(data.creature, null, player.room.abstractRoom.name)) threat *= 2f;

				return Mathf.Clamp01(threat);
			}

			internal static bool IsForcedTargetValid(Creature creature, Player player)
			{
				if (creature == null || !creature.dead || creature.room != player.room) return false;
				if (creature == player && !HelpingHand.HelperMethods.ThreatAsesser.FriendlyFire(creature)) return false;
				if (HelpingHand.HelperMethods.ThreatAsesser.DontTouchAtAll(creature, null)) return false;

				float distToPlayer = Vector2.Distance(player.mainBodyChunk.pos, creature.firstChunk.pos);
				return distToPlayer < 600f;
			}

			public static bool IsValidThreat(Creature creature, Player player)
			{
				if (creature == null || creature.dead || creature.room != player.room) return false;
				if (creature == player) return false;

				if (HelpingHand.HelperMethods.ThreatAsesser.IsFriendly(creature)) return false;
				if (HelpingHand.HelperMethods.ThreatAsesser.DontTouchAtAll(creature, null) || !HelpingHand.HelperMethods.ThreatAsesser.FriendlyFire(creature)) return false;

				float distToPlayer = Vector2.Distance(player.mainBodyChunk.pos, creature.firstChunk.pos);
				return distToPlayer < 600f;
			}

			public static class PriorityTargetSystem
			{
				public enum Timeline
				{
					Survivor,
					Hunter,
					Monk,
					Artificer,
					Gourmand,
					Rivulet,
					Saint,
					Spear,
				}
				public class RoomTargetRule
				{
					public string RoomContains { get; set; }
					public Func<Creature, UpdatableAndDeletable, bool> Condition { get; set; }
					public List<Timeline> ApplicableTimelines { get; set; }
					public List<Timeline> ExcludedTimelines { get; set; } = new List<Timeline>();
					public int Priority { get; set; } = 1;
				}
				public static Timeline GetTimelineForPlayer(Player player)
				{
					if (player == null || player.slugcatStats == null) return Timeline.Survivor;

					var slugcatClass = player.SlugCatClass;

					if (slugcatClass == SlugcatStats.Name.White) return Timeline.Survivor;
					if (slugcatClass == SlugcatStats.Name.Red) return Timeline.Hunter;
					if (slugcatClass == SlugcatStats.Name.Yellow) return Timeline.Monk;
					if (slugcatClass == MoreSlugcatsEnums.SlugcatStatsName.Artificer) return Timeline.Artificer;
					if (slugcatClass == MoreSlugcatsEnums.SlugcatStatsName.Gourmand) return Timeline.Gourmand;
					if (slugcatClass == MoreSlugcatsEnums.SlugcatStatsName.Rivulet) return Timeline.Rivulet;
					if (slugcatClass == MoreSlugcatsEnums.SlugcatStatsName.Saint) return Timeline.Saint;
					if (slugcatClass == MoreSlugcatsEnums.SlugcatStatsName.Spear) return Timeline.Spear;

					return Timeline.Survivor;
				}

				public static readonly List<RoomTargetRule> RoomRules = new()
				{
					new() { RoomContains = "CC", Condition = (creature, updatable) =>
						creature is Centipede ||
						creature.Template.type == CreatureTemplate.Type.WhiteLizard ||
						creature.Template.type == CreatureTemplate.Type.CyanLizard },
					new() { RoomContains = "DS", Condition = (creature, updatable) =>
						creature.Template.type == CreatureTemplate.Type.GreenLizard ||
						creature.Template.type == CreatureTemplate.Type.WhiteLizard ||
						creature.Template.type == CreatureTemplate.Type.Salamander },
					new() { RoomContains = "DM", Condition = (creature, updatable) =>
						creature is Spider or BigSpider ||
						creature.Template.type == CreatureTemplate.Type.YellowLizard },
					new() { RoomContains = "GW", Condition = (creature, updatable) => creature is Centipede },
					new() { RoomContains = "HI", Condition = (creature, updatable) =>
						creature is Vulture ||
						creature.Template.type == CreatureTemplate.Type.WhiteLizard ||
						creature.Template.type == CreatureTemplate.Type.CyanLizard ||
						creature.Template.type == DLCSharedEnums.CreatureTemplateType.ZoopLizard },
					new() { RoomContains = "LC", Condition = (creature, updatable) =>
						creature is Vulture ||
						creature.Template.type == CreatureTemplate.Type.YellowLizard ||
						creature.Template.type == CreatureTemplate.Type.CyanLizard },
					new() { RoomContains = "LF", Condition = (creature, updatable) =>
						creature is Vulture or Centipede ||
						creature.Template.type == CreatureTemplate.Type.GreenLizard ||
						creature.Template.type == CreatureTemplate.Type.WhiteLizard },
					new() { RoomContains = "LM", Condition = (creature, updatable) =>
						creature.Template.type == CreatureTemplate.Type.WhiteLizard ||
						creature.Template.type == CreatureTemplate.Type.CyanLizard ||
						creature.Template.type == CreatureTemplate.Type.Salamander },
					new() { RoomContains = "MS", Condition = (creature, updatable) =>
						creature is Vulture ||
						creature.Template.type == DLCSharedEnums.CreatureTemplateType.AquaCenti ||
						creature.Template.type == DLCSharedEnums.CreatureTemplateType.EelLizard },
					new() { RoomContains = "OE", Condition = (creature, updatable) =>
						creature is Centipede ||
						creature.Template.type == CreatureTemplate.Type.GreenLizard ||
						creature.Template.type == DLCSharedEnums.CreatureTemplateType.SpitLizard },
					new() { RoomContains = "SB", Condition = (creature, updatable) =>
						creature is Centipede ||
						creature.Template.type == CreatureTemplate.Type.BlackLizard ||
						creature.Template.type == DLCSharedEnums.CreatureTemplateType.SpitLizard },
					new() { RoomContains = "SH", Condition = (creature, updatable) => creature is Spider or MirosBird or BigSpider,
						ExcludedTimelines = new List<Timeline> { Timeline.Spear, Timeline.Artificer }},
					new() { RoomContains = "SH", Condition = (creature, updatable) =>
						creature is Spider or MirosBird ||
						creature.Template.type == DLCSharedEnums.CreatureTemplateType.MirosVulture ||
						creature.Template.type == CreatureTemplate.Type.SpitterSpider,
						ApplicableTimelines = new List<Timeline> { Timeline.Spear, Timeline.Artificer }},
					new() { RoomContains = "SI", Condition = (creature, updatable) =>
						creature is Vulture ||
						creature.Template.type == CreatureTemplate.Type.YellowLizard ||
						creature.Template.type == CreatureTemplate.Type.WhiteLizard },
					new() { RoomContains = "SL", Condition = (creature, updatable) =>
						creature.Template.type == CreatureTemplate.Type.Salamander ||
						creature.Template.type == DLCSharedEnums.CreatureTemplateType.AquaCenti },
					new() { RoomContains = "SU", Condition = (creature, updatable) =>
						creature is Vulture ||
						creature.Template.type == CreatureTemplate.Type.GreenLizard ||
						creature.Template.type == CreatureTemplate.Type.CyanLizard ||
						creature.Template.type == CreatureTemplate.Type.PinkLizard },
					new() { RoomContains = "UG", Condition = (creature, updatable) =>
						creature is Centipede ||
						creature.Template.type == CreatureTemplate.Type.TentaclePlant },
					new() { RoomContains = "UW", Condition = (creature, updatable) =>
						creature.Template.type == CreatureTemplate.Type.SpitterSpider ||
						creature.Template.type == CreatureTemplate.Type.YellowLizard ||
						creature.Template.type == CreatureTemplate.Type.WhiteLizard },
					new() { RoomContains = "VS", Condition = (creature, updatable) =>
						creature is Centipede ||
						creature.Template.type == CreatureTemplate.Type.BlackLizard },
					new() { RoomContains = "SW", Condition = (creature, updatable) =>
						creature.Template.type == CreatureTemplate.Type.YellowLizard ||
						creature.Template.type == CreatureTemplate.Type.GreenLizard ||
						creature.Template.type == DiversityEnums.CreatureTemplateType.ForestLizard },
					new() { RoomContains = "OL", Condition = (creature, updatable) =>
						creature.Template.type == DiversityEnums.CreatureTemplateType.ForestLizard ||
						creature.Template.type == CreatureTemplate.Type.YellowLizard }
				};

				public static readonly List<RoomTargetRule> WatcherRoomRules = new()
				{
					new() { RoomContains = "WARC", Condition = (creature, updatable) =>
						creature.Template.type == WatcherEnums.CreatureTemplateType.BasiliskLizard },
					new() { RoomContains = "WARB", Condition = (creature, updatable) =>
						creature.Template.type == CreatureTemplate.Type.Salamander },
					new() { RoomContains = "WARD", Condition = (creature, updatable) =>
						creature.Template.type == CreatureTemplate.Type.CyanLizard ||
						creature.Template.type == CreatureTemplate.Type.WhiteLizard },
					new() { RoomContains = "WARE", Condition = (creature, updatable) =>
						creature.Template.type == CreatureTemplate.Type.YellowLizard },
					new() { RoomContains = "WARF", Condition = (creature, updatable) =>
						creature.Template.type == CreatureTemplate.Type.CyanLizard ||
						creature.Template.type == CreatureTemplate.Type.WhiteLizard },
					new() { RoomContains = "WARG", Condition = (creature, updatable) =>
						creature.Template.type == CreatureTemplate.Type.GreenLizard ||
						creature.Template.type == CreatureTemplate.Type.PinkLizard },
					new() { RoomContains = "WBLA", Condition = (creature, updatable) =>
						IsLocustSwarm(updatable) ||
						creature.Template.type == DLCSharedEnums.CreatureTemplateType.SpitLizard ||
						creature.Template.type == WatcherEnums.CreatureTemplateType.IndigoLizard },
					new() { RoomContains = "WMPA", Condition = (creature, updatable) =>
						IsLocustSwarm(updatable) ||
						creature.Template.type == CreatureTemplate.Type.PinkLizard ||
						creature.Template.type == CreatureTemplate.Type.YellowLizard ||
						creature.Template.type == WatcherEnums.CreatureTemplateType.PeachLizard },
					new() { RoomContains = "WPGA", Condition = (creature, updatable) =>
						creature.Template.type == CreatureTemplate.Type.PinkLizard ||
						creature.Template.type == CreatureTemplate.Type.GreenLizard ||
						creature.Template.type == DLCSharedEnums.CreatureTemplateType.ZoopLizard },
					new() { RoomContains = "WPTA", Condition = (creature, updatable) =>
						creature.Template.type == CreatureTemplate.Type.CyanLizard ||
						creature.Template.type == CreatureTemplate.Type.YellowLizard ||
						creature.Template.type == DLCSharedEnums.CreatureTemplateType.ZoopLizard },
					new() { RoomContains = "WRFA", Condition = (creature, updatable) =>
						creature.Template.type == CreatureTemplate.Type.Salamander ||
						creature.Template.type == CreatureTemplate.Type.PinkLizard ||
						creature.Template.type == WatcherEnums.CreatureTemplateType.PeachLizard },
					new() { RoomContains = "WRFB", Condition = (creature, updatable) =>
						creature.Template.type == WatcherEnums.CreatureTemplateType.PeachLizard },
					new() { RoomContains = "WRRA", Condition = (creature, updatable) =>
						creature is Centipede ||
						creature.Template.type == CreatureTemplate.Type.WhiteLizard ||
						creature.Template.type == WatcherEnums.CreatureTemplateType.PeachLizard },
					new() { RoomContains = "WSKA", Condition = (creature, updatable) =>
						creature.Template.type == CreatureTemplate.Type.Salamander },
					new() { RoomContains = "WSKB", Condition = (creature, updatable) =>
						creature is Centipede ||
						creature.Template.type == CreatureTemplate.Type.YellowLizard },
					new() { RoomContains = "WSKC", Condition = (creature, updatable) =>
						creature.Template.type == CreatureTemplate.Type.PinkLizard ||
						creature.Template.type == CreatureTemplate.Type.CyanLizard },
					new() { RoomContains = "WSKD", Condition = (creature, updatable) =>
						creature.Template.type == CreatureTemplate.Type.PinkLizard ||
						creature.Template.type == CreatureTemplate.Type.CyanLizard ||
						creature.Template.type == CreatureTemplate.Type.WhiteLizard },
					new() { RoomContains = "WTDA", Condition = (creature, updatable) =>
						creature.Template.type == CreatureTemplate.Type.WhiteLizard },
					new() { RoomContains = "WTDB", Condition = (creature, updatable) =>
						creature is Centipede ||
						creature.Template.type == CreatureTemplate.Type.GreenLizard },
					new() { RoomContains = "WVWA", Condition = (creature, updatable) =>
						creature is TentaclePlant ||
						creature.Template.type == DLCSharedEnums.CreatureTemplateType.EelLizard },
					new() { RoomContains = "WVWB", Condition = (creature, updatable) =>
						creature.Template.type == CreatureTemplate.Type.SpitterSpider ||
						IsLocustSwarm(updatable) }
				};

				public static readonly List<CreatureTemplate.Type> GlobalPriorityTargets = new List<CreatureTemplate.Type>
				{
					CreatureTemplate.Type.BrotherLongLegs,
					CreatureTemplate.Type.DaddyLongLegs,
					CreatureTemplate.Type.RedCentipede,
					CreatureTemplate.Type.KingVulture,
					CreatureTemplate.Type.RedLizard,
					CreatureTemplate.Type.MirosBird,
					DLCSharedEnums.CreatureTemplateType.MirosVulture,
					DLCSharedEnums.CreatureTemplateType.TerrorLongLegs,
					MoreSlugcatsEnums.CreatureTemplateType.TrainLizard,
					MoreSlugcatsEnums.CreatureTemplateType.HunterDaddy
				};
				public static readonly List<CreatureTemplate.Type> WatcherGlobalPriorityTargets = new List<CreatureTemplate.Type>
				{
					WatcherEnums.CreatureTemplateType.BlizzardLizard,
					WatcherEnums.CreatureTemplateType.Angler
				};

				public static float GetTargetPriority(Creature creature, UpdatableAndDeletable updatable, string roomName, Player currentPlayer)
				{
					float priority = 0f;
					var timeline = GetTimelineForPlayer(currentPlayer);

					foreach (var rule in RoomRules)
					{
						if (roomName.Contains(rule.RoomContains) && rule.Condition(creature, updatable))
						{
							bool appliesToTimeline = false;

							if (rule.ApplicableTimelines != null && rule.ApplicableTimelines.Count > 0)
							{
								appliesToTimeline = rule.ApplicableTimelines.Contains(timeline);
							}
							else
							{
								appliesToTimeline = true;
							}

							if (rule.ExcludedTimelines != null && rule.ExcludedTimelines.Contains(timeline))
							{
								appliesToTimeline = false;
							}

							if (appliesToTimeline) priority += rule.Priority * 10f;
						}
					}
					if (ModManager.Watcher)
					{
						foreach (var rule in WatcherRoomRules)
						{
							if (rule.ApplicableTimelines.Contains(timeline) &&
								roomName.Contains(rule.RoomContains) &&
								rule.Condition(creature, updatable))
							{
								priority += rule.Priority * 10f;
							}
						}
					}

					if (GlobalPriorityTargets.Contains(creature.Template.type))
					{
						priority += 15f;
					}

					if (ModManager.Watcher && WatcherGlobalPriorityTargets.Contains(creature.Template.type))
					{
						priority += 15f;
					}

					return priority;
				}

				public static List<Creature> GetSortedTargets(Room room, Player player)
				{
					if (room == null || player == null) return new List<Creature>();

					var targets = new List<(Creature creature, float priority)>();
					var timeline = GetTimelineForPlayer(player);

					foreach (var list in room.physicalObjects)
					{
						foreach (var obj in list)
						{
							if (obj is Creature creature && creature != player && !creature.dead)
							{
								float priority = GetTargetPriority(creature, null, room.abstractRoom.name, player);
								targets.Add((creature, priority));
							}
						}
					}

					return targets.OrderByDescending(t => t.priority).Select(t => t.creature).ToList();
				}

				public static bool IsPriorityTarget(Creature creature, UpdatableAndDeletable updatable, string roomName)
				{
					foreach (var rule in RoomRules)
					{
						if (roomName.Contains(rule.RoomContains) && rule.Condition(creature, updatable))
							return true;
					}

					if (ModManager.Watcher)
					{
						foreach (var rule in WatcherRoomRules)
						{
							if (roomName.Contains(rule.RoomContains) && rule.Condition(creature, updatable))
								return true;
						}
					}

					if (GlobalPriorityTargets.Contains(creature.Template.type)) return true;
					if (ModManager.Watcher && WatcherGlobalPriorityTargets.Contains(creature.Template.type)) return true;

					return false;
				}

				public static bool IsPriorityTargetForTimeline(Creature creature, UpdatableAndDeletable updatable, string roomName, Player player)
				{
					var timeline = GetTimelineForPlayer(player);
					float priority = GetTargetPriority(creature, updatable, roomName, player);

					return priority > 5f;
				}

				private static bool IsLocustSwarm(UpdatableAndDeletable updatable)
				{
					if (updatable == null) return false;
					Type updatableType = updatable.GetType();
					return updatableType.FullName == "Watcher.LocustSystem+Swarm" || updatableType.Name == "Swarm" && updatableType.DeclaringType?.Name == "LocustSystem";
				}

				private static bool IsLocustSwarmAlternative(UpdatableAndDeletable updatable)
				{
					if (updatable == null) return false;
					var fields = updatable.GetType().GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
					bool hasLocustsField = false;
					bool hasTargetField = false;
					foreach (var field in fields)
					{
						if (field.Name == "locusts") hasLocustsField = true;
						if (field.Name == "target") hasTargetField = true;
					}
					return hasLocustsField && hasTargetField;
				}
			}
		}

		private bool ShouldSkipCreature(Creature creature, Player player)
		{
			if (creature == null || creature.dead || creature.room != player.room) return true;
			if (creature == player) return true;

			if (HelpingHand.HelperMethods.ThreatAsesser.IsFriendly(creature)) return true;
			if (HelpingHand.HelperMethods.ThreatAsesser.DontTouchAtAll(creature, null)) return true;

			return false;
		}

		private void PerformAttack(Creature enemy, bool isAggressive = false)
		{
			if (enemy == null || enemy.dead || enemy.room != room) return;

			float distance = Vector2.Distance(firstChunk.pos, enemy.firstChunk.pos);
			float maxDistance = isAggressive ? 750f : 450f;

			if (distance > maxDistance) return;

			if (UnityEngine.Random.value < 0.35f)
			{
				room.AddObject(new Spark(firstChunk.pos, Custom.RNV() * UnityEngine.Random.value * 12f, Color.yellow, null, 6, 18));
			}

			float baseDamage, stunBonus;

			if (isAggressive)
			{
				baseDamage = HelpingHand.HelperMethods.ThreatAsesser.IsRotten(enemy) ? UnityEngine.Random.Range(0.08f, 0.12f) : UnityEngine.Random.Range(0.04f, 0.08f);
				baseDamage *= DamageMultiplier;
				baseDamage *= 1f + dominance * 0.3f;
				stunBonus = 40f + (aggression * 10f);
				continuousAttackCounter++;
				attackSequenceTimer = 40;
			}
			else
			{
				baseDamage = HelpingHand.HelperMethods.ThreatAsesser.IsRotten(enemy) ? 0.15f : UnityEngine.Random.Range(0.05f, 0.1f);
				baseDamage *= DamageMultiplier;
				float damageMultiplier = Mathf.Lerp(1f, 1.5f, urgency);
				baseDamage *= damageMultiplier;
				stunBonus = Mathf.Lerp(15f, 40f, urgency);
				stunBonus += dominance * 2f;
			}

			if (enemy.firstChunk != null)
			{
				Creature.DamageType damageType = HelpingHand.HelperMethods.ThreatAsesser.IsElectric(enemy) ? Creature.DamageType.Stab : Creature.DamageType.Electric;

				try
				{
					if (ownerCreature != null) enemy.SetKillTag(ownerCreature);
					if (ownerCreature?.realizedCreature is Player ownerPlayer) room.socialEventRecognizer.WeaponAttack(null, ownerPlayer, enemy, true);

					Vector2 attackDirection = (enemy.firstChunk.pos - firstChunk.pos) / 2;
					enemy.Violence(firstChunk, attackDirection, enemy.firstChunk, null, damageType, baseDamage, stunBonus);

					nutritionFromDamage++;
					bool isFriendlyTarget = HelpingHand.HelperMethods.ThreatAsesser.IsFriendly(enemy);

					float nutritionChance = isAggressive ? (isFriendlyTarget ? 0.5f : 0.3f) : (isFriendlyTarget ? 0.25f : 0.15f);

					if (UnityEngine.Random.value < nutritionChance)
					{
						TryGiveNutritionToPlayer(1);
					}

					if (isAggressive && forcedTarget == enemy)
					{
						float drainDamage = UnityEngine.Random.Range(0.01f, 0.02f);
						enemy.Violence(firstChunk, attackDirection, enemy.firstChunk, null, Creature.DamageType.Bite, drainDamage, 5f);

						if (isFriendlyTarget && UnityEngine.Random.value < 0.3f) TryGiveNutritionToPlayer(UnityEngine.Random.value < 0.5f ? 1 : 4);
					}

					CreateAttackEffects(enemy, distance, isAggressive);
				}
				catch (System.NullReferenceException ex)
				{
					Plugin.Logger?.LogError($"Attack error: {ex.Message}");
				}
			}

			float volume = isAggressive ? 0.6f : 0.3f; room.PlaySound(SoundID.SS_AI_Give_The_Mark_Boom, firstChunk.pos, volume, 1.2f);

			attackCooldown = isAggressive ?
				Mathf.RoundToInt(Mathf.Lerp(20, 8, urgency) * (1f + bodyThickness * 0.3f)) :
				Mathf.RoundToInt(Mathf.Lerp(40, 25, urgency) * (1f + bodyThickness * 0.5f));
		}

		private void CreateAttackEffects(Creature enemy, float distance, bool isAggressive = false)
		{
			Vector2 attackDir = Custom.DirVec(firstChunk.pos, enemy.firstChunk.pos);
			int sparkCount = isAggressive ? 20 : 10;
			float sparkSpeed = isAggressive ? 20f : 10f;

			for (int i = 0; i < sparkCount; i++)
			{
				Vector2 sparkPos = firstChunk.pos + attackDir * 10f + Custom.RNV() * UnityEngine.Random.value * 15f;
				Vector2 sparkVel = attackDir * sparkSpeed + Custom.RNV() * UnityEngine.Random.value * 8f;
				room.AddObject(new Spark(sparkPos, sparkVel, new Color(1f, 0.3f, 0f), null, 12, 30));
			}

			if (forcedTarget == enemy)
			{
				for (int i = 0; i < 8; i++)
				{
					Vector2 suckPos = enemy.firstChunk.pos + Custom.RNV() * enemy.firstChunk.rad * 0.7f;
					Vector2 suckVel = Custom.DirVec(suckPos, firstChunk.pos) * 5f;
					room.AddObject(new Spark(suckPos, suckVel, new Color(0.8f, 0.1f, 0.8f), null, 8, 25));
				}
			}

			float lightSize = isAggressive ? 50f : 35f;
			room.AddObject(new Explosion.ExplosionLight(firstChunk.pos, lightSize, 1f, 75, new Color(1f, 0.5f, 0f)));

			if (distance < 150f && UnityEngine.Random.value < 0.3f)
			{
				Color absorptionColor = forcedTarget == enemy ? new Color(0.8f, 0.1f, 0.8f) : new Color(1f, 0.5f, 0f);
				float circleSize = isAggressive ? 50f : 25f;
				room.AddObject(new EnhancedVoidSpawnAbsorptionCircle(firstChunk.pos, circleSize, circleSize + 35f,
					absorptionColor, absorptionColor, 3f, true));
			}
		}

		private void UpdateThreatAssessment()
		{
			Player closestPlayer = FindClosestPlayer();
			if (closestPlayer != null)
			{
				currentThreats = AdvancedThreatAssessment.AssessThreats(closestPlayer, room, firstChunk.pos);

				if (currentThreats.Count > 0 && Time.frameCount % 60 == 0)
				{
					Plugin.Logger?.Log(LogLevel.Debug,
						$"[VoidSpawn] Threats found: {currentThreats.Count}, " +
						$"Top threat: {currentThreats[0].creature} " +
						$"with score: {currentThreats[0].totalThreat}");
				}

				UpdateUrgencyBasedOnThreats();
			}
		}

		private Creature GetHighestThreatCreature(Player player)
		{
			if (currentThreats.Count == 0) return null;

			var highestThreat = currentThreats[0];
			return highestThreat.totalThreat > 0.1f ? highestThreat.creature : null;
		}

		private void UpdateUrgencyBasedOnThreats()
		{
			if (currentThreats.Count == 0)
			{
				urgency = Mathf.Max(0f, urgency - 0.02f);
				return;
			}

			float totalThreat = 0f;
			float immediateThreat = 0f;

			foreach (var threat in currentThreats)
			{
				totalThreat += threat.totalThreat;

				if (threat.timeToReachPlayer < 3f || threat.distanceFactor > 0.8f)
				{
					immediateThreat += threat.totalThreat;
				}
			}

			float targetUrgency = Mathf.Clamp01(totalThreat * 0.7f + immediateThreat * 0.5f);

			if (targetUrgency > urgency)
			{
				urgency = Mathf.Min(urgency + 0.15f, targetUrgency);
				urgencyTimer = 180;
			}
			else if (urgencyTimer > 0)
			{
				urgencyTimer--;
			}
			else
			{
				urgency = Mathf.Max(urgency - 0.01f, 0f);
			}

			swimSpeed = baseSwimSpeed * Mathf.Lerp(1f, 1.8f, urgency);
		}

		private void HandleThreatResponse(Creature threat, Player player)
		{
			if (threat == null || threat.dead) return;

			currentThreat = threat;
			float threatDistance = Vector2.Distance(firstChunk.pos, threat.firstChunk.pos);

			if (behavior is not ThreatCircleSwarm threatSwarm || threatSwarm.threat != threat)
			{
				behavior = new ThreatCircleSwarm(this, room, threat);
			}

			if (attackCooldown <= 0 && threatDistance < GetAttackRange())
			{
				var threatData = currentThreats.Find(t => t.creature == threat);
				bool useAggressiveAttack = threatData?.totalThreat > 0.6f;

				if (useAggressiveAttack)
				{
					PerformAttack(threat, true);
				}
				else
				{
					PerformAttack(threat, false);
				}

				attackCooldown = Mathf.RoundToInt(Mathf.Lerp(60, 15, urgency));
			}
		}

		private float GetAttackRange()
		{
			return Mathf.Lerp(200f, 300f, urgency);
		}

		private void HandleNoThreatBehavior(Player player)
		{
			currentThreat = null;
			if (behavior is not FollowPlayer && behavior is not CircleSwarm)
			{
				behavior = new CircleSwarm(this, room);
			}
		}

		private Player FindClosestPlayer()
		{
			Player closestPlayer = null;
			float closestDist = float.MaxValue;

			foreach (AbstractCreature abstractPlayer in room.game.Players)
			{
				if (abstractPlayer.realizedCreature is Player player &&
					player.room != null && player.room == room)
				{
					float dist = Vector2.Distance(firstChunk.pos, player.mainBodyChunk.pos);
					if (dist < closestDist)
					{
						closestDist = dist;
						closestPlayer = player;
					}
				}
			}

			return closestPlayer;
		}

		private void TryGiveNutritionToPlayer(int foodAmount)
		{
			Player closestPlayer = FindClosestPlayer();
			if (closestPlayer != null && feedingCooldown <= 0)
			{
				if (foodAmount >= 4)
				{
					closestPlayer.AddFood(1);
					feedingCooldown = 120;
				}
				else
				{
					closestPlayer.playerState.quarterFoodPoints = foodAmount;
					feedingCooldown = 60;
				}

				room.AddObject(new Spark(firstChunk.pos, Custom.DirVec(firstChunk.pos, closestPlayer.mainBodyChunk.pos) * 3f, new Color(1f, 1f, 0f), null, 15, 30));
			}
		}

		private void UpdateTargetCooldowns()
		{
			List<Creature> creaturesToCheck = new List<Creature>(targetCooldowns.Keys);
			List<Creature> toRemove = new List<Creature>();

			foreach (var creature in creaturesToCheck)
			{
				if (targetCooldowns.ContainsKey(creature))
				{
					targetCooldowns[creature] = targetCooldowns[creature] - 1;
					if (targetCooldowns[creature] <= 0 || creature == null || creature.dead || creature.slatedForDeletetion) toRemove.Add(creature);
				}
			}

			foreach (var creature in toRemove) targetCooldowns.Remove(creature);
		}

		private void UpdateForgetTargetSystem()
		{
			List<Creature> creaturesToCheck = new List<Creature>(forgottenTargets.Keys);
			List<Creature> toRemove = new List<Creature>();

			foreach (var creature in creaturesToCheck)
			{
				if (forgottenTargets.ContainsKey(creature))
				{
					forgottenTargets[creature] = forgottenTargets[creature] - 1;
					if (forgottenTargets[creature] <= 0 || creature == null || creature.dead || creature.slatedForDeletetion)
					{
						toRemove.Add(creature);
					}
				}
			}

			foreach (var creature in toRemove)
			{
				forgottenTargets.Remove(creature);
			}

			if (attackSequenceTimer > 0)
			{
				attackSequenceTimer--;
				if (attackSequenceTimer == 0)
				{
					continuousAttackCounter = 0;
				}
			}

			if (forgetTargetTimer > 0)
			{
				forgetTargetTimer--;
				if (forgetTargetTimer == 0)
				{
					IHaveDementia = false;
					forcedTarget = null;
					currentThreat = null;
				}
			}

			if (IHaveDementia && behavior is not FollowPlayer)
			{
				behavior = new FollowPlayer(this, room);
			}
		}

		private void UpdateNutritionSystem()
		{
			if (feedingCooldown > 0)
			{
				feedingCooldown--;
			}

			if (UnityEngine.Random.value < 0.0002f)
			{
				TryGiveNutritionToPlayer(4);
			}
		}

		private void AutoAttackThreats(Player player)
		{
			if (player == null || room == null) return;

			Creature closestThreat = null;
			float closestDist = float.MaxValue;

			foreach (var creature in GetAllCreaturesInRoom())
			{
				if (ShouldSkipCreature(creature, player)) continue;

				float distToMe = Vector2.Distance(firstChunk.pos, creature.firstChunk.pos);
				float distToPlayer = Vector2.Distance(creature.firstChunk.pos, player.mainBodyChunk.pos);

				bool isThreatening = creature.Template.dangerousToPlayer >= 0.01f ||
									(creature.abstractCreature.abstractAI?.RealAI?.CurrentPlayerAggression(player.abstractCreature) ?? 0) >= 0.5f;

				if (isThreatening && distToPlayer < 600f && distToMe < 400f && distToMe < closestDist)
				{
					closestThreat = creature;
					closestDist = distToMe;
				}
			}

			if (closestThreat != null && forcedTarget == null && closestDist < 280f)
			{
				currentThreat = closestThreat;

				if (behavior is not ThreatCircleSwarm threatSwarm || threatSwarm.threat != closestThreat)
				{
					behavior = new ThreatCircleSwarm(this, room, closestThreat);
				}

				if (attackCooldown <= 0) PerformAttack(closestThreat, false);
			}
		}

		private IEnumerable<Creature> GetAllCreaturesInRoom()
		{
			foreach (var list in room.physicalObjects)
			{
				foreach (var obj in list)
				{
					if (obj is Creature creature && !creature.dead && creature.room == room)
					{
						yield return creature;
					}
				}
			}
		}

		private void UpdateVoidMinionSpawnsList()
		{
			if (room == null || voidMinionSpawns == null) return;

			voidMinionSpawns.Clear();

			foreach (var list in room.physicalObjects)
			{
				foreach (var obj in list)
				{
					if (obj is VoidSpawnMinion minion && minion != this && minion.room == room)
					{
						voidMinionSpawns.Add(minion);
					}
				}
			}
		}

		public void UpdateDefenseBehavior()
		{
			if (room == null || behavior == null) return;

			Player closestPlayer = FindClosestPlayer();
			if (closestPlayer == null) return;

			UpdateVoidMinionSpawnsList();

			if (attackCooldown > 0) attackCooldown--;

			if (voidMinionSpawns != null && voidMinionSpawns.Count >= 2) CheckForSwarmLeadership();

			//if (Time.frameCount % 60 == 0)
			//         {
			//             Plugin.Logger?.Log(LogLevel.Debug,
			//                 $"[VoidSpawn] State - Behavior: {behavior.GetType().Name}, " +
			//                 $"Threat: {currentThreat}, Attack CD: {attackCooldown}, " +
			//                 $"Distance to threat: {(currentThreat != null ? Vector2.Distance(firstChunk.pos, currentThreat.firstChunk.pos) : 0)}");
			//         }

			AutoAttackThreats(closestPlayer);

			float baseSpeed = baseSwimSpeed * SpeedMultiplier * Mathf.Lerp(0.8f, 1.2f, energyLevel);
			swimSpeed = baseSpeed;

			Creature emergencyThreat = FindEmergencyThreat();
			if (emergencyThreat != null && !emergencyThreat.dead && emergencyThreat.room == room)
			{
				float distToEmergency = Vector2.Distance(firstChunk.pos, emergencyThreat.firstChunk.pos);
				if (distToEmergency < 320f)
				{
					urgency = 1f;
					urgencyTimer = 180;
					swimSpeed = baseSwimSpeed * 2f;
					currentThreat = emergencyThreat;
					forcedTarget = emergencyThreat;
					forcedTargetPersistence = 120;

					if (behavior is not ThreatCircleSwarm || (behavior as ThreatCircleSwarm).threat != emergencyThreat) behavior = new ThreatCircleSwarm(this, room, emergencyThreat);

					if (attackCooldown <= 0 && distToEmergency < 280f) PerformAttack(emergencyThreat, true);
					return;
				}
			}

			if (forcedTarget != null && !forcedTarget.dead && forcedTarget.room == room)
			{
				float distToForced = Vector2.Distance(firstChunk.pos, forcedTarget.firstChunk.pos);
				if (distToForced < 600f)
				{
					currentThreat = forcedTarget;
					if (!(behavior is ThreatCircleSwarm) || (behavior as ThreatCircleSwarm).threat != forcedTarget) behavior = new ThreatCircleSwarm(this, room, forcedTarget);

					if (attackCooldown <= 0 && distToForced < 280f) PerformAttack(emergencyThreat, true);
					return;
				}
			}

			if (threatAssessmentCooldown <= 0)
			{
				try { UpdateThreatAssessment(); }
				catch (Exception e)
				{
					UnityEngine.Debug.LogError($"Error in threat assessment: {e.Message}");
					currentThreats = new List<AdvancedThreatAssessment.ThreatData>();
					currentThreat = null;
				}
				threatAssessmentCooldown = 10;
			}
			else threatAssessmentCooldown--;

			if (IHaveDementia)
			{
				behavior = new FollowPlayer(this, room);
				return;
			}

			if (closestPlayer == null || Vector2.Distance(firstChunk.pos, closestPlayer.mainBodyChunk.pos) > 600f) return;

			if (ShouldFollowDominantSpawn(closestPlayer)) return;
			Creature highestThreat = GetHighestThreatCreature(closestPlayer);
			if (highestThreat != null && !ShouldSkipCreature(highestThreat, closestPlayer)) HandleThreatResponse(highestThreat, closestPlayer);
			else HandleNoThreatBehavior(closestPlayer);
		}

		private Creature FindEmergencyThreat()
		{
			Creature closestEnemy = null;
			float closestDist = float.MaxValue;

			foreach (var list in room.physicalObjects)
			{
				foreach (var obj in list)
				{
					if (obj is Creature creature && !creature.dead && creature.room == room && IsEmergencyThreat(creature))
					{
						float dist = Vector2.Distance(firstChunk.pos, creature.firstChunk.pos);

						if (dist < 320f && dist < closestDist)
						{
							closestEnemy = creature;
							closestDist = dist;
						}
					}
				}
			}

			return closestEnemy;
		}

		private bool IsEmergencyThreat(Creature creature)
		{
			if (creature is Player) return false;
			if (HelpingHand.HelperMethods.ThreatAsesser.IsFriendly(creature)) return false;
			if (HelpingHand.HelperMethods.ThreatAsesser.DontTouchAtAll(creature, null)) return false;
			if (creature.Template.dangerousToPlayer >= 0.5f) return true;

			Player player = FindClosestPlayer();
			if (player != null)
			{
				if (creature.abstractCreature.abstractAI != null)
				{
					float aggression = creature.abstractCreature.abstractAI.RealAI.CurrentPlayerAggression(player.abstractCreature);
					if (aggression > 0.5f) return true;
				}

				if (creature.firstChunk.vel.magnitude > 5f) return true;

				Vector2 toPlayer = player.mainBodyChunk.pos - creature.firstChunk.pos;
				if (toPlayer.magnitude < 400f && Vector2.Dot(creature.firstChunk.vel.normalized, toPlayer.normalized) > 0.7f)
				{
					return true;
				}
			}

			return creature.Template.dangerousToPlayer >= 0.3f;
		}

		private void CheckForSwarmLeadership()
		{
			if (voidMinionSpawns == null || voidMinionSpawns.Count == 0) return;

			if (dominance > 0.7f && currentThreat != null && behavior is ThreatCircleSwarm)
			{
				AttractFollowersToTarget(currentThreat);
			}
		}

		private bool ShouldFollowDominantSpawn(Player player)
		{
			if (dominance > 0.6f) return false;
			if (voidMinionSpawns == null || voidMinionSpawns.Count == 0) return false;

			foreach (var voidSpawn in voidMinionSpawns)
			{
				if (voidSpawn == null || voidSpawn == this || voidSpawn.room != room) continue;

				if (voidSpawn.dominance > dominance + 0.2f && voidSpawn.currentThreat != null &&
					voidSpawn.behavior is ThreatCircleSwarm && Vector2.Distance(firstChunk.pos, voidSpawn.firstChunk.pos) < 400f)
				{
					if (UnityEngine.Random.value < FollowChance)
					{
						currentThreat = voidSpawn.currentThreat;
						if (!(behavior is ThreatCircleSwarm) || (behavior as ThreatCircleSwarm).threat != currentThreat)
						{
							behavior = new ThreatCircleSwarm(this, room, currentThreat);
						}
						return true;
					}
				}
			}
			return false;
		}

		private void AttractFollowersToTarget(Creature target)
		{
			if (voidMinionSpawns == null || voidMinionSpawns.Count == 0) return;

			foreach (var voidSpawn in voidMinionSpawns)
			{
				if (voidSpawn != null && voidSpawn != this && voidSpawn.dominance < dominance - 0.2f && Vector2.Distance(firstChunk.pos, voidSpawn.firstChunk.pos) < 300f)
				{
					if (UnityEngine.Random.value < 0.02f)
					{
						room.AddObject(new Spark(voidSpawn.firstChunk.pos, Custom.DirVec(voidSpawn.firstChunk.pos, firstChunk.pos) * 3f, new Color(1f, 0.8f, 0.2f), null, 8, 20));
					}
				}
			}
		}

		private void UpdateCommandPersistence()
		{
			if (forcedTargetPersistence > 0)
			{
				forcedTargetPersistence--;

				if (forcedTargetPersistence == 0 && forcedTarget != null)
				{
					forcedTarget = null;
					if (behavior is ThreatCircleSwarm) behavior = new CircleSwarm(this, room);
				}
			}
		}

		public void SetOwner(AbstractCreature owner)
		{
			ownerCreature = owner;
		}

		public BodyChunk[] mainBody;
		public List<VoidSpawnMinion> voidMinionSpawns;
		public float swimCycle;
		public float sizeFac;
		public float swimSpeed;
		public float dominance;
		public float energyLevel;
		public float aggression;
		public float bodyThickness;
		public float headWidth;
		public float antennaLength;
		public float SpeedMultiplier => Mathf.Lerp(1f, 1.6f, 1f - bodyThickness);
		public float DamageMultiplier => Mathf.Lerp(1.2f, 1.9f, aggression);
		public float FollowChance => Mathf.Lerp(0.1f, 0.8f, dominance);
		public Behavior behavior;
		public bool canBeDestroyed;
		public bool culled;
		public bool lastCulled;
		public float fade;
		public float lastFade;
		public bool consious = true;
		public float voidMeltInRoom;
		public bool dayLightMode;
		public int timeUntilFadeout;
		public bool startFadeOut;
		public int playerProximityTime;
		private int tick;

		public VoidSpawnMinion(AbstractPhysicalObject abstractPhysicalObject, float voidMeltInRoom, bool dayLightMode, AbstractCreature owner = null) : base(abstractPhysicalObject)
		{
			GenerateBody();
			voidMinionSpawns = new List<VoidSpawnMinion>();
			this.voidMeltInRoom = voidMeltInRoom;
			this.dayLightMode = dayLightMode;
			baseSwimSpeed = swimSpeed;
			base.airFriction = 1f;
			base.gravity = 0f;
			bounce = 0f;
			surfaceFriction = 0.4f;
			collisionLayer = 0;
			base.waterFriction = 1f;
			base.buoyancy = 0f;
			swimCycle = UnityEngine.Random.value;
			base.CollideWithTerrain = false;
			base.CollideWithObjects = false;
			canBeHitByWeapons = false;
			ownerCreature = owner;
		}

		public override void PlaceInRoom(Room placeRoom)
		{
			base.PlaceInRoom(placeRoom);
			Vector2 vector = placeRoom.MiddleOfTile(abstractPhysicalObject.pos);
			Vector2 vector2 = Custom.RNV();
			if (behavior != null)
			{
				vector2 = Custom.DirVec(vector, behavior.SwimTowards);
			}

			for (int i = 0; i < base.bodyChunks.Length; i++)
			{
				base.bodyChunks[i].HardSetPosition(vector + vector2 * 2f);
			}

			if (base.graphicsModule != null)
			{
				base.graphicsModule.Reset();
			}
		}

		private void GenerateBody()
		{
			int bodySegments = UnityEngine.Random.Range(6, 10);
			int chunkCount = 0;
			List<BodyChunk> ChunkAmount = new List<BodyChunk>();
			List<BodyChunkConnection> ChunkConnectionAmount = new List<BodyChunkConnection>();

			energyLevel = UnityEngine.Random.value;
			aggression = UnityEngine.Random.value;
			bodyThickness = Mathf.Lerp(0.2f, 0.8f, UnityEngine.Random.value);
			headWidth = Mathf.Lerp(0.3f, 1f, aggression);
			antennaLength = Mathf.Lerp(0.5f, 1.5f, dominance);

			float headRadius = Mathf.Lerp(8f, 12f, headWidth);
			float tailRadius = Mathf.Lerp(Mathf.Lerp(0.5f, 4f, UnityEngine.Random.value), headRadius / 1.5f, UnityEngine.Random.value);
			float radiusCurve = Mathf.Lerp(0.1f, 0.7f, UnityEngine.Random.value);

			sizeFac = Mathf.Lerp(0.5f, 1.2f, bodyThickness) * 2f;
			swimSpeed = Mathf.Lerp(0.9f, 1.3f, energyLevel) * SpeedMultiplier;
			dominance = Mathf.InverseLerp(0f, 2.4f, sizeFac);
			dominance *= Mathf.InverseLerp(3f, 8f, bodySegments);
			dominance *= antennaLength;

			for (int i = 0; i < bodySegments; i++)
			{
				float segmentPosition = (float)i / (float)(bodySegments - 1);
				float radiusMultiplier = 1f + (bodyThickness * 0.5f);
				float currentRadius = Mathf.Lerp(Mathf.Lerp(headRadius, tailRadius, segmentPosition), Mathf.Lerp(tailRadius, headRadius,
					Mathf.Sin(Mathf.Pow(segmentPosition, radiusCurve) * (float)Math.PI)), 0.5f) * sizeFac * radiusMultiplier;
				float mass = currentRadius * 0.1f * (1f + bodyThickness * 0.3f);
				ChunkAmount.Add(new BodyChunk(this, chunkCount, default(Vector2), currentRadius, mass));

				if (i > 0)
				{
					ChunkConnectionAmount.Add(new BodyChunkConnection(ChunkAmount[i - 1], ChunkAmount[i],
						Mathf.Lerp((ChunkAmount[i - 1].rad + ChunkAmount[i].rad) * 1.25f /*Расстояние с запасом*/,
						Mathf.Max(ChunkAmount[i - 1].rad, ChunkAmount[i].rad) /*Минимальное расстояние*/, 0.5f),
						BodyChunkConnection.Type.Normal, 1f /*Эластичность*/, -1f /*Автоматический расчёт симметрии веса*/));
				}

				chunkCount++;
			}

			mainBody = ChunkAmount.ToArray();
			base.bodyChunks = ChunkAmount.ToArray();
			bodyChunkConnections = ChunkConnectionAmount.ToArray();
		}
		public override void InitiateGraphicsModule()
		{
			if (base.graphicsModule == null)
			{
				base.graphicsModule = new VoidSpawnMinionGraphics(this);
			}
		}

		public override void Update(bool eu)
		{
			base.Update(eu);
			if (voidMinionSpawns == null)
			{
				voidMinionSpawns = new List<VoidSpawnMinion>();
			}
			tick++;
			lastFade = fade;
			swimSpeed = baseSwimSpeed * SpeedMultiplier * Mathf.Lerp(0.8f, 1.2f, energyLevel);

			if (base.graphicsModule is VoidSpawnMinionGraphics graphics)
			{
				culled = !room.ViewedByAnyCamera(mainBody[0].pos, 300f) || !graphics.VisibleAtGlowDist(mainBody[0].pos, graphics.glowPos, 100f);

				if (!culled && lastCulled)
				{
					graphics.Reset();
				}
				lastCulled = culled;
			}

			UpdateCommandPersistence();
			UpdateDefenseBehavior();
			UpdateTargetCooldowns();
			UpdateForgetTargetSystem();
			UpdateNutritionSystem();

			if (timeUntilFadeout > 0)
			{
				timeUntilFadeout--;
				if (timeUntilFadeout == 0) startFadeOut = true;
			}

			for (int i = 0; i < base.bodyChunks.Length; i++) mainBody[i].vel *= Custom.LerpMap(mainBody[i].vel.magnitude, 0.2f * sizeFac, 6f * sizeFac, 1f, 0.7f);

			if (consious)
			{
				float currentSwimSpeed = swimSpeed;
				float speedLimit = -1f;
				if (behavior != null)
				{
					float distance = Mathf.InverseLerp(25f, 300f, Vector2.Distance(mainBody[0].pos, behavior.SwimTowards)) * Mathf.Abs(Mathf.Sin((float)tick * 1f / ((float)Math.PI * 6f)));
					speedLimit = Mathf.Lerp(0.5f, 10f, distance);
					currentSwimSpeed *= Mathf.Lerp(0.2f, 1.25f, distance);
					if (playerProximityTime > 0)
					{
						speedLimit = 0.1f;
						currentSwimSpeed *= 0.1f;
					}
				}

				currentSwimSpeed *= energyLevel;
				swimCycle += 0.2f * currentSwimSpeed;
				Vector2 ownerPosition = mainBody[mainBody.Length - 1].pos + Custom.DirVec(mainBody[0].pos, mainBody[mainBody.Length - 1].pos) * 100f;
				if (behavior != null)
				{
					ownerPosition = behavior.SwimTowards;
				}

				Vector2 vector = Custom.DirVec(mainBody[0].pos, ownerPosition);
				for (int j = 0; j < mainBody.Length; j++)
				{
					float bodyPull = (float)j / ((float)mainBody.Length - 1f);
					mainBody[j].vel += vector * Mathf.Lerp(1f, -1f, Mathf.InverseLerp(0f, 0.5f, bodyPull)) * Mathf.InverseLerp(0.5f, 0f, bodyPull) * 0.06f * sizeFac * currentSwimSpeed;
					if (j < mainBody.Length - 1)
					{
						Vector2 vector2 = Custom.DirVec(mainBody[j + 1].pos, mainBody[j].pos);
						mainBody[j].vel += (vector2 + Custom.PerpendicularVector(vector2) *
							Mathf.Sin(swimCycle - (float)j * 1.2f) * 0.8f * Mathf.Pow(bodyPull, 0.3f)).normalized * 0.2f * sizeFac * currentSwimSpeed;
					}

					if (speedLimit >= 0f && mainBody[j].vel.x > speedLimit) mainBody[j].vel.x *= 0.8f;
					if (speedLimit >= 0f && mainBody[j].vel.y > speedLimit) mainBody[j].vel.y *= 0.8f;
				}

				mainBody[0].vel += vector * 0.2f * sizeFac * Mathf.Pow(currentSwimSpeed, 2f);
			}

			for (int k = 2; k < mainBody.Length; k++)
			{
				WeightedPush(k - 2, k, Custom.DirVec(mainBody[k].pos, mainBody[k - 2].pos), 0.1f * sizeFac);
			}

			if (!room.RoomRect.Vector2Inside(mainBody[0].pos) && !room.ViewedByAnyCamera(mainBody[0].pos, 200f)) if (canBeDestroyed) Destroy();
				else canBeDestroyed = true;

			if (base.graphicsModule is VoidSpawnMinionGraphics)
			{
				culled = !room.ViewedByAnyCamera(mainBody[0].pos, 300f) ||
						 !(base.graphicsModule as VoidSpawnMinionGraphics).VisibleAtGlowDist(mainBody[0].pos,
						  (base.graphicsModule as VoidSpawnMinionGraphics).glowPos, 100f);
				if (!culled && lastCulled)
				{
					(base.graphicsModule as VoidSpawnMinionGraphics).Reset();
				}

				lastCulled = culled;
			}

			playerProximityTime--;
		}

		private static VoidSpawnMinion FindClosestVoidSpawnMinion(Player player, float maxDistance)
		{
			VoidSpawnMinion closestMinion = null;
			float closestDist = float.MaxValue;

			foreach (var list in player.room.physicalObjects)
			{
				foreach (var obj in list)
				{
					if (obj is VoidSpawnMinion minion && minion.room == player.room)
					{
						float dist = Vector2.Distance(minion.firstChunk.pos, player.mainBodyChunk.pos);
						if (dist < closestDist && dist < maxDistance)
						{
							closestMinion = minion;
							closestDist = dist;
						}
					}
				}
			}

			return closestMinion;
		}
	}
}