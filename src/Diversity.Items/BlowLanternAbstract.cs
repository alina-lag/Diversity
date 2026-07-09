namespace Diversity
{
    public class BlowLanternAbstract : AbstractConsumable
    {
        public BlowLanternAbstract(World world, PhysicalObject realizedObject, WorldCoordinate pos, EntityID id, int originRoom, int placedObjectIndex, PlacedObject.ConsumableObjectData data)
            : base(world, DiversityEnums.AbstractObjectType.BlowLantern, realizedObject, pos, id, originRoom, placedObjectIndex, data)
        {
        }

        public override void Realize()
        {
            base.Realize();
            if (realizedObject == null) realizedObject = new BlowLantern(this);
        }

        public override string ToString() => base.ToString();
    }
}