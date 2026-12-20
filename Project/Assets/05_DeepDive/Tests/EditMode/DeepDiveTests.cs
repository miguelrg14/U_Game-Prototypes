// Miguel Rodríguez Gallego
using NUnit.Framework;
using UnityEngine;

namespace Prototypes.DeepDive.Tests
{
    public class DeepDiveTests
    {
        const float Dt = 1f / 120f;

        static Diver Deep() => new Diver { Position = new Vector2(0f, -50f) };

        [Test]
        public void FullThrustSettlesAtTheSpeedWhereDragBalancesIt()
        {
            var d = Deep();
            for (int i = 0; i < 120 * 10; i++) d.Step(Vector2.right, Vector2.zero, Dt);
            float expected = Diver.TerminalSpeed(Diver.Thrust);
            Assert.AreEqual(expected, d.Velocity.x, expected * 0.005f);
            // T = k v + c v²
            Assert.AreEqual(Diver.Thrust, Diver.LinearDrag * expected + Diver.QuadraticDrag * expected * expected, 1e-3f);
        }

        [Test]
        public void CoastingStopsOverTheDistanceTheDragLawGives()
        {
            var d = Deep();
            float v0 = 3.5f, v1 = 0.5f;
            d.Velocity = new Vector2(v0, 0f);
            float x0 = d.Position.x;
            while (d.Velocity.x > v1) d.Step(Vector2.zero, Vector2.zero, Dt / 4f);
            // dv/dt = −(k + c v) v  →  distance = ln((k + c v0) / (k + c v1)) / c
            float expected = Mathf.Log((Diver.LinearDrag + Diver.QuadraticDrag * v0) / (Diver.LinearDrag + Diver.QuadraticDrag * v1)) / Diver.QuadraticDrag;
            Assert.AreEqual(expected, d.Position.x - x0, expected * 0.02f);
        }

        [Test]
        public void NeutralBallastHoldsDepthAndPositiveBallastRises()
        {
            var still = Deep();
            still.Velocity = new Vector2(0f, -2f);
            // The linear part of the drag fades the last of the speed as e^(−k t): give it 20 s
            for (int i = 0; i < 120 * 20; i++) still.Step(Vector2.zero, Vector2.zero, Dt);
            Assert.AreEqual(0f, still.Velocity.y, 1e-3f, "comes to rest");
            float y = still.Position.y;
            for (int i = 0; i < 120 * 10; i++) still.Step(Vector2.zero, Vector2.zero, Dt);
            Assert.AreEqual(y, still.Position.y, 1e-3f, "and stays at that depth");

            var floaty = Deep();
            floaty.Ballast = 1f;
            for (int i = 0; i < 120 * 10; i++) floaty.Step(Vector2.zero, Vector2.zero, Dt);
            Assert.AreEqual(Diver.TerminalSpeed(Diver.BallastAcceleration), floaty.Velocity.y, 0.01f, "rises at its own terminal speed");
        }

        [Test]
        public void AnIdleDiverDriftsWithTheCurrent()
        {
            var d = Deep();
            var current = new Vector2(2.5f, 0f);
            for (int i = 0; i < 120 * 15; i++) d.Step(Vector2.zero, current, Dt);
            Assert.AreEqual(current.x, d.Velocity.x, 0.01f);
            Assert.AreEqual(2.5f, DiveGame.Current(new Vector2(0f, -9f)).x, 1e-4f, "strongest in the middle of the band");
            Assert.AreEqual(0f, DiveGame.Current(new Vector2(0f, -3f)).x, 1e-4f, "still water above it");
        }

        [Test]
        public void AirLastsItsTimeUnderwaterAndRefillsAtTheSurface()
        {
            var d = Deep();
            float t = 0f;
            while (d.Oxygen > 0f)
            {
                d.Step(Vector2.zero, Vector2.zero, Dt);
                t += Dt;
            }
            Assert.AreEqual(Diver.OxygenSeconds, t, 2 * Dt);

            var surfacing = new Diver { Position = new Vector2(0f, 0.5f), Velocity = new Vector2(0f, 6f), Oxygen = 0.2f };
            float peak = 0f;
            while (surfacing.Position.y >= 0f)
            {
                surfacing.Step(Vector2.zero, Vector2.zero, Dt);
                peak = Mathf.Max(peak, surfacing.Position.y);
            }
            Assert.AreEqual(0.5f + 36f / (2f * Diver.Gravity), peak, 0.05f, "out of the water it flies like a stone");
            Assert.Greater(surfacing.Oxygen, 0.2f, "and breathes while it is up");
        }

        [Test]
        public void JellyfishStingAndCostAir()
        {
            var game = new DiveGame(1);
            var jelly = game.Jellies[0];
            game.Diver.Position = jelly.Home;
            float before = game.Diver.Oxygen;
            int stings = 0;
            game.Sting += _ => stings++;
            for (int i = 0; i < 60; i++)
            {
                game.Diver.Position = jelly.Position;
                game.Step(Vector2.zero, 0f, Dt);
            }
            Assert.AreEqual(1, stings, "once, then a moment to get away");
            Assert.Less(game.Diver.Oxygen, before - 0.14f);
        }

        [Test]
        public void TheBotKeepsBreathingAndCollectsPearls()
        {
            int total = 0;
            float deepest = 0f;
            for (int seed = 1; seed <= 4; seed++)
            {
                var game = new DiveGame(seed);
                while (game.State == DiveState.Playing && game.Time < 180f)
                {
                    var (input, ballast) = DiveBot.Steer(game);
                    game.Step(input, ballast, 1f / 60f);
                }
                Assert.AreEqual(DiveState.Playing, game.State, $"seed {seed}: ran out of air at {game.Diver.Position}");
                total += game.Score;
                deepest = Mathf.Max(deepest, game.DeepestDive);
            }
            Debug.Log($"Bot: {total / 4f:0.0} points in 3 minutes on average, deepest {deepest:0.0} m");
            Assert.Greater(total / 4f, 10f);
        }
    }
}
