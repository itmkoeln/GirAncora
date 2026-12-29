using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using static GirAncora.Gadgets;

namespace GirAncora
{
    /// <summary>Vorführen und Eingabe: Vorführmodus, Tasten zeigen, zeichnen, Scheinwerfer, Mauszeiger hervorheben, großer Countdown, Sonderzeichen, Schalter, Notfall-Knopf, Gästemodus.</summary>
    internal static class PresentTools
    {
        public const string Present = "Presenting", Keys = "ShowKeys", Sketch = "Sketch", Spot = "Spotlight", Halo = "PointerHalo", Big = "BigCountdown", Signs = "Signs", Switches = "Switches", Panic = "Panic", Guest = "GuestMode";
        private static Gadget New(string action, Func<string> name, int rgb, Action open, Action<GlyphInk, Pen, SolidBrush> draw) { return new Gadget { Action = action, Feature = Features.Present, Name = name, Rgb = rgb, Group = 7, Open = open, Draw = draw }; }
        private static void Pointer(GlyphInk g, SolidBrush brush, float dx, float dy) { g.FillPolygon(brush, new[] { P(dx, dy), P(dx, dy + 27), P(dx + 7, dy + 20), P(dx + 12, dy + 31), P(dx + 17, dy + 29), P(dx + 12, dy + 18), P(dx + 21, dy + 18) }); }

        internal static readonly Gadget[] Gadgets =
        {
            New(Present, () => L.T("Presenting"), 0x3F5FA8, Presenting.Toggle, (g, pen, brush) => { g.DrawRectangle(pen, -28, -24, 56, 36); g.DrawLine(pen, 0, 12, 0, 20); g.DrawLine(pen, -14, 27, 0, 18); g.DrawLine(pen, 14, 27, 0, 18); g.FillPolygon(brush, new[] { P(-7, -16), P(-7, 4), P(10, -6) }); }),
            New(Keys, () => L.T("ShowKeys"), 0x4A5568, KeysForm.Toggle, (g, pen, brush) => { g.DrawRectangle(pen, -26, -26, 24, 24); g.DrawRectangle(pen, 4, -26, 24, 24); g.DrawRectangle(pen, -26, 4, 54, 22); g.FillEllipse(brush, -18, -18, 8, 8); g.FillEllipse(brush, 12, -18, 8, 8); }),
            New(Sketch, () => L.T("Sketch"), 0xC44536, SketchForm.Start, (g, pen, brush) => { g.DrawLines(pen, new[] { P(-24, 24), P(-20, 8), P(14, -26), P(26, -14), P(-8, 20), P(-24, 24) }); g.DrawLine(pen, 6, -18, 18, -6); }),
            New(Spot, () => L.T("Spotlight"), 0xC2951B, () => PointerForm.Toggle(true), (g, pen, brush) => { g.DrawLines(pen, new[] { P(-8, -28), P(-24, 14), P(24, 14), P(8, -28), P(-8, -28) }); g.DrawEllipse(pen, -24, 8, 48, 16); }),
            New(Halo, () => L.T("PointerHalo"), 0xC47A1B, () => PointerForm.Toggle(false), (g, pen, brush) => { g.DrawEllipse(pen, -28, -28, 44, 44); Pointer(g, brush, -4, -5); }),
            New(Big, () => L.T("BigCountdown"), 0x8E3B46, () => MiniForm.Open<BigCountdownForm>(), (g, pen, brush) => { g.DrawRectangle(pen, -28, -22, 56, 44); g.DrawLine(pen, -14, -10, -14, 10); g.FillEllipse(brush, -4, -8, 6, 6); g.FillEllipse(brush, -4, 4, 6, 6); g.DrawLines(pen, new[] { P(8, -10), P(18, -10), P(18, 0), P(8, 0), P(8, 10), P(18, 10) }); }),
            new Gadget { Action = Signs, Feature = Features.Present, Name = () => L.T("Signs"), Rgb = 0x6B4FA0, Group = 7, Ring = SignList.Read, Setup = SignList.Setup,
                Draw = (g, pen, brush) => { g.DrawArc(pen, -20, -26, 40, 40, 130, 280); g.DrawLine(pen, -12, 10, -12, 22); g.DrawLine(pen, 12, 10, 12, 22); g.DrawLine(pen, -24, 22, -12, 22); g.DrawLine(pen, 12, 22, 24, 22); } },
            new Gadget { Action = Switches, Feature = Features.Present, Name = () => L.T("Switches"), Rgb = 0x3B7F8C, Group = 7, Ring = SwitchList.Read,
                Draw = (g, pen, brush) => { g.DrawArc(pen, -27, -24, 20, 20, 90, 180); g.DrawArc(pen, 7, -24, 20, 20, -90, 180); g.DrawLine(pen, -17, -24, 17, -24); g.DrawLine(pen, -17, -4, 17, -4); g.FillEllipse(brush, 9, -21, 14, 14); g.DrawArc(pen, -27, 4, 20, 20, 90, 180); g.DrawArc(pen, 7, 4, 20, 20, -90, 180); g.DrawLine(pen, -17, 4, 17, 4); g.DrawLine(pen, -17, 24, 17, 24); g.FillEllipse(brush, -23, 7, 14, 14); } },
            New(Panic, () => L.T("Panic"), 0xB02A2A, PanicButton.Press, (g, pen, brush) => { g.DrawEllipse(pen, -26, -26, 52, 52); g.DrawLine(pen, 0, -14, 0, 3); g.FillEllipse(brush, -4, 9, 8, 8); }),
            New(Guest, () => L.T("GuestMode"), 0x2F8F83, () => GuestRequested?.Invoke(), (g, pen, brush) => { g.DrawEllipse(pen, -20, -25, 18, 18); g.DrawArc(pen, -28, 0, 34, 44, 180, 180); g.DrawEllipse(pen, 7, -12, 14, 14); g.DrawArc(pen, 3, 8, 24, 30, 180, 180); })
        };
        /// <summary>Gesetzt von TrayApp, weil nur dort die Docks bekannt sind.</summary>
        public static Action GuestRequested;
    }

    /// <summary>Solange an, bleiben Termine, Aufgaben, Zettel und Hinweise verborgen. Endet mit GirAncora, spätestens nach acht Stunden.</summary>
    internal static class Presenting
    {
        private static DateTime _until;
        private static bool _hushed;
        public static event Action Changed;
        public static bool On => DateTime.UtcNow < _until;

        public static void Toggle()
        {
            _until = On ? DateTime.MinValue : DateTime.UtcNow.AddHours(8);
            NoteStore.Cover(On);
            // Wer ohnehin nicht gestört werden wollte, behält seine eigene Einstellung.
            if (On) { _hushed = !Quiet.Active; if (_hushed) Quiet.For(TimeSpan.FromHours(8)); } else if (_hushed) Quiet.Off();
            Changed?.Invoke(); Agenda.Refreshed();
            Helpers.Say(On ? L.T("PresentingOn") : L.T("PresentingOff"), 3);
        }
    }

    // ---------------------------------------------------------------------- Tasten zeigen

    /// <summary>
    /// Zeigt Tastenkombinationen groß am unteren Rand. Einfache Buchstaben und Ziffern erscheinen absichtlich nie:
    /// So kann beim Vorführen kein Kennwort auf dem Bildschirm landen. Nichts wird gespeichert.
    /// </summary>
    internal sealed class KeysForm : Form
    {
        private static KeysForm _open;
        private readonly Timer _tick = new Timer { Interval = 25 };
        private readonly HashSet<int> _down = new HashSet<int>();
        private string _text = "";
        private DateTime _until;

        public static bool IsShown => _open != null;
        public static void Toggle()
        {
            if (_open != null) { _open.Close(); return; }
            _open = new KeysForm();
            _open.FormClosed += (s, e) => { _open._tick.Dispose(); _open = null; };
            _open.Show();
            Helpers.Say(L.T("ShowKeysOn"), 4);
        }
        protected override bool ShowWithoutActivation => true;
        protected override CreateParams CreateParams { get { CreateParams p = base.CreateParams; p.ExStyle |= 0x80000 | 0x20 | 0x80 | 0x8 | 0x8000000; return p; } }

        private KeysForm()
        {
            Text = L.T("ShowKeys"); FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual; AutoScaleMode = AutoScaleMode.None;
            BackColor = Color.FromArgb(24, 26, 30); Opacity = 0; DoubleBuffered = true; Size = new Size(10, 10);
            _tick.Tick += (s, e) => Poll(); _tick.Start();
        }

        private static bool Down(int key) { return (Native.GetAsyncKeyState(key) & 0x8000) != 0; }
        private void Poll()
        {
            bool ctrl = Down(0x11), alt = Down(0x12), win = Down(0x5B) || Down(0x5C), shift = Down(0x10);
            for (int k = 8; k < 0xFF; k++)
            {
                if (k >= 0x10 && k <= 0x12 || k == 0x5B || k == 0x5C || k >= 0xA0 && k <= 0xA5 || k == 0xE7) continue;
                if (!Down(k)) { _down.Remove(k); continue; }
                if (!_down.Add(k)) continue;
                bool plain = k >= 0x30 && k <= 0x5A || k >= 0x60 && k <= 0x6F || k >= 0xBA && k <= 0xE2 || k == 0x20 || k == 0x08;
                if (plain && (!(ctrl || alt || win) || ctrl && alt)) continue; // AltGr schreibt Zeichen
                string name = new Shortcut((Keys)k).ToString();
                _text = (win ? "Win + " : "") + (ctrl ? L.T("KeyCtrl") + " + " : "") + (alt ? "Alt + " : "") + (shift ? L.T("KeyShift") + " + " : "") + name;
                _until = DateTime.UtcNow.AddSeconds(1.6);
                Place();
            }
            Opacity = Math.Clamp((_until - DateTime.UtcNow).TotalSeconds * 3, 0, .88);
        }

        private void Place()
        {
            Rectangle area = Screen.FromPoint(Cursor.Position).WorkingArea;
            float u = Native.ScaleAt(Cursor.Position);
            using (var font = new Font("Segoe UI", 34 * u, FontStyle.Bold, GraphicsUnit.Pixel))
            {
                Size need = TextRenderer.MeasureText(_text, font);
                Bounds = new Rectangle(area.Left + (area.Width - need.Width - (int)(48 * u)) / 2, area.Bottom - need.Height - (int)(90 * u), need.Width + (int)(48 * u), need.Height + (int)(24 * u));
            }
            Invalidate();
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            float u = Native.ScaleAt(Location);
            using (var font = new Font("Segoe UI", 34 * u, FontStyle.Bold, GraphicsUnit.Pixel)) TextRenderer.DrawText(e.Graphics, _text, font, ClientRectangle, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
    }

    // ---------------------------------------------------------------------- Zeichnen

    /// <summary>Zeichnen auf dem eingefrorenen Bildschirm. 1 bis 5 wählen Farben, + und - die Breite, Rücktaste nimmt den letzten Strich weg, Strg+C kopiert, Esc beendet.</summary>
    internal sealed class SketchForm : Form
    {
        private static bool _busy;
        private static readonly Color[] Colors = { Color.FromArgb(0xE5, 0x30, 0x30), Color.FromArgb(0xFF, 0xC8, 0x1E), Color.FromArgb(0x2E, 0xB8, 0x5C), Color.FromArgb(0x2B, 0x8C, 0xFF), Color.White };
        private sealed class Stroke { public Color Color; public float Width; public bool Arrow; public readonly List<Point> Points = new List<Point>(); }
        private readonly List<Stroke> _strokes = new List<Stroke>();
        private readonly Bitmap _screen;
        private Color _color = Colors[0];
        private float _width = 5;
        private bool _hint = true;

        public static void Start() { if (_busy) return; _busy = true; new SketchForm().Show(); }

        private SketchForm()
        {
            Rectangle area = Screen.FromPoint(Cursor.Position).Bounds;
            _screen = new Bitmap(area.Width, area.Height, PixelFormat.Format32bppRgb);
            using (Graphics g = Graphics.FromImage(_screen)) g.CopyFromScreen(area.Location, Point.Empty, area.Size);
            _width = 5 * Native.ScaleAt(Cursor.Position);
            Text = L.T("Sketch"); AccessibleName = L.T("SketchHint"); AutoScaleMode = AutoScaleMode.None; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual;
            Bounds = area; DoubleBuffered = true; KeyPreview = true; Cursor = Cursors.Cross;
            Shown += (s, e) => { Bounds = area; Native.ForceForeground(Handle); };
            FormClosed += (s, e) => { _busy = false; _screen.Dispose(); Dispose(); };
        }

        private void Draw(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            foreach (Stroke s in _strokes)
                using (var pen = new Pen(s.Color, s.Width) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                {
                    if (s.Arrow) { using (var cap = new AdjustableArrowCap(4, 5)) { pen.CustomEndCap = cap; g.DrawLine(pen, s.Points[0], s.Points[^1]); } }
                    else if (s.Points.Count > 1) g.DrawLines(pen, s.Points.ToArray());
                }
        }
        protected override void OnPaintBackground(PaintEventArgs e) { }
        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.DrawImage(_screen, e.ClipRectangle, e.ClipRectangle, GraphicsUnit.Pixel);
            Draw(e.Graphics);
            if (!_hint) return;
            float u = Native.ScaleAt(Location);
            using (var font = new Font("Segoe UI", 15 * u, FontStyle.Bold, GraphicsUnit.Pixel)) using (var back = new SolidBrush(Color.FromArgb(190, 20, 22, 26))) using (var f = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                var box = new RectangleF(Width * .15f, Height - 90 * u, Width * .7f, 56 * u);
                e.Graphics.FillRectangle(back, box); e.Graphics.DrawString(L.T("SketchHint"), font, Brushes.White, box, f);
            }
        }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) { Close(); return; }
            if (_hint) { _hint = false; Invalidate(); }
            var s = new Stroke { Color = _color, Width = _width, Arrow = (ModifierKeys & Keys.Shift) != 0 };
            s.Points.Add(e.Location); s.Points.Add(e.Location); _strokes.Add(s);
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (e.Button != MouseButtons.Left || _strokes.Count == 0) return;
            Stroke s = _strokes[^1]; Point last = s.Points[^1];
            if (s.Arrow) { s.Points[^1] = e.Location; Invalidate(); return; }
            s.Points.Add(e.Location);
            int m = (int)s.Width + 4;
            Invalidate(Rectangle.FromLTRB(Math.Min(last.X, e.X) - m, Math.Min(last.Y, e.Y) - m, Math.Max(last.X, e.X) + m, Math.Max(last.Y, e.Y) + m));
        }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape) Close();
            else if (e.KeyCode >= Keys.D1 && e.KeyCode <= Keys.D5) _color = Colors[e.KeyCode - Keys.D1];
            else if (e.KeyCode >= Keys.NumPad1 && e.KeyCode <= Keys.NumPad5) _color = Colors[e.KeyCode - Keys.NumPad1];
            else if (e.KeyCode == Keys.Add || e.KeyCode == Keys.Oemplus) _width = Math.Min(60, _width * 1.4f);
            else if (e.KeyCode == Keys.Subtract || e.KeyCode == Keys.OemMinus) _width = Math.Max(1.5f, _width / 1.4f);
            else if (e.KeyCode == Keys.Back && _strokes.Count > 0) { _strokes.RemoveAt(_strokes.Count - 1); Invalidate(); }
            else if (e.KeyCode == Keys.C && e.Control)
                using (var copy = new Bitmap(_screen)) { using (Graphics g = Graphics.FromImage(copy)) Draw(g); try { Clipboard.SetImage(copy); } catch (ExternalException) { return; } Close(); Helpers.Say(L.T("Copied"), 2); }
        }
    }

    // ---------------------------------------------------------------------- Scheinwerfer und Hof um den Mauszeiger

    /// <summary>Klicks gehen durch das Fenster hindurch; ein zweiter Klick auf das Symbol schaltet es wieder aus.</summary>
    internal sealed class PointerForm : Form
    {
        private static readonly PointerForm[] Showing = new PointerForm[2];
        private readonly Timer _tick = new Timer { Interval = 16 };
        private readonly bool _spot;
        private Point _last = new Point(int.MinValue, 0);
        private bool _pressed;
        private int _ticks;

        /// <summary>Eigene Überlagerung, kein Vollbildprogramm.</summary>
        public static bool Is(IntPtr window) { return Showing.Any(f => f != null && f.IsHandleCreated && f.Handle == window); }
        public static bool IsOn(bool spot) { return Showing[spot ? 0 : 1] != null; }
        public static void Toggle(bool spot)
        {
            int i = spot ? 0 : 1;
            if (Showing[i] != null) { Showing[i].Close(); return; }
            Showing[i] = new PointerForm(spot);
            Showing[i].FormClosed += (s, e) => { Showing[i]._tick.Dispose(); Showing[i] = null; };
            Showing[i].Show();
        }
        protected override bool ShowWithoutActivation => true;
        protected override CreateParams CreateParams { get { CreateParams p = base.CreateParams; p.ExStyle |= 0x80000 | 0x20 | 0x80 | 0x8 | 0x8000000; return p; } }

        private PointerForm(bool spot)
        {
            _spot = spot;
            Text = spot ? L.T("Spotlight") : L.T("PointerHalo"); AutoScaleMode = AutoScaleMode.None; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual;
            BackColor = spot ? Color.Black : Color.FromArgb(0xFF, 0xD2, 0x1E); Opacity = spot ? .72 : .45;
            Follow();
            _tick.Tick += (s, e) => Follow(); _tick.Start();
        }

        private void Follow()
        {
            Point m = Cursor.Position;
            bool pressed = MouseButtons != MouseButtons.None;
            if (++_ticks % 30 == 0) Native.KeepOnTop(Handle); // auch über das Dock
            if (m == _last && pressed == _pressed) return;
            _last = m;
            float u = Native.ScaleAt(m);
            if (_spot)
            {
                Rectangle area = Screen.FromPoint(m).Bounds;
                if (Bounds != area) Bounds = area;
                int r = (int)(140 * u);
                using (var path = new GraphicsPath { FillMode = FillMode.Alternate })
                {
                    path.AddRectangle(new Rectangle(Point.Empty, area.Size)); path.AddEllipse(m.X - area.X - r, m.Y - area.Y - r, r * 2, r * 2);
                    Region old = Region; Region = new Region(path); old?.Dispose();
                }
                return;
            }
            int d = (int)(66 * u);
            if (Width != d || pressed != _pressed)
            {
                Size = new Size(d, d); BackColor = pressed ? Color.FromArgb(0xE5, 0x48, 0x3B) : Color.FromArgb(0xFF, 0xD2, 0x1E);
                using (var path = new GraphicsPath()) { path.AddEllipse(0, 0, d, d); Region old = Region; Region = new Region(path); old?.Dispose(); }
            }
            _pressed = pressed;
            Location = new Point(m.X - d / 2, m.Y - d / 2);
        }
    }

    // ---------------------------------------------------------------------- Großer Countdown

    internal sealed class BigCountdownForm : MiniForm
    {
        public BigCountdownForm() : base(L.T("BigCountdown"))
        {
            var minutes = new NumericUpDown { Minimum = 1, Maximum = 240, Value = 10, Width = 70 }; var text = new TextBox { Width = 260, MaxLength = 60, PlaceholderText = L.T("BigCountdownText") };
            T.Controls.Add(Row(Dialogs.Caption(L.T("PowerIn")), minutes)); T.Controls.Add(text);
            T.Controls.Add(Btn(L.T("AlarmStart"), () => { Rectangle area = Screen.FromControl(this).Bounds; Close(); new CountdownScreen(area, TimeSpan.FromMinutes((double)minutes.Value), text.Text.Trim()).Show(); }));
            Finish();
        }
    }

    internal sealed class CountdownScreen : Form
    {
        private readonly DateTime _end;
        private readonly string _text;
        private readonly Timer _tick = new Timer { Interval = 200 };
        private string _shown = "";

        public CountdownScreen(Rectangle area, TimeSpan time, string text)
        {
            _end = DateTime.UtcNow + time; _text = text;
            Text = L.T("BigCountdown"); AutoScaleMode = AutoScaleMode.None; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual; Bounds = area; BackColor = Color.FromArgb(16, 18, 24); DoubleBuffered = true; KeyPreview = true;
            Shown += (s, e) => { Bounds = area; Native.ForceForeground(Handle); };
            KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Close(); };
            DoubleClick += (s, e) => Close();
            _tick.Tick += (s, e) => { string now = Now(); if (now != _shown) { _shown = now; Invalidate(); } };
            _tick.Start();
            FormClosed += (s, e) => { _tick.Dispose(); Dispose(); };
        }
        private string Now() { return Alarms.Format(_end - DateTime.UtcNow); }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
            TimeSpan left = _end - DateTime.UtcNow;
            Color ink = left <= TimeSpan.Zero ? Color.FromArgb(0xFF, 0x5A, 0x4A) : left < TimeSpan.FromMinutes(1) ? Color.FromArgb(0xFF, 0xC8, 0x3D) : Color.White;
            using (var big = new Font("Segoe UI", Math.Min(Height * .42f, Width * .2f), FontStyle.Bold, GraphicsUnit.Pixel)) using (var small = new Font("Segoe UI", Height * .05f, GraphicsUnit.Pixel)) using (var brush = new SolidBrush(ink)) using (var f = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                g.DrawString(Now(), big, brush, new RectangleF(0, 0, Width, Height * .92f), f);
                if (_text.Length > 0) g.DrawString(_text, small, Brushes.LightGray, new RectangleF(0, Height * .74f, Width, Height * .16f), f);
                g.DrawString("Esc", small, Brushes.DimGray, new RectangleF(0, Height * .9f, Width - Height * .03f, Height * .08f), new StringFormat { Alignment = StringAlignment.Far });
            }
        }
    }

    // ---------------------------------------------------------------------- Sonderzeichen, Schalter, Notfall

    internal static class SignList
    {
        private const string Standard = "– — „ “ ” ’ … • · × ÷ ± ≈ ≠ ≤ ≥ → ← ↑ ↓ ✓ € £ ¥ § ° ½ ¼ ² ³ µ Ω ∞ √ © ® ™";
        public static void Setup()
        {
            using (var form = new LinesForm(L.T("Signs"), L.T("SignsHint"), ToolBox.Read(PresentTools.Signs) ?? Standard))
                if (form.ShowDialog() == DialogResult.OK) ToolBox.Write(PresentTools.Signs, form.Value.Trim() == Standard ? null : form.Value.Replace("\r", "").Trim());
        }
        public static List<DockItem> Read() { return (ToolBox.Read(PresentTools.Signs) ?? Standard).Split(new[] { ' ', '\n' }, StringSplitOptions.RemoveEmptyEntries).Take(48).Select(c => new DockItem { Kind = ItemKind.Answer, Name = c, Data = new SearchAction { Glyph = PresentTools.Signs, Emoji = c, Run = _ => ToolBox.Copy(c) is string ? L.T("ColorCopied", c) : null } }).ToList(); }
    }

    /// <summary>Was sich mit einem Klick umlegen lässt, mit Zustand davor.</summary>
    internal static class SwitchList
    {
        [DllImport("kernel32.dll")] private static extern uint SetThreadExecutionState(uint flags);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr SendMessageTimeoutW(IntPtr hwnd, int msg, IntPtr w, string l, int flags, int timeout, out IntPtr result);
        private const string Theme = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
        private static bool _awake;
        private static bool _capsBefore = Control.IsKeyLocked(Keys.CapsLock);

        private static bool Dark { get { using (Microsoft.Win32.RegistryKey k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(Theme)) return k?.GetValue("AppsUseLightTheme") is int v && v == 0; } }

        public static List<DockItem> Read()
        {
            DockItem One(string name, bool on, Action flip) { return Entry((on ? "● " : "○ ") + name, PresentTools.Switches, _ => { Helpers.Ui.Send(x => flip(), null); return null; }, true); }
            var list = new List<DockItem>
            {
                One(L.T("SwitchDark"), Dark, FlipDark),
                One(L.T("SwitchAwake"), _awake, () => { _awake = !_awake; SetThreadExecutionState(_awake ? 0x80000003 : 0x80000000); }), // Bildschirm und PC bleiben wach, solange GirAncora läuft
                One(L.T("SwitchCaps"), ToolBox.Flag("Caps.Tell"), () => ToolBox.Write("Caps.Tell", ToolBox.Flag("Caps.Tell") ? null : "1")),
                One(L.T("Presenting"), Presenting.On, Presenting.Toggle),
                One(L.T("ShowKeys"), KeysForm.IsShown, KeysForm.Toggle),
                One(L.T("Spotlight"), PointerForm.IsOn(true), () => PointerForm.Toggle(true)),
                One(L.T("PointerHalo"), PointerForm.IsOn(false), () => PointerForm.Toggle(false))
            };
            void State(string text, string key) { list.Add(One(text, ToolBox.Flag(key), () => States.Flip(key))); }
            State(L.T("StateTravel"), "Travel"); State(L.T("StateSaveLow"), "SaveLow"); State(L.T("StateLiving"), "LivingRoom"); State(L.T("StateOffline"), "Offline.Tell");
            if (Quiet.Offered) list.Add(One(L.T("Quiet"), Quiet.Active, () => { if (Quiet.Active) Quiet.Off(); else Quiet.For(TimeSpan.FromHours(1)); }));
            return list;
        }

        private static void FlipDark()
        {
            int light = Dark ? 1 : 0;
            using (Microsoft.Win32.RegistryKey k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(Theme)) { k.SetValue("AppsUseLightTheme", light); k.SetValue("SystemUsesLightTheme", light); }
            SendMessageTimeoutW(new IntPtr(0xFFFF), 0x1A, IntPtr.Zero, "ImmersiveColorSet", 2, 500, out _);
        }

        /// <summary>Alle zwei Sekunden: Feststelltaste an oder aus?</summary>
        public static void Tick()
        {
            bool now = Control.IsKeyLocked(Keys.CapsLock);
            if (now == _capsBefore) return;
            _capsBefore = now;
            if (ToolBox.Flag("Caps.Tell") && Features.On(Features.Present)) Helpers.Say(now ? L.T("CapsOn") : L.T("CapsOff"), 2);
        }
    }

    /// <summary>Alles weg auf einen Klick: Fenster klein, Ton stumm, PC gesperrt.</summary>
    internal static class PanicButton
    {
        public static void Press()
        {
            foreach (AppWindow w in AppWindows.All()) Native.ShowWindowAsync(w.Handle, 6);
            NoteStore.Cover(true);
            SoundTools.Silence();
            Native.LockWorkStation();
        }
        /// <summary>Nach dem Entsperren sind die Zettel wieder da; Fenster und Ton holt der Benutzer selbst zurück.</summary>
        public static void Back() { if (!Presenting.On) NoteStore.Cover(false); }
    }
}
