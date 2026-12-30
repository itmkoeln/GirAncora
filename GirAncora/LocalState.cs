using System;
using System.IO;
using System.Text;
using System.Xml.Serialization;

namespace GirAncora
{
    /// <summary>
    /// Was nur für diesen PC gilt und nie mit anderen geteilt wird: Position, Ordner, Update-Prüfung.
    /// Liegt in %LOCALAPPDATA%\GirAncora, im portablen Betrieb im Ordner Data.
    /// </summary>
    public class LocalState
    {
        /// <summary>Selbst gewählter Datenordner (z. B. in OneDrive); leer = Standard.</summary>
        public string DataFolder { get; set; }
        /// <summary>Selbst gewählter Ordner für Sicherungen; leer = nur der interne.</summary>
        public string BackupFolder { get; set; }
        public int? LastX { get; set; }
        public int? LastY { get; set; }
        /// <summary>Griff am Bildschirmrand und seine Stelle entlang des Rands, 0 bis 1. Je PC, denn nur das Tablet braucht ihn.</summary>
        public EdgeMode Grip { get; set; }
        public double GripAt { get; set; } = 0.5;
        /// <summary>Mini-Dock: Rand, Stelle entlang des Rands (0 bis 1) und Monitor. Je PC.</summary>
        public EdgeMode Mini { get; set; }
        public double MiniAt { get; set; } = 0.5;
        public string MiniScreen { get; set; }
        /// <summary>Docks auf mehreren Monitoren.</summary>
        public MonitorMode Monitors { get; set; }
        public System.Collections.Generic.List<MonitorDock> MonitorDocks { get; set; } = new System.Collections.Generic.List<MonitorDock>();
        public System.Collections.Generic.List<MonitorProfile> MonitorProfiles { get; set; } = new System.Collections.Generic.List<MonitorProfile>();
        /// <summary>Zuletzt angeschlossene Monitore.</summary>
        public System.Collections.Generic.List<string> MonitorsSeen { get; set; } = new System.Collections.Generic.List<string>();
        /// <summary>Gespeicherte Anordnungen der Fenster.</summary>
        public System.Collections.Generic.List<WindowLayout> Layouts { get; set; } = new System.Collections.Generic.List<WindowLayout>();
        /// <summary>"Wenn … dann …"; je PC wie die Layouts.</summary>
        public System.Collections.Generic.List<AutoRule> AutoRules { get; set; } = new System.Collections.Generic.List<AutoRule>();
        public System.Collections.Generic.List<SearchUse> SearchUses { get; set; } = new System.Collections.Generic.List<SearchUse>();
        /// <summary>Starts über GirAncora für den Ring "Meistbenutzt".</summary>
        public System.Collections.Generic.List<ItemUse> ItemUses { get; set; } = new System.Collections.Generic.List<ItemUse>();
        /// <summary>Ordner der Ablage auf allen PCs; null = nur hier.</summary>
        public string SharedShelf { get; set; }
        /// <summary>Beiseitegelegte Fenster.</summary>
        public System.Collections.Generic.List<AsideWindow> Aside { get; set; } = new System.Collections.Generic.List<AsideWindow>();
        /// <summary>Starts samt Umständen für den Ring "Jetzt passend".</summary>
        public System.Collections.Generic.List<SuitedItem> SuitedItems { get; set; } = new System.Collections.Generic.List<SuitedItem>();
        /// <summary>Ordner, deren Unterordner der Ring "Projekte" zeigt.</summary>
        public System.Collections.Generic.List<string> ProjectFolders { get; set; } = new System.Collections.Generic.List<string>();
        /// <summary>Browser und Profile, deren Lesezeichen nicht gezeigt werden.</summary>
        /// <summary>Angaben der Mini-Helfer, etwa gewählte Dienste.</summary>
        public System.Collections.Generic.List<GadgetNote> GadgetNotes { get; set; } = new System.Collections.Generic.List<GadgetNote>();
        /// <summary>vCard-Datei oder Ordner damit für die Suche nach Kontakten.</summary>
        public string ContactsPath { get; set; }
        /// <summary>Einstellungen, die auf der Übersicht oben stehen, und die zuletzt geänderten.</summary>
        public System.Collections.Generic.List<string> FavoriteSettings { get; set; } = new System.Collections.Generic.List<string>();
        public System.Collections.Generic.List<string> RecentSettings { get; set; } = new System.Collections.Generic.List<string>();
        public System.Collections.Generic.List<string> BookmarksOff { get; set; } = new System.Collections.Generic.List<string>();
        /// <summary>Zuletzt gezeigtes Dock; leer = Standard-Dock.</summary>
        public string ActiveDock { get; set; }
        /// <summary>Prüfsumme des Stands, den dieser PC zuletzt gelesen oder geschrieben hat.</summary>
        public string KnownHash { get; set; }
        /// <summary>Änderungen liegen nur im Zwischenspeicher, weil der Datenordner nicht erreichbar war.</summary>
        public bool Unsaved { get; set; }

        /// <summary>Die Einrichtung wurde gezeigt.</summary>
        public bool SetupDone { get; set; }
        /// <summary>null = noch nicht gefragt, dann wird auch nicht geprüft.</summary>
        public bool? CheckUpdates { get; set; }
        /// <summary>Wechselkurse der EZB laden; null = noch nicht gefragt.</summary>
        public bool? CurrencyRates { get; set; }
        public DateTime LastRates { get; set; }
        /// <summary>Zuletzt gezeigte Tour; null = noch keine.</summary>
        public string TourSeen { get; set; }
        /// <summary>Zuletzt gezeigte Auswahl der Funktionen; null = noch keine.</summary>
        public string FeaturesSeen { get; set; }
        public int TipsShown { get; set; }
        public DateTime LastTip { get; set; }
        public DateTime LastCheck { get; set; }
        public DateTime LastNotice { get; set; }
        public string LatestVersion { get; set; }
        /// <summary>Durch ein Update ersetzte EXE, die beim nächsten Start gelöscht wird.</summary>
        public string OldExe { get; set; }
        public string NotifiedVersion { get; set; }

        public System.Collections.Generic.List<ShelfEntry> Shelf { get; set; } = new System.Collections.Generic.List<ShelfEntry>();
        /// <summary>Zustimmung: Ort an den Deutschen Wetterdienst schicken.</summary>
        public bool StormsOn { get; set; }
        public System.Collections.Generic.List<SchoolBreak> Breaks { get; set; } = new System.Collections.Generic.List<SchoolBreak>();
        public string BreaksFor { get; set; }
        public DateTime BreaksNext { get; set; }
        public DateTime BirthdaysTold { get; set; }
        public DateTime RestartTold { get; set; }
        public System.Collections.Generic.List<DriveSeen> DrivesSeen { get; set; } = new System.Collections.Generic.List<DriveSeen>();
        public bool WallpaperOn { get; set; }
        public System.Collections.Generic.List<MonitorWallpaper> Wallpapers { get; set; } = new System.Collections.Generic.List<MonitorWallpaper>();

        /// <summary>Nicht stören bis (UTC); Skip: Automatik bis dahin aufgehoben.</summary>
        public DateTime? QuietUntil { get; set; }
        public DateTime? QuietSkip { get; set; }
        public Pomodoro.Phase PomoPhase { get; set; }
        public DateTime PomoEnd { get; set; }
        /// <summary>Restsekunden in der Pause; 0 = läuft.</summary>
        public int PomoLeft { get; set; }
        public int PomoRound { get; set; }

        /// <summary>Server auch prüfen, wenn kein Dock sie zeigt und niemand am PC ist.</summary>
        public bool WatchServers { get; set; }

        /// <summary>Wetter laden; null = noch nicht gefragt.</summary>
        public bool? WeatherOn { get; set; }
        /// <summary>Ort von Windows statt selbst gewählt.</summary>
        public bool WeatherAuto { get; set; }
        public WeatherPlace Place { get; set; }
        public DateTime WeatherNext { get; set; }
        public string WeatherModified { get; set; }
        public bool FoldRain { get; set; } = true;
        public bool FoldFacts { get; set; }
        public bool FoldWeek { get; set; } = true;
        public System.Collections.Generic.List<CalendarSource> Calendars { get; set; } = new System.Collections.Generic.List<CalendarSource>();
        /// <summary>Wo neue Notizzettel liegen; dazu die Anmeldung an der Notizen-App (Kennwort verschlüsselt).</summary>
        public NotePlace NotePlace { get; set; }
        public string NoteServer { get; set; }
        public string NoteUser { get; set; }
        public string NoteSecret { get; set; }
        public string NoteTrusted { get; set; }
        /// <summary>Verbundene Aufgabenlisten auf CalDAV-Servern.</summary>
        public System.Collections.Generic.List<TaskList> TaskLists { get; set; } = new System.Collections.Generic.List<TaskList>();
        /// <summary>Zuletzt benutzte Aufgabenliste.</summary>
        public string TaskList { get; set; }
        public bool TaskReminders { get; set; } = true;
        /// <summary>Bis hierhin wurde an Fälliges erinnert.</summary>
        public DateTime TasksChecked { get; set; }
        /// <summary>Gestellte Timer und Wecker.</summary>
        public System.Collections.Generic.List<Alarm> Alarms { get; set; } = new System.Collections.Generic.List<Alarm>();

        [XmlIgnore] public static bool Portable => Profiles.Portable;
        /// <summary>Ordner des offenen Profils.</summary>
        [XmlIgnore] public static string Folder { get; } = Profiles.LocalFolder;
        private static string FilePath => Path.Combine(Folder, "Local.xml");
        public static LocalState Current { get; } = Load();

        /// <summary>
        /// Nie still mit leeren Werten weitermachen: Erst mehrmals versuchen (Virenscanner), dann die Sicherungskopie.
        /// Eine beschädigte Datei bleibt als Local.xml.defekt liegen.
        /// </summary>
        private static LocalState Load()
        {
            for (int attempt = 0; File.Exists(FilePath) && attempt < 6; attempt++)
            {
                try { return Read(FilePath); }
                catch (InvalidOperationException ex) { Keep(ex); break; }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { if (attempt == 5) Keep(ex); else System.Threading.Thread.Sleep(200); }
            }
            try
            {
                if (File.Exists(FilePath + ".bak"))
                {
                    LocalState saved = Read(FilePath + ".bak");
                    File.Copy(FilePath + ".bak", FilePath, true); // gleich wiederherstellen, sonst würde beim nächsten Speichern die beschädigte Datei zur Sicherung
                    return saved;
                }
            }
            catch (Exception ex) when (ex is IOException || ex is InvalidOperationException || ex is UnauthorizedAccessException) { ErrorLog.Write(ex); }
            return new LocalState();
        }

        /// <summary>Datei eines anderen Profils lesen (fehlt sie: Vorgaben), ändern, schreiben.</summary>
        internal static void Rewrite(string file, Action<LocalState> change)
        {
            LocalState state = File.Exists(file) ? Read(file) : new LocalState();
            change(state);
            using (var writer = new StreamWriter(file, false, new UTF8Encoding(false))) Xml.Save<LocalState>(writer, state);
        }

        private static LocalState Read(string file) { using (var reader = new StreamReader(file, Encoding.UTF8)) return Xml.Load<LocalState>(reader); }

        private static void Keep(Exception problem)
        {
            ErrorLog.Write(problem);
            try { File.Copy(FilePath, FilePath + ".defekt", true); } catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { }
        }

        public void Save()
        {
            GirAncora.Monitors.Store(this);
            try
            {
                Directory.CreateDirectory(Folder);
                string temp = FilePath + ".tmp";
                using (FileStream stream = File.Create(temp))
                using (var writer = new StreamWriter(stream, new UTF8Encoding(false)))
                {
                    Xml.Save<LocalState>(writer, this);
                    writer.Flush();
                    stream.Flush(true); // erst auf der Platte, dann umbenennen: übersteht auch einen Stromausfall
                }
                if (File.Exists(FilePath)) File.Replace(temp, FilePath, FilePath + ".bak", true); else File.Move(temp, FilePath);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { System.Diagnostics.Debug.WriteLine(ex.Message); }
        }
    }
}
