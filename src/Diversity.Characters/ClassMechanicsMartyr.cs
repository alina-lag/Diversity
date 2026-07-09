using BepInEx.Logging;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using MoreSlugcats;
using RWCustom;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Watcher;
using Color = UnityEngine.Color;
using Random = UnityEngine.Random;

namespace Diversity
{
	public class ClassMechanicsMartyr
	{
		public static void Init()
		{
			On.Player.DeathByBiteMultiplier += (orig, self) =>
			{
				if (self.SlugCatClass == DiversityEnums.SlugcatStatsName.Martyr)
				{
					if (VoidSpace.IsVoided(self) || self.GetCat().attuned) return 0f;
					else return 100f;
				}
				else return orig(self);
			};
			IL.Player.ClassMechanicsSaint += new MonoMod.Cil.ILContext.Manipulator(Saint_CantKillMartyr);
			On.TempleGuardAI.ThrowOutScore += (orig, self, crit) =>
			{
				if (crit?.representedCreature?.realizedCreature is Player player && player.SlugCatClass == DiversityEnums.SlugcatStatsName.Martyr)
				{
					if (self.guard?.room?.game.session is StoryGameSession storyGame && storyGame.saveState.cycleNumber == 0)
					{
						return 0f;
					}
				}

				return orig(self, crit);
			};
			On.Player.ThrownSpear += (orig, self, spear) =>
			{
				orig(self, spear);

				if (self.SlugCatClass != DiversityEnums.SlugcatStatsName.Martyr) return;

				bool isSpecialState = VoidSpace.IsVoided(self) || self.GetCat().attuned;

				if (isSpecialState || spear.bugSpear)
				{
					self.AerobicIncrease(5f);
					self.lungsExhausted = true;
					spear.spearDamageBonus = spear.bugSpear ? 3f : 1.5f;

					if (self.room != null && self.room.gravity == 0f)
					{
						self.firstChunk.vel += -spear.firstChunk.vel.normalized * 6f;
					}
					else if (Mathf.Abs(spear.firstChunk.vel.x) > 1f)
					{
						self.rollDirection = (int)Mathf.Sign(spear.firstChunk.vel.x);
						self.rollCounter = 0;
						self.firstChunk.vel.x += Mathf.Sign(spear.firstChunk.vel.x) * 6f;
					}
				}
				else
				{
					spear.spearDamageBonus = 0.1f;
					spear.firstChunk.vel *= 0.75f;
				}
			};
			On.Player.SlugcatGrab += MakeVoidSpawnLighter;
			On.Player.ReleaseGrasp += ResetVoidSpawnMass;
			On.PhysicalObject.Update += MakeVoidSpawnLighter_JustToBeSure;
			On.VoidSpawnGraphics.AddToContainer += AttunementAndVoidSpaceThingies.VoidSpawnGraphics_AddToContainer;
			On.VoidSpawnGraphics.Update += (orig, self) =>
			{
				for (int i = 0; i < self.owner.room.game.Players.Count; i++)
				{
					if (VoidSpace.IsAnyPlayerVoided)
					{
						self.playersGlowVision[i, 0] = 1f;
						self.owner.canBeHitByWeapons = true;
						self.owner.CollideWithObjects = true;
					}
				}
				orig(self);
			};
			On.VoidSpawnGraphics.VisibleAtGlowDist += (orig, self, A, B, margin) =>
			{
				if (VoidSpace.IsAnyPlayerVoided)
				{
					return true;
				}
				else return orig(self, A, B, margin);
			};
			On.VoidSpawnGraphics.AlphaFromGlowDist += (orig, self, A, B) =>
			{
				float distance = Vector2.Distance(A, B);
				if (VoidSpace.IsAnyPlayerVoided)
				{
					return 1f;
				}
				else if (distance < 250f) return 1f;
				else return orig(self, A, B);
			};
			On.VoidSea.VoidWorm.Update += (orig, self, eu) =>
			{
				Player player = self.voidSea.room.game.FirstRealizedPlayer;
				var behaviorField = typeof(VoidSea.VoidWorm).GetField("behavior", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

				if (behaviorField != null)
				{
					var behavior = behaviorField.GetValue(self);

					if (behavior is VoidSea.VoidWorm.MainWormBehavior mainBehavior)
					{
						if (mainBehavior.phase == VoidSea.VoidWorm.MainWormBehavior.Phase.Looking && mainBehavior.timeInPhase > 600)
						{
							if (player != null && player.playerState.slugcatCharacter == DiversityEnums.SlugcatStatsName.Martyr)
							{
								mainBehavior.phase = VoidSea.VoidWorm.MainWormBehavior.Phase.SwimDown;
								mainBehavior.timeInPhase = 0;
								return;
							}
						}
					}
				}

				orig(self, eu);
			};
			On.Player.Destroy += (orig, self) =>
			{
				if (self.slugcatStats.name == DiversityEnums.SlugcatStatsName.Martyr)
				{
					VoidSpace.ForceCleanup(self);
				}
				orig(self);
			};
			On.Player.SwallowObject += SwallowPoison;
			On.Player.Update += (orig, self, eu) =>
			{
				orig(self, eu);

				AttunementAndVoidSpaceThingies.VoidSpace_Update(self, eu);
				AttunementAndVoidSpaceThingies.VoidSettings(self);
				AttunementSystem.Attunement(self);
				FreezeSystem.Freeze_Ability(self);
				FreezeSystem.UpdateSlowDowns();
				Decorations.Karma_Glow(self);
			};
			On.PlayerGraphics.Update += (orig, self) =>
			{
				orig(self);

				if (self.owner is Player player && player.SlugCatClass == DiversityEnums.SlugcatStatsName.Martyr)
				{
					self.markAlpha = 0f;
					self.lastMarkAlpha = 0f;
					self.markBaseAlpha = 0f;
				}
			};
			On.Player.MovementUpdate += AttunementAndVoidSpaceThingies.Boosted_Stats;
			On.Player.GrabVerticalPole += AttunementAndVoidSpaceThingies.StopGrabbing_VerticalPoles;
			if (ModManager.Watcher)
			{
				On.Watcher.PoisonInjecter.Update += AbsorbPoison;
				On.Watcher.Tardigrade.BitByPlayer += AbsorbPoisonFromTardigrade;
			}
			On.FirecrackerPlant.Explode += AttunementAndVoidSpaceThingies.FirecrackerPlantExplode_Stagger;
			On.FirecrackerPlant.PopLump += AttunementAndVoidSpaceThingies.FirecrackerPlantPop_Stagger;
			On.Snail.Click += AttunementAndVoidSpaceThingies.SnurtlePop_Stagger;
			On.Player.WallJump += AwfulWallCrawling;
			On.DaddyCorruption.EatenCreature.BulbInteraction += (orig, self, newGoalPos, newGoalPosBulbRad) =>
			{
				if (self.creature is Player player && player != null)
				{
					var cat = player.GetCat();
					if (cat != null && (cat.attuned || VoidSpace.IsVoided(player)))
					{
						return;
					}
				}
				orig.Invoke(self, newGoalPos, newGoalPosBulbRad);
			};
			On.DaddyLongLegs.CheckDaddyConsumption += (orig, self, otherObject) =>
			{
				if (otherObject is Player player && (player.GetCat().attuned || VoidSpace.IsVoided(player)))
				{
					return false;
				}
				return orig.Invoke(self, otherObject);
			};
			On.DaddyCorruption.BulbNibbleAtChunk += (orig, self, bulb, chunk) =>
			{
				if (chunk?.owner is Player player && player != null)
				{
					var cat = player.GetCat();
					if (cat != null && (cat.attuned || VoidSpace.IsVoided(player)))
					{
						return;
					}
				}
				orig(self, bulb, chunk);
			};
			On.DaddyCorruption.EatenCreature.Update += (orig, self) =>
			{
				if (self.creature is Player player && player != null)
				{
					var cat = player.GetCat();
					if (cat != null && (cat.attuned || VoidSpace.IsVoided(player)))
					{
						self.creature = null;
					}
				}
				orig(self);
			};
			On.DaddyCorruption.Bulb.Update += (orig, self) =>
			{
				if (self.eatChunk != null && self.eatChunk.owner is Player player && player != null)
				{
					var cat = player.GetCat();
					if (cat != null && (cat.attuned || VoidSpace.IsVoided(player)))
					{
						self.eatChunk = null;
					}
				}
				orig(self);
			};
			On.DaddyCorruption.LittleLeg.Update += (orig, self, eu) =>
			{
				if (self.grabChunk != null && self.grabChunk.owner is Player player && player != null)
				{
					var cat = player.GetCat();
					if (cat != null && (cat.attuned || VoidSpace.IsVoided(player)))
					{
						self.grabChunk = null;
					}
				}
				orig(self, eu);
			};
			On.WormGrass.WormGrassPatch.InteractWithCreature += (orig, self, creatureAndPull) =>
			{
				AttunementAndVoidSpaceThingies.WormGrassPatch_InteractWithCreature(orig, self, creatureAndPull);
			};
			On.Player.NewRoom += Decorations.Recreate_Light;
			On.Player.CanMaulCreature += (orig, self, creature) =>
			{
				if (self.GetCat().attuned) return false;
				return orig(self, creature);
			};
			On.Player.SpearStick += (orig, self, weapon, dmg, chunk, appPos, dir) =>
			{
				if (VoidSpace.IsVoided(self))
				{
					weapon.firstChunk.vel = -weapon.firstChunk.vel * 0.75f;
					return false;
				}
				return orig(self, weapon, dmg, chunk, appPos, dir);
			};
			On.Player.Collide += (orig, self, other, myChunk, otherChunk) =>
			{
				if (VoidSpace.IsVoided(self)) return;
				else orig(self, other, myChunk, otherChunk);
			};
			On.Player.TerrainImpact += (orig, self, chunk, dir, speed, firstContact) =>
			{
				if (self.GetCat().attuned || VoidSpace.IsVoided(self)) return;
				else orig(self, chunk, dir, speed, firstContact);
			};
			On.Player.DeathByBiteMultiplier += (orig, self) =>
			{
				if (self.GetCat().attuned || VoidSpace.IsVoided(self)) return 0f;
				else return orig(self);
			};
			On.Player.Stun += (orig, self, t) =>
			{
				if (self.GetCat().attuned || VoidSpace.IsVoided(self)) return;
				else orig(self, t);
			};
		}

		public static class AttunementAndVoidSpaceThingies
		{
			private static bool wasSpecialKeyPressed = false;
			private static Dictionary<Player, int> VoidSpaceCooldown = new Dictionary<Player, int>();

			internal static void VoidSpawnGraphics_AddToContainer(On.VoidSpawnGraphics.orig_AddToContainer orig, VoidSpawnGraphics self, RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, FContainer newContatiner)
			{
				orig(self, sLeaser, rCam, newContatiner);
				if (self.owner.abstractPhysicalObject.world.game.StoryCharacter != DiversityEnums.SlugcatStatsName.Martyr) return;

				try
				{
					FContainer bodyContainer = rCam.ReturnFContainer("HUD");
					FContainer glowContainer = rCam.ReturnFContainer("HUD");
					FContainer effectContainer = rCam.ReturnFContainer("HUD");

					for (int i = 0; i < sLeaser.sprites.Length; i++)
					{
						sLeaser.sprites[i].RemoveFromContainer();

						if (i == self.GlowSprite) glowContainer.AddChild(sLeaser.sprites[i]);
						else if (i == self.EffectSprite && self.hasOwnGoldEffect) effectContainer.AddChild(sLeaser.sprites[i]);
						else bodyContainer.AddChild(sLeaser.sprites[i]);
					}
				}
				catch (System.Exception e) { Plugin.Logger?.Log(LogLevel.Warning, $"[Martyr] Error fixing VoidSpawn container: {e.Message}"); }
			}

			public static void VoidSpace_Update(Player self, bool eu)
			{
				if (!DiversityOptions.Voiding.Value) return;
				bool shouldActivate = false;
				if (ModManager.Watcher) shouldActivate = self.input[0].spec;
				else if (DiversityOptions.SpecialNoWatcher.Value != KeyCode.None) shouldActivate = Input.GetKey(DiversityOptions.SpecialNoWatcher.Value);
				else shouldActivate = self.input[0].pckp && self.input[0].thrw && self.input[0].y > 0;

				if (VoidSpaceCooldown.ContainsKey(self))
				{
					if (VoidSpaceCooldown[self] > 0) VoidSpaceCooldown[self]--;
					else VoidSpaceCooldown.Remove(self);
				}

				bool keyPressed = shouldActivate && !wasSpecialKeyPressed && !VoidSpaceCooldown.ContainsKey(self);
				wasSpecialKeyPressed = shouldActivate;

				if (keyPressed && self.KarmaCap == 9)
				{
					if (!VoidSpace.IsVoided(self))
					{
						VoidSpace.TryEnterVoidSpace(self);
						VoidSpaceCooldown[self] = 80;
					}
					else if (VoidSpace.IsVoided(self) && VoidSpace.VoidTimers[self] > 120f)
					{
						VoidSpace.ForceCleanupAllVoidEffects(self);
						VoidSpace.ExitVoidSpace(self);
						VoidSpaceCooldown[self] = 40;
						self.room?.game?.manager?.sideProcesses?.Add(new ImmediateCleanupProcess(self));
					}
				}

				VoidSpace.Update(self, eu);
			}

			public class ImmediateCleanupProcess : MainLoopProcess
			{
				private Player targetPlayer;
				private int framesToWait = 2;

				public ImmediateCleanupProcess(Player player) : base(null, ProcessManager.ProcessID.Game) { targetPlayer = player; }

				public override void Update()
				{
					framesToWait--;
					if (framesToWait <= 0) if (targetPlayer != null) VoidSpace.ForceFinalCleanup(targetPlayer);
				}

				public override void RawUpdate(float dt) { }
				public override void CommunicateWithUpcomingProcess(MainLoopProcess nextProcess) { }
			}

			public static void VoidSettings(Player self)
			{
				if (self == null || self.room == null || self.slugcatStats == null) return;

				var cat = self.GetCat();
				if (cat == null) return;

				try
				{
					AttunedGrabManager.Update(self, cat.attuned);
					bool Voided = VoidSpace.IsVoided(self);

					if (Voided || cat.attuned)
					{
						self.HypothermiaGain /= 0.1f;
						self.Hypothermia /= 0.1f;
					}
					if (ModManager.Watcher && (cat.attuned || Voided)) self.injectedPoison = 0f;
					self.Template.wormGrassImmune = cat.attuned || Voided;
					self.Template.daddyCorruptionImmune = cat.attuned || Voided;
					self.abstractCreature.tentacleImmune = cat.attuned || Voided;
					self.abstractCreature.HypothermiaImmune = cat.attuned || Voided;

					if (self.room.world.region.name == "SB" && self.room.world.game.cameras[0].room != null)
					{
						if (self.room.world.RoomToWorldPos(new Vector2(0f, 0f), self.room.world.game.cameras[0].room.abstractRoom.index).y < 10689f)
						{
							cat.MrtAttunementDuration = float.MaxValue;
						}
					}
				}
				catch (Exception ex)
				{
					Plugin.Logger?.LogError($"[VoidSettings] Error: {ex}");
				}
			}

			public static void Boosted_Stats(On.Player.orig_MovementUpdate orig, Player self, bool eu)
			{
				if (VoidSpace.IsVoided(self))
				{
					float originalRunSpeed = self.slugcatStats.runspeedFac;
					float originalClimbSpeed = self.slugcatStats.poleClimbSpeedFac;
					float originalCrawlSpeed = self.slugcatStats.corridorClimbSpeedFac;
					float originalWeight = self.slugcatStats.bodyWeightFac;
					float originalVisibility = self.slugcatStats.generalVisibilityBonus;
					float originalSwimBoost = self.slugcatStats.swimForceFac;
					float originalLoudness = self.slugcatStats.loudnessFac;
					float originalBreath = self.slugcatStats.lungsFac;
					float originalLungs = self.airInLungs;
					float originalJumpBoost = self.jumpBoost;
					float originalGravity = self.customPlayerGravity;

					self.slugcatStats.runspeedFac = VoidSpace.ModifiedStats.GetModifiedRunSpeed(self);
					self.slugcatStats.poleClimbSpeedFac = VoidSpace.ModifiedStats.GetModifiedClimbSpeed(self);
					self.slugcatStats.corridorClimbSpeedFac = VoidSpace.ModifiedStats.GetModifiedCrawlSpeed(self);
					self.slugcatStats.bodyWeightFac = VoidSpace.ModifiedStats.GetModifiedWeight(self);
					self.slugcatStats.generalVisibilityBonus = VoidSpace.ModifiedStats.GetModifiedVisibility(self);
					self.slugcatStats.swimForceFac = VoidSpace.ModifiedStats.GetModifiedSwimBoost(self);
					self.slugcatStats.loudnessFac = VoidSpace.ModifiedStats.GetModifiedLoudness(self);
					self.slugcatStats.lungsFac = VoidSpace.ModifiedStats.GetModifiedBreath(self);
					self.airInLungs = VoidSpace.ModifiedStats.GetModifiedLungs(self);
					self.jumpBoost = VoidSpace.ModifiedStats.GetModifiedJumpBoost(self);
					self.customPlayerGravity = VoidSpace.ModifiedStats.GetModifiedGraviity(self);

					orig(self, eu);

					self.slugcatStats.runspeedFac = originalRunSpeed;
					self.slugcatStats.poleClimbSpeedFac = originalClimbSpeed;
					self.slugcatStats.corridorClimbSpeedFac = originalCrawlSpeed;
					self.slugcatStats.bodyWeightFac = originalWeight;
					self.slugcatStats.generalVisibilityBonus = originalVisibility;
					self.slugcatStats.swimForceFac = originalSwimBoost;
					self.slugcatStats.loudnessFac = originalLoudness;
					self.slugcatStats.lungsFac = originalBreath;
					self.airInLungs = originalLungs;
					self.jumpBoost = originalJumpBoost;
					self.customPlayerGravity = originalGravity;
				}
				else if (self.GetCat().attuned)
				{
					float originalRunSpeed = self.slugcatStats.runspeedFac;
					float originalClimbSpeed = self.slugcatStats.poleClimbSpeedFac;
					float originalCrawlSpeed = self.slugcatStats.corridorClimbSpeedFac;
					float originalWeight = self.slugcatStats.bodyWeightFac;

					self.slugcatStats.runspeedFac = VoidSpace.ModifiedStats.GetModifiedRunSpeed(self);
					self.slugcatStats.poleClimbSpeedFac = VoidSpace.ModifiedStats.GetModifiedClimbSpeed(self);
					self.slugcatStats.corridorClimbSpeedFac = VoidSpace.ModifiedStats.GetModifiedCrawlSpeed(self);
					self.slugcatStats.bodyWeightFac = VoidSpace.ModifiedStats.GetModifiedWeight(self);

					orig(self, eu);

					self.slugcatStats.runspeedFac = originalRunSpeed;
					self.slugcatStats.poleClimbSpeedFac = originalClimbSpeed;
					self.slugcatStats.corridorClimbSpeedFac = originalCrawlSpeed;
					self.slugcatStats.bodyWeightFac = originalWeight;
				}
				else
				{
					orig(self, eu);
				}
			}

			public static void StopGrabbing_VerticalPoles(On.Player.orig_GrabVerticalPole orig, Player self)
			{
				var cat = self.GetCat();
				if (self.slugcatStats.name == DiversityEnums.SlugcatStatsName.Martyr && cat.attuned)
				{
					return;
				}

				orig(self);
				if (VoidSpace.IsVoided(self))
				{
					float originalClimbSpeed = self.slugcatStats.poleClimbSpeedFac;
					self.slugcatStats.poleClimbSpeedFac = VoidSpace.ModifiedStats.GetModifiedClimbSpeed(self);

					orig(self);

					self.slugcatStats.poleClimbSpeedFac = originalClimbSpeed;
				}
				else
				{
					orig(self);
				}
			}

			public static void FirecrackerPlantExplode_Stagger(On.FirecrackerPlant.orig_Explode orig, FirecrackerPlant self)
			{
				orig(self);
				for (int m = 0; m < self.room.physicalObjects.Length; m++)
				{
					foreach (PhysicalObject item in self.room.physicalObjects[m])
					{
						if (item is Player player && player.SlugCatClass == DiversityEnums.SlugcatStatsName.Martyr && !(VoidSpace.IsVoided(player) || player.GetCat().attuned))
						{
							var distance = Vector2.Distance(self.firstChunk.pos, player.firstChunk.pos);
							if (distance <= 1000f) (item as Player).SaintStagger(Mathf.RoundToInt(Mathf.Lerp(0f, 1200f, distance)));
						}
					}
				}
			}

			public static void FirecrackerPlantPop_Stagger(On.FirecrackerPlant.orig_PopLump orig, FirecrackerPlant self, int lmp)
			{
				orig(self, lmp);
				for (int m = 0; m < self.room.physicalObjects.Length; m++)
				{
					foreach (PhysicalObject item in self.room.physicalObjects[m])
					{
						if (item is Player player && player.SlugCatClass == DiversityEnums.SlugcatStatsName.Martyr && !(VoidSpace.IsVoided(player) || player.GetCat().attuned))
						{
							var distance = Vector2.Distance(self.firstChunk.pos, player.firstChunk.pos);
							if (distance <= 1000f) (item as Player).SaintStagger(Mathf.RoundToInt(Mathf.Lerp(0f, 200f, distance)));
						}
					}
				}
			}

			public static void SnurtlePop_Stagger(On.Snail.orig_Click orig, Snail self)
			{
				orig(self);
				for (int m = 0; m < self.room.physicalObjects.Length; m++)
				{
					foreach (PhysicalObject item in self.room.physicalObjects[m])
					{
						if (item is Player player && player.SlugCatClass == DiversityEnums.SlugcatStatsName.Martyr && !(VoidSpace.IsVoided(player) || player.GetCat().attuned))
						{
							var distance = Vector2.Distance(self.firstChunk.pos, player.firstChunk.pos);
							if (distance <= 1000f) (item as Player).SaintStagger(Mathf.RoundToInt(Mathf.Lerp(0f, 1500f, distance)));
						}
					}
				}
			}

			public static void WormGrassPatch_InteractWithCreature(object orig, object self, object creatureAndPull)
			{
				var critField = creatureAndPull.GetType().GetField("creature", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public);
				var crit = critField.GetValue(creatureAndPull) as Creature;

				if (!PerformCreatureChecks(crit)) orig.GetType().GetMethod("Invoke").Invoke(orig, new[] { self, creatureAndPull });
			}

			public static bool PerformCreatureChecks(Creature crit)
			{
				if (crit is not Player player) return false;

				if (player.slugcatStats.name == DiversityEnums.SlugcatStatsName.Martyr)
				{
					var martyrData = player.GetCat();
					if (martyrData.attuned) return true;

					if (player.isNPC)
					{
						foreach (var other in player.room?.game?.Players ?? new List<AbstractCreature>())
						{
							if (other.realizedCreature is Player carrier && carrier.slugcatStats.name == DiversityEnums.SlugcatStatsName.Martyr)
							{
								if (carrier.GetCat().attuned || VoidSpace.IsVoided(carrier))
								{
									if (carrier.slugOnBack.HasASlug && carrier.slugOnBack.slugcat == player) return true;
									foreach (var grasp in carrier.grasps)
									{
										if (grasp?.grabbed == player || (grasp?.grabbed is Creature gCrit &&
											gCrit.abstractCreature.creatureTemplate.type == MoreSlugcatsEnums.CreatureTemplateType.SlugNPC)) return true;
									}
								}
							}
						}
					}
				}

				foreach (var other in player.room?.game?.Players ?? new List<AbstractCreature>())
				{
					if (other.realizedCreature is Player otherPlayer)
					{
						var isCarried = (otherPlayer.slugOnBack.HasASlug && otherPlayer.slugOnBack.slugcat == crit);
						var isGrabbed = false;

						foreach (var grasp in otherPlayer.grasps)
						{
							if (grasp?.grabbed == crit || (grasp?.grabbed is Creature gCrit &&
								gCrit.abstractCreature.creatureTemplate.type == MoreSlugcatsEnums.CreatureTemplateType.SlugNPC))
							{
								isGrabbed = true;
								break;
							}
						}
						if ((isCarried || isGrabbed) && otherPlayer.slugcatStats.name == DiversityEnums.SlugcatStatsName.Martyr)
						{
							var data = otherPlayer.GetCat();
							if (data.attuned) return true;
						}
					}
				}
				foreach (var other in player.room?.game?.Players ?? new List<AbstractCreature>())
				{
					if (other.realizedCreature is Player carrier)
					{
						var carried = carrier.slugOnBack.HasASlug && carrier.slugOnBack.slugcat == player;
						var grabbed = false;

						foreach (var grasp in carrier.grasps)
						{
							if (grasp?.grabbed == player)
							{
								grabbed = true;
								break;
							}
						}
						if ((carried || grabbed) && player.slugcatStats.name == DiversityEnums.SlugcatStatsName.Martyr)
						{
							var martyrData = player.GetCat();
							if (martyrData.attuned || VoidSpace.IsVoided(player)) return true;
						}
					}
				}

				return false;
			}
		}

		public static class AttunementSystem
		{
			public static void Attunement(Player self)
			{
				if (!DiversityOptions.Attunement.Value) return;
				var cat = self.GetCat();
				if (cat == null) return;
				if (self?.slugcatStats?.name == DiversityEnums.SlugcatStatsName.Martyr)
				{
					UpdateAttunedReadyState(self, cat);
					if (cat.attuned)
					{
						UpdateAttunedPhysics(self, cat);
						return;
					}
				}
			}

			private static void UpdateAttunedPhysics(Player self, PlayerEx.Cat cat)
			{
				Vector2 pos = self.mainBodyChunk?.pos ?? Vector2.zero;
				Vector2 pos2 = self.firstChunk?.pos ?? pos;

				if (cat.MrtAttunementCountdown > 0f)
				{
					cat.MrtAttunementCountdown -= 1f;
					cat.MrtAttunementDuration += 1f;
					cat.attuned = false;
					cat.readyToAttune = false;
					return;
				}

				if (cat.MtrJumpCooldown <= 0f && cat.jumpPressed) cat.MtrJumpCooldown = 20f;
				else if (cat.MtrJumpCooldown > 0f) cat.MtrJumpCooldown -= 1f;

				if (self.room != null) UpdateAttunedEffects(self, cat, pos);
				ApplyZeroGravityPhysics(self, cat);
				HandleSmoothSurfaceRepulsion(self);
				HandleAttunedInteractions(self, cat, pos2);

				if (cat.attuned && self.KarmaCap == 9)
				{
					cat.MrtAttunementDuration -= 1f;
					if (cat.MrtAttunementDuration <= 0f) ExitAttunedMode(self, cat, pos);
				}
			}

			private static void ApplyZeroGravityPhysics(Player self, PlayerEx.Cat cat)
			{
				Vector2 inputDir = new Vector2(self.input[0].x, self.input[0].y);
				bool hasInput = inputDir.sqrMagnitude > 0.0001f;
				Vector2 inputNorm = hasInput ? inputDir.normalized : Vector2.zero;

				self.customPlayerGravity = 0f;
				typeof(Player).GetProperty("gravity", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.SetValue(self, 0f);
				typeof(Player).GetProperty("airFriction", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.SetValue(self, 0f);
				typeof(Player).GetProperty("waterFriction", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.SetValue(self, 1f);
				self.animation = Player.AnimationIndex.ZeroGSwim;

				bool inVoidSea = self.room != null && self.inVoidSea;
				float voidSeaBoost = inVoidSea ? 15f : 1f;

				if (!hasInput) cat.MtrSwimForce = Mathf.Lerp(cat.MtrSwimForce, 0f, 0.1f);

				if (Mathf.Abs(inputDir.x) > 0.01f)
				{
					float turnFactor = 0.8f;
					float turnImpulse = Mathf.Sign(inputDir.x) * turnFactor * Mathf.Clamp01(cat.MtrSwimForce);

					self.bodyChunks[0].vel = Vector2.Lerp(self.bodyChunks[0].vel, self.bodyChunks[0].vel + new Vector2(turnImpulse, 0f), 0.3f);
					self.bodyChunks[1].vel = Vector2.Lerp(self.bodyChunks[1].vel, self.bodyChunks[1].vel - new Vector2(turnImpulse * 0.2f, 0f), 0.2f);
				}

				if (self.Submersion <= 0.15f)
				{
					if (hasInput)
					{
						float targetSwimForce = 0.6f + Mathf.InverseLerp(0f, 1f, inputDir.magnitude) * 0.4f;
						cat.MtrSwimForce = Mathf.Lerp(cat.MtrSwimForce, targetSwimForce, 0.15f);
						Vector2 targetVelocity = inputNorm * 25f * cat.MtrSwimForce;

						for (int i = 0; i < self.bodyChunks.Length; i++)
						{
							float influence = (i == 0) ? 0.4f : 0.3f;
							Vector2 currentVel = self.bodyChunks[i].vel;
							Vector2 newVel = Vector2.Lerp(currentVel, targetVelocity, influence);

							self.bodyChunks[i].vel = newVel;
						}

						Vector2 bodyAlignment = Custom.DirVec(self.bodyChunks[1].pos, self.bodyChunks[0].pos);
						float alignmentStrength = 3.3f * cat.MtrSwimForce;
						self.bodyChunks[0].vel = Vector2.Lerp(self.bodyChunks[0].vel, self.bodyChunks[0].vel + bodyAlignment * alignmentStrength, 0.4f);
					}
					else for (int i = 0; i < self.bodyChunks.Length; i++) self.bodyChunks[i].vel *= 0.8f;
				}
				else
				{
					bool jumpPressed = self.input[0].jmp && !self.input[1].jmp;
					if (jumpPressed)
					{
						float boostForce = 16f * (1f + self.jumpBoost) * voidSeaBoost;

						for (int i = 0; i < self.bodyChunks.Length; i++) self.bodyChunks[i].vel += inputNorm * boostForce * ((i == 0) ? 1.0f : 0.6f);

						self.room?.AddObject(new ShockWave(self.mainBodyChunk.pos, 60f, 0.003f, 6, false));
						self.room?.PlaySound(SoundID.Vulture_Jets_Air_Brake, self.mainBodyChunk.pos, 1f, 1.2f);
					}

					if (hasInput)
					{
						float targetSwimForce = 0.8f + Mathf.InverseLerp(0f, 1f, inputDir.magnitude) * 0.6f;
						cat.MtrSwimForce = Mathf.Lerp(cat.MtrSwimForce, targetSwimForce, 0.2f);

						Vector2 acceleration = inputNorm * 2.2f * cat.MtrSwimForce * voidSeaBoost;

						self.bodyChunks[0].vel += acceleration * 1.1f;
						self.bodyChunks[1].vel += acceleration * 0.7f;
					}
					else for (int i = 0; i < self.bodyChunks.Length; i++) self.bodyChunks[i].vel *= 0.8f;

					foreach (var chunk in self.bodyChunks)
					{
						float maxSpeed = inVoidSea ? 50f : 12f;
						if (chunk.vel.magnitude > maxSpeed) chunk.vel = chunk.vel.normalized * maxSpeed;
					}
				}

				foreach (var chunk in self.bodyChunks)
				{
					float maxSpeed = (self.Submersion > 0f) ? (inVoidSea ? 50f : 8f) : 12f;
					if (chunk.vel.magnitude > maxSpeed) chunk.vel = chunk.vel.normalized * maxSpeed;
				}

				HandleSmoothSurfaceRepulsion(self);
			}

			private static void HandleSmoothSurfaceRepulsion(Player self)
			{
				float repelStrength = 1.5f;

				for (int i = 0; i < self.bodyChunks.Length; i++)
				{
					var chunk = self.bodyChunks[i];

					if (chunk.ContactPoint.y < 0 && chunk.vel.y < 0.5f)
					{
						chunk.vel.y = Mathf.Lerp(chunk.vel.y, repelStrength, 0.3f);
					}
					if (chunk.ContactPoint.y > 0 && chunk.vel.y > -0.5f)
					{
						chunk.vel.y = Mathf.Lerp(chunk.vel.y, -repelStrength, 0.3f);
					}
					if (chunk.ContactPoint.x != 0)
					{
						float wallRepel = -chunk.ContactPoint.x * repelStrength * 0.7f;
						chunk.vel.x = Mathf.Lerp(chunk.vel.x, wallRepel, 0.2f);
					}
				}
			}

			private static void UpdateAttunedEffects(Player self, PlayerEx.Cat cat, Vector2 pos)
			{
				if (cat.Wave == null)
				{
					cat.Wave = new ShockWave(pos, 100f, 0.002f, (int)cat.MrtAttunementDuration / 3, true);
					self.room.AddObject(cat.Wave);
				}
				if (cat.Wave != null)
				{
					cat.Wave.pos = self.mainBodyChunk.pos;
					float pulse = Mathf.PerlinNoise(Time.time * 0.75f, 1f);
					typeof(ShockWave).GetField("size", BindingFlags.NonPublic | BindingFlags.Instance)?.SetValue(cat.Wave, 320f + pulse * 5f);
					typeof(ShockWave).GetField("intensity", BindingFlags.NonPublic | BindingFlags.Instance)?.SetValue(cat.Wave, 0.002f + pulse * 0.25f);
				}

				if (cat.Ripple == null)
				{
					cat.Ripple = new GhostRipple(self.mainBodyChunk.pos, 320f * 3.5f, 0.2f, 1f, true);
					self.room.AddObject(cat.Ripple);
				}
				if (cat.Ripple != null)
				{
					float pulse = Mathf.PerlinNoise(Time.time * 0.75f, 1f);
					cat.Ripple.pos = self.mainBodyChunk.pos;
					cat.Ripple.baseRad = 320f * 3.5f + pulse * 15f;
				}

				if (cat.attuneLoop == null || cat.attuneLoop.sound != SoundID.Reds_Illness_LOOP)
				{
					if (cat.attuneLoop != null)
					{
						cat.attuneLoop.emitter.alive = false;
						cat.attuneLoop = null;
					}
					cat.attuneLoop = new ChunkDynamicSoundLoop(self.mainBodyChunk);
					cat.attuneLoop.sound = SoundID.Reds_Illness_LOOP;
					cat.attuneLoop.Volume = 0f;
					cat.attuneLoop.Pitch = 1f;
				}
				if (cat.attuneLoop != null)
				{
					cat.attuneLoop.Update();
					cat.attuneLoop.Volume = Mathf.Min(0.3f, cat.attuneLoop.Volume + 0.02f);
					float noise = Mathf.PerlinNoise(Time.time * 0.5f, 0f);
					float offset = Mathf.Lerp(-0.1f, 0.1f, noise);
					cat.attuneLoop.Pitch = 1f + offset;
				}

				if (self.Submersion > 0.5f)
				{
					self.airInLungs = Mathf.Clamp(self.airInLungs + 0.05f, 0f, 1f);
					for (int i = 0; i < 5; i++)
					{
						Vector2 offset = Custom.DegToVec(Random.value * 360f) * Random.Range(10f, 50f);
						Vector2 bubblePos = pos + offset;
						Vector2 bubbleVel = offset.normalized * 2f;
						self.room?.AddObject(new HelpingHand.Bubbles(bubblePos, bubbleVel, false, false));
					}
				}
			}

			private static void HandleAttunedInteractions(Player self, PlayerEx.Cat cat, Vector2 center)
			{
				List<Weapon> weaponsToPush = new List<Weapon>();

				if (self.room?.physicalObjects != null)
				{
					for (int m = 0; m < self.room.physicalObjects.Length; m++)
					{
						var bucket = self.room.physicalObjects[m];
						if (bucket == null) continue;

						for (int n = 0; n < bucket.Count; n++)
						{
							PhysicalObject obj = bucket[n];
							if (obj == null || obj == self) continue;
							if (obj.firstChunk == null) continue;

							float dist = Custom.Dist(center, obj.firstChunk.pos);
							if (dist > 200f) continue;

							if (obj is Creature creature)
							{
								if (ShouldSkipCreatureInteraction(self, creature)) continue;

								if (creature.firstChunk != null)
								{
									Vector2 pushDir = (creature.firstChunk.pos - center).normalized;
									creature.firstChunk.vel += pushDir * 30f;
								}
							}
							else if (obj is Weapon weapon && weapon.mode == Weapon.Mode.Thrown)
							{
								if (weapon.thrownBy == self) continue;
								weaponsToPush.Add(weapon);
							}
							else if (obj is Oracle || obj is Overseer || obj is VoidSpawn) continue;
						}
					}
				}

				PushWeapons(self, center, weaponsToPush);
			}

			private static bool ShouldSkipCreatureInteraction(Player self, Creature creature)
			{
				if (creature is Player && ModManager.CoopAvailable && !Custom.rainWorld.options.friendlyFire) return true;
				if (creature.Template.type == MoreSlugcatsEnums.CreatureTemplateType.SlugNPC) return true;

				if (creature.grabbedBy != null) foreach (var grasp in creature.grabbedBy) if (grasp?.grabber == self) return true;
				if (self.grabbedBy != null) foreach (var grasp in self.grabbedBy) if (grasp?.grabber == creature) return true;

				if (creature is Overseer) return true;

				return false;
			}

			private static void UpdateAttunedReadyState(Player self, PlayerEx.Cat cat)
			{
				if (!cat.attuned)
				{
					if (cat.Ripple != null)
					{
						cat.Ripple.StartFadeOut(0.2f);
						cat.Ripple = null;
					}
					if (cat.Wave != null)
					{
						cat.Wave.RemoveFromRoom();
						cat.Wave.Destroy();
						cat.Wave = null;
					}
					if (cat.attuneLoop != null)
					{
						cat.attuneLoop.Update();
						cat.attuneLoop.Volume = Mathf.Max(0f, cat.attuneLoop.Volume - 0.005f);
						if (cat.attuneLoop.Volume <= 0f)
						{
							cat.attuneLoop.emitter.alive = false;
							cat.attuneLoop = null;
						}
					}
				}

				if (cat.MrtAttunementCountdown > 0f)
				{
					cat.MrtAttunementCountdown -= 1f;
					cat.MrtAttunementDuration += 1f;
					cat.attuned = false;
					cat.readyToAttune = false;
					return;
				}

				cat.readyToAttune = cat.MrtAttunementCountdown == 0f && self.KarmaCap == 9;

				if (cat.readyToAttune && self.wantToJump > 0 && self.input[0].pckp)
				{
					cat.attuned = true;
					cat.MrtAttunementDuration = HowLongAttunementDuration(self) + DiversityOptions.Reinforced_karma_bonus.Value;
					self.Blink(cat.MrtAttunementDuration > 0 ? 80 : 0);
				}
			}

			private static void ExitAttunedMode(Player self, PlayerEx.Cat cat, Vector2 pos)
			{
				cat.attuned = false;
				cat.MrtAttunementCountdown = HowLongAttunementCooldown(self);

				if (self.room != null)
				{
					self.room.PlaySound(SoundID.Overseer_Image_Big_Flicker, pos, 1f, 0.85f);
					self.room.PlaySound(SoundID.Slugcat_Ghost_Appear, pos, 1f, 1f);
					self.room.PlaySound(MoreSlugcatsEnums.MSCSoundID.Ghost_Ping_Base, pos, 0.5f, 0.85f);
				}
			}

			private static float HowLongAttunementCooldown(Player self)
			{
				var session = self.room?.game?.GetStorySession.saveState.deathPersistentSaveData.karma;

				if (session <= 4) return 240f;
				if (session == 5) return 220f;
				if (session == 6) return 200f;
				if (session == 7) return 180f;
				if (session == 8) return 160f;
				if (session == 9) return 140f;

				return 240f;
			}
			private static float HowLongAttunementDuration(Player self)
			{
				var session = self.room?.game?.GetStorySession.saveState.deathPersistentSaveData.karma;

				if (session == 0) return DiversityOptions.First_karma_attunement.Value;
				if (session == 1) return DiversityOptions.Second_karma_attunement.Value;
				if (session == 2) return DiversityOptions.Third_karma_attunement.Value;
				if (session == 3) return DiversityOptions.Fourth_karma_attunement.Value;
				if (session == 4) return DiversityOptions.Fifth_karma_attunement.Value;
				if (session == 5) return DiversityOptions.Sixth_karma_attunement.Value;
				if (session == 6) return DiversityOptions.Seventh_karma_attunement.Value;
				if (session == 7) return DiversityOptions.Eighth_karma_attunement.Value;
				if (session == 8) return DiversityOptions.Nineth_karma_attunement.Value;
				if (session == 9) return DiversityOptions.Tenth_karma_attunement.Value;

				return self.room.game.GetStorySession.saveState.deathPersistentSaveData.reinforcedKarma ? 250f : 150f;
			}
		}

		public static class FreezeSystem
		{
			private static Dictionary<Player, SlowDownEffect> activeSlowDowns = new Dictionary<Player, SlowDownEffect>();

			public static void Freeze_Ability(Player self)
			{
				if (self == null) return;
				if (self.slugcatStats == null) return;
				if (self.slugcatStats.name != DiversityEnums.SlugcatStatsName.Martyr) return;

				var playerEx = self.GetCat();
				if (playerEx == null) return;

				if (playerEx.MrtFreezeCountdown > 0)
				{
					playerEx.MrtFreezeCountdown--;
					playerEx.CanFreeze = false;
					return;
				}

				if (self.KarmaCap == 9 && DiversityOptions.Freezing.Value)
				{
					if (self.input != null && self.input.Length > 0 && self.input[0].thrw && self.input[0].pckp && playerEx.MrtFreezeCountdown == 0)
					{
						playerEx.MrtFreezeCountdown = self.room.game.GetStorySession.saveState.deathPersistentSaveData.reinforcedKarma ? 120f : 200f;
						self.gourmandExhausted = true;
						playerEx.CanFreeze = true;
						self.Blink(25);

						FlashEffect(self);

						if (self.room == null) return;

						List<Weapon> listWeapon = new List<Weapon>();
						Vector2 pos2 = self.firstChunk != null ? self.firstChunk.pos : Vector2.zero;

						for (int pi = 0; pi < self.room.physicalObjects.Length; pi++)
						{
							var bucket = self.room.physicalObjects[pi];
							if (bucket == null) continue;
							for (int oi = 0; oi < bucket.Count; oi++)
							{
								var obj = bucket[oi];
								if (obj == null) continue;

								if (obj is Weapon weapon)
								{
									if (weapon.mode == Weapon.Mode.Thrown && Custom.Dist(pos2, weapon.firstChunk.pos) < 300f)
									{
										if (!listWeapon.Contains(weapon)) listWeapon.Add(weapon);
									}
								}

								if (obj is Creature creature && !creature.dead)
								{
									float dist = Custom.Dist(pos2, creature.firstChunk.pos);
									if (dist < 250f && (dist < 150f || self.room.VisualContact(self.abstractCreature.pos, creature.abstractCreature.pos)))
									{
										if (creature == self || creature is Player || creature.Template.type == MoreSlugcatsEnums.CreatureTemplateType.SlugNPC) continue;
										if (!(Custom.Dist(pos2, creature.firstChunk.pos) < 200f) || (!(Custom.Dist(pos2, creature.firstChunk.pos) < 60f) &&
											 !self.room.VisualContact(creature.abstractCreature.pos, creature.abstractCreature.pos))) continue;

										self.room.socialEventRecognizer.WeaponAttack(null, self, creature, true);
										creature.SetKillTag(self.abstractCreature);
										creature.firstChunk.vel = Custom.DegToVec(Custom.AimFromOneVectorToAnother(pos2, creature.firstChunk.pos)) * 30f;

										creature.Stun(200);
										float totalHP = HelpingHand.HelperMethods.CalculateRealHP(creature, 0, Creature.DamageType.None, creature.firstChunk, Vector2.zero);
										float remainingHP = HelpingHand.HelperMethods.CalculateRealHP(creature, 0, Creature.DamageType.None, creature.firstChunk, Vector2.zero);
										Plugin.Logger?.Log(LogLevel.Debug, $"Stunned {creature.Template.type}. HP left: {remainingHP:F2}/{totalHP:F2} spears");

										if (creature is Scavenger scav) scav.HeavyStun(80);

										if (HelpingHand.HelperMethods.ThreatAsesser.IsElectric(creature) || HelpingHand.HelperMethods.ThreatAsesser.IsRotten(creature))
										{
											creature.Violence(creature.firstChunk, new Vector2?(Vector2.zero), creature.firstChunk, null, Creature.DamageType.Blunt, 5f, 70f);
											float totalHP1 = HelpingHand.HelperMethods.CalculateRealHP(creature, 1f, Creature.DamageType.Blunt, creature.firstChunk, Vector2.zero);
											float remainingHP1 = HelpingHand.HelperMethods.CalculateRealHP(creature, 1f, Creature.DamageType.Blunt, creature.firstChunk, Vector2.zero);
											Plugin.Logger?.Log(LogLevel.Debug, $"Hit {creature.Template.type}. HP left: {remainingHP1:F2}/{totalHP1:F2} spears");
											self.room.socialEventRecognizer.WeaponAttack(null, self, creature, true);
											creature.SetKillTag(creature.abstractCreature);
										}
										creature.abstractCreature.abstractAI.GoToDen();
										creature.abstractCreature.ignoreCycle = true;

										if (creature is Scavenger sc && sc.AI != null)
										{
											sc.AI.noiseReactDelay += 5;
											sc.AI.scared = Mathf.Min(1f, sc.AI.scared + 0.2f);
											sc.AI.agitation = Mathf.Min(1f, sc.AI.agitation + 0.2f);
											sc.AI.discomfortWithOtherCreatures = Mathf.Min(1f, sc.AI.discomfortWithOtherCreatures + 0.2f);
											sc.AI.stranded = true;
											Plugin.Logger?.Log(LogLevel.Debug, $"Scavenger type: {creature.Template.type} is now confused!");
										}
										if (creature is Lizard lizard2 && lizard2.AI != null)
										{
											if (lizard2.AI.friendTracker.friend != null) return;
											lizard2.AI.fear *= 0.8f;
											lizard2.AI.hunger /= 0.5f;
											lizard2.AI.focusCreature = null;
											Plugin.Logger?.Log(LogLevel.Debug, $"Lizard type: {creature.Template.type} is now confused!");
										}
									}
								}
							}
						}

						PushWeapons(self, pos2, listWeapon);

						for (int ui = 0; ui < self.room.updateList.Count; ui++)
						{
							var upd = self.room.updateList[ui];
							if (upd is LocustSystem locust)
							{
								locust.KillInRadius(pos2, 200f);
								locust.AddAvoidancePoint(pos2, 400f, 20);
							}
							else if (upd is SporePlant spore) spore.PuffBallSpores(pos2, 150f);
							else if (upd is SporePlant.AttachedBee bee) if (Custom.DistLess(pos2, bee.firstChunk.pos, 150f)) bee.life -= 0.5f;
						}
					}
				}
			}

			private class SlowDownEffect
			{
				public Player player;
				public int timer;
				public float originalGravity;
				public Vector2 originalVelocity;
				public int duration;
				public bool floatUpward;

				public SlowDownEffect(Player p, int dur, bool up)
				{
					player = p;
					duration = dur;
					timer = dur;
					floatUpward = up;
					originalGravity = p.customPlayerGravity;
					originalVelocity = p.firstChunk.vel;
					p.customPlayerGravity *= 0.1f;
					p.firstChunk.vel *= 0.2f;
					if (p.bodyChunks.Length > 1) p.bodyChunks[1].vel *= 0.2f;
					if (floatUpward)
					{
						for (int i = 0; i < player.bodyChunks.Length; i++)
						{
							player.bodyChunks[i].vel.y = Mathf.Abs(Mathf.Sin((float)duration / 40f));
						}
					}
				}

				public void Update()
				{
					timer--;

					float progress = (float)timer / duration;
					player.customPlayerGravity = Mathf.Lerp(originalGravity, originalGravity * 0.1f, progress);

					if (timer <= 0)
					{
						player.customPlayerGravity = originalGravity;
						activeSlowDowns.Remove(player);
					}
				}
			}

			public static void FlashEffect(Player self)
			{
				if (self.room == null) return;

				Vector2 flashPos = self.firstChunk.pos;
				var room = self.room;
				bool isFalling = self.firstChunk.vel.y < -2f && self.upperBodyFramesOffGround > 2;

				room.AddObject(new ShockWave(flashPos, 320f, 0.005f, 50));
				room.PlaySound(MoreSlugcatsEnums.MSCSoundID.Ghost_Ping_Start, 0f, 0.5f, 1f + UnityEngine.Random.value * 0.5f);
				room.PlaySound(MoreSlugcatsEnums.MSCSoundID.Ghost_Ping_Base, 0f, 0.4f, 1f);
				room.PlaySound(MoreSlugcatsEnums.MSCSoundID.Ghost_Ping_Base, 0f, 0.4f, 1f);
				room.AddObject(new EnhancedVoidSpawnAbsorptionCircle(flashPos, 20f, 10f, Color.yellow, Color.yellow, 2f, true));

				for (int i = 0; i < 50; i++)
				{
					Vector2 offset = Custom.RNV() * Random.Range(20f, 100f);
					self.room.AddObject(new ExplosionSpikes(room, flashPos + offset, 7, 150f, 50f, 5f, 5f, Color.cyan));
				}
				if (isFalling) ApplySlowDown(self, 120);
			}

			private static void ApplySlowDown(Player player, int duration)
			{
				if (activeSlowDowns.ContainsKey(player))
				{
					activeSlowDowns[player].timer = duration;
				}
				else
				{
					activeSlowDowns[player] = new SlowDownEffect(player, duration, player.input[0].y > 0);
				}

				player.room.PlaySound(SoundID.HUD_Food_Meter_Fill_Plop_A, 0f, 0.5f, 0.75f);
			}

			public static void UpdateSlowDowns()
			{
				var playersToUpdate = activeSlowDowns.Keys.ToList();
				foreach (var player in playersToUpdate)
				{
					if (player.slatedForDeletetion || player.room == null)
					{
						activeSlowDowns.Remove(player);
						continue;
					}
					activeSlowDowns[player].Update();
				}
			}
		}

		public static class Decorations
		{
			public static void SetLightColor(object lightObj, Color c)
			{
				if (lightObj == null) return;
				var t = lightObj.GetType();

				// try property "setColor"
				var prop = t.GetProperty("setColor", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
				if (prop != null && prop.PropertyType == typeof(Color))
				{
					prop.SetValue(lightObj, c, null);
					return;
				}
				// field "setColor"
				var field = t.GetField("setColor", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
				if (field != null && field.FieldType == typeof(Color))
				{
					field.SetValue(lightObj, c);
					return;
				}
				// property/field "color"
				prop = t.GetProperty("color", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
				if (prop != null && prop.PropertyType == typeof(Color))
				{
					prop.SetValue(lightObj, c, null);
					return;
				}
				field = t.GetField("color", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
				if (field != null && field.FieldType == typeof(Color))
				{
					field.SetValue(lightObj, c);
					return;
				}
			}
			public static void Recreate_Light(On.Player.orig_NewRoom orig, Player self, Room newRoom)
			{
				orig(self, newRoom);
				if (self.slugcatStats.name != DiversityEnums.SlugcatStatsName.Martyr) return;

				var playerEx = self.GetCat();
				if (VoidSpace.IsVoided(self)) VoidSpace.OnPlayerChangedRoom(self);

				if (playerEx.martyrGlowGraphics != null)
				{
					try
					{
						playerEx.martyrGlowGraphics.Destroy();
						playerEx.martyrGlowGraphics.room?.RemoveObject(playerEx.martyrGlowGraphics);
					}
					catch { }
					playerEx.martyrGlowGraphics = null;
				}

				if (playerEx.holyExtraLight != null)
				{
					try
					{
						playerEx.holyExtraLight.Destroy();
						playerEx.holyExtraLight.room?.RemoveObject(playerEx.holyExtraLight);
					}
					catch { }
					playerEx.holyExtraLight = null;
				}

				if (playerEx.holyGlow != null)
				{
					try
					{
						playerEx.holyGlow.Destroy();
						playerEx.holyGlow.room?.RemoveObject(playerEx.holyGlow);
					}
					catch { }
					playerEx.holyGlow = null;
				}

				if (playerEx.Wave != null)
				{
					try { playerEx.Wave.Destroy(); playerEx.Wave.room?.RemoveObject(playerEx.Wave); } catch { }
					playerEx.Wave = null;
				}

				if (playerEx.Ripple != null)
				{
					try { playerEx.Ripple.Destroy(); playerEx.Ripple.room?.RemoveObject(playerEx.Ripple); } catch { }
					playerEx.Ripple = null;
				}
			}

			public static void Karma_Glow(Player self)
			{
				if (self == null) return;
				if (self.slugcatStats == null) return;
				if (self.slugcatStats.name != DiversityEnums.SlugcatStatsName.Martyr) return;

				var playerEx = self.GetCat();
				if (playerEx == null) return;

				Vector2 headPos;
				var pg = self.graphicsModule as PlayerGraphics;
				if (pg != null && pg.head != null) headPos = pg.head.pos;
				else if (self.mainBodyChunk != null) headPos = self.mainBodyChunk.pos;
				else headPos = Vector2.zero;

				Color HaloColor = RainWorld.SaturatedGold;
				Color HaloExtraColor = new Color(0.3f, 0.6f, 1f);
				Vector2 pos = self.mainBodyChunk != null ? self.mainBodyChunk.pos : Vector2.zero;

				RoomCamera cam = null;
				if (self.room != null && self.room.game != null && self.room.game.cameras != null)
				{
					for (int i = 0; i < self.room.game.cameras.Length; i++)
					{
						var c = self.room.game.cameras[i];
						if (c != null && c.room == self.room)
						{
							cam = c;
							break;
						}
					}
				}

				float localDarkness = 0f;
				if (self.room != null)
				{
					if (cam != null)
					{
						try { localDarkness = self.room.DarknessOfPoint(cam, headPos); }
						catch { localDarkness = Mathf.InverseLerp(0.2f, 1f, self.room.Darkness(headPos)); }
					}
					else localDarkness = Mathf.InverseLerp(0.2f, 1f, self.room.Darkness(headPos));
				}

				localDarkness = Mathf.Clamp01(localDarkness);

				if (self.Karma >= 5 && DiversityOptions.Glow_body.Value)
				{
					if (playerEx.holyGlow == null && self.room != null && pg != null && pg.head != null)
					{
						playerEx.holyGlow = new LightSource(headPos, false, HaloColor, self);
						if (self.room != null && playerEx.holyGlow.room == null)
						{
							try { self.room.AddObject(playerEx.holyGlow); } catch { }
						}
						playerEx.holyGlowRad = 320f;
						playerEx.holyGlowAlpha = 0f;
						playerEx.holyGlow.affectedByPaletteDarkness = 0f;
					}

					if (playerEx.holyGlow != null)
					{
						playerEx.holyGlow.setPos = headPos;
						SetLightColor(playerEx.holyGlow, HaloColor);
						playerEx.holyGlow.setRad = playerEx.holyGlowRad;
						float glowTargetAlpha = Mathf.Lerp(0.2f, 0.8f, Mathf.InverseLerp(5f, 9f, self.Karma));
						playerEx.holyGlowAlpha = Mathf.Lerp(playerEx.holyGlowAlpha, glowTargetAlpha, 0.08f);
						float minVis = 0.12f;
						float finalAlpha = Mathf.Lerp(minVis, playerEx.holyGlowAlpha, localDarkness);
						playerEx.holyGlow.setAlpha = Mathf.Clamp01(finalAlpha);
						playerEx.holyGlow.affectedByPaletteDarkness = 0f;
					}
				}
				else CleanupLight(ref playerEx.holyGlow);

				if (self.KarmaCap == 9 && DiversityOptions.Glow_halo.Value)
				{
					if (playerEx.martyrGlowGraphics == null && self.room != null)
					{
						playerEx.martyrGlowGraphics = new MartyrGlowGraphics(self);
						self.room.AddObject(playerEx.martyrGlowGraphics);

						foreach (var cam2 in self.room.game.cameras)
						{
							if (cam2.room == self.room)
							{
								var sLeaser = new RoomCamera.SpriteLeaser(playerEx.martyrGlowGraphics, cam2);
								playerEx.martyrGlowGraphics.InitiateSprites(sLeaser, cam2);
								cam2.NewObjectInRoom(playerEx.martyrGlowGraphics);
							}
						}
					}

					if (playerEx.martyrGlowGraphics != null)
					{
						playerEx.martyrGlowGraphics.glowColor = HaloColor;
						playerEx.martyrGlowGraphics.glowRadius = 100f;
						playerEx.martyrGlowGraphics.glowAlpha = 1f;
					}

					if (playerEx.holyExtraLight == null && self.room != null && pg != null && pg.head != null)
					{
						playerEx.holyExtraLight = new LightSource(headPos, false, HaloExtraColor, self);
						if (self.room != null && playerEx.holyExtraLight.room == null)
						{
							try { self.room.AddObject(playerEx.holyExtraLight); } catch { }
						}
						playerEx.holyExtraLightRad = 50f;
						playerEx.holyExtraLightAlpha = 0.3f;
						playerEx.holyExtraLight.affectedByPaletteDarkness = 0f;
						playerEx.holyExtraLight.flat = true;
					}

					if (playerEx.holyExtraLight != null)
					{
						playerEx.holyExtraLight.setPos = headPos;
						SetLightColor(playerEx.holyExtraLight, HaloExtraColor);

						playerEx.holyExtraLightRad = 100f;
						playerEx.holyExtraLight.setRad = playerEx.holyExtraLightRad;
						playerEx.holyExtraLight.setAlpha = 0.15f;
						playerEx.holyExtraLight.affectedByPaletteDarkness = 0f;
						playerEx.holyExtraLight.flat = true;
					}
				}
				else
				{
					CleanupExtraLight(ref playerEx.martyrGlowGraphics);
					CleanupLight(ref playerEx.holyExtraLight);
				}
			}

			private static void CleanupExtraLight(ref MartyrGlowGraphics light)
			{
				if (light != null)
				{
					try
					{
						light.Destroy();
						if (light.room != null) light.room.RemoveObject(light);
					}
					catch { }
					light = null;
				}
			}
			private static void CleanupLight(ref LightSource light)
			{
				if (light != null)
				{
					try
					{
						light.Destroy();
						if (light.room != null) light.room.RemoveObject(light);
					}
					catch { }
					light = null;
				}
			}
		}

		private static void Saint_CantKillMartyr(ILContext il)
		{
			ILCursor iLCursor = new ILCursor(il);
			iLCursor.TryGotoNext(MoveType.After,
				(Instruction i) => i.MatchLdcI4(1),
				(Instruction i) => i.MatchStloc(15),
				(Instruction i) => i.MatchLdloc(18),
				(Instruction i) => i.MatchIsinst<Creature>());

			ILLabel iLLabel = iLCursor.DefineLabel();
			ILLabel iLLabel2 = iLCursor.DefineLabel();
			iLCursor.Emit(OpCodes.Dup);
			iLCursor.EmitDelegate<Func<Creature, bool>>((Creature self) => self is Player player2);
			iLCursor.Emit(OpCodes.Brtrue_S, iLLabel);
			iLCursor.TryGotoNext(MoveType.After, (Instruction i) => i.MatchCallvirt<Creature>("Die"));
			iLCursor.Emit(OpCodes.Br, iLLabel2);
			iLCursor.MarkLabel(iLLabel);
			iLCursor.Emit(OpCodes.Pop);
			iLCursor.Emit(OpCodes.Ldloc, 18);
			iLCursor.EmitDelegate<Action<PhysicalObject>>(delegate (PhysicalObject PhysicalObject)
			{
				if (PhysicalObject is Player player)
				{ player.Stun(40); }
			});
			iLCursor.MarkLabel(iLLabel2);
		}

		private static Dictionary<VoidSpawn, float[]> voidSpawnWeightCache = new Dictionary<VoidSpawn, float[]>();
		private static void MakeVoidSpawnLighter(On.Player.orig_SlugcatGrab orig, Player self, PhysicalObject obj, int graspUsed)
		{
			orig(self, obj, graspUsed);

			if (self is Player player && player.SlugCatClass == DiversityEnums.SlugcatStatsName.Martyr && obj is VoidSpawn spawn)
			{
				if (player == null || spawn == null) return;
				if (self.grasps[graspUsed] != null && self.grasps[graspUsed].grabbed == spawn)
				{
					if (!voidSpawnWeightCache.ContainsKey(spawn))
					{
						voidSpawnWeightCache[spawn] = new float[spawn.bodyChunks.Length];
						for (int i = 0; i < spawn.bodyChunks.Length; i++) voidSpawnWeightCache[spawn][i] = spawn.bodyChunks[i].mass;
					}

					for (int i = 0; i < spawn.bodyChunks.Length; i++) spawn.bodyChunks[i].mass = 0.05f;
				}
			}
		}
		private static void ResetVoidSpawnMass(On.Player.orig_ReleaseGrasp orig, Player self, int grasp)
		{
			PhysicalObject grabbedObj = self.grasps[grasp]?.grabbed;
			orig(self, grasp);

			if (self.SlugCatClass == DiversityEnums.SlugcatStatsName.Martyr)
			{
				if (grabbedObj is VoidSpawn voidSpawn)
				{
					if (voidSpawn == null || !voidSpawnWeightCache.ContainsKey(voidSpawn)) return;

					float[] originalMasses = voidSpawnWeightCache[voidSpawn];
					for (int i = 0; i < voidSpawn.bodyChunks.Length && i < originalMasses.Length; i++) voidSpawn.bodyChunks[i].mass = originalMasses[i];

					voidSpawnWeightCache.Remove(voidSpawn);
				}
			}
		}
		private static void MakeVoidSpawnLighter_JustToBeSure(On.PhysicalObject.orig_Update orig, PhysicalObject self, bool eu)
		{
			orig(self, eu);

			if (self is VoidSpawn voidSpawn && voidSpawn.grabbedBy.Count > 0)
			{
				foreach (var grasp in voidSpawn.grabbedBy)
				{
					if (grasp.grabber is Player player && player.SlugCatClass == DiversityEnums.SlugcatStatsName.Martyr)
					{
						if (player == null || voidSpawn == null) return;

						if (!voidSpawnWeightCache.ContainsKey(voidSpawn))
						{
							voidSpawnWeightCache[voidSpawn] = new float[voidSpawn.bodyChunks.Length];
							for (int i = 0; i < voidSpawn.bodyChunks.Length; i++) voidSpawnWeightCache[voidSpawn][i] = voidSpawn.bodyChunks[i].mass;
						}

						for (int i = 0; i < voidSpawn.bodyChunks.Length; i++) voidSpawn.bodyChunks[i].mass = 0.05f;

						break;
					}
				}
			}
		}

		public static void AbsorbPoison(On.Watcher.PoisonInjecter.orig_Update orig, PoisonInjecter self, bool eu)
		{
			try
			{
				var critField = typeof(PoisonInjecter).GetField("crit", BindingFlags.NonPublic | BindingFlags.Instance);
				Creature crit = critField?.GetValue(self) as Creature;

				if (crit is Player p && p.slugcatStats?.name == DiversityEnums.SlugcatStatsName.Martyr)
				{
					var poisonField = typeof(PoisonInjecter).GetField("poisonAmount", BindingFlags.NonPublic | BindingFlags.Instance);
					float remaining = poisonField != null ? (float)poisonField.GetValue(self) : 0f;

					if (remaining > 0f)
					{
						var cat = p.GetCat();
						if (cat != null)
						{
							float space = Mathf.Max(0f, cat.MaxPoisonCharges - cat.poisonCharges);
							float transfer = Mathf.Min(space, remaining);

							if (space > 0)
							{
								if (transfer > 0f)
								{
									cat.poisonCharges += transfer;
									poisonField.SetValue(self, Mathf.Max(0f, remaining - transfer));

									Plugin.Logger?.Log(LogLevel.Debug, $"[Martyr] Absorbed {transfer:F2} poison from PoisonInjecter. Now {cat.poisonCharges:F2}/{cat.MaxPoisonCharges}");
								}
							}
							else
							{
								transfer = 0f;
								Plugin.Logger?.Log(LogLevel.Debug,
									$"[Martyr] Absorbed no poison from PoisonInjecter as Martyr reached the maximum of {cat.MaxPoisonCharges} or some weird error occured");
							}
						}
					}

					self.Destroy();
					return;
				}
			}
			catch (Exception ex)
			{
				Plugin.Logger?.Log(LogLevel.Error, "[Martyr] PoisonInjecter hook error: " + ex);
			}

			orig(self, eu);
		}
		public static void AbsorbPoisonFromTardigrade(On.Watcher.Tardigrade.orig_BitByPlayer orig, Tardigrade self, Creature.Grasp grasp, bool eu)
		{
			orig(self, grasp, eu);

			try
			{
				if (grasp?.grabber is Player player && player.slugcatStats.name == DiversityEnums.SlugcatStatsName.Martyr && ModManager.Watcher)
				{
					if (self.State is Tardigrade.TardigradeState tardigradeState && tardigradeState.juice > 0f)
					{
						var cat = player.GetCat();
						float space = Mathf.Max(0f, cat.MaxPoisonCharges - cat.poisonCharges);
						float taken = Mathf.Min(space, tardigradeState.juice);
						if (space > 0f)
						{
							cat.poisonCharges += taken;
							tardigradeState.juice = Mathf.Max(0f, tardigradeState.juice - taken);

							Plugin.Logger?.Log(LogLevel.Debug,
								$"[Martyr] Absorbed {taken:F2} poison from Tardigrade bite. Now {cat.poisonCharges:F2}/{cat.MaxPoisonCharges}");
						}
						else
						{
							taken = 0f;
							Plugin.Logger?.Log(LogLevel.Debug, $"[Martyr] Absorbed no poison from Tardigrade bite as Martyr reached the maximum of {cat.MaxPoisonCharges} or some weird error occured");
						}
					}
				}
			}
			catch (Exception ex)
			{
				Plugin.Logger?.Log(LogLevel.Debug, "[Martyr] Error absorbing Tardigrade poison: " + ex);
			}
		}
		public static void SwallowPoison(On.Player.orig_SwallowObject orig, Player self, int grasp)
		{
			if (self.slugcatStats.name != DiversityEnums.SlugcatStatsName.Martyr)
			{
				orig(self, grasp);
				return;
			}
			var grasped = self.grasps[grasp]?.grabbed;
			if (grasped == null)
			{
				orig(self, grasp);
				return;
			}
			if (!self.GetCat().useFuelInsteadOfSwallow)
			{
				orig(self, grasp);
				return;
			}

			float currentPoison = Mathf.Min(self.GetCat().poisonCharges, self.GetCat().MaxPoisonCharges);

			if (currentPoison == self.GetCat().MaxPoisonCharges)
			{
				orig(self, grasp);
				return;
			}
			AbstractPhysicalObject obj = grasped.abstractPhysicalObject;
			if (obj == null)
			{
				orig(self, grasp);
				return;
			}

			float poisonAdd = 0f;
			bool isConvertedToEnergy = false;

			switch (obj.type.ToString())
			{
				case "FlareBomb":
					poisonAdd = 0.25f;
					isConvertedToEnergy = true;
					break;
				case "FirecrackerPlant":
					poisonAdd = 0.25f;
					isConvertedToEnergy = true;
					break;
				case "ScavengerBomb":
					poisonAdd = 0.5f;
					isConvertedToEnergy = true;
					break;
				case "PuffBall":
					poisonAdd = 1f;
					isConvertedToEnergy = true;
					break;
			}

			if (isConvertedToEnergy)
			{
				self.ReleaseGrasp(grasp);
				obj.realizedObject?.RemoveFromRoom();
				obj.Abstractize(self.abstractCreature.pos);
				obj.Room.RemoveEntity(obj);

				if (poisonAdd > 0f) self.GetCat().poisonCharges = Mathf.Min(self.GetCat().poisonCharges + poisonAdd, self.GetCat().MaxPoisonCharges);
				if (poisonAdd != 0f) Plugin.Logger?.Log(LogLevel.Debug, $"[Martyr] Ate {obj.type}. Poison: {self.GetCat().poisonCharges}");

				self.room.PlaySound(DiversityOptions.Disgusting_sounds.Value ? SoundID.Firecracker_Burn : SoundID.Slugcat_Swallow_Item, self.mainBodyChunk, false, 0.25f, 1f);
			}
			else orig(self, grasp);
		}

		public static void AwfulWallCrawling(On.Player.orig_WallJump orig, Player self, int direction)
		{
			orig(self, direction);
			if (self.slugcatStats.name == DiversityEnums.SlugcatStatsName.Martyr) self.mainBodyChunk.vel.y *= 0.5f;
		}

		internal static void PushWeapons(Player self, Vector2 center, List<Weapon> weapons)
		{
			if (weapons == null || self == null) return;
			for (int wi = 0; wi < weapons.Count; wi++)
			{
				var weapon = weapons[wi];
				if (weapon == null) continue;
				try
				{
					weapon.ChangeMode(Weapon.Mode.Free);
					weapon.firstChunk.vel = Custom.DegToVec(Custom.AimFromOneVectorToAnother(center, weapon.firstChunk.pos)) * 20f;
					weapon.SetRandomSpin();
					Plugin.Logger?.Log(LogLevel.Debug, $"Deflected {weapon}");
					if (weapon is ScavengerBomb bomb)
					{
						bomb.ignited = false;
						var burnField = typeof(ScavengerBomb).GetField("burn", BindingFlags.NonPublic | BindingFlags.Instance);
						burnField?.SetValue(bomb, 0f);
					}
					if (weapon is ExplosiveSpear spear)
					{
						spear.exploded = false;
						spear.igniteCounter = 0;
					}
					if (weapon is FlareBomb flare)
					{
						flare.burning = 0f;
						var chargedField = typeof(FlareBomb).GetField("charged", BindingFlags.NonPublic | BindingFlags.Instance);
						chargedField?.SetValue(flare, false);
					}
					if (weapon is SingularityBomb singly)
					{
						singly.ignited = false;
						singly.activateSucktion = false;
						singly.activateSingularity = false;
					}
				}
				catch (Exception ex) { Plugin.Logger?.Log(LogLevel.Debug, $"[Martyr] PushWeapons error for {weapon}: " + ex); }
			}
		}
	}
}