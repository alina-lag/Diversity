namespace Diversity
{
    public class FireLanternAbstract : AbstractConsumable
    {
        public FireLanternAbstract(World world, PhysicalObject realizedObject, WorldCoordinate pos, EntityID id, int originRoom, int placedObjectIndex, PlacedObject.ConsumableObjectData data)
            : base(world, DiversityEnums.AbstractObjectType.FireLantern, realizedObject, pos, id, originRoom, placedObjectIndex, data)
        {
        }

        public override void Realize()
        {
            base.Realize();
            if (realizedObject == null) realizedObject = new FireLantern(this);
        }

        public override string ToString() => base.ToString();
    }
}