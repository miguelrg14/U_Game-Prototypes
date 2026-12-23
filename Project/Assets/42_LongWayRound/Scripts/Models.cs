// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Prototypes.LongWayRound
{
    /// <summary> Soft shapes put together into one mesh, each with its own colour, so a doll is a handful of renderers </summary>
    public sealed class Shaper
    {
        readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
        readonly List<Color> c = new List<Color>();
        readonly List<int> t = new List<int>();
        public Matrix4x4 At = Matrix4x4.identity;

        int Point(Vector3 p, Vector3 normal, Color colour)
        {
            v.Add(At.MultiplyPoint3x4(p)); n.Add(At.inverse.transpose.MultiplyVector(normal).normalized); c.Add(colour);
            return v.Count - 1;
        }

        /// <summary> Turned so that it faces the way its normals do </summary>
        void Tri(int a, int b, int d)
        {
            if (Vector3.Dot(Vector3.Cross(v[b] - v[a], v[d] - v[a]), n[a] + n[b] + n[d]) < 0f) { int s = b; b = d; d = s; }
            t.Add(a); t.Add(b); t.Add(d);
        }

        void Grid(int across, int down, Func<float, float, (Vector3 p, Vector3 n)> at, Color colour)
        {
            int first = v.Count, w = across + 1;
            for (int j = 0; j <= down; j++) for (int i = 0; i <= across; i++) { var (p, normal) = at((float)i / across, (float)j / down); Point(p, normal, colour); }
            for (int j = 0; j < down; j++) for (int i = 0; i < across; i++) { int k = first + j * w + i; Tri(k, k + 1, k + w); Tri(k + 1, k + w + 1, k + w); }
        }

        static Vector3 Round(float u, float lat) => new Vector3(Mathf.Cos(u * 2f * Mathf.PI) * Mathf.Cos(lat), Mathf.Sin(lat), Mathf.Sin(u * 2f * Mathf.PI) * Mathf.Cos(lat));

        public Shaper Ball(Vector3 middle, Vector3 radii, Color colour, Quaternion? turn = null, int fine = 16)
        {
            var q = turn ?? Quaternion.identity;
            Grid(fine, Mathf.Max(4, fine * 3 / 4), (u, w) =>
            {
                var d = Round(u, (w - 0.5f) * Mathf.PI);
                return (middle + q * Vector3.Scale(d, radii), q * new Vector3(d.x / radii.x, d.y / radii.y, d.z / radii.z));
            }, colour);
            return this;
        }

        public Shaper Ball(Vector3 middle, float radius, Color colour, int fine = 16) => Ball(middle, Vector3.one * radius, colour, null, fine);

        /// <summary> A tapered rod with round ends </summary>
        public Shaper Rod(Vector3 a, Vector3 b, float ra, float rb, Color colour, int fine = 12)
        {
            var axis = b - a; var q = Quaternion.FromToRotation(Vector3.up, axis.sqrMagnitude > 1e-8f ? axis.normalized : Vector3.up); float len = axis.magnitude;
            Grid(fine, 10, (u, w) =>
            {
                bool top = w > 0.5f; float lat = (w - 0.5f) * Mathf.PI, r = top ? rb : ra;
                if (w == 0.5f) lat = 0f;
                var d = Round(u, lat);
                return ((top ? b : a) + q * (d * r), q * d);
            }, colour);
            if (len > 0f) Grid(fine, 1, (u, w) => { var d = Round(u, 0f); return (Vector3.Lerp(a, b, w) + q * (d * Mathf.Lerp(ra, rb, w)), q * d); }, colour);
            return this;
        }

        /// <summary> A cone or a drum, flat at both ends </summary>
        public Shaper Drum(Vector3 a, Vector3 b, float ra, float rb, Color colour, int fine = 16)
        {
            var axis = (b - a).normalized; var q = Quaternion.FromToRotation(Vector3.up, axis); float slope = (ra - rb) / Mathf.Max(1e-4f, (b - a).magnitude);
            Grid(fine, 1, (u, w) => { var d = Round(u, 0f); return (Vector3.Lerp(a, b, w) + q * (d * Mathf.Lerp(ra, rb, w)), q * (d + Vector3.up * slope)); }, colour);
            Grid(fine, 1, (u, w) => (a + q * (Round(u, 0f) * (ra * w)), -axis), colour);
            Grid(fine, 1, (u, w) => (b + q * (Round(u, 0f) * (rb * w)), axis), colour);
            return this;
        }

        /// <summary> A ring, or a part of one, round the y of the turn </summary>
        public Shaper Ring(Vector3 middle, Quaternion turn, float big, float small, Color colour, float from = 0f, float to = 1f, int fine = 20)
        {
            Grid(fine, 8, (u, w) =>
            {
                float a = Mathf.Lerp(from, to, u) * 2f * Mathf.PI, b = w * 2f * Mathf.PI;
                var o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); var d = o * Mathf.Cos(b) + Vector3.up * Mathf.Sin(b);
                return (middle + turn * (o * big + d * small), turn * d);
            }, colour);
            return this;
        }

        public Shaper Dome(Vector3 middle, Vector3 radii, Color colour, float from = 0f, float to = 1f, int fine = 20)
        {
            Grid(fine, 8, (u, w) =>
            {
                var d = Round(Mathf.Lerp(from, to, u), w * Mathf.PI * 0.5f);
                return (middle + Vector3.Scale(d, radii), new Vector3(d.x / radii.x, d.y / radii.y, d.z / radii.z));
            }, colour);
            Grid(fine, 1, (u, w) => (middle + Vector3.Scale(Round(Mathf.Lerp(from, to, u), 0f) * w, radii), Vector3.down), colour * 0.7f);
            return this;
        }

        public Mesh Done(string name)
        {
            var m = new Mesh { name = name, hideFlags = HideFlags.HideAndDontSave };
            if (v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(v); m.SetNormals(n); m.SetColors(c); m.SetTriangles(t, 0); m.RecalculateBounds();
            return m;
        }
    }

    /// <summary> Everything that stands on the planet. Feet at the origin, y up, looking along z </summary>
    public static class Models
    {
        public static readonly Color Skin = new Color(1f, 0.83f, 0.68f), Coat = new Color(0.86f, 0.24f, 0.26f), Wool = new Color(0.45f, 0.24f, 0.14f), Ink = new Color(0.13f, 0.09f, 0.11f),
            Steel = new Color(0.78f, 0.8f, 0.86f), Gold = new Color(1f, 0.77f, 0.2f), Cream = new Color(0.98f, 0.94f, 0.84f), Teal = new Color(0.14f, 0.52f, 0.55f), Rose = new Color(1f, 0.56f, 0.55f);
        public static readonly Color[] Buttons = { new Color(0.9f, 0.22f, 0.3f), new Color(1f, 0.58f, 0.12f), new Color(1f, 0.82f, 0.18f), new Color(0.26f, 0.7f, 0.38f), new Color(0.22f, 0.5f, 0.92f), new Color(0.62f, 0.36f, 0.82f) };

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static Quaternion E(float x, float y, float z) => Quaternion.Euler(x, y, z);

        // ───────────────────────────── The tailor ─────────────────────────────

        /// <summary> Coat, scarf and the scissors on the back </summary>
        public static Mesh Body()
        {
            var s = new Shaper();
            s.Drum(V(0, 0.34f, 0), V(0, 0.82f, 0), 0.31f, 0.19f, Coat).Ball(V(0, 0.8f, 0), V(0.2f, 0.12f, 0.17f), Coat).Ring(V(0, 0.36f, 0), Quaternion.identity, 0.3f, 0.028f, Gold);
            for (int i = 0; i < 3; i++) s.Ball(V(0, 0.71f - i * 0.12f, 0.205f + i * 0.031f), V(0.033f, 0.033f, 0.02f), Cream, null, 10);
            // a scarf with one end flying
            s.Ring(V(0, 0.86f, 0), Quaternion.identity, 0.15f, 0.062f, Teal);
            s.Rod(V(0.11f, 0.85f, -0.1f), V(0.2f, 0.68f, -0.24f), 0.055f, 0.045f, Teal);
            for (int k = -1; k <= 1; k += 2)
            {
                var q = E(0, 0, k * 27f);
                Vector3 c = V(0, 0.6f, -0.27f);
                s.Rod(c, c + q * V(0, 0.36f, 0), 0.028f, 0.006f, Steel).Rod(c, c + q * V(0, -0.13f, 0), 0.022f, 0.022f, Steel);
                s.Ring(c + q * V(0, -0.2f, 0), q * E(90, 0, 0), 0.07f, 0.022f, Gold);
            }
            s.Ball(V(0, 0.6f, -0.29f), 0.032f, Ink, 8);
            return s.Done("Body");
        }

        /// <summary> Round the neck at y 0 </summary>
        public static Mesh Head()
        {
            var s = new Shaper();
            var head = V(0, 0.27f, 0);
            s.Ball(head, V(0.3f, 0.28f, 0.27f), Skin, null, 28);
            for (int k = -1; k <= 1; k += 2)
            {
                // button eyes: a rim, two holes and a glint
                Vector3 at = head + V(k * 0.105f, 0.025f, 0.253f); var face = E(-4f, k * 22f, 0f);
                s.Ball(at, V(0.052f, 0.058f, 0.022f), Ink, face, 16);
                s.Ball(at + face * V(-0.014f, 0.004f, 0.022f), 0.0085f, Cream, 8).Ball(at + face * V(0.014f, -0.012f, 0.022f), 0.006f, Cream, 8);
                s.Ball(at + face * V(0.016f, 0.027f, 0.019f), 0.012f, Color.white, 8);
                s.Rod(at + face * V(-0.036f, 0.092f, -0.006f), at + face * V(0.034f, 0.098f + 0f, -0.008f), 0.009f, 0.009f, Wool, 6);
                s.Ball(head + V(k * 0.17f, -0.065f, 0.208f), V(0.055f, 0.032f, 0.015f), Rose, E(12f, k * 39f, 0f), 12);
            }
            s.Ball(head + V(0, -0.035f, 0.272f), V(0.03f, 0.026f, 0.025f), new Color(0.98f, 0.68f, 0.56f), null, 10);
            // a sewn smile
            Vector3 Mouth(float x) => head + V(x, -0.115f + x * x * 4.2f, Mathf.Sqrt(Mathf.Max(0f, 1f - x * x / 0.09f - 0.17f)) * 0.27f + 0.008f);
            for (int i = 0; i < 6; i++) { float a = -0.075f + i * 0.025f; s.Rod(Mouth(a), Mouth(a + 0.025f), 0.0085f, 0.0085f, Ink, 6); }
            // wool hair: tufts over the back and sides
            var r = new System.Random(3);
            for (int i = 0; i < 90; i++)
            {
                float y = 1f - 2f * (i + 0.5f) / 90f, a = i * 2.39996f, q = Mathf.Sqrt(1f - y * y);
                var d = V(Mathf.Cos(a) * q, y, Mathf.Sin(a) * q);
                bool face = d.z > 0.42f && d.y < 0.62f;
                if (face || d.y < -0.45f) continue;
                s.Ball(head + Vector3.Scale(d, V(0.3f, 0.28f, 0.27f)), 0.066f + 0.025f * (float)r.NextDouble(), Wool * (0.85f + 0.3f * (float)r.NextDouble()), 9);
            }
            // the thimble, a little to one side
            s.At = Matrix4x4.TRS(head + V(0.05f, 0.29f, -0.02f), E(-6f, 0f, -16f), Vector3.one);
            s.Drum(V(0, 0, 0), V(0, 0.21f, 0), 0.15f, 0.115f, Steel, 24).Ball(V(0, 0.21f, 0), V(0.115f, 0.05f, 0.115f), Steel).Ring(V(0, 0.012f, 0), Quaternion.identity, 0.152f, 0.02f, Gold);
            for (int j = 0; j < 3; j++) for (int i = 0; i < 14; i++) { float a = (i + j * 0.5f) / 14f * 2f * Mathf.PI, h = 0.07f + j * 0.047f, rr = Mathf.Lerp(0.15f, 0.115f, h / 0.21f); s.Ball(V(Mathf.Cos(a) * rr, h, Mathf.Sin(a) * rr), 0.012f, Steel * 0.6f, 6); }
            s.At = Matrix4x4.identity;
            return s.Done("Head");
        }

        /// <summary> Hangs down from the hip or the shoulder </summary>
        public static Mesh Leg() => new Shaper().Rod(V(0, 0, 0), V(0, -0.27f, 0), 0.078f, 0.07f, Teal * 0.75f).Ball(V(0, -0.33f, 0.035f), V(0.095f, 0.072f, 0.135f), Wool).Ring(V(0, -0.285f, 0), Quaternion.identity, 0.068f, 0.022f, Cream).Done("Leg");
        public static Mesh Arm() => new Shaper().Rod(V(0, 0, 0), V(0, -0.27f, 0), 0.072f, 0.056f, Coat).Ring(V(0, -0.27f, 0), Quaternion.identity, 0.055f, 0.022f, Cream).Ball(V(0, -0.33f, 0), 0.07f, Skin).Done("Arm");

        // ───────────────────────────── Moth-kind ─────────────────────────────

        public static Mesh GrubHead()
        {
            var s = new Shaper(); var green = new Color(0.63f, 0.83f, 0.27f);
            s.Ball(V(0, 0, 0), V(0.3f, 0.28f, 0.26f), green, null, 24);
            for (int k = -1; k <= 1; k += 2)
            {
                s.Ball(V(k * 0.115f, 0.06f, 0.21f), 0.082f, Cream).Ball(V(k * 0.11f, 0.055f, 0.283f), 0.042f, Ink).Ball(V(k * 0.095f, 0.076f, 0.318f), 0.013f, Color.white, 6);
                s.Rod(V(k * 0.11f, 0.24f, 0.05f), V(k * 0.2f, 0.45f, 0.13f), 0.022f, 0.016f, Wool).Ball(V(k * 0.205f, 0.46f, 0.135f), 0.052f, Rose);
                s.Ball(V(k * 0.17f, -0.05f, 0.2f), V(0.052f, 0.032f, 0.02f), Rose, E(10f, k * 40f, 0f), 10);
            }
            for (int i = 0; i < 4; i++) { float a = -0.06f + i * 0.04f; s.Rod(V(a, -0.11f + a * a * 7f, 0.245f), V(a + 0.04f, -0.11f + (a + 0.04f) * (a + 0.04f) * 7f, 0.245f), 0.012f, 0.012f, Ink, 6); }
            return s.Done("GrubHead");
        }

        public static Mesh GrubRing(bool pale) => new Shaper().Ball(V(0, 0, 0), V(0.25f, 0.23f, 0.19f), pale ? new Color(0.83f, 0.92f, 0.46f) : new Color(0.54f, 0.76f, 0.26f))
            .Ball(V(0.13f, -0.19f, 0), 0.06f, Wool, 8).Ball(V(-0.13f, -0.19f, 0), 0.06f, Wool, 8).Ball(V(0, 0.22f, 0), 0.04f, Gold, 8).Done("GrubRing");

        public static Mesh Weevil()
        {
            var s = new Shaper(); Color plum = new Color(0.55f, 0.3f, 0.62f), dusk = plum * 0.65f;
            s.Ball(V(0, 0.45f, -0.14f), V(0.38f, 0.36f, 0.45f), plum, E(-14, 0, 0), 28);
            var r = new System.Random(9);
            for (int i = 0; i < 26; i++) { var d = Planet.Somewhere(r); if (d.y < 0f) d.y = -d.y; s.Ball(V(0, 0.45f, -0.14f) + E(-14, 0, 0) * Vector3.Scale(d, V(0.375f, 0.355f, 0.445f)), 0.045f, i % 3 == 0 ? Gold : new Color(0.8f, 0.6f, 0.86f), 8); }
            s.Ball(V(0, 0.56f, 0.32f), 0.23f, dusk, 24);
            // the long snout, bent down
            s.Rod(V(0, 0.54f, 0.48f), V(0, 0.55f, 0.72f), 0.085f, 0.058f, dusk).Rod(V(0, 0.55f, 0.72f), V(0, 0.42f, 0.92f), 0.058f, 0.05f, dusk).Ring(V(0, 0.42f, 0.92f), E(150, 0, 0), 0.052f, 0.02f, Rose);
            for (int k = -1; k <= 1; k += 2)
            {
                s.Ball(V(k * 0.135f, 0.67f, 0.45f), 0.085f, Cream).Ball(V(k * 0.14f, 0.68f, 0.525f), 0.044f, Ink).Ball(V(k * 0.122f, 0.7f, 0.562f), 0.013f, Color.white, 6);
                s.Rod(V(k * 0.11f, 0.75f, 0.36f), V(k * 0.3f, 0.95f, 0.44f), 0.018f, 0.014f, Wool).Ball(V(k * 0.31f, 0.96f, 0.445f), 0.045f, Gold);
                for (int i = 0; i < 3; i++) { float z = 0.2f - i * 0.25f; var knee = V(k * 0.5f, 0.36f, z + (1 - i) * 0.06f); s.Rod(V(k * 0.26f, 0.32f, z), knee, 0.045f, 0.035f, Wool).Rod(knee, V(k * 0.55f, 0.02f, z + (1 - i) * 0.14f), 0.035f, 0.028f, Wool).Ball(V(k * 0.55f, 0.03f, z + (1 - i) * 0.14f), 0.045f, Wool, 8); }
            }
            return s.Done("Weevil");
        }

        public static Mesh Beetle()
        {
            var s = new Shaper(); Color shell = new Color(0.18f, 0.38f, 0.78f), edge = new Color(0.98f, 0.82f, 0.4f);
            var middle = V(0, 0.28f, -0.06f); var radii = V(0.58f, 0.56f, 0.66f);
            s.Dome(middle, radii, shell, 0f, 1f, 36).Ring(middle, Quaternion.identity, 0.6f, 0.0001f, shell);
            for (int i = 0; i < 36; i++) { float a = i / 36f * 2f * Mathf.PI; s.Ball(middle + V(Mathf.Cos(a) * radii.x, 0.02f, Mathf.Sin(a) * radii.z), 0.048f, edge, 8); }
            // the zip down the back, with its pull hanging at the front
            for (int i = 0; i <= 26; i++)
            {
                float a = Mathf.Lerp(-78f, 62f, i / 26f) * Mathf.Deg2Rad;
                var p = middle + V(0, Mathf.Cos(a) * radii.y, Mathf.Sin(a) * radii.z);
                s.Ball(p + V(i % 2 == 0 ? 0.028f : -0.028f, 0, 0), V(0.038f, 0.022f, 0.024f), Steel, E(a * Mathf.Rad2Deg, 0, 0), 8);
            }
            var pull = middle + V(0, Mathf.Cos(62f * Mathf.Deg2Rad) * radii.y + 0.06f, Mathf.Sin(62f * Mathf.Deg2Rad) * radii.z + 0.03f);
            s.Ring(pull, E(35, 0, 0), 0.07f, 0.02f, Gold);
            // stitched spots on the shell
            foreach (var spot in new[] { V(0.62f, 0.55f, 0.3f), V(-0.62f, 0.55f, 0.3f), V(0.7f, 0.45f, -0.45f), V(-0.7f, 0.45f, -0.45f), V(0.35f, 0.8f, -0.5f), V(-0.35f, 0.8f, -0.5f) })
                { var d = spot.normalized; var nor = new Vector3(d.x / radii.x, d.y / radii.y, d.z / radii.z).normalized; s.Ball(middle + Vector3.Scale(d, radii), V(0.085f, 0.022f, 0.085f), edge, Quaternion.FromToRotation(Vector3.up, nor), 12); }
            var head = V(0, 0.34f, 0.67f);
            s.Ball(head, V(0.24f, 0.21f, 0.19f), Wool * 0.8f);
            for (int k = -1; k <= 1; k += 2)
            {
                s.Ball(head + V(k * 0.1f, 0.06f, 0.14f), 0.07f, Cream).Ball(head + V(k * 0.096f, 0.052f, 0.205f), 0.036f, Ink).Ball(head + V(k * 0.082f, 0.068f, 0.236f), 0.011f, Color.white, 6);
                s.Rod(head + V(k * 0.1f, 0.19f, 0.1f), head + V(k * 0.02f, 0.11f, 0.2f), 0.02f, 0.02f, Ink, 6);
                s.Drum(head + V(k * 0.11f, -0.09f, 0.12f), head + V(k * 0.04f, -0.13f, 0.3f), 0.04f, 0.006f, edge, 8);
                for (int i = 0; i < 3; i++) { float z = 0.3f - i * 0.34f; s.Rod(V(k * 0.45f, 0.24f, z), V(k * 0.68f, 0.03f, z + (1 - i) * 0.1f), 0.06f, 0.04f, Wool).Ball(V(k * 0.68f, 0.035f, z + (1 - i) * 0.1f), 0.055f, Wool, 8); }
            }
            return s.Done("Beetle");
        }

        // ───────────────────────────── Things ─────────────────────────────

        /// <summary> Point along z, eye at the back </summary>
        public static Mesh Needle(Color metal)
        {
            var s = new Shaper();
            s.Rod(V(0, 0, -0.3f), V(0, 0, 0.18f), 0.028f, 0.028f, metal, 8).Drum(V(0, 0, 0.18f), V(0, 0, 0.45f), 0.028f, 0.001f, metal, 8).Ring(V(0, 0, -0.37f), E(0, 0, 0), 0.052f, 0.019f, metal);
            return s.Done("Needle");
        }

        /// <summary> Lies flat, four holes and the thread through them </summary>
        public static Mesh Button(Color colour)
        {
            var s = new Shaper();
            s.Drum(V(0, 0, 0), V(0, 0.1f, 0), 0.34f, 0.34f, colour, 28).Ring(V(0, 0.1f, 0), Quaternion.identity, 0.29f, 0.052f, colour * 1.12f, 0f, 1f, 32);
            for (int i = 0; i < 4; i++) { var p = E(0, i * 90 + 45, 0) * V(0, 0.101f, 0.11f); s.Ball(p, V(0.042f, 0.012f, 0.042f), Ink, null, 10); }
            for (int i = 0; i < 2; i++) s.Rod(E(0, i * 90 + 45, 0) * V(0, 0.115f, 0.11f), E(0, i * 90 + 225, 0) * V(0, 0.115f, 0.11f), 0.018f, 0.018f, Cream, 6);
            return s.Done("Button");
        }

        public static Mesh Lint()
        {
            var s = new Shaper(); var r = new System.Random(4); var grey = new Color(0.55f, 0.45f, 0.58f);
            s.Ball(Vector3.zero, 0.2f, grey);
            for (int i = 0; i < 40; i++) { var d = Planet.Somewhere(r); float k = (float)r.NextDouble(); s.Rod(d * 0.12f, d * (0.24f + 0.09f * k), 0.04f, 0.008f, grey * (0.75f + 0.6f * k), 5); }
            return s.Done("Lint");
        }

        /// <summary> Small things strewn over the planet so that it looks lived on; none is taller than a boot </summary>
        public static Mesh Strewn(Planet w, int seed, Predicate<Vector3> free)
        {
            var s = new Shaper(); var r = new System.Random(seed);
            float Next() => (float)r.NextDouble();
            for (int i = 0; i < 420; i++)
            {
                var d = Planet.Somewhere(r); int kind = r.Next(10);
                if (!free(d)) continue;
                var at = w.On(d, -0.02f);
                s.At = Matrix4x4.TRS(at, Quaternion.FromToRotation(Vector3.up, w.Normal(d)) * E(0, Next() * 360f, 0), Vector3.one * (0.75f + 0.55f * Next()));
                var colour = Buttons[r.Next(6)];
                if (kind < 4)
                {
                    // a felt flower
                    var petal = Color.Lerp(colour, Cream, 0.35f);
                    for (int p = 0; p < 5; p++) s.Ball(E(0, p * 72, 0) * V(0, 0.035f, 0.09f), V(0.06f, 0.018f, 0.082f), petal, E(-12, p * 72, 0), 8);
                    s.Ball(V(0, 0.055f, 0), V(0.05f, 0.035f, 0.05f), Gold, null, 8);
                }
                else if (kind < 7)
                {
                    // a tuft of green thread
                    var green = Color.Lerp(new Color(0.3f, 0.62f, 0.32f), new Color(0.62f, 0.8f, 0.35f), Next());
                    for (int b = 0; b < 7; b++) { float a = b * 0.9f; var tip = V(Mathf.Cos(a) * 0.11f, 0.17f + 0.1f * Next(), Mathf.Sin(a) * 0.11f); s.Rod(V(tip.x * 0.2f, 0, tip.z * 0.2f), tip, 0.02f, 0.008f, green, 5); }
                }
                else if (kind == 7)
                {
                    // a mushroom
                    s.Rod(V(0, 0, 0), V(0, 0.15f, 0), 0.055f, 0.042f, Cream, 8).Dome(V(0, 0.14f, 0), V(0.14f, 0.11f, 0.14f), Buttons[0], 0f, 1f, 14);
                    for (int p = 0; p < 4; p++) s.Ball(E(0, p * 97, 0) * V(0, 0.22f, 0.07f), 0.024f, Cream, 6);
                }
                else if (kind == 8)
                {
                    // a spool left lying
                    s.Drum(V(0, 0, 0), V(0, 0.04f, 0), 0.14f, 0.14f, Wool * 1.6f, 14).Drum(V(0, 0.04f, 0), V(0, 0.23f, 0), 0.1f, 0.1f, colour, 14).Drum(V(0, 0.23f, 0), V(0, 0.27f, 0), 0.14f, 0.14f, Wool * 1.6f, 14);
                    for (int b = 0; b < 4; b++) s.Ring(V(0, 0.07f + b * 0.045f, 0), Quaternion.identity, 0.101f, 0.007f, colour * 0.8f, 0f, 1f, 14);
                }
                else
                {
                    // a pin stuck in
                    var top = V(0.06f, 0.34f, 0); s.Rod(V(0, 0, 0), top, 0.01f, 0.01f, Steel, 5).Ball(top, 0.055f, colour, 10);
                }
            }
            s.At = Matrix4x4.identity;
            return s.Done("Strewn");
        }

        /// <summary> A felt cloud, flat underneath </summary>
        public static Mesh Cloud(int seed)
        {
            var s = new Shaper(); var r = new System.Random(seed);
            for (int i = 0; i < 9; i++)
            {
                float a = i * 2.4f, far = i == 0 ? 0f : 0.7f + (float)r.NextDouble() * 1.3f, size = 1.6f - far * 0.4f + (float)r.NextDouble() * 0.2f;
                s.Ball(V(Mathf.Cos(a) * far * 1.2f, size * 0.3f, Mathf.Sin(a) * far), V(size, size * 0.62f, size), new Color(1f, 0.97f, 0.93f));
            }
            return s.Done("Cloud");
        }

        /// <summary> Where a button belongs: a ring of running stitch </summary>
        public static Mesh Home(Color colour)
        {
            var s = new Shaper();
            for (int i = 0; i < 16; i += 1) s.Ring(V(0, 0.03f, 0), Quaternion.identity, 0.52f, 0.026f, colour, i / 16f, (i + 0.6f) / 16f, 4);
            return s.Done("Home");
        }
    }
}
