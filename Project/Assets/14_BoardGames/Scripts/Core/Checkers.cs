// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;

namespace Prototypes.BoardGames
{
    /// <summary> A checkers move: the squares it passes through, and the pieces it jumps </summary>
    public sealed class CheckersMove
    {
        public readonly List<int> Path = new List<int>();
        public readonly List<int> Captured = new List<int>();
        public int From => Path[0];
        public int To => Path[Path.Count - 1];
        public override string ToString() => string.Join(Captured.Count > 0 ? "x" : "-", Path.ConvertAll(Chess.Square));
    }

    /// <summary>
    ///     Draughts on the dark squares of an 8×8 board, by the English rules: men step diagonally forwards, kings
    ///     both ways; a capture jumps an enemy piece to the empty square beyond, and capturing is compulsory. A jump
    ///     must go on while it can, so one move may take several pieces. A man reaching the far row becomes a king
    ///     and the move ends there. Pieces are 1 man, 2 king, positive for the light side (which moves up)
    /// </summary>
    public sealed class Checkers
    {
        public readonly sbyte[] Squares = new sbyte[64];
        public int Side = 1;
        public int QuietMoves; // moves without a capture or a man moving, for the draw rule

        public static bool Dark(int sq) => (Chess.File(sq) + Chess.Rank(sq)) % 2 == 0;

        public static Checkers Start()
        {
            var c = new Checkers();
            for (int sq = 0; sq < 64; sq++)
            {
                if (!Dark(sq)) continue;
                if (Chess.Rank(sq) < 3) c.Squares[sq] = 1;
                else if (Chess.Rank(sq) > 4) c.Squares[sq] = -1;
            }
            return c;
        }

        public Checkers Clone()
        {
            var c = new Checkers { Side = Side, QuietMoves = QuietMoves };
            Array.Copy(Squares, c.Squares, 64);
            return c;
        }

        static readonly int[] Diagonals = { 9, 7, -7, -9 };

        static bool Step(int from, int d, out int to)
        {
            to = from + d;
            return to >= 0 && to < 64 && Math.Abs(Chess.File(to) - Chess.File(from)) == 1;
        }

        bool Allowed(int piece, int d) => Math.Abs(piece) == 2 || (d > 0) == (piece > 0);

        public List<CheckersMove> LegalMoves()
        {
            var jumps = new List<CheckersMove>();
            for (int sq = 0; sq < 64; sq++)
                if (Squares[sq] * Side > 0)
                {
                    var path = new CheckersMove();
                    path.Path.Add(sq);
                    Jumps(sq, Squares[sq], path, jumps);
                }
            if (jumps.Count > 0) return jumps; // a capture must be taken
            var steps = new List<CheckersMove>();
            for (int sq = 0; sq < 64; sq++)
            {
                int p = Squares[sq];
                if (p * Side <= 0) continue;
                foreach (int d in Diagonals)
                {
                    if (!Allowed(p, d) || !Step(sq, d, out int to) || Squares[to] != 0) continue;
                    var m = new CheckersMove();
                    m.Path.Add(sq);
                    m.Path.Add(to);
                    steps.Add(m);
                }
            }
            return steps;
        }

        /// <summary> Extends a jump as far as it goes; every maximal sequence is one move </summary>
        void Jumps(int at, int piece, CheckersMove sofar, List<CheckersMove> into)
        {
            bool extended = false;
            foreach (int d in Diagonals)
            {
                if (!Allowed(piece, d) || !Step(at, d, out int over) || !Step(over, d, out int land)) continue;
                if (Squares[over] * Side >= 0 || sofar.Captured.Contains(over)) continue;
                if (Squares[land] != 0 && land != sofar.From) continue;
                var next = new CheckersMove();
                next.Path.AddRange(sofar.Path);
                next.Captured.AddRange(sofar.Captured);
                next.Path.Add(land);
                next.Captured.Add(over);
                extended = true;
                // Crowning ends the move
                bool crowned = Math.Abs(piece) == 1 && Chess.Rank(land) == (piece > 0 ? 7 : 0);
                if (crowned) into.Add(next);
                else Jumps(land, piece, next, into);
            }
            if (!extended && sofar.Captured.Count > 0) into.Add(sofar);
        }

        public Checkers Play(CheckersMove m)
        {
            var c = Clone();
            int piece = Squares[m.From];
            c.Squares[m.From] = 0;
            foreach (int x in m.Captured) c.Squares[x] = 0;
            if (Math.Abs(piece) == 1 && Chess.Rank(m.To) == (piece > 0 ? 7 : 0)) piece *= 2;
            c.Squares[m.To] = (sbyte)piece;
            c.QuietMoves = m.Captured.Count > 0 || Math.Abs(Squares[m.From]) == 1 ? 0 : QuietMoves + 1;
            c.Side = -Side;
            return c;
        }

        /// <summary> 1 or −1 for the side that won, 0 for a draw (80 king moves without a capture), null while playing </summary>
        public int? Result(List<CheckersMove> legal = null)
        {
            legal ??= LegalMoves();
            if (legal.Count == 0) return -Side; // no move left: that side loses
            if (QuietMoves >= 80) return 0;
            return null;
        }

        public int Count(int side, bool kings)
        {
            int n = 0;
            foreach (sbyte p in Squares)
                if (p * side > 0 && (Math.Abs(p) == 2) == kings) n++;
            return n;
        }
    }

    /// <summary> Alpha-beta over checkers moves, scoring men 100, kings 160, and a little for men that have advanced </summary>
    public sealed class CheckersAi
    {
        public int Depth = 6;
        public int Nodes;

        public static int Evaluate(Checkers c)
        {
            int score = 0;
            for (int sq = 0; sq < 64; sq++)
            {
                int p = c.Squares[sq];
                if (p == 0) continue;
                int side = Math.Sign(p);
                int forward = side > 0 ? Chess.Rank(sq) : 7 - Chess.Rank(sq);
                int value = Math.Abs(p) == 2 ? 160 : 100 + forward * 3;
                // Men on the back row guard against crowning; pieces on the edge are safer from capture
                if (Math.Abs(p) == 1 && forward == 0) value += 6;
                if (Chess.File(sq) == 0 || Chess.File(sq) == 7) value += 3;
                score += side * value;
            }
            return score;
        }

        public CheckersMove Best(Checkers board, out int score)
        {
            Nodes = 0;
            var moves = board.LegalMoves();
            CheckersMove best = null;
            int alpha = -1000000;
            foreach (var m in moves)
            {
                int s = -Search(board.Play(m), Depth - 1, -1000000, -alpha, 1);
                if (best == null || s > alpha)
                {
                    alpha = s;
                    best = m;
                }
            }
            score = alpha;
            return best;
        }

        int Search(Checkers c, int depth, int alpha, int beta, int ply)
        {
            Nodes++;
            var moves = c.LegalMoves();
            if (moves.Count == 0) return -100000 + ply;
            // Keep searching while captures are forced, so the score never stops mid-exchange
            if (depth <= 0 && moves[0].Captured.Count == 0) return Evaluate(c) * c.Side;
            foreach (var m in moves)
            {
                int s = -Search(c.Play(m), depth - 1, -beta, -alpha, ply + 1);
                if (s >= beta) return beta;
                if (s > alpha) alpha = s;
            }
            return alpha;
        }
    }
}
