using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace GirAncora
{
    /// <summary>Startbild im gewählten Design: erscheint kurz in der Mitte, nimmt keinen Fokus und lässt Klicks durch.</summary>
    internal sealed class SplashForm : Form
    {
        private const double In = 0.25, Stay = 1.3, Out = 0.35;
        private readonly Timer _timer = new Timer { Interval = 16 };
        private readonly System.Diagnostics.Stopwatch _clock = System.Diagnostics.Stopwatch.StartNew();
        private readonly LayeredSurface _surface;
        private readonly Point _at;

        /// <summary>Zeigt das Bild und ruft danach auf, was folgen soll.</summary>
        public static void Run(DockDesign design, int transparency, Action then)
        {
            var form = new SplashForm(design, transparency);
            form.FormClosed += (s, e) => then();
            form.Show();
        }

        private SplashForm(DockDesign design, int transparency)
        {
            FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual; AutoScaleMode = AutoScaleMode.None; Text = "GirAncora";
            Rectangle area = Screen.PrimaryScreen.WorkingArea;
            float scale = Native.ScaleAt(new Point(area.X + area.Width / 2, area.Y + area.Height / 2));
            int size = (int)(320 * scale);
            Size = new Size(size, size);
            _at = new Point(area.X + (area.Width - size) / 2, area.Y + (area.Height - size) / 2);
            Location = _at;
            _surface = new LayeredSurface(Size);
            Draw(_surface.Graphics, design, transparency, size, scale);
            _timer.Tick += (s, e) => Step();
        }

        protected override bool ShowWithoutActivation => true;
        protected override CreateParams CreateParams { get { CreateParams p = base.CreateParams; p.ExStyle |= Native.WS_EX_TOOLWINDOW | 0x80000 | 0x08000000 | 0x20; return p; } } // Ebene, nie aktiv, durchlässig

        protected override void OnShown(EventArgs e) { base.OnShown(e); _clock.Restart(); Step(); _timer.Start(); }

        private void Step()
        {
            double t = _clock.Elapsed.TotalSeconds;
            if (t >= In + Stay + Out) { _timer.Stop(); Close(); return; }
            double alpha = t < In ? t / In : t > In + Stay ? 1 - (t - In - Stay) / Out : 1;
            _surface.Present(Handle, _at, (byte)(255 * Math.Clamp(alpha, 0, 1)));
        }

        protected override void Dispose(bool disposing) { if (disposing) { _timer.Dispose(); _surface.Dispose(); } base.Dispose(disposing); }

        private static void Draw(Graphics g, DockDesign d, int transparency, int size, float s)
        {
            Palette p = Palette.Read(Features.Settings()), dock = Designs.Colors(p, d), hub = p.HighContrast ? dock : Designs.HubColors(d) ?? dock;
            float c = size / 2f, r = 138 * s;
            var disc = new RectangleF(c - r, c - r, r * 2, r * 2);
            int fill = Math.Max(60, 100 - transparency); // auch bei klarem Glas lesbar
            using (var b = new SolidBrush(Color.FromArgb(255 * fill / 100, dock.Back))) g.FillEllipse(b, disc);
            if (!p.HighContrast) Designs.Surface(g, d, disc, dock, fill / 100f, s);
            using (Stream stream = typeof(SplashForm).Assembly.GetManifestResourceStream("GirAncora.png")) using (var logo = new Bitmap(stream)) IconImage.Draw(g, logo, new RectangleF(c - 46 * s, c - 78 * s, 92 * s, 92 * s));
            // Ein Schild in den Farben der Mitte hält die Schrift auf jedem Muster lesbar.
            var sign = Rectangle.Round(new RectangleF(c - 88 * s, c + 26 * s, 176 * s, 58 * s));
            Modern.Box(g, sign, (int)(12 * s), hub.Back, Contrast.Mix(hub.Back, hub.Text, 0.25f));
            using (var big = new Font("Segoe UI", 22 * s, FontStyle.Bold, GraphicsUnit.Pixel)) using (var small = new Font("Segoe UI", 12.5f * s, GraphicsUnit.Pixel)) using (var ink = new SolidBrush(hub.Text)) using (var f = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                g.DrawString("GirAncora", big, ink, new RectangleF(sign.X, sign.Y + 3 * s, sign.Width, 32 * s), f);
                g.DrawString(typeof(SplashForm).Assembly.GetName().Version.ToString(3), small, ink, new RectangleF(sign.X, sign.Y + 33 * s, sign.Width, 20 * s), f);
            }
        }
    }

    /// <summary>Look-Zeitreise: ein Regler von 1981 bis heute, das Dock zeigt jedes Design sofort.</summary>
    internal sealed class TimeTravelForm : Form
    {
        private static readonly (int Year, DockDesign Design)[] Line =
        {
            (1981, DockDesign.DosText), (1985, DockDesign.Win1), (1985, DockDesign.Gem), (1985, DockDesign.Amiga), (1987, DockDesign.RiscOs), (1989, DockDesign.NextStep), (1990, DockDesign.OpenWindows), (1991, DockDesign.System7), (1992, DockDesign.Win31), (1993, DockDesign.Cde), (1993, DockDesign.Irix),
            (1995, DockDesign.WinBob), (1995, DockDesign.Win95), (1995, DockDesign.BeOS), (1996, DockDesign.WinNT4), (1996, DockDesign.Palm), (1996, DockDesign.OS2), (1997, DockDesign.Enlightenment), (1997, DockDesign.SkinPlayer), (1997, DockDesign.Platinum), (1997, DockDesign.Rhapsody), (1998, DockDesign.WinPlus),
            (2000, DockDesign.Win2000), (2000, DockDesign.PocketPc), (2000, DockDesign.WinMe), (2001, DockDesign.Aqua), (2001, DockDesign.Luna), (2002, DockDesign.Symbian), (2002, DockDesign.Kde3), (2002, DockDesign.Gnome2), (2002, DockDesign.MediaCenter), (2003, DockDesign.BrushedMetal), (2003, DockDesign.Plex), (2004, DockDesign.Slate), (2005, DockDesign.Royale),
            (2006, DockDesign.Lxde), (2007, DockDesign.VistaBasic), (2009, DockDesign.WebOs), (2009, DockDesign.Aero), (2010, DockDesign.Phone7), (2010, DockDesign.Unity), (2011, DockDesign.Mate), (2011, DockDesign.Cinnamon), (2012, DockDesign.Win8), (2012, DockDesign.Phone8), (2014, DockDesign.Plasma), (2015, DockDesign.Win10), (2021, DockDesign.Android),
            (2021, DockDesign.Gnome), (2021, DockDesign.Windows11), (2024, DockDesign.Cosmic), (2025, DockDesign.LiquidPhone), (2025, DockDesign.Liquid)
        };

        private readonly Action<DockDesign> _show;
        private readonly TrackBar _bar = new TrackBar { Minimum = 0, Maximum = Line.Length - 1, TickStyle = TickStyle.None, LargeChange = 5, AutoSize = false, Height = 34, Width = 420 };
        private readonly Label _year = new Label { AutoSize = false, Width = 420, Height = 54, TextAlign = ContentAlignment.MiddleCenter }, _name = new Label { AutoSize = false, Width = 420, Height = 26, TextAlign = ContentAlignment.MiddleCenter, UseMnemonic = false };
        private readonly Button _play = new Button { AutoSize = true, MinimumSize = new Size(120, 28) };
        private readonly Timer _timer = new Timer { Interval = 1800 };
        private bool _ready;

        public DockDesign Design => Line[_bar.Value].Design;

        public TimeTravelForm(DockDesign now, Action<DockDesign> show)
        {
            _show = show;
            Dialogs.Setup(this, L.T("TimeTravel"));
            StartPosition = FormStartPosition.CenterParent;
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            SuspendLayout();
            _year.Font = new Font(Font.FontFamily, 24, FontStyle.Bold);
            _bar.AccessibleName = L.T("TimeTravel");
            int at = Array.FindIndex(Line, l => l.Design == OwnDesigns.BaseOf(now));
            _bar.Value = at < 0 ? 0 : at;
            TableLayoutPanel t = Dialogs.Table(1);
            foreach (Control c in new Control[] { _year, _name, _bar, _play }) { t.RowCount++; t.RowStyles.Add(new RowStyle(SizeType.AutoSize)); c.Anchor = AnchorStyles.Top; t.Controls.Add(c, 0, t.RowCount - 1); }
            Controls.Add(t);
            Controls.Add(Dialogs.OkCancel(this));
            _bar.ValueChanged += (s, e) => Pick();
            _play.Click += (s, e) => Play(!_timer.Enabled);
            _timer.Tick += (s, e) => { if (_bar.Value < _bar.Maximum) _bar.Value++; else Play(false); };
            Play(false);
            Pick();
            ThemedControls.Apply(this);
            ResumeLayout(true);
            Shown += (s, e) => { _ready = true; Pick(); };
            FormClosed += (s, e) => _timer.Dispose();
        }

        private void Play(bool on)
        {
            _timer.Enabled = on;
            _play.Text = on ? "❚❚  " + L.T("TimeStop") : "▶  " + L.T("TimePlay");
            if (on && _bar.Value == _bar.Maximum) _bar.Value = 0;
        }

        private void Pick()
        {
            _year.Text = Line[_bar.Value].Year.ToString();
            _name.Text = Designs.Name(Design);
            _bar.AccessibleDescription = _year.Text + ", " + _name.Text;
            if (_ready) _show(Design);
        }
    }
}
