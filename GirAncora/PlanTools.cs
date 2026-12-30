using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using static GirAncora.Gadgets;

namespace GirAncora
{
    /// <summary>Monatskalender, Urlaubsplaner mit Abwesenheitstext, gemeinsame Zeiten über Zeitzonen.</summary>
    internal static class PlanTools
    {
        public const string Month = "MonthView", Vacation = "Vacation", Meeting = "MeetingTime";
        internal static readonly Gadget[] Gadgets =
        {
            new Gadget { Action = Month, Feature = Features.Calendar, Name = () => L.T("MonthView"), Rgb = 0xB23A48, Group = 0, Open = () => MiniForm.Open<MonthForm>(),
                Draw = (g, pen, brush) => { g.DrawRectangle(pen, -27, -22, 54, 48); g.DrawLine(pen, -27, -9, 27, -9); g.DrawLine(pen, -14, -28, -14, -18); g.DrawLine(pen, 14, -28, 14, -18); foreach (int y in new[] { -2, 12 }) foreach (int x in new[] { -18, -4, 10 }) g.FillRectangle(brush, x, y, 8, 7); } },
            new Gadget { Action = Vacation, Feature = Features.Day, Name = () => L.T("Vacation"), Rgb = 0x1F8A9E, Group = 6, Open = () => MiniForm.Open<VacationForm>(),
                Draw = (g, pen, brush) => { g.DrawArc(pen, -26, -24, 52, 52, 180, 180); g.DrawLine(pen, -26, 2, 26, 2); g.DrawLine(pen, 0, -24, 0, 26); g.DrawLine(pen, -14, 26, 14, 26); } },
            new Gadget { Action = Meeting, Feature = Features.Calendar, Name = () => L.T("MeetingTime"), Rgb = 0x4B5FA8, Group = 0, Open = () => MiniForm.Open<MeetingTimeForm>(),
                Draw = (g, pen, brush) => { g.DrawEllipse(pen, -28, -24, 32, 32); g.DrawLines(pen, new[] { P(-12, -17), P(-12, -8), P(-5, -4) }); g.DrawEllipse(pen, 2, 0, 26, 26); g.DrawLines(pen, new[] { P(15, 6), P(15, 13), P(20, 15) }); } }
        };
    }

    // ---------------------------------------------------------------------- Urlaub

    internal sealed class VacationEntry { public DateTime From, To; public bool Half; public string Note = ""; }

    /// <summary>Urlaub liegt nur auf diesem PC. Gezählt werden Montag bis Freitag ohne Feiertage des gewählten Bundeslands.</summary>
    internal static class Vacations
    {
        private const string Key = "Vacation.Days", Claim = "Vacation.Claim.", Carry = "Vacation.Carry.";
        private static string State => Features.Settings().HolidayState;

        public static List<VacationEntry> All
        {
            get
            {
                var all = new List<VacationEntry>();
                foreach (string[] p in ToolBox.Lines(Key).Select(l => l.Split('\t')))
                    if (p.Length >= 3 && DayTools.Day(p[0], out DateTime a) && DayTools.Day(p[1], out DateTime b) && b >= a && (b - a).TotalDays < 400) all.Add(new VacationEntry { From = a, To = b, Half = p[2] == "1", Note = p.Length > 3 ? p[3] : "" });
                return all.OrderBy(v => v.From).ToList();
            }
            set => ToolBox.Write(Key, string.Join("\n", value.OrderBy(v => v.From).Select(v => DayTools.Key(v.From) + "\t" + DayTools.Key(v.To) + "\t" + (v.Half ? "1" : "0") + "\t" + v.Note.Replace('\t', ' ').Replace('\n', ' '))));
        }

        private static decimal? Number(string key) { return decimal.TryParse(ToolBox.Read(key), NumberStyles.Number, CultureInfo.InvariantCulture, out decimal d) ? d : (decimal?)null; }
        public static decimal ClaimOf(int year) { for (int y = year; y > year - 6; y--) if (Number(Claim + y) is decimal d) return d; return 30; }
        public static void SetClaim(int year, decimal days) { ToolBox.Write(Claim + year, days.ToString(CultureInfo.InvariantCulture)); }
        /// <summary>Eigene Angabe oder, solange es keine gibt, was vom Vorjahr übrig ist.</summary>
        public static decimal CarryOf(int year) { return Number(Carry + year) ?? (HasYear(year - 1) ? Math.Max(0, ClaimOf(year - 1) + (Number(Carry + (year - 1)) ?? 0) - Used(year - 1)) : 0); }
        public static void SetCarry(int year, decimal? days) { ToolBox.Write(Carry + year, days?.ToString(CultureInfo.InvariantCulture)); }
        private static bool HasYear(int year) { return Number(Claim + year) != null || All.Any(v => v.From.Year == year); }

        public static Dictionary<DateTime, string> HolidaysOf(int year) { return !Holidays.States.Contains(State) ? new Dictionary<DateTime, string>() : Holidays.Of(year, State).GroupBy(h => h.Day).ToDictionary(g => g.Key, g => g.First().Name); }
        internal static bool Works(DateTime d, Dictionary<DateTime, string> free) { return d.DayOfWeek != DayOfWeek.Saturday && d.DayOfWeek != DayOfWeek.Sunday && !free.ContainsKey(d); }

        /// <summary>Urlaubstage eines Eintrags, nur die im angegebenen Jahr.</summary>
        public static decimal Days(VacationEntry v, int year)
        {
            Dictionary<DateTime, string> free = HolidaysOf(year); decimal n = 0;
            for (DateTime d = v.From; d <= v.To; d = d.AddDays(1)) if (d.Year == year && Works(d, free)) n += v.Half ? 0.5m : 1;
            return n;
        }
        public static decimal Used(int year) { return All.Sum(v => Days(v, year)); }
        public static VacationEntry On(DateTime d) { return All.Find(v => d >= v.From && d <= v.To); }

        internal sealed class Bridge { public DateTime From, To, Leave, LeaveTo; public int Cost, Length; public string Holiday; }

        /// <summary>Für jeden Feiertag an einem Werktag die ergiebigste Brücke aus höchstens vier Urlaubstagen am Stück.</summary>
        internal static List<Bridge> Bridges(int year, Func<int, Dictionary<DateTime, string>> holidays, DateTime notBefore, Func<DateTime, bool> taken)
        {
            Dictionary<DateTime, string> free = Enumerable.Range(year - 1, 3).SelectMany(y => holidays(y)).ToDictionary(h => h.Key, h => h.Value);
            var best = new Dictionary<DateTime, Bridge>();
            for (DateTime start = new DateTime(year, 1, 1); start.Year == year; start = start.AddDays(1))
            {
                if (start < notBefore || !Works(start, free)) continue;
                for (int cost = 1; cost <= 4; cost++)
                {
                    DateTime end = start.AddDays(cost - 1);
                    if (Enumerable.Range(0, cost).Any(i => !Works(start.AddDays(i), free) || taken(start.AddDays(i)))) break;
                    DateTime a = start, b = end;
                    while (!Works(a.AddDays(-1), free)) a = a.AddDays(-1);
                    while (!Works(b.AddDays(1), free)) b = b.AddDays(1);
                    int length = (b - a).Days + 1;
                    DateTime feast = free.Keys.Where(d => d >= a && d <= b && d.DayOfWeek != DayOfWeek.Saturday && d.DayOfWeek != DayOfWeek.Sunday).DefaultIfEmpty().Min();
                    if (feast == default || length < cost * 2 + 2) continue;
                    double worth = length / (double)cost;
                    if (!best.TryGetValue(feast, out Bridge old) || worth > old.Length / (double)old.Cost + 0.001 || Math.Abs(worth - old.Length / (double)old.Cost) < 0.001 && length > old.Length) best[feast] = new Bridge { From = a, To = b, Leave = start, LeaveTo = end, Cost = cost, Length = length, Holiday = free[feast] };
                }
            }
            return best.Values.GroupBy(b => b.Leave).Select(g => g.First()).OrderBy(b => b.From).ToList();
        }
    }

    internal sealed class VacationForm : MiniForm
    {
        private int _year = DateTime.Today.Month >= 11 ? DateTime.Today.Year + 1 : DateTime.Today.Year;
        private readonly Label _title = new Label { AutoSize = true, Margin = new Padding(10, 12, 10, 3) }, _rest = new Label { AutoSize = true, Margin = new Padding(3, 6, 3, 8) };
        private readonly NumericUpDown _claim = Number(L.T("VacationClaim")), _carry = Number(L.T("VacationCarry"));
        private readonly ListView _list = new ListView { Width = 460, Height = 130, View = View.Details, FullRowSelect = true, MultiSelect = false, HideSelection = false, AccessibleName = L.T("Vacation") }, _bridges = new ListView { Width = 460, Height = 120, View = View.Details, FullRowSelect = true, MultiSelect = false, HideSelection = false, AccessibleName = L.T("VacationBridges") };
        private readonly DateTimePicker _from = Date(L.T("QuietFrom")), _to = Date(L.T("QuietTo"));
        private readonly Toggle _half = new Toggle { Text = L.T("VacationHalf"), AutoSize = true, Margin = new Padding(8, 6, 3, 3) };
        private readonly TextBox _note = new TextBox { Width = 150, MaxLength = 60, PlaceholderText = L.T("TimeNote"), AccessibleName = L.T("TimeNote") };
        private List<Vacations.Bridge> _found = new List<Vacations.Bridge>();
        private bool _filling;

        private static NumericUpDown Number(string name) { return new NumericUpDown { Minimum = 0, Maximum = 99, DecimalPlaces = 1, Increment = 0.5m, Width = 70, AccessibleName = name }; }
        private static DateTimePicker Date(string name) { return new DateTimePicker { Format = DateTimePickerFormat.Short, Width = 115, AccessibleName = name }; }
        private static Label Small(string text) { return new Label { Text = text, AutoSize = true, Margin = new Padding(3, 7, 3, 3) }; }

        public VacationForm() : base(L.T("Vacation"))
        {
            _title.Font = new Font(Font, FontStyle.Bold); _rest.Font = _title.Font;
            Button Turn(string text, int by) { Button b = Btn(text, () => { _year += by; Fill(); }); b.MinimumSize = new Size(36, 30); return b; }
            T.Controls.Add(Row(Turn("‹", -1), _title, Turn("›", 1)));
            T.Controls.Add(Row(Small(L.T("VacationClaim")), _claim, Small("   " + L.T("VacationCarry")), _carry));
            T.Controls.Add(_rest);
            _list.Columns.Add(L.T("TimeSpan"), 190); _list.Columns.Add(L.T("VacationDays"), 70, HorizontalAlignment.Right); _list.Columns.Add(L.T("TimeNote"), 175);
            T.Controls.Add(_list);
            T.Controls.Add(Row(_from, Small("–"), _to, _half));
            T.Controls.Add(Row(_note, Btn(L.T("DeadlineAdd"), Add), Btn(L.T("Remove"), Remove)));
            T.Controls.Add(Dialogs.Heading(L.T("VacationBridges")));
            _bridges.Columns.Add(L.T("TimeSpan"), 190); _bridges.Columns.Add(L.T("VacationGain"), 120); _bridges.Columns.Add(L.T("VacationFeast"), 125);
            T.Controls.Add(_bridges);
            if (!Holidays.States.Contains(Features.Settings().HolidayState)) T.Controls.Add(Hint(L.T("VacationNoState"), 460));
            T.Controls.Add(Row(Btn(L.T("VacationTake"), Take), Btn(L.T("AbsenceText"), () => { using (var f = new AbsenceForm(Chosen ?? Vacations.All.Find(v => v.To >= DateTime.Today))) f.ShowDialog(this); }), Btn(L.T("VacationPrint"), Print)));
            Finish();
            _from.ValueChanged += (s, e) => { if (_to.Value < _from.Value) _to.Value = _from.Value; };
            _claim.ValueChanged += (s, e) => { if (_filling) return; Vacations.SetClaim(_year, _claim.Value); Fill(); };
            _carry.ValueChanged += (s, e) => { if (_filling) return; Vacations.SetCarry(_year, _carry.Value); Fill(); };
            _half.CheckedChanged += (s, e) => _to.Enabled = !_half.Checked;
            _list.KeyDown += (s, e) => { if (e.KeyCode == Keys.Delete) Remove(); };
            _bridges.DoubleClick += (s, e) => Take();
            Fill();
        }

        private VacationEntry Chosen => _list.SelectedItems.Count == 0 ? null : (VacationEntry)_list.SelectedItems[0].Tag;
        private static string Range(DateTime a, DateTime b) { return a == b ? a.ToString("ddd d. MMM", L.Culture) : a.ToString("ddd d. MMM", L.Culture) + " – " + b.ToString("ddd d. MMM", L.Culture); }

        private void Fill()
        {
            _filling = true;
            _title.Text = _year.ToString();
            _claim.Value = Math.Min(99, Vacations.ClaimOf(_year)); _carry.Value = Math.Min(99, Vacations.CarryOf(_year));
            decimal used = Vacations.Used(_year), left = _claim.Value + _carry.Value - used;
            _rest.Text = L.T("VacationLeft", left.ToString("0.#", L.Culture), used.ToString("0.#", L.Culture));
            _list.Items.Clear();
            foreach (VacationEntry v in Vacations.All.Where(v => v.From.Year == _year || v.To.Year == _year)) _list.Items.Add(new ListViewItem(new[] { Range(v.From, v.To), Vacations.Days(v, _year).ToString("0.#", L.Culture), v.Note }) { Tag = v });
            _found = Vacations.Bridges(_year, Vacations.HolidaysOf, DateTime.Today, d => Vacations.On(d) != null);
            _bridges.Items.Clear();
            foreach (Vacations.Bridge b in _found) _bridges.Items.Add(new ListViewItem(new[] { Range(b.Leave, b.LeaveTo), L.T("VacationGainText", b.Cost, b.Length), b.Holiday }) { Tag = b });
            if (_from.Value.Year != _year) { DateTime start = _year == DateTime.Today.Year ? DateTime.Today : new DateTime(_year, 1, 2); _from.Value = start; _to.Value = start; }
            _filling = false;
        }

        private void Store(VacationEntry v)
        {
            List<VacationEntry> all = Vacations.All;
            if (all.Any(o => o.From <= v.To && o.To >= v.From)) { Dialogs.Error(this, L.T("VacationClash")); return; }
            all.Add(v); Vacations.All = all; Fill();
        }
        private void Add() { DateTime a = _from.Value.Date, b = _half.Checked ? a : _to.Value.Date; if ((b - a).TotalDays > 366) return; Store(new VacationEntry { From = a, To = b < a ? a : b, Half = _half.Checked, Note = _note.Text.Trim() }); _note.Text = ""; }
        private void Take() { if (_bridges.SelectedItems.Count == 0) { if (_bridges.Items.Count > 0) _bridges.Items[0].Selected = true; return; } var b = (Vacations.Bridge)_bridges.SelectedItems[0].Tag; Store(new VacationEntry { From = b.Leave, To = b.LeaveTo, Note = b.Holiday }); }
        private void Remove() { if (Chosen is VacationEntry v) { Vacations.All = Vacations.All.Where(o => o.From != v.From || o.To != v.To).ToList(); Fill(); } }

        private void Print()
        {
            var draw = new YearSheet(_year);
            using (var f = new PaperForm(L.T("VacationYear", _year), true, draw.Draw)) f.ShowDialog(this);
        }
    }

    /// <summary>Vorschau mit "Als PDF" und "Drucken" für alles, was auf eine Seite passt.</summary>
    internal sealed class PaperForm : Form
    {
        public PaperForm(string title, bool wide, PaperPages.Page draw, int pages = 1)
        {
            int page = 0; Canvas view = PaperPages.Preview(wide ? 720 : 440, wide, title, draw, () => page);
            Dialogs.Setup(this, title);
            SuspendLayout();
            TableLayoutPanel t = Dialogs.Table(1);
            t.Controls.Add(view);
            var row = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
            void B(string text, System.Action go) { var b = new Button { Text = text, AutoSize = true, MinimumSize = new Size(110, 30), Margin = new Padding(3, 6, 3, 3) }; b.Click += (s, e) => go(); row.Controls.Add(b); }
            B(L.T("PaperPdf"), () => PaperPages.SavePdf(this, title, wide, draw)); B(L.T("PaperPrint"), () => PaperPages.Print(this, title, wide, draw));
            if (pages > 1)
            {
                var where = new Label { AutoSize = true, Margin = new Padding(8, 13, 8, 3), Text = L.T("PaperPageOf", 1, pages) };
                void Go(int by) { if (page + by < 0 || page + by >= pages) return; page += by; where.Text = L.T("PaperPageOf", page + 1, pages); view.Invalidate(); }
                void Small(string text, int by, string name) { var b = new Button { Text = text, AccessibleName = name, AutoSize = true, MinimumSize = new Size(36, 30), Margin = new Padding(3, 6, 3, 3) }; b.Click += (s, e) => Go(by); row.Controls.Add(b); }
                Small("‹", -1, L.T("MonthBack")); row.Controls.Add(where); Small("›", 1, L.T("MonthOn"));
                var fresh = new Timer { Interval = 700 }; int left = 6; // Symbole, die noch geladen werden
                fresh.Tick += (s, e) => { view.Invalidate(); if (--left <= 0) fresh.Stop(); };
                fresh.Start(); FormClosed += (s, e) => fresh.Dispose();
            }
            t.Controls.Add(row);
            Controls.Add(t);
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            ThemedControls.Apply(this);
            ResumeLayout(true);
            KeyPreview = true; KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Close(); };
        }
    }

    /// <summary>Jahr auf einer Querseite: zwölf Spalten, Wochenenden, Feiertage und Urlaub.</summary>
    internal sealed class YearSheet
    {
        private readonly int _year;
        public YearSheet(int year) { _year = year; }

        public bool Draw(Graphics g, SizeF size, int n)
        {
            const float edge = 10; float top = edge + 12, w = (size.Width - 2 * edge) / 12, h = (size.Height - top - edge - 12) / 32;
            Dictionary<DateTime, string> free = Vacations.HolidaysOf(_year); List<VacationEntry> all = Vacations.All;
            using (Font big = PaperPages.Font(6.4f, FontStyle.Bold)) using (Font bold = PaperPages.Font(3.2f, FontStyle.Bold)) using (Font f = PaperPages.Font(2.7f)) using (Font tiny = PaperPages.Font(1.9f)) using (var line = new Pen(Color.FromArgb(200, 200, 200), 0.12f)) using (var gray = new SolidBrush(Color.FromArgb(70, 70, 70)))
            using (var end = new SolidBrush(Color.FromArgb(236, 238, 241))) using (var feast = new SolidBrush(Color.FromArgb(255, 226, 168))) using (var off = new SolidBrush(Color.FromArgb(126, 205, 214))) using (var cut = new StringFormat(StringFormat.GenericTypographic) { FormatFlags = StringFormatFlags.NoWrap, Trimming = StringTrimming.EllipsisCharacter, LineAlignment = StringAlignment.Center })
            {
                g.DrawString(L.T("VacationYear", _year), big, Brushes.Black, edge, edge, StringFormat.GenericTypographic);
                for (int m = 1; m <= 12; m++)
                {
                    float x = edge + (m - 1) * w;
                    g.DrawString(new DateTime(_year, m, 1).ToString("MMMM", L.Culture), bold, Brushes.Black, new RectangleF(x + 0.8f, top, w - 1, h), cut);
                    for (int d = 1; d <= DateTime.DaysInMonth(_year, m); d++)
                    {
                        var day = new DateTime(_year, m, d); var box = new RectangleF(x, top + d * h, w, h);
                        bool works = Vacations.Works(day, free); VacationEntry v = all.Find(o => day >= o.From && day <= o.To);
                        if (!works) g.FillRectangle(free.ContainsKey(day) ? feast : end, box);
                        else if (v != null) g.FillRectangle(off, v.Half ? new RectangleF(box.X, box.Y, box.Width / 2, box.Height) : box);
                        g.DrawRectangle(line, box.X, box.Y, box.Width, box.Height);
                        g.DrawString(d + " " + day.ToString("ddd", L.Culture).TrimEnd('.'), f, gray, new RectangleF(box.X + 0.8f, box.Y, w * 0.42f, h), cut);
                        string text = free.TryGetValue(day, out string name) ? name : v != null && works ? v.Note : day.DayOfWeek == DayOfWeek.Monday ? L.T("VacationWeek", ISOWeek.GetWeekOfYear(day)) : "";
                        g.DrawString(text, tiny, gray, new RectangleF(box.X + w * 0.40f, box.Y, w * 0.6f - 0.5f, h), cut);
                    }
                }
                decimal used = Vacations.Used(_year), claim = Vacations.ClaimOf(_year) + Vacations.CarryOf(_year);
                float y = size.Height - edge - 6, at = edge;
                void Mark(Brush b, string text) { g.FillRectangle(b, at, y, 5, 3.4f); g.DrawRectangle(line, at, y, 5, 3.4f); g.DrawString(text, f, gray, at + 6.4f, y, StringFormat.GenericTypographic); at += 12 + g.MeasureString(text, f, PointF.Empty, StringFormat.GenericTypographic).Width; }
                Mark(off, L.T("Vacation")); Mark(feast, L.T("VacationFeast")); Mark(end, L.T("VacationWeekend"));
                g.DrawString(L.T("VacationLeft", (claim - used).ToString("0.#", L.Culture), used.ToString("0.#", L.Culture)), bold, Brushes.Black, at + 4, y, StringFormat.GenericTypographic);
            }
            return false;
        }
    }

    /// <summary>Text für die Abwesenheitsnotiz im Mailprogramm, in vierzehn Sprachen; nichts wird verschickt.</summary>
    internal sealed class AbsenceForm : Form
    {
        private readonly DateTimePicker _from = new DateTimePicker { Format = DateTimePickerFormat.Short, Width = 115, AccessibleName = L.T("QuietFrom") }, _to = new DateTimePicker { Format = DateTimePickerFormat.Short, Width = 115, AccessibleName = L.T("QuietTo") };
        private readonly TextBox _name = new TextBox { Width = 320, MaxLength = 80 }, _deputy = new TextBox { Width = 320, MaxLength = 160 }, _text = new TextBox { Width = 440, Height = 190, Multiline = true, AcceptsReturn = true, ScrollBars = ScrollBars.Vertical, AccessibleName = L.T("AbsenceText") };
        private readonly ComboBox _language = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 200, AccessibleName = L.T("AbsenceLanguage") }, _second = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 200, AccessibleName = L.T("AbsenceSecond") };

        public AbsenceForm(VacationEntry v)
        {
            Dialogs.Setup(this, L.T("AbsenceText").TrimEnd('…'));
            SuspendLayout();
            TableLayoutPanel t = Dialogs.Table(2);
            void Line(string name, Control c) { t.Controls.Add(new Label { Text = name, AutoSize = true, Margin = new Padding(3, 7, 12, 3) }); t.Controls.Add(c); }
            _from.Value = v?.From ?? DateTime.Today.AddDays(1); _to.Value = v?.To ?? DateTime.Today.AddDays(7);
            string[] was = (ToolBox.Read("Vacation.Absence") ?? "").Split('\t');
            _name.Text = was.Length > 0 && was[0].Length > 0 ? was[0] : Times.Sender.Name; _deputy.Text = was.Length > 1 ? was[1] : "";
            var span = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
            span.Controls.Add(_from); span.Controls.Add(new Label { Text = "–", AutoSize = true, Margin = new Padding(2, 6, 2, 0) }); span.Controls.Add(_to);
            string mine = L.Languages.Any(l => l.Key == L.Culture.TwoLetterISOLanguageName) ? L.Culture.TwoLetterISOLanguageName : L.Culture.Name == "ksh" ? "ksh" : "en";
            _language.Items.AddRange(L.Languages.Select(l => l.Value).ToArray()); _language.SelectedIndex = L.Languages.ToList().FindIndex(l => l.Key == mine);
            _second.Items.Add(L.T("AbsenceNone")); _second.Items.AddRange(L.Languages.Select(l => l.Value).ToArray()); _second.SelectedIndex = mine == "en" ? 0 : 1 + L.Languages.ToList().FindIndex(l => l.Key == "en");
            Line(L.T("TimeSpan"), span); Line(L.T("AbsenceLanguage"), _language); Line(L.T("AbsenceSecond"), _second); Line(L.T("AbsenceDeputy"), _deputy); Line(L.T("Name"), _name);
            t.Controls.Add(_text); t.SetColumnSpan(_text, 2);
            var copy = new Button { Text = L.T("SnapCopy"), AutoSize = true, MinimumSize = new Size(110, 30), Margin = new Padding(3, 6, 3, 3) };
            copy.Click += (s, e) => { if (ToolBox.Copy(_text.Text) is string done) Helpers.Say(done, 2); };
            t.Controls.Add(copy); t.SetColumnSpan(copy, 2);
            Controls.Add(t);
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            ThemedControls.Apply(this);
            ResumeLayout(true);
            _from.ValueChanged += (s, e) => { if (_to.Value < _from.Value) _to.Value = _from.Value; Fill(); };
            _to.ValueChanged += (s, e) => Fill(); _language.SelectedIndexChanged += (s, e) => Fill(); _second.SelectedIndexChanged += (s, e) => Fill(); _name.TextChanged += (s, e) => Fill(); _deputy.TextChanged += (s, e) => Fill();
            FormClosed += (s, e) => ToolBox.Write("Vacation.Absence", _name.Text.Trim().Replace('\t', ' ') + "\t" + _deputy.Text.Trim().Replace('\t', ' '));
            KeyPreview = true; KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Close(); };
            Fill();
        }

        // Über L.In in der Sprache des Empfängers: L.T("AbsenceBody") L.T("AbsenceContact") L.T("AbsenceBye")
        internal static string Text1(string language, DateTime from, DateTime to, string deputy, string name)
        {
            CultureInfo c = CultureInfo.GetCultureInfo(language == "ksh" ? "de" : language);
            DateTime back = to.AddDays(1); Dictionary<DateTime, string> free = Vacations.HolidaysOf(back.Year);
            for (int i = 0; i < 14 && !Vacations.Works(back, free); i++) { back = back.AddDays(1); if (back.Year != to.Year) free = Vacations.HolidaysOf(back.Year); }
            string Day(DateTime d) => d.ToString(c.DateTimeFormat.LongDatePattern.Replace("dddd, ", "").Replace("dddd ", "").Replace(", dddd", "").Replace("dddd", "").Trim(), c);
            string text = string.Format(c, L.In(language, "AbsenceBody"), Day(from), Day(to), Day(back));
            if (deputy.Length > 0) text += "\n" + string.Format(c, L.In(language, "AbsenceContact"), deputy);
            return text + "\n\n" + L.In(language, "AbsenceBye") + (name.Length > 0 ? "\n" + name : "");
        }

        private void Fill()
        {
            string One(int i) => Text1(L.Languages[i].Key, _from.Value.Date, _to.Value.Date, _deputy.Text.Trim(), _name.Text.Trim());
            string text = One(_language.SelectedIndex);
            if (_second.SelectedIndex > 0 && _second.SelectedIndex - 1 != _language.SelectedIndex) text += "\n\n———\n\n" + One(_second.SelectedIndex - 1);
            _text.Text = text.Replace("\n", "\r\n");
        }
    }

    // ---------------------------------------------------------------------- Monatskalender

    /// <summary>Tage zum Anklicken; mit den Pfeiltasten und Bild auf/ab zu bedienen.</summary>
    internal sealed class MonthGrid : Control
    {
        private DateTime _chosen = DateTime.Today;
        public Func<DateTime, (int Events, bool Feast, bool Leave)> Marks = d => (0, false, false);
        public event System.Action Picked;
        public bool Small;
        public DateTime Month { get; private set; } = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public DateTime Chosen { get => _chosen; set { _chosen = value.Date; Month = new DateTime(value.Year, value.Month, 1); AccessibleDescription = _chosen.ToString("D", L.Culture); Invalidate(); Picked?.Invoke(); } }
        /// <summary>Erster gezeigter Tag; klein nur die Woche des gewählten.</summary>
        public DateTime First => DayTools.WeekStart(Small ? _chosen : Month);
        public int Weeks => Small ? 1 : 6;

        public MonthGrid()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable | ControlStyles.ResizeRedraw, true);
            TabStop = true; AccessibleName = L.T("MonthView"); AccessibleRole = AccessibleRole.Table;
        }

        private float HeadRow => Height / (Weeks + 0.8f) * 0.8f;
        private float Cell => (Height - HeadRow) / Weeks;
        private float Left0 => Width * 0.085f;

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            Palette look = ThemedControls.Current; Color text = look?.Text ?? ForeColor, accent = look?.Accent ?? Color.SteelBlue, back = look?.Back ?? BackColor, dim = Color.FromArgb(110, text);
            float u = DeviceDpi / 96f, w = (Width - Left0) / 7, h = Cell, r = Math.Min(w, h) * 0.46f;
            using (var font = new Font(Font.FontFamily, 13 * u, GraphicsUnit.Pixel)) using (var bold = new Font(font, FontStyle.Bold)) using (var small = new Font(Font.FontFamily, 10.5f * u, GraphicsUnit.Pixel)) using (var mid = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap })
            using (var ink = new SolidBrush(text)) using (var pale = new SolidBrush(dim)) using (var fill = new SolidBrush(accent)) using (var on = new SolidBrush(look?.OnAccent ?? Color.White)) using (var red = new SolidBrush(Contrast.Luminance(back) < 0.3 ? Color.FromArgb(0xFF, 0x8A, 0x80) : Color.FromArgb(0xC0, 0x28, 0x28))) using (var leave = new SolidBrush(Color.FromArgb(70, 0x2A, 0xB0, 0xBE)))
            {
                for (int i = 0; i < 7; i++) g.DrawString(First.AddDays(i).ToString("ddd", L.Culture).TrimEnd('.'), small, pale, new RectangleF(Left0 + i * w, 0, w, HeadRow), mid);
                for (int k = 0; k < Weeks; k++)
                {
                    DateTime monday = Enumerable.Range(0, 7).Select(i => First.AddDays(k * 7 + i)).First(d => d.DayOfWeek == DayOfWeek.Monday); float y = HeadRow + k * h;
                    g.DrawString(ISOWeek.GetWeekOfYear(monday).ToString(), small, pale, new RectangleF(0, y, Left0, h), mid);
                    for (int i = 0; i < 7; i++)
                    {
                        DateTime d = First.AddDays(k * 7 + i); var box = new RectangleF(Left0 + i * w, y, w, h); float cx = box.X + w / 2, cy = box.Y + h / 2;
                        (int events, bool feast, bool off) = Marks(d);
                        if (off) g.FillRectangle(leave, box.X, box.Y + h * 0.12f, w, h * 0.76f);
                        bool today = d == DateTime.Today, other = !Small && d.Month != Month.Month;
                        if (today) g.FillEllipse(fill, cx - r, cy - r, r * 2, r * 2);
                        if (d == _chosen) using (var pen = new Pen(today ? text : accent, Focused ? 2.4f * u : 1.6f * u)) g.DrawEllipse(pen, cx - r, cy - r, r * 2, r * 2);
                        g.DrawString(d.Day.ToString(), today ? bold : font, today ? on : other ? pale : feast || d.DayOfWeek == DayOfWeek.Sunday ? red : ink, new RectangleF(box.X, box.Y - (events > 0 ? h * 0.06f : 0), w, h), mid);
                        for (int p = 0; p < Math.Min(3, events); p++) { float s = 4 * u; g.FillEllipse(today ? on : fill, cx + (p - (Math.Min(3, events) - 1) / 2f) * s * 1.5f - s / 2, cy + r * 0.55f, s, s); }
                    }
                }
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e); Focus();
            int i = (int)((e.X - Left0) / ((Width - Left0) / 7)), k = (int)((e.Y - HeadRow) / Cell);
            if (e.X >= Left0 && e.Y >= HeadRow && i < 7 && k < Weeks) Chosen = First.AddDays(k * 7 + i);
        }
        protected override void OnMouseWheel(MouseEventArgs e) { base.OnMouseWheel(e); Chosen = Small ? _chosen.AddDays(e.Delta > 0 ? -7 : 7) : _chosen.AddMonths(e.Delta > 0 ? -1 : 1); }
        protected override bool IsInputKey(Keys k) { Keys c = k & Keys.KeyCode; return c == Keys.Left || c == Keys.Right || c == Keys.Up || c == Keys.Down || base.IsInputKey(k); }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            DateTime? to = e.KeyCode == Keys.Left ? _chosen.AddDays(-1) : e.KeyCode == Keys.Right ? _chosen.AddDays(1) : e.KeyCode == Keys.Up ? _chosen.AddDays(-7) : e.KeyCode == Keys.Down ? _chosen.AddDays(7) : e.KeyCode == Keys.PageUp ? _chosen.AddMonths(-1) : e.KeyCode == Keys.PageDown ? _chosen.AddMonths(1) : e.KeyCode == Keys.Home ? DateTime.Today : (DateTime?)null;
            if (to != null) { Chosen = to.Value; e.Handled = true; }
        }
        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
    }

    /// <summary>Ganzer Monat oder eingeklappt nur eine Woche, darunter der gewählte Tag. Titel wie überall erst unter der Maus.</summary>
    internal sealed class MonthForm : MiniForm
    {
        private const string SmallKey = "Month.Small";
        private readonly MonthGrid _grid = new MonthGrid { Margin = new Padding(3, 2, 3, 6) };
        private readonly Label _title = new Label { AutoSize = true, Margin = new Padding(8, 12, 8, 3) };
        private readonly Button _fold;
        private readonly FlowLayoutPanel _day = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Size = new Size(430, 150), Margin = new Padding(0) };
        private readonly Dictionary<DateTime, List<CalendarEvent>> _months = new Dictionary<DateTime, List<CalendarEvent>>();
        private DateTime? _loading;

        public MonthForm() : base(L.T("MonthView"))
        {
            _title.Font = new Font(Font, FontStyle.Bold);
            _grid.Small = ToolBox.Flag(SmallKey);
            Button Small(string text, System.Action go, string name) { Button b = Btn(text, go); b.MinimumSize = new Size(36, 30); b.AccessibleName = name; return b; }
            _fold = Small("", Fold, L.T("MonthFold"));
            T.Controls.Add(Row(Small("‹", () => Step(-1), L.T("MonthBack")), Small("›", () => Step(1), L.T("MonthOn")), Btn(L.T("Today"), () => _grid.Chosen = DateTime.Today), _fold, _title));
            T.Controls.Add(_grid); T.Controls.Add(_day);
            _grid.Marks = d => (Of(d).Count(e => !e.Key.StartsWith("tag|", StringComparison.Ordinal)), Of(d).Any(e => e.Color == 3 && e.Key.StartsWith("tag|", StringComparison.Ordinal)), Vacations.On(d) != null);
            Shape();
            Finish();
            _grid.Picked += Fill;
            Agenda.Changed += Again;
            FormClosed += (s, e) => Agenda.Changed -= Again;
            Fill();
        }

        private void Step(int by) { _grid.Chosen = _grid.Small ? _grid.Chosen.AddDays(7 * by) : _grid.Chosen.AddMonths(by); }
        private void Fold() { _grid.Small = !_grid.Small; ToolBox.Write(SmallKey, _grid.Small ? "1" : null); Shape(); Fill(); }
        private void Shape() { float u = DeviceDpi / 96f; _grid.Size = new Size((int)(424 * u), (int)((_grid.Small ? 72 : 262) * u)); _fold.Text = _grid.Small ? "▾" : "▴"; }
        private void Again() { _months.Clear(); Fill(); }

        private List<CalendarEvent> Of(DateTime day) { return _months.TryGetValue(new DateTime(day.Year, day.Month, 1), out List<CalendarEvent> all) ? all.Where(e => e.Start < day.AddDays(1) && (e.End > day || e.Start >= day)).ToList() : new List<CalendarEvent>(); }

        private async void Load1(DateTime month)
        {
            if (_loading != null || _months.ContainsKey(month)) return;
            _loading = month;
            List<CalendarEvent> found = null;
            try { for (int i = 0; i < 40 && found == null && !IsDisposed; i++) { found = await Agenda.Look(month, month.AddMonths(1)); if (found == null) await System.Threading.Tasks.Task.Delay(500); } }
            finally { _loading = null; }
            if (IsDisposed) return;
            _months[month] = (found ?? new List<CalendarEvent>()).Concat(Agenda.Allowed ? SpecialDays.Between(month, month.AddMonths(1)) : new List<CalendarEvent>()).OrderBy(e => !e.AllDay).ThenBy(e => e.Start).ToList();
            if (_months.Count > 14) _months.Remove(_months.Keys.OrderByDescending(m => Math.Abs((m - _grid.Month).TotalDays)).First());
            Fill();
        }

        private void Fill()
        {
            if (IsDisposed) return;
            DateTime day = _grid.Chosen;
            _title.Text = _grid.Month.ToString("MMMM yyyy", L.Culture); _title.MinimumSize = new Size(TextRenderer.MeasureText(_title.Text, _title.Font).Width + 8, 0);
            // Der Rand zeigt auch Tage der Nachbarmonate
            foreach (DateTime m in new[] { _grid.Month, new DateTime(_grid.First.Year, _grid.First.Month, 1), _grid.Month.AddMonths(1) }.Distinct()) if (!_months.ContainsKey(m)) { Load1(m); break; }
            _day.SuspendLayout();
            foreach (Control c in _day.Controls.Cast<Control>().ToList()) c.Dispose();
            _day.Controls.Clear();
            _day.Controls.Add(Dialogs.Heading(day.ToString("dddd, d. MMMM", L.Culture)));
            if (Vacations.On(day) is VacationEntry v) _day.Controls.Add(new Label { Text = "☂ " + L.T("Vacation") + (v.Note.Length > 0 ? ": " + v.Note : ""), AutoSize = true, UseMnemonic = false, Margin = new Padding(3, 3, 3, 3) });
            List<CalendarEvent> events = Of(day);
            foreach (CalendarEvent e in events)
                if (e.Color == 3 && e.Key.StartsWith("tag|", StringComparison.Ordinal)) _day.Controls.Add(new Label { Text = e.Title, AutoSize = true, UseMnemonic = false, Margin = new Padding(3, 3, 3, 3) }); // Feiertage kennt jeder
                else _day.Controls.Add(new EventRow(e, e.AllDay ? L.T("AllDay") : e.Start.ToString("t") + (e.End > e.Start ? " – " + e.End.ToString("t") : "")));
            if (events.Count == 0 && _day.Controls.Count == 1) _day.Controls.Add(new Label { Text = _loading == _grid.Month ? L.T("MonthLoading") : L.T("CalendarEmpty"), AutoSize = true, Tag = "hinweis", Margin = new Padding(3, 4, 3, 4) });
            _day.ResumeLayout();
            ThemedControls.Apply(this);
            _grid.Invalidate();
        }
    }

    // ---------------------------------------------------------------------- Gemeinsame Zeiten

    /// <summary>Wer ist wann wach und im Büro? Zeigt für einen Tag alle Orte untereinander in eigener Zeit und schlägt passende Stunden vor.</summary>
    internal sealed class MeetingTimeForm : MiniForm
    {
        internal sealed class Person { public string Name = "", Zone = ""; public int From = 9, To = 17; }
        private const string Key = "Meeting.People";
        private readonly List<Person> _all = new List<Person>();
        private readonly ComboBox _city = new ComboBox { Width = 220, DropDownStyle = ComboBoxStyle.DropDown, AutoCompleteMode = AutoCompleteMode.SuggestAppend, AutoCompleteSource = AutoCompleteSource.ListItems, AccessibleName = L.T("ClockCity") };
        private readonly NumericUpDown _start = Hour(9), _end = Hour(17);
        private readonly DateTimePicker _day = new DateTimePicker { Format = DateTimePickerFormat.Short, Width = 125, AccessibleName = L.T("HubDate") };
        private readonly Canvas _chart;
        private readonly Label _best = new Label { AutoSize = true, MaximumSize = new Size(620, 0), Margin = new Padding(3, 4, 3, 6) };
        private int _hour = -1;

        private static NumericUpDown Hour(int v) { return new NumericUpDown { Minimum = 0, Maximum = 24, Value = v, Width = 50, AccessibleName = L.T("MeetingHours") }; }
        private sealed class Pick { public string Text, Zone; public override string ToString() { return Text; } }

        public MeetingTimeForm() : base(L.T("MeetingTime"))
        {
            foreach (string[] p in ToolBox.Lines(Key).Select(l => l.Split('\t'))) if (p.Length == 4 && int.TryParse(p[2], out int a) && int.TryParse(p[3], out int b)) _all.Add(new Person { Name = p[0], Zone = p[1], From = Math.Clamp(a, 0, 24), To = Math.Clamp(b, 0, 24) });
            if (_all.Count == 0) { _all.Add(new Person { Name = L.T("MeetingHere"), Zone = TimeZoneInfo.Local.Id }); foreach (ClockPlace c in WorldClock.Places.Take(5)) _all.Add(new Person { Name = c.Name, Zone = c.Zone }); }
            _city.Items.AddRange(WorldClock.Cities.Select(c => new Pick { Text = c.Split('|')[0], Zone = c.Split('|')[1] }).Concat(TimeZoneInfo.GetSystemTimeZones().Select(z => new Pick { Text = z.DisplayName, Zone = z.Id })).ToArray());
            _day.Value = DateTime.Today.AddDays(1);
            T.Controls.Add(Hint(L.T("MeetingHint"), 620));
            T.Controls.Add(Row(_day));
            T.Controls.Add(_chart = new Canvas(620, 60, L.T("MeetingTime"), Draw) { Cursor = Cursors.Hand });
            T.Controls.Add(_best);
            T.Controls.Add(Row(_city, new Label { Text = L.T("MeetingHours"), AutoSize = true, Margin = new Padding(8, 7, 3, 3) }, _start, new Label { Text = "–", AutoSize = true, Margin = new Padding(0, 7, 0, 3) }, _end));
            T.Controls.Add(Row(Btn(L.T("DeadlineAdd"), Add), Btn(L.T("MeetingDrop"), () => { if (_all.Count > 1) { _all.RemoveAt(_all.Count - 1); Keep(); } }), Btn(L.T("MeetingCopy"), () => { if (_hour >= 0) Copy(Line(_hour)); })));
            Finish();
            _day.ValueChanged += (s, e) => Fill();
            _chart.MouseDown += (s, e) => { float left = _chart.Width * 0.24f; if (e.X >= left) { _hour = Math.Clamp((int)((e.X - left) / (_chart.Width - left) * 24), 0, 23); Show1(); } };
            Fill();
        }

        private void Add()
        {
            var pick = _city.SelectedItem as Pick ?? _city.Items.Cast<Pick>().FirstOrDefault(p => p.Text.Equals(_city.Text.Trim(), StringComparison.CurrentCultureIgnoreCase));
            if (pick == null || _end.Value <= _start.Value) { _city.Focus(); return; }
            if (_all.Count >= 10) return;
            _all.Add(new Person { Name = pick.Text.Length > 30 ? pick.Text.Substring(0, 30) : pick.Text, Zone = pick.Zone, From = (int)_start.Value, To = (int)_end.Value });
            _city.Text = ""; Keep();
        }
        private void Keep() { ToolBox.Write(Key, string.Join("\n", _all.Select(p => p.Name.Replace('\t', ' ') + "\t" + p.Zone + "\t" + p.From + "\t" + p.To))); Fill(); }

        private static DateTime? In(Person p, DateTime local)
        {
            try { return TimeZoneInfo.ConvertTimeFromUtc(TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(local, DateTimeKind.Unspecified), TimeZoneInfo.Local), TimeZoneInfo.FindSystemTimeZoneById(p.Zone)); }
            catch (Exception ex) when (ex is TimeZoneNotFoundException || ex is InvalidTimeZoneException || ex is ArgumentException || ex is System.Security.SecurityException) { return null; } // auch die Stunde, die es bei der Umstellung nicht gibt
        }

        /// <summary>2 im Büro, 1 wach (7 bis 21 Uhr, auch am Wochenende), 0 Nacht.</summary>
        internal static int Grade(Person p, DateTime? there)
        {
            if (!(there is DateTime t)) return 0;
            double h = t.TimeOfDay.TotalHours;
            if (h >= p.From && h < p.To && t.DayOfWeek != DayOfWeek.Saturday && t.DayOfWeek != DayOfWeek.Sunday) return 2;
            return h >= 7 && h < 21 ? 1 : 0;
        }

        private void Fill()
        {
            _chart.Height = (int)((_all.Count * 26 + 26) * DeviceDpi / 96f);
            int[] sums = Enumerable.Range(0, 24).Select(Worth).ToArray();
            _hour = sums.Max() <= 0 ? -1 : Array.IndexOf(sums, sums.Max());
            Show1();
        }
        /// <summary>Wen es nachts trifft, wiegt schwerer als zwei im Büro.</summary>
        private int Worth(int hour) { int sum = 0; foreach (Person p in _all) { int g = Grade(p, In(p, _day.Value.Date.AddHours(hour))); sum += g == 2 ? 3 : g == 1 ? 1 : -4; } return sum; }
        private string Line(int hour)
        {
            DateTime at = _day.Value.Date.AddHours(hour);
            return at.ToString("ddd d. MMM", L.Culture) + ": " + string.Join(" · ", _all.Select(p => In(p, at) is DateTime t ? t.ToString("t", L.Culture) + " " + p.Name + (t.Date != at.Date ? " (" + t.ToString("ddd", L.Culture) + ")" : "") : p.Name + " –"));
        }
        private void Show1() { _best.Text = _hour < 0 ? L.T("MeetingNoHour") : (_all.All(p => Grade(p, In(p, _day.Value.Date.AddHours(_hour))) == 2) ? "✓ " : "") + Line(_hour); _chart.Invalidate(); }

        private void Draw(Graphics g, Size size)
        {
            Palette look = ThemedControls.Current; Color text = look?.Text ?? ForeColor, back = look?.Back ?? BackColor, accent = look?.Accent ?? Color.SteelBlue;
            float u = DeviceDpi / 96f, left = size.Width * 0.24f, w = (size.Width - left) / 24, h = 26 * u;
            Color office = Contrast.Mix(back, Color.FromArgb(0x35, 0xA8, 0x5C), 0.75f), awake = Contrast.Mix(back, Color.FromArgb(0xD8, 0xA0, 0x2A), 0.45f), night = Contrast.Mix(back, text, 0.10f);
            using (var font = new Font(Font.FontFamily, 11 * u, GraphicsUnit.Pixel)) using (var tiny = new Font(Font.FontFamily, 10 * u, GraphicsUnit.Pixel)) using (var ink = new SolidBrush(text)) using (var mid = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap }) using (var name = new StringFormat { LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap, Trimming = StringTrimming.EllipsisCharacter })
            {
                for (int i = 0; i < _all.Count; i++)
                {
                    Person p = _all[i]; float y = i * h;
                    g.DrawString(p.Name, font, ink, new RectangleF(0, y, left - 4 * u, h), name);
                    for (int k = 0; k < 24; k++)
                    {
                        DateTime? there = In(p, _day.Value.Date.AddHours(k)); int grade = Grade(p, there); Color c = grade == 2 ? office : grade == 1 ? awake : night;
                        using (var b = new SolidBrush(c)) g.FillRectangle(b, left + k * w + 0.5f, y + 2 * u, w - 1, h - 4 * u);
                        if (there is DateTime t) using (var on = new SolidBrush(Contrast.Luminance(c) > 0.35 ? Color.Black : Color.White)) g.DrawString(t.Hour.ToString(), tiny, on, new RectangleF(left + k * w - w, y, w * 3, h), mid);
                    }
                }
                if (_hour >= 0) using (var pen = new Pen(accent, 2.2f * u)) g.DrawRectangle(pen, left + _hour * w, u, w, _all.Count * h - 2 * u);
                float foot = _all.Count * h + 4 * u, x = left;
                foreach ((Color c, string t) in new[] { (office, L.T("MeetingOffice")), (awake, L.T("MeetingAwake")), (night, L.T("MeetingNight")) }) { using (var b = new SolidBrush(c)) g.FillRectangle(b, x, foot + 3 * u, 12 * u, 12 * u); g.DrawString(t, tiny, ink, x + 15 * u, foot + 2 * u); x += 24 * u + g.MeasureString(t, tiny).Width; }
            }
        }
    }
}
