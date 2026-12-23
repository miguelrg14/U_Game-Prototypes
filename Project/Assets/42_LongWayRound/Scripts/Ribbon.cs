// Miguel Rodríguez Gallego
using System.Collections.Generic;
using UnityEngine;

namespace Prototypes.LongWayRound
{
    /// <summary> Threads, orbits, hoops and specks: one mesh of flat strips that face the camera, rebuilt every frame </summary>
    public sealed class Ribbon
    {
        readonly List<Vector3> v = new List<Vector3>();
        readonly List<Color> c = new List<Color>();
        readonly List<Vector4> u = new List<Vector4>();
        readonly List<int> t = new List<int>();
        readonly Mesh mesh = new Mesh { name = "Ribbon", hideFlags = HideFlags.HideAndDontSave, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        readonly Material material;
        Vector3 eye, right, up;

        public Ribbon(Shader shader) { material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave, renderQueue = 3000 }; material.SetFloat("_Kind", 0f); }

        public void Clear(Camera camera) { v.Clear(); c.Clear(); u.Clear(); t.Clear(); eye = camera.transform.position; right = camera.transform.right; up = camera.transform.up; }

        void Point(Vector3 p, Color colour, float along, float across, float dash, float round) { v.Add(p); c.Add(colour); u.Add(new Vector4(along, across, dash, round)); }

        /// <summary> A strip along the points, its colour going from one end to the other. Dash is the length of a stitch and its gap, 0 for none </summary>
        public void Add(IReadOnlyList<Vector3> p, float width, Color from, Color to, float dash = 0f)
        {
            int n = p.Count; if (n < 2) return;
            int first = v.Count; float along = 0f;
            for (int i = 0; i < n; i++)
            {
                var way = p[Mathf.Min(i + 1, n - 1)] - p[Mathf.Max(i - 1, 0)];
                var side = Vector3.Cross(way, eye - p[i]).normalized * (width * 0.5f);
                if (i > 0) along += (p[i] - p[i - 1]).magnitude;
                var colour = Color.Lerp(from, to, (float)i / (n - 1));
                Point(p[i] - side, colour, along, -1f, dash, 0f); Point(p[i] + side, colour, along, 1f, dash, 0f);
                if (i == 0) continue;
                int k = first + 2 * i - 2;
                t.Add(k); t.Add(k + 1); t.Add(k + 2); t.Add(k + 1); t.Add(k + 3); t.Add(k + 2);
            }
        }

        public void Line(Vector3 a, Vector3 b, float width, Color colour) => Add(new[] { a, b }, width, colour, colour);

        /// <summary> A round speck that faces the camera </summary>
        public void Dot(Vector3 p, float radius, Color colour)
        {
            int k = v.Count;
            Point(p - right * radius - up * radius, colour, -1f, -1f, 0f, 1f); Point(p + right * radius - up * radius, colour, 1f, -1f, 0f, 1f);
            Point(p + right * radius + up * radius, colour, 1f, 1f, 0f, 1f); Point(p - right * radius + up * radius, colour, -1f, 1f, 0f, 1f);
            t.Add(k); t.Add(k + 1); t.Add(k + 2); t.Add(k); t.Add(k + 2); t.Add(k + 3);
        }

        public void Triangle(Vector3 a, Vector3 b, Vector3 d, Color colour)
        {
            int k = v.Count;
            Point(a, colour, 0f, 0f, 0f, 0f); Point(b, colour, 0f, 0f, 0f, 0f); Point(d, colour, 0f, 0f, 0f, 0f);
            t.Add(k); t.Add(k + 1); t.Add(k + 2);
        }

        public void Render()
        {
            mesh.Clear(); mesh.SetVertices(v); mesh.SetColors(c); mesh.SetUVs(0, u); mesh.SetTriangles(t, 0, false);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 400f);
            if (v.Count > 0) Graphics.DrawMesh(mesh, Matrix4x4.identity, material, 0);
        }

        public void Dispose() { Object.Destroy(mesh); Object.Destroy(material); }
    }
}
