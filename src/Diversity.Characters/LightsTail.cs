using System.Linq;
using UnityEngine;

namespace Diversity
{
	public class LightsTail
	{
		private readonly PlayerGraphics pGraphics;
		private readonly int firstSprite;
		private Color baseColor;
		private const int lightCount = 1;
		private const int flareCount = 1;

		public int SpriteCount => lightCount + flareCount;
		public int StartIndex => firstSprite;

		public LightsTail(PlayerGraphics graphics, int startSprite)
		{
			this.pGraphics = graphics;
			this.firstSprite = startSprite;
		}

		private int LightSprite(int light) => firstSprite + light;
		private int FlareSprite(int flare) => firstSprite + lightCount + flare;

		public void SetColors(Color baseCol, Color defaultLightCol)
		{
			baseColor = baseCol;
			baseColor = PlayerGraphics.CustomColorsEnabled() ? PlayerGraphics.CustomColorSafety(2) : defaultLightCol;
		}

		public void InitiateSprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam)
		{
			if (firstSprite < 0 || firstSprite + SpriteCount > sLeaser.sprites.Length)
			{
				Plugin.Logger?.LogError($"Invalid firstSprite index: {firstSprite}");
				return;
			}

			for (int i = 0; i < lightCount; i++)
			{
				sLeaser.sprites[LightSprite(i)] = new FSprite("Futile_White", true)
				{
					anchorX = 0.5f,
					anchorY = 0.5f,
					shader = rCam.room.game.rainWorld.Shaders["FlatLight"],
					color = baseColor,
					scale = 1.5f
				};
			}
			for (int i = 0; i < flareCount; i++)
			{
				sLeaser.sprites[FlareSprite(i)] = new FSprite("Futile_White", true)
				{
					shader = rCam.room.game.rainWorld.Shaders["FlareBomb"],
					color = Color.white,
					scale = 58.5f,
					anchorX = 0.5f,
					anchorY = 0.5f,
					isVisible = false
				};
			}
		}
		public void DrawSprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, float timeStacker, Vector2 camPos)
		{
			if (pGraphics.owner is not Player player) return;

			var cat = player.GetCat();
			if (cat == null) return;

			TailSegment tailEnd = pGraphics.tail?.LastOrDefault();
			if (tailEnd == null) return;

			Vector2 tailPos = Vector2.Lerp(tailEnd.lastPos, tailEnd.pos, timeStacker);
			Vector2 drawPos = tailPos - camPos;

			float speed = Mathf.Clamp01(player.mainBodyChunk.vel.magnitude / 9f);
			float glow = Mathf.Lerp(0.6f, 1f, speed);
			float scale = Mathf.Lerp(1.2f, 1.8f, speed);

			if (player.Malnourished)
			{
				glow *= 0.5f;
				scale *= 0.9f;
			}

			if (cat != null && cat.burningCat > 0f)
			{
				glow = Mathf.Max(glow, 1.2f);
				scale = Mathf.Max(scale, 2.0f);
			}

			Color flickerColor = Color.Lerp(baseColor, Color.white, Mathf.Sin(Time.time * 3f) * 0.3f + 0.7f);

			for (int i = 0; i < lightCount; i++)
			{
				int spriteIndex = LightSprite(i);
				if (spriteIndex >= sLeaser.sprites.Length || sLeaser.sprites[spriteIndex] == null) continue;

				sLeaser.sprites[spriteIndex].x = drawPos.x;
				sLeaser.sprites[spriteIndex].y = drawPos.y;
				sLeaser.sprites[spriteIndex].scale = scale;
				sLeaser.sprites[spriteIndex].alpha = glow;
				sLeaser.sprites[spriteIndex].color = flickerColor;
			}
			for (int i = 0; i < flareCount; i++)
			{
				int spriteIndex = FlareSprite(i);
				if (spriteIndex >= sLeaser.sprites.Length || sLeaser.sprites[spriteIndex] == null) continue;

				sLeaser.sprites[spriteIndex].x = drawPos.x;
				sLeaser.sprites[spriteIndex].y = drawPos.y;

				if (cat.burningCat > 0f)
				{
					sLeaser.sprites[spriteIndex].isVisible = true;
					sLeaser.sprites[spriteIndex].alpha = Mathf.Lerp(cat.lastFlashAlpha, cat.flashAplha, timeStacker);
					sLeaser.sprites[spriteIndex].scale = 58.5f + Mathf.Sin(Time.time * 10f) * 2f;
				}
				else sLeaser.sprites[spriteIndex].isVisible = false;
			}
		}
	}
}