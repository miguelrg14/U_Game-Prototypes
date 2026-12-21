// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Prototypes.Shared;

namespace Prototypes.RuinsQuest
{
    public enum RoomKind { Start, Hall, Climb, Crate, Guarded, Relic }

    public sealed class Room
    {
        public int X, Z, Zone, Depth, Key = -1, Guards;
        public RoomKind Kind = RoomKind.Hall;
        public readonly List<Door> Doors = new List<Door>();
        public Vector2Int KeyAt, Crate, CrateHome, Plate;
        public bool Pressed;

        public Vector2Int Corner => new Vector2Int(X * Ruins.Pitch + 1, Z * Ruins.Pitch + 1); // the first cell inside
        public Vector2Int Middle => Corner + Vector2Int.one * (Ruins.Inner / 2);
        public bool Has(Vector2Int c) => c.x >= Corner.x && c.y >= Corner.y && c.x < Corner.x + Ruins.Inner && c.y < Corner.y + Ruins.Inner;
    }

    public sealed class Door
    {
        public Room A, B;
        public int Lock = -1; // the key it asks for
        public bool Open;
        public readonly Vector2Int[] Cells = new Vector2Int[3];
        public Vector3 Middle => new Vector3(Cells[1].x + 0.5f, 0f, Cells[1].y + 0.5f);
        public Room Other(Room r) => r == A ? B : A;
    }

    /// <summary>
    ///     A ruin of sixteen rooms with locked gates. A random tree joins the rooms; gates go on the way from the start to
    ///     the relic, and each key is hidden on the near side of its gate, so the ruin can always be finished
    /// </summary>
    public sealed class Ruins
    {
        public const int Across = 4, Pitch = 14, Inner = Pitch - 1, Size = Across * Pitch + 1, Keys = 3;
        public const float WallHeight = 5f, CrateHeight = 1.1f, CageHeight = 3f;

        public readonly int Seed;
        public readonly Room[] Rooms = new Room[Across * Across];
        public readonly List<Door> Doors = new List<Door>();
        public readonly Columns World = new Columns(Size, Size);
        public readonly float[,] Built = new float[Size, Size]; // without gates, crates or cages
        public readonly bool[,] Wall = new bool[Size, Size]; // cannot be climbed, however low the ruin has left it
        public Room Start, Relic;
        public readonly Room[] KeyRooms = new Room[Keys];

        public Ruins(int seed)
        {
            Seed = seed;
            var r = new System.Random(seed);
            while (!Plan(r)) { }
            Raise(r);
        }

        public Room RoomAt(Vector2Int c)
        {
            foreach (var r in Rooms)
                if (r.Has(c)) return r;
            return null;
        }

        // ───────────────────────────── Locks and keys ─────────────────────────────

        bool Plan(System.Random r)
        {
            Doors.Clear();
            for (int i = 0; i < Rooms.Length; i++) Rooms[i] = new Room { X = i % Across, Z = i / Across, Depth = -1 };
            Start = Rooms[r.Next(Across)];
            Start.Kind = RoomKind.Start;
            Start.Depth = 0;

            // A tree that prefers to go on from the newest room: long corridors with some branches
            var alive = new List<Room> { Start };
            while (alive.Count > 0)
            {
                var from = alive[r.NextDouble() < 0.7 ? alive.Count - 1 : r.Next(alive.Count)];
                var next = Beside(from).Where(n => n.Depth < 0).OrderBy(_ => r.Next()).FirstOrDefault();
                if (next == null)
                {
                    alive.Remove(from);
                    continue;
                }
                next.Depth = from.Depth + 1;
                Join(from, next);
                alive.Add(next);
            }

            // The relic at the far end, and three gates on the way to it
            Relic = Rooms.OrderByDescending(x => x.Depth).First();
            Relic.Kind = RoomKind.Relic;
            var way = new List<Door>();
            for (var at = Relic; at != Start;)
            {
                var back = at.Doors.First(d => d.Other(at).Depth < at.Depth);
                way.Add(back);
                at = back.Other(at);
            }
            way.Reverse();
            if (way.Count < Keys + 1) return false;
            var gates = Enumerable.Range(0, way.Count).OrderBy(_ => r.Next()).Take(Keys).OrderBy(i => i).ToArray();
            for (int k = 0; k < Keys; k++) way[gates[k]].Lock = k;

            // Zones: how many gates stand between the start and each room
            foreach (var room in Rooms.OrderBy(x => x.Depth))
                if (room != Start)
                {
                    var back = room.Doors.First(d => d.Other(room).Depth < room.Depth);
                    room.Zone = back.Other(room).Zone + (back.Lock >= 0 ? 1 : 0);
                }

            // Each key in the zone before its gate, as deep in it as possible, behind a different trial
            var trials = new[] { RoomKind.Climb, RoomKind.Crate, RoomKind.Guarded }.OrderBy(_ => r.Next()).ToArray();
            for (int k = 0; k < Keys; k++)
            {
                var gate = Doors.First(d => d.Lock == k);
                var room = Rooms.Where(x => x.Zone == k && x.Kind == RoomKind.Hall).OrderByDescending(x => x.Doors.Count == 1 ? 1 : 0).ThenByDescending(x => x.Depth).FirstOrDefault();
                if (room == null) return false;
                room.Kind = trials[k];
                room.Key = k;
                KeyRooms[k] = room;
            }

            // Ways round inside a zone never skip a gate
            foreach (var a in Rooms)
                foreach (var b in Beside(a))
                    if (Array.IndexOf(Rooms, a) < Array.IndexOf(Rooms, b) && a.Zone == b.Zone && a.Kind != RoomKind.Relic && b.Kind != RoomKind.Relic
                        && !a.Doors.Any(d => d.Other(a) == b) && r.NextDouble() < 0.3) Join(a, b);
            foreach (var room in Rooms)
                room.Guards = room.Kind == RoomKind.Guarded ? 3 : room.Kind == RoomKind.Relic ? 1 : room.Kind == RoomKind.Hall && r.NextDouble() < 0.6 ? r.Next(1, 3) : 0;
            return true;
        }

        IEnumerable<Room> Beside(Room r)
        {
            if (r.X > 0) yield return Rooms[r.Z * Across + r.X - 1];
            if (r.X < Across - 1) yield return Rooms[r.Z * Across + r.X + 1];
            if (r.Z > 0) yield return Rooms[(r.Z - 1) * Across + r.X];
            if (r.Z < Across - 1) yield return Rooms[(r.Z + 1) * Across + r.X];
        }

        void Join(Room a, Room b)
        {
            var d = new Door { A = a, B = b };
            for (int k = 0; k < 3; k++)
                d.Cells[k] = a.Z == b.Z
                    ? new Vector2Int(Mathf.Max(a.X, b.X) * Pitch, a.Z * Pitch + 1 + Inner / 2 - 1 + k)
                    : new Vector2Int(a.X * Pitch + 1 + Inner / 2 - 1 + k, Mathf.Max(a.Z, b.Z) * Pitch);
            a.Doors.Add(d);
            b.Doors.Add(d);
            Doors.Add(d);
        }

        // ───────────────────────────── Stone ─────────────────────────────

        void Raise(System.Random r)
        {
            for (int z = 0; z < Size; z++)
                for (int x = 0; x < Size; x++)
                    if (x % Pitch == 0 || z % Pitch == 0)
                    {
                        // Broken tops, except beside a gate
                        Built[x, z] = WallHeight + (r.NextDouble() < 0.3 ? -0.3f - (float)r.NextDouble() * 0.5f : 0f) + (x % Pitch == 0 && z % Pitch == 0 ? 0.8f : 0f);
                        Wall[x, z] = true;
                    }
            foreach (var d in Doors)
            {
                d.Open = d.Lock < 0;
                foreach (var c in d.Cells)
                {
                    Built[c.x, c.y] = 0f;
                    Wall[c.x, c.y] = false;
                }
            }
            foreach (var room in Rooms) Furnish(room, r);
            for (int z = 0; z < Size; z++)
                for (int x = 0; x < Size; x++) World[x, z] = Built[x, z];
            foreach (var d in Doors)
                if (!d.Open)
                    foreach (var c in d.Cells) World[c] = WallHeight;
            foreach (var room in Rooms.Where(x => x.Kind == RoomKind.Crate))
            {
                World[room.Crate] = CrateHeight;
                World[room.KeyAt] = CageHeight;
            }
        }

        void Fill(Room room, int x, int z, int w, int d, float h)
        {
            for (int j = z; j < z + d; j++)
                for (int i = x; i < x + w; i++) Built[room.Corner.x + i, room.Corner.y + j] = h;
        }

        void Furnish(Room room, System.Random r)
        {
            room.KeyAt = room.Middle;
            switch (room.Kind)
            {
                case RoomKind.Climb:
                    // Blocks to climb one after another, the key on the last
                    bool flip = r.Next(2) == 0;
                    Fill(room, flip ? 7 : 3, 4, 3, 2, 1.1f);
                    Fill(room, flip ? 3 : 7, 4, 3, 3, 2.7f);
                    Fill(room, 6, 4, 1, 2, 1.9f);
                    Fill(room, flip ? 3 : 7, 7, 3, 2, 3.4f);
                    room.KeyAt = room.Corner + new Vector2Int(flip ? 4 : 8, 7);
                    break;
                case RoomKind.Crate:
                    Puzzle(room, r);
                    break;
                case RoomKind.Relic:
                    foreach (var (x, z) in new[] { (2, 2), (2, 10), (10, 2), (10, 10) }) Fill(room, x, z, 1, 1, 3.6f);
                    break;
                case RoomKind.Start:
                    foreach (var (x, z) in new[] { (3, 3), (3, 9), (9, 3), (9, 9) }) Fill(room, x, z, 1, 1, 0.6f + (float)r.NextDouble() * 2.6f);
                    break;
                default:
                    int style = r.Next(3);
                    if (style == 0)
                        foreach (var (x, z) in new[] { (3, 3), (3, 9), (9, 3), (9, 9) }) Fill(room, x, z, 1, 1, r.NextDouble() < 0.3 ? 0.9f : 3.4f);
                    else if (style == 1)
                    {
                        Fill(room, 2, 3, 3, 1, 1f);
                        Fill(room, 8, 9, 3, 1, 1f);
                        Fill(room, 9, 2, 1, 3, 1.6f);
                    }
                    else Fill(room, 4, 4, 2, 2, 0.3f);
                    // Rubble in the corners
                    for (int k = 0; k < 5; k++)
                    {
                        int x = r.Next(Inner), z = r.Next(Inner);
                        if ((x < 3 || x > 9) && (z < 3 || z > 9) && Built[room.Corner.x + x, room.Corner.y + z] == 0f) Fill(room, x, z, 1, 1, 0.2f + (float)r.NextDouble() * 0.7f);
                    }
                    break;
            }
        }

        // ───────────────────────────── The crate and the plate ─────────────────────────────

        /// <summary> Throws in blocks, a crate and a plate until the shortest solution is long enough to need some thought </summary>
        void Puzzle(Room room, System.Random r)
        {
            for (int attempt = 0; ; attempt++)
            {
                Fill(room, 0, 0, Inner, Inner, 0f);
                for (int k = 0; k < 9; k++)
                {
                    int x = 1 + r.Next(Inner - 2), z = 1 + r.Next(Inner - 2);
                    if (Mathf.Abs(x - 6) > 1 && Mathf.Abs(z - 6) > 1) Fill(room, x, z, 1, 1, 2.8f);
                }
                Vector2Int Free()
                {
                    while (true)
                    {
                        var c = room.Corner + new Vector2Int(2 + r.Next(Inner - 4), 2 + r.Next(Inner - 4));
                        if (Built[c.x, c.y] == 0f) return c;
                    }
                }
                room.CrateHome = room.Crate = Free();
                room.Plate = Free();
                room.KeyAt = Free();
                if (room.Crate == room.Plate || room.KeyAt == room.Plate || room.KeyAt == room.Crate) continue;
                Built[room.KeyAt.x, room.KeyAt.y] = 1f; // the cage is in the way of crates while it is planned
                var pushes = Pushes(room, room.Middle);
                Built[room.KeyAt.x, room.KeyAt.y] = 0f;
                if (pushes == null) continue;
                int turns = 0;
                for (int i = 1; i < pushes.Count; i++)
                    if (pushes[i] != pushes[i - 1]) turns++;
                if (turns >= (attempt < 150 ? 3 : 1) && pushes.Count >= 5) return;
            }
        }

        static readonly Vector2Int[] Ways = { Vector2Int.right, Vector2Int.up, Vector2Int.left, Vector2Int.down };

        /// <summary> The directions to push the crate in, for the least walking, or null. Searches crate and pusher together </summary>
        public List<Vector2Int> Pushes(Room room, Vector2Int from)
        {
            const int N = Inner, States = N * N * N * N;
            bool Blocked(Vector2Int c) => (uint)c.x >= N || (uint)c.y >= N || Built[room.Corner.x + c.x, room.Corner.y + c.y] > 0.4f || !room.Pressed && World[room.Corner + c] >= CageHeight;
            int Code(Vector2Int crate, Vector2Int man) => ((crate.y * N + crate.x) * N + man.y) * N + man.x;
            var came = new int[States];
            var queue = new Queue<int>();
            Vector2Int start = room.Crate - room.Corner, goal = room.Plate - room.Corner, me = from - room.Corner;
            if (Blocked(me) || me == start) return null;
            int first = Code(start, me);
            came[first] = -1;
            queue.Enqueue(first);
            while (queue.Count > 0)
            {
                int s = queue.Dequeue();
                var man = new Vector2Int(s % N, s / N % N);
                var crate = new Vector2Int(s / (N * N) % N, s / (N * N * N));
                if (crate == goal)
                {
                    var pushes = new List<Vector2Int>();
                    for (int k = s; came[k] != -1; k = came[k] - 1)
                    {
                        int p = came[k] - 1;
                        var before = new Vector2Int(p / (N * N) % N, p / (N * N * N));
                        var after = new Vector2Int(k / (N * N) % N, k / (N * N * N));
                        if (before != after) pushes.Add(after - before);
                    }
                    pushes.Reverse();
                    return pushes;
                }
                foreach (var w in Ways)
                {
                    var step = man + w;
                    if (Blocked(step)) continue;
                    var box = crate;
                    if (step == crate)
                    {
                        box += w;
                        // Against a wall it could not be brought back
                        if (Blocked(box) || box != goal && (box.x == 0 || box.y == 0 || box.x == N - 1 || box.y == N - 1)) continue;
                    }
                    int t = Code(box, step);
                    if (came[t] != 0) continue;
                    came[t] = s + 1;
                    queue.Enqueue(t);
                }
            }
            return null;
        }
    }
}
