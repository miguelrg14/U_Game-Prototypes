// Miguel Rodríguez Gallego
using NUnit.Framework;
using UnityEngine;

namespace Prototypes.Paperplanes.Tests
{
    public class PaperplanesTests
    {
        const float Dt = 1f / 120f;

        static void Run(PaperGame g, float seconds, bool fire = false)
        {
            for (int i = 0; i < seconds / Dt; i++) g.Step(Vector2.zero, fire, Dt);
        }

        [Test]
        public void TheSpawnerSendsTheWholeWaveAndWaitsForItToClear()
        {
            var g = new PaperGame(1);
            g.Invulnerability = 1000f;
            int most = 0;
            while (g.Spawner != SpawnerState.Waiting)
            {
                g.Step(Vector2.zero, false, Dt);
                most = Mathf.Max(most, g.Enemies.Count);
            }
            Assert.AreEqual(PaperGame.Waves[0].Count, g.Enemies.Count);
            Assert.AreEqual(PaperGame.Waves[0].Count, most);
            // Nobody shoots them: the next wave starts only once they have all flown off the bottom
            while (g.Enemies.Count > 0)
            {
                Assert.AreEqual(0, g.WaveIndex);
                g.Step(Vector2.zero, false, Dt);
            }
            g.Step(Vector2.zero, false, Dt);
            Assert.AreEqual(1, g.WaveIndex);
            Assert.AreEqual(SpawnerState.Counting, g.Spawner);
            // Flying into the player also takes a plane out of the wave
            Assert.AreEqual(PaperGame.Waves[0].Count, g.Escaped + g.Kills);
        }

        [Test]
        public void AShotDownsAGliderAndScores()
        {
            var g = new PaperGame(2);
            g.Enemies.Add(new Enemy { Kind = EnemyKind.Glider, SpawnX = g.Player.x, Position = new Vector2(g.Player.x, 4f), Age = 1.75f, Health = 1, NextShot = 99f });
            g.SpawnerTimer = 99f;
            for (int i = 0; i < 60 && g.Kills == 0; i++) g.Step(Vector2.zero, true, Dt);
            Assert.AreEqual(1, g.Kills);
            Assert.AreEqual(100, g.Score);
            Assert.AreEqual(0, g.Enemies.Count);
        }

        [Test]
        public void BombersTakeSixHits()
        {
            var g = new PaperGame(3);
            var bomber = new Enemy { Kind = EnemyKind.Bomber, SpawnX = 0f, Age = 3f, Position = PaperGame.Path(EnemyKind.Bomber, 0f, 3f), Health = 6, NextShot = 99f };
            g.Enemies.Add(bomber);
            for (int i = 0; i < 5; i++)
            {
                g.Shots.Add(new Shot { Position = bomber.Position, FromPlayer = true });
                g.Step(Vector2.zero, false, 0f);
            }
            Assert.AreEqual(1, bomber.Health);
            Assert.AreEqual(0, g.Kills);
            g.Shots.Add(new Shot { Position = bomber.Position, FromPlayer = true });
            g.Step(Vector2.zero, false, 0f);
            Assert.AreEqual(1, g.Kills);
        }

        [Test]
        public void AHitCostsALifeAndGivesAMomentOfInvulnerability()
        {
            var g = new PaperGame(4);
            g.Shots.Add(new Shot { Position = g.Player });
            g.Step(Vector2.zero, false, Dt);
            Assert.AreEqual(PaperGame.StartLives - 1, g.Lives);
            g.Shots.Add(new Shot { Position = g.Player });
            g.Step(Vector2.zero, false, Dt);
            Assert.AreEqual(PaperGame.StartLives - 1, g.Lives, "the second hit lands while invulnerable");
            Run(g, PaperGame.InvulnerableSeconds);
            g.Shots.Add(new Shot { Position = g.Player });
            g.Step(Vector2.zero, false, Dt);
            Assert.AreEqual(PaperGame.StartLives - 2, g.Lives);
        }

        [Test]
        public void ThreeHitsEndTheGame()
        {
            var g = new PaperGame(5);
            for (int i = 0; i < 3; i++)
            {
                g.HitPlayer();
                g.Invulnerability = 0f;
            }
            Assert.AreEqual(SkyState.Lost, g.State);
            g.Step(Vector2.right, true, Dt);
            Assert.AreEqual(0, g.Shots.Count, "nothing moves after the game is over");
        }

        [Test]
        public void EnemiesFireAtRandomIntervalsWithinTheirRange()
        {
            var g = new PaperGame(6);
            g.SpawnerTimer = 1e6f;
            var e = new Enemy { Kind = EnemyKind.Glider, SpawnX = 5f, Position = new Vector2(5f, 9f), Health = 1, NextShot = 0.01f };
            g.Enemies.Add(e);
            g.Invulnerability = 1e6f;
            float last = -1f;
            int shots = 0;
            for (int i = 0; i < 120 * 4; i++)
            {
                int before = g.Shots.Count;
                g.Step(Vector2.zero, false, Dt);
                e.Age = 0.5f; // keep it near the top of the screen
                if (g.Shots.Count > before)
                {
                    if (last >= 0f)
                    {
                        float gap = g.Time - last;
                        Assert.GreaterOrEqual(gap, PaperGame.MinShotWait - Dt);
                        Assert.LessOrEqual(gap, PaperGame.MaxShotWait + Dt);
                    }
                    last = g.Time;
                    shots++;
                }
            }
            Assert.GreaterOrEqual(shots, 2);
        }

        [Test]
        public void TheSameSeedPlaysTheSameGame()
        {
            var a = new PaperGame(7);
            var b = new PaperGame(7);
            for (int i = 0; i < 120 * 20; i++)
            {
                a.Step(PaperBot.Steer(a), true, Dt);
                b.Step(PaperBot.Steer(b), true, Dt);
            }
            Assert.AreEqual(a.Score, b.Score);
            Assert.AreEqual(a.Player, b.Player);
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void TheBotGetsThroughTheWaves(int seed)
        {
            var g = new PaperGame(seed);
            for (int i = 0; i < 120 * 240 && g.State == SkyState.Playing; i++) g.Step(PaperBot.Steer(g), true, Dt);
            Assert.AreEqual(SkyState.Won, g.State, $"lost on wave {g.WaveIndex + 1} with {g.Kills} kills");
        }
    }
}
