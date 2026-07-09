using MoreSlugcats;
using RWCustom;
using System;
using UnityEngine;
using Watcher;

namespace Diversity
{
	public class EnergyBulb
	{
		private readonly PlayerGraphics pGraphics;
		private int speckleSprite = -1;
		private int glowSprite = -1;
		private readonly int specklesPerSide = 5;
		private readonly int speckleSpriteLength;
		private readonly int glowSpriteLength;
		private float distance = 3f;
		private const float maxCharge = 10f;
		private readonly float chargePerSpeckle;

		public EnergyBulb(PlayerGraphics graphics)
		{
			this.pGraphics = graphics;
			speckleSpriteLength = 2 * specklesPerSide;
			glowSpriteLength = 2 * specklesPerSide;
			chargePerSpeckle = maxCharge / specklesPerSide;
		}

		public int SpeckleSprite(int side, int speckle)
		{
			if (speckleSprite < 0) return -1;
			return speckleSprite + side * specklesPerSide + speckle;
		}
		public int GlowSprite(int side, int speckle)
		{
			if (glowSprite < 0) return -1;
			return glowSprite + side * specklesPerSide + speckle;
		}

		public void InitiateSprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam)
		{
			if (pGraphics.owner is not Player player) return;
			if (VoidSpace.IsVoided(player) || VoidSpace.IsAnyPlayerVoided) return;
			if (player.slugcatStats.name != DiversityEnums.SlugcatStatsName.Cleaner || !DiversityOptions.Show_Cleaner_stars.Value) return;

			speckleSprite = sLeaser.sprites.Length;
			Array.Resize(ref sLeaser.sprites, speckleSprite + speckleSpriteLength + glowSpriteLength);

			glowSprite = speckleSprite + speckleSpriteLength;

			for (int i = 0; i < 2; i++)
			{
				for (int j = 0; j < specklesPerSide; j++)
				{
					sLeaser.sprites[SpeckleSprite(i, j)] = new FSprite("Pebble5");
					if (i == 1) sLeaser.sprites[SpeckleSprite(i, j)].scaleX = -1f;

					sLeaser.sprites[GlowSprite(i, j)] = new FSprite("Futile_White", true)
					{
						shader = rCam.room.game.rainWorld.Shaders["FlatLight"],
						color = Color.white,
						scale = 1.5f,
						anchorX = 0.5f,
						anchorY = 0.5f,
						isVisible = false
					};
				}
			}
		}
		public void DrawSprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, float timeStacker, Vector2 camPos)
		{
			if (speckleSprite < 0 || glowSprite < 0 || sLeaser.sprites.Length < speckleSprite + speckleSpriteLength + glowSpriteLength) return;
			if (pGraphics.owner is not Player player) return;
			if (VoidSpace.IsVoided(player) || VoidSpace.IsAnyPlayerVoided) return;
			if (player.slugcatStats.name != DiversityEnums.SlugcatStatsName.Cleaner || !DiversityOptions.Show_Cleaner_stars.Value) return;

			var cat = player.GetCat();
			if (cat == null) return;

			float blowCharges = cat.blowCharges;
			bool threatNearby = CheckForThreat(player, out float threatIntensity);
			bool friendlyScavengerNearby = CheckForFriendlyScavenger(player);
			bool friendlyLizardNearby = CheckForFriendlyLizard(player);
			bool ambushPredatorNearby = false;

			foreach (var abstractCreature in player.room.abstractRoom.creatures)
			{
				var realizedCreature = abstractCreature.realizedCreature;
				if (realizedCreature == null || realizedCreature.dead || realizedCreature == player) continue;
				ambushPredatorNearby = IsAmbushOrDangerousCreature(realizedCreature);
				break;
			}

			if (pGraphics.tail == null || pGraphics.tail.Length < 3) return;

			int tailLength = pGraphics.tail.Length;
			int startSegment = 0;
			int endSegment = tailLength - 2;
			if (endSegment <= startSegment) endSegment = Mathf.Min(1, tailLength - 1);

			Vector2 tailStart = Vector2.Lerp(pGraphics.tail[startSegment].lastPos, pGraphics.tail[startSegment].pos, timeStacker);
			Vector2 tailEnd = Vector2.Lerp(pGraphics.tail[endSegment].lastPos, pGraphics.tail[endSegment].pos, timeStacker);
			Vector2 tailDirection = (tailStart - tailEnd).normalized;
			Vector2 tailPos1 = Vector2.Lerp(pGraphics.tail[0].lastPos, pGraphics.tail[0].pos, timeStacker);
			Vector2 tailPos2 = Vector2.Lerp(pGraphics.tail[1].lastPos, pGraphics.tail[1].pos, timeStacker);

			float tailAngle = Custom.AimFromOneVectorToAnother(tailPos2, tailPos1);
			float leftSideAlpha = 1f;
			float rightSideAlpha = 1f;
			float turnIntensity = Mathf.Abs(tailAngle) / 22.5f;

			if (tailAngle > 5f) // Хвост повернут вправо
			{
				leftSideAlpha = Mathf.Lerp(1f, 1.2f, turnIntensity);
				rightSideAlpha = Mathf.Lerp(1f, 0f, turnIntensity);
			}
			else if (tailAngle < -5f) // Хвост повернут влево
			{
				rightSideAlpha = Mathf.Lerp(1f, 1.2f, turnIntensity);
				leftSideAlpha = Mathf.Lerp(1f, 0f, turnIntensity);
			}
			else // Хвост примерно прямо (-5° до 5°)
			{
				leftSideAlpha = 1f;
				rightSideAlpha = 1f;
			}

			leftSideAlpha = Mathf.Clamp(leftSideAlpha, 0f, 1f);
			rightSideAlpha = Mathf.Clamp(rightSideAlpha, 0f, 1f);

			if (!DiversityOptions.Show_Cleaner_stars.Value)
			{
				leftSideAlpha = 0f;
				rightSideAlpha = 0f;
			}

			Vector2 perpendicular = Custom.PerpendicularVector(-tailDirection);

			for (int side = 0; side < 2; side++)
			{
				float sideAlpha = (side == 0) ? leftSideAlpha : rightSideAlpha;
				bool isVisible = sideAlpha > 0.01f;

				for (int speckleIndex = 0; speckleIndex < specklesPerSide; speckleIndex++)
				{
					int speckleSpriteIndex = SpeckleSprite(side, speckleIndex);
					int glowSpriteIndex = GlowSprite(side, speckleIndex);

					if (speckleSpriteIndex >= sLeaser.sprites.Length || glowSpriteIndex >= sLeaser.sprites.Length) continue;

					SpeckleState state = GetSpeckleState(blowCharges, speckleIndex);
					float baseScale = 0.6f - 0.025f * speckleIndex;

					float t = speckleIndex / (float)(specklesPerSide - 1);
					float offsetAmount = 5f;
					Vector2 alongTail = Vector2.Lerp(tailStart, tailEnd, t);
					Vector2 offset = perpendicular * offsetAmount * ((side == 0) ? -1f : 1f);
					offset *= (1f - t * 0.3f);

					sLeaser.sprites[speckleSpriteIndex].x = alongTail.x - camPos.x + offset.x;
					sLeaser.sprites[speckleSpriteIndex].y = alongTail.y - camPos.y + offset.y;
					sLeaser.sprites[glowSpriteIndex].x = alongTail.x - camPos.x + offset.x;
					sLeaser.sprites[glowSpriteIndex].y = alongTail.y - camPos.y + offset.y;

					float finalScale = baseScale * sideAlpha;
					sLeaser.sprites[speckleSpriteIndex].scale = finalScale;

					if (isVisible)
					{
						sLeaser.sprites[speckleSpriteIndex].isVisible = true;
						sLeaser.sprites[speckleSpriteIndex].alpha = GetAlphaForState(state) * sideAlpha;

						Color baseColor = GetColorForState(state);
						Color finalColor = ApplyColorModifications(baseColor, state, threatNearby, threatIntensity, friendlyScavengerNearby, friendlyLizardNearby, ambushPredatorNearby);

						sLeaser.sprites[speckleSpriteIndex].color = finalColor;
						ManageGlow(sLeaser, glowSpriteIndex, state, finalColor, sideAlpha, finalScale);
					}
					else
					{
						sLeaser.sprites[speckleSpriteIndex].isVisible = false;
						sLeaser.sprites[glowSpriteIndex].isVisible = false;
					}
				}
			}
		}
		public void AddToContainer(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam)
		{
			if (speckleSprite < 0) return;

			FContainer foregroundContainer = rCam.ReturnFContainer("Foreground");
			FContainer lightsContainer = rCam.ReturnFContainer("ForegroundLights");

			for (int i = 0; i < 2; i++)
			{
				for (int j = 0; j < specklesPerSide; j++)
				{
					int speckleSpriteIndex = SpeckleSprite(i, j);
					int glowSpriteIndex = GlowSprite(i, j);

					if (speckleSpriteIndex >= 0 && speckleSpriteIndex < sLeaser.sprites.Length && sLeaser.sprites[speckleSpriteIndex] != null)
					{
						sLeaser.sprites[speckleSpriteIndex].RemoveFromContainer();
						foregroundContainer.AddChild(sLeaser.sprites[speckleSpriteIndex]);
					}
					if (glowSpriteIndex >= 0 && glowSpriteIndex < sLeaser.sprites.Length && sLeaser.sprites[glowSpriteIndex] != null)
					{
						sLeaser.sprites[glowSpriteIndex].RemoveFromContainer();
						lightsContainer.AddChild(sLeaser.sprites[glowSpriteIndex]);
					}
				}
			}
		}

		private void ManageGlow(RoomCamera.SpriteLeaser sLeaser, int glowSpriteIndex, SpeckleState state, Color speckleColor, float visibilityFactor, float speckleScale)
		{
			var glowSprite = sLeaser.sprites[glowSpriteIndex];

			if (state == SpeckleState.Full || state == SpeckleState.Active || state == SpeckleState.Filling)
			{
				glowSprite.isVisible = visibilityFactor > 0.1f;

				if (glowSprite.isVisible)
				{
					float glowScaleMultiplier = 1f;
					switch (state)
					{
						case SpeckleState.Filling:
							glowScaleMultiplier = Mathf.Lerp(1.2f, 1.5f, Mathf.Sin(Time.time * 4f) * 0.5f + 0.5f);
							break;
						case SpeckleState.Full:
							glowScaleMultiplier = 1.3f;
							break;
						case SpeckleState.Active:
							glowScaleMultiplier = Mathf.Lerp(1.1f, 1.25f, Mathf.Sin(Time.time * 2f) * 0.5f + 0.5f);
							break;
					}

					glowSprite.scale = speckleScale * 3f * glowScaleMultiplier * visibilityFactor;
					glowSprite.alpha = GetGlowAlphaForState(state) * visibilityFactor;

					Color glowColor = speckleColor;
					glowColor.r = Mathf.Min(glowColor.r * 1.3f, 1f);
					glowColor.g = Mathf.Min(glowColor.g * 1.3f, 1f);
					glowColor.b = Mathf.Min(glowColor.b * 1.3f, 1f);
					glowSprite.color = glowColor;
				}
			}
			else glowSprite.isVisible = false;
		}
		private float GetGlowAlphaForState(SpeckleState state)
		{
			switch (state)
			{
				case SpeckleState.Filling: return Mathf.Lerp(0.3f, 0.6f, Mathf.Sin(Time.time * 5f) * 0.5f + 0.5f);
				case SpeckleState.Full: return 0.5f;
				case SpeckleState.Active: return Mathf.Lerp(0.4f, 0.55f, Mathf.Sin(Time.time * 3f) * 0.5f + 0.5f);
				default: return 0f;
			}
		}

		private enum SpeckleState
		{
			Empty,
			Filling,
			Full,
			Active
		}
		private SpeckleState GetSpeckleState(float blowCharges, int speckleIndex)
		{
			float chargeForThisSpeckle = blowCharges - (speckleIndex * chargePerSpeckle);

			if (chargeForThisSpeckle <= 0f) return SpeckleState.Empty;
			else if (chargeForThisSpeckle >= chargePerSpeckle) return SpeckleState.Full;
			else if (speckleIndex == Mathf.Floor(blowCharges / chargePerSpeckle)) return SpeckleState.Filling;
			else return SpeckleState.Active;
		}

		private Color GetColorForState(SpeckleState state)
		{
			switch (state)
			{
				case SpeckleState.Empty: return Color.gray * 0.5f;

				case SpeckleState.Filling:
					float pulse = Mathf.Sin(Time.time * 4f) * 0.3f + 0.7f;
					return Color.Lerp(Color.cyan * 0.8f, Color.cyan, pulse);

				case SpeckleState.Full: return Color.yellow;

				case SpeckleState.Active:
					float softPulse = Mathf.Sin(Time.time * 2f) * 0.2f + 0.8f;
					return Color.Lerp(Color.yellow * 0.9f, Color.yellow, softPulse);

				default: return Color.white;
			}
		}
		private float GetAlphaForState(SpeckleState state)
		{
			switch (state)
			{
				case SpeckleState.Filling: return Mathf.Sin(Time.time * 5f) * 0.2f + 0.7f;
				case SpeckleState.Empty:
				case SpeckleState.Full:
				case SpeckleState.Active: return 1f;

				default: return 1f;
			}
		}
		private Color ApplyColorModifications(Color baseColor, SpeckleState state, bool threatNearby, float threatIntensity, bool friendScav, bool friendLizard, bool ambush)
		{
			Color result = baseColor;
			float breath = Mathf.Sin(Time.time * 3f) * 0.5f + 0.5f;

			if (threatNearby && threatIntensity > 0.1f)
			{
				float flickerSpeed = ambush ? Mathf.Lerp(8f, 12f, threatIntensity) : Mathf.Lerp(2f, 8f, threatIntensity);
				float flicker = Mathf.Abs(Mathf.Sin(Time.time * flickerSpeed));
				float redAmount = threatIntensity * flicker;

				if (state == SpeckleState.Filling || state == SpeckleState.Active)
				{
					result = Color.Lerp(result, Color.red, redAmount * 0.7f);
				}
				else result = Color.Lerp(result, Color.red * 0.5f, redAmount * 0.3f);
			}
			else if (friendScav || friendLizard)
			{
				if (state == SpeckleState.Filling || state == SpeckleState.Active)
				{
					result = Color.Lerp(result, Color.green, breath);
				}
				else result = Color.Lerp(result, Color.green * 0.5f, breath);
			}

			return result;
		}

		private static bool CheckForThreat(Player player, out float intensity)
		{
			float minDistance = 0f;
			float closestThreatDistance = float.MaxValue;
			bool threatFound = false;

			foreach (var abstractCreature in player.room.abstractRoom.creatures)
			{
				var realizedCreature = abstractCreature.realizedCreature;

				if (realizedCreature == null || realizedCreature.dead || realizedCreature == player) continue;

				if (IsSafeCreature(realizedCreature)) continue;
				minDistance = IsAmbushOrDangerousCreature(realizedCreature) ? 1800f : 900f;

				float distance = Vector2.Distance(player.mainBodyChunk.pos, realizedCreature.mainBodyChunk.pos);
				if (distance < minDistance && distance < closestThreatDistance &&
					realizedCreature.abstractCreature.abstractAI?.RealAI?.CurrentPlayerAggression(player.abstractCreature) > 0.01f)
				{
					closestThreatDistance = distance;
					threatFound = true;
				}
			}

			intensity = threatFound ? Mathf.Clamp01(1f - (closestThreatDistance / minDistance)) : 0f;
			return threatFound;
		}
		private static bool CheckForFriendlyScavenger(Player player)
		{
			if (player == null) return false;
			if (player.room == null) return false;
			foreach (var abstractCreature in player.room.abstractRoom.creatures)
			{
				if (abstractCreature == null) continue;
				if (abstractCreature.realizedCreature is Scavenger scavenger)
				{
					if (scavenger == null) continue;
					float likeLevel = player.room.game.session.creatureCommunities.LikeOfPlayer(CreatureCommunities.CommunityID.Scavengers, -1,
						(player.abstractCreature.state as PlayerState).playerNumber);

					if (likeLevel > 0.5f || (scavenger.abstractCreature.abstractAI?.RealAI?.CurrentPlayerAggression(player.abstractCreature) ?? 0) <= 0.2f)
					{
						float distance = Vector2.Distance(player.mainBodyChunk.pos, scavenger.mainBodyChunk.pos);
						if (distance < 300f) return true;
					}
				}
			}
			return false;
		}
		private static bool CheckForFriendlyLizard(Player player)
		{
			if (player == null) return false;
			if (player.room == null) return false;
			foreach (var abstractCreature in player.room.abstractRoom.creatures)
			{
				if (abstractCreature == null) continue;
				if (abstractCreature?.realizedCreature is Lizard lizard && lizard.AI != null && lizard.AI.friendTracker != null)
				{
					if (lizard == null) continue;
					var friendTracker = lizard.AI.friendTracker;

					if (friendTracker.friend == player && friendTracker.friendRel != null &&
						(friendTracker.friendRel.like > 0.5f && friendTracker.friendRel.tempLike > 0.5f ||
						(lizard.abstractCreature.abstractAI?.RealAI?.CurrentPlayerAggression(player.abstractCreature) ?? 0) <= 0.2f))
					{
						float distance = Vector2.Distance(player.mainBodyChunk.pos, lizard.mainBodyChunk.pos);
						if (distance < 300f) return true;
					}
				}
			}
			return false;
		}
		private static bool IsSafeCreature(Creature creature)
		{
			if (creature == null) return false;
			if (creature.room == null) return false;
			CreatureTemplate.Type type = creature.abstractCreature.creatureTemplate.type;
			return creature.abstractCreature != null && creature.abstractCreature.realizedCreature != null &&
				(HelpingHand.HelperMethods.ThreatAsesser.IsFriendly(creature) ||
				(creature is Leech or Spider ||
				 type == CreatureTemplate.Type.Slugcat ||
				 type == CreatureTemplate.Type.Salamander ||
				 type == CreatureTemplate.Type.BlueLizard ||
				 type == DLCSharedEnums.CreatureTemplateType.Inspector ||
				 type == MoreSlugcatsEnums.CreatureTemplateType.SlugNPC));
		}
		private static bool IsAmbushOrDangerousCreature(Creature creature)
		{
			if (creature == null) return false;
			if (creature.room == null) return false;

			CreatureTemplate.Type type = creature.abstractCreature.creatureTemplate.type;

			return creature.abstractCreature != null && creature.abstractCreature.realizedCreature != null &&
				(HelpingHand.HelperMethods.ThreatAsesser.IsRotten(creature) || creature is DropBug or BigEel or TentaclePlant or PoleMimic or MirosBird ||
				 type == CreatureTemplate.Type.WhiteLizard || type == CreatureTemplate.Type.BlackLizard ||
				 (type == CreatureTemplate.Type.Salamander && creature.Submersion > 0.5f) ||
				 type == CreatureTemplate.Type.RedCentipede || type == CreatureTemplate.Type.RedLizard ||
				 type == CreatureTemplate.Type.SpitterSpider || type == CreatureTemplate.Type.KingVulture ||
				 type == DLCSharedEnums.CreatureTemplateType.MirosVulture || type == DLCSharedEnums.CreatureTemplateType.ZoopLizard ||
				 type == DLCSharedEnums.CreatureTemplateType.SpitLizard || type == DLCSharedEnums.CreatureTemplateType.StowawayBug ||
				 (type == DLCSharedEnums.CreatureTemplateType.AquaCenti && creature.Submersion > 0.5f) ||
				 type == MoreSlugcatsEnums.CreatureTemplateType.FireBug || type == MoreSlugcatsEnums.CreatureTemplateType.TrainLizard ||
				 ModManager.Watcher && (type == WatcherEnums.CreatureTemplateType.DrillCrab || type == WatcherEnums.CreatureTemplateType.BigSandGrub ||
				 type == WatcherEnums.CreatureTemplateType.Loach || type == WatcherEnums.CreatureTemplateType.BlizzardLizard ||
				 type == WatcherEnums.CreatureTemplateType.BasiliskLizard || type == WatcherEnums.CreatureTemplateType.Angler));
		}
	}
}