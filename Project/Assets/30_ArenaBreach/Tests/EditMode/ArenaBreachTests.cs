// Miguel Rodríguez Gallego
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Prototypes.Shared;

namespace Prototypes.ArenaBreach.Tests
{
    public class ArenaBreachTests
    {
        [Test]
        public void ArenasAreFairAndWhole()
        {
            for (int seed = 0; seed < 60; seed++)
            {
                var a = new Arena(seed);
                var d = a.Flood(new Vector2Int(2, 2));
                int low = 0;
                for (int z = 0; z < Arena.Size; z++)
                    for (int x = 0; x < Arena.Size; x++)
                    {
                        Assert.AreEqual(a.World[x, z], a.World[Arena.Size - 1 - x, Arena.Size - 1 - z], $"seed {seed} is not even");
                        if (a.World[x, z] == 0f) Assert.GreaterOrEqual(d[z * Arena.Size + x], 0, $"seed {seed}: {x},{z} is cut off");
                        if (a.World[x, z] == Arena.Low) low++;
                    }
                Assert.GreaterOrEqual(d[22 * Arena.Size + 22], 0, "the middle platform can be climbed");
                Assert.Greater(low, 15);
                foreach (var g in a.Gates) Assert.AreEqual(0f, a.World[g]);
            }
        }

        static Battle Quiet(int seed = 1) => new Battle(seed) { Break = 999f };

        [Test]
        public void TheKickIsTheSameEveryTimeAndGoesAway()
        {
            Vector2 Burst()
            {
                var b = Quiet();
                for (int i = 0; i < 90; i++) b.Step(new Orders { Fire = true, Yaw = 90f });
                return b.Recoil;
            }
            var a = Burst();
            Assert.AreEqual(a, Burst());
            Assert.Greater(a.y, 3f);
            var c = Quiet();
            for (int i = 0; i < 90; i++) c.Step(new Orders { Fire = true, Yaw = 90f });
            for (int i = 0; i < 90; i++) c.Step(new Orders { Yaw = 90f });
            Assert.AreEqual(0f, c.Recoil.magnitude, 0.01f);
        }

        [Test]
        public void ShotsHitWhatIsInFrontAndNotBehindWalls()
        {
            var b = Quiet();
            foreach (var c in new[] { 0, 1 })
            {
                b.Robots.Clear();
                var r = b.Spawn(Kind.Trooper, b.Position + Vector3.forward * 0.01f);
                // Along a cleared line
                b.Position = new Vector3(10.5f, 0f, 10.5f);
                for (int x = 10; x < 20; x++)
                    for (int z = 9; z < 12; z++) b.World[x, z] = 0f;
                r.Position = new Vector3(18.5f, 0f, 10.5f);
                if (c == 1) b.World[14, 10] = Arena.High;
                b.Held = 2;
                b.Rounds[2] = 1;
                b.Cool = b.Reloading = 0f;
                b.Recoil = Vector2.zero;
                b.Velocity = Vector3.zero;
                b.Step(new Orders());
                float before = r.Health;
                b.Step(new Orders { Yaw = 90f, Pitch = 1.5f, Fire = true });
                if (c == 0) Assert.LessOrEqual(r.Health, 0f);
                else Assert.AreEqual(before, r.Health);
            }
        }

        [Test]
        public void TheHeadCountsDouble()
        {
            var r = new Robot { Position = new Vector3(5f, 0f, 0f) };
            var from = new Vector3(0f, 1.58f, 0f);
            Assert.IsTrue(Battle.Strikes(from, Vector3.right, r, out _, out bool head));
            Assert.IsTrue(head);
            Assert.IsTrue(Battle.Strikes(from, (new Vector3(5f, 0.9f, 0f) - from).normalized, r, out float d, out head));
            Assert.IsFalse(head);
            Assert.AreEqual(4.7f, d, 0.2f);
            Assert.IsFalse(Battle.Strikes(from, new Vector3(1f, 0f, 0.2f).normalized, r, out _, out _));
        }

        [Test]
        public void RobotsHideWhereTheyCannotBeSeenAndCanShootFromBeside()
        {
            int hidden = 0, able = 0, n = 0;
            for (int seed = 1; seed <= 8; seed++)
            {
                var b = Quiet(seed);
                for (int k = 0; k < 4; k++) b.Spawn(Kind.Trooper, b.World.Top(b.Arena.Gates[k]));
                b.Squad.Known = b.Position;
                b.Squad.KnownAgo = 0f;
                for (float t = 0f; t < 1.2f; t += Battle.Dt) b.Step(default);
                foreach (var r in b.Robots)
                {
                    n++;
                    var eye = b.Squad.Known + Vector3.up * 1.58f;
                    if (!b.World.Sees(eye, b.World.Top(r.Spot) + Vector3.up * 0.83f)) hidden++;
                    if (b.World.Sees(eye, b.World.Top(r.PeekFrom) + Vector3.up * 1.58f)) able++;
                }
            }
            TestContext.WriteLine($"{hidden} of {n} hidden, {able} able to shoot");
            Assert.Greater(hidden, n * 0.8f);
            Assert.Greater(able, n * 0.6f);
        }

        [Test]
        public void TheSquadOnlyKnowsWhatItSaw()
        {
            var b = Quiet(2);
            var r = b.Spawn(Kind.Trooper, b.World.Top(b.Arena.Gates[0]));
            b.Squad.Known = new Vector3(40f, 0f, 40f);
            b.Squad.KnownAgo = 5f;
            for (int i = 0; i < 30; i++)
            {
                b.Step(default);
                if (r.SeenAgo > 0f) Assert.AreEqual(new Vector3(40f, 0f, 40f), b.Squad.Known);
            }
        }

        /// <summary>
        ///     What thinking buys them is less time in the open and fire from more sides. It does not buy more damage: against
        ///     the autopilot, walking straight in together hurts more. The numbers are written out so that this stays known
        /// </summary>
        [Test]
        public void ThinkingKeepsThemCoveredAndSpreadOut()
        {
            const int Fights = 40;
            (float open, float sides, float hurt, int wins, int stuck) Fight(bool tactics)
            {
                var fights = new Battle[Fights];
                var open = new float[Fights];
                var sides = new float[Fights];
                // Each fight is on its own, so they run side by side
                System.Threading.Tasks.Parallel.For(0, Fights, i =>
                {
                    var b = fights[i] = new Battle(i + 1, tactics);
                    var g = new Gunner(b);
                    int looks = 0, seen = 0, pairs = 0;
                    float angles = 0f;
                    for (int n = 0; !b.Over && b.Time < 600f; n++)
                    {
                        b.Step(g.Think());
                        if (n % 10 != 0) continue;
                        var near = b.Robots.Where(r => r.Doing != Doing.Arrive && (r.Position - b.Position).magnitude < 25f).ToList();
                        looks += near.Count;
                        seen += near.Count(r => b.World.Sees(b.Eye, r.Eye));
                        for (int k = 1; k < near.Count; k++, pairs++) angles += Vector3.Angle(near[k - 1].Position - b.Position, near[k].Position - b.Position);
                    }
                    open[i] = seen / (float)Mathf.Max(1, looks);
                    sides[i] = angles / Mathf.Max(1, pairs);
                });
                return (open.Average(), sides.Average(), fights.Average(b => b.DamageTaken / Mathf.Max(1, b.Kills)), fights.Count(b => b.Won), fights.Count(b => !b.Over));
            }
            var squad = Fight(true);
            var charge = Fight(false);
            TestContext.WriteLine($"squad: {squad}");
            TestContext.WriteLine($"charge: {charge}");
            Assert.AreEqual(0, squad.stuck + charge.stuck, "every fight ends");
            Assert.Greater(squad.wins, 5);
            Assert.Less(squad.open, charge.open);
            Assert.Greater(squad.sides, charge.sides);
        }
    }
}
