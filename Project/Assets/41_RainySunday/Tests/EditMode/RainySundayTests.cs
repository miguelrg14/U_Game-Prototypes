// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace Prototypes.RainySunday.Tests
{
    public class RainySundayTests
    {
        static void Say(string s) => TestContext.WriteLine("RS " + s);

        [Test]
        public void AirBalances()
        {
            var r = new System.Random(1); double worst = 0, ratio = 0;
            var flat = new Flat(); var air = new Air(flat);
            for (int n = 0; n < 200; n++)
            {
                for (int i = 0; i < flat.Openings.Length; i++) flat.Set(i, r.Next(2) == 0);
                float wind = 3f + 7f * (float)r.NextDouble();
                air.Wind = wind; air.Solve(); worst = Math.Max(worst, air.Residual);
                var once = flat.Openings.Select(o => o.Flow).ToArray();
                air.Wind = wind * 2f; air.Solve(); worst = Math.Max(worst, air.Residual);
                for (int i = 0; i < once.Length; i++) if (flat.Openings[i].Speed > 0.2f) ratio = Math.Max(ratio, Math.Abs(flat.Openings[i].Flow / once[i] - 2.0));
            }
            Say($"air residual {worst:e1} m3/s, double wind off by {ratio / 2.0:e1}");
            Assert.Less(worst, 1e-6); Assert.Less(ratio, 0.02);
        }

        [Test]
        public void CrossDraught()
        {
            var flat = new Flat(); var air = new Air(flat) { Wind = 7f };
            float Kids(bool kitchen, bool door) { flat.Set(Flat.WinKids, true); flat.Set(Flat.WinKitchen, kitchen); flat.Set(Flat.DoorKids, door); air.Solve(); return Mathf.Abs(flat.Openings[Flat.WinKids].Flow); }
            float alone = Kids(false, true), across = Kids(true, true), shut = Kids(true, false);
            Say($"air m3/s at 7 m/s: kids window alone {alone:0.000}, kitchen and kids {across:0.000}, kids door shut {shut:0.000}");
            Assert.Greater(across, 30f * alone); Assert.Less(shut, 0.1f * across);

            float Lasts(bool both)
            {
                flat.Set(Flat.DoorKids, true); Kids(both, true); var flame = Flame.All()[1]; flame.Light();
                for (int i = 0; i < 1800; i++) if (flame.Step(air.At(flame.At), Rules.Dt)) return i * Rules.Dt;
                return 60f;
            }
            float two = Lasts(true), one = Lasts(false);
            Say($"kitchen candle: {two:0.0} s with both windows, {one:0} s with one");
            Assert.Less(two, 5f); Assert.GreaterOrEqual(one, 60f);
        }

        static List<List<Vector2>> Shaky(Picture p, System.Random r, float noise)
        {
            float Gauss() => Mathf.Sqrt(-2f * Mathf.Log(1f - (float)r.NextDouble())) * Mathf.Cos(6.2831853f * (float)r.NextDouble());
            float scale = 0.5f + (float)r.NextDouble(); var shift = new Vector2((float)r.NextDouble(), (float)r.NextDouble()) * 0.2f;
            var lines = new List<List<Vector2>>();
            foreach (var s in p.Lines.OrderBy(_ => r.Next()))
            {
                var fine = new List<Vector2>();
                for (int i = 1; i < s.Length; i++)
                {
                    int n = Mathf.Max(1, (int)(Vector2.Distance(s[i - 1], s[i]) / 0.02f));
                    for (int k = i == 1 ? 0 : 1; k <= n; k++) fine.Add((Vector2.Lerp(s[i - 1], s[i], (float)k / n) + new Vector2(Gauss(), Gauss()) * noise) * scale + shift);
                }
                if (r.Next(2) == 0) fine.Reverse();
                lines.Add(fine);
            }
            return lines;
        }

        [Test]
        public void DrawingsAreRecognised()
        {
            var r = new System.Random(3); int right = 0; float sum = 0f, worst = 0f; const int Each = 50;
            for (int p = 0; p < Picture.All.Length; p++)
                for (int n = 0; n < Each; n++)
                {
                    var (picture, score) = Strokes.Judge(Shaky(Picture.All[p], r, 0.015f), p);
                    if (picture == p) right++; sum += score;
                }
            for (int n = 0; n < 100; n++)
            {
                var lines = new List<List<Vector2>>();
                for (int s = 0; s < 2; s++)
                {
                    var l = new List<Vector2>(); var at = new Vector2((float)r.NextDouble(), (float)r.NextDouble());
                    for (int i = 0; i < 8; i++) { l.Add(at); at = new Vector2((float)r.NextDouble(), (float)r.NextDouble()); }
                    lines.Add(l);
                }
                worst = Mathf.Max(worst, Strokes.Judge(lines, n % Picture.All.Length).score);
            }
            int all = Each * Picture.All.Length;
            Say($"drawings recognised {right} of {all}, mean score {sum / all:0.00}, best scribble {worst:0.00}");
            Assert.GreaterOrEqual(right, all * 95 / 100); Assert.Greater(sum / all, 0.7f); Assert.Less(worst, 0.35f);
            Assert.AreEqual(0f, Strokes.Judge(new List<List<Vector2>> { new List<Vector2> { Vector2.zero, new Vector2(0.3f, 0f) } }, 0).score);
        }

        [Test]
        public void GlassesRingTheirNotes()
        {
            var g = new GlassesJob(new System.Random(2));
            for (int i = 0; i < GlassesJob.Count; i++) Assert.Less(Mathf.Abs(1200f * Mathf.Log(GlassesJob.Pitch(g.Target[i]) / GlassesJob.Notes[i], 2f)), 1f);
            float[] levels = { 0f, 0.5425f, 0.7144f, 0.8026f, 0.8835f };
            for (int i = 0; i < 5; i++) Assert.AreEqual(levels[i], g.Target[i], 0.001f);
            for (int i = 1; i <= 100; i++) Assert.LessOrEqual(GlassesJob.Pitch(i / 100f), GlassesJob.Pitch((i - 1) / 100f));
            Assert.Less(Mathf.Abs(1200f * Mathf.Log(GlassesJob.Pitch(0f) / GlassesJob.Pitch(1f), 2f) - 1200f), 1f);
            Assert.IsFalse(g.AllTuned); Assert.Less(Mathf.Abs(g.Cents(0)), 1f, "the first glass is never wrong");
        }

        static Piece Brick(float x) => new Piece { Name = "brick", Shape = new[] { new Vector2(-0.1f, -0.05f), new Vector2(0.1f, -0.05f), new Vector2(0.1f, 0.05f), new Vector2(-0.1f, 0.05f) }, High = 0.05f, Kg = 1f, At = new Vector2(x, 0f) };

        [Test]
        public void TowersStandAsStaticsSays()
        {
            const float L = 0.2f;
            for (int n = 2; n <= 6; n++)
                foreach (float f in new[] { 0.99f, 1.01f })
                {
                    var pile = new List<Piece> { Brick(0f) }; float x = 0f;
                    for (int i = 1; i < n; i++) { x += L / (2f * (n - i)) * f; pile.Add(Brick(x)); }
                    float margin = Statics.Weakest(pile).margin;
                    if (f < 1f) Assert.GreaterOrEqual(margin, 0f, $"{n} bricks"); else Assert.Less(margin, 0f, $"{n} bricks");
                }
            var r = new System.Random(5); float worst = 0f; int stood = 0;
            for (int round = 0; round < 500; round++)
            {
                var all = Piece.All().OrderBy(_ => r.Next()).Take(2 + r.Next(3)).ToList();
                foreach (var p in all) { p.At = new Vector2((float)r.NextDouble() - 0.5f, (float)r.NextDouble() - 0.5f) * 0.09f; p.Turn = r.Next(24) * 15f; }
                var (level, margin) = Statics.Weakest(all);
                float brute = float.MaxValue;
                for (int i = 0; i < all.Count; i++)
                {
                    var contact = i == 0 ? all[0].Outline() : Statics.Overlap(all[i].Outline(), all[i - 1].Outline());
                    if (contact.Count < 3) { brute = -1f; continue; }
                    var sum = Vector2.zero; float kg = 0f; for (int k = i; k < all.Count; k++) { sum += all[k].Centre * all[k].Kg; kg += all[k].Kg; }
                    var c = sum / kg; float least = float.MaxValue;
                    // How far the contact reaches past the weight in each direction
                    for (int a = 0; a < 3600; a++)
                    {
                        var d = new Vector2(Mathf.Cos(a * Mathf.Deg2Rad * 0.1f), Mathf.Sin(a * Mathf.Deg2Rad * 0.1f)); float far = float.MinValue;
                        foreach (var v in contact) far = Mathf.Max(far, Vector2.Dot(d, v - c));
                        least = Mathf.Min(least, far);
                    }
                    brute = Mathf.Min(brute, least);
                }
                Assert.AreEqual(brute >= 0f, margin >= 0f, $"pile {round}: {margin} against {brute}");
                if (margin >= 0f) { stood++; worst = Mathf.Max(worst, Mathf.Abs(margin - brute)); }
            }
            Say($"statics: {stood} of 500 random piles stand, margin off by at most {worst * 1000f:0.00} mm");
            Assert.Less(worst, 0.0005f);
        }

        [Test]
        public void EveryStandIsReachedAndNobodyEndsInAWall()
        {
            var flat = new Flat();
            var stands = new List<Vector2> { Evening.Start, Evening.WallStand, Evening.TubStand, new Vector2(3.3f, 0.9f), new Vector2(8.7f, 3.2f), new Vector2(3.4f, 3.5f) };
            stands.AddRange(Flame.Stands); stands.AddRange(HideJob.Stands);
            foreach (var t in Temper.All) { stands.Add(t.Stand); stands.AddRange(t.Plays); }
            for (int i = 0; i < 3; i++) stands.Add(Child.Station((Task)i));
            var field = flat.Field(Evening.Start);
            foreach (var s in stands) { Assert.IsTrue(flat.Free(s, 0.2f), $"stand {s} is not free"); Assert.Less(field[flat.CellOf(s)], 100f, $"stand {s} is cut off"); }
            int free = 0; for (int i = 0; i < Flat.Across * Flat.Down; i++) if (flat.IsFree(i)) { free++; Assert.Less(field[i], 100f, $"cell {Flat.Centre(i)}"); }

            var r = new System.Random(9); var at = new Vector2[20]; var way = new Vector2[20];
            for (int i = 0; i < 20; i++) at[i] = stands[i];
            flat.Set(Flat.DoorBath, false);
            for (int step = 0; step < 1800; step++)
                for (int i = 0; i < 20; i++)
                {
                    if (step % 30 == 0) way[i] = new Vector2((float)r.NextDouble() - 0.5f, (float)r.NextDouble() - 0.5f).normalized * 3.4f;
                    at[i] = flat.Push(at[i] + way[i] * Rules.Dt, 0.2f);
                    foreach (var s in flat.Walls) Assert.IsFalse(s.Holds(at[i]), $"in a wall at {at[i]}");
                    foreach (var s in flat.Things) Assert.IsFalse(s.Holds(at[i]), $"in a thing at {at[i]}");
                }
            Say($"flat: {free} free cells, all joined, {stands.Count} stands reached");
        }

        [Test]
        public void SeekingByEarBeatsLuck()
        {
            var flat = new Flat(); var r = new System.Random(11); float ear = 0f, luck = 0f; const int Games = 200;
            for (int g = 0; g < Games; g++)
            {
                var hide = new HideJob(flat, r, false); var me = Evening.Start;
                while (!hide.Done)
                {
                    // A giggle or two on the way to the next place
                    hide.Hear(me); hide.Hear(me); hide.Cues.Clear();
                    int best = 0; float most = -1f;
                    for (int i = 0; i < 9; i++) { float v = hide.Belief[i] / (flat.Walk(me, HideJob.Stands[i]) + 2f); if (v > most) { most = v; best = i; } }
                    me = HideJob.Stands[best]; hide.Look(best);
                }
                ear += hide.Looks;
                var order = Enumerable.Range(0, 9).OrderBy(_ => r.Next()).ToList(); luck += order.IndexOf(hide.Spot) + 1;
            }
            Say($"hide and seek: {ear / Games:0.00} looks by ear, {luck / Games:0.00} by luck");
            Assert.Less(ear / Games, 3.2f); Assert.Greater(luck / Games, 4f);
        }

        static Evening Run(int seed, bool sitter)
        {
            var e = new Evening(seed); var s = sitter ? new Sitter(e, seed) : null;
            while (!e.Over) e.Step(s != null ? s.Think(Rules.Dt) : new Hands { Yaw = 270f }, Rules.Dt);
            return e;
        }

        [Test]
        public void ChildrenMindBeingLeftAlone()
        {
            var e = new Evening(1);
            while (e.Time < 150f) e.Step(new Hands { Yaw = 270f }, Rules.Dt);
            var troubled = e.Log.Where(v => v.What == What.TroubleBegan).Select(v => v.Child).Distinct().ToList();
            Assert.AreEqual(3, troubled.Count, "with nobody helping all three get into trouble");
            Assert.IsFalse(e.Log.Any(v => v.What == What.Asked && v.Time < Rules.NobodyAsks));

            // A promise kept and a promise broken
            float Trust(bool keep)
            {
                var v = new Evening(2);
                while (v.Children[0].Doing != Doing.Ask) v.Step(new Hands { Yaw = 270f }, Rules.Dt);
                var c = v.Children[0]; v.At = c.At + new Vector2(0f, 0.1f);
                v.Step(new Hands { Yaw = v.Yaw, Promise = true }, Rules.Dt);
                Assert.Greater(c.PromiseLeft, 0f);
                for (int i = 0; i < 300; i++) v.Step(new Hands { Yaw = v.Yaw }, Rules.Dt);
                if (keep)
                {
                    // Go to the child and say yes, then to the table and begin
                    var sitter = new Sitter(v, 2);
                    while (!v.Log.Any(x => x.What == What.Kept || x.What == What.Broke)) v.Step(sitter.Think(Rules.Dt), Rules.Dt);
                }
                else while (!v.Log.Any(x => x.What == What.Broke)) v.Step(new Hands { Yaw = 270f }, Rules.Dt);
                return c.Trust;
            }
            float kept = Trust(true), broken = Trust(false);
            Assert.Greater(kept, 0.6f); Assert.Less(broken, 0.6f);

            var p = new Evening(3); var child = p.Children[1]; float last = 9f;
            for (int i = 0; i < 3; i++)
            {
                child.PraiseLeft = 5f; child.LastScore = 0.9f;
                p.Step(new Hands { Yaw = 270f, Praise = true }, Rules.Dt);
                var gain = p.Log.Last(v => v.What == What.Praised).Value;
                Assert.Less(gain, last); last = gain;
            }
            Say($"children: trust {kept:0.00} after a kept promise, {broken:0.00} after a broken one");
        }

        [Test]
        public void TheSitterDoesFarBetterThanNobody()
        {
            var clock = Stopwatch.StartNew(); float sum = 0f, idle = 0f, least = 100f; int jobs = 0, fewest = 99;
            for (int seed = 1; seed <= 10; seed++)
            {
                var r = Run(seed, true).Judge(); var i = Run(seed, false).Judge();
                sum += r.Score; idle += i.Score; least = Mathf.Min(least, r.Score); jobs += r.Finished; fewest = Mathf.Min(fewest, r.Finished);
                Say($"seed {seed}: sitter {r.Score:0.0} ({r.Finished} jobs, {r.Stars} stars), idle {i.Score:0.0}");
            }
            Say($"sitter mean {sum / 10f:0.0}, worst {least:0.0}, jobs {jobs / 10f:0.0}, idle mean {idle / 10f:0.0}, {clock.ElapsedMilliseconds} ms");
            Assert.GreaterOrEqual(sum / 10f, 65f); Assert.GreaterOrEqual(least, 50f); Assert.GreaterOrEqual(fewest, 6); Assert.GreaterOrEqual((sum - idle) / 10f, 25f);
        }

        [Test]
        public void TheLetterTellsOnlyWhatHappened()
        {
            var kinds = new HashSet<What>(); int lines = 0;
            for (int n = 0; n < 50; n++)
            {
                // Evenings of every sort: helped all the way, helped now and then, and not at all
                var e = new Evening(100 + n); var s = new Sitter(e, n);
                int part = n % 5;
                while (!e.Over) e.Step(part == 0 ? s.Think(Rules.Dt) : part == 1 && (int)(e.Time / 40f) % 2 == 0 ? s.Think(Rules.Dt) : new Hands { Yaw = 270f }, Rules.Dt);
                var letter = Letter.Write(e); var again = Letter.Write(e);
                Assert.That(letter.Count, Is.InRange(6, 9));
                CollectionAssert.AreEqual(letter.Select(l => l.Text).ToArray(), again.Select(l => l.Text).ToArray());
                foreach (var line in letter)
                {
                    lines++;
                    Assert.IsNotEmpty(line.From, line.Text);
                    var from = line.From.Select(i => { Assert.That(i, Is.InRange(0, e.Log.Count - 1)); return e.Log[i]; }).ToList();
                    foreach (var v in from) { kinds.Add(v.What); if (line.Child >= 0 && v.Child >= 0) Assert.AreEqual(line.Child, v.Child, line.Text); }
                    // Every number can be counted again from the events of the line
                    var counted = new HashSet<string>();
                    string I(float x) => Mathf.RoundToInt(x).ToString(CultureInfo.InvariantCulture);
                    foreach (var a in from)
                    {
                        counted.Add(I(a.Count)); counted.Add(I(a.Value * 100f));
                        foreach (var b in from) counted.Add(I(a.Time - b.Time));
                        if (a.What == What.Found) counted.Add(I(a.Value));
                        if (a.What == What.Cut) { int m = (int)(960f + a.Time / 3f); counted.Add((m / 60).ToString()); counted.Add((m % 60).ToString("00")); }
                    }
                    counted.Add(I(from.Count(v => v.What == What.Blown))); counted.Add(I(from.Count(v => v.What == What.Scared)));
                    counted.Add(I(from.Count(v => v.What == What.Kept))); counted.Add(I(from.Count(v => v.What == What.Kept || v.What == What.Broke)));
                    // A horse has four legs and one tail, and a minute sixty seconds
                    if (line.Text.Contains("horse")) { counted.Add("4"); counted.Add("1"); }
                    if (line.Text.Contains("minute")) { counted.Add("60"); counted.Add("1"); }
                    if (line.Text.Contains("half too few") || line.Text.Contains("kept and made") || line.Text.Contains("kept, 1")) counted.Add("1");
                    if (line.Text.Contains("out of 100")) counted.Add("100");
                    foreach (Match m in Regex.Matches(line.Text, @"\d+")) Assert.IsTrue(counted.Contains(m.Value), $"{m.Value} in \"{line.Text}\" (evening {n})");
                    if (line.Text.Contains("out of 100")) Assert.IsTrue(from.Any(v => v.What == What.Finished), line.Text);
                    if (line.Text.Contains("horse has") || line.Text.Contains("wall has a horse")) Assert.IsTrue(e.Log.Any(v => v.What == What.TroubleDone && v.Child == 1), line.Text);
                }
            }
            Say($"letters: {lines} lines checked, kinds {string.Join(" ", kinds)}");
        }
    }
}
