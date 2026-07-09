using System;

internal static class Extras
{
    public static On.RainWorld.hook_OnModsInit WrapInit(Action<RainWorld> loadResources)
    {
        return delegate (On.RainWorld.orig_OnModsInit orig, RainWorld self)
        {
            orig.Invoke(self);
            try
            {
                bool flag = !Extras._initialized;
                if (flag)
                {
                    Extras._initialized = true;
                    loadResources(self);
                }
            }
            catch (Exception)
            {
            }
        };
    }

    private static bool _initialized;
}