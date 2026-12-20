// Miguel Rodríguez Gallego
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Prototypes.Skirmish.Tests
{
    public class SkirmishTests
    {
        const float Dt = 1f / 30f;

        sealed class Eye : IVisionAgent
        {
            public Vector2 Position { get; set; }
            public float VisionRadius { get; set; }
        }

        static void Run(Battle b, float seconds, params Commander[] commanders)
        {
            for (int i = 0; i < seconds / Dt && b.Winner < 0; i++)
            {
                foreach (var c in commanders) c.Think(b, Dt);
                b.Step(Dt);
            }
        }

        /// <summary> A battle with nothing but what the test adds </summary>
        static Battle Empty()
        {
            var b = new Battle();
            foreach (var u in b.Units.Where(u => u.Kind != UnitKind.Base).ToList())
            {
                b.Vision.Remove(u);
                b.Units.Remove(u);
            }
            return b;
        }

        [Test]
        public void TheSelectionBoxPicksOwnUnitsInsideInAnyDirection()
        {
            var b = Empty();
            var inside = b.Spawn(0, UnitKind.Soldier, new Vector2(20f, 20f));
            var outside = b.Spawn(0, UnitKind.Soldier, new Vector2(30f, 20f));
            var enemy = b.Spawn(1, UnitKind.Soldier, new Vector2(21f, 21f));
            foreach (var (a, c) in new[] { (new Vector2(15f, 15f), new Vector2(25f, 25f)), (new Vector2(25f, 25f), new Vector2(15f, 15f)), (new Vector2(15f, 25f), new Vector2(25f, 15f)) })
            {
                var picked = Selection.Box(b.Units, 0, a, c);
                CollectionAssert.AreEquivalent(new[] { inside }, picked);
            }
            Assert.IsEmpty(Selection.Box(b.Units, 0, new Vector2(0f, 0f), new Vector2(15f, 50f)), "the base is never selected");
            Assert.IsNotNull(outside);
            Assert.IsNotNull(enemy);
        }

        [Test]
        public void TheVisionMatrixReportsEnemiesComingAndGoing()
        {
            var m = new VisionMatrix<Eye>();
            var a = new Eye { Position = Vector2.zero, VisionRadius = 5f };
            var b = new Eye { Position = new Vector2(20f, 0f), VisionRadius = 10f };
            var entered = new List<(Eye, Eye)>();
            var left = new List<(Eye, Eye)>();
            m.Entered += (o, e) => entered.Add((o, e));
            m.Left += (o, e) => left.Add((o, e));
            m.Add(a, 0);
            m.Add(b, 1);
            m.Update();
            Assert.IsEmpty(entered);
            Assert.AreEqual(0, m.PairsMeasured, "too far apart on one axis to measure");
            b.Position = new Vector2(8f, 0f);
            m.Update();
            CollectionAssert.AreEqual(new[] { (b, a) }, entered, "b sees 10 m, a only 5 m");
            b.Position = new Vector2(4f, 0f);
            m.Update();
            CollectionAssert.AreEqual(new[] { (b, a), (a, b) }, entered);
            m.Remove(b);
            CollectionAssert.AreEqual(new[] { (a, b) }, left, "removing a unit takes it out of its enemies' sight");
        }

        [Test]
        public void HarvestSpotsQueueWhoeverCameFirst()
        {
            var spots = new HarvestSpots<string>(2);
            Assert.AreEqual(0, spots.Request("a"));
            Assert.AreEqual(1, spots.Request("b"));
            Assert.AreEqual(-1, spots.Request("c"));
            Assert.AreEqual(-1, spots.Request("d"));
            Assert.AreEqual(-1, spots.Request("c"), "asking again keeps the same place");
            Assert.AreEqual(2, spots.Waiting);
            Assert.AreEqual("c", spots.Leave("a"));
            Assert.AreEqual(0, spots.SpotOf("c"));
            spots.Leave("d");
            Assert.AreEqual(0, spots.Waiting);
            Assert.IsNull(spots.Leave("b"));
            Assert.AreEqual(-1, spots.SpotOf("b"));
        }

        [Test]
        public void WorkersCarryCrystalsHome()
        {
            var b = Empty();
            var crystal = b.Crystals[0];
            var workers = Enumerable.Range(0, 3).Select(i => b.Spawn(0, UnitKind.Worker, b.Bases[0].Position + new Vector2(3f, i))).ToList();
            foreach (var w in workers) b.Harvest(w, crystal);
            int before = b.Resources[0];
            int queuedOnce = 0;
            for (int i = 0; i < 40f / Dt; i++)
            {
                b.Step(Dt);
                queuedOnce = Mathf.Max(queuedOnce, crystal.Spots.Waiting);
            }
            int mined = b.Resources[0] - before;
            Assert.Greater(mined, 5 * Battle.Load);
            Assert.AreEqual(0, mined % Battle.Load);
            int carried = workers.Sum(w => w.Carrying);
            Assert.AreEqual(Battle.CrystalAmount - crystal.Amount, mined + carried, "nothing is lost or made up on the way");
            Assert.AreEqual(1, queuedOnce, "two spots for three workers: one waits its turn");
        }

        [Test]
        public void TrainingCostsResourcesAndTakesTime()
        {
            var b = Empty();
            b.Resources[0] = 100;
            Assert.IsTrue(b.Train(0, UnitKind.Soldier));
            Assert.AreEqual(30, b.Resources[0]);
            Assert.IsFalse(b.Train(0, UnitKind.Soldier), "70 more than it has");
            Run(b, UnitStats.Of(UnitKind.Soldier).BuildTime - 0.5f);
            Assert.AreEqual(0, b.Units.Count(u => u.Kind == UnitKind.Soldier));
            Run(b, 1f);
            Assert.AreEqual(1, b.Units.Count(u => u.Kind == UnitKind.Soldier && u.Team == 0));
        }

        [Test]
        public void AnIdleSoldierFightsAnEnemyThatComesIntoSight()
        {
            var b = Empty();
            var soldier = b.Spawn(0, UnitKind.Soldier, new Vector2(40f, 25f));
            var worker = b.Spawn(1, UnitKind.Worker, new Vector2(46f, 25f));
            Run(b, 10f);
            Assert.IsTrue(worker.Dead);
            Assert.IsFalse(soldier.Dead);
            Assert.AreEqual(Order.Idle, soldier.Order);
        }

        [Test]
        public void ASoldierOutOfSightIsNotNoticed()
        {
            var b = Empty();
            var soldier = b.Spawn(0, UnitKind.Soldier, new Vector2(30f, 25f));
            var worker = b.Spawn(1, UnitKind.Worker, new Vector2(30f + UnitStats.Of(UnitKind.Soldier).Vision + 2f, 25f));
            Run(b, 5f);
            Assert.IsFalse(worker.Dead);
            Assert.AreEqual(new Vector2(30f, 25f), soldier.Position);
        }

        [Test]
        public void ArtilleryBacksOffWhenTooCloseAndShellsFromRange()
        {
            var b = Empty();
            var gun = b.Spawn(0, UnitKind.Artillery, new Vector2(40f, 25f));
            var target = b.Spawn(1, UnitKind.Base, new Vector2(42f, 25f));
            b.Step(Dt);
            b.Step(Dt);
            float before = (gun.Position - target.Position).magnitude;
            Run(b, 1f);
            Assert.Greater((gun.Position - target.Position).magnitude, before, "inside its minimum range it moves away");
            Run(b, 10f);
            Assert.Less(target.Health, UnitStats.Of(UnitKind.Base).Health, "and once far enough it fires");
        }

        [Test]
        public void TheCommanderBeatsAnOpponentThatDoesNothing()
        {
            var b = new Battle();
            Run(b, 900f, new Commander(1));
            Assert.AreEqual(1, b.Winner);
        }

        [Test]
        public void TwoCommandersFinishAGame()
        {
            var b = new Battle();
            var red = new Commander(1) { AttackSize = 8 };
            Run(b, 1800f, new Commander(0), red);
            Assert.GreaterOrEqual(b.Winner, 0, $"after {b.Time:0} s: {b.Units.Count} units, bases {b.Bases[0].Health:0} / {b.Bases[1].Health:0}");
            Assert.Greater(b.Mined[0] + b.Mined[1], 1000);
        }
    }
}
