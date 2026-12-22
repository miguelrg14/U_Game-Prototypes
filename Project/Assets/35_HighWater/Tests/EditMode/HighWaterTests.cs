// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Prototypes.HighWater.Tests
{
    public class HighWaterTests
    {
        static Dash Play(int seed, int beam)
        {
            var d = new Dash(new House(seed));
            var r = new Runner(d, beam);
            while (!d.Over) { var (x, y) = r.Act(); d.Step(1f / 60f, x, y); }
            return d;
        }

        static readonly Lazy<Dictionary<int, List<Dash>>> Minutes = new Lazy<Dictionary<int, List<Dash>>>(() =>
            new[] { 0, 1, 120 }.ToDictionary(b => b, b => Enumerable.Range(0, 24).Select(s => Play(s, b)).ToList()));

        [Test]
        public void EverythingInEveryHouse_CanBeReachedFromTheLadder()
        {
            for (int seed = 0; seed < 60; seed++)
            {
                var h = new House(seed);
                Assert.AreEqual(29, h.Spots.Count);
                int start = (int)(h.LadderX / House.Cell) + House.Wide * (int)((h.LadderY - 0.8f) / House.Cell);
                foreach (var s in h.Spots) Assert.Less(h.Distances(s.X, s.Y)[start], 40f, $"{s.Thing} in house {seed}");
            }
        }

        [Test]
        public void WallsStop_AndCornersAreSlidRound()
        {
            var d = new Dash(new House(3));
            var r = new Random(1);
            float ix = 1f, iy = 0f;
            for (int k = 0; k < 3500; k++)
            {
                if (k % 40 == 0) { double a = r.NextDouble() * 2 * Math.PI; ix = (float)Math.Cos(a); iy = (float)Math.Sin(a); }
                d.Step(1f / 60f, ix, iy);
                Assert.AreEqual(House.Floor, d.House[(int)(d.X / House.Cell), (int)(d.Y / House.Cell)]);
            }
        }

        [Test]
        public void MoreLoadAndDeeperWater_AreSlower_AndArmsAreFour()
        {
            Assert.Greater(Dash.Speed(0, 0f), Dash.Speed(2, 0f));
            Assert.Greater(Dash.Speed(2, 0f), Dash.Speed(2, 0.4f));
            var h = new House(1);
            Assert.AreEqual(0f, Dash.Depth(h, 5f, 5f, 10f));
            Assert.Greater(Dash.Depth(h, 5f, 5f, 59f), Dash.Depth(h, 5f, 5f, 40f));
            foreach (var d in Minutes.Value[120]) Assert.LessOrEqual(d.Load, Things.Hands);
        }

        [Test]
        public void ThePlan_IsKeptByTheLegs()
        {
            // What it planned to bring is what it brings: nothing is left in the arms when the water comes
            float left = (float)Minutes.Value[1].Average(d => d.Arms.Count);
            Assert.Less(left, 0.5f);
            foreach (var d in Minutes.Value[120]) Assert.Greater(d.Saved.Sum(t => Things.Slots(t)), 16);
        }

        [Test]
        public void PlanningTheMinute_RescuesMorePeople_ThanTakingTheNearest()
        {
            float Rescued(int beam) => (float)Minutes.Value[beam].SelectMany(d => Enumerable.Range(0, 25).Select(k => Keeper.Rescued(Keeper.Live(d.Saved, k)))).Average();
            float near = Rescued(0), plan = Rescued(120);
            TestContext.WriteLine($"nearest {near:0.00}, plan {plan:0.00}");
            Assert.Greater(plan, 1.25f * near);
        }

        [Test]
        public void NobodyLivesWithoutWater()
        {
            var a = new Attic(new[] { Thing.Food, Thing.Food, Thing.Otto }, 3);
            int day = 0;
            while (a.Aboard > 0 && day++ < 8) { foreach (var p in a.People) p.Eat = true; a.Night(); }
            Assert.AreEqual(End.Lost, a.End);
            Assert.LessOrEqual(day, 6);
        }

        [Test]
        public void TheSameHouseAndLuck_AreTheSameStory()
        {
            var kit = Minutes.Value[1][0].Saved;
            Attic a = Keeper.Live(kit, 11), b = Keeper.Live(kit, 11);
            Assert.AreEqual(a.Day, b.Day);
            Assert.AreEqual(a.End, b.End);
            CollectionAssert.AreEqual(a.Diary, b.Diary);
        }

        [Test]
        public void EveryWayOut_IsUsed_AndEveryAnswerDoesWhatItSays()
        {
            var ends = new HashSet<End>();
            for (int k = 0; k < 400; k++) ends.Add(Keeper.Live(Minutes.Value[1][k % 24].Saved, k).End);
            CollectionAssert.IsSubsetOf(new[] { End.Engine, End.Boat, End.Hills, End.Lost }, ends);
            // Each answer once, good and bad: a word nobody knows would throw
            var all = Enum.GetValues(typeof(Thing)).Cast<Thing>().ToArray();
            foreach (var h in Happenings.All.Append(Happenings.Engine))
                foreach (var c in h.Choices)
                    for (int seed = 0; seed < 12; seed++)
                    {
                        var a = new Attic(all, seed) { Today = h, Answer = c };
                        Assert.DoesNotThrow(() => a.Night(), c.Text);
                        Assert.IsTrue(a.Diary.Contains(c.GoodText) || c.BadText != null && a.Diary.Contains(c.BadText), c.Text);
                    }
        }

        [Test]
        public void WhatThingsAreWorth_IsMeasured()
        {
            var lab = new Lab(150);
            while (!lab.Over) lab.Step();
            Assert.Greater(lab.Worth(Thing.Tarp), 0.3f, "Rain is the water that does not run out");
            Assert.Greater(lab.Worth(Thing.Tarp), lab.Worth(Thing.Lamp));
        }
    }
}
