using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using static GirAncora.Gadgets;

namespace GirAncora
{
    /// <summary>Bildschirm, Fenster oder Ausschnitt als MP4 (Media Foundation, H.264 und AAC) oder GIF aufnehmen, auf Wunsch mit dem Ton des PCs. Kein Mikrofon.</summary>
    internal static class Recorder
    {
        public const string Action = "ScreenRecord";
        public const int GifSeconds = 60;
        private static RecordBar _bar;
        public static bool Busy => _bar != null;

        internal static readonly Gadget[] Gadgets =
        {
            new Gadget { Action = Action, Feature = Features.Media, Name = () => L.T("ScreenRecord"), Rgb = 0xB03A48, Group = 7, Open = Open, Live = () => _bar?.Live,
                Draw = (g, pen, brush) => { g.DrawRectangle(pen, -28, -20, 40, 40); g.DrawLines(pen, new[] { P(12, -4), P(28, -14), P(28, 14), P(12, 4) }); g.FillEllipse(brush, -16, -8, 16, 16); } }
        };

        /// <summary>Läuft schon etwas, beendet der Klick die Aufnahme.</summary>
        public static void Open() { if (_bar != null) _bar.Finish(true); else MiniForm.Open<RecordForm>(); }

        public static void Start(Rectangle area, IntPtr window, bool gif, bool sound, bool pointer)
        {
            if (_bar != null) return;
            _bar = new RecordBar(area, window, gif, sound, pointer);
            _bar.FormClosed += (s, e) => _bar = null;
            _bar.Show();
            Native.KeepOnTop(_bar.Handle);
        }

        /// <summary>Beim Beenden: sauber abschließen, sonst wäre die Datei nicht abspielbar.</summary>
        public static void StopNow() { _bar?.Abandon(); }

        public static string NewFile(string extension)
        {
            string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos), "GirAncora");
            Directory.CreateDirectory(folder);
            foreach (string rest in Directory.GetFiles(folder, "~" + L.T("ScreenRecord") + " *")) try { File.Delete(rest); } catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { } // Rest eines Absturzes, nicht abspielbar
            return Path.Combine(folder, L.T("ScreenRecord") + " " + DateTime.Now.ToString("yyyy-MM-dd HH-mm-ss", CultureInfo.InvariantCulture) + extension);
        }
    }

    internal sealed class RecordForm : MiniForm
    {
        private readonly List<AppWindow> _all = AppWindows.All();
        private readonly ComboBox _format, _window;
        private readonly CheckBox _sound, _pointer;

        public RecordForm() : base(L.T("ScreenRecord"))
        {
            string[] was = (ToolBox.Read(Recorder.Action) ?? "0|1|1").Split('|');
            _format = Combo(300, was[0] == "1" ? 1 : 0, L.T("CaptureMp4"), L.T("CaptureGif", Recorder.GifSeconds));
            _sound = Check(L.T("CaptureSound"), was.Length < 2 || was[1] == "1", () => { });
            _pointer = Check(L.T("CapturePointer"), was.Length < 3 || was[2] == "1", () => { });
            _format.AccessibleName = L.T("CaptureFormat");
            _format.SelectedIndexChanged += (s, e) => _sound.Enabled = _format.SelectedIndex == 0;
            _sound.Enabled = _format.SelectedIndex == 0;
            T.Controls.Add(_format); T.Controls.Add(_sound); T.Controls.Add(_pointer);
            T.Controls.Add(Row(Btn(L.T("CaptureArea"), Area), Btn(L.T("CaptureScreen"), () => Go(Screen.FromPoint(Cursor.Position).Bounds, IntPtr.Zero))));
            _window = Combo(300, 0, _all.Select(w => w.Title.Length > 60 ? w.Title.Substring(0, 60) + "…" : w.Title).ToArray());
            _window.AccessibleName = L.T("CaptureWindow");
            Button go = Btn(L.T("CaptureWindow"), Window);
            go.Enabled = _all.Count > 0;
            T.Controls.Add(_window); T.Controls.Add(go);
            T.Controls.Add(Hint(L.T("CaptureHint")));
            Finish();
        }

        private void Go(Rectangle area, IntPtr window)
        {
            bool gif = _format.SelectedIndex == 1, sound = _sound.Checked, pointer = _pointer.Checked;
            ToolBox.Write(Recorder.Action, (gif ? "1" : "0") + "|" + (sound ? "1" : "0") + "|" + (pointer ? "1" : "0"));
            Close();
            Recorder.Start(area, window, gif, sound && !gif, pointer);
        }

        private void Area()
        {
            Hide();
            var wait = new System.Windows.Forms.Timer { Interval = 250 }; // erst muss das Fenster weg sein
            wait.Tick += (s, e) => { wait.Dispose(); RegionForm.PickArea(L.T("CaptureAreaHint"), area => { if (area.IsEmpty) { if (!IsDisposed) { Show(); Activate(); } } else Go(area, IntPtr.Zero); }); };
            wait.Start();
        }

        private void Window()
        {
            IntPtr window = _all[_window.SelectedIndex].Handle;
            AppWindows.Activate(window);
            var wait = new System.Windows.Forms.Timer { Interval = 500 };
            wait.Tick += (s, e) =>
            {
                wait.Dispose();
                Rectangle r = Capture1.FrameOf(window);
                if (r.Width < 20 || r.Height < 20) { Helpers.Say(L.T("AsideNone"), 4); return; }
                Go(r, window);
            };
            wait.Start();
        }
    }

    /// <summary>Balken mit Zeit, Fertig und Verwerfen; dazu ein Rahmen um das Aufgenommene. Beides ist in der Aufnahme nicht zu sehen.</summary>
    internal sealed class RecordBar : Form
    {
        private readonly RecordFrame _frame;
        private readonly Label _time = new Label { AutoSize = true, Margin = new Padding(8, 9, 10, 3) };
        private readonly System.Windows.Forms.Timer _tick = new System.Windows.Forms.Timer { Interval = 250 };
        private readonly Rectangle _area; private readonly IntPtr _window; private readonly bool _gif, _sound, _pointer;
        private readonly Button _done, _drop;
        private int _count = 3;
        private DateTime _next = DateTime.UtcNow.AddSeconds(1);
        private RecordJob _job;
        private bool _ending;

        public string Live => _job == null ? null : "● " + Alarms.Format(TimeSpan.FromSeconds(Math.Floor(_job.Time.TotalSeconds)));

        public RecordBar(Rectangle area, IntPtr window, bool gif, bool sound, bool pointer)
        {
            _area = area; _window = window; _gif = gif; _sound = sound; _pointer = pointer;
            Text = L.T("ScreenRecord"); AccessibleName = Text;
            FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual;
            var row = new FlowLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = false, Margin = Padding.Empty, Padding = new Padding(4) };
            _time.Text = "3";
            Button B(string text, Action click) { var b = new Button { Text = text, AutoSize = true, MinimumSize = new Size(80, 28), Margin = new Padding(3) }; b.Click += (s, e) => click(); return b; }
            row.Controls.Add(_time);
            row.Controls.Add(_done = B(L.T("CaptureDone"), () => Finish(true)));
            row.Controls.Add(_drop = B(L.T("CaptureDrop"), () => Finish(false)));
            Controls.Add(row);
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            ThemedControls.Apply(this);
            _frame = new RecordFrame(area);
            Load += (s, e) => Place();
            Shown += (s, e) => { Native.SetWindowDisplayAffinity(Handle, 0x11); _frame.Show(); _tick.Start(); };
            _tick.Tick += (s, e) => Tick();
        }

        protected override bool ShowWithoutActivation => true;
        protected override CreateParams CreateParams { get { CreateParams p = base.CreateParams; p.ExStyle |= Native.WS_EX_TOOLWINDOW | 0x08000000 | 0x8; p.ClassStyle |= 0x20000; return p; } }

        /// <summary>Unter das Aufgenommene, sonst darüber, sonst hinein.</summary>
        private void Place()
        {
            Rectangle work = Screen.FromRectangle(_area).WorkingArea;
            int y = _area.Bottom + 10 + Height <= work.Bottom ? _area.Bottom + 10 : _area.Top - 10 - Height >= work.Top ? _area.Top - 10 - Height : work.Bottom - Height - 10;
            Location = new Point(Math.Max(work.Left, Math.Min(work.Right - Width, _area.Left + (_area.Width - Width) / 2)), y);
        }

        private void Tick()
        {
            if (_ending) return;
            if (_job == null)
            {
                if (DateTime.UtcNow < _next) return;
                _next = DateTime.UtcNow.AddSeconds(1);
                if (--_count > 0) { _time.Text = _count.ToString(CultureInfo.InvariantCulture); return; }
                try { _job = new RecordJob(_area, _window, _gif, _sound, _pointer, Recorder.NewFile(_gif ? ".gif" : ".mp4")); }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { Fail(ex); return; }
                _time.ForeColor = Color.FromArgb(0xE0, 0x4B, 0x4B);
            }
            _time.Text = Live;
            if (_window != IntPtr.Zero) _frame.Follow(_job.Now);
            if (_job.Broken != null || _gif && _job.Time.TotalSeconds >= Recorder.GifSeconds || _job.Gone) Finish(true);
        }

        private void Fail(Exception ex) { ErrorLog.Write(ex); _ending = true; Quiet.Notice(L.T("ScreenRecord"), L.T("CaptureFailed") + " " + ex.Message, null, true); Close(); }

        public void Finish(bool keep)
        {
            if (_ending) return;
            if (_job == null) { _ending = true; Close(); return; }
            _ending = true;
            _tick.Stop(); _frame.Hide();
            _done.Enabled = _drop.Enabled = false;
            _time.Text = L.T("CaptureSaving");
            RecordJob job = _job;
            job.Ended = keep;
            var ui = SynchronizationContext.Current;
            new Thread(() =>
            {
                job.Stop();
                ui.Post(_ =>
                {
                    if (!IsDisposed) Close();
                    if (!keep) return;
                    if (job.Broken != null || !File.Exists(job.File)) { if (job.Broken != null) ErrorLog.Write(job.Broken); Quiet.Notice(L.T("ScreenRecord"), L.T("CaptureFailed") + " " + job.Broken?.Message, null, true); return; }
                    Quiet.Notice(L.T("ScreenRecord"), L.T("CaptureSaved", Path.GetFileName(job.File)) + (_sound && !job.HasSound ? " " + L.T("CaptureNoSound") : ""), () => Launcher.ShowInExplorer(job.File), true);
                }, null);
            }) { Name = "Aufnahme abschließen" }.Start(); // kein Hintergrund-Thread: Auch beim Beenden wird die Datei fertig
        }

        public void Abandon() { if (_job != null && !_ending) { _ending = true; _job.Ended = true; _job.Stop(); } }

        protected override void Dispose(bool disposing) { if (disposing) { _tick.Dispose(); _frame.Dispose(); } base.Dispose(disposing); }
    }

    /// <summary>Roter Rahmen außen um den Bereich, für Klicks durchlässig.</summary>
    internal sealed class RecordFrame : Form
    {
        private const int Line = 3;
        public RecordFrame(Rectangle area)
        {
            FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual; AutoScaleMode = AutoScaleMode.None; BackColor = Color.FromArgb(0xD8, 0x3B, 0x3B);
            Follow(area);
        }
        protected override bool ShowWithoutActivation => true;
        protected override CreateParams CreateParams { get { CreateParams p = base.CreateParams; p.ExStyle |= Native.WS_EX_TOOLWINDOW | 0x08000000 | 0x20 | 0x80000 | 0x8; return p; } }
        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); SetLayeredWindowAttributes(Handle, 0, 255, 2); Native.SetWindowDisplayAffinity(Handle, 0x11); }
        public void Follow(Rectangle area)
        {
            area.Inflate(Line, Line);
            if (Bounds == area && Region != null) return;
            Bounds = area;
            var r = new Region(new Rectangle(Point.Empty, area.Size));
            r.Exclude(new Rectangle(Line, Line, area.Width - 2 * Line, area.Height - 2 * Line));
            Region old = Region; Region = r; old?.Dispose();
        }
        [DllImport("user32.dll")] private static extern bool SetLayeredWindowAttributes(IntPtr hwnd, int key, byte alpha, int flags);
    }

    /// <summary>Holt Bilder über GDI. Das geht auf jedem Windows ab Server 2016, auch im virtuellen Rechner und über Remotedesktop.</summary>
    internal sealed unsafe class Capture1 : IDisposable
    {
        private readonly IntPtr _dc, _dib, _old;
        private readonly bool _pointer;
        public readonly int Width, Height;
        public readonly byte* Bits;

        public Capture1(int width, int height, bool pointer)
        {
            Width = width; Height = height; _pointer = pointer;
            _dc = CreateCompatibleDC(IntPtr.Zero);
            var head = new BITMAPINFOHEADER { Size = 40, Width = width, Height = -height, Planes = 1, Bits = 32 };
            _dib = CreateDIBSection(_dc, ref head, 0, out IntPtr bits, IntPtr.Zero, 0);
            if (_dib == IntPtr.Zero) { DeleteDC(_dc); throw new IOException("DIB"); }
            _old = SelectObject(_dc, _dib);
            Bits = (byte*)bits;
            SetStretchBltMode(_dc, 4); // HALFTONE
        }

        /// <summary>false: gerade nicht möglich, etwa auf dem Anmeldebildschirm; dann bleibt das vorige Bild.</summary>
        public bool Take(Rectangle from)
        {
            IntPtr screen = GetDC(IntPtr.Zero);
            if (screen == IntPtr.Zero) return false;
            bool ok = from.Width == Width && from.Height == Height ? BitBlt(_dc, 0, 0, Width, Height, screen, from.X, from.Y, 0x40CC0020) : StretchBlt(_dc, 0, 0, Width, Height, screen, from.X, from.Y, from.Width, from.Height, 0x40CC0020);
            ReleaseDC(IntPtr.Zero, screen);
            if (ok && _pointer) Pointer(from);
            GdiFlush();
            return ok;
        }

        private void Pointer(Rectangle from)
        {
            var c = new CURSORINFO { Size = sizeof(CURSORINFO) };
            if (!GetCursorInfo(ref c) || c.Flags != 1 || !GetIconInfo(c.Cursor, out ICONINFO i)) return;
            if (i.Mask != IntPtr.Zero) DeleteObject(i.Mask);
            if (i.Color != IntPtr.Zero) DeleteObject(i.Color);
            float f = Width / (float)from.Width;
            DrawIconEx(_dc, (int)((c.X - from.X - i.HotX) * f), (int)((c.Y - from.Y - i.HotY) * f), c.Cursor, 0, 0, 0, IntPtr.Zero, 3);
        }

        /// <summary>Sichtbarer Rahmen ohne die unsichtbaren Ränder von Windows 10 und 11.</summary>
        public static Rectangle FrameOf(IntPtr window)
        {
            if (DwmGetWindowAttribute(window, 9, out Native.RECT r, 16) != 0 && !Native.GetWindowRect(window, out r)) return Rectangle.Empty;
            return Rectangle.Intersect(Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom), SystemInformation.VirtualScreen);
        }

        public void Dispose() { SelectObject(_dc, _old); DeleteObject(_dib); DeleteDC(_dc); }

        [StructLayout(LayoutKind.Sequential)] private struct BITMAPINFOHEADER { public int Size, Width, Height; public short Planes, Bits; public int Compression, ImageSize, X, Y, Used, Important; }
        [StructLayout(LayoutKind.Sequential)] private struct CURSORINFO { public int Size, Flags; public IntPtr Cursor; public int X, Y; }
        [StructLayout(LayoutKind.Sequential)] private struct ICONINFO { public int Icon, HotX, HotY; public IntPtr Mask, Color; }
        [DllImport("gdi32.dll")] private static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll")] private static extern IntPtr CreateDIBSection(IntPtr dc, ref BITMAPINFOHEADER head, int usage, out IntPtr bits, IntPtr section, int offset);
        [DllImport("gdi32.dll")] private static extern IntPtr SelectObject(IntPtr dc, IntPtr o);
        [DllImport("gdi32.dll")] private static extern bool DeleteObject(IntPtr o);
        [DllImport("gdi32.dll")] private static extern bool DeleteDC(IntPtr dc);
        [DllImport("gdi32.dll")] private static extern int SetStretchBltMode(IntPtr dc, int mode);
        [DllImport("gdi32.dll")] private static extern bool GdiFlush();
        [DllImport("gdi32.dll")] private static extern bool BitBlt(IntPtr to, int x, int y, int w, int h, IntPtr from, int fx, int fy, int how);
        [DllImport("gdi32.dll")] private static extern bool StretchBlt(IntPtr to, int x, int y, int w, int h, IntPtr from, int fx, int fy, int fw, int fh, int how);
        [DllImport("user32.dll")] private static extern IntPtr GetDC(IntPtr window);
        [DllImport("user32.dll")] private static extern int ReleaseDC(IntPtr window, IntPtr dc);
        [DllImport("user32.dll")] private static extern bool GetCursorInfo(ref CURSORINFO c);
        [DllImport("user32.dll")] private static extern bool GetIconInfo(IntPtr icon, out ICONINFO i);
        [DllImport("user32.dll")] private static extern bool DrawIconEx(IntPtr dc, int x, int y, IntPtr icon, int w, int h, int step, IntPtr brush, int flags);
        [DllImport("dwmapi.dll")] private static extern int DwmGetWindowAttribute(IntPtr window, int what, out Native.RECT value, int size);
    }

    /// <summary>Eine laufende Aufnahme mit eigenem Thread für Bild und Ton.</summary>
    internal sealed unsafe class RecordJob
    {
        private const int Rate = 48000;
        private readonly Stopwatch _clock = new Stopwatch();
        private readonly ManualResetEvent _stop = new ManualResetEvent(false);
        private readonly Thread _picture;
        private Thread _tone;
        private readonly IntPtr _window; private readonly bool _gif, _sound, _pointer;
        private readonly string _temp;
        private Rectangle _area;
        private MovieWriter _movie;

        public readonly string File;
        public volatile Exception Broken;
        public volatile bool HasSound, Gone;
        /// <summary>false: verwerfen.</summary>
        public bool Ended;
        public TimeSpan Time => _clock.Elapsed;
        public Rectangle Now => _area;

        public RecordJob(Rectangle area, IntPtr window, bool gif, bool sound, bool pointer, string file)
        {
            _area = area; _window = window; _gif = gif; _sound = sound; _pointer = pointer; File = file;
            _temp = Path.Combine(Path.GetDirectoryName(file), "~" + Path.GetFileName(file)); // die Endung braucht Windows, um das Format zu erkennen
            _clock.Start();
            _picture = new Thread(Run) { IsBackground = true, Name = "Aufnahme", Priority = ThreadPriority.AboveNormal };
            _picture.SetApartmentState(ApartmentState.MTA);
            _picture.Start();
        }

        public void Stop()
        {
            _stop.Set();
            _picture.Join();
            try { if (Ended && Broken == null) System.IO.File.Move(_temp, File, true); else System.IO.File.Delete(_temp); }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { Broken = Broken ?? ex; }
        }

        internal static Size Fit(Size s, int most, bool even)
        {
            double f = Math.Min(1, most / (double)Math.Max(s.Width, s.Height));
            int w = Math.Max(16, (int)Math.Round(s.Width * f)), h = Math.Max(16, (int)Math.Round(s.Height * f));
            return even ? new Size(w & ~1, h & ~1) : new Size(w, h);
        }

        private void Run()
        {
            try { if (_gif) Gif(); else Movie(); }
            catch (Exception ex) when (ex is COMException || ex is IOException || ex is UnauthorizedAccessException || ex is DllNotFoundException || ex is EntryPointNotFoundException || ex is ArgumentException) { Broken = ex; }
        }

        /// <summary>Folgt einem Fenster, wenn es verschoben wird.</summary>
        private void Follow()
        {
            if (_window == IntPtr.Zero) return;
            Rectangle r = Capture1.FrameOf(_window);
            Native.GetWindowThreadProcessId(_window, out int process);
            if (process == 0) { Gone = true; return; }
            if (r.IsEmpty || Native.IsIconic(_window)) return;
            _area = new Rectangle(r.Location, _area.Size); // die Größe bleibt wie zu Beginn
        }

        private void Movie()
        {
            Size size = Fit(_area.Size, 3840, true);
            var from = _area.Size;
            if (size.Width == (from.Width & ~1) && size.Height == (from.Height & ~1)) _area.Size = size; // nicht wegen einer Zeile alles strecken
            WinRt.Check(MovieWriter.MFStartup(0x20070, 0));
            try
            {
                Loopback ear = null;
                if (_sound) try { ear = new Loopback(Rate); } catch (Exception ex) when (ex is COMException || ex is InvalidCastException || ex is TypeLoadException) { Debug.WriteLine(ex.Message); }
                using (var shot = new Capture1(size.Width, size.Height, _pointer))
                using (_movie = new MovieWriter(_temp, size, 30, ear == null ? 0 : Rate))
                {
                    HasSound = ear != null;
                    try
                    {
                        _clock.Restart();
                        if (ear != null) { _tone = new Thread(() => Tone(ear)) { IsBackground = true, Name = "PC-Ton", Priority = ThreadPriority.AboveNormal }; _tone.SetApartmentState(ApartmentState.MTA); _tone.Start(); }
                        long last = -1;
                        for (long n = 0; ; n++)
                        {
                            Follow();
                            shot.Take(_area);
                            long at = Math.Max(last + 1000, _clock.Elapsed.Ticks);
                            try { _movie.Picture(shot.Bits, at, 333333); }
                            catch (COMException ex) when (n > 30) { ErrorLog.Write(ex); Gone = true; break; } // etwa Platte voll: behalten, was schon da ist
                            last = at;
                            long due = (n + 1) * 333333 - _clock.Elapsed.Ticks;
                            if (due < 0) n = _clock.Elapsed.Ticks / 333333; // Rechner kommt nicht mit: lieber Bilder auslassen als hinterherhinken
                            if (_stop.WaitOne(due > 0 ? (int)(due / 10000) : 0) || Broken != null) break;
                        }
                    }
                    finally
                    {
                        // Erst wenn der Ton-Thread fertig ist, darf der Schreiber weg, auch nach einem Fehler.
                        _clock.Stop();
                        _stop.Set();
                        _tone?.Join();
                        ear?.Dispose();
                    }
                    _movie.Finish();
                }
            }
            finally { MovieWriter.MFShutdown(); }
        }

        /// <summary>Spielt nichts, liefert Windows auch nichts; die Lücke füllt Stille, sonst liefen Bild und Ton auseinander.</summary>
        private void Tone(Loopback ear)
        {
            long written = 0;
            var quiet = new byte[Rate / 10 * 4];
            void Put(byte* data, int frames) { _movie.Sound(data, frames * 4, written * 10000000 / Rate, frames * 10000000L / Rate); written += frames; }
            try
            {
                ear.Start();
                while (true)
                {
                    bool end = _stop.WaitOne(8);
                    while (ear.Next(out byte* data, out int frames, out bool silent))
                    {
                        long ahead = written - _clock.Elapsed.Ticks * Rate / 10000000;
                        if (ahead < Rate / 4) { if (silent) fixed (byte* q = quiet) for (int left = frames; left > 0; left -= Rate / 10) Put(q, Math.Min(left, Rate / 10)); else Put(data, frames); }
                        ear.Done(frames);
                    }
                    long behind = _clock.Elapsed.Ticks * Rate / 10000000 - written;
                    if (behind > Rate / 8) fixed (byte* q = quiet) for (long left = behind - Rate / 20; left > 0; left -= Rate / 10) Put(q, (int)Math.Min(left, Rate / 10));
                    if (end) return;
                }
            }
            catch (COMException ex) { Debug.WriteLine(ex.Message); HasSound = false; } // Ausgabegerät abgezogen: ohne Ton weiter
        }

        private void Gif()
        {
            Size size = Fit(_area.Size, 800, false);
            using (var shot = new Capture1(size.Width, size.Height, _pointer))
            using (var file = System.IO.File.Create(_temp))
            using (var gif = new GifWriter(file, size.Width, size.Height))
            {
                _clock.Restart();
                for (int n = 0; ; n++)
                {
                    Follow();
                    shot.Take(_area);
                    gif.Add(shot.Bits, _clock.ElapsedMilliseconds);
                    long due = (n + 1) * 100L - _clock.ElapsedMilliseconds;
                    if (due < 0) n = (int)(_clock.ElapsedMilliseconds / 100);
                    if (_stop.WaitOne((int)Math.Max(0, due))) break;
                }
                _clock.Stop();
                gif.Finish(_clock.ElapsedMilliseconds);
            }
        }
    }

    /// <summary>Was gerade aus den Lautsprechern kommt (WASAPI Loopback), umgerechnet auf 16 Bit Stereo. Kein Mikrofon.</summary>
    internal sealed unsafe class Loopback : IDisposable
    {
        private IntPtr _client, _capture;

        public Loopback(int rate)
        {
            IntPtr all = IntPtr.Zero, device = IntPtr.Zero;
            try
            {
                Guid cls = new Guid("BCDE0395-E52F-467C-8E3D-C4579291692E"), iid = new Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), client = new Guid("1CB9AD4C-DBFA-4C32-B178-C2F568A703B2"), capture = new Guid("C8ADBD64-E71E-48A0-A4DE-185C395CD317");
                WinRt.Check(CoCreateInstance(ref cls, IntPtr.Zero, 1, ref iid, out all));
                WinRt.Check(((delegate* unmanaged[Stdcall]<IntPtr, int, int, IntPtr*, int>)WinRt.Slot(all, 4))(all, 0, 0, &device));
                fixed (IntPtr* c = &_client) WinRt.Check(((delegate* unmanaged[Stdcall]<IntPtr, Guid*, int, IntPtr, IntPtr*, int>)WinRt.Slot(device, 3))(device, &client, 1, IntPtr.Zero, c));
                var format = stackalloc byte[18]; // WAVEFORMATEX
                *(short*)format = 1; *(short*)(format + 2) = 2; *(int*)(format + 4) = rate; *(int*)(format + 8) = rate * 4; *(short*)(format + 12) = 4; *(short*)(format + 14) = 16; *(short*)(format + 16) = 0;
                // LOOPBACK, AUTOCONVERTPCM und ordentliche Umrechnung; halbe Sekunde Puffer
                WinRt.Check(((delegate* unmanaged[Stdcall]<IntPtr, int, uint, long, long, byte*, IntPtr, int>)WinRt.Slot(_client, 3))(_client, 0, 0x00020000u | 0x80000000u | 0x08000000u, 5000000, 0, format, IntPtr.Zero));
                fixed (IntPtr* c = &_capture) WinRt.Check(((delegate* unmanaged[Stdcall]<IntPtr, Guid*, IntPtr*, int>)WinRt.Slot(_client, 14))(_client, &capture, c));
            }
            catch { Dispose(); throw; }
            finally { WinRt.Release(ref device); WinRt.Release(ref all); }
        }

        public void Start() { WinRt.Check(((delegate* unmanaged[Stdcall]<IntPtr, int>)WinRt.Slot(_client, 10))(_client)); }

        public bool Next(out byte* data, out int frames, out bool silent)
        {
            byte* d; int n = 0, flags = 0;
            data = null; frames = 0; silent = false;
            WinRt.Check(((delegate* unmanaged[Stdcall]<IntPtr, int*, int>)WinRt.Slot(_capture, 5))(_capture, &n));
            if (n == 0) return false;
            WinRt.Check(((delegate* unmanaged[Stdcall]<IntPtr, byte**, int*, int*, long*, long*, int>)WinRt.Slot(_capture, 3))(_capture, &d, &n, &flags, null, null));
            data = d; frames = n; silent = (flags & 2) != 0;
            return n > 0;
        }
        public void Done(int frames) { ((delegate* unmanaged[Stdcall]<IntPtr, int, int>)WinRt.Slot(_capture, 4))(_capture, frames); }

        public void Dispose()
        {
            if (_client != IntPtr.Zero) ((delegate* unmanaged[Stdcall]<IntPtr, int>)WinRt.Slot(_client, 11))(_client);
            WinRt.Release(ref _capture); WinRt.Release(ref _client);
        }
        [DllImport("ole32.dll")] private static extern int CoCreateInstance(ref Guid cls, IntPtr outer, int context, ref Guid iid, out IntPtr result);
    }

    /// <summary>MP4 mit den Werkzeugen von Windows (IMFSinkWriter). Bild und Ton kommen aus zwei Threads.</summary>
    internal sealed unsafe class MovieWriter : IDisposable
    {
        private readonly Size _size;
        private readonly object _gate = new object();
        private IntPtr _writer;
        private readonly int _picture, _sound = -1;

        private static Guid Sub(int code) { return new Guid(code, 0, 0x10, 0x80, 0, 0, 0xAA, 0, 0x38, 0x9B, 0x71); }
        private static readonly Guid Major = new Guid("48eba18e-f8c9-4687-bf11-0a74c9f96a8f"), Subtype = new Guid("f7e34c9a-42e8-4714-b74b-cb29d72c35e5"), Bitrate = new Guid("20332624-fb0d-4d9e-bd0d-cbf6786c102e"), Interlace = new Guid("e2724bb8-e676-4806-b4b2-a8d6efb44ccd"),
            FrameSize = new Guid("1652c33d-d6b2-4012-b834-72030849a37d"), FrameRate = new Guid("c459a2e8-3d2c-4e44-b132-fee5156c7bb0"), Aspect = new Guid("c6376a1e-8d0a-4027-be45-6d9a0ad39bb6"), Stride = new Guid("644b4e48-1e02-4516-b0eb-c01ca9d49ac6"),
            Channels = new Guid("37e48bf5-645e-4c5b-89de-ada9e29b696a"), PerSecond = new Guid("5faeeae7-0290-4c31-9e8a-c534f68d9dba"), Bytes = new Guid("1aab75c8-cfef-451c-ab95-ac034b8e1731"), Align = new Guid("322de230-9eeb-43bd-ab7a-ff412251541d"), Depth = new Guid("f2deb57f-40fa-4764-aa33-ed4f2d1ff669"),
            Hardware = new Guid("a634a91c-822b-41b9-a494-4de4643612b0");

        public MovieWriter(string file, Size size, int fps, int soundRate)
        {
            _size = size;
            IntPtr settings = IntPtr.Zero;
            try
            {
                WinRt.Check(MFCreateAttributes(out settings, 1));
                Set(settings, Hardware, 1);
                int result = MFCreateSinkWriterFromURL(file, IntPtr.Zero, settings, out _writer);
                WinRt.Check(result);
                int bits = (int)Math.Max(1500000, Math.Min(24000000, size.Width * (long)size.Height * 5)); // Schrift soll lesbar bleiben
                _picture = Stream(t => { Set(t, Subtype, Sub(0x34363248)); Set(t, Bitrate, bits); Picture1(t, fps); }, t => { Set(t, Subtype, Sub(22)); Set(t, Stride, size.Width * 4); Picture1(t, fps); }, 0x73646976);
                if (soundRate > 0) _sound = Stream(t => { Set(t, Subtype, Sub(0x1610)); Set(t, Bytes, 20000); Sound1(t, soundRate); }, t => { Set(t, Subtype, Sub(1)); Set(t, Bytes, soundRate * 4); Set(t, Align, 4); Sound1(t, soundRate); }, 0x73647561);
                WinRt.Check(((delegate* unmanaged[Stdcall]<IntPtr, int>)WinRt.Slot(_writer, 5))(_writer));
            }
            catch { Dispose(); throw; }
            finally { WinRt.Release(ref settings); }
        }

        private void Picture1(IntPtr t, int fps) { Set(t, Interlace, 2); Set(t, FrameSize, _size.Width, _size.Height); Set(t, FrameRate, fps, 1); Set(t, Aspect, 1, 1); }
        private static void Sound1(IntPtr t, int rate) { Set(t, Channels, 2); Set(t, PerSecond, rate); Set(t, Depth, 16); }

        private int Stream(Action<IntPtr> output, Action<IntPtr> input, int kind)
        {
            IntPtr a = IntPtr.Zero, b = IntPtr.Zero;
            try
            {
                WinRt.Check(MFCreateMediaType(out a)); Set(a, Major, Sub(kind)); output(a);
                WinRt.Check(MFCreateMediaType(out b)); Set(b, Major, Sub(kind)); input(b);
                int index = 0;
                WinRt.Check(((delegate* unmanaged[Stdcall]<IntPtr, IntPtr, int*, int>)WinRt.Slot(_writer, 3))(_writer, a, &index));
                WinRt.Check(((delegate* unmanaged[Stdcall]<IntPtr, int, IntPtr, IntPtr, int>)WinRt.Slot(_writer, 4))(_writer, index, b, IntPtr.Zero));
                return index;
            }
            finally { WinRt.Release(ref a); WinRt.Release(ref b); }
        }

        private static void Set(IntPtr o, Guid key, int value) { WinRt.Check(((delegate* unmanaged[Stdcall]<IntPtr, Guid*, int, int>)WinRt.Slot(o, 21))(o, &key, value)); }
        private static void Set(IntPtr o, Guid key, int high, int low) { WinRt.Check(((delegate* unmanaged[Stdcall]<IntPtr, Guid*, ulong, int>)WinRt.Slot(o, 22))(o, &key, (ulong)(uint)high << 32 | (uint)low)); }
        private static void Set(IntPtr o, Guid key, Guid value) { WinRt.Check(((delegate* unmanaged[Stdcall]<IntPtr, Guid*, Guid*, int>)WinRt.Slot(o, 24))(o, &key, &value)); }

        public void Picture(byte* bits, long at, long length) { Write(_picture, bits, _size.Width * _size.Height * 4, at, length); }
        public void Sound(byte* data, int bytes, long at, long length) { if (_sound >= 0) Write(_sound, data, bytes, at, length); }

        private void Write(int stream, byte* data, int bytes, long at, long length)
        {
            IntPtr buffer = IntPtr.Zero, sample = IntPtr.Zero;
            try
            {
                WinRt.Check(MFCreateMemoryBuffer(bytes, out buffer));
                byte* to;
                WinRt.Check(((delegate* unmanaged[Stdcall]<IntPtr, byte**, int*, int*, int>)WinRt.Slot(buffer, 3))(buffer, &to, null, null));
                Buffer.MemoryCopy(data, to, bytes, bytes);
                ((delegate* unmanaged[Stdcall]<IntPtr, int>)WinRt.Slot(buffer, 4))(buffer);
                WinRt.Check(((delegate* unmanaged[Stdcall]<IntPtr, int, int>)WinRt.Slot(buffer, 6))(buffer, bytes));
                WinRt.Check(MFCreateSample(out sample));
                WinRt.Check(((delegate* unmanaged[Stdcall]<IntPtr, IntPtr, int>)WinRt.Slot(sample, 42))(sample, buffer));
                WinRt.Check(((delegate* unmanaged[Stdcall]<IntPtr, long, int>)WinRt.Slot(sample, 36))(sample, at));
                WinRt.Check(((delegate* unmanaged[Stdcall]<IntPtr, long, int>)WinRt.Slot(sample, 38))(sample, length));
                WinRt.Check(((delegate* unmanaged[Stdcall]<IntPtr, int, IntPtr, int>)WinRt.Slot(_writer, 6))(_writer, stream, sample));
            }
            finally { WinRt.Release(ref sample); WinRt.Release(ref buffer); }
        }

        /// <summary>Schreibt das Inhaltsverzeichnis; ohne es ist die Datei nicht abspielbar.</summary>
        public void Finish() { WinRt.Check(((delegate* unmanaged[Stdcall]<IntPtr, int>)WinRt.Slot(_writer, 11))(_writer)); }
        public void Dispose() { lock (_gate) WinRt.Release(ref _writer); }

        [DllImport("mfplat.dll")] public static extern int MFStartup(int version, int flags);
        [DllImport("mfplat.dll")] public static extern int MFShutdown();
        [DllImport("mfplat.dll")] private static extern int MFCreateAttributes(out IntPtr result, int size);
        [DllImport("mfplat.dll")] private static extern int MFCreateMediaType(out IntPtr result);
        [DllImport("mfplat.dll")] private static extern int MFCreateSample(out IntPtr result);
        [DllImport("mfplat.dll")] private static extern int MFCreateMemoryBuffer(int size, out IntPtr result);
        [DllImport("mfreadwrite.dll", CharSet = CharSet.Unicode)] private static extern int MFCreateSinkWriterFromURL(string file, IntPtr stream, IntPtr settings, out IntPtr writer);
    }

    /// <summary>
    /// Bewegtes GIF, geschrieben während der Aufnahme. Je Bild eine eigene Palette aus den geänderten Punkten; Unverändertes bleibt durchsichtig,
    /// deshalb bleiben auch lange Aufnahmen klein.
    /// </summary>
    internal sealed unsafe class GifWriter : IDisposable
    {
        private readonly Stream _to;
        private readonly int _width, _height;
        private readonly uint[] _last;
        private byte[] _held;                  // fertiges Bild, dessen Dauer noch offen ist
        private long _heldAt;

        public GifWriter(Stream to, int width, int height)
        {
            _to = to; _width = width; _height = height; _last = new uint[width * height];
            Text("GIF89a"); Short(width); Short(height); _to.Write(new byte[] { 0x70, 0, 0 });
            _to.Write(new byte[] { 0x21, 0xFF, 11 }); Text("NETSCAPE2.0"); _to.Write(new byte[] { 3, 1, 0, 0, 0 }); // endlos wiederholen
        }
        private void Text(string s) { foreach (char c in s) _to.WriteByte((byte)c); }
        private void Short(int v) { _to.WriteByte((byte)v); _to.WriteByte((byte)(v >> 8)); }

        public void Add(byte* bits, long ms)
        {
            var now = (uint*)bits;
            int left = _width, top = _height, right = -1, bottom = -1;
            bool first = _held == null && _heldAt == 0 && _started == false;
            for (int y = 0, i = 0; y < _height; y++)
                for (int x = 0; x < _width; x++, i++)
                    if (first || (now[i] & 0xFFFFFF) != _last[i]) { if (x < left) left = x; if (x > right) right = x; if (y < top) top = y; bottom = y; }
            if (right < 0) return;
            Flush(ms);
            _started = true;
            int w = right - left + 1, h = bottom - top + 1;
            var count = new int[32768];
            for (int y = top; y <= bottom; y++) for (int x = left, i = y * _width + left; x <= right; x++, i++) if (first || (now[i] & 0xFFFFFF) != _last[i]) count[Cell(now[i])]++;
            uint[] palette = Colors(count, 255);
            var map = new short[32768]; Array.Fill(map, (short)-1);
            var index = new byte[w * h];
            for (int y = top, n = 0; y <= bottom; y++)
                for (int x = left, i = y * _width + left; x <= right; x++, i++, n++)
                {
                    uint c = now[i] & 0xFFFFFF;
                    if (!first && c == _last[i]) { index[n] = 255; continue; }
                    int cell = Cell(c);
                    if (map[cell] < 0) map[cell] = (short)Nearest(palette, c);
                    index[n] = (byte)map[cell];
                    _last[i] = c;
                }
            using (var m = new MemoryStream())
            {
                void S(int v) { m.WriteByte((byte)v); m.WriteByte((byte)(v >> 8)); }
                m.WriteByte(0x2C); S(left); S(top); S(w); S(h); m.WriteByte(0x87); // eigene Palette mit 256 Farben
                for (int i = 0; i < 256; i++) { uint c = i < palette.Length ? palette[i] : 0; m.WriteByte((byte)(c >> 16)); m.WriteByte((byte)(c >> 8)); m.WriteByte((byte)c); }
                Lzw(m, index);
                _held = m.ToArray(); _heldAt = ms;
            }
        }
        private bool _started;

        private void Flush(long until)
        {
            if (_held == null) return;
            int hundredths = (int)Math.Max(2, Math.Min(65000, (until + 5) / 10 - (_heldAt + 5) / 10));
            _to.Write(new byte[] { 0x21, 0xF9, 4, 0x05 }); Short(hundredths); _to.WriteByte(255); _to.WriteByte(0); // stehen lassen, Farbe 255 ist durchsichtig
            _to.Write(_held);
            _held = null;
        }

        public void Finish(long ms) { Flush(ms); _to.WriteByte(0x3B); _to.Flush(); }
        public void Dispose() { }

        private static int Cell(uint c) { return (int)(c >> 9 & 0x7C00 | c >> 6 & 0x3E0 | c >> 3 & 0x1F); }
        private static int Nearest(uint[] palette, uint c)
        {
            int r = (int)(c >> 16 & 255), g = (int)(c >> 8 & 255), b = (int)(c & 255), best = 0, near = int.MaxValue;
            for (int i = 0; i < palette.Length; i++)
            {
                int dr = r - (int)(palette[i] >> 16 & 255), dg = g - (int)(palette[i] >> 8 & 255), db = b - (int)(palette[i] & 255), d = 3 * dr * dr + 6 * dg * dg + db * db;
                if (d < near) { near = d; best = i; }
            }
            return best;
        }

        /// <summary>Median Cut: die vollste und breiteste Kiste immer weiter teilen.</summary>
        internal static uint[] Colors(int[] count, int most)
        {
            var used = new List<int>();
            for (int i = 0; i < count.Length; i++) if (count[i] > 0) used.Add(i);
            int[] cells = used.ToArray();
            int Part(int cell, int axis) => axis == 0 ? cell >> 10 : axis == 1 ? cell >> 5 & 31 : cell & 31;
            (int Start, int Length, int Axis, long Weight) Box(int start, int length)
            {
                int axis = 0, wide = -1; long total = 0;
                for (int a = 0; a < 3; a++)
                {
                    int low = 31, high = 0;
                    for (int i = start; i < start + length; i++) { int v = Part(cells[i], a); if (v < low) low = v; if (v > high) high = v; }
                    if (high - low > wide) { wide = high - low; axis = a; }
                }
                for (int i = start; i < start + length; i++) total += count[cells[i]];
                return (start, length, axis, wide <= 0 ? 0 : (long)(Math.Pow(total, 0.5) * wide * 1000));
            }
            var boxes = new List<(int Start, int Length, int Axis, long Weight)> { Box(0, cells.Length) };
            while (boxes.Count < most)
            {
                int at = -1; long best = 0;
                for (int i = 0; i < boxes.Count; i++) if (boxes[i].Length > 1 && boxes[i].Weight > best) { best = boxes[i].Weight; at = i; }
                if (at < 0) break;
                var b = boxes[at];
                Array.Sort(cells, b.Start, b.Length, Comparer<int>.Create((p, q) => Part(p, b.Axis).CompareTo(Part(q, b.Axis))));
                long half = 0, sum = 0;
                for (int i = b.Start; i < b.Start + b.Length; i++) half += count[cells[i]];
                half /= 2;
                int cut = b.Start;
                while (cut < b.Start + b.Length - 1) { sum += count[cells[cut++]]; if (sum >= half) break; }
                boxes[at] = Box(b.Start, cut - b.Start);
                boxes.Add(Box(cut, b.Start + b.Length - cut));
            }
            return boxes.Select(b =>
            {
                long r = 0, g = 0, l = 0, n = 0;
                for (int i = b.Start; i < b.Start + b.Length; i++) { int c = cells[i], k = count[c]; r += (long)(c >> 10) * k; g += (long)(c >> 5 & 31) * k; l += (long)(c & 31) * k; n += k; }
                uint To(long v) => n == 0 ? 0 : (uint)((v * 255 + n * 31 / 2) / (n * 31));
                return To(r) << 16 | To(g) << 8 | To(l);
            }).ToArray();
        }

        internal static void Lzw(Stream to, byte[] data)
        {
            to.WriteByte(8);
            var block = new byte[256]; int filled = 0; uint hold = 0; int bits = 0;
            void Byte(byte b) { block[++filled] = b; if (filled == 255) { block[0] = 255; to.Write(block, 0, 256); filled = 0; } }
            void Code(int code, int size) { hold |= (uint)code << bits; bits += size; while (bits >= 8) { Byte((byte)hold); hold >>= 8; bits -= 8; } }
            const int Size = 5003;
            var keys = new int[Size]; var values = new short[Size];
            Array.Fill(keys, -1);
            int width = 9, next = 258, prefix = -1;
            Code(256, width);
            foreach (byte b in data)
            {
                if (prefix < 0) { prefix = b; continue; }
                int key = prefix << 8 | b, h = (b << 4 ^ prefix) % Size;
                while (keys[h] >= 0 && keys[h] != key) h = h == 0 ? Size - 1 : h - 1;
                if (keys[h] == key) { prefix = values[h]; continue; }
                Code(prefix, width);
                if (next < 4096) { keys[h] = key; values[h] = (short)next; if (next == 1 << width && width < 12) width++; next++; }
                else { Code(256, width); Array.Fill(keys, -1); width = 9; next = 258; }
                prefix = b;
            }
            if (prefix >= 0) Code(prefix, width);
            Code(257, width);
            if (bits > 0) Byte((byte)hold);
            if (filled > 0) { block[0] = (byte)filled; to.Write(block, 0, filled + 1); }
            to.WriteByte(0);
        }
    }
}
