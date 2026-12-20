// Miguel Rodríguez Gallego
using System.Collections.Generic;
using UnityEngine;

namespace Prototypes.Racing
{
    /// <summary>
    ///     A closed circuit: a Catmull-Rom curve through a few control points, sampled into a dense polyline with the
    ///     distance along it, so every position can be turned into "how far round the lap" and "how far off the middle"
    /// </summary>
    public sealed class Track
    {
        public readonly float Width;
        public readonly Vector2[] Points;
        public readonly float[] Distance; // distance along the centre line at each point
        public readonly float Length;

        public static readonly Vector2[] DefaultLayout =
        {
            new Vector2(0f, -40f), new Vector2(40f, -40f), new Vector2(62f, -28f), new Vector2(60f, -2f),
            new Vector2(38f, 6f), new Vector2(30f, 24f), new Vector2(46f, 40f), new Vector2(24f, 52f),
            new Vector2(-6f, 40f), new Vector2(-26f, 48f), new Vector2(-54f, 34f), new Vector2(-48f, 6f),
            new Vector2(-62f, -18f), new Vector2(-40f, -40f),
        };

        public Track(IReadOnlyList<Vector2> controls, float width = 10f, int samplesPerSegment = 24)
        {
            Width = width;
            int n = controls.Count;
            Points = new Vector2[n * samplesPerSegment];
            for (int i = 0; i < n; i++)
            {
                Vector2 p0 = controls[(i - 1 + n) % n], p1 = controls[i], p2 = controls[(i + 1) % n], p3 = controls[(i + 2) % n];
                for (int k = 0; k < samplesPerSegment; k++)
                {
                    float t = k / (float)samplesPerSegment;
                    Points[i * samplesPerSegment + k] = 0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t * t + (-p0 + 3f * p1 - 3f * p2 + p3) * t * t * t);
                }
            }
            Distance = new float[Points.Length];
            for (int i = 1; i < Points.Length; i++) Distance[i] = Distance[i - 1] + Vector2.Distance(Points[i - 1], Points[i]);
            Length = Distance[Points.Length - 1] + Vector2.Distance(Points[Points.Length - 1], Points[0]);
        }

        public static Track Default() => new Track(DefaultLayout);

        public float Wrap(float s) => Mathf.Repeat(s, Length);

        int SegmentAt(float s)
        {
            s = Wrap(s);
            int lo = 0, hi = Points.Length - 1;
            while (lo < hi)
            {
                int mid = (lo + hi + 1) / 2;
                if (Distance[mid] <= s) lo = mid;
                else hi = mid - 1;
            }
            return lo;
        }

        public Vector2 PointAt(float s)
        {
            s = Wrap(s);
            int i = SegmentAt(s);
            int j = (i + 1) % Points.Length;
            float end = j == 0 ? Length : Distance[j];
            float t = (s - Distance[i]) / Mathf.Max(1e-5f, end - Distance[i]);
            return Vector2.Lerp(Points[i], Points[j], t);
        }

        public Vector2 TangentAt(float s) => (PointAt(s + 0.5f) - PointAt(s - 0.5f)).normalized;

        /// <summary> Left of the direction of travel </summary>
        public Vector2 NormalAt(float s)
        {
            Vector2 t = TangentAt(s);
            return new Vector2(-t.y, t.x);
        }

        /// <summary> Curvature (1 / radius) at s, from the turn of the tangent over a few metres </summary>
        public float CurvatureAt(float s)
        {
            const float h = 3f;
            float turn = Vector2.SignedAngle(TangentAt(s - h), TangentAt(s + h)) * Mathf.Deg2Rad;
            return Mathf.Abs(turn) / (2f * h);
        }

        /// <summary> Closest point of the centre line: distance along the lap, and signed offset (left positive) </summary>
        public (float s, float offset) Project(Vector2 p)
        {
            float best = float.MaxValue, bestS = 0f, bestOffset = 0f;
            for (int i = 0; i < Points.Length; i++)
            {
                int j = (i + 1) % Points.Length;
                Vector2 a = Points[i], ab = Points[j] - a;
                float len2 = ab.sqrMagnitude;
                float t = len2 > 0f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / len2) : 0f;
                Vector2 c = a + ab * t;
                float d = (p - c).sqrMagnitude;
                if (d >= best) continue;
                best = d;
                float end = j == 0 ? Length : Distance[j];
                bestS = Mathf.Lerp(Distance[i], end, t);
                float cross = ab.x * (p - c).y - ab.y * (p - c).x;
                bestOffset = Mathf.Sqrt(d) * Mathf.Sign(cross);
            }
            return (bestS, bestOffset);
        }

        public bool OnTrack(Vector2 p, float margin = 0f) => Mathf.Abs(Project(p).offset) <= Width * 0.5f + margin;
    }
}
