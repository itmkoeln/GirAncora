using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Xml.Serialization;

namespace GirAncora
{
    /// <summary>Wonach sich Tag und Nacht richten.</summary>
    public enum NightBy { Sun, Time, Windows }

    /// <summary>Hintergrundbilder eines Monitors. Old: was vor dem Einschalten zu sehen war.</summary>
    public class MonitorWallpaper
    {
        [XmlAttribute] public string Key { get; set; } = "";
        public string Day { get; set; }
        public string Night { get; set; }
        public string Old { get; set; }
    }

    /// <summary>Tag oder Nacht: Danach richten sich Design und Hintergrundbilder.</summary>
    internal static class Mood
    {
        private static bool _night, _known;
        public static event Action Changed;
        private static Settings S => Features.Settings();

        public static bool On => Features.On(Features.Mood);
        public static bool Night { get { if (!_known) { _night = IsNight(DateTime.Now); _known = true; } return _night; } }
        public static bool NightLook => On && S.NightSwitch && Night;

        internal static bool IsNight(DateTime now)
        {
            Settings s = S;
            if (s.NightBy == NightBy.Windows) return WindowsDark();
            if (s.NightBy == NightBy.Sun && LocalState.Current.Place is WeatherPlace p)
            {
                if (Weather.Sun(now.Date, p.Lat, p.Lon) is (DateTime rise, DateTime set)) return now < rise || now >= set;
                return (now.Month >= 4 && now.Month <= 9) != p.Lat > 0; // Mitternachtssonne oder Polarnacht
            }
            return Quiet.InPeriod(s.NightTime, 127, now);
        }

        private static bool WindowsDark()
        {
            using (Microsoft.Win32.RegistryKey key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                return key?.GetValue("AppsUseLightTheme") is int light && light == 0;
        }

        /// <summary>Alle 30 Sekunden und nach geänderten Einstellungen.</summary>
        public static void Check(bool force = false)
        {
            bool night = IsNight(DateTime.Now);
            if (_known && night == _night && !force) return;
            _night = night; _known = true;
            Changed?.Invoke();
            Wallpapers.Apply();
        }
    }

    // ---------------------------------------------------------------------- Hintergrundbilder

    /// <summary>Setzt je Monitor das Bild für Tag oder Nacht. Gilt nur für diesen PC.</summary>
    internal static class Wallpapers
    {
        [ComImport, Guid("B92B56A9-8B55-4E14-9A89-0199BBB6F93B"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IDesktopWallpaper
        {
            void SetWallpaper([MarshalAs(UnmanagedType.LPWStr)] string monitor, [MarshalAs(UnmanagedType.LPWStr)] string file);
            [return: MarshalAs(UnmanagedType.LPWStr)] string GetWallpaper([MarshalAs(UnmanagedType.LPWStr)] string monitor);
        }

        private static bool _applied;

        private static void Work(Action<IDesktopWallpaper> work)
        {
            var thread = new System.Threading.Thread(() =>
            {
                object com = null;
                try { com = Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("C2CF3110-460E-4FC1-B9D0-8A1C0C9CC4BD"), true)); work((IDesktopWallpaper)com); }
                catch (Exception ex) when (ex is COMException || ex is InvalidCastException || ex is ArgumentException || ex is FileNotFoundException || ex is UnauthorizedAccessException || ex is TypeLoadException) { ErrorLog.Write(ex); }
                finally { if (com != null) Marshal.ReleaseComObject(com); }
            }) { IsBackground = true, Name = "Hintergrundbild" };
            thread.SetApartmentState(System.Threading.ApartmentState.STA);
            thread.Start();
        }

        public static void Apply()
        {
            LocalState local = LocalState.Current;
            bool on = Mood.On && local.WallpaperOn, night = Mood.Night;
            if (!on && !_applied && !local.Wallpapers.Any(w => w.Old != null)) return;
            _applied = on;
            List<string> here = System.Windows.Forms.Screen.AllScreens.Select(Monitors.KeyOf).ToList();
            List<MonitorWallpaper> all = local.Wallpapers.Where(w => here.Contains(w.Key)).ToList();
            var synchron = System.Threading.SynchronizationContext.Current;
            Work(com =>
            {
                bool learned = false;
                foreach (MonitorWallpaper w in all)
                {
                    string want = on ? (night ? w.Night : w.Day) ?? w.Day ?? w.Night : w.Old;
                    if (string.IsNullOrEmpty(want)) { if (!on && w.Old != null) { w.Old = null; learned = true; } continue; } // vorher stand dort nur eine Farbe
                    string now = com.GetWallpaper(w.Key) ?? "";
                    if (on && w.Old == null) { w.Old = now; learned = true; }
                    want = Environment.ExpandEnvironmentVariables(want);
                    if (!now.Equals(want, StringComparison.OrdinalIgnoreCase) && File.Exists(want)) com.SetWallpaper(w.Key, want);
                    if (!on) { w.Old = null; learned = true; }
                }
                if (learned) synchron?.Post(_ => local.Save(), null);
            });
        }
    }

    // ---------------------------------------------------------------------- Jahreszeiten und Anlässe

    internal enum Occasion { None, Spring, Summer, Autumn, Winter, Carnival, Easter, Pride, Halloween, Christmas, NewYear }

    internal static class Seasons
    {
        public static readonly Occasion[] All = { Occasion.Spring, Occasion.Summer, Occasion.Autumn, Occasion.Winter, Occasion.Carnival, Occasion.Easter, Occasion.Pride, Occasion.Halloween, Occasion.Christmas, Occasion.NewYear };

        public static string Name(Occasion o)
        {
            switch (o)
            {
                case Occasion.Spring: return L.T("SeasonSpring");
                case Occasion.Summer: return L.T("SeasonSummer");
                case Occasion.Autumn: return L.T("SeasonAutumn");
                case Occasion.Winter: return L.T("SeasonWinter");
                case Occasion.Carnival: return L.T("SeasonCarnival");
                case Occasion.Easter: return L.T("SeasonEaster");
                case Occasion.Pride: return L.T("SeasonPride");
                case Occasion.Halloween: return L.T("SeasonHalloween");
                case Occasion.Christmas: return L.T("SeasonChristmas");
                default: return L.T("SeasonNewYear");
            }
        }

        /// <summary>Ostersonntag im gregorianischen Kalender.</summary>
        public static DateTime EasterOf(int year)
        {
            int a = year % 19, b = year / 100, c = year % 100, d = b / 4, e = b % 4, f = (b + 8) / 25, g = (b - f + 1) / 3, h = (19 * a + b - d - g + 15) % 30, i = c / 4, k = c % 4,
                l = (32 + 2 * e + 2 * i - h - k) % 7, m = (a + 11 * h + 22 * l) / 451, month = (h + l - 7 * m + 114) / 31, day = (h + l - 7 * m + 114) % 31 + 1;
            return new DateTime(year, month, day);
        }

        /// <summary>Anlass oder Jahreszeit; off: was der Benutzer nicht möchte. south: Jahreszeiten der Südhalbkugel.</summary>
        internal static Occasion Of(DateTime day, ICollection<string> off, bool south)
        {
            day = day.Date;
            DateTime easter = EasterOf(day.Year);
            bool Want(Occasion o) => !off.Contains(o.ToString());
            if ((day.Month == 12 && day.Day >= 30 || day.Month == 1 && day.Day == 1) && Want(Occasion.NewYear)) return Occasion.NewYear;
            if (day.Month == 12 && day.Day <= 29 && Want(Occasion.Christmas)) return Occasion.Christmas;
            if (day >= easter.AddDays(-52) && day <= easter.AddDays(-47) && Want(Occasion.Carnival)) return Occasion.Carnival; // Weiberfastnacht bis Veilchendienstag
            if (day >= easter.AddDays(-7) && day <= easter.AddDays(1) && Want(Occasion.Easter)) return Occasion.Easter;
            if (day.Month == 6 && Want(Occasion.Pride)) return Occasion.Pride;
            if (day.Month == 10 && day.Day >= 24 && Want(Occasion.Halloween)) return Occasion.Halloween;
            int quarter = (day.Month % 12 / 3 + (south ? 2 : 0)) % 4; // 0 = Winter, wie bei den Wetterdiensten ab Monatsanfang
            Occasion season = quarter == 0 ? Occasion.Winter : quarter == 1 ? Occasion.Spring : quarter == 2 ? Occasion.Summer : Occasion.Autumn;
            return Want(season) ? season : Occasion.None;
        }

        public static Occasion Today()
        {
            Settings s = Features.Settings();
            if (!s.Seasons || !Mood.On) return Occasion.None;
            return Of(DateTime.Now, (s.SeasonsOff ?? "").Split(';'), LocalState.Current.Place is WeatherPlace p && p.Lat < 0);
        }

        // ------------------------------------------------------------------ Zeichnen

        private static float Rnd(int seed) { ulong x = (ulong)(seed + 1) * 0x9E3779B97F4A7C15UL; x = (x ^ (x >> 30)) * 0xBF58476D1CE4E5B9UL; x = (x ^ (x >> 27)) * 0x94D049BB133111EBUL; x ^= x >> 31; return (x >> 40) / (float)(1 << 24); }
        private static Color A(int rgb, float alpha) { return Color.FromArgb((int)(255 * Math.Max(0, Math.Min(1, alpha))), Palette.Rgb(rgb)); }

        /// <summary>
        /// Auf der Dockfläche unter den Symbolen. a, b: halbe Ausdehnung; t: Sekunden Bewegung, bleibt die Zeit stehen, steht das Bild; strength 1 bis 3.
        /// </summary>
        public static void Draw(Graphics g, Occasion o, float a, float b, int strength, double t, float s, bool dark)
        {
            if (o == Occasion.None || a < 10) return;
            float k = strength == 1 ? 0.55f : strength == 2 ? 0.8f : 1;
            var disc = new RectangleF(-a, -b, a * 2, b * 2);
            Designs.InEllipse(g, disc, () =>
            {
                switch (o)
                {
                    case Occasion.Winter: Snow(g, a, b, (int)(16 + 14 * strength), t, s, k, dark); break;
                    case Occasion.Christmas: Snow(g, a, b, 10 * strength, t, s, k * 0.8f, dark); Lights(g, a, b, t, s, k); break;
                    case Occasion.Spring: Fall(g, a, b, 8 + 7 * strength, t, s, 12, (i, z) => { using (var brush = new SolidBrush(A(i % 3 == 0 ? 0xF7B6CF : i % 3 == 1 ? 0xF28FB5 : 0xFBD7E4, k))) g.FillEllipse(brush, -z * 0.5f, -z * 0.28f, z, z * 0.56f); }); break;
                    case Occasion.Autumn: Fall(g, a, b, 7 + 6 * strength, t, s, 16, (i, z) => Leaf(g, z, A(new[] { 0xD9731A, 0xB8401C, 0xE0A32B, 0x8A5A2B }[i % 4], k))); break;
                    case Occasion.Summer: Motes(g, a, b, 8 + 6 * strength, t, s, k); break;
                    case Occasion.Carnival:
                        Fall(g, a, b, 16 + 14 * strength, t, s, 9, (i, z) => { using (var brush = new SolidBrush(A(Bright[i % Bright.Length], k))) if (i % 3 == 0) g.FillEllipse(brush, -z / 2, -z / 2, z, z); else g.FillRectangle(brush, -z / 2, -z / 4, z, z / 2); });
                        break;
                    case Occasion.Easter: Eggs(g, a, b, 3 + 2 * strength, t, s, k); break;
                    case Occasion.Pride: Rainbow(g, disc, s * (1.4f + 1.1f * strength), k); break;
                    case Occasion.Halloween: Glow(g, disc, A(0xF07A12, 0.30f * k)); Bats(g, a, b, 2 + 2 * strength, t, s, k, dark); break;
                    case Occasion.NewYear: Fireworks(g, a, b, 2 + strength, t, s, k); break;
                }
            });
        }

        private static readonly int[] Bright = { 0xE5383B, 0xF9C22E, 0x2A9D5C, 0x2F8FE0, 0xA24BD0, 0xF2762E };

        /// <summary>Teilchen, die langsam fallen, pendeln und sich drehen. Jedes hat feste Werte aus seiner Nummer.</summary>
        private static void Fall(Graphics g, float a, float b, int count, double t, float s, float size, Action<int, float> draw)
        {
            for (int i = 0; i < count; i++)
            {
                float speed = (14 + 16 * Rnd(i * 7 + 1)) * s, z = size * s * (0.7f + 0.6f * Rnd(i * 7 + 2)), high = b * 2 + z * 2;
                float y = (float)((Rnd(i * 7 + 3) * high + t * speed) % high) - b - z, x = (Rnd(i * 7 + 4) * 2 - 1) * a + (float)Math.Sin(t * (0.5 + Rnd(i * 7 + 5)) + i) * 9 * s;
                GraphicsState state = g.Save();
                g.TranslateTransform(x, y);
                g.RotateTransform((float)(Rnd(i * 7 + 6) * 360 + t * (30 + 40 * Rnd(i * 7 + 5)) * (i % 2 == 0 ? 1 : -1)));
                draw(i, z);
                g.Restore(state);
            }
        }

        private static void Snow(Graphics g, float a, float b, int count, double t, float s, float k, bool dark)
        {
            Color c = dark ? A(0xFFFFFF, 0.85f * k) : A(0x7FA6CC, 0.85f * k);
            using (var brush = new SolidBrush(c)) using (var pen = new Pen(c, Math.Max(1, 1.1f * s)))
                Fall(g, a, b, count, t, s, 8, (i, z) =>
                {
                    if (i % 3 != 0) { float d = z * 0.45f; g.FillEllipse(brush, -d / 2, -d / 2, d, d); return; }
                    for (int n = 0; n < 3; n++) { double w = n * Math.PI / 3; float x = (float)Math.Cos(w) * z * 0.75f, y = (float)Math.Sin(w) * z * 0.75f; g.DrawLine(pen, -x, -y, x, y); }
                });
        }

        private static void Leaf(Graphics g, float z, Color c)
        {
            using (var path = new GraphicsPath())
            {
                path.AddBezier(-z * 0.6f, 0, -z * 0.2f, -z * 0.5f, z * 0.3f, -z * 0.4f, z * 0.6f, 0);
                path.AddBezier(z * 0.6f, 0, z * 0.3f, z * 0.4f, -z * 0.2f, z * 0.5f, -z * 0.6f, 0);
                using (var brush = new SolidBrush(c)) g.FillPath(brush, path);
                using (var vein = new Pen(Color.FromArgb(c.A / 2, Color.Black), Math.Max(0.8f, z * 0.06f))) g.DrawLine(vein, -z * 0.75f, 0, z * 0.45f, 0);
            }
        }

        private static void Motes(Graphics g, float a, float b, int count, double t, float s, float k)
        {
            using (var sun = new GraphicsPath())
            {
                sun.AddEllipse(-a * 1.5f, -b * 1.7f, a * 1.7f, b * 1.7f);
                using (var brush = new PathGradientBrush(sun) { CenterColor = A(0xFFD45A, 0.42f * k), SurroundColors = new[] { A(0xFFD45A, 0) } }) g.FillPath(brush, sun);
            }
            for (int i = 0; i < count; i++)
            {
                float d = s * (5 + 9 * Rnd(i * 5 + 1)), x = (Rnd(i * 5 + 2) * 2 - 1) * a + (float)Math.Sin(t * 0.3 + i) * 12 * s, y = (Rnd(i * 5 + 3) * 2 - 1) * b + (float)Math.Cos(t * 0.25 + i * 2) * 12 * s;
                using (var brush = new SolidBrush(A(0xFFC93A, k * (0.25f + 0.25f * (float)Math.Sin(t * 0.8 + i * 1.7))))) g.FillEllipse(brush, x - d / 2, y - d / 2, d, d);
            }
        }

        private static void Lights(Graphics g, float a, float b, double t, float s, float k)
        {
            int count = Math.Max(12, (int)(Math.PI * (a + b) / (24 * s)));
            using (var wire = new Pen(A(0x1F5A35, k), Math.Max(1, 1.6f * s))) g.DrawEllipse(wire, -a + 5 * s, -b + 5 * s, (a - 5 * s) * 2, (b - 5 * s) * 2);
            int[] colors = { 0xE5383B, 0xF9C22E, 0x2FB56A, 0x3C9BEA };
            for (int i = 0; i < count; i++)
            {
                double w = i * 2 * Math.PI / count;
                float x = (float)Math.Cos(w) * (a - 9 * s), y = (float)Math.Sin(w) * (b - 9 * s), light = 0.72f + 0.28f * (float)Math.Sin(t * 1.6 + i * 1.9), d = 6.5f * s;
                using (var halo = new SolidBrush(A(colors[i % 4], 0.22f * k * light))) g.FillEllipse(halo, x - d, y - d, d * 2, d * 2);
                using (var bulb = new SolidBrush(A(colors[i % 4], k * light))) g.FillEllipse(bulb, x - d / 2, y - d / 2, d, d);
            }
        }

        private static void Eggs(Graphics g, float a, float b, int count, double t, float s, float k)
        {
            for (int i = 0; i < count; i++)
            {
                double w = Math.PI / 2 + (i - (count - 1) / 2.0) * 0.34; // unten am Rand aufgereiht
                float x = (float)Math.Cos(w) * (a - 13 * s), y = (float)Math.Sin(w) * (b - 13 * s), z = 15 * s;
                GraphicsState state = g.Save();
                g.TranslateTransform(x, y);
                g.RotateTransform((float)(w * 180 / Math.PI - 90 + Math.Sin(t * 1.4 + i) * 7));
                using (var egg = new GraphicsPath())
                {
                    egg.AddBezier(-z * 0.42f, z * 0.1f, -z * 0.42f, -z * 0.75f, z * 0.42f, -z * 0.75f, z * 0.42f, z * 0.1f);
                    egg.AddBezier(z * 0.42f, z * 0.1f, z * 0.42f, z * 0.68f, -z * 0.42f, z * 0.68f, -z * 0.42f, z * 0.1f);
                    using (var fill = new SolidBrush(A(new[] { 0x8CC8F0, 0xF7C948, 0xF29BB7, 0xA6D96A, 0xC9A6F0 }[i % 5], k))) g.FillPath(fill, egg);
                    g.SetClip(egg, CombineMode.Intersect);
                    using (var band = new Pen(A(0xFFFFFF, 0.85f * k), z * 0.11f))
                        if (i % 2 == 0) { g.DrawLine(band, -z, -z * 0.12f, z, -z * 0.12f); g.DrawLine(band, -z, z * 0.18f, z, z * 0.18f); }
                        else g.DrawLines(band, Enumerable.Range(0, 9).Select(n => new PointF(-z * 0.5f + n * z * 0.125f, z * (n % 2 == 0 ? -0.08f : 0.12f))).ToArray());
                }
                g.Restore(state);
            }
        }

        private static void Rainbow(Graphics g, RectangleF disc, float width, float k)
        {
            int[] colors = { 0xE40303, 0xFF8C00, 0xFFED00, 0x008026, 0x24408E, 0x732982 };
            for (int i = 0; i < colors.Length; i++)
                using (var pen = new Pen(A(colors[i], k), width + 0.6f)) g.DrawEllipse(pen, Designs.Grow(disc, -width * (i + 0.5f)));
        }

        private static void Glow(Graphics g, RectangleF disc, Color c)
        {
            using (var path = new GraphicsPath())
            {
                path.AddEllipse(disc.X - disc.Width * 0.2f, disc.Y + disc.Height * 0.55f, disc.Width * 1.4f, disc.Height * 0.9f);
                using (var brush = new PathGradientBrush(path) { CenterColor = c, SurroundColors = new[] { Color.FromArgb(0, c) } }) g.FillPath(brush, path);
            }
        }

        private static void Bats(Graphics g, float a, float b, int count, double t, float s, float k, bool dark)
        {
            for (int i = 0; i < count; i++)
            {
                float z = s * (15 + 11 * Rnd(i * 3 + 1)), wide = a * 2 + z * 4, x = (float)((Rnd(i * 3 + 2) * wide + t * (16 + 12 * Rnd(i)) * s) % wide) - a - z * 2, y = (Rnd(i * 3 + 3) * 1.5f - 0.75f) * b + (float)Math.Sin(t * 1.3 + i * 2) * 10 * s;
                float flap = 0.22f + 0.20f * (float)Math.Sin(t * 7 + i);
                PointF P(float px, float py) => new PointF(x + px * z, y + py * z);
                using (var bat = new GraphicsPath())
                {
                    bat.AddCurve(new[] { P(-1, -flap), P(-0.55f, -0.22f), P(-0.16f, -0.08f) }); bat.AddLines(new[] { P(-0.12f, -0.30f), P(-0.04f, -0.18f), P(0.04f, -0.18f), P(0.12f, -0.30f) });
                    bat.AddCurve(new[] { P(0.16f, -0.08f), P(0.55f, -0.22f), P(1, -flap) });
                    bat.AddCurve(new[] { P(1, -flap), P(0.66f, 0.06f), P(0.34f, 0.10f), P(0, 0.34f), P(-0.34f, 0.10f), P(-0.66f, 0.06f), P(-1, -flap) });
                    using (var brush = new SolidBrush(A(dark ? 0xD8C7F0 : 0x2B1D3A, 0.75f * k))) g.FillPath(brush, bat);
                }
            }
        }

        private static void Fireworks(Graphics g, float a, float b, int count, double t, float s, float k)
        {
            for (int i = 0; i < count; i++)
            {
                double period = 3.2 + i * 0.7, at = (t + 1.4 + i * 1.1) % period;
                int round = (int)((t + 1.4 + i * 1.1) / period);
                float p = (float)Math.Min(1, at / 1.9), x = (Rnd(i * 11 + round * 3) * 1.4f - 0.7f) * a, y = (Rnd(i * 13 + round * 5) * 1.2f - 0.7f) * b, r = (float)(1 - Math.Pow(1 - p, 3)) * s * (46 + 24 * Rnd(i + round));
                float fade = Math.Max(0.32f, 1 - p * p) * k; // glimmt nach, damit auch das ruhende Bild nach Feuerwerk aussieht
                using (var pen = new Pen(A(Bright[(i + round) % Bright.Length], fade), Math.Max(1.2f, 2 * s)) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    for (int n = 0; n < 14; n++) { double w = n * 2 * Math.PI / 14; float cx = (float)Math.Cos(w), cy = (float)Math.Sin(w), drop = p * p * 10 * s; g.DrawLine(pen, x + cx * r * 0.72f, y + cy * r * 0.72f + drop * 0.7f, x + cx * r, y + cy * r + drop); }
            }
        }
    }

    // ---------------------------------------------------------------------- Klänge

    /// <summary>Kurze Klänge, im Programm selbst erzeugt: modern weich, bei den Windows-Designs gläsern, bei den Klassikern wie ein alter Rechner.</summary>
    internal static class Sounds
    {
        public enum Kind { Open, Close, Click, Turn, Timer, Start }
        private const int Rate = 22050;
        private static readonly Dictionary<(int, Kind, int), IntPtr> Ready = new Dictionary<(int, Kind, int), IntPtr>();
        private static long _last;

        public static bool On => Features.Settings().Sounds && Mood.On;

        public static void Play(Kind kind, DockDesign design)
        {
            Settings s = Features.Settings();
            if (!On || Quiet.Active || s.SoundVolume <= 0) return;
            long now = Environment.TickCount64;
            if (kind == Kind.Turn && now - _last < 70) return;
            _last = now;
            if (Own(s, kind)) return;
            Play(kind, GroupOf(design), s.SoundVolume);
        }

        private static bool Own(Settings s, Kind kind)
        {
            if (string.IsNullOrEmpty(s.SoundFolder)) return false;
            string file = System.IO.Path.Combine(s.SoundFolder, kind.ToString().ToLowerInvariant() + ".wav");
            return System.IO.File.Exists(file) && Native.PlaySound(file, IntPtr.Zero, 0x20000 | 0x1 | 0x2);
        }

        /// <summary>Beim Programmstart; hat einen eigenen Schalter.</summary>
        public static void PlayStart(Settings s)
        {
            if (s.StartSound && Mood.On && !Quiet.Active && s.SoundVolume > 0 && !Own(s, Kind.Start)) Play(Kind.Start, GroupOf(s.Design), s.SoundVolume);
        }

        internal static void Play(Kind kind, int group, int volume)
        {
            if (!Ready.TryGetValue((group, kind, volume), out IntPtr wave))
            {
                if (Ready.Count > 60) return;
                byte[] data = Make(kind, group, volume);
                wave = Marshal.AllocHGlobal(data.Length); // bleibt bis zum Programmende: Windows spielt daraus, während es weitergeht
                Marshal.Copy(data, 0, wave, data.Length);
                Ready[(group, kind, volume)] = wave;
            }
            PlaySoundMemory(wave, IntPtr.Zero, 0x1 | 0x2 | 0x4); // nebenher, ohne Standardton, aus dem Speicher
        }

        /// <summary>0 = modern, 1 = Windows, 2 = Klassiker.</summary>
        public static int GroupOf(DockDesign d) { d = OwnDesigns.BaseOf(d); if (d == DockDesign.VistaBasic) return 1; if (d == DockDesign.Win8 || d == DockDesign.Win10 || d == DockDesign.Phone7 || d == DockDesign.Phone8 || d == DockDesign.BrushedMetal) return 0; if (Scenes.Is(d)) return d == DockDesign.WinNT4 || d == DockDesign.PocketPc ? 1 : Array.IndexOf(Scenes.Systems, d) >= 0 || d == DockDesign.Calculator || d == DockDesign.Radar ? 2 : 0; if (MoreLooks.Is(d)) return d == DockDesign.WinMe || d == DockDesign.Kde3 || d == DockDesign.Symbian || d == DockDesign.WebOs ? 1 : MoreLooks.IsNew(d) ? 0 : 2; return Designs.IsRetro(d) && d != DockDesign.MediaCenter ? 2 : d == DockDesign.Aero || Designs.IsXp(d) || d == DockDesign.MediaCenter ? 1 : 0; }

        internal static byte[] Make(Kind kind, int group, int volume)
        {
            // Töne als (Beginn, Länge, Frequenz, Stärke)
            (double At, double Length, double Hz, double Loud)[] notes;
            double up = group == 2 ? 1 : 1.0;
            switch (kind)
            {
                case Kind.Open: notes = group == 1 ? new[] { (0.0, 0.35, 659.3, 0.7), (0.07, 0.40, 987.8, 0.7), (0.14, 0.50, 1318.5, 0.5) } : new[] { (0.0, 0.16, 523.3, 0.7), (0.08, 0.24, 784.0 * up, 0.7) }; break;
                case Kind.Start:
                    notes = group == 2 ? new[] { (0.0, 0.11, 392.0, 0.6), (0.12, 0.11, 523.3, 0.6), (0.24, 0.11, 659.3, 0.6), (0.36, 0.30, 784.0, 0.6) }
                        : group == 1 ? new[] { (0.0, 0.9, 523.3, 0.45), (0.14, 0.9, 784.0, 0.45), (0.28, 1.0, 1046.5, 0.42), (0.46, 1.5, 1318.5, 0.38), (0.46, 1.5, 659.3, 0.3) }
                        : new[] { (0.0, 1.1, 293.7, 0.45), (0.05, 1.1, 440.0, 0.4), (0.22, 1.2, 587.3, 0.38), (0.42, 1.5, 880.0, 0.32) };
                    break;
                case Kind.Close: notes = group == 1 ? new[] { (0.0, 0.35, 987.8, 0.6), (0.08, 0.45, 659.3, 0.6) } : new[] { (0.0, 0.14, 784.0, 0.55), (0.07, 0.20, 523.3, 0.55) }; break;
                case Kind.Click: notes = new[] { (0.0, group == 2 ? 0.03 : 0.07, group == 0 ? 1046.5 : group == 1 ? 1568.0 : 880.0, 0.5) }; break;
                case Kind.Turn: notes = new[] { (0.0, 0.025, group == 0 ? 698.5 : group == 1 ? 1174.7 : 440.0, 0.28) }; break;
                default: notes = new[] { (0.0, 0.5, 880.0, 0.8), (0.28, 0.5, 1108.7, 0.8), (0.56, 0.9, 1318.5, 0.8) }; break;
            }
            double total = notes.Max(n => n.At + n.Length) + 0.02;
            int count = (int)(total * Rate);
            var samples = new double[count];
            foreach ((double at, double length, double hz, double loud) in notes)
                for (int i = 0; i < length * Rate && i + (int)(at * Rate) < count; i++)
                {
                    double x = i / (double)Rate, w = 2 * Math.PI * hz * x, v;
                    if (group == 2) v = Math.Sign(Math.Sin(w)) * 0.35 * (x < length * 0.85 ? 1 : 0.5);
                    else if (group == 1) v = (Math.Sin(w) + 0.45 * Math.Sin(2.76 * w) * Math.Exp(-x * 18) + 0.25 * Math.Sin(2 * w)) * 0.55 * Math.Exp(-x * 4.5 / length);
                    else v = (Math.Sin(w) + 0.18 * Math.Sin(2 * w)) * 0.7 * Math.Exp(-x * 5 / length);
                    double edge = Math.Min(1, Math.Min(x / 0.004, (length - x) / 0.006)); // ohne Knacken an- und ausklingen
                    samples[i + (int)(at * Rate)] += v * loud * Math.Max(0, edge);
                }
            using (var stream = new MemoryStream()) using (var w = new BinaryWriter(stream))
            {
                w.Write("RIFF"u8); w.Write(36 + count * 2); w.Write("WAVEfmt "u8); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(Rate); w.Write(Rate * 2); w.Write((short)2); w.Write((short)16); w.Write("data"u8); w.Write(count * 2);
                foreach (double v in samples) w.Write((short)(Math.Max(-1, Math.Min(1, v * volume / 100.0 * 0.8)) * 32767));
                return stream.ToArray();
            }
        }

        [DllImport("winmm.dll", EntryPoint = "PlaySoundW")] private static extern bool PlaySoundMemory(IntPtr data, IntPtr module, int flags);
    }
}
