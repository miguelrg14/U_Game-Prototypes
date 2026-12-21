// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Prototypes.Hoops
{
    public struct PlayerInput
    {
        public float Move;
        public bool Jump, Shoot, Steal; // Shoot is held: letting go is the release
    }

    public sealed class Player
    {
        public int Team, Face;
        public Vector2 Position, Velocity;
        public bool HasBall, Charging;
        public float Stagger, StealWait, Dribble;
        public int Score, Shots, Made, Steals, Blocks, Dunks;

        public bool Grounded => Position.y <= 0f && Velocity.y <= 0f;
        public Vector2 Hand => Position + new Vector2(Face * 0.3f, Match.Reach);

        /// <summary> The ball leaves the hand while it bounces: only then can it be taken </summary>
        public bool Exposed => HasBall && Grounded && Dribble > 0.3f && Dribble < 0.75f;
    }

    public sealed class Ball
    {
        public Vector2 Position, Velocity;
        public int Holder = -1, LastShooter = -1, ShotPoints;
        public float SinceShot = 9f, PickWait;
        public int PickBan = -1;
    }

    /// <summary>
    ///     One on one on a caged court seen from the side. A shot is a real throw: the aim is the exact arc to the hoop,
    ///     and timing, distance and a hand in the face spoil it a little, so whether it goes in is up to the rim
    /// </summary>
    public sealed class Match
    {
        public const float Dt = 1f / 60f, Gravity = 18f, BallGravity = 9.8f, JumpSpeed = 7.5f, RunSpeed = 6.2f, Reach = 2.2f;
        public const float Court = 24f, HoopIn = 1.7f, HoopHeight = 3.05f, RimHalf = 0.32f, RimRadius = 0.03f, BallRadius = 0.15f;
        public const float ThreeLine = 6.6f, ShotClockTime = 14f, StealReach = 1.25f;

        public readonly Player[] Players = { new Player { Team = 0 }, new Player { Team = 1 } };
        public readonly Ball Ball = new Ball();
        public readonly float Length;
        public float Time, ShotClock, Pause;
        public string Call = "";
        int next;
        readonly System.Random random;

        public Match(int seed, float length = 90f)
        {
            random = new System.Random(seed);
            Length = length;
            Give(random.Next(2));
        }

        public bool Over => Time >= Length && Ball.Holder >= 0 || Time >= Length + 4f;

        /// <summary> Team 0 attacks the right hoop, team 1 the left one </summary>
        public static float HoopX(int team) => team == 0 ? Court - HoopIn : HoopIn;
        public static int Way(int team) => team == 0 ? 1 : -1;

        public Player Rival(Player p) => Players[1 - p.Team];

        /// <summary> A fresh possession: the attacker at the middle, the defender under its own hoop </summary>
        public void Give(int team)
        {
            for (int i = 0; i < 2; i++)
            {
                var p = Players[i];
                p.Position = new Vector2(i == team ? Court / 2f - Way(team) * 2f : Court / 2f + Way(team) * 4f, 0f);
                p.Velocity = Vector2.zero;
                p.Face = Way(i == team ? team : 1 - team);
                p.Stagger = p.StealWait = 0f;
                p.HasBall = p.Charging = false;
            }
            Pause = 0f;
            Hold(Players[team]);
        }

        void Hold(Player p)
        {
            foreach (var o in Players) o.HasBall = o.Charging = false;
            p.HasBall = true;
            p.Dribble = 0f;
            Ball.Holder = p.Team;
            Ball.Velocity = Vector2.zero;
            Ball.PickBan = -1;
            ShotClock = ShotClockTime;
        }

        void Loose(Player from, Vector2 velocity, float wait = 0.35f)
        {
            from.HasBall = from.Charging = false;
            Ball.Holder = -1;
            Ball.Velocity = velocity;
            Ball.PickBan = from.Team;
            Ball.PickWait = wait;
        }

        double Gauss()
        {
            double u = 1.0 - random.NextDouble(), v = random.NextDouble();
            return Math.Sqrt(-2.0 * Math.Log(u)) * Math.Cos(2.0 * Math.PI * v);
        }

        // ───────────────────────────── Step ─────────────────────────────

        public void Step(PlayerInput a, PlayerInput b)
        {
            Time += Dt;
            if (Pause > 0f)
            {
                Pause -= Dt;
                MoveBall();
                foreach (var p in Players) Fall(p, default);
                if (Pause <= 0f) Give(next);
                return;
            }
            Control(Players[0], a);
            Control(Players[1], b);
            Bump();
            if (Ball.Holder >= 0) Carry(Players[Ball.Holder]);
            else MoveBall();
            if (Pause > 0f) return;
            Blocks();
            Pick();
            if (Ball.Holder >= 0)
            {
                ShotClock -= Dt;
                if (ShotClock <= 0f && Players[Ball.Holder].Grounded)
                {
                    Call = "Shot clock";
                    next = 1 - Ball.Holder;
                    Loose(Players[Ball.Holder], Vector2.zero);
                    Pause = 1f;
                }
            }
        }

        void Control(Player p, PlayerInput i)
        {
            p.StealWait = Mathf.Max(0f, p.StealWait - Dt);
            if (p.Stagger > 0f)
            {
                p.Stagger -= Dt;
                i = default;
            }
            if (p.Grounded && (i.Jump || i.Shoot && p.HasBall && !p.Charging))
            {
                p.Velocity.y = JumpSpeed;
                p.Charging = p.HasBall && i.Shoot;
            }
            else if (p.HasBall && !p.Grounded && i.Shoot) p.Charging = true;
            Fall(p, i);
            if (i.Steal && p.StealWait <= 0f && !p.HasBall && p.Grounded) Steal(p);
            if (p.HasBall && p.Charging && (!i.Shoot || p.Grounded)) Shoot(p);
        }

        void Fall(Player p, PlayerInput i)
        {
            float move = Mathf.Clamp(i.Move, -1f, 1f);
            float top = p.HasBall ? RunSpeed * 0.92f : RunSpeed;
            p.Velocity.x = Mathf.MoveTowards(p.Velocity.x, move * top, (p.Position.y <= 0f ? 38f : 7f) * Dt);
            if (Mathf.Abs(move) > 0.1f && p.Position.y <= 0f) p.Face = move > 0f ? 1 : -1;
            p.Velocity.y -= Gravity * Dt;
            p.Position += p.Velocity * Dt;
            if (p.Position.y <= 0f && p.Velocity.y <= 0f)
            {
                p.Position.y = 0f;
                p.Velocity.y = 0f;
            }
            p.Position.x = Mathf.Clamp(p.Position.x, 0.4f, Court - 0.4f);
        }

        /// <summary> Bodies do not stop each other dead: running into someone costs most of the speed </summary>
        void Bump()
        {
            var a = Players[0];
            var b = Players[1];
            float d = b.Position.x - a.Position.x;
            if (Mathf.Abs(d) > 0.65f || Mathf.Abs(a.Position.y - b.Position.y) > 1.4f) return;
            foreach (var p in Players)
            {
                float towards = Mathf.Sign(Rival(p).Position.x - p.Position.x);
                if (p.Velocity.x * towards > 2.2f) p.Velocity.x = Mathf.MoveTowards(p.Velocity.x, towards * 2.2f, 90f * Dt);
            }
        }

        void Carry(Player p)
        {
            if (p.Grounded)
            {
                p.Dribble += Dt * 2.2f;
                if (p.Dribble >= 1f) p.Dribble -= 1f;
                // Down to the floor and back up into the hand
                float h = Mathf.Abs(Mathf.Cos(p.Dribble * Mathf.PI)) * 0.85f + BallRadius;
                Ball.Position = p.Position + new Vector2(p.Face * 0.5f, h);
                return;
            }
            Ball.Position = p.Hand;
            // High enough at the rim with the ball in hand: put it in
            float hoop = HoopX(p.Team);
            if (p.Hand.y > HoopHeight + 0.05f && Mathf.Abs(p.Hand.x - hoop) < 0.5f)
            {
                p.Dunks++;
                p.Shots++;
                Loose(p, new Vector2(0f, -4f));
                Ball.Position = new Vector2(hoop, HoopHeight - 0.05f);
                Ball.LastShooter = p.Team;
                Ball.ShotPoints = 2;
                Count("Dunk!");
            }
        }

        // ───────────────────────────── Shooting ─────────────────────────────

        /// <summary> The throw that passes exactly through the hoop, along the arc that needs the least speed or a steeper one </summary>
        public static Vector2 Aim(Vector2 from, Vector2 to)
        {
            float dx = Mathf.Abs(to.x - from.x), dy = to.y - from.y;
            float angle = Mathf.PI / 4f + Mathf.Atan2(dy, dx) / 2f + 0.1f;
            angle = Mathf.Min(angle, 1.45f);
            float cos = Mathf.Cos(angle);
            float speed = Mathf.Sqrt(BallGravity * dx * dx / (2f * cos * cos * Mathf.Max(0.01f, dx * Mathf.Tan(angle) - dy)));
            return new Vector2(Mathf.Sign(to.x - from.x) * cos, Mathf.Sin(angle)) * speed;
        }

        /// <summary> 0 to 1: how much the rival bothers a shot. A raised hand close by does it, being behind does not </summary>
        public float Contest(Player p)
        {
            var r = Rival(p);
            float ahead = (r.Position.x - p.Position.x) * Way(p.Team);
            if (ahead < -0.4f || ahead > 1.9f) return 0f;
            return (1f - Mathf.Clamp01(ahead / 1.9f)) * (r.Grounded ? 0.45f : 1f);
        }

        /// <summary> How far from the top of the jump the ball is let go: positive early, negative late, 0 perfect </summary>
        public static float Timing(Player p) => p.Velocity.y / JumpSpeed;

        void Shoot(Player p)
        {
            var hoop = new Vector2(HoopX(p.Team), HoopHeight);
            var from = p.Hand;
            float distance = Mathf.Abs(hoop.x - p.Position.x);
            float timing = Timing(p), off = Mathf.Max(0f, Mathf.Abs(timing) - 0.12f);
            float spread = 0.004f + 0.03f * off + 0.03f * Contest(p) + 0.0008f * Mathf.Max(0f, distance - 3f);
            // Away from the top of the jump the arm has less to give, so the ball falls short. Not long: long shots bank in
            float error = (float)Gauss() * spread - off * 0.06f;
            var v = Aim(from, hoop) * (1f + error);
            p.Shots++;
            Loose(p, v, 0.5f);
            Ball.Position = from;
            Ball.LastShooter = p.Team;
            Ball.ShotPoints = distance > ThreeLine ? 3 : 2;
            Ball.SinceShot = 0f;
            Call = off <= 0f ? "Perfect release" : timing > 0f ? "Early" : "Late";
        }

        void Count(string call)
        {
            var p = Players[Ball.LastShooter];
            p.Score += Ball.ShotPoints;
            p.Made++;
            Call = call;
            next = 1 - p.Team;
            Pause = 1.3f;
        }

        // ───────────────────────────── The ball on its own ─────────────────────────────

        void MoveBall()
        {
            Ball.SinceShot += Dt;
            Ball.PickWait -= Dt;
            const int parts = 4;
            const float h = Dt / parts;
            for (int k = 0; k < parts; k++)
            {
                var before = Ball.Position;
                Ball.Position += Ball.Velocity * h + new Vector2(0f, -0.5f * BallGravity * h * h);
                Ball.Velocity.y -= BallGravity * h;
                for (int team = 0; team < 2; team++) Hoop(team, before);
                if (Ball.Position.y < BallRadius)
                {
                    Ball.Position.y = BallRadius;
                    Ball.Velocity = new Vector2(Ball.Velocity.x * 0.985f, Mathf.Abs(Ball.Velocity.y) * 0.72f);
                }
                if (Ball.Position.x < BallRadius || Ball.Position.x > Court - BallRadius)
                {
                    Ball.Position.x = Mathf.Clamp(Ball.Position.x, BallRadius, Court - BallRadius);
                    Ball.Velocity.x *= -0.6f; // the cage
                }
            }
        }

        void Hoop(int team, Vector2 before)
        {
            float x = HoopX(team);
            int way = Way(team);
            Bounce(new Vector2(x - RimHalf, HoopHeight), RimRadius, 0.55f);
            Bounce(new Vector2(x + RimHalf, HoopHeight), RimRadius, 0.55f);
            // The backboard is a short vertical line behind the rim
            float board = x + way * (RimHalf + 0.12f);
            Bounce(new Vector2(board, Mathf.Clamp(Ball.Position.y, HoopHeight - 0.1f, HoopHeight + 1f)), 0.03f, 0.65f);
            bool through = before.y >= HoopHeight && Ball.Position.y < HoopHeight && Mathf.Abs(Ball.Position.x - x) < RimHalf;
            if (!through || Pause > 0f || Ball.LastShooter != team) return;
            Ball.Velocity = new Vector2(Ball.Velocity.x * 0.15f, Ball.Velocity.y * 0.4f); // the net
            Count(Ball.ShotPoints == 3 ? "Three!" : "Two");
        }

        void Bounce(Vector2 point, float radius, float bounce)
        {
            var d = Ball.Position - point;
            float len = d.magnitude, reach = radius + BallRadius;
            if (len >= reach || len < 1e-5f) return;
            var n = d / len;
            Ball.Position = point + n * reach;
            float into = Vector2.Dot(Ball.Velocity, n);
            if (into < 0f) Ball.Velocity -= n * (into * (1f + bounce));
        }

        // ───────────────────────────── Defence and rebounds ─────────────────────────────

        void Steal(Player p)
        {
            var r = Rival(p);
            p.StealWait = 0.7f;
            float d = r.Position.x - p.Position.x;
            bool faces = Math.Sign(d) == p.Face || Mathf.Abs(d) < 0.2f;
            // The ball is on the side the rival faces: turning the back to the defender protects it
            bool open = Math.Sign(-d) == r.Face;
            if (r.HasBall && faces && open && Mathf.Abs(d) < StealReach && r.Exposed)
            {
                p.Steals++;
                r.Stagger = 0.35f;
                Hold(p);
                Call = "Steal!";
                return;
            }
            if (r.HasBall && Mathf.Abs(d) < StealReach + 0.4f) p.Stagger = 0.45f; // a miss lets the rival past
        }

        void Blocks()
        {
            foreach (var p in Players)
            {
                if (p.HasBall || p.Grounded) continue;
                var r = Rival(p);
                // In the hand only a ball on its way into the rim can be slapped away; a jump shot has to be met after the release
                bool inHand = r.HasBall && !r.Grounded && Mathf.Abs(r.Position.x - HoopX(r.Team)) < 1.5f, justShot = Ball.Holder < 0 && Ball.SinceShot < 0.3f && Ball.LastShooter == r.Team;
                if (!inHand && !justShot || (p.Hand - Ball.Position).sqrMagnitude > 0.34f * 0.34f) continue;
                p.Blocks++;
                Ball.SinceShot = 9f;
                Ball.LastShooter = -1;
                Loose(r, new Vector2(-Way(r.Team) * 4.5f, 2f), 0.6f);
                Call = "Blocked!";
                return;
            }
        }

        void Pick()
        {
            if (Ball.Holder >= 0) return;
            Player best = null;
            float bestD = float.MaxValue;
            foreach (var p in Players)
            {
                if (p.Stagger > 0f || p.Team == Ball.PickBan && Ball.PickWait > 0f) continue;
                if (Ball.SinceShot < 0.3f) continue;
                // On the way up to the hoop a shot may only be blocked
                if (Ball.LastShooter >= 0 && Ball.Velocity.y > 0f && Ball.SinceShot < 0.8f && Ball.Position.y > 2f) continue;
                float dx = Mathf.Abs(Ball.Position.x - p.Position.x), dy = Ball.Position.y - p.Position.y;
                if (dx > 0.6f || dy > Reach + 0.25f || dy < -0.2f || dx >= bestD) continue;
                bestD = dx;
                best = p;
            }
            if (best == null) return;
            Ball.LastShooter = -1;
            Hold(best);
        }

        /// <summary> Where a loose ball will come down to a height a player can catch it at </summary>
        public float Landing(float height = 1.8f)
        {
            float v = Ball.Velocity.y, y = Ball.Position.y - height;
            float disc = v * v + 2f * BallGravity * y;
            float t = disc <= 0f ? 0f : Mathf.Max(0f, (v + Mathf.Sqrt(disc)) / BallGravity);
            float x = Ball.Position.x + Ball.Velocity.x * t;
            if (x < 0f) x = -x * 0.6f;
            if (x > Court) x = Court - (x - Court) * 0.6f;
            return Mathf.Clamp(x, 0f, Court);
        }
    }
}
