namespace Diversity
{
    public class NeuronLanternAbstract : AbstractConsumable
    {
        public NeuronLanternAbstract(World world, PhysicalObject realizedObject, WorldCoordinate pos, EntityID id, int originRoom, int placedObjectIndex, PlacedObject.ConsumableObjectData data)
            : base(world, DiversityEnums.AbstractObjectType.NeuronLantern, realizedObject, pos, id, originRoom, placedObjectIndex, data)
        {
        }

        public override void Realize()
        {
            base.Realize();
            if (realizedObject == null) realizedObject = new NeuronLantern(this);
        }

        public override string ToString() => base.ToString();
    }
}