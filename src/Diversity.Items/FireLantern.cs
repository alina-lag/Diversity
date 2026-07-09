using MoreSlugcats;

namespace Diversity
{
    public class FireLantern : Lantern, IProvideWarmth
    {
        float IProvideWarmth.warmth => RainWorldGame.DefaultHeatSourceWarmth + 1.15f;
        float IProvideWarmth.range => 400f;
        public FireLantern(AbstractPhysicalObject a) : base(a)
        {
        }
    }
}