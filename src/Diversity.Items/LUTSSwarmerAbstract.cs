namespace Diversity
{
    public class LUTSSwarmerAbstract : AbstractConsumable
    {
        public LUTSSwarmerAbstract(World world, PhysicalObject realizedObject, WorldCoordinate pos, EntityID id, int originRoom, int placedObjectIndex, PlacedObject.ConsumableObjectData data)
            : base(world, DiversityEnums.AbstractObjectType.LUTSSwarmer, realizedObject, pos, id, originRoom, placedObjectIndex, data)
        {
        }

        public override void Realize()
        {
            base.Realize();
            if (realizedObject == null) realizedObject = new LUTSSwarmer(this, world);
        }

        public override string ToString() => base.ToString();
    }
}