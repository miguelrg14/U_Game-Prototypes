// Miguel Rodríguez Gallego
using NUnit.Framework;
using UnityEngine;

namespace Prototypes.ChoreRush.Tests
{
    public class ChoreRushTests
    {
        const float Dt = 1f / 30f;

        [Test]
        public void PathsGoRoundWallsAndMatchTheDistances()
        {
            var house = new House();
            Assert.AreEqual(6, house.Stations.Count);
            foreach (var a in house.Stations)
            {
                Assert.GreaterOrEqual(house.Distance(house.Start, a.Cell), 0, $"{a.Name} can be reached");
                var path = house.Path(house.Start, a.Cell);
                Assert.AreEqual(house.Distance(house.Start, a.Cell), path.Count);
                var previous = house.Start;
                foreach (var c in path)
                {
                    Assert.IsTrue(house.IsFloor(c), "never through a wall");
                    Assert.AreEqual(1, Mathf.Abs(c.x - previous.x) + Mathf.Abs(c.y - previous.y), "one step at a time");
                    previous = c;
                }
                Assert.AreEqual(a.Cell, previous);
            }
            // The sink is in the top-left room: the walk is longer than the straight line, because of the walls
            var sink = house.Stations.Find(s => s.Symbol == 'S');
            Assert.Greater(house.Distance(house.Start, sink.Cell), Mathf.Abs(sink.Cell.x - house.Start.x) + Mathf.Abs(sink.Cell.y - house.Start.y));
        }

        [Test]
        public void WorkOnlyHappensOnTheStationAndFinishesTheChore()
        {
            var game = new ChoreGame(1);
            var bin = game.House.Stations.Find(s => s.Symbol == 'T');
            int finished = 0;
            game.Finished += _ => finished++;
            game.Spawn(bin, 2f, 100f);
            var chore = game.Chores[0];
            for (int i = 0; i < 30; i++) game.Step(Dt);
            Assert.AreEqual(2f, chore.Work, 1e-4f, "no work from across the house");

            game.GoTo(bin);
            float walk = game.House.Distance(game.House.Start, bin.Cell) / ChoreGame.WalkSpeed;
            float t0 = game.Time;
            while (finished == 0 && game.Time < 60f) game.Step(Dt);
            Assert.AreEqual(1, finished);
            Assert.AreEqual(walk + 2f, game.Time - t0, 2 * Dt, "walk there, then two seconds of work");
            Assert.AreEqual(bin.Cell, game.Cell);
        }

        [Test]
        public void MissedDeadlinesMakeAMessAndFiveEndTheDay()
        {
            var game = new ChoreGame(2);
            int missed = 0;
            game.Missed += _ => missed++;
            // Stand still and let everything run out
            while (game.State == ChoreState.Playing && game.Time < 600f) game.Step(Dt);
            Assert.AreEqual(ChoreState.Over, game.State);
            Assert.AreEqual(ChoreGame.MessLimit, game.Mess);
            Assert.AreEqual(ChoreGame.MessLimit, missed);
            Assert.AreEqual(0, game.Done);
        }

        [Test]
        public void ChangingYourMindMidWalkKeepsToTheGrid()
        {
            var game = new ChoreGame(3);
            var sink = game.House.Stations.Find(s => s.Symbol == 'S');
            var bed = game.House.Stations.Find(s => s.Symbol == 'B');
            game.GoTo(sink);
            for (int i = 0; i < 10; i++) game.Step(Dt);
            game.GoTo(bed);
            for (int i = 0; i < 600 && game.Cell != bed.Cell; i++)
            {
                game.Step(Dt);
                var nearest = Vector2Int.RoundToInt(game.Position);
                Assert.IsTrue(game.House.IsFloor(nearest), "always over floor");
                Assert.IsTrue(Mathf.Abs(game.Position.x - Mathf.Round(game.Position.x)) < 1e-4f || Mathf.Abs(game.Position.y - Mathf.Round(game.Position.y)) < 1e-4f, "moving along grid lines");
            }
            Assert.AreEqual(bed.Cell, game.Cell);
        }

        [Test]
        public void TheSameSeedPlaysTheSameDay()
        {
            Assert.AreEqual(Scheduler.Play(4, Policy.LeastSlack), Scheduler.Play(4, Policy.LeastSlack));
        }

        [Test]
        public void PoliciesAreMeasuredAgainstEachOther()
        {
            var total = new float[4];
            var done = new int[4];
            for (int seed = 1; seed <= 12; seed++)
                for (int p = 0; p < 4; p++)
                {
                    var (d, t) = Scheduler.Play(seed, (Policy)p);
                    total[p] += t / 12f;
                    done[p] += d;
                }
            Debug.Log($"Day length / chores: nearest {total[0]:0} s, {done[0] / 12f:0.0}; earliest deadline {total[1]:0} s, {done[1] / 12f:0.0}; least slack {total[2]:0} s, {done[2] / 12f:0.0}; nearest in time {total[3]:0} s, {done[3] / 12f:0.0}");
            // Overloaded, the earliest deadline is the worst choice: it chases chores that are about to be lost.
            // Least walking gets most done, and skipping chores that can no longer be finished helps a little more
            Assert.Greater(done[0], done[1] * 1.5f, "nearest does far more than earliest deadline");
            Assert.Greater(done[2], done[1], "least slack beats earliest deadline");
            Assert.GreaterOrEqual(done[3], done[0], "nearest in time is at least as good as nearest");
        }
    }
}
