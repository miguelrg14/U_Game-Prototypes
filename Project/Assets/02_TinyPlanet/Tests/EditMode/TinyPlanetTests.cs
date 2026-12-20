// Miguel Rodríguez Gallego
using NUnit.Framework;
using UnityEngine;

namespace Prototypes.TinyPlanet.Tests
{
    public class TinyPlanetTests
    {
        const float Dt = 1f / 120f;

        [Test]
        public void WalkingStraightGoesRoundAGreatCircleAndComesBack()
        {
            var walker = new SphereWalker(6f, new Vector3(0.3f, 1f, -0.2f), new Vector3(1f, 0f, 0.4f));
            Vector3 start = walker.Position, heading = walker.Heading;
            Vector3 normal = Vector3.Cross(start, heading).normalized; // the great circle's plane
            float lap = 2f * Mathf.PI * 6f / walker.WalkSpeed;
            int steps = Mathf.RoundToInt(lap / Dt);
            float worstOffPlane = 0f;
            for (int i = 0; i < steps; i++)
            {
                walker.Step(1f, 0f, false, lap / steps);
                Assert.AreEqual(6f, walker.Position.magnitude, 1e-3f, "stays on the surface");
                Assert.AreEqual(0f, Vector3.Dot(walker.Heading, walker.Up), 1e-3f, "heading stays tangent");
                worstOffPlane = Mathf.Max(worstOffPlane, Mathf.Abs(Vector3.Dot(walker.Position, normal)));
            }
            Assert.Less(Vector3.Distance(start, walker.Position), 0.01f, "back where it started");
            Assert.Greater(Vector3.Dot(heading, walker.Heading), 0.9999f, "facing the same way");
            Assert.Less(worstOffPlane, 0.01f, "never left the great circle");
        }

        [Test]
        public void AJumpRisesAsHighAsEnergyAllowsUnderInverseSquareGravity()
        {
            var walker = new SphereWalker(6f, Vector3.up, Vector3.forward);
            float peak = 0f, airtime = 0f;
            walker.Step(0f, 0f, true, Dt);
            while (!walker.Grounded && airtime < 10f)
            {
                walker.Step(0f, 0f, false, Dt);
                airtime += Dt;
                peak = Mathf.Max(peak, walker.Altitude);
            }
            Assert.IsTrue(walker.Grounded);
            // v²/2 = g R² (1/R − 1/(R + h))  →  h = R / (1 − v²/(2 g R)) − R
            float v = walker.JumpSpeed, g = walker.Gravity, R = 6f;
            float expected = R / (1f - v * v / (2f * g * R)) - R;
            Assert.AreEqual(expected, peak, expected * 0.02f);
            Assert.Greater(peak, v * v / (2f * g), "higher than with constant gravity");
            Assert.AreEqual(Vector3.up * 6f, walker.Position, "lands on the same spot when jumping straight up");
        }

        [Test]
        public void CometsLandOnTheirMarkAndOnlyHitAPlayerOnTheGroundNearIt()
        {
            void Drop(PlanetGame game, Vector3 target, bool jumpAtTheEnd, out bool hit, out Vector3 at)
            {
                game.AutoComets = false;
                bool wasHit = false;
                Vector3 where = Vector3.zero;
                game.Impact += (p, h) =>
                {
                    where = p;
                    wasHit = h;
                };
                game.LaunchComet(target);
                var comet = game.Comets[game.Comets.Count - 1];
                while (game.Comets.Contains(comet))
                {
                    bool jump = jumpAtTheEnd && comet.WarningTime < 0.3f && game.Player.Grounded;
                    game.Step(0f, 0f, 0f, jump, Dt);
                }
                hit = wasHit;
                at = where;
            }

            var close = new PlanetGame(1);
            Drop(close, close.Player.Position + close.Player.Heading * 0.8f, false, out bool hitClose, out var at);
            Assert.IsTrue(hitClose);
            Assert.AreEqual(2, close.Lives);
            Assert.AreEqual(6f, at.magnitude, 1e-3f);

            var far = new PlanetGame(1);
            Drop(far, -far.Player.Position, false, out bool hitFar, out _);
            Assert.IsFalse(hitFar, "the far side of the planet is safe");

            var jumper = new PlanetGame(1);
            Drop(jumper, jumper.Player.Position, true, out bool hitJumper, out _);
            Assert.IsFalse(hitJumper, "a jump at the last moment clears the blast");
            Assert.AreEqual(PlanetGame.StartLives, jumper.Lives);
        }

        [Test]
        public void WalkingOntoACrystalScoresAndANewOneAppearsAway()
        {
            var game = new PlanetGame(3);
            var crystal = game.Crystals[0];
            // Face the crystal and walk to it
            for (int i = 0; i < 2000 && game.Score == 0; i++)
            {
                Vector3 to = Vector3.ProjectOnPlane(crystal - game.Player.Position, game.Player.Up);
                float angle = Vector3.SignedAngle(game.Player.Heading, to, game.Player.Up);
                game.Player.Turn(angle);
                game.Player.Step(1f, 0f, false, Dt);
                game.Step(0f, 0f, 0f, false, 0f);
            }
            Assert.AreEqual(1, game.Score);
            Assert.AreNotEqual(crystal, game.Crystals[0]);
            Assert.GreaterOrEqual(PlanetGame.ArcDistance(game.Crystals[0], game.Player.Position), 3f);
        }

        [Test]
        public void RandomDirectionsCoverTheSphereEvenly()
        {
            var game = new PlanetGame(5);
            Vector3 sum = Vector3.zero;
            int north = 0;
            const int n = 20000;
            for (int i = 0; i < n; i++)
            {
                var d = game.RandomDirection();
                sum += d;
                if (d.y > 0.5f) north++; // a cap above 30° latitude holds a quarter of the sphere's area
            }
            Assert.Less((sum / n).magnitude, 0.02f);
            Assert.AreEqual(0.25f, north / (float)n, 0.015f);
        }

        [Test]
        public void TheBotScoresAndOutlivesAPlayerWhoStandsStill()
        {
            float botTime = 0f, idleTime = 0f;
            int botScore = 0;
            for (int seed = 1; seed <= 6; seed++)
            {
                var bot = new PlanetGame(seed);
                while (bot.State == PlanetState.Playing && bot.Time < 300f)
                {
                    var (forward, turn, jump) = PlanetBot.Steer(bot);
                    bot.Step(forward, 0f, turn, jump, 1f / 60f);
                }
                botTime += bot.Time / 6f;
                botScore += bot.Score;
                var idle = new PlanetGame(seed);
                while (idle.State == PlanetState.Playing && idle.Time < 300f) idle.Step(0f, 0f, 0f, false, 1f / 60f);
                idleTime += idle.Time / 6f;
            }
            Debug.Log($"Bot lasts {botTime:0.0} s on average and takes {botScore / 6f:0.0} crystals; standing still lasts {idleTime:0.0} s");
            Assert.Greater(botTime, idleTime * 2f);
            Assert.Greater(botScore / 6f, 10f);
        }
    }
}
