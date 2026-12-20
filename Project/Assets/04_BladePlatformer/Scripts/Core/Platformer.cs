// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Prototypes.BladePlatformer
{
    /// <summary> A tile map: '#' solid, '^' spikes, 'G' goal, 'P' player start, 'w' 'c' 'h' enemies. One tile is 1 m </summary>
    public sealed class TileMap
    {
        public readonly int Width, Height;
        readonly char[,] tiles;
        public readonly Vector2 PlayerStart;
        public readonly Vector2 Goal;
        public readonly List<(char kind, Vector2 at)> Spawns = new List<(char, Vector2)>();

        public TileMap(string map)
        {
            var rows = map.Replace("\r", "").Trim('\n').Split('\n');
            Height = rows.Length;
            foreach (var r in rows) Width = Mathf.Max(Width, r.Length);
            tiles = new char[Width, Height];
            for (int row = 0; row < Height; row++)
                for (int x = 0; x < Width; x++)
                {
                    int y = Height - 1 - row;
                    char c = x < rows[row].Length ? rows[row][x] : '.';
                    tiles[x, y] = c == '#' || c == '^' ? c : '.';
                    var centre = new Vector2(x + 0.5f, y);
                    if (c == 'P') PlayerStart = centre;
                    else if (c == 'G') Goal = centre;
                    else if (c == 'w' || c == 'c' || c == 'h') Spawns.Add((c, centre));
                }
        }

        public char At(int x, int y) => x < 0 || x >= Width ? '#' : y < 0 || y >= Height ? '.' : tiles[x, y];
        public bool Solid(int x, int y) => At(x, y) == '#';
        public bool Spike(int x, int y) => At(x, y) == '^';

        public bool Overlaps(Rect r, Func<int, int, bool> test)
        {
            for (int x = Mathf.FloorToInt(r.xMin); x <= Mathf.FloorToInt(r.xMax - 1e-4f); x++)
                for (int y = Mathf.FloorToInt(r.yMin); y <= Mathf.FloorToInt(r.yMax - 1e-4f); y++)
                    if (test(x, y)) return true;
            return false;
        }
    }

    /// <summary>
    ///     A box that moves through the tile map one axis at a time: x first, then y, each move cut short at the first
    ///     solid tile. Position is the middle of the bottom edge
    /// </summary>
    public class Body
    {
        public Vector2 Position, Velocity;
        public Vector2 Size;
        public bool Grounded, HitWall;
        public int Facing = 1;

        public Rect Box => new Rect(Position.x - Size.x / 2f, Position.y, Size.x, Size.y);

        public void Move(TileMap map, Vector2 delta)
        {
            HitWall = false;
            if (delta.x != 0f)
            {
                Position.x += delta.x;
                var box = Box;
                if (map.Overlaps(box, map.Solid))
                {
                    // Back off to the tile edge
                    Position.x = delta.x > 0f ? Mathf.Floor(box.xMax - 1e-4f) - Size.x / 2f : Mathf.Floor(box.xMin) + 1f + Size.x / 2f;
                    Velocity.x = 0f;
                    HitWall = true;
                }
            }
            Grounded = false;
            if (delta.y != 0f)
            {
                Position.y += delta.y;
                var box = Box;
                if (map.Overlaps(box, map.Solid))
                {
                    if (delta.y < 0f)
                    {
                        Position.y = Mathf.Floor(box.yMin) + 1f;
                        Grounded = true;
                    }
                    else Position.y = Mathf.Floor(box.yMax - 1e-4f) - Size.y;
                    Velocity.y = 0f;
                }
            }
            if (!Grounded) Grounded = map.Overlaps(new Rect(Box.x, Position.y - 0.02f, Size.x, 0.02f), map.Solid) && Velocity.y <= 0f;
        }

        public bool GroundAhead(TileMap map) =>
            map.Solid(Mathf.FloorToInt(Position.x + Facing * (Size.x / 2f + 0.1f)), Mathf.FloorToInt(Position.y - 0.5f));
    }

    public struct PlayerInput
    {
        public float Move;   // −1 … 1
        public bool Jump;    // pressed this step
        public bool JumpHeld;
        public bool Dash;    // pressed this step
        public bool Attack;  // pressed this step
    }

    public enum AttackPhase { None, Startup, Active, Recovery }

    public sealed class Player : Body
    {
        public const float RunSpeed = 8f, Acceleration = 70f, AirAcceleration = 45f;
        public const float Gravity = 42f, JumpHeight = 3.2f, JumpCutGravity = 2.6f, MaxFall = 22f;
        public const float Coyote = 0.1f, JumpBuffer = 0.12f;
        public const float DashSpeed = 22f, DashTime = 0.15f, DashCooldown = 0.45f;
        public const float AttackStartup = 0.05f, AttackActive = 0.1f, AttackRecovery = 0.18f;
        public const int MaxHealth = 5;

        public static float JumpSpeed => Mathf.Sqrt(2f * Gravity * JumpHeight);

        public int Health = MaxHealth;
        public float Invulnerable;
        public float SinceGrounded, SinceJumpPressed = 99f;
        public float DashLeft, DashCooldownLeft;
        public bool AirDashUsed;
        public AttackPhase Attack;
        public float AttackTime;
        public int AttackId;      // so one swing hits each enemy once
        public float Stun;        // after being hit, no control

        public Player(Vector2 at)
        {
            Position = at;
            Size = new Vector2(0.7f, 1.4f);
        }

        public Rect AttackBox => new Rect(Facing > 0 ? Position.x : Position.x - 1.6f, Position.y + 0.2f, 1.6f, 1.1f);

        public void Step(TileMap map, PlayerInput input, float dt)
        {
            Invulnerable = Mathf.Max(0f, Invulnerable - dt);
            DashCooldownLeft = Mathf.Max(0f, DashCooldownLeft - dt);
            SinceGrounded = Grounded ? 0f : SinceGrounded + dt;
            SinceJumpPressed = input.Jump ? 0f : SinceJumpPressed + dt;
            if (Grounded) AirDashUsed = false;

            // Attack phases run on their own clock
            if (input.Attack && Attack == AttackPhase.None)
            {
                Attack = AttackPhase.Startup;
                AttackTime = 0f;
                AttackId++;
            }
            if (Attack != AttackPhase.None)
            {
                AttackTime += dt;
                Attack = AttackTime < AttackStartup ? AttackPhase.Startup
                    : AttackTime < AttackStartup + AttackActive ? AttackPhase.Active
                    : AttackTime < AttackStartup + AttackActive + AttackRecovery ? AttackPhase.Recovery
                    : AttackPhase.None;
            }

            if (Stun > 0f)
            {
                Stun -= dt;
                Velocity.y = Mathf.Max(Velocity.y - Gravity * dt, -MaxFall);
                Move(map, Velocity * dt);
                return;
            }

            if (input.Dash && DashCooldownLeft <= 0f && !(AirDashUsed && !Grounded))
            {
                DashLeft = DashTime;
                DashCooldownLeft = DashCooldown;
                if (!Grounded) AirDashUsed = true;
                if (input.Move != 0f) Facing = input.Move > 0f ? 1 : -1;
            }
            if (DashLeft > 0f)
            {
                // A dash ignores gravity and input
                float t = Mathf.Min(DashLeft, dt);
                DashLeft -= dt;
                Velocity = new Vector2(Facing * DashSpeed, 0f);
                Move(map, Velocity * t);
                if (DashLeft <= 0f) Velocity.x = Facing * RunSpeed;
                return;
            }

            if (input.Move != 0f && Attack == AttackPhase.None) Facing = input.Move > 0f ? 1 : -1;
            float target = input.Move * RunSpeed * (Attack == AttackPhase.None || !Grounded ? 1f : 0.3f);
            Velocity.x = Mathf.MoveTowards(Velocity.x, target, (Grounded ? Acceleration : AirAcceleration) * dt);

            // Jump: buffered presses and a little time after leaving a ledge both count
            if (SinceJumpPressed <= JumpBuffer && SinceGrounded <= Coyote && Velocity.y <= 0f)
            {
                Velocity.y = JumpSpeed;
                SinceJumpPressed = 99f;
                SinceGrounded = 99f;
                Grounded = false;
            }
            float g = Velocity.y > 0f && !input.JumpHeld ? Gravity * JumpCutGravity : Gravity;
            // Exact for constant gravity over the step
            float vy = Velocity.y;
            Velocity.y = Mathf.Max(vy - g * dt, -MaxFall);
            Move(map, new Vector2(Velocity.x * dt, (vy + Velocity.y) * 0.5f * dt));
        }
    }

    public enum EnemyKind { Walker, Charger, Hopper }

    public sealed class Enemy : Body
    {
        public EnemyKind Kind;
        public int Health;
        public float Timer, Flash;
        public int LastHitBy = -1;
        public bool Charging, WindingUp;

        public Enemy(EnemyKind kind, Vector2 at)
        {
            Kind = kind;
            Position = at;
            Size = kind == EnemyKind.Charger ? new Vector2(1.2f, 1.1f) : new Vector2(0.9f, 0.9f);
            Health = kind == EnemyKind.Walker ? 2 : 3;
            Facing = -1;
        }

        public void Step(TileMap map, Player player, float dt)
        {
            Flash = Mathf.Max(0f, Flash - dt);
            Timer -= dt;
            Vector2 toPlayer = player.Position - Position;
            switch (Kind)
            {
                case EnemyKind.Walker:
                    // Patrol, turning at walls and ledges
                    if (Grounded && (!GroundAhead(map) || HitWall)) Facing = -Facing;
                    Velocity.x = Facing * 2f;
                    break;
                case EnemyKind.Charger:
                    if (Charging)
                    {
                        Velocity.x = Facing * 12f;
                        if (Timer <= 0f || HitWall || Grounded && !GroundAhead(map))
                        {
                            Charging = false;
                            Timer = 0.8f;
                            Velocity.x = 0f;
                        }
                    }
                    else if (WindingUp)
                    {
                        Velocity.x = 0f;
                        if (Timer <= 0f)
                        {
                            WindingUp = false;
                            Charging = true;
                            Timer = 0.6f;
                        }
                    }
                    else
                    {
                        Velocity.x = 0f;
                        // Sees the player on about the same level, within 7 m
                        if (Timer <= 0f && Mathf.Abs(toPlayer.x) < 7f && Mathf.Abs(toPlayer.y) < 1f)
                        {
                            Facing = toPlayer.x > 0f ? 1 : -1;
                            WindingUp = true;
                            Timer = 0.5f;
                        }
                    }
                    break;
                case EnemyKind.Hopper:
                    if (Grounded)
                    {
                        Velocity.x = 0f;
                        if (Timer <= 0f && Mathf.Abs(toPlayer.x) < 9f)
                        {
                            Facing = toPlayer.x > 0f ? 1 : -1;
                            Velocity = new Vector2(Facing * 4f, 11f);
                            Timer = 1.4f;
                        }
                    }
                    break;
            }
            Velocity.y = Mathf.Max(Velocity.y - Player.Gravity * dt, -Player.MaxFall);
            Move(map, Velocity * dt);
        }
    }

    public enum RunState { Playing, Won, Dead }

    /// <summary> One level: the player, the enemies, hits both ways, spikes, the goal, a clock </summary>
    public sealed class Level
    {
        public readonly TileMap Map;
        public readonly Player Player;
        public readonly List<Enemy> Enemies = new List<Enemy>();
        public RunState State { get; private set; } = RunState.Playing;
        public float Time { get; private set; }
        public int Kills { get; private set; }
        public event Action<Vector2> EnemyHit, EnemyKilled, PlayerHurt;

        public Level(string map)
        {
            Map = new TileMap(map);
            Player = new Player(Map.PlayerStart);
            foreach (var (kind, at) in Map.Spawns)
                Enemies.Add(new Enemy(kind == 'w' ? EnemyKind.Walker : kind == 'c' ? EnemyKind.Charger : EnemyKind.Hopper, at));
        }

        public void Hurt(Vector2 from, int damage = 1)
        {
            if (Player.Invulnerable > 0f || Player.DashLeft > 0f) return;
            Player.Health -= damage;
            Player.Invulnerable = 1f;
            Player.Stun = 0.25f;
            Player.Velocity = new Vector2(Mathf.Sign(Player.Position.x - from.x + 1e-4f) * 7f, 8f);
            PlayerHurt?.Invoke(Player.Position);
            if (Player.Health <= 0) State = RunState.Dead;
        }

        public void Step(PlayerInput input, float dt)
        {
            if (State != RunState.Playing) return;
            Time += dt;
            Player.Step(Map, input, dt);
            if (Map.Overlaps(Player.Box, Map.Spike)) Hurt(Player.Position + Vector2.down, 1);
            if (Player.Position.y < -3f)
            {
                Player.Health = 0;
                State = RunState.Dead;
                return;
            }

            for (int i = Enemies.Count - 1; i >= 0; i--)
            {
                var e = Enemies[i];
                e.Step(Map, Player, dt);
                if (Player.Attack == AttackPhase.Active && e.LastHitBy != Player.AttackId && Player.AttackBox.Overlaps(e.Box))
                {
                    e.LastHitBy = Player.AttackId;
                    e.Health--;
                    e.Flash = 0.15f;
                    e.Velocity = new Vector2(Player.Facing * 6f, 4f);
                    e.Charging = e.WindingUp = false;
                    e.Timer = 0.6f;
                    EnemyHit?.Invoke(e.Box.center);
                    if (e.Health <= 0)
                    {
                        Enemies.RemoveAt(i);
                        Kills++;
                        EnemyKilled?.Invoke(e.Box.center);
                        continue;
                    }
                }
                if (e.Position.y < -3f)
                {
                    Enemies.RemoveAt(i);
                    continue;
                }
                if (e.Box.Overlaps(Player.Box)) Hurt(e.Position);
            }
            if (State == RunState.Playing && Vector2.Distance(Player.Position, Map.Goal) < 0.8f) State = RunState.Won;
        }

        /// <summary>
        ///     The course, built from a ground profile so every step and gap is known to be within a jump (3.2 m up,
        ///     about 6 m across at a run): pits, a spike strip, steps, and one enemy of each kind on the way
        /// </summary>
        public static string BuildCourse()
        {
            // (from x, to x inclusive, ground height, what is on it)
            var profile = new (int from, int to, int height, char top)[]
            {
                (0, 9, 2, '.'), (10, 12, 0, '.'), (13, 20, 2, '.'), (21, 28, 3, '.'), (29, 40, 4, '.'),
                (41, 43, 0, '.'), (44, 52, 3, '.'), (53, 55, 3, '^'), (56, 64, 3, '.'), (65, 67, 4, '.'),
                (68, 79, 5, '.'),
            };
            var spawns = new Dictionary<int, char> { [2] = 'P', [36] = 'w', [49] = 'h', [62] = 'c', [76] = 'G' };
            const int width = 80, height = 9;
            var rows = new char[height][];
            for (int row = 0; row < height; row++) rows[row] = new string('.', width).ToCharArray();
            foreach (var (from, to, h, top) in profile)
                for (int x = from; x <= to; x++)
                {
                    for (int y = 0; y < h; y++) rows[height - 1 - y][x] = '#';
                    if (top == '^') rows[height - 1 - h][x] = '^';
                    if (spawns.TryGetValue(x, out char s)) rows[height - 1 - h][x] = s;
                }
            var text = new System.Text.StringBuilder();
            foreach (var r in rows) text.Append(r).Append('\n');
            return text.ToString();
        }
    }
}

namespace Prototypes.BladePlatformer
{
    /// <summary>
    ///     Runs right, jumps at steps, gaps and spikes, swings at anything close ahead. Shows the course can be
    ///     finished and drives the attract mode
    /// </summary>
    public static class CourseBot
    {
        public static PlayerInput Steer(Level level)
        {
            var p = level.Player;
            var map = level.Map;
            var input = new PlayerInput { Move = 1f, JumpHeld = true };
            foreach (var e in level.Enemies)
            {
                float dx = e.Position.x - p.Position.x, dy = e.Position.y - p.Position.y;
                if (dx > -0.5f && dx < 2.2f && Mathf.Abs(dy) < 1.6f) input.Attack = true;
            }
            if (p.Grounded)
            {
                int ahead = Mathf.FloorToInt(p.Position.x + 1.1f), feet = Mathf.FloorToInt(p.Position.y + 0.1f);
                bool wall = map.Solid(ahead, feet);
                bool gap = !map.Solid(ahead, feet - 1);
                bool spikes = map.Spike(ahead, feet) || map.Spike(ahead + 1, feet);
                if (wall || gap || spikes) input.Jump = true;
            }
            return input;
        }
    }
}
