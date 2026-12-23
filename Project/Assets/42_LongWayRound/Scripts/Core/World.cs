// Miguel Rodríguez Gallego
// The rules, at a fixed step. No scene objects here: the demo only draws what this says.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Prototypes.LongWayRound
{
    /// <summary> What the player does in one step, in world space. Speed, if set, replaces that of the draw (aim help) </summary>
    public struct Orders { public Vector3 Move, Aim; public bool Draw, Catch, Jump, Pins; public float Speed; }

    public enum Kind { Grub, Weevil, Beetle }
    public enum Place { Home, Loose, Carried, Mine, Gone }
    public enum Mark { Throw, Stick, Hit, Clink, Kill, Stitch, Sewn, Catch, Prick, Hurt, Lint, Open, Stolen, Taken, Back, Wave, Pins, Won, Lost }

    public sealed class Button { public Vector3 Home, At; public Place Place; }
    public sealed class Needle
    {
        public Vector3 At, Velocity, Pull; public float Time, Swept, Stuck; public int Kills; public bool Spent;
        public readonly HashSet<object> Seen = new HashSet<object>();
        public bool Gold => Swept > Mathf.PI;
    }
    public sealed class Lint { public Vector3 At, Velocity, Pull; public float Time; }
    public sealed class Creature
    {
        public Kind Kind; public Vector3 At, Facing, Goal, Lob; public float Speed, Health, Gnaw, Wait, Hurt, Stride; public bool Aimed; public Button Holds;
        public float Radius => Kind == Kind.Grub ? 0.55f : Kind == Kind.Weevil ? 0.65f : 0.75f;
    }
    public sealed class Tear { public Vector3 At; public readonly List<Vector3> Stitches = new List<Vector3>(); public readonly List<Button> Inside = new List<Button>(); public float Next, Age; }
    public sealed class Level { public string Name; public int Health, Cap; public float Every, Faster, Least, LintEvery, LintError; }

    public sealed class World
    {
        public const float Dt = Orbit.Dt, Walking = 4.2f, Leap = 4.5f, FullDraw = 0.9f, Between = 0.25f, Aside = 60f;
        public const int MostNeedles = 6;
        public static readonly Level[] Levels =
        {
            new Level { Name = "Calm", Health = 5, Every = 8f, Faster = 0.45f, Least = 4.5f, Cap = 4, LintEvery = 5f, LintError = 1f },
            new Level { Name = "Windy", Health = 4, Every = 5.5f, Faster = 0.4f, Least = 3f, Cap = 7, LintEvery = 3.5f, LintError = 0.6f },
            new Level { Name = "Storm", Health = 3, Every = 4f, Faster = 0.3f, Least = 2.2f, Cap = 9, LintEvery = 3f, LintError = 0.4f },
        };
        public static readonly int[] TearsIn = { 1, 1, 2, 2, 3, 3 };
        static readonly float[] LintSpeeds = { 8f, 9.5f, 11f };

        public readonly Planet Planet;
        public readonly Level Level;
        public Vector3 Feet, Velocity, Facing;
        public bool Grounded = true;
        public int Health, Needles = MostNeedles, Wave, Score, Throws, Hits, Stitches, LongStitches, Caught, Pricked, Stolen;
        public float Drawn, Safe, Time, Cooldown, PinsWait, Rest = 3f;
        public Button Carrying;
        public bool Over, Won;
        public readonly List<Button> Buttons = new List<Button>();
        public readonly List<Needle> Flying = new List<Needle>();
        public readonly List<Lint> Lints = new List<Lint>();
        public readonly List<Creature> Creatures = new List<Creature>();
        public readonly List<Tear> Tears = new List<Tear>();
        public readonly List<(Mark mark, Vector3 at, float worth)> Marks = new List<(Mark, Vector3, float)>();
        readonly System.Random random;
        readonly Aimer lobber;
        Creature asking;
        Vector3 pull, knock;

        public World(Planet planet, int seed, Level level)
        {
            Planet = planet; Level = level; Health = level.Health; random = new System.Random(seed); lobber = new Aimer(planet) { Rounds = 3 };
            Feet = planet.On(new Vector3(0f, 1f, 0.1f));
            Facing = Planet.Towards(Feet, new Vector3(0f, 0f, 1f));
            for (int i = 0; i < 6; i++)
            {
                float y = 1f - (2f * i + 1f) / 6f, a = i * 2.39996f, r = Mathf.Sqrt(1f - y * y);
                var home = planet.On(new Vector3(r * Mathf.Cos(a), y, r * Mathf.Sin(a)));
                Buttons.Add(new Button { Home = home, At = home });
            }
        }

        public Vector3 Up => Planet.Up(Feet);
        public Vector3 Eye => Feet + Up * 1.3f;
        public Vector3 Body => Feet + Up * 0.8f;
        public static float SpeedAt(float drawn) => 7f + 6f * Mathf.Min(1f, drawn / FullDraw);
        public static float DrawTime(float speed) => Mathf.Clamp01((speed - 7f) / 6f) * FullDraw;
        public int ButtonsHome { get { int n = 0; foreach (var b in Buttons) if (b.Place == Place.Home) n++; return n; } }
        public int Stars => (Won ? 1 : 0) + (Won && Stolen == 0 ? 1 : 0) + (Won && LongStitches >= 12 ? 1 : 0);

        /// <summary> A direction laid flat on the ground at a place </summary>
        public static Vector3 Flat(Vector3 v, Vector3 at) => Vector3.ProjectOnPlane(v, at.normalized).normalized;

        float Range(float a, float b) => a + (b - a) * (float)random.NextDouble();
        void Note(Mark m, Vector3 at, float worth = 0f) => Marks.Add((m, at, worth));

        public void Step(in Orders o)
        {
            Marks.Clear();
            if (Over) return;
            Time += Dt; Safe -= Dt; Cooldown -= Dt; PinsWait -= Dt;
            Walk(o);
            Throw(o);
            if (o.Pins && PinsWait <= 0f) Fan(o.Aim);
            Waves();
            if (Over) return;
            Spawn();
            Crawl();
            Fly(o);
            Gather();
            bool all = true; foreach (var b in Buttons) all &= b.Place == Place.Gone;
            if (Health <= 0 || all) { Over = true; Note(Mark.Lost, Feet); }
        }

        void Walk(in Orders o)
        {
            var up = Up;
            var move = Vector3.ProjectOnPlane(o.Move, up);
            if (move.sqrMagnitude > 1f) move = move.normalized;
            float speed = Walking * (Carrying != null ? 0.8f : 1f) * (o.Catch ? 0.6f : 1f);
            var flatAim = Vector3.ProjectOnPlane(o.Aim, up);
            if (flatAim.sqrMagnitude > 0.01f && (o.Draw || o.Catch || Drawn > 0f)) Facing = flatAim.normalized;
            else if (move.sqrMagnitude > 0.01f) Facing = move.normalized;
            if (Grounded)
            {
                var step = move * speed + knock;
                if (step.sqrMagnitude > 1e-6f) Feet = Planet.Walk(Feet, step, step.magnitude * Dt);
                if (o.Jump) { Grounded = false; Velocity = up * Leap + move * speed; pull = Planet.Gravity(Feet); }
            }
            else
            {
                var side = Vector3.ProjectOnPlane(Velocity, up);
                var wanted = move * speed - side;
                Velocity += wanted.normalized * Mathf.Min(wanted.magnitude, 6f * Dt) * (move.sqrMagnitude > 0f ? 1f : 0f);
                Orbit.Step(Planet, ref Feet, ref Velocity, ref pull, Dt);
                if (Planet.Altitude(Feet) <= 0f) { Feet = Planet.On(Feet); Velocity = default; Grounded = true; }
            }
            knock *= 0.9f;
            Facing = Flat(Facing, Feet);
        }

        void Throw(in Orders o)
        {
            if (o.Draw) { if (Needles > 0 && Cooldown <= 0f) Drawn += Dt; return; }
            if (Drawn <= 0f) return;
            float speed = o.Speed > 0f ? o.Speed : SpeedAt(Drawn);
            var at = Eye; Drawn = 0f; Needles--; Cooldown = Between; Throws++;
            Flying.Add(new Needle { At = at, Velocity = o.Aim.normalized * speed, Pull = Planet.Gravity(at) });
            Note(Mark.Throw, at, speed);
        }

        /// <summary> A fan of pins for what is too close for a needle </summary>
        void Fan(Vector3 aim)
        {
            PinsWait = 1.1f;
            var f = Flat(aim, Feet);
            Note(Mark.Pins, Body);
            float cos = Mathf.Cos(35f * Mathf.Deg2Rad);
            for (int i = Creatures.Count - 1; i >= 0; i--)
            {
                var c = Creatures[i]; float d = (c.At - Feet).magnitude;
                if (d > 4f || Vector3.Dot(f, Planet.Towards(Feet, c.At)) < cos) continue;
                if (c.Kind == Kind.Beetle && Vector3.Dot(Planet.Towards(c.At, Feet), c.Facing) > 0.45f) { Note(Mark.Clink, c.At); continue; }
                Damage(c, d < 2.5f ? 3f : 2f, false, 1);
            }
            for (int i = Lints.Count - 1; i >= 0; i--)
            {
                var to = Lints[i].At - Body;
                if (to.magnitude < 4f && Vector3.Dot(f, to.normalized) > cos) { Note(Mark.Hit, Lints[i].At); Lints.RemoveAt(i); }
            }
        }

        /// <summary> True if it died </summary>
        bool Damage(Creature c, float amount, bool gold, int kill)
        {
            c.Health -= amount; c.Hurt = 0.35f;
            Note(Mark.Hit, c.At + c.At.normalized * 0.5f, gold ? 1f : 0f);
            if (c.Health > 0f) return false;
            if (c.Holds != null) { c.Holds.Place = Place.Loose; c.Holds.At = c.At; c.Holds = null; }
            int worth = (c.Kind == Kind.Grub ? 10 : c.Kind == Kind.Weevil ? 30 : 40) * (gold ? 2 : 1) * kill;
            Score += worth; Note(Mark.Kill, c.At, worth);
            if (asking == c) { asking = null; lobber.Drop(); }
            Creatures.Remove(c);
            return true;
        }

        void Waves()
        {
            if (Tears.Count > 0 || Creatures.Count > 0) return;
            Rest -= Dt;
            if (Rest > 0f) return;
            if (Wave > 0) { int b = 20 * ButtonsHome; Score += b; Note(Mark.Wave, Feet, b); }
            if (Wave == TearsIn.Length) { Over = Won = true; Note(Mark.Won, Feet); return; }
            Wave++; Rest = 6f;
            for (int k = 0; k < TearsIn[Wave - 1]; k++)
                for (int tries = 0; tries < 200; tries++)
                {
                    var d = Planet.Somewhere(random);
                    if (Planet.Angle(d, Feet) < 0.6f) continue;
                    bool near = false;
                    foreach (var t in Tears) near |= Planet.Angle(d, t.At) < 0.9f;
                    foreach (var b in Buttons) near |= Planet.Angle(d, b.Home) < 0.4f;
                    if (near) continue;
                    Open(Planet.On(d), 3f + k * 2f);
                    break;
                }
        }

        public Tear Open(Vector3 at, float first)
        {
            var t = new Tear { At = at, Next = first }; Tears.Add(t); Note(Mark.Open, at); return t;
        }

        public Creature Add(Kind kind, Vector3 at)
        {
            var c = new Creature { Kind = kind, At = at, Goal = at, Facing = Planet.Towards(at, Feet), Health = kind == Kind.Grub ? 2 : kind == Kind.Weevil ? 3 : 4, Wait = Range(3f, 5f) };
            Creatures.Add(c); return c;
        }

        void Spawn()
        {
            float every = Mathf.Max(Level.Least, Level.Every - Level.Faster * Wave);
            foreach (var t in Tears)
            {
                t.Age += Dt; t.Next -= Dt;
                if (t.Next > 0f || Creatures.Count >= Level.Cap + Wave) continue;
                t.Next = every * Mathf.Sqrt(Tears.Count) * (t.Inside.Count > 0 ? 0.75f : 1f);
                float r = (float)random.NextDouble();
                Add(Wave >= 3 && r < 0.22f ? Kind.Beetle : Wave >= 2 && r < 0.45f ? Kind.Weevil : Kind.Grub, t.At);
            }
        }

        Tear Nearest(Vector3 at)
        {
            Tear best = null; float d = 1e9f;
            foreach (var t in Tears) { float a = Planet.Angle(t.At, at); if (a < d) { d = a; best = t; } }
            return best;
        }

        void Crawl()
        {
            for (int i = Creatures.Count - 1; i >= 0; i--)
            {
                var c = Creatures[i]; c.Hurt -= Dt;
                float speed = c.Kind == Kind.Grub ? 1.5f : c.Kind == Kind.Weevil ? 1.3f : 1.2f;
                Vector3? goal = null;
                if (c.Kind == Kind.Grub)
                {
                    if (c.Holds != null)
                    {
                        var t = Nearest(c.At);
                        if (t == null) { c.Holds.Place = Place.Loose; c.Holds.At = c.At; c.Holds = null; }
                        else
                        {
                            goal = t.At; speed = 1.1f;
                            if ((t.At - c.At).magnitude < 0.6f)
                            {
                                t.Inside.Add(c.Holds); c.Holds.Place = Place.Gone; c.Holds.At = t.At; Stolen++; Note(Mark.Stolen, t.At);
                                Creatures.RemoveAt(i); continue;
                            }
                        }
                    }
                    else
                    {
                        Button want = null; float d = 1e9f;
                        foreach (var b in Buttons)
                        {
                            if (b.Place != Place.Home && b.Place != Place.Loose) continue;
                            float a = Planet.Angle(b.At, c.At); if (a < d) { d = a; want = b; }
                        }
                        if (want != null && Tears.Count > 0)
                        {
                            if ((want.At - c.At).magnitude < 0.6f)
                            {
                                c.Gnaw += Dt * (want.Place == Place.Loose ? 3f : 1f);
                                if (c.Gnaw > 5f) { c.Gnaw = 0f; want.Place = Place.Carried; c.Holds = want; Note(Mark.Taken, c.At); }
                            }
                            else { goal = want.At; c.Gnaw = 0f; }
                        }
                        else goal = Feet;
                    }
                }
                else if (c.Kind == Kind.Beetle) goal = Feet;
                else
                {
                    float far = Planet.Angle(c.At, Feet) * Planet.Mean;
                    goal = far > 16f ? Feet : far < 8f ? -Feet : (Vector3?)null;
                    c.Wait -= Dt;
                    if (c.Wait < 1f) goal = null;
                    Spit(c);
                }

                var from = c.At;
                if (goal.HasValue)
                {
                    float left = (goal.Value - c.At).magnitude;
                    c.At = Planet.Walk(c.At, Planet.Towards(c.At, goal.Value), Mathf.Min(speed * Dt, left));
                }
                float moved = (c.At - from).magnitude;
                c.Speed = moved > speed * Dt * 0.2f ? speed : 0f; c.Goal = goal ?? c.At; c.Stride += moved;
                var heading = moved > 1e-4f ? Flat(c.At - from, c.At) : Flat(c.Facing, c.At);
                if (c.Kind == Kind.Beetle)
                {
                    // the shell turns slowly, so running round it works
                    var want = Planet.Angle(c.At, Feet) < 1f ? Planet.Towards(c.At, Feet) : heading;
                    var have = Flat(c.Facing, c.At); var up = c.At.normalized;
                    float turn = Mathf.Atan2(Vector3.Dot(Vector3.Cross(have, want), up), Vector3.Dot(have, want)) * Mathf.Rad2Deg;
                    c.Facing = Quaternion.AngleAxis(Mathf.Clamp(turn, -Aside * Dt, Aside * Dt), up) * have;
                }
                else c.Facing = c.Kind == Kind.Weevil && c.Speed == 0f ? Planet.Towards(c.At, Feet) : heading;

                if ((c.At + c.At.normalized * 0.5f - Body).magnitude < c.Radius + 0.35f) Hurt(c.At);
            }
            for (int i = 0; i < Creatures.Count; i++)
                for (int j = i + 1; j < Creatures.Count; j++)
                {
                    var a = Creatures[i]; var b = Creatures[j]; var between = b.At - a.At;
                    if (between.sqrMagnitude >= 1f) continue;
                    var away = between.sqrMagnitude > 1e-6f ? between.normalized : Flat(Vector3.right, a.At);
                    a.At = Planet.Walk(a.At, -away, Dt); b.At = Planet.Walk(b.At, away, Dt);
                }
        }

        /// <summary> Weevils aim as the player's machine does: one of them at a time, a slice of the work each step </summary>
        void Spit(Creature c)
        {
            if (asking == null && c.Wait < 1f && !c.Aimed)
            {
                var body = Body; asking = c;
                lobber.Ask(c.At + c.At.normalized * 0.9f, _ => body, LintSpeeds, null, Way.Short);
            }
            if (asking == c && lobber.Run(1500))
            {
                asking = null; c.Aimed = true;
                c.Lob = lobber.Best.HasValue ? lobber.Best.Value.Dir * lobber.Best.Value.Speed : default;
            }
            if (c.Wait > 0f || !c.Aimed) return;
            c.Aimed = false; c.Wait = Level.LintEvery + Range(0f, 1f);
            if (c.Lob.sqrMagnitude < 1f) return;
            var v = c.Lob; var side = Vector3.Cross(v, c.At).normalized; var over = Vector3.Cross(v.normalized, side);
            float e = Level.LintError * Mathf.Deg2Rad, angle = Range(0f, 6.2832f), much = Range(0f, e);
            v = (v.normalized + (side * Mathf.Cos(angle) + over * Mathf.Sin(angle)) * much).normalized * v.magnitude;
            var from = c.At + c.At.normalized * 0.9f;
            Lints.Add(new Lint { At = from, Velocity = v, Pull = Planet.Gravity(from) });
            Note(Mark.Lint, from);
        }

        void Hurt(Vector3 from)
        {
            if (Safe > 0f) return;
            Health--; Safe = 1.5f; knock = Flat(Feet - from, Feet) * 3f;
            Note(Mark.Hurt, Body);
        }

        void Fly(in Orders o)
        {
            float top = Planet.Highest * Planet.Highest;
            for (int i = Lints.Count - 1; i >= 0; i--)
            {
                var l = Lints[i];
                Orbit.Step(Planet, ref l.At, ref l.Velocity, ref l.Pull, Dt); l.Time += Dt;
                if ((l.At - Body).sqrMagnitude < 0.75f * 0.75f) { Hurt(l.At - l.Velocity); Lints.RemoveAt(i); }
                else if (l.Time > 12f || l.At.sqrMagnitude < top && Planet.Altitude(l.At) < 0f) Lints.RemoveAt(i);
            }
            for (int i = Flying.Count - 1; i >= 0; i--)
            {
                var n = Flying[i];
                if (n.Stuck > 0f)
                {
                    n.Stuck += Dt;
                    if (n.Stuck > 8f || (n.At - Feet).magnitude < 1.3f) Back(i);
                    continue;
                }
                var before = n.At.normalized;
                Orbit.Step(Planet, ref n.At, ref n.Velocity, ref n.Pull, Dt); n.Time += Dt;
                n.Swept += Vector3.Cross(before, n.At.normalized).magnitude;
                if (!n.Spent) Strike(n);
                Stitch(n);
                if (n.Time > 0.6f)
                {
                    float d = (n.At - (Feet + Up * 0.9f)).magnitude;
                    if (o.Catch && d < 1.4f) { Caught++; Score += 15; Note(Mark.Catch, n.At, 15f); Back(i); continue; }
                    if (d < 0.6f) { Pricked++; Note(Mark.Prick, n.At); Hurt(n.At - n.Velocity); Back(i); continue; }
                }
                if (n.At.sqrMagnitude < top && Planet.Altitude(n.At) < 0f) { n.At = Planet.On(n.At); n.Stuck = 1e-4f; Note(Mark.Stick, n.At); }
                else if (n.Time > 20f) Back(i);
            }
        }

        void Back(int i) { Flying.RemoveAt(i); Needles = Mathf.Min(MostNeedles, Needles + 1); }

        void Strike(Needle n)
        {
            for (int i = Creatures.Count - 1; i >= 0 && !n.Spent; i--)
            {
                var c = Creatures[i];
                float reach = c.Radius + 0.1f;
                if ((n.At - c.At - c.At.normalized * 0.5f).sqrMagnitude >= reach * reach || !n.Seen.Add(c)) continue;
                if (c.Kind == Kind.Beetle && !n.Gold && -Vector3.Dot(n.Velocity.normalized, c.Facing) > 0.45f)
                {
                    n.Velocity *= -0.3f; n.Spent = true; Note(Mark.Clink, n.At); continue;
                }
                Hits++;
                if (Damage(c, n.Gold ? 4f : 2f, n.Gold, n.Kills + 1)) n.Kills++;
            }
        }

        void Stitch(Needle n)
        {
            for (int i = Tears.Count - 1; i >= 0; i--)
            {
                var t = Tears[i];
                if ((n.At - t.At - t.At.normalized * 0.8f).sqrMagnitude >= 1.1f * 1.1f || !n.Seen.Add(t)) continue;
                var h = Flat(n.Velocity, t.At);
                bool fresh = true; foreach (var s in t.Stitches) fresh &= Vector3.Dot(s, h) < 0.5f;
                if (!fresh) continue;
                t.Stitches.Add(h); Stitches++; if (n.Gold) LongStitches++;
                int worth = n.Gold ? 50 : 25; Score += worth; Note(Mark.Stitch, t.At, t.Stitches.Count);
                if (t.Stitches.Count < 3) continue;
                Tears.RemoveAt(i); Score += 100; Health = Mathf.Min(Level.Health, Health + 1); Note(Mark.Sewn, t.At, 100f);
                for (int k = 0; k < t.Inside.Count; k++)
                {
                    var b = t.Inside[k]; b.Place = Place.Loose;
                    b.At = Planet.Walk(t.At, Quaternion.AngleAxis(k * 60f, t.At.normalized) * h, 0.7f);
                }
            }
        }

        void Gather()
        {
            if (Carrying != null)
            {
                Carrying.At = Feet;
                if ((Carrying.Home - Feet).magnitude < 1f) { Carrying.Place = Place.Home; Carrying.At = Carrying.Home; Carrying = null; Score += 50; Note(Mark.Back, Feet, 50f); }
                return;
            }
            foreach (var b in Buttons)
                if (b.Place == Place.Loose && (b.At - Feet).magnitude < 1f) { b.Place = Place.Mine; Carrying = b; Note(Mark.Taken, Feet); break; }
        }

        /// <summary> Where a creature will be in t seconds if it keeps going </summary>
        public Vector3 Expected(Creature c, float t)
        {
            var p = c.At;
            if (c.Speed > 0f) p = Planet.Walk(c.At, Planet.Towards(c.At, c.Goal), Mathf.Min(c.Speed * t, (c.Goal - c.At).magnitude));
            return p + p.normalized * 0.5f;
        }
    }
}
