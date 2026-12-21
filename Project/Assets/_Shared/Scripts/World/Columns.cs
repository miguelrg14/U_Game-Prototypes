// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Prototypes.Shared
{
    /// <summary>
    ///     A world made of square columns, one metre wide, each with its own height. Enough for ruins, corridors and
    ///     arenas, and cheap to walk on, see through and find a way across
    /// </summary>
    public sealed class Columns
    {
        public const float Outside = 100f; // nothing gets past the edge

        public readonly int Width, Depth;
        /// <summary> Grows with every change, so that whoever keeps a copy knows when it is old </summary>
        public int Version { get; private set; }
        readonly float[] heights;

        public Columns(int width, int depth)
        {
            Width = width;
            Depth = depth;
            heights = new float[width * depth];
        }

        public bool Inside(int x, int z) => (uint)x < (uint)Width && (uint)z < (uint)Depth;

        public float this[int x, int z]
        {
            get => Inside(x, z) ? heights[z * Width + x] : Outside;
            set
            {
                if (!Inside(x, z) || heights[z * Width + x] == value) return;
                heights[z * Width + x] = value;
                Version++;
            }
        }

        public float this[Vector2Int c]
        {
            get => this[c.x, c.y];
            set => this[c.x, c.y] = value;
        }

        public float At(Vector3 p) => this[Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.z)];
        public static Vector2Int CellOf(Vector3 p) => new Vector2Int(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.z));
        public Vector3 Top(Vector2Int c) => new Vector3(c.x + 0.5f, this[c], c.y + 0.5f);

        /// <summary> The highest column under a round foot that it could be standing on </summary>
        public float Ground(Vector3 feet, float radius, float step)
        {
            float best = float.MinValue;
            for (int z = Mathf.FloorToInt(feet.z - radius); z <= Mathf.FloorToInt(feet.z + radius); z++)
                for (int x = Mathf.FloorToInt(feet.x - radius); x <= Mathf.FloorToInt(feet.x + radius); x++)
                {
                    float h = this[x, z];
                    if (h <= feet.y + step && h > best && Gap(feet, x, z).sqrMagnitude < radius * radius) best = h;
                }
            return best > float.MinValue ? best : Mathf.Min(At(feet), feet.y);
        }

        /// <summary> From the nearest point of a cell to a position, on the ground plane </summary>
        static Vector2 Gap(Vector3 p, int x, int z) => new Vector2(p.x - Mathf.Clamp(p.x, x, x + 1f), p.z - Mathf.Clamp(p.z, z, z + 1f));

        /// <summary> Moves a round body across the ground, sliding along whatever is more than a step above its feet </summary>
        public Vector3 Slide(Vector3 feet, Vector3 move, float radius, float step)
        {
            move.y = 0f;
            int parts = Mathf.Max(1, Mathf.CeilToInt(move.magnitude / (radius * 0.6f)));
            for (int k = 0; k < parts; k++)
            {
                feet += move / parts;
                for (int pass = 0; pass < 3; pass++)
                {
                    // The deepest overlap first: corners sort themselves out
                    float worst = 0.0005f;
                    Vector2 push = Vector2.zero;
                    for (int z = Mathf.FloorToInt(feet.z - radius); z <= Mathf.FloorToInt(feet.z + radius); z++)
                        for (int x = Mathf.FloorToInt(feet.x - radius); x <= Mathf.FloorToInt(feet.x + radius); x++)
                        {
                            if (this[x, z] <= feet.y + step) continue;
                            var gap = Gap(feet, x, z);
                            float d = gap.magnitude;
                            Vector2 way = d > 1e-5f ? gap / d : Out(feet, x, z);
                            float depth = d > 1e-5f ? radius - d : radius + Mathf.Abs(Vector2.Dot(way, new Vector2(x + 0.5f, z + 0.5f) - new Vector2(feet.x, feet.z)) - 0f);
                            if (depth <= worst) continue;
                            worst = depth;
                            push = way * depth;
                        }
                    if (push == Vector2.zero) break;
                    feet.x += push.x;
                    feet.z += push.y;
                }
            }
            return feet;
        }

        /// <summary> The nearest way out of a cell for a centre that is already inside it </summary>
        Vector2 Out(Vector3 p, int x, int z)
        {
            float fx = p.x - x, fz = p.z - z;
            float side = Mathf.Min(fx, 1f - fx), front = Mathf.Min(fz, 1f - fz);
            return side < front ? new Vector2(fx < 0.5f ? -1f : 1f, 0f) : new Vector2(0f, fz < 0.5f ? -1f : 1f);
        }

        /// <summary> The first column a ray meets, by its side or its top, walking cell by cell </summary>
        public bool Raycast(Vector3 from, Vector3 dir, float reach, out float distance, out Vector3 normal)
        {
            dir.Normalize();
            int x = Mathf.FloorToInt(from.x), z = Mathf.FloorToInt(from.z);
            int sx = dir.x > 0f ? 1 : -1, sz = dir.z > 0f ? 1 : -1;
            float ex = Mathf.Abs(dir.x) < 1e-6f ? float.PositiveInfinity : 1f / Mathf.Abs(dir.x);
            float ez = Mathf.Abs(dir.z) < 1e-6f ? float.PositiveInfinity : 1f / Mathf.Abs(dir.z);
            float nx = float.IsInfinity(ex) ? ex : (dir.x > 0f ? x + 1f - from.x : from.x - x) * ex;
            float nz = float.IsInfinity(ez) ? ez : (dir.z > 0f ? z + 1f - from.z : from.z - z) * ez;
            float t = 0f;
            normal = Vector3.up;
            while (t <= reach)
            {
                float h = this[x, z];
                if (from.y + dir.y * t < h)
                {
                    distance = t;
                    return true;
                }
                float leave = Mathf.Min(nx, nz);
                if (dir.y < 0f)
                {
                    float down = (h - from.y) / dir.y;
                    if (down <= leave && down <= reach)
                    {
                        distance = down;
                        normal = Vector3.up;
                        return true;
                    }
                }
                t = leave;
                if (nx < nz)
                {
                    x += sx;
                    nx += ex;
                    normal = new Vector3(-sx, 0f, 0f);
                }
                else
                {
                    z += sz;
                    nz += ez;
                    normal = new Vector3(0f, 0f, -sz);
                }
                if (float.IsInfinity(t)) break;
            }
            distance = reach;
            return false;
        }

        public bool Sees(Vector3 a, Vector3 b)
        {
            var d = b - a;
            float far = d.magnitude;
            return far < 1e-4f || !Raycast(a, d, far - 0.001f, out _, out _);
        }

        // ───────────────────────────── The way there ─────────────────────────────

        static readonly Vector2Int[] Steps =
        {
            new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1),
            new Vector2Int(1, 1), new Vector2Int(1, -1), new Vector2Int(-1, 1), new Vector2Int(-1, -1)
        };

        /// <summary>
        ///     The cheapest way from cell to cell, or null. Diagonals only over level ground with both sides open.
        ///     <paramref name="enter"/> gives the extra cost of going from one cell into another, or infinity to forbid it
        /// </summary>
        public List<Vector2Int> Path(Vector2Int from, Vector2Int to, Func<Vector2Int, Vector2Int, float> enter)
        {
            if (!Inside(from.x, from.y) || !Inside(to.x, to.y)) return null;
            int n = Width * Depth;
            var cost = new float[n];
            var came = new int[n];
            var closed = new bool[n];
            for (int i = 0; i < n; i++) cost[i] = float.PositiveInfinity;
            var open = new List<(float f, int cell)>();
            int start = from.y * Width + from.x, goal = to.y * Width + to.x;
            cost[start] = 0f;
            came[start] = -1;
            Push(open, 0f, start);
            while (open.Count > 0)
            {
                int i = Pop(open);
                if (closed[i]) continue;
                closed[i] = true;
                if (i == goal)
                {
                    var path = new List<Vector2Int>();
                    for (int k = i; k >= 0; k = came[k]) path.Add(new Vector2Int(k % Width, k / Width));
                    path.Reverse();
                    return path;
                }
                var c = new Vector2Int(i % Width, i / Width);
                for (int d = 0; d < 8; d++)
                {
                    var s = Steps[d];
                    var to2 = c + s;
                    if (!Inside(to2.x, to2.y)) continue;
                    int j = to2.y * Width + to2.x;
                    if (closed[j]) continue;
                    float extra = enter(c, to2), length = 1f;
                    if (float.IsPositiveInfinity(extra)) continue;
                    if (d >= 4)
                    {
                        length = 1.4142f;
                        var a = new Vector2Int(c.x + s.x, c.y);
                        var b = new Vector2Int(c.x, c.y + s.y);
                        if (Mathf.Abs(this[to2] - this[c]) > 0.05f || Mathf.Abs(this[a] - this[c]) > 0.05f || Mathf.Abs(this[b] - this[c]) > 0.05f) continue;
                        if (float.IsPositiveInfinity(enter(c, a)) || float.IsPositiveInfinity(enter(c, b))) continue;
                    }
                    float g = cost[i] + length + extra;
                    if (g >= cost[j]) continue;
                    cost[j] = g;
                    came[j] = i;
                    float dx = Mathf.Abs(to2.x - to.x), dz = Mathf.Abs(to2.y - to.y);
                    Push(open, g + Mathf.Max(dx, dz) + 0.4142f * Mathf.Min(dx, dz), j);
                }
            }
            return null;
        }

        static void Push(List<(float f, int cell)> heap, float f, int cell)
        {
            heap.Add((f, cell));
            int i = heap.Count - 1;
            while (i > 0 && heap[(i - 1) / 2].f > heap[i].f)
            {
                (heap[i], heap[(i - 1) / 2]) = (heap[(i - 1) / 2], heap[i]);
                i = (i - 1) / 2;
            }
        }

        static int Pop(List<(float f, int cell)> heap)
        {
            int cell = heap[0].cell, last = heap.Count - 1, i = 0;
            heap[0] = heap[last];
            heap.RemoveAt(last);
            while (true)
            {
                int a = 2 * i + 1, small = i;
                if (a < last && heap[a].f < heap[small].f) small = a;
                if (a + 1 < last && heap[a + 1].f < heap[small].f) small = a + 1;
                if (small == i) return cell;
                (heap[i], heap[small]) = (heap[small], heap[i]);
                i = small;
            }
        }
    }
}
