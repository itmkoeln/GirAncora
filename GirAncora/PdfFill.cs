using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace GirAncora
{
    /// <summary>Zeigt PDF-Seiten über die Schnittstelle von Windows (Windows.Data.Pdf). Nur im Hintergrund benutzen.</summary>
    internal sealed unsafe class PdfPicture : IDisposable
    {
        private IntPtr _document, _input;
        public int Pages { get; private set; }

        [DllImport("shlwapi.dll", EntryPoint = "SHCreateMemStream")] private static extern IntPtr MemoryStreamOf(byte[] data, int size);
        [DllImport("shcore.dll")] private static extern int CreateRandomAccessStreamOverStream(IntPtr stream, int options, ref Guid iid, out IntPtr result);
        [DllImport("ole32.dll")] private static extern int GetHGlobalFromStream(IntPtr stream, out IntPtr memory);
        [DllImport("ole32.dll")] private static extern int CreateStreamOnHGlobal(IntPtr memory, bool release, out IntPtr stream);

        private static IntPtr Random(IntPtr stream) { var iid = new Guid("905A0FE1-BC53-11DF-8C49-001E4FC686DA"); WinRt.Check(CreateRandomAccessStreamOverStream(stream, 0, ref iid, out IntPtr r)); return r; }

        public PdfPicture(byte[] file)
        {
            IntPtr raw = MemoryStreamOf(file, file.Length), statics = IntPtr.Zero;
            if (raw == IntPtr.Zero) throw new OutOfMemoryException();
            try
            {
                _input = Random(raw);
                statics = WinRt.Factory("Windows.Data.Pdf.PdfDocument", new Guid("433A0B5F-C007-4788-90F2-08143D922599"));
                IntPtr operation; WinRt.Check(((delegate* unmanaged[Stdcall]<IntPtr, IntPtr, IntPtr*, int>)WinRt.Slot(statics, 8))(statics, _input, &operation)); // LoadFromStreamAsync
                _document = WinRt.Await(operation, 30000);
                uint n; WinRt.Check(((delegate* unmanaged[Stdcall]<IntPtr, uint*, int>)WinRt.Slot(_document, 7))(_document, &n)); Pages = (int)n;
            }
            catch { Dispose(); throw; }
            finally { WinRt.Release(ref statics); WinRt.Release(ref raw); }
        }

        /// <summary>Seite ab 0 in der gewünschten Breite.</summary>
        public Bitmap Render(int page, int width)
        {
            IntPtr one = IntPtr.Zero, options = IntPtr.Zero, stream = IntPtr.Zero, output = IntPtr.Zero;
            try
            {
                WinRt.Check(((delegate* unmanaged[Stdcall]<IntPtr, uint, IntPtr*, int>)WinRt.Slot(_document, 6))(_document, (uint)page, &one));
                options = WinRt.Make("Windows.Data.Pdf.PdfPageRenderOptions", new Guid("3C98056F-B7CF-4C29-9A04-52D90267F425"));
                WinRt.Check(((delegate* unmanaged[Stdcall]<IntPtr, uint, int>)WinRt.Slot(options, 9))(options, (uint)width)); // DestinationWidth
                WinRt.Check(CreateStreamOnHGlobal(IntPtr.Zero, true, out stream));
                output = Random(stream);
                IntPtr action; WinRt.Check(((delegate* unmanaged[Stdcall]<IntPtr, IntPtr, IntPtr, IntPtr*, int>)WinRt.Slot(one, 7))(one, output, options, &action)); // RenderWithOptionsToStreamAsync
                WinRt.Finish(action, 30000);
                WinRt.Check(GetHGlobalFromStream(stream, out IntPtr memory));
                IntPtr p = GlobalLock(memory);
                try { var data = new byte[(int)GlobalSize(memory)]; Marshal.Copy(p, data, 0, data.Length); using (var m = new MemoryStream(data)) using (var b = new Bitmap(m)) return new Bitmap(b); }
                finally { GlobalUnlock(memory); }
            }
            finally { WinRt.Release(ref output); WinRt.Release(ref stream); WinRt.Release(ref options); WinRt.Release(ref one); }
        }
        [DllImport("kernel32.dll")] private static extern IntPtr GlobalLock(IntPtr h);
        [DllImport("kernel32.dll")] private static extern bool GlobalUnlock(IntPtr h);
        [DllImport("kernel32.dll")] private static extern IntPtr GlobalSize(IntPtr h);

        public void Dispose() { WinRt.Release(ref _document); WinRt.Release(ref _input); }
    }

    /// <summary>Unterschrift: gezeichnete Striche oder ein Bild mit durchsichtigem Grund.</summary>
    internal sealed class Signature
    {
        public List<List<Ink.Dot>> Strokes; public Bitmap Picture;
        private const string Key = "Pdf.Sign";

        public RectangleF Bounds
        {
            get
            {
                if (Picture != null) return new RectangleF(0, 0, Picture.Width, Picture.Height);
                IEnumerable<Ink.Dot> all = Strokes.SelectMany(s => s); float a = all.Min(d => d.X - d.W), b = all.Min(d => d.Y - d.W), c = all.Max(d => d.X + d.W), e = all.Max(d => d.Y + d.W);
                return RectangleF.FromLTRB(a, b, Math.Max(a + 1, c), Math.Max(b + 1, e));
            }
        }

        /// <summary>Gemerkt wird nur auf Wunsch, verschlüsselt für diesen Benutzer auf diesem PC.</summary>
        public void Keep()
        {
            string text;
            if (Picture == null) text = "S" + Ink.Write(Strokes); else using (var m = new MemoryStream()) { Picture.Save(m, ImageFormat.Png); text = "P" + Convert.ToBase64String(m.ToArray()); }
            ToolBox.Write(Key, Protector.Lock(text));
        }
        public static void Forget() { ToolBox.Write(Key, null); }
        public static bool Known => ToolBox.Read(Key) != null;
        public static Signature Kept()
        {
            string text = Protector.Open(ToolBox.Read(Key));
            if (string.IsNullOrEmpty(text)) return null;
            if (text[0] == 'S') { List<List<Ink.Dot>> s = Ink.Read(text.Substring(1)); return s.Count == 0 ? null : new Signature { Strokes = s }; }
            try { using (var m = new MemoryStream(Convert.FromBase64String(text.Substring(1)))) using (var b = new Bitmap(m)) return new Signature { Picture = new Bitmap(b) }; } catch (Exception ex) when (ex is FormatException || ex is ArgumentException) { return null; }
        }

        /// <summary>Heller Grund wird durchsichtig, die Schrift bleibt; zugeschnitten auf das Geschriebene.</summary>
        public static Signature FromImage(Image from)
        {
            float k = Math.Min(1, Math.Min(1400f / from.Width, 700f / from.Height)); int w = Math.Max(1, (int)(from.Width * k)), h = Math.Max(1, (int)(from.Height * k));
            using (var b = new Bitmap(w, h, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(b)) { g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.DrawImage(from, new Rectangle(0, 0, w, h)); }
                var all = new int[w * h]; BitmapData d = b.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb); Marshal.Copy(d.Scan0, all, 0, all.Length);
                int left = w, top = h, right = 0, bottom = 0;
                for (int i = 0; i < all.Length; i++)
                {
                    int c = all[i], a = c >> 24 & 255, light = ((c >> 16 & 255) * 77 + (c >> 8 & 255) * 151 + (c & 255) * 28) >> 8;
                    int cover = a * Math.Clamp((215 - light) * 255 / 90, 0, 255) / 255; // ab 215 Papier, ab 125 volle Tinte
                    all[i] = cover << 24 | c & 0xFFFFFF;
                    if (cover > 60) { int x = i % w, y = i / w; left = Math.Min(left, x); right = Math.Max(right, x); top = Math.Min(top, y); bottom = Math.Max(bottom, y); }
                }
                Marshal.Copy(all, 0, d.Scan0, all.Length); b.UnlockBits(d);
                if (right <= left || bottom <= top) return null;
                Rectangle part = Rectangle.Intersect(Rectangle.FromLTRB(left - 3, top - 3, right + 4, bottom + 4), new Rectangle(0, 0, w, h));
                return new Signature { Picture = b.Clone(part, PixelFormat.Format32bppArgb) };
            }
        }

        /// <summary>In ein Feld zeichnen, Seitenverhältnis bleibt.</summary>
        public void Draw(Graphics g, RectangleF to, Color ink)
        {
            if (Picture != null) { g.DrawImage(Picture, to); return; }
            RectangleF b = Bounds; float k = to.Width / b.Width;
            using (var pen = new Pen(ink) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                foreach (List<Ink.Dot> s in Strokes) for (int i = 0; i < s.Count; i++) { Ink.Dot p = s[Math.Max(0, i - 1)], q = s[i]; pen.Width = Math.Max(0.1f, q.W * k); g.DrawLine(pen, to.X + (p.X - b.X) * k, to.Y + (p.Y - b.Y) * k, to.X + (q.X - b.X) * k + (s.Count == 1 ? 0.1f : 0), to.Y + (q.Y - b.Y) * k); }
        }
    }

    internal sealed class SignForm : Form
    {
        private readonly InkPad _pad = new InkPad { Width = 460, Height = 170, BackColor = Color.White, ForeColor = Color.FromArgb(0x10, 0x20, 0x60) };
        private readonly Toggle _keep = new Toggle { Text = L.T("SignKeep"), AutoSize = true, Checked = Signature.Known };
        public Signature Result { get; private set; }

        public SignForm()
        {
            Dialogs.Setup(this, L.T("PdfSign"));
            SuspendLayout();
            TableLayoutPanel t = Dialogs.Table(1);
            t.Controls.Add(new Label { Text = L.T("SignHint"), AutoSize = true, Tag = "hinweis", MaximumSize = new Size(460, 0), Margin = new Padding(3, 2, 3, 6) });
            t.Controls.Add(_pad);
            var row = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
            void B(string text, System.Action go) { var b = new Button { Text = text, AutoSize = true, MinimumSize = new Size(110, 30), Margin = new Padding(3, 6, 3, 3) }; b.Click += (s, e) => go(); row.Controls.Add(b); }
            B(L.T("SignClear"), _pad.Clear);
            B(L.T("SignPicture"), () =>
            {
                using (var d = new OpenFileDialog { Filter = L.T("FilterImages") + "|*.png;*.jpg;*.jpeg;*.bmp;*.gif" })
                {
                    if (d.ShowDialog(this) != DialogResult.OK) return;
                    try { using (Image i = Image.FromFile(d.FileName)) Result = Signature.FromImage(i); } catch (Exception ex) when (ex is ArgumentException || ex is OutOfMemoryException || ex is IOException || ex is ExternalException) { Result = null; }
                    if (Result == null) { Dialogs.Error(this, L.T("TimeLogoBad")); return; }
                    DialogResult = DialogResult.OK;
                }
            });
            t.Controls.Add(row); t.Controls.Add(_keep);
            Controls.Add(t); Controls.Add(Dialogs.OkCancel(this));
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            ThemedControls.Apply(this);
            _pad.BackColor = Color.White; _pad.ForeColor = Color.FromArgb(0x10, 0x20, 0x60);
            ResumeLayout(true);
            FormClosing += (s, e) =>
            {
                if (DialogResult != DialogResult.OK) return;
                if (Result == null) { if (_pad.Empty) { e.Cancel = true; return; } Result = new Signature { Strokes = Ink.Read(_pad.Data) }; }
                if (_keep.Checked) Result.Keep(); else Signature.Forget();
            };
        }
    }

    /// <summary>Text, Haken und Unterschrift auf eine PDF legen und als neue Datei speichern. Keine digitale Signatur im rechtlichen Sinn.</summary>
    internal sealed class PdfFillForm : Form
    {
        private enum Tool { Move, Text, Check, Cross, Sign }
        /// <summary>Lage in Punkt, Ursprung oben links der gezeigten Seite. Size: Schriftgrad oder Breite der Unterschrift.</summary>
        private sealed class Mark { public Tool Tool; public int Page; public float X, Y, Size; public string Text; public Color Color; public Signature Sign; }

        private readonly string _path; private readonly byte[] _file;
        private readonly List<(double Width, double Height)> _sizes;
        private PdfPicture _pdf; private Bitmap _picture; private int _page, _shownPage = -1, _shownWidth;
        private readonly List<Mark> _marks = new List<Mark>(); private Mark _chosen; private PointF _grab;
        private readonly Dictionary<Tool, Button> _tools = new Dictionary<Tool, Button>();
        private readonly Panel _desk = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
        private readonly Surface _paper = new Surface { AccessibleName = L.T("PdfFill") };
        private readonly Label _where = new Label { AutoSize = true, Margin = new Padding(6, 9, 6, 3) };
        private Tool _tool = Tool.Text; private Color _color = Color.Black; private float _size = 11, _zoom = 1; private Signature _sign; private TextBox _typing; private bool _saved = true, _drawing;
        private sealed class Surface : Control { public Surface() { SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable, true); } }

        public static void Choose() { using (var d = new OpenFileDialog { Filter = "PDF|*.pdf" }) if (d.ShowDialog() == DialogResult.OK) Show(d.FileName); }

        public static void Show(string path)
        {
            PdfFillForm form;
            try
            {
                if (new FileInfo(path).Length > 200L << 20) throw new FormatException();
                byte[] data = File.ReadAllBytes(path);
                form = new PdfFillForm(path, data, PdfTool.Sizes(data));
            }
            catch (NotSupportedException) { Dialogs.Error(null, L.T("PdfLocked")); return; }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { Dialogs.Error(null, ex.Message); return; }
            catch (Exception ex) when (ex is FormatException || ex is InvalidDataException || ex is ArgumentException || ex is OverflowException || ex is NullReferenceException || ex is InvalidOperationException || ex is KeyNotFoundException || ex is IndexOutOfRangeException) { Dialogs.Error(null, L.T("PdfBroken")); return; }
            form.Show(); form.Activate();
        }

        private PdfFillForm(string path, byte[] file, List<(double, double)> sizes)
        {
            _path = path; _file = file; _sizes = sizes;
            Dialogs.Setup(this, L.T("PdfFill") + ": " + Path.GetFileName(path));
            FormBorderStyle = FormBorderStyle.Sizable; MaximizeBox = true; ShowInTaskbar = true; StartPosition = FormStartPosition.Manual;
            SuspendLayout();
            var bar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Padding = new Padding(8, 8, 8, 4) };
            Button B(string text, System.Action go, string name = null) { var b = new Button { Text = text, AutoSize = true, MinimumSize = new Size(40, 30), Margin = new Padding(2), UseMnemonic = false }; if (name != null) b.AccessibleName = name; b.Click += (s, e) => { Commit(); go(); }; bar.Controls.Add(b); return b; }
            _tools[Tool.Text] = B(L.T("SnapText"), () => Use(Tool.Text)); _tools[Tool.Check] = B("✓", () => Use(Tool.Check), L.T("FillCheck")); _tools[Tool.Cross] = B("✕", () => Use(Tool.Cross), L.T("FillCross"));
            _tools[Tool.Sign] = B(L.T("PdfSign"), Sign); _tools[Tool.Move] = B(L.T("FillMove"), () => Use(Tool.Move));
            Button color = null; color = B(L.T("FillBlack"), () => { _color = _color == Color.Black ? Color.FromArgb(0x12, 0x30, 0x9A) : Color.Black; color.Text = _color == Color.Black ? L.T("FillBlack") : L.T("FillBlue"); if (_chosen != null) { _chosen.Color = _color; _paper.Invalidate(); } });
            B("−", () => Grow(1 / 1.12f), L.T("FillSmaller")); B("+", () => Grow(1.12f), L.T("FillLarger"));
            B(L.T("SnapUndo"), () => { if (_marks.Count > 0) { _marks.RemoveAt(_marks.Count - 1); _chosen = null; _paper.Invalidate(); } });
            B("‹", () => Turn(-1), L.T("MonthBack")); bar.Controls.Add(_where); B("›", () => Turn(1), L.T("MonthOn"));
            B(L.T("SnapSave"), Save);
            var note = new Label { Dock = DockStyle.Bottom, AutoSize = false, Height = 26, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(10, 0, 0, 0), Tag = "hinweis", AutoEllipsis = true, Text = Encoding.Latin1.GetString(file).Contains("/ByteRange", StringComparison.Ordinal) ? L.T("FillSigned") : L.T("FillHint") };
            _desk.Controls.Add(_paper); Controls.Add(_desk); Controls.Add(note); Controls.Add(bar);
            Rectangle area = Screen.FromPoint(Cursor.Position).WorkingArea;
            Size = new Size(Math.Min(area.Width * 9 / 10, (int)(980 * Native.ScaleAt(area.Location))), area.Height * 9 / 10);
            Location = new Point(area.X + (area.Width - Width) / 2, area.Y + (area.Height - Height) / 2);
            ThemedControls.Apply(this);
            ResumeLayout(true);
            _paper.Paint += (s, e) => PaintPaper(e.Graphics);
            _paper.MouseDown += Down; _paper.MouseMove += Drag; _paper.MouseUp += (s, e) => { if (_chosen != null && _tool == Tool.Move) _saved = false; };
            _paper.DoubleClick += (s, e) => { if (_chosen?.Tool == Tool.Text && _tool == Tool.Move) { Mark m = _chosen; _marks.Remove(m); Type(m); } };
            _desk.Resize += (s, e) => Fit();
            KeyPreview = true; KeyDown += Keyboard;
            Shown += (s, e) => { Fit(); Load1(); };
            FormClosing += (s, e) => { Commit(); if (!_saved && e.CloseReason == CloseReason.UserClosing && !MessageForm.Ask(this, L.T("PdfFill"), L.T("SnapDiscard"))) e.Cancel = true; };
            FormClosed += (s, e) => { _picture?.Dispose(); PdfPicture p = _pdf; _pdf = null; if (p != null && !_drawing) p.Dispose(); Dispose(); };
            Use(Tool.Text);
        }

        // ------------------------------------------------------------------ Seite

        private (double Width, double Height) Now => _sizes[_page];

        private async void Load1()
        {
            try { _pdf = await Task.Run(() => new PdfPicture(_file)); }
            catch (Exception ex) when (ex is COMException || ex is InvalidOperationException || ex is TimeoutException || ex is DllNotFoundException || ex is EntryPointNotFoundException || ex is OutOfMemoryException) { if (!IsDisposed) Dialogs.Error(this, L.T("FillNoView")); return; }
            if (IsDisposed) { _pdf.Dispose(); return; }
            Picture();
        }

        /// <summary>Holt das Bild der Seite; bei neuer Größe erst das alte gestreckt, dann scharf.</summary>
        private async void Picture()
        {
            if (_pdf == null || _drawing) return;
            int page = _page, width = Math.Max(50, _paper.Width);
            if (_shownPage == page && _shownWidth == width) return;
            _drawing = true; Bitmap b = null; PdfPicture pdf = _pdf;
            try { b = await Task.Run(() => pdf.Render(page, Math.Min(width, 4000))); } catch (Exception ex) when (ex is COMException || ex is InvalidOperationException || ex is TimeoutException || ex is ArgumentException || ex is OutOfMemoryException) { System.Diagnostics.Debug.WriteLine(ex.Message); }
            _drawing = false;
            if (IsDisposed) { b?.Dispose(); pdf.Dispose(); return; }
            if (b == null) return;
            _picture?.Dispose(); _picture = b; _shownPage = page; _shownWidth = width; _paper.Invalidate();
            Picture(); // inzwischen weitergeblättert oder vergrößert?
        }

        private void Fit()
        {
            (double w, double h) = Now;
            _zoom = (float)Math.Max(0.2, Math.Min((_desk.ClientSize.Width - 30) / w, 2.2 * DeviceDpi / 72));
            _paper.Size = new Size((int)(w * _zoom), (int)(h * _zoom));
            _paper.Location = new Point(Math.Max(0, (_desk.ClientSize.Width - _paper.Width) / 2), _paper.Height > _desk.ClientSize.Height ? _desk.AutoScrollPosition.Y : (_desk.ClientSize.Height - _paper.Height) / 2);
            _where.Text = L.T("PaperPageOf", _page + 1, _sizes.Count);
            _paper.Invalidate(); Picture();
        }

        private void Turn(int by) { if (_page + by < 0 || _page + by >= _sizes.Count) return; _page += by; _chosen = null; _desk.AutoScrollPosition = Point.Empty; Fit(); }

        private void PaintPaper(Graphics g)
        {
            g.Clear(Color.White);
            if (_picture != null && _shownPage == _page) { g.InterpolationMode = InterpolationMode.HighQualityBilinear; g.PixelOffsetMode = PixelOffsetMode.Half; g.DrawImage(_picture, _paper.ClientRectangle); }
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.ScaleTransform(_zoom, _zoom);
            foreach (Mark m in _marks.Where(m => m.Page == _page))
            {
                if (m.Tool == Tool.Sign) m.Sign.Draw(g, Box(m), m.Color);
                else using (GraphicsPath p = Shape(m)) using (var brush = new SolidBrush(m.Color)) g.FillPath(brush, p);
                if (m == _chosen) using (var pen = new Pen(Color.DodgerBlue, 1.2f / _zoom) { DashStyle = DashStyle.Dash }) { RectangleF b = Box(m); b.Inflate(3, 3); g.DrawRectangle(pen, b.X, b.Y, b.Width, b.Height); }
            }
        }

        private static GraphicsPath Shape(Mark m)
        {
            var p = new GraphicsPath { FillMode = FillMode.Winding };
            if (m.Tool == Tool.Text) { using (FontFamily f = SystemFonts.MessageBoxFont.FontFamily) p.AddString(m.Text, f, 0, m.Size, new PointF(m.X, m.Y), StringFormat.GenericTypographic); return p; }
            float s = m.Size * 1.15f; // Haken und Kreuz selbst gezeichnet, damit sie in jeder Schriftart gleich sind
            using (var line = new GraphicsPath()) using (var pen = new Pen(Color.Black, s * 0.14f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
            {
                if (m.Tool == Tool.Check) line.AddLines(new[] { new PointF(m.X + s * 0.1f, m.Y + s * 0.55f), new PointF(m.X + s * 0.38f, m.Y + s * 0.85f), new PointF(m.X + s * 0.9f, m.Y + s * 0.15f) });
                else { line.AddLine(m.X + s * 0.15f, m.Y + s * 0.15f, m.X + s * 0.85f, m.Y + s * 0.85f); line.StartFigure(); line.AddLine(m.X + s * 0.85f, m.Y + s * 0.15f, m.X + s * 0.15f, m.Y + s * 0.85f); }
                line.Widen(pen); p.AddPath(line, false);
            }
            return p;
        }

        private static RectangleF Box(Mark m)
        {
            if (m.Tool == Tool.Sign) { RectangleF b = m.Sign.Bounds; return new RectangleF(m.X, m.Y, m.Size, m.Size * b.Height / b.Width); }
            using (GraphicsPath p = Shape(m)) { RectangleF b = p.GetBounds(); return b.IsEmpty ? new RectangleF(m.X, m.Y, 10, m.Size) : b; }
        }

        // ------------------------------------------------------------------ Bedienung

        private void Use(Tool tool)
        {
            _tool = tool; if (tool != Tool.Move) _chosen = null;
            foreach (KeyValuePair<Tool, Button> t in _tools) { bool on = t.Key == tool; t.Value.Font = new Font(Font, on ? FontStyle.Bold | FontStyle.Underline : FontStyle.Regular); t.Value.AccessibleDescription = on ? L.T("SnapChosen") : null; }
            _paper.Cursor = tool == Tool.Text ? Cursors.IBeam : tool == Tool.Move ? Cursors.SizeAll : Cursors.Cross; _paper.Invalidate();
        }

        private void Sign()
        {
            if (_sign == null) _sign = Signature.Kept();
            if (_sign == null || _tool == Tool.Sign) { using (var f = new SignForm()) { if (f.ShowDialog(this) != DialogResult.OK) return; _sign = f.Result; } } // ein zweiter Klick ändert die Unterschrift
            Use(Tool.Sign);
        }

        private void Grow(float by) { if (_chosen != null) { _chosen.Size = Math.Clamp(_chosen.Size * by, 4, 500); _saved = false; _paper.Invalidate(); } else _size = Math.Clamp(_size * by, 5, 72); }

        private void Down(object s, MouseEventArgs e)
        {
            Commit();
            if (e.Button != MouseButtons.Left) return;
            _paper.Focus();
            float x = e.X / _zoom, y = e.Y / _zoom;
            Mark hit = _marks.LastOrDefault(m => { if (m.Page != _page) return false; RectangleF b = Box(m); b.Inflate(4, 4); return b.Contains(x, y); });
            if (hit != null || _tool == Tool.Move) { _chosen = hit; _grab = new PointF(x, y); if (hit != null && _tool != Tool.Move) Use(Tool.Move); _chosen = hit; _paper.Invalidate(); return; }
            var mark = new Mark { Tool = _tool, Page = _page, X = x, Y = y, Size = _size, Color = _color };
            if (_tool == Tool.Text) { mark.Y = y - _size * 0.7f; Type(mark); return; }
            if (_tool == Tool.Sign) { mark.Sign = _sign; mark.Size = 150; mark.X = x - 10; mark.Y = y - 150 * _sign.Bounds.Height / _sign.Bounds.Width * 0.8f; }
            else { mark.X -= _size * 0.58f; mark.Y -= _size * 0.58f; }
            _marks.Add(mark); _saved = false;
            if (_tool == Tool.Sign) { Use(Tool.Move); _chosen = mark; _grab = new PointF(x, y); }
            _paper.Invalidate();
        }

        private void Drag(object s, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left || _chosen == null || _tool != Tool.Move) return;
            float x = e.X / _zoom, y = e.Y / _zoom; _chosen.X += x - _grab.X; _chosen.Y += y - _grab.Y; _grab = new PointF(x, y); _saved = false; _paper.Invalidate();
        }

        private void Type(Mark m)
        {
            _typing = new TextBox { Location = new Point((int)(m.X * _zoom) - 3, (int)(m.Y * _zoom) - 2), Width = Math.Clamp(_paper.Width - (int)(m.X * _zoom), 80, 420), Font = new Font(SystemFonts.MessageBoxFont.FontFamily, Math.Max(9, m.Size * _zoom), GraphicsUnit.Pixel), BorderStyle = BorderStyle.FixedSingle, BackColor = Color.FromArgb(0xFF, 0xFB, 0xE0), ForeColor = m.Color, MaxLength = 300, Text = m.Text ?? "", Tag = m, AccessibleName = L.T("SnapText") };
            _typing.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; Commit(); } else if (e.KeyCode == Keys.Escape) { e.SuppressKeyPress = true; e.Handled = true; _typing.Text = ""; Commit(); } };
            _paper.Controls.Add(_typing); _typing.Focus(); _typing.SelectAll(); _paper.Invalidate();
        }

        private void Commit()
        {
            if (_typing == null) return;
            TextBox box = _typing; _typing = null; var m = (Mark)box.Tag; m.Text = box.Text.Trim();
            _paper.Controls.Remove(box); box.Dispose();
            if (m.Text.Length > 0) { _marks.Add(m); _saved = false; }
            _paper.Invalidate();
        }

        private void Keyboard(object s, KeyEventArgs e)
        {
            if (_typing != null) return;
            float step = e.Shift ? 10 : 1;
            if (e.KeyCode == Keys.Escape) { if (_chosen != null) { _chosen = null; _paper.Invalidate(); } else Close(); }
            else if (e.Control && e.KeyCode == Keys.S) Save();
            else if (e.KeyCode == Keys.PageDown) Turn(1); else if (e.KeyCode == Keys.PageUp) Turn(-1);
            else if (_chosen != null && e.KeyCode == Keys.Delete) { _marks.Remove(_chosen); _chosen = null; _saved = false; _paper.Invalidate(); }
            else if (_chosen != null && _paper.Focused && (e.KeyCode == Keys.Left || e.KeyCode == Keys.Right || e.KeyCode == Keys.Up || e.KeyCode == Keys.Down)) { _chosen.X += e.KeyCode == Keys.Left ? -step : e.KeyCode == Keys.Right ? step : 0; _chosen.Y += e.KeyCode == Keys.Up ? -step : e.KeyCode == Keys.Down ? step : 0; _paper.Invalidate(); }
            else return;
            e.Handled = e.SuppressKeyPress = true;
        }

        // ------------------------------------------------------------------ Speichern

        private static string Rgb(Color c) { return PdfPages.N(c.R / 255.0) + " " + PdfPages.N(c.G / 255.0) + " " + PdfPages.N(c.B / 255.0); }

        /// <summary>Umrisse statt Schrift: So geht jedes Zeichen, und das Ergebnis sieht überall gleich aus.</summary>
        private static void Outline(StringBuilder to, GraphicsPath path, double height)
        {
            if (path.PointCount == 0) return;
            PointF[] p = path.PathPoints; byte[] t = path.PathTypes; string At(PointF q) => PdfPages.N(q.X) + " " + PdfPages.N(height - q.Y) + " ";
            for (int i = 0; i < p.Length; i++)
            {
                int kind = t[i] & 7;
                if (kind == 0) to.Append(At(p[i])).Append("m\n");
                else if (kind == 1) to.Append(At(p[i])).Append("l\n");
                else if (kind == 3 && i + 2 < p.Length) { to.Append(At(p[i])).Append(At(p[i + 1])).Append(At(p[i + 2])).Append("c\n"); i += 2; }
                if ((t[i] & 0x80) != 0) to.Append("h\n");
            }
        }

        private byte[] Make()
        {
            var pages = new Dictionary<int, PdfOverlay>();
            foreach (Mark m in _marks)
            {
                if (!pages.TryGetValue(m.Page + 1, out PdfOverlay o)) pages[m.Page + 1] = o = new PdfOverlay();
                double h = _sizes[m.Page].Height;
                if (m.Tool != Tool.Sign) { using (GraphicsPath p = Shape(m)) { o.Commands.Append(Rgb(m.Color) + " rg\n"); Outline(o.Commands, p, h); o.Commands.Append("f\n"); } continue; }
                RectangleF box = Box(m), from = m.Sign.Bounds;
                if (m.Sign.Picture != null)
                {
                    Bitmap b = m.Sign.Picture; var rgb = new byte[b.Width * b.Height * 3]; var alpha = new byte[b.Width * b.Height]; var row = new int[b.Width];
                    BitmapData d = b.LockBits(new Rectangle(Point.Empty, b.Size), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
                    for (int y = 0, i = 0; y < b.Height; y++) { Marshal.Copy(d.Scan0 + y * d.Stride, row, 0, b.Width); for (int x = 0; x < b.Width; x++, i++) { rgb[i * 3] = (byte)(row[x] >> 16); rgb[i * 3 + 1] = (byte)(row[x] >> 8); rgb[i * 3 + 2] = (byte)row[x]; alpha[i] = (byte)(row[x] >> 24); } }
                    b.UnlockBits(d);
                    o.Draw(new PdfOverlay.Picture { Width = b.Width, Height = b.Height, Rgb = rgb, Alpha = alpha }, box.X, h - box.Bottom, box.Width, box.Height);
                    continue;
                }
                float k = box.Width / from.Width;
                o.Commands.Append(Rgb(m.Color) + " RG 1 J 1 j\n");
                foreach (List<Ink.Dot> s in m.Sign.Strokes) for (int i = 0; i < s.Count; i++)
                    { Ink.Dot p = s[Math.Max(0, i - 1)], q = s[i]; o.Commands.Append(PdfPages.N(q.W * k) + " w " + PdfPages.N(box.X + (p.X - from.X) * k) + " " + PdfPages.N(h - box.Y - (p.Y - from.Y) * k) + " m " + PdfPages.N(box.X + (q.X - from.X) * k) + " " + PdfPages.N(h - box.Y - (q.Y - from.Y) * k) + " l S\n"); }
            }
            return PdfTool.Stamp(_file, pages);
        }

        private void Save()
        {
            Commit();
            using (var d = new SaveFileDialog { Filter = "PDF|*.pdf", InitialDirectory = Path.GetDirectoryName(_path), FileName = Path.GetFileNameWithoutExtension(_path) + " " + L.T("FillDone") + ".pdf", AddExtension = true })
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                try { byte[] all = Make(); string temp = d.FileName + ".tmp"; File.WriteAllBytes(temp, all); File.Move(temp, d.FileName, true); _saved = true; Helpers.Say(L.T("PaperSaved", Path.GetFileName(d.FileName)), 4); }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { Dialogs.Error(this, ex.Message); }
                catch (Exception ex) when (ex is FormatException || ex is InvalidDataException || ex is ArgumentException || ex is OverflowException || ex is NullReferenceException || ex is InvalidOperationException || ex is KeyNotFoundException) { Dialogs.Error(this, L.T("PdfBroken")); }
            }
        }
    }
}
