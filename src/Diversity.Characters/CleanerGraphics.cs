using MoreSlugcats;
using System;
using System.Linq;
using UnityEngine;

namespace Diversity
{
	public static class CleanerGraphics
	{
		public static void ApplyHooks()
		{
			On.PlayerGraphics.InitiateSprites += PlayerGraphics_InitiateSprites;
			On.PlayerGraphics.DrawSprites += PlayerGraphics_DrawSprites;
		}

		private static void PlayerGraphics_DrawSprites(On.PlayerGraphics.orig_DrawSprites orig, PlayerGraphics self, RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, float timeStacker, Vector2 camPos)
		{
			orig(self, sLeaser, rCam, timeStacker, camPos);

			if (self.owner is Player player0 && player0 == null) return;
			if (self.owner is Player player1 && (VoidSpace.IsVoided(player1) || VoidSpace.IsAnyPlayerVoided)) return;
			if (self.owner is not Player player2 || player2.slugcatStats.name != DiversityEnums.SlugcatStatsName.Cleaner ||
				!DiversityOptions.Show_Cleaner_stars.Value || rCam.room.game.paused || player2.inShortcut || player2.room.game.IsArenaSession) return;

			var playerEx = player2.GetCat();
			if (playerEx == null) return;

			if (!DiversityOptions.Old_Cleaner_Tail.Value)
			{
				if (playerEx.energyBulb != null) playerEx.energyBulb.DrawSprites(sLeaser, rCam, timeStacker, camPos);
			}
			else
			{
				if (playerEx.TailGlowStart < 0 || playerEx.TailGlowStart >= sLeaser.sprites.Length) return;

				float blowCharges = playerEx.blowCharges;
				bool threatNearby = CheckForThreat(player2, out float threatIntensity);
				bool friendlyScavengerNearby = CheckForFriendlyScavenger(player2);
				bool friendlyLizardNearby = CheckForFriendlyLizard(player2);
				int starCount = 10;

				for (int i = 0; i < starCount; i++)
				{
					int spriteIndex = playerEx.TailGlowStart + i;
					if (spriteIndex < 0 || spriteIndex >= sLeaser.sprites.Length || sLeaser.sprites[spriteIndex] == null) continue;

					TailSegment tailSegment = self.tail.Length > 1 ? self.tail[Mathf.Clamp(self.tail.Length - 6 + (i % 5), 0, self.tail.Length - 1)] : self.tail.LastOrDefault();

					if (tailSegment != null)
					{
						Vector2 tailPosition = Vector2.Lerp(tailSegment.lastPos, tailSegment.pos, timeStacker);
						UpdateStar(sLeaser.sprites[spriteIndex], tailPosition, camPos, blowCharges, i, threatNearby, threatIntensity, friendlyScavengerNearby, friendlyLizardNearby);
					}
				}
			}
		}

		private static void PlayerGraphics_InitiateSprites(On.PlayerGraphics.orig_InitiateSprites orig, PlayerGraphics self, RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam)
		{
			orig(self, sLeaser, rCam);

			if (self.owner is Player player0 && player0 == null) return;
			if (self.owner is Player player1 && (VoidSpace.IsVoided(player1) || VoidSpace.IsAnyPlayerVoided)) return;
			if (self.owner is not Player player2 || player2.slugcatStats.name != DiversityEnums.SlugcatStatsName.Cleaner || !DiversityOptions.Show_Cleaner_stars.Value ||
				rCam.room.game.paused || player2.inShortcut || player2.room.game.IsArenaSession) return;

			var playerEx = player2.GetCat();
			if (playerEx == null) return;

			if (!DiversityOptions.Old_Cleaner_Tail.Value)
			{
				playerEx.energyBulb = new EnergyBulb(self);
				playerEx.energyBulb.InitiateSprites(sLeaser, rCam);
				playerEx.energyBulb.AddToContainer(sLeaser, rCam);
			}
			else
			{

				int starCount = 10;
				int startIndex = sLeaser.sprites.Length;
				Array.Resize(ref sLeaser.sprites, startIndex + starCount);
				playerEx.TailGlowStart = startIndex;

				for (int i = 0; i < starCount; i++)
				{
					int idx = playerEx.TailGlowStart + i;
					if (idx < 0 || idx >= sLeaser.sprites.Length) continue;

					sLeaser.sprites[idx] = new FSprite("Futile_White", true)
					{
						shader = rCam.room.game.rainWorld.Shaders["FlatLight"],
						color = Color.white,
						scale = 0.6f,
						anchorX = 0.5f,
						anchorY = 0.5f
					};
				}

				FContainer container = rCam.ReturnFContainer("Foreground");
				for (int i = 0; i < starCount; i++)
				{
					int spriteIndex = playerEx.TailGlowStart + i;
					if (spriteIndex >= 0 && spriteIndex < sLeaser.sprites.Length && sLeaser.sprites[spriteIndex] != null)
					{
						sLeaser.sprites[spriteIndex].RemoveFromContainer();
						container.AddChild(sLeaser.sprites[spriteIndex]);
					}
				}
			}
		}

		private static void UpdateStar(FSprite star, Vector2 position, Vector2 camPos, float blowCharges, int index,
			bool threatNearby, float threatIntensity, bool friendlyScavengerNearby, bool friendlyLizardNearby)
		{
			if (star == null) return;
			star.x = position.x - camPos.x;
			star.y = position.y - camPos.y;

			star.scale = Mathf.Lerp(0.3f, 1.2f, Mathf.Clamp01(blowCharges / 10f));
			star.alpha = Mathf.Lerp(0.1f, 1f, Mathf.Clamp01(blowCharges / 10f));

			bool isFullCharge = (blowCharges - Mathf.Floor(blowCharges)) == 0 && blowCharges > index;
			if (isFullCharge) star.color = Color.yellow;
			else star.color = Color.Lerp(Color.cyan, Color.white, Mathf.Sin(Time.time * 3f) * 0.5f + 0.5f);

			if (threatNearby)
			{
				float flickerSpeed = Mathf.Lerp(1f, 5f, threatIntensity);
				float flicker = Mathf.Abs(Mathf.Sin(Time.time * flickerSpeed));
				star.color = Color.Lerp(star.color, Color.red, flicker * threatIntensity);
			}

			if (friendlyScavengerNearby)
			{
				float glow = Mathf.Sin(Time.time * 2f) * 0.5f + 0.5f;
				star.color = Color.Lerp(star.color, Color.green, glow);
			}

			if (friendlyLizardNearby)
			{
				float glow = Mathf.Sin(Time.time * 3f) * 0.5f + 0.5f;
				star.color = Color.Lerp(star.color, Color.green, glow);
			}
		}

		private static bool CheckForThreat(Player player, out float intensity)
		{
			float minDistance = 300f;
			float closestThreatDistance = float.MaxValue;
			bool threatFound = false;

			foreach (var abstractCreature in player.room.abstractRoom.creatures)
			{
				var realizedCreature = abstractCreature.realizedCreature;

				if (realizedCreature == null || realizedCreature.dead || realizedCreature == player) continue;

				if (IsSafeCreature(realizedCreature)) continue;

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

					if (likeLevel > 0.5f ||
						(scavenger.abstractCreature.abstractAI?.RealAI?.CurrentPlayerAggression(player.abstractCreature) ?? 0) <= 0.2f)
					{
						float distance = Vector2.Distance(player.mainBodyChunk.pos, scavenger.mainBodyChunk.pos);
						if (distance < 200f) return true;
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
						if (distance < 200f) return true;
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
	}
}