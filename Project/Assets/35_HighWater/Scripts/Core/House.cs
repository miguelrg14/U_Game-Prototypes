// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;

namespace Prototypes.HighWater
{
    public enum Thing { Water, Food, Medicine, Radio, Tools, Rope, Axe, Lamp, Map, Oars, Flares, Rod, Tarp, Blanket, Book, Guitar, Otto, Nana, Pip }

    public static class Things
    {
        public const int Many = 19;
        public const int Hands = 4;
        static readonly int[] slots = { 1, 1, 1, 2, 2, 1, 2, 1, 1, 2, 1, 2, 2, 1, 1, 2, 2, 2, 1 };
        public static readonly string[] Names = { "Water", "Food", "Medicine", "Radio", "Tools", "Rope", "Axe", "Lamp", "Map", "Oars", "Flares", "Rod", "Tarp", "Blankets", "Book", "Guitar", "Otto", "Nana", "Pip" };
        public static int Slots(Thing t) => slots[(int)t];
        public static bool Person(Thing t) => t >= Thing.Otto;
    }

    public struct Spot
    {
        public Thing Thing;
        public float X, Y;
    }

    /// <summary>
    ///     A ground floor of nine rooms, in squares of half a metre: walls that move with the seed, doors that always let you reach every room,
    ///     furniture along the walls and things on top of it. The ladder to the attic is in the middle one
    /// </summary>
    public sealed class House
    {
        public const int Wide = 46, Tall = 28;
        public const float Cell = 0.5f;
        public const byte Floor = 0, Wall = 1, Furniture = 2;
        static readonly string[] Rooms = { "Workshop", "Kitchen", "Pantry", "Study", "Hall", "Nursery", "Bathroom", "Parlour", "Bedroom" };

        public readonly byte[] Tiles = new byte[Wide * Tall];
        public readonly List<Spot> Spots = new List<Spot>();
        public readonly int[] Xs, Ys; // the walls, first and last included
        public readonly float LadderX, LadderY;
        public readonly int River; // which side the water comes from: 0 left, 1 right, 2 below, 3 above
        readonly Random random;

        public House(int seed)
        {
            random = new Random(seed);
            Xs = new[] { 0, 14 + random.Next(4), 28 + random.Next(4), Wide - 1 };
            Ys = new[] { 0, 8 + random.Next(3), 17 + random.Next(3), Tall - 1 };
            River = random.Next(4);
            foreach (int x in Xs) for (int y = 0; y < Tall; y++) Tiles[x + Wide * y] = Wall;
            foreach (int y in Ys) for (int x = 0; x < Wide; x++) Tiles[x + Wide * y] = Wall;
            Doors();
            LadderX = (Xs[1] + Xs[2] + 1) * 0.5f * Cell;
            LadderY = (Ys[1] + Ys[2] + 1) * 0.5f * Cell;
            Furnish();
        }

        public static string RoomName(int room) => Rooms[room];

        public (int x0, int y0, int x1, int y1) Room(int room) => (Xs[room % 3] + 1, Ys[room / 3] + 1, Xs[room % 3 + 1] - 1, Ys[room / 3 + 1] - 1);

        public byte this[int x, int y] => x < 0 || y < 0 || x >= Wide || y >= Tall ? Wall : Tiles[x + Wide * y];

        void Doors()
        {
            // Every room gets joined, in a random order; then three more doors, so there is more than one way round
            var links = new List<(int a, int b)>();
            for (int r = 0; r < 9; r++)
            {
                if (r % 3 < 2) links.Add((r, r + 1));
                if (r < 6) links.Add((r, r + 3));
            }
            for (int i = links.Count - 1; i > 0; i--) { int j = random.Next(i + 1); (links[i], links[j]) = (links[j], links[i]); }
            var group = new int[9];
            for (int r = 0; r < 9; r++) group[r] = r;
            int extra = 3;
            foreach (var (a, b) in links)
            {
                bool joined = group[a] == group[b];
                if (joined && extra-- <= 0) continue;
                int from = group[b], to = group[a];
                for (int r = 0; r < 9; r++) if (group[r] == from) group[r] = to;
                var ra = Room(a);
                if (b == a + 1)
                {
                    int y = ra.y0 + 1 + random.Next(Math.Max(1, ra.y1 - ra.y0 - 3));
                    for (int k = 0; k < 3; k++) Tiles[Xs[a % 3 + 1] + Wide * (y + k)] = Floor;
                }
                else
                {
                    int x = ra.x0 + 1 + random.Next(Math.Max(1, ra.x1 - ra.x0 - 3));
                    for (int k = 0; k < 3; k++) Tiles[x + k + Wide * Ys[a / 3 + 1]] = Floor;
                }
            }
        }

        bool Free(int x, int y, int w, int h)
        {
            for (int j = -2; j < h + 2; j++)
                for (int i = -2; i < w + 2; i++)
                {
                    bool inside = i >= 0 && j >= 0 && i < w && j < h;
                    byte t = this[x + i, y + j];
                    if (inside && t != Floor || !inside && t == Furniture) return false;
                    // Not in front of a door: a door is floor on the line of a wall
                    if (t == Floor && (Array.IndexOf(Xs, x + i) >= 0 || Array.IndexOf(Ys, y + j) >= 0)) return false;
                }
            return true;
        }

        void Furnish()
        {
            var tables = new List<(int x, int y, int w, int h, int room)>();
            for (int room = 0; room < 9; room++)
            {
                if (room == 4) continue;
                var r = Room(room);
                for (int tries = 0, placed = 0; tries < 90 && placed < 4; tries++)
                {
                    bool lies = random.Next(2) == 0;
                    int w = lies ? 3 + random.Next(2) : 2, h = lies ? 2 : 3;
                    int side = random.Next(5);
                    int x = side == 0 ? r.x0 : side == 1 ? r.x1 - w + 1 : r.x0 + random.Next(r.x1 - r.x0 - w + 2);
                    int y = side == 2 ? r.y0 : side == 3 ? r.y1 - h + 1 : r.y0 + random.Next(r.y1 - r.y0 - h + 2);
                    if (!Free(x, y, w, h)) continue;
                    for (int j = 0; j < h; j++) for (int i = 0; i < w; i++) Tiles[x + i + Wide * (y + j)] = Furniture;
                    tables.Add((x, y, w, h, room));
                    placed++;
                }
            }
            for (int i = tables.Count - 1; i > 0; i--) { int j = random.Next(i + 1); (tables[i], tables[j]) = (tables[j], tables[i]); }
            var things = new List<Thing>();
            for (int k = 0; k < 6; k++) { things.Add(Thing.Water); things.Add(Thing.Food); }
            for (var t = Thing.Medicine; t <= Thing.Guitar; t++) things.Add(t);
            for (int k = 0; k < things.Count; k++)
            {
                var (x, y, w, h, _) = tables[k % tables.Count];
                float off = k < tables.Count ? -0.25f : 0.3f;
                Spots.Add(new Spot { Thing = things[k], X = (x + w * 0.5f + (w > h ? off * 1.6f : 0f)) * Cell, Y = (y + h * 0.5f + (w > h ? 0f : off * 1.6f)) * Cell });
            }
            // The family, each in some room, standing on the floor
            var rooms = new List<int> { 0, 1, 2, 3, 5, 6, 7, 8 };
            for (var t = Thing.Otto; t <= Thing.Pip; t++)
            {
                int at = random.Next(rooms.Count), room = rooms[at];
                rooms.RemoveAt(at);
                var r = Room(room);
                int x, y;
                do { x = r.x0 + random.Next(r.x1 - r.x0 + 1); y = r.y0 + random.Next(r.y1 - r.y0 + 1); } while (this[x, y] != Floor);
                Spots.Add(new Spot { Thing = t, X = (x + 0.5f) * Cell, Y = (y + 0.5f) * Cell });
            }
        }

        /// <summary> Metres to walk from everywhere to a point, going round walls and furniture. The point itself may be on a table </summary>
        public float[] Distances(float x, float y)
        {
            var d = new float[Wide * Tall];
            for (int i = 0; i < d.Length; i++) d[i] = float.MaxValue;
            var heap = new SortedSet<(float, int)>();
            int cx = (int)(x / Cell), cy = (int)(y / Cell);
            for (int j = -3; j <= 3; j++)
                for (int i = -3; i <= 3; i++)
                {
                    if (this[cx + i, cy + j] != Floor) continue;
                    float dx = (cx + i + 0.5f) * Cell - x, dy = (cy + j + 0.5f) * Cell - y, far = (float)Math.Sqrt(dx * dx + dy * dy);
                    if (far > Dash.Reach || !Sees(cx + i, cy + j, x, y)) continue;
                    int at = cx + i + Wide * (cy + j);
                    d[at] = far;
                    heap.Add((far, at));
                }
            while (heap.Count > 0)
            {
                var (far, at) = heap.Min;
                heap.Remove(heap.Min);
                if (far > d[at]) continue;
                int ax = at % Wide, ay = at / Wide;
                for (int j = -1; j <= 1; j++)
                    for (int i = -1; i <= 1; i++)
                    {
                        if (i == 0 && j == 0 || this[ax + i, ay + j] != Floor) continue;
                        if (i != 0 && j != 0 && (this[ax + i, ay] != Floor || this[ax, ay + j] != Floor)) continue;
                        float to = far + (i != 0 && j != 0 ? 1.41421f : 1f) * Cell;
                        int next = ax + i + Wide * (ay + j);
                        if (to >= d[next]) continue;
                        d[next] = to;
                        heap.Add((to, next));
                    }
            }
            return d;
        }

        /// <summary> No wall between a square and a point </summary>
        public bool Sees(int cx, int cy, float x, float y) => Sees((cx + 0.5f) * Cell, (cy + 0.5f) * Cell, x, y);

        public bool Sees(float ax, float ay, float bx, float by)
        {
            for (int k = 1; k < 12; k++)
                if (this[(int)((ax + (bx - ax) * k / 12f) / Cell), (int)((ay + (by - ay) * k / 12f) / Cell)] == Wall) return false;
            return true;
        }
    }
}
