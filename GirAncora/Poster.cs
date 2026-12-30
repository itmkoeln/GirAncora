using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace GirAncora
{
    /// <summary>Alle Docks zum Aufhängen: je Dock eine Seite mit Bild, Symbolen und Taste, am Ende die Tastenkürzel.</summary>
    internal sealed class PosterSheet
    {
        private sealed class Cell { public DockItem Item; public string Name; public bool Head, Inside; }
        private sealed class Sheet { public string Title, Keys; public List<Cell> Cells = new List<Cell>(); public bool First, Shortcuts; }
        private const float Edge = 16, Row = 12.5f; private const int Columns = 3;
        private readonly DockForm _dock; private readonly Bitmap _portrait; private readonly List<Sheet> _sheets = new List<Sheet>(); private readonly List<(string Key, string Text)> _keys;
        public int Pages => _sheets.Count;

        public PosterSheet(DockForm dock)
        {
            _dock = dock; _portrait = dock.Portrait();
            DockConfig config = dock.Config; var map = new ShortcutMap(config.Settings.Shortcuts);
            float height = PaperPages.Sheet(false).Height;
            foreach (string id in config.DockIds())
            {
                DockPage page = config.Pages.FirstOrDefault(p => p.Id == id); DockItem root = page?.Root ?? config.Root;
                Shortcut key = page?.Shortcut ?? config.MainShortcut; if (page == null && key.IsEmpty) key = map[DockAction.ToggleDock];
                var cells = new List<Cell>();
                bool Shown(DockItem i) => i.Kind != ItemKind.Gap && !Features.Hides(i);
                foreach (DockItem i in root.Children.Where(Shown).Where(i => i.Kind != ItemKind.Group)) cells.Add(new Cell { Item = i, Name = i.Name });
                foreach (DockItem g in root.Children.Where(Shown).Where(i => i.Kind == ItemKind.Group && !Locks.Closed(i)))
                {
                    while (cells.Count % Columns != 0) cells.Add(new Cell());
                    cells.Add(new Cell { Item = g, Name = g.Name, Head = true }); while (cells.Count % Columns != 0) cells.Add(new Cell());
                    foreach (DockItem i in g.Children.Where(Shown).Take(60)) cells.Add(new Cell { Item = i, Name = i.Name, Inside = true });
                }
                bool picture = _portrait != null && id == dock.DockId; int first = Rows(height, picture) * Columns, rest = Rows(height, false) * Columns;
                for (int at = 0, n = 0; at < Math.Max(1, cells.Count); n++) { int take = n == 0 ? first : rest; _sheets.Add(new Sheet { Title = config.NameOf(id), Keys = key.IsEmpty ? "" : key.ToString(), First = n == 0 && picture, Cells = cells.Skip(at).Take(take).ToList() }); at += take; }
            }
            _keys = ShortcutMap.Actions.Where(a => !map[a].IsEmpty).Select(a => (map[a].ToString(), ShortcutMap.Name(a))).ToList();
            _sheets.Add(new Sheet { Title = L.T("PosterKeys"), Keys = "", Shortcuts = true });
        }

        private static int Rows(float height, bool picture) { return Math.Max(1, (int)((height - Edge * 2 - 22 - (picture ? 104 : 0)) / Row)); }

        public bool Draw(Graphics g, SizeF size, int n)
        {
            if (n < 0 || n >= _sheets.Count) return false;
            Sheet s = _sheets[n]; float w = size.Width - 2 * Edge, y = Edge;
            using (Font big = PaperPages.Font(9, FontStyle.Bold)) using (Font mid = PaperPages.Font(4.2f)) using (Font f = PaperPages.Font(3.5f)) using (Font bold = PaperPages.Font(3.9f, FontStyle.Bold)) using (Font small = PaperPages.Font(2.8f)) using (var gray = new SolidBrush(Color.FromArgb(95, 95, 95))) using (var line = new Pen(Color.FromArgb(190, 190, 190), 0.25f)) using (var cut = new StringFormat(StringFormat.GenericTypographic) { Trimming = StringTrimming.EllipsisCharacter, LineAlignment = StringAlignment.Center, FormatFlags = 0 }) using (var right = new StringFormat(StringFormat.GenericTypographic) { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap })
            {
                g.DrawString(s.Title, big, Brushes.Black, new RectangleF(Edge, y, w - (s.Keys.Length > 0 ? 62 : 0), 12), cut);
                if (s.Keys.Length > 0) g.DrawString(s.Keys, mid, gray, new RectangleF(Edge + w - 62, y, 62, 12), right);
                y += 14; g.DrawLine(line, Edge, y, Edge + w, y); y += 6;
                if (s.First) { float k = Math.Min(96f / _portrait.Width, 96f / _portrait.Height); g.DrawImage(_portrait, new RectangleF((size.Width - _portrait.Width * k) / 2, y, _portrait.Width * k, _portrait.Height * k)); y += 104; }
                if (s.Shortcuts)
                {
                    float half = w / 2; int perColumn = (_keys.Count + 1) / 2;
                    for (int i = 0; i < _keys.Count; i++) { float x = Edge + i / perColumn * half, ky = y + i % perColumn * 9; g.DrawString(_keys[i].Key, bold, Brushes.Black, new RectangleF(x, ky, half * 0.46f, 8), cut); g.DrawString(_keys[i].Text, f, gray, new RectangleF(x + half * 0.48f, ky, half * 0.5f - 2, 8), cut); }
                }
                else
                {
                    float col = w / Columns;
                    for (int i = 0; i < s.Cells.Count; i++)
                    {
                        Cell c = s.Cells[i]; if (c.Item == null) continue;
                        float x = Edge + i % Columns * col, cy = y + i / Columns * Row, icon = c.Head ? 8 : 9;
                        if (c.Head) g.DrawLine(line, Edge, cy, Edge + w, cy);
                        using (Bitmap b = _dock.IconOf(c.Item, 128)) if (b != null) g.DrawImage(b, new RectangleF(x, cy + (Row - icon) / 2, icon, icon));
                        g.DrawString(c.Name, c.Head ? bold : f, Brushes.Black, new RectangleF(x + icon + 2.5f, cy, (c.Head ? w : col) - icon - 4, Row), cut);
                    }
                }
                g.DrawString("GirAncora  ·  " + L.T("PaperPageOf", n + 1, Pages), small, gray, new RectangleF(Edge, size.Height - 13, w, 6), right);
            }
            return n + 1 < _sheets.Count;
        }

        public static void Open()
        {
            DockForm dock = SafeTools.Dock?.Invoke(); if (dock == null) return;
            var sheet = new PosterSheet(dock);
            var form = new PaperForm(L.T("DockPrint"), false, sheet.Draw, sheet.Pages); // Symbole anderer Docks laden noch nach
            form.FormClosed += (s, e) => { sheet._portrait?.Dispose(); form.Dispose(); };
            ToolBox.Show(form);
        }
    }

    internal sealed partial class DockForm
    {
        /// <summary>Symbol eines Eintrags für den Druck.</summary>
        internal Bitmap IconOf(DockItem item, int size)
        {
            var b = new Bitmap(size, size, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(b)) { g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality; DrawIcon(g, item, new PointF(size / 2f, size / 2f), size * 0.94f, false, 1); }
            return b;
        }
    }
}
