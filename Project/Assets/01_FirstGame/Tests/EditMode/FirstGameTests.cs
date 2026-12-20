// Miguel Rodríguez Gallego
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Prototypes.FirstGame.Tests
{
    public class FirstGameTests
    {
        const float Dt = 1f / 120f;

        static float PlayBot(int seed, out int score)
        {
            var game = new DodgeGame(new MemoryScoreStore(), seed);
            game.Start();
            while (game.State == GameState.Playing && game.Time < 600f) game.Step(DodgeBot.Steer(game), Dt);
            score = game.Score;
            return game.Time;
        }

        static float StandStill(int seed)
        {
            var game = new DodgeGame(new MemoryScoreStore(), seed);
            game.Start();
            while (game.State == GameState.Playing && game.Time < 600f) game.Step(0f, Dt);
            return game.Time;
        }

        [Test]
        public void TheSameSeedAndInputsReplayTheSameGame()
        {
            float a = PlayBot(5, out int scoreA), b = PlayBot(5, out int scoreB);
            Assert.AreEqual(a, b);
            Assert.AreEqual(scoreA, scoreB);
            Assert.AreNotEqual(a, PlayBot(6, out _), "another seed, another game");
        }

        [Test]
        public void DifficultyRampsSmoothlyToItsLimits()
        {
            var game = new DodgeGame(new MemoryScoreStore());
            game.Start();
            Assert.AreEqual(DodgeGame.StartInterval, game.SpawnInterval, 1e-5f);
            Assert.AreEqual(DodgeGame.StartFallSpeed, game.FallSpeed, 1e-5f);
            float lastInterval = game.SpawnInterval, lastSpeed = game.FallSpeed;
            // Keep the player alive by clearing blocks, to read the ramp over three minutes
            for (int i = 0; i < 180 * 120; i++)
            {
                game.Blocks.Clear();
                game.Step(0f, Dt);
                Assert.LessOrEqual(game.SpawnInterval, lastInterval + 1e-6f);
                Assert.GreaterOrEqual(game.FallSpeed, lastSpeed - 1e-6f);
                lastInterval = game.SpawnInterval;
                lastSpeed = game.FallSpeed;
            }
            Assert.AreEqual(DodgeGame.MinInterval, game.SpawnInterval, 0.01f);
            Assert.AreEqual(DodgeGame.MaxFallSpeed, game.FallSpeed, 0.05f);
        }

        [Test]
        public void BlocksHitDodgeAndNearlyMissThePlayer()
        {
            var game = new DodgeGame(new MemoryScoreStore());
            game.Start();
            // One block straight above, one passing a hair to the side, one far away
            game.Blocks.Add(new Block { Position = new Vector2(3f, 3f), Size = Vector2.one, Speed = 5f });
            game.Blocks.Add(new Block { Position = new Vector2(-6f, 3f), Size = Vector2.one, Speed = 5f });
            game.PlayerX = 3f + 0.5f + DodgeGame.PlayerWidth / 2f + 0.1f; // 10 cm beside the first
            for (int i = 0; i < 120 && game.State == GameState.Playing; i++)
            {
                // Hold still, ignoring anything new
                game.Blocks.RemoveAll(b => b.Position.y > 5f);
                game.PlayerVelocity = 0f;
                game.Step(0f, Dt);
            }
            Assert.AreEqual(GameState.Playing, game.State, "neither block touched the player");
            Assert.AreEqual(2, game.Dodged);
            Assert.AreEqual(1, game.NearMisses, "only the close one is a near miss");

            game.Blocks.Add(new Block { Position = new Vector2(game.PlayerX, 2f), Size = Vector2.one, Speed = 5f });
            for (int i = 0; i < 120 && game.State == GameState.Playing; i++) game.Step(0f, Dt);
            Assert.AreEqual(GameState.GameOver, game.State, "a block on the player ends the run");
        }

        [Test]
        public void TheBestScoreIsKeptAndOnlyBeaten()
        {
            var store = new MemoryScoreStore();
            var game = new DodgeGame(store, 3);
            game.Start();
            while (game.State == GameState.Playing) game.Step(DodgeBot.Steer(game), Dt);
            int first = game.Score;
            Assert.IsTrue(game.NewBest);
            Assert.AreEqual(first, store.Best);

            game.Start(3);
            while (game.State == GameState.Playing) game.Step(0f, Dt); // a worse run
            Assert.Less(game.Score, first);
            Assert.IsFalse(game.NewBest);
            Assert.AreEqual(first, store.Best, "a worse run does not lower the best");
            Assert.AreEqual(first, new DodgeGame(store).Best, "and a new game reads it back");
        }

        [Test]
        public void TheGameIsFairEarlyAndHardLate()
        {
            var bot = new List<float>();
            float idle = 0f;
            for (int seed = 1; seed <= 10; seed++)
            {
                bot.Add(PlayBot(seed, out _));
                idle += StandStill(seed) / 10f;
            }
            bot.Sort();
            float median = bot[5];
            Debug.Log($"Bot median {median:0.0} s, range {bot[0]:0.0}–{bot[9]:0.0}; standing still {idle:0.0} s");
            Assert.Less(idle, 20f, "doing nothing loses soon");
            Assert.Greater(median, 4f * idle, "but the game can be played: a simple bot lasts far longer");
            Assert.Less(bot[9], 600f, "and at full difficulty even the bot loses");
        }
    }
}
