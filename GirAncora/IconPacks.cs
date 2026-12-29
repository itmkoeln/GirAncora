using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

namespace GirAncora
{
    /// <summary>
    /// Symbolpakete: Linien und farbig flach zeichnen ein Zeichen für die Art des Programms (oder den Anfangsbuchstaben), Glas und Pixel
    /// behalten das eigene Symbol. Selbst gewählte Symbole bleiben immer, wie sie sind.
    /// </summary>
    internal static class IconPacks
    {
        private static readonly Dictionary<string, string> Kinds = Build(
            ("App:Browser", "msedge chrome firefox vivaldi brave opera iexplore librewolf waterfox tor arc zen"), ("App:Mail", "outlook thunderbird hxoutlook mailspring olk emclient"),
            ("App:Text", "notepad winword notepad++ wordpad soffice swriter obsidian onenote acrobat acrord32 sumatrapdf foxitpdfreader typora joplin"), ("App:Table", "excel scalc"), ("App:Slides", "powerpnt simpress"),
            ("App:Terminal", "cmd powershell pwsh wt windowsterminal mintty putty alacritty wezterm-gui mobaxterm conemu64"), ("App:Code", "code devenv rider64 idea64 pycharm64 webstorm64 sublime_text cursor antigravity eclipse studio64 gitkraken github githubdesktop fork"),
            ("App:Calc", "calc calculatorapp win32calc"), ("App:Music", "spotify itunes foobar2000 winamp musicbee deezer audacity"), ("App:Video", "vlc wmplayer mpc-hc64 obs64 kodi plex video.ui"),
            ("App:Image", "mspaint photoshop gimp-2.10 gimp-3 krita paintdotnet affinity photo irfanview64 inkscape figma illustrator lightroom blender microsoft.photos"), ("App:Chat", "teams ms-teams discord slack telegram whatsapp signal zoom skype element"),
            ("App:Game", "steam epicgameslauncher battle.net goggalaxy playnite.desktopapp minecraftlauncher xboxpcapp ubisoftconnect eadesktop"), ("App:Settings", "control systemsettings mmc regedit taskmgr msconfig services devmgmt gpedit perfmon resmon"),
            ("App:Folder", "explorer totalcmd64 doublecmd files dopus freecommander"), ("App:Key", "keepass keepassxc bitwarden 1password"), ("App:Remote", "mstsc anydesk teamviewer rustdesk mremoteng vncviewer msrdcw"), ("App:Cloud", "onedrive dropbox nextcloud googledrivefs"));

        private static readonly Dictionary<string, string> Files = Build(("App:Text", "pdf doc docx docm odt rtf txt md log xps epub"), ("App:Table", "xls xlsx xlsm xlsb ods csv tsv"), ("App:Slides", "ppt pptx ppsx odp"),
            ("App:Image", "png jpg jpeg gif bmp webp tif tiff svg heic ico psd xcf"), ("App:Music", "mp3 wav flac ogg m4a wma aac opus"), ("App:Video", "mp4 mkv avi mov wmv webm m4v mpg"), ("App:Mail", "eml msg"), ("App:Key", "kdbx pfx cer"),
            ("App:Terminal", "ps1 bat cmd sh"), ("App:Code", "cs js ts py json xml html css sln csproj java cpp h php sql yml"), ("File:Archive", "zip 7z rar tar gz iso cab"), ("File:Setup", "msi msix appx"), ("App:Browser", "url htm website"));

        /// <summary>Bekannte Ordner bekommen ein Zeichen; nur der Pfad wird verglichen, nichts gelesen.</summary>
        public static string FolderOf(string path)
        {
            if (string.IsNullOrEmpty(path)) return "App:Folder";
            string p = path.TrimEnd('\\', '/');
            foreach ((Environment.SpecialFolder at, string name) in new[] { (Environment.SpecialFolder.MyDocuments, "Documents"), (Environment.SpecialFolder.MyPictures, "Pictures"), (Environment.SpecialFolder.MyMusic, "Music"), (Environment.SpecialFolder.MyVideos, "Videos"), (Environment.SpecialFolder.DesktopDirectory, "Desktop") })
                if (p.Equals(Environment.GetFolderPath(at), StringComparison.OrdinalIgnoreCase)) return "Folder:" + name;
            return p.EndsWith("\\Downloads", StringComparison.OrdinalIgnoreCase) ? "Folder:Downloads" : "App:Folder";
        }

        private static Dictionary<string, string> Build(params (string Kind, string Names)[] all)
        {
            var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach ((string kind, string names) in all) foreach (string n in names.Split(' ')) d[n] = kind;
            return d;
        }

        /// <summary>Zeichen für diesen Eintrag; null = Anfangsbuchstabe.</summary>
        public static string GlyphOf(DockItem item)
        {
            if (item.Kind == ItemKind.LiveFolder || item.Kind == ItemKind.WindowList) return FolderOf(item.ExpandedTarget);
            if (item.IsUrl) return "App:Browser";
            string target = item.ExpandedTarget ?? "", name = Path.GetFileNameWithoutExtension(target);
            if (target.EndsWith(".rdp", StringComparison.OrdinalIgnoreCase)) return "App:Remote";
            if (Kinds.TryGetValue(name, out string kind)) return kind;
            string end = Path.GetExtension(target);
            if (end.Length > 1 && Files.TryGetValue(end.Substring(1), out string file)) return file;
            string known = FolderOf(target);
            if (known != "App:Folder") return known;
            // Verknüpfungen und Store-Apps verraten sich oft nur über ihren Namen
            string words = (item.Name + " " + target).ToLowerInvariant();
            foreach ((string part, string k) in new[] { ("calculator", "App:Calc"), ("rechner", "App:Calc"), ("edge", "App:Browser"), ("chrome", "App:Browser"), ("firefox", "App:Browser"), ("outlook", "App:Mail"), ("mail", "App:Mail"), ("excel", "App:Table"), ("word", "App:Text"), ("powerpoint", "App:Slides"), ("terminal", "App:Terminal"), ("powershell", "App:Terminal"), ("visual studio", "App:Code"), ("spotify", "App:Music"), ("teams", "App:Chat"), ("photos", "App:Image"), ("fotos", "App:Image"), ("paint", "App:Image"), ("explorer", "App:Folder"), ("onedrive", "App:Cloud"), ("store", "App:Store"), ("settings", "App:Settings"), ("einstellungen", "App:Settings") })
                if (words.Contains(part)) return k;
            return null;
        }

        public static void Draw(Graphics g, IconPack pack, string glyph, string name, Color color, RectangleF box, Color text, float opacity)
        {
            GraphicsState state = g.Save();
            float u = box.Width / 100f;
            g.TranslateTransform(box.X, box.Y); g.ScaleTransform(u, u);
            int a = (int)(255 * opacity);
            bool lines = pack == IconPack.Lines;
            Color ink = Color.FromArgb(a, lines ? text : Color.White);
            if (lines) { using (var pen = new Pen(Color.FromArgb(a * 5 / 10, text), 2.6f)) using (GraphicsPath path = IconShapes.Path(new RectangleF(5, 5, 90, 90), 24)) g.DrawPath(pen, path); }
            else using (var fill = new SolidBrush(Color.FromArgb(a, Contrast.Ensure(color, Color.White, Color.Black, 3)))) using (GraphicsPath path = IconShapes.Path(new RectangleF(4, 4, 92, 92), 23)) g.FillPath(fill, path);
            g.TranslateTransform(50, 50);
            if (glyph != null) { if (lines) g.ScaleTransform(0.95f, 0.95f); SystemIcons.Glyph(g, glyph, ink, lines ? 4.4f : 7, LineCap.Round, lines); }
            else
                using (var path = new GraphicsPath()) using (var font = new Font("Segoe UI", 20, FontStyle.Bold)) using (var f = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                {
                    string letter = string.IsNullOrWhiteSpace(name) ? "?" : name.Trim().Substring(0, char.IsHighSurrogate(name.Trim()[0]) && name.Trim().Length > 1 ? 2 : 1).ToUpper();
                    path.AddString(letter, font.FontFamily, (int)FontStyle.Bold, 54, PointF.Empty, f);
                    RectangleF size = path.GetBounds();
                    using (var middle = new Matrix()) { middle.Translate(-size.X - size.Width / 2, -size.Y - size.Height / 2); path.Transform(middle); }
                    if (lines) using (var pen = new Pen(ink, 3.6f) { LineJoin = LineJoin.Round }) g.DrawPath(pen, path); else using (var brush = new SolidBrush(ink)) g.FillPath(brush, path);
                }
            g.Restore(state);
        }

        /// <summary>Getöntes Glas mit dem eigenen Symbol darauf.</summary>
        public static void Glass(Graphics g, IconImage icon, Color color, RectangleF box, int size, float opacity)
        {
            GraphicsState state = g.Save();
            int a = (int)(255 * opacity);
            var r = RectangleF.Inflate(box, -box.Width * 0.03f, -box.Width * 0.03f);
            using (GraphicsPath path = IconShapes.Path(r, box.Width * 0.23f))
            {
                using (var body = new LinearGradientBrush(RectangleF.Inflate(r, 1, 1), Color.FromArgb(a * 45 / 100, Contrast.Mix(color, Color.White, 0.55f)), Color.FromArgb(a * 62 / 100, Contrast.Mix(color, Color.Black, 0.25f)), 90f)) g.FillPath(body, path);
                g.SetClip(path, CombineMode.Intersect);
                using (var shine = new LinearGradientBrush(new RectangleF(r.X, r.Y - 1, r.Width, r.Height * 0.5f + 2), Color.FromArgb(a * 55 / 100, Color.White), Color.FromArgb(a * 10 / 100, Color.White), 90f)) g.FillEllipse(shine, r.X - r.Width * 0.2f, r.Y - r.Height * 0.45f, r.Width * 1.4f, r.Height * 0.95f);
                g.Restore(state);
                using (var edge = new Pen(Color.FromArgb(a * 70 / 100, Color.White), Math.Max(1, box.Width * 0.02f))) g.DrawPath(edge, path);
            }
            DrawSmall(g, icon, box, size, 0.70f, opacity);
        }

        private static void DrawSmall(Graphics g, IconImage icon, RectangleF box, int size, float share, float opacity)
        {
            Bitmap small = icon.Scaled((int)Math.Round(size * share));
            var inner = new RectangleF(box.X + box.Width * (1 - share) / 2, box.Y + box.Height * (1 - share) / 2, box.Width * share, box.Height * share);
            using (var attr = new ImageAttributes()) { attr.SetColorMatrix(new ColorMatrix { Matrix33 = opacity }); g.DrawImage(small, Rectangle.Round(inner), 0, 0, small.Width, small.Height, GraphicsUnit.Pixel, attr); }
        }

        /// <summary>Auf 22 Bildpunkte verkleinert und hart vergrößert, Farben etwas zusammengefasst.</summary>
        public static Bitmap Pixelate(Bitmap source)
        {
            const int n = 22;
            var tiny = new Bitmap(n, n, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(tiny)) { g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.DrawImage(source, 0, 0, n, n); }
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    Color c = tiny.GetPixel(x, y);
                    int Q(int v) => Math.Min(255, (v + 12) / 25 * 25);
                    tiny.SetPixel(x, y, c.A < 110 ? Color.Transparent : Color.FromArgb(255, Q(c.R), Q(c.G), Q(c.B)));
                }
            return tiny;
        }

        public static void DrawPixels(Graphics g, Bitmap tiny, RectangleF box, float opacity)
        {
            GraphicsState state = g.Save();
            g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half;
            using (var attr = new ImageAttributes()) { attr.SetColorMatrix(new ColorMatrix { Matrix33 = opacity }); g.DrawImage(tiny, Rectangle.Round(box), 0, 0, tiny.Width, tiny.Height, GraphicsUnit.Pixel, attr); }
            g.Restore(state);
        }

        public static Color ColorOf(DockItem item, IconImage icon)
        {
            if (icon?.GlowColor is Color c) return c;
            uint hash = 17;
            foreach (char ch in item.Name ?? "") hash = hash * 31 + ch;
            int[] colors = { 0x266EBE, 0x1C8070, 0xB05230, 0x8C3E78, 0x5C6828, 0x4654A0 };
            return Palette.Rgb(colors[hash % (uint)colors.Length]);
        }
    }

    /// <summary>Bewegte Hintergründe, sparsam gezeichnet; die Zeit kommt von außen und steht, wenn gespart werden soll.</summary>
    internal static class LiveBacks
    {
        private static float Rnd(int seed) { ulong x = (ulong)(seed + 1) * 0x9E3779B97F4A7C15UL; x = (x ^ (x >> 30)) * 0xBF58476D1CE4E5B9UL; x ^= x >> 31; return (x >> 40) / (float)(1 << 24); }

        public static void Draw(Graphics g, LiveBack kind, RectangleF r, double t, float s, Palette p, float opacity)
        {
            if (kind == LiveBack.None || r.Width < 10) return;
            int A(double v) => (int)(255 * Math.Max(0, Math.Min(1, v)));
            Designs.InEllipse(g, r, () =>
            {
                float cx = r.X + r.Width / 2, cy = r.Y + r.Height / 2;
                switch (kind)
                {
                    case LiveBack.Gradient:
                    {
                        Color one = p.Accent, two = Turn(p.Accent, 60), three = Turn(p.Accent, -70);
                        // Weiche Verläufe vertragen grobe Bildpunkte: klein gerechnet kostet es ein Viertel.
                        const float n = 72;
                        using (var small = new Bitmap(72, 72, PixelFormat.Format32bppPArgb))
                        {
                            using (Graphics f = Graphics.FromImage(small))
                        foreach ((Color c, double w, double far) in new[] { (one, t * 0.17, 0.42), (two, t * -0.13 + 2.1, 0.48), (three, t * 0.11 + 4.2, 0.45) })
                            using (var path = new GraphicsPath())
                            {
                                float x = n / 2 + (float)(Math.Cos(w) * n * far * 0.5), y = n / 2 + (float)(Math.Sin(w * 1.3) * n * far * 0.5);
                                path.AddEllipse(x - n * 0.5f, y - n * 0.5f, n, n);
                                using (var brush = new PathGradientBrush(path) { CenterColor = Color.FromArgb(A(p.Dark ? 0.42 : 0.34), c), SurroundColors = new[] { Color.FromArgb(0, c) } }) f.FillPath(brush, path);
                            }
                            InterpolationMode before = g.InterpolationMode;
                            g.InterpolationMode = InterpolationMode.Bilinear;
                            g.DrawImage(small, r.X - r.Width * 0.03f, r.Y - r.Height * 0.03f, r.Width * 1.06f, r.Height * 1.06f); // die weichen Ränder liegen außerhalb
                            g.InterpolationMode = before;
                        }
                        break;
                    }
                    case LiveBack.Stars:
                        using (var night = new SolidBrush(Color.FromArgb(A(p.Dark ? 0.35 : 0.05), 0x10, 0x18, 0x40))) g.FillRectangle(night, r);
                        for (int i = 0; i < 70; i++)
                        {
                            double w = Rnd(i * 5) * Math.PI * 2 + t * 0.012, far = Math.Sqrt(Rnd(i * 5 + 1));
                            float x = cx + (float)(Math.Cos(w) * far * r.Width / 2), y = cy + (float)(Math.Sin(w) * far * r.Height / 2), d = s * (p.Dark ? 1 : 1.6f) * (1 + 2.2f * Rnd(i * 5 + 2));
                            double glow = 0.35 + 0.5 * (0.5 + 0.5 * Math.Sin(t * (0.6 + Rnd(i * 5 + 3)) + i));
                            using (var star = new SolidBrush(Color.FromArgb(A(glow), p.Dark ? Color.White : p.Accent))) g.FillEllipse(star, x - d / 2, y - d / 2, d, d);
                        }
                        break;
                    case LiveBack.Waves:
                        for (int i = 0; i < 4; i++)
                        {
                            var points = new List<PointF> { new PointF(r.X, r.Bottom) };
                            for (int n = 0; n <= 24; n++)
                            {
                                float x = r.X + r.Width * n / 24f;
                                double y = r.Y + r.Height * (0.46 + i * 0.13) + Math.Sin(n * 0.42 + t * (0.5 + i * 0.13) + i * 1.7) * r.Height * 0.032 + Math.Sin(n * 0.19 - t * 0.31 + i) * r.Height * 0.026;
                                points.Add(new PointF(x, (float)y));
                            }
                            points.Add(new PointF(r.Right, r.Bottom));
                            using (var brush = new SolidBrush(Color.FromArgb(A(p.Dark ? 0.20 : 0.17), Turn(p.Accent, (i - 1.5f) * 14)))) g.FillPolygon(brush, points.ToArray());
                        }
                        break;
                    case LiveBack.NeonGrid:
                    {
                        float horizon = r.Y + r.Height * 0.44f, low = r.Bottom - horizon;
                        using (var haze = new LinearGradientBrush(new RectangleF(r.X, horizon - 1, r.Width, low + 2), Color.FromArgb(A(0.32), p.Accent), Color.FromArgb(0, p.Accent), 90f)) g.FillRectangle(haze, r.X, horizon, r.Width, low);
                        using (var pen = new Pen(Color.FromArgb(A(p.Dark ? 0.6 : 0.45), p.Accent), Math.Max(1, s)))
                        {
                            for (int i = -11; i <= 11; i++) g.DrawLine(pen, cx + i * r.Width * 0.035f, horizon, cx + i * r.Width * 0.24f, r.Bottom);
                            for (int i = 0; i < 9; i++) { double d = (i + t * 0.35 % 1) / 9; float y = horizon + low * (float)(d * d); g.DrawLine(pen, r.X, y, r.Right, y); }
                            g.DrawLine(pen, r.X, horizon, r.Right, horizon);
                        }
                        break;
                    }
                    case LiveBack.Music:
                    {
                        // 48 Strahlen, die neueste Messung oben, nach beiden Seiten älter
                        Loudness.Measure();
                        float inner = Math.Min(r.Width, r.Height) * 0.27f, reach = Math.Min(r.Width, r.Height) * 0.5f - inner;
                        for (int i = 0; i < 96; i++)
                        {
                            float v = Loudness.Back(i < 48 ? i : 95 - i), a = (i / 96f - 0.25f) * (float)Math.PI * 2, x = (float)Math.Cos(a), y = (float)Math.Sin(a), far = inner + reach * (0.06f + 0.94f * v);
                            using (var pen = new Pen(Color.FromArgb(A(0.25 + 0.5 * v), Turn(p.Accent, v * 80)), Math.Max(1.5f, inner * 0.045f)) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawLine(pen, cx + x * inner, cy + y * inner, cx + x * far, cy + y * far);
                        }
                        break;
                    }
                }
            });
        }

        /// <summary>Farbton drehen.</summary>
        private static Color Turn(Color c, float degrees)
        {
            float h = (c.GetHue() + degrees + 360) % 360, l = Math.Clamp(c.GetBrightness(), 0.35f, 0.7f), q = Math.Max(0.45f, c.GetSaturation()), v = (1 - Math.Abs(2 * l - 1)) * q, x = v * (1 - Math.Abs(h / 60 % 2 - 1)), m = l - v / 2;
            (float R, float G, float B) z = h < 60 ? (v, x, 0f) : h < 120 ? (x, v, 0f) : h < 180 ? (0f, v, x) : h < 240 ? (0f, x, v) : h < 300 ? (x, 0f, v) : (v, 0f, x);
            return Color.FromArgb((int)((z.R + m) * 255), (int)((z.G + m) * 255), (int)((z.B + m) * 255));
        }
    }
}
