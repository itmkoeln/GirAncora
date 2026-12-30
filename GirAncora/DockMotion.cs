using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;

namespace GirAncora
{
    /// <summary>Weitere Bewegungen: Spirale, Blende und Karten beim Öffnen, Schließen in voller Länge, Klick und Dockwechsel.</summary>
    internal sealed partial class DockForm
    {
        /// <summary>Im Cover Flow liegen die Symbole nicht im Kreis, dort wäre es nur Gewimmel.</summary>
        private bool Swirls => (Opening == OpenStyle.Spiral || Opening == OpenStyle.Cards) && !IsFlow;
        private bool Aperture => Opening == OpenStyle.Iris || Opening == OpenStyle.Design && (Basis == DockDesign.Radar || Basis == DockDesign.Lens);

        private float ClosingSeconds
        {
            get
            {
                if (S.Closing == CloseStyle.Quick) return Fans || Opening == OpenStyle.Design ? 0.17f : 0.12f;
                return (S.Closing == CloseStyle.Reverse ? Math.Min(0.4f, OpenSeconds * 0.8f) : 0.3f) * (S.AnimationLevel == AnimationLevel.Subtle ? 0.8f : 1);
            }
        }

        /// <summary>Eigene Haltung beim Schließen; null = wie beim Öffnen, nur rückwärts.</summary>
        private Pose? ClosingPose(float t)
        {
            if (!_closing || S.Closing == CloseStyle.Quick || S.Closing == CloseStyle.Reverse) return null;
            float gone = 1 - Math.Max(0, Math.Min(1, t)), slow = gone * gone;
            var p = new Pose { Spread = 1, X = 1, Y = 1, Alpha = 1 - slow * slow };
            if (S.Closing == CloseStyle.Vortex) { p.Spread = p.X = p.Y = 1 - 0.92f * slow; p.Turn = slow * 3.4f * Strength; }
            else { p.Rise = slow * 30 * _scale; p.SX = 1 + 0.06f * slow; p.SY = 1 - 0.8f * slow; p.Alpha = 1 - slow; } // fällt in sich zusammen
            return p;
        }

        /// <summary>Anteil des i-ten Symbols, die Symbole folgen einander.</summary>
        private float SwirlAt(int index) { return Math.Max(0, Math.Min(1, (_open - 0.42f * index / Math.Max(1, _cells.Count)) / 0.58f)); }

        /// <summary>Spirale: aus der Mitte auf gewundener Bahn. Karten: vom ersten Platz aus auf dem Ring entlang.</summary>
        private PointF Swirl(PointF[] at, int i)
        {
            float e = Ease(SwirlAt(i));
            if (Opening == OpenStyle.Cards)
            {
                double from = Math.Atan2(at[0].Y, at[0].X), to = Math.Atan2(at[i].Y, at[i].X), way = to - from;
                while (way < -0.001) way += 2 * Math.PI; // immer im Uhrzeigersinn
                double r0 = Math.Sqrt(at[0].X * at[0].X + at[0].Y * at[0].Y), r1 = Math.Sqrt(at[i].X * at[i].X + at[i].Y * at[i].Y), r = r0 + (r1 - r0) * e, w = from + way * e;
                return e >= 1 ? at[i] : new PointF((float)(Math.Cos(w) * r), (float)(Math.Sin(w) * r));
            }
            double turn = -(1 - e) * 4.2 * Strength, cos = Math.Cos(turn), sin = Math.Sin(turn);
            return new PointF((float)((at[i].X * cos - at[i].Y * sin) * e), (float)((at[i].X * sin + at[i].Y * cos) * e));
        }

        /// <summary>Sieben Lamellen wie in einer Kamera. Die Kante wird nachgezogen, weil ein Zuschnitt in GDI+ keine weichen Ränder hat.</summary>
        private GraphicsPath Blades(float open, float reach)
        {
            const int n = 7;
            var points = new PointF[n];
            float r = Math.Max(1, reach * 1.14f * open);
            for (int i = 0; i < n; i++) { double w = i * 2 * Math.PI / n + (1 - open) * 1.5; points[i] = new PointF((float)Math.Cos(w) * r, (float)Math.Sin(w) * r); }
            var path = new GraphicsPath();
            path.AddPolygon(points);
            return path;
        }

        private void DrawNewYear(Graphics g, float r, string left, Color color)
        {
            DrawLine(g, (DateTime.Now.Year + 1).ToString(), new RectangleF(-r * 0.7f, -r * 0.62f, r * 1.4f, r * 0.34f), r * 0.24f, color, false);
            DrawLine(g, left, new RectangleF(-r * 0.92f, -r * 0.3f, r * 1.84f, r * 0.76f), r * (left.Length < 3 ? 0.62f : 0.5f), color, true);
        }

        // ------------------------------------------------------------------ Klick

        private void DrawClick(Graphics g, Cell c, float t, ref float size)
        {
            switch (S.ClickStyle)
            {
                case ClickStyle.None: return;
                case ClickStyle.Snap: // taucht ein und rastet mit kleinem Ruck wieder ein
                    size *= t < 0.18f ? 1 - 0.22f * t / 0.18f : 1 - 0.22f * (float)(Math.Exp(-9 * (t - 0.18f)) * Math.Cos((t - 0.18f) * 26));
                    return;
                case ClickStyle.Sparks:
                    float far = _layout.Icon * (0.5f + 0.62f * Ease(t)), drop = t * t * _layout.Icon * 0.28f, dot = Math.Max(0.8f, _layout.Icon * 0.065f * (1 - t));
                    InsideDisc(g, () =>
                    {
                        for (int i = 0; i < 12; i++)
                        {
                            double w = i * Math.PI / 6 + (c.Clicked % 7) * 0.13;
                            float r = far * (0.78f + 0.22f * ((i * 5 + c.Clicked) % 4) / 3f), x = c.Pos.X + (float)Math.Cos(w) * r, y = c.Pos.Y + (float)Math.Sin(w) * r + drop, tail = _layout.Icon * 0.17f * (1 - t);
                            Color color = i % 3 == 0 ? TextColor : _colors.Accent;
                            using (var pen = new Pen(Color.FromArgb((int)(240 * (1 - t) * (1 - t)), color), dot) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                                g.DrawLine(pen, x, y, x - (float)Math.Cos(w) * tail, y - (float)Math.Sin(w) * tail);
                        }
                    });
                    size *= 1 + 0.16f * (float)(Math.Exp(-6 * t) * Math.Sin(t * 13));
                    return;
                default:
                    // Ring in Akzentfarbe läuft nach außen und verblasst, das Symbol federt nach.
                    float ring = _layout.Icon * (0.55f + 0.42f * (1 - (1 - t) * (1 - t)));
                    using (var pen = new Pen(Accent((int)(230 * (1 - t) * (1 - t))), 3.2f * _scale * (1 - t) + 0.5f)) InsideDisc(g, () => g.DrawEllipse(pen, c.Pos.X - ring, c.Pos.Y - ring, ring * 2, ring * 2));
                    size *= 1 + 0.24f * (float)(Math.Exp(-5.2 * t) * Math.Sin(t * 15));
                    return;
            }
        }

        // ------------------------------------------------------------------ Wechsel des Docks

        private const float LeafMs = 460;
        private Bitmap _leafFrom;
        private long _leafAt;
        private int _leafDir;

        /// <summary>Hält das alte Dock fest; Render führt danach beide Bilder zusammen.</summary>
        private void StartLeaf(int direction)
        {
            DropLeaf();
            if (S.DockTurn == DockTurn.Grow || !UseAnimation || !Visible || _open < 1 || _surface == null || _layout == null) return;
            _leafFrom = _surface.Copy();
            _leafAt = _clock.ElapsedMilliseconds;
            _leafDir = direction < 0 ? -1 : 1;
        }

        private Size _fitSize;
        /// <summary>Beide Docks müssen ganz ins Fenster passen, beim Schieben samt Weg.</summary>
        private Size LeafRoom(Size need)
        {
            var both = new Size(Math.Max(need.Width, _leafFrom.Width), Math.Max(need.Height, _leafFrom.Height));
            _leafWide = both.Width;
            return S.DockTurn == DockTurn.Slide ? new Size((int)(both.Width * 0.8f) * 2, both.Height) : both;
        }
        private int _leafWide;

        private void DropLeaf() { _leafFrom?.Dispose(); _leafFrom = null; }

        /// <summary>Das neue Dock ist fertig gezeichnet; hier wird es mit dem alten zusammengesetzt.</summary>
        private void DrawLeaf(Graphics g)
        {
            if (_leafFrom == null) return;
            float t = (_clock.ElapsedMilliseconds - _leafAt) / LeafMs;
            if (t >= 1) { DropLeaf(); return; }
            float e = t < 0.5f ? 2 * t * t : 1 - 2 * (1 - t) * (1 - t);
            int full = _surface.Size.Width, h = _surface.Size.Height, w = Math.Min(full, Math.Max(1, _leafWide));
            using (Bitmap next = _surface.Copy())
            {
                g.ResetTransform();
                g.Clear(Color.Transparent);
                InterpolationMode old = g.InterpolationMode;
                g.InterpolationMode = InterpolationMode.Bilinear;
                void Face(Bitmap b, float left, float width, float light, float alpha)
                {
                    if (width < 0.004f || alpha <= 0.01f) return;
                    using (var attr = new ImageAttributes())
                    {
                        attr.SetColorMatrix(new ColorMatrix { Matrix00 = light, Matrix11 = light, Matrix22 = light, Matrix33 = alpha });
                        float bw = b.Width * width, x = full / 2f + left - bw / 2;
                        g.DrawImage(b, new Rectangle((int)Math.Round(x), (h - b.Height) / 2, Math.Max(1, (int)Math.Round(bw)), b.Height), 0, 0, b.Width, b.Height, GraphicsUnit.Pixel, attr);
                    }
                }
                switch (S.DockTurn)
                {
                    case DockTurn.Flip: // wie eine Münze: erst die alte, dann die neue Seite
                        float cos = (float)Math.Cos(e * Math.PI);
                        Face(cos > 0 ? _leafFrom : next, 0, Math.Abs(cos), 0.72f + 0.28f * Math.Abs(cos), 1);
                        break;
                    case DockTurn.Cube: // zwei Seiten eines Würfels, so verkleinert, dass er ins Fenster passt
                        double a = e * Math.PI / 2; float gone = (float)Math.Cos(a), come = (float)Math.Sin(a), fit = 1 / (gone + come);
                        float wOld = gone * fit, wNew = come * fit;
                        Face(_leafFrom, -_leafDir * w * (1 - wOld) / 2, wOld, 0.55f + 0.45f * gone, 1);
                        Face(next, _leafDir * w * (1 - wNew) / 2, wNew, 0.55f + 0.45f * come, 1);
                        break;
                    default:
                        Face(_leafFrom, -_leafDir * w * 0.3f * e, 1, 1, (1 - e) * (1 - e));
                        Face(next, _leafDir * w * 0.3f * (1 - e), 1, 1, 1 - (1 - e) * (1 - e));
                        break;
                }
                g.InterpolationMode = old;
            }
        }
    }
}
