// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Prototypes.KeepTheLight
{
    /// <summary>
    ///     The shore as a grid. The way to the lighthouse is a field: every cell knows how far it is and which cell comes
    ///     next, so a thousand creatures cost the same as one, and a new tower changes the way of all of them
    /// </summary>
    public sealed class Coast
    {
        public const int Width = 24, Depth = 15;
        public const float Far = 1e9f;

        public readonly bool[] Rock = new bool[Width * Depth], Built = new bool[Width * Depth];
        /// <summary> Where they come out of the sea, and the foot of the lighthouse </summary>
        public readonly int Start, Goal;
        public float[] Distance { get; private set; } = new float[Width * Depth];
        public int[] Next { get; private set; } = new int[Width * Depth];
        float[] spareDistance = new float[Width * Depth];
        int[] spareNext = new int[Width * Depth];

        static readonly (int x, int z, float cost)[] Ways = { (1, 0, 1f), (0, 1, 1f), (0, -1, 1f), (-1, 0, 1f), (1, 1, 1.4142f), (1, -1, 1.4142f), (-1, 1, 1.4142f), (-1, -1, 1.4142f) };

        public static int Cell(int x, int z) => z * Width + x;
        public static bool Inside(int x, int z) => (uint)x < Width && (uint)z < Depth;
        public static Vector2 Middle(int cell) => new Vector2(cell % Width + 0.5f, cell / Width + 0.5f);
        public bool Closed(int cell) => Rock[cell] || Built[cell];
        public float Length => Distance[Start];

        public Coast(int seed)
        {
            Start = Cell(0, Depth / 2);
            Goal = Cell(Width - 2, Depth / 2);
            var random = new System.Random(seed);
            // Some rocks, in twos and threes, away from both ends
            for (int group = 0; group < 9; group++)
            {
                int x = random.Next(4, Width - 5), z = random.Next(0, Depth);
                for (int k = random.Next(2, 5); k > 0; k--)
                {
                    int cell = Cell(x, z);
                    Rock[cell] = true;
                    if (!Flow(-1)) Rock[cell] = false;
                    x = Mathf.Clamp(x + random.Next(-1, 2), 4, Width - 5); z = Mathf.Clamp(z + random.Next(-1, 2), 0, Depth - 1);
                }
            }
            Update();
        }

        public void Update()
        {
            Flow(-1);
            (Distance, spareDistance) = (spareDistance, Distance);
            (Next, spareNext) = (spareNext, Next);
        }

        readonly List<(float d, int cell)> heap = new List<(float, int)>();

        /// <summary> Dijkstra from the lighthouse, as if one more cell were closed. The result waits in the spare arrays </summary>
        bool Flow(int extra)
        {
            for (int i = 0; i < spareDistance.Length; i++) { spareDistance[i] = Far; spareNext[i] = -1; }
            heap.Clear();
            spareDistance[Goal] = 0f;
            Push(0f, Goal);
            while (heap.Count > 0)
            {
                var (d, cell) = Pop();
                if (d > spareDistance[cell]) continue;
                int x = cell % Width, z = cell / Width;
                foreach (var (dx, dz, cost) in Ways)
                {
                    if (!Inside(x + dx, z + dz)) continue;
                    int to = Cell(x + dx, z + dz);
                    if (Closed(to) || to == extra) continue;
                    if (dx != 0 && dz != 0)
                    {
                        // Not between two corners
                        int s = Cell(x + dx, z), t = Cell(x, z + dz);
                        if (Closed(s) || Closed(t) || s == extra || t == extra) continue;
                    }
                    if (d + cost >= spareDistance[to] - 1e-4f) continue;
                    spareDistance[to] = d + cost;
                    spareNext[to] = cell;
                    Push(d + cost, to);
                }
            }
            return spareDistance[Start] < Far;
        }

        void Push(float d, int cell)
        {
            int i = heap.Count;
            heap.Add((d, cell));
            while (i > 0 && heap[(i - 1) / 2].d > d) { heap[i] = heap[(i - 1) / 2]; i = (i - 1) / 2; }
            heap[i] = (d, cell);
        }

        (float, int) Pop()
        {
            var top = heap[0];
            var last = heap[heap.Count - 1];
            heap.RemoveAt(heap.Count - 1);
            int n = heap.Count, i = 0;
            if (n == 0) return top;
            while (true)
            {
                int c = 2 * i + 1;
                if (c >= n) break;
                if (c + 1 < n && heap[c + 1].d < heap[c].d) c++;
                if (heap[c].d >= last.d) break;
                heap[i] = heap[c];
                i = c;
            }
            heap[i] = last;
            return top;
        }

        /// <summary> Whether everybody could still get there with a tower on this cell </summary>
        public bool Leaves(int cell, IEnumerable<int> standing)
        {
            if (cell == Start || cell == Goal || Closed(cell) || cell % Width < 2 || cell % Width > Width - 4) return false;
            if (!Flow(cell)) return false;
            foreach (int s in standing) if (s == cell || spareDistance[s] >= Far) return false;
            return true;
        }

        /// <summary> The cells from the sea to the lighthouse, as if one more were closed </summary>
        public bool Path(int extra, List<int> into)
        {
            into.Clear();
            if (!Flow(extra)) return false;
            for (int c = Start; c >= 0; c = spareNext[c]) into.Add(c);
            return true;
        }
    }
}
