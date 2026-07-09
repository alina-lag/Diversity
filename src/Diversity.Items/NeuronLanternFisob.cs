using Fisobs.Core;
using Fisobs.Items;
using Fisobs.Sandbox;
using UnityEngine;
using static Diversity.DiversityEnums;

namespace Diversity
{
    public class NeuronLanternFisob : Fisob
    {
        public NeuronLanternFisob() : base(AbstractObjectType.NeuronLantern)
        {
            Icon = new SimpleIcon("Symbol_Lantern", Color.grey);
            RegisterUnlock(SandboxUnlockID.NeuronLantern, null, 0);
            SandboxPerformanceCost = new SandboxPerformanceCost(0.5f, 0.2f);
        }

        public override AbstractPhysicalObject Parse(World world, EntitySaveData data, SandboxUnlock unlock)
        {
            return new NeuronLanternAbstract(world, null, data.Pos, data.ID, 0, 0, null);
        }
    }
}