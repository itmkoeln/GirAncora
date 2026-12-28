using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Xml.Serialization;
using Microsoft.Win32;

namespace GirAncora
{
    /// <summary>Eine Vorgabe für eine Einstellung. Gesperrt: gilt immer. Sonst: Startwert für neue Nutzer.</summary>
    public class PolicySetting
    {
        [XmlAttribute] public string Name { get; set; } = "";
        [XmlAttribute] public string Value { get; set; } = "";
        [XmlAttribute, DefaultValue(true)] public bool Locked { get; set; } = true;
    }

    /// <summary>Ein Firmen-Dock; leere Gruppen = für alle.</summary>
    public class PolicyDock : DockPage
    {
        /// <summary>Gruppen aus Active Directory, mit ";" getrennt: FIRMA\Buchhaltung oder eine SID.</summary>
        [XmlAttribute] public string Groups { get; set; }
    }

    /// <summary>Aufbau der Vorgabedatei.</summary>
    [XmlRoot("GirAncoraPolicy")]
    public class PolicyFile
    {
        /// <summary>Nur in der Datei neben dem Programm: weitere Datei, etwa auf einem Netzlaufwerk.</summary>
        [XmlAttribute] public string Source { get; set; }
        /// <summary>false: Es gibt nur die Firmen-Docks.</summary>
        [XmlAttribute] public string OwnDocks { get; set; }
        /// <summary>Gray oder Hidden.</summary>
        [XmlAttribute] public string LockedSettings { get; set; }
        /// <summary>Abgeschaltete Funktionen mit ";" getrennt, siehe Policy.</summary>
        [XmlAttribute] public string Disable { get; set; }
        [XmlElement("Setting")] public List<PolicySetting> Settings { get; set; } = new List<PolicySetting>();
        /// <summary>Startbelegung des eigenen Docks für neue Nutzer.</summary>
        public DockItem StartDock { get; set; }
        [XmlArrayItem("Dock")] public List<PolicyDock> Docks { get; set; } = new List<PolicyDock>();
    }

    /// <summary>
    /// Vorgaben einer Organisation. Reihenfolge bei Widersprüchen: Gruppenrichtlinie (Computer, dann Benutzer),
    /// Vorgabedatei auf dem Netzlaufwerk, Datei "GirAncora.policy.xml" neben dem Programm.
    /// Ist das Netzlaufwerk nicht erreichbar, gilt der letzte bekannte Stand weiter.
    /// Das sorgt für einheitliche PCs, ist aber kein Schutz vor jemandem, der andere Programme starten darf.
    /// </summary>
    internal sealed class Policy
    {
        public const string Import = "Import", CustomItems = "CustomItems", Updates = "Updates", Currency = "Currency", Weather = "Weather", Drives = "Drives", Calendar = "Calendar", Tasks = "Tasks", NoteSharing = "NoteSharing", DataFolder = "DataFolder", SystemPrefix = "System:";
        private const string KeyPath = @"Software\Policies\itmkoeln\GirAncora";

        public static Policy Current { get; private set; } = Read();

        private readonly Dictionary<string, PolicySetting> _settings = new Dictionary<string, PolicySetting>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _disabled = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private bool? _ownDocks, _hidden;
        private string _fingerprint = "";

        public List<DockPage> Docks { get; } = new List<DockPage>();
        public DockItem StartDock { get; private set; }
        /// <summary>Woher die Vorgaben stammen, für Fehlerbericht und Info.</summary>
        public List<string> Sources { get; } = new List<string>();
        public bool Active => Sources.Count > 0;
        public bool OwnDocks => _ownDocks != false || Docks.Count == 0;
        public bool HideLocked => _hidden == true;

        public bool IsOff(string feature) { return _disabled.Contains(feature) || feature.StartsWith(SystemPrefix, StringComparison.Ordinal) && _disabled.Contains("System"); }
        public bool IsLocked(string setting) { return _settings.TryGetValue(setting, out PolicySetting s) && s.Locked; }

        /// <summary>Gesperrter Wert oder null.</summary>
        public string Locked(string setting) { return _settings.TryGetValue(setting, out PolicySetting s) && s.Locked ? s.Value : null; }

        // ------------------------------------------------------------------ Lesen

        /// <summary>Liest neu; true, wenn sich etwas geändert hat. Darf im Hintergrund laufen.</summary>
        public static bool Reload(out Policy fresh)
        {
            fresh = Read();
            return fresh._fingerprint != Current._fingerprint;
        }

        public static void Use(Policy policy) { Current = policy; }

        private static Policy Read()
        {
            var p = new Policy();
            var seen = new StringBuilder();
            try
            {
                string source = null;
                foreach (RegistryKey root in new[] { Registry.LocalMachine, Registry.CurrentUser })
                    using (RegistryKey key = root.OpenSubKey(KeyPath))
                        if (key != null) p.TakeRegistry(key, root == Registry.LocalMachine, seen, ref source);

                string local = Path.Combine(AppContext.BaseDirectory, "GirAncora.policy.xml");
                byte[] localXml = File.Exists(local) ? TryBytes(local) : null;
                PolicyFile near = localXml == null ? null : Parse(localXml, local);
                source = source ?? near?.Source;
                if (!string.IsNullOrWhiteSpace(source))
                {
                    byte[] remote = Remote(Environment.ExpandEnvironmentVariables(source.Trim()), out bool cached);
                    PolicyFile far = remote == null ? null : Parse(remote, source);
                    if (far != null) { p.Take(far); p.Sources.Add(source + (cached ? " (offline)" : "")); seen.Append(Convert.ToHexString(SHA256.HashData(remote))); }
                }
                if (near != null) { p.Take(near); p.Sources.Add(local); seen.Append(Convert.ToHexString(SHA256.HashData(localXml))); }
            }
            catch (Exception ex) when (ex is System.Security.SecurityException || ex is UnauthorizedAccessException || ex is IOException) { ErrorLog.Write(ex); }
            seen.Append(string.Join("|", p.Docks.Select(d => d.Id))); // Gruppen können sich ändern, ohne dass die Datei es tut
            p._fingerprint = seen.ToString();
            return p;
        }

        private void TakeRegistry(RegistryKey key, bool machine, StringBuilder seen, ref string source)
        {
            string Text(string name) => key.GetValue(name) == null ? null : System.Convert.ToString(key.GetValue(name), CultureInfo.InvariantCulture);
            source = source ?? Text("PolicyFile");
            var file = new PolicyFile { OwnDocks = Text("OwnDocks"), LockedSettings = Text("LockedSettings"), Disable = Text("Disable") };
            var off = new List<string> { file.Disable };
            foreach (string feature in new[] { Import, CustomItems, Updates, Currency, Weather, Calendar, Tasks, NoteSharing, DataFolder, Drives }) if (Text("Disable" + feature) == "1") off.Add(feature);
            string actions = Text("DisableSystemActions");
            if (actions != null) off.AddRange(actions.Split(';').Select(a => SystemPrefix + a.Trim()));
            file.Disable = string.Join(";", off.Where(o => !string.IsNullOrWhiteSpace(o)));
            using (RegistryKey settings = key.OpenSubKey("Settings"))
                foreach (string name in settings?.GetValueNames() ?? new string[0])
                    file.Settings.Add(new PolicySetting { Name = name, Value = System.Convert.ToString(settings.GetValue(name), CultureInfo.InvariantCulture) });
            Take(file);
            Sources.Add((machine ? "HKLM" : "HKCU") + @"\" + KeyPath);
            seen.Append(file.OwnDocks).Append('|').Append(file.LockedSettings).Append('|').Append(file.Disable).Append('|').Append(source).Append(string.Join("|", file.Settings.Select(s => s.Name + "=" + s.Value)));
        }

        /// <summary>Früher Gelesenes gewinnt.</summary>
        private void Take(PolicyFile file)
        {
            if (_ownDocks == null && !string.IsNullOrWhiteSpace(file.OwnDocks)) _ownDocks = IsTrue(file.OwnDocks);
            if (_hidden == null && !string.IsNullOrWhiteSpace(file.LockedSettings)) _hidden = file.LockedSettings.Trim().Equals("Hidden", StringComparison.OrdinalIgnoreCase);
            foreach (string f in (file.Disable ?? "").Split(';')) if (f.Trim().Length > 0) _disabled.Add(f.Trim());
            foreach (PolicySetting s in file.Settings) if (!_settings.ContainsKey(s.Name)) _settings[s.Name] = s;
            StartDock = StartDock ?? file.StartDock;
            foreach (PolicyDock dock in file.Docks)
            {
                if (dock.Root == null || string.IsNullOrWhiteSpace(dock.Id) || Docks.Any(d => d.Id == "firma-" + dock.Id) || !Groups.Allows(dock.Groups)) continue;
                dock.Id = "firma-" + dock.Id; // eigene Docks können nie dieselbe Kennung haben
                Docks.Add(dock);
            }
        }

        public static bool IsTrue(string text) { string t = (text ?? "").Trim(); return t == "1" || t.Equals("true", StringComparison.OrdinalIgnoreCase) || t.Equals("yes", StringComparison.OrdinalIgnoreCase); }

        private static PolicyFile Parse(byte[] xml, string name)
        {
            try { using (var stream = new MemoryStream(xml)) return (PolicyFile)new XmlSerializer(typeof(PolicyFile)).Deserialize(stream); }
            catch (InvalidOperationException ex) { ErrorLog.Write(new InvalidDataException("Vorgabedatei nicht lesbar: " + name + ": " + (ex.InnerException ?? ex).Message)); return null; }
        }

        private static byte[] TryBytes(string file)
        {
            try { return File.ReadAllBytes(file); }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { return null; }
        }

        /// <summary>Netzlaufwerk mit Zeitgrenze, damit der Start unterwegs nicht hängt; sonst die gemerkte Kopie.</summary>
        private static byte[] Remote(string file, out bool cached)
        {
            string copy = Path.Combine(LocalState.Folder, "Policy.xml");
            cached = false;
            byte[] data = null;
            var read = System.Threading.Tasks.Task.Run(() => TryBytes(file));
            if (read.Wait(4000)) data = read.Result;
            if (data != null && Parse(data, file) != null)
            {
                try { Directory.CreateDirectory(LocalState.Folder); File.WriteAllBytes(copy, data); }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { }
                return data;
            }
            cached = true;
            return File.Exists(copy) ? TryBytes(copy) : null;
        }

        // ------------------------------------------------------------------ Anwenden

        /// <summary>Setzt gesperrte Werte; bei neuen Nutzern auch die Startwerte.</summary>
        public void ApplyTo(Settings settings, bool newUser)
        {
            foreach (PolicySetting s in _settings.Values.Where(v => v.Locked || newUser))
            {
                PropertyInfo property = typeof(Settings).GetProperty(s.Name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
                if (property == null || !property.CanWrite || property.PropertyType != typeof(string) && !property.PropertyType.IsValueType) continue;
                try
                {
                    object value = property.PropertyType.IsEnum ? Enum.Parse(property.PropertyType, s.Value, true)
                        : property.PropertyType == typeof(bool) ? IsTrue(s.Value) : System.Convert.ChangeType(s.Value, property.PropertyType, CultureInfo.InvariantCulture);
                    property.SetValue(settings, value);
                }
                catch (Exception ex) when (ex is ArgumentException || ex is FormatException || ex is OverflowException || ex is InvalidCastException) { ErrorLog.Write(new InvalidDataException("Vorgabe " + s.Name + " = " + s.Value + ": " + ex.Message)); }
            }
            settings.Normalize();
        }

        /// <summary>Vorgaben, die je PC gelten: Autostart, Update-Abfrage, Kurse, Sicherungsordner, Einrichtung.</summary>
        public void ApplyToMachine(LocalState local, bool newUser)
        {
            string Value(string name) => _settings.TryGetValue(name, out PolicySetting s) && (s.Locked || newUser) ? s.Value : null;
            bool changed = false;
            void Set<T>(T now, T wanted, Action<T> set) { if (!Equals(now, wanted)) { set(wanted); changed = true; } }
            if (IsOff(Updates)) Set(local.CheckUpdates, false, v => local.CheckUpdates = v);
            else if (Value("CheckUpdates") is string u) Set(local.CheckUpdates, IsTrue(u), v => local.CheckUpdates = v);
            if (IsOff(Currency)) Set(local.CurrencyRates, false, v => local.CurrencyRates = v);
            else if (Value("CurrencyRates") is string c) Set(local.CurrencyRates, IsTrue(c), v => local.CurrencyRates = v);
            if (Value("BackupFolder") is string b) Set(local.BackupFolder, Environment.ExpandEnvironmentVariables(b), v => local.BackupFolder = v);
            if (Value("Setup") is string setup && !IsTrue(setup)) { Set(local.SetupDone, true, v => local.SetupDone = v); Set(local.TourSeen, TourForm.Edition, v => local.TourSeen = v); Set(local.FeaturesSeen, Features.Edition, v => local.FeaturesSeen = v); }
            if (changed) local.Save();
            if (Value("Autostart") is string a)
                try { if (Autostart.Enabled != IsTrue(a)) Autostart.Enabled = IsTrue(a); }
                catch (Exception ex) when (ex is UnauthorizedAccessException || ex is System.Security.SecurityException) { }
        }

        /// <summary>Datenordner aus der Vorgabe, mit Umgebungsvariablen wie %USERNAME%.</summary>
        public string FixedDataFolder => Locked("DataFolder") is string folder && folder.Trim().Length > 0 ? Environment.ExpandEnvironmentVariables(folder.Trim()) : null;
    }

    /// <summary>Gehört der angemeldete Benutzer zu einer der Gruppen? Merkt sich SIDs für unterwegs ohne Domäne.</summary>
    internal static class Groups
    {
        private static string FilePath => Path.Combine(LocalState.Folder, "Groups.txt");

        public static bool Allows(string groups)
        {
            string[] names = (groups ?? "").Split(';').Select(g => g.Trim()).Where(g => g.Length > 0).ToArray();
            if (names.Length == 0) return true;
            using (WindowsIdentity me = WindowsIdentity.GetCurrent())
            {
                var principal = new WindowsPrincipal(me);
                return names.Any(n => SidOf(n) is SecurityIdentifier sid && principal.IsInRole(sid));
            }
        }

        private static SecurityIdentifier SidOf(string name)
        {
            try
            {
                if (name.StartsWith("S-1-", StringComparison.OrdinalIgnoreCase)) return new SecurityIdentifier(name);
                var sid = (SecurityIdentifier)new NTAccount(name).Translate(typeof(SecurityIdentifier));
                Remember(name, sid.Value);
                return sid;
            }
            catch (Exception ex) when (ex is IdentityNotMappedException || ex is SystemException && !(ex is OutOfMemoryException)) { return Remembered(name); }
        }

        private static void Remember(string name, string sid)
        {
            try
            {
                string line = name + "=" + sid;
                if (File.Exists(FilePath) && File.ReadAllLines(FilePath).Contains(line)) return;
                Directory.CreateDirectory(LocalState.Folder);
                File.AppendAllText(FilePath, line + Environment.NewLine);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { }
        }

        private static SecurityIdentifier Remembered(string name)
        {
            try
            {
                string line = File.Exists(FilePath) ? File.ReadAllLines(FilePath).LastOrDefault(l => l.StartsWith(name + "=", StringComparison.OrdinalIgnoreCase)) : null;
                return line == null ? null : new SecurityIdentifier(line.Substring(name.Length + 1));
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException) { return null; }
        }
    }
}
