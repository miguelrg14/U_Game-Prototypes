// Miguel Rodríguez Gallego
using System;
using UnityEngine;

namespace Prototypes.HomeMade
{
    /// <summary> Furniture and people out of rounded boxes. The front of a thing looks to -z, and white cloth takes the colour of each one </summary>
    public static class Models
    {
        public static readonly Color[] Fabrics = { Rgb(0x3F7A9C), Rgb(0xC9603F), Rgb(0x6A9560), Rgb(0xE0AC3F), Rgb(0x8A6799), Rgb(0x59636F), Rgb(0xD98C95), Rgb(0xE8DEC8) };
        public static readonly float[] Heights = { 0.6f, 0.6f, 0.8f, 0.8f, 0.85f, 0.75f, 1.8f, 0.95f, 0.95f, 0.9f, 0.8f, 2f, 0.6f, 1.15f, 1.9f, 1.15f, 1.15f, 1.6f, 1.1f, 0.05f, 2f, 0.1f, 1.3f, 1.2f, 0.7f };
        static readonly Color White = Rgb(0xF4F2EC), Steel = Rgb(0xBFC5CB), Dark = Rgb(0x2A2D33), Oak = Rgb(0xC08B55), Walnut = Rgb(0x8A5B38), Shade = Rgb(0xFFE9C4), Cloth = Color.white;
        static Color Rgb(int hex) => Shapes.Rgb(hex);

        public static Mesh Make(Good good)
        {
            var m = new Shapes(); var r = new System.Random((int)good * 7 + 3); float N() => (float)r.NextDouble();
            void Legs(float w, float d, float h, Color c, float thick = 0.06f) { m.Of(Stuff.Wood); foreach (int i in new[] { -1, 1 }) foreach (int j in new[] { -1, 1 }) m.Put(i * w, 0f, j * d, thick, h, thick, c); }
            switch (good)
            {
                case Good.Bed: case Good.WideBed:
                {
                    int two = good == Good.WideBed ? 2 : 1; float w = two - 0.1f;
                    m.Of(Stuff.Wood).Put(0f, 0.08f, 0f, w, 0.24f, 1.92f, Oak, 0.04f).Put(0f, 0f, 0.93f, w, two == 2 ? 1.05f : 0.9f, 0.09f, Oak, 0.04f).Put(0f, 0f, -0.93f, w, 0.45f, 0.07f, Oak, 0.03f);
                    m.Of(Stuff.Plain).Put(0f, 0.3f, 0f, w - 0.06f, 0.2f, 1.76f, White, 0.07f); m.Of(Stuff.Cloth).Put(0f, 0.32f, -0.24f, w - 0.01f, 0.25f, 1.3f, Cloth, 0.09f); m.Of(Stuff.Plain).Put(0f, 0.51f, 0.33f, w - 0.02f, 0.08f, 0.22f, White, 0.035f);
                    for (int i = 0; i < two; i++) m.At((i - (two - 1) * 0.5f) * 0.92f, 0.56f, 0.64f, -14f).Box(0.68f, 0.17f, 0.4f, White, 0.08f); break;
                }
                case Good.Sofa: case Good.Armchair:
                {
                    int two = good == Good.Sofa ? 2 : 1; float w = two - 0.08f; Legs(w / 2f - 0.1f, 0.32f, 0.12f, Walnut); m.Of(Stuff.Cloth).Put(0f, 0.1f, 0f, w, 0.24f, 0.84f, Cloth, 0.06f).Put(0f, 0.12f, 0.33f, w, 0.72f, 0.24f, Cloth, 0.1f);
                    foreach (int i in new[] { -1, 1 }) m.Put(i * (w / 2f - 0.08f), 0.12f, -0.03f, 0.17f, 0.5f, 0.8f, Cloth, 0.075f);
                    for (int i = 0; i < two; i++) { float x = (i - (two - 1) * 0.5f) * 0.79f; m.Put(x, 0.31f, -0.09f, two == 2 ? 0.77f : 0.6f, 0.16f, 0.62f, Color.Lerp(Cloth, Dark, 0.07f), 0.06f); }
                    m.Of(Stuff.Plain).At(-w / 2f + 0.33f, 0.62f, 0.12f, 18f, 0f, 12f).Box(0.36f, 0.34f, 0.13f, White, 0.06f); break;
                }
                case Good.Chair: Legs(0.17f, 0.17f, 0.44f, Oak, 0.05f); m.Put(0f, 0.42f, 0f, 0.44f, 0.05f, 0.44f, Oak).Put(0f, 0.46f, 0.19f, 0.42f, 0.12f, 0.04f, Oak).Put(0f, 0.68f, 0.19f, 0.44f, 0.2f, 0.045f, Oak).Put(-0.18f, 0.44f, 0.19f, 0.045f, 0.42f, 0.045f, Oak).Put(0.18f, 0.44f, 0.19f, 0.045f, 0.42f, 0.045f, Oak); m.Of(Stuff.Cloth).Put(0f, 0.465f, -0.01f, 0.38f, 0.05f, 0.37f, Cloth, 0.022f); break;
                case Good.Table:
                    Legs(0.82f, 0.34f, 0.72f, Oak, 0.08f); m.Put(0f, 0.7f, 0f, 1.88f, 0.06f, 0.88f, Oak, 0.025f); m.Of(Stuff.Cloth).Put(0f, 0.757f, 0f, 0.5f, 0.012f, 0.9f, Cloth, 0.004f); m.Of(Stuff.Plain).At(0f, 0.77f).Turn(White, new[] { 0.07f, 0f, 0.19f, 0.09f, 0.17f, 0.09f, 0.05f, 0.03f });
                    for (int i = 0; i < 5; i++) m.At(Mathf.Cos(i * 1.3f) * 0.08f, 0.86f + (i == 4 ? 0.05f : 0f), Mathf.Sin(i * 1.3f) * 0.08f).Ball(0.055f, 0.052f, 0.055f, i % 2 == 0 ? Rgb(0xD9542F) : Rgb(0xE3B23C), 10); break;
                case Good.Fridge: m.Put(0f, 0.03f, 0.04f, 0.84f, 1.75f, 0.76f, Rgb(0xDCE3E4), 0.06f).Put(0f, 0.06f, -0.35f, 0.82f, 1.05f, 0.09f, White, 0.035f).Put(0f, 1.14f, -0.35f, 0.82f, 0.62f, 0.09f, White, 0.035f).Put(0.32f, 0.72f, -0.42f, 0.035f, 0.32f, 0.04f, Steel).Put(0.32f, 1.2f, -0.42f, 0.035f, 0.25f, 0.04f, Steel).Put(-0.15f, 1.4f, -0.4f, 0.14f, 0.17f, 0.012f, Rgb(0xF2C94C), 0.004f).Put(0.03f, 1.33f, -0.4f, 0.11f, 0.12f, 0.012f, Rgb(0x7FB5D5), 0.004f); break;
                case Good.Stove: case Good.Counter:
                    m.Put(0f, 0f, 0.05f, 0.98f, 0.1f, 0.78f, Dark); if (good == Good.Counter) m.Of(Stuff.Cloth); m.Put(0f, 0.08f, 0.04f, 0.99f, 0.78f, 0.86f, good == Good.Stove ? White : Cloth, 0.02f);
                    m.Of(Stuff.Wood).Put(0f, 0.86f, 0f, 1f, 0.06f, 0.96f, good == Good.Stove ? Steel : Oak, 0.015f); m.Of(Stuff.Plain);
                    if (good == Good.Stove)
                    {
                        m.Put(0f, 0.92f, 0f, 0.86f, 0.015f, 0.8f, Dark, 0.006f); foreach (int i in new[] { -1, 1 }) foreach (int j in new[] { -1, 1 }) m.At(i * 0.21f, 0.93f, j * 0.19f).Turn(Rgb(0x6A6F77), new[] { 0.14f, 0f, 0.14f, 0.015f, 0.06f, 0.015f });
                        m.Put(0f, 0.2f, -0.4f, 0.74f, 0.42f, 0.03f, Dark).Put(0f, 0.67f, -0.43f, 0.66f, 0.03f, 0.04f, Steel); for (int i = 0; i < 4; i++) m.At((i - 1.5f) * 0.18f, 0.78f, -0.4f, 90f).Turn(Dark, new[] { 0.04f, -0.03f, 0.035f, 0.02f });
                        m.At(-0.21f, 0.945f, 0.19f).Turn(Rgb(0xC4502F), new[] { 0.12f, 0f, 0.14f, 0.13f, 0.15f, 0.14f, 0f, 0.17f }).Put(0.21f, 0.945f, -0.19f, 0.03f, 0.01f, 0.03f, Dark);
                    }
                    else { m.Put(-0.25f, 0.12f, -0.4f, 0.46f, 0.68f, 0.03f, White, 0.012f).Put(0.25f, 0.12f, -0.4f, 0.46f, 0.68f, 0.03f, White, 0.012f).Put(-0.06f, 0.5f, -0.43f, 0.025f, 0.16f, 0.03f, Dark).Put(0.06f, 0.5f, -0.43f, 0.025f, 0.16f, 0.03f, Dark).Put(-0.22f, 0.92f, 0.2f, 0.26f, 0.22f, 0.2f, Rgb(0xC9603F), 0.05f).At(0.26f, 0.92f, 0.18f).Turn(Rgb(0xE4D9BE), new[] { 0.07f, 0f, 0.09f, 0.16f, 0.06f, 0.2f, 0f, 0.2f }); }
                    break;
                case Good.Sink: m.Of(Stuff.Wood).Put(0f, 0.05f, 0.12f, 0.76f, 0.7f, 0.6f, Oak, 0.03f); m.Of(Stuff.Plain).Put(0f, 0.74f, 0.08f, 0.84f, 0.12f, 0.7f, White, 0.05f).At(0f, 0.85f, 0.03f).Turn(Rgb(0xC3D3D8), new[] { 0.24f, 0.008f, 0.23f, 0.014f, 0f, 0.012f }).Put(0f, 0.85f, 0.34f, 0.05f, 0.17f, 0.05f, Steel).Put(0f, 1f, 0.26f, 0.04f, 0.035f, 0.18f, Steel); break;
                case Good.Toilet: m.Put(0f, 0.32f, 0.36f, 0.5f, 0.42f, 0.2f, White, 0.05f).At(0f, 0f, -0.03f).Turn(White, new[] { 0.15f, 0f, 0.14f, 0.12f, 0.25f, 0.36f, 0.26f, 0.4f, 0.17f, 0.4f, 0.12f, 0.3f }, 20, true).At(0f, 0.4f, -0.03f).Turn(Rgb(0xDCE4E6), new[] { 0.27f, 0f, 0.27f, 0.03f, 0.16f, 0.03f, 0.16f, 0f }, 20).Put(0f, 0.74f, 0.36f, 0.1f, 0.02f, 0.06f, Steel); break;
                case Good.Shower:
                    m.Put(0f, 0f, 0f, 0.96f, 0.1f, 0.96f, White, 0.03f).Put(0f, 0.1f, 0f, 0.8f, 0.005f, 0.8f, Rgb(0xC4D4DA), 0.002f).Put(0f, 0.1f, 0.4f, 0.035f, 1.85f, 0.035f, Steel).Put(0f, 1.92f, 0.28f, 0.035f, 0.035f, 0.28f, Steel).At(0f, 1.88f, 0.14f).Turn(Steel, new[] { 0.13f, 0f, 0.12f, 0.03f, 0.02f, 0.05f }).Put(0f, 1.05f, 0.38f, 0.16f, 0.05f, 0.06f, Steel);
                    foreach (int i in new[] { -1, 1 }) m.Put(i * 0.46f, 0.1f, -0.46f, 0.03f, 1.85f, 0.03f, Steel); m.Of(Stuff.Glass).Put(0f, 0.12f, -0.46f, 0.88f, 1.8f, 0.012f, White, 0.004f).Put(-0.46f, 0.12f, 0f, 0.012f, 1.8f, 0.88f, White, 0.004f).Put(0.46f, 0.12f, 0f, 0.012f, 1.8f, 0.88f, White, 0.004f); break;
                case Good.Bath: foreach (int i in new[] { -1, 1 }) { m.Put(i * 0.87f, 0f, 0f, 0.16f, 0.58f, 0.84f, White, 0.07f).Put(0f, 0f, i * 0.35f, 1.86f, 0.58f, 0.15f, White, 0.07f); } m.Put(0f, 0.05f, 0f, 1.7f, 0.3f, 0.66f, White); m.Of(Stuff.Water).Put(0f, 0.36f, 0f, 1.66f, 0.06f, 0.6f, Rgb(0x8CCBD9)); m.Of(Stuff.Plain).Put(0.86f, 0.56f, 0f, 0.05f, 0.18f, 0.05f, Steel).Put(0.79f, 0.7f, 0f, 0.16f, 0.035f, 0.04f, Steel); break;
                case Good.Tv: m.Of(Stuff.Wood).Put(0f, 0.07f, 0.1f, 1.8f, 0.36f, 0.6f, Oak, 0.03f); m.Of(Stuff.Plain); for (int i = -1; i < 2; i++) m.Put(i * 0.59f, 0.11f, -0.2f, 0.56f, 0.28f, 0.02f, White, 0.008f); m.Put(0f, 0.42f, 0.12f, 0.4f, 0.05f, 0.22f, Dark).Put(0f, 0.47f, 0.12f, 1.32f, 0.74f, 0.06f, Dark, 0.025f); m.Of(Stuff.Screen).Put(0f, 0.51f, 0.088f, 1.24f, 0.66f, 0.006f, Rgb(0x4E8FC4), 0.002f); break;
                case Good.Books:
                    m.Of(Stuff.Wood).Put(0f, 0f, 0.36f, 0.94f, 1.88f, 0.04f, Walnut).Put(-0.46f, 0f, 0.2f, 0.05f, 1.9f, 0.36f, Walnut).Put(0.46f, 0f, 0.2f, 0.05f, 1.9f, 0.36f, Walnut); for (int i = 0; i < 6; i++) m.Put(0f, i * 0.37f, 0.2f, 0.9f, 0.04f, 0.35f, Walnut);
                    m.Of(Stuff.Plain); for (int i = 0; i < 5; i++) for (float x = -0.41f; x < 0.38f;) { float t = 0.045f + 0.05f * N(), h = 0.2f + 0.1f * N(); if (r.Next(8) == 0) { x += 0.11f; continue; } m.Put(x + t / 2f, i * 0.37f + 0.04f, 0.17f, t * 0.94f, h, 0.24f, Color.Lerp(Fabrics[r.Next(6)], White, 0.3f * N()), 0.008f); x += t; } break;
                case Good.Piano:
                    m.Put(0f, 0f, 0.22f, 1.7f, 1.15f, 0.42f, Dark, 0.03f).Put(0f, 0.62f, -0.08f, 1.7f, 0.12f, 0.4f, Dark, 0.03f).Put(0f, 0.74f, -0.13f, 1.52f, 0.02f, 0.2f, White, 0.005f); for (int i = 0; i < 24; i++) if (i % 7 != 2 && i % 7 != 6) m.Put(-0.71f + i * 0.062f, 0.755f, -0.09f, 0.028f, 0.02f, 0.12f, Rgb(0x111214), 0.004f);
                    foreach (int i in new[] { -1, 1 }) m.Put(i * 0.78f, 0f, -0.2f, 0.09f, 0.64f, 0.09f, Dark); m.At(0f, 0.95f, -0.01f, -14f).Box(0.42f, 0.28f, 0.015f, White, 0.005f); m.Put(-0.6f, 1.15f, 0.22f, 0.12f, 0.2f, 0.1f, Rgb(0xE0AC3F)); break;
                case Good.Desk:
                    m.Of(Stuff.Wood).Put(0f, 0.7f, 0.05f, 1.84f, 0.06f, 0.82f, Oak).Put(-0.86f, 0f, 0.05f, 0.06f, 0.72f, 0.76f, Oak).Put(0.62f, 0f, 0.05f, 0.54f, 0.72f, 0.74f, Oak); m.Of(Stuff.Plain); for (int i = 0; i < 3; i++) m.Put(0.62f, 0.05f + i * 0.22f, -0.33f, 0.48f, 0.19f, 0.02f, White, 0.008f);
                    m.Put(-0.15f, 0.76f, 0.24f, 0.24f, 0.02f, 0.18f, Dark).Put(-0.15f, 0.76f, 0.27f, 0.05f, 0.16f, 0.04f, Dark).Put(-0.15f, 0.86f, 0.22f, 0.7f, 0.42f, 0.04f, Dark); m.Of(Stuff.Screen).Put(-0.15f, 0.885f, 0.198f, 0.65f, 0.37f, 0.005f, Rgb(0x7FC2B0), 0.002f); m.Of(Stuff.Plain).Put(-0.15f, 0.76f, -0.1f, 0.5f, 0.025f, 0.17f, White).Put(0.22f, 0.76f, -0.1f, 0.07f, 0.03f, 0.1f, White).At(0.6f, 0.76f, 0.05f).Turn(Rgb(0xC9603F), new[] { 0.045f, 0f, 0.05f, 0.11f, 0.035f, 0.11f, 0.03f, 0.03f }); break;
                case Good.Lamp: m.At(0f, 0f).Turn(Dark, new[] { 0.19f, 0f, 0.18f, 0.03f, 0.02f, 0.05f, 0.018f, 1.3f }); m.Of(Stuff.Lamp).At(0f, 1.2f).Turn(Shade, new[] { 0.26f, 0f, 0.17f, 0.36f, 0f, 0.36f }, 24); break;
                case Good.Plant:
                    m.At(0f, 0f).Turn(Rgb(0xD07C4C), new[] { 0.15f, 0f, 0.21f, 0.3f, 0.23f, 0.3f, 0.23f, 0.36f, 0.19f, 0.36f, 0.19f, 0.31f, 0f, 0.31f }, 20);
                    for (int i = 0; i < 16; i++) { float a = i * 2.4f, up = 0.45f + 0.6f * N(), o = 0.1f + 0.17f * N(); var tip = new Vector3(Mathf.Cos(a) * o, up, Mathf.Sin(a) * o); m.Stick(new Vector3(0f, 0.3f, 0f), tip, 0.009f, Rgb(0x55803D), 5); m.At(tip.x * 1.3f, tip.y, tip.z * 1.3f, 0f, -a * Mathf.Rad2Deg, -35f + 30f * N()).Ball(0.17f, 0.018f, 0.085f, Color.Lerp(Rgb(0x3F8A48), Rgb(0x8DBB4C), N()), 10); } break;
                case Good.Rug: m.Of(Stuff.Cloth).Put(0f, 0f, 0f, 1.9f, 0.022f, 1.9f, Cloth, 0.01f); m.Of(Stuff.Carpet).Put(0f, 0.012f, 0f, 1.6f, 0.014f, 1.6f, White, 0.006f); m.Of(Stuff.Cloth).Put(0f, 0.016f, 0f, 1.44f, 0.014f, 1.44f, Cloth, 0.006f); m.Of(Stuff.Carpet).At(0f, 0.029f, 0f, 0f, 45f).Box(0.62f, 0.008f, 0.62f, White, 0.003f); break;
                case Good.Wardrobe: m.Of(Stuff.Wood).Put(0f, 0.04f, 0.1f, 0.96f, 1.94f, 0.7f, Walnut, 0.03f).Put(-0.235f, 0.12f, -0.26f, 0.45f, 1.8f, 0.03f, Oak, 0.012f).Put(0.235f, 0.12f, -0.26f, 0.45f, 1.8f, 0.03f, Oak, 0.012f); m.Of(Stuff.Plain).Put(-0.05f, 0.95f, -0.29f, 0.025f, 0.22f, 0.03f, Steel).Put(0.05f, 0.95f, -0.29f, 0.025f, 0.22f, 0.03f, Steel); break;
                case Good.Picture: m.Of(Stuff.Wood).Put(0f, 1.25f, 0.405f, 0.74f, 0.58f, 0.04f, Walnut, 0.012f); m.Of(Stuff.Plain).Put(0f, 1.3f, 0.383f, 0.64f, 0.48f, 0.01f, Rgb(0x9CCBE0), 0.003f).Put(0f, 1.3f, 0.377f, 0.64f, 0.17f, 0.008f, Rgb(0x6E9E57), 0.003f).At(0.15f, 1.66f, 0.377f).Ball(0.06f, 0.06f, 0.006f, Rgb(0xF6D365), 14).At(-0.14f, 1.46f, 0.376f).Ball(0.19f, 0.09f, 0.005f, Rgb(0x4E7F4A), 14); break;
                case Good.Fireplace:
                    foreach (int i in new[] { -1, 1 }) m.Of(Stuff.Brick).Put(i * 0.68f, 0f, 0.2f, 0.46f, 1.08f, 0.56f, Rgb(0xB9674A), 0.015f); m.Put(0f, 0.78f, 0.2f, 1.3f, 0.3f, 0.56f, Rgb(0xB9674A), 0.015f); m.Of(Stuff.Plain).Put(0f, 0f, 0.42f, 1f, 0.8f, 0.08f, Dark).Put(0f, 0f, 0.05f, 1.86f, 0.05f, 0.86f, Rgb(0x9B968C)); m.Of(Stuff.Wood).Put(0f, 1.08f, 0.17f, 1.94f, 0.09f, 0.68f, Walnut);
                    for (int i = 0; i < 3; i++) m.At((i - 1) * 0.14f, 0.12f + (i == 1 ? 0.08f : 0f), 0.2f, 0f, i * 14f - 10f, 90f).Turn(Walnut, new[] { 0f, -0.26f, 0.055f, -0.26f, 0.055f, 0.26f, 0f, 0.26f }, 9); m.Of(Stuff.Fire); for (int i = 0; i < 5; i++) m.At((i - 2) * 0.11f, 0.17f, 0.2f + (i % 2) * 0.06f).Turn(Rgb(0xFFA940), new[] { 0.06f, 0f, 0.075f, 0.08f, 0.03f, 0.24f + 0.12f * N(), 0f, 0.4f + 0.1f * N() }, 9, true);
                    m.Of(Stuff.Plain).At(-0.6f, 1.17f, 0.2f).Turn(Rgb(0x3F7A9C), new[] { 0.05f, 0f, 0.09f, 0.1f, 0.04f, 0.2f, 0.055f, 0.24f }).Put(0.55f, 1.17f, 0.2f, 0.2f, 0.18f, 0.08f, Rgb(0xE0AC3F)); break;
                case Good.FishTank:
                    m.Of(Stuff.Wood).Put(0f, 0f, 0.08f, 0.9f, 0.58f, 0.6f, Walnut, 0.03f); m.Of(Stuff.Plain).Put(0f, 0.58f, 0.08f, 0.84f, 0.06f, 0.5f, Rgb(0xE2CF9E)); for (int i = 0; i < 4; i++) m.At((i - 1.5f) * 0.19f, 0.76f + 0.24f * N(), 0.02f + 0.13f * N()).Ball(0.07f, 0.04f, 0.022f, i % 2 == 0 ? Rgb(0xF08A3C) : Rgb(0xF2D14B), 10); for (int i = 0; i < 5; i++) m.Stick(new Vector3(-0.35f + i * 0.17f, 0.63f, 0.2f), new Vector3(-0.32f + i * 0.17f, 0.85f + 0.15f * N(), 0.2f), 0.02f, Rgb(0x4C9A4C), 5);
                    m.Of(Stuff.Glass).Put(0f, 0.6f, 0.08f, 0.88f, 0.52f, 0.54f, Rgb(0x9AD8EA), 0.02f); m.Of(Stuff.Plain).Put(0f, 1.11f, 0.08f, 0.9f, 0.05f, 0.56f, Dark); break;
                case Good.Nightstand: m.Of(Stuff.Wood).Put(0f, 0.06f, 0.15f, 0.56f, 0.44f, 0.5f, Oak, 0.03f); m.Of(Stuff.Plain).Put(0f, 0.28f, -0.105f, 0.48f, 0.17f, 0.02f, White, 0.008f).At(0f, 0.5f, 0.17f).Turn(Rgb(0x3F7A9C), new[] { 0.07f, 0f, 0.08f, 0.06f, 0.02f, 0.13f, 0.015f, 0.2f }); m.Of(Stuff.Lamp).At(0f, 0.66f, 0.17f).Turn(Shade, new[] { 0.15f, 0f, 0.1f, 0.2f, 0f, 0.2f }, 20); break;
            }
            return m.Mesh(good.ToString());
        }

        // ───────────────────────────── People ─────────────────────────────

        static readonly Color[] Skins = { Rgb(0xE3AE88), Rgb(0x9C6844), Rgb(0xD39A72) }, Hairs = { Rgb(0x5A3020), Rgb(0x201A18), Rgb(0xC98F3E) }, Tops = { Rgb(0xE3B53B), Rgb(0x3E8C86), Rgb(0xC9603F) }, Legs_ = { Rgb(0x3E5578), Rgb(0x6A5344), Rgb(0x47515C) };

        /// <summary> From the hips up, looking to +z. The hips are at the origin </summary>
        public static Mesh Trunk(int who)
        {
            Color skin = Skins[who % 3], hair = Hairs[who % 3], top = Tops[who % 3]; var m = new Shapes(); m.Put(0f, -0.08f, 0f, 0.33f, 0.22f, 0.22f, Legs_[who % 3], 0.09f).Put(0f, 0.05f, 0f, 0.37f, 0.5f, 0.24f, top, 0.11f).At(0f, 0.5f).Turn(skin, new[] { 0.055f, 0f, 0.055f, 0.12f });
            m.At(0f, 0.75f, 0.01f).Ball(0.155f, 0.175f, 0.16f, skin, 18).At(0f, 0.8f, -0.035f).Ball(0.172f, 0.165f, 0.16f, hair, 18); if (who % 3 == 0) m.At(0f, 0.85f, -0.2f).Ball(0.085f, 0.085f, 0.085f, hair, 12); else if (who % 3 == 2) m.Put(0f, 0.5f, -0.13f, 0.28f, 0.34f, 0.09f, hair, 0.04f);
            foreach (int i in new[] { -1, 1 }) { m.At(i * 0.058f, 0.755f, 0.158f).Ball(0.018f, 0.024f, 0.012f, Rgb(0x1E1A1A), 8); m.At(i * 0.155f, 0.74f, 0.01f).Ball(0.025f, 0.04f, 0.03f, skin, 8); } m.At(0f, 0.72f, 0.172f).Ball(0.02f, 0.02f, 0.02f, skin, 8); return m.Mesh("Trunk");
        }

        /// <summary> Hangs from its joint: thigh, shin with its shoe, or arm with its hand </summary>
        public static Mesh Limb(int who, int part)
        {
            var m = new Shapes(); Color skin = Skins[who % 3], cloth = Legs_[who % 3]; if (part == 0) m.At(0f, -0.2f).Box(0.135f, 0.46f, 0.15f, cloth, 0.06f); else if (part == 1) m.At(0f, -0.2f).Box(0.12f, 0.44f, 0.13f, cloth, 0.055f).At(0f, -0.41f, 0.045f).Box(0.12f, 0.09f, 0.25f, Dark, 0.04f);
            else m.At(0f, -0.12f).Box(0.1f, 0.3f, 0.11f, Tops[who % 3], 0.045f).At(0f, -0.34f).Box(0.075f, 0.22f, 0.08f, skin, 0.035f).At(0f, -0.47f).Ball(0.047f, 0.055f, 0.047f, skin, 10); return m.Mesh("Limb");
        }

        public static Mesh Stool() { var m = new Shapes(); m.Of(Stuff.Wood).At(0f, 0f).Turn(Oak, new[] { 0.16f, 0f, 0.05f, 0.05f, 0.05f, 0.4f, 0.2f, 0.42f, 0.2f, 0.48f, 0f, 0.48f }); return m.Mesh("Stool"); }

        public static Mesh Tree(int k)
        {
            var m = new Shapes(); var r = new System.Random(k + 5); float N() => (float)r.NextDouble(); m.Of(Stuff.Wood).At(0f, 0f).Turn(Rgb(0x7B5637), new[] { 0.2f, 0f, 0.13f, 0.4f, 0.1f, 1.7f }, 9, true); m.Of(Stuff.Grass); int n = k % 3 == 2 ? 3 : 7;
            if (k % 3 == 2) for (int i = 0; i < 4; i++) m.At(0f, 0.7f + i * 0.72f).Turn(Color.Lerp(Rgb(0x2F6B45), Rgb(0x4B8A50), i / 3f), new[] { 0f, 0f, 1.15f - i * 0.24f, 0f, 0f, 1.25f - i * 0.08f }, 10);
            else for (int i = 0; i < n; i++) { float a = i * 2.4f; m.At(Mathf.Cos(a) * 0.55f * (i > 0 ? 1f : 0f), 2f + 0.7f * N() + (i == 0 ? 0.5f : 0f), Mathf.Sin(a) * 0.55f * (i > 0 ? 1f : 0f)).Ball(0.75f + 0.2f * N(), 0.65f + 0.2f * N(), 0.75f + 0.2f * N(), Color.Lerp(Rgb(0x4C8A3E), Rgb(0x8AB24C), N()), 12); }
            return m.Mesh("Tree");
        }

        public static Mesh Bush() { var m = new Shapes().Of(Stuff.Grass); for (int i = 0; i < 4; i++) m.At((i - 1.5f) * 0.3f, 0.25f + (i % 2) * 0.1f, (i % 2) * 0.16f).Ball(0.36f, 0.34f, 0.34f, Color.Lerp(Rgb(0x4A7F3D), Rgb(0x7FA648), i / 3f), 10); m.Of(Stuff.Plain); for (int i = 0; i < 7; i++) m.At((i - 3f) * 0.18f, 0.42f + (i % 3) * 0.07f, -0.24f + (i % 2) * 0.05f).Ball(0.045f, 0.045f, 0.045f, i % 2 == 0 ? Rgb(0xF2D7E0) : Rgb(0xE8768B), 7); return m.Mesh("Bush"); }
    }
}
