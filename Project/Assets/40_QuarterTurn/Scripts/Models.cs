// Miguel Rodríguez Gallego
using System.Collections.Generic;
using UnityEngine;

namespace Prototypes.QuarterTurn
{
    /// <summary> The three shapes of the cube, made by hand. All of size one </summary>
    public static class Models
    {
        static Mesh Make(string name, List<Vector3> v, List<Vector3> n, List<int> t) { var m = new Mesh { name = name, hideFlags = HideFlags.HideAndDontSave }; m.SetVertices(v); m.SetTriangles(t, 0); if (n != null) m.SetNormals(n); else m.RecalculateNormals(); m.RecalculateBounds(); return m; }

        /// <summary> A box with round edges: the points of a finely cut box, pushed out from a smaller one inside </summary>
        public static Mesh Box(float round, int cuts = 3)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>(); var line = new List<float>(); for (int i = 0; i <= cuts; i++) line.Add(-0.5f + round * i / cuts); for (int i = 0; i <= cuts; i++) line.Add(0.5f - round + round * i / cuts); float core = 0.5f - round;
            for (int f = 0; f < 6; f++)
            {
                int a = f >> 1, first = v.Count; float s = (f & 1) == 0 ? 0.5f : -0.5f;
                foreach (float y in line) foreach (float x in line) { var p = Vector3.zero; p[a] = s; p[(a + 1) % 3] = x; p[(a + 2) % 3] = y; var q = new Vector3(Mathf.Clamp(p.x, -core, core), Mathf.Clamp(p.y, -core, core), Mathf.Clamp(p.z, -core, core)); var d = (p - q).normalized; v.Add(q + d * round); n.Add(d); }
                int w = line.Count; for (int j = 0; j < w - 1; j++) for (int i = 0; i < w - 1; i++) { int k = first + j * w + i; if (s > 0f) t.AddRange(new[] { k, k + 1, k + w, k + 1, k + w + 1, k + w }); else t.AddRange(new[] { k, k + w, k + 1, k + 1, k + w, k + w + 1 }); }
            }
            return Make("Box", v, n, t);
        }

        /// <summary> A tile that looks along +z: round corners, a soft edge and a belly that you would only notice in what it reflects </summary>
        public static Mesh Tile(float half, float corner, float high)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>(); const int Arc = 6, Around = 4 * (Arc + 1); float[] inset = { 0f, 0f, 0.008f, 0.022f, 0.042f, 0.12f, 0.24f }, up = { -0.2f, 0.45f, 0.78f, 0.95f, 1f, 1.05f, 1.08f }, lean = { 0f, 0.1f, 0.5f, 0.85f, 0.985f, 0.999f, 1f };
            for (int r = 0; r < inset.Length; r++) for (int q = 0; q < 4; q++) for (int i = 0; i <= Arc; i++)
            {
                float a = (q + i / (float)Arc) * Mathf.PI * 0.5f, c = Mathf.Max(corner - inset[r], 0.004f), h = half - inset[r] - c; var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a)); var mid = new Vector3(q == 0 || q == 3 ? h : -h, q < 2 ? h : -h);
                v.Add(mid + d * c + Vector3.forward * (up[r] * high)); n.Add(d * Mathf.Sqrt(1f - lean[r] * lean[r]) + Vector3.forward * lean[r]);
            }
            for (int r = 0; r < inset.Length - 1; r++) for (int i = 0; i < Around; i++) { int a = r * Around + i, b = r * Around + (i + 1) % Around; t.AddRange(new[] { a, a + Around, b, b, a + Around, b + Around }); }
            int last = (inset.Length - 1) * Around; v.Add(Vector3.forward * (1.1f * high)); n.Add(Vector3.forward); for (int i = 0; i < Around; i++) t.AddRange(new[] { last + i, v.Count - 1, last + (i + 1) % Around }); return Make("Tile", v, n, t);
        }

        public static Mesh Ground(float half) => Make("Ground", new List<Vector3> { new Vector3(-half, 0f, -half), new Vector3(-half, 0f, half), new Vector3(half, 0f, half), new Vector3(half, 0f, -half) }, null, new List<int> { 0, 1, 2, 0, 2, 3 });
    }
}
