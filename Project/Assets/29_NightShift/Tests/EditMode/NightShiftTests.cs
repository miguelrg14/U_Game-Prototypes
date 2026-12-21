// Miguel Rodríguez Gallego
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Prototypes.Shared;

namespace Prototypes.NightShift.Tests
{
    public class NightShiftTests
    {
        [Test]
        public void EveryBasementCanBeWalkedAndHoldsWhatItNeeds()
        {
            for (int seed = 0; seed < 100; seed++)
            {
                var b = new Basement(seed);
                var d = b.Flood(b.Lift);
                Assert.AreEqual(Basement.Fuses, b.FuseAt.Distinct().Count());
                foreach (var c in b.FuseAt.Concat(b.BatteryAt).Concat(b.CanAt).Concat(b.Lockers.Select(l => l.front)).Append(b.Panel).Append(b.Lair))
                    Assert.Greater(d[Basement.Index(c)], 0, $"seed {seed}: {c}");
                Assert.GreaterOrEqual(b.Lockers.Count, 5);
            }
        }

        [Test]
        public void BeliefNeverLosesTrackOfWhoeverWalksUnseen()
        {
            // Somebody wanders at random; what the creature believes must keep some chance on where they really are
            var place = new Basement(3);
            var belief = new Belief(place);
            var r = new System.Random(1);
            var c = place.Lift;
            belief.Certain(c);
            for (int k = 0; k < 400; k++)
            {
                belief.Spread(0.6f);
                var ways = new[] { Vector2Int.right, Vector2Int.up, Vector2Int.left, Vector2Int.down }.Where(w => place.Open(c + w)).ToArray();
                if (k % 2 == 0) c += ways[r.Next(ways.Length)];
                Assert.Greater(belief.At(c), 0f);
                Assert.AreEqual(1f, belief.P.Sum(), 0.01f);
            }
        }

        [Test]
        public void LookingEmptiesWhatIsSeenButNotTheLockers()
        {
            var place = new Basement(1);
            var belief = new Belief(place);
            var l = place.Lockers[0];
            float before = belief.At(l.at);
            var eye = place.World.Top(l.front) + Vector3.up * 2f;
            belief.Look(eye, new Vector3(l.at.x - l.front.x, 0f, l.at.y - l.front.y), 8f, 180f);
            Assert.AreEqual(0f, belief.At(l.front));
            Assert.Greater(belief.At(l.at), before, "all that is left is more likely now");
        }

        static void Run(Night n, float seconds, Intent i)
        {
            for (float t = 0f; t < seconds; t += Night.Dt) n.Step(i);
        }

        [Test]
        public void RunningIsHeardFromFurtherThanWalkingAndSneaking()
        {
            int Heard(bool run, bool sneak)
            {
                // The furthest it can be, along the corridor, and still notice
                int far = 0;
                for (int d = 2; d < 30; d++)
                {
                    var n = new Night(1) { Director = false, Torch = false };
                    n.Position = n.Place.World.Top(new Vector2Int(1, 1));
                    var at = n.Place.Flood(new Vector2Int(1, 1));
                    int cell = System.Array.FindIndex(at, x => x == d);
                    n.Beast = n.Place.World.Top(Basement.Cell(cell));
                    n.Facing = (n.Beast - n.Position).normalized; // its back turned
                    bool heard = false;
                    for (int k = 0; k < 60 && !heard; k++)
                    {
                        n.Beast = n.Place.World.Top(Basement.Cell(cell));
                        n.Step(new Intent { Move = k % 30 < 15 ? Vector3.right : Vector3.left, Run = run, Sneak = sneak });
                        heard = n.News.Contains("heard");
                    }
                    if (heard) far = d;
                }
                return far;
            }
            int sneaking = Heard(false, true), walking = Heard(false, false), running = Heard(true, false);
            TestContext.WriteLine($"heard from {sneaking} m sneaking, {walking} walking, {running} running");
            Assert.Less(sneaking, walking);
            Assert.Less(walking, running);
        }

        [Test]
        public void ACanDrawsTheCreatureToWhereItFell()
        {
            var n = new Night(2) { Director = false, Torch = false };
            // Round the corner from where the can is going
            n.Position = n.Place.World.Top(new Vector2Int(1, 1));
            n.Look = Vector3.forward;
            n.Beast = n.Place.World.Top(new Vector2Int(7, 1));
            n.Facing = Vector3.right;
            n.Step(new Intent { Look = Vector3.forward, Throw = true });
            while (!n.Thrown[0].Landed) n.Step(new Intent { Look = Vector3.forward });
            var fell = n.Thrown[0].At;
            Assert.Greater((fell - n.Position).magnitude, 4f);
            n.Step(new Intent());
            Assert.AreNotEqual(Mood.Prowl, n.Mood);
            float near = 99f;
            for (float t = 0f; t < 14f && n.Ending == Ending.None; t += Night.Dt)
            {
                n.Step(new Intent { Sneak = true });
                near = Mathf.Min(near, (n.Beast - fell).magnitude);
            }
            Assert.Less(near, 4f);
        }

        [Test]
        public void ALitTorchIsSeenFromFurtherThanTheDark()
        {
            foreach (bool torch in new[] { false, true })
            {
                var n = new Night(1) { Director = false, Torch = torch };
                n.Position = n.Place.World.Top(new Vector2Int(1, 1));
                n.Beast = n.Place.World.Top(new Vector2Int(12, 1));
                n.Facing = Vector3.left;
                n.Step(default);
                Assert.AreEqual(torch, n.SeesYou);
            }
        }

        [Test]
        public void AFlashBlindsItOnlyFromInFront()
        {
            foreach (bool facing in new[] { true, false })
            {
                var n = new Night(1) { Director = false };
                n.Position = n.Place.World.Top(new Vector2Int(1, 1));
                n.Beast = n.Place.World.Top(new Vector2Int(6, 1));
                n.Facing = facing ? Vector3.left : Vector3.right;
                n.Step(new Intent { Flash = true, Look = Vector3.right });
                Assert.AreEqual(facing, n.Mood == Mood.Dazzled);
                Assert.Less(n.Battery, 0.7f);
            }
        }

        [Test]
        public void ItLooksInALockerItSuspects()
        {
            var n = new Night(4) { Director = false };
            var l = n.Place.Lockers[0];
            n.Position = n.Place.World.Top(l.front);
            n.Step(new Intent { Use = true });
            Assert.AreEqual(0, n.Hidden);
            n.Beast = n.Place.World.Top(l.front);
            n.Belief.Certain(l.at);
            n.Mood = Mood.Prowl;
            Run(n, 3f, default);
            Assert.AreEqual(Ending.Caught, n.Ending);
        }

        [Test]
        public void ACarefulWorkerGetsOutFarMoreOften()
        {
            int Nights(bool careful, bool print)
            {
                int won = 0;
                for (int seed = 1; seed <= 24; seed++)
                {
                    var n = new Night(seed);
                    var w = new Worker(n) { Careful = careful };
                    while (n.Ending == Ending.None && n.Time < 900f) n.Step(w.Think());
                    if (n.Ending == Ending.Out) won++;
                    if (print) TestContext.WriteLine($"seed {seed}: {n.Ending} after {n.Time:0} s, {n.Chases} chases, {n.Set + n.Held} fuses, {w.Doing}");
                }
                return won;
            }
            int careful = Nights(true, true), careless = Nights(false, false);
            TestContext.WriteLine($"careful {careful} of 24, careless {careless} of 24");
            Assert.GreaterOrEqual(careful, 12);
            Assert.Less(careless, careful);
        }
    }
}
