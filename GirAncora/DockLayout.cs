using System;
using System.Collections.Generic;
using System.Drawing;

namespace GirAncora
{
    /// <summary>Berechnet die Positionen der Symbole relativ zur Dockmitte.</summary>
    internal sealed class DockLayout
    {
        private const double Tau = Math.PI * 2;
        private readonly Settings _s;
        private readonly float _scale, _iconGap, _ringGap;
        private readonly List<Ring> _rings = new List<Ring>();
        private readonly List<PointD> _spiral = new List<PointD>(); // X = Radius, Y = Winkel

        private struct PointD { public double X, Y; }
        private sealed class Ring { public int Count; public double A, B; public double[] Arc; }

        private float Edge => (_s.Labels == LabelMode.Always ? 30 : 16) * _scale;

        public int Count { get; }
        public int Rings => _s.Shape == DockShape.Spiral ? 1 : _rings.Count;
        public float Icon { get; }
        /// <summary>Verfügbare Breite einer dauerhaften Beschriftung.</summary>
        public float LabelWidth => Icon + _iconGap * 0.9f;
        /// <summary>Halbachsen der Hintergrundfläche.</summary>
        public SizeF Extent { get; private set; }
        public float HubRadius { get; }
        /// <summary>Drehwinkel, der genau ein Symbol weiterdreht.</summary>
        public double Step { get; private set; } = Tau / 8;

        public DockLayout(int count, Settings settings, float scale)
        {
            Count = count;
            _s = settings;
            _scale = scale;
            Icon = settings.IconSize * scale;
            // Dauerhafte Beschriftungen brauchen Platz neben und unter dem Symbol.
            bool labels = settings.Labels == LabelMode.Always;
            _iconGap = (labels ? Math.Max(settings.IconSpacing, 46) : settings.IconSpacing) * scale;
            _ringGap = (labels ? Math.Max(settings.RingSpacing, 40) : settings.RingSpacing) * scale;
            float inner = Math.Max(settings.InnerRadius * scale, Icon * 1.1f);
            HubRadius = Math.Min(inner - Icon * 0.62f, inner * 0.52f);
            if (settings.Shape == DockShape.Spiral) BuildSpiral(inner);
            else BuildRings(inner);
        }

        private void BuildRings(double radius)
        {
            double cell = Icon + _iconGap;
            double ringStep = Icon + _ringGap;
            double stretch = _s.Shape == DockShape.Ellipse ? _s.EllipsePercent / 100.0 : 1;
            // Beim Oval wird nur die Differenz der Halbachsen addiert, damit die Ringe gleich weit auseinanderliegen.
            double extraA = radius * (stretch - 1);
            var capacities = new List<int>();
            int total = 0;
            do
            {
                var ring = new Ring { A = radius + extraA, B = radius };
                ring.Arc = ArcTable(ring.A, ring.B);
                capacities.Add(Math.Max(1, (int)(ring.Arc[ring.Arc.Length - 1] / cell)));
                total += capacities[capacities.Count - 1];
                _rings.Add(ring);
                radius += ringStep;
            } while (total < Count);

            // Gleichmäßig auf alle Ringe verteilen, statt den äußeren fast leer zu lassen.
            int left = Count, room = total;
            for (int r = 0; r < _rings.Count; r++)
            {
                _rings[r].Count = Math.Min(capacities[r], (int)Math.Ceiling((double)left * capacities[r] / room));
                left -= _rings[r].Count;
                room -= capacities[r];
            }
            if (_rings[0].Count > 0) Step = Tau / _rings[0].Count;
            Ring outer = _rings[_rings.Count - 1];
            float pad = Icon * 0.5f + Edge;
            Extent = new SizeF((float)outer.A + pad, (float)outer.B + pad);
        }

        private void BuildSpiral(double inner)
        {
            double cell = Icon + _iconGap;
            double pitch = (Icon + _ringGap) / Tau;
            double angle = 0, max = inner;
            for (int i = 0; i < Count; i++)
            {
                double r = inner + pitch * angle;
                _spiral.Add(new PointD { X = r, Y = angle });
                max = r;
                angle += cell / r;
            }
            Step = cell / inner;
            float e = (float)max + Icon * 0.5f + Edge;
            Extent = new SizeF(e, e);
        }

        /// <summary>Positionen bei gegebener Drehung; das erste Symbol steht bei 0 oben.</summary>
        public PointF[] Positions(double rotation, float spread)
        {
            var result = new PointF[Count];
            int n = 0;
            if (_s.Shape == DockShape.Spiral)
            {
                foreach (PointD p in _spiral)
                {
                    double a = p.Y + rotation - Math.PI / 2;
                    result[n++] = new PointF((float)(Math.Cos(a) * p.X * spread), (float)(Math.Sin(a) * p.X * spread));
                }
                return result;
            }
            for (int r = 0; r < _rings.Count; r++)
            {
                Ring ring = _rings[r];
                double dir = _s.CounterRotate && r % 2 == 1 ? -1 : 1;
                for (int i = 0; i < ring.Count; i++)
                {
                    double t = (double)i / ring.Count + dir * rotation / Tau;
                    double a = AngleAt(ring, t - Math.Floor(t)) - Math.PI / 2;
                    result[n++] = new PointF((float)(Math.Cos(a) * ring.A * spread), (float)(Math.Sin(a) * ring.B * spread));
                }
            }
            return result;
        }

        private const int Samples = 720;

        private static double[] ArcTable(double a, double b)
        {
            var arc = new double[Samples + 1];
            double px = 0, py = -b;
            for (int i = 1; i <= Samples; i++)
            {
                double w = Tau * i / Samples - Math.PI / 2;
                double x = Math.Cos(w) * a, y = Math.Sin(w) * b;
                arc[i] = arc[i - 1] + Math.Sqrt((x - px) * (x - px) + (y - py) * (y - py));
                px = x; py = y;
            }
            return arc;
        }

        /// <summary>Winkel an einem Anteil der Bogenlänge, damit auch im Oval alle Abstände gleich sind.</summary>
        private static double AngleAt(Ring ring, double fraction)
        {
            if (ring.A == ring.B) return fraction * Tau;
            double target = fraction * ring.Arc[Samples];
            int i = Array.BinarySearch(ring.Arc, target);
            if (i < 0) i = ~i;
            if (i <= 0) return 0;
            double from = ring.Arc[i - 1], to = ring.Arc[i];
            return Tau * (i - 1 + (target - from) / (to - from)) / Samples;
        }
    }
}
