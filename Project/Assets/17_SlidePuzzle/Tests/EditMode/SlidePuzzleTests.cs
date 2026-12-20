// Miguel Rodríguez Gallego
using System.Collections.Generic;
using NUnit.Framework;

namespace Prototypes.SlidePuzzle.Tests
{
    public class SlidePuzzleTests
    {
        static bool Plays(SlideBoard start, List<int> moves)
        {
            var b = start.Clone();
            foreach (int d in moves)
            {
                if (!b.CanMoveGap(d)) return false;
                b.MoveGap(d);
            }
            return b.Solved;
        }

        [Test]
        public void SwappingTwoTilesCannotBeSolved()
        {
            Assert.IsTrue(new SlideBoard(3).Solvable());
            Assert.IsTrue(new SlideBoard(4).Solvable());
            Assert.IsFalse(new SlideBoard(3, new[] { 2, 1, 3, 4, 5, 6, 7, 8, 0 }).Solvable());
            Assert.IsFalse(new SlideBoard(4, new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 15, 14, 0 }).Solvable());
        }

        [Test]
        public void ParityHoldsUnderRandomMoves()
        {
            for (int n = 2; n <= 5; n++)
            for (int seed = 0; seed < 10; seed++)
                Assert.IsTrue(SlideBoard.Scrambled(n, 200, seed).Solvable(), $"{n}×{n}, seed {seed}");
        }

        [Test]
        public void RandomTraysAreSolvableAndNotSolved()
        {
            for (int n = 3; n <= 5; n++)
            for (int seed = 0; seed < 20; seed++)
            {
                var b = SlideBoard.Random(n, seed);
                Assert.IsTrue(b.Solvable());
                Assert.IsFalse(b.Solved);
            }
        }

        [Test]
        public void ClickingSlidesTheWholeLine()
        {
            var b = new SlideBoard(4); // gap at the bottom right
            var moves = b.SlideFrom(12); // the bottom-left tile
            Assert.AreEqual(3, moves.Count);
            Assert.AreEqual(12, b.Gap);
            CollectionAssert.AreEqual(new[] { 0, 13, 14, 15 }, new[] { b.Cells[12], b.Cells[13], b.Cells[14], b.Cells[15] });
            Assert.AreEqual(0, b.SlideFrom(5).Count, "not in line with the gap");
        }

        [Test]
        public void LinearConflictCountsTilesThatMustPass()
        {
            // 2 and 1 swapped in their home row: Manhattan 2, but one must step out and back
            var b = new SlideBoard(3, new[] { 2, 1, 3, 4, 5, 6, 7, 8, 0 });
            Assert.AreEqual(2, b.Manhattan());
            Assert.AreEqual(2, b.LinearConflict());
        }

        /// <summary> Exact distances of every 3×3 tray from a breadth-first search back from the solved one </summary>
        static Dictionary<long, int> AllDistances()
        {
            long Key(int[] c)
            {
                long k = 0;
                foreach (int v in c) k = k * 9 + v;
                return k;
            }
            var start = new SlideBoard(3);
            var dist = new Dictionary<long, int> { [Key(start.Cells)] = 0 };
            var queue = new Queue<SlideBoard>();
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                var b = queue.Dequeue();
                int d = dist[Key(b.Cells)];
                for (int m = 0; m < 4; m++)
                {
                    if (!b.CanMoveGap(m)) continue;
                    var n = b.Clone();
                    n.MoveGap(m);
                    long k = Key(n.Cells);
                    if (dist.ContainsKey(k)) continue;
                    dist[k] = d + 1;
                    queue.Enqueue(n);
                }
            }
            return dist;
        }

        [Test]
        public void TheEstimateNeverOvershootsAndTheSolverIsShortest()
        {
            var dist = AllDistances();
            Assert.AreEqual(181440, dist.Count, "half of 9! can be reached");
            var solver = new SlideSolver();
            var random = new System.Random(3);
            int checkedCount = 0;
            foreach (var pair in dist)
            {
                if (random.Next(400) != 0) continue;
                var cells = new int[9];
                long k = pair.Key;
                for (int i = 8; i >= 0; i--)
                {
                    cells[i] = (int)(k % 9);
                    k /= 9;
                }
                var b = new SlideBoard(3, cells);
                Assert.LessOrEqual(b.Estimate(), pair.Value);
                if (checkedCount++ % 10 == 0)
                {
                    var line = solver.Solve(b);
                    Assert.AreEqual(pair.Value, line.Count);
                    Assert.IsTrue(Plays(b, line));
                }
            }
            Assert.Greater(checkedCount, 300);
        }

        [Test]
        public void TheHardest3x3TraysTake31Moves()
        {
            var b = new SlideBoard(3, new[] { 8, 6, 7, 2, 5, 4, 3, 0, 1 });
            var line = new SlideSolver().Solve(b);
            Assert.AreEqual(31, line.Count);
            Assert.IsTrue(Plays(b, line));
        }

        [Test]
        public void A4x4ScrambleIsSolvedNoLongerThanItWasMade()
        {
            var b = SlideBoard.Scrambled(4, 40, 11);
            var line = new SlideSolver().Solve(b);
            Assert.IsNotNull(line);
            Assert.LessOrEqual(line.Count, 40);
            Assert.IsTrue(Plays(b, line));
        }

        [Test]
        public void AWeightedSearchSolvesAFull4x4Quickly()
        {
            var b = SlideBoard.Random(4, 5);
            var solver = new SlideSolver { Weight = 1.8f, NodeLimit = 2000000 };
            var line = solver.Solve(b);
            Assert.IsNotNull(line);
            Assert.IsTrue(Plays(b, line));
        }
    }
}
