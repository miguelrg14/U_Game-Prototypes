// Miguel Rodríguez Gallego
using System.Collections.Generic;
using UnityEngine;
using Prototypes.Shared;

namespace Prototypes.HighWater
{
    /// <summary> Flat shapes that can be moved, tilted and scaled together, and with them everything there is in the house </summary>
    public sealed class Painter
    {
        public readonly ShapeBatch Shapes = new ShapeBatch();
        readonly List<Vector3> points = new List<Vector3>();
        Vector2 pivot;
        float cs = 1f, sn, scale = 1f;

        public static Color C(byte r, byte g, byte b, byte a = 255) => ((Color)new Color32(r, g, b, a)).linear;
        public static Color Faded(Color c, float a) { c.a *= a; return c; }

        public static readonly Color Ink = C(40, 36, 48), Paper = C(244, 234, 212), Wood = C(156, 110, 74), Steel = C(176, 186, 196), Red = C(206, 78, 64), Gold = C(238, 188, 88), Blue = C(92, 156, 204), Green = C(112, 164, 98);

        public void Tilt(Vector2 at, float degrees = 0f, float by = 1f)
        {
            pivot = at;
            scale = by;
            cs = Mathf.Cos(degrees * Mathf.Deg2Rad);
            sn = Mathf.Sin(degrees * Mathf.Deg2Rad);
        }

        public Vector2 T(float x, float y) => pivot + new Vector2(x * cs - y * sn, x * sn + y * cs) * scale;

        public void P(Color c, params float[] xy)
        {
            points.Clear();
            for (int k = 0; k < xy.Length; k += 2) points.Add(T(xy[k], xy[k + 1]));
            Shapes.ConvexPolygon(points, c);
        }

        public void B(float x, float y, float w, float h, Color c) => P(c, x - w / 2f, y - h / 2f, x + w / 2f, y - h / 2f, x + w / 2f, y + h / 2f, x - w / 2f, y + h / 2f);

        public void E(float x, float y, float rx, float ry, Color c, int sides = 20)
        {
            points.Clear();
            for (int k = 0; k < sides; k++)
            {
                float a = k * 2f * Mathf.PI / sides;
                points.Add(T(x + Mathf.Cos(a) * rx, y + Mathf.Sin(a) * ry));
            }
            Shapes.ConvexPolygon(points, c);
        }

        public void L(float ax, float ay, float bx, float by, float w, Color c) => Shapes.ThickLine(T(ax, ay), T(bx, by), w * scale, c);

        public void Plate(float x, float y, float w, float h, float r, Color c)
        {
            points.Clear();
            for (int q = 0; q < 4; q++)
                for (int k = 0; k <= 4; k++)
                {
                    float a = (q + k / 4f) * Mathf.PI / 2f;
                    points.Add(T(x + (q == 0 || q == 3 ? 1f : -1f) * (w / 2f - r) + Mathf.Cos(a) * r, y + (q < 2 ? 1f : -1f) * (h / 2f - r) + Mathf.Sin(a) * r));
                }
            Shapes.ConvexPolygon(points, c);
        }

        /// <summary> A thing, about one unit wide, sitting on y = 0 </summary>
        public void Draw(Thing t, Vector2 at, float s, float a = 1f, float degrees = 0f)
        {
            Tilt(at, degrees, s);
            Color F(Color c) => Faded(c, a);
            switch (t)
            {
                case Thing.Water:
                    Plate(0f, 0.38f, 0.52f, 0.76f, 0.12f, F(C(196, 226, 236)));
                    Plate(0f, 0.32f, 0.42f, 0.56f, 0.09f, F(Blue));
                    B(0f, 0.8f, 0.36f, 0.12f, F(C(96, 108, 124)));
                    break;
                case Thing.Food:
                    B(0f, 0.36f, 0.56f, 0.72f, F(Steel));
                    B(0f, 0.36f, 0.56f, 0.42f, F(Red));
                    E(0f, 0.36f, 0.14f, 0.14f, F(Gold));
                    E(0f, 0.72f, 0.28f, 0.07f, F(C(214, 220, 226)));
                    break;
                case Thing.Medicine:
                    Plate(0f, 0.32f, 0.84f, 0.64f, 0.1f, F(Color.white));
                    L(-0.13f, 0.64f, 0.13f, 0.64f, 0.12f, F(Red));
                    B(0f, 0.31f, 0.4f, 0.13f, F(Red));
                    B(0f, 0.31f, 0.13f, 0.4f, F(Red));
                    break;
                case Thing.Radio:
                    L(0.3f, 0.6f, 0.52f, 1.15f, 0.035f, F(Steel));
                    Plate(0f, 0.33f, 1f, 0.66f, 0.1f, F(C(150, 82, 58)));
                    E(-0.22f, 0.32f, 0.2f, 0.2f, F(Ink));
                    E(-0.22f, 0.32f, 0.13f, 0.13f, F(C(96, 84, 84)));
                    B(0.24f, 0.44f, 0.34f, 0.12f, F(Gold));
                    E(0.24f, 0.2f, 0.07f, 0.07f, F(Paper));
                    break;
                case Thing.Tools:
                    L(-0.2f, 0.5f, 0f, 0.74f, 0.07f, F(Ink)); L(0f, 0.74f, 0.2f, 0.5f, 0.07f, F(Ink));
                    P(F(Red), -0.5f, 0f, 0.5f, 0f, 0.44f, 0.5f, -0.44f, 0.5f);
                    B(0f, 0.38f, 0.94f, 0.08f, F(C(150, 52, 46)));
                    B(0f, 0.32f, 0.14f, 0.16f, F(Steel));
                    break;
                case Thing.Rope:
                    for (int k = 0; k < 3; k++) { E(0f, 0.12f + 0.16f * k, 0.42f, 0.13f, F(C(150, 116, 74))); E(0f, 0.15f + 0.16f * k, 0.4f, 0.1f, F(C(208, 172, 116))); }
                    E(0f, 0.5f, 0.18f, 0.05f, F(C(110, 84, 56)));
                    break;
                case Thing.Axe:
                    L(-0.4f, 0.05f, 0.3f, 0.85f, 0.1f, F(Wood));
                    P(F(Steel), 0.1f, 0.78f, 0.34f, 0.6f, 0.62f, 0.7f, 0.56f, 1.02f, 0.26f, 0.98f);
                    P(F(Color.white), 0.55f, 0.66f, 0.64f, 0.7f, 0.58f, 1.04f, 0.49f, 1.02f);
                    break;
                case Thing.Lamp:
                    B(0f, 0.08f, 0.42f, 0.16f, F(C(84, 92, 108)));
                    P(F(Color.Lerp(Gold, Color.white, 0.4f)), -0.16f, 0.16f, 0.16f, 0.16f, 0.22f, 0.4f, 0.13f, 0.64f, -0.13f, 0.64f, -0.22f, 0.4f);
                    P(F(C(240, 130, 50)), -0.07f, 0.2f, 0.07f, 0.2f, 0f, 0.46f);
                    B(0f, 0.68f, 0.3f, 0.1f, F(C(84, 92, 108)));
                    L(-0.16f, 0.72f, 0f, 0.92f, 0.035f, F(Ink)); L(0f, 0.92f, 0.16f, 0.72f, 0.035f, F(Ink));
                    break;
                case Thing.Map:
                    P(F(C(232, 214, 168)), -0.52f, 0.06f, -0.18f, 0f, -0.18f, 0.62f, -0.52f, 0.68f);
                    P(F(C(212, 192, 146)), -0.18f, 0f, 0.18f, 0.06f, 0.18f, 0.68f, -0.18f, 0.62f);
                    P(F(C(232, 214, 168)), 0.18f, 0.06f, 0.52f, 0f, 0.52f, 0.62f, 0.18f, 0.68f);
                    L(-0.44f, 0.5f, -0.1f, 0.3f, 0.05f, F(Blue)); L(-0.1f, 0.3f, 0.44f, 0.36f, 0.05f, F(Blue));
                    L(0.26f, 0.42f, 0.4f, 0.56f, 0.04f, F(Red)); L(0.26f, 0.56f, 0.4f, 0.42f, 0.04f, F(Red));
                    break;
                case Thing.Oars:
                    for (int k = -1; k <= 1; k += 2)
                    {
                        L(k * 0.38f, 0.02f, -k * 0.24f, 0.9f, 0.07f, F(Wood));
                        P(F(C(196, 146, 98)), -k * 0.18f, 0.74f, -k * 0.38f, 0.78f, -k * 0.5f, 1.16f, -k * 0.34f, 1.2f);
                    }
                    break;
                case Thing.Flares:
                    for (int k = -1; k <= 1; k++)
                    {
                        B(k * 0.2f, 0.3f, 0.15f, 0.6f, F(k == 0 ? C(226, 92, 70) : Red));
                        B(k * 0.2f, 0.66f, 0.12f, 0.12f, F(Gold));
                    }
                    B(0f, 0.28f, 0.62f, 0.13f, F(Ink));
                    break;
                case Thing.Rod:
                    L(-0.42f, 0f, 0.36f, 1.1f, 0.05f, F(Wood));
                    E(-0.2f, 0.26f, 0.1f, 0.1f, F(Steel));
                    L(0.36f, 1.1f, 0.44f, 0.34f, 0.018f, F(Ink));
                    E(0.44f, 0.32f, 0.06f, 0.08f, F(Red));
                    break;
                case Thing.Tarp:
                    Plate(0f, 0.2f, 1.02f, 0.4f, 0.14f, F(C(58, 110, 164)));
                    Plate(0f, 0.34f, 0.94f, 0.26f, 0.12f, F(C(84, 142, 196)));
                    B(-0.24f, 0.26f, 0.06f, 0.44f, F(C(208, 172, 116))); B(0.24f, 0.26f, 0.06f, 0.44f, F(C(208, 172, 116)));
                    break;
                case Thing.Blanket:
                    for (int k = 0; k < 3; k++) Plate(0f, 0.12f + 0.19f * k, 0.92f - 0.05f * k, 0.2f, 0.09f, F(k == 1 ? Paper : C(174, 86, 96)));
                    B(0.2f, 0.32f, 0.08f, 0.56f, F(C(110, 142, 150)));
                    break;
                case Thing.Book:
                    P(F(C(66, 98, 112)), -0.38f, 0f, 0.3f, 0f, 0.4f, 0.12f, -0.28f, 0.12f);
                    P(F(Paper), -0.34f, 0.1f, 0.34f, 0.1f, 0.38f, 0.24f, -0.3f, 0.24f);
                    P(F(C(84, 124, 140)), -0.38f, 0.22f, 0.3f, 0.22f, 0.4f, 0.34f, -0.28f, 0.34f);
                    break;
                case Thing.Guitar:
                    E(0f, 0.26f, 0.33f, 0.28f, F(C(202, 134, 72)));
                    E(0f, 0.56f, 0.25f, 0.22f, F(C(202, 134, 72)));
                    E(0f, 0.46f, 0.1f, 0.1f, F(Ink));
                    B(0f, 0.98f, 0.09f, 0.66f, F(C(104, 70, 52)));
                    B(0f, 1.34f, 0.15f, 0.16f, F(C(76, 52, 42)));
                    B(0f, 0.2f, 0.2f, 0.05f, F(Ink));
                    break;
            }
        }

        public static readonly Color[] Coats = { C(236, 184, 66), C(74, 104, 150), C(150, 92, 130), C(206, 84, 66) };
        static readonly Color[] skins = { C(226, 172, 136), C(200, 146, 110), C(238, 198, 168), C(220, 164, 126) };
        static readonly Color[] hairs = { C(88, 48, 38), C(52, 44, 44), C(216, 214, 212), C(120, 70, 42) };

        /// <summary> Which of the four: Vera, Otto, Nana or Pip </summary>
        public static int Who(Thing? t) => t.HasValue ? (int)t.Value - (int)Thing.Otto + 1 : 0;

        public void Head(int who, float x, float y, float look, bool ill, bool shut, float smile, float a = 1f)
        {
            var skin = Faded(ill ? Color.Lerp(skins[who], C(150, 180, 120), 0.45f) : skins[who], a);
            var hair = Faded(hairs[who], a);
            if (who == 0) E(x - 0.02f, y - 0.03f, 0.27f, 0.32f, hair);
            if (who == 2) E(x, y + 0.3f, 0.12f, 0.11f, hair);
            E(x, y, 0.22f, 0.25f, skin);
            if (who == 1) { P(hair, x - 0.22f, y - 0.03f, x + 0.22f, y - 0.03f, x + 0.16f, y - 0.24f, x, y - 0.31f, x - 0.16f, y - 0.24f); E(x, y - 0.09f, 0.08f, 0.03f, Faded(C(120, 54, 50), a)); }
            P(hair, x - 0.225f, y + 0.06f, x - 0.1f, y + 0.15f, x + 0.1f, y + 0.15f, x + 0.225f, y + 0.06f, x + 0.17f, y + 0.24f, x, y + 0.29f, x - 0.17f, y + 0.24f);
            if (who == 3) P(Faded(C(66, 118, 128), a), x - 0.25f, y + 0.1f, x + 0.25f, y + 0.1f, x + 0.18f, y + 0.27f, x, y + 0.35f, x - 0.18f, y + 0.27f);
            for (int k = -1; k <= 1; k += 2)
            {
                float ex = x + k * 0.085f + look * 0.04f;
                if (shut) L(ex - 0.035f, y + 0.02f, ex + 0.035f, y + 0.02f, 0.02f, Faded(Ink, a));
                else E(ex, y + 0.02f, 0.027f, 0.035f, Faded(Ink, a), 10);
            }
            if (who == 2) for (int k = -1; k <= 1; k += 2) Shapes.Circle(T(x + k * 0.085f + look * 0.04f, y + 0.02f), 0.065f * scale, Faded(Ink, a), 14);
            if (who == 1) return;
            float m = y - 0.11f, up = smile * 0.03f;
            L(x - 0.06f, m + up, x, m - up, 0.02f, Faded(C(120, 54, 50), a));
            L(x, m - up, x + 0.06f, m + up, 0.02f, Faded(C(120, 54, 50), a));
        }

        /// <summary> Somebody from the side, on their feet, sitting or lying down; feet at the point </summary>
        public void Figure(int who, Vector2 at, float s, float look, int pose, float smile, bool ill, float walk = 0f)
        {
            float tall = who == 3 ? 0.74f : who == 1 ? 1.1f : who == 2 ? 0.9f : 1f, t = Time.time + who * 1.7f, breath = 0.012f * Mathf.Sin(t * 2f);
            bool shut = pose == 2 || Mathf.Repeat(t, 3.7f) < 0.12f;
            var coat = Coats[who];
            var dark = Color.Lerp(coat, Ink, 0.35f);
            if (pose == 2)
            {
                Tilt(at, 0f, s);
                Plate(0f, 0.09f, 1.7f, 0.18f, 0.08f, C(190, 176, 152));
                E(-0.62f, 0.26f, 0.26f, 0.13f, Paper);
                Tilt(at + new Vector2(-0.55f, 0.33f) * s, 70f, s * 0.95f);
                Head(who, 0f, 0f, 0f, ill, true, -0.5f);
                Tilt(at, 0f, s);
                P(coat, -0.36f, 0.14f, 0.82f, 0.14f, 0.8f, 0.34f, 0.35f, 0.42f + breath, -0.2f, 0.46f + breath, -0.38f, 0.36f);
                P(dark, -0.36f, 0.14f, 0.82f, 0.14f, 0.82f, 0.2f, -0.36f, 0.2f);
                return;
            }
            Tilt(at, 0f, s * tall);
            float low = pose == 1 ? -0.4f : 0f, swing = Mathf.Sin(walk) * 0.16f;
            var trousers = Color.Lerp(Ink, coat, 0.15f);
            if (pose == 1)
            {
                L(-0.02f, 0.12f, 0.42f, 0.14f, 0.17f, trousers);
                E(0.46f, 0.12f, 0.1f, 0.12f, Ink);
            }
            else
            {
                L(-0.09f, 0.55f, -0.1f - swing, 0.06f, 0.15f, trousers); L(0.09f, 0.55f, 0.1f + swing, 0.06f, 0.15f, trousers);
                E(-0.07f - swing, 0.05f, 0.13f, 0.06f, Ink); E(0.13f + swing, 0.05f, 0.13f, 0.06f, Ink);
            }
            P(coat, -0.27f, 0.46f + low, 0.27f, 0.46f + low, 0.24f, 1f + low + breath, 0.12f, 1.12f + low + breath, -0.12f, 1.12f + low + breath, -0.24f, 1f + low + breath);
            if (who == 2) P(C(206, 190, 160), -0.29f, 0.82f + low, 0f, 0.68f + low, 0.29f, 0.82f + low, 0.13f, 1.13f + low, -0.13f, 1.13f + low);
            if (who == 1) { L(-0.13f, 0.5f + low, -0.12f, 1.08f + low, 0.05f, dark); L(0.13f, 0.5f + low, 0.12f, 1.08f + low, 0.05f, dark); }
            if (who == 0) L(0f, 0.48f + low, 0f, 1.08f + low, 0.025f, dark);
            L(-0.23f, 1f + low, -0.3f + swing * 0.5f, 0.62f + low, 0.11f, dark); L(0.23f, 1f + low, 0.3f - swing * 0.5f, 0.62f + low, 0.11f, dark);
            E(-0.3f + swing * 0.5f, 0.58f + low, 0.06f, 0.06f, skins[who], 10); E(0.3f - swing * 0.5f, 0.58f + low, 0.06f, 0.06f, skins[who], 10);
            Head(who, look * 0.03f, 1.34f + low + breath, look, ill, shut, smile);
        }

        /// <summary> Somebody seen from above </summary>
        public void FromAbove(int who, Vector2 at, float s, float degrees, float walk)
        {
            Tilt(at, degrees, s);
            float swing = Mathf.Sin(walk) * 0.16f;
            E(0.04f + swing, 0.12f, 0.14f, 0.08f, Ink, 10); E(0.04f - swing, -0.12f, 0.14f, 0.08f, Ink, 10);
            E(0f, 0f, 0.17f, 0.31f, Coats[who]);
            E(0.13f - swing * 0.7f, 0.27f, 0.1f, 0.07f, skins[who], 10); E(0.13f + swing * 0.7f, -0.27f, 0.1f, 0.07f, skins[who], 10);
            E(0.02f, 0f, 0.18f, 0.18f, hairs[who]);
            if (who == 3) E(0.02f, 0f, 0.17f, 0.17f, C(66, 118, 128));
            if (who == 2) E(-0.14f, 0f, 0.09f, 0.09f, hairs[who]);
            E(0.15f, 0f, 0.06f, 0.09f, skins[who], 10);
        }
    }
}
