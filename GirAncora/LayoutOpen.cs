using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Threading;

namespace GirAncora
{
    internal enum OpenKind { File, Folder, Web, Terminal }

    /// <summary>Was ein Fenster eines Layouts zeigen soll: Ordner, Webseiten, Datei oder Terminal mit Profil.</summary>
    internal static class LayoutOpen
    {
        private const string TerminalId = "Microsoft.WindowsTerminal";
        private static readonly string[] Chromium = { "msedge.exe", "chrome.exe", "vivaldi.exe", "brave.exe", "opera.exe", "chromium.exe" };

        private static string FileOf(string target) { return Path.GetFileName(target ?? "").ToLowerInvariant(); }

        public static OpenKind KindOf(string target)
        {
            string file = FileOf(target);
            if (file == "explorer.exe") return OpenKind.Folder;
            if (Chromium.Contains(file) || file == "firefox.exe") return OpenKind.Web;
            if (file == "windowsterminal.exe" || file == "wt.exe" || (target ?? "").Contains(TerminalId, StringComparison.OrdinalIgnoreCase)) return OpenKind.Terminal;
            return OpenKind.File;
        }

        /// <summary>Nur http und https; alles andere könnte für den Browser ein Schalter sein.</summary>
        public static List<string> Addresses(string text)
        {
            return (text ?? "").Split(new[] { ' ', '\r', '\n', '\t', '|' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(a => a.Contains("://") ? a : "https://" + a)
                .Select(a => Uri.TryCreate(a, UriKind.Absolute, out Uri u) && (u.Scheme == Uri.UriSchemeHttp || u.Scheme == Uri.UriSchemeHttps) && u.Host.Length > 0 ? u.AbsoluteUri : null)
                .Where(a => a != null).ToList();
        }

        /// <summary>Anführungszeichen kommen in Windows-Pfaden nicht vor; ein Backslash am Ende würde das schließende aufheben.</summary>
        private static string Quote(string path)
        {
            string p = (path ?? "").Replace("\"", "");
            return "\"" + (p.EndsWith("\\", StringComparison.Ordinal) ? p + "\\" : p) + "\"";
        }

        /// <summary>Eintrag zum Starten; ohne Angabe das Programm selbst.</summary>
        public static DockItem Item(LayoutWindow w)
        {
            string open = Environment.ExpandEnvironmentVariables(w.Open ?? "").Trim();
            switch (KindOf(w.Target))
            {
                case OpenKind.Folder:
                    if (open.Length == 0) break;
                    return new DockItem { Name = w.Name, Target = w.Target, Arguments = Quote(open.StartsWith("::", StringComparison.Ordinal) ? "shell:" + open : open) };
                case OpenKind.Web:
                    List<string> pages = Addresses(open);
                    if (pages.Count == 0) break;
                    string first = FileOf(w.Target) == "firefox.exe" ? "-new-window " : "--new-window ";
                    string rest = FileOf(w.Target) == "firefox.exe" ? string.Concat(pages.Skip(1).Select(p => " -new-tab \"" + p + "\"")) : string.Concat(pages.Skip(1).Select(p => " \"" + p + "\""));
                    return new DockItem { Name = w.Name, Target = w.Target, Arguments = Escape(first + "\"" + pages[0] + "\"" + rest) };
                case OpenKind.Terminal:
                    if (open.Length == 0 && string.IsNullOrEmpty(w.Profile)) break;
                    string args = "-w new nt"; // ein Semikolon trennt bei wt Befehle
                    if (!string.IsNullOrEmpty(w.Profile)) args += " -p " + Quote(w.Profile).Replace(";", "\\;");
                    if (open.Length > 0) args += " -d " + Quote(open).Replace(";", "\\;");
                    return new DockItem { Name = w.Name, Target = "wt.exe", Arguments = args };
                default:
                    if (open.Length == 0) break;
                    return new DockItem { Name = w.Name, Target = w.Open.Trim() };
            }
            return new DockItem { Name = w.Name, Target = w.Target };
        }

        /// <summary>Der Starter löst Umgebungsvariablen auf; ein echtes Prozentzeichen in einer Adresse darf dabei nicht verschwinden.</summary>
        private static string Escape(string args) { return Environment.ExpandEnvironmentVariables(args) == args ? args : args.Replace("%", "%25"); }

        /// <summary>true/false, wenn sich erkennen lässt, ob ein offenes Fenster das Gesuchte zeigt; null, wenn nicht (Browser, Terminal).</summary>
        public static bool? Shows(LayoutWindow w, IntPtr window, Dictionary<IntPtr, string> folders)
        {
            string open = Environment.ExpandEnvironmentVariables(w.Open ?? "").Trim();
            if (open.Length == 0) return null;
            switch (KindOf(w.Target))
            {
                case OpenKind.Folder: return folders.TryGetValue(window, out string at) && Same(at, open);
                case OpenKind.File: return AppWindows.TitleOf(window).Contains(Path.GetFileNameWithoutExtension(open), StringComparison.CurrentCultureIgnoreCase);
                default: return null;
            }
        }

        private static bool Same(string a, string b) { return string.Equals(a.TrimEnd('\\'), b.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase); }

        /// <summary>Ordner der offenen Explorer-Fenster; bei mehreren Registerkarten zählt die sichtbare. Braucht einen STA-Thread.</summary>
        public static Dictionary<IntPtr, string> Folders()
        {
            var result = new Dictionary<IntPtr, string>();
            try
            {
                object shell = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application", true));
                object windows = IconLoader.ComGet(shell, "Windows", BindingFlags.InvokeMethod);
                int count = Convert.ToInt32(IconLoader.ComGet(windows, "Count"));
                for (int i = 0; i < count; i++)
                {
                    try
                    {
                        object window = IconLoader.ComGet(windows, "Item", BindingFlags.InvokeMethod, i);
                        if (window == null) continue;
                        var handle = new IntPtr(Convert.ToInt64(IconLoader.ComGet(window, "HWND")));
                        object self = IconLoader.ComGet(IconLoader.ComGet(IconLoader.ComGet(window, "Document"), "Folder"), "Self");
                        string path = IconLoader.ComGet(self, "Path") as string, name = IconLoader.ComGet(self, "Name") as string ?? "";
                        if (string.IsNullOrEmpty(path)) continue;
                        if (!result.ContainsKey(handle) || name.Length > 0 && AppWindows.TitleOf(handle).StartsWith(name, StringComparison.CurrentCultureIgnoreCase)) result[handle] = path;
                    }
                    catch (Exception ex) when (ex is TargetInvocationException || ex is COMException || ex is MissingMethodException || ex is InvalidCastException || ex is NullReferenceException) { } // Fenster schließt gerade oder ist kein Ordner
                }
            }
            catch (Exception ex) when (ex is TargetInvocationException || ex is COMException || ex is MissingMethodException || ex is TypeLoadException) { }
            return result;
        }

        /// <summary>Profile aus den Einstellungen von Windows Terminal; leer, wenn es keine gibt.</summary>
        public static List<string> Profiles()
        {
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            foreach (string file in new[] { @"Packages\Microsoft.WindowsTerminal_8wekyb3d8bbwe\LocalState\settings.json", @"Microsoft\Windows Terminal\settings.json" }.Select(f => Path.Combine(local, f)))
                try
                {
                    if (!File.Exists(file)) continue;
                    using (JsonDocument json = JsonDocument.Parse(File.ReadAllText(file), new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true }))
                    {
                        JsonElement p = json.RootElement.GetProperty("profiles");
                        if (p.ValueKind == JsonValueKind.Object) p = p.GetProperty("list");
                        return p.EnumerateArray().Where(e => !(e.TryGetProperty("hidden", out JsonElement h) && h.ValueKind == JsonValueKind.True))
                            .Select(e => e.TryGetProperty("name", out JsonElement n) ? n.GetString() : null).Where(n => !string.IsNullOrEmpty(n)).Distinct().ToList();
                    }
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is JsonException || ex is KeyNotFoundException || ex is InvalidOperationException) { }
            return new List<string>();
        }

        /// <summary>Startet und wartet auf das neue Fenster. Nacheinander, damit zwei gleiche Programme ihre Plätze nicht vertauschen.</summary>
        public static bool StartAndPlace(LayoutWindow w)
        {
            var before = new HashSet<IntPtr>(AppWindows.All().Select(a => a.Handle));
            bool ok = true;
            Launcher.Run(Item(w), false, e => ok = false);
            if (!ok) return false;
            var clock = System.Diagnostics.Stopwatch.StartNew();
            while (clock.ElapsedMilliseconds < 15000)
            {
                Thread.Sleep(150);
                IntPtr window = AppWindows.All().Select(a => a.Handle).FirstOrDefault(h => !before.Contains(h) && (Native.GetWindowLong(h, -16) & 0x40000) != 0
                    && (clock.ElapsedMilliseconds > 8000 || string.Equals(AppWindows.ItemOf(h)?.Target, w.Target, StringComparison.OrdinalIgnoreCase)));
                if (window == IntPtr.Zero) continue;
                WindowPlacer.Apply(window, w.Place);
                Thread.Sleep(600); // manche Programme stellen danach noch ihre eigene letzte Größe her
                WindowPlace now = WindowPlacer.Read(window);
                if (now != null && (!now.SameArea(w.Place) || now.Monitor != w.Place.Monitor)) WindowPlacer.Apply(window, w.Place);
                return true;
            }
            return true; // gestartet ist es, nur kein eigenes neues Fenster (etwa als Registerkarte)
        }
    }
}
