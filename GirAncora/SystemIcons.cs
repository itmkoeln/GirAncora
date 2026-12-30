using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace GirAncora
{
    /// <summary>Auto folgt der Windows-Version.</summary>
    public enum SystemIconStyle { Auto, Windows7, Windows8, Windows10, Windows11,
        Windows1, Windows3, Windows95, Windows2000, WindowsXp, Phone, System7, Platinum, Aqua, LiquidGlass, NextStep, BeOS, Os2, Amiga, Neon, Brass, Sketch, Phosphor, Chalk }

    /// <summary>
    /// Eigene Symbole für Systemaktionen in der Art der jeweiligen Windows-Version (ältere und andere Systeme: StyleIcons):
    /// 7 glänzend, 8 kräftige Kacheln, 10 dünne Linien auf Akzentfarbe, 11 weiche Verläufe.
    /// Alles selbst gezeichnet; es sind keine Symbole von Microsoft enthalten.
    /// </summary>
    internal static class SystemIcons
    {
        public static SystemIconStyle StyleFor(Settings s, DockDesign design)
        {
            if (s.SystemIcons != SystemIconStyle.Auto) return s.SystemIcons;
            design = OwnDesigns.BaseOf(design);
            switch (design)
            {
                case DockDesign.Aero: case DockDesign.MediaCenter: case DockDesign.VistaBasic: return SystemIconStyle.Windows7;
                case DockDesign.Win8: return SystemIconStyle.Windows8;
                case DockDesign.Win10: return SystemIconStyle.Windows10;
                case DockDesign.Windows11: return SystemIconStyle.Windows11;
                case DockDesign.Phone7: case DockDesign.Phone8: return SystemIconStyle.Phone;
                case DockDesign.Win1: return SystemIconStyle.Windows1;
                case DockDesign.Win31: return SystemIconStyle.Windows3;
                case DockDesign.Win95: return SystemIconStyle.Windows95;
                case DockDesign.Win2000: return SystemIconStyle.Windows2000;
                case DockDesign.System7: return SystemIconStyle.System7;
                case DockDesign.Platinum: case DockDesign.Rhapsody: return SystemIconStyle.Platinum;
                case DockDesign.Aqua: case DockDesign.BrushedMetal: return SystemIconStyle.Aqua;
                case DockDesign.Liquid: case DockDesign.LiquidPhone: return SystemIconStyle.LiquidGlass;
                case DockDesign.NextStep: return SystemIconStyle.NextStep;
                case DockDesign.BeOS: return SystemIconStyle.BeOS;
                case DockDesign.OS2: return SystemIconStyle.Os2;
                case DockDesign.Amiga: return SystemIconStyle.Amiga;
                case DockDesign.Synthwave: return SystemIconStyle.Neon;
            }
            if (MoreLooks.Is(design)) return MoreLooks.Icons(design);
            if (Scenes.Is(design)) return Scenes.Icons(design);
            if (Designs.IsXp(design)) return SystemIconStyle.WindowsXp;
            return Environment.OSVersion.Version.Build >= 22000 ? SystemIconStyle.Windows11 : SystemIconStyle.Windows10;
        }

        /// <summary>Zeichen für Rechenergebnisse in der Suche.</summary>
        public const string Answer = "=";

        private static GraphicsPath GlossRound() { var p = new GraphicsPath(); p.AddEllipse(18, 7, 64, 42); return p; }

        /// <summary>Buchstaben statt eines Zeichens: "Letter:AB|Schlüssel"; der Schlüssel bestimmt die Farbe.</summary>
        public const string Letter = "Letter:";
        private static readonly int[] LetterColors = { 0x2B6CC4, 0x8A3FC0, 0x1E7B90, 0xB2456E, 0x3A6E5A, 0xB05A1E, 0x5B50C0, 0x2F7F46, 0x9C2F3B, 0x4A627A };

        internal static Color Base(string action)
        {
            if (action != null && action.StartsWith(Letter, StringComparison.Ordinal)) { int sum = 0; foreach (char c in action.Substring(action.IndexOf('|') + 1)) sum = sum * 31 + c & 0xFFFFFF; return Color.FromArgb(255, Color.FromArgb(LetterColors[sum % LetterColors.Length])); }
            if (Gadgets.Of(action) is Gadget gadget) return Color.FromArgb(255, Color.FromArgb(gadget.Rgb));
            switch (action ?? "")
            {
                case SystemActions.Shutdown: return Color.FromArgb(0xC4, 0x31, 0x2B);
                case SystemActions.Restart: return Color.FromArgb(0xD8, 0x6A, 0x0A);
                case SystemActions.SignOut: return Color.FromArgb(0xB0, 0x82, 0x00);
                case SystemActions.Lock: return Color.FromArgb(0x2B, 0x6C, 0xC4);
                case SystemActions.RecycleBin: return Color.FromArgb(0x4C, 0x7F, 0x8C);
                case SystemActions.Screenshot: return Color.FromArgb(0x8A, 0x3F, 0xC0);
                case SystemActions.PlayPause: case SystemActions.NextTrack: case SystemActions.PreviousTrack: return Color.FromArgb(0xC2, 0x2F, 0x78);
                case Answer: return Color.FromArgb(0x5B, 0x4B, 0xC4);
                case Helpers.Timer: return Color.FromArgb(0xC2, 0x50, 0x1A);
                case Helpers.Notes: return Color.FromArgb(0xA8, 0x7D, 0x00);
                case Helpers.Picker: return Color.FromArgb(0xA0, 0x35, 0xA8);
                case Helpers.Tasks: return Color.FromArgb(0x2A, 0x86, 0x4E);
                case Helpers.Ruler: return Color.FromArgb(0x1E, 0x7B, 0xA0);
                case ServersForm.Action: return Color.FromArgb(0x2B, 0x5C, 0xA8);
                case Shelf.Action: return Color.FromArgb(0x9A, 0x5B, 0x1E);
                case DownloadList.Action: return Color.FromArgb(0x1E, 0x7A, 0x8C);
                case MostUsed.Action: return Color.FromArgb(0xB8, 0x4A, 0x62);
                case Projects.Action: return Color.FromArgb(0x3A, 0x6E, 0x5A);
                case Bookmarks.Action: return Color.FromArgb(0x2C, 0x6A, 0xB8);
                case string printer when Printers.Is(printer): return Color.FromArgb(0x55, 0x60, 0x70);
                case Countdown.Empty: return Color.FromArgb(0xA8, 0x3A, 0x7A);
                case SysLoad.Action: return Color.FromArgb(0x2F, 0x6F, 0xC0);
                case Batteries.Action: return Color.FromArgb(0x2E, 0x8B, 0x57);
                case WorldClock.Action: return Color.FromArgb(0x1F, 0x7F, 0x9C);
                case Quiet.Action: return Color.FromArgb(0x5B, 0x50, 0xC0);
                case Pomodoro.Action: return Color.FromArgb(0xC2, 0x3B, 0x2E);
                case WindowSwap.Action: return Color.FromArgb(0x3A, 0x5F, 0xCD);
                case ScreenDimmer.Action: return Color.FromArgb(0x4A, 0x50, 0x60);
                case Brightness.Action: return Color.FromArgb(0xC0, 0x85, 0x00);
                case "App:Browser": case "App:Remote": return Color.FromArgb(0x25, 0x6F, 0xC8);
                case "App:Mail": case "App:Folder": case string folder when folder.StartsWith("Folder:", StringComparison.Ordinal): return Color.FromArgb(0xB4, 0x7E, 0x00);
                case "App:Text": case "App:Cloud": return Color.FromArgb(0x3A, 0x68, 0xB8);
                case "App:Table": return Color.FromArgb(0x1F, 0x80, 0x4C);
                case "App:Slides": case "App:Video": return Color.FromArgb(0xC2, 0x4A, 0x22);
                case "App:Terminal": return Color.FromArgb(0x3C, 0x44, 0x50);
                case "App:Code": case "App:Chat": return Color.FromArgb(0x5C, 0x4C, 0xBC);
                case "File:Other": case "File:Setup": case "App:Calc": case "App:Settings": return Color.FromArgb(0x5A, 0x66, 0x78);
                case "App:Music": return Color.FromArgb(0xC2, 0x2F, 0x78);
                case "App:Image": return Color.FromArgb(0x1E, 0x7B, 0x90);
                case "App:Game": return Color.FromArgb(0x8A, 0x3F, 0xC0);
                case "File:Archive": case "App:Key": return Color.FromArgb(0x9A, 0x6A, 0x10);
                case "App:Store": return Color.FromArgb(0x1C, 0x78, 0xA8);
                case Drives.Ring: return Color.FromArgb(0x4A, 0x62, 0x7A);
                case string drive when drive.StartsWith("DriveKind:", StringComparison.Ordinal): return drive.EndsWith("Network", StringComparison.Ordinal) ? Color.FromArgb(0x1E, 0x7B, 0xA0) : drive.EndsWith("Usb", StringComparison.Ordinal) || drive.EndsWith("Card", StringComparison.Ordinal) ? Color.FromArgb(0x2A, 0x86, 0x4E) : drive.EndsWith("Fixed", StringComparison.Ordinal) ? Color.FromArgb(0x5A, 0x66, 0x78) : Color.FromArgb(0x7A, 0x4F, 0xB0);
                case string layout when Layouts.Is(layout): return Color.FromArgb(0x3A, 0x5F, 0xCD);
                default: return action.StartsWith(WindowsSettings.Prefix, StringComparison.Ordinal) ? Color.FromArgb(0x5A, 0x66, 0x78) : Color.FromArgb(0x1F, 0x86, 0x5A); // sonst Lautstärke
            }
        }

        public static void Draw(Graphics g, string action, SystemIconStyle style, RectangleF box, Color accent, float opacity, Color? own = null, string letter = null)
        {
            if (style > SystemIconStyle.Windows11) { StyleIcons.Draw(g, action, style, box, accent, opacity, own ?? Base(action), letter); return; }
            GraphicsState state = g.Save();
            float u = box.Width / 100f;
            g.TranslateTransform(box.X, box.Y);
            g.ScaleTransform(u, u);
            int a = (int)(255 * opacity);
            Color color = own ?? Base(action), white = Color.FromArgb(a, Color.White);
            Color Tone(Color to, float t) => Color.FromArgb(a, Contrast.Mix(color, to, t));
            float line = 7, bold = 1;
            var tile = new RectangleF(4, 4, 92, 92);
            switch (style)
            {
                case SystemIconStyle.Windows7:
                {
                    line = 7.5f;
                    using (GraphicsPath path = IconShapes.Path(tile, 17))
                    {
                        using (var shadow = new SolidBrush(Color.FromArgb(a / 5, Color.Black))) { g.TranslateTransform(0, 3); g.FillPath(shadow, path); g.TranslateTransform(0, -3); }
                        using (var fill = new LinearGradientBrush(new RectangleF(0, 0, 100, 101), Tone(Color.White, 0.30f), Tone(Color.Black, 0.38f), 90f)) g.FillPath(fill, path);
                        // Lichtschein von unten und Glanzkante auf der oberen Hälfte
                        using (var glow = new GraphicsPath())
                        {
                            glow.AddEllipse(8, 52, 84, 70);
                            using (var brush = new PathGradientBrush(glow) { CenterColor = Color.FromArgb(a * 2 / 3, Contrast.Mix(color, Color.White, 0.55f)), SurroundColors = new[] { Color.FromArgb(0, color) } })
                            { Region old = g.Clip; g.SetClip(path, CombineMode.Intersect); g.FillPath(brush, glow); g.Clip = old; }
                        }
                        using (GraphicsPath gloss = IconShapes.Current == IconShape.Circle ? GlossRound() : Gloss(new RectangleF(7, 6.5f, 86, 42), 15))
                        using (var brush = new LinearGradientBrush(new RectangleF(0, 4, 100, 48), Color.FromArgb(a * 7 / 10, Color.White), Color.FromArgb(a / 9, Color.White), 90f)) g.FillPath(brush, gloss);
                        using (var edge = new Pen(Tone(Color.Black, 0.55f), 2)) g.DrawPath(edge, path);
                        using (GraphicsPath inner = IconShapes.Path(new RectangleF(6, 6, 88, 88), 15))
                        using (var light = new Pen(Color.FromArgb(a / 2, Color.White), 1.6f)) g.DrawPath(light, inner);
                    }
                    break;
                }
                case SystemIconStyle.Windows8:
                    line = 9; bold = 1.12f;
                    using (var fill = new SolidBrush(Tone(Color.White, 0.04f))) using (GraphicsPath path = IconShapes.Path(tile, 0)) g.FillPath(fill, path);
                    break;
                case SystemIconStyle.Windows10:
                    line = 4.2f;
                    // auf hellen Akzentfarben dunkel genug für das weiße Zeichen
                    using (var fill = new SolidBrush(Color.FromArgb(a, Contrast.Ensure(accent, Color.White, Color.Black, Contrast.Text)))) using (GraphicsPath path = IconShapes.Path(tile, 0)) g.FillPath(fill, path);
                    break;
                default:
                    using (GraphicsPath path = IconShapes.Path(tile, 23))
                    {
                        using (var fill = new LinearGradientBrush(new RectangleF(0, 0, 101, 101), Tone(Color.White, 0.22f), Tone(Color.Black, 0.12f), 55f)) g.FillPath(fill, path);
                        using (var edge = new Pen(Color.FromArgb(a / 5, Color.White), 1.5f)) g.DrawPath(edge, path);
                    }
                    break;
            }
            g.TranslateTransform(50, 50);
            g.ScaleTransform(bold, bold);
            LineCap cap = style == SystemIconStyle.Windows8 || style == SystemIconStyle.Windows10 ? LineCap.Flat : LineCap.Round;
            void Sign(Color ink, bool outline)
            {
                if (action != null) { Glyph(g, action, ink, line, cap, outline); return; }
                using (GraphicsPath path = StyleIcons.Letter(letter, 54)) using (var brush = new SolidBrush(ink)) g.FillPath(brush, path);
            }
            if (style == SystemIconStyle.Windows7)
            {
                g.TranslateTransform(0, 2.2f);
                Sign(Color.FromArgb(a * 2 / 5, Color.Black), false);
                g.TranslateTransform(0, -2.2f);
            }
            Sign(white, style == SystemIconStyle.Windows10);
            g.Restore(state);
        }

        /// <summary>Zeichen um den Nullpunkt, etwa -27 bis 27. outline: Flächen nur als Umriss.</summary>
        internal static void Glyph(Graphics g, string action, Color color, float line, LineCap cap, bool outline) { Glyph(new DirectInk(g), action, color, line, cap, outline); }

        internal static void Glyph(GlyphInk g, string action, Color color, float line, LineCap cap, bool outline)
        {
            using (var pen = new Pen(color, line) { StartCap = cap, EndCap = cap, LineJoin = cap == LineCap.Round ? LineJoin.Round : LineJoin.Miter })
            using (var brush = new SolidBrush(color))
            {
                void Shape(params PointF[] p) { if (outline) g.DrawPolygon(pen, p); else { g.FillPolygon(brush, p); if (cap == LineCap.Round) using (var soft = new Pen(color, 3) { LineJoin = LineJoin.Round }) g.DrawPolygon(soft, p); } }
                PointF P(float x, float y) => new PointF(x, y);
                void Speaker() { Shape(P(-27, -8), P(-17, -8), P(-4, -20), P(-4, 20), P(-17, 8), P(-27, 8)); }
                if (Gadgets.Of(action) is Gadget gadget) { gadget.Draw(g, pen, brush); return; }
                if (action != null && action.StartsWith(Letter, StringComparison.Ordinal))
                {
                    using (var path = new GraphicsPath()) using (FontFamily family = SystemFonts.MessageBoxFont.FontFamily)
                    {
                        path.AddString(action.Substring(Letter.Length).Split('|')[0], family, (int)FontStyle.Bold, 60, PointF.Empty, StringFormat.GenericTypographic);
                        RectangleF b = path.GetBounds(); if (b.Width <= 0) return;
                        float k = Math.Min(1, 58 / Math.Max(b.Width, b.Height));
                        using (var m = new Matrix(k, 0, 0, k, -(b.X + b.Width / 2) * k, -(b.Y + b.Height / 2) * k)) path.Transform(m);
                        g.FillPath(brush, path);
                    }
                    return;
                }
                switch (action)
                {
                    case "Plus": g.DrawLine(pen, -22, 0, 22, 0); g.DrawLine(pen, 0, -22, 0, 22); break;
                    case "Minus": g.DrawLine(pen, -22, 0, 22, 0); break;
                    case SystemActions.Shutdown:
                        g.DrawArc(pen, -22, -19, 44, 44, -58, 296);
                        g.DrawLine(pen, 0, -28, 0, 0);
                        break;
                    case SystemActions.Restart:
                        g.DrawArc(pen, -22, -21, 44, 44, -20, 290);
                        g.FillPolygon(brush, new[] { P(11, -8), P(30, -8), P(24, -27) });
                        break;
                    case SystemActions.SignOut:
                        g.DrawLines(pen, new[] { P(-2, -24), P(-24, -24), P(-24, 24), P(-2, 24) });
                        g.DrawLine(pen, -9, 0, 22, 0);
                        g.DrawLines(pen, new[] { P(12, -13), P(25, 0), P(12, 13) });
                        break;
                    case SystemActions.Lock:
                        g.DrawArc(pen, -13, -28, 26, 28, 180, 180);
                        g.DrawLine(pen, -13, -15, -13, -4); g.DrawLine(pen, 13, -15, 13, -4);
                        if (outline) g.DrawRectangle(pen, -21, -4, 42, 28);
                        else using (GraphicsPath body = Round(new RectangleF(-22, -5, 44, 31), cap == LineCap.Round ? 6 : 0.1f)) g.FillPath(brush, body);
                        break;
                    case SystemActions.VolumeUp:
                        Speaker(); g.DrawLine(pen, 7, 0, 29, 0); g.DrawLine(pen, 18, -11, 18, 11); break;
                    case SystemActions.VolumeDown:
                        Speaker(); g.DrawLine(pen, 7, 0, 29, 0); break;
                    case SystemActions.Mute:
                        Speaker(); g.DrawLine(pen, 9, -9, 27, 9); g.DrawLine(pen, 9, 9, 27, -9); break;
                    case SystemActions.PlayPause:
                        Shape(P(-26, -19), P(2, 0), P(-26, 19));
                        g.DrawLine(pen, 12, -20, 12, 20); g.DrawLine(pen, 25, -20, 25, 20); break;
                    case SystemActions.NextTrack:
                        Shape(P(-26, -18), P(-2, 0), P(-26, 18)); Shape(P(-4, -18), P(20, 0), P(-4, 18)); g.DrawLine(pen, 25, -19, 25, 19); break;
                    case SystemActions.PreviousTrack:
                        Shape(P(26, -18), P(2, 0), P(26, 18)); Shape(P(4, -18), P(-20, 0), P(4, 18)); g.DrawLine(pen, -25, -19, -25, 19); break;
                    case SystemActions.RecycleBin:
                        g.DrawLine(pen, -25, -17, 25, -17);
                        g.DrawLines(pen, new[] { P(-9, -18), P(-7, -27), P(7, -27), P(9, -18) });
                        g.DrawPolygon(pen, new[] { P(-19, -17), P(-15, 27), P(15, 27), P(19, -17) });
                        using (var thin = new Pen(color, line * 0.72f) { StartCap = cap, EndCap = cap }) { g.DrawLine(thin, -6, -5, -5, 16); g.DrawLine(thin, 6, -5, 5, 16); }
                        break;
                    case Helpers.Timer:
                        g.DrawEllipse(pen, -21, -16, 42, 42); g.DrawLine(pen, -7, -27, 7, -27); g.DrawLine(pen, 0, -27, 0, -17);
                        g.DrawLines(pen, new[] { P(0, -6), P(0, 6), P(9, 11) }); break;
                    case Helpers.Notes:
                        g.DrawPolygon(pen, new[] { P(24, 6), P(24, -24), P(-24, -24), P(-24, 24), P(6, 24) }); g.DrawLines(pen, new[] { P(24, 6), P(6, 6), P(6, 24) });
                        g.DrawLine(pen, -12, -11, 12, -11); g.DrawLine(pen, -12, 2, -3, 2); break;
                    case Helpers.Picker:
                        g.DrawLines(pen, new[] { P(-25, 25), P(-19, 11), P(3, -11), P(11, -3), P(-11, 19), P(-25, 25) });
                        g.DrawLine(pen, -1, -17, 17, 1); Shape(P(8, -16), P(18, -26), P(26, -18), P(16, -8)); break;
                    case Helpers.Tasks:
                        for (int i = 0; i < 3; i++) { float y = -18 + i * 18; g.DrawLines(pen, new[] { P(-25, y), P(-20, y + 5), P(-11, y - 6) }); g.DrawLine(pen, 0, y, 25, y); } break;
                    case Helpers.Ruler:
                        g.DrawPolygon(pen, new[] { P(-28, 12), P(12, -28), P(28, -12), P(-12, 28) });
                        for (int i = 0; i < 4; i++) g.DrawLine(pen, -18 + i * 9, 2 - i * 9, -12 + i * 9 + (i % 2) * 3, 8 - i * 9 + (i % 2) * 3); break;
                    case ServersForm.Action:
                        g.DrawRectangle(pen, -27, -24, 54, 48); g.DrawLines(pen, new[] { P(-26, 4), P(-13, 4), P(-6, -10), P(3, 13), P(10, 4), P(26, 4) }); break;
                    case Shelf.Action:
                        g.DrawLines(pen, new[] { P(-27, 4), P(-18, -20), P(18, -20), P(27, 4) }); g.DrawLines(pen, new[] { P(-27, 4), P(-11, 4), P(-6, 12), P(6, 12), P(11, 4), P(27, 4), P(27, 24), P(-27, 24), P(-27, 4) }); break;
                    case MostUsed.Action: // Stern
                        var star = new PointF[10];
                        for (int i = 0; i < 10; i++) { double w = Math.PI * i / 5 - Math.PI / 2; float r = i % 2 == 0 ? 28 : 12; star[i] = new PointF((float)(Math.Cos(w) * r), (float)(Math.Sin(w) * r) + 2); }
                        g.DrawPolygon(pen, star); break;
                    case Projects.Action:
                        g.DrawPolygon(pen, new[] { P(-27, -21), P(-9, -21), P(-3, -13), P(27, -13), P(27, 21), P(-27, 21) }); g.DrawLines(pen, new[] { P(-6, -4), P(-14, 4), P(-6, 12) }); g.DrawLines(pen, new[] { P(6, -4), P(14, 4), P(6, 12) }); break;
                    case Bookmarks.Action:
                        g.DrawPolygon(pen, new[] { P(-16, -26), P(16, -26), P(16, 26), P(0, 12), P(-16, 26) }); break;
                    case DownloadList.Action:
                        g.DrawLine(pen, 0, -26, 0, 8); g.DrawLines(pen, new[] { P(-13, -4), P(0, 9), P(13, -4) }); g.DrawLines(pen, new[] { P(-25, 10), P(-25, 25), P(25, 25), P(25, 10) }); break;
                    case string printer when Printers.Is(printer):
                        g.DrawRectangle(pen, -15, -27, 30, 16); g.DrawLines(pen, new[] { P(-15, 14), P(-26, 14), P(-26, -9), P(26, -9), P(26, 14), P(15, 14) }); g.DrawRectangle(pen, -15, 6, 30, 20); break;
                    case Countdown.Empty:
                        g.DrawRectangle(pen, -23, -19, 46, 43); g.DrawLine(pen, -23, -6, 23, -6); g.DrawLine(pen, -11, -26, -11, -15); g.DrawLine(pen, 11, -26, 11, -15); g.DrawLines(pen, new[] { P(-8, 4), P(0, 14), P(8, 4) }); break;
                    case SysLoad.Action:
                        g.DrawArc(pen, -27, -22, 54, 54, 160, 220); g.DrawLine(pen, 0, 5, 13, -9); break;
                    case Batteries.Action:
                        g.DrawRectangle(pen, -27, -14, 48, 28); g.DrawLine(pen, 27, -5, 27, 5); g.FillRectangle(brush, -19, -6, 20, 12); break;
                    case WorldClock.Action:
                        g.DrawEllipse(pen, -25, -25, 50, 50); g.DrawEllipse(pen, -11, -25, 22, 50); g.DrawLine(pen, -25, 0, 25, 0); break;
                    case Quiet.Action:
                        Shape(P(24, 7), P(21, 13), P(17, 19), P(11, 22), P(4, 25), P(-2, 25), P(-9, 23), P(-15, 20), P(-20, 15), P(-23, 9), P(-25, 2), P(-25, -5), P(-22, -11), P(-18, -17), P(-13, -21), P(-7, -24), P(-0, -25), P(-4, -21), P(-6, -17), P(-8, -12), P(-8, -7), P(-7, -2), P(-4, 3), P(-0, 7), P(4, 9), P(9, 11), P(14, 11), P(19, 10)); break;
                    case Pomodoro.Action:
                        g.DrawEllipse(pen, -25, -17, 50, 43); g.DrawLines(pen, new[] { P(-11, -24), P(0, -14), P(11, -24) }); g.DrawLines(pen, new[] { P(0, -5), P(0, 6), P(9, 6) }); break;
                    case WindowSwap.Action:
                        g.DrawLines(pen, new[] { P(-26, -10), P(24, -10), P(13, -21) }); g.DrawLines(pen, new[] { P(26, 11), P(-24, 11), P(-13, 22) }); break;
                    case ScreenDimmer.Action:
                        g.DrawRectangle(pen, -27, -22, 54, 36); g.DrawLine(pen, -11, 25, 11, 25); Shape(P(-27, 14), P(27, -22), P(27, 14)); break;
                    case Brightness.Action:
                        g.DrawEllipse(pen, -11, -11, 22, 22);
                        for (int i = 0; i < 8; i++) { double a = i * Math.PI / 4; float x = (float)Math.Cos(a), y = (float)Math.Sin(a); g.DrawLine(pen, x * 19, y * 19, x * 27, y * 27); } break;
                    case Drives.Ring:
                        foreach (int y in new[] { -14, 12 }) { g.DrawRectangle(pen, -26, y - 9, 52, 18); g.FillEllipse(brush, 12, y - 4, 8, 8); } break;
                    case "DriveKind:Fixed":
                        g.DrawRectangle(pen, -27, -13, 54, 28); g.DrawLine(pen, -17, 4, 1, 4); g.FillEllipse(brush, 12, 0, 9, 9); break;
                    case "DriveKind:Usb":
                        g.DrawRectangle(pen, -14, -6, 28, 33); g.DrawLines(pen, new[] { P(-9, -8), P(-9, -26), P(9, -26), P(9, -8) }); g.DrawLine(pen, 0, 7, 0, 15); break;
                    case "DriveKind:Card":
                        g.DrawPolygon(pen, new[] { P(-20, -26), P(9, -26), P(20, -14), P(20, 26), P(-20, 26) }); foreach (int x in new[] { -10, 0, 9 }) g.DrawLine(pen, x, -15, x, -6); break;
                    case "DriveKind:Optical":
                        g.DrawEllipse(pen, -26, -26, 52, 52); g.DrawEllipse(pen, -7, -7, 14, 14); break;
                    case "DriveKind:Floppy":
                        g.DrawPolygon(pen, new[] { P(-25, -25), P(17, -25), P(25, -17), P(25, 25), P(-25, 25) }); g.DrawLines(pen, new[] { P(-12, -24), P(-12, -9), P(10, -9), P(10, -24) }); g.DrawLines(pen, new[] { P(-14, 24), P(-14, 6), P(14, 6), P(14, 24) }); break;
                    case "DriveKind:Network":
                        g.DrawRectangle(pen, -26, -25, 52, 26); g.FillEllipse(brush, 12, -16, 8, 8); g.DrawLine(pen, 0, 2, 0, 20); g.DrawLine(pen, -26, 22, 26, 22); break;
                    case string layout when Layouts.Is(layout):
                        g.DrawRectangle(pen, -27, -22, 54, 44); g.DrawLine(pen, -3, -22, -3, 22); g.DrawLine(pen, -3, 0, 27, 0); break;
                    case "App:Browser":
                        g.DrawEllipse(pen, -25, -25, 50, 50); g.DrawLines(pen, new[] { P(-14, 14), P(-5, -5), P(14, -14), P(5, 5), P(-14, 14) }); break;
                    case "App:Mail":
                        g.DrawRectangle(pen, -27, -19, 54, 38); g.DrawLines(pen, new[] { P(-26, -17), P(0, 5), P(26, -17) }); break;
                    case "App:Text":
                        g.DrawPolygon(pen, new[] { P(-20, -27), P(9, -27), P(20, -16), P(20, 27), P(-20, 27) }); foreach (int y in new[] { -8, 4, 15 }) g.DrawLine(pen, -9, y, 9, y); break;
                    case "App:Table":
                        g.DrawRectangle(pen, -26, -22, 52, 44); g.DrawLine(pen, -26, -8, 26, -8); g.DrawLine(pen, -26, 7, 26, 7); g.DrawLine(pen, -8, -22, -8, 22); break;
                    case "App:Slides":
                        g.DrawRectangle(pen, -27, -23, 54, 34); g.DrawLines(pen, new[] { P(-13, 26), P(0, 12), P(13, 26) }); g.DrawLines(pen, new[] { P(-13, 1), P(-3, -8), P(4, -3), P(14, -13) }); break;
                    case "App:Terminal":
                        g.DrawLines(pen, new[] { P(-23, -17), P(-5, 0), P(-23, 17) }); g.DrawLine(pen, 2, 18, 24, 18); break;
                    case "App:Code":
                        g.DrawLines(pen, new[] { P(-13, -16), P(-28, 0), P(-13, 16) }); g.DrawLines(pen, new[] { P(13, -16), P(28, 0), P(13, 16) }); g.DrawLine(pen, 5, -22, -5, 22); break;
                    case "App:Calc":
                        g.DrawRectangle(pen, -20, -27, 40, 54); g.DrawLine(pen, -9, -15, 9, -15); foreach (int x in new[] { -9, 9 }) foreach (int y in new[] { 1, 15 }) g.FillEllipse(brush, x - 4, y - 4, 8, 8); break;
                    case "App:Music":
                        g.DrawLines(pen, new[] { P(-10, 17), P(-10, -20), P(20, -26), P(20, 11) }); g.FillEllipse(brush, -26, 9, 18, 16); g.FillEllipse(brush, 4, 3, 18, 16); break;
                    case "App:Video":
                        g.DrawRectangle(pen, -27, -21, 54, 42); Shape(P(-8, -11), P(12, 0), P(-8, 11)); break;
                    case "App:Image":
                        g.DrawRectangle(pen, -27, -22, 54, 44); g.DrawLines(pen, new[] { P(-26, 13), P(-8, -5), P(4, 7), P(12, -1), P(26, 12) }); g.FillEllipse(brush, 6, -15, 9, 9); break;
                    case "App:Chat":
                        g.DrawPolygon(pen, new[] { P(-26, -21), P(26, -21), P(26, 13), P(-4, 13), P(-15, 25), P(-15, 13), P(-26, 13) }); g.DrawLine(pen, -13, -8, 13, -8); g.DrawLine(pen, -13, 2, 4, 2); break;
                    case "App:Game":
                        g.DrawLines(pen, new[] { P(-14, -15), P(14, -15), P(24, -7), P(28, 14), P(21, 20), P(11, 9), P(-11, 9), P(-21, 20), P(-28, 14), P(-24, -7), P(-14, -15) }); g.DrawLine(pen, -15, -3, -5, -3); g.DrawLine(pen, -10, -8, -10, 2); g.FillEllipse(brush, 7, -7, 8, 8); break;
                    case "App:Settings":
                        for (int i = 0; i < 3; i++) { int y = -17 + i * 17, x = new[] { 9, -11, 5 }[i]; g.DrawLine(pen, -26, y, 26, y); g.FillEllipse(brush, x - 7, y - 7, 14, 14); } break;
                    case "App:Folder":
                        g.DrawPolygon(pen, new[] { P(-27, -20), P(-9, -20), P(-3, -12), P(27, -12), P(27, 21), P(-27, 21) }); break;
                    case string folder when folder.StartsWith("Folder:", StringComparison.Ordinal):
                        g.DrawPolygon(pen, new[] { P(-27, -20), P(-9, -20), P(-3, -12), P(27, -12), P(27, 21), P(-27, 21) });
                        switch (folder.Substring(7))
                        {
                            case "Downloads": g.DrawLine(pen, 0, -7, 0, 11); g.DrawLines(pen, new[] { P(-9, 4), P(0, 13), P(9, 4) }); break;
                            case "Pictures": g.DrawLines(pen, new[] { P(-16, 13), P(-5, 0), P(3, 8), P(8, 3), P(16, 12) }); break;
                            case "Music": g.DrawLines(pen, new[] { P(-2, 10), P(-2, -6), P(10, -6) }); g.FillEllipse(brush, -10, 5, 10, 9); break;
                            case "Videos": g.FillPolygon(brush, new[] { P(-8, -6), P(11, 4), P(-8, 14) }); break;
                            case "Desktop": g.DrawRectangle(pen, -14, -4, 28, 14); g.DrawLine(pen, -7, 15, 7, 15); break;
                            default: g.DrawLine(pen, -14, -1, 14, -1); g.DrawLine(pen, -14, 9, 6, 9); break; // Dokumente
                        }
                        break;
                    case "File:Archive":
                        g.DrawRectangle(pen, -24, -20, 48, 42); g.DrawLine(pen, -24, -7, 24, -7); g.DrawLine(pen, 0, -20, 0, -7); g.FillRectangle(brush, -6, -1, 12, 11); break;
                    case "File:Setup":
                        g.DrawPolygon(pen, new[] { P(-26, -8), P(0, -20), P(26, -8), P(26, 16), P(0, 27), P(-26, 16) }); g.DrawLines(pen, new[] { P(-26, -8), P(0, 3), P(26, -8) }); g.DrawLine(pen, 0, 3, 0, 27); break;
                    case "File:Other":
                        g.DrawPolygon(pen, new[] { P(-20, -27), P(9, -27), P(20, -16), P(20, 27), P(-20, 27) }); break;
                    case "App:Key":
                        g.DrawEllipse(pen, -27, -11, 24, 24); g.DrawLines(pen, new[] { P(-3, 1), P(27, 1), P(27, 13) }); g.DrawLine(pen, 14, 1, 14, 11); break;
                    case "App:Remote":
                        g.DrawRectangle(pen, -27, -23, 54, 36); g.DrawLine(pen, -12, 25, 12, 25); g.DrawLines(pen, new[] { P(-12, -13), P(-3, -5), P(-12, 3) }); g.DrawLines(pen, new[] { P(12, -13), P(3, -5), P(12, 3) }); break;
                    case "App:Cloud":
                        g.DrawBezier(pen, -17, 17, -34, 15, -30, -8, -14, -6); g.DrawBezier(pen, -14, -6, -10, -26, 14, -24, 15, -5); g.DrawBezier(pen, 15, -5, 32, -5, 32, 17, 16, 17); g.DrawLine(pen, -17, 17, 16, 17); break;
                    case "App:Store":
                        g.DrawPolygon(pen, new[] { P(-24, -10), P(24, -10), P(20, 25), P(-20, 25) }); g.DrawArc(pen, -11, -27, 22, 30, 180, 180); break;
                    case Answer:
                        g.DrawLine(pen, -20, -9, 20, -9); g.DrawLine(pen, -20, 9, 20, 9); break;
                    case string page when page.StartsWith(WindowsSettings.Prefix, StringComparison.Ordinal):
                        g.DrawEllipse(pen, -17, -17, 34, 34);
                        for (int i = 0; i < 8; i++) { double w = Math.PI / 4 * i; g.DrawLine(pen, (float)Math.Cos(w) * 18, (float)Math.Sin(w) * 18, (float)Math.Cos(w) * 26, (float)Math.Sin(w) * 26); }
                        g.FillEllipse(brush, -6, -6, 12, 12); break;
                    default: // Bildschirmfoto: Auswahlrahmen mit Punkt
                        foreach (int x in new[] { -1, 1 }) foreach (int y in new[] { -1, 1 })
                            g.DrawLines(pen, new[] { P(x * 26, y * 11), P(x * 26, y * 24), P(x * 11, y * 24) });
                        if (outline) g.DrawEllipse(pen, -9, -9, 18, 18); else g.FillEllipse(brush, -10, -10, 20, 20);
                        break;
                }
            }
        }

        private static GraphicsPath Round(RectangleF r, float radius)
        {
            float d = radius * 2;
            var p = new GraphicsPath();
            p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        private static GraphicsPath Gloss(RectangleF r, float radius)
        {
            float d = radius * 2;
            var p = new GraphicsPath();
            p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddBezier(r.Right, r.Bottom - 6, r.X + r.Width * 0.7f, r.Bottom + 3, r.X + r.Width * 0.3f, r.Bottom + 3, r.X, r.Bottom - 6);
            p.CloseFigure();
            return p;
        }
    }
}
