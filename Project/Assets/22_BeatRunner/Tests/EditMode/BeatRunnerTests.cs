// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Prototypes.BeatRunner.Tests
{
    public class BeatRunnerTests
    {
        [Test]
        public void TheFftMatchesAPlainDft()
        {
            var random = new Random(1);
            int n = 64;
            var re = new float[n];
            var im = new float[n];
            for (int i = 0; i < n; i++) re[i] = (float)random.NextDouble() - 0.5f;
            var x = (float[])re.Clone();
            Fft.Transform(re, im);
            for (int k = 0; k < n; k++)
            {
                double sr = 0, si = 0;
                for (int i = 0; i < n; i++)
                {
                    sr += x[i] * Math.Cos(-2 * Math.PI * k * i / n);
                    si += x[i] * Math.Sin(-2 * Math.PI * k * i / n);
                }
                Assert.AreEqual(sr, re[k], 1e-4);
                Assert.AreEqual(si, im[k], 1e-4);
            }
        }

        [Test]
        public void ClicksAreFoundWhereTheyAre()
        {
            var x = new float[Analysis.Rate * 6];
            var times = new List<float>();
            for (float t = 0.5f; t < 5.5f; t += 0.5f)
            {
                times.Add(t);
                int at = (int)(t * Analysis.Rate);
                for (int i = 0; i < 400; i++) x[at + i] = (float)Math.Sin(i * 0.3) * (float)Math.Exp(-i / 80.0);
            }
            var a = Analysis.Run(x, Analysis.Rate);
            var found = a.Onsets.Where(o => o.Band == 0).Select(o => o.Time).ToList();
            foreach (float t in times)
                Assert.That(found.Min(f => Math.Abs(f - t)), Is.LessThan(0.03f), $"click at {t}");
            Assert.LessOrEqual(found.Count, times.Count + 1, "no echoes counted as clicks");
        }

        [Test]
        public void ResamplingKeepsTheLength()
        {
            var x = new float[44100];
            Assert.AreEqual(22050, Analysis.Resample(x, 44100).Length);
            Assert.AreEqual(22050, Analysis.Resample(new float[48000], 48000).Length);
        }

        [TestCase(120f)]
        [TestCase(96f)]
        [TestCase(140f)]
        public void TheTempoOfAKnownTrackIsFound(float bpm)
        {
            var x = Synth.Track(bpm, 16, 3);
            var a = Analysis.Run(x, Analysis.Rate);
            Assert.AreEqual(bpm, a.Bpm, 2f);
            // The grid should land on the kicks, which sit on every beat from time zero
            Assert.Less(a.GridDistance(0f + 4 * 60f / bpm), 0.04f, $"offset {a.Offset}");
        }

        [Test]
        public void KicksShowInTheLowBand()
        {
            float bpm = 120f;
            var a = Analysis.Run(Synth.Track(bpm, 8, 5), Analysis.Rate);
            var lows = a.Onsets.Where(o => o.Band == 1 && o.Strength > 0.3f).ToList();
            Assert.Greater(lows.Count, 20);
            int onBeat = lows.Count(o => a.GridDistance(o.Time) < 0.05f);
            Assert.Greater(onBeat, lows.Count * 0.8f, $"{onBeat} of {lows.Count} on the beat");
        }

        static Chart Course(int seed, float bpm = 124f) => Chart.Build(Analysis.Run(Synth.Track(bpm, 24, seed), Analysis.Rate), seed);

        [Test]
        public void TheCourseIsReadable()
        {
            var c = Course(7);
            var obstacles = c.Notes.Where(n => n.Kind != NoteKind.Orb).ToList();
            Assert.Greater(obstacles.Count, 15);
            Assert.Greater(c.Notes.Count(n => n.Kind == NoteKind.Orb), 30);
            for (int i = 1; i < obstacles.Count; i++)
                Assert.GreaterOrEqual(obstacles[i].Time - obstacles[i - 1].Time, Chart.ObstacleGap - 1e-3f);
            foreach (var o in c.Notes.Where(n => n.Kind == NoteKind.Orb))
                Assert.IsFalse(obstacles.Any(b => Math.Abs(b.Time - o.Time) < Chart.OrbGap - 1e-3f), "an orb right on an obstacle");
            Assert.IsTrue(c.Notes.All(n => n.Time > 2f && n.Time < c.Duration));
        }

        [Test]
        public void HurdlesNeedAJumpAndBarsASlide()
        {
            var c = new Chart();
            c.Notes.Add(new Note { Time = 1f, Lane = 1, Kind = NoteKind.Hurdle });
            c.Notes.Add(new Note { Time = 2f, Lane = 1, Kind = NoteKind.Bar });
            c.Notes.Add(new Note { Time = 3f, Lane = 1, Kind = NoteKind.Hurdle });
            c.Notes.Add(new Note { Time = 4f, Lane = 2, Kind = NoteKind.Orb });
            var r = new Runner();
            var j = new List<Judgement>();
            r.Jump(0.8f);
            r.Advance(c, 1.5f, j);
            r.Jump(1.85f); // a jump does not pass under a bar
            r.Advance(c, 2.5f, j);
            r.Move(-1); // or step out of the lane
            r.Advance(c, 3.5f, j);
            r.Move(2);
            r.Advance(c, 4.5f, j);
            Assert.AreEqual(1, r.Hits);
            Assert.AreEqual(1, r.Orbs);
            Assert.IsTrue(r.Done(c));
        }

        [Test]
        public void TheBotRunsACourseCleanly()
        {
            foreach (int seed in new[] { 1, 2, 3 })
            {
                var c = Course(seed, 110f + seed * 12f);
                var r = new Runner();
                var bot = new Bot();
                var j = new List<Judgement>();
                for (float t = 0f; t < c.Duration; t += 1f / 60f)
                {
                    bot.Act(r, c, t);
                    r.Advance(c, t, j);
                }
                Assert.AreEqual(0, r.Hits, $"seed {seed}");
                Assert.GreaterOrEqual(r.Orbs, r.OrbsSeen * 0.9f, $"seed {seed}: {r.Orbs} of {r.OrbsSeen} orbs");
            }
        }

        [Test]
        public void TheSynthIsDeterministic()
        {
            var a = Synth.Track(120f, 2, 9);
            var b = Synth.Track(120f, 2, 9);
            Assert.AreEqual(a, b);
            Assert.LessOrEqual(a.Max(Math.Abs), 0.9001f);
        }
    }
}
