using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace GirAncora
{
    /// <summary>
    /// Dritte Runde: Linux und Unix, weitere Klassiker, Materialien und Fantasie. Gezeichnet wird auf einer Scheibe von -100 bis 100.
    /// Alles selbst gezeichnet, ohne Bilder oder Logos der Hersteller.
    /// </summary>
    internal static class MoreLooks
    {
        internal static Color C(int rgb) { return Palette.Rgb(rgb); }
        internal static Color A(int rgb, int alpha) { return Color.FromArgb(alpha, Palette.Rgb(rgb)); }
        public static bool Is(DockDesign d) { return d >= DockDesign.WinMe && d <= DockDesign.Carnival; }

        /// <summary>Heutige Oberflächen und Materialien klingen weich, der Rest wie ein alter Rechner.</summary>
        public static bool IsNew(DockDesign d)
        {
            switch (d)
            {
                case DockDesign.Gnome: case DockDesign.Plasma: case DockDesign.Cosmic: case DockDesign.Unity: case DockDesign.Cinnamon: case DockDesign.Mate: case DockDesign.Lxde: case DockDesign.Wood: case DockDesign.Leather: case DockDesign.Paper:
                case DockDesign.Brass: case DockDesign.Steampunk: case DockDesign.Clockwork: case DockDesign.Compass: case DockDesign.Vinyl: case DockDesign.SciFi: case DockDesign.NeonSign: case DockDesign.Carnival: return true;
                default: return false;
            }
        }

        public static readonly DockDesign[] Linux = { DockDesign.Gnome, DockDesign.Plasma, DockDesign.Cosmic, DockDesign.Unity, DockDesign.Cinnamon, DockDesign.Mate, DockDesign.Lxde, DockDesign.Gnome2, DockDesign.Kde3, DockDesign.Enlightenment, DockDesign.Cde, DockDesign.OpenWindows, DockDesign.Irix };
        public static readonly DockDesign[] Classics = { DockDesign.RiscOs, DockDesign.Gem, DockDesign.Palm, DockDesign.Symbian, DockDesign.WebOs, DockDesign.SkinPlayer };
        public static readonly DockDesign[] Fantasy = { DockDesign.Wood, DockDesign.Leather, DockDesign.Paper, DockDesign.Brass, DockDesign.Steampunk, DockDesign.Clockwork, DockDesign.Compass, DockDesign.Vinyl, DockDesign.SciFi, DockDesign.NeonSign, DockDesign.Arcade, DockDesign.Tube, DockDesign.PixelArt, DockDesign.Carnival };

        /// <summary>Fläche, Akzent, Mitte, Akzent der Mitte und der passende Stil für gezeichnete Symbole.</summary>
        private static (int Back, int Accent, int Hub, int HubAccent, SystemIconStyle Icons) Of(DockDesign d)
        {
            switch (d)
            {
                case DockDesign.WinMe: return (0xD4D0C8, 0x0A246A, 0x3A6EA5, 0xE6F0FA, SystemIconStyle.Windows2000);
                case DockDesign.WinBob: return (0xE8C890, 0x8A3A1A, 0xB4482A, 0xFFE8B0, SystemIconStyle.WindowsXp);
                case DockDesign.WinPlus: return (0x1C3A4E, 0xF0B848, 0x7A2E1C, 0xFFD890, SystemIconStyle.Windows95);
                case DockDesign.Gnome: return (0x242424, 0x78AEED, 0x3A3A3A, 0x78AEED, SystemIconStyle.Windows11);
                case DockDesign.Plasma: return (0xEFF0F1, 0x1F7AB0, 0xFCFCFC, 0x1F7AB0, SystemIconStyle.Windows11);
                case DockDesign.Cosmic: return (0x1B1B1B, 0x63D0DF, 0x2E2E2E, 0x63D0DF, SystemIconStyle.Windows11);
                case DockDesign.Unity: return (0x3B1B33, 0xF58A5F, 0x2C1026, 0xF58A5F, SystemIconStyle.Windows7);
                case DockDesign.Cinnamon: return (0x2F343F, 0x9FCB74, 0x3E4552, 0x9FCB74, SystemIconStyle.Windows11);
                case DockDesign.Mate: return (0xEDECEB, 0x4E7A25, 0x46701F, 0xF4FBEA, SystemIconStyle.Windows2000);
                case DockDesign.Lxde: return (0xE4E6E8, 0x2C5C94, 0xF6F7F8, 0x2C5C94, SystemIconStyle.Windows2000);
                case DockDesign.Gnome2: return (0xEDE6DC, 0x8A4B10, 0xD8C8B0, 0x7A3E08, SystemIconStyle.Windows2000);
                case DockDesign.Kde3: return (0xDDE7F3, 0x25518F, 0x2F66AE, 0xE6F2FF, SystemIconStyle.WindowsXp);
                case DockDesign.Enlightenment: return (0x2A2A2A, 0x5CB8FF, 0x161616, 0x5CB8FF, SystemIconStyle.Neon);
                case DockDesign.Cde: return (0xAEB2C3, 0x5E2A50, 0x4A6A7E, 0xF0E4C8, SystemIconStyle.Platinum);
                case DockDesign.OpenWindows: return (0xCCCCCC, 0x3E3E8E, 0xE4E4E4, 0x3E3E8E, SystemIconStyle.System7);
                case DockDesign.Irix: return (0xB4B4A8, 0x4A2A6A, 0x6A7E9A, 0xF4F0D8, SystemIconStyle.BeOS);
                case DockDesign.RiscOs: return (0xDDDDDD, 0x004A99, 0xEEEEBB, 0x4A4A00, SystemIconStyle.Windows95);
                case DockDesign.Gem: return (0xFFFFFF, 0x006000, 0xFFFFFF, 0x006000, SystemIconStyle.Windows1);
                case DockDesign.Palm: return (0xC6D2B0, 0x28321C, 0x28321C, 0xD8E4C0, SystemIconStyle.Windows1);
                case DockDesign.Symbian: return (0x16335C, 0x9CC8FF, 0x2C5E9E, 0xE0F0FF, SystemIconStyle.WindowsXp);
                case DockDesign.WebOs: return (0x26282C, 0xA8B8CC, 0x101114, 0xE8EEF6, SystemIconStyle.Aqua);
                case DockDesign.SkinPlayer: return (0x2B2B40, 0x3CE83C, 0x0A0A12, 0x3CE83C, SystemIconStyle.Windows95);
                case DockDesign.Wood: return (0x6A3E1E, 0xF4CE94, 0x3E2210, 0xF4CE94, SystemIconStyle.Aqua);
                case DockDesign.Leather: return (0x5A2C1C, 0xF0C890, 0x3A1A10, 0xF0C890, SystemIconStyle.Brass);
                case DockDesign.Paper: return (0xF6F0E0, 0x2A4C8C, 0xFBF8EE, 0x2A4C8C, SystemIconStyle.Sketch);
                case DockDesign.Brass: return (0xD0A850, 0x3E2806, 0xE6C878, 0x3E2806, SystemIconStyle.Brass);
                case DockDesign.Steampunk: return (0x3A281C, 0xE8B45C, 0x6E4018, 0xFFE0A0, SystemIconStyle.Brass);
                case DockDesign.Clockwork: return (0xF2EFE6, 0x6A4A10, 0xE4D4A8, 0x4A3208, SystemIconStyle.Brass);
                case DockDesign.Compass: return (0x14304A, 0xF0CE80, 0xF4ECD4, 0x8A1C1C, SystemIconStyle.Brass);
                case DockDesign.Vinyl: return (0x121212, 0xE8C060, 0xB8281E, 0xFFF0D0, SystemIconStyle.Aqua);
                case DockDesign.SciFi: return (0x07131E, 0x46E0FF, 0x0C2A3C, 0x8CF0FF, SystemIconStyle.Neon);
                case DockDesign.NeonSign: return (0x1C1620, 0xFF7AB8, 0x221A28, 0x7AE8FF, SystemIconStyle.Neon);
                case DockDesign.Arcade: return (0x12103A, 0xFFE04A, 0xC81E3C, 0xFFF0A0, SystemIconStyle.Windows3);
                case DockDesign.Tube: return (0x06140A, 0x4CFF7C, 0x0A2412, 0x4CFF7C, SystemIconStyle.Phosphor);
                case DockDesign.PixelArt: return (0x5CA8E8, 0x102040, 0x2E7424, 0xFFFFFF, SystemIconStyle.Windows3);
                default: return (0xFFFFFF, 0xC8102E, 0xC8102E, 0xFFFFFF, SystemIconStyle.WindowsXp); // Karneval
            }
        }

        public static Palette Dock(DockDesign d) { var c = Of(d); return Xp.Make(C(c.Back), C(c.Accent)); }
        public static Palette Hub(DockDesign d) { var c = Of(d); return Xp.Make(C(c.Hub), C(c.HubAccent)); }
        public static SystemIconStyle Icons(DockDesign d) { return Of(d).Icons; }

        // ------------------------------------------------------------------ einmal zeichnen, oft zeigen

        private static readonly Dictionary<(DockDesign, bool), Bitmap> Ready = new Dictionary<(DockDesign, bool), Bitmap>();
        private static readonly Dictionary<(DockDesign, bool), int> Wanted = new Dictionary<(DockDesign, bool), int>();

        /// <summary>Maserung und Zahnräder sind teuer: das fertige Bild bleibt liegen und wird beim Auf- und Zugehen nur gestreckt.</summary>
        internal static void Cached(Graphics g, DockDesign d, bool hub, RectangleF r, float line, Action<Graphics, float> draw)
        {
            const int edge = 14; // Platz für Leuchten außerhalb der Scheibe
            void On(Graphics f, RectangleF at) { GraphicsState state = f.Save(); f.TranslateTransform(at.X + at.Width / 2, at.Y + at.Height / 2); f.ScaleTransform(at.Width / 200, at.Height / 200); draw(f, line * 200 / Math.Max(1, at.Width)); f.Restore(state); }
            if (r.Width < 170 && !hub || r.Width < 40) { On(g, r); return; }
            var key = (d, hub); int size = (int)Math.Round(r.Width);
            bool steady = Wanted.TryGetValue(key, out int last) && last == size;
            Wanted[key] = size;
            Ready.TryGetValue(key, out Bitmap image);
            if (image == null || steady && image.Width != size + 2 * edge)
            {
                if (image == null && Ready.Count >= 6) { foreach (Bitmap old in Ready.Values) old.Dispose(); Ready.Clear(); }
                image?.Dispose();
                Ready[key] = image = new Bitmap(size + 2 * edge, size + 2 * edge, PixelFormat.Format32bppPArgb);
                using (Graphics f = Graphics.FromImage(image)) { f.SmoothingMode = SmoothingMode.AntiAlias; On(f, new RectangleF(edge, edge, size, size)); }
            }
            float k = r.Width / (image.Width - 2 * edge), ky = r.Height / (image.Height - 2 * edge);
            g.DrawImage(image, r.X - edge * k, r.Y - edge * ky, image.Width * k, image.Height * ky);
        }

        public static void Surface(Graphics g, DockDesign d, RectangleF r, float line) { Cached(g, d, false, r, line, (f, px) => Face(f, d, px)); }
        public static void HubFace(Graphics g, DockDesign d, RectangleF r, float line, bool filled) { Cached(g, d, true, r, line, (f, px) => Middle(f, d, px, filled)); }

        // ------------------------------------------------------------------ Fläche

        private static void Face(Graphics g, DockDesign d, float px)
        {
            float k = px * 1.6f;
            switch (d)
            {
                case DockDesign.WinMe: // wie 2000, dazu ein blauer Himmelsstreifen
                    Inside(g, () => Fade(g, -100, -64, A(0x3A6EA5, 200), A(0x3A6EA5, 0)));
                    Bevel(g, 0.5f * k, C(0xD4D0C8), C(0x404040), k); Bevel(g, 1.5f * k, Color.White, C(0x808080), k); return;
                case DockDesign.WinBob: // Wohnzimmer: Tapete, Holzleiste, Dielen
                    Inside(g, () =>
                    {
                        using (var paper = new SolidBrush(A(0xD8A860, 90))) for (int x = -96; x < 100; x += 16) g.FillRectangle(paper, x, -100, 6, 150);
                        using (var floor = new SolidBrush(C(0xC08A4C))) g.FillRectangle(floor, -100, 52, 200, 50);
                        using (var rail = new SolidBrush(C(0x8A5426))) g.FillRectangle(rail, -100, 48, 200, 5);
                        using (var gap = new Pen(A(0x6A3A14, 150), px)) for (int i = -10; i <= 10; i++) g.DrawLine(gap, i * 9, 53, i * 15, 100);
                    });
                    Ring(g, 2.5f, C(0x7A4218), 5); Ring(g, 5.4f, A(0xFFF0C8, 160), k); return;
                case DockDesign.WinPlus: // Themenpaket: nächtlicher Sternenhimmel mit warmem Rahmen
                    Inside(g, () => { Fade(g, -100, 100, A(0x0A1826, 200), A(0x3E6A7E, 120)); Dots(g, 60, 96, 1.6f, A(0xFFF4D0, 170)); });
                    Ring(g, 3, C(0x7A2E1C), 6); Ring(g, 0.6f, C(0xF0B848), 1.2f); Ring(g, 6.4f, C(0xF0B848), 0.9f); return;
                case DockDesign.Gnome: Ring(g, 0.5f * px, A(0xFFFFFF, 26), px); return;
                case DockDesign.Plasma:
                    Inside(g, () => Fade(g, -100, 40, A(0xFFFFFF, 170), A(0xFFFFFF, 0)));
                    Ring(g, 0.5f * px, C(0xBCC0C4), px); using (var arc = new Pen(C(0x3DAEE9), 2.6f)) g.DrawArc(arc, -98, -98, 196, 196, 55, 70); return;
                case DockDesign.Cosmic: // sanfter Verlauf und zwei Planetenbahnen
                    Inside(g, () => { Glow(g, -40, 70, 130, A(0x3E6C78, 110)); Glow(g, 70, -60, 100, A(0x7A4A2E, 90)); using (var way = new Pen(A(0xFFFFFF, 20), px)) { g.DrawEllipse(way, -128, -46, 256, 96); g.DrawEllipse(way, -80, -112, 180, 210); } });
                    Ring(g, 0.5f * px, A(0xFFFFFF, 44), px); return;
                case DockDesign.Unity: // Aubergine mit Dämmerung nach Orange
                    Inside(g, () => { Fade(g, -20, 100, A(0xB8481E, 0), A(0xB8481E, 105)); Glow(g, -30, -70, 120, A(0x8A3A6A, 120)); });
                    Ring(g, 0.5f * px, A(0xFFFFFF, 60), px); return;
                case DockDesign.Cinnamon: Inside(g, () => Fade(g, -100, 100, A(0xFFFFFF, 22), A(0x000000, 40))); Ring(g, 0.5f * px, C(0x1C1F26), px); Ring(g, 1.6f * px, A(0x9FCB74, 90), px); return;
                case DockDesign.Mate: Inside(g, () => Fade(g, -100, -40, A(0xFFFFFF, 200), A(0xFFFFFF, 0))); Ring(g, 0.5f * k, C(0x8E8C88), k); Ring(g, 4, A(0x6E9A3E, 170), 2.4f); return;
                case DockDesign.Lxde: Inside(g, () => Fade(g, -100, 100, A(0xFFFFFF, 190), A(0x9AA6B4, 110))); Ring(g, 0.5f * k, C(0x7C8794), k); return;
                case DockDesign.Gnome2: // Erdtöne, weiche Wellen
                    Inside(g, () =>
                    {
                        for (int i = 0; i < 4; i++) using (var wave = new GraphicsPath()) { wave.AddBezier(-110, 34 + i * 16, -40, 6 + i * 16, 30, 72 + i * 13, 110, 22 + i * 17); wave.AddLine(110, 110, -110, 110); wave.CloseFigure(); using (var b = new SolidBrush(A(0xB06A28, 26))) g.FillPath(b, wave); }
                    });
                    Bevel(g, 0.5f * k, Color.White, C(0x8E7C62), k); Ring(g, 4, A(0xC07028, 130), 1.4f); return;
                case DockDesign.Kde3: // helles Blau, glänzende Leiste, feine Linien
                    Inside(g, () => { using (var pen = new Pen(A(0x6E94C4, 40), px)) for (float y = -100; y < 100; y += 3 * px) g.DrawLine(pen, -100, y, 100, y); Fade(g, -100, -30, A(0xFFFFFF, 220), A(0xFFFFFF, 20)); });
                    Ring(g, 2, C(0x3E74B8), 4); Bevel(g, 4.4f, A(0xFFFFFF, 220), A(0x1E4478, 160), k); return;
                case DockDesign.Enlightenment: // gebürstetes Dunkel mit leuchtender Kante unten
                    Inside(g, () => { using (var pen = new Pen(A(0xFFFFFF, 10), px)) for (float x = -100; x < 100; x += 2.4f * px) g.DrawLine(pen, x, -100, x, 100); Fade(g, -100, -20, A(0xFFFFFF, 46), A(0xFFFFFF, 0)); Glow(g, 0, 118, 110, A(0x2C8CE0, 120)); });
                    Bevel(g, 0.5f * k, C(0x5A5A5A), Color.Black, k); return;
                case DockDesign.Cde: // kräftige Kanten in Blaugrau
                    Bevel(g, 1.1f, C(0xE2E4EC), C(0x5C5F6E), 2.2f); Bevel(g, 6.6f, C(0x5C5F6E), C(0xE2E4EC), 1.4f);
                    using (var gap = new Pen(C(0x5C5F6E), 1)) using (var shine = new Pen(C(0xE2E4EC), 1)) foreach (int a in new[] { 45, 135, 225, 315 }) { Ray(g, gap, a, 93, 100); Ray(g, shine, a + 1, 93, 100); } return;
                case DockDesign.OpenWindows: // feines Pünktchenmuster und runde Knopfkante
                    Inside(g, () => { using (var dots = new SolidBrush(A(0x000000, 26))) for (float y = -98; y < 100; y += 4) for (float x = -98 + (y % 8 == 0 ? 2 : 0); x < 100; x += 4) g.FillRectangle(dots, x, y, 1, 1); });
                    Bevel(g, 0.8f, Color.White, C(0x6A6A6A), 1.6f); return;
                case DockDesign.Irix: // warmes Grau, gesprenkelt wie Granit
                    Inside(g, () => { Grain(g, 900, 1.5f, 34); Fade(g, -100, 0, A(0xFFFFFF, 90), A(0xFFFFFF, 0)); });
                    Bevel(g, 1, C(0xF0F0E4), C(0x5A5A50), 2); Bevel(g, 3.4f, C(0xD4D4C8), C(0x84847A), 1.2f); return;
                case DockDesign.RiscOs: // gesprenkelte Symbolleiste
                    Inside(g, () => Grain(g, 1300, 1.2f, 22)); Bevel(g, 0.8f, Color.White, C(0x777777), 1.6f); Ring(g, 5, A(0xBBBBBB, 220), 1); return;
                case DockDesign.Gem: // Schwarz auf Weiß, Raster in der Titelleiste
                    Inside(g, () => { using (var dots = new SolidBrush(A(0x008000, 150))) for (float y = -98; y < -60; y += 3) for (float x = -99 + ((int)(y / 3) % 2 == 0 ? 1.5f : 0); x < 100; x += 3) g.FillRectangle(dots, x, y, 1.2f, 1.2f); using (var rule = new Pen(Color.Black, 1)) g.DrawLine(rule, -100, -60, 100, -60); });
                    Ring(g, 0.6f, Color.Black, 1.2f); Ring(g, 3, Color.Black, 0.7f); return;
                case DockDesign.Palm: // Flüssigkristall: Punktraster und dunkler Rahmen
                    Inside(g, () => { using (var grid = new Pen(A(0x5A6A44, 26), px)) for (float at = -100; at < 100; at += 3.2f) { g.DrawLine(grid, at, -100, at, 100); g.DrawLine(grid, -100, at, 100, at); } Fade(g, -100, -70, A(0x28321C, 60), A(0x28321C, 0)); });
                    Ring(g, 2, C(0x4A5048), 4); Ring(g, 4.4f, C(0x28321C), 0.9f); return;
                case DockDesign.Symbian: Inside(g, () => { Fade(g, -100, -12, A(0x8CC0FF, 130), A(0x5A96E0, 40)); Glow(g, 40, 90, 110, A(0x3A8CE0, 130)); }); Ring(g, 0.8f, C(0x0A1C38), 1.6f); Ring(g, 2.2f, A(0xFFFFFF, 90), px); return;
                case DockDesign.WebOs: // schwarze Kiesel und Lichtwelle am unteren Rand
                    Inside(g, () => { Fade(g, -100, 20, A(0xFFFFFF, 34), A(0xFFFFFF, 0)); for (int i = 0; i < 5; i++) using (var wave = new Pen(A(0xC8D8EC, 40 - i * 6), 1.2f)) g.DrawArc(wave, -150 + i * 8, 34 + i * 7, 300, 160, 200, 140); });
                    Ring(g, 0.6f * px, C(0x4A4E56), px); return;
                case DockDesign.SkinPlayer: // Metallrahmen, Rillen und Pegelanzeige
                    Inside(g, () =>
                    {
                        Fade(g, -100, 100, A(0x6A6A90, 120), A(0x14141F, 160));
                        for (int i = 0; i < 19; i++) for (int h = 0; h < 3 + (int)(Rnd(i * 3) * 9); h++) using (var b = new SolidBrush(A(h > 8 ? 0xE83C2C : h > 5 ? 0xE8C83C : 0x3CE83C, 105))) g.FillRectangle(b, -57 + i * 6, 92 - h * 3.2f, 4.6f, 2.2f);
                    });
                    Bevel(g, 1.4f, C(0x9A9AC0), C(0x101018), 2.8f); Bevel(g, 4.6f, C(0x101018), C(0x6A6A90), 1.2f); return;
                case DockDesign.Wood: Inside(g, () => Planks(g)); Bevel(g, 1.4f, A(0xE0A060, 230), C(0x2A1406), 2.8f); Ring(g, 3.6f, A(0x1C0C02, 150), 1); return;
                case DockDesign.Leather: // genarbt, mit umlaufender Naht
                    Inside(g, () => { Grain(g, 2200, 2.4f, 26); Glow(g, -20, -40, 130, A(0xC87A4C, 90)); Shade(g, 70); });
                    Ring(g, 0.9f, C(0x2E120A), 1.8f);
                    using (var groove = new Pen(A(0x200A04, 150), 2.6f)) g.DrawEllipse(groove, -91.5f, -91.5f, 183, 183);
                    using (var thread = new Pen(C(0xE8C48C), 1.5f) { DashPattern = new[] { 3f, 1.8f }, DashCap = DashCap.Round }) g.DrawEllipse(thread, -91.5f, -91.5f, 183, 183); return;
                case DockDesign.Paper: // Karopapier mit rotem Rand
                    Inside(g, () => { using (var grid = new Pen(A(0x5A8CC8, 60), px)) for (int at = -96; at < 100; at += 8) { g.DrawLine(grid, at, -100, at, 100); g.DrawLine(grid, -100, at, 100, at); } using (var margin = new Pen(A(0xD0483C, 130), 1)) g.DrawLine(margin, -74, -100, -74, 100); Glow(g, 60, 70, 90, A(0xC8A868, 45)); });
                    Scribble(g, 98, C(0x4A5468), 1.1f, 1); Scribble(g, 97.4f, A(0x4A5468, 130), 0.8f, 5); return;
                case DockDesign.Brass: Metal(g, 0x8A6420, 0xFFF0B8); Bevel(g, 1.6f, C(0xFFF4CC), C(0x6A4A10), 3.2f); Bevel(g, 6, C(0x7A5618), C(0xFFECB0), 1.2f); Rivets(g, 12, 91.5f, 2.2f); return;
                case DockDesign.Steampunk: // Zahnräder hinter dunklem Blech, vernieteter Messingrand
                    Inside(g, () => { Gear(g, -48, 42, 46, 16, A(0xB47A34, 120), 20); Gear(g, 38, -46, 38, 13, A(0x8E5A2A, 140), 4); Gear(g, 58, 46, 26, 10, A(0xC89A4C, 105), 11); Gear(g, -62, -46, 24, 9, A(0x9A6A3A, 110), 0); Shade(g, 90); });
                    Ring(g, 4.5f, C(0xA87430), 9); Bevel(g, 0.8f, C(0xF4D08C), C(0x4A2C0C), 1.6f); Bevel(g, 8.6f, C(0x4A2C0C), C(0xE8BC70), 1.4f); Rivets(g, 16, 95.4f, 2); return;
                case DockDesign.Clockwork: // Zifferblatt mit Minutenstrichen
                    Inside(g, () => Glow(g, 0, 0, 100, A(0xFFFFFF, 160)));
                    Ring(g, 2.5f, C(0xC09A48), 5); Bevel(g, 0.6f, C(0xFFF2C8), C(0x6A4A10), 1.2f); Ring(g, 5.4f, C(0x6A4A10), 0.8f);
                    for (int i = 0; i < 60; i++) using (var pen = new Pen(C(0x3A3226), i % 5 == 0 ? 1.8f : 0.7f)) Ray(g, pen, i * 6, i % 5 == 0 ? 85 : 89, 93); return;
                case DockDesign.Compass: // Windrose, Gradring aus Messing
                    Inside(g, () => { for (int i = 0; i < 16; i++) { double a = i * Math.PI / 8; float o = i % 4 == 0 ? 82 : i % 2 == 0 ? 62 : 46; foreach (int side in new[] { -1, 1 }) using (var b = new SolidBrush(A(side < 0 ? 0xD8B868 : 0x5C7894, i % 4 == 0 ? 120 : 80))) g.FillPolygon(b, new[] { new PointF(0, 0), At(a, o), At(a + side * Math.PI / 16, o * 0.34f) }); } });
                    Ring(g, 4.5f, C(0xB08A3C), 9); Bevel(g, 0.7f, C(0xFFECB0), C(0x5A3E0C), 1.4f); Ring(g, 9, C(0x4A3208), 0.9f);
                    for (int i = 0; i < 72; i++) using (var pen = new Pen(C(0x3A2604), i % 9 == 0 ? 1.6f : 0.6f)) Ray(g, pen, i * 5, i % 9 == 0 ? 91.5f : 94, 98); return;
                case DockDesign.Vinyl: // Rillen und zwei Lichtkegel
                    for (float q = 97; q > 42; q -= 1.6f) using (var pen = new Pen(A(0xFFFFFF, (int)(q * 7) % 5 == 0 ? 26 : 11), 0.6f)) g.DrawEllipse(pen, -q, -q, q * 2, q * 2);
                    Inside(g, () => { foreach (float a in new[] { 25f, 205f }) for (int i = 0; i < 9; i++) using (var b = new SolidBrush(A(0xFFFFFF, 7))) g.FillPie(b, -100, -100, 200, 200, a + i * 2, 38 - i * 4); });
                    Ring(g, 0.6f, C(0x3A3A3A), 1.2f); return;
                case DockDesign.SciFi: // Leitstand: Segmente, Skala, Sechsecke
                    Inside(g, () => { using (var hex = new Pen(A(0x46E0FF, 24), px)) for (int y = -9; y <= 9; y++) for (int x = -8; x <= 8; x++) g.DrawPolygon(hex, Six(x * 13.9f + (y % 2 == 0 ? 0 : 6.95f), y * 12, 8)); Glow(g, 0, 0, 90, A(0x1A6A8C, 90)); });
                    for (int i = 0; i < 6; i++) using (var pen = new Pen(A(i == 1 ? 0xFFA63C : 0x46E0FF, 220), 3)) g.DrawArc(pen, -97, -97, 194, 194, i * 60 + 4, i % 2 == 0 ? 52 : 34);
                    for (int i = 0; i < 90; i++) using (var pen = new Pen(A(0x46E0FF, 120), 0.6f)) Ray(g, pen, i * 4, i % 5 == 0 ? 87 : 90, 93); return;
                case DockDesign.NeonSign: // Backstein mit Leuchtröhren
                    Inside(g, () => { for (int y = 0; y < 23; y++) for (int x = -1; x < 12; x++) { float bx = -100 + x * 19 + (y % 2) * 9.5f, by = -100 + y * 9; using (var b = new SolidBrush(A(Rnd(y * 31 + x) > 0.5f ? 0x4A2C34 : 0x3C242C, 150))) g.FillRectangle(b, bx + 0.6f, by + 0.6f, 17.8f, 7.8f); } Glow(g, 0, -90, 110, A(0xFF4A9C, 70)); Glow(g, 0, 90, 110, A(0x3CC8FF, 60)); Shade(g, 80); });
                    Tube(g, 97, 0xFF4A9C, 188, 164); Tube(g, 97, 0x3CD8FF, 8, 164); return;
                case DockDesign.Arcade: // Spielfeld aus Punkten, Rahmen aus Blöcken
                    Inside(g, () => { using (var b = new SolidBrush(A(0xFFE04A, 90))) for (int y = -88; y < 90; y += 11) for (int x = -88; x < 90; x += 11) g.FillRectangle(b, x, y, 2, 2); });
                    for (int i = 0; i < 40; i++) using (var pen = new Pen(C(new[] { 0xE83C4C, 0xFFE04A, 0x3CD85C, 0x3C9CFF }[i % 4]), 5)) g.DrawArc(pen, -97, -97, 194, 194, i * 9 + 0.8f, 7.4f); return;
                case DockDesign.Tube: // Röhrenmonitor: Zeilen, Wölbung, Gehäuse
                    Inside(g, () => { Glow(g, 0, -10, 100, A(0x1C6A34, 150)); using (var row = new Pen(A(0x000000, 90), 1)) for (float y = -100; y < 100; y += 2.4f) g.DrawLine(row, -100, y, 100, y); Shade(g, 120); });
                    Ring(g, 2.5f, C(0x4A483E), 5); Bevel(g, 0.7f, C(0x9A978A), C(0x1A1914), 1.4f); return;
                case DockDesign.PixelArt: // Himmel, Wolken und Wiese aus Klötzchen
                {
                    SmoothingMode smooth = g.SmoothingMode;
                    Inside(g, () =>
                    {
                        g.SmoothingMode = SmoothingMode.None;
                        void Block(int rgb, int x, int y, int w, int h) { using (var b = new SolidBrush(C(rgb))) g.FillRectangle(b, x * 5, y * 5, w * 5, h * 5); }
                        Block(0xF4FAFF, -14, -12, 6, 2); Block(0xF4FAFF, -13, -13, 3, 1); Block(0xF4FAFF, 5, -9, 8, 2); Block(0xF4FAFF, 7, -10, 4, 1); Block(0xF4FAFF, -3, -16, 5, 1);
                        for (int x = -20; x < 20; x++) { int top = 11 + (int)(Rnd(x / 3 + 90) * 3); Block(0x5CC83C, x, top, 1, 1); Block(0x9A6434, x, top + 1, 1, 9); if (Rnd(x * 7 + 3) > 0.6f) Block(0x7A4C24, x, top + 2 + (int)(Rnd(x) * 4), 1, 1); }
                    });
                    g.SmoothingMode = smooth; Ring(g, 1.5f, C(0x102040), 3); return;
                }
                default: // Karneval: rot-weiße Streifen am Rand, Konfetti
                    Inside(g, () => { int[] c = { 0xC8102E, 0xF4B41E, 0x2A8C4C, 0x2A6EC8, 0xE85CA0 }; for (int i = 0; i < 90; i++) { GraphicsState state = g.Save(); g.TranslateTransform(Rnd(i * 5) * 190 - 95, Rnd(i * 5 + 1) * 190 - 95); g.RotateTransform(Rnd(i * 5 + 2) * 180); using (var b = new SolidBrush(A(c[i % 5], 120))) if (i % 3 == 0) g.FillEllipse(b, -1.8f, -1.8f, 3.6f, 3.6f); else g.FillRectangle(b, -2.6f, -0.9f, 5.2f, 1.8f); g.Restore(state); } });
                    for (int i = 0; i < 32; i++) using (var pen = new Pen(i % 2 == 0 ? C(0xC8102E) : Color.White, 7)) g.DrawArc(pen, -96.5f, -96.5f, 193, 193, i * 11.25f, 11.4f);
                    Ring(g, 0.4f, C(0x8A0A1E), 0.8f); Ring(g, 7, C(0x8A0A1E), 0.8f); return;
            }
        }

        // ------------------------------------------------------------------ Mitte

        private static void Middle(Graphics g, DockDesign d, float px, bool filled)
        {
            float k = px * 1.5f;
            void Body(int top, int low) { if (!filled) using (var b = new LinearGradientBrush(new RectangleF(-101, -101, 202, 202), C(top), C(low), 90f)) g.FillEllipse(b, -100, -100, 200, 200); }
            switch (d)
            {
                case DockDesign.WinMe: Body(0x5C94C8, 0x24548A); Bevel(g, 0.5f * k, C(0x808080), Color.White, k); return;
                case DockDesign.WinBob: Body(0xC85A34, 0x8E3018); Ring(g, 3, C(0xE8B860), 6); Ring(g, 6.4f, C(0x5A2410), 1.4f); return;
                case DockDesign.WinPlus: Ring(g, 3, C(0xF0B848), 5); Ring(g, 8, A(0xF0B848, 120), 1.4f); return;
                case DockDesign.Gnome: case DockDesign.Cosmic: Ring(g, 0.5f * px, A(0xFFFFFF, 40), px); return;
                case DockDesign.Plasma: Ring(g, 0.8f * px, C(0x3DAEE9), 1.6f * px); return;
                case DockDesign.Unity: Ring(g, 2, C(0xE95420), 4); return;
                case DockDesign.Cinnamon: Ring(g, 0.8f * px, C(0x8AB860), 1.6f * px); return;
                case DockDesign.Mate: Body(0x5A8630, 0x3E641A); Ring(g, 0.5f * k, C(0x35541A), k); Ring(g, 4, A(0xFFFFFF, 110), k); return;
                case DockDesign.Lxde: Body(0xFFFFFF, 0xD0D6DC); Ring(g, 0.5f * k, C(0x7C8794), k); return;
                case DockDesign.Gnome2: Body(0xEADCC8, 0xC4B090); Bevel(g, 0.5f * k, Color.White, C(0x7A6A50), k); return;
                case DockDesign.Kde3: Body(0x3E7CC8, 0x1E4C8C); Ring(g, 1, C(0x16386A), 2); Ring(g, 4, A(0xFFFFFF, 130), 2); return;
                case DockDesign.Enlightenment: Ring(g, 3, C(0x5A5A5A), 2); Ring(g, 6, A(0x5CB8FF, 200), 2); return;
                case DockDesign.Cde: Bevel(g, 2.5f, C(0x9CB8C8), C(0x1E323E), 5); return;
                case DockDesign.OpenWindows: Bevel(g, 2, Color.White, C(0x5A5A5A), 4); return;
                case DockDesign.Irix: Body(0x7E94B0, 0x506480); Bevel(g, 2.4f, C(0xB8CCE4), C(0x283448), 4.8f); return;
                case DockDesign.RiscOs: Bevel(g, 2.4f, Color.White, C(0x8A8A5A), 4.8f); return;
                case DockDesign.Gem: Ring(g, 1.6f, Color.Black, 3.2f); Ring(g, 8, Color.Black, 1.6f); return;
                case DockDesign.Palm: Ring(g, 4, C(0x8A966E), 3); return;
                case DockDesign.Symbian: Body(0x4A86CC, 0x1E4A84); Ring(g, 1.4f, C(0x0A1C38), 2.8f); Ring(g, 5, A(0xFFFFFF, 120), 1.6f); return;
                case DockDesign.WebOs: Body(0x2A2D32, 0x08090B); Ring(g, 2, C(0x6E7682), 2.4f); return;
                case DockDesign.SkinPlayer: Bevel(g, 3, C(0x101018), C(0x9A9AC0), 6); return;
                case DockDesign.Wood: Ring(g, 3, C(0x8A5426), 6); Bevel(g, 0.8f, C(0xE0A060), C(0x1C0C02), 1.6f); return;
                case DockDesign.Leather: Ring(g, 1.6f, C(0x1E0C06), 3.2f); using (var thread = new Pen(C(0xE8C48C), 3) { DashPattern = new[] { 3f, 1.8f }, DashCap = DashCap.Round }) g.DrawEllipse(thread, -89, -89, 178, 178); return;
                case DockDesign.Paper: Scribble(g, 96, C(0x2A4C8C), 2.6f, 2); return;
                case DockDesign.Brass: Body(0xF8E4A4, 0xC49C48); Bevel(g, 2.4f, C(0xFFF8DC), C(0x6A4A10), 4.8f); return;
                case DockDesign.Steampunk: Body(0x8A5424, 0x4E2C0E); Ring(g, 4, C(0xC89448), 8); Bevel(g, 1, C(0xFFE4A8), C(0x3A2008), 2); return;
                case DockDesign.Clockwork: Ring(g, 4, C(0xC09A48), 8); Bevel(g, 1, C(0xFFF2C8), C(0x5A3E0C), 2); return;
                case DockDesign.Compass: Ring(g, 4, C(0xB08A3C), 8); Bevel(g, 1, C(0xFFECB0), C(0x5A3E0C), 2); return;
                case DockDesign.Vinyl: Ring(g, 6, A(0xFFF0D0, 170), 1.8f); Ring(g, 11, A(0xFFF0D0, 90), 1.4f); return;
                case DockDesign.SciFi: Tube(g, 96, 0x46E0FF, 0, 360); return;
                case DockDesign.NeonSign: Tube(g, 94, 0x3CD8FF, 0, 360); return;
                case DockDesign.Arcade: Body(0xE83C54, 0xA01028); Ring(g, 4, C(0xFFE04A), 5); return;
                case DockDesign.Tube: Ring(g, 3, A(0x4CFF7C, 200), 3); return;
                case DockDesign.PixelArt: Ring(g, 4, C(0x102040), 8); return;
                default: Ring(g, 5, Color.White, 5); Ring(g, 1, C(0x8A0A1E), 2); return;
            }
        }

        // ------------------------------------------------------------------ Werkzeug

        internal static float Rnd(int seed) { ulong x = (ulong)(seed + 1000) * 0x9E3779B97F4A7C15UL; x = (x ^ (x >> 30)) * 0xBF58476D1CE4E5B9UL; x ^= x >> 31; return (x >> 40) / (float)(1 << 24); }
        internal static void Inside(Graphics g, Action draw) { Designs.InEllipse(g, new RectangleF(-100, -100, 200, 200), draw); }
        internal static void Ring(Graphics g, float inset, Color c, float width) { float q = 100 - inset; using (var pen = new Pen(c, width)) g.DrawEllipse(pen, -q, -q, q * 2, q * 2); }
        internal static void Bevel(Graphics g, float inset, Color light, Color dark, float width)
        {
            float q = 100 - inset;
            using (var pen = new Pen(light, width)) g.DrawArc(pen, -q, -q, q * 2, q * 2, 135, 180);
            using (var pen = new Pen(dark, width)) g.DrawArc(pen, -q, -q, q * 2, q * 2, 315, 180);
        }
        internal static PointF At(double angle, float far) { return new PointF((float)Math.Sin(angle) * far, -(float)Math.Cos(angle) * far); }
        internal static void Ray(Graphics g, Pen pen, double degrees, float from, float to) { double a = degrees * Math.PI / 180; g.DrawLine(pen, At(a, from), At(a, to)); }
        internal static PointF[] Six(float x, float y, float r) { var p = new PointF[6]; for (int i = 0; i < 6; i++) { PointF a = At(i * Math.PI / 3, r); p[i] = new PointF(x + a.X, y + a.Y); } return p; }

        /// <summary>Senkrechter Verlauf zwischen zwei Höhen.</summary>
        internal static void Fade(Graphics g, float top, float low, Color from, Color to) { using (var b = new LinearGradientBrush(new RectangleF(-101, top - 0.5f, 202, low - top + 1), from, to, 90f)) g.FillRectangle(b, -101, top, 202, low - top); }

        internal static void Glow(Graphics g, float x, float y, float r, Color c)
        {
            using (var path = new GraphicsPath()) { path.AddEllipse(x - r, y - r, r * 2, r * 2); using (var b = new PathGradientBrush(path) { CenterColor = c, SurroundColors = new[] { Color.FromArgb(0, c) } }) g.FillPath(b, path); }
        }

        /// <summary>Zum Rand hin dunkler.</summary>
        internal static void Shade(Graphics g, int alpha)
        {
            using (var path = new GraphicsPath()) { path.AddEllipse(-101, -101, 202, 202); using (var b = new PathGradientBrush(path) { CenterColor = Color.FromArgb(0, 0, 0, 0), SurroundColors = new[] { Color.FromArgb(alpha, 0, 0, 0) }, FocusScales = new PointF(0.55f, 0.55f) }) g.FillPath(b, path); }
        }

        internal static void Dots(Graphics g, int count, float far, float size, Color c)
        {
            using (var b = new SolidBrush(c)) for (int i = 0; i < count; i++) { PointF p = At(Rnd(i * 3) * Math.PI * 2, (float)Math.Sqrt(Rnd(i * 3 + 1)) * far); float s = size * (0.4f + Rnd(i * 3 + 2)); g.FillEllipse(b, p.X - s / 2, p.Y - s / 2, s, s); }
        }

        /// <summary>Helle und dunkle Sprenkel: Stein, Leder, Papier.</summary>
        internal static void Grain(Graphics g, int count, float size, int alpha)
        {
            using (var light = new SolidBrush(Color.FromArgb(alpha, Color.White))) using (var dark = new SolidBrush(Color.FromArgb(alpha, Color.Black)))
                for (int i = 0; i < count; i++) { float s = size * (0.5f + Rnd(i * 4 + 2)); g.FillEllipse(i % 2 == 0 ? light : dark, Rnd(i * 4) * 200 - 100, Rnd(i * 4 + 1) * 200 - 100, s, s * 0.8f); }
        }

        internal static void Planks(Graphics g)
        {
            for (int plank = 0; plank < 5; plank++)
            {
                float top = -100 + plank * 40; int tone = (int)(Rnd(plank * 77) * 40) - 16;
                using (var b = new SolidBrush(tone > 0 ? Color.FromArgb(tone, 0xFF, 0xD0, 0x90) : Color.FromArgb(-tone * 2, Color.Black))) g.FillRectangle(b, -100, top, 200, 40);
                for (int i = 0; i < 13; i++)
                {
                    float y = top + 2 + i * 3, wave = Rnd(plank * 50 + i) * 5 - 2.5f;
                    using (var pen = new Pen(Color.FromArgb(18 + (int)(Rnd(plank * 90 + i) * 42), 0x24, 0x0E, 0x02), 0.5f + Rnd(plank * 13 + i))) g.DrawBezier(pen, -100, y, -40, y + wave, 30, y - wave, 100, y + wave * 0.6f);
                }
                using (var gap = new Pen(Color.FromArgb(170, 0x1C, 0x0A, 0x02), 0.9f)) g.DrawLine(gap, -100, top, 100, top);
                using (var shine = new Pen(Color.FromArgb(50, 0xFF, 0xD8, 0xA0), 0.7f)) g.DrawLine(shine, -100, top + 1, 100, top + 1);
            }
            Glow(g, -30, -50, 120, Color.FromArgb(46, 0xFF, 0xD8, 0xA0)); Shade(g, 60);
        }

        /// <summary>Poliertes Metall mit umlaufendem Glanz.</summary>
        internal static void Metal(Graphics g, int dark, int light)
        {
            Inside(g, () => { for (int i = 0; i < 120; i++) { double w = Math.Cos(i * Math.PI / 30 + 0.6); using (var b = new SolidBrush(w > 0 ? A(light, (int)(w * 88)) : A(dark, (int)(-w * 70)))) g.FillPie(b, -102, -102, 204, 204, i * 3, 3.2f); } for (float q = 98; q > 4; q -= 2) using (var pen = new Pen(A(dark, 14), 0.5f)) g.DrawEllipse(pen, -q, -q, q * 2, q * 2); });
        }

        internal static void Rivets(Graphics g, int count, float far, float size)
        {
            for (int i = 0; i < count; i++)
            {
                PointF p = At(i * 2 * Math.PI / count, far);
                using (var b = new SolidBrush(C(0x5A3A10))) g.FillEllipse(b, p.X - size, p.Y - size + 0.4f, size * 2, size * 2);
                using (var b = new SolidBrush(C(0xE8C070))) g.FillEllipse(b, p.X - size * 0.85f, p.Y - size * 0.85f, size * 1.7f, size * 1.7f);
                using (var b = new SolidBrush(A(0xFFFFFF, 190))) g.FillEllipse(b, p.X - size * 0.5f, p.Y - size * 0.55f, size * 0.6f, size * 0.6f);
            }
        }

        internal static void Gear(Graphics g, float x, float y, float r, int teeth, Color c, float turn)
        {
            using (var path = new GraphicsPath { FillMode = FillMode.Alternate })
            {
                var p = new List<PointF>();
                for (int i = 0; i < teeth; i++)
                    foreach ((float at, float far) in new[] { (0f, 0.84f), (0.22f, 0.84f), (0.32f, 1f), (0.68f, 1f), (0.78f, 0.84f) }) { PointF q = At((i + at) * 2 * Math.PI / teeth + turn * Math.PI / 180, r * far); p.Add(new PointF(x + q.X, y + q.Y)); }
                path.AddPolygon(p.ToArray());
                for (int i = 0; i < 5; i++) { PointF q = At(i * 2 * Math.PI / 5 + turn * Math.PI / 180, r * 0.48f); path.AddEllipse(x + q.X - r * 0.17f, y + q.Y - r * 0.17f, r * 0.34f, r * 0.34f); }
                path.AddEllipse(x - r * 0.13f, y - r * 0.13f, r * 0.26f, r * 0.26f);
                using (var b = new SolidBrush(c)) g.FillPath(b, path);
                using (var pen = new Pen(Color.FromArgb(c.A, 0x1A, 0x0E, 0x04), 0.8f)) g.DrawPath(pen, path);
            }
        }

        /// <summary>Leuchtröhre mit Schein.</summary>
        internal static void Tube(Graphics g, float r, int rgb, float from, float sweep)
        {
            foreach ((float w, int a) in new[] { (13f, 22), (9f, 34), (5.5f, 70) }) using (var soft = new Pen(A(rgb, a), w) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawArc(soft, -r, -r, r * 2, r * 2, from, sweep);
            using (var core = new Pen(Contrast.Mix(C(rgb), Color.White, 0.5f), 2) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawArc(core, -r, -r, r * 2, r * 2, from, sweep);
        }

        /// <summary>Kreis wie mit der Hand gezogen.</summary>
        internal static void Scribble(Graphics g, float r, Color c, float width, int seed)
        {
            var p = new List<PointF>();
            for (int i = 0; i <= 72; i++) { double a = i * Math.PI / 36; p.Add(At(a, r + (float)(Math.Sin(a * 3 + seed) * 0.7 + Math.Sin(a * 7 + seed * 2) * 0.4))); }
            using (var pen = new Pen(c, width) { LineJoin = LineJoin.Round }) g.DrawCurve(pen, p.ToArray());
        }
    }
}
