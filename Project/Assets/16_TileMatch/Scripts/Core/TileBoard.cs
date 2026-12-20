// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;

namespace Prototypes.TileMatch
{
    public sealed class Tile
    {
        public int X, Y, Z, Kind;
        public bool Removed;
    }

    /// <summary>
    ///     Tiles stacked in layers. A tile is free when nothing lies on it and its left or right neighbour in the same
    ///     layer is gone; two free tiles of the same kind can be taken away together. Deals are made backwards: pairs
    ///     of free places are emptied from the full stack at random and given the same kind, so playing that order
    ///     forwards always clears the board
    /// </summary>
    public sealed class TileBoard
    {
        public const int Width = 10, Height = 8, Layers = 4;
        public const int Kinds = 40; // each kind appears four times

        public readonly List<Tile> Tiles = new List<Tile>();
        readonly int[,,] at = new int[Width, Height, Layers];
        public readonly List<(int a, int b)> Removed = new List<(int, int)>();
        public List<(int a, int b)> MadeOrder; // the order the deal was made in, a guaranteed way to clear it

        /// <summary> My own stepped layout: 10×8, then 8×6, 6×4 and 4×2 centred on top — 160 tiles </summary>
        public static IEnumerable<(int x, int y, int z)> Layout()
        {
            for (int z = 0; z < Layers; z++)
                for (int y = z; y < Height - z; y++)
                    for (int x = z; x < Width - z; x++)
                        yield return (x, y, z);
        }

        public TileBoard()
        {
            for (int x = 0; x < Width; x++)
                for (int y = 0; y < Height; y++)
                    for (int z = 0; z < Layers; z++)
                        at[x, y, z] = -1;
            foreach (var (x, y, z) in Layout())
            {
                at[x, y, z] = Tiles.Count;
                Tiles.Add(new Tile { X = x, Y = y, Z = z });
            }
        }

        public static TileBoard Deal(int seed)
        {
            var b = new TileBoard();
            var kinds = new List<int>();
            for (int k = 0; k < Kinds; k++) kinds.Add(k);
            kinds.AddRange(kinds); // two pairs of each kind
            var random = new Random(seed);
            if (!b.AssignBackwards(kinds, random)) throw new InvalidOperationException("no deal found");
            return b;
        }

        public int Left => Tiles.Count - 2 * Removed.Count;
        public bool Cleared => Left == 0;

        bool Present(int x, int y, int z) => x >= 0 && x < Width && y >= 0 && y < Height && z >= 0 && z < Layers && at[x, y, z] >= 0 && !Tiles[at[x, y, z]].Removed;

        public bool IsFree(int i)
        {
            var t = Tiles[i];
            if (t.Removed || Present(t.X, t.Y, t.Z + 1)) return false;
            return !Present(t.X - 1, t.Y, t.Z) || !Present(t.X + 1, t.Y, t.Z);
        }

        public List<int> FreeTiles()
        {
            var free = new List<int>();
            for (int i = 0; i < Tiles.Count; i++)
                if (IsFree(i)) free.Add(i);
            return free;
        }

        public List<(int a, int b)> FreePairs()
        {
            var free = FreeTiles();
            var pairs = new List<(int, int)>();
            for (int i = 0; i < free.Count; i++)
                for (int j = i + 1; j < free.Count; j++)
                    if (Tiles[free[i]].Kind == Tiles[free[j]].Kind) pairs.Add((free[i], free[j]));
            return pairs;
        }

        public bool CanMatch(int a, int b) => a != b && IsFree(a) && IsFree(b) && Tiles[a].Kind == Tiles[b].Kind;

        public void Remove(int a, int b)
        {
            Tiles[a].Removed = Tiles[b].Removed = true;
            Removed.Add((a, b));
        }

        public void Undo()
        {
            if (Removed.Count == 0) return;
            var (a, b) = Removed[^1];
            Removed.RemoveAt(Removed.Count - 1);
            Tiles[a].Removed = Tiles[b].Removed = false;
        }

        /// <summary>
        ///     Gives the tiles still on the board new kinds, keeping the same kinds in play, made backwards again so the
        ///     board can still be cleared. Used when no pair is left
        /// </summary>
        public void Shuffle(int seed)
        {
            var count = new int[Kinds];
            foreach (var t in Tiles)
                if (!t.Removed) count[t.Kind]++;
            var pairs = new List<int>();
            for (int k = 0; k < Kinds; k++)
                for (int n = 0; n < count[k] / 2; n++) pairs.Add(k);
            AssignBackwards(pairs, new Random(seed));
        }

        /// <summary> Empties the tiles still in play two free ones at a time, giving each pair the next kind </summary>
        bool AssignBackwards(List<int> pairKinds, Random random)
        {
            var live = new List<int>();
            for (int i = 0; i < Tiles.Count; i++)
                if (!Tiles[i].Removed) live.Add(i);
            for (int attempt = 0; attempt < 200; attempt++)
            {
                // Shuffle which kind goes to which pair
                for (int i = pairKinds.Count - 1; i > 0; i--)
                {
                    int j = random.Next(i + 1);
                    (pairKinds[i], pairKinds[j]) = (pairKinds[j], pairKinds[i]);
                }
                var order = new List<(int, int)>();
                bool ok = true;
                for (int p = 0; p < pairKinds.Count; p++)
                {
                    var free = FreeTiles();
                    if (free.Count < 2)
                    {
                        ok = false;
                        break;
                    }
                    int a = free[random.Next(free.Count)], b;
                    do b = free[random.Next(free.Count)];
                    while (b == a);
                    Tiles[a].Kind = Tiles[b].Kind = pairKinds[p];
                    Tiles[a].Removed = Tiles[b].Removed = true;
                    order.Add((a, b));
                }
                foreach (int i in live) Tiles[i].Removed = false;
                if (!ok) continue;
                MadeOrder = order;
                return true;
            }
            return false;
        }

        /// <summary> A number for the set of tiles still on the board, for the solver's memory </summary>
        public ulong Hash()
        {
            ulong h = 0;
            for (int i = 0; i < Tiles.Count; i++)
                if (Tiles[i].Removed) h ^= Zobrist[i];
            return h;
        }

        static readonly ulong[] Zobrist = MakeZobrist();

        static ulong[] MakeZobrist()
        {
            var random = new Random(12345);
            var z = new ulong[Width * Height * Layers];
            var bytes = new byte[8];
            for (int i = 0; i < z.Length; i++)
            {
                random.NextBytes(bytes);
                z[i] = BitConverter.ToUInt64(bytes, 0);
            }
            return z;
        }
    }

    /// <summary>
    ///     Short depth-first searches over pairs, restarted with a little randomness in the order until one clears the
    ///     board or the budget runs out. One long search gets stuck below an early mistake; many short ones do not.
    ///     When every tile left of a kind is free, taking them is never wrong, so that move is played alone.
    ///     Otherwise pairs that free the most new tiles, then those holding up the most tiles, go first
    /// </summary>
    public sealed class TileSolver
    {
        public int NodeLimit = 60000, PerAttempt = 1500;
        public int Nodes, Attempts;
        int attemptEnd, noise;
        Random random;
        readonly HashSet<ulong> seen = new HashSet<ulong>();
        readonly List<(int, int)> line = new List<(int, int)>();

        public List<(int a, int b)> Solve(TileBoard board)
        {
            Nodes = Attempts = 0;
            random = new Random(1);
            int depth = board.Removed.Count;
            while (Nodes < NodeLimit)
            {
                seen.Clear();
                line.Clear();
                noise = Attempts == 0 ? 0 : 150;
                attemptEnd = Math.Min(NodeLimit, Nodes + PerAttempt);
                Attempts++;
                bool ok = Search(board);
                // Put the board back as it was
                while (board.Removed.Count > depth) board.Undo();
                if (ok) return new List<(int, int)>(line);
            }
            return null;
        }

        bool Search(TileBoard b)
        {
            if (b.Cleared) return true;
            if (++Nodes > attemptEnd || !seen.Add(b.Hash())) return false;
            foreach (var (x, y) in Candidates(b, random, noise))
            {
                b.Remove(x, y);
                line.Add((x, y));
                if (Search(b)) return true;
                line.RemoveAt(line.Count - 1);
                b.Undo();
                if (Nodes > attemptEnd) return false;
            }
            return false;
        }

        public static List<(int a, int b)> Candidates(TileBoard b, Random random = null, int noise = 0)
        {
            var pairs = b.FreePairs();
            if (pairs.Count == 0) return pairs;
            var left = new int[TileBoard.Kinds];
            var free = new int[TileBoard.Kinds];
            foreach (var t in b.Tiles)
                if (!t.Removed) left[t.Kind]++;
            foreach (int i in b.FreeTiles()) free[b.Tiles[i].Kind]++;
            foreach (var p in pairs)
                if (free[b.Tiles[p.a].Kind] == left[b.Tiles[p.a].Kind])
                    return new List<(int, int)> { p };

            int before = b.FreeTiles().Count;
            var scored = new List<((int, int) pair, int score)>();
            foreach (var p in pairs)
            {
                b.Remove(p.a, p.b);
                int opened = b.FreeTiles().Count - before + 2;
                b.Undo();
                scored.Add((p, opened * 100 + Blocking(b, p.a) + Blocking(b, p.b) + (noise > 0 ? random.Next(noise) : 0)));
            }
            scored.Sort((u, v) => v.score.CompareTo(u.score));
            return scored.ConvertAll(s => s.pair);
        }

        /// <summary>
        ///     How many tiles wait on this one: the tiles under it, and the tiles along its row that can only be
        ///     reached through it. Taking the tiles that hold up most of the board first keeps the most options open
        /// </summary>
        static int Blocking(TileBoard b, int i)
        {
            var t = b.Tiles[i];
            int n = t.Z * 4;
            int left = 0, right = 0;
            foreach (var o in b.Tiles)
            {
                if (o.Removed || o.Z != t.Z || o.Y != t.Y) continue;
                if (o.X < t.X) left++;
                else if (o.X > t.X) right++;
            }
            return n + Math.Max(left, right);
        }
    }
}
