using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace XCOM2Launcher.Mod
{
    public static class ModInfoCache
    {
        private static readonly log4net.ILog Log = log4net.LogManager.GetLogger(nameof(ModInfoCache));
        internal static readonly ConcurrentDictionary<long, string> ChangeLogCache = new ConcurrentDictionary<long, string>();
        internal static readonly Dictionary<long, string> DescriptonCache = new Dictionary<long, string>();
        internal static readonly Dictionary<long, string> ReadmeCache = new Dictionary<long, string>();

        private static readonly Regex Regexp = new Regex(
            @"<div class=""changelog headline"">\s*(.*?)\s*</div>" +
            @"(?:(?!<div class=""detailBox).)*?" +
            @"<p id=""[0-9]+"">(.*?)</p>",
            RegexOptions.Singleline | RegexOptions.Compiled);

        public static async Task<(string, bool)> GetChangeLogAsync(long workshopID)
        {
            string changelog;

            try
            {
                using (var client = new WebClient())
                {
                    client.Encoding = Encoding.UTF8; // Ensuring proper encoding for special characters
                    changelog = await client.DownloadStringTaskAsync("https://steamcommunity.com/sharedfiles/filedetails/changelog/" + workshopID);
                }
            }
            catch (WebException ex)
            {
                Log.Warn($"Error loading changelog for Workshop Id: {workshopID}", ex);
                return ("An error occurred while loading the changelog.", false);
            }

            var output = new StringBuilder();
            foreach (Match m in Regexp.Matches(changelog))
            {
                var desc = m.Groups[2].Value;
                if (string.IsNullOrWhiteSpace(desc))
                    desc = "No description.";

                output.AppendLine("<h3>" + m.Groups[1].Value.Trim() + "</h3>");
                output.AppendLine(desc);
                output.AppendLine();
            }
                    
            changelog = output.ToString();
            changelog = WebUtility.HtmlDecode(changelog);
                    
            return (changelog, true);
        }
    }
}