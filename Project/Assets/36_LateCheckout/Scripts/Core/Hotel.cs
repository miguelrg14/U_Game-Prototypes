// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;

namespace Prototypes.LateCheckout
{
    public enum Item { Spoon, Fork, Soap, Poker, Cord, Sheet, Umbrella, Lamp, Uniform, Candle, Novel, Crowbar, Mould, Key, Glider }
    public enum Zone { None, UpperHall, LowerHall, MiddleHall, Dining, Kitchen, Theatre, Terrace, Room1, Room2, Room3, Room4, Room5, Room6, Cellar, Library, Lobby, Office, Laundry }
    public enum Kind { Drawer, Chest, KeyBoard, Grille, FrontDoor, Railing }

    public sealed class Fixture
    {
        public Kind Kind;
        public int X, Y;
        public Zone Zone;
        public readonly List<Item> Inside = new List<Item>();
        public float Work, Needs = 1.6f; // seconds on it, seconds it takes
        public bool Known; // somebody has looked in it
    }

    /// <summary>
    ///     One floor of a hotel, in squares of a metre. Doors swing shut, so nobody sees through one; furniture is in the way of feet but not
    ///     of eyes. What the drawers hold moves with the seed, always so that every way out can be put together
    /// </summary>
    public sealed class Hotel
    {
        public const int Wide = 44, Tall = 28;
        public const byte Wall = 0, Floor = 1, Door = 2, Low = 3;
        public const Zone Yours = Zone.Room2;

        struct Area { public Zone Zone; public int X0, Y0, X1, Y1; }

        static readonly Area[] areas =
        {
            A(Zone.UpperHall, 1, 17, 42, 18), A(Zone.LowerHall, 1, 7, 42, 8), A(Zone.MiddleHall, 19, 9, 21, 16), A(Zone.MiddleHall, 41, 9, 42, 16),
            A(Zone.Dining, 1, 20, 14, 26), A(Zone.Kitchen, 16, 20, 22, 26), A(Zone.Theatre, 24, 20, 34, 26), A(Zone.Terrace, 36, 20, 42, 26),
            A(Zone.Room1, 1, 10, 5, 15), A(Zone.Room2, 7, 10, 11, 15), A(Zone.Room3, 13, 10, 17, 15), A(Zone.Room4, 23, 10, 27, 15), A(Zone.Room5, 29, 10, 33, 15), A(Zone.Room6, 35, 10, 39, 15),
            A(Zone.Cellar, 1, 1, 7, 5), A(Zone.Library, 9, 1, 16, 5), A(Zone.Lobby, 18, 1, 26, 5), A(Zone.Office, 28, 1, 34, 5), A(Zone.Laundry, 36, 1, 42, 5),
        };
        static Area A(Zone z, int x0, int y0, int x1, int y1) => new Area { Zone = z, X0 = x0, Y0 = y0, X1 = x1, Y1 = y1 };

        static readonly int[,] doors =
        {
            { 6, 19 }, { 11, 19 }, { 19, 19 }, { 15, 23 }, { 29, 19 }, { 39, 19 }, { 35, 23 },
            { 3, 9 }, { 9, 9 }, { 15, 9 }, { 25, 9 }, { 31, 9 }, { 37, 9 },
            { 4, 6 }, { 12, 6 }, { 21, 6 }, { 22, 6 }, { 23, 6 }, { 31, 6 }, { 39, 6 }, { 27, 3 },
        };

        // Tables, beds, counters: x, y, wide, tall
        static readonly int[,] furniture =
        {
            { 3, 22, 3, 1 }, { 8, 22, 3, 1 }, { 3, 25, 3, 1 }, { 8, 25, 3, 1 }, { 18, 23, 3, 1 },
            { 26, 21, 7, 1 }, { 26, 23, 7, 1 }, { 38, 22, 2, 1 }, { 40, 25, 2, 1 },
            { 1, 14, 2, 2 }, { 7, 14, 2, 2 }, { 13, 14, 2, 2 }, { 23, 14, 2, 2 }, { 29, 14, 2, 2 }, { 35, 14, 2, 2 },
            { 5, 2, 2, 1 }, { 11, 3, 3, 1 }, { 19, 2, 2, 1 }, { 30, 3, 3, 1 }, { 37, 3, 4, 1 },
        };

        public readonly byte[] Cells = new byte[Wide * Tall];
        public readonly Zone[] Zones = new Zone[Wide * Tall];
        public readonly List<Fixture> Fixtures = new List<Fixture>();
        readonly Dictionary<int, short[]> fields = new Dictionary<int, short[]>();

        public Hotel(int seed)
        {
            foreach (var a in areas)
                for (int y = a.Y0; y <= a.Y1; y++) for (int x = a.X0; x <= a.X1; x++) { Cells[x + Wide * y] = Floor; Zones[x + Wide * y] = a.Zone; }
            for (int k = 0; k < doors.GetLength(0); k++) Cells[doors[k, 0] + Wide * doors[k, 1]] = Door;
            for (int k = 0; k < furniture.GetLength(0); k++)
                for (int y = 0; y < furniture[k, 3]; y++) for (int x = 0; x < furniture[k, 2]; x++) Cells[furniture[k, 0] + x + Wide * (furniture[k, 1] + y)] = Low;
            // Doors belong to the room behind them
            for (int k = 0; k < doors.GetLength(0); k++)
            {
                int x = doors[k, 0], y = doors[k, 1];
                Zone up = At(x, y + 1), down = At(x, y - 1);
                Zones[x + Wide * y] = up == Zone.None ? At(x + 1, y) : up == Zone.LowerHall || up == Zone.UpperHall ? down : up;
            }
            Fixture F(Kind kind, int x, int y, float needs = 1.6f)
            {
                var f = new Fixture { Kind = kind, X = x, Y = y, Zone = At(x, y), Needs = needs };
                if (kind == Kind.Drawer || kind == Kind.Chest) Cells[x + Wide * y] = Low;
                Fixtures.Add(f);
                return f;
            }
            F(Kind.Chest, 11, 15);
            F(Kind.KeyBoard, 28, 5, 2.5f);
            F(Kind.Grille, 1, 3, 36f);
            F(Kind.FrontDoor, 24, 1, 2f);
            F(Kind.Railing, 42, 24, 3f);
            Fixture dining1 = F(Kind.Drawer, 1, 26), dining2 = F(Kind.Drawer, 14, 26), kitchen1 = F(Kind.Drawer, 16, 26), kitchen2 = F(Kind.Drawer, 22, 22), theatre1 = F(Kind.Drawer, 24, 26), theatre2 = F(Kind.Drawer, 34, 26),
                    room1 = F(Kind.Drawer, 5, 15), room3 = F(Kind.Drawer, 17, 15), room4 = F(Kind.Drawer, 27, 15), room5 = F(Kind.Drawer, 33, 15), room6 = F(Kind.Drawer, 39, 15),
                    cellar = F(Kind.Drawer, 7, 5), library1 = F(Kind.Drawer, 9, 5), library2 = F(Kind.Drawer, 16, 1), lobby = F(Kind.Drawer, 26, 5), office = F(Kind.Drawer, 34, 1), laundry1 = F(Kind.Drawer, 42, 5), laundry2 = F(Kind.Drawer, 36, 1);
            var r = new Random(seed);
            void Put(Item i, params Fixture[] where) => where[r.Next(where.Length)].Inside.Add(i);
            Put(Item.Spoon, dining1, dining2);
            Put(Item.Fork, dining1, dining2, kitchen1);
            Put(Item.Soap, room1, room3, room5);
            Put(Item.Poker, library1, library2);
            Put(Item.Cord, theatre1, theatre2);
            Put(Item.Cord, room4, room6, library2);
            Put(Item.Sheet, laundry1, laundry2);
            Put(Item.Umbrella, lobby, library1);
            Put(Item.Lamp, kitchen1, kitchen2, cellar);
            Put(Item.Uniform, laundry1, laundry2);
            Put(Item.Candle, room1, room4, office);
            Put(Item.Novel, library1, library2, room6);
        }

        public Zone At(int x, int y) => x < 0 || y < 0 || x >= Wide || y >= Tall ? Zone.None : Zones[x + Wide * y];
        public byte this[int x, int y] => x < 0 || y < 0 || x >= Wide || y >= Tall ? Wall : Cells[x + Wide * y];
        public bool Walk(int x, int y) { byte c = this[x, y]; return c == Floor || c == Door; }
        public static bool Staff(Zone z) => z == Zone.Kitchen || z == Zone.Cellar || z == Zone.Office || z == Zone.Laundry;
        public static bool Bedroom(Zone z) => z >= Zone.Room1 && z <= Zone.Room6;

        /// <summary> Steps to a square from everywhere, worked out once </summary>
        public short[] To(int cell)
        {
            if (fields.TryGetValue(cell, out var d)) return d;
            d = new short[Wide * Tall];
            for (int i = 0; i < d.Length; i++) d[i] = short.MaxValue;
            var queue = new Queue<int>();
            d[cell] = 0;
            queue.Enqueue(cell);
            while (queue.Count > 0)
            {
                int at = queue.Dequeue(), x = at % Wide, y = at / Wide;
                for (int k = 0; k < 4; k++)
                {
                    int nx = x + Dx[k], ny = y + Dy[k];
                    if (!Walk(nx, ny) || d[nx + Wide * ny] != short.MaxValue) continue;
                    d[nx + Wide * ny] = (short)(d[at] + 1);
                    queue.Enqueue(nx + Wide * ny);
                }
            }
            return fields[cell] = d;
        }

        public static readonly int[] Dx = { 1, -1, 0, 0 }, Dy = { 0, 0, 1, -1 };

        /// <summary> Nothing but floor and furniture between two points. A door hides what is behind it, unless one stands in it </summary>
        public bool Sees(float ax, float ay, float bx, float by)
        {
            int x = (int)ax, y = (int)ay, ex = (int)bx, ey = (int)by, sx = x, sy = y;
            float dx = bx - ax, dy = by - ay;
            int tx = dx > 0 ? 1 : -1, ty = dy > 0 ? 1 : -1;
            float ix = Math.Abs(dx) < 1e-6f ? 1e9f : 1f / Math.Abs(dx), iy = Math.Abs(dy) < 1e-6f ? 1e9f : 1f / Math.Abs(dy);
            float nx = (dx > 0 ? x + 1 - ax : ax - x) * ix, ny = (dy > 0 ? y + 1 - ay : ay - y) * iy;
            for (int k = 0; k < 64; k++)
            {
                byte c = this[x, y];
                if (c == Wall || c == Door && (x != sx || y != sy) && (x != ex || y != ey)) return false;
                if (x == ex && y == ey) return true;
                if (nx < ny) { x += tx; nx += ix; } else { y += ty; ny += iy; }
            }
            return false;
        }
    }
}
