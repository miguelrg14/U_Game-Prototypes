// Miguel Rodríguez Gallego
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Prototypes.BorrowedTime.Tests
{
    public class BorrowedTimeTests
    {
        static readonly Relic[] None = new Relic[0];

        static Card Of(string name) => Card.All_.First(c => c.Name == name);

        /// <summary> A fight with exactly these cards in the hand </summary>
        static Fight With(Foe[] foes, params string[] cards)
        {
            var f = new Fight(Card.Starter(), 70, 70, foes, None, 1);
            f.Hand.Clear();
            foreach (string c in cards) f.Hand.Add(Of(c));
            return f;
        }

        static Climb Play(int seed, float tough, Skill skill)
        {
            var c = new Climb(seed, tough);
            var p = new Player(seed) { Skill = skill };
            for (int k = 0; k < 5000 && c.Stage != Stage.Won && c.Stage != Stage.Lost; k++) p.Step(c);
            return c;
        }

        [Test]
        public void ACardCostsTimeAndTheySpendIt()
        {
            var f = With(new[] { Foe.Rat }, "Hammer", "Hammer", "Hammer");
            f.Play(0, 0);
            Assert.AreEqual(2, f.Clock);
            Assert.AreEqual(70, f.Life);
            Assert.AreEqual(19 - 7, f.Foes[0].Life);
            f.Play(0, 0); // tick 4: it bites for 5
            Assert.AreEqual(65, f.Life);
            Assert.AreEqual(4 + 5, f.Foes[0].Next);
        }

        [Test]
        public void WhoDiesFirstDoesNotAct()
        {
            var f = With(new[] { Foe.Rat }, "Sledge");
            f.Foes[0].Life = 10;
            f.Play(0, 0);
            Assert.IsTrue(f.Won);
            Assert.AreEqual(70, f.Life);
            Assert.AreEqual(0, f.Clock);
        }

        [Test]
        public void GuardHoldsAndGoesWithTheHand()
        {
            var f = With(new[] { Foe.Rat }, "Brace", "Brace");
            f.Play(0, -1);
            f.Play(0, -1);
            Assert.AreEqual(70, f.Life);
            Assert.AreEqual(14 - 5, f.Guard);
            f.Wind();
            Assert.AreEqual(0, f.Guard);
            Assert.AreEqual(5, f.Hand.Count);
            Assert.AreEqual(7, f.Clock);
        }

        [Test]
        public void DelayPutsThemOffAndCountersDouble()
        {
            var f = With(new[] { Foe.Sentry }, "Riposte", "Tap", "Riposte");
            f.Foes[0].Next = 2;
            f.Play(0, 0);
            Assert.AreEqual(38 - 10, f.Foes[0].Life);
            f.Play(0, 0); // delayed to 4 before tick 2 comes
            Assert.AreEqual(4, f.Foes[0].Next);
            Assert.AreEqual(70, f.Life);
        }

        [Test]
        public void RustLastsAsManyBlowsAndBurnGoesDown()
        {
            var f = With(new[] { Foe.Pendulum }, "Acid", "Double Tap", "Double Tap", "Ember");
            f.Play(0, 0);
            int before = f.Foes[0].Life;
            f.Play(0, 0);
            Assert.AreEqual(before - 14, f.Foes[0].Life);
            f.Play(0, 0);
            Assert.AreEqual(before - 14 - 7 - 5, f.Foes[0].Life - 0);
            before = f.Foes[0].Life;
            f.Play(0, 0); // tick 6
            Assert.AreEqual(before, f.Foes[0].Life);
            f.Hand.Add(Of("Brace"));
            f.Play(0, -1); // tick 8 burns
            Assert.AreEqual(before - 4, f.Foes[0].Life);
            Assert.AreEqual(3, f.Foes[0].Burn);
        }

        [Test]
        public void CardsPlayedOnceDoNotComeBack()
        {
            var f = With(new[] { Foe.Pendulum }, "Mainspring", "Hammer");
            int all = f.Pile.Count + f.Discard.Count;
            f.Play(0, -1);
            f.Play(0, 0);
            Assert.AreEqual(all + 1, f.Pile.Count + f.Discard.Count);
            Assert.AreEqual(92 - 9, f.Foes[0].Life);
        }

        [Test]
        public void CopiesDoNotKnowThePileNorTouchTheTable()
        {
            var f = With(new[] { Foe.Sentry, Foe.Rat }, "Blueprint", "Hammer");
            var c = f.Copy();
            c.Play(0, -1);
            c.Play(0, 0);
            Assert.AreEqual(3, c.Unknown);
            Assert.AreEqual(0, c.Hand.Count);
            Assert.AreEqual(2, f.Hand.Count);
            Assert.AreEqual(38, f.Foes[0].Life);
            Assert.AreEqual(0, f.Clock);
        }

        [Test]
        public void EveryCardSaysSomethingAndGetsBetter()
        {
            foreach (var c in Card.Pool)
            {
                Assert.IsNotEmpty(c.Text);
                Assert.IsNotNull(c.Better);
                Assert.IsNull(c.Better.Better);
                Assert.IsTrue(c.Better.Text != c.Text || c.Better.Cost < c.Cost, c.Name);
                Assert.LessOrEqual(c.Better.Cost, c.Cost);
                Assert.Greater(Player.Liking(c.Better, null), Player.Liking(c, null), c.Name);
            }
        }

        [Test]
        public void EveryRoomLeadsToTheTopAndWaysDoNotCross()
        {
            for (int seed = 0; seed < 200; seed++)
            {
                var c = new Climb(seed);
                foreach (var n in c.Map)
                {
                    if (n == null || n.Floor == Climb.Floors - 1) continue;
                    Assert.IsNotEmpty(n.Up);
                    foreach (int up in n.Up)
                    {
                        Assert.IsNotNull(c.Map[n.Floor + 1, up]);
                        if (n.Floor == Climb.Floors - 2 || up == n.Lane) continue;
                        var other = c.Map[n.Floor, up];
                        Assert.IsFalse(other != null && other.Up.Contains(n.Lane), $"seed {seed} floor {n.Floor}");
                    }
                }
                Assert.AreEqual(Room.Top, c.Map[Climb.Floors - 1, 1].Room);
            }
        }

        [Test]
        public void TheSameSeedIsTheSameClimb()
        {
            var a = Play(5, 0.75f, Skill.Search);
            var b = Play(5, 0.75f, Skill.Search);
            Assert.AreEqual(a.Life, b.Life);
            Assert.AreEqual(a.Trail, b.Trail);
            Assert.AreEqual(a.Deck, b.Deck);
        }

        [Test]
        public void ThinkingAheadWins()
        {
            int searched = Enumerable.Range(0, 40).Count(s => Play(s, 0.75f, Skill.Search).Stage == Stage.Won);
            int random = Enumerable.Range(0, 40).Count(s => Play(s, 0.75f, Skill.Random).Stage == Stage.Won);
            Assert.Greater(searched, 24);
            Assert.Less(random, 8);
        }
    }
}
