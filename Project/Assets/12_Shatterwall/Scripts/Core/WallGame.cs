// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Prototypes.Shatterwall
{
    public enum Power { Wide, Multi, Slow }
    public enum WallState { Serving, Playing, Cleared, Lost }

    public sealed class Ball
    {
        public Vector2 Position, Velocity;
    }

    public sealed class Brick
    {
        public int X, Y, Health;
        public bool Steel;
        public Rect Rect;
    }

    public sealed class Drop
    {
        public Vector2 Position;
        public Power Power;
    }

    /// <summary>
    ///     Bat and ball against a wall of bricks. Where the ball meets the bat sets the angle it leaves at, from
    ///     straight up in the middle to 60° at the ends, so the player aims with the bat. The ball speeds up a little
    ///     with each brick. It moves in small sub-steps and bounces off the side of a brick it overlaps least, so it
    ///     never tunnels through. Some bricks take more hits, steel ones none; some drop a power-up
    /// </summary>
    public sealed class WallGame
    {
        public const float HalfWidth = 7f, Top = 18f, BatY = 1f, BatHeight = 0.35f;
        public const float NormalBat = 2.4f, WideBat = 3.8f, BallRadius = 0.2f;
        public const float StartSpeed = 9f, MaxSpeed = 15f, SpeedPerHit = 0.08f, MaxAngle = 60f;
        public const float BatSpeed = 16f, DropSpeed = 4f, DropChance = 0.14f, PowerSeconds = 12f;
        public const int Columns = 12, StartLives = 3;
        public const float BrickW = 2f * HalfWidth / Columns, BrickH = 0.55f, WallTop = Top - 2.5f;

        public static readonly string[][] Layouts =
        {
            new[] { "333333333333", "222222222222", "222222222222", "111111111111", "111111111111", "111111111111" },
            new[] { "1..2222222..1", "11.3....3.11", "1112.##.2111", "111222222111", "..11111111..", "...111111..." },
            new[] { "#3#3#3#3#3#3", "222222222222", "1.1.1.1.1.1.", ".2.2.2.2.2.2", "111111111111", "##..2222..##" },
        };

        public float BatX, BatWidth = NormalBat;
        public readonly List<Ball> Balls = new List<Ball>();
        public readonly List<Brick> Bricks = new List<Brick>();
        public readonly List<Drop> Drops = new List<Drop>();
        public float Speed = StartSpeed;
        public int Lives = StartLives, Score, Level;
        public WallState State = WallState.Serving;
        public float WideTimer, SlowTimer;
        public int BatHits;
        public int Breakable { get; private set; }

        readonly System.Random random;

        public event Action<Vector2, int> BrickBroken; // centre, row
        public event Action<Vector2> Bounced;
        public event Action<Power> PoweredUp;

        public WallGame(int seed, int level = 0)
        {
            random = new System.Random(seed);
            LoadLevel(level);
        }

        float Next() => (float)random.NextDouble();

        public void LoadLevel(int level)
        {
            Level = level;
            Bricks.Clear();
            Drops.Clear();
            var rows = Layouts[level % Layouts.Length];
            Breakable = 0;
            for (int y = 0; y < rows.Length; y++)
            for (int x = 0; x < Columns && x < rows[y].Length; x++)
            {
                char c = rows[y][x];
                if (c == '.') continue;
                var b = new Brick { X = x, Y = y, Steel = c == '#', Health = c == '#' ? 1 : c - '0' };
                b.Rect = new Rect(-HalfWidth + x * BrickW + 0.04f, WallTop - (y + 1) * BrickH + 0.04f, BrickW - 0.08f, BrickH - 0.08f);
                Bricks.Add(b);
                if (!b.Steel) Breakable++;
            }
            Speed = StartSpeed + 0.5f * level;
            Serve();
        }

        public void Serve()
        {
            Balls.Clear();
            Balls.Add(new Ball { Position = new Vector2(BatX, BatY + BatHeight / 2f + BallRadius) });
            State = WallState.Serving;
        }

        public void Launch()
        {
            if (State != WallState.Serving) return;
            State = WallState.Playing;
            Balls[0].Velocity = Leave(0.15f) * Speed;
        }

        /// <summary> Direction off the bat for a hit at a share of its half width: −1 left end … +1 right end </summary>
        public static Vector2 Leave(float offset)
        {
            float a = Mathf.Clamp(offset, -1f, 1f) * MaxAngle * Mathf.Deg2Rad;
            return new Vector2(Mathf.Sin(a), Mathf.Cos(a));
        }

        float CurrentSpeed => Speed * (SlowTimer > 0f ? 0.65f : 1f);

        public void Step(float move, bool launch, float dt)
        {
            if (State == WallState.Cleared || State == WallState.Lost) return;
            BatX = Mathf.Clamp(BatX + Mathf.Clamp(move, -1f, 1f) * BatSpeed * dt, -HalfWidth + BatWidth / 2f, HalfWidth - BatWidth / 2f);
            WideTimer = Mathf.Max(0f, WideTimer - dt);
            SlowTimer = Mathf.Max(0f, SlowTimer - dt);
            BatWidth = Mathf.MoveTowards(BatWidth, WideTimer > 0f ? WideBat : NormalBat, 4f * dt);
            if (State == WallState.Serving)
            {
                Balls[0].Position = new Vector2(BatX, BatY + BatHeight / 2f + BallRadius);
                if (launch) Launch();
                return;
            }

            foreach (var ball in Balls.ToArray()) MoveBall(ball, dt);
            Balls.RemoveAll(b => b.Position.y < -1f);
            MoveDrops(dt);

            if (Breakable == 0) State = WallState.Cleared;
            else if (Balls.Count == 0)
            {
                Lives--;
                WideTimer = SlowTimer = 0f;
                if (Lives <= 0) State = WallState.Lost;
                else Serve();
            }
        }

        void MoveBall(Ball ball, float dt)
        {
            // Keep the speed exact whatever happened before (bounces only turn the ball)
            ball.Velocity = ball.Velocity.normalized * CurrentSpeed;
            float distance = CurrentSpeed * dt;
            int steps = Mathf.Max(1, Mathf.CeilToInt(distance / (BallRadius * 0.5f)));
            for (int s = 0; s < steps; s++)
            {
                ball.Position += ball.Velocity * dt / steps;
                Vector2 p = ball.Position;
                if (p.x < -HalfWidth + BallRadius && ball.Velocity.x < 0f || p.x > HalfWidth - BallRadius && ball.Velocity.x > 0f)
                {
                    ball.Velocity.x = -ball.Velocity.x;
                    Bounced?.Invoke(p);
                }
                if (p.y > Top - BallRadius && ball.Velocity.y > 0f)
                {
                    ball.Velocity.y = -ball.Velocity.y;
                    Bounced?.Invoke(p);
                }
                // The bat: only from above, and the place it lands sets the way out
                if (ball.Velocity.y < 0f && p.y - BallRadius <= BatY + BatHeight / 2f && p.y > BatY - BatHeight / 2f &&
                    Mathf.Abs(p.x - BatX) <= BatWidth / 2f + BallRadius)
                {
                    ball.Velocity = Leave((p.x - BatX) / (BatWidth / 2f)) * CurrentSpeed;
                    BatHits++;
                    ball.Position.y = BatY + BatHeight / 2f + BallRadius;
                    Bounced?.Invoke(p);
                }
                if (HitBrick(ball)) Bounced?.Invoke(ball.Position);
            }
        }

        bool HitBrick(Ball ball)
        {
            Vector2 p = ball.Position;
            foreach (var b in Bricks)
            {
                var r = b.Rect;
                float cx = Mathf.Clamp(p.x, r.xMin, r.xMax), cy = Mathf.Clamp(p.y, r.yMin, r.yMax);
                if ((p.x - cx) * (p.x - cx) + (p.y - cy) * (p.y - cy) > BallRadius * BallRadius) continue;
                // Bounce off the side it reaches least far into
                float overlapX = Mathf.Min(p.x + BallRadius - r.xMin, r.xMax - (p.x - BallRadius));
                float overlapY = Mathf.Min(p.y + BallRadius - r.yMin, r.yMax - (p.y - BallRadius));
                if (overlapX < overlapY)
                {
                    ball.Velocity.x = p.x < r.center.x ? -Mathf.Abs(ball.Velocity.x) : Mathf.Abs(ball.Velocity.x);
                    ball.Position.x += p.x < r.center.x ? -overlapX : overlapX;
                }
                else
                {
                    ball.Velocity.y = p.y < r.center.y ? -Mathf.Abs(ball.Velocity.y) : Mathf.Abs(ball.Velocity.y);
                    ball.Position.y += p.y < r.center.y ? -overlapY : overlapY;
                }
                if (!b.Steel)
                {
                    b.Health--;
                    Score += 10;
                    if (b.Health <= 0)
                    {
                        Bricks.Remove(b);
                        Breakable--;
                        Score += 40 * (6 - Mathf.Min(b.Y, 5));
                        Speed = Mathf.Min(MaxSpeed, Speed + SpeedPerHit);
                        BrickBroken?.Invoke(r.center, b.Y);
                        if (Next() < DropChance) Drops.Add(new Drop { Position = r.center, Power = (Power)random.Next(3) });
                    }
                }
                return true;
            }
            return false;
        }

        void MoveDrops(float dt)
        {
            for (int i = Drops.Count - 1; i >= 0; i--)
            {
                var d = Drops[i];
                d.Position.y -= DropSpeed * dt;
                if (Mathf.Abs(d.Position.y - BatY) < 0.4f && Mathf.Abs(d.Position.x - BatX) < BatWidth / 2f + 0.3f)
                {
                    Apply(d.Power);
                    Drops.RemoveAt(i);
                }
                else if (d.Position.y < -1f) Drops.RemoveAt(i);
            }
        }

        public void Apply(Power power)
        {
            PoweredUp?.Invoke(power);
            switch (power)
            {
                case Power.Wide:
                    WideTimer = PowerSeconds;
                    break;
                case Power.Slow:
                    SlowTimer = PowerSeconds;
                    break;
                default:
                    // Every ball in play splits into three, 20° apart
                    foreach (var b in Balls.ToArray())
                    {
                        if (State != WallState.Playing) break;
                        for (int k = -1; k <= 1; k += 2)
                        {
                            Vector2 v = Quaternion.Euler(0f, 0f, 20f * k) * b.Velocity;
                            if (Mathf.Abs(v.y) < 0.2f * v.magnitude) v.y = Mathf.Sign(v.y == 0f ? 1f : v.y) * 0.3f * v.magnitude;
                            Balls.Add(new Ball { Position = b.Position, Velocity = v });
                        }
                    }
                    break;
            }
        }

        /// <summary>
        ///     Where a ball will cross the bat's height, folding its path at the side walls and the top. Bricks are
        ///     left out, so it is exact once the ball is below the wall and heading down
        /// </summary>
        public static float LandingX(Vector2 p, Vector2 v)
        {
            float y = BatY + BatHeight / 2f + BallRadius;
            float time;
            if (v.y < 0f) time = (p.y - y) / -v.y;
            else time = (Top - BallRadius - p.y) / v.y + (Top - BallRadius - y) / v.y;
            float x = p.x + v.x * time;
            // Fold into [−w, w] like a light ray between two mirrors
            float w = HalfWidth - BallRadius;
            float span = 4f * w;
            float m = Mathf.Repeat(x + w, span);
            return m <= 2f * w ? m - w : 3f * w - m;
        }
    }

    /// <summary>
    ///     Moves the bat under the lowest ball that is coming down, placed so the ball leaves towards a column with
    ///     bricks left, a different one with each return; catches power-ups when no ball is close; launches at once
    /// </summary>
    public static class WallBot
    {
        public static (float move, bool launch) Steer(WallGame g)
        {
            Ball target = null;
            float soonest = float.MaxValue;
            foreach (var b in g.Balls)
            {
                if (b.Velocity.y >= 0f) continue;
                float t = (b.Position.y - WallGame.BatY) / -b.Velocity.y;
                if (t < soonest)
                {
                    soonest = t;
                    target = b;
                }
            }
            if (target == null && g.Balls.Count > 0) target = g.Balls[0];
            float goal = g.BatX;
            if (target != null)
            {
                float land = g.State == WallState.Serving ? g.BatX : WallGame.LandingX(target.Position, target.Velocity);
                // Aim: the offset on the bat that sends the ball towards a column with bricks left. Which one changes
                // with the score and each return off the bat, so the ball never settles into a loop that misses the last bricks
                var columns = new List<int>();
                foreach (var br in g.Bricks)
                    if (!br.Steel && !columns.Contains(br.X)) columns.Add(br.X);
                columns.Sort();
                int col = columns.Count == 0 ? WallGame.Columns / 2 : columns[(g.Score / 10 + g.BatHits * 5) % columns.Count];
                float colX = -WallGame.HalfWidth + (col + 0.5f) * WallGame.BrickW;
                float dx = colX - land;
                float dy = WallGame.WallTop - 3f - WallGame.BatY;
                float angle = Mathf.Clamp(Mathf.Atan2(dx, dy) * Mathf.Rad2Deg, -45f, 45f);
                float offset = angle / WallGame.MaxAngle;
                goal = land - offset * g.BatWidth / 2f * 0.8f;
            }
            if (g.Drops.Count > 0 && soonest > 0.8f)
            {
                foreach (var d in g.Drops)
                    if (d.Position.y < 6f) goal = d.Position.x;
            }
            float diff = goal - g.BatX;
            return (Mathf.Abs(diff) < 0.03f ? 0f : Mathf.Clamp(diff * 6f, -1f, 1f), true);
        }
    }
}
