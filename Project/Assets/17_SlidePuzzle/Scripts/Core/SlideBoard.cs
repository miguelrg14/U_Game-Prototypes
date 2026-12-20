// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;

namespace Prototypes.SlidePuzzle
{
    /// <summary>
    ///     The sliding puzzle on an N×N tray: tiles 1..N²−1 and one gap (0), solved when they read in order with the
    ///     gap last. Only half of all arrangements can be solved; a parity count tells which
    /// </summary>
    public sealed class SlideBoard
    {
        public readonly int N;
        public readonly int[] Cells;
        public int Gap;

        public SlideBoard(int n)
        {
            N = n;
            line = new int[n];
            best = new int[n];
            Cells = new int[n * n];
            for (int i = 0; i < Cells.Length - 1; i++) Cells[i] = i + 1;
            Gap = Cells.Length - 1;
        }

        public SlideBoard(int n, int[] cells)
        {
            N = n;
            line = new int[n];
            best = new int[n];
            Cells = (int[])cells.Clone();
            Gap = Array.IndexOf(Cells, 0);
        }

        public SlideBoard Clone() => new SlideBoard(N, Cells);

        public bool Solved
        {
            get
            {
                for (int i = 0; i < Cells.Length - 1; i++)
                    if (Cells[i] != i + 1) return false;
                return true;
            }
        }

        /// <summary> A random arrangement that can be solved: shuffle everything, then swap two tiles if the parity is wrong </summary>
        public static SlideBoard Random(int n, int seed)
        {
            var random = new Random(seed);
            var cells = new int[n * n];
            for (int i = 0; i < cells.Length; i++) cells[i] = i;
            for (int i = cells.Length - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (cells[i], cells[j]) = (cells[j], cells[i]);
            }
            var b = new SlideBoard(n, cells);
            if (!b.Solvable())
            {
                // Swapping two tiles (not the gap) flips the parity
                int a = b.Cells[0] == 0 ? 1 : 0, c = b.Cells[2] == 0 || a == 2 ? 3 : 2;
                (b.Cells[a], b.Cells[c]) = (b.Cells[c], b.Cells[a]);
            }
            if (b.Solved) return Random(n, seed + 7919);
            return b;
        }

        /// <summary> A walk of random gap moves from the solved tray: an easier puzzle the more it is limited </summary>
        public static SlideBoard Scrambled(int n, int moves, int seed)
        {
            var b = new SlideBoard(n);
            var random = new Random(seed);
            int last = -1;
            for (int k = 0; k < moves; k++)
            {
                var dirs = new List<int>();
                for (int d = 0; d < 4; d++)
                    if (d != (last ^ 1) && b.CanMoveGap(d)) dirs.Add(d);
                last = dirs[random.Next(dirs.Count)];
                b.MoveGap(last);
            }
            return b;
        }

        /// <summary>
        ///     Count the pairs of tiles out of order. Each move keeps that count's parity on an odd-width tray, and on
        ///     an even one flips it exactly when the gap changes row, so parity plus the gap's row decides
        /// </summary>
        public bool Solvable()
        {
            int inversions = 0;
            for (int i = 0; i < Cells.Length; i++)
                for (int j = i + 1; j < Cells.Length; j++)
                    if (Cells[i] != 0 && Cells[j] != 0 && Cells[i] > Cells[j]) inversions++;
            if (N % 2 == 1) return inversions % 2 == 0;
            int gapRowFromBottom = N - Gap / N;
            return (inversions + gapRowFromBottom) % 2 == 1;
        }

        // Directions the gap moves: 0 up, 1 down, 2 left, 3 right (d ^ 1 undoes d)
        static readonly int[] DRow = { -1, 1, 0, 0 }, DCol = { 0, 0, -1, 1 };

        public bool CanMoveGap(int d)
        {
            int r = Gap / N + DRow[d], c = Gap % N + DCol[d];
            return r >= 0 && r < N && c >= 0 && c < N;
        }

        public void MoveGap(int d)
        {
            int to = Gap + DRow[d] * N + DCol[d];
            Cells[Gap] = Cells[to];
            Cells[to] = 0;
            Gap = to;
        }

        /// <summary>
        ///     Clicking a tile in the gap's row or column slides every tile between them one step. Returns the gap
        ///     moves made, or none if the tile is not in line with the gap
        /// </summary>
        public List<int> SlideFrom(int cell)
        {
            var moves = new List<int>();
            int r = cell / N, c = cell % N, gr = Gap / N, gc = Gap % N;
            if (cell == Gap || r != gr && c != gc) return moves;
            int d = r < gr ? 0 : r > gr ? 1 : c < gc ? 2 : 3;
            while (Gap != cell)
            {
                MoveGap(d);
                moves.Add(d);
            }
            return moves;
        }

        /// <summary> Sum over tiles of the rows plus columns each is away from home </summary>
        public int Manhattan()
        {
            int sum = 0;
            for (int i = 0; i < Cells.Length; i++)
            {
                int t = Cells[i];
                if (t == 0) continue;
                sum += Math.Abs(i / N - (t - 1) / N) + Math.Abs(i % N - (t - 1) % N);
            }
            return sum;
        }

        /// <summary>
        ///     Two tiles in their home row (or column) but in the wrong order: one has to leave the line to let the
        ///     other pass, two moves Manhattan does not count. In each line, the fewest tiles to lift out so the rest
        ///     are in order, times two
        /// </summary>
        public int LinearConflict()
        {
            // The search calls this at every node, so it reuses two small buffers instead of making lists
            int extra = 0;
            for (int r = 0; r < N; r++)
            {
                int count = 0;
                for (int c = 0; c < N; c++)
                {
                    int t = Cells[r * N + c];
                    if (t != 0 && (t - 1) / N == r) line[count++] = (t - 1) % N;
                }
                extra += 2 * (count - LongestIncreasing(count));
            }
            for (int c = 0; c < N; c++)
            {
                int count = 0;
                for (int r = 0; r < N; r++)
                {
                    int t = Cells[r * N + c];
                    if (t != 0 && (t - 1) % N == c) line[count++] = (t - 1) / N;
                }
                extra += 2 * (count - LongestIncreasing(count));
            }
            return extra;
        }

        int[] line, best;

        int LongestIncreasing(int count)
        {
            int longest = 0;
            for (int i = 0; i < count; i++)
            {
                best[i] = 1;
                for (int j = 0; j < i; j++)
                    if (line[j] < line[i] && best[j] + 1 > best[i]) best[i] = best[j] + 1;
                longest = Math.Max(longest, best[i]);
            }
            return longest;
        }

        public int Estimate() => Manhattan() + LinearConflict();
    }

    /// <summary>
    ///     Iterative deepening A*: depth-first searches with a growing limit on moves made plus the estimate of moves
    ///     left. With a weight of 1 the estimate never overshoots, so the first solution is a shortest one; a weight
    ///     above 1 trusts the estimate more and finds longer solutions much faster
    /// </summary>
    public sealed class SlideSolver
    {
        public float Weight = 1f;
        public long NodeLimit = 4000000;
        public long Nodes;
        public int Rounds;
        public volatile bool Cancel;

        readonly List<int> path = new List<int>();
        SlideBoard board;
        float nextBound;

        /// <summary> Gap moves that solve the tray, or null if the node limit ran out </summary>
        public List<int> Solve(SlideBoard start)
        {
            board = start.Clone();
            path.Clear();
            Nodes = 0;
            Rounds = 0;
            if (board.Solved) return new List<int>();
            float bound = Weight * board.Estimate();
            while (true)
            {
                Rounds++;
                nextBound = float.MaxValue;
                if (Search(0, bound, -1)) return new List<int>(path);
                if (nextBound == float.MaxValue || Nodes > NodeLimit || Cancel) return null;
                bound = nextBound;
            }
        }

        bool Search(int g, float bound, int last)
        {
            Nodes++;
            int h = board.Estimate();
            float f = g + Weight * h;
            if (f > bound)
            {
                if (f < nextBound) nextBound = f;
                return false;
            }
            if (h == 0) return true;
            if (Nodes > NodeLimit || Cancel) return false;
            for (int d = 0; d < 4; d++)
            {
                if (d == (last ^ 1) || !board.CanMoveGap(d)) continue; // never undo the move just made
                board.MoveGap(d);
                path.Add(d);
                if (Search(g + 1, bound, d)) return true;
                path.RemoveAt(path.Count - 1);
                board.MoveGap(d ^ 1);
            }
            return false;
        }
    }
}
