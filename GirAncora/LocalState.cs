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
        /// <summary>Docks auf mehreren Monitoren.</summary>
        public MonitorMode Monitors { get; set; }
        public System.Collections.Generic.List<MonitorDock> MonitorDocks { get; set; } = new System.Collections.Generic.List<MonitorDock>();
        public System.Collections.Generic.List<MonitorProfile> MonitorProfiles { get; set; } = new System.Collections.Generic.List<MonitorProfile>();
        /// <summary>Zuletzt angeschlossene Monitore.</summary>
        public System.Collections.Generic.List<string> MonitorsSeen { get; set; } = new System.Collections.Generic.List<string>();
        /// <summary>Gespeicherte Anordnungen der Fenster.</summary>
        public System.Collections.Generic.List<WindowLayout> Layouts { get; set; } = new System.Collections.Generic.List<WindowLayout>();
        public System.Collections.Generic.List<SearchUse> SearchUses { get; set; } = new System.Collections.Generic.List<SearchUse>();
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

        [XmlIgnore] public static bool Portable { get; } = Directory.Exists(Path.Combine(AppContext.BaseDirectory, "Data"));
        [XmlIgnore] public static string Folder { get; } = Portable ? Path.Combine(AppContext.BaseDirectory, "Data")
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GirAncora");
        private static string FilePath => Path.Combine(Folder, "Local.xml");
        public static LocalState Current { get; } = Load();

        private static LocalState Load()
        {
            try
            {
                if (File.Exists(FilePath))
                    using (var reader = new StreamReader(FilePath, Encoding.UTF8)) return (LocalState)new XmlSerializer(typeof(LocalState)).Deserialize(reader);
            }
            catch (Exception ex) when (ex is IOException || ex is InvalidOperationException || ex is UnauthorizedAccessException) { }
            return new LocalState();
        }

        public void Save()
        {
            GirAncora.Monitors.Store(this);
            try
            {
                Directory.CreateDirectory(Folder);
                string temp = FilePath + ".tmp";
                using (var writer = new StreamWriter(temp, false, new UTF8Encoding(false))) new XmlSerializer(typeof(LocalState)).Serialize(writer, this);
                File.Move(temp, FilePath, true);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { System.Diagnostics.Debug.WriteLine(ex.Message); }
        }
    }
}
