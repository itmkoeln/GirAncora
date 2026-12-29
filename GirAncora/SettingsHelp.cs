using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Text;
using System.Windows.Forms;

namespace GirAncora
{
    /// <summary>Fragezeichen hinter Einstellungen, deren Wirkung der Name allein nicht verrät. Selbsterklärendes bekommt keines.</summary>
    internal sealed partial class SettingsForm
    {
        private readonly Dictionary<string, string> _why = new Dictionary<string, string>
        {
            [L.T("Shape")] = L.T("WhyShape"),
            [L.T("CounterRotate")] = L.T("WhyCounterRotate"),
            [L.T("IconPack")] = L.T("WhyIconPack"),
            [L.T("LiveBack")] = L.T("WhyLiveBack"),
            [L.T("SystemIconStyle")] = L.T("WhySystemIconStyle"),
            [L.T("CheckContrast")] = L.T("WhyCheckContrast"),
            [L.T("Layer")] = L.T("WhyLayer"),
            [L.T("OpenAt")] = L.T("WhyOpenAt"),
            [L.T("ScreenEdge")] = L.T("WhyScreenEdge"),
            [L.T("MiniDock")] = L.T("WhyMiniDock"),
            [L.T("SwitchToWindow")] = L.T("WhySwitchToWindow"),
            [L.T("HoverFan")] = L.T("WhyHoverFan"),
            [L.T("GroupHover")] = L.T("WhyGroupHover"),
            [L.T("OpenLinks")] = L.T("WhyOpenLinks"),
            [L.T("DockLocked")] = L.T("WhyDockLocked"),
            [L.T("FlickLaunch")] = L.T("WhyFlickLaunch"),
            [L.T("DwellClick")] = L.T("WhyDwellClick"),
            [L.T("KeepOnScreen")] = L.T("WhyKeepOnScreen"),
            [L.T("TouchPercent")] = L.T("WhyTouchPercent"),
            [L.T("BadgeUnread")] = L.T("WhyBadgeUnread"),
            [L.T("RunningHere")] = L.T("WhyRunningHere"),
            [L.T("OpenHere")] = L.T("WhyOpenHere"),
            [L.T("Orbit")] = L.T("WhyOrbit"),
            [L.T("RatesCheck")] = L.T("WhyRatesCheck"),
            [L.T("HideOnClickOutside")] = L.T("WhyHideOnClickOutside"),
        };

        /// <summary>named: Beschriftung oder Schalter mit Text; input: was beim Vorlesen die Erklärung bekommt.</summary>
        private void Explain(Control named, Control input)
        {
            if (!_why.TryGetValue(named.Text.Trim(), out string why)) return;
            input.AccessibleDescription = why;
            var mark = new HelpMark(why) { AccessibleName = why };
            string tip = Wrap(why, 56);
            _tips.SetToolTip(mark, tip);
            _tips.AutoPopDelay = 20000;
            _tips.InitialDelay = 250;
            if (!_tips.OwnerDraw && ThemedControls.Current is Palette p && !p.HighContrast) // sonst weiß auf dunklen Fenstern
            {
                _tips.OwnerDraw = true; _tips.BackColor = p.Control; _tips.ForeColor = p.Text;
                _tips.Draw += (s, e) => { e.DrawBackground(); e.DrawBorder(); e.DrawText(TextFormatFlags.Left | TextFormatFlags.VerticalCenter); };
            }
            mark.Click += (s, e) => _tips.Show(tip, mark, 0, mark.Height + 4, 15000); // Finger kennen kein Schweben
            named.Controls.Add(mark);
            void Place() { mark.Place(named); }
            named.SizeChanged += (s, e) => Place();
            named.FontChanged += (s, e) => Place();
            named.HandleCreated += (s, e) => Place();
            Place();
        }

        private static string Wrap(string text, int most)
        {
            var b = new StringBuilder(); int line = 0;
            foreach (string word in text.Split(' '))
            {
                if (line > 0 && line + word.Length > most) { b.Append('\n'); line = 0; }
                else if (line > 0) { b.Append(' '); line++; }
                b.Append(word); line += word.Length;
            }
            return b.ToString();
        }

        private sealed class HelpMark : Control
        {
            public HelpMark(string text)
            {
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
                SetStyle(ControlStyles.Selectable, false);
                TabStop = false;
                AccessibleRole = AccessibleRole.HelpBalloon;
                Cursor = Cursors.Help;
                Text = "?";
            }

            /// <summary>Direkt hinter dem Text; bei Schaltern über die ganze Breite nie unter den Schalter.</summary>
            public void Place(Control named)
            {
                int size = Modern.U(named, 16), gap = Modern.U(named, 7);
                if (named is Label label && label.Padding.Right != size + gap) label.Padding = new Padding(label.Padding.Left, label.Padding.Top, size + gap, label.Padding.Bottom);
                int text = TextRenderer.MeasureText(named.Text, named.Font, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding | TextFormatFlags.SingleLine).Width;
                int from = named is CheckBox c && (c.Tag as string) != Modern.Switch ? Modern.U(named, 45) : Modern.U(named, 2);
                int last = named is CheckBox ? named.Width - Modern.U(named, (named.Tag as string) == Modern.Switch ? 44 : 0) - size : named.Width - size;
                Bounds = new Rectangle(Math.Max(0, Math.Min(from + text + gap, last)), Math.Max(0, (named.Height - size) / 2), size, size);
            }

            protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); Invalidate(); }
            protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); Invalidate(); }

            protected override void OnPaint(PaintEventArgs e)
            {
                Palette p = ThemedControls.Current;
                Color under = Parent?.Parent?.BackColor ?? BackColor, text = p?.Text ?? SystemColors.WindowText;
                bool hot = ClientRectangle.Contains(PointToClient(Cursor.Position));
                Color line = p == null ? text : hot ? Contrast.Ensure(p.Accent, under, p.Text, Contrast.Text) : Contrast.Mix(under, text, 0.62f);
                using (var b = new SolidBrush(under)) e.Graphics.FillRectangle(b, ClientRectangle);
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var pen = new Pen(line, Math.Max(1f, Width / 16f))) e.Graphics.DrawEllipse(pen, 1, 1, Width - 3, Height - 3);
                using (var font = new Font(Font.FontFamily, Height * 0.62f, FontStyle.Bold, GraphicsUnit.Pixel))
                    TextRenderer.DrawText(e.Graphics, "?", font, ClientRectangle, line, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }
        }
    }
}
