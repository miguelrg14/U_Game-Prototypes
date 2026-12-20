// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using System.Text;

namespace Prototypes.BoardGames
{
    public enum ChessStatus { Playing, Checkmate, Stalemate, FiftyMoves, Material }

    public readonly struct ChessMove : IEquatable<ChessMove>
    {
        public readonly sbyte From, To;
        public readonly sbyte Promotion; // 0, or the piece type a pawn becomes

        public ChessMove(int from, int to, int promotion = 0)
        {
            From = (sbyte)from;
            To = (sbyte)to;
            Promotion = (sbyte)promotion;
        }

        public bool Equals(ChessMove o) => From == o.From && To == o.To && Promotion == o.Promotion;
        public override bool Equals(object obj) => obj is ChessMove m && Equals(m);
        public override int GetHashCode() => From * 4096 + To * 8 + Promotion;

        /// <summary> Coordinate notation, such as e2e4 or e7e8q </summary>
        public override string ToString() => Chess.Square(From) + Chess.Square(To) + (Promotion == 0 ? "" : "pnbrqk"[Promotion - 1].ToString());
    }

    /// <summary>
    ///     Chess with every rule: castling (not out of, through or into check), en passant, promotion, check, mate,
    ///     stalemate, the fifty-move rule and bare kings. Squares 0–63 from a1 to h8; pieces are 1 pawn, 2 knight,
    ///     3 bishop, 4 rook, 5 queen, 6 king, positive for white. A move makes a new board, so the search never has
    ///     to undo anything
    /// </summary>
    public sealed class Chess
    {
        public const int Pawn = 1, Knight = 2, Bishop = 3, Rook = 4, Queen = 5, King = 6;
        public const string Start = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";

        public readonly sbyte[] Squares = new sbyte[64];
        public int Side = 1;        // 1 white to move, −1 black
        public int Castling;        // 1 white short, 2 white long, 4 black short, 8 black long
        public int EnPassant = -1;  // the square a pawn could capture onto, or −1
        public int HalfMoves, FullMoves = 1;

        static readonly int[] KnightSteps = { 17, 15, 10, 6, -6, -10, -15, -17 };
        static readonly int[] KingSteps = { 1, -1, 8, -8, 9, 7, -7, -9 };
        static readonly int[] RookDirs = { 1, -1, 8, -8 };
        static readonly int[] BishopDirs = { 9, 7, -7, -9 };

        public static int File(int sq) => sq & 7;
        public static int Rank(int sq) => sq >> 3;
        public static string Square(int sq) => $"{(char)('a' + File(sq))}{Rank(sq) + 1}";

        public Chess Clone()
        {
            var c = new Chess { Side = Side, Castling = Castling, EnPassant = EnPassant, HalfMoves = HalfMoves, FullMoves = FullMoves };
            Array.Copy(Squares, c.Squares, 64);
            return c;
        }

        public static Chess FromFen(string fen)
        {
            var c = new Chess();
            var parts = fen.Split(' ');
            int rank = 7, file = 0;
            foreach (char ch in parts[0])
            {
                if (ch == '/')
                {
                    rank--;
                    file = 0;
                }
                else if (char.IsDigit(ch)) file += ch - '0';
                else
                {
                    int type = "pnbrqk".IndexOf(char.ToLower(ch)) + 1;
                    c.Squares[rank * 8 + file] = (sbyte)(char.IsUpper(ch) ? type : -type);
                    file++;
                }
            }
            c.Side = parts.Length > 1 && parts[1] == "b" ? -1 : 1;
            if (parts.Length > 2)
                foreach (char ch in parts[2])
                    c.Castling |= ch switch { 'K' => 1, 'Q' => 2, 'k' => 4, 'q' => 8, _ => 0 };
            if (parts.Length > 3 && parts[3] != "-") c.EnPassant = (parts[3][1] - '1') * 8 + parts[3][0] - 'a';
            if (parts.Length > 4) int.TryParse(parts[4], out c.HalfMoves);
            if (parts.Length > 5) int.TryParse(parts[5], out c.FullMoves);
            return c;
        }

        public string ToFen()
        {
            var sb = new StringBuilder();
            for (int r = 7; r >= 0; r--)
            {
                int empty = 0;
                for (int f = 0; f < 8; f++)
                {
                    int p = Squares[r * 8 + f];
                    if (p == 0)
                    {
                        empty++;
                        continue;
                    }
                    if (empty > 0) sb.Append(empty);
                    empty = 0;
                    char ch = "pnbrqk"[Math.Abs(p) - 1];
                    sb.Append(p > 0 ? char.ToUpper(ch) : ch);
                }
                if (empty > 0) sb.Append(empty);
                if (r > 0) sb.Append('/');
            }
            sb.Append(Side > 0 ? " w " : " b ");
            string castle = (Castling & 1) != 0 ? "K" : "";
            castle += (Castling & 2) != 0 ? "Q" : "";
            castle += (Castling & 4) != 0 ? "k" : "";
            castle += (Castling & 8) != 0 ? "q" : "";
            sb.Append(castle.Length == 0 ? "-" : castle);
            sb.Append(' ').Append(EnPassant < 0 ? "-" : Square(EnPassant));
            sb.Append(' ').Append(HalfMoves).Append(' ').Append(FullMoves);
            return sb.ToString();
        }

        public int KingSquare(int side)
        {
            for (int i = 0; i < 64; i++)
                if (Squares[i] == King * side) return i;
            return -1;
        }

        /// <summary> Is the square attacked by any piece of the side? Looks outwards from the square </summary>
        public bool Attacked(int sq, int by)
        {
            int f = File(sq);
            // Pawns attack diagonally forwards, so look diagonally backwards from the square
            int pawnRow = by > 0 ? -8 : 8;
            if (f > 0 && In(sq + pawnRow - 1) && Squares[sq + pawnRow - 1] == Pawn * by) return true;
            if (f < 7 && In(sq + pawnRow + 1) && Squares[sq + pawnRow + 1] == Pawn * by) return true;
            foreach (int s in KnightSteps)
            {
                int t = sq + s;
                if (In(t) && Math.Abs(File(t) - f) <= 2 && Squares[t] == Knight * by) return true;
            }
            foreach (int s in KingSteps)
            {
                int t = sq + s;
                if (In(t) && Math.Abs(File(t) - f) <= 1 && Squares[t] == King * by) return true;
            }
            if (Slides(sq, RookDirs, Rook * by, Queen * by)) return true;
            return Slides(sq, BishopDirs, Bishop * by, Queen * by);
        }

        bool Slides(int sq, int[] dirs, int a, int b)
        {
            foreach (int d in dirs)
            {
                int t = sq;
                while (true)
                {
                    int prev = t;
                    t += d;
                    if (!In(t) || Math.Abs(File(t) - File(prev)) > 1) break;
                    int p = Squares[t];
                    if (p == 0) continue;
                    if (p == a || p == b) return true;
                    break;
                }
            }
            return false;
        }

        static bool In(int sq) => sq >= 0 && sq < 64;

        public bool InCheck(int side) => Attacked(KingSquare(side), -side);

        /// <summary> Moves that follow how the pieces move, before checking whether they leave the king in check </summary>
        public void PseudoMoves(List<ChessMove> moves, bool capturesOnly = false)
        {
            for (int sq = 0; sq < 64; sq++)
            {
                int p = Squares[sq] * Side;
                if (p <= 0) continue;
                int f = File(sq);
                switch (p)
                {
                    case Pawn:
                        PawnMoves(moves, sq, capturesOnly);
                        break;
                    case Knight:
                        foreach (int s in KnightSteps)
                        {
                            int t = sq + s;
                            if (In(t) && Math.Abs(File(t) - f) <= 2) Add(moves, sq, t, capturesOnly);
                        }
                        break;
                    case King:
                        foreach (int s in KingSteps)
                        {
                            int t = sq + s;
                            if (In(t) && Math.Abs(File(t) - f) <= 1) Add(moves, sq, t, capturesOnly);
                        }
                        if (!capturesOnly) CastlingMoves(moves, sq);
                        break;
                    default:
                        if (p == Rook || p == Queen) SlideMoves(moves, sq, RookDirs, capturesOnly);
                        if (p == Bishop || p == Queen) SlideMoves(moves, sq, BishopDirs, capturesOnly);
                        break;
                }
            }
        }

        void Add(List<ChessMove> moves, int from, int to, bool capturesOnly)
        {
            int target = Squares[to] * Side;
            if (target > 0) return;
            if (capturesOnly && target == 0) return;
            moves.Add(new ChessMove(from, to));
        }

        void SlideMoves(List<ChessMove> moves, int sq, int[] dirs, bool capturesOnly)
        {
            foreach (int d in dirs)
            {
                int t = sq;
                while (true)
                {
                    int prev = t;
                    t += d;
                    if (!In(t) || Math.Abs(File(t) - File(prev)) > 1) break;
                    int target = Squares[t] * Side;
                    if (target > 0) break;
                    if (target < 0 || !capturesOnly) moves.Add(new ChessMove(sq, t));
                    if (target < 0) break;
                }
            }
        }

        void PawnMoves(List<ChessMove> moves, int sq, bool capturesOnly)
        {
            int up = 8 * Side, f = File(sq), r = Rank(sq);
            int startRank = Side > 0 ? 1 : 6, lastRank = Side > 0 ? 7 : 0;
            int one = sq + up;
            if (!In(one)) return;
            if (Squares[one] == 0 && (!capturesOnly || Rank(one) == lastRank))
            {
                AddPawn(moves, sq, one, lastRank);
                if (r == startRank && Squares[one + up] == 0 && !capturesOnly) moves.Add(new ChessMove(sq, one + up));
            }
            for (int side = -1; side <= 1; side += 2)
            {
                if (f + side < 0 || f + side > 7) continue;
                int t = one + side;
                if (Squares[t] * Side < 0 || t == EnPassant) AddPawn(moves, sq, t, lastRank);
            }
        }

        static void AddPawn(List<ChessMove> moves, int from, int to, int lastRank)
        {
            if (Rank(to) != lastRank)
            {
                moves.Add(new ChessMove(from, to));
                return;
            }
            for (int p = Queen; p >= Knight; p--) moves.Add(new ChessMove(from, to, p));
        }

        void CastlingMoves(List<ChessMove> moves, int sq)
        {
            int home = Side > 0 ? 4 : 60;
            if (sq != home || Attacked(sq, -Side)) return;
            int shortRight = Side > 0 ? 1 : 4, longRight = Side > 0 ? 2 : 8;
            if ((Castling & shortRight) != 0 && Squares[sq + 1] == 0 && Squares[sq + 2] == 0 && Squares[sq + 3] == Rook * Side &&
                !Attacked(sq + 1, -Side) && !Attacked(sq + 2, -Side))
                moves.Add(new ChessMove(sq, sq + 2));
            if ((Castling & longRight) != 0 && Squares[sq - 1] == 0 && Squares[sq - 2] == 0 && Squares[sq - 3] == 0 && Squares[sq - 4] == Rook * Side &&
                !Attacked(sq - 1, -Side) && !Attacked(sq - 2, -Side))
                moves.Add(new ChessMove(sq, sq - 2));
        }

        public List<ChessMove> LegalMoves(bool capturesOnly = false)
        {
            var pseudo = new List<ChessMove>(48);
            PseudoMoves(pseudo, capturesOnly);
            var legal = new List<ChessMove>(pseudo.Count);
            foreach (var m in pseudo)
                if (!Play(m).InCheck(Side)) legal.Add(m);
            return legal;
        }

        /// <summary> The board after a move (the move is taken to be legal) </summary>
        public Chess Play(ChessMove m)
        {
            var c = Clone();
            int piece = Squares[m.From], type = Math.Abs(piece);
            bool capture = Squares[m.To] != 0;
            c.Squares[m.To] = (sbyte)(m.Promotion != 0 ? m.Promotion * Side : piece);
            c.Squares[m.From] = 0;
            if (type == Pawn && m.To == EnPassant)
            {
                c.Squares[m.To - 8 * Side] = 0;
                capture = true;
            }
            if (type == King && Math.Abs(m.To - m.From) == 2)
            {
                // The rook jumps over the king
                bool shortSide = m.To > m.From;
                int rookFrom = shortSide ? m.From + 3 : m.From - 4, rookTo = shortSide ? m.From + 1 : m.From - 1;
                c.Squares[rookTo] = c.Squares[rookFrom];
                c.Squares[rookFrom] = 0;
            }
            c.EnPassant = type == Pawn && Math.Abs(m.To - m.From) == 16 ? (m.From + m.To) / 2 : -1;
            // Any move from or to a corner or a king square takes the matching castling rights away
            c.Castling &= ~(RightsLost(m.From) | RightsLost(m.To));
            c.HalfMoves = type == Pawn || capture ? 0 : HalfMoves + 1;
            if (Side < 0) c.FullMoves++;
            c.Side = -Side;
            return c;
        }

        static int RightsLost(int sq) => sq switch { 4 => 3, 7 => 1, 0 => 2, 60 => 12, 63 => 4, 56 => 8, _ => 0 };

        public ChessStatus Status(List<ChessMove> legal = null)
        {
            legal ??= LegalMoves();
            if (legal.Count == 0) return InCheck(Side) ? ChessStatus.Checkmate : ChessStatus.Stalemate;
            if (HalfMoves >= 100) return ChessStatus.FiftyMoves;
            // Bare kings, or a king and one minor piece against a king
            int minor = 0, other = 0;
            foreach (sbyte p in Squares)
            {
                int t = Math.Abs(p);
                if (t == Knight || t == Bishop) minor++;
                else if (t != 0 && t != King) other++;
            }
            if (other == 0 && minor <= 1) return ChessStatus.Material;
            return ChessStatus.Playing;
        }

        /// <summary> Counts the leaf positions of every legal line of a given length: the standard check of a move generator </summary>
        public long Perft(int depth)
        {
            var moves = LegalMoves();
            if (depth == 1) return moves.Count;
            long n = 0;
            foreach (var m in moves) n += Play(m).Perft(depth - 1);
            return n;
        }
    }

    /// <summary>
    ///     Alpha-beta search with a quiescence search over captures at the leaves, so it does not stop in the middle of
    ///     an exchange. Captures are tried first, the most valuable victim by the least valuable attacker. The score
    ///     is material plus small bonuses for central knights and bishops, advanced pawns and a sheltered king
    /// </summary>
    public sealed class ChessAi
    {
        public static readonly int[] Value = { 0, 100, 320, 330, 500, 900, 0 };
        public const int Mate = 100000;
        public int Nodes;
        public int Depth = 3;

        static int Centre(int sq)
        {
            int f = Chess.File(sq), r = Chess.Rank(sq);
            int df = Math.Max(3 - f, f - 4), dr = Math.Max(3 - r, r - 4);
            return 3 - Math.Max(df, dr); // 3 in the middle four squares, 0 on the edge
        }

        /// <summary> From white's side: positive is good for white </summary>
        public static int Evaluate(Chess c)
        {
            int score = 0, material = 0;
            for (int sq = 0; sq < 64; sq++)
            {
                int p = c.Squares[sq];
                if (p == 0) continue;
                int side = Math.Sign(p), type = Math.Abs(p);
                material += type != Chess.King && type != Chess.Pawn ? Value[type] : 0;
                int bonus = Value[type];
                int forward = side > 0 ? Chess.Rank(sq) : 7 - Chess.Rank(sq);
                switch (type)
                {
                    case Chess.Pawn: bonus += forward * forward * 2 + (Centre(sq) >= 2 ? 10 : 0); break;
                    case Chess.Knight: bonus += Centre(sq) * 10 - 10; break;
                    case Chess.Bishop: bonus += Centre(sq) * 5; break;
                    case Chess.Rook: bonus += forward == 6 ? 20 : 0; break;
                    case Chess.Queen: bonus += Centre(sq) * 2; break;
                }
                score += side * bonus;
            }
            // The king hides early and walks to the middle once the board empties
            for (int side = -1; side <= 1; side += 2)
            {
                int k = c.KingSquare(side);
                if (k < 0) continue;
                int back = side > 0 ? Chess.Rank(k) : 7 - Chess.Rank(k);
                score += side * (material > 2600 ? -back * 15 + (Chess.File(k) is 2 or 6 ? 15 : 0) : Centre(k) * 10);
            }
            return score;
        }

        static int Order(Chess c, ChessMove m)
        {
            int victim = Math.Abs(c.Squares[m.To]);
            int attacker = Math.Abs(c.Squares[m.From]);
            return (victim > 0 ? 10 * Value[victim] - Value[attacker] + 10000 : 0) + (m.Promotion == Chess.Queen ? 9000 : 0);
        }

        public ChessMove? Best(Chess board, out int score)
        {
            Nodes = 0;
            var moves = board.LegalMoves();
            moves.Sort((a, b) => Order(board, b).CompareTo(Order(board, a)));
            ChessMove? best = null;
            int alpha = -Mate - 1;
            foreach (var m in moves)
            {
                int s = -Search(board.Play(m), Depth - 1, -Mate - 1, -alpha, 1);
                if (s > alpha || best == null)
                {
                    alpha = s;
                    best = m;
                }
            }
            score = alpha;
            return best;
        }

        int Search(Chess c, int depth, int alpha, int beta, int ply)
        {
            Nodes++;
            if (depth <= 0) return Quiet(c, alpha, beta, 0);
            var moves = c.LegalMoves();
            if (moves.Count == 0) return c.InCheck(c.Side) ? -Mate + ply : 0;
            if (c.HalfMoves >= 100) return 0;
            moves.Sort((a, b) => Order(c, b).CompareTo(Order(c, a)));
            foreach (var m in moves)
            {
                int s = -Search(c.Play(m), depth - 1, -beta, -alpha, ply + 1);
                if (s >= beta) return beta;
                if (s > alpha) alpha = s;
            }
            return alpha;
        }

        int Quiet(Chess c, int alpha, int beta, int depth)
        {
            Nodes++;
            int stand = Evaluate(c) * c.Side;
            if (stand >= beta || depth > 6) return stand;
            if (stand > alpha) alpha = stand;
            var captures = new List<ChessMove>();
            c.PseudoMoves(captures, true);
            captures.Sort((a, b) => Order(c, b).CompareTo(Order(c, a)));
            foreach (var m in captures)
            {
                var next = c.Play(m);
                if (next.InCheck(c.Side)) continue;
                int s = -Quiet(next, -beta, -alpha, depth + 1);
                if (s >= beta) return beta;
                if (s > alpha) alpha = s;
            }
            return alpha;
        }
    }
}
