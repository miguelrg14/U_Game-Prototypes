// Miguel Rodríguez Gallego
using NUnit.Framework;
using UnityEngine;

namespace Prototypes.HiveSiege.Tests
{
    public class HiveSiegeTests
    {
        const float Dt = 1f / 120f;

        static void Kill(SiegeGame g, int keep)
        {
            int left = g.Alive;
            for (int i = 0; i < g.Bugs.Length && left > keep; i++)
            {
                if (!g.Bugs[i].Alive) continue;
                g.Bugs[i].Alive = false;
                left--;
            }
            typeof(SiegeGame).GetProperty("Alive").SetValue(g, left);
        }

        [Test]
        public void TheMarchSpeedsUpAsTheSwarmThins()
        {
            var g = new SiegeGame(1);
            Assert.AreEqual(SiegeGame.SlowestStep, g.StepInterval, 1e-5f);
            Kill(g, 28);
            float half = g.StepInterval;
            Kill(g, 1);
            Assert.AreEqual(SiegeGame.FastestStep, g.StepInterval, 1e-5f);
            Assert.Less(g.StepInterval, half);
            Assert.Less(half, SiegeGame.SlowestStep);
        }

        [Test]
        public void TheSwarmDropsAndTurnsAtTheWall()
        {
            var g = new SiegeGame(1);
            g.Spores.Clear();
            float startY = g.Origin.y;
            int turns = 0, lastDirection = g.Direction;
            for (int i = 0; i < 120 * 30 && turns < 2; i++)
            {
                g.Step(0f, false, Dt);
                g.Spores.Clear();
                if (g.Direction != lastDirection)
                {
                    turns++;
                    lastDirection = g.Direction;
                    Assert.AreEqual(startY - turns * SiegeGame.DropY, g.Origin.y, 1e-4f);
                    // The edge stays inside the field
                    float right = g.Origin.x + (SiegeGame.Columns - 1) * SiegeGame.CellX + SiegeGame.BugHalf;
                    float left = g.Origin.x - SiegeGame.BugHalf;
                    Assert.LessOrEqual(right, SiegeGame.HalfWidth + 1e-4f);
                    Assert.GreaterOrEqual(left, -SiegeGame.HalfWidth - 1e-4f);
                }
            }
            Assert.AreEqual(2, turns);
        }

        [Test]
        public void OnlyOneShotAtATime()
        {
            var g = new SiegeGame(1);
            g.PlayerX = SiegeGame.HalfWidth - 0.6f; // nothing to hit straight up at the edge, past the walls
            Assert.IsTrue(g.Fire());
            Assert.IsFalse(g.Fire());
            for (int i = 0; i < 120 && g.Shot.HasValue; i++) g.Step(0f, false, Dt);
            Assert.IsFalse(g.Shot.HasValue, "the shot leaves the top");
            Assert.IsTrue(g.Fire());
        }

        [Test]
        public void AShotKillsTheLowestBeetleOfItsColumnAndScores()
        {
            var g = new SiegeGame(1);
            // Stand under column 2, in a gap between walls
            Vector2 target = g.BugPosition(g.Bugs[4 * SiegeGame.Columns + 2]);
            g.PlayerX = target.x;
            for (int w = 0; w < SiegeGame.Walls; w++)
            for (int x = 0; x < SiegeGame.WallCols; x++)
            for (int y = 0; y < SiegeGame.WallRows; y++)
                g.WallCells[w, x, y] = false;
            g.Fire();
            for (int i = 0; i < 120 && g.Shot.HasValue; i++)
            {
                g.Step(0f, false, Dt);
                g.Spores.Clear();
            }
            Assert.IsFalse(g.Bugs[4 * SiegeGame.Columns + 2].Alive);
            Assert.AreEqual(SiegeGame.Columns * SiegeGame.Rows - 1, g.Alive);
            Assert.AreEqual(10, g.Score);
            Assert.AreEqual(3 * SiegeGame.Columns + 2, g.LowestIn(2));
        }

        [Test]
        public void WallsCrumbleOneCellPerHit()
        {
            var g = new SiegeGame(1);
            Vector2 cell = SiegeGame.WallCellPosition(1, 1, 1);
            int before = Count(g);
            g.Spores.Add(cell + new Vector2(0f, 1f));
            for (int i = 0; i < 60 && g.Spores.Count > 0; i++) g.Step(0f, false, Dt);
            Assert.AreEqual(before - 1, Count(g));
            Assert.IsFalse(g.WallCells[1, 1, SiegeGame.WallRows - 1] && g.WallCells[1, 1, 1] && g.WallCells[1, 1, 2], "one of the cells in that column went");
        }

        static int Count(SiegeGame g)
        {
            int n = 0;
            foreach (bool b in g.WallCells) if (b) n++;
            return n;
        }

        [Test]
        public void ASporeCostsALifeAndThreeEndTheGame()
        {
            var g = new SiegeGame(1);
            for (int k = 0; k < 3; k++)
            {
                g.Respawn = 0f;
                g.SporeTimer = 99f;
                g.Spores.Clear();
                g.Spores.Add(new Vector2(g.PlayerX, SiegeGame.PlayerY + 0.5f));
                for (int i = 0; i < 30; i++) g.Step(0f, false, Dt);
            }
            Assert.AreEqual(0, g.Lives);
            Assert.AreEqual(SiegeState.Lost, g.State);
        }

        [Test]
        public void TheSwarmWinsWhenItReachesTheGround()
        {
            var g = new SiegeGame(1);
            for (int i = 0; i < 120 * 300 && g.State == SiegeState.Playing; i++)
            {
                g.Spores.Clear();
                g.Step(0f, false, Dt);
            }
            Assert.AreEqual(SiegeState.Lost, g.State);
            Assert.AreEqual(SiegeGame.StartLives, g.Lives);
        }

        [Test]
        public void TheQueenIsWorthMoreOnTheRightShot()
        {
            Assert.AreEqual(300, SiegeGame.QueenPoints(15));
            Assert.AreEqual(200, SiegeGame.QueenPoints(22));
            Assert.LessOrEqual(SiegeGame.QueenPoints(4), 150);
        }

        [Test]
        public void TheBotClearsTwoWaves([Values(1, 2, 3)] int seed)
        {
            var g = new SiegeGame(seed);
            int cleared = 0;
            for (int i = 0; i < 120 * 600 && g.State != SiegeState.Lost && cleared < 2; i++)
            {
                var (move, fire) = SiegeBot.Steer(g);
                g.Step(move, fire, Dt);
                if (g.State == SiegeState.WaveCleared)
                {
                    cleared++;
                    g.NewWave();
                }
            }
            Assert.AreEqual(2, cleared, $"lost on wave {g.Wave} with {g.Alive} beetles left, {g.Lives} lives");
        }
    }
}
