using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace GirAncora
{
    /// <summary>Bereich, der sich mit einem Klick auf seine Überschrift auf- und zuklappt.</summary>
    internal sealed class FoldPanel : FlowLayoutPanel
    {
        private readonly Button _head;
        private readonly Control _body;
        private readonly string _title;

        public FoldPanel(string title, Control body, bool open, Action<bool> remember)
        {
            _title = title; _body = body;
            FlowDirection = FlowDirection.TopDown; WrapContents = false; AutoSize = true; Margin = new Padding(0, 0, 0, 4);
            _head = new Button { TextAlign = ContentAlignment.MiddleLeft, Size = new Size(body.Width, 30), Margin = Padding.Empty };
            body.Margin = new Padding(0, 4, 0, 6);
            Controls.Add(_head); Controls.Add(body);
            Set(open);
            _head.Click += (s, e) => { Set(!_body.Visible); remember(_body.Visible); };
        }

        public void Set(bool open) { _body.Visible = open; _head.Text = (open ? "▾  " : "▸  ") + _title; }
    }

    /// <summary>Fläche, die sich selbst zeichnet; u = Skalierung des Monitors.</summary>
    internal sealed class DrawBox : Control
    {
        private readonly Action<Graphics, float, SizeF, Palette> _draw;
        public DrawBox(int width, int height, string readable, Action<Graphics, float, SizeF, Palette> draw)
        {
            _draw = draw; Size = new Size(width, height); DoubleBuffered = true; TabStop = false;
            AccessibleRole = AccessibleRole.StaticText; AccessibleName = readable;
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            float u = DeviceDpi / 96f;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.ScaleTransform(u, u);
            _draw(e.Graphics, u, new SizeF(Width / u, Height / u), ThemedControls.Current);
        }
        public static new void Text(Graphics g, string text, float x, float y, float w, float size, Color color, bool bold = false, StringAlignment align = StringAlignment.Near)
        {
            using (var font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel))
            using (var brush = new SolidBrush(color))
            using (var f = new StringFormat { Alignment = align, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
                g.DrawString(text, font, brush, new RectangleF(x, y, w, size * 1.7f), f);
        }
    }

    internal sealed class WeatherForm : Form
    {
        private const int W = 400;
        private static WeatherForm _open;

        public static void Open(DateTime? day = null)
        {
            if (_open != null) _open.Close();
            _open = new WeatherForm(day);
            _open.Show(); _open.Activate();
        }

        private WeatherForm(DateTime? day)
        {
            LocalState local = LocalState.Current;
            Dialogs.Setup(this, L.T("HelperWeather"));
            SuspendLayout();
            var t = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoSize = true, Padding = new Padding(12, 10, 12, 8), Dock = DockStyle.Fill };
            WeatherHour now = Weather.Now;
            List<WeatherHour> next = Weather.Hours.Where(h => h.Time > DateTime.Now.AddHours(-1) && h.Hours == 1).Take(12).ToList();
            List<WeatherDay> days = Weather.Upcoming().ToList();
            WeatherDay today = days.FirstOrDefault();
            foreach (StormWarning storm in Storms.Now.Take(4))
            {
                StormWarning w = storm;
                string advice = w.Text + (w.Advice.Length > 0 ? "\n" + w.Advice : "");
                Size need = TextRenderer.MeasureText(advice.Length == 0 ? " " : advice, Font, new Size(W - 40, 0), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
                t.Controls.Add(new DrawBox(W, 48 + need.Height + 8, Storms.LevelName(w.Level) + ", " + w.Title + ", " + Storms.Span(w) + ", " + advice, (g, u, s, p) =>
                {
                    using (var fill = new SolidBrush(Contrast.Mix(p.Back, Storms.ColorOf(w.Level), 0.14f))) g.FillRectangle(fill, 0, 0, W, s.Height - 4);
                    using (var bar = new SolidBrush(p.HighContrast ? p.Accent : Storms.ColorOf(w.Level))) g.FillRectangle(bar, 0, 0, 5, s.Height - 4);
                    DrawBox.Text(g, "⚠ " + w.Title, 14, 6, W - 20, 14, p.Text, true);
                    DrawBox.Text(g, Storms.LevelName(w.Level) + "  ·  " + Storms.Span(w), 14, 26, W - 20, 12, p.SecondaryText);
                    using (var font = new Font("Segoe UI", 12, GraphicsUnit.Pixel)) using (var brush = new SolidBrush(p.Text)) g.DrawString(advice, font, brush, new RectangleF(14, 45, W - 26, s.Height - 50));
                }));
            }
            if (Storms.Now.Count > 0) t.Controls.Add(new Label { Text = L.T("StormSource"), AutoSize = true, Tag = "hinweis", Margin = new Padding(3, 0, 3, 8) });
            if (now == null) t.Controls.Add(new Label { Text = L.T("WeatherNoData"), AutoSize = true, MaximumSize = new Size(W, 0), Margin = new Padding(3, 10, 3, 14) });
            else
            {
                t.Controls.Add(new DrawBox(W, 96, local.Place.Name + ", " + Weather.Degrees(now.Temp) + ", " + Weather.Name(now.Symbol), (g, u, s, p) =>
                {
                    WeatherArt.Draw(g, now.Symbol, new RectangleF(4, 8, 80, 80), p.Dark);
                    DrawBox.Text(g, Weather.Degrees(now.Temp), 96, 2, 120, 40, p.Text, true);
                    DrawBox.Text(g, Weather.Name(now.Symbol), 98, 56, 290, 14, p.Text);
                    DrawBox.Text(g, local.Place.Name, 170, 14, 226, 13, p.SecondaryText, false, StringAlignment.Far);
                    if (today != null) DrawBox.Text(g, "↑ " + Weather.Degrees(today.Max) + "   ↓ " + Weather.Degrees(today.Min), 200, 32, 196, 13, p.SecondaryText, false, StringAlignment.Far);
                }));

                if (next.Count > 1)
                {
                    double most = next.Max(h => h.Rain), sum = next.Sum(h => h.Rain);
                    string line = sum < 0.05 ? L.T("RainNone", next.Count) : L.T("RainSum", Weather.Rain(sum), next.Count);
                    var box = new DrawBox(W, 118, line, (g, u, s, p) =>
                    {
                        DrawBox.Text(g, line, 2, 0, W, 13, p.Text);
                        float step = (s.Width - 8f) / next.Count, top = 26, h = 62;
                        using (var bar = new SolidBrush(Color.FromArgb(0x2F, 0x8F, 0xE0)))
                        using (var axis = new Pen(Contrast.Mix(p.Back, p.Text, 0.3f)))
                        {
                            for (int i = 0; i < next.Count; i++)
                            {
                                float x = 4 + i * step, height = (float)(next[i].Rain / Math.Max(1.5, most)) * h; // Nieselregen soll nicht wie ein Wolkenbruch aussehen
                                if (next[i].Rain > 0) g.FillRectangle(bar, x + 3, top + h - Math.Max(2, height), step - 6, Math.Max(2, height));
                                DrawBox.Text(g, next[i].Time.ToString("HH"), x, top + h + 5, step, 11, p.SecondaryText, false, StringAlignment.Center);
                            }
                            g.DrawLine(axis, 4, top + h, s.Width - 4, top + h);
                        }
                    });
                    t.Controls.Add(new FoldPanel(L.T("WeatherRain"), box, local.FoldRain, v => { local.FoldRain = v; local.Save(); }));
                }

                (DateTime Rise, DateTime Set)? sun = Weather.Sun(DateTime.Today, local.Place.Lat, local.Place.Lon);
                var facts = new List<(string, string)> { (L.T("WeatherWind"), Weather.Speed(now.Wind)), (L.T("WeatherHumidity"), Math.Round(now.Humidity) + " %") };
                if (today != null && today.HasUv) facts.Add((L.T("WeatherUv"), Math.Round(today.Uv).ToString(L.Culture)));
                if (sun != null) { facts.Add((L.T("Sunrise"), sun.Value.Rise.ToString("t"))); facts.Add((L.T("Sunset"), sun.Value.Set.ToString("t"))); }
                var info = new DrawBox(W, 8 + (facts.Count + 1) / 2 * 26, string.Join(", ", facts.Select(f => f.Item1 + " " + f.Item2)), (g, u, s, p) =>
                {
                    for (int i = 0; i < facts.Count; i++)
                    {
                        float x = i % 2 == 0 ? 2 : W / 2 + 10, y = 4 + i / 2 * 26;
                        DrawBox.Text(g, facts[i].Item1, x, y, 110, 13, p.SecondaryText); DrawBox.Text(g, facts[i].Item2, x + 100, y, 82, 13, p.Text, true, StringAlignment.Far);
                    }
                });
                t.Controls.Add(new FoldPanel(L.T("WeatherFacts"), info, local.FoldFacts, v => { local.FoldFacts = v; local.Save(); }));

                if (days.Count > 1)
                {
                    double low = days.Min(d => d.Min), high = days.Max(d => d.Max);
                    var week = new DrawBox(W, days.Count * 34 + 4, string.Join("; ", days.Select(d => d.Date.ToString("dddd", L.Culture) + " " + Weather.Name(d.Symbol) + " " + Weather.Degrees(d.Min) + " " + Weather.Degrees(d.Max))), (g, u, s, p) =>
                    {
                        for (int i = 0; i < days.Count; i++)
                        {
                            WeatherDay d = days[i]; float y = i * 34 + 2;
                            if (d.Date == day) using (var b = new SolidBrush(Contrast.Mix(p.Back, p.Accent, 0.25f))) g.FillRectangle(b, 0, y, s.Width, 33);
                            DrawBox.Text(g, i == 0 ? L.T("Today") : d.Date.ToString("ddd d.", L.Culture), 6, y + 7, 66, 13, p.Text, i == 0);
                            WeatherArt.Draw(g, d.Symbol, new RectangleF(74, y + 2, 30, 30), p.Dark);
                            DrawBox.Text(g, d.Rain >= (Weather.Metric ? 0.1 : 0.2) ? Weather.Rain(d.Rain) : "", 108, y + 8, 66, 12, p.SecondaryText);
                            DrawBox.Text(g, Weather.Degrees(d.Min), 174, y + 7, 38, 13, p.SecondaryText, false, StringAlignment.Far);
                            DrawBox.Text(g, Weather.Degrees(d.Max), 354, y + 7, 42, 13, p.Text, true, StringAlignment.Near);
                            float x0 = 220, w = 128, span = (float)Math.Max(1, high - low), a = x0 + (float)(d.Min - low) / span * w, b2 = x0 + (float)(d.Max - low) / span * w;
                            using (var back = new Pen(Contrast.Mix(p.Back, p.Text, 0.15f), 5) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawLine(back, x0, y + 17, x0 + w, y + 17);
                            using (var range = new Pen(p.Accent, 5) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawLine(range, a, y + 17, Math.Max(a + 1, b2), y + 17);
                        }
                    });
                    t.Controls.Add(new FoldPanel(L.T("WeatherWeek"), week, day != null || local.FoldWeek, v => { local.FoldWeek = v; local.Save(); }));
                }
            }
            t.Controls.Add(new Label { Text = L.T("WeatherSource"), AutoSize = true, Tag = "hinweis", Margin = new Padding(3, 4, 3, 6) });
            var close = new Button { Text = L.T("Close"), AutoSize = true, MinimumSize = new Size(100, 28) };
            close.Click += (s, e) => Close();
            t.Controls.Add(close);
            Controls.Add(t);
            CancelButton = close;
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            ThemedControls.Apply(this);
            ResumeLayout(true);
            Load += (s, e) => Helpers.Place(this);
            FormClosed += (s, e) => { if (_open == this) _open = null; Dispose(); };
        }
    }

    /// <summary>Liste der kommenden Termine; Titel erscheinen beim Darüberfahren oder Auswählen.</summary>
    internal sealed class CalendarForm : Form
    {
        private static CalendarForm _open;
        private readonly FlowLayoutPanel _rows = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Size = new Size(430, 330) };

        public static void Open()
        {
            if (_open == null) { _open = new CalendarForm(); _open.Show(); }
            _open.Activate();
        }

        private CalendarForm()
        {
            Dialogs.Setup(this, L.T("HelperCalendar"));
            SuspendLayout();
            TableLayoutPanel t = Dialogs.Table(1);
            t.Controls.Add(_rows);
            var row = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
            var fresh = new Button { Text = L.T("CalendarRefresh"), AutoSize = true, MinimumSize = new Size(120, 28) };
            var close = new Button { Text = L.T("Close"), AutoSize = true, MinimumSize = new Size(100, 28) };
            fresh.Click += async (s, e) => { fresh.Enabled = false; await Agenda.Refresh(true); if (!IsDisposed) fresh.Enabled = true; };
            close.Click += (s, e) => Close();
            row.Controls.Add(fresh); row.Controls.Add(close);
            t.Controls.Add(row);
            Controls.Add(t);
            CancelButton = close;
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Fill();
            ThemedControls.Apply(this);
            ResumeLayout(true);
            Agenda.Changed += Refill;
            ActiveControl = close; // sonst bekäme der erste Termin den Fokus und zeigte seinen Titel
            Load += (s, e) => Helpers.Place(this);
            FormClosed += (s, e) => { Agenda.Changed -= Refill; _open = null; Dispose(); };
        }

        private void Refill() { Fill(); ThemedControls.Apply(this); }

        private void Fill()
        {
            _rows.SuspendLayout();
            foreach (Control c in _rows.Controls.Cast<Control>().ToList()) c.Dispose();
            _rows.Controls.Clear();
            List<CalendarEvent> events = Agenda.Upcoming();
            DateTime last = DateTime.MinValue;
            foreach (CalendarEvent e in events)
            {
                DateTime day = e.Start.Date < DateTime.Today ? DateTime.Today : e.Start.Date;
                if (day != last) _rows.Controls.Add(Dialogs.Heading(day == DateTime.Today ? L.T("Today") : day == DateTime.Today.AddDays(1) ? L.T("Tomorrow") : day.ToString("dddd, d. MMMM", L.Culture)));
                last = day;
                _rows.Controls.Add(new EventRow(e, e.AllDay ? L.T("AllDay") : e.Start.ToString("t") + (e.End > e.Start ? " – " + e.End.ToString("t") : "")));
            }
            if (events.Count == 0) _rows.Controls.Add(new Label { Text = L.T("CalendarEmpty"), AutoSize = true, Margin = new Padding(3, 8, 3, 8) });
            foreach (string problem in LocalState.Current.Calendars.Where(c => c.Problem != null).Select(c => c.Name + ": " + c.Problem)) _rows.Controls.Add(new Label { Text = problem, AutoSize = true, MaximumSize = new Size(400, 0), Tag = "hinweis", Margin = new Padding(3, 6, 3, 0) });
            _rows.ResumeLayout();
        }
    }

    /// <summary>Uhrzeit immer, Titel erst unter der Maus oder mit Tastaturfokus: So verrät ein geteilter Bildschirm nichts.</summary>
    internal sealed class EventRow : FlowLayoutPanel
    {
        private readonly CalendarEvent _event;
        private readonly Button _title;
        private readonly Timer _watch = new Timer { Interval = 150 };

        public EventRow(CalendarEvent e, string whenText = null)
        {
            _event = e;
            AutoSize = true; WrapContents = false; Margin = new Padding(0, 0, 0, 2);
            var when = new Label { Text = whenText ?? Agenda.When(e), AutoSize = false, Size = new Size(168, 30), TextAlign = ContentAlignment.MiddleLeft, Margin = new Padding(3, 0, 3, 0) };
            _title = new Button { Text = "•••", TextAlign = ContentAlignment.MiddleLeft, Size = new Size(e.Join == null ? 226 : 138, 30), Margin = Padding.Empty, UseMnemonic = false, AccessibleName = Full() };
            Controls.Add(when); Controls.Add(_title);
            if (e.Join != null)
            {
                var join = new Button { Text = L.T("CalendarJoin"), Size = new Size(84, 30), Margin = new Padding(4, 0, 0, 0) };
                join.Click += (s, a) => Agenda.Join(e);
                Controls.Add(join);
            }
            _title.MouseEnter += (s, a) => { Reveal(true); _watch.Start(); };
            when.MouseEnter += (s, a) => { Reveal(true); _watch.Start(); };
            _title.GotFocus += (s, a) => Reveal(true);
            _title.LostFocus += (s, a) => Reveal(false);
            _watch.Tick += (s, a) => { if (!RectangleToScreen(ClientRectangle).Contains(Cursor.Position)) { _watch.Stop(); if (!_title.Focused) Reveal(false); } };
        }

        private string Full() { return _event.Title + (_event.Location.Length > 0 && IcsParser.FindJoin(_event.Location) == null ? ", " + _event.Location : ""); }
        private void Reveal(bool on) { string text = on ? Full() : "•••"; if (_title.Text != text) _title.Text = text; }
        protected override void Dispose(bool disposing) { if (disposing) _watch.Dispose(); base.Dispose(disposing); }
    }

    /// <summary>Erinnerung ohne Fokus und ohne Titel, solange die Maus nicht darüber ist.</summary>
    internal sealed class ReminderForm : Form
    {
        protected override bool ShowWithoutActivation => true;
        private readonly Timer _late = new Timer();

        public static void Show(CalendarEvent e) { new ReminderForm(e).Show(); }

        private ReminderForm(CalendarEvent e)
        {
            Dialogs.Setup(this, L.T("ReminderTitle"));
            SuspendLayout();
            TableLayoutPanel t = Dialogs.Table(1);
            t.Controls.Add(new Label { Text = L.T("ReminderText", e.Start.ToString("t")), AutoSize = true, Font = new Font(SystemFonts.MessageBoxFont.FontFamily, 13, FontStyle.Bold), Margin = new Padding(3, 4, 3, 8) });
            t.Controls.Add(new EventRow(new CalendarEvent { Start = e.Start, End = e.End, Title = e.Title, Location = e.Location, AllDay = e.AllDay }));
            var row = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0, 8, 0, 0) };
            if (e.Join != null)
            {
                var join = new Button { Text = L.T("CalendarJoin"), AutoSize = true, MinimumSize = new Size(120, 32) };
                join.Click += (s, a) => { Agenda.Join(e); Close(); };
                row.Controls.Add(join);
            }
            var close = new Button { Text = L.T("Close"), AutoSize = true, MinimumSize = new Size(120, 32) };
            close.Click += (s, a) => Close();
            row.Controls.Add(close);
            t.Controls.Add(row);
            Controls.Add(t);
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            ThemedControls.Apply(this);
            ResumeLayout(true);
            Load += (s, a) => Helpers.Place(this);
            ActiveControl = close; // sonst stünde der Titel sofort da
            Shown += (s, a) => { Native.KeepOnTop(Handle); Native.MessageBeep(0x40); };
            _late.Interval = (int)Math.Max(60000, Math.Min(int.MaxValue, (e.Start.AddMinutes(10) - DateTime.Now).TotalMilliseconds)); // nicht ewig stehen lassen
            _late.Tick += (s, a) => Close();
            _late.Start();
            FormClosed += (s, a) => { _late.Dispose(); Dispose(); };
        }
    }

    /// <summary>Ort suchen; die Liste liegt im Programm, nichts geht ins Netz.</summary>
    internal sealed class PlaceForm : Form
    {
        private readonly TextBox _text = new TextBox { Width = 340 };
        private readonly ListBox _list = new ListBox { Width = 340, Height = 220, IntegralHeight = false };
        private readonly Timer _typing = new Timer { Interval = 200 };
        private List<WeatherPlace> _found = new List<WeatherPlace>();

        public WeatherPlace Chosen => _list.SelectedIndex >= 0 ? _found[_list.SelectedIndex] : null;
        public bool UseWindows { get; private set; }

        public PlaceForm()
        {
            Dialogs.Setup(this, L.T("PlaceTitle"));
            SuspendLayout();
            TableLayoutPanel t = Dialogs.Table(1);
            t.Controls.Add(new Label { Text = L.T("PlaceHint"), AutoSize = true, MaximumSize = new Size(340, 0), Margin = new Padding(3, 0, 3, 6) });
            t.Controls.Add(_text); t.Controls.Add(_list);
            var windows = new Button { Text = L.T("PlaceWindows"), AutoSize = true, MinimumSize = new Size(180, 28) };
            windows.Click += (s, e) => { UseWindows = true; DialogResult = DialogResult.OK; };
            t.Controls.Add(windows);
            Controls.Add(t);
            Controls.Add(Dialogs.OkCancel(this));
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            ThemedControls.Apply(this);
            ResumeLayout(true);
            _text.TextChanged += (s, e) => { _typing.Stop(); _typing.Start(); };
            _typing.Tick += (s, e) => { _typing.Stop(); Search(); };
            _list.DoubleClick += (s, e) => { if (Chosen != null) DialogResult = DialogResult.OK; };
            FormClosing += (s, e) => { if (DialogResult == DialogResult.OK && !UseWindows) { if (_typing.Enabled) { _typing.Stop(); Search(); } if (Chosen == null) { e.Cancel = true; _text.Focus(); } } };
            FormClosed += (s, e) => _typing.Dispose();
        }

        private void Search()
        {
            _found = CityList.Find(_text.Text);
            _list.BeginUpdate();
            _list.Items.Clear();
            foreach (WeatherPlace p in _found) _list.Items.Add(p.Name);
            if (_found.Count > 0) _list.SelectedIndex = 0;
            _list.EndUpdate();
        }
    }

    /// <summary>Adresse eines Kalenders eingeben und gleich prüfen.</summary>
    internal sealed class CalendarLinkForm : Form
    {
        private readonly TextBox _name = new TextBox { Width = 380 }, _address = new TextBox { Width = 380 };
        public CalendarSource Source { get; private set; }

        public CalendarLinkForm()
        {
            Dialogs.Setup(this, L.T("CalendarLinkTitle"));
            SuspendLayout();
            TableLayoutPanel t = Dialogs.Table(1);
            t.Controls.Add(new Label { Text = L.T("CalendarLinkHint"), AutoSize = true, MaximumSize = new Size(380, 0), Margin = new Padding(3, 0, 3, 8) });
            t.Controls.Add(Dialogs.Caption(L.T("CalendarAddress"))); t.Controls.Add(_address);
            t.Controls.Add(Dialogs.Caption(L.T("Name"))); t.Controls.Add(_name);
            Controls.Add(t);
            Controls.Add(Dialogs.OkCancel(this));
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            ThemedControls.Apply(this);
            ResumeLayout(true);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            if (DialogResult != DialogResult.OK) return;
            string address = _address.Text.Trim().Trim('"');
            if (address.StartsWith("webcal://", StringComparison.OrdinalIgnoreCase)) address = "https://" + address.Substring(9);
            // Unverschlüsselt würde jeder im Netz die Termine mitlesen; nur im eigenen PC erlaubt.
            bool ok = Uri.TryCreate(address, UriKind.Absolute, out Uri uri) && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp && uri.IsLoopback || uri.IsFile && System.IO.File.Exists(uri.LocalPath));
            if (!ok) { Dialogs.Error(this, L.T("CalendarBadAddress")); e.Cancel = true; return; }
            if (uri.IsFile) address = uri.LocalPath;
            string name = _name.Text.Trim();
            Source = new CalendarSource { Kind = CalendarKind.Link, Address = address, Name = name.Length > 0 ? name : uri.IsFile ? System.IO.Path.GetFileNameWithoutExtension(address) : uri.Host };
        }
    }
}
