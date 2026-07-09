namespace Diversity
{
    public class GlowLanternAbstract : AbstractConsumable
    {
        public GlowLanternAbstract(World world, PhysicalObject realizedObject, WorldCoordinate pos, EntityID id, int originRoom, int placedObjectIndex, PlacedObject.ConsumableObjectData data)
            : base(world, DiversityEnums.AbstractObjectType.GlowLantern, realizedObject, pos, id, originRoom, placedObjectIndex, data)
        {
        }

        public override void Realize()
        {
            base.Realize();
            if (realizedObject == null) realizedObject = new GlowLantern(this);
        }

        public override string ToString() => base.ToString();
    }
}