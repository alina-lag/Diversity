using UnityEngine;

namespace Diversity
{
    public class LUTSSwarmer : NSHSwarmer
    {
        public LUTSSwarmer(AbstractPhysicalObject a, World world) : base(a)
		{
			typeof(NSHSwarmer).GetField("myColor",
				System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public)?.SetValue(this, new Color(1f, 0f, 0.3f));
		}

        //public override void DrawSprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, float timeStacker, Vector2 camPos)
        //{
        //    base.DrawSprites(sLeaser, rCam, timeStacker, camPos);

        //    foreach (var sp in sLeaser.sprites) sp.color = new Color(1f, 1f, 0.3f);
        //}
    }
}