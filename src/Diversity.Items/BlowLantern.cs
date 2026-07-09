using MoreSlugcats;

namespace Diversity
{
    public class BlowLantern : Lantern, IProvideWarmth
    {
        float IProvideWarmth.warmth => RainWorldGame.DefaultHeatSourceWarmth * 1.35f;
        float IProvideWarmth.range => 450f;

        public BlowLantern(AbstractPhysicalObject a) : base(a)
        {
        }
    }
}