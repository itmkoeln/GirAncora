using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using static GirAncora.Gadgets;

namespace GirAncora
{
    /// <summary>Papier: scannen, PDF ausfüllen und unterschreiben, Druckaufträge. Das Poster des Docks hängt am Eintrag "Dock drucken".</summary>
    internal static class PaperTools
    {
        public const string Scan = "Scan", Fill = "PdfFill", Jobs = "PrintJobs";
        internal static readonly Gadget[] Gadgets =
        {
            new Gadget { Action = Scan, Feature = Features.FileTools, Name = () => L.T("Scan"), Rgb = 0x3F6FA3, Group = 1, Open = () => MiniForm.Open<ScanForm>(),
                Draw = (g, pen, brush) => { g.DrawLine(pen, -26, -16, 24, -24); g.DrawRectangle(pen, -27, -4, 54, 22); g.DrawLine(pen, -17, 5, 9, 5); g.FillEllipse(brush, 15, 5, 6, 6); } },
            new Gadget { Action = Fill, Feature = Features.FileTools, Name = () => L.T("PdfFill"), Rgb = 0xB5392F, Group = 1, Open = PdfFillForm.Choose, Take = files => { string pdf = files.FirstOrDefault(f => f.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase)); if (pdf != null) PdfFillForm.Show(pdf); },
                Draw = (g, pen, brush) => { g.DrawLines(pen, new[] { P(10, -27), P(-22, -27), P(-22, 27), P(20, 27), P(20, 12) }); g.DrawLine(pen, 28, -22, 2, 6); g.DrawLines(pen, new[] { P(-14, 16), P(-8, 8), P(-4, 17), P(2, 12), P(8, 16) }); } },
            new Gadget { Action = Jobs, Feature = Features.FileTools, Name = () => L.T("PrintJobs"), Rgb = 0x5E6470, Group = 1, Open = () => MiniForm.Open<PrintJobsForm>(),
                Draw = (g, pen, brush) => { g.DrawRectangle(pen, -27, -8, 54, 22); g.DrawLines(pen, new[] { P(-16, -8), P(-16, -26), P(16, -26), P(16, -8) }); g.DrawLine(pen, -14, 23, 14, 23); g.FillEllipse(brush, 15, -2, 6, 6); } }
        };
    }

    // ---------------------------------------------------------------------- Scanner

    /// <summary>Spricht über WIA mit dem Scanner, wie "Fax und Scan" von Windows. Alles in einem eigenen STA-Thread.</summary>
    internal static class Wia
    {
        private const string Bmp = "{B96B3CAB-0728-11D3-9D7B-0000F81EF32E}";
        private const int Empty = unchecked((int)0x80210003), Busy = unchecked((int)0x80210006), Offline = unchecked((int)0x80210005), Jam = unchecked((int)0x80210002);
        private static object Get(object o, string name, params object[] args) { return o.GetType().InvokeMember(name, BindingFlags.GetProperty | BindingFlags.InvokeMethod, null, o, args, CultureInfo.InvariantCulture); }
        private static void Set(object o, string name, object value) { o.GetType().InvokeMember(name, BindingFlags.SetProperty, null, o, new[] { value }, CultureInfo.InvariantCulture); }
        private static object New(string id) { Type t = Type.GetTypeFromProgID(id); return t == null ? null : Activator.CreateInstance(t); }

        /// <summary>Kennung und Name aller Scanner; null, wenn Windows hier kein WIA hat.</summary>
        public static Task<List<(string Id, string Name)>> List() { return Run(() =>
        {
            object manager = New("WIA.DeviceManager"); if (manager == null) return null;
            var all = new List<(string, string)>(); object infos = Get(manager, "DeviceInfos"); int n = (int)Get(infos, "Count");
            for (int i = 1; i <= n; i++) { object info = Get(infos, "Item", i); if ((int)Get(info, "Type") == 1) all.Add(((string)Get(info, "DeviceID"), Property(info, "Name") as string ?? "?")); }
            return all;
        }); }

        private static object Property(object of, object key)
        {
            object all = Get(of, "Properties");
            return (bool)Get(all, "Exists", key) ? Get(Get(all, "Item", key), "Value") : null;
        }
        private static bool Property(object of, string key, int value)
        {
            object all = Get(of, "Properties"); if (!(bool)Get(all, "Exists", key)) return false;
            try { Set(Get(all, "Item", key), "Value", value); return true; } catch (TargetInvocationException) { return false; } // diesen Wert kann das Gerät nicht
        }

        /// <summary>intent: 1 Farbe, 2 Grau, 4 Text. feeder: Einzug bis er leer ist. each bekommt jede Seite als BMP, im Hintergrund.</summary>
        public static Task<int> Scan(string id, int dpi, int intent, bool feeder, Action<byte[]> each, Func<bool> cancelled) { return Run(() =>
        {
            object manager = New("WIA.DeviceManager"), infos = Get(manager, "DeviceInfos"), found = null; int n = (int)Get(infos, "Count"), pages = 0;
            for (int i = 1; i <= n; i++) { object info = Get(infos, "Item", i); if ((string)Get(info, "DeviceID") == id) found = info; }
            if (found == null) throw new IOException(L.T("ScanGone"));
            object device = Get(found, "Connect");
            if (feeder) Property(device, "3088", 1); else Property(device, "3088", 2);
            object item = Get(Get(device, "Items"), "Item", 1);
            Property(item, "6146", intent); Property(item, "6147", dpi); Property(item, "6148", dpi);
            // Ganze Auflagefläche in der neuen Auflösung
            if (Property(device, "3074") is int w && Property(device, "3075") is int h && w > 0 && h > 0) { Property(item, "6149", 0); Property(item, "6150", 0); Property(item, "6151", (int)(w * (long)dpi / 1000)); Property(item, "6152", (int)(h * (long)dpi / 1000)); }
            while (!cancelled())
            {
                try { object image = Get(item, "Transfer", Bmp); each((byte[])Get(Get(image, "FileData"), "BinaryData")); pages++; Marshal.FinalReleaseComObject(image); }
                catch (TargetInvocationException ex) when (ex.InnerException is COMException c && c.HResult == Empty && pages > 0) { break; }
                if (!feeder || pages >= 200) break;
            }
            return pages;
        }); }

        private static Task<T> Run<T>(Func<T> work)
        {
            var done = new TaskCompletionSource<T>();
            var thread = new Thread(() =>
            {
                try { done.SetResult(work()); }
                catch (Exception ex) { done.SetException(ex is TargetInvocationException t && t.InnerException != null ? t.InnerException : ex); }
            }) { IsBackground = true, Name = "Scanner" };
            thread.SetApartmentState(ApartmentState.STA); thread.Start();
            return done.Task;
        }

        public static string Explain(Exception ex)
        {
            switch (ex.HResult) { case Empty: return L.T("ScanEmpty"); case Busy: return L.T("ScanBusy"); case Offline: return L.T("ScanGone"); case Jam: return L.T("ScanJam"); default: return ex.Message; }
        }
    }

    /// <summary>Schräge und Ränder. Rechnet auf einer kleinen grauen Fassung.</summary>
    internal static class Straighten
    {
        /// <summary>Winkel in Grad, um den die Zeilen schief liegen; 0, wenn es nicht eindeutig ist.</summary>
        internal static double Angle(byte[] gray, int w, int h)
        {
            var dots = new List<(int X, int Y)>(); // Kanten nach unten: Unterkanten der Schrift
            for (int y = h / 40; y < h - 1 - h / 40; y++) for (int x = w / 40; x < w - w / 40; x++) if (gray[y * w + x] < 128 && gray[(y + 1) * w + x] >= 128) dots.Add((x, y));
            if (dots.Count < 200) return 0;
            if (dots.Count > 40000) { int step = dots.Count / 40000 + 1; dots = dots.Where((d, i) => i % step == 0).ToList(); }
            double Score(double degrees)
            {
                double t = Math.Tan(degrees * Math.PI / 180), sum = 0; var rows = new int[h + w];
                foreach ((int x, int y) in dots) { int r = (int)Math.Round(y - x * t) + w / 2; if (r >= 0 && r < rows.Length) rows[r]++; }
                foreach (int r in rows) sum += (double)r * r;
                return sum;
            }
            double best = 0, most = Score(0), flat = most;
            for (double a = -8; a <= 8; a += 0.5) { double s = Score(a); if (s > most) { most = s; best = a; } }
            for (double a = best - 0.5, end = best + 0.5; a <= end; a += 0.1) { double s = Score(a); if (s > most) { most = s; best = a; } }
            return most < flat * 1.08 || Math.Abs(best) > 7.6 ? 0 : best;
        }

        /// <summary>Dunkle Streifen am Rand weg; liegt nur ein kleiner Beleg auf dem Glas, dessen Umgebung auch.</summary>
        internal static Rectangle Crop(byte[] gray, int w, int h)
        {
            int left = 0, right = w, top = 0, bottom = h;
            double Dark(bool column, int at) { int n = 0, all = column ? h : w; for (int i = 0; i < all; i++) if (gray[column ? i * w + at : at * w + i] < 110) n++; return n / (double)all; }
            while (left < w / 12 && Dark(true, left) > 0.5) left++;
            while (right > w - w / 12 && Dark(true, right - 1) > 0.5) right--;
            while (top < h / 12 && Dark(false, top) > 0.5) top++;
            while (bottom > h - h / 12 && Dark(false, bottom - 1) > 0.5) bottom--;
            var cols = new int[w]; var rows = new int[h];
            for (int y = top; y < bottom; y++) for (int x = left; x < right; x++) if (gray[y * w + x] < 200) { cols[x]++; rows[y]++; }
            int need = 2, a = left, b = right, c = top, d = bottom;
            while (a < b && cols[a] < need) a++; while (b > a && cols[b - 1] < need) b--; while (c < d && rows[c] < need) c++; while (d > c && rows[d - 1] < need) d--;
            int pad = Math.Max(w, h) / 40;
            if (b - a > w / 12 && d - c > h / 30) // sonst ist die Seite leer
            {
                if (b - a < w * 0.5) { left = Math.Max(left, a - pad); right = Math.Min(right, b + pad); }
                if (d - c < h * 0.6 && b - a < w * 0.5) { top = Math.Max(top, c - pad); bottom = Math.Min(bottom, d + pad); }
            }
            return Rectangle.FromLTRB(left, top, right, bottom);
        }

        internal static byte[] Gray(Bitmap b, out int w, out int h)
        {
            float k = Math.Min(1, 1000f / Math.Max(b.Width, b.Height)); w = Math.Max(1, (int)(b.Width * k)); h = Math.Max(1, (int)(b.Height * k));
            var gray = new byte[w * h]; var row = new int[w];
            using (var small = new Bitmap(w, h, PixelFormat.Format32bppRgb))
            {
                using (Graphics g = Graphics.FromImage(small)) { g.Clear(Color.White); g.InterpolationMode = InterpolationMode.HighQualityBilinear; g.DrawImage(b, new Rectangle(0, 0, w, h)); }
                BitmapData d = small.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb);
                for (int y = 0; y < h; y++) { Marshal.Copy(d.Scan0 + y * d.Stride, row, 0, w); for (int x = 0; x < w; x++) gray[y * w + x] = (byte)(((row[x] >> 16 & 255) * 77 + (row[x] >> 8 & 255) * 151 + (row[x] & 255) * 28) >> 8); }
                small.UnlockBits(d);
            }
            return gray;
        }

        /// <summary>Neues Bild, gerade und beschnitten.</summary>
        public static Bitmap Clean(Bitmap from)
        {
            double angle = Angle(Gray(from, out int w, out int h), w, h);
            var straight = new Bitmap(from.Width, from.Height, PixelFormat.Format24bppRgb);
            using (Graphics g = Graphics.FromImage(straight))
            {
                g.Clear(Color.White); g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.TranslateTransform(from.Width / 2f, from.Height / 2f); g.RotateTransform((float)-angle); g.TranslateTransform(-from.Width / 2f, -from.Height / 2f);
                g.DrawImage(from, new Rectangle(0, 0, from.Width, from.Height));
            }
            byte[] gray = Gray(straight, out w, out h); Rectangle c = Crop(gray, w, h); float k = straight.Width / (float)w;
            var part = Rectangle.Intersect(new Rectangle((int)(c.X * k), (int)(c.Y * k), (int)Math.Ceiling(c.Width * k), (int)Math.Ceiling(c.Height * k)), new Rectangle(0, 0, straight.Width, straight.Height));
            if (part.Width < 20 || part.Height < 20 || part.Size == straight.Size) return straight;
            using (straight) return straight.Clone(part, PixelFormat.Format24bppRgb);
        }
    }

    internal sealed class ScanForm : MiniForm
    {
        private const string Key = "Scan.Last";
        private static readonly int[] Dpi = { 150, 200, 300, 400, 600 }, Intents = { 1, 2, 4 };
        private sealed class Page { public string File; public Bitmap Small; public int Turn; }
        private readonly ComboBox _device = Combo(330, -1), _dpi, _color;
        private readonly Toggle _feeder = new Toggle { Text = L.T("ScanFeeder"), AutoSize = true }, _clean = new Toggle { Text = L.T("ScanClean"), AutoSize = true }, _search = new Toggle { Text = L.T("ScanSearch"), AutoSize = true };
        private readonly TextBox _name = new TextBox { Width = 330, MaxLength = 120, AccessibleName = L.T("ScanName") };
        private readonly Button _go, _save, _folder;
        private readonly Label _state = Hint("", 420);
        private readonly FlowLayoutPanel _strip = new FlowLayoutPanel { Width = 440, Height = 158, AutoScroll = true, WrapContents = false, Margin = new Padding(3, 6, 3, 3), AccessibleName = L.T("ScanPages") };
        private readonly List<Page> _pages = new List<Page>();
        private List<(string Id, string Name)> _all = new List<(string, string)>();
        private string _to; private int _chosen = -1; private bool _busy, _stop;
        private readonly string _temp = Path.Combine(Path.GetTempPath(), "GirAncora-Scan-" + Guid.NewGuid().ToString("N"));

        public ScanForm() : base(L.T("Scan"))
        {
            string[] was = (ToolBox.Read(Key) ?? "").Split('|'); string Was(int i, string none) => i < was.Length && was[i].Length > 0 ? was[i] : none;
            _dpi = Combo(150, Math.Max(0, Array.IndexOf(Dpi, int.TryParse(Was(0, "300"), out int d) ? d : 300)), Dpi.Select(x => x + " dpi").ToArray()); _dpi.AccessibleName = L.T("ScanQuality");
            _color = Combo(174, Math.Clamp(int.TryParse(Was(1, "0"), out int c) ? c : 0, 0, 2), L.T("ScanColor"), L.T("ScanGray"), L.T("ScanText")); _color.AccessibleName = L.T("SnapColor");
            _feeder.Checked = Was(2, "0") == "1"; _clean.Checked = Was(3, "1") == "1"; _search.Checked = Was(4, "1") == "1"; _to = Was(5, Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Scans"));
            _device.AccessibleName = L.T("ScanDevice");
            _name.Text = L.T("ScanFile") + " " + DateTime.Now.ToString("yyyy-MM-dd HH-mm", CultureInfo.InvariantCulture);
            T.Controls.Add(_device); T.Controls.Add(Row(_dpi, _color)); T.Controls.Add(_feeder); T.Controls.Add(_clean); T.Controls.Add(_search);
            T.Controls.Add(_go = Btn(L.T("ScanGo"), Start)); T.Controls.Add(_state); T.Controls.Add(_strip);
            Button Small(string text, System.Action go, string name) { Button b = Btn(text, go); b.MinimumSize = new Size(40, 30); b.AccessibleName = name; return b; }
            T.Controls.Add(Row(Small("←", () => Shift(-1), L.T("MoveUp")), Small("→", () => Shift(1), L.T("MoveDown")), Small("↻", () => { if (_chosen >= 0) { _pages[_chosen].Turn = (_pages[_chosen].Turn + 1) % 4; Strip(); } }, L.T("ScanTurn")), Btn(L.T("Remove"), () => { if (_chosen < 0) return; Page p = _pages[_chosen]; _pages.RemoveAt(_chosen); p.Small.Dispose(); _chosen = Math.Min(_chosen, _pages.Count - 1); Strip(); })));
            T.Controls.Add(_name);
            T.Controls.Add(Row(_save = Btn(L.T("ScanSave"), Save), _folder = Btn("", () => { using (var f = new FolderBrowserDialog { SelectedPath = Directory.Exists(_to) ? _to : "", UseDescriptionForTitle = true, Description = L.T("ScanFolder") }) if (f.ShowDialog(this) == DialogResult.OK) { _to = f.SelectedPath; State(); } })));
            Finish();
            FormClosing += (s, e) => { if (_pages.Count > 0 && e.CloseReason == CloseReason.UserClosing && !MessageForm.Ask(this, L.T("Scan"), L.T("ScanDiscard"))) { e.Cancel = true; return; } _stop = true; Keep(); };
            FormClosed += (s, e) => { foreach (Page p in _pages) p.Small.Dispose(); try { if (Directory.Exists(_temp)) Directory.Delete(_temp, true); } catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { } };
            State(); Devices();
        }

        private void Keep() { ToolBox.Write(Key, string.Join("|", Dpi[_dpi.SelectedIndex], _color.SelectedIndex, _feeder.Checked ? "1" : "0", _clean.Checked ? "1" : "0", _search.Checked ? "1" : "0", _to.Replace("|", ""), _device.SelectedIndex >= 0 && _device.SelectedIndex < _all.Count ? _all[_device.SelectedIndex].Id : "")); }

        private async void Devices()
        {
            _state.Text = L.T("ScanLooking");
            try { _all = await Wia.List(); } catch (Exception ex) when (ex is COMException || ex is TargetInvocationException || ex is InvalidCastException) { _all = null; }
            if (IsDisposed) return;
            _device.Items.Clear(); _device.Items.AddRange((_all ?? new List<(string, string)>()).Select(x => x.Name).ToArray());
            string last = (ToolBox.Read(Key) ?? "").Split('|').ElementAtOrDefault(6); int at = _all?.FindIndex(x => x.Id == last) ?? -1;
            if (_device.Items.Count > 0) _device.SelectedIndex = Math.Max(0, at);
            _state.Text = _all == null ? L.T("ScanNoWia") : _all.Count == 0 ? L.T("ScanNone") : "";
            State();
        }

        private void State()
        {
            _go.Enabled = !_busy && _all != null && _device.Items.Count > 0 || _busy;
            _go.Text = _busy ? L.T("ScanStop") : _pages.Count == 0 ? L.T("ScanGo") : L.T("ScanNext");
            _save.Enabled = !_busy && _pages.Count > 0;
            _folder.Text = _to.Length > 34 ? "…" + _to.Substring(_to.Length - 34) : _to;
        }

        private async void Start()
        {
            if (_busy) { _stop = true; return; }
            if (_device.SelectedIndex < 0) { Devices(); return; }
            _busy = true; _stop = false; _state.Text = L.T("ScanRunning"); State(); Keep();
            bool clean = _clean.Checked; int added = 0;
            try
            {
                await Wia.Scan(_all[_device.SelectedIndex].Id, Dpi[_dpi.SelectedIndex], Intents[_color.SelectedIndex], _feeder.Checked, bmp => { Page p = Prepare(bmp, clean); added++; Helpers.Ui?.Post(_ => { if (IsDisposed) { p.Small.Dispose(); return; } _pages.Add(p); _chosen = _pages.Count - 1; Strip(); }, null); }, () => _stop);
                if (!IsDisposed) _state.Text = "";
            }
            catch (Exception ex) when (ex is COMException || ex is IOException || ex is ArgumentException || ex is InvalidCastException || ex is TargetInvocationException || ex is UnauthorizedAccessException || ex is ExternalException) { if (!IsDisposed) _state.Text = Wia.Explain(ex); }
            _busy = false;
            if (!IsDisposed) State();
        }

        /// <summary>Läuft im Hintergrund: gerade richten und als PNG zwischenlagern, damit viele Seiten nicht den Speicher füllen.</summary>
        private Page Prepare(byte[] data, bool clean)
        {
            Directory.CreateDirectory(_temp);
            using (var m = new MemoryStream(data)) using (var raw = new Bitmap(m))
            {
                Bitmap page = clean ? Straighten.Clean(raw) : raw;
                try
                {
                    string file = Path.Combine(_temp, Guid.NewGuid().ToString("N") + ".png");
                    page.Save(file, ImageFormat.Png);
                    float k = Math.Min(110f / page.Width, 130f / page.Height); var small = new Bitmap(Math.Max(1, (int)(page.Width * k)), Math.Max(1, (int)(page.Height * k)));
                    using (Graphics g = Graphics.FromImage(small)) { g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.DrawImage(page, 0, 0, small.Width, small.Height); }
                    return new Page { File = file, Small = small };
                }
                finally { if (page != raw) page.Dispose(); }
            }
        }

        private void Shift(int by) { int to = _chosen + by; if (_chosen < 0 || to < 0 || to >= _pages.Count) return; (_pages[_chosen], _pages[to]) = (_pages[to], _pages[_chosen]); _chosen = to; Strip(); }

        private void Strip()
        {
            _strip.SuspendLayout();
            foreach (Control c in _strip.Controls.Cast<Control>().ToList()) c.Dispose();
            _strip.Controls.Clear();
            for (int i = 0; i < _pages.Count; i++)
            {
                int at = i; Page p = _pages[i];
                var box = new Canvas(116, 136, L.T("PaperPageOf", i + 1, _pages.Count), (g, size) =>
                {
                    GraphicsState s = g.Save(); g.InterpolationMode = InterpolationMode.HighQualityBicubic; bool side = p.Turn % 2 == 1;
                    float k = Math.Min((size.Width - 8f) / (side ? p.Small.Height : p.Small.Width), (size.Height - 8f) / (side ? p.Small.Width : p.Small.Height));
                    g.TranslateTransform(size.Width / 2f, size.Height / 2f); g.RotateTransform(p.Turn * 90); g.DrawImage(p.Small, -p.Small.Width * k / 2, -p.Small.Height * k / 2, p.Small.Width * k, p.Small.Height * k); g.Restore(s);
                    if (at == _chosen) using (var pen = new Pen(ThemedControls.Current?.Accent ?? Color.SteelBlue, 3)) g.DrawRectangle(pen, 2, 2, size.Width - 4, size.Height - 4);
                }) { Cursor = Cursors.Hand };
                box.Click += (s, e) => { _chosen = at; foreach (Control c in _strip.Controls) c.Invalidate(); };
                _strip.Controls.Add(box);
            }
            _strip.ResumeLayout();
            if (_chosen >= 0 && _chosen < _strip.Controls.Count) _strip.ScrollControlIntoView(_strip.Controls[_chosen]);
            State();
        }

        private async void Save()
        {
            if (_pages.Count == 0) return;
            string name = _name.Text.Trim(); foreach (char c in Path.GetInvalidFileNameChars()) name = name.Replace(c, '-');
            if (name.Length == 0) name = L.T("ScanFile");
            string file = Path.Combine(_to, name + ".pdf"); for (int i = 2; File.Exists(file); i++) file = Path.Combine(_to, name + " (" + i + ").pdf"); // nie etwas überschreiben
            var pages = _pages.Select(p => (p.File, p.Turn)).ToList(); int dpi = Dpi[_dpi.SelectedIndex]; bool search = _search.Checked, gray = _color.SelectedIndex > 0, textFailed = false; string wrong = null;
            _busy = true; State(); _state.Text = search ? L.T("ScanReading") : L.T("ScanWriting"); Keep();
            await Task.Run(() =>
            {
                try
                {
                    Directory.CreateDirectory(_to);
                    var pdf = new PdfPages();
                    foreach ((string from, int turn) in pages) using (var b = new Bitmap(from))
                        {
                            if (turn > 0) b.RotateFlip(turn == 1 ? RotateFlipType.Rotate90FlipNone : turn == 2 ? RotateFlipType.Rotate180FlipNone : RotateFlipType.Rotate270FlipNone);
                            List<PdfPages.Word> words = null;
                            if (search) try { words = new List<PdfPages.Word>(); TextReader.Recognize(b, words); } catch (Exception ex) when (ex is COMException || ex is InvalidOperationException || ex is TimeoutException || ex is DllNotFoundException || ex is EntryPointNotFoundException) { words = null; textFailed = true; }
                            pdf.Add(Jpeg(b, gray, out bool one), b.Width, b.Height, one, dpi, words);
                        }
                    string temp = file + ".tmp"; File.WriteAllBytes(temp, pdf.Write(name)); File.Move(temp, file);
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ExternalException || ex is ArgumentException) { wrong = ex.Message; }
            });
            _busy = false;
            if (IsDisposed) return;
            if (wrong != null) { _state.Text = wrong; State(); return; }
            foreach (Page p in _pages) { p.Small.Dispose(); try { File.Delete(p.File); } catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { } }
            _pages.Clear(); _chosen = -1; Strip();
            _name.Text = L.T("ScanFile") + " " + DateTime.Now.ToString("yyyy-MM-dd HH-mm", CultureInfo.InvariantCulture);
            _state.Text = L.T("ScanSaved", Path.GetFileName(file)) + (textFailed ? " " + L.T("ScanNoText") : "");
            Launcher.ShowInExplorer(file);
        }

        /// <summary>one: nur ein Farbkanal, das spart bei grauen Seiten Platz.</summary>
        internal static byte[] Jpeg(Bitmap b, bool gray, out bool one)
        {
            ImageCodecInfo codec = ImageCodecInfo.GetImageEncoders().First(c => c.FormatID == ImageFormat.Jpeg.Guid); one = false;
            using (var p = new EncoderParameters(1)) using (var m = new MemoryStream())
            {
                p.Param[0] = new EncoderParameter(Encoder.Quality, 82L);
                if (!gray) { using (var rgb = b.Clone(new Rectangle(Point.Empty, b.Size), PixelFormat.Format24bppRgb)) rgb.Save(m, codec, p); return m.ToArray(); }
                using (var g8 = new Bitmap(b.Width, b.Height, PixelFormat.Format8bppIndexed))
                {
                    ColorPalette palette = g8.Palette; for (int i = 0; i < 256; i++) palette.Entries[i] = Color.FromArgb(i, i, i); g8.Palette = palette;
                    var all = new Rectangle(Point.Empty, b.Size); BitmapData from = b.LockBits(all, ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb), to = g8.LockBits(all, ImageLockMode.WriteOnly, PixelFormat.Format8bppIndexed);
                    var row = new int[b.Width]; var line = new byte[b.Width];
                    for (int y = 0; y < b.Height; y++) { Marshal.Copy(from.Scan0 + y * from.Stride, row, 0, b.Width); for (int x = 0; x < b.Width; x++) line[x] = (byte)(((row[x] >> 16 & 255) * 77 + (row[x] >> 8 & 255) * 151 + (row[x] & 255) * 28) >> 8); Marshal.Copy(line, 0, to.Scan0 + y * to.Stride, b.Width); }
                    b.UnlockBits(from); g8.UnlockBits(to);
                    g8.Save(m, codec, p);
                }
                byte[] data = m.ToArray(); one = Components(data) == 1;
                return data;
            }
        }

        /// <summary>Zahl der Farbkanäle aus dem Kopf der JPEG-Datei; Windows schreibt auch graue Bilder manchmal mit dreien.</summary>
        internal static int Components(byte[] j) { for (int i = 2; i + 9 < j.Length;) { if (j[i] != 0xFF) { i++; continue; } int k = j[i + 1]; if (k >= 0xC0 && k <= 0xC2) return j[i + 9]; if (k == 0xFF || k == 0x01 || k >= 0xD0 && k <= 0xD8) { i += k == 0xFF ? 1 : 2; continue; } i += 2 + (j[i + 2] << 8 | j[i + 3]); } return 3; }
    }

    // ---------------------------------------------------------------------- Druckaufträge

    internal static class Spool
    {
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct Info { public int Id; public IntPtr Printer, Machine, User, Document, Datatype, StatusText; public int Status, Priority, Position, TotalPages, PagesPrinted; public short Year, Month, WeekDay, Day, Hour, Minute, Second, Milli; }
        [DllImport("winspool.drv", CharSet = CharSet.Unicode, SetLastError = true)] private static extern bool OpenPrinterW(string name, out IntPtr printer, IntPtr defaults);
        [DllImport("winspool.drv")] private static extern bool ClosePrinter(IntPtr printer);
        [DllImport("winspool.drv", CharSet = CharSet.Unicode, SetLastError = true)] private static extern bool EnumJobsW(IntPtr printer, int first, int count, int level, IntPtr buffer, int size, out int needed, out int returned);
        [DllImport("winspool.drv", CharSet = CharSet.Unicode, SetLastError = true)] private static extern bool SetJobW(IntPtr printer, int id, int level, IntPtr job, int command);
        public const int Pause = 1, Resume = 2, Restart = 4, Delete = 5;

        public sealed class Job { public string Printer, Document, User, Status; public int Id, Pages; public bool Held, Stuck; public DateTime When; }

        public static List<Job> All(string printer)
        {
            var all = new List<Job>();
            if (!OpenPrinterW(printer, out IntPtr h, IntPtr.Zero)) return all;
            try
            {
                EnumJobsW(h, 0, 200, 1, IntPtr.Zero, 0, out int needed, out int _);
                if (needed <= 0) return all;
                IntPtr buffer = Marshal.AllocHGlobal(needed + 4096);
                try
                {
                    if (!EnumJobsW(h, 0, 200, 1, buffer, needed + 4096, out needed, out int count)) return all;
                    for (int i = 0; i < count; i++)
                    {
                        Info j = Marshal.PtrToStructure<Info>(buffer + i * Marshal.SizeOf<Info>());
                        DateTime when = DateTime.Now; try { when = new DateTime(j.Year, j.Month, j.Day, j.Hour, j.Minute, j.Second, DateTimeKind.Utc).ToLocalTime(); } catch (ArgumentOutOfRangeException) { }
                        all.Add(new Job { Printer = printer, Id = j.Id, Document = Marshal.PtrToStringUni(j.Document) ?? "", User = Marshal.PtrToStringUni(j.User) ?? "", Pages = j.TotalPages, When = when, Held = (j.Status & 1) != 0, Stuck = (j.Status & (2 | 0x20 | 0x40 | 0x200 | 0x400)) != 0, Status = Explain(j.Status) });
                    }
                }
                finally { Marshal.FreeHGlobal(buffer); }
            }
            finally { ClosePrinter(h); }
            return all;
        }

        private static string Explain(int s)
        {
            if ((s & 4) != 0) return L.T("JobDeleting"); if ((s & 0x40) != 0) return L.T("JobPaper"); if ((s & 0x20) != 0) return L.T("JobOffline"); if ((s & (2 | 0x200 | 0x400)) != 0) return L.T("JobError");
            if ((s & 1) != 0) return L.T("JobPaused"); if ((s & 0x10) != 0) return L.T("JobPrinting"); if ((s & 0x80) != 0) return L.T("JobDone"); return L.T("JobWaiting");
        }

        /// <summary>null oder warum es nicht geht.</summary>
        public static string Do(Job job, int command)
        {
            if (!OpenPrinterW(job.Printer, out IntPtr h, IntPtr.Zero)) return new System.ComponentModel.Win32Exception().Message;
            try { return SetJobW(h, job.Id, 0, IntPtr.Zero, command) ? null : new System.ComponentModel.Win32Exception().Message; } finally { ClosePrinter(h); }
        }
    }

    internal sealed class PrintJobsForm : MiniForm
    {
        private readonly ListView _list = new ListView { Width = 640, Height = 200, View = View.Details, FullRowSelect = true, MultiSelect = true, HideSelection = false, AccessibleName = L.T("PrintJobs") };
        private readonly System.Windows.Forms.Timer _tick = new System.Windows.Forms.Timer { Interval = 2500 };
        private readonly Label _state = Hint("", 640);
        private bool _reading;

        public PrintJobsForm() : base(L.T("PrintJobs"))
        {
            _list.Columns.Add(L.T("JobDocument"), 210); _list.Columns.Add(L.T("JobPrinter"), 160); _list.Columns.Add(L.T("JobState"), 120); _list.Columns.Add(L.T("JobPages"), 50, HorizontalAlignment.Right); _list.Columns.Add(L.T("JobSince"), 75);
            T.Controls.Add(_list); T.Controls.Add(_state);
            T.Controls.Add(Row(Btn(L.T("JobCancel"), () => Each(Spool.Delete)), Btn(L.T("JobHold"), () => Each(Spool.Pause)), Btn(L.T("JobResume"), () => Each(Spool.Resume)), Btn(L.T("JobService"), Service)));
            T.Controls.Add(Hint(L.T("JobHint"), 640));
            Finish();
            _list.KeyDown += (s, e) => { if (e.KeyCode == Keys.Delete) Each(Spool.Delete); };
            _tick.Tick += (s, e) => Fill(); _tick.Start();
            FormClosed += (s, e) => _tick.Dispose();
            Fill();
        }

        private async void Fill()
        {
            if (_reading) return;
            _reading = true;
            List<Spool.Job> jobs;
            try { jobs = await Task.Run(() => Printers.Installed().SelectMany(Spool.All).OrderBy(j => j.When).ToList()); } finally { _reading = false; } // ein Netzdrucker darf dauern
            if (IsDisposed) return;
            var chosen = new HashSet<string>(_list.SelectedItems.Cast<ListViewItem>().Select(i => Key((Spool.Job)i.Tag)));
            string now = string.Join("\n", jobs.Select(j => Key(j) + j.Status + j.Pages)), was = string.Join("\n", _list.Items.Cast<ListViewItem>().Select(i => Key((Spool.Job)i.Tag) + ((Spool.Job)i.Tag).Status + ((Spool.Job)i.Tag).Pages));
            _state.Text = jobs.Count == 0 ? L.T("JobNone") : L.T("JobCount", jobs.Count);
            if (now == was) return;
            _list.BeginUpdate(); _list.Items.Clear();
            foreach (Spool.Job j in jobs) _list.Items.Add(new ListViewItem(new[] { j.Document, j.Printer, j.Status, j.Pages > 0 ? j.Pages.ToString() : "", j.When.ToString(j.When.Date == DateTime.Today ? "t" : "d", L.Culture) }) { Tag = j, Selected = chosen.Contains(Key(j)) });
            _list.EndUpdate();
        }
        private static string Key(Spool.Job j) { return j.Printer + "|" + j.Id + "|"; }

        private void Each(int command)
        {
            List<Spool.Job> jobs = _list.SelectedItems.Cast<ListViewItem>().Select(i => (Spool.Job)i.Tag).ToList();
            if (jobs.Count == 0) { _state.Text = L.T("JobPick"); return; }
            string wrong = null; foreach (Spool.Job j in jobs) wrong = Spool.Do(j, command) ?? wrong;
            if (wrong != null) Dialogs.Error(this, wrong);
            Fill();
        }

        /// <summary>Hilft, wenn ein Auftrag beim Löschen hängen bleibt; Windows fragt nach Administratorrechten.</summary>
        private void Service()
        {
            if (!MessageForm.Ask(this, L.T("PrintJobs"), L.T("JobServiceAsk"))) return;
            string wrong = ToolBox.Start(Path.Combine(Environment.SystemDirectory, "cmd.exe"), "/d /c net stop spooler & net start spooler", true, null, true);
            if (wrong != null) _state.Text = wrong;
        }
    }
}
