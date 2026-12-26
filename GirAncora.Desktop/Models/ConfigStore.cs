using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Xml.Serialization;
using GirAncora.Platform;

namespace GirAncora.Desktop.Models
{
    public enum SaveResult { Saved, Offline, Conflict }

    /// <summary>Lädt, speichert, exportiert und sichert GirAncora.xml kompatibel zur Windows-Version.</summary>
    public static class ConfigStore
    {
        private const string Token = "%GIRANCORA%";
        private static readonly object Gate = new object();
        private static string _known = "";
        private static string _defaultDir = "";

        public static string DataDir { get; private set; } = "";
        public static bool Offline { get; private set; }
        public static string LinksDir => Path.Combine(DataDir, "Links");
        public static string IconsDir => Path.Combine(DataDir, "Icons");
        public static string BackupsDir => string.IsNullOrWhiteSpace(LocalState.Current.BackupFolder)
            ? Path.Combine(LocalState.Folder, "Backups")
            : LocalState.Current.BackupFolder;
        public static string ConfigFile => Path.Combine(DataDir, "GirAncora.xml");
        private static string BackupFile => ConfigFile + ".bak";
        private static string CacheFile => Path.Combine(LocalState.Folder, "Cache.xml");

        public static void Initialize(IPlatformServices platform)
        {
            _defaultDir = LocalState.Portable ? LocalState.Folder : platform.GetDefaultDataDirectory();
            string chosen = PolicyStore.Current.FixedDataFolder
                ?? (!LocalState.Portable && !string.IsNullOrEmpty(LocalState.Current.DataFolder) && !PolicyStore.Current.IsOff(PolicyStore.DataFolder)
                    ? LocalState.Current.DataFolder
                    : _defaultDir);
            SetDataDir(chosen);
        }

        public static void SetDataDir(string folder)
        {
            DataDir = Path.GetFullPath(folder).TrimEnd(Path.DirectorySeparatorChar);
            Environment.SetEnvironmentVariable("GIRANCORA", DataDir);
        }

        public static DockConfig Load(IPlatformServices platform, out bool firstRun, out string warning)
        {
            warning = null;
            firstRun = false;
            bool custom = !string.Equals(DataDir, Path.GetFullPath(_defaultDir), StringComparison.Ordinal);
            bool missing = custom && !File.Exists(ConfigFile);
            if ((missing || LocalState.Current.Unsaved) && File.Exists(CacheFile))
            {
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
            Directory.CreateDirectory(IconsDir);
            firstRun = !File.Exists(ConfigFile) && !File.Exists(BackupFile);
            if (firstRun)
            {
                var fresh = new DockConfig();
                if (PolicyStore.Current.StartDock != null)
                    fresh.Root.Children = PolicyStore.Current.StartDock.Copy().Children;
                else
                    FillDefaultItems(fresh.Root, platform);
                return fresh;
            }

            DockConfig config = ReadCurrent();
            if (config != null) return config;

            if (File.Exists(ConfigFile))
            {
                File.Copy(ConfigFile, ConfigFile + ".defekt", true);
                _known = HashOf(ConfigFile);
            }
            config = TryRead(BackupFile);
            warning = config != null ? L.T("ConfigFromBackup") : L.T("ConfigReset", "GirAncora.xml.defekt");
            if (config == null)
            {
                config = new DockConfig();
                FillDefaultItems(config.Root, platform);
            }
            return config;
        }

        public static DockConfig ReadCurrent()
        {
            lock (Gate)
            {
                string hash = HashOf(ConfigFile);
                DockConfig config = TryRead(ConfigFile);
                if (config == null || hash.Length == 0) return null;
                Offline = false;
                _known = hash;
                Remember(false);
                TryCopy(ConfigFile, CacheFile);
                return config;
            }
        }

        public static SaveResult Save(DockConfig config, bool overwrite = false)
        {
            lock (Gate)
            {
                if (Offline && !File.Exists(ConfigFile))
                {
                    WriteBytes(CacheFile, Serialize(config));
                    Remember(true);
                    return SaveResult.Offline;
                }
                Offline = false;
                if (!overwrite && _known.Length > 0 && File.Exists(ConfigFile))
                {
                    string currentHash = HashOf(ConfigFile);
                    if (currentHash.Length > 0 && currentHash != _known) return SaveResult.Conflict;
                }

                config.SavedBy = Environment.MachineName;
                config.SavedAt = DateTime.UtcNow.ToString("O");
                byte[] xml = Serialize(config);
                try
                {
                    Directory.CreateDirectory(DataDir);
                    if (File.Exists(ConfigFile))
                    {
                        File.Copy(ConfigFile, BackupFile, true);
                        SaveRollingBackup(ConfigFile);
                    }
                    WriteBytes(ConfigFile, xml);
                    _known = HashBytes(xml);
                    Remember(false);
                    TryCopy(ConfigFile, CacheFile);
                    return SaveResult.Saved;
                }
                catch
                {
                    Offline = true;
                    WriteBytes(CacheFile, xml);
                    Remember(true);
                    return SaveResult.Offline;
                }
            }
        }

        public static void ExportZip(string destinationZip)
        {
            if (File.Exists(destinationZip)) File.Delete(destinationZip);
            using var zip = ZipFile.Open(destinationZip, ZipArchiveMode.Create);
            if (File.Exists(ConfigFile)) zip.CreateEntryFromFile(ConfigFile, "GirAncora.xml");
            if (Directory.Exists(IconsDir))
                foreach (string f in Directory.GetFiles(IconsDir))
                    zip.CreateEntryFromFile(f, "Icons/" + Path.GetFileName(f));
        }

        public static DockConfig ImportZip(string sourceZip)
        {
            using var zip = ZipFile.OpenRead(sourceZip);
            ZipArchiveEntry cfgEntry = zip.GetEntry("GirAncora.xml");
            if (cfgEntry == null) return null;
            using var ms = new MemoryStream();
            using (var s = cfgEntry.Open()) s.CopyTo(ms);
            DockConfig parsed = Parse(ms.ToArray());
            if (parsed == null) return null;
            Directory.CreateDirectory(IconsDir);
            foreach (ZipArchiveEntry entry in zip.Entries.Where(e => e.FullName.StartsWith("Icons/", StringComparison.OrdinalIgnoreCase) && e.Length > 0))
            {
                string dest = Path.Combine(IconsDir, Path.GetFileName(entry.Name));
                entry.ExtractToFile(dest, true);
            }
            Save(parsed, overwrite: true);
            return parsed;
        }

        public static IReadOnlyList<string> ListRollingBackups()
        {
            if (!Directory.Exists(BackupsDir)) return Array.Empty<string>();
            return Directory.GetFiles(BackupsDir, "GirAncora-*.xml")
                .OrderByDescending(f => f, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        public static DockConfig RestoreBackup(string backupPath)
        {
            DockConfig cfg = TryRead(backupPath);
            if (cfg != null) Save(cfg, overwrite: true);
            return cfg;
        }

        private static void SaveRollingBackup(string sourceFile)
        {
            try
            {
                Directory.CreateDirectory(BackupsDir);
                string name = $"GirAncora-{DateTime.Now:yyyyMMdd-HHmmss}.xml";
                File.Copy(sourceFile, Path.Combine(BackupsDir, name), true);
                var all = ListRollingBackups();
                foreach (string old in all.Skip(5))
                    try { File.Delete(old); } catch { }
            }
            catch { }
        }

        private static void FillDefaultItems(DockItem root, IPlatformServices platform)
        {
            var apps = platform.DiscoverApps();
            if (OperatingSystem.IsMacOS())
            {
                AddIfExists(root, "Finder", "/System/Library/CoreServices/Finder.app");
                AddIfExists(root, "Safari", "/Applications/Safari.app");
                AddIfExists(root, "Terminal", "/System/Applications/Utilities/Terminal.app");
                AddIfExists(root, "Calculator", "/System/Applications/Calculator.app");
                AddIfExists(root, "TextEdit", "/System/Applications/TextEdit.app");
                AddIfExists(root, "Notes", "/System/Applications/Notes.app");
                AddIfExists(root, "System Settings", "/System/Applications/System Settings.app");
            }
            else
            {
                // Linux: pick common installed apps (Browser, Files, Terminal, Editor, Calculator, Settings)
                string[] preferred = { "firefox", "chromium", "google-chrome", "nautilus", "dolphin", "thunar", "gnome-terminal", "konsole", "kitty", "alacritty", "gnome-calculator", "kcalc", "gnome-text-editor", "kate", "code" };
                foreach (string pref in preferred)
                {
                    InstalledApp match = apps.FirstOrDefault(a =>
                        a.Target.Contains(pref, StringComparison.OrdinalIgnoreCase) ||
                        a.Name.Contains(pref, StringComparison.OrdinalIgnoreCase));
                    if (match != null && !root.Children.Any(c => c.Name == match.Name))
                    {
                        root.Children.Add(new DockItem
                        {
                            Kind = ItemKind.Shortcut,
                            Name = match.Name,
                            Target = match.Target,
                            Arguments = match.Arguments,
                            IconPath = match.IconPath
                        });
                    }
                    if (root.Children.Count >= 6) break;
                }
            }

            // Always add Desktop & Documents live folders + Tasks/Notes helpers
            AddFolder(root, L.T("ItemDesktop"), Environment.SpecialFolder.DesktopDirectory);
            AddFolder(root, L.T("ItemDocuments"), Environment.SpecialFolder.MyDocuments);
            root.Children.Add(new DockItem { Kind = ItemKind.System, Name = L.T("HelperTasks"), Target = "Helper.Tasks" });
            root.Children.Add(new DockItem { Kind = ItemKind.System, Name = L.T("HelperNotes"), Target = "Helper.Notes" });
        }

        private static void AddIfExists(DockItem parent, string name, string path)
        {
            if (Directory.Exists(path) || File.Exists(path))
                parent.Children.Add(new DockItem { Kind = ItemKind.Shortcut, Name = name, Target = path });
        }

        private static void AddFolder(DockItem parent, string name, Environment.SpecialFolder folder)
        {
            string path = Environment.GetFolderPath(folder);
            if (Directory.Exists(path))
                parent.Children.Add(new DockItem { Kind = ItemKind.LiveFolder, Name = name, Target = path });
        }

        public static DockConfig TryRead(string file)
        {
            try { return File.Exists(file) ? Parse(File.ReadAllBytes(file)) : null; }
            catch { return null; }
        }

        public static DockConfig Parse(byte[] xml)
        {
            try
            {
                using var stream = new MemoryStream(xml);
                var config = (DockConfig)new XmlSerializer(typeof(DockConfig)).Deserialize(stream);
                if (config == null) return null;
                config.Settings ??= new Settings();
                config.Root ??= new DockItem { Kind = ItemKind.Group, Name = "Dock" };
                config.Docks.RemoveAll(d => d.Root == null);
                config.Settings.Normalize();
                return config;
            }
            catch { return null; }
        }

        private static byte[] Serialize(DockConfig config)
        {
            using var ms = new MemoryStream();
            using (var writer = new StreamWriter(ms, new UTF8Encoding(false), leaveOpen: true))
                new XmlSerializer(typeof(DockConfig)).Serialize(writer, config);
            string text = Encoding.UTF8.GetString(ms.ToArray());
            if (!string.IsNullOrEmpty(DataDir))
                text = text.Replace(DataDir, Token, StringComparison.Ordinal);
            return new UTF8Encoding(false).GetBytes(text);
        }

        private static void Remember(bool unsaved)
        {
            LocalState local = LocalState.Current;
            if (local.KnownHash == _known && local.Unsaved == unsaved) return;
            local.KnownHash = _known;
            local.Unsaved = unsaved;
            local.Save();
        }

        private static void WriteBytes(string path, byte[] data)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path) ?? DataDir);
            string temp = path + ".tmp";
            File.WriteAllBytes(temp, data);
            File.Move(temp, path, true);
        }

        private static void TryCopy(string src, string dst)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(dst) ?? LocalState.Folder);
                File.Copy(src, dst, true);
            }
            catch { }
        }

        private static string HashOf(string file)
        {
            try { return File.Exists(file) ? HashBytes(File.ReadAllBytes(file)) : ""; }
            catch { return ""; }
        }

        private static string HashBytes(byte[] data) => Convert.ToHexString(SHA256.HashData(data));
    }
}
