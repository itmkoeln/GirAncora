using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using System.Xml.Serialization;

namespace GirAncora
{
    public enum ItemKind { Shortcut, Group, LiveFolder, /* nur zur Laufzeit: */ Window, WindowList }
    public enum DockShape { Circle, Ellipse, Spiral }
    public enum MiddleMouseMode { Off, Plain, WithCtrl }
    public enum EdgeMode { Off, Left, Right, Top, Bottom, Any }
    public enum ThemeMode { System, Dark, Light, Custom }
    /// <summary>Front: über allen Fenstern. Desktop: hinter den Fenstern, vor dem Hintergrundbild.</summary>
    public enum DockLayer { Front, Desktop }
    public enum OpenPosition { Last, Mouse, Center }
    public enum LabelMode { Hover, Always, Never }

    /// <summary>Ein Eintrag im Dock: Verknüpfung, Gruppe oder live angezeigter Ordner.</summary>
    public class DockItem
    {
        [XmlAttribute] public ItemKind Kind { get; set; }
        [XmlAttribute] public string Name { get; set; } = "";
        public string Target { get; set; }
        public string Arguments { get; set; }
        public string WorkingDirectory { get; set; }
        /// <summary>Eigenes Symbol: Bilddatei oder "datei.exe,Index".</summary>
        public string IconPath { get; set; }
        [DefaultValue(false)] public bool RunAsAdmin { get; set; }
        public List<DockItem> Children { get; set; } = new List<DockItem>();
        public bool ShouldSerializeChildren() { return Children != null && Children.Count > 0; }

        /// <summary>Nur bei Kind = Window: das Fenster, zu dem gewechselt wird.</summary>
        [XmlIgnore] public IntPtr Window { get; set; }
        /// <summary>Immer neu starten, auch wenn schon ein Fenster offen ist.</summary>
        [XmlIgnore] public bool ForceNew { get; set; }

        [XmlIgnore] public string ExpandedTarget => Environment.ExpandEnvironmentVariables(Target ?? "").Trim();
        [XmlIgnore] public bool IsUrl => IsWebAddress(ExpandedTarget);

        public static bool IsWebAddress(string text)
        {
            return text != null && (text.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
                || text.StartsWith("https://", StringComparison.OrdinalIgnoreCase));
        }
    }

    public class Settings
    {
        /// <summary>Sprachkürzel wie "de"; leer = Sprache von Windows.</summary>
        public string Language { get; set; } = "";

        public DockShape Shape { get; set; } = DockShape.Circle;
        public int IconSize { get; set; } = 56;
        public int InnerRadius { get; set; } = 120;
        public int IconSpacing { get; set; } = 18;
        public int RingSpacing { get; set; } = 22;
        public int EllipsePercent { get; set; } = 160;
        public bool CounterRotate { get; set; }
        public LabelMode Labels { get; set; } = LabelMode.Hover;

        public ThemeMode Theme { get; set; } = ThemeMode.System;
        /// <summary>Nur bei Theme = Custom.</summary>
        public int BackColorRgb { get; set; } = 0x1B2330;
        public int AccentColorRgb { get; set; } = 0x4CC2FF;
        public int BackOpacity { get; set; } = 90;
        /// <summary>Erkennbarkeit vor dem Bildschirmhintergrund prüfen und bei Bedarf nachbessern.</summary>
        public bool CheckContrast { get; set; } = true;
        public string BackgroundImage { get; set; }

        /// <summary>Vom Standard abweichende Tastenkombinationen.</summary>
        public List<ShortcutBinding> Shortcuts { get; set; } = new List<ShortcutBinding>();
        public MiddleMouseMode MiddleMouse { get; set; } = MiddleMouseMode.Off;
        public EdgeMode Edge { get; set; } = EdgeMode.Off;

        /// <summary>Stand der Einstellungen; ältere Dateien werden in Upgrade angepasst.</summary>
        public int Revision { get; set; }

        public OpenPosition OpenAt { get; set; } = OpenPosition.Last;
        /// <summary>Zuletzt benutzte Mitte des Docks in Bildschirmpixeln.</summary>
        public int? LastX { get; set; }
        public int? LastY { get; set; }
        /// <summary>Beim Start mit Windows gleich anzeigen statt nur im Infobereich.</summary>
        public bool ShowAtStartup { get; set; } = true;

        /// <summary>Klick auf ein laufendes Programm wechselt zu dessen Fenster.</summary>
        public bool SwitchToWindow { get; set; } = true;
        /// <summary>Bei Präsentationen, Videos und Spielen ausblenden.</summary>
        public bool HideInFullscreen { get; set; } = true;
        /// <summary>Zahl der Einträge, ab der erneut auf ein volles Dock hingewiesen wird.</summary>
        public int FullHintAt { get; set; }

        /// <summary>Wo das dauerhaft offene Dock liegt.</summary>
        public DockLayer Layer { get; set; } = DockLayer.Front;

        // Beides aus: Das Dock bleibt dauerhaft offen.
        public bool HideAfterLaunch { get; set; }
        public bool HideOnFocusLoss { get; set; }
        public bool KeepOnScreen { get; set; } = true;
        public bool Animations { get; set; } = true;

        /// <summary>Hält auch von Hand geänderte Werte in brauchbaren Grenzen.</summary>
        public void Normalize()
        {
            if (!L.IsSupported(Language)) Language = "";
            IconSize = Clamp(IconSize, 24, 160);
            InnerRadius = Clamp(InnerRadius, 60, 500);
            IconSpacing = Clamp(IconSpacing, 0, 100);
            RingSpacing = Clamp(RingSpacing, 0, 100);
            EllipsePercent = Clamp(EllipsePercent, 105, 300);
            BackOpacity = Clamp(BackOpacity, 0, 100);
        }

        [XmlIgnore] public bool AlwaysOpen
        {
            get => !HideAfterLaunch && !HideOnFocusLoss;
            set { HideAfterLaunch = HideOnFocusLoss = !value; }
        }

        public Settings WithLabels() { Settings s = Clone(); s.Labels = LabelMode.Always; return s; }
        public Settings Clone() { return (Settings)MemberwiseClone(); }
        private static int Clamp(int v, int min, int max) { return Math.Max(min, Math.Min(max, v)); }
    }

    [XmlRoot("GirAncora")]
    public class DockConfig
    {
        public Settings Settings { get; set; } = new Settings();
        public DockItem Root { get; set; } = new DockItem { Kind = ItemKind.Group, Name = "Dock" };

        /// <summary>Passt Dateien älterer Versionen einmalig an und liefert deren Stand; 3 = aktuell.</summary>
        public int Upgrade()
        {
            int before = Settings.Revision;
            // Bis 1.0.0 waren beide Ausblende-Optionen an; ab 1.1.0 bleibt das Dock standardmäßig offen.
            if (before < 2) Settings.AlwaysOpen = true;
            // 1.3.0: Windows Terminal ergänzen, falls installiert und noch nicht im Dock
            if (before < 3) DefaultItems.AddTerminal(Root);
            Settings.Revision = 3;
            return before;
        }
    }

    /// <summary>Lädt und speichert die Konfiguration.</summary>
    internal static class ConfigStore
    {
        public static string DataDir { get; } = FindDataDir();
        public static string LinksDir => Path.Combine(DataDir, "Links");
        private static string ConfigFile => Path.Combine(DataDir, "GirAncora.xml");
        private static string BackupFile => ConfigFile + ".bak";

        /// <summary>Portabel, sobald neben der EXE ein Ordner "Data" liegt, sonst %APPDATA%\GirAncora.</summary>
        private static string FindDataDir()
        {
            string portable = Path.Combine(AppContext.BaseDirectory, "Data");
            if (Directory.Exists(portable)) return portable;
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "GirAncora");
        }

        public static DockConfig Load(out bool firstRun, out string warning)
        {
            warning = null;
            Directory.CreateDirectory(LinksDir);
            ImportKreisDock();
            firstRun = !File.Exists(ConfigFile) && !File.Exists(BackupFile);
            if (firstRun)
            {
                var fresh = new DockConfig();
                DefaultItems.Fill(fresh.Root);
                return fresh;
            }

            DockConfig config = TryRead(ConfigFile);
            if (config != null) return config;

            // Beschädigte Datei nie überschreiben, sondern beiseitelegen.
            if (File.Exists(ConfigFile))
                File.Copy(ConfigFile, ConfigFile + ".defekt", true);
            config = TryRead(BackupFile);
            warning = config != null
                ? L.T("ConfigFromBackup") : L.T("ConfigReset", "GirAncora.xml.defekt");
            if (config == null)
            {
                config = new DockConfig();
                DefaultItems.Fill(config.Root);
            }
            return config;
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

        private static DockConfig TryRead(string file)
        {
            if (!File.Exists(file)) return null;
            try
            {
                using (var reader = new StreamReader(file, Encoding.UTF8))
                {
                    var config = (DockConfig)new XmlSerializer(typeof(DockConfig)).Deserialize(reader);
                    if (config.Settings == null) config.Settings = new Settings();
                    if (config.Root == null) config.Root = new DockItem { Kind = ItemKind.Group };
                    config.Settings.Normalize();
                    if (config.Settings.Revision < 2) ReadOldHotkey(file, config.Settings);
                    return config;
                }
            }
            catch (InvalidOperationException) { return null; }
            catch (IOException) { return null; }
        }

        /// <summary>Tastenkombination aus Dateien der Version 1.0.0.</summary>
        private static void ReadOldHotkey(string file, Settings settings)
        {
            System.Xml.Linq.XElement old = System.Xml.Linq.XDocument.Load(file).Root?.Element("Settings");
            if (old?.Element("HotkeyKey") == null || !Enum.TryParse(old.Element("HotkeyKey").Value, out Keys key)) return;
            bool On(string name) => (string)old.Element(name) == "true";
            if (On("HotkeyCtrl")) key |= Keys.Control;
            if (On("HotkeyAlt")) key |= Keys.Alt;
            if (On("HotkeyShift")) key |= Keys.Shift;
            var map = new ShortcutMap(settings.Shortcuts) { [DockAction.ToggleDock] = new Shortcut(key, On("HotkeyWin")) };
            settings.Shortcuts = map.ToBindings();
        }

        public static void Save(DockConfig config)
        {
            Directory.CreateDirectory(DataDir);
            string temp = ConfigFile + ".tmp";
            using (var writer = new StreamWriter(temp, false, new UTF8Encoding(false)))
                new XmlSerializer(typeof(DockConfig)).Serialize(writer, config);
            if (File.Exists(ConfigFile)) File.Copy(ConfigFile, BackupFile, true);
            File.Copy(temp, ConfigFile, true);
            File.Delete(temp);
        }
    }

    /// <summary>Startbelegung; Einträge, deren Ziel fehlt, werden ausgelassen.</summary>
    internal static class DefaultItems
    {
        public static void Fill(DockItem root)
        {
            Add(root, L.T("ItemExplorer"), @"%windir%\explorer.exe");
            Add(root, L.T("ItemNotepad"), @"%windir%\System32\notepad.exe");
            Add(root, L.T("ItemCalculator"), @"%windir%\System32\calc.exe");
            Add(root, L.T("ItemTaskManager"), @"%windir%\System32\Taskmgr.exe");
            Add(root, L.T("ItemCmd"), @"%windir%\System32\cmd.exe");
            Add(root, "PowerShell", @"%windir%\System32\WindowsPowerShell\v1.0\powershell.exe");
            AddTerminal(root);
            Add(root, L.T("ItemRemoteDesktop"), @"%windir%\System32\mstsc.exe");
            Add(root, L.T("ItemServerManager"), @"%windir%\System32\ServerManager.exe");

            var admin = new DockItem { Kind = ItemKind.Group, Name = L.T("ItemAdministration") };
            Add(admin, L.T("ItemComputerManagement"), @"%windir%\System32\compmgmt.msc");
            Add(admin, L.T("ItemServices"), @"%windir%\System32\services.msc");
            Add(admin, L.T("ItemEventViewer"), @"%windir%\System32\eventvwr.msc");
            Add(admin, L.T("ItemDeviceManager"), @"%windir%\System32\devmgmt.msc");
            Add(admin, L.T("ItemDiskManagement"), @"%windir%\System32\diskmgmt.msc");
            Add(admin, L.T("ItemRegistry"), @"%windir%\regedit.exe");
            Add(admin, L.T("ItemControlPanel"), @"%windir%\System32\control.exe");
            if (admin.Children.Count > 0) root.Children.Add(admin);

            AddFolder(root, L.T("ItemDesktop"), Environment.SpecialFolder.DesktopDirectory);
            AddFolder(root, L.T("ItemDocuments"), Environment.SpecialFolder.MyDocuments);
        }

        private const string TerminalPackage = "Microsoft.WindowsTerminal_8wekyb3d8bbwe";

        /// <summary>
        /// Windows Terminal ist eine Store-App ohne feste EXE; die App-Kennung funktioniert unabhängig
        /// von der Version und liefert das große Symbol. Neben PowerShell bzw. Eingabeaufforderung einsortiert.
        /// </summary>
        public static void AddTerminal(DockItem root)
        {
            const string target = @"shell:AppsFolder\" + TerminalPackage + "!App";
            if (Contains(root, "WindowsTerminal") || Contains(root, @"\wt.exe") || !Native.ShellItemExists(target)) return;
            int after = root.Children.FindLastIndex(i => EndsWith(i, "powershell.exe") || EndsWith(i, "cmd.exe"));
            root.Children.Insert(after < 0 ? root.Children.Count : after + 1, new DockItem { Name = "Windows Terminal", Target = target });
        }

        private static bool EndsWith(DockItem item, string file) { return (item.Target ?? "").EndsWith(file, StringComparison.OrdinalIgnoreCase); }

        private static bool Contains(DockItem item, string part)
        {
            return (item.Target ?? "").IndexOf(part, StringComparison.OrdinalIgnoreCase) >= 0 || item.Children.Any(c => Contains(c, part));
        }

        private static void Add(DockItem parent, string name, string target)
        {
            var item = new DockItem { Name = name, Target = target };
            if (File.Exists(item.ExpandedTarget)) parent.Children.Add(item);
        }

        private static void AddFolder(DockItem parent, string name, Environment.SpecialFolder folder)
        {
            string path = Environment.GetFolderPath(folder);
            if (Directory.Exists(path)) parent.Children.Add(new DockItem { Kind = ItemKind.LiveFolder, Name = name, Target = path });
        }
    }
}
