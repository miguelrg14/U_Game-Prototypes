// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;

namespace Prototypes.QuarterTurn
{
    /// <summary> A layer that turns: which axis (0 x, 1 y, 2 z), which layer counting from the negative side, and how many quarters </summary>
    public readonly struct Turn
    {
        public readonly int Axis, Layer, Quarters;
        public Turn(int axis, int layer, int quarters) { Axis = axis; Layer = layer; Quarters = quarters & 3; }
        public Turn Back => new Turn(Axis, Layer, 4 - Quarters);
    }

    /// <summary>
    /// A cube of any size as a bag of stickers. Nothing is typed by hand: every turn is worked out by turning the place of
    /// each sticker in space, and everything the solvers know about corners and edges is read from here
    /// Faces: 0 right (+x), 1 left, 2 up (+y), 3 down, 4 back (+z), 5 front. A colour is the face where it belongs
    /// </summary>
    public sealed class Cube
    {
        public const string Letters = "RLUDBF";
        public readonly int Size;
        public readonly byte[] Stickers;
        readonly byte[] spare;
        static readonly Dictionary<int, int[]> Known = new Dictionary<int, int[]>();

        public Cube(int size) { Size = size; Stickers = new byte[6 * size * size]; spare = new byte[Stickers.Length]; for (int i = 0; i < Stickers.Length; i++) Stickers[i] = (byte)(i / (size * size)); }
        public Cube(Cube other) : this(other.Size) => Array.Copy(other.Stickers, Stickers, Stickers.Length);

        /// <summary> The number of the sticker at a cell (x, y, z) looking towards a face </summary>
        public static int Index(int size, int face, int x, int y, int z) { int a = face >> 1; int u = a == 0 ? y : a == 1 ? z : x, v = a == 0 ? z : a == 1 ? x : y; return (face * size + u) * size + v; }

        public static (int x, int y, int z) Cell(int size, int index)
        {
            int face = index / (size * size), u = index / size % size, v = index % size, w = (face & 1) == 0 ? size - 1 : 0;
            return (face >> 1) switch { 0 => (w, u, v), 1 => (v, w, u), _ => (u, v, w) };
        }

        /// <summary> For each place, the place where its new sticker comes from </summary>
        static int[] From(int size, Turn turn)
        {
            int key = ((size * 3 + turn.Axis) * 8 + turn.Layer) * 4 + turn.Quarters;
            lock (Known)
            {
                if (Known.TryGetValue(key, out var from)) return from;
                from = new int[6 * size * size];
                for (int i = 0; i < from.Length; i++)
                {
                    var (x, y, z) = Cell(size, i); int face = i / (size * size), to = i;
                    if ((turn.Axis == 0 ? x : turn.Axis == 1 ? y : z) == turn.Layer) { for (int q = 0; q < turn.Quarters; q++) { (x, y, z) = Quarter(size - 1, turn.Axis, x, y, z); face = Quarter(turn.Axis, face); } to = Index(size, face, x, y, z); }
                    from[to] = i;
                }
                return Known[key] = from;
            }
        }

        static (int, int, int) Quarter(int last, int axis, int x, int y, int z) => axis == 0 ? (x, last - z, y) : axis == 1 ? (z, y, last - x) : (last - y, x, z);

        /// <summary> Where a face looks after a quarter around an axis: as Unity turns, clockwise seen from the end of the axis </summary>
        public static int Quarter(int axis, int face) { int a = face >> 1; if (a == axis) return face; bool first = a == (axis + 1) % 3; return first ? ((axis + 2) % 3) * 2 + (face & 1) : ((axis + 1) % 3) * 2 + ((face & 1) ^ 1); }

        public void Do(Turn turn) { var from = From(Size, turn); Array.Copy(Stickers, spare, spare.Length); for (int i = 0; i < from.Length; i++) Stickers[i] = spare[from[i]]; }
        public void Do(IEnumerable<int> moves) { foreach (int m in moves) Do(Face(Size, m)); }

        /// <summary> The whole cube in the hand, not a layer </summary>
        public void Roll(int axis, int quarters) { for (int l = 0; l < Size; l++) Do(new Turn(axis, l, quarters)); }

        public bool Solved { get { int n = Size * Size; for (int i = 0; i < Stickers.Length; i++) if (Stickers[i] != Stickers[i / n * n]) return false; return true; } }
        public bool Same(Cube other) { for (int i = 0; i < Stickers.Length; i++) if (Stickers[i] != other.Stickers[i]) return false; return true; }

        // ───────────────────────────── Moves of a face, as they are written ─────────────────────────────

        /// <summary> Move 3f + t - 1: face f turned t quarters clockwise, seen from outside </summary>
        public static Turn Face(int size, int move) { int f = move / 3, t = move % 3 + 1; return new Turn(f >> 1, (f & 1) == 0 ? size - 1 : 0, (f & 1) == 0 ? t : 4 - t); }
        public static int Undo(int move) => move / 3 * 3 + 2 - move % 3;
        public static string Name(int move) => Letters[move / 3] + (move % 3 == 0 ? "" : move % 3 == 1 ? "2" : "'");
        public static string Write(IEnumerable<int> moves) { var s = new System.Text.StringBuilder(); foreach (int m in moves) { if (s.Length > 0) s.Append(' '); s.Append(Name(m)); } return s.ToString(); }
        public static int[] Read(string text) { var l = new List<int>(); foreach (var w in text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)) l.Add(Letters.IndexOf(w[0]) * 3 + (w.Length == 1 ? 0 : w[1] == '2' ? 1 : 2)); return l.ToArray(); }

        /// <summary> The same cube held so that each centre of a cube of three is at home, and which face each colour is on now </summary>
        public Cube Upright(out int[] where)
        {
            where = new int[6]; int middle = Size * Size / 2; for (int f = 0; f < 6; f++) where[Stickers[f * Size * Size + middle]] = f;
            var c = new Cube(this);
            for (int i = 0; i < 4 && c.Stickers[2 * Size * Size + middle] != 2; i++) c.Roll(0, 1);
            for (int i = 0; i < 4 && c.Stickers[2 * Size * Size + middle] != 2; i++) c.Roll(2, 1);
            for (int i = 0; i < 4 && c.Stickers[middle] != 0; i++) c.Roll(1, 1);
            if (c.Stickers[2 * Size * Size + middle] == 2 && c.Stickers[middle] == 0) return c;
            throw new InvalidOperationException("A cube with its centres swapped");
        }
    }

    /// <summary> A cube of three as its pieces: which corner and which edge is in each place, and how it is twisted </summary>
    public sealed class Pieces
    {
        public readonly byte[] Corner = new byte[8], Twist = new byte[8], Edge = new byte[12], Flip = new byte[12];
        static readonly int[][] Corners = new int[8][], Edges = new int[12][]; // stickers of each place; the first one says how a piece is twisted
        static readonly int[] CornerOf = new int[64], EdgeOf = new int[64];    // by the set of its colours
        public static readonly Pieces[] Moves = new Pieces[18];

        static Pieces()
        {
            for (int i = 0; i < 8; i++)
            {
                int x = (i & 1) * 2, y = i < 4 ? 2 : 0, z = (i >> 1 & 1) * 2, fx = x > 0 ? 0 : 1, fy = y > 0 ? 2 : 3, fz = z > 0 ? 4 : 5; bool odd = (x + y + z) / 2 % 2 == 1;
                int Of(int f) => Cube.Index(3, f, x, y, z); Corners[i] = odd ? new[] { Of(fy), Of(fz), Of(fx) } : new[] { Of(fy), Of(fx), Of(fz) }; CornerOf[1 << fx | 1 << fy | 1 << fz & 63] = i;
            }
            for (int i = 0; i < 12; i++)
            {
                // 0-3 up, 4-7 down, 8-11 the slice in the middle
                int side = i & 3, y = i < 4 ? 2 : i < 8 ? 0 : 1, x, z, a, b;
                if (i < 8) { x = side == 0 ? 2 : side == 1 ? 0 : 1; z = side == 2 ? 2 : side == 3 ? 0 : 1; a = y > 0 ? 2 : 3; b = side == 0 ? 0 : side == 1 ? 1 : side == 2 ? 4 : 5; }
                else { x = (side & 1) * 2; z = (side >> 1) * 2; a = z > 0 ? 4 : 5; b = x > 0 ? 0 : 1; }
                Edges[i] = new[] { Cube.Index(3, a, x, y, z), Cube.Index(3, b, x, y, z) }; EdgeOf[1 << a | 1 << b] = i;
            }
            for (int m = 0; m < 18; m++) { var c = new Cube(3); c.Do(Cube.Face(3, m)); Moves[m] = new Pieces(c); }
        }

        public Pieces() { for (int i = 0; i < 12; i++) { Edge[i] = (byte)i; if (i < 8) Corner[i] = (byte)i; } }
        public Pieces(Pieces p) { Array.Copy(p.Corner, Corner, 8); Array.Copy(p.Twist, Twist, 8); Array.Copy(p.Edge, Edge, 12); Array.Copy(p.Flip, Flip, 12); }

        /// <summary> Read from the stickers of a cube with its centres at home </summary>
        public Pieces(Cube cube)
        {
            var s = cube.Stickers;
            for (int i = 0; i < 8; i++) { var c = Corners[i]; Corner[i] = (byte)CornerOf[1 << s[c[0]] | 1 << s[c[1]] | 1 << s[c[2]]]; for (int k = 0; k < 3; k++) if (s[c[k]] >> 1 == 1) Twist[i] = (byte)k; }
            for (int i = 0; i < 12; i++) { var e = Edges[i]; int p = EdgeOf[1 << s[e[0]] | 1 << s[e[1]]]; Edge[i] = (byte)p; Flip[i] = (byte)(s[e[0]] == Edges[p][0] / 9 ? 0 : 1); }
        }

        /// <summary> First this, then the other </summary>
        public static Pieces operator *(Pieces a, Pieces b)
        {
            var r = new Pieces();
            for (int i = 0; i < 8; i++) { int f = b.Corner[i]; r.Corner[i] = a.Corner[f]; r.Twist[i] = (byte)((a.Twist[f] + b.Twist[i]) % 3); }
            for (int i = 0; i < 12; i++) { int f = b.Edge[i]; r.Edge[i] = a.Edge[f]; r.Flip[i] = (byte)(a.Flip[f] ^ b.Flip[i]); }
            return r;
        }

        public Pieces Inverse()
        {
            var r = new Pieces();
            for (int i = 0; i < 8; i++) { r.Corner[Corner[i]] = (byte)i; r.Twist[Corner[i]] = (byte)((3 - Twist[i]) % 3); }
            for (int i = 0; i < 12; i++) { r.Edge[Edge[i]] = (byte)i; r.Flip[Edge[i]] = Flip[i]; }
            return r;
        }

        public static Pieces Of(IEnumerable<int> moves) { var p = new Pieces(); foreach (int m in moves) p *= Moves[m]; return p; }
        public bool Solved { get { for (int i = 0; i < 12; i++) if (Edge[i] != i || Flip[i] != 0 || i < 8 && (Corner[i] != i || Twist[i] != 0)) return false; return true; } }
        public bool Same(Pieces p) { for (int i = 0; i < 12; i++) if (Edge[i] != p.Edge[i] || Flip[i] != p.Flip[i] || i < 8 && (Corner[i] != p.Corner[i] || Twist[i] != p.Twist[i])) return false; return true; }
    }
}
