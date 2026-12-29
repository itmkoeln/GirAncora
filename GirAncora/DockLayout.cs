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
        public int Rings => _s.Shape == DockShape.Spiral || IsFlow ? 1 : _rings.Count;
        public bool IsFlow => _s.Shape == DockShape.CoverFlow;
        private bool IsHalf => _s.Shape == DockShape.Half;
        private bool IsQuarter => _s.Shape == DockShape.Quarter;
        private bool IsBar => _s.Shape == DockShape.Bar;
        private bool BarUpright => _s.HalfSide == DockSide.Left || _s.HalfSide == DockSide.Right;
        /// <summary>Ecken eines Vielecks statt einer Ellipse; 0 = rund.</summary>
        private int Corners => _s.Shape == DockShape.Honeycomb ? 6 : _s.Shape == DockShape.Square ? 4 : 0;
        /// <summary>Gerade Kanten: Richtung nach außen; der Abstand ist immer Cut.</summary>
        public PointF[] Edges
        {
            get
            {
                if (Cut <= 0) return Array.Empty<PointF>();
                PointF t = Toward, away = new PointF(-t.X, -t.Y);
                return IsQuarter ? new[] { away, new PointF(t.Y, -t.X) } : IsBar ? (BarUpright ? new[] { new PointF(-1, 0), new PointF(1, 0) } : new[] { new PointF(0, -1), new PointF(0, 1) }) : new[] { away };
            }
        }
        public float Icon { get; }
        /// <summary>Verfügbare Breite einer dauerhaften Beschriftung.</summary>
        public float LabelWidth => Icon + _iconGap * 0.9f;
        /// <summary>Halbachsen der Hintergrundfläche.</summary>
        public SizeF Extent { get; private set; }
        /// <summary>Mittelpunkt der Fläche, vom Dockmittelpunkt aus; nur beim Cover Flow verschoben.</summary>
        public PointF Shift { get; private set; }
        /// <summary>Halbkreis: Abstand der geraden Kante von der Mitte; 0 = volle Fläche.</summary>
        public float Cut { get; private set; }
        /// <summary>Richtung, in die der Halbkreis zeigt.</summary>
        private PointF Toward => _s.HalfSide == DockSide.Up ? new PointF(0, -1) : _s.HalfSide == DockSide.Down ? new PointF(0, 1) : _s.HalfSide == DockSide.Left ? new PointF(-1, 0) : new PointF(1, 0);

        /// <summary>Was man sieht, vom Dockmittelpunkt aus.</summary>
        public RectangleF Body
        {
            get
            {
                float l = Shift.X - Extent.Width, t = Shift.Y - Extent.Height, r = Shift.X + Extent.Width, b = Shift.Y + Extent.Height;
                foreach (PointF e in Edges) { if (e.Y > 0) b = Cut; else if (e.Y < 0) t = -Cut; else if (e.X > 0) r = Cut; else l = -Cut; }
                return RectangleF.FromLTRB(l, t, r, b);
            }
        }

        /// <summary>Halbe Größe, die das Fenster rund um die Mitte mindestens braucht.</summary>
        public SizeF Window { get { RectangleF b = Body; return new SizeF(Math.Max(-b.Left, b.Right), Math.Max(-b.Top, b.Bottom)); } }

        public bool Contains(PointF p)
        {
            float x = (p.X - Shift.X) / Extent.Width, y = (p.Y - Shift.Y) / Extent.Height;
            return x * x + y * y <= 1 && Body.Contains(p);
        }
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
            else if (IsFlow) BuildFlow();
            else if (IsBar) BuildBar();
            else BuildRings(inner);
        }

        private void BuildRings(double radius)
        {
            double cell = Icon + _iconGap;
            double ringStep = Icon + _ringGap, share = IsHalf ? 0.5 : IsQuarter ? 0.25 : 1;
            // Vieleck: Umfang im Verhältnis zum Kreis durch die Ecken; zwischen den Ecken rücken die Seiten nach innen.
            double around = Corners == 0 ? 1 : Corners * 2 * Math.Sin(Math.PI / Corners) / Tau, side = Corners == 0 ? 1 : Math.Cos(Math.PI / Corners);
            if (Corners > 0) { radius = Math.Max(radius, (HubRadius + Icon * 0.62) / side); ringStep /= side; }
            double stretch = _s.Shape == DockShape.Ellipse ? _s.EllipsePercent / 100.0 : 1;
            // Beim Oval wird nur die Differenz der Halbachsen addiert, damit die Ringe gleich weit auseinanderliegen.
            double extraA = radius * (stretch - 1);
            var capacities = new List<int>();
            int total = 0;
            do
            {
                var ring = new Ring { A = radius + extraA, B = radius };
                ring.Arc = ArcTable(ring.A, ring.B);
                capacities.Add(Math.Max(1, (int)(ring.Arc[ring.Arc.Length - 1] * share * around / cell)));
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
            if (_rings[0].Count > 0) Step = Tau * share / _rings[0].Count;
            if (IsHalf || IsQuarter) Cut = Math.Max(HubRadius + 9 * _scale, Icon * 0.5f + Edge);
            Ring outer = _rings[_rings.Count - 1];
            float pad = Icon * 0.5f + Edge;
            Extent = new SizeF((float)outer.A + pad, (float)outer.B + pad);
        }

        /// <summary>Leiste: eine Reihe, die Mitte steckt dazwischen.</summary>
        private void BuildBar()
        {
            _rings.Add(new Ring { Count = Count });
            float cell = Icon + _iconGap, half = BarAt(Count == 0 ? 0 : Count - 1, 0, cell) + Icon * 0.5f + Edge;
            Step = Tau / Math.Max(1, Count);
            Cut = Math.Max(HubRadius + 8 * _scale, Icon * 0.5f + Edge);
            float b = Cut * 2.6f, a = Math.Max(half, HubRadius + Edge) / (float)Math.Sqrt(1 - Cut * Cut / (b * b));
            Extent = BarUpright ? new SizeF(b, a) : new SizeF(a, b);
        }
        /// <summary>Platz entlang der Leiste; die erste Hälfte vor der Mitte, die zweite dahinter.</summary>
        private float BarAt(int slot, double turn, float cell)
        {
            int before = Count / 2;
            float start = HubRadius + Icon * 0.5f + _iconGap;
            return slot < before ? -(start + (before - 1 - slot) * cell) : start + (slot - before) * cell;
        }

        // ------------------------------------------------------------------ Cover Flow

        /// <summary>Darstellung eines Covers: Größe im Verhältnis zum Symbol, Neigung -1 bis 1, Sichtbarkeit, Abstand zur Mitte.</summary>
        internal struct Frame { public float Scale, Lean, Alpha, Offset; }
        private const float FlowBig = 1.9f, FlowSmall = 1.45f, FlowSides = 3.4f;
        private float FlowY => -(HubRadius + Icon * FlowBig * 0.5f + 16 * _scale);
        private int FlowMiddle => (Count - 1) / 2;

        private static float FlowX(float offset) { float a = Math.Abs(offset); return Math.Sign(offset) * (a <= 1 ? a * 1.55f : 1.55f + (a - 1) * 0.8f); }

        private void BuildFlow()
        {
            Step = 0.5;
            float sides = Math.Min(FlowSides, Math.Max(1, Count - 1 - FlowMiddle)), outer = (FlowX(sides) + FlowSmall * 0.28f) * Icon + Edge * 0.5f;
            float cy = FlowY * 0.52f, up = -FlowY + cy + Icon * FlowBig * 0.5f + Edge, down = HubRadius + Edge * 0.8f - cy, b = Math.Max(up, down) * 1.12f, corner = -FlowY + cy + Icon * FlowSmall * 0.5f;
            float a = outer / (float)Math.Sqrt(Math.Max(0.12, 1 - corner / b * (corner / b)));
            Shift = new PointF(0, cy);
            Extent = new SizeF(a, b);
        }

        public Frame FrameOf(int index, double rotation)
        {
            float o = index - FlowMiddle + (float)(rotation / Step), a = Math.Abs(o), near = Math.Max(0, 1 - a);
            near = near * near * (3 - 2 * near);
            return new Frame { Offset = o, Scale = FlowSmall + (FlowBig - FlowSmall) * near, Lean = Math.Max(-1, Math.Min(1, o)), Alpha = Math.Max(0, Math.Min(1, (FlowSides + 0.9f - a) / 0.8f)) };
        }

        /// <summary>Am Anfang und Ende der Reihe ist Schluss.</summary>
        public double Bounded(double rotation) { return !IsFlow || Count == 0 ? rotation : Math.Max((FlowMiddle - (Count - 1)) * Step, Math.Min(FlowMiddle * Step, rotation)); }
        /// <summary>Drehung, bei der dieses Cover vorn steht.</summary>
        public double RotationTo(int index) { return (FlowMiddle - index) * Step; }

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
            if (IsFlow)
            {
                for (int i = 0; i < Count; i++) { Frame f = FrameOf(i, rotation); result[i] = new PointF(FlowX(f.Offset) * Icon * spread, FlowY * spread); }
                return result;
            }
            if (IsBar)
            {
                float cell = Icon + _iconGap;
                int turn = Count == 0 ? 0 : (int)Math.Round(rotation / Step);
                for (int i = 0; i < Count; i++) { float at = BarAt(((i + turn) % Count + Count) % Count, 0, cell) * spread; result[i] = BarUpright ? new PointF(0, at) : new PointF(at, 0); }
                return result;
            }
            if (IsHalf || IsQuarter)
            {
                double open = IsHalf ? Math.PI : Math.PI / 2, middle = Math.Atan2(Toward.Y, Toward.X) + (IsHalf ? 0 : Math.PI / 4);
                foreach (Ring ring in _rings)
                    for (int i = 0; i < ring.Count; i++)
                    {
                        double t = (i + 0.5 + rotation / Step) / ring.Count, a = middle + (t - Math.Floor(t) - 0.5) * open;
                        result[n++] = new PointF((float)(Math.Cos(a) * ring.A * spread), (float)(Math.Sin(a) * ring.B * spread));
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
                    if (Corners > 0)
                    {
                        // gleichmäßig entlang der Kanten des Vielecks, eine Ecke steht oben
                        double walk = (t - Math.Floor(t)) * Corners, first = Math.Floor(walk), part = walk - first, turn0 = Corners == 4 ? Math.PI / 4 : 0;
                        double p = first / Corners * Tau - Math.PI / 2 + turn0, q = (first + 1) / Corners * Tau - Math.PI / 2 + turn0;
                        result[n++] = new PointF((float)((Math.Cos(p) * (1 - part) + Math.Cos(q) * part) * ring.A * spread), (float)((Math.Sin(p) * (1 - part) + Math.Sin(q) * part) * ring.B * spread));
                        continue;
                    }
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
