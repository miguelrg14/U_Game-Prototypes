// Miguel Rodríguez Gallego
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Prototypes.PolarWatch.Tests
{
    public class PolarWatchTests
    {
        static readonly Station Place = new Station();

        static Watch Alone(Kind kind, int room)
        {
            var w = new Watch(Place, 5, 1) { Heater = false };
            w.Things.RemoveAll(t => t.Kind != kind);
            w.Things[0].Room = room;
            w.Things[0].Wait = 0f;
            return w;
        }

        static void Run(Watch w, float seconds, System.Action each = null)
        {
            for (float t = 0f; t < seconds && w.Ending == Ending.None; t += Watch.Dt)
            {
                w.Step();
                each?.Invoke();
            }
        }

        static Watch Play(int night, int seed, bool careful)
        {
            var w = new Watch(Place, night, seed);
            var k = new Keeper(w, careful);
            Run(w, 300f, k.Think);
            return w;
        }

        [Test]
        public void EveryRoomIsReachedAndEveryPassageIsWalked()
        {
            for (int a = 1; a < Station.Rooms; a++)
            {
                for (int b = 0; b < Station.Rooms; b++) Assert.GreaterOrEqual(Place.Steps[a, b], 0);
                foreach (int n in Place.Room[a].Next)
                    for (float s = 0f; s <= 1f; s += 0.05f)
                        Assert.Less(Place.World.At(Place.Along(a, n, s, out _)), 0.1f, $"{a} to {n}");
                // The camera of a room sees whoever stands in the middle of it
                Assert.IsTrue(Place.World.Sees(Place.Room[a].Camera, Place.World.Top(Place.Room[a].Spot) + Vector3.up), Place.Room[a].Name);
            }
        }

        [Test]
        public void RimeStandsStillWhileItIsWatched()
        {
            var w = Alone(Kind.Rime, 6);
            w.Monitor = true;
            w.Camera = 6;
            Run(w, 30f);
            Assert.AreEqual(6, w.Things[0].Room);
            Assert.IsFalse(w.Things[0].Moving);
            w.Monitor = false;
            Run(w, 30f);
            Assert.AreEqual(Ending.Taken, w.Ending);
        }

        [Test]
        public void LanternLeavesTheHatchForALampAndBreaksIt()
        {
            var w = Alone(Kind.Lantern, Station.West);
            w.ToggleLamp(4);
            for (int k = 0; k < 900 && w.LampBroken[4] <= 0f; k++) w.Step();
            Assert.AreEqual(Ending.None, w.Ending, "the lamp kept it away");
            Assert.IsFalse(w.Lamp[4]);
            Assert.Greater(w.LampBroken[4], 0f);
        }

        [Test]
        public void EchoFollowsTheSpeaker()
        {
            var w = Alone(Kind.Echo, Station.East);
            w.Speak(10);
            bool arrived = false;
            Run(w, 15f, () => arrived |= w.Things[0].Room == 10);
            Assert.IsTrue(arrived);
        }

        [Test]
        public void ThawBacksAwayFromTheCold()
        {
            var w = Alone(Kind.Thaw, Station.West);
            Run(w, 25f);
            Assert.AreEqual(Ending.None, w.Ending);
            Assert.AreEqual(9, w.Things[0].Room);
            w = Alone(Kind.Thaw, Station.West);
            w.Heater = true;
            Run(w, 25f);
            Assert.AreEqual(Ending.Taken, w.Ending);
        }

        [Test]
        public void AShutHatchHoldsAndTheThingGoes()
        {
            var w = Alone(Kind.Rime, Station.North);
            w.Hatch(1);
            Run(w, Watch.Patience + 5f);
            Assert.AreEqual(Ending.None, w.Ending);
            Assert.AreNotEqual(Station.North, w.Things[0].Room);
        }

        [Test]
        public void TooMuchAtOnceTripsTheGenerator()
        {
            var w = new Watch(Place, 1, 1) { Heater = false };
            for (int s = 0; s < 3; s++) w.Hatch(s);
            Assert.Greater(w.Load, Watch.Capacity, "all three hatches never fit");
            Run(w, Watch.TripAfter + 0.2f);
            Assert.AreEqual(1, w.Trips);
            Assert.IsFalse(w.Shut.Any(s => s));
            Run(w, Watch.BlackoutTime + 0.2f);
            Assert.IsTrue(w.Powered);
        }

        [Test]
        public void WithoutHeatTheNightIsLostToTheCold()
        {
            var w = new Watch(Place, 1, 1) { Heater = false };
            w.Things.Clear();
            Run(w, 300f);
            Assert.AreEqual(Ending.Frozen, w.Ending);
        }

        [Test]
        public void TheSameNightPlaysTheSame()
        {
            Watch a = Play(4, 7, true), b = Play(4, 7, true);
            Assert.AreEqual(a.Time, b.Time);
            Assert.AreEqual(a.Left, b.Left);
        }

        [Test]
        public void KnowingWhatEachOneWantsPaysOff()
        {
            string table = "";
            int good = 0, bad = 0, idle = 0;
            for (int night = 1; night <= 5; night++)
            {
                int g = 0, b = 0, cold = 0, dry = 0;
                var takers = new int[4];
                float fuel = 0f;
                for (int seed = 0; seed < 40; seed++)
                {
                    var w = Play(night, seed, true);
                    if (w.Ending == Ending.Dawn) { g++; fuel += w.Left; }
                    if (w.Ending == Ending.Frozen) cold++;
                    if (w.Left <= 0f) dry++;
                    if (w.Taker != null) takers[(int)w.Taker.Kind]++;
                    if (Play(night, seed, false).Ending == Ending.Dawn) b++;
                    var still = new Watch(Place, night, seed);
                    Run(still, 300f);
                    if (still.Ending == Ending.Dawn) idle++;
                }
                good += g;
                bad += b;
                table += $"night {night}: careful {g}/40 (fuel left {fuel / Mathf.Max(1, g):0}), taken by {string.Join("/", takers)}, frozen {cold}, dry {dry}; slamming {b}/40\n";
            }
            TestContext.WriteLine(table);
            Assert.AreEqual(0, idle, "doing nothing never gets to dawn");
            Assert.Greater(good, 180, table);
            Assert.Less(bad, 60, table);
        }
    }
}
