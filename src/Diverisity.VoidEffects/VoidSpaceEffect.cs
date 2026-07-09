using UnityEngine;

namespace Diversity
{
    public class VoidSpaceEffect
    {
        private RoomCamera camera;
        private FSprite fullScreenEffect;
        public float alpha;
        private bool active;
        private float fadeSpeed = 0.05f;
        private float maxAlpha = 0.9f;

        public VoidSpaceEffect(RoomCamera cam)
        {
            camera = cam;
            Setup();
        }

        private void Setup()
        {
            if (fullScreenEffect == null)
            {
                fullScreenEffect = new FSprite("Futile_White");
                fullScreenEffect.scaleX = camera.game.rainWorld.options.ScreenSize.x / 8f;
                fullScreenEffect.scaleY = camera.game.rainWorld.options.ScreenSize.y;
                fullScreenEffect.anchorX = 0f;
                fullScreenEffect.anchorY = 0f;
                fullScreenEffect.shader = camera.game.rainWorld.Shaders["LevelMelt2"];
                fullScreenEffect.alpha = 0f;
            }
            UpdateContainer();
        }

        private void UpdateContainer()
        {
            if (fullScreenEffect != null)
            {
                fullScreenEffect.RemoveFromContainer();
                camera.ReturnFContainer("GrabShaders").AddChild(fullScreenEffect);
            }
        }

        public void Activate()
        {
            active = true;
        }

        public void Deactivate()
        {
            active = false;
        }

        public void Update()
        {
            if (camera == null || camera.room == null) return;

            float target = active ? 1f : 0f;
            alpha = Mathf.Lerp(alpha, target, fadeSpeed);
            float displayAlpha = Mathf.Min(alpha, maxAlpha);

            if (fullScreenEffect != null)
            {
                fullScreenEffect.isVisible = displayAlpha > 0.01f;
                fullScreenEffect.alpha = Mathf.Pow(displayAlpha, 0.5f);
            }
        }

        public void Destroy()
        {
            if (fullScreenEffect != null)
            {
                fullScreenEffect.RemoveFromContainer();
                fullScreenEffect = null;
            }
        }
    }
}