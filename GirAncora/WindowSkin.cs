using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace GirAncora
{
    /// <summary>Weich: rund mit Verlauf. Kante: Licht und Schatten der Neunziger. Fläche: eckig ohne Rand. Strich: Schwarz auf Weiß.</summary>
    internal enum SkinKind { Soft, Bevel, Flat, Mono }
    internal enum TitleArt { Plain, Stripes, Dots, Tab }

    /// <summary>Wie Fenster und Menüs zu einem Look aussehen. Beschriftung und Aufbau bleiben, nur das Bild ändert sich.</summary>
    internal sealed class WindowSkin
    {
        public SkinKind Kind;
        public TitleArt Art;
        public Color Back, TitleFrom, TitleTo, TitleText, Card, Line, Pill, Field, Light, Shade;
        public string FontName;
        public bool Dark;

        private static Color C(int rgb) { return Palette.Rgb(rgb); }

        /// <summary>null = Fenster bleiben modern.</summary>
        private static (SkinKind Kind, int Back, int Accent, int From, int To, TitleArt Art)? Table(DockDesign d)
        {
            const TitleArt no = TitleArt.Plain; const SkinKind soft = SkinKind.Soft, bevel = SkinKind.Bevel, flat = SkinKind.Flat, mono = SkinKind.Mono;
            switch (d)
            {
                case DockDesign.Win1: return (mono, 0xFFFFFF, 0x0000AA, 0x0000AA, 0x0000AA, no);
                case DockDesign.Win31: return (bevel, 0xC0C0C0, 0x000080, 0x000080, 0x000080, no);
                case DockDesign.Win95: return (bevel, 0xC0C0C0, 0x000080, 0x000080, 0x000080, no);
                case DockDesign.WinBob: return (soft, 0xF6E8CC, 0x9A3A1E, 0xC85A34, 0x8E3018, no);
                case DockDesign.WinPlus: return (bevel, 0xE0D4BC, 0x7A2E1C, 0x7A2E1C, 0xD89A3C, no);
                case DockDesign.Win2000: case DockDesign.WinMe: return (bevel, 0xD4D0C8, 0x0A246A, 0x0A246A, 0x8AB0DC, no);
                case DockDesign.MediaCenter: return (soft, 0x0C2C60, 0x8FD0FF, 0x1C62B8, 0x0A2F6B, no);
                case DockDesign.VistaBasic: return (soft, 0xF0F5FA, 0x2A5C9A, 0xDCE8F4, 0xB4CCE4, no);
                case DockDesign.Aero: return (soft, 0xF2F6FB, 0x1E62A8, 0xD8E8F8, 0x9CC0E4, no);
                case DockDesign.Win8: return (flat, 0xFFFFFF, 0x5133AB, 0x5133AB, 0x5133AB, no);
                case DockDesign.Win10: return (flat, 0x1F1F1F, 0x4CA6EA, 0x0063B1, 0x0063B1, no);
                case DockDesign.Phone7: return (flat, 0x000000, 0x1BA1E2, 0x000000, 0x000000, no);
                case DockDesign.Phone8: return (flat, 0x0A0A0A, 0x6A8DFF, 0x0050EF, 0x0050EF, no);
                case DockDesign.Aqua: return (soft, 0xF4F5F7, 0x1C66B8, 0xF6F6F6, 0xD6D8DC, TitleArt.Stripes);
                case DockDesign.BrushedMetal: return (soft, 0xD2D4D8, 0x24508C, 0xE8EAEC, 0xA9ADB2, no);
                case DockDesign.Platinum: return (bevel, 0xDDDDDD, 0x4A4AA8, 0xCCCCCC, 0xCCCCCC, TitleArt.Stripes);
                case DockDesign.Rhapsody: return (bevel, 0xD4D4D4, 0x3F5F9F, 0xC4C4C4, 0xC4C4C4, TitleArt.Stripes);
                case DockDesign.System7: return (mono, 0xFFFFFF, 0x333399, 0xFFFFFF, 0xFFFFFF, TitleArt.Stripes);
                case DockDesign.BeOS: return (bevel, 0xD8D8D8, 0x336698, 0xFFCB00, 0xFFCB00, TitleArt.Tab);
                case DockDesign.NextStep: return (bevel, 0xAAAAAA, 0x333333, 0x000000, 0x000000, no);
                case DockDesign.OS2: return (bevel, 0xCCCCCC, 0x006060, 0x007070, 0x007070, no);
                case DockDesign.Amiga: return (flat, 0x0055AA, 0xFF8800, 0xFFFFFF, 0xFFFFFF, no);
                case DockDesign.Synthwave: return (soft, 0x1A0B2E, 0xFF5CD6, 0x7A1E6E, 0x2C0B4A, no);
                case DockDesign.Gnome: return (soft, 0x242424, 0x78AEED, 0x303030, 0x303030, no);
                case DockDesign.Plasma: return (soft, 0xEFF0F1, 0x1F7AB0, 0xE3E5E7, 0xDCDEE0, no);
                case DockDesign.Cosmic: return (soft, 0x1B1B1B, 0x63D0DF, 0x1B1B1B, 0x1B1B1B, no);
                case DockDesign.Unity: return (soft, 0xF2F1F0, 0xB83A0E, 0x54524C, 0x3C3B37, no);
                case DockDesign.Cinnamon: return (soft, 0x2F343F, 0x9FCB74, 0x3E4552, 0x2F343F, no);
                case DockDesign.Mate: return (soft, 0xF2F1F0, 0x46701F, 0x5A8630, 0x3E641A, no);
                case DockDesign.Lxde: return (soft, 0xEEF0F2, 0x2C5C94, 0xE4E8EC, 0xB4BEC8, no);
                case DockDesign.Gnome2: return (soft, 0xF2EBE0, 0x8A4B10, 0xB0703C, 0x7A4818, no);
                case DockDesign.Kde3: return (soft, 0xEDF2F8, 0x25518F, 0x3E7CC8, 0x1E4C8C, no);
                case DockDesign.Enlightenment: return (soft, 0x2A2A2A, 0x5CB8FF, 0x4A4A4A, 0x1E1E1E, no);
                case DockDesign.Cde: return (bevel, 0xAEB2C3, 0x5E2A50, 0x5E2A50, 0x5E2A50, no);
                case DockDesign.OpenWindows: return (bevel, 0xCCCCCC, 0x3E3E8E, 0xB8B8B8, 0xB8B8B8, no);
                case DockDesign.Irix: return (bevel, 0xC4C4B8, 0x4A2A6A, 0x50647E, 0x50647E, no);
                case DockDesign.RiscOs: return (bevel, 0xDDDDDD, 0x004A99, 0xEEEEBB, 0xEEEEBB, no);
                case DockDesign.Gem: return (mono, 0xFFFFFF, 0x005000, 0xFFFFFF, 0xFFFFFF, TitleArt.Dots);
                case DockDesign.Palm: return (mono, 0xCCD8B6, 0x28321C, 0x28321C, 0x28321C, no);
                case DockDesign.Symbian: return (soft, 0x16335C, 0x9CC8FF, 0x3C76BC, 0x1E4A84, no);
                case DockDesign.WebOs: return (soft, 0x26282C, 0xA8B8CC, 0x3A3D44, 0x101114, no);
                case DockDesign.SkinPlayer: return (bevel, 0x2B2B40, 0x3CE83C, 0x4A4A70, 0x14141F, no);
                case DockDesign.Wood: return (soft, 0x5A3418, 0xF4CE94, 0x8A5426, 0x3E2210, no);
                case DockDesign.Leather: return (soft, 0x4A2214, 0xF0C890, 0x6E3824, 0x3A1A10, no);
                case DockDesign.Paper: return (mono, 0xF8F3E4, 0x2A4C8C, 0xF8F3E4, 0xF8F3E4, no);
                case DockDesign.Brass: return (soft, 0xF6ECD0, 0x6A4A10, 0xF8E4A4, 0xC49C48, no);
                case DockDesign.Steampunk: return (soft, 0x32221A, 0xE8B45C, 0x8A5424, 0x4E2C0E, no);
                case DockDesign.Clockwork: return (soft, 0xF6F3EA, 0x6A4A10, 0xEADCB4, 0xC8B078, no);
                case DockDesign.Compass: return (soft, 0x14304A, 0xF0CE80, 0x8A6A28, 0x5E4412, no);
                case DockDesign.Vinyl: return (soft, 0x181818, 0xE8C060, 0xB8281E, 0x7A140C, no);
                case DockDesign.SciFi: return (flat, 0x07131E, 0x46E0FF, 0x0C2A3C, 0x12465E, no);
                case DockDesign.NeonSign: return (soft, 0x1C1620, 0xFF7AB8, 0x5A1C40, 0x1A3A4C, no);
                case DockDesign.Arcade: return (flat, 0x12103A, 0xFFE04A, 0xC81E3C, 0xC81E3C, no);
                case DockDesign.Tube: return (flat, 0x06140A, 0x4CFF7C, 0x0E3018, 0x0E3018, no);
                case DockDesign.PixelArt: return (flat, 0xEAF5FD, 0x1E4C8C, 0x2E7424, 0x2E7424, no);
                case DockDesign.Carnival: return (soft, 0xFFFFFF, 0xB80E28, 0xC8102E, 0x9A0A20, no);
                default: return Scenes.Is(d) ? Scenes.Window(d) : null;
            }
        }

        /// <summary>Farben für Fenster und Menüs zu diesem Design; null = keine eigenen.</summary>
        public static Palette For(DockDesign design, bool dark)
        {
            design = OwnDesigns.BaseOf(design);
            if (dark && (design == DockDesign.Aero || design == DockDesign.Aqua)) return null; // beide gibt es auch dunkel, dann bleiben die dunklen Fenster
            if (!(Table(design) is var (kind, back, accent, from, to, art))) return null;
            Palette p = Xp.Make(C(back), C(accent));
            Color b = p.Back;
            var s = new WindowSkin
            {
                Kind = kind, Art = art, Back = b, Dark = p.Dark, TitleFrom = C(from), TitleTo = C(to),
                Card = kind == SkinKind.Soft ? Contrast.Mix(b, Color.White, p.Dark ? 0.05f : 0.45f) : b,
                Line = kind == SkinKind.Mono ? p.Text : Contrast.Mix(b, p.Text, p.Dark ? 0.24f : 0.22f),
                Pill = Contrast.Mix(b, p.Text, p.Dark ? 0.16f : 0.10f),
                Field = p.Dark ? Contrast.Mix(b, Color.Black, 0.30f) : kind == SkinKind.Mono ? b : Color.White,
                Light = Contrast.Mix(b, Color.White, p.Dark ? 0.34f : 0.85f), Shade = Contrast.Mix(b, Color.Black, p.Dark ? 0.55f : 0.42f)
            };
            Color middle = Contrast.Mix(s.TitleFrom, s.TitleTo, 0.35f);
            s.TitleText = Contrast.Ratio(middle, Color.White) >= Contrast.Ratio(middle, Color.Black) ? Color.White : Color.Black;
            if (design == DockDesign.Amiga) s.TitleText = C(0x0055AA);
            if (design == DockDesign.Win1 || design == DockDesign.Win31 || design == DockDesign.Win95 || design == DockDesign.WinPlus) s.FontName = "Microsoft Sans Serif";
            else if (design == DockDesign.Win2000 || design == DockDesign.WinMe) s.FontName = "Tahoma";
            p.Control = s.Field; p.Skin = s;
            return p;
        }

        /// <summary>Zeittypische Schrift, wenn Windows sie mitbringt; sonst die übliche.</summary>
        public static Font FontNow()
        {
            Font usual = SystemFonts.MessageBoxFont;
            string name = ThemedControls.Current?.Skin?.FontName;
            if (name == null) return usual;
            var font = new Font(name, usual.SizeInPoints, GraphicsUnit.Point);
            if (font.Name.Equals(name, StringComparison.OrdinalIgnoreCase)) return font;
            font.Dispose();
            return usual;
        }

        // ------------------------------------------------------------------ Zeichnen

        /// <summary>Licht oben links, Schatten unten rechts; eingedrückt umgekehrt.</summary>
        public void Edge(Graphics g, Rectangle r, bool sunken, int px)
        {
            SmoothingMode before = g.SmoothingMode; g.SmoothingMode = SmoothingMode.None;
            using (var light = new SolidBrush(sunken ? Shade : Light)) using (var dark = new SolidBrush(sunken ? Light : Contrast.Mix(Shade, Color.Black, 0.45f))) using (var mid = new SolidBrush(sunken ? Contrast.Mix(Shade, Color.Black, 0.45f) : Shade))
            {
                g.FillRectangle(light, r.X, r.Y, r.Width, px); g.FillRectangle(light, r.X, r.Y, px, r.Height);
                g.FillRectangle(dark, r.X, r.Bottom - px, r.Width, px); g.FillRectangle(dark, r.Right - px, r.Y, px, r.Height);
                if (sunken) { g.FillRectangle(mid, r.X + px, r.Y + px, r.Width - 3 * px, px); g.FillRectangle(mid, r.X + px, r.Y + px, px, r.Height - 3 * px); }
                else { g.FillRectangle(mid, r.X + px, r.Bottom - 2 * px, r.Width - 2 * px, px); g.FillRectangle(mid, r.Right - 2 * px, r.Y + px, px, r.Height - 2 * px); }
            }
            g.SmoothingMode = before;
        }

        /// <summary>Fläche einer Schaltfläche; liefert die Farbe der Schrift.</summary>
        public Color Button(Graphics g, Rectangle r, int px, Palette p, bool primary, bool hot, bool down, bool chosen, bool enabled, bool focus)
        {
            Color text = p.Text;
            switch (Kind)
            {
                case SkinKind.Bevel:
                    using (var b = new SolidBrush(chosen ? Contrast.Mix(Back, Light, 0.55f) : Back)) g.FillRectangle(b, r);
                    if (primary || focus) { using (var b = new SolidBrush(p.Text)) g.FillRectangle(b, r); r.Inflate(-px, -px); using (var b = new SolidBrush(Back)) g.FillRectangle(b, r); }
                    Edge(g, r, down || chosen, px);
                    break;
                case SkinKind.Mono:
                {
                    Color fill = down || chosen ? p.Text : hot ? Contrast.Mix(Back, p.Text, 0.12f) : Back;
                    if (down || chosen) text = Back;
                    Modern.Box(g, r, px * 6, fill, p.Text);
                    if (primary) using (GraphicsPath path = Modern.Round(new Rectangle(r.X + px, r.Y + px, r.Width - 1 - 2 * px, r.Height - 1 - 2 * px), px * 5)) using (var pen = new Pen(p.Text, 2 * px)) g.DrawPath(pen, path);
                    else if (focus) using (GraphicsPath path = Modern.Round(new Rectangle(r.X + 3 * px, r.Y + 3 * px, r.Width - 1 - 6 * px, r.Height - 1 - 6 * px), px * 4)) using (var pen = new Pen(text, px) { DashStyle = DashStyle.Dot }) g.DrawPath(pen, path);
                    break;
                }
                case SkinKind.Flat:
                {
                    Color fill = primary || chosen ? p.Accent : Pill;
                    if (hot) fill = Contrast.Mix(fill, p.Text, 0.18f);
                    if (primary || chosen) text = Contrast.Ensure(p.OnAccent, fill, p.Text, Contrast.Text);
                    using (var b = new SolidBrush(fill)) g.FillRectangle(b, r);
                    if (focus) using (var pen = new Pen(p.Text, 2 * px)) g.DrawRectangle(pen, r.X + px, r.Y + px, r.Width - 2 * px, r.Height - 2 * px);
                    break;
                }
                default:
                {
                    Color main = primary || chosen ? p.Accent : Contrast.Mix(Back, Dark ? Color.White : Color.Black, Dark ? 0.10f : 0.05f);
                    if (hot) main = Contrast.Mix(main, primary || chosen ? p.Text : p.Accent, 0.14f);
                    Color high = Contrast.Mix(main, Color.White, primary || chosen ? 0.10f : Dark ? 0.10f : 0.75f);
                    if (primary || chosen) text = p.OnAccent;
                    var path2 = new Rectangle(r.X, r.Y, r.Width - 1, r.Height - 1);
                    using (GraphicsPath path = Modern.Round(path2, px * 6))
                    {
                        using (var b = new LinearGradientBrush(new Rectangle(r.X, r.Y - 1, Math.Max(1, r.Width), r.Height + 2), down ? main : high, down ? high : main, 90f)) g.FillPath(b, path);
                        using (var pen = new Pen(focus ? p.Accent : Contrast.Mix(main, p.Text, 0.30f), focus ? 2 * px : px)) g.DrawPath(pen, path);
                    }
                    break;
                }
            }
            return enabled ? text : Contrast.Mix(primary && Kind != SkinKind.Bevel && Kind != SkinKind.Mono ? p.Accent : Back, text, 0.45f);
        }

        /// <summary>Kästchen mit Haken oder Kreuz; Fläche und Weich behalten den Schalter.</summary>
        public bool Check(Graphics g, Rectangle r, int px, Palette p, bool on, bool enabled)
        {
            if (Kind != SkinKind.Bevel && Kind != SkinKind.Mono) return false;
            Color ink = enabled ? p.Text : Contrast.Mix(Back, p.Text, 0.45f);
            using (var b = new SolidBrush(enabled ? Field : Back)) g.FillRectangle(b, r);
            if (Kind == SkinKind.Bevel) Edge(g, r, true, px);
            else { SmoothingMode before = g.SmoothingMode; g.SmoothingMode = SmoothingMode.None; using (var pen = new Pen(ink, px)) g.DrawRectangle(pen, r.X, r.Y, r.Width - px, r.Height - px); g.SmoothingMode = before; }
            if (!on) return true;
            using (var pen = new Pen(ink, px * (Kind == SkinKind.Mono ? 1.3f : 2.1f)))
                if (Kind == SkinKind.Mono) { g.DrawLine(pen, r.X, r.Y, r.Right - px, r.Bottom - px); g.DrawLine(pen, r.X, r.Bottom - px, r.Right - px, r.Y); }
                else g.DrawLines(pen, new[] { new PointF(r.X + r.Width * 0.25f, r.Y + r.Height * 0.48f), new PointF(r.X + r.Width * 0.43f, r.Y + r.Height * 0.67f), new PointF(r.X + r.Width * 0.76f, r.Y + r.Height * 0.30f) });
            return true;
        }

        public void Title(Graphics g, Rectangle r, int px, int textFrom, int textTo)
        {
            if (Art == TitleArt.Tab)
            {
                using (var b = new SolidBrush(Back)) g.FillRectangle(b, r);
                r.Width = Math.Min(r.Width, textTo + 14 * px);
            }
            if (r.Width < 1 || r.Height < 1) return;
            float turn = Kind == SkinKind.Bevel ? 0 : 90; // in den Neunzigern lief der Verlauf nach rechts
            using (var b = new LinearGradientBrush(new Rectangle(r.X - 1, r.Y - 1, r.Width + 2, r.Height + 2), TitleFrom, TitleTo, turn)) g.FillRectangle(b, r);
            SmoothingMode before = g.SmoothingMode; g.SmoothingMode = SmoothingMode.None;
            if (Art == TitleArt.Stripes)
                using (var line = new SolidBrush(Kind == SkinKind.Soft ? Color.FromArgb(14, 0, 0, 0) : Kind == SkinKind.Mono ? Color.Black : Contrast.Mix(TitleFrom, Color.Black, 0.30f)))
                    for (int y = r.Y + 8 * px; y < r.Bottom - 8 * px; y += Kind == SkinKind.Soft ? 2 * px : 4 * px)
                        if (Kind == SkinKind.Soft) g.FillRectangle(line, r.X, y, r.Width, px);
                        else { g.FillRectangle(line, r.X + 6 * px, y, textFrom - 12 * px - r.X, px); if (textTo + 8 * px < r.Right - 6 * px) g.FillRectangle(line, textTo + 8 * px, y, r.Right - 6 * px - textTo - 8 * px, px); }
            if (Art == TitleArt.Dots)
                using (var dots = new HatchBrush(HatchStyle.Percent25, Color.FromArgb(0, 140, 0), TitleFrom)) { g.FillRectangle(dots, r); using (var free = new SolidBrush(TitleFrom)) g.FillRectangle(free, textFrom - 8 * px, r.Y, textTo - textFrom + 16 * px, r.Height); }
            if (Kind == SkinKind.Bevel) Edge(g, r, false, px);
            g.SmoothingMode = before;
        }
    }
}
