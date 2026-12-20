// Miguel Rodríguez Gallego
using System.Linq;
using NUnit.Framework;

namespace Prototypes.AutoBattler.Tests
{
    public class AutoBattlerTests
    {
        static UnitDef Unit(string name) => Roster.All.First(d => d.Name == name);

        static Player Rich(int gold = 100) => new Player { Gold = gold, Level = 8 };

        static void Stock(Player p, params UnitDef[] defs)
        {
            for (int i = 0; i < p.Shop.Length; i++) p.Shop[i] = i < defs.Length ? defs[i] : null;
        }

        [Test]
        public void HexDistanceMatchesNeighbourSteps()
        {
            // Breadth-first steps over neighbours must equal the formula, from every hex to every hex
            for (int c = 0; c < Hex.Cols; c++)
                for (int r = 0; r < Hex.Rows; r++)
                {
                    var dist = new int[Hex.Cols, Hex.Rows];
                    for (int i = 0; i < Hex.Cols; i++)
                        for (int j = 0; j < Hex.Rows; j++)
                            dist[i, j] = -1;
                    dist[c, r] = 0;
                    var queue = new System.Collections.Generic.Queue<(int, int)>();
                    queue.Enqueue((c, r));
                    while (queue.Count > 0)
                    {
                        var (x, y) = queue.Dequeue();
                        foreach (var (nx, ny) in Hex.Neighbours(x, y))
                            if (dist[nx, ny] < 0)
                            {
                                dist[nx, ny] = dist[x, y] + 1;
                                queue.Enqueue((nx, ny));
                            }
                    }
                    for (int i = 0; i < Hex.Cols; i++)
                        for (int j = 0; j < Hex.Rows; j++)
                            Assert.AreEqual(dist[i, j], Hex.Distance(c, r, i, j), $"({c},{r}) to ({i},{j})");
                }
        }

        [Test]
        public void ThreeCopiesMergeIntoTwoStars()
        {
            var p = Rich();
            var pebble = Unit("Pebble");
            Stock(p, pebble, pebble, pebble);
            Assert.IsTrue(p.Buy(0));
            Assert.IsTrue(p.Buy(1));
            Assert.IsTrue(p.Move(Spot.OnBench(0), Spot.OnBoard(3, 3)));
            Assert.IsTrue(p.Buy(2));
            var all = p.AllPieces().ToList();
            Assert.AreEqual(1, all.Count);
            Assert.AreEqual(2, all[0].Stars);
            Assert.AreSame(all[0], p.Board[(3, 3)], "the merged piece stays where a copy stood on the board");
            Assert.AreEqual(100 - 3, p.Gold);
        }

        [Test]
        public void NineCopiesChainIntoThreeStars()
        {
            var p = Rich();
            var dart = Unit("Dart");
            for (int i = 0; i < 9; i++)
            {
                Stock(p, dart);
                Assert.IsTrue(p.Buy(0), $"copy {i + 1}");
            }
            var all = p.AllPieces().ToList();
            Assert.AreEqual(1, all.Count);
            Assert.AreEqual(3, all[0].Stars);
            Assert.AreEqual(9, all[0].Value);
        }

        [Test]
        public void AFullBenchStillTakesTheCopyThatMerges()
        {
            var p = Rich();
            var moss = Unit("Moss");
            var cinder = Unit("Cinder");
            Stock(p, moss);
            p.Buy(0);
            Stock(p, moss);
            p.Buy(0);
            for (int i = 0; i < 6; i++)
            {
                Stock(p, Roster.All[4 + i % 4]); // cost-two units, never three of one
                Assert.IsTrue(p.Buy(0));
            }
            Assert.AreEqual(-1, p.FreeBench());
            Stock(p, cinder);
            Assert.IsFalse(p.CanBuy(0), "nothing to merge with, no room");
            Stock(p, moss);
            Assert.IsTrue(p.Buy(0));
            Assert.IsTrue(p.AllPieces().Any(x => x.Def == moss && x.Stars == 2));
        }

        [Test]
        public void IncomeAddsInterestAndStreaks()
        {
            var p = new Player { Gold = 0 };
            Assert.AreEqual(5, p.Income());
            p.Gold = 37;
            Assert.AreEqual(8, p.Income());
            p.Gold = 90;
            Assert.AreEqual(10, p.Income(), "interest stops at five");
            p.Gold = 0;
            p.Streak = -4;
            Assert.AreEqual(7, p.Income());
            p.Streak = 6;
            Assert.AreEqual(8, p.Income());
        }

        [Test]
        public void ShopOddsFollowTheLevel()
        {
            var pool = new Pool(3);
            for (int i = 0; i < 200; i++)
            {
                var d = pool.Draw(1);
                Assert.AreEqual(1, d.Cost, "level one only sees the cheapest units");
                pool.Return(d);
            }
            int expensive = 0;
            for (int i = 0; i < 2000; i++)
            {
                var d = pool.Draw(8);
                if (d.Cost == 3) expensive++;
                pool.Return(d);
            }
            Assert.That(expensive, Is.InRange(700, 900), "forty percent at the top level");
        }

        [Test]
        public void TheSharedPoolRunsOut()
        {
            var pool = new Pool(5);
            int drawn = 0;
            while (pool.Draw(1) != null) drawn++;
            Assert.AreEqual(4 * Roster.PoolSize(1), drawn);
        }

        [Test]
        public void TraitsCountDifferentUnitsOnly()
        {
            var pebble = Unit("Pebble"); // Guard, Swift
            var moss = Unit("Moss"); // Guard, Arcane
            var counts = Combat.TraitCounts(new[] { new Piece { Def = pebble }, new Piece { Def = pebble }, new Piece { Def = moss } });
            Assert.AreEqual(2, counts[(int)Trait.Guard]);
            Assert.AreEqual(1, counts[(int)Trait.Swift]);
            Assert.AreEqual(1, Roster.TraitLevel(counts[(int)Trait.Guard]));
        }

        [Test]
        public void LevelsComeFromExperience()
        {
            var p = new Player { Gold = 40 };
            p.AddXp(2);
            Assert.AreEqual(2, p.Level);
            p.AddXp(2);
            Assert.AreEqual(3, p.Level);
            Assert.IsTrue(p.BuyXp());
            Assert.AreEqual(3, p.Level);
            Assert.AreEqual(2, p.XpLeft);
        }

        [Test]
        public void TheBoardHoldsOnlyAsManyUnitsAsTheLevel()
        {
            var p = Rich();
            p.Level = 1;
            Stock(p, Unit("Pebble"), Unit("Dart"));
            p.Buy(0);
            p.Buy(1);
            Assert.IsTrue(p.Move(Spot.OnBench(0), Spot.OnBoard(0, 0)));
            Assert.IsFalse(p.Move(Spot.OnBench(1), Spot.OnBoard(1, 0)));
            Assert.IsTrue(p.Move(Spot.OnBench(1), Spot.OnBoard(0, 0)), "swapping keeps the count");
            Assert.IsFalse(p.Move(Spot.OnBench(0), Spot.OnBoard(0, 5)), "the enemy half is out of bounds");
        }

        [Test]
        public void TwoStarsBeatOneStar()
        {
            var bastion = Unit("Bastion");
            for (int col = 0; col < Hex.Cols; col++)
            {
                var fight = new Combat();
                fight.Add(new[] { (new Piece { Def = bastion, Stars = 2 }, col, 3) }, 0);
                fight.Add(new[] { (new Piece { Def = bastion }, 3, 3) }, 1);
                Assert.AreEqual(0, fight.Run(), $"column {col}");
            }
        }

        [Test]
        public void FightsAreDeterministic()
        {
            int Fight(out float time)
            {
                var a = new Player { Level = 8 };
                var b = new Player { Level = 8 };
                a.Board[(1, 3)] = new Piece { Def = Unit("Colossus") };
                a.Board[(3, 0)] = new Piece { Def = Unit("Pyre") };
                a.Board[(5, 1)] = new Piece { Def = Unit("Lantern") };
                b.Board[(2, 3)] = new Piece { Def = Unit("Gale") };
                b.Board[(4, 3)] = new Piece { Def = Unit("Flint") };
                b.Board[(3, 1)] = new Piece { Def = Unit("Oracle") };
                var c = new Combat();
                c.Add(a.Board.Select(kv => (kv.Value, kv.Key.col, kv.Key.row)), 0);
                c.Add(b.Board.Select(kv => (kv.Value, kv.Key.col, kv.Key.row)), 1);
                int w = c.Run();
                time = c.Time;
                return w;
            }
            int w1 = Fight(out float t1);
            int w2 = Fight(out float t2);
            Assert.AreEqual(w1, w2);
            Assert.AreEqual(t1, t2);
            Assert.Less(t1, Combat.TimeLimit, "the fight ends before the time limit");
        }

        [Test]
        public void BrainAgainstBrainRarelyDraws()
        {
            int rounds = 0, draws = 0;
            for (int s = 0; s < 10; s++)
            {
                var game = new Game(500 + s);
                Assert.AreNotEqual(-1, game.Play(new Brain(), new Brain()), "someone falls in time");
                var p = game.Players[0];
                rounds += game.Round;
                draws += game.Round - p.Wins - p.Losses;
            }
            Assert.Less(draws, rounds / 5, $"{draws} draws in {rounds} rounds");
        }

        [Test]
        public void TheBrainBeatsRandomBuyers()
        {
            int wins = 0, games = 20;
            for (int s = 0; s < games; s++)
            {
                var game = new Game(100 + s);
                // Alternate seats so the side of the board makes no difference
                bool first = s % 2 == 0;
                int w = first ? game.Play(new Brain(), new RandomShopper(s)) : game.Play(new RandomShopper(s), new Brain());
                if (w == (first ? 0 : 1)) wins++;
            }
            Assert.GreaterOrEqual(wins, 17, $"brain won {wins} of {games}");
        }
    }
}
