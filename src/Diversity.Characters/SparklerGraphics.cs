using System;
using UnityEngine;

namespace Diversity
{
	public static class SparklerGraphics
	{
		public static void ApplyHooks()
		{
			On.PlayerGraphics.InitiateSprites += PlayerGraphics_InitiateSprites;
			On.PlayerGraphics.DrawSprites += PlayerGraphics_DrawSprites;
			On.PlayerGraphics.Update += PlayerGraphics_Update;
			On.PlayerGraphics.ApplyPalette += PlayerGraphics_ApplyPalette;
		}

		private static void PlayerGraphics_InitiateSprites(On.PlayerGraphics.orig_InitiateSprites orig, PlayerGraphics self, RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam)
		{
			orig(self, sLeaser, rCam);

			if (self.owner is not Player player || player.slugcatStats.name != DiversityEnums.SlugcatStatsName.Sparkler)
			{
				CleanupAllSprites(sLeaser, self);
				return;
			}

			var cat = player.GetCat();
			if (cat == null) return;

			CleanupAllSprites(sLeaser, self);

			int startIndex = sLeaser.sprites.Length;
			int totalSprites = 0;

			if (cat.tentacles != null && !DiversityOptions.Show_Sparkler_quills.Value) totalSprites += cat.tentacles.SpriteCount;
			if (DiversityOptions.Show_Sparkler_quills.Value) totalSprites += new SparklerQuills(self, 0).SpriteCount;
			if (DiversityOptions.Show_Sparkler_lights.Value)
			{
				totalSprites += new LightsCheeks(self, 0).SpriteCount;
				totalSprites += new LightsTail(self, 0).SpriteCount;
			}

			if (totalSprites > 0) Array.Resize(ref sLeaser.sprites, sLeaser.sprites.Length + totalSprites);

			int currentIndex = startIndex;

			if (cat.tentacleManager != null && !DiversityOptions.Show_Sparkler_quills.Value)
			{
				int start = currentIndex;

				for (int i = 0; i < cat.tentacleManager.tentacles.Length; i++)
				{
					var t = cat.tentacleManager.tentacles[i];

					t.firstSprite = currentIndex;
					t.InitiateSprites(sLeaser, rCam);
					t.AddToContainer(sLeaser, rCam, null);
					currentIndex += t.SpriteCount;
				}
			}
			if (DiversityOptions.Show_Sparkler_quills.Value)
			{
				cat.quills = new SparklerQuills(self, currentIndex);
				cat.quills.InitiateSprites(sLeaser, rCam);
				cat.quills.AddToContainer(sLeaser, rCam, null);
				currentIndex += cat.quills.SpriteCount;
			}

			if (DiversityOptions.Show_Sparkler_lights.Value)
			{
				cat.cheekGlow = new LightsCheeks(self, currentIndex);
				cat.cheekGlow.InitiateSprites(sLeaser, rCam);
				currentIndex += cat.cheekGlow.SpriteCount;

				cat.tailGlow = new LightsTail(self, currentIndex);
				cat.tailGlow.InitiateSprites(sLeaser, rCam);

				FContainer container = rCam.ReturnFContainer("Foreground");
				for (int i = 0; i < cat.cheekGlow.SpriteCount + cat.tailGlow.SpriteCount; i++)
				{
					int spriteIndex = startIndex + totalSprites - (cat.cheekGlow.SpriteCount + cat.tailGlow.SpriteCount) + i;
					if (spriteIndex < sLeaser.sprites.Length && sLeaser.sprites[spriteIndex] != null)
					{
						sLeaser.sprites[spriteIndex].RemoveFromContainer();
						container.AddChild(sLeaser.sprites[spriteIndex]);
					}
				}
			}
		}
		private static void PlayerGraphics_DrawSprites(On.PlayerGraphics.orig_DrawSprites orig, PlayerGraphics self, RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, float timeStacker, Vector2 camPos)
		{
			orig(self, sLeaser, rCam, timeStacker, camPos);

			if (self.owner is not Player player || player.slugcatStats.name != DiversityEnums.SlugcatStatsName.Sparkler) return;

			var cat = player.GetCat();
			if (cat == null) return;

			if (cat.tentacleManager != null && !DiversityOptions.Show_Sparkler_quills.Value) foreach (var t in cat.tentacleManager.tentacles) t?.DrawSprites(sLeaser, rCam, timeStacker, camPos);
			if (cat.quills != null && DiversityOptions.Show_Sparkler_quills.Value) cat.quills.DrawSprites(sLeaser, rCam, timeStacker, camPos);

			if (DiversityOptions.Show_Sparkler_lights.Value && cat.cheekGlow != null && cat.tailGlow != null)
			{
				cat.cheekGlow.DrawSprites(sLeaser, rCam, timeStacker, camPos);
				cat.tailGlow.DrawSprites(sLeaser, rCam, timeStacker, camPos);
			}
		}
		private static void PlayerGraphics_Update(On.PlayerGraphics.orig_Update orig, PlayerGraphics self)
		{
			orig(self);

			if (self.owner is not Player player || player.slugcatStats.name != DiversityEnums.SlugcatStatsName.Sparkler) return;

			var cat = player.GetCat();
			if (cat == null) return;

			cat.quills?.Update();
		}
		private static void PlayerGraphics_ApplyPalette(On.PlayerGraphics.orig_ApplyPalette orig, PlayerGraphics self, RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, RoomPalette palette)
		{
			orig(self, sLeaser, rCam, palette);

			if (self.owner is not Player player || player.slugcatStats.name != DiversityEnums.SlugcatStatsName.Sparkler) return;

			var cat = player.GetCat();
			if (cat == null) return;

			if (cat.quills != null) cat.quills.ApplyPalette(sLeaser, rCam, palette);
		}

		private static void CleanupAllSprites(RoomCamera.SpriteLeaser sLeaser, PlayerGraphics self)
		{
			if (self.owner is not Player player) return;
			var cat = player.GetCat();
			if (cat == null) return;

			int totalSprites = (cat.quills?.SpriteCount ?? 0) +
							   (cat.tentacles?.SpriteCount ?? 0) +
							   (cat.cheekGlow?.SpriteCount ?? 0) +
							   (cat.tailGlow?.SpriteCount ?? 0);
			int startIndex = Mathf.Min(
								cat.quills?.StartIndex ?? int.MaxValue,
								int.MaxValue,
								cat.cheekGlow?.StartIndex ?? int.MaxValue,
								cat.tailGlow?.StartIndex ?? int.MaxValue);

			if (startIndex >= 0 && startIndex < int.MaxValue)
			{
				for (int i = 0; i < totalSprites; i++)
				{
					int spriteIndex = startIndex + i;
					if (spriteIndex >= 0 && spriteIndex < sLeaser.sprites.Length && sLeaser.sprites[spriteIndex] != null)
					{
						sLeaser.sprites[spriteIndex].RemoveFromContainer();
						sLeaser.sprites[spriteIndex] = null;
					}
				}
			}

			cat.tentacles = null;
			cat.quills = null;
			cat.cheekGlow = null;
			cat.tailGlow = null;
		}
	}
}