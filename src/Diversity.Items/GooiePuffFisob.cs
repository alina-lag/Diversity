using Fisobs.Core;
using Fisobs.Items;
using Fisobs.Sandbox;
using UnityEngine;
using static Diversity.DiversityEnums;

namespace Diversity
{
    public class GooiePuffFisob : Fisob
    {
        public GooiePuffFisob() : base(AbstractObjectType.GooiePuff)
        {
            Icon = new SimpleIcon("Symbol_PuffBall", Color.cyan);
            RegisterUnlock(SandboxUnlockID.GooiePuff, null, 0);
            SandboxPerformanceCost = new SandboxPerformanceCost(0.5f, 0.2f);
        }

        public override AbstractPhysicalObject Parse(World world, EntitySaveData data, SandboxUnlock unlock)
        {
            return new GooiePuffAbstract(world, null, data.Pos, data.ID, 0, 0, null);
        }
    }
}