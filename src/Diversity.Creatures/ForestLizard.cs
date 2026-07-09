using Random = UnityEngine.Random;
using UnityEngine;

namespace Diversity
{
	public class ForestLizard : Lizard
	{
		public ForestLizard(AbstractCreature abstractCreature, World world) : base(abstractCreature, world)
		{
			Random.State state = Random.state;
			Random.InitState(abstractCreature.ID.RandomSeed);
			effectColor = Random.ColorHSV(0.05f, 0.4f, 0.3f, 0.5f, 0.8f, 1f);
			Random.state = state;
		}

		public override void LoseAllGrasps() => ReleaseGrasp(0);
	}
}