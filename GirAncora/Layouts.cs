using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using System.Xml.Serialization;

namespace GirAncora
{
    /// <summary>Anordnung mehrerer Fenster auf diesem PC. Liegt nicht im geteilten Datenordner, weil sie zu genau diesen Monitoren gehört.</summary>
    public class WindowLayout
    {
        [XmlAttribute] public string Id { get; set; } = Guid.NewGuid().ToString("N").Substring(0, 8);
        [XmlAttribute] public string Name { get; set; } = "";
        [XmlAttribute, System.ComponentModel.DefaultValue(0)] public int Keys { get; set; }
        [XmlAttribute, System.ComponentModel.DefaultValue(false)] public bool Win { get; set; }
        /// <summary>Von selbst anwenden, sobald genau diese Monitore angeschlossen sind.</summary>
        [XmlAttribute, System.ComponentModel.DefaultValue(false)] public bool Auto { get; set; }
        /// <summary>Nur zusammen mit diesem Monitorprofil; leer = jedes.</summary>
        [XmlAttribute, System.ComponentModel.DefaultValue("")] public string Profile { get; set; } = "";
        /// <summary>Mit diesem Dock anwenden (Id, leer = Standard-Dock); null = nicht.</summary>
        [XmlAttribute] public string Dock { get; set; }
        /// <summary>Uhrzeit "08:00"; null = kein Zeitplan.</summary>
        [XmlAttribute] public string Time { get; set; }
        /// <summary>Wochentage als Bits, Sonntag = 1.</summary>
        [XmlAttribute, System.ComponentModel.DefaultValue(0x3E)] public int Days { get; set; } = 0x3E;
        [XmlAttribute] public DateTime LastRun { get; set; }
        /// <summary>Auch von selbst fehlende Programme starten.</summary>
        [XmlAttribute, System.ComponentModel.DefaultValue(false)] public bool AutoStart { get; set; }
        [XmlElement("Monitor")] public List<string> Monitors { get; set; } = new List<string>();
        [XmlElement("Window")] public List<LayoutWindow> Windows { get; set; } = new List<LayoutWindow>();

        [XmlIgnore] internal Shortcut Shortcut { get => new Shortcut((Keys)Keys, Win); set { Keys = (int)value.Keys; Win = value.Win; } }
        internal WindowLayout Copy()
        {
            var c = (WindowLayout)MemberwiseClone();
            c.Monitors = Monitors.ToList(); c.Windows = Windows.Select(w => w.Copy()).ToList();
            return c;
        }
    }

    public class LayoutWindow
    {
        [XmlAttribute] public string Name { get; set; } = "";
        [XmlAttribute] public string Target { get; set; } = "";
        /// <summary>Kennung des Monitors; die Nummer in Place gilt nur, wenn er fehlt.</summary>
        [XmlAttribute] public string Monitor { get; set; } = "";
        public WindowPlace Place { get; set; } = new WindowPlace();
        /// <summary>Ordner, Webadressen (mit Leerzeichen getrennt) oder Datei; leer = nur das Programm.</summary>
        public string Open { get; set; }
        /// <summary>Profil von Windows Terminal.</summary>
        public string Profile { get; set; }
        internal bool HasContent => !string.IsNullOrWhiteSpace(Open) || !string.IsNullOrEmpty(Profile);

        internal LayoutWindow Copy() { var c = (LayoutWindow)MemberwiseClone(); c.Place = Place.Copy(); return c; }
    }

    internal static class Layouts
    {
        public const string Prefix = "Layout:";
        private static int _running;

        public static List<WindowLayout> All => LocalState.Current.Layouts;
        /// <summary>Für Tasten, Suche und Automatik: leer, solange die Funktion abgeschaltet ist.</summary>
        public static List<WindowLayout> Active => Features.On(Features.Layouts) ? All : new List<WindowLayout>();
        public static WindowLayout Of(string target) { return target != null && target.StartsWith(Prefix, StringComparison.Ordinal) ? All.Find(l => Prefix + l.Id == target) : null; }
        public static bool Is(string target) { return target != null && target.StartsWith(Prefix, StringComparison.Ordinal); }
        public static DockItem Item(WindowLayout l) { return new DockItem { Kind = ItemKind.System, Name = l.Name, Target = Prefix + l.Id }; }
        public static List<string> MonitorsNow() { return WindowPlacer.Screens().Select(Monitors.KeyOf).ToList(); }

        /// <summary>Alle offenen Fenster, auch mehrere eines Programms. Minimierte haben keinen Platz und fehlen; Titel werden nicht gespeichert.</summary>
        public static void Capture(WindowLayout layout)
        {
            layout.Monitors = MonitorsNow();
            Dictionary<IntPtr, string> folders = LayoutOpen.Folders();
            layout.Windows = Open().Select(o => new { o.Item, o.Window, Place = WindowPlacer.Read(o.Window) }).Where(o => o.Place != null)
                .Select(o => new LayoutWindow { Name = NameOf(o.Item), Target = o.Item.Target, Place = o.Place, Monitor = layout.Monitors.ElementAtOrDefault(o.Place.Monitor - 1) ?? "", Open = folders.TryGetValue(o.Window, out string at) ? at : null })
                .OrderBy(w => w.Place.Monitor).ThenBy(w => w.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
        }

        /// <summary>Kennt die App-Liste ein Programm nicht, heißt der Eintrag nach dem Fenstertitel; der gehört nicht in die Datei.</summary>
        private static string NameOf(DockItem item)
        {
            const string apps = @"shell:AppsFolder\";
            if (!item.Target.StartsWith(apps, StringComparison.OrdinalIgnoreCase)) return item.Name;
            string id = item.Target.Substring(apps.Length);
            return AppCatalog.NameOf(id) ?? id.Split('_', '!')[0];
        }

        private struct Found { public DockItem Item; public IntPtr Window; }

        private static List<Found> Open()
        {
            return AppWindows.All().Select(w => new Found { Item = AppWindows.ItemOf(w.Handle), Window = w.Handle }).Where(f => f.Item != null && !string.IsNullOrEmpty(f.Item.Target)).ToList();
        }

        /// <summary>start: fehlende Programme öffnen. Läuft im Hintergrund, done kommt aus diesem Thread.</summary>
        public static void Apply(WindowLayout layout, bool start, Action<string> done)
        {
            if (Interlocked.Exchange(ref _running, 1) == 1) return; // das vorige ordnet noch
            SnapZones.Keep();
            WindowLayout work = layout.Copy();
            List<string> now = MonitorsNow();
            // Dieselben Monitore können an anderer Stelle stehen: erst nach Kennung, sonst bleibt die Nummer.
            foreach (LayoutWindow w in work.Windows) if (now.IndexOf(w.Monitor) is int at && at >= 0) w.Place.Monitor = at + 1;
            Native.AllowSetForegroundWindow(-1);
            var thread = new Thread(() =>
            {
                int moved = 0, started = 0;
                var failed = new List<string>();
                try
                {
                    List<Found> open = Open();
                    var missing = new List<LayoutWindow>();
                    Dictionary<IntPtr, string> folders = work.Windows.Any(w => LayoutOpen.KindOf(w.Target) == OpenKind.Folder) ? LayoutOpen.Folders() : new Dictionary<IntPtr, string>();
                    foreach (IGrouping<string, LayoutWindow> app in work.Windows.GroupBy(w => w.Target, StringComparer.OrdinalIgnoreCase).ToList())
                    {
                        List<IntPtr> windows = open.Where(o => o.Item.Target.Equals(app.Key, StringComparison.OrdinalIgnoreCase)).Select(o => o.Window).ToList();
                        List<LayoutWindow> wanted = app.ToList();
                        // Erst, was sich erkennen lässt: der Explorer mit genau diesem Ordner, Word mit genau dieser Datei.
                        var pairs = new List<KeyValuePair<IntPtr, LayoutWindow>>();
                        foreach (LayoutWindow w in wanted.ToList())
                            if (windows.FirstOrDefault(h => LayoutOpen.Shows(w, h, folders) == true) is IntPtr hit && hit != IntPtr.Zero) { pairs.Add(new KeyValuePair<IntPtr, LayoutWindow>(hit, w)); windows.Remove(hit); wanted.Remove(w); }
                        pairs.AddRange(Match(windows, wanted.Where(w => windows.All(h => LayoutOpen.Shows(w, h, folders) != false)).ToList()));
                        foreach (KeyValuePair<IntPtr, LayoutWindow> pair in pairs)
                            if (WindowPlacer.Apply(pair.Key, pair.Value.Place)) moved++; else if (!failed.Contains(pair.Value.Name)) failed.Add(pair.Value.Name);
                        // Ohne eigenen Inhalt ein Start je Programm: Viele stellen ihre übrigen Fenster selbst wieder her.
                        if (start) missing.AddRange(app.Where(w => pairs.All(p => p.Value != w)).Where(w => w.HasContent || pairs.Count == 0 && w == app.First(x => !x.HasContent)));
                    }
                    foreach (LayoutWindow w in missing) if (LayoutOpen.StartAndPlace(w)) started++; else failed.Add(w.Name);
                }
                catch (Exception ex) { ErrorLog.Write(ex); }
                finally { Interlocked.Exchange(ref _running, 0); }
                string text = work.Name + "\n" + L.T("LayoutDone", moved, started);
                if (failed.Count > 0) text += "\n" + L.T("LayoutFailed", string.Join(", ", failed));
                done?.Invoke(text);
            }) { IsBackground = true, Name = "Fensterlayout" };
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
        }

        /// <summary>Mehrere Fenster eines Programms: Jedes nimmt den nächstgelegenen Platz, damit sich möglichst wenig bewegt.</summary>
        internal static List<KeyValuePair<IntPtr, LayoutWindow>> Match(List<IntPtr> windows, List<LayoutWindow> places)
        {
            double Far(WindowPlace a, WindowPlace b)
            {
                if (a == null) return 1e6; // minimiert: bekommt, was übrig bleibt
                WindowPlace x = a.Maximized ? new WindowPlace() : a, y = b.Maximized ? new WindowPlace() : b;
                return (a.Monitor == b.Monitor ? 0 : 1000) + Math.Abs(x.Left - y.Left) + Math.Abs(x.Top - y.Top) + Math.Abs(x.Width - y.Width) + Math.Abs(x.Height - y.Height);
            }
            Dictionary<IntPtr, WindowPlace> at = windows.ToDictionary(w => w, WindowPlacer.Read);
            var result = new List<KeyValuePair<IntPtr, LayoutWindow>>();
            foreach (var p in windows.SelectMany(w => places.Select(l => new { w, l, far = Far(at[w], l.Place) })).OrderBy(p => p.far).ToList())
                if (result.All(r => r.Key != p.w && r.Value != p.l)) result.Add(new KeyValuePair<IntPtr, LayoutWindow>(p.w, p.l));
            return result;
        }

        /// <summary>Fällige Zeitpläne; bis zehn Minuten danach, falls der PC gerade erst aufwacht.</summary>
        internal static WindowLayout Due(IEnumerable<WindowLayout> layouts, DateTime now)
        {
            return layouts.FirstOrDefault(l => l.Time != null && TimeSpan.TryParse(l.Time, System.Globalization.CultureInfo.InvariantCulture, out TimeSpan at) && (l.Days & (1 << (int)now.DayOfWeek)) != 0
                && now.TimeOfDay >= at && now.TimeOfDay < at + TimeSpan.FromMinutes(10) && l.LastRun.Date != now.Date);
        }

        /// <summary>Welches Layout gehört von selbst zu diesen Monitoren? Eines mit passendem Profil geht vor.</summary>
        internal static WindowLayout ForMonitors(IEnumerable<WindowLayout> layouts, ICollection<string> now, string profile)
        {
            return layouts.Where(l => l.Auto && l.Monitors.Count == now.Count && l.Monitors.All(now.Contains) && (string.IsNullOrEmpty(l.Profile) || l.Profile == profile))
                .OrderByDescending(l => !string.IsNullOrEmpty(l.Profile)).FirstOrDefault();
        }
    }

    /// <summary>Kleines Bild der Monitore. Fenster lassen sich darin ziehen, an den Rändern ändern und per Doppelklick maximieren.</summary>
    internal sealed class LayoutPreview : Control
    {
        private static readonly double[] Stops = { 0, 25, 33.3, 50, 66.7, 75, 100 };
        private WindowLayout _layout;
        private int _selected = -1, _grip = -1; // 0 = verschieben, sonst Bits: 1 links, 2 rechts, 4 oben, 8 unten
        private PointF _from;
        private RectangleF _was;

        public int Selected => _selected;
        public event Action Picked, Placed;

        public LayoutPreview() { SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true); TabStop = false; }

        public void Show(WindowLayout layout, int selected) { _layout = layout; _selected = selected; Invalidate(); }

        private float Factor(out float ox, out float oy, out Rectangle all)
        {
            all = WindowPlacer.Screens().Select(s => s.Bounds).Aggregate(Rectangle.Union);
            float f = Math.Min((Width - 8f) / all.Width, (Height - 8f) / all.Height);
            ox = (Width - all.Width * f) / 2 - all.X * f; oy = (Height - all.Height * f) / 2 - all.Y * f;
            return f;
        }

        private RectangleF Map(Rectangle r) { float f = Factor(out float ox, out float oy, out _); return new RectangleF(ox + r.X * f, oy + r.Y * f, r.Width * f, r.Height * f); }
        private PointF Unmap(Point p) { float f = Factor(out float ox, out float oy, out _); return new PointF((p.X - ox) / f, (p.Y - oy) / f); }

        private static Screen ScreenOf(LayoutWindow w)
        {
            List<Screen> screens = WindowPlacer.Screens();
            int at = screens.FindIndex(s => Monitors.KeyOf(s) == w.Monitor);
            if (at < 0) at = w.Place.Monitor >= 1 && w.Place.Monitor <= screens.Count ? w.Place.Monitor - 1 : Math.Max(0, screens.FindIndex(s => s.Primary));
            return screens[at];
        }

        private static Rectangle AreaOf(LayoutWindow w) { Rectangle work = ScreenOf(w).WorkingArea; return w.Place.Maximized ? work : w.Place.Area(work); }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var frame = new Pen(Color.FromArgb(150, ForeColor), 1.5f)) using (var pane = new SolidBrush(Color.FromArgb(18, ForeColor)))
                foreach (Screen s in WindowPlacer.Screens()) { RectangleF r = Map(s.Bounds); g.FillRectangle(pane, r); g.DrawRectangle(frame, r.X, r.Y, r.Width, r.Height); }
            if (_layout == null) return;
            Color accent = BackColor.GetBrightness() < 0.5f ? Color.FromArgb(0x60, 0xC0, 0xFF) : Color.FromArgb(0x00, 0x67, 0xC0);
            for (int pass = 0; pass < 2; pass++) // das gewählte zuletzt, damit es oben liegt
                for (int i = 0; i < _layout.Windows.Count; i++)
                {
                    if (i == _selected != (pass == 1)) continue;
                    RectangleF r = RectangleF.Inflate(Map(AreaOf(_layout.Windows[i])), -1.5f, -1.5f);
                    if (r.Width < 2 || r.Height < 2) continue;
                    using (var fill = new SolidBrush(Color.FromArgb(pass == 1 ? 150 : 45, accent))) g.FillRectangle(fill, r);
                    using (var line = new Pen(accent, pass == 1 ? 2 : 1)) g.DrawRectangle(line, r.X, r.Y, r.Width, r.Height);
                    if (r.Width > 34 && r.Height > 16) TextRenderer.DrawText(g, _layout.Windows[i].Name, Font, Rectangle.Round(r), ForeColor, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
                }
        }

        private int Hit(Point p)
        {
            if (_layout == null) return -1;
            bool In(int i) => RectangleF.Inflate(Map(AreaOf(_layout.Windows[i])), 3, 3).Contains(p);
            if (_selected >= 0 && _selected < _layout.Windows.Count && In(_selected)) return _selected;
            // Liegen mehrere übereinander, ist das kleinste gemeint.
            return Enumerable.Range(0, _layout.Windows.Count).Where(In).OrderBy(i => { Rectangle a = AreaOf(_layout.Windows[i]); return (long)a.Width * a.Height; }).DefaultIfEmpty(-1).First();
        }

        private int GripAt(int i, Point p)
        {
            if (_layout.Windows[i].Place.Maximized) return 0;
            RectangleF r = Map(AreaOf(_layout.Windows[i]));
            const float near = 6;
            return (Math.Abs(p.X - r.Left) < near ? 1 : Math.Abs(p.X - r.Right) < near ? 2 : 0) | (Math.Abs(p.Y - r.Top) < near ? 4 : Math.Abs(p.Y - r.Bottom) < near ? 8 : 0);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            int i = Hit(e.Location);
            _selected = i;
            Invalidate();
            Picked?.Invoke();
            if (i < 0) return;
            if (e.Clicks == 2) { _layout.Windows[i].Place.Maximized = !_layout.Windows[i].Place.Maximized; Placed?.Invoke(); return; }
            _grip = GripAt(i, e.Location); _from = Unmap(e.Location); _was = AreaOf(_layout.Windows[i]);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_grip < 0)
            {
                int i = Hit(e.Location), at = i < 0 ? 0 : GripAt(i, e.Location);
                Cursor = i < 0 ? Cursors.Default : at == 0 ? Cursors.SizeAll : at == 5 || at == 10 ? Cursors.SizeNWSE : at == 6 || at == 9 ? Cursors.SizeNESW : at < 4 ? Cursors.SizeWE : Cursors.SizeNS;
                return;
            }
            PointF now = Unmap(e.Location);
            float dx = now.X - _from.X, dy = now.Y - _from.Y;
            if (Math.Abs(dx) + Math.Abs(dy) < 40 && _grip == 0) return;
            Drag(_layout.Windows[_selected], _grip, _was, dx, dy, now);
            Invalidate();
        }

        /// <summary>Rechnet in Prozent der Arbeitsfläche und rastet an Hälften, Dritteln und Vierteln ein.</summary>
        internal static void Drag(LayoutWindow w, int grip, RectangleF was, float dx, float dy, PointF mouse)
        {
            Screen screen = grip == 0 ? Screen.FromPoint(Point.Round(mouse)) : ScreenOf(w);
            Rectangle work = screen.WorkingArea;
            if (w.Place.Maximized) { was = new RectangleF(mouse.X - dx - work.Width * 0.3f, was.Y, work.Width * 0.6f, work.Height * 0.7f); w.Place.Maximized = false; }
            double l = 100.0 * (was.Left + ((grip == 0 || (grip & 1) != 0) ? dx : 0) - work.Left) / work.Width, r = 100.0 * (was.Right + ((grip == 0 || (grip & 2) != 0) ? dx : 0) - work.Left) / work.Width;
            double t = 100.0 * (was.Top + ((grip == 0 || (grip & 4) != 0) ? dy : 0) - work.Top) / work.Height, b = 100.0 * (was.Bottom + ((grip == 0 || (grip & 8) != 0) ? dy : 0) - work.Top) / work.Height;
            double Snap(double v) { double s = Stops.OrderBy(x => Math.Abs(x - v)).First(); return Math.Abs(s - v) < 2.5 ? s : v; }
            if (grip == 0)
            {
                double width = Math.Min(100, r - l), height = Math.Min(100, b - t);
                l = Math.Max(0, Math.Min(100 - width, l)); t = Math.Max(0, Math.Min(100 - height, t));
                if (Snap(l) != l) l = Snap(l); else if (Snap(l + width) != l + width) l = Snap(l + width) - width;
                if (Snap(t) != t) t = Snap(t); else if (Snap(t + height) != t + height) t = Snap(t + height) - height;
                r = l + width; b = t + height;
            }
            else
            {
                if ((grip & 1) != 0) l = Math.Max(0, Math.Min(r - 10, Snap(l)));
                if ((grip & 2) != 0) r = Math.Min(100, Math.Max(l + 10, Snap(r)));
                if ((grip & 4) != 0) t = Math.Max(0, Math.Min(b - 10, Snap(t)));
                if ((grip & 8) != 0) b = Math.Min(100, Math.Max(t + 10, Snap(b)));
            }
            w.Place.Left = Math.Round(Math.Max(0, l), 1); w.Place.Top = Math.Round(Math.Max(0, t), 1);
            w.Place.Width = Math.Round(r - l, 1); w.Place.Height = Math.Round(b - t, 1);
            w.Place.Monitor = Monitors.NumberOf(screen); w.Monitor = Monitors.KeyOf(screen);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (_grip < 0) return;
            _grip = -1;
            Placed?.Invoke();
        }
    }

    /// <summary>Wann ein Layout von selbst angewendet wird.</summary>
    internal sealed class LayoutAutoForm : Form
    {
        private readonly WindowLayout _layout;
        private readonly ComboBox _monitors = new ComboBox { Width = 380, DropDownStyle = ComboBoxStyle.DropDownList }, _dock = new ComboBox { Width = 380, DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly CheckBox _timed = new Toggle { Text = L.T("LayoutTimed"), AutoSize = true }, _start = new Toggle { Text = L.T("LayoutAutoStart"), AutoSize = true, Margin = new Padding(3, 14, 3, 0) };
        private readonly MaskedTextBox _time = new MaskedTextBox("00:00") { Width = 56 };
        private readonly CheckBox[] _days = new CheckBox[7];
        private readonly List<string> _profiles, _docks;

        public LayoutAutoForm(DockConfig config, WindowLayout layout)
        {
            _layout = layout;
            Dialogs.Setup(this, L.T("LayoutAuto"));
            StartPosition = FormStartPosition.CenterParent;
            SuspendLayout();
            TableLayoutPanel t = Dialogs.Table(1);
            Label Head(string text) => new Label { Text = text, AutoSize = true, Font = new Font(SystemFonts.MessageBoxFont, FontStyle.Bold), Margin = new Padding(3, 8, 3, 2) };
            _profiles = Monitors.ProfilesFor(LocalState.Current, layout.Monitors).Select(p => p.Name).Where(n => n.Length > 0).Distinct().ToList();
            if (!string.IsNullOrEmpty(layout.Profile) && !_profiles.Contains(layout.Profile)) _profiles.Add(layout.Profile);
            _monitors.Items.Add(L.T("LayoutAutoOff"));
            _monitors.Items.Add(L.T("LayoutAutoMonitors", layout.Monitors.Count));
            foreach (string p in _profiles) _monitors.Items.Add(L.T("LayoutAutoProfile", p));
            _monitors.SelectedIndex = !layout.Auto ? 0 : string.IsNullOrEmpty(layout.Profile) ? 1 : _profiles.IndexOf(layout.Profile) + 2;
            _docks = config.DockIds();
            _dock.Items.Add(L.T("LayoutDockNone"));
            foreach (string id in _docks) _dock.Items.Add(config.NameOf(id));
            _dock.SelectedIndex = layout.Dock == null ? 0 : _docks.IndexOf(layout.Dock) + 1;
            t.Controls.Add(Head(L.T("PageMonitors"))); t.Controls.Add(_monitors);
            t.Controls.Add(Head(L.T("LayoutDock"))); t.Controls.Add(_dock);
            t.Controls.Add(Head(L.T("LayoutSchedule")));
            var row = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
            row.Controls.Add(_timed); row.Controls.Add(_time);
            t.Controls.Add(row);
            var days = new FlowLayoutPanel { AutoSize = true, MaximumSize = new Size(400, 0), Margin = Padding.Empty };
            for (int i = 0; i < 7; i++)
            {
                int day = (i + 1) % 7; // Woche beginnt mit Montag
                _days[day] = new Toggle { Text = L.Culture.DateTimeFormat.GetAbbreviatedDayName((DayOfWeek)day), AutoSize = true, Checked = (layout.Days & (1 << day)) != 0, Margin = new Padding(3, 4, 6, 0) };
                days.Controls.Add(_days[day]);
            }
            t.Controls.Add(days);
            _time.Text = layout.Time ?? "08:00";
            _timed.Checked = layout.Time != null;
            void Show2() { _time.Enabled = _timed.Checked; foreach (CheckBox d in _days) d.Enabled = _timed.Checked; }
            _timed.CheckedChanged += (s, e) => Show2();
            Show2();
            _start.Checked = layout.AutoStart;
            t.Controls.Add(_start);
            t.Controls.Add(new Label { Text = L.T("LayoutAutoHint"), AutoSize = true, Tag = "hinweis", MaximumSize = new Size(390, 0), Margin = new Padding(3, 2, 3, 4) });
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
            int days = Enumerable.Range(0, 7).Sum(d => _days[d].Checked ? 1 << d : 0);
            TimeSpan at = TimeSpan.Zero;
            if (_timed.Checked && (days == 0 || !TimeSpan.TryParseExact(_time.Text, @"hh\:mm", System.Globalization.CultureInfo.InvariantCulture, out at))) { Dialogs.Error(this, L.T("RuleIncomplete")); e.Cancel = true; return; }
            _layout.Auto = _monitors.SelectedIndex > 0;
            _layout.Profile = _monitors.SelectedIndex > 1 ? _profiles[_monitors.SelectedIndex - 2] : "";
            _layout.Dock = _dock.SelectedIndex > 0 ? _docks[_dock.SelectedIndex - 1] : null;
            string time = _timed.Checked ? at.ToString(@"hh\:mm") : null;
            // Heute schon vorbei? Dann erst morgen, sonst liefe es gleich nach dem Speichern los.
            if (time != _layout.Time && time != null && at <= DateTime.Now.TimeOfDay) _layout.LastRun = DateTime.Now;
            else if (time != _layout.Time) _layout.LastRun = DateTime.MinValue;
            _layout.Time = time; _layout.Days = days == 0 ? 0x3E : days;
            _layout.AutoStart = _start.Checked;
        }

        public static string Describe(DockConfig config, WindowLayout l)
        {
            var parts = new List<string>();
            if (l.Auto) parts.Add(string.IsNullOrEmpty(l.Profile) ? L.T("LayoutAutoMonitors", l.Monitors.Count) : L.T("LayoutAutoProfile", l.Profile));
            if (l.Dock != null) parts.Add(L.T("LayoutWithDock", config.NameOf(l.Dock)));
            if (l.Time != null) parts.Add((l.Days == 0x7F ? "" : string.Join(" ", Enumerable.Range(1, 7).Select(i => i % 7).Where(d => (l.Days & (1 << d)) != 0).Select(d => L.Culture.DateTimeFormat.AbbreviatedDayNames[d])) + ", ") + l.Time);
            return parts.Count == 0 ? L.T("LayoutAutoOff") : string.Join("; ", parts);
        }
    }

    /// <summary>Layouts anlegen, umbenennen, mit Taste und Monitoren verbinden.</summary>
    internal sealed class LayoutsForm : Form
    {
        private readonly DockConfig _config;
        private readonly List<WindowLayout> _layouts = Layouts.All.Select(l => l.Copy()).ToList();
        private readonly ListBox _list = new ListBox { Width = 180, Height = 300, IntegralHeight = false, BorderStyle = BorderStyle.FixedSingle };
        private readonly TextBox _name = new TextBox { Width = 434 };
        private readonly ShortcutBox _key = new ShortcutBox(true) { Width = 200 };
        private readonly Button _auto = new Button { Width = 434, Height = 30, TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false };
        private readonly LayoutPreview _preview = new LayoutPreview { Width = 434, Height = 118, Margin = new Padding(3, 8, 3, 6) };
        private readonly TextBox _open = new TextBox { Width = 380 };
        private readonly ComboBox _profile = new ComboBox { Width = 200 };
        private readonly Label _openHead = Head(""), _openHint = Hint("");
        private readonly FlowLayoutPanel _openRow = Row(), _profileRow = Row();
        private readonly ListBox _windows = new ListBox { Width = 434, Height = 70, IntegralHeight = false, BorderStyle = BorderStyle.FixedSingle };
        private readonly FlowLayoutPanel _right = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false, Margin = Padding.Empty };
        private readonly Button _remove, _up, _down, _drop, _refresh, _place, _browse;
        private bool _loading;

        /// <summary>Als Symbole ins Dock zu legen.</summary>
        public List<DockItem> ForDock { get; } = new List<DockItem>();
        private WindowLayout Current => _list.SelectedIndex < 0 ? null : _layouts[_list.SelectedIndex];

        public LayoutsForm(DockConfig config, bool addNew, bool canPlace)
        {
            _config = config;
            Dialogs.Setup(this, L.T("LayoutsTitle"));
            SuspendLayout();
            TableLayoutPanel t = Dialogs.Table(2);
            var left = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false, Margin = new Padding(0, 0, 14, 0) };
            left.Controls.Add(_list);
            FlowLayoutPanel row = Row();
            row.Controls.Add(Small(L.T("LayoutNew"), 84, AddLayout));
            row.Controls.Add(_up = Small("↑", 26, () => MoveBy(-1)));
            row.Controls.Add(_down = Small("↓", 26, () => MoveBy(1)));
            row.Controls.Add(_remove = Small("✕", 26, RemoveLayout));
            left.Controls.Add(row);
            t.Controls.Add(left, 0, 0);

            _right.Controls.Add(Head(L.T("Name")));
            _right.Controls.Add(_name);
            _right.Controls.Add(Head(L.T("LayoutKey")));
            row = Row();
            row.Controls.Add(_key);
            row.Controls.Add(Small("✕", 30, () => _key.SetShortcut(default(Shortcut))));
            _right.Controls.Add(row);
            _right.Controls.Add(Head(L.T("LayoutAuto")));
            _right.Controls.Add(_auto);
            _right.Controls.Add(_preview);
            _right.Controls.Add(_windows);
            _right.Controls.Add(_openHead);
            _openRow.Controls.Add(_open);
            _openRow.Controls.Add(_browse = Small("…", 36, Browse));
            _right.Controls.Add(_openRow);
            _profileRow.Controls.Add(Dialogs.Caption(L.T("LayoutProfile")));
            _profileRow.Controls.Add(_profile);
            _right.Controls.Add(_profileRow);
            _right.Controls.Add(_openHint);
            row = Row();
            row.Controls.Add(_drop = Small(L.T("LayoutDrop"), 90, DropWindow));
            row.Controls.Add(_refresh = Small(L.T("LayoutRefresh"), 120, () => { Layouts.Capture(Current); ShowLayout(); }));
            row.Controls.Add(_place = Small(L.T("LayoutToDock"), 100, () => { DockItem item = Layouts.Item(Current); ForDock.RemoveAll(i => i.Target == item.Target); ForDock.Add(item); _place.Enabled = false; }));
            _place.Visible = canPlace;
            _right.Controls.Add(row);
            t.Controls.Add(_right, 1, 0);
            Label note = Hint(L.T("LayoutsHint"));
            note.MaximumSize = new Size(560, 0);
            t.Controls.Add(note, 0, 1); t.SetColumnSpan(note, 2);

            Controls.Add(t);
            Controls.Add(Dialogs.OkCancel(this));
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            ThemedControls.Apply(this);
            ResumeLayout(true);

            _name.TextChanged += (s, e) => { if (_loading || Current == null) return; Current.Name = _name.Text; _loading = true; _list.Items[_list.SelectedIndex] = Title(Current); _loading = false; };
            _key.TextChanged += (s, e) => { if (!_loading && Current != null) Current.Shortcut = _key.GetShortcut(); };
            _auto.Click += (s, e) => { using (var form = new LayoutAutoForm(_config, Current)) form.ShowDialog(this); _auto.Text = LayoutAutoForm.Describe(_config, Current); };
            _windows.SelectedIndexChanged += (s, e) => { if (!_loading) ShowWindow(); };
            _preview.Picked += () => { if (_windows.SelectedIndex != _preview.Selected) _windows.SelectedIndex = _preview.Selected; };
            _preview.Placed += () => { int i = _windows.SelectedIndex; if (i < 0) return; _loading = true; _windows.Items[i] = LineOf(Current.Windows[i]); _windows.SelectedIndex = i; _loading = false; _preview.Show(Current, i); };
            _open.TextChanged += (s, e) => { if (!_loading && Selected != null) Selected.Open = _open.Text.Trim().Length == 0 ? null : _open.Text.Trim(); };
            _profile.TextChanged += (s, e) => { if (!_loading && Selected != null) Selected.Profile = _profile.Text.Trim().Length == 0 ? null : _profile.Text.Trim(); };
            _list.SelectedIndexChanged += (s, e) => { if (!_loading) ShowLayout(); };
            Fill(0);
            if (addNew) Shown += (s, e) => AddLayout();
        }

        private static FlowLayoutPanel Row() { return new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty }; }
        private static Label Head(string text) { return new Label { Text = text, AutoSize = true, Font = new Font(SystemFonts.MessageBoxFont, FontStyle.Bold), Margin = new Padding(3, 8, 3, 2) }; }
        private static Label Hint(string text) { return new Label { Text = text, AutoSize = true, Tag = "hinweis", MaximumSize = new Size(434, 0), Margin = new Padding(3, 4, 3, 2) }; }
        private static string Title(WindowLayout l) { return string.IsNullOrWhiteSpace(l.Name) ? "–" : l.Name; }

        private static Button Small(string text, int width, Action click)
        {
            var button = new Button { Text = text, AutoSize = width > 40, MinimumSize = new Size(width, 27), Size = new Size(width, 27), Margin = new Padding(3, 3, 1, 3) };
            button.Click += (s, e) => click();
            return button;
        }

        private void Fill(int select)
        {
            _loading = true;
            _list.Items.Clear();
            _list.Items.AddRange(_layouts.Select(l => (object)Title(l)).ToArray());
            _list.SelectedIndex = Math.Min(select, _layouts.Count - 1);
            _loading = false;
            ShowLayout();
        }

        private LayoutWindow Selected => Current == null || _windows.SelectedIndex < 0 ? null : Current.Windows[_windows.SelectedIndex];
        private static string LineOf(LayoutWindow w) { return w.Name + "  –  " + w.Place.Describe(); }

        /// <summary>Was das gewählte Fenster öffnen soll, je nach Programm anders beschriftet.</summary>
        private void ShowWindow()
        {
            LayoutWindow w = Selected;
            _loading = true;
            _drop.Enabled = w != null;
            OpenKind kind = LayoutOpen.KindOf(w?.Target);
            _openHead.Visible = _openRow.Visible = _openHint.Visible = w != null;
            _profileRow.Visible = w != null && kind == OpenKind.Terminal;
            _openHead.Text = kind == OpenKind.Folder || kind == OpenKind.Terminal ? L.T("LayoutOpenFolder") : kind == OpenKind.Web ? L.T("LayoutOpenWeb") : L.T("LayoutOpenFile");
            _openHint.Text = kind == OpenKind.Web ? L.T("LayoutOpenWebHint") : kind == OpenKind.File ? L.T("LayoutOpenFileHint") : L.T("LayoutOpenFolderHint");
            _browse.Visible = kind != OpenKind.Web;
            _open.Text = w?.Open ?? "";
            if (_profileRow.Visible && _profile.Items.Count == 0) _profile.Items.AddRange(LayoutOpen.Profiles().ToArray<object>());
            _profile.Text = w?.Profile ?? "";
            _loading = false;
            _preview.Show(Current, _windows.SelectedIndex);
        }

        private void Browse()
        {
            if (Selected == null) return;
            if (LayoutOpen.KindOf(Selected.Target) == OpenKind.File)
                using (var dialog = new OpenFileDialog { Filter = L.T("FilterAll") + "|*.*" }) { if (dialog.ShowDialog(this) == DialogResult.OK) _open.Text = dialog.FileName; }
            else
                using (var dialog = new FolderBrowserDialog()) { if (dialog.ShowDialog(this) == DialogResult.OK) _open.Text = dialog.SelectedPath; }
        }

        private void ShowLayout()
        {
            WindowLayout l = Current;
            _loading = true;
            _right.Enabled = l != null;
            _name.Text = l?.Name ?? "";
            _key.SetShortcut(l?.Shortcut ?? default(Shortcut));
            _auto.Text = l == null ? "" : LayoutAutoForm.Describe(_config, l);
            _windows.Items.Clear();
            if (l != null) _windows.Items.AddRange(l.Windows.Select(w => (object)LineOf(w)).ToArray());
            if (_windows.Items.Count > 0) _windows.SelectedIndex = 0; // gleich zeigen, was sich einstellen lässt
            _loading = false;
            ShowWindow();
            int i = _list.SelectedIndex;
            _remove.Enabled = i >= 0; _up.Enabled = i > 0; _down.Enabled = i >= 0 && i < _layouts.Count - 1;
            _place.Enabled = l != null && ForDock.All(d => d.Target != Layouts.Prefix + l.Id);
        }

        private void AddLayout()
        {
            var layout = new WindowLayout { Name = L.T("LayoutNewName", _layouts.Count + 1) };
            Layouts.Capture(layout);
            if (layout.Windows.Count == 0) { Dialogs.Error(this, L.T("LayoutEmpty")); return; }
            _layouts.Add(layout);
            Fill(_layouts.Count - 1);
            _name.Focus();
            _name.SelectAll();
        }

        private void RemoveLayout()
        {
            if (Current == null) return;
            ForDock.RemoveAll(i => i.Target == Layouts.Prefix + Current.Id);
            int at = _list.SelectedIndex;
            _layouts.RemoveAt(at);
            Fill(at);
        }

        private void MoveBy(int step)
        {
            int from = _list.SelectedIndex, to = from + step;
            if (from < 0 || to < 0 || to >= _layouts.Count) return;
            WindowLayout l = _layouts[from];
            _layouts.RemoveAt(from);
            _layouts.Insert(to, l);
            Fill(to);
        }

        private void DropWindow()
        {
            int at = _windows.SelectedIndex;
            if (Current == null || at < 0) return;
            Current.Windows.RemoveAt(at);
            ShowLayout();
            if (_windows.Items.Count > 0) _windows.SelectedIndex = Math.Min(at, _windows.Items.Count - 1);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            if (DialogResult != DialogResult.OK) return;
            string problem = Check();
            if (problem != null) { Dialogs.Error(this, problem); e.Cancel = true; return; }
            foreach (WindowLayout l in _layouts) if (string.IsNullOrWhiteSpace(l.Name)) l.Name = L.T("LayoutsTitle"); else l.Name = l.Name.Trim();
            foreach (DockItem i in ForDock) i.Name = _layouts.Find(l => Layouts.Prefix + l.Id == i.Target)?.Name ?? i.Name;
            LocalState.Current.Layouts = _layouts;
            LocalState.Current.Save();
        }

        private string Check()
        {
            var taken = new List<KeyValuePair<Shortcut, string>>();
            var map = new ShortcutMap(_config.Settings.Shortcuts);
            foreach (DockAction a in ShortcutMap.Actions.Where(ShortcutMap.Global)) taken.Add(new KeyValuePair<Shortcut, string>(map[a], ShortcutMap.Name(a)));
            taken.Add(new KeyValuePair<Shortcut, string>(_config.MainShortcut, _config.MainName));
            foreach (DockPage p in _config.Pages) taken.Add(new KeyValuePair<Shortcut, string>(p.Shortcut, p.Name));
            foreach (WindowLayout l in _layouts)
            {
                Shortcut key = l.Shortcut;
                if (key.IsEmpty) continue;
                bool functionKey = key.Key >= Keys.F1 && key.Key <= Keys.F24;
                if (!key.HasModifier && !functionKey || (key.Keys & Keys.Modifiers) == Keys.Shift && !key.Win && key.TypesText) return L.T("HotkeyNeedsModifier");
                foreach (KeyValuePair<Shortcut, string> other in taken) if (other.Key.Equals(key)) return L.T("ShortcutTwice", key, other.Value, Title(l));
                taken.Add(new KeyValuePair<Shortcut, string>(key, Title(l)));
            }
            return null;
        }
    }
}
