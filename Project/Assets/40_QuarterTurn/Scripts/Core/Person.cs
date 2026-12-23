// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using System.Linq;

namespace Prototypes.QuarterTurn
{
    /// <summary> Something a person does in one go: what for, and the moves </summary>
    public sealed class Step { public int Stage; public string What; public int[] Moves; }

    /// <summary>
    /// The way people learn: layer by layer, with a dozen short tricks known by heart. In each stage it tries the tricks from
    /// each side, and two in a row if one is not enough, and takes the shortest that gets something done without undoing the rest
    /// </summary>
    public static class Person
    {
        public static readonly string[] Stages = { "White cross", "White corners", "Middle layer", "Yellow cross", "Yellow face", "Corners in place", "Edges in place" };
        static readonly string[] Why =
        {
            "The four white edges, each beside its own colour", "A white corner goes under its three colours", "An edge without yellow drops into the middle layer", "The yellow edges look up",
            "The yellow corners look up", "The last corners change places", "The last edges change places"
        };
        static readonly string[][] Tricks =
        {
            null,
            new[] { "R U R'", "F' U' F", "R U' R'", "F' U F", "R U2 R' U' R U R'", "F' U2 F U F' U' F", "R U R' U' R U R'", "R U R' U' R U R' U' R U R'" },
            new[] { "U R U' R' U' F' U F", "U' F' U F U R U' R'" },
            new[] { "F R U R' U' F'", "F U R U' R' F'" },
            new[] { "R U R' U R U2 R'", "R U2 R' U' R U' R'" },
            new[] { "R' F R' B2 R F' R' B2 R2", "R2 B2 R F R' B2 R F' R" },
            new[] { "R U' R U R U R U' R' U' R2", "R2 U R U R' U' R' U' R' U R'" }
        };
        sealed class Trick { public int[] Moves; public Pieces All; }
        static readonly Trick[][] Known = new Trick[7][];
        static readonly int[] Side = { 0, 5, 1, 4 }; // around the cube, seen from above

        static Person()
        {
            for (int s = 1; s < 7; s++)
            {
                var l = new List<Trick>();
                foreach (var text in Tricks[s]) for (int k = 0; k < 4; k++) for (int u = 0; u < 4; u++)
                {
                    var moves = Cube.Read(text).Select(m => { int at = Array.IndexOf(Side, m / 3); return at < 0 ? m : Side[(at + k) % 4] * 3 + m % 3; }).ToList();
                    if (u > 0) moves.Insert(0, 6 + u - 1); var tidy = Tidy(moves); l.Add(new Trick { Moves = tidy, All = Pieces.Of(tidy) });
                }
                Known[s] = l.OrderBy(t => t.Moves.Length).ToArray();
            }
        }

        /// <summary> Two turns of the same face become one, or none </summary>
        public static int[] Tidy(IEnumerable<int> moves)
        {
            var l = new List<int>(); foreach (int m in moves) { int n = l.Count - 1; if (n >= 0 && l[n] / 3 == m / 3) { int t = (l[n] % 3 + m % 3 + 2) & 3; l.RemoveAt(n); if (t > 0) l.Add(m / 3 * 3 + t - 1); } else l.Add(m); }
            return l.ToArray();
        }

        static int Corners(Pieces p) { int n = 0; for (int i = 4; i < 8; i++) if (p.Corner[i] == i && p.Twist[i] == 0) n++; return n; }
        static int Middle(Pieces p) { int n = 0; for (int i = 8; i < 12; i++) if (p.Edge[i] == i && p.Flip[i] == 0) n++; return n; }
        static bool Cross(Pieces p) { for (int i = 4; i < 8; i++) if (p.Edge[i] != i || p.Flip[i] != 0) return false; return true; }
        static int Up(Pieces p) { int n = 0; for (int i = 0; i < 4; i++) if (p.Flip[i] == 0) n++; return n; }
        static int Faces(Pieces p) { int n = 0; for (int i = 0; i < 4; i++) if (p.Twist[i] == 0) n++; return n; }
        static bool Round(Pieces p) { for (int u = 0; u < 4; u++) { var q = u == 0 ? p : p * Pieces.Moves[5 + u]; bool all = true; for (int i = 0; i < 4; i++) all &= q.Corner[i] == i; if (all) return true; } return false; }

        /// <summary> How much of a stage is done, or -1 when something from before is broken. The second is the whole of it </summary>
        static (int, int) Got(int stage, Pieces p) => stage switch
        {
            1 => (Corners(p), 4), 2 => (Middle(p), 4), 3 => (Up(p), 4), 4 => (Faces(p), 4), 5 => (Round(p) ? 1 : 0, 1), _ => (Enumerable.Range(0, 4).Any(u => (u == 0 ? p : p * Pieces.Moves[5 + u]).Solved) ? 1 : 0, 1)
        };
        static bool Kept(int stage, Pieces p) => Cross(p) && (stage < 2 || Corners(p) == 4) && (stage < 3 || Middle(p) == 4) && (stage < 4 || Up(p) == 4) && (stage < 5 || Faces(p) == 4) && (stage < 6 || Round(p));

        public static List<Step> Solve(Pieces p)
        {
            var steps = new List<Step>(); p = new Pieces(p); void Add(int stage, int[] moves) { if (moves.Length == 0) return; steps.Add(new Step { Stage = stage, What = Why[stage], Moves = moves }); p *= Pieces.Of(moves); }
            Add(0, CrossWay(p));
            for (int s = 1; s < 7; s++)
            {
                for (int guard = 0; guard < 12; guard++)
                {
                    var (done, all) = Got(s, p); if (done == all) break; int[] best = null; bool whole = s >= 3;
                    foreach (var a in Known[s]) { var q = p * a.All; if (best != null && a.Moves.Length >= best.Length) break; if (Kept(s, q) && Got(s, q).Item1 >= (whole ? all : done + 1)) best = a.Moves; }
                    if (best == null) foreach (var a in Known[s]) { var q = p * a.All; foreach (var b in Known[s]) { if (best != null && a.Moves.Length + b.Moves.Length >= best.Length) break; var r = q * b.All; if (Kept(s, r) && Got(s, r).Item1 >= (whole ? all : done + 1)) best = Tidy(a.Moves.Concat(b.Moves)); } }
                    if (best == null) foreach (var a in Known[s]) { var q = p * a.All; if (Kept(s, q) && Got(s, q).Item1 > done) { best = a.Moves; break; } }
                    if (best == null) best = Known[s][0].Moves; Add(s, best);
                }
            }
            if (!p.Solved) for (int u = 0; u < 3; u++) if ((p * Pieces.Moves[6 + u]).Solved) { Add(6, new[] { 6 + u }); break; }
            return steps;
        }

        // ───────────────────────────── The cross: every one of its 190,080 states, so it is always as short as it can be ─────────────────────────────

        static sbyte[] far; static readonly byte[,] Goes = new byte[24, 18];
        static int State(Pieces p) { int r = 0; for (int e = 4; e < 8; e++) for (int i = 0; i < 12; i++) if (p.Edge[i] == e) r = r * 24 + i * 2 + p.Flip[i]; return r; }
        static int After(int state, int m) { int r = 0; for (int k = 13824; k > 0; k /= 24) r = r * 24 + Goes[state / k % 24, m]; return r; }

        public static void Prepare()
        {
            if (far != null) return; for (int m = 0; m < 18; m++) for (int i = 0; i < 12; i++) { int from = Pieces.Moves[m].Edge[i]; for (int f = 0; f < 2; f++) Goes[from * 2 + f, m] = (byte)(i * 2 + (f ^ Pieces.Moves[m].Flip[i])); }
            var d = new sbyte[331776]; for (int i = 0; i < d.Length; i++) d[i] = -1; var queue = new Queue<int>(); int home = State(new Pieces()); d[home] = 0; queue.Enqueue(home);
            while (queue.Count > 0) { int s = queue.Dequeue(); for (int m = 0; m < 18; m++) { int t = After(s, m); if (d[t] < 0) { d[t] = (sbyte)(d[s] + 1); queue.Enqueue(t); } } } far = d;
        }

        static int[] CrossWay(Pieces p) { Prepare(); var l = new List<int>(); int s = State(p); while (far[s] > 0) for (int m = 0; m < 18; m++) { int t = After(s, m); if (far[t] == far[s] - 1) { l.Add(m); s = t; break; } } return l.ToArray(); }
    }
}
