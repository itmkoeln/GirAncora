using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace GirAncora
{
    /// <summary>Wohin ein Zeichen gemalt wird: gleich aufs Bild oder in Einzelteile zerlegt.</summary>
    internal abstract class GlyphInk
    {
        protected abstract void Stroke(Pen pen, GraphicsPath path, bool closed);
        protected abstract void Fill(Brush brush, GraphicsPath path);

        private void S(Pen pen, bool closed, Action<GraphicsPath> add) { using (var p = new GraphicsPath()) { add(p); Stroke(pen, p, closed); } }
        private void F(Brush brush, Action<GraphicsPath> add) { using (var p = new GraphicsPath()) { add(p); Fill(brush, p); } }

        public void DrawLine(Pen pen, float x1, float y1, float x2, float y2) { S(pen, false, p => p.AddLine(x1, y1, x2, y2)); }
        public void DrawLines(Pen pen, PointF[] points) { bool round = points[0] == points[^1]; S(pen, round, p => p.AddLines(points)); }
        public void DrawPolygon(Pen pen, PointF[] points) { S(pen, true, p => p.AddPolygon(points)); }
        public void DrawRectangle(Pen pen, float x, float y, float w, float h) { S(pen, true, p => p.AddRectangle(new RectangleF(x, y, w, h))); }
        public void DrawEllipse(Pen pen, float x, float y, float w, float h) { S(pen, true, p => p.AddEllipse(x, y, w, h)); }
        public void DrawArc(Pen pen, float x, float y, float w, float h, float start, float sweep) { S(pen, false, p => p.AddArc(x, y, w, h, start, sweep)); }
        public void DrawBezier(Pen pen, float x1, float y1, float x2, float y2, float x3, float y3, float x4, float y4) { S(pen, false, p => p.AddBezier(x1, y1, x2, y2, x3, y3, x4, y4)); }
        public void FillEllipse(Brush brush, float x, float y, float w, float h) { F(brush, p => p.AddEllipse(x, y, w, h)); }
        public void FillRectangle(Brush brush, float x, float y, float w, float h) { F(brush, p => p.AddRectangle(new RectangleF(x, y, w, h))); }
        public void FillPolygon(Brush brush, PointF[] points) { F(brush, p => p.AddPolygon(points)); }
        public void FillPath(Brush brush, GraphicsPath path) { Fill(brush, path); }
    }

    internal sealed class DirectInk : GlyphInk
    {
        private readonly Graphics _g;
        public DirectInk(Graphics g) { _g = g; }
        protected override void Stroke(Pen pen, GraphicsPath path, bool closed) { _g.DrawPath(pen, path); }
        protected override void Fill(Brush brush, GraphicsPath path) { _g.FillPath(brush, path); }
    }

    internal enum PartKind { Line, Body, Solid }

    /// <summary>Merkt sich die Teile: Linien, geschlossene Körper, gefüllte Flächen.</summary>
    internal sealed class PartInk : GlyphInk
    {
        public bool Coloured;
        public readonly List<(PartKind Kind, GraphicsPath Path)> Parts = new List<(PartKind, GraphicsPath)>();
        protected override void Stroke(Pen pen, GraphicsPath path, bool closed) { Parts.Add((closed ? PartKind.Body : PartKind.Line, (GraphicsPath)path.Clone())); }
        protected override void Fill(Brush brush, GraphicsPath path) { Parts.Add((PartKind.Solid, (GraphicsPath)path.Clone())); }
    }

    /// <summary>
    /// Dieselben Zeichen als kleine Gegenstände in der Art älterer und anderer Systeme: harte Bildpunkte und wenige Farben,
    /// Körper mit Licht und Schatten, Glas, Neon. Alles selbst gezeichnet; es ist kein Symbol eines Herstellers enthalten.
    /// </summary>
    internal static partial class StyleIcons
    {
        private static readonly Dictionary<string, PartInk> Known = new Dictionary<string, PartInk>();
        private static readonly Dictionary<(string, SystemIconStyle, int), Bitmap> Grids = new Dictionary<(string, SystemIconStyle, int), Bitmap>();

        private static readonly int[] Vga = { 0x000000, 0x800000, 0x008000, 0x808000, 0x000080, 0x800080, 0x008080, 0x808080, 0xC0C0C0, 0xFF0000, 0x00FF00, 0xFFFF00, 0x0000FF, 0xFF00FF, 0x00FFFF, 0xFFFFFF };
        private static readonly int[] Workbench = { 0x0055AA, 0xFFFFFF, 0x000022, 0xFF8800 };

        /// <summary>Anfangsbuchstabe, mittig um den Nullpunkt.</summary>
        public static GraphicsPath Letter(string name, float size)
        {
            string n = (name ?? "").Trim();
            string letter = n.Length == 0 ? "?" : n.Substring(0, char.IsHighSurrogate(n[0]) && n.Length > 1 ? 2 : 1).ToUpper();
            var path = new GraphicsPath();
            using (var font = new Font("Segoe UI", 20, FontStyle.Bold)) using (var f = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                path.AddString(letter, font.FontFamily, (int)FontStyle.Bold, size, PointF.Empty, f);
            RectangleF b = path.GetBounds();
            using (var middle = new Matrix()) { middle.Translate(-b.X - b.Width / 2, -b.Y - b.Height / 2); path.Transform(middle); }
            return path;
        }

        private static PartInk PartsOf(string action, string letter)
        {
            string key = action ?? "?" + letter;
            if (Known.TryGetValue(key, out PartInk ink)) return ink;
            ink = new PartInk { Coloured = action == "App:Folder" || action?.StartsWith("Folder:", StringComparison.Ordinal) == true || action == Helpers.Notes || action == Projects.Action };
            if (action != null) SystemIcons.Glyph(ink, action, Color.Black, 6, LineCap.Flat, false);
            else
            {
                // Schild mit Buchstabe
                var sign = new GraphicsPath(); sign.AddRectangle(new RectangleF(-26, -26, 52, 52)); ink.Parts.Add((PartKind.Body, sign));
                ink.Parts.Add((PartKind.Solid, Letter(letter, 40)));
            }
            if (Known.Count > 300) { foreach (PartInk old in Known.Values) foreach ((PartKind _, GraphicsPath p) in old.Parts) p.Dispose(); Known.Clear(); }
            return Known[key] = ink;
        }

        /// <summary>Wie ein Gegenstand aussieht: Umriss, Füllungen, Licht.</summary>
        private sealed class Look
        {
            public Color Edge, Light, Main, Deep;
            public float EdgeWidth = 2.6f, Line = 6;
            public bool Smooth;          // Verlauf statt Fläche
            public Color? Shine;         // helle Innenkante oben links
            public Color? Shadow; public float ShadowX, ShadowY;
            public Color? Side; public float Depth; // Dicke nach rechts unten
        }

        public static void Draw(Graphics g, string action, SystemIconStyle style, RectangleF box, Color accent, float opacity, Color color, string letter)
        {
            if (box.Width < 2) return;
            GraphicsState state = g.Save();
            try
            {
                switch (style)
                {
                    case SystemIconStyle.Chalk: case SystemIconStyle.Brass: case SystemIconStyle.Sketch: case SystemIconStyle.Phosphor: case SystemIconStyle.WindowsXp: case SystemIconStyle.Aqua: case SystemIconStyle.LiquidGlass: case SystemIconStyle.Neon: case SystemIconStyle.Phone: case SystemIconStyle.Windows2000:
                        g.TranslateTransform(box.X, box.Y); g.ScaleTransform(box.Width / 100f, box.Width / 100f);
                        Fine(g, action, letter, style, accent, color, opacity);
                        break;
                    default:
                        Bitmap grid = Grid(action, letter, style, color);
                        g.InterpolationMode = InterpolationMode.HighQualityBilinear; g.PixelOffsetMode = PixelOffsetMode.Half;
                        using (var attr = new ImageAttributes())
                        {
                            attr.SetColorMatrix(new ColorMatrix { Matrix33 = opacity }); attr.SetWrapMode(WrapMode.TileFlipXY);
                            g.DrawImage(grid, new[] { box.Location, new PointF(box.Right, box.Y), new PointF(box.X, box.Bottom) }, new RectangleF(0, 0, grid.Width, grid.Height), GraphicsUnit.Pixel, attr);
                        }
                        break;
                }
            }
            finally { g.Restore(state); }
        }

        // ------------------------------------------------------------------ Bildpunkte

        private const int Points = 40, Factor = 4;

        private static Bitmap Grid(string action, string letter, SystemIconStyle style, Color color)
        {
            var key = (action ?? "?" + letter, style, color.ToArgb());
            if (Grids.TryGetValue(key, out Bitmap known)) return known;
            using (var small = new Bitmap(Points, Points, PixelFormat.Format32bppArgb))
            {
                using (Graphics f = Graphics.FromImage(small))
                {
                    f.SmoothingMode = SmoothingMode.None; f.PixelOffsetMode = PixelOffsetMode.None;
                    f.ScaleTransform(Points / 100f, Points / 100f);
                    Coarse(f, action, letter, style, color);
                }
                int[] few = style == SystemIconStyle.Amiga ? Workbench : style == SystemIconStyle.Windows3 || style == SystemIconStyle.Windows95 || style == SystemIconStyle.Os2 ? Vga : null;
                var big = new Bitmap(Points * Factor, Points * Factor, PixelFormat.Format32bppPArgb);
                using (Graphics f = Graphics.FromImage(big))
                    for (int y = 0; y < Points; y++)
                        for (int x = 0; x < Points; x++)
                        {
                            Color c = small.GetPixel(x, y);
                            if (c.A < 128) continue;
                            using (var b = new SolidBrush(few == null ? Color.FromArgb(255, c) : Nearest(c, few))) f.FillRectangle(b, x * Factor, y * Factor, Factor, Factor);
                        }
                if (Grids.Count > 160) { foreach (Bitmap old in Grids.Values) old.Dispose(); Grids.Clear(); }
                return Grids[key] = big;
            }
        }

        private static Color Nearest(Color c, int[] few)
        {
            int best = 0; double least = double.MaxValue;
            foreach (int v in few)
            {
                double r = c.R - (v >> 16), g = c.G - (v >> 8 & 255), b = c.B - (v & 255), d = r * r * 0.35 + g * g * 0.5 + b * b * 0.25;
                if (d < least) { least = d; best = v; }
            }
            return Palette.Rgb(best);
        }

        private static void Coarse(Graphics f, string action, string letter, SystemIconStyle style, Color color)
        {
            const float px = 100f / Points;
            PartInk parts = PartsOf(action, letter);
            Color Mix(Color to, float t) => Contrast.Mix(color, to, t);
            Color gray = Palette.Rgb(0x808080), silver = Palette.Rgb(0xC0C0C0);
            f.TranslateTransform(50, 50);
            switch (style)
            {
                case SystemIconStyle.Windows1:
                    f.ScaleTransform(1.35f, 1.35f);
                    Objects(f, parts, new Look { Edge = Color.Black, Light = Color.White, Main = Color.White, Deep = Color.Black, EdgeWidth = px, Line = 5 });
                    break;
                case SystemIconStyle.Windows3:
                    f.TranslateTransform(-2, -2); f.ScaleTransform(1.35f, 1.35f);
                    Objects(f, parts, new Look { Edge = Color.Black, Light = Color.White, Main = Bright(color), Deep = Dark(color), EdgeWidth = px, Shadow = gray, ShadowX = px * 1.3f, ShadowY = px * 1.3f });
                    break;
                case SystemIconStyle.Windows95:
                    f.TranslateTransform(-2, -2); f.ScaleTransform(1.35f, 1.35f);
                    Objects(f, parts, new Look { Edge = Color.Black, Light = silver, Main = Bright(color), Deep = Dark(color), EdgeWidth = px, Shine = Color.White, Side = gray, Depth = px * 1.4f });
                    break;
                case SystemIconStyle.System7:
                    f.ScaleTransform(1.35f, 1.35f);
                    Objects(f, parts, new Look { Edge = Color.Black, Light = Mix(Color.White, 0.80f), Main = Mix(Color.White, 0.55f), Deep = Mix(Color.Black, 0.35f), EdgeWidth = px });
                    break;
                case SystemIconStyle.Platinum:
                    f.TranslateTransform(-2, -2); f.ScaleTransform(1.32f, 1.32f);
                    Objects(f, parts, new Look { Edge = Mix(Color.Black, 0.72f), Light = Mix(Color.White, 0.72f), Main = Mix(Color.White, 0.30f), Deep = Mix(Color.Black, 0.25f), EdgeWidth = px, Smooth = true, Shine = Color.White, Side = Mix(Color.Black, 0.45f), Depth = px * 1.4f });
                    break;
                case SystemIconStyle.Os2:
                    f.TranslateTransform(-2, -3); f.ScaleTransform(1.3f, 1.3f);
                    Objects(f, parts, new Look { Edge = Palette.Rgb(0x000080), Light = Color.White, Main = Palette.Rgb(0x00FFFF), Deep = Dark(color), EdgeWidth = px, Shine = Color.White, Side = Palette.Rgb(0x008080), Depth = px * 2 });
                    break;
                case SystemIconStyle.Amiga:
                    f.ScaleTransform(1.35f, 1.35f);
                    Objects(f, parts, new Look { Edge = Palette.Rgb(0x000022), Light = Color.White, Main = Palette.Rgb(0xFF8800), Deep = Palette.Rgb(0x0055AA), EdgeWidth = px, Shadow = Palette.Rgb(0x000022), ShadowX = px, ShadowY = px });
                    break;
                case SystemIconStyle.BeOS:
                    using (var lean = new Matrix(1.12f, -0.26f, 0, 1.22f, -3, 0)) f.MultiplyTransform(lean); // leicht schräg von der Seite
                    Objects(f, parts, new Look { Edge = Color.Black, Light = Mix(Color.White, 0.62f), Main = Vivid(color), Deep = Mix(Color.Black, 0.35f), EdgeWidth = px, Side = Mix(Color.Black, 0.5f), Depth = px * 2.4f });
                    break;
                default: // NeXTSTEP: graue Kachel mit Kante
                    f.TranslateTransform(-50, -50);
                    using (var b = new SolidBrush(Color.Black)) f.FillRectangle(b, 2.5f, 2.5f, 95, 95);
                    using (var b = new SolidBrush(Color.White)) f.FillRectangle(b, 2.5f, 2.5f, 92.5f, 92.5f);
                    using (var b = new SolidBrush(Palette.Rgb(0x555555))) f.FillRectangle(b, 5, 5, 90, 90);
                    using (var b = new SolidBrush(Palette.Rgb(0xAAAAAA))) f.FillRectangle(b, 5, 5, 87.5f, 87.5f);
                    f.TranslateTransform(48, 48);
                    Objects(f, parts, new Look { Edge = Color.Black, Light = Color.White, Main = Mix(Color.White, 0.25f), Deep = Mix(Color.Black, 0.3f), EdgeWidth = px, Side = Palette.Rgb(0x555555), Depth = px * 1.5f });
                    break;
            }
        }

        /// <summary>Kräftige Grundfarbe des alten Farbkastens.</summary>
        private static Color Bright(Color c) { float h = c.GetHue(); return c.GetSaturation() < 0.2f ? Palette.Rgb(0xC0C0C0) : Palette.Rgb(h < 20 || h >= 330 ? 0xFF0000 : h < 75 ? 0xFFFF00 : h < 155 ? 0x00FF00 : h < 200 ? 0x00FFFF : h < 262 ? 0x0000FF : 0xFF00FF); }
        private static Color Dark(Color c) { Color b = Bright(c); return b.R == 0xC0 ? Palette.Rgb(0x808080) : Color.FromArgb(b.R / 255 * 128, b.G / 255 * 128, b.B / 255 * 128); }
        private static Color Vivid(Color c) { int top = Math.Max(1, Math.Max((int)c.R, Math.Max((int)c.G, (int)c.B))); float k = 240f / top; return Color.FromArgb((int)(c.R * k), (int)(c.G * k), (int)(c.B * k)); }

        // ------------------------------------------------------------------ glatte Stile

        private static void Fine(Graphics g, string action, string letter, SystemIconStyle style, Color accent, Color color, float opacity)
        {
            int a = (int)(255 * opacity);
            PartInk parts = PartsOf(action, letter);
            Color Mix(Color to, float t) => Color.FromArgb(a, Contrast.Mix(color, to, t));
            switch (style)
            {
                case SystemIconStyle.Windows2000:
                    g.TranslateTransform(48, 48); g.ScaleTransform(1.32f, 1.32f);
                    Objects(g, parts, new Look { Edge = Mix(Color.Black, 0.68f), Light = Mix(Color.White, 0.86f), Main = Mix(Color.White, 0.35f), Deep = Mix(Color.Black, 0.15f), EdgeWidth = 1.8f, Smooth = true, Shadow = Color.FromArgb(a / 4, Color.Black), ShadowX = 3, ShadowY = 3 });
                    break;
                case SystemIconStyle.WindowsXp:
                    g.TranslateTransform(48, 47); g.ScaleTransform(1.36f, 1.36f);
                    Objects(g, parts, new Look { Edge = Mix(Color.Black, 0.42f), Light = Mix(Color.White, 0.80f), Main = Color.FromArgb(a, Vivid(color)), Deep = Mix(Color.Black, 0.12f), EdgeWidth = 2.4f, Line = 7, Smooth = true, Shine = Color.FromArgb(a * 4 / 5, Color.White), Shadow = Color.FromArgb(a / 4, Color.Black), ShadowX = 2.4f, ShadowY = 3.4f });
                    break;
                case SystemIconStyle.Aqua:
                    g.TranslateTransform(50, 48); g.ScaleTransform(1.42f, 1.42f);
                    Objects(g, parts, new Look { Edge = Mix(Color.Black, 0.35f), Light = Mix(Color.White, 0.90f), Main = Color.FromArgb(a, Contrast.Mix(Vivid(color), Color.White, 0.12f)), Deep = Mix(Color.Black, 0.05f), EdgeWidth = 1.2f, Line = 7.5f, Smooth = true, Shine = Color.FromArgb(a, Color.White), Shadow = Color.FromArgb(a * 3 / 10, Color.Black), ShadowX = 0, ShadowY = 4 });
                    break;
                case SystemIconStyle.Phone:
                    using (var tile = new SolidBrush(Color.FromArgb(a, Contrast.Ensure(accent, Color.White, Color.Black, 3)))) g.FillRectangle(tile, 3, 3, 94, 94);
                    g.TranslateTransform(50, 50);
                    using (var ring = new Pen(Color.FromArgb(a, Color.White), 3.6f)) g.DrawEllipse(ring, -36, -36, 72, 72);
                    g.ScaleTransform(0.74f, 0.74f);
                    if (action != null) SystemIcons.Glyph(g, action, Color.FromArgb(a, Color.White), 6.5f, LineCap.Flat, false);
                    else using (GraphicsPath path = Letter(letter, 58)) using (var brush = new SolidBrush(Color.FromArgb(a, Color.White))) g.FillPath(brush, path);
                    break;
                case SystemIconStyle.Neon:
                {
                    Color glow = Vivid(color); if (glow.GetBrightness() < 0.6f) glow = Contrast.Mix(glow, Color.White, 0.30f);
                    using (GraphicsPath tile = IconShapes.Path(new RectangleF(5, 5, 90, 90), 20))
                    {
                        using (var back = new LinearGradientBrush(new RectangleF(0, 0, 100, 101), Color.FromArgb(a, 0x2A, 0x10, 0x48), Color.FromArgb(a, 0x10, 0x08, 0x26), 90f)) g.FillPath(back, tile);
                        using (var edge = new Pen(Color.FromArgb(a * 7 / 10, glow), 2)) g.DrawPath(edge, tile);
                    }
                    g.TranslateTransform(50, 50);
                    foreach ((float width, int alpha, Color c) in new[] { (15f, a / 9, glow), (9f, a / 5, glow), (4.4f, a, glow), (1.6f, a, Color.White) })
                        using (var pen = new Pen(Color.FromArgb(alpha, c), width) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round })
                            foreach ((PartKind _, GraphicsPath p) in parts.Parts) if (action != null || p != parts.Parts[0].Path) g.DrawPath(pen, p);
                    break;
                }
                case SystemIconStyle.Brass: // Plakette mit eingraviertem Zeichen
                {
                    using (var shadow = new SolidBrush(Color.FromArgb(a / 4, Color.Black))) g.FillEllipse(shadow, 6, 9, 90, 90);
                    using (var rim = new LinearGradientBrush(new RectangleF(3, 3, 94, 94), Color.FromArgb(a, 0xFF, 0xF0, 0xBC), Color.FromArgb(a, 0x7A, 0x52, 0x14), 50f)) g.FillEllipse(rim, 4, 4, 92, 92);
                    using (var face = new LinearGradientBrush(new RectangleF(9, 9, 82, 82), Color.FromArgb(a, 0xC4, 0x96, 0x40), Color.FromArgb(a, 0xF0, 0xD2, 0x86), 50f)) g.FillEllipse(face, 10, 10, 80, 80);
                    void Cut(Color c, float by) { GraphicsState before = g.Save(); g.TranslateTransform(50 + by, 50 + by); g.ScaleTransform(0.88f, 0.88f); if (action != null) SystemIcons.Glyph(g, action, c, 6.4f, LineCap.Round, false); else using (GraphicsPath path = Letter(letter, 52)) using (var brush = new SolidBrush(c)) g.FillPath(brush, path); g.Restore(before); }
                    Cut(Color.FromArgb(a * 7 / 10, 0xFF, 0xF4, 0xCC), 1.6f); Cut(Color.FromArgb(a, 0x3E, 0x26, 0x06), 0);
                    break;
                }
                case SystemIconStyle.Sketch: // Buntstift: Strich doppelt gezogen, Farbe schraffiert
                    g.TranslateTransform(50, 50); g.ScaleTransform(1.36f, 1.36f);
                    using (var pencil = new HatchBrush(HatchStyle.WideUpwardDiagonal, Color.FromArgb(a * 6 / 10, Contrast.Mix(color, Color.White, 0.30f)), Color.FromArgb(a * 2 / 10, color)))
                        foreach ((PartKind kind, GraphicsPath p) in parts.Parts) if (kind != PartKind.Line) g.FillPath(pencil, p);
                    foreach ((float turn, float by, int alpha) in new[] { (-1.6f, 0.4f, a), (1.4f, -0.5f, a / 2) })
                    {
                        GraphicsState before = g.Save(); g.RotateTransform(turn); g.TranslateTransform(by, -by);
                        using (var pen = new Pen(Color.FromArgb(alpha, Contrast.Mix(color, Color.Black, 0.45f)), 2.3f) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round }) foreach ((PartKind _, GraphicsPath p) in parts.Parts) g.DrawPath(pen, p);
                        g.Restore(before);
                    }
                    break;
                case SystemIconStyle.Chalk: // helle, etwas körnige Striche
                    g.TranslateTransform(50, 50); g.ScaleTransform(1.34f, 1.34f);
                    Color chalk = Contrast.Mix(color, Color.White, 0.72f);
                    using (var soft = new HatchBrush(HatchStyle.Percent30, Color.FromArgb(a * 6 / 10, chalk), Color.FromArgb(a / 10, chalk))) foreach ((PartKind kind, GraphicsPath p) in parts.Parts) if (kind == PartKind.Solid) g.FillPath(soft, p);
                    foreach ((float width, int alpha) in new[] { (4.4f, a * 3 / 10), (2.5f, a) })
                        using (var pen = new Pen(Color.FromArgb(alpha, chalk), width) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round }) foreach ((PartKind _, GraphicsPath p) in parts.Parts) g.DrawPath(pen, p);
                    break;
                case SystemIconStyle.Phosphor: // grün nachleuchtend, mit Zeilen
                {
                    Color green = Color.FromArgb(a, 0x5C, 0xFF, 0x8C);
                    g.TranslateTransform(50, 50); g.ScaleTransform(1.3f, 1.3f);
                    foreach ((float width, int alpha) in new[] { (12f, a / 10), (7.5f, a / 5), (4f, a) })
                        using (var pen = new Pen(Color.FromArgb(alpha, green), width) { LineJoin = LineJoin.Round }) foreach ((PartKind _, GraphicsPath p) in parts.Parts) g.DrawPath(pen, p);
                    using (var row = new Pen(Color.FromArgb(a * 3 / 10, 0, 20, 8), 1)) for (float y = -36; y < 36; y += 3.4f) g.DrawLine(row, -36, y, 36, y);
                    break;
                }
                default: // flüssiges Glas
                    using (GraphicsPath tile = IconShapes.Path(new RectangleF(4, 4, 92, 92), 27))
                    {
                        using (var back = new LinearGradientBrush(new RectangleF(0, 0, 100, 101), Color.FromArgb(a * 62 / 100, Contrast.Mix(color, Color.White, 0.34f)), Color.FromArgb(a * 86 / 100, Contrast.Mix(color, Color.Black, 0.12f)), 90f)) g.FillPath(back, tile);
                        using (var rim = new LinearGradientBrush(new RectangleF(0, 0, 101, 101), Color.FromArgb(a, Color.White), Color.FromArgb(a / 8, Color.White), 60f)) using (var pen = new Pen(rim, 2.4f)) g.DrawPath(pen, tile);
                    }
                    g.TranslateTransform(50, 50);
                    if (action != null) SystemIcons.Glyph(g, action, Color.FromArgb(a, Color.White), 6.4f, LineCap.Round, false);
                    else using (GraphicsPath path = Letter(letter, 54)) using (var brush = new SolidBrush(Color.FromArgb(a, Color.White))) g.FillPath(brush, path);
                    break;
            }
        }

        // ------------------------------------------------------------------ Gegenstände

        private static void Objects(Graphics g, PartInk ink, Look look)
        {
            if (ink.Coloured) look.Light = look.Smooth ? Contrast.Mix(look.Main, look.Light, 0.35f) : look.Main; // Ordner sind ganz in ihrer Farbe
            float wide = look.Line + look.EdgeWidth * 2;
            void Shape((PartKind Kind, GraphicsPath Path) part, Color c)
            {
                if (part.Kind != PartKind.Line) using (var b = new SolidBrush(c)) g.FillPath(b, part.Path);
                using (var pen = new Pen(c, part.Kind == PartKind.Line ? wide : look.EdgeWidth * 2) { LineJoin = LineJoin.Round, StartCap = LineCap.Square, EndCap = LineCap.Square }) g.DrawPath(pen, part.Path);
            }
            void Moved(float x, float y, Action draw) { Matrix before = g.Transform; g.TranslateTransform(x, y); draw(); g.Transform = before; before.Dispose(); }

            if (look.Shadow is Color shadow)
                Moved(look.ShadowX, look.ShadowY, () =>
                {
                    // als ein Stück, sonst wird der Schatten an Überlappungen dunkler
                    using (var all = new GraphicsPath { FillMode = FillMode.Winding })
                    {
                        foreach ((PartKind kind, GraphicsPath path) in ink.Parts)
                            if (kind != PartKind.Line || !Inside(ink.Parts, path)) using (var copy = (GraphicsPath)path.Clone())
                            {
                                if (kind == PartKind.Line) using (var pen = new Pen(Color.Black, wide) { LineJoin = LineJoin.Round, StartCap = LineCap.Square, EndCap = LineCap.Square }) copy.Widen(pen);
                                all.AddPath(copy, false);
                            }
                        using (var b = new SolidBrush(shadow)) g.FillPath(b, all);
                    }
                });
            if (look.Side is Color side)
                for (float d = look.Depth; d > 0; d -= 1.2f) Moved(d, d, () => { foreach (var part in ink.Parts) if (part.Kind != PartKind.Line || !Inside(ink.Parts, part.Path)) Shape(part, d == look.Depth ? look.Edge : side); });

            // Umrisse zuerst, damit Teile ineinander übergehen; ein geschlossener Körper deckt, was hinter ihm liegt
            int bodies = 0;
            foreach (var part in ink.Parts)
            {
                bool first = part.Kind == PartKind.Body && bodies++ == 0;
                RectangleF b = part.Path.GetBounds(); b.Inflate(1, 1);
                Color c = part.Kind == PartKind.Body ? first ? look.Light : look.Main : part.Kind == PartKind.Solid ? look.Main : bodies > 0 ? look.Deep : look.Main;
                switch (part.Kind)
                {
                    case PartKind.Line when bodies > 0 && Inside(ink.Parts, part.Path): // Zeichnung auf dem Körper
                        using (var pen = new Pen(look.Deep, look.Line * 0.72f)) g.DrawPath(pen, part.Path);
                        break;
                    case PartKind.Line:
                        Shape(part, look.Edge);
                        using (var pen = new Pen(c, look.Line)) g.DrawPath(pen, part.Path);
                        if (look.Shine is Color light && look.Smooth) Moved(-look.Line * 0.18f, -look.Line * 0.18f, () => { using (var pen = new Pen(Color.FromArgb(light.A * 6 / 10, light), look.Line * 0.22f)) g.DrawPath(pen, part.Path); });
                        break;
                    default:
                        Shape(part, look.Edge);
                        Color from = first ? look.Light : Contrast.Mix(c, Color.White, 0.45f), to = first ? Contrast.Mix(look.Light, look.Main, 0.55f) : c;
                        if (look.Smooth) using (var fill = new LinearGradientBrush(b, Color.FromArgb(c.A, from), Color.FromArgb(c.A, to), 60f)) g.FillPath(fill, part.Path);
                        else using (var fill = new SolidBrush(c)) g.FillPath(fill, part.Path);
                        if (look.Shine is Color shine && part.Kind == PartKind.Body)
                        {
                            GraphicsState state = g.Save();
                            g.SetClip(part.Path, CombineMode.Intersect);
                            using (var pen = new Pen(shine, look.EdgeWidth * 1.3f)) { g.TranslateTransform(look.EdgeWidth * 0.75f, look.EdgeWidth * 0.75f); g.DrawPath(pen, part.Path); }
                            g.Restore(state);
                        }
                        break;
                }
            }
        }

        private static bool Inside(List<(PartKind Kind, GraphicsPath Path)> parts, GraphicsPath line)
        {
            RectangleF l = line.GetBounds();
            foreach ((PartKind kind, GraphicsPath path) in parts)
            {
                if (kind != PartKind.Body) continue;
                RectangleF b = path.GetBounds(); b.Inflate(1.5f, 1.5f);
                if (b.Contains(l)) return true;
            }
            return false;
        }
    }
}
