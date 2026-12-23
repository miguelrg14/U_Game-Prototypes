// Miguel Rodríguez Gallego
using UnityEngine;

namespace Prototypes.HomeMade
{
    public enum Show { Roof, Whole, Cutaway, Low }

    /// <summary> The walls and floors as meshes: what is seen, what stops the sun, and a small map of the light of the lamps on the floor </summary>
    public sealed class Shell
    {
        public const float Tall = 2.5f, Short = 0.32f, Half = 0.07f; public const int Margin = 2, Fine = 4;
        public static readonly Color[] Paints = { Rgb(0xF1E8D6), Rgb(0xEADBC0), Rgb(0xCFE0D8), Rgb(0xE9C9B4), Rgb(0xC5DDE6), Rgb(0xD9D3E6), Rgb(0xE9D9A8), Rgb(0xC0694B), Rgb(0xDCE9EC), Rgb(0x9C6B45) }, Floors = { Rgb(0x7FA653), Rgb(0xD0A06A), Rgb(0xE9E2D2), Rgb(0xBFD8DE), Rgb(0xC9A59A), Rgb(0x8C5E3C), Rgb(0xB7B1A4), Rgb(0x6F8796), Rgb(0xE6D3B0), Rgb(0x5E8C46) };
        public static readonly string[] PaintNames = { "Cream", "Sand", "Mint", "Peach", "Sky stripes", "Lilac stripes", "Straw", "Brick", "Tiles", "Panels" }, FloorNames = { "Lawn", "Boards", "Chequers", "Blue tiles", "Pink carpet", "Parquet", "Paving", "Grey carpet", "Light boards", "Clover" };
        static readonly Stuff[] OnWalls = { Stuff.Plain, Stuff.Plain, Stuff.Plain, Stuff.Plain, Stuff.Stripes, Stuff.Stripes, Stuff.Plain, Stuff.Brick, Stuff.WallTiles, Stuff.Panels }, OnFloors = { Stuff.Grass, Stuff.Boards, Stuff.Chequer, Stuff.Tiles, Stuff.Carpet, Stuff.Parquet, Stuff.Paving, Stuff.Carpet, Stuff.Boards, Stuff.Grass };
        static readonly Color White = Rgb(0xF6F3EC), Dark = Rgb(0x3C414B);
        static Color Rgb(int hex) => Shapes.Rgb(hex);

        readonly House house; readonly float ex, ey; readonly Show show;
        public readonly Shapes Seen = new Shapes(), Shadow = new Shapes(), Top = new Shapes();

        public static Vector3 World(float x, float y, float up = 0f) => new Vector3(x - House.Wide * 0.5f, up, y - House.Deep * 0.5f);
        public static Vector2 Plan(Vector3 p) => new Vector2(p.x + House.Wide * 0.5f, p.z + House.Deep * 0.5f);

        /// <param name="ex"> Which side the camera is on </param>
        public Shell(House house, float ex, float ey, Show show)
        {
            this.house = house; this.ex = ex; this.ey = ey; this.show = show; Floor();
            for (int x = 0; x < House.Wide; x++) for (int y = 0; y <= House.Deep; y++) if (house.Flat[x, y] != Edge.None) Raise(x, y, true);
            for (int x = 0; x <= House.Wide; x++) for (int y = 0; y < House.Deep; y++) if (house.Upright[x, y] != Edge.None) Raise(x, y, false);
            Posts(); Roof();
        }

        int Room(int x, int y) => House.Inside(x, y) ? house.RoomAt[x, y] : 0;

        /// <summary> A wall that hides a room behind it is cut. The ones at the back stay whole </summary>
        public static float HeightOf(House h, int x, int y, bool flat, float ex, float ey, Show show)
        {
            if (show <= Show.Whole) return Tall; if (show == Show.Low) return Short; int bx = flat ? x : ex > 0f ? x - 1 : x, by = flat ? ey > 0f ? y - 1 : y : y; return House.Inside(bx, by) && h.RoomAt[bx, by] > 0 ? Short : Tall;
        }

        void Floor()
        {
            for (int x = 0; x < House.Wide; x++) for (int y = 0; y < House.Deep; y++)
            {
                int f = house.Floor[x, y]; bool inside = house.RoomAt[x, y] > 0; if (f == 0 && !inside) continue; float up = OnFloors[f] == Stuff.Grass ? 0.004f : 0.02f; Seen.Of(OnFloors[f]).Face(World(x, y, up), World(x, y + 1, up), World(x + 1, y + 1, up), World(x + 1, y, up), Vector3.up, Floors[f]);
                if (inside) { Shadow.Face(World(x - 0.1f, y - 0.1f, Tall), World(x - 0.1f, y + 1.1f, Tall), World(x + 1.1f, y + 1.1f, Tall), World(x + 1.1f, y - 0.1f, Tall), Vector3.up, White); }
            }
        }

        void Raise(int x, int y, bool flat)
        {
            var what = house.At(x, y, flat); float tall = HeightOf(house, x, y, flat, ex, ey, show); int low = flat ? house.FlatLow[x, y] : house.UprightLow[x, y], high = flat ? house.FlatHigh[x, y] : house.UprightHigh[x, y];
            Vector3 along = flat ? Vector3.right : Vector3.forward, over = flat ? Vector3.forward : Vector3.right, from = World(x, y); Vector3 P(float s, float up, float t) => from + along * s + over * t + Vector3.up * up;
            void Solid(float s0, float s1, float y0, float y1)
            {
                Shadow.Face(P(s0, y0, 0f), P(s0, y1, 0f), P(s1, y1, 0f), P(s1, y0, 0f), over, White); float cut = Mathf.Min(y1, tall); if (cut <= y0) return;
                Seen.Of(OnWalls[low]).Face(P(s0, y0, -Half), P(s0, cut, -Half), P(s1, cut, -Half), P(s1, y0, -Half), -over, Paints[low]); Seen.Of(OnWalls[high]).Face(P(s0, y0, Half), P(s0, cut, Half), P(s1, cut, Half), P(s1, y0, Half), over, Paints[high]);
                bool section = cut >= tall - 0.001f; Seen.Of(section ? Stuff.Section : Stuff.Plain).Face(P(s0, cut, -Half), P(s0, cut, Half), P(s1, cut, Half), P(s1, cut, -Half), Vector3.up, section ? Dark : White); Seen.Of(Stuff.Plain);
                if (s0 > 0.01f) Seen.Face(P(s0, y0, -Half), P(s0, cut, -Half), P(s0, cut, Half), P(s0, y0, Half), -along, White); if (s1 < 0.99f) Seen.Face(P(s1, y0, -Half), P(s1, cut, -Half), P(s1, cut, Half), P(s1, y0, Half), along, White);
                if (y0 > 0.1f) Seen.Face(P(s0, y0, -Half), P(s0, y0, Half), P(s1, y0, Half), P(s1, y0, -Half), Vector3.down, White);
            }
            void Bar(float s, float up, float w, float h, float deep, Color c, float t = 0f) { if (up + 0.02f > tall) return; h = Mathf.Min(h, tall - up); var a = P(s, up + h / 2f, t); Seen.At(a.x, a.y, a.z, 0f, flat ? 0f : 90f).Box(w, h, deep, c, 0.012f); }
            if (what == Edge.Wall) { Solid(0f, 1f, 0f, Tall); Seen.Of(Stuff.Plain); Bar(0.5f, 0f, 1f, 0.09f, Half * 2f + 0.03f, White); return; }
            if (what == Edge.Window)
            {
                const float a = 0.1f, b = 0.9f, sill = 0.85f, head = 2.05f; Solid(0f, a, 0f, Tall); Solid(b, 1f, 0f, Tall); Solid(a, b, 0f, sill); Solid(a, b, head, Tall); Seen.Of(Stuff.Plain); Bar(0.5f, 0f, 1f, 0.09f, Half * 2f + 0.03f, White); if (tall < sill) return;
                Bar(0.5f, sill, 0.88f, 0.05f, 0.24f, White); Bar(0.5f, head - 0.05f, 0.8f, 0.05f, 0.1f, White); Bar(a + 0.025f, sill, 0.05f, head - sill, 0.1f, White); Bar(b - 0.025f, sill, 0.05f, head - sill, 0.1f, White); Bar(0.5f, sill, 0.035f, head - sill, 0.05f, White); Bar(0.5f, 1.45f, 0.8f, 0.035f, 0.05f, White);
                Seen.Of(Stuff.Glass).Face(P(a, sill, 0f), P(a, head, 0f), P(b, head, 0f), P(b, sill, 0f), over, White); Seen.Of(Stuff.Plain); return;
            }
            // A door stands ajar, towards the room it leads to
            const float l = 0.07f, r = 0.93f, lintel = 2.08f; Solid(0f, l, 0f, Tall); Solid(r, 1f, 0f, Tall); Solid(l, r, lintel, Tall); Seen.Of(Stuff.Plain); Bar(l, 0f, 0.05f, lintel, 0.2f, White); Bar(r, 0f, 0.05f, lintel, 0.2f, White); Bar(0.5f, lintel - 0.03f, 0.9f, 0.05f, 0.2f, White);
            int one = flat ? Room(x, y - 1) : Room(x - 1, y), other = Room(x, y); bool street = one == 0 || other == 0; float into = other > 0 && (one == 0 || house.Rooms[other].Area < house.Rooms[one].Area) ? 1f : -1f, leaf = Mathf.Min(2.02f, tall); var mid = P(l + 0.04f, leaf / 2f, into * (Half + 0.4f));
            Seen.Of(Stuff.Wood).At(mid.x, mid.y, mid.z, 0f, flat ? 0f : 90f).Box(0.05f, leaf, 0.8f, street ? Rgb(0xC4502F) : Rgb(0xEFE4CF), 0.015f); Seen.Of(Stuff.Plain); if (tall > 1.2f) { var k = P(l + 0.04f, 1f, into * (Half + 0.7f)); Seen.At(k.x, k.y, k.z).Ball(0.06f, 0.03f, 0.03f, Rgb(0xD9B45A), 8); }
            if (street) { var s = P(0.5f, 0.02f, -into * 0.42f); Seen.Of(Stuff.Carpet).At(s.x, s.y + 0.01f, s.z, 0f, flat ? 0f : 90f).Box(0.8f, 0.025f, 0.5f, Rgb(0x8A6B4A), 0.01f); Seen.Of(Stuff.Plain); }
        }

        /// <summary> Where walls meet there is a corner to fill </summary>
        void Posts()
        {
            for (int x = 0; x <= House.Wide; x++) for (int y = 0; y <= House.Deep; y++)
            {
                float tall = 0f; int n = 0, paint = 0; bool outer = false;
                void Look(int a, int b, bool flat) { if (a < 0 || b < 0 || (flat ? a >= House.Wide : b >= House.Deep) || house.At(a, b, flat) == Edge.None) return; n++; tall = Mathf.Max(tall, HeightOf(house, a, b, flat, ex, ey, show)); bool lo = (flat ? Room(a, b - 1) : Room(a - 1, b)) == 0, hi = Room(a, b) == 0; if (outer || !lo && !hi) return; outer = true; paint = flat ? lo ? house.FlatLow[a, b] : house.FlatHigh[a, b] : lo ? house.UprightLow[a, b] : house.UprightHigh[a, b]; }
                Look(x, y, true); Look(x - 1, y, true); Look(x, y, false); Look(x, y - 1, false); if (n == 0) continue; const float h = Half - 0.001f; Vector3 c = World(x, y); Seen.Of(OnWalls[paint]);
                foreach (var d in new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back }) { var s = new Vector3(d.z, 0f, -d.x) * h; var f = c + d * h; Seen.Face(f - s, f - s + Vector3.up * tall, f + s + Vector3.up * tall, f + s, d, Paints[paint]); }
                Seen.Of(Stuff.Section).Face(c + new Vector3(-h, tall, -h), c + new Vector3(-h, tall, h), c + new Vector3(h, tall, h), c + new Vector3(h, tall, -h), Vector3.up, Dark); Shadow.Face(c + new Vector3(-Half, 0f, -Half), c + new Vector3(-Half, Tall, -Half), c + new Vector3(Half, Tall, Half), c + new Vector3(Half, 0f, Half), Vector3.right, White);
            }
        }

        /// <summary> As high as it is far from the edge: that alone gives hips, ridges and valleys to any plan </summary>
        void Roof()
        {
            const int W = House.Wide * 2 + 4, D = House.Deep * 2 + 4; var on = new bool[W, D]; var far = new int[W + 1, D + 1]; bool any = false;
            for (int x = 0; x < W; x++) for (int y = 0; y < D; y++) for (int i = -1; i <= 1 && !on[x, y]; i++) for (int j = -1; j <= 1; j++) { int a = x + i - 2, b = y + j - 2; if (a >= 0 && b >= 0 && Room(a / 2, b / 2) > 0) { on[x, y] = any = true; break; } }
            if (!any) return; for (int x = 0; x <= W; x++) for (int y = 0; y <= D; y++) { bool all = x > 0 && y > 0 && x < W && y < D && on[x - 1, y - 1] && on[x, y - 1] && on[x - 1, y] && on[x, y]; far[x, y] = all ? 99 : 0; }
            for (int k = 0; k < 20; k++) for (int x = 1; x < W; x++) for (int y = 1; y < D; y++) if (far[x, y] > 0) { int low = 99; for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) low = Mathf.Min(low, far[x + i, y + j] + 1); far[x, y] = Mathf.Min(far[x, y], low); }
            Vector3 P(int x, int y) => World((x - 2) * 0.5f, (y - 2) * 0.5f, Tall - 0.12f + far[x, y] * 0.29f); Color red = Rgb(0xB5573C); Top.Of(Stuff.Roof);
            for (int x = 0; x < W; x++) for (int y = 0; y < D; y++)
            {
                if (!on[x, y]) continue; Vector3 a = P(x, y), b = P(x, y + 1), c = P(x + 1, y + 1), d = P(x + 1, y); void Tri(Vector3 p, Vector3 q, Vector3 r) { var n = Vector3.Cross(q - p, r - p).normalized; Top.Face(p, q, r, r, n.y < 0f ? -n : n, red); }
                if (far[x, y] != far[x + 1, y + 1]) { Tri(a, b, c); Tri(a, c, d); } else { Tri(a, b, d); Tri(b, c, d); }
                Top.Of(Stuff.Plain); void Eave(int i, int j, Vector3 p, Vector3 q) { int u = x + i, v = y + j; if (u >= 0 && v >= 0 && u < W && v < D && on[u, v]) return; Top.Face(p, p + Vector3.down * 0.12f, q + Vector3.down * 0.12f, q, new Vector3(i, 0f, j), White); } Eave(-1, 0, a, b); Eave(1, 0, d, c); Eave(0, -1, a, d); Eave(0, 1, b, c); Top.Of(Stuff.Roof);
            }
        }

        /// <summary> Red: lamps, stopped by walls. Green: under a roof. Blue: shade by walls and things. Alpha: how trodden </summary>
        public static void Light(House h, float[,] steps, Texture2D map, Color[] pixels)
        {
            int W = map.width, D = map.height; float most = 1f; if (steps != null) foreach (float s in steps) most = Mathf.Max(most, s); var lamps = h.Items.FindAll(i => i.Kind.Light > 0f);
            for (int v = 0; v < D; v++) for (int u = 0; u < W; u++)
            {
                float x = (u + 0.5f) / Fine - Margin, y = (v + 0.5f) / Fine - Margin; int cx = Mathf.FloorToInt(x), cy = Mathf.FloorToInt(y); bool on = House.Inside(cx, cy); float light = 0f, shade = 1f;
                foreach (var l in lamps) { float dx = x - l.Cx, dy = y - l.Cy, d = dx * dx + dy * dy; if (d < 64f && Sees(h, l.Cx, l.Cy, x, y)) light += l.Kind.Light * (1f - d / 64f) / (1f + d * 0.42f); }
                if (on)
                {
                    float fx = x - cx, fy = y - cy; void Near(Edge e, float d) { if (e != Edge.None) shade *= 1f - 0.42f * Mathf.Exp(-d * 4.5f); } Near(h.Upright[cx, cy], fx); Near(h.Upright[cx + 1, cy], 1f - fx); Near(h.Flat[cx, cy], fy); Near(h.Flat[cx, cy + 1], 1f - fy);
                    float item = 9f; for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) { int a = cx + i, b = cy + j; if (!House.Inside(a, b) || !h.Solid(a, b)) continue; float ox = Mathf.Max(0f, Mathf.Max(a + 0.08f - x, x - a - 0.92f)), oy = Mathf.Max(0f, Mathf.Max(b + 0.08f - y, y - b - 0.92f)); item = Mathf.Min(item, ox * ox + oy * oy); } shade *= 1f - 0.5f * Mathf.Exp(-Mathf.Sqrt(item) * 6f);
                }
                pixels[v * W + u] = new Color(light * 0.5f, on && h.RoomAt[cx, cy] > 0 ? 1f : 0f, shade, on && steps != null ? Mathf.Sqrt(steps[cx, cy] / most) : 0f);
            }
            map.SetPixels(pixels); map.Apply(false);
        }

        static bool Sees(House h, float x0, float y0, float x1, float y1)
        {
            float dx = x1 - x0, dy = y1 - y0; int a = Mathf.FloorToInt(Mathf.Min(x0, x1)) + 1, b = Mathf.CeilToInt(Mathf.Max(x0, x1)) - 1; for (int x = a; x <= b; x++) { int y = Mathf.FloorToInt(y0 + dy * (x - x0) / dx); if (x >= 0 && x <= House.Wide && y >= 0 && y < House.Deep && h.Upright[x, y] == Edge.Wall) return false; }
            a = Mathf.FloorToInt(Mathf.Min(y0, y1)) + 1; b = Mathf.CeilToInt(Mathf.Max(y0, y1)) - 1; for (int y = a; y <= b; y++) { int x = Mathf.FloorToInt(x0 + dx * (y - y0) / dy); if (y >= 0 && y <= House.Deep && x >= 0 && x < House.Wide && h.Flat[x, y] == Edge.Wall) return false; } return true;
        }
    }
}
