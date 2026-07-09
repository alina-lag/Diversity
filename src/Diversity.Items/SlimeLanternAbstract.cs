namespace Diversity
{
    public class SlimeLanternAbstract : AbstractConsumable
    {
        public SlimeLanternAbstract(World world, PhysicalObject realizedObject, WorldCoordinate pos, EntityID id, int originRoom, int placedObjectIndex, PlacedObject.ConsumableObjectData data)
            : base(world, DiversityEnums.AbstractObjectType.SlimeLantern, realizedObject, pos, id, originRoom, placedObjectIndex, data)
        {
        }

        public override void Realize()
        {
            base.Realize();
            if (realizedObject == null) realizedObject = new SlimeLantern(this);
        }

        public override string ToString() => base.ToString();
    }
}