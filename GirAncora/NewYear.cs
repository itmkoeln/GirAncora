using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace GirAncora
{
    /// <summary>Silvester: In der letzten Stunde zählt die Mitte des Docks herunter, um Mitternacht gibt es ein kurzes Feuerwerk.</summary>
    internal static class NewYear
    {
        private static readonly Timer Clock = new Timer { Interval = 250 };
        private static string _shown;
        private static Action _redraw, _midnight;

        private static bool On { get { Settings s = Features.Settings(); return s.NewYearShow && Mood.On && !Presenting.On; } }

        /// <summary>Restzeit bis zum neuen Jahr; null = es ist noch nicht so weit oder schon vorbei.</summary>
        public static string Left => On ? LeftAt(DateTime.Now) : null;
        internal static string LeftAt(DateTime now)
        {
            if (now.Month != 12 || now.Day != 31 || now.Hour != 23) return null;
            int s = (int)Math.Ceiling((new DateTime(now.Year + 1, 1, 1) - now).TotalSeconds);
            return s >= 60 ? (s / 60).ToString("00") + ":" + (s % 60).ToString("00") : s.ToString();
        }

        public static void Start(Action redraw, Action midnight) { _redraw = redraw; _midnight = midnight; Clock.Tick += (s, e) => Tick(); Watch(); }

        /// <summary>Alle 30 Sekunden; nur in der letzten Stunde läuft der schnelle Takt.</summary>
        public static void Watch() { if (Left != null && !Clock.Enabled) Clock.Start(); }

        private static void Tick()
        {
            string now = Left;
            if (now == _shown) return;
            bool over = now == null && _shown != null && _shown.Length < 3 && DateTime.Now.Month == 1; // nicht, wenn nur jemand abschaltet
            _shown = now;
            if (now == null) Clock.Stop();
            _redraw?.Invoke();
            if (over && On) _midnight?.Invoke();
        }

        /// <summary>Nie über einen Film oder ein Spiel im Vollbild.</summary>
        public static void Celebrate(Screen screen, bool moving, int year = 0)
        {
            IntPtr front = Native.GetForegroundWindow();
            if (front != IntPtr.Zero && AppWindows.IsFullscreen(front, Screen.FromHandle(front).Bounds)) return;
            new FireworksForm(screen, moving, year == 0 ? DateTime.Now.Year : year).Show();
        }
    }

    /// <summary>Durchsichtig über dem Bildschirm; Klicks gehen hindurch, nach zwanzig Sekunden ist es vorbei.</summary>
    internal sealed class FireworksForm : Form
    {
        private sealed class Spark { public float X, Y, Vx, Vy, Life, Age; public Color Color; }
        private static readonly int[] Bright = { 0xFFD54F, 0xFF6F61, 0x66E0A3, 0x64B5FF, 0xD58CFF, 0xFFFFFF, 0xFF9F43 };
        private readonly LayeredSurface _surface;
        private readonly Timer _tick = new Timer { Interval = 33 };
        private readonly System.Diagnostics.Stopwatch _clock = System.Diagnostics.Stopwatch.StartNew();
        private readonly List<Spark> _sparks = new List<Spark>();
        private readonly Random _random = new Random();
        private readonly string _text;
        private readonly bool _moving;
        private readonly float _scale;
        private double _last, _next;

        protected override bool ShowWithoutActivation => true;
        protected override CreateParams CreateParams { get { CreateParams p = base.CreateParams; p.ExStyle |= 0x80000 | 0x20 | 0x80 | 0x08000000 | 0x8; return p; } } // layered, durchlässig, Werkzeugfenster, ohne Fokus, oben

        public FireworksForm(Screen screen, bool moving, int year)
        {
            _moving = moving; _text = L.T("NewYearWish", year); _scale = DeviceDpi / 96f;
            Text = _text; AutoScaleMode = AutoScaleMode.None; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual;
            Rectangle a = screen.Bounds;
            var size = new Size(Math.Min(a.Width, 2200), Math.Min(a.Height, 1300)); // mehr Fläche kostet nur Rechenzeit
            Bounds = new Rectangle(a.X + (a.Width - size.Width) / 2, a.Y + (a.Height - size.Height) / 2, size.Width, size.Height);
            _surface = new LayeredSurface(size);
            _tick.Tick += (s, e) => Draw();
            Shown += (s, e) => { Draw(); _tick.Start(); };
            FormClosed += (s, e) => { _tick.Dispose(); _surface.Dispose(); };
        }

        private void Burst()
        {
            float x = Width * (0.14f + 0.72f * (float)_random.NextDouble()), y = Height * (0.12f + 0.42f * (float)_random.NextDouble()), power = (150 + 190 * (float)_random.NextDouble()) * _scale;
            Color one = Palette.Rgb(Bright[_random.Next(Bright.Length)]), two = Palette.Rgb(Bright[_random.Next(Bright.Length)]);
            int n = 70;
            for (int i = 0; i < n; i++)
            {
                double w = i * 2 * Math.PI / n + _random.NextDouble() * 0.1, v = power * (i % 3 == 0 ? 0.55 : 0.85 + 0.3 * _random.NextDouble());
                _sparks.Add(new Spark { X = x, Y = y, Vx = (float)(Math.Cos(w) * v), Vy = (float)(Math.Sin(w) * v), Life = 1.5f + 1.1f * (float)_random.NextDouble(), Color = i % 3 == 0 ? two : one });
            }
        }

        private void Draw()
        {
            double t = _clock.Elapsed.TotalSeconds, end = _moving ? 20 : 8;
            if (t >= end) { _tick.Stop(); Close(); return; }
            float dt = (float)Math.Min(0.1, t - _last); _last = t;
            Graphics g = _surface.Graphics;
            g.Clear(Color.Transparent);
            if (_moving)
            {
                if (t >= _next && t < end - 3) { Burst(); if (_random.Next(3) == 0) Burst(); _next = t + 0.35 + 0.55 * _random.NextDouble(); }
                foreach (Spark p in _sparks)
                {
                    p.Age += dt; float slow = (float)Math.Exp(-1.5 * dt);
                    p.Vx *= slow; p.Vy = p.Vy * slow + 105 * _scale * dt; p.X += p.Vx * dt; p.Y += p.Vy * dt;
                    float f = 1 - p.Age / p.Life; if (f <= 0) continue;
                    using (var pen = new Pen(Color.FromArgb((int)(255 * Math.Min(1, f * 1.6f)), p.Color), (1.2f + 2 * f) * _scale) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                        g.DrawLine(pen, p.X, p.Y, p.X - p.Vx * 0.045f, p.Y - p.Vy * 0.045f);
                }
                _sparks.RemoveAll(p => p.Age >= p.Life);
            }
            float show = (float)Math.Min(Math.Min(1, t / 0.5), Math.Max(0, Math.Min(1, (end - 1 - t) / 1.2)));
            if (show > 0.01f)
                using (var path = new GraphicsPath()) using (FontFamily family = SystemFonts.MessageBoxFont.FontFamily) using (var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                {
                    path.AddString(_text, family, (int)FontStyle.Bold, Math.Min(Width / 16f, 110 * _scale), new RectangleF(0, Height * 0.56f, Width, Height * 0.3f), format);
                    using (var edge = new Pen(Color.FromArgb((int)(210 * show), 14, 18, 34), 9 * _scale) { LineJoin = LineJoin.Round }) g.DrawPath(edge, path);
                    using (var fill = new SolidBrush(Color.FromArgb((int)(255 * show), 255, 224, 130))) g.FillPath(fill, path);
                }
            _surface.Present(Handle, Location, 255);
        }
    }
}
