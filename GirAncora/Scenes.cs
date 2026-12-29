using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using static GirAncora.MoreLooks;

namespace GirAncora
{
    /// <summary>
    /// Vierte Runde: runde Dinge, Orte bei Nacht, Geräte, Materialien, Stile, Natur und Feste. Gezeichnet auf einer Scheibe von -100 bis 100,
    /// alles selbst und vereinfacht, ohne Bilder, Logos oder Wappen.
    /// </summary>
    internal static class Scenes
    {
        public static bool Is(DockDesign d) { return d >= DockDesign.Rotary && d <= DockDesign.Pride; }

        public static readonly DockDesign[] Places = { DockDesign.Cologne, DockDesign.Hamburg, DockDesign.Berlin, DockDesign.Munich, DockDesign.Frankfurt, DockDesign.London, DockDesign.Paris, DockDesign.NewYork, DockDesign.Tokyo, DockDesign.Sydney, DockDesign.NorthSea, DockDesign.Alps, DockDesign.Aurora, DockDesign.Underwater, DockDesign.Sakura, DockDesign.Autumn, DockDesign.Winter, DockDesign.Lavender };
        public static readonly DockDesign[] Things = { DockDesign.Rotary, DockDesign.Lens, DockDesign.Speedo, DockDesign.Vault, DockDesign.Radar, DockDesign.Coffee, DockDesign.Roulette, DockDesign.Rim, DockDesign.Darts, DockDesign.Disco, DockDesign.Football, DockDesign.Pizza, DockDesign.Calculator, DockDesign.Cassette, DockDesign.TubeRadio, DockDesign.Nixie, DockDesign.Circuit, DockDesign.EPaper, DockDesign.StarChart };
        public static readonly DockDesign[] Arts = { DockDesign.Marble, DockDesign.StainedGlass, DockDesign.Porcelain, DockDesign.Carbon, DockDesign.Denim, DockDesign.Cork, DockDesign.Chalkboard, DockDesign.Seventies, DockDesign.Blueprint, DockDesign.ArtDeco, DockDesign.Comic, DockDesign.Mosaic, DockDesign.Watercolor, DockDesign.CrossStitch, DockDesign.Graffiti };
        public static readonly DockDesign[] Feasts = { DockDesign.EasterEgg, DockDesign.Pride, DockDesign.Pumpkin, DockDesign.Bauble, DockDesign.NewYear };
        public static readonly DockDesign[] Systems = { DockDesign.DosText, DockDesign.Teletext, DockDesign.PocketPc };

        /// <summary>Fläche, Akzent, Mitte, Akzent der Mitte, Stil der Symbole und Grundfarbe der Fenster.</summary>
        private static (int Back, int Accent, int Hub, int HubAccent, SystemIconStyle Icons, int Window) Of(DockDesign d)
        {
            const SystemIconStyle tile = SystemIconStyle.Windows11, xp = SystemIconStyle.WindowsXp, aqua = SystemIconStyle.Aqua, glass = SystemIconStyle.LiquidGlass;
            switch (d)
            {
                case DockDesign.Rotary: return (0x1A1A1C, 0xF0E6C8, 0xEFE6CC, 0x7A1E14, aqua, 0xF4EEDC);
                case DockDesign.Lens: return (0x14161C, 0x9CC8FF, 0x0A0C14, 0xB48CFF, aqua, 0x1C1E24);
                case DockDesign.Speedo: return (0x141414, 0xFF8A3C, 0x242424, 0xFF8A3C, SystemIconStyle.Neon, 0x1A1A1A);
                case DockDesign.Vault: return (0x8E959C, 0x1E2A34, 0x5E666E, 0xFFFFFF, SystemIconStyle.Windows2000, 0xDDE1E4);
                case DockDesign.Radar: return (0x04160C, 0x54FF8C, 0x08281A, 0x54FF8C, SystemIconStyle.Phosphor, 0x06180E);
                case DockDesign.Coffee: return (0xC89058, 0x3A1C08, 0xF2DCBC, 0x5A2E10, xp, 0xF8EEE0);
                case DockDesign.Roulette: return (0x5A1410, 0xF0CC78, 0x7A4A1C, 0xFFE6A8, SystemIconStyle.Brass, 0x3E1410);
                case DockDesign.Rim: return (0x24262A, 0xD8DEE4, 0xAEB4BC, 0x1A1C20, aqua, 0x26282C);
                case DockDesign.Aurora: return (0x081428, 0x6CF0B0, 0x0E2A3C, 0x8CFFC8, glass, 0x0C1A2E);
                case DockDesign.Underwater: return (0x0A4A6C, 0x9CE8FF, 0x0C5E84, 0xC8F4FF, glass, 0x0C3A54);
                case DockDesign.Cologne: return (0x101A38, 0xFFC86C, 0x1C2A54, 0xFFD890, tile, 0x141E3C);
                case DockDesign.Hamburg: return (0x0E2238, 0xFFC46C, 0x17344E, 0xFFD890, tile, 0x10243A);
                case DockDesign.Berlin: return (0x181636, 0xFFB870, 0x262250, 0xFFD090, tile, 0x1A1838);
                case DockDesign.Munich: return (0x162444, 0xFFD07C, 0x22386A, 0xFFE0A0, tile, 0x182646);
                case DockDesign.Frankfurt: return (0x14182C, 0xFFD48C, 0x222A48, 0xFFE0A8, tile, 0x161A30);
                case DockDesign.London: return (0x1A1C30, 0xFFC470, 0x2A2E4C, 0xFFD898, tile, 0x1C1E34);
                case DockDesign.Paris: return (0x1C1838, 0xFFCC70, 0x2E2858, 0xFFDC98, tile, 0x1E1A3A);
                case DockDesign.NewYork: return (0x12142C, 0xFFD070, 0x20244C, 0xFFE0A0, tile, 0x141630);
                case DockDesign.Tokyo: return (0x1A1030, 0xFF8CC0, 0x2C1A50, 0xFFB0D8, tile, 0x1C1234);
                case DockDesign.Sydney: return (0x10243E, 0xFFD48C, 0x1C3A60, 0xFFE4B0, tile, 0x122640);
                case DockDesign.NorthSea: return (0x24486A, 0xFFE08C, 0xB8281E, 0xFFFFFF, tile, 0xE8F0F6);
                case DockDesign.Alps: return (0x54487C, 0xFFD0B4, 0x3C3464, 0xFFD8C0, tile, 0x3E3660);
                case DockDesign.DosText: return (0x0000AA, 0xFFFF55, 0x00AAAA, 0x000000, SystemIconStyle.Windows3, 0x0000AA);
                case DockDesign.WinNT4: return (0xC0C0C0, 0x000080, 0x003C5C, 0xFFFFFF, SystemIconStyle.Windows95, 0xC0C0C0);
                case DockDesign.Android: return (0xFEF7FF, 0x6750A4, 0xE8DEF8, 0x4F378B, tile, 0xFEF7FF);
                case DockDesign.ChromeOs: return (0xF1F3F4, 0x1A66C8, 0xFFFFFF, 0x1A66C8, tile, 0xFFFFFF);
                case DockDesign.Teletext: return (0x000000, 0xFFFF00, 0x0000C8, 0xFFFF00, SystemIconStyle.Windows3, 0x000000);
                case DockDesign.PocketPc: return (0xD8E4F0, 0x0A3C8C, 0x1C5CB0, 0xFFFFFF, SystemIconStyle.Windows2000, 0xEAF0F6);
                case DockDesign.Calculator: return (0xB4BEA0, 0x202818, 0x3C4048, 0xE0E8C8, SystemIconStyle.Windows1, 0xC4CCB4);
                case DockDesign.Cassette: return (0x2C2E34, 0xF0843C, 0xE8E2D0, 0xB4401C, SystemIconStyle.Windows95, 0x34363C);
                case DockDesign.TubeRadio: return (0x5C3418, 0xFFD890, 0xF0C878, 0x4A2408, SystemIconStyle.Brass, 0x4A2A14);
                case DockDesign.Nixie: return (0x18120E, 0xFF9440, 0x2A1C12, 0xFFA85C, SystemIconStyle.Neon, 0x1C1610);
                case DockDesign.Circuit: return (0x0C4A2C, 0xE8CC6C, 0x101814, 0xE8CC6C, SystemIconStyle.Windows3, 0x0E3A24);
                case DockDesign.EPaper: return (0xE8E6E0, 0x202020, 0xF4F2EC, 0x202020, SystemIconStyle.Windows1, 0xF0EEE8);
                case DockDesign.StarChart: return (0x0E1C3C, 0xF0DCA0, 0x1A2E5C, 0xF0DCA0, SystemIconStyle.Brass, 0x10203E);
                case DockDesign.Marble: return (0xF2F0EC, 0x7A5C1C, 0xE0DCD4, 0x6A4E14, aqua, 0xF6F4F0);
                case DockDesign.StainedGlass: return (0x1C2C5C, 0xFFD860, 0x8C1C2C, 0xFFE490, aqua, 0x1A2850);
                case DockDesign.Porcelain: return (0xFAFBFC, 0x1C4C9C, 0xFFFFFF, 0x1C4C9C, SystemIconStyle.Sketch, 0xF8FAFC);
                case DockDesign.Carbon: return (0x1C1C1E, 0xFF5048, 0x2A2A2C, 0xFF6058, tile, 0x1E1E20);
                case DockDesign.Denim: return (0x34527C, 0xF0B45C, 0x2A4468, 0xF4C47C, SystemIconStyle.Brass, 0x2C466C);
                case DockDesign.Cork: return (0xC89860, 0x8A1C14, 0xFFF4A8, 0x7A2A10, xp, 0xF4E8D4);
                case DockDesign.Chalkboard: return (0x24483C, 0xFFF0A0, 0x1C3A30, 0xFFFFFF, SystemIconStyle.Chalk, 0x24443A);
                case DockDesign.Pizza: return (0xF0C050, 0x8C1C10, 0xC83820, 0xFFF0C0, xp, 0xFBF2DC);
                case DockDesign.Seventies: return (0xE88C30, 0x4A1E08, 0x7A3414, 0xFFD890, xp, 0xF8E4C0);
                case DockDesign.Blueprint: return (0x1C4C94, 0xFFFFFF, 0x163E7C, 0xFFFFFF, SystemIconStyle.Chalk, 0x1A468A);
                case DockDesign.ArtDeco: return (0x121418, 0xE4BC60, 0x1E2026, 0xF0CC78, SystemIconStyle.Brass, 0x16181C);
                case DockDesign.Comic: return (0xFFE24A, 0xC81414, 0xC01414, 0xFFFFFF, SystemIconStyle.Windows3, 0xFFF6C8);
                case DockDesign.Mosaic: return (0xD8CCB4, 0x1C4C74, 0x2A6A94, 0xFFF0C8, aqua, 0xF2EADA);
                case DockDesign.Watercolor: return (0xFBFAF6, 0x2A5C8C, 0xFFFFFF, 0x2A5C8C, SystemIconStyle.Sketch, 0xFCFAF6);
                case DockDesign.CrossStitch: return (0xF2ECDC, 0xA81C28, 0xA81C28, 0xFFFFFF, SystemIconStyle.Sketch, 0xF6F2E6);
                case DockDesign.Graffiti: return (0x8E8A84, 0x18181C, 0x18181C, 0xFFE83C, xp, 0xE4E2DE);
                case DockDesign.Sakura: return (0xFBE4EC, 0xA82C5C, 0xF4B8CC, 0x7A1C40, aqua, 0xFEF2F6);
                case DockDesign.Autumn: return (0x6A3414, 0xFFC45C, 0x8E3E14, 0xFFDC94, xp, 0x54290F);
                case DockDesign.Winter: return (0xDCECF8, 0x1C5C94, 0xFFFFFF, 0x1C5C94, glass, 0xF0F8FE);
                case DockDesign.Lavender: return (0xB49CD8, 0x3C1C6C, 0x5C3C94, 0xF4E8FF, aqua, 0xF4EEFC);
                case DockDesign.Darts: return (0x1A1A1A, 0xF4E8C8, 0xC81E1E, 0xFFFFFF, xp, 0x1E1E1E);
                case DockDesign.Disco: return (0x2A1840, 0xFFB0F0, 0x40245C, 0xFFD0FF, SystemIconStyle.Neon, 0x241438);
                case DockDesign.Football: return (0xF8F8F8, 0x1C6A2C, 0x1C1C1C, 0xFFFFFF, xp, 0xF4F8F4);
                case DockDesign.Bauble: return (0x9C1420, 0xFFE08C, 0xC8202E, 0xFFECB0, SystemIconStyle.Brass, 0x7C101A);
                case DockDesign.Pumpkin: return (0xE07414, 0x2A1204, 0x2A1408, 0xFFC040, xp, 0x2C1810);
                case DockDesign.EasterEgg: return (0xFDE8A8, 0x8C3C7C, 0xC8E8B4, 0x3C6C2C, aqua, 0xFFFAE8);
                case DockDesign.NewYear: return (0x0C0E24, 0xFFD870, 0x1C1E44, 0xFFE8A0, SystemIconStyle.Neon, 0x101228);
                default: return (0x3A2A5C, 0xFFFFFF, 0xFFFFFF, 0x7A2A8C, tile, 0xFCF8FE); // Pride
            }
        }

        public static Palette Dock(DockDesign d) { var c = Of(d); return Xp.Make(C(c.Back), C(c.Accent)); }
        public static Palette Hub(DockDesign d) { var c = Of(d); return Xp.Make(C(c.Hub), C(c.HubAccent)); }
        public static SystemIconStyle Icons(DockDesign d) { return Of(d).Icons; }

        /// <summary>Fenster: Grundfarbe, Akzent und Titelleiste aus der Mitte des Docks.</summary>
        public static (SkinKind Kind, int Back, int Accent, int From, int To, TitleArt Art) Window(DockDesign d)
        {
            var c = Of(d);
            SkinKind kind = d == DockDesign.WinNT4 ? SkinKind.Bevel : d == DockDesign.DosText || d == DockDesign.Teletext || d == DockDesign.Blueprint || d == DockDesign.Chalkboard || d == DockDesign.Android || d == DockDesign.ChromeOs || d == DockDesign.Circuit ? SkinKind.Flat : d == DockDesign.EPaper || d == DockDesign.Calculator || d == DockDesign.Comic || d == DockDesign.Porcelain ? SkinKind.Mono : SkinKind.Soft;
            if (d == DockDesign.Android || d == DockDesign.ChromeOs) kind = SkinKind.Soft;
            int accent = d == DockDesign.Pride ? 0x7A2A8C : d == DockDesign.NorthSea ? 0x24486A : Contrast.Ratio(C(c.Accent), C(c.Window)) >= 3 ? c.Accent : Contrast.Ratio(C(c.HubAccent), C(c.Window)) >= 3 ? c.HubAccent : c.Back;
            int from = d == DockDesign.WinNT4 ? 0x000080 : d == DockDesign.Pride ? 0x7A2A8C : c.Hub;
            return (kind, c.Window, accent, from, d == DockDesign.WinNT4 ? 0x000080 : d == DockDesign.Pride ? 0xC83C7C : Contrast.Mix(C(from), Color.Black, 0.18f).ToArgb() & 0xFFFFFF, TitleArt.Plain);
        }

        public static void Surface(Graphics g, DockDesign d, RectangleF r, float line) { Cached(g, d, false, r, line, (f, px) => Face(f, d, px)); }
        public static void HubFace(Graphics g, DockDesign d, RectangleF r, float line, bool filled) { Cached(g, d, true, r, line, (f, px) => Middle(f, d, px, filled)); }

        // ------------------------------------------------------------------ Fläche

        private static void Face(Graphics g, DockDesign d, float px)
        {
            switch (d)
            {
                case DockDesign.Rotary: // Bakelit mit heller Lochscheibe
                    Inside(g, () => { Glow(g, -30, -50, 120, A(0xFFFFFF, 34)); });
                    Ring(g, 28, A(0xE8E0C8, 34), 44); Ring(g, 5, A(0xFFFFFF, 26), 1); Ring(g, 51, A(0xFFFFFF, 40), 1);
                    for (int i = 0; i < 40; i++) using (var pen = new Pen(A(0xF0E6C8, i % 4 == 0 ? 190 : 90), i % 4 == 0 ? 1.4f : 0.7f)) Ray(g, pen, i * 9, 94, 98);
                    Fill(g, 0xB8BCC0, 255, P(74, 58), P(84, 66), P(70, 78), P(66, 74)); Bevel(g, 0.7f, C(0x6A6A70), Color.Black, 1.4f); return;
                case DockDesign.Lens: // Linsen, Vergütung, Blende und Skalenring
                    foreach ((float q, int a) in new[] { (84f, 60), (70f, 46), (54f, 60), (42f, 80) }) { using (var b = new SolidBrush(A(0x000000, a))) g.FillEllipse(b, -q, -q, q * 2, q * 2); Circle(g, q, A(0xFFFFFF, 40), px); }
                    Inside(g, () => { Glow(g, -34, -40, 52, A(0x9C5CFF, 110)); Glow(g, 40, 38, 46, A(0x2CC8A8, 90)); Glow(g, -42, -50, 16, A(0xFFFFFF, 170)); });
                    for (int i = 0; i < 7; i++) using (var pen = new Pen(A(0x8CA0C0, 60), px)) { double a = i * 2 * Math.PI / 7; g.DrawLine(pen, At(a, 54), At(a + 1.5, 40)); }
                    Ring(g, 7, C(0x26282E), 14); for (int i = 0; i < 90; i++) using (var pen = new Pen(A(0xFFFFFF, i % 10 == 0 ? 230 : 90), i % 10 == 0 ? 1.3f : 0.6f)) Ray(g, pen, i * 4, i % 10 == 0 ? 88 : 91, 95);
                    Ring(g, 14.4f, C(0xD84030), 0.8f); Bevel(g, 0.8f, C(0x7A7E88), Color.Black, 1.6f); return;
                case DockDesign.Speedo: // Skala unten offen, rotes Ende
                    Inside(g, () => Glow(g, 0, -20, 100, A(0x4A4A52, 120)));
                    for (int i = 0; i <= 54; i++) { double a = -135 + i * 5; bool red = i > 43; using (var pen = new Pen(C(red ? 0xFF3C2C : 0xF0F0F0), i % 6 == 0 ? 2.2f : 0.8f)) Ray(g, pen, a, i % 6 == 0 ? 86 : 90, 95); }
                    using (var arc = new Pen(C(0xFF3C2C), 2)) g.DrawArc(arc, -97, -97, 194, 194, -10, 55); Bevel(g, 0.9f, C(0xE0E4E8), C(0x4A4E54), 1.8f);
                    using (var pen = new Pen(C(0xFF6A2C), 2.6f) { EndCap = LineCap.Triangle }) Ray(g, pen, 38, 0, 84); return;
                case DockDesign.Vault: // gebürsteter Stahl, Bolzen, Speichen des Drehrads
                    Metal(g, 0x5C646C, 0xF4F8FC); Bevel(g, 2, C(0xE8EEF4), C(0x3A4048), 4); Bevel(g, 14, C(0x4A5058), C(0xE0E6EC), 1.6f);
                    for (int i = 0; i < 12; i++) { PointF p = At(i * Math.PI / 6 + 0.26, 92); Ball(g, p.X, p.Y, 4, 0xDCE2E8, 0x4A525A); }
                    for (int i = 0; i < 3; i++) using (var bar = new Pen(C(0x4E565E), 7) { StartCap = LineCap.Round, EndCap = LineCap.Round }) using (var shine = new Pen(A(0xFFFFFF, 120), 1.6f)) { g.DrawLine(bar, At(i * Math.PI / 3, 50), At(i * Math.PI / 3 + Math.PI, 50)); g.DrawLine(shine, At(i * Math.PI / 3, 50), At(i * Math.PI / 3 + Math.PI, 50)); } return;
                case DockDesign.Radar:
                    Inside(g, () => { Glow(g, 0, 0, 100, A(0x0C5C34, 150)); using (var grid = new Pen(A(0x3CFF7C, 70), px)) { foreach (float q in new[] { 25f, 50f, 75f }) g.DrawEllipse(grid, -q, -q, q * 2, q * 2); g.DrawLine(grid, -100, 0, 100, 0); g.DrawLine(grid, 0, -100, 0, 100); } foreach ((float x, float y) in new[] { (38f, -44f), (-52f, 20f), (22f, 56f), (-24f, -62f) }) { Glow(g, x, y, 7, A(0x8CFFB0, 220)); } });
                    for (int i = 0; i < 72; i++) using (var pen = new Pen(A(0x54FF8C, i % 6 == 0 ? 220 : 110), i % 6 == 0 ? 1.4f : 0.6f)) Ray(g, pen, i * 5, i % 6 == 0 ? 90 : 93, 97); Ring(g, 0.8f, C(0x1C5C38), 1.6f); return;
                case DockDesign.Coffee: // Tassenrand, Crema, Schaumherz
                    Inside(g, () => { Glow(g, 0, 0, 96, A(0xE8C08C, 170)); for (int i = 0; i < 6; i++) using (var pen = new Pen(A(0xFFF0D8, 90 - i * 10), 5)) g.DrawBezier(pen, -70 + i * 6, -10 + i * 13, -20, -44 + i * 14, 30, 40 + i * 4, 74 - i * 5, -8 + i * 12); Grain(g, 260, 1.8f, 40); });
                    Ring(g, 5, C(0xFBF8F2), 10); Ring(g, 10.4f, A(0x5A2E10, 200), 1.6f); Bevel(g, 0.6f, Color.White, C(0xB8AC9C), 1.2f); return;
                case DockDesign.Roulette:
                    for (int i = 0; i < 36; i++) using (var b = new SolidBrush(C(i == 0 ? 0x1C7A34 : i % 2 == 0 ? 0xB81C1C : 0x161616))) g.FillPie(b, -88, -88, 176, 176, i * 10 - 95, 10.2f);
                    for (int i = 0; i < 36; i++) using (var pen = new Pen(C(0xE8C468), 0.7f)) Ray(g, pen, i * 10 - 5, 46, 88);
                    using (var b = new SolidBrush(C(0x6A3A18))) g.FillEllipse(b, -47, -47, 94, 94); Circle(g, 47, C(0xE8C468), 1.6f); Circle(g, 67, A(0xE8C468, 170), 0.8f); Ring(g, 6, C(0x6A3616), 12); Ring(g, 12, C(0xE8C468), 1.6f); Bevel(g, 0.8f, C(0xC88850), C(0x2A1204), 1.6f); return;
                case DockDesign.Rim: // Reifen und Doppelspeichen
                    Ring(g, 7, C(0x101112), 14); for (int i = 0; i < 60; i++) using (var pen = new Pen(A(0xFFFFFF, 22), 1)) Ray(g, pen, i * 6, 94, 100); Ring(g, 15.5f, C(0xC8CED6), 3);
                    for (int i = 0; i < 5; i++) foreach (double off in new[] { -0.17, 0.17 }) { double a = i * 2 * Math.PI / 5; using (var arm = new Pen(C(0x9CA4AE), 9)) using (var shine = new Pen(A(0xFFFFFF, 150), 2)) { g.DrawLine(arm, At(a + off * 2.2, 26), At(a + off, 84)); g.DrawLine(shine, At(a + off * 2.2 - 0.03, 26), At(a + off - 0.03, 84)); } } return;
                case DockDesign.Aurora:
                    Inside(g, () =>
                    {
                        Fade(g, -100, 100, A(0x050C1C, 255), A(0x123A4C, 255)); Dots(g, 80, 98, 1.5f, A(0xFFFFFF, 190));
                        for (int i = 0; i < 60; i++) { float x = -100 + i * 3.4f, y = -34 + (float)Math.Sin(i * 0.19) * 22, h = 38 + 16 * Rnd(i); using (var b = new LinearGradientBrush(new RectangleF(x - 1, y - h - 1, 5, h + 2), A(0x7A4CE0, 0), A(i % 7 < 4 ? 0x4CF0A0 : 0x54D8C8, 150), 90f)) g.FillRectangle(b, x, y - h, 3.6f, h); }
                        Ridge(g, 40, 26, 7, 0x0C2436, 255, 3); Ridge(g, 62, 16, 9, 0x071824, 255, 8);
                    });
                    Ring(g, 0.5f * px, A(0xFFFFFF, 70), px); return;
                case DockDesign.Underwater:
                    Inside(g, () =>
                    {
                        Fade(g, -100, 100, A(0x2CA8CC, 255), A(0x06304C, 255)); for (int i = 0; i < 6; i++) Fill(g, 0xFFFFFF, 20, P(-50 + i * 20, -100), P(-40 + i * 20, -100), P(-90 + i * 34, 100), P(-116 + i * 34, 100));
                        for (int i = 0; i < 26; i++) { float x = Rnd(i * 3) * 180 - 90, y = Rnd(i * 3 + 1) * 180 - 90, q = 1.4f + Rnd(i * 3 + 2) * 4; using (var pen = new Pen(A(0xFFFFFF, 150), 0.8f)) g.DrawEllipse(pen, x, y, q * 2, q * 2); }
                        for (int i = 0; i < 9; i++) using (var weed = new Pen(A(0x1C8C5C, 190), 4) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawBezier(weed, -84 + i * 21, 104, -94 + i * 21, 84, -72 + i * 21, 74, -82 + i * 21, 56 + Rnd(i) * 16);
                    });
                    Ring(g, 4.5f, C(0xB08A44), 9); Bevel(g, 0.8f, C(0xF0D490), C(0x5A3E10), 1.6f); Ring(g, 9.4f, C(0x5A3E10), 1); Rivets(g, 10, 95.5f, 2.2f); return;
                case DockDesign.Cologne: case DockDesign.Hamburg: case DockDesign.Berlin: case DockDesign.Munich: case DockDesign.Frankfurt: case DockDesign.London: case DockDesign.Paris: case DockDesign.NewYork: case DockDesign.Tokyo: case DockDesign.Sydney: City(g, d); Ring(g, 0.5f * px, A(0xFFFFFF, 80), px); return;
                case DockDesign.NorthSea:
                    Inside(g, () =>
                    {
                        Fade(g, -100, 14, A(0x3A6A94, 255), A(0xF4B88C, 255)); Fill(g, 0xFFF4B0, 70, P(-44, -47), P(110, -86), P(110, -30)); using (var sea = new SolidBrush(C(0x1C4C70))) g.FillRectangle(sea, -100, 14, 200, 90);
                        for (int i = 0; i < 9; i++) using (var wave = new Pen(A(0xFFFFFF, 60), 1)) for (int k = -6; k < 6; k++) g.DrawArc(wave, k * 20 + i % 2 * 10, 18 + i * 8, 20, 6, 20, 140);
                        using (var dune = new GraphicsPath()) { dune.AddBezier(-110, 44, -70, 20, -20, 40, 30, 104); dune.AddLine(30, 104, -110, 104); dune.CloseFigure(); using (var b = new SolidBrush(C(0xD8BC84))) g.FillPath(b, dune); }
                        for (int i = 0; i < 5; i++) Fill(g, i % 2 == 0 ? 0xC82C20 : 0xFFFFFF, 255, P(-54 - i * 1.2f, -38 + i * 15), P(-34 + i * 1.2f, -38 + i * 15), P(-33 + i * 1.2f, -23 + i * 15), P(-55 - i * 1.2f, -23 + i * 15));
                        Box(g, 0x2A2A2A, -56, -41, 24, 3); Box(g, 0xFFF0A0, -51, -53, 14, 12); Fill(g, 0xA82018, 255, P(-54, -53), P(-34, -53), P(-44, -63));
                    }); Ring(g, 0.5f * px, A(0xFFFFFF, 90), px); return;
                case DockDesign.Alps: Inside(g, () => { Fade(g, -100, 40, A(0x4A4488, 255), A(0xF4A88C, 255)); Glow(g, 46, -10, 60, A(0xFFE0A0, 170)); Ridge(g, 6, 56, 5, 0xC87C8C, 255, 2); Ridge(g, 30, 44, 6, 0x8A5C84, 255, 5); Ridge(g, 56, 30, 7, 0x54406C, 255, 9); Ridge(g, 80, 16, 14, 0x2A2A48, 255, 14); }); Ring(g, 0.5f * px, A(0xFFFFFF, 90), px); return;
                case DockDesign.DosText: Inside(g, () => { using (var b = new SolidBrush(A(0x5555FF, 60))) for (int y = -96; y < 100; y += 8) for (int x = -98; x < 100; x += 6) g.FillRectangle(b, x, y, 1.4f, 1.4f); }); Ring(g, 4, C(0xFFFFFF), 1.6f); Ring(g, 8, C(0xFFFFFF), 1.6f); return;
                case DockDesign.WinNT4: Bevel(g, 0.8f, C(0xDFDFDF), Color.Black, 1.6f); Bevel(g, 2.4f, Color.White, C(0x808080), 1.6f); Ring(g, 7, C(0x003C5C), 5); return;
                case DockDesign.Android: Inside(g, () => { Glow(g, -60, -60, 110, A(0xD0BCFF, 150)); Glow(g, 70, 60, 110, A(0xEFB8C8, 140)); }); return;
                case DockDesign.ChromeOs: Ring(g, 0.5f * px, C(0xDADCE0), px); foreach ((int rgb, int at) in new[] { (0xE8604C, 200), (0xF4C030, 290), (0x3CA45C, 20), (0x3C7CE8, 110) }) using (var pen = new Pen(C(rgb), 2.6f)) g.DrawArc(pen, -96, -96, 192, 192, at + 4, 82); return;
                case DockDesign.Teletext:
                {
                    SmoothingMode smooth = g.SmoothingMode; int[] c = { 0xFF0000, 0x00FF00, 0xFFFF00, 0x0000FF, 0xFF00FF, 0x00FFFF, 0xFFFFFF };
                    Inside(g, () => { g.SmoothingMode = SmoothingMode.None; Box(g, 0x0000C8, -100, -100, 200, 22); for (int i = 0; i < 25; i++) Box(g, c[i % 7], -100 + i * 8, -82, 7, 3); for (int i = 0; i < 25; i++) for (int k = 0; k < 1 + (int)(Rnd(i) * 5); k++) Box(g, c[(i / 4 + k) % 7], -100 + i * 8, 92 - k * 6, 7, 5); }); g.SmoothingMode = smooth; return;
                }
                case DockDesign.PocketPc: Inside(g, () => { Fade(g, -100, 100, A(0xFFFFFF, 220), A(0x8CB0D8, 160)); Box(g, 0x1C5CB0, -100, -100, 200, 24); Box(g, 0xF0F4F8, -100, 80, 200, 24); for (int i = 0; i < 4; i++) using (var pen = new Pen(A(0xFFFFFF, 130), 2)) g.DrawArc(pen, -140 + i * 18, -40 + i * 16, 220, 180, 210, 110); }); Ring(g, 2, C(0x8C98A8), 4); Bevel(g, 0.6f, Color.White, C(0x4A5464), 1.2f); return;
                case DockDesign.Calculator: Inside(g, () => { using (var seg = new SolidBrush(A(0x202818, 18))) for (int i = 0; i < 6; i++) for (int k = 0; k < 5; k++) { Seven(g, seg, -92 + i * 32, -88 + k * 38, 22, 32); } Fade(g, -100, -50, A(0x000000, 40), A(0x000000, 0)); }); Ring(g, 4, C(0x34383E), 8); Bevel(g, 0.7f, C(0x9CA4AC), C(0x101214), 1.4f); return;
                case DockDesign.Cassette:
                    Inside(g, () => { Box(g, 0xE8E2D0, -100, -58, 200, 74); Box(g, 0xF0843C, -100, -42, 200, 7); Box(g, 0xE0B83C, -100, -35, 200, 7); Box(g, 0xB8401C, -100, -28, 200, 7); foreach (int x in new[] { -58, 58 }) { Disc(g, x, 0, 21, 0x24262C); Disc(g, x, 0, 13, 0xF0EADC); for (int i = 0; i < 6; i++) using (var pen = new Pen(C(0x24262C), 4)) { PointF p = At(i * Math.PI / 3, 13), q = At(i * Math.PI / 3, 7); g.DrawLine(pen, x + p.X, p.Y, x + q.X, q.Y); } } for (int i = 0; i < 9; i++) Box(g, 0x1A1C20, -36 + i * 8, 58, 5, 20); });
                    Bevel(g, 1.4f, C(0x7A7E88), C(0x0C0E10), 2.8f); foreach (int a in new[] { 45, 135, 225, 315 }) { PointF p = At(a * Math.PI / 180, 90); Ball(g, p.X, p.Y, 3, 0xC8CCD4, 0x4A4E54); } return;
                case DockDesign.TubeRadio:
                    Inside(g, () => { Planks(g); Box(g, 0xD8B47C, -100, -100, 200, 92); using (var cloth = new Pen(A(0x7A4A20, 90), px)) { for (float i = -100; i < 100; i += 3) { g.DrawLine(cloth, i, -100, i, -8); if (i < -8) g.DrawLine(cloth, -100, i, 100, i); } } Box(g, 0x3A1C08, -100, -9, 200, 3); Box(g, 0xFFE4A0, -84, 34, 168, 26); Glow(g, 0, 47, 90, A(0xFFB040, 90)); for (int i = 0; i < 28; i++) Box(g, 0x5A2A08, -80 + i * 6, 38, 0.9f, i % 5 == 0 ? 11 : 6); Box(g, 0xD0201C, 22, 34, 1.8f, 26); });
                    Ring(g, 3, C(0x3E200C), 6); Bevel(g, 0.7f, C(0xC08850), C(0x1A0A02), 1.4f); return;
                case DockDesign.Nixie:
                    Inside(g, () => { Glow(g, 0, 0, 100, A(0x5A2A10, 130)); using (var mesh = new Pen(A(0xFF9440, 26), px)) for (int y = -9; y <= 9; y++) for (int x = -9; x <= 9; x++) g.DrawPolygon(mesh, Six(x * 12 + (y % 2 == 0 ? 0 : 6), y * 10.4f, 6.9f)); using (var glow = new Pen(A(0xFF7A20, 50), 7)) using (var wire = new Pen(A(0xFFC080, 200), 1.8f)) foreach (Pen pen in new[] { glow, wire }) { g.DrawEllipse(pen, -50, -88, 18, 26); g.DrawLines(pen, new[] { P(34, -86), P(50, -86), P(40, -62) }); g.DrawLine(pen, -72, 60, -72, 84); g.DrawArc(pen, 54, 58, 18, 13, 90, 270); g.DrawArc(pen, 54, 71, 18, 13, -90, 270); } });
                    Ring(g, 2.5f, C(0x6A4420), 5); Bevel(g, 0.6f, C(0xD89C5C), C(0x2A1606), 1.2f); return;
                case DockDesign.Circuit:
                    Inside(g, () => { for (int i = 0; i < 46; i++) { double a = (int)(Rnd(i * 4) * 8) * Math.PI / 4; float x = (int)(Rnd(i * 4 + 1) * 20) * 10 - 95, y = (int)(Rnd(i * 4 + 2) * 20) * 10 - 95, h = 18 + (int)(Rnd(i * 4 + 3) * 5) * 10; PointF m = At(a, h * 0.5f), e = At(a + Math.PI / 4, h * 0.5f); using (var way = new Pen(A(i % 3 == 0 ? 0xE8CC6C : 0x3CA468, 170), 1.7f) { LineJoin = LineJoin.Round }) g.DrawLines(way, new[] { P(x, y), P(x + m.X, y + m.Y), P(x + m.X + e.X, y + m.Y + e.Y) }); Disc(g, x, y, 2.8f, 0xE8CC6C); Disc(g, x, y, 1.2f, 0x0A2A1A); } foreach ((int x, int y) in new[] { (-62, -30), (44, 34), (30, -70) }) { for (int i = 0; i < 5; i++) { Box(g, 0xC8CCD0, x + 2 + i * 4.4f, y - 3, 2, 22); } Box(g, 0x141618, x, y, 24, 16); } }); Ring(g, 1, C(0x062A18), 2); return;
                case DockDesign.EPaper: Inside(g, () => { Grain(g, 1500, 0.9f, 12); using (var line = new SolidBrush(A(0x202020, 30))) for (int i = 0; i < 26; i++) g.FillRectangle(line, -84, -92 + i * 7.4f, i % 6 == 5 ? 100 : 168, 1.6f); }); Ring(g, 1, C(0x3A3A3A), 2); return;
                case DockDesign.StarChart:
                    Inside(g, () => { Glow(g, 0, 0, 100, A(0x2A4C94, 110)); Dots(g, 150, 88, 1.7f, A(0xFFFFFF, 220)); using (var net = new Pen(A(0xF0DCA0, 46), px)) { foreach (float q in new[] { 30f, 55f, 78f }) g.DrawEllipse(net, -q, -q, q * 2, q * 2); for (int i = 0; i < 12; i++) Ray(g, net, i * 30, 0, 86); } foreach (PointF[] sign in new[] { new[] { P(-66, -26), P(-52, -34), P(-40, -30), P(-30, -38), P(-14, -44), P(-10, -58), P(-28, -56), P(-30, -38) }, new[] { P(24, 48), P(36, 62), P(50, 54), P(62, 64), P(72, 44) }, new[] { P(38, -50), P(48, -30), P(60, -48), P(48, -30), P(44, -8), P(62, -4) } }) { using (var pen = new Pen(A(0xF0DCA0, 170), 0.8f)) g.DrawLines(pen, sign); foreach (PointF p in sign) Disc(g, p.X, p.Y, 1.6f, 0xFFF4D0); } });
                    Ring(g, 6, C(0x1A2E5C), 12); Ring(g, 12, C(0xF0DCA0), 0.9f); Ring(g, 0.6f, C(0xF0DCA0), 1.2f); for (int i = 0; i < 73; i++) using (var pen = new Pen(C(0xF0DCA0), i % 6 == 0 ? 1.3f : 0.5f)) Ray(g, pen, i * 360 / 73.0, i % 6 == 0 ? 89 : 93, 97); return;
                case DockDesign.Marble:
                    Inside(g, () => { for (int i = 0; i < 26; i++) { float x = Rnd(i * 6) * 240 - 140, y = Rnd(i * 6 + 1) * 240 - 140; using (var pen = new Pen(A(i % 6 == 0 ? 0xC89C3C : 0x7A7C84, 34 + (int)(Rnd(i * 6 + 5) * 60)), 0.6f + Rnd(i * 6 + 4) * 2.2f)) g.DrawBezier(pen, x, y, x + 40, y + 10 + Rnd(i * 6 + 2) * 40, x + 60, y + 60 - Rnd(i * 6 + 3) * 30, x + 120, y + 90); } Fade(g, -100, 0, A(0xFFFFFF, 110), A(0xFFFFFF, 0)); }); Ring(g, 1.2f, C(0xC8A04C), 2.4f); Ring(g, 4.4f, A(0xC8A04C, 150), 0.8f); return;
                case DockDesign.StainedGlass:
                {
                    int[] c = { 0xC8202C, 0x1C4CC0, 0xE8B41C, 0x1C8C4C, 0x7A2CA0, 0x2C9CD0, 0xE0641C };
                    foreach ((float outer, float inner, int n, int off) in new[] { (100f, 78f, 24, 0), (78f, 54f, 16, 3), (54f, 0f, 8, 5) })
                        for (int i = 0; i < n; i++) using (var piece = new GraphicsPath()) { float a = i * 360f / n, w = 360f / n; piece.AddArc(-outer, -outer, outer * 2, outer * 2, a, w); if (inner > 0) piece.AddArc(-inner, -inner, inner * 2, inner * 2, a + w, -w); else piece.AddLine(0, 0, 0, 0.1f); piece.CloseFigure(); using (var b = new SolidBrush(Contrast.Mix(C(c[(i * 3 + off) % 7]), Color.White, Rnd(i * 7 + off) * 0.25f))) g.FillPath(b, piece); using (var lead = new Pen(C(0x16181C), 2.2f)) g.DrawPath(lead, piece); }
                    Inside(g, () => { Glow(g, -20, -40, 110, A(0xFFFFFF, 90)); Shade(g, 70); }); Ring(g, 1.6f, C(0x16181C), 3.2f); return;
                }
                case DockDesign.Porcelain:
                    Inside(g, () => Glow(g, -30, -40, 130, A(0xFFFFFF, 200))); foreach ((float q, float w) in new[] { (96f, 1.8f), (92f, 0.7f), (56f, 0.9f) }) Circle(g, q, C(0x1C4C9C), w);
                    for (int i = 0; i < 12; i++) { GraphicsState s = g.Save(); g.RotateTransform(i * 30); g.TranslateTransform(0, -45); g.ScaleTransform(0.8f, 0.8f); for (int k = 0; k < 6; k++) { g.RotateTransform(60); using (var b = new SolidBrush(A(0x1C4C9C, i % 2 == 0 ? 150 : 70))) g.FillEllipse(b, -2.4f, -9, 4.8f, 7.6f); } Disc(g, 0, 0, 1.9f, 0x1C4C9C); using (var twig = new Pen(A(0x1C4C9C, 140), 1)) { g.DrawBezier(twig, 11, 4, 16, -8, 22, 12, 28, 6); } g.Restore(s); } return;
                case DockDesign.Carbon:
                    Inside(g, () => { using (var dark = new SolidBrush(C(0x101012))) using (var light = new SolidBrush(C(0x303034))) for (int y = -20; y < 20; y++) for (int x = -20; x < 20; x++) { g.FillRectangle((x + y) % 2 == 0 ? dark : light, x * 5, y * 5, 5, 5); } Fade(g, -100, 20, A(0xFFFFFF, 60), A(0xFFFFFF, 0)); }); Ring(g, 1.6f, C(0xD82C24), 3.2f); Ring(g, 4.2f, A(0x000000, 170), 1.4f); return;
                case DockDesign.Denim:
                    Inside(g, () => { using (var twill = new Pen(A(0xFFFFFF, 30), px)) for (float i = -200; i < 200; i += 2.6f) g.DrawLine(twill, i, -100, i + 100, 100); Grain(g, 900, 1.4f, 22); Glow(g, 0, -10, 90, A(0xB4CCEC, 60)); }); Ring(g, 1, C(0x1C3254), 2);
                    foreach (float q in new[] { 93f, 88f }) using (var thread = new Pen(C(0xE8A848), 1.5f) { DashPattern = new[] { 3f, 1.6f } }) g.DrawEllipse(thread, -q, -q, q * 2, q * 2); for (int i = 0; i < 4; i++) { PointF p = At(Math.PI / 4 + i * Math.PI / 2, 90.5f); Ball(g, p.X, p.Y, 4.4f, 0xE8A868, 0x6A3410); } return;
                case DockDesign.Cork: Inside(g, () => { Grain(g, 1900, 3.2f, 34); Shade(g, 40); }); Ring(g, 4, C(0x7A4A20), 8); Bevel(g, 0.7f, C(0xC89058), C(0x3A1C08), 1.4f); Ring(g, 8, A(0x000000, 90), 1.4f); foreach ((int a, int rgb) in new[] { (32, 0xD8281C), (118, 0x1C6CC8), (212, 0xE8B41C), (305, 0x1C8C4C) }) { PointF p = At(a * Math.PI / 180, 82); using (var b = new SolidBrush(A(0x000000, 70))) g.FillEllipse(b, p.X - 2, p.Y - 1, 8, 8); Ball(g, p.X, p.Y, 4, rgb, 0x3A1408); } return;
                case DockDesign.Chalkboard: Inside(g, () => { for (int i = 0; i < 14; i++) using (var wipe = new Pen(A(0xFFFFFF, 9), 14)) g.DrawArc(wipe, -130 + Rnd(i) * 60, -90 + i * 12, 220, 90, 200, 120); using (var chalk = new Pen(A(0xFFFFFF, 90), 1.3f)) { g.DrawLine(chalk, -80, 44, -44, 44); g.DrawLine(chalk, -62, 26, -62, 62); g.DrawEllipse(chalk, 44, -72, 26, 26); g.DrawLines(chalk, new[] { P(40, 66), P(56, 40), P(72, 66), P(40, 66) }); g.DrawBezier(chalk, -76, -46, -60, -74, -50, -22, -34, -52); } }); Ring(g, 4, C(0x9A6430), 8); Bevel(g, 0.7f, C(0xD8A468), C(0x4A2808), 1.4f); return;
                case DockDesign.Pizza:
                    Inside(g, () => { Grain(g, 700, 5, 36); for (int i = 0; i < 24; i++) { PointF p = At(Rnd(i * 5) * 6.28, 34 + Rnd(i * 5 + 1) * 48); if (i % 3 == 0) { Disc(g, p.X, p.Y, 8, 0xB82818); Disc(g, p.X - 1, p.Y - 1, 6.6f, 0xD0402C); } else if (i % 3 == 1) { GraphicsState s = g.Save(); g.TranslateTransform(p.X, p.Y); g.RotateTransform(Rnd(i) * 360); using (var b = new SolidBrush(C(0x2C7A2C))) g.FillEllipse(b, -7, -3, 14, 6); g.Restore(s); } else { using (var ring = new Pen(C(0x2A2A2A), 2)) g.DrawEllipse(ring, p.X - 3, p.Y - 3, 6, 6); } } using (var cut = new Pen(A(0x8A4A10, 100), 1.2f)) for (int i = 0; i < 4; i++) g.DrawLine(cut, At(i * Math.PI / 4 + 0.4, 92), At(i * Math.PI / 4 + 0.4 + Math.PI, 92)); });
                    Ring(g, 5, C(0xC88438), 10); Ring(g, 2.4f, A(0xF0C070, 190), 3); Ring(g, 10.4f, A(0xA83018, 170), 1.8f); return;
                case DockDesign.Seventies: Inside(g, () => { int[] c = { 0x7A3414, 0xF4B43C, 0xC8501C, 0xF8E0A8 }; for (int y = -3; y <= 3; y++) for (int x = -3; x <= 3; x++) for (int k = 0; k < 4; k++) Disc(g, x * 40 + (y % 2 == 0 ? 0 : 20), y * 35, 19 - k * 5, c[k]); using (var soft = new SolidBrush(A(0xE88C30, 110))) g.FillRectangle(soft, -100, -100, 200, 200); }); Ring(g, 2.5f, C(0x5A2408), 5); return;
                case DockDesign.Blueprint: Inside(g, () => { for (int i = -100; i <= 100; i += 5) using (var pen = new Pen(A(0xFFFFFF, i % 25 == 0 ? 60 : 22), px)) { g.DrawLine(pen, i, -100, i, 100); g.DrawLine(pen, -100, i, 100, i); } using (var pen = new Pen(A(0xFFFFFF, 130), 1)) { g.DrawEllipse(pen, -56, -56, 112, 112); g.DrawRectangle(pen, -80, -30, 40, 60); pen.DashPattern = new[] { 6f, 2f, 1.4f, 2f }; g.DrawLine(pen, -100, 0, 100, 0); g.DrawLine(pen, 0, -100, 0, 100); } }); Ring(g, 1, Color.White, 1.4f); Ring(g, 4, A(0xFFFFFF, 150), 0.7f); return;
                case DockDesign.ArtDeco:
                    for (int i = 0; i < 48; i++) using (var pen = new Pen(A(0xE4BC60, i % 4 == 0 ? 190 : 70), i % 4 == 0 ? 1.6f : 0.7f)) Ray(g, pen, i * 7.5, 34, 84);
                    Inside(g, () => { for (int i = 0; i < 16; i++) { PointF p = At(i * Math.PI / 8 + Math.PI / 16, 88); foreach (float q in new[] { 15f, 10.5f, 6 }) using (var pen = new Pen(C(0xE4BC60), 1.1f)) using (var b = new SolidBrush(C(0x121418))) { g.FillEllipse(b, p.X - q, p.Y - q, q * 2, q * 2); g.DrawEllipse(pen, p.X - q, p.Y - q, q * 2, q * 2); } } }); Ring(g, 0.9f, C(0xF0CC78), 1.8f); return;
                case DockDesign.Comic:
                    Inside(g, () => { for (int i = 0; i < 24; i += 2) using (var ray = new SolidBrush(A(0xFFA81C, 200))) g.FillPie(ray, -150, -150, 300, 300, i * 15, 15); using (var dot = new SolidBrush(A(0xE4281E, 120))) for (int y = -20; y < 20; y++) for (int x = -20; x < 20; x++) { float q = Math.Max(0, (y + 16) * 0.075f); g.FillEllipse(dot, x * 6 + (y % 2 == 0 ? 0 : 3) - q, y * 5 - q, q * 2, q * 2); } }); Ring(g, 2.2f, Color.Black, 4.4f); return;
                case DockDesign.Mosaic:
                    foreach ((float q, int n, int c1, int c2) in new[] { (94f, 60, 0x1C4C74, 0x2A6A94), (83f, 52, 0xD8A83C, 0xE8C468), (72f, 46, 0xE8DCC4, 0xD8C8A8), (61f, 38, 0xA83C24, 0xC8583C), (50f, 32, 0xE8DCC4, 0xF4ECDC), (39f, 24, 0x2A6A94, 0x4C94BC) })
                        for (int i = 0; i < n; i++) { double a = i * 2 * Math.PI / n; GraphicsState s = g.Save(); PointF p = At(a, q); g.TranslateTransform(p.X, p.Y); g.RotateTransform((float)(a * 180 / Math.PI) + Rnd(i + n) * 6 - 3); float w = (float)(2 * Math.PI * q / n) - 1.2f; using (var b = new SolidBrush(Contrast.Mix(C(Rnd(i * 3 + n) > 0.5 ? c1 : c2), Color.White, Rnd(i * 5 + n) * 0.16f))) g.FillRectangle(b, -w / 2, -4.9f, w, 9.8f); g.Restore(s); } Ring(g, 0.5f, C(0x6A6050), 1); return;
                case DockDesign.Watercolor: Inside(g, () => { int[] c = { 0x3C8CC8, 0xE86C8C, 0xF4B83C, 0x5CB47C, 0x8C6CC8 }; for (int i = 0; i < 40; i++) { PointF p = At(Rnd(i * 4) * 6.28, Rnd(i * 4 + 1) * 92); float q = 14 + Rnd(i * 4 + 2) * 34; Glow(g, p.X, p.Y, q, A(c[i % 5], 74)); using (var edge = new Pen(A(c[i % 5], 26), 1.2f)) g.DrawEllipse(edge, p.X - q * 0.6f, p.Y - q * 0.55f, q * 1.2f, q * 1.1f); } Grain(g, 700, 1, 14); }); Scribble(g, 98, A(0x3C6C94, 120), 1.4f, 3); return;
                case DockDesign.CrossStitch:
                    Inside(g, () => { using (var cloth = new SolidBrush(A(0xB8AC90, 70))) for (int y = -25; y < 25; y++) for (int x = -25; x < 25; x++) g.FillRectangle(cloth, x * 4 + 1.6f, y * 4 + 1.6f, 0.9f, 0.9f); string[] heart = { ".XX.XX.", "XXXXXXX", "XXXXXXX", ".XXXXX.", "..XXX..", "...X..." }; foreach ((int cx, int cy, int rgb) in new[] { (-8, -52, 0xC82030), (-46, -30, 0x1C6C3C), (30, -30, 0x1C6C3C), (-46, 18, 0x1C4C94), (30, 18, 0x1C4C94), (-8, 40, 0xC82030) }) using (var pen = new Pen(C(rgb), 0.9f)) for (int y = 0; y < heart.Length; y++) for (int x = 0; x < 7; x++) if (heart[y][x] == 'X') { float a = cx + x * 2.4f, b = cy + y * 2.4f; g.DrawLine(pen, a, b, a + 2, b + 2); g.DrawLine(pen, a + 2, b, a, b + 2); } });
                    Ring(g, 4, C(0xC89C5C), 8); Bevel(g, 0.7f, C(0xF0D0A0), C(0x6A4410), 1.4f); return;
                case DockDesign.Graffiti:
                    Inside(g, () => { for (int y = 0; y < 21; y++) for (int x = -1; x < 11; x++) using (var b = new SolidBrush(A(Rnd(y * 13 + x) > 0.5 ? 0x7A766E : 0x9A968E, 170))) g.FillRectangle(b, -100 + x * 21 + y % 2 * 10.5f + 0.7f, -100 + y * 10 + 0.7f, 19.6f, 8.6f); int[] c = { 0xE82C8C, 0x1CB4E8, 0xF4D81C, 0x3CC85C }; for (int i = 0; i < 4; i++) foreach ((float w, Color k) in new[] { (17f, Color.Black), (12f, C(c[i])), (3f, A(0xFFFFFF, 170)) }) using (var pen = new Pen(k, w) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawBezier(pen, -86, -50 + i * 34, -30, -96 + i * 40, 20, 20 + i * 22, 88, -58 + i * 36); for (int i = 0; i < 10; i++) { float x = Rnd(i * 2) * 150 - 75, y = Rnd(i * 2 + 1) * 120 - 60; using (var drip = new Pen(C(c[i % 4]), 1.8f) { EndCap = LineCap.Round }) g.DrawLine(drip, x, y, x, y + 10 + Rnd(i) * 16); } }); Ring(g, 0.8f, C(0x2A2A2A), 1.6f); return;
                case DockDesign.Sakura:
                    Inside(g, () => { Fade(g, -100, 100, A(0xD8ECFA, 200), A(0xFFF4F8, 0)); using (var twig = new Pen(C(0x5A3428), 5) { EndCap = LineCap.Round }) { g.DrawBezier(twig, -104, -30, -50, -60, 0, -50, 60, -84); twig.Width = 3; g.DrawBezier(twig, -40, -56, -20, -30, 10, -30, 24, -14); g.DrawBezier(twig, 104, 50, 60, 40, 40, 70, -14, 66); } for (int i = 0; i < 30; i++) { PointF p = i < 14 ? P(-92 + i * 12, -44 - (float)Math.Sin(i * 0.5) * 16 + Rnd(i) * 22 - i) : i < 22 ? P(90 - (i - 14) * 13, 50 + Rnd(i) * 22) : P(Rnd(i * 2) * 180 - 90, Rnd(i * 2 + 1) * 180 - 90); Flower(g, p.X, p.Y, i < 22 ? 8 : 4, 0xF49CBC, 0xFFE08C, i * 31); } }); Ring(g, 0.5f * px, A(0xA82C5C, 90), px); return;
                case DockDesign.Autumn: Inside(g, () => { Fade(g, -100, 100, A(0xE8A040, 200), A(0x5A2A10, 0)); for (int i = 0; i < 9; i++) using (var trunk = new Pen(A(0x2A1408, 170), 5 + Rnd(i) * 5)) g.DrawLine(trunk, -92 + i * 23, -100, -90 + i * 23 + Rnd(i) * 8, 100); int[] c = { 0xE8601C, 0xF4B428, 0xC8301C, 0xD8901C }; for (int i = 0; i < 80; i++) Leaf(g, Rnd(i * 4) * 200 - 100, Rnd(i * 4 + 1) * 200 - 100, 5 + Rnd(i * 4 + 2) * 6, c[i % 4], Rnd(i * 4 + 3) * 360); }); Ring(g, 0.8f, C(0x3A1A08), 1.6f); return;
                case DockDesign.Winter: Inside(g, () => { Fade(g, -100, 100, A(0x8CC0E8, 210), A(0xFFFFFF, 120)); for (int i = 0; i < 16; i++) Snow(g, Rnd(i * 3) * 180 - 90, Rnd(i * 3 + 1) * 180 - 90, 6 + Rnd(i * 3 + 2) * 11, 170); Ridge(g, 78, 12, 6, 0xFFFFFF, 230, 21); }); for (int i = 0; i < 40; i++) { PointF p = At(i * Math.PI / 20, 100), q = At(i * Math.PI / 20 + 0.1, 100), t = At(i * Math.PI / 20 + 0.05, 88 - Rnd(i) * 7); Fill(g, 0xFFFFFF, 210, p, q, t); } return;
                case DockDesign.Lavender: Inside(g, () => { Fade(g, -100, -10, A(0xF4C8A8, 255), A(0xF8E4D0, 255)); Disc(g, 40, -40, 13, 0xFFF0B8); Ridge(g, -6, 16, 4, 0x8C7CB4, 255, 4); Box(g, 0x7A54B4, -100, 2, 200, 100); for (int i = -9; i <= 9; i++) for (int k = 0; k < 13; k++) { float t = k / 12f, y = 4 + t * t * 100, x = i * (3 + t * 22); Disc(g, x, y, 1.2f + t * 5, k % 2 == 0 ? 0x9C74D8 : 0x6A44A8); } }); Ring(g, 0.5f * px, A(0x3C1C6C, 110), px); return;
                case DockDesign.Darts:
                    for (int i = 0; i < 20; i++) { using (var b = new SolidBrush(C(i % 2 == 0 ? 0x161616 : 0xF0E4C4))) g.FillPie(b, -84, -84, 168, 168, i * 18 - 99, 18); foreach (float q in new[] { 82f, 54f }) using (var pen = new Pen(C(i % 2 == 0 ? 0xC81E1E : 0x1C7A38), 5)) g.DrawArc(pen, -q, -q, q * 2, q * 2, i * 18 - 99, 18); }
                    for (int i = 0; i < 20; i++) using (var wire = new Pen(A(0xE0E4E8, 210), 0.8f)) Ray(g, wire, i * 18 - 9, 12, 85); foreach (float q in new[] { 85f, 79.5f, 56.5f, 51.5f }) Circle(g, q, A(0xE0E4E8, 210), 0.8f); return;
                case DockDesign.Disco:
                    Inside(g, () => { for (int y = -9; y < 9; y++) { double la = (y + 0.5) * Math.PI / 18, w = Math.Cos(la); for (int x = -9; x < 9; x++) { double lo = (x + 0.5) * Math.PI / 18; float cx = (float)(Math.Sin(lo) * w * 100), cy = (float)(Math.Sin(la) * 100), tw = (float)(Math.Cos(lo) * w * 16), th = (float)(Math.Cos(la) * 16); float light = Rnd(x * 31 + y * 7 + 500); int rgb = light > 0.86 ? 0xFFFFFF : light > 0.7 ? 0xFF8CE0 : light > 0.55 ? 0x8CD8FF : light > 0.3 ? 0x7A5CA0 : 0x46306A; using (var b = new SolidBrush(C(rgb))) g.FillRectangle(b, cx - tw / 2, cy - th / 2, Math.Max(0.5f, tw - 1), Math.Max(0.5f, th - 1)); } } Glow(g, -36, -40, 44, A(0xFFFFFF, 150)); Shade(g, 130); }); return;
                case DockDesign.Football:
                    Inside(g, () => { void Five(float x, float y, float r, double turn) { var p = new PointF[5]; for (int i = 0; i < 5; i++) { PointF q = At(turn + i * 2 * Math.PI / 5, r); p[i] = P(x + q.X, y + q.Y); } using (var b = new SolidBrush(C(0x1C1C1C))) g.FillPolygon(b, p); } using (var seam = new Pen(C(0x5A5A5A), 1.6f)) for (int i = 0; i < 5; i++) { double a = i * 2 * Math.PI / 5; g.DrawLine(seam, At(a, 30), At(a, 56)); g.DrawLine(seam, At(a, 56), At(a + 0.44, 74)); g.DrawLine(seam, At(a, 56), At(a - 0.44, 74)); g.DrawLine(seam, At(a + 0.44, 74), At(a + 0.82, 74)); } Five(0, 0, 32, 0); for (int i = 0; i < 5; i++) { double a = i * 2 * Math.PI / 5 + Math.PI / 5; PointF p = At(a, 92); Five(p.X, p.Y, 24, a + Math.PI); } Glow(g, -36, -44, 80, A(0xFFFFFF, 150)); Shade(g, 80); }); Ring(g, 0.5f, C(0x8A8A8A), 1); return;
                case DockDesign.Bauble: Inside(g, () => { using (var band = new SolidBrush(C(0xE8C05C))) { g.FillRectangle(band, -100, -40, 200, 3); g.FillRectangle(band, -100, 37, 200, 3); } for (int i = 0; i < 9; i++) Snow(g, -88 + i * 22, 0, 9, 200, 0xFFE8A8); Dots(g, 70, 92, 2, A(0xFFE8A8, 200)); Glow(g, -40, -50, 60, A(0xFFFFFF, 190)); Shade(g, 130); }); Ring(g, 0.7f, C(0xE8C05C), 1.4f); return;
                case DockDesign.Pumpkin: Inside(g, () => { for (int i = 0; i < 9; i++) { float w = (float)Math.Cos((i - 4) * 0.36) * 30, x = (float)Math.Sin((i - 4) * 0.36) * 92; using (var b = new LinearGradientBrush(new RectangleF(x - w - 1, -110, w * 2 + 2, 220), A(0xF49C2C, 200), A(0xA84A08, 230), 0f)) g.FillEllipse(b, x - w, -112, w * 2, 224); } foreach (int s in new[] { -1, 1 }) { Fill(g, 0xFFD840, 255, P(s * 66, -50), P(s * 34, -56), P(s * 44, -28)); } var mouth = new List<PointF>(); for (int i = 0; i <= 12; i++) mouth.Add(P(-66 + i * 11, 40 + (float)Math.Sin(i * Math.PI / 12) * 26 + (i % 2 == 0 ? 0 : 9))); for (int i = 12; i >= 0; i--) mouth.Add(P(-66 + i * 11, 40 + (float)Math.Sin(i * Math.PI / 12) * 44)); Fill(g, 0xFFD840, 255, mouth.ToArray()); Shade(g, 110); }); Ring(g, 0.7f, C(0x5A2804), 1.4f); return;
                case DockDesign.EasterEgg: Inside(g, () => { int[] c = { 0xF48CB4, 0x8CC8F0, 0xA8DC7C, 0xF4B45C, 0xC09CE8 }; for (int i = 0; i < 7; i++) { float y = -96 + i * 29; Box(g, c[i % 5], -100, y, 200, 13); var zig = new List<PointF>(); for (int x = 0; x <= 20; x++) zig.Add(P(-100 + x * 10, y + (x % 2 == 0 ? 17 : 24))); using (var pen = new Pen(C(c[(i + 2) % 5]), 2.4f) { LineJoin = LineJoin.Round }) g.DrawLines(pen, zig.ToArray()); for (int x = 0; x < 12; x++) Disc(g, -92 + x * 17, y + 6.5f, 3.2f, 0xFFFFFF); } Glow(g, -34, -46, 90, A(0xFFFFFF, 120)); Shade(g, 40); }); return;
                case DockDesign.NewYear: Inside(g, () => { Fade(g, -100, 100, A(0x050614, 255), A(0x2A1C54, 255)); Dots(g, 60, 98, 1.3f, A(0xFFFFFF, 160)); int[] c = { 0xFFD84C, 0xFF5C8C, 0x5CD8FF, 0x7CFF8C, 0xC88CFF }; foreach ((float x, float y, float q, int k) in new[] { (-52f, -48f, 34f, 0), (48f, -58f, 30f, 1), (58f, 24f, 28f, 2), (-60f, 34f, 26f, 3), (2f, 72f, 24f, 4) }) for (int i = 0; i < 22; i++) { double a = i * Math.PI / 11; PointF m = At(a, q * 0.35f), e = At(a, q); using (var pen = new Pen(A(c[k], 210), 1.4f) { EndCap = LineCap.Round }) g.DrawLine(pen, x + m.X, y + m.Y, x + e.X, y + e.Y + 2); Disc(g, x + e.X, y + e.Y + 2, 1.5f, 0xFFF4D0); } }); Ring(g, 0.6f, C(0xFFD870), 1.2f); return;
                default: // Pride: sechs Farben als Fächer
                {
                    int[] c = { 0xE40C1C, 0xFF8C14, 0xFFE01C, 0x0C8C34, 0x1C50D8, 0x7A1C8C };
                    for (int i = 0; i < 6; i++) using (var b = new SolidBrush(C(c[i]))) Inside(g, () => g.FillRectangle(b, -100, -100 + i * 33.4f, 200, 34)); Inside(g, () => { Fade(g, -100, 0, A(0xFFFFFF, 60), A(0xFFFFFF, 0)); }); Ring(g, 1.2f, Color.White, 2.4f); return;
                }
            }
        }

        // ------------------------------------------------------------------ Städte

        /// <summary>Nachthimmel, zwei Reihen Häuser mit erleuchteten Fenstern, ein Wahrzeichen und Lichter im Wasser.</summary>
        private static void City(Graphics g, DockDesign d)
        {
            const float shore = 46;
            Inside(g, () =>
            {
                int low = d == DockDesign.Paris || d == DockDesign.Tokyo ? 0x8C3C6C : d == DockDesign.Sydney || d == DockDesign.Hamburg ? 0x3C6C8C : 0x6A4470;
                Fade(g, -100, shore, C(0x070B1C), C(low)); Dots(g, 46, 98, 1.4f, A(0xFFFFFF, 170)); Glow(g, 58, -64, 24, A(0xFFF4D0, 90)); Disc(g, 58, -64, 8, 0xFFF4D8);
                if (d == DockDesign.Munich) Ridge(g, 26, 18, 7, 0x3A4270, 255, 6);
                if (d == DockDesign.Tokyo) { Fill(g, 0x4A3C70, 255, P(10, 30), P(44, -22), P(56, -22), P(96, 30)); Fill(g, 0xE8E0F4, 230, P(36, -9), P(44, -22), P(56, -22), P(65, -9), P(56, -13), P(50, -7), P(43, -12)); }
                int tall = d == DockDesign.NewYork || d == DockDesign.Frankfurt || d == DockDesign.Tokyo ? 66 : d == DockDesign.Sydney ? 46 : 24;
                Houses(g, shore, 26 + tall * 0.6f, 0x1C2248, (int)d, 90); Houses(g, shore, 16 + tall * 0.4f, 0x10142C, (int)d + 50, 200);
                const int dark = 0x080A18, warm = 0xFFC870;
                switch (d)
                {
                    case DockDesign.Cologne: // Dom und Brückenbögen
                        foreach (int x in new[] { -62, -44 }) { Fill(g, 0x4C6A60, 255, P(x - 8, shore), P(x - 8, -14), P(x, -66), P(x + 8, -14), P(x + 8, shore)); Fill(g, warm, 120, P(x - 2, 10), P(x - 2, -14), P(x, -24), P(x + 2, -14), P(x + 2, 10)); using (var pen = new Pen(C(0x4C6A60), 1.6f)) g.DrawLine(pen, x, -66, x, -74); }
                        Box(g, 0x4C6A60, -70, 6, 60, 40); Fill(g, 0x4C6A60, 255, P(-54, 6), P(-12, 6), P(-16, -8), P(-50, -8)); for (int i = 0; i < 5; i++) Box(g, warm, -30 + i * 4, 14, 1.6f, 14);
                        for (int i = 0; i < 3; i++) using (var arch = new Pen(C(0x4A6484), 3)) using (var thin = new Pen(C(0x4A6484), 1)) { g.DrawArc(arch, -6 + i * 36, 22, 36, 40, 180, 180); for (int k = 1; k < 6; k++) g.DrawLine(thin, -6 + i * 36 + k * 6, 42 - (float)Math.Sin(k * Math.PI / 6) * 18, -6 + i * 36 + k * 6, 43); } Box(g, 0x4A6484, -8, 41, 112, 4); break;
                    case DockDesign.Hamburg: // Konzerthaus mit Wellendach, Kirchturm, Kräne
                        using (var roof = new GraphicsPath()) { roof.AddLines(new[] { P(-86, shore), P(-86, -24) }); roof.AddBezier(-86, -24, -78, -10, -70, -10, -64, -30); roof.AddBezier(-64, -30, -56, -12, -50, -12, -44, -26); roof.AddBezier(-44, -26, -38, -12, -34, -14, -30, -34); roof.AddLine(-30, -34, -30, shore); roof.CloseFigure(); using (var b = new SolidBrush(C(0x24486A))) g.FillPath(b, roof); } for (int y = -4; y < 18; y += 5) for (int x = -84; x < -32; x += 5) if (Rnd(x * 3 + y) > 0.4) Box(g, 0xFFE4B0, x, y, 3, 2.6f); Box(g, 0x6A2C20, -86, 20, 56, 26);
                        Box(g, dark, 34, -20, 13, 66); Fill(g, 0x1C5C54, 255, P(31, -20), P(50, -20), P(44, -36), P(37, -36)); Fill(g, 0x1C5C54, 255, P(38, -36), P(43, -36), P(40.5f, -62)); Disc(g, 40.5f, -8, 4, warm);
                        foreach (int x in new[] { 66, 84 }) using (var crane = new Pen(C(0x1C2C44), 2.6f)) { g.DrawLine(crane, x, 46, x, 2); g.DrawLine(crane, x - 12, 4, x + 14, -8); g.DrawLine(crane, x + 9, 46, x, 14); } break;
                    case DockDesign.Berlin: // Fernsehturm und Tor
                        Fill(g, 0x2A2C50, 255, P(-52, shore), P(-49, -40), P(-45, -40), P(-42, shore)); Ball(g, -47, -44, 8, 0xC8D0E4, 0x3A4068); using (var mast = new Pen(C(0xD84C3C), 1.8f)) g.DrawLine(mast, -47, -52, -47, -84);
                        Box(g, 0xC89C5C, 14, 6, 70, 8); Box(g, 0xE0B874, 24, 0, 50, 6); for (int i = 0; i < 6; i++) { Box(g, 0xE0B874, 16 + i * 12.4f, 14, 5, 32); } Fill(g, 0x5C8C74, 255, P(40, 0), P(58, 0), P(55, -9), P(49, -13), P(43, -8)); break;
                    case DockDesign.Munich: // zwei Türme mit Hauben
                        foreach (int x in new[] { -62, -38 }) { Box(g, 0x7A3C2C, x - 7, -26, 14, 72); Disc(g, x, -30, 8, 0x3C7A6C); Box(g, 0x3C7A6C, x - 8, -30, 16, 5); using (var top = new Pen(C(0xE8C05C), 1.4f)) g.DrawLine(top, x, -38, x, -48); for (int i = 0; i < 3; i++) Box(g, warm, x - 1.6f, -14 + i * 17, 3.2f, 7); } Fill(g, 0x8C3C28, 255, P(-55, shore), P(-55, 4), P(-50, -8), P(20, -8), P(26, 6), P(26, shore)); for (int i = 0; i < 5; i++) Box(g, warm, -44 + i * 13, 16, 3.4f, 18); break;
                    case DockDesign.Frankfurt: foreach ((int x, int w, int h, bool mast) in new[] { (-70, 16, 78, false), (-50, 14, 104, true), (-30, 18, 62, false), (34, 15, 96, false), (54, 18, 70, true), (76, 14, 54, false) }) Tower(g, x, w, shore, h, 0x141A38, mast, x); break;
                    case DockDesign.London: // Uhrturm und Riesenrad, Brücke
                        Box(g, 0x8C6C3C, -60, -34, 13, 80); Fill(g, 0x5A4424, 255, P(-62, -34), P(-45, -34), P(-53.5f, -62)); Disc(g, -53.5f, -24, 5.4f, 0xFFF4D0); using (var hand = new Pen(C(0x2A2A2A), 1)) { g.DrawLine(hand, -53.5f, -24, -53.5f, -28); g.DrawLine(hand, -53.5f, -24, -51, -23); } for (int i = 0; i < 4; i++) Box(g, warm, -58 + i * 3, -10, 1.3f, 44); Box(g, 0x6A5430, -47, 14, 40, 32);
                        using (var wheel = new Pen(C(0x7CB4F0), 2)) { g.DrawEllipse(wheel, 22, -34, 72, 72); wheel.Width = 0.5f; for (int i = 0; i < 16; i++) { PointF p = At(i * Math.PI / 8, 36); g.DrawLine(wheel, 58, 2, 58 + p.X, 2 + p.Y); Disc(g, 58 + p.X, 2 + p.Y, 2.2f, 0xE8F4FF); } wheel.Width = 2.4f; g.DrawLine(wheel, 58, 2, 46, 46); g.DrawLine(wheel, 58, 2, 70, 46); } break;
                    case DockDesign.Paris: // Eisenturm
                        using (var tower = new GraphicsPath()) { tower.AddBezier(-74, shore, -58, 10, -51, -30, -48, -78); tower.AddBezier(-46, -78, -43, -30, -36, 10, -20, shore); tower.AddLine(-32, shore, -36, 34); tower.AddArc(-58, 22, 22, 26, 0, -180); tower.AddLine(-58, 34, -62, shore); tower.CloseFigure(); using (var b = new SolidBrush(C(0xE8A83C))) g.FillPath(b, tower); using (var net = new HatchBrush(HatchStyle.DiagonalCross, A(0x6A3808, 150), Color.Transparent)) g.FillPath(net, tower); } Box(g, 0xFFD070, -62, 14, 30, 3); Box(g, 0xFFD070, -55, -16, 16, 2.6f); Glow(g, -47, -10, 60, A(0xFFC050, 60)); Fill(g, 0xFFF4C0, 30, P(-47, -78), P(110, -100), P(110, -66)); break;
                    case DockDesign.NewYork: // Stufenturm, Hängebrücke
                        Tower(g, -52, 22, shore, 62, 0x1A2044, false, 3); Tower(g, -52, 15, shore, 86, 0x1A2044, false, 5); Tower(g, -52, 8, shore, 102, 0x1A2044, true, 7); Box(g, 0x7CC8FF, -56, -57, 8, 3); Tower(g, -80, 15, shore, 70, 0x161A38, false, 9); Tower(g, -28, 14, shore, 74, 0x161A38, true, 11);
                        foreach (int x in new[] { 36, 78 }) { Box(g, 0x5A4C48, x - 4, -4, 8, 54); } using (var cable = new Pen(C(0xC8B8A8), 1.2f)) { g.DrawArc(cable, 36, -36, 42, 64, 0, 180); g.DrawArc(cable, -6, -36, 84, 80, 90, 90); g.DrawArc(cable, 36, -36, 84, 80, 0, 90); for (int i = 1; i < 7; i++) { float h = (float)Math.Sin(i * Math.PI / 7) * 32; g.DrawLine(cable, 36 + i * 6, -4 + h, 36 + i * 6, 36); } } Box(g, 0x6A5A54, 6, 36, 100, 4); break;
                    case DockDesign.Tokyo: // roter Gitterturm
                        Tower(g, 40, 16, shore, 60, 0x20184C, true, 4); Tower(g, 64, 20, shore, 46, 0x1A1440, false, 6); Fill(g, 0xE84C2C, 255, P(-70, shore), P(-56, -10), P(-52, -56), P(-50, -78), P(-48, -56), P(-44, -10), P(-30, shore), P(-38, shore), P(-50, 8), P(-62, shore)); Box(g, 0xFFFFFF, -58, -12, 16, 6); Box(g, 0xFFFFFF, -54, -44, 8, 4); Glow(g, -50, -10, 46, A(0xFF6C3C, 80)); foreach ((int x, int y, int rgb) in new[] { (-20, 16, 0xFF3C9C), (16, 6, 0x3CE8FF), (80, 20, 0xFFE83C) }) Box(g, rgb, x, y, 5, 22); break;
                    default: // Sydney: Bogenbrücke und Segeldächer
                        using (var arch = new Pen(C(0x5A7090), 4)) using (var thin = new Pen(C(0x5A7090), 1)) { g.DrawArc(arch, -96, -26, 92, 96, 188, 164); g.DrawArc(thin, -96, -16, 92, 96, 188, 164); for (int i = 1; i < 11; i++) { float x = -94 + i * 8; g.DrawLine(thin, x, 22 - (float)Math.Sin(i * Math.PI / 11) * 44, x, 30); } } Box(g, 0x5A7090, -104, 29, 110, 4); foreach (int x in new[] { -98, -10 }) Box(g, 0x8C8478, x, 2, 9, 44);
                        for (int i = 0; i < 4; i++) using (var sail = new GraphicsPath()) { float x = 14 + i * 17, h = i == 1 ? 46 : i == 2 ? 38 : 28; sail.AddBezier(x, 40, x + 2, 40 - h * 0.7f, x + 10, 40 - h, x + 20, 40 - h); sail.AddBezier(x + 20, 40 - h, x + 24, 40 - h * 0.5f, x + 24, 24, x + 22, 40); sail.CloseFigure(); using (var b = new LinearGradientBrush(new RectangleF(x - 1, 39 - h, 28, h + 2), C(0xFFF8EC), C(0xB8B4C8), 0f)) g.FillPath(b, sail); using (var pen = new Pen(C(0x6A6A88), 0.8f)) g.DrawPath(pen, sail); } Box(g, 0x8C6C54, 8, 40, 84, 7); break;
                }
                using (var water = new LinearGradientBrush(new RectangleF(-101, shore - 1, 202, 58), C(0x141C3C), C(0x060A18), 90f)) g.FillRectangle(water, -101, shore, 202, 58);
                int[] lights = { 0xFFC870, 0xFFE4B0, 0xFF8C5C, 0x8CC8FF };
                for (int i = 0; i < 46; i++) { float x = Rnd(i * 7 + (int)d) * 196 - 98, y = shore + 2 + Rnd(i * 7 + 1) * 48, w = 3 + Rnd(i * 7 + 2) * 12; using (var b = new SolidBrush(A(lights[i % 4], 120))) g.FillRectangle(b, x - w / 2, y, w, 1.3f); }
            });
        }

        private static void Houses(Graphics g, float ground, float height, int rgb, int seed, int lit)
        {
            for (float x = -100; x < 100;)
            {
                float w = 9 + Rnd(seed + (int)x * 3) * 12, h = height * (0.45f + 0.55f * Rnd(seed + (int)x * 5 + 1));
                Box(g, rgb, x, ground - h, w + 0.4f, h);
                for (float y = ground - h + 3; y < ground - 3; y += 5) for (float k = x + 2; k < x + w - 2; k += 4) if (Rnd(seed + (int)(k * 13 + y * 7)) > 0.62f) using (var b = new SolidBrush(A(0xFFD48C, lit))) g.FillRectangle(b, k, y, 1.8f, 2.2f);
                x += w;
            }
        }

        private static void Tower(Graphics g, float x, float w, float ground, float h, int rgb, bool mast, int seed)
        {
            Box(g, rgb, x - w / 2, ground - h, w, h);
            using (var edge = new Pen(A(0x8CB4F0, 90), 0.7f)) g.DrawRectangle(edge, x - w / 2, ground - h, w, h);
            for (float y = ground - h + 4; y < ground - 2; y += 4.4f) for (float k = x - w / 2 + 1.8f; k < x + w / 2 - 2; k += 3.4f) if (Rnd(seed * 97 + (int)(k * 11 + y * 17)) > 0.5f) Box(g, 0xFFE0A0, k, y, 1.8f, 1.9f);
            if (mast) { using (var pen = new Pen(C(0x8C94B4), 1.2f)) g.DrawLine(pen, x, ground - h, x, ground - h - 14); Disc(g, x, ground - h - 14, 1.4f, 0xFF4C3C); }
        }

        // ------------------------------------------------------------------ Mitte

        private static void Middle(Graphics g, DockDesign d, float px, bool filled)
        {
            var c = Of(d); Color light = Contrast.Mix(C(c.Hub), Color.White, 0.35f), dark = Contrast.Mix(C(c.Hub), Color.Black, 0.45f), accent = C(c.HubAccent);
            switch (d)
            {
                case DockDesign.DosText: Ring(g, 5, Color.Black, 3); Ring(g, 12, Color.Black, 3); return;
                case DockDesign.WinNT4: Bevel(g, 2, C(0x6A9CB8), Color.Black, 4); return;
                case DockDesign.Android: case DockDesign.PixelArt: return;
                case DockDesign.ChromeOs: Ring(g, 1.5f, C(0x3C7CE8), 3); return;
                case DockDesign.Comic: Ring(g, 4, Color.Black, 8); return;
                case DockDesign.EPaper: case DockDesign.Calculator: Ring(g, 2.5f, C(0x2A2A2A), 5); return;
                case DockDesign.Porcelain: Ring(g, 3, accent, 3.4f); Ring(g, 9, accent, 1.4f); return;
                case DockDesign.Pride: { int[] f = { 0xE40C1C, 0xFF8C14, 0xFFE01C, 0x0C8C34, 0x1C50D8, 0x7A1C8C }; for (int i = 0; i < 6; i++) using (var pen = new Pen(C(f[i]), 9)) g.DrawArc(pen, -95, -95, 190, 190, i * 60 - 90, 60.5f); return; }
                case DockDesign.Blueprint: case DockDesign.Chalkboard: Scribble(g, 95, Color.White, 2.6f, 2); return;
                case DockDesign.Watercolor: case DockDesign.Cork: Scribble(g, 95, A(c.HubAccent, 170), 3, 4); return;
                case DockDesign.CrossStitch: case DockDesign.Denim: using (var thread = new Pen(accent, 4) { DashPattern = new[] { 2.4f, 1.4f } }) g.DrawEllipse(thread, -91, -91, 182, 182); return;
                case DockDesign.Radar: case DockDesign.Nixie: case DockDesign.Disco: case DockDesign.Aurora: Tube(g, 95, c.HubAccent, 0, 360); return;
                case DockDesign.Teletext: Ring(g, 5, C(0xFFFF00), 5); return;
                default:
                    if (!filled) using (var b = new LinearGradientBrush(new RectangleF(-101, -101, 202, 202), Color.FromArgb(90, light), Color.FromArgb(90, dark), 90f)) g.FillEllipse(b, -100, -100, 200, 200);
                    Ring(g, 4, Contrast.Mix(accent, C(c.Hub), 0.25f), 3.6f); Bevel(g, 1, light, dark, 2.4f); return;
            }
        }

        // ------------------------------------------------------------------ Bewegung

        /// <summary>Umlaufender Strahl des Radarschirms, zwölf Sekunden je Runde.</summary>
        public static void Sweep(Graphics g, RectangleF r, double time, float opacity)
        {
            float at = (float)(time * 30 % 360);
            for (int i = 0; i < 16; i++) using (var b = new SolidBrush(Color.FromArgb((int)((62 - i * 4) * opacity), 0x54, 0xFF, 0x8C))) g.FillPie(b, r.X, r.Y, r.Width, r.Height, at - 90 - (i + 1) * 3.4f, 3.6f);
        }

        // ------------------------------------------------------------------ Werkzeug

        private static PointF P(float x, float y) { return new PointF(x, y); }
        private static void Fill(Graphics g, int rgb, int alpha, params PointF[] p) { using (var b = new SolidBrush(A(rgb, alpha))) g.FillPolygon(b, p); }
        private static void Box(Graphics g, int rgb, float x, float y, float w, float h) { using (var b = new SolidBrush(C(rgb))) g.FillRectangle(b, x, y, w, h); }
        private static void Disc(Graphics g, float x, float y, float r, int rgb) { using (var b = new SolidBrush(C(rgb))) g.FillEllipse(b, x - r, y - r, r * 2, r * 2); }
        private static void Circle(Graphics g, float r, Color c, float width) { using (var pen = new Pen(c, width)) g.DrawEllipse(pen, -r, -r, r * 2, r * 2); }

        private static void Ball(Graphics g, float x, float y, float r, int light, int dark)
        {
            using (var b = new LinearGradientBrush(new RectangleF(x - r - 1, y - r - 1, r * 2 + 2, r * 2 + 2), C(light), C(dark), 55f)) g.FillEllipse(b, x - r, y - r, r * 2, r * 2);
            using (var b = new SolidBrush(A(0xFFFFFF, 170))) g.FillEllipse(b, x - r * 0.55f, y - r * 0.6f, r * 0.6f, r * 0.5f);
        }

        /// <summary>Bergkette oder Hügel.</summary>
        private static void Ridge(Graphics g, float ground, float height, int peaks, int rgb, int alpha, int seed)
        {
            var p = new List<PointF> { P(-102, 104) };
            for (int i = 0; i <= peaks * 2; i++) p.Add(P(-102 + i * 204f / (peaks * 2), ground - (i % 2 == 0 ? 0.15f : 0.6f + 0.4f * Rnd(seed * 7 + i)) * height));
            p.Add(P(102, 104));
            Fill(g, rgb, alpha, p.ToArray());
        }

        private static void Flower(Graphics g, float x, float y, float r, int petal, int heart, float turn)
        {
            for (int i = 0; i < 5; i++) { PointF p = At(i * 2 * Math.PI / 5 + turn, r * 0.55f); using (var b = new SolidBrush(A(petal, 220))) g.FillEllipse(b, x + p.X - r * 0.45f, y + p.Y - r * 0.45f, r * 0.9f, r * 0.9f); }
            Disc(g, x, y, r * 0.24f, heart);
        }

        private static void Leaf(Graphics g, float x, float y, float r, int rgb, float turn)
        {
            GraphicsState s = g.Save(); g.TranslateTransform(x, y); g.RotateTransform(turn);
            using (var path = new GraphicsPath()) { path.AddBezier(0, -r, r * 0.9f, -r * 0.3f, r * 0.6f, r * 0.7f, 0, r); path.AddBezier(0, r, -r * 0.6f, r * 0.7f, -r * 0.9f, -r * 0.3f, 0, -r); using (var b = new SolidBrush(A(rgb, 220))) g.FillPath(b, path); }
            using (var pen = new Pen(A(0x5A2408, 140), 0.7f)) g.DrawLine(pen, 0, -r * 0.8f, 0, r * 1.3f);
            g.Restore(s);
        }

        private static void Snow(Graphics g, float x, float y, float r, int alpha, int rgb = 0xFFFFFF)
        {
            using (var pen = new Pen(A(rgb, alpha), Math.Max(0.7f, r * 0.10f)) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                for (int i = 0; i < 6; i++) { double a = i * Math.PI / 3; PointF e = At(a, r), m = At(a, r * 0.6f), l = At(a + 0.42, r * 0.86f), q = At(a - 0.42, r * 0.86f); g.DrawLine(pen, x, y, x + e.X, y + e.Y); g.DrawLine(pen, x + m.X, y + m.Y, x + l.X, y + l.Y); g.DrawLine(pen, x + m.X, y + m.Y, x + q.X, y + q.Y); }
        }

        /// <summary>Alle sieben Balken einer Ziffernanzeige, wie der Schatten auf altem LCD.</summary>
        private static void Seven(Graphics g, Brush b, float x, float y, float w, float h)
        {
            const float t = 3.4f;
            foreach (float at in new[] { 0f, (h - t) / 2, h - t }) g.FillRectangle(b, x + t, y + at, w - 2 * t, t);
            foreach (float left in new[] { x, x + w - t }) { g.FillRectangle(b, left, y + t, t, (h - 3 * t) / 2); g.FillRectangle(b, left, y + (h + t) / 2, t, (h - 3 * t) / 2); }
        }
    }
}
