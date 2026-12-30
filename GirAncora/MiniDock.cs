using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using System.Windows.Forms;

namespace GirAncora
{
    /// <summary>Kleiner Kreis am Bildschirmrand: drei bis fünf Symbole, immer zu sehen. Die Mitte öffnet das große Dock.</summary>
    internal sealed class MiniDock : Form
    {
        public const int Most = 5, Usual = 4;
        private const float Outer = 58, Ring = 38, Hub = 17, IconSize = 27; // bei 100 %

        private readonly DockConfig _config;
        private readonly DockGroup _docks;
        private readonly IconLoader _icons;
        private readonly Action _settings, _changed;
        private readonly Timer _watch = new Timer { Interval = 1000 };
        private readonly ToolTip _tips = new ToolTip { ShowAlways = true, InitialDelay = 350, ReshowDelay = 120 };
        private readonly ContextMenuStrip _menu = new ContextMenuStrip();
        private List<DockItem> _items = new List<DockItem>();
        private LayeredSurface _surface;
        private Rectangle _area;
        private string _drawn;
        private float _scale = 1;
        private int _hot = Nothing, _down = Nothing;
        private Point _from, _was;
        private bool _moving, _wasOpen;
        private const int Nothing = -2, Middle = -1;

        private static LocalState Local => LocalState.Current;
        public static bool Wanted => Local.Mini != EdgeMode.Off && Local.Mini != EdgeMode.Any;

        /// <summary>Neu eingeschaltet: Das große Dock soll Platz machen, sonst hätte das kleine keinen Sinn. Danach ist beides frei einstellbar.</summary>
        public static void Turn(Settings s, EdgeMode edge)
        {
            if (Local.Mini == EdgeMode.Off && edge != EdgeMode.Off && s.AlwaysOpen && s.Layer == DockLayer.Front && !Policy.Current.IsLocked("HideOnFocusLoss") && !Policy.Current.IsLocked("HideAfterLaunch")) s.AlwaysOpen = false;
            Local.Mini = edge;
            Local.Save();
        }

        /// <summary>null, wenn ausgeschaltet.</summary>
        public static MiniDock Create(DockConfig config, DockGroup docks, IconLoader icons, Action settings, Action changed)
        {
            if (!Wanted) return null;
            var mini = new MiniDock(config, docks, icons, settings, changed);
            mini.Refresh(true);
            mini.Show();
            return mini;
        }

        private MiniDock(DockConfig config, DockGroup docks, IconLoader icons, Action settings, Action changed)
        {
            _config = config; _docks = docks; _icons = icons; _settings = settings; _changed = changed;
            Text = L.T("MiniDock"); AccessibleName = L.T("MiniDock"); AccessibleRole = AccessibleRole.ToolBar;
            FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual; AutoScaleMode = AutoScaleMode.None;
            ThemedControls.Style(_menu);
            AllowDrop = true;
            _icons.Loaded += Redraw;
            _watch.Tick += (s, e) => Watch();
            _watch.Start();
        }

        protected override bool ShowWithoutActivation => true;
        protected override CreateParams CreateParams { get { CreateParams p = base.CreateParams; p.ExStyle |= Native.WS_EX_TOOLWINDOW | 0x80000 | 0x08000000; return p; } } // Ebene, nie aktiv
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == Native.WM_DPICHANGED) return; // Größe wird hier selbst berechnet
            if (m.Msg == 0x21) { m.Result = new IntPtr(3); return; } // klicken, ohne den Fokus zu nehmen
            base.WndProc(ref m);
        }

        // ------------------------------------------------------------------ Was gezeigt wird

        /// <summary>Angekreuzte Symbole aus allen Docks; ohne eigene Wahl die ersten vier des Standard-Docks.</summary>
        public static List<DockItem> ItemsOf(DockConfig config)
        {
            List<DockItem> chosen = config.Roots.SelectMany(r => r.Children).Where(i => i.Mini).Distinct().Take(Most).ToList();
            if (chosen.Count == 0) chosen = Candidates(config).Take(Usual).ToList();
            return chosen.Where(i => !GuestMode.Hides(i, true)).ToList();
        }

        private static IEnumerable<DockItem> Candidates(DockConfig config) { return config.RootOf(config.DefaultId).Children.Where(i => i.Kind != ItemKind.Gap); }

        /// <summary>false: Es sind schon fünf.</summary>
        public static bool Toggle(DockConfig config, DockItem item)
        {
            List<DockItem> all = config.Roots.SelectMany(r => r.Children).ToList();
            if (!all.Any(i => i.Mini)) foreach (DockItem i in Candidates(config).Take(Usual)) i.Mini = true; // die bisher von selbst gezeigten festhalten
            if (item.Mini) { item.Mini = false; return true; }
            if (all.Count(i => i.Mini) >= Most) return false;
            return item.Mini = true;
        }

        // ------------------------------------------------------------------ Lage und Bild

        private Screen Home => Monitors.Find(Local.MiniScreen) ?? Screen.PrimaryScreen;

        private void Watch()
        {
            if (_down != Nothing || _menu.Visible) return;
            if (!Wanted) { Visible = false; return; }
            Refresh(false);
            Count();
            IntPtr front = Native.GetForegroundWindow();
            bool covered = _config.Settings.HideInFullscreen && front != Handle && AppWindows.IsFullscreen(front, Home.Bounds);
            if (covered == Visible) Visible = !covered;
        }

        /// <summary>Design, Farben oder Gästemodus haben sich geändert.</summary>
        public void Renew() { if (!IsDisposed) Redraw(); }

        private void Redraw() { _drawn = null; if (Visible && _down == Nothing) Refresh(false); }

        private void Refresh(bool always)
        {
            Rectangle area = Home.WorkingArea;
            _items = ItemsOf(_config);
            string now = area + "|" + _config.Settings.TouchPercent + "|" + string.Join("|", _items.Select(i => i.Name + "\n" + i.Target + "\n" + i.IconPath + "\n" + i.Tint + "\n" + i.Children.Count));
            if (!always && now == _drawn) return;
            _area = area; _drawn = now;
            _scale = Native.ScaleAt(new Point(area.X + area.Width / 2, area.Y + area.Height / 2)) * Math.Max(100, Math.Min(250, _config.Settings.TouchPercent)) / 100f;
            int size = (int)(Outer * 2 * _scale) + 2;
            Size = new Size(size, size);
            if (_hot >= _items.Count) _hot = Nothing;
            Place();
            Draw();
        }

        private bool Upright => Local.Mini == EdgeMode.Left || Local.Mini == EdgeMode.Right;

        private void Place()
        {
            double at = double.IsNaN(Local.MiniAt) ? 0.5 : Math.Max(0, Math.Min(1, Local.MiniAt));
            int gap = (int)(4 * _scale), x = _area.X + gap + (int)((_area.Width - Width - 2 * gap) * at), y = _area.Y + gap + (int)((_area.Height - Height - 2 * gap) * at);
            Location = Local.Mini == EdgeMode.Left ? new Point(_area.Left + gap, y) : Local.Mini == EdgeMode.Right ? new Point(_area.Right - Width - gap, y)
                : Local.Mini == EdgeMode.Top ? new Point(x, _area.Top + gap) : new Point(x, _area.Bottom - Height - gap);
        }

        private PointF Spot(int i)
        {
            double a = -Math.PI / 2 + Math.PI * 2 * i / Math.Max(1, _items.Count);
            return new PointF((float)Math.Cos(a) * Ring * _scale, (float)Math.Sin(a) * Ring * _scale);
        }

        private void Draw()
        {
            if (!IsHandleCreated) CreateHandle();
            if (_surface == null || _surface.Size != Size) { _surface?.Dispose(); _surface = new LayeredSurface(Size); }
            Graphics g = _surface.Graphics;
            g.ResetTransform();
            g.Clear(Color.Transparent);
            g.TranslateTransform(Width / 2, Height / 2);
            _docks.Main.DrawMini(g, _items, Enumerable.Range(0, _items.Count).Select(Spot).ToArray(), Outer * _scale, Hub * _scale, IconSize * _scale, _scale, _hot, _items.Select(i => _unread.TryGetValue(i, out int n) ? n : 0).ToArray());
            _surface.Present(Handle, Location, 255);
        }

        // ------------------------------------------------------------------ Ungelesenes

        private Dictionary<DockItem, int> _unread = new Dictionary<DockItem, int>();
        private bool _counting;
        private DateTime _countAt;

        private void Count()
        {
            bool wanted = _config.Settings.BadgeUnread && !Quiet.Active && !Presenting.On;
            if (!wanted) { if (_unread.Count > 0) { _unread = new Dictionary<DockItem, int>(); Draw(); } return; }
            if (_counting || DateTime.UtcNow < _countAt || Native.IdleSeconds() > 300) return;
            _counting = true;
            Dictionary<DockItem, List<DockItem>> all = _items.ToDictionary(i => i, i => i.Kind == ItemKind.Group ? DockForm.AllItems(i).ToList() : new List<DockItem> { i });
            var thread = new System.Threading.Thread(() =>
            {
                var found = new Dictionary<DockItem, int>();
                try
                {
                    Dictionary<DockItem, RunInfo> running = AppWindows.CountWindows(all.Values.SelectMany(x => x).Distinct().ToList());
                    foreach (var one in all) { int n = one.Value.Sum(i => running.TryGetValue(i, out RunInfo r) ? r.Unread : 0); if (n > 0) found[one.Key] = n; }
                }
                catch (Exception ex) { System.Diagnostics.Debug.WriteLine(ex.Message); }
                try
                {
                    BeginInvoke(new Action(() =>
                    {
                        _counting = false; _countAt = DateTime.UtcNow.AddSeconds(3);
                        if (found.Count == _unread.Count && found.All(f => _unread.TryGetValue(f.Key, out int n) && n == f.Value)) return;
                        _unread = found;
                        if (Visible) Draw();
                    }));
                }
                catch (InvalidOperationException) { } // Fenster ist schon zu
            }) { IsBackground = true, Name = "Mini-Zahlen" };
            thread.SetApartmentState(System.Threading.ApartmentState.STA);
            thread.Start();
        }

        // ------------------------------------------------------------------ Dateien darauf ablegen

        private DateTime _overMiddle;

        protected override void OnDragEnter(DragEventArgs e) { _overMiddle = DateTime.MaxValue; OnDragOver(e); }

        protected override void OnDragOver(DragEventArgs e)
        {
            int hit = Hit(PointToClient(new Point(e.X, e.Y)));
            bool files = e.Data.GetDataPresent(DataFormats.FileDrop);
            SetHot(hit);
            e.Effect = hit >= 0 && files && Near.Takes(_items[hit]) ? (e.AllowedEffect & DragDropEffects.Copy) != 0 ? DragDropEffects.Copy : e.AllowedEffect & DragDropEffects.Link : DragDropEffects.None;
            if (hit != Middle) { _overMiddle = DateTime.MaxValue; return; }
            // Auf der Mitte kurz warten: Das große Dock geht auf und nimmt die Datei an.
            if (_overMiddle == DateTime.MaxValue) _overMiddle = DateTime.UtcNow.AddMilliseconds(600);
            else if (DateTime.UtcNow > _overMiddle) { _overMiddle = DateTime.UtcNow.AddMinutes(5); if (!Near.Visible) BeginInvoke(new Action(() => _docks.OpenAt(Center, Bounds))); }
        }

        protected override void OnDragLeave(EventArgs e) { base.OnDragLeave(e); SetHot(Nothing); }

        protected override void OnDragDrop(DragEventArgs e)
        {
            int hit = Hit(PointToClient(new Point(e.X, e.Y)));
            SetHot(Nothing);
            if (hit < 0 || hit >= _items.Count || !(e.Data.GetData(DataFormats.FileDrop) is string[] files) || files.Length == 0) return;
            DockItem to = _items[hit];
            DockForm near = Near;
            BeginInvoke(new Action(() => near.GiveFromMini(to, files))); // erst nach dem Drop, sonst wartet das Quellprogramm
        }

        /// <summary>Wo es gerade liegt; leer, wenn es keines gibt.</summary>
        public static Rectangle Area { get; private set; }

        /// <summary>Arbeitsfläche ohne den Streifen, in dem das Mini-Dock liegt. Sonst träfe ein zweiter Klick schon ein Symbol des großen Docks.</summary>
        public static new Rectangle Leave(Rectangle area, Rectangle mini)
        {
            if (mini.IsEmpty || !area.IntersectsWith(mini)) return area;
            switch (Local.Mini)
            {
                case EdgeMode.Left: return Rectangle.FromLTRB(Math.Min(area.Right - 1, mini.Right), area.Top, area.Right, area.Bottom);
                case EdgeMode.Right: return Rectangle.FromLTRB(area.Left, area.Top, Math.Max(area.Left + 1, mini.Left), area.Bottom);
                case EdgeMode.Top: return Rectangle.FromLTRB(area.Left, Math.Min(area.Bottom - 1, mini.Bottom), area.Right, area.Bottom);
                default: return Rectangle.FromLTRB(area.Left, area.Top, area.Right, Math.Max(area.Top + 1, mini.Top));
            }
        }

        protected override void OnMove(EventArgs e) { base.OnMove(e); Area = Bounds; }

        // ------------------------------------------------------------------ Maus und Finger

        private int Hit(Point p)
        {
            float x = p.X - Width / 2f, y = p.Y - Height / 2f, away = (float)Math.Sqrt(x * x + y * y);
            if (away > Outer * _scale) return Nothing;
            if (away <= Hub * _scale * 1.15f || _items.Count == 0) return Middle;
            int best = 0; float near = float.MaxValue;
            for (int i = 0; i < _items.Count; i++)
            {
                PointF s = Spot(i);
                float d = (s.X - x) * (s.X - x) + (s.Y - y) * (s.Y - y);
                if (d < near) { near = d; best = i; }
            }
            return near <= IconSize * IconSize * _scale * _scale * 0.6f ? best : Nothing;
        }

        private void SetHot(int hot)
        {
            if (hot == _hot) return;
            _hot = hot;
            _tips.SetToolTip(this, hot >= 0 ? _items[hot].Name : hot == Middle ? L.T("ShowDock") : null);
            Draw();
        }

        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); if (!Capture) SetHot(Nothing); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            int hit = Hit(e.Location);
            _down = hit == Nothing ? int.MaxValue : hit; // zwischen den Symbolen nur ziehen
            _from = Cursor.Position; _was = Location; _moving = false;
            _wasOpen = Near.Visible || (DateTime.UtcNow - Near.HiddenAt).TotalMilliseconds < 250; // das Drücken selbst zählt für das große Dock als Klick daneben
            Capture = true;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_down == Nothing) { SetHot(Hit(e.Location)); return; }
            Point p = Cursor.Position;
            int far = (int)((Touch.Finger ? 14 : 6) * _scale);
            if (!_moving && Math.Abs(p.X - _from.X) < far && Math.Abs(p.Y - _from.Y) < far) return;
            if (!_moving) { _moving = true; _tips.Hide(this); }
            Location = new Point(_was.X + p.X - _from.X, _was.Y + p.Y - _from.Y);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Right && _down == Nothing) { if (GuestMode.On) return; FillMenu(); SetHot(Nothing); _menu.Show(this, e.Location); return; }
            if (e.Button != MouseButtons.Left || _down == Nothing) return;
            int down = _down;
            _down = Nothing;
            Capture = false;
            if (_moving) { _moving = false; Snap(); return; }
            if (Hit(e.Location) == down) Run(down);
            if (Touch.Finger) SetHot(Nothing);
        }

        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);
            if (Capture || _down == Nothing) return; // etwa durch Strg+Alt+Entf unterbrochen
            _down = Nothing;
            if (_moving) { _moving = false; Snap(); }
        }

        /// <summary>Losgelassen: an den nächsten Rand des Monitors, auf dem es liegt.</summary>
        private void Snap()
        {
            var middle = new Point(Left + Width / 2, Top + Height / 2);
            Screen to = Screen.FromPoint(middle);
            Rectangle r = to.WorkingArea;
            var away = new[] { (Edge: EdgeMode.Left, By: middle.X - r.Left), (Edge: EdgeMode.Right, By: r.Right - middle.X), (Edge: EdgeMode.Top, By: middle.Y - r.Top), (Edge: EdgeMode.Bottom, By: r.Bottom - middle.Y) };
            Local.Mini = away.OrderBy(a => a.By).First().Edge;
            Local.MiniScreen = Monitors.KeyOf(to);
            int gap = (int)(4 * _scale);
            Local.MiniAt = Math.Max(0, Math.Min(1, Upright ? (Top - r.Top - gap) / (double)Math.Max(1, r.Height - Height - 2 * gap) : (Left - r.Left - gap) / (double)Math.Max(1, r.Width - Width - 2 * gap)));
            Local.Save();
            _hot = Nothing;
            Refresh(true);
        }

        private DockForm Near => _docks.All.FirstOrDefault(d => d.Home.Bounds.Contains(Center)) ?? _docks.Main;
        private Point Center => new Point(Left + Width / 2, Top + Height / 2);

        private void Run(int hit)
        {
            if (hit == Middle) { if (!_wasOpen || Near.Visible) _docks.OpenAt(Center, Bounds); _wasOpen = false; return; }
            if (hit < 0 || hit >= _items.Count) return;
            Near.RunFromMini(_items[hit], Center);
        }

        // ------------------------------------------------------------------ Menü

        private void FillMenu()
        {
            while (_menu.Items.Count > 0) _menu.Items[0].Dispose();
            ToolStripItem open = _menu.Items.Add(L.T("ShowDock"), null, (s, e) => _docks.OpenAt(Center, Bounds));
            open.Font = new Font(open.Font, FontStyle.Bold);
            if (!Policy.Current.IsOff(Policy.CustomItems))
            {
                var choose = new ToolStripMenuItem(L.T("MiniItems", Most));
                foreach (DockItem i in _config.Roots.SelectMany(r => r.Children).Where(c => c.Kind != ItemKind.Gap).Take(60))
                    choose.DropDownItems.Add(new ToolStripMenuItem(i.Name.Replace("&", "&&"), null, (s, e) => { if (Toggle(_config, i)) { _changed(); Redraw(); } else Quiet.Notice(L.T("MiniDock"), L.T("MiniFull", Most), null, true); }) { Checked = _items.Contains(i) });
                _menu.Items.Add(choose);
            }
            _menu.Items.Add(new ToolStripSeparator());
            _menu.Items.Add(L.T("SettingsMenu"), null, (s, e) => _settings());
            _menu.Items.Add(L.T("MiniHide"), null, (s, e) => { Local.Mini = EdgeMode.Off; Local.Save(); BeginInvoke(new Action(Close)); });
        }

        // ------------------------------------------------------------------ Vorlesen

        protected override AccessibleObject CreateAccessibilityInstance() { return new MiniAccessible(this); }

        private sealed class MiniAccessible : ControlAccessibleObject
        {
            private readonly MiniDock _mini;
            public MiniAccessible(MiniDock mini) : base(mini) { _mini = mini; }
            public override int GetChildCount() { return _mini._items.Count + 1; }
            public override AccessibleObject GetChild(int index) { return index < 0 || index > _mini._items.Count ? null : new Part(_mini, this, index - 1); }
        }

        private sealed class Part : AccessibleObject
        {
            private readonly MiniDock _mini; private readonly AccessibleObject _parent; private readonly int _index;
            public Part(MiniDock mini, AccessibleObject parent, int index) { _mini = mini; _parent = parent; _index = index; }
            private bool Gone => _index >= _mini._items.Count;
            public override AccessibleObject Parent => _parent;
            public override AccessibleRole Role => AccessibleRole.PushButton;
            public override string Name { get => _index < 0 ? L.T("ShowDock") : Gone ? "" : _mini._items[_index].Name; set { } }
            public override string DefaultAction => L.T("Open");
            public override void DoDefaultAction() { _mini.BeginInvoke(new Action(() => _mini.Run(_index))); }
            public override Rectangle Bounds
            {
                get
                {
                    PointF p = _index < 0 || Gone ? PointF.Empty : _mini.Spot(_index);
                    float r = (_index < 0 ? Hub : IconSize / 2) * _mini._scale;
                    return new Rectangle((int)(_mini.Center.X + p.X - r), (int)(_mini.Center.Y + p.Y - r), (int)(2 * r), (int)(2 * r));
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { Area = Rectangle.Empty; _icons.Loaded -= Redraw; _watch.Dispose(); _tips.Dispose(); _menu.Dispose(); _surface?.Dispose(); }
            base.Dispose(disposing);
        }
    }

    internal sealed partial class DockForm
    {
        private Point _comeOut;          // Mini-Dock, an dem ein Ring herauskommen soll
        private DateTime _comeOutUntil;
        private bool ComesOut => !Visible && DateTime.UtcNow < _comeOutUntil;

        /// <summary>Aus dem Mini-Dock gestartet. Gruppen und Ringe öffnen das große Dock an dieser Stelle, alles andere startet, ohne es zu zeigen.</summary>
        internal void RunFromMini(DockItem item, Point at)
        {
            if (DialogOpen) return;
            _comeOut = at; _comeOutUntil = DateTime.UtcNow.AddSeconds(8);
            Sounds.Play(Sounds.Kind.Click, Design);
            Activate(item);
        }

        internal void GiveFromMini(DockItem item, string[] files) { if (!DialogOpen) { _comeOutUntil = DateTime.MinValue; GiveFiles(item, files); } }

        /// <summary>Zeichnet das Mini-Dock im Design des Docks. hot: Symbol unter der Maus, -1 = Mitte.</summary>
        internal void DrawMini(Graphics g, IReadOnlyList<DockItem> items, PointF[] spots, float outer, float hub, float icon, float scale, int hot, int[] unread)
        {
            float scaleWas = _scale;
            DockLayout layoutWas = _layout;
            Palette dock = _colors;
            _scale = scale;
            _layout = _layout ?? new DockLayout(Math.Max(1, items.Count), S, scale);
            try
            {
                var rect = new RectangleF(-outer + 1, -outer + 1, outer * 2 - 2, outer * 2 - 2);
                float opacity = Math.Max(0.78f, Opacity100 / 100f); // so klein soll es nie verschwinden
                using (var back = new SolidBrush(Color.FromArgb((int)(opacity * 255), _colors.Back))) g.FillEllipse(back, rect);
                if (Design != DockDesign.Standard) { GraphicsState state = g.Save(); using (var disc = new GraphicsPath()) { disc.AddEllipse(-outer, -outer, outer * 2, outer * 2); g.SetClip(disc); Designs.Surface(g, Design, rect, _colors, opacity, scale); } g.Restore(state); }
                using (var rim = new Pen(Color.FromArgb(_colors.HighContrast ? 255 : 90, TextColor), Math.Max(1, scale))) g.DrawEllipse(rim, rect);

                _colors = Designs.HubColors(Design) ?? dock;
                using (var middle = new SolidBrush(hot == -1 ? _colors.Accent : HubColor(false))) g.FillEllipse(middle, -hub, -hub, hub * 2, hub * 2);
                if (hot != -1) Designs.Hub(g, Design, hub, _colors, scale, false);
                using (var dot = new SolidBrush(hot == -1 ? _colors.OnAccent : TextColor))
                    for (int i = 0; i < 8; i++) { double a = Math.PI * 2 * i / 8; float d = hub * 0.09f; g.FillEllipse(dot, (float)Math.Cos(a) * hub * 0.45f - d, (float)Math.Sin(a) * hub * 0.45f - d, d * 2, d * 2); }
                _colors = dock;
                for (int i = 0; i < items.Count; i++) DrawIcon(g, items[i], spots[i], i == hot ? icon * 1.18f : icon, true, 1);
                float content = _contentOpacity;
                _contentOpacity = 1;
                for (int i = 0; i < items.Count; i++)
                    if (unread[i] > 0) DrawBadge(g, new PointF(spots[i].X + icon * 0.42f, spots[i].Y - icon * 0.42f), unread[i] > 99 ? "99+" : unread[i].ToString(), 13 * scale, _colors.HighContrast ? _colors.Accent : Color.FromArgb(0xC4, 0x2B, 0x1C), _colors.HighContrast ? _colors.OnAccent : Color.White);
                _contentOpacity = content;
            }
            finally { _colors = dock; _scale = scaleWas; _layout = layoutWas; }
        }
    }
}
