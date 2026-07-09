using MoreSlugcats;
using Noise;
using RWCustom;
using Smoke;
using System.Runtime.CompilerServices;
using UnityEngine;
using Watcher;
using static Diversity.SmokeSystems;
using Color = UnityEngine.Color;
using Random = UnityEngine.Random;

namespace Diversity
{
	public class ClassMechanicsCleaner
	{
		public static void Init()
		{
			On.Player.Update += (orig, self, eu) =>
			{
				orig(self, eu);

				Hunger_OfRot(self);
				Emit_Gas(self, eu);
				Airborne_Boost(self, eu);
				UnlockCleanerAbilities(self);
			};
			On.Player.GrabUpdate += Neuron_Zap;
			On.Player.SpitUpCraftedObject += Charge_ElecSpears;
			On.Player.MaulingUpdate += Electric_Maul;
			On.Player.NewRoom += (orig, self, newRoom) =>
			{
				orig(self, newRoom);

				if (self.slugcatStats.name == DiversityEnums.SlugcatStatsName.Cleaner)
				{
					CleanerGasLogic.EnsureActiveGas(self, false);
					self.GetCat().deliciousness = 0f;
				}
			};
			On.Player.EatMeatUpdate += (orig, self, graspIndex) =>
			{
				if (self.slugcatStats.name == DiversityEnums.SlugcatStatsName.Cleaner &&
					self.grasps?[graspIndex]?.grabbed is Creature crit)
				{
					var state = crit.abstractCreature.state;
					var template = crit.abstractCreature.creatureTemplate;

					var mem = MeatTracker.GetValue(crit, _ => new MeatMemory { LastMeatLeft = state.meatLeft });

					int before = mem.LastMeatLeft;
					mem.LastMeatLeft = state.meatLeft;

					orig(self, graspIndex);

					if (template.meatPoints > 0 && state.meatLeft < before)
					{
						float gain = template.bodySize + template.meatPoints;
						self.GetCat().deliciousness += gain * 8f;
					}
				}
				else
				{
					orig(self, graspIndex);
				}
			};
			On.Player.MaulingUpdate += (orig, self, graspIndex) =>
			{
				if (self.slugcatStats.name == DiversityEnums.SlugcatStatsName.Cleaner &&
					self.grasps?[graspIndex]?.grabbed is Creature crit)
				{
					var state = crit.abstractCreature.state;
					var template = crit.abstractCreature.creatureTemplate;

					var mem = MeatTracker.GetValue(crit, _ => new MeatMemory { LastMeatLeft = state.meatLeft });

					int before = mem.LastMeatLeft;
					mem.LastMeatLeft = state.meatLeft;

					orig(self, graspIndex);

					if (state.meatLeft > 0 && state.meatLeft < before)
					{
						int eaten = template.meatPoints - state.meatLeft;
						float gain = template.bodySize + eaten;
						self.GetCat().deliciousness += gain * 8f;
					}
				}
				else
				{
					orig(self, graspIndex);
				}
			};
			On.SSOracleBehavior.SSSleepoverBehavior.PickNextPanicTime += No_Panic;
			On.SeedCob.HitByWeapon += Open_Seedcob;
			On.Player.Die += Dead;
			On.Player.MovementUpdate += Super_Jump;
			On.Player.SwallowObject += (orig, self, grasp) =>
			{
				if (self.slugcatStats.name == DiversityEnums.SlugcatStatsName.Cleaner && self.GetCat().useFuelInsteadOfSwallow)
				{
					Energy_Swallow(self, grasp);
					return;
				}
				orig(self, grasp);

				Edibles(self, grasp);
			};
			On.Player.ObjectEaten += (orig, self, edible) =>
			{
				if (self.slugcatStats.name == DiversityEnums.SlugcatStatsName.Cleaner && self.GetCat().useFuelInsteadOfSwallow)
				{
					Energy_Eat(self, edible);
					return;
				}
				orig(self, edible);
			};
		}

		public static readonly ConditionalWeakTable<Creature, MeatMemory> MeatTracker = new();
		public class MeatMemory
		{
			public int LastMeatLeft;
		}

		public static void Neuron_Zap(On.Player.orig_GrabUpdate orig, Player self, bool eu)
		{
			orig(self, eu);

			if (self.slugcatStats.name != DiversityEnums.SlugcatStatsName.Cleaner) return;

			if (self.input[0].pckp || self.eatCounter <= 15)
			{
				for (int i = 0; i < self.grasps.Length; i++)
				{
					if (self.grasps[i]?.grabbed is OracleSwarmer && self.eatCounter < 1)
					{
						self.Violence(self.firstChunk, Custom.DirVec(self.firstChunk.pos, self.bodyChunks[1].pos) * 5f, self.mainBodyChunk, null, Creature.DamageType.Electric, 0.1f, 120f);
						self.room.AddObject(new CreatureSpasmer(self, false, self.stun));
						self.room.PlaySound(SoundID.Jelly_Fish_Tentacle_Stun, self.firstChunk);
						self.room.AddObject(new Explosion.ExplosionLight(self.firstChunk.pos, 200f, 1f, 4, new Color(0.7f, 1f, 1f)));
						self.room.AddObject(new ShockWave(self.firstChunk.pos, 15f, 0.5f, 5));
						for (int s = 0; s < 5; s++)
						{
							self.room.AddObject(new Spark(self.firstChunk.pos, Custom.RNV() * 5f, new Color(0.7f, 1f, 1f), null, 20, 60));
						}

						self.eatCounter = 20;
					}
				}
			}
		}

		public static void Charge_ElecSpears(On.Player.orig_SpitUpCraftedObject orig, Player self)
		{
			orig(self);

			if (self.slugcatStats.name != DiversityEnums.SlugcatStatsName.Cleaner || (int)self.GetCat().blowCharges < 1f) return;

			self.room.PlaySound(SoundID.Slugcat_Swallow_Item, self.mainBodyChunk);

			for (int i = 0; i < self.grasps.Length; i++)
			{
				var grasp = self.grasps[i];
				if (grasp == null) continue;
				if (grasp.grabbed.abstractPhysicalObject is not AbstractSpear asp || !HelpingHand.CraftingCombos.SpearType.IsElectric(asp)) continue;
				if (asp.electricCharge >= 4) continue;
				if (asp.electricCharge == 3)
				{
					ActivateZapEffects(self);
					return;
				}
				HelpingHand.CraftingCombos.ChargeOrExplodeSpear(self);
			}
		}

		public static void ActivateZapEffects(Player self)
		{
			Vector2 pos = self.firstChunk.pos;
			self.room.AddObject(new ZapCoil.ZapFlash(pos, 10f));
			self.room.PlaySound(SoundID.Zapper_Zap, self.firstChunk, false, 1f, 1.5f + Random.value * 1.5f);
			if (self.Submersion > 0.5f)
			{
				self.room.AddObject(new UnderwaterShock(self.room, null, pos, 10, 800f, 0.25f, self, new Color(0.8f, 0.8f, 1f)));
			}
			self.Stun(200);
			self.room.AddObject(new CreatureSpasmer(self, false, 200));
		}

		public static void Electric_Maul(On.Player.orig_MaulingUpdate orig, Player self, int graspIndex)
		{
			orig(self, graspIndex);
			if (self.slugcatStats.name != DiversityEnums.SlugcatStatsName.Cleaner || self.GetCat().blowCharges <= 0f) return;

			var cat = self.GetCat();
			if (cat.ClnChompCountdown > 0f)
			{
				cat.ClnChompCountdown -= 1f;
				return;
			}
			if (self.grasps[graspIndex] == null || self.grasps[graspIndex].grabbed is not Creature creature || creature.dead || self.maulTimer <= 15 || creature.stun > 100)
			{
				return;
			}

			float currentCharges = Mathf.Min(cat.blowCharges, cat.MaxBlowCharges);

			if (HelpingHand.HelperMethods.ThreatAsesser.IsElectric(creature))
			{
				self.room.AddObject(new ZapCoil.ZapFlash(self.firstChunk.pos, 10f));
				self.room.PlaySound(SoundID.Zapper_Zap, self.firstChunk, false, 1f + currentCharges / 2f, 1.5f + Random.value * 1.5f);
				creature.Violence(self.firstChunk, new Vector2?(Custom.DirVec(self.firstChunk.pos,
				creature.bodyChunks[1].pos) * 5f), creature.bodyChunks[1], null, Creature.DamageType.Bite, 3f, 25f);
				self.room.AddObject(new CreatureSpasmer(creature, false, 100));
				cat.blowCharges = Mathf.Clamp(cat.blowCharges + 0.5f, 0f, cat.MaxBlowCharges);
			}
			if (cat.blowCharges > 0f)
			{
				if (!HelpingHand.HelperMethods.ThreatAsesser.IsElectric(creature))
				{
					self.room.AddObject(new ZapCoil.ZapFlash(self.firstChunk.pos, 10f));
					self.room.PlaySound(SoundID.Zapper_Zap, self.firstChunk, false, 1f + currentCharges / 2f, 1.5f + Random.value * 1.5f);
					if (self.Submersion > 0.5f)
					{
						self.room.AddObject(new UnderwaterShock(self.room, null, self.firstChunk.pos, 10, 800f, 0.5f + currentCharges / 5f, self, new Color(0.8f, 0.8f, 1f)));
						self.room.AddObject(new CreatureSpasmer(self, false, 100 * ((int)currentCharges / 3)));
						self.Stun(200 * ((int)currentCharges / 3));
						self.LoseAllGrasps();
					}
					cat.blowCharges = Mathf.Max(0f, cat.blowCharges - 0.3f);
					if (creature.Submersion > 0.5f)
					{
						self.room.AddObject(new UnderwaterShock(self.room, null, self.firstChunk.pos, 10, 800f, 2f + currentCharges / 2f, self, new Color(0.8f, 0.8f, 1f)));
					}
					else
					{
						creature.Violence(self.firstChunk, new Vector2?(Custom.DirVec(self.firstChunk.pos,
						creature.bodyChunks[1].pos) * 5f), creature.bodyChunks[1], null, Creature.DamageType.Electric, 3f + currentCharges, 25f + (currentCharges * 3f));
					}
					self.room.AddObject(new CreatureSpasmer(creature, false, 200 * ((int)currentCharges / 3)));
					creature.Stun(200 * ((int)currentCharges / 3));
					creature.LoseAllGrasps();
				}
			}
			cat.ClnChompCountdown = 15f;
		}

		public static void Hunger_OfRot(Player self)
		{
			var cat = self.GetCat();
			if (self.slugcatStats.name != DiversityEnums.SlugcatStatsName.Cleaner ||
				(self.slugcatStats.name == DiversityEnums.SlugcatStatsName.Cleaner && DiversityOptions.No_hunger.Value) || !DiversityOptions.Rot_consumes.Value) return;
			if (self.room == null || self.room.game == null || self.room.game.rainWorld?.progression == null) return;
			if (!self.Consious || self.inShortcut) return;
			if (self.room.game.rainWorld.progression.currentSaveState == null) return;
			if (self.room.game.rainWorld.progression.currentSaveState.cycleNumber < DiversityOptions.Hunger_cycles.Value) return;

			var room = self.room;
			var pos = self.mainBodyChunk.pos;
			var randVec = Custom.RNV();

			if (cat.ClnHungerCountdown > 0f)
			{
				cat.ClnHungerCountdown = Mathf.Max(0f, cat.ClnHungerCountdown - 1f);
				cat.didSuperjump = true;
				cat.CanSuperjump = false;
				room.PlaySound(SoundID.Gate_Electric_Steam_Puff, pos, 1f, 5f);
			}

			if (cat.ClnHungerCountdown <= 0f)
			{
				if (self.FoodInStomach >= 1) self.SubtractFood(1);
				else if (self.FoodInStomach <= 0 && cat.blowCharges >= 1 && cat.timesSaved < 3)
				{
					self.Stun(50);
					room.AddObject(new Spark(pos + randVec * 20f, randVec * Mathf.Lerp(1f, 15f, 2f), Color.cyan, null, 4, 18));
					room.PlaySound(SoundID.Cyan_Lizard_Powerful_Jump, pos, 1f, 1f);
					room.PlaySound(SoundID.Gate_Electric_Steam_Puff, pos, 1f, 5f);
					self.AddFood(4);
					self.GetCat().blowCharges = Mathf.Max(0f, self.GetCat().blowCharges - 1f);
					cat.timesSaved += 1;
				}

				cat.ClnHungerCountdown = Mathf.Ceil(600f + (cat.deliciousness * 3f));
				Punishment(self);
			}
		}

		public static void Punishment(Player self)
		{
			if (!self.Consious || self.slugcatStats.name != DiversityEnums.SlugcatStatsName.Cleaner) return;

			var cat = self.GetCat();

			if (cat.timesSaved == 1)
			{
				Plugin.Logger?.LogDebug("Cleaner is saved 1 time this cycle");
				self.SetMalnourished(true);
			}
			if (cat.timesSaved == 2)
			{
				Plugin.Logger?.LogDebug("Cleaner is saved 2 times this cycle");
				self.SetMalnourished(true);
				self.slugcatStats.bodyWeightFac = 3f;
				self.slugcatStats.corridorClimbSpeedFac = 1.5f;
				self.slugcatStats.poleClimbSpeedFac = 1f;
				self.slugcatStats.runspeedFac = 1f;
				self.slugcatStats.throwingSkill = 1;
				self.slugcatStats.lungsFac = 1.2f;
				self.slugcatStats.loudnessFac = 1.5f;
			}
			if (cat.timesSaved == 3)
			{
				Plugin.Logger?.LogDebug("Cleaner is saved 3 times this cycle");
				if (self.FoodInStomach >= 2) self.SubtractFood(2);
				else if (cat.blowCharges >= 2) self.GetCat().blowCharges = Mathf.Max(0f, self.GetCat().blowCharges - 2f);
				else
				{
					if (ModManager.CoopAvailable && !self.isNPC && !self.playerState.isGhost)
					{
						self.PermaDie();
						self.room.game.GoToRedsGameOver();
					}
					else
					{
						self.Die();
						self.room.game.GoToRedsGameOver();
					}
				}
			}
		}

		public static void No_Panic(On.SSOracleBehavior.SSSleepoverBehavior.orig_PickNextPanicTime orig, SSOracleBehavior.SSSleepoverBehavior self)
		{
			orig(self);

			if (self.owner.player is not Player player || player.slugcatStats.name != DiversityEnums.SlugcatStatsName.Cleaner) return;

			if (self.owner.oracle.ID == MoreSlugcatsEnums.OracleID.DM)
			{
				self.panicTimer = int.MaxValue;
				self.timeUntilNextPanic = int.MaxValue;
			}
		}

		public static void Open_Seedcob(On.SeedCob.orig_HitByWeapon orig, SeedCob self, Weapon weapon)
		{
			if (weapon == null || self.room == null || self.room.roomSettings == null)
			{
				orig(self, weapon);
				return;
			}

			if (weapon is Spear && weapon.thrownBy != null && weapon.thrownBy is Player player && player.SlugCatClass == DiversityEnums.SlugcatStatsName.Cleaner)
			{
				self.spawnUtilityFoods();
				self.room.PlaySound(SoundID.Seed_Cob_Open, self.firstChunk);
				for (int i = 0; i < 4; i++)
				{
					AbstractConsumable abstractConsumable = new AbstractConsumable(self.room.world, DLCSharedEnums.AbstractObjectType.Seed, null, self.room.GetWorldCoordinate(self.placedPos), self.room.game.GetNewID(), -1, -1, null);
					self.room.abstractRoom.AddEntity(abstractConsumable);
					abstractConsumable.pos = self.room.GetWorldCoordinate(self.placedPos);
					abstractConsumable.RealizeInRoom();
					abstractConsumable.realizedObject.firstChunk.HardSetPosition(Vector2.Lerp(self.bodyChunks[0].pos, self.bodyChunks[1].pos, (float)i / 5f));
				}
			}
			else orig(self, weapon);
		}

		public static void Dead(On.Player.orig_Die orig, Player self)
		{
			orig(self);

			if (self.dead && self.slugcatStats.name == DiversityEnums.SlugcatStatsName.Cleaner)
			{
				Room room = self.room;
				Vector2 pos = self.mainBodyChunk.pos;
				Color color = self.ShortCutColor();
				float currentCharges = Mathf.Min(self.GetCat().blowCharges, self.GetCat().MaxBlowCharges);

				room.AddObject(new Explosion(room, self, pos, 5 + (int)currentCharges, 250f,
					3.2f + currentCharges, 2f + currentCharges, 280f + currentCharges, 0.25f, self, 0.7f, 160f, 1f));
				room.AddObject(new Explosion.ExplosionLight(pos, 280f, 1f, 7, color));
				room.AddObject(new Explosion.ExplosionLight(pos, 230f, 1f, 3, new Color(1f, 1f, 1f)));
				room.AddObject(new ExplosionSpikes(room, pos, 14, 30f, 9f, 7f, 170f, color));
				room.AddObject(new ShockWave(pos, 330f, 0.045f, 5, false));
				room.ScreenMovement(new Vector2?(pos), default(Vector2), 1.3f);
				room.PlaySound(SoundID.Bomb_Explode, pos);
				room.InGameNoise(new InGameNoise(pos, 5000f, self, 1f));
			}
		}

		public static void Emit_Gas(Player self, bool eu)
		{
			if (self.slugcatStats.name == DiversityEnums.SlugcatStatsName.Cleaner)
			{
				var cat = self.GetCat();

				if (cat.ClnGasCountdown > 0f)
				{
					cat.ClnGasCountdown--;
					cat.didEmitgas = true;
					cat.CanEmitgas = false;
					CleanerGasLogic.EnsureActiveGas(self, eu);
				}
				else
				{
					cat.CanEmitgas = cat.gasCharges >= 2;
					cat.activeGas = null;
				}

				if (self.Consious && cat.CanEmitgas && Input.GetKeyDown(DiversityOptions.Emit_gas.Value))
				{
					cat.didEmitgas = true;
					cat.ClnGasCountdown = 250f;
					self.Blink((int)cat.ClnGasCountdown);
					CleanerGasLogic.EnsureActiveGas(self, eu);
					cat.gasCharges -= 2f;
					cat.gasCharges = Mathf.Max(cat.gasCharges, 0f);
				}
			}
			else
			{
				self.GetCat().CanEmitgas = false;
			}
		}

		public static void Edibles(Player self, int grasp)
		{
			if (self.slugcatStats.name != DiversityEnums.SlugcatStatsName.Cleaner || self.grasps[grasp]?.grabbed == null || DiversityOptions.Cleaner_special_eats.Value == false)
			{
				return;
			}

			Room room = self.room;
			Vector2 pos = self.mainBodyChunk.pos;

			if (self.objectInStomach != null)
			{
				if (self.objectInStomach.type == AbstractPhysicalObject.AbstractObjectType.NeedleEgg)
				{
					self.AddFood(2);
					self.AddQuarterFood();
					self.AddQuarterFood();
					self.SaintStagger(7);
					self.objectInStomach = null;
					room.PlaySound(SoundID.Slime_Mold_Terrain_Impact, pos);
					room.PlaySound(DLCSharedEnums.SharedSoundID.Duck_Pop, pos, 0.5f, 0.5f);
				}
				if (self.objectInStomach.type == AbstractPhysicalObject.AbstractObjectType.Creature &&
					((self.objectInStomach as AbstractCreature).creatureTemplate.type == CreatureTemplate.Type.Hazer))
				{
					self.AddFood(2);
					self.objectInStomach = null;
					room.PlaySound(SoundID.Drop_Bug_Voice, pos);
				}
				if (self.objectInStomach.type == AbstractPhysicalObject.AbstractObjectType.Creature &&
					((self.objectInStomach as AbstractCreature).creatureTemplate.type == CreatureTemplate.Type.VultureGrub))
				{
					self.AddFood(1);
					self.AddQuarterFood();
					self.objectInStomach = null;
					room.PlaySound(SoundID.Vulture_Grub_Red_Blink, pos);
				}
			}
		}

		public static void Super_Jump(On.Player.orig_MovementUpdate orig, Player self, bool eu)
		{
			orig(self, eu);

			bool shouldActivate = false;
			var cat = self.GetCat();
			if (ModManager.Watcher) shouldActivate = self.input[0].spec;
			else if (DiversityOptions.SpecialNoWatcher.Value != KeyCode.None) shouldActivate = Input.GetKey(DiversityOptions.SpecialNoWatcher.Value);
			else shouldActivate = self.wantToJump > 0 && self.input[0].pckp;

			if (self.Consious && self.slugcatStats.name == DiversityEnums.SlugcatStatsName.Cleaner)
			{
				if (cat.ClnSuperjumpCountdown > 0f)
				{
					cat.ClnSuperjumpCountdown -= 1f;
					cat.didSuperjump = true;
					cat.CanSuperjump = false;
				}
				if (self.FoodInStomach > 0)
				{
					if (cat.ClnSuperjumpCountdown == 0f && cat.blowCharges >= 1)
					{
						cat.didSuperjump = false;
						cat.CanSuperjump = true;

						if (shouldActivate && cat.CanSuperjump)
						{
							Room room = self.room;
							Vector2 pos = self.mainBodyChunk.pos;
							Vector2 boostPos = self.bodyChunks[1].pos;
							Color color = self.ShortCutColor();
							float currentCharges = Mathf.Min(cat.blowCharges, cat.MaxBlowCharges);

							cat.didSuperjump = true;
							cat.ClnSuperjumpCountdown = 120f;
							self.Blink(20);
							self.mushroomEffect = 1.5f;
							if (!DiversityOptions.OP_abilities.Value)
							{
								self.SubtractFood(1);
								cat.blowCharges -= Mathf.Min(1f, cat.blowCharges);
								cat.blowCharges = Mathf.Max(0f, cat.blowCharges);
							}
							StunCreaturesByMass(room, boostPos, 350f, self);
							self.animation = Player.AnimationIndex.RocketJump;

							int sparkCount = Mathf.RoundToInt(cat.MaxBlowCharges + currentCharges * 5);

							for (int i = 0; i < sparkCount; i++) room.AddObject(new Spark(pos + Custom.RNV() * 50f, Custom.RNV() * 10f, Color.cyan, null, 6, 12));
							if (currentCharges == cat.MaxBlowCharges) room.AddObject(new Explosion.ExplosionLight(pos, 300f, 1.5f, 10, Color.yellow));

							room.AddObject(new Explosion(room, self, pos, 3, 250f, 4.2f + currentCharges, 1f + currentCharges, 280f, 0.25f + currentCharges, self, 0.7f, 160f, 1f));
							room.AddObject(new Explosion.ExplosionSmoke(pos, Custom.RNV() * 5f * 100f, 1f));
							room.AddObject(new Explosion.ExplosionLight(pos, 260f, 1f, 7, color));
							room.AddObject(new Explosion.ExplosionLight(pos, 210f, 1f, 3, new Color(0.243f, 0.322f, 0.702f)));
							room.AddObject(new ExplosionSpikes(room, pos, 8, 30f, 20f, 7f + currentCharges / 1.5f, 17f + currentCharges / 1.5f, color));
							room.AddObject(new ShockWave(pos, 330f + currentCharges * 5, 0.025f + currentCharges, 5, false));
							room.ScreenMovement(new Vector2?(pos), default(Vector2), 1.3f);
							room.PlaySound(SoundID.Cyan_Lizard_Powerful_Jump, pos, 3000f, 1f);
							room.PlaySound(SoundID.Cyan_Lizard_Gas_Leak_LOOP, pos, 100f, 1f);
							room.InGameNoise(new InGameNoise(pos, 600f, self, 1f));
							StunCreaturesByMass(room, boostPos, 330f, self);
							for (int m = 0; m < room.physicalObjects.Length; m++)
							{
								foreach (PhysicalObject obj in room.physicalObjects[m])
								{
									if (obj == null || obj.slatedForDeletetion) continue;
									float creatureMass = GetCreatureMass(obj);
									creatureMass = 1f;

									if (obj is Creature creature && !creature.dead)
									{
										float distance = Custom.Dist(boostPos, creature.firstChunk.pos);
										if (distance < 330f)
										{
											foreach (var grasp in creature.grasps) if (grasp != null) creature.LoseAllGrasps();
											if (creature.TotalMass <= creatureMass) creature.Die();
											if (creature is Leech leech) creature.room?.PlaySound(SoundID.Leech_Detatch_Player, creature.mainBodyChunk);
											else if (ModManager.Watcher && creature is Barnacle barnacle) barnacle.LoseShell();
										}
									}
								}
							}
							if (room.game.cameras[0] != null) room.game.cameras[0].pos += Custom.RNV() * UnityEngine.Random.Range(1f, 3f) * currentCharges / 2f;

							if (self.input[0].x != 0)
							{
								self.bodyChunks[0].vel.y = Mathf.Min(self.bodyChunks[0].vel.y, 0f) + 11f + currentCharges / 1.5f;
								self.bodyChunks[1].vel.y = Mathf.Min(self.bodyChunks[1].vel.y, 0f) + 10f + currentCharges / 1.5f;
								self.jumpBoost = 8f + currentCharges / 1.5f;
							}
							if (self.input[0].x == 0 || self.input[0].y == 1)
							{
								self.bodyChunks[0].vel.y = 18f + currentCharges / 1.5f;
								self.bodyChunks[1].vel.y = 17f + currentCharges / 1.5f;
								self.jumpBoost = 6f + currentCharges / 1.5f;
							}
							if (self.input[0].y == 1)
							{
								self.bodyChunks[0].vel.x = 17f * (float)self.input[0].x + currentCharges / 1.5f;
								self.bodyChunks[1].vel.x = 15f * (float)self.input[0].x + currentCharges / 1.5f;
							}
							else
							{
								self.bodyChunks[0].vel.x = 23f * (float)self.input[0].x + currentCharges / 1.5f;
								self.bodyChunks[1].vel.x = 20f * (float)self.input[0].x + currentCharges / 1.5f;
							}
						}
					}
					else cat.CanSuperjump = false;
				}
				else cat.CanSuperjump = false;
			}
		}

		public static void Airborne_Boost(Player player, bool eu)
		{
			if (player == null || player.room == null || player.slugcatStats == null) return;
			if (player.slugcatStats.name != DiversityEnums.SlugcatStatsName.Cleaner) return;

			var cat = player.GetCat();
			if (cat == null) return;
			//if (!cat.CanUseThrusters) return;

			if (cat.ClnSlowFallSmoke == null && player.room.BeingViewed)
			{
				cat.ClnSlowFallSmoke = new SlowDownSmoke(player.room, player.bodyChunks[1].pos, player);
				player.room.AddObject(cat.ClnSlowFallSmoke);
			}

			if (cat.ClnBoostHeat >= 1f) cat.ClnCriticalReached = true;
			if (cat.ClnBoostHeat < 1f) cat.ClnCriticalReached = false;

			bool boostPressed = Input.GetKeyDown(DiversityOptions.Boost.Value);
			bool boostHeld = Input.GetKey(DiversityOptions.Boost.Value);

			if (!boostPressed)
			{
				if (cat.ClnBoostHeat > 0f) cat.ClnBoostHeat = Mathf.Max(cat.ClnBoostHeat - 0.001f, 0f);
				if (cat.ClnOverheatCounter > 0) cat.ClnOverheatCounter--;
			}

			if (cat.ClnCriticalReached) return;

			if (cat.ClnElectricFieldTimer > 0f) cat.ClnElectricFieldTimer -= Time.deltaTime;
			if (cat.ClnSlowFallTimer > 0f) cat.ClnSlowFallTimer -= Time.deltaTime;

			bool isUnderwater = player.bodyMode == Player.BodyModeIndex.Swimming;
			bool isPartiallyUnderwater = player.Submersion > 0f && player.Submersion <= 0.25f;
			bool isAirborne = !isUnderwater && !player.standing;
			bool isGrounded = player.standing;
			bool isFalling = !isUnderwater && !isGrounded && player.firstChunk.vel.y < -5f && player.upperBodyFramesOffGround > 2;
			bool hasGravity = player.room.gravity >= 0.1f;
			bool antiGravityActive = player.room.gravity <= 0.4f;
			bool canSlowFall = !antiGravityActive && isFalling;
			var tailPos = player.bodyChunks[1];

			float requiredCharge = isUnderwater ? 0.25f : 0.5f;
			bool hasEnoughCharge = DiversityOptions.OP_abilities.Value ? true : (isUnderwater ? cat.gasCharges >= requiredCharge : cat.blowCharges >= requiredCharge);
			bool canAirBoost = (isAirborne || (isGrounded && player.input[0].AnyDirectionalInput)) && !player.input[0].pckp;

			if (hasGravity && !antiGravityActive) if (player.input[0].y <= -0.5f) canAirBoost = false;

			if (player.Consious)
			{
				if (boostPressed && hasEnoughCharge && (isUnderwater || canAirBoost))
				{
					if (!DiversityOptions.OP_abilities.Value)
					{
						cat.blowCharges -= requiredCharge;
						cat.blowCharges = Mathf.Max(cat.blowCharges, 0f);
					}

					Vector2 boostPos = tailPos.pos;
					EmitGas(player, isUnderwater, cat.ClnBoostHeat);
					AdjustPlayerMovement(player, isUnderwater, isPartiallyUnderwater, hasGravity, antiGravityActive);

					if (!isUnderwater)
					{
						for (int i = 0; i < 5; i++)
						{
							Vector2 ringPos = boostPos + Custom.RNV() * UnityEngine.Random.Range(5f, 15f);
							player.room.AddObject(new ShockWave(ringPos, 25f, 0.1f, 4));
						}

						if (cat.blowCharges >= 1f) StunCreaturesByMass(player.room, boostPos, 80f, player);

						bool canTrollFriends = ModManager.JollyCoop && Custom.rainWorld.options.friendlyFire;
						if (canTrollFriends && player.room.game != null) PushNearbyPlayers(player, boostPos, 90f);

						if (!DiversityOptions.No_overheat.Value)
						{
							cat.ClnBoostHeat = Mathf.Min(cat.ClnBoostHeat + 0.25f, 1f);
							cat.ClnOverheatCounter = Mathf.Min(cat.ClnOverheatCounter + 10, 40);
						}
					}

					cat.ClnLastBoostTime = Time.time;
				}

				if (boostHeld)
				{
					if (player.input[0].pckp && cat.blowCharges >= 5f && !isUnderwater)
					{
						if (!cat.ClnIsElectricFieldActive || cat.ClnElectricFieldTimer <= 0f)
						{
							cat.ClnIsElectricFieldActive = true;
							cat.ClnElectricFieldTimer = 0.5f;
							CreateElectricField(player, cat.blowCharges);
						}

						if (!DiversityOptions.OP_abilities.Value) cat.blowCharges = Mathf.Max(cat.blowCharges - Time.deltaTime * 0.8f, 0f);
					}
					else cat.ClnIsElectricFieldActive = false;

					if (player.input[0].y < -0.5f && isFalling && cat.gasCharges > 0.1f && canSlowFall)
					{
						if (!cat.ClnIsSlowingFall || cat.ClnSlowFallTimer <= 0f)
						{
							cat.ClnIsSlowingFall = true;
							cat.ClnSlowFallTimer = 0.3f;
						}

						float slowStrength = Mathf.Clamp01(cat.gasCharges / cat.MaxGasCharges) * 0.7f;
						player.bodyChunks[0].vel.y = Mathf.Lerp(player.bodyChunks[0].vel.y, -8f, slowStrength);
						tailPos.vel.y = Mathf.Lerp(tailPos.vel.y, -7f, slowStrength);

						if (!DiversityOptions.OP_abilities.Value) cat.gasCharges = Mathf.Max(cat.gasCharges - Time.deltaTime * 0.5f, 0f);

						if (cat.ClnIsSlowingFall && player.room.BeingViewed)
						{
							Vector2 smokePos = tailPos.pos;
							Vector2[] emissionPoints = new Vector2[]
							{
								smokePos + new Vector2(-10f, -20f),
								smokePos + new Vector2(10f, -20f),
								//smokePos + new Vector2(-5f, -20f),
								//smokePos + new Vector2(5f, -20f),
							};

							float smokePower = Mathf.Clamp01(slowStrength * 2f);

							foreach (Vector2 point in emissionPoints)
							{
								cat.ClnSlowFallSmoke.MoveTo(point, eu);
								cat.ClnSlowFallSmoke.EmitSmoke(
									new Vector2(Random.Range(-50f, 50f), -300 * slowStrength), 1.5f);
							}

							if (cat.thrusterJetSoundLoop == null || cat.thrusterJetSoundLoop.sound != SoundID.Vulture_Jet_LOOP)
							{
								if (cat.thrusterJetSoundLoop != null)
								{
									cat.thrusterJetSoundLoop.emitter.alive = false;
									cat.thrusterJetSoundLoop = null;
								}

								cat.thrusterJetSoundLoop = new ChunkDynamicSoundLoop(tailPos);
								cat.thrusterJetSoundLoop.sound = SoundID.Vulture_Jet_LOOP;
								cat.thrusterJetSoundLoop.Volume = 0f;
								cat.thrusterJetSoundLoop.Pitch = 1f;
							}
							if (cat.thrusterJetSoundLoop != null)
							{
								cat.thrusterJetSoundLoop.Update();
								cat.thrusterJetSoundLoop.Volume = Mathf.InverseLerp(0f, 0.1f, slowStrength);
								cat.thrusterJetSoundLoop.Pitch = Mathf.Lerp(0.4f, 2.2f, slowStrength);
							}
						}

						if (UnityEngine.Random.value < 0.02f) player.room.PlaySound(SoundID.SS_AI_Give_The_Mark_Boom, tailPos.pos, 0.3f, UnityEngine.Random.Range(0.6f, 0.8f));
					}
					else
					{
						cat.ClnIsSlowingFall = false;

						if (!cat.ClnIsSlowingFall)
						{
							if (cat.thrusterJetSoundLoop != null)
							{
								cat.thrusterJetSoundLoop.Update();
								cat.thrusterJetSoundLoop.Volume = Mathf.Max(0f, cat.thrusterJetSoundLoop.Volume - 0.005f);
								if (cat.thrusterJetSoundLoop.Volume <= 0f)
								{
									cat.thrusterJetSoundLoop.emitter.alive = false;
									cat.thrusterJetSoundLoop = null;
								}
							}
							if (cat.ClnSlowFallSmoke != null)
							{
								cat.ClnSlowFallSmoke.Destroy();
								cat.ClnSlowFallSmoke = null;
							}
						}
					}
				}
			}

			if (cat.ClnBoostHeat > 0.4f)
			{
				cat.ClnOverheatSmokeCounter++;

				if (cat.ClnOverheatSmokeCounter >= Mathf.Lerp(20, 5, cat.ClnBoostHeat))
				{
					cat.ClnOverheatSmokeCounter = 0;
					EmitOverheatSmoke(player);
				}

				if (UnityEngine.Random.value < 0.25f * cat.ClnBoostHeat)
				{
					player.room.AddObject(new Spark(tailPos.pos + Custom.RNV() * UnityEngine.Random.Range(3f, 15f),
						Custom.RNV() * UnityEngine.Random.Range(2f, 8f),
						Color.Lerp(Color.yellow, Color.red, cat.ClnBoostHeat), null, 7, 25));
				}

				player.gourmandExhausted = cat.ClnBoostHeat > 0.75f;
				player.exhausted = cat.ClnBoostHeat > 0.9f;
				player.lungsExhausted = cat.ClnBoostHeat >= 1f;
			}
		}

		private static void CreateElectricField(Player player, float chargeLevel)
		{
			if (player.room == null) return;

			float fieldRadius = Mathf.Lerp(40f, 120f, chargeLevel / 10f);
			Vector2 center = player.bodyChunks[0].pos;

			for (int i = 0; i < 8; i++)
			{
				float angle = (i / 8f) * 360f * Mathf.Deg2Rad;
				Vector2 pos = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * fieldRadius;
				player.room.AddObject(new ShockWave(pos, 15f, 0.05f, 2));
			}

			for (int i = 0; i < 12; i++)
			{
				float angle = UnityEngine.Random.Range(0f, 360f) * Mathf.Deg2Rad;
				Vector2 pos = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * fieldRadius * UnityEngine.Random.Range(0.8f, 1.2f);
				player.room.AddObject(new Spark(pos, Custom.RNV() * UnityEngine.Random.Range(2f, 6f), new Color(0.3f, 0.7f, 1f, 0.8f), null, 8, 25));
			}

			foreach (var abstractCreature in player.room.abstractRoom.creatures)
			{
				var crit = abstractCreature.realizedCreature;
				if (!crit.dead)
				{
					float distance = Vector2.Distance(crit.mainBodyChunk.pos, center);
					if (distance < fieldRadius)
					{
						float stunPower = Mathf.Lerp(1f, 0.2f, distance / fieldRadius);
						Vector2 attackDirection = crit.firstChunk.pos - player.firstChunk.pos;

						bool isOnBackSlug = false;
						if (crit is Player otherPlayer)
						{
							if (player.slugOnBack != null)
							{
								if (ModManager.JollyCoop && player.slugOnBack.slugcat == otherPlayer) isOnBackSlug = true;
								else if (otherPlayer.isNPC && player.slugOnBack.slugcat == player) isOnBackSlug = true;
							}
						}

						if (crit == player || (crit is Player otherPlayer1 && isOnBackSlug)) continue;

						if (crit is Player otherPlayer2 && otherPlayer2 != player)
						{
							if (ModManager.JollyCoop && Custom.rainWorld.options.friendlyFire)
							{
								int stunFrames = Mathf.RoundToInt(Mathf.Lerp(40, 10, distance / fieldRadius));
								otherPlayer2.Stun(stunFrames);

								Vector2 pushDir = (crit.mainBodyChunk.pos - center).normalized;
								float pushForce = Mathf.Lerp(6f, 1f, distance / fieldRadius);
								foreach (var chunk in crit.bodyChunks)
								{
									chunk.vel += pushDir * pushForce * chunk.mass;
								}
							}
						}
						else if (crit != player && !isOnBackSlug)
						{
							if ((ModManager.JollyCoop && Custom.rainWorld.options.friendlyFire) || !ModManager.JollyCoop)
							{
								if (crit is Player slugNPC && slugNPC.isNPC)
								{
									int stunFrames = Mathf.RoundToInt(Mathf.Lerp(60, 20, distance / fieldRadius));
									crit.Stun(stunFrames);

									Vector2 pushDir = (crit.mainBodyChunk.pos - center).normalized;
									float pushForce = Mathf.Lerp(6f, 1f, distance / fieldRadius);
									foreach (var chunk in crit.bodyChunks)
									{
										chunk.vel += pushDir * pushForce * chunk.mass;
									}
								}
							}
						}
						else
						{
							crit.Stun(Mathf.RoundToInt(Mathf.Lerp(80, 40, distance / fieldRadius)));
							crit.Violence(player.firstChunk, attackDirection, crit.bodyChunks[1], null, Creature.DamageType.Electric,
								Mathf.Lerp(2f, 0.5f, distance / fieldRadius), 120f);
						}
					}
				}
			}

			player.room.PlaySound(SoundID.Zapper_Zap, center, 0.6f, UnityEngine.Random.Range(0.9f, 1.1f));
		}

		public static void EmitOverheatSmoke(Player player)
		{
			if (player.room == null) return;

			var cat = player.GetCat();
			if (cat == null) return;

			float heatLevel = cat.ClnBoostHeat;
			float smokeIntensity = Mathf.Pow(heatLevel, 1.5f);
			Color smokeColor;

			if (heatLevel < 0.7f)
			{
				smokeColor = Color.Lerp(new Color(0.4f, 0.4f, 0.4f, 0.9f), new Color(0.6f, 0.3f, 0.1f, 1f), heatLevel * 1.5f);
			}
			else
			{
				smokeColor = Color.Lerp(new Color(0.6f, 0.3f, 0.1f, 1f), new Color(0.8f, 0.1f, 0.05f, 1f), (heatLevel - 0.7f) / 0.3f);
			}

			Vector2[] smokeOffsets = new Vector2[]
			{
				new Vector2((player.flipDirection < 0 ? 10f : -10f), 0f),   // Левый боковой
				new Vector2((player.flipDirection < 0 ? -10f : 10f), 0f),   // Правый боковой
			};

			Vector2 tailpos = player.bodyChunks[1].pos;

			foreach (Vector2 offset in smokeOffsets)
			{
				int smokeSystems = Mathf.RoundToInt(Mathf.Lerp(1, 2, smokeIntensity));
				for (int i = 0; i < smokeSystems; i++)
				{
					var smokeSystem = new FireSmoke(player.room);
					player.room.AddObject(smokeSystem);

					int particles = Mathf.RoundToInt(Mathf.Lerp(15, 40, smokeIntensity));

					for (int j = 0; j < particles; j++)
					{
						Vector2 vel = Custom.RNV() * UnityEngine.Random.Range(Mathf.Lerp(1f, 3f, smokeIntensity), Mathf.Lerp(5f, 12f, smokeIntensity));
						smokeSystem.EmitSmoke(tailpos, vel + offset, smokeColor, UnityEngine.Random.Range(20, Mathf.RoundToInt(Mathf.Lerp(30, 60, smokeIntensity))));
					}
				}
			}

			if (heatLevel > 0.7f)
			{
				if (heatLevel > 0.9f && UnityEngine.Random.value < 0.3f)
				{
					player.room.AddObject(new ShockWave(player.bodyChunks[1].pos, Mathf.Lerp(10f, 20f, heatLevel),
						Mathf.Lerp(0.1f, 0.25f, heatLevel), Mathf.RoundToInt(Mathf.Lerp(4, 10, heatLevel))));
				}

				if (UnityEngine.Random.value < 0.2f)
				{
					float pitch = Mathf.Lerp(0.7f, 1.3f, heatLevel);
					float volume = Mathf.Lerp(0.4f, 0.9f, heatLevel);
					player.room.PlaySound(SoundID.MENU_Error_Ping, player.bodyChunks[1].pos, volume, pitch);
				}

				if (UnityEngine.Random.value < 0.9f)
				{
					player.room.PlaySound(SoundID.Gate_Electric_Steam_Puff, player.mainBodyChunk.pos,
						Mathf.Clamp(0.5f, 0.01f, 1f) / 3f + Random.Range(0.1f, 0.2f), Random.Range(0.45f, 1.4f));
				}
			}
		}

		private static void PushNearbyPlayers(Player sourcePlayer, Vector2 center, float radius)
		{
			if (sourcePlayer.room?.game == null || !sourcePlayer.room.game.IsArenaSession) return;
			if (sourcePlayer.room.game.Players.Count == 1) return;

			foreach (AbstractCreature abstractPlayer in sourcePlayer.room.game.Players)
			{
				if (abstractPlayer?.realizedCreature is Player otherPlayer && otherPlayer != sourcePlayer)
				{
					float distance = Vector2.Distance(otherPlayer.mainBodyChunk.pos, center);
					if (distance < radius)
					{
						Vector2 pushDir = (otherPlayer.mainBodyChunk.pos - center).normalized;
						float pushForce = Mathf.Lerp(15f, 3f, distance / radius);

						otherPlayer.bodyChunks[0].vel += pushDir * pushForce;
						otherPlayer.bodyChunks[1].vel += pushDir * pushForce;

						if (UnityEngine.Random.value < 0.3f)
						{
							sourcePlayer.room.AddObject(new ShockWave(otherPlayer.mainBodyChunk.pos, 20f, 0.1f, 3));
						}
						if (otherPlayer.SlugCatClass == MoreSlugcatsEnums.SlugcatStatsName.Saint) otherPlayer.SaintStagger(1500);

						sourcePlayer.room.PlaySound(SoundID.Spear_Fragment_Bounce, otherPlayer.mainBodyChunk.pos, 0.5f, 1f);
					}
				}
			}
		}

		public static void AdjustPlayerMovement(Player player, bool isUnderwater, bool isPartiallyUnderwater, bool hasGravity, bool antiGravityActive)
		{
			if (player == null || player.room == null) return;

			var cat = player.GetCat();
			if (cat == null) return;

			Vector2 direction = player.SwimDir(true);

			if (direction == Vector2.zero)
			{
				if (player.input[0].x != 0 || player.input[0].y != 0)
				{
					direction = new Vector2(player.input[0].x, player.input[0].y).normalized;
				}
				else if (player.graphicsModule is PlayerGraphics pg && pg.lookDirection.x != 0)
				{
					direction = new Vector2(pg.lookDirection.x, 0).normalized;
				}
				else
				{
					direction = player.flipDirection < 0 ? Vector2.left : Vector2.right;
				}
			}

			if (!isUnderwater && !antiGravityActive && direction.y > -0.5f)
			{
				direction.y += 0.3f;
				direction.Normalize();
			}

			float baseBoostForce = 4f * 0.4f;
			Vector2 velocityBoost = direction * baseBoostForce;

			float chargeBonus = 1f + (cat.blowCharges / cat.MaxBlowCharges) * 1.5f;
			float heatPenalty = 1f - (cat.ClnBoostHeat * 0.5f);

			if (isUnderwater)
			{
				float waterMultiplier = 30f * chargeBonus;
				player.bodyChunks[0].vel += velocityBoost * waterMultiplier;
				player.bodyChunks[1].vel += velocityBoost * waterMultiplier;

				float maxWaterSpeed = 50f;
				player.bodyChunks[0].vel = Vector2.ClampMagnitude(player.bodyChunks[0].vel, maxWaterSpeed);
				player.bodyChunks[1].vel = Vector2.ClampMagnitude(player.bodyChunks[1].vel, maxWaterSpeed);
				player.bodyChunks[0].vel += Custom.PerpendicularVector(direction) * UnityEngine.Random.Range(-1f, 1f);
			}
			else if (isPartiallyUnderwater)
			{
				float partialMultiplier = 20f * chargeBonus * heatPenalty;
				player.bodyChunks[0].vel += velocityBoost * partialMultiplier;
				player.bodyChunks[1].vel += velocityBoost * partialMultiplier;

				float maxSpeed = 24f;
				player.bodyChunks[0].vel = Vector2.ClampMagnitude(player.bodyChunks[0].vel, maxSpeed);
				player.bodyChunks[1].vel = Vector2.ClampMagnitude(player.bodyChunks[1].vel, maxSpeed);
			}
			else
			{
				float gravityFactor = hasGravity ? Mathf.Clamp01(player.room.gravity / 0.9f) : 0f;
				float airMultiplier = Mathf.Lerp(1.5f, 6f, gravityFactor) * chargeBonus * heatPenalty;

				if (antiGravityActive)
				{
					airMultiplier *= 1.5f;
					if (player.input[0].y > 0) velocityBoost.y += 3f;
					if (player.input[0].y < 0) velocityBoost.y -= 2.5f;
				}
				else
				{
					if (player.input[0].y > 0) velocityBoost.y += 2f;
					if (player.input[0].y < 0) velocityBoost.y -= 1f;
				}

				player.bodyChunks[0].vel += velocityBoost * airMultiplier;
				player.bodyChunks[1].vel += velocityBoost * airMultiplier;

				player.animation = Player.AnimationIndex.DeepSwim;
				player.Blink(80);

				float maxAirSpeed = hasGravity ? 20f : 50f;

				player.bodyChunks[0].vel = Vector2.ClampMagnitude(player.bodyChunks[0].vel, maxAirSpeed);
				player.bodyChunks[1].vel = Vector2.ClampMagnitude(player.bodyChunks[1].vel, maxAirSpeed);

				if (player.room.game.cameras[0] != null)
				{
					float shakeIntensity = antiGravityActive ? 3f : 5f;
					player.room.game.cameras[0].pos += Custom.RNV() * UnityEngine.Random.Range(1f, shakeIntensity);
				}
			}

			float noiseVolume = isUnderwater ? 0.7f : (antiGravityActive ? 1.3f : 1f);
			player.room.InGameNoise(new InGameNoise(player.mainBodyChunk.pos, isUnderwater ? 150f : (antiGravityActive ? 300f : 250f), player, noiseVolume));
		}

		public static void EmitGas(Player player, bool isUnderwater, float heatLevel)
		{
			if (player == null || player.room == null) return;

			Vector2 tailpos = player.bodyChunks[1].pos;
			var cat = player.GetCat();
			float heatIntensity = Mathf.Clamp01(heatLevel * 1.5f);

			if (!isUnderwater)
			{
				int smokeSystems = Mathf.RoundToInt(Mathf.Lerp(1, 3, heatIntensity));

				for (int i = 0; i < smokeSystems; i++)
				{
					var smokeSystem = new FireSmoke(player.room);
					player.room.AddObject(smokeSystem);

					int particles = Mathf.RoundToInt(Mathf.Lerp(15, 40, heatIntensity));

					for (int j = 0; j < particles; j++)
					{
						Vector2 vel = Custom.RNV() * UnityEngine.Random.Range(Mathf.Lerp(1f, 3f, heatIntensity), Mathf.Lerp(5f, 12f, heatIntensity));
						Color smokeColor = Color.Lerp(new Color(0.7f, 0.9f, 1f, 0.6f), new Color(1f, 0.4f, 0.1f, 0.8f), heatIntensity);
						smokeSystem.EmitSmoke(tailpos, vel, smokeColor, UnityEngine.Random.Range(20, Mathf.RoundToInt(Mathf.Lerp(30, 60, heatIntensity))));
					}
				}

				float pitch = Mathf.Lerp(0.7f, 1.5f, heatIntensity);
				float volume = Mathf.Lerp(1.2f, 1.8f, heatIntensity);
				player.room.PlaySound(MoreSlugcatsEnums.MSCSoundID.Throw_FireSpear, tailpos, volume, pitch);

				float waveSize = Mathf.Lerp(40f, 80f, heatIntensity);
				player.room.AddObject(new ShockWave(tailpos, waveSize, Mathf.Lerp(0.15f, 0.3f, heatIntensity),
					Mathf.RoundToInt(Mathf.Lerp(8, 15, heatIntensity)), false));

				if (cat.blowCharges > 1.5f && heatIntensity > 0.3f)
				{
					int sparks = Mathf.RoundToInt(Mathf.Lerp(5, 20, heatIntensity));
					for (int i = 0; i < sparks; i++)
					{
						player.room.AddObject(new Spark(tailpos + Custom.RNV() * 10f, Custom.RNV() * UnityEngine.Random.Range(3f, 20f),
							Color.Lerp(new Color(0.2f, 0.7f, 1f), Color.yellow, heatIntensity), null, 8, 35));
					}
				}
			}
			else
			{
				int bubbles = Mathf.RoundToInt(Mathf.Lerp(25, 60, heatIntensity));

				for (int i = 0; i < bubbles; i++)
				{
					Vector2 vel = Custom.RNV() * UnityEngine.Random.Range(Mathf.Lerp(0.5f, 2f, heatIntensity), Mathf.Lerp(3f, 8f, heatIntensity));
					vel.y += UnityEngine.Random.Range(1f, Mathf.Lerp(2f, 5f, heatIntensity));

					bool isLarge = UnityEngine.Random.value > Mathf.Lerp(0.8f, 0.5f, heatIntensity);
					player.room.AddObject(new HelpingHand.Bubbles(tailpos, vel, isLarge, false));
				}

				player.room.AddObject(new ShockWave(tailpos, Mathf.Lerp(35f, 60f, heatIntensity), Mathf.Lerp(0.03f, 0.08f, heatIntensity),
					Mathf.RoundToInt(Mathf.Lerp(10, 20, heatIntensity))));

				float pitch = Mathf.Lerp(0.4f, 1f, heatIntensity);
				player.room.PlaySound(SoundID.Dart_Maggot_Whizz_By, tailpos, Mathf.Lerp(0.8f, 1.2f, heatIntensity), pitch);
			}

			Color lightColor = isUnderwater ?
				Color.Lerp(Color.cyan, Color.white, heatIntensity * 0.5f) :
				Color.Lerp(new Color(0.3f, 0.6f, 1f), Color.Lerp(Color.yellow, Color.red, heatIntensity), heatIntensity);

			float lightSize = Mathf.Lerp(180f, 280f, heatIntensity);
			float lightDuration = Mathf.Lerp(0.8f, 1.5f, heatIntensity);

			player.room.AddObject(new Explosion.ExplosionLight(tailpos, lightSize, lightDuration,
				Mathf.RoundToInt(Mathf.Lerp(6, 12, heatIntensity)), lightColor));

			player.room.AddObject(new ExplosionSpikes(player.room, tailpos,
				Mathf.RoundToInt(Mathf.Lerp(isUnderwater ? 6 : 10, isUnderwater ? 12 : 20, heatIntensity)),
				Mathf.Lerp(isUnderwater ? 8f : 12f, isUnderwater ? 15f : 25f, heatIntensity),
				Mathf.Lerp(isUnderwater ? 4f : 6f, isUnderwater ? 8f : 12f, heatIntensity),
				Mathf.Lerp(isUnderwater ? 2f : 4f, isUnderwater ? 5f : 8f, heatIntensity),
				Mathf.Lerp(isUnderwater ? 15f : 25f, isUnderwater ? 30f : 45f, heatIntensity), lightColor));

			float boomIntensity = Mathf.Lerp(2.7f, 1f, heatIntensity);
			float boomSize = Mathf.Lerp(40f, 80f, heatIntensity);
			player.room.AddObject(new Explosion(player.room, player, tailpos, 3, boomSize, boomIntensity, boomIntensity / 2f, 40f * boomIntensity, boomIntensity * 30f, player, 0.7f, 40f, 1f));
		}

		public static void UnlockCleanerAbilities(Player player)
		{
			var cat = player.GetCat();
			if (cat == null || player.slugcatStats.name != DiversityEnums.SlugcatStatsName.Cleaner) return;

			if (player.room?.game?.session is StoryGameSession storySession)
			{
				if (storySession.saveState.miscWorldSaveData.SSaiConversationsHad == 2) cat.CanUseThrusters = true;
			}
		}

		private static void StunCreaturesByMass(Room room, Vector2 center, float radius, Player sourcePlayer, float maxMass = 1f)
		{
			if (room == null) return;

			for (int m = 0; m < room.physicalObjects.Length; m++)
			{
				foreach (PhysicalObject obj in room.physicalObjects[m])
				{
					if (obj == null || obj.slatedForDeletetion) continue;

					bool isOnBackSlug = false;
					if (obj is Player otherPlayer)
					{
						if (sourcePlayer.slugOnBack != null)
						{
							if (ModManager.JollyCoop && sourcePlayer.slugOnBack.slugcat == otherPlayer) isOnBackSlug = true;
							else if (otherPlayer.isNPC && otherPlayer.slugOnBack.slugcat == sourcePlayer) isOnBackSlug = true;
						}
					}

					if (isOnBackSlug) continue;
					if (obj == sourcePlayer) continue;
					if (obj is Creature creature0 && creature0.dead) continue;

					if (obj is Player || obj is Creature creature && creature.Template.type == MoreSlugcatsEnums.CreatureTemplateType.SlugNPC) continue;

					float distance = Vector2.Distance(obj.firstChunk.pos, center);
					if (distance >= radius) continue;
					float creatureMass = GetCreatureMass(obj);

					if (creatureMass < maxMass && creatureMass > 0)
					{
						float massFactor = 1f - (creatureMass / maxMass);
						float distanceFactor = 1f - (distance / radius);
						float effectPower = massFactor * distanceFactor;

						ProcessCreatureStun(obj, center, distance, effectPower, sourcePlayer);

						if (effectPower > 0.3f)
						{
							room.AddObject(new ShockWave(obj.firstChunk.pos, 15f * effectPower, 0.05f * effectPower, Mathf.RoundToInt(3 * effectPower)));

							if (effectPower > 0.5f)
							{
								for (int i = 0; i < Mathf.RoundToInt(3 * effectPower); i++)
								{
									room.AddObject(new Spark(obj.firstChunk.pos + Custom.RNV() * 5f,
										Custom.RNV() * UnityEngine.Random.Range(2f, 8f), new Color(0.3f, 0.7f, 1f, 0.6f), null, 5, 15));
								}
							}
						}
					}
				}
			}

			if (room.waterObject != null)
			{
				float waterMultiplier = 1f + sourcePlayer.bodyChunks[1].submersion * 1.5f;
				room.waterObject.Explosion(sourcePlayer.bodyChunks[1].pos, 60f * waterMultiplier, waterMultiplier * 2f);
			}
		}

		private static float GetCreatureMass(PhysicalObject obj)
		{
			if (obj == null) return 0f;

			if (obj is Creature creature)
			{
				return creature.TotalMass / 10f;
			}

			return 0f;
		}

		private static void ProcessCreatureStun(PhysicalObject obj, Vector2 center, float distance, float effectPower, Player sourcePlayer)
		{
			if (obj == null) return;
			if (obj is Creature creature && creature is not Player player && creature.Template.type != MoreSlugcatsEnums.CreatureTemplateType.SlugNPC && !creature.dead)
			{
				if (creature == null) return;
				int stunFrames = Mathf.RoundToInt(Mathf.Lerp(100, 20, 1f - effectPower));
				creature.Stun(stunFrames);

				Vector2 pushDir = (creature.mainBodyChunk.pos - center).normalized;
				float pushForce = Mathf.Lerp(20f, 5f, 1f - effectPower);
				foreach (var chunk in creature.bodyChunks) chunk.vel += pushDir * pushForce * chunk.mass;

				if (creature is Leech leech)
				{
					leech.LoseAllGrasps();
					if (effectPower > 0.5f && UnityEngine.Random.value < 0.3f) leech.Die();
					creature.room?.PlaySound(SoundID.Leech_Detatch_Player, creature.mainBodyChunk);
				}
				else if (creature is Fly fly)
				{
					if (effectPower > 0.4f) fly.Die();
				}
				else if (ModManager.Watcher && creature is Barnacle barnacle)
				{
					if (effectPower > 0.7f) barnacle.LoseShell();
				}
				else if (creature is Spider || creature is BigSpider)
				{
					if (effectPower > (creature is BigSpider ? 0.5f : 0.1f)) foreach (var grasp in creature.grasps) if (grasp != null) grasp.Release();
				}
				else creature.LoseAllGrasps();

				if (creature.room != null && effectPower > 0.5f)
				{
					creature.room.PlaySound(SoundID.Spear_Fragment_Bounce, creature.mainBodyChunk.pos, Mathf.Lerp(0.3f, 1f, effectPower), UnityEngine.Random.Range(0.8f, 1.2f));
				}
			}
		}

		public static void Energy_Swallow(Player self, int grasp)
		{
			if (self.grasps[grasp]?.grabbed == null) return;

			AbstractPhysicalObject abstractPhysicalObject = self.grasps[grasp].grabbed.abstractPhysicalObject;
			self.objectInStomach = abstractPhysicalObject;

			if (ModManager.MMF && self.room.game.session is StoryGameSession storySession)
			{
				storySession.RemovePersistentTracker(self.objectInStomach);
			}

			self.ReleaseGrasp(grasp);
			self.objectInStomach.realizedObject.RemoveFromRoom();
			self.objectInStomach.Abstractize(self.abstractCreature.pos);
			self.objectInStomach.Room.RemoveEntity(self.objectInStomach);

			bool isConvertedToEnergy = false;
			float addedBlowCharges = 0f;
			float addedGasCharges = 0f;

			if (abstractPhysicalObject.type == DLCSharedEnums.AbstractObjectType.SingularityBomb)
			{
				addedBlowCharges = DiversityOptions.SingularityFuel.Value;
				isConvertedToEnergy = true;
			}
			else if (abstractPhysicalObject.type == AbstractPhysicalObject.AbstractObjectType.ScavengerBomb)
			{
				addedBlowCharges = DiversityOptions.ScavengerBombFuel.Value;
				isConvertedToEnergy = true;
			}
			else if (abstractPhysicalObject.type == AbstractPhysicalObject.AbstractObjectType.NSHSwarmer)
			{
				addedBlowCharges = DiversityOptions.NSHNeuronFuel.Value;
				isConvertedToEnergy = true;
			}
			else if (abstractPhysicalObject.type == AbstractPhysicalObject.AbstractObjectType.SSOracleSwarmer)
			{
				addedBlowCharges = DiversityOptions.SSNeuronFuel.Value;
				isConvertedToEnergy = true;
			}
			else if (abstractPhysicalObject.type == AbstractPhysicalObject.AbstractObjectType.SLOracleSwarmer)
			{
				addedBlowCharges = DiversityOptions.SLNeuronFuel.Value;
				isConvertedToEnergy = true;
			}
			else if (abstractPhysicalObject.type == AbstractPhysicalObject.AbstractObjectType.Lantern)
			{
				addedBlowCharges = DiversityOptions.LanternFuel.Value;
				isConvertedToEnergy = true;
			}
			else if (abstractPhysicalObject.type == AbstractPhysicalObject.AbstractObjectType.FlareBomb)
			{
				addedBlowCharges = DiversityOptions.FlareBombFuel.Value;
				isConvertedToEnergy = true;
			}
			else if (abstractPhysicalObject.type == AbstractPhysicalObject.AbstractObjectType.FirecrackerPlant)
			{
				addedBlowCharges = DiversityOptions.FirecrackerFuel.Value;
				isConvertedToEnergy = true;
			}
			else if (abstractPhysicalObject.type == AbstractPhysicalObject.AbstractObjectType.Rock)
			{
				addedBlowCharges = DiversityOptions.RockFuel.Value;
				isConvertedToEnergy = true;
			}
			else if (abstractPhysicalObject.type == AbstractPhysicalObject.AbstractObjectType.PuffBall)
			{
				addedGasCharges = DiversityOptions.PuffballGas.Value;
				isConvertedToEnergy = true;
			}
			else if (abstractPhysicalObject.type == AbstractPhysicalObject.AbstractObjectType.BubbleGrass)
			{
				addedGasCharges = DiversityOptions.BubbleGrassGas.Value;
				isConvertedToEnergy = true;
			}
			else if (abstractPhysicalObject.type == AbstractPhysicalObject.AbstractObjectType.FlyLure)
			{
				addedGasCharges = DiversityOptions.FlyLureGas.Value;
				isConvertedToEnergy = true;
			}

			float newBlowCharges = self.GetCat().blowCharges + addedBlowCharges;
			float newGasCharges = self.GetCat().gasCharges + addedGasCharges;

			bool blowChargesFull = newBlowCharges >= self.GetCat().MaxBlowCharges;
			bool gasChargesFull = newGasCharges >= self.GetCat().MaxGasCharges;

			if (blowChargesFull && gasChargesFull)
			{
				self.objectInStomach = abstractPhysicalObject;
				isConvertedToEnergy = false;
			}
			else
			{
				self.GetCat().blowCharges = Mathf.Min(newBlowCharges, self.GetCat().MaxBlowCharges);
				self.GetCat().gasCharges = Mathf.Min(newGasCharges, self.GetCat().MaxGasCharges);
			}

			if (isConvertedToEnergy)
			{
				if (DiversityOptions.Disgusting_sounds.Value)
				{
					self.room.PlaySound(SoundID.Bro_Digestion_Init, self.mainBodyChunk, false, 25f, 1f);
				}
				self.objectInStomach = null;
			}
		}

		public static void Energy_Eat(Player self, IPlayerEdible edible)
		{
			if (self.GetCat() == null) return;

			float addedBlowCharges = 0f;
			float addedGasCharges = 0f;

			if (edible is KarmaFlower)
			{
				addedBlowCharges = DiversityOptions.KarmaFlowerFuel.Value;
			}
			else if (edible is JellyFish)
			{
				addedBlowCharges = DiversityOptions.JellyFishFuel.Value;
			}
			else if (edible is GooieDuck)
			{
				addedGasCharges = DiversityOptions.GooieDuckGas.Value;
			}
			else if (edible is SlimeMold)
			{
				addedGasCharges = DiversityOptions.SlimeMoldGas.Value;
			}
			else if (edible is GlowWeed)
			{
				addedGasCharges = DiversityOptions.GlowWeedGas.Value;
			}
			if (edible is FireEgg)
			{
				addedBlowCharges = DiversityOptions.FireEggFuel.Value;
			}

			float newBlowCharges = self.GetCat().blowCharges + addedBlowCharges;
			float newGasCharges = self.GetCat().gasCharges + addedGasCharges;

			self.GetCat().blowCharges = Mathf.Min(newBlowCharges, self.GetCat().MaxBlowCharges);
			self.GetCat().gasCharges = Mathf.Min(newGasCharges, self.GetCat().MaxGasCharges);
		}
	}
}