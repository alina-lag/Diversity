using Fisobs.Core;
using Fisobs.Items;
using Fisobs.Sandbox;
using UnityEngine;
using static Diversity.DiversityEnums;

namespace Diversity
{
    public class HunterLanternFisob : Fisob
    {
        public HunterLanternFisob() : base(AbstractObjectType.HunterLantern)
        {
            Icon = new SimpleIcon("Symbol_Lantern", Color.green);
            RegisterUnlock(SandboxUnlockID.HunterLantern, null, 0);
            SandboxPerformanceCost = new SandboxPerformanceCost(0.5f, 0.2f);
        }

        public override AbstractPhysicalObject Parse(World world, EntitySaveData data, SandboxUnlock unlock)
        {
            return new HunterLanternAbstract(world, null, data.Pos, data.ID, 0, 0, null);
        }
    }
}