// Miguel Rodríguez Gallego
using System.Collections.Generic;
using UnityEngine;

namespace Prototypes.FiveFirsts
{
    /// <summary> Balls and limbs, drawn many at a time: each is two ends and two radii, and the graphics card does the rest </summary>
    public sealed class Limbs
    {
        const int Many = 48;
        readonly List<Vector4> a = new List<Vector4>(), b = new List<Vector4>(), c = new List<Vector4>();
        readonly Vector4[] sa = new Vector4[Many], sb = new Vector4[Many], sc = new Vector4[Many];
        readonly Mesh mesh;
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        public int Count => a.Count;

        public Limbs()
        {
            var at = new List<Vector3>(); var uv = new List<Vector2>(); var tris = new List<int>();
            const int Around = 8;
            for (int k = 0; k < Many; k++)
            {
                int first = at.Count;
                for (int ring = 0; ring < 8; ring++)
                {
                    float lat = (ring < 4 ? ring / 3f - 1f : (ring - 4) / 3f) * Mathf.PI / 2f;
                    for (int j = 0; j < Around; j++)
                    {
                        float lon = j * 2f * Mathf.PI / Around;
                        at.Add(new Vector3(Mathf.Cos(lat) * Mathf.Cos(lon), Mathf.Sin(lat), Mathf.Cos(lat) * Mathf.Sin(lon)));
                        uv.Add(new Vector2(k, ring < 4 ? 0f : 1f));
                        if (ring == 7) continue;
                        int p = first + ring * Around + j, q = first + ring * Around + (j + 1) % Around;
                        tris.Add(p); tris.Add(p + Around); tris.Add(q); tris.Add(q); tris.Add(p + Around); tris.Add(q + Around);
                    }
                }
            }
            mesh = new Mesh();
            mesh.SetVertices(at); mesh.SetNormals(at); mesh.SetUVs(0, uv); mesh.SetTriangles(tris, 0);
        }

        public void Dispose() => Object.Destroy(mesh);
        public void Clear() { a.Clear(); b.Clear(); c.Clear(); }

        public void Add(Vector3 from, float r, Vector3 to, float s, Color color, float glow = 0f)
        {
            a.Add(new Vector4(from.x, from.y, from.z, r)); b.Add(new Vector4(to.x, to.y, to.z, s));
            color = color.linear;
            c.Add(new Vector4(color.r, color.g, color.b, glow));
        }

        public void Ball(Vector3 at, float r, Color color, float glow = 0f) => Add(at, r, at, r, color, glow);

        public void Render(Material flesh, Material shadow)
        {
            block.SetVector("_Kind", new Vector4(1f, 0f, 0f, 0f));
            for (int from = 0; from < a.Count; from += Many)
            {
                for (int k = 0; k < Many; k++)
                {
                    bool real = from + k < a.Count;
                    sa[k] = real ? a[from + k] : new Vector4(0f, -50f, 0f, 0f);
                    sb[k] = real ? b[from + k] : new Vector4(0f, -50f, 0f, 0f);
                    sc[k] = real ? c[from + k] : Vector4.zero;
                }
                block.SetVectorArray("_CapA", sa); block.SetVectorArray("_CapB", sb); block.SetVectorArray("_CapC", sc);
                var where = new Bounds(Vector3.zero, Vector3.one * 400f);
                Graphics.RenderMesh(new RenderParams(flesh) { matProps = block, worldBounds = where }, mesh, 0, Matrix4x4.identity);
                if (shadow != null) Graphics.RenderMesh(new RenderParams(shadow) { matProps = block, worldBounds = where }, mesh, 0, Matrix4x4.identity);
            }
        }
    }

    /// <summary> What a list of genes looks like: one skin for all of the trunk, and legs that step where they are needed </summary>
    public sealed class Creature
    {
        public readonly Genes Genes;
        public Mesh Mesh;
        public int Triangles;
        public Color Skin, Mark, Bone = new Color(0.95f, 0.88f, 0.72f);
        readonly float s, half, round, neckY, neck;
        readonly Vector3 head;
        readonly Vector3[] feet = new Vector3[6], from = new Vector3[6], aim = new Vector3[6];
        readonly float[] step = new float[6];
        bool placed;
        float phase, pitch, yaw;
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();

        public float Half => half;
        public Vector3 HeadAt => head;
        public float NeckLength => neck;

        public Creature(Genes g)
        {
            Genes = g.Copy();
            s = g.Scale; half = s * (0.26f + 0.4f * g[Gene.Length]); round = s * (0.19f + 0.2f * g[Gene.Girth]);
            neckY = round * 0.35f; neck = s * (0.14f + 1.4f * g[Gene.Neck]);
            head = new Vector3(0f, neckY + neck * 0.86f, half * 0.75f + neck * 0.5f);
            Skin = Color.HSVToRGB(g[Gene.Hue], 0.5f + 0.25f * g[Gene.Tint], 0.72f + 0.2f * g[Gene.Tint]);
            Mark = Color.HSVToRGB(Mathf.Repeat(g[Gene.Hue] + 0.08f + 0.25f * g[Gene.Pattern], 1f), 0.65f, 0.42f + 0.25f * g[Gene.Tint]);
        }

        static float Noise(Vector3 p) => Mathf.PerlinNoise(p.x * 3f + 7f, p.z * 3f + 3f) * 0.6f + Mathf.PerlinNoise(p.y * 4f + 1f, p.z * 4f + 9f) * 0.4f;

        /// <summary> The skin, worked out from a distance: slow enough to be done one at a time </summary>
        public void Build(float cell)
        {
            var g = Genes;
            var f = new Field();
            float jaw = g[Gene.Jaw], tail = g[Gene.Tail], melt = s * 0.14f;
            f.Limb(new Vector3(0f, 0f, -half * 0.8f), new Vector3(0f, round * 0.1f, half * 0.8f), round * 0.86f, round, melt);
            f.Egg(new Vector3(0f, -round * 0.25f, -half * 0.1f), new Vector3(round, round * 0.95f, half * 0.8f + round * 0.4f), melt);
            // Hips, where the legs come out
            for (int k = 0; k < g.Pairs; k++) { var h = Hip(k, 1); f.Egg(h, Vector3.one * (round * 0.42f + s * 0.05f), melt); f.Egg(new Vector3(-h.x, h.y, h.z), Vector3.one * (round * 0.42f + s * 0.05f), melt); }
            var end = new Vector3(0f, round * 0.2f, -half - s * (0.35f + 0.35f * g[Gene.Length]));
            f.Limb(new Vector3(0f, 0f, -half * 0.7f), end, round * 0.62f, s * 0.05f, melt);
            if (tail > 0.12f) { f.Egg(end + new Vector3(0f, 0f, -s * 0.18f * tail), new Vector3(s * 0.045f, s * 0.42f * tail, s * 0.26f * tail + s * 0.04f), s * 0.08f); f.Egg(new Vector3(0f, round + s * 0.05f, -half * 0.1f), new Vector3(s * 0.04f, s * 0.24f * tail, half * 0.5f), s * 0.08f); }
            var root = new Vector3(0f, neckY, half * 0.75f);
            f.Limb(root - new Vector3(0f, round * 0.2f, round * 0.2f), head, round * 0.62f, s * 0.105f, melt);
            f.Egg(head + new Vector3(0f, s * 0.03f, s * 0.06f), new Vector3(s * 0.17f, s * 0.16f, s * 0.21f), s * 0.1f);
            f.Egg(head + new Vector3(0f, -s * 0.03f, s * (0.2f + 0.07f * jaw)), new Vector3(s * (0.115f + 0.02f * jaw), s * (0.09f + 0.03f * jaw), s * (0.13f + 0.13f * jaw)), s * 0.08f);
            f.Cut(head + new Vector3(0f, -s * 0.055f, s * (0.3f + 0.12f * jaw)), new Vector3(s * 0.2f, s * (0.014f + 0.022f * jaw), s * (0.1f + 0.15f * jaw)), s * 0.02f);
            float eye = s * (0.05f + 0.055f * g[Gene.Eyes]);
            foreach (int side in new[] { -1, 1 })
            {
                f.Egg(EyeAt(side) - new Vector3(side * eye * 0.35f, eye * 0.1f, eye * 0.3f), Vector3.one * eye * 1.12f, s * 0.05f);
                f.Limb(head + new Vector3(side * s * 0.11f, s * 0.1f, -s * 0.04f), head + new Vector3(side * s * 0.22f, s * 0.24f, -s * 0.14f), s * 0.04f, s * 0.012f, s * 0.05f); // ears
            }
            var box = new Bounds();
            box.SetMinMax(new Vector3(-s * 0.9f - round, Mathf.Min(-round * 1.6f, end.y - s * (0.1f + 0.45f * tail)), end.z - s * 0.6f), new Vector3(s * 0.9f + round, Mathf.Max(head.y + s * 0.4f, round + s * 0.5f), head.z + s * 0.75f));
            var patch = Skinner.Cover(f.At, box, cell * s);
            var colours = new List<Color>(patch.Points.Count);
            var uv = new List<Vector2>(patch.Points.Count);
            Color skin = Skin.linear, mark = Mark.linear, pale = Color.Lerp(Skin, new Color(1f, 0.95f, 0.82f), 0.62f).linear;
            float pattern = g[Gene.Pattern];
            for (int k = 0; k < patch.Points.Count; k++)
            {
                if (patch.Twin[k] < k) { colours.Add(colours[patch.Twin[k]]); uv.Add(Vector2.zero); continue; }
                Vector3 p = patch.Points[k], n = patch.Normals[k], q = p / s;
                float spots = pattern < 0.45f ? Mathf.SmoothStep(0f, 1f, (Noise(q * 1.6f) - 0.5f) * 9f) : Mathf.SmoothStep(0f, 1f, Mathf.Sin(q.z * (12f + 14f * pattern) + Mathf.Abs(q.x) * 5f + Noise(q) * 3f) * 2.5f);
                spots *= Mathf.SmoothStep(0f, 1f, n.y * 1.5f + 0.75f);
                var c = Color.Lerp(skin, mark, spots * 0.85f);
                c = Color.Lerp(c, pale, Mathf.SmoothStep(0f, 1f, -n.y * 1.6f - 0.1f));
                if (tail > 0.12f && p.z < end.z + s * 0.02f) c = Color.Lerp(c, mark, 0.8f);
                if (p.z > head.z + s * 0.12f && f.At(p + n * s * 0.03f) < s * 0.012f) c = new Color(0.12f, 0.03f, 0.04f);
                c.a = Mathf.Clamp01(0.25f + 0.75f * f.At(p + n * s * 0.13f) / (s * 0.12f));
                colours.Add(c);
                uv.Add(Vector2.zero);
            }
            if (Mesh == null) Mesh = new Mesh(); else Mesh.Clear();
            Mesh.SetVertices(patch.Points); Mesh.SetNormals(patch.Normals); Mesh.SetColors(colours); Mesh.SetUVs(0, uv); Mesh.SetTriangles(patch.Triangles, 0);
            Triangles = patch.Triangles.Count / 3;
        }

        /// <summary> Horns and thorns are thinner than the skin's cells, so they are drawn as limbs are </summary>
        void Bones(Limbs limbs, Matrix4x4 body, float sway)
        {
            float horns = Genes[Gene.Horns], thorns = Genes[Gene.Spikes];
            void Spike(Vector3 a, float ra, Vector3 b, float rb, Color c) => limbs.Add(body.MultiplyPoint3x4(Bent(a, sway)), ra, body.MultiplyPoint3x4(Bent(b, sway)), rb, c);
            Color old = Color.Lerp(Bone, new Color(0.5f, 0.36f, 0.26f), 0.55f);
            for (int side = -1; side <= 1; side += 2)
            {
                if (horns > 0.05f)
                {
                    float l = s * (0.2f + horns), w = s * (0.03f + 0.04f * horns);
                    Vector3 a = head + new Vector3(side * s * 0.075f, s * 0.13f, s * 0.05f), b = a + new Vector3(side * 0.16f, 0.17f, 0.02f) * l, c = b + new Vector3(side * 0.05f, 0.2f, 0.12f) * l, d = c + new Vector3(-side * 0.05f, 0.12f, 0.22f) * l;
                    Spike(a, w, b, w * 0.85f, old); Spike(b, w * 0.85f, c, w * 0.6f, Color.Lerp(old, Bone, 0.6f)); Spike(c, w * 0.6f, d, w * 0.12f, Bone);
                }
                if (thorns < 0.05f) continue;
                int n = 3 + (int)(4.9f * thorns);
                for (int k = 0; k < n; k++)
                {
                    float t = k / (n - 1f), z = Mathf.Lerp(-half * 1.05f, half * 0.8f, t), h = s * (0.08f + 0.26f * thorns) * (0.55f + 0.6f * Mathf.Sin(t * Mathf.PI)), high = t < 0.15f ? 0.45f : 0.8f;
                    var a = new Vector3(side * round * 0.38f, round * high, z);
                    Spike(a, h * 0.2f, a + new Vector3(side * 0.5f, 1f, -0.45f) * h, h * 0.02f, Color.Lerp(Bone, Mark, 0.25f));
                }
            }
        }

        Vector3 Hip(int pair, int side)
        {
            float t = Genes.Pairs == 1 ? 0.45f : (float)pair / (Genes.Pairs - 1);
            return new Vector3(side * round * 0.72f, -round * 0.3f, Mathf.Lerp(-half * 0.72f, half * 0.72f, t));
        }

        Vector3 EyeAt(int side) => head + new Vector3(side * s * 0.115f, s * 0.1f, s * 0.13f);

        /// <summary> The same bend that the graphics card gives to the skin </summary>
        Vector3 Bent(Vector3 p, float sway)
        {
            float back = Mathf.Clamp01((0.3f * half - p.z) / (half + s));
            p.x += Mathf.Sin(p.z / s * 2f + phase) * sway * s * back * back;
            Vector3 root = new Vector3(0f, neckY, half * 0.75f), q = p - root;
            float w = Mathf.Clamp01((q.z * 0.5f + q.y * 0.86f) / (neck + 0.1f * s)) * Mathf.Clamp01((p.z - half * 0.4f) / (half * 0.4f));
            w = w * w * (3f - 2f * w);
            return root + Quaternion.Euler(0f, yaw * w * Mathf.Rad2Deg, 0f) * (Quaternion.Euler(pitch * w * Mathf.Rad2Deg, 0f, 0f) * q);
        }

        /// <param name="look"> Height to put the mouth at while eating, or nothing </param>
        public void Draw(Limbs limbs, Material flesh, Material shadow, Vector3 at, float face, float speed, float dt, float? look, float turn, bool wet, float hurt, bool asleep = false)
        {
            float fast = Mathf.Clamp01(speed / 5f), breath = Mathf.Sin(Time.time * 2.2f + half * 90f) * 0.012f * s;
            phase += dt * (3f + speed * 2.2f / s);
            float lift = wet ? -s * 0.1f : Genes.LegLength + breath + Mathf.Abs(Mathf.Sin(phase)) * 0.03f * s * fast;
            float want = 0f;
            if (look is float h && !wet)
            {
                float up = Mathf.Asin(Mathf.Clamp((h + s * 0.06f - lift - neckY) / (neck + s * 0.12f), -1f, 1f));
                want = Mathf.Clamp(1.04f - up, -0.5f, 2.35f) + Mathf.Sin(Time.time * 7f) * 0.05f;
            }
            pitch = Mathf.Lerp(pitch, want + fast * 0.25f, 1f - Mathf.Exp(-dt * 7f));
            yaw = Mathf.Lerp(yaw, Mathf.Clamp(turn, -0.8f, 0.8f) + (look == null && speed < 0.3f ? 0.5f * Mathf.Sin(Time.time * 0.7f + s * 40f) : 0f), 1f - Mathf.Exp(-dt * 5f));
            float sway = 0.05f + 0.06f * fast + (wet ? 0.18f : 0f);
            // Low bodies with short legs stand low: the belly never touches
            var body = Matrix4x4.TRS(at + Vector3.up * Mathf.Max(lift, wet ? -9f : round * 1.15f), Quaternion.Euler(wet ? -8f : 0f, 90f - face * Mathf.Rad2Deg, 0f), Vector3.one);
            block.SetVector("_Kind", Vector4.zero);
            block.SetVector("_Bend", new Vector4(phase, sway, yaw, pitch));
            block.SetVector("_Body", new Vector4(half, neckY, s, neck));
            if (Mesh != null)
            {
                var where = new Bounds(at, Vector3.one * 14f);
                Graphics.RenderMesh(new RenderParams(flesh) { matProps = block, worldBounds = where }, Mesh, 0, body);
                if (shadow != null && !wet) Graphics.RenderMesh(new RenderParams(shadow) { matProps = block, worldBounds = where }, Mesh, 0, body);
            }
            Legs(limbs, body, at, face, speed, dt, wet);
            Bones(limbs, body, sway);
            float eye = s * (0.05f + 0.055f * Genes[Gene.Eyes]);
            bool shut = asleep || Mathf.Repeat(Time.time * 0.31f + half * 77f, 1f) > 0.96f;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 e = EyeAt(side), front = new Vector3(side * 0.62f, 0.12f, 0.76f);
                limbs.Ball(body.MultiplyPoint3x4(Bent(e, sway)), eye, shut ? Skin : hurt > 0.3f ? new Color(1f, 0.8f, 0.75f) : Color.white);
                if (!shut) { limbs.Ball(body.MultiplyPoint3x4(Bent(e + front * eye * 0.5f, sway)), eye * 0.62f, new Color(0.07f, 0.06f, 0.1f)); limbs.Ball(body.MultiplyPoint3x4(Bent(e + front * eye * 0.98f + new Vector3(0f, eye * 0.3f, 0f), sway)), eye * 0.17f, Color.white, 1f); }
                if (Genes[Gene.Jaw] > 0.35f)
                    for (int k = 0; k < 2; k++)
                    {
                        var t = head + new Vector3(side * s * (0.1f - 0.035f * k), -s * 0.035f, s * (0.24f + (0.13f + 0.03f * k) * Genes[Gene.Jaw] + 0.06f * k));
                        limbs.Add(body.MultiplyPoint3x4(Bent(t, sway)), s * 0.018f, body.MultiplyPoint3x4(Bent(t - new Vector3(0f, s * 0.07f, 0f), sway)), s * 0.004f, Color.white);
                    }
            }
        }

        void Legs(Limbs limbs, Matrix4x4 body, Vector3 at, float face, float speed, float dt, bool wet)
        {
            var ahead = new Vector3(Mathf.Cos(face), 0f, Mathf.Sin(face));
            float leg = Genes.LegLength, thick = s * (0.055f + 0.035f * Genes[Gene.Girth]), stride = leg * 0.55f + 0.05f, takes = Mathf.Clamp(stride / Mathf.Max(0.6f, speed) * 0.8f, 0.07f, 0.28f);
            Color dark = Color.Lerp(Skin, Mark, 0.55f);
            for (int k = 0; k < Genes.Pairs * 2; k++)
            {
                int pair = k / 2, side = k % 2 == 0 ? -1 : 1;
                Vector3 hip = body.MultiplyPoint3x4(Hip(pair, side)), rest = body.MultiplyPoint3x4(Hip(pair, side) + new Vector3(side * s * 0.07f, 0f, 0f));
                rest.y = 0f;
                if (wet)
                {
                    float paddle = Mathf.Sin(phase * 1.3f + k * 2.1f);
                    feet[k] = hip + new Vector3(0f, -leg * 0.5f, 0f) - ahead * leg * (0.4f + 0.3f * paddle);
                    placed = false;
                }
                else if (!placed || (feet[k] - at).sqrMagnitude > 16f * s * s) { feet[k] = rest; step[k] = 1f; }
                else if (step[k] < 1f)
                {
                    step[k] = Mathf.Min(1f, step[k] + dt / takes);
                    aim[k] = rest + ahead * Mathf.Min(speed * takes * 0.6f + stride * 0.5f * Mathf.Clamp01(speed), stride);
                    feet[k] = Vector3.Lerp(from[k], aim[k], step[k]) + Vector3.up * Mathf.Sin(step[k] * Mathf.PI) * leg * 0.24f;
                }
                else
                {
                    // One of each two stays on the ground
                    int other = Genes.Pairs == 1 ? k ^ 1 : k ^ 1, across = Genes.Pairs > 1 ? (k + 2) % (Genes.Pairs * 2) : k ^ 1;
                    float off = (feet[k] - rest).magnitude;
                    if (off > stride * 0.55f && step[other] >= 1f && step[across] >= 1f || off > stride * 1.5f) { step[k] = 0f; from[k] = feet[k]; }
                }
                Vector3 foot = feet[k] + Vector3.up * thick * 0.8f, line = foot - hip;
                float l = line.magnitude, bone = Mathf.Max(leg * 0.56f, l * 0.5f + 0.001f);
                var knee = hip + line * 0.5f + (ahead * (pair == Genes.Pairs - 1 && Genes.Pairs > 1 ? 1f : -1f) * -0.8f + body.MultiplyVector(new Vector3(side, 0f, 0f)) * 0.5f).normalized * Mathf.Sqrt(Mathf.Max(0f, bone * bone - l * l * 0.25f));
                limbs.Add(hip, thick * 1.55f, knee, thick, Skin);
                limbs.Add(knee, thick, foot, thick * 0.7f, dark);
                limbs.Add(foot, thick * 0.85f, foot + ahead * thick * 1.5f - Vector3.up * thick * 0.15f, thick * 0.7f, dark);
            }
            if (!wet) placed = true;
        }
    }
}
