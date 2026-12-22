// Miguel Rodríguez Gallego
using System;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;

namespace Prototypes.FiveFirsts.Tests
{
    public class FiveFirstsTests
    {
        static float[] Live(int seeds, Func<int, Island> make, Func<Island, float> of, int steps = 20 * 1200)
        {
            var r = new float[seeds];
            Parallel.For(0, seeds, s => { var i = make(s); for (int k = 0; k < steps; k++) i.Step(); r[s] = of(i); });
            return r;
        }

        [Test]
        public void WhereFoodIsHigh_TheyGrowTall_AndWhereItIsLowTheyDoNot()
        {
            float start = Enumerable.Range(0, 6).Average(s => new Island(s).Mean(g => g.Reach));
            var low = Live(6, s => new Island(s, 0.25f, 0.9f, false), i => i.Mean(g => g.Reach));
            var high = Live(6, s => new Island(s, 0.4f, 3.6f, false, 0.7f), i => i.Mean(g => g.Reach));
            TestContext.WriteLine($"start {start:0.00}, low {low.Average():0.00}, high {high.Average():0.00}");
            Assert.Greater(high.Min(), low.Max() * 1.4f);
            Assert.Less(low.Average(), start * 1.8f);
        }

        [Test]
        public void WithHunters_ThoseWhoGraze_SeeFurther()
        {
            var calm = Live(8, s => new Island(s, 0.25f, 3.4f, false), i => i.Mean(g => g.Sight));
            var wild = Live(8, s => new Island(s), i => i.Mean(g => g.Sight));
            TestContext.WriteLine($"calm {calm.Average():0.0}, hunted {wild.Average():0.0}");
            Assert.Greater(wild.Average(), calm.Average());
        }

        [Test]
        public void TheIsland_NeverEmpties_NorOverflows()
        {
            var least = Live(8, s => new Island(s), i => i.Beasts.Count);
            Assert.Greater(least.Min(), 20);
            Assert.LessOrEqual(least.Max(), Island.Most + 6);
        }

        [Test]
        public void EachFirst_CanBeDone_WithTheMatterThereIs_AndNoBodyDoesAll()
        {
            const float all = Game.Begin + Game.Grown + 4f;
            for (int f = 0; f < Game.Firsts; f++)
            {
                var g = Dreamer.Dream((First)f, all, 1);
                Assert.LessOrEqual(g.Cost, all);
                Assert.GreaterOrEqual(Dreamer.Ready(g, (First)f), 1f, ((First)f).ToString());
                Assert.Less(Enumerable.Range(0, Game.Firsts).Min(k => Dreamer.Ready(g, (First)k)), 1f, $"The one for {(First)f} does everything");
                Assert.Less(Dreamer.Ready(Genes.Starter(), (First)f), 1f);
            }
            // Looked for on purpose, too
            var dice = new Dice(4);
            float best = 0f;
            for (int start = 0; start < 12; start++)
            {
                var g = Genes.Random(dice);
                float Worst(Genes x) => Enumerable.Range(0, Game.Firsts).Min(k => Dreamer.Ready(x, (First)k)) - Mathf.Max(0f, x.Cost - all) * 10f;
                float at = Worst(g);
                for (int k = 0; k < 3000; k++) { var c = g.Child(dice, 0.15f); float w = Worst(c); if (w > at) { g = c; at = w; } }
                best = Mathf.Max(best, at);
            }
            TestContext.WriteLine($"best at all of them: {best:0.00}");
            Assert.Less(best, 1f);
        }

        [Test]
        public void ThePilot_DoesAllFive()
        {
            var time = new float[8];
            Parallel.For(0, 8, s =>
            {
                var game = new Game(s);
                var pilot = new Pilot(game, s);
                while (!game.Won && game.Time < 1200f) { var (x, y, use) = pilot.Act(); game.Step(x, y, use); }
                time[s] = game.Won ? game.Time : 9999f;
            });
            TestContext.WriteLine(string.Join(" ", time.Select(t => t.ToString("0"))));
            Assert.Less(time.Max(), 1200f);
            Assert.Greater(time.Min(), 60f);
        }

        [Test]
        public void ABody_NeverCostsMoreThanThereIs_AndIsOnlyChangedAtTheNest()
        {
            var game = new Game(1);
            var dice = new Dice(3);
            for (int k = 0; k < 400; k++) { game.Set((Gene)(int)(dice.Next() * Genes.Count), dice.Next()); Assert.LessOrEqual(game.Me.Genes.Cost, game.Matter + 0.01f); }
            game.Me.X = 20f;
            Assert.IsFalse(game.Set(Gene.Size, 0f));
            Assert.IsFalse(game.Become(Genes.Starter()));
        }

        [Test]
        public void EverySkin_IsClosed_AndTheSameOnBothSides()
        {
            var dice = new Dice(9);
            for (int k = 0; k < 12; k++)
            {
                var c = new Creature(Genes.Random(dice));
                c.Build(0.085f);
                var t = c.Mesh.triangles;
                var edges = new System.Collections.Generic.HashSet<(int, int)>();
                for (int i = 0; i < t.Length; i += 3) for (int e = 0; e < 3; e++) edges.Add((t[i + e], t[i + (e + 1) % 3]));
                Assert.Greater(c.Triangles, 500);
                foreach (var (a, b) in edges) Assert.IsTrue(edges.Contains((b, a)), $"body {k}: an edge with a face on one side only at {c.Mesh.vertices[a]}, box {c.Mesh.bounds.min} {c.Mesh.bounds.max}, scale {c.Genes.Scale}");
                Assert.AreEqual(0f, c.Mesh.bounds.center.x, 0.02f);
                UnityEngine.Object.DestroyImmediate(c.Mesh);
            }
        }

        [Test]
        public void TheSameIsland_LivesTheSameLife()
        {
            Island a = new Island(5), b = new Island(5);
            for (int k = 0; k < 4000; k++) { a.Step(); b.Step(); }
            Assert.AreEqual(a.Births, b.Births);
            Assert.AreEqual(a.Mean(g => g.Speed), b.Mean(g => g.Speed));
        }
    }
}
