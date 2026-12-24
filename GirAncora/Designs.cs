using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace GirAncora
{
    public enum DockDesign { Standard, Windows11, Aero, Flat, Glow, Aqua, Liquid }

    /// <summary>Fertige Designs: Fläche, Mitte und Verhalten der Symbole. Farben kommen weiter aus der Palette.</summary>
    internal static class Designs
    {
        public static bool IsGlass(DockDesign d) { return d == DockDesign.Windows11 || d == DockDesign.Aero || d == DockDesign.Liquid; }
        /// <summary>Symbole wachsen samt Nachbarn und bekommen keine Kachel.</summary>
        public static bool Magnifies(DockDesign d) { return d == DockDesign.Aqua || d == DockDesign.Liquid; }
        public static float Zoom(DockDesign d) { return Magnifies(d) ? 0.46f : 0.24f; }

        /// <summary>Empfohlene Transparenz in Prozent, beim Auswählen vorgeschlagen.</summary>
        public static int Transparency(DockDesign d)
        {
            switch (d)
            {
                case DockDesign.Windows11: return 35;
                case DockDesign.Aero: return 60;
                case DockDesign.Flat: return 0;
                case DockDesign.Glow: return 8;
                case DockDesign.Aqua: return 22;
                case DockDesign.Liquid: return 70;
                default: return 10;
            }
        }

        public static string Name(DockDesign d)
        {
            switch (d)
            {
                case DockDesign.Windows11: return L.T("DesignWindows11");
                case DockDesign.Aero: return L.T("DesignAero");
                case DockDesign.Flat: return L.T("DesignFlat");
                case DockDesign.Glow: return L.T("DesignGlow");
                case DockDesign.Aqua: return L.T("DesignAqua");
                case DockDesign.Liquid: return L.T("DesignLiquid");
                default: return L.T("DesignStandard");
            }
        }

        /// <summary>Platz, den ein Design außerhalb der Fläche braucht (Leuchten, Schatten).</summary>
        public static float Margin(DockDesign d) { return d == DockDesign.Standard || d == DockDesign.Flat ? 0 : 16; }

        /// <summary>Farben für die Dockfläche; Dialoge behalten die neutralen.</summary>
        public static Palette Colors(Palette p, DockDesign d)
        {
            if (p.HighContrast || d != DockDesign.Aero && d != DockDesign.Glow) return p;
            var q = new Palette { Dark = p.Dark, Accent = p.Accent };
            if (d == DockDesign.Glow) { q.Dark = true; q.Back = Color.FromArgb(0x0D, 0x0E, 0x14); }
            else q.Back = Contrast.Mix(p.Back, p.Accent, p.Dark ? 0.28f : 0.34f);
            q.Finish();
            return q;
        }

        private static Pen Line(Color c, int alpha, float width) { return new Pen(Color.FromArgb(alpha, c), width); }

        /// <summary>Alles über der getönten Fläche: Glanz, Streifen, Rand. s = Skalierung.</summary>
        public static void Surface(Graphics g, DockDesign d, RectangleF r, Palette p, float opacity, float s)
        {
            float line = Math.Max(1, s);
            switch (d)
            {
                case DockDesign.Windows11:
                    using (var top = new LinearGradientBrush(Grow(r, 1), Color.FromArgb(p.Dark ? 20 : 60, Color.White), Color.FromArgb(0, Color.White), 90f)) g.FillEllipse(top, r);
                    using (Pen edge = Line(p.Dark ? Color.White : Color.Black, p.Dark ? 48 : 34, line)) g.DrawEllipse(edge, r);
                    break;
                case DockDesign.Aero:
                {
                    using (var glow = new GraphicsPath())
                    {
                        glow.AddEllipse(r.X, r.Y + r.Height * 0.45f, r.Width, r.Height * 0.95f);
                        using (var brush = new PathGradientBrush(glow) { CenterColor = Color.FromArgb(90, Contrast.Mix(p.Accent, Color.White, 0.5f)), SurroundColors = new[] { Color.FromArgb(0, p.Accent) } }) InEllipse(g, r, () => g.FillPath(brush, glow));
                    }
                    InEllipse(g, r, () =>
                    {
                        // Glanz: obere Hälfte, nach unten gewölbt abgeschnitten
                        using (var gloss = new GraphicsPath())
                        {
                            gloss.AddRectangle(new RectangleF(r.X, r.Y, r.Width, r.Height * 0.40f));
                            gloss.AddEllipse(r.X - r.Width * 0.25f, r.Y + r.Height * 0.27f, r.Width * 1.5f, r.Height * 0.26f);
                            gloss.FillMode = FillMode.Winding;
                            using (var brush = new LinearGradientBrush(new RectangleF(r.X, r.Y - 1, r.Width, r.Height * 0.54f), Color.FromArgb(125, Color.White), Color.FromArgb(22, Color.White), 90f)) g.FillPath(brush, gloss);
                        }
                        // zwei schräge Lichtstreifen
                        foreach (float at in new[] { 0.18f, 0.44f })
                        {
                            float w = r.Width * (at < 0.3f ? 0.13f : 0.07f), x = r.X + r.Width * at, lean = r.Width * 0.20f;
                            using (var brush = new SolidBrush(Color.FromArgb(20, Color.White)))
                                g.FillPolygon(brush, new[] { new PointF(x + lean, r.Y), new PointF(x + lean + w, r.Y), new PointF(x - lean + w, r.Bottom), new PointF(x - lean, r.Bottom) });
                        }
                    });
                    using (Pen dark = Line(Color.Black, 150, line)) g.DrawEllipse(dark, r);
                    using (Pen light = Line(Color.White, 170, line)) g.DrawEllipse(light, Grow(r, -line));
                    break;
                }
                case DockDesign.Glow:
                    for (int i = 7; i >= 1; i--) using (Pen soft = Line(p.Accent, 21, line * i * 3.4f)) g.DrawEllipse(soft, r);
                    using (Pen core = Line(Contrast.Mix(p.Accent, Color.White, 0.35f), 255, line * 1.6f)) g.DrawEllipse(core, r);
                    break;
                case DockDesign.Aqua:
                    InEllipse(g, r, () => { using (Pen stripe = Line(p.Dark ? Color.White : Color.FromArgb(40, 70, 120), 16, line)) for (float y = r.Y; y < r.Bottom; y += 4 * line) g.DrawLine(stripe, r.X, y, r.Right, y); });
                    using (var top = new LinearGradientBrush(Grow(r, 1), Color.FromArgb(p.Dark ? 46 : 150, Color.White), Color.FromArgb(0, Color.White), 90f)) g.FillEllipse(top, r);
                    using (Pen edge = Line(p.Dark ? Color.White : Color.Black, p.Dark ? 70 : 60, line)) g.DrawEllipse(edge, r);
                    using (Pen light = Line(Color.White, p.Dark ? 30 : 190, line)) g.DrawEllipse(light, Grow(r, -line));
                    break;
                case DockDesign.Liquid: Rim(g, r, p, s, 1); break;
            }
        }

        /// <summary>Die Mitte über ihrer Grundfläche.</summary>
        public static void Hub(Graphics g, DockDesign d, float radius, Palette p, float s, bool filled)
        {
            var r = new RectangleF(-radius, -radius, radius * 2, radius * 2);
            float line = Math.Max(1, s);
            switch (d)
            {
                case DockDesign.Flat: return;
                case DockDesign.Aero:
                case DockDesign.Aqua:
                    var gloss = new RectangleF(-radius * 0.78f, -radius * 0.95f, radius * 1.56f, radius * 0.92f);
                    using (var brush = new LinearGradientBrush(Grow(gloss, 1), Color.FromArgb(d == DockDesign.Aqua ? 120 : 95, Color.White), Color.FromArgb(6, Color.White), 90f)) g.FillEllipse(brush, gloss);
                    using (Pen edge = Line(Color.Black, 120, line)) g.DrawEllipse(edge, r);
                    using (Pen light = Line(Color.White, 90, line)) g.DrawEllipse(light, Grow(r, -line));
                    return;
                case DockDesign.Glow:
                    for (int i = 4; i >= 1; i--) using (Pen soft = Line(p.Accent, 18, line * i * 2.4f)) g.DrawEllipse(soft, r);
                    using (Pen core = Line(p.Accent, 230, line * 1.2f)) g.DrawEllipse(core, r);
                    return;
                case DockDesign.Liquid: Rim(g, r, p, s, 0.8f); return;
                default:
                    using (Pen edge = Line(p.Text, 45, Math.Max(1, 1.2f * s))) g.DrawEllipse(edge, r);
                    return;
            }
        }

        /// <summary>Lichtkante eines Glastropfens: hell oben links und unten rechts, dazwischen fast unsichtbar.</summary>
        private static void Rim(Graphics g, RectangleF r, Palette p, float s, float strength)
        {
            float line = Math.Max(1, s);
            using (var body = new GraphicsPath())
            {
                body.AddEllipse(r);
                using (var inner = new PathGradientBrush(body) { CenterColor = Color.FromArgb(0, Color.White), SurroundColors = new[] { Color.FromArgb((int)(75 * strength), Color.White) }, FocusScales = new PointF(0.86f, 0.86f) }) g.FillEllipse(inner, r);
            }
            var blend = new ColorBlend(5)
            {
                Positions = new[] { 0f, 0.28f, 0.5f, 0.72f, 1f },
                Colors = new[] { Color.FromArgb((int)(245 * strength), Color.White), Color.FromArgb(70, Color.White), Color.FromArgb(28, Color.White), Color.FromArgb(70, Color.White), Color.FromArgb((int)(215 * strength), Color.White) }
            };
            using (var brush = new LinearGradientBrush(Grow(r, 2), Color.White, Color.White, 52f) { InterpolationColors = blend })
            using (var pen = new Pen(brush, line * 1.8f)) g.DrawEllipse(pen, Grow(r, -line * 0.4f));
            using (Pen shade = Line(Color.Black, 40, line)) g.DrawEllipse(shade, Grow(r, line * 0.6f));
        }

        private static void InEllipse(Graphics g, RectangleF r, Action draw)
        {
            using (var path = new GraphicsPath())
            {
                path.AddEllipse(Grow(r, -0.5f));
                GraphicsState state = g.Save();
                g.SetClip(path, CombineMode.Intersect);
                draw();
                g.Restore(state);
            }
        }

        public static RectangleF Grow(RectangleF r, float by) { return new RectangleF(r.X - by, r.Y - by, r.Width + by * 2, r.Height + by * 2); }
    }
}
