// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Prototypes.LongWayRound
{
    public struct Shot { public Vector3 Dir, Arrival; public float Speed, Time, Miss; public bool Long; }
    public struct Seed { public Vector3 Dir; public float Sweep; public bool Long; }
    public enum Way { Any, Short, Long }

    /// <summary>
    ///     How to throw from here to there: a first guess in closed form, as if the planet were a point, then Newton's method
    ///     on real flights through the lumpy field. The work is sliced, a few thousand steps at a time
    /// </summary>
    public sealed class Aimer
    {
        const float Coarse = 1f / 30f, Longest = 16f;
        readonly Planet w;
        IEnumerator<bool> job;
        public Shot? Best;
        public int Steps, Flights, Rounds = 4;
        /// <summary> Counters over every ask, for the statistics </summary>
        public long AllSteps, AllFlights, Tried, Converged;

        public Aimer(Planet planet) => w = planet;

        /// <summary> Up to two throws each way round that would hit on a round planet with all its mass in the middle </summary>
        public static int Seeds(float mu, Vector3 from, Vector3 to, float speed, Seed[] into)
        {
            float r1 = from.magnitude, r2 = to.magnitude;
            var u = from / r1;
            float c = Mathf.Clamp(Vector3.Dot(from, to) / r1 / r2, -1f, 1f), near = Mathf.Acos(c);
            var side = to - u * Vector3.Dot(to, u);
            if (side.sqrMagnitude < 1e-8f) side = Vector3.Cross(u, Mathf.Abs(u.y) < 0.9f ? Vector3.up : Vector3.right);
            side = side.normalized;
            float lambda = r1 * speed * speed / mu; int n = 0;
            for (int way = 0; way < 2; way++)
            {
                float sweep = way == 1 ? 2f * Mathf.PI - near : near;
                var h = way == 1 ? -side : side;
                float a = (1f - Mathf.Cos(sweep)) / lambda, b = -Mathf.Sin(sweep), k = a + Mathf.Cos(sweep) - r1 / r2, root = b * b - 4f * a * k;
                if (root < 0f || a < 1e-6f) continue;
                for (int s = -1; s <= 1; s += 2)
                {
                    float pitch = Mathf.Atan((-b + s * Mathf.Sqrt(root)) / (2f * a));
                    if (Mathf.Abs(pitch) > 80f * Mathf.Deg2Rad) continue;
                    into[n++] = new Seed { Dir = h * Mathf.Cos(pitch) + u * Mathf.Sin(pitch), Sweep = sweep, Long = way == 1 };
                }
            }
            return n;
        }

        struct Pass { public float Miss, Near, Time; public Vector3 Off, Along; public bool Found; }

        /// <summary> One flight, watching for the closest pass once it has swept nearly as far as asked </summary>
        Pass Fly(Vector3 p, Vector3 v, Vector3 to, float sweep, float dt, bool ground)
        {
            var a = w.Gravity(p); var before = p.normalized;
            float swept = 0f, best = 1e18f, top = w.Highest * w.Highest; var pass = new Pass { Miss = 1e9f };
            Vector3 at = default, speed = default; float time = 0f;
            int n = (int)(Longest / dt), i = 1;
            for (; i <= n; i++)
            {
                Orbit.Step(w, ref p, ref v, ref a, dt);
                float r2 = p.sqrMagnitude, inv = 1f / (float)Math.Sqrt(r2);
                float ux = p.x * inv, uy = p.y * inv, uz = p.z * inv;
                float cx = before.y * uz - before.z * uy, cy = before.z * ux - before.x * uz, cz = before.x * uy - before.y * ux;
                swept += (float)Math.Sqrt(cx * cx + cy * cy + cz * cz);
                before.x = ux; before.y = uy; before.z = uz;
                if (ground && r2 < top && w.Altitude(p) < 0f) break;
                if (swept > sweep - 0.6f)
                {
                    float dx = p.x - to.x, dy = p.y - to.y, dz = p.z - to.z, d = dx * dx + dy * dy + dz * dz;
                    if (d < best) { best = d; at = p; speed = v; time = i * dt; }
                    if (swept > sweep + 0.35f) break;
                }
            }
            int done = Math.Min(i, n); Steps += done; AllSteps += done; Flights++; AllFlights++;
            if (best > 1e17f) return pass;
            var off = at - to; var along = speed.normalized; float ahead = Vector3.Dot(off, along);
            pass.Off = off - along * ahead; pass.Miss = pass.Off.magnitude; pass.Near = Mathf.Sqrt(best); pass.Along = along;
            pass.Time = time - ahead / speed.magnitude; pass.Found = true;
            return pass;
        }

        /// <summary> Newton on the two angles of the throw, a flight at a time </summary>
        IEnumerable<bool> Newton(Vector3 from, Vector3 to, float speed, Seed s, int rounds, Shot[] result)
        {
            var d = s.Dir; var u = from.normalized;
            var r = Fly(from, d * speed, to, s.Sweep, Coarse, false); yield return false;
            for (int k = 0; k < rounds && r.Miss > 0.05f && r.Found; k++)
            {
                var side = Vector3.Cross(u, d).normalized; var over = Vector3.Cross(d, side);
                const float e = 1e-3f;
                var a = Fly(from, (d + side * e).normalized * speed, to, s.Sweep, Coarse, false); yield return false;
                var b = Fly(from, (d + over * e).normalized * speed, to, s.Sweep, Coarse, false); yield return false;
                if (!a.Found || !b.Found) break;
                var x = Vector3.Cross(r.Along, Mathf.Abs(r.Along.y) < 0.9f ? Vector3.up : Vector3.right).normalized; var y = Vector3.Cross(r.Along, x);
                float f0 = Vector3.Dot(r.Off, x), f1 = Vector3.Dot(r.Off, y);
                float j0 = (Vector3.Dot(a.Off, x) - f0) / e, j1 = (Vector3.Dot(b.Off, x) - f0) / e, j2 = (Vector3.Dot(a.Off, y) - f1) / e, j3 = (Vector3.Dot(b.Off, y) - f1) / e;
                float det = j0 * j3 - j1 * j2;
                if (Mathf.Abs(det) < 1e-6f) break;
                float da = -(j3 * f0 - j1 * f1) / det, db = -(j0 * f1 - j2 * f0) / det;
                float cut = Mathf.Min(1f, 0.25f / Mathf.Max(1e-9f, Mathf.Sqrt(da * da + db * db)));
                bool better = false;
                for (float h = 1f; h > 0.1f && !better; h /= 2f)
                {
                    var nd = (d + side * (da * cut * h) + over * (db * cut * h)).normalized;
                    var next = Fly(from, nd * speed, to, s.Sweep, Coarse, false); yield return false;
                    if (next.Miss < r.Miss) { d = nd; r = next; better = true; }
                }
                if (!better) break;
            }
            result[0] = new Shot { Dir = d, Speed = speed, Time = r.Time, Miss = r.Miss, Long = s.Long, Arrival = r.Along };
        }

        public bool Refine(Vector3 from, Vector3 to, float speed, Seed s, int rounds, out Shot shot)
        {
            var result = new Shot[1];
            foreach (var _ in Newton(from, to, speed, s, rounds, result)) { }
            shot = result[0];
            return shot.Miss <= 0.3f;
        }

        /// <summary> The same throw flown finely with the ground there </summary>
        public bool Clear(Vector3 from, Vector3 to, in Shot s, float reach)
        {
            float sweep = Planet.Angle(from, to); if (s.Long) sweep = 2f * Mathf.PI - sweep;
            var p = Fly(from, s.Dir * s.Speed, to, sweep, Orbit.Dt, true);
            return p.Found && p.Near < reach;
        }

        /// <summary> Start looking. delay(speed) is how long the draw takes, so that a moving target is met where it will be </summary>
        public void Ask(Vector3 from, Func<float, Vector3> targetAt, float[] speeds, Func<Shot, bool> wanted = null, Way way = Way.Any, Func<float, float> delay = null)
        {
            Best = null; Steps = Flights = 0;
            job = Search(from, targetAt, speeds, wanted, way, delay).GetEnumerator();
        }

        public bool Busy => job != null;
        public void Drop() { job = null; }

        /// <summary> Work for about that many integrator steps; true when there is nothing left to do </summary>
        public bool Run(int maxSteps)
        {
            if (job == null) return true;
            int stop = Steps + maxSteps;
            while (Steps < stop)
                if (!job.MoveNext()) { job = null; return true; }
            return false;
        }

        IEnumerable<bool> Search(Vector3 from, Func<float, Vector3> targetAt, float[] speeds, Func<Shot, bool> wanted, Way way, Func<float, float> delay)
        {
            var seeds = new Seed[4]; var result = new Shot[1];
            foreach (float speed in speeds)
            {
                float draw = delay?.Invoke(speed) ?? 0f;
                var to = targetAt(draw);
                to = targetAt(draw + Planet.Angle(from, to) * 12f / speed);
                int n = Seeds(w.Mu, from, to, speed, seeds);
                for (int i = 0; i < n; i++)
                {
                    var seed = seeds[i];
                    if (way == Way.Short && seed.Long || way == Way.Long && !seed.Long) continue;
                    if (Best.HasValue && Best.Value.Time < 0.8f * seed.Sweep * 11f / speed) continue;
                    Tried++;
                    foreach (var _ in Newton(from, to, speed, seed, Rounds, result)) yield return false;
                    var shot = result[0];
                    if (shot.Miss > 0.3f) continue;
                    var met = targetAt(shot.Time + draw);
                    if ((met - to).sqrMagnitude > 0.01f)
                    {
                        float angle = Planet.Angle(from, met);
                        var again = new Seed { Dir = shot.Dir, Sweep = seed.Long ? 2f * Mathf.PI - angle : angle, Long = seed.Long };
                        foreach (var _ in Newton(from, met, speed, again, Rounds - 1, result)) yield return false;
                        shot = result[0];
                        if (shot.Miss > 0.3f) continue;
                    }
                    else met = to;
                    float sweep = Planet.Angle(from, met); if (seed.Long) sweep = 2f * Mathf.PI - sweep;
                    var fine = Fly(from, shot.Dir * speed, met, sweep, Orbit.Dt, true); yield return false;
                    if (!fine.Found || fine.Near > 0.5f) continue;
                    Converged++;
                    shot.Time = fine.Time; shot.Arrival = fine.Along;
                    if ((wanted == null || wanted(shot)) && (!Best.HasValue || shot.Time < Best.Value.Time)) Best = shot;
                }
            }
        }
    }
}
