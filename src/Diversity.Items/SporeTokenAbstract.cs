namespace Diversity
{
    public class SporeTokenAbstract : AbstractPhysicalObject
	{
		public SporeTokenAbstract(World world, AbstractObjectType type, PhysicalObject realizedObject, WorldCoordinate pos, EntityID ID)
			: base(world, DiversityEnums.AbstractObjectType.SporeToken, realizedObject, pos, ID)
		{ }

        public override void Realize()
        {
            base.Realize();
            //if (realizedObject == null) realizedObject = new SporeToken(this);
        }

        public override string ToString() => base.ToString();
    }
}