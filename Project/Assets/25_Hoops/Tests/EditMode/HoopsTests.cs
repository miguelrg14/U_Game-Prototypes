// Miguel Rodríguez Gallego
using NUnit.Framework;
using UnityEngine;

namespace Prototypes.Hoops.Tests
{
    public class HoopsTests
    {
        static Match Play(IPlayerBrain a, IPlayerBrain b, int seed, float length = 90f)
        {
            var m = new Match(seed, length);
            while (!m.Over) m.Step(a.Think(m, m.Players[0]), b.Think(m, m.Players[1]));
            return m;
        }

        /// <summary> The attacker alone at a distance, the defender out of the way </summary>
        static Match Setup(float distance, int seed = 1)
        {
            var m = new Match(seed);
            m.Give(0);
            m.Players[0].Position = new Vector2(Match.HoopX(0) - distance, 0f);
            m.Players[1].Position = new Vector2(1f, 0f);
            return m;
        }

        /// <summary> Jumps and lets go when the timing falls below a value; true if the shot counts </summary>
        static bool Shot(Match m, float timing)
        {
            var p = m.Players[0];
            m.Step(new PlayerInput { Shoot = true }, default);
            for (int i = 0; i < 60 && p.HasBall; i++) m.Step(new PlayerInput { Shoot = Match.Timing(p) > timing }, default);
            for (int i = 0; i < 180 && m.Pause <= 0f && m.Ball.Holder < 0; i++) m.Step(default, default);
            return p.Score > 0;
        }

        static int Made(float distance, float timing, int tries = 40)
        {
            int made = 0;
            for (int i = 0; i < tries; i++)
                if (Shot(Setup(distance, i + 1), timing)) made++;
            return made;
        }

        [Test]
        public void TheAimPassesThroughTheHoop()
        {
            for (float d = 1f; d < 14f; d += 0.7f)
            {
                var from = new Vector2(0f, 3.2f);
                var to = new Vector2(d, Match.HoopHeight);
                var v = Match.Aim(from, to);
                float t = d / v.x;
                float y = from.y + v.y * t - 0.5f * Match.BallGravity * t * t;
                Assert.AreEqual(to.y, y, 0.01f, $"from {d} m");
                Assert.Less(v.y - Match.BallGravity * t, 0f, "coming down");
            }
        }

        [Test]
        public void GoodTimingGoesInAndBadTimingDoesNot()
        {
            int perfect = Made(5f, 0.02f), early = Made(5f, 0.75f), late = Made(5f, -0.75f);
            TestContext.WriteLine($"perfect {perfect}, early {early}, late {late} of 40");
            Assert.GreaterOrEqual(perfect, 32);
            Assert.LessOrEqual(early, 12);
            Assert.LessOrEqual(late, 12);
        }

        [Test]
        public void FarShotsAreHarderAndCountThree()
        {
            int near = Made(4f, 0.25f), far = Made(9f, 0.25f);
            TestContext.WriteLine($"near {near}, far {far} of 40");
            Assert.Greater(near, far);
            for (int seed = 1; seed < 30; seed++)
            {
                var m = Setup(8f, seed);
                if (!Shot(m, 0.02f)) continue;
                Assert.AreEqual(3, m.Players[0].Score);
                return;
            }
            Assert.Fail("no three went in");
        }

        [Test]
        public void AHandInTheFaceSpoilsTheShot()
        {
            var m = Setup(5f);
            Assert.AreEqual(0f, m.Contest(m.Players[0]));
            m.Players[1].Position = m.Players[0].Position + new Vector2(0.8f, 0f);
            float standing = m.Contest(m.Players[0]);
            m.Players[1].Position.y = 1f;
            m.Players[1].Velocity.y = 1f;
            Assert.Greater(m.Contest(m.Players[0]), standing);
            m.Players[1].Position = m.Players[0].Position - new Vector2(1f, -1f);
            Assert.AreEqual(0f, m.Contest(m.Players[0]), "from behind");
        }

        [Test]
        public void RunningAtTheRimDunks()
        {
            var m = Setup(4f);
            var p = m.Players[0];
            for (int i = 0; i < 200 && p.Dunks == 0; i++)
                m.Step(new PlayerInput { Move = 1f, Shoot = Match.HoopX(0) - p.Position.x < 2.4f }, default);
            Assert.AreEqual(1, p.Dunks);
            Assert.AreEqual(2, p.Score);
        }

        [Test]
        public void StealsNeedTheBallAwayFromTheHandAndNoBackTurned()
        {
            bool Try(float dribble, int face)
            {
                var m = Setup(8f);
                var p = m.Players[0];
                var r = m.Players[1];
                p.Dribble = dribble;
                p.Face = face;
                r.Position = p.Position + new Vector2(0.9f, 0f);
                r.Face = -1;
                m.Step(default, new PlayerInput { Steal = true });
                return r.HasBall;
            }
            Assert.IsTrue(Try(0.45f, 1), "bouncing");
            Assert.IsFalse(Try(0.05f, 1), "in the hand");
            Assert.IsFalse(Try(0.45f, -1), "back turned");
        }

        [Test]
        public void TheShotClockTurnsTheBallOver()
        {
            var m = Setup(8f);
            for (float t = 0f; t < Match.ShotClockTime + 1.5f; t += Match.Dt) m.Step(default, default);
            Assert.AreEqual(1, m.Ball.Holder);
        }

        [Test]
        public void ALooseBallNeverGainsEnergyNorLeavesTheCage()
        {
            var random = new System.Random(4);
            for (int run = 0; run < 60; run++)
            {
                var m = Setup(8f, run + 1);
                foreach (var p in m.Players) p.Stagger = 99f; // nobody picks it up
                m.Players[0].HasBall = false;
                m.Ball.Holder = -1;
                m.Ball.Position = new Vector2(3f + 18f * (float)random.NextDouble(), 1f + 4f * (float)random.NextDouble());
                m.Ball.Velocity = new Vector2(20f * (float)random.NextDouble() - 10f, 12f * (float)random.NextDouble() - 4f);
                float Energy() => 0.5f * m.Ball.Velocity.sqrMagnitude + Match.BallGravity * m.Ball.Position.y;
                float energy = Energy();
                for (int i = 0; i < 400; i++)
                {
                    m.Step(default, default);
                    float now = Energy();
                    Assert.LessOrEqual(now, energy + 0.6f, $"run {run} step {i}");
                    energy = Mathf.Min(energy, now);
                    Assert.IsTrue(m.Ball.Position.x >= 0f && m.Ball.Position.x <= Match.Court && m.Ball.Position.y >= 0f);
                }
            }
        }

        [Test]
        public void TheBrainBeatsRandomButtons()
        {
            int margin = 0;
            for (int seed = 1; seed <= 6; seed++)
            {
                var m = Play(new Brain(seed), new RandomBrain(seed), seed);
                TestContext.WriteLine($"against random {m.Players[0].Score} to {m.Players[1].Score}");
                Assert.Greater(m.Players[0].Score, m.Players[1].Score, $"seed {seed}");
                margin += m.Players[0].Score - m.Players[1].Score;
            }
            Assert.Greater(margin, 30);
        }

        [Test]
        public void MoreSkillWinsMoreGames()
        {
            int wins = 0;
            for (int seed = 1; seed <= 20; seed++)
            {
                var m = Play(new Brain(seed, 0.95f), new Brain(seed + 50, 0.2f), seed);
                if (m.Players[0].Score > m.Players[1].Score) wins++;
            }
            TestContext.WriteLine($"skilled side won {wins} of 20");
            Assert.GreaterOrEqual(wins, 16);
        }

        [Test]
        public void EvenGamesLookLikeBasketball()
        {
            int points = 0, shots = 0, made = 0, steals = 0, blocks = 0, dunks = 0, home = 0;
            const int games = 16;
            for (int seed = 1; seed <= games; seed++)
            {
                var m = Play(new Brain(seed), new Brain(seed + 100), seed);
                foreach (var p in m.Players)
                {
                    points += p.Score;
                    shots += p.Shots;
                    made += p.Made;
                    steals += p.Steals;
                    blocks += p.Blocks;
                    dunks += p.Dunks;
                }
                if (m.Players[0].Score > m.Players[1].Score) home++;
            }
            TestContext.WriteLine($"per game: {(float)points / games:0.0} points, {(float)shots / games:0.0} shots, {100f * made / shots:0}% made, {(float)steals / games:0.0} steals, {(float)blocks / games:0.0} blocks, {(float)dunks / games:0.0} dunks; left side won {home}");
            Assert.Greater(points, games * 14);
            Assert.That(100f * made / shots, Is.InRange(30f, 80f));
            Assert.Greater(steals, games);
            Assert.Greater(blocks, games / 2);
            Assert.That(home, Is.InRange(3, games - 3));
        }

        [Test]
        public void TheSameSeedPlaysTheSameGame()
        {
            var a = Play(new Brain(3), new Brain(4), 9, 40f);
            var b = Play(new Brain(3), new Brain(4), 9, 40f);
            Assert.AreEqual(a.Players[0].Score, b.Players[0].Score);
            Assert.AreEqual(a.Ball.Position, b.Ball.Position);
        }
    }
}
