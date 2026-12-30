using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Xml.Serialization;

namespace GirAncora
{
    /// <summary>Alles in der Zeiterfassung hat eine Kennung und den Zeitpunkt der letzten Änderung; beim Zusammenführen mehrerer PCs gilt die jüngere Fassung.</summary>
    public abstract class TimeThing
    {
        [XmlAttribute] public string Id { get; set; } = Guid.NewGuid().ToString("N").Substring(0, 12);
        [XmlAttribute] public DateTime Changed { get; set; }
        [XmlAttribute, System.ComponentModel.DefaultValue(false)] public bool Gone { get; set; }
    }
    public class TimeClient : TimeThing { public string Name { get; set; } = ""; public string Address { get; set; } = ""; public decimal Rate { get; set; } }
    /// <summary>Rate unter null: gilt der Satz des Kunden. Match: Programme, Ordner oder Fenstertitel, je Zeile einer.</summary>
    public class TimeProject : TimeThing { public string Client { get; set; } = ""; public string Name { get; set; } = ""; public decimal Rate { get; set; } = -1; public string Match { get; set; } = ""; }
    /// <summary>Beginn und Ende in Weltzeit.</summary>
    public class TimeEntry : TimeThing { [XmlAttribute] public string Project { get; set; } = ""; [XmlAttribute] public DateTime Start { get; set; } [XmlAttribute] public DateTime End { get; set; } public string Note { get; set; } = ""; }
    /// <summary>Angaben für den Stundenzettel. Logo: PNG als Text.</summary>
    public class TimeSender : TimeThing { public string Name { get; set; } = ""; public string Address { get; set; } = ""; public string Logo { get; set; } public string Currency { get; set; } = "€"; public int Round { get; set; } public bool Amounts { get; set; } = true; public bool Sign { get; set; } = true; }

    public class TimeBook
    {
        public List<TimeClient> Clients { get; set; } = new List<TimeClient>();
        public List<TimeProject> Projects { get; set; } = new List<TimeProject>();
        public List<TimeEntry> Entries { get; set; } = new List<TimeEntry>();
        public TimeSender Sender { get; set; }

        /// <summary>true, wenn etwas dazukam oder neuer war.</summary>
        internal bool Merge(TimeBook other)
        {
            bool changed = false;
            void Join<T>(List<T> mine, List<T> theirs) where T : TimeThing
            {
                Dictionary<string, int> at = mine.Select((t, i) => (t.Id, i)).GroupBy(x => x.Id).ToDictionary(x => x.Key, x => x.First().i);
                foreach (T t in theirs)
                {
                    if (string.IsNullOrEmpty(t.Id) || t.Changed > DateTime.UtcNow.AddDays(2)) continue; // falsch gehende Uhr soll nicht für immer gewinnen
                    if (!at.TryGetValue(t.Id, out int i)) { at[t.Id] = mine.Count; mine.Add(t); changed = true; }
                    else if (t.Changed > mine[i].Changed) { mine[i] = t; changed = true; }
                }
            }
            Join(Clients, other.Clients); Join(Projects, other.Projects); Join(Entries, other.Entries);
            if (other.Sender != null && (Sender == null || other.Sender.Changed > Sender.Changed) && other.Sender.Changed <= DateTime.UtcNow.AddDays(2)) { Sender = other.Sender; changed = true; }
            return changed;
        }

        internal TimeProject Project(string id) { return Projects.Find(p => p.Id == id); }
        internal TimeClient ClientOf(TimeProject p) { return p == null ? null : Clients.Find(c => c.Id == p.Client); }
        internal decimal Rate(TimeProject p) { return p == null ? 0 : p.Rate >= 0 ? p.Rate : ClientOf(p)?.Rate ?? 0; }
        internal string Title(TimeProject p) { if (p == null) return "?"; string c = ClientOf(p)?.Name; return string.IsNullOrEmpty(c) ? p.Name : c + " · " + p.Name; }

        /// <summary>Auf angefangene Einheiten aufgerundet; 0 = auf volle Minuten gerundet.</summary>
        internal static TimeSpan Rounded(TimeSpan t, int minutes)
        {
            if (t <= TimeSpan.Zero) return TimeSpan.Zero;
            if (minutes <= 0) return TimeSpan.FromMinutes(Math.Round(t.TotalMinutes, MidpointRounding.AwayFromZero));
            return TimeSpan.FromMinutes(Math.Ceiling(Math.Round(t.TotalMinutes, 2) / minutes) * minutes);
        }
        internal static decimal Amount(TimeSpan t, decimal rate) { return Math.Round((decimal)t.TotalMinutes * rate / 60m, 2, MidpointRounding.AwayFromZero); }
        /// <summary>Beginn in Ortszeit zählt: Eine Nachtschicht steht an dem Tag, an dem sie angefangen hat.</summary>
        internal IEnumerable<TimeEntry> Between(DateTime from, DateTime to) { return Entries.Where(e => !e.Gone && e.Start.ToLocalTime() >= from && e.Start.ToLocalTime() < to).OrderBy(e => e.Start); }
    }

    /// <summary>Zeiterfassung: Speichern, laufende Zeit, Pausen erkennen, Vorschläge. Gebucht wird nie etwas von selbst.</summary>
    internal static class Times
    {
        public const string Action = "TimeTracking";
        private const string FolderKey = "Times.Folder", PcKey = "Times.Pc", IdleKey = "Times.Idle";
        private static readonly Regex Shared = new Regex(@"^Zeiten-[0-9a-f]{8}\.xml$", RegexOptions.CultureInvariant);
        private static TimeBook _book;
        private static DateTime _lastTick, _touched, _syncAt;
        private static bool _syncing, _broken;
        public static event System.Action Changed;

        private static string FilePath => Path.Combine(LocalState.Folder, "Times.xml");
        private static string RunPath => Path.Combine(LocalState.Folder, "Times.run");
        public static bool On => Features.On(Features.Day);
        public static TimeBook Book => _book ??= Read();
        public static TimeSender Sender => Book.Sender ??= new TimeSender { Id = "absender", Currency = Money() };
        /// <summary>Minuten ohne Eingabe, nach denen gefragt wird; 0 = nie.</summary>
        public static int IdleMinutes { get => int.TryParse(ToolBox.Read(IdleKey), out int m) && m >= 0 && m <= 240 ? m : 10; set => ToolBox.Write(IdleKey, value.ToString()); }

        private static string Money() { try { return new RegionInfo(CultureInfo.CurrentCulture.Name).CurrencySymbol; } catch (ArgumentException) { return "€"; } }

        private static TimeBook Read()
        {
            foreach (string file in new[] { FilePath, FilePath + ".bak" })
                try { if (File.Exists(file)) { TimeBook b = Load(file); if (file != FilePath) File.Copy(file, FilePath, true); return b; } }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { _broken = file == FilePath && File.Exists(file); if (_broken) return new TimeBook(); } // gesperrt: nicht mit einem leeren Buch überschreiben
                catch (InvalidOperationException) { try { File.Move(file, file + ".defekt-" + DateTime.Now.ToString("yyyyMMdd-HHmmss"), true); } catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { } }
            return new TimeBook();
        }

        private static TimeBook Load(string file)
        {
            if (new FileInfo(file).Length > 40 << 20) throw new InvalidOperationException("zu groß");
            using (FileStream s = File.OpenRead(file)) return Xml.Load<TimeBook>(s);
        }

        private static void Write(string file, TimeBook book)
        {
            string temp = file + ".tmp";
            using (FileStream stream = File.Create(temp)) using (var writer = new StreamWriter(stream, new UTF8Encoding(false))) { Xml.Save(writer, book); writer.Flush(); stream.Flush(true); }
            if (File.Exists(file)) File.Replace(temp, file, file + ".bak", true); else File.Move(temp, file);
        }

        /// <summary>Übernimmt eine Änderung; Fehlertext oder null.</summary>
        public static string Keep(TimeThing thing = null)
        {
            if (thing != null) thing.Changed = DateTime.UtcNow;
            string wrong = Store();
            Changed?.Invoke();
            _syncAt = DateTime.MinValue; Sync();
            return wrong;
        }

        private static string Store()
        {
            if (_broken) { try { TimeBook late = Load(FilePath); late.Merge(_book); _book = late; _broken = false; } catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is InvalidOperationException) { return ex.Message; } }
            try { Directory.CreateDirectory(LocalState.Folder); Write(FilePath, Book); return null; }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { return ex.Message; }
        }

        // ------------------------------------------------------------------ Laufende Zeit

        public sealed class Run { public string Project; public DateTime Start; public string Note = ""; }
        private static Run _run; private static bool _runRead;
        public static Run Now
        {
            get
            {
                if (_runRead) return On ? _run : null;
                _runRead = true;
                try
                {
                    if (!File.Exists(RunPath)) return null;
                    string[] p = File.ReadAllText(RunPath).Split('\n');
                    if (p.Length >= 2 && long.TryParse(p[1], out long ticks) && ticks > 0 && ticks < DateTime.UtcNow.AddMinutes(5).Ticks) { _run = new Run { Project = p[0], Start = new DateTime(ticks, DateTimeKind.Utc), Note = p.Length > 2 ? p[2] : "" }; _lastTick = File.GetLastWriteTimeUtc(RunPath); }
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { }
                return On ? _run : null;
            }
        }

        private static void StoreRun()
        {
            try { if (_run == null) File.Delete(RunPath); else File.WriteAllText(RunPath, _run.Project + "\n" + _run.Start.Ticks + "\n" + (_run.Note ?? "").Replace('\n', ' ').Replace('\r', ' ')); _touched = DateTime.UtcNow; }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { }
        }

        public static TimeSpan Elapsed => Now == null ? TimeSpan.Zero : DateTime.UtcNow - Now.Start;
        public static string Live => Now == null ? null : Alarms.Format(TimeSpan.FromSeconds(Math.Max(0, Math.Floor(Elapsed.TotalSeconds))));

        public static void Start(string project, DateTime? at = null, string note = "")
        {
            DateTime when = at ?? DateTime.UtcNow;
            if (Now != null) Stop(when);
            _run = new Run { Project = project, Start = when, Note = note }; _runRead = true; _away = null; _lastTick = DateTime.UtcNow;
            StoreRun(); Changed?.Invoke();
        }

        /// <summary>Bucht die laufende Zeit; unter einer halben Minute war es ein Versehen.</summary>
        public static TimeEntry Stop(DateTime? at = null)
        {
            if (Now == null) return null;
            Run r = _run; DateTime end = at ?? DateTime.UtcNow;
            _run = null; _away = null;
            TimeEntry entry = null;
            if (end - r.Start >= TimeSpan.FromSeconds(30)) { entry = new TimeEntry { Project = r.Project, Start = r.Start, End = end, Note = r.Note ?? "" }; Book.Entries.Add(entry); Keep(entry); }
            StoreRun(); // erst nach dem Buchen, sonst ginge die Zeit bei einem Absturz dazwischen verloren
            Changed?.Invoke();
            return entry;
        }

        public static void SetNote(string note) { if (Now == null || _run.Note == note) return; _run.Note = note; StoreRun(); }

        // ------------------------------------------------------------------ Pausen und Vorschläge

        private static int _minute;
        private static DateTime? _away;
        private static bool _asking;
        private static DateTime _matchSince = DateTime.MaxValue;
        private static string _matching;
        private static readonly Dictionary<string, DateTime> Offered = new Dictionary<string, DateTime>();

        /// <summary>Alle zwei Sekunden im UI-Thread.</summary>
        public static void Tick()
        {
            if (!On) return;
            DateTime now = DateTime.UtcNow;
            if (Now != null)
            {
                int limit = IdleMinutes; double idle = Native.IdleSeconds();
                if (limit > 0 && !_asking)
                {
                    if (_lastTick != default && now - _lastTick > TimeSpan.FromMinutes(limit)) _away ??= _lastTick; // Ruhezustand oder PC aus
                    else if (idle >= limit * 60) _away ??= now.AddSeconds(-idle);
                    if (_away is DateTime from && idle < 20)
                    {
                        _away = null;
                        if (from < _run.Start) from = _run.Start;
                        if (now - from > TimeSpan.FromMinutes(1)) { _asking = true; AwayForm.Ask(from, now, () => _asking = false); }
                    }
                }
                if (now - _touched > TimeSpan.FromMinutes(1)) { _touched = now; try { File.SetLastWriteTimeUtc(RunPath, now); } catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { } }
                int minute = (int)Elapsed.TotalMinutes; if (minute != _minute) { _minute = minute; Changed?.Invoke(); }
            }
            _lastTick = now;
            Suggest(now);
            if (now - _syncAt > TimeSpan.FromMinutes(1)) Sync();
        }

        /// <summary>Passt ein Projekt seit einer Minute zum Fenster vorn, fragt ein Hinweis. Fenstertitel werden nur verglichen, nie gespeichert.</summary>
        private static void Suggest(DateTime now)
        {
            if (!Book.Projects.Any(p => !p.Gone && p.Match.Length > 0) || GuestMode.On || Presenting.On) return;
            IntPtr front = Native.GetForegroundWindow();
            string program = AppWindows.ProgramOf(front);
            TimeProject found = program == null ? null : Book.Projects.Find(p => !p.Gone && Fits(p.Match, Path.GetFileName(program), AppWindows.TitleOf(front)));
            if (found == null || found.Id == Now?.Project) { _matching = null; return; }
            if (_matching != found.Id) { _matching = found.Id; _matchSince = now; return; }
            if (now - _matchSince < TimeSpan.FromMinutes(1) || Offered.TryGetValue(found.Id, out DateTime last) && now - last < TimeSpan.FromHours(3)) return;
            Offered[found.Id] = now;
            string id = found.Id;
            Quiet.Notice(L.T("TimeSuggest", Book.Title(found)), L.T("TimeSuggestText"), () => { if (Now?.Project != id) Start(id); });
        }

        internal static bool Fits(string match, string program, string title)
        {
            foreach (string line in (match ?? "").Split('\n').Select(l => l.Trim()).Where(l => l.Length > 1))
            {
                if (line.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) { if (line.Equals(program, StringComparison.OrdinalIgnoreCase)) return true; }
                else if ((title ?? "").Contains(Path.GetFileName(line.TrimEnd('\\', '/')) is string last && last.Length > 1 ? last : line, StringComparison.CurrentCultureIgnoreCase)) return true;
            }
            return false;
        }

        // ------------------------------------------------------------------ Mehrere PCs

        public static bool MayShare => !Policy.Current.IsOff(Policy.DataFolder);
        /// <summary>Ordner, den alle PCs sehen; null = nur dieser PC.</summary>
        public static string Folder { get => MayShare ? ToolBox.Read(FolderKey) : null; set { ToolBox.Write(FolderKey, value); _syncAt = DateTime.MinValue; Sync(); } }

        /// <summary>Jeder PC schreibt nur seine eigene Datei, aber mit allem, was er kennt. So gibt es keine Konflikte, und ohne Netz fehlt nichts.</summary>
        public static void Sync()
        {
            string folder = Folder;
            if (string.IsNullOrEmpty(folder) || _syncing || _broken) return;
            _syncing = true; _syncAt = DateTime.UtcNow;
            string pc = ToolBox.Read(PcKey);
            if (pc == null || pc.Length != 8) ToolBox.Write(PcKey, pc = Guid.NewGuid().ToString("N").Substring(0, 8));
            string text; using (var w = new StringWriter()) { Xml.Save(w, Book); text = w.ToString(); }
            Task.Run(() =>
            {
                var others = new List<TimeBook>();
                try
                {
                    if (!Directory.Exists(folder)) return others;
                    string mine = Path.Combine(folder, "Zeiten-" + pc + ".xml");
                    foreach (string file in Directory.GetFiles(folder, "Zeiten-*.xml").Where(f => Shared.IsMatch(Path.GetFileName(f)) && !f.Equals(mine, StringComparison.OrdinalIgnoreCase)).Take(50))
                        try { others.Add(Load(file)); } catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is InvalidOperationException) { } // gerade im Abgleich
                    if (!File.Exists(mine) || File.ReadAllText(mine) != text) { File.WriteAllText(mine + ".tmp", text, new UTF8Encoding(false)); File.Move(mine + ".tmp", mine, true); }
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { System.Diagnostics.Debug.WriteLine(ex.Message); }
                return others;
            }).ContinueWith(t => Helpers.Ui?.Post(_ =>
            {
                _syncing = false;
                if (t.IsFaulted || folder != Folder) return;
                bool news = false; foreach (TimeBook b in t.Result) news |= Book.Merge(b);
                if (news) { Store(); Changed?.Invoke(); }
            }, null));
        }

        // ------------------------------------------------------------------ Ring

        /// <summary>Anfangsbuchstaben von Kunde und Projekt; die Farbe kommt vom Kunden.</summary>
        private static string Short(TimeProject p)
        {
            string First(string t) { t = (t ?? "").Trim(); return t.Length == 0 ? "" : t.Substring(0, char.IsHighSurrogate(t[0]) && t.Length > 1 ? 2 : 1).ToUpper(L.Culture); }
            string both = First(Book.ClientOf(p)?.Name) + First(p.Name);
            return both.Length == 0 ? "?" : both.Replace("|", "/");
        }

        /// <summary>Klick auf das Symbol: Stopp, dann die zuletzt benutzten Projekte, dann die Übersicht.</summary>
        internal static List<DockItem> Ring()
        {
            var all = new List<DockItem>();
            Run now = Now;
            if (now != null) all.Add(Gadgets.Entry(L.T("TimeStopNow", Live), SystemIcons.Letter + "■|x", d => { TimeEntry e = Stop(); return e == null ? L.T("TimeTooShort") : L.T("TimeBooked", DayTools.Hours(TimeBook.Rounded(e.End - e.Start, 0))); }));
            Dictionary<string, DateTime> used = Book.Entries.ToArray().Where(e => !e.Gone).GroupBy(e => e.Project).ToDictionary(g => g.Key, g => g.Max(e => e.End));
            foreach (TimeProject p in Book.Projects.ToArray().Where(p => !p.Gone && Book.ClientOf(p)?.Gone != true && p.Id != now?.Project).OrderByDescending(p => used.TryGetValue(p.Id, out DateTime d) ? d : DateTime.MinValue).ThenBy(p => p.Name).Take(14))
            {
                string id = p.Id;
                all.Add(Gadgets.Entry(p.Name + " · " + (Book.ClientOf(p)?.Name ?? "?"), SystemIcons.Letter + Short(p) + "|" + (p.Client ?? ""), d => { Start(id); return L.T("TimeStarted", Book.Title(Book.Project(id))); }));
            }
            all.Add(Gadgets.Entry(L.T("TimeOverview"), "App:Table", d => { MiniForm.Open<TimeForm>(); return null; }));
            return all;
        }
    }
}
