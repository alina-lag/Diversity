using LizardCosmetics;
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
	public class ForestLizardHooks
	{
		public static void Apply()
		{
			On.Lizard.ctor += Lizard_ctor;
			On.LizardGraphics.ctor += LizardGraphics_ctor;
			//On.LizardGraphics.AddToContainer += (orig, self, sLeaser, rCam, newContainer) =>
			//{
			//	if (sLeaser == null || sLeaser.sprites == null || sLeaser.sprites.Length == 0)
			//	{
			//		Plugin.Logger?.LogWarning($"[Diversity] LizardGraphics.AddToContainer: sprites array is null or empty for {self.lizard?.Template?.type}, skipping.");
			//		return;
			//	}
			//	if (newContainer == null) newContainer = rCam.ReturnFContainer("Midground");
			//	orig(self, sLeaser, rCam, newContainer);
			//};
			On.LizardGraphics.ApplyPalette += Winter_ForestCosmetic;
			On.LizardGraphics.InitiateSprites += (orig, self, sLeaser, rCam) =>
			{
				orig(self, sLeaser, rCam);
				if (sLeaser.sprites == null || sLeaser.sprites.Length == 0) Plugin.Logger?.LogError($"[Diversity] InitiateSprites: sprites array is null or empty after orig!");
			};
			On.LizardGraphics.HeadColor += HeadColor;
			//On.Lizard.Update += (orig, self, eu) =>
			//{
			//	if ((self == null || self.room == null || self.graphicsModule == null) && _headColors.ContainsKey(self)) _headColors.Remove(self);
			//	orig(self, eu);
			//};
			On.Player.Update += (orig, self, eu) =>
			{
				orig(self, eu);

				if (self.dead || self == null || self.room == null || self.room.game == null) return;
				if (!ModManager.JollyCoop) return;

				HandleForestGestures(self);
			};
			On.LizardAI.DetermineBehavior += ForestAI_DetermineBehavior;
			On.LizardAI.DoIWantToHoldThisWithMyTongue += ForestAI_DoIWantToHoldThisWithMyTongue;
			On.LizardAI.Update += ForestAI_Update;
			On.LizardAI.TravelPreference += ForestAI_TravelPreference;
			On.LizardAI.IUseARelationshipTracker_UpdateDynamicRelationship += LizardAI_IUseARelationshipTracker_UpdateDynamicRelationship;
			On.Lizard.Violence += Lizard_Violence;
			On.Lizard.Update += Follow_Injured;
			On.Lizard.GrabInanimate += Bite_Weapons;
			On.Lizard.Bite += Lizard_Bite;
			On.LizardBreeds.BreedTemplate_Type_CreatureTemplate_CreatureTemplate_CreatureTemplate_CreatureTemplate += ForestBreed;
			On.LizardTongue.ctor += Tongue_Pull;
			On.LizardVoice.GetMyVoiceTrigger += On_LizardVoice_GetMyVoiceTrigger;
		}

		public static Color RandomBetweenHSL(Color hsl1, Color hsl2)
		{
			float h = Mathf.Lerp(hsl1.r, hsl2.r, Random.value);
			float s = Mathf.Lerp(hsl1.g, hsl2.g, Random.value);
			float l = Mathf.Lerp(hsl1.b, hsl2.b, Random.value);
			return Custom.HSL2RGB(h, s, l);
		}
		public static Color WinterColor = new Color(0.2f, 0.1f, 0.1f);

		public static void Lizard_ctor(On.Lizard.orig_ctor orig, Lizard self, AbstractCreature abstractCreature, World world)
		{
			orig(self, abstractCreature, world);
			if (self.Template.type != DiversityEnums.CreatureTemplateType.ForestLizard) return;

			Color headColor = self.effectColor;

			if (self.abstractCreature.Winterized || self.abstractCreature.creatureTemplate.BlizzardAdapted)
			{
				if (Random.value < 0.15f) headColor = new Color(0.749f, 0.62f, 0.255f);
				else if (Random.value < 0.25f) headColor = new Color(0.871f, 0.157f, 0.157f);
				else
				{
					float hue = Mathf.Lerp(0.36f, 0.262745f, Random.value);
					float lig = Mathf.Lerp(0.59f, 0.69f, Random.value);
					headColor = Custom.HSL2RGB(hue, 0.48f, lig);
				}
			}
			else headColor = RandomBetweenHSL(new Color(0.851f, 0.6f, 0.486f), new Color(0.549f, 1f, 0.671f));

			self.effectColor = headColor;
		}
		public static void Winter_ForestCosmetic(On.LizardGraphics.orig_ApplyPalette orig, LizardGraphics self, RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, RoomPalette palette)
		{
			orig(self, sLeaser, rCam, palette);

			if (self.lizard.Template.type != DiversityEnums.CreatureTemplateType.ForestLizard) return;
			if (sLeaser.sprites == null) return;

			if (self.lizard.abstractCreature.Winterized || self.lizard.abstractCreature.creatureTemplate.BlizzardAdapted)
			{
				if (self.SpriteBodyMesh >= 0 && self.SpriteBodyMesh < sLeaser.sprites.Length && sLeaser.sprites[self.SpriteBodyMesh] != null)
					sLeaser.sprites[self.SpriteBodyMesh].color = WinterColor;
				if (self.SpriteTail >= 0 && self.SpriteTail < sLeaser.sprites.Length && sLeaser.sprites[self.SpriteTail] != null)
					sLeaser.sprites[self.SpriteTail].color = WinterColor;
				for (int i = self.SpriteBodyCirclesStart; i < self.SpriteBodyCirclesEnd; i++) if (i >= 0 && i < sLeaser.sprites.Length && sLeaser.sprites[i] != null)
						sLeaser.sprites[i].color = WinterColor;
				for (int j = self.SpriteLimbsStart; j < self.SpriteLimbsEnd; j++) if (j >= 0 && j < sLeaser.sprites.Length && sLeaser.sprites[j] != null)
						sLeaser.sprites[j].color = WinterColor;
			}
		}
		public static void LizardGraphics_ctor(On.LizardGraphics.orig_ctor orig, LizardGraphics self, PhysicalObject ow)
		{
			orig.Invoke(self, ow);
			if (self.lizard.Template.type != DiversityEnums.CreatureTemplateType.ForestLizard) return;

			if (self.lizard.abstractCreature.Winterized || self.lizard.abstractCreature.creatureTemplate.BlizzardAdapted)
			{
				FieldInfo field = typeof(LizardGraphics).GetField("ivarBodyColor", BindingFlags.Instance | BindingFlags.NonPublic);
				if (field != null)
				{
					self.lizard.effectColor = Color.Lerp(self.lizard.effectColor, WinterColor, 0.8f);
					field.SetValue(self, WinterColor);
				}
			}

			Random.State state = Random.state;
			Random.InitState(self.lizard.abstractCreature.ID.RandomSeed);
			int cosmeticSprite = self.startOfExtraSprites + self.extraSprites;
			cosmeticSprite = self.AddCosmetic(cosmeticSprite, new Antennae(self, cosmeticSprite));
			LongHeadScales longHeadScales = new LongHeadScales(self, cosmeticSprite) { colored = false };
			longHeadScales.numberOfSprites = longHeadScales.scalesPositions.Length;
			float randomFactor = Random.value;
			float dominance = self.lizard.AI.creature.personality.dominance;
			float random = Mathf.Pow(Random.value, 0.45f);
			for (int i = 0; i < longHeadScales.scalesPositions.Length; i++)
			{
				longHeadScales.scaleObjects[i] = new LizardScale(longHeadScales)
				{
					length = Mathf.Lerp(10f, 30f, dominance * (float)cosmeticSprite),
					width = Mathf.Lerp(0.9f, 1.3f, randomFactor * (float)cosmeticSprite)
				};
				longHeadScales.backwardsFactors[i] = random;
			}
			longHeadScales.numberOfSprites = (longHeadScales.colored ? (longHeadScales.scalesPositions.Length * 2) : longHeadScales.scalesPositions.Length);
			cosmeticSprite = self.AddCosmetic(cosmeticSprite, longHeadScales);
			if (Random.value < 0.6f) cosmeticSprite = self.AddCosmetic(cosmeticSprite, new ShortBodyScales(self, cosmeticSprite));
			if (Random.value < 0.9f) for (int j = 0; j < 20; j++) cosmeticSprite = self.AddCosmetic(cosmeticSprite, new TailTuft(self, cosmeticSprite));
			if (Random.value < 0.15f)
			{
				SpineSpikes spineSpikes = new SpineSpikes(self, cosmeticSprite)
				{
					colored = 2,
					graphic = 4,
					spineLength = Mathf.Lerp(0.3f, 0.55f, Random.value) * 1f
				};
				spineSpikes.numberOfSprites = spineSpikes.bumps;
				cosmeticSprite = self.AddCosmetic(cosmeticSprite, spineSpikes);
			}
			if (Random.value < 0.99f)
			{
				LongShoulderScales longShoulderScales = new LongShoulderScales(self, cosmeticSprite)
				{
					rigor = 0f,
					graphic = 4
				};
				longShoulderScales.colored = true;
				float start = 0f;
				float end = 1f;
				float drag = Mathf.Lerp(1f, 1f / Mathf.Lerp(1f, (float)longShoulderScales.scalesPositions.Length, Mathf.Pow(Random.value, 2f)), 0.5f);
				float dragFactor = Mathf.Lerp(5f, 10f, Random.value) * drag;
				float positionAlongSpine = Mathf.Lerp(dragFactor, 35f, Mathf.Pow(Random.value, 0.5f)) * drag;
				float scaleFactor = Mathf.Lerp(0.1f, 0.9f, Random.value);
				longShoulderScales.scaleObjects = new LizardScale[longShoulderScales.scalesPositions.Length];
				longShoulderScales.backwardsFactors = new float[longShoulderScales.scalesPositions.Length];
				for (int k = 0; k < longShoulderScales.scalesPositions.Length; k++)
				{
					if (longShoulderScales.scalesPositions[k].y > start) start = longShoulderScales.scalesPositions[k].y;
					if (longShoulderScales.scalesPositions[k].y < end) end = longShoulderScales.scalesPositions[k].y;
				}
				for (int l = 0; l < longShoulderScales.scalesPositions.Length; l++)
				{
					longShoulderScales.scaleObjects[l] = new LizardScale(longShoulderScales);
					float num9 = Mathf.Pow(Mathf.InverseLerp(end, start, longShoulderScales.scalesPositions[l].y), scaleFactor);
					longShoulderScales.scaleObjects[l].length = Mathf.Lerp(dragFactor, positionAlongSpine, Mathf.Lerp(Mathf.Sin(num9 * (float)Math.PI), 1.1f, (num9 < 0.5f) ? 0.5f : 0.3f)) * randomFactor;
					longShoulderScales.scaleObjects[l].width = Mathf.Lerp(1f, 1.2f, Mathf.Lerp(Mathf.Sin(num9 * (float)Math.PI), 1.1f, (num9 < 0.5f) ? 0.5f : 0.3f)) * drag * randomFactor;
					longShoulderScales.backwardsFactors[l] = longShoulderScales.scalesPositions[l].y * 0.7f;
				}
				longShoulderScales.numberOfSprites = (longShoulderScales.colored ? (longShoulderScales.scalesPositions.Length * 2) : longShoulderScales.scalesPositions.Length);
				cosmeticSprite = self.AddCosmetic(cosmeticSprite, longShoulderScales);
			}
			if (Random.value < 0.8f)
			{
				TailFin tailFin = new TailFin(self, cosmeticSprite) { colored = false };
				tailFin.numberOfSprites = tailFin.bumps * 2;
				self.AddCosmetic(cosmeticSprite, tailFin);
			}
			Random.state = state;
		}
		public static Color HeadColor(On.LizardGraphics.orig_HeadColor orig, LizardGraphics self, float timeStacker)
		{
			Color headColor = orig(self, timeStacker);
			if (self.lizard.Template.type != DiversityEnums.CreatureTemplateType.ForestLizard) return headColor;

			if (self.lizard.AI?.yellowAI is ForestLizardCommunication { PackLeader: not false } forestCommunication)
			{
				float t = Mathf.Lerp(forestCommunication.LastFlicker, forestCommunication.CurrentFlicker, timeStacker);
				if (!self.lizard.Consious) t = 0f;
				headColor = Color.Lerp(headColor, new Color(1f, 0.007843138f, 0.3529412f), t);
			}

			return headColor;
		}

		public static void Bite_Weapons(On.Lizard.orig_GrabInanimate orig, Lizard self, BodyChunk chunk)
		{
			if (self.Template.type == DiversityEnums.CreatureTemplateType.ForestLizard && MMF.cfgAlphaRedLizards.Value && Vector2.Distance(chunk.pos, self.firstChunk.pos) < 20f && (chunk.owner is Spear || chunk.owner is ExplosiveSpear) && self.Consious)
			{
				Custom.Log("LIZARD BROKE SPEAR");
				if (chunk.owner is ExplosiveSpear)
				{
					(chunk.owner as ExplosiveSpear).Explode();
				}
				else
				{
					if (chunk.owner is ElectricSpear)
					{
						(chunk.owner as ElectricSpear).Zap();
						(chunk.owner as ElectricSpear).Electrocute(self);
					}

					Spear spear = chunk.owner as Spear;
					for (int i = 0; i < 2; i++)
					{
						self.room.AddObject(new ExplosiveSpear.SpearFragment(spear.firstChunk.pos, Custom.RNV() * Mathf.Lerp(5f, 10f, UnityEngine.Random.value), spear));
					}

					self.room.AddObject(new PuffBallSkin(spear.firstChunk.pos + spear.rotation * 10f, Custom.RNV() * Mathf.Lerp(10f, 30f, UnityEngine.Random.value), Color.red, Color.Lerp(Color.red, new Color(0f, 0f, 0f), 0.3f)));
					self.room.PlaySound(SoundID.Spear_Fragment_Bounce, spear.firstChunk);
					spear.Destroy();
				}
			}
			orig(self, chunk);
		}

		public static CreatureTemplate ForestBreed(On.LizardBreeds.orig_BreedTemplate_Type_CreatureTemplate_CreatureTemplate_CreatureTemplate_CreatureTemplate orig, CreatureTemplate.Type type, CreatureTemplate lizardAncestor, CreatureTemplate pinkTemplate, CreatureTemplate blueTemplate, CreatureTemplate greenTemplate)
		{
			CreatureTemplate result = orig(type, lizardAncestor, pinkTemplate, blueTemplate, greenTemplate);
			if (type == DiversityEnums.CreatureTemplateType.ForestLizard)
			{
				LizardBreedParams lizardBreedParams2 = new LizardBreedParams(type);
				lizardBreedParams2.terrainSpeeds = new LizardBreedParams.SpeedMultiplier[Enum.GetNames(typeof(AItile.Accessibility)).Length];
				LizardBreedParams lizardBreedParams = lizardBreedParams2;
				List<TileTypeResistance> tileTypeResistances = new List<TileTypeResistance>();
				List<TileConnectionResistance> tileConnectionResistances = new List<TileConnectionResistance>();
				lizardBreedParams.terrainSpeeds[1] = new LizardBreedParams.SpeedMultiplier(1f, 1f, 1f, 1f);
				tileTypeResistances.Add(new TileTypeResistance(AItile.Accessibility.Floor, 1f, PathCost.Legality.Allowed));
				lizardBreedParams.terrainSpeeds[2] = new LizardBreedParams.SpeedMultiplier(1f, 1f, 1f, 1f);
				tileTypeResistances.Add(new TileTypeResistance(AItile.Accessibility.CurvedFloor, 1f, PathCost.Legality.Allowed));
				lizardBreedParams.terrainSpeeds[3] = new LizardBreedParams.SpeedMultiplier(1f, 1f, 0.9f, 1f);
				tileTypeResistances.Add(new TileTypeResistance(AItile.Accessibility.Corridor, 1.2f, PathCost.Legality.Allowed));
				lizardBreedParams.terrainSpeeds[4] = new LizardBreedParams.SpeedMultiplier(1f, 1f, 0.8f, 1f);
				tileTypeResistances.Add(new TileTypeResistance(AItile.Accessibility.Climb, 1f, PathCost.Legality.Allowed));
				lizardBreedParams.terrainSpeeds[5] = new LizardBreedParams.SpeedMultiplier(1f, 1f, 1f, 0.9f);
				tileTypeResistances.Add(new TileTypeResistance(AItile.Accessibility.Wall, 0.8f, PathCost.Legality.Allowed));
				lizardBreedParams.terrainSpeeds[6] = new LizardBreedParams.SpeedMultiplier(0.7f, 1f, 0.9f, 1.2f);
				tileTypeResistances.Add(new TileTypeResistance(AItile.Accessibility.Ceiling, 0.8f, PathCost.Legality.Allowed));
				tileConnectionResistances.Add(new TileConnectionResistance(MovementConnection.MovementType.DropToFloor, 1f, PathCost.Legality.Allowed));
				tileConnectionResistances.Add(new TileConnectionResistance(MovementConnection.MovementType.DropToClimb, 1f, PathCost.Legality.Allowed));
				tileConnectionResistances.Add(new TileConnectionResistance(MovementConnection.MovementType.ShortCut, 1f, PathCost.Legality.Allowed));
				tileConnectionResistances.Add(new TileConnectionResistance(MovementConnection.MovementType.ReachOverGap, 1f, PathCost.Legality.Allowed));
				tileConnectionResistances.Add(new TileConnectionResistance(MovementConnection.MovementType.ReachUp, 1f, PathCost.Legality.Allowed));
				tileConnectionResistances.Add(new TileConnectionResistance(MovementConnection.MovementType.ReachDown, 1f, PathCost.Legality.Allowed));
				tileConnectionResistances.Add(new TileConnectionResistance(MovementConnection.MovementType.OpenDiagonal, 1f, PathCost.Legality.Allowed));
				tileConnectionResistances.Add(new TileConnectionResistance(MovementConnection.MovementType.CeilingSlope, 1f, PathCost.Legality.Allowed));
				tileConnectionResistances.Add(new TileConnectionResistance(MovementConnection.MovementType.Slope, 1f, PathCost.Legality.Allowed));
				tileConnectionResistances.Add(new TileConnectionResistance(MovementConnection.MovementType.LizardTurn, 1f, PathCost.Legality.Allowed));
				lizardBreedParams.bodyRadFac = 0.9f;
				lizardBreedParams.pullDownFac = 1f;
				lizardBreedParams.biteDelay = 5;
				lizardBreedParams.biteInFront = 20f;
				lizardBreedParams.biteHomingSpeed = 1.7f;
				lizardBreedParams.biteChance = 0.8f;
				lizardBreedParams.attemptBiteRadius = 90f;
				lizardBreedParams.getFreeBiteChance = 1f;
				lizardBreedParams.biteDamage = 2f;
				lizardBreedParams.biteDamageChance = 0.5f;
				lizardBreedParams.toughness = 0.5f;
				lizardBreedParams.stunToughness = 1.5f;
				lizardBreedParams.regainFootingCounter = 5;
				lizardBreedParams.floorLeverage = 3f;
				lizardBreedParams.maxMusclePower = 9f;
				lizardBreedParams.aggressionCurveExponent = 1.875f;
				lizardBreedParams.wiggleDelay = 35;
				lizardBreedParams.bodyStiffnes = 0.2f;
				lizardBreedParams.swimSpeed = 1.25f;
				lizardBreedParams.idleCounterSubtractWhenCloseToIdlePos = 0;
				lizardBreedParams.headShieldAngle = 100f;
				lizardBreedParams.canExitLounge = true;
				lizardBreedParams.canExitLoungeWarmUp = true;
				lizardBreedParams.findLoungeDirection = 1f;
				lizardBreedParams.loungeDistance = 80f;
				lizardBreedParams.preLoungeCrouch = 25;
				lizardBreedParams.preLoungeCrouchMovement = -0.2f;
				lizardBreedParams.loungeSpeed = 2.5f;
				lizardBreedParams.loungeMaximumFrames = 20;
				lizardBreedParams.loungePropulsionFrames = 12;
				lizardBreedParams.loungeJumpyness = 0.9f;
				lizardBreedParams.loungeDelay = 310;
				lizardBreedParams.riskOfDoubleLoungeDelay = 0.8f;
				lizardBreedParams.postLoungeStun = 20;
				lizardBreedParams.loungeTendensy = 0.01f;
				lizardBreedParams.perfectVisionAngle = Mathf.Lerp(1f, -1f, 1f / 18f);
				lizardBreedParams.periferalVisionAngle = Mathf.Lerp(1f, -1f, 11f / 24f);
				lizardBreedParams.biteDominance = 0.5f;
				lizardBreedParams.limbThickness = 0.75f;
				lizardBreedParams.stepLength = 0.3f;
				lizardBreedParams.liftFeet = 0.3f;
				lizardBreedParams.feetDown = 0.2f;
				lizardBreedParams.noGripSpeed = 0.1f;
				lizardBreedParams.limbSpeed = 8f;
				lizardBreedParams.limbGripDelay = 1;
				lizardBreedParams.smoothenLegMovement = true;
				lizardBreedParams.legPairDisplacement = 0.05f;
				lizardBreedParams.walkBob = 2f;
				lizardBreedParams.tailStiffness = 100f;
				lizardBreedParams.tailStiffnessDecline = 0.2f;
				lizardBreedParams.tailColorationStart = 0.8f;
				lizardBreedParams.tailColorationExponent = 1.2f;
				lizardBreedParams.tailSegments = UnityEngine.Random.Range(4, 6);
				lizardBreedParams.tailLengthFactor = 1f;
				lizardBreedParams.neckStiffness = 0f;
				lizardBreedParams.jawOpenAngle = 90f;
				lizardBreedParams.jawOpenLowerJawFac = 0.5f;
				lizardBreedParams.jawOpenMoveJawsApart = 15f;
				lizardBreedParams.headGraphics = new int[5];
				lizardBreedParams.framesBetweenLookFocusChange = 20;
				lizardBreedParams.tamingDifficulty = 3f;
				lizardBreedParams.tongue = true;
				lizardBreedParams.tongueWarmUp = 8;
				lizardBreedParams.tongueChance = 0.3f;
				lizardBreedParams.tongueSegments = 10;
				lizardBreedParams.tongueAttackRange = 320;
				lizardBreedParams.danger = 0.3f;
				lizardBreedParams.standardColor = Color.green;
				lizardBreedParams.headSize = 0.7f;
				lizardBreedParams.bodySizeFac = 0.7f;
				lizardBreedParams.limbSize = 0.74f;
				lizardBreedParams.bodyLengthFac = 0.746f;
				lizardBreedParams.bodyMass = 0.8f;
				lizardBreedParams.limbQuickness = 0.8f;
				lizardBreedParams.wiggleSpeed = 1f;
				lizardBreedParams.baseSpeed = 4f;
				result = new CreatureTemplate
					(type, lizardAncestor, tileTypeResistances, tileConnectionResistances, new CreatureTemplate.Relationship(CreatureTemplate.Relationship.Type.Ignores, 0f))
				{
					name = "ForestLizard",
					waterPathingResistance = 5f,
					visualRadius = 2000f,
					waterVision = 0.55f,
					throughSurfaceVision = 0.93f,
					breedParameters = lizardBreedParams,
					baseDamageResistance = lizardBreedParams.toughness * 2f,
					baseStunResistance = lizardBreedParams.toughness,
				};
				result.damageRestistances[(int)Creature.DamageType.Explosion, 0] = 1.9f;
				result.meatPoints = 3;
				result.doPreBakedPathing = false;
				result.preBakedPathingAncestor = blueTemplate;
				result.virtualCreature = false;
				result.pickupAction = "Bite";
				result.jumpAction = "Call";
				result.throwAction = "Tongue";
			}
			return result;
		}

		public static void Tongue_Pull(On.LizardTongue.orig_ctor orig, LizardTongue self, Lizard lizard)
		{
			if (lizard.Template.type == DiversityEnums.CreatureTemplateType.ForestLizard)
			{
				self.range = 280f;
				typeof(LizardTongue).GetProperty("elasticRange",
					System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)?.SetValue(self, 0.1f);
				self.lashOutSpeed = 30f;
				self.reelInSpeed = 0.002f;
				self.chunkDrag = 0.1f;
				self.terrainDrag = 0.05f;
				self.dragElasticity = 0.02f;
				self.emptyElasticity = 0.003f;
				self.involuntaryReleaseChance = 0.0025f;
				self.voluntaryReleaseChance = 0.005f;
				self.baseDragOnly = true;
				self.attachesBackgroundWalls = true;
				self.attachTerrainChance = 1f;
				self.pullAtChunkRatio = 0.05f;
				self.detatchMinDistanceTerrain = 60f;
				self.totRExtraLimit = 80f;
			}
			orig(self, lizard);
		}

		public static void Lizard_Bite(On.Lizard.orig_Bite orig, Lizard self, BodyChunk chunk)
		{
			if (self.abstractCreature?.creatureTemplate?.type == DiversityEnums.CreatureTemplateType.ForestLizard && chunk?.owner is Creature)
			{
				if (chunk.owner?.grabbedBy != null)
				{
					for (int i = chunk.owner.grabbedBy.Count - 1; i >= 0; i--)
					{
						var grab = chunk.owner.grabbedBy[i];
						if (grab?.grabber is Player || grab?.grabber.TotalMass <= 1f)
						{
							if (grab?.grabber.grasps != null && grab.graspUsed >= 0 && grab.graspUsed < grab?.grabber.grasps.Length) grab?.grabber.ReleaseGrasp(grab.graspUsed);
						}
					}
				}
			}
			orig(self, chunk);
		}

		private static void HandleForestGestures(Player self)
		{
			if (self.objectPointed == null) return;
			var pointed = self.objectPointed;
			if (pointed == null || pointed.slatedForDeletetion) return;

			ForestLizardAI bestAI = null;
			float bestSqr = 200f * 200f;

			foreach (var list in self.room.physicalObjects)
			{
				foreach (var obj in list)
				{
					if (obj is Lizard lz && !lz.dead && lz.Template.type == DiversityEnums.CreatureTemplateType.ForestLizard && lz.AI is ForestLizardAI aiCandidate)
					{
						float d2 = (lz.mainBodyChunk.pos - self.mainBodyChunk.pos).sqrMagnitude;
						if (d2 < bestSqr && self.room.VisualContact(lz.mainBodyChunk.pos, pointed.firstChunk.pos) && self.room.VisualContact(lz.mainBodyChunk.pos, self.mainBodyChunk.pos))
						{
							bestAI = aiCandidate;
							bestSqr = d2;
						}
					}
				}
			}

			if (bestAI == null) return;

			bestAI.owner ??= self;

			var apo = pointed.abstractPhysicalObject;
			if (pointed is Lizard pointedLiz && ReferenceEquals(pointedLiz, bestAI.creature.realizedCreature)) return;
			var dir = self.input[0].y;
			bool carryingItem = (bestAI.creature.realizedCreature as Lizard)?.grasps?.Any(g => g != null) == true;

			if (dir < 0 && carryingItem)
			{
				bestAI.forestBehavior = ForestLizardAI.ForestSpecialBehavior.DeliverToFriend;
				bestAI.fetchTarget = bestAI.owner.abstractCreature;
			}
			else if (carryingItem)
			{
				var friend = FindPointedFriend(self, bestAI.creature.realizedCreature as Lizard);
				if (friend != null)
				{
					bestAI.forestBehavior = ForestLizardAI.ForestSpecialBehavior.DeliverToFriend;
					bestAI.fetchTarget = friend;
				}
			}
			else if (dir > 0 && (self.grasps[0] == null || self.grasps[0].grabbed is not Weapon))
			{
				if (EnemiesNearby(self))
				{
					var st = ForestLizardEx.ForestCmd.ST(bestAI);

					float headY = self.mainBodyChunk.pos.y + 20f;
					float itemY = apo.realizedObject?.firstChunk.pos.y ?? headY;

					if (itemY > headY + 40f)
					{
						st.climbBias = ForestLizardEx.ForestCmd.ClimbBias.Prefer;
						st.climbBiasTTL = 240;
					}
					else if (itemY < headY - 40f)
					{
						st.climbBias = ForestLizardEx.ForestCmd.ClimbBias.Avoid;
						st.climbBiasTTL = 240;
					}
					else
					{
						st.climbBias = ForestLizardEx.ForestCmd.ClimbBias.Neutral;
						st.climbBiasTTL = 120;
					}

					bestAI.forestBehavior = ForestLizardAI.ForestSpecialBehavior.FetchWeapon;
					bestAI.fetchTarget = FindNearbyWeapon(self);
					ForestLizardEx.ForestCmd.ST(bestAI).taskLockTimer = 300;
				}
			}
			else if (pointed.abstractPhysicalObject?.realizedObject is Creature slugNPC && slugNPC.Template.type == MoreSlugcatsEnums.CreatureTemplateType.SlugNPC)
			{
				bestAI.forestBehavior = ForestLizardAI.ForestSpecialBehavior.CarrySlugNPC;
				bestAI.fetchCreatureTarget = slugNPC;
			}
			else if (apo != null)
			{
				if (bestAI.owner != null && apo.realizedObject != null && Custom.DistLess(apo.realizedObject.firstChunk.pos, bestAI.owner.mainBodyChunk.pos, 60f)) return;

				var st = ForestLizardEx.ForestCmd.ST(bestAI);

				float headY = self.mainBodyChunk.pos.y + 20f;
				float itemY = apo.realizedObject?.firstChunk.pos.y ?? headY;

				if (itemY > headY + 40f)
				{
					st.climbBias = ForestLizardEx.ForestCmd.ClimbBias.Prefer;
					st.climbBiasTTL = 240;
				}
				else if (itemY < headY - 40f)
				{
					st.climbBias = ForestLizardEx.ForestCmd.ClimbBias.Avoid;
					st.climbBiasTTL = 240;
				}
				else
				{
					st.climbBias = ForestLizardEx.ForestCmd.ClimbBias.Neutral;
					st.climbBiasTTL = 120;
				}

				bestAI.forestBehavior = ForestLizardAI.ForestSpecialBehavior.FetchItem;
				bestAI.fetchTarget = apo;
				ForestLizardEx.ForestCmd.ST(bestAI).taskLockTimer = 300;
			}
		}

		public static LizardAI.Behavior ForestAI_DetermineBehavior(On.LizardAI.orig_DetermineBehavior orig, LizardAI self)
		{
			if (self is ForestLizardAI fAI && self.creature.creatureTemplate.type == DiversityEnums.CreatureTemplateType.ForestLizard)
			{
				if (self.creature.realizedCreature is not Lizard lz || lz.dead || lz.room == null) return orig(self);

				var st = ForestLizardEx.ForestCmd.ST(fAI);

				if (st.backoffTimer > 0)
				{
					self.creature.abstractAI.SetDestination(st.backoffDest);
					return LizardAI.Behavior.Travelling;
				}

				if (st.taskLockTimer > 0 || fAI.forestBehavior != ForestLizardAI.ForestSpecialBehavior.None)
				{
					switch (fAI.forestBehavior)
					{
						case ForestLizardAI.ForestSpecialBehavior.FetchItem:
							if (fAI.fetchTarget is AbstractPhysicalObject it)
							{
								ForestLizardEx.SetSafeDestination(self, it.pos);
								return LizardAI.Behavior.Travelling;
							}
							break;

						case ForestLizardAI.ForestSpecialBehavior.DeliverToFriend:
							if (fAI.fetchTarget is AbstractCreature ac)
							{
								ForestLizardEx.SetSafeDestination(self, ac.pos);
								return LizardAI.Behavior.Travelling;
							}
							break;

						case ForestLizardAI.ForestSpecialBehavior.FetchWeapon:
							if (fAI.fetchTarget is AbstractPhysicalObject w)
							{
								ForestLizardEx.SetSafeDestination(self, w.pos);
								return LizardAI.Behavior.Travelling;
							}
							break;

						case ForestLizardAI.ForestSpecialBehavior.CarrySlugNPC:
							if (fAI.fetchCreatureTarget != null)
							{
								ForestLizardEx.SetSafeDestination(self, fAI.fetchCreatureTarget.abstractCreature.pos);
								return LizardAI.Behavior.Travelling;
							}
							break;

						case ForestLizardAI.ForestSpecialBehavior.PlayfulBite:
							if (fAI.owner != null && !fAI.owner.dead)
							{
								ForestLizardEx.SetSafeDestination(self, fAI.owner.abstractCreature.pos);
								return LizardAI.Behavior.Travelling;
							}
							break;
					}
				}
			}
			return orig(self);
		}

		public static bool ForestAI_DoIWantToHoldThisWithMyTongue(On.LizardAI.orig_DoIWantToHoldThisWithMyTongue orig, LizardAI self, BodyChunk chunk)
		{
			if (self is ForestLizardAI fAI)
			{
				var st = ForestLizardEx.ForestCmd.ST(fAI);
				var phys = chunk?.owner as PhysicalObject;

				if (phys != null && phys.abstractPhysicalObject != null)
				{
					if (IsEdibleObject(phys.abstractPhysicalObject, CreatureTemplate.Relationship.Type.Eats)) return true;
				}

				if (phys?.grabbedBy != null && fAI.owner != null)
				{
					for (int i = 0; i < phys.grabbedBy.Count; i++) if (phys.grabbedBy[i]?.grabber == fAI.owner) return false;
				}

				if (st.ignorePickupTimer > 0 && phys != null)
				{
					if (st.lastDelivered != null && phys.abstractPhysicalObject == st.lastDelivered) return false;
					if (fAI.owner != null && Custom.DistLess(phys.firstChunk.pos, fAI.owner.mainBodyChunk.pos, 60f)) return false;
				}
			}
			return orig(self, chunk);
		}

		public static void ForestAI_Update(On.LizardAI.orig_Update orig, LizardAI self)
		{
			orig(self);

			if (self is not ForestLizardAI fAI) return;
			if (self.creature.creatureTemplate.type != DiversityEnums.CreatureTemplateType.ForestLizard) return;

			if (self.creature.realizedCreature is not Lizard lz || lz.dead || lz.room == null) return;

			var st = ForestLizardEx.ForestCmd.ST(fAI);
			if (st.ignorePickupTimer > 0) st.ignorePickupTimer--;
			if (st.backoffTimer > 0) st.backoffTimer--;
			if (st.taskLockTimer > 0) st.taskLockTimer--;
			if (st.forceCarryTimer > 0) st.forceCarryTimer--;
			if (st.climbBiasTTL > 0 && --st.climbBiasTTL == 0) st.climbBias = ForestLizardEx.ForestCmd.ClimbBias.Neutral;

			bool activeTask = fAI.forestBehavior != ForestLizardAI.ForestSpecialBehavior.None || st.taskLockTimer > 0;
			if (activeTask)
			{
				var room = lz.room;
				var goal = self.creature.abstractAI.destination;
				float dpx = ForestLizardEx.DistToCoordPx(room, lz.mainBodyChunk.pos, goal);
				if (dpx > 140f)
				{
					Vector2 dir = (room.MiddleOfTile(goal) - lz.mainBodyChunk.pos).normalized;
					lz.mainBodyChunk.vel += dir * 0.45f;
					lz.bodyChunks[1].vel += dir * 0.25f;
				}
			}

			{
				var room = lz.room;
				var goal = self.creature.abstractAI.destination;
				float d = ForestLizardEx.DistToCoordPx(room, lz.mainBodyChunk.pos, goal);

				if (Mathf.Abs(st.lastDist - d) < 2f) st.noProgressFrames++;
				else st.noProgressFrames = 0;
				st.lastDist = d;

				if (st.noProgressFrames == 40)
				{
					var groundedGoal = ForestLizardEx.GroundedDestNear(room, goal, 6);
					self.creature.abstractAI.SetDestination(groundedGoal);
				}
				else if (st.noProgressFrames > 90)
				{
					st.noProgressFrames = 0;
					var g1 = ForestLizardEx.GroundedDestNear(room, goal, 8);
					var g2 = ForestLizardEx.GroundedDestNear(room, self.creature.pos, 4);

					float d1 = ForestLizardEx.DistToCoordPx(room, lz.mainBodyChunk.pos, g1);
					float d2 = ForestLizardEx.DistToCoordPx(room, lz.mainBodyChunk.pos, g2);
					self.creature.abstractAI.SetDestination(d1 < d2 ? g1 : g2);

					if (lz.mainBodyChunk.vel.y > -1f) lz.mainBodyChunk.vel += new Vector2(0f, -2.5f);
				}
			}

			if (activeTask && (fAI.forestBehavior == ForestLizardAI.ForestSpecialBehavior.DeliverToFriend || fAI.forestBehavior == ForestLizardAI.ForestSpecialBehavior.FetchItem))
			{
				var g = (lz.grasps != null && lz.grasps.Length > 0) ? lz.grasps[0] : null;
				PhysicalObject held = g?.grabbed;
				if (lz.grasps != null && lz.grasps.Any(g => g?.grabbed != null))
				{
					ForestLizardEx.ResetBias(fAI);
				}

				if (held == null && st.forceCarryTimer > 0 && st.carriedAPO?.realizedObject is PhysicalObject po)
				{
					if (Custom.Dist(lz.mainBodyChunk.pos, po.firstChunk.pos) < 35f)
					{
						lz.Grab(po, 0, 0, Creature.Grasp.Shareability.CanNotShare, 2f, true, true);
						var st1 = ForestLizardEx.ForestCmd.ST(fAI);
						st1.carriedAPO = po.abstractPhysicalObject;
						st1.forceCarryTimer = 300;
					}
				}
				else if (held != null)
				{
					held.firstChunk.vel = Vector2.Lerp(held.firstChunk.vel, lz.mainBodyChunk.vel, 0.18f);
				}
			}

			switch (fAI.forestBehavior)
			{
				case ForestLizardAI.ForestSpecialBehavior.PlayfulBite:
					{
						var owner = fAI.owner;
						if (owner != null && !owner.dead && Custom.DistLess(lz.mainBodyChunk.pos, owner.mainBodyChunk.pos, 40f))
						{
							PlayfulBite(lz, owner);

							if (UnityEngine.Random.value < 0.15f) TryStealItem(lz, owner);

							fAI.forestBehavior = ForestLizardAI.ForestSpecialBehavior.None;
						}
						break;
					}

				case ForestLizardAI.ForestSpecialBehavior.FetchItem:
					{
						if (lz == null || fAI.fetchTarget == null) break;

						var targetObj = fAI.fetchTarget.realizedObject as PhysicalObject;
						if (targetObj == null)
						{
							fAI.forestBehavior = ForestLizardAI.ForestSpecialBehavior.None;
							break;
						}

						if (lz.grasps.Any(g => g?.grabbed == targetObj))
						{
							fAI.forestBehavior = ForestLizardAI.ForestSpecialBehavior.DeliverToFriend;
							fAI.fetchTarget = fAI.owner?.abstractCreature;
							ForestLizardEx.ResetBias(fAI);
						}
						else
						{
							float dist = Custom.Dist(lz.mainBodyChunk.pos, targetObj.firstChunk.pos);

							if (dist < 35f && lz.grasps.All(g => g == null))
							{
								bool success = lz.Grab(targetObj, 0, 0, Creature.Grasp.Shareability.CanNotShare, 1f, true, true);
								if (success)
								{
									fAI.forestBehavior = ForestLizardAI.ForestSpecialBehavior.DeliverToFriend;
									fAI.fetchTarget = fAI.owner?.abstractCreature;
									ForestLizardEx.ResetBias(fAI);
								}
							}
							else
							{
								fAI.creature.abstractAI.SetDestination(fAI.fetchTarget.pos);
							}
						}
						break;
					}

				case ForestLizardAI.ForestSpecialBehavior.DeliverToFriend:
					{
						if (fAI.fetchTarget is AbstractCreature friend && friend.realizedCreature is Player pl)
						{
							bool closeEnough = Custom.DistLess(lz.mainBodyChunk.pos, pl.mainBodyChunk.pos, 50f);

							if (closeEnough)
							{
								DeliverItemTo(fAI, friend);
								fAI.forestBehavior = ForestLizardAI.ForestSpecialBehavior.None;
								ForestLizardEx.ResetBias(fAI);
							}
							else
							{
								fAI.creature.abstractAI.SetDestination(friend.pos);
							}
						}
						else
						{
							fAI.forestBehavior = ForestLizardAI.ForestSpecialBehavior.None;
						}
						break;
					}

				case ForestLizardAI.ForestSpecialBehavior.FetchWeapon:
					{
						FetchNearbyWeapon(fAI);
						fAI.forestBehavior = ForestLizardAI.ForestSpecialBehavior.None;
						ForestLizardEx.ResetBias(fAI);
						break;
					}

				case ForestLizardAI.ForestSpecialBehavior.CarrySlugNPC:
					{
						FetchSlugNPC(fAI);
						fAI.forestBehavior = ForestLizardAI.ForestSpecialBehavior.None;
						ForestLizardEx.ResetBias(fAI);
						break;
					}

				case ForestLizardAI.ForestSpecialBehavior.None:
				default:
					{
						if (fAI.owner != null && !fAI.owner.dead && Custom.DistLess(lz.mainBodyChunk.pos, fAI.owner.mainBodyChunk.pos, 120f) && UnityEngine.Random.value < 0.002f)
						{
							fAI.forestBehavior = ForestLizardAI.ForestSpecialBehavior.PlayfulBite;
						}
						break;
					}
			}
		}

		public static PathCost ForestAI_TravelPreference(On.LizardAI.orig_TravelPreference orig, LizardAI self, MovementConnection connection, PathCost cost)
		{
			cost = orig(self, connection, cost);

			if (self is ForestLizardAI fAI && self.creature.realizedCreature is Lizard lz && lz.room != null)
			{
				if (fAI.forestBehavior == ForestLizardAI.ForestSpecialBehavior.None) return cost;
				var st = ForestLizardEx.ForestCmd.ST(fAI);
				if (st.climbBias != ForestLizardEx.ForestCmd.ClimbBias.Neutral)
				{
					bool climbish = ForestLizardEx.IsClimbish(lz.room, connection);

					if (st.climbBias == ForestLizardEx.ForestCmd.ClimbBias.Avoid && climbish) cost.resistance += 1000f;
					else if (st.climbBias == ForestLizardEx.ForestCmd.ClimbBias.Prefer && climbish) cost.resistance = Mathf.Max(1f, cost.resistance * 0.25f);
					else if (st.climbBias == ForestLizardEx.ForestCmd.ClimbBias.Prefer && !climbish) cost.resistance += 5f;
				}
			}

			return cost;
		}

		internal static void FetchItem(ForestLizardAI fAI)
		{
			if (fAI.creature.realizedCreature is not Lizard lz) return;

			if (fAI.fetchTarget is not AbstractPhysicalObject target || target.realizedObject == null || target.realizedObject.slatedForDeletetion)
			{
				fAI.forestBehavior = ForestLizardAI.ForestSpecialBehavior.None;
				return;
			}

			var wish = fAI.fetchTarget.pos;
			fAI.creature.abstractAI.SetDestination(ForestLizardEx.GroundedDestNear(lz.room, wish));
			var obj = target.realizedObject;

			if (Custom.DistLess(lz.mainBodyChunk.pos, obj.firstChunk.pos, 25f))
			{
				for (int i = 0; i < lz.grasps.Length; i++) if (lz.grasps[i] != null) lz.ReleaseGrasp(i);

				lz.Grab(obj, 0, 0, Creature.Grasp.Shareability.CanNotShare, 2f, true, true);
				var st1 = ForestLizardEx.ForestCmd.ST(fAI);
				st1.carriedAPO = obj.abstractPhysicalObject;
				st1.forceCarryTimer = 300;
				lz.room.PlaySound(SoundID.Slugcat_Pick_Up_Spear, lz.mainBodyChunk);

				if (fAI.owner != null)
				{
					fAI.creature.abstractAI.SetDestination(fAI.owner.abstractCreature.pos);
					fAI.forestBehavior = ForestLizardAI.ForestSpecialBehavior.DeliverToFriend;
					fAI.fetchTarget = fAI.owner.abstractCreature;
				}
				else
				{
					fAI.forestBehavior = ForestLizardAI.ForestSpecialBehavior.None;
				}
			}
		}

		internal static AbstractCreature FindPointedFriend(Player self, Lizard forest)
		{
			foreach (var abs in self.room.abstractRoom.creatures)
			{
				if (abs.realizedCreature is Scavenger scav && self.room.VisualContact(forest.mainBodyChunk.pos, scav.mainBodyChunk.pos)) return abs;
				if (abs.realizedCreature is Player otherPlayer && otherPlayer != self && self.room.VisualContact(forest.mainBodyChunk.pos, otherPlayer.mainBodyChunk.pos)) return abs;
			}
			return null;
		}

		internal static void PlayfulBite(Lizard self, Player owner)
		{
			self.JawsSnapShut(owner.mainBodyChunk.pos);

			Vector2 dir = Custom.DirVec(self.mainBodyChunk.pos, owner.mainBodyChunk.pos);
			self.mainBodyChunk.vel += dir * 1.5f;

			if (self.graphicsModule is LizardGraphics lg) lg.head.vel += Custom.RNV() * 2f;
		}

		internal static void TryStealItem(Lizard self, Player owner)
		{
			if (owner.grasps == null) return;

			for (int i = 0; i < owner.grasps.Length; i++)
			{
				var grasp = owner.grasps[i];
				if (grasp == null || grasp.grabbed == null) continue;

				PhysicalObject stolen = grasp.grabbed;
				owner.ReleaseGrasp(i);

				if (self.grasps != null && self.grasps.Length > 0 && self.grasps[0] != null) self.ReleaseGrasp(0);

				self.Grab(stolen, 0, 0, Creature.Grasp.Shareability.CanNotShare, 2f, true, true);
				var st1 = ForestLizardEx.ForestCmd.ST(self.AI as ForestLizardAI);
				st1.carriedAPO = stolen.abstractPhysicalObject;
				st1.forceCarryTimer = 300;

				self.room.PlaySound(SoundID.Big_Spider_Grab_Creature, self.mainBodyChunk);
				return;
			}
		}

		internal static bool EnemiesNearby(Player self)
		{
			foreach (var abs in self.room.abstractRoom.creatures)
			{
				if (abs.realizedCreature is Creature cr && cr != self && cr.room == self.room)
				{
					var rel = self.abstractCreature.creatureTemplate.CreatureRelationship(cr.abstractCreature.creatureTemplate);
					if (rel.type == CreatureTemplate.Relationship.Type.Eats || rel.type == CreatureTemplate.Relationship.Type.Attacks) return true;
				}
			}
			return false;
		}

		internal static AbstractPhysicalObject FindNearbyWeapon(Player self)
		{
			float best = float.MaxValue;
			AbstractPhysicalObject target = null;

			foreach (var abs in self.room.abstractRoom.entities)
			{
				if (abs is AbstractPhysicalObject apo && apo.realizedObject is Weapon)
				{
					float d = Vector2.Distance(self.mainBodyChunk.pos, apo.realizedObject.firstChunk.pos);
					if (d < best) { best = d; target = apo; }
				}
			}
			return target;
		}

		internal static void DeliverItemTo(ForestLizardAI fAI, AbstractCreature target)
		{
			if (fAI.creature.realizedCreature is not Lizard lz) return;
			if (target?.realizedCreature == null || target.realizedCreature.dead)
			{
				fAI.forestBehavior = ForestLizardAI.ForestSpecialBehavior.None;
				return;
			}

			var receiver = target.realizedCreature;
			var wish = target.pos;
			fAI.creature.abstractAI.SetDestination(ForestLizardEx.GroundedDestNear(lz.room, wish));

			if (lz.grasps == null || lz.grasps[0] == null) { fAI.forestBehavior = ForestLizardAI.ForestSpecialBehavior.None; return; }

			if (Custom.DistLess(lz.mainBodyChunk.pos, receiver.mainBodyChunk.pos, 40f))
			{
				var item = lz.grasps[0].grabbed as PhysicalObject;
				lz.ReleaseGrasp(0);

				if (item != null)
				{
					item.firstChunk.pos = receiver.mainBodyChunk.pos + new Vector2(0f, -5f);
					item.firstChunk.vel = (receiver.mainBodyChunk.pos - lz.mainBodyChunk.pos).normalized * 3f;
					lz.room.PlaySound(SoundID.Slugcat_Pick_Up_Spear, lz.mainBodyChunk);

					fAI.forestBehavior = ForestLizardAI.ForestSpecialBehavior.None;
					var st = ForestLizardEx.ForestCmd.ST(fAI);
					st.lastDelivered = item.abstractPhysicalObject;
					st.ignorePickupTimer = 120;
					st.backoffTimer = 40;
					st.carriedAPO = null;
					st.forceCarryTimer = 0;

					var oPos = target.pos;
					var dir = (lz.mainBodyChunk.pos - receiver.mainBodyChunk.pos).normalized;
					int ox = Mathf.Clamp(Mathf.RoundToInt(dir.x * 4f), -6, 6);
					int oy = Mathf.Clamp(Mathf.RoundToInt(dir.y * 2f), -3, 3);
					st.backoffDest = new WorldCoordinate(oPos.room, oPos.x + ox, oPos.y + oy, oPos.abstractNode);
				}
			}
		}

		internal static void FetchNearbyWeapon(ForestLizardAI fAI)
		{
			if (fAI.creature.realizedCreature is not Lizard lz) return;
			var target = fAI.fetchTarget;
			if (target == null || target.realizedObject == null || target.realizedObject.slatedForDeletetion)
			{
				fAI.forestBehavior = ForestLizardAI.ForestSpecialBehavior.None;
				return;
			}

			var wish = fAI.fetchTarget.pos;
			fAI.creature.abstractAI.SetDestination(ForestLizardEx.GroundedDestNear(lz.room, wish));
			var targetObj = target.realizedObject;

			if (Custom.DistLess(lz.mainBodyChunk.pos, targetObj.firstChunk.pos, 20f))
			{
				if (lz.grasps != null && lz.grasps[0] != null) lz.ReleaseGrasp(0);

				lz.Grab(targetObj, 0, 0, Creature.Grasp.Shareability.CanNotShare, 1f, true, true);
				var st1 = ForestLizardEx.ForestCmd.ST(fAI);
				st1.carriedAPO = targetObj.abstractPhysicalObject;
				st1.forceCarryTimer = 300;

				lz.room.PlaySound(SoundID.Slugcat_Pick_Up_Spear, lz.mainBodyChunk);

				if (fAI.owner != null && !fAI.owner.dead) fAI.creature.abstractAI.SetDestination(fAI.owner.abstractCreature.pos);

				fAI.forestBehavior = ForestLizardAI.ForestSpecialBehavior.None;
			}
		}

		internal static void FetchSlugNPC(ForestLizardAI fAI)
		{
			if (fAI.creature.realizedCreature is not Lizard lz) return;
			var target = fAI.fetchCreatureTarget;
			if (target == null || target.slatedForDeletetion || target.abstractCreature.realizedCreature == null || target.abstractCreature.realizedCreature.dead)
			{
				fAI.forestBehavior = ForestLizardAI.ForestSpecialBehavior.None;
				return;
			}

			var wish = fAI.fetchTarget.pos;
			fAI.creature.abstractAI.SetDestination(ForestLizardEx.GroundedDestNear(lz.room, wish));
			var targetCr = target.abstractCreature.realizedCreature;

			if (Custom.DistLess(lz.mainBodyChunk.pos, targetCr.mainBodyChunk.pos, 20f))
			{
				if (lz.grasps != null && lz.grasps[0] != null) lz.ReleaseGrasp(0);

				lz.Grab(targetCr, 0, 0, Creature.Grasp.Shareability.CanNotShare, 2f, true, true);
				var st = ForestLizardEx.ForestCmd.ST(fAI);
				st.carriedAPO = targetCr.abstractPhysicalObject;
				st.forceCarryTimer = 300;

				lz.room.PlaySound(SoundID.Slugcat_Pick_Up_Creature, lz.mainBodyChunk);

				if (fAI.owner != null && !fAI.owner.dead) fAI.creature.abstractAI.SetDestination(fAI.owner.abstractCreature.pos);

				fAI.forestBehavior = ForestLizardAI.ForestSpecialBehavior.None;
			}
		}

		public static void Lizard_Violence(On.Lizard.orig_Violence orig, Lizard self, BodyChunk source, Vector2? dir, BodyChunk hitChunk,
			PhysicalObject.Appendage.Pos onAppendagePos, Creature.DamageType type, float damage, float stunBonus)
		{
			orig(self, source, dir, hitChunk, onAppendagePos, type, damage, stunBonus);

			if (self.Template.type == DiversityEnums.CreatureTemplateType.ForestLizard)
			{
				Creature aggressor = source?.owner as Creature;
				if (aggressor == null) return;

				foreach (var ac in self.room.abstractRoom.creatures)
				{
					if (ac.realizedCreature is Lizard fl && fl.Template.type == CreatureTemplate.Type.YellowLizard && !fl.dead)
					{
						var rep = self.AI.tracker.RepresentationForCreature(aggressor.abstractCreature, false);
						if (rep != null)
						{
							float attackStrength = Mathf.Lerp(0.5f, 1f, 1f - fl.LizardState.health);
							rep.dynamicRelationship.currentRelationship = new CreatureTemplate.Relationship(CreatureTemplate.Relationship.Type.Attacks, 1f);
						}
					}
				}
			}
		}

		public static void Follow_Injured(On.Lizard.orig_Update orig, Lizard self, bool eu)
		{
			if (self.abstractCreature.creatureTemplate.type == DiversityEnums.CreatureTemplateType.ForestLizard && self.AI != null && self.AI.friendTracker == null)
			{
				Lizard injuredYellow = null;
				float bestSqr = 400f * 400f;

				foreach (var ac in self.room.abstractRoom.creatures)
				{
					if (ac.realizedCreature is Lizard lz && lz.Template.type == CreatureTemplate.Type.YellowLizard && lz.AI != null && !lz.dead && lz.LizardState.health < 0.5f)
					{
						float d2 = (lz.mainBodyChunk.pos - self.mainBodyChunk.pos).sqrMagnitude;
						if (d2 < bestSqr)
						{
							bestSqr = d2;
							injuredYellow = lz;
						}
					}
				}

				if (injuredYellow != null)
				{
					float urgency = Mathf.InverseLerp(0.5f, 0.05f, injuredYellow.LizardState.health);

					if (injuredYellow.LizardState.health < 0.25f)
					{
						self.AI.behavior = LizardAI.Behavior.FollowFriend;
						self.AI.friendTracker.friend = injuredYellow;
						self.abstractCreature.abstractAI.SetDestination(self.room.GetWorldCoordinate(injuredYellow.mainBodyChunk.pos));
					}
					else
					{
						var rep = self.AI.tracker.RepresentationForCreature(injuredYellow.abstractCreature, true);
						if (rep != null)
						{
							self.AI.focusCreature = rep;
							self.AI.focusCreature.priority = urgency;
						}
					}

					float dist = Vector2.Distance(self.mainBodyChunk.pos, injuredYellow.mainBodyChunk.pos);
					if (dist > 150f) self.abstractCreature.abstractAI.SetDestination(self.room.GetWorldCoordinate(injuredYellow.mainBodyChunk.pos));
					else self.abstractCreature.abstractAI.SetDestination(self.room.GetWorldCoordinate(self.mainBodyChunk.pos));
				}
			}

			orig(self, eu);
		}

		private static bool IsEdibleObject(AbstractPhysicalObject apo, CreatureTemplate.Relationship.Type relationshipType)
		{
			if (apo == null) return false;

			if (apo.type == AbstractPhysicalObject.AbstractObjectType.JellyFish)
			{ return relationshipType == CreatureTemplate.Relationship.Type.Eats; }

			if (apo.type == AbstractPhysicalObject.AbstractObjectType.Creature)
			{
				if (apo.realizedObject is Creature creature && creature.dead &&
					(creature.Template.type == CreatureTemplate.Type.VultureGrub
					|| creature.Template.type == CreatureTemplate.Type.SeaLeech
					|| creature.Template.type == CreatureTemplate.Type.Leech
					|| creature.Template.type == CreatureTemplate.Type.Hazer
					|| creature.Template.type == CreatureTemplate.Type.Fly
					|| creature.Template.type == DLCSharedEnums.CreatureTemplateType.JungleLeech
					|| ModManager.Watcher &&
					(creature.Template.type == WatcherEnums.CreatureTemplateType.Tardigrade
					|| creature.Template.type == WatcherEnums.CreatureTemplateType.Barnacle
					|| creature.Template.type == WatcherEnums.CreatureTemplateType.Frog)))
				{ return relationshipType == CreatureTemplate.Relationship.Type.Eats; }
			}

			return false;
		}

		public static CreatureTemplate.Relationship LizardAI_IUseARelationshipTracker_UpdateDynamicRelationship
			(On.LizardAI.orig_IUseARelationshipTracker_UpdateDynamicRelationship orig, LizardAI self, RelationshipTracker.DynamicRelationship dRelation)
		{
			if (self.creature.creatureTemplate.type == DiversityEnums.CreatureTemplateType.ForestLizard)
			{
				CreatureTemplate.Relationship result = self.DynamicRelationship(dRelation.trackerRep.representedCreature);
				if (self.creature.creatureTemplate.type != DiversityEnums.CreatureTemplateType.ForestLizard) return orig(self, dRelation);

				var rep = dRelation.trackerRep;
				var otherAbs = rep?.representedCreature;
				var otherReal = otherAbs?.realizedCreature;
				var brave = self.creature.personality.bravery;
				var symp = self.creature.personality.sympathy;

				if (otherAbs == null) return orig(self, dRelation);

				if (self.friendTracker.friend != null && otherAbs.realizedCreature is Player p && self.friendTracker.friend == p) return orig(self, dRelation);

				if (otherAbs is AbstractPhysicalObject apo)
				{
					if (apo.type == AbstractPhysicalObject.AbstractObjectType.Creature && otherReal is VultureGrub grub && (grub.State.dead || grub.State.alive))
					{
						return new CreatureTemplate.Relationship(CreatureTemplate.Relationship.Type.Eats, 1f);
					}
					else if (apo.type == AbstractPhysicalObject.AbstractObjectType.Creature && otherReal is Fly fly && (fly.State.dead || fly.State.alive))
					{
						return new CreatureTemplate.Relationship(CreatureTemplate.Relationship.Type.Eats, 1f);
					}
					else if (apo.type == AbstractPhysicalObject.AbstractObjectType.Creature && otherReal is Hazer hazer && (hazer.State.dead || hazer.State.alive))
					{
						return new CreatureTemplate.Relationship(CreatureTemplate.Relationship.Type.Eats, 0.9f);
					}
					else if (apo.type == AbstractPhysicalObject.AbstractObjectType.JellyFish)
					{
						return new CreatureTemplate.Relationship(CreatureTemplate.Relationship.Type.Eats, 0.8f);
					}
					else if (apo.type == MoreSlugcatsEnums.AbstractObjectType.FireEgg)
					{
						return new CreatureTemplate.Relationship(CreatureTemplate.Relationship.Type.Eats, 0.15f);
					}
					else if (ModManager.Watcher && apo.type == WatcherEnums.AbstractObjectType.FireSpriteLarva)
					{
						return new CreatureTemplate.Relationship(CreatureTemplate.Relationship.Type.Eats, 0.2f);
					}
				}

				if (otherReal?.grasps != null && rep.VisualContact)
				{
					for (int i = 0; i < otherReal.grasps.Length; i++)
					{
						var g = otherReal.grasps[i];
						if (g == null) continue;

						var grabbed = g.grabbed;
						var grabber = g.grabber;

						if (grabber is Lizard yl && yl.Template.type == CreatureTemplate.Type.YellowLizard && grabbed is Lizard fl && fl.Template.type == DiversityEnums.CreatureTemplateType.ForestLizard
							&& yl.AI.creature.personality.dominance > 0.7f)
						{
							return new CreatureTemplate.Relationship(CreatureTemplate.Relationship.Type.Uncomfortable, 1f);
						}

						if (grabbed is Lizard yellow && (yellow.Template.type == CreatureTemplate.Type.YellowLizard || yellow.Template.type != DiversityEnums.CreatureTemplateType.ForestLizard)
							&& (yellow.dead || yellow.LizardState.health < 0.5f))
						{
							float attackStrength = 1f;
							if (!yellow.dead)
							{
								attackStrength = Mathf.Lerp(0.3f, 1f, 1f - yellow.LizardState.health);
							}
							return new CreatureTemplate.Relationship(CreatureTemplate.Relationship.Type.Attacks, attackStrength);
						}

						bool smallPrey = grabbed is Fly or Hazer or LanternMouse or Cicada or EggBug or JetFish or Centipede or SmallNeedleWorm;

						if (smallPrey && (grabber is not Lizard lz || (lz.Template.type != CreatureTemplate.Type.YellowLizard && lz.Template.type != DiversityEnums.CreatureTemplateType.ForestLizard)))
						{
							if (brave > 0.5f && symp > 0.5f) return new CreatureTemplate.Relationship(CreatureTemplate.Relationship.Type.Attacks, (brave + symp) / 2f);
							return new CreatureTemplate.Relationship(CreatureTemplate.Relationship.Type.Antagonizes, 0.4f);
						}

						if (grabbed is Weapon)
						{
							float dist = Vector2.Distance(self.creature.realizedCreature.mainBodyChunk.pos, grabber.mainBodyChunk.pos);

							float fearFactor1 = Mathf.InverseLerp(300f, 50f, dist);
							float resist = (self.creature.personality.bravery + self.creature.personality.aggression) / 2f;

							float fear = Mathf.Clamp01(fearFactor1 * (1f - resist));

							if (fear > 0.6f) return new CreatureTemplate.Relationship(CreatureTemplate.Relationship.Type.Afraid, fear);
							else if (fear > 0.3f) return new CreatureTemplate.Relationship(CreatureTemplate.Relationship.Type.Uncomfortable, fear);
							else if (resist > 0.4f) return new CreatureTemplate.Relationship(CreatureTemplate.Relationship.Type.Attacks, resist);
							else return new CreatureTemplate.Relationship(CreatureTemplate.Relationship.Type.Uncomfortable, 0.2f);
						}
					}
				}

				float fearFactor = 0f;
				bool scary = fearFactor > 0f;

				if (otherAbs.creatureTemplate.type == DLCSharedEnums.CreatureTemplateType.SpitLizard) fearFactor = 0.6f;
				else if (otherAbs.creatureTemplate.type == CreatureTemplate.Type.GreenLizard
					  || ModManager.Watcher &&
					  (otherAbs.creatureTemplate.type == WatcherEnums.CreatureTemplateType.DrillCrab
					  || otherAbs.creatureTemplate.type == WatcherEnums.CreatureTemplateType.BlizzardLizard))
				{
					fearFactor = 0.4f;
				}
				else if (otherAbs.creatureTemplate.type == DLCSharedEnums.CreatureTemplateType.BigJelly
					  || otherAbs.creatureTemplate.type == MoreSlugcatsEnums.CreatureTemplateType.FireBug) fearFactor = 0.3f;
				else if (otherAbs.creatureTemplate.type == CreatureTemplate.Type.KingVulture) fearFactor = 0.2f;
				else if (otherAbs.creatureTemplate.type == CreatureTemplate.Type.LizardTemplate
					  || otherAbs.creatureTemplate.type == CreatureTemplate.Type.Scavenger
					  || otherAbs.creatureTemplate.type == DLCSharedEnums.CreatureTemplateType.ScavengerElite
					  || otherAbs.creatureTemplate.type == DLCSharedEnums.CreatureTemplateType.StowawayBug
					  || otherAbs.creatureTemplate.type == MoreSlugcatsEnums.CreatureTemplateType.ScavengerKing
					  || ModManager.Watcher &&
					  (otherAbs.creatureTemplate.type == WatcherEnums.CreatureTemplateType.ScavengerDisciple
					  || otherAbs.creatureTemplate.type == WatcherEnums.CreatureTemplateType.ScavengerTemplar))
				{
					fearFactor = 0.1f;
				}

				if (scary)
				{
					float adjustedFear = fearFactor;

					if (fearFactor < 0.75f)
					{
						int nearbyForests = 0;
						foreach (var ac in self.creature.Room.creatures)
						{
							if (ac.realizedCreature is Lizard fl && fl.Template.type == DiversityEnums.CreatureTemplateType.ForestLizard && fl != self.creature.realizedCreature && !fl.dead)
							{
								float dist = Vector2.Distance(self.creature.realizedCreature.mainBodyChunk.pos, fl.mainBodyChunk.pos);
								if (dist < 300f) nearbyForests++;
							}
						}

						if (nearbyForests > 0)
						{
							float courageFactor = Mathf.Clamp01(nearbyForests / 2f);
							adjustedFear = Mathf.Lerp(fearFactor, fearFactor * 0.5f, courageFactor);
						}
					}

					return new CreatureTemplate.Relationship(CreatureTemplate.Relationship.Type.Afraid, adjustedFear);
				}

				float intimidationFactor = 0f;
				bool intimidating = intimidationFactor > 0f;

				if (otherAbs.creatureTemplate.type == CreatureTemplate.Type.BigSpider
					|| otherAbs.creatureTemplate.type == CreatureTemplate.Type.SpitterSpider
					|| otherAbs.creatureTemplate.type == DLCSharedEnums.CreatureTemplateType.MotherSpider)
				{
					intimidationFactor = 0.4f;
				}
				else if (ModManager.Watcher &&
					  (otherAbs.creatureTemplate.type == WatcherEnums.CreatureTemplateType.BigMoth))
				{
					intimidationFactor = 0.3f;
				}
				else if (otherAbs.creatureTemplate.type == CreatureTemplate.Type.Centiwing
					  || otherAbs.creatureTemplate.type == CreatureTemplate.Type.Centipede
					  || otherAbs.creatureTemplate.type == CreatureTemplate.Type.PoleMimic
					  || otherAbs.creatureTemplate.type == CreatureTemplate.Type.TentaclePlant
					  || otherAbs.creatureTemplate.type == DLCSharedEnums.CreatureTemplateType.AquaCenti)
				{
					intimidationFactor = 0.1f;
				}

				if (intimidating)
				{
					float adjustedFear = intimidationFactor;

					if (intimidationFactor < 0.75f)
					{
						int nearbyForests = 0;
						foreach (var ac in self.creature.Room.creatures)
						{
							if (ac.realizedCreature is Lizard fl && fl.Template.type == DiversityEnums.CreatureTemplateType.ForestLizard && fl != self.creature.realizedCreature && !fl.dead)
							{
								float dist = Vector2.Distance(self.creature.realizedCreature.mainBodyChunk.pos, fl.mainBodyChunk.pos);
								if (dist < 300f) nearbyForests++;
							}
						}

						if (nearbyForests > 0)
						{
							float courageFactor = Mathf.Clamp01(nearbyForests / 2f);
							adjustedFear = Mathf.Lerp(intimidationFactor, intimidationFactor * 0.5f, courageFactor);
						}
					}

					return new CreatureTemplate.Relationship(CreatureTemplate.Relationship.Type.StayOutOfWay, adjustedFear);
				}
				return result;
			}
			else return orig(self, dRelation);
		}

		public static SoundID On_LizardVoice_GetMyVoiceTrigger(On.LizardVoice.orig_GetMyVoiceTrigger orig, LizardVoice self)
		{
			SoundID result = orig(self);
			if (self.lizard is ForestLizard forestLizard)
			{
				List<SoundID> list = new List<SoundID>();
				SoundID soundID = new SoundID("Lizard_Voice_Yellow_A");
				if (soundID.Index != -1 && forestLizard.abstractPhysicalObject.world.game.soundLoader.workingTriggers[soundID.Index]) list.Add(soundID);
				result = list.Count != 0 ? list[UnityEngine.Random.Range(0, list.Count)] : SoundID.None;
			}
			return result;
		}
	}
}