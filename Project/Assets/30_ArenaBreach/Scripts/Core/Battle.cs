// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Prototypes.Shared;

namespace Prototypes.ArenaBreach
{
    public struct Orders
    {
        public Vector3 Move; // in the world, up to length 1
        public float Yaw, Pitch; // where the eyes point, before recoil
        public bool Fire, Reload, Jump, Slide;
        public int Weapon; // 1 to 3, 0 to keep the one in hand
    }

    public sealed class Weapon
    {
        public string Name;
        public int Magazine, Pellets = 1;
        public float Every, Damage, Spread, Reload, Near = 999f; // full damage up to this distance
        public bool Automatic, Pierces;
        public Vector2 Kick; // degrees up, and how far it wanders sideways
    }

    public enum Kind { Trooper, Rusher, Marksman }
    public enum Role { Hold, Flank, Press }
    public enum Doing { Arrive, Move, Hide, Peek, Aim, Fire }

    public sealed class Robot
    {
        public Kind Kind;
        public Vector3 Position, Facing = Vector3.back, AimAt;
        public float Health, Height = 1.7f, Clock, Stride, Flash, ThinkIn, Tracking, NextShot, SeenAgo = 9f;
        public Doing Doing;
        public Role Role;
        public Vector2Int Spot, PeekFrom; // where it hides, and where it steps out to shoot
        public bool Crouched, HasSpot;
        public int Shots, Bursts, Id;
        public List<Vector2Int> Route;

        public float MaxHealth => Kind == Kind.Rusher ? 80f : Kind == Kind.Marksman ? 45f : 60f;
        public float Speed => Kind == Kind.Rusher ? 5f : Kind == Kind.Marksman ? 3.2f : 3.8f;
        public float Ideal => Kind == Kind.Rusher ? 5f : Kind == Kind.Marksman ? 22f : 12f;
        public Vector3 Eye => Position + Vector3.up * (Height - 0.12f);
        public void Go(Doing d)
        {
            Doing = d;
            Clock = 0f;
        }
    }

    public struct Bullet
    {
        public Vector3 At, Velocity;
        public float Damage, Life;
        public bool Heavy, Whizzed;
    }

    public enum Mark { Wall, Hit, Head, Kill, Shot, RobotShot, Hurt, Whiz }

    /// <summary> Holding a yard against waves of robots. The rules, the guns and the bullets; the robots' thinking is in Squad </summary>
    public sealed class Battle
    {
        public const float Dt = 1f / 60f, Radius = 0.35f, Gravity = 22f;
        public const int Waves = 6;

        public static readonly Weapon[] Weapons =
        {
            new Weapon { Name = "Rifle", Magazine = 30, Every = 0.1f, Damage = 14f, Spread = 0.35f, Reload = 1.5f, Automatic = true, Kick = new Vector2(0.62f, 0.5f) },
            new Weapon { Name = "Scatter", Magazine = 6, Every = 0.85f, Damage = 10f, Pellets = 9, Spread = 4.2f, Reload = 2f, Near = 9f, Kick = new Vector2(3.4f, 0.6f) },
            new Weapon { Name = "Rail", Magazine = 1, Every = 0.2f, Damage = 95f, Reload = 1.4f, Pierces = true, Kick = new Vector2(4.5f, 0f) }
        };

        public readonly Arena Arena;
        public readonly Squad Squad;
        public readonly List<Robot> Robots = new List<Robot>();
        public readonly List<Bullet> Bullets = new List<Bullet>();
        public readonly List<Vector3> Repairs = new List<Vector3>();
        /// <summary> What the screen and the speakers need to know about the last step </summary>
        public readonly List<(Mark mark, Vector3 at, Vector3 from)> Marks = new List<(Mark, Vector3, Vector3)>();

        // You
        public Vector3 Position, Velocity;
        public float Yaw, Pitch, Health = 100f, Height = 1.7f, Stride, Reloading, Cool, Sliding, HurtAgo = 9f, FiredAgo = 9f;
        public Vector2 Recoil; // degrees the barrel is off from where the eyes point
        public bool Grounded = true;
        public int Held;
        public readonly int[] Rounds = Weapons.Select(w => w.Magazine).ToArray();
        public int RailCells = 6, Burst;
        bool triggerWas;

        public int Wave, Kills, Shots, Hits, Heads;
        public float Time, Break = 2f, DamageTaken;
        public bool Lost, Won;
        readonly System.Random random;
        int ids;

        public Battle(int seed, bool tactics = true)
        {
            Arena = new Arena(seed);
            random = new System.Random(seed * 17 + 1);
            Squad = new Squad(this, random) { Tactics = tactics };
            // At the foot of the middle platform
            var d = Arena.Flood(new Vector2Int(22, 2));
            var best = Enumerable.Range(0, d.Length).Where(i => d[i] > 0 && World[i % Arena.Size, i / Arena.Size] == 0f)
                .OrderBy(i => (new Vector2(i % Arena.Size, i / Arena.Size) - new Vector2(15f, 22f)).sqrMagnitude).First();
            Position = World.Top(new Vector2Int(best % Arena.Size, best / Arena.Size));
            Yaw = 90f;
        }

        public Columns World => Arena.World;
        public Weapon Gun => Weapons[Held];
        public Vector3 Eye => Position + Vector3.up * (Height - 0.12f);
        public Vector3 Aim => Quaternion.Euler(Pitch - Recoil.y, Yaw + Recoil.x, 0f) * Vector3.forward;
        public bool Over => Lost || Won;

        public void Step(Orders o)
        {
            Marks.Clear();
            if (Over) return;
            Time += Dt;
            HurtAgo += Dt;
            FiredAgo += Dt;
            Walk(o);
            Shoot(o);
            Squad.Step();
            Fly();
            for (int i = Repairs.Count - 1; i >= 0; i--)
                if (Health < 100f && (Repairs[i] - Position).magnitude < 1.1f)
                {
                    Health = Mathf.Min(100f, Health + 25f);
                    Repairs.RemoveAt(i);
                }
            Next();
        }

        void Next()
        {
            if (Robots.Count > 0) return;
            if (Wave == Waves)
            {
                Won = true;
                return;
            }
            Break -= Dt;
            if (Break > 0f) return;
            Break = 4f;
            Wave++;
            RailCells = 6;
            // Through the gates furthest from you
            var gates = Arena.Gates.OrderByDescending(g => (World.Top(g) - Position).sqrMagnitude).Take(4).ToArray();
            int n = 2 + Wave;
            for (int k = 0; k < n; k++)
            {
                var kind = k == 1 && Wave > 1 || k == 4 ? Kind.Rusher : k == 2 && Wave > 2 || k == 6 ? Kind.Marksman : Kind.Trooper;
                Spawn(kind, World.Top(gates[k % gates.Length]) + new Vector3((k / gates.Length) * 1.1f - 0.5f, 0f, 0f));
            }
        }

        public Robot Spawn(Kind kind, Vector3 at)
        {
            var r = new Robot { Kind = kind, Position = at, Id = ids++, NextShot = 0f };
            r.Health = r.MaxHealth;
            r.Facing = new Vector3(Position.x - at.x, 0f, Position.z - at.z).normalized;
            Robots.Add(r);
            return r;
        }

        // ───────────────────────────── Moving ─────────────────────────────

        void Walk(Orders o)
        {
            Yaw = o.Yaw;
            Pitch = Mathf.Clamp(o.Pitch, -85f, 85f);
            var wish = Vector3.ClampMagnitude(new Vector3(o.Move.x, 0f, o.Move.z), 1f);
            var flat = new Vector3(Velocity.x, 0f, Velocity.z);
            Sliding -= Dt;
            if (o.Slide && Grounded && Sliding < -0.5f && flat.magnitude > 4f)
            {
                Sliding = 0.65f;
                flat = flat.normalized * 10.5f;
            }
            bool slides = Sliding > 0f;
            Height = Mathf.MoveTowards(Height, slides ? 1.05f : 1.7f, 6f * Dt);
            if (slides) flat = Vector3.MoveTowards(flat, Vector3.zero, 7f * Dt);
            else flat = Vector3.MoveTowards(flat, wish * 6.4f, (Grounded ? 55f : 16f) * Dt);
            Velocity = new Vector3(flat.x, Velocity.y - Gravity * Dt, flat.z);
            if (o.Jump && Grounded)
            {
                Velocity.y = 7.4f;
                Grounded = false;
                Sliding = Mathf.Min(Sliding, 0f);
            }
            var before = Position;
            Position = World.Slide(Position, Velocity * Dt, Radius, Grounded ? Arena.Step : 0.05f);
            var moved = Position - before;
            // Speed lost against a wall is lost
            if (moved.magnitude < flat.magnitude * Dt * 0.98f) Velocity = new Vector3(moved.x / Dt, Velocity.y, moved.z / Dt);
            Stride += moved.magnitude;
            float ground = World.Ground(Position, Radius * 0.8f, Grounded ? Arena.Step : 0.05f);
            Position.y += Velocity.y * Dt;
            if (Position.y <= ground || Grounded && Velocity.y <= 0f && Position.y - ground < Arena.Step)
            {
                Position.y = ground;
                Velocity.y = 0f;
                Grounded = true;
            }
            else Grounded = false;
        }

        // ───────────────────────────── Shooting ─────────────────────────────

        /// <summary> How far shots may stray now, in degrees: more on the run and in the air </summary>
        public float Spread => Gun.Spread + (Gun.Pellets > 1 ? 0f : new Vector3(Velocity.x, 0f, Velocity.z).magnitude * 0.12f + (Grounded ? 0f : 1.6f));

        void Shoot(Orders o)
        {
            if (o.Weapon > 0 && o.Weapon - 1 != Held)
            {
                Held = o.Weapon - 1;
                Reloading = 0f;
                Cool = 0.3f;
                Burst = 0;
            }
            Cool -= Dt;
            // The barrel comes back by itself once the trigger rests
            if (FiredAgo > Gun.Every * 1.4f)
            {
                Recoil = Vector2.MoveTowards(Recoil, Vector2.zero, (2f + Recoil.magnitude * 7f) * Dt);
                if (FiredAgo > 0.3f) Burst = 0;
            }
            if (Reloading > 0f)
            {
                Reloading -= Dt;
                if (Reloading <= 0f)
                {
                    Rounds[Held] = Gun.Magazine;
                    if (Held == 2) RailCells--;
                }
            }
            else if ((o.Reload || Rounds[Held] == 0) && Rounds[Held] < Gun.Magazine && (Held != 2 || RailCells > 0)) Reloading = Gun.Reload;
            bool fresh = o.Fire && !triggerWas;
            triggerWas = o.Fire;
            if (!o.Fire || !fresh && !Gun.Automatic || Cool > 0f || Reloading > 0f || Rounds[Held] == 0) return;
            Rounds[Held]--;
            Cool = Gun.Every;
            FiredAgo = 0f;
            Shots++;
            var eye = Eye;
            var aim = Quaternion.LookRotation(Aim);
            bool any = false;
            for (int k = 0; k < Gun.Pellets; k++)
            {
                float a = (float)random.NextDouble() * Mathf.PI * 2f, off = Mathf.Sqrt((float)random.NextDouble()) * Spread;
                any |= Trace(eye, aim * Quaternion.Euler(Mathf.Sin(a) * off, Mathf.Cos(a) * off, 0f) * Vector3.forward);
            }
            if (any) Hits++;
            Recoil += Pattern(Held, Burst++);
            Squad.HearShot(eye);
        }

        /// <summary>
        ///     The kick of each round of a burst, always the same, so it can be learned: up at first, then swinging from side
        ///     to side
        /// </summary>
        public static Vector2 Pattern(int weapon, int shot)
        {
            var w = Weapons[weapon];
            float up = w.Kick.x * (shot < 9 ? 1f : 0.22f), side = shot < 4 ? 0f : w.Kick.y * Mathf.Sin((shot - 4) * 0.55f);
            return new Vector2(side, up);
        }

        bool Trace(Vector3 from, Vector3 dir)
        {
            World.Raycast(from, dir, 80f, out float wall, out _);
            var struck = new List<(float d, Robot r, bool head)>();
            foreach (var r in Robots)
                if (Strikes(from, dir, r, out float d, out bool head) && d < wall) struck.Add((d, r, head));
            struck.Sort((a, b) => a.d.CompareTo(b.d));
            foreach (var (d, r, head) in struck)
            {
                float damage = Gun.Damage * (head ? 2f : 1f) * (d <= Gun.Near ? 1f : Mathf.Max(0.25f, 1f - (d - Gun.Near) / 14f));
                r.Health -= damage;
                r.Flash = 0.12f;
                if (head) Heads++;
                Marks.Add((r.Health <= 0f ? Mark.Kill : head ? Mark.Head : Mark.Hit, from + dir * d, from));
                Squad.Struck(r);
                if (!Gun.Pierces)
                {
                    Marks.Add((Mark.Shot, from + dir * d, from));
                    break;
                }
            }
            if (Gun.Pierces || struck.Count == 0)
            {
                Marks.Add((Mark.Shot, from + dir * wall, from));
                Marks.Add((Mark.Wall, from + dir * wall, from));
            }
            for (int i = Robots.Count - 1; i >= 0; i--)
                if (Robots[i].Health <= 0f)
                {
                    Kills++;
                    if (random.NextDouble() < 0.45) Repairs.Add(Robots[i].Position);
                    Robots.RemoveAt(i);
                }
            return struck.Count > 0;
        }

        /// <summary> A ray against an upright body and the ball of its head </summary>
        public static bool Strikes(Vector3 from, Vector3 dir, Robot r, out float distance, out bool head)
        {
            distance = 0f;
            var centre = r.Position + Vector3.up * (r.Height - 0.12f);
            float along = Vector3.Dot(centre - from, dir);
            head = along > 0f && (from + dir * along - centre).sqrMagnitude < 0.19f * 0.19f;
            if (head)
            {
                distance = along;
                return true;
            }
            var flat = new Vector2(dir.x, dir.z);
            var to = new Vector2(r.Position.x - from.x, r.Position.z - from.z);
            float a = flat.sqrMagnitude, b = Vector2.Dot(flat, to), c = to.sqrMagnitude - 0.36f * 0.36f, inside = b * b - a * c;
            if (a < 1e-6f || inside < 0f) return false;
            distance = (b - Mathf.Sqrt(inside)) / a;
            if (distance < 0f) return false;
            float y = from.y + dir.y * distance - r.Position.y;
            return y > 0f && y < r.Height - 0.25f;
        }

        // ───────────────────────────── Bullets ─────────────────────────────

        public void Launch(Robot r, Vector3 dir, float speed, float damage, bool heavy)
        {
            Bullets.Add(new Bullet { At = r.Eye + dir * 0.5f, Velocity = dir * speed, Damage = damage, Life = 2f, Heavy = heavy });
            Marks.Add((Mark.RobotShot, r.Eye, r.Eye + dir));
        }

        void Fly()
        {
            for (int i = Bullets.Count - 1; i >= 0; i--)
            {
                var b = Bullets[i];
                float length = b.Velocity.magnitude * Dt;
                var dir = b.Velocity.normalized;
                bool wall = World.Raycast(b.At, dir, length, out float free, out _);
                // The nearest it passes to your middle line within this step
                var low = Position + Vector3.up * 0.25f;
                float best = 99f, along = 0f;
                for (int k = 0; k <= 4; k++)
                {
                    var p = b.At + dir * free * k / 4f;
                    float y = Mathf.Clamp(p.y, low.y, Position.y + Height - 0.2f);
                    float d = (p - new Vector3(Position.x, y, Position.z)).magnitude;
                    if (d >= best) continue;
                    best = d;
                    along = free * k / 4f;
                }
                if (best < 0.3f)
                {
                    Health -= b.Damage;
                    DamageTaken += b.Damage;
                    HurtAgo = 0f;
                    Marks.Add((Mark.Hurt, b.At + dir * along, b.At - dir * 5f));
                    if (Health <= 0f) Lost = true;
                    Bullets.RemoveAt(i);
                    continue;
                }
                if (best < 1.2f && !b.Whizzed)
                {
                    b.Whizzed = true;
                    Marks.Add((Mark.Whiz, b.At, b.At));
                }
                b.At += dir * length;
                b.Life -= Dt;
                if (wall) Marks.Add((Mark.Wall, b.At - dir * (length - free), b.At));
                if (wall || b.Life <= 0f) Bullets.RemoveAt(i);
                else Bullets[i] = b;
            }
        }
    }
}
