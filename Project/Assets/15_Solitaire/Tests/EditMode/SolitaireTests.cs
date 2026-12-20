// Miguel Rodríguez Gallego
using System.Linq;
using NUnit.Framework;

namespace Prototypes.Solitaire.Tests
{
    public class SolitaireTests
    {
        static int Card(int suit, int rank) => suit * 13 + rank - 1;
        const int Clubs = 0, Diamonds = 1, Hearts = 2, Spades = 3;

        static Klondike Empty() => new Klondike();

        [Test]
        public void TheDealUsesEveryCardOnce()
        {
            var g = Klondike.Deal(7);
            var all = g.Stock.Concat(g.Tableau.SelectMany(t => t)).ToList();
            Assert.AreEqual(52, all.Count);
            Assert.AreEqual(52, all.Distinct().Count());
            Assert.AreEqual(24, g.Stock.Count);
            for (int c = 0; c < 7; c++)
            {
                Assert.AreEqual(c + 1, g.Tableau[c].Count);
                Assert.AreEqual(c, g.FaceDown[c], "only the last card of each column is face up");
            }
        }

        [Test]
        public void ColumnsBuildDownInAlternatingColours()
        {
            var g = Empty();
            g.Tableau[0].Add(Card(Spades, 9));
            Assert.IsTrue(g.CanPlace(Card(Hearts, 8), 0));
            Assert.IsFalse(g.CanPlace(Card(Clubs, 8), 0), "same colour");
            Assert.IsFalse(g.CanPlace(Card(Hearts, 7), 0), "not one lower");
            Assert.IsTrue(g.CanPlace(Card(Diamonds, 13), 1), "a king fills an empty column");
            Assert.IsFalse(g.CanPlace(Card(Diamonds, 12), 1));
        }

        [Test]
        public void HomePilesBuildUpBySuitFromTheAce()
        {
            var g = Empty();
            Assert.IsFalse(g.CanGoHome(Card(Hearts, 2)));
            Assert.IsTrue(g.CanGoHome(Card(Hearts, 1)));
            g.Home[Hearts] = 1;
            Assert.IsTrue(g.CanGoHome(Card(Hearts, 2)));
            Assert.IsFalse(g.CanGoHome(Card(Diamonds, 2)));
        }

        [Test]
        public void MovingARunTurnsOverTheCardBelow()
        {
            var g = Empty();
            g.Tableau[0].AddRange(new[] { Card(Clubs, 3), Card(Spades, 9), Card(Hearts, 8) });
            g.FaceDown[0] = 1;
            g.Tableau[1].Add(Card(Diamonds, 10));
            var m = g.LegalMoves().First(x => x.Kind == MoveKind.TableauToTableau && x.From == 0 && x.To == 1);
            Assert.AreEqual(2, m.Count);
            var done = g.Apply(m);
            Assert.IsTrue(done.Flipped);
            Assert.AreEqual(0, g.FaceDown[0]);
            Assert.AreEqual(3, g.Tableau[1].Count);
        }

        [Test]
        public void DrawingThreeTakesThreeAndTheWasteTurnsBackInOrder()
        {
            var g = Klondike.Deal(3, 3);
            var stock = g.Stock.ToList();
            g.Apply(new SolitaireMove { Kind = MoveKind.Draw });
            Assert.AreEqual(3, g.Waste.Count);
            Assert.AreEqual(stock[stock.Count - 3], g.Waste[2], "the third card drawn is on top");
            while (g.Stock.Count > 0) g.Apply(new SolitaireMove { Kind = MoveKind.Draw });
            var recycle = g.Apply(new SolitaireMove { Kind = MoveKind.Draw });
            Assert.IsTrue(recycle.Recycled);
            CollectionAssert.AreEqual(stock, g.Stock, "the stock comes back exactly as it was");
        }

        [Test]
        public void EveryMoveUndoesExactly()
        {
            var random = new System.Random(5);
            for (int seed = 0; seed < 5; seed++)
            {
                var g = Klondike.Deal(seed, 1 + 2 * (seed % 2));
                var history = new System.Collections.Generic.List<SolitaireMove>();
                var hashes = new System.Collections.Generic.List<ulong>();
                for (int i = 0; i < 300; i++)
                {
                    var moves = g.LegalMoves();
                    if (moves.Count == 0) break;
                    hashes.Add(SolitaireSolver.Hash(g));
                    history.Add(g.Apply(moves[random.Next(moves.Count)]));
                }
                for (int i = history.Count - 1; i >= 0; i--)
                {
                    g.Undo(history[i]);
                    Assert.AreEqual(hashes[i], SolitaireSolver.Hash(g), $"seed {seed}, move {i}: {history[i]}");
                }
                Assert.AreEqual(0, g.Moves);
            }
        }

        [Test]
        public void ACardIsSafeHomeOnlyWhenTheOtherColourHasCaughtUp()
        {
            var g = Empty();
            g.Home[Hearts] = 4;
            Assert.IsFalse(SolitaireSolver.Safe(g, Card(Hearts, 5)), "a black 4 might still need it");
            g.Home[Clubs] = 4;
            g.Home[Spades] = 3;
            Assert.IsFalse(SolitaireSolver.Safe(g, Card(Hearts, 5)));
            g.Home[Spades] = 4;
            Assert.IsTrue(SolitaireSolver.Safe(g, Card(Hearts, 5)));
            Assert.IsTrue(SolitaireSolver.Safe(g, Card(Diamonds, 2)), "aces and twos are always safe");
        }

        [Test]
        public void TheSolverWinsMostDeals()
        {
            var solver = new SolitaireSolver { NodeLimit = 60000 };
            int won = 0;
            for (int seed = 1; seed <= 20; seed++)
            {
                var g = Klondike.Deal(seed);
                var line = solver.Solve(g);
                if (line == null) continue;
                won++;
                // The line really wins when played from the deal
                foreach (var m in line) g.Apply(m);
                Assert.IsTrue(g.Won, $"seed {seed}");
            }
            Assert.GreaterOrEqual(won, 12, "about four deals in five can be won by drawing one card at a time");
        }
    }
}
