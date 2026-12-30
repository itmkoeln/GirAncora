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
    public enum ItemKind { Shortcut, Group, LiveFolder, Sequence, System, /* nur zur Laufzeit: */ Window, WindowList, Answer, Info, InfoList, /* wieder gespeichert: Lücke oder Trennlinie */ Gap }
    public enum DockShape { Circle, Ellipse, Spiral, Half, CoverFlow, Honeycomb, Square, Quarter, Bar }
    /// <summary>Was ein Klick auf die Mitte tut.</summary>
    public enum HubAction { Auto, Search, NextDock, Settings, Overview, Nothing }
    public enum HubWheel { Rotate, Volume, Docks }
    public enum DockSide { Up, Right, Down, Left }
    /// <summary>Bewegter Hintergrund der Dockfläche.</summary>
    public enum LiveBack { None, Gradient, Stars, Waves, NeonGrid, Music, Cover }
    /// <summary>Einheitliche Symbole statt der mitgebrachten.</summary>
    public enum IconPack { None, Lines, Flat, Glass, Pixel, /* wie das Design */ System }
    /// <summary>Gesture: Taste halten, Richtung ziehen, loslassen; ein kurzer Klick bleibt ein normaler Mittelklick.</summary>
    public enum MiddleMouseMode { Off, Plain, WithCtrl, Gesture }
    public enum EdgeMode { Off, Left, Right, Top, Bottom, Any }
    public enum ThemeMode { System, Dark, Light, Custom }
    /// <summary>Front: über allen Fenstern. Desktop: hinter den Fenstern, vor dem Hintergrundbild.</summary>
    public enum DockLayer { Front, Desktop }
    public enum OpenPosition { Last, Mouse, Center }
    /// <summary>Wie das Dock auf- und zugeht.</summary>
    public enum OpenStyle { Grow, Fan, Design, Spiral, Iris, Cards }
    /// <summary>Quick: kurz ausblenden. Reverse: wie beim Öffnen, rückwärts.</summary>
    public enum CloseStyle { Quick, Reverse, Vortex, Fall }
    /// <summary>Was das Symbol beim Klick tut.</summary>
    public enum ClickStyle { Wave, Sparks, Snap, None }
    /// <summary>Bewegung beim Wechsel zu einem anderen Dock.</summary>
    public enum DockTurn { Grow, Slide, Flip, Cube }
    public enum AnimationLevel { Subtle, Normal, Lively }
    /// <summary>Kleine Bewegung des Symbols, wenn der Zeiger darauf kommt.</summary>
    public enum HoverMotion { None, Wiggle, Bounce, Turn }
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
        /// <summary>Gruppe: öffnet sich erst nach Windows Hello oder Kennwort.</summary>
        [XmlAttribute, DefaultValue(false)] public bool Locked { get; set; }
        /// <summary>Zweites Ziel bei Strg+Klick und bei Klick mit der mittleren Taste.</summary>
        public string CtrlTarget { get; set; }
        public string MiddleTarget { get; set; }
        /// <summary>Kleines Zeichen am Symbol, höchstens vier Buchstaben oder ein Emoji.</summary>
        [XmlAttribute] public string Badge { get; set; }
        /// <summary>Link in diesem Browser und Profil öffnen, z. B. "Chrome|Default".</summary>
        [XmlAttribute] public string Browser { get; set; }
        /// <summary>Webseite als eigenes Fenster ohne Adressleiste öffnen.</summary>
        [XmlAttribute, DefaultValue(false)] public bool WebWindow { get; set; }
        /// <summary>Als anderer Benutzer starten; Windows fragt nach Name und Kennwort.</summary>
        [XmlAttribute, DefaultValue(false)] public bool AsUser { get; set; }
        /// <summary>Gruppe oder Ordner als Liste statt als Ring öffnen.</summary>
        [XmlAttribute, DefaultValue(false)] public bool AsList { get; set; }
        /// <summary>Farbe hinter den Symbolen einer Gruppe, "#RRGGBB".</summary>
        [XmlAttribute] public string Tint { get; set; }
        /// <summary>Im Gästemodus sichtbar.</summary>
        [XmlAttribute, DefaultValue(false)] public bool ForGuests { get; set; }
        /// <summary>Auch im Mini-Dock am Bildschirmrand.</summary>
        [XmlAttribute, DefaultValue(false)] public bool Mini { get; set; }
        /// <summary>Server: "name:Port", dessen Erreichbarkeit das Dock anzeigt.</summary>
        [XmlAttribute] public string Check { get; set; }
        /// <summary>Server-Ansicht: Standort oder Kunde und eine Notiz (unverschlüsselt).</summary>
        [XmlAttribute] public string Site { get; set; }
        [XmlAttribute] public string Note { get; set; }
        /// <summary>Nur vergeben, wenn etwas auf diesen Eintrag verweist.</summary>
        [XmlAttribute] public string Uid { get; set; }
        /// <summary>Nur zeigen, wenn eine dieser Bedingungen (oder alle) zutrifft.</summary>
        public List<DockRule> Rules { get; set; }
        public bool ShouldSerializeRules() { return Rules != null && Rules.Count > 0; }
        [XmlAttribute, DefaultValue(false)] public bool RulesAll { get; set; }
        /// <summary>Aus einer fremden Datei und noch nie gestartet: nichts übers Netz nachladen.</summary>
        [XmlAttribute, DefaultValue(false)] public bool Foreign { get; set; }
        /// <summary>Schritt eines Ablaufs: so viele Sekunden vorher warten.</summary>
        [XmlAttribute, DefaultValue(0)] public int Delay { get; set; }
        /// <summary>Zuletzt benutzte Dateien dieses Programms nicht zeigen.</summary>
        [DefaultValue(false)] public bool HideRecent { get; set; }
        /// <summary>Ablauf: auch starten, was schon läuft.</summary>
        [DefaultValue(false)] public bool StartAgain { get; set; }
        /// <summary>Fester Platz des Fensters beim Start; null = das Programm entscheidet.</summary>
        public WindowPlace Place { get; set; }
        public List<DockItem> Children { get; set; } = new List<DockItem>();
        public bool ShouldSerializeChildren() { return Children != null && Children.Count > 0; }

        /// <summary>Nur bei Kind = Window: das Fenster, zu dem gewechselt wird.</summary>
        [XmlIgnore] public IntPtr Window { get; set; }
        /// <summary>Vorschau des Fensters im Fensterring.</summary>
        [XmlIgnore] public System.Drawing.Bitmap Preview { get; set; }
        /// <summary>Datei aus der Liste eines Programms: damit öffnen.</summary>
        [XmlIgnore] public DockItem OpenWith { get; set; }
        /// <summary>Kind = Info: Tag der Vorhersage oder Termin.</summary>
        [XmlIgnore] internal object Data { get; set; }
        /// <summary>Gelesener Inhalt eines Ordners; null = noch nicht.</summary>
        [XmlIgnore] internal List<DockItem> Loaded { get; set; }
        /// <summary>Immer neu starten, auch wenn schon ein Fenster offen ist.</summary>
        [XmlIgnore] public bool ForceNew { get; set; }

        [XmlIgnore] public string ExpandedTarget => Environment.ExpandEnvironmentVariables(Target ?? "").Trim();
        [XmlIgnore] public bool IsUrl => IsWebAddress(ExpandedTarget);

        public DockItem Copy()
        {
            var copy = (DockItem)MemberwiseClone();
            copy.Children = Children.Select(c => c.Copy()).ToList();
            copy.Place = Place?.Copy();
            copy.Rules = Rules?.Select(r => r.Clone()).ToList();
            return copy;
        }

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
        /// <summary>girancora://-Links annehmen.</summary>
        public bool OpenLinks { get; set; }
        /// <summary>Hinweise als eigenes Fenster im Stil des Docks statt als Meldung von Windows.</summary>
        public bool OwnNotices { get; set; }
        /// <summary>Schrift der Beschriftungen in Prozent.</summary>
        public int LabelPercent { get; set; } = 100;
        /// <summary>Fenster und Menüs links neben dem Dock öffnen, damit die linke Hand sie nicht verdeckt.</summary>
        public bool LeftHanded { get; set; }
        /// <summary>Symbole wandern langsam um die Mitte, solange niemand das Dock benutzt.</summary>
        public bool Orbit { get; set; }
        /// <summary>Das Dock pendelt beim Verschieben und gibt weich nach.</summary>
        public bool Swing { get; set; }
        public bool HandCursor { get; set; }
        /// <summary>Ordner mit eigenen Klängen: open.wav, close.wav, click.wav, turn.wav, timer.wav, start.wav.</summary>
        public string SoundFolder { get; set; }
        /// <summary>Eigenes Bild oder Logo in der Mitte.</summary>
        public string HubImage { get; set; }
        public HubAction HubClick { get; set; }
        public HubWheel HubWheel { get; set; }
        /// <summary>Nächste fällige Aufgabe in der Mitte.</summary>
        public bool HubTask { get; set; }
        /// <summary>Gruppen öffnen sich, wenn die Maus kurz darauf ruht.</summary>
        public bool GroupHover { get; set; }
        /// <summary>Beim Schweben über einem Programm: Fenster, Dateien und Aufgaben daneben.</summary>
        public bool HoverFan { get; set; }
        /// <summary>Rechte Maustaste aus der Mitte zu einem Symbol ziehen startet es.</summary>
        public bool FlickLaunch { get; set; }
        /// <summary>Ruht die Maus so viele Zehntelsekunden auf einem Symbol, gilt das als Klick; 0 = aus.</summary>
        public int DwellClick { get; set; }
        /// <summary>Dock und Symbole lassen sich nicht mehr versehentlich verschieben.</summary>
        public bool DockLocked { get; set; }
        public int IconSize { get; set; } = 56;
        public int InnerRadius { get; set; } = 120;
        public int IconSpacing { get; set; } = 18;
        public int RingSpacing { get; set; } = 22;
        public int EllipsePercent { get; set; } = 160;
        /// <summary>Halbkreis: wohin er zeigt.</summary>
        public DockSide HalfSide { get; set; } = DockSide.Up;
        /// <summary>Größe des Docks, wenn es mit dem Finger bedient wird, in Prozent.</summary>
        public int TouchPercent { get; set; } = 100;
        public LiveBack LiveBack { get; set; } = LiveBack.None;
        public IconPack IconPack { get; set; } = IconPack.None;
        /// <summary>Fenster und Menüs bleiben modern, auch wenn das Design eigene hat.</summary>
        public bool PlainWindows { get; set; }
        public bool CounterRotate { get; set; }
        /// <summary>Auch eigene Designs (ab 1000). In der Datei stehen Vorlage und Nummer getrennt, damit ältere Versionen die Vorlage zeigen.</summary>
        [XmlIgnore] public DockDesign Design { get => OwnDesign > 0 ? (DockDesign)(OwnDesigns.First + OwnDesign) : DesignBase; set { OwnDesign = OwnDesigns.Is(value) ? (int)value - OwnDesigns.First : 0; DesignBase = OwnDesigns.BaseOf(value); } }
        [XmlElement("Design")] public DockDesign DesignBase { get; set; } = DockDesign.Standard;
        [DefaultValue(0)] public int OwnDesign { get; set; }
        [XmlArray("OwnDesigns"), XmlArrayItem("OwnDesign")] public List<OwnDesign> OwnDesignList { get; set; } = new List<OwnDesign>();
        public bool ShouldSerializeOwnDesignList() { return OwnDesignList.Count > 0; }
        /// <summary>Aussehen der Systemaktionen.</summary>
        public SystemIconStyle SystemIcons { get; set; } = SystemIconStyle.Auto;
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

        /// <summary>Ab welcher Stufe des DWD gewarnt wird: 1 Wetterwarnung bis 4 extremes Unwetter.</summary>
        public int StormLevel { get; set; } = 3;
        /// <summary>Stufe 4 auch bei "Nicht stören" melden.</summary>
        public bool QuietStorm { get; set; }
        /// <summary>Kürzel des Bundeslands; leer = keine Feiertage.</summary>
        public string HolidayState { get; set; } = "";
        public bool SchoolBreaks { get; set; }
        public List<Birthday> Birthdays { get; set; } = new List<Birthday>();
        public bool ShouldSerializeBirthdays() { return Birthdays.Count > 0; }
        public bool BirthdayNotice { get; set; } = true;
        /// <summary>Zusätzlich so viele Tage vorher; 0 = nur am Tag selbst.</summary>
        public int BirthdayAhead { get; set; }
        public bool RestartNotice { get; set; }

        /// <summary>Nach so vielen Tagen fällt etwas aus dem Ablagefach; 0 = nie.</summary>
        public int ShelfDays { get; set; } = 7;

        // Stimmung
        public NightBy NightBy { get; set; } = NightBy.Time;
        public string NightTime { get; set; } = "20:00-07:00";
        public bool NightSwitch { get; set; }
        /// <summary>Als Zahl, damit auch eigene Designs (ab 1000) hineinpassen.</summary>
        public int NightDesignId { get; set; } = (int)DockDesign.Glow;
        [XmlIgnore] public DockDesign NightDesign { get => (DockDesign)NightDesignId; set => NightDesignId = (int)value; }
        public int NightOpacity { get; set; } = 92;
        public bool Seasons { get; set; }
        public int SeasonStrength { get; set; } = 2;
        /// <summary>Abgewählte Anlässe, durch Semikolon getrennt.</summary>
        public string SeasonsOff { get; set; }
        public bool Sounds { get; set; }
        /// <summary>Kurze Melodie beim Programmstart, passend zum Design.</summary>
        public bool StartSound { get; set; }
        /// <summary>Startbild im gewählten Design.</summary>
        public bool Splash { get; set; }
        /// <summary>Altes und neues Design blenden ineinander über.</summary>
        public bool DesignFade { get; set; }
        /// <summary>Suche: Befehle und Einstellungsseiten, Websuche mit Kürzeln, Kontakte, Emojis.</summary>
        public bool SearchCommands { get; set; }
        public bool SearchWeb { get; set; }
        public string WebShortcuts { get; set; }
        public bool SearchContacts { get; set; }
        public bool SearchEmoji { get; set; }
        public HoverMotion HoverMotion { get; set; } = HoverMotion.None;
        public int SoundVolume { get; set; } = 40;

        /// <summary>Weltuhr.</summary>
        public List<ClockPlace> Clocks { get; set; } = new List<ClockPlace>();
        public bool ShouldSerializeClocks() { return Clocks.Count > 0; }
        /// <summary>Niedrigsten Akkustand der Geräte in der Mitte zeigen und bei wenig Akku Bescheid sagen (Prozent, 0 = nicht).</summary>
        public bool HubDevices { get; set; }
        public bool DeviceWarn { get; set; }
        public int DeviceWarnAt { get; set; } = 15;

        /// <summary>Nicht stören: Zeitplan "22:00-07:00", Tage als Bits (Bit 0 = Sonntag).</summary>
        public bool QuietSchedule { get; set; }
        public string QuietTime { get; set; } = "22:00-07:00";
        public int QuietDays { get; set; } = 127;
        public bool QuietInEvents { get; set; }
        public bool QuietWithWindows { get; set; }

        public int PomoWork { get; set; } = 25;
        public int PomoShort { get; set; } = 5;
        public int PomoLong { get; set; } = 15;
        public int PomoRounds { get; set; } = 4;
        public bool PomoQuiet { get; set; }
        public bool PomoDim { get; set; }
        /// <summary>Nach so vielen Minuten Arbeit an eine Pause erinnern; 0 = nicht.</summary>
        public int BreakEvery { get; set; }

        public bool DimFullscreen { get; set; }
        public int DimLevel { get; set; } = 70;

        public OpenPosition OpenAt { get; set; } = OpenPosition.Last;
        /// <summary>Bis 1.4 stand die Position hier; seit 1.5 gilt sie je PC und liegt in LocalState.</summary>
        public int? LastX { get; set; }
        public int? LastY { get; set; }
        public bool ShouldSerializeLastX() { return false; }
        public bool ShouldSerializeLastY() { return false; }
        /// <summary>Beim Start mit Windows gleich anzeigen statt nur im Infobereich.</summary>
        public bool ShowAtStartup { get; set; } = true;

        /// <summary>Klick auf ein laufendes Programm wechselt zu dessen Fenster.</summary>
        public bool SwitchToWindow { get; set; } = true;
        /// <summary>Bei Präsentationen, Videos und Spielen ausblenden.</summary>
        public bool HideInFullscreen { get; set; } = true;
        /// <summary>Punkt unter Programmen, die gerade laufen.</summary>
        public bool ShowRunning { get; set; } = true;
        /// <summary>Ungelesenes aus dem Fenstertitel als Zahl am Symbol.</summary>
        public bool BadgeUnread { get; set; } = true;
        /// <summary>Hinweis am Symbol, wenn das Programm in der Taskleiste blinkt.</summary>
        public bool BadgeAttention { get; set; } = true;
        /// <summary>Ab zwei Fenstern deren Zahl statt der Punkte.</summary>
        public bool BadgeWindows { get; set; } = true;
        /// <summary>Kleine Bilder der Fenster im Fensterring.</summary>
        public bool ShowPreviews { get; set; }
        // Anzeigen in der Mitte
        public bool HubClock { get; set; }
        public bool HubDate { get; set; }
        public bool HubBattery { get; set; }
        public bool HubNetwork { get; set; }
        public bool HubVolume { get; set; }
        public bool HubWeather { get; set; } = true;
        /// <summary>Uhrzeit des nächsten Termins.</summary>
        public bool HubEvent { get; set; } = true;
        /// <summary>Klick auf Wetter oder Kalender: Ring statt Fenster.</summary>
        public bool AgendaRing { get; set; } = true;
        /// <summary>Termine für so viele Tage zeigen, 1 = nur heute.</summary>
        public int CalendarDays { get; set; } = 2;
        /// <summary>Minuten vor einem Termin erinnern; 0 = nie.</summary>
        public int ReminderMinutes { get; set; } = 10;
        /// <summary>Titel und Tasten, solange etwas spielt.</summary>
        public bool HubMedia { get; set; } = true;
        public bool Gamepad { get; set; }
        /// <summary>Ab und zu einen Tipp zeigen.</summary>
        public bool ShowTips { get; set; } = true;

        /// <summary>Mausrad auf der Mitte wechselt das Dock (nur bei mehreren).</summary>
        public bool WheelSwitches { get; set; } = true;
        /// <summary>Docks nach ihren Bedingungen umschalten.</summary>
        public bool AutoSwitch { get; set; } = true;
        /// <summary>Zahl der Einträge, ab der erneut auf ein volles Dock hingewiesen wird.</summary>
        public int FullHintAt { get; set; }

        /// <summary>Wo das dauerhaft offene Dock liegt.</summary>
        public DockLayer Layer { get; set; } = DockLayer.Front;

        // Beides aus: Das Dock bleibt dauerhaft offen.
        public bool HideAfterLaunch { get; set; }
        public bool HideOnFocusLoss { get; set; }
        public bool KeepOnScreen { get; set; } = true;
        public bool Animations { get; set; } = true;
        public OpenStyle Opening { get; set; } = OpenStyle.Grow;
        public CloseStyle Closing { get; set; } = CloseStyle.Quick;
        public ClickStyle ClickStyle { get; set; } = ClickStyle.Wave;
        public DockTurn DockTurn { get; set; } = DockTurn.Grow;
        /// <summary>In der letzten Stunde des Jahres zählt die Mitte herunter, um Mitternacht gibt es ein kurzes Feuerwerk.</summary>
        public bool NewYearShow { get; set; } = true;
        public AnimationLevel AnimationLevel { get; set; } = AnimationLevel.Normal;
        /// <summary>Drehen mit Schwung und Nachfedern.</summary>
        public bool AnimateTurn { get; set; } = true;
        /// <summary>Symbol wächst unter der Maus.</summary>
        public bool AnimateHover { get; set; } = true;
        /// <summary>Statt zu wachsen, wird das Symbol unter der Maus leicht kleiner, wie eingedrückt.</summary>
        public bool HoverShrinks { get; set; }
        public bool AnimateGlow { get; set; } = true;
        /// <summary>Nachbarn rücken zur Seite.</summary>
        public bool AnimateRoom { get; set; } = true;

        /// <summary>Abgeschaltete Funktionen mit ";" getrennt, siehe Features.</summary>
        public string FeaturesOff { get; set; }
        /// <summary>Selbst zusammengestellte Rechtsklick-Menüs, siehe MenuChoice; null = wie gewohnt.</summary>
        public string ItemMenu { get; set; }
        public string DockMenu { get; set; }

        // Laufwerke; ab Werk zeigt das Dock keine.
        public bool UsbAppears { get; set; }
        /// <summary>Dock für eingesteckte Laufwerke; leer = Standard-Dock.</summary>
        public string UsbDock { get; set; }
        public DriveClick DriveClick { get; set; } = DriveClick.Explorer;
        /// <summary>Warnen, wenn weniger als so viel Prozent frei sind; 0 = nie.</summary>
        public int DriveWarn { get; set; } = 10;
        public bool HideFixedDrives { get; set; } = true;
        public bool HideEmptyCards { get; set; } = true;
        public bool HideEmptyDiscs { get; set; } = true;
        public bool HideFloppy { get; set; } = true;
        public bool HideDisconnected { get; set; } = true;
        /// <summary>Freigaben ohne Buchstaben, mit ";" getrennt.</summary>
        public string NetShares { get; set; }
        /// <summary>Nur für Vorgaben: Buchstaben oder Freigaben, die nie erscheinen, mit ";" getrennt.</summary>
        public string HiddenDrives { get; set; }
        public List<DriveRule> DriveRules { get; set; } = new List<DriveRule>();
        public bool ShouldSerializeDriveRules() { return DriveRules.Count > 0; }

        /// <summary>Neue Fenster auf den Monitor holen, auf dem das Dock liegt.</summary>
        public bool OpenHere { get; set; }
        /// <summary>Punkte und Fensterwahl nur für Fenster auf dem Monitor des Docks.</summary>
        public bool RunningHere { get; set; }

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
            CalendarDays = Clamp(CalendarDays, 1, 7);
            ReminderMinutes = Clamp(ReminderMinutes, 0, 120);
            DriveWarn = Clamp(DriveWarn, 0, 90);
        }

        [XmlIgnore] public bool AlwaysOpen
        {
            get => !HideAfterLaunch && !HideOnFocusLoss;
            set { HideAfterLaunch = HideOnFocusLoss = !value; }
        }

        public Settings WithLabels() { Settings s = Clone(); s.Labels = LabelMode.Always; return s; }
        public Settings Clone() { var s = (Settings)MemberwiseClone(); s.DriveRules = DriveRules.Select(r => new DriveRule { Id = r.Id, Name = r.Name, Show = r.Show, Seen = r.Seen, Run = r.Run, BackupDays = r.BackupDays }).ToList(); return s; }
        private static int Clamp(int v, int min, int max) { return Math.Max(min, Math.Min(max, v)); }
    }

    [XmlRoot("GirAncora")]
    public class DockConfig
    {
        /// <summary>PC und Zeitpunkt (UTC) der letzten Änderung, für die Rückfrage bei Konflikten.</summary>
        [XmlAttribute] public string SavedBy { get; set; }
        [XmlAttribute] public string SavedAt { get; set; }
        [XmlIgnore] public string SavedAtLocal => DateTime.TryParse(SavedAt, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal, out DateTime t) ? t.ToLocalTime().ToString("g") : "";

        public Settings Settings { get; set; } = new Settings();
        /// <summary>Das Standard-Dock.</summary>
        public DockItem Root { get; set; } = new DockItem { Kind = ItemKind.Group, Name = "Dock" };
        /// <summary>Taste, die das Standard-Dock direkt zeigt; 0 = keine.</summary>
        [XmlAttribute, DefaultValue(0)] public int MainKeys { get; set; }
        [XmlAttribute, DefaultValue(false)] public bool MainWin { get; set; }
        /// <summary>Weitere Docks; bei der Automatik gewinnt das oberste passende.</summary>
        public List<DockPage> Docks { get; set; } = new List<DockPage>();
        public bool ShouldSerializeDocks() { return Docks != null && Docks.Count > 0; }

        [XmlIgnore] internal Shortcut MainShortcut { get => new Shortcut((Keys)MainKeys, MainWin); set { MainKeys = (int)value.Keys; MainWin = value.Win; } }
        [XmlIgnore] public string MainName => string.IsNullOrWhiteSpace(Root.Name) || Root.Name == "Dock" ? L.T("DockMain") : Root.Name;
        [XmlIgnore] public IEnumerable<DockItem> Roots => new[] { Root }.Concat(Docks.Select(d => d.Root));

        /// <summary>Alle zusätzlichen Docks, die der Firma zuerst.</summary>
        [XmlIgnore] public IEnumerable<DockPage> Pages => Policy.Current.OwnDocks ? Policy.Current.Docks.Concat(Docks) : Policy.Current.Docks;
        /// <summary>Alles, was der Benutzer sehen kann.</summary>
        [XmlIgnore] public IEnumerable<DockItem> VisibleRoots => (Policy.Current.OwnDocks ? new[] { Root } : new DockItem[0]).Concat(Pages.Select(d => d.Root));
        /// <summary>Dock, das ohne Wahl und ohne passende Bedingung erscheint.</summary>
        [XmlIgnore] public string DefaultId => Policy.Current.OwnDocks ? "" : Policy.Current.Docks[0].Id;

        /// <summary>Wurzel eines Docks; "" oder unbekannt = Standard-Dock.</summary>
        public DockItem RootOf(string id) { return Pages.FirstOrDefault(d => d.Id == id)?.Root ?? (Policy.Current.OwnDocks ? Root : Policy.Current.Docks[0].Root); }
        public string NameOf(string id) { return Pages.FirstOrDefault(d => d.Id == id)?.Name ?? MainName; }
        public List<string> DockIds() { return (Policy.Current.OwnDocks ? new[] { "" } : new string[0]).Concat(Pages.Select(d => d.Id)).ToList(); }

        /// <summary>Passt Dateien älterer Versionen einmalig an und liefert deren Stand; 4 = aktuell.</summary>
        public int Upgrade()
        {
            int before = Settings.Revision;
            // Bis 1.0.0 waren beide Ausblende-Optionen an; ab 1.1.0 bleibt das Dock standardmäßig offen.
            if (before < 2) Settings.AlwaysOpen = true;
            // 1.3.0: Windows Terminal ergänzen, falls installiert und noch nicht im Dock
            if (before < 3) DefaultItems.AddTerminal(Root);
            LocalState local = LocalState.Current;
            if (local.LastX == null && Settings.LastX != null) { local.LastX = Settings.LastX; local.LastY = Settings.LastY; local.Save(); }
            Settings.Revision = 4; // 1.9.1: neue Tasten, siehe TrayApp
            return before;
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
