using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Xml.Serialization;

namespace GirAncora
{
    // ---------------------------------------------------------------------- Meistbenutzt

    /// <summary>Wie oft ein Programm über GirAncora gestartet wurde. Bleibt auf diesem PC.</summary>
    public class ItemUse
    {
        public DockItem Item { get; set; }
        [XmlAttribute] public double Score { get; set; }
        [XmlAttribute] public DateTime Last { get; set; }
    }

    internal static class MostUsed
    {
        public const string Action = "MostUsed";
        private const int Shown = 12, Keep = 60;
        /// <summary>Gezählt wird nur, solange das Symbol in einem Dock liegt. Gesetzt von TrayApp.</summary>
        public static Func<bool> Wanted = () => false;

        private static List<ItemUse> List => LocalState.Current.ItemUses;
        private static string KeyOf(DockItem i) { return (i.ExpandedTarget + "|" + i.Arguments).ToLowerInvariant(); }
        /// <summary>Nach einem Monat zählt ein Start nur noch halb.</summary>
        private static double Now(ItemUse u) { return u.Score * Math.Pow(0.5, Math.Max(0, (DateTime.UtcNow - u.Last).TotalDays) / 30); }

        public static void Count(DockItem item)
        {
            if (item.Kind != ItemKind.Shortcut || item.OpenWith != null || item.ForceNew || string.IsNullOrWhiteSpace(item.Target) || !Features.On(Features.Rings) || !Wanted()) return;
            string key = KeyOf(item);
            ItemUse u = List.Find(x => x.Item != null && KeyOf(x.Item) == key);
            if (u == null) List.Add(u = new ItemUse { Last = DateTime.UtcNow });
            u.Score = Now(u) + 1;
            u.Last = DateTime.UtcNow;
            u.Item = item.Copy();
            u.Item.Children = new List<DockItem>(); u.Item.Rules = null; u.Item.Uid = null; u.Item.Note = null;
            while (List.Count > Keep) List.Remove(List.OrderBy(Now).First());
            LocalState.Current.Save();
        }

        public static List<DockItem> Items() { return List.Where(u => u.Item != null).OrderByDescending(Now).Take(Shown).Select(u => u.Item.Copy()).ToList(); }
        public static void Forget(DockItem item) { string key = KeyOf(item); List.RemoveAll(u => u.Item == null || KeyOf(u.Item) == key); LocalState.Current.Save(); }
        public static void Clear() { List.Clear(); LocalState.Current.Save(); }
    }

    // ---------------------------------------------------------------------- Projektordner

    internal static class Projects
    {
        public const string Action = "Projects";
        private const int Most = 24;

        public static List<string> Folders => LocalState.Current.ProjectFolders;

        /// <summary>Unterordner aller gewählten Ordner, zuletzt bearbeitete zuerst.</summary>
        public static List<DockItem> Read(IReadOnlyList<string> folders)
        {
            var found = new List<(string Path, DateTime When)>();
            foreach (string folder in folders)
                try
                {
                    foreach (DirectoryInfo d in new DirectoryInfo(Environment.ExpandEnvironmentVariables(folder)).EnumerateDirectories())
                        if ((d.Attributes & (FileAttributes.Hidden | FileAttributes.System)) == 0 && !d.Name.StartsWith(".", StringComparison.Ordinal)) found.Add((d.FullName, Changed(d)));
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException) { } // Ordner gerade nicht erreichbar
            return found.OrderByDescending(f => f.When).Take(Most).Select(f => new DockItem { Kind = ItemKind.WindowList, Name = Path.GetFileName(f.Path), Target = f.Path, Data = Action }).ToList();
        }

        /// <summary>Ein Commit oder ein Wechsel des Zweigs ändert nur Dateien in .git, nicht das Datum des Ordners.</summary>
        private static DateTime Changed(DirectoryInfo d)
        {
            DateTime when = d.LastWriteTimeUtc;
            foreach (string file in new[] { @".git\index", @".git\logs\HEAD" })
            {
                DateTime t = File.GetLastWriteTimeUtc(Path.Combine(d.FullName, file)); // fehlt die Datei: Jahr 1601
                if (t > when) when = t;
            }
            return when;
        }

        /// <summary>Womit sich ein Projekt öffnen lässt: Explorer, Terminal, vorhandene Editoren, Projektmappen und die Seite des Repositorys.</summary>
        public static List<DockItem> Ways(string path)
        {
            var ways = new List<DockItem> { new DockItem { Name = "Explorer", Target = path, ForceNew = true } };
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), programs = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            string wt = Path.Combine(local, @"Microsoft\WindowsApps\wt.exe"), shell = Path.Combine(Environment.SystemDirectory, @"WindowsPowerShell\v1.0\powershell.exe");
            string quoted = "\"" + path.TrimEnd('\\') + "\"";
            ways.Add(Exists(wt) ? new DockItem { Name = "Terminal", Target = wt, Arguments = "-d " + quoted, IconPath = shell + ",0", ForceNew = true } : new DockItem { Name = "PowerShell", Target = shell, WorkingDirectory = path, ForceNew = true });
            foreach ((string name, string exe) in new[] { ("VS Code", @"Microsoft VS Code\Code.exe"), ("VSCodium", @"VSCodium\VSCodium.exe"), ("Cursor", @"cursor\Cursor.exe"), ("Antigravity", @"Antigravity\Antigravity.exe"), ("Windsurf", @"Windsurf\Windsurf.exe") })
            {
                string file = new[] { Path.Combine(local, "Programs", exe), Path.Combine(programs, exe) }.FirstOrDefault(File.Exists);
                if (file != null) ways.Add(new DockItem { Name = name, Target = file, Arguments = quoted, ForceNew = true });
            }
            try
            {
                string[] kinds = { ".sln", ".slnx", ".code-workspace" };
                foreach (string f in Directory.EnumerateFiles(path).Where(f => kinds.Contains(Path.GetExtension(f).ToLowerInvariant())).OrderBy(f => f).Take(4)) ways.Add(new DockItem { Name = Path.GetFileName(f), Target = f, ForceNew = true });
                string config = Path.Combine(path, @".git\config");
                if (File.Exists(config) && WebOf(File.ReadAllLines(config)) is string web) ways.Add(new DockItem { Name = new Uri(web).Host, Target = web, ForceNew = true });
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { }
            return ways;
        }

        /// <summary>wt.exe ist ein Verweis, den File.Exists nicht immer sieht.</summary>
        private static bool Exists(string file)
        {
            try { return File.Exists(file) || Directory.Exists(Path.GetDirectoryName(file)) && Directory.EnumerateFiles(Path.GetDirectoryName(file), Path.GetFileName(file)).Any(); }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { return false; }
        }

        /// <summary>Webadresse von "origin". Anmeldedaten in der Adresse bleiben draußen.</summary>
        internal static string WebOf(string[] config)
        {
            bool origin = false;
            foreach (string line in config.Select(l => l.Trim()))
            {
                if (line.StartsWith("[", StringComparison.Ordinal)) { origin = line.Replace(" ", "") == "[remote\"origin\"]"; continue; }
                if (!origin || !line.StartsWith("url", StringComparison.Ordinal) || line.IndexOf('=') < 0) continue;
                string url = line.Substring(line.IndexOf('=') + 1).Trim();
                if (!url.Contains("://") && url.IndexOf(':') is int at && at > 1 && url.IndexOf('@') is int user && user < at) url = "ssh://" + url.Substring(0, at) + "/" + url.Substring(at + 1);
                if (!Uri.TryCreate(url, UriKind.Absolute, out Uri u) || u.Host.Length == 0 || u.Scheme != "https" && u.Scheme != "http" && u.Scheme != "ssh") return null;
                string path = u.AbsolutePath.TrimEnd('/');
                if (path.EndsWith(".git", StringComparison.OrdinalIgnoreCase)) path = path.Substring(0, path.Length - 4);
                return (u.Scheme == "http" ? "http://" : "https://") + u.Host + (u.Scheme != "ssh" && !u.IsDefaultPort ? ":" + u.Port : "") + path;
            }
            return null;
        }
    }

    // ---------------------------------------------------------------------- Lesezeichen

    /// <summary>Lesezeichen der installierten Browser. Es wird nur gelesen, nichts verändert und nichts übertragen.</summary>
    internal static class Bookmarks
    {
        public const string Action = "Bookmarks";
        private const int Most = 48; // je Ordner

        /// <summary>Ein Profil eines Browsers.</summary>
        internal sealed class Source { public string Browser, Profile, File, Exe; public bool Firefox; public string Key => Browser + "|" + Profile; public string Name; }

        /// <summary>all: auch Profile ohne Lesezeichen und Browser, die noch nie liefen.</summary>
        public static List<Source> Sources(bool every = false)
        {
            var all = new List<Source>();
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            foreach ((string name, string data, string exe) in new[] { ("Edge", @"Microsoft\Edge", "msedge.exe"), ("Chrome", @"Google\Chrome", "chrome.exe"), ("Vivaldi", "Vivaldi", "vivaldi.exe"), ("Brave", @"BraveSoftware\Brave-Browser", "brave.exe") })
            {
                string root = Path.Combine(local, data, "User Data");
                Dictionary<string, string> names = ProfileNames(Path.Combine(root, "Local State"));
                foreach (string dir in Safe(() => Directory.GetDirectories(root)).Where(d => File.Exists(Path.Combine(d, "Bookmarks")) || every && File.Exists(Path.Combine(d, "Preferences")) && Path.GetFileName(d) is string p && (p == "Default" || p.StartsWith("Profile ", StringComparison.Ordinal))))
                {
                    string profile = Path.GetFileName(dir);
                    all.Add(new Source { Browser = name, Profile = profile, File = Path.Combine(dir, "Bookmarks"), Exe = Program(exe), Name = names.TryGetValue(profile, out string shown) ? shown : profile });
                }
            }
            foreach (string dir in Safe(() => Directory.GetDirectories(Path.Combine(roaming, @"Mozilla\Firefox\Profiles"))).Where(d => File.Exists(Path.Combine(d, "places.sqlite"))))
            {
                string profile = Path.GetFileName(dir);
                all.Add(new Source { Browser = "Firefox", Profile = profile, File = Path.Combine(dir, "places.sqlite"), Exe = Program("firefox.exe"), Firefox = true, Name = profile.Contains('.') ? profile.Substring(profile.IndexOf('.') + 1) : profile });
            }
            if (every)
                foreach ((string name, string exe) in new[] { ("Edge", "msedge.exe"), ("Chrome", "chrome.exe"), ("Vivaldi", "vivaldi.exe"), ("Brave", "brave.exe"), ("Firefox", "firefox.exe") })
                    if (!all.Any(s => s.Browser == name) && Program(exe) is string path) all.Add(new Source { Browser = name, Profile = "", Exe = path, Firefox = name == "Firefox", Name = name });
            foreach (IGrouping<string, Source> g in all.GroupBy(s => s.Browser)) foreach (Source s in g) s.Name = g.Count() == 1 ? s.Browser : s.Browser + " · " + s.Name;
            return all;
        }

        public static bool Hidden(Source s) { return LocalState.Current.BookmarksOff.Contains(s.Key); }
        public static void Hide(Source s, bool hide)
        {
            LocalState.Current.BookmarksOff.RemoveAll(k => k == s.Key);
            if (hide) LocalState.Current.BookmarksOff.Add(s.Key);
            LocalState.Current.Save();
        }

        /// <summary>Alles auf einmal lesen: Ein Browser mit einem Profil zeigt seine Lesezeichen gleich, mehrere stehen als Ordner nebeneinander.</summary>
        public static List<DockItem> Read(out bool failed)
        {
            failed = false;
            var rings = new List<DockItem>();
            foreach (Source s in Sources().Where(s => !Hidden(s)))
            {
                List<DockItem> items;
                try { items = s.Firefox ? FromFirefox(s.File) : FromChromium(File.ReadAllText(s.File)); }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is JsonException || ex is InvalidOperationException || ex is DllNotFoundException || ex is EntryPointNotFoundException) { ErrorLog.Write(ex); failed = true; continue; }
                if (items.Count > 0) rings.Add(new DockItem { Kind = ItemKind.WindowList, Name = s.Name, IconPath = s.Exe == null ? null : s.Exe + ",0", Children = items });
            }
            return rings.Count == 1 ? rings[0].Children : rings;
        }

        private static DockItem Link(string name, string url)
        {
            if (!Uri.TryCreate(url, UriKind.Absolute, out Uri u) || u.Scheme != "http" && u.Scheme != "https") return null; // keine Skripte, keine internen Seiten
            return new DockItem { Name = string.IsNullOrWhiteSpace(name) ? u.Host : name.Trim(), Target = u.AbsoluteUri, ForceNew = true };
        }

        private static DockItem Folder(string name, List<DockItem> items) { return new DockItem { Kind = ItemKind.WindowList, Name = string.IsNullOrWhiteSpace(name) ? L.T("Bookmarks") : name.Trim(), Children = items }; }

        /// <summary>Die Lesezeichenleiste direkt, alles andere als Ordner dahinter.</summary>
        private static List<DockItem> Arrange(List<DockItem> bar, List<DockItem> rest)
        {
            if (bar.Count == 0) return rest;
            var all = bar.Take(Most - 1).ToList();
            if (bar.Count > Most - 1) rest = bar.Skip(Most - 1).Concat(rest).ToList();
            if (rest.Count > 0) all.Add(Folder(L.T("BookmarksOther"), rest.Take(Most).ToList()));
            return all;
        }

        internal static List<DockItem> FromChromium(string json)
        {
            using (JsonDocument doc = JsonDocument.Parse(json, new JsonDocumentOptions { MaxDepth = 256 }))
            {
                if (!doc.RootElement.TryGetProperty("roots", out JsonElement roots)) return new List<DockItem>();
                List<DockItem> Of(string root) => roots.TryGetProperty(root, out JsonElement r) && r.ValueKind == JsonValueKind.Object ? Children(r, 0) : new List<DockItem>();
                return Arrange(Of("bookmark_bar"), Of("other").Concat(Of("synced")).ToList());
            }
        }

        private static List<DockItem> Children(JsonElement folder, int depth)
        {
            var items = new List<DockItem>();
            if (depth > 12 || !folder.TryGetProperty("children", out JsonElement children) || children.ValueKind != JsonValueKind.Array) return items;
            foreach (JsonElement c in children.EnumerateArray())
            {
                string Text(string name) => c.TryGetProperty(name, out JsonElement v) && v.ValueKind == JsonValueKind.String ? v.GetString() : "";
                if (Text("type") == "url") { if (Link(Text("name"), Text("url")) is DockItem link) items.Add(link); }
                else if (Children(c, depth + 1) is List<DockItem> inner && inner.Count > 0) items.Add(Folder(Text("name"), inner.Take(Most).ToList()));
            }
            return items;
        }

        // Firefox speichert in SQLite. Windows bringt den Leser selbst mit (winsqlite3.dll). "immutable" liest an der Sperre des laufenden Firefox
        // vorbei und schreibt garantiert nichts; ganz frische Lesezeichen erscheinen dadurch manchmal erst später.
        internal static List<DockItem> FromFirefox(string file)
        {
            string uri = "file:///" + Uri.EscapeDataString(file.Replace('\\', '/')).Replace("%2F", "/").Replace("%3A", ":") + "?mode=ro&immutable=1";
            IntPtr db = IntPtr.Zero, q = IntPtr.Zero;
            var rows = new List<(long Id, long Parent, int Type, string Title, string Url, string Guid)>();
            try
            {
                if (sqlite3_open_v2(Z(uri), out db, 0x1 | 0x40, IntPtr.Zero) != 0) throw new IOException("places.sqlite");
                if (sqlite3_prepare_v2(db, Z("SELECT b.id, b.parent, b.type, b.title, p.url, b.guid FROM moz_bookmarks b LEFT JOIN moz_places p ON p.id = b.fk ORDER BY b.parent, b.position LIMIT 20000"), -1, out q, IntPtr.Zero) != 0) throw new IOException("moz_bookmarks");
                while (sqlite3_step(q) == 100) rows.Add((sqlite3_column_int64(q, 0), sqlite3_column_int64(q, 1), (int)sqlite3_column_int64(q, 2), S(q, 3), S(q, 4), S(q, 5)));
            }
            finally { if (q != IntPtr.Zero) sqlite3_finalize(q); if (db != IntPtr.Zero) sqlite3_close(db); }
            ILookup<long, (long Id, long Parent, int Type, string Title, string Url, string Guid)> by = rows.ToLookup(r => r.Parent);
            List<DockItem> Of(long folder, int depth)
            {
                var items = new List<DockItem>();
                if (depth > 12) return items;
                foreach (var r in by[folder])
                    if (r.Type == 1) { if (Link(r.Title, r.Url) is DockItem link) items.Add(link); }
                    else if (r.Type == 2 && Of(r.Id, depth + 1) is List<DockItem> inner && inner.Count > 0) items.Add(Folder(r.Title, inner.Take(Most).ToList()));
                return items;
            }
            List<DockItem> Root(string guid) => rows.Where(r => r.Guid == guid).SelectMany(r => Of(r.Id, 0)).ToList();
            return Arrange(Root("toolbar_____"), Root("menu________").Concat(Root("unfiled_____")).Concat(Root("mobile______")).ToList());
        }

        private static byte[] Z(string text) { return Encoding.UTF8.GetBytes(text + "\0"); }
        private static string S(IntPtr q, int column) { return Marshal.PtrToStringUTF8(sqlite3_column_text(q, column)) ?? ""; }
        private static T[] Safe<T>(Func<T[]> read) { try { return read(); } catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { return new T[0]; } }

        private static Dictionary<string, string> ProfileNames(string file)
        {
            var names = new Dictionary<string, string>();
            try
            {
                using (JsonDocument doc = JsonDocument.Parse(File.ReadAllText(file)))
                    if (doc.RootElement.TryGetProperty("profile", out JsonElement p) && p.TryGetProperty("info_cache", out JsonElement all) && all.ValueKind == JsonValueKind.Object)
                        foreach (JsonProperty one in all.EnumerateObject()) if (one.Value.TryGetProperty("name", out JsonElement n) && n.ValueKind == JsonValueKind.String) names[one.Name] = n.GetString();
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is JsonException || ex is InvalidOperationException) { } // dann eben der Ordnername
            return names;
        }

        private static string Program(string exe)
        {
            foreach (Microsoft.Win32.RegistryKey root in new[] { Microsoft.Win32.Registry.CurrentUser, Microsoft.Win32.Registry.LocalMachine })
                using (Microsoft.Win32.RegistryKey key = root.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\App Paths\" + exe))
                    if (key?.GetValue(null) is string path && File.Exists(path.Trim('"'))) return path.Trim('"');
            return null;
        }

        [DllImport("winsqlite3.dll")] private static extern int sqlite3_open_v2(byte[] file, out IntPtr db, int flags, IntPtr vfs);
        [DllImport("winsqlite3.dll")] private static extern int sqlite3_prepare_v2(IntPtr db, byte[] sql, int length, out IntPtr query, IntPtr tail);
        [DllImport("winsqlite3.dll")] private static extern int sqlite3_step(IntPtr query);
        [DllImport("winsqlite3.dll")] private static extern long sqlite3_column_int64(IntPtr query, int column);
        [DllImport("winsqlite3.dll")] private static extern IntPtr sqlite3_column_text(IntPtr query, int column);
        [DllImport("winsqlite3.dll")] private static extern int sqlite3_finalize(IntPtr query);
        [DllImport("winsqlite3.dll")] private static extern int sqlite3_close(IntPtr db);
    }
}
