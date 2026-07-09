using Fisobs.Core;
using Fisobs.Items;
using Fisobs.Sandbox;
using UnityEngine;
using static Diversity.DiversityEnums;

namespace Diversity
{
    public class SparkBombFisob : Fisob
    {
        public SparkBombFisob() : base(AbstractObjectType.SparkBomb)
        {
            Icon = new SimpleIcon("Symbol_FlashBomb", Color.white);
            RegisterUnlock(SandboxUnlockID.SparkBomb, null, 0);
            SandboxPerformanceCost = new SandboxPerformanceCost(0.5f, 0.2f);
        }

        public override AbstractPhysicalObject Parse(World world, EntitySaveData data, SandboxUnlock unlock)
        {
            return new SparkBombAbstract(world, null, data.Pos, data.ID, 0, 0, null);
        }
    }
}