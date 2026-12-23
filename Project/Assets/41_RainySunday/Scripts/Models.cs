// Miguel Rodríguez Gallego
// The flat, what stands in it and the things of the games, out of rounded boxes, balls and turned shapes.
using System;
using UnityEngine;

namespace Prototypes.RainySunday
{
    public static class Models
    {
        public static Color Rgb(int hex) => Shapes.Rgb(hex);
        static readonly Color White = Rgb(0xF4F1EA), Honey = Rgb(0xB98550), Oak = Rgb(0xC28F5C), Walnut = Rgb(0x84583A), Dark = Rgb(0x2E3038), Steel = Rgb(0xC3CAD1), Cream = Rgb(0xEFE3CC),
            Red = Rgb(0xC9524A), Teal = Rgb(0x3F9B93), Yellow = Rgb(0xE8B53C), Blue = Rgb(0x4C78A8), Green = Rgb(0x6E9E57), Plum = Rgb(0x8A6488), Pink = Rgb(0xD98C95), Navy = Rgb(0x3D4E73);

        /// <summary> Floor, ceiling, walls with their holes, skirting, frames and door lintels. The shader paints each wall by the room it looks into </summary>
        public static Mesh Shell(Flat flat)
        {
            var m = new Shapes();
            void Plate(float x0, float z0, float x1, float z1, float y, float up, Stuff s, Color c) => m.Of(s).Face(new Vector3(x0, y, z0), new Vector3(x0, y, z1), new Vector3(x1, y, z1), new Vector3(x1, y, z0), new Vector3(0f, up, 0f), c);
            Plate(0f, 0f, 6.4f, 4.4f, 0f, 1f, Stuff.Boards, Honey); Plate(6.4f, 0f, 11f, 4.4f, 0f, 1f, Stuff.Chequer, Rgb(0xE8DCC4)); Plate(0f, 4.4f, 11f, 5.6f, 0f, 1f, Stuff.Boards, Rgb(0xA8774A));
            Plate(0f, 5.6f, 8.2f, 9f, 0f, 1f, Stuff.Boards, Rgb(0xC49563)); Plate(8.2f, 5.6f, 11f, 9f, 0f, 1f, Stuff.Tiles, Rgb(0xC9DADB));
            Plate(0f, 0f, 11f, 9f, Flat.Ceiling, -1f, Stuff.Plain, Cream);
            void Wall(float x0, float z0, float x1, float z1, float y0, float y1)
            {
                if (x1 - x0 < 0.001f || z1 - z0 < 0.001f) return;
                m.Of(Stuff.Wall).Put((x0 + x1) / 2f, y0, (z0 + z1) / 2f, x1 - x0, y1 - y0, z1 - z0, Color.white, 0.004f);
                if (y0 < 0.01f) m.Of(Stuff.Plain).Put((x0 + x1) / 2f, 0f, (z0 + z1) / 2f, x1 - x0 + 0.026f, 0.09f, z1 - z0 + 0.026f, White, 0.008f);
            }
            // The two walls with windows
            foreach (float z in new[] { 0f, Flat.Deep })
            {
                float from = 0f;
                for (float x = 0f; x < Flat.Wide + 1f;)
                {
                    Opening next = null;
                    foreach (var o in flat.Openings) if (o.Window && Mathf.Abs(o.Mid.y - z) < 0.1f && o.Mid.x - o.Width / 2f >= x - 0.001f && (next == null || o.Mid.x < next.Mid.x)) next = o;
                    if (next == null) break;
                    float a = next.Mid.x - next.Width / 2f, b = next.Mid.x + next.Width / 2f;
                    Wall(from, z - 0.06f, a, z + 0.06f, 0f, Flat.Ceiling); Wall(a, z - 0.06f, b, z + 0.06f, 0f, next.Low); Wall(a, z - 0.06f, b, z + 0.06f, next.High, Flat.Ceiling);
                    from = b; x = b + 0.01f;
                }
                Wall(from, z - 0.06f, Flat.Wide, z + 0.06f, 0f, Flat.Ceiling);
            }
            foreach (var w in flat.Walls) if (!(w.Z1 - w.Z0 < 0.2f && (w.Z0 < 0f || w.Z1 > Flat.Deep))) Wall(w.X0, w.Z0, w.X1, w.Z1, 0f, Flat.Ceiling);
            foreach (var o in flat.Openings)
            {
                if (o.Window)
                {
                    float z = o.Mid.y + o.Normal.y * 0.045f, a = o.Mid.x - o.Width / 2f, b = o.Mid.x + o.Width / 2f;
                    m.Of(Stuff.Plain).Put(o.Mid.x, o.Low - 0.05f, z + o.Normal.y * 0.05f, o.Width + 0.2f, 0.05f, 0.2f, White, 0.012f).Put(o.Mid.x, o.High, z, o.Width + 0.14f, 0.07f, 0.07f, White, 0.01f)
                        .Put(a - 0.035f, o.Low, z, 0.07f, o.High - o.Low, 0.07f, White, 0.01f).Put(b + 0.035f, o.Low, z, 0.07f, o.High - o.Low, 0.07f, White, 0.01f);
                    // The middle pane of the big window stays fixed between two posts
                    if (o.Width > 2f) m.Put(2.65f, o.Low, z, 0.05f, o.High - o.Low, 0.05f, White, 0.008f).Put(3.95f, o.Low, z, 0.05f, o.High - o.Low, 0.05f, White, 0.008f);
                    // The curtain rail
                    m.Of(Stuff.Wood).Put(o.Mid.x, o.High + 0.16f, o.Mid.y + o.Normal.y * 0.14f, o.Width + 0.5f, 0.03f, 0.03f, Walnut, 0.012f);
                    continue;
                }
                float top = o.High, half = o.Width / 2f;
                if (o.AlongX)
                {
                    Wall(o.Mid.x - half, o.Mid.y - 0.06f, o.Mid.x + half, o.Mid.y + 0.06f, top, Flat.Ceiling);
                    m.Of(Stuff.Plain); foreach (int s in new[] { -1, 1 }) m.Put(o.Mid.x + s * (half + 0.02f), 0f, o.Mid.y, 0.07f, top, 0.15f, White, 0.01f); m.Put(o.Mid.x, top, o.Mid.y, o.Width + 0.11f, 0.07f, 0.15f, White, 0.01f);
                }
                else
                {
                    Wall(o.Mid.x - 0.06f, o.Mid.y - half, o.Mid.x + 0.06f, o.Mid.y + half, top, Flat.Ceiling);
                    m.Of(Stuff.Plain); foreach (int s in new[] { -1, 1 }) m.Put(o.Mid.x, 0f, o.Mid.y + s * (half + 0.02f), 0.15f, top, 0.07f, White, 0.01f); m.Put(o.Mid.x, top, o.Mid.y, 0.15f, 0.07f, o.Width + 0.11f, White, 0.01f);
                }
            }
            return m.Mesh("Shell");
        }

        /// <summary> A door leaf that turns about its left edge </summary>
        public static Mesh Door(Color paint)
        {
            var m = new Shapes();
            m.Put(0.43f, 0.01f, 0f, 0.86f, 2.02f, 0.05f, paint, 0.012f);
            foreach (int s in new[] { -1, 1 }) { m.Of(Stuff.Plain).Put(0.43f, 0.2f, s * 0.026f, 0.6f, 0.7f, 0.012f, Color.Lerp(paint, Color.black, 0.08f), 0.005f).Put(0.43f, 1.08f, s * 0.026f, 0.6f, 0.74f, 0.012f, Color.Lerp(paint, Color.black, 0.08f), 0.005f); m.Of(Stuff.Metal).At(0.75f, 1.02f, s * 0.06f).Ball(0.035f, 0.035f, 0.035f, Rgb(0xD9B25A), 12); }
            return m.Mesh("Door");
        }

        /// <summary> A sash: frame and bars round a pane, hinged on its left edge </summary>
        public static Mesh Sash(float wide, float high)
        {
            var m = new Shapes();
            m.Put(0.025f, 0f, 0f, 0.05f, high, 0.04f, White, 0.008f).Put(wide - 0.025f, 0f, 0f, 0.05f, high, 0.04f, White, 0.008f).Put(wide / 2f, 0f, 0f, wide, 0.05f, 0.04f, White, 0.008f).Put(wide / 2f, high - 0.05f, 0f, wide, 0.05f, 0.04f, White, 0.008f).Put(wide / 2f, high * 0.68f, 0f, wide, 0.025f, 0.025f, White, 0.006f);
            m.Of(Stuff.Metal).Put(wide - 0.07f, high * 0.45f, 0.03f, 0.025f, 0.12f, 0.025f, Steel, 0.008f);
            return m.Mesh("Sash");
        }

        public static Mesh Curtain(Color c)
        {
            var m = new Shapes().Of(Stuff.Cloth);
            for (int i = 0; i < 6; i++) m.Put(i * 0.075f, 0f, (i % 2) * 0.035f, 0.1f, 1f, 0.05f, Color.Lerp(c, Color.black, (i % 2) * 0.08f), 0.024f);
            return m.Mesh("Curtain");
        }

        public static Mesh Furniture()
        {
            var m = new Shapes(); var r = new System.Random(4); float N() => (float)r.NextDouble();
            void Legs(float x0, float z0, float x1, float z1, float h, Color c, float t = 0.06f) { m.Of(Stuff.Wood); foreach (float x in new[] { x0, x1 }) foreach (float z in new[] { z0, z1 }) m.Put(x, 0f, z, t, h, t, c, t * 0.3f); }
            void Box(float x0, float z0, float x1, float z1, float y, float h, Color c, float round = 0.03f) => m.Put((x0 + x1) / 2f, y, (z0 + z1) / 2f, x1 - x0, h, z1 - z0, c, round);
            void Rug(float x, float z, float w, float d, Color a, Color b) { m.Of(Stuff.Rug).Put(x, 0f, z, w, 0.012f, d, a, 0.005f).Put(x, 0.004f, z, w - 0.2f, 0.012f, d - 0.2f, b, 0.005f).Put(x, 0.008f, z, w - 0.5f, 0.012f, d - 0.5f, Color.Lerp(a, White, 0.3f), 0.005f); }
            void Books(float x, float y, float z, float length, bool alongZ)
            {
                m.Of(Stuff.Plain); Color[] c = { Red, Teal, Yellow, Blue, Green, Plum };
                for (float u = 0f; u < length - 0.06f;) { float t = 0.035f + 0.04f * N(), h = 0.2f + 0.1f * N(); if (r.Next(7) == 0) { u += 0.09f; continue; } m.Put(x + (alongZ ? 0f : u + t / 2f), y, z + (alongZ ? u + t / 2f : 0f), alongZ ? 0.2f : t * 0.92f, h, alongZ ? t * 0.92f : 0.2f, Color.Lerp(c[r.Next(6)], White, 0.25f * N()), 0.006f); u += t; }
            }
            void Picture(float x, float y, float z, float turn, float w, float h, Color sky)
            {
                var q = Quaternion.Euler(0f, turn, 0f);
                void Part(Vector3 o, Vector3 s, Color c) { var p = new Vector3(x, y, z) + q * o; var size = Mathf.Abs(q.eulerAngles.y - 90f) < 1f || Mathf.Abs(q.eulerAngles.y - 270f) < 1f ? new Vector3(s.z, s.y, s.x) : s; m.At(p.x, p.y, p.z).Box(size.x, size.y, size.z, c, 0.004f); }
                m.Of(Stuff.Wood); Part(Vector3.zero, new Vector3(w + 0.07f, h + 0.07f, 0.025f), Walnut); m.Of(Stuff.Plain);
                Part(new Vector3(0f, 0f, 0.015f), new Vector3(w, h, 0.01f), sky); Part(new Vector3(0f, -h * 0.3f, 0.022f), new Vector3(w, h * 0.4f, 0.008f), Green); Part(new Vector3(w * 0.22f, h * 0.2f, 0.022f), new Vector3(h * 0.22f, h * 0.22f, 0.008f), Yellow); Part(new Vector3(-w * 0.15f, -h * 0.05f, 0.028f), new Vector3(w * 0.26f, h * 0.3f, 0.008f), Red);
            }

            // Living room: sofa, bench under the window, low table, bookshelf
            Rug(2.9f, 2.6f, 2.8f, 2.2f, Rgb(0x8E3F3A), Rgb(0xD8A25A));
            m.Of(Stuff.Cloth); Box(.1f, 1.2f, 1f, 3.4f, .08f, .34f, Teal, .08f); Box(.1f, 1.2f, .36f, 3.4f, .1f, .7f, Teal, .12f); Box(.1f, 1.2f, 1f, 1.42f, .1f, .52f, Teal, .09f); Box(.1f, 3.18f, 1f, 3.4f, .1f, .52f, Teal, .09f);
            Box(.3f, 1.44f, 1.02f, 2.29f, .4f, .14f, Color.Lerp(Teal, White, .1f), .065f); Box(.3f, 2.31f, 1.02f, 3.16f, .4f, .14f, Color.Lerp(Teal, White, .1f), .065f);
            m.At(.45f, .68f, 1.65f, 0f, 0f, -18f).Box(.14f, .34f, .36f, Yellow, .065f); m.At(.45f, .68f, 2.9f, 0f, 0f, -18f).Box(.14f, .34f, .36f, Rgb(0xE9DCC5), .065f);
            Legs(.16f, 1.28f, .94f, 3.32f, .1f, Walnut);
            m.Of(Stuff.Wood); Box(2f, .06f, 4.6f, .5f, .36f, .06f, Oak); Legs(2.06f, .12f, 4.54f, .44f, .36f, Walnut); m.Of(Stuff.Cloth); Box(2.05f, .08f, 2.75f, .47f, .42f, .07f, Red, .03f); Box(3.85f, .08f, 4.55f, .47f, .42f, .07f, Yellow, .03f);
            m.Of(Stuff.Wood); Box(2.85f, 2.35f, 3.95f, 3.19f, .37f, .05f, Oak, .018f); Legs(2.92f, 2.42f, 3.88f, 3.12f, .37f, Walnut); Box(2.95f, 2.45f, 3.85f, 3.09f, .14f, .025f, Walnut, .008f);
            Box(6.0f, .2f, 6.34f, .24f, 0f, 1.9f, Walnut, .008f); Box(6.0f, 1.56f, 6.34f, 1.6f, 0f, 1.9f, Walnut, .008f); Box(6.3f, .2f, 6.34f, 1.6f, 0f, 1.9f, Walnut, .008f);
            for (int i = 0; i < 6; i++) { m.Of(Stuff.Wood); Box(6.0f, .2f, 6.34f, 1.6f, i * .37f + .02f, .035f, Walnut, .008f); if (i < 5) Books(6.17f, i * .37f + .055f, .26f, 1.28f, true); }
            Picture(.075f, 1.65f, 2.3f, 90f, .8f, .5f, Rgb(0x9CCBE0)); Picture(5.95f - 5.89f, 1.55f, 3.85f, 90f, .3f, .4f, Rgb(0xF2C98A));
            m.Of(Stuff.Plain).At(5.95f, 0f, 3.9f).Turn(Rgb(0xC9744C), new[] { .12f, 0f, .18f, .28f, .2f, .28f, .2f, .33f, 0f, .31f }, 18);
            for (int i = 0; i < 12; i++) { float a = i * 2.4f, up = .42f + .5f * N(), o = .06f + .13f * N(); var tip = new Vector3(5.95f + Mathf.Cos(a) * o, up, 3.9f + Mathf.Sin(a) * o); m.Stick(new Vector3(5.95f, .3f, 3.9f), tip, .008f, Rgb(0x55803D), 5); m.At(tip.x, tip.y, tip.z, 0f, -a * Mathf.Rad2Deg, -35f + 30f * N()).Ball(.13f, .016f, .07f, Color.Lerp(Rgb(0x3F8A48), Rgb(0x8DBB4C), N()), 10); }

            // Kitchen: counter, fridge, table with stools
            m.Of(Stuff.Plain); Box(7.2f, .06f, 10.94f, .62f, 0f, .08f, Dark); Box(7.2f, .06f, 10.94f, .63f, .08f, .76f, Rgb(0xE9E4D6), .015f); m.Of(Stuff.Wood); Box(7.18f, .06f, 10.94f, .68f, .84f, .06f, Oak, .015f);
            m.Of(Stuff.Plain); for (int i = 0; i < 6; i++) { float x = 7.24f + i * .615f; Box(x, .63f, x + .59f, .65f, .12f, .68f, Rgb(0x8FB5A0), .008f); Box(x + .24f, .65f, x + .36f, .67f, .72f, .022f, Steel, .008f); }
            Box(9.9f, .12f, 10.5f, .55f, .9f, .015f, Dark, .006f); foreach (float x in new[] { 10.05f, 10.35f }) m.At(x, .915f, .33f).Turn(Rgb(0x6A6F77), new[] { .1f, 0f, .1f, .012f, .05f, .012f });
            m.At(10.05f, .925f, .33f).Turn(Red, new[] { .09f, 0f, .11f, .1f, .115f, .11f, 0f, .14f }, 18);
            m.At(7.6f, .9f, .32f).Turn(Rgb(0xE4D9BE), new[] { .06f, 0f, .08f, .15f, .05f, .19f, 0f, .19f }); m.At(9.55f, .9f, .3f).Turn(Blue, new[] { .05f, 0f, .06f, .12f, 0f, .12f });
            m.Put(10.62f, .03f, 1.03f, .64f, 1.75f, .65f, Rgb(0xDCE6E6), .06f).Put(10.29f, .06f, 1.03f, .06f, 1.05f, .63f, White, .025f).Put(10.29f, 1.14f, 1.03f, .06f, .62f, .63f, White, .025f);
            m.Of(Stuff.Metal).Put(10.24f, .72f, 1.27f, .035f, .32f, .035f, Steel).Put(10.24f, 1.2f, 1.27f, .035f, .25f, .035f, Steel);
            m.Of(Stuff.Plain).Put(10.255f, 1.4f, .9f, .012f, .17f, .15f, Yellow, .004f).Put(10.255f, 1.3f, 1.1f, .012f, .12f, .11f, Blue, .004f).Put(10.255f, .85f, .88f, .012f, .14f, .17f, White, .004f);
            m.Of(Stuff.Wood); Box(8f, 2f, 9.4f, 2.8f, .69f, .05f, Oak, .018f); Legs(8.08f, 2.08f, 9.32f, 2.72f, .69f, Walnut, .07f);
            foreach (var (x, z) in new[] { (8.35f, 1.78f), (9.1f, 1.78f), (9.6f, 2.4f) }) m.At(x, 0f, z).Turn(Oak, new[] { .13f, 0f, .03f, .04f, .03f, .42f, .15f, .43f, .15f, .48f, 0f, .48f });
            m.Of(Stuff.Plain).At(9.2f, .74f, 2.2f).Turn(White, new[] { .06f, 0f, .14f, .07f, .125f, .07f, .05f, .02f }, 18); for (int i = 0; i < 4; i++) m.At(9.2f + Mathf.Cos(i * 1.7f) * .05f, .82f, 2.2f + Mathf.Sin(i * 1.7f) * .05f).Ball(.04f, .038f, .04f, i % 2 == 0 ? Red : Yellow, 10);
            Picture(10.93f, 1.6f, 2.7f, 270f, .4f, .5f, Rgb(0xF4E4C1));
            // A shelf of jars and a clock
            m.Of(Stuff.Wood); Box(7.3f, .06f, 8f, .24f, 1.5f, .03f, Walnut, .008f); m.Of(Stuff.Plain); for (int i = 0; i < 4; i++) m.At(7.4f + i * .17f, 1.53f, .15f).Turn(i % 2 == 0 ? Rgb(0xD9CBA8) : Rgb(0xB5654A), new[] { .05f, 0f, .055f, .12f, .035f, .14f, .035f, .16f, 0f, .16f });

            // Hall: coats, shelf, rug
            Rug(6f, 5f, 7f, .7f, Rgb(0x45607A), Rgb(0x8AA0AE));
            m.Of(Stuff.Wood); Box(.07f, 4.55f, .12f, 5.45f, 1.6f, .12f, Walnut, .012f); Box(.1f, 4.6f, .55f, 5.4f, 0f, .06f, Walnut, .012f);
            m.Of(Stuff.Cloth); int k = 0; foreach (var c in new[] { Yellow, Navy, Red, Green }) { float z = 4.73f + k++ * .18f; m.At(.27f, 1.18f, z).Box(.24f, .85f, .2f, c, .09f); m.At(.3f, 1.62f, z).Box(.2f, .14f, .14f, Color.Lerp(c, Color.black, .15f), .06f); }
            m.Of(Stuff.Gloss); foreach (var (z, c) in new[] { (4.8f, Yellow), (5.0f, Yellow), (5.18f, Red), (5.33f, Red) }) { m.Put(.33f, .06f, z, .13f, .26f, .13f, c, .05f); m.Put(.4f, .06f, z, .24f, .1f, .13f, c, .045f); }
            m.Of(Stuff.Wood); Box(2.3f, 4.46f, 2.9f, 4.64f, 1.0f, .035f, Walnut, .008f); m.Of(Stuff.Metal); Box(2.4f, 4.46f, 2.43f, 4.6f, .9f, .1f, Dark, .006f); Box(2.77f, 4.46f, 2.8f, 4.6f, .9f, .1f, Dark, .006f);
            Picture(7.0f - 2.4f, 1.55f, 4.47f, 0f, .35f, .45f, Rgb(0xC9E0EA)); Picture(8.6f, 1.55f, 5.53f, 180f, .5f, .35f, Rgb(0xF2D7B0));

            // Children's room: bunk, wardrobe, toy chest, toys
            Rug(2.5f, 6.9f, 1.9f, 1.6f, Rgb(0x5C8D6A), Rgb(0xE9C46A));
            m.Of(Stuff.Wood); foreach (float x in new[] { .14f, 1.06f }) foreach (float z in new[] { 6.74f, 8.86f }) m.Put(x, 0f, z, .08f, 1.7f, .08f, Oak, .025f);
            foreach (float y in new[] { .28f, 1.2f }) { m.Of(Stuff.Wood); Box(.1f, 6.7f, 1.1f, 8.9f, y, .1f, Oak); m.Of(Stuff.Cloth); Box(.14f, 6.74f, 1.06f, 8.86f, y + .08f, .14f, White, .06f); Box(.13f, 6.73f, 1.07f, 8.2f, y + .11f, .15f, y < 1f ? Blue : Red, .065f); m.At(.6f, y + .27f, 8.55f, -8f).Box(.6f, .12f, .32f, White, .055f); }
            m.Of(Stuff.Wood); for (int i = 0; i < 4; i++) m.Put(1.12f, .35f + i * .26f, 6.95f, .03f, .035f, .4f, Oak, .01f); m.Put(1.12f, 0f, 6.75f, .035f, 1.35f, .035f, Oak, .01f).Put(1.12f, 0f, 7.15f, .035f, 1.35f, .035f, Oak, .01f); Box(1.06f, 7.4f, 1.1f, 8.86f, 1.55f, .08f, Oak, .012f);
            m.Of(Stuff.Wood); Box(3.75f, 7.6f, 4.34f, 8.9f, .04f, 1.96f, Rgb(0x6F93B0), .025f); m.Of(Stuff.Plain); Box(3.73f, 7.64f, 3.76f, 8.24f, .12f, 1.8f, Rgb(0x9DBBD0), .008f); Box(3.73f, 8.26f, 3.76f, 8.86f, .12f, 1.8f, Rgb(0x9DBBD0), .008f); m.Of(Stuff.Metal); Box(3.7f, 8.16f, 3.73f, 8.19f, .95f, .2f, Steel, .008f); Box(3.7f, 8.31f, 3.73f, 8.34f, .95f, .2f, Steel, .008f);
            m.Of(Stuff.Wood); Box(2f, 8.5f, 3f, 8.9f, 0f, .4f, Red, .04f); Box(1.98f, 8.48f, 3.02f, 8.92f, .4f, .05f, Yellow, .018f);
            m.Of(Stuff.Gloss).At(3.2f, .11f, 6.2f).Ball(.11f, .11f, .11f, Red, 18).At(1.6f, .08f, 8.3f).Ball(.08f, .08f, .08f, Blue, 14);
            m.Of(Stuff.Wood); for (int i = 0; i < 6; i++) m.At(1.45f + .28f * N(), .04f, 6.0f + .4f * N(), 0f, 90f * N()).Box(.08f, .08f, .08f, i % 3 == 0 ? Red : i % 3 == 1 ? Blue : Yellow, .008f);
            Picture(.075f, 1.9f, 6.2f, 90f, .5f, .38f, Rgb(0xBFE0F0)); Picture(4.33f, 1.55f, 6.6f, 270f, .45f, .55f, Rgb(0xF6E3A1));

            // Parents: bed, wardrobe, bedside
            Rug(6.2f, 6.6f, 1.6f, .9f, Rgb(0x6D4C6B), Rgb(0xC9A7BC));
            m.Of(Stuff.Wood); Box(5.4f, 7f, 7f, 8.94f, .08f, .22f, Walnut, .04f); Box(5.4f, 8.86f, 7f, 8.94f, 0f, .95f, Walnut, .03f);
            m.Of(Stuff.Cloth); Box(5.45f, 7.04f, 6.95f, 8.85f, .28f, .18f, White, .07f); Box(5.42f, 7.02f, 6.98f, 8.2f, .32f, .2f, Plum, .09f); m.At(5.85f, .53f, 8.6f, -10f).Box(.6f, .15f, .36f, White, .07f); m.At(6.55f, .53f, 8.6f, -10f).Box(.6f, .15f, .36f, White, .07f);
            m.Of(Stuff.Wood); Box(7.6f, 5.8f, 8.14f, 7f, .04f, 2.06f, Walnut, .025f); m.Of(Stuff.Plain); Box(7.57f, 5.84f, 7.61f, 6.39f, .12f, 1.9f, Oak, .008f); Box(7.57f, 6.41f, 7.61f, 6.96f, .12f, 1.9f, Oak, .008f); m.Of(Stuff.Metal); Box(7.54f, 6.31f, 7.57f, 6.34f, 1f, .2f, Steel, .008f); Box(7.54f, 6.46f, 7.57f, 6.49f, 1f, .2f, Steel, .008f);
            m.Of(Stuff.Wood); Box(7.1f, 8.5f, 7.5f, 8.9f, 0f, .55f, Oak, .03f);
            Picture(4.47f, 1.7f, 7.3f, 90f, .6f, .42f, Rgb(0xE6C9D8));

            // Bathroom: tub, basin, basket, mirror, mat
            m.Of(Stuff.Gloss); Box(10.2f, 6.2f, 10.36f, 8f, 0f, .55f, White, .07f); Box(10.8f, 6.2f, 10.94f, 8f, 0f, .55f, White, .06f); Box(10.2f, 6.2f, 10.94f, 6.36f, 0f, .55f, White, .06f); Box(10.2f, 7.84f, 10.94f, 8f, 0f, .55f, White, .06f); Box(10.3f, 6.3f, 10.84f, 7.9f, 0f, .14f, White);
            m.Of(Stuff.Metal).Put(10.85f, .55f, 7.1f, .05f, .18f, .05f, Steel).Put(10.76f, .7f, 7.1f, .18f, .035f, .04f, Steel);
            m.Of(Stuff.Gloss).At(9.2f, 0f, 8.72f).Turn(White, new[] { .09f, 0f, .06f, .2f, .07f, .7f }, 16); Box(8.9f, 8.5f, 9.5f, 8.9f, .7f, .15f, White, .06f); m.Of(Stuff.Metal).Put(9.2f, .85f, 8.82f, .045f, .14f, .045f, Steel).Put(9.2f, .97f, 8.75f, .04f, .03f, .16f, Steel);
            m.Put(8.78f, 1.25f, 8.92f, .42f, .6f, .03f, Rgb(0xD8E8EE), .012f);
            m.Of(Stuff.Cloth).At(8.5f, 0f, 7.4f).Turn(Rgb(0xC49A6C), new[] { .17f, 0f, .2f, .55f, .21f, .55f, .21f, .6f, 0f, .58f }, 18); m.Put(9.75f, 0f, 7.1f, .5f, .02f, .8f, Teal, .008f);
            m.Of(Stuff.Cloth).Put(8.3f, 1.0f, 6.4f, .06f, .55f, .4f, Yellow, .025f); m.Of(Stuff.Metal).Put(8.29f, 1.55f, 6.4f, .035f, .035f, .5f, Steel, .012f);

            // Lamps hanging in each room
            foreach (var p in Lamps) { m.Of(Stuff.Metal).Stick(new Vector3(p.x, Flat.Ceiling, p.y), new Vector3(p.x, 2.5f, p.y), .006f, Dark, 6); m.Of(Stuff.Lamp).At(p.x, 2.3f, p.y).Turn(Rgb(0xFFE3B0), new[] { .24f, 0f, .2f, .12f, .05f, .2f, 0f, .2f }, 24); }
            return m.Mesh("Furniture");
        }

        /// <summary> A lamp in the middle of each room, in the order of <see cref="Room"/> </summary>
        public static readonly Vector2[] Lamps = { new Vector2(3.2f, 2.2f), new Vector2(8.7f, 2.2f), new Vector2(6.4f, 5f), new Vector2(2.2f, 7.3f), new Vector2(6.3f, 7.1f), new Vector2(9.5f, 7.3f) };

        public static Mesh Card()
        {
            var m = new Shapes(); m.Put(0f, -0.09f, 0f, 0.22f, 0.18f, 0.008f, White, 0.003f); return m.Mesh("Card");
        }

        // ───────────────────────────── Things of the games ─────────────────────────────

        public static Mesh Glass()
        {
            var m = new Shapes().Of(Stuff.Glass);
            m.Turn(Rgb(0xCDEBF2), new[] { 0f, 0f, 0.05f, 0f, 0.052f, 0.012f, 0.062f, 0.2f }, 24);
            m.Of(Stuff.Gloss).At(0f, 0f).Turn(Rgb(0xE8F6FA), new[] { 0.063f, 0.199f, 0.065f, 0.204f, 0.059f, 0.201f }, 24);
            m.At(0f, 0f).Turn(Rgb(0xBFDDE6), new[] { 0f, 0.001f, 0.05f, 0.001f, 0.052f, 0.012f }, 24);
            return m.Mesh("Glass");
        }

        /// <summary> A column of water one metre high, to be scaled </summary>
        public static Mesh Water() { var m = new Shapes().Of(Stuff.Gloss); m.Turn(Rgb(0x4FA9D9), new[] { 0.048f, 0f, 0.056f, 1f, 0f, 1f }, 24); return m.Mesh("Water"); }

        public static Mesh Piece(Piece p)
        {
            var m = new Shapes(); float h = p.High;
            switch (p.Name)
            {
                case "dictionary": m.Put(0f, 0f, 0f, .26f, h * .2f, .19f, Red, .008f).Put(0f, h * .8f, 0f, .26f, h * .2f, .19f, Red, .008f).Put(-.122f, 0f, 0f, .016f, h, .19f, Red, .007f).Put(.004f, h * .18f, 0f, .244f, h * .64f, .178f, Cream, .004f).Put(0f, h - .002f, 0f, .14f, .004f, .05f, Yellow, .001f); break;
                case "biscuit tin": m.Of(Stuff.Metal).Put(0f, 0f, 0f, .20f, h * .78f, .20f, Blue, .02f).Put(0f, h * .76f, 0f, .202f, h * .24f, .202f, Rgb(0xD9C48A), .012f); m.Of(Stuff.Plain).Put(0f, h * .2f, 0f, .202f, h * .28f, .12f, Cream, .004f); break;
                case "shoe box": m.Put(0f, 0f, 0f, .30f, h * .8f, .18f, Rgb(0xC9A273), .008f).Put(0f, h * .76f, 0f, .30f, h * .24f, .18f, Rgb(0x4F6D8C), .008f); m.Of(Stuff.Gloss); for (int i = 0; i < 4; i++) m.At(.06f + .025f * i, h + .004f, -.03f + .02f * (i % 3)).Ball(.014f, .014f, .014f, i % 2 == 0 ? Green : Red, 10); break;
                case "flour jar": m.Of(Stuff.Gloss).At(0f, 0f).Turn(Rgb(0xECE6D8), new[] { 0f, 0f, .059f, 0f, .059f, h * .82f, .045f, h * .9f }, 8).At(0f, 0f).Turn(Walnut, new[] { .05f, h * .89f, .05f, h, 0f, h }, 8); break;
                case "toy drum": m.At(0f, 0f).Turn(Red, new[] { 0f, 0f, .119f, 0f, .119f, h }, 8); m.At(0f, 0f).Turn(Yellow, new[] { .121f, .0f, .121f, .018f }, 8).At(0f, 0f).Turn(Yellow, new[] { .121f, h - .018f, .121f, h, 0f, h }, 8).At(0f, 0f).Turn(Cream, new[] { .1f, h + .001f, 0f, h + .001f }, 8); break;
                case "cereal box": m.Put(0f, 0f, 0f, .07f, h, .19f, Yellow, .006f).Put(0f, h * .55f, 0f, .074f, h * .3f, .15f, Red, .002f); m.Of(Stuff.Gloss).At(.038f, h * .28f, 0f).Ball(.006f, .04f, .05f, White, 12); break;
                default: m.Of(Stuff.Metal).Put(0f, 0f, 0f, .2f, h * .35f, .2f, Dark, .012f); m.At(0f, 0f).Turn(Dark, new[] { .11f, h * .25f, .12f, h, .108f, h, .1f, h * .4f, 0f, h * .4f }, 24); m.Put(.2f, h * .55f, 0f, .17f, .022f, .035f, Walnut, .01f); break;
            }
            return m.Mesh(p.Name);
        }

        public static Mesh Penguin()
        {
            var m = new Shapes().Of(Stuff.Gloss);
            m.At(0f, .06f).Ball(.04f, .055f, .037f, Rgb(0x2B3040)).At(0f, .055f, .012f).Ball(.03f, .045f, .03f, White).At(0f, .128f).Ball(.031f, .03f, .03f, Rgb(0x2B3040));
            foreach (int s in new[] { -1, 1 }) m.At(s * .011f, .133f, .025f).Ball(.008f, .009f, .006f, White, 10).At(s * .011f, .133f, .031f).Ball(.0042f, .0048f, .003f, Color.black, 8).At(s * .04f, .065f, 0f, 0f, 0f, s * 20f).Ball(.009f, .035f, .018f, Rgb(0x2B3040), 10).At(s * .018f, .005f, .018f).Ball(.018f, .006f, .022f, Rgb(0xF2A33A), 10);
            m.At(0f, .122f, .034f).Ball(.009f, .006f, .012f, Rgb(0xF2A33A), 10);
            m.At(0f, .1f).Turn(Red, new[] { .03f, 0f, .03f, .012f }, 16);
            return m.Mesh("Penguin");
        }

        public static Mesh Candle()
        {
            var m = new Shapes().Of(Stuff.Metal).Turn(Steel, new[] { 0f, 0f, .04f, 0f, .045f, .025f, .04f, .025f, .036f, .008f, 0f, .008f }, 18);
            m.Of(Stuff.Plain).At(0f, 0f).Turn(Cream, new[] { .034f, .008f, .034f, .032f, 0f, .03f }, 16).At(0f, .03f).Turn(Dark, new[] { .002f, 0f, .002f, .012f }, 6);
            return m.Mesh("Candle");
        }

        public static Mesh Flame()
        {
            var m = new Shapes().Of(Stuff.Lamp).Turn(Rgb(0xFF9A30), new[] { 0f, 0f, .014f, .008f, .016f, .022f, .009f, .045f, 0f, .07f }, 12, true);
            m.At(0f, .004f, -.004f).Turn(Rgb(0xFFF0B0), new[] { 0f, 0f, .009f, .008f, .008f, .022f, 0f, .038f }, 10, true);
            return m.Mesh("Flame");
        }

        /// <summary> Your own hand with its sleeve, pointing along +z, the finger tip at the origin </summary>
        public static Mesh Hand()
        {
            var m = new Shapes().Of(Stuff.Skin); Color skin = Rgb(0xE6B493);
            m.Stick(new Vector3(0f, 0f, -.012f), new Vector3(.004f, -.008f, -.09f), .012f, skin, 10).At(0f, 0f, -.012f).Ball(.012f, .012f, .012f, skin, 10);
            m.At(.012f, -.02f, -.12f).Box(.07f, .045f, .08f, skin, .022f);
            for (int i = 0; i < 3; i++) m.At(.024f + i * .006f, -.022f - i * .012f, -.085f).Box(.045f, .017f, .035f, skin, .008f);
            m.Stick(new Vector3(-.02f, -.02f, -.13f), new Vector3(-.03f, -.012f, -.075f), .011f, skin, 8).At(-.03f, -.012f, -.075f).Ball(.011f, .011f, .011f, skin, 8);
            m.Of(Stuff.Cloth).Stick(new Vector3(.015f, -.025f, -.15f), new Vector3(.07f, -.11f, -.36f), .036f, Rgb(0x5B6F8F), 14);
            m.Stick(new Vector3(.012f, -.022f, -.145f), new Vector3(.024f, -.04f, -.19f), .04f, Rgb(0x46597A), 14);
            return m.Mesh("Hand");
        }

        public static Mesh Ball() { var m = new Shapes(); m.Ball(1f, 1f, 1f, Color.white, 16); return m.Mesh("Ball"); }

        public static Mesh Horse()
        {
            var m = new Shapes(); var c = Rgb(0xD1495B);
            void L(float x0, float y0, float x1, float y1) => m.Stick(new Vector3(x0, y0, 0f), new Vector3(x1, y1, 0f), .012f, c, 6);
            L(-.3f, 0f, .2f, .02f); L(.2f, .02f, .24f, -.12f); L(-.3f, 0f, -.3f, -.14f); L(-.3f, -.14f, .24f, -.12f); L(-.26f, -.14f, -.3f, -.4f); L(-.14f, -.14f, -.1f, -.4f); L(.1f, -.13f, .07f, -.39f); L(.2f, -.12f, .26f, -.4f);
            L(.2f, .02f, .3f, .25f); L(.3f, .25f, .46f, .17f); L(.46f, .17f, .42f, .1f); L(.42f, .1f, .3f, .13f); L(.3f, .13f, .24f, -.02f); L(.3f, .25f, .29f, .33f); L(-.3f, 0f, -.45f, -.16f); L(.24f, .2f, .16f, .14f); L(.2f, .12f, .13f, .07f);
            m.At(.36f, .2f).Ball(.015f, .015f, .012f, c, 8);
            return m.Mesh("Horse");
        }
    }
}
