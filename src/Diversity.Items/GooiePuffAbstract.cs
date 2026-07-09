using UnityEngine;

namespace Diversity
{
    public class GooiePuffAbstract : AbstractConsumable
    {
        public Color sporeColor;
        public Color SporeColor = Color.cyan;

        public GooiePuffAbstract(World world, PhysicalObject realizedObject, WorldCoordinate pos, EntityID id, int originRoom, int placedObjectIndex, PlacedObject.ConsumableObjectData data)
            : base(world, DiversityEnums.AbstractObjectType.GooiePuff, realizedObject, pos, id, originRoom, placedObjectIndex, data)
        {
            this.sporeColor = SporeColor;
        }

        public override void Realize()
        {
            base.Realize();
            if (realizedObject == null) realizedObject = new GooiePuff(this, world);
        }

        public override string ToString() => base.ToString();

		public static void RecolorPuffToCyan(On.PuffBall.orig_DrawSprites orig, PuffBall self, RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, float timeStacker, Vector2 camPos)
		{
			orig(self, sLeaser, rCam, timeStacker, camPos);

			if (self.abstractPhysicalObject is GooiePuffAbstract sporePuff)
			{
				self.sporeColor = sporePuff.SporeColor;

				for (int i = 0; i < 2; i++)
				{
					sLeaser.sprites[i].color = sporePuff.SporeColor;
				}

				for (int j = 0; j < self.dots.Length; j++)
				{
					sLeaser.sprites[3 + j].color = Color.Lerp(sporePuff.SporeColor, new Color(0.1f, 0.1f, 0.1f), 0.3f);
					sLeaser.sprites[3 + self.dots.Length + j].color = sporePuff.SporeColor;
				}
			}
		}
    }
}