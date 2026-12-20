// Miguel Rodríguez Gallego
using NUnit.Framework;
using UnityEngine;

namespace Prototypes.Updraft.Tests
{
    public class UpdraftTests
    {
        const float Dt = 1f / 120f;

        static UpdraftGame Open(int seed = 1)
        {
            var g = new UpdraftGame(seed);
            g.Gates.Clear(); // an empty sky unless the test adds gates
            return g;
        }

        [Test]
        public void NothingHappensUntilTheFirstTap()
        {
            var g = new UpdraftGame(1);
            for (int i = 0; i < 240; i++) g.Step(false, Dt);
            Assert.AreEqual(FlightState.Ready, g.State);
            Assert.AreEqual(UpdraftGame.Height / 2f, g.Y);
            Assert.AreEqual(0f, g.Distance);
        }

        [Test]
        public void AFlapRisesBySpeedSquaredOverTwoG()
        {
            var g = Open();
            g.Flap();
            float start = g.Y, peak = g.Y;
            for (int i = 0; i < 120; i++)
            {
                g.Step(false, Dt);
                peak = Mathf.Max(peak, g.Y);
            }
            Assert.AreEqual(UpdraftGame.FlapRise, peak - start, 0.04f);
        }

        [Test]
        public void TheFloorCrashesAndTheSkyOnlyStopsTheClimb()
        {
            var g = Open();
            g.Flap();
            for (int i = 0; i < 60; i++) g.Step(i % 12 == 0, Dt);
            Assert.AreEqual(FlightState.Flying, g.State);
            for (int i = 0; i < 240; i++) g.Step(i % 6 == 0, Dt);
            Assert.AreEqual(FlightState.Flying, g.State, "the ceiling does not crash");
            Assert.LessOrEqual(g.Y, UpdraftGame.Height - UpdraftGame.Radius + 1e-4f);
            for (int i = 0; i < 360 && g.State == FlightState.Flying; i++) g.Step(false, Dt);
            Assert.AreEqual(FlightState.Crashed, g.State);
        }

        [Test]
        public void FlyingThroughTheGapScoresAndTouchingAStalkCrashes()
        {
            var g = Open();
            g.Gates.Add(new Gate { X = 2f, GapCentre = 5f, GapHeight = 3f });
            g.Flap();
            g.Velocity = 0f;
            g.Y = 5f;
            int scored = 0;
            g.Scored += () => scored++;
            // Hold the lantern level through the gap
            for (int i = 0; i < 180; i++)
            {
                g.Velocity = 0f;
                g.Y = 5f;
                g.Step(false, Dt);
            }
            Assert.AreEqual(1, scored);
            Assert.AreEqual(FlightState.Flying, g.State);

            var h = Open();
            h.Gates.Add(new Gate { X = 2f, GapCentre = 5f, GapHeight = 3f });
            h.Flap();
            for (int i = 0; i < 180 && h.State == FlightState.Flying; i++)
            {
                h.Velocity = 0f;
                h.Y = 6.4f; // the top of the lantern reaches into the upper stalk
                h.Step(false, Dt);
            }
            Assert.AreEqual(FlightState.Crashed, h.State);
        }

        [Test]
        public void AVentSlowsTheFallBelowItsGap()
        {
            var g = Open();
            g.Gates.Add(new Gate { X = 1.2f, GapCentre = 6f, GapHeight = 3f, Vent = true });
            g.Flap();
            g.Y = 3f;
            g.Velocity = 0f;
            Assert.IsTrue(g.InVent(out float lift));
            Assert.AreEqual(UpdraftGame.VentLift, lift);
            g.Step(false, 0.1f);
            Assert.AreEqual(-(UpdraftGame.Gravity - UpdraftGame.VentLift) * 0.1f, g.Velocity, 1e-4f, "it still falls, but slower");
            g.Y = 8f;
            Assert.IsFalse(g.InVent(out _), "above the gap's middle the vent does nothing");
        }

        [Test]
        public void GapsTightenAndTheWorldSpeedsUpButEveryStepIsReachable()
        {
            var g = new UpdraftGame(7);
            float lastCentre = float.NaN, firstGap = g.Gates[0].GapHeight;
            for (int i = 0; i < 60; i++) g.Spawn();
            g.Gates.RemoveAt(0);
            foreach (var gate in g.Gates)
            {
                Assert.GreaterOrEqual(gate.GapHeight, UpdraftGame.MinGap);
                if (!float.IsNaN(lastCentre)) Assert.LessOrEqual(Mathf.Abs(gate.GapCentre - lastCentre), UpdraftGame.MaxStep + 1e-4f);
                lastCentre = gate.GapCentre;
                Assert.Less(gate.GapHeight, firstGap);
            }
        }

        [Test]
        public void TheSameSeedMakesTheSameGates()
        {
            var a = new UpdraftGame(42);
            var b = new UpdraftGame(42);
            var c = new UpdraftGame(43);
            for (int i = 0; i < 5; i++) Assert.AreEqual(a.Gates[i].GapCentre, b.Gates[i].GapCentre);
            Assert.AreNotEqual(a.Gates[0].GapCentre, c.Gates[0].GapCentre);
        }

        [Test]
        public void TheBotFliesThroughFortyGates([Values(1, 2, 3)] int seed)
        {
            var g = new UpdraftGame(seed);
            var bot = new UpdraftBot();
            for (int i = 0; i < 120 * 60 * 3 && g.State != FlightState.Crashed && g.Score < 40; i++) g.Step(bot.Step(g, Dt), Dt);
            Assert.GreaterOrEqual(g.Score, 40, $"crashed after {g.Score} gates");
        }
    }
}
