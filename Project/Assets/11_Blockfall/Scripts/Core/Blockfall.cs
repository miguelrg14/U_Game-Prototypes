// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Prototypes.Blockfall
{
    public enum Shape { I, O, T, S, Z, J, L }

    /// <summary> The four cells of each shape in each of its four turns, made by rotating the first turn about its centre </summary>
    public static class Shapes
    {
        public const int Count = 7;
        static readonly Vector2Int[][][] cells = new Vector2Int[Count][][];

        // The first turn of each shape inside a box of 4 (I) or 3 (others) cells, y up
        static readonly (int box, Vector2Int[] cells)[] Spawn =
        {
            (4, new[] { new Vector2Int(0, 2), new Vector2Int(1, 2), new Vector2Int(2, 2), new Vector2Int(3, 2) }),
            (2, new[] { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(0, 1), new Vector2Int(1, 1) }),
            (3, new[] { new Vector2Int(0, 1), new Vector2Int(1, 1), new Vector2Int(2, 1), new Vector2Int(1, 2) }),
            (3, new[] { new Vector2Int(0, 1), new Vector2Int(1, 1), new Vector2Int(1, 2), new Vector2Int(2, 2) }),
            (3, new[] { new Vector2Int(0, 2), new Vector2Int(1, 2), new Vector2Int(1, 1), new Vector2Int(2, 1) }),
            (3, new[] { new Vector2Int(0, 2), new Vector2Int(0, 1), new Vector2Int(1, 1), new Vector2Int(2, 1) }),
            (3, new[] { new Vector2Int(2, 2), new Vector2Int(0, 1), new Vector2Int(1, 1), new Vector2Int(2, 1) }),
        };

        static Shapes()
        {
            for (int s = 0; s < Count; s++)
            {
                cells[s] = new Vector2Int[4][];
                var (box, first) = Spawn[s];
                cells[s][0] = first;
                for (int r = 1; r < 4; r++)
                {
                    cells[s][r] = new Vector2Int[4];
                    // A quarter turn clockwise inside the box: (x, y) → (y, box − 1 − x)
                    for (int i = 0; i < 4; i++)
                    {
                        var p = cells[s][r - 1][i];
                        cells[s][r][i] = new Vector2Int(p.y, box - 1 - p.x);
                    }
                }
            }
        }

        public static Vector2Int[] Cells(Shape s, int turn) => cells[(int)s][(turn % 4 + 4) % 4];
        public static int Box(Shape s) => Spawn[(int)s].box;
    }

    /// <summary> Deals the seven shapes in shuffled sets of seven, so no shape waits more than twelve turns </summary>
    public sealed class Bag
    {
        readonly System.Random random;
        readonly List<Shape> queue = new List<Shape>();

        public Bag(int seed) => random = new System.Random(seed);

        public Shape Peek(int ahead)
        {
            while (queue.Count <= ahead) Refill();
            return queue[ahead];
        }

        public Shape Take()
        {
            var s = Peek(0);
            queue.RemoveAt(0);
            return s;
        }

        void Refill()
        {
            var set = new List<Shape>();
            for (int i = 0; i < Shapes.Count; i++) set.Add((Shape)i);
            for (int i = set.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (set[i], set[j]) = (set[j], set[i]);
            }
            queue.AddRange(set);
        }
    }

    public struct Piece
    {
        public Shape Shape;
        public int Turn;
        public Vector2Int Position; // bottom-left of the shape's box on the board

        public IEnumerable<Vector2Int> Cells()
        {
            foreach (var c in Shapes.Cells(Shape, Turn)) yield return Position + c;
        }
    }

    /// <summary>
    ///     The falling-block puzzle. A board ten wide and twenty-two tall (two hidden rows on top). Pieces fall at a
    ///     speed set by the level, can be moved, turned (trying a few small shifts when the turn is blocked), held
    ///     once per piece, soft- or hard-dropped. A piece resting on something locks after half a second, and moving
    ///     or turning it resets that wait up to fifteen times. Full rows clear and score more the more go at once
    /// </summary>
    public sealed class Board
    {
        public const int Width = 10, Height = 22, Visible = 20;
        public const float LockDelay = 0.5f;
        public const int MaxLockResets = 15, LinesPerLevel = 10;
        public static readonly int[] LineScores = { 0, 100, 300, 500, 800 };

        // Shifts tried in order when a turn is blocked: in place, a step sideways, up one, two sideways
        public static readonly Vector2Int[] Kicks =
        {
            new Vector2Int(0, 0), new Vector2Int(-1, 0), new Vector2Int(1, 0), new Vector2Int(0, 1),
            new Vector2Int(-1, 1), new Vector2Int(1, 1), new Vector2Int(-2, 0), new Vector2Int(2, 0),
        };

        public readonly int[,] Cells = new int[Width, Height]; // 0 empty, else shape + 1
        public readonly Bag Bag;
        public Piece Current;
        public Shape? Held;
        public bool HoldUsed;
        public int Score, Lines, Level = 1, Pieces;
        public bool Over;
        public float FallTimer, LockTimer;
        public int LockResets;
        public readonly int[] Cleared = new int[5]; // how many singles, doubles...

        public event Action<int[]> RowsCleared; // the rows that went
        public event Action Locked;

        public Board(int seed)
        {
            Bag = new Bag(seed);
            SpawnNext();
        }

        /// <summary> Seconds per row at a level: a little faster each level, from 1 s to 0.05 s </summary>
        public static float FallInterval(int level) => Mathf.Max(0.05f, Mathf.Pow(0.8f - (level - 1) * 0.007f, level - 1));

        public bool Fits(Piece p)
        {
            foreach (var c in p.Cells())
                if (c.x < 0 || c.x >= Width || c.y < 0 || c.y >= Height || Cells[c.x, c.y] != 0) return false;
            return true;
        }

        public static Piece SpawnPiece(Shape s)
        {
            int box = Shapes.Box(s);
            return new Piece { Shape = s, Turn = 0, Position = new Vector2Int((Width - box + 1) / 2, Visible - (box == 4 ? 2 : 1)) };
        }

        void SpawnNext() => Spawn(Bag.Take());

        void Spawn(Shape s)
        {
            Current = SpawnPiece(s);
            FallTimer = 0f;
            LockTimer = 0f;
            LockResets = 0;
            if (!Fits(Current)) Over = true;
        }

        bool OnGround => !Fits(Shifted(Current, Vector2Int.down));

        static Piece Shifted(Piece p, Vector2Int by)
        {
            p.Position += by;
            return p;
        }

        void Moved()
        {
            if (!OnGround || LockResets >= MaxLockResets) return;
            LockTimer = 0f;
            LockResets++;
        }

        public bool Move(int dx)
        {
            if (Over) return false;
            var p = Shifted(Current, new Vector2Int(dx, 0));
            if (!Fits(p)) return false;
            Current = p;
            Moved();
            return true;
        }

        public bool Turn(int direction)
        {
            if (Over || Current.Shape == Shape.O) return Current.Shape == Shape.O;
            var turned = Current;
            turned.Turn = (turned.Turn + direction + 4) % 4;
            foreach (var k in Kicks)
            {
                var p = Shifted(turned, k);
                if (!Fits(p)) continue;
                Current = p;
                Moved();
                return true;
            }
            return false;
        }

        public bool Hold()
        {
            if (Over || HoldUsed) return false;
            var s = Current.Shape;
            if (Held.HasValue) Spawn(Held.Value);
            else SpawnNext();
            Held = s;
            HoldUsed = true;
            return true;
        }

        /// <summary> Where the piece would land, for the ghost </summary>
        public Piece Landing()
        {
            var p = Current;
            while (Fits(Shifted(p, Vector2Int.down))) p.Position.y--;
            return p;
        }

        public int HardDrop()
        {
            if (Over) return 0;
            var landing = Landing();
            int rows = Current.Position.y - landing.Position.y;
            Current = landing;
            Score += 2 * rows;
            Lock();
            return rows;
        }

        public void Step(bool softDrop, float dt)
        {
            if (Over) return;
            float interval = FallInterval(Level);
            if (softDrop) interval = Mathf.Min(interval, 0.05f);
            if (OnGround)
            {
                LockTimer += dt;
                if (LockTimer >= LockDelay) Lock();
                return;
            }
            FallTimer += dt;
            while (FallTimer >= interval && !OnGround)
            {
                FallTimer -= interval;
                Current.Position.y--;
                if (softDrop) Score += 1;
            }
            if (OnGround) FallTimer = 0f;
        }

        public void Lock()
        {
            foreach (var c in Current.Cells()) Cells[c.x, c.y] = (int)Current.Shape + 1;
            Pieces++;
            Locked?.Invoke();
            ClearRows();
            HoldUsed = false;
            // Locking entirely in the hidden rows ends the game, like a spawn that does not fit
            bool visible = false;
            foreach (var c in Current.Cells()) visible |= c.y < Visible;
            if (!visible) Over = true;
            else SpawnNext();
        }

        void ClearRows()
        {
            var full = new List<int>();
            for (int y = 0; y < Height; y++)
            {
                bool all = true;
                for (int x = 0; x < Width && all; x++) all = Cells[x, y] != 0;
                if (all) full.Add(y);
            }
            if (full.Count == 0) return;
            int write = 0;
            for (int y = 0; y < Height; y++)
            {
                if (full.Contains(y)) continue;
                for (int x = 0; x < Width; x++) Cells[x, write] = Cells[x, y];
                write++;
            }
            for (; write < Height; write++)
                for (int x = 0; x < Width; x++) Cells[x, write] = 0;
            Score += LineScores[full.Count] * Level;
            Cleared[full.Count]++;
            Lines += full.Count;
            Level = 1 + Lines / LinesPerLevel;
            RowsCleared?.Invoke(full.ToArray());
        }
    }

    /// <summary>
    ///     Tries every turn and column for the current piece, drops it on a copy of the board, and scores the result
    ///     by four features: rows cleared (good), total height, holes (empty cells under a filled one) and bumpiness
    ///     (height steps between neighbours). Then it plays the inputs to get there
    /// </summary>
    public sealed class BlockBot
    {
        public float HeightWeight = -0.5f, LinesWeight = 0.75f, HolesWeight = -0.4f, BumpWeight = -0.2f;
        public (int turn, int x)? Target;
        public float Thinking;
        public int Evaluated;

        public static int[] Heights(int[,] cells)
        {
            var h = new int[Board.Width];
            for (int x = 0; x < Board.Width; x++)
            for (int y = Board.Height - 1; y >= 0; y--)
                if (cells[x, y] != 0)
                {
                    h[x] = y + 1;
                    break;
                }
            return h;
        }

        public static int Holes(int[,] cells)
        {
            int holes = 0;
            for (int x = 0; x < Board.Width; x++)
            {
                bool roof = false;
                for (int y = Board.Height - 1; y >= 0; y--)
                {
                    if (cells[x, y] != 0) roof = true;
                    else if (roof) holes++;
                }
            }
            return holes;
        }

        public float Evaluate(int[,] cells, int lines)
        {
            var h = Heights(cells);
            int total = 0, bump = 0;
            for (int x = 0; x < Board.Width; x++)
            {
                total += h[x];
                if (x > 0) bump += Mathf.Abs(h[x] - h[x - 1]);
            }
            return HeightWeight * total + LinesWeight * lines + HolesWeight * Holes(cells) + BumpWeight * bump;
        }

        /// <summary> The best turn and column for a piece on a board </summary>
        public (int turn, int x, float score) Best(Board board, Piece piece)
        {
            float best = float.MinValue;
            (int, int) choice = (piece.Turn, piece.Position.x);
            Evaluated = 0;
            int turns = piece.Shape == Shape.O ? 1 : piece.Shape == Shape.I || piece.Shape == Shape.S || piece.Shape == Shape.Z ? 2 : 4;
            for (int t = 0; t < turns; t++)
            for (int x = -2; x < Board.Width; x++)
            {
                var p = piece;
                p.Turn = t;
                p.Position = new Vector2Int(x, Board.Height - 4);
                if (!board.Fits(p)) continue;
                while (board.Fits(Down(p))) p.Position.y--;
                var cells = (int[,])board.Cells.Clone();
                foreach (var c in p.Cells()) cells[c.x, c.y] = 1;
                int lines = ClearCopy(cells);
                float score = Evaluate(cells, lines);
                Evaluated++;
                if (score > best)
                {
                    best = score;
                    choice = (t, x);
                }
            }
            return (choice.Item1, choice.Item2, best);
        }

        static Piece Down(Piece p)
        {
            p.Position.y--;
            return p;
        }

        static int ClearCopy(int[,] cells)
        {
            int lines = 0;
            for (int y = Board.Height - 1; y >= 0; y--)
            {
                bool full = true;
                for (int x = 0; x < Board.Width && full; x++) full = cells[x, y] != 0;
                if (!full) continue;
                lines++;
                for (int yy = y; yy < Board.Height - 1; yy++)
                    for (int x = 0; x < Board.Width; x++) cells[x, yy] = cells[x, yy + 1];
                for (int x = 0; x < Board.Width; x++) cells[x, Board.Height - 1] = 0;
            }
            return lines;
        }

        /// <summary> One input towards the target: turn first, then slide, then drop. Returns true when it dropped </summary>
        public bool Play(Board board)
        {
            if (board.Over) return false;
            if (Target == null)
            {
                var (t, x, _) = Best(board, board.Current);
                Target = (t, x);
            }
            var (turn, col) = Target.Value;
            if (board.Current.Turn != turn)
            {
                if (!board.Turn(1)) return Drop(board);
                return false;
            }
            if (board.Current.Position.x != col)
            {
                if (!board.Move(Math.Sign(col - board.Current.Position.x))) return Drop(board);
                return false;
            }
            return Drop(board);
        }

        bool Drop(Board board)
        {
            board.HardDrop();
            Target = null;
            return true;
        }
    }
}
