using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace GirAncora
{
    /// <summary>
    /// Unscharfes Abbild des Bildschirms hinter dem Dock, nur im Arbeitsspeicher. Der Glaseffekt von Windows
    /// kann nur Rechtecke; deshalb wird verkleinert aufgenommen, weichgezeichnet und rund eingesetzt.
    /// </summary>
    internal sealed class Backdrop : IDisposable
    {
        private const int Shrink = 8;
        private readonly int[] _px;
        private readonly int _w, _h;
        private Bitmap _bitmap;
        public Rectangle Area { get; }

        /// <summary>Ab Windows 11 und Server 2025 kann sich das Dock selbst aus der Aufnahme heraushalten und bleibt so aktuell.</summary>
        public static bool Live => Environment.OSVersion.Version.Build >= 22000;
        public static bool Possible => !SystemInformation.TerminalServerSession && !SystemInformation.HighContrast;

        private Backdrop(Rectangle area, int[] px, int w, int h) { Area = area; _px = px; _w = w; _h = h; }

        /// <summary>self: sichtbares Dockfenster, das nicht mit aufs Bild soll. null, wenn das nicht geht.</summary>
        public static Backdrop Capture(Rectangle area, IntPtr self)
        {
            if (area.Width < Shrink || area.Height < Shrink) return null;
            if (self != IntPtr.Zero && !Native.SetWindowDisplayAffinity(self, 0x11)) return null; // WDA_EXCLUDEFROMCAPTURE
            int w = area.Width / Shrink, h = area.Height / Shrink;
            IntPtr screen = Native.GetDC(IntPtr.Zero), dc = Native.CreateCompatibleDC(screen);
            var info = new Native.BITMAPINFOHEADER { Size = 40, Width = w, Height = -h, Planes = 1, BitCount = 32 };
            IntPtr dib = Native.CreateDIBSection(dc, ref info, 0, out IntPtr bits, IntPtr.Zero, 0);
            try
            {
                if (dib == IntPtr.Zero) return null;
                IntPtr old = Native.SelectObject(dc, dib);
                Native.SetStretchBltMode(dc, 4); // HALFTONE: mittelt, statt Punkte auszulassen
                bool ok = Native.StretchBlt(dc, 0, 0, w, h, screen, area.X, area.Y, area.Width, area.Height, 0x00CC0020);
                Native.GdiFlush();
                var px = new int[w * h];
                if (ok) Marshal.Copy(bits, px, 0, px.Length);
                Native.SelectObject(dc, old);
                if (!ok) return null;
                for (int pass = 0; pass < 3; pass++) { Blur(px, w, h, 1, w); Blur(px, h, w, w, 1); }
                Enrich(px);
                return new Backdrop(area, px, w, h);
            }
            finally
            {
                if (self != IntPtr.Zero) Native.SetWindowDisplayAffinity(self, 0);
                if (dib != IntPtr.Zero) Native.DeleteObject(dib);
                Native.DeleteDC(dc);
                Native.ReleaseDC(IntPtr.Zero, screen);
            }
        }

        /// <summary>Gleitender Mittelwert über fünf Punkte; dreimal hintereinander fast eine Gaußkurve.</summary>
        private static void Blur(int[] px, int count, int lines, int step, int lineStep)
        {
            const int radius = 2;
            var line = new int[count];
            for (int l = 0; l < lines; l++)
            {
                int start = l * lineStep;
                for (int i = 0; i < count; i++) line[i] = px[start + i * step];
                for (int i = 0; i < count; i++)
                {
                    int r = 0, g = 0, b = 0;
                    for (int k = -radius; k <= radius; k++)
                    {
                        int c = line[Math.Max(0, Math.Min(count - 1, i + k))];
                        r += (c >> 16) & 255; g += (c >> 8) & 255; b += c & 255;
                    }
                    px[start + i * step] = r / 5 << 16 | g / 5 << 8 | b / 5;
                }
            }
        }

        /// <summary>Etwas kräftigere Farben wie bei Acryl und Aero.</summary>
        private static void Enrich(int[] px)
        {
            for (int i = 0; i < px.Length; i++)
            {
                int c = px[i], r = (c >> 16) & 255, g = (c >> 8) & 255, b = c & 255;
                float grey = r * 0.3f + g * 0.59f + b * 0.11f;
                int F(int v) => Math.Max(0, Math.Min(255, (int)(grey + (v - grey) * 1.3f)));
                px[i] = unchecked((int)0xFF000000) | F(r) << 16 | F(g) << 8 | F(b);
            }
        }

        public bool SameAs(Backdrop other)
        {
            if (other == null || other.Area != Area || other._px.Length != _px.Length) return false;
            for (int i = 0; i < _px.Length; i += 3)
            {
                int a = _px[i], b = other._px[i];
                if (Math.Abs(((a >> 16) & 255) - ((b >> 16) & 255)) + Math.Abs(((a >> 8) & 255) - ((b >> 8) & 255)) + Math.Abs((a & 255) - (b & 255)) > 9) return false;
            }
            return true;
        }

        /// <summary>Zeichnet den Ausschnitt "part" (Bildschirmpixel) nach "to". zoom unter 1 zeigt mehr, wie durch den Rand einer Linse.</summary>
        public void Draw(Graphics g, RectangleF part, RectangleF to)
        {
            if (_bitmap == null)
            {
                _bitmap = new Bitmap(_w, _h, PixelFormat.Format32bppRgb);
                BitmapData data = _bitmap.LockBits(new Rectangle(0, 0, _w, _h), ImageLockMode.WriteOnly, PixelFormat.Format32bppRgb);
                Marshal.Copy(_px, 0, data.Scan0, _px.Length);
                _bitmap.UnlockBits(data);
            }
            float fx = (float)_w / Area.Width, fy = (float)_h / Area.Height;
            var source = new RectangleF((part.X - Area.X) * fx, (part.Y - Area.Y) * fy, part.Width * fx, part.Height * fy);
            using (var attr = new ImageAttributes())
            {
                attr.SetWrapMode(WrapMode.TileFlipXY);
                g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                g.DrawImage(_bitmap, new[] { to.Location, new PointF(to.Right, to.Y), new PointF(to.X, to.Bottom) }, source, GraphicsUnit.Pixel, attr);
            }
        }

        /// <summary>Dunkelste und hellste Farbe im Ausschnitt, für die Prüfung der Lesbarkeit.</summary>
        public Color[] Extremes(Rectangle part)
        {
            var found = new List<Color>();
            for (int y = 0; y < _h; y += 2)
                for (int x = 0; x < _w; x += 2)
                    if (part.Contains(Area.X + x * Area.Width / _w, Area.Y + y * Area.Height / _h)) found.Add(Palette.Rgb(_px[y * _w + x] & 0xFFFFFF));
            if (found.Count == 0) return new[] { Color.Black, Color.White };
            found = found.OrderBy(Contrast.Luminance).ToList();
            return new[] { found[found.Count / 20], found[found.Count - 1 - found.Count / 20] };
        }

        public void Dispose() { _bitmap?.Dispose(); }
    }

    /// <summary>
    /// Taktgeber für Animationen: ein Bild je Bildwechsel des Monitors statt eines Timers, der nur
    /// etwa alle 16 ms und ungleichmäßig auslöst. Kommt das Zeichnen nicht hinterher, entfallen Bilder.
    /// </summary>
    internal sealed class FramePacer : IDisposable
    {
        private readonly SynchronizationContext _ui;
        private readonly AutoResetEvent _wake = new AutoResetEvent(false);
        private volatile bool _enabled, _closed;
        private int _pending;

        public event Action Tick;
        public bool Enabled => _enabled;

        public FramePacer(SynchronizationContext ui)
        {
            _ui = ui;
            new Thread(Run) { IsBackground = true, Name = "Bildtakt", Priority = ThreadPriority.AboveNormal }.Start();
        }

        public void Start() { if (_enabled) return; _enabled = true; _wake.Set(); }
        public void Stop() { _enabled = false; }
        public void Dispose() { _closed = true; _enabled = false; _wake.Set(); }

        private void Run()
        {
            var clock = System.Diagnostics.Stopwatch.StartNew();
            while (!_closed)
            {
                if (!_enabled) { _wake.WaitOne(); continue; }
                long before = clock.ElapsedMilliseconds;
                bool ok;
                try { ok = Native.DwmFlush() == 0; }
                catch (Exception ex) when (ex is DllNotFoundException || ex is EntryPointNotFoundException) { ok = false; }
                if (!ok || clock.ElapsedMilliseconds - before < 2) Thread.Sleep(7); // ohne Bildwechsel-Signal nicht im Kreis rennen
                if (!_enabled || Interlocked.Exchange(ref _pending, 1) == 1) continue;
                _ui.Post(_ => { try { if (_enabled) Tick?.Invoke(); } finally { _pending = 0; } }, null);
            }
        }
    }
}
