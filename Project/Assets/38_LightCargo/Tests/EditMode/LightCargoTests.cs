// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Prototypes.LightCargo.Tests
{
    public class LightCargoTests
    {
        static Piece P(Good g, int x, int y, int turn = 0) => new Piece { Good = g, X = x, Y = y, Turn = turn, Aboard = true, Pay = 50, Due = 100f };
        static Hold Judge(float shake, params Piece[] p) { var h = new Hold { Remember = true }; var l = p.ToList(); h.Lay(l); h.Judge(l, shake); return h; }

        [Test]
        public void ShapesKeepTheirCellsWhenTurned()
        {
            for (int g = 0; g < Kind.Count; g++)
                for (int t = 0; t < 4; t++)
                {
                    var c = Kind.Shape((Good)g, t);
                    Assert.AreEqual(Kind.All[g].Cells.Length, c.Distinct().Count());
                    Assert.AreEqual((0, 0), (c.Min(a => a.x), c.Min(a => a.y)));
                }
        }

        [Test]
        public void EachThingMindsWhatTouchesIt()
        {
            var fish = P(Good.Fish, 2, 1); var ice = P(Good.Ice, 4, 1); var cat = P(Good.Cat, 2, 2);
            Judge(0f, fish); float alone = fish.Loss; Assert.Greater(alone, 0.03f);
            var h = Judge(0f, fish, ice); Assert.AreEqual(0f, fish.Loss, 1e-5f); Assert.IsTrue(h.Ties.Any(t => t.Good && t.From == 1 && t.To == 0));
            Judge(0f, fish, ice, cat); Assert.Greater(fish.Loss, 0.1f); StringAssert.Contains("cat", fish.Why);
            ice.X = 6; Judge(0f, fish, ice); Assert.AreEqual(alone, fish.Loss, 1e-5f, "ice further off does nothing");

            var hay = P(Good.Hay, 2, 1); var stove = P(Good.Stove, 5, 1); Judge(0f, hay, stove); Assert.Greater(hay.Loss, 0.2f);
            stove.X = 6; stove.Y = 2; Judge(0f, hay, stove); Assert.AreEqual(0f, hay.Loss);

            var eggs = P(Good.Eggs, 2, 0); var anvil = P(Good.Anvil, 2, 1); Judge(0f, eggs, anvil); Assert.Greater(eggs.Loss, 0.2f);
            eggs.Y = 1; anvil.Y = 0; Judge(0f, eggs, anvil); Assert.AreEqual(0f, eggs.Loss, "on top of it there is no harm");

            var tree = P(Good.Plant, 0, 2); Judge(0f, tree); Assert.AreEqual(0f, tree.Loss); tree.Y = 0; tree.X = 1; Judge(0f, tree); Assert.Greater(tree.Loss, 0f);
            tree.X = 0; tree.Y = 2; Judge(0f, tree, P(Good.Bees, 3, 2)); Assert.Less(tree.Loss, 0f);
        }

        [Test]
        public void WoolSavesVasesInStormsAndOnlyInStormsTheyBreak()
        {
            var vase = P(Good.Glass, 3, 1); Judge(0f, vase); Assert.AreEqual(0f, vase.Loss);
            Judge(1f, vase); Assert.Greater(vase.Loss, 0.2f);
            Judge(1f, vase, P(Good.Wool, 4, 1)); Assert.AreEqual(0f, vase.Loss);
        }

        [Test]
        public void WeightLeansTheShipAndSlowsIt()
        {
            var a = P(Good.Anvil, 0, 1); var b = P(Good.Anvil, 6, 1);
            var h = Judge(0f, a); Assert.Less(h.Lean, -0.5f); float slow = h.Pace;
            h = Judge(0f, a, b); Assert.AreEqual(0f, h.Lean, 1e-4f); Assert.Greater(h.Pace, slow, "twice the weight but level is faster");
            var clock = P(Good.Clock, 4, 1); Judge(0f, a, clock); Assert.Greater(clock.Loss, 0f); Judge(0f, a, b, clock); Assert.AreEqual(0f, clock.Loss, 0.001f);
        }

        [Test]
        public void NothingOverlapsNorIsLostWhateverIsTried()
        {
            var random = new Random(3);
            for (int seed = 1; seed <= 20; seed++)
            {
                var w = new World(seed);
                for (int n = 0; n < 1500 && !w.Over; n++)
                {
                    var offers = w.Islands[w.Here].Offers;
                    int before = w.Cargo.Count + offers.Count;
                    double what = random.NextDouble();
                    if (what < 0.7)
                    {
                        var p = random.Next(2) == 0 && w.Cargo.Count > 0 ? w.Cargo[random.Next(w.Cargo.Count)] : offers.Count > 0 ? offers[random.Next(offers.Count)] : null;
                        if (p == null) continue;
                        w.Place(p, random.Next(4), random.Next(-1, Hold.Wide), random.Next(-1, Hold.High));
                        Assert.AreEqual(before, w.Cargo.Count + offers.Count);
                    }
                    else if (what < 0.8 && w.Cargo.Count > 0) w.Unload(w.Cargo[random.Next(w.Cargo.Count)]);
                    else if (what < 0.83) w.Leave(random.Next(6), random.Next(2) == 0);
                    w.Step(0.5f);
                    Check(w.Cargo);
                }
            }
        }

        static void Check(List<Piece> cargo)
        {
            var taken = new HashSet<(int, int)>();
            foreach (var p in cargo)
            {
                if (p.Kind.Upright) Assert.AreEqual(0, p.Turn);
                foreach (var (x, y) in Kind.Shape(p.Good, p.Turn)) { Assert.IsTrue(Hold.Inside(p.X + x, p.Y + y)); Assert.IsTrue(taken.Add((p.X + x, p.Y + y)), "two things in one cell"); }
            }
        }

        [Test]
        public void PayIsForWhatArrivesAndWhen()
        {
            var p = P(Good.Bell, 0, 0); p.Pay = 80;
            Assert.AreEqual(80, World.Paid(p, 99f)); Assert.AreEqual(40, World.Paid(p, 101f));
            p.State = 0.5f; Assert.AreEqual(40, World.Paid(p, 99f)); p.State = 0.1f; Assert.AreEqual(0, World.Paid(p, 99f));
        }

        [Test]
        public void TheFlightTakesWhatWasForeseenWhateverTheStep()
        {
            for (int seed = 1; seed < 15; seed++)
                foreach (float step in new[] { 0.013f, 0.4f, 5f })
                {
                    var w = new World(seed);
                    var way = w.Find(w.At, w.Islands[3].At, 0f, w.Hold.Pace, true);
                    float hours = w.Hours(way, 0f, w.Hold.Pace, out _);
                    Assert.IsTrue(w.Leave(3, true));
                    while (w.Flying) w.Step(step);
                    Assert.AreEqual(hours + World.Dock, w.Hour, 0.12f);
                    Assert.AreEqual(3, w.Here);
                }
        }

        [Test]
        public void GoingRoundShakesLess()
        {
            float straight = 0f, round = 0f; int worse = 0;
            for (int seed = 1; seed <= 40; seed++)
            {
                var w = new World(seed);
                for (int i = 1; i < 6; i++)
                {
                    w.Hours(w.Find(w.At, w.Islands[i].At, 0f, 1f, false), 0f, 1f, out float a); w.Hours(w.Find(w.At, w.Islands[i].At, 0f, 1f, true), 0f, 1f, out float b);
                    straight += a; round += b; if (b > a + 1e-4f) worse++;
                }
            }
            Assert.AreEqual(0, worse); Assert.Less(round, straight * 0.4f, "what is left is where the island itself is under the storm");
        }

        [Test]
        public void CareBeatsTightAndAnyhow()
        {
            float Mean(Way way) => Enumerable.Range(1, 12).Average(i => (float)Pilot.Career(i, 1, way, 1500).Money);
            float any = Mean(Way.Anyhow), tight = Mean(Way.Tight), care = Mean(Way.Careful);
            UnityEngine.Debug.Log($"anyhow {any:0}, tight {tight:0}, careful {care:0}");
            Assert.Greater(care, any * 1.15f); Assert.Greater(any, tight, "packing tight puts everything beside everything");
            Assert.Greater(care, World.Debt); Assert.Less(any, World.Debt * 1.02f);
        }

        [Test]
        public void ThePlanIsWhatIsPutAboard()
        {
            for (int seed = 1; seed <= 10; seed++)
            {
                var w = new World(seed); var pilot = new Pilot(seed) { Tries = 1000 };
                for (int trip = 0; trip < 6; trip++)
                {
                    pilot.Decide(w); w.Arrange(pilot.Plan); Check(w.Cargo);
                    Assert.AreEqual(pilot.Plan.Count(p => p.Aboard), w.Cargo.Count); Assert.IsFalse(w.TooHeavy);
                    Assert.IsTrue(w.Leave(pilot.Stops[0], true)); while (w.Flying) w.Step(1f);
                }
            }
        }
    }
}
