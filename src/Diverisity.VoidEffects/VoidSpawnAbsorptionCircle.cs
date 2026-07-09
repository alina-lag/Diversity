using System;
using UnityEngine;

namespace Diversity
{
    public class EnhancedVoidSpawnAbsorptionCircle : CosmeticSprite
    {
        public float rad;
        public float lastRad;
        public float life;
        public float lifeTime;
        public float alpha;
        public float baseRad;
        public float lightAlpha;
        private float fadeSpeed = 0.02f;
        private bool fading = false;
        public Color circleColor;
        private Color lightColor;
        private LightSource attachedLight;
        public GhostWorldPresence.GhostID ghostNumber;
        private bool withLight;
        public float pulseAmount;
        public float squish;
        private const int CircleSprite = 0;
        private const int LightSprite = 1;

        public EnhancedVoidSpawnAbsorptionCircle(Vector2 pos, float startRad, float lifeTime, Color circleColor, Color lightColor, float squish = 1f, bool withLight = false)
        {
            this.pos = pos;
            this.lastPos = pos;
            this.rad = startRad;
            this.lastRad = startRad;
            this.life = 0f;
            this.lifeTime = lifeTime;
            this.circleColor = circleColor;
            this.lightColor = lightColor;
            this.alpha = 1f;
            this.squish = squish;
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

            lastRad = rad;
            life += 1f / lifeTime;
            rad += 6f * Mathf.Sin(life * (float)Math.PI);
            alpha = Mathf.Pow(1f - life, 0.7f);

            if (life >= 1f)
            {
                Destroy();
            }

            float alphaTarget = fading ? 0f : 0.25f;
            alpha = Mathf.Lerp(alpha, alphaTarget, fading ? fadeSpeed : 0.07f);

            if (withLight && room != null)
            {
                if (attachedLight == null || attachedLight.slatedForDeletetion)
                {
                    attachedLight = new LightSource(pos, false, new Color(0.3f, 0.6f, 1f), this)
                    {
                        flat = true,
                        requireUpKeep = false,
                        affectedByPaletteDarkness = 0f
                    };
                    room.AddObject(attachedLight);
                }

                attachedLight.setPos = pos;

                float ghostValue = 0f;
                if (room?.game?.session is StoryGameSession session && session.saveState.deathPersistentSaveData.ghostsTalkedTo != null)
                {
                    if (ghostNumber != null && session.saveState.deathPersistentSaveData.ghostsTalkedTo.TryGetValue(ghostNumber, out int visits))
                        ghostValue = visits;
                }

                attachedLight.setRad = Mathf.Lerp(attachedLight.rad, baseRad / 3f, 0.1f);
                attachedLight.setAlpha = Mathf.Lerp(attachedLight.alpha, Mathf.Lerp(0.1f, 1f, ghostValue), 0.1f);
            }

            if (fading)
            {
                baseRad = Mathf.Lerp(baseRad, 0f, fadeSpeed);
                rad = Mathf.Lerp(rad, 0f, fadeSpeed);
                if (rad < 0.5f && alpha < 0.01f)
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
            base.InitiateSprites(sLeaser, rCam);
            int count = withLight ? 2 : 1;
            sLeaser.sprites = new FSprite[count];
            sLeaser.sprites[CircleSprite] = new FSprite("Futile_White");
            sLeaser.sprites[CircleSprite].shader = rCam.game.rainWorld.Shaders["VectorCircleFadable"];
            sLeaser.sprites[CircleSprite].anchorX = 0.5f;
            sLeaser.sprites[CircleSprite].anchorY = 0.5f;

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
            base.DrawSprites(sLeaser, rCam, timeStacker, camPos);

            Vector2 drawPos = Vector2.Lerp(lastPos, pos, timeStacker);
            float drawRad = Mathf.Lerp(lastRad, rad, timeStacker);
            float scale = Mathf.Max(0.001f, rad / 50f);

            var ripple = sLeaser.sprites[CircleSprite];
            ripple.x = drawPos.x - camPos.x;
            ripple.y = drawPos.y - camPos.y;
            ripple.scale = drawRad / squish;
            ripple.alpha = alpha / Mathf.Max(drawRad * 0.1f, 1f);
            ripple.color = circleColor;

            if (withLight)
            {
                var light = sLeaser.sprites[LightSprite];
                light.x = drawPos.x;
                light.y = drawPos.y;
                light.scale = scale * 1.2f;
                light.color = lightColor;
                light.alpha = alpha * 1.5f;
            }
        }

        public override void AddToContainer(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, FContainer newContainer)
        {
            if (newContainer == null) newContainer = rCam.ReturnFContainer("Bloom");

            foreach (var s in sLeaser.sprites) s.RemoveFromContainer();

            rCam.ReturnFContainer("Bloom").AddChild(sLeaser.sprites[CircleSprite]);
        }
    }
}