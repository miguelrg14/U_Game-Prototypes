// Miguel Rodríguez Gallego
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Prototypes.KeepTheLight.Tests
{
    public class KeepTheLightTests
    {
        static Siege Empty(int seed = 1)
        {
            var s = new Siege(seed) { Gold = 100000 };
            s.Rest = 1e6f;
            return s;
        }

        static Creature Put(Siege s, Beast kind, Vector2 at)
        {
            int cell = Coast.Cell((int)at.x, (int)at.y);
            var c = new Creature { Kind = kind, At = at, From = cell, To = cell, Life = 1000f, Most = 1000f };
            s.Creatures.Add(c);
            return c;
        }

        static int Free(Siege s, Vector2 near) =>
            Enumerable.Range(0, Coast.Width * Coast.Depth).Where(s.CanBuild).OrderBy(c => (Coast.Middle(c) - near).sqrMagnitude).First();

        [Test]
        public void EveryShoreHasAWay([NUnit.Framework.Range(1, 25)] int seed)
        {
            var coast = new Coast(seed);
            Assert.Less(coast.Length, 40f);
            var path = new List<int>();
            Assert.IsTrue(coast.Path(-1, path));
            Assert.AreEqual(coast.Start, path[0]);
            Assert.AreEqual(coast.Goal, path[path.Count - 1]);
            float d = 0f;
            for (int k = 1; k < path.Count; k++)
            {
                Assert.IsFalse(coast.Closed(path[k]));
                d += (Coast.Middle(path[k]) - Coast.Middle(path[k - 1])).magnitude;
            }
            Assert.AreEqual(coast.Length, d, 0.01f);
        }

        [Test]
        public void TowersNeverCloseTheWay()
        {
            var random = new System.Random(4);
            var s = Empty(3);
            for (int k = 0; k < 2000; k++) s.Build(random.Next(Coast.Width * Coast.Depth), TowerKind.Harpoon);
            Assert.Greater(s.Towers.Count, 80);
            Assert.Less(s.Coast.Length, Coast.Far);
            Assert.Greater(s.Coast.Length, new Coast(3).Length);
        }

        [Test]
        public void NobodyIsShutIn()
        {
            var s = Empty(2);
            var c = Put(s, Beast.Crawler, Coast.Middle(Coast.Cell(10, 7)));
            foreach (var (dx, dz) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (-1, -1), (1, -1), (-1, 1) }) s.Build(Coast.Cell(10 + dx, 7 + dz), TowerKind.Harpoon);
            Assert.Less(s.Coast.Distance[c.From], Coast.Far);
        }

        [Test]
        public void SellingPutsTheWayBack()
        {
            var s = Empty();
            float before = s.Coast.Length;
            var path = new List<int>();
            s.Coast.Path(-1, path);
            int gold = s.Gold;
            Assert.IsTrue(s.Build(path[path.Count / 2], TowerKind.Lens));
            s.Sell(s.Towers[0]);
            Assert.AreEqual(before, s.Coast.Length, 1e-3f);
            Assert.Less(s.Gold, gold);
        }

        [Test]
        public void ArmourStopsSmallBlowsAndNotFire()
        {
            float Lost(TowerKind kind, Beast beast)
            {
                var s = Empty();
                int cell = Free(s, new Vector2(12.5f, 7.5f));
                s.Build(cell, kind);
                s.Beam = s.BeamWant = Vector2.right;
                var c = Put(s, beast, Coast.Middle(cell) + new Vector2(0f, 1.8f));
                var at = c.At;
                for (int k = 0; k < 240; k++) { c.At = at; c.From = c.To = Coast.Cell((int)at.x, (int)at.y); s.Step(); }
                return 1000f - c.Life;
            }
            Assert.Less(Lost(TowerKind.Harpoon, Beast.Shell), 0.35f * Lost(TowerKind.Harpoon, Beast.Crawler));
            Assert.AreEqual(Lost(TowerKind.Lens, Beast.Crawler), Lost(TowerKind.Lens, Beast.Shell), 1f);
        }

        [Test]
        public void LightningIsDoubleOnTheWetAndLightHurtsMore()
        {
            float Lost(bool wet, bool lit)
            {
                var s = Empty();
                int cell = Free(s, new Vector2(12.5f, 7.5f));
                s.Build(cell, TowerKind.Coil);
                var c = Put(s, Beast.Crawler, Coast.Middle(cell) + new Vector2(0f, 1.5f));
                s.Beam = s.BeamWant = lit ? (c.At - Coast.Middle(s.Coast.Goal)).normalized : Vector2.right;
                if (wet) c.Wet = 1f;
                s.Step();
                return 1000f - c.Life;
            }
            float plain = Lost(false, false);
            Assert.Greater(plain, 1f);
            Assert.AreEqual(2f * plain, Lost(true, false), 0.01f);
            Assert.AreEqual(Siege.BeamBonus * plain, Lost(false, true), 0.01f);
        }

        [Test]
        public void ABroodLeavesFourYoung()
        {
            var s = Empty();
            s.Build(Free(s, new Vector2(12.5f, 7.5f)), TowerKind.Harpoon);
            var c = Put(s, Beast.Brood, Coast.Middle(s.Towers[0].Cell) + new Vector2(0f, 1.2f));
            c.Life = 1f;
            s.Step();
            Assert.AreEqual(4, s.Creatures.Count);
            Assert.IsTrue(s.Creatures.All(o => o.Kind == Beast.Mite));
        }

        [Test]
        public void ATowerlessNightEndsInTheDark()
        {
            var s = new Siege(1);
            for (int k = 0; k < 60 * 600 && s.Ending == Ending.None; k++) s.Step();
            Assert.AreEqual(Ending.Dark, s.Ending);
        }

        [Test]
        public void TheWardenKeepsACalmNight()
        {
            int kept = 0;
            for (int seed = 3; seed < 6; seed++)
            {
                var s = new Siege(seed, 0);
                var w = new Warden(s);
                for (int k = 0; k < 60 * 2400 && s.Ending == Ending.None; k++)
                {
                    s.Step();
                    w.Think();
                }
                Assert.AreNotEqual(Ending.None, s.Ending);
                if (s.Ending == Ending.Dawn) kept++;
            }
            Assert.GreaterOrEqual(kept, 2);
        }
    }
}
