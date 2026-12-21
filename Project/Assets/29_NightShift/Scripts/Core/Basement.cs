// Miguel Rodríguez Gallego
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Prototypes.Shared;

namespace Prototypes.NightShift
{
    public enum Fitting { None, Wall, Shelf, Desk, Box, Locker, Rubble }

    /// <summary> The basement of an archive: sixteen rooms in a grid of corridors with several ways round, so that there is always somewhere to run </summary>
    public sealed class Basement
    {
        public const int Blocks = 4, Pitch = 10, Size = Blocks * Pitch + 4;
        public const float Ceiling = 3f;
        public const int Fuses = 4;

        public readonly int Seed;
        public readonly Columns World = new Columns(Size, Size);
        public readonly Fitting[,] Fittings = new Fitting[Size, Size];
        public readonly List<RectInt> Rooms = new List<RectInt>();
        /// <summary> Lockers to hide in, each with the cell in front of its door </summary>
        public readonly List<(Vector2Int at, Vector2Int front)> Lockers = new List<(Vector2Int, Vector2Int)>();
        public readonly List<Vector2Int> FuseAt = new List<Vector2Int>(), BatteryAt = new List<Vector2Int>(), CanAt = new List<Vector2Int>();
        public readonly List<Vector2Int> Lamps = new List<Vector2Int>(); // corridor crossings
        public Vector2Int Lift, Panel, Lair; // way in and out, fuse box, where the creature starts

        public Basement(int seed)
        {
            Seed = seed;
            var r = new System.Random(seed * 7919 + 13);
            for (int z = 0; z < Size; z++)
                for (int x = 0; x < Size; x++)
                {
                    int mx = (x + Pitch - 1) % Pitch, mz = (z + Pitch - 1) % Pitch;
                    bool edge = x == 0 || z == 0 || x == Size - 1 || z == Size - 1;
                    bool wall = mx >= 2 && mz >= 2 && (mx == 2 || mx == 9 || mz == 2 || mz == 9);
                    if (edge || wall) Put(x, z, Fitting.Wall, Ceiling);
                }
            for (int bz = 0; bz < Blocks; bz++)
                for (int bx = 0; bx < Blocks; bx++) Rooms.Add(new RectInt(bx * Pitch + 4, bz * Pitch + 4, 6, 6));
            foreach (var room in Rooms) OpenDoors(room, r);
            CloseCorridors(r);
            for (int bz = 0; bz <= Blocks; bz++)
                for (int bx = 0; bx <= Blocks; bx++) Lamps.Add(new Vector2Int(bx * Pitch + 1, bz * Pitch + 1));

            // In at one corner, the fuse box at the opposite one
            Lift = new Vector2Int(1, 1);
            var far = Rooms[Rooms.Count - 1];
            foreach (var room in Rooms) Furnish(room, r);
            Panel = Free(far, r);
            Lair = new Vector2Int(Size - 3, 1);

            var others = Rooms.Where(x => x.position != far.position && x.position != Rooms[0].position).OrderBy(_ => r.Next()).ToList();
            // Fuses in different quarters of the floor, the rest wherever
            var quarters = others.GroupBy(x => (x.x > Size / 2 ? 1 : 0) + (x.y > Size / 2 ? 2 : 0)).ToList();
            foreach (var q in quarters.Take(Fuses)) FuseAt.Add(Free(q.First(), r));
            while (FuseAt.Count < Fuses) FuseAt.Add(Free(others[r.Next(others.Count)], r));
            for (int k = 0; k < 4; k++) BatteryAt.Add(Free(others[k], r));
            for (int k = 0; k < 6; k++) CanAt.Add(Free(others[(k + 4) % others.Count], r));
        }

        void Put(int x, int z, Fitting f, float h)
        {
            Fittings[x, z] = f;
            World[x, z] = h;
        }

        public bool Open(Vector2Int c) => World[c] < 0.1f;

        static readonly Vector2Int[] Ways = { Vector2Int.right, Vector2Int.up, Vector2Int.left, Vector2Int.down };

        void OpenDoors(RectInt room, System.Random r)
        {
            int doors = r.NextDouble() < 0.2 ? 1 : r.NextDouble() < 0.7 ? 2 : 3;
            foreach (var w in Ways.OrderBy(_ => r.Next()).Take(doors))
            {
                int along = 1 + r.Next(4);
                var c = w.x != 0 ? new Vector2Int(w.x > 0 ? room.xMax : room.x - 1, room.y + along) : new Vector2Int(room.x + along, w.y > 0 ? room.yMax : room.y - 1);
                Put(c.x, c.y, Fitting.None, 0f);
            }
        }

        /// <summary> Blocks a few stretches of corridor with fallen shelves, as long as everything can still be reached </summary>
        void CloseCorridors(System.Random r)
        {
            for (int k = 0; k < 14; k++)
            {
                bool flat = r.Next(2) == 0;
                int line = 1 + r.Next(1, Blocks) * Pitch, along = 1 + r.Next(Blocks) * Pitch + 3 + r.Next(5);
                var cells = new[] { 0, 1 }.Select(i => flat ? new Vector2Int(along, line + i) : new Vector2Int(line + i, along)).ToArray();
                if (cells.Any(c => !Open(c))) continue;
                foreach (var c in cells) Put(c.x, c.y, Fitting.Rubble, 2.4f);
                if (!AllReached()) foreach (var c in cells) Put(c.x, c.y, Fitting.None, 0f);
            }
        }

        bool AllReached()
        {
            var d = Flood(new Vector2Int(1, 1));
            for (int z = 0; z < Size; z++)
                for (int x = 0; x < Size; x++)
                    if (World[x, z] < 0.1f && d[z * Size + x] < 0) return false;
            return true;
        }

        void Furnish(RectInt room, System.Random r)
        {
            void Try(int x, int z, Fitting f, float h)
            {
                int px = room.x + x, pz = room.y + z;
                if (!room.Contains(new Vector2Int(px, pz)) || World[px, pz] > 0f) return;
                // Never in a doorway's path
                foreach (var w in Ways)
                {
                    var c = new Vector2Int(px, pz) + w;
                    if (!room.Contains(c) && Open(c)) return;
                }
                Put(px, pz, f, h);
                if (!AllReached()) Put(px, pz, Fitting.None, 0f);
            }
            switch (r.Next(3))
            {
                case 0:
                    bool turned = r.Next(2) == 0;
                    for (int row = 1; row < 6; row += 3)
                        for (int k = 0; k < 6; k++)
                            if (k != 2 + row / 3) Try(turned ? row : k, turned ? k : row, Fitting.Shelf, 2.3f);
                    break;
                case 1:
                    for (int k = 0; k < 3; k++)
                    {
                        int x = r.Next(5), z = r.Next(6);
                        Try(x, z, Fitting.Desk, 0.85f);
                        Try(x + 1, z, Fitting.Desk, 0.85f);
                    }
                    break;
                default:
                    for (int k = 0; k < 7; k++) Try(r.Next(6), r.Next(6), Fitting.Box, r.NextDouble() < 0.5 ? 1f : 2f);
                    break;
            }
            if (r.NextDouble() > 0.75) return;
            // A locker against a wall, with its front clear
            for (int tries = 0; tries < 40; tries++)
            {
                var w = Ways[r.Next(4)];
                int along = r.Next(6);
                var c = w.x != 0 ? new Vector2Int(w.x > 0 ? room.xMax - 1 : room.x, room.y + along) : new Vector2Int(room.x + along, w.y > 0 ? room.yMax - 1 : room.y);
                if (!Open(c) || !Open(c - w) || Open(c + w)) continue;
                int before = Lockers.Count;
                Put(c.x, c.y, Fitting.Locker, 2.2f);
                if (AllReached()) Lockers.Add((c, c - w));
                else Put(c.x, c.y, Fitting.None, 0f);
                if (Lockers.Count > before) break;
            }
        }

        Vector2Int Free(RectInt room, System.Random r)
        {
            while (true)
            {
                var c = new Vector2Int(room.x + r.Next(6), room.y + r.Next(6));
                if (Open(c) && !FuseAt.Contains(c) && !BatteryAt.Contains(c) && !CanAt.Contains(c) && c != Panel && !Lockers.Exists(l => l.front == c)) return c;
            }
        }

        // ───────────────────────────── Distance on foot ─────────────────────────────

        readonly Queue<int> queue = new Queue<int>();

        /// <summary> Metres on foot from a cell to every other, or -1. Sound travels this way too: round corners, not through walls </summary>
        public int[] Flood(Vector2Int from, int[] into = null)
        {
            var d = into ?? new int[Size * Size];
            for (int i = 0; i < d.Length; i++) d[i] = -1;
            d[from.y * Size + from.x] = 0;
            queue.Clear();
            queue.Enqueue(from.y * Size + from.x);
            while (queue.Count > 0)
            {
                int i = queue.Dequeue(), x = i % Size, z = i / Size;
                foreach (var w in Ways)
                {
                    int nx = x + w.x, nz = z + w.y, j = nz * Size + nx;
                    if (World[nx, nz] > 0.1f || d[j] >= 0) continue;
                    d[j] = d[i] + 1;
                    queue.Enqueue(j);
                }
            }
            return d;
        }

        public static int Index(Vector2Int c) => c.y * Size + c.x;
        public static Vector2Int Cell(int i) => new Vector2Int(i % Size, i / Size);

        /// <summary> Where somebody in a locker counts as being, for whoever walks </summary>
        public Vector2Int Standing(Vector3 p)
        {
            var c = Columns.CellOf(p);
            foreach (var l in Lockers)
                if (l.at == c) return l.front;
            return c;
        }
    }
}
