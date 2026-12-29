using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace GirAncora
{
    public enum DockDesign { Standard, Windows11, Aero, Flat, Glow, Aqua, Liquid, Luna, LunaOlive, LunaSilver, Royale, RoyaleNoir, Zune, Plex, Slate, Jade,
        Win31, Win95, Win2000, MediaCenter, Platinum, BeOS, NextStep, Amiga,
        Win1, VistaBasic, Win8, Win10, Phone7, Phone8, System7, Rhapsody, BrushedMetal, OS2, Synthwave, LiquidPhone,
        WinMe, WinBob, WinPlus, Gnome, Plasma, Cosmic, Unity, Cinnamon, Mate, Lxde, Gnome2, Kde3, Enlightenment, Cde, OpenWindows, Irix, RiscOs, Gem, Palm, Symbian, WebOs, SkinPlayer, Wood, Leather, Paper, Brass, Steampunk, Clockwork, Compass, Vinyl, SciFi, NeonSign, Arcade, Tube, PixelArt, Carnival,
        Rotary, Lens, Speedo, Vault, Radar, Coffee, Roulette, Rim, Darts, Disco, Football, Pizza,
        Aurora, Underwater, Cologne, Hamburg, Berlin, Munich, Frankfurt, London, Paris, NewYork, Tokyo, Sydney,
        NorthSea, Alps, Sakura, Autumn, Winter, Lavender, DosText, WinNT4, Android, ChromeOs, Teletext, PocketPc,
        Calculator, Cassette, TubeRadio, Nixie, Circuit, EPaper, StarChart, Marble, StainedGlass, Porcelain, Carbon, Denim,
        Cork, Chalkboard, Seventies, Blueprint, ArtDeco, Comic, Mosaic, Watercolor, CrossStitch, Graffiti, EasterEgg, Pumpkin,
        Bauble, NewYear, Pride }

    /// <summary>Fertige Designs: Fläche, Mitte und Verhalten der Symbole. Farben kommen weiter aus der Palette.</summary>
    internal static class Designs
    {
        public static bool IsGlass(DockDesign d) { d = OwnDesigns.BaseOf(d); return d == DockDesign.Windows11 || d == DockDesign.Aero || d == DockDesign.Liquid || d == DockDesign.LiquidPhone || d == DockDesign.Jade; }
        public static bool IsXp(DockDesign d) { return d >= DockDesign.Luna && d <= DockDesign.Jade; }
        /// <summary>Alte Oberflächen: nur das Dock, keine passenden Fenster.</summary>
        public static bool IsRetro(DockDesign d) { return d >= DockDesign.Win31 && d != DockDesign.LiquidPhone && !OwnDesigns.Is(d); }
        /// <summary>Eigene Farben für die Mitte; null = wie das Dock.</summary>
        public static Palette HubColors(DockDesign d) { return OwnDesigns.Of(d) is OwnDesign o ? OwnDesigns.HubColors(o) : IsXp(d) ? Xp.Of(d).Hub() : IsRetro(d) ? Retro.Hub(d) : null; }
        /// <summary>Symbole wachsen samt Nachbarn und bekommen keine Kachel.</summary>
        public static bool Magnifies(DockDesign d) { d = OwnDesigns.BaseOf(d); return d == DockDesign.Aqua || d == DockDesign.Liquid || d == DockDesign.LiquidPhone; }
        public static float Zoom(DockDesign d) { return Magnifies(d) ? 0.46f : 0.24f; }

        /// <summary>Empfohlene Transparenz in Prozent, beim Auswählen vorgeschlagen.</summary>
        public static int Transparency(DockDesign d)
        {
            d = OwnDesigns.BaseOf(d);
            switch (d)
            {
                case DockDesign.Windows11: return 35;
                case DockDesign.Aero: return 60;
                case DockDesign.Flat: return 0;
                case DockDesign.Glow: return 8;
                case DockDesign.Aqua: return 22;
                case DockDesign.Liquid: return 70;
                case DockDesign.LiquidPhone: return 82;
                case DockDesign.Synthwave: return 0;
                case DockDesign.Jade: return 35;
                case DockDesign.MediaCenter: return 8;
                default: return IsXp(d) || IsRetro(d) ? 0 : 10;
            }
        }

        public static string Name(DockDesign d)
        {
            if (OwnDesigns.Of(d) is OwnDesign own) return own.Name;
            switch (d)
            {
                case DockDesign.Windows11: return L.T("DesignWindows11");
                case DockDesign.Aero: return L.T("DesignAero");
                case DockDesign.Flat: return L.T("DesignFlat");
                case DockDesign.Glow: return L.T("DesignGlow");
                case DockDesign.Aqua: return L.T("DesignAqua");
                case DockDesign.Liquid: return L.T("DesignLiquid");
                case DockDesign.Luna: return L.T("DesignLuna");
                case DockDesign.LunaOlive: return L.T("DesignLunaOlive");
                case DockDesign.LunaSilver: return L.T("DesignLunaSilver");
                case DockDesign.Royale: return L.T("DesignRoyale");
                case DockDesign.RoyaleNoir: return L.T("DesignRoyaleNoir");
                case DockDesign.Zune: return L.T("DesignZune");
                case DockDesign.Plex: return L.T("DesignPlex");
                case DockDesign.Slate: return L.T("DesignSlate");
                case DockDesign.Jade: return L.T("DesignJade");
                case DockDesign.Win31: return L.T("DesignWin31");
                case DockDesign.Win95: return L.T("DesignWin95");
                case DockDesign.Win2000: return L.T("DesignWin2000");
                case DockDesign.MediaCenter: return L.T("DesignMediaCenter");
                case DockDesign.Platinum: return L.T("DesignPlatinum");
                case DockDesign.BeOS: return L.T("DesignBeOS");
                case DockDesign.NextStep: return L.T("DesignNextStep");
                case DockDesign.Amiga: return L.T("DesignAmiga");
                case DockDesign.Win1: return L.T("DesignWin1");
                case DockDesign.VistaBasic: return L.T("DesignVistaBasic");
                case DockDesign.Win8: return L.T("DesignWin8");
                case DockDesign.Win10: return L.T("DesignWin10");
                case DockDesign.Phone7: return L.T("DesignPhone7");
                case DockDesign.Phone8: return L.T("DesignPhone8");
                case DockDesign.System7: return L.T("DesignSystem7");
                case DockDesign.Rhapsody: return L.T("DesignRhapsody");
                case DockDesign.BrushedMetal: return L.T("DesignBrushed");
                case DockDesign.OS2: return L.T("DesignOS2");
                case DockDesign.Synthwave: return L.T("DesignSynthwave");
                case DockDesign.WinMe: return L.T("DesignWinMe");
                case DockDesign.WinBob: return L.T("DesignWinBob");
                case DockDesign.WinPlus: return L.T("DesignWinPlus");
                case DockDesign.Gnome: return L.T("DesignGnome");
                case DockDesign.Plasma: return L.T("DesignPlasma");
                case DockDesign.Cosmic: return L.T("DesignCosmic");
                case DockDesign.Unity: return L.T("DesignUnity");
                case DockDesign.Cinnamon: return L.T("DesignCinnamon");
                case DockDesign.Mate: return L.T("DesignMate");
                case DockDesign.Lxde: return L.T("DesignLxde");
                case DockDesign.Gnome2: return L.T("DesignGnome2");
                case DockDesign.Kde3: return L.T("DesignKde3");
                case DockDesign.Enlightenment: return L.T("DesignEnlightenment");
                case DockDesign.Cde: return L.T("DesignCde");
                case DockDesign.OpenWindows: return L.T("DesignOpenWindows");
                case DockDesign.Irix: return L.T("DesignIrix");
                case DockDesign.RiscOs: return L.T("DesignRiscOs");
                case DockDesign.Gem: return L.T("DesignGem");
                case DockDesign.Palm: return L.T("DesignPalm");
                case DockDesign.Symbian: return L.T("DesignSymbian");
                case DockDesign.WebOs: return L.T("DesignWebOs");
                case DockDesign.SkinPlayer: return L.T("DesignSkinPlayer");
                case DockDesign.Wood: return L.T("DesignWood");
                case DockDesign.Leather: return L.T("DesignLeather");
                case DockDesign.Paper: return L.T("DesignPaper");
                case DockDesign.Brass: return L.T("DesignBrass");
                case DockDesign.Steampunk: return L.T("DesignSteampunk");
                case DockDesign.Clockwork: return L.T("DesignClockwork");
                case DockDesign.Compass: return L.T("DesignCompass");
                case DockDesign.Vinyl: return L.T("DesignVinyl");
                case DockDesign.SciFi: return L.T("DesignSciFi");
                case DockDesign.NeonSign: return L.T("DesignNeonSign");
                case DockDesign.Arcade: return L.T("DesignArcade");
                case DockDesign.Tube: return L.T("DesignTube");
                case DockDesign.PixelArt: return L.T("DesignPixelArt");
                case DockDesign.Carnival: return L.T("DesignCarnival");
                case DockDesign.Rotary: return L.T("DesignRotary");
                case DockDesign.Lens: return L.T("DesignLens");
                case DockDesign.Speedo: return L.T("DesignSpeedo");
                case DockDesign.Vault: return L.T("DesignVault");
                case DockDesign.Radar: return L.T("DesignRadar");
                case DockDesign.Coffee: return L.T("DesignCoffee");
                case DockDesign.Roulette: return L.T("DesignRoulette");
                case DockDesign.Rim: return L.T("DesignRim");
                case DockDesign.Darts: return L.T("DesignDarts");
                case DockDesign.Disco: return L.T("DesignDisco");
                case DockDesign.Football: return L.T("DesignFootball");
                case DockDesign.Pizza: return L.T("DesignPizza");
                case DockDesign.Aurora: return L.T("DesignAurora");
                case DockDesign.Underwater: return L.T("DesignUnderwater");
                case DockDesign.Cologne: return L.T("DesignCologne");
                case DockDesign.Hamburg: return L.T("DesignHamburg");
                case DockDesign.Berlin: return L.T("DesignBerlin");
                case DockDesign.Munich: return L.T("DesignMunich");
                case DockDesign.Frankfurt: return L.T("DesignFrankfurt");
                case DockDesign.London: return L.T("DesignLondon");
                case DockDesign.Paris: return L.T("DesignParis");
                case DockDesign.NewYork: return L.T("DesignNewYork");
                case DockDesign.Tokyo: return L.T("DesignTokyo");
                case DockDesign.Sydney: return L.T("DesignSydney");
                case DockDesign.NorthSea: return L.T("DesignNorthSea");
                case DockDesign.Alps: return L.T("DesignAlps");
                case DockDesign.Sakura: return L.T("DesignSakura");
                case DockDesign.Autumn: return L.T("DesignAutumn");
                case DockDesign.Winter: return L.T("DesignWinter");
                case DockDesign.Lavender: return L.T("DesignLavender");
                case DockDesign.DosText: return L.T("DesignDosText");
                case DockDesign.WinNT4: return L.T("DesignWinNT4");
                case DockDesign.Android: return L.T("DesignAndroid");
                case DockDesign.ChromeOs: return L.T("DesignChromeOs");
                case DockDesign.Teletext: return L.T("DesignTeletext");
                case DockDesign.PocketPc: return L.T("DesignPocketPc");
                case DockDesign.Calculator: return L.T("DesignCalculator");
                case DockDesign.Cassette: return L.T("DesignCassette");
                case DockDesign.TubeRadio: return L.T("DesignTubeRadio");
                case DockDesign.Nixie: return L.T("DesignNixie");
                case DockDesign.Circuit: return L.T("DesignCircuit");
                case DockDesign.EPaper: return L.T("DesignEPaper");
                case DockDesign.StarChart: return L.T("DesignStarChart");
                case DockDesign.Marble: return L.T("DesignMarble");
                case DockDesign.StainedGlass: return L.T("DesignStainedGlass");
                case DockDesign.Porcelain: return L.T("DesignPorcelain");
                case DockDesign.Carbon: return L.T("DesignCarbon");
                case DockDesign.Denim: return L.T("DesignDenim");
                case DockDesign.Cork: return L.T("DesignCork");
                case DockDesign.Chalkboard: return L.T("DesignChalkboard");
                case DockDesign.Seventies: return L.T("DesignSeventies");
                case DockDesign.Blueprint: return L.T("DesignBlueprint");
                case DockDesign.ArtDeco: return L.T("DesignArtDeco");
                case DockDesign.Comic: return L.T("DesignComic");
                case DockDesign.Mosaic: return L.T("DesignMosaic");
                case DockDesign.Watercolor: return L.T("DesignWatercolor");
                case DockDesign.CrossStitch: return L.T("DesignCrossStitch");
                case DockDesign.Graffiti: return L.T("DesignGraffiti");
                case DockDesign.EasterEgg: return L.T("DesignEasterEgg");
                case DockDesign.Pumpkin: return L.T("DesignPumpkin");
                case DockDesign.Bauble: return L.T("DesignBauble");
                case DockDesign.NewYear: return L.T("DesignNewYear");
                case DockDesign.Pride: return L.T("DesignPride");
                case DockDesign.LiquidPhone: return L.T("DesignLiquidPhone");
                default: return L.T("DesignStandard");
            }
        }

        /// <summary>Platz, den ein Design außerhalb der Fläche braucht (Leuchten, Schatten).</summary>
        public static float Margin(DockDesign d) { d = OwnDesigns.BaseOf(d); return d == DockDesign.Standard || d == DockDesign.Flat ? 0 : 16; }

        /// <summary>Farben für die Dockfläche; Dialoge behalten die neutralen.</summary>
        public static Palette Colors(Palette p, DockDesign d)
        {
            if (!p.HighContrast && OwnDesigns.Of(d) is OwnDesign own) return OwnDesigns.Colors(own);
            d = OwnDesigns.BaseOf(d);
            if (IsXp(d) && !p.HighContrast) return Xp.Of(d).Dock();
            if (IsRetro(d) && !p.HighContrast) return Retro.Dock(d);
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
            if (OwnDesigns.Of(d) is OwnDesign own)
            {
                if (!own.BaseEdge) { OwnDesigns.Edge(g, own, r, s, 1); return; }
                if (own.Base == DockDesign.Standard) using (Pen rim = Line(p.Text, 40, Math.Max(1, s))) g.DrawEllipse(rim, r);
            }
            d = OwnDesigns.BaseOf(d);
            float line = Math.Max(1, s);
            if (IsRetro(d)) { Retro.Surface(g, d, r, p, line); return; }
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
                case DockDesign.LiquidPhone: // dünner und klarer, mit zwei Lichtpunkten wie auf einem Tropfen
                    Rim(g, r, p, s, 0.9f);
                    InEllipse(g, r, () =>
                    {
                        foreach (float at in new[] { 212f, 32f }) for (int i = 3; i >= 1; i--) using (Pen spark = Line(Color.White, 60, line * i * 2.2f)) { spark.StartCap = spark.EndCap = LineCap.Round; g.DrawArc(spark, Grow(r, -line * 4), at, 26); }
                        using (var low = new LinearGradientBrush(Grow(r, 1), Color.FromArgb(30, Color.White), Color.FromArgb(0, Color.White), 90f)) g.FillEllipse(low, r);
                    });
                    break;
                case DockDesign.Plex: case DockDesign.Slate: case DockDesign.Jade: Longhorn(g, d, r, p, line); break;
                case DockDesign.Luna:
                case DockDesign.LunaOlive:
                case DockDesign.LunaSilver:
                    // Verlauf der Taskleiste: helle Kante oben, darunter kurz dunkler, unten tiefes Blau
                    using (var bar = new LinearGradientBrush(Grow(r, 1), Color.White, Color.White, 90f) { InterpolationColors = new ColorBlend(6)
                    {
                        Positions = new[] { 0f, 0.05f, 0.13f, 0.30f, 0.86f, 1f },
                        Colors = new[] { Color.FromArgb(150, Color.White), Color.FromArgb(70, Color.White), Color.FromArgb(18, Color.Black), Color.FromArgb(0, Color.Black), Color.FromArgb(0, Color.Black), Color.FromArgb(95, 0, 0, 40) }
                    } }) g.FillEllipse(bar, r);
                    using (Pen edge = Line(Contrast.Mix(p.Back, Color.Black, 0.45f), 255, line)) g.DrawEllipse(edge, r);
                    using (Pen light = Line(Contrast.Mix(p.Back, Color.White, 0.55f), 210, line * 1.4f)) g.DrawEllipse(light, Grow(r, -line * 1.2f));
                    break;
                case DockDesign.Royale:
                case DockDesign.RoyaleNoir:
                case DockDesign.Zune:
                    InEllipse(g, r, () =>
                    {
                        // harte Glanzkante in der Mitte und ein Leuchten von unten
                        using (var gloss = new GraphicsPath())
                        {
                            gloss.AddRectangle(new RectangleF(r.X, r.Y, r.Width, r.Height * 0.36f));
                            gloss.AddEllipse(r.X - r.Width * 0.3f, r.Y + r.Height * 0.24f, r.Width * 1.6f, r.Height * 0.22f);
                            gloss.FillMode = FillMode.Winding;
                            using (var brush = new LinearGradientBrush(new RectangleF(r.X, r.Y - 1, r.Width, r.Height * 0.48f), Color.FromArgb(135, Color.White), Color.FromArgb(38, Color.White), 90f)) g.FillPath(brush, gloss);
                        }
                        using (var glow = new GraphicsPath())
                        {
                            glow.AddEllipse(r.X + r.Width * 0.05f, r.Y + r.Height * 0.62f, r.Width * 0.9f, r.Height * 0.76f);
                            using (var brush = new PathGradientBrush(glow) { CenterColor = Color.FromArgb(120, Contrast.Mix(p.Back, Color.White, 0.55f)), SurroundColors = new[] { Color.FromArgb(0, p.Back) } }) g.FillPath(brush, glow);
                        }
                    });
                    using (Pen edge = Line(Contrast.Mix(p.Back, Color.Black, 0.6f), 255, line)) g.DrawEllipse(edge, r);
                    using (Pen light = Line(Color.White, 120, line)) g.DrawEllipse(light, Grow(r, -line));
                    break;
            }
        }

        /// <summary>Im Stil der frühen Longhorn-Versionen: Plex weich und hellblau, Slate matt wie Schiefer, Jade als grünes Glas mit Lichtbögen.</summary>
        private static void Longhorn(Graphics g, DockDesign d, RectangleF r, Palette p, float line)
        {
            InEllipse(g, r, () =>
            {
                if (d == DockDesign.Plex)
                {
                    using (var bar = new LinearGradientBrush(Grow(r, 1), Color.White, Color.White, 90f) { InterpolationColors = new ColorBlend(5)
                    {
                        Positions = new[] { 0f, 0.08f, 0.46f, 0.52f, 1f },
                        Colors = new[] { Color.FromArgb(170, Color.White), Color.FromArgb(105, Color.White), Color.FromArgb(28, Color.White), Color.FromArgb(0, Color.White), Color.FromArgb(70, 10, 30, 70) }
                    } }) g.FillRectangle(bar, r);
                    using (var side = new LinearGradientBrush(Grow(r, 1), Color.FromArgb(75, 190, 225, 255), Color.FromArgb(0, 190, 225, 255), 0f)) g.FillRectangle(side, r);
                }
                else if (d == DockDesign.Slate)
                {
                    using (Pen grain = Line(Color.White, 9, line)) for (float y = r.Y; y < r.Bottom; y += 3 * line) g.DrawLine(grain, r.X, y, r.Right, y);
                    using (var top = new LinearGradientBrush(new RectangleF(r.X, r.Y - 1, r.Width, r.Height * 0.5f + 2), Color.FromArgb(82, Color.White), Color.FromArgb(24, Color.White), 90f)) g.FillRectangle(top, r.X, r.Y, r.Width, r.Height * 0.5f);
                    using (var low = new LinearGradientBrush(new RectangleF(r.X, r.Y + r.Height * 0.5f - 1, r.Width, r.Height * 0.5f + 2), Color.FromArgb(52, Color.Black), Color.FromArgb(0, Color.Black), 90f)) g.FillRectangle(low, r.X, r.Y + r.Height * 0.5f, r.Width, r.Height * 0.5f);
                }
                else
                {
                    Color light = Contrast.Mix(p.Accent, Color.White, 0.35f);
                    using (var tint = new LinearGradientBrush(Grow(r, 1), Color.FromArgb(120, 0x1F, 0xA8, 0x8E), Color.FromArgb(150, 0x06, 0x5A, 0x58), 90f)) g.FillRectangle(tint, r);
                    // drei weiche Lichtbögen quer durch das Glas
                    foreach (var arc in new[] { new { Y = 0.30f, H = 0.62f, A = 46 }, new { Y = 0.46f, H = 0.70f, A = 34 }, new { Y = 0.64f, H = 0.60f, A = 40 } })
                        for (int i = 5; i >= 1; i--) using (Pen soft = Line(light, arc.A / 5, line * i * 5f)) g.DrawArc(soft, r.X - r.Width * 0.35f, r.Y + r.Height * arc.Y, r.Width * 1.7f, r.Height * arc.H, 195, 120);
                    using (var glow = new GraphicsPath())
                    {
                        glow.AddEllipse(r.X, r.Y + r.Height * 0.55f, r.Width, r.Height * 0.85f);
                        using (var brush = new PathGradientBrush(glow) { CenterColor = Color.FromArgb(120, light), SurroundColors = new[] { Color.FromArgb(0, p.Accent) } }) g.FillPath(brush, glow);
                    }
                    using (var top = new LinearGradientBrush(new RectangleF(r.X, r.Y - 1, r.Width, r.Height * 0.34f), Color.FromArgb(95, Color.White), Color.FromArgb(0, Color.White), 90f)) g.FillRectangle(top, r.X, r.Y, r.Width, r.Height * 0.34f - 2);
                }
            });
            using (Pen edge = Line(Contrast.Mix(p.Back, Color.Black, d == DockDesign.Plex ? 0.42f : 0.62f), 255, line)) g.DrawEllipse(edge, r);
            using (Pen light = Line(d == DockDesign.Jade ? Contrast.Mix(p.Accent, Color.White, 0.5f) : Color.White, d == DockDesign.Slate ? 90 : 165, line)) g.DrawEllipse(light, Grow(r, -line));
        }

        /// <summary>Die Mitte über ihrer Grundfläche.</summary>
        public static void Hub(Graphics g, DockDesign d, float radius, Palette p, float s, bool filled)
        {
            var r = new RectangleF(-radius, -radius, radius * 2, radius * 2);
            if (OwnDesigns.Of(d) is OwnDesign own)
            {
                if (!own.BaseEdge) { OwnDesigns.Edge(g, own, r, s, 0.6f); return; }
                filled = true; // die Mitte hat ihre eigene Farbe
            }
            d = OwnDesigns.BaseOf(d);
            float line = Math.Max(1, s);
            if (IsRetro(d)) { Retro.HubFace(g, d, r, line, filled); return; }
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
                case DockDesign.Liquid: case DockDesign.LiquidPhone: Rim(g, r, p, s, 0.8f); return;
                case DockDesign.Luna: case DockDesign.LunaOlive: case DockDesign.LunaSilver:
                case DockDesign.Royale: case DockDesign.RoyaleNoir: case DockDesign.Zune:
                case DockDesign.Plex: case DockDesign.Slate: case DockDesign.Jade:
                    // Mitte in der Farbe des alten Startknopfs; bei Royale mit harter Glanzkante
                    bool luna = d <= DockDesign.LunaSilver;
                    Color button = Xp.Of(d).Button, bright = Contrast.Mix(button, Color.White, 0.42f), deep = Contrast.Mix(button, Color.Black, 0.18f);
                    if (!filled)
                        using (var body = new LinearGradientBrush(Grow(r, 1), Color.White, Color.White, 90f) { InterpolationColors = new ColorBlend(4)
                        {
                            Positions = new[] { 0f, luna ? 0.14f : 0.28f, luna ? 0.40f : 0.30f, 1f },
                            Colors = luna ? new[] { bright, Contrast.Mix(button, Color.White, 0.08f), button, deep } : new[] { bright, Contrast.Mix(button, Color.White, 0.14f), deep, button }
                        } }) g.FillEllipse(body, r);
                    using (Pen edge = Line(Contrast.Mix(button, Color.Black, 0.55f), 220, line)) g.DrawEllipse(edge, r);
                    using (Pen light = Line(Color.White, 95, line)) g.DrawEllipse(light, Grow(r, -line));
                    return;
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

        internal static void InEllipse(Graphics g, RectangleF r, Action draw)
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

    /// <summary>Farben im Stil von Windows XP: Dock, Mitte und Fenster gehören zusammen.</summary>
    internal sealed class Xp
    {
        public Color Back, Button, Accent, Window, Title, Border;

        private static Color C(int rgb) { return Palette.Rgb(rgb); }

        public static Xp Of(DockDesign d)
        {
            switch (d)
            {
                case DockDesign.LunaOlive: return new Xp { Back = C(0x66753F), Button = C(0xAE5324), Accent = C(0xFFC25A), Window = C(0xECE9D8), Title = C(0x7C8B52), Border = C(0x37620A) };
                case DockDesign.LunaSilver: return new Xp { Back = C(0xC6C7D8), Button = C(0x2C7C2C), Accent = C(0xB85C00), Window = C(0xE0DFE3), Title = C(0x77779A), Border = C(0x5B5B7A) };
                case DockDesign.Royale: return new Xp { Back = C(0x1B5CB4), Button = C(0x26782B), Accent = C(0xFFC24A), Window = C(0xEBE9ED), Title = C(0x2A5FB8), Border = C(0x335EA8) };
                case DockDesign.RoyaleNoir: return new Xp { Back = C(0x22222C), Button = C(0x26782B), Accent = C(0xFFA03C), Window = C(0xEBE9ED), Title = C(0x2B2B38), Border = C(0x44445A) };
                case DockDesign.Zune: return new Xp { Back = C(0x3A3633), Button = C(0xBE5208), Accent = C(0xFF9A3C), Window = C(0xEBE9E6), Title = C(0x3F3B38), Border = C(0x6A625C) };
                case DockDesign.Plex: return new Xp { Back = C(0x4F78A8), Button = C(0x2F5E96), Accent = C(0xFFD27A), Window = C(0xEDF3FA), Title = C(0x5E86B8), Border = C(0x5B7FA9) };
                case DockDesign.Slate: return new Xp { Back = C(0x46545A), Button = C(0x2E6F78), Accent = C(0x8FDCE2), Window = C(0xE9EDEE), Title = C(0x5F7278), Border = C(0x64777D) };
                case DockDesign.Jade: return new Xp { Back = C(0x0C4A48), Button = C(0x12766C), Accent = C(0x7FF0D0), Window = C(0xE8F3F0), Title = C(0x1B7A71), Border = C(0x2F8279) };
                default: return new Xp { Back = C(0x245BD8), Button = C(0x2C7C2C), Accent = C(0xFFB33C), Window = C(0xECE9D8), Title = C(0x0A56E0), Border = C(0x003C74) };
            }
        }

        internal static Palette Make(Color back, Color accent)
        {
            var p = new Palette { Dark = Contrast.Ratio(back, Color.White) >= Contrast.Ratio(back, Color.Black), Back = back, Accent = accent };
            p.Finish();
            return p;
        }

        public Palette Dock() { return Make(Back, Accent); }
        public Palette Hub() { return Make(Button, Accent); }

        /// <summary>Fenster waren unter XP immer hell, auch bei den dunklen Designs.</summary>
        public Palette Windows()
        {
            var p = new Palette { Back = Window, Control = Color.White, Accent = Title, Look = this };
            p.Finish();
            return p;
        }

        /// <summary>Zeichnet eine Schaltfläche komplett neu: heller Verlauf, dunkler Rand, orange unter der Maus.</summary>
        public void PaintButton(Button b, Graphics g)
        {
            bool over = b.Enabled && b.ClientRectangle.Contains(b.PointToClient(Cursor.Position)), down = over && b.Capture;
            var r = new RectangleF(0.5f, 0.5f, b.Width - 2, b.Height - 2);
            g.Clear(b.Parent?.BackColor ?? Window);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Color low = Contrast.Mix(Window, Color.White, 0.25f);
            using (GraphicsPath path = Round(r, 3))
            using (var fill = new LinearGradientBrush(Designs.Grow(r, 1), down ? low : Color.White, down ? Contrast.Mix(low, Color.Black, 0.06f) : low, 90f))
            using (var edge = new Pen(b.Enabled ? Border : Contrast.Mix(Window, Color.Black, 0.25f)))
            {
                g.FillPath(fill, path);
                bool standard = b.DialogResult == DialogResult.OK || b.Focused;
                if (over && !down || standard)
                    using (GraphicsPath ring = Round(Designs.Grow(r, -1.5f), 2))
                    using (var pen = new Pen(over && !down ? Color.FromArgb(0xF8, 0xB3, 0x3C) : Contrast.Mix(Title, Color.White, 0.45f), 2)) g.DrawPath(pen, ring);
                g.DrawPath(edge, path);
            }
            bool left = b.TextAlign == ContentAlignment.MiddleLeft;
            TextRenderer.DrawText(g, b.Text, b.Font, new Rectangle(left ? 6 : 2, 1, b.Width - (left ? 12 : 4), b.Height - 2), b.Enabled ? Color.Black : Color.FromArgb(0x80, 0x7F, 0x78),
                (left ? TextFormatFlags.Left : TextFormatFlags.HorizontalCenter) | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | (b.UseMnemonic ? 0 : TextFormatFlags.NoPrefix));
            if (b.Focused) ControlPaint.DrawFocusRectangle(g, Rectangle.Inflate(b.ClientRectangle, -4, -4));
        }

        private static GraphicsPath Round(RectangleF r, float c)
        {
            var p = new GraphicsPath(); float d = c * 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90); p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }
    }
}
