// Miguel Rodríguez Gallego
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Prototypes.FiveASide.Tests
{
    public class FiveASideTests
    {
        static readonly Order[] Still = new Order[Match.Side * 2];

        static Match Play(ITeamBrain a, ITeamBrain b, int seed, float length = 120f)
        {
            var m = new Match(seed, length);
            var orders = new Order[Match.Side * 2];
            while (!m.Over)
            {
                a.Think(m, 0, orders);
                b.Think(m, 1, orders);
                m.Step(orders);
            }
            return m;
        }

        /// <summary> Everyone parked in the far corners except those the test places </summary>
        static Match Empty()
        {
            var m = new Match(1);
            foreach (var man in m.Men)
            {
                man.Position = new Vector2(-15f + man.Index * 1.2f, man.Team == 0 ? 11f : -11f);
                man.Velocity = Vector2.zero;
            }
            m.Ball.Owner = null;
            m.Ball.Position = Vector2.zero;
            return m;
        }

        [Test]
        public void TheBallRollsAsPredicted()
        {
            var m = Empty();
            m.Ball.Velocity = new Vector2(9f, 0f);
            var from = m.Ball.Position;
            var v = m.Ball.Velocity;
            for (int i = 0; i < 60; i++) m.Step(Still);
            Assert.Less(Vector2.Distance(Match.BallAt(from, v, 1f), m.Ball.Position), 0.06f);
            Assert.AreEqual(1f, Match.RollTime(9f, 9f - Match.Friction / 2f), 0.001f);
            Assert.IsTrue(float.IsPositiveInfinity(Match.RollTime(5f, 30f)));
        }

        [Test]
        public void BoardsKeepTheBallInAndTheGoalLetsItThrough()
        {
            var m = Empty();
            m.Ball.Position = new Vector2(15f, 6f);
            m.Ball.Velocity = new Vector2(20f, 3f);
            for (int i = 0; i < 60; i++)
            {
                m.Step(Still);
                Assert.LessOrEqual(Mathf.Abs(m.Ball.Position.x), Match.HalfLength);
                Assert.LessOrEqual(Mathf.Abs(m.Ball.Position.y), Match.HalfWidth);
            }
            Assert.AreEqual(0, m.Score[0]);
            m = Empty();
            m.Ball.Position = new Vector2(15f, 1f);
            m.Ball.Velocity = new Vector2(20f, 0f);
            for (int i = 0; i < 60; i++) m.Step(Still);
            Assert.AreEqual(1, m.Score[0]);
            for (int i = 0; i < 120 && m.Pause > 0f; i++) m.Step(Still);
            Assert.AreEqual(1, m.Ball.Owner.Team, "the side that conceded kicks off");
        }

        [Test]
        public void ARivalInTheLaneMakesAPassUnsafe()
        {
            var m = Empty();
            Vector2 from = new Vector2(-5f, 0f), to = new Vector2(7f, 0f);
            float open = m.LaneMargin(0, from, to, 13f);
            m.Get(1, 2).Position = new Vector2(1f, 0.3f);
            float blocked = m.LaneMargin(0, from, to, 13f);
            m.Get(1, 2).Position = new Vector2(1f, 3.4f);
            float near = m.LaneMargin(0, from, to, 13f);
            Assert.Greater(open, 0.4f);
            Assert.Less(blocked, 0f);
            Assert.That(near, Is.InRange(blocked, open));
        }

        [Test]
        public void TheMarginTellsWhoReallyGetsThere()
        {
            // A rival stands at different distances from the lane and runs at the ball: the forecast must match the play
            int right = 0, total = 0;
            for (float away = 0.5f; away < 7f; away += 0.5f)
            {
                var m = Empty();
                var receiver = m.Get(0, 3);
                var rival = m.Get(1, 3);
                receiver.Position = new Vector2(8f, 0f);
                rival.Position = new Vector2(3f, away);
                m.Ball.Position = new Vector2(-4f, 0f);
                m.Ball.Velocity = new Vector2(13f, 0f);
                bool safe = m.LaneMargin(0, m.Ball.Position, receiver.Position, 13f) > 0f;
                var orders = new Order[Match.Side * 2];
                for (int i = 0; i < 200 && m.Ball.Owner == null; i++)
                {
                    orders[Match.Side + 3] = new Order { Move = (m.Intercept(rival).at - rival.Position).normalized };
                    m.Step(orders);
                }
                total++;
                if (safe == (m.Ball.Owner == receiver)) right++;
            }
            TestContext.WriteLine($"{right} of {total} forecasts right");
            Assert.GreaterOrEqual(right, total - 2);
        }

        [Test]
        public void SpaceBelongsToTheNearestTeam()
        {
            var m = Empty();
            m.Get(0, 4).Position = new Vector2(8f, 0f);
            m.Get(1, 4).Position = new Vector2(-2f, 0f);
            Assert.Greater(m.Space(new Vector2(7f, 0f)), 0.8f);
            Assert.Less(m.Space(new Vector2(-1f, 0f)), -0.8f);
            Assert.AreEqual(0f, m.Space(new Vector2(3f, 0f)), 0.05f);
        }

        [Test]
        public void AnOpenGoalIsShotAtAndACoveredOneIsNot()
        {
            var m = Empty();
            var me = m.Get(0, 4);
            me.Position = new Vector2(12f, 0f);
            m.Ball.Owner = me;
            var brain = new TeamBrain(1);
            brain.Weigh(m, me);
            Assert.AreEqual("shoot", brain.Choice.Kind);
            // A wall of rivals in front and the keeper home
            m.Get(1, 0).Position = new Vector2(18.8f, 0f);
            for (int i = 1; i < 4; i++) m.Get(1, i).Position = new Vector2(14f, (i - 2) * 0.9f);
            brain.Weigh(m, me);
            Assert.AreNotEqual("shoot", brain.Choice.Kind);
        }

        [Test]
        public void TacklesNeedTheBallInReachAndCostTimeWhenTheyFail()
        {
            var m = Empty();
            var owner = m.Get(0, 4);
            var rival = m.Get(1, 4);
            owner.Position = Vector2.zero;
            owner.Face = Vector2.right;
            m.Ball.Owner = owner;
            m.Ball.Position = new Vector2(0.55f, 0f);
            rival.Position = new Vector2(3f, 0f);
            var orders = new Order[Match.Side * 2];
            orders[Match.Side + 4].Tackle = true;
            m.Step(orders);
            Assert.AreEqual(owner, m.Ball.Owner);
            Assert.Greater(rival.Stun, 0f);
        }

        [Test]
        public void TheTeamBeatsTheSwarm()
        {
            int goals = 0, against = 0, wins = 0;
            for (int seed = 1; seed <= 8; seed++)
            {
                var m = Play(new TeamBrain(seed), new SwarmBrain(), seed);
                goals += m.Score[0];
                against += m.Score[1];
                if (m.Score[0] > m.Score[1]) wins++;
            }
            TestContext.WriteLine($"swarm: {goals} to {against}, won {wins} of 8");
            Assert.GreaterOrEqual(wins, 7);
            Assert.Greater(goals, against * 2);
        }

        [Test]
        public void EvenGamesLookLikeFootball()
        {
            int goals = 0, shots = 0, saves = 0, passes = 0, completed = 0, tackles = 0, left = 0, right = 0;
            const int games = 12;
            for (int seed = 1; seed <= games; seed++)
            {
                var m = Play(new TeamBrain(seed), new TeamBrain(seed + 40), seed);
                goals += m.Score.Sum();
                shots += m.Shots.Sum();
                saves += m.Saves.Sum();
                passes += m.Passes.Sum();
                completed += m.Completed.Sum();
                tackles += m.Tackles.Sum();
                left += m.Score[0];
                right += m.Score[1];
            }
            float n = games;
            TestContext.WriteLine($"even: {goals / n:0.0} goals, {shots / n:0.0} shots, {saves / n:0.0} saves, {passes / n:0.0} passes, {100f * completed / passes:0}% completed, {tackles / n:0.0} tackles; left {left} right {right}");
            Assert.That(goals / n, Is.InRange(1.5f, 12f));
            Assert.That(100f * completed / passes, Is.InRange(55f, 95f));
            Assert.Greater(saves / n, 1f);
            Assert.Greater(passes / n, 15f);
            Assert.Less(Mathf.Abs(left - right), goals * 0.45f);
        }

        [Test]
        public void TheSameSeedPlaysTheSameMatch()
        {
            var a = Play(new TeamBrain(3), new TeamBrain(4), 5, 40f);
            var b = Play(new TeamBrain(3), new TeamBrain(4), 5, 40f);
            Assert.AreEqual(a.Ball.Position, b.Ball.Position);
            CollectionAssert.AreEqual(a.Passes, b.Passes);
        }
    }
}
