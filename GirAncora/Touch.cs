using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace GirAncora
{
    /// <summary>Finger und Stift erkennen.</summary>
    internal static class Touch
    {
        /// <summary>Stammt die Nachricht, die gerade verarbeitet wird, von einem Finger? Windows markiert solche Mausnachrichten; Bit 7 trennt Finger und Stift.</summary>
        public static bool Finger { get { long info = (long)Native.GetMessageExtraInfo(); return (info & 0xFFFFFF00) == 0xFF515700 && (info & 0x80) != 0; } }

        public static bool HasScreen => (GetSystemMetrics(94) & 0xC0) == 0xC0 || GetSystemMetrics(95) > 0 && (GetSystemMetrics(94) & 0x80) != 0;

        /// <summary>Monitor, der sich mit dem Finger bedienen lässt; sonst der Hauptmonitor.</summary>
        public static Screen Screen
        {
            get
            {
                try
                {
                    uint count = 0;
                    if (GetPointerDevices(ref count, null) && count > 0)
                    {
                        var all = new POINTER_DEVICE_INFO[count];
                        if (GetPointerDevices(ref count, all))
                            foreach (POINTER_DEVICE_INFO d in all.Where(d => d.Type == 3 && d.Monitor != IntPtr.Zero)) return System.Windows.Forms.Screen.AllScreens.FirstOrDefault(s => Native.GetMonitor(s) == d.Monitor) ?? System.Windows.Forms.Screen.PrimaryScreen;
                    }
                }
                catch (EntryPointNotFoundException) { }
                return System.Windows.Forms.Screen.PrimaryScreen;
            }
        }

        /// <summary>Druck des Stifts, 0 bis 1; false = kein Stift.</summary>
        public static bool Pen(IntPtr wParam, out Point at, out float pressure, out bool eraser, out bool contact)
        {
            at = Point.Empty; pressure = 0.5f; eraser = contact = false;
            uint id = (uint)((long)wParam & 0xFFFF);
            if (!GetPointerType(id, out int type) || type != 3 || !GetPointerPenInfo(id, out POINTER_PEN_INFO info)) return false;
            at = new Point(info.Pointer.Pixel.X, info.Pointer.Pixel.Y);
            if ((info.Mask & 1) != 0) pressure = Math.Max(0.05f, info.Pressure / 1024f);
            eraser = (info.Flags & 6) != 0 || (info.Flags & 1) != 0; // umgedrehter Stift, Radierer oder Seitentaste
            contact = (info.Pointer.Flags & 4) != 0;
            return true;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct POINTER_DEVICE_INFO { public uint Orientation; public IntPtr Device; public int Type; public IntPtr Monitor; public uint StartingCursor; public ushort Contacts; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 520)] public string Name; }
        [StructLayout(LayoutKind.Sequential)]
        private struct POINTER_INFO
        {
            public int Type; public uint Id, Frame, Flags; public IntPtr Device, Target; public Native.POINT Pixel, Himetric, PixelRaw, HimetricRaw;
            public uint Time, History; public int Input; public uint Keys; public ulong Counter; public int Change;
        }
        [StructLayout(LayoutKind.Sequential)] private struct POINTER_PEN_INFO { public POINTER_INFO Pointer; public uint Flags, Mask, Pressure, Rotation; public int TiltX, TiltY; }
        [DllImport("user32.dll")] private static extern int GetSystemMetrics(int index);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern bool GetPointerDevices(ref uint count, [Out] POINTER_DEVICE_INFO[] devices);
        [DllImport("user32.dll")] private static extern bool GetPointerType(uint id, out int type);
        [DllImport("user32.dll")] private static extern bool GetPointerPenInfo(uint id, out POINTER_PEN_INFO info);
    }

    /// <summary>Schmaler Griff am Bildschirmrand: Tippen oder Hereinziehen öffnet das Dock an dieser Stelle, entlang des Rands lässt er sich verschieben.</summary>
    internal sealed class GripForm : Form
    {
        private readonly EdgeMode _edge;
        private readonly Action<Point> _open;
        private readonly Timer _watch = new Timer { Interval = 1000 };
        private LayeredSurface _surface;
        private Rectangle _screen;
        private float _scale = 1;
        private Point _down;
        private int _from;
        private bool _moving, _done, _hot;

        public static GripForm Create(Action<Point> open)
        {
            EdgeMode edge = LocalState.Current.Grip;
            if (edge == EdgeMode.Off || edge == EdgeMode.Any) return null;
            var grip = new GripForm(edge, open);
            grip.Arrange(true);
            grip.Show();
            return grip;
        }

        private GripForm(EdgeMode edge, Action<Point> open)
        {
            _edge = edge; _open = open;
            Text = L.T("Grip"); AccessibleName = L.T("Grip"); AccessibleRole = AccessibleRole.PushButton;
            FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual; AutoScaleMode = AutoScaleMode.None;
            _watch.Tick += (s, e) => Watch();
            _watch.Start();
        }

        private bool Upright => _edge == EdgeMode.Left || _edge == EdgeMode.Right;
        protected override bool ShowWithoutActivation => true;
        protected override CreateParams CreateParams { get { CreateParams p = base.CreateParams; p.ExStyle |= Native.WS_EX_TOOLWINDOW | 0x80000 | 0x08000000; return p; } } // Ebene, nie aktiv

        private void Watch()
        {
            if (Capture) return;
            Arrange(false);
            IntPtr front = Native.GetForegroundWindow();
            bool covered = front != Handle && AppWindows.IsFullscreen(front, _screen);
            if (covered == Visible) Visible = !covered;
        }

        private void Arrange(bool always)
        {
            Rectangle screen = Touch.Screen.Bounds;
            if (!always && screen == _screen) return;
            _screen = screen;
            _scale = Native.ScaleAt(new Point(screen.X + screen.Width / 2, screen.Y + screen.Height / 2));
            int thick = (int)(18 * _scale), length = (int)(132 * _scale);
            Size = Upright ? new Size(thick, length) : new Size(length, thick);
            Place(LocalState.Current.GripAt);
            Draw();
        }

        private void Place(double at)
        {
            at = Math.Max(0.06, Math.Min(0.94, at));
            int x = _screen.X + (int)(_screen.Width * at) - Width / 2, y = _screen.Y + (int)(_screen.Height * at) - Height / 2;
            Location = _edge == EdgeMode.Left ? new Point(_screen.Left, y) : _edge == EdgeMode.Right ? new Point(_screen.Right - Width, y) : _edge == EdgeMode.Top ? new Point(x, _screen.Top) : new Point(x, _screen.Bottom - Height);
        }

        private void Draw()
        {
            if (!IsHandleCreated) CreateHandle();
            if (_surface == null || _surface.Size != Size) { _surface?.Dispose(); _surface = new LayeredSurface(Size); }
            Graphics g = _surface.Graphics;
            g.ResetTransform();
            g.Clear(Color.FromArgb(1, 0, 0, 0)); // kaum sichtbar, nimmt aber Berührungen an
            float wide = (_hot ? 9 : 6) * _scale, away = 4 * _scale, length = 76 * _scale;
            RectangleF pill = Upright ? new RectangleF(_edge == EdgeMode.Left ? away : Width - away - wide, (Height - length) / 2, wide, length) : new RectangleF((Width - length) / 2, _edge == EdgeMode.Top ? away : Height - away - wide, length, wide);
            using (var path = new GraphicsPath())
            {
                float d = wide;
                path.AddArc(pill.X, pill.Y, d, d, 180, 90); path.AddArc(pill.Right - d, pill.Y, d, d, 270, 90); path.AddArc(pill.Right - d, pill.Bottom - d, d, d, 0, 90); path.AddArc(pill.X, pill.Bottom - d, d, d, 90, 90); path.CloseFigure();
                // Hell mit dunklem Rand: auf jedem Hintergrund zu sehen
                using (var rim = new Pen(Color.FromArgb(150, 0, 0, 0), 2.4f * _scale)) g.DrawPath(rim, path);
                using (var fill = new SolidBrush(Color.FromArgb(_hot ? 255 : 215, 255, 255, 255))) g.FillPath(fill, path);
            }
            _surface.Present(Handle, Location, 255);
        }

        private int Along(Point p) => Upright ? p.Y : p.X;
        private int Inward(Point p) => _edge == EdgeMode.Left ? p.X - _down.X : _edge == EdgeMode.Right ? _down.X - p.X : _edge == EdgeMode.Top ? p.Y - _down.Y : _down.Y - p.Y;

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hot = true; Draw(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); if (Capture) return; _hot = false; Draw(); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            _down = Cursor.Position; _from = Along(new Point(Left + Width / 2, Top + Height / 2)); _moving = _done = false;
            Capture = true;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (e.Button != MouseButtons.Left || !Capture || _done) return;
            Point p = Cursor.Position;
            if (!_moving && Inward(p) > 26 * _scale) { Open(); return; }
            int by = Along(p) - Along(_down);
            if (!_moving && Math.Abs(by) < 14 * _scale) return;
            _moving = true;
            Place((_from + by - (Upright ? _screen.Top : _screen.Left)) / (double)(Upright ? _screen.Height : _screen.Width));
            Draw();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left) return;
            Capture = false;
            if (_moving)
            {
                LocalState.Current.GripAt = Upright ? (Top + Height / 2.0 - _screen.Top) / _screen.Height : (Left + Width / 2.0 - _screen.Left) / _screen.Width;
                LocalState.Current.Save();
            }
            else if (!_done) Open();
            if (Touch.Finger || !Bounds.Contains(Cursor.Position)) { _hot = false; Draw(); }
        }

        private void Open()
        {
            _done = true;
            Capture = false;
            _open(new Point(_edge == EdgeMode.Left ? _screen.Left : _edge == EdgeMode.Right ? _screen.Right - 1 : Left + Width / 2, _edge == EdgeMode.Top ? _screen.Top : _edge == EdgeMode.Bottom ? _screen.Bottom - 1 : Top + Height / 2));
        }

        protected override AccessibleObject CreateAccessibilityInstance() { return new GripAccessible(this); }
        private sealed class GripAccessible : ControlAccessibleObject
        {
            private readonly GripForm _grip;
            public GripAccessible(GripForm grip) : base(grip) { _grip = grip; }
            public override string DefaultAction => L.T("Open");
            public override void DoDefaultAction() { _grip.BeginInvoke(new Action(_grip.Open)); }
        }

        protected override void Dispose(bool disposing) { if (disposing) { _watch.Dispose(); _surface?.Dispose(); } base.Dispose(disposing); }
    }

    // ---------------------------------------------------------------------- Zeichnen auf Notizzetteln

    /// <summary>Striche als kurzer Text: Punkte "x,y,stärke" in Zehnteln eines Bildpunkts bei 100 %, Striche mit Semikolon getrennt.</summary>
    internal static class Ink
    {
        public struct Dot { public float X, Y, W; }

        public static List<List<Dot>> Read(string text)
        {
            var strokes = new List<List<Dot>>();
            foreach (string s in (text ?? "").Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var stroke = new List<Dot>();
                foreach (string d in s.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    string[] n = d.Split(',');
                    if (n.Length == 3 && int.TryParse(n[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int x) && int.TryParse(n[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int y) && int.TryParse(n[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int w))
                        stroke.Add(new Dot { X = x / 10f, Y = y / 10f, W = Math.Max(2, Math.Min(120, w)) / 10f });
                }
                if (stroke.Count > 0) strokes.Add(stroke);
            }
            return strokes;
        }

        public static string Write(List<List<Dot>> strokes)
        {
            if (strokes.Count == 0) return null;
            var sb = new StringBuilder();
            foreach (List<Dot> s in strokes)
            {
                if (sb.Length > 0) sb.Append(';');
                for (int i = 0; i < s.Count; i++) { if (i > 0) sb.Append(' '); sb.Append((int)Math.Round(s[i].X * 10)).Append(',').Append((int)Math.Round(s[i].Y * 10)).Append(',').Append((int)Math.Round(s[i].W * 10)); }
            }
            return sb.ToString();
        }
    }

    /// <summary>Zeichenfläche eines Zettels. Der Stift drückt stärker oder schwächer, sein Radierer oder die rechte Maustaste löscht ganze Striche.</summary>
    internal sealed class InkPad : Control
    {
        private List<List<Ink.Dot>> _strokes = new List<List<Ink.Dot>>();
        private List<Ink.Dot> _now;
        public event Action Changed;

        public InkPad()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.Selectable, false);
            Cursor = Cursors.Cross;
            AccessibleName = L.T("NoteDraw"); AccessibleRole = AccessibleRole.Graphic;
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string Data { get => Ink.Write(_strokes); set { _strokes = Ink.Read(value); Invalidate(); } }
        public bool Empty => _strokes.Count == 0;
        public void Clear() { _strokes.Clear(); Invalidate(); Changed?.Invoke(); }

        private float Zoom => DeviceDpi / 96f;

        private void Add(PointF p, float pressure)
        {
            float z = Zoom;
            var dot = new Ink.Dot { X = Math.Max(0, Math.Min(Width, p.X)) / z, Y = Math.Max(0, Math.Min(Height, p.Y)) / z, W = 0.8f + pressure * 2.8f };
            if (_now == null) _strokes.Add(_now = new List<Ink.Dot>());
            else
            {
                Ink.Dot last = _now[_now.Count - 1];
                if (Math.Abs(last.X - dot.X) + Math.Abs(last.Y - dot.Y) < 0.9f) return;
                dot.W = last.W * 0.6f + dot.W * 0.4f;
            }
            _now.Add(dot);
            Invalidate();
        }

        private void End() { if (_now == null) return; _now = null; Changed?.Invoke(); }

        /// <summary>Liegt der Punkt höchstens 7 Bildpunkte neben der Strecke?</summary>
        private static bool Near(Ink.Dot a, Ink.Dot b, float x, float y)
        {
            float dx = b.X - a.X, dy = b.Y - a.Y, all = dx * dx + dy * dy, t = all == 0 ? 0 : Math.Max(0, Math.Min(1, ((x - a.X) * dx + (y - a.Y) * dy) / all));
            float ox = a.X + t * dx - x, oy = a.Y + t * dy - y;
            return ox * ox + oy * oy < 49;
        }

        private void Erase(PointF p)
        {
            float x = p.X / Zoom, y = p.Y / Zoom;
            if (_strokes.RemoveAll(s => Enumerable.Range(0, s.Count).Any(i => Near(s[Math.Max(0, i - 1)], s[i], x, y))) == 0) return;
            Invalidate(); Changed?.Invoke();
        }

        protected override void WndProc(ref Message m)
        {
            // Stiftnachrichten selbst behandeln: Nur sie kennen Druck und Radierer. Finger und Maus kommen danach als Mausnachricht.
            if ((m.Msg == 0x245 || m.Msg == 0x246 || m.Msg == 0x247) && Touch.Pen(m.WParam, out Point at, out float pressure, out bool eraser, out bool contact))
            {
                Point p = PointToClient(at);
                if (m.Msg == 0x247 || !contact) End(); else if (eraser) { End(); Erase(p); } else Add(p, pressure);
                m.Result = IntPtr.Zero;
                return;
            }
            base.WndProc(ref m);
        }

        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); if (e.Button == MouseButtons.Left) Add(e.Location, 0.45f); else if (e.Button == MouseButtons.Right) Erase(e.Location); }
        protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); if (e.Button == MouseButtons.Left && _now != null) Add(e.Location, 0.45f); else if (e.Button == MouseButtons.Right) Erase(e.Location); }
        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); End(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            using (var line = new Pen(Contrast.Mix(BackColor, Color.Black, 0.12f))) g.DrawLine(line, 0, 0, Width, 0);
            if (Empty) TextRenderer.DrawText(g, L.T("NoteDrawHint"), Font, ClientRectangle, Contrast.Mix(BackColor, Color.Black, 0.55f), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.ScaleTransform(Zoom, Zoom);
            using (var pen = new Pen(ForeColor) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                foreach (List<Ink.Dot> s in _strokes)
                {
                    if (s.Count == 1) { using (var dot = new SolidBrush(ForeColor)) g.FillEllipse(dot, s[0].X - s[0].W / 2, s[0].Y - s[0].W / 2, s[0].W, s[0].W); continue; }
                    for (int i = 1; i < s.Count; i++) { pen.Width = (s[i - 1].W + s[i].W) / 2; g.DrawLine(pen, s[i - 1].X, s[i - 1].Y, s[i].X, s[i].Y); }
                }
        }
    }
}
