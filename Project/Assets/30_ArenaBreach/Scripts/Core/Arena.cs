// Miguel Rodríguez Gallego
using System.Collections.Generic;
using UnityEngine;
using Prototypes.Shared;

namespace Prototypes.ArenaBreach
{
    /// <summary> A walled yard of platforms, walls and waist-high cover. One half is the other turned round, so no side is better </summary>
    public sealed class Arena
    {
        public const int Size = 45;
        public const float Step = 0.45f, Outer = 5f, Low = 1.1f, High = 3f;

        public readonly int Seed;
        public readonly Columns World = new Columns(Size, Size);
        public readonly List<Vector2Int> Gates = new List<Vector2Int>(); // where robots come in

        public Arena(int seed)
        {
            Seed = seed;
            var r = new System.Random(seed * 6151 + 3);
            for (int i = 0; i < Size; i++) World[i, 0] = World[i, Size - 1] = World[0, i] = World[Size - 1, i] = Outer;

            // The middle: a platform with stairs on two opposite sides
            bool turned = r.Next(2) == 0;
            Block(19, 19, 7, 7, 2f);
            for (int k = 0; k < 4; k++)
                for (int w = -1; w <= 1; w++) Pair(turned ? 18 - k : 22 + w, turned ? 22 + w : 18 - k, 1.6f - k * 0.4f);
            // A parapet along part of its edge
            for (int k = 20; k <= 24; k++) Pair(turned ? k : 19, turned ? 19 : k, 2f + (k == 22 ? 0f : 1f));

            // A ledge against each side wall
            int at = 8 + r.Next(18), wide = 7;
            for (int x = 1; x <= 4; x++)
                for (int z = at; z < at + wide; z++) Pair(x, z, 1.6f);
            for (int k = 0; k < 3; k++)
                for (int x = 1; x <= 3; x++) Pair(x, at + wide + k, 1.2f - k * 0.4f);
            for (int z = at; z < at + wide; z += 2) Pair(4, z, 2.7f);

            for (int k = 0; k < 13; k++) Scatter(r, r.Next(3, 7), High);
            for (int k = 0; k < 20; k++) Scatter(r, r.Next(1, 4), Low);

            foreach (var c in new[] { new Vector2Int(2, 2), new Vector2Int(22, 2), new Vector2Int(42, 2), new Vector2Int(2, 42), new Vector2Int(22, 42), new Vector2Int(42, 42) }) Gates.Add(c);
        }

        void Block(int x, int z, int w, int d, float h)
        {
            for (int j = z; j < z + d; j++)
                for (int i = x; i < x + w; i++) World[i, j] = h;
        }

        /// <summary> A cell and the one opposite </summary>
        void Pair(int x, int z, float h)
        {
            World[x, z] = h;
            World[Size - 1 - x, Size - 1 - z] = h;
        }

        /// <summary> A straight piece somewhere with room round it, undone if it cuts off any ground </summary>
        void Scatter(System.Random r, int length, float h)
        {
            bool flat = r.Next(2) == 0;
            int x = r.Next(4, Size - 4), z = r.Next(4, Size - 4);
            for (int k = -1; k <= length; k++)
                for (int w = -1; w <= 1; w++)
                {
                    int cx = x + (flat ? k : w), cz = z + (flat ? w : k);
                    if (!World.Inside(cx, cz) || World[cx, cz] > 0f || Mathf.Abs(cx - 22) < 3 && (cz < 5 || cz > Size - 6)) return;
                }
            for (int k = 0; k < length; k++) Pair(x + (flat ? k : 0), z + (flat ? 0 : k), h);
            if (Whole()) return;
            for (int k = 0; k < length; k++) Pair(x + (flat ? k : 0), z + (flat ? 0 : k), 0f);
        }

        bool Whole()
        {
            var d = Flood(new Vector2Int(2, 2));
            for (int i = 0; i < d.Length; i++)
                if (World[i % Size, i / Size] == 0f && d[i] < 0) return false;
            return true;
        }

        static readonly Vector2Int[] Ways = { Vector2Int.right, Vector2Int.up, Vector2Int.left, Vector2Int.down };
        readonly Queue<int> queue = new Queue<int>();

        /// <summary> Steps from a cell to all others on foot: up by a step, down by anything </summary>
        public int[] Flood(Vector2Int from, int reach = 999, int[] into = null)
        {
            var d = into ?? new int[Size * Size];
            for (int i = 0; i < d.Length; i++) d[i] = -1;
            queue.Clear();
            d[Index(from)] = 0;
            queue.Enqueue(Index(from));
            while (queue.Count > 0)
            {
                int i = queue.Dequeue();
                if (d[i] >= reach) continue;
                var c = new Vector2Int(i % Size, i / Size);
                foreach (var w in Ways)
                {
                    var n = c + w;
                    if (!World.Inside(n.x, n.y) || d[Index(n)] >= 0 || World[n] - World[c] > Step) continue;
                    d[Index(n)] = d[i] + 1;
                    queue.Enqueue(Index(n));
                }
            }
            return d;
        }

        public static int Index(Vector2Int c) => c.y * Size + c.x;
        public float Climb(Vector2Int a, Vector2Int b) => World[b] - World[a] > Step ? float.PositiveInfinity : 0f;
    }
}
