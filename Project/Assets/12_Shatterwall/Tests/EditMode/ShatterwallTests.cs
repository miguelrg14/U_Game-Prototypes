// Miguel Rodríguez Gallego
using NUnit.Framework;
using UnityEngine;

namespace Prototypes.Shatterwall.Tests
{
    public class ShatterwallTests
    {
        const float Dt = 1f / 120f;

        static WallGame Empty()
        {
            var g = new WallGame(1);
            g.Bricks.Clear();
            // Keep one far brick so the level is not cleared
            var keep = new Brick { X = 0, Y = 0, Health = 99, Rect = new Rect(-WallGame.HalfWidth, WallGame.Top - 0.5f, 0.1f, 0.1f) };
            g.Bricks.Add(keep);
            return g;
        }

        [Test]
        public void WhereTheBallMeetsTheBatSetsTheAngle()
        {
            Assert.AreEqual(Vector2.up, WallGame.Leave(0f));
            Assert.AreEqual(60f, Vector2.Angle(Vector2.up, WallGame.Leave(1f)), 1e-3f);
            Assert.AreEqual(30f, Vector2.Angle(Vector2.up, WallGame.Leave(-0.5f)), 1e-3f);
            Assert.Less(WallGame.Leave(-0.5f).x, 0f);

            var g = Empty();
            g.Launch();
            var ball = g.Balls[0];
            ball.Position = new Vector2(g.BatX + WallGame.NormalBat / 4f, 2f);
            ball.Velocity = Vector2.down * g.Speed;
            for (int i = 0; i < 60 && ball.Velocity.y < 0f; i++) g.Step(0f, false, Dt);
            Assert.AreEqual(30f, Vector2.Angle(Vector2.up, ball.Velocity), 1.5f, "a quarter of the way to the end: half the angle");
            Assert.Greater(ball.Velocity.x, 0f);
        }

        [Test]
        public void BouncesKeepTheSpeed()
        {
            var g = Empty();
            g.Launch();
            g.Balls[0].Velocity = new Vector2(1f, 1f).normalized * g.Speed;
            for (int i = 0; i < 120 * 10 && g.Balls.Count > 0; i++)
            {
                g.BatX = Mathf.Clamp(WallGame.LandingX(g.Balls[0].Position, g.Balls[0].Velocity), -6f, 6f);
                g.Step(0f, false, Dt);
                Assert.AreEqual(g.Speed, g.Balls[0].Velocity.magnitude, 1e-3f);
                Assert.LessOrEqual(Mathf.Abs(g.Balls[0].Position.x), WallGame.HalfWidth);
            }
            Assert.AreEqual(1, g.Balls.Count, "the bat never missed");
        }

        [Test]
        public void TheLandingPredictionFoldsAtTheWalls()
        {
            float y = WallGame.BatY + WallGame.BatHeight / 2f + WallGame.BallRadius;
            Assert.AreEqual(2f, WallGame.LandingX(new Vector2(2f, 10f), Vector2.down), 1e-4f);
            // 45° down to the right from x = 5: hits the right wall and comes back
            float w = WallGame.HalfWidth - WallGame.BallRadius;
            float straight = 5f + (10f - y);
            Assert.AreEqual(2f * w - straight, WallGame.LandingX(new Vector2(5f, 10f), new Vector2(1f, -1f)), 1e-3f);
        }

        [Test]
        public void ToughBricksTakeMoreHitsAndSteelNone()
        {
            var g = new WallGame(1);
            g.Bricks.Clear();
            var tough = new Brick { X = 5, Y = 0, Health = 3, Rect = new Rect(-0.5f, 10f, 1f, 0.5f) };
            var steel = new Brick { X = 6, Y = 0, Steel = true, Health = 1, Rect = new Rect(-0.5f, 14f, 1f, 0.5f) };
            g.Bricks.Add(tough);
            g.Bricks.Add(steel);
            g.Launch();
            int hits = 0;
            for (int k = 0; k < 3; k++)
            {
                g.Balls[0].Position = new Vector2(0f, 9f);
                g.Balls[0].Velocity = Vector2.up * g.Speed;
                for (int i = 0; i < 60 && g.Balls[0].Velocity.y > 0f; i++) g.Step(0f, false, Dt);
                hits++;
            }
            Assert.IsFalse(g.Bricks.Contains(tough));
            Assert.AreEqual(3, hits);
            g.Balls[0].Position = new Vector2(0f, 12f);
            g.Balls[0].Velocity = Vector2.up * g.Speed;
            for (int i = 0; i < 60 && g.Balls[0].Velocity.y > 0f; i++) g.Step(0f, false, Dt);
            Assert.IsTrue(g.Bricks.Contains(steel));
            Assert.Less(g.Balls[0].Velocity.y, 0f, "it bounced off the steel");
        }

        [Test]
        public void TheBallNeverPassesThroughABrick()
        {
            var g = new WallGame(1);
            g.Speed = WallGame.MaxSpeed;
            g.Launch();
            int bricks = g.Bricks.Count;
            g.Balls[0].Position = new Vector2(0.37f, 5f);
            g.Balls[0].Velocity = Vector2.up * g.Speed;
            for (int i = 0; i < 120 && g.Balls[0].Velocity.y > 0f; i++) g.Step(0f, false, Dt);
            Assert.AreEqual(bricks - 1, g.Bricks.Count, "the first brick in the way broke, none above it");
        }

        [Test]
        public void MissingTheBallCostsALifeAndServesAgain()
        {
            var g = Empty();
            g.Launch();
            g.BatX = -5f;
            g.Balls[0].Position = new Vector2(5f, 3f);
            g.Balls[0].Velocity = Vector2.down * g.Speed;
            for (int i = 0; i < 120 && g.State == WallState.Playing; i++) g.Step(0f, false, Dt);
            Assert.AreEqual(WallGame.StartLives - 1, g.Lives);
            Assert.AreEqual(WallState.Serving, g.State);
        }

        [Test]
        public void PowerUps()
        {
            var g = Empty();
            g.Launch();
            g.Balls[0].Position = new Vector2(0f, 8f);
            g.Apply(Power.Multi);
            Assert.AreEqual(3, g.Balls.Count);
            g.Apply(Power.Wide);
            for (int i = 0; i < 120; i++) g.Step(0f, false, Dt);
            Assert.AreEqual(WallGame.WideBat, g.BatWidth, 1e-3f);
            g.Apply(Power.Slow);
            g.Step(0f, false, Dt);
            Assert.AreEqual(g.Speed * 0.65f, g.Balls[0].Velocity.magnitude, 1e-3f);
        }

        [Test]
        public void TheBotClearsTheFirstTwoWalls([Values(1, 2)] int seed)
        {
            for (int level = 0; level < 2; level++)
            {
                var g = new WallGame(seed, level);
                for (int i = 0; i < 120 * 600 && g.State != WallState.Cleared && g.State != WallState.Lost; i++)
                {
                    var (move, launch) = WallBot.Steer(g);
                    g.Step(move, launch, Dt);
                }
                Assert.AreEqual(WallState.Cleared, g.State, $"wall {level + 1}: {g.Breakable} bricks left, {g.Lives} lives");
            }
        }
    }
}
