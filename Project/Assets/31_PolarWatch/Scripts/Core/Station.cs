// Miguel Rodríguez Gallego
using System.Collections.Generic;
using UnityEngine;
using Prototypes.Shared;

namespace Prototypes.PolarWatch
{
    public enum Fitting { Snow, Floor, Wall, Hatch, Crate, Planter, Machine, Rack, Ice }

    /// <summary> A room of the station, with the camera that watches it </summary>
    public sealed class Room
    {
        public int Id;
        public string Name;
        public RectInt Area;
        public Vector3 Camera, Lamp;
        public Vector2Int Spot;
        public readonly List<int> Next = new List<int>();
        public Vector3 Centre => new Vector3(Area.center.x, 0f, Area.center.y);
    }

    /// <summary>
    ///     The polar station: a watch room with an airlock on three sides, and a ring of rooms round it. It is a graph for the
    ///     rules and a world of columns for the eyes, and the ways between rooms are walked over the second
    /// </summary>
    public sealed class Station
    {
        public const int Width = 31, Depth = 25, Watch = 0, West = 1, North = 2, East = 3, Rooms = 11;
        public const float Ceiling = 3f;

        public readonly Columns World = new Columns(Width, Depth);
        public readonly Fitting[,] Fittings = new Fitting[Width, Depth];
        public readonly Room[] Room = new Room[Rooms];
        /// <summary> The cell each hatch closes, by airlock: west, north, east </summary>
        public readonly Vector2Int[] Hatches = { new Vector2Int(12, 11), new Vector2Int(15, 14), new Vector2Int(18, 11) };
        /// <summary> Rooms walked through between two rooms, never through the watch room unless it is the end </summary>
        public readonly int[,] Steps = new int[Rooms, Rooms];
        readonly List<Vector3>[,] ways = new List<Vector3>[Rooms, Rooms];

        public Station()
        {
            Add(0, "Watch room", 13, 9, 5, 5);
            Add(1, "West airlock", 9, 10, 3, 3);
            Add(2, "North airlock", 14, 15, 3, 3);
            Add(3, "East airlock", 19, 10, 3, 3);
            Add(4, "Greenhouse", 2, 8, 6, 7);
            Add(5, "Drill hall", 23, 8, 6, 7);
            Add(6, "Radio room", 12, 19, 7, 4);
            Add(7, "Sled bay", 2, 17, 7, 6);
            Add(8, "Ice lab", 22, 17, 7, 6);
            Add(9, "Boiler room", 2, 1, 7, 5);
            Add(10, "Stores", 22, 1, 7, 5);

            for (int z = 0; z < Depth; z++)
                for (int x = 0; x < Width; x++) Put(x, z, Fitting.Snow, 0f);
            foreach (var r in Room)
                for (int z = r.Area.yMin - 1; z <= r.Area.yMax; z++)
                    for (int x = r.Area.xMin - 1; x <= r.Area.xMax; x++) Put(x, z, Fitting.Wall, Ceiling);
            foreach (var r in Room)
                foreach (var c in r.Area.allPositionsWithin) Put(c.x, c.y, Fitting.Floor, 0f);

            Join(1, 4, 8, 11, 8, 11);
            Join(3, 5, 22, 11, 22, 11);
            Join(2, 6, 15, 18, 15, 18);
            Join(4, 7, 4, 15, 5, 16);
            Join(5, 8, 25, 15, 26, 16);
            Join(6, 7, 9, 20, 11, 21);
            Join(6, 8, 19, 20, 21, 21);
            Join(4, 9, 4, 6, 5, 7);
            Join(5, 10, 25, 6, 26, 7);
            Join(9, 10, 9, 3, 21, 4);
            for (int k = 0; k < 3; k++)
            {
                Link(Watch, k + 1);
                Put(Hatches[k].x, Hatches[k].y, Fitting.Hatch, 0f);
            }
            Furnish();
            Measure();
        }

        void Add(int id, string name, int x, int z, int w, int d)
        {
            var r = Room[id] = new Room { Id = id, Name = name, Area = new RectInt(x, z, w, d), Spot = new Vector2Int(x + w / 2, z + d / 2) };
            // In the corner nearest the middle of the station, looking out over the room
            float cx = r.Area.center.x > Width / 2f ? x + 0.35f : x + w - 0.35f, cz = z + 0.35f;
            r.Camera = new Vector3(cx, 2.65f, cz);
            r.Lamp = new Vector3(r.Area.center.x, 2.7f, r.Area.center.y);
        }

        void Put(int x, int z, Fitting f, float height)
        {
            if (!World.Inside(x, z)) return;
            Fittings[x, z] = f;
            World[x, z] = height;
        }

        void Link(int a, int b)
        {
            Room[a].Next.Add(b);
            Room[b].Next.Add(a);
        }

        /// <summary> A passage of floor between two rooms, walled wherever it crosses the snow </summary>
        void Join(int a, int b, int x0, int z0, int x1, int z1)
        {
            Link(a, b);
            for (int z = z0 - 1; z <= z1 + 1; z++)
                for (int x = x0 - 1; x <= x1 + 1; x++)
                    if (Fittings[x, z] == Fitting.Snow) Put(x, z, Fitting.Wall, Ceiling);
            for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++) Put(x, z, Fitting.Floor, 0f);
        }

        void Furnish()
        {
            void Row(Fitting f, float height, params int[] cells)
            {
                for (int i = 0; i < cells.Length; i += 2) Put(cells[i], cells[i + 1], f, height);
            }
            Row(Fitting.Planter, 0.6f, 2, 8, 2, 9, 2, 10, 2, 12, 2, 13, 2, 14, 7, 13, 7, 14, 7, 8);
            Row(Fitting.Machine, 1.6f, 28, 10, 28, 11, 28, 12, 27, 11);
            Row(Fitting.Crate, 0.8f, 23, 14, 24, 14, 28, 8);
            Row(Fitting.Rack, 1.9f, 12, 22, 13, 22, 14, 22, 17, 22, 18, 22);
            Row(Fitting.Crate, 0.7f, 2, 22, 3, 22, 2, 21, 8, 17);
            Row(Fitting.Ice, 1.4f, 28, 19, 28, 20, 28, 21, 27, 22);
            Row(Fitting.Rack, 1.1f, 22, 22, 23, 22, 24, 22);
            Row(Fitting.Machine, 2.1f, 2, 2, 2, 3, 2, 4);
            Row(Fitting.Rack, 1.9f, 28, 1, 28, 2, 28, 4, 28, 5, 24, 1, 25, 1);
            Row(Fitting.Crate, 0.9f, 23, 5, 22, 5);
        }

        void Measure()
        {
            for (int from = 0; from < Rooms; from++)
            {
                for (int k = 0; k < Rooms; k++) Steps[from, k] = -1;
                Steps[from, from] = 0;
                var queue = new Queue<int>();
                queue.Enqueue(from);
                while (queue.Count > 0)
                {
                    int at = queue.Dequeue();
                    if (at == Watch && from != Watch) continue;
                    foreach (int n in Room[at].Next)
                    {
                        if (Steps[from, n] >= 0) continue;
                        Steps[from, n] = Steps[from, at] + 1;
                        queue.Enqueue(n);
                    }
                }
                foreach (int n in Room[from].Next)
                {
                    var cells = World.Path(Room[from].Spot, Room[n].Spot, (a, b) => World[b] > 0.1f ? float.PositiveInfinity : 0f);
                    var way = ways[from, n] = new List<Vector3>();
                    foreach (var c in cells) way.Add(World.Top(c));
                }
            }
        }

        /// <summary> Metres from the middle of a room to the middle of the next </summary>
        public float Length(int from, int to) => (ways[from, to].Count - 1) * 1f;

        /// <summary> Where somebody is after a share of the way between two rooms, and which way they face </summary>
        public Vector3 Along(int from, int to, float share, out Vector3 facing)
        {
            var way = ways[from, to];
            float at = Mathf.Clamp01(share) * (way.Count - 1);
            int i = Mathf.Min((int)at, way.Count - 2);
            facing = (way[i + 1] - way[i]).normalized;
            return Vector3.Lerp(way[i], way[i + 1], at - i);
        }

        public int RoomAt(Vector3 p)
        {
            var c = Columns.CellOf(p);
            foreach (var r in Room)
                if (r.Area.Contains(c)) return r.Id;
            return -1;
        }
    }
}
