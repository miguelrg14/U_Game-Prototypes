// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using System.Linq;

namespace Prototypes.QuarterTurn
{
    /// <summary> A cube to be taken from one state to another, and how many moves the shortest way has </summary>
    public sealed class Rung
    {
        public string Name, Says; public int Par; public int[] Start = new int[0], Goal = new int[0];
        public Pieces Target => Pieces.Of(Goal);
    }

    /// <summary> Twelve cubes, from one turn away to lost. The short ones are checked: there is no shorter way than the one promised </summary>
    public static class Ladder
    {
        /// <summary> A cube at exactly this many moves from home </summary>
        public static int[] Away(Atlas atlas, int moves, int seed)
        {
            var r = new Random(seed * 977 + moves);
            while (true) { var l = new List<int>(); while (l.Count < moves) { int m = r.Next(18), n = l.Count; if (n > 0 && (l[n - 1] / 3 == m / 3 || l[n - 1] / 6 == m / 6)) continue; l.Add(m); } if (Machine.Shortest(atlas, Pieces.Of(l)).Length == moves) return l.ToArray(); }
        }

        public static int[] Lost(int seed) { var r = new Random(seed); var l = new List<int>(); while (l.Count < 30) { int m = r.Next(18); if (l.Count == 0 || l[l.Count - 1] / 3 != m / 3) l.Add(m); } return l.ToArray(); }

        public static List<Rung> Make(Atlas atlas, int seed)
        {
            Rung Home(string name, string says, int n) => new Rung { Name = name, Says = says, Par = n, Start = Away(atlas, n, seed) };
            Rung Draw(string name, string says, string way) { var g = Cube.Read(way); return new Rung { Name = name, Says = says, Par = g.Length, Goal = g }; }
            var lost = Lost(seed);
            return new List<Rung>
            {
                Home("A quarter turn", "Somebody turned one layer. Drag it back.", 1), Home("Two hands", "Two layers. The last one to move is the first to come back.", 2), Home("Three", "Look for the pairs that still hold together.", 3),
                Draw("Chessboard", "This time the cube is solved. Make the picture: only half turns.", "U2 D2 F2 B2 L2 R2"), Home("Four", "Now it begins to look like a mess.", 4), Home("Five", "Each move looks harmless.", 5),
                Draw("Six windows", "Every face with a window of another colour. Two opposite layers at a time.", "U D' R L' F B' U D'"), Home("Six", "There are 7,618,438 cubes at six moves. This is one.", 6), Home("Seven", "If you get lost, ask for a way and look at it.", 7),
                Draw("A cube in a cube", "The picture everybody wants to learn. Fifteen moves, and no way to guess them.", "F L F U' R U F2 L2 U' L' B D' B' L2 U"), Home("Eight", "Very few people can do this one without help.", 8),
                new Rung { Name = "Lost", Says = "Thirty turns. The way people learn takes about a hundred moves: do it with fewer.", Par = Person.Solve(Pieces.Of(lost)).Sum(s => s.Moves.Length), Start = lost }
            };
        }

        public static int Stars(Rung rung, int moves) => moves <= rung.Par ? 3 : moves <= rung.Par + Math.Max(2, rung.Par / 2) ? 2 : 1;
    }
}
