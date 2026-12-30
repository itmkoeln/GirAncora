using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace GirAncora
{
    /// <summary>Tauscht alle Fenster zweier Monitore.</summary>
    internal static class WindowSwap
    {
        public const string Action = "SwapWindows";

        /// <summary>Bei zwei Monitoren sofort, sonst mit Auswahl des Paars.</summary>
        public static void Start()
        {
            List<Screen> all = WindowPlacer.Screens();
            if (all.Count < 2) { Quiet.Tell(L.T("SwapWindows"), L.T("SwapOnlyOne"), null); return; }
            if (all.Count == 2) { WindowPlacer.Swap(1, 2); return; }
            var menu = new ContextMenuStrip();
            for (int a = 1; a <= all.Count; a++)
                for (int b = a + 1; b <= all.Count; b++) { int x = a, y = b; menu.Items.Add(L.T("PlaceMonitor", x) + "  ⇄  " + L.T("PlaceMonitor", y), null, (s, e) => WindowPlacer.Swap(x, y)); }
            Popup.Show(menu);
        }
    }

    /// <summary>Dunkelt alle Monitore ab bis auf den, an dem gearbeitet wird. Klicks gehen durch die Abdunklung hindurch; wo die Maus ist, wird es hell.</summary>
    internal static class ScreenDimmer
    {
        public const string Action = "DimOthers";

        private sealed class Shade : Form
        {
            public readonly string Device;
            public Shade(Screen s)
            {
                Device = s.DeviceName;
                FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; BackColor = Color.Black; TopMost = true;
                AutoScaleMode = AutoScaleMode.None; Text = "GirAncora";
                Bounds = s.Bounds; Opacity = 0;
            }
            protected override bool ShowWithoutActivation => true;
            protected override CreateParams CreateParams { get { CreateParams p = base.CreateParams; p.ExStyle |= 0x80000 | 0x20 | 0x80 | 0x08000000; return p; } } // durchlässig, kein Alt+Tab, nie aktiv
            protected override void WndProc(ref Message m) { if (m.Msg == Native.WM_DPICHANGED) return; base.WndProc(ref m); }
            public void Go(double to) { if (Math.Abs(Opacity - to) < 0.01) return; double step = 0.12; Opacity = Opacity < to ? Math.Min(to, Opacity + step) : Math.Max(to, Opacity - step); }
        }

        private static readonly List<Shade> Shades = new List<Shade>();
        private static readonly Timer Clock = new Timer { Interval = 60 };
        private static bool _hand, _auto;
        private static string _bright;

        static ScreenDimmer() { Clock.Tick += (s, e) => Step(); }

        public static bool On => _hand || _auto;
        public static void Toggle() { _hand = !On; if (!_hand) _auto = false; _skipFull = !_hand; Apply(); }
        private static bool _skipFull;

        /// <summary>Alle zwei Sekunden: Vollbild oder Pomodoro?</summary>
        public static void Check()
        {
            Screen full = Features.Settings().DimFullscreen && Features.On(Features.Monitors) ? FullScreen() : null;
            if (full == null) _skipFull = false;
            bool auto = Features.On(Features.Monitors) && (full != null && !_skipFull || Pomodoro.Dims);
            if (!Features.On(Features.Monitors)) _hand = false;
            if (auto == _auto && (Shades.Count > 0) == On) return;
            _auto = auto;
            Apply();
        }

        /// <summary>Füllt ein fremdes Programm gerade einen ganzen Bildschirm?</summary>
        public static bool Full => FullScreen() != null;
        private static Screen FullScreen()
        {
            IntPtr w = Native.GetForegroundWindow();
            if (w == IntPtr.Zero || Native.ClassOf(w) is "WorkerW" or "Progman" or "Shell_TrayWnd" or "XamlExplorerHostIslandWindow") return null;
            Native.GetWindowThreadProcessId(w, out int process);
            if (process == Environment.ProcessId || !Native.GetWindowRect(w, out Native.RECT r)) return null;
            Screen s = Screen.FromHandle(w);
            return r.Left <= s.Bounds.Left && r.Top <= s.Bounds.Top && r.Right >= s.Bounds.Right && r.Bottom >= s.Bounds.Bottom && (Native.GetWindowLong(w, -16) & 0xC00000) != 0xC00000 ? s : null;
        }

        private static void Apply()
        {
            if (On && Screen.AllScreens.Length > 1)
            {
                if (Shades.Count != Screen.AllScreens.Length || Shades.Any(h => !Screen.AllScreens.Any(s => s.DeviceName == h.Device && s.Bounds == h.Bounds))) { Clear(); foreach (Screen s in Screen.AllScreens) { var h = new Shade(s); Shades.Add(h); h.Show(); h.Bounds = s.Bounds; } }
                _bright = null;
            }
            Clock.Start();
        }

        private static void Clear() { foreach (Shade h in Shades) h.Dispose(); Shades.Clear(); }

        private static void Step()
        {
            if (Shades.Count == 0) { Clock.Stop(); return; }
            string mouse = Screen.FromPoint(Cursor.Position).DeviceName, work = null;
            IntPtr w = Native.GetForegroundWindow();
            if (w != IntPtr.Zero && !(Native.ClassOf(w) is "WorkerW" or "Progman" or "Shell_TrayWnd")) work = Screen.FromHandle(w).DeviceName;
            _bright = work ?? _bright ?? mouse;
            double level = Math.Clamp(Features.Settings().DimLevel, 20, 95) / 100.0;
            foreach (Shade h in Shades) h.Go(!On || h.Device == mouse || h.Device == _bright ? 0 : level);
            if (!On && Shades.All(h => h.Opacity == 0)) { Clear(); Clock.Stop(); }
        }
    }

    /// <summary>Helligkeit: externe Monitore über DDC/CI, eingebaute über den Treiber.</summary>
    internal static class Brightness
    {
        public const string Action = "Brightness";
        internal sealed class Entry { public string Name; public int Level; public Screen Screen; public bool BuiltIn; }

        /// <summary>Dauert je Monitor bis zu einer halben Sekunde, deshalb nie im Bedienfaden.</summary>
        public static List<Entry> Read()
        {
            var found = new List<Entry>();
            foreach (Screen s in WindowPlacer.Screens())
            {
                int level = -1;
                Physical(s, h => { if (GetMonitorBrightness(h, out int min, out int now, out int max) && max > min) level = (int)Math.Round(100.0 * (now - min) / (max - min)); return level >= 0; });
                // Eingebaute Displays kennen DDC/CI nicht; der erste Monitor ohne Antwort ist dann das Notebook selbst
                bool built = level < 0 && !found.Any(f => f.BuiltIn) && (level = ReadBuiltIn()) >= 0;
                found.Add(new Entry { Name = Monitors.Describe(s), Screen = s, Level = level, BuiltIn = built });
            }
            return found;
        }

        public static void Set(Entry e, int percent)
        {
            e.Level = percent;
            if (e.BuiltIn) { WriteBuiltIn(percent); return; }
            Physical(e.Screen, h => GetMonitorBrightness(h, out int min, out _, out int max) && SetMonitorBrightness(h, min + (int)Math.Round((max - min) * percent / 100.0)));
        }

        private static void Physical(Screen s, Func<IntPtr, bool> work)
        {
            try
            {
                IntPtr monitor = MonitorFromPoint(new Native.POINT { X = s.Bounds.X + s.Bounds.Width / 2, Y = s.Bounds.Y + s.Bounds.Height / 2 }, 2);
                if (!GetNumberOfPhysicalMonitorsFromHMONITOR(monitor, out int count) || count < 1) return;
                var all = new PHYSICAL_MONITOR[count];
                if (!GetPhysicalMonitorsFromHMONITOR(monitor, count, all)) return;
                try { foreach (PHYSICAL_MONITOR m in all) if (work(m.Handle)) return; }
                finally { DestroyPhysicalMonitors(count, all); }
            }
            catch (DllNotFoundException) { }
        }

        private static int ReadBuiltIn()
        {
            return Lcd((h, b) => { if (!DeviceIoControl(h, 0x230498, IntPtr.Zero, 0, b, 3, out int size, IntPtr.Zero) || size < 3) return -1; return b[0] == 1 ? b[1] : b[2]; });
        }
        private static void WriteBuiltIn(int percent)
        {
            // Nur Stufen, die der Treiber kennt
            Lcd((h, b) =>
            {
                var steps = new byte[256];
                if (!DeviceIoControl(h, 0x230494, IntPtr.Zero, 0, steps, steps.Length, out int size, IntPtr.Zero) || size == 0) return -1;
                byte level = steps.Take(size).OrderBy(x => Math.Abs(x - percent)).First();
                return DeviceIoControl(h, 0x23049C, new byte[] { 3, level, level }, 3, IntPtr.Zero, 0, out _, IntPtr.Zero) ? 0 : -1;
            });
        }
        private static int Lcd(Func<IntPtr, byte[], int> work)
        {
            IntPtr h = CreateFile(@"\\.\LCD", 0, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);
            if (h == new IntPtr(-1)) return -1;
            try { return work(h, new byte[3]); } finally { CloseHandle(h); }
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] private struct PHYSICAL_MONITOR { public IntPtr Handle; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Description; }
        [DllImport("user32.dll")] private static extern IntPtr MonitorFromPoint(Native.POINT p, int flags);
        [DllImport("dxva2.dll")] private static extern bool GetNumberOfPhysicalMonitorsFromHMONITOR(IntPtr monitor, out int count);
        [DllImport("dxva2.dll", CharSet = CharSet.Unicode)] private static extern bool GetPhysicalMonitorsFromHMONITOR(IntPtr monitor, int count, [Out] PHYSICAL_MONITOR[] all);
        [DllImport("dxva2.dll", CharSet = CharSet.Unicode)] private static extern bool DestroyPhysicalMonitors(int count, PHYSICAL_MONITOR[] all);
        [DllImport("dxva2.dll")] private static extern bool GetMonitorBrightness(IntPtr monitor, out int min, out int now, out int max);
        [DllImport("dxva2.dll")] private static extern bool SetMonitorBrightness(IntPtr monitor, int value);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, EntryPoint = "CreateFileW")] private static extern IntPtr CreateFile(string name, uint access, int share, IntPtr security, int mode, int flags, IntPtr template);
        [DllImport("kernel32.dll")] private static extern bool CloseHandle(IntPtr h);
        [DllImport("kernel32.dll")] private static extern bool DeviceIoControl(IntPtr h, uint code, IntPtr input, int inSize, byte[] output, int outSize, out int returned, IntPtr overlapped);
        [DllImport("kernel32.dll")] private static extern bool DeviceIoControl(IntPtr h, uint code, byte[] input, int inSize, IntPtr output, int outSize, out int returned, IntPtr overlapped);
    }

    internal sealed class BrightnessForm : Form
    {
        private static BrightnessForm _open;
        private readonly TableLayoutPanel _t = Dialogs.Table(3);
        private readonly SortedDictionary<int, int> _wanted = new SortedDictionary<int, int>();
        private List<Brightness.Entry> _all = new List<Brightness.Entry>();
        private bool _writing, _linked;

        public static void Open()
        {
            if (_open == null) { _open = new BrightnessForm(); _open.FormClosed += (s, e) => _open = null; _open.Show(); }
            _open.Activate();
        }

        private BrightnessForm()
        {
            Dialogs.Setup(this, L.T("Brightness"));
            _t.Controls.Add(new Label { Text = L.T("BrightnessReading"), AutoSize = true, Margin = new Padding(3, 10, 60, 14) });
            Controls.Add(_t);
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink; MinimumSize = new Size(LogicalToDeviceUnits(420), 0);
            ThemedControls.Apply(this);
            KeyPreview = true;
            KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Close(); };
            Load += (s, e) => Helpers.Place(this);
            Shown += async (s, e) => { List<Brightness.Entry> all = await Task.Run(Brightness.Read); if (!IsDisposed) Fill(all); };
        }

        private void Fill(List<Brightness.Entry> all)
        {
            _all = all;
            SuspendLayout();
            foreach (Control c in _t.Controls.Cast<Control>().ToList()) c.Dispose();
            var sliders = new List<TrackBar>();
            for (int i = 0; i < all.Count; i++)
            {
                int at = i;
                _t.Controls.Add(Dialogs.Caption(all[i].Name), 0, i);
                if (all[i].Level < 0) { var none = new Label { Text = L.T("BrightnessNone"), AutoSize = true, Tag = "hinweis", Margin = new Padding(3, 8, 3, 8) }; _t.Controls.Add(none, 1, i); _t.SetColumnSpan(none, 2); continue; }
                var bar = new TrackBar { Minimum = 0, Maximum = 100, Value = Math.Clamp(all[i].Level, 0, 100), TickStyle = TickStyle.None, SmallChange = 5, LargeChange = 10, Width = LogicalToDeviceUnits(220), AutoSize = false, Height = LogicalToDeviceUnits(28), AccessibleName = all[i].Name };
                var text = new Label { Text = bar.Value + " %", AutoSize = false, Width = LogicalToDeviceUnits(50), TextAlign = ContentAlignment.MiddleLeft, Margin = new Padding(3, 5, 3, 3) };
                bar.ValueChanged += (s, e) =>
                {
                    text.Text = bar.Value + " %";
                    _wanted[at] = bar.Value;
                    if (_linked) foreach (TrackBar other in sliders) if (other != bar && other.Value != bar.Value) other.Value = bar.Value;
                    Write();
                };
                sliders.Add(bar);
                _t.Controls.Add(bar, 1, i); _t.Controls.Add(text, 2, i);
            }
            if (sliders.Count > 1)
            {
                var link = new Toggle { Text = L.T("BrightnessLinked"), AutoSize = true, Margin = new Padding(3, 8, 3, 6) };
                link.CheckedChanged += (s, e) => _linked = link.Checked;
                _t.Controls.Add(link, 0, all.Count); _t.SetColumnSpan(link, 3);
            }
            ThemedControls.Apply(this);
            ResumeLayout(true);
            if (sliders.Count > 0) sliders[0].Select();
        }

        /// <summary>Monitore antworten träge: immer nur der letzte Wert zählt.</summary>
        private async void Write()
        {
            if (_writing) return;
            _writing = true;
            while (_wanted.Count > 0)
            {
                KeyValuePair<int, int> next = _wanted.First();
                _wanted.Remove(next.Key);
                await Task.Run(() => Brightness.Set(_all[next.Key], next.Value));
            }
            _writing = false;
        }
    }
}
