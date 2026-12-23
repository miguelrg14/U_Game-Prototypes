// Miguel Rodríguez Gallego
using UnityEngine;

namespace Prototypes.LightCargo
{
    /// <summary> The things to carry, the ship, the islands and the clouds. A cell is one unit, and the middle of the first cell is at 0, 0 </summary>
    public static class Models
    {
        static Color C(int hex, float a = 1f) => Shapes.Rgb(hex, a);
        static readonly Color Wood = C(0xb9824c), Dark = C(0x7d5230), Pale = C(0xdcb27c), Iron = C(0x4c525c), Gold = C(0xf0b83c);

        public static readonly Color[] Flags = { C(0xe5533d), C(0x3e8fd8), C(0xf2b632), C(0x4fae5a), C(0x9a62c8), C(0xf08bb0) };

        public static Mesh Make(Good good)
        {
            var s = new Shapes();
            switch (good)
            {
                case Good.Fish:
                    s.At(0.5f, -0.38f).Box(1.88f, 0.12f, 0.8f, Dark);
                    foreach (float z in new[] { 0.09f, 0.81f }) for (int k = 0; k < 2; k++) s.At(0.5f, -0.22f + k * 0.27f, z).Box(1.88f, 0.21f, 0.06f, k == 0 ? Wood : Pale);
                    foreach (float x in new[] { -0.41f, 1.41f }) s.At(x, -0.05f).Box(0.07f, 0.6f, 0.78f, Dark);
                    for (int k = 0; k < 5; k++)
                    {
                        float x = -0.15f + k * 0.33f, y = 0.2f + (k % 2) * 0.08f, lean = -35f + k * 16f;
                        s.At(x, y, 0.3f + k % 3 * 0.15f, 0f, 0f, lean).Ball(0.1f, 0.3f, 0.07f, k % 2 == 0 ? C(0x8fc1d6) : C(0x6f9fc4), 12);
                        var tip = Quaternion.Euler(0f, 0f, lean) * new Vector3(0f, 0.33f, 0f);
                        s.At(x + tip.x, Mathf.Min(0.44f, y + tip.y), 0.3f + k % 3 * 0.15f, 0f, 0f, lean).Box(0.2f, 0.1f, 0.03f, C(0x5583a8));
                    }
                    break;
                case Good.Ice:
                    s.At(0f, 0f, 0.45f, 0f, 8f).Box(0.86f, 0.86f, 0.78f, C(0xa9e3f5), 0.1f);
                    s.At(-0.2f, 0.18f, 0.05f, 0f, 0f, 25f).Box(0.1f, 0.42f, 0.04f, C(0xf2feff)); s.At(0f, 0.24f, 0.05f, 0f, 0f, 25f).Box(0.05f, 0.26f, 0.04f, C(0xf2feff));
                    break;
                case Good.Wool:
                {
                    var paints = new[] { C(0xf3ead6), C(0xd98a8f), C(0x7fb8ad) };
                    var cells = Kind.Of(good).Cells;
                    for (int k = 0; k < 3; k++)
                    {
                        var (x, y) = cells[k]; Color a = paints[k], b = a * 0.86f; b.a = 1f;
                        s.At(x, y, 0.45f, 20f, 30f * k, 35f + 50f * k).Ball(0.46f, 0.46f, 0.42f, a, 24, (i, j) => (i + j / 3) % 3 == 0 ? b : a);
                    }
                    s.At(0.45f, 0.42f, 0.3f, 0f, 0f, 45f).Box(0.4f, 0.08f, 0.08f, paints[0]);
                    break;
                }
                case Good.Glass:
                    s.At(0f, -0.46f).Turn(C(0x3f78c9), new[] { 0f, 0f, 0.24f, 0f, 0.26f, 0.05f, 0.2f, 0.12f }, 20, true).Turn(C(0xeaf3fb), new[] { 0.2f, 0.12f, 0.36f, 0.45f, 0.4f, 0.75f, 0.33f, 1.05f }, 20, true)
                        .Turn(C(0x3f78c9), new[] { 0.4f, 0.68f, 0.41f, 0.74f, 0.4f, 0.8f }, 20).Turn(C(0x3f78c9), new[] { 0.33f, 1.05f, 0.18f, 1.3f, 0.13f, 1.5f }, 20, true).Turn(C(0xeaf3fb), new[] { 0.13f, 1.5f, 0.15f, 1.7f, 0.27f, 1.84f, 0.24f, 1.86f, 0.1f, 1.7f }, 20, true);
                    for (int k = 0; k < 5; k++) { float t = (k - 2) * 0.42f; s.At(Mathf.Sin(t) * 0.385f, 0.08f, 0.45f - Mathf.Cos(t) * 0.385f).Ball(0.05f, 0.08f, 0.03f, C(0x3f78c9), 8); }
                    break;
                case Good.Stove:
                    s.At(0.5f, 0.02f).Box(1.8f, 0.72f, 0.76f, Iron, 0.08f); s.At(0.5f, 0.41f).Box(1.9f, 0.09f, 0.84f, C(0x3a3f48));
                    foreach (float x in new[] { -0.3f, 1.3f }) s.At(x, -0.4f).Box(0.14f, 0.16f, 0.6f, C(0x3a3f48));
                    s.At(0.75f, 0.02f, 0.06f).Box(0.7f, 0.44f, 0.06f, C(0x2b2f36)); s.At(0.75f, 0.02f, 0.03f).Box(0.56f, 0.3f, 0.04f, C(0xff8a2a, 0f)); for (int k = 0; k < 3; k++) s.At(0.6f + k * 0.15f, 0.02f, 0.01f).Box(0.035f, 0.32f, 0.03f, C(0x2b2f36));
                    s.At(0f, 0.45f).Turn(C(0x5b626d), new[] { 0.2f, 0f, 0.2f, 0.75f }).Turn(Gold, new[] { 0.23f, 0.12f, 0.23f, 0.2f }).Turn(C(0x3a3f48), new[] { 0.2f, 0.75f, 0.34f, 0.8f, 0.34f, 0.86f, 0f, 1f });
                    break;
                case Good.Eggs:
                    s.At(0.5f, -0.46f).Turn(C(0xc79a55), new[] { 0f, 0f, 0.7f, 0f, 0.86f, 0.3f, 0.92f, 0.42f, 0.8f, 0.42f, 0.7f, 0.2f }, 22, true);
                    for (int k = 0; k < 7; k++) { float t = k * 0.9f, r = k == 0 ? 0f : 0.42f; s.At(0.5f + Mathf.Cos(t) * r * 1.2f, 0.02f + (k == 0 ? 0.14f : 0f), 0.45f + Mathf.Sin(t) * r * 0.6f, 0f, 0f, k * 13f - 40f).Ball(0.2f, 0.27f, 0.2f, k % 3 == 0 ? C(0xf6e6cf) : k % 3 == 1 ? C(0xe8c39a) : C(0xffffff), 14); }
                    break;
                case Good.Bell:
                    s.At(0.5f, -0.42f).Turn(Gold, new[] { 0.88f, 0f, 0.92f, 0.1f, 0.78f, 0.26f, 0.62f, 0.6f, 0.55f, 1f, 0.42f, 1.26f, 0f, 1.36f }, 28, true).Turn(C(0xc98a1e), new[] { 0.6f, 0.68f, 0.62f, 0.72f, 0.59f, 0.78f }, 28);
                    s.At(0.5f, -0.4f).Ball(0.16f, 0.12f, 0.16f, Iron, 12); s.At(0.5f, 1.16f).Box(1.7f, 0.26f, 0.4f, Dark); s.At(0.5f, 1f, 0.45f, 90f).Turn(Iron, new[] { 0.14f, -0.12f, 0.18f, -0.12f, 0.18f, 0.12f, 0.14f, 0.12f });
                    break;
                case Good.Cat:
                {
                    Color fur = C(0xee9a45), belly = C(0xfff0d8), dark = C(0xc4702a);
                    s.At(0.25f, -0.12f, 0.45f, 0f, 0f, 12f).Ball(0.62f, 0.36f, 0.3f, fur, 20, (i, j) => i % 3 == 0 && i < 8 ? dark : fur); s.At(-0.05f, 0.22f, 0.42f).Ball(0.32f, 0.5f, 0.27f, fur, 18);
                    s.At(-0.08f, 0.12f, 0.24f).Ball(0.2f, 0.34f, 0.14f, belly, 14); s.At(0f, 0.92f, 0.4f).Ball(0.4f, 0.35f, 0.33f, fur, 20);
                    foreach (float side in new[] { -1f, 1f })
                    {
                        s.At(side * 0.24f, 1.15f, 0.42f, 0f, 0f, -side * 18f).Turn(dark, new[] { 0.15f, 0f, 0f, 0.3f }, 4); s.At(side * 0.15f, 0.96f, 0.09f).Ball(0.07f, 0.085f, 0.04f, C(0xd8f07a), 12); s.At(side * 0.15f, 0.96f, 0.055f).Ball(0.025f, 0.07f, 0.02f, C(0x16161c), 8);
                        s.At(side * 0.14f - 0.05f, -0.38f, 0.2f).Ball(0.11f, 0.08f, 0.17f, belly, 10);
                    }
                    s.At(0f, 0.82f, 0.09f).Ball(0.13f, 0.09f, 0.07f, belly, 10); s.At(0f, 0.86f, 0.03f).Ball(0.035f, 0.025f, 0.02f, C(0xe07a7a), 8);
                    for (int k = 0; k < 9; k++) { float t = k / 8f; s.At(0.85f + 0.42f * Mathf.Sin(t * 2.4f), -0.3f + 0.62f * t, 0.45f).Ball(0.12f - 0.03f * t, 0.12f, 0.11f, k % 3 == 2 ? dark : fur, 10); }
                    break;
                }
                case Good.Bees:
                    for (int k = 0; k < 6; k++) { float r = k == 0 ? 0.4f : k == 5 ? 0.22f : 0.45f - 0.02f * k * k * 0.5f; s.At(0f, -0.34f + k * 0.27f).Turn(k % 2 == 0 ? C(0xf0bf4a) : C(0xdda233), new[] { r - 0.1f, -0.14f, r, -0.06f, r, 0.06f, r - 0.1f, 0.14f }, 20, true); }
                    s.At(0f, 1.2f).Ball(0.14f, 0.1f, 0.14f, C(0xdda233), 12); s.At(0f, -0.1f, 0.06f).Ball(0.13f, 0.13f, 0.06f, C(0x3c2614), 14);
                    foreach (var (x, y) in new[] { (-0.33f, 0.35f), (0.3f, 0.75f), (0.36f, 0.05f), (-0.2f, 1.05f) }) { s.At(x, y, -0.02f, 0f, 0f, 20f).Ball(0.075f, 0.05f, 0.05f, C(0x2a2320), 10, (i, j) => i % 2 == 0 ? C(0xffd447) : C(0x2a2320)); s.At(x, y + 0.06f, -0.01f).Ball(0.05f, 0.035f, 0.02f, C(0xffffff), 8); }
                    break;
                case Good.Hay:
                    s.At(1f, -0.02f).Box(2.84f, 0.82f, 0.78f, C(0xe6c65a), 0.09f);
                    for (int k = 0; k < 46; k++) { float a = k * 2.39f; s.At(1f + 1.35f * Mathf.Sin(a * 1.7f), -0.02f + 0.36f * Mathf.Sin(a * 3.1f), 0.05f, 0f, 0f, Mathf.Sin(a) * 40f).Box(0.42f, 0.03f, 0.03f, k % 2 == 0 ? C(0xf7e08a) : C(0xb8943a)); }
                    foreach (float x in new[] { 0.3f, 1.7f }) s.At(x, -0.02f).Box(0.09f, 0.86f, 0.83f, C(0xb0483a));
                    break;
                case Good.Anvil:
                    s.At(0.5f, -0.34f).Box(1.2f, 0.24f, 0.7f, C(0x3b4149), 0.05f); s.At(0.5f, -0.08f).Box(0.62f, 0.4f, 0.5f, C(0x444b55), 0.08f); s.At(0.62f, 0.24f).Box(1.4f, 0.36f, 0.62f, C(0x59626e), 0.06f); s.At(0.62f, 0.42f).Box(1.42f, 0.03f, 0.6f, C(0x9aa5b3));
                    s.At(-0.05f, 0.27f, 0.45f, 0f, 0f, 90f).Turn(C(0x59626e), new[] { 0.17f, 0f, 0.13f, 0.2f, 0.02f, 0.4f }, 14, true);
                    break;
                case Good.Clock:
                    s.At(0f, -0.36f).Box(0.88f, 0.24f, 0.74f, C(0x6d3b22)); s.At(0f, 0.6f).Box(0.68f, 1.75f, 0.6f, C(0x8c4f2c)); s.At(0f, 1.86f).Box(0.86f, 0.86f, 0.7f, C(0x8c4f2c), 0.05f); s.At(0f, 2.34f).Box(0.92f, 0.14f, 0.76f, C(0x6d3b22));
                    s.At(0f, 0.6f, 0.13f).Box(0.46f, 1.4f, 0.04f, C(0x3c2416)); s.At(0f, 0.75f, 0.09f).Box(0.04f, 0.9f, 0.03f, Gold); s.At(0f, 0.26f, 0.08f, 90f).Turn(Gold, new[] { 0f, -0.03f, 0.15f, -0.03f, 0.15f, 0.03f, 0f, 0.03f });
                    s.At(0f, 1.86f, 0.08f, 90f).Turn(Gold, new[] { 0f, -0.03f, 0.36f, -0.03f, 0.36f, 0.03f }, 26); s.At(0f, 1.86f, 0.05f, 90f).Turn(C(0xfdf6e3), new[] { 0f, -0.02f, 0.31f, -0.02f, 0.31f, 0.02f }, 26);
                    s.At(0f, 1.97f, 0.02f).Box(0.035f, 0.24f, 0.02f, C(0x22201e)); s.At(0.07f, 1.83f, 0.02f, 0f, 0f, 65f).Box(0.035f, 0.17f, 0.02f, C(0x22201e));
                    break;
                case Good.Plant:
                    s.At(1f, -0.46f).Turn(C(0xcf6a45), new[] { 0f, 0f, 0.26f, 0f, 0.38f, 0.55f, 0.44f, 0.55f, 0.44f, 0.72f, 0.36f, 0.72f, 0.34f, 0.66f, 0f, 0.66f }); s.At(1f, 0.15f).Turn(C(0x7d5230), new[] { 0.09f, 0f, 0.06f, 0.6f }, 10);
                    foreach (var (x, y, r) in new[] { (0f, 1f, 0.44f), (1f, 1.02f, 0.46f), (2f, 1f, 0.44f), (0.5f, 0.92f, 0.4f), (1.5f, 0.92f, 0.4f) }) s.At(x, y, 0.45f + (x % 1f) * 0.2f).Ball(r, r * 0.95f, 0.4f, (x % 1f) > 0f ? C(0x3f8c46) : C(0x5fb04f), 16);
                    for (int k = 0; k < 9; k++) s.At(-0.25f + k * 0.31f, 0.95f + 0.25f * Mathf.Sin(k * 2.3f), 0.06f).Ball(0.08f, 0.08f, 0.06f, C(0xff9d3c), 10);
                    break;
                case Good.Cheese:
                    s.At(0f, 0f, 0.45f, 90f).Turn(C(0xf5c542), new[] { 0f, -0.38f, 0.42f, -0.38f, 0.45f, -0.34f, 0.45f, 0.34f, 0.42f, 0.38f, 0f, 0.38f }, 26);
                    foreach (var (x, y, r) in new[] { (-0.18f, 0.14f, 0.1f), (0.16f, 0.2f, 0.07f), (0.08f, -0.17f, 0.12f), (-0.22f, -0.2f, 0.06f), (0.3f, -0.04f, 0.055f) }) s.At(x, y, 0.08f).Ball(r, r, 0.03f, C(0xc8912a), 12);
                    break;
                case Good.Cello:
                {
                    Color body = C(0xb5502a), edge = C(0x7a3018);
                    s.At(0.5f, 0.02f, 0.5f).Ball(0.88f, 0.52f, 0.3f, body, 24); s.At(0.42f, 0.95f, 0.5f).Ball(0.62f, 0.48f, 0.27f, body, 24); s.At(0.46f, 0.5f, 0.5f).Box(0.8f, 0.6f, 0.46f, body, 0.15f);
                    s.Stick(new Vector3(0.36f, 1.2f, 0.36f), new Vector3(0.02f, 3.1f, 0.36f), 0.08f, C(0x3a2015)); s.At(0f, 3.26f, 0.36f).Ball(0.15f, 0.17f, 0.12f, edge, 14); foreach (float y in new[] { 2.86f, 3.05f }) s.At(0.05f, y, 0.36f).Box(0.4f, 0.06f, 0.06f, edge);
                    for (int k = 0; k < 3; k++) s.Stick(new Vector3(0.44f + k * 0.06f, 0.05f, 0.14f), new Vector3(-0.02f + k * 0.04f, 3f, 0.27f), 0.01f, C(0xf4ead0), 5);
                    s.At(0.5f, 0.3f, 0.17f).Box(0.4f, 0.12f, 0.06f, C(0xe9c98d)); foreach (float x in new[] { 0.12f, 0.84f }) s.At(x, 0.42f, 0.22f, 0f, 0f, x < 0.5f ? 12f : -12f).Box(0.05f, 0.42f, 0.05f, C(0x2c140a));
                    break;
                }
            }
            return s.Mesh(good.ToString());
        }

        /// <summary> Lowest point of the hull at each place along it, from the middle of the ship </summary>
        static float Keel(float x) { float t = x < 0f ? x / 5.1f : x / 6.6f; return -2.75f + 4.95f * Mathf.Pow(Mathf.Abs(t), x < 0f ? 5f : 2.9f); }

        /// <summary> The hull cut open, so the hold is seen. Its middle is the middle of the cells </summary>
        public static Mesh Ship()
        {
            var s = new Shapes();
            const float left = -5.05f, right = 6.4f, deck = 2.2f, front = -0.12f, back = 1.25f;
            const int slices = 90;
            for (int i = 0; i < slices; i++)
            {
                float a = Mathf.Lerp(left, right, (float)i / slices), b = Mathf.Lerp(left, right, (i + 1f) / slices), m = (a + b) / 2f;
                float ka = Mathf.Min(deck, Keel(a)), kb = Mathf.Min(deck, Keel(b));
                bool hold = Mathf.Abs(m) < 4.02f;
                float top = hold ? (Mathf.Abs(m) < 3f ? -2f : -1f) : deck;
                // The cut edge of the planks, in rows
                for (float y = -3f; y < deck; y += 0.35f)
                {
                    float y0 = Mathf.Max(y, Mathf.Min(ka, kb)), y1 = Mathf.Min(y + 0.35f, top);
                    if (y1 <= y0) continue;
                    var c = Mathf.RoundToInt((y + 3f) / 0.35f) % 2 == 0 ? C(0xa9683a) : C(0x99592f);
                    s.Flat(new Vector3(a, Mathf.Max(y0, ka), front), new Vector3(b, Mathf.Max(y0, kb), front), new Vector3(b, y1, front), new Vector3(a, y1, front), c);
                }
                s.Flat(new Vector3(a, ka, front), new Vector3(b, kb, front), new Vector3(b, kb, back), new Vector3(a, ka, back), C(0x7c4524));
            }
            s.At(0f, 0.5f, 1.2f).Box(8.1f, 3.1f, 0.1f, C(0x3c2414)); s.At(0f, -1.5f, 1.2f).Box(6.1f, 1.1f, 0.1f, C(0x3c2414));
            // The back wall of the hold, a board for each row with a line for each cell
            for (int y = 0; y < Hold.High; y++)
                for (int x = 0; x < Hold.Wide; x++)
                {
                    if (!Hold.Inside(x, y)) continue;
                    s.At(x - 3.5f, y - 1.5f, 1.12f).Box(0.97f, 0.97f, 0.1f, (x + y) % 2 == 0 ? C(0x6a4327) : C(0x5f3b22), 0.02f);
                }
            for (int side = -1; side <= 1; side += 2)
            {
                s.At(side * 4.06f, 0.5f, 0.55f).Box(0.12f, 3.1f, 1.3f, Pale); s.At(side * 3.06f, -1.5f, 0.55f).Box(0.12f, 1f, 1.3f, Pale); s.At(side * 3.54f, -1.05f, 0.55f).Box(1.05f, 0.1f, 1.3f, Pale);
            }
            s.At(0f, -2.05f, 0.55f).Box(6.2f, 0.12f, 1.3f, Pale); s.At(0.6f, deck + 0.02f, 0.55f).Box(11.2f, 0.14f, 1.5f, Pale);
            // Rail, wheelhouse, lantern, screw
            for (int k = 0; k < 13; k++) s.At(-4.7f + k * 0.9f, 2.52f, -0.08f).Box(0.08f, 0.55f, 0.08f, Dark);
            s.At(0.7f, 2.82f, -0.08f).Box(11.1f, 0.09f, 0.12f, Wood);
            s.At(-3.75f, 2.95f, 0.65f).Box(1.7f, 1.4f, 0.9f, C(0xf0e2c4), 0.06f); s.At(-3.75f, 3.72f, 0.65f).Box(2f, 0.16f, 1.2f, C(0xb0483a)); s.At(-3.45f, 3.1f, 0.18f).Box(0.75f, 0.6f, 0.06f, C(0xffd98a, 0f)); s.At(-3.45f, 3.1f, 0.14f).Box(0.05f, 0.6f, 0.05f, Dark); s.At(-4.3f, 2.9f, 0.18f).Box(0.4f, 1f, 0.05f, Dark);
            s.At(6.05f, 2.75f, 0.3f).Turn(C(0xffc861, 0f), new[] { 0f, -0.2f, 0.16f, -0.16f, 0.16f, 0.16f, 0f, 0.2f }, 12).Turn(Iron, new[] { 0.19f, 0.16f, 0.1f, 0.28f, 0f, 0.3f }, 12).Turn(Iron, new[] { 0.19f, -0.2f, 0.19f, -0.15f }, 12);
            s.At(-5.25f, -0.2f, 0.5f, 0f, 0f, 90f).Turn(Gold, new[] { 0.16f, -0.2f, 0.16f, 0.2f, 0f, 0.36f }, 14);
            // Ropes to the balloon
            for (int k = 0; k < 7; k++) { float x = -4.6f + k * 1.72f; foreach (float z in new[] { -0.05f, 1.15f }) s.Stick(new Vector3(x, deck, z), new Vector3(x * 0.92f + 0.05f, 5.6f - 0.01f * x * x, z), 0.025f, C(0xe9d8b0), 5); }
            return s.Mesh("Ship");
        }

        public static Mesh Screw()
        {
            var s = new Shapes();
            for (int k = 0; k < 4; k++) { var q = Quaternion.Euler(k * 90f, 0f, 0f); var c = q * new Vector3(0f, 0.75f, 0f); s.At(c.x, c.y, c.z, k * 90f, 32f).Box(0.34f, 1.25f, 0.06f, Pale); }
            return s.Mesh("Screw");
        }

        /// <summary> Lies along x: the poles of the ball are its two ends </summary>
        public static Mesh Balloon()
        {
            var s = new Shapes();
            Color a = C(0xd8543f), b = C(0xf6ead2), c = C(0xb53f30);
            s.At(0f, 0f, 0f, 0f, 0f, 90f).Ball(3.5f, 8f, 3.5f, a, 48, (i, j) => i > 21 || i < 3 ? c : j / 4 % 2 == 0 ? a : b);
            for (int k = 0; k < 3; k++) { float t = (k - 1) * 40f; var way = Quaternion.Euler(t, 0f, 0f) * Vector3.up; var m = new Vector3(-6.6f, way.y * 1.9f, -way.z * 1.9f); s.At(m.x, m.y, m.z, t).Box(1.9f, 1.6f, 0.12f, c, 0.05f); }
            return s.Mesh("Balloon");
        }

        /// <summary> A rock that floats, with grass, houses and trees, and the pier in front. y = 0 is the top of the pier </summary>
        public static Mesh Island(int seed, Color roof)
        {
            var s = new Shapes();
            var random = new System.Random(seed * 77 + 5);
            float R(float a, float b) => a + (b - a) * (float)random.NextDouble();
            // The rock: rings that wander and close towards the bottom
            for (int k = 0; k < 7; k++) { float x = R(-6f, 6f), r = R(2.5f, 4.5f); s.At(x, -0.9f, 7f + R(-1f, 2f)).Turn(k % 2 == 0 ? C(0x8d7a68) : C(0x9c8872), new[] { r, 0f, r * 0.92f, -0.9f, r * 0.6f, -R(2.4f, 3.6f), r * 0.25f, -R(4f, 6f), 0f, -R(6.2f, 7.5f) }, 9); }
            s.At(0f, -0.95f, 7.6f).Ball(10.5f, 0.75f, 4.4f, C(0x79b356), 28); s.At(R(-4f, 4f), -0.5f, 9f).Ball(6f, R(1f, 2f), 3f, C(0x69a34c), 22);
            for (int k = 0; k < 5; k++)
            {
                float x = -7.2f + k * 3.5f + R(-0.6f, 0.6f), z = 6.4f + R(0f, 3f), w = R(1.4f, 2f), h = R(1.2f, 2f), y = -0.35f;
                s.At(x, y + h / 2f, z).Box(w, h, 1.5f, k % 2 == 0 ? C(0xf4e8d0) : C(0xe6d2b4)); foreach (float side in new[] { -1f, 1f }) s.At(x + side * w * 0.27f, y + h + 0.3f, z, 0f, 0f, -side * 40f).Box(w * 0.82f, 0.13f, 1.8f, roof);
                s.At(x, y + h + 0.12f, z).Box(w * 0.7f, 0.45f, 1.45f, C(0xe6d2b4)); s.At(x - w * 0.2f, y + h * 0.55f, z - 0.77f).Box(0.34f, 0.4f, 0.05f, C(0xffd98a, 0f)); s.At(x + w * 0.22f, y + 0.4f, z - 0.77f).Box(0.36f, 0.8f, 0.05f, Dark);
            }
            for (int k = 0; k < 9; k++) { float x = R(-9f, 9f), z = R(5f, 9.5f), r = R(0.45f, 0.85f); s.At(x, -0.4f, z).Turn(Dark, new[] { 0.1f, 0f, 0.08f, 0.9f }, 7); s.At(x, 0.8f + r * 0.4f, z).Ball(r, r * 1.15f, r, k % 2 == 0 ? C(0x4c9148) : C(0x63a94e), 12); }
            // Something to know each one by
            float at = R(-5f, 5f);
            if (seed % 3 == 0) { s.At(at, -0.4f, 8.8f).Turn(C(0xf7f1e6), new[] { 0.75f, 0f, 0.5f, 3.6f }, 14).Turn(roof, new[] { 0.66f, 1.2f, 0.58f, 2.2f }, 14).Turn(C(0xffe29a, 0f), new[] { 0.4f, 3.6f, 0.4f, 4.1f }, 14).Turn(roof, new[] { 0.6f, 4.1f, 0f, 4.8f }, 14); }
            else if (seed % 3 == 1) { s.At(at, -0.4f, 8.6f).Turn(C(0xf1e3c8), new[] { 0.95f, 0f, 0.65f, 2.8f }, 12).Turn(roof, new[] { 0.8f, 2.8f, 0f, 3.7f }, 12); for (int k = 0; k < 4; k++) { var c = Quaternion.Euler(0f, 0f, 25f + k * 90f) * new Vector3(0f, 1.15f, 0f); s.At(at + c.x, 2.3f + c.y, 7.7f, 0f, 0f, 25f + k * 90f).Box(0.5f, 2f, 0.05f, C(0xfff8e8)); } }
            else for (int k = 0; k < 3; k++) { s.At(at + k * 1.1f, -0.4f, 9.2f).Turn(k == 1 ? roof : C(0xf1e3c8), new[] { 0.5f, 0f, 0.5f, 2.6f + (k == 1 ? 1f : 0f) }, 14).Turn(k == 1 ? C(0xf1e3c8) : roof, new[] { 0.5f, 2.6f + (k == 1 ? 1f : 0f), 0f, 3.4f + (k == 1 ? 1f : 0f) }, 14); }
            // The pier
            for (int k = 0; k < 32; k++) s.At(-7.75f + k * 0.5f, -0.1f, 0.9f).Box(0.47f, 0.16f, 2.9f, k % 3 == 0 ? C(0xc08a55) : k % 3 == 1 ? C(0xb07a48) : C(0xcb9863));
            for (int k = 0; k < 6; k++) s.At(-7f + k * 2.8f, -1.2f, 1.2f).Box(0.26f, 2.2f, 0.26f, Dark);
            s.At(0f, -0.35f, -0.35f).Box(16f, 0.22f, 0.2f, Dark); s.At(0f, -0.35f, 3.4f).Box(16f, 0.3f, 2.6f, C(0x8d7a68));
            return s.Mesh("Island");
        }

        public static Mesh Cloud(int seed)
        {
            var s = new Shapes();
            var random = new System.Random(seed * 31 + 1);
            float R(float a, float b) => a + (b - a) * (float)random.NextDouble();
            for (int k = 0; k < 11; k++) { float x = R(-3.4f, 3.4f), r = R(0.7f, 1.5f) * (1.15f - Mathf.Abs(x) / 5f); s.At(x, r * 0.55f + R(-0.1f, 0.3f), R(-0.8f, 0.8f)).Ball(r * 1.25f, r, r, Color.white, 16); }
            return s.Mesh("Cloud");
        }

        public static Mesh Sky() => new Shapes().At(0f, 0f, 0f).Ball(400f, 400f, 400f, Color.white, 32).Mesh("Sky");
    }
}
