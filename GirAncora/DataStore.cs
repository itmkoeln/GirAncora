using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using System.Xml.Serialization;

namespace GirAncora
{
    internal enum SaveResult { Saved, Offline, Conflict }

    /// <summary>
    /// Lädt und speichert das Dock. Der Datenordner darf auf mehreren PCs derselbe sein (OneDrive,
    /// Netzlaufwerk): Vor jedem Schreiben wird geprüft, ob dort inzwischen etwas anderes steht.
    /// Pfade in den Datenordner stehen als %GIRANCORA%\... in der Datei und gelten so auf jedem PC.
    /// </summary>
    internal static class ConfigStore
    {
        private const string Token = "%GIRANCORA%";
        private static readonly object Gate = new object();
        private static string _known = "";       // Prüfsumme des zuletzt gelesenen oder geschriebenen Stands
        private static DateTime _seenTime;       // für die schnelle Prüfung ohne Lesen

        public static string DataDir { get; private set; }
        public static bool Offline { get; private set; }
        public static string LinksDir => Path.Combine(DataDir, "Links");
        public static string IconsDir => Path.Combine(DataDir, "Icons");
        private static string ConfigFile => Path.Combine(DataDir, "GirAncora.xml");
        private static string BackupFile => ConfigFile + ".bak";
        private static string CacheFile => Path.Combine(LocalState.Folder, "Cache.xml");

        public static string DefaultDir => Profiles.DataFolder;

        static ConfigStore() { SetDataDir(Policy.Current.FixedDataFolder ?? (!LocalState.Portable && !string.IsNullOrEmpty(LocalState.Current.DataFolder) && !Policy.Current.IsOff(Policy.DataFolder) ? LocalState.Current.DataFolder : DefaultDir)); }

        private static void SetDataDir(string folder)
        {
            DataDir = Path.GetFullPath(folder).TrimEnd(Path.DirectorySeparatorChar);
            Environment.SetEnvironmentVariable("GIRANCORA", DataDir);
        }

        // ------------------------------------------------------------------ Laden

        /// <summary>Dock für den ersten Start oder ein leeres Profil: Vorgabe der Firma, sonst schlank; den Rest zeigt die Tour nach Themen.</summary>
        internal static DockConfig Fresh()
        {
            var fresh = new DockConfig();
            if (Policy.Current.StartDock != null) fresh.Root.Children = Policy.Current.StartDock.Copy().Children;
            else { DefaultItems.Fill(fresh.Root); foreach (string f in Features.Optional) Features.Set(fresh.Settings, f, false); }
            return fresh;
        }

        public static DockConfig Load(out bool firstRun, out string warning)
        {
            warning = null;
            firstRun = false;
            bool custom = DataDir != Path.GetFullPath(DefaultDir);
            bool missing = custom && !File.Exists(ConfigFile), unsaved = LocalState.Current.Unsaved;
            if ((missing || unsaved) && File.Exists(CacheFile))
            {
                // Eigene Änderungen sind noch nicht im Datenordner: weiterverwenden, Synchronize trägt sie nach oder fragt.
                // Laufwerk fehlt oder OneDrive hat noch nicht geladen: nichts anlegen, mit dem letzten Stand arbeiten.
                DockConfig cached = TryRead(CacheFile);
                if (cached != null)
                {
                    Offline = true;
                    _known = LocalState.Current.KnownHash ?? "";
                    if (missing) warning = L.T("DataOffline", DataDir);
                    return cached;
                }
            }

            Directory.CreateDirectory(LinksDir);
            if (!custom && Profiles.Current.Id.Length == 0) ImportKreisDock();
            firstRun = !File.Exists(ConfigFile) && !File.Exists(BackupFile);
            if (firstRun)
            {
                return Fresh();
            }

            DockConfig config = ReadCurrent();
            // Virenscanner oder OneDrive halten die Datei beim Anmelden manchmal kurz fest: Das ist kein Schaden, nur warten.
            for (int attempt = 0; config == null && attempt < 10 && File.Exists(ConfigFile) && HashOf(ConfigFile).Length == 0; attempt++) { Thread.Sleep(300); config = ReadCurrent(); }
            if (config != null) return config;

            // Beschädigte Datei nie überschreiben, sondern beiseitelegen.
            if (File.Exists(ConfigFile))
            {
                TryCopy(ConfigFile, ConfigFile + ".defekt");
                _known = HashOf(ConfigFile);
            }
            config = TryRead(BackupFile);
            warning = config != null ? L.T("ConfigFromBackup") : L.T("ConfigReset", "GirAncora.xml.defekt");
            if (config == null)
            {
                config = new DockConfig();
                DefaultItems.Fill(config.Root);
            }
            return config;
        }

        /// <summary>Liest den Stand im Datenordner und merkt ihn sich als bekannt; null, wenn er nicht lesbar ist.</summary>
        public static DockConfig ReadCurrent()
        {
            lock (Gate)
            {
                string hash = HashOf(ConfigFile);
                DockConfig config = TryRead(ConfigFile);
                if (config == null || hash.Length == 0) return null;
                Offline = false;
                _known = hash;
                _seenTime = TimeOf(ConfigFile);
                Remember(false);
                TryCopy(ConfigFile, CacheFile);
                return config;
            }
        }

        private static void Remember(bool unsaved)
        {
            LocalState local = LocalState.Current;
            if (local.KnownHash == _known && local.Unsaved == unsaved) return;
            local.KnownHash = _known;
            local.Unsaved = unsaved;
            local.Save();
        }

        public static DockConfig TryRead(string file)
        {
            try { return File.Exists(file) ? Parse(File.ReadAllBytes(file)) : null; }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { return null; }
        }

        public static DockConfig Parse(byte[] xml)
        {
            try
            {
                using (var stream = new MemoryStream(xml))
                {
                    var config = Xml.Load<DockConfig>(stream);
                    if (config.Settings == null) config.Settings = new Settings();
                    if (config.Root == null) config.Root = new DockItem { Kind = ItemKind.Group, Name = "Dock" };
                    config.Docks.RemoveAll(d => d.Root == null);
                    config.Settings.Normalize();
                    if (config.Settings.Revision < 2) ReadOldHotkey(xml, config.Settings);
                    return config;
                }
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is System.Xml.XmlException) { return null; }
        }

        /// <summary>Tastenkombination aus Dateien der Version 1.0.0.</summary>
        private static void ReadOldHotkey(byte[] xml, Settings settings)
        {
            System.Xml.Linq.XElement old = System.Xml.Linq.XDocument.Load(new MemoryStream(xml)).Root?.Element("Settings");
            if (old?.Element("HotkeyKey") == null || !Enum.TryParse(old.Element("HotkeyKey").Value, out Keys key)) return;
            bool On(string name) => (string)old.Element(name) == "true";
            if (On("HotkeyCtrl")) key |= Keys.Control;
            if (On("HotkeyAlt")) key |= Keys.Alt;
            if (On("HotkeyShift")) key |= Keys.Shift;
            var map = new ShortcutMap(settings.Shortcuts) { [DockAction.ToggleDock] = new Shortcut(key, On("HotkeyWin")) };
            settings.Shortcuts = map.ToBindings();
        }

        /// <summary>Übernimmt einmalig die Einträge aus der Zeit, als das Programm noch KreisDock hieß. Das Original bleibt liegen.</summary>
        private static void ImportKreisDock()
        {
            if (File.Exists(ConfigFile) || File.Exists(BackupFile)) return;
            string oldDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "KreisDock");
            if (File.Exists(Path.Combine(DataDir, "KreisDock.xml"))) oldDir = DataDir; // portabel
            string oldFile = Path.Combine(oldDir, "KreisDock.xml");
            if (!File.Exists(oldFile)) return;
            try
            {
                string oldLinks = Path.Combine(oldDir, "Links");
                if (oldDir != DataDir && Directory.Exists(oldLinks))
                    foreach (string link in Directory.GetFiles(oldLinks))
                        File.Copy(link, Path.Combine(LinksDir, Path.GetFileName(link)), true);
                string xml = File.ReadAllText(oldFile, Encoding.UTF8)
                    .Replace("<KreisDock", "<GirAncora").Replace("</KreisDock>", "</GirAncora>")
                    .Replace(System.Security.SecurityElement.Escape(oldLinks), System.Security.SecurityElement.Escape(LinksDir), StringComparison.OrdinalIgnoreCase);
                File.WriteAllText(ConfigFile, xml, new UTF8Encoding(false));
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                System.Diagnostics.Debug.WriteLine(ex.Message); // dann eben mit Standardeinträgen starten
            }
        }

        // ------------------------------------------------------------------ Speichern

        /// <summary>overwrite: Der Benutzer hat entschieden, dass dieser Stand gilt.</summary>
        public static SaveResult Save(DockConfig config, bool overwrite = false)
        {
            lock (Gate)
            {
                if (Offline && !File.Exists(ConfigFile))
                {
                    Write(CacheFile, Serialize(config));
                    Remember(true);
                    return SaveResult.Offline;
                }
                Offline = false;
                Directory.CreateDirectory(DataDir);
                CollectFiles(config);
                if (!overwrite && File.Exists(ConfigFile) && HashOf(ConfigFile) != _known && TryRead(ConfigFile) != null)
                {
                    Write(CacheFile, Serialize(config)); // nichts verlieren, falls vor der Antwort Schluss ist
                    Remember(true);
                    return SaveResult.Conflict;
                }
                byte[] xml = Serialize(config);
                if (File.Exists(ConfigFile)) File.Copy(ConfigFile, BackupFile, true);
                Write(ConfigFile, xml);
                _known = Hash(xml);
                _seenTime = TimeOf(ConfigFile);
                Write(CacheFile, xml);
                Remember(false);
                Backups.Store(xml, false);
                History.Saved(xml);
                return SaveResult.Saved;
            }
        }

        public static byte[] Serialize(DockConfig config)
        {
            config.SavedBy = Environment.MachineName;
            config.SavedAt = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ");
            using (var stream = new MemoryStream())
            {
                using (var writer = new StreamWriter(stream, new UTF8Encoding(false), 4096, true)) Xml.Save<DockConfig>(writer, config);
                return stream.ToArray();
            }
        }

        private static void Write(string file, byte[] data)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            string temp = file + ".tmp";
            File.WriteAllBytes(temp, data);
            File.Copy(temp, file, true); // Kopieren statt Verschieben erhält Rechte und OneDrive-Zuordnung
            File.Delete(temp);
        }

        private static void TryCopy(string from, string to)
        {
            try { if (from != to) { Directory.CreateDirectory(Path.GetDirectoryName(to)); File.Copy(from, to, true); } }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { }
        }

        private static string Hash(byte[] data) { return Convert.ToHexString(SHA256.HashData(data)); }

        private static string HashOf(string file)
        {
            try { return File.Exists(file) ? Hash(File.ReadAllBytes(file)) : ""; }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { return ""; }
        }

        private static DateTime TimeOf(string file)
        {
            try { return File.GetLastWriteTimeUtc(file); }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { return DateTime.MinValue; }
        }

        /// <summary>Holt Verknüpfungen, eigene Symbole und das Hintergrundbild in den Datenordner und macht die Pfade PC-unabhängig.</summary>
        private static void CollectFiles(DockConfig config)
        {
            void Walk(DockItem item)
            {
                if (item.Kind == ItemKind.Shortcut) item.Target = Relative(item.Target, LinksDir, ".lnk", ".url");
                item.IconPath = Relative(item.IconPath, IconsDir, ".png", ".ico", ".jpg", ".jpeg", ".bmp", ".gif");
                foreach (DockItem child in item.Children) Walk(child);
            }
            foreach (DockItem root in config.Roots) Walk(root);
            config.Settings.BackgroundImage = Relative(config.Settings.BackgroundImage, IconsDir, ".png", ".jpg", ".jpeg", ".bmp", ".gif");
        }

        private static string Relative(string path, string folder, params string[] extensions)
        {
            if (string.IsNullOrEmpty(path) || path.StartsWith(Token + Path.DirectorySeparatorChar + Path.GetFileName(folder), StringComparison.OrdinalIgnoreCase)) return path;
            string full = Environment.ExpandEnvironmentVariables(path);
            try
            {
                if (!extensions.Contains(Path.GetExtension(full).ToLowerInvariant()) || !File.Exists(full)) return path;
                if (!Path.GetDirectoryName(full).Equals(folder, StringComparison.OrdinalIgnoreCase)) full = CopyInto(folder, full);
                return Token + full.Substring(DataDir.Length);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException) { return path; }
        }

        /// <summary>Kopiert eine Datei unter einem freien Namen; eine inhaltsgleiche Kopie wird wiederverwendet.</summary>
        public static string CopyInto(string folder, string file)
        {
            Directory.CreateDirectory(folder);
            string name = Path.GetFileNameWithoutExtension(file), ext = Path.GetExtension(file), hash = HashOf(file);
            string copy = Path.Combine(folder, name + ext);
            for (int i = 2; File.Exists(copy); i++)
            {
                if (HashOf(copy) == hash && ext.Length > 0 && !folder.Equals(LinksDir, StringComparison.OrdinalIgnoreCase)) return copy;
                copy = Path.Combine(folder, name + " (" + i + ")" + ext);
            }
            File.Copy(file, copy);
            File.SetAttributes(copy, FileAttributes.Normal);
            return copy;
        }

        // ------------------------------------------------------------------ Mehrere PCs

        /// <summary>Hat ein anderer PC etwas geschrieben? Läuft außerhalb des UI-Threads.</summary>
        public static bool ChangedElsewhere()
        {
            lock (Gate)
            {
                if (!File.Exists(ConfigFile)) return false;
                if (Offline) return true; // Ordner ist wieder da
                DateTime time = TimeOf(ConfigFile);
                if (time == _seenTime) return false;
                string hash = HashOf(ConfigFile);
                if (hash.Length == 0) return false; // wird gerade geschrieben
                if (hash != _known) return true;    // bleibt gemeldet, bis der Stand übernommen ist
                _seenTime = time;
                return false;
            }
        }

        /// <summary>Datenordner wechseln. useExisting: das dort liegende Dock verwenden, sonst das aktuelle dorthin kopieren.</summary>
        public static DockConfig MoveTo(string folder, DockConfig config, bool useExisting)
        {
            lock (Gate)
            {
                if (useExisting && TryRead(Path.Combine(folder, "GirAncora.xml")) == null) throw new IOException(L.T("NotADock", "GirAncora.xml"));
                string oldLinks = LinksDir, oldIcons = IconsDir;
                CollectFiles(config);
                byte[] mine = Serialize(config);
                if (!useExisting) foreach (string source in new[] { oldLinks, oldIcons })
                    if (Directory.Exists(source))
                    {
                        string target = Path.Combine(folder, Path.GetFileName(source));
                        Directory.CreateDirectory(target);
                        foreach (string file in Directory.GetFiles(source)) File.Copy(file, Path.Combine(target, Path.GetFileName(file)), true);
                    }
                Backups.Store(mine, true);
                SetDataDir(folder);
                Offline = false;
                LocalState.Current.DataFolder = DataDir == Path.GetFullPath(DefaultDir) ? null : DataDir;
                LocalState.Current.Save();
                Directory.CreateDirectory(LinksDir);
                if (useExisting) return ReadCurrent();
                DockConfig moved = Parse(mine);
                if (File.Exists(ConfigFile)) Backups.Store(File.ReadAllBytes(ConfigFile), true);
                Save(moved, true);
                return moved;
            }
        }

        public static bool HasDock(string folder) { return File.Exists(Path.Combine(folder, "GirAncora.xml")); }
        public static byte[] CurrentFile() { lock (Gate) return File.Exists(ConfigFile) ? File.ReadAllBytes(ConfigFile) : null; }
    }

    /// <summary>
    /// Eine Datei mit allem: Einträge, Verknüpfungen, Symbole, Einstellungen (ZIP mit der Endung .girancora).
    /// Dasselbe Format für Export, Import und Sicherungen.
    /// </summary>
    internal static class Transfer
    {
        public const string Extension = ".girancora";
        private const long MaxBytes = 200L * 1024 * 1024;

        public static void Write(string file, byte[] xml)
        {
            string temp = file + ".tmp";
            using (var zip = new ZipArchive(File.Create(temp), ZipArchiveMode.Create))
            {
                using (Stream s = zip.CreateEntry("GirAncora.xml").Open()) s.Write(xml, 0, xml.Length);
                foreach (string folder in new[] { ConfigStore.LinksDir, ConfigStore.IconsDir })
                    if (Directory.Exists(folder))
                        foreach (string path in Directory.GetFiles(folder))
                            try { zip.CreateEntryFromFile(path, Path.GetFileName(folder) + "/" + Path.GetFileName(path)); }
                            catch (IOException) { } // einzelne gesperrte Datei auslassen
            }
            File.Move(temp, file, true);
        }

        /// <summary>Prüft die Datei und liefert das Dock darin; null, wenn es keine GirAncora-Datei ist.</summary>
        public static DockConfig Read(string file)
        {
            try
            {
                using (ZipArchive zip = ZipFile.OpenRead(file))
                {
                    ZipArchiveEntry xml = zip.GetEntry("GirAncora.xml");
                    if (xml == null || zip.Entries.Count > 5000 || zip.Entries.Sum(e => e.Length) > MaxBytes) return null;
                    using (Stream s = xml.Open()) using (var copy = new MemoryStream()) { s.CopyTo(copy); return ConfigStore.Parse(copy.ToArray()); }
                }
            }
            catch (Exception ex) when (ex is IOException || ex is InvalidDataException || ex is UnauthorizedAccessException) { return null; }
        }

        /// <summary>Legt Verknüpfungen und Symbole in den Datenordner. Nur Dateien direkt in Links und Icons, keine fremden Pfade.</summary>
        public static void ExtractFiles(string file)
        {
            using (ZipArchive zip = ZipFile.OpenRead(file))
                foreach (ZipArchiveEntry entry in zip.Entries)
                {
                    Match m = Regex.Match(entry.FullName, @"^(Links|Icons)/([^/\\:]+)$");
                    if (!m.Success || m.Groups[2].Value.Trim('.', ' ').Length == 0) continue;
                    string ext = Path.GetExtension(m.Groups[2].Value).ToLowerInvariant();
                    bool link = m.Groups[1].Value == "Links";
                    if (link ? ext != ".lnk" && ext != ".url" : !new[] { ".png", ".ico", ".jpg", ".jpeg", ".bmp", ".gif" }.Contains(ext)) continue;
                    string folder = link ? ConfigStore.LinksDir : ConfigStore.IconsDir;
                    Directory.CreateDirectory(folder);
                    entry.ExtractToFile(Path.Combine(folder, m.Groups[2].Value), true);
                }
        }
    }

    /// <summary>
    /// Sicherung nach jeder Änderung. Änderungen innerhalb von zehn Minuten landen in derselben Datei,
    /// damit beim Umsortieren nicht alle fünf Stände aus derselben Minute stammen.
    /// </summary>
    internal static class Backups
    {
        private const int Keep = 5;
        private static readonly TimeSpan Window = TimeSpan.FromMinutes(10);
        private static readonly object Gate = new object();
        private static string _current;
        private static DateTime _started;

        /// <summary>Wird einmal ausgelöst, wenn der gewählte Ordner nicht beschreibbar ist (nicht im UI-Thread).</summary>
        public static event Action<string> Failed;
        private static bool _reported;

        private static string InternalFolder => Path.Combine(LocalState.Folder, "Backup");
        public static string Folder => string.IsNullOrEmpty(LocalState.Current.BackupFolder) ? InternalFolder : LocalState.Current.BackupFolder;

        /// <summary>ownFile: eigener Stand, auch innerhalb der zehn Minuten (vor Import, Konflikt, Ordnerwechsel).</summary>
        public static void Store(byte[] xml, bool ownFile)
        {
            if (ownFile) StoreNow(xml, true);
            else ThreadPool.QueueUserWorkItem(_ => StoreNow(xml, false));
        }

        private static void StoreNow(byte[] xml, bool ownFile)
        {
            lock (Gate)
            {
                if (TryStore(Folder, xml, ownFile)) return;
                if (!_reported) { _reported = true; Failed?.Invoke(Folder); }
                if (Folder != InternalFolder) TryStore(InternalFolder, xml, ownFile);
            }
        }

        private static bool TryStore(string folder, byte[] xml, bool ownFile)
        {
            try
            {
                Directory.CreateDirectory(folder);
                bool reuse = !ownFile && _current != null && DateTime.UtcNow - _started < Window && Path.GetDirectoryName(_current) == folder && File.Exists(_current);
                string file = reuse ? _current : FreeName(folder);
                Transfer.Write(file, xml);
                if (ownFile) _current = null; // die nächste Änderung beginnt einen neuen Stand
                else if (!reuse) { _current = file; _started = DateTime.UtcNow; }
                foreach (string old in List(folder).Skip(Keep)) File.Delete(old);
                return true;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException || ex is NotSupportedException) { return false; }
        }

        private static string Prefix => "GirAncora " + Environment.MachineName + " ";

        private static string FreeName(string folder)
        {
            for (DateTime t = DateTime.Now; ; t = t.AddSeconds(1))
            {
                string file = Path.Combine(folder, Prefix + t.ToString("yyyy-MM-dd HH.mm.ss", System.Globalization.CultureInfo.InvariantCulture) + Transfer.Extension);
                if (!File.Exists(file)) return file;
            }
        }

        /// <summary>Eigene Sicherungen dieses PCs, neueste zuerst. Andere Dateien im Ordner bleiben unangetastet.</summary>
        public static IEnumerable<string> List(string folder)
        {
            if (!Directory.Exists(folder)) return Enumerable.Empty<string>();
            var pattern = new Regex("^" + Regex.Escape(Prefix) + @"\d{4}-\d\d-\d\d \d\d\.\d\d\.\d\d" + Regex.Escape(Transfer.Extension) + "$", RegexOptions.IgnoreCase);
            return Directory.GetFiles(folder).Where(f => pattern.IsMatch(Path.GetFileName(f))).OrderByDescending(f => Path.GetFileName(f), StringComparer.OrdinalIgnoreCase).ToList();
        }
    }
}
