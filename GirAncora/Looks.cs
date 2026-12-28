using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;

namespace GirAncora
{
    /// <summary>
    /// Zweite Runde alter und neuerer Oberflächen, nur für das Dock. Alles selbst gezeichnet, ohne Bilder oder Logos der Hersteller.
    /// </summary>
    internal static class Looks
    {
        private static Color C(int rgb) { return Palette.Rgb(rgb); }
        private static Color A(int rgb, int alpha) { return Color.FromArgb(alpha, Palette.Rgb(rgb)); }
        public static bool Is(DockDesign d) { return d >= DockDesign.Win1 && d <= DockDesign.Synthwave; }

        /// <summary>Fläche und Akzent, danach die Mitte und ihr Akzent.</summary>
        private static (int Back, int Accent, int Hub, int HubAccent) ColorsOf(DockDesign d)
        {
            switch (d)
            {
                case DockDesign.Win1: return (0xFFFFFF, 0x0000AA, 0x0000AA, 0xFFFFFF);
                case DockDesign.VistaBasic: return (0xCFE0F1, 0x2A5C9A, 0x3A6EA8, 0xD8ECFF);
                case DockDesign.Win8: return (0x2A1070, 0xB28DFF, 0x5133AB, 0xFFFFFF);
                case DockDesign.Win10: return (0x1F1F1F, 0x4CA6EA, 0x2D2D30, 0x4CA6EA);
                case DockDesign.Phone7: return (0x000000, 0x1BA1E2, 0x1BA1E2, 0xFFFFFF);
                case DockDesign.Phone8: return (0x0A0A0A, 0x6A8DFF, 0x0050EF, 0xFFFFFF);
                case DockDesign.System7: return (0xEEEEEE, 0x333399, 0xCCCCFF, 0x333366);
                case DockDesign.Rhapsody: return (0xD4D4D4, 0x3F5F9F, 0x4F6496, 0xE4ECFF);
                case DockDesign.BrushedMetal: return (0xB7BABF, 0x24508C, 0xDADDE1, 0x24508C);
                case DockDesign.OS2: return (0xCCCCCC, 0x006060, 0x007070, 0xE0FFFF);
                default: return (0x1A0B2E, 0xFF5CD6, 0x2A0F4C, 0x3DF0FF); // Synthwave
            }
        }

        public static Palette Dock(DockDesign d) { var c = ColorsOf(d); return Xp.Make(C(c.Back), C(c.Accent)); }
        public static Palette Hub(DockDesign d) { var c = ColorsOf(d); return Xp.Make(C(c.Hub), C(c.HubAccent)); }

        // ------------------------------------------------------------------ Fläche

        public static void Surface(Graphics g, DockDesign d, RectangleF r, float line)
        {
            float k = line * 1.6f; // Kanten der Neunziger wären sonst kaum zu sehen
            switch (d)
            {
                case DockDesign.Win1: // Raster aus zwei Farben, dicker blauer Rahmen
                    Designs.InEllipse(g, r, () => { using (var dots = new HatchBrush(HatchStyle.Percent10, A(0x00AAAA, 200), Color.Transparent)) g.FillEllipse(dots, Designs.Grow(r, -r.Width * 0.06f)); });
                    Ring(g, r, 4 * line, C(0x0000AA), 8 * line);
                    Ring(g, r, 0.5f * line, Color.Black, line); Ring(g, r, 8.5f * line, Color.Black, line);
                    return;
                case DockDesign.VistaBasic: // matt und undurchsichtig, mit sanftem Verlauf
                    using (var top = new LinearGradientBrush(Designs.Grow(r, 1), A(0xFFFFFF, 150), A(0x7FA8D0, 90), 90f)) g.FillEllipse(top, r);
                    Ring(g, r, 0.5f * line, C(0x5B6F86), line); Ring(g, r, 1.7f * line, A(0xFFFFFF, 210), 1.4f * line);
                    Ring(g, r, 6 * line, A(0x8FB0D2, 160), line);
                    return;
                case DockDesign.Win8: // eine Farbe, dazu die geschwungenen Linien des Startbildschirms
                    Designs.InEllipse(g, r, () =>
                    {
                        int[] tones = { 0x5A2FC2, 0x6B3FD0, 0x43209E };
                        for (int i = 0; i < 6; i++) using (var pen = new Pen(A(tones[i % 3], 120), r.Width * 0.018f)) g.DrawArc(pen, r.X - r.Width * (0.35f - i * 0.05f), r.Y + r.Height * (0.36f + i * 0.055f), r.Width * 1.35f, r.Height * 0.95f, 200, 130);
                    });
                    return;
                case DockDesign.Win10:
                    Ring(g, r, 0.5f * line, C(0x3A3A3A), line);
                    using (var pen = new Pen(C(0x0078D7), 2.4f * line)) g.DrawArc(pen, Designs.Grow(r, -1.2f * line), 60, 60);
                    return;
                case DockDesign.Phone7: return; // Schwarz und sonst nichts
                case DockDesign.Phone8: // Kacheln in Tönen einer Farbe am Rand
                {
                    int[] tones = { 0x0050EF, 0x1F66FF, 0x0040C0, 0x3C7BFF, 0x0050EF, 0x0034A0 };
                    float[] spans = { 40, 20, 20, 40, 20, 40 };
                    float at = -90, w = Math.Max(4 * line, r.Width * 0.022f);
                    for (int i = 0; at < 269; i++) { float span = spans[i % spans.Length]; using (var pen = new Pen(C(tones[i % tones.Length]), w)) g.DrawArc(pen, Designs.Grow(r, -w / 2), at + 0.7f, span - 1.4f); at += span; }
                    return;
                }
                case DockDesign.System7: // Titelstreifen oben und unten, zarter Fliederton in der Kante
                    Designs.InEllipse(g, r, () =>
                    {
                        using (var pen = new Pen(C(0x8A8A9C), line))
                            for (int i = 0; i < 6; i++) { float y = 7 * k + i * 3 * k; g.DrawLine(pen, r.X, r.Y + y, r.Right, r.Y + y); g.DrawLine(pen, r.X, r.Bottom - y, r.Right, r.Bottom - y); }
                    });
                    Ring(g, r, 0.5f * k, Color.Black, k); Ring(g, r, 2 * k, C(0xCCCCFF), 2 * k); Ring(g, r, 3.4f * k, C(0x9999CC), 0.8f * k);
                    return;
                case DockDesign.Rhapsody: // Platinum trifft NeXT: feine senkrechte Rillen und eine kräftige Kante
                    Designs.InEllipse(g, r, () => { using (var pen = new Pen(A(0x000000, 14), line)) for (float x = r.X; x < r.Right; x += 3 * line) g.DrawLine(pen, x, r.Y, x, r.Bottom); });
                    Ring(g, r, 0.5f * k, C(0x222222), k); Bevel(g, r, 2 * k, Color.White, C(0x7E7E7E), 2 * k); Bevel(g, r, 6 * k, C(0x9A9A9A), Color.White, 0.8f * k);
                    return;
                case DockDesign.BrushedMetal: // feine waagerechte Bürststriche
                    Designs.InEllipse(g, r, () =>
                    {
                        using (var shine = new LinearGradientBrush(Designs.Grow(r, 1), Color.White, Color.White, 90f) { InterpolationColors = new ColorBlend(5) { Positions = new[] { 0f, 0.18f, 0.5f, 0.82f, 1f }, Colors = new[] { A(0xFFFFFF, 130), A(0xFFFFFF, 20), A(0xFFFFFF, 70), A(0x000000, 10), A(0x000000, 60) } } }) g.FillRectangle(shine, r);
                        uint seed = 7;
                        for (float y = r.Y; y < r.Bottom; y += line)
                        {
                            seed = seed * 1664525 + 1013904223;
                            int tone = (int)(seed >> 24) % 34 - 17;
                            float from = r.X + (seed >> 12 & 255) / 255f * r.Width * 0.4f - r.Width * 0.2f;
                            using (var pen = new Pen(tone > 0 ? Color.FromArgb(tone * 3, Color.White) : Color.FromArgb(-tone * 2, Color.Black), line)) g.DrawLine(pen, from, y, from + r.Width, y);
                        }
                    });
                    Ring(g, r, 0.5f * line, C(0x55585E), line); Ring(g, r, 1.6f * line, A(0xFFFFFF, 190), 1.2f * line);
                    return;
                case DockDesign.OS2: // dicker Rahmen mit den typischen Eckmarken
                    Ring(g, r, 4 * k, C(0xB0B0B0), 6 * k);
                    Bevel(g, r, 0.6f * k, Color.White, C(0x404040), 1.2f * k); Bevel(g, r, 7.4f * k, C(0x606060), Color.White, k);
                    using (var pen = new Pen(C(0x404040), k))
                        for (int i = 0; i < 4; i++)
                            foreach (double off in new[] { -0.09, 0.09 })
                            {
                                double w = Math.PI / 4 + i * Math.PI / 2 + off; float x = (float)Math.Cos(w), y = (float)Math.Sin(w), cx = r.X + r.Width / 2, cy = r.Y + r.Height / 2;
                                g.DrawLine(pen, cx + x * (r.Width / 2 - k), cy + y * (r.Height / 2 - k), cx + x * (r.Width / 2 - 7 * k), cy + y * (r.Height / 2 - 7 * k));
                            }
                    return;
                default: Synth(g, r, line); return;
            }
        }

        /// <summary>Abendhimmel, gestreifte Sonne, Gitter bis zum Horizont und ein Rand wie eine Neonröhre.</summary>
        private static void Synth(Graphics g, RectangleF r, float line)
        {
            Designs.InEllipse(g, r, () =>
            {
                float cx = r.X + r.Width / 2, horizon = r.Y + r.Height * 0.60f;
                using (var sky = new LinearGradientBrush(new RectangleF(r.X, r.Y - 1, r.Width, horizon - r.Y + 2), A(0x120626, 255), A(0x7A1E6E, 235), 90f)) g.FillRectangle(sky, r.X, r.Y, r.Width, horizon - r.Y);
                float s = r.Width * 0.26f;
                var sun = new RectangleF(cx - s, horizon - s * 1.35f, s * 2, s * 2);
                using (var fill = new LinearGradientBrush(Designs.Grow(sun, 1), C(0xFFD35A), C(0xFF2E88), 90f)) g.FillEllipse(fill, sun);
                using (var gap = new SolidBrush(C(0x6A1A66))) for (int i = 0; i < 5; i++) g.FillRectangle(gap, sun.X, horizon - s * (0.16f + i * 0.22f), sun.Width, s * (0.075f - i * 0.011f));
                using (var ground = new LinearGradientBrush(new RectangleF(r.X, horizon - 1, r.Width, r.Bottom - horizon + 2), C(0x2C0B4A), C(0x0C0320), 90f)) g.FillRectangle(ground, r.X, horizon, r.Width, r.Bottom - horizon);
                using (var grid = new Pen(A(0xFF4FD8, 150), line))
                {
                    for (int i = -12; i <= 12; i++) g.DrawLine(grid, cx + i * r.Width * 0.035f, horizon, cx + i * r.Width * 0.22f, r.Bottom);
                    for (int i = 0; i < 9; i++) { float y = horizon + (r.Bottom - horizon) * (float)Math.Pow(i / 8.0, 1.9); g.DrawLine(grid, r.X, y, r.Right, y); }
                }
            });
            Neon(g, r, C(0xFF4FD8), line, 5);
        }

        private static void Neon(Graphics g, RectangleF r, Color c, float line, int rings)
        {
            for (int i = rings; i >= 1; i--) using (var soft = new Pen(Color.FromArgb(24, c), line * i * 3)) g.DrawEllipse(soft, r);
            using (var tube = new Pen(Contrast.Mix(c, Color.White, 0.45f), 1.6f * line)) g.DrawEllipse(tube, r);
        }

        // ------------------------------------------------------------------ Mitte

        public static void HubFace(Graphics g, DockDesign d, RectangleF r, float line, bool filled)
        {
            float k = line * 1.5f;
            switch (d)
            {
                case DockDesign.Win1: Ring(g, r, 0.5f * line, Color.Black, line); Ring(g, r, 3 * line, Color.White, 2 * line); return;
                case DockDesign.VistaBasic:
                    if (!filled) using (var body = new LinearGradientBrush(Designs.Grow(r, 1), C(0x5E93CC), C(0x2A5688), 90f)) g.FillEllipse(body, r);
                    Ring(g, r, 0.5f * line, C(0x1F3F63), line); Ring(g, r, 1.6f * line, A(0xFFFFFF, 120), line);
                    return;
                case DockDesign.Win8: case DockDesign.Phone7: case DockDesign.Phone8: return; // reine Fläche
                case DockDesign.Win10: Ring(g, r, 0.5f * line, C(0x4A4A4D), line); return;
                case DockDesign.System7: Ring(g, r, 0.5f * k, Color.Black, k); Bevel(g, r, 1.8f * k, Color.White, C(0x8888BB), 1.4f * k); return;
                case DockDesign.Rhapsody: Ring(g, r, 0.5f * k, C(0x1C2540), k); Bevel(g, r, 2 * k, C(0x9FB1DC), C(0x27365F), 1.6f * k); return;
                case DockDesign.BrushedMetal:
                    if (!filled) using (var body = new LinearGradientBrush(Designs.Grow(r, 1), C(0xF7F8F9), C(0xB4B8BD), 90f)) g.FillEllipse(body, r);
                    Ring(g, r, 0.5f * line, C(0x6A6E74), line); Ring(g, r, 1.6f * line, A(0xFFFFFF, 200), line);
                    return;
                case DockDesign.OS2: Bevel(g, r, 0.6f * k, C(0x7FD0D0), C(0x002C2C), 1.4f * k); return;
                default: Neon(g, r, C(0x3DF0FF), line, 4); return;
            }
        }

        private static void Ring(Graphics g, RectangleF r, float inset, Color c, float width) { using (var pen = new Pen(c, width)) g.DrawEllipse(pen, Designs.Grow(r, -inset)); }
        private static void Bevel(Graphics g, RectangleF r, float inset, Color light, Color dark, float width)
        {
            RectangleF e = Designs.Grow(r, -inset);
            using (var pen = new Pen(light, width)) g.DrawArc(pen, e, 135, 180);
            using (var pen = new Pen(dark, width)) g.DrawArc(pen, e, 315, 180);
        }
    }
}
