namespace Diversity
{
	public class ForestLizardAI : LizardAI
	{
		public enum ForestSpecialBehavior
		{
			None,
			PlayfulBite,
			FetchItem,
			DeliverToFriend,
			FetchWeapon,
			CarrySlugNPC
		}

		public ForestSpecialBehavior forestBehavior;
		public AbstractPhysicalObject fetchTarget;
		public Creature fetchCreatureTarget;
		public Player owner;

		public ForestLizardAI(AbstractCreature creature, World world) : base(creature, world)
		{
			yellowAI = new YellowAI(this);
			AddModule(yellowAI);

			if (creature.creatureTemplate.type == DiversityEnums.CreatureTemplateType.ForestLizard) forestBehavior = ForestSpecialBehavior.None;
		}

		public override PathCost TravelPreference(MovementConnection connection, PathCost cost) => yellowAI.TravelPreference(connection, cost);
	}
}