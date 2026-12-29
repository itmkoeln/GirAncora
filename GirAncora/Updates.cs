using System;
using System.Diagnostics;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using System.Text.Json;
using System.Threading.Tasks;

namespace GirAncora
{
    /// <summary>
    /// Fragt GitHub nach der neuesten Version, nur mit Zustimmung und höchstens einmal täglich.
    /// Geladen und installiert wird erst nach einem Klick im Update-Fenster (siehe Updater).
    /// Gemeldet wird höchstens einmal pro Woche, außer der Release-Text enthält "[wichtig]".
    /// </summary>
    internal static class Updates
    {
        private const string Api = "https://api.github.com/repos/itmkoeln/GirAncora-Releases/releases/latest";
        private const string Page = "https://github.com/itmkoeln/GirAncora-Releases/releases/latest";

        public static Version Installed { get; } = Trim(Assembly.GetExecutingAssembly().GetName().Version);
        /// <summary>Neuere Version, falls bekannt.</summary>
        public static Version Available => LocalState.Current.CheckUpdates == true && Version.TryParse(LocalState.Current.LatestVersion, out Version v) && v > Installed ? v : null;

        /// <summary>Neuerungen aus dem Release-Text in der eigenen Sprache.</summary>
        public static string News { get; private set; } = "";

        private static string ReadNews(string text)
        {
            bool german = L.Culture.TwoLetterISOLanguageName is "de" or "ksh";
            var lines = new System.Collections.Generic.List<string>();
            foreach (string line in text.Replace("\r", "").Split('\n'))
            {
                if (!line.StartsWith("- ", StringComparison.Ordinal)) continue;
                string[] parts = line.Substring(2).Split(new[] { " / " }, StringSplitOptions.None);
                lines.Add("• " + (parts.Length == 2 ? parts[german ? 0 : 1] : line.Substring(2)));
            }
            return string.Join(Environment.NewLine + Environment.NewLine, lines);
        }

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
                    News = ReadNews(text);
                    // Linux und macOS werden getrennt gebaut und können zuerst fertig sein: dann in einer Stunde noch einmal fragen.
                    if (json.RootElement.TryGetProperty("assets", out JsonElement files) && files.ValueKind == JsonValueKind.Array && !files.EnumerateArray().Any(f => f.GetProperty("name").GetString() == "SHA256SUMS.txt"))
                    { LocalState.Current.LastCheck = DateTime.UtcNow.AddHours(-23); LocalState.Current.Save(); return false; }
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
