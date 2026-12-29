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
    public enum TaskPlace { Local, Shared, Dav }

    public class TaskItem
    {
        [XmlAttribute] public string Id { get; set; } = "";
        [XmlAttribute] public string List { get; set; } = "";
        public string Title { get; set; } = "";
        /// <summary>Ortszeit; ohne HasTime zählt nur der Tag.</summary>
        public DateTime? Due { get; set; }
        [XmlAttribute] public bool HasTime { get; set; }
        [XmlAttribute] public bool Done { get; set; }
        public DateTime? DoneAt { get; set; }
        /// <summary>Wiederholung in iCalendar-Schreibweise, z. B. FREQ=WEEKLY.</summary>
        public string Rule { get; set; }
        /// <summary>Notiz; Zeilen "- [ ] …" sind Unterpunkte.</summary>
        public string Notes { get; set; }
        /// <summary>Wie in iCalendar: 0 = keine, 1 hoch, 5 mittel, 9 niedrig.</summary>
        [XmlAttribute, System.ComponentModel.DefaultValue(0)] public int Priority { get; set; }
        /// <summary>Letzte Änderung (UTC): Beim Zusammenführen zweier PCs gilt die jüngere.</summary>
        [XmlAttribute] public DateTime Changed { get; set; }
        [XmlAttribute, System.ComponentModel.DefaultValue(false)] public bool Deleted { get; set; }

        [XmlIgnore] internal string Raw, ETag;
        [XmlIgnore] internal Uri Address;
        internal TaskItem Copy() { return (TaskItem)MemberwiseClone(); }
        internal static bool IsStep(string line) { return line.Length > 5 && line.StartsWith("- [", StringComparison.Ordinal) && line[4] == ']'; }
        /// <summary>Unterpunkte als "2/5"; leer, wenn es keine gibt.</summary>
        internal string Steps { get { List<string> all = (Notes ?? "").Split('\n').Select(l => l.Trim()).Where(IsStep).ToList(); return all.Count == 0 ? "" : all.Count(l => l[3] != ' ') + "/" + all.Count; } }
        internal bool Overdue => !Done && Due is DateTime d && (HasTime ? d < DateTime.Now : d.Date < DateTime.Today);
        internal bool Pressing => !Done && Due is DateTime d && d.Date <= DateTime.Today;
    }

    public class TaskList
    {
        [XmlAttribute] public string Id { get; set; } = "";
        [XmlAttribute] public string Name { get; set; } = "";
        [XmlAttribute] public TaskPlace Place { get; set; }
        /// <summary>Farbe der Liste als RGB; 0 = keine.</summary>
        [XmlAttribute, System.ComponentModel.DefaultValue(0)] public int Color { get; set; }
        [XmlAttribute] public DateTime Changed { get; set; }
        [XmlAttribute, System.ComponentModel.DefaultValue(false)] public bool Deleted { get; set; }
        // nur für CalDAV
        [XmlAttribute] public string Address { get; set; }
        [XmlAttribute] public string User { get; set; }
        [XmlAttribute] public string Secret { get; set; }
        [XmlAttribute] public string Trusted { get; set; }
        [XmlAttribute, System.ComponentModel.DefaultValue(false)] public bool ReadOnly { get; set; }
        [XmlIgnore] internal string Problem;
    }

    [XmlRoot("Tasks")]
    public class TaskFile
    {
        [XmlElement("List")] public List<TaskList> Lists { get; set; } = new List<TaskList>();
        [XmlElement("Task")] public List<TaskItem> Items { get; set; } = new List<TaskItem>();

        /// <summary>Führt zwei Stände Eintrag für Eintrag zusammen; so gehen Änderungen von zwei PCs nicht verloren.</summary>
        internal static TaskFile Merge(TaskFile a, TaskFile b)
        {
            DateTime old = DateTime.UtcNow.AddDays(-90);
            return new TaskFile
            {
                Lists = a.Lists.Concat(b.Lists).GroupBy(l => l.Id).Select(g => g.OrderByDescending(l => l.Changed).First()).Where(l => !l.Deleted || l.Changed > old).ToList(),
                Items = a.Items.Concat(b.Items).GroupBy(t => t.Id).Select(g => g.OrderByDescending(t => t.Changed).First()).Where(t => !(t.Deleted || t.Done) || t.Changed > old).ToList()
            };
        }

        internal static TaskFile Read(string path)
        {
            foreach (string file in new[] { path, path + ".bak" })
                try { if (File.Exists(file)) using (var r = new StreamReader(file, Encoding.UTF8)) return (TaskFile)new XmlSerializer(typeof(TaskFile)).Deserialize(r); }
                catch (InvalidOperationException) { } // beschädigt: Sicherung nehmen
            return new TaskFile();
        }

        internal void Write(string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string temp = path + ".tmp";
            using (var w = new StreamWriter(temp, false, new UTF8Encoding(false))) new XmlSerializer(typeof(TaskFile)).Serialize(w, this);
            if (File.Exists(path)) File.Copy(path, path + ".bak", true);
            File.Copy(temp, path, true); // Kopieren erhält Rechte und OneDrive-Zuordnung
            File.Delete(temp);
        }
    }

    /// <summary>"Zahnarzt anrufen morgen 14:00" in Titel und Fälligkeit zerlegen.</summary>
    internal sealed class QuickTask
    {
        public string Title; public DateTime? Due; public bool HasTime;

        public static QuickTask Parse(string text, DateTime now, string today, string tomorrow, CultureInfo culture)
        {
            string rest = Regex.Replace((text ?? "").Trim(), @"\s+", " ").Replace("aujourd'hui", "aujourd’hui", StringComparison.OrdinalIgnoreCase); // so steht es in den Texten
            string all = rest;
            DateTime? day = null; TimeSpan? time = null;
            var words = new Dictionary<string, DateTime>(StringComparer.CurrentCultureIgnoreCase);
            foreach (CultureInfo c in new[] { culture, CultureInfo.InvariantCulture })
                for (int i = 1; i <= 7; i++) { DateTime d = now.Date.AddDays(i); words[c.DateTimeFormat.GetDayName(d.DayOfWeek)] = d; }
            words["tomorrow"] = words[tomorrow] = now.Date.AddDays(1); words["today"] = words[today] = now.Date;
            // Angaben dürfen vorn oder hinten stehen, in beliebiger Reihenfolge.
            for (bool found = true; found && rest.Length > 0;)
            {
                found = false;
                foreach (bool end in new[] { true, false })
                {
                    Match m = null;
                    Match Try(string pattern) => m = Regex.Match(rest, end ? @"(?:^|\s)(?:" + pattern + @")[,.]?$" : @"^(?:" + pattern + @")[,:]?(?:\s|$)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
                    if (time == null)
                    {
                        if (Try(@"(?:um |at |alle |a las |às |à |saat )?(\d{1,2})[:.](\d{2})(?: ?Uhr| ?h)?(?: ?([ap])\.?m\.?)?").Success || Try(@"(?:um |at |alle |a las |às |à |saat )?(\d{1,2})(?<m>) ?(?:Uhr|([ap])\.?m\.?)").Success)
                        {
                            bool long1 = m.Groups[3].Success || Regex.IsMatch(m.Value, @"\d[:.]\d");
                            int h = int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture), min = long1 && int.TryParse(m.Groups[2].Value, out int x) ? x : 0;
                            string half = (Regex.Match(m.Value, @"([ap])\.?m\.?[,.:]?\s*$", RegexOptions.IgnoreCase).Groups[1].Value).ToLowerInvariant();
                            if (half == "p" && h < 12) h += 12; else if (half == "a" && h == 12) h = 0;
                            bool dot = Regex.IsMatch(m.Value, @"\d\.\d") && !Regex.IsMatch(m.Value, @"Uhr|um ", RegexOptions.IgnoreCase); // "Version 1.16" ist keine Uhrzeit
                            if (!dot && h < 24 && min < 60) { time = new TimeSpan(h, min, 0); found = true; }
                        }
                    }
                    if (!found && day == null)
                    {
                        if (Try(@"(?:am )?(\d{1,2})\.(\d{1,2})\.(\d{4}|\d{2})?").Success && Date(m.Groups[1].Value, m.Groups[2].Value, m.Groups[3].Value, now, out DateTime d1)) { day = d1; found = true; }
                        else if (Try(@"(\d{4})-(\d{2})-(\d{2})").Success && Date(m.Groups[3].Value, m.Groups[2].Value, m.Groups[1].Value, now, out d1)) { day = d1; found = true; }
                        else foreach (KeyValuePair<string, DateTime> w in words.OrderByDescending(w => w.Key.Length)) if (Try("(?:am |on )?" + Regex.Escape(w.Key)).Success) { day = w.Value; found = true; break; }
                    }
                    if (found) { rest = (end ? rest.Substring(0, m.Index) : rest.Substring(m.Length)).Trim(' ', ','); break; }
                }
            }
            if (rest.Length == 0) return new QuickTask { Title = all }; // nur eine Zeitangabe: war wohl der Titel
            var q = new QuickTask { Title = rest };
            if (day == null && time == null) return q;
            q.HasTime = time != null;
            q.Due = (day ?? now.Date) + (time ?? TimeSpan.Zero);
            if (day == null && q.Due <= now) q.Due = q.Due.Value.AddDays(1);
            return q;
        }

        private static bool Date(string d, string m, string y, DateTime now, out DateTime date)
        {
            date = default(DateTime);
            int day = int.Parse(d, CultureInfo.InvariantCulture), month = int.Parse(m, CultureInfo.InvariantCulture), year = y.Length == 0 ? now.Year : int.Parse(y, CultureInfo.InvariantCulture);
            if (year < 100) year += 2000;
            if (month < 1 || month > 12 || year < 2000 || year > 9000 || day < 1 || day > DateTime.DaysInMonth(year, month)) return false;
            date = new DateTime(year, month, day);
            if (y.Length == 0 && date < now.Date) { if (day == 29 && month == 2) return false; date = date.AddYears(1); }
            return true;
        }
    }
}
