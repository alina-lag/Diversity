using MoreSlugcats;
using Noise;
using RWCustom;
using Smoke;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Diversity
{
	public static class ClassMechanicsDescendant
	{
		public static void Init()
		{
			On.PlayerGraphics.InitiateSprites += (orig, self, sLeaser, rCam) =>
			{
				orig(self, sLeaser, rCam);

				if ((self.owner as Player).slugcatStats.name != DiversityEnums.SlugcatStatsName.Descendant) return;

				sLeaser.sprites[3].SetElementByName("HeadB0");
				if (!sLeaser.sprites[9].element.name.Contains("FaceC") && !sLeaser.sprites[9].element.name.Contains("Dead") && !sLeaser.sprites[9].element.name.Contains("Stunned"))
					sLeaser.sprites[9].SetElementByName("FaceC" + sLeaser.sprites[9].element.name.Substring("FaceA".Length));
			};
			On.PlayerGraphics.DrawSprites += (orig, self, sLeaser, rCam, timeStacker, camPos) =>
			{
				orig(self, sLeaser, rCam, timeStacker, camPos);

				if ((self.owner as Player).slugcatStats.name != DiversityEnums.SlugcatStatsName.Descendant) return;

				if (!sLeaser.sprites[3].element.name.Contains("HeadB")) sLeaser.sprites[3].SetElementByName("HeadB" + sLeaser.sprites[3].element.name.Substring("HeadA".Length));
				if (!sLeaser.sprites[9].element.name.Contains("FaceC") && !sLeaser.sprites[9].element.name.Contains("Dead") && !sLeaser.sprites[9].element.name.Contains("Stunned"))
					sLeaser.sprites[9].SetElementByName(((self.blink > 0 || self.SaintFaceCondition()) ? "FaceB" : "FaceC") + sLeaser.sprites[9].element.name.Substring("FaceA".Length));
			};
			On.Player.Update += (orig, self, eu) =>
			{
				orig(self, eu);

				BurnDa_BubbleWeed(self);
			};
			On.Player.LungUpdate += AhMyLungs;
			On.Player.Die += Dead;
			On.RegionGate.customKarmaGateRequirements += Descendant_CanTravel;
			On.Player.MovementUpdate += Pyro_Jump;
			On.Player.ObjectEaten += Hypothermia_Eaten;
			On.Player.SwallowObject += Hypothermia_Stomach;
			On.RainCycle.ctor += Extended_RainTimer;
		}

		public static void BurnDa_BubbleWeed(Player self)
		{
			if (self.slugcatStats.name != DiversityEnums.SlugcatStatsName.Descendant) return;

			for (int i = 0; i < self.grasps.Length; i++)
			{
				var grasp = self.grasps[i];
				if (grasp?.grabbed == null) continue;

				var obj = grasp.grabbed;
				var absType = obj.abstractPhysicalObject;

				if (self.room != null && absType is BubbleGrass.AbstractBubbleGrass bubble && bubble.oxygenLeft > 0f && obj is BubbleGrass grass && grass.grabbedBy.Count > 0)
				{
					bubble.oxygenLeft -= 0.04f;
					if (Random.value < 0.1f)
					{
						self.room.AddObject(new Smolder(self.room, grass.firstChunk.pos, grass.firstChunk, null));
					}
				}
			}
		}

		public static void AhMyLungs(On.Player.orig_LungUpdate orig, Player self)
		{
			orig(self);

			if (self.airInLungs <= 0f && self.slugcatStats.name == DiversityEnums.SlugcatStatsName.Descendant)
			{
				Vector2 pos = self.firstChunk.pos;
				float currentCharges = Mathf.Min(self.GetCat().pyroCharges, self.GetCat().MaxPyroCharges);
				self.room.AddObject(new Explosion
					(self.room, self, pos, 5 + (int)currentCharges, 110f + currentCharges * 10, 5f + currentCharges, 1.1f + currentCharges,
					60f + currentCharges, 0.3f + currentCharges, self, 0.8f + currentCharges, 0f, 1f));
				for (int i = 0; i < 14; i++)
				{
					self.room.AddObject(new Explosion.ExplosionSmoke(pos, Custom.RNV() * 5f * UnityEngine.Random.value, 1f));
				}

				self.room.AddObject(new Explosion.ExplosionLight(pos, 160f + currentCharges * 10, 1f, 3 + (int)currentCharges, Color.white));
				self.room.AddObject(new ShockWave(pos, 60f + currentCharges * 3, 0.045f, 4));
				for (int j = 0; j < 20; j++)
				{
					Vector2 vector = Custom.RNV();
					self.room.AddObject(new Spark(pos + vector * UnityEngine.Random.value * 40f, vector * Mathf.Lerp(4f, 30f, UnityEngine.Random.value), Color.white, null, 4, 18));
				}

				self.room.ScreenMovement(pos, default(Vector2), 0.7f);
				for (int k = 0; k < self.abstractPhysicalObject.stuckObjects.Count; k++)
				{
					self.abstractPhysicalObject.stuckObjects[k].Deactivate();
				}

				self.room.PlaySound(SoundID.Fire_Spear_Explode, pos, self.abstractCreature);
				self.room.InGameNoise(new InGameNoise(pos, 8000f, self, 1f));
				self.Die();
			}
		}

		public static void Dead(On.Player.orig_Die orig, Player self)
		{
			orig(self);

			if (self.dead && self.slugcatStats.name == DiversityEnums.SlugcatStatsName.Descendant)
			{
				Room room = self.room;
				Vector2 pos = self.mainBodyChunk.pos;
				Color color = self.ShortCutColor();
				float currentCharges = Mathf.Min(self.GetCat().pyroCharges, self.GetCat().MaxPyroCharges);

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

		public static void Descendant_CanTravel(On.RegionGate.orig_customKarmaGateRequirements orig, RegionGate self)
		{
			orig(self);
			if (self.room.game.IsStorySession && self.room.game.StoryCharacter == DiversityEnums.SlugcatStatsName.Descendant)
			{
				if (self.room.abstractRoom.name == "GATE_SU_HI")
				{
					self.karmaRequirements[0] = RegionGate.GateRequirement.ThreeKarma;
					self.karmaRequirements[1] = RegionGate.GateRequirement.OneKarma;
				}
			}
		}

		public static void Pyro_Jump(On.Player.orig_MovementUpdate orig, Player self, bool eu)
		{
			orig(self, eu);

			if (self.slugcatStats.name != DiversityEnums.SlugcatStatsName.Descendant) return;

			bool shouldActivate = false;
			var cat = self.GetCat();

			if (ModManager.Watcher) shouldActivate = self.input[0].spec;
			else if (DiversityOptions.SpecialNoWatcher.Value != KeyCode.None) shouldActivate = Input.GetKey(DiversityOptions.SpecialNoWatcher.Value);
			else shouldActivate = self.wantToJump > 0 && self.input[0].pckp;

			Room room = self.room;
			Vector2 pos = self.mainBodyChunk.pos;
			Color color = self.ShortCutColor();

			if (cat.PyrojumpCountdown > 0f)
			{
				cat.PyrojumpCountdown = Mathf.Max(0f, cat.PyrojumpCountdown - 1f);
				cat.didPyrojump = true;
				cat.CanPyrojump = false;
			}
			if (cat.pyroCharges >= 1 || self.FoodInStomach >= 3) cat.JumpAttempts = 0;
			if (cat.PyrojumpCountdown == 0f && self.Consious)
			{
				cat.CanPyrojump = true;

				if (shouldActivate)
				{
					cat.didPyrojump = true;
					cat.PyrojumpCountdown = 160f;
					self.Blink(20);

					float currentCharges = Mathf.Min(cat.pyroCharges, cat.MaxPyroCharges);
					int sparkCount = Mathf.RoundToInt(cat.MaxPyroCharges + currentCharges * 5);

					for (int i = 0; i < sparkCount; i++) room.AddObject(new Spark(pos + Custom.RNV() * 50f, Custom.RNV() * 10f, Color.white, null, 6, 12));
					if (currentCharges == cat.MaxPyroCharges) room.AddObject(new Explosion.ExplosionLight(pos, 250f, 1.5f, 10, Color.yellow));

					room.AddObject(new Explosion(room, self, pos, 3, 250f, 2.7f + currentCharges, 1.2f + currentCharges, 280f, 0.25f + currentCharges, self, 0.7f, 160f, 1f));
					for (int i = 0; i < 12; i++) room.AddObject(new Explosion.ExplosionSmoke(pos, Custom.RNV() * 5f * UnityEngine.Random.value, 1f));
					room.AddObject(new Explosion.ExplosionLight(pos, 210f, 1f, 7, color));
					room.AddObject(new Explosion.ExplosionLight(pos, 160f, 1f, 3, new Color(0.243f, 0.322f, 0.702f)));
					room.AddObject(new ExplosionSpikes(room, pos, 8, 30f, 20f, 7f + currentCharges / 1.5f, 10f + currentCharges / 1.5f, color));
					room.AddObject(new ShockWave(pos, 70f + currentCharges * 5, 0.25f + currentCharges, 6, false));
					room.AddObject(new SootMark(self.room, pos, 80f, true));
					room.ScreenMovement(new Vector2?(pos), default, 1.3f);
					room.PlaySound(SoundID.Fire_Spear_Explode, pos, 1f, 1f);
					room.PlaySound(SoundID.Death_Lightning_Spark_Object, pos, 1f, 0.5f);
					room.InGameNoise(new InGameNoise(pos, 800f, self, 1f));

					if (self.input[0].y == 1)
					{
						self.bodyChunks[0].vel = new Vector2(14f * self.input[0].x, 20f + currentCharges / 0.75f);
						self.bodyChunks[1].vel = new Vector2(13f * self.input[0].x, 19f + currentCharges / 0.75f);
						self.jumpBoost = 8f + currentCharges / 1.5f;
					}
					else if (self.input[0].y == -1)
					{
						self.bodyChunks[0].vel = new Vector2(14f * self.input[0].x, -20f - currentCharges / 0.75f);
						self.bodyChunks[1].vel = new Vector2(13f * self.input[0].x, -19f - currentCharges / 0.75f);
						self.jumpBoost = 6f + currentCharges / 2f;
					}
					else if (self.input[0].x != 0)
					{
						self.bodyChunks[0].vel.y = Mathf.Min(self.bodyChunks[0].vel.y, 0f) + 12f + currentCharges / 0.75f;
						self.bodyChunks[1].vel.y = Mathf.Min(self.bodyChunks[1].vel.y, 0f) + 11f + currentCharges / 0.75f;
						self.bodyChunks[0].vel.x = 20f * self.input[0].x + currentCharges / 0.75f;
						self.bodyChunks[1].vel.x = 17f * self.input[0].x + currentCharges / 0.75f;
						self.jumpBoost = 10f + currentCharges / 0.75f;
					}
					else
					{
						self.bodyChunks[0].vel.y = 20f + currentCharges / 0.75f;
						self.bodyChunks[1].vel.y = 19f + currentCharges / 0.75f;
						self.jumpBoost = 8f + currentCharges / 0.75f;
					}

					self.animation = Player.AnimationIndex.RocketJump;

					if (!DiversityOptions.OP_abilities.Value)
					{
						if (cat.pyroCharges >= 1) cat.pyroCharges -= 1f;
						else
						{
							if (self.FoodInStomach >= 3) self.SubtractFood(3);
							else
							{
								self.Stun(60 * cat.JumpAttempts);
								if (!DiversityOptions.No_overheat.Value) cat.JumpAttempts++;
							}
						}
					}
				}
			}
			else cat.CanPyrojump = false;

			if (cat.JumpAttempts >= (cat.MaxJumpAttempts - 2))
			{
				if (UnityEngine.Random.value < 0.25f) room.AddObject(new Explosion.ExplosionSmoke(pos, Custom.RNV() * 2f * UnityEngine.Random.value, 1f));
				if (UnityEngine.Random.value < 0.5f) room.AddObject(new Spark(pos, Custom.RNV(), Color.yellow, null, 4 * cat.JumpAttempts, 8 * cat.JumpAttempts));
			}
			if (cat.JumpAttempts >= cat.MaxJumpAttempts) self.PyroDeath();
		}

		public static void Hypothermia_Eaten(On.Player.orig_ObjectEaten orig, Player self, IPlayerEdible edible)
		{
			if (self.slugcatStats.name != DiversityEnums.SlugcatStatsName.Descendant)
			{
				orig(self, edible);
				return;
			}
			if (self.GetCat().useFuelInsteadOfSwallow == false)
			{
				orig(self, edible);
				return;
			}
			if (self.room.roomSettings.DangerType != DLCSharedEnums.RoomRainDangerType.Blizzard)
			{
				orig(self, edible);
				return;
			}

			float hypothermiaChange = 0f;

			if (edible is GlowWeed)
			{
				hypothermiaChange = DiversityOptions.GlowWeedRec.Value;
			}
			else if (edible is WaterNut)
			{
				hypothermiaChange = DiversityOptions.WaterNutRec.Value;
			}
			else if (edible is SlimeMold)
			{
				hypothermiaChange = DiversityOptions.SlimeMoldRec.Value;
			}
			else if (edible is Mushroom)
			{
				hypothermiaChange = DiversityOptions.MushroomRec.Value;
				self.mushroomCounter += 320;
			}

			if (hypothermiaChange != 0f)
			{
				self.Hypothermia += hypothermiaChange;
				self.Hypothermia = Mathf.Clamp(self.Hypothermia, 0f, 2f);
			}

			orig(self, edible);
		}

		public static void Hypothermia_Stomach(On.Player.orig_SwallowObject orig, Player self, int grasp)
		{
			if (self.slugcatStats.name != DiversityEnums.SlugcatStatsName.Descendant)
			{
				orig(self, grasp);
				return;
			}
			var grasped = self.grasps[grasp]?.grabbed;
			if (grasped == null)
			{
				return;
			}
			if (!self.GetCat().useFuelInsteadOfSwallow)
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

			bool isBlizzard = self.room.roomSettings.DangerType == DLCSharedEnums.RoomRainDangerType.Blizzard;

			float pyroAdd = 0f;
			float hypothermiaChange = 0f;
			bool isConvertedToEnergy = false;

			switch (obj.type.ToString())
			{
				case "ScavengerBomb":
					pyroAdd = DiversityOptions.ScavengerBombRec.Value;
					if (isBlizzard) hypothermiaChange = DiversityOptions.ScavengerBombHeat.Value;
					self.AddFood(2);
					isConvertedToEnergy = true;
					break;

				case "FirecrackerPlant":
					pyroAdd = DiversityOptions.FireCrackerRec.Value;
					if (isBlizzard) hypothermiaChange = DiversityOptions.FireCrackerHeat.Value;
					self.AddFood(1);
					isConvertedToEnergy = true;
					break;

				case "FlareBomb":
					pyroAdd = DiversityOptions.FlareBombRec.Value;
					isConvertedToEnergy = true;
					break;

				case "Lantern":
					pyroAdd = DiversityOptions.LanternRec.Value;
					isConvertedToEnergy = true;
					break;

				case "SingularityBomb":
					pyroAdd = DiversityOptions.SingularityBombRec.Value;
					isConvertedToEnergy = true;
					break;
			}

			if (isConvertedToEnergy)
			{
				self.ReleaseGrasp(grasp);
				obj.realizedObject?.RemoveFromRoom();
				obj.Abstractize(self.abstractCreature.pos);
				obj.Room.RemoveEntity(obj);

				if (pyroAdd > 0f && self.GetCat().pyroCharges < self.GetCat().MaxPyroCharges)
				{
					self.GetCat().pyroCharges = Mathf.Min(self.GetCat().pyroCharges + pyroAdd, self.GetCat().MaxPyroCharges);
				}
				if (hypothermiaChange != 0f)
				{
					self.Hypothermia += hypothermiaChange;
					self.Hypothermia = Mathf.Clamp(self.Hypothermia, 0f, 2f);
				}

				self.room.PlaySound(DiversityOptions.Disgusting_sounds.Value ? SoundID.Firecracker_Burn : SoundID.Slugcat_Swallow_Item, self.mainBodyChunk, false, 0.25f, 1f);
			}
			else orig(self, grasp);
		}

		public static void Extended_RainTimer(On.RainCycle.orig_ctor orig, RainCycle self, World world, float minutes)
		{
			if (world.game.StoryCharacter == DiversityEnums.SlugcatStatsName.Descendant &&
			   (world.region.name == "OE" || world.region.name == "UG" || world.region.name == "LF" || world.region.name == "OL"))
			{
				minutes = UnityEngine.Random.Range(7f, 10f);
			}

			orig(self, world, minutes);
		}
	}
}