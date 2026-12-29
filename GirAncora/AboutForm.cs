using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace GirAncora
{
    /// <summary>
    /// "Über GirAncora": Kopf mit Version, Reiter für Versionsverlauf und Drittanbieter-Lizenzen,
    /// Filter, Suche und aufklappbare Zeilen. Alles ist selbst gezeichnet; echte Steuerelemente
    /// sind nur das Suchfeld und das Textfeld der aufgeklappten Zeile (Text lässt sich dort markieren).
    /// </summary>
    internal sealed class AboutForm : Form
    {
        private const string Website = "https://github.com/itmkoeln/GirAncora";
        private const int RowHeight = 62, DetailHeight = 230;

        private sealed class Zone { public string Id; public Rectangle Bounds; public Action Click; }

        private sealed class Row { public string Title = "", Pill = "", Author = "", Info = "", Category = "", Tag = "", Text = ""; }

        private readonly List<Component> _components = Licenses.Components();
        private readonly List<Release> _releases = Release.ReadAll();
        private readonly List<Zone> _zones = new List<Zone>();
        private readonly TextBox _search = new TextBox { BorderStyle = BorderStyle.None };
        private readonly TextBox _detail = new TextBox { BorderStyle = BorderStyle.None, Multiline = true, ReadOnly = true, WordWrap = true, ScrollBars = ScrollBars.Vertical, MaxLength = 0, Visible = false, TabStop = false };
        private readonly Bitmap _logo;
        private readonly string _version, _copyright, _build;
        private readonly Palette _p = ThemedControls.Current;
        private readonly Color _back, _card, _line, _dim, _pill;
        private readonly Font _title, _bold, _normal, _small, _mono;

        private List<Row> _rows = new List<Row>();
        private bool _licensesTab = true, _keyboard;
        private int _filter;           // 0 = alle, 1 = Hauptkomponenten, 2 = in .NET enthalten
        private int _open = -1, _selected = -1;
        private int _scroll;
        private string _hot = "";
        private Rectangle _list;
        private int _thumbGrab = -1;

        /// <summary>news: gleich mit der Liste der Änderungen öffnen.</summary>
        public AboutForm(bool news = false)
        {
            _licensesTab = !news;
            Assembly assembly = typeof(AboutForm).Assembly;
            _version = (assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "").Split('+')[0];
            _copyright = assembly.GetCustomAttribute<AssemblyCopyrightAttribute>()?.Copyright ?? "";
            string date = assembly.GetCustomAttributes<AssemblyMetadataAttribute>().FirstOrDefault(a => a.Key == "BuildDate")?.Value ?? "";
            _build = "Build " + date + " · " + RuntimeInformation.FrameworkDescription + " · " + L.T("AboutComponents", _components.Count);

            Dialogs.Setup(this, L.T("AboutTitle"));
            AutoScaleMode = AutoScaleMode.None; // eigenes Layout, skaliert über U()
            FormBorderStyle = FormBorderStyle.None;
            DoubleBuffered = true;
            ResizeRedraw = true;
            KeyPreview = true;

            bool hc = _p.HighContrast;
            _back = hc ? _p.Back : _p.Dark ? Color.FromArgb(10, 10, 11) : Color.White;
            _card = hc ? _p.Back : _p.Dark ? Color.FromArgb(17, 17, 19) : Color.FromArgb(247, 248, 250);
            _line = hc ? _p.Text : _p.Dark ? Color.FromArgb(38, 38, 42) : Color.FromArgb(222, 225, 230);
            _pill = hc ? _p.Back : _p.Dark ? Color.FromArgb(30, 31, 34) : Color.FromArgb(235, 238, 242);
            _dim = hc ? _p.Text : Contrast.Ensure(_p.Dark ? Color.FromArgb(139, 148, 165) : Color.FromArgb(92, 102, 118), _card, _p.Text, Contrast.Text);
            BackColor = _back;
            ForeColor = _p.Text;

            string mono = FontFamily.Families.Any(f => f.Name == "Cascadia Mono") ? "Cascadia Mono" : "Consolas";
            _title = new Font("Segoe UI", U(20), FontStyle.Bold, GraphicsUnit.Pixel);
            _bold = new Font("Segoe UI", U(14), FontStyle.Bold, GraphicsUnit.Pixel);
            _normal = new Font("Segoe UI", U(13.5f), FontStyle.Regular, GraphicsUnit.Pixel);
            _small = new Font("Segoe UI", U(13), FontStyle.Regular, GraphicsUnit.Pixel);
            _mono = new Font(mono, U(12.5f), FontStyle.Regular, GraphicsUnit.Pixel);
            using (Stream stream = assembly.GetManifestResourceStream("GirAncora.png"))
            using (var full = new Bitmap(stream))
            {
                _logo = new Bitmap(U(44), U(44));
                using (Graphics g = Graphics.FromImage(_logo)) IconImage.Draw(g, full, new RectangleF(0, 0, _logo.Width, _logo.Height));
            }

            _search.BackColor = _card; _search.ForeColor = _p.Text; _search.Font = _normal;
            _search.PlaceholderText = L.T("SearchComponents");
            _search.TextChanged += (s, e) => { _open = _selected = -1; _scroll = 0; Fill(); };
            _detail.BackColor = _back; _detail.ForeColor = _dim; _detail.Font = _mono;
            Controls.Add(_search);
            Controls.Add(_detail);

            Rectangle area = Screen.FromPoint(Cursor.Position).WorkingArea;
            MinimumSize = new Size(Math.Min(area.Width, U(760)), Math.Min(area.Height, U(480)));
            ClientSize = new Size(Math.Min(area.Width - U(40), U(1000)), Math.Min(area.Height - U(40), U(780)));
            Fill();
            ActiveControl = _detail;
        }

        private int U(float v) { return (int)Math.Round(v * DeviceDpi / 96f); }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            int round = 2, dark = _p.Dark ? 1 : 0;
            Native.DwmSetWindowAttribute(Handle, 33, ref round, 4);  // runde Ecken ab Windows 11
            Native.DwmSetWindowAttribute(Handle, 20, ref dark, 4);
            if (_p.Dark) _detail.HandleCreated += (s, a) => Native.SetWindowTheme(_detail.Handle, "DarkMode_Explorer", null);
        }

        protected override CreateParams CreateParams
        {
            get { CreateParams p = base.CreateParams; p.ClassStyle |= 0x20000; return p; } // Schatten
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) foreach (IDisposable d in new IDisposable[] { _logo, _title, _bold, _normal, _small, _mono }) d.Dispose();
            base.Dispose(disposing);
        }

        // ------------------------------------------------------------------ Daten

        private void Fill()
        {
            if (_licensesTab)
            {
                string find = _search.Text.Trim();
                bool Match(string text) => text.IndexOf(find, StringComparison.CurrentCultureIgnoreCase) >= 0;
                _rows = _components
                    .Where(c => _filter == 0 || c.Main == (_filter == 1))
                    .Where(c => find.Length == 0 || Match(c.Name) || Match(c.Author) || Match(c.License) || Match(c.Version))
                    .Select(c => new Row { Title = c.Name, Pill = c.Version.Length > 0 ? "v" + c.Version : "", Author = c.Author, Info = c.Description, Category = c.Main ? L.T("CategoryMain") : L.T("CategoryLibrary"), Tag = c.License, Text = c.Text }).ToList();
            }
            else
                _rows = _releases.Select(r => new Row
                {
                    Title = "GirAncora " + r.Version, Pill = r.Version == _version ? "✓" : "", Author = r.Internal ? r.Date + "  ·  " + L.T("InternalBuild") : r.Date, Info = r.Changes.FirstOrDefault() ?? "",
                    Tag = L.T("Changes", r.Changes.Count), Text = string.Join("\n\n", r.Changes.Select(c => "•  " + c))
                }).ToList();
            _search.Visible = _licensesTab;
            Arrange();
            Invalidate();
        }

        // ------------------------------------------------------------------ Layout

        private int HeadBottom => U(92);
        private int TabsBottom => HeadBottom + U(46);
        private int FootTop => ClientSize.Height - U(44);
        private int Content => _rows.Count * U(RowHeight) + (_open >= 0 ? U(DetailHeight) : 0);
        private int MaxScroll => Math.Max(0, Content - _list.Height);
        private int RowTop(int i) { return _list.Y - _scroll + i * U(RowHeight) + (_open >= 0 && i > _open ? U(DetailHeight) : 0); }

        private void Arrange()
        {
            int left = U(28), width = ClientSize.Width - 2 * left;
            int top = TabsBottom + U(20);
            if (_licensesTab)
            {
                var box = new Rectangle(ClientSize.Width - left - U(260), top + U(96) + U(16), U(260), U(34));
                _search.Bounds = new Rectangle(box.X + U(36), box.Y + (box.Height - _search.PreferredHeight) / 2, box.Width - U(46), _search.PreferredHeight);
                top = box.Bottom + U(16);
            }
            _list = new Rectangle(left, top, width, Math.Max(U(60), FootTop - top - U(12)));
            _scroll = Math.Max(0, Math.Min(MaxScroll, _scroll));

            if (_open < 0) { _detail.Visible = false; return; }
            // Das Textfeld auf den sichtbaren Teil der Liste begrenzen
            var full = new Rectangle(_list.X + U(50), RowTop(_open) + U(RowHeight + 6), _list.Width - U(74), U(DetailHeight) - U(20));
            Rectangle seen = Rectangle.Intersect(full, Rectangle.Inflate(_list, -1, -1));
            _detail.Visible = seen.Height > U(20);
            if (_detail.Visible) _detail.Bounds = seen;
        }

        protected override void OnResize(EventArgs e) { base.OnResize(e); if (_search != null && _p != null && _logo != null) Arrange(); }

        // ------------------------------------------------------------------ Zeichnen

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            _zones.Clear();
            int left = U(28), right = ClientSize.Width - left;

            // Kopf
            g.DrawImage(_logo, left, U(22), _logo.Width, _logo.Height);
            int x = left + _logo.Width + U(18);
            int w = Draw(g, L.T("AboutHeading"), _title, _p.Text, x, U(16));
            Draw(g, "·  v" + _version, _mono, _p.Accent, x + w + U(8), U(24));
            Draw(g, _copyright, _bold, Contrast.Mix(_p.Text, _dim, 0.35f), x, U(43));
            Draw(g, _build, _mono, _dim, x, U(64));

            var close = new Rectangle(right - U(26), U(24), U(30), U(30));
            if (Hot("zu")) FillRound(g, close, U(6), _pill);
            using (var pen = new Pen(Hot("zu") ? _p.Text : _dim, U(1.6f)))
            {
                int cx = close.X + close.Width / 2, cy = close.Y + close.Height / 2, d = U(5.5f);
                g.DrawLine(pen, cx - d, cy - d, cx + d, cy + d); g.DrawLine(pen, cx - d, cy + d, cx + d, cy - d);
            }
            AddZone("zu", close, Close);

            const string notices = "THIRD-PARTY-NOTICES.txt";
            int nw = Measure(g, notices, _bold) + U(50);
            var save = new Rectangle(close.X - U(14) - nw, U(22), nw, U(34));
            Box(g, save, U(8), Hot("datei") ? _pill : _card, Hot("datei") ? _dim : _line);
            using (var pen = new Pen(_p.Text, U(1.5f)))
            {
                int cx = save.X + U(21), cy = save.Y + save.Height / 2;
                g.DrawLine(pen, cx, cy - U(7), cx, cy + U(2));
                g.DrawLines(pen, new[] { new Point(cx - U(4), cy - U(2)), new Point(cx, cy + U(2)), new Point(cx + U(4), cy - U(2)) });
                g.DrawLines(pen, new[] { new Point(cx - U(7), cy + U(3)), new Point(cx - U(7), cy + U(7)), new Point(cx + U(7), cy + U(7)), new Point(cx + U(7), cy + U(3)) });
            }
            Draw(g, notices, _bold, _p.Text, save.X + U(38), Middle(save, _bold));
            AddZone("datei", save, SaveNotices);

            // Reiter
            x = left;
            x = Tab(g, x, L.T("TabHistory"), _releases.Count, false);
            Tab(g, x + U(10), L.T("TabLicenses"), _components.Count, true);
            using (var pen = new Pen(_line)) g.DrawLine(pen, 0, TabsBottom, ClientSize.Width, TabsBottom);

            if (_licensesTab) DrawFilters(g, left, right);
            DrawList(g);

            // Fuß
            using (var pen = new Pen(_line)) g.DrawLine(pen, 0, FootTop, ClientSize.Width, FootTop);
            Draw(g, _copyright + " · MIT", _small, _p.Text, left, FootTop + U(13));
            string link = "github.com/itmkoeln/GirAncora";
            int lw = Measure(g, link, _mono);
            Draw(g, link, _mono, Hot("web") ? _p.Accent : _dim, right - lw, FootTop + U(14));
            AddZone("web", new Rectangle(right - lw, FootTop + U(8), lw, U(28)), () =>
            {
                try { using (Process.Start(new ProcessStartInfo(Website) { UseShellExecute = true })) { } }
                catch (System.ComponentModel.Win32Exception ex) { Dialogs.Error(this, ex.Message); } // kein Browser eingerichtet
            });

            using (var pen = new Pen(_line)) { g.SmoothingMode = SmoothingMode.None; g.DrawRectangle(pen, 0, 0, ClientSize.Width - 1, ClientSize.Height - 1); }
        }

        private int Tab(Graphics g, int x, string text, int count, bool licenses)
        {
            bool active = _licensesTab == licenses;
            string id = licenses ? "tab2" : "tab1", number = "(" + count + ")";
            int tw = Measure(g, text, _bold), cw = Measure(g, number, _mono);
            var r = new Rectangle(x, HeadBottom + U(4), tw + cw + U(38), U(42));
            Color c = active ? _p.Accent : Hot(id) ? _p.Text : _dim;
            if (Hot(id) && !active) FillRound(g, Rectangle.Inflate(r, 0, -U(5)), U(6), _card);
            Draw(g, text, _bold, c, r.X + U(14), r.Y + U(11));
            Draw(g, number, _mono, active ? c : _dim, r.X + U(14) + tw + U(8), r.Y + U(12));
            if (active) using (var b = new SolidBrush(_p.Accent)) g.FillRectangle(b, r.X, TabsBottom - U(2), r.Width, U(3));
            AddZone(id, r, () => ShowTab(licenses));
            return r.Right;
        }

        private void DrawFilters(Graphics g, int left, int right)
        {
            var card = new Rectangle(left, TabsBottom + U(20), right - left, U(96));
            Box(g, card, U(12), _card, _line);
            Draw(g, _copyright, _bold, _p.Text, card.X + U(20), card.Y + U(14));
            string count = L.T("AboutCount", _rows.Count, _components.Count);
            Draw(g, count, _mono, _dim, card.Right - U(20) - Measure(g, count, _mono), card.Y + U(16));
            TextRenderer.DrawText(g, L.T("AboutIntro"), _normal, new Rectangle(card.X + U(20), card.Y + U(39), card.Width - U(40), U(52)), _dim,
                TextFormatFlags.WordBreak | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            int x = left, y = card.Bottom + U(16);
            string[] names = { L.T("FilterAllChip"), L.T("CategoryMain"), L.T("CategoryLibrary") };
            for (int i = 0; i < names.Length; i++)
            {
                int index = i;
                string id = "filter" + i;
                bool active = _filter == i;
                var r = new Rectangle(x, y, Measure(g, names[i], _bold) + U(28), U(34));
                Box(g, r, U(7), active ? Contrast.Mix(_back, _p.Accent, 0.16f) : Hot(id) ? _pill : _back, active ? _p.Accent : _line);
                Draw(g, names[i], _bold, active ? Contrast.Ensure(_p.Accent, Contrast.Mix(_back, _p.Accent, 0.16f), _p.Text, Contrast.Text) : _dim, r.X + U(14), Middle(r, _bold));
                AddZone(id, r, () => { _filter = index; _open = _selected = -1; _scroll = 0; Fill(); });
                x = r.Right + U(8);
            }

            var box = new Rectangle(right - U(260), y, U(260), U(34));
            Box(g, box, U(8), _card, _search.Focused ? _p.Accent : _line);
            using (var pen = new Pen(_dim, U(1.6f)))
            {
                g.DrawEllipse(pen, box.X + U(13), box.Y + U(10), U(11), U(11));
                g.DrawLine(pen, box.X + U(23), box.Y + U(20), box.X + U(27), box.Y + U(24));
            }
            AddZone("suche", box, () => _search.Focus());
        }

        private void DrawList(Graphics g)
        {
            Box(g, new Rectangle(_list.X, _list.Y, _list.Width, _list.Height), U(12), _back, _line);
            if (_rows.Count == 0) { Draw(g, L.T("NothingFound"), _normal, _dim, _list.X + U(20), _list.Y + U(20)); return; }

            GraphicsState state = g.Save();
            using (GraphicsPath clip = Round(new Rectangle(_list.X + 1, _list.Y + 1, _list.Width - 2, _list.Height - 2), U(12))) g.SetClip(clip);
            int bar = MaxScroll > 0 ? U(14) : 0;
            for (int i = 0; i < _rows.Count; i++)
            {
                int index = i, y = RowTop(i);
                if (y > _list.Bottom) break;
                if (y + U(RowHeight) + (i == _open ? U(DetailHeight) : 0) < _list.Y) continue;
                Row row = _rows[i];
                var r = new Rectangle(_list.X, y, _list.Width - bar, U(RowHeight));
                string id = "zeile" + i;
                if (Hot(id) || i == _open) using (var b = new SolidBrush(_card)) g.FillRectangle(b, r);
                if (_keyboard && i == _selected) using (var pen = new Pen(_p.Text, U(1.5f))) g.DrawRectangle(pen, r.X + U(3), r.Y + U(3), r.Width - U(6), r.Height - U(6));

                using (var pen = new Pen(_dim, U(1.6f)) { LineJoin = LineJoin.Round })
                {
                    int cx = r.X + U(27), cy = r.Y + r.Height / 2, d = U(4);
                    g.DrawLines(pen, i == _open ? new[] { new Point(cx - d, cy - d / 2), new Point(cx, cy + d / 2), new Point(cx + d, cy - d / 2) }
                                                : new[] { new Point(cx - d / 2, cy - d), new Point(cx + d / 2, cy), new Point(cx - d / 2, cy + d) });
                }

                // rechts: Kategorie und Lizenz
                int end = r.Right - U(18), tag = Measure(g, row.Tag, _mono);
                Draw(g, row.Tag, _mono, Contrast.Ensure(_p.Accent, _card, _p.Text, Contrast.Text), end - tag, r.Y + U(23));
                end -= tag + U(14);
                if (row.Category.Length > 0) { int cat = Measure(g, row.Category, _mono); Draw(g, row.Category, _mono, _dim, end - cat, r.Y + U(23)); end -= cat + U(16); }

                int x = r.X + U(50);
                x += Draw(g, row.Title, _bold, _p.Text, x, r.Y + U(10), end - x) + U(10);
                if (row.Pill.Length > 0 && x < end)
                {
                    var pill = new Rectangle(x, r.Y + U(10), Measure(g, row.Pill, _mono) + U(14), U(20));
                    FillRound(g, pill, U(5), _pill);
                    Draw(g, row.Pill, _mono, _p.Text, pill.X + U(7), pill.Y + U(2));
                    x = pill.Right + U(10);
                }
                if (row.Author.Length > 0 && x < end - U(30)) Draw(g, "·  " + row.Author, _small, _dim, x, r.Y + U(11), end - x);
                Draw(g, row.Info, _small, _dim, r.X + U(50), r.Y + U(33), end - r.X - U(50));

                int bottom = r.Bottom + (i == _open ? U(DetailHeight) : 0);
                if (i < _rows.Count - 1) using (var pen = new Pen(_line)) g.DrawLine(pen, _list.X, bottom - 1, _list.Right, bottom - 1);
                AddZone(id, Rectangle.Intersect(r, _list), () => ToggleRow(index));
            }
            g.Restore(state);

            if (bar == 0) return;
            Rectangle thumb = Thumb();
            FillRound(g, thumb, thumb.Width / 2, Hot("leiste") || _thumbGrab >= 0 ? _dim : Contrast.Mix(_back, _dim, 0.45f));
            AddZone("leiste", new Rectangle(_list.Right - U(14), _list.Y, U(14), _list.Height), () => { });
        }

        private Rectangle Thumb()
        {
            int track = _list.Height - U(16), h = Math.Max(U(30), track * _list.Height / Math.Max(1, Content));
            return new Rectangle(_list.Right - U(11), _list.Y + U(8) + (MaxScroll == 0 ? 0 : (int)((long)(track - h) * _scroll / MaxScroll)), U(6), h);
        }

        private const TextFormatFlags Flags = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.PreserveGraphicsClipping;
        private static int Measure(Graphics g, string text, Font font) { return text.Length == 0 ? 0 : TextRenderer.MeasureText(g, text, font, new Size(9999, 99), Flags).Width; }

        private static int Draw(Graphics g, string text, Font font, Color color, int x, int y, int max = 9999)
        {
            if (text.Length == 0 || max <= 0) return 0;
            int width = Math.Min(max, Measure(g, text, font) + 1);
            TextRenderer.DrawText(g, text, font, new Rectangle(x, y, width, font.Height + 4), color, Flags);
            return width;
        }

        private static int Middle(Rectangle r, Font font) { return r.Y + (r.Height - font.Height) / 2; }

        private static GraphicsPath Round(Rectangle r, int radius)
        {
            int d = Math.Max(1, Math.Min(radius * 2, Math.Min(r.Width, r.Height)));
            var p = new GraphicsPath();
            p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        private static void FillRound(Graphics g, Rectangle r, int radius, Color c)
        {
            using (GraphicsPath p = Round(r, radius)) using (var b = new SolidBrush(c)) g.FillPath(b, p);
        }

        private static void Box(Graphics g, Rectangle r, int radius, Color fill, Color line)
        {
            r.Width--; r.Height--;
            using (GraphicsPath p = Round(r, radius)) using (var b = new SolidBrush(fill)) using (var pen = new Pen(line)) { g.FillPath(b, p); g.DrawPath(pen, p); }
        }

        // ------------------------------------------------------------------ Bedienung

        private bool Hot(string id) { return _hot == id; }
        private void AddZone(string id, Rectangle bounds, Action click) { _zones.Add(new Zone { Id = id, Bounds = bounds, Click = click }); }

        private void ShowTab(bool licenses)
        {
            _licensesTab = licenses;
            _selected = -1;
            _scroll = 0;
            _open = -1;
            Fill();
            if (!licenses && _rows.Count > 0) ToggleRow(0); // aktuelle Version gleich aufklappen
        }

        private void ToggleRow(int i)
        {
            _open = _open == i ? -1 : i;
            _selected = i;
            if (_open >= 0)
            {
                _detail.Font = _licensesTab ? _mono : _normal;
                _detail.ForeColor = _licensesTab ? _dim : _p.Text;
                _detail.Text = _rows[i].Text.Replace("\n", Environment.NewLine);
                _detail.Select(0, 0);
                Reveal(i, U(RowHeight + DetailHeight));
            }
            Arrange();
            Invalidate();
        }

        private void Reveal(int i, int height)
        {
            int top = i * U(RowHeight) + (_open >= 0 && i > _open ? U(DetailHeight) : 0);
            if (top < _scroll) _scroll = top;
            else if (top + height > _scroll + _list.Height) _scroll = Math.Min(top, top + height - _list.Height);
        }

        private void ScrollBy(int delta)
        {
            _scroll = Math.Max(0, Math.Min(MaxScroll, _scroll + delta));
            Arrange();
            Invalidate();
        }

        private void SaveNotices()
        {
            using (var dialog = new SaveFileDialog { FileName = "THIRD-PARTY-NOTICES.txt", Filter = L.T("FilterAll") + "|*.*" })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                try { File.WriteAllText(dialog.FileName, Licenses.ReadAll(), new UTF8Encoding(true)); }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { Dialogs.Error(this, ex.Message); }
            }
        }

        private Zone At(Point p) { return _zones.LastOrDefault(z => z.Bounds.Contains(p)); }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_thumbGrab >= 0)
            {
                Rectangle t = Thumb();
                int track = _list.Height - U(16) - t.Height;
                _scroll = track <= 0 ? 0 : (int)((long)(e.Y - _thumbGrab - _list.Y - U(8)) * MaxScroll / track);
                ScrollBy(0);
                return;
            }
            string id = At(e.Location)?.Id ?? "";
            if (id == _hot && !_keyboard) return;
            _hot = id; _keyboard = false;
            Cursor = id.Length > 0 && id != "suche" && id != "leiste" ? Cursors.Hand : id == "suche" ? Cursors.IBeam : Cursors.Default;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); if (_hot.Length > 0) { _hot = ""; Invalidate(); } }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            Zone zone = At(e.Location);
            if (zone?.Id == "leiste")
            {
                Rectangle t = Thumb();
                if (t.Y <= e.Y && e.Y <= t.Bottom) _thumbGrab = e.Y - t.Y;
                else ScrollBy(e.Y < t.Y ? -_list.Height : _list.Height);
            }
            else if (zone == null && e.Y < TabsBottom)
            {
                // freie Fläche im Kopf verschiebt das Fenster
                Native.ReleaseCapture();
                Native.SendMessage(Handle, 0xA1, new IntPtr(2), IntPtr.Zero);
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (_thumbGrab >= 0) { _thumbGrab = -1; Invalidate(); return; }
            if (e.Button == MouseButtons.Left) At(e.Location)?.Click();
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            ScrollBy(-e.Delta * U(RowHeight) / 100);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            switch (keyData)
            {
                case Keys.Escape: Close(); return true;
                case Keys.Control | Keys.Tab: ShowTab(!_licensesTab); return true;
                case Keys.Control | Keys.F: if (_licensesTab) _search.Focus(); return true;
                case Keys.Down: case Keys.Up:
                    if (_rows.Count == 0) return true;
                    _keyboard = true;
                    _selected = Math.Max(0, Math.Min(_rows.Count - 1, _selected + (keyData == Keys.Down ? 1 : -1)));
                    Reveal(_selected, U(RowHeight));
                    ScrollBy(0);
                    return true;
                case Keys.Enter: if (_selected >= 0 && _selected < _rows.Count) { _keyboard = true; ToggleRow(_selected); } return true;
                case Keys.PageDown: ScrollBy(_list.Height - U(RowHeight)); return true;
                case Keys.PageUp: ScrollBy(-_list.Height + U(RowHeight)); return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg != 0x84 || (int)m.Result != 1) return; // WM_NCHITTEST: Ränder zum Vergrößern
            Point p = PointToClient(Cursor.Position);
            int b = U(6);
            bool l = p.X < b, r = p.X >= ClientSize.Width - b, t = p.Y < b, d = p.Y >= ClientSize.Height - b;
            int hit = t ? (l ? 13 : r ? 14 : 12) : d ? (l ? 16 : r ? 17 : 15) : l ? 10 : r ? 11 : 1;
            m.Result = new IntPtr(hit);
        }
    }
}
