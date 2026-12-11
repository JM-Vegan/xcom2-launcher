using XCOM2Launcher.Helper;
using System.Collections.Generic;

namespace XCOM2Launcher.Mod
{
    internal static class ModDescriptionCache
    {
        private static readonly Dictionary<string, string> Cache = new Dictionary<string, string>();

        public static string GetCachedModDescription(string modName, string modDescription)
        {
            if (Cache.TryGetValue(modName, out var cachedDescription))
            {
                return cachedDescription;
            }
            else
            {
                cachedDescription = Tools.ConvertUnicodeToRTF(modDescription);
                Cache.Add(modName, cachedDescription);
                return cachedDescription;
            }
        }
    }
}
