namespace Diversity
{
    public class HunterLanternAbstract : AbstractConsumable
    {
        public HunterLanternAbstract(World world, PhysicalObject realizedObject, WorldCoordinate pos, EntityID id, int originRoom, int placedObjectIndex, PlacedObject.ConsumableObjectData data)
            : base(world, DiversityEnums.AbstractObjectType.HunterLantern, realizedObject, pos, id, originRoom, placedObjectIndex, data)
        {
        }

        public override void Realize()
        {
            base.Realize();
            if (realizedObject == null) realizedObject = new HunterLantern(this);
        }

        public override string ToString() => base.ToString();
    }
}