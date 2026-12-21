// Miguel Rodríguez Gallego
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Prototypes.Brawler.Tests
{
    public class BrawlerTests
    {
        static Match Close(float gap)
        {
            var m = new Match();
            m.F[0].X = -gap / 2f;
            m.F[1].X = gap / 2f;
            return m;
        }

        /// <summary> Runs frames with fixed pads, the first frame's buttons pressed once </summary>
        static List<FightEvent> Run(Match m, Pad a, Pad b, int frames)
        {
            var events = new List<FightEvent>();
            for (int i = 0; i < frames; i++)
            {
                var pa = a;
                var pb = b;
                if (i > 0) pa.Light = pa.Heavy = pa.Kick = pb.Light = pb.Heavy = pb.Kick = false;
                m.Step(pa, i == 0 ? b : pb);
                events.AddRange(m.Events);
            }
            return events;
        }

        [Test]
        public void AJabLandsInRangeAndWhiffsOutOfIt()
        {
            var m = Close(1.2f);
            var ev = Run(m, new Pad(0, 0, light: true), new Pad(), 20);
            Assert.IsTrue(ev.Any(e => e.Kind == "hit"));
            Assert.AreEqual(95, m.F[1].Hp);
            m = Close(2.5f);
            ev = Run(m, new Pad(0, 0, light: true), new Pad(), 20);
            Assert.IsFalse(ev.Any(e => e.Kind == "hit"));
        }

        [Test]
        public void HoldingBackGuardsAndCrouchingDucksAJab()
        {
            var m = Close(1.2f);
            var ev = Run(m, new Pad(0, 0, light: true), new Pad(1, 0), 20); // the right fighter's back is to the right
            Assert.IsTrue(ev.Any(e => e.Kind == "block"));
            Assert.AreEqual(100, m.F[1].Hp);
            m = Close(1.2f);
            ev = Run(m, new Pad(0, 0, light: true), new Pad(0, -1), 20);
            Assert.IsFalse(ev.Any(e => e.Kind == "hit" || e.Kind == "block"), "a standing jab passes over a crouching body");
        }

        [Test]
        public void LowsMustBeGuardedCrouchingAndOverheadsStanding()
        {
            var m = Close(1.4f);
            Run(m, new Pad(0, -1, kick: true), new Pad(1, 0), 30);
            Assert.Less(m.F[1].Hp, 100, "a sweep beats a standing guard");
            Assert.AreEqual(Act.Knockdown, m.F[1].Act);
            m = Close(1.4f);
            Run(m, new Pad(0, -1, kick: true), new Pad(1, -1), 30);
            Assert.AreEqual(100, m.F[1].Hp, "a crouching guard stops it");
            Assert.IsTrue(Match.Blocks(new Fighter { Pad = new Pad(1, 0) }, Height.Overhead, 1));
            Assert.IsFalse(Match.Blocks(new Fighter { Pad = new Pad(1, -1) }, Height.Overhead, 1));
        }

        [Test]
        public void MotionsAreReadRelativeToFacing()
        {
            var f = new Fighter { Facing = -1 };
            foreach (var p in new[] { new Pad(0, -1), new Pad(-1, -1), new Pad(-1, 0) }) f.History.Add(p);
            Assert.IsTrue(f.Motion(2, 3, 6), "down, down-left, left is a forward motion when facing left");
            f.Facing = 1;
            Assert.IsFalse(f.Motion(2, 3, 6));
        }

        [Test]
        public void TheBoltMotionThrowsABoltAndTheRisingMotionRises()
        {
            var m = Close(5f);
            foreach (var p in new[] { new Pad(0, -1), new Pad(1, -1), new Pad(1, 0, light: true) }) m.Step(p, new Pad());
            Assert.AreSame(Move.Bolt, m.F[0].Move);
            for (int i = 0; i < 12; i++) m.Step(new Pad(), new Pad());
            Assert.AreEqual(1, m.Bolts.Count);

            m = Close(5f);
            foreach (var p in new[] { new Pad(1, 0), new Pad(0, -1), new Pad(1, -1, heavy: true) }) m.Step(p, new Pad());
            Assert.AreSame(Move.Rising, m.F[0].Move);
            for (int i = 0; i < 6; i++) m.Step(new Pad(), new Pad());
            Assert.Greater(m.F[0].Y, 0f);
            Assert.Greater(m.F[0].Invulnerable, 0, "the start of the rising strike cannot be hit");
        }

        [Test]
        public void AJabThatLandsCancelsIntoAStrongPunch()
        {
            var m = Close(1.1f);
            m.Step(new Pad(0, 0, light: true), new Pad());
            int frames = 0;
            while (m.Events.All(e => e.Kind != "hit") && frames++ < 20) m.Step(new Pad(), new Pad());
            // During the hit freeze the heavy press is buffered, then cancels the jab's recovery
            m.Step(new Pad(0, 0, heavy: true), new Pad());
            for (int i = 0; i < 30; i++) m.Step(new Pad(), new Pad());
            Assert.AreEqual(100 - 5 - 10, m.F[1].Hp, "both hits landed");
        }

        [Test]
        public void LongCombosDoLessPerHit()
        {
            var m = new Match();
            var d = m.F[1];
            d.Combo = 5;
            d.Act = Act.Hitstun;
            d.Stun = 40; // still reeling from the earlier hits
            m.F[0].X = d.X - 1.1f;
            m.Step(new Pad(0, 0, heavy: true), new Pad());
            for (int i = 0; i < 20; i++) m.Step(new Pad(), new Pad());
            Assert.AreEqual(100 - 5, d.Hp, "the sixth hit is scaled to 52 percent: 10 becomes 5");
        }

        [Test]
        public void BodiesPushApartAndStayOnStage()
        {
            var m = Close(0.2f);
            m.Step(new Pad(), new Pad());
            Assert.GreaterOrEqual(m.F[1].X - m.F[0].X, Fighter.Width - 0.001f);
            m.F[0].X = -Match.StageHalf;
            m.F[1].X = -Match.StageHalf + 0.3f;
            m.Step(new Pad(), new Pad());
            Assert.GreaterOrEqual(m.F[0].X, -Match.StageHalf);
            Assert.GreaterOrEqual(m.F[1].X - m.F[0].X, Fighter.Width - 0.01f);
        }

        [Test]
        public void AKnockoutWinsTheRoundAndTwoWinTheMatch()
        {
            var m = Close(1.2f);
            m.F[1].Hp = 3;
            Run(m, new Pad(0, 0, light: true), new Pad(), 130);
            Assert.AreEqual(1, m.Wins[0]);
            Assert.AreEqual(2, m.Round);
            Assert.AreEqual(100, m.F[1].Hp, "the next round starts fresh");
            m.F[0].X = -0.6f;
            m.F[1].X = 0.6f;
            m.F[1].Hp = 3;
            Run(m, new Pad(0, 0, light: true), new Pad(), 130);
            Assert.AreEqual(0, m.MatchWinner);
        }

        [Test]
        public void TheTimerGoesToWhoeverHasMoreHealth()
        {
            var m = new Match();
            m.F[0].Hp = 40;
            for (int i = 0; i < Match.RoundFrames + 5; i++) m.Step(new Pad(), new Pad());
            Assert.AreEqual(1, m.Wins[1]);
        }

        static int Brawl(int seed, float skillA, float skillB, int frames = 60 * 60 * 4)
        {
            var m = new Match();
            var a = new Brain(seed, skillA);
            var b = new Brain(seed + 1000, skillB);
            for (int i = 0; i < frames && !m.Over; i++) m.Step(a.Think(m, 0), b.Think(m, 1));
            return m.MatchWinner;
        }

        [Test]
        public void MatchesAreDeterministic()
        {
            Assert.AreEqual(Brawl(3, 0.6f, 0.6f), Brawl(3, 0.6f, 0.6f));
        }

        [Test]
        public void SkillWins()
        {
            int wins = 0, games = 10;
            for (int s = 0; s < games; s++)
            {
                bool first = s % 2 == 0;
                int w = first ? Brawl(s, 0.9f, 0.15f) : Brawl(s, 0.15f, 0.9f);
                if (w == (first ? 0 : 1)) wins++;
            }
            Assert.GreaterOrEqual(wins, 8, $"the skilled brain won {wins} of {games}");
        }

        [Test]
        public void TheBrainAvoidsMostJabsAtHighSkill()
        {
            var m = Close(1.2f);
            var brain = new Brain(7, 1f);
            int hits = 0, blocks = 0;
            for (int i = 0; i < 60 * 20; i++)
            {
                // A jab every 40 frames from a fighter that does nothing else
                var pad = i % 40 == 0 ? new Pad(0, 0, light: true) : new Pad();
                m.F[0].X = m.F[1].X - 1.2f;
                m.Step(pad, brain.Think(m, 1));
                hits += m.Events.Count(e => e.Kind == "hit" && e.Attacker == 0);
                blocks += m.Events.Count(e => e.Kind == "block" && e.Attacker == 0);
                m.F[1].Hp = 100;
            }
            // Thirty jabs thrown; a crouching guard makes standing jabs miss outright, which counts as not being hit
            Assert.LessOrEqual(hits, 8, $"{blocks} guarded, {hits} taken of 30");
        }
    }
}
