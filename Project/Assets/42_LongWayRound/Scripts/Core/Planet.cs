// Miguel Rodríguez Gallego
using System;
using UnityEngine;

namespace Prototypes.LongWayRound
{
    public struct Mass { public Vector3 At; public float Mu, Soft; }

    /// <summary>
    ///     A small lumpy planet. Three soft masses pull, and the ground is a level surface of that pull plus a few hills,
    ///     so walking feels flat although down is not quite towards the middle
    /// </summary>
    public sealed class Planet
    {
        public const float Mean = 12f;
        public const int Cells = 64;
        public readonly Mass[] Masses;
        public readonly float Mu, Lowest, Highest;
        readonly float[][] table = new float[6][];

        public Planet(int seed = 7, float hills = 0.35f) : this(new[] {
            new Mass { Mu = 700, Soft = 3 }, new Mass { At = new Vector3(5.2f, 1.6f, -1f), Mu = 330, Soft = 2.5f },
            new Mass { At = new Vector3(-3.5f, -4f, 3f), Mu = 230, Soft = 2.5f } }, seed, hills) { }

        public Planet(Mass[] masses, int seed, float hills)
        {
            Masses = masses; Vector3 middle = default; float mu = 0f;
            foreach (var m in masses) { mu += m.Mu; middle += m.At * m.Mu; }
            Mu = mu; middle /= mu;
            for (int i = 0; i < masses.Length; i++) masses[i].At -= middle;

            var r = new System.Random(seed);
            var way = new Vector3[8]; var many = new float[8]; var shift = new float[8];
            for (int i = 0; i < 8; i++) { way[i] = Somewhere(r); many[i] = 2.5f + 3f * (float)r.NextDouble(); shift[i] = 6.2832f * (float)r.NextDouble(); }
            float level = -Mu / Mean; Lowest = 1e9f;
            for (int f = 0; f < 6; f++)
            {
                table[f] = new float[(Cells + 1) * (Cells + 1)];
                for (int j = 0; j <= Cells; j++)
                    for (int i = 0; i <= Cells; i++)
                    {
                        var d = Face(f, i, j); float s = Mean;
                        for (int k = 0; k < 6; k++) { var p = d * s; s -= (Potential(p) - level) / -Vector3.Dot(Gravity(p), d); }
                        float hill = 0f; for (int w = 0; w < 8; w++) hill += Mathf.Sin(Vector3.Dot(d, way[w]) * many[w] + shift[w]);
                        s += hills / 2.4f * hill;
                        table[f][j * (Cells + 1) + i] = s; Lowest = Mathf.Min(Lowest, s); Highest = Mathf.Max(Highest, s);
                    }
            }
        }

        /// <summary> A direction, evenly spread </summary>
        public static Vector3 Somewhere(System.Random r)
        {
            while (true)
            {
                var v = new Vector3((float)r.NextDouble() * 2f - 1f, (float)r.NextDouble() * 2f - 1f, (float)r.NextDouble() * 2f - 1f);
                float l = v.sqrMagnitude;
                if (l < 1f && l > 0.01f) return v.normalized;
            }
        }

        public Vector3 Gravity(Vector3 p)
        {
            float x = 0f, y = 0f, z = 0f;
            for (int i = 0; i < Masses.Length; i++)
            {
                ref var m = ref Masses[i];
                float a = m.At.x - p.x, b = m.At.y - p.y, c = m.At.z - p.z, r2 = a * a + b * b + c * c + m.Soft * m.Soft;
                float k = m.Mu / (r2 * (float)Math.Sqrt(r2));
                x += a * k; y += b * k; z += c * k;
            }
            return new Vector3(x, y, z);
        }

        public float Potential(Vector3 p)
        {
            float s = 0f;
            foreach (var m in Masses) s -= m.Mu / Mathf.Sqrt((m.At - p).sqrMagnitude + m.Soft * m.Soft);
            return s;
        }

        static Vector3 Face(int f, int i, int j)
        {
            float u = Mathf.Tan(Mathf.PI / 4f * (2f * i / Cells - 1f)), v = Mathf.Tan(Mathf.PI / 4f * (2f * j / Cells - 1f)), s = (f & 1) == 1 ? -1f : 1f;
            var p = (f >> 1) == 0 ? new Vector3(s, u, v) : (f >> 1) == 1 ? new Vector3(v, s, u) : new Vector3(u, v, s);
            return p.normalized;
        }

        /// <summary> How far the ground is from the middle in a direction, which need not be of length one </summary>
        public float Radius(Vector3 d)
        {
            float ax = Math.Abs(d.x), ay = Math.Abs(d.y), az = Math.Abs(d.z), m, a, b; int f;
            if (ax >= ay && ax >= az) { f = d.x < 0f ? 1 : 0; m = ax; a = d.y; b = d.z; }
            else if (ay >= az) { f = d.y < 0f ? 3 : 2; m = ay; a = d.z; b = d.x; }
            else { f = d.z < 0f ? 5 : 4; m = az; a = d.x; b = d.y; }
            if (m < 1e-9f) return Mean;
            float u = ((float)Math.Atan(a / m) * (4f / Mathf.PI) + 1f) * (Cells / 2), v = ((float)Math.Atan(b / m) * (4f / Mathf.PI) + 1f) * (Cells / 2);
            int i = Mathf.Clamp((int)u, 0, Cells - 1), j = Mathf.Clamp((int)v, 0, Cells - 1); u -= i; v -= j;
            var t = table[f]; int k = j * (Cells + 1) + i;
            return (t[k] * (1f - u) + t[k + 1] * u) * (1f - v) + (t[k + Cells + 1] * (1f - u) + t[k + Cells + 2] * u) * v;
        }

        public float Altitude(Vector3 p) => p.magnitude - Radius(p);
        public Vector3 On(Vector3 dir, float high = 0f) => dir.normalized * (Radius(dir) + high);
        public Vector3 Up(Vector3 p) => -Gravity(p).normalized;

        public Vector3 Normal(Vector3 dir)
        {
            var d = dir.normalized;
            var a = Vector3.Cross(d, Math.Abs(d.y) < 0.9f ? Vector3.up : Vector3.right).normalized; var b = Vector3.Cross(d, a);
            const float e = 0.02f;
            var x = On(d + a * e) - On(d - a * e); var y = On(d + b * e) - On(d - b * e);
            return Vector3.Cross(x, y).normalized;
        }

        /// <summary> So far along the ground from p, heading that way </summary>
        public Vector3 Walk(Vector3 p, Vector3 heading, float distance)
        {
            var u = p.normalized; var h = heading - u * Vector3.Dot(heading, u);
            if (h.sqrMagnitude < 1e-10f) return On(u);
            float a = distance / p.magnitude;
            return On(u * Mathf.Cos(a) + h.normalized * Mathf.Sin(a));
        }

        /// <summary> Which way to set off along the shortest path </summary>
        public static Vector3 Towards(Vector3 from, Vector3 to)
        {
            var u = from.normalized; var t = to - u * Vector3.Dot(to, u);
            return t.sqrMagnitude < 1e-8f ? Vector3.zero : t.normalized;
        }

        public static float Angle(Vector3 a, Vector3 b) => Mathf.Acos(Mathf.Clamp(Vector3.Dot(a.normalized, b.normalized), -1f, 1f));

        public Mesh Build()
        {
            const int n = Cells + 1;
            var v = new Vector3[6 * n * n]; var normals = new Vector3[v.Length]; var t = new int[6 * Cells * Cells * 6]; int o = 0;
            for (int f = 0; f < 6; f++)
            {
                for (int j = 0; j < n; j++)
                    for (int i = 0; i < n; i++)
                    {
                        int k = f * n * n + j * n + i; var d = Face(f, i, j);
                        v[k] = d * table[f][j * n + i]; normals[k] = Normal(d);
                    }
                for (int j = 0; j < Cells; j++)
                    for (int i = 0; i < Cells; i++)
                    {
                        int k = f * n * n + j * n + i; bool flip = (f & 1) == 1;
                        t[o++] = k; t[o++] = flip ? k + n : k + 1; t[o++] = flip ? k + 1 : k + n;
                        t[o++] = k + 1; t[o++] = flip ? k + n : k + n + 1; t[o++] = flip ? k + n + 1 : k + n;
                    }
            }
            var mesh = new Mesh { name = "Planet", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.vertices = v; mesh.normals = normals; mesh.triangles = t; mesh.RecalculateBounds();
            return mesh;
        }
    }
}
