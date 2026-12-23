// Miguel Rodríguez Gallego
// The three children: a soft round head with big eyes, lids, brows and a mouth that change, and a body with jointed limbs.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Prototypes.RainySunday
{
    public enum Pose { Stand, Walk, Sit, Cheer, Stamp, Cry, Ask, Crouch, Scribble, Lean }

    /// <summary> What a child shows this frame </summary>
    public struct Show { public Pose Pose; public float Mood, Fear, Talk, Walked, Time; public bool Angry, Tears; public Vector3 Look; }

    public class Puppet
    {
        class Look_ { public int Skin, Iris, Hair, Jumper, Trousers, Shoes; public float Height, Head; }
        static readonly Look_[] Looks = {
            new Look_ { Skin = 0xF4C3A0, Iris = 0x6B4226, Hair = 0xB9652B, Jumper = 0xEDB93A, Trousers = 0x46618A, Shoes = 0xC9524A, Height = 0.95f, Head = 0.118f },
            new Look_ { Skin = 0xC98F68, Iris = 0x4A3020, Hair = 0x33201A, Jumper = 0xCC5148, Trousers = 0x4A5A72, Shoes = 0x3B4252, Height = 1.12f, Head = 0.131f },
            new Look_ { Skin = 0xF0BC9C, Iris = 0x4E7A52, Hair = 0x7E3F22, Jumper = 0x35928C, Trousers = 0x3E4866, Shoes = 0xE3DCCF, Height = 1.32f, Head = 0.146f } };

        public readonly Transform Root;
        readonly Transform hips, body, head;
        readonly Transform[] arm = new Transform[2], fore = new Transform[2], thigh = new Transform[2], shin = new Transform[2], gaze = new Transform[2], lid = new Transform[2], brow = new Transform[2], tear = new Transform[2];
        readonly Mesh mouth; readonly Vector3[] lips = new Vector3[2 * Points], straight = new Vector3[2 * Points];
        const int Points = 11;
        readonly Look_ look; readonly Vector3[] browAt = new Vector3[2];
        float blink = 2f, shut, headYaw, headPitch, smile, open, frown; readonly System.Random random;
        readonly float[] mouthZ = new float[64];

        public float Height => look.Height;
        public float HeadRadius => look.Head;
        /// <summary> Where the face is, for the camera and for the eyes of others </summary>
        public Vector3 Face => head.TransformPoint(new Vector3(0f, -0.05f, 0.9f));

        static Color Rgb(int hex) => Shapes.Rgb(hex);

        // ───────────────────────────── The head ─────────────────────────────

        static readonly Vector3 CheekL = new Vector3(-0.62f, -0.38f, 0.7f).normalized, CheekR = new Vector3(0.62f, -0.38f, 0.7f).normalized;

        /// <summary> A ball of radius one, narrower at the chin and full at the cheeks </summary>
        static Vector3 Skull(Vector3 d)
        {
            float low = Mathf.Max(0f, -d.y), cheek = Mathf.Exp(-(d - CheekL).sqrMagnitude / 0.1f) + Mathf.Exp(-(d - CheekR).sqrMagnitude / 0.1f);
            var p = new Vector3(d.x * (1.02f - 0.2f * low * low), d.y * 0.98f, d.z * (0.95f - 0.1f * low * low));
            return p * (1f + 0.07f * cheek);
        }

        /// <summary> The front of the head at (x, y) </summary>
        static Vector3 Front(float x, float y)
        {
            var d = new Vector3(x, y, Mathf.Sqrt(Mathf.Max(0.05f, 1f - x * x - y * y))).normalized;
            for (int i = 0; i < 8; i++) { var p = Skull(d); d = (d + new Vector3(x - p.x, y - p.y, 0f) * 0.8f).normalized; }
            return Skull(d);
        }

        static float Smooth(float a, float b, float t) { t = Mathf.Clamp01((t - a) / (b - a)); return t * t * (3f - 2f * t); }

        public Puppet(int who, Material material, Transform under, List<UnityEngine.Object> made)
        {
            look = Looks[who]; random = new System.Random(who * 31 + 7);
            float H = look.Height, R = look.Head;
            Color skin = Rgb(look.Skin), hair = Rgb(look.Hair), jumper = Rgb(look.Jumper), trousers = Rgb(look.Trousers), shoes = Rgb(look.Shoes);
            Transform Node(string name, Transform parent, Vector3 at, Shapes shapes = null)
            {
                var go = shapes == null ? new GameObject(name) : new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(parent, false); go.transform.localPosition = at;
                if (shapes != null) { var m = shapes.Mesh(name); made.Add(m); go.GetComponent<MeshFilter>().sharedMesh = m; go.GetComponent<MeshRenderer>().sharedMaterials = new[] { material, material }; }
                return go.transform;
            }

            Root = Node(Temper.All[who].Name, under, Vector3.zero);
            float hip = 0.4f * H, neck = H - 1.9f * R, trunk = neck - hip;
            hips = Node("Hips", Root, new Vector3(0f, hip, 0f));
            var t = new Shapes().Of(Stuff.Cloth);
            t.At(0f, 0f).Turn(jumper, new[] { 0f, -0.01f * H, 0.098f * H, -0.005f * H, 0.108f * H, 0.03f * H, 0.096f * H, trunk * 0.45f, 0.1f * H, trunk * 0.72f, 0.085f * H, trunk * 0.9f, 0.045f * H, trunk, 0f, trunk + 0.005f * H }, 24, true);
            t.At(0f, 0f).Turn(Color.Lerp(jumper, Color.black, 0.15f), new[] { 0.1f * H, -0.008f * H, 0.112f * H, 0.01f * H, 0.11f * H, 0.035f * H }, 24, true);
            t.At(0f, trunk - 0.012f * H).Turn(Color.Lerp(jumper, Color.white, 0.55f), new[] { 0.052f * H, 0f, 0.05f * H, 0.02f * H, 0.034f * H, 0.024f * H }, 20, true);
            t.Of(Stuff.Skin).At(0f, trunk - 0.01f * H).Turn(skin, new[] { 0.033f * H, 0f, 0.031f * H, 0.07f * H }, 16);
            // Something on the chest to tell them apart at a glance
            t.Of(Stuff.Cloth);
            if (who == 0) t.At(0f, trunk * 0.55f, 0.098f * H).Ball(0.03f * H, 0.03f * H, 0.012f * H, Rgb(0x3F7A9C), 14);
            if (who == 1) for (int i = -1; i < 2; i++) t.At(i * 0.033f * H, trunk * 0.55f, 0.099f * H).Ball(0.012f * H, 0.012f * H, 0.008f * H, Rgb(0xF6E3A1), 10);
            if (who == 2) t.At(0f, trunk * 0.55f, 0.095f * H).Box(0.11f * H, 0.022f * H, 0.012f * H, Rgb(0xF4F1EA), 0.005f);
            body = Node("Body", hips, Vector3.zero, t); body.localScale = new Vector3(1f, 1f, 0.78f);

            for (int i = 0; i < 2; i++)
            {
                int s = i * 2 - 1; float upper = 0.155f * H, lower = 0.14f * H;
                var a = new Shapes().Of(Stuff.Cloth); a.Stick(Vector3.zero, new Vector3(0f, -upper, 0f), 0.033f * H, jumper, 12).At(0f, 0f).Ball(0.0335f * H, 0.0335f * H, 0.0335f * H, jumper, 12).At(0f, -upper).Ball(0.033f * H, 0.033f * H, 0.033f * H, jumper, 12);
                arm[i] = Node("Arm", hips, new Vector3(s * 0.09f * H, trunk - 0.055f * H, 0f), a);
                var f = new Shapes().Of(Stuff.Cloth); f.Stick(Vector3.zero, new Vector3(0f, -lower * 0.82f, 0f), 0.031f * H, jumper, 12).At(0f, -lower * 0.82f).Turn(Color.Lerp(jumper, Color.black, 0.15f), new[] { 0f, -0.012f * H, 0.03f * H, -0.008f * H, 0.033f * H, 0.012f * H, 0.03f * H, 0.016f * H }, 12);
                f.Of(Stuff.Skin).At(0f, -lower - 0.012f * H).Ball(0.028f * H, 0.035f * H, 0.022f * H, skin, 14).At(-s * 0.022f * H, -lower - 0.004f * H, 0.008f * H, 0f, 0f, -s * 35f).Ball(0.01f * H, 0.022f * H, 0.01f * H, skin, 10);
                fore[i] = Node("Fore", arm[i], new Vector3(0f, -upper, 0f), f);
                var g = new Shapes().Of(Stuff.Cloth); g.Stick(Vector3.zero, new Vector3(0f, -0.19f * H, 0f), 0.043f * H, trousers, 12).At(0f, 0f).Ball(0.046f * H, 0.046f * H, 0.046f * H, trousers, 12).At(0f, -0.19f * H).Ball(0.043f * H, 0.043f * H, 0.043f * H, trousers, 12);
                thigh[i] = Node("Thigh", hips, new Vector3(s * 0.05f * H, 0.005f * H, 0f), g);
                var n = new Shapes().Of(Stuff.Cloth); n.Stick(Vector3.zero, new Vector3(0f, -0.17f * H, 0f), 0.038f * H, trousers, 12);
                n.Of(Stuff.Gloss).At(0f, -0.183f * H, 0.022f * H).Box(0.078f * H, 0.05f * H, 0.125f * H, shoes, 0.022f * H); n.Of(Stuff.Plain).At(0f, -0.202f * H, 0.022f * H).Box(0.084f * H, 0.014f * H, 0.132f * H, Rgb(0xF4F1EA), 0.006f * H);
                shin[i] = Node("Shin", thigh[i], new Vector3(0f, -0.19f * H, 0f), n);
            }

            head = Node("Head", hips, new Vector3(0f, trunk + 0.82f * R, 0f)); head.localScale = Vector3.one * R;
            var k = new Shapes().Of(Stuff.Skin);
            var blush = Color.Lerp(skin, Rgb(0xE8706A), 0.42f); Vector3 bl = new Vector3(-0.56f, -0.34f, 0.76f).normalized, br = new Vector3(0.56f, -0.34f, 0.76f).normalized;
            k.At(0f, 0f).Blob(Skull, d => Color.Lerp(skin, blush, Mathf.Exp(-Mathf.Min((d - bl).sqrMagnitude, (d - br).sqrMagnitude) / 0.035f)), 64);
            foreach (int s in new[] { -1, 1 }) { k.At(s * 0.99f, -0.12f, -0.02f, 0f, s * -8f, 0f).Ball(0.1f, 0.18f, 0.13f, skin, 14); k.At(s * 1.05f, -0.12f, 0.02f).Ball(0.045f, 0.09f, 0.06f, Color.Lerp(skin, Rgb(0xD0786A), 0.35f), 10); }
            var nose = Front(0f, -0.23f);
            k.At(0f, nose.y, nose.z - 0.015f).Ball(0.075f, 0.062f, 0.062f, Color.Lerp(skin, Rgb(0xE07C68), 0.14f), 16);
            // Freckles for the youngest
            if (who == 0) foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 3; i++) { var p = Front(s * (0.3f + 0.085f * i), -0.25f - (i == 1 ? 0.06f : 0f)); k.At(p.x, p.y, p.z - 0.004f).Ball(0.016f, 0.016f, 0.012f, Color.Lerp(skin, Rgb(0x8A4A2A), 0.45f), 8); }
            // Eyes: the white barely out of the face, a big iris and two points of light
            for (int i = 0; i < 2; i++)
            {
                int s = i * 2 - 1; var p = Front(s * 0.355f, -0.02f); var centre = new Vector3(p.x, p.y, p.z - 0.064f);
                k.Of(Stuff.Gloss).At(centre.x, centre.y, centre.z, 0f, s * 14f, 0f).Ball(0.182f, 0.2f, 0.12f, Rgb(0xF7F4F0), 28);
                var iris = new Shapes().Of(Stuff.Gloss);
                iris.At(0f, 0f, 0.104f).Ball(0.102f, 0.114f, 0.03f, Color.Lerp(Rgb(look.Iris), Color.black, 0.45f), 24).At(0f, -0.006f, 0.113f).Ball(0.086f, 0.096f, 0.028f, Rgb(look.Iris), 24).At(0f, 0f, 0.131f).Ball(0.05f, 0.058f, 0.014f, Rgb(0x130E0C), 20);
                iris.Of(Stuff.Lamp).At(0.038f, 0.047f, 0.143f).Ball(0.028f, 0.03f, 0.008f, Color.white, 12).At(-0.035f, -0.04f, 0.141f).Ball(0.012f, 0.012f, 0.006f, Color.white, 10);
                gaze[i] = Node("Iris", head, centre + new Vector3(s * 0.004f, 0f, 0.006f), iris);
                // The upper lid: the top half of a shell that turns over the eye, with its lashes
                var l = new Shapes().Of(Stuff.Skin);
                Vector3 Shell_(float u, float v) { float a = (u - 0.5f) * Mathf.PI * 1.1f, b = v * Mathf.PI * 0.5f; return new Vector3(Mathf.Sin(a) * Mathf.Cos(b) * 0.204f, Mathf.Sin(b) * 0.232f, Mathf.Cos(a) * Mathf.Cos(b) * 0.156f); }
                l.At(0f, 0f).Sheet(20, 8, Shell_, Color.Lerp(skin, Rgb(0xB0705C), 0.12f));
                Color lash = Color.Lerp(hair, Color.black, 0.55f);
                for (int j = 0; j < 12; j++) { var a = Shell_(0.08f + 0.07f * j, 0f); var b = Shell_(0.08f + 0.07f * (j + 1), 0f); l.Of(Stuff.Plain).Stick(a, b, who == 0 ? 0.01f : 0.013f, lash, 6); }
                if (who != 0) l.Stick(Shell_(s < 0 ? 0.15f : 0.85f, 0f), Shell_(s < 0 ? 0.06f : 0.94f, 0.12f) * 1.04f, 0.011f, lash, 6);
                lid[i] = Node("Lid", head, centre + new Vector3(0f, 0f, 0.004f), l);
                var at = Front(s * 0.36f, 0.27f); browAt[i] = at + new Vector3(0f, 0f, 0.03f);
                var w = new Shapes(); Color thick = Color.Lerp(hair, Color.black, 0.2f);
                Vector3 On(float u) { float x = s * 0.36f + u * 0.16f, y = 0.27f + 0.035f * (1f - u * u); return Front(x, y) + new Vector3(0f, 0f, 0.022f) - browAt[i]; }
                for (int j = 0; j < 6; j++) { float u = -1f + j / 3f, rad = 0.026f * (1f - 0.35f * Mathf.Abs(u + 0.16f)); w.Stick(On(u), On(u + 1f / 3f), rad, thick, 8); w.At(On(u + 1f / 3f).x, On(u + 1f / 3f).y, On(u + 1f / 3f).z).Ball(rad * 0.95f, rad * 0.95f, rad * 0.95f, thick, 8); }
                brow[i] = Node("Brow", head, browAt[i], w);
                var drop = new Shapes().Of(Stuff.Gloss); drop.At(0f, 0f).Ball(0.045f, 0.065f, 0.04f, Rgb(0x8FD0F5), 12);
                tear[i] = Node("Tear", head, Vector3.zero, drop); tear[i].gameObject.SetActive(false);
            }
            Hair(k, who, hair);
            Node("Skull", head, Vector3.zero, k);

            mouth = new Mesh { name = "Mouth", hideFlags = HideFlags.HideAndDontSave }; made.Add(mouth); mouth.MarkDynamic();
            var go2 = new GameObject("Mouth", typeof(MeshFilter), typeof(MeshRenderer)); go2.transform.SetParent(head, false); go2.GetComponent<MeshFilter>().sharedMesh = mouth; go2.GetComponent<MeshRenderer>().sharedMaterial = material;
            for (int i = 0; i < mouthZ.Length; i++) mouthZ[i] = Front(0f, -0.75f + 0.5f * i / (mouthZ.Length - 1)).z;
            Mouth(0.5f, 0f);
            var normals = new Vector3[2 * Points]; var colors = new Color[2 * Points]; var kinds = new Vector2[2 * Points]; var tris = new int[6 * (Points - 1)];
            var lipColor = Rgb(0x8C3038).linear; lipColor.a = 1f;
            for (int i = 0; i < 2 * Points; i++) { normals[i] = Vector3.forward; colors[i] = lipColor; kinds[i] = new Vector2((int)Stuff.Plain, 0f); }
            for (int i = 0; i + 1 < Points; i++) { int o = i * 6, v = i * 2; tris[o] = v; tris[o + 1] = v + 2; tris[o + 2] = v + 3; tris[o + 3] = v; tris[o + 4] = v + 3; tris[o + 5] = v + 1; }
            mouth.vertices = lips; mouth.normals = normals; mouth.colors = colors; mouth.uv = kinds; mouth.triangles = tris; mouth.RecalculateBounds();
        }

        void Mouth(float grin, float gape)
        {
            float half = 0.2f + 0.035f * Mathf.Max(0f, grin) - 0.07f * gape * (1f - Mathf.Max(0f, grin));
            for (int i = 0; i < Points; i++)
            {
                float u = i * 2f / (Points - 1) - 1f, x = u * half, round = 1f - u * u;
                float y = -0.475f + grin * 0.085f * (u * u - 0.45f);
                float top = y + 0.015f * round + 0.008f + gape * 0.035f * Mathf.Sqrt(round), bottom = y - 0.015f * round - 0.008f - gape * 0.13f * Mathf.Sqrt(round);
                for (int k = 0; k < 2; k++)
                {
                    float yy = k == 0 ? top : bottom, f = Mathf.Clamp01((yy + 0.75f) / 0.5f) * (mouthZ.Length - 1); int a = Mathf.Min(mouthZ.Length - 2, (int)f);
                    float z = Mathf.Lerp(mouthZ[a], mouthZ[a + 1], f - a);
                    lips[i * 2 + k] = new Vector3(x, yy, z - x * x * 0.55f + 0.02f);
                }
            }
            mouth.vertices = lips;
        }

        static void Hair(Shapes k, int who, Color hair)
        {
            k.Of(Stuff.Cloth);
            // The cap follows the skull and sinks under the skin below the hairline
            float Line(Vector3 d)
            {
                float side = Mathf.Abs(d.x);
                if (d.z <= 0f) return who == 0 ? -0.34f : -0.5f;
                float front = who == 0 ? 0.6f + 0.05f * Mathf.Sin(d.x * 13f) : who == 1 ? 0.67f - 0.45f * side * side + 0.06f * Mathf.Exp(-d.x * d.x * 60f) : 0.45f + 0.025f * Mathf.Sin(d.x * 30f);
                float back = who == 0 ? -0.34f : -0.5f;
                return Mathf.Lerp(back, front, Smooth(0.05f, who == 2 ? 0.55f : 0.7f, d.z));
            }
            Vector3 Cap(Vector3 d)
            {
                float over = Smooth(-0.05f, 0.05f, d.y - Line(d)), round = Mathf.Atan2(d.x, d.z);
                float strands = 0.012f * Mathf.Sin(round * 17f + d.y * 4f) + 0.008f * Mathf.Sin(round * 29f - d.y * 9f);
                var p = Skull(d) * Mathf.Lerp(0.9f, 1.11f + strands, over);
                p.y += 0.035f * over;
                return p;
            }
            k.At(0f, 0f).Blob(Cap, d => Color.Lerp(hair, Color.white, 0.05f * Mathf.Max(0f, Mathf.Sin(Mathf.Atan2(d.x, d.z) * 11f + d.y * 3f))), 96);
            // A lock of hair: a flattened tube that thins to its end
            void Lock(Vector3 from, Vector3 mid, Vector3 to, float thick)
            {
                Vector3 Along_(float t) => Vector3.Lerp(Vector3.Lerp(from, mid, t), Vector3.Lerp(mid, to, t), t);
                Vector3 Tube(float u, float v)
                {
                    var p = Along_(v); var way = (Along_(Mathf.Min(1f, v + 0.05f)) - Along_(Mathf.Max(0f, v - 0.05f))).normalized;
                    var out_ = (p - way * Vector3.Dot(p, way)).normalized; var across = Vector3.Cross(way, out_);
                    float a = u * Mathf.PI * 2f, r = thick * Mathf.Max(0.05f, Mathf.Sin(Mathf.PI * (0.22f + 0.78f * v)));
                    return p + (out_ * (Mathf.Cos(a) * 0.55f) + across * Mathf.Sin(a)) * r;
                }
                k.At(0f, 0f).Sheet(12, 10, Tube, hair);
            }
            if (who == 0)
            {
                // A tuft that will not lie down, and a mop over the forehead
                Lock(new Vector3(0f, 1.02f, 0.1f), new Vector3(0f, 1.5f, 0.15f), new Vector3(0.3f, 1.38f, 0.35f), 0.17f);
                Lock(new Vector3(-0.1f, 1.02f, 0f), new Vector3(-0.25f, 1.38f, -0.05f), new Vector3(-0.42f, 1.28f, 0.08f), 0.13f);
                for (int i = 0; i < 5; i++) { float x = -0.46f + 0.23f * i; Lock(new Vector3(x * 0.7f, 0.95f, 0.5f), new Vector3(x, 0.83f, 0.9f), new Vector3(x + 0.13f, 0.6f, 0.9f - 0.3f * x * x), 0.15f); }
            }
            else if (who == 1)
            {
                // Two plaits tied with ribbons, and a parting
                foreach (int s in new[] { -1, 1 })
                {
                    for (int i = 0; i < 7; i++) { float t = i / 6f, r = 0.23f - 0.09f * t; k.At(s * (0.93f + 0.22f * Mathf.Sin(t * 2.4f)) + s * (i % 2 - 0.5f) * 0.07f, -0.3f - 0.17f * i, -0.22f + 0.3f * t, 0f, 0f, (i % 2 * 2 - 1) * 32f * s).Ball(r * 0.82f, r * 0.62f, r * 0.8f, hair, 14); }
                    k.At(s * 1.12f, -1.46f, 0.1f).Ball(0.13f, 0.07f, 0.13f, Rgb(0xF2C23E), 12);
                    foreach (int w in new[] { -1, 1 }) k.At(s * 1.12f + w * 0.14f, -1.45f, 0.12f, 0f, 0f, w * 25f).Ball(0.12f, 0.07f, 0.05f, Rgb(0xF2C23E), 10);
                    Lock(new Vector3(s * 1.12f, -1.5f, 0.1f), new Vector3(s * 1.14f, -1.66f, 0.12f), new Vector3(s * 1.1f, -1.8f, 0.14f), 0.11f);
                    k.At(s * 0.86f, 0.42f, 0.12f).Ball(0.2f, 0.2f, 0.22f, hair, 16);
                }
            }
            else
            {
                // Long hair down the back and locks by the ears, with a clip
                Vector3 Back(float u, float v) { float a = Mathf.PI * (0.52f + 0.96f * u), y = 0.3f - 2f * v, r = 1.1f - 0.18f * v * v + 0.025f * Mathf.Sin(u * 60f) + 0.12f * Mathf.Sin(v * 2.6f); return new Vector3(Mathf.Sin(a) * r * 1.02f, y, Mathf.Cos(a) * r * 0.82f - 0.05f); }
                k.At(0f, 0f).Sheet(48, 14, (u, v) => Back(1f - u, v), hair);
                for (int i = 0; i < 24; i++) { var p = Back(i / 23f, 1f); k.At(p.x, p.y, p.z).Ball(0.12f, 0.15f, 0.12f, hair, 8); }
                foreach (int s in new[] { -1, 1 }) Lock(new Vector3(s * 0.96f, 0.35f, 0.3f), new Vector3(s * 1.14f, -0.4f, 0.38f), new Vector3(s * 0.94f, -1.15f, 0.42f), 0.17f);
                k.At(0.78f, 0.66f, 0.6f, -20f, 45f, -30f).Box(0.3f, 0.085f, 0.09f, Rgb(0xF2C23E), 0.035f);
            }
        }

        // ───────────────────────────── Moving ─────────────────────────────

        static void Turn(Transform t, float x, float y, float z, float k) => t.localRotation = Quaternion.Slerp(t.localRotation, Quaternion.Euler(x, y, z), k);

        public void Animate(Show s, float dt)
        {
            float H = look.Height, k = 1f - Mathf.Exp(-12f * dt), time = s.Time + look.Height * 9f;
            float hip = 0.4f * H, lean = 0f;
            var a = new float[2, 3]; var f = new float[2]; var th = new float[2, 2]; var sh = new float[2];
            for (int i = 0; i < 2; i++) { int side = i * 2 - 1; a[i, 0] = 2f * Mathf.Sin(time * 1.3f + i); a[i, 2] = side * 11f; f[i] = -8f; }
            switch (s.Pose)
            {
                case Pose.Walk:
                    float phase = s.Walked / (0.19f * H) * 1.55f;
                    for (int i = 0; i < 2; i++) { float w = Mathf.Sin(phase + i * Mathf.PI); th[i, 0] = -30f * w; sh[i] = 45f * Mathf.Max(0f, Mathf.Cos(phase + i * Mathf.PI)); a[i, 0] = 30f * w; f[i] = -20f; }
                    hip += 0.012f * H * Mathf.Abs(Mathf.Cos(phase));
                    break;
                case Pose.Sit:
                    hip = 0.06f * H; lean = 4f;
                    for (int i = 0; i < 2; i++) { int side = i * 2 - 1; th[i, 0] = -86f; th[i, 1] = side * 20f; sh[i] = 8f; a[i, 0] = -34f; a[i, 2] = side * 6f; f[i] = -44f + 8f * Mathf.Sin(time * 2.1f + i * 2f); }
                    break;
                case Pose.Cheer:
                    hip += 0.05f * H * Mathf.Abs(Mathf.Sin(time * 7f));
                    for (int i = 0; i < 2; i++) { int side = i * 2 - 1; a[i, 0] = -68f; a[i, 2] = -side * (4f + 16f * Mathf.Abs(Mathf.Sin(time * 11f))); f[i] = -46f; }
                    break;
                case Pose.Stamp:
                    float st = Mathf.Max(0f, Mathf.Sin(time * 9f)); th[1, 0] = -38f * st; sh[1] = 55f * st;
                    for (int i = 0; i < 2; i++) { int side = i * 2 - 1; a[i, 0] = 14f; a[i, 2] = side * 22f; f[i] = -6f; }
                    break;
                case Pose.Cry:
                    lean = 7f; float sob = Mathf.Sin(time * 9f) * 3f;
                    for (int i = 0; i < 2; i++) { int side = i * 2 - 1; a[i, 0] = -48f + sob; a[i, 2] = -side * 6f; f[i] = -112f; }
                    break;
                case Pose.Ask:
                    a[1, 0] = -122f; a[1, 2] = 28f; f[1] = -34f + 26f * Mathf.Sin(time * 6f);
                    break;
                case Pose.Crouch:
                    hip = 0.17f * H; lean = 24f;
                    for (int i = 0; i < 2; i++) { th[i, 0] = -112f; sh[i] = 128f; a[i, 0] = -64f; f[i] = -50f; }
                    break;
                case Pose.Scribble:
                    a[1, 0] = -108f + 14f * Mathf.Sin(time * 5f); a[1, 2] = 8f + 16f * Mathf.Sin(time * 3.1f); f[1] = -26f;
                    break;
                case Pose.Lean:
                    lean = 26f;
                    for (int i = 0; i < 2; i++) { a[i, 0] = -84f + 6f * Mathf.Sin(time * 4f + i); f[i] = -20f; th[i, 0] = -26f; }
                    break;
            }
            hips.localPosition = Vector3.Lerp(hips.localPosition, new Vector3(0f, hip, 0f), k);
            Turn(hips, lean * 0.6f, 0f, 0f, k);
            for (int i = 0; i < 2; i++)
            {
                Turn(arm[i], a[i, 0], a[i, 1], a[i, 2], k); Turn(fore[i], f[i], 0f, 0f, k);
                Turn(thigh[i], th[i, 0] - lean * 0.6f, th[i, 1], 0f, k); Turn(shin[i], sh[i], 0f, 0f, k);
            }

            // Head towards what it looks at, the eyes make up the rest
            var to = hips.InverseTransformPoint(s.Look) - head.localPosition;
            float yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, pitch = -Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg;
            if (Mathf.Abs(yaw) > 100f) yaw = pitch = 0f;
            headYaw = Mathf.Lerp(headYaw, Mathf.Clamp(yaw, -55f, 55f), 1f - Mathf.Exp(-6f * dt));
            headPitch = Mathf.Lerp(headPitch, Mathf.Clamp(pitch, -24f, 22f) + (s.Pose == Pose.Cry ? 16f : 0f), 1f - Mathf.Exp(-6f * dt));
            float tilt = Mathf.Sin(time * 0.6f) * 2.5f + (s.Pose == Pose.Ask ? 7f : 0f);
            head.localRotation = Quaternion.Euler(headPitch, headYaw, tilt);
            float ey = Mathf.Clamp(yaw - headYaw, -16f, 16f), ex = Mathf.Clamp(pitch - headPitch, -12f, 12f);
            foreach (var g in gaze) g.localRotation = Quaternion.Euler(ex, ey, 0f);

            float fear = s.Fear, mood = s.Mood;
            smile = Mathf.Lerp(smile, s.Pose == Pose.Cry ? -1f : Mathf.Clamp((mood + 0.12f) * 1.5f, -1f, 1f) * (1f - fear) - 0.7f * fear - (s.Angry ? 0.5f : 0f), k);
            float talk = s.Talk > 0f ? Mathf.Abs(Mathf.Sin(time * 15f)) * 0.55f : 0f;
            open = Mathf.Lerp(open, Mathf.Max(talk, Mathf.Max(s.Pose == Pose.Cheer ? 0.75f : 0f, s.Pose == Pose.Cry ? 0.6f : fear > 0.5f ? 0.45f : 0f)), 1f - Mathf.Exp(-25f * dt));
            frown = Mathf.Lerp(frown, s.Angry ? -18f : Mathf.Clamp01(-mood * 1.3f) * 17f + fear * 22f + (s.Pose == Pose.Cry ? 12f : 0f), k);
            Mouth(smile, open);
            for (int i = 0; i < 2; i++)
            {
                int side = i * 2 - 1;
                brow[i].localPosition = browAt[i] + new Vector3(0f, 0.035f * Mathf.Clamp01(mood) + 0.07f * fear - (s.Angry ? 0.05f : 0f) - 0.012f, 0f);
                brow[i].localRotation = Quaternion.Euler(0f, 0f, -side * frown);
            }
            if ((blink -= dt) < 0f) blink = 2f + 3f * (float)random.NextDouble();
            float want = blink < 0.13f || s.Pose == Pose.Cry ? 1f : 0f;
            shut = Mathf.Lerp(shut, want, 1f - Mathf.Exp(-40f * dt));
            float rest = -50f + 9f * Mathf.Clamp01(mood) - 7f * fear + (s.Angry ? 16f : 0f) + 14f * Mathf.Clamp01(-mood);
            for (int i = 0; i < 2; i++) lid[i].localRotation = Quaternion.Euler(0f, (i * 2 - 1) * 14f, 0f) * Quaternion.Euler(Mathf.Lerp(rest, 74f, shut), 0f, 0f);
            for (int i = 0; i < 2; i++)
            {
                if (tear[i].gameObject.activeSelf != s.Tears) tear[i].gameObject.SetActive(s.Tears);
                float fall = Mathf.Repeat(time * 1.3f + i * 0.5f, 1f); int side = i * 2 - 1;
                tear[i].localPosition = new Vector3(side * (0.5f + 0.1f * fall), -0.18f - 0.75f * fall * fall, 0.92f - 0.1f * fall);
            }
        }

        /// <summary> Puts every joint where it goes at once </summary>
        public void Snap(Show s) { for (int i = 0; i < 40; i++) Animate(s, 0.1f); blink = 2f; shut = 0f; Animate(s, 0.001f); }
    }
}
