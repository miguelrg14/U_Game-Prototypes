// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Prototypes.DuneDash
{
    public enum ObstacleKind { SmallRocks, BigRock, LowHawk, MidHawk, HighHawk }
    public enum RunState { Ready, Running, Over }

    public struct Obstacle
    {
        public ObstacleKind Kind;
        public float X;      // left edge, in world distance
        public float Width, Bottom, Top;
        public bool Flying => Kind >= ObstacleKind.LowHawk;
    }

    /// <summary>
    ///     An endless runner. A fox runs right at a speed that rises from 8 to 20 m/s; rocks sit on the ground and
    ///     hawks fly at three heights. Jump (hold for higher: gravity is lighter while rising with the key held),
    ///     duck to pass under the middle hawk, and press down in the air to drop fast. Obstacles are spaced by time,
    ///     not distance: the gap is never shorter than a full jump at the current speed plus a moment to react
    /// </summary>
    public sealed class DashGame
    {
        public const float Gravity = 70f, HoldGravityShare = 0.5f, JumpSpeed = 17f, FastFall = 140f;
        public const float StartSpeed = 8f, MaxSpeed = 20f, Acceleration = 0.12f;
        public const float RunnerWidth = 0.9f, StandHeight = 1.4f, DuckHeight = 0.75f, RunnerX = 0f;
        public const float ReactionTime = 0.32f;

        public float Distance, Speed = StartSpeed, Y, VelocityY;
        public bool Ducking, Holding;
        public RunState State = RunState.Ready;
        public float Time;
        public readonly List<Obstacle> Obstacles = new List<Obstacle>();
        public int Jumps, Ducks;

        readonly System.Random random;
        float nextX = 30f;

        public event Action Jumped, Crashed;
        public event Action<int> Milestone; // every 100 m

        public DashGame(int seed)
        {
            random = new System.Random(seed);
            Fill();
        }

        DashGame(DashGame o)
        {
            Distance = o.Distance;
            Speed = o.Speed;
            Y = o.Y;
            VelocityY = o.VelocityY;
            Ducking = o.Ducking;
            Holding = o.Holding;
            State = o.State;
            Obstacles.AddRange(o.Obstacles);
            nextX = float.MaxValue;
        }

        public DashGame Clone() => new DashGame(this);

        public bool Grounded => Y <= 0f && VelocityY <= 0f;
        public float Height => Ducking && Grounded ? DuckHeight : StandHeight;
        public float Score => Distance;

        /// <summary> Air time of a full, held jump: up with the light gravity, down with the full one </summary>
        public static float FullJumpTime
        {
            get
            {
                float up = JumpSpeed / (Gravity * HoldGravityShare);
                float peak = JumpSpeed * JumpSpeed / (2f * Gravity * HoldGravityShare);
                return up + Mathf.Sqrt(2f * peak / Gravity);
            }
        }

        public static float FullJumpHeight => JumpSpeed * JumpSpeed / (2f * Gravity * HoldGravityShare);
        public static float TapJumpHeight => JumpSpeed * JumpSpeed / (2f * Gravity);

        /// <summary> The shortest gap allowed between obstacles at a speed: a full jump plus time to react </summary>
        public static float MinGap(float speed) => speed * (FullJumpTime + ReactionTime);

        float Next() => (float)random.NextDouble();

        void Fill()
        {
            while (random != null && nextX < Distance + 80f)
            {
                // Spawn at the speed the runner will have when it gets there
                float speed = Mathf.Min(MaxSpeed, Speed + Acceleration * (nextX - Distance) / Mathf.Max(Speed, 1f));
                var kind = (ObstacleKind)(Distance < 300f ? random.Next(2) : random.Next(5));
                var o = new Obstacle { Kind = kind, X = nextX };
                switch (kind)
                {
                    case ObstacleKind.SmallRocks:
                        o.Width = 0.6f + 0.5f * random.Next(3);
                        o.Top = 0.9f;
                        break;
                    case ObstacleKind.BigRock:
                        o.Width = 1f + 0.5f * random.Next(2);
                        o.Top = 1.6f;
                        break;
                    case ObstacleKind.LowHawk:
                        o.Width = 1.1f; o.Bottom = 0.2f; o.Top = 0.95f;
                        break;
                    case ObstacleKind.MidHawk:
                        o.Width = 1.1f; o.Bottom = 0.95f; o.Top = 1.7f;
                        break;
                    default:
                        o.Width = 1.1f; o.Bottom = 1.8f; o.Top = 2.5f;
                        break;
                }
                Obstacles.Add(o);
                nextX += o.Width + MinGap(speed) * (1f + 0.9f * Next());
            }
        }

        public void Step(bool jump, bool down, float dt)
        {
            if (State == RunState.Over) return;
            if (State == RunState.Ready)
            {
                if (!jump) return;
                State = RunState.Running;
            }
            Time += dt;
            if (jump && Grounded)
            {
                VelocityY = JumpSpeed;
                Jumps++;
                Jumped?.Invoke();
            }
            Holding = jump;
            bool wasDucking = Ducking;
            Ducking = down;
            if (Ducking && !wasDucking && Grounded) Ducks++;

            float g = Gravity;
            if (VelocityY > 0f && Holding) g *= HoldGravityShare;
            if (!Grounded && down) g = FastFall;
            VelocityY -= g * dt;
            Y += VelocityY * dt;
            if (Y <= 0f)
            {
                Y = 0f;
                VelocityY = 0f;
            }

            int before = (int)(Distance / 100f);
            Speed = Mathf.Min(MaxSpeed, Speed + Acceleration * dt);
            Distance += Speed * dt;
            if ((int)(Distance / 100f) > before) Milestone?.Invoke((int)(Distance / 100f) * 100);

            foreach (var o in Obstacles)
                if (Hits(o))
                {
                    State = RunState.Over;
                    Crashed?.Invoke();
                    break;
                }
            Obstacles.RemoveAll(o => o.X + o.Width < Distance - 20f);
            Fill();
        }

        /// <summary> Box against box, with the runner's box shrunk a little for fairness </summary>
        public bool Hits(in Obstacle o)
        {
            const float give = 0.1f;
            float left = Distance + RunnerX - RunnerWidth / 2f + give, right = Distance + RunnerX + RunnerWidth / 2f - give;
            float bottom = Y + give, top = Y + Height - give;
            return right > o.X && left < o.X + o.Width && top > o.Bottom && bottom < o.Top;
        }

        public Obstacle? NextObstacle()
        {
            foreach (var o in Obstacles)
                if (o.X + o.Width > Distance + RunnerX - RunnerWidth / 2f) return o;
            return null;
        }
    }

    /// <summary>
    ///     Each step it asks a copy of the game: does running on as I am crash within the next second? If so, it tries
    ///     ducking, then a held jump, each followed by plain running, and takes the first that clears. If none clears
    ///     yet it waits, since a jump a moment later will; only at the last moment does it hop anyway. Holding a jump,
    ///     it keeps holding until the copy says letting go is safe
    /// </summary>
    public sealed class DashBot
    {
        public const float Horizon = 1f, SimStep = 1f / 120f;
        public string Choice = "running";
        bool holding, ducking;

        public (bool jump, bool down) Step(DashGame g)
        {
            if (g.State == RunState.Ready) return (true, false);
            if (!g.Grounded)
            {
                // In the air: keep holding while letting go would crash
                if (holding && !Safe(g, false, false, 0f)) return (true, false);
                holding = false;
                return (false, false);
            }
            if (ducking && !Safe(g, false, false, 0f)) return (false, true);
            ducking = false;
            float crash = TimeToCrash(g, false, false, 0f);
            if (crash >= Horizon)
            {
                Choice = "running";
                return (false, false);
            }
            if (Safe(g, false, true, Horizon))
            {
                Choice = "duck";
                ducking = true;
                return (false, true);
            }
            if (Safe(g, true, false, Horizon))
            {
                Choice = "full jump";
                holding = true;
                return (true, false);
            }
            // Nothing clears yet: wait, the jump will clear a moment later. Hop only at the last moment
            if (crash > 0.1f)
            {
                Choice = "waiting";
                return (false, false);
            }
            Choice = "hop";
            return (true, false);
        }

        /// <summary> Would doing this for a while, then plain running, last the horizon? </summary>
        static bool Safe(DashGame g, bool jump, bool down, float hold) => TimeToCrash(g, jump, down, hold) >= Horizon;

        /// <summary> Seconds until the copy crashes doing this, or the horizon if it does not </summary>
        static float TimeToCrash(DashGame g, bool jump, bool down, float hold)
        {
            var copy = g.Clone();
            for (float t = 0f; t < Horizon; t += SimStep)
            {
                bool doing = t < Mathf.Max(hold, SimStep);
                copy.Step(jump && (doing || !copy.Grounded) && t < 0.5f, down && doing, SimStep);
                if (copy.State == RunState.Over) return t;
            }
            return Horizon;
        }
    }
}
