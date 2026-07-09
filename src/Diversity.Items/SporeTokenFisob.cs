using Fisobs.Core;
using Fisobs.Items;
using Fisobs.Sandbox;
using UnityEngine;
using static Diversity.DiversityEnums;

namespace Diversity
{
	public class SporeTokenFisob : Fisob
	{
		public SporeTokenFisob() : base(AbstractObjectType.SporeToken)
		{
			Icon = new SimpleIcon("Symbol_Rock", Color.white);
			//RegisterUnlock(SandboxUnlockID.SporeToken, null, 0);
			SandboxPerformanceCost = new SandboxPerformanceCost(0.5f, 0.2f);
		}

		public override AbstractPhysicalObject Parse(World world, EntitySaveData data, SandboxUnlock unlock)
		{
			return new SporeTokenAbstract(world, DiversityEnums.AbstractObjectType.SporeToken, null, data.Pos, data.ID);
		}
	}
}