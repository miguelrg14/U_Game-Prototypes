// Miguel Rodríguez Gallego
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Prototypes.Racing.Tests
{
    public class RacingTests
    {
        const float Dt = 1f / 60f;

        [Test]
        public void TheTrackIsClosedAndProjectionRecoversTheDistance()
        {
            var track = Track.Default();
            Assert.Greater(track.Length, 300f);
            Assert.Less(Vector2.Distance(track.PointAt(0f), track.PointAt(track.Length)), 1e-3f);
            for (float s = 0f; s < track.Length; s += 17.3f)
            {
                var (ps, offset) = track.Project(track.PointAt(s) + track.NormalAt(s) * 2f);
                float error = Mathf.Abs(Mathf.DeltaAngle(ps / track.Length * 360f, s / track.Length * 360f)) / 360f * track.Length;
                Assert.Less(error, 0.3f, $"at s = {s}");
                Assert.AreEqual(2f, offset, 0.15f, "positive offsets are to the left");
            }
        }

        [Test]
        public void FullThrottleSettlesAtTheTopSpeed()
        {
            var car = new Car { Throttle = 1f };
            for (int i = 0; i < 60 * 120; i++)
            {
                car.Throttle = 1f;
                car.Step(Dt);
            }
            Assert.AreEqual(Car.TopSpeed, car.Speed, 0.05f);
        }

        [Test]
        public void SteeringNeverAsksMoreThanTheGripAndRunsWideInstead()
        {
            var car = new Car { Speed = 40f, Steer = 1f };
            var slow = new Car { Speed = 5f, Steer = 1f };
            car.Step(Dt);
            slow.Step(Dt);
            Assert.AreEqual(Car.Grip, Mathf.Abs(car.LateralAcceleration), 1e-3f);
            Assert.Less(Mathf.Abs(slow.LateralAcceleration), Car.Grip);
            // Radius = v² / a_lat: the fast car turns a wider circle
            float fastRadius = car.Speed * car.Speed / Mathf.Abs(car.LateralAcceleration);
            float slowRadius = slow.Speed * slow.Speed / Mathf.Abs(slow.LateralAcceleration);
            Assert.Greater(fastRadius, slowRadius * 5f);
        }

        [Test]
        public void BrakesStopTheCarWithoutReversing()
        {
            var car = new Car { Speed = 30f, Brake = 1f };
            float t = 0f;
            while (car.Speed > 0f && t < 10f)
            {
                car.Step(Dt);
                t += Dt;
            }
            Assert.AreEqual(0f, car.Speed);
            Assert.Less(t, 30f / Car.Brakes + 0.1f);
            for (int i = 0; i < 60; i++) car.Step(Dt);
            Assert.AreEqual(0f, car.Speed);
        }

        [Test]
        public void OnlyDrivingForwardCountsTowardsTheLap()
        {
            var track = Track.Default();
            var forward = new RaceProgress(track, 0f);
            var backward = new RaceProgress(track, 0f);
            for (float s = 0f; s <= track.Length * 1.01f; s += 3f) forward.Update(s);
            for (float s = 0f; s >= -track.Length * 1.01f; s -= 3f) backward.Update(s);
            Assert.AreEqual(1, forward.CompletedLaps);
            Assert.AreEqual(RaceProgress.Checkpoints, forward.CheckpointsPassed);
            Assert.AreEqual(0, backward.CompletedLaps);
            Assert.AreEqual(0, backward.CheckpointsPassed);
            // Going back and forth over the line does not count either
            var dither = new RaceProgress(track, 0f);
            for (int i = 0; i < 50; i++)
            {
                dither.Update(2f);
                dither.Update(-2f);
            }
            Assert.AreEqual(0, dither.CompletedLaps);
        }

        [Test]
        public void StandingsPutTheCarFurthestRoundFirst()
        {
            var race = new Race(Track.Default(), 2, 3, false);
            race.Racers[0].Progress.Update(-1f);
            race.Racers[1].Progress.Update(50f);
            race.Racers[2].Progress.Update(20f);
            var order = race.Standings().ToList();
            Assert.AreEqual(race.Racers[1], order[0]);
            Assert.AreEqual(race.Racers[2], order[1]);
            Assert.AreEqual(1, race.Position(race.Racers[1]));
        }

        [Test]
        public void NothingMovesDuringTheCountdown()
        {
            var race = new Race(Track.Default(), 1, 2, true);
            Vector2 start = race.Racers[0].Car.Position;
            for (int i = 0; i < 60 * 2; i++) race.Step(1f, 0f, 0f, Dt);
            Assert.AreEqual(RaceState.Countdown, race.State);
            Assert.AreEqual(start, race.Racers[0].Car.Position);
            for (int i = 0; i < 60 * 2; i++) race.Step(1f, 0f, 0f, Dt);
            Assert.AreEqual(RaceState.Racing, race.State);
            Assert.Greater(race.Racers[0].Car.Speed, 0f);
        }

        [Test]
        public void TheAiDriversFinishEveryLapOnTheTarmac()
        {
            var race = new Race(Track.Default(), 2, 4, false);
            float worstOffset = 0f;
            for (int i = 0; i < 60 * 240 && race.State != RaceState.Finished; i++)
            {
                race.Step(0f, 0f, 0f, Dt);
                if (race.State == RaceState.Racing)
                    foreach (var r in race.Racers)
                        if (!r.Progress.FinishTime.HasValue) worstOffset = Mathf.Max(worstOffset, Mathf.Abs(r.Offset));
            }
            Assert.AreEqual(RaceState.Finished, race.State, string.Join(", ", race.Racers.Select(r => $"{r.Name} {r.Progress.Best:0}")));
            Assert.Less(worstOffset, race.Track.Width * 0.5f + 1.5f, "nobody ran far onto the grass");
            // Average speed over the race, standing start included: over 45 % of the top speed, even for the least skilled driver
            foreach (var r in race.Racers)
                Assert.Greater(2f * race.Track.Length / r.Progress.FinishTime.Value, 0.45f * Car.TopSpeed, r.Name);
        }

        [Test]
        public void AMoreSkilledDriverFinishesFirst()
        {
            var race = new Race(Track.Default(), 2, 2, false);
            race.Racers[0].Driver.Skill = 0.75f;
            race.Racers[1].Driver.Skill = 1f;
            for (int i = 0; i < 60 * 240 && race.State != RaceState.Finished; i++) race.Step(0f, 0f, 0f, Dt);
            Assert.AreEqual(race.Racers[1], race.Standings().First());
            Assert.Less(race.Racers[1].Progress.FinishTime.Value, race.Racers[0].Progress.FinishTime.Value);
        }
    }
}
