// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using NUnit.Framework;
using Prototypes.Shared;
using UnityEngine;

namespace Prototypes.LongWayRound.Tests
{
    public class LongWayRoundTests
    {
        static Planet planet;
        static Planet Ball => planet ?? (planet = new Planet());

        [Test]
        public void GroundIsLevelInItsOwnGravity()
        {
            var smooth = new Planet(7, 0f); var r = new System.Random(1);
            float worst = 0f, low = 1e9f, high = 0f, weak = 1e9f, strong = 0f;
            for (int i = 0; i < 500; i++)
            {
                var d = Planet.Somewhere(r);
                var n = smooth.Normal(d); var up = smooth.Up(smooth.On(d));
                worst = Mathf.Max(worst, Mathf.Acos(Mathf.Min(1f, Vector3.Dot(n, up))) * Mathf.Rad2Deg);
                float radius = Ball.Radius(d), g = Ball.Gravity(Ball.On(d)).magnitude;
                low = Mathf.Min(low, radius); high = Mathf.Max(high, radius); weak = Mathf.Min(weak, g); strong = Mathf.Max(strong, g);
            }
            Console.WriteLine($"tilt {worst} radius {low}..{high} gravity {weak}..{strong}");
            Assert.That(worst, Is.LessThan(1.5f));
            Assert.That(low, Is.GreaterThan(10f)); Assert.That(high, Is.LessThan(13.4f));
            Assert.That(weak, Is.GreaterThan(6.5f)); Assert.That(strong, Is.LessThan(11.3f));
        }

        [Test]
        public void OrbitsKeepTheirEnergy()
        {
            var r = new System.Random(3); double worst = 0;
            for (int i = 0; i < 100; i++)
            {
                var d = Planet.Somewhere(r); var p = Ball.On(d, 1.4f);
                var v = Vector3.Cross(d, Planet.Somewhere(r)).normalized * (9f + 3f * (float)r.NextDouble());
                var a = Ball.Gravity(p); double start = Energy(p, v);
                for (int k = 0; k < 1200 && p.sqrMagnitude > 64f; k++)
                {
                    Orbit.Step(Ball, ref p, ref v, ref a, Orbit.Dt);
                    worst = Math.Max(worst, Math.Abs(Energy(p, v) - start) / Math.Abs(start));
                }
            }
            Console.WriteLine($"drift {worst}");
            Assert.That(worst, Is.LessThan(2e-4));
        }

        static double Energy(Vector3 p, Vector3 v)
        {
            double e = 0.5 * ((double)v.x * v.x + (double)v.y * v.y + (double)v.z * v.z);
            foreach (var m in Ball.Masses)
            {
                double x = (double)m.At.x - p.x, y = (double)m.At.y - p.y, z = (double)m.At.z - p.z;
                e -= m.Mu / Math.Sqrt(x * x + y * y + z * z + (double)m.Soft * m.Soft);
            }
            return e;
        }

        [Test]
        public void ClosedFormHitsOnARoundPlanet()
        {
            var round = new Planet(new[] { new Mass { Mu = 1260 } }, 1, 0f);
            var r = new System.Random(2); var seeds = new Seed[4]; float worst = 0f; int cases = 0;
            for (int i = 0; i < 300; i++)
            {
                var from = Planet.Somewhere(r) * 13.3f; var to = Planet.Somewhere(r) * 12.7f; float speed = 7f + 6f * (float)r.NextDouble();
                int n = Aimer.Seeds(round.Mu, from, to, speed, seeds);
                for (int k = 0; k < n; k++)
                {
                    Vector3 p = from, v = seeds[k].Dir * speed, a = round.Gravity(p), before = p.normalized;
                    float swept = 0f, best = 1e9f, lowest = 1e9f, time = 0f;
                    for (int s = 1; s <= 960 && swept < seeds[k].Sweep + 0.1f; s++)
                    {
                        var last = p;
                        Orbit.Step(round, ref p, ref v, ref a, Orbit.Dt);
                        swept += Vector3.Cross(before, p.normalized).magnitude; before = p.normalized; lowest = Mathf.Min(lowest, p.magnitude);
                        var leg = p - last; float t = Mathf.Clamp01(Vector3.Dot(to - last, leg) / leg.sqrMagnitude);
                        float d = (last + leg * t - to).magnitude;
                        if (d < best) { best = d; time = s * Orbit.Dt; }
                    }
                    if (lowest < 5f || time > 14f || swept < seeds[k].Sweep - 0.05f) continue;
                    worst = Mathf.Max(worst, best); cases++;
                }
            }
            Console.WriteLine($"{cases} cases, worst miss {worst}");
            Assert.That(cases, Is.GreaterThan(200));
            Assert.That(worst, Is.LessThan(0.05f));
        }

        [Test]
        public void PredictionIsTheFlight()
        {
            var r = new System.Random(4); var path = new List<Vector3>(); int compared = 0;
            var w = new World(Ball, 1, World.Levels[0]) { Rest = 1e9f };
            for (int i = 0; i < 50; i++)
            {
                w.Flying.Clear(); w.Needles = 6; w.Cooldown = 0f; w.Health = 5;
                var aim = (Vector3.Cross(w.Up, Planet.Somewhere(r)).normalized + w.Up * (float)r.NextDouble()).normalized;
                int ticks = 1 + r.Next(60);
                for (int k = 0; k < ticks; k++) w.Step(new Orders { Draw = true, Aim = aim });
                float drawn = w.Drawn; var eye = w.Eye;
                Orbit.Predict(Ball, eye, aim.normalized * World.SpeedAt(drawn), 8f, path);
                w.Step(new Orders { Aim = aim });
                var n = w.Flying[0];
                // the step that throws already flies it once
                for (int s = 1; s / 3 < path.Count - 1 && w.Flying.Count > 0 && n.Stuck == 0f && !n.Spent; s++)
                {
                    if (s % 3 == 0) { Assert.AreEqual(path[s / 3].x, n.At.x); Assert.AreEqual(path[s / 3].y, n.At.y); Assert.AreEqual(path[s / 3].z, n.At.z); compared++; }
                    w.Step(new Orders { Aim = aim, Catch = false });
                }
            }
            Assert.That(compared, Is.GreaterThan(1000));
        }

        static readonly float[] Seven = { 7, 8, 9, 10, 11, 12, 13 };

        [Test]
        public void AimerReachesAnywhereShortAndLong()
        {
            var got = new int[2]; long steps = 0; long flights = 0, tried = 0; double missed = 0; int shots = 0;
            var pairs = Pairs(); var guard = new object();
            Threads.For(0, pairs.Count, i =>
            {
                var aim = new Aimer(Ball); var (from, to) = pairs[i];
                for (int k = 0; k < 2; k++)
                {
                    aim.Ask(from, _ => to, Seven, null, k == 0 ? Way.Short : Way.Long);
                    while (!aim.Run(100000)) { }
                    lock (guard)
                    {
                        if (aim.Best.HasValue) { got[k]++; missed += aim.Best.Value.Miss; shots++; }
                        steps += aim.Steps;
                    }
                }
                lock (guard) { flights += aim.AllFlights; tried += aim.Tried; }
            });
            Console.WriteLine($"short {got[0]}% long {got[1]}%, steps an ask {steps / 100}, flights a seed {flights / (double)tried}, miss {missed / shots}");
            Assert.That(got[0], Is.GreaterThan(96)); Assert.That(got[1], Is.GreaterThan(86));
            Assert.That(flights / (double)tried, Is.LessThan(10.0));
            Assert.That(steps / 100, Is.LessThan(50000L));
            Assert.That(missed / shots, Is.LessThan(0.15));
        }

        static List<(Vector3, Vector3)> Pairs()
        {
            var r = new System.Random(5); var list = new List<(Vector3, Vector3)>();
            for (int i = 0; i < 100; i++) list.Add((Ball.On(Planet.Somewhere(r), 1.3f), Ball.On(Planet.Somewhere(r), 0.7f)));
            return list;
        }

        [Test]
        public void AimerIsNeededBecauseThePlanetIsLumpy()
        {
            var aim = new Aimer(Ball); var seeds = new Seed[4]; double miss = 0; int n = 0;
            foreach (var (from, to) in Pairs())
            {
                int k = Aimer.Seeds(Ball.Mu, from, to, 10f, seeds);
                for (int i = 0; i < k; i++)
                {
                    aim.Refine(from, to, 10f, seeds[i], 0, out var shot);
                    if (shot.Miss < 1e8f) { miss += Math.Min(shot.Miss, 30f); n++; }
                }
            }
            Console.WriteLine($"mean miss of the closed form {miss / n}");
            Assert.That(miss / n, Is.GreaterThan(1.5));
        }

        [Test]
        public void ANeedleComesBackRoundThePlanet()
        {
            var r = new System.Random(11); int lap = 0, back = 0; const int places = 100;
            for (int i = 0; i < places; i++)
            {
                var d = Planet.Somewhere(r); var from = Ball.On(d, 1.3f); var h = Vector3.Cross(d, Planet.Somewhere(r)).normalized;
                bool round = false, home = false;
                for (float speed = 10f; speed <= 11.5f && !home; speed += 0.5f)
                    for (int g = 0; g <= 6 && !home; g++)
                    {
                        float pitch = g * 3f * Mathf.Deg2Rad;
                        Vector3 p = from, v = (h * Mathf.Cos(pitch) + d * Mathf.Sin(pitch)) * speed, a = Ball.Gravity(p), before = d;
                        float swept = 0f, close = 1e9f;
                        for (int s = 0; s < 1200 && swept < 2f * Mathf.PI + 0.3f; s++)
                        {
                            Orbit.Step(Ball, ref p, ref v, ref a, Orbit.Dt);
                            swept += Vector3.Cross(before, p.normalized).magnitude; before = p.normalized;
                            if (swept > 5f) close = Mathf.Min(close, (p - from).magnitude);
                            if (Ball.Altitude(p) < 0f) break;
                        }
                        if (swept > 2f * Mathf.PI + 0.25f) { round = true; if (close < 1.2f) home = true; }
                    }
                if (round) lap++;
                if (home) back++;
            }
            Console.WriteLine($"full lap {lap}%, back to the hand {back}%");
            Assert.That(lap, Is.GreaterThan(94)); Assert.That(back, Is.GreaterThan(34));
        }

        static void Pass(World w, Vector3 mark, Vector3 way, float swept = 0f)
        {
            var from = mark - way * 1.6f;
            w.Flying.Add(new Needle { At = from, Velocity = way * 10f, Pull = Ball.Gravity(from), Swept = swept });
            for (int i = 0; i < 24; i++) w.Step(default);
            w.Flying.Clear();
        }

        [Test]
        public void StitchesNeedThreeSides()
        {
            var w = new World(Ball, 1, World.Levels[0]) { Rest = 1e9f, Health = 3 };
            var tear = w.Open(Ball.On(-w.Feet + new Vector3(3f, 0f, 0f)), 1e9f);
            var button = w.Buttons[0]; button.Place = Place.Gone; tear.Inside.Add(button);
            var up = tear.At.normalized; var mark = tear.At + up * 0.8f;
            var east = Vector3.Cross(up, Vector3.up).normalized; var north = Vector3.Cross(up, east);
            for (int i = 0; i < 3; i++) Pass(w, mark, east);
            Assert.AreEqual(1, tear.Stitches.Count, "one side");
            Pass(w, mark, -east);
            Assert.AreEqual(2, tear.Stitches.Count, "short and long from one spot come from opposite sides");
            Assert.AreEqual(1, w.Tears.Count);
            Pass(w, mark, north, 4f);
            Assert.AreEqual(0, w.Tears.Count, "three sides close it");
            Assert.AreEqual(Place.Loose, button.Place);
            Assert.AreEqual(4, w.Health);
            Assert.AreEqual(1, w.LongStitches);
        }

        [Test]
        public void ShellsStopWhatComesFromTheFrontUnlessGold()
        {
            float Health(int from, float swept)
            {
                var w = new World(Ball, 1, World.Levels[0]) { Rest = 1e9f };
                var at = Ball.Walk(w.Feet, w.Facing, 6f);
                var beetle = w.Add(Kind.Beetle, at);
                var up = at.normalized; var front = beetle.Facing; var mark = at + up * 0.5f;
                var way = from == 0 ? -front : from == 1 ? front : (-up * 0.95f - front * 0.3f).normalized;
                Pass(w, mark, way, swept);
                return w.Creatures.Count == 0 ? 0f : beetle.Health;
            }
            Assert.AreEqual(4f, Health(0, 0f), "front");
            Assert.AreEqual(2f, Health(1, 0f), "behind");
            Assert.AreEqual(2f, Health(2, 0f), "from above");
            Assert.AreEqual(0f, Health(0, 4f), "gold goes through, and does four");
        }

        static (bool won, int wave, float time, int longs) Game(int seed, int level, bool throwing)
        {
            var w = new World(Ball, seed, World.Levels[level]); var bot = new Tailor(w) { Throwing = throwing };
            while (!w.Over && w.Time < 1500f) w.Step(bot.Think(12000));
            return (w.Won, w.Wave, w.Time, w.LongStitches);
        }

        [Test, Timeout(300000)]
        public void TheTailorKeepsThePlanet()
        {
            var planetNow = Ball;
            var played = new (bool won, int wave, float time, int longs)[16];
            Threads.For(0, 16, i => played[i] = Game(i < 6 ? i + 1 : i < 12 ? i - 5 : i - 11, i < 6 ? 0 : i < 12 ? 2 : 0, i < 12));
            int calm = 0; float waves = 0f;
            for (int i = 0; i < 16; i++)
            {
                var g = played[i];
                Console.WriteLine($"{(i < 6 ? "calm" : i < 12 ? "storm" : "never throws")}: won {g.won} wave {g.wave} time {g.time:0} long stitches {g.longs}");
                if (i < 6) { if (g.won) calm++; }
                else if (i < 12) waves += g.wave / 6f;
                else { Assert.IsFalse(g.won); Assert.That(g.wave, Is.LessThan(3)); Assert.That(g.time, Is.LessThan(1400f), "it must lose"); }
            }
            Assert.That(calm, Is.GreaterThan(4));
            Assert.That(waves, Is.GreaterThan(3.99f));
        }
    }
}
