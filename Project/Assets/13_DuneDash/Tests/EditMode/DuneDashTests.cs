// Miguel Rodríguez Gallego
using NUnit.Framework;
using UnityEngine;

namespace Prototypes.DuneDash.Tests
{
    public class DuneDashTests
    {
        const float Dt = 1f / 240f;

        static DashGame Clear()
        {
            var g = new DashGame(1);
            g.Obstacles.Clear();
            g.Step(true, false, Dt); // start running
            g.Y = 0f;
            g.VelocityY = 0f;
            return g;
        }

        static float Peak(bool hold)
        {
            var g = Clear();
            g.Step(true, false, Dt);
            float peak = 0f;
            for (int i = 0; i < 480; i++)
            {
                g.Step(hold, false, Dt);
                peak = Mathf.Max(peak, g.Y);
            }
            return peak;
        }

        [Test]
        public void HoldingJumpsHigherThanATap()
        {
            Assert.AreEqual(DashGame.FullJumpHeight, Peak(true), 0.06f);
            Assert.AreEqual(DashGame.TapJumpHeight, Peak(false), 0.06f);
            Assert.Greater(DashGame.FullJumpHeight, 1.8f * DashGame.TapJumpHeight);
        }

        [Test]
        public void AFullJumpLastsItsFormula()
        {
            var g = Clear();
            g.Step(true, false, Dt);
            float t = Dt;
            while (!g.Grounded && t < 3f)
            {
                g.Step(true, false, Dt);
                t += Dt;
            }
            Assert.AreEqual(DashGame.FullJumpTime, t, 0.02f);
        }

        [Test]
        public void PressingDownInTheAirDropsFaster()
        {
            float Land(bool down)
            {
                var g = Clear();
                g.Step(true, false, Dt);
                float t = 0f;
                for (int i = 0; i < 1000 && (t < 0.1f || !g.Grounded); i++)
                {
                    g.Step(false, down && t > 0.1f, Dt);
                    t += Dt;
                }
                return t;
            }
            Assert.Less(Land(true), Land(false));
        }

        [Test]
        public void DuckingPassesUnderTheMiddleHawkButNotTheLowOne()
        {
            var g = Clear();
            var mid = new Obstacle { Kind = ObstacleKind.MidHawk, X = g.Distance - 0.3f, Width = 1.1f, Bottom = 0.95f, Top = 1.7f };
            var low = new Obstacle { Kind = ObstacleKind.LowHawk, X = g.Distance - 0.3f, Width = 1.1f, Bottom = 0.2f, Top = 0.95f };
            var high = new Obstacle { Kind = ObstacleKind.HighHawk, X = g.Distance - 0.3f, Width = 1.1f, Bottom = 1.8f, Top = 2.5f };
            Assert.IsTrue(g.Hits(mid));
            g.Ducking = true;
            Assert.IsFalse(g.Hits(mid));
            Assert.IsTrue(g.Hits(low));
            g.Ducking = false;
            Assert.IsFalse(g.Hits(high), "the high hawk passes over a runner standing up");
        }

        [Test]
        public void GapsAreNeverShorterThanAFullJumpAndAReaction()
        {
            var g = new DashGame(3);
            g.Step(true, false, Dt);
            for (int i = 0; i < 240 * 60 && g.State == RunState.Running; i++)
            {
                // A ghost run: keep the runner up out of the way to see every obstacle the game makes
                g.Y = 10f;
                g.VelocityY = 0f;
                g.Step(false, false, 1f / 60f);
                for (int k = 1; k < g.Obstacles.Count; k++)
                {
                    var a = g.Obstacles[k - 1];
                    var b = g.Obstacles[k];
                    float gap = b.X - (a.X + a.Width);
                    Assert.GreaterOrEqual(gap, DashGame.MinGap(DashGame.StartSpeed) - 1e-3f);
                }
            }
            Assert.Greater(g.Speed, 15f, "a minute in, the speed has climbed");
        }

        [Test]
        public void HittingARockEndsTheRun()
        {
            var g = Clear();
            g.Obstacles.Add(new Obstacle { Kind = ObstacleKind.BigRock, X = g.Distance + 3f, Width = 1f, Top = 1.6f });
            for (int i = 0; i < 240 && g.State == RunState.Running; i++) g.Step(false, false, Dt);
            Assert.AreEqual(RunState.Over, g.State);
        }

        [Test]
        public void NothingMovesBeforeTheFirstJump()
        {
            var g = new DashGame(1);
            for (int i = 0; i < 100; i++) g.Step(false, false, Dt);
            Assert.AreEqual(RunState.Ready, g.State);
            Assert.AreEqual(0f, g.Distance);
        }

        [Test]
        public void TheBotRunsThreeMinutes([Values(1, 2, 3)] int seed)
        {
            var g = new DashGame(seed);
            var bot = new DashBot();
            for (int i = 0; i < 120 * 180 && g.State != RunState.Over; i++)
            {
                var (jump, down) = bot.Step(g);
                g.Step(jump, down, 1f / 120f);
            }
            Assert.AreNotEqual(RunState.Over, g.State, $"crashed at {g.Distance:0} m, {g.Speed:0.0} m/s");
            Assert.Greater(g.Jumps, 50);
            Assert.Greater(g.Ducks, 5);
        }
    }
}
