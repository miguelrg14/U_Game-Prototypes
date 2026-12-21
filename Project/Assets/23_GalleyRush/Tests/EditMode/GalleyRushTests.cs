// Miguel Rodríguez Gallego
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Prototypes.GalleyRush.Tests
{
    public class GalleyRushTests
    {
        static readonly CookInput[] Idle = new CookInput[2];

        static Station Find(Kitchen k, Tile kind) => k.Stations.First(s => s.Kind == kind);

        static void Run(Kitchen k, float seconds)
        {
            for (float t = 0f; t < seconds; t += Kitchen.Dt) k.Step(Idle);
        }

        static Kitchen WithCrew(int seed, int cooks, float seconds)
        {
            var k = new Kitchen(seed, cooks);
            var crew = new Crew(k);
            for (float t = 0f; t < seconds; t += Kitchen.Dt) k.Step(crew.Decide(c => true));
            return k;
        }

        [Test]
        public void EveryStationCanBeReached()
        {
            var k = new Kitchen(1, 1);
            foreach (var s in k.Stations.Where(s => s.Kind != Tile.Counter))
                Assert.IsNotNull(k.FirstStep(k.Cooks[0], (x, y) => System.Math.Abs(x - s.X) + System.Math.Abs(y - s.Y) == 1, out _), $"{s.Kind} at {s.X},{s.Y}");
        }

        [Test]
        public void CooksDoNotWalkThroughCountersOrEachOther()
        {
            var k = new Kitchen(1);
            k.Cooks[1].X = k.Cooks[1].FromX = k.Cooks[0].X + 1;
            k.Cooks[1].Y = k.Cooks[1].FromY = k.Cooks[0].Y;
            int x = k.Cooks[0].X;
            for (int i = 0; i < 20; i++) k.Step(new[] { new CookInput { Dx = 1 }, default });
            Assert.AreEqual(x, k.Cooks[0].X, "blocked by the other cook");
            for (int i = 0; i < 60; i++) k.Step(new[] { new CookInput { Dx = -1 }, default });
            Assert.AreEqual(1, k.Cooks[0].X, "stopped by the stove");
            Assert.AreEqual(-1, k.Cooks[0].FaceX);
        }

        [Test]
        public void MeatCooksThenBurns()
        {
            var k = new Kitchen(1);
            var stove = Find(k, Tile.Stove);
            stove.Item = Item.Of(Food.Meat);
            Run(k, Kitchen.CookTime * 0.8f);
            Assert.AreEqual(Prep.Raw, stove.Item.Prep);
            Run(k, Kitchen.CookTime * 0.4f);
            Assert.AreEqual(Prep.Cooked, stove.Item.Prep);
            Run(k, Kitchen.BurnTime);
            Assert.AreEqual(Prep.Burnt, stove.Item.Prep);
        }

        [Test]
        public void ChoppingNeedsSomeoneWorkingTheBoard()
        {
            var k = new Kitchen(1);
            var board = Find(k, Tile.Board);
            board.Item = Item.Of(Food.Tomato);
            Run(k, 3f);
            Assert.AreEqual(Prep.Raw, board.Item.Prep);
            var c = k.Cooks[0];
            c.X = c.FromX = board.X - 1;
            c.Y = c.FromY = board.Y;
            for (float t = 0f; t < Kitchen.ChopTime + 0.2f; t += Kitchen.Dt) k.Step(new[] { new CookInput { Dx = 1, Work = true }, default });
            Assert.AreEqual(Prep.Chopped, board.Item.Prep);
        }

        [Test]
        public void OnlyReadyIngredientsOfOneDishShareAPlate()
        {
            var plate = Item.Plate();
            Assert.IsFalse(Kitchen.CanPlate(plate, Item.Of(Food.Tomato)), "raw tomato");
            Assert.IsFalse(Kitchen.CanPlate(plate, Item.Of(Food.Meat, Prep.Burnt)), "burnt meat");
            Assert.IsTrue(Kitchen.CanPlate(plate, Item.Of(Food.Tomato, Prep.Chopped)));
            plate.On.Add(Item.Of(Food.Tomato, Prep.Chopped));
            Assert.IsFalse(Kitchen.CanPlate(plate, Item.Of(Food.Tomato, Prep.Chopped)), "a second tomato");
            Assert.IsTrue(Kitchen.CanPlate(plate, Item.Of(Food.Bread)), "still a deluxe");
        }

        [Test]
        public void StationsRefuseWhatTheyCannotTake()
        {
            var k = new Kitchen(1);
            var c = k.Cooks[0];
            c.Held = Item.Of(Food.Tomato);
            k.Interact(c, Find(k, Tile.Stove));
            Assert.IsNotNull(c.Held, "no tomato on the stove");
            c.Held = Item.Plate();
            k.Interact(c, Find(k, Tile.Board));
            Assert.IsNotNull(c.Held, "no plate on the board");
            k.Interact(c, Find(k, Tile.Window));
            Assert.IsNotNull(c.Held, "no empty plate served");
        }

        [Test]
        public void ServingPaysMoreWhenItIsQuick()
        {
            int Pay(float share)
            {
                var k = new Kitchen(1);
                k.Orders.Clear();
                k.Orders.Add(new Order { Recipe = Recipe.Salad, Patience = 60f, Left = 60f * share });
                var plate = Item.Plate();
                plate.On.Add(Item.Of(Food.Tomato, Prep.Chopped));
                Assert.IsFalse(k.Serve(plate), "half a salad");
                plate.On.Add(Item.Of(Food.Lettuce, Prep.Chopped));
                Assert.IsTrue(k.Serve(plate));
                Assert.IsEmpty(k.Orders);
                return k.Score;
            }
            Assert.AreEqual(30, Pay(1f));
            Assert.AreEqual(22, Pay(0.2f));
        }

        [Test]
        public void LateOrdersLeaveAndCostPoints()
        {
            var k = new Kitchen(1);
            Run(k, 130f);
            Assert.Greater(k.Expired, 0);
            Assert.AreEqual(-10 * k.Expired, k.Score);
            Assert.LessOrEqual(k.Orders.Count, Kitchen.MaxOrders);
        }

        [Test]
        public void TheCrewKeepsUpWithTheOrders()
        {
            for (int seed = 1; seed <= 8; seed++)
            {
                var k = WithCrew(seed, 2, 240f);
                TestContext.WriteLine($"seed {seed}: served {k.Served}, expired {k.Expired}, score {k.Score}");
                Assert.GreaterOrEqual(k.Served, 11, $"seed {seed}");
                Assert.LessOrEqual(k.Expired, 2, $"seed {seed}");
            }
        }

        [Test]
        public void TwoCooksBeatOne()
        {
            int one = 0, two = 0;
            for (int seed = 1; seed <= 5; seed++)
            {
                one += WithCrew(seed, 1, 240f).Score;
                two += WithCrew(seed, 2, 240f).Score;
            }
            TestContext.WriteLine($"one {one}, two {two}");
            Assert.Greater(two, one);
        }

        [Test]
        public void TheCrewFinishesWhatThePlayerStarted()
        {
            // The first cook stands still; a chopped tomato and lettuce lie about for a salad order
            var k = new Kitchen(1);
            k.Orders.Clear();
            k.Orders.Add(new Order { Recipe = Recipe.Salad, Patience = 90f, Left = 90f });
            k.NextOrder = 1000f;
            var counters = k.Stations.Where(s => s.Kind == Tile.Counter && s.X == 0 && s.Y > 0 && s.Y < k.H - 1).ToList();
            counters[0].Item = Item.Of(Food.Tomato, Prep.Chopped);
            counters[1].Item = Item.Of(Food.Lettuce, Prep.Chopped);
            var crew = new Crew(k);
            for (float t = 0f; t < 25f && k.Served == 0; t += Kitchen.Dt) k.Step(crew.Decide(c => c.Id == 1));
            Assert.AreEqual(1, k.Served);
            Assert.IsNull(counters[0].Item);
        }

        [Test]
        public void CooksMeetingInACorridorPassEachOther()
        {
            // This seed used to leave both stepping aside to the same side until four orders walked out
            Assert.LessOrEqual(WithCrew(4, 2, 240f).Expired, 1);
        }

        [Test]
        public void TheSameSeedPlaysTheSameShift()
        {
            var a = WithCrew(5, 2, 120f);
            var b = WithCrew(5, 2, 120f);
            Assert.AreEqual(a.Score, b.Score);
            Assert.AreEqual(a.Cooks[0].X, b.Cooks[0].X);
        }
    }
}
