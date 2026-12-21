// Miguel Rodríguez Gallego
using System.Collections.Generic;
using UnityEngine;
using Prototypes.Shared;

namespace Prototypes.NightShift
{
    public struct Intent
    {
        public Vector3 Move; // in the world, up to length 1
        public Vector3 Look; // unit vector
        public bool Run, Sneak, Torch, Use, Throw, Flash; // the last four are presses
    }

    public enum Mood { Prowl, Listen, Hunt, Chase, Dazzled }
    public enum Ending { None, Out, Caught }

    public struct Can
    {
        public Vector3 At, Velocity;
        public bool Landed;
    }

    /// <summary>
    ///     One night in the basement: find four fuses in the dark, set them in the box, and get back to the lift. The
    ///     creature is never told where you are; it goes by what it sees and hears
    /// </summary>
    public sealed class Night
    {
        public const float Dt = 1f / 60f, Radius = 0.3f, Walk = 2.6f, Run = 4.7f, Sneak = 1.35f;
        public const float FlashCost = 0.34f, DazzledFor = 3.2f;
        const float BeliefStep = 0.2f;

        public readonly Basement Place;
        public readonly Belief Belief;
        public readonly List<string> News = new List<string>();

        // You
        public Vector3 Position, Look = Vector3.forward;
        public float Stamina = 1f, Battery = 1f, Stride, Height = 1.6f;
        public bool Torch = true, Sneaking, Running, PowerOn;
        public int Held, Set, Cans = 1;
        public int Hidden = -1; // the locker
        public readonly List<Vector2Int> Fuses, Batteries, CansLeft;
        public readonly List<Can> Thrown = new List<Can>();

        // It
        public Vector3 Beast, Facing = Vector3.back;
        public Mood Mood;
        public float Seen, Menace, BeastStride, Clock, Opening;
        public Vector2Int Goal;
        public bool SeesYou;
        public float FlashAge = 9f;
        public float NoiseAge = 9f;
        public Vector3 NoiseAt;
        public float NoiseReach;
        /// <summary> Metres on foot between the two </summary>
        public int Apart { get; private set; } = 99;

        public float Time;
        public Ending Ending;
        public int Chases;
        /// <summary> Off, it only wanders: for looking around in peace, and to measure what it adds </summary>
        public bool Awake = true, Director = true;

        float lost, beliefClock, planClock, stepWalked, beastWalked, farFor, away;
        List<Vector2Int> route;
        readonly int[] fromBeast = new int[Basement.Size * Basement.Size], fromNoise = new int[Basement.Size * Basement.Size];
        readonly System.Random random;

        public Night(int seed)
        {
            Place = new Basement(seed);
            Belief = new Belief(Place);
            random = new System.Random(seed * 31 + 5);
            Fuses = new List<Vector2Int>(Place.FuseAt);
            Batteries = new List<Vector2Int>(Place.BatteryAt);
            CansLeft = new List<Vector2Int>(Place.CanAt);
            Position = Place.World.Top(Place.Lift);
            Look = new Vector3(1f, 0f, 1f).normalized;
            Beast = Place.World.Top(Place.Lair);
            Goal = Place.Lair;
            Place.Flood(Place.Lair, fromBeast);
        }

        public Vector3 Eye => Position + Vector3.up * Height;
        public Vector3 BeastEye => Beast + Vector3.up * 2f;
        /// <summary> Seconds since it last had you in sight during a chase </summary>
        public float Unseen => lost;
        public int[] FromBeast => fromBeast;

        public void Step(Intent i)
        {
            News.Clear();
            if (Ending != Ending.None) return;
            Time += Dt;
            NoiseAge += Dt;
            FlashAge += Dt;
            You(i);
            Fly();
            It();
        }

        // ───────────────────────────── You ─────────────────────────────

        void You(Intent i)
        {
            if (i.Look.sqrMagnitude > 0.1f) Look = i.Look;
            if (i.Torch)
            {
                Torch = !Torch;
                News.Add("click");
            }
            if (Torch && Hidden < 0) Battery = Mathf.Max(0f, Battery - Dt / 150f);
            if (Battery <= 0f) Torch = false;

            if (Hidden >= 0)
            {
                Height = 1.5f;
                Stamina = Mathf.Min(1f, Stamina + 0.2f * Dt);
                if (!i.Use) return;
                Position = Place.World.Top(Place.Lockers[Hidden].front);
                Hidden = -1;
                Noise(Position, 4f);
                News.Add("door");
                return;
            }

            var wish = Vector3.ClampMagnitude(new Vector3(i.Move.x, 0f, i.Move.z), 1f);
            Sneaking = i.Sneak;
            Running = i.Run && !i.Sneak && Stamina > 0f && wish.sqrMagnitude > 0.1f;
            Stamina = Mathf.Clamp01(Stamina + (Running ? -1f / 7.5f : 1f / 9f) * Dt);
            // Out of breath: some rest before running again
            if (Stamina <= 0f) Stamina = -0.12f;
            Height = Mathf.MoveTowards(Height, Sneaking ? 0.95f : 1.6f, 4f * Dt);
            float speed = Sneaking ? Sneak : Running ? Run : Walk;
            var before = Position;
            Position = Place.World.Slide(Position, wish * speed * Dt, Radius, 0.2f);
            float moved = (Position - before).magnitude;
            Stride += moved;
            stepWalked += moved;
            if (stepWalked > (Running ? 1.3f : 0.8f))
            {
                stepWalked = 0f;
                Noise(Position, Sneaking ? 1.5f : Running ? 14f : 7f);
                News.Add(Running ? "run" : Sneaking ? "sneak" : "step");
            }

            var c = Columns.CellOf(Position);
            if (Take(Fuses, 0.9f))
            {
                Held++;
                News.Add($"A fuse. {Held + Set} of {Basement.Fuses}");
                Noise(Position, 4f);
            }
            if (Battery < 0.75f && Take(Batteries, 0.9f))
            {
                Battery = 1f;
                News.Add("Fresh batteries");
            }
            if (Cans < 3 && Take(CansLeft, 0.9f))
            {
                Cans++;
                News.Add("An empty can. It would make a good noise");
            }
            if (i.Throw && Cans > 0)
            {
                Cans--;
                var flat = new Vector3(Look.x, 0f, Look.z).normalized;
                Thrown.Add(new Can { At = Eye + flat * 0.3f, Velocity = flat * 10f + Vector3.up * (3f + Mathf.Max(0f, Look.y) * 5f) });
                News.Add("throw");
            }
            if (i.Use) Use(c);
            if (i.Flash) Flash();
            if (PowerOn && (Place.World.Top(Place.Lift) - Position).magnitude < 1.2f)
            {
                Ending = Ending.Out;
                News.Add("The lift doors close behind you");
            }
        }

        /// <summary> A burst from the torch: costs a third of the battery and blinds it if it is close and looking this way </summary>
        void Flash()
        {
            if (Battery < FlashCost) return;
            Battery -= FlashCost;
            FlashAge = 0f;
            News.Add("flash");
            var to = BeastEye - Eye;
            bool hit = to.magnitude < 8f && Vector3.Angle(Look, to) < 32f && Vector3.Angle(Facing, new Vector3(-to.x, 0f, -to.z)) < 80f && Place.World.Sees(Eye, BeastEye);
            if (hit)
            {
                Settle(Mood.Dazzled);
                Seen = 0f;
                Belief.Certain(Place.Standing(Position));
                News.Add("dazzled");
            }
            else if (Mood != Mood.Chase && to.magnitude < 20f && Place.World.Sees(Eye, BeastEye)) Belief.Hear(Place.Standing(Position), 1.5f, 0.8f);
        }

        bool Take(List<Vector2Int> list, float reach)
        {
            for (int k = 0; k < list.Count; k++)
                if ((Place.World.Top(list[k]) - Position).magnitude < reach)
                {
                    list.RemoveAt(k);
                    return true;
                }
            return false;
        }

        void Use(Vector2Int c)
        {
            if (Held > 0 && AtPanel)
            {
                Set += Held;
                Held = 0;
                Noise(Position, 7f);
                News.Add(Set < Basement.Fuses ? $"{Set} of {Basement.Fuses} fuses in place" : "The power is back, and everything down here heard it. Run for the lift");
                if (Set == Basement.Fuses)
                {
                    PowerOn = true;
                    Noise(Position, 200f);
                    Seen = 0.6f;
                }
                return;
            }
            int near = NearLocker;
            if (near < 0) return;
            Hidden = near;
            Position = Place.World.Top(Place.Lockers[near].at);
            Position.y = 0f;
            Noise(Position, 4f);
            News.Add("door");
        }

        public bool AtPanel => Hidden < 0 && (Place.World.Top(Place.Panel) - Position).magnitude < 1.5f;

        public int NearLocker
        {
            get
            {
                if (Hidden >= 0) return -1;
                for (int k = 0; k < Place.Lockers.Count; k++)
                {
                    var l = Place.Lockers[k];
                    var at = new Vector3(l.at.x + 0.5f, 0f, l.at.y + 0.5f);
                    if ((at - Position).magnitude < 1.35f) return k;
                }
                return -1;
            }
        }

        void Fly()
        {
            for (int k = 0; k < Thrown.Count; k++)
            {
                var c = Thrown[k];
                if (c.Landed) continue;
                c.Velocity += Vector3.down * 9.8f * Dt;
                var next = c.At + c.Velocity * Dt;
                if (next.y > Basement.Ceiling - 0.05f && c.Velocity.y > 0f) c.Velocity.y = 0f;
                if (Place.World.At(next) > next.y)
                {
                    bool hitWall = Place.World.At(next) > c.At.y;
                    if (!hitWall || c.At.y < 0.15f)
                    {
                        c.Landed = true;
                        c.At = new Vector3(c.At.x, Place.World.At(c.At) + 0.06f, c.At.z);
                        Noise(c.At, 18f, 0.9f);
                        News.Add("can");
                    }
                    else c.Velocity = new Vector3(-c.Velocity.x * 0.25f, c.Velocity.y, -c.Velocity.z * 0.25f);
                }
                else c.At = next;
                Thrown[k] = c;
            }
        }

        // ───────────────────────────── Noise ─────────────────────────────

        /// <summary> Sound goes round corners: the creature hears it if the way on foot is shorter than its reach </summary>
        void Noise(Vector3 at, float reach, float trust = 0.75f)
        {
            NoiseAt = at;
            NoiseReach = reach;
            NoiseAge = 0f;
            if (!Awake || Mood == Mood.Chase || Mood == Mood.Dazzled) return;
            var cell = Place.Standing(at);
            if (!Place.Open(cell)) cell = Nearest(cell);
            Place.Flood(cell, fromNoise);
            int d = fromNoise[Basement.Index(Columns.CellOf(Beast))];
            if (d < 0 || d > reach) return;
            // From afar it only knows roughly where; clearly heard, it is nearly sure
            float faint = d / reach;
            var error = new Vector2Int(Mathf.RoundToInt(((float)random.NextDouble() - 0.5f) * faint * d * 0.6f), Mathf.RoundToInt(((float)random.NextDouble() - 0.5f) * faint * d * 0.6f));
            Belief.Hear(cell + error, 1f + d * 0.18f, trust * (1f - 0.5f * faint));
            away = 0f;
            if (Mood == Mood.Prowl)
            {
                Mood = Mood.Listen;
                Clock = 0f;
                News.Add("heard");
            }
            planClock = 0f;
        }

        Vector2Int Nearest(Vector2Int c)
        {
            for (int r = 1; r < 5; r++)
                for (int z = -r; z <= r; z++)
                    for (int x = -r; x <= r; x++)
                        if (Place.Open(c + new Vector2Int(x, z))) return c + new Vector2Int(x, z);
            return Place.Lift;
        }

        // ───────────────────────────── It ─────────────────────────────

        void It()
        {
            Clock += Dt;
            var here = Columns.CellOf(Beast);
            var you = Place.Standing(Position);
            beliefClock += Dt;
            bool tick = beliefClock >= BeliefStep;
            if (tick)
            {
                beliefClock -= BeliefStep;
                Place.Flood(here, fromBeast);
                Apart = fromBeast[Basement.Index(you)];
            }
            if (Mood == Mood.Dazzled)
            {
                if (tick) Belief.Spread(3f * BeliefStep);
                Facing = Quaternion.Euler(0f, Mathf.Sin(Clock * 9f) * 200f * Dt, 0f) * Facing;
                SeesYou = false;
                if (Clock > DazzledFor) Settle(Mood.Hunt);
                return;
            }
            Watch();
            if (tick)
            {
                if (Mood != Mood.Chase)
                {
                    Belief.Spread((Mood == Mood.Hunt ? 1.8f : 0.7f) * BeliefStep);
                    Belief.Look(BeastEye, Facing, PowerOn ? 14f : 8f, 60f);
                }
                if (Director) Direct();
            }

            if (Mood == Mood.Chase)
            {
                if (SeesYou) lost = 0f;
                else lost += Dt;
                // It saw which way you turned; after that it has to guess
                if (lost < 0.6f) Goal = you;
                else if (lost > 1.2f || here == Goal)
                {
                    Mood = Mood.Hunt;
                    Clock = 0f;
                    Belief.Certain(Goal);
                    News.Add("lost");
                }
                float reach = (Beast - Position).magnitude;
                if (reach < 1f && SeesYou || Hidden >= 0 && here == Place.Lockers[Hidden].front) Catch();
            }
            else
            {
                if (Mood == Mood.Hunt && Clock > 14f) Settle(Mood.Prowl);
                if (Mood == Mood.Listen && Clock > 0.7f) Settle(Mood.Hunt);
                if ((Beast - Position).magnitude < 0.75f && Hidden < 0) Catch();
            }
            if (Ending != Ending.None) return;

            // Doubt gathers in lockers: standing before a likely one, it looks inside
            if (Mood == Mood.Hunt || Mood == Mood.Prowl)
                for (int k = 0; k < Place.Lockers.Count; k++)
                {
                    var l = Place.Lockers[k];
                    if (l.front != here || Belief.At(l.at) < 0.035f) continue;
                    Facing = Vector3.RotateTowards(Facing, new Vector3(l.at.x - l.front.x, 0f, l.at.y - l.front.y), 5f * Dt, 0f);
                    Opening += Dt;
                    if (Opening < 1.6f) return;
                    Opening = 0f;
                    News.Add("open");
                    if (Hidden == k)
                    {
                        Catch();
                        return;
                    }
                    Belief.Empty(l.at);
                }
            Opening = 0f;
            Move(here);
        }

        void Settle(Mood m)
        {
            Mood = m;
            Clock = 0f;
        }

        void Catch()
        {
            Ending = Ending.Caught;
            News.Add("caught");
        }

        /// <summary> Seeing takes a moment, longer from afar, in the dark or if you crouch. A lit torch gives you away from far off </summary>
        void Watch()
        {
            var to = Position + Vector3.up * (Height - 0.25f) - BeastEye;
            float d = to.magnitude;
            var flat = new Vector3(to.x, 0f, to.z);
            bool chasing = Mood == Mood.Chase;
            float reach = chasing ? 20f : Torch || PowerOn ? 16f : Sneaking ? 4.5f : 7.5f;
            bool inView = d < 1.8f || Vector3.Angle(Facing, flat) < (chasing ? 85f : 55f);
            SeesYou = Awake && Hidden < 0 && d < reach && inView && Place.World.Sees(BeastEye, Position + Vector3.up * (Height - 0.25f));
            Seen = Mathf.Clamp01(Seen + (SeesYou ? 0.8f + 3f * (1f - d / reach) : -0.35f) * Dt);
            if (Seen < 1f || chasing || !SeesYou) return;
            Settle(Mood.Chase);
            Chases++;
            lost = 0f;
            away = 0f;
            News.Add("seen");
        }

        /// <summary>
        ///     Fear needs rests. After a long time close to you it is drawn elsewhere, and after a long time far away it gets
        ///     a hunch, never an exact place
        /// </summary>
        void Direct()
        {
            if (!Awake) return;
            if (Mood != Mood.Chase) Menace = Mathf.Clamp01(Menace + (Apart >= 0 && Apart < 10 ? 1f / 22f : -1f / 40f) * BeliefStep);
            farFor = Apart > 20 ? farFor + BeliefStep : 0f;
            if (Menace >= 1f && away <= 0f && Mood != Mood.Chase)
            {
                Menace = 0.3f;
                away = 16f;
                Settle(Mood.Prowl);
                News.Add("leaves");
            }
            if (away > 0f) away -= BeliefStep;
            if (farFor > 22f)
            {
                farFor = 0f;
                var c = Place.Standing(Position) + new Vector2Int(random.Next(-7, 8), random.Next(-7, 8));
                Belief.Hear(new Vector2Int(Mathf.Clamp(c.x, 1, Basement.Size - 2), Mathf.Clamp(c.y, 1, Basement.Size - 2)), 6f, 0.7f);
            }
        }

        void Move(Vector2Int here)
        {
            planClock -= Dt;
            if (Mood == Mood.Listen) return;
            if (planClock <= 0f || route == null)
            {
                planClock = Mood == Mood.Chase ? 0.15f : 0.8f;
                if (!Awake)
                {
                    if (here == Goal || route == null) Goal = Place.Standing(Place.World.Top(Place.Lamps[random.Next(Place.Lamps.Count)]));
                }
                else if (away > 0f)
                {
                    // The corridor corner furthest from you on foot
                    if (Apart < 24 || here == Goal)
                    {
                        Place.Flood(Place.Standing(Position), fromNoise);
                        int far = -1;
                        foreach (var c in Place.Lamps)
                            if (fromNoise[Basement.Index(c)] > far)
                            {
                                far = fromNoise[Basement.Index(c)];
                                Goal = c;
                            }
                    }
                }
                else if (Mood != Mood.Chase) Goal = Belief.Best(fromBeast);
                route = Place.World.Path(here, Goal, (a, b) => Place.World[b] > 0.1f ? float.PositiveInfinity : 0f);
            }
            var target = Mood == Mood.Chase && SeesYou ? Position : route != null && route.Count > 1 ? Place.World.Top(route[1]) : Place.World.Top(Goal);
            var to = target - Beast;
            to.y = 0f;
            if (route != null && route.Count > 1 && here == route[1]) route.RemoveAt(0);
            float speed = Mood == Mood.Chase ? 4f : Mood == Mood.Hunt ? 2.9f : 1.7f;
            if (to.magnitude < 0.05f)
            {
                // Nothing here: looks about
                Facing = Quaternion.Euler(0f, 110f * Dt, 0f) * Facing;
                return;
            }
            Facing = Vector3.RotateTowards(Facing, to.normalized, (Mood == Mood.Chase ? 9f : 4f) * Dt, 0f);
            var before = Beast;
            Beast = Place.World.Slide(Beast, to.normalized * Mathf.Min(to.magnitude, speed * Dt), 0.35f, 0.2f);
            float moved = (Beast - before).magnitude;
            BeastStride += moved;
            beastWalked += moved;
            if (beastWalked < 1.1f) return;
            beastWalked = 0f;
            News.Add("thud");
        }
    }
}
