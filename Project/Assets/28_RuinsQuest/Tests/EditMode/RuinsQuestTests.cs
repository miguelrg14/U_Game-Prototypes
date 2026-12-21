// Miguel Rodríguez Gallego
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Prototypes.Shared;

namespace Prototypes.RuinsQuest.Tests
{
    public class RuinsQuestTests
    {
        /// <summary> Rooms that can be reached opening gates only with keys already reached </summary>
        static HashSet<Room> Reach(Ruins r, int without = -1)
        {
            var seen = new HashSet<Room> { r.Start };
            bool more = true;
            while (more)
            {
                more = false;
                foreach (var d in r.Doors)
                {
                    if (seen.Contains(d.A) == seen.Contains(d.B)) continue;
                    if (d.Lock >= 0 && (d.Lock == without || !seen.Contains(r.KeyRooms[d.Lock]))) continue;
                    seen.Add(d.A);
                    seen.Add(d.B);
                    more = true;
                }
            }
            return seen;
        }

        [Test]
        public void EveryRuinCanBeFinishedAndNeedsEveryKey()
        {
            for (int seed = 0; seed < 300; seed++)
            {
                var r = new Ruins(seed);
                Assert.AreEqual(16, Reach(r).Count, $"seed {seed}");
                for (int k = 0; k < Ruins.Keys; k++) Assert.IsFalse(Reach(r, k).Contains(r.Relic), $"seed {seed} skips key {k}");
                Assert.AreEqual(3, r.KeyRooms.Select(x => x.Kind).Distinct().Count());
            }
        }

        [Test]
        public void TheCratePuzzleTakesThoughtAndItsAnswerWorks()
        {
            float pushes = 0f;
            for (int seed = 0; seed < 40; seed++)
            {
                var r = new Ruins(seed);
                var room = r.Rooms.First(x => x.Kind == RoomKind.Crate);
                var plan = r.Pushes(room, room.Middle);
                Assert.GreaterOrEqual(plan.Count, 5);
                var at = room.Crate;
                foreach (var p in plan)
                {
                    at += p;
                    Assert.AreEqual(0f, r.Built[at.x, at.y], "pushed through a block");
                }
                Assert.AreEqual(room.Plate, at);
                pushes += plan.Count;
            }
            TestContext.WriteLine($"{pushes / 40f:0.0} pushes on average");
        }

        [Test]
        public void TheExplorerFinishesEveryRuin()
        {
            float time = 0f;
            int deaths = 0;
            for (int seed = 1; seed <= 12; seed++)
            {
                var q = new Quest(seed);
                var bot = new Explorer(q);
                while (!q.Won && q.Time < 900f) q.Step(bot.Think());
                TestContext.WriteLine($"seed {seed}: {(q.Won ? "won" : "LOST " + bot.Doing + " at " + q.Hero.Position + " key rooms " + string.Join(",", q.Ruins.KeyRooms.Select(x => x.Kind)))} in {q.Time:0} s, {q.Deaths} deaths, {q.Slain} slain, {q.PushCount} pushes");
                time += q.Time;
                deaths += q.Deaths;
                Assert.IsTrue(q.Won, $"seed {seed}: {bot.Doing}");
            }
            TestContext.WriteLine($"mean {time / 12f:0} s, {deaths} deaths");
        }

        static Quest Alone(int seed = 1)
        {
            var q = new Quest(seed);
            q.Guards.Clear();
            return q;
        }

        static void Run(Quest q, float seconds, Command c)
        {
            for (float t = 0f; t < seconds; t += Quest.Dt) q.Step(c);
        }

        [Test]
        public void LedgesInReachAreClimbedAndWallsAreNot()
        {
            var q = Alone();
            var h = q.Hero;
            var c = Columns.CellOf(h.Position);
            foreach (float up in new[] { 0.3f, 1f, 2.1f, 2.4f })
            {
                h.Position = q.Ruins.World.Top(c);
                q.Ruins.World[c.x + 2, c.y] = up;
                Run(q, 0.6f, new Command { Move = Vector3.right });
                q.Step(new Command { Move = Vector3.right, Jump = true });
                Run(q, 0.7f, new Command());
                if (up < Hero.Reach) Assert.AreEqual(up, h.Position.y, 0.4f, $"{up} m");
                else Assert.Less(h.Position.y, 0.5f, $"{up} m is out of reach");
                q.Ruins.World[c.x + 2, c.y] = 0f;
                Run(q, 0.5f, new Command());
            }
            // The outer wall is broken in places, but never a way out
            Assert.IsTrue(q.Ruins.Wall[0, 5]);
        }

        [Test]
        public void ARollGoesThroughABlowThatWouldHurt()
        {
            foreach (bool roll in new[] { false, true })
            {
                var q = Alone();
                var g = new Guard { Room = q.Room, Health = 4, Position = q.Hero.Position + Vector3.forward * 1.2f };
                q.Guards.Add(g);
                g.Go(GuardState.WindUp);
                bool rolled = false;
                for (int i = 0; i < 45; i++)
                {
                    bool now = roll && !rolled && g.WindUp - g.Clock < 0.1f;
                    rolled |= now;
                    q.Step(new Command { Roll = now });
                }
                Assert.AreEqual(roll ? Hero.MaxHealth : Hero.MaxHealth - 1, q.Hero.Health);
            }
        }

        [Test]
        public void OnlyOneGuardStrikesAtATime()
        {
            var q = Alone(2);
            for (int i = 0; i < 4; i++) q.Guards.Add(new Guard { Room = q.Room, Health = 99, Position = q.Hero.Position + Quaternion.Euler(0f, i * 90f, 0f) * Vector3.forward * 2.5f, Around = i % 2 * 2 - 1 });
            int blows = 0;
            for (int i = 0; i < 1200; i++)
            {
                q.Step(new Command());
                q.Hero.Health = Hero.MaxHealth;
                Assert.LessOrEqual(q.Guards.Count(g => g.State == GuardState.WindUp || g.State == GuardState.Strike), 1);
                blows += q.News.Count(n => n == "ouch");
            }
            Assert.Greater(blows, 6, "but they do take turns");
        }

        [Test]
        public void TheCameraIsNeverInsideAStone()
        {
            var q = new Quest(5);
            var bot = new Explorer(q);
            var cam = new ChaseCamera();
            var r = new System.Random(1);
            float shortest = 99f, sum = 0f;
            int n = 0;
            var look = Vector2.zero;
            for (int i = 0; i < 6000 && !q.Won; i++)
            {
                q.Step(bot.Think());
                if (i % 60 == 0) look = new Vector2((float)r.NextDouble() * 6f - 3f, (float)r.NextDouble() * 1.6f - 0.8f);
                cam.Step(q.Ruins.World, q.Hero.Position, null, look, Quest.Dt);
                Assert.Less(q.Ruins.World.At(cam.Position), cam.Position.y, $"step {i}");
                shortest = Mathf.Min(shortest, cam.Arm);
                sum += cam.Arm;
                n++;
            }
            TestContext.WriteLine($"arm {sum / n:0.0} m on average, {shortest:0.0} at the shortest");
        }

        [Test]
        public void AnUnsolvedCrateGoesHomeWhenTheRoomIsLeft()
        {
            var q = Alone(3);
            var room = q.Ruins.Rooms.First(x => x.Kind == RoomKind.Crate);
            var home = room.Crate;
            q.Hero.Position = q.Ruins.World.Top(room.Middle);
            q.Step(default);
            q.Ruins.World[room.Crate] = 0f;
            room.Crate = room.Middle + Vector2Int.right * 2;
            q.Ruins.World[room.Crate] = Ruins.CrateHeight;
            q.Hero.Position = q.Ruins.World.Top(q.Ruins.Start.Middle);
            q.Step(default);
            Assert.AreEqual(home, room.Crate);
            Assert.AreEqual(Ruins.CrateHeight, q.Ruins.World[home]);
        }
    }
}
