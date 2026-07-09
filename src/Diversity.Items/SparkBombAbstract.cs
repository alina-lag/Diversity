namespace Diversity
{
    public class SparkBombAbstract : AbstractConsumable
    {
        public SparkBombAbstract(World world, PhysicalObject realizedObject, WorldCoordinate pos, EntityID id, int originRoom, int placedObjectIndex, PlacedObject.ConsumableObjectData data)
            : base(world, DiversityEnums.AbstractObjectType.SparkBomb, realizedObject, pos, id, originRoom, placedObjectIndex, data)
        { }

        public override void Realize()
        {
            base.Realize();
            if (realizedObject == null) realizedObject = new SparkBomb(this, world);
        }

        public override string ToString() => base.ToString();
    }
}