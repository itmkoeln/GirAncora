using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml.Serialization;

namespace GirAncora
{
    public class Birthday
    {
        [XmlAttribute] public string Name { get; set; } = "";
        [XmlAttribute] public int Day { get; set; }
        [XmlAttribute] public int Month { get; set; }
        /// <summary>0 = unbekannt.</summary>
        [XmlAttribute] public int Year { get; set; }

        /// <summary>Der 29. Februar wird in anderen Jahren am 1. März gefeiert.</summary>
        public DateTime In(int year) { return Month == 2 && Day == 29 && !DateTime.IsLeapYear(year) ? new DateTime(year, 3, 1) : new DateTime(year, Month, Math.Min(Day, DateTime.DaysInMonth(year, Month))); }
        public DateTime Next(DateTime today) { DateTime d = In(today.Year); return d < today.Date ? In(today.Year + 1) : d; }
        [XmlIgnore] internal bool Valid => Name.Trim().Length > 0 && Month >= 1 && Month <= 12 && Day >= 1 && Day <= DateTime.DaysInMonth(2024, Month) && (Year == 0 || Year > 1880 && Year <= DateTime.Today.Year);
    }

    /// <summary>Gesetzliche Feiertage der 16 Bundesländer, berechnet, also ohne Internet.</summary>
    internal static class Holidays
    {
        public static readonly string[] States = { "BW", "BY", "BE", "BB", "HB", "HH", "HE", "MV", "NI", "NW", "RP", "SL", "SN", "ST", "SH", "TH" };
        private static readonly string[] Names = { "Baden-Württemberg", "Bayern", "Berlin", "Brandenburg", "Bremen", "Hamburg", "Hessen", "Mecklenburg-Vorpommern", "Niedersachsen", "Nordrhein-Westfalen", "Rheinland-Pfalz", "Saarland", "Sachsen", "Sachsen-Anhalt", "Schleswig-Holstein", "Thüringen" };
        public static string NameOf(string state) { int i = Array.IndexOf(States, state); return i < 0 ? "" : Names[i]; }

        public static List<(DateTime Day, string Name)> Of(int year, string state)
        {
            DateTime easter = Seasons.EasterOf(year);
            var all = new List<(DateTime, string)>();
            void Add(DateTime day, string name, string only = null) { if (only == null || only.Split(' ').Contains(state)) all.Add((day, name)); }
            Add(new DateTime(year, 1, 1), "Neujahr");
            Add(new DateTime(year, 1, 6), "Heilige Drei Könige", "BW BY ST");
            if (year >= 2019) Add(new DateTime(year, 3, 8), "Internationaler Frauentag", year >= 2023 ? "BE MV" : "BE");
            Add(easter.AddDays(-2), "Karfreitag");
            Add(easter, "Ostersonntag", "BB");
            Add(easter.AddDays(1), "Ostermontag");
            Add(new DateTime(year, 5, 1), "Tag der Arbeit");
            Add(easter.AddDays(39), "Christi Himmelfahrt");
            Add(easter.AddDays(49), "Pfingstsonntag", "BB");
            Add(easter.AddDays(50), "Pfingstmontag");
            Add(easter.AddDays(60), "Fronleichnam", "BW BY HE NW RP SL");
            if (year == 2028) Add(new DateTime(2028, 6, 17), "75. Jahrestag des 17. Juni 1953", "BE");
            Add(new DateTime(year, 8, 15), "Mariä Himmelfahrt", "SL BY"); // in Bayern nur in Gemeinden mit katholischer Mehrheit, das sind die meisten
            if (year >= 2019) Add(new DateTime(year, 9, 20), "Weltkindertag", "TH");
            Add(new DateTime(year, 10, 3), "Tag der Deutschen Einheit");
            Add(new DateTime(year, 10, 31), "Reformationstag", "BB HB HH MV NI SN ST SH TH");
            Add(new DateTime(year, 11, 1), "Allerheiligen", "BW BY NW RP SL");
            DateTime repentance = new DateTime(year, 11, 22); while (repentance.DayOfWeek != DayOfWeek.Wednesday) repentance = repentance.AddDays(-1);
            Add(repentance, "Buß- und Bettag", "SN");
            Add(new DateTime(year, 12, 25), "1. Weihnachtstag");
            Add(new DateTime(year, 12, 26), "2. Weihnachtstag");
            return all.OrderBy(d => d.Item1).ToList();
        }
    }

    public class SchoolBreak { [XmlAttribute] public DateTime From { get; set; } [XmlAttribute] public DateTime To { get; set; } [XmlAttribute] public string Name { get; set; } = ""; }

    /// <summary>Feiertage, Schulferien und Geburtstage als ganztägige Termine neben den Kalendern.</summary>
    internal static class SpecialDays
    {
        private const string Source = "https://openholidaysapi.org/SchoolHolidays";
        private static bool _busy;
        private static string _asked;
        private static DateTime _again;
        private static Settings S => Features.Settings();
        private static LocalState Local => LocalState.Current;

        public static bool Any => Holidays.States.Contains(S.HolidayState) || S.Birthdays.Count > 0;

        public static List<CalendarEvent> Between(DateTime from, DateTime to)
        {
            var all = new List<CalendarEvent>();
            void Add(DateTime day, DateTime end, string title, int color) { if (end > from && day < to) all.Add(new CalendarEvent { Start = day, End = end, AllDay = true, Title = title, Key = "tag|" + title + day.ToString("yyyyMMdd"), Color = color }); }
            for (int year = from.Year; year <= to.Year; year++)
            {
                if (Holidays.States.Contains(S.HolidayState)) foreach ((DateTime day, string name) in Holidays.Of(year, S.HolidayState)) Add(day, day.AddDays(1), name, 3);
                foreach (Birthday b in S.Birthdays.Where(b => b.Valid)) { DateTime day = b.In(year); Add(day, day.AddDays(1), Title(b, year), 4); }
            }
            if (S.SchoolBreaks && Local.BreaksFor == S.HolidayState) foreach (SchoolBreak b in Local.Breaks) Add(b.From, b.To.AddDays(1), b.Name, 5);
            return all;
        }

        public static string Title(Birthday b, int year) { return b.Year > 0 && year > b.Year ? L.T("BirthdayTurns", b.Name, year - b.Year) : L.T("BirthdayOf", b.Name); }

        /// <summary>Schulferien alle zwei Wochen neu laden. Übertragen wird nur das Bundesland.</summary>
        public static async Task Refresh()
        {
            if (_busy || !Agenda.Allowed || !S.SchoolBreaks || !Holidays.States.Contains(S.HolidayState)) return;
            if (Local.BreaksFor == S.HolidayState && DateTime.UtcNow < Local.BreaksNext || _asked == S.HolidayState && DateTime.UtcNow < _again) return;
            _busy = true; _asked = S.HolidayState; _again = DateTime.UtcNow.AddMinutes(30); // klappt es nicht, nicht alle 20 Sekunden neu fragen
            string state = S.HolidayState;
            try
            {
                Local.BreaksNext = DateTime.UtcNow.AddHours(6); // falls es jetzt nicht klappt
                DateTime from = DateTime.Today.AddDays(-30);
                string address = string.Format(CultureInfo.InvariantCulture, "{0}?countryIsoCode=DE&subdivisionCode=DE-{1}&languageIsoCode=DE&validFrom={2:yyyy-MM-dd}&validTo={3:yyyy-MM-dd}", Source, state, from, from.AddDays(500));
                using (var client = new HttpClient { Timeout = TimeSpan.FromSeconds(20) })
                {
                    client.DefaultRequestHeaders.UserAgent.ParseAdd("GirAncora/" + Updates.Installed + " (+https://github.com/itmkoeln/GirAncora)");
                    client.DefaultRequestHeaders.Accept.ParseAdd("application/json");
                    Local.Breaks = Parse(await client.GetStringAsync(address));
                }
                Local.BreaksFor = state;
                Local.BreaksNext = DateTime.UtcNow.AddDays(14);
                Local.Save();
                Agenda.Refreshed();
            }
            catch (Exception ex) when (ex is HttpRequestException || ex is TaskCanceledException || ex is JsonException || ex is KeyNotFoundException || ex is InvalidOperationException || ex is FormatException) { System.Diagnostics.Debug.WriteLine(ex.Message); }
            finally { _busy = false; }
        }

        internal static List<SchoolBreak> Parse(string json)
        {
            using (JsonDocument doc = JsonDocument.Parse(json))
                return doc.RootElement.EnumerateArray().Take(100).Select(e =>
                {
                    JsonElement names = e.GetProperty("name");
                    string name = names.EnumerateArray().Select(n => n.GetProperty("text").GetString()).FirstOrDefault() ?? "Ferien";
                    return new SchoolBreak { From = DateTime.ParseExact(e.GetProperty("startDate").GetString(), "yyyy-MM-dd", CultureInfo.InvariantCulture), To = DateTime.ParseExact(e.GetProperty("endDate").GetString(), "yyyy-MM-dd", CultureInfo.InvariantCulture), Name = name.Length > 60 ? name.Substring(0, 60) : name };
                }).OrderBy(b => b.From).ToList();
        }

        /// <summary>Einmal am Tag ab 8 Uhr: Wer hat heute Geburtstag, wer in ein paar Tagen? Namen erscheinen erst im Fenster.</summary>
        public static void Remind()
        {
            if (!S.BirthdayNotice || S.Birthdays.Count == 0 || !Agenda.Allowed || DateTime.Now.Hour < 8 || Local.BirthdaysTold == DateTime.Today) return;
            Local.BirthdaysTold = DateTime.Today;
            Local.Save();
            int today = S.Birthdays.Count(b => b.Valid && b.Next(DateTime.Today) == DateTime.Today), soon = S.BirthdayAhead <= 0 ? 0 : S.Birthdays.Count(b => b.Valid && b.Next(DateTime.Today) == DateTime.Today.AddDays(S.BirthdayAhead));
            if (today > 0) Quiet.Notice(L.T("BirthdayToday"), L.T("BirthdayClick"), BirthdaysForm.Open);
            else if (soon > 0) Quiet.Notice(L.T("BirthdaySoon", S.BirthdayAhead), L.T("BirthdayClick"), BirthdaysForm.Open);
        }
    }

    /// <summary>Geburtstage pflegen oder aus einer .vcf-Datei übernehmen.</summary>
    internal sealed class BirthdaysForm : Form
    {
        private static BirthdaysForm _open;
        private readonly ListView _list = new ListView { View = View.Details, FullRowSelect = true, HeaderStyle = ColumnHeaderStyle.None, MultiSelect = false, HideSelection = false, Size = new Size(460, 220) };
        private readonly TextBox _name = new TextBox { Width = 200, MaxLength = 80 };
        private readonly NumericUpDown _day = new NumericUpDown { Minimum = 1, Maximum = 31, Width = 50 }, _month = new NumericUpDown { Minimum = 1, Maximum = 12, Width = 50 };
        private readonly TextBox _year = new TextBox { Width = 60, MaxLength = 4 };
        private readonly Button _remove;
        private static List<Birthday> All => Features.Settings().Birthdays;
        private List<Birthday> _shown = new List<Birthday>();

        public static void Open()
        {
            if (_open == null) { _open = new BirthdaysForm(); _open.FormClosed += (s, e) => _open = null; _open.Show(); }
            _open.Activate();
        }

        private BirthdaysForm()
        {
            Dialogs.Setup(this, L.T("Birthdays"));
            SuspendLayout();
            TableLayoutPanel t = Dialogs.Table(1);
            _list.Columns.Add("", 240); _list.Columns.Add("", 200);
            t.Controls.Add(_list);
            var add = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0, 4, 0, 2) };
            _name.PlaceholderText = L.T("Name"); _name.AccessibleName = L.T("Name");
            _day.AccessibleName = L.T("BirthdayDay"); _month.AccessibleName = L.T("BirthdayMonth"); _year.AccessibleName = _year.PlaceholderText = L.T("BirthdayYear");
            _day.Value = DateTime.Today.Day; _month.Value = DateTime.Today.Month;
            var plus = new Button { Text = L.T("Add"), AutoSize = true, MinimumSize = new Size(90, 28) };
            plus.Click += (s, e) => AddOne();
            Label Dot() => new Label { Text = ".", AutoSize = true, Margin = new Padding(0, 6, 0, 0) };
            add.Controls.Add(_name); add.Controls.Add(_day); add.Controls.Add(Dot()); add.Controls.Add(_month); add.Controls.Add(Dot()); add.Controls.Add(_year); add.Controls.Add(plus);
            t.Controls.Add(add);
            var row = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
            _remove = new Button { Text = L.T("Remove"), AutoSize = true, MinimumSize = new Size(100, 28) };
            _remove.Click += (s, e) => { if (_list.SelectedIndices.Count == 0) return; All.Remove(_shown[_list.SelectedIndices[0]]); Store(); };
            var import = new Button { Text = L.T("BirthdayImport"), AutoSize = true, MinimumSize = new Size(100, 28) };
            import.Click += (s, e) => Import();
            row.Controls.Add(_remove); row.Controls.Add(import);
            t.Controls.Add(row);
            t.Controls.Add(new Label { Text = L.T("BirthdayHint"), AutoSize = true, Tag = "hinweis", MaximumSize = new Size(460, 0), Margin = new Padding(3, 4, 3, 6) });
            Controls.Add(t);
            AcceptButton = plus;
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            _list.SelectedIndexChanged += (s, e) => _remove.Enabled = _list.SelectedIndices.Count > 0;
            Fill();
            ThemedControls.Apply(this);
            ResumeLayout(true);
            KeyPreview = true;
            KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Close(); if (e.KeyCode == Keys.Delete && _list.Focused) _remove.PerformClick(); };
            Load += (s, e) => Helpers.Place(this);
        }

        private void Fill()
        {
            _shown = All.OrderBy(b => b.Valid ? b.Next(DateTime.Today) : DateTime.MaxValue).ToList();
            _list.Items.Clear();
            foreach (Birthday b in _shown.Where(b => b.Valid))
            {
                DateTime next = b.Next(DateTime.Today);
                int days = (next - DateTime.Today).Days;
                _list.Items.Add(new ListViewItem(new[] { b.Name + (b.Year > 0 ? "  (" + (next.Year - b.Year) + ")" : ""), next.ToString("M", L.Culture) + "  ·  " + (days == 0 ? L.T("Today") : days == 1 ? L.T("ClockTomorrow") : L.T("CountdownDays", days)) }));
            }
            _shown = _shown.Where(b => b.Valid).ToList();
            _remove.Enabled = false;
        }

        private void Store() { Helpers.SaveConfig(); Fill(); Agenda.Refreshed(); }

        private void AddOne()
        {
            var b = new Birthday { Name = _name.Text.Trim(), Day = (int)_day.Value, Month = (int)_month.Value, Year = int.TryParse(_year.Text, out int y) ? y : 0 };
            if (!b.Valid) { Dialogs.Error(this, L.T("BirthdayBad")); return; }
            All.Add(b); Store();
            _name.Clear(); _year.Clear(); _name.Select();
        }

        private void Import()
        {
            using (var dialog = new OpenFileDialog { Filter = "vCard|*.vcf" })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    if (new FileInfo(dialog.FileName).Length > 20 << 20) throw new IOException(L.T("BirthdayBad"));
                    List<Birthday> found = ParseCards(File.ReadAllText(dialog.FileName)).Where(b => !All.Any(a => a.Name == b.Name && a.Day == b.Day && a.Month == b.Month)).ToList();
                    if (All.Count + found.Count > 1000) found = found.Take(Math.Max(0, 1000 - All.Count)).ToList();
                    All.AddRange(found);
                    Store();
                    Dialogs.Error(this, L.T("BirthdayFound", found.Count));
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { Dialogs.Error(this, ex.Message); }
            }
        }

        /// <summary>FN und BDAY aus vCard 2.1 bis 4.0; "--0412" heißt ohne Jahr.</summary>
        internal static List<Birthday> ParseCards(string text)
        {
            text = Regex.Replace(text, @"\r?\n[ \t]", ""); // umbrochene Zeilen
            var found = new List<Birthday>();
            foreach (string card in Regex.Split(text, "BEGIN:VCARD", RegexOptions.IgnoreCase).Skip(1))
            {
                string name = Regex.Match(card, @"^(?:\w+\.)?FN[^:\r\n]*:(.+)$", RegexOptions.Multiline | RegexOptions.IgnoreCase).Groups[1].Value.Trim().Replace("\\,", ",").Replace("\\;", ";");
                Match day = Regex.Match(card, @"^(?:\w+\.)?BDAY[^:\r\n]*:(?:(\d{4})-?|--)(\d{2})-?(\d{2})", RegexOptions.Multiline | RegexOptions.IgnoreCase);
                if (!day.Success) continue;
                var b = new Birthday { Name = name, Year = day.Groups[1].Success ? int.Parse(day.Groups[1].Value, CultureInfo.InvariantCulture) : 0, Month = int.Parse(day.Groups[2].Value, CultureInfo.InvariantCulture), Day = int.Parse(day.Groups[3].Value, CultureInfo.InvariantCulture) };
                if (b.Year == 1604) b.Year = 0; // so schreibt Apple "ohne Jahr"
                if (b.Valid) found.Add(b);
            }
            return found;
        }
    }
}
