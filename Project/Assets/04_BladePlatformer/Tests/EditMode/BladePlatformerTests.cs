// Miguel Rodríguez Gallego
using NUnit.Framework;
using UnityEngine;

namespace Prototypes.BladePlatformer.Tests
{
    public class BladePlatformerTests
    {
        const float Dt = 1f / 120f;

        static readonly string Flat = string.Join("\n",
            "..............................",
            "..............................",
            "..............................",
            "..............................",
            "..............................",
            ".P............................",
            "##############################");

        static void Settle(TileMap map, Player p)
        {
            for (int i = 0; i < 30; i++) p.Step(map, new PlayerInput(), Dt);
        }

        [Test]
        public void AFullJumpReachesItsHeightAndATapIsLower()
        {
            var map = new TileMap(Flat);
            var p = new Player(map.PlayerStart);
            Settle(map, p);
            Assert.IsTrue(p.Grounded);
            float ground = p.Position.y, peak = ground;
            p.Step(map, new PlayerInput { Jump = true, JumpHeld = true }, Dt);
            for (int i = 0; i < 240 && !(p.Grounded && i > 5); i++)
            {
                p.Step(map, new PlayerInput { JumpHeld = true }, Dt);
                peak = Mathf.Max(peak, p.Position.y);
            }
            Assert.AreEqual(Player.JumpHeight, peak - ground, Player.JumpHeight * 0.02f);
            Assert.AreEqual(ground, p.Position.y, 1e-4f, "lands back on the floor");

            p.Step(map, new PlayerInput { Jump = true, JumpHeld = true }, Dt);
            float tap = ground;
            for (int i = 0; i < 240 && !(p.Grounded && i > 5); i++)
            {
                p.Step(map, new PlayerInput { JumpHeld = i < 6 }, Dt);
                tap = Mathf.Max(tap, p.Position.y);
            }
            // Held for 7 steps, then rising under the stronger cut gravity
            float t = 7 * Dt, v0 = Player.JumpSpeed, g = Player.Gravity, v1 = v0 - g * t;
            float expected = v0 * t - g * t * t / 2f + v1 * v1 / (2f * g * Player.JumpCutGravity);
            Assert.AreEqual(expected, tap - ground, expected * 0.03f);
            Assert.Less(tap - ground, Player.JumpHeight * 0.6f, "letting go early cuts the jump");
        }

        [Test]
        public void CoyoteTimeAllowsALateJumpButNotAVeryLateOne()
        {
            var ledge = string.Join("\n", "..........", "..........", "..........", ".P........", "###.......", "###.......", "###.......");
            float JumpAfter(float delay)
            {
                var map = new TileMap(ledge);
                var p = new Player(map.PlayerStart);
                Settle(map, p);
                // Walk off the edge, wait, then press jump
                while (p.Grounded) p.Step(map, new PlayerInput { Move = 1f }, Dt);
                for (float t = 0f; t < delay; t += Dt) p.Step(map, new PlayerInput { Move = 1f }, Dt);
                p.Step(map, new PlayerInput { Jump = true, JumpHeld = true, Move = 1f }, Dt);
                return p.Velocity.y;
            }
            Assert.Greater(JumpAfter(0.06f), 10f, "within coyote time");
            Assert.Less(JumpAfter(0.2f), 0f, "too late: still falling");
        }

        [Test]
        public void ADashCoversItsDistanceFlatThroughTheAir()
        {
            var map = new TileMap(Flat);
            var p = new Player(map.PlayerStart);
            Settle(map, p);
            // Jump, then dash at the top
            p.Step(map, new PlayerInput { Jump = true, JumpHeld = true }, Dt);
            while (p.Velocity.y > 0f) p.Step(map, new PlayerInput { JumpHeld = true }, Dt);
            float x0 = p.Position.x, y0 = p.Position.y;
            p.Step(map, new PlayerInput { Dash = true, Move = 1f }, Dt);
            while (p.DashLeft > 0f) p.Step(map, new PlayerInput(), Dt);
            Assert.AreEqual(Player.DashSpeed * Player.DashTime, p.Position.x - x0, 0.01f);
            Assert.AreEqual(y0, p.Position.y, 1e-4f, "no gravity during the dash");
            p.Step(map, new PlayerInput { Dash = true }, Dt);
            Assert.LessOrEqual(p.DashLeft, 0f, "one air dash until landing");
        }

        [Test]
        public void TheBodyNeverEndsUpInsideAWall()
        {
            var level = new Level(Level.BuildCourse());
            var random = new System.Random(3);
            var input = new PlayerInput();
            for (int i = 0; i < 120 * 40; i++)
            {
                if (i % 12 == 0)
                    input = new PlayerInput
                    {
                        Move = random.Next(3) - 1, Jump = random.NextDouble() < 0.3, JumpHeld = random.NextDouble() < 0.7,
                        Dash = random.NextDouble() < 0.1, Attack = random.NextDouble() < 0.2,
                    };
                else input.Jump = input.Dash = input.Attack = false;
                level.Player.Step(level.Map, input, Dt);
                Assert.IsFalse(level.Map.Overlaps(level.Player.Box, level.Map.Solid), $"step {i} at {level.Player.Position}");
                if (level.Player.Position.y < -3f) level.Player.Position = level.Map.PlayerStart;
            }
        }

        [Test]
        public void TheSwordHitsOnlyInFrontDuringItsActiveFramesAndOncePerSwing()
        {
            var level = new Level(Flat);
            var p = level.Player;
            for (int i = 0; i < 30; i++) level.Step(new PlayerInput(), Dt);
            var front = new Enemy(EnemyKind.Walker, p.Position + new Vector2(1.1f, 0f));
            var behind = new Enemy(EnemyKind.Walker, p.Position + new Vector2(-1.4f, 0f));
            level.Enemies.Add(front);
            level.Enemies.Add(behind);
            p.Invulnerable = 100f; // only the sword matters here
            int hits = 0;
            level.EnemyHit += _ => hits++;
            level.Step(new PlayerInput { Attack = true }, Dt);
            Assert.AreEqual(AttackPhase.Startup, p.Attack);
            Assert.AreEqual(2, front.Health, "nothing during the wind-up");
            float swing = Player.AttackStartup + Player.AttackActive + Player.AttackRecovery;
            for (float t = 0f; t < swing; t += Dt)
            {
                front.Position.x = p.Position.x + 1.1f; // hold it in place
                behind.Position.x = p.Position.x - 1.4f;
                level.Step(new PlayerInput(), Dt);
            }
            Assert.AreEqual(1, hits, "one swing, one hit");
            Assert.AreEqual(1, front.Health);
            Assert.AreEqual(2, behind.Health, "the one behind is safe");
        }

        [Test]
        public void TouchingAnEnemyHurtsOnceThenTheresAMomentOfSafety()
        {
            var level = new Level(Flat);
            for (int i = 0; i < 30; i++) level.Step(new PlayerInput(), Dt);
            level.Enemies.Add(new Enemy(EnemyKind.Walker, level.Player.Position));
            for (int i = 0; i < 60; i++) level.Step(new PlayerInput(), Dt);
            Assert.AreEqual(Player.MaxHealth - 1, level.Player.Health);
            Assert.Greater(level.Player.Invulnerable, 0f);
        }

        [Test]
        public void WalkersPatrolWithoutFallingOffTheirPlatform()
        {
            var shelf = string.Join("\n", "..............", "..............", "....w.........", "...#######....", "..............", "..............", "##############");
            var map = new TileMap(shelf);
            var walker = new Enemy(EnemyKind.Walker, map.Spawns[0].at);
            var far = new Player(new Vector2(13f, 1f));
            float minX = 99f, maxX = -99f;
            for (int i = 0; i < 120 * 30; i++)
            {
                walker.Step(map, far, Dt);
                minX = Mathf.Min(minX, walker.Position.x);
                maxX = Mathf.Max(maxX, walker.Position.x);
            }
            Assert.AreEqual(4f, walker.Position.y, 1e-3f, "still on the shelf");
            Assert.Less(minX, 4f);
            Assert.Greater(maxX, 9f, "walks the whole shelf");
        }

        [Test]
        public void TheBotFinishesTheCourse()
        {
            var level = new Level(Level.BuildCourse());
            while (level.State == RunState.Playing && level.Time < 60f) level.Step(CourseBot.Steer(level), Dt);
            Debug.Log($"Course: {level.State} in {level.Time:0.0} s, {level.Kills} kills, {level.Player.Health} health left");
            Assert.AreEqual(RunState.Won, level.State, $"stopped at {level.Player.Position}");
        }
    }
}
