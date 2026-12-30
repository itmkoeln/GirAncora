using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace GirAncora
{
    /// <summary>Übersicht der Zeiterfassung: starten, stoppen, nachtragen, auswerten.</summary>
    internal sealed class TimeForm : MiniForm
    {
        private const int Wide = 640;
        private readonly ComboBox _project = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 340, AccessibleName = L.T("TimeProject") };
        private readonly TextBox _note = new TextBox { Width = 340, MaxLength = 200, PlaceholderText = L.T("TimeNote"), AccessibleName = L.T("TimeNote") };
        private readonly Button _go;
        private readonly Label _run = new Label { AutoSize = true, Margin = new Padding(8, 8, 3, 3) }, _title = new Label { AutoSize = true, Margin = new Padding(10, 12, 10, 3) }, _sum = new Label { AutoSize = true, Margin = new Padding(3, 4, 3, 6) };
        private readonly ComboBox _span;
        private readonly Canvas _chart;
        private readonly ListView _list = new ListView { Width = Wide, Height = 170, View = View.Details, FullRowSelect = true, MultiSelect = false, HideSelection = false, AccessibleName = L.T("TimeOverview") };
        private readonly Timer _tick = new Timer { Interval = 1000 };
        private DateTime _day = DateTime.Today;
        private List<string> _ids = new List<string>();
        private bool _filling;
        private static TimeBook Book => Times.Book;

        public TimeForm() : base(L.T("TimeTracking"))
        {
            _title.Font = new Font(Font, FontStyle.Bold); _run.Font = _title.Font;
            _go = Btn("", Toggle);
            T.Controls.Add(Row(_project, _go, _run));
            T.Controls.Add(_note);
            _span = Combo(110, 1, L.T("TimeDay"), L.T("TimeWeek"), L.T("TimeMonth")); _span.AccessibleName = L.T("TimeOverview"); _span.Margin = new Padding(3, 9, 3, 3);
            T.Controls.Add(Row(_span, Small("‹", () => Go(-1)), _title, Small("›", () => Go(1))));
            T.Controls.Add(_chart = new Canvas(Wide, 130, L.T("TimeOverview"), Chart));
            T.Controls.Add(_sum);
            _list.Columns.Add(L.T("HubDate"), 90); _list.Columns.Add(L.T("TimeSpan"), 100); _list.Columns.Add(L.T("TimeLength"), 70, HorizontalAlignment.Right); _list.Columns.Add(L.T("TimeProject"), 180); _list.Columns.Add(L.T("TimeNote"), 175);
            T.Controls.Add(_list);
            T.Controls.Add(Row(Btn(L.T("TimeAdd"), () => Edit(null)), Btn(L.T("SnapEdit"), () => Edit(Chosen)), Btn(L.T("Remove"), Remove)));
            T.Controls.Add(Row(Btn(L.T("TimeClients"), Clients), Btn(L.T("TimeSheet"), () => { using (var f = new SheetForm()) f.ShowDialog(this); }), Btn(L.T("TimeSettings"), () => { using (var f = new TimeSettingsForm()) f.ShowDialog(this); Fill(); })));
            Finish();
            _span.SelectedIndexChanged += (s, e) => Fill();
            _list.DoubleClick += (s, e) => Edit(Chosen);
            _list.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) Edit(Chosen); else if (e.KeyCode == Keys.Delete) Remove(); };
            _note.Leave += (s, e) => Times.SetNote(_note.Text.Trim());
            _project.SelectedIndexChanged += (s, e) => State();
            _tick.Tick += (s, e) => State();
            Times.Changed += Fill;
            FormClosing += (s, e) => Times.SetNote(_note.Text.Trim());
            FormClosed += (s, e) => { Times.Changed -= Fill; _tick.Dispose(); };
            if (Times.Now is Times.Run run) _note.Text = run.Note;
            Fill();
            _tick.Start();
            if (_ids.Count == 0) Shown += (s, e) => Clients();
        }

        private static Button Small(string text, System.Action click) { Button b = Btn(text, click); b.MinimumSize = new Size(36, 30); return b; }
        private TimeEntry Chosen => _list.SelectedItems.Count == 0 ? null : (TimeEntry)_list.SelectedItems[0].Tag;
        private void Go(int by) { _day = _span.SelectedIndex == 0 ? _day.AddDays(by) : _span.SelectedIndex == 1 ? _day.AddDays(7 * by) : _day.AddMonths(by); Fill(); }

        private (DateTime From, DateTime To) Span()
        {
            if (_span.SelectedIndex == 0) return (_day.Date, _day.Date.AddDays(1));
            if (_span.SelectedIndex == 1) { DateTime w = DayTools.WeekStart(_day); return (w, w.AddDays(7)); }
            var m = new DateTime(_day.Year, _day.Month, 1); return (m, m.AddMonths(1));
        }

        internal static List<TimeProject> Active() { return Book.Projects.Where(p => !p.Gone && Book.ClientOf(p)?.Gone != true).OrderBy(Book.Title, StringComparer.CurrentCultureIgnoreCase).ToList(); }

        private void Fill()
        {
            if (_filling || IsDisposed) return;
            _filling = true;
            try
            {
                string was = _project.SelectedIndex >= 0 && _project.SelectedIndex < _ids.Count ? _ids[_project.SelectedIndex] : Times.Now?.Project ?? Book.Entries.Where(e => !e.Gone).OrderByDescending(e => e.End).FirstOrDefault()?.Project;
                List<TimeProject> all = Active();
                List<string> ids = all.Select(p => p.Id).ToList(), names = all.Select(Book.Title).ToList();
                if (!ids.SequenceEqual(_ids) || !names.SequenceEqual(_project.Items.Cast<string>()))
                {
                    _ids = ids; _project.Items.Clear(); _project.Items.AddRange(names.ToArray());
                    _project.SelectedIndex = _ids.Count == 0 ? -1 : Math.Max(0, _ids.IndexOf(was));
                }
                (DateTime from, DateTime to) = Span();
                _title.Text = _span.SelectedIndex == 0 ? from.ToString("dddd, d. MMMM yyyy", L.Culture) : _span.SelectedIndex == 1 ? from.ToString("d", L.Culture) + " – " + to.AddDays(-1).ToString("d", L.Culture) : from.ToString("MMMM yyyy", L.Culture);
                _title.MinimumSize = new Size(TextRenderer.MeasureText(_title.Text, _title.Font).Width + 8, 0);
                List<TimeEntry> rows = Book.Between(from, to).ToList();
                TimeEntry chosen = Chosen;
                _list.BeginUpdate(); _list.Items.Clear();
                foreach (TimeEntry e in rows.AsEnumerable().Reverse())
                {
                    DateTime a = e.Start.ToLocalTime(), b = e.End.ToLocalTime();
                    _list.Items.Add(new ListViewItem(new[] { a.ToString("ddd d. MMM", L.Culture), a.ToString("t", L.Culture) + "–" + b.ToString("t", L.Culture), DayTools.Hours(TimeBook.Rounded(e.End - e.Start, 0)), Book.Title(Book.Project(e.Project)), e.Note }) { Tag = e, Selected = e.Id == chosen?.Id });
                }
                _list.EndUpdate();
                TimeSpan sum = Total(rows, 0), rounded = Total(rows, Times.Sender.Round);
                decimal money = rows.Sum(e => TimeBook.Amount(TimeBook.Rounded(e.End - e.Start, Times.Sender.Round), Book.Rate(Book.Project(e.Project))));
                _sum.Text = L.T("TimeSum", DayTools.Hours(sum)) + (rounded != sum ? "   " + L.T("TimeSumRounded", DayTools.Hours(rounded)) : "") + (money > 0 ? "   " + money.ToString("N2", L.Culture) + " " + Times.Sender.Currency : "");
                _chart.Invalidate();
            }
            finally { _filling = false; }
            State();
        }

        internal static TimeSpan Total(IEnumerable<TimeEntry> rows, int round) { return TimeSpan.FromMinutes(rows.Sum(e => TimeBook.Rounded(e.End - e.Start, round).TotalMinutes)); }

        private void State()
        {
            Times.Run run = Times.Now;
            bool same = run != null && (_project.SelectedIndex < 0 || _ids.ElementAtOrDefault(_project.SelectedIndex) == run.Project);
            string text = run == null ? L.T("TimeStart") : same ? L.T("TimeStopShort") : L.T("TimeSwitch");
            if (_go.Text != text) _go.Text = text;
            _go.Enabled = same || _project.SelectedIndex >= 0;
            _run.Text = run == null ? "" : "● " + Times.Live;
        }

        private void Toggle()
        {
            string id = _ids.ElementAtOrDefault(_project.SelectedIndex);
            if (Times.Now != null && (id == null || Times.Now.Project == id)) { Times.SetNote(_note.Text.Trim()); Times.Stop(); _note.Text = ""; }
            else if (id != null) { if (Times.Now != null) { Times.SetNote(_note.Text.Trim()); _note.Text = ""; } Times.Start(id, null, _note.Text.Trim()); }
            State();
        }

        private void Edit(TimeEntry entry)
        {
            if (Active().Count == 0) { Clients(); if (Active().Count == 0) return; }
            using (var f = new TimeEntryForm(entry, _ids.ElementAtOrDefault(_project.SelectedIndex), Span().From <= DateTime.Today && Span().To > DateTime.Today ? DateTime.Today : Span().From))
            {
                if (f.ShowDialog(this) != DialogResult.OK) return;
                if (entry == null) Book.Entries.Add(entry = new TimeEntry());
                f.Take(entry);
                Wrong(Times.Keep(entry));
            }
        }

        private void Remove()
        {
            if (!(Chosen is TimeEntry e) || !MessageForm.Ask(this, L.T("TimeTracking"), L.T("TimeRemoveAsk"))) return;
            e.Gone = true; Wrong(Times.Keep(e));
        }

        private void Wrong(string text) { if (text != null) Dialogs.Error(this, text); }
        private void Clients() { using (var f = new ClientsForm()) f.ShowDialog(this); Fill(); }

        private void Chart(Graphics g, Size size)
        {
            Palette look = ThemedControls.Current;
            Color text = look?.Text ?? ForeColor, accent = look?.Accent ?? Color.SteelBlue, faint = Color.FromArgb(60, text);
            float u = DeviceDpi / 96f;
            (DateTime from, DateTime to) = Span();
            using (var font = new Font(Font.FontFamily, 11 * u, GraphicsUnit.Pixel)) using (var ink = new SolidBrush(text)) using (var bar = new SolidBrush(accent)) using (var line = new Pen(faint)) using (var mid = new StringFormat { Alignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap }) using (var right = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap, Trimming = StringTrimming.EllipsisCharacter })
            {
                if (_span.SelectedIndex == 0)
                {
                    var by = Book.Between(from, to).GroupBy(e => e.Project).Select(x => (Name: Book.Title(Book.Project(x.Key)), Time: Total(x, 0))).OrderByDescending(x => x.Time).Take(5).ToList();
                    if (by.Count == 0) { g.DrawString(L.T("TimeNone"), font, ink, new RectangleF(0, size.Height / 2f - 9 * u, size.Width, 24 * u), mid); return; }
                    float h = size.Height / 5f, left = size.Width * 0.36f, most = (float)by.Max(x => x.Time.TotalMinutes);
                    for (int i = 0; i < by.Count; i++)
                    {
                        g.DrawString(by[i].Name, font, ink, new RectangleF(0, h * i, left - 8 * u, h), right);
                        float w = (size.Width - left - 70 * u) * (float)by[i].Time.TotalMinutes / Math.Max(1, most);
                        g.FillRectangle(bar, left, h * i + h * 0.2f, Math.Max(2, w), h * 0.6f);
                        g.DrawString(DayTools.Hours(by[i].Time), font, ink, left + w + 5 * u, h * i + h / 2 - 8 * u);
                    }
                    return;
                }
                int days = (to - from).Days; float step = size.Width / (float)days, foot = 20 * u, top = 18 * u, room = size.Height - foot - top;
                double[] hours = Enumerable.Range(0, days).Select(i => Total(Book.Between(from.AddDays(i), from.AddDays(i + 1)), 0).TotalHours).ToArray();
                double max = Math.Max(1, hours.Max());
                g.DrawLine(line, 0, size.Height - foot, size.Width, size.Height - foot);
                for (int i = 0; i < days; i++)
                {
                    DateTime d = from.AddDays(i); float x = step * i, h = (float)(hours[i] / max) * room;
                    if (h > 0) { using (GraphicsPath p = DockForm.RoundRect(new RectangleF(x + step * 0.18f, size.Height - foot - h, step * 0.64f, h), Math.Min(3 * u, h / 2))) g.FillPath(bar, p); }
                    if (hours[i] > 0 && days <= 7) g.DrawString(DayTools.Hours(TimeSpan.FromHours(hours[i])), font, ink, new RectangleF(x, size.Height - foot - h - 17 * u, step, 17 * u), mid);
                    if (days <= 7 || i % 2 == 0) using (var name = new Font(font, d == DateTime.Today ? FontStyle.Bold : FontStyle.Regular)) g.DrawString(days <= 7 ? d.ToString("ddd d.", L.Culture) : d.Day.ToString(), name, ink, new RectangleF(x - step, size.Height - foot + 3 * u, step * 3, foot), mid);
                }
                if (days > 7) g.DrawString(L.T("TimeMost", DayTools.Hours(TimeSpan.FromHours(hours.Max()))), font, ink, new RectangleF(0, 0, size.Width - 2, 17 * u), new StringFormat { Alignment = StringAlignment.Far });
            }
        }
    }

    /// <summary>Eine Zeit nachtragen oder ändern.</summary>
    internal sealed class TimeEntryForm : Form
    {
        private readonly ComboBox _project = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 320, AccessibleName = L.T("TimeProject") };
        private readonly DateTimePicker _day = new DateTimePicker { Format = DateTimePickerFormat.Short, Width = 130, AccessibleName = L.T("HubDate") }, _from = Clock(L.T("QuietFrom")), _to = Clock(L.T("QuietTo"));
        private readonly TextBox _note = new TextBox { Width = 320, MaxLength = 200 };
        private readonly List<TimeProject> _all;
        private static DateTimePicker Clock(string name) { return new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = L.Culture.DateTimeFormat.ShortTimePattern, ShowUpDown = true, Width = 90, AccessibleName = name }; }

        public TimeEntryForm(TimeEntry e, string project, DateTime day)
        {
            Dialogs.Setup(this, e == null ? L.T("TimeAdd").TrimEnd('…') : L.T("TimeEntry"));
            SuspendLayout();
            TableLayoutPanel t = Dialogs.Table(2);
            _all = TimeForm.Active();
            if (e != null && _all.All(p => p.Id != e.Project) && Times.Book.Project(e.Project) is TimeProject old) _all.Add(old);
            _project.Items.AddRange(_all.Select(Times.Book.Title).ToArray());
            int at = _all.FindIndex(p => p.Id == (e?.Project ?? project)); _project.SelectedIndex = _all.Count == 0 ? -1 : Math.Max(0, at);
            DateTime now = DateTime.Now, a = e?.Start.ToLocalTime() ?? day.Date.AddHours(9), b = e?.End.ToLocalTime() ?? (day.Date == now.Date && now.Hour >= 9 ? now : day.Date.AddHours(10));
            _day.Value = a.Date; _from.Value = a; _to.Value = b; _note.Text = e?.Note ?? "";
            var clock = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
            clock.Controls.Add(_from); clock.Controls.Add(new Label { Text = "–", AutoSize = true, Margin = new Padding(2, 6, 2, 0) }); clock.Controls.Add(_to);
            void Line(string name, Control c) { t.Controls.Add(new Label { Text = name, AutoSize = true, Margin = new Padding(3, 7, 12, 3) }); t.Controls.Add(c); }
            Line(L.T("TimeProject"), _project); Line(L.T("HubDate"), _day); Line(L.T("TimeSpan"), clock); Line(L.T("TimeNote"), _note);
            Controls.Add(t); Controls.Add(Dialogs.OkCancel(this));
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            ThemedControls.Apply(this);
            ResumeLayout(true);
            FormClosing += (s, x) => { if (DialogResult == DialogResult.OK && (_project.SelectedIndex < 0 || Range().To <= Range().From)) { x.Cancel = true; Dialogs.Error(this, L.T("TimeWrong")); } };
        }

        /// <summary>Ende vor dem Beginn heißt: über Mitternacht.</summary>
        internal static (DateTime From, DateTime To) Range(DateTime day, TimeSpan from, TimeSpan to)
        {
            var a = new TimeSpan(from.Hours, from.Minutes, 0); var b = new TimeSpan(to.Hours, to.Minutes, 0);
            return (day.Date + a, day.Date + b + (b < a ? TimeSpan.FromDays(1) : TimeSpan.Zero));
        }
        private (DateTime From, DateTime To) Range() { return Range(_day.Value, _from.Value.TimeOfDay, _to.Value.TimeOfDay); }

        public void Take(TimeEntry e)
        {
            (DateTime from, DateTime to) = Range();
            e.Project = _all[_project.SelectedIndex].Id; e.Note = _note.Text.Trim();
            // Unveränderte Angaben behalten ihre Sekunden
            if (e.End == default || e.Start.ToLocalTime().ToString("g") != from.ToString("g")) e.Start = from.ToUniversalTime();
            if (e.End == default || e.End.ToLocalTime().ToString("g") != to.ToString("g")) e.End = to.ToUniversalTime();
        }
    }

    /// <summary>Kunden und ihre Projekte.</summary>
    internal sealed class ClientsForm : Form
    {
        private readonly ListView _list = new ListView { Width = 470, Height = 230, View = View.Details, FullRowSelect = true, MultiSelect = false, HideSelection = false, AccessibleName = L.T("TimeClients") };
        private static TimeBook Book => Times.Book;

        public ClientsForm()
        {
            Dialogs.Setup(this, L.T("TimeClients").TrimEnd('…'));
            SuspendLayout();
            TableLayoutPanel t = Dialogs.Table(1);
            _list.Columns.Add(L.T("TimeProject"), 320); _list.Columns.Add(L.T("TimeRate"), 120, HorizontalAlignment.Right);
            t.Controls.Add(new Label { Text = L.T("TimeClientsHint"), AutoSize = true, Tag = "hinweis", MaximumSize = new Size(470, 0), Margin = new Padding(3, 2, 3, 6) });
            t.Controls.Add(_list);
            var row = new FlowLayoutPanel { AutoSize = true, MaximumSize = new Size(480, 0), Margin = Padding.Empty };
            Button B(string text, System.Action go) { var b = new Button { Text = text, AutoSize = true, MinimumSize = new Size(100, 30), Margin = new Padding(3, 6, 3, 3) }; b.Click += (s, e) => go(); row.Controls.Add(b); return b; }
            B(L.T("TimeNewClient"), () => EditClient(null)); B(L.T("TimeNewProject"), () => EditProject(null)); B(L.T("SnapEdit"), Edit); B(L.T("Remove"), Remove);
            t.Controls.Add(row);
            Controls.Add(t);
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            ThemedControls.Apply(this);
            ResumeLayout(true);
            _list.DoubleClick += (s, e) => Edit();
            KeyPreview = true; KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Close(); else if (_list.Focused && e.KeyCode == Keys.Delete) Remove(); else if (_list.Focused && e.KeyCode == Keys.Enter) Edit(); };
            Fill(null);
        }

        private TimeThing Chosen => _list.SelectedItems.Count == 0 ? null : (TimeThing)_list.SelectedItems[0].Tag;

        private void Fill(string select)
        {
            _list.Items.Clear();
            string Money(decimal d) => d <= 0 ? "" : d.ToString("N2", L.Culture) + " " + Times.Sender.Currency;
            foreach (TimeClient c in Book.Clients.Where(c => !c.Gone).OrderBy(c => c.Name, StringComparer.CurrentCultureIgnoreCase))
            {
                _list.Items.Add(new ListViewItem(new[] { c.Name, Money(c.Rate) }) { Tag = c, Selected = c.Id == select, Font = new Font(_list.Font, FontStyle.Bold) });
                foreach (TimeProject p in Book.Projects.Where(p => !p.Gone && p.Client == c.Id).OrderBy(p => p.Name, StringComparer.CurrentCultureIgnoreCase)) _list.Items.Add(new ListViewItem(new[] { "      " + p.Name, p.Rate >= 0 ? Money(p.Rate) : "" }) { Tag = p, Selected = p.Id == select });
            }
        }

        private void Edit() { if (Chosen is TimeClient c) EditClient(c); else if (Chosen is TimeProject p) EditProject(p); }

        private void EditClient(TimeClient c)
        {
            using (var f = new FieldsForm(c == null ? L.T("TimeNewClient").TrimEnd('…') : c.Name, null, (L.T("Name"), c?.Name, 1), (L.T("TimeAddress"), c?.Address, 3), (L.T("TimeRate"), c == null || c.Rate == 0 ? "" : c.Rate.ToString("N2", L.Culture), 1)))
            {
                f.Check = v => v[0].Length == 0 ? L.T("TimeNeedName") : Rate(v[2], 0) == null ? L.T("TimeBadRate") : null;
                if (f.ShowDialog(this) != DialogResult.OK) return;
                bool fresh = c == null;
                if (fresh) Book.Clients.Add(c = new TimeClient());
                c.Name = f.Values[0]; c.Address = f.Values[1]; c.Rate = Rate(f.Values[2], 0).Value;
                if (fresh) { var first = new TimeProject { Client = c.Id, Name = L.T("TimeFirstProject"), Changed = DateTime.UtcNow }; Book.Projects.Add(first); } // gleich etwas zum Starten
                Keep(c);
            }
        }

        private void EditProject(TimeProject p)
        {
            List<TimeClient> clients = Book.Clients.Where(c => !c.Gone).OrderBy(c => c.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
            if (clients.Count == 0) { EditClient(null); return; }
            string client = p?.Client ?? (Chosen as TimeClient)?.Id ?? (Chosen as TimeProject)?.Client;
            var choose = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 320, AccessibleName = L.T("TimeClient") };
            choose.Items.AddRange(clients.Select(c => c.Name).ToArray()); choose.SelectedIndex = Math.Max(0, clients.FindIndex(c => c.Id == client));
            using (var f = new FieldsForm(p == null ? L.T("TimeNewProject").TrimEnd('…') : p.Name, (L.T("TimeClient"), choose), (L.T("Name"), p?.Name, 1), (L.T("TimeRate"), p == null || p.Rate < 0 ? "" : p.Rate.ToString("N2", L.Culture), 1), (L.T("TimeMatch"), p?.Match, 3)).WithNote(L.T("TimeMatchHint")))
            {
                f.Check = v => v[0].Length == 0 ? L.T("TimeNeedName") : Rate(v[1], -1) == null ? L.T("TimeBadRate") : null;
                if (f.ShowDialog(this) != DialogResult.OK) return;
                if (p == null) Book.Projects.Add(p = new TimeProject());
                p.Client = clients[choose.SelectedIndex].Id; p.Name = f.Values[0]; p.Rate = Rate(f.Values[1], -1).Value; p.Match = f.Values[2];
                Keep(p);
            }
        }

        /// <summary>Leer = none; null = nicht lesbar.</summary>
        internal static decimal? Rate(string text, decimal none)
        {
            text = new string((text ?? "").Where(c => char.IsDigit(c) || c == '.' || c == ',' || c == '-').ToArray());
            if (text.Length == 0) return none;
            try { double v = Answers.Number(text); return v < 0 || v > 100000 ? (decimal?)null : Math.Round((decimal)v, 2); } catch (Exception ex) when (ex is FormatException || ex is OverflowException) { return null; }
        }

        private void Remove()
        {
            if (!(Chosen is TimeThing t) || !MessageForm.Ask(this, Text, L.T("TimeRemoveClient"))) return;
            t.Gone = true; Keep(t);
        }

        private void Keep(TimeThing t) { string wrong = Times.Keep(t); Fill(t.Id); if (wrong != null) Dialogs.Error(this, wrong); }
    }

    /// <summary>Einfaches Formular aus benannten Feldern; Zeilen über 1 werden mehrzeilig.</summary>
    internal sealed class FieldsForm : Form
    {
        private readonly List<TextBox> _boxes = new List<TextBox>();
        private readonly Label _note = new Label { AutoSize = true, Tag = "hinweis", MaximumSize = new Size(440, 0), Margin = new Padding(3, 4, 3, 4), Visible = false };
        public string[] Values => _boxes.Select(b => b.Text.Replace("\r", "").Trim()).ToArray();
        public Func<string[], string> Check;
        public FieldsForm WithNote(string text) { _note.Text = text; _note.Visible = true; return this; }

        public FieldsForm(string title, (string Name, Control Control)? extra, params (string Name, string Value, int Lines)[] fields)
        {
            Dialogs.Setup(this, title);
            SuspendLayout();
            TableLayoutPanel t = Dialogs.Table(2);
            void Line(string name, Control c) { t.Controls.Add(new Label { Text = name, AutoSize = true, Margin = new Padding(3, 7, 12, 3) }); t.Controls.Add(c); }
            if (extra is (string, Control) x) Line(x.Name, x.Control);
            foreach ((string name, string value, int lines) in fields)
            {
                var box = new TextBox { Width = 320, Text = (value ?? "").Replace("\r", "").Replace("\n", "\r\n"), AccessibleName = name, MaxLength = 500 };
                if (lines > 1) { box.Multiline = true; box.AcceptsReturn = true; box.ScrollBars = ScrollBars.Vertical; box.Height = 20 * lines + 8; }
                _boxes.Add(box); Line(name, box);
            }
            t.Controls.Add(_note); t.SetColumnSpan(_note, 2);
            Controls.Add(t); Controls.Add(Dialogs.OkCancel(this));
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            ThemedControls.Apply(this);
            ResumeLayout(true);
            ActiveControl = _boxes[0];
            FormClosing += (s, e) => { if (DialogResult == DialogResult.OK && Check?.Invoke(Values) is string wrong) { e.Cancel = true; Dialogs.Error(this, wrong); } };
        }
    }

    /// <summary>Nach einer Abwesenheit: Zählt die Zeit?</summary>
    internal sealed class AwayForm : Form
    {
        public static void Ask(DateTime from, DateTime to, System.Action done)
        {
            var f = new AwayForm(from, to);
            f.FormClosed += (s, e) => done();
            Helpers.Place(f); f.Show(); f.Activate();
        }

        private AwayForm(DateTime from, DateTime to)
        {
            string project = Times.Now?.Project, note = Times.Now?.Note;
            Dialogs.Setup(this, L.T("TimeAway"));
            SuspendLayout();
            TableLayoutPanel t = Dialogs.Table(1);
            t.Controls.Add(new Label { Text = L.T("TimeAwayText", from.ToLocalTime().ToString("t", L.Culture), to.ToLocalTime().ToString("t", L.Culture), DayTools.Hours(TimeBook.Rounded(to - from, 0))), AutoSize = true, MaximumSize = new Size(400, 0), Margin = new Padding(3, 4, 3, 10) });
            var row = new FlowLayoutPanel { AutoSize = true, MaximumSize = new Size(420, 0), Margin = Padding.Empty };
            void B(string text, System.Action go) { var b = new Button { Text = text, AutoSize = true, MinimumSize = new Size(110, 30), Margin = new Padding(3) }; b.Click += (s, e) => { go(); Close(); }; row.Controls.Add(b); }
            // Wer in der Zwischenzeit schon selbst gestoppt oder gewechselt hat, dessen Zeit bleibt unangetastet
            bool Same() => Times.Now != null && Times.Now.Project == project && Times.Now.Start <= from;
            B(L.T("TimeAwayCounts"), () => { });
            B(L.T("TimeAwayPause"), () => { if (!Same()) return; Times.Stop(from); Times.Start(project, to, note ?? ""); });
            B(L.T("TimeAwayStop", from.ToLocalTime().ToString("t", L.Culture)), () => { if (Same()) Times.Stop(from); });
            t.Controls.Add(row);
            Controls.Add(t);
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            ThemedControls.Apply(this);
            ResumeLayout(true);
            KeyPreview = true; KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Close(); };
        }
    }

    /// <summary>Absender, Logo, Rundung, Pausen und gemeinsamer Ordner.</summary>
    internal sealed class TimeSettingsForm : Form
    {
        private static readonly int[] Steps = { 0, 5, 6, 10, 15, 30, 60 }, Idle = { 0, 5, 10, 15, 30 };

        public TimeSettingsForm()
        {
            TimeSender me = Times.Sender;
            Dialogs.Setup(this, L.T("TimeSettings").TrimEnd('…'));
            SuspendLayout();
            TableLayoutPanel t = Dialogs.Table(2);
            void Line(string name, Control c) { t.Controls.Add(new Label { Text = name, AutoSize = true, Margin = new Padding(3, 7, 12, 3) }); t.Controls.Add(c); }
            void Wide(Control c) { t.Controls.Add(c); t.SetColumnSpan(c, 2); }
            ComboBox Pick(string name, IEnumerable<string> items, int at) { var c = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 200, AccessibleName = name }; c.Items.AddRange(items.ToArray()); c.SelectedIndex = Math.Max(0, at); return c; }
            Wide(Dialogs.Heading(L.T("TimeSheet").TrimEnd('…')));
            var name = new TextBox { Width = 300, Text = me.Name, MaxLength = 100, AccessibleName = L.T("Name") }; var address = new TextBox { Width = 300, Height = 64, Multiline = true, AcceptsReturn = true, Text = me.Address.Replace("\r", "").Replace("\n", "\r\n"), MaxLength = 400, AccessibleName = L.T("TimeAddress") };
            Line(L.T("Name"), name); Line(L.T("TimeAddress"), address);
            string logo = me.Logo;
            var choose = new Button { AutoSize = true, MinimumSize = new Size(150, 28) };
            void Show2() => choose.Text = logo == null ? L.T("TimeLogoPick") : L.T("TimeLogoGone");
            choose.Click += (s, e) => { if (logo != null) { logo = null; Show2(); return; } string got = PickLogo(); if (got != null) logo = got; Show2(); };
            Show2(); Line(L.T("TimeLogo"), choose);
            var money = new TextBox { Width = 70, Text = me.Currency, MaxLength = 5, AccessibleName = L.T("TimeCurrency") }; Line(L.T("TimeCurrency"), money);
            ComboBox round = Pick(L.T("TimeRound"), Steps.Select(m => m == 0 ? L.T("TimeRoundNone") : L.T("TimeRoundTo", m)), Array.IndexOf(Steps, me.Round)); Line(L.T("TimeRound"), round);
            Wide(Dialogs.Heading(L.T("TimeAway")));
            ComboBox idle = Pick(L.T("TimeIdle"), Idle.Select(m => m == 0 ? L.T("TimeIdleNever") : L.T("TimeIdleAfter", m)), Array.IndexOf(Idle, Times.IdleMinutes)); Line(L.T("TimeIdle"), idle);
            string folder = Times.Folder;
            if (Times.MayShare)
            {
                Wide(Dialogs.Heading(L.T("TimeShare")));
                var place = new Button { AutoSize = true, MinimumSize = new Size(200, 28) };
                void Show3() => place.Text = string.IsNullOrEmpty(folder) ? L.T("TimeShareOff") : (folder.Length > 42 ? "…" + folder.Substring(folder.Length - 42) : folder) + "  ✕";
                place.Click += (s, e) => { if (!string.IsNullOrEmpty(folder)) folder = null; else using (var d = new FolderBrowserDialog { Description = L.T("TimeShareHint"), UseDescriptionForTitle = true, SelectedPath = string.IsNullOrEmpty(LocalState.Current.DataFolder) ? "" : ConfigStore.DataDir }) if (d.ShowDialog(this) == DialogResult.OK) folder = d.SelectedPath; Show3(); };
                Show3(); Wide(place);
                Wide(new Label { Text = L.T("TimeShareText"), AutoSize = true, Tag = "hinweis", MaximumSize = new Size(430, 0), Margin = new Padding(3, 2, 3, 6) });
            }
            Controls.Add(t); Controls.Add(Dialogs.OkCancel(this));
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            ThemedControls.Apply(this);
            ResumeLayout(true);
            FormClosing += (s, e) =>
            {
                if (DialogResult != DialogResult.OK) return;
                me.Name = name.Text.Trim(); me.Address = address.Text.Replace("\r", "").Trim(); me.Logo = logo; me.Currency = money.Text.Trim(); me.Round = Steps[round.SelectedIndex];
                Times.IdleMinutes = Idle[idle.SelectedIndex];
                string wrong = Times.Keep(me); if (wrong != null) Dialogs.Error(this, wrong);
                if ((Times.Folder ?? "") != (folder ?? "")) Times.Folder = folder;
            };
        }

        /// <summary>Verkleinert auf eine für den Druck reichende Größe.</summary>
        private string PickLogo()
        {
            using (var d = new OpenFileDialog { Filter = L.T("FilterImages") + "|*.png;*.jpg;*.jpeg;*.bmp;*.gif" })
            {
                if (d.ShowDialog(this) != DialogResult.OK) return null;
                try
                {
                    if (new FileInfo(d.FileName).Length > 30 << 20) throw new ArgumentException();
                    using (Image from = Image.FromFile(d.FileName))
                    {
                        float k = Math.Min(1, Math.Min(900f / from.Width, 450f / from.Height));
                        using (var small = new Bitmap(Math.Max(1, (int)(from.Width * k)), Math.Max(1, (int)(from.Height * k)), PixelFormat.Format32bppArgb)) using (var m = new MemoryStream())
                        {
                            using (Graphics g = Graphics.FromImage(small)) { g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.DrawImage(from, 0, 0, small.Width, small.Height); }
                            small.Save(m, ImageFormat.Png);
                            return Convert.ToBase64String(m.ToArray());
                        }
                    }
                }
                catch (Exception ex) when (ex is ArgumentException || ex is OutOfMemoryException || ex is IOException || ex is UnauthorizedAccessException || ex is ExternalException) { Dialogs.Error(this, L.T("TimeLogoBad")); return null; }
            }
        }
    }

    /// <summary>Stundenzettel je Kunde und Monat, mit Vorschau, als PDF oder auf den Drucker.</summary>
    internal sealed class SheetForm : Form
    {
        private readonly ComboBox _client = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 260, AccessibleName = L.T("TimeClient") };
        private readonly Label _month = new Label { AutoSize = true, Margin = new Padding(8, 9, 8, 3) }, _none = new Label { AutoSize = true, Tag = "hinweis", Margin = new Padding(3, 4, 3, 3) };
        private readonly Toggle _money = new Toggle { Text = L.T("TimeShowMoney"), AutoSize = true }, _sign = new Toggle { Text = L.T("TimeSign"), AutoSize = true };
        private readonly List<TimeClient> _clients;
        private readonly Canvas _view;
        private DateTime _from;
        private int _page;
        private TimeSheet _sheet;

        public SheetForm()
        {
            TimeBook book = Times.Book;
            TimeEntry last = book.Entries.Where(e => !e.Gone).OrderByDescending(e => e.Start).FirstOrDefault();
            DateTime d = last?.Start.ToLocalTime() ?? DateTime.Today; _from = new DateTime(d.Year, d.Month, 1);
            _clients = book.Clients.Where(c => !c.Gone || book.Entries.Any(e => !e.Gone && book.Project(e.Project)?.Client == c.Id)).OrderBy(c => c.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
            Dialogs.Setup(this, L.T("TimeSheet").TrimEnd('…'));
            SuspendLayout();
            TableLayoutPanel t = Dialogs.Table(2);
            _client.Items.AddRange(_clients.Select(c => c.Name).ToArray());
            _client.SelectedIndex = _clients.Count == 0 ? -1 : Math.Max(0, _clients.FindIndex(c => c.Id == book.Project(last?.Project)?.Client));
            _money.Checked = Times.Sender.Amounts; _sign.Checked = Times.Sender.Sign;
            Button B(string text, System.Action go, int width = 110) { var b = new Button { Text = text, AutoSize = true, MinimumSize = new Size(width, 30), Margin = new Padding(3, 4, 3, 3) }; b.Click += (s, e) => go(); return b; }
            var left = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoSize = true, Margin = new Padding(0, 0, 14, 0) };
            FlowLayoutPanel R(params Control[] all) { var r = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty }; r.Controls.AddRange(all); return r; }
            left.Controls.Add(_client);
            left.Controls.Add(R(B("‹", () => { _from = _from.AddMonths(-1); Fill(); }, 36), _month, B("›", () => { _from = _from.AddMonths(1); Fill(); }, 36)));
            left.Controls.Add(_money); left.Controls.Add(_sign); left.Controls.Add(_none);
            left.Controls.Add(R(B(L.T("PaperPdf"), () => Out(true)), B(L.T("PaperPrint"), () => Out(false))));
            left.Controls.Add(R(B("‹", () => Turn(-1), 36), new Label { Text = L.T("PaperPage"), AutoSize = true, Margin = new Padding(8, 10, 8, 3) }, B("›", () => Turn(1), 36)));
            _view = PaperPages.Preview(400, false, L.T("TimeSheet"), (g, size, n) => _sheet != null && _sheet.Draw(g, size, n), () => _page);
            t.Controls.Add(left); t.Controls.Add(_view);
            Controls.Add(t);
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            ThemedControls.Apply(this);
            ResumeLayout(true);
            _client.SelectedIndexChanged += (s, e) => Fill();
            _money.CheckedChanged += (s, e) => { Times.Sender.Amounts = _money.Checked; Times.Keep(Times.Sender); Fill(); };
            _sign.CheckedChanged += (s, e) => { Times.Sender.Sign = _sign.Checked; Times.Keep(Times.Sender); Fill(); };
            KeyPreview = true; KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Close(); };
            Fill();
        }

        private void Turn(int by) { if (_page + by < 0 || _sheet != null && by > 0 && _page + 1 >= _sheet.Pages) return; _page += by; _view.Invalidate(); }

        private void Fill()
        {
            _page = 0; _month.Text = _from.ToString("MMMM yyyy", L.Culture);
            _sheet = _client.SelectedIndex < 0 ? null : new TimeSheet(Times.Book, Times.Sender, _clients[_client.SelectedIndex], _from, _money.Checked, _sign.Checked);
            _none.Text = _sheet == null || _sheet.Empty ? L.T("TimeNone") : "";
            _view.Invalidate();
        }

        private void Out(bool pdf)
        {
            if (_sheet == null || _sheet.Empty) { Dialogs.Error(this, L.T("TimeNone")); return; }
            string name = L.T("TimeSheet").TrimEnd('…') + " " + _clients[_client.SelectedIndex].Name + " " + _from.ToString("yyyy-MM", CultureInfo.InvariantCulture);
            if (pdf) PaperPages.SavePdf(this, name, false, _sheet.Draw); else PaperPages.Print(this, name, false, _sheet.Draw);
        }
    }

    /// <summary>Zeichnet den Stundenzettel in Millimetern und teilt ihn auf Seiten auf.</summary>
    internal sealed class TimeSheet
    {
        private sealed class Line { public string Day, Span, Time, Project, Note, Money; }
        private const float Edge = 20, Small = 3.3f;
        private readonly TimeSender _me; private readonly TimeClient _client; private readonly DateTime _from; private readonly bool _money, _sign;
        private readonly List<Line> _lines = new List<Line>();
        private readonly List<(string Name, string Time, string Money)> _sums = new List<(string, string, string)>();
        private readonly string _total, _amount;
        private List<int> _starts; // erste Zeile je Seite
        private bool _tail;        // Summen brauchen eine eigene Seite
        public bool Empty => _lines.Count == 0;
        public int Pages => _starts == null ? 1 : _starts.Count + (_tail ? 1 : 0);

        public TimeSheet(TimeBook book, TimeSender me, TimeClient client, DateTime month, bool money, bool sign)
        {
            _me = me; _client = client; _from = month; _money = money; _sign = sign;
            var rows = book.Between(month, month.AddMonths(1)).Where(e => book.Project(e.Project)?.Client == client.Id).ToList();
            string Money(decimal d) => d.ToString("N2", L.Culture) + " " + me.Currency;
            string day = null;
            foreach (TimeEntry e in rows)
            {
                DateTime a = e.Start.ToLocalTime(); TimeSpan t = TimeBook.Rounded(e.End - e.Start, me.Round); TimeProject p = book.Project(e.Project);
                string d = a.ToString("ddd d.M.", L.Culture);
                _lines.Add(new Line { Day = d == day ? "" : d, Span = a.ToString("t", L.Culture) + "–" + e.End.ToLocalTime().ToString("t", L.Culture), Time = DayTools.Hours(t), Project = p.Name, Note = e.Note, Money = Money(TimeBook.Amount(t, book.Rate(p))) });
                day = d;
            }
            decimal all = 0;
            foreach (var g in rows.GroupBy(e => e.Project).OrderBy(g => book.Project(g.Key).Name, StringComparer.CurrentCultureIgnoreCase))
            {
                decimal sum = g.Sum(e => TimeBook.Amount(TimeBook.Rounded(e.End - e.Start, me.Round), book.Rate(book.Project(g.Key)))); all += sum;
                _sums.Add((book.Project(g.Key).Name + (money && book.Rate(book.Project(g.Key)) > 0 ? "  (" + Money(book.Rate(book.Project(g.Key))) + " / h)" : ""), DayTools.Hours(TimeForm.Total(g, me.Round)), Money(sum)));
            }
            _total = DayTools.Hours(TimeForm.Total(rows, me.Round)); _amount = Money(all);
        }

        private float[] Columns(float w) { return _money ? new[] { 0, 21f, 48f, 66f, 100f, w - 26 } : new[] { 0, 21f, 48f, 66f, 104f, w }; }
        private static readonly StringFormat Wrap = new StringFormat(StringFormat.GenericTypographic) { Trimming = StringTrimming.EllipsisWord, FormatFlags = 0 };
        private static readonly StringFormat Right = new StringFormat(StringFormat.GenericTypographic) { Alignment = StringAlignment.Far };

        private float RowHeight(Graphics g, Font f, Line l, float[] c)
        {
            float Of(string s, float w) => string.IsNullOrEmpty(s) ? 0 : g.MeasureString(s, f, new SizeF(w, 200), Wrap).Height;
            return Math.Max(Small * 1.35f, Math.Max(Of(l.Project, c[4] - c[3] - 2), Of(l.Note, c[5] - c[4] - 3))) + 1.9f;
        }

        private float Head(Graphics g, SizeF size, int n)
        {
            float w = size.Width - 2 * Edge, y = Edge;
            using (Font big = PaperPages.Font(7.4f, FontStyle.Bold)) using (Font mid = PaperPages.Font(4f, FontStyle.Bold)) using (Font f = PaperPages.Font(Small)) using (var gray = new SolidBrush(Color.FromArgb(90, 90, 90)))
            {
                if (n > 0) { g.DrawString(L.T("TimeSheet").TrimEnd('…') + "  ·  " + _client.Name + "  ·  " + _from.ToString("MMMM yyyy", L.Culture), f, gray, Edge, y, StringFormat.GenericTypographic); return y + 9; }
                float left = y;
                if (_me.Name.Length > 0) { g.DrawString(_me.Name, mid, Brushes.Black, Edge, left, StringFormat.GenericTypographic); left += 5.6f; }
                foreach (string line in _me.Address.Split('\n').Where(l => l.Trim().Length > 0).Take(6)) { g.DrawString(line, f, gray, Edge, left, StringFormat.GenericTypographic); left += 4.5f; }
                float right = y;
                if (!string.IsNullOrEmpty(_me.Logo))
                    try
                    {
                        using (var m = new MemoryStream(Convert.FromBase64String(_me.Logo))) using (Image logo = Image.FromStream(m))
                        {
                            float k = Math.Min(55f / logo.Width, 24f / logo.Height);
                            g.DrawImage(logo, new RectangleF(Edge + w - logo.Width * k, y, logo.Width * k, logo.Height * k)); right += logo.Height * k;
                        }
                    }
                    catch (Exception ex) when (ex is FormatException || ex is ArgumentException || ex is ExternalException) { }
                y = Math.Max(Math.Max(left, right) + 10, Edge + 24);
                g.DrawString(L.T("TimeSheet").TrimEnd('…'), big, Brushes.Black, Edge, y, StringFormat.GenericTypographic); y += 10.5f;
                g.DrawString(_from.ToString("MMMM yyyy", L.Culture), mid, gray, Edge, y, StringFormat.GenericTypographic); y += 9;
                g.DrawString(_client.Name, mid, Brushes.Black, Edge, y, StringFormat.GenericTypographic); y += 5.6f;
                foreach (string line in _client.Address.Split('\n').Where(l => l.Trim().Length > 0).Take(6)) { g.DrawString(line, f, gray, Edge, y, StringFormat.GenericTypographic); y += 4.5f; }
                return y + 6;
            }
        }

        private float TailHeight => 14 + _sums.Count * 5.2f + (_sign ? 34 : 0);

        private void Split(Graphics g, SizeF size)
        {
            if (_starts != null) return;
            var starts = new List<int> { 0 }; float w = size.Width - 2 * Edge, bottom = size.Height - Edge - 6; float[] c = Columns(w);
            using (var quiet = new Bitmap(1, 1)) using (Graphics probe = Graphics.FromImage(quiet)) using (Font f = PaperPages.Font(Small))
            {
                PaperPages.Prepare(probe);
                float y = Head(probe, size, 0) + 7;
                for (int i = 0; i < _lines.Count; i++)
                {
                    float h = RowHeight(g, f, _lines[i], c);
                    if (y + h > bottom && i > starts[^1]) { starts.Add(i); y = Edge + 9 + 7; }
                    y += h;
                }
                _tail = y + TailHeight > bottom;
            }
            _starts = starts;
        }

        public bool Draw(Graphics g, SizeF size, int n)
        {
            Split(g, size);
            float w = size.Width - 2 * Edge, y = Head(g, size, n); float[] c = Columns(w);
            using (Font f = PaperPages.Font(Small)) using (Font bold = PaperPages.Font(Small, FontStyle.Bold)) using (var gray = new SolidBrush(Color.FromArgb(90, 90, 90))) using (var line = new Pen(Color.FromArgb(150, 150, 150), 0.25f)) using (var thin = new Pen(Color.FromArgb(215, 215, 215), 0.15f))
            {
                if (n < _starts.Count)
                {
                    string[] names = { L.T("HubDate"), L.T("TimeSpan"), L.T("TimeLength"), L.T("TimeProject"), L.T("TimeNote") };
                    for (int i = 0; i < 5; i++) g.DrawString(names[i], bold, Brushes.Black, Edge + c[i], y, StringFormat.GenericTypographic);
                    if (_money) g.DrawString(L.T("TimeAmount"), bold, Brushes.Black, new RectangleF(Edge + c[5], y, w - c[5], 6), Right);
                    y += 5.4f; g.DrawLine(line, Edge, y, Edge + w, y); y += 1.6f;
                    int end = n + 1 < _starts.Count ? _starts[n + 1] : _lines.Count;
                    for (int i = _starts[n]; i < end; i++)
                    {
                        Line l = _lines[i]; float h = RowHeight(g, f, l, c);
                        g.DrawString(l.Day, f, Brushes.Black, Edge + c[0], y, StringFormat.GenericTypographic); g.DrawString(l.Span, f, Brushes.Black, Edge + c[1], y, StringFormat.GenericTypographic); g.DrawString(l.Time, f, Brushes.Black, Edge + c[2], y, StringFormat.GenericTypographic);
                        g.DrawString(l.Project, f, Brushes.Black, new RectangleF(Edge + c[3], y, c[4] - c[3] - 2, h), Wrap); g.DrawString(l.Note, f, Brushes.Black, new RectangleF(Edge + c[4], y, c[5] - c[4] - 3, h), Wrap);
                        if (_money) g.DrawString(l.Money, f, Brushes.Black, new RectangleF(Edge + c[5], y, w - c[5], 6), Right);
                        y += h; g.DrawLine(thin, Edge, y - 0.9f, Edge + w, y - 0.9f);
                    }
                }
                if (n == Pages - 1)
                {
                    y += 3;
                    foreach ((string name, string time, string money) in _sums) { g.DrawString(name, f, gray, Edge, y, StringFormat.GenericTypographic); g.DrawString(time, f, gray, new RectangleF(Edge + w - 62, y, 30, 6), Right); if (_money) g.DrawString(money, f, gray, new RectangleF(Edge + w - 30, y, 30, 6), Right); y += 5.2f; }
                    g.DrawLine(line, Edge, y, Edge + w, y); y += 1.6f;
                    g.DrawString(L.T("TimeTotal"), bold, Brushes.Black, Edge, y, StringFormat.GenericTypographic); g.DrawString(_total, bold, Brushes.Black, new RectangleF(Edge + w - 62, y, 30, 6), Right); if (_money) g.DrawString(_amount, bold, Brushes.Black, new RectangleF(Edge + w - 30, y, 30, 6), Right);
                    y += 7;
                    if (_me.Round > 0) { g.DrawString(L.T("TimeRoundedNote", _me.Round), f, gray, Edge, y, StringFormat.GenericTypographic); y += 6; }
                    if (_sign)
                    {
                        y = Math.Max(y + 22, 0); float half = (w - 14) / 2;
                        g.DrawLine(line, Edge, y, Edge + half, y); g.DrawLine(line, Edge + half + 14, y, Edge + w, y);
                        g.DrawString(L.T("TimeSignMe"), f, gray, Edge, y + 1.4f, StringFormat.GenericTypographic); g.DrawString(L.T("TimeSignClient"), f, gray, Edge + half + 14, y + 1.4f, StringFormat.GenericTypographic);
                    }
                }
                g.DrawString(L.T("PaperPageOf", n + 1, Pages), f, gray, new RectangleF(Edge, size.Height - 14, w, 6), Right);
            }
            return n + 1 < Pages;
        }
    }
}
