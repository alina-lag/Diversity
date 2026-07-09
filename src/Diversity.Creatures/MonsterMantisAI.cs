using MoreSlugcats;
using Noise;
using OpenXmlPowerTools;
using RWCustom;
using System;
using System.Collections.Generic;
using UnityEngine;
using Watcher;

namespace Diversity
{
	public class MonsterMantisAI : ArtificialIntelligence, IUseARelationshipTracker, IAINoiseReaction, IReactToSocialEvents, FriendTracker.IHaveFriendTracker
	{
		public class Behavior : ExtEnum<Behavior>
		{
			public static readonly Behavior Idle = new Behavior("Idle", register: true);
			public static readonly Behavior InvestigateSound = new Behavior("InvestigateSound", register: true);
			public static readonly Behavior Travelling = new Behavior("Travelling", register: true);
			public static readonly Behavior EscapeRain = new Behavior("EscapeRain", register: true); 
			public static readonly Behavior TrackSpores = new Behavior("TrackSpores", register: true);
			public static readonly Behavior Kneeling = new Behavior("Kneeling", register: true);
			public static readonly Behavior GetUnstuck = new Behavior("GetUnstuck", register: true);

			public Behavior(string value, bool register = false) : base(value, register) { }
		}
		public class SporeTracker : AIModule
		{
			public SporeTracker(ArtificialIntelligence AI) : base(AI) { }
			public override void Update() { }

			public override float Utility()
			{
				if ((AI as MonsterMantisAI).goToPuffBall != null && (AI.creature.abstractAI as MonsterMantisAbstractAI).sporePos.HasValue) return 1f;
				return 0f;
			}
		}

		public MonsterMantis mantis;
		public Creature keepCloseToCreature;
		public int timeInThisRoom;
		public int kneelCounter;
		public int closeEyesCounter;
		public int tiredOfClosingEyesCounter;
		public int layDownAndRestCounter;
		public int restingCounter;
		private DebugDestinationVisualizer debugDestinationVisualizer;
		public ItemTracker.ItemRepresentation goToPuffBall;
		private WorldCoordinate? restPos;
		public float currentUtility;
		private SporeTracker sporeTracker;
		public int seriouslyStuck;
		public WorldCoordinate cantEatFromCoordinate;
		public Behavior behavior;
		public int deerPileCounter;
		public Tracker.CreatureRepresentation focusCreature;
		public WorldCoordinate inRoomDestination;
		private bool lastPlayerInAntlers;
		public int heldPuffballNotGiven;
		public List<EntityID> deniedPuffballs;
		public int minorWanderTimer;

		public bool AllowMovementBetweenRooms
		{
			get
			{
				if (!mantis.safariControlled)
				{
					return false;
				}

				return true;
			}
		}
		public WorldCoordinate? sporePos
		{
			get
			{
				return (creature.abstractAI as MonsterMantisAbstractAI).sporePos;
			}
			set
			{
				(creature.abstractAI as MonsterMantisAbstractAI).sporePos = value;
			}
		}

		public MonsterMantisAI(AbstractCreature creature, World world) : base(creature, world)
		{
			mantis = creature.realizedCreature as MonsterMantis;
			mantis.AI = this;
			AddModule(new DeerPather(this, world, creature));
			base.pathFinder.accessibilityStepsPerFrame = 60;
			base.pathFinder.stepsPerFrame = 30;
			AddModule(new Tracker(this, 10, 5, 250, 0.5f, 5, 5, 20));
			AddModule(new RainTracker(this));
			AddModule(new RelationshipTracker(this, base.tracker));
			AddModule(new UtilityComparer(this));
			AddModule(new ItemTracker(this, 10, 10, 4000, 10, stopTrackingCarried: false));
			AddModule(new DenFinder(this, creature));
			AddModule(new StuckTracker(this, trackPastPositions: true, trackNotFollowingCurrentGoal: false));
			base.stuckTracker.checkPastPositionsFrom = 0;
			base.stuckTracker.totalTrackedLastPositions = 40;
			base.stuckTracker.pastStuckPositionsCloseToIncrementStuckCounter = 35;
			base.stuckTracker.minStuckCounter = 140;
			base.stuckTracker.maxStuckCounter = 240;
			base.stuckTracker.goalSatisfactionDistance = 7;
			base.stuckTracker.AddSubModule(new StuckTracker.GetUnstuckPosCalculator(base.stuckTracker));
			sporeTracker = new SporeTracker(this);
			AddModule(sporeTracker);
			base.utilityComparer.AddComparedModule(base.rainTracker, null, 1f, 1.1f);
			base.utilityComparer.AddComparedModule(sporeTracker, null, 1f, 1.1f);
			behavior = Behavior.Idle;
			deniedPuffballs = new List<EntityID>();
		}

		public override void NewRoom(Room newRoom)
		{
			base.NewRoom(newRoom);
			timeInThisRoom = 0;

			for (int j = 0; j < newRoom.abstractRoom.entities.Count; j++)
			{
				if (newRoom.abstractRoom.entities[j] is AbstractPhysicalObject &&
				   (newRoom.abstractRoom.entities[j] as AbstractPhysicalObject).type == AbstractPhysicalObject.AbstractObjectType.PuffBall
				&& (newRoom.abstractRoom.entities[j] as AbstractPhysicalObject).realizedObject != null)
				{
					base.itemTracker.SeeItem(newRoom.abstractRoom.entities[j] as AbstractPhysicalObject);
				}
			}

			if (ModManager.MMF && MMF.cfgDeerBehavior.Value)
			{
				WorldCoordinate destination = IdleRoomWanderGoal();
				creature.abstractAI.SetDestination(destination);
				inRoomDestination = destination;
			}
			else if (base.pathFinder.GetDestination.room == newRoom.abstractRoom.index && !base.pathFinder.GetDestination.TileDefined)
			{
				creature.abstractAI.SetDestination(new WorldCoordinate(newRoom.abstractRoom.index,
					UnityEngine.Random.Range(0, newRoom.TileWidth), UnityEngine.Random.Range(newRoom.defaultWaterLevel,
					newRoom.TileHeight), base.pathFinder.GetDestination.abstractNode));
			}

			restingCounter = UnityEngine.Random.Range(90, 600);
			layDownAndRestCounter = UnityEngine.Random.Range(190, 1100);
			restPos = null;
			if (!ModManager.MMF || !MMF.cfgDeerBehavior.Value) inRoomDestination = creature.pos;
		}

		public override void Update()
		{
			focusCreature = null;
			if (deerPileCounter > 100)
			{
				base.stuckTracker.stuckCounter = Math.Min(base.stuckTracker.stuckCounter + 2, base.stuckTracker.maxStuckCounter);
				kneelCounter -= 5;
				layDownAndRestCounter -= 5;
			}

			deerPileCounter = Custom.IntClamp(deerPileCounter - 1, 0, 150);
			base.Update();
			if (creature.pos.x > 10 && creature.pos.x < mantis.room.TileWidth - 11) timeInThisRoom++;

			base.utilityComparer.GetUtilityTracker(sporeTracker).weight = 0.9f * Mathf.InverseLerp(100f, 30f, deerPileCounter);
			AIModule aIModule = base.utilityComparer.HighestUtilityModule();
			currentUtility = base.utilityComparer.HighestUtility();
			if (aIModule != null)
			{
				if (aIModule is RainTracker) behavior = Behavior.EscapeRain;
				else if (aIModule is SporeTracker) behavior = Behavior.TrackSpores;
			}

			if ((creature.abstractAI as MonsterMantisAbstractAI).damageGoHome)
			{
				currentUtility = Mathf.Max(currentUtility, 0.8f);
				behavior = Behavior.EscapeRain;
			}

			if (currentUtility < 0.1f) behavior = Behavior.Idle;

			if (!mantis.safariControlled && base.stuckTracker.Utility() > 0.9f && !mantis.Kneeling && mantis.resting < 0.5f)
			{
				seriouslyStuck++;
				if (seriouslyStuck > 100) behavior = Behavior.GetUnstuck;
			}
			else seriouslyStuck = 0;

			if (mantis.Kneeling && behavior != Behavior.EscapeRain) behavior = Behavior.Kneeling;

			if (mantis.room.game.devToolsActive && Input.GetKey("e"))
			{
				creature.abstractAI.SetDestination(mantis.room.GetWorldCoordinate((Vector2)Futile.mousePosition + mantis.room.game.cameras[0].pos));
			}

			if (mantis.room.game.devToolsActive && Input.GetKey("n"))
			{
				creature.abstractAI.SetDestination(new WorldCoordinate(mantis.room.world.offScreenDen.index, -1, -1, 0));
			}

			//if (goToPuffBall != null && (goToPuffBall.deleteMeNextFrame || !PuffBallLegal(goToPuffBall))) goToPuffBall = null;
			//if (!ModManager.MMF || !MMF.cfgDeerBehavior.Value) FindGotoPuffBall();

			//if (mantis.playersInAntlers.Count > 0)
			//{
			//	if (ModManager.MMF && MMF.cfgDeerBehavior.Value) (mantis.abstractCreature.abstractAI as MonsterMantisAbstractAI).timeInRoom = 1;

			//	layDownAndRestCounter = 0;
			//	restPos = null;
			//	if (!lastPlayerInAntlers && mantis.room.TileWidth > 180 && Mathf.Abs(inRoomDestination.x - mantis.room.TileWidth / 2) < mantis.room.TileWidth / 3)
			//	{
			//		inRoomDestination = creature.pos;
			//	}
			//}
			//else if (ModManager.MMF && MMF.cfgDeerBehavior.Value) FindGotoPuffBall();

			//lastPlayerInAntlers = mantis.playersInAntlers.Count > 0;
			//if (deerPileCounter < 50 && ((base.stuckTracker.Utility() < 0.5f) & (behavior == Behavior.Idle)))
			//{
			//	for (int i = 0; i < base.tracker.CreaturesCount; i++)
			//	{
			//		if (!(base.tracker.GetRep(i).representedCreature.creatureTemplate.type == DiversityEnums.CreatureTemplateType.MonsterMantis)
			//			|| !(base.tracker.GetRep(i).representedCreature.personality.dominance > mantis.abstractCreature.personality.dominance)
			//			|| !base.tracker.GetRep(i).VisualContact || base.tracker.GetRep(i).representedCreature.realizedCreature == null
			//			|| !((base.tracker.GetRep(i).representedCreature.realizedCreature as MonsterMantis).AI.behavior == Behavior.Idle))
			//		{
			//			continue;
			//		}

			//		Vector2 pos = base.tracker.GetRep(i).representedCreature.realizedCreature.mainBodyChunk.pos;
			//		if (Mathf.Abs(mantis.mainBodyChunk.pos.x + 150f * mantis.flipDir - pos.x) < 300f
			//			&& (base.tracker.GetRep(i).representedCreature.realizedCreature as MonsterMantis).resting < 0.7f
			//			&& Custom.DistLess(mantis.mainBodyChunk.pos + new Vector2(mantis.flipDir * 700f, 0f), pos, 900f)
			//			&& (base.tracker.GetRep(i).representedCreature.realizedCreature as MonsterMantis).flipDir != mantis.flipDir)
			//		{
			//			kneelCounter = Math.Max(kneelCounter, UnityEngine.Random.Range(40, 120));
			//			if ((base.tracker.GetRep(i).representedCreature.realizedCreature as MonsterMantis).AI.tiredOfClosingEyesCounter < 300)
			//			{
			//				(base.tracker.GetRep(i).representedCreature.realizedCreature as MonsterMantis).AI.closeEyesCounter = 5;
			//			}

			//			(base.tracker.GetRep(i).representedCreature.realizedCreature as MonsterMantis).AI.tiredOfClosingEyesCounter += 2;
			//		}
			//	}
			//}

			//kneelCounter--;
			//closeEyesCounter--;
			//layDownAndRestCounter--;
			//tiredOfClosingEyesCounter = Custom.IntClamp(tiredOfClosingEyesCounter - 1, 0, 600);
			//bool flag = false;
			//if (behavior == Behavior.Idle)
			//{
			//	if (AllowMovementBetweenRooms)
			//	{
			//		if (mantis.room.IsPositionInsideBoundries(creature.pos.Tile)) creature.abstractAI.AbstractBehavior(1);
			//		if (creature.abstractAI.destination.room != creature.pos.room) flag = true;
			//	}

			//	if (!flag)
			//	{
			//		if (!mantis.safariControlled && layDownAndRestCounter < 0 && mantis.playersInAntlers.Count == 0 && deerPileCounter < 50)
			//		{
			//			if (!restPos.HasValue)
			//			{
			//				if (base.pathFinder.GetDestination.room == creature.pos.room && base.pathFinder.GetDestination.TileDefined)
			//				{
			//					CheckRestSpot(new IntVector2((creature.pos.x + base.pathFinder.GetDestination.x) / 2, (creature.pos.y + base.pathFinder.GetDestination.y) / 2));
			//				}
			//			}
			//			else
			//			{
			//				creature.abstractAI.SetDestination(restPos.Value);
			//				if (mantis.resting > 0.5f)
			//				{
			//					restingCounter--;
			//					if (restingCounter < 1)
			//					{
			//						restingCounter = UnityEngine.Random.Range(90, 1200);
			//						layDownAndRestCounter = UnityEngine.Random.Range(190, 1100);
			//						restPos = null;
			//					}
			//				}

			//				flag = true;
			//			}
			//		}

			//		if (!flag && (creature.abstractAI.destination.room == creature.pos.room || !AllowMovementBetweenRooms))
			//		{
			//			if (!LegalInRoomDest(inRoomDestination))
			//			{
			//				minorWanderTimer++;
			//				if (minorWanderTimer > ((ModManager.MMF && MMF.cfgDeerBehavior.Value) ? 400 : (-999)))
			//				{
			//					WorldCoordinate rndm = ((!ModManager.MMF || !MMF.cfgDeerBehavior.Value)
			//						? mantis.room.GetWorldCoordinate(new IntVector2(UnityEngine.Random.Range(0, mantis.room.TileWidth),
			//						UnityEngine.Random.Range(mantis.room.defaultWaterLevel, mantis.room.TileHeight))) : IdleRoomWanderGoal());
			//					if (GoodInRoomDest(rndm))
			//					{
			//						inRoomDestination = rndm;
			//						minorWanderTimer = UnityEngine.Random.Range(-20, 60);
			//					}
			//				}
			//			}

			//			creature.abstractAI.SetDestination(inRoomDestination);
			//		}
			//	}
			//}
			//else if (behavior == Behavior.EscapeRain)
			//{
			//	if (base.denFinder.GetDenPosition().HasValue) creature.abstractAI.SetDestination(base.denFinder.GetDenPosition().Value);
			//}
			//else if (behavior == Behavior.TrackSpores)
			//{
			//	if (sporePos.HasValue)
			//	{
			//		creature.abstractAI.SetDestination(sporePos.Value);
			//		inRoomDestination = sporePos.Value;
			//		if (sporePos.Value.room == mantis.room.abstractRoom.index && Custom.DistLess(sporePos.Value.Tile, creature.pos.Tile, 17f)
			//			&& VisualContact(mantis.room.MiddleOfTile(sporePos.Value), 1f))
			//		{
			//			sporePos = null;
			//		}

			//		flag = true;
			//	}

			//	if (!flag && goToPuffBall != null)
			//	{
			//		if (goToPuffBall.BestGuessForPosition().room != creature.pos.room || Custom.ManhattanDistance(creature.pos, goToPuffBall.BestGuessForPosition()) < 6)
			//		{
			//			creature.abstractAI.SetDestination(goToPuffBall.BestGuessForPosition());
			//		}
			//		else
			//		{
			//			WorldCoordinate worldCoordinate = goToPuffBall.BestGuessForPosition();
			//			for (int j = 0; j < 2; j++)
			//			{
			//				if (base.pathFinder.CoordinateReachableAndGetbackable(worldCoordinate))
			//				{
			//					break;
			//				}

			//				worldCoordinate.y++;
			//			}

			//			creature.abstractAI.SetDestination(worldCoordinate);
			//		}

			//		if (goToPuffBall.representedItem.realizedObject != null && goToPuffBall.VisualContact
			//			&& goToPuffBall.representedItem.realizedObject.grabbedBy.Count > 0
			//			&& Custom.DistLess(mantis.mainBodyChunk.pos, goToPuffBall.representedItem.realizedObject.firstChunk.pos, 150f))
			//		{
			//			heldPuffballNotGiven++;
			//			if (heldPuffballNotGiven > 200)
			//			{
			//				Custom.Log($"pufball denied {goToPuffBall.representedItem.ID}");
			//				if (!deniedPuffballs.Contains(goToPuffBall.representedItem.ID))
			//				{
			//					deniedPuffballs.Add(goToPuffBall.representedItem.ID);
			//				}

			//				heldPuffballNotGiven = 0;
			//			}
			//		}

			//		if ((!mantis.safariControlled || (mantis.safariControlled && mantis.inputWithoutDiagonals.HasValue
			//			&& mantis.inputWithoutDiagonals.Value.pckp)) && goToPuffBall.VisualContact
			//			&& goToPuffBall.representedItem.realizedObject != null
			//			&& Custom.DistLess(mantis.mainBodyChunk.pos, goToPuffBall.representedItem.realizedObject.firstChunk.pos, 100f)
			//			&& !mantis.room.GetWorldCoordinate(goToPuffBall.representedItem.realizedObject.firstChunk.pos).CompareDisregardingNode(cantEatFromCoordinate))
			//		{
			//			mantis.EatObject(goToPuffBall.representedItem.realizedObject);
			//		}
			//	}
			//}
			//else if (behavior == Behavior.Kneeling)
			//{
			//	WorldCoordinate pos2 = creature.pos;
			//	int num = creature.pos.y;
			//	while (num >= 0 && mantis.room.aimap.TileAccessibleToCreature(pos2.x, num, creature.creatureTemplate)
			//		&& !mantis.room.GetTile(pos2.x, num - 4).wormGrass && mantis.room.aimap.getAItile(pos2.x, num).smoothedFloorAltitude > 5)
			//	{
			//		pos2.y = num;
			//		num--;
			//	}

			//	creature.abstractAI.SetDestination(pos2);
			//}
			//else if (behavior == Behavior.GetUnstuck) creature.abstractAI.SetDestination(base.stuckTracker.getUnstuckPosCalculator.unstuckGoalPosition);

			//if ((double)mantis.GetUnstuckForce > 0.5 && mantis.CloseToEdge < 0.5f && base.pathFinder.GetDestination.TileDefined
			//	&& base.pathFinder.GetDestination.room == mantis.room.abstractRoom.index)
			//{
			//	creature.abstractAI.SetDestination(base.pathFinder.GetDestination + Custom.fourDirections[UnityEngine.Random.Range(0, 4)]);
			//}
		}

		private bool LegalInRoomDest(WorldCoordinate rndm)
		{
			if (rndm.room != creature.pos.room || !rndm.TileDefined) return false;
			if (!base.pathFinder.CoordinateReachableAndGetbackable(rndm)) return false;
			if (Custom.DistLess(creature.pos.Tile, rndm.Tile, 10f)) return false;
			if (rndm.x < 5 || rndm.x > mantis.room.TileWidth - 5) return false;

			return true;
		}
		private bool GoodInRoomDest(WorldCoordinate rndm)
		{
			if (!LegalInRoomDest(rndm)) return false;

			if (mantis.room.TileWidth > 180)
			{
				if (Math.Abs(creature.pos.Tile.x - rndm.Tile.x) < mantis.room.TileWidth / 3) return false;
				if (rndm.Tile.x > 70 && rndm.Tile.x < mantis.room.TileWidth - 70) return false;
			}

			return true;
		}

		private bool PuffBallLegal(ItemTracker.ItemRepresentation itemRep)
		{
			if (ModManager.MMF && MMF.cfgDeerBehavior.Value && itemRep.representedItem.realizedObject == null)
			{
				return false;
			}

			for (int i = 0; i < itemRep.representedItem.realizedObject.grabbedBy.Count; i++)
			{
				if (itemRep.representedItem.realizedObject.grabbedBy[i].grabber is Player
					&& (itemRep.representedItem.realizedObject.grabbedBy[i].grabber as Player).playerInAntlers != null) return false;
			}

			for (int j = 0; j < base.tracker.CreaturesCount; j++)
			{
				if (base.tracker.GetRep(j).representedCreature.creatureTemplate.type == DiversityEnums.CreatureTemplateType.MonsterMantis
					&& base.tracker.GetRep(j).representedCreature.realizedCreature != null
					&& base.tracker.GetRep(j).representedCreature.personality.dominance > mantis.abstractCreature.personality.dominance
					&& (base.tracker.GetRep(j).representedCreature.abstractAI.RealAI as MonsterMantisAI).goToPuffBall != null
					&& (base.tracker.GetRep(j).representedCreature.abstractAI.RealAI as MonsterMantisAI).goToPuffBall.representedItem == itemRep.representedItem)
				{
					return false;
				}
			}

			if (!deniedPuffballs.Contains(itemRep.representedItem.ID))
			{
				if (itemRep.representedItem.realizedObject != null) return itemRep.representedItem.realizedObject.grabbedBy.Count <= 0;

				return true;
			}

			return false;
		}
		private void FindGotoPuffBall()
		{
			float num = float.MaxValue;
			if (goToPuffBall != null && !PuffBallLegal(goToPuffBall))
			{
				goToPuffBall = null;
			}

			for (int i = 0; i < base.itemTracker.ItemCount; i++)
			{
				float num2 = Vector2.Distance(mantis.mainBodyChunk.pos, mantis.room.MiddleOfTile(base.itemTracker.GetRep(i).BestGuessForPosition()));
				if (base.itemTracker.GetRep(i).representedItem.realizedObject != null && base.itemTracker.GetRep(i).representedItem.realizedObject.grabbedBy.Count > 0)
				{
					num2 = num2 * 2f + 700f;
				}

				if (base.itemTracker.GetRep(i).VisualContact) num2 -= base.itemTracker.GetRep(i).representedItem.realizedObject.firstChunk.vel.magnitude * 5f;
				if (base.itemTracker.GetRep(i) == goToPuffBall) num2 -= 300f;

				if (!base.pathFinder.CoordinateReachableAndGetbackable(base.itemTracker.GetRep(i).BestGuessForPosition() + new IntVector2(0, 2)))
				{
					num2 += 3000f;
				}

				if (base.itemTracker.GetRep(i).BestGuessForPosition().CompareDisregardingNode(cantEatFromCoordinate)) num2 = float.MaxValue;
				if (num2 < num && PuffBallLegal(base.itemTracker.GetRep(i)))
				{
					num = num2;
					goToPuffBall = base.itemTracker.GetRep(i);
				}
			}
		}

		private void CheckRestSpot(IntVector2 testSpot)
		{
			if ((ModManager.MMF && MMF.cfgDeerBehavior.Value && (testSpot.x < 31 || testSpot.x >= mantis.room.TileWidth - 30))
				|| UnityEngine.Random.value > 1f / 6f || mantis.room.aimap.getAItile(testSpot).floorAltitude > mantis.room.TileHeight)
			{
				return;
			}

			testSpot.y -= mantis.room.aimap.getAItile(testSpot).floorAltitude - 1;
			if (mantis.room.aimap.getAItile(testSpot).acc != AItile.Accessibility.Floor) return;

			int num = testSpot.x;
			int num2 = testSpot.x;
			for (int i = 0; i < 20; i++)
			{
				if (mantis.room.aimap.getAItile(num - 1, testSpot.y).acc != AItile.Accessibility.Floor) break;

				num--;
			}

			for (int j = 0; j < 20; j++)
			{
				if (mantis.room.aimap.getAItile(num2 + 1, testSpot.y).acc != AItile.Accessibility.Floor) break;

				num2++;
			}

			if (num2 - num <= 7)
			{
				return;
			}

			restPos = new WorldCoordinate(mantis.room.abstractRoom.index, (num + num2) / 2, testSpot.y + 2, -1);
			if (ModManager.MMF && MMF.cfgDeerBehavior.Value && restPos.HasValue)
			{
				IntVector2[] shortcutsIndex = creature.Room.realizedRoom.shortcutsIndex;
				for (int n = 0; n < shortcutsIndex.Length; n++)
				{
					IntVector2 intVector = shortcutsIndex[n];
					if (Vector2.Distance(intVector.ToVector2(), new Vector2(restPos.Value.x, restPos.Value.y)) < 3f)
					{
						Custom.Log("MonsterMantis rest at:", new Vector2(restPos.Value.x, restPos.Value.y).ToString());
						Custom.Log("Rest cancel, was over door! at:", intVector.ToVector2().ToString());
						restPos = null;
						break;
					}
				}
			}

			if (ModManager.MMF && MMF.cfgDeerBehavior.Value && restPos.HasValue)
			{
				for (int num3 = 0; num3 < base.tracker.CreaturesCount; num3++)
				{
					if (base.tracker.GetRep(num3).representedCreature.creatureTemplate.type == DiversityEnums.CreatureTemplateType.MonsterMantis
						&& base.tracker.GetRep(num3).representedCreature.personality.dominance > creature.personality.dominance
						&& base.tracker.GetRep(num3).representedCreature.realizedCreature != null && base.tracker.GetRep(num3).representedCreature.realizedCreature.room == mantis.room)
					{
						if (!(Custom.WorldCoordFloatDist(restPos.Value, base.tracker.GetRep(num3).BestGuessForPosition()) < 10f)
							&& (!(base.tracker.GetRep(num3).representedCreature.realizedCreature as MonsterMantis).AI.restPos.HasValue
							|| !(Custom.WorldCoordFloatDist(restPos.Value, (base.tracker.GetRep(num3).representedCreature.realizedCreature as MonsterMantis).AI.restPos.Value) < 10f)))
						{
							break;
						}

						restPos = null;
						return;
					}
				}
			}

			for (int num4 = 0; num4 < base.tracker.CreaturesCount; num4++)
			{
				if (base.tracker.GetRep(num4).representedCreature.creatureTemplate.type == DiversityEnums.CreatureTemplateType.MonsterMantis
					&& base.tracker.GetRep(num4).representedCreature.personality.dominance > creature.personality.dominance
					&& base.tracker.GetRep(num4).representedCreature.realizedCreature != null && base.tracker.GetRep(num4).representedCreature.realizedCreature.room == mantis.room)
				{
					if (Custom.WorldCoordFloatDist(restPos.Value, base.tracker.GetRep(num4).BestGuessForPosition()) < 10f
						|| ((base.tracker.GetRep(num4).representedCreature.realizedCreature as MonsterMantis).AI.restPos.HasValue
						&& Custom.WorldCoordFloatDist(restPos.Value, (base.tracker.GetRep(num4).representedCreature.realizedCreature as MonsterMantis).AI.restPos.Value) < 10f))
					{
						restPos = null;
					}

					break;
				}
			}
		}

		public override float VisualScore(Vector2 lookAtPoint, float targetSpeed) => base.VisualScore(lookAtPoint, targetSpeed);

		public override PathCost TravelPreference(MovementConnection connection, PathCost cost)
		{
			if (!AllowMovementBetweenRooms && (connection.type == MovementConnection.MovementType.OutsideRoom
				|| connection.startCoord.room != connection.destinationCoord.room))
			{
				return new PathCost(0f, PathCost.Legality.Unallowed);
			}

			for (int i = 0; i < base.tracker.CreaturesCount; i++)
			{
				if (base.tracker.GetRep(i).representedCreature.creatureTemplate.type == DiversityEnums.CreatureTemplateType.MonsterMantis
					&& base.tracker.GetRep(i).BestGuessForPosition().room == mantis.room.abstractRoom.index
					&& Custom.DistLess(connection.DestTile, base.tracker.GetRep(i).BestGuessForPosition().Tile, 7f))
				{
					cost.resistance += 250f;
				}
			}

			float num = 0f;
			if (connection.destinationCoord.room == mantis.room.abstractRoom.index && connection.destinationCoord.TileDefined)
			{
				num = Mathf.Max(Mathf.InverseLerp(10f, 0f, connection.DestTile.x), Mathf.InverseLerp(mantis.room.TileWidth - 10, mantis.room.TileWidth, connection.DestTile.x));
			}

			if (num > 0f)
			{
				cost.resistance += Mathf.InverseLerp(6f, 3f, Math.Max(mantis.room.aimap.getAItile(connection.destinationCoord).floorAltitude,
					mantis.room.aimap.getAItile(connection.destinationCoord).smoothedFloorAltitude)) * 100f * num;
				cost.resistance += Mathf.InverseLerp(mantis.room.TileHeight - 3, mantis.room.TileHeight - 1, connection.destinationCoord.y) * 100f * num;
			}

			return new PathCost(cost.resistance + Mathf.Clamp(
				Mathf.Abs(mantis.preferredHeight - (float)mantis.room.aimap.getTerrainProximity(connection.destinationCoord)), 0f, 15f) * 0.3f, cost.legality);
		}

		public override bool WantToStayInDenUntilEndOfCycle() => base.rainTracker.Utility() > 0.01f;

		public override void CreatureSpotted(bool firstSpot, Tracker.CreatureRepresentation creatureRep) { }

		public override Tracker.CreatureRepresentation CreateTrackerRepresentationForCreature(AbstractCreature otherCreature)
		{
			if (otherCreature.creatureTemplate.smallCreature) return null;

			return new Tracker.ElaborateCreatureRepresentation(base.tracker, otherCreature, 1f, 3);
		}
		AIModule IUseARelationshipTracker.ModuleToTrackRelationship(CreatureTemplate.Relationship relationship) => null;
		RelationshipTracker.TrackedCreatureState IUseARelationshipTracker.CreateTrackedCreatureState(RelationshipTracker.DynamicRelationship rel) => null;
		CreatureTemplate.Relationship IUseARelationshipTracker.UpdateDynamicRelationship(RelationshipTracker.DynamicRelationship dRelation)
		{
			return StaticRelationship(dRelation.trackerRep.representedCreature);
		}

		public void ReactToNoise(NoiseTracker.TheorizedSource source, InGameNoise noise)
		{
			if (source.creatureRep != null && source.creatureRep == base.preyTracker.MostAttractivePrey)
			{
				creature.Room.realizedRoom.PlaySound(MMFEnums.MMFSoundID.Lizard_Voice_White_A, creature.realizedCreature.mainBodyChunk.pos, 5f, 1f);
				//lizard.EnterAnimation(Lizard.Animation.PreyReSpotted, forceAnimationChange: false);
				return;
			}

			if ((behavior == Behavior.Idle || behavior == Behavior.InvestigateSound || behavior == Behavior.Travelling) && source == source.noiseTracker.soundToExamine)
			{
				creature.Room.realizedRoom.PlaySound(WatcherEnums.WatcherSoundID.Moth_Chatter_Loud, creature.realizedCreature.mainBodyChunk.pos, 5f, 1f);
				//lizard.EnterAnimation(Lizard.Animation.HearSound, forceAnimationChange: false);
				return;
			}
		}
		public void SocialEvent(SocialEventRecognizer.EventID ID, Creature subjectCrit, Creature objectCrit, PhysicalObject involvedItem)
		{
			if ((subjectCrit != null && objectCrit != null
				&& subjectCrit.abstractCreature.rippleLayer != objectCrit.abstractCreature.rippleLayer
				&& !subjectCrit.abstractCreature.rippleBothSides && !objectCrit.abstractCreature.rippleBothSides) || !(subjectCrit is Player)) return;

			Tracker.CreatureRepresentation creatureRepresentation = base.tracker.RepresentationForObject(subjectCrit, AddIfMissing: false);
			if (creatureRepresentation == null) return;

			Tracker.CreatureRepresentation creatureRepresentation2 = null;
			bool flag = objectCrit == mantis;
			if (!flag)
			{
				creatureRepresentation2 = base.tracker.RepresentationForObject(objectCrit, AddIfMissing: false);
				if (creatureRepresentation2 == null) return;
			}

			if (creatureRepresentation2 != null && creatureRepresentation.TicksSinceSeen > 40 && creatureRepresentation2.TicksSinceSeen > 40) return;

			if (ID == SocialEventRecognizer.EventID.ItemOffering)
			{
				if (flag) base.friendTracker.ItemOffered(creatureRepresentation, involvedItem);
				return;
			}

			float num = 0f;
			if (ID == SocialEventRecognizer.EventID.NonLethalAttackAttempt) num = 0.05f;
			else if (ID == SocialEventRecognizer.EventID.NonLethalAttack) num = 0.15f;
			else if (ID == SocialEventRecognizer.EventID.LethalAttackAttempt) num = 0.35f;
			else if (ID == SocialEventRecognizer.EventID.LethalAttack) num = 1f;

			if (objectCrit.dead) num /= 3f;

			if (flag)
			{
				if (base.friendTracker.friend != null && subjectCrit == base.friendTracker.friend)
				{
					if (ID == SocialEventRecognizer.EventID.NonLethalAttackAttempt || ID == SocialEventRecognizer.EventID.LethalAttackAttempt) return;
					num /= 2f;
				}

				MantisPlayerRelationChange(0f - num, subjectCrit.abstractCreature);
			}
			else if (creatureRepresentation2.dynamicRelationship.currentRelationship.type == CreatureTemplate.Relationship.Type.Afraid)
			{
				float num2 = 0.1f;
				if (base.threatTracker.GetThreatCreature(objectCrit.abstractCreature) != null)
				{
					num2 += 0.7f * Custom.LerpMap(Vector2.Distance(mantis.mainBodyChunk.pos, objectCrit.DangerPos), 120f, 320f, 1f, 0.1f);
				}

				bool flag2 = false;
				if (objectCrit.grasps != null)
				{
					for (int i = 0; i < objectCrit.grasps.Length; i++)
					{
						if (flag2) break;
						if (objectCrit.grasps[i] != null && objectCrit.grasps[i].grabbed == mantis) flag2 = true;
					}
				}

				if (flag2)
				{
					if (ID == SocialEventRecognizer.EventID.NonLethalAttack || ID == SocialEventRecognizer.EventID.LethalAttack) num = 1f;
					num2 = 2f;
				}

				MantisPlayerRelationChange(Mathf.Pow(num, 0.5f) * num2, subjectCrit.abstractCreature);
			}
			else if (creatureRepresentation2.dynamicRelationship.currentRelationship.type == CreatureTemplate.Relationship.Type.Pack)
			{
				MantisPlayerRelationChange((0f - num) * 0.75f, subjectCrit.abstractCreature);
			}
		}
		private void MantisPlayerRelationChange(float change, AbstractCreature player)
		{
			SocialMemory.Relationship orInitiateRelationship = creature.state.socialMemory.GetOrInitiateRelationship(player.ID);
			orInitiateRelationship.InfluenceTempLike(change * 1.5f);
			orInitiateRelationship.InfluenceLike(change * 0.75f);
			orInitiateRelationship.InfluenceKnow(Mathf.Abs(change) * 0.25f);
			creature.world.game.session.creatureCommunities.InfluenceLikeOfPlayer
				(creature.creatureTemplate.communityID, creature.world.RegionNumber, (player.state as PlayerState).playerNumber, change * 0.05f, 0.25f, 0.3f);
		}
		public void GiftRecieved(SocialEventRecognizer.OwnedItemOnGround giftOfferedToMe)
		{
			Custom.Log("Mantis recieved gift!");
			SocialMemory.Relationship orInitiateRelationship = creature.realizedCreature.State.socialMemory.GetOrInitiateRelationship(giftOfferedToMe.owner.abstractCreature.ID);

			bool flag = giftOfferedToMe.item is Creature && (giftOfferedToMe.item as Creature).dead;
			if (orInitiateRelationship.like > -0.9f)
			{
				if (ModManager.ChallengeModule && mantis.room.game.session is ArenaGameSession &&
					mantis.room.game.GetArenaGameSession.arenaSitting.gameTypeSetup.gameType == DLCSharedEnums.GameTypeID.Challenge
					&& mantis.room.game.GetArenaGameSession.arenaSitting.gameTypeSetup.challengeMeta.tamingDifficultyMultiplier > 0)
				{
					float num = (float)mantis.room.game.GetArenaGameSession.arenaSitting.gameTypeSetup.challengeMeta.tamingDifficultyMultiplier / 10f;
					orInitiateRelationship.InfluenceLike((flag ? 1.2f : 0.6f) / num);
					orInitiateRelationship.InfluenceTempLike((flag ? 1.7f : 0.9f) / num);
				}
				else
				{
					orInitiateRelationship.InfluenceLike((flag ? 1.2f : 0.6f) / base.friendTracker.tamingDifficlty);
					orInitiateRelationship.InfluenceTempLike((flag ? 1.7f : 0.9f) / base.friendTracker.tamingDifficlty);
				}
			}

			if (giftOfferedToMe.owner is Player)
			{
				creature.world.game.session.creatureCommunities.InfluenceLikeOfPlayer
					(creature.creatureTemplate.communityID, creature.world.RegionNumber, (!(creature.world.game.session is StoryGameSession))
					? (giftOfferedToMe.owner as Player).playerState.playerNumber : 0, 0.1f, 0.2f, 0.1f);
			}
		}

		public WorldCoordinate IdleRoomWanderGoal()
		{
			if (mantis.room == null) return mantis.abstractCreature.pos;

			float minInclusive = 0.85f;
			float maxInclusive = 1f;
			float num = mantis.flipDir * -1f;
			if (UnityEngine.Random.value < 0.4f) num = mantis.flipDir;

			int num2 = UnityEngine.Random.Range(16, 25);
			WorldCoordinate wanderCoordFromXPosition;
			do
			{
				int num3 = Mathf.Clamp((int)((float)mantis.abstractCreature.pos.x + num
					* ((float)mantis.room.TileWidth * UnityEngine.Random.Range(minInclusive, maxInclusive))), num2, mantis.room.TileWidth - num2);
				if (Mathf.Abs(mantis.abstractCreature.pos.x - num3) < 22)
				{
					num *= -1f;
					num3 = Mathf.Clamp((int)((float)mantis.abstractCreature.pos.x + num *
						((float)mantis.room.TileWidth * UnityEngine.Random.Range(minInclusive, maxInclusive))), num2, mantis.room.TileWidth - num2);
				}

				wanderCoordFromXPosition = GetWanderCoordFromXPosition(num3);
				num2 += 7;
			}
			while (num2 <= 80 && mantis.room.GetTile(wanderCoordFromXPosition).Solid);
			return wanderCoordFromXPosition;
		}
		public WorldCoordinate GetWanderCoordFromXPosition(int tileX)
		{
			int i = 0;
			int num = mantis.abstractCreature.pos.y;
			for (; i < 2000; i += 20)
			{
				if (LegalInRoomDest(mantis.room.GetWorldCoordinate(new Vector2((float)tileX * 20f, i))))
				{
					num = Mathf.Clamp(i / 20 + (int)mantis.preferredHeight + UnityEngine.Random.Range(-15, 15), 0, mantis.room.TileHeight - 2);
					if (GoodInRoomDest(mantis.room.GetWorldCoordinate(new Vector2((float)tileX * 20f, (float)num * 20f)))) break;
				}
			}

			return new WorldCoordinate(mantis.abstractCreature.pos.room, tileX, num, mantis.abstractCreature.pos.abstractNode);
		}
	}
}