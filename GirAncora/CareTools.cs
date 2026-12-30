using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using static GirAncora.Gadgets;
using Timer = System.Windows.Forms.Timer;

namespace GirAncora
{
    /// <summary>Uhr für Vorträge, große Uhr, Lautsprecher und Kamera testen, Augen schonen, Tastatur putzen.</summary>
    internal static class CareTools
    {
        public const string Talk = "TalkClock", Wall = "WallClock", Test = "DeviceTest", Eyes = "EyeCare", Clean = "CleanMode";
        internal static readonly Gadget[] Gadgets =
        {
            new Gadget { Action = Talk, Feature = Features.Present, Name = () => L.T("TalkClock"), Rgb = 0x2E6F8E, Group = 7, Open = () => MiniForm.Open<TalkForm>(), Live = () => TalkClock.Live,
                Draw = (g, pen, brush) => { g.DrawEllipse(pen, -26, -26, 34, 34); g.DrawLine(pen, -9, -19, -9, -9); g.DrawLine(pen, -9, -9, -1, -5); g.DrawLine(pen, -28, 18, 28, 18); g.DrawLine(pen, 12, 18, 12, 27); g.DrawLine(pen, -12, 18, -12, 27); g.DrawLines(pen, new[] { P(14, -8), P(27, -8), P(27, 9), P(6, 9) }); } },
            new Gadget { Action = Wall, Feature = Features.Tools, Name = () => L.T("WallClock"), Rgb = 0x39424E, Group = 0, Open = () => MiniForm.Open<WallClockForm>(),
                Draw = (g, pen, brush) => { g.DrawRectangle(pen, -28, -25, 56, 40); g.DrawEllipse(pen, -13, -18, 26, 26); g.DrawLine(pen, 0, -13, 0, -5); g.DrawLine(pen, 0, -5, 6, -2); g.DrawLine(pen, -12, 26, 12, 26); g.DrawLine(pen, 0, 15, 0, 26); } },
            new Gadget { Action = Test, Feature = Features.Tools, Name = () => L.T("DeviceTest"), Rgb = 0x4E6E3A, Group = 5, Open = () => MiniForm.Open<DeviceTestForm>(),
                Draw = (g, pen, brush) => { g.DrawPolygon(pen, new[] { P(-27, -8), P(-19, -8), P(-8, -19), P(-8, 11), P(-19, 0), P(-27, 0) }); g.DrawArc(pen, -12, -14, 18, 20, -60, 120); g.DrawRectangle(pen, -2, 10, 20, 16); g.FillPolygon(brush, new[] { P(19, 18), P(28, 11), P(28, 25) }); } },
            new Gadget { Action = Eyes, Feature = Features.Focus, Name = () => L.T("EyeCare"), Rgb = 0xA8642A, Group = 2, Open = () => MiniForm.Open<EyeForm>(), Live = () => NightLight.On ? L.T("NightOn") : null,
                Draw = (g, pen, brush) => { g.DrawBezier(pen, -28, 0, -14, -22, 14, -22, 28, 0); g.DrawBezier(pen, -28, 0, -14, 22, 14, 22, 28, 0); g.DrawEllipse(pen, -9, -9, 18, 18); g.FillEllipse(brush, -4, -4, 8, 8); } },
            new Gadget { Action = Clean, Feature = Features.Tools, Name = () => L.T("CleanMode"), Rgb = 0x2B8C9E, Group = 5, Open = () => MiniForm.Open<CleanForm>(),
                Draw = (g, pen, brush) => { g.DrawRectangle(pen, -28, 4, 56, 22); foreach (int x in new[] { -18, -6, 6, 18 }) g.FillRectangle(brush, x - 2, 12, 5, 5); g.DrawLine(pen, 22, -28, 2, -8); g.DrawLines(pen, new[] { P(8, -4), P(-4, -16), P(-18, -10), P(-6, 0), P(8, -4) }); } }
        };

        internal static Screen[] Screens => Screen.AllScreens.OrderBy(s => s.Bounds.X).ThenBy(s => s.Bounds.Y).ToArray();
        /// <summary>Auswahl eines Monitors; vorgewählt ist einer, auf dem gerade nicht gearbeitet wird.</summary>
        internal static ComboBox ScreenChoice(bool second)
        {
            Screen[] all = Screens; Screen here = Screen.FromPoint(Cursor.Position);
            var box = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 260, AccessibleName = L.T("MonitorPick") };
            box.Items.AddRange(all.Select(s => (object)Monitors.Describe(s)).ToArray());
            int other = Array.FindIndex(all, s => s.DeviceName != here.DeviceName);
            box.SelectedIndex = second && other >= 0 ? other : Math.Max(0, Array.FindIndex(all, s => s.DeviceName == here.DeviceName));
            return box;
        }
        internal static Screen Pick(ComboBox box) { Screen[] all = Screens; return all[Math.Clamp(box.SelectedIndex, 0, all.Length - 1)]; }
    }

    // ---------------------------------------------------------------------- Uhr für Vorträge

    /// <summary>Kleine Uhr am Rand mit der Restzeit; wird gelb und rot. In geteilten Bildschirmen und Aufnahmen ist sie ab Windows 10 2004 nicht zu sehen.</summary>
    internal sealed class TalkClock : Form
    {
        private static TalkClock _open;
        private readonly Timer _tick = new Timer { Interval = 200 };
        private readonly TimeSpan _length, _warn;
        private readonly System.Diagnostics.Stopwatch _watch = new System.Diagnostics.Stopwatch();
        private string _shown = ""; private Point? _grab; private bool _moved;

        public static bool Running => _open != null;
        public static string Live => _open == null ? null : _open.Text2();
        public static void Start(Screen screen, TimeSpan length, TimeSpan warn) { _open?.Close(); _open = new TalkClock(screen, length, warn); _open.FormClosed += (s, e) => _open = null; _open.Show(); }
        public static void Stop() { _open?.Close(); }

        protected override bool ShowWithoutActivation => true;
        protected override CreateParams CreateParams { get { CreateParams p = base.CreateParams; p.ExStyle |= 0x80 | 0x8 | 0x8000000; return p; } }

        private TalkClock(Screen screen, TimeSpan length, TimeSpan warn)
        {
            _length = length; _warn = warn; float k = DeviceDpi / 96f; Rectangle a = screen.WorkingArea;
            Text = L.T("TalkClock"); AutoScaleMode = AutoScaleMode.None; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; DoubleBuffered = true; Opacity = .92; BackColor = Color.FromArgb(20, 22, 28);
            StartPosition = FormStartPosition.Manual; Size = new Size((int)(210 * k), (int)(92 * k)); Location = new Point(a.Right - Width - (int)(24 * k), a.Top + (int)(24 * k)); Cursor = Cursors.Hand;
            AccessibleName = Text;
            var menu = new ContextMenuStrip();
            menu.Items.Add(L.T("TalkPause"), null, (s, e) => Toggle()); menu.Items.Add(L.T("TalkAgain"), null, (s, e) => { _watch.Restart(); Invalidate(); }); menu.Items.Add(L.T("Close"), null, (s, e) => Close());
            ContextMenuStrip = menu;
            Shown += (s, e) => { Native.SetWindowDisplayAffinity(Handle, 0x11); _watch.Start(); _tick.Start(); };
            _tick.Tick += (s, e) => { string now = Text2() + _watch.IsRunning; if (now != _shown) { _shown = now; Invalidate(); } };
            MouseDown += (s, e) => { if (e.Button == MouseButtons.Left) { _grab = e.Location; _moved = false; } };
            MouseMove += (s, e) => { if (_grab is Point g && e.Button == MouseButtons.Left && (_moved || Math.Abs(e.X - g.X) + Math.Abs(e.Y - g.Y) > 5)) { _moved = true; Location = new Point(Left + e.X - g.X, Top + e.Y - g.Y); } };
            MouseUp += (s, e) => { if (_grab != null && !_moved && e.Button == MouseButtons.Left) Toggle(); _grab = null; };
            FormClosed += (s, e) => { _tick.Dispose(); menu.Dispose(); Dispose(); };
        }
        private void Toggle() { if (_watch.IsRunning) _watch.Stop(); else _watch.Start(); Invalidate(); }
        private TimeSpan Left2 => _length - _watch.Elapsed;
        private string Text2()
        {
            TimeSpan t = Left2; bool over = t < TimeSpan.Zero; t = over ? t.Negate() : t + TimeSpan.FromSeconds(.999);
            return (over ? "+" : "") + (t.TotalHours >= 1 ? (int)t.TotalHours + ":" + t.Minutes.ToString("00") : t.Minutes.ToString()) + ":" + t.Seconds.ToString("00");
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
            TimeSpan t = Left2; Color ink = !_watch.IsRunning ? Color.Gray : t <= TimeSpan.Zero ? Color.FromArgb(255, 90, 74) : t <= _warn ? Color.FromArgb(255, 200, 61) : Color.White;
            using (var big = new Font(SystemFonts.MessageBoxFont.FontFamily, Height * .44f, FontStyle.Bold, GraphicsUnit.Pixel)) using (var small = new Font(SystemFonts.MessageBoxFont.FontFamily, Height * .15f, GraphicsUnit.Pixel)) using (var brush = new SolidBrush(ink)) using (var f = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                g.DrawString(Text2(), big, brush, new RectangleF(0, 0, Width, Height * .7f), f);
                g.DrawString(_watch.IsRunning ? DateTime.Now.ToString("t", L.Culture) : L.T("TalkPaused"), small, Brushes.Silver, new RectangleF(0, Height * .64f, Width, Height * .2f), f);
                float part = (float)Math.Clamp(_watch.Elapsed.TotalSeconds / _length.TotalSeconds, 0, 1);
                g.FillRectangle(Brushes.DimGray, 0, Height - 5, Width, 5); g.FillRectangle(brush, 0, Height - 5, Width * part, 5);
            }
        }
    }

    internal sealed class TalkForm : MiniForm
    {
        public TalkForm() : base(L.T("TalkClock"))
        {
            string[] was = (ToolBox.Read(CareTools.Talk) ?? "20|5").Split('|');
            decimal Of(int i, decimal other, decimal most) { return was.Length > i && decimal.TryParse(was[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out decimal n) ? Math.Clamp(n, i == 0 ? 1 : 0, most) : other; }
            var length = new NumericUpDown { Minimum = 1, Maximum = 600, Value = Of(0, 20, 600), Width = 80, AccessibleName = L.T("TalkLength") }; var warn = new NumericUpDown { Minimum = 0, Maximum = 120, Value = Of(1, 5, 120), Width = 80, AccessibleName = L.T("TalkWarn") };
            ComboBox screen = CareTools.ScreenChoice(false);
            T.Controls.Add(Row(Dialogs.Caption(L.T("TalkLength")), length)); T.Controls.Add(Row(Dialogs.Caption(L.T("TalkWarn")), warn));
            if (screen.Items.Count > 1) T.Controls.Add(screen);
            T.Controls.Add(Hint(L.T("TalkHint")));
            Button stop = Btn(L.T("ProbeStop"), () => { TalkClock.Stop(); Close(); }); stop.Visible = TalkClock.Running;
            T.Controls.Add(Row(Btn(L.T("AlarmStart"), () => { ToolBox.Write(CareTools.Talk, length.Value.ToString("0", CultureInfo.InvariantCulture) + "|" + warn.Value.ToString("0", CultureInfo.InvariantCulture)); Screen s = CareTools.Pick(screen); Close(); TalkClock.Start(s, TimeSpan.FromMinutes((double)length.Value), TimeSpan.FromMinutes((double)warn.Value)); }), stop));
            Finish();
        }
    }

    // ---------------------------------------------------------------------- Große Uhr

    internal sealed class WallClockForm : MiniForm
    {
        public WallClockForm() : base(L.T("WallClock"))
        {
            ComboBox screen = CareTools.ScreenChoice(true), kind = Combo(260, ToolBox.Read(CareTools.Wall) == "0" ? 0 : 1, L.T("WallHands"), L.T("WallDigits")); kind.AccessibleName = L.T("WallClock");
            T.Controls.Add(kind); if (screen.Items.Count > 1) T.Controls.Add(screen);
            T.Controls.Add(Hint(L.T("WallHint")));
            T.Controls.Add(Btn(L.T("AlarmStart"), () => { ToolBox.Write(CareTools.Wall, kind.SelectedIndex.ToString()); Screen s = CareTools.Pick(screen); bool digits = kind.SelectedIndex == 1; Close(); WallClockScreen.Show(s, digits); }));
            Finish();
        }
    }

    internal sealed class WallClockScreen : Form
    {
        private static readonly Dictionary<string, WallClockScreen> Open2 = new Dictionary<string, WallClockScreen>();
        private readonly Timer _tick = new Timer { Interval = 200 };
        private readonly bool _digits; private int _second = -1;

        public static void Show(Screen s, bool digits)
        {
            if (Open2.TryGetValue(s.DeviceName, out WallClockScreen old)) old.Close();
            var clock = new WallClockScreen(s.Bounds, digits); Open2[s.DeviceName] = clock; clock.FormClosed += (a, b) => { if (Open2.TryGetValue(s.DeviceName, out WallClockScreen now) && now == clock) Open2.Remove(s.DeviceName); };
            ((Form)clock).Show();
        }

        private WallClockScreen(Rectangle area, bool digits)
        {
            _digits = digits; Text = L.T("WallClock"); AutoScaleMode = AutoScaleMode.None; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; Bounds = area; BackColor = Color.Black; DoubleBuffered = true; KeyPreview = true;
            Shown += (s, e) => { Bounds = area; BeginInvoke(new Action(() => Native.ForceForeground(Handle))); };
            KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Close(); };
            DoubleClick += (s, e) => Close();
            _tick.Tick += (s, e) => { int now = DateTime.Now.Second; if (now != _second) { _second = now; Invalidate(); } }; _tick.Start();
            FormClosed += (s, e) => { _tick.Dispose(); Dispose(); };
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
            DateTime now = DateTime.Now; int minute = now.Hour * 60 + now.Minute;
            // Jede Minute ein paar Punkte weiter, damit sich auf OLED-Bildschirmen nichts einbrennt
            float unit = Math.Min(Width, Height), dx = (float)Math.Sin(minute * .7) * unit * .02f, dy = (float)Math.Cos(minute * .9) * unit * .015f;
            g.TranslateTransform(dx, dy);
            Color ink = Color.FromArgb(225, 228, 235), accent = Color.FromArgb(90, 190, 255);
            CalendarEvent next = Presenting.On ? null : Agenda.Next();
            string day = now.ToString("dddd, d. MMMM", L.Culture), more = next != null && next.Start.Date == now.Date ? next.Start.ToString("t", L.Culture) + "  " + next.Title : null;
            if (L.Culture.TwoLetterISOLanguageName != "de") day = now.ToString("D", L.Culture);
            using (var f = new StringFormat(StringFormatFlags.NoWrap) { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter }) using (var brush = new SolidBrush(ink)) using (var dim = new SolidBrush(Color.FromArgb(150, 155, 165)))
            using (var small = new Font(SystemFonts.MessageBoxFont.FontFamily, unit * .05f, GraphicsUnit.Pixel))
            {
                float bottom;
                if (_digits)
                {
                    string text = now.ToString("t", L.Culture); float size = unit * .5f;
                    using (var probe = new Font(SystemFonts.MessageBoxFont.FontFamily, 100, FontStyle.Bold, GraphicsUnit.Pixel)) size = Math.Min(size, Width * .8f / g.MeasureString(text, probe).Width * 100);
                    using (var big = new Font(SystemFonts.MessageBoxFont.FontFamily, size, FontStyle.Bold, GraphicsUnit.Pixel)) g.DrawString(text, big, brush, new RectangleF(0, Height * .08f, Width, Height * .6f), f);
                    g.FillRectangle(dim, Width * .2f, Height * .69f, Width * .6f, Math.Max(2, unit * .004f)); using (var a = new SolidBrush(accent)) g.FillRectangle(a, Width * .2f, Height * .69f, Width * .6f * (now.Second + 1) / 60f, Math.Max(2, unit * .004f));
                    bottom = Height * .73f;
                }
                else
                {
                    float r = unit * .36f, cx = Width / 2f, cy = Height * .43f;
                    PointF At(double turn, float far) { return new PointF(cx + (float)Math.Sin(turn * 2 * Math.PI) * far, cy - (float)Math.Cos(turn * 2 * Math.PI) * far); }
                    for (int i = 0; i < 60; i++) using (var pen = new Pen(i % 5 == 0 ? ink : Color.FromArgb(110, ink), i % 5 == 0 ? unit * .009f : unit * .003f)) g.DrawLine(pen, At(i / 60.0, r * (i % 5 == 0 ? .88f : .94f)), At(i / 60.0, r));
                    void Hand(double turn, float far, float width, Color c) { using (var pen = new Pen(c, width) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawLine(pen, At(turn + .5, r * .08f), At(turn, far)); }
                    Hand((now.Hour % 12 + now.Minute / 60.0) / 12, r * .55f, unit * .018f, ink); Hand((now.Minute + now.Second / 60.0) / 60, r * .82f, unit * .012f, ink); Hand(now.Second / 60.0, r * .86f, unit * .005f, accent);
                    using (var a = new SolidBrush(accent)) g.FillEllipse(a, cx - unit * .012f, cy - unit * .012f, unit * .024f, unit * .024f);
                    bottom = Height * .82f;
                }
                g.DrawString(day, small, brush, new RectangleF(0, bottom, Width, unit * .08f), f);
                if (more != null) g.DrawString(more, small, dim, new RectangleF(Width * .1f, bottom + unit * .075f, Width * .8f, unit * .08f), f);
            }
        }
    }

    // ---------------------------------------------------------------------- Lautsprecher und Kamera

    internal static class TestTone
    {
        /// <summary>Kurzer Ton in Stereo; side: -1 links, 0 beide, 1 rechts. Leise und ohne Knacken an den Rändern.</summary>
        internal static byte[] Wave(int side)
        {
            const int rate = 44100, count = rate * 9 / 10;
            var m = new MemoryStream(); var w = new BinaryWriter(m);
            w.Write("RIFF"u8); w.Write(36 + count * 4); w.Write("WAVEfmt "u8); w.Write(16); w.Write((short)1); w.Write((short)2); w.Write(rate); w.Write(rate * 4); w.Write((short)4); w.Write((short)16); w.Write("data"u8); w.Write(count * 4);
            for (int i = 0; i < count; i++)
            {
                double edge = Math.Min(1, Math.Min(i, count - i) / (rate * .04)), note = i < count / 2 ? 523.25 : 659.25;
                short v = (short)(Math.Sin(i * 2 * Math.PI * note / rate) * edge * 7000);
                w.Write(side <= 0 ? v : (short)0); w.Write(side >= 0 ? v : (short)0);
            }
            return m.ToArray();
        }
        [DllImport("winmm.dll", CharSet = CharSet.Unicode)] private static extern bool PlaySoundW(IntPtr sound, IntPtr module, int flags);
        private static IntPtr _last;
        /// <summary>Spielt über die Standardausgabe; false, wenn Windows nichts abspielen kann.</summary>
        public static bool Play(int side)
        {
            byte[] wave = Wave(side); IntPtr now = Marshal.AllocHGlobal(wave.Length); Marshal.Copy(wave, 0, now, wave.Length);
            bool good = PlaySoundW(now, IntPtr.Zero, 0x4 | 0x1 | 0x2); // aus dem Speicher, im Hintergrund, ohne Ersatzton; hält den vorigen an
            if (_last != IntPtr.Zero) Marshal.FreeHGlobal(_last);
            _last = now; return good;
        }
    }

    /// <summary>Bild einer Kamera über Media Foundation. Nichts wird gespeichert; mit dem Fenster geht die Kamera wieder aus.</summary>
    internal static unsafe class Webcam
    {
        [DllImport("mfplat.dll")] private static extern int MFStartup(int version, int flags);
        [DllImport("mfplat.dll")] private static extern int MFShutdown();
        [DllImport("mfplat.dll")] private static extern int MFCreateAttributes(out IntPtr attributes, int size);
        [DllImport("mfplat.dll")] private static extern int MFCreateMediaType(out IntPtr type);
        [DllImport("mf.dll")] private static extern int MFEnumDeviceSources(IntPtr attributes, out IntPtr devices, out int count);
        [DllImport("mfreadwrite.dll")] private static extern int MFCreateSourceReaderFromMediaSource(IntPtr source, IntPtr attributes, out IntPtr reader);
        private static readonly Guid SourceType = new Guid("c60ac5fe-252a-478f-a0ef-bc8fa5f7cad3"), VideoDevice = new Guid("8ac3587a-4ae7-42d8-99e0-0a6013eef90f"), FriendlyName = new Guid("60d0e559-52f8-4fa2-bbce-acdb34a8ec01"), MediaSource = new Guid("279a808d-aec7-40c8-9c6b-a6b492c78a66"),
            Convert = new Guid("fb394f3d-ccf1-42ee-bbb3-f9b845d5681d"), MajorType = new Guid("48eba18e-f8c9-4687-bf11-0a74c9f96a8f"), SubType = new Guid("f7e34c9a-42e8-4714-b74b-cb29d72c35e5"), FrameSize = new Guid("1652c33d-d6b2-4012-b834-72030849a37d"), Stride = new Guid("644b4e48-1e02-4516-b0eb-c01ca9d49ac6"),
            Video = new Guid("73646976-0000-0010-8000-00aa00389b71"), Rgb32 = new Guid("00000016-0000-0010-8000-00aa00389b71");
        private const uint First = 0xFFFFFFFC;

        private static void* Slot(IntPtr com, int n) { return (*(void***)com)[n]; }
        private static void Free(ref IntPtr com) { if (com != IntPtr.Zero) Marshal.Release(com); com = IntPtr.Zero; }
        private static void Good(int hr) { if (hr < 0) throw Marshal.GetExceptionForHR(hr) ?? new COMException(null, hr); }
        private static void SetGuid(IntPtr a, Guid key, Guid value) { Good(((delegate* unmanaged<IntPtr, Guid*, Guid*, int>)Slot(a, 24))(a, &key, &value)); }

        private static IntPtr[] Find()
        {
            IntPtr a = IntPtr.Zero;
            try
            {
                Good(MFCreateAttributes(out a, 1)); SetGuid(a, SourceType, VideoDevice);
                Good(MFEnumDeviceSources(a, out IntPtr list, out int count));
                var all = new IntPtr[count]; if (count > 0) Marshal.Copy(list, all, 0, count);
                Marshal.FreeCoTaskMem(list); return all;
            }
            finally { Free(ref a); }
        }

        public static List<string> Names()
        {
            var names = new List<string>();
            if (MFStartup(0x20070, 0) < 0) return names;
            try
            {
                IntPtr[] all = Find();
                for (int i = 0; i < all.Length; i++)
                {
                    Guid key = FriendlyName; char* text = null; int length;
                    names.Add(((delegate* unmanaged<IntPtr, Guid*, char**, int*, int>)Slot(all[i], 13))(all[i], &key, &text, &length) >= 0 ? new string(text) : L.T("TestCamera"));
                    if (text != null) Marshal.FreeCoTaskMem((IntPtr)text);
                    Free(ref all[i]);
                }
            }
            catch (COMException ex) { System.Diagnostics.Debug.WriteLine(ex.Message); }
            finally { MFShutdown(); }
            return names;
        }

        /// <summary>Läuft im eigenen Thread, bis stop gesetzt ist; frame bekommt jedes Bild und gibt es wieder frei.</summary>
        public static void Run(int index, CancellationToken stop, Action<Bitmap> frame, Action<string> failed)
        {
            IntPtr source = IntPtr.Zero, reader = IntPtr.Zero, options = IntPtr.Zero, type = IntPtr.Zero; IntPtr[] all = Array.Empty<IntPtr>(); bool started = false;
            try
            {
                Good(MFStartup(0x20070, 0)); started = true;
                all = Find(); if (index >= all.Length) throw new InvalidOperationException(L.T("TestNoCamera"));
                Guid wanted = MediaSource; Good(((delegate* unmanaged<IntPtr, Guid*, IntPtr*, int>)Slot(all[index], 33))(all[index], &wanted, &source));
                Good(MFCreateAttributes(out options, 1)); Guid convert = Convert; Good(((delegate* unmanaged<IntPtr, Guid*, uint, int>)Slot(options, 21))(options, &convert, 1));
                Good(MFCreateSourceReaderFromMediaSource(source, options, out reader));
                Good(MFCreateMediaType(out type)); SetGuid(type, MajorType, Video); SetGuid(type, SubType, Rgb32);
                Good(((delegate* unmanaged<IntPtr, uint, uint*, IntPtr, int>)Slot(reader, 7))(reader, First, null, type));
                int width = 0, height = 0, stride = 0;
                void Shape()
                {
                    IntPtr now = IntPtr.Zero;
                    try
                    {
                        Good(((delegate* unmanaged<IntPtr, uint, IntPtr*, int>)Slot(reader, 6))(reader, First, &now));
                        Guid size = FrameSize, step = Stride; ulong both; uint raw;
                        Good(((delegate* unmanaged<IntPtr, Guid*, ulong*, int>)Slot(now, 8))(now, &size, &both)); width = (int)(both >> 32); height = (int)(both & 0xFFFFFFFF);
                        stride = ((delegate* unmanaged<IntPtr, Guid*, uint*, int>)Slot(now, 7))(now, &step, &raw) >= 0 ? (int)raw : width * 4; // negativ: Zeilen von unten nach oben
                    }
                    finally { Free(ref now); }
                }
                Shape();
                while (!stop.IsCancellationRequested)
                {
                    uint actual, flags; long time; IntPtr sample = IntPtr.Zero, buffer = IntPtr.Zero;
                    Good(((delegate* unmanaged<IntPtr, uint, uint, uint*, uint*, long*, IntPtr*, int>)Slot(reader, 9))(reader, First, 0, &actual, &flags, &time, &sample));
                    try
                    {
                        if ((flags & 3) != 0) throw new InvalidOperationException(L.T("TestCameraGone")); // Fehler oder Ende
                        if ((flags & 0x30) != 0) Shape();
                        if (sample == IntPtr.Zero) continue;
                        Good(((delegate* unmanaged<IntPtr, IntPtr*, int>)Slot(sample, 41))(sample, &buffer));
                        byte* data; int most, length; Good(((delegate* unmanaged<IntPtr, byte**, int*, int*, int>)Slot(buffer, 3))(buffer, &data, &most, &length));
                        try
                        {
                            int row = Math.Abs(stride);
                            if (width <= 0 || height <= 0 || width > 8192 || height > 8192 || row < width * 4 || (long)row * height > length) continue;
                            var picture = new Bitmap(width, height, PixelFormat.Format32bppRgb);
                            BitmapData to = picture.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.WriteOnly, PixelFormat.Format32bppRgb);
                            for (int y = 0; y < height; y++) Buffer.MemoryCopy(data + (long)row * (stride < 0 ? height - 1 - y : y), (byte*)to.Scan0 + (long)to.Stride * y, width * 4, width * 4);
                            picture.UnlockBits(to); frame(picture);
                        }
                        finally { ((delegate* unmanaged<IntPtr, int>)Slot(buffer, 4))(buffer); }
                    }
                    finally { Free(ref buffer); Free(ref sample); }
                }
            }
            catch (Exception ex) when (ex is COMException || ex is InvalidOperationException || ex is UnauthorizedAccessException || ex is ArgumentException || ex is DllNotFoundException || ex is EntryPointNotFoundException || ex is NotImplementedException || ex is OutOfMemoryException || ex is FileNotFoundException)
            { failed(ex is UnauthorizedAccessException ? L.T("TestCameraDenied") : ex.Message); }
            finally
            {
                Free(ref reader); Free(ref type); Free(ref options);
                if (source != IntPtr.Zero) ((delegate* unmanaged<IntPtr, int>)Slot(source, 12))(source); // Kamera ausschalten
                Free(ref source); for (int i = 0; i < all.Length; i++) Free(ref all[i]);
                if (started) MFShutdown();
            }
        }
    }

    internal sealed class DeviceTestForm : MiniForm
    {
        private readonly Canvas _view; private readonly Label _state = Hint(" ", 480);
        private readonly ComboBox _camera; private Button _go;
        private CancellationTokenSource _stop; private Bitmap _picture; private int _waiting, _frames; private DateTime _since;

        public DeviceTestForm() : base(L.T("DeviceTest"))
        {
            string device = SoundTools.Devices().Find(d => d.Default)?.Name;
            T.Controls.Add(Dialogs.Heading(L.T("TestSpeakers"))); T.Controls.Add(Hint(device ?? L.T("TestNoSpeakers"), 480));
            void Play(int side) { if (!TestTone.Play(side)) _state.Text = L.T("TestNoSpeakers"); }
            T.Controls.Add(Row(Btn(L.T("TestLeft"), () => Play(-1)), Btn(L.T("TestBoth"), () => Play(0)), Btn(L.T("TestRight"), () => Play(1))));
            T.Controls.Add(Dialogs.Heading(L.T("TestCamera")));
            string[] names; try { names = Webcam.Names().ToArray(); } catch (Exception ex) when (ex is DllNotFoundException || ex is EntryPointNotFoundException) { names = Array.Empty<string>(); }
            _camera = Combo(330, names.Length > 0 ? 0 : -1, names); _camera.AccessibleName = L.T("TestCamera");
            _go = Btn(L.T("TestShow"), () => { if (_stop == null) Begin(); else End(); }); _go.Enabled = _camera.Enabled = names.Length > 0;
            T.Controls.Add(Row(_camera, _go));
            _view = new Canvas(480, 270, L.T("TestCamera"), Draw); T.Controls.Add(_view); T.Controls.Add(_state);
            T.Controls.Add(Hint(L.T("TestHint"), 480));
            if (names.Length == 0) _state.Text = L.T("TestNoCamera");
            Finish();
            _camera.SelectedIndexChanged += (s, e) => { if (_stop != null) { End(); Begin(); } };
            FormClosed += (s, e) => { End(); _picture?.Dispose(); };
        }

        private void Begin()
        {
            var stop = _stop = new CancellationTokenSource(); int index = _camera.SelectedIndex; _frames = 0; _since = DateTime.UtcNow; _go.Text = L.T("ProbeStop"); _state.Text = L.T("NewsLoading");
            new Thread(() => Webcam.Run(index, stop.Token, p =>
            {
                // Hängt die Oberfläche, fallen Bilder weg, statt sich zu stauen
                if (Interlocked.Exchange(ref _waiting, 1) == 1) { p.Dispose(); return; }
                try { BeginInvoke(new Action(() => { _waiting = 0; if (_stop != stop) { p.Dispose(); return; } _picture?.Dispose(); _picture = p; _frames++; double t = (DateTime.UtcNow - _since).TotalSeconds; if (_frames % 10 == 1) _state.Text = p.Width + " × " + p.Height + (t > 1 ? "  ·  " + (_frames / t).ToString("0", L.Culture) + " fps" : ""); _view.Invalidate(); })); }
                catch (InvalidOperationException) { _waiting = 0; p.Dispose(); } // Fenster gerade geschlossen
            }, text => { try { BeginInvoke(new Action(() => { if (_stop == stop) { End(); _state.Text = text; } })); } catch (InvalidOperationException) { } })) { IsBackground = true, Name = "Kamera" }.Start();
        }
        private void End() { _stop?.Cancel(); _stop = null; if (IsDisposed || Disposing) return; _go.Text = L.T("TestShow"); _picture?.Dispose(); _picture = null; _view.Invalidate(); }

        private void Draw(Graphics g, Size size)
        {
            g.Clear(Color.Black); if (_picture == null) return;
            float k = Math.Min(size.Width / (float)_picture.Width, size.Height / (float)_picture.Height), w = _picture.Width * k, h = _picture.Height * k;
            g.InterpolationMode = InterpolationMode.Bilinear; g.DrawImage(_picture, (size.Width - w) / 2, (size.Height - h) / 2, w, h);
        }
    }

    // ---------------------------------------------------------------------- Augen schonen

    /// <summary>Wärmere Farben für den ganzen Bildschirm über die Lupen-Schnittstelle von Windows. Endet GirAncora, ist alles sofort wieder wie vorher.</summary>
    internal static class NightLight
    {
        [StructLayout(LayoutKind.Sequential)] private unsafe struct Matrix { public fixed float Values[25]; }
        [DllImport("Magnification.dll")] private static extern bool MagInitialize();
        [DllImport("Magnification.dll")] private static extern bool MagSetFullscreenColorEffect(ref Matrix effect);
        private const string Key = "NightLight"; // Art (0 aus, 1 an, 2 Sonne, 3 Uhrzeiten)|Stärke|von|bis
        private static readonly Timer Step = new Timer { Interval = 50 };
        private static float _now; private static bool _ready, _failed;

        static NightLight() { Step.Tick += (s, e) => Glide(); }

        public static int Mode { get; private set; }
        public static int Strength { get; private set; } = 50;
        public static TimeSpan From { get; private set; } = TimeSpan.FromHours(20);
        public static TimeSpan To { get; private set; } = TimeSpan.FromHours(7);
        public static bool Failed => _failed;
        public static bool On => Wanted > 0;
        private static float Wanted => Features.On(Features.Focus) && !_failed && Due() ? Strength / 100f : 0;

        public static void Load()
        {
            string[] p = (ToolBox.Read(Key) ?? "").Split('|'); if (p.Length != 4) { Check(); return; }
            int N(int i, int least, int most, int other) { return int.TryParse(p[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out int n) ? Math.Clamp(n, least, most) : other; }
            Mode = N(0, 0, 3, 0); Strength = N(1, 10, 100, 50); From = TimeSpan.FromMinutes(N(2, 0, 1439, 1200)); To = TimeSpan.FromMinutes(N(3, 0, 1439, 420)); Check();
        }
        public static void Set(int mode, int strength, TimeSpan from, TimeSpan to)
        {
            Mode = mode; Strength = Math.Clamp(strength, 10, 100); From = from; To = to; _failed = false;
            ToolBox.Write(Key, string.Join("|", new[] { Mode, Strength, (int)From.TotalMinutes, (int)To.TotalMinutes }.Select(n => n.ToString(CultureInfo.InvariantCulture)))); Check();
        }
        internal static bool Within(TimeSpan now, TimeSpan from, TimeSpan to) { return from <= to ? now >= from && now < to : now >= from || now < to; }
        private static bool Due()
        {
            if (Mode == 1) return true; if (Mode == 0) return false;
            if (Mode == 2 && LocalState.Current.Place is WeatherPlace p && Weather.Sun(DateTime.Today, p.Lat, p.Lon) is (DateTime rise, DateTime set)) return DateTime.Now < rise || DateTime.Now >= set;
            return Within(DateTime.Now.TimeOfDay, From, To);
        }
        /// <summary>Alle zwei Sekunden und nach jeder Änderung.</summary>
        public static void Check() { if (Math.Abs(_now - Wanted) > .001f) Step.Start(); }

        private static unsafe void Glide()
        {
            float to = Wanted; _now = _now < to ? Math.Min(to, _now + .03f) : Math.Max(to, _now - .03f);
            try
            {
                if (!_ready) _ready = MagInitialize();
                var m = new Matrix(); (float r, float g, float b) = Tint(_now); m.Values[0] = r; m.Values[6] = g; m.Values[12] = b; m.Values[18] = 1; m.Values[24] = 1;
                if (!_ready || !MagSetFullscreenColorEffect(ref m)) { _failed = true; _now = 0; Step.Stop(); return; }
            }
            catch (Exception ex) when (ex is DllNotFoundException || ex is EntryPointNotFoundException) { _failed = true; _now = 0; Step.Stop(); return; }
            if (_now == to) Step.Stop();
        }
        /// <summary>0 unverändert, 1 kräftiges Kerzenlicht.</summary>
        internal static (float, float, float) Tint(float strength) { return (1, 1 - .34f * strength, 1 - .72f * strength); }
    }

    /// <summary>Alle 20 Minuten 20 Sekunden in die Ferne schauen. Schweigt bei Pausen, Vollbild und "Nicht stören".</summary>
    internal sealed class EyeBreak : Form
    {
        private const string Key = "EyeBreak"; private static DateTime _since = DateTime.UtcNow; private static EyeBreak _open;
        public static bool Wanted { get => ToolBox.Flag(Key); set { ToolBox.Write(Key, value ? "1" : null); _since = DateTime.UtcNow; } }
        public static void Check()
        {
            if (!Features.On(Features.Focus) || !Wanted || Native.IdleSeconds() > 120) { _since = DateTime.UtcNow; return; }
            if (_open != null || DateTime.UtcNow - _since < TimeSpan.FromMinutes(20) || Quiet.Active || ScreenDimmer.Full) return;
            Begin();
        }
        public static void Begin() { if (_open != null) return; _open = new EyeBreak(); _open.FormClosed += (s, e) => { _open = null; _since = DateTime.UtcNow; }; _open.Show(); }

        private readonly Timer _tick = new Timer { Interval = 100 }; private readonly DateTime _end = DateTime.UtcNow.AddSeconds(20);
        protected override bool ShowWithoutActivation => true;
        protected override CreateParams CreateParams { get { CreateParams p = base.CreateParams; p.ExStyle |= 0x80 | 0x8 | 0x8000000; return p; } }

        private EyeBreak()
        {
            float k = DeviceDpi / 96f; Rectangle a = Screen.FromPoint(Cursor.Position).WorkingArea;
            Text = L.T("EyeCare"); AccessibleName = L.T("EyeLook"); AutoScaleMode = AutoScaleMode.None; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; DoubleBuffered = true; BackColor = Color.FromArgb(22, 26, 32); Opacity = .95; Cursor = Cursors.Hand;
            StartPosition = FormStartPosition.Manual; Size = new Size((int)(430 * k), (int)(96 * k)); Location = new Point(a.Left + (a.Width - Width) / 2, a.Bottom - Height - (int)(40 * k));
            Click += (s, e) => Close(); _tick.Tick += (s, e) => { if (DateTime.UtcNow >= _end) Close(); else Invalidate(); }; _tick.Start();
            FormClosed += (s, e) => { _tick.Dispose(); Dispose(); };
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; float k = DeviceDpi / 96f, left = (float)Math.Max(0, (_end - DateTime.UtcNow).TotalSeconds);
            using (var back = new Pen(Color.FromArgb(70, 255, 255, 255), 6 * k)) using (var front = new Pen(Color.FromArgb(90, 200, 160), 6 * k) { StartCap = LineCap.Round, EndCap = LineCap.Round }) { g.DrawEllipse(back, 18 * k, 18 * k, 60 * k, 60 * k); if (left > .1f) g.DrawArc(front, 18 * k, 18 * k, 60 * k, 60 * k, -90, 360 * left / 20); }
            using (var big = new Font(SystemFonts.MessageBoxFont.FontFamily, 20 * k, FontStyle.Bold, GraphicsUnit.Pixel)) using (var small = new Font(SystemFonts.MessageBoxFont.FontFamily, 13 * k, GraphicsUnit.Pixel)) using (var mid = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center }) using (var v = new StringFormat { LineAlignment = StringAlignment.Center })
            { g.DrawString(Math.Ceiling(left).ToString("0"), big, Brushes.White, new RectangleF(18 * k, 18 * k, 60 * k, 60 * k), mid); g.DrawString(L.T("EyeLook"), small, Brushes.White, new RectangleF(94 * k, 8 * k, Width - 104 * k, 50 * k), v); g.DrawString(L.T("EyeSkip"), small, Brushes.Gray, new RectangleF(94 * k, 58 * k, Width - 104 * k, 28 * k), v); }
        }
    }

    internal sealed class EyeForm : MiniForm
    {
        private readonly ComboBox _mode; private readonly TrackBar _strength; private readonly DateTimePicker _from, _to; private readonly Label _state = Hint(" ", 400); private readonly Control _times;

        public EyeForm() : base(L.T("EyeCare"))
        {
            DateTimePicker Time(TimeSpan t, string name) { return new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = L.Culture.DateTimeFormat.ShortTimePattern, ShowUpDown = true, Width = 90, Value = DateTime.Today + t, AccessibleName = name }; }
            T.Controls.Add(Dialogs.Heading(L.T("NightLight")));
            _mode = Combo(330, NightLight.Mode, L.T("NightOff"), L.T("NightAlways"), L.T("NightSun"), L.T("NightTimes")); _mode.AccessibleName = L.T("NightLight");
            _strength = new TrackBar { Minimum = 10, Maximum = 100, Value = NightLight.Strength, TickFrequency = 10, LargeChange = 10, Width = 330, AccessibleName = L.T("NightStrength") };
            _from = Time(NightLight.From, L.T("NightTimes")); _to = Time(NightLight.To, L.T("NightTimes"));
            T.Controls.Add(_mode); T.Controls.Add(Row(Dialogs.Caption(L.T("NightStrength")), _strength)); T.Controls.Add(_times = Row(_from, new Label { Text = "–", AutoSize = true, Margin = new Padding(3, 7, 3, 0) }, _to)); T.Controls.Add(_state);
            T.Controls.Add(Dialogs.Heading(L.T("EyeBreak")));
            Toggle on = null; on = Check(L.T("EyeEvery"), EyeBreak.Wanted, () => EyeBreak.Wanted = on.Checked); T.Controls.Add(on);
            T.Controls.Add(Btn(L.T("EyeTry"), EyeBreak.Begin)); T.Controls.Add(Hint(L.T("EyeHint"), 400));
            Finish(); Save(false);
            _mode.SelectedIndexChanged += (s, e) => Save(true); _strength.ValueChanged += (s, e) => Save(true); _from.ValueChanged += (s, e) => Save(true); _to.ValueChanged += (s, e) => Save(true);
        }

        private void Save(bool write)
        {
            if (write) NightLight.Set(_mode.SelectedIndex, _strength.Value, new TimeSpan(_from.Value.Hour, _from.Value.Minute, 0), new TimeSpan(_to.Value.Hour, _to.Value.Minute, 0));
            _times.Enabled = _mode.SelectedIndex == 3 || _mode.SelectedIndex == 2 && LocalState.Current.Place == null;
            _state.Text = _mode.SelectedIndex == 2 && LocalState.Current.Place == null ? L.T("NightNoPlace") : NightLight.Failed ? L.T("NightFailed") : " ";
            if (write) { var late = new Timer { Interval = 1500 }; late.Tick += (s, e) => { late.Dispose(); if (!IsDisposed && NightLight.Failed) _state.Text = L.T("NightFailed"); }; late.Start(); }
        }
    }

    // ---------------------------------------------------------------------- Putzen

    internal sealed class CleanForm : MiniForm
    {
        public CleanForm() : base(L.T("CleanMode"))
        {
            ComboBox time = Combo(160, 0, L.T("CleanSeconds", 30), L.T("CleanSeconds", 60), L.T("CleanSeconds", 120)); time.AccessibleName = L.T("CleanMode");
            T.Controls.Add(Hint(L.T("CleanHint"), 400)); T.Controls.Add(time);
            T.Controls.Add(Btn(L.T("AlarmStart"), () => { int seconds = new[] { 30, 60, 120 }[Math.Max(0, time.SelectedIndex)]; Close(); CleanScreen.Begin(seconds); }));
            Finish();
        }
    }

    /// <summary>Schwarzer Bildschirm, der Tasten und Maus für kurze Zeit schluckt. Strg+Alt+Entf erreicht Windows immer; danach endet das Putzen auch hier.</summary>
    internal sealed class CleanScreen : Form
    {
        private delegate IntPtr Hook(int code, IntPtr kind, IntPtr data);
        [DllImport("user32.dll", SetLastError = true)] private static extern IntPtr SetWindowsHookExW(int id, Hook hook, IntPtr module, int thread);
        [DllImport("user32.dll")] private static extern bool UnhookWindowsHookEx(IntPtr hook);
        [DllImport("user32.dll")] private static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr kind, IntPtr data);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr GetModuleHandleW(string name);
        private static List<CleanScreen> _all; private static IntPtr _keys, _mouse; private static Hook _onKey, _onMouse; private static DateTime _end; private static Timer _tick; private static int _seconds;

        public static void Begin(int seconds)
        {
            if (_all != null) return;
            _seconds = seconds; _end = DateTime.UtcNow.AddSeconds(seconds);
            // Loslassen darf durch, sonst bliebe die Taste, mit der gestartet wurde, für Windows gedrückt
            _onKey = (code, kind, data) => code >= 0 && ((int)kind == 0x100 || (int)kind == 0x104) ? (IntPtr)1 : CallNextHookEx(IntPtr.Zero, code, kind, data);
            _onMouse = (code, kind, data) => code >= 0 && (int)kind != 0x202 && (int)kind != 0x205 && (int)kind != 0x208 && (int)kind != 0x20C ? (IntPtr)1 : CallNextHookEx(IntPtr.Zero, code, kind, data);
            _all = Screen.AllScreens.Select(s => new CleanScreen(s)).ToList();
            foreach (CleanScreen f in _all) f.Show();
            IntPtr me = GetModuleHandleW(null); _keys = SetWindowsHookExW(13, _onKey, me, 0); _mouse = SetWindowsHookExW(14, _onMouse, me, 0);
            _tick = new Timer { Interval = 200 }; _tick.Tick += (s, e) => { if (DateTime.UtcNow >= _end) Finish(); else foreach (CleanScreen f in _all) { f.BringToFront(); f.Invalidate(); } }; _tick.Start(); // BringToFront: auch über das Dock
            Microsoft.Win32.SystemEvents.SessionSwitch += Left;
            if (_keys == IntPtr.Zero || _mouse == IntPtr.Zero) { Finish(); Helpers.Say(L.T("CleanFailed"), 5); }
        }
        private static void Left(object sender, Microsoft.Win32.SessionSwitchEventArgs e) { if (_all?.FirstOrDefault() is CleanScreen f && f.IsHandleCreated) f.BeginInvoke(new Action(Finish)); }

        private static void Finish()
        {
            if (_all == null) return;
            if (_keys != IntPtr.Zero) UnhookWindowsHookEx(_keys); if (_mouse != IntPtr.Zero) UnhookWindowsHookEx(_mouse); _keys = _mouse = IntPtr.Zero;
            Microsoft.Win32.SystemEvents.SessionSwitch -= Left; _tick.Dispose();
            List<CleanScreen> all = _all; _all = null; foreach (CleanScreen f in all) f.Close();
        }

        protected override CreateParams CreateParams { get { CreateParams p = base.CreateParams; p.ExStyle |= 0x80; return p; } }
        private CleanScreen(Screen s)
        {
            Text = L.T("CleanMode"); AutoScaleMode = AutoScaleMode.None; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual; Bounds = s.Bounds; BackColor = Color.Black; DoubleBuffered = true;
            Shown += (a, b) => Bounds = s.Bounds; FormClosed += (a, b) => { Finish(); Dispose(); };
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; double left = Math.Max(0, (_end - DateTime.UtcNow).TotalSeconds); float u = Math.Min(Width, Height), r = u * .1f;
            // Dunkelgrau genügt: Auf Schwarz sieht man Staub und Fingerabdrücke am besten
            using (var pen = new Pen(Color.FromArgb(90, 95, 105), u * .008f)) g.DrawArc(pen, Width / 2f - r, Height / 2f - r, r * 2, r * 2, -90, (float)(360 * left / _seconds));
            using (var big = new Font(SystemFonts.MessageBoxFont.FontFamily, u * .06f, GraphicsUnit.Pixel)) using (var small = new Font(SystemFonts.MessageBoxFont.FontFamily, u * .02f, GraphicsUnit.Pixel)) using (var f = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center }) using (var b = new SolidBrush(Color.FromArgb(120, 125, 135)))
            { g.DrawString(Math.Ceiling(left).ToString("0"), big, b, new RectangleF(0, Height / 2f - r, Width, r * 2), f); g.DrawString(L.T("CleanWait"), small, b, new RectangleF(0, Height / 2f + r * 1.2f, Width, u * .08f), f); }
        }
    }
}
