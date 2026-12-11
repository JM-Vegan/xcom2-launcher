using System.Collections.Generic;
using System.Text.RegularExpressions;
using XCOM2Launcher.Helper;

namespace XCOM2Launcher.Mod
{
    internal static class ModDescriptionCache
    {
        private static readonly Dictionary<long, string> Cache = new Dictionary<long, string>();

        public static string GetDescription(ModEntry mod, bool cleanBbCode)
        {
            if (Cache.TryGetValue(mod.WorkshopID, out var dsc))
            {
                return dsc;
            }
            else
            {
            
                if (!string.IsNullOrEmpty(mod.Description))
                    dsc = mod.Description;
                else
                    dsc = new ModInfo(mod.GetModInfoFile()).Description;

                if (cleanBbCode)
                {
                    dsc = TextConverters.GetRtfEscapedString(dsc);
                    var regexp = new Regex(@"(?<!\\\\)\[(/?)(.*?)(?<!\\\\)\]");
                    dsc = regexp.Replace(dsc, TextConverters.RTFEvaluator);
                    var replaceLinebreaks = new Regex(@"(?:\r\n|\r|\n)");
                    dsc = replaceLinebreaks.Replace(dsc, @"\line ");
                    dsc = TextConverters.ConvertUnicodeToRTF(dsc);
                }

                Cache.Add(mod.WorkshopID, dsc);
                return dsc;
            }
        }
    }
}
