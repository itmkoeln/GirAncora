using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace GirAncora
{
    /// <summary>Pfeile, Rahmen, Text, Marker, Nummern, Verpixeln und Schwärzen. Beim Kopieren und Speichern wird alles fest ins Bild gerechnet.</summary>
    internal sealed class SnapEditor : Form
    {
        internal enum Tool { Arrow, Frame, Pen, Marker, Text, Number, Pixel, Black, Crop }

        internal sealed class Mark
        {
            public Tool Tool; public Color Color; public float Width; public string Text; public int Number;
            public readonly List<PointF> Points = new List<PointF>();
            public RectangleF Box { get { PointF a = Points[0], b = Points[^1]; return RectangleF.FromLTRB(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Max(a.X, b.X), Math.Max(a.Y, b.Y)); } }
        }

        private static readonly Color[] Colors = { Color.FromArgb(0xE5, 0x30, 0x30), Color.FromArgb(0xFF, 0xC8, 0x1E), Color.FromArgb(0x2E, 0xB8, 0x5C), Color.FromArgb(0x2B, 0x8C, 0xFF), Color.FromArgb(0x1A, 0x1A, 0x1A), Color.White };
        private readonly Bitmap _shot;
        private readonly List<Mark> _marks = new List<Mark>();
        private readonly Dictionary<Tool, Button> _tools = new Dictionary<Tool, Button>();
        private readonly Surface _paper;
        private readonly Panel _desk = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
        private Tool _tool = Tool.Arrow;
        private Color _color = Colors[0], _quiet;
        private float _width;
        private Mark _now;
        private TextBox _typing;
        private bool _saved = true;

        /// <summary>Zeichenfläche ohne Flackern, mit der Tastatur erreichbar.</summary>
        private sealed class Surface : Control
        {
            public Surface() { SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable, true); }
        }

        public SnapEditor(Bitmap shot)
        {
            _shot = shot;
            _width = Math.Max(3, Math.Min(shot.Width, 1600) / 260f);
            Dialogs.Setup(this, L.T("SnapEditTitle"));
            FormBorderStyle = FormBorderStyle.Sizable; MaximizeBox = true; ShowInTaskbar = true; StartPosition = FormStartPosition.Manual;
            SuspendLayout();
            var bar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Padding = new Padding(8, 8, 8, 4) };
            Button B(string text, System.Action go, string tip = null)
            {
                var b = new Button { Text = text, AutoSize = true, MinimumSize = new Size(40, 30), Margin = new Padding(2), UseMnemonic = false };
                if (tip != null) b.AccessibleName = tip;
                b.Click += (s, e) => { Commit(); go(); };
                bar.Controls.Add(b);
                return b;
            }
            foreach ((Tool tool, string name) in new[] { (Tool.Arrow, L.T("SnapArrow")), (Tool.Frame, L.T("SnapFrame")), (Tool.Pen, L.T("SnapPen")), (Tool.Marker, L.T("SnapMarker")), (Tool.Text, L.T("SnapText")), (Tool.Number, L.T("SnapNumber")), (Tool.Pixel, L.T("SnapPixel")), (Tool.Black, L.T("SnapBlack")), (Tool.Crop, L.T("SnapCrop")) })
                _tools[tool] = B(name, () => Use(tool));
            var colors = new Canvas(Colors.Length * 28, 30, L.T("SnapColor"), (g, size) =>
            {
                for (int i = 0; i < Colors.Length; i++)
                {
                    float d = size.Height * 0.6f, step = size.Width / (float)Colors.Length, x = step * i + (step - d) / 2, y = (size.Height - d) / 2;
                    using (var brush = new SolidBrush(Colors[i])) g.FillEllipse(brush, x, y, d, d);
                    using (var pen = new Pen(Colors[i] == _color ? ThemedControls.Current?.Accent ?? Color.DodgerBlue : Color.Gray, Colors[i] == _color ? 3 : 1)) g.DrawEllipse(pen, x - 2, y - 2, d + 4, d + 4);
                }
            }) { Cursor = Cursors.Hand };
            colors.MouseDown += (s, e) => { Commit(); _color = Colors[Math.Clamp(e.X * Colors.Length / colors.Width, 0, Colors.Length - 1)]; colors.Invalidate(); };
            bar.Controls.Add(colors);
            B("−", () => Thick(1 / 1.35f), L.T("SnapThinner")); B("+", () => Thick(1.35f), L.T("SnapThicker"));
            B(L.T("SnapUndo"), Undo);
            B(L.T("SnapCopy"), CopyAll); B(L.T("SnapSave"), SaveAs); B(L.T("SnapPin"), () => new SnapPin(Flat()).Show());
            var note = new Label { Dock = DockStyle.Bottom, Text = L.T("SnapEditHint"), AutoSize = false, Height = 26, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(10, 0, 0, 0), Tag = "hinweis", AutoEllipsis = true };
            _paper = new Surface { AccessibleName = L.T("SnapEditTitle"), Cursor = Cursors.Cross, Location = Point.Empty };
            _desk.Controls.Add(_paper);
            Controls.Add(_desk); Controls.Add(note); Controls.Add(bar);
            Rectangle area = Screen.FromPoint(Cursor.Position).WorkingArea;
            Size = new Size(Math.Min(area.Width * 9 / 10, Math.Max(area.Width / 2, shot.Width + 60)), Math.Min(area.Height * 9 / 10, Math.Max(area.Height / 2, shot.Height + 200)));
            Location = new Point(area.X + (area.Width - Width) / 2, area.Y + (area.Height - Height) / 2);
            ThemedControls.Apply(this);
            _quiet = _tools[Tool.Frame].ForeColor;
            ResumeLayout(true);
            Use(_tool);
            _paper.Paint += (s, e) => PaintPaper(e.Graphics);
            _paper.MouseDown += Down; _paper.MouseMove += Move1; _paper.MouseUp += Up;
            _desk.Resize += (s, e) => Fit();
            Shown += (s, e) => { Fit(); Activate(); };
            KeyPreview = true;
            KeyDown += Keyboard;
            FormClosing += (s, e) => { Commit(); if (!_saved && e.CloseReason == CloseReason.UserClosing && !MessageForm.Ask(this, L.T("SnapEditTitle"), L.T("SnapDiscard"))) e.Cancel = true; };
            FormClosed += (s, e) => { _shot.Dispose(); Dispose(); };
        }

        // ------------------------------------------------------------------ Ansicht

        /// <summary>Ausschnitt, falls beschnitten; sonst das ganze Bild.</summary>
        private Rectangle Part
        {
            get
            {
                var all = new Rectangle(Point.Empty, _shot.Size);
                Mark crop = _marks.LastOrDefault(m => m.Tool == Tool.Crop && m != _now);
                return crop == null ? all : Rectangle.Intersect(all, Rectangle.Round(crop.Box));
            }
        }

        private float _zoom = 1;
        /// <summary>Breite Bilder passen sich ein, lange lassen sich rollen.</summary>
        private void Fit()
        {
            Rectangle p = Part;
            int room = _desk.ClientSize.Width - 4;
            _zoom = Math.Min(1, room / (float)p.Width);
            if (p.Height * _zoom > _desk.ClientSize.Height && p.Height < p.Width * 2.5f) _zoom = Math.Min(_zoom, (_desk.ClientSize.Height - 4) / (float)p.Height);
            _zoom = Math.Max(0.05f, _zoom);
            _paper.Size = new Size((int)Math.Ceiling(p.Width * _zoom), (int)Math.Ceiling(p.Height * _zoom));
            _paper.Location = new Point(Math.Max(0, (_desk.ClientSize.Width - _paper.Width) / 2) , Math.Max(_desk.AutoScrollPosition.Y, _paper.Height > _desk.ClientSize.Height ? _desk.AutoScrollPosition.Y : (_desk.ClientSize.Height - _paper.Height) / 2));
            _paper.Invalidate();
        }

        private PointF ToImage(Point p) { Rectangle part = Part; return new PointF(p.X / _zoom + part.X, p.Y / _zoom + part.Y); }

        private void PaintPaper(Graphics g)
        {
            Rectangle p = Part;
            g.InterpolationMode = _zoom < 1 ? InterpolationMode.HighQualityBilinear : InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.ScaleTransform(_zoom, _zoom); g.TranslateTransform(-p.X, -p.Y);
            g.DrawImage(_shot, new Rectangle(Point.Empty, _shot.Size));
            g.PixelOffsetMode = PixelOffsetMode.Default;
            Draw(g, _shot, _marks, _now);
        }

        // ------------------------------------------------------------------ Zeichnen

        internal static void Draw(Graphics g, Bitmap shot, List<Mark> marks, Mark open)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
            // Verdecktes zuerst, damit Pfeile und Zahlen darüber liegen, egal in welcher Reihenfolge gezeichnet wurde
            foreach (Mark m in marks.Where(m => m.Tool == Tool.Pixel || m.Tool == Tool.Black).Concat(marks.Where(m => m.Tool != Tool.Pixel && m.Tool != Tool.Black)))
            {
                if (m.Points.Count == 0) continue;
                RectangleF box = m.Box;
                switch (m.Tool)
                {
                    case Tool.Pixel: Pixelate(g, shot, Rectangle.Round(box)); break;
                    case Tool.Black: { SmoothingMode was = g.SmoothingMode; g.SmoothingMode = SmoothingMode.None; g.FillRectangle(Brushes.Black, Rectangle.Round(box)); g.SmoothingMode = was; break; }
                    case Tool.Frame: using (var pen = new Pen(m.Color, m.Width) { LineJoin = LineJoin.Round }) g.DrawRectangle(pen, box.X, box.Y, box.Width, box.Height); break;
                    case Tool.Arrow:
                        PointF a = m.Points[0], b = m.Points[^1];
                        double len = Math.Sqrt((b.X - a.X) * (b.X - a.X) + (b.Y - a.Y) * (b.Y - a.Y)); if (len < 2) break;
                        float head = Math.Min(m.Width * 4.6f, (float)len * 0.6f), ux = (float)((b.X - a.X) / len), uy = (float)((b.Y - a.Y) / len);
                        using (var pen = new Pen(m.Color, m.Width) { StartCap = LineCap.Round }) g.DrawLine(pen, a.X, a.Y, b.X - ux * head * 0.8f, b.Y - uy * head * 0.8f);
                        using (var brush = new SolidBrush(m.Color)) g.FillPolygon(brush, new[] { b, new PointF(b.X - ux * head - uy * head * 0.5f, b.Y - uy * head + ux * head * 0.5f), new PointF(b.X - ux * head + uy * head * 0.5f, b.Y - uy * head - ux * head * 0.5f) });
                        break;
                    case Tool.Pen:
                    case Tool.Marker:
                        if (m.Points.Count < 2) break;
                        bool wide = m.Tool == Tool.Marker;
                        using (var pen = new Pen(wide ? Color.FromArgb(110, m.Color) : m.Color, wide ? m.Width * 4.5f : m.Width) { StartCap = wide ? LineCap.Flat : LineCap.Round, EndCap = wide ? LineCap.Flat : LineCap.Round, LineJoin = LineJoin.Round }) g.DrawLines(pen, m.Points.ToArray());
                        break;
                    case Tool.Text:
                        if (string.IsNullOrEmpty(m.Text)) break;
                        using (var path = new GraphicsPath())
                        {
                            using (FontFamily family = SystemFonts.MessageBoxFont.FontFamily) path.AddString(m.Text, family, (int)FontStyle.Bold, m.Width * 6.4f, m.Points[0], StringFormat.GenericTypographic);
                            using (var edge = new Pen(Light(m.Color) ? Color.FromArgb(200, 0, 0, 0) : Color.FromArgb(220, 255, 255, 255), m.Width * 0.7f) { LineJoin = LineJoin.Round }) g.DrawPath(edge, path); // auf jedem Grund lesbar
                            using (var brush = new SolidBrush(m.Color)) g.FillPath(brush, path);
                        }
                        break;
                    case Tool.Number:
                        float r = m.Width * 3.4f; PointF c = m.Points[0];
                        Color ink = Light(m.Color) ? Color.Black : Color.White;
                        using (var brush = new SolidBrush(m.Color)) g.FillEllipse(brush, c.X - r, c.Y - r, r * 2, r * 2);
                        using (var pen = new Pen(ink, Math.Max(1, m.Width * 0.35f))) g.DrawEllipse(pen, c.X - r, c.Y - r, r * 2, r * 2);
                        using (FontFamily family = SystemFonts.MessageBoxFont.FontFamily) using (var font = new Font(family, r * (m.Number > 99 ? 0.8f : 1.1f), FontStyle.Bold, GraphicsUnit.Pixel)) using (var brush = new SolidBrush(ink)) using (var f = new StringFormat(StringFormat.GenericTypographic) { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                            g.DrawString(m.Number.ToString(), font, brush, new RectangleF(c.X - r * 1.5f, c.Y - r * 0.95f, r * 3, r * 2), f);
                        break;
                    case Tool.Crop:
                        if (m == open) using (var pen = new Pen(ThemedControls.Current?.Accent ?? Color.DodgerBlue, 2) { DashStyle = DashStyle.Dash }) g.DrawRectangle(pen, box.X, box.Y, box.Width, box.Height);
                        break;
                }
            }
        }

        private static bool Light(Color c) { return c.R * 299 + c.G * 587 + c.B * 114 > 160000; }

        /// <summary>Grobe Kästchen, gemittelt aus dem Original. Für Kennwörter ist Schwärzen sicherer, das steht unten im Fenster.</summary>
        private static void Pixelate(Graphics g, Bitmap shot, Rectangle box)
        {
            box = Rectangle.Intersect(box, new Rectangle(Point.Empty, shot.Size));
            if (box.Width < 1 || box.Height < 1) return;
            int step = Math.Max(12, Math.Min(box.Width, box.Height) / 7), w = box.Width;
            var row = new int[w];
            BitmapData d = shot.LockBits(box, ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb);
            var cells = new List<(Rectangle, Color)>();
            try
            {
                for (int y = 0; y < box.Height; y += step)
                {
                    int nx = (w + step - 1) / step; var sum = new long[nx, 4];
                    for (int yy = y; yy < Math.Min(box.Height, y + step); yy++)
                    {
                        Marshal.Copy(d.Scan0 + yy * d.Stride, row, 0, w);
                        for (int x = 0; x < w; x++) { int c = row[x], i = x / step; sum[i, 0] += c >> 16 & 255; sum[i, 1] += c >> 8 & 255; sum[i, 2] += c & 255; sum[i, 3]++; }
                    }
                    for (int i = 0; i < nx; i++) cells.Add((new Rectangle(box.X + i * step, box.Y + y, Math.Min(step, w - i * step), Math.Min(step, box.Height - y)), Color.FromArgb((int)(sum[i, 0] / sum[i, 3]), (int)(sum[i, 1] / sum[i, 3]), (int)(sum[i, 2] / sum[i, 3]))));
                }
            }
            finally { shot.UnlockBits(d); }
            SmoothingMode was = g.SmoothingMode; g.SmoothingMode = SmoothingMode.None;
            foreach ((Rectangle r, Color c) in cells) using (var brush = new SolidBrush(c)) g.FillRectangle(brush, r);
            g.SmoothingMode = was;
        }

        /// <summary>Fertiges Bild, alles eingerechnet und beschnitten. Unter Schwarz und Kästchen steckt danach nichts mehr.</summary>
        internal Bitmap Flat()
        {
            Rectangle p = Part;
            var all = new Bitmap(p.Width, p.Height, PixelFormat.Format32bppRgb);
            using (Graphics g = Graphics.FromImage(all))
            {
                g.TranslateTransform(-p.X, -p.Y);
                g.DrawImage(_shot, new Rectangle(Point.Empty, _shot.Size));
                Draw(g, _shot, _marks, null);
            }
            return all;
        }

        // ------------------------------------------------------------------ Bedienung

        private void Use(Tool tool)
        {
            _tool = tool;
            foreach (KeyValuePair<Tool, Button> t in _tools)
            {
                bool on = t.Key == tool;
                t.Value.ForeColor = on ? ThemedControls.Current?.Accent ?? Color.DodgerBlue : _quiet;
                t.Value.Font = new Font(Font, on ? FontStyle.Bold | FontStyle.Underline : FontStyle.Regular);
                t.Value.AccessibleDescription = on ? L.T("SnapChosen") : null;
            }
            _paper.Cursor = tool == Tool.Text ? Cursors.IBeam : Cursors.Cross;
        }

        private void Thick(float by)
        {
            _width = Math.Clamp(_width * by, 1.5f, 60);
            if (_marks.Count > 0 && _marks[^1].Tool != Tool.Crop) { _marks[^1].Width = _width; _saved = false; _paper.Invalidate(); } // wirkt gleich auf das zuletzt Gezeichnete
        }

        private void Undo() { if (_marks.Count == 0) return; _marks.RemoveAt(_marks.Count - 1); _saved = _marks.Count == 0; Fit(); }

        private void Down(object s, MouseEventArgs e)
        {
            Commit();
            if (e.Button != MouseButtons.Left) return;
            _paper.Focus();
            PointF at = ToImage(e.Location);
            var m = new Mark { Tool = _tool, Color = _color, Width = _width };
            m.Points.Add(at);
            if (_tool == Tool.Number) { m.Number = _marks.Count(x => x.Tool == Tool.Number) + 1; _marks.Add(m); _saved = false; _paper.Invalidate(); return; }
            if (_tool == Tool.Text) { Type(m, e.Location); return; }
            m.Points.Add(at);
            _marks.Add(_now = m);
        }

        private void Move1(object s, MouseEventArgs e)
        {
            if (_now == null) return;
            PointF at = ToImage(e.Location), a = _now.Points[0];
            if (_now.Tool == Tool.Pen) _now.Points.Add(at);
            else
            {
                if (_now.Tool == Tool.Marker && (ModifierKeys & Keys.Shift) == 0) at.Y = a.Y; // Zeilen anstreichen: gerade, mit Umschalt frei
                else if (_now.Tool == Tool.Arrow && (ModifierKeys & Keys.Shift) != 0) { if (Math.Abs(at.X - a.X) > Math.Abs(at.Y - a.Y)) at.Y = a.Y; else at.X = a.X; }
                _now.Points[^1] = at;
            }
            _paper.Invalidate();
        }

        private void Up(object s, MouseEventArgs e)
        {
            if (_now == null) return;
            Mark m = _now; _now = null;
            RectangleF box = m.Box;
            bool area = m.Tool == Tool.Frame || m.Tool == Tool.Pixel || m.Tool == Tool.Black || m.Tool == Tool.Crop;
            if (area ? box.Width < 4 || box.Height < 4 : m.Tool != Tool.Pen && box.Width < 4 && box.Height < 4) _marks.Remove(m);
            else _saved = false;
            if (m.Tool == Tool.Crop) { Fit(); if (_marks.Contains(m)) Use(Tool.Arrow); }
            _paper.Invalidate();
        }

        private void Type(Mark m, Point at)
        {
            _typing = new TextBox { Location = at, Width = Math.Max(140, Math.Min(360, _paper.Width - at.X)), Font = new Font(Font.FontFamily, Math.Clamp(m.Width * 6.4f * _zoom, 11, 60), FontStyle.Bold, GraphicsUnit.Pixel), MaxLength = 200, Tag = m, AccessibleName = L.T("SnapText") };
            _typing.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; Commit(); } else if (e.KeyCode == Keys.Escape) { e.SuppressKeyPress = true; e.Handled = true; _typing.Text = ""; Commit(); } };
            _paper.Controls.Add(_typing);
            _typing.Focus();
        }

        /// <summary>Übernimmt einen offenen Text.</summary>
        private void Commit()
        {
            if (_typing == null) return;
            TextBox box = _typing; _typing = null;
            var m = (Mark)box.Tag; m.Text = box.Text.Trim();
            _paper.Controls.Remove(box); box.Dispose();
            if (m.Text.Length > 0) { _marks.Add(m); _saved = false; }
            _paper.Invalidate();
        }

        private void Keyboard(object s, KeyEventArgs e)
        {
            if (_typing != null) return;
            if (e.KeyCode == Keys.Escape) Close();
            else if (e.Control && e.KeyCode == Keys.Z) Undo();
            else if (e.Control && e.KeyCode == Keys.C) CopyAll();
            else if (e.Control && e.KeyCode == Keys.S) SaveAs();
            else return;
            e.Handled = e.SuppressKeyPress = true;
        }

        private void CopyAll()
        {
            using (Bitmap b = Flat()) if (!Snapshot.Put(b)) { Helpers.Say(L.T("SnapNotCopied"), 4); return; }
            _saved = true;
            Helpers.Say(L.T("Copied"), 2);
        }

        private void SaveAs()
        {
            string folder = null;
            try { folder = Snapshot.Folder(); } catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { }
            using (var d = new SaveFileDialog { Filter = "PNG|*.png|JPEG|*.jpg", FileName = Snapshot.FileName, InitialDirectory = folder ?? "", AddExtension = true })
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                try { using (Bitmap b = Flat()) b.Save(d.FileName, d.FileName.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) || d.FileName.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase) ? ImageFormat.Jpeg : ImageFormat.Png); _saved = true; Helpers.Say(L.T("SnapSaved", Path.GetFileName(d.FileName)), 4); }
                catch (Exception ex) when (ex is ExternalException || ex is IOException || ex is UnauthorizedAccessException) { Dialogs.Error(this, L.T("SnapNotSaved")); }
            }
        }
    }
}
