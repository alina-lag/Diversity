using Fisobs.Core;
using Fisobs.Items;
using Fisobs.Sandbox;
using UnityEngine;
using static Diversity.DiversityEnums;

namespace Diversity
{
    public class LUTSSwarmerFisob : Fisob
    {
        public LUTSSwarmerFisob() : base(AbstractObjectType.LUTSSwarmer)
        {
            Icon = new SimpleIcon("Symbol_Neuron", Color.green);
            RegisterUnlock(SandboxUnlockID.LUTSSwarmer, null, 0);
            SandboxPerformanceCost = new SandboxPerformanceCost(0.5f, 0.2f);
        }

        public override AbstractPhysicalObject Parse(World world, EntitySaveData data, SandboxUnlock unlock)
        {
            return new LUTSSwarmerAbstract(world, null, data.Pos, data.ID, 0, 0, null);
        }
    }
}