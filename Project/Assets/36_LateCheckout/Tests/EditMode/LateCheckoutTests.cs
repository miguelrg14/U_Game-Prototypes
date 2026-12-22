// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Prototypes.LateCheckout.Tests
{
    public class LateCheckoutTests
    {
        static readonly Way[] Ways = { Way.Tunnel, Way.Door, Way.Glider };

        static Stay Escape(int seed, Way way, bool blind, int days = 2)
        {
            var s = new Stay(seed);
            var g = new Guest(s, way, blind);
            while (s.Out == Way.None && s.Ticks < days * 24 * 12 * 30) { var (x, y, use) = g.Act(); s.Step(x, y, use); }
            return s;
        }

        [Test]
        public void EveryRoomAndEveryDrawer_CanBeReached()
        {
            var h = new Hotel(1);
            var field = h.To(9 + Hotel.Wide * 12);
            for (int i = 0; i < h.Cells.Length; i++) if (h.Walk(i % Hotel.Wide, i / Hotel.Wide)) Assert.Less(field[i], short.MaxValue, $"{i % Hotel.Wide}, {i / Hotel.Wide} {h.Zones[i]}");
            foreach (var f in h.Fixtures) Assert.IsTrue(h.Walk(f.X, f.Y) || Enumerable.Range(0, 4).Any(k => h.Walk(f.X + Hotel.Dx[k], f.Y + Hotel.Dy[k])), $"{f.Kind} {f.X}, {f.Y}");
            foreach (var e in Employee.Everybody().Concat(Guests.Everybody()))
            {
                for (float hour = 0f; hour < 24f; hour += 0.25f) Assert.AreEqual(1, e.Day.Count(s => s.Covers(hour)), $"{e.Name} at {hour}");
                foreach (var stop in e.Day.SelectMany(s => s.Round)) Assert.IsTrue(h.Walk(stop.X, stop.Y), $"{e.Name} {stop.X}, {stop.Y}");
            }
        }

        [Test]
        public void EveryStay_HasWhatEachWayOutNeeds()
        {
            for (int seed = 0; seed < 100; seed++)
            {
                var all = new Hotel(seed).Fixtures.SelectMany(f => f.Inside).ToList();
                foreach (var i in new[] { Item.Poker, Item.Lamp, Item.Soap, Item.Fork, Item.Uniform, Item.Umbrella, Item.Sheet, Item.Spoon }) CollectionAssert.Contains(all, i);
                Assert.AreEqual(2, all.Count(i => i == Item.Cord));
            }
        }

        [Test]
        public void NobodySeesThroughWallsOrDoors_NorBehindThem()
        {
            var h = new Hotel(1);
            Assert.IsTrue(h.Sees(2.5f, 7.5f, 40.5f, 7.5f), "Along the hall");
            Assert.IsFalse(h.Sees(9.5f, 7.5f, 9.5f, 11.5f), "Through a door");
            Assert.IsTrue(h.Sees(9.5f, 9.5f, 9.5f, 11.5f), "From the door itself");
            Assert.IsTrue(h.Sees(4.5f, 21.5f, 4.5f, 23.5f), "Over a table");
            var e = new Employee { Day = Employee.Everybody()[1].Day, X = 10.5f, Y = 7.5f, Face = 0f };
            Assert.Greater(e.Sight(h, 14.5f, 7.5f, 8f), 0f);
            Assert.AreEqual(0f, e.Sight(h, 6.5f, 7.5f, 8f));
            Assert.AreEqual(0f, e.Sight(h, 20.5f, 7.5f, 8f), "Too far");
            Assert.Greater(e.Sight(h, 11.5f, 7.5f, 8f), e.Sight(h, 16.5f, 7.5f, 8f));
        }

        [Test]
        public void TheStaff_AreWhereItWasForeseen()
        {
            var s = new Stay(2);
            for (int k = 0; k < 900; k++) s.Step(0f, 0f, false);
            var g = new Ghost();
            g.Foresee(s);
            for (int t = 1; t < Ghost.Ticks; t++)
            {
                while ((s.Ticks - g.Start) * Stay.Dt < t * Ghost.Tick) s.Step(0f, 0f, false);
                if (t % 30 != 0) continue;
                foreach (var e in s.Staff.Where(e => !e.Asleep))
                    for (int cell = 0; cell < Ghost.Cells; cell++)
                        if (s.Hotel.Walk(cell % Hotel.Wide, cell / Hotel.Wide) && e.Sight(s.Hotel, cell % Hotel.Wide + 0.5f, cell / Hotel.Wide + 0.5f, Employee.Reach) > 0f)
                            Assert.Greater(g.Seen[t * Ghost.Cells + cell], 0f, $"{e.Name} at tick {t}");
            }
        }

        [Test]
        public void Foreseeing_GetsOutUnseen_ByEveryWay_AndTheShortestWayDoesNot()
        {
            int caught = 0, blind = 0;
            foreach (var way in Ways)
                for (int seed = 0; seed < 4; seed++)
                {
                    var s = Escape(seed, way, false);
                    Assert.AreEqual(way, s.Out, $"seed {seed}");
                    caught += s.Caught;
                    blind += Escape(seed, way, true).Caught;
                }
            TestContext.WriteLine($"caught {caught}, without foreseeing {blind}");
            Assert.AreEqual(0, caught);
            Assert.Greater(blind, 10);
        }

        [Test]
        public void BeingWhereOneShould_NobodyMinds()
        {
            // Somebody who goes along with the timetable for a whole day is never chased
            var s = new Stay(1);
            var spots = new Dictionary<Zone, int> { { Hotel.Yours, 9 + Hotel.Wide * 12 }, { Zone.Dining, 6 + Hotel.Wide * 23 }, { Zone.Terrace, 38 + Hotel.Wide * 21 }, { Zone.Theatre, 29 + Hotel.Wide * 22 }, { Zone.None, 20 + Hotel.Wide * 12 } };
            for (int k = 0; k < 24 * 12 * 30; k++)
            {
                var field = s.Hotel.To(spots[Stay.Plan(s.Hour).zone]);
                int x = (int)s.X, y = (int)s.Y, best = -1;
                for (int i = 0; i < 4; i++) if (s.Hotel.Walk(x + Hotel.Dx[i], y + Hotel.Dy[i]) && field[x + Hotel.Dx[i] + Hotel.Wide * (y + Hotel.Dy[i])] < field[x + Hotel.Wide * y]) best = i;
                float gx = best < 0 ? x + 0.5f : x + Hotel.Dx[best] + 0.5f, gy = best < 0 ? y + 0.5f : y + Hotel.Dy[best] + 0.5f;
                s.Step((gx - s.X) * 5f, (gy - s.Y) * 5f, false);
                Assert.IsFalse(s.Chased, $"at {s.Hour:0.0} in {s.Hotel.At((int)s.X, (int)s.Y)}");
                Assert.IsFalse(s.Missed, $"at {s.Hour:0.0}");
            }
        }

        [Test]
        public void Caught_EverythingGoesBackToItsDrawer_ButNotWhatIsInYourChest()
        {
            var s = new Stay(5);
            int Total() => s.Carried.Count + s.Hotel.Fixtures.Sum(f => f.Inside.Count);
            int all = Total();
            var g = new Guest(s, Way.Glider, true);
            while (s.Caught == 0 && s.Ticks < 200000 && s.Out == Way.None) { var (x, y, use) = g.Act(); s.Step(x, y, use); }
            Assert.AreEqual(1, s.Caught);
            Assert.AreEqual(0, s.Carried.Count);
            Assert.AreEqual(all, Total(), "Nothing is lost, even what had been put together");
        }

        [Test]
        public void TheSameStay_IsTheSameEscape()
        {
            Stay a = Escape(7, Way.Glider, false), b = Escape(7, Way.Glider, false);
            Assert.AreEqual(a.Ticks, b.Ticks);
        }
    }
}
