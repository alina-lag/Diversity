using MoreSlugcats;
using System.Collections.Generic;
using UnityEngine;

namespace Diversity
{
	public class ClassMechanicsTinkerer
	{
		public static void Init()
		{
			On.Player.Update += (orig, self, eu) =>
			{
				orig(self, eu);

				Holding_Gooieduck(self);
				GravityUpdate(self);
			};
			On.Player.HeavyCarry += LightCarry;
			On.Player.ctor += Perma_Wounded;
			On.Player.NewRoom += GravityUpdate_NewRoom;
			On.Player.ThrownSpear += Spear_Exhaust;
			On.Player.ObjectEaten += Gooieduck_Allergy;
			On.SporeCloud.Update += Spore_Allergy;
			On.Player.SwallowObject += SpewOut_Puff;
			On.Player.ObjectEaten += Mushroom_Allergy;
		}

		public static bool LightCarry(On.Player.orig_HeavyCarry orig, Player self, PhysicalObject obj)
		{
			if (self.slugcatStats.name == DiversityEnums.SlugcatStatsName.Tinkerer)
			{
				if (obj is DangleFruit or DandelionPeach or SwollenWaterNut or JellyFish or Lantern or
					LillyPuck or FireEgg or Hazer or VultureGrub or OracleSwarmer or GlowWeed or EggBugEgg or LUTSSwarmer or HookerPlantFruit)
				{
					return false;
				}
			}
			return orig(self, obj);
		}

		public static void Perma_Wounded(On.Player.orig_ctor orig, Player self, AbstractCreature abstractCreature, World world)
		{
			orig(self, abstractCreature, world);

			if (self.slugcatStats.name == DiversityEnums.SlugcatStatsName.Tinkerer)
			{
				(self.State as PlayerState).permanentDamageTracking = 0.401;
				self.saintWeakness = int.MaxValue;
			}
		}

		public static void Spear_Exhaust(On.Player.orig_ThrownSpear orig, Player self, Spear spear)
		{
			orig(self, spear);

			if (self.slugcatStats.name != DiversityEnums.SlugcatStatsName.Tinkerer) return;

			bool canPowerThrow = !self.gourmandExhausted && !self.exhausted;

			if (canPowerThrow)
			{
				self.AerobicIncrease(5f);
				self.lungsExhausted = true;
				spear.spearDamageBonus = 1.5f;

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
				spear.spearDamageBonus = 0.7f;
			}
		}

		public static void GravityUpdate(Player self)
		{
			if (self.slugcatStats.name == DiversityEnums.SlugcatStatsName.Tinkerer)
			{
				UpdatePlayerGravity(self);
			}
		}

		public static void GravityUpdate_NewRoom(On.Player.orig_NewRoom orig, Player self, Room newRoom)
		{
			orig(self, newRoom);

			if (self.slugcatStats.name == DiversityEnums.SlugcatStatsName.Tinkerer)
			{
				UpdatePlayerGravity(self);
			}
		}

		public static Dictionary<AbstractPhysicalObject.AbstractObjectType, float> _objGravityMap;
		public static HashSet<CreatureTemplate.Type> _lightCreatures;

		public static void EnsureMaps()
		{
			if (_objGravityMap != null) return;

			_objGravityMap = new Dictionary<AbstractPhysicalObject.AbstractObjectType, float>(16)
			{
				{ AbstractPhysicalObject.AbstractObjectType.FirecrackerPlant, 0.8f },
				{ AbstractPhysicalObject.AbstractObjectType.SLOracleSwarmer, 0.8f },
				{ AbstractPhysicalObject.AbstractObjectType.SSOracleSwarmer, 0.8f },
				{ AbstractPhysicalObject.AbstractObjectType.OverseerCarcass, 0.8f },
				{ AbstractPhysicalObject.AbstractObjectType.NSHSwarmer, 0.8f },
				{ AbstractPhysicalObject.AbstractObjectType.DataPearl, 0.8f },
				{ AbstractPhysicalObject.AbstractObjectType.PuffBall, 0.8f },
				{ AbstractPhysicalObject.AbstractObjectType.WaterNut, 0.8f },
				{ AbstractPhysicalObject.AbstractObjectType.FlyLure, 0.8f },
				{ AbstractPhysicalObject.AbstractObjectType.BubbleGrass, 0.7f },
				{ MoreSlugcatsEnums.AbstractObjectType.FireEgg, 0.9f },
			};

			_objGravityMap[DiversityEnums.AbstractObjectType.HookerPlantFruit] = 0.8f;
			_objGravityMap[DiversityEnums.AbstractObjectType.LUTSSwarmer] = 0.8f;

			_lightCreatures = new HashSet<CreatureTemplate.Type>
			{
				CreatureTemplate.Type.VultureGrub,
				CreatureTemplate.Type.Hazer
			};
		}

		public static void UpdatePlayerGravity(Player self)
		{
			EnsureMaps();

			if (self.objectInStomach == null)
			{
				self.customPlayerGravity = 0.8f;
				return;
			}

			if (self.objectInStomach.type == AbstractPhysicalObject.AbstractObjectType.Creature &&
				self.objectInStomach is AbstractCreature ac && _lightCreatures.Contains(ac.creatureTemplate.type))
			{
				self.customPlayerGravity = 0.8f;
				return;
			}

			if (_objGravityMap.TryGetValue(self.objectInStomach.type, out var g))
			{
				self.customPlayerGravity = g;
				return;
			}

			self.customPlayerGravity = 1f;
		}

		public static void Holding_Gooieduck(Player self)
		{
			if (self.slugcatStats.name != DiversityEnums.SlugcatStatsName.Tinkerer || !DiversityOptions.Allergy.Value) return;

			bool holdingAllergen = false;

			for (int i = 0; i < self.grasps.Length; i++)
			{
				if (self.grasps[i]?.grabbed is GooieDuck || self.grasps[i]?.grabbed is PuffBall)
				{
					holdingAllergen = true;
					break;
				}
			}

			if (holdingAllergen)
			{
				self.gourmandExhausted = true;
				self.exhausted = true;
				self.slugcatStats.runspeedFac = 0.7f;
				self.slugcatStats.poleClimbSpeedFac = 0.6f;
				self.slugcatStats.corridorClimbSpeedFac = 0.6f;
			}
			else
			{
				self.gourmandExhausted = false;
				self.exhausted = false;
				self.slugcatStats.runspeedFac = 1.1f;
				self.slugcatStats.poleClimbSpeedFac = 1.3f;
				self.slugcatStats.corridorClimbSpeedFac = 1f;
			}
		}

		public static void Gooieduck_Allergy(On.Player.orig_ObjectEaten orig, Player self, IPlayerEdible edible)
		{
			orig(self, edible);

			if (self.slugcatStats.name != DiversityEnums.SlugcatStatsName.Tinkerer || !DiversityOptions.Allergy.Value) return;

			if (edible is GooieDuck)
			{
				TinkererAllergySystem.ApplyAllergy(self, AllergyType.GooieDuck);
			}
		}

		public static void Spore_Allergy(On.SporeCloud.orig_Update orig, SporeCloud self, bool eu)
		{
			orig(self, eu);

			if (self.checkInsectsDelay > -1)
			{
				self.checkInsectsDelay--;
				if (self.checkInsectsDelay < 1)
				{
					self.checkInsectsDelay = 20;

					foreach (var abstractCreature in self.room.abstractRoom.creatures)
					{
						if (abstractCreature.realizedCreature is Player player && player.slugcatStats.name == DiversityEnums.SlugcatStatsName.Tinkerer && DiversityOptions.Allergy.Value)
						{
							float distance = Vector2.Distance(self.pos, player.mainBodyChunk.pos);
							float maxDistance = self.rad + 100f;
							if (distance < maxDistance)
							{
								float intensity = 1f - (distance / maxDistance);
								TinkererAllergySystem.ApplyAllergy(player, AllergyType.SporeCloud, intensity);
							}
						}
					}
				}
			}
		}

		public static void SpewOut_Puff(On.Player.orig_SwallowObject orig, Player self, int grasp)
		{
			orig(self, grasp);
			if (self.slugcatStats.name != DiversityEnums.SlugcatStatsName.Tinkerer || !DiversityOptions.Allergy.Value) return;

			UpdatePlayerGravity(self);

			if (self.objectInStomach?.type == AbstractPhysicalObject.AbstractObjectType.PuffBall)
			{
				TinkererAllergySystem.ApplyAllergy(self, AllergyType.PuffBall);
			}
		}

		public static void Mushroom_Allergy(On.Player.orig_ObjectEaten orig, Player self, IPlayerEdible edible)
		{
			orig(self, edible);

			if (self.slugcatStats.name != DiversityEnums.SlugcatStatsName.Tinkerer || !DiversityOptions.Allergy.Value) return;

			if (edible is Mushroom && self.mushroomCounter > 0)
			{
				TinkererAllergySystem.ApplyAllergy(self, AllergyType.Mushroom);
			}
		}
	}
}