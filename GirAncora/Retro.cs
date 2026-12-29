using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace GirAncora
{
    /// <summary>
    /// Designs im Stil alter Oberflächen, nur für das Dock; die Dialoge bleiben modern.
    /// Alles selbst gezeichnet, ohne Bilder oder Logos der Hersteller.
    /// </summary>
    internal static class Retro
    {
        private static Color C(int rgb) { return Palette.Rgb(rgb); }

        public static Palette Dock(DockDesign d)
        {
            if (Looks.Is(d)) return Looks.Dock(d);
            if (MoreLooks.Is(d)) return MoreLooks.Dock(d);
            if (Scenes.Is(d)) return Scenes.Dock(d);
            switch (d)
            {
                case DockDesign.Win31: return Xp.Make(C(0xFFFFFF), C(0x000080));
                case DockDesign.Win95: return Xp.Make(C(0xC0C0C0), C(0x000080));
                case DockDesign.Win2000: return Xp.Make(C(0xD4D0C8), C(0x0A246A));
                case DockDesign.MediaCenter: return Xp.Make(C(0x0A2F6B), C(0x8FD0FF));
                case DockDesign.Platinum: return Xp.Make(C(0xDDDDDD), C(0x4A4AA8));
                case DockDesign.BeOS: return Xp.Make(C(0xD8D8D8), C(0x336698));
                case DockDesign.NextStep: return Xp.Make(C(0x555555), C(0xD0D0D0));
                default: return Xp.Make(C(0x0055AA), C(0xFF8800)); // Amiga
            }
        }

        public static Palette Hub(DockDesign d)
        {
            if (Looks.Is(d)) return Looks.Hub(d);
            if (MoreLooks.Is(d)) return MoreLooks.Hub(d);
            if (Scenes.Is(d)) return Scenes.Hub(d);
            switch (d)
            {
                case DockDesign.Win31: return Xp.Make(C(0x000080), C(0xFFFFFF));
                case DockDesign.Win95: return Xp.Make(C(0xC0C0C0), C(0x000080));
                case DockDesign.Win2000: return Xp.Make(C(0x0A246A), C(0xA6CAF0));
                case DockDesign.MediaCenter: return Xp.Make(C(0x14509E), C(0xB6E2FF));
                case DockDesign.Platinum: return Xp.Make(C(0xCCCCCC), C(0x4A4AA8));
                case DockDesign.BeOS: return Xp.Make(C(0xFFCB00), C(0x1F4E79));
                case DockDesign.NextStep: return Xp.Make(C(0x000000), C(0xFFFFFF));
                default: return Xp.Make(C(0xFF8800), C(0x0055AA));
            }
        }

        // ------------------------------------------------------------------ Fläche

        public static void Surface(Graphics g, DockDesign d, RectangleF r, Palette p, float line)
        {
            if (Looks.Is(d)) { Looks.Surface(g, d, r, line); return; }
            if (MoreLooks.Is(d)) { MoreLooks.Surface(g, d, r, line); return; }
            if (Scenes.Is(d)) { Scenes.Surface(g, d, r, line); return; }
            if (d != DockDesign.Win31 && d != DockDesign.MediaCenter) line *= 1.8f; // auf heutigen Bildschirmen wäre ein Pixel Kante kaum zu sehen
            switch (d)
            {
                case DockDesign.Win31: // Fensterrahmen: schwarz, graues Band, schwarz, innen weiß
                    Ring(g, r, 4.5f * line, C(0xC0C0C0), 8 * line);
                    Ring(g, r, 0.5f * line, Color.Black, line);
                    Ring(g, r, 9 * line, Color.Black, line);
                    // die kurzen Striche, an denen sich Fensterecken greifen ließen
                    using (var pen = new Pen(Color.Black, line))
                        for (int i = 0; i < 8; i++)
                        {
                            double a = Math.PI / 8 + i * Math.PI / 4;
                            float cx = r.X + r.Width / 2, cy = r.Y + r.Height / 2, o = r.Width / 2 - line, n = r.Width / 2 - 9 * line, x = (float)Math.Cos(a), y = (float)Math.Sin(a);
                            g.DrawLine(pen, cx + x * n, cy + y * n, cx + x * o, cy + y * o);
                        }
                    return;
                case DockDesign.Win95:
                    Bevel(g, r, 0.5f * line, C(0xDFDFDF), Color.Black, line);
                    Bevel(g, r, 1.5f * line, Color.White, C(0x808080), line);
                    return;
                case DockDesign.Win2000: // wärmer und mit weicherer Kante
                    Bevel(g, r, 0.5f * line, C(0xD4D0C8), C(0x404040), line);
                    Bevel(g, r, 1.5f * line, Color.White, C(0x808080), line);
                    Bevel(g, r, 5 * line, C(0xA8A49C), Color.White, line); // feine Rille wie um Symbolleisten
                    return;
                case DockDesign.MediaCenter:
                    Designs.InEllipse(g, r, () =>
                    {
                        Light(g, new RectangleF(r.X - r.Width * 0.1f, r.Y - r.Height * 0.42f, r.Width * 1.2f, r.Height * 0.95f), Color.FromArgb(150, 0x5A, 0xB4, 0xF5));
                        Light(g, new RectangleF(r.X + r.Width * 0.1f, r.Y + r.Height * 0.62f, r.Width * 1.1f, r.Height * 0.7f), Color.FromArgb(95, 0x2C, 0x86, 0xD8));
                        // ein breiter, sehr weicher Lichtbogen
                        for (int i = 6; i >= 1; i--) using (var soft = new Pen(Color.FromArgb(7, Color.White), line * i * 7)) g.DrawArc(soft, r.X - r.Width * 0.5f, r.Y + r.Height * 0.30f, r.Width * 1.6f, r.Height * 1.1f, 200, 130);
                    });
                    Ring(g, r, 0.5f * line, C(0x051B40), line);
                    Ring(g, r, 1.5f * line, Color.FromArgb(120, 0xA8, 0xDC, 0xFF), line);
                    return;
                case DockDesign.Platinum:
                    // Rillen der Titelleiste oben und unten, dazwischen glatt
                    Designs.InEllipse(g, r, () =>
                    {
                        using (var dark = new Pen(C(0xA6A6A6), line)) using (var light = new Pen(Color.White, line))
                            for (float y = 0; y < r.Height * 0.17f; y += 3 * line)
                                foreach (float at in new[] { r.Y + y, r.Bottom - y - 2 * line }) { g.DrawLine(light, r.X, at, r.Right, at); g.DrawLine(dark, r.X, at + line, r.Right, at + line); }
                    });
                    Ring(g, r, 0.5f * line, C(0x262626), line);
                    Bevel(g, r, 1.5f * line, Color.White, C(0x9C9C9C), line);
                    return;
                case DockDesign.BeOS: // mehrere dünne Kanten, außen eine Spur des gelben Reiters
                    Ring(g, r, 3 * line, C(0xE8E8E8), 5 * line);
                    using (var tab = new Pen(C(0xFFCB00), 5 * line)) g.DrawArc(tab, Designs.Grow(r, -3 * line), 205, 62);
                    Ring(g, r, 0.5f * line, C(0x606060), line);
                    Bevel(g, r, 1.5f * line, Color.White, C(0xA0A0A0), line);
                    Bevel(g, r, 6 * line, C(0x989898), Color.White, line);
                    return;
                case DockDesign.NextStep:
                    Bevel(g, r, line, C(0xAAAAAA), Color.Black, 2 * line);
                    Bevel(g, r, 3 * line, C(0x7A7A7A), C(0x2E2E2E), line);
                    return;
                default: // Amiga: flach, nur vier Farben, doppelter weißer Rahmen
                    Ring(g, r, 1.5f * line, Color.White, 3 * line);
                    Ring(g, r, 7 * line, Color.White, line);
                    using (var orange = new Pen(C(0xFF8800), 3 * line)) g.DrawArc(orange, Designs.Grow(r, -1.5f * line), 45, 90);
                    return;
            }
        }

        // ------------------------------------------------------------------ Mitte

        public static void HubFace(Graphics g, DockDesign d, RectangleF r, float line, bool filled)
        {
            if (Looks.Is(d)) { Looks.HubFace(g, d, r, line, filled); return; }
            if (MoreLooks.Is(d)) { MoreLooks.HubFace(g, d, r, line, filled); return; }
            if (Scenes.Is(d)) { Scenes.HubFace(g, d, r, line, filled); return; }
            if (d != DockDesign.Win31 && d != DockDesign.MediaCenter) line *= 1.6f;
            switch (d)
            {
                case DockDesign.Win31:
                    Ring(g, r, 0.5f * line, Color.Black, line);
                    Ring(g, r, 2.5f * line, C(0xC0C0C0), 3 * line);
                    Ring(g, r, 4.5f * line, Color.Black, line);
                    return;
                case DockDesign.Win95: // wie die Starttaste
                    Bevel(g, r, 0.5f * line, Color.White, Color.Black, line);
                    Bevel(g, r, 1.5f * line, C(0xDFDFDF), C(0x808080), line);
                    return;
                case DockDesign.Win2000: // Verlauf der Titelleiste; hell genug nur bis dorthin, wo weiße Schrift lesbar bleibt
                    if (!filled) using (var bar = new LinearGradientBrush(Designs.Grow(r, 1), C(0x0A246A), C(0x3A6EA5), 0f)) g.FillEllipse(bar, r);
                    Bevel(g, r, 0.5f * line, C(0x808080), Color.White, line);
                    return;
                case DockDesign.MediaCenter:
                    if (!filled) Designs.InEllipse(g, r, () => Light(g, new RectangleF(r.X - r.Width * 0.1f, r.Y + r.Height * 0.45f, r.Width * 1.2f, r.Height * 0.9f), Color.FromArgb(120, 0x5F, 0xBE, 0xFF)));
                    for (int i = 4; i >= 1; i--) using (var soft = new Pen(Color.FromArgb(24, 0x9C, 0xDC, 0xFF), line * i * 2.4f)) g.DrawEllipse(soft, r);
                    Ring(g, r, 0, C(0xBFE6FF), 1.4f * line);
                    return;
                case DockDesign.Platinum:
                    Ring(g, r, 0.5f * line, C(0x262626), line);
                    Bevel(g, r, 1.5f * line, Color.White, C(0x8C8C8C), 1.5f * line);
                    return;
                case DockDesign.BeOS:
                    Ring(g, r, 0.5f * line, C(0x7A6200), line);
                    Bevel(g, r, 1.5f * line, C(0xFFF0A0), C(0xC99A00), line);
                    return;
                case DockDesign.NextStep:
                    Bevel(g, r, line, C(0x9A9A9A), C(0x2A2A2A), 2 * line);
                    return;
                default:
                    Ring(g, r, 1.5f * line, Color.White, 3 * line);
                    Ring(g, r, 3.5f * line, Color.Black, line);
                    return;
            }
        }

        // ------------------------------------------------------------------ Werkzeug

        private static void Ring(Graphics g, RectangleF r, float inset, Color c, float width) { using (var pen = new Pen(c, width)) g.DrawEllipse(pen, Designs.Grow(r, -inset)); }

        /// <summary>Kante mit Licht von oben links, wie bei allen Oberflächen der Neunziger.</summary>
        private static void Bevel(Graphics g, RectangleF r, float inset, Color light, Color dark, float width)
        {
            RectangleF e = Designs.Grow(r, -inset);
            using (var pen = new Pen(light, width)) g.DrawArc(pen, e, 135, 180);
            using (var pen = new Pen(dark, width)) g.DrawArc(pen, e, 315, 180);
        }

        private static void Light(Graphics g, RectangleF r, Color c)
        {
            using (var path = new GraphicsPath())
            {
                path.AddEllipse(r);
                using (var brush = new PathGradientBrush(path) { CenterColor = c, SurroundColors = new[] { Color.FromArgb(0, c) } }) g.FillPath(brush, path);
            }
        }
    }
}
