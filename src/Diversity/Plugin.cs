using BepInEx;
using BepInEx.Logging;
using DevInterface;
using Fisobs.Core;
using HelpingHand;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using MoreSlugcats;
using RWCustom;
using SlugBase.Features;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Watcher;
using Color = UnityEngine.Color;
using FieldInfo = System.Reflection.FieldInfo;
using Random = UnityEngine.Random;

namespace Diversity
{
	[BepInPlugin(MOD_ID, MOD_NAME, MOD_VERSION)]
	public class Plugin : BaseUnityPlugin
	{
		public const string MOD_ID = "mrlagman.diversity";
		public const string MOD_NAME = "Diversity";
		public const string MOD_VERSION = "4.2.8";
		public static ManualLogSource s_logger;
		Dictionary<Player, int> hoverHoldTimer = new();
		private static Dictionary<PlacedObject.Type, Action<Room, PlacedObject, bool>> placementHandlers =
			new Dictionary<PlacedObject.Type, Action<Room, PlacedObject, bool>>();
		private static Dictionary<AbstractPhysicalObject.AbstractObjectType, Action<Room, PlacedObject, bool>> objectHandlers =
			new Dictionary<AbstractPhysicalObject.AbstractObjectType, Action<Room, PlacedObject, bool>>();
		public static new ManualLogSource Logger;
		public HashSet<string> installedMods = new HashSet<string>();
		const float BaseGravity = 1f;
		public bool IsInit;

		internal void OnEnable()
		{
			Plugin.Instance = this;
			Plugin.Logger = base.Logger;
			AppDomain.CurrentDomain.UnhandledException += (sender, args) => { Plugin.Logger.LogError($"Unhandled exception: {args.ExceptionObject}"); };
			On.RainWorld.OnModsInit += RainWorld_OnModsInit;
			On.RainWorld.PostModsInit += (orig, self) =>
			{
				orig(self);
				if (CraftingCombos.singleCrafts.Count == 0 && CraftingCombos.craftMap.Count == 0) Plugin.Logger?.LogError($"[Diversity] No crafts found, loaded via PostModsInit!");
				RegisterAllCrafts();
				if (CraftingCombos.singleCrafts.Count == 0 && CraftingCombos.craftMap.Count == 0) Plugin.Logger?.LogError($"[Diversity] Still no crafts found, loaded via PostModsInit!");
			};
			try
			{
				SparklerGraphics.ApplyHooks();
				CleanerGraphics.ApplyHooks();
				OracleSpeech.Init();
				EndingDescendant.Ending.Init();
				DiversityRoomScripts.Init();
				Savedata.ApplyHooks();
				LanternMouseEatFruitPatches.Apply();
				ClassMechanicsCleaner.Init();
				ClassMechanicsDescendant.Init();
				ClassMechanicsSparkler.Init();
				ClassMechanicsTinkerer.Init();
				ClassMechanicsMartyr.Init();
				RegisterObjects();
			}
			catch (Exception ex) { Plugin.Logger.LogError($"Failed to initialize Diversity: {ex}"); }
			On.AbstractPhysicalObject.UsesAPersistantTracker += (orig, abs) =>
			{
				return (abs.type == DiversityEnums.AbstractObjectType.LUTSSwarmer) || orig(abs);
			};
			On.AbstractPhysicalObject.IsObjectImportant += (orig, testObj, world) =>
			{
				return (testObj.type == DiversityEnums.AbstractObjectType.LUTSSwarmer) || orig(testObj, world);
			};
			On.Water.Update += VoidSpace.Sound.SoundMuffler.Water_Update;
			On.Water.ThroughSurfaceSound += VoidSpace.Sound.SoundMuffler.Water_ThroughSurfaceSound;
			On.Water.Destroy += VoidSpace.Sound.SoundMuffler.Water_Destroy;
			On.DrippingSound.Update += VoidSpace.Sound.SoundMuffler.DrippingSound_Update;
			On.Player.Update += (orig, self, eu) =>
			{
				orig(self, eu);

				//if (self.slugcatStats.name == DiversityEnums.SlugcatStatsName.Sparkler)
				//{
				//	var cat = self.GetCat();
				//	if (cat?.tentacleManager != null && cat.tentacleManager.room == null && self.room != null)
				//	{
				//		cat.tentacleManager.room = self.room;
				//		self.room.AddObject(cat.tentacleManager);
				//	}
				//}

				Reserves_DepleteForCraft(self);
				Biting_Reload(self);
				Swallow_Update(self);
				Hypothermia_Protection(self);
			};
			//On.SaveState.RainCycleTick += (orig, self, game, deplete) =>
			//{
			//	orig(self, game, deplete);

			//	foreach (var room in game.world.abstractRooms)
			//	{
			//		if (room?.realizedRoom == null) continue;

			//		foreach (var obj in room.realizedRoom.updateList) if (obj is HookerPlantVine vine) vine.CycleTick();
			//	}
			//};
			On.Room.Loaded += delegate (On.Room.orig_Loaded orig, Room self)
			{
				RainWorldGame game = self.game;
				if (game == null)
				{
					orig.Invoke(self);
					return;
				}
				AbstractRoom abstractRoom = self.abstractRoom;
				if (abstractRoom == null)
				{
					orig.Invoke(self);
					return;
				}
				bool firstTimeRealized = abstractRoom.firstTimeRealized;
				orig.Invoke(self);

				if (self.roomSettings?.placedObjects == null) return;
				if (game != null)
				{
					if (abstractRoom != null)
					{
						if (self.roomSettings?.placedObjects == null) return;
						for (int i = 0; i < self.roomSettings.placedObjects.Count; i++)
						{
							if (self.roomSettings.placedObjects[i]?.type == null) continue;
							PlacedObject placedObject = self.roomSettings.placedObjects[i];
							if (placedObject.type == DiversityEnums.PlacedObjectType.HookerPlantVine)
							{
								ClimbableHookerVineRenderer climbableVineRenderer = null;
								foreach (var obj in self.updateList)
								{
									if (obj is ClimbableHookerVineRenderer)
									{
										climbableVineRenderer = obj as ClimbableHookerVineRenderer;
										break;
									}
								}
								if (climbableVineRenderer == null)
								{
									climbableVineRenderer = new ClimbableHookerVineRenderer(self);
									self.AddObject(climbableVineRenderer);
								}

								Vector2 pos = placedObject.pos;
								float length = Custom.Dist(pos, pos + (placedObject.data as PlacedObject.ResizableObjectData).handlePos) / 3f;
								var vine = new HookerPlantVine(self, length, pos, pos + (placedObject.data as PlacedObject.ResizableObjectData).handlePos, false, false);

								self.AddObject(vine);
								self.waitToEnterAfterFullyLoaded = Math.Max(self.waitToEnterAfterFullyLoaded, 80);
							}
							if (placedObject.type == DiversityEnums.PlacedObjectType.Spinip)
							{
								SpinipData data = placedObject.data as SpinipData;
								var abstractPlant = new AbstractPhysicalObject(self.world, DiversityEnums.AbstractObjectType.Spinip, null,
									self.GetWorldCoordinate(placedObject.pos), game.GetNewID());
								abstractRoom.AddEntity(abstractPlant);
							}
							//if (self.world.name.ToLowerInvariant() == "cc")
							//{
							//	self.AddObject(new DiversityEnums.RotWormSceneWormOnly(self));
							//}
							if (placedObject.active && firstTimeRealized)
							{
								if (game.session is not StoryGameSession storyGameSession || !storyGameSession.saveState.ItemConsumed(self.world, false, abstractRoom.index, i))
								{
									if (placedObject.type == DiversityEnums.PlacedObjectType.LUTSSwarmer)
									{
										abstractRoom.AddEntity(new AbstractConsumable(self.world, DiversityEnums.AbstractObjectType.LUTSSwarmer, null,
												self.GetWorldCoordinate(placedObject.pos), game.GetNewID(), abstractRoom.index, i, placedObject.data as PlacedObject.ConsumableObjectData)
										{
											isConsumed = false
										});
									}
									if (placedObject.type == DiversityEnums.PlacedObjectType.FireLantern)
									{
										abstractRoom.AddEntity(new AbstractConsumable(self.world, DiversityEnums.AbstractObjectType.FireLantern, null,
												self.GetWorldCoordinate(placedObject.pos), game.GetNewID(), abstractRoom.index, i, placedObject.data as PlacedObject.ConsumableObjectData)
										{
											isConsumed = false
										});
									}
									if (placedObject.type == DiversityEnums.PlacedObjectType.GlowLantern)
									{
										abstractRoom.AddEntity(new AbstractConsumable(self.world, DiversityEnums.AbstractObjectType.GlowLantern, null,
												self.GetWorldCoordinate(placedObject.pos), game.GetNewID(), abstractRoom.index, i, placedObject.data as PlacedObject.ConsumableObjectData)
										{
											isConsumed = false
										});
									}
									if (placedObject.type == DiversityEnums.PlacedObjectType.BlowLantern)
									{
										abstractRoom.AddEntity(new AbstractConsumable(self.world, DiversityEnums.AbstractObjectType.BlowLantern, null,
												self.GetWorldCoordinate(placedObject.pos), game.GetNewID(), abstractRoom.index, i, placedObject.data as PlacedObject.ConsumableObjectData)
										{
											isConsumed = false
										});
									}
									if (placedObject.type == DiversityEnums.PlacedObjectType.SlimeLantern)
									{
										abstractRoom.AddEntity(new AbstractConsumable(self.world, DiversityEnums.AbstractObjectType.SlimeLantern, null,
												self.GetWorldCoordinate(placedObject.pos), game.GetNewID(), abstractRoom.index, i, placedObject.data as PlacedObject.ConsumableObjectData)
										{
											isConsumed = false
										});
									}
									if (placedObject.type == DiversityEnums.PlacedObjectType.NeuronLantern)
									{
										abstractRoom.AddEntity(new AbstractConsumable(self.world, DiversityEnums.AbstractObjectType.NeuronLantern, null,
												self.GetWorldCoordinate(placedObject.pos), game.GetNewID(), abstractRoom.index, i, placedObject.data as PlacedObject.ConsumableObjectData)
										{
											isConsumed = false
										});
									}
									if (placedObject.type == DiversityEnums.PlacedObjectType.HunterLantern)
									{
										abstractRoom.AddEntity(new AbstractConsumable(self.world, DiversityEnums.AbstractObjectType.HunterLantern, null,
												self.GetWorldCoordinate(placedObject.pos), game.GetNewID(), abstractRoom.index, i, placedObject.data as PlacedObject.ConsumableObjectData)
										{
											isConsumed = false
										});
									}
									if (placedObject.type == DiversityEnums.PlacedObjectType.GooiePuff)
									{
										abstractRoom.AddEntity(new AbstractConsumable(self.world, DiversityEnums.AbstractObjectType.GooiePuff, null,
												self.GetWorldCoordinate(placedObject.pos), game.GetNewID(), abstractRoom.index, i, placedObject.data as PlacedObject.ConsumableObjectData)
										{
											isConsumed = false
										});
									}
									if (placedObject.type == DiversityEnums.PlacedObjectType.SparkBomb)
									{
										abstractRoom.AddEntity(new AbstractConsumable(self.world, DiversityEnums.AbstractObjectType.SparkBomb, null,
												self.GetWorldCoordinate(placedObject.pos), game.GetNewID(), abstractRoom.index, i, placedObject.data as PlacedObject.ConsumableObjectData)
										{
											isConsumed = false
										});
									}
									if (placedObject.type == DiversityEnums.PlacedObjectType.SporeToken)
									{
										abstractRoom.AddEntity(new AbstractPhysicalObject(self.world, DiversityEnums.AbstractObjectType.SporeToken, null,
											self.GetWorldCoordinate(placedObject.pos), game.GetNewID()));
									}
								}
							}
						}
					}
					return;
				}
				orig.Invoke(self);
			};
			On.Room.ReadyForAI += (orig, self) =>
			{
				orig?.Invoke(self);
				if (self?.game == null || !self.game.IsStorySession) return;

				if (self.abstractRoom.name == "SW_AI")
				{
					self.oracleWantToSpawn = DiversityEnums.OracleOracleID.SW;
					Oracle oracle = new Oracle(new AbstractPhysicalObject(self.world, AbstractPhysicalObject.AbstractObjectType.Oracle, null,
						new WorldCoordinate(self.abstractRoom.index, 30, 3, -1), self.game.GetNewID()), self);
					self.AddObject(oracle);
				}
			};
			On.AbstractPhysicalObject.Realize += delegate (On.AbstractPhysicalObject.orig_Realize orig, AbstractPhysicalObject self)
			{
				orig.Invoke(self);
				if (self.realizedObject == null && self.type == DiversityEnums.AbstractObjectType.LUTSSwarmer) self.realizedObject = new LUTSSwarmer(self, self.world);
				if (self.realizedObject == null && self.type == DiversityEnums.AbstractObjectType.FireLantern) self.realizedObject = new FireLantern(self);
				if (self.realizedObject == null && self.type == DiversityEnums.AbstractObjectType.GlowLantern) self.realizedObject = new GlowLantern(self);
				if (self.realizedObject == null && self.type == DiversityEnums.AbstractObjectType.BlowLantern) self.realizedObject = new BlowLantern(self);
				if (self.realizedObject == null && self.type == DiversityEnums.AbstractObjectType.SlimeLantern) self.realizedObject = new SlimeLantern(self);
				if (self.realizedObject == null && self.type == DiversityEnums.AbstractObjectType.NeuronLantern) self.realizedObject = new NeuronLantern(self);
				if (self.realizedObject == null && self.type == DiversityEnums.AbstractObjectType.HunterLantern) self.realizedObject = new HunterLantern(self);
				if (self.realizedObject == null && self.type == DiversityEnums.AbstractObjectType.GooiePuff) self.realizedObject = new GooiePuff(self, self.world);
				if (self.realizedObject == null && self.type == DiversityEnums.AbstractObjectType.SparkBomb) self.realizedObject = new SparkBomb(self, self.world);
				if (self.realizedObject == null && self.type == DiversityEnums.AbstractObjectType.Spinip) self.realizedObject = new Spinip(self);
				//if (self.realizedObject == null && self.type == DiversityEnums.AbstractObjectType.SporeToken) self.realizedObject = new SporeToken(self);
				if (self.realizedObject == null && self.type == DiversityEnums.AbstractObjectType.SilkNeedle) self.realizedObject = new SilkNeedle(self, self.world);
			};
			On.PlacedObject.GenerateEmptyData += delegate (On.PlacedObject.orig_GenerateEmptyData orig, PlacedObject self)
			{
				orig.Invoke(self);
				if (self.type == DiversityEnums.PlacedObjectType.HookerPlantVine
				|| self.type == DiversityEnums.PlacedObjectType.SporeToken)
				{
					self.data = new PlacedObject.ResizableObjectData(self);
				}
				if (self.type == DiversityEnums.PlacedObjectType.HookerPlantFruit
				|| self.type == DiversityEnums.PlacedObjectType.LUTSSwarmer
				|| self.type == DiversityEnums.PlacedObjectType.FireLantern
				|| self.type == DiversityEnums.PlacedObjectType.GlowLantern
				|| self.type == DiversityEnums.PlacedObjectType.BlowLantern
				|| self.type == DiversityEnums.PlacedObjectType.SlimeLantern
				|| self.type == DiversityEnums.PlacedObjectType.NeuronLantern
				|| self.type == DiversityEnums.PlacedObjectType.HunterLantern
				|| self.type == DiversityEnums.PlacedObjectType.GooiePuff
				|| self.type == DiversityEnums.PlacedObjectType.SparkBomb)
				{
					self.data = new PlacedObject.ConsumableObjectData(self);
				}
				if (self.type == DiversityEnums.PlacedObjectType.Spinip)
				{
					if (self.data == null) self.data = new SpinipData(self);
				}
			};
			On.AbstractConsumable.IsTypeConsumable += (orig, type) =>
			{
				if (type == DiversityEnums.AbstractObjectType.HookerPlantFruit
				|| type == DiversityEnums.AbstractObjectType.LUTSSwarmer
				|| type == DiversityEnums.AbstractObjectType.FireLantern
				|| type == DiversityEnums.AbstractObjectType.GlowLantern
				|| type == DiversityEnums.AbstractObjectType.BlowLantern
				|| type == DiversityEnums.AbstractObjectType.SlimeLantern
				|| type == DiversityEnums.AbstractObjectType.NeuronLantern
				|| type == DiversityEnums.AbstractObjectType.HunterLantern
				|| type == DiversityEnums.AbstractObjectType.GooiePuff
				|| type == DiversityEnums.AbstractObjectType.SparkBomb) return true;
				else return orig.Invoke(type);
			};
			On.DevInterface.ObjectsPage.DevObjectGetCategoryFromPlacedType += delegate (On.DevInterface.ObjectsPage.orig_DevObjectGetCategoryFromPlacedType orig, ObjectsPage self, PlacedObject.Type type)
			{
				ObjectsPage.DevObjectCategories result = orig.Invoke(self, type);
				if (type == DiversityEnums.PlacedObjectType.HookerPlantVine
				|| type == DiversityEnums.PlacedObjectType.Spinip
				|| type == DiversityEnums.PlacedObjectType.SporeToken)
				{
					result = ObjectsPage.DevObjectCategories.Gameplay;
				}
				if (type == DiversityEnums.PlacedObjectType.LUTSSwarmer
				|| type == DiversityEnums.PlacedObjectType.FireLantern
				|| type == DiversityEnums.PlacedObjectType.GlowLantern
				|| type == DiversityEnums.PlacedObjectType.BlowLantern
				|| type == DiversityEnums.PlacedObjectType.SlimeLantern
				|| type == DiversityEnums.PlacedObjectType.NeuronLantern
				|| type == DiversityEnums.PlacedObjectType.HunterLantern
				|| type == DiversityEnums.PlacedObjectType.GooiePuff
				|| type == DiversityEnums.PlacedObjectType.SparkBomb)
				{
					result = ObjectsPage.DevObjectCategories.Consumable;
				}
				return result;
			};
			On.DevInterface.ObjectsPage.CreateObjRep += delegate (On.DevInterface.ObjectsPage.orig_CreateObjRep orig, DevInterface.ObjectsPage self, PlacedObject.Type tp, PlacedObject pObj)
			{
				var yourTypes = new HashSet<PlacedObject.Type>
				{
					DiversityEnums.PlacedObjectType.HookerPlantVine,
					DiversityEnums.PlacedObjectType.LUTSSwarmer,
					DiversityEnums.PlacedObjectType.FireLantern,
					DiversityEnums.PlacedObjectType.GlowLantern,
					DiversityEnums.PlacedObjectType.BlowLantern,
					DiversityEnums.PlacedObjectType.SlimeLantern,
					DiversityEnums.PlacedObjectType.NeuronLantern,
					DiversityEnums.PlacedObjectType.HunterLantern,
					DiversityEnums.PlacedObjectType.GooiePuff,
					DiversityEnums.PlacedObjectType.SparkBomb,
					DiversityEnums.PlacedObjectType.Spinip,
					DiversityEnums.PlacedObjectType.SporeToken
				};

				if (yourTypes.Contains(tp))
				{
					try
					{
						if (pObj == null)
						{
							if (self.RoomSettings?.placedObjects == null)
							{
								Logger.LogError("Cannot create object: placedObjects is null");
								return;
							}
							pObj = new PlacedObject(tp, null);
							pObj.pos = (self.owner?.game?.cameras != null && self.owner.game.cameras.Length > 0)
								? self.owner.game.cameras[0].pos + self.owner.mousePos + Custom.DegToVec(Random.value * 360f) * 0.5f
								: self.owner.mousePos + Custom.DegToVec(Random.value * 360f) * 0.2f;

							if (tp == DiversityEnums.PlacedObjectType.HookerPlantVine || tp == DiversityEnums.PlacedObjectType.SporeToken)
							{
								pObj.data = new PlacedObject.ResizableObjectData(pObj);
							}
							else if (tp == DiversityEnums.PlacedObjectType.Spinip)
							{
								pObj.data = new SpinipData(pObj);
							}
							else
							{
								pObj.data = new PlacedObject.ConsumableObjectData(pObj);
							}

							self.RoomSettings.placedObjects.Add(pObj);
						}
						else if (pObj.data == null)
						{
							if (tp == DiversityEnums.PlacedObjectType.HookerPlantVine || tp == DiversityEnums.PlacedObjectType.SporeToken)
							{
								pObj.data = new PlacedObject.ResizableObjectData(pObj);
							}
							else if (tp == DiversityEnums.PlacedObjectType.Spinip) pObj.data = new SpinipData(pObj);
							else pObj.data = new PlacedObject.ConsumableObjectData(pObj);
						}

						PositionedDevUINode node = null;
						if (tp == DiversityEnums.PlacedObjectType.HookerPlantVine || tp == DiversityEnums.PlacedObjectType.SporeToken)
						{
							node = new ResizeableObjectRepresentation(self.owner, tp.ToString() + "_Rep", self, pObj, tp.ToString(), false);
						}
						else if (tp == DiversityEnums.PlacedObjectType.Spinip) node = new SpinipRepresentation(self.owner, tp.ToString() + "_Rep", self, pObj, tp.ToString());
						else node = new ConsumableRepresentation(self.owner, tp.ToString() + "_Rep", self, pObj, tp.ToString());

						if (node != null)
						{
							self.tempNodes?.Add(node);
							self.subNodes?.Add(node);
						}
						return;
					}
					catch (Exception ex)
					{
						Logger.LogError($"Error creating object representation for type {tp}: {ex}");
					}
				}
				orig(self, tp, pObj);
			};
			On.World.ctor += (orig, self, game, region, name, singleRoomWorld) =>
			{
				orig(self, game, region, name, singleRoomWorld);

				if (self.region != null && self.region.name == "OL") self.region.regionParams.hideTimer = true;
			};
			On.Player.ctor += (orig, self, abstractCreature, world) =>
			{
				orig(self, abstractCreature, world);

				var cat = self.GetCat();
				if (cat == null) return;

				if (self.slugcatStats.name == DiversityEnums.SlugcatStatsName.Cleaner)
				{
					if (self.room.game.rainWorld.progression.currentSaveState.cycleNumber == 0) self.AddFood(4);
					self.abstractCreature.creatureTemplate.damageRestistances[(int)Creature.DamageType.Electric, 0] = 250f;
				}
				if (self.slugcatStats.name == DiversityEnums.SlugcatStatsName.Descendant)
				{
					if (self.room?.game?.session is StoryGameSession storySession) storySession.saveState.hasRobo = true;
					if (self.myRobot == null)
					{
						if (self.room.game.rainWorld.progression.currentSaveState.cycleNumber == 0) self.AddFood(3);
						self.myRobot = new AncientBot(self.mainBodyChunk.pos, new Color(0.945f, 0.3765f, 0f), self, true);
						self.room?.AddObject(self.myRobot);
					}
				}
				if (self.slugcatStats.name == DiversityEnums.SlugcatStatsName.Sparkler)
				{
					if (self.room.game.rainWorld.progression.currentSaveState.cycleNumber == 0) self.AddFood(2);
					//if (self.room != null && cat.tentacles == null && !DiversityOptions.Show_Sparkler_quills.Value)
					//{
					//	cat.tentacleManager = new SparklerTentaclesManager(self.graphicsModule as PlayerGraphics, self.bodyChunks[1], 6);
					//	cat.tentacleManager.room = self.room;
					//}
					self.abstractCreature.creatureTemplate.damageRestistances[(int)Creature.DamageType.Electric, 0] = 100f;
				}
			};
			On.Player.StomachGlowLightColor += StomachGlow_Color;
			On.PuffBall.DrawSprites += GooiePuffAbstract.RecolorPuffToCyan;
			On.Lantern.DrawSprites += Lantern_ApplyPalette;
			On.Lantern.Update += Lantern_Update;
			On.MoreSlugcats.SlugNPCAI.AteFood += (orig, self, food) =>
			{
				if (food is HookerPlantFruit fruit)
				{
					fruit.Destroy();
					return;
				}
				orig(self, food);
			};
			On.MoreSlugcats.SlugNPCAI.LethalWeaponScore += DoIWantToUseAsWeapon;
			On.MoreSlugcats.SlugNPCAI.GetFoodType += GetFoodType;
			On.MoreSlugcats.SlugNPCAI.AteFood += Food_Reaction;
			On.PlayerSessionRecord.AddEat += Whatfood_isHooker;
			On.Player.CanBeSwallowed += Swallow_NewItems;
			On.Player.Collide += Biting;
			On.Player.MovementUpdate += (orig, self, eu) =>
			{
				orig(self, eu);

				bool eligible = (self.slugcatStats.name == DiversityEnums.SlugcatStatsName.Martyr && self.Karma == 9)
								|| (DiversityOptions.Lightweight_bonus.Value && self.slugcatStats.bodyWeightFac < 1f
								&& self.Template.type != MoreSlugcatsEnums.CreatureTemplateType.SlugNPC);

				if (!hoverHoldTimer.ContainsKey(self)) hoverHoldTimer[self] = 0;
				if (eligible && self.input[0].jmp && !(self.input[0].y < 0 && self.input[0].jmp) && !self.standing && !self.Stunned && self.bodyChunks[0].vel.y <= 0f)
				{
					hoverHoldTimer[self]++;
				}
				else hoverHoldTimer[self] = 0;

				int threshold = DiversityOptions.Lightweight_number.Value;
				float t = Mathf.Clamp01((float)hoverHoldTimer[self] / threshold);
				float weightFactor = Mathf.Clamp01(2f - self.slugcatStats.bodyWeightFac);
				self.customPlayerGravity = Mathf.Lerp(BaseGravity, 0f + (1f - weightFactor) * 0.6f, t);

				if (t >= 1f)
				{
					float maxFall0 = 3.5f + 1.5f * (1f - weightFactor);
					float maxFall1 = 3f + 1f * (1f - weightFactor);

					if (self.bodyChunks[0].vel.y < -maxFall0) self.bodyChunks[0].vel.y = -maxFall0;
					if (self.bodyChunks[1].vel.y < -maxFall1) self.bodyChunks[1].vel.y = -maxFall1;
				}
				else self.customPlayerGravity = BaseGravity;
			};
			On.Player.Jump += (orig, self) =>
			{
				orig(self);

				bool eligible = (self.slugcatStats.name == DiversityEnums.SlugcatStatsName.Martyr && self.Karma == 9)
								|| (DiversityOptions.Lightweight_bonus.Value && self.slugcatStats.bodyWeightFac < 1f
								&& self.Template.type != MoreSlugcatsEnums.CreatureTemplateType.SlugNPC);

				if (eligible && !(self.input[0].y < 0 && self.input[0].jmp))
				{
					float weightFactor = Mathf.Clamp01(1f - self.slugcatStats.bodyWeightFac);
					self.bodyChunks[0].vel.y += 1.5f + 1.0f * weightFactor;
					self.bodyChunks[1].vel.y += 1.3f + 0.8f * weightFactor;
				}
			};
			IL.Player.GrabUpdate += Player_GrabUpdate_EdibleIL;
			On.HUD.HUD.InitMultiplayerHud += ElectroHUD_Multiplayer;
			On.HUD.HUD.InitSinglePlayerHud += ElectroHUD_Singleplayer;
			On.Player.ClassMechanicsArtificer += new On.Player.hook_ClassMechanicsArtificer(this.PyroJump_Chaining);
			On.Player.NewRoom += RoomChanges;
			On.Player.UpdateAnimation += Swarmer_Assist;
			On.Player.SpitOutOfShortCut += Messages;
			On.SLOracleBehaviorHasMark.MoonConversation.AddEvents += MiscItems_Conversation;
			On.SLOracleBehaviorHasMark.TypeOfMiscItem += MiscItems_ToConvo;
			On.MoreSlugcats.SlugNPCAI.IUseARelationshipTracker_UpdateDynamicRelationship += SlugNPC_Relationships;
			On.BigSpiderAI.IUseARelationshipTracker_UpdateDynamicRelationship += BigSpider_Relationships;
			On.LizardAI.IUseARelationshipTracker_UpdateDynamicRelationship += Lizard_Relationships;
			On.LizardGraphics.ctor += Add_LizardSpikes;
			On.ScavengerAbstractAI.TradeItem += Accurate_Trader;
			On.ScavengerAI.CollectScore_PhysicalObject_bool += Logical_Trading;
			On.ScavengerAI.WeaponScore += Logical_WeaponPick;
			On.RainWorldGame.IsMoonHeartActive += Moon_HeartAlive;
			On.SLOrcacleState.ForceResetState += Moon_NeuronCount;
			On.RainWorldGame.MoonHasRobe += RainWorldGame_MoonHasRobe;
			if (ModManager.Watcher)
			{
				On.Player.IsCreatureLegalToHoldWithoutStun += (orig, self, grabCheck) =>
				{
					return grabCheck is BigMoth { Small: not false } || orig(self, grabCheck);
				};
				On.CreatureTemplate.ctor_CreatureTemplate += (orig, self, copy) =>
				{
					if (self.type == WatcherEnums.CreatureTemplateType.SmallMoth) self.meatPoints = 4;
					if (self.type == WatcherEnums.CreatureTemplateType.BigMoth) self.meatPoints = 8;
					orig(self, copy);
				};
				On.Watcher.BigMothAI.IUseARelationshipTracker_UpdateDynamicRelationship += Moths_Relationships;
			}

			Plugin.Logger.LogDebug("MenuManager.LoadSprites called");
			try { Futile.atlasManager.LoadAtlas("sprites" + Path.DirectorySeparatorChar + "diversity"); }
			catch (Exception ex) { Plugin.Logger.LogError("MenuManager.LoadSprites exception: " + ex?.ToString()); }
		}

		public void RainWorld_OnModsInit(On.RainWorld.orig_OnModsInit orig, RainWorld self)
		{
			orig.Invoke(self);
			if (!this.OIRegistered)
			{
				if (self.processManager == null || self.processManager.menuSetup == null)
				{
					Plugin.Logger?.LogWarning("RainWorld not fully initialized yet");
					return;
				}
				MachineConnector.SetRegisteredOI(MOD_ID, DiversityOptions.Instance);
				for (int i = 0; i < ModManager.ActiveMods.Count; i++)
				{
					if (ModManager.ActiveMods[i].id == "Quaeledy.outsider") Plugin.Logger?.Log(LogLevel.Debug, "Diversity found outsider");
					if (ModManager.ActiveMods[i].id == "mrlagman.helpinghand") Plugin.Logger?.Log(LogLevel.Debug, "Diversity found helpinghand, connecting...");
				}
				this.OIRegistered = true;

				try { Futile.atlasManager.LoadAtlas("sprites" + Path.DirectorySeparatorChar + "diversity"); }
				catch (Exception ex) { Plugin.Logger.LogError("MenuManager.LoadSprites exception: " + ex?.ToString()); }
				Plugin.Logger.LogDebug("MenuManager.LoadSprites called");
			}
		}
		private void RegisterAllCrafts()
		{
			if (CraftingCombos.singleCrafts.Count == 0 && CraftingCombos.craftMap.Count == 0) Plugin.Logger?.LogError($"[Diversity] No crafts found!");
			Plugin.Logger?.LogInfo($"[Diversity] Registering all crafts");
			RegisterCraftsForCharacter(DiversityEnums.SlugcatStatsName.Descendant);
			RegisterCraftsForCharacter(DiversityEnums.SlugcatStatsName.Sparkler);
			RegisterCraftsForCharacter(DiversityEnums.SlugcatStatsName.Tinkerer);
			if (CraftingCombos.singleCrafts.Count == 0 && CraftingCombos.craftMap.Count == 0) Plugin.Logger?.LogError($"[Diversity] Still no crafts found, loaded via RegisterAllCrafts!");
		}
		public void RegisterCraftsForCharacter(SlugcatStats.Name name)
		{
			if (name == null)
			{
				Plugin.Logger?.LogWarning($"[Diversity] Cannot register crafts: name is null");
				return;
			}
			Plugin.Logger?.LogInfo($"[Diversity] Registering crafts for: {name}");
			if (name == DiversityEnums.SlugcatStatsName.Descendant)
			{
				Plugin.Logger?.LogInfo($"[Diversity] Registering Descendant crafts");
				HelpingHand.CraftingCombos.AddSimpleSingleCraftRecipe(name, typeof(Rock), p => new CraftingCombos.CraftCost { Food = 0 }, AbstractPhysicalObject.AbstractObjectType.ScavengerBomb);
				HelpingHand.CraftingCombos.AddSimpleSingleCraftRecipe(name, typeof(DangleFruit), p => new CraftingCombos.CraftCost { Food = 0 }, DiversityEnums.AbstractObjectType.BlowLantern);
				HelpingHand.CraftingCombos.AddSimpleSingleCraftRecipe(name, typeof(FirecrackerPlant), p => new CraftingCombos.CraftCost { Food = 0 }, AbstractPhysicalObject.AbstractObjectType.ScavengerBomb);
				HelpingHand.CraftingCombos.AddSimpleSingleCraftRecipe(name, typeof(FlyLure), p => new CraftingCombos.CraftCost { Food = 0 }, AbstractPhysicalObject.AbstractObjectType.FirecrackerPlant);
				HelpingHand.CraftingCombos.AddSimpleSingleCraftRecipe(name, typeof(BubbleGrass), p => new CraftingCombos.CraftCost { Food = 0 }, AbstractPhysicalObject.AbstractObjectType.FirecrackerPlant);
				Plugin.Logger?.LogInfo($"[Diversity] Registered {HelpingHand.CraftingCombos.singleCrafts.Count} single crafts for Descendant");
			}
			if (name == DiversityEnums.SlugcatStatsName.Sparkler)
			{
				Plugin.Logger?.LogInfo($"[Diversity] Registering Sparkler crafts");
				HelpingHand.CraftingCombos.AddSimpleSingleCraftRecipe(name, typeof(Rock), p => new HelpingHand.CraftingCombos.CraftCost { Food = 4 }, DiversityEnums.AbstractObjectType.SparkBomb);
				HelpingHand.CraftingCombos.AddSimpleSingleCraftRecipe(name, typeof(DangleFruit), p => new HelpingHand.CraftingCombos.CraftCost { Food = 4 }, DiversityEnums.AbstractObjectType.GlowLantern);
				Plugin.Logger?.LogInfo($"[Diversity] Registered {HelpingHand.CraftingCombos.singleCrafts.Count} single crafts for Sparkler");
			}
			if (name == DiversityEnums.SlugcatStatsName.Tinkerer)
			{
				Plugin.Logger?.LogInfo($"[Diversity] Registering Tinkerer crafts");
				HelpingHand.CraftingCombos.AddCraftRecipe(AbstractPhysicalObject.AbstractObjectType.BubbleGrass, DLCSharedEnums.AbstractObjectType.GlowWeed,
				p =>
				{
					if (p?.grasps == null) return null;
					if (p.grasps.Any(g => g?.grabbed is BubbleGrass b && b.oxygen < 1f))
						return HelpingHand.CraftingCombos.BasicAbstractObject(p, AbstractPhysicalObject.AbstractObjectType.BubbleGrass); return null;
				});
				HelpingHand.CraftingCombos.AddCraftRecipe(AbstractPhysicalObject.AbstractObjectType.Rock, AbstractPhysicalObject.AbstractObjectType.NeedleEgg,
					 p => { HelpingHand.CraftingCombos.SpawnCreatures(p, CreatureTemplate.Type.SmallNeedleWorm, 2); return null; });
				HelpingHand.CraftingCombos.AddSimpleCraftRecipe(AbstractPhysicalObject.AbstractObjectType.ScavengerBomb, DLCSharedEnums.AbstractObjectType.GooieDuck,
																DiversityEnums.AbstractObjectType.GooiePuff);
				HelpingHand.CraftingCombos.AddCraftRecipe(AbstractPhysicalObject.AbstractObjectType.Spear, AbstractPhysicalObject.AbstractObjectType.FlareBomb,
					 p =>
					 {
						 if (p?.grasps == null) return null;
						 if (p.grasps.Any(g => g?.grabbed is Spear s && HelpingHand.CraftingCombos.SpearType.IsElectric(s.abstractSpear)))
							 return HelpingHand.CraftingCombos.ChargeOrExplodeSpear(p);
						 return null;
					 });
				HelpingHand.CraftingCombos.AddCraftRecipe(AbstractPhysicalObject.AbstractObjectType.Spear, DiversityEnums.AbstractObjectType.SparkBomb,
					 p =>
					 {
						 if (p?.grasps == null) return null;
						 if (p.grasps.Any(g => g?.grabbed is Spear s && HelpingHand.CraftingCombos.SpearType.IsElectric(s.abstractSpear)))
							 return HelpingHand.CraftingCombos.ChargeOrExplodeSpear(p);
						 return null;
					 });
			}
		}
		public void RegisterObjects()
		{
			Content.Register(new HookerPlantFruitFisob());
			Content.Register(new LUTSSwarmerFisob());
			Content.Register(new FireLanternFisob());
			Content.Register(new GlowLanternFisob());
			Content.Register(new BlowLanternFisob());
			Content.Register(new SlimeLanternFisob());
			Content.Register(new NeuronLanternFisob());
			Content.Register(new HunterLanternFisob());
			Content.Register(new GooiePuffFisob());
			Content.Register(new SparkBombFisob());
			Content.Register(new SpinipFisob());
			Content.Register(new SporeTokenFisob());
			Content.Register(new ForestLizardCritob());
			Content.Register(new MonsterMantisCritob());
			ForestLizardHooks.Apply();
		}
		public static bool ShowElectricity(Player player) =>
			DiversityOptions.Electro_HUD.Value && player != null && player.SlugCatClass == DiversityEnums.SlugcatStatsName.Cleaner
			&& player.GetCat().blowCharges >= DiversityOptions.Electro_HUD_Threshold.Value;

		public static void Reserves_DepleteForCraft(Player self)
		{
			if (self == null || self.room == null) return;
			if (self.graphicsModule is not PlayerGraphics pg || pg == null) return;

			var cat = self.GetCat();
			if (!DiversityOptions.OP_crafting.Value)
			{
				if (self.swallowAndRegurgitateCounter >= 105)
				{
					if (self.grasps[0] != null || self.grasps[1] != null)
					{
						if (self.SlugCatClass == DiversityEnums.SlugcatStatsName.Descendant)
						{
							if (cat.pyroCharges >= 1f)
							{
								cat.pyroCharges -= Mathf.Min(1f, cat.pyroCharges);
								cat.pyroCharges = Mathf.Max(0f, cat.pyroCharges);
							}
							else self.SubtractFood(2);
						}
						if (self.SlugCatClass == DiversityEnums.SlugcatStatsName.Sparkler) self.SubtractFood(4);
					}
					else if (self.grasps[0] != null && self.grasps[1] != null)
					{
						if (self.SlugCatClass == DiversityEnums.SlugcatStatsName.Descendant)
						{
							if (cat.pyroCharges >= 2f)
							{
								cat.pyroCharges -= Mathf.Min(2f, cat.pyroCharges);
								cat.pyroCharges = Mathf.Max(0f, cat.pyroCharges);
							}
							else self.SubtractFood(4);
						}
						if (self.SlugCatClass == DiversityEnums.SlugcatStatsName.Sparkler) self.SubtractFood(8);
					}
				}
			}

			if (self.swallowAndRegurgitateCounter >= 105)
			{
				if (self.grasps[0] != null || self.grasps[1] != null)
				{
					if (self.SlugCatClass == DiversityEnums.SlugcatStatsName.Martyr)
					{
						if (self.grasps[0]?.grabbed is Spear spear0 && HelpingHand.CraftingCombos.SpearType.IsPoison(spear0.abstractSpear)) AbsorbPoisonFromSpear(self, spear0);
						if (self.grasps[1]?.grabbed is Spear spear1 && HelpingHand.CraftingCombos.SpearType.IsPoison(spear1.abstractSpear)) AbsorbPoisonFromSpear(self, spear1);
					}
				}
				else if (self.grasps[0] != null && self.grasps[1] != null)
				{
					if (self.SlugCatClass == DiversityEnums.SlugcatStatsName.Martyr)
					{
						if (self.grasps[0]?.grabbed is Spear spear0 && HelpingHand.CraftingCombos.SpearType.IsPoison(spear0.abstractSpear)) AbsorbPoisonFromSpear(self, spear0);
						if (self.grasps[1]?.grabbed is Spear spear1 && HelpingHand.CraftingCombos.SpearType.IsPoison(spear1.abstractSpear)) AbsorbPoisonFromSpear(self, spear1);
					}
				}
			}
			if (self.swallowAndRegurgitateCounter > 0)
			{
				if (self.SlugCatClass == DiversityEnums.SlugcatStatsName.Descendant)
				{
					Vector2 look = pg.lookDirection * 8f;
					Vector2 direction = new(0f, 5f);
					if (self.bodyMode == Player.BodyModeIndex.Crawl)
					{
						look = pg.lookDirection * 16f;
						direction.x = self.flipDirection * 20f;
					}
					self.room.AddObject(new SmokeSystems.SmokeBreath(self.firstChunk.pos + direction + look,
						Custom.RNV() * 0.2f + look * 0.3f + self.firstChunk.vel * 0.25f, Random.value * 20f + 5f, new Color(0.3f, 0.3f, 0.3f)));
				}
			}
		}

		private static void AbsorbPoisonFromSpear(Player p, Spear s)
		{
			if (s == null || s.abstractSpear == null) return;
			var cat = p.GetCat();
			float sPoison = s.abstractSpear.poison;
			if (sPoison <= 0f) return;

			float space = Mathf.Max(0f, cat.MaxPoisonCharges - cat.poisonCharges);
			if (space <= 0f)
			{
				p.room.PlaySound(SoundID.King_Vulture_Tusk_Cancel_Shot, p.firstChunk);
				return;
			}

			float transfer = Mathf.Min(sPoison, space);

			cat.poisonCharges += transfer;
			s.abstractSpear.poison = Mathf.Max(0f, s.abstractSpear.poison - transfer);
			p.room.PlaySound(SoundID.Tube_Worm_Tongue_Hit_Creature, p.firstChunk, false, 1f, 1f + UnityEngine.Random.value * 0.5f);

			Plugin.Logger?.Log(LogLevel.Debug, $"[Martyr] Absorbed {transfer:F2} poison from spear. Now {cat.poisonCharges:F2}/{cat.MaxPoisonCharges}");
		}

		private static void Player_GrabUpdate_EdibleIL(ILContext il)
		{
			try
			{
				ILCursor c = new ILCursor(il);
				ILLabel skipEdibleCheck = c.DefineLabel();
				ILLabel continueNormal = c.DefineLabel();
				ILLabel bigMothCheck = c.DefineLabel();

				c.GotoNext(MoveType.After,
					x => x.MatchLdarg(0),
					x => x.MatchCallvirt<Creature>("get_grasps"),
					x => x.MatchLdloc(13),
					x => x.MatchLdelemRef(),
					x => x.MatchLdfld<Creature.Grasp>("grabbed"),
					x => x.MatchIsinst<IPlayerEdible>());

				int checkPosition = c.Index;
				c.Emit(OpCodes.Ldarg_0);
				c.Emit(OpCodes.Ldloc_S, (byte)13);
				c.EmitDelegate<Func<Player, int, bool>>((Player self, int index) =>
				{
					if (self.grasps[index]?.grabbed is BigMoth moth)
					{
						if (moth.Small) return true;
						return moth.TotalMass < 0.5f;
					}
					return false;
				});
				c.Emit(OpCodes.Brtrue, skipEdibleCheck);
				//c.Emit(OpCodes.Ldarg_0); // Player
				//c.EmitDelegate<Func<Player, bool>>((Player self) =>
				//{
				//	// Проверяем конкретного персонажа
				//	return self.SlugCatClass == SlugcatStats.Name.Red; // Замените на нужного
				//});
				//c.Emit(OpCodes.Brfalse, continueNormal); // Если не нужный персонаж - продолжаем нормально

				//// 3. Дополнительная проверка для персонажа
				//c.Emit(OpCodes.Ldarg_0);
				//c.Emit(OpCodes.Ldloc_S, (byte)13);
				//c.EmitDelegate<Func<Player, int, bool>>((Player self, int index) =>
				//{
				//	// Дополнительные условия для персонажа
				//	if (self.grasps[index]?.grabbed != null)
				//	{
				//		// Например, проверка на определенный тип предмета
				//		return self.grasps[index].grabbed is DangleFruit;
				//	}
				//	return false;
				//});
				c.Emit(OpCodes.Brtrue, skipEdibleCheck);
				c.MarkLabel(continueNormal);
				c.Index = checkPosition;
				c.GotoNext(MoveType.After, x => x.MatchLdloc(13), x => x.MatchStloc(6), x => x.MatchLdloc(13));
				c.MarkLabel(skipEdibleCheck);
				c.Emit(OpCodes.Ldc_I4_1); // true - съедобный
				c.Emit(OpCodes.Stloc, 6); // Сохраняем результат
				c.Emit(OpCodes.Br, bigMothCheck);
				c.MarkLabel(bigMothCheck);
				c.GotoNext(MoveType.After, x => x.MatchStloc(6)); // Возвращаемся к нормальному выполнению
			}
			catch (Exception e) { Debug.LogException(e); }
		}


		public static readonly Dictionary<Type, Color> LanternColors = new()
		{
			{ typeof(FireLanternAbstract), Custom.hexToColor("D93E23") },
			{ typeof(GlowLanternAbstract), Custom.hexToColor("A7B8EB") },
			{ typeof(BlowLanternAbstract), Custom.hexToColor("D93E23") },
			{ typeof(SlimeLanternAbstract), Custom.hexToColor("6E1E2B") },
			{ typeof(NeuronLanternAbstract), Custom.hexToColor("CCFFFF") },
			{ typeof(HunterLanternAbstract), Custom.hexToColor("99FFAA") }
		};
		public static Color? StomachGlow_Color(On.Player.orig_StomachGlowLightColor orig, Player self)
		{
			var original = orig(self);
			AbstractPhysicalObject stomachObj = (self.AI != null) ? (self.State as PlayerNPCState)?.StomachObject : self.objectInStomach;

			if (stomachObj != null)
			{
				var type = stomachObj.GetType();
				if (LanternColors.TryGetValue(type, out Color c))
				{
					return new Color(c.r, c.g, c.b, self.slugcatStats.name == DiversityEnums.SlugcatStatsName.Tinkerer ? 1f : 0.85f);
				}
				if (self.slugcatStats.name == DiversityEnums.SlugcatStatsName.Tinkerer)
				{
					if (self.objectInStomach.type == AbstractPhysicalObject.AbstractObjectType.Lantern) return new Color(1f, 0.4f, 0.3f, 1f);
					if (self.objectInStomach.type == AbstractPhysicalObject.AbstractObjectType.NSHSwarmer) return new Color(0.2f, 1f, 0.3f, 0.6f);
					if (self.objectInStomach.type == AbstractPhysicalObject.AbstractObjectType.SSOracleSwarmer) return new Color(1f, 1f, 1f, 0.5f);
				}
			}

			return original;
		}
		public static void Lantern_Update(On.Lantern.orig_Update orig, Lantern self, bool eu)
		{
			orig(self, eu);

			var type = self.abstractPhysicalObject.GetType();
			if (LanternColors.TryGetValue(type, out Color c) && self.lightSource != null)
			{
				if (self.lightSource.color != c) self.lightSource.color = c;
				self.lightSource.alpha = 0.5f;
			}
		}
		public static void Lantern_ApplyPalette(On.Lantern.orig_DrawSprites orig, Lantern self, RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, float timeStacker, Vector2 camPos)
		{
			orig(self, sLeaser, rCam, timeStacker, camPos);

			var type = self.abstractPhysicalObject.GetType();
			if (LanternColors.TryGetValue(type, out Color c))
			{
				sLeaser.sprites[0].color = c;
				sLeaser.sprites[2].color = sLeaser.sprites[3].color = Color.Lerp(Color.white, c, 0.25f);

				if (self.lightSource != null)
				{
					self.lightSource.color = c;
					self.lightSource.alpha = 0.5f;
				}
			}
		}

		private static void MiscItems_Conversation(On.SLOracleBehaviorHasMark.MoonConversation.orig_AddEvents orig, SLOracleBehaviorHasMark.MoonConversation self)
		{
			orig(self);

			if (self.id != Conversation.ID.Moon_Misc_Item) return;

			if (self.describeItem == DiversityEnums.MiscItemType.HookerPlantFruit)
			{
				self.events.Add(new Conversation.TextEvent(self, 10, self.Translate("It's a glowing fruit. It may not be so tasty, but the glow can repel some insects."), 0));
			}
			else if (self.describeItem == DiversityEnums.MiscItemType.LUTSSwarmer)
			{
				if (self.myBehavior?.oracle?.ID == MoreSlugcatsEnums.OracleID.DM)
				{
					self.events.Add(new Conversation.TextEvent(self, 10, self.Translate("Fascinating. This neuron fly is encoded not just with temporary data, but rather..."), 0));
					self.events.Add(new Conversation.TextEvent(self, 10, self.Translate("A quick scan reveals extraordinary information.<LINE>Perhaps, memories and personality data of a being?"), 0));
					self.events.Add(new Conversation.TextEvent(self, 10, self.Translate("The only being that could write information on a device like this would be an Iterator."), 0));
					self.events.Add(new Conversation.TextEvent(self, 10, self.Translate(". . ."), 0));
					self.events.Add(new Conversation.TextEvent(self, 10, self.Translate("I can only hope that whoever wrote this is alright. Send them my regard, if you see them."), 0));
				}
				else
				{
					self.events.Add(new Conversation.TextEvent(self, 10, self.Translate("Fascinating. This neuron fly is filled not just with temporary data, but has a purpose!"), 0));
					self.events.Add(new Conversation.TextEvent(self, 10, self.Translate("Perhaps, memories and personality data of a being?"), 0));
					self.events.Add(new Conversation.TextEvent(self, 10, self.Translate("The only being that could write information on something similar would be an Iterator."), 0));
					self.events.Add(new Conversation.TextEvent(self, 10, self.Translate("I can only hope that whoever wrote this is alright. After all, the world around us keeps corroding and rusting, so I can't be certain that..."), 0));
					self.events.Add(new Conversation.TextEvent(self, 10, self.Translate(". . ."), 0));
					self.events.Add(new Conversation.TextEvent(self, 10, self.Translate("Send them my regard, if you see them."), 0));
				}
			}
			else if (self.describeItem == DiversityEnums.MiscItemType.SparkBomb)
			{
				self.events.Add(new Conversation.TextEvent(self, 10, self.Translate("It's a glowing electric bomb disguised as a fruit. Where did you find it, <PlayerName>?"), 0));
				self.events.Add(new Conversation.TextEvent(self, 10, self.Translate("Quite unstable it is. I fear that if I drop it, it would cause a violent explosion."), 0));
				self.events.Add(new Conversation.TextEvent(self, 10, self.Translate(". . ."), 0));
				self.events.Add(new Conversation.TextEvent(self, 10, self.Translate("For your own safety, please do not use it here."), 0));
				if (self.myBehavior?.oracle?.ID == Oracle.OracleID.SL && self.myBehavior?.player?.slugcatStats.name == DiversityEnums.SlugcatStatsName.Sparkler)
				{
					self.events.Add(new Conversation.TextEvent(self, 10, self.Translate("It's a glowing electric bomb disguised as a fruit. Did you make it yourself it, <PlayerName>?"), 0));
					self.events.Add(new Conversation.TextEvent(self, 10, self.Translate("If so, I must say that this is an incredible feat, to make such a powerful electric object!"), 0));
					self.events.Add(new Conversation.TextEvent(self, 10, self.Translate("But considering the glowing things growing on you..."), 0));
					self.events.Add(new Conversation.TextEvent(self, 10, self.Translate("This becomes less of a surprise~"), 0));
					self.events.Add(new Conversation.TextEvent(self, 10, self.Translate(". . ."), 0));
					self.events.Add(new Conversation.TextEvent(self, 10, self.Translate("Though I would discourage you from using that here, I'm unstable as is."), 0));
				}
			}
		}
		private static SLOracleBehaviorHasMark.MiscItemType MiscItems_ToConvo(On.SLOracleBehaviorHasMark.orig_TypeOfMiscItem orig, SLOracleBehaviorHasMark self, PhysicalObject testItem)
		{
			if (testItem is HookerPlantFruit) return DiversityEnums.MiscItemType.HookerPlantFruit;
			if (testItem is LUTSSwarmer) return DiversityEnums.MiscItemType.LUTSSwarmer;
			if (testItem is SparkBomb) return DiversityEnums.MiscItemType.SparkBomb;
			return orig(self, testItem);
		}

		private void Add_LizardSpikes(On.LizardGraphics.orig_ctor orig, LizardGraphics self, PhysicalObject ow)
		{
			orig(self, ow);

			if (self.lizard != null && self.lizard.room != null && self.lizard.room.world != null)
			{
				if ((self.lizard.room.world.name == "SW") && (self.lizard.abstractCreature.Winterized || (self.lizard.room.game.IsStorySession &&
				SlugcatStats.AtOrAfterTimeline(self.lizard.room.game.TimelinePoint, SlugcatStats.Timeline.Saint)))) self.overrideHeadGraphic = -1;
				if ((self.lizard.room.world.name != "SW" || self.lizard.room.world.name != "UG" || self.lizard.room.world.name != "LF") &&
					(self.lizard.abstractCreature.Winterized || (self.lizard.room.game.IsStorySession && self.lizard.room.game.StoryCharacter == DiversityEnums.SlugcatStatsName.Descendant)))
				{
					self.overrideHeadGraphic = UnityEngine.Random.Range(5, 8);
				}
			}
		}

		private AbstractPhysicalObject Accurate_Trader(On.ScavengerAbstractAI.orig_TradeItem orig, ScavengerAbstractAI self, bool main)
		{
			if (self?.world?.region == null) return orig(self, main);
			string region = self.world.region.name;
			float roll = UnityEngine.Random.value;

			bool isCity = region is "LC";
			bool isMyCity = region is "SW";
			bool isDark = region is "SH";

			if (roll < (isMyCity ? 0.2f : 0.05f))
				return new AbstractSpear(self.world, null, self.parent.pos, self.world.game.GetNewID(), false, true);
			if (roll < ((isCity || isMyCity || isDark) ? 0.25f : 0.1f))
				return new AbstractConsumable(self.world, DiversityEnums.AbstractObjectType.SparkBomb, null, self.parent.pos, self.world.game.GetNewID(), -1, -1, null);
			if (roll < (isMyCity ? 0.3f : 0.1f))
				return new AbstractConsumable(self.world, AbstractPhysicalObject.AbstractObjectType.FirecrackerPlant, null, self.parent.pos, self.world.game.GetNewID(), -1, -1, null);
			if (roll < (isMyCity ? 0.3f : 0.2f))
				return new AbstractConsumable(self.world, AbstractPhysicalObject.AbstractObjectType.ScavengerBomb, null, self.parent.pos, self.world.game.GetNewID(), -1, -1, null);
			return orig(self, main);
		}
		private static int Logical_Trading(On.ScavengerAI.orig_CollectScore_PhysicalObject_bool orig, ScavengerAI self, PhysicalObject obj, bool weaponFiltered)
		{
			int baseScore = orig(self, obj, weaponFiltered);
			if (self?.scavenger?.room?.world?.region == null) return baseScore;
			string region = self.scavenger.room.world.region.name;
			var slugcat = self.scavenger.room.world.game.StoryCharacter;

			if (obj is BubbleGrass)
			{
				if (region is "SW") return 1;
				else return 0;
			}

			if (region == "SW") if (obj is FirecrackerPlant) baseScore -= 1;

			if (obj is SparkBomb) { if (region == "SH") return 7; else return 6; }
			if (obj is HookerPlantFruit) { if (region == "SH") return 3; else return 2; }

			if (slugcat == DiversityEnums.SlugcatStatsName.Descendant)
			{
				if (obj is Lantern) baseScore += 1;
			}

			return baseScore;
		}
		private static int Logical_WeaponPick(On.ScavengerAI.orig_WeaponScore orig, ScavengerAI self, PhysicalObject obj, bool pickupDropInsteadOfWeaponSelection, bool reallyWantsSpear)
		{
			int baseScore = orig(self, obj, pickupDropInsteadOfWeaponSelection, reallyWantsSpear);

			if (self?.scavenger?.room?.world?.region == null) return baseScore;

			string region = self.scavenger.room.world.region.name;

			if (region == "SW" && obj is FirecrackerPlant) baseScore += 1;
			if (obj is HookerPlantFruit)
			{
				if (self.focusCreature != null && HelpingHand.HelperMethods.ThreatAsesser.IsDark(self.focusCreature.representedCreature)) return 2;
				else return 0;
			}
			if (obj is SparkBomb)
			{
				if (pickupDropInsteadOfWeaponSelection) return 3;
				if (self.currentViolenceType != ScavengerAI.ViolenceType.Lethal) return 0;
				if (self.focusCreature == null || Custom.DistLess(self.scavenger.mainBodyChunk.pos, self.scavenger.room.MiddleOfTile(self.focusCreature.BestGuessForPosition()), 300f))
				{
					if (!(self.scared > 0.8f)) return 0;
					return 1;
				}
				for (int j = 0; j < self.tracker.CreaturesCount; j++)
				{
					if (self.tracker.GetRep(j).dynamicRelationship.currentRelationship.type == CreatureTemplate.Relationship.Type.Pack
						&& (float)Custom.ManhattanDistance(self.tracker.GetRep(j).BestGuessForPosition(), self.focusCreature.BestGuessForPosition()) < 7f) return 0;
				}
				return 3;
			}
			return baseScore;
		}

		public static float DoIWantToUseAsWeapon(On.MoreSlugcats.SlugNPCAI.orig_LethalWeaponScore orig, MoreSlugcats.SlugNPCAI self, PhysicalObject obj, Creature target)
		{
			if (obj is HookerPlantFruit)
			{
				if (target is InsectoidCreature && !self.WantsToEatThis(obj)) return 3f;
				return 0f;
			}
			if (obj is SparkBomb) return 5f;
			return orig(self, obj, target);
		}
		public static MoreSlugcats.SlugNPCAI.Food GetFoodType(On.MoreSlugcats.SlugNPCAI.orig_GetFoodType orig, MoreSlugcats.SlugNPCAI self, PhysicalObject food)
		{
			if (food is HookerPlantFruit) return DiversityEnums.SlugFood.HookerPlantFruit;
			return orig(self, food);
		}
		public static void Food_Reaction(On.MoreSlugcats.SlugNPCAI.orig_AteFood orig, MoreSlugcats.SlugNPCAI self, PhysicalObject food)
		{
			if (food is HookerPlantFruit)
			{
				FieldInfo foodPrefField = typeof(MoreSlugcats.SlugNPCAI).GetField("foodPreference", BindingFlags.NonPublic | BindingFlags.Instance);
				if (foodPrefField != null)
				{
					if (foodPrefField.GetValue(self) is Dictionary<MoreSlugcats.SlugNPCAI.Food, float> foodPref && foodPref.TryGetValue(MoreSlugcats.SlugNPCAI.Food.LillyPuck, out float pref))
					{
						DefaultFoodReaction(self, pref);
						return;
					}
				}
			}

			orig(self, food);
		}
		public static void DefaultFoodReaction(SlugNPCAI self, float preference)
		{
			float num = Math.Abs(preference);
			if (num > 0.4f)
			{
				FieldInfo foodReactionField = typeof(MoreSlugcats.SlugNPCAI).GetField("foodReaction", BindingFlags.NonPublic | BindingFlags.Instance);
				if (foodReactionField != null)
				{
					int current = (int)foodReactionField.GetValue(self);
					foodReactionField.SetValue(self, current + (int)(preference * 120f));
				}
			}
			if (num > 0.85f) self.cat.Stun((int)Mathf.Lerp(10f, 25f, Mathf.InverseLerp(0.85f, 1f, num)));
		}

		public static void Whatfood_isHooker(On.PlayerSessionRecord.orig_AddEat orig, PlayerSessionRecord self, PhysicalObject eatenObject)
		{
			orig(self, eatenObject);
			if (eatenObject is HookerPlantFruit)
			{
				self.vegetarian = true;
				self.carnivorous = false;
			}
		}

		public static CreatureTemplate.Relationship Moths_Relationships(On.Watcher.BigMothAI.orig_IUseARelationshipTracker_UpdateDynamicRelationship orig, BigMothAI self, RelationshipTracker.DynamicRelationship dRelation)
		{
			CreatureTemplate.Relationship result = orig(self, dRelation);
			Creature creature = dRelation.trackerRep?.representedCreature?.realizedCreature;
			if (creature == null || creature.room == null) return result;
			if (creature is BigMoth moth && moth.Small)
			{
				if (creature.mainBodyChunk == null) return result;

				Vector2 pos = creature.mainBodyChunk.pos;

				if (creature.grasps != null)
				{
					foreach (var grasp in creature.grasps)
					{
						if (grasp?.grabbed is HookerPlantFruit)
						{
							result.type = CreatureTemplate.Relationship.Type.Afraid;
							result.intensity = Mathf.Min(result.intensity + 0.5f, 1f);
							return result;
						}
					}
				}

				if (creature.room.physicalObjects != null)
				{
					foreach (var obj in creature.room.physicalObjects.SelectMany(list => list))
					{
						if (obj is HookerPlantFruit fruit && !fruit.slatedForDeletetion)
						{
							if (fruit.firstChunk == null) continue;

							float dist = Vector2.Distance(pos, fruit.firstChunk.pos);
							if (dist < 200f)
							{
								result.type = CreatureTemplate.Relationship.Type.Afraid;
								float fear = Mathf.InverseLerp(200f, 50f, dist);
								result.intensity = Mathf.Min(result.intensity + 0.35f + 0.55f * fear, 1f);
								break;
							}
						}
					}
				}
			}

			if (dRelation.trackerRep.representedCreature.realizedCreature is Player player)
			{
				var critter = self.creature.creatureTemplate.type;
				if (player.slugcatStats.name == DiversityEnums.SlugcatStatsName.Cleaner)
				{
					if (critter == WatcherEnums.CreatureTemplateType.BigMoth) return new CreatureTemplate.Relationship(CreatureTemplate.Relationship.Type.Antagonizes, 0.9f);
					if (critter == WatcherEnums.CreatureTemplateType.SmallMoth) return new CreatureTemplate.Relationship(CreatureTemplate.Relationship.Type.Antagonizes, 0.6f);
				}
				if (player.slugcatStats.name == DiversityEnums.SlugcatStatsName.Martyr)
				{
					return new CreatureTemplate.Relationship(CreatureTemplate.Relationship.Type.Antagonizes, 1f);
				}
				if (player.slugcatStats.name == DiversityEnums.SlugcatStatsName.Sparkler)
				{
					return new CreatureTemplate.Relationship(CreatureTemplate.Relationship.Type.Eats, 0.4f);
				}
			}
			return result;
		}
		public static CreatureTemplate.Relationship BigSpider_Relationships(On.BigSpiderAI.orig_IUseARelationshipTracker_UpdateDynamicRelationship orig, BigSpiderAI self, RelationshipTracker.DynamicRelationship dRelation)
		{
			CreatureTemplate.Relationship result = orig(self, dRelation);
			Creature creature = dRelation.trackerRep?.representedCreature?.realizedCreature;
			if (creature == null || creature.room == null) return result;

			if (creature.mainBodyChunk == null) return result;

			Vector2 pos = creature.mainBodyChunk.pos;

			if (creature.grasps != null)
			{
				foreach (var grasp in creature.grasps)
				{
					if (grasp?.grabbed is HookerPlantFruit)
					{
						result.type = CreatureTemplate.Relationship.Type.Afraid;
						result.intensity = Mathf.Min(result.intensity + 0.5f, 1f);
						return result;
					}
				}
			}
			if (creature.room.physicalObjects != null)
			{
				foreach (var obj in creature.room.physicalObjects.SelectMany(list => list))
				{
					if (obj is HookerPlantFruit fruit && !fruit.slatedForDeletetion)
					{
						if (fruit.firstChunk == null) continue;

						float dist = Vector2.Distance(pos, fruit.firstChunk.pos);
						if (dist < 200f)
						{
							result.type = CreatureTemplate.Relationship.Type.Afraid;
							float fear = Mathf.InverseLerp(200f, 50f, dist);
							result.intensity = Mathf.Min(result.intensity + 0.35f + 0.55f * fear, 1f);
							break;
						}
					}
				}
			}

			if (dRelation.trackerRep.representedCreature.realizedCreature is Player player)
			{
				var critter = self.creature.creatureTemplate.type;
				if (player.slugcatStats.name == DiversityEnums.SlugcatStatsName.Cleaner)
				{
					if (critter == CreatureTemplate.Type.Spider) return new CreatureTemplate.Relationship(CreatureTemplate.Relationship.Type.Uncomfortable, 1f);
				}
				if (player.slugcatStats.name == DiversityEnums.SlugcatStatsName.Sparkler)
				{
					if (critter == CreatureTemplate.Type.Spider)
					{
						if (HelpingHand.HelperMethods.IsCrawling(player))
						{
							self.preyTracker?.ForgetPrey(player.abstractCreature);
							return new CreatureTemplate.Relationship(CreatureTemplate.Relationship.Type.Pack, 1f);
						}
						else return new CreatureTemplate.Relationship(CreatureTemplate.Relationship.Type.Pack, 0.5f);
					}
					if (critter == CreatureTemplate.Type.SpitterSpider)
					{
						if (HelpingHand.HelperMethods.IsCrawling(player))
						{
							self.preyTracker?.ForgetPrey(player.abstractCreature);
							return new CreatureTemplate.Relationship(CreatureTemplate.Relationship.Type.Pack, 0.8f);
						}
						else return new CreatureTemplate.Relationship(CreatureTemplate.Relationship.Type.Pack, 0.65f);
					}
					if (critter == CreatureTemplate.Type.BigSpider)
					{
						if (HelpingHand.HelperMethods.IsCrawling(player))
						{
							self.preyTracker?.ForgetPrey(player.abstractCreature);
							return new CreatureTemplate.Relationship(CreatureTemplate.Relationship.Type.Pack, 1f);
						}
						else return new CreatureTemplate.Relationship(CreatureTemplate.Relationship.Type.Pack, 0.75f);
					}
					if (critter == DLCSharedEnums.CreatureTemplateType.MotherSpider) return new CreatureTemplate.Relationship(CreatureTemplate.Relationship.Type.Pack, 1f);
				}
			}
			return result;
		}
		public static CreatureTemplate.Relationship Lizard_Relationships(On.LizardAI.orig_IUseARelationshipTracker_UpdateDynamicRelationship orig, LizardAI self, RelationshipTracker.DynamicRelationship dRelation)
		{
			if (dRelation.trackerRep.representedCreature.realizedCreature is Player player)
			{
				var critter = self.creature.creatureTemplate.type;
				if (player.slugcatStats.name == DiversityEnums.SlugcatStatsName.Cleaner)
				{
					if (critter == CreatureTemplate.Type.Salamander || critter == DLCSharedEnums.CreatureTemplateType.EelLizard)
					{
						return new CreatureTemplate.Relationship(CreatureTemplate.Relationship.Type.Pack, 1f);
					}
					if (critter == CreatureTemplate.Type.BlueLizard || critter == DLCSharedEnums.CreatureTemplateType.ZoopLizard ||
						critter == DiversityEnums.CreatureTemplateType.ForestLizard)
					{
						return new CreatureTemplate.Relationship(CreatureTemplate.Relationship.Type.Uncomfortable, 1f);
					}
					if (critter == CreatureTemplate.Type.CyanLizard) return new CreatureTemplate.Relationship(CreatureTemplate.Relationship.Type.AgressiveRival, 0.5f);
				}
			}

			return orig(self, dRelation);
		}
		public static CreatureTemplate.Relationship SlugNPC_Relationships(On.MoreSlugcats.SlugNPCAI.orig_IUseARelationshipTracker_UpdateDynamicRelationship orig, SlugNPCAI self, RelationshipTracker.DynamicRelationship dRelation)
		{
			if (dRelation.trackerRep.representedCreature.realizedCreature is Player player)
			{
				var critter = self.creature.creatureTemplate.type;
				if (player.slugcatStats.name == DiversityEnums.SlugcatStatsName.Tinkerer)
				{
					if (critter == MoreSlugcatsEnums.CreatureTemplateType.SlugNPC) return new CreatureTemplate.Relationship(CreatureTemplate.Relationship.Type.Pack, 1f);
				}
			}

			return orig(self, dRelation);
		}

		public static bool Swallow_NewItems(On.Player.orig_CanBeSwallowed orig, Player self, PhysicalObject testObj)
		{
			if (testObj is HookerPlantFruit && self.FoodInStomach == self.MaxFoodInStomach) return true;
			if (self.slugcatStats.name == DiversityEnums.SlugcatStatsName.Cleaner && testObj is NeedleEgg && DiversityOptions.Cleaner_special_eats.Value == true) return true;
			return orig(self, testObj);
		}
		public static void Swallow_Update(Player self)
		{
			if (self.slugcatStats.name != DiversityEnums.SlugcatStatsName.Cleaner
			 && self.slugcatStats.name != DiversityEnums.SlugcatStatsName.Descendant
			 && self.slugcatStats.name != DiversityEnums.SlugcatStatsName.Martyr) return;

			if (Input.GetKeyDown(DiversityOptions.Switch_consumal.Value))
			{
				self.GetCat().useFuelInsteadOfSwallow = !self.GetCat().useFuelInsteadOfSwallow;
				self.Blink(40);
				self.room.PlaySound(SoundID.MENU_Switch_Page_In, self.mainBodyChunk.pos);
			}
		}

		public static void Biting(On.Player.orig_Collide orig, Player self, PhysicalObject otherObject, int myChunk, int otherChunk)
		{
			var cat = self.GetCat();
			float baseDamage = 0.5f;

			if (PlayerFeatures.MaulDamage.TryGet(self, out float maulDamage)) baseDamage = maulDamage;
			if (DiversityOptions.Instance != null && DiversityOptions.Bite_damage.Value > 0) baseDamage = DiversityOptions.Bite_damage.Value;

			if (cat.biting && otherObject is Creature creature && !creature.dead)
			{
				Vector2 a;
				a.y = 0f;
				a.x = (float)self.flipDirection;

				self.mainBodyChunk.pos += a * 12f;
				self.mainBodyChunk.vel += a * 2f;
				self.AddQuarterFood();

				self.room.PlaySound(SoundID.Lizard_Jaws_Grab_NPC, self.firstChunk.pos);
				self.room.PlaySound(SoundID.Hazer_Shuffle, self.firstChunk.pos, 1f, 1f);
				self.room.PlaySound(SoundID.Big_Spider_Slash_Creature, self.firstChunk.pos, 0.5f, 1f);
				self.room.PlaySound(SoundID.Slugcat_Eat_Meat_A, self.firstChunk.pos, 1.5f, 1f);
				creature.Violence(self.firstChunk, Custom.DirVec(self.firstChunk.pos, creature.bodyChunks[otherChunk].pos) * 5f,
					creature.bodyChunks[otherChunk], null, Creature.DamageType.Bite, baseDamage, 25f);

				float poisonPerBite = 1f;
				if (ModManager.Watcher && cat.poisonCharges > 0f)
				{
					float transfer = Mathf.Min(poisonPerBite, cat.poisonCharges);
					cat.poisonCharges -= transfer;

					Color poisonColor = Color.Lerp(Color.green, Color.magenta, 0.5f);
					try
					{
						poisonColor = Custom.HSL2RGB(1f, 1f, 0.5f);
					}
					catch { }

					float drainSeconds = 2f;
					var injector = new PoisonInjecter(creature, transfer, drainSeconds, poisonColor);
					creature.room.AddObject(injector);

					Plugin.Logger?.Log(LogLevel.Debug, $"[Martyr] Injected {transfer:F2} poison into {creature.Template.type}. Remaining charges: {cat.poisonCharges:F2}");
				}

				self.room.socialEventRecognizer.WeaponAttack(null, self, creature, true);
				creature.SetKillTag(self.abstractCreature);

				for (int i = 0; i < (int)Mathf.Lerp(4f, 8f, 1f); i++)
				{
					self.room.AddObject(new Spark(self.bodyChunks[0].pos, Custom.RNV() * Mathf.Lerp(4f, 14f, Random.value),
						cat.poisonCharges > 0f ? new Color(0.2f, 0.9f, 0.2f) : new Color(1f, 1f, 0.85f), null, 8, 14));
				}
			}

			cat.biting = false;
			orig(self, otherObject, myChunk, otherChunk);
		}
		public static void Biting_Reload(Player self)
		{
			if (DiversityOptions.Instance.AllowBitingValue == DiversityOptions.BiteTarget.None) return;
			bool isOutsiderModAvailable = HelpingHand.HelperMethods.IsModAvailable("TheOutsider");
			if (DiversityOptions.Instance.AllowBitingValue == DiversityOptions.BiteTarget.NotFrugivore)
			{
				if (self.slugcatStats.name == MoreSlugcatsEnums.SlugcatStatsName.Saint) return;
				if (isOutsiderModAvailable)
				{
					try
					{
						SlugcatStats.Name outsiderSlugName = GetOutsiderSlugcatName();
						if (self.slugcatStats.name == outsiderSlugName) return;
					}
					catch (Exception ex) { Plugin.Logger?.LogWarning($"Failed to check Outsider slugcat: {ex.Message}"); }
				}
			}

			bool canBite = false;

			if (DiversityOptions.Instance.AllowBitingValue == DiversityOptions.BiteTarget.All)
			{
				canBite = self.Template.type == CreatureTemplate.Type.Slugcat
					   || self.Template.type == MoreSlugcatsEnums.CreatureTemplateType.SlugNPC;
			}
			else if (DiversityOptions.Instance.AllowBitingValue == DiversityOptions.BiteTarget.Slugcats) canBite = self.Template.type == CreatureTemplate.Type.Slugcat;
			else if (DiversityOptions.Instance.AllowBitingValue == DiversityOptions.BiteTarget.Martyr) canBite = self.slugcatStats.name == DiversityEnums.SlugcatStatsName.Martyr;

			if (!canBite) return;

			var cat = self.GetCat();
			if (cat.MrtBiteCountdown > 40f)
			{
				if (Input.GetKey(DiversityOptions.Biting.Value))
				{
					cat.MrtBiteCountdown = 0f;
					cat.biting = true;
					self.room.PlaySound(SoundID.Lizard_Jaws_Shut_Miss_Creature, self.mainBodyChunk, false, 0.5f, 1f);
				}
			}
			else cat.MrtBiteCountdown += 1f;

			if (!Input.GetKey(DiversityOptions.Biting.Value) && cat.biting) cat.biting = false;
		}
		private static SlugcatStats.Name GetOutsiderSlugcatName()
		{
			if (_cachedOutsiderSlugName != null) return _cachedOutsiderSlugName;

			try
			{
				var outsiderType = Type.GetType("TheOutsider.Plugin, TheOutsider");
				if (outsiderType != null)
				{
					var slugNameField = outsiderType.GetField("SlugName", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
					if (slugNameField != null)
					{
						var value = slugNameField.GetValue(null);
						if (value is SlugcatStats.Name name)
						{
							_cachedOutsiderSlugName = name;
							return name;
						}
					}
				}
			}
			catch { }

			_cachedOutsiderSlugName = new SlugcatStats.Name("Outsider");
			return _cachedOutsiderSlugName;
		}

		private static SlugcatStats.Name _cachedOutsiderSlugName = null;

		public void ElectroHUD_Multiplayer(On.HUD.HUD.orig_InitMultiplayerHud orig, HUD.HUD self, ArenaGameSession session)
		{
			orig.Invoke(self, session);
			try
			{
				if (DiversityOptions.Electro_HUD.Value) self.AddPart(new ElectricMeter(self, self.fContainers[1]));
			}
			catch (Exception ex)
			{
				Plugin.Logger?.LogError(ex);
				throw;
			}
		}
		public void ElectroHUD_Singleplayer(On.HUD.HUD.orig_InitSinglePlayerHud orig, HUD.HUD self, RoomCamera camera)
		{
			orig.Invoke(self, camera);
			try
			{
				if (DiversityOptions.Electro_HUD.Value) self.AddPart(new ElectricMeter(self, self.fContainers[1]));
			}
			catch (Exception ex)
			{
				Plugin.Logger?.LogError(ex);
				throw;
			}
		}

		public void PyroJump_Chaining(On.Player.orig_ClassMechanicsArtificer orig, Player self)
		{
			orig.Invoke(self);
			if (DiversityOptions.Pyro_chain.Value == false) return;
			if (self.wantToJump == 0 || !self.input[0].pckp) self.pyroJumpped = false;
		}
		public static void Hypothermia_Protection(Player self)
		{
			bool protectedFromCold = false;

			if (DiversityOptions.Instance.ReinforcementTargetValue == DiversityOptions.ReinforcementTarget.All)
			{
				if (self.Template.type == CreatureTemplate.Type.Slugcat || self.Template.type == MoreSlugcatsEnums.CreatureTemplateType.SlugNPC)
				{
					protectedFromCold = true;
				}
			}
			else if (DiversityOptions.Instance.ReinforcementTargetValue == DiversityOptions.ReinforcementTarget.Descendant
				&& self.slugcatStats.name == DiversityEnums.SlugcatStatsName.Descendant)
			{
				protectedFromCold = true;
			}
			else if (DiversityOptions.Instance.ReinforcementTargetValue == DiversityOptions.ReinforcementTarget.Saint
				&& self.slugcatStats.name == MoreSlugcatsEnums.SlugcatStatsName.Saint)
			{
				protectedFromCold = true;
			}
			else if (DiversityOptions.Instance.ReinforcementTargetValue == DiversityOptions.ReinforcementTarget.None)
			{
				protectedFromCold = false;
			}

			if (protectedFromCold && self.room?.game?.session is StoryGameSession session && session.saveState.deathPersistentSaveData.reinforcedKarma)
			{
				self.Hypothermia = 0f;
				self.HypothermiaGain = 0f;
			}
		}
		public void Swarmer_Assist(On.Player.orig_UpdateAnimation orig, Player self)
		{
			orig(self);

			bool isLightCat = self.slugcatStats.name == DiversityEnums.SlugcatStatsName.Tinkerer
						   && self.slugcatStats.name == DiversityEnums.SlugcatStatsName.Martyr;

			if (DiversityOptions.Neuron_drag.Value == true)
			{
				for (int i = 0; i < self.grasps.Length; i++)
				{
					if (isLightCat && self.room.gravity <= 0.1 && self.grasps[i] != null && self.grasps[i].grabbed is OracleSwarmer swarmer && swarmer.bites < 3)
					{
						typeof(Player).GetProperty("airFriction",
							System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)?.SetValue(self, 0.1f);
						self.firstChunk.vel = Vector2.Lerp(self.firstChunk.vel, swarmer.firstChunk.vel, 0.75f);
					}
				}
			}
		}

		public static void RoomChanges(On.Player.orig_NewRoom orig, Player self, Room newRoom)
		{
			orig(self, newRoom);

			var cat = self.GetCat();
			if (cat == null) return;

			if (self.slugcatStats.name == DiversityEnums.SlugcatStatsName.Sparkler)
			{
				cat.silkNeedle?.NewRoom(newRoom);

				if (!DiversityOptions.Show_Sparkler_quills.Value && cat?.tentacles != null)
				{
					foreach (var stick in self.abstractCreature.stuckObjects)
					{
						if (stick is SparklerTentacles.TentacleGripStick tgs && tgs.A == self.abstractCreature && tgs.B.realizedObject != null && tgs.B.realizedObject.room == newRoom)
						{
							int tentacleIdx = tgs.tentacleIndex;
							if (tentacleIdx < cat.tentacleManager.tentacles.Length)
							{
								var tentacle = cat.tentacleManager.tentacles[tentacleIdx];
								if (tentacle != null && tentacle.heldObject == null)
								{
									tentacle.heldObject = tgs.B.realizedObject;

									if (tentacle.heldObject.bodyChunks.Length > 0)
									{
										int chunkIndex = tentacle.heldObject.bodyChunks.Length - 1;
										tentacle.grabChunk = tentacle.heldObject.bodyChunks[chunkIndex];
									}

									tentacle.mode = SparklerTentacles.TentacleMode.Holding;
									Plugin.Logger?.LogDebug($"Loaded tentacle {tentacleIdx} grip on {tentacle.heldObject}");
								}
							}
						}
					}
				}
			}
		}
		public void Messages(On.Player.orig_SpitOutOfShortCut orig, Player self, IntVector2 pos, Room newRoom, bool SpitOutAllSticks)
		{
			orig(self, pos, newRoom, SpitOutAllSticks);
			if (!self.room.game.IsStorySession) return;

			string name = newRoom.abstractRoom.name;
			var cat = self.GetCat();
			if (cat == null) return;

			if (self.room != null && name != null && self.room.game != null && self.room.game.cameras[0] != null && self.room.game.cameras[0].hud != null)
			{
				bool flowerFound = false;
				for (int m = 0; m < self.room.physicalObjects.Length; m++)
				{
					foreach (PhysicalObject obj in self.room.physicalObjects[m])
					{
						if (obj is KarmaFlower) flowerFound = true;
						break;
					}
				}

				if (self.room.game.StoryCharacter == DiversityEnums.SlugcatStatsName.Cleaner)
				{
					if (name == "SH_B05" && newRoom.game.rainWorld.progression.currentSaveState.cycleNumber == 0 && !Message)
					{
						HelpingHand.HelperMethods.TranslateOracle(self, "Hello, my messenger. I must express my regret for your predicament.", 40, 300, false, true);
						HelpingHand.HelperMethods.TranslateOracle(self, "But it would be a considerable undertaking to travel to my location.", 40, 300, false, true);
						HelpingHand.HelperMethods.TranslateOracle(self, "However, as much as my overseer had shown me, you have adapted well enough to the new environment.", 40, 300, false, true);
						HelpingHand.HelperMethods.TranslateOracle(self, "Despite your possible desire to return, I would advise against it.", 40, 300, false, true);
						HelpingHand.HelperMethods.TranslateOracle(self, "My current situation has become... unstable, to put it mildly.", 40, 300, false, true);
						HelpingHand.HelperMethods.TranslateOracle(self, "Do not worry, I will not leave you. I am merely expressing my concerns.", 40, 300, false, true);
						HelpingHand.HelperMethods.TranslateOracle(self, "I hope my communication channel is strong enough for you to receive the message from this distance.", 40, 300, false, true);
						Message = true;
					}
				}

				if (self.room.game.StoryCharacter == DiversityEnums.SlugcatStatsName.Descendant)
				{
					if ((name == "HI_С04" || name == "HI_A16") && newRoom.game.rainWorld.progression.currentSaveState.cycleNumber == 0 && !MessageNoReturn)
					{
						HelpingHand.CreatureDialog.CustomDialogue(self,
							("Creature, you... Please, return...", 200, 80), ("<shake=1>It's too cold here...</shake>", 10, 80), ("...do you hear me?", 10, 80));
						MessageNoReturn = true;
					}
					else if ((name == "CL_H01" || name == "CL_A05") && !MessageHalfReturn)
					{
						HelpingHand.CreatureDialog.CustomDialogue(self, ("Almost there...", 100, 80), ("Just <wave=1>a few more steps</wave>.", 10, 80));
						MessageHalfReturn = true;
					}
					else if (name == "SI_A07" && !MessageNostalgia1)
					{
						HelpingHand.CreatureDialog.CustomDialogue(self,
							("I remember a...", 100, 80),
							("creature was here...", 10, 80),
							("<color=#FF6BFF>purple</color> one with...", 10, 80),
							("white needles.", 10, 80),
							("It left long ago...", 10, 80),
							("<wave=2>escaped to creator...</wave>", 10, 80),
							("I was...", 10, 80),
							("<shake=1>angry</shake> at it.", 10, 80),
							(". . .", 10, 80),
							("That was so long ago...", 10, 80),
							("I barely remember it...", 10, 80));
						MessageNostalgia1 = true;
					}
					else if (name == "CC_H01SAINT" && !MessageNostalgia2)
					{
						HelpingHand.CreatureDialog.CustomDialogue(self, ("My cord, it's...", 100, 80), ("broken...", 10, 80), ("it fell...", 10, 80));
						MessageNostalgia2 = true;
					}
					else if (name == "SB_GOR02SAINT" && !MessageNostalgia3)
					{
						HelpingHand.CreatureDialog.CustomDialogue(self, ("Rails, they supplied me...", 100, 80), ("now they are broken...", 10, 80));
						MessageNostalgia3 = true;
					}
					else if ((name == "SU_A12" || name == "SU_A39") && !MessageWarm)
					{
						if (flowerFound)
						{
							HelpingHand.CreatureDialog.CustomDialogue(self, ("This strange flower...", 100, 80), ("It will warm you.", 10, 80));
							MessageWarm = true;
						}
						else MessageWarm = false;
					}
					else if ((name == "GATE_OE_SU" || name == "GATE_DS_SB") && !MessageWarmRegion)
					{
						HelpingHand.CreatureDialog.CustomDialogue(self, ("Connection is not stable...", 100, 80), ("Next place is warm.", 10, 80), ("Better stay there...", 100, 80));
						MessageWarmRegion = true;
					}
					else if (name == "SB_C05" && !MessageAscendWarn)
					{
						HelpingHand.CreatureDialog.CustomDialogue(self, ("Please, return. Next room...", 100, 80), ("is <shake=1>dangerous</shake>.", 10, 80));
						MessageAscendWarn = true;
					}
					else if (name == "SB_D06" && !MessageAscend)
					{
						HelpingHand.CreatureDialog.CustomDialogue(self, ("No, return...", 100, 80), ("Gold liquid will...", 10, 80),
							("erase you. <shake=1>Forever</shake>...", 10, 80), ("<wave=1>Please...</wave>", 100, 80));
						MessageAscend = true;
					}
				}

				if (self.room.game.StoryCharacter == DiversityEnums.SlugcatStatsName.Martyr)
				{
					if (newRoom.game.rainWorld.progression.currentSaveState.cycleNumber == 75 && !MessageOnYourOwnWarn)
					{
						HelpingHand.HelperMethods.TranslateOracle(self, "You now have limited time, strange being.", 40, 100, false, true);
						HelpingHand.HelperMethods.TranslateOracle(self, "Use it wisely in life or return to us in death.", 40, 100, false, true);
						MessageOnYourOwnWarn = true;
					}
				}

				if (self.slugcatStats.name == DiversityEnums.SlugcatStatsName.Sparkler && !DiversityOptions.Show_Sparkler_quills.Value && cat?.tentacles != null)
				{
					foreach (var stick in self.abstractCreature.stuckObjects)
					{
						if (stick is SparklerTentacles.TentacleGripStick tgs && tgs.A == self.abstractCreature && tgs.B.realizedObject != null && tgs.B.realizedObject.room == newRoom)
						{
							int tentacleIdx = tgs.tentacleIndex;
							if (tentacleIdx < cat.tentacleManager.tentacles.Length)
							{
								var tentacle = cat.tentacleManager.tentacles[tentacleIdx];
								if (tentacle != null && tentacle.heldObject == null)
								{
									tentacle.heldObject = tgs.B.realizedObject;

									if (tentacle.heldObject.bodyChunks.Length > 0)
									{
										int chunkIndex = tentacle.heldObject.bodyChunks.Length - 1;
										tentacle.grabChunk = tentacle.heldObject.bodyChunks[chunkIndex];
									}

									tentacle.mode = SparklerTentacles.TentacleMode.Holding;
									Plugin.Logger?.LogDebug($"Loaded tentacle {tentacleIdx} grip on {tentacle.heldObject}");
								}
							}
						}
					}
				}
			}
		}

		public static bool Moon_HeartAlive(On.RainWorldGame.orig_IsMoonHeartActive orig, RainWorldGame player)
		{
			if (player.IsStorySession && player.StoryCharacter == DiversityEnums.SlugcatStatsName.Descendant) return true;
			else return orig(player);
		}
		public static void Moon_NeuronCount(On.SLOrcacleState.orig_ForceResetState orig, SLOrcacleState player, SlugcatStats.Name saveStateNumber)
		{
			orig(player, saveStateNumber);
			if (saveStateNumber == DiversityEnums.SlugcatStatsName.Martyr || saveStateNumber == DiversityEnums.SlugcatStatsName.Descendant) player.neuronsLeft = 7;
		}
		public static bool RainWorldGame_MoonHasRobe(On.RainWorldGame.orig_MoonHasRobe orig, RainWorldGame player)
		{
			if (player.IsStorySession &&
				player.StoryCharacter == DiversityEnums.SlugcatStatsName.Martyr ||
				player.StoryCharacter == DiversityEnums.SlugcatStatsName.Sparkler ||
				player.StoryCharacter == DiversityEnums.SlugcatStatsName.Descendant) return true;
			else return orig(player);
		}

		public static Plugin Instance { get; private set; }

		public bool OIRegistered;

		public static bool Message;
		public static bool MessageOnYourOwnWarn;
		public static bool MessageHalfReturn;
		public static bool MessageNoReturn;
		public static bool MessageNostalgia1;
		public static bool MessageNostalgia2;
		public static bool MessageNostalgia3;
		public static bool MessageWarm;
		public static bool MessageWarmRegion;
		public static bool MessageAscendWarn;
		public static bool MessageAscend;
	}
}