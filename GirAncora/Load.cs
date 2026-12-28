using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace GirAncora
{
    /// <summary>Auslastung von Prozessor, Arbeitsspeicher, Netz und Grafik. Gemessen wird nur, solange jemand hinsieht.</summary>
    internal static class SysLoad
    {
        public const string Action = "Load";

        /// <summary>Anteile von 0 bis 1; -1 = nicht zu ermitteln.</summary>
        internal sealed class Sample { public double Cpu = -1, Ram = -1, Net = -1, Gpu = -1, Down, Up, RamUsed, RamTotal; }

        public static Sample Now { get; private set; } = new Sample();
        /// <summary>Kommt aus einem Hintergrund-Thread.</summary>
        public static event Action Changed;

        private static readonly object Gate = new object();
        private static System.Threading.Timer _timer;
        private static long _wanted, _idle, _total, _received, _sent, _stamp;
        private static double _peak;
        private static int _busy;
        private static IntPtr _query, _counter;

        public static void Want()
        {
            _wanted = Environment.TickCount64;
            lock (Gate) if (_timer == null) { _stamp = 0; _total = 0; _timer = new System.Threading.Timer(_ => Measure(), null, 0, 2000); }
        }

        private static void Measure()
        {
            if (Interlocked.Exchange(ref _busy, 1) == 1) return;
            try
            {
                if (Environment.TickCount64 - _wanted > 6000) { lock (Gate) { _timer?.Dispose(); _timer = null; } CloseGpu(); return; }
                var s = new Sample();
                if (GetSystemTimes(out long idle, out long kernel, out long user))
                {
                    long total = kernel + user; // Leerlauf steckt im Kernel-Wert
                    if (_total > 0 && total > _total) s.Cpu = Math.Clamp(1 - (idle - _idle) / (double)(total - _total), 0, 1);
                    _idle = idle; _total = total;
                }
                var m = new MEMORYSTATUSEX { Length = Marshal.SizeOf<MEMORYSTATUSEX>() };
                if (GlobalMemoryStatusEx(ref m)) { s.RamTotal = m.TotalPhys; s.RamUsed = m.TotalPhys - m.AvailPhys; s.Ram = s.RamUsed / Math.Max(1, s.RamTotal); }
                try { ReadNet(s); } catch (Exception ex) when (ex is NetworkInformationException || ex is NotImplementedException || ex is PlatformNotSupportedException) { Debug.WriteLine(ex.Message); }
                try { ReadGpu(s); } catch (Exception ex) when (ex is DllNotFoundException || ex is EntryPointNotFoundException) { _counter = new IntPtr(-1); }
                Now = s;
                Changed?.Invoke();
            }
            catch (Exception ex) { ErrorLog.Write(ex); } // läuft in einem Hintergrund-Thread
            finally { Interlocked.Exchange(ref _busy, 0); }
        }

        private static void ReadNet(Sample s)
        {
            long received = 0, sent = 0, now = Stopwatch.GetTimestamp();
            foreach (NetworkInterface n in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (n.OperationalStatus != OperationalStatus.Up || n.NetworkInterfaceType != NetworkInterfaceType.Ethernet && n.NetworkInterfaceType != NetworkInterfaceType.Wireless80211 && n.NetworkInterfaceType != NetworkInterfaceType.GigabitEthernet) continue;
                if (n.GetPhysicalAddress().GetAddressBytes().Length == 0 || n.Description.Contains("Virtual", StringComparison.OrdinalIgnoreCase)) continue; // sonst zählt derselbe Verkehr doppelt
                try { IPInterfaceStatistics st = n.GetIPStatistics(); received += st.BytesReceived; sent += st.BytesSent; }
                catch (NetworkInformationException) { }
            }
            if (_stamp > 0)
            {
                double seconds = (now - _stamp) / (double)Stopwatch.Frequency;
                s.Down = Math.Max(0, received - _received) / seconds; s.Up = Math.Max(0, sent - _sent) / seconds;
                double sum = s.Down + s.Up;
                _peak = Math.Max(_peak, sum);
                s.Net = Math.Min(1, sum / Math.Max(1 << 20, _peak)); // voll = das Schnellste seit dem Start, mindestens 1 MB/s
            }
            _received = received; _sent = sent; _stamp = now;
        }

        /// <summary>Summe der 3D-Einheiten über alle Programme, wie der Task-Manager sie zeigt.</summary>
        private static void ReadGpu(Sample s)
        {
            if (_query == IntPtr.Zero)
            {
                if (_counter == new IntPtr(-1) || PdhOpenQuery(null, IntPtr.Zero, out _query) != 0) return;
                if (PdhAddEnglishCounter(_query, @"\GPU Engine(*engtype_3D)\Utilization Percentage", IntPtr.Zero, out _counter) != 0) { CloseGpu(); _counter = new IntPtr(-1); return; }
                PdhCollectQueryData(_query);
                return;
            }
            if (PdhCollectQueryData(_query) != 0) return;
            int size = 0;
            if (PdhGetFormattedCounterArray(_counter, 0x200, ref size, out int count, IntPtr.Zero) != unchecked((int)0x800007D2) || size <= 0) return;
            IntPtr buffer = Marshal.AllocHGlobal(size);
            try
            {
                if (PdhGetFormattedCounterArray(_counter, 0x200, ref size, out count, buffer) != 0) return;
                double sum = 0;
                int step = Marshal.SizeOf<PDH_ITEM>();
                for (int i = 0; i < count; i++) { var item = Marshal.PtrToStructure<PDH_ITEM>(buffer + i * step); if (item.Status == 0 || item.Status == 1) sum += item.Value; }
                s.Gpu = Math.Clamp(sum / 100, 0, 1);
            }
            finally { Marshal.FreeHGlobal(buffer); }
        }

        private static void CloseGpu() { if (_query != IntPtr.Zero) PdhCloseQuery(_query); _query = IntPtr.Zero; if (_counter != new IntPtr(-1)) _counter = IntPtr.Zero; }

        public static string Percent(double v) { return v < 0 ? "–" : Math.Round(v * 100).ToString(L.Culture) + " %"; }
        public static string Bytes(double v)
        {
            string[] units = { "B", "KB", "MB", "GB", "TB" };
            int u = 0;
            while (v >= 1000 && u < units.Length - 1) { v /= 1024; u++; }
            return v.ToString(v < 10 && u > 0 ? "0.0" : "0", L.Culture) + " " + units[u];
        }
        public static string Text()
        {
            Sample s = Now;
            return L.T("LoadCpu") + " " + Percent(s.Cpu) + "  ·  " + L.T("LoadRam") + " " + Percent(s.Ram) + "  ·  " + L.T("LoadNet") + " " + Bytes(s.Down + s.Up) + "/s" + (s.Gpu < 0 ? "" : "  ·  " + L.T("LoadGpu") + " " + Percent(s.Gpu));
        }

        [StructLayout(LayoutKind.Sequential)] private struct MEMORYSTATUSEX { public int Length, Load; public ulong TotalPhys, AvailPhys, TotalPage, AvailPage, TotalVirtual, AvailVirtual, AvailExtended; }
        [StructLayout(LayoutKind.Sequential)] private struct PDH_ITEM { public IntPtr Name; public int Status; public double Value; }
        [DllImport("kernel32.dll")] private static extern bool GetSystemTimes(out long idle, out long kernel, out long user);
        [DllImport("kernel32.dll")] private static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX status);
        [DllImport("pdh.dll", CharSet = CharSet.Unicode, EntryPoint = "PdhOpenQueryW")] private static extern int PdhOpenQuery(string source, IntPtr user, out IntPtr query);
        [DllImport("pdh.dll", CharSet = CharSet.Unicode, EntryPoint = "PdhAddEnglishCounterW")] private static extern int PdhAddEnglishCounter(IntPtr query, string path, IntPtr user, out IntPtr counter);
        [DllImport("pdh.dll")] private static extern int PdhCollectQueryData(IntPtr query);
        [DllImport("pdh.dll", CharSet = CharSet.Unicode, EntryPoint = "PdhGetFormattedCounterArrayW")] private static extern int PdhGetFormattedCounterArray(IntPtr counter, int format, ref int size, out int count, IntPtr items);
        [DllImport("pdh.dll")] private static extern int PdhCloseQuery(IntPtr query);
    }

    /// <summary>Auslastung im Detail und die Programme, die am meisten verbrauchen. Nur zum Ansehen; beenden kann der Task-Manager.</summary>
    internal sealed class LoadForm : Form
    {
        private const int W = 460, Rows = 5;
        private sealed class Program { public string Name; public double Cpu, Ram; }

        private static LoadForm _open;
        private readonly DrawBox _bars, _cpu, _ram;
        private readonly System.Windows.Forms.Timer _timer = new System.Windows.Forms.Timer { Interval = 2000 };
        private readonly Dictionary<int, TimeSpan> _before = new Dictionary<int, TimeSpan>();
        private static readonly Dictionary<string, string> Names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private long _stamp;
        private bool _reading;
        private List<Program> _byCpu = new List<Program>(), _byRam = new List<Program>();

        public static void Open()
        {
            if (_open == null) { _open = new LoadForm(); _open.FormClosed += (s, e) => _open = null; _open.Show(); }
            _open.Activate();
        }

        private LoadForm()
        {
            Dialogs.Setup(this, L.T("LoadTitle"));
            SuspendLayout();
            var t = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoSize = true, Padding = new Padding(12, 10, 12, 8), Dock = DockStyle.Fill };
            _bars = new DrawBox(W, 132, "", Bars);
            _cpu = new DrawBox(W, 6 + Rows * 24, "", (g, u, s, p) => List(g, p, _byCpu, true));
            _ram = new DrawBox(W, 6 + Rows * 24, "", (g, u, s, p) => List(g, p, _byRam, false));
            t.Controls.Add(_bars);
            t.Controls.Add(Dialogs.Heading(L.T("LoadTopCpu"))); t.Controls.Add(_cpu);
            t.Controls.Add(Dialogs.Heading(L.T("LoadTopRam"))); t.Controls.Add(_ram);
            var row = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0, 6, 0, 4) };
            var manager = new Button { Text = L.T("LoadTaskManager"), AutoSize = true, MinimumSize = new Size(150, 30) };
            manager.Click += (s, e) =>
            {
                try { using (Process.Start(new ProcessStartInfo("taskmgr.exe") { UseShellExecute = true })) { } }
                catch (Win32Exception ex) { if (ex.NativeErrorCode != 1223) Dialogs.Error(this, ex.Message); }
            };
            var close = new Button { Text = L.T("Close"), AutoSize = true, MinimumSize = new Size(100, 30) };
            close.Click += (s, e) => Close();
            row.Controls.Add(manager); row.Controls.Add(close);
            t.Controls.Add(row);
            Controls.Add(t);
            CancelButton = close;
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            ThemedControls.Apply(this);
            ResumeLayout(true);
            Load += (s, e) => Helpers.Place(this);
            _timer.Tick += (s, e) => Tick();
            Shown += (s, e) => { Tick(); _timer.Start(); };
        }

        protected override void Dispose(bool disposing) { if (disposing) _timer.Dispose(); base.Dispose(disposing); }

        private void Tick()
        {
            SysLoad.Want();
            _bars.AccessibleName = SysLoad.Text();
            _bars.Invalidate();
            if (_reading) return;
            _reading = true;
            System.Threading.Tasks.Task.Run(ReadPrograms).ContinueWith(done =>
            {
                if (IsDisposed || !IsHandleCreated) return;
                BeginInvoke((Action)(() =>
                {
                    _reading = false;
                    if (done.Status != System.Threading.Tasks.TaskStatus.RanToCompletion) return;
                    _byCpu = done.Result.Where(x => x.Cpu >= 0.001).OrderByDescending(x => x.Cpu).Take(Rows).ToList();
                    _byRam = done.Result.OrderByDescending(x => x.Ram).Take(Rows).ToList();
                    _cpu.AccessibleName = string.Join(", ", _byCpu.Select(x => x.Name + " " + SysLoad.Percent(x.Cpu)));
                    _ram.AccessibleName = string.Join(", ", _byRam.Select(x => x.Name + " " + SysLoad.Bytes(x.Ram)));
                    _cpu.Invalidate(); _ram.Invalidate();
                }));
            });
        }

        /// <summary>Prozesse mit gleichem Programm zusammengefasst. Was Windows schützt, bleibt draußen.</summary>
        private List<Program> ReadPrograms()
        {
            long now = Stopwatch.GetTimestamp();
            double seconds = _stamp == 0 ? 0 : (now - _stamp) / (double)Stopwatch.Frequency;
            _stamp = now;
            var found = new Dictionary<string, Program>(StringComparer.OrdinalIgnoreCase);
            var times = new Dictionary<int, TimeSpan>();
            foreach (Process process in Process.GetProcesses())
                using (process)
                    try
                    {
                        if (process.Id == 0) continue;
                        TimeSpan time = process.TotalProcessorTime;
                        times[process.Id] = time;
                        string name = process.ProcessName;
                        if (!found.TryGetValue(name, out Program p)) found[name] = p = new Program { Name = NameOf(process.Id, name) };
                        p.Ram += process.PrivateMemorySize64;
                        if (seconds > 0 && _before.TryGetValue(process.Id, out TimeSpan old) && time > old) p.Cpu += (time - old).TotalSeconds / seconds / Environment.ProcessorCount;
                    }
                    catch (Exception ex) when (ex is Win32Exception || ex is InvalidOperationException || ex is NotSupportedException) { }
            _before.Clear();
            foreach (KeyValuePair<int, TimeSpan> x in times) _before[x.Key] = x.Value;
            return found.Values.ToList();
        }

        private static string NameOf(int id, string process)
        {
            string path = AppWindows.ProcessPath(id);
            if (path.Length == 0) return process;
            lock (Names)
            {
                if (Names.TryGetValue(path, out string name)) return name;
                try { name = FileVersionInfo.GetVersionInfo(path).FileDescription; } catch (System.IO.IOException) { }
                return Names[path] = string.IsNullOrWhiteSpace(name) ? process : name.Trim();
            }
        }

        internal static readonly Color[] Colors = { Color.FromArgb(0x2F, 0x8F, 0xE0), Color.FromArgb(0x9A, 0x5F, 0xD0), Color.FromArgb(0x2A, 0x9D, 0x5C), Color.FromArgb(0xE0, 0x7A, 0x1F) };

        private void Bars(Graphics g, float u, SizeF size, Palette p)
        {
            SysLoad.Sample s = SysLoad.Now;
            var rows = new[] { (L.T("LoadCpu"), s.Cpu, SysLoad.Percent(s.Cpu)), (L.T("LoadRam"), s.Ram, SysLoad.Bytes(s.RamUsed) + " / " + SysLoad.Bytes(s.RamTotal)), (L.T("LoadNet"), s.Net, "↓ " + SysLoad.Bytes(s.Down) + "/s   ↑ " + SysLoad.Bytes(s.Up) + "/s"), (L.T("LoadGpu"), s.Gpu, SysLoad.Percent(s.Gpu)) };
            for (int i = 0; i < rows.Length; i++)
            {
                float y = 4 + i * 32;
                DrawBox.Text(g, rows[i].Item1, 2, y, 180, 13, p.Text);
                DrawBox.Text(g, rows[i].Item3, 190, y, W - 194, 13, p.SecondaryText, false, StringAlignment.Far);
                using (var rail = new SolidBrush(Contrast.Mix(p.Back, p.Text, 0.14f))) g.FillRectangle(rail, 4, y + 20, W - 8, 5);
                if (rows[i].Item2 > 0) using (var bar = new SolidBrush(p.HighContrast ? p.Accent : Colors[i])) g.FillRectangle(bar, 4, y + 20, (float)((W - 8) * rows[i].Item2), 5);
            }
        }

        private static void List(Graphics g, Palette p, List<Program> list, bool cpu)
        {
            if (list.Count == 0) DrawBox.Text(g, L.T("LoadMeasuring"), 4, 4, W - 8, 13, p.SecondaryText);
            for (int i = 0; i < list.Count; i++)
            {
                DrawBox.Text(g, list[i].Name, 4, 4 + i * 24, W - 120, 13, p.Text);
                DrawBox.Text(g, cpu ? SysLoad.Percent(list[i].Cpu) : SysLoad.Bytes(list[i].Ram), W - 114, 4 + i * 24, 110, 13, p.SecondaryText, false, StringAlignment.Far);
            }
        }
    }
}
