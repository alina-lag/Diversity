using HUD;
using System.Linq;
using UnityEngine;

namespace Diversity
{
    public class ElectricMeter : HudPart
    {
        public ElectricMeter(HUD.HUD hud, FContainer fContainer) : base(hud)
        {
            if (this.hud.owner is Player player)
            {
                this.blowCharges = player.GetCat().blowCharges;
                this.Initialize((int)player.GetCat().MaxBlowCharges, 3, 60f, fContainer);
            }
            Debug.Log("[Diversity]  Electric meter added to HUD");
        }
        public void Initialize(int count, int color, float y, FContainer fContainer)
        {
            this.circles = new HUDCircle[count];
            this.pos = new Vector2(this.hud.rainWorld.options.ScreenSize.x / 2f - (float)count * 21.6f / 2f, y);
            this.lastPos = this.pos;
            for (int i = 0; i < count; i++)
            {
                this.circles[i] = new HUDCircle(this.hud, HUDCircle.SnapToGraphic.smallEmptyCircle, fContainer, color)
                {
                    fade = 1f,
                    lastFade = 1f
                };
            }
        }

        public Player hudPlayer
        {
            get
            {
                Player result;
                if (this.hud.owner is Player player)
                {
                    result = player;
                }
                else
                {
                    if (this.hud.owner is ArenaGameSession arenaGameSession)
                    {
                        result = ((Enumerable.Count<AbstractCreature>(arenaGameSession.game.Players) > 0) ? (arenaGameSession.game.Players[0].realizedCreature as Player) : null);
                    }
                    else
                    {
                        result = null;
                    }
                }
                return result;
            }
        }

        public override void Update()
        {
            if (hudPlayer == null || hudPlayer.room == null || hudPlayer.room.game == null || hudPlayer.room.game.IsArenaSession) return;

            float targetBlow = hudPlayer.GetCat().blowCharges;
            blowCharges = Mathf.Lerp(blowCharges, targetBlow, 0.25f);

            bool shouldShow = Plugin.ShowElectricity(hudPlayer) && blowCharges > 0.05f;

            fade = Mathf.Lerp(fade, shouldShow ? 1f : 0f, 0.1f);

            lastPos = pos;
            pos.x = hud.rainWorld.options.ScreenSize.x / 2f - circles.Length * 21.6f / 2f;

            float maxBlow = hudPlayer.GetCat().MaxBlowCharges;
            float segmentWidth = maxBlow / circles.Length;

            for (int i = 0; i < circles.Length; i++)
            {
                var circle = circles[i];
                if (circle == null) continue;

                circle.Update();

                float segmentMin = i * segmentWidth;
                float segmentMax = (i + 1) * segmentWidth;
                float fill = Mathf.Clamp01((blowCharges - segmentMin) / segmentWidth);

                float targetRad = Mathf.Lerp(maxRadius * 0.5f, maxRadius, fill);
                float targetThick = Mathf.Lerp(2f, targetRad, fill);

                circle.fade = Mathf.Lerp(circle.fade, fade, 0.1f);
                circle.rad = Mathf.Lerp(circle.rad, targetRad, 0.2f);
                circle.thickness = Mathf.Lerp(circle.thickness, targetThick, 0.2f);
                circle.pos = pos + new Vector2(i * 21.6f, 0f);
            }

            lastFade = fade;
        }

        public override void Draw(float timeStacker)
        {
            if (hudPlayer == null || hudPlayer.room == null || hudPlayer.room.game == null) return;

            float interpFade = Mathf.Lerp(lastFade, fade, timeStacker);
            if (interpFade <= 0.01f) return;

            for (int i = 0; i < circles.Length; i++)
            {
                var circle = circles[i];
                if (circle != null && circle.fade > 0.01f) circle.Draw(timeStacker);
            }
        }

        public Vector2 DrawPos(float timeStacker)
        {
            return Vector2.Lerp(this.lastPos, this.pos, timeStacker);
        }

        public HUDCircle[] circles;
        public Vector2 pos;
        public Vector2 lastPos;
        public float maxRadius = 6f;
        private float blowCharges;
        public float fade;
        public float lastFade;
    }
}