using UnityEngine;

namespace Diversity
{
    public class GhostRipple : CosmeticSprite
    {
        public float rad;
        public float alpha;
        public float baseRad;
        public float lightAlpha;
        private float pulseSpeed;
        private float pulseStrength;
        private float fadeSpeed = 0.02f;

        private bool fading = false;
        private bool withLight;

        private Color rippleColor;
        private Color lightColor;

        private LightSource attachedLight;
        public GhostWorldPresence.GhostID ghostNumber;

        private const int RippleSprite = 0;
        private const int LightSprite = 1;

        public GhostRipple(Vector2 pos, float baseRadius, float pulseStrength = 0.2f, float pulseSpeed = 0.5f, bool withLight = false)
        {
            this.pos = pos;
            this.lastPos = pos;
            this.baseRad = baseRadius;
            this.pulseStrength = pulseStrength;
            this.pulseSpeed = pulseSpeed;
            this.alpha = 0f;
            this.rad = baseRadius;
            this.rippleColor = new Color(0.4f, 0.7f, 1f);
            this.lightColor = new Color(0.3f, 0.6f, 1f);
            this.withLight = withLight;
        }

        public void StartFadeOut(float speed = 0.02f)
        {
            fading = true;
            fadeSpeed = speed;
        }

        public override void Update(bool eu)
        {
            base.Update(eu);

            float pulse = Mathf.Sin(Time.time * pulseSpeed) * pulseStrength;
            float targetRad = baseRad + baseRad * pulse * 0.1f;
            rad = Mathf.Lerp(rad, targetRad, 0.15f);
            float alphaTarget = fading ? 0f : 0.5f;
            alpha = Mathf.Lerp(alpha, alphaTarget, fading ? fadeSpeed : 0.07f);

            if (withLight && room != null)
            {
                if (attachedLight == null || attachedLight.slatedForDeletetion)
                {
                    attachedLight = new LightSource(pos, false, new Color(0.3f, 0.6f, 1f), this)
                    {
                        flat = true,
                        requireUpKeep = false,
                        noGameplayImpact = true,
                        affectedByPaletteDarkness = 0f
                    };
                    room.AddObject(attachedLight);
                }

                attachedLight.setPos = pos;

                float ghostValue = 0f;
                if (room?.game?.session is StoryGameSession session && session.saveState.deathPersistentSaveData.ghostsTalkedTo != null)
                {
                    if (ghostNumber != null && session.saveState.deathPersistentSaveData.ghostsTalkedTo.TryGetValue(ghostNumber, out int visits)) ghostValue = visits;
                }

                attachedLight.setRad = Mathf.Lerp(attachedLight.rad, baseRad / 3f, 0.1f);
                attachedLight.setAlpha = Mathf.Lerp(attachedLight.alpha, Mathf.Lerp(0.3f, 1f, ghostValue), 0.5f);
            }

            if (fading)
            {
                if (alpha < 0.01f)
                {
                    if (attachedLight != null)
                    {
                        attachedLight.Destroy();
                        attachedLight = null;
                    }
                    Destroy();
                }
            }
        }

        public override void InitiateSprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam)
        {
            int count = withLight ? 2 : 1;
            sLeaser.sprites = new FSprite[count];

            sLeaser.sprites[RippleSprite] = new FSprite("Futile_White", true);
            sLeaser.sprites[RippleSprite].shader = rCam.game.rainWorld.Shaders["GravityDisruptor"];

			sLeaser.sprites[RippleSprite].anchorX = 0.5f;
            sLeaser.sprites[RippleSprite].anchorY = 0.5f;

            if (withLight)
            {
                sLeaser.sprites[LightSprite] = new FSprite("Futile_White", true);
                sLeaser.sprites[LightSprite].shader = rCam.game.rainWorld.Shaders["Bloom"];
                sLeaser.sprites[LightSprite].anchorX = 0.5f;
                sLeaser.sprites[LightSprite].anchorY = 0.5f;
            }

            AddToContainer(sLeaser, rCam, null);
        }

        public override void DrawSprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, float timeStacker, Vector2 camPos)
        {
            Vector2 drawPos = Vector2.Lerp(lastPos, pos, timeStacker) - camPos;
            float scale = Mathf.Max(0.001f, rad / 50f);

            var ripple = sLeaser.sprites[RippleSprite];
            ripple.x = drawPos.x;
            ripple.y = drawPos.y;
            ripple.scale = scale;
            ripple.color = rippleColor;
            ripple.alpha = alpha;

            if (withLight)
            {
                var light = sLeaser.sprites[LightSprite];
                light.x = drawPos.x;
                light.y = drawPos.y;
                light.scale = scale * 1.2f;
                light.color = lightColor;
                light.alpha = alpha * 1.5f;
            }

            base.DrawSprites(sLeaser, rCam, timeStacker, camPos);
        }

        public override void AddToContainer(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, FContainer newContainer)
        {
            if (newContainer == null) newContainer = rCam.ReturnFContainer("Bloom");

            foreach (var s in sLeaser.sprites) s.RemoveFromContainer();

            rCam.ReturnFContainer("Bloom").AddChild(sLeaser.sprites[RippleSprite]);
        }
    }
}