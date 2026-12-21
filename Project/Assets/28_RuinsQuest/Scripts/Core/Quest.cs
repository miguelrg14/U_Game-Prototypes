// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using UnityEngine;
using Prototypes.Shared;

namespace Prototypes.RuinsQuest
{
    public struct Command
    {
        public Vector3 Move; // in the world, up to length 1
        public bool Run, Jump, Attack, Roll;
        public Guard Lock; // whom to face
    }

    public enum HeroState { Free, Swing, Roll, Climb, Hurt, Dead }

    public sealed class Hero
    {
        public const int MaxHealth = 6;
        public const float Radius = 0.35f, Tall = 1.8f, Step = 0.35f, Walk = 3.6f, Run = 6.2f, JumpSpeed = 7f, Gravity = 22f, Reach = 2.2f;
        public const float RollTime = 0.5f, RollSafe = 0.36f, ClimbTime = 0.45f;

        public Vector3 Position, Velocity, Facing = Vector3.forward;
        public HeroState State;
        public float Clock; // time in the current state
        public int Health = MaxHealth, Combo;
        public float Stamina = 1f, Stride, LastSwing = 9f;
        public bool Grounded = true, Landed, Again;
        public Vector3 From, To; // a climb
        public bool Safe => State == HeroState.Roll && Clock < RollSafe || State == HeroState.Dead || State == HeroState.Climb || State == HeroState.Hurt;
        public Vector3 Chest => Position + Vector3.up * 1.2f;
    }

    public enum GuardState { Idle, Chase, WindUp, Strike, Recover, Stunned, Dead }

    public sealed class Guard
    {
        public Room Room;
        public bool Boss;
        public Vector3 Home, Position, Facing = Vector3.back;
        public GuardState State;
        public float Clock, Stride, Flash, Around, Rest;
        public int Health;
        public bool Heavy; // a slow blow all around, which only the boss has
        public List<Vector2Int> Route;
        public float RouteAge;

        public int MaxHealth => Boss ? 16 : 4;
        public float Radius => Boss ? 0.6f : 0.4f;
        public float Range => Heavy ? 3.3f : Boss ? 2.5f : 1.8f;
        public float WindUp => Heavy ? 0.95f : Boss ? 0.6f : 0.55f;
        public bool Alive => State != GuardState.Dead;
        public bool Awake => Alive && State != GuardState.Idle;
        public void Go(GuardState s)
        {
            State = s;
            Clock = 0f;
        }
    }

    /// <summary> The adventure itself, sixty steps a second and with no drawing in it: the hero, the guards, crates, keys and gates </summary>
    public sealed class Quest
    {
        public const float Dt = 1f / 60f;

        public readonly Ruins Ruins;
        public readonly Hero Hero = new Hero();
        public readonly List<Guard> Guards = new List<Guard>();
        public readonly bool[] Keys = new bool[Ruins.Keys];
        public readonly List<(Vector3 at, float age)> Hearts = new List<(Vector3, float)>();
        public Room Room { get; private set; }
        public Vector3 Checkpoint;
        public bool Won;
        public float Time;
        public int Deaths, Slain, PushCount;
        public float PushClock;
        /// <summary> What happened in the last step, for the screen and for sounds </summary>
        public readonly List<string> News = new List<string>();
        public int MaxAttackers = 1;

        readonly System.Random random;
        Columns World => Ruins.World;

        public Quest(int seed)
        {
            Ruins = new Ruins(seed);
            random = new System.Random(seed * 31 + 7);
            Room = Ruins.Start;
            Hero.Position = Checkpoint = World.Top(Room.Middle);
            var out0 = Room.Doors[0].Middle - Hero.Position;
            Hero.Facing = new Vector3(out0.x, 0f, out0.z).normalized;
            foreach (var room in Ruins.Rooms)
                for (int k = 0; k < room.Guards; k++)
                {
                    var g = new Guard { Room = room, Boss = room.Kind == RoomKind.Relic };
                    g.Health = g.MaxHealth;
                    g.Around = k % 2 == 0 ? 1f : -1f;
                    for (int tries = 0; tries < 200; tries++)
                    {
                        var c = room.Corner + new Vector2Int(2 + random.Next(Ruins.Inner - 4), 2 + random.Next(Ruins.Inner - 4));
                        if (g.Boss) c = room.Middle;
                        if (World[c] > 0f || !g.Boss && Guards.Exists(o => (o.Position - World.Top(c)).magnitude < 1.5f)) continue;
                        g.Position = g.Home = World.Top(c);
                        break;
                    }
                    Guards.Add(g);
                }
        }

        public bool KeyShown(int k)
        {
            var room = Ruins.KeyRooms[k];
            if (Keys[k]) return false;
            return room.Kind == RoomKind.Crate ? room.Pressed : room.Kind != RoomKind.Guarded || !Guards.Exists(g => g.Room == room && g.Alive);
        }

        public bool RelicShown => !Guards.Exists(g => g.Boss && g.Alive);

        public void Step(Command c)
        {
            News.Clear();
            Time += Dt;
            MoveHero(c);
            foreach (var g in Guards) MoveGuard(g);
            Separate();
            World_();
        }

        // ───────────────────────────── The hero ─────────────────────────────

        void Go(HeroState s)
        {
            Hero.State = s;
            Hero.Clock = 0f;
        }

        void MoveHero(Command c)
        {
            var h = Hero;
            h.Clock += Dt;
            h.LastSwing += Dt;
            h.Landed = false;
            var wish = Vector3.ClampMagnitude(new Vector3(c.Move.x, 0f, c.Move.z), 1f);
            bool run = c.Run && wish.sqrMagnitude > 0.1f && h.Stamina > 0f && h.State == HeroState.Free;
            h.Stamina = Mathf.Clamp01(h.Stamina + (run ? -0.18f : 0.35f) * Dt);
            Vector3 toFoe = c.Lock != null && c.Lock.Alive ? Flat(c.Lock.Position - h.Position).normalized : Vector3.zero;

            switch (h.State)
            {
                case HeroState.Dead:
                    if (h.Clock > 1.8f) Return();
                    return;
                case HeroState.Climb:
                {
                    // Up first, then over the edge
                    float t = h.Clock / Hero.ClimbTime;
                    h.Position = new Vector3(Mathf.Lerp(h.From.x, h.To.x, Mathf.Clamp01(t * 2f - 1f)), Mathf.Lerp(h.From.y, h.To.y, Mathf.SmoothStep(0f, 1f, t * 1.6f)), Mathf.Lerp(h.From.z, h.To.z, Mathf.Clamp01(t * 2f - 1f)));
                    if (t < 1f) return;
                    h.Position = h.To;
                    h.Velocity = Vector3.zero;
                    h.Grounded = true;
                    Go(HeroState.Free);
                    return;
                }
                case HeroState.Swing:
                {
                    const float hit = 0.13f, end = 0.36f;
                    if (h.Clock < hit + 0.05f) h.Velocity = h.Facing * 2.6f + Vector3.up * h.Velocity.y;
                    else h.Velocity = new Vector3(0f, h.Velocity.y, 0f);
                    if (c.Attack && h.Clock > 0.1f) h.Again = true;
                    if (h.Clock >= hit && h.Clock - Dt < hit) Strike();
                    if (h.Clock >= end)
                    {
                        h.LastSwing = 0f;
                        Go(HeroState.Free);
                        if (h.Again && h.Combo < 2)
                        {
                            h.Combo++;
                            Swing(wish, toFoe);
                        }
                    }
                    break;
                }
                case HeroState.Roll:
                    h.Velocity = h.Facing * Mathf.Lerp(8.5f, 3f, h.Clock / Hero.RollTime) + Vector3.up * h.Velocity.y;
                    if (h.Clock >= Hero.RollTime) Go(HeroState.Free);
                    break;
                case HeroState.Hurt:
                    h.Velocity = Vector3.MoveTowards(h.Velocity, Vector3.up * h.Velocity.y, 18f * Dt);
                    if (h.Clock > 0.4f) Go(HeroState.Free);
                    break;
                default:
                {
                    float speed = run ? Hero.Run : Hero.Walk;
                    var flat = Vector3.MoveTowards(Flat(h.Velocity), wish * speed, (h.Grounded ? 45f : 14f) * Dt);
                    h.Velocity = new Vector3(flat.x, h.Velocity.y, flat.z);
                    var face = toFoe != Vector3.zero && !run ? toFoe : wish;
                    if (face.sqrMagnitude > 0.01f) h.Facing = Vector3.RotateTowards(h.Facing, face.normalized, 14f * Dt, 0f);
                    if (c.Jump && Climb(wish.sqrMagnitude > 0.01f ? wish.normalized : h.Facing)) return;
                    if (h.Grounded && c.Roll && h.Stamina > 0.15f)
                    {
                        h.Stamina -= 0.2f;
                        if (wish.sqrMagnitude > 0.01f) h.Facing = wish.normalized;
                        Go(HeroState.Roll);
                    }
                    else if (h.Grounded && c.Attack)
                    {
                        h.Combo = h.LastSwing < 0.35f && h.Combo < 2 ? h.Combo + 1 : 0;
                        Swing(wish, toFoe);
                    }
                    else if (h.Grounded && c.Jump)
                    {
                        h.Velocity.y = Hero.JumpSpeed;
                        h.Grounded = false;
                    }
                    break;
                }
            }

            h.Velocity.y -= Hero.Gravity * Dt;
            var before = h.Position;
            h.Position = World.Slide(h.Position, h.Velocity * Dt, Hero.Radius, h.Grounded ? Hero.Step : 0.05f);
            h.Stride += Flat(h.Position - before).magnitude;
            Push(wish);
            float ground = World.Ground(h.Position, Hero.Radius * 0.8f, h.Grounded ? Hero.Step : 0.05f);
            h.Position.y += h.Velocity.y * Dt;
            // Kept on the ground when it drops by less than a step
            if (h.Position.y <= ground || h.Grounded && h.Velocity.y <= 0f && h.Position.y - ground < Hero.Step)
            {
                h.Landed = !h.Grounded && h.Velocity.y < -5f;
                h.Position.y = ground;
                h.Velocity.y = 0f;
                h.Grounded = true;
            }
            else h.Grounded = false;
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        void Swing(Vector3 wish, Vector3 toFoe)
        {
            var h = Hero;
            if (toFoe != Vector3.zero) h.Facing = toFoe;
            else
            {
                if (wish.sqrMagnitude > 0.01f) h.Facing = wish.normalized;
                // A little help: turns to whoever is about in front
                Guard best = null;
                foreach (var g in Guards)
                {
                    var to = Flat(g.Position - h.Position);
                    if (g.Alive && to.magnitude < 3.2f && Vector3.Angle(h.Facing, to) < 70f && (best == null || to.sqrMagnitude < Flat(best.Position - h.Position).sqrMagnitude)) best = g;
                }
                if (best != null) h.Facing = Flat(best.Position - h.Position).normalized;
            }
            h.Again = false;
            Go(HeroState.Swing);
        }

        void Strike()
        {
            foreach (var g in Guards)
            {
                var to = Flat(g.Position - Hero.Position);
                if (!g.Alive || to.magnitude - g.Radius > 1.75f || Vector3.Angle(Hero.Facing, to) > 65f || Mathf.Abs(g.Position.y - Hero.Position.y) > 1.2f) continue;
                g.Health -= Hero.Combo == 2 ? 2 : 1;
                g.Flash = 0.15f;
                News.Add("hit");
                if (g.Health <= 0)
                {
                    g.Go(GuardState.Dead);
                    Slain++;
                    News.Add(g.Boss ? "The warden falls. The relic is yours to take" : "slain");
                    if (random.NextDouble() < 0.5 || Hero.Health <= 2) Hearts.Add((g.Position, 0f));
                }
                // The boss only flinches at the third blow, and never once its own is coming
                else if (!g.Boss || Hero.Combo == 2 && g.State != GuardState.WindUp)
                {
                    g.Position = World.Slide(g.Position, to.normalized * 0.35f, g.Radius, 0.3f);
                    g.Go(GuardState.Stunned);
                }
                else if (g.State == GuardState.Idle) g.Go(GuardState.Chase);
            }
        }

        /// <summary> Whether a ledge ahead can be reached from here, and the climb onto it begun </summary>
        bool Climb(Vector3 dir)
        {
            var h = Hero;
            for (float d = 0.45f; d < 0.95f; d += 0.1f)
            {
                var c = Columns.CellOf(h.Position + dir * d);
                float top = World[c], up = top - h.Position.y;
                if (up <= Hero.Step) continue;
                if (up > Hero.Reach || !World.Inside(c.x, c.y) || Ruins.Wall[c.x, c.y] || top >= Ruins.CageHeight && Built(c) < top) return false;
                h.From = h.Position;
                h.To = new Vector3(Mathf.Clamp(h.Position.x + dir.x * 0.9f, c.x + 0.3f, c.x + 0.7f), top, Mathf.Clamp(h.Position.z + dir.z * 0.9f, c.y + 0.3f, c.y + 0.7f));
                h.Facing = dir;
                Go(HeroState.Climb);
                return true;
            }
            return false;
        }

        float Built(Vector2Int c) => Ruins.Built[c.x, c.y];

        /// <summary> Leaning on the crate for a moment moves it a cell </summary>
        void Push(Vector3 wish)
        {
            var room = Room;
            if (room == null || room.Kind != RoomKind.Crate || room.Pressed || Hero.State != HeroState.Free || !Hero.Grounded || Hero.Position.y > 0.3f) return;
            var to = Flat(World.Top(room.Crate) - Hero.Position);
            var way = Mathf.Abs(to.x) > Mathf.Abs(to.z) ? new Vector2Int((int)Mathf.Sign(to.x), 0) : new Vector2Int(0, (int)Mathf.Sign(to.z));
            float along = Mathf.Max(Mathf.Abs(to.x), Mathf.Abs(to.z)), beside = Mathf.Min(Mathf.Abs(to.x), Mathf.Abs(to.z));
            if (along > 0.5f + Hero.Radius + 0.06f || beside > 0.45f || wish.x * way.x + wish.z * way.y < 0.8f)
            {
                PushClock = 0f;
                return;
            }
            PushClock += Dt;
            if (PushClock < 0.22f) return;
            PushClock = 0f;
            var next = room.Crate + way;
            if (!room.Has(next) || World[next] > 0f) return;
            World[room.Crate] = 0f;
            room.Crate = next;
            World[next] = Ruins.CrateHeight;
            PushCount++;
            News.Add("push");
            if (next != room.Plate) return;
            room.Pressed = true;
            World[room.KeyAt] = 0f;
            News.Add("The plate sinks and the cage opens");
        }

        void Harm(Vector3 from, int damage)
        {
            if (Hero.Safe) return;
            Hero.Health -= damage;
            var away = Flat(Hero.Position - from).normalized;
            Hero.Velocity = away * 7f;
            News.Add("ouch");
            Go(Hero.Health > 0 ? HeroState.Hurt : HeroState.Dead);
            if (Hero.Health > 0) return;
            Deaths++;
            News.Add("You fall. Back to the way in");
        }

        void Return()
        {
            Hero.Position = Checkpoint;
            Hero.Velocity = Vector3.zero;
            Hero.Health = Hero.MaxHealth;
            Hero.Grounded = true;
            Hero.Stamina = 1f;
            Go(HeroState.Free);
            foreach (var g in Guards)
                if (g.Alive && g.Awake)
                {
                    g.Position = g.Home;
                    g.Health = g.MaxHealth;
                    g.Go(GuardState.Idle);
                }
        }

        // ───────────────────────────── Guards ─────────────────────────────

        void MoveGuard(Guard g)
        {
            g.Clock += Dt;
            g.Flash -= Dt;
            g.Rest -= Dt;
            if (!g.Alive) return;
            var to = Flat(Hero.Position - g.Position);
            float far = to.magnitude;
            bool near = Hero.State != HeroState.Dead && g.Room.Has(Columns.CellOf(Hero.Position));
            switch (g.State)
            {
                case GuardState.Idle:
                    // Hears close by, sees further in front
                    if (near && (far < 3.5f || far < 9f && Vector3.Angle(g.Facing, to) < 75f && World.Sees(g.Position + Vector3.up * 1.5f, Hero.Chest)))
                    {
                        g.Go(GuardState.Chase);
                        News.Add("seen");
                    }
                    else if (Flat(g.Home - g.Position).magnitude > 0.3f) Walk(g, g.Home, 1.6f);
                    else g.Facing = Quaternion.Euler(0f, Mathf.Sin(Time * 0.7f + g.Home.x) * 60f * Dt, 0f) * g.Facing;
                    break;
                case GuardState.Chase:
                {
                    if (!near)
                    {
                        if (g.Clock > 2.5f) g.Go(GuardState.Idle);
                        break;
                    }
                    g.Clock = 0f;
                    int busy = 0;
                    foreach (var o in Guards)
                        if (o.State == GuardState.WindUp || o.State == GuardState.Strike) busy++;
                    Turn(g, to, 7f);
                    if (far < g.Range - 0.2f && g.Rest <= 0f && Mathf.Abs(Hero.Position.y - g.Position.y) < 1.2f)
                    {
                        if (busy < MaxAttackers)
                        {
                            g.Heavy = g.Boss && random.NextDouble() < 0.4;
                            g.Go(GuardState.WindUp);
                        }
                    }
                    // Whoever cannot strike yet goes round at a distance instead of queueing in front
                    if (busy >= MaxAttackers || g.Rest > 0f)
                    {
                        var side = Vector3.Cross(Vector3.up, to.normalized) * g.Around;
                        float hold = g.Range + 1.1f;
                        var target = g.Position + (side + to.normalized * Mathf.Clamp(far - hold, -1f, 1f) * 1.5f).normalized;
                        var was = g.Position;
                        Walk(g, target, g.Boss ? 1.6f : 2.1f, false);
                        if ((g.Position - was).magnitude < 0.3f * Dt) g.Around = -g.Around;
                    }
                    else if (far > g.Range - 0.5f) Walk(g, Hero.Position, g.Boss ? 2.8f : 3.2f);
                    break;
                }
                case GuardState.WindUp:
                    if (g.Clock < g.WindUp - 0.15f) Turn(g, to, 5f);
                    if (g.Clock >= g.WindUp)
                    {
                        g.Go(GuardState.Strike);
                        if (far - Hero.Radius < g.Range && (g.Heavy || Vector3.Angle(g.Facing, to) < 50f) && Mathf.Abs(Hero.Position.y - g.Position.y) < 1.2f) Harm(g.Position, g.Boss ? 2 : 1);
                    }
                    break;
                case GuardState.Strike:
                    if (g.Clock > 0.18f) g.Go(GuardState.Recover);
                    break;
                case GuardState.Recover:
                    if (g.Clock > (g.Heavy ? 1.1f : 0.65f))
                    {
                        g.Rest = 0.5f + (float)random.NextDouble() * 0.9f;
                        g.Go(GuardState.Chase);
                    }
                    break;
                case GuardState.Stunned:
                    if (g.Clock > 0.45f) g.Go(GuardState.Chase);
                    break;
            }
        }

        static void Turn(Guard g, Vector3 to, float speed)
        {
            if (to.sqrMagnitude > 0.001f) g.Facing = Vector3.RotateTowards(g.Facing, to.normalized, speed * Dt, 0f);
        }

        void Walk(Guard g, Vector3 target, float speed, bool route = true)
        {
            var to = target;
            if (route && !World.Sees(g.Position + Vector3.up * 0.45f, target + Vector3.up * 0.45f))
            {
                g.RouteAge -= Dt;
                if (g.Route == null || g.RouteAge <= 0f)
                {
                    g.RouteAge = 0.5f;
                    g.Route = World.Path(Columns.CellOf(g.Position), Columns.CellOf(target), (a, b) => World[b] - World[a] > 0.3f || !g.Room.Has(b) ? float.PositiveInfinity : 0f);
                }
                if (g.Route != null && g.Route.Count > 1)
                {
                    to = World.Top(g.Route[1]);
                    if (Flat(to - g.Position).magnitude < 0.3f) g.Route.RemoveAt(0);
                }
            }
            var way = Flat(to - g.Position);
            if (way.magnitude < 0.02f) return;
            var before = g.Position;
            var next = World.Slide(g.Position, way.normalized * Mathf.Min(way.magnitude, speed * Dt), g.Radius, 0.3f);
            if (!g.Room.Has(Columns.CellOf(next))) return;
            next.y = World.Ground(next, 0.2f, 0.3f);
            g.Position = next;
            g.Stride += Flat(next - before).magnitude;
            if (g.State == GuardState.Idle) Turn(g, way, 5f);
        }

        /// <summary> Nobody stands inside anybody </summary>
        void Separate()
        {
            for (int i = 0; i < Guards.Count; i++)
            {
                var a = Guards[i];
                if (!a.Alive) continue;
                for (int j = i + 1; j < Guards.Count; j++)
                {
                    var b = Guards[j];
                    if (!b.Alive || a.Room != b.Room) continue;
                    var d = Flat(b.Position - a.Position);
                    float over = a.Radius + b.Radius + 0.3f - d.magnitude;
                    if (over <= 0f) continue;
                    var push = (d.sqrMagnitude > 1e-6f ? d.normalized : Vector3.right) * over * 0.5f;
                    a.Position = World.Slide(a.Position, -push, a.Radius, 0.3f);
                    b.Position = World.Slide(b.Position, push, b.Radius, 0.3f);
                }
                if (Hero.State == HeroState.Dead || Hero.State == HeroState.Climb || Hero.State == HeroState.Roll || Mathf.Abs(Hero.Position.y - a.Position.y) > 1.5f) continue;
                var h = Flat(Hero.Position - a.Position);
                float close = a.Radius + Hero.Radius - h.magnitude;
                if (close > 0f) Hero.Position = World.Slide(Hero.Position, (h.sqrMagnitude > 1e-6f ? h.normalized : Vector3.forward) * close, Hero.Radius, 0.05f);
            }
        }

        // ───────────────────────────── Rooms, keys and gates ─────────────────────────────

        void World_()
        {
            var cell = Columns.CellOf(Hero.Position);
            var room = Ruins.RoomAt(cell);
            if (room != null && room != Room)
            {
                // An unsolved crate goes back to its place, so that it can never be lost
                if (Room != null && Room.Kind == RoomKind.Crate && !Room.Pressed && Room.Crate != Room.CrateHome)
                {
                    World[Room.Crate] = 0f;
                    Room.Crate = Room.CrateHome;
                    World[Room.Crate] = Ruins.CrateHeight;
                }
                Room = room;
                Checkpoint = Hero.Position;
                Checkpoint.y = World.Ground(Checkpoint, 0.2f, 0.3f);
            }
            for (int k = 0; k < Ruins.Keys; k++)
                if (KeyShown(k) && Near(World.Top(Ruins.KeyRooms[k].KeyAt), 0.9f))
                {
                    Keys[k] = true;
                    News.Add($"{KeyName(k)} key found");
                }
            foreach (var d in Ruins.Doors)
                if (!d.Open && Keys[d.Lock] && Near(d.Middle, 2.4f))
                {
                    d.Open = true;
                    foreach (var c in d.Cells) World[c] = 0f;
                    News.Add($"The {KeyName(d.Lock).ToLowerInvariant()} gate opens");
                }
            for (int i = Hearts.Count - 1; i >= 0; i--)
            {
                Hearts[i] = (Hearts[i].at, Hearts[i].age + Dt);
                if (Hero.Health >= Hero.MaxHealth || Hero.State == HeroState.Dead || Hearts[i].age < 0.4f || !Near(Hearts[i].at, 1f)) continue;
                Hero.Health++;
                Hearts.RemoveAt(i);
                News.Add("heart");
            }
            if (!Won && RelicShown && Near(World.Top(Ruins.Relic.Middle), 1f))
            {
                Won = true;
                News.Add("The relic is found");
            }
        }

        bool Near(Vector3 at, float reach) => Hero.State != HeroState.Dead && Flat(at - Hero.Position).magnitude < reach && Mathf.Abs(at.y - Hero.Position.y) < 1f;

        public static string KeyName(int k) => k == 0 ? "Amber" : k == 1 ? "Jade" : "Violet";
    }
}
