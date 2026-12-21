// Miguel Rodríguez Gallego
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Prototypes.KartRacer.Tests
{
    public class KartRacerTests
    {
        static Race Run(Track track, IDriver[] drivers, int laps, int seed, float limit = 300f)
        {
            var race = new Race(track, drivers.Length, laps, seed);
            var inputs = new KartInput[drivers.Length];
            while (!race.Over && race.Time < limit)
            {
                for (int i = 0; i < inputs.Length; i++) inputs[i] = drivers[i].Drive(race, race.Karts[i]);
                race.Step(inputs);
            }
            return race;
        }

        static Race Alone()
        {
            var race = new Race(Track.All[0], 1, 3, 1) { Time = 0f };
            race.Boxes.Clear();
            return race;
        }

        static void Step(Race r, KartInput i, float seconds)
        {
            for (float t = 0f; t < seconds; t += Race.Dt) r.Step(new[] { i });
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void TracksAreSmoothAndNeverTouchThemselves(int index)
        {
            var t = Track.All[index];
            float tightest = 1f / t.Curvature.Max(c => Mathf.Abs(c));
            float closest = float.MaxValue;
            for (int i = 0; i < t.Count; i++)
                for (int j = 0; j < t.Count; j++)
                    if (Mathf.Abs(t.Gap(i * t.Step, j * t.Step)) > 40f) closest = Mathf.Min(closest, Vector2.Distance(t.Points[i], t.Points[j]));
            TestContext.WriteLine($"{t.Name}: {t.Length:0} m, tightest radius {tightest:0.0}, closest stretches {closest:0.0}");
            Assert.Greater(tightest, Track.Half + Track.Verge, "the inside barrier must not fold over");
            Assert.Greater(closest, 2f * (Track.Half + Track.Verge));
        }

        [Test]
        public void LocatingAPointGivesItsPlaceBack()
        {
            var t = Track.All[1];
            for (float s = 0f; s < t.Length; s += 7.3f)
            {
                var (found, lat) = t.Locate(t.At(s, 2f), s + 4f);
                Assert.Less(Mathf.Abs(t.Gap(s, found)), 0.6f, $"at {s}");
                Assert.AreEqual(2f, lat, 0.2f, $"at {s}");
            }
        }

        [Test]
        public void ALongerDriftGivesALongerBoost()
        {
            float Boost(float charge)
            {
                var r = Alone();
                var k = r.Karts[0];
                k.Speed = 20f;
                k.DriftDir = 1;
                k.Charge = charge;
                r.Step(new[] { new KartInput { Gas = true } });
                Assert.AreEqual(0, k.DriftDir);
                return k.Boost;
            }
            Assert.AreEqual(0f, Boost(0.3f));
            Assert.Greater(Boost(0.6f), 0f);
            Assert.Greater(Boost(1.2f), Boost(0.6f));
            Assert.Greater(Boost(1.9f), Boost(1.2f));
        }

        [Test]
        public void GrassSlowsAndEndsADrift()
        {
            var r = Alone();
            var k = r.Karts[0];
            Step(r, new KartInput { Gas = true }, 0.2f);
            k.Speed = 20f;
            k.DriftDir = 1;
            k.Charge = 2f;
            k.Position = r.Track.At(k.S, Track.Half + 1.2f);
            for (int i = 0; i < 2; i++) r.Step(new[] { new KartInput { Gas = true, Drift = true } });
            Assert.AreEqual(0, k.DriftDir);
            Assert.AreEqual(0f, k.Boost);
            Assert.Less(k.Speed, 20f);
        }

        [Test]
        public void KartsStayInsideTheBarriers()
        {
            var r = Alone();
            for (float t = 0f; t < 30f; t += Race.Dt)
            {
                r.Step(new[] { new KartInput { Gas = true, Steer = Mathf.Sin(t) > 0f ? 1f : -0.6f } });
                Assert.LessOrEqual(Mathf.Abs(r.Karts[0].Lateral), Track.Half + Track.Verge);
            }
        }

        [Test]
        public void GoingBackOverTheLineDoesNotCountALap()
        {
            var r = Alone();
            var k = r.Karts[0];
            for (int i = 0; i < 6; i++)
            {
                k.Heading = 0f;
                k.Speed = 15f;
                Step(r, new KartInput { Gas = true }, 0.7f);
                k.Heading = Mathf.PI;
                k.Speed = 15f;
                Step(r, new KartInput { Gas = true }, 0.7f);
            }
            Assert.AreEqual(0, k.Lap);
        }

        [Test]
        public void TheLeaderDefendsAndTheLastAttacks()
        {
            var random = new System.Random(3);
            int storms = 0, slicks = 0;
            for (int i = 0; i < 2000; i++)
            {
                var first = Race.Draw(1, 8, random);
                Assert.AreNotEqual(ItemKind.Storm, first);
                Assert.AreNotEqual(ItemKind.Spark, first);
                var last = Race.Draw(8, 8, random);
                if (last == ItemKind.Storm) storms++;
                if (last == ItemKind.Slick) slicks++;
            }
            Assert.Greater(storms, 200);
            Assert.Less(slicks, storms);
        }

        [Test]
        public void ASparkFollowsTheRoadToTheKartAhead()
        {
            var r = new Race(Track.All[0], 2, 3, 1) { Time = 0f };
            r.Boxes.Clear();
            var victim = r.Karts[0];
            var shooter = r.Karts[1];
            // A bend between them, so a straight shot would miss
            const float s = 70f;
            victim.S = s + 28f;
            victim.Position = r.Track.At(victim.S, -2f);
            shooter.S = s;
            shooter.Position = r.Track.At(s, 2f);
            shooter.Item = ItemKind.Spark;
            r.Step(new[] { default, new KartInput { Use = true } });
            for (int i = 0; i < 120 && victim.Hits == 0; i++) r.Step(new KartInput[2]);
            Assert.AreEqual(1, victim.Hits);
            Assert.AreEqual(0, shooter.Hits);
        }

        [Test]
        public void AShieldTakesOneHit()
        {
            var r = Alone();
            var k = r.Karts[0];
            k.Shield = 5f;
            r.Hazards.Add(new Hazard { Owner = 9, S = k.S, Position = k.Position, Life = 5f });
            r.Step(new KartInput[1]);
            Assert.AreEqual(0, k.Hits);
            Assert.AreEqual(0f, k.Shield);
            Assert.IsEmpty(r.Hazards);
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void DriftingIsFasterThanSteering(int track)
        {
            float Lap(bool drifts)
            {
                var race = Run(Track.All[track], new IDriver[] { new Driver(1) { Drifts = drifts, UsesItems = false } }, 3, 1);
                Assert.IsTrue(race.Over, $"drifts {drifts}");
                TestContext.WriteLine($"{race.Track.Name}, drifts {drifts}: best lap {race.Karts[0].BestLap:0.00}, boosts {race.Karts[0].Boosts}");
                return race.Karts[0].BestLap;
            }
            Assert.Less(Lap(true), Lap(false) - 0.5f);
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void AFullGridFinishesCloseTogether(int track)
        {
            var drivers = Enumerable.Range(0, 8).Select(i => (IDriver)new Driver(i + 1)).ToArray();
            var race = Run(Track.All[track], drivers, 3, 7);
            Assert.IsTrue(race.Over);
            float first = race.Order.First().Finish, last = race.Order.Last().Finish;
            TestContext.WriteLine($"{race.Track.Name}: first {first:0.0} s, last {last:0.0} s, hits {race.Karts.Sum(k => k.Hits)}, order {string.Join(" ", race.Order.Select(k => k.Id))}");
            Assert.Less(last - first, 0.25f * first);
            Assert.Greater(race.Karts.Sum(k => k.Hits), 0);
        }

        [Test]
        public void TheSameSeedRunsTheSameRace()
        {
            float[] Finish() => Run(Track.All[0], Enumerable.Range(0, 4).Select(i => (IDriver)new Driver(i)).ToArray(), 1, 5).Karts.Select(k => k.Finish).ToArray();
            CollectionAssert.AreEqual(Finish(), Finish());
        }
    }
}
