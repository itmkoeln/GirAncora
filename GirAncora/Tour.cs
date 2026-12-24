using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace GirAncora
{
    /// <summary>Kurze Tour mit wenigen Karten, einmal nach der Einrichtung oder einem größeren Update, jederzeit über das Menü.</summary>
    internal sealed class TourForm : Form
    {
        /// <summary>Erhöhen, wenn die Tour Neues zeigt; dann erscheint sie einmalig wieder.</summary>
        public const string Edition = "1.12";

        private readonly string[] _titles, _texts;
        private readonly Label _title = new Label { AutoSize = false, Width = 400, Height = 34, Location = new Point(24, 224), TextAlign = ContentAlignment.MiddleCenter };
        private readonly Label _text = new Label { AutoSize = false, Width = 400, Height = 92, Location = new Point(24, 262), TextAlign = ContentAlignment.TopCenter };
        private readonly Picture _picture = new Picture { Size = new Size(200, 200), Location = new Point(124, 16) };
        private readonly Button _next, _back, _skip;
        private int _at;

        /// <summary>Der Benutzer möchte danach die ganze Liste der Änderungen sehen.</summary>
        public bool WantsNews { get; private set; }

        public TourForm(ShortcutMap keys)
        {
            _titles = L.T("TourTitles").Split(';').Select(t => t.Trim()).ToArray();
            _texts = new[] { L.T("Tour1", keys[DockAction.Search]), L.T("Tour2"), L.T("Tour3"), L.T("Tour4"), L.T("Tour5") };
            Dialogs.Setup(this, L.T("TourTitle"));
            SuspendLayout();
            ClientSize = new Size(448, 420);
            _title.Font = new Font(SystemFonts.MessageBoxFont.FontFamily, 14f, FontStyle.Bold);
            _skip = Make(L.T("TourSkip"), 16, () => { WantsNews = _at == _titles.Length - 1; Close(); });
            _back = Make(L.T("TourBack"), 218, () => Show(_at - 1));
            _next = Make(L.T("TourNext"), 326, () => { if (_at + 1 < _titles.Length) Show(_at + 1); else Close(); });
            _next.DialogResult = DialogResult.OK; // Akzentfarbe
            AcceptButton = _next;
            CancelButton = _skip;
            Controls.AddRange(new Control[] { _picture, _title, _text, _skip, _back, _next });
            ThemedControls.Apply(this);
            _next.DialogResult = _skip.DialogResult = DialogResult.None;
            ResumeLayout(true);
            ActiveControl = _next;
            Show(0);
        }

        private Button Make(string text, int x, Action click)
        {
            var b = new Button { Text = text, Size = new Size(106, 32), Location = new Point(x, 372) };
            b.Click += (s, e) => click();
            return b;
        }

        private void Show(int card)
        {
            _at = Math.Max(0, Math.Min(_titles.Length - 1, card));
            bool last = _at == _titles.Length - 1;
            _title.Text = _titles[_at];
            _text.Text = _texts[_at];
            _picture.Card = _at;
            _picture.Count = _titles.Length;
            _picture.Invalidate();
            _back.Enabled = _at > 0;
            _next.Text = last ? L.T("SetupDone") : L.T("TourNext");
            _skip.Text = last ? L.T("News") : L.T("TourSkip");
        }

        /// <summary>Kleine Zeichnung des Docks, je Karte mit einem anderen Akzent.</summary>
        private sealed class Picture : Control
        {
            public int Card, Count;
            public Picture() { DoubleBuffered = true; TabStop = false; AccessibleRole = AccessibleRole.Graphic; }

            protected override void OnPaint(PaintEventArgs e)
            {
                Palette p = ThemedControls.Current;
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                float u = Width / 200f;
                g.ScaleTransform(u, u);
                g.TranslateTransform(100, 92);
                Color accent = p.Accent, face = Contrast.Mix(p.Back, p.Text, 0.10f), tile = Contrast.Mix(p.Back, p.Text, 0.28f);
                using (var b = new SolidBrush(face)) g.FillEllipse(b, -86, -86, 172, 172);
                for (int i = 0; i < 8; i++)
                {
                    double a = Math.PI * 2 * i / 8 - Math.PI / 2;
                    bool hot = Card == 1 && i == 1 || Card == 4 && i == 2;
                    float s = hot ? 17 : 12, x = (float)Math.Cos(a) * 60, y = (float)Math.Sin(a) * 60;
                    using (GraphicsPath path = Round(x - s, y - s, s * 2, s * 2, s * 0.45f))
                    using (var b = new SolidBrush(hot ? accent : Card == 3 ? Rainbow(i) : tile)) g.FillPath(b, path);
                }
                using (var b = new SolidBrush(Contrast.Mix(p.Back, p.Text, 0.04f))) g.FillEllipse(b, -32, -32, 64, 64);
                using (var pen = new Pen(accent, 4) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                using (var brush = new SolidBrush(accent))
                    switch (Card)
                    {
                        case 0: g.DrawEllipse(pen, -14, -15, 22, 22); g.DrawLine(pen, 5, 4, 15, 14); break;
                        case 1: // Blatt auf dem Weg zum Programm
                            g.DrawLines(pen, new[] { new PointF(-10, -14), new PointF(4, -14), new PointF(11, -7), new PointF(11, 14), new PointF(-10, 14), new PointF(-10, -14) }); break;
                        case 2: for (int i = -1; i <= 1; i++) { float r = i == 0 ? 6 : 4; g.FillEllipse(brush, i * 15 - r, -r, r * 2, r * 2); } break;
                        case 3: using (var font = new Font("Segoe UI", 15, FontStyle.Bold, GraphicsUnit.Pixel)) TextOn(g, "12:00", font, p.Text); break;
                        default: g.DrawLine(pen, -8, 0, 34, 0); g.DrawLines(pen, new[] { new PointF(25, -8), new PointF(34, 0), new PointF(25, 8) }); break;
                    }
                for (int i = 0; i < Count; i++)
                    using (var b = new SolidBrush(i == Card ? accent : tile)) g.FillEllipse(b, (i - (Count - 1) / 2f) * 14 - 3, 96, 6, 6);
            }

            private static void TextOn(Graphics g, string text, Font font, Color color)
            {
                using (var b = new SolidBrush(color))
                using (var f = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center }) g.DrawString(text, font, b, new RectangleF(-32, -30, 64, 62), f);
            }

            private static Color Rainbow(int i)
            {
                int[] c = { 0x2B6CC4, 0x8A3FC0, 0xC22F78, 0xC4312B, 0xD86A0A, 0xB08200, 0x1F865A, 0x4C7F8C };
                return Palette.Rgb(c[i]);
            }

            private static GraphicsPath Round(float x, float y, float w, float h, float r)
            {
                var p = new GraphicsPath();
                p.AddArc(x, y, r * 2, r * 2, 180, 90); p.AddArc(x + w - r * 2, y, r * 2, r * 2, 270, 90);
                p.AddArc(x + w - r * 2, y + h - r * 2, r * 2, r * 2, 0, 90); p.AddArc(x, y + h - r * 2, r * 2, r * 2, 90, 90);
                p.CloseFigure();
                return p;
            }
        }
    }

    /// <summary>Ab und zu ein Tipp: frühestens zwei Tage nach der Tour, höchstens alle vier Tage, jeder nur einmal.</summary>
    internal static class Tips
    {
        public static string Next(Settings settings)
        {
            LocalState local = LocalState.Current;
            string[] all = L.T("Tips").Split(';').Select(t => t.Trim()).ToArray();
            if (!settings.ShowTips || local.TipsShown >= all.Length || local.TourSeen == null) return null;
            if (local.LastTip == default(DateTime)) { local.LastTip = DateTime.UtcNow.AddDays(-2); local.Save(); return null; }
            if (DateTime.UtcNow - local.LastTip < TimeSpan.FromDays(4)) return null;
            string tip = all[local.TipsShown];
            local.TipsShown++;
            local.LastTip = DateTime.UtcNow;
            local.Save();
            return tip;
        }
    }
}
