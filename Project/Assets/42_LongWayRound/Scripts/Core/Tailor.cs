// Miguel Rodríguez Gallego
// The autopilot. It plays with the same orders as a person: it has to stand still to aim, draw as long, and walk.
using System.Collections.Generic;
using UnityEngine;

namespace Prototypes.LongWayRound
{
    public sealed class Tailor
    {
        /// <summary> The speeds a draw can stop at, in whole steps </summary>
        static readonly float[] Speeds;
        static Tailor() { Speeds = new float[8]; for (int i = 0; i < 8; i++) Speeds[i] = 7f + 6f * (12 + 6 * i) / 54f; }

        public Shot? Plan;
        public object Target;
        public string Mind = "";
        public readonly Aimer Aim;
        public bool Throwing = true;
        readonly World w;
        readonly bool longWay;
        readonly Dictionary<object, float> leave = new Dictionary<object, float>();
        object asked;
        Vector3 from, look;
        float think, hold;
        Creature held;

        public Tailor(World world, bool longWay = true) { w = world; this.longWay = longWay; Aim = new Aimer(world.Planet); look = world.Facing; }

        public Orders Think(int budget)
        {
            var o = new Orders();
            var up = w.Up; var eye = w.Eye; var feet = w.Feet;
            think -= World.Dt;
            foreach (var n in w.Flying)
                if (n.Stuck <= 0f && n.Time > 0.5f && (n.At - eye).sqrMagnitude < 16f && Vector3.Dot(n.Velocity, eye - n.At) > 0f) o.Catch = true;

            Creature near = null; float close = 1e9f;
            foreach (var c in w.Creatures) { float d = (c.At - feet).magnitude; if (d < close) { close = d; near = c; } }
            bool drawing = Plan.HasValue;
            if (!drawing && near != null && close < 4f && w.PinsWait <= 0f && !(near.Kind == Kind.Beetle && Vector3.Dot(Planet.Towards(near.At, feet), near.Facing) > 0.45f))
            {
                o.Pins = true; o.Aim = look = Planet.Towards(feet, near.At); Mind = "pins";
                return o;
            }

            if (drawing)
            {
                var s = Plan.Value;
                o.Aim = look = s.Dir;
                if (w.Drawn < World.DrawTime(s.Speed) - World.Dt / 2f) o.Draw = true;
                else
                {
                    leave[Target] = w.Time + s.Time + 1.2f; Plan = null;
                    // a beetle only goes where it was going if the one it hunts waits for the needle to come round
                    if (Target is Creature b && b.Kind == Kind.Beetle) { held = b; hold = w.Time + s.Time; }
                }
                Mind = (s.Long ? "the long way round: " : "straight: ") + Name(Target);
                return o;
            }

            if (Dodge(out var aside)) { o.Move = aside; Mind = "dodging lint"; }
            else if (near != null && (near.Kind == Kind.Weevil && close < 3.2f || near.Kind == Kind.Beetle && close < (w.Time < hold ? 2f : 14f))) { o.Move = -Planet.Towards(feet, near.At); Mind = "making room"; }
            else
            {
                if (Aim.Busy && (Gone(asked) || (feet - from).sqrMagnitude > 0.09f)) Aim.Drop();
                if (!Aim.Busy && think <= 0f && w.Needles > 0 && w.Cooldown <= 0f && Throwing) Choose();
                if (Aim.Busy)
                {
                    Mind = "aiming at " + Name(asked);
                    if (Aim.Run(budget))
                    {
                        if (Aim.Best.HasValue) { Plan = Aim.Best; Target = asked; }
                        else leave[asked] = w.Time + 1.2f;
                    }
                }
                else if (w.Time < hold && w.Creatures.Contains(held)) Mind = "waiting for it to come round";
                else Stroll(ref o);
            }
            if (o.Move.sqrMagnitude > 0.01f && !o.Catch) look = o.Move;
            o.Aim = Vector3.ProjectOnPlane(look, up).normalized;
            return o;
        }

        string Name(object o) => o is Tear ? "a tear" : o is Creature c ? "a " + c.Kind.ToString().ToLowerInvariant() : "";

        bool Gone(object o) => o is Tear t ? !w.Tears.Contains(t) : o is Creature c && !w.Creatures.Contains(c);

        bool Dodge(out Vector3 aside)
        {
            aside = default;
            var body = w.Body;
            foreach (var l in w.Lints)
            {
                Vector3 p = l.At, v = l.Velocity, a = l.Pull;
                for (int k = 0; k < 10; k++)
                {
                    Orbit.Step(w.Planet, ref p, ref v, ref a, 0.08f);
                    var d = body - p;
                    if (d.magnitude >= 1.3f) continue;
                    var s = Vector3.Cross(w.Feet.normalized, v).normalized;
                    aside = Vector3.Dot(s, d) > 0f ? s : -s;
                    return true;
                }
            }
            return false;
        }

        void Choose()
        {
            think = 0.12f;
            object best = null; float rank = 1e9f;
            void Offer(object o, float r) { if (r < rank && !(leave.TryGetValue(o, out float t) && t > w.Time)) { best = o; rank = r; } }
            foreach (var c in w.Creatures)
                Offer(c, c.Holds != null ? 0f : c.Gnaw > 0f ? 1f : c.Kind == Kind.Weevil ? 3f : c.Kind == Kind.Beetle ? 3.5f : 4f + Planet.Angle(c.At, w.Feet));
            foreach (var t in w.Tears) Offer(t, w.Carrying != null ? 3.2f : 2f);
            if (best != null) Ask(best);
        }

        void Ask(object o)
        {
            asked = o; from = w.Feet;
            var eye = w.Eye; var way = longWay ? Way.Any : Way.Short;
            if (o is Tear tear)
            {
                var mark = tear.At + tear.At.normalized * 0.8f;
                Aim.Ask(eye, _ => mark, Speeds, s =>
                {
                    var h = World.Flat(s.Arrival, tear.At);
                    foreach (var k in tear.Stitches) if (Vector3.Dot(k, h) >= 0.42f) return false;
                    return true;
                }, way, World.DrawTime);
                return;
            }
            var c = (Creature)o;
            System.Func<Shot, bool> wanted = null;
            if (c.Kind == Kind.Beetle) wanted = s =>
            {
                // it must land before the beetle is near enough to make the tailor move
                if ((c.At - w.Feet).magnitude - 1.2f * s.Time < 1f) return false;
                if (s.Long) return true;
                var facing = Planet.Angle(c.At, w.Feet) < 1f ? Planet.Towards(c.At, w.Feet) : c.Facing;
                return -Vector3.Dot(s.Arrival.normalized, facing) <= 0.38f;
            };
            Aim.Ask(eye, t => w.Expected(c, t), Speeds, wanted, way, World.DrawTime);
        }

        void Stroll(ref Orders o)
        {
            var feet = w.Feet;
            Vector3? goal = null;
            if (w.Carrying != null) { goal = w.Carrying.Home; Mind = "taking a button home"; }
            else
            {
                float d = 1e9f;
                foreach (var b in w.Buttons)
                    if (b.Place == Place.Loose && Planet.Angle(b.At, feet) < d) { d = Planet.Angle(b.At, feet); goal = b.At; Mind = "fetching a button"; }
                if (goal == null && w.Needles <= 2)
                    foreach (var n in w.Flying)
                        if (n.Stuck > 0f && Planet.Angle(n.At, feet) < d) { d = Planet.Angle(n.At, feet); goal = n.At; Mind = "picking up needles"; }
                if (goal == null && w.Tears.Count > 0)
                {
                    var t = w.Tears[0];
                    var to = Planet.Towards(feet, t.At);
                    o.Move = Planet.Angle(t.At, feet) * Planet.Mean > 14f ? to : Vector3.Cross(feet.normalized, to).normalized;
                    Mind = "looking for another side";
                    return;
                }
            }
            if (goal.HasValue) o.Move = Planet.Towards(feet, goal.Value);
            else Mind = "waiting";
        }
    }
}
