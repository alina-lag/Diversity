using Fisobs.Core;
using Fisobs.Items;
using Fisobs.Sandbox;
using UnityEngine;
using static Diversity.DiversityEnums;

namespace Diversity
{
    public class SpinipFisob : Fisob
    {
        public SpinipFisob() : base(AbstractObjectType.Spinip)
        {
            Icon = new SimpleIcon("Symbol_Lantern", Color.yellow);
            RegisterUnlock(SandboxUnlockID.Spinip, null, 0);
            SandboxPerformanceCost = new SandboxPerformanceCost(0.5f, 0.2f);
        }

        public override AbstractPhysicalObject Parse(World world, EntitySaveData data, SandboxUnlock unlock)
        {
            return new SpinipAbstract(world, null, data: null, data.Pos, data.ID);
        }
    }
}