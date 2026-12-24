using System;

namespace GirAncora
{
    /// <summary>Gedämpfte Feder. speed = Eigenfrequenz (höher ist schneller), damping = 1 ohne Überschwingen, darunter federt es nach.</summary>
    internal struct Spring
    {
        public float Value;
        private double _speed;

        public static implicit operator float(Spring s) { return s.Value; }
        public void Set(float value) { Value = value; _speed = 0; }

        /// <summary>true, solange sich noch etwas bewegt.</summary>
        public bool Move(float goal, double speed, double damping, float dt)
        {
            if (Math.Abs(goal - Value) < 0.004f && Math.Abs(_speed) < 0.05) { Set(goal); return false; }
            double x = Value;
            Step(ref x, ref _speed, goal, speed, damping, dt);
            Value = (float)Math.Max(0, x);
            if (x < 0) _speed = 0;
            return true;
        }

        /// <summary>In kleinen festen Schritten, damit es bei 30 wie bei 240 Bildern je Sekunde gleich aussieht.</summary>
        public static void Step(ref double x, ref double v, double goal, double speed, double damping, double dt)
        {
            int n = Math.Max(1, (int)Math.Ceiling(dt * 240));
            double h = dt / n;
            for (int i = 0; i < n; i++)
            {
                v += (speed * speed * (goal - x) - 2 * damping * speed * v) * h;
                x += v * h;
            }
        }
    }
}
