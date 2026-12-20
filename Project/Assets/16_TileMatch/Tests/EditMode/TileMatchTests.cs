// Miguel Rodríguez Gallego
using System.Linq;
using NUnit.Framework;

namespace Prototypes.TileMatch.Tests
{
    public class TileMatchTests
    {
        [Test]
        public void TheLayoutHas160TilesAndEachKindFourTimes()
        {
            var b = TileBoard.Deal(1);
            Assert.AreEqual(160, b.Tiles.Count);
            Assert.IsTrue(b.Tiles.GroupBy(t => t.Kind).All(g => g.Count() == 4));
            Assert.AreEqual(TileBoard.Kinds, b.Tiles.Select(t => t.Kind).Distinct().Count());
        }

        [Test]
        public void ATileIsFreeOnlyWithNothingOnTopAndOneSideOpen()
        {
            var b = new TileBoard();
            int Index(int x, int y, int z) => b.Tiles.FindIndex(t => t.X == x && t.Y == y && t.Z == z);
            Assert.IsTrue(b.IsFree(Index(0, 0, 0)), "the end of a row");
            Assert.IsFalse(b.IsFree(Index(1, 0, 0)), "both sides taken");
            Assert.IsFalse(b.IsFree(Index(1, 1, 0)), "under the second layer");
            Assert.IsTrue(b.IsFree(Index(3, 3, 3)), "the end of the top row");
            b.Tiles[Index(0, 0, 0)].Removed = true;
            Assert.IsTrue(b.IsFree(Index(1, 0, 0)), "its left neighbour is gone");
        }

        [Test]
        public void EveryDealCanBeClearedInTheOrderItWasMade()
        {
            for (int seed = 0; seed < 20; seed++)
            {
                var b = TileBoard.Deal(seed);
                foreach (var (a, c) in b.MadeOrder)
                {
                    Assert.IsTrue(b.CanMatch(a, c), $"seed {seed}");
                    b.Remove(a, c);
                }
                Assert.IsTrue(b.Cleared);
            }
        }

        [Test]
        public void OnlyFreeTilesOfOneKindMatch()
        {
            var b = TileBoard.Deal(4);
            var (a, c) = b.FreePairs().First();
            Assert.IsTrue(b.CanMatch(a, c));
            Assert.IsFalse(b.CanMatch(a, a));
            int other = b.FreeTiles().First(i => b.Tiles[i].Kind != b.Tiles[a].Kind);
            Assert.IsFalse(b.CanMatch(a, other));
            int covered = Enumerable.Range(0, b.Tiles.Count).First(i => b.Tiles[i].Kind == b.Tiles[a].Kind && !b.IsFree(i));
            Assert.IsFalse(b.CanMatch(a, covered));
        }

        [Test]
        public void UndoPutsThePairBack()
        {
            var b = TileBoard.Deal(2);
            var before = b.Hash();
            var (a, c) = b.FreePairs().First();
            b.Remove(a, c);
            Assert.AreEqual(158, b.Left);
            b.Undo();
            Assert.AreEqual(before, b.Hash());
            Assert.AreEqual(160, b.Left);
        }

        [Test]
        public void ShufflingKeepsTheKindsAndTheBoardClearable()
        {
            var b = TileBoard.Deal(6);
            for (int i = 0; i < 20; i++) b.Remove(b.MadeOrder[i].a, b.MadeOrder[i].b);
            var kinds = b.Tiles.Where(t => !t.Removed).Select(t => t.Kind).OrderBy(k => k).ToList();
            b.Shuffle(99);
            CollectionAssert.AreEqual(kinds, b.Tiles.Where(t => !t.Removed).Select(t => t.Kind).OrderBy(k => k).ToList());
            foreach (var (a, c) in b.MadeOrder)
            {
                Assert.IsTrue(b.CanMatch(a, c));
                b.Remove(a, c);
            }
            Assert.IsTrue(b.Cleared);
        }

        [Test]
        public void TheSolverClearsEveryDealAndLeavesTheBoardAsItWas()
        {
            var solver = new TileSolver();
            int solved = 0;
            for (int seed = 0; seed < 10; seed++)
            {
                var b = TileBoard.Deal(seed);
                var line = solver.Solve(b);
                Assert.AreEqual(160, b.Left, "the search undoes itself");
                if (line == null) continue;
                solved++;
                foreach (var (a, c) in line)
                {
                    Assert.IsTrue(b.CanMatch(a, c));
                    b.Remove(a, c);
                }
                Assert.IsTrue(b.Cleared);
            }
            Assert.AreEqual(10, solved);
        }
    }
}
