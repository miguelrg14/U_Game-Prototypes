// Miguel Rodríguez Gallego
// Drawings are compared as clouds of points, after the $P recogniser (Vatavu, Anthony and Wobbrock 2012). Own code.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Prototypes.RainySunday
{
    /// <summary> Something a child asks for, as lines in a square of 0..1 with y up </summary>
    public class Picture
    {
        public string Name; public Vector2[][] Lines;
        public static readonly Picture[] All = Make();

        static Picture[] Make()
        {
            Vector2[] L(params float[] v) { var a = new Vector2[v.Length / 2]; for (int i = 0; i < a.Length; i++) a[i] = new Vector2(v[i * 2], v[i * 2 + 1]); return a; }
            Vector2[] Round(float x, float y, float rx, float ry, float from, float to, int n)
            {
                var a = new Vector2[n + 1]; for (int i = 0; i <= n; i++) { float t = Mathf.Lerp(from, to, (float)i / n); a[i] = new Vector2(x + rx * Mathf.Cos(t), y + ry * Mathf.Sin(t)); }
                return a;
            }
            var spiral = new Vector2[46];
            for (int i = 0; i < 46; i++) { float u = i / 45f, t = u * 2.25f * 2f * Mathf.PI, r = Mathf.Lerp(0.05f, 0.3f, u); spiral[i] = new Vector2(0.55f + r * Mathf.Cos(t), 0.5f + r * Mathf.Sin(t)); }
            var star = new Vector2[6];
            for (int i = 0; i <= 5; i++) { float t = Mathf.PI / 2f + i * 4f * Mathf.PI / 5f; star[i] = new Vector2(0.5f + 0.42f * Mathf.Cos(t), 0.5f + 0.42f * Mathf.Sin(t)); }
            return new[] {
                new Picture { Name = "boat", Lines = new[] { L(.1f,.35f, .25f,.12f, .75f,.12f, .9f,.35f, .1f,.35f), L(.5f,.35f, .5f,.92f, .82f,.45f, .5f,.45f) } },
                new Picture { Name = "fish", Lines = new[] { Round(.42f, .5f, .32f, .2f, 0f, 2f * Mathf.PI, 32), L(.72f,.55f, .95f,.72f, .95f,.28f, .72f,.45f) } },
                new Picture { Name = "house", Lines = new[] { L(.2f,.1f, .2f,.55f, .5f,.9f, .8f,.55f, .8f,.1f, .2f,.1f), L(.42f,.1f, .42f,.35f, .58f,.35f, .58f,.1f) } },
                new Picture { Name = "umbrella", Lines = new[] { Round(.5f, .5f, .4f, .4f, 0f, Mathf.PI, 20), L(.1f,.5f, .9f,.5f), L(.5f,.5f, .5f,.15f, .58f,.08f, .66f,.15f) } },
                new Picture { Name = "snail", Lines = new[] { spiral, L(.15f,.2f, .85f,.2f), L(.15f,.2f, .1f,.5f) } },
                new Picture { Name = "star", Lines = new[] { star } } };
        }
    }

    public static class Strokes
    {
        public const int N = 48;
        public const float Enough = 0.6f;

        public static float Length(IList<List<Vector2>> lines) { float l = 0f; foreach (var s in lines) for (int i = 1; i < s.Count; i++) l += Vector2.Distance(s[i - 1], s[i]); return l; }

        public static List<List<Vector2>> Of(Picture p) { var l = new List<List<Vector2>>(); foreach (var s in p.Lines) l.Add(new List<Vector2>(s)); return l; }

        /// <summary> N points evenly along the lines, the longest side of the box made 1 and the middle at 0 </summary>
        public static Vector2[] Cloud(IList<List<Vector2>> lines)
        {
            var cloud = new Vector2[N]; float total = Length(lines);
            if (total <= 0f) return cloud;
            float step = total / N, next = step * 0.5f, gone = 0f; int k = 0; var last = Vector2.zero;
            foreach (var s in lines)
                for (int i = 1; i < s.Count; i++)
                {
                    float d = Vector2.Distance(s[i - 1], s[i]);
                    while (d > 0f && k < N && next <= gone + d) { cloud[k++] = Vector2.Lerp(s[i - 1], s[i], (next - gone) / d); next += step; }
                    gone += d; last = s[i];
                }
            while (k < N) cloud[k++] = last;
            Vector2 lo = cloud[0], hi = cloud[0], mean = Vector2.zero;
            foreach (var p in cloud) { lo = Vector2.Min(lo, p); hi = Vector2.Max(hi, p); }
            float side = Mathf.Max(1e-4f, Mathf.Max(hi.x - lo.x, hi.y - lo.y));
            for (int i = 0; i < N; i++) { cloud[i] /= side; mean += cloud[i]; }
            for (int i = 0; i < N; i++) cloud[i] -= mean / N;
            return cloud;
        }

        static float Greedy(Vector2[] a, Vector2[] b, int start, float best)
        {
            var used = new bool[N]; float sum = 0f;
            for (int k = 0; k < N && sum < best; k++)
            {
                int i = (start + k) % N, at = -1; float near = float.MaxValue;
                for (int j = 0; j < N; j++) if (!used[j]) { float d = (a[i] - b[j]).sqrMagnitude; if (d < near) { near = d; at = j; } }
                used[at] = true; sum += (1f - (float)k / N) * Mathf.Sqrt(near);
            }
            return sum;
        }

        /// <summary> Greedy pairing of the two clouds from several starts, both ways. Less is more alike </summary>
        public static float Match(Vector2[] a, Vector2[] b)
        {
            float best = float.MaxValue;
            for (int s = 0; s < N; s += 7) { best = Mathf.Min(best, Greedy(a, b, s, best)); best = Mathf.Min(best, Greedy(b, a, s, best)); }
            return best;
        }

        /// <summary> How far a point of one is from the other, on the mean </summary>
        public static float Apart(Vector2[] a, Vector2[] b)
        {
            float One(Vector2[] x, Vector2[] y)
            {
                float sum = 0f; foreach (var p in x) { float near = float.MaxValue; foreach (var q in y) near = Mathf.Min(near, (p - q).sqrMagnitude); sum += Mathf.Sqrt(near); }
                return sum / x.Length;
            }
            return (One(a, b) + One(b, a)) * 0.5f;
        }

        static Vector2[][] known, fine;

        static void Learn()
        {
            if (known != null) return;
            known = new Vector2[Picture.All.Length][]; fine = new Vector2[Picture.All.Length][];
            for (int i = 0; i < known.Length; i++) { known[i] = Cloud(Of(Picture.All[i])); fine[i] = known[i]; }
        }

        /// <summary> Which picture it looks like most, and how good it is as the one asked for </summary>
        public static (int picture, float score) Judge(IList<List<Vector2>> drawn, int asked)
        {
            if (Length(drawn) < Enough) return (-1, 0f);
            Learn();
            var cloud = Cloud(drawn); int best = 0; float least = float.MaxValue;
            for (int i = 0; i < known.Length; i++) { float m = Match(cloud, known[i]); if (m < least) { least = m; best = i; } }
            float score = Mathf.Clamp01(1f - (Apart(cloud, fine[asked]) - Rules.DrawNear) / Rules.DrawSpan);
            if (best != asked) score *= 0.4f;
            return (best, score);
        }
    }
}
