using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;
using static GirAncora.Gadgets;

namespace GirAncora
{
    /// <summary>Text vom Bildschirm lesen, Fenster durchsichtig machen, virtuelle Desktops.</summary>
    internal static class DesktopTools
    {
        public const string ReadText = "ReadText", Glass = "SeeThrough", Desktops = "Desktops";
        internal static readonly Gadget[] Gadgets =
        {
            new Gadget { Action = ReadText, Feature = Features.Helpers, Name = () => L.T("ReadText"), Rgb = 0x8A3FC0, Group = 2, Open = () => RegionForm.Pick(L.T("ReadTextHint"), TextReader.Read),
                Draw = (g, pen, brush) => { foreach (int x in new[] { -1, 1 }) foreach (int y in new[] { -1, 1 }) g.DrawLines(pen, new[] { P(x * 27, y * 14), P(x * 27, y * 26), P(x * 14, y * 26) }); g.DrawLine(pen, -13, -11, 13, -11); g.DrawLine(pen, 0, -11, 0, 14); } },
            new Gadget { Action = Glass, Feature = Features.Helpers, Name = () => L.T("SeeThrough"), Rgb = 0x3A5FCD, Group = 2, Open = GlassForm.Open,
                Draw = (g, pen, brush) => { g.DrawRectangle(pen, -27, -24, 36, 32); g.DrawRectangle(pen, -9, -8, 36, 32); } },
            new Gadget { Action = Desktops, Feature = Features.Desktops, Name = () => L.T("Desktops"), Rgb = 0x2B6CC4, Group = 2, Ring = VirtualDesktops.Ring, Live = () => VirtualDesktops.Now?.Name,
                Draw = (g, pen, brush) => { g.DrawRectangle(pen, -27, -22, 24, 18); g.DrawRectangle(pen, 3, -22, 24, 18); g.DrawRectangle(pen, -27, 4, 24, 18); g.FillRectangle(brush, 3, 4, 24, 18); } }
        };
    }

    // ---------------------------------------------------------------------- Bereich wählen

    /// <summary>Eingefrorenes Bild aller Monitore; ein aufgezogenes Rechteck geht als Bild an den Aufrufer.</summary>
    internal sealed class RegionForm : Form
    {
        private static bool _busy;
        private readonly Bitmap _screen;
        private readonly string _hint;
        private readonly Action<Bitmap> _done;
        private Point? _from;
        private Rectangle _now;

        public static void Pick(string hint, Action<Bitmap> done)
        {
            if (_busy) return;
            _busy = true;
            try { new RegionForm(hint, done).Show(); }
            catch (System.ComponentModel.Win32Exception) { _busy = false; } // gesperrter Bildschirm: nichts aufzunehmen
        }

        /// <summary>Nur das Rechteck in Bildschirmkoordinaten; leer nach Abbruch.</summary>
        public static void PickArea(string hint, Action<Rectangle> done)
        {
            if (_busy) { done(Rectangle.Empty); return; }
            _busy = true;
            try { new RegionForm(hint, null) { _area = done }.Show(); }
            catch (System.ComponentModel.Win32Exception) { _busy = false; done(Rectangle.Empty); }
        }

        private Action<Rectangle> _area;
        private Rectangle _chosen;

        private RegionForm(string hint, Action<Bitmap> done)
        {
            _hint = hint; _done = done;
            Rectangle all = SystemInformation.VirtualScreen;
            _screen = new Bitmap(all.Width, all.Height, PixelFormat.Format32bppRgb);
            using (Graphics g = Graphics.FromImage(_screen)) g.CopyFromScreen(all.Location, Point.Empty, all.Size);
            Text = hint; AccessibleName = hint;
            AutoScaleMode = AutoScaleMode.None; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual;
            Bounds = all; DoubleBuffered = true; KeyPreview = true; Cursor = Cursors.Cross;
            FormClosed += (s, e) => { _busy = false; _screen.Dispose(); Dispose(); _area?.Invoke(_chosen); };
            Shown += (s, e) => { Bounds = all; Native.ForceForeground(Handle); };
        }

        protected override void OnPaintBackground(PaintEventArgs e) { }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.DrawImage(_screen, e.ClipRectangle, e.ClipRectangle, GraphicsUnit.Pixel);
            using (var dark = new SolidBrush(Color.FromArgb(110, Color.Black))) using (var outside = new Region(ClientRectangle)) { if (!_now.IsEmpty) outside.Exclude(_now); g.FillRegion(dark, outside); }
            if (!_now.IsEmpty) using (var pen = new Pen(ThemedControls.Current?.Accent ?? Color.White, 2)) g.DrawRectangle(pen, _now);
            else
            {
                Rectangle screen = Screen.FromPoint(Cursor.Position).Bounds; screen.Offset(-Left, -Top);
                float u = Native.ScaleAt(Cursor.Position);
                using (var font = new Font("Segoe UI", 17 * u, FontStyle.Bold, GraphicsUnit.Pixel)) using (var f = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center }) g.DrawString(_hint, font, Brushes.White, screen, f);
            }
        }

        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); if (e.Button == MouseButtons.Left) _from = e.Location; else Close(); }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!(_from is Point a)) return;
            _now = Rectangle.FromLTRB(Math.Min(a.X, e.X), Math.Min(a.Y, e.Y), Math.Max(a.X, e.X), Math.Max(a.Y, e.Y));
            Invalidate();
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (_from == null) return;
            var area = Rectangle.Intersect(_now, new Rectangle(Point.Empty, _screen.Size));
            if (area.Width < 6 || area.Height < 6) { _from = null; _now = Rectangle.Empty; Invalidate(); return; }
            if (_area != null) { _chosen = area; _chosen.Offset(Location); Close(); return; }
            Bitmap part = _screen.Clone(area, PixelFormat.Format32bppArgb);
            Close();
            _done(part);
        }
        protected override void OnKeyDown(KeyEventArgs e) { base.OnKeyDown(e); if (e.KeyCode == Keys.Escape) Close(); }
    }

    // ---------------------------------------------------------------------- Texterkennung

    /// <summary>Texterkennung von Windows (Windows.Media.Ocr). Das Bild bleibt im Arbeitsspeicher und auf diesem PC.</summary>
    internal static unsafe class TextReader
    {
        public static void Read(Bitmap picture)
        {
            Task.Run(() => { using (picture) return Recognize(picture); }).ContinueWith(t => Helpers.Ui?.Post(_ =>
            {
                string text = t.IsFaulted ? null : t.Result;
                if (t.IsFaulted) { System.Diagnostics.Debug.WriteLine(t.Exception?.InnerException?.Message); Helpers.Say(L.T("ReadTextFailed"), 6); return; }
                if (string.IsNullOrWhiteSpace(text)) { Helpers.Say(L.T("ReadTextNone"), 4); return; }
                try { Clipboard.SetText(text); } catch (ExternalException) { return; }
                Helpers.Say(L.T("ReadTextDone", text.Length > 60 ? text.Substring(0, 60).Replace("\r\n", " ") + "…" : text.Replace("\r\n", " ")), 4);
            }, null));
        }

        internal static string Recognize(Bitmap source) { return Recognize(source, null); }
        /// <summary>words: bekommt jedes Wort mit seinem Platz in Bildpunkten von source.</summary>
        internal static string Recognize(Bitmap source, List<PdfPages.Word> words)
        {
            // Kleine Schrift erkennt Windows doppelt so groß deutlich besser.
            int most = words == null ? 2600 : 4000, k = Math.Max(source.Width, source.Height) * 2 <= most ? 2 : 1;
            float fit = Math.Min(k, most / (float)Math.Max(source.Width, source.Height));
            int w = Math.Max(40, (int)(source.Width * fit)), h = Math.Max(40, (int)(source.Height * fit));
            IntPtr engines = IntPtr.Zero, engine = IntPtr.Zero, buffer = IntPtr.Zero, soft = IntPtr.Zero, result = IntPtr.Zero, lines = IntPtr.Zero;
            try
            {
                engines = WinRt.Factory("Windows.Media.Ocr.OcrEngine", new Guid("5BFFA85A-3384-3540-9940-699120D428A8"));
                engine = WinRt.Call(engines, 10); // TryCreateFromUserProfileLanguages
                if (engine == IntPtr.Zero) throw new InvalidOperationException("OCR");
                using (var picture = new Bitmap(w, h, PixelFormat.Format32bppArgb))
                {
                    using (Graphics g = Graphics.FromImage(picture)) { g.Clear(Color.White); g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic; g.DrawImage(source, 0, 0, source.Width * fit, source.Height * fit); }
                    BitmapData data = picture.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
                    try { buffer = BufferOf((byte*)data.Scan0, data.Stride, w * 4, h); } finally { picture.UnlockBits(data); }
                }
                IntPtr bitmaps = WinRt.Factory("Windows.Graphics.Imaging.SoftwareBitmap", new Guid("DF0385DB-672F-4A9D-806E-C2442F343E86"));
                try { IntPtr made; WinRt.Check(((delegate* unmanaged[Stdcall]<IntPtr, IntPtr, int, int, int, IntPtr*, int>)WinRt.Slot(bitmaps, 9))(bitmaps, buffer, 87, w, h, &made)); soft = made; } // CreateCopyFromBuffer, Bgra8
                finally { WinRt.Release(ref bitmaps); }
                IntPtr operation; WinRt.Check(((delegate* unmanaged[Stdcall]<IntPtr, IntPtr, IntPtr*, int>)WinRt.Slot(engine, 6))(engine, soft, &operation)); // RecognizeAsync
                result = WinRt.Await(operation, 20000);
                lines = WinRt.Call(result, 6);
                uint count = 0; WinRt.Check(((delegate* unmanaged[Stdcall]<IntPtr, uint*, int>)WinRt.Slot(lines, 7))(lines, &count));
                var text = new StringBuilder();
                for (uint i = 0; i < count; i++)
                {
                    IntPtr line; WinRt.Check(((delegate* unmanaged[Stdcall]<IntPtr, uint, IntPtr*, int>)WinRt.Slot(lines, 6))(lines, i, &line));
                    try { if (text.Length > 0) text.Append("\r\n"); text.Append(WinRt.Text(line, 7)); if (words != null) Words(line, words, fit); } finally { WinRt.Release(ref line); }
                }
                return text.ToString();
            }
            finally { WinRt.Release(ref lines); WinRt.Release(ref result); WinRt.Release(ref soft); WinRt.Release(ref buffer); WinRt.Release(ref engine); WinRt.Release(ref engines); }
        }

        private static void Words(IntPtr line, List<PdfPages.Word> to, float fit)
        {
            IntPtr all = WinRt.Call(line, 6);
            try
            {
                uint count = 0; WinRt.Check(((delegate* unmanaged[Stdcall]<IntPtr, uint*, int>)WinRt.Slot(all, 7))(all, &count));
                for (uint i = 0; i < count; i++)
                {
                    IntPtr word; WinRt.Check(((delegate* unmanaged[Stdcall]<IntPtr, uint, IntPtr*, int>)WinRt.Slot(all, 6))(all, i, &word));
                    try { RectangleF r = default; WinRt.Check(((delegate* unmanaged[Stdcall]<IntPtr, RectangleF*, int>)WinRt.Slot(word, 6))(word, &r)); to.Add(new PdfPages.Word { Text = WinRt.Text(word, 7), X = r.X / fit, Y = r.Y / fit, Width = r.Width / fit, Height = r.Height / fit }); }
                    finally { WinRt.Release(ref word); }
                }
            }
            finally { WinRt.Release(ref all); }
        }

        /// <summary>Windows.Storage.Streams.Buffer mit den Bildpunkten.</summary>
        private static IntPtr BufferOf(byte* from, int stride, int row, int rows)
        {
            IntPtr factory = WinRt.Factory("Windows.Storage.Streams.Buffer", new Guid("71AF914D-C10F-484B-BC50-14BC623B3A27")), access = IntPtr.Zero, buffer = IntPtr.Zero;
            try
            {
                IntPtr made; uint size = (uint)(row * rows);
                WinRt.Check(((delegate* unmanaged[Stdcall]<IntPtr, uint, IntPtr*, int>)WinRt.Slot(factory, 6))(factory, size, &made));
                buffer = made;
                WinRt.Check(((delegate* unmanaged[Stdcall]<IntPtr, uint, int>)WinRt.Slot(buffer, 8))(buffer, size)); // Length
                var iid = new Guid("905a0fef-bc53-11df-8c49-001e4fc686da"); // IBufferByteAccess
                WinRt.Check(Marshal.QueryInterface(buffer, in iid, out access));
                byte* to; WinRt.Check(((delegate* unmanaged[Stdcall]<IntPtr, byte**, int>)WinRt.Slot(access, 3))(access, &to));
                for (int y = 0; y < rows; y++) Buffer.MemoryCopy(from + y * (long)stride, to + y * (long)row, row, row);
                IntPtr done = buffer; buffer = IntPtr.Zero;
                return done;
            }
            finally { WinRt.Release(ref access); WinRt.Release(ref buffer); WinRt.Release(ref factory); }
        }
    }

    // ---------------------------------------------------------------------- Durchsichtige Fenster

    /// <summary>Macht Fenster anderer Programme durchsichtig. Beim Beenden von GirAncora sind alle wieder wie vorher.</summary>
    internal static class GlassWindows
    {
        private static readonly Dictionary<IntPtr, (int Style, int Percent)> Changed = new Dictionary<IntPtr, (int, int)>();
        public static int Of(IntPtr window) { return Changed.TryGetValue(window, out var c) ? c.Percent : 100; }

        /// <summary>false: Das Fenster lässt sich nicht ändern, etwa weil es mit höheren Rechten läuft.</summary>
        public static bool Set(IntPtr window, int percent)
        {
            if (percent >= 100) { Restore(window); return true; }
            int style = Changed.TryGetValue(window, out var c) ? c.Style : Native.GetWindowLong(window, -20);
            if ((style & 0x80000) != 0 && !Changed.ContainsKey(window)) return false; // zeichnet seine Durchsichtigkeit selbst
            SetWindowLong(window, -20, style | 0x80000);
            if (!SetLayeredWindowAttributes(window, 0, (byte)(255 * Math.Max(20, percent) / 100), 2)) { SetWindowLong(window, -20, style); return false; }
            Changed[window] = (style, percent);
            return true;
        }

        private static void Restore(IntPtr window)
        {
            if (!Changed.Remove(window, out var c)) return;
            SetLayeredWindowAttributes(window, 0, 255, 2);
            SetWindowLong(window, -20, c.Style);
        }
        public static void RestoreAll() { foreach (IntPtr w in Changed.Keys.ToList()) Restore(w); }

        [DllImport("user32.dll", EntryPoint = "SetWindowLongW")] private static extern int SetWindowLong(IntPtr hwnd, int index, int value);
        [DllImport("user32.dll")] private static extern bool SetLayeredWindowAttributes(IntPtr hwnd, int key, byte alpha, int flags);
    }

    internal sealed class GlassForm : Form
    {
        private static GlassForm _open;
        private readonly ComboBox _window = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 360 };
        private readonly TrackBar _bar = new TrackBar { Minimum = 20, Maximum = 100, Value = 100, TickStyle = TickStyle.None, AutoSize = false, Width = 300, Height = 30, SmallChange = 5, LargeChange = 10, AccessibleName = L.T("SeeThrough") };
        private readonly Label _percent = new Label { AutoSize = true, Text = "100 %", Margin = new Padding(3, 7, 3, 3) }, _failed = new Label { AutoSize = true, Tag = "hinweis", MaximumSize = new Size(360, 0), Visible = false, Text = L.T("SeeThroughFailed") };
        private readonly List<AppWindow> _all;
        private bool _filling;

        public static void Open()
        {
            if (_open == null) { _open = new GlassForm(); _open.FormClosed += (s, e) => _open = null; Helpers.Place(_open); _open.Show(); }
            _open.Activate();
        }

        private GlassForm()
        {
            _all = AppWindows.All();
            Dialogs.Setup(this, L.T("SeeThrough"));
            SuspendLayout();
            TableLayoutPanel t = Dialogs.Table(1);
            _window.Items.AddRange(_all.Select(w => (object)(w.Title.Length > 60 ? w.Title.Substring(0, 60) + "…" : w.Title)).ToArray());
            var row = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
            row.Controls.Add(_bar); row.Controls.Add(_percent);
            var back = new Button { Text = L.T("SeeThroughReset"), AutoSize = true, MinimumSize = new Size(180, 28), Margin = new Padding(3, 8, 3, 3) };
            back.Click += (s, e) => { GlassWindows.RestoreAll(); Pick(); };
            foreach (Control c in new Control[] { _window, row, _failed, back }) t.Controls.Add(c);
            Controls.Add(t);
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            ThemedControls.Apply(this);
            ResumeLayout(true);
            _window.SelectedIndexChanged += (s, e) => Pick();
            _bar.ValueChanged += (s, e) => { _percent.Text = _bar.Value + " %"; if (!_filling && _window.SelectedIndex >= 0) _failed.Visible = !GlassWindows.Set(_all[_window.SelectedIndex].Handle, _bar.Value); };
            _bar.Enabled = _all.Count > 0;
            if (_all.Count > 0) _window.SelectedIndex = 0; // das zuletzt benutzte Fenster liegt vorn
            KeyPreview = true;
            KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Close(); };
        }

        private void Pick()
        {
            _filling = true;
            _bar.Value = _window.SelectedIndex < 0 ? 100 : Math.Clamp(GlassWindows.Of(_all[_window.SelectedIndex].Handle), 20, 100);
            _failed.Visible = false;
            _filling = false;
        }
    }

    // ---------------------------------------------------------------------- Virtuelle Desktops

    /// <summary>
    /// Windows beschreibt keinen Weg, Desktops aufzuzählen oder zu wechseln. Gelesen wird deshalb die Liste, die der Explorer in der Registrierung führt,
    /// und gewechselt wird mit den Tasten, die auch der Benutzer drückt.
    /// </summary>
    internal static class VirtualDesktops
    {
        internal sealed class Desktop { public string Name; public int Index; public bool Current; }
        private const string Key = @"Software\Microsoft\Windows\CurrentVersion\Explorer\VirtualDesktops";

        public static List<Desktop> All()
        {
            var list = new List<Desktop>();
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(Key))
                {
                    if (!(key?.GetValue("VirtualDesktopIDs") is byte[] ids) || ids.Length < 16) return list;
                    byte[] now = key.GetValue("CurrentVirtualDesktop") as byte[];
                    if (now == null) // bis Windows 10 je Sitzung
                        using (RegistryKey session = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\SessionInfo\" + System.Diagnostics.Process.GetCurrentProcess().SessionId + @"\VirtualDesktops")) now = session?.GetValue("CurrentVirtualDesktop") as byte[];
                    for (int i = 0; i + 16 <= ids.Length; i += 16)
                    {
                        byte[] id = ids.AsSpan(i, 16).ToArray();
                        string name;
                        using (RegistryKey one = key.OpenSubKey(@"Desktops\" + new Guid(id).ToString("B"))) name = one?.GetValue("Name") as string;
                        int n = i / 16;
                        list.Add(new Desktop { Index = n, Name = string.IsNullOrWhiteSpace(name) ? L.T("DesktopName", n + 1) : name, Current = now != null && now.AsSpan().SequenceEqual(id) });
                    }
                }
            }
            catch (Exception ex) when (ex is System.Security.SecurityException || ex is UnauthorizedAccessException || ex is System.IO.IOException) { }
            return list;
        }

        public static Desktop Now => All().Find(d => d.Current);

        public static List<DockItem> Ring()
        {
            List<Desktop> all = All();
            int current = all.FindIndex(d => d.Current);
            var items = all.Select(d => Entry((d.Current ? "● " : "") + d.Name, DesktopTools.Desktops, _ => { if (current >= 0) Go(d.Index - current); return null; })).ToList();
            items.Add(Entry(L.T("DesktopNew"), "Plus", _ => { Press(0x44); return null; }));
            if (all.Count > 1) items.Add(Entry(L.T("DesktopClose"), "Minus", _ => { Press(0x73); return null; }));
            return items;
        }

        private static async void Go(int steps)
        {
            for (int i = 0; i < Math.Abs(steps); i++) { Press(steps > 0 ? (byte)0x27 : (byte)0x25); await Task.Delay(120); }
        }

        /// <summary>Strg+Windows+Taste.</summary>
        private static void Press(byte key)
        {
            const int up = 2, extended = 1;
            int more = key == 0x25 || key == 0x27 ? extended : 0;
            Native.keybd_event(0x11, 0, 0, IntPtr.Zero); Native.keybd_event(0x5B, 0, extended, IntPtr.Zero);
            Native.keybd_event(key, 0, more, IntPtr.Zero); Native.keybd_event(key, 0, more | up, IntPtr.Zero);
            Native.keybd_event(0x5B, 0, extended | up, IntPtr.Zero); Native.keybd_event(0x11, 0, up, IntPtr.Zero);
        }
    }
}
