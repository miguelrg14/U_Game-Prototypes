// Miguel Rodríguez Gallego
using System;
using UnityEngine;

namespace Prototypes.RainySunday
{
    /// <summary> Rooms as points of pressure joined by openings. Each opening lets through 0.6 A sqrt(2 dp / 1.2), and what goes into a room comes out of it </summary>
    public class Air
    {
        public const int Rooms = 6;
        const double K = 0.6 * 1.2909944487358056; // 0.6 sqrt(2 / 1.2)
        public float Wind = 7f;
        public readonly double[] Pressure = new double[Rooms];
        readonly Flat flat;
        readonly double[,] m = new double[Rooms, Rooms + 1];

        public Air(Flat flat) => this.flat = flat;

        public static double Through(double difference, double area) => K * area * difference / Math.Pow(difference * difference + 1e-8, 0.25);

        public double AreaOf(Opening o) => o.Open ? o.Area : o.Leak;

        double Outside(Opening o)
        {
            double q = 0.6 * Wind * Wind;
            return o.Normal.y > 0.5f ? 0.6 * q : o.Normal.y < -0.5f ? -0.35 * q : 0.0;
        }

        double Difference(Opening o) => (o.B < 0 ? Outside(o) : Pressure[o.B]) - Pressure[o.A];

        public void Solve(int rounds = 80)
        {
            for (int round = 0; round < rounds; round++)
            {
                Array.Clear(m, 0, m.Length);
                foreach (var o in flat.Openings)
                {
                    double d = Difference(o), g = K * AreaOf(o) / Math.Pow(d * d + 1e-8, 0.25);
                    m[o.A, o.A] += g;
                    if (o.B < 0) m[o.A, Rooms] += g * Outside(o);
                    else { m[o.B, o.B] += g; m[o.A, o.B] -= g; m[o.B, o.A] -= g; }
                }
                for (int c = 0; c < Rooms; c++)
                {
                    int pivot = c; for (int r = c + 1; r < Rooms; r++) if (Math.Abs(m[r, c]) > Math.Abs(m[pivot, c])) pivot = r;
                    for (int k = 0; k <= Rooms; k++) (m[c, k], m[pivot, k]) = (m[pivot, k], m[c, k]);
                    for (int r = 0; r < Rooms; r++)
                    {
                        if (r == c) continue;
                        double f = m[r, c] / m[c, c];
                        for (int k = c; k <= Rooms; k++) m[r, k] -= f * m[c, k];
                    }
                }
                for (int r = 0; r < Rooms; r++) Pressure[r] += 0.5 * (m[r, Rooms] / m[r, r] - Pressure[r]);
            }
            foreach (var o in flat.Openings)
            {
                double q = Through(Difference(o), AreaOf(o));
                o.Flow = (float)q; o.Speed = (float)(Math.Abs(q) / Math.Max(1e-6, AreaOf(o)));
            }
        }

        /// <summary> The largest sum of flows into a room, which should be nothing </summary>
        public double Residual
        {
            get
            {
                var sum = new double[Rooms];
                foreach (var o in flat.Openings) { double q = Through(Difference(o), AreaOf(o)); sum[o.A] += q; if (o.B >= 0) sum[o.B] -= q; }
                double worst = 0; foreach (double s in sum) worst = Math.Max(worst, Math.Abs(s));
                return worst;
            }
        }

        /// <summary> Air over the floor at a place: jets where it comes in, a sink where it goes out </summary>
        public Vector2 At(Vector2 p)
        {
            int room = (int)flat.At(p); var v = Vector2.zero;
            foreach (var o in flat.Openings)
            {
                if (o.A != room && o.B != room) continue;
                float into = o.A == room ? o.Flow : -o.Flow, area = (float)AreaOf(o);
                if (area <= 0f) continue;
                Vector2 normal = o.A == room ? o.Normal : -o.Normal, d = p - o.Mid; float r = Mathf.Max(0.05f, d.magnitude);
                if (into > 0f)
                {
                    float angle = Mathf.Acos(Mathf.Clamp(Vector2.Dot(d / r, normal), -1f, 1f));
                    v += normal * (into / area * Mathf.Min(1f, 2.5f * Mathf.Sqrt(area) / r) * Mathf.Exp(-(angle / 0.45f) * (angle / 0.45f)));
                }
                else v -= d / r * (-into / (2f * Mathf.PI * r * r + area));
            }
            return v;
        }

        public float Speed(Vector2 p) => At(p).magnitude;

        public static float WindAt(float t, float phase)
        {
            float g = Mathf.Max(0f, Mathf.Sin(0.67f * t + 2f * phase));
            return 6.5f + 1.5f * Mathf.Sin(0.21f * t + phase) + 1.5f * g * g * g;
        }
    }
}
