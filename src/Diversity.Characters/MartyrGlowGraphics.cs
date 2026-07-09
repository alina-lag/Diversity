using UnityEngine;

namespace Diversity
{
    public class MartyrGlowGraphics : CosmeticSprite, IDrawable
    {
        public Player player;
        public Vector2 glowPos;
        public Vector2 lastGlowPos;
        public Color glowColor;
        public float glowRadius;
        public float glowAlpha;
        private RoomCamera.SpriteLeaser myLeaser;
        private bool initialized = false;

        private const int GlowSprite = 0;
        private const int LightSprite = 1;

        public MartyrGlowGraphics(Player player)
        {
            this.player = player;
            this.glowColor = new Color(224f / 255f, 176f / 255f, 0f);
            this.glowRadius = 80f;
            this.glowAlpha = 0.3f;
            this.pos = GetHeadPosition();
            this.lastPos = pos;
        }

        private Vector2 GetHeadPosition()
        {
            if (player.graphicsModule is PlayerGraphics pg && pg.head != null)
            {
                return pg.head.pos;
            }
            else if (player.mainBodyChunk != null)
            {
                return player.mainBodyChunk.pos;
            }
            return player.firstChunk.pos;
        }

        public override void Update(bool eu)
        {
            base.Update(eu);

            lastPos = pos;
            pos = GetHeadPosition();

            lastGlowPos = lastPos;
            glowPos = pos;

            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 2f);
            glowAlpha = Mathf.Lerp(0.3f, 0.6f, pulse);

            if (player.room == null || player.slatedForDeletetion || player.dead)
            {
                Destroy();
            }
        }

        public override void InitiateSprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam)
        {
            this.myLeaser = sLeaser;
            sLeaser.sprites = new FSprite[2];

            sLeaser.sprites[GlowSprite] = new FSprite("Futile_White", true);
            sLeaser.sprites[GlowSprite].shader = rCam.game.rainWorld.Shaders["GoldenGlow"];
            sLeaser.sprites[GlowSprite].anchorX = 0.5f;
            sLeaser.sprites[GlowSprite].anchorY = 0.5f;
            sLeaser.sprites[GlowSprite].color = glowColor;
            sLeaser.sprites[GlowSprite].alpha = glowAlpha;

            sLeaser.sprites[LightSprite] = new FSprite("Futile_White", true);
            sLeaser.sprites[LightSprite].shader = rCam.game.rainWorld.Shaders["FlatWaterLightBothSides"];
            sLeaser.sprites[LightSprite].anchorX = 0.5f;
            sLeaser.sprites[LightSprite].anchorY = 0.5f;
            sLeaser.sprites[LightSprite].color = glowColor;
            sLeaser.sprites[LightSprite].alpha = glowAlpha * 0.5f;

            AddToContainer(sLeaser, rCam, null);
            initialized = true;
        }

        public override void DrawSprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, float timeStacker, Vector2 camPos)
        {
            if (!initialized || sLeaser.sprites == null || sLeaser.sprites.Length == 0) return;

            Vector2 drawPos = Vector2.Lerp(lastPos, pos, timeStacker) - camPos;
            float scaleFactor = Mathf.Max(0.001f, glowRadius / 50f);

            sLeaser.sprites[GlowSprite].x = drawPos.x;
            sLeaser.sprites[GlowSprite].y = drawPos.y;
            sLeaser.sprites[GlowSprite].scale = scaleFactor * 1.6f;
            sLeaser.sprites[GlowSprite].alpha = glowAlpha;

            sLeaser.sprites[LightSprite].x = drawPos.x;
            sLeaser.sprites[LightSprite].y = drawPos.y;
            sLeaser.sprites[LightSprite].scale = scaleFactor * 3.2f;
            sLeaser.sprites[LightSprite].alpha = glowAlpha * 0.5f;

            if (sLeaser.deleteMeNextFrame) sLeaser.CleanSpritesAndRemove();
        }

        public override void ApplyPalette(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, RoomPalette palette) { }

        public override void AddToContainer(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, FContainer newContainer)
        {
            if (newContainer == null)
                newContainer = rCam.ReturnFContainer("Bloom");

            foreach (var sprite in sLeaser.sprites)
            {
                sprite.RemoveFromContainer();
                newContainer.AddChild(sprite);
            }
        }

        public override void Destroy()
        {
            if (myLeaser != null)
            {
                myLeaser.CleanSpritesAndRemove();
                myLeaser = null;
            }
            base.Destroy();
        }
    }
}