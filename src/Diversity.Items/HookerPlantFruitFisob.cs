using Fisobs.Core;
using Fisobs.Items;
using Fisobs.Sandbox;
using UnityEngine;
using static Diversity.DiversityEnums;

namespace Diversity
{
    public class HookerPlantFruitFisob : Fisob
    {
        public HookerPlantFruitFisob() : base(AbstractObjectType.HookerPlantFruit)
        {
            Icon = new SimpleIcon("Symbol_Firecracker", Color.white);
            RegisterUnlock(SandboxUnlockID.HookerPlantVine, null, 0);
            SandboxPerformanceCost = new SandboxPerformanceCost(0.5f, 0.2f);
        }

        public override AbstractPhysicalObject Parse(World world, EntitySaveData data, SandboxUnlock unlock)
        {
            return new HookerPlantFruitAbstract(world, null, data.Pos, data.ID, 0, 0, null);
        }
    }
}