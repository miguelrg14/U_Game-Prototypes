// Miguel Rodríguez Gallego
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Prototypes.Blockfall.Tests
{
    public class BlockfallTests
    {
        const float Dt = 1f / 60f;

        [Test]
        public void EverySetOfSevenHasEachShapeOnce()
        {
            var bag = new Bag(5);
            for (int set = 0; set < 20; set++)
            {
                var seen = new HashSet<Shape>();
                for (int i = 0; i < 7; i++) seen.Add(bag.Take());
                Assert.AreEqual(7, seen.Count);
            }
        }

        [Test]
        public void FourTurnsComeBackAndEveryTurnHasFourCellsInItsBox()
        {
            for (int s = 0; s < Shapes.Count; s++)
            {
                var shape = (Shape)s;
                CollectionAssert.AreEquivalent(Shapes.Cells(shape, 0), Shapes.Cells(shape, 4));
                for (int t = 0; t < 4; t++)
                {
                    var cells = Shapes.Cells(shape, t);
                    Assert.AreEqual(4, cells.Distinct().Count());
                    foreach (var c in cells)
                    {
                        Assert.That(c.x, Is.InRange(0, Shapes.Box(shape) - 1));
                        Assert.That(c.y, Is.InRange(0, Shapes.Box(shape) - 1));
                    }
                }
            }
        }

        static Board With(Shape s)
        {
            var b = new Board(1);
            b.Current = Board.SpawnPiece(s);
            return b;
        }

        [Test]
        public void ATurnBlockedByTheWallShiftsTheBarOut()
        {
            var b = With(Shape.I);
            Assert.IsTrue(b.Turn(1)); // upright
            while (b.Move(1)) { }
            int column = b.Current.Cells().First().x;
            Assert.AreEqual(Board.Width - 1, column);
            // Flat again: it does not fit in place against the wall, so a kick moves it left
            Assert.IsTrue(b.Turn(1));
            Assert.LessOrEqual(b.Current.Cells().Max(c => c.x), Board.Width - 1);
            Assert.AreEqual(2, b.Current.Turn);
        }

        [Test]
        public void AFullRowClearsAndTheRowsAboveFall()
        {
            var b = With(Shape.I);
            for (int x = 0; x < Board.Width - 1; x++) b.Cells[x, 0] = 1;
            b.Cells[3, 1] = 2;
            b.Turn(1);
            while (b.Move(1)) { }
            int rows = 0;
            b.RowsCleared += r => rows = r.Length;
            b.HardDrop();
            Assert.AreEqual(1, rows);
            Assert.AreEqual(1, b.Lines);
            Assert.AreEqual(2, b.Cells[3, 0], "the cell above came down");
            Assert.AreNotEqual(0, b.Cells[Board.Width - 1, 0], "the rest of the bar is still there");
        }

        [Test]
        public void MoreRowsAtOnceScoreMoreAndLevelsMultiply()
        {
            Assert.AreEqual(new[] { 0, 100, 300, 500, 800 }, Board.LineScores);
            var b = With(Shape.I);
            for (int y = 0; y < 4; y++)
                for (int x = 0; x < Board.Width - 1; x++) b.Cells[x, y] = 1;
            b.Level = 3;
            b.Turn(1);
            while (b.Move(1)) { }
            int before = b.Score;
            int drop = b.HardDrop();
            Assert.AreEqual(800 * 3 + 2 * drop, b.Score - before);
            Assert.AreEqual(1, b.Cleared[4]);
        }

        [Test]
        public void APieceOnTheFloorLocksAfterTheDelayAndMovingResetsIt()
        {
            var b = With(Shape.T);
            b.Current = b.Landing();
            int pieces = b.Pieces;
            for (int i = 0; i < 20; i++) b.Step(false, Dt); // a third of a second
            Assert.AreEqual(pieces, b.Pieces);
            b.Move(1);
            for (int i = 0; i < 20; i++) b.Step(false, Dt);
            Assert.AreEqual(pieces, b.Pieces, "the slide reset the wait");
            for (int i = 0; i < 20; i++) b.Step(false, Dt);
            Assert.AreEqual(pieces + 1, b.Pieces);
        }

        [Test]
        public void LockResetsRunOut()
        {
            var b = With(Shape.T);
            b.Current = b.Landing();
            int pieces = b.Pieces;
            for (int i = 0; i < 100 && b.Pieces == pieces; i++)
            {
                b.Move(i % 2 == 0 ? 1 : -1);
                b.Step(false, 0.1f);
            }
            Assert.AreEqual(pieces + 1, b.Pieces, "sliding back and forth cannot hold a piece up forever");
        }

        [Test]
        public void HoldSwapsOncePerPiece()
        {
            var b = new Board(3);
            var first = b.Current.Shape;
            Assert.IsTrue(b.Hold());
            Assert.AreEqual(first, b.Held);
            Assert.IsFalse(b.Hold());
            b.HardDrop();
            var second = b.Current.Shape;
            Assert.IsTrue(b.Hold());
            Assert.AreEqual(first, b.Current.Shape);
            Assert.AreEqual(second, b.Held);
        }

        [Test]
        public void FallingGetsFasterWithTheLevel()
        {
            Assert.AreEqual(1f, Board.FallInterval(1), 1e-5f);
            for (int l = 2; l < 20; l++) Assert.Less(Board.FallInterval(l), Board.FallInterval(l - 1) + 1e-6f);
            Assert.AreEqual(0.05f, Board.FallInterval(30), 1e-5f);
        }

        [Test]
        public void AStackToTheTopEndsTheGame()
        {
            var b = new Board(2);
            for (int i = 0; i < 200 && !b.Over; i++) b.HardDrop();
            Assert.IsTrue(b.Over);
            Assert.Less(b.Pieces, 60);
        }

        [Test]
        public void TheEvaluationCountsHolesHeightAndBumps()
        {
            var cells = new int[Board.Width, Board.Height];
            cells[0, 1] = 1;
            cells[4, 0] = 1;
            Assert.AreEqual(1, BlockBot.Holes(cells));
            var h = BlockBot.Heights(cells);
            Assert.AreEqual(2, h[0]);
            Assert.AreEqual(1, h[4]);
            Assert.AreEqual(0, h[9]);
        }

        [Test]
        public void TheBotClearsAHundredRows([Values(1, 2)] int seed)
        {
            var b = new Board(seed);
            var bot = new BlockBot();
            for (int i = 0; i < 20000 && !b.Over && b.Lines < 100; i++) bot.Play(b);
            Assert.GreaterOrEqual(b.Lines, 100, $"topped out after {b.Pieces} pieces");
        }
    }
}
