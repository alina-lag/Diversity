using UnityEngine;

namespace Diversity
{
    public class GooiePuff : PuffBall
    {
        public GooiePuff(AbstractPhysicalObject a, World world) : base(a, world)
        {
            sporeColor = Color.Lerp(Color.cyan, Color.black, 0.3f);
        }

        public override void DrawSprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, float ts, Vector2 camPos)
        {
            base.DrawSprites(sLeaser, rCam, ts, camPos);
            foreach (var sp in sLeaser.sprites) sp.color = sporeColor;
        }
    }
}