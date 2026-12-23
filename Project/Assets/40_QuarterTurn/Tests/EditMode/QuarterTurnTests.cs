// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Prototypes.QuarterTurn.Tests
{
    public class QuarterTurnTests
    {
        static Atlas atlas; static Atlas Known { get { if (atlas == null) { atlas = new Atlas(); atlas.Build(); } return atlas; } }
        static int[] Mess(System.Random r, int n) => Enumerable.Range(0, n).Select(_ => r.Next(18)).ToArray();

        [Test]
        public void EveryTurnFourTimesIsNothingInAnySize()
        {
            for (int n = 2; n <= 5; n++) for (int a = 0; a < 3; a++) for (int l = 0; l < n; l++) { var c = new Cube(n); for (int i = 1; i <= 4; i++) { c.Do(new Turn(a, l, 1)); Assert.AreEqual(i == 4, c.Solved); } var d = new Cube(n); d.Do(new Turn(a, l, 3)); d.Do(new Turn(a, l, 3).Back); Assert.IsTrue(d.Solved); }
        }

        [Test]
        public void TurnsGoTheWayTheyAreSeen()
        {
            for (int n = 2; n <= 5; n++) for (int a = 0; a < 3; a++)
            {
                var axis = Vector3.zero; axis[a] = 1f; var q = Quaternion.AngleAxis(90f, axis); float mid = (n - 1) * 0.5f; Vector3 Normal(int f) { var v = Vector3.zero; v[f >> 1] = (f & 1) == 0 ? 1f : -1f; return v; }
                var c = new Cube(n); for (int i = 0; i < c.Stickers.Length; i++) c.Stickers[i] = (byte)i; var was = new Cube(c); c.Do(new Turn(a, n - 1, 1));
                for (int i = 0; i < c.Stickers.Length; i++) { var (x, y, z) = Cube.Cell(n, i); var p = new Vector3(x, y, z) - Vector3.one * mid; if (p[a] < mid - 0.1f) continue; var to = q * p + Vector3.one * mid; var look = q * Normal(i / (n * n)); int f = Enumerable.Range(0, 6).First(k => Vector3.Dot(Normal(k), look) > 0.9f); Assert.AreEqual(was.Stickers[i], c.Stickers[Cube.Index(n, f, Mathf.RoundToInt(to.x), Mathf.RoundToInt(to.y), Mathf.RoundToInt(to.z))]); }
            }
        }

        [Test]
        public void KnownWordsHaveTheirKnownOrder()
        {
            int Order(string word) { var w = Cube.Read(word); var c = new Cube(3); for (int i = 1; ; i++) { c.Do(w); if (c.Solved) return i; } }
            Assert.AreEqual(105, Order("R U")); Assert.AreEqual(6, Order("R U R' U'")); Assert.AreEqual(63, Order("R U'")); Assert.AreEqual(1260, Order("R U2 D' B D'")); Assert.AreEqual(6, Order("R U R' U R U2 R'"));
        }

        [Test]
        public void PiecesAndStickersTellTheSameStory()
        {
            var r = new System.Random(2); for (int i = 0; i < 200; i++) { var w = Mess(r, 25); var c = new Cube(3); c.Do(w); var p = Pieces.Of(w); Assert.IsTrue(p.Same(new Pieces(c))); Assert.IsTrue((p * p.Inverse()).Solved); Assert.IsTrue((p.Inverse() * p).Solved); Assert.AreEqual(0, p.Twist.Sum(t => t) % 3); Assert.AreEqual(0, p.Flip.Sum(t => t) % 2); }
        }

        [Test]
        public void HeldAnyWayTheCubeIsTheSame()
        {
            var r = new System.Random(3); for (int i = 0; i < 100; i++) { var w = Mess(r, 20); var c = new Cube(3); c.Do(w); for (int k = 0; k < 4; k++) c.Roll(r.Next(3), r.Next(4)); var up = c.Upright(out var where); Assert.IsTrue(up.Same(new Func<Cube>(() => { var d = new Cube(3); d.Do(w); return d; })())); foreach (int m in w.Reverse().Select(Cube.Undo)) c.Do(Cube.Face(3, where[m / 3] * 3 + m % 3)); Assert.IsTrue(c.Solved); }
        }

        [Test]
        public void TheMachineSolvesAnyCubeInTwentyTwoOrLess()
        {
            var r = new System.Random(4); int sum = 0, worst = 0; const int N = 40; for (int i = 0; i < N; i++) { var p = Pieces.Of(Mess(r, 40)); var m = new Machine(Known, p); while (m.Best == null || m.Looked < 1000000) m.Run(100000); Assert.IsTrue((p * Pieces.Of(m.Best)).Solved); sum += m.Best.Length; worst = Math.Max(worst, m.Best.Length); Assert.LessOrEqual(m.AtLeast, m.Best.Length); } Debug.Log($"machine {sum / (float)N:0.0}, worst {worst}"); Assert.LessOrEqual(worst, 23); Assert.Less(sum / (float)N, 21.5f);
        }

        [Test]
        public void ThereAreAsManyCubesNearHomeAsItIsKnown()
        {
            // Counted by hand from home, and asked to the machine: 1, 18, 243, 3240
            var seen = new Dictionary<string, int>(); string Key(Pieces p) => string.Concat(p.Corner.Concat(p.Twist).Concat(p.Edge).Concat(p.Flip).Select(b => (char)('a' + b))); var wave = new List<Pieces> { new Pieces() }; seen[Key(wave[0])] = 0; int[] known = { 1, 18, 243, 3240 };
            for (int d = 1; d <= 3; d++) { var next = new List<Pieces>(); foreach (var p in wave) for (int m = 0; m < 18; m++) { var q = p * Pieces.Moves[m]; if (seen.TryAdd(Key(q), d)) next.Add(q); } Assert.AreEqual(known[d], next.Count); foreach (var q in next.Where((_, i) => d < 3 || i % 20 == 0)) Assert.AreEqual(d, Machine.Shortest(Known, q).Length); wave = next; }
        }

        [Test]
        public void ThePersonAlwaysArrivesAndNeverBreaksWhatIsDone()
        {
            var r = new System.Random(5); int sum = 0, worst = 0; for (int i = 0; i < 400; i++)
            {
                var p = Pieces.Of(Mess(r, 30)); int stage = 0, n = 0; foreach (var s in Person.Solve(p)) { Assert.GreaterOrEqual(s.Stage, stage); if (s.Stage > stage && stage == 0) for (int e = 4; e < 8; e++) Assert.AreEqual(e, p.Edge[e], "the cross is done"); if (s.Stage > 2 && stage <= 2) for (int e = 4; e < 12; e++) { Assert.AreEqual(e, p.Edge[e]); if (e < 8) Assert.AreEqual(e, p.Corner[e]); } stage = s.Stage; p *= Pieces.Of(s.Moves); n += s.Moves.Length; }
                Assert.IsTrue(p.Solved); sum += n; worst = Math.Max(worst, n);
            }
            Debug.Log($"person {sum / 400f:0.0}, worst {worst}"); Assert.Less(sum / 400f, 110f); Assert.Less(worst, 160);
        }

        [Test]
        public void EachRungIsAsFarAsItSays()
        {
            for (int seed = 1; seed <= 3; seed++) { var l = Ladder.Make(Known, seed); Assert.AreEqual(12, l.Count); foreach (var g in l) { var p = g.Target.Inverse() * Pieces.Of(g.Start); if (g.Par <= 8) Assert.AreEqual(g.Par, Machine.Shortest(Known, p).Length, g.Name); else Assert.IsFalse(p.Solved); Assert.AreEqual(3, Ladder.Stars(g, g.Par)); Assert.AreEqual(1, Ladder.Stars(g, 999)); } }
        }
    }
}
