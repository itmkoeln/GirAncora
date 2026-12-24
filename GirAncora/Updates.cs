using System;
using System.Diagnostics;
using System.Net.Http;
using System.Reflection;
using System.Text.Json;
using System.Threading.Tasks;

namespace GirAncora
{
    /// <summary>
    /// Fragt GitHub nach der neuesten Version, nur mit Zustimmung und höchstens einmal täglich.
    /// Es wird nichts heruntergeladen oder installiert: Der Hinweis öffnet die Release-Seite.
    /// Gemeldet wird höchstens einmal pro Woche, außer der Release-Text enthält "[wichtig]".
    /// </summary>
    internal static class Updates
    {
        private const string Api = "https://api.github.com/repos/itmkoeln/GirAncora-Releases/releases/latest";
        private const string Page = "https://github.com/itmkoeln/GirAncora-Releases/releases/latest";

        public static Version Installed { get; } = Trim(Assembly.GetExecutingAssembly().GetName().Version);
        /// <summary>Neuere Version, falls bekannt.</summary>
        public static Version Available => LocalState.Current.CheckUpdates == true && Version.TryParse(LocalState.Current.LatestVersion, out Version v) && v > Installed ? v : null;

        public static void OpenPage() { using (Process.Start(new ProcessStartInfo(Page) { UseShellExecute = true })) { } }

        /// <summary>Tägliche Prüfung; liefert die Version, wenn jetzt ein Hinweis fällig ist.</summary>
        public static async Task<Version> CheckIfDue()
        {
            LocalState local = LocalState.Current;
            if (local.CheckUpdates != true || DateTime.UtcNow - local.LastCheck < TimeSpan.FromDays(1)) return null;
            local.LastCheck = DateTime.UtcNow; // auch bei Fehlern: nicht ständig neu versuchen
            local.Save();
            bool important;
            try { important = await Fetch(); }
            catch (Exception ex) when (IsNetworkError(ex)) { return null; }
            Version version = Available;
            if (version == null || local.NotifiedVersion == version.ToString()) return null;
            if (!important && DateTime.UtcNow - local.LastNotice < TimeSpan.FromDays(7)) return null;
            local.NotifiedVersion = version.ToString();
            local.LastNotice = DateTime.UtcNow;
            local.Save();
            return version;
        }

        public static bool IsNetworkError(Exception ex) { return ex is HttpRequestException || ex is TaskCanceledException || ex is JsonException || ex is InvalidOperationException || ex is System.Collections.Generic.KeyNotFoundException; }

        /// <summary>Liest die neueste Version; true = als wichtig markiert.</summary>
        public static async Task<bool> Fetch()
        {
            using (var client = new HttpClient { Timeout = TimeSpan.FromSeconds(15) })
            {
                client.DefaultRequestHeaders.UserAgent.ParseAdd("GirAncora/" + Installed); // GitHub verlangt eine Kennung
                using (JsonDocument json = JsonDocument.Parse(await client.GetStringAsync(Api)))
                {
                    string tag = json.RootElement.GetProperty("tag_name").GetString() ?? "";
                    string text = json.RootElement.TryGetProperty("body", out JsonElement body) ? body.GetString() ?? "" : "";
                    if (Version.TryParse(tag.TrimStart('v'), out Version latest))
                    {
                        LocalState.Current.LatestVersion = Trim(latest).ToString();
                        LocalState.Current.Save();
                    }
                    return text.IndexOf("[wichtig]", StringComparison.OrdinalIgnoreCase) >= 0;
                }
            }
        }

        private static Version Trim(Version v) { return new Version(v.Major, v.Minor, Math.Max(0, v.Build)); }
    }
}
