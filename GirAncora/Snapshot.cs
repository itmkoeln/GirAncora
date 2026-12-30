using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using static GirAncora.Gadgets;

namespace GirAncora
{
    /// <summary>Bildschirmfoto: Bereich, Fenster, Monitor oder langes Fenster. Es liegt gleich in der Zwischenablage, eine kleine Vorschau führt zum Bearbeiten, Speichern und Anheften.</summary>
    internal static class Snapshot
    {
        public const string Action = "Snapshot", ReadQr = "ReadQr";
        public const int Area = 0, Window = 1, Full = 2, Long = 3;
        internal static readonly Gadget[] Gadgets =
        {
            new Gadget { Action = Action, Feature = Features.Helpers, Name = () => L.T("Snapshot"), Rgb = 0xB2456E, Group = 2, Open = () => MiniForm.Open<SnapForm>(),
                Draw = (g, pen, brush) => { g.DrawLines(pen, new[] { P(-27, -14), P(-13, -14), P(-8, -22), P(8, -22), P(13, -14), P(27, -14), P(27, 20), P(-27, 20), P(-27, -14) }); g.DrawEllipse(pen, -10, -8, 20, 20); } },
            new Gadget { Action = ReadQr, Feature = Features.Helpers, Name = () => L.T("ReadQr"), Rgb = 0x37566B, Group = 2, Open = () => RegionForm.Pick(L.T("ReadQrHint"), QrScreen.Read),
                Draw = (g, pen, brush) => { foreach (int x in new[] { -1, 1 }) foreach (int y in new[] { -1, 1 }) g.DrawLines(pen, new[] { P(x * 27, y * 15), P(x * 27, y * 26), P(x * 15, y * 26) }); g.FillRectangle(brush, -14, -14, 11, 11); g.FillRectangle(brush, 4, -14, 11, 11); g.FillRectangle(brush, -14, 4, 11, 11); g.FillRectangle(brush, 4, 4, 5, 5); g.FillRectangle(brush, 10, 10, 5, 5); } }
        };

        /// <summary>Eigene Taste: gleich den Bereich wählen.</summary>
        public static void Quick() { RegionForm.Pick(L.T("SnapAreaHint"), Done); }

        internal static Bitmap Of(Rectangle area)
        {
            area = Rectangle.Intersect(area, SystemInformation.VirtualScreen);
            if (area.Width < 1 || area.Height < 1) return null;
            var shot = new Bitmap(area.Width, area.Height, PixelFormat.Format32bppRgb);
            try { using (Graphics g = Graphics.FromImage(shot)) g.CopyFromScreen(area.Location, Point.Empty, area.Size); return shot; }
            catch (System.ComponentModel.Win32Exception) { shot.Dispose(); return null; } // gesperrter Bildschirm
        }

        /// <summary>Übernimmt das Bild: Zwischenablage und Vorschau.</summary>
        internal static void Done(Bitmap shot)
        {
            if (shot == null) { Helpers.Say(L.T("SnapFailed"), 4); return; }
            bool copied = Put(shot);
            new SnapPreview(shot, copied).Show();
        }

        internal static bool Put(Image image)
        {
            try { Clipboard.SetImage(image); return true; }
            catch (ExternalException) { return false; } // gerade von einem anderen Programm belegt
        }

        internal static string Folder()
        {
            string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "GirAncora");
            Directory.CreateDirectory(folder);
            return folder;
        }
        internal static string FileName => L.T("SnapFile") + " " + DateTime.Now.ToString("yyyy-MM-dd HH-mm-ss", CultureInfo.InvariantCulture) + ".png";

        /// <summary>Ohne Rückfrage in den Bilderordner; Fehlertext oder null.</summary>
        internal static string Save(Image image, out string file)
        {
            file = null;
            try { file = Path.Combine(Folder(), FileName); image.Save(file, ImageFormat.Png); return null; }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ExternalException || ex is ArgumentException) { return ex is ExternalException ? L.T("SnapNotSaved") : ex.Message; }
        }
    }

    internal sealed class SnapForm : MiniForm
    {
        private static readonly int[] Delays = { 0, 3, 5, 10 };
        private readonly List<AppWindow> _all = AppWindows.All();
        private readonly ComboBox _what, _window, _delay;

        public SnapForm() : base(L.T("Snapshot"))
        {
            string[] was = (ToolBox.Read(Snapshot.Action) ?? "0|0").Split('|');
            int Was(int i, int count) => i < was.Length && int.TryParse(was[i], out int v) && v >= 0 && v < count ? v : 0;
            _what = Combo(300, Was(0, 4), L.T("CaptureArea"), L.T("CaptureWindow"), L.T("CaptureScreen"), L.T("SnapLong"));
            _what.AccessibleName = L.T("Snapshot");
            _window = Combo(300, 0, _all.Select(w => w.Title.Length > 60 ? w.Title.Substring(0, 60) + "…" : w.Title).ToArray());
            _window.AccessibleName = L.T("CaptureWindow");
            _delay = Combo(300, Was(1, 4), Delays.Select(d => d == 0 ? L.T("SnapNow") : L.T("SnapDelay", d)).ToArray());
            _delay.AccessibleName = L.T("SnapDelayName");
            Label note = Hint(L.T("SnapLongHint"), 300);
            Button go = Btn(L.T("SnapTake"), Go);
            void Fit() { int w = _what.SelectedIndex; _window.Visible = w == Snapshot.Window || w == Snapshot.Long; note.Visible = w == Snapshot.Long; go.Enabled = !_window.Visible || _all.Count > 0; }
            _what.SelectedIndexChanged += (s, e) => Fit();
            foreach (Control c in new Control[] { _what, _window, _delay, note, go }) T.Controls.Add(c);
            T.Controls.Add(Hint(L.T("SnapHint", new ShortcutMap(Features.Settings().Shortcuts)[DockAction.Snapshot]), 300));
            Fit();
            Finish();
            AcceptButton = go;
        }

        private void Go()
        {
            int what = _what.SelectedIndex, delay = Delays[_delay.SelectedIndex];
            IntPtr window = _window.Visible && _window.SelectedIndex >= 0 ? _all[_window.SelectedIndex].Handle : IntPtr.Zero;
            ToolBox.Write(Snapshot.Action, what + "|" + _delay.SelectedIndex);
            Screen here = Screen.FromControl(this);
            Close();
            if (window != IntPtr.Zero) AppWindows.Activate(window);
            void Take()
            {
                if (what == Snapshot.Area) Snapshot.Quick();
                else if (what == Snapshot.Full) Snapshot.Done(Snapshot.Of(here.Bounds));
                else if (what == Snapshot.Window) Snapshot.Done(Snapshot.Of(Capture1.FrameOf(window)));
                else new Scroller(window).Start();
            }
            if (delay > 0) { new SnapCount(here, delay, Take).Show(); return; }
            var wait = new Timer { Interval = window == IntPtr.Zero ? 300 : 550 }; // erst müssen die Fenster weg oder vorn sein
            wait.Tick += (s, e) => { wait.Dispose(); Take(); };
            wait.Start();
        }
    }

    /// <summary>Zählt sichtbar herunter, ohne den Fokus zu nehmen, damit offene Menüs offen bleiben. Klick bricht ab.</summary>
    internal sealed class SnapCount : Form
    {
        private readonly Timer _tick = new Timer { Interval = 1000 };
        private int _left;
        protected override bool ShowWithoutActivation => true;
        protected override CreateParams CreateParams { get { CreateParams p = base.CreateParams; p.ExStyle |= Native.WS_EX_TOOLWINDOW | 0x08000000 | 0x8; return p; } }
        protected override void WndProc(ref Message m) { if (m.Msg == 0x21) { m.Result = new IntPtr(3); return; } base.WndProc(ref m); }

        public SnapCount(Screen screen, int seconds, System.Action take)
        {
            _left = seconds;
            float u = Native.ScaleAt(screen.Bounds.Location);
            int side = (int)(92 * u);
            Text = L.T("Snapshot"); AutoScaleMode = AutoScaleMode.None; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual; DoubleBuffered = true;
            Palette look = ThemedControls.Current;
            BackColor = look?.Back ?? Color.FromArgb(32, 32, 32);
            Rectangle area = screen.WorkingArea;
            Bounds = new Rectangle(area.Right - side - (int)(24 * u), area.Bottom - side - (int)(24 * u), side, side);
            using (var round = new GraphicsPath()) { round.AddEllipse(0, 0, side, side); Region = new Region(round); }
            Paint += (s, e) =>
            {
                e.Graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
                using (var font = new Font(Font.FontFamily, side * 0.44f, FontStyle.Bold, GraphicsUnit.Pixel)) using (var brush = new SolidBrush(look?.Text ?? Color.White)) using (var f = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                    e.Graphics.DrawString(_left.ToString(), font, brush, new RectangleF(0, 0, side, side), f);
            };
            _tick.Tick += (s, e) =>
            {
                if (--_left > 0) { Invalidate(); return; }
                Hide(); _tick.Stop();
                var gone = new Timer { Interval = 120 };
                gone.Tick += (a, b) => { gone.Dispose(); Close(); take(); };
                gone.Start();
            };
            MouseDown += (s, e) => Close();
            FormClosed += (s, e) => { _tick.Dispose(); Dispose(); };
            Shown += (s, e) => _tick.Start();
        }
    }

    /// <summary>Blättert ein Fenster mit dem Mausrad durch und setzt die Bilder zusammen. Esc hört auf, das bis dahin Aufgenommene bleibt.</summary>
    internal sealed class Scroller
    {
        private const int MaxHeight = 20000;
        private readonly IntPtr _window;
        private readonly Rectangle _area;
        private readonly Timer _tick = new Timer { Interval = 90 };
        private readonly Point _was = Cursor.Position;
        private LongShot _shot;
        private int[] _before;
        private int _waits, _steps;

        public Scroller(IntPtr window) { _window = window; _area = Capture1.FrameOf(window); }

        public void Start()
        {
            if (_area.Width < 120 || _area.Height < 120) { Snapshot.Done(null); return; }
            Cursor.Position = new Point(_area.X + _area.Width / 2, _area.Y + _area.Height * 3 / 5);
            _tick.Tick += (s, e) => Step();
            _tick.Start();
        }

        private int[] Take()
        {
            using (Bitmap b = Snapshot.Of(_area))
            {
                if (b == null || b.Width != _area.Width || b.Height != _area.Height) return null;
                var all = new int[b.Width * b.Height];
                BitmapData d = b.LockBits(new Rectangle(Point.Empty, b.Size), ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb);
                for (int y = 0; y < b.Height; y++) Marshal.Copy(d.Scan0 + y * d.Stride, all, y * b.Width, b.Width);
                b.UnlockBits(d);
                return all;
            }
        }

        private void Step()
        {
            if ((Native.GetAsyncKeyState(0x1B) & 0x8000) != 0 || Native.GetForegroundWindow() != _window) { End(); return; }
            int[] now = Take();
            if (now == null) { End(); return; }
            // Viele Programme rollen weich: warten, bis zwei Bilder gleich sind, aber nicht ewig, falls sich etwas dreht
            if (_before == null || !now.AsSpan().SequenceEqual(_before) && _waits++ < 14) { _before = now; return; }
            _before = null; _waits = 0;
            if (_shot == null) _shot = new LongShot(now, _area.Width, _area.Height);
            else if (!_shot.Add(now)) { End(); return; }
            if (_shot.Height >= MaxHeight || ++_steps > 120) { End(); return; }
            Native.mouse_event(0x800, 0, 0, _area.Height < 500 ? -120 : -240, IntPtr.Zero);
        }

        private void End()
        {
            _tick.Dispose();
            Cursor.Position = _was;
            if (_shot == null) { Snapshot.Done(null); return; }
            int[] all = _shot.Result();
            var result = new Bitmap(_shot.Width, _shot.Height, PixelFormat.Format32bppRgb);
            BitmapData d = result.LockBits(new Rectangle(Point.Empty, result.Size), ImageLockMode.WriteOnly, PixelFormat.Format32bppRgb);
            for (int y = 0; y < result.Height; y++) Marshal.Copy(all, y * result.Width, d.Scan0 + y * d.Stride, result.Width);
            result.UnlockBits(d);
            Snapshot.Done(result);
        }
    }

    /// <summary>Kleine Vorschau am Rand: Klick öffnet den Editor. Verschwindet von selbst, solange der Zeiger nicht darauf steht.</summary>
    internal sealed class SnapPreview : Form
    {
        private static SnapPreview _open;
        private readonly Bitmap _shot;
        private readonly Timer _tick = new Timer { Interval = 250 };
        private DateTime _until = DateTime.UtcNow.AddSeconds(8);
        private bool _taken; // das Bild gehört jetzt jemand anderem

        protected override bool ShowWithoutActivation => true;
        protected override CreateParams CreateParams { get { CreateParams p = base.CreateParams; p.ExStyle |= Native.WS_EX_TOOLWINDOW | 0x8; p.ClassStyle |= 0x20000; return p; } }

        public SnapPreview(Bitmap shot, bool copied)
        {
            _open?.Close();
            _open = this; _shot = shot;
            Dialogs.Setup(this, L.T("Snapshot"));
            FormBorderStyle = FormBorderStyle.None; StartPosition = FormStartPosition.Manual;
            SuspendLayout();
            TableLayoutPanel t = Dialogs.Table(1);
            t.Padding = new Padding(8);
            var picture = new Canvas(250, 140, L.T("SnapEdit"), (g, size) =>
            {
                float f = Math.Min(1, Math.Min(size.Width / (float)shot.Width, size.Height / (float)shot.Height)), w = shot.Width * f, h = shot.Height * f;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(shot, (size.Width - w) / 2, (size.Height - h) / 2, w, h);
            }) { Cursor = Cursors.Hand };
            picture.Click += (s, e) => Edit();
            t.Controls.Add(picture);
            t.Controls.Add(new Label { Text = copied ? L.T("SnapCopied") : L.T("SnapNotCopied"), AutoSize = true, Tag = "hinweis", MaximumSize = new Size(250, 0), Margin = new Padding(3, 4, 3, 2) });
            var row = new FlowLayoutPanel { AutoSize = true, MaximumSize = new Size(262, 0), Margin = Padding.Empty };
            void Add(string text, System.Action go) { var b = new Button { Text = text, AutoSize = true, MinimumSize = new Size(76, 28), Margin = new Padding(3) }; b.Click += (s, e) => go(); row.Controls.Add(b); }
            Add(L.T("SnapEdit"), Edit);
            Add(L.T("SnapSave"), Save);
            Add(L.T("SnapPin"), () => { Bitmap b = Release(); Close(); new SnapPin(b).Show(); });
            t.Controls.Add(row);
            Controls.Add(t);
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            ThemedControls.Apply(this);
            ResumeLayout(true);
            Load += (s, e) => { Rectangle area = Screen.FromPoint(Cursor.Position).WorkingArea; int gap = (int)(16 * Native.ScaleAt(area.Location)); Location = new Point(area.Right - Width - gap, area.Bottom - Height - gap); };
            _tick.Tick += (s, e) => { if (Bounds.Contains(Cursor.Position) || ContainsFocus) _until = DateTime.UtcNow.AddSeconds(4); else if (DateTime.UtcNow > _until) Close(); };
            _tick.Start();
            KeyPreview = true;
            KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Close(); };
            FormClosed += (s, e) => { if (_open == this) _open = null; _tick.Dispose(); if (!_taken) _shot.Dispose(); Dispose(); };
        }

        private Bitmap Release() { _taken = true; return _shot; }
        private void Edit() { Bitmap b = Release(); Close(); new SnapEditor(b).Show(); }
        private void Save()
        {
            string wrong = Snapshot.Save(_shot, out string file);
            Close();
            Helpers.Say(wrong ?? L.T("SnapSaved", Path.GetFileName(file)), 4);
        }
    }

    /// <summary>Bild bleibt als kleines Fenster vorn: ziehen verschiebt, das Mausrad ändert die Größe, Doppelklick oder Esc schließt.</summary>
    internal sealed class SnapPin : Form
    {
        private readonly Bitmap _shot;
        private Point? _from;
        private float _zoom = 1;
        protected override CreateParams CreateParams { get { CreateParams p = base.CreateParams; p.ExStyle |= Native.WS_EX_TOOLWINDOW; p.ClassStyle |= 0x20000; return p; } }

        public SnapPin(Bitmap shot)
        {
            _shot = shot;
            Text = L.T("SnapPin"); AccessibleName = L.T("SnapPinHint"); AutoScaleMode = AutoScaleMode.None; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual; DoubleBuffered = true; KeyPreview = true; Cursor = Cursors.SizeAll; BackColor = Color.White;
            Rectangle area = Screen.FromPoint(Cursor.Position).WorkingArea;
            _zoom = Math.Min(1, Math.Min(area.Width * 0.6f / shot.Width, area.Height * 0.6f / shot.Height));
            Size = Now();
            Location = new Point(area.X + (area.Width - Width) / 2, area.Y + (area.Height - Height) / 2);
            var menu = new ContextMenuStrip();
            ThemedControls.Style(menu);
            menu.Items.Add(L.T("SnapCopy"), null, (s, e) => Helpers.Say(Snapshot.Put(_shot) ? L.T("Copied") : L.T("SnapNotCopied"), 2));
            menu.Items.Add(L.T("SnapEdit"), null, (s, e) => new SnapEditor(new Bitmap(_shot)).Show());
            menu.Items.Add(L.T("SnapSave"), null, (s, e) => { string wrong = Snapshot.Save(_shot, out string file); Helpers.Say(wrong ?? L.T("SnapSaved", Path.GetFileName(file)), 4); });
            menu.Items.Add(L.T("Close"), null, (s, e) => Close());
            ContextMenuStrip = menu;
            Paint += (s, e) => { e.Graphics.InterpolationMode = _zoom == 1 ? InterpolationMode.NearestNeighbor : InterpolationMode.HighQualityBicubic; e.Graphics.PixelOffsetMode = PixelOffsetMode.Half; e.Graphics.DrawImage(_shot, ClientRectangle); using (var pen = new Pen(Color.FromArgb(120, 128, 128, 128))) e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1); };
            MouseDown += (s, e) => { if (e.Button == MouseButtons.Left) _from = e.Location; };
            MouseMove += (s, e) => { if (_from is Point p && e.Button == MouseButtons.Left) Location = new Point(Left + e.X - p.X, Top + e.Y - p.Y); };
            MouseUp += (s, e) => _from = null;
            MouseWheel += (s, e) => Zoom(e.Delta > 0 ? 1.12f : 1 / 1.12f);
            DoubleClick += (s, e) => Close();
            KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Escape) Close();
                else if (e.KeyCode == Keys.Add || e.KeyCode == Keys.Oemplus) Zoom(1.12f);
                else if (e.KeyCode == Keys.Subtract || e.KeyCode == Keys.OemMinus) Zoom(1 / 1.12f);
                else if (e.KeyCode == Keys.Left) Left -= 10; else if (e.KeyCode == Keys.Right) Left += 10; else if (e.KeyCode == Keys.Up) Top -= 10; else if (e.KeyCode == Keys.Down) Top += 10;
            };
            FormClosed += (s, e) => { menu.Dispose(); _shot.Dispose(); Dispose(); };
        }

        private Size Now() { return new Size(Math.Max(40, (int)(_shot.Width * _zoom)), Math.Max(24, (int)(_shot.Height * _zoom))); }
        private void Zoom(float by)
        {
            float next = Math.Clamp(_zoom * by, 0.05f, 6);
            if (Math.Abs(next - 1) < 0.06f && Math.Abs(_zoom - 1) > 0.001f) next = 1; // bei Originalgröße kurz einrasten
            if (_shot.Width * next > 8000 || _shot.Height * next > 8000) return;
            _zoom = next;
            Size to = Now();
            Bounds = new Rectangle(Left + (Width - to.Width) / 2, Top + (Height - to.Height) / 2, to.Width, to.Height);
            Invalidate();
        }
    }

    /// <summary>QR-Codes aus dem gewählten Bereich. Ein Link öffnet sich erst nach Rückfrage, die Adresse steht vollständig da.</summary>
    internal static class QrScreen
    {
        public static void Read(Bitmap part)
        {
            int w = part.Width, h = part.Height; var gray = new byte[w * h];
            using (part)
            {
                var row = new int[w];
                BitmapData d = part.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
                for (int y = 0; y < h; y++) { Marshal.Copy(d.Scan0 + y * d.Stride, row, 0, w); for (int x = 0; x < w; x++) gray[y * w + x] = (byte)(((row[x] >> 16 & 255) * 77 + (row[x] >> 8 & 255) * 151 + (row[x] & 255) * 28) >> 8); }
                part.UnlockBits(d);
            }
            System.Threading.Tasks.Task.Run(() => QrRead.All(gray, w, h)).ContinueWith(t =>
            {
                if (t.IsFaulted || t.Result.Count == 0) { Helpers.Say(L.T("ReadQrNone"), 5); return; }
                Show(t.Result[0], t.Result.Count);
            }, System.Threading.Tasks.TaskScheduler.FromCurrentSynchronizationContext());
        }

        /// <summary>Nur http und https gelten als Link.</summary>
        internal static bool IsLink(string text) { return text.Length < 2000 && !text.Any(char.IsWhiteSpace) && Uri.TryCreate(text, UriKind.Absolute, out Uri u) && (u.Scheme == Uri.UriSchemeHttp || u.Scheme == Uri.UriSchemeHttps) && u.UserInfo.Length == 0; }

        private static void Show(string text, int count) 
        {
            var wait = new Timer { Interval = 450 }; // das Dock kommt nach der Auswahl erst wieder, das Fenster soll daneben stehen
            wait.Tick += (s, e) => { wait.Dispose(); ToolBox.Show(new QrFoundForm(text, count)); };
            wait.Start();
        }

        private sealed class QrFoundForm : MiniForm
        {
            public QrFoundForm(string text, int count) : base(L.T("ReadQr"))
            {
                var box = new TextBox { Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Width = 380, Height = 92, Text = text.Replace("\r\n", "\n").Replace("\n", "\r\n"), AccessibleName = L.T("ReadQr") };
                T.Controls.Add(box);
                bool link = IsLink(text);
                if (link) T.Controls.Add(Hint(L.T("ReadQrLink", new Uri(text).IdnHost)));
                if (count > 1) T.Controls.Add(Hint(L.T("ReadQrMore", count)));
                Button copy = Btn(L.T("SnapCopy"), () => { Copy(text); Close(); });
                T.Controls.Add(link ? Row(copy, Btn(L.T("ReadQrOpen"), () => { string wrong = ToolBox.Start(new Uri(text).AbsoluteUri); if (wrong != null) Helpers.Say(wrong, 5); Close(); })) : copy);
                Finish();
                AcceptButton = copy;
                Shown += (s, e) => { box.Select(0, 0); copy.Select(); };
            }
        }
    }
}
