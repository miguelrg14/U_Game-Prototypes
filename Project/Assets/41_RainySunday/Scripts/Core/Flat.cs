// Miguel Rodríguez Gallego
using System.Collections.Generic;
using UnityEngine;

namespace Prototypes.RainySunday
{
    public enum Room { Living, Kitchen, Hall, Kids, Parents, Bath }

    /// <summary> A rectangle of the plan with a height: a piece of wall or a thing on the floor </summary>
    public struct Slab
    {
        public float X0, Z0, X1, Z1, High;
        public Slab(float x0, float z0, float x1, float z1, float high) { X0 = x0; Z0 = z0; X1 = x1; Z1 = z1; High = high; }
        public Vector2 Middle => new Vector2((X0 + X1) * 0.5f, (Z0 + Z1) * 0.5f);
        public Vector2 Closest(Vector2 p) => new Vector2(Mathf.Clamp(p.x, X0, X1), Mathf.Clamp(p.y, Z0, Z1));
        public bool Holds(Vector2 p) => p.x >= X0 && p.x <= X1 && p.y >= Z0 && p.y <= Z1;

        /// <summary> True when the segment goes through </summary>
        public bool Cuts(Vector2 a, Vector2 b)
        {
            float from = 0f, to = 1f;
            for (int axis = 0; axis < 2; axis++)
            {
                float o = axis == 0 ? a.x : a.y, d = (axis == 0 ? b.x : b.y) - o, lo = axis == 0 ? X0 : Z0, hi = axis == 0 ? X1 : Z1;
                if (Mathf.Abs(d) < 1e-6f) { if (o < lo || o > hi) return false; continue; }
                float t0 = (lo - o) / d, t1 = (hi - o) / d; if (t0 > t1) (t0, t1) = (t1, t0);
                from = Mathf.Max(from, t0); to = Mathf.Min(to, t1); if (from > to) return false;
            }
            return true;
        }
    }

    /// <summary> A door, a window or the arch. The normal looks into <see cref="A"/>; B = -1 is outside </summary>
    public class Opening
    {
        public string Name; public int A, B; public bool Window, Open, Fixed; public Vector2 Mid, Normal; public float Width, Low, High, Area, Leak; public float Flow, Speed;
        /// <summary> Which wall it is in: true when the wall runs along x </summary>
        public bool AlongX => Mathf.Abs(Normal.y) > 0.5f;
        public Slab Shut => AlongX ? new Slab(Mid.x - Width / 2f, Mid.y - 0.04f, Mid.x + Width / 2f, Mid.y + 0.04f, High) : new Slab(Mid.x - 0.04f, Mid.y - Width / 2f, Mid.x + 0.04f, Mid.y + Width / 2f, High);
        public Vector2 Nearest(Vector2 p) => Shut.Closest(p);
    }

    /// <summary> The flat: walls, things, openings and the ways over the floor. Metres, x east, z north </summary>
    public class Flat
    {
        public const float Wide = 11f, Deep = 9f, Ceiling = 2.6f, Cell = 0.2f, Thick = 0.12f;
        public const int Across = 55, Down = 45;
        public const int DoorLiving = 0, DoorKitchen = 1, DoorKids = 2, DoorParents = 3, DoorBath = 4, Arch = 5, Front = 6, WinLiving = 7, WinKitchen = 8, WinKids = 9, WinParents = 10, WinBath = 11;

        public readonly List<Slab> Walls = new List<Slab>(), Things = new List<Slab>();
        public static readonly string[] ThingNames = { "sofa", "bench", "low table", "bookshelf", "counter", "fridge", "kitchen table", "coats", "bunk", "wardrobe", "toy chest", "big bed", "big wardrobe", "bedside", "tub", "basin", "basket" };
        public readonly Opening[] Openings;
        public int Version { get; private set; }
        readonly bool[] free = new bool[Across * Down];
        readonly Dictionary<int, float[]> fields = new Dictionary<int, float[]>();

        public Flat()
        {
            // Walls along x (at z) and along z (at x), with the gaps of the doors
            void AlongX(float z, float x0, float x1, params float[] gaps)
            {
                float from = x0;
                foreach (float g in gaps) { Walls.Add(new Slab(from - Thick / 2f, z - Thick / 2f, g - 0.45f, z + Thick / 2f, Ceiling)); from = g + 0.45f; }
                Walls.Add(new Slab(from - (gaps.Length == 0 ? Thick / 2f : 0f), z - Thick / 2f, x1 + Thick / 2f, z + Thick / 2f, Ceiling));
            }
            void AlongZ(float x, float z0, float z1) => Walls.Add(new Slab(x - Thick / 2f, z0 - Thick / 2f, x + Thick / 2f, z1 + Thick / 2f, Ceiling));
            AlongX(0f, 0f, Wide); AlongX(Deep, 0f, Wide); AlongX(4.4f, 0f, Wide, 5.2f, 7.6f); AlongX(5.6f, 0f, Wide, 3.4f, 5.6f, 9.2f);
            AlongZ(0f, 0f, Deep); AlongZ(Wide, 0f, 4.55f); AlongZ(Wide, 5.45f, Deep); AlongZ(6.4f, 0f, 1.9f); AlongZ(6.4f, 3.3f, 4.4f); AlongZ(4.4f, 5.6f, Deep); AlongZ(8.2f, 5.6f, Deep);

            float[] t = { .1f,1.2f,1f,3.4f,.8f, 2f,.06f,4.6f,.5f,.45f, 2.85f,2.35f,3.95f,3.19f,.42f, 6f,.2f,6.34f,1.6f,1.9f, 7.2f,.06f,10.94f,.66f,.9f, 10.3f,.7f,10.94f,1.35f,1.8f, 8f,2f,9.4f,2.8f,.74f,
                .1f,4.6f,.55f,5.4f,1.8f, .1f,6.7f,1.1f,8.9f,1.7f, 3.75f,7.6f,4.34f,8.9f,2f, 2f,8.5f,3f,8.9f,.45f, 5.4f,7f,7f,8.94f,.5f, 7.6f,5.8f,8.14f,7f,2.1f, 7.1f,8.5f,7.5f,8.9f,.55f, 10.2f,6.2f,10.94f,8f,.55f, 8.9f,8.5f,9.5f,8.9f,.85f, 8.3f,7.2f,8.7f,7.6f,.6f };
            for (int i = 0; i < t.Length; i += 5) Things.Add(new Slab(t[i], t[i + 1], t[i + 2], t[i + 3], t[i + 4]));

            Opening Door(string name, Room a, int b, float x, float z, Vector2 n, float area, float leak) => new Opening { Name = name, A = (int)a, B = b, Mid = new Vector2(x, z), Normal = n, Width = 0.9f, High = 2.05f, Area = area, Leak = leak, Open = true };
            Opening Pane(string name, Room a, float x0, float x1, float y0, float y1, float area) => new Opening { Name = name, A = (int)a, B = -1, Window = true, Mid = new Vector2((x0 + x1) / 2f, a == Room.Living || a == Room.Kitchen ? 0f : Deep), Normal = new Vector2(0f, a == Room.Living || a == Room.Kitchen ? 1f : -1f), Width = x1 - x0, Low = y0, High = y1, Area = area, Leak = 0.0008f };
            Vector2 south = new Vector2(0f, -1f), north = new Vector2(0f, 1f);
            Openings = new[] {
                Door("living room door", Room.Living, (int)Room.Hall, 5.2f, 4.4f, south, 1.85f, 0.008f), Door("kitchen door", Room.Kitchen, (int)Room.Hall, 7.6f, 4.4f, south, 1.85f, 0.008f),
                Door("children's door", Room.Kids, (int)Room.Hall, 3.4f, 5.6f, north, 1.85f, 0.008f), Door("parents' door", Room.Parents, (int)Room.Hall, 5.6f, 5.6f, north, 1.85f, 0.008f), Door("bathroom door", Room.Bath, (int)Room.Hall, 9.2f, 5.6f, north, 1.85f, 0.008f),
                Door("arch", Room.Living, (int)Room.Kitchen, 6.4f, 2.6f, new Vector2(-1f, 0f), 2.8f, 0f), Door("front door", Room.Hall, -1, Wide, 5f, new Vector2(-1f, 0f), 1.85f, 0.004f),
                Pane("living room window", Room.Living, 2f, 4.6f, 0.9f, 2.4f, 0.55f), Pane("kitchen window", Room.Kitchen, 8.2f, 9.6f, 1.15f, 2.1f, 0.35f), Pane("children's window", Room.Kids, 1.8f, 3f, 0.95f, 2.1f, 0.35f),
                Pane("parents' window", Room.Parents, 5.6f, 6.8f, 0.95f, 2.1f, 0.35f), Pane("bathroom window", Room.Bath, 9.2f, 9.9f, 1.4f, 2.1f, 0.15f) };
            Openings[Arch].Width = 1.4f; Openings[Arch].High = 2.2f; Openings[Arch].Fixed = true;
            Openings[Front].Fixed = true; Openings[Front].Open = false;
            for (int i = 0; i < free.Length; i++) free[i] = Free(Centre(i), 0.2f);
        }

        public void Set(int opening, bool open) { var o = Openings[opening]; if (o.Fixed || o.Open == open) return; o.Open = open; Version++; fields.Clear(); }

        public Room At(Vector2 p)
        {
            if (p.y < 4.4f) return p.x < 6.4f ? Room.Living : Room.Kitchen;
            if (p.y < 5.6f) return Room.Hall;
            return p.x < 4.4f ? Room.Kids : p.x < 8.2f ? Room.Parents : Room.Bath;
        }

        bool Blocks(int i) { var o = Openings[i]; return !o.Window && !o.Open; }

        /// <summary> A circle there touches no wall and no thing. Doors do not count </summary>
        public bool Free(Vector2 p, float r)
        {
            if (p.x < r || p.y < r || p.x > Wide - r || p.y > Deep - r) return false;
            foreach (var s in Walls) if ((s.Closest(p) - p).sqrMagnitude < r * r) return false;
            foreach (var s in Things) if ((s.Closest(p) - p).sqrMagnitude < r * r) return false;
            return true;
        }

        public Vector2 Push(Vector2 p, float r)
        {
            void Out(Slab s)
            {
                Vector2 c = s.Closest(p), d = p - c; float l = d.magnitude;
                if (l >= r) return;
                if (l > 1e-5f) { p = c + d * (r / l); return; }
                float a = p.x - s.X0, b = s.X1 - p.x, e = p.y - s.Z0, f = s.Z1 - p.y, m = Mathf.Min(Mathf.Min(a, b), Mathf.Min(e, f));
                if (m == a) p.x = s.X0 - r; else if (m == b) p.x = s.X1 + r; else if (m == e) p.y = s.Z0 - r; else p.y = s.Z1 + r;
            }
            for (int pass = 0; pass < 2; pass++)
            {
                foreach (var s in Walls) Out(s);
                foreach (var s in Things) Out(s);
                for (int i = 0; i < Openings.Length; i++) if (Blocks(i)) Out(Openings[i].Shut);
                p = new Vector2(Mathf.Clamp(p.x, r, Wide - r), Mathf.Clamp(p.y, r, Deep - r));
            }
            return p;
        }

        public bool Sees(Vector2 a, Vector2 b)
        {
            foreach (var s in Walls) if (s.Cuts(a, b)) return false;
            for (int i = 0; i < Openings.Length; i++) if (Blocks(i) && Openings[i].Shut.Cuts(a, b)) return false;
            return true;
        }

        // ───────────────────────────── Ways ─────────────────────────────

        public static Vector2 Centre(int cell) => new Vector2((cell % Across + 0.5f) * Cell, (cell / Across + 0.5f) * Cell);
        public bool IsFree(int cell) => free[cell];

        /// <summary> The free cell of a place, or the nearest one </summary>
        public int CellOf(Vector2 p)
        {
            int x = Mathf.Clamp((int)(p.x / Cell), 0, Across - 1), z = Mathf.Clamp((int)(p.y / Cell), 0, Down - 1), best = z * Across + x;
            if (free[best]) return best;
            float near = float.MaxValue;
            for (int dz = -5; dz <= 5; dz++)
                for (int dx = -5; dx <= 5; dx++)
                {
                    int i = x + dx, k = z + dz; if (i < 0 || k < 0 || i >= Across || k >= Down || !free[k * Across + i]) continue;
                    var c = Centre(k * Across + i); float d = (c - p).sqrMagnitude + (Sees(p, c) ? 0f : 10f);
                    if (d < near) { near = d; best = k * Across + i; }
                }
            return best;
        }

        /// <summary> Metres to a place from every free cell </summary>
        public float[] Field(Vector2 to)
        {
            int goal = CellOf(to);
            if (fields.TryGetValue(goal, out var d)) return d;
            d = new float[Across * Down]; for (int i = 0; i < d.Length; i++) d[i] = float.MaxValue;
            var heap = new List<(float d, int c)>();
            void Add(float v, int c)
            {
                heap.Add((v, c)); int i = heap.Count - 1;
                while (i > 0) { int p = (i - 1) / 2; if (heap[p].d <= heap[i].d) break; (heap[p], heap[i]) = (heap[i], heap[p]); i = p; }
            }
            (float d, int c) Take()
            {
                var top = heap[0]; heap[0] = heap[heap.Count - 1]; heap.RemoveAt(heap.Count - 1);
                for (int i = 0; ;)
                {
                    int l = i * 2 + 1, m = i; if (l < heap.Count && heap[l].d < heap[m].d) m = l; if (l + 1 < heap.Count && heap[l + 1].d < heap[m].d) m = l + 1;
                    if (m == i) return top; (heap[m], heap[i]) = (heap[i], heap[m]); i = m;
                }
            }
            d[goal] = 0f; Add(0f, goal);
            while (heap.Count > 0)
            {
                var (v, c) = Take(); if (v > d[c]) continue;
                for (int k = 0; k < 8; k++)
                {
                    int n = Step(c, k); if (n < 0) continue;
                    float w = v + (k < 4 ? Cell : Cell * 1.4142f);
                    for (int i = 0; i < 5; i++) if (Blocks(i) && Openings[i].Shut.Cuts(Centre(c), Centre(n))) w += 1f;
                    if (w < d[n]) { d[n] = w; Add(w, n); }
                }
            }
            fields[goal] = d; return d;
        }

        static readonly int[] Dx = { 1, -1, 0, 0, 1, 1, -1, -1 }, Dz = { 0, 0, 1, -1, 1, -1, 1, -1 };

        int Step(int cell, int k)
        {
            int x = cell % Across + Dx[k], z = cell / Across + Dz[k];
            if (x < 0 || z < 0 || x >= Across || z >= Down || !free[z * Across + x]) return -1;
            if (k >= 4 && (!free[cell + Dx[k]] || !free[cell + Dz[k] * Across])) return -1;
            return z * Across + x;
        }

        /// <summary> The place to head for: a few cells down the field </summary>
        public Vector2 Next(float[] field, Vector2 at, int ahead = 3)
        {
            int c = CellOf(at);
            for (int i = 0; i < ahead; i++)
            {
                int best = c; for (int k = 0; k < 8; k++) { int n = Step(c, k); if (n >= 0 && field[n] < field[best]) best = n; }
                c = best;
            }
            return Centre(c);
        }

        public float Walk(Vector2 a, Vector2 b) => Field(b)[CellOf(a)];
    }
}
