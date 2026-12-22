// Miguel Rodríguez Gallego
using System.Collections.Generic;
using UnityEngine;

namespace Prototypes.FiveFirsts
{
    /// <summary> All that grows and does not walk, in one mesh. How high each thing hangs is what decides who can eat it </summary>
    public static class Flora
    {
        static List<Vector3> at, n;
        static List<Color> c;
        static List<Vector2> uv;
        static List<int> t;

        static void Tube(Vector3 a, Vector3 b, float ra, float rb, Color color, float sway = 0f)
        {
            Vector3 y = (b - a).normalized, x = Vector3.Cross(y, Mathf.Abs(y.z) < 0.9f ? Vector3.forward : Vector3.right).normalized, z = Vector3.Cross(x, y);
            int first = at.Count;
            const int N = 6;
            for (int k = 0; k <= N; k++)
            {
                float w = k * 2f * Mathf.PI / N;
                var d = x * Mathf.Cos(w) + z * Mathf.Sin(w);
                Put(a + d * ra, d, color, sway * 0.5f); Put(b + d * rb, d, color, sway);
                if (k == N) break;
                int i = first + 2 * k;
                t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i + 2); t.Add(i + 1); t.Add(i + 3);
            }
        }

        static void Put(Vector3 p, Vector3 normal, Color color, float sway) { at.Add(p); n.Add(normal); c.Add(color); uv.Add(new Vector2(0f, sway)); }

        static void Leaf(Vector3 root, Vector3 tip, float wide, Color low, Color high, float sway, float droop)
        {
            Vector3 along = tip - root, side = Vector3.Cross(along, Vector3.up).normalized * wide, mid = root + along * 0.5f + Vector3.up * droop, up = Vector3.Cross(side, along).normalized;
            if (up.y < 0f) up = -up;
            int i = at.Count;
            Put(root, up, low, 0f); Put(mid - side, (up - side.normalized * 0.3f).normalized, high, sway * 0.5f); Put(mid + side, (up + side.normalized * 0.3f).normalized, high, sway * 0.5f); Put(tip, up, high, sway);
            t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i + 1); t.Add(i + 3); t.Add(i + 2);
        }

        static void Cap(Vector3 centre, float r, float h, Color top, Color under)
        {
            int first = at.Count;
            const int N = 12;
            Put(centre + Vector3.up * h, Vector3.up, top, 0.6f);
            Put(centre + Vector3.up * h * 0.25f, Vector3.down, under, 0.6f);
            for (int k = 0; k <= N; k++)
            {
                float w = k * 2f * Mathf.PI / N;
                var d = new Vector3(Mathf.Cos(w), 0f, Mathf.Sin(w));
                Put(centre + d * r * 0.65f + Vector3.up * h * 0.72f, (d * 0.6f + Vector3.up).normalized, top, 0.6f);
                Put(centre + d * r, (d + Vector3.up * 0.4f).normalized, top, 0.6f);
                Put(centre + d * r, Vector3.down, under, 0.6f);
                if (k == N) break;
                int i = first + 2 + 3 * k;
                t.Add(first); t.Add(i); t.Add(i + 3);
                t.Add(i); t.Add(i + 1); t.Add(i + 3); t.Add(i + 3); t.Add(i + 1); t.Add(i + 4);
                t.Add(first + 1); t.Add(i + 5); t.Add(i + 2);
            }
        }

        static Color H(float h, float s, float v) => Color.HSVToRGB(h, s, v).linear;

        public static Mesh Make(Game game, out List<(Vector3 at, float r, Color color, Plant of)> fruits)
        {
            at = new List<Vector3>(); n = new List<Vector3>(); c = new List<Color>(); uv = new List<Vector2>(); t = new List<int>();
            fruits = new List<(Vector3, float, Color, Plant)>();
            var dice = new Dice(5);
            foreach (var p in game.Island.Plants)
            {
                var foot = new Vector3(p.X, 0f, p.Y);
                float turn = dice.Next() * 6.28f;
                if (p.Great)
                {
                    Color bark = H(0.06f, 0.45f, 0.42f), deep = H(0.05f, 0.5f, 0.3f);
                    for (int k = 0; k < 7; k++) { float w = k * 0.9f; var d = new Vector3(Mathf.Cos(w), 0f, Mathf.Sin(w)); Tube(foot + d * 1.7f, foot + d * 0.35f + Vector3.up * 1.6f, 0.12f, 0.35f, deep); }
                    Tube(foot, foot + Vector3.up * 6.6f, 0.75f, 0.42f, bark);
                    for (int k = 0; k < 6; k++)
                    {
                        float w = k * 1.047f + 0.3f; var d = new Vector3(Mathf.Cos(w), 0f, Mathf.Sin(w));
                        Tube(foot + Vector3.up * 5.6f, foot + d * 2.5f + Vector3.up * 7.2f, 0.25f, 0.12f, bark);
                        Cap(foot + d * 2.6f + Vector3.up * 7f, 2f, 0.9f, H(0.47f + 0.02f * k, 0.6f, 0.5f), H(0.42f, 0.5f, 0.3f));
                        var hang = foot + d * 1.35f;
                        Tube(hang + Vector3.up * 6.3f, hang + Vector3.up * (p.Height + 0.25f), 0.03f, 0.02f, deep);
                        fruits.Add((hang + Vector3.up * p.Height, 0.26f, new Color(1f, 0.72f, 0.2f), p));
                    }
                    Cap(foot + Vector3.up * 7.6f, 2.4f, 1.3f, H(0.45f, 0.6f, 0.58f), H(0.42f, 0.5f, 0.3f));
                    continue;
                }
                float hue = dice.Next();
                if (p.Height < 0.95f)
                {
                    // A tuft, with berries among the leaves
                    Color low = H(0.38f + 0.06f * hue, 0.65f, 0.25f), high = H(0.24f + 0.12f * hue, 0.6f, 0.62f);
                    for (int k = 0; k < 9; k++)
                    {
                        float w = turn + k * 0.7f, r = 0.25f + 0.3f * dice.Next(), h = p.Height * (0.7f + 0.6f * dice.Next()) + 0.12f;
                        Leaf(foot, foot + new Vector3(Mathf.Cos(w) * r, h, Mathf.Sin(w) * r), 0.09f, low, high, 0.6f, h * 0.12f);
                    }
                    for (int k = 0; k < 3; k++) { float w = turn + k * 2.1f; fruits.Add((foot + new Vector3(Mathf.Cos(w) * 0.17f, p.Height * (0.75f + 0.12f * k), Mathf.Sin(w) * 0.17f), 0.085f, new Color(0.93f, 0.3f, 0.36f), p)); }
                }
                else
                {
                    // A stalk with an umbrella, and what hangs from it
                    Color stalk = H(0.09f, 0.3f, 0.55f), top = H(hue < 0.5f ? 0.02f + 0.06f * hue : 0.48f + 0.06f * hue, 0.6f, 0.68f);
                    var lean = new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn)) * (0.1f * p.Height);
                    Vector3 knee = foot + lean * 0.2f + Vector3.up * p.Height * 0.55f, crown = foot + lean + Vector3.up * (p.Height + 0.3f);
                    float r = 0.45f + 0.16f * p.Height;
                    Tube(foot, knee, 0.06f + 0.03f * p.Height, 0.05f + 0.015f * p.Height, stalk);
                    Tube(knee, crown, 0.05f + 0.015f * p.Height, 0.04f, stalk, 0.6f);
                    Cap(crown, r, 0.18f + 0.09f * p.Height, top, H(0.1f, 0.35f, 0.45f));
                    for (int k = 0; k < 4; k++) { float w = turn + k * 1.57f; fruits.Add((crown + new Vector3(Mathf.Cos(w) * r * 0.62f, -0.12f - 0.12f * (k % 2), Mathf.Sin(w) * r * 0.62f), 0.1f, new Color(0.98f, 0.62f, 0.25f), p)); }
                }
            }
            // Grass, stones and shells, that nobody eats
            for (int k = 0; k < 2600; k++)
            {
                float a = dice.Next() * 6.28f, r = 41.5f * Mathf.Sqrt(dice.Next());
                var foot = new Vector3(r * Mathf.Cos(a), 0f, r * Mathf.Sin(a));
                if (Game.Home(foot.x, foot.z)) continue;
                Color low = H(0.36f, 0.6f, 0.26f), high = H(0.2f + 0.1f * dice.Next(), 0.55f, 0.5f);
                for (int b = 0; b < 3; b++)
                {
                    float w = a + b * 2.1f;
                    int i = at.Count;
                    Vector3 d = new Vector3(Mathf.Cos(w), 0f, Mathf.Sin(w)), side = new Vector3(-d.z, 0f, d.x) * 0.035f, root = foot + d * 0.06f;
                    Put(root - side, Vector3.up, low, 0f); Put(root + side, Vector3.up, low, 0f); Put(root + d * 0.09f + Vector3.up * (0.14f + 0.16f * dice.Next()), Vector3.up, high, 0.6f);
                    t.Add(i); t.Add(i + 2); t.Add(i + 1);
                }
            }
            for (int k = 0; k < 60; k++)
            {
                float a = dice.Next() * 6.28f, r = 30f + 15.4f * Mathf.Sqrt(dice.Next()), size = 0.15f + 0.45f * dice.Next() * dice.Next();
                Cap(new Vector3(r * Mathf.Cos(a), -0.05f, r * Mathf.Sin(a)), size, size * (0.6f + 0.5f * dice.Next()), H(0.08f, 0.12f, 0.42f + 0.2f * dice.Next()), H(0.08f, 0.1f, 0.2f));
            }
            // The nest
            for (int k = 0; k < 46; k++)
            {
                float a = k * 0.137f * 2f, r = 2f + 0.25f * dice.Bell(), b = a + 0.35f;
                Tube(new Vector3(Game.NestX + r * Mathf.Cos(a), 0.08f + 0.12f * dice.Next(), Game.NestY + r * Mathf.Sin(a)), new Vector3(Game.NestX + (r + 0.2f) * Mathf.Cos(b), 0.12f + 0.25f * dice.Next(), Game.NestY + (r + 0.2f) * Mathf.Sin(b)), 0.045f, 0.03f, H(0.08f + 0.03f * dice.Next(), 0.45f, 0.4f + 0.25f * dice.Next()));
            }
            // A great shell on the islet, to be seen from the beach
            for (int k = 0; k < 13; k++)
            {
                float a = Mathf.PI * k / 12f;
                var root = new Vector3(Island.IsletX + 1.2f, 0.1f, Island.IsletY + 1.2f);
                var dir = new Vector3(Mathf.Cos(a) * 0.7f, Mathf.Sin(a), -Mathf.Cos(a) * 0.7f);
                Tube(root, root + dir * (2.4f + 0.5f * Mathf.Sin(a)), 0.12f, 0.36f, k % 2 == 0 ? H(0.03f, 0.35f, 0.9f) : H(0.08f, 0.15f, 0.97f));
            }
            var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(at); mesh.SetNormals(n); mesh.SetColors(c); mesh.SetUVs(0, uv); mesh.SetTriangles(t, 0);
            return mesh;
        }
    }
}
