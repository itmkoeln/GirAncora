using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml.Serialization;
using GirAncora.Platform;

namespace GirAncora.Desktop.Models
{
    public enum ItemKind { Shortcut, Group, LiveFolder, Sequence, System, Window, WindowList, Answer, Info, InfoList }
    public enum DockShape { Circle, Ellipse, Spiral }
    public enum MiddleMouseMode { Off, Plain, WithCtrl, Gesture }
    public enum EdgeMode { Off, Left, Right, Top, Bottom, Any }
    public enum ThemeMode { System, Dark, Light, Custom }
    public enum DockLayer { Front, Desktop }
    public enum OpenPosition { Last, Mouse, Center }
    public enum OpenStyle { Grow, Fan, Design }
    public enum AnimationLevel { Subtle, Normal, Lively }
    public enum LabelMode { Hover, Always, Never }
    public enum SystemIconStyle { Auto, Color, Monochrome }
    public enum MonitorMode { Single, All, Selected }
    public enum NotePlace { Local, Shared, Nextcloud }
    public enum RuleKind { Time, Program, Network, Monitors, RemoteDesktop, Battery, FileExists }

    public enum DockDesign
    {
        Standard, Windows11, Aero, Flat, Glow, Aqua, Liquid,
        Luna, LunaOlive, LunaSilver, Royale, RoyaleNoir, Zune, Plex, Slate, Jade,
        Win31, Win95, Win2000, MediaCenter, Platinum, BeOS, NextStep, Amiga
    }

    public enum DockAction
    {
        ToggleDock, Search, AddTask, NextMonitor, PrevDock, NextDock, EditItem, RemoveItem
    }

    public sealed class ShortcutBinding
    {
        [XmlAttribute] public DockAction Action { get; set; }
        [XmlAttribute] public int Keys { get; set; }
        [XmlAttribute, DefaultValue(false)] public bool Win { get; set; }
    }

    public sealed class WindowPlace
    {
        [XmlAttribute] public int Monitor { get; set; }
        [XmlAttribute] public int X { get; set; }
        [XmlAttribute] public int Y { get; set; }
        [XmlAttribute] public int Width { get; set; }
        [XmlAttribute] public int Height { get; set; }
        [XmlAttribute, DefaultValue(false)] public bool Maximized { get; set; }

        public WindowPlace Copy() => (WindowPlace)MemberwiseClone();
    }

    public class DockItem
    {
        [XmlAttribute] public ItemKind Kind { get; set; }
        [XmlAttribute] public string Name { get; set; } = "";
        public string Target { get; set; }
        public string Arguments { get; set; }
        public string WorkingDirectory { get; set; }
        public string IconPath { get; set; }
        [DefaultValue(false)] public bool RunAsAdmin { get; set; }
        [XmlAttribute] public string Check { get; set; }
        [XmlAttribute, DefaultValue(0)] public int Delay { get; set; }
        [DefaultValue(false)] public bool HideRecent { get; set; }
        [DefaultValue(false)] public bool StartAgain { get; set; }
        public WindowPlace Place { get; set; }
        public List<DockItem> Children { get; set; } = new List<DockItem>();
        public bool ShouldSerializeChildren() => Children != null && Children.Count > 0;

        [XmlIgnore] public AppWindowInfo WindowInfo { get; set; }
        [XmlIgnore] public DockItem OpenWith { get; set; }
        [XmlIgnore] public object Data { get; set; }
        [XmlIgnore] public bool ForceNew { get; set; }

        [XmlIgnore] public string ExpandedTarget => Environment.ExpandEnvironmentVariables(Target ?? "").Trim();
        [XmlIgnore] public bool IsUrl => IsWebAddress(ExpandedTarget);

        public DockItem Copy()
        {
            var copy = (DockItem)MemberwiseClone();
            copy.Children = Children.Select(c => c.Copy()).ToList();
            copy.Place = Place?.Copy();
            return copy;
        }

        public static bool IsWebAddress(string text) =>
            text != null && (text.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
                || text.StartsWith("https://", StringComparison.OrdinalIgnoreCase));
    }

    public class DockRule
    {
        [XmlAttribute] public RuleKind Kind { get; set; }
        [XmlAttribute, DefaultValue(false)] public bool Not { get; set; }
        [XmlAttribute] public string Value { get; set; } = "";
        [XmlAttribute, DefaultValue(0x7F)] public int Days { get; set; } = 0x7F;

        public DockRule Clone() => (DockRule)MemberwiseClone();
        public bool Matches(Surroundings now) => Holds(now) != Not;

        private bool Holds(Surroundings now) => Kind switch
        {
            RuleKind.Time => InPeriod(now.Time),
            RuleKind.Program => Parts().Any(p => SameProgram(p, now.Program)),
            RuleKind.Network => Parts().Any(p => now.Networks.Contains(p, StringComparer.OrdinalIgnoreCase)),
            RuleKind.Monitors => int.TryParse(Value, out int count) && now.Monitors == count,
            RuleKind.RemoteDesktop => now.RemoteDesktop,
            RuleKind.Battery => now.Battery,
            RuleKind.FileExists => now.FileExists(Environment.ExpandEnvironmentVariables(Value ?? "").Trim().Trim('"')),
            _ => false
        };

        private IEnumerable<string> Parts() => (Value ?? "").Split(';').Select(p => p.Trim()).Where(p => p.Length > 0);

        private static bool SameProgram(string wanted, string running) =>
            running.Length > 0 && Path.GetFileNameWithoutExtension(wanted)
                .Equals(Path.GetFileNameWithoutExtension(running), StringComparison.OrdinalIgnoreCase);

        private bool InPeriod(DateTime time)
        {
            if (!TryPeriod(Value, out TimeSpan from, out TimeSpan to)) return false;
            bool Day(DayOfWeek d) => (Days & (1 << (int)d)) != 0;
            TimeSpan t = time.TimeOfDay;
            if (from < to) return Day(time.DayOfWeek) && t >= from && t < to;
            return Day(time.DayOfWeek) && t >= from || Day(time.AddDays(-1).DayOfWeek) && t < to;
        }

        public static bool TryPeriod(string text, out TimeSpan from, out TimeSpan to)
        {
            from = to = TimeSpan.Zero;
            string[] p = (text ?? "").Split('-');
            return p.Length == 2
                && TimeSpan.TryParseExact(p[0].Trim(), @"hh\:mm", CultureInfo.InvariantCulture, out from)
                && TimeSpan.TryParseExact(p[1].Trim(), @"hh\:mm", CultureInfo.InvariantCulture, out to);
        }
    }

    public class Surroundings
    {
        public DateTime Time = DateTime.Now;
        public string Program = "";
        public IReadOnlyCollection<string> Networks = Array.Empty<string>();
        public int Monitors = 1;
        public bool RemoteDesktop, Battery;
        public Func<string, bool> FileExists = path => path.Length > 0 && (File.Exists(path) || Directory.Exists(path));
    }

    public class DockPage
    {
        [XmlAttribute] public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
        [XmlAttribute, DefaultValue(0)] public int Keys { get; set; }
        [XmlAttribute, DefaultValue(false)] public bool Win { get; set; }
        [XmlAttribute, DefaultValue(false)] public bool All { get; set; }
        public List<DockRule> Rules { get; set; } = new List<DockRule>();
        public bool ShouldSerializeRules() => Rules != null && Rules.Count > 0;
        public DockItem Root { get; set; } = new DockItem { Kind = ItemKind.Group };
        public DockDesign? Design { get; set; }
        public bool ShouldSerializeDesign() => Design != null;
        public int? Opacity { get; set; }
        public bool ShouldSerializeOpacity() => Design != null && Opacity != null;
        [XmlIgnore] public string Name => Root.Name;
        [XmlIgnore] public bool IsPolicyDock { get; set; }

        public bool Matches(Surroundings now) =>
            Rules.Count > 0 && (All ? Rules.All(r => r.Matches(now)) : Rules.Any(r => r.Matches(now)));
    }

    public class Settings
    {
        public string Language { get; set; } = "";
        public DockShape Shape { get; set; } = DockShape.Circle;
        public int IconSize { get; set; } = 56;
        public int InnerRadius { get; set; } = 120;
        public int IconSpacing { get; set; } = 18;
        public int RingSpacing { get; set; } = 22;
        public int EllipsePercent { get; set; } = 160;
        public bool CounterRotate { get; set; }
        public DockDesign Design { get; set; } = DockDesign.Standard;
        public SystemIconStyle SystemIcons { get; set; } = SystemIconStyle.Auto;
        public LabelMode Labels { get; set; } = LabelMode.Hover;

        public ThemeMode Theme { get; set; } = ThemeMode.System;
        public int BackColorRgb { get; set; } = 0x1B2330;
        public int AccentColorRgb { get; set; } = 0x4CC2FF;
        public int BackOpacity { get; set; } = 90;
        public bool CheckContrast { get; set; } = true;
        public string BackgroundImage { get; set; }

        public List<ShortcutBinding> Shortcuts { get; set; } = new List<ShortcutBinding>();
        public MiddleMouseMode MiddleMouse { get; set; } = MiddleMouseMode.Off;
        public EdgeMode Edge { get; set; } = EdgeMode.Off;
        public int Revision { get; set; } = 4;

        public OpenPosition OpenAt { get; set; } = OpenPosition.Last;
        public int? LastX { get; set; }
        public int? LastY { get; set; }
        public bool ShouldSerializeLastX() => false;
        public bool ShouldSerializeLastY() => false;
        public bool ShowAtStartup { get; set; } = true;

        public bool SwitchToWindow { get; set; } = true;
        public bool HideInFullscreen { get; set; } = true;
        public bool ShowRunning { get; set; } = true;
        public bool BadgeUnread { get; set; } = true;
        public bool BadgeAttention { get; set; } = true;
        public bool BadgeWindows { get; set; } = true;
        public bool ShowPreviews { get; set; }

        public bool HubClock { get; set; }
        public bool HubDate { get; set; }
        public bool HubBattery { get; set; }
        public bool HubNetwork { get; set; }
        public bool HubVolume { get; set; }
        public bool HubWeather { get; set; } = true;
        public bool HubEvent { get; set; } = true;
        public bool AgendaRing { get; set; } = true;
        public int CalendarDays { get; set; } = 2;
        public int ReminderMinutes { get; set; } = 10;
        public bool HubMedia { get; set; } = true;
        public bool Gamepad { get; set; }
        public bool ShowTips { get; set; } = true;

        public bool WheelSwitches { get; set; } = true;
        public bool AutoSwitch { get; set; } = true;
        public int FullHintAt { get; set; }

        public DockLayer Layer { get; set; } = DockLayer.Front;
        public bool HideAfterLaunch { get; set; }
        public bool HideOnFocusLoss { get; set; }
        public bool KeepOnScreen { get; set; } = true;
        public bool Animations { get; set; } = true;
        public OpenStyle Opening { get; set; } = OpenStyle.Grow;
        public AnimationLevel AnimationLevel { get; set; } = AnimationLevel.Normal;
        public bool AnimateTurn { get; set; } = true;
        public bool AnimateHover { get; set; } = true;
        public bool HoverShrinks { get; set; }
        public bool AnimateGlow { get; set; } = true;
        public bool AnimateRoom { get; set; } = true;

        public bool OpenHere { get; set; }
        public bool RunningHere { get; set; }

        public void Normalize()
        {
            if (!L.IsSupported(Language)) Language = "";
            IconSize = Math.Clamp(IconSize, 24, 160);
            InnerRadius = Math.Clamp(InnerRadius, 60, 500);
            IconSpacing = Math.Clamp(IconSpacing, 0, 100);
            RingSpacing = Math.Clamp(RingSpacing, 0, 100);
            EllipsePercent = Math.Clamp(EllipsePercent, 105, 300);
            BackOpacity = Math.Clamp(BackOpacity, 0, 100);
            CalendarDays = Math.Clamp(CalendarDays, 1, 7);
            ReminderMinutes = Math.Clamp(ReminderMinutes, 0, 120);
        }

        [XmlIgnore]
        public bool AlwaysOpen
        {
            get => !HideAfterLaunch && !HideOnFocusLoss;
            set { HideAfterLaunch = HideOnFocusLoss = !value; }
        }

        public Settings WithLabels() { Settings s = Clone(); s.Labels = LabelMode.Always; return s; }
        public Settings Clone() => (Settings)MemberwiseClone();
    }

    [XmlRoot("GirAncora")]
    public class DockConfig
    {
        [XmlAttribute] public string SavedBy { get; set; }
        [XmlAttribute] public string SavedAt { get; set; }
        public Settings Settings { get; set; } = new Settings();
        public DockItem Root { get; set; } = new DockItem { Kind = ItemKind.Group, Name = "Dock" };
        [XmlAttribute, DefaultValue(0)] public int MainKeys { get; set; }
        [XmlAttribute, DefaultValue(false)] public bool MainWin { get; set; }
        public List<DockPage> Docks { get; set; } = new List<DockPage>();
        public bool ShouldSerializeDocks() => Docks != null && Docks.Count > 0;

        [XmlIgnore] public string MainName => string.IsNullOrWhiteSpace(Root.Name) || Root.Name == "Dock" ? L.T("DockMain") : Root.Name;
        [XmlIgnore] public IEnumerable<DockPage> Pages => PolicyStore.Current.OwnDocks ? PolicyStore.Current.Docks.Concat(Docks) : PolicyStore.Current.Docks;
        [XmlIgnore] public string DefaultId => PolicyStore.Current.OwnDocks ? "" : (PolicyStore.Current.Docks.FirstOrDefault()?.Id ?? "");

        public DockItem RootOf(string id) => Pages.FirstOrDefault(d => d.Id == id)?.Root ?? (PolicyStore.Current.OwnDocks ? Root : PolicyStore.Current.Docks.FirstOrDefault()?.Root ?? Root);
        public string NameOf(string id) => Pages.FirstOrDefault(d => d.Id == id)?.Name ?? MainName;
        public List<string> DockIds() => (PolicyStore.Current.OwnDocks ? new[] { "" } : Array.Empty<string>()).Concat(Pages.Select(d => d.Id)).ToList();
    }

    public sealed class MonitorDock
    {
        [XmlAttribute] public string MonitorId { get; set; } = "";
        [XmlAttribute] public string DockId { get; set; } = "";
        [XmlAttribute] public bool Enabled { get; set; } = true;
        [XmlAttribute] public int? X { get; set; }
        [XmlAttribute] public int? Y { get; set; }
    }

    public sealed class MonitorProfile
    {
        [XmlAttribute] public string Name { get; set; } = "";
        [XmlAttribute] public string Signature { get; set; } = "";
        public List<MonitorDock> Docks { get; set; } = new List<MonitorDock>();
    }

    public sealed class LayoutEntry
    {
        [XmlAttribute] public string App { get; set; } = "";
        [XmlAttribute] public string Target { get; set; } = "";
        [XmlAttribute] public string Arguments { get; set; } = "";
        [XmlAttribute] public int Monitor { get; set; }
        [XmlAttribute] public int X { get; set; }
        [XmlAttribute] public int Y { get; set; }
        [XmlAttribute] public int Width { get; set; }
        [XmlAttribute] public int Height { get; set; }
        [XmlAttribute] public bool Maximized { get; set; }
    }

    public sealed class WindowLayout
    {
        [XmlAttribute] public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
        [XmlAttribute] public string Name { get; set; } = "";
        [XmlAttribute] public string MonitorSignature { get; set; } = "";
        [XmlAttribute] public bool AutoApply { get; set; }
        [XmlAttribute] public bool LaunchMissing { get; set; } = true;
        public List<LayoutEntry> Entries { get; set; } = new List<LayoutEntry>();
    }

    public sealed class SearchUse
    {
        [XmlAttribute] public string Key { get; set; } = "";
        [XmlAttribute] public int Count { get; set; }
        [XmlAttribute] public DateTime Last { get; set; }
    }

    public sealed class WeatherPlace
    {
        [XmlAttribute] public string Name { get; set; } = "";
        [XmlAttribute] public string Country { get; set; } = "";
        [XmlAttribute] public double Lat { get; set; }
        [XmlAttribute] public double Lon { get; set; }
    }

    public sealed class CalendarSource
    {
        [XmlAttribute] public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
        [XmlAttribute] public string Name { get; set; } = "";
        [XmlAttribute] public string Url { get; set; } = "";
        [XmlAttribute] public string User { get; set; } = "";
        [XmlAttribute] public string Secret { get; set; } = "";
        [XmlAttribute] public string TrustedCert { get; set; } = "";
        [XmlAttribute] public bool Enabled { get; set; } = true;
    }

    public sealed class TaskListConfig
    {
        [XmlAttribute] public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
        [XmlAttribute] public string Name { get; set; } = "";
        [XmlAttribute] public NotePlace Place { get; set; } = NotePlace.Local;
        [XmlAttribute] public string Url { get; set; } = "";
        [XmlAttribute] public string User { get; set; } = "";
        [XmlAttribute] public string Secret { get; set; } = "";
        [XmlAttribute] public string TrustedCert { get; set; } = "";
    }

    public sealed class AlarmEntry
    {
        [XmlAttribute] public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
        [XmlAttribute] public string Label { get; set; } = "";
        [XmlAttribute] public DateTime TriggerAt { get; set; }
        [XmlAttribute] public bool IsCountdown { get; set; }
        [XmlAttribute] public bool Enabled { get; set; } = true;
    }

    public class LocalState
    {
        public string DataFolder { get; set; }
        public string BackupFolder { get; set; }
        public int? LastX { get; set; }
        public int? LastY { get; set; }
        public MonitorMode Monitors { get; set; }
        public List<MonitorDock> MonitorDocks { get; set; } = new List<MonitorDock>();
        public List<MonitorProfile> MonitorProfiles { get; set; } = new List<MonitorProfile>();
        public List<string> MonitorsSeen { get; set; } = new List<string>();
        public List<WindowLayout> Layouts { get; set; } = new List<WindowLayout>();
        public List<SearchUse> SearchUses { get; set; } = new List<SearchUse>();
        public string ActiveDock { get; set; }
        public string KnownHash { get; set; }
        public bool Unsaved { get; set; }

        public bool SetupDone { get; set; }
        public bool? CheckUpdates { get; set; }
        public bool? CurrencyRates { get; set; }
        public DateTime LastRates { get; set; }
        public string TourSeen { get; set; }
        public int TipsShown { get; set; }
        public DateTime LastTip { get; set; }
        public DateTime LastCheck { get; set; }
        public DateTime LastNotice { get; set; }
        public string LatestVersion { get; set; }
        public string NotifiedVersion { get; set; }

        public bool? WeatherOn { get; set; }
        public bool WeatherAuto { get; set; }
        public WeatherPlace Place { get; set; }
        public DateTime WeatherNext { get; set; }
        public string WeatherModified { get; set; }
        public List<CalendarSource> Calendars { get; set; } = new List<CalendarSource>();

        public NotePlace NotePlace { get; set; }
        public string NoteServer { get; set; }
        public string NoteUser { get; set; }
        public string NoteSecret { get; set; }
        public string NoteTrusted { get; set; }

        public List<TaskListConfig> TaskLists { get; set; } = new List<TaskListConfig>();
        public string TaskList { get; set; }
        public bool TaskReminders { get; set; } = true;
        public DateTime TasksChecked { get; set; }
        public List<AlarmEntry> Alarms { get; set; } = new List<AlarmEntry>();

        [XmlIgnore] public static bool Portable { get; } = Directory.Exists(Path.Combine(AppContext.BaseDirectory, "Data"));
        [XmlIgnore] public static string Folder { get; private set; } = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GirAncora");
        private static string FilePath => Path.Combine(Folder, "Local.xml");
        public static LocalState Current { get; private set; } = new LocalState();

        public static void Initialize(string localFolder)
        {
            Folder = Portable ? Path.Combine(AppContext.BaseDirectory, "Data") : localFolder;
            Current = Load();
        }

        private static LocalState Load()
        {
            try
            {
                if (File.Exists(FilePath))
                {
                    using var reader = new StreamReader(FilePath, Encoding.UTF8);
                    return (LocalState)new XmlSerializer(typeof(LocalState)).Deserialize(reader) ?? new LocalState();
                }
            }
            catch { }
            return new LocalState();
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(Folder);
                string temp = FilePath + ".tmp";
                using (var writer = new StreamWriter(temp, false, new UTF8Encoding(false)))
                    new XmlSerializer(typeof(LocalState)).Serialize(writer, this);
                File.Move(temp, FilePath, true);
            }
            catch { }
        }
    }
}
