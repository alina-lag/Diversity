using RWCustom;
using UnityEngine;

namespace Diversity
{
	public class LightsCheeks
	{
		private readonly PlayerGraphics pGraphics;
		private readonly int firstSprite;
		private Vector2[] relativeOffsets;
		private Color baseColor;
		private const int lightCount = 2;
		private const int flareCount = 2;

		public int SpriteCount => lightCount + flareCount;
		public int StartIndex => firstSprite;

		public LightsCheeks(PlayerGraphics pg, int firstSprite)
		{
			this.pGraphics = pg;
			this.firstSprite = firstSprite;
			relativeOffsets = new Vector2[lightCount];

			float offsetY = -0.1f;
			float offsetX = 0.6f;
			relativeOffsets[0] = new Vector2(-offsetX, offsetY);  // Левая щека
			relativeOffsets[1] = new Vector2(+offsetX, offsetY);  // Правая щека
		}

		private int LightSprite(int index) => firstSprite + index;
		private int FlareSprite(int index) => firstSprite + lightCount + index;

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
					scale = 1f
				};
			}
			for (int i = 0; i < flareCount; i++)
			{
				sLeaser.sprites[FlareSprite(i)] = new FSprite("Futile_White", true)
				{
					shader = rCam.room.game.rainWorld.Shaders["FlareBomb"],
					color = Color.white,
					scale = 8.5f,
					anchorX = 0.5f,
					anchorY = 0.5f,
					isVisible = false
				};
			}
		}
		public void DrawSprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, float timeStacker, Vector2 camPos)
		{
			if (pGraphics.owner is not Player player) return;

			var playerEx = player.GetCat();
			if (playerEx == null) return;

			Vector2 headPos = Vector2.Lerp(player.bodyChunks[0].lastPos, player.bodyChunks[0].pos, timeStacker);
			Vector2 bodyPos = Vector2.Lerp(player.bodyChunks[1].lastPos, player.bodyChunks[1].pos, timeStacker);
			Vector2 direction = Custom.DirVec(bodyPos, headPos);

			Color flickerColor = Color.Lerp(baseColor, Color.white, Mathf.Sin(Time.time * 3f) * 0.25f + 0.75f);
			float angleDeg = Custom.VecToDeg(direction);

			float speed = Mathf.Clamp01(player.mainBodyChunk.vel.magnitude / 9f);
			float glow = Mathf.Lerp(0.8f, 1f, speed);
			float scale = Mathf.Lerp(0.8f, 1.5f, speed);

			if (player.Malnourished)
			{
				glow *= 0.5f;
				scale *= 0.9f;
			}

			if (playerEx.burningCat > 0f)
			{
				glow = Mathf.Max(glow, 1.2f);
				scale = Mathf.Max(scale, 2.0f);
			}

			for (int i = 0; i < lightCount; i++)
			{
				int spriteIndex = LightSprite(i);
				if (spriteIndex >= sLeaser.sprites.Length || sLeaser.sprites[spriteIndex] == null) continue;

				Vector2 offset = Custom.rotateVectorDeg(relativeOffsets[i], angleDeg) * 14f;
				Vector2 worldPos = headPos + offset;

				sLeaser.sprites[spriteIndex].x = worldPos.x - camPos.x;
				sLeaser.sprites[spriteIndex].y = worldPos.y - camPos.y;
				sLeaser.sprites[spriteIndex].scale = scale;
				sLeaser.sprites[spriteIndex].alpha = glow;
				sLeaser.sprites[spriteIndex].color = flickerColor;
				sLeaser.sprites[spriteIndex].rotation = angleDeg;
			}
			for (int i = 0; i < flareCount; i++)
			{
				int spriteIndex = FlareSprite(i);
				if (spriteIndex >= sLeaser.sprites.Length || sLeaser.sprites[spriteIndex] == null) continue;

				int offsetIndex = Mathf.Min(i, lightCount - 1);
				Vector2 offset = Custom.rotateVectorDeg(relativeOffsets[offsetIndex], angleDeg) * 14f;
				Vector2 worldPos = headPos + offset;

				sLeaser.sprites[spriteIndex].x = worldPos.x - camPos.x;
				sLeaser.sprites[spriteIndex].y = worldPos.y - camPos.y;

				if (playerEx.burningCat > 0f)
				{
					sLeaser.sprites[spriteIndex].isVisible = true;
					sLeaser.sprites[spriteIndex].alpha = Mathf.Lerp(playerEx.lastFlashAlpha, playerEx.flashAplha, timeStacker);
					sLeaser.sprites[spriteIndex].scale = 8.5f + Mathf.Sin(Time.time * 10f) * 2f;
				}
				else sLeaser.sprites[spriteIndex].isVisible = false;
			}
		}
	}
}