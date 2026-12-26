using System;
using GirAncora.Desktop.Models;
using SkiaSharp;

namespace GirAncora.Desktop.Services
{
    public sealed class DockPalette
    {
        public SKColor Surface { get; set; }
        public SKColor Surface2 { get; set; }
        public SKColor Border { get; set; }
        public SKColor Hub { get; set; }
        public SKColor HubBorder { get; set; }
        public SKColor Text { get; set; }
        public SKColor SubText { get; set; }
        public SKColor Accent { get; set; }
        public SKColor Plate { get; set; }
        public bool IsDark { get; set; }
        public bool IsGlass { get; set; }
        public bool IsRetro { get; set; }
        public bool Magnifies { get; set; }
    }

    /// <summary>Alle 24 Designs von GirAncora mit Farben, Transparenz und Verhalten.</summary>
    public static class DesignEngine
    {
        public static readonly DockDesign[] AllDesigns = (DockDesign[])Enum.GetValues(typeof(DockDesign));

        public static bool IsGlass(DockDesign d) => d is DockDesign.Windows11 or DockDesign.Aero or DockDesign.Liquid or DockDesign.Jade;
        public static bool IsXp(DockDesign d) => d >= DockDesign.Luna && d <= DockDesign.Jade;
        public static bool IsRetro(DockDesign d) => d >= DockDesign.Win31;
        public static bool Magnifies(DockDesign d) => d is DockDesign.Aqua or DockDesign.Liquid;
        public static float Zoom(DockDesign d) => Magnifies(d) ? 0.46f : 0.24f;
        public static float Margin(DockDesign d) => d is DockDesign.Standard or DockDesign.Flat ? 0f : 16f;

        public static int RecommendedTransparency(DockDesign d) => d switch
        {
            DockDesign.Windows11 => 35,
            DockDesign.Aero => 60,
            DockDesign.Flat => 0,
            DockDesign.Glow => 8,
            DockDesign.Aqua => 22,
            DockDesign.Liquid => 70,
            DockDesign.Jade => 35,
            DockDesign.MediaCenter => 8,
            _ => IsXp(d) || IsRetro(d) ? 0 : 10
        };

        public static string Name(DockDesign d) => d switch
        {
            DockDesign.Windows11 => L.T("DesignWindows11"),
            DockDesign.Aero => L.T("DesignAero"),
            DockDesign.Flat => L.T("DesignFlat"),
            DockDesign.Glow => L.T("DesignGlow"),
            DockDesign.Aqua => L.T("DesignAqua"),
            DockDesign.Liquid => L.T("DesignLiquid"),
            DockDesign.Luna => L.T("DesignLuna"),
            DockDesign.LunaOlive => L.T("DesignLunaOlive"),
            DockDesign.LunaSilver => L.T("DesignLunaSilver"),
            DockDesign.Royale => L.T("DesignRoyale"),
            DockDesign.RoyaleNoir => L.T("DesignRoyaleNoir"),
            DockDesign.Zune => L.T("DesignZune"),
            DockDesign.Plex => L.T("DesignPlex"),
            DockDesign.Slate => L.T("DesignSlate"),
            DockDesign.Jade => L.T("DesignJade"),
            DockDesign.Win31 => L.T("DesignWin31"),
            DockDesign.Win95 => L.T("DesignWin95"),
            DockDesign.Win2000 => L.T("DesignWin2000"),
            DockDesign.MediaCenter => L.T("DesignMediaCenter"),
            DockDesign.Platinum => L.T("DesignPlatinum"),
            DockDesign.BeOS => L.T("DesignBeOS"),
            DockDesign.NextStep => L.T("DesignNextStep"),
            DockDesign.Amiga => L.T("DesignAmiga"),
            _ => L.T("DesignStandard")
        };

        public static DockPalette Resolve(Settings s, DockDesign design, bool systemDark, uint systemAccentRgb)
        {
            bool dark = s.Theme == ThemeMode.Dark || (s.Theme == ThemeMode.System && systemDark);
            SKColor accent = s.Theme == ThemeMode.Custom ? FromRgb((uint)s.AccentColorRgb) : FromRgb(systemAccentRgb);
            SKColor baseBg = s.Theme == ThemeMode.Custom
                ? FromRgb((uint)s.BackColorRgb)
                : (dark ? new SKColor(27, 35, 48) : new SKColor(242, 245, 250));

            if (s.Theme == ThemeMode.Custom)
                dark = (baseBg.Red * 0.299 + baseBg.Green * 0.587 + baseBg.Blue * 0.114) < 128;

            var p = new DockPalette
            {
                Surface = baseBg,
                Surface2 = Shift(baseBg, dark ? 14 : -12),
                Border = dark ? new SKColor(255, 255, 255, 48) : new SKColor(0, 0, 0, 38),
                Hub = Shift(baseBg, dark ? 10 : -8),
                HubBorder = accent.WithAlpha(160),
                Text = dark ? new SKColor(244, 247, 252) : new SKColor(24, 28, 36),
                SubText = dark ? new SKColor(180, 192, 210) : new SKColor(85, 96, 112),
                Accent = accent,
                Plate = dark ? new SKColor(255, 255, 255, 22) : new SKColor(0, 0, 0, 14),
                IsDark = dark,
                IsGlass = IsGlass(design),
                IsRetro = IsRetro(design),
                Magnifies = Magnifies(design)
            };

            switch (design)
            {
                case DockDesign.Aero:
                    p.Surface = new SKColor(24, 62, 108); p.Surface2 = new SKColor(58, 128, 192);
                    p.Border = new SKColor(220, 242, 255, 190); p.Hub = new SKColor(18, 48, 86);
                    p.Text = SKColors.White; p.SubText = new SKColor(210, 232, 255); p.IsDark = true;
                    break;
                case DockDesign.Glow:
                    p.Surface = new SKColor(14, 18, 28); p.Surface2 = new SKColor(22, 30, 46);
                    p.Border = accent.WithAlpha(220); p.Hub = new SKColor(10, 14, 22);
                    p.Text = SKColors.White; p.SubText = new SKColor(180, 215, 255); p.IsDark = true;
                    break;
                case DockDesign.Aqua:
                    p.Surface = new SKColor(235, 242, 250); p.Surface2 = new SKColor(206, 220, 238);
                    p.Border = new SKColor(255, 255, 255, 210); p.Hub = new SKColor(220, 232, 248);
                    p.Text = new SKColor(24, 30, 42); p.SubText = new SKColor(72, 86, 104); p.IsDark = false;
                    break;
                case DockDesign.Liquid:
                    p.Surface = dark ? new SKColor(32, 38, 52) : new SKColor(248, 250, 255);
                    p.Surface2 = dark ? new SKColor(52, 62, 84) : new SKColor(228, 236, 248);
                    p.Border = new SKColor(255, 255, 255, 160);
                    break;
                case DockDesign.Luna:
                    p.Surface = new SKColor(36, 94, 218); p.Surface2 = new SKColor(19, 64, 174);
                    p.Hub = new SKColor(62, 166, 62); p.Border = new SKColor(135, 185, 255);
                    p.Text = SKColors.White; p.SubText = new SKColor(220, 235, 255); p.IsDark = true;
                    break;
                case DockDesign.LunaOlive:
                    p.Surface = new SKColor(138, 158, 104); p.Surface2 = new SKColor(108, 128, 78);
                    p.Hub = new SKColor(208, 122, 42); p.Border = new SKColor(222, 232, 198);
                    p.Text = SKColors.White; p.IsDark = true;
                    break;
                case DockDesign.LunaSilver:
                    p.Surface = new SKColor(206, 208, 220); p.Surface2 = new SKColor(172, 176, 194);
                    p.Hub = new SKColor(82, 148, 74); p.Text = new SKColor(26, 28, 36); p.IsDark = false;
                    break;
                case DockDesign.Royale:
                    p.Surface = new SKColor(34, 86, 184); p.Surface2 = new SKColor(18, 52, 134);
                    p.Hub = new SKColor(56, 152, 62); p.Text = SKColors.White; p.IsDark = true;
                    break;
                case DockDesign.RoyaleNoir:
                    p.Surface = new SKColor(38, 42, 50); p.Surface2 = new SKColor(20, 22, 28);
                    p.Hub = new SKColor(46, 52, 62); p.Accent = new SKColor(92, 166, 255); p.Text = SKColors.White; p.IsDark = true;
                    break;
                case DockDesign.Zune:
                    p.Surface = new SKColor(32, 32, 34); p.Surface2 = new SKColor(18, 18, 20);
                    p.Hub = new SKColor(232, 114, 24); p.Accent = new SKColor(238, 128, 36); p.Text = SKColors.White; p.IsDark = true;
                    break;
                case DockDesign.Plex:
                    p.Surface = new SKColor(68, 104, 178); p.Surface2 = new SKColor(44, 72, 136);
                    p.Hub = new SKColor(54, 88, 162); p.Text = SKColors.White; p.IsDark = true;
                    break;
                case DockDesign.Slate:
                    p.Surface = new SKColor(58, 66, 78); p.Surface2 = new SKColor(38, 44, 54);
                    p.Hub = new SKColor(44, 52, 64); p.Text = SKColors.White; p.IsDark = true;
                    break;
                case DockDesign.Jade:
                    p.Surface = new SKColor(196, 220, 212); p.Surface2 = new SKColor(156, 192, 182);
                    p.Hub = new SKColor(172, 204, 194); p.Text = new SKColor(24, 42, 38); p.IsDark = false;
                    break;
                case DockDesign.Win31:
                    p.Surface = new SKColor(192, 192, 192); p.Surface2 = new SKColor(192, 192, 192);
                    p.Hub = new SKColor(0, 0, 128); p.Border = SKColors.Black; p.Text = SKColors.Black; p.IsDark = false;
                    break;
                case DockDesign.Win95:
                case DockDesign.Win2000:
                    p.Surface = new SKColor(212, 208, 200); p.Surface2 = new SKColor(192, 192, 192);
                    p.Hub = new SKColor(10, 36, 106); p.Border = new SKColor(128, 128, 128); p.Text = SKColors.Black; p.IsDark = false;
                    break;
                case DockDesign.MediaCenter:
                    p.Surface = new SKColor(12, 54, 128); p.Surface2 = new SKColor(8, 28, 76);
                    p.Hub = new SKColor(24, 124, 62); p.Border = new SKColor(110, 190, 255); p.Text = SKColors.White; p.IsDark = true;
                    break;
                case DockDesign.Platinum:
                    p.Surface = new SKColor(221, 221, 221); p.Surface2 = new SKColor(200, 200, 200);
                    p.Hub = new SKColor(204, 204, 224); p.Border = new SKColor(110, 110, 110); p.Text = SKColors.Black; p.IsDark = false;
                    break;
                case DockDesign.BeOS:
                    p.Surface = new SKColor(216, 216, 216); p.Surface2 = new SKColor(198, 198, 198);
                    p.Hub = new SKColor(255, 203, 0); p.Border = new SKColor(120, 120, 120); p.Text = SKColors.Black; p.IsDark = false;
                    break;
                case DockDesign.NextStep:
                    p.Surface = new SKColor(170, 170, 170); p.Surface2 = new SKColor(136, 136, 136);
                    p.Hub = new SKColor(48, 48, 48); p.Border = SKColors.Black; p.Text = SKColors.Black; p.IsDark = false;
                    break;
                case DockDesign.Amiga:
                    p.Surface = new SKColor(0, 85, 170); p.Surface2 = new SKColor(0, 68, 140);
                    p.Hub = new SKColor(255, 136, 0); p.Border = SKColors.White; p.Text = SKColors.White; p.IsDark = true;
                    break;
            }
            return p;
        }

        private static SKColor FromRgb(uint rgb) =>
            new SKColor((byte)((rgb >> 16) & 0xFF), (byte)((rgb >> 8) & 0xFF), (byte)(rgb & 0xFF));

        private static SKColor Shift(SKColor c, int delta) =>
            new SKColor(
                (byte)Math.Clamp(c.Red + delta, 0, 255),
                (byte)Math.Clamp(c.Green + delta, 0, 255),
                (byte)Math.Clamp(c.Blue + delta, 0, 255),
                c.Alpha);
    }
}
