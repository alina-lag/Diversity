using Fisobs.Core;
using Fisobs.Items;
using Fisobs.Sandbox;
using UnityEngine;
using static Diversity.DiversityEnums;

namespace Diversity
{
    public class SlimeLanternFisob : Fisob
    {
        public SlimeLanternFisob() : base(AbstractObjectType.SlimeLantern)
        {
            Icon = new SimpleIcon("Symbol_Lantern", Color.yellow);
            RegisterUnlock(SandboxUnlockID.SlimeLantern, null, 0);
            SandboxPerformanceCost = new SandboxPerformanceCost(0.5f, 0.2f);
        }

        public override AbstractPhysicalObject Parse(World world, EntitySaveData data, SandboxUnlock unlock)
        {
            return new SlimeLanternAbstract(world, null, data.Pos, data.ID, 0, 0, null);
        }
    }
}