// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Prototypes.RainySunday
{
    public enum Stuff { Plain, Wall, Boards, Chequer, Tiles, Skin, Cloth, Wood, Metal, Lamp, Glass, Gloss, Rug, Rain }

    /// <summary> Builds meshes out of rounded boxes, balls and turned profiles, each put where <see cref="At"/> says. What each part is made of goes with it, and glass goes to a second submesh </summary>
    public class Shapes
    {
        readonly List<Vector3> points = new List<Vector3>(), normals = new List<Vector3>();
        readonly List<Color> colors = new List<Color>();
        readonly List<Vector2> made = new List<Vector2>();
        readonly List<int> triangles = new List<int>(), clear = new List<int>();
        Stuff stuff;
        Vector3 at;
        Quaternion turn = Quaternion.identity;

        public static Color Rgb(int hex, float alpha = 1f) => new Color((hex >> 16 & 255) / 255f, (hex >> 8 & 255) / 255f, (hex & 255) / 255f, alpha);

        public Shapes Of(Stuff s) { stuff = s; return this; }

        public Shapes At(float x, float y, float z = 0f, float aroundX = 0f, float aroundY = 0f, float aroundZ = 0f) { at = new Vector3(x, y, z); turn = Quaternion.Euler(aroundX, aroundY, aroundZ); return this; }

        public Mesh Mesh(string name)
        {
            var mesh = new Mesh { name = name, hideFlags = HideFlags.HideAndDontSave };
            if (points.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(points); mesh.SetNormals(normals); mesh.SetColors(colors); mesh.SetUVs(0, made);
            mesh.subMeshCount = 2; mesh.SetTriangles(triangles, 0); mesh.SetTriangles(clear, 1);
            mesh.RecalculateBounds();
            return mesh;
        }

        void Point(Vector3 p, Vector3 n, Color c) { points.Add(at + turn * p); normals.Add(turn * n); float a = c.a; c = c.linear; c.a = a; colors.Add(c); made.Add(new Vector2((int)stuff, 0f)); }

        public Shapes Box(Vector3 size, float round, Color color)
        {
            Vector3 half = size * 0.5f, inner = half - Vector3.one * round;
            for (int face = 0; face < 6; face++)
            {
                int a = face / 2, u = (a + 1) % 3, v = (a + 2) % 3;
                float side = face % 2 == 0 ? 1f : -1f;
                int start = points.Count;
                for (int i = 0; i < 4; i++)
                    for (int j = 0; j < 4; j++)
                    {
                        Vector3 p = default;
                        p[a] = half[a] * side; p[u] = Along(i, half[u], round); p[v] = Along(j, half[v], round);
                        var core = new Vector3(Mathf.Clamp(p.x, -inner.x, inner.x), Mathf.Clamp(p.y, -inner.y, inner.y), Mathf.Clamp(p.z, -inner.z, inner.z));
                        var n = (p - core).normalized;
                        Point(core + n * round, n, color);
                    }
                for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++) Quad(start + i * 4 + j, start + i * 4 + j + 1, start + i * 4 + j + 5, start + i * 4 + j + 4);
            }
            return this;
        }

        public Shapes Box(float x, float y, float z, Color color, float round = 0.03f) => Box(new Vector3(x, y, z), Mathf.Min(round, Mathf.Min(x, Mathf.Min(y, z)) * 0.49f), color);

        static float Along(int i, float half, float round) => i == 0 ? -half : i == 1 ? -half + round : i == 2 ? half - round : half;

        /// <summary> Both sides are drawn, so the order of the corners does not matter </summary>
        void Quad(int a, int b, int c, int d) { var t = stuff == Stuff.Glass ? clear : triangles; t.Add(a); t.Add(b); t.Add(c); t.Add(a); t.Add(c); t.Add(d); }

        /// <summary> A box by the middle of its base </summary>
        public Shapes Put(float x, float y, float z, float wide, float high, float deep, Color color, float round = 0.02f) { at = new Vector3(x, y + high * 0.5f, z); turn = Quaternion.identity; return Box(wide, high, deep, color, round); }

        /// <summary> Four corners in world space with the side they look to </summary>
        public Shapes Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n, Color color)
        {
            at = Vector3.zero; turn = Quaternion.identity; int k = points.Count;
            Point(a, n, color); Point(b, n, color); Point(c, n, color); Point(d, n, color); Quad(k, k + 1, k + 2, k + 3);
            return this;
        }

        public Shapes Ball(float x, float y, float z, Color color, int across = 16, Func<int, int, Color> paint = null)
        {
            int down = across / 2, start = points.Count;
            for (int i = 0; i <= down; i++)
                for (int j = 0; j <= across; j++)
                {
                    float up = Mathf.PI * i / down, round = Mathf.PI * 2f * j / across;
                    var n = new Vector3(Mathf.Sin(up) * Mathf.Cos(round), Mathf.Cos(up), Mathf.Sin(up) * Mathf.Sin(round));
                    Point(new Vector3(n.x * x, n.y * y, n.z * z), new Vector3(n.x / x, n.y / y, n.z / z).normalized, paint != null ? paint(i, j) : color);
                }
            for (int i = 0; i < down; i++) for (int j = 0; j < across; j++) { int k = start + i * (across + 1) + j; Quad(k, k + 1, k + across + 2, k + across + 1); }
            return this;
        }

        /// <summary> A ball whose every direction is moved where <paramref name="shape"/> says, with the light following the bends </summary>
        public Shapes Blob(Func<Vector3, Vector3> shape, Func<Vector3, Color> paint, int across = 32)
        {
            int down = across / 2, start = points.Count;
            for (int i = 0; i <= down; i++)
                for (int j = 0; j <= across; j++)
                {
                    float up = Mathf.PI * i / down, round = Mathf.PI * 2f * j / across;
                    var d = new Vector3(Mathf.Sin(up) * Mathf.Cos(round), Mathf.Cos(up), Mathf.Sin(up) * Mathf.Sin(round));
                    var a = Vector3.Cross(d, Mathf.Abs(d.y) < 0.9f ? Vector3.up : Vector3.right).normalized; var b = Vector3.Cross(d, a);
                    const float e = 0.03f;
                    var n = Vector3.Cross(shape((d + a * e).normalized) - shape((d - a * e).normalized), shape((d + b * e).normalized) - shape((d - b * e).normalized)).normalized;
                    if (Vector3.Dot(n, d) < 0f) n = -n;
                    Point(shape(d), n, paint(d));
                }
            for (int i = 0; i < down; i++) for (int j = 0; j < across; j++) { int k = start + i * (across + 1) + j; Quad(k, k + 1, k + across + 2, k + across + 1); }
            return this;
        }

        /// <summary> A sheet bent as <paramref name="shape"/> says for (u, v) in 0..1, lit by the way it bends </summary>
        public Shapes Sheet(int across, int down, Func<float, float, Vector3> shape, Color color)
        {
            int start = points.Count;
            for (int i = 0; i <= down; i++)
                for (int j = 0; j <= across; j++)
                {
                    float u = (float)j / across, v = (float)i / down; const float e = 0.02f;
                    var n = Vector3.Cross(shape(Mathf.Min(1f, u + e), v) - shape(Mathf.Max(0f, u - e), v), shape(u, Mathf.Min(0.98f, v + e)) - shape(u, Mathf.Max(0.02f, v - e))).normalized;
                    Point(shape(u, v), n, color);
                }
            for (int i = 0; i < down; i++) for (int j = 0; j < across; j++) { int k = start + i * (across + 1) + j; Quad(k, k + 1, k + across + 2, k + across + 1); }
            return this;
        }

        /// <summary> Turns a profile (radius, height, radius, height…) round its own y axis. With soft, the light goes over the edges </summary>
        public Shapes Turn(Color color, float[] profile, int across = 18, bool soft = false)
        {
            int n = profile.Length / 2;
            Vector2 P(int i) => new Vector2(profile[i * 2], profile[i * 2 + 1]);
            Vector2 Out(int i) { var d = (P(i + 1) - P(i)).normalized; return new Vector2(d.y, -d.x); }
            for (int s = 0; s + 1 < n; s++)
            {
                Vector2 a = P(s), b = P(s + 1), na = Out(s), nb = na;
                if (soft) { if (s > 0) na = (na + Out(s - 1)).normalized; if (s + 2 < n) nb = (nb + Out(s + 1)).normalized; }
                int start = points.Count;
                for (int j = 0; j <= across; j++)
                {
                    float t = Mathf.PI * 2f * j / across;
                    var way = new Vector3(Mathf.Cos(t), 0f, Mathf.Sin(t));
                    Point(way * a.x + Vector3.up * a.y, way * na.x + Vector3.up * na.y, color); Point(way * b.x + Vector3.up * b.y, way * nb.x + Vector3.up * nb.y, color);
                }
                for (int j = 0; j < across; j++) { int k = start + j * 2; Quad(k, k + 1, k + 3, k + 2); }
            }
            return this;
        }

        /// <summary> A stick between two places </summary>
        public Shapes Stick(Vector3 a, Vector3 b, float r, Color color, int across = 8)
        {
            at = a; turn = Quaternion.FromToRotation(Vector3.up, b - a);
            float l = (b - a).magnitude;
            return Turn(color, new[] { r, 0f, r, l }, across);
        }

        /// <summary> Four corners, flat </summary>
        public Shapes Flat(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color)
        {
            var n = Vector3.Cross(b - a, d - a).normalized; int k = points.Count;
            Point(a, n, color); Point(b, n, color); Point(c, n, color); Point(d, n, color); Quad(k, k + 1, k + 2, k + 3);
            return this;
        }
    }
}
