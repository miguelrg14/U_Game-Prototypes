// Miguel Rodríguez Gallego
using System.Linq;
using NUnit.Framework;

namespace Prototypes.GridTactics.Tests
{
    public class GridTacticsTests
    {
        [Test]
        public void ForestsCostTwoAndWaterBlocks()
        {
            var b = new Battle();
            var u = b.Add(Kind.Knight, 0, 0, 0); // four moves
            b.Map[1, 0] = Terrain.Forest;
            b.Map[0, 1] = Terrain.Water;
            var reach = b.Reach(u);
            Assert.AreEqual(2, reach[(1, 0)]);
            Assert.IsFalse(reach.ContainsKey((0, 1)), "water");
            Assert.AreEqual(4, reach[(3, 0)]);
            Assert.IsFalse(reach.ContainsKey((4, 0)));
            Assert.IsTrue(reach.ContainsKey((1, 2)), "round the water through the forest: 2 + 1 + 1");
        }

        [Test]
        public void EnemiesBlockAndFriendsCanBePassedButNotStoodOn()
        {
            var b = new Battle();
            for (int y = 0; y < Battle.H; y++)
                if (y != 4 && y != 5) b.Map[3, y] = Terrain.Rock;
            var u = b.Add(Kind.Rider, 0, 2, 4); // six moves
            b.Add(Kind.Knight, 0, 3, 4);
            b.Add(Kind.Knight, 1, 3, 5);
            var reach = b.Reach(u);
            Assert.IsFalse(reach.ContainsKey((3, 4)), "a friend's tile is not a place to stop");
            Assert.IsTrue(reach.ContainsKey((4, 4)), "but it can be walked through");
            Assert.IsFalse(reach.ContainsKey((3, 5)));
        }

        [Test]
        public void CoverAndMagicChangeDamage()
        {
            var b = new Battle();
            var knight = b.Add(Kind.Knight, 0, 0, 0);
            var mage = b.Add(Kind.Mage, 0, 0, 1);
            var target = b.Add(Kind.Knight, 1, 1, 0);
            Assert.AreEqual(9 - 5, b.Damage(knight, target, 1, 0));
            b.Map[1, 0] = Terrain.Forest;
            Assert.AreEqual(9 - 5 - 2, b.Damage(knight, target, 1, 0));
            Assert.AreEqual(9 - 5 / 2, b.Damage(mage, target, 1, 0), "magic ignores cover and half the armour");
            target.Hp = 1;
            Assert.AreEqual(1, b.Damage(b.Add(Kind.Cleric, 0, 5, 5), target, 1, 0), "never less than one");
        }

        [Test]
        public void TheTargetStrikesBackOnlyWithinItsRange()
        {
            var b = new Battle();
            var archer = b.Add(Kind.Archer, 0, 0, 0);
            var knight = b.Add(Kind.Knight, 1, 2, 0);
            var f = b.Predict(archer, 0, 0, knight);
            Assert.IsFalse(f.Counter, "a knight cannot answer an arrow from two tiles");
            var rider = b.Add(Kind.Rider, 0, 2, 1);
            f = b.Predict(rider, 2, 1, knight);
            Assert.IsTrue(f.Counter);
            Assert.AreEqual(9 - 3, f.Taken);
            var adjacent = b.Add(Kind.Archer, 0, 3, 0);
            Assert.IsFalse(b.Targets(adjacent, 3, 0).Contains(knight), "archers cannot shoot next to them");
        }

        [Test]
        public void ArchersSeeFurtherFromAHill()
        {
            var b = new Battle();
            var archer = b.Add(Kind.Archer, 0, 0, 0);
            var target = b.Add(Kind.Knight, 1, 4, 0);
            Assert.IsFalse(b.Targets(archer, 0, 0).Contains(target));
            b.Map[0, 0] = Terrain.Hill;
            Assert.IsTrue(b.Targets(archer, 0, 0).Contains(target));
        }

        [Test]
        public void ActingAppliesTheForecastAndAKillHasNoCounter()
        {
            var b = new Battle();
            var knight = b.Add(Kind.Knight, 0, 0, 0);
            var mage = b.Add(Kind.Mage, 1, 1, 0);
            var f = b.Act(knight, mage);
            Assert.AreEqual(8, f.Dealt);
            Assert.AreEqual(13 - 8, mage.Hp);
            Assert.AreEqual(22 - f.Taken, knight.Hp);
            Assert.IsTrue(f.Counter);
            b.EndTurn();
            b.EndTurn();
            f = b.Act(knight, mage);
            Assert.IsTrue(f.Kills);
            Assert.IsFalse(f.Counter);
            Assert.AreEqual(0, b.Winner);
        }

        [Test]
        public void HealingStopsAtFullHealth()
        {
            var b = new Battle();
            var cleric = b.Add(Kind.Cleric, 0, 0, 0);
            var knight = b.Add(Kind.Knight, 0, 1, 0);
            b.Add(Kind.Knight, 1, 9, 9);
            Assert.IsFalse(b.Targets(cleric, 0, 0).Contains(knight), "nothing to heal");
            knight.Hp = 19;
            b.Act(cleric, knight);
            Assert.AreEqual(22, knight.Hp);
        }

        [Test]
        public void MovesFollowTheRules()
        {
            var b = new Battle();
            var u = b.Add(Kind.Knight, 0, 0, 0);
            var enemy = b.Add(Kind.Knight, 1, 9, 9);
            Assert.IsFalse(b.Move(u, 5, 0), "too far");
            Assert.IsFalse(b.Move(enemy, 8, 9), "not its turn");
            Assert.IsTrue(b.Move(u, 2, 2));
            Assert.IsFalse(b.Move(u, 2, 3), "one move a turn");
        }

        [Test]
        public void GeneratedMapsAreJoinedUpAndMirrored()
        {
            for (int s = 0; s < 30; s++)
            {
                var b = Battle.Generate(s);
                Assert.IsTrue(b.Connected(), $"seed {s}");
                Assert.AreEqual(12, b.Units.Count);
                foreach (var u in b.Units) Assert.IsTrue(Battle.Passable(b.Map[u.X, u.Y]));
            }
        }

        [Test]
        public void TheTacticianTakesAKill()
        {
            var b = new Battle();
            var rider = b.Add(Kind.Rider, 0, 0, 0);
            b.Add(Kind.Knight, 1, 5, 0); // healthy, far
            var weak = b.Add(Kind.Archer, 1, 0, 4);
            weak.Hp = 3;
            var o = new Tactician().Next(b);
            Assert.AreSame(rider, o.Unit);
            Assert.AreSame(weak, o.Target, o.Why);
        }

        [Test]
        public void TheTacticianBeatsRandomPlay()
        {
            int wins = 0, games = 12;
            for (int s = 0; s < games; s++)
            {
                var b = Battle.Generate(s);
                bool blue = s % 2 == 0;
                int w = blue ? Play.Run(b, new Tactician(), new RandomCommander(s)) : Play.Run(b, new RandomCommander(s), new Tactician());
                if (w == (blue ? 0 : 1)) wins++;
            }
            Assert.GreaterOrEqual(wins, 11, $"won {wins} of {games}");
        }

        [Test]
        public void TacticianAgainstItselfEndsInTime()
        {
            for (int s = 0; s < 6; s++)
            {
                var b = Battle.Generate(100 + s);
                Play.Run(b, new Tactician(), new Tactician());
                Assert.IsTrue(b.Over);
                Assert.Less(b.Turn, 40, $"seed {100 + s} went to the turn limit");
            }
        }
    }
}
