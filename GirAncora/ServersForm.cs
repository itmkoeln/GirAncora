using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace GirAncora
{
    /// <summary>Alle Server auf einen Blick: Antwortzeit, letzter Ausfall und Verlauf, nach Standort oder Kunde geordnet.</summary>
    internal sealed class ServersForm : Form
    {
        public const string Action = "ServerView";
        /// <summary>Kommt von der App: aktuelle Konfiguration und Speichern.</summary>
        public static Func<DockConfig> Config;
        public static Action Save;
        private const int W = 640, Ask = 5;
        private static ServersForm _open;

        private readonly FlowLayoutPanel _list = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Size = new Size(W + 28, 470), Margin = Padding.Empty };
        private readonly Timer _timer = new Timer { Interval = 5000 };
        private readonly ContextMenuStrip _menu = new ContextMenuStrip();
        private string _shown = "";

        public static void Open()
        {
            if (_open == null) { _open = new ServersForm(); _open.FormClosed += (s, e) => _open = null; _open.Show(); }
            _open.Activate();
        }

        private ServersForm()
        {
            Dialogs.Setup(this, L.T("ServerView"));
            TopMost = false; ShowInTaskbar = true; MinimizeBox = true;
            SuspendLayout();
            var t = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Padding = new Padding(12, 10, 4, 10) };
            var bar = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0, 0, 0, 6) };
            var watch = new CheckBox { Text = L.T("ServerWatchAll"), AutoSize = true, Checked = LocalState.Current.WatchServers, Margin = new Padding(3, 7, 16, 3) };
            watch.CheckedChanged += (s, e) => { LocalState.Current.WatchServers = watch.Checked; LocalState.Current.Save(); };
            var csv = new Button { Text = L.T("ServerCsv"), AutoSize = true, MinimumSize = new Size(110, 28) };
            csv.Click += (s, e) => Export();
            bar.Controls.Add(watch); bar.Controls.Add(csv);
            t.Controls.Add(bar); t.Controls.Add(_list);
            t.Controls.Add(new Label { Text = L.T("ServerViewHint"), AutoSize = true, Tag = "hinweis", MaximumSize = new Size(W, 0), Margin = new Padding(3, 8, 3, 0) });
            Controls.Add(t);
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Fill();
            ThemedControls.Apply(this);
            ResumeLayout(true);
            KeyPreview = true;
            _timer.Tick += (s, e) => Tick();
            ServerWatch.Changed += Checked;
            Load += (s, e) => Helpers.Place(this);
            Shown += (s, e) => { Tick(); _timer.Start(); };
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { ServerWatch.Changed -= Checked; _timer.Dispose(); _menu.Dispose(); }
            base.Dispose(disposing);
        }

        protected override void OnKeyDown(KeyEventArgs e) { base.OnKeyDown(e); if (e.KeyCode == Keys.Escape) Close(); }

        private void Checked()
        {
            try { if (IsHandleCreated && !IsDisposed) BeginInvoke((System.Action)Tick); } catch (InvalidOperationException) { }
        }

        private void Tick()
        {
            if (!Features.On(Features.Servers)) { Close(); return; }
            List<DockItem> all = Servers.All(Config());
            ServerWatch.Want(all.Select(i => i.Check));
            if (Print(all) != _shown) { Fill(); ThemedControls.Apply(this); return; } // im Dock wurde etwas geändert
            foreach (ServerRow r in _list.Controls.OfType<ServerRow>()) r.Update2();
        }

        private static string Print(IEnumerable<DockItem> all) { return string.Join("\n", all.Select(i => i.Name + "\t" + i.Site + "\t" + i.Note + "\t" + i.Target + "\t" + i.Arguments + "\t" + i.Check)); }

        private void Fill()
        {
            List<DockItem> all = Servers.All(Config());
            _shown = Print(all);
            _list.SuspendLayout();
            foreach (Control c in _list.Controls.Cast<Control>().ToList()) c.Dispose();
            if (all.Count == 0) _list.Controls.Add(new Label { Text = L.T("ServerViewEmpty"), AutoSize = true, MaximumSize = new Size(Px(W), 0), Margin = new Padding(3, 12, 3, 3) });
            var groups = all.GroupBy(i => (i.Site ?? "").Trim(), StringComparer.CurrentCultureIgnoreCase).OrderBy(g => g.Key.Length == 0).ThenBy(g => g.Key, StringComparer.CurrentCultureIgnoreCase).ToList();
            foreach (IGrouping<string, DockItem> g in groups)
            {
                List<DockItem> items = g.OrderBy(i => i.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
                if (g.Key.Length > 0 || groups.Count > 1)
                {
                    var head = new TableLayoutPanel { ColumnCount = 2, Width = Px(W), Height = Px(36), Margin = new Padding(0, Px(6), 0, 0) };
                    head.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); head.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
                    head.Controls.Add(new Label { Text = g.Key.Length > 0 ? g.Key : L.T("ServerNoSite"), UseMnemonic = false, AutoEllipsis = true, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Font = new Font(Font, FontStyle.Bold) }, 0, 0);
                    if (g.Key.Length > 0)
                    {
                        var connect = new Button { Text = L.T("ServerConnectAll"), AccessibleName = L.T("ServerConnectAll") + " " + g.Key, AutoSize = true, MinimumSize = new Size(Px(110), Px(28)) };
                        connect.Click += (s, e) => ConnectAll(g.Key, items);
                        head.Controls.Add(connect, 1, 0);
                    }
                    _list.Controls.Add(head);
                }
                foreach (DockItem i in items)
                {
                    var row = new ServerRow(i) { Size = new Size(Px(W), Px(62)), Margin = new Padding(0, 0, 0, Px(4)) };
                    row.Click += (s, e) => Connect(i);
                    row.MouseUp += (s, e) => { if (e.Button == MouseButtons.Right) ShowMenu(i, row, e.Location); };
                    row.KeyDown += (s, e) => { if (e.KeyCode == Keys.Apps || e.KeyCode == Keys.F10 && e.Shift) { e.Handled = true; ShowMenu(i, row, new Point(Px(20), Px(20))); } };
                    _list.Controls.Add(row);
                }
            }
            _list.ResumeLayout(true);
        }

        private int Px(int n) { return LogicalToDeviceUnits(n); }

        private void Connect(DockItem i) { Servers.Connect(i, m => { if (!IsDisposed) Dialogs.Error(this, m); }); }

        private void ConnectAll(string site, List<DockItem> items)
        {
            if (items.Count >= Ask && ChoiceForm.Ask(this, L.T("ServerConnectAll"), L.T("ServerConnectAllAsk", items.Count, site), L.T("ServerConnectAll"), L.T("Cancel")) != 0) return;
            foreach (DockItem i in items) Connect(i);
        }

        private void ShowMenu(DockItem i, Control row, Point at)
        {
            foreach (ToolStripItem old in _menu.Items.Cast<ToolStripItem>().ToList()) old.Dispose();
            _menu.Items.Add(L.T("ServerConnect"), null, (s, e) => Connect(i));
            var edit = _menu.Items.Add(L.T("ServerDetails"), null, (s, e) => Edit(i));
            edit.Enabled = !Policy.Current.IsOff(Policy.CustomItems) && Config().Roots.Any(r => Holds(r, i));
            _menu.Show(row, at);
        }

        private static bool Holds(DockItem root, DockItem item) { return root.Children.Any(c => c == item || Holds(c, item)); }

        private void Edit(DockItem i)
        {
            List<string> sites = Servers.All(Config()).Select(s => s.Site).Where(s => !string.IsNullOrWhiteSpace(s)).Distinct(StringComparer.CurrentCultureIgnoreCase).OrderBy(s => s).ToList();
            using (var f = new ServerDetailsForm(i, sites))
            {
                if (f.ShowDialog(this) != DialogResult.OK) return;
                // Derselbe Server kann in mehreren Docks liegen: überall gleich
                foreach (DockItem same in Same(Config(), i)) { same.Site = f.Place; same.Note = f.Note; }
                Save();
                Tick();
            }
        }

        private static IEnumerable<DockItem> Same(DockConfig config, DockItem item)
        {
            IEnumerable<DockItem> Walk(DockItem i) => new[] { i }.Concat(i.Children.SelectMany(Walk));
            return config.Roots.SelectMany(Walk).Where(i => i.Target == item.Target && i.Arguments == item.Arguments).ToList();
        }

        private void Export()
        {
            using (var dialog = new SaveFileDialog { FileName = "GirAncora-Server-" + DateTime.Now.ToString("yyyy-MM-dd") + ".csv", Filter = "CSV|*.csv" })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                try { File.WriteAllText(dialog.FileName, Csv(Servers.All(Config())), new UTF8Encoding(true)); }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { Dialogs.Error(this, ex.Message); }
            }
        }

        /// <summary>Eine Zeile je geprüften fünf Minuten. Notizen bleiben draußen, die Datei geht oft an andere.</summary>
        internal static string Csv(IEnumerable<DockItem> items)
        {
            string sep = L.Culture.TextInfo.ListSeparator;
            string Field(object value)
            {
                string v = Convert.ToString(value, L.Culture) ?? "";
                if (v.Length > 0 && "=+-@\t\r".IndexOf(v[0]) >= 0) v = "'" + v; // sonst rechnet Excel damit
                return v.Contains(sep) || v.IndexOfAny(new[] { '"', '\n', '\r' }) >= 0 ? "\"" + v.Replace("\"", "\"\"") + "\"" : v;
            }
            var text = new StringBuilder();
            void Line(params object[] v) => text.Append(string.Join(sep, v.Select(Field))).Append("\r\n");
            Line(L.T("Name"), L.T("ServerAddress"), L.T("ServerSite"), L.T("ServerCsvTime"), L.T("ServerUp"), L.T("ServerDown"), L.T("ServerCsvMs"));
            foreach (DockItem i in items.Where(i => i.Check != null))
            {
                ServerHistory h = ServerWatch.HistoryOf(i.Check);
                for (long slot = ServerHistory.Now - ServerHistory.Count + 1; slot <= ServerHistory.Now; slot++)
                    if (h[slot] is ServerHistory.Slot s)
                        Line(i.Name, i.Check, i.Site, ServerHistory.Start(slot).ToLocalTime().ToString("yyyy-MM-dd HH:mm"), s.Up, s.Down, s.Up > 0 ? (s.Sum / s.Up).ToString() : "");
            }
            return text.ToString();
        }
    }

    /// <summary>Eine Zeile der Server-Ansicht. Ein Knopf, damit sie auch mit Tastatur und Vorleseprogramm geht.</summary>
    internal sealed class ServerRow : Button
    {
        private static readonly Color Good = Color.FromArgb(0x2E, 0x9E, 0x5B), Bad = Color.FromArgb(0xD1, 0x3B, 0x3B);
        private readonly DockItem _item;
        private Reach _state;
        private ServerHistory _history;

        public ServerRow(DockItem item)
        {
            _item = item;
            UseMnemonic = false;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            Update2();
        }

        public void Update2()
        {
            _state = ServerWatch.Of(_item.Check);
            _history = ServerWatch.HistoryOf(_item.Check);
            AccessibleName = _item.Name + ", " + Status() + (Outage() is string o ? ", " + o : "");
            AccessibleDescription = _item.Note;
            Invalidate();
        }

        private string Status()
        {
            if (_item.Check == null) return L.T("ServerUnchecked");
            return _state == Reach.Up ? L.T("ServerUp") + (_history.Ms >= 0 ? ", " + (_history.Ms < 1 ? "< 1" : _history.Ms.ToString(L.Culture)) + " ms" : "") : _state == Reach.Down ? L.T("ServerDown") : L.T("ServerUnchecked");
        }

        private string Outage()
        {
            if (_history.From == null) return null;
            (TimeSpan length, bool least) = _history.Outage(DateTime.UtcNow);
            string span = Span(length);
            if (least) span = L.T("ServerAtLeast", span);
            DateTime from = _history.From.Value.ToLocalTime();
            return Text2(from.Date == DateTime.Today ? from.ToString("t", L.Culture) : from.ToString("g", L.Culture), span);
        }

        private string Text2(string from, string span) { return _history.To == null ? L.T("ServerDownSince", from, span) : L.T("ServerLastOutage", from, span); }

        internal static string Span(TimeSpan t)
        {
            if (t.TotalMinutes < 1) return "< 1 min";
            if (t.TotalHours < 1) return (int)t.TotalMinutes + " min";
            return t.TotalDays < 1 ? (int)t.TotalHours + " h " + t.Minutes + " min" : L.T("ServerDays", (int)t.TotalDays) + " " + t.Hours + " h";
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            float u = DeviceDpi / 96f;
            Color back = Parent?.BackColor ?? BackColor, text = Parent?.ForeColor ?? ForeColor, accent = ThemedControls.Current?.Accent ?? SystemColors.Highlight, soft = ThemedControls.Current?.SecondaryText ?? text;
            bool high = ThemedControls.Current?.HighContrast ?? false, hot = ClientRectangle.Contains(PointToClient(Cursor.Position));
            Color good = high ? text : Good, bad = high ? text : Bad;
            g.Clear(back);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Modern.Box(g, ClientRectangle, (int)(8 * u), Contrast.Mix(back, text, hot || Focused ? 0.09f : 0.04f), Focused ? accent : Contrast.Mix(back, text, 0.12f));
            g.ScaleTransform(u, u);
            // Zeichen und Text, nicht nur Farbe
            var dot = new RectangleF(14, 13, 18, 18);
            using (var pen = new Pen(soft, 2f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                if (_state == Reach.Unknown) { g.DrawEllipse(pen, dot.X + 1, dot.Y + 1, 16, 16); g.DrawLine(pen, 19, 22, 27, 22); }
                else
                {
                    using (var fill = new SolidBrush(_state == Reach.Up ? good : bad)) g.FillEllipse(fill, dot);
                    pen.Color = high ? back : Color.White;
                    if (_state == Reach.Up) g.DrawLines(pen, new[] { new PointF(18.5f, 22.5f), new PointF(21.7f, 25.7f), new PointF(27.5f, 18.8f) });
                    else { g.DrawLine(pen, 19.5f, 18.5f, 26.5f, 25.5f); g.DrawLine(pen, 26.5f, 18.5f, 19.5f, 25.5f); }
                }
            }
            DrawBox.Text(g, _item.Name ?? "", 42, 6, 270, 14, text, true);
            DrawBox.Text(g, Status(), 42, 25, 270, 12, soft);
            string third = string.IsNullOrWhiteSpace(_item.Note) ? _item.Check : _item.Note.Replace('\r', ' ').Replace('\n', ' ');
            DrawBox.Text(g, third ?? "", 42, 41, 270, 11.5f, soft);
            // 24 Stunden: volle Höhe = Ausfall, halbe = erreichbar, Punktlinie = nicht geprüft
            const float x = 326, y = 10, w = 300, h = 20;
            long first = ServerHistory.Now - ServerHistory.Count + 1;
            g.SmoothingMode = SmoothingMode.None;
            using (var none = new SolidBrush(Contrast.Mix(back, text, 0.28f))) using (var ok = new SolidBrush(good)) using (var no = new SolidBrush(bad))
            {
                float step = w / ServerHistory.Count;
                g.FillRectangle(none, x, y + h - 2, w, 2);
                for (int i = 0; i < ServerHistory.Count; i++)
                {
                    if (!(_history[first + i] is ServerHistory.Slot s)) continue;
                    bool down = s.Down > 0;
                    g.FillRectangle(down ? no : ok, x + i * step, down ? y : y + h / 2, Math.Max(step, 1.2f), down ? h : h / 2);
                }
            }
            DrawBox.Text(g, Outage() ?? (_item.Check == null ? "" : L.T("ServerNoOutage")), x - 2, 36, w + 4, 11.5f, soft);
        }
    }

    /// <summary>Gruppe (Standort oder Kunde) und Notiz zu einem Server.</summary>
    internal sealed class ServerDetailsForm : Form
    {
        private readonly ComboBox _site = new ComboBox { Width = 340, DropDownStyle = ComboBoxStyle.DropDown };
        private readonly TextBox _note = new TextBox { Width = 340, Height = 90, Multiline = true, AcceptsReturn = true, ScrollBars = ScrollBars.Vertical, MaxLength = 1000 };

        public string Place => string.IsNullOrWhiteSpace(_site.Text) ? null : _site.Text.Trim();
        public string Note => string.IsNullOrWhiteSpace(_note.Text) ? null : _note.Text.Trim();

        public ServerDetailsForm(DockItem item, List<string> sites)
        {
            Dialogs.Setup(this, item.Name);
            SuspendLayout();
            TableLayoutPanel t = Dialogs.Table(2);
            _site.Items.AddRange(sites.Cast<object>().ToArray());
            _site.Text = item.Site ?? ""; _note.Text = (item.Note ?? "").Replace("\r\n", "\n").Replace("\n", "\r\n");
            t.Controls.Add(Dialogs.Caption(L.T("ServerSite")), 0, 0); t.Controls.Add(_site, 1, 0);
            t.Controls.Add(Dialogs.Caption(L.T("ServerNote")), 0, 1); t.Controls.Add(_note, 1, 1);
            t.Controls.Add(new Label { Text = L.T("ServerNoteHint"), AutoSize = true, Tag = "hinweis", MaximumSize = new Size(340, 0), Margin = new Padding(3, 2, 3, 6) }, 1, 2);
            Controls.Add(t);
            Controls.Add(Dialogs.OkCancel(this));
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            ThemedControls.Apply(this);
            ResumeLayout(true);
        }
    }
}
