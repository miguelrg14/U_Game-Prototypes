// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using NUnit.Framework;

namespace Prototypes.HomeMade.Tests
{
    public class HomeMadeTests
    {
        /// <summary> One room of 8 by 6 with a door to the street and all that is needed </summary>
        static House Flat(int bathDoors = 1)
        {
            var h = new House(); h.MakeRoom(4, 3, 11, 8, 1, 1); h.MakeRoom(9, 6, 11, 8, 3, 4); h.Raise(6, 3, true, Edge.Door); h.Raise(9, 6, false, Edge.Door); h.Raise(4, 5, false, Edge.Window); h.Raise(10, 9, true, Edge.Window); h.Survey();
            void Put(Good g, int x, int y, int t) => Assert.IsNotNull(h.Put(g, x, y, t), g.ToString());
            Put(Good.WideBed, 4, 7, 0); Put(Good.Fridge, 7, 8, 0); Put(Good.Stove, 8, 8, 0); Put(Good.Table, 9, 4, 0); Put(Good.Chair, 9, 3, 2); Put(Good.Chair, 10, 3, 2); Put(Good.Toilet, 11, 8, 0); Put(Good.Shower, 11, 6, 3); Put(Good.Tv, 4, 3, 2); Put(Good.Sofa, 4, 5, 0); Put(Good.Lamp, 11, 5, 0); h.Survey(); return h;
        }

        [Test]
        public void WallsMakeRoomsAndHolesUndoThem()
        {
            var h = new House(); h.Survey(); Assert.AreEqual(1, h.Rooms.Count); h.MakeRoom(2, 2, 6, 5, 1, 1); h.Survey(); Assert.AreEqual(2, h.Rooms.Count); Assert.AreEqual(20, h.Rooms[1].Area);
            for (int y = 2; y <= 5; y++) h.Raise(4, y, false, Edge.Wall); h.Survey(); Assert.AreEqual(3, h.Rooms.Count); h.Raise(4, 3, false, Edge.Door); h.Survey(); Assert.AreEqual(3, h.Rooms.Count, "a door keeps them apart");
            h.Raise(4, 3, false, Edge.None); h.Survey(); Assert.AreEqual(2, h.Rooms.Count, "a hole joins them"); h.Raise(2, 2, true, Edge.None); h.Survey(); Assert.AreEqual(1, h.Rooms.Count, "and one to the street leaves no room");
        }

        [Test]
        public void ThingsNeverOverlapCrossWallsOrBlockDoors()
        {
            var random = new Random(4);
            for (int seed = 1; seed <= 12; seed++)
            {
                var h = Architect.Draw(seed); Assert.Greater(h.Items.Count, 12);
                for (int k = 0; k < 600; k++) h.Put((Good)random.Next(Kind.All.Length), random.Next(-1, House.Wide), random.Next(-1, House.Deep), random.Next(4));
                var taken = new HashSet<(int, int)>();
                foreach (var i in h.Items) for (int x = i.X; x < i.X + i.Across; x++) for (int y = i.Y; y < i.Y + i.Up; y++)
                {
                    Assert.IsTrue(House.Inside(x, y)); if (i.Kind.Flat) continue; Assert.IsTrue(taken.Add((x, y)));
                    foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }) { Assert.AreNotEqual(Edge.Door, h.Between(x, y, dx, dy)); if (i.Covers(x + dx, y + dy)) Assert.AreEqual(Edge.None, h.Between(x, y, dx, dy)); }
                }
                foreach (var i in h.Items) if (i.Kind.OnWall) { var (fx, fy) = i.Front; Assert.AreEqual(Edge.Wall, h.Between(i.X, i.Y, -fx, -fy)); }
            }
        }

        [Test]
        public void PeopleNeverWalkThroughAnything()
        {
            for (int seed = 1; seed <= 12; seed++)
            {
                var h = Architect.Draw(seed); var l = new Life(h);
                for (int k = 0; k < 4000; k++)
                {
                    l.Run(0.5f); foreach (var p in l.People)
                    {
                        if (p.Pose != Pose.Walk) continue; int x = (int)p.X, y = (int)p.Y; Assert.IsFalse(h.Solid(x, y), $"{p.Name} is inside something in house {seed}");
                        if (p.WayAt + 1 < p.Way.Count) { var (a, b) = p.Way[p.WayAt]; var (c, d) = p.Way[p.WayAt + 1]; Assert.IsTrue(h.Pass(a, b, c - a, d - b)); }
                        foreach (float n in p.Needs) Assert.IsTrue(n >= 0f && n <= 1f);
                    }
                }
            }
        }

        [Test]
        public void TheyLiveADayAsPeopleDo()
        {
            var l = new Life(Flat()); var did = new Dictionary<string, float>(); l.Run(7f * 60f, false); float night = 0f, asleep = 0f;
            for (int k = 0; k < 2 * 1440; k++) { l.Run(1f); foreach (var p in l.People) { did.TryGetValue(p.Doing, out float t); did[p.Doing] = t + 0.25f / 60f; if (l.Hour > 1f && l.Hour < 5.5f) { night++; if (p.Pose == Pose.Lie) asleep++; } } }
            UnityEngine.Debug.Log(string.Join(", ", did.OrderByDescending(d => d.Value).Select(d => $"{d.Key} {d.Value:0.0} h")));
            Assert.Greater(asleep / night, 0.85f); foreach (var must in new[] { "Eating at the table", "Cooking", "In the shower", "In the bathroom", "Watching television", "Off to work" }) Assert.IsTrue(did.ContainsKey(must), must);
        }

        [Test]
        public void EachThingThatIsTakenAwayIsMissed()
        {
            float whole = Life.Judge(Flat()).Score;
            var said = new List<string>(); foreach (var g in new[] { Good.WideBed, Good.Fridge, Good.Stove, Good.Toilet, Good.Shower, Good.Tv }) { var h = Flat(); h.Items.RemoveAll(i => i.Good == g); h.Survey(); float without = Life.Judge(h).Score; said.Add($"{g} {without:0.0}"); if (without > whole - 0.5f) said.Add("NOT MISSED"); } var list = $"{whole:0.0} with all; without: " + string.Join(", ", said); UnityEngine.Debug.Log(list); Assert.IsFalse(list.Contains("NOT"), list);
            var closed = Flat(); closed.Raise(6, 3, true, Edge.Wall); closed.Survey(); Assert.Less(Life.Judge(closed).Score, whole - 10f); Assert.IsTrue(Life.Advice(closed, Life.Judge(closed)).Any(a => a.Contains("no way in")));
        }

        [Test]
        public void DistanceIsPaidEveryDay()
        {
            var near = Flat(); float walked = Life.Judge(near).Walk; var far = Flat(); var stove = far.Items.First(i => i.Good == Good.Stove); stove.X = 11; stove.Y = 3; stove.Turn = 3; Assert.IsTrue(far.Fits(stove.Good, stove.X, stove.Y, stove.Turn, stove)); far.Survey(); Assert.Greater(Life.Judge(far).Walk, walked);
        }

        [Test]
        public void TheSameHouseIsJudgedTheSame() { for (int seed = 1; seed < 6; seed++) { var h = Architect.Draw(seed); Assert.AreEqual(Life.Judge(h).Score, Life.Judge(h.Copy()).Score); Assert.AreEqual(Life.Judge(h).Score, Life.Judge(House.Read(h.Write())).Score); } }

        [Test]
        public void MovingThingsAndLivingInItMakesItBetter()
        {
            float before = 0f, after = 0f; int worse = 0; var watch = Stopwatch.StartNew(); int tried = 0;
            for (int seed = 1; seed <= 6; seed++)
            {
                var h = Architect.Draw(seed); float a = Life.Judge(h).Score, b = a; House best = h; int things = h.Items.Count; foreach (var (house, score, tries) in Architect.Improve(h, 500, seed)) { best = house; b = score; tried++; } before += a / 6f; after += b / 6f; if (b < a) worse++;
                Assert.AreEqual(things, best.Items.Count); Assert.AreEqual(b, Life.Judge(best).Score, 1e-3f); foreach (var i in best.Items) Assert.IsTrue(best.Fits(i.Good, i.X, i.Y, i.Turn, i));
            }
            UnityEngine.Debug.Log($"score {before:0.0} to {after:0.0}, {watch.Elapsed.TotalMilliseconds / tried:0.00} ms a try"); Assert.AreEqual(0, worse); Assert.Greater(after, before + 2f);
        }

        [Test]
        public void ABadTextGivesNoHouse()
        {
            var text = Architect.Draw(2).Write(); Assert.AreEqual(text, House.Read(text).Write()); foreach (var bad in new[] { null, "", "flat", "item Bed 1 1 1 1 1", text + "item Bed 99 0 0 0 1\n", text + "item 77 0 0 0 0 1\n", text.Replace("flat", "flot") }) Assert.IsNull(House.Read(bad));
            var random = new Random(1); for (int k = 0; k < 1500; k++) { var c = text.ToCharArray(); for (int j = 0; j < 3; j++) c[random.Next(c.Length)] = (char)random.Next(32, 127); Assert.DoesNotThrow(() => House.Read(new string(c))); }
        }
    }
}
