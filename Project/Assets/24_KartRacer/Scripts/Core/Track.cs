// Miguel Rodríguez Gallego
using System.Collections.Generic;
using UnityEngine;

namespace Prototypes.KartRacer
{
    /// <summary> A closed circuit: a smooth curve through a few points, resampled so every sample is the same distance apart </summary>
    public sealed class Track
    {
        public const float Half = 4.5f, Verge = 3f, Spacing = 1.5f;

        public readonly string Name;
        public readonly Vector2[] Points, Tangents;
        public readonly float[] Curvature; // positive bends left
        public readonly float Step, Length;
        public int Count => Points.Length;

        Track(string name, float[] xy)
        {
            Name = name;
            int n = xy.Length / 2;
            var control = new Vector2[n];
            for (int i = 0; i < n; i++) control[i] = new Vector2(xy[2 * i], xy[2 * i + 1]);
            // A fine pass over the curve, then samples at even distances along it
            var fine = new List<Vector2>();
            for (int i = 0; i < n; i++)
                for (int k = 0; k < 40; k++)
                    fine.Add(CatmullRom(control[(i + n - 1) % n], control[i], control[(i + 1) % n], control[(i + 2) % n], k / 40f));
            for (int i = 0; i < fine.Count; i++) Length += Vector2.Distance(fine[i], fine[(i + 1) % fine.Count]);
            int count = Mathf.RoundToInt(Length / Spacing);
            Step = Length / count;
            Points = new Vector2[count];
            int at = 0;
            float before = 0f;
            for (int i = 0; i < count; i++)
            {
                float want = i * Step;
                float len = Vector2.Distance(fine[at], fine[(at + 1) % fine.Count]);
                while (before + len < want)
                {
                    before += len;
                    at++;
                    len = Vector2.Distance(fine[at], fine[(at + 1) % fine.Count]);
                }
                Points[i] = Vector2.Lerp(fine[at], fine[(at + 1) % fine.Count], (want - before) / len);
            }
            Tangents = new Vector2[count];
            Curvature = new float[count];
            for (int i = 0; i < count; i++) Tangents[i] = (Points[(i + 1) % count] - Points[(i + count - 1) % count]).normalized;
            for (int i = 0; i < count; i++)
                Curvature[i] = Vector2.SignedAngle(Tangents[(i + count - 2) % count], Tangents[(i + 2) % count]) * Mathf.Deg2Rad / (4 * Step);
        }

        static Vector2 CatmullRom(Vector2 a, Vector2 b, Vector2 c, Vector2 d, float t) =>
            0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t * t + (3f * b - a - 3f * c + d) * t * t * t);

        public int Index(float s) => (int)(Mathf.Repeat(s, Length) / Step) % Count;

        /// <summary> A point on the circuit: s along it, lateral to the left of its centre </summary>
        public Vector2 At(float s, float lateral = 0f)
        {
            int i = Index(s), j = (i + 1) % Count;
            float f = Mathf.Clamp01(Mathf.Repeat(s, Length) / Step - i);
            var t = Vector2.Lerp(Tangents[i], Tangents[j], f).normalized;
            return Vector2.Lerp(Points[i], Points[j], f) + new Vector2(-t.y, t.x) * lateral;
        }

        public Vector2 Direction(float s) => Tangents[Index(s)];
        public float Bend(float s) => Curvature[Index(s)];

        /// <summary> Average bend over a stretch, signed </summary>
        public float MeanBend(float s, float length)
        {
            float sum = 0f;
            int n = Mathf.Max(1, Mathf.RoundToInt(length / Step));
            for (int k = 0; k < n; k++) sum += Bend(s + k * Step);
            return sum / n;
        }

        /// <summary> Where a position lies along the circuit, searched near where it was so a nearby stretch is never mistaken for it </summary>
        public (float s, float lateral) Locate(Vector2 p, float near)
        {
            int start = Index(near), best = start;
            float bestSq = float.MaxValue;
            for (int k = -8; k <= 8; k++)
            {
                int i = (start + k + Count) % Count;
                float sq = (Points[i] - p).sqrMagnitude;
                if (sq < bestSq)
                {
                    bestSq = sq;
                    best = i;
                }
            }
            var t = Tangents[best];
            var rel = p - Points[best];
            return (Mathf.Repeat(best * Step + Vector2.Dot(rel, t), Length), t.x * rel.y - t.y * rel.x);
        }

        /// <summary> Signed distance along the circuit from one place to another, the short way round </summary>
        public float Gap(float from, float to) => Mathf.Repeat(to - from + Length / 2f, Length) - Length / 2f;

        public static readonly Track[] All =
        {
            new Track("Harbour Loop", new float[] { 0, 0, 40, 0, 78, 6, 90, 34, 66, 54, 40, 42, 16, 52, -10, 64, -38, 48, -32, 14 }),
            new Track("Pine Switchbacks", new float[] { 0, 0, 50, 0, 95, 2, 110, 24, 88, 42, 50, 36, 22, 48, 28, 74, 62, 76, 100, 78, 108, 104, 66, 114, 10, 110, -28, 86, -36, 42, -28, 10 }),
            new Track("Twin Lakes", new float[] { 0, 0, 42, -4, 72, -30, 108, -30, 122, 2, 98, 26, 64, 32, 54, 58, 78, 84, 56, 110, 14, 102, 2, 68, -28, 50, -34, 16 })
        };
    }
}
