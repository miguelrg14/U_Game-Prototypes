// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Prototypes.FiveASide
{
    public struct Order
    {
        public Vector2 Move; // up to length 1
        public bool Kick, Tackle;
        public Vector2 KickVelocity;
        public Man PassTo; // only told for the statistics and the drawing
    }

    public sealed class Man
    {
        public int Team, Index;
        public Vector2 Position, Velocity, Face;
        public float TackleWait, KickWait, Stun, Held;
        public bool Keeper => Index == 0;
        public float Speed => Keeper ? 6.4f : 6.1f;
    }

    public sealed class Ball
    {
        public Vector2 Position, Velocity;
        public Man Owner, LastTouch;
    }

    /// <summary>
    ///     Five a side on a boarded pitch: the ball rolls with friction, bounces off the boards, belongs to whoever
    ///     controls it and can be tackled away. Team 0 attacks to the right, team 1 to the left
    /// </summary>
    public sealed class Match
    {
        public const float Dt = 1f / 60f, HalfLength = 20f, HalfWidth = 12f, GoalHalf = 2.4f, Friction = 3.4f, Reach = 0.7f, KeeperReach = 1.05f;
        public const float DribbleSpeed = 0.87f, ShotSpeed = 21f, TackleReach = 1.3f, Acceleration = 24f;
        public const int Side = 5;

        // Where each man stands with the ball in the centre: keeper, back, two wings, forward
        static readonly Vector2[] Slots = { new Vector2(-19f, 0f), new Vector2(-10f, 0f), new Vector2(-4f, 6.5f), new Vector2(-4f, -6.5f), new Vector2(3f, 0f) };

        public readonly Man[] Men = new Man[Side * 2];
        public readonly Ball Ball = new Ball();
        public readonly int[] Score = new int[2], Passes = new int[2], Completed = new int[2], Shots = new int[2], Saves = new int[2], Tackles = new int[2];
        public readonly float[] Possession = new float[2];
        public readonly float Length;
        public float Time, Pause;
        public string Call = "";
        Man passTo;
        int kickOff;
        bool shooting;
        readonly System.Random random;

        public Match(int seed, float length = 120f)
        {
            random = new System.Random(seed);
            Length = length;
            for (int i = 0; i < Men.Length; i++) Men[i] = new Man { Team = i / Side, Index = i % Side };
            KickOff(random.Next(2));
        }

        public bool Over => Time >= Length;
        public static int Way(int team) => team == 0 ? 1 : -1;
        public static Vector2 Goal(int team) => new Vector2(Way(team) * HalfLength, 0f); // the one it shoots at
        public Man Get(int team, int index) => Men[team * Side + index];
        public static Vector2 Slot(int team, int index) => new Vector2(Slots[index].x * Way(team), Slots[index].y);

        public void KickOff(int team)
        {
            foreach (var m in Men)
            {
                var s = Slots[m.Index];
                if (!m.Keeper) s.x = Mathf.Min(s.x, -2.5f);
                m.Position = new Vector2(s.x * Way(m.Team), s.y);
                m.Velocity = Vector2.zero;
                m.Face = new Vector2(Way(m.Team), 0f);
                m.TackleWait = m.KickWait = m.Stun = m.Held = 0f;
            }
            var taker = Get(team, 4);
            taker.Position = new Vector2(-0.6f * Way(team), 0f);
            Ball.Velocity = Vector2.zero;
            Ball.Position = Vector2.zero;
            passTo = null;
            shooting = false;
            Pause = 0f;
            Take(taker);
        }

        void Take(Man m)
        {
            if (passTo != null && Ball.LastTouch != null)
            {
                if (m.Team == Ball.LastTouch.Team && m != Ball.LastTouch) Completed[m.Team]++;
            }
            if (shooting && m.Keeper && Ball.LastTouch != null && Ball.LastTouch.Team != m.Team)
            {
                Saves[m.Team]++;
                Call = "Saved!";
            }
            passTo = null;
            shooting = false;
            Ball.Owner = m;
            Ball.LastTouch = m;
            Ball.Velocity = Vector2.zero;
            m.Held = 0f;
        }

        double Gauss()
        {
            double u = 1.0 - random.NextDouble(), v = random.NextDouble();
            return Math.Sqrt(-2.0 * Math.Log(u)) * Math.Cos(2.0 * Math.PI * v);
        }

        // ───────────────────────────── Step ─────────────────────────────

        public void Step(IReadOnlyList<Order> orders)
        {
            Time += Dt;
            if (Pause > 0f)
            {
                // The ball rolls in the net while the pause still counts, or the same goal would be given again
                Roll();
                Pause -= Dt;
                if (Pause <= 0f) KickOff(kickOff);
                return;
            }
            for (int i = 0; i < Men.Length; i++) Move(Men[i], orders[i]);
            Separate();
            var owner = Ball.Owner;
            if (owner != null)
            {
                Possession[owner.Team] += Dt;
                owner.Held += Dt;
                Ball.Position = Vector2.MoveTowards(Ball.Position, Clamp(owner.Position + owner.Face * 0.55f, 0.2f), 12f * Dt);
                var o = orders[Array.IndexOf(Men, owner)];
                if (o.Kick && owner.Stun <= 0f) Kick(owner, o);
            }
            for (int i = 0; i < Men.Length; i++)
                if (orders[i].Tackle) Tackle(Men[i]);
            if (Ball.Owner == null)
            {
                Roll();
                if (Pause <= 0f) Control();
            }
        }

        static Vector2 Clamp(Vector2 p, float margin) => new Vector2(Mathf.Clamp(p.x, -HalfLength + margin, HalfLength - margin), Mathf.Clamp(p.y, -HalfWidth + margin, HalfWidth - margin));

        void Move(Man m, Order o)
        {
            m.TackleWait = Mathf.Max(0f, m.TackleWait - Dt);
            m.KickWait = Mathf.Max(0f, m.KickWait - Dt);
            m.Stun = Mathf.Max(0f, m.Stun - Dt);
            var wish = m.Stun > 0f ? Vector2.zero : Vector2.ClampMagnitude(o.Move, 1f) * (m.Speed * (Ball.Owner == m ? DribbleSpeed : 1f));
            m.Velocity = Vector2.MoveTowards(m.Velocity, wish, Acceleration * Dt);
            m.Position = Clamp(m.Position + m.Velocity * Dt, 0.4f);
            if (m.Velocity.sqrMagnitude > 0.3f) m.Face = ((Vector2)Vector3.RotateTowards(m.Face, m.Velocity.normalized, 11f * Dt, 0f)).normalized;
            else if (Ball.Owner != m) m.Face = ((Vector2)Vector3.RotateTowards(m.Face, (Ball.Position - m.Position).normalized, 8f * Dt, 0f)).normalized;
        }

        void Separate()
        {
            for (int i = 0; i < Men.Length; i++)
                for (int j = i + 1; j < Men.Length; j++)
                {
                    var d = Men[j].Position - Men[i].Position;
                    float len = d.magnitude;
                    if (len >= 0.8f || len < 1e-4f) continue;
                    var push = d / len * ((0.8f - len) * 0.5f);
                    Men[i].Position = Clamp(Men[i].Position - push, 0.4f);
                    Men[j].Position = Clamp(Men[j].Position + push, 0.4f);
                }
        }

        void Kick(Man m, Order o)
        {
            float speed = Mathf.Min(o.KickVelocity.magnitude, ShotSpeed);
            // A kick is never exact, less so with someone close
            float pressure = 0f;
            foreach (var r in Men)
                if (r.Team != m.Team) pressure = Mathf.Max(pressure, 1f - Vector2.Distance(r.Position, m.Position) / 2f);
            float turn = (float)Gauss() * (0.022f + 0.05f * Mathf.Clamp01(pressure));
            var dir = o.KickVelocity.normalized;
            dir = new Vector2(dir.x * Mathf.Cos(turn) - dir.y * Mathf.Sin(turn), dir.x * Mathf.Sin(turn) + dir.y * Mathf.Cos(turn));
            Ball.Owner = null;
            Ball.LastTouch = m;
            Ball.Velocity = dir * speed;
            Ball.Position = Clamp(m.Position + dir * 0.6f, 0.2f);
            m.KickWait = 0.35f;
            passTo = o.PassTo;
            shooting = passTo == null;
            if (passTo != null) Passes[m.Team]++;
            else Shots[m.Team]++;
        }

        void Tackle(Man m)
        {
            var owner = Ball.Owner;
            if (m.TackleWait > 0f || m.Stun > 0f || owner == null || owner.Team == m.Team) return;
            m.TackleWait = 0.8f;
            if (owner.Keeper || Vector2.Distance(Ball.Position, m.Position) > TackleReach)
            {
                m.Stun = 0.35f;
                return;
            }
            // From the front or the side it works more often than through the back
            float side = Vector2.Dot(owner.Face, (m.Position - owner.Position).normalized);
            if (random.NextDouble() < 0.42 + 0.22 * side)
            {
                Tackles[m.Team]++;
                owner.Stun = 0.4f;
                owner.KickWait = 0.5f;
                passTo = null;
                Take(m);
                Call = "Tackle";
            }
            else m.Stun = 0.55f;
        }

        // ───────────────────────────── The ball on its own ─────────────────────────────

        void Roll()
        {
            float speed = Ball.Velocity.magnitude;
            if (speed > 0f) Ball.Velocity *= Mathf.Max(0f, speed - Friction * Dt) / speed;
            var p = Ball.Position + Ball.Velocity * Dt;
            if (Mathf.Abs(p.x) > HalfLength && Mathf.Abs(p.y) < GoalHalf)
            {
                if (Pause <= 0f)
                {
                    int team = p.x > 0f ? 0 : 1;
                    Score[team]++;
                    Call = Ball.LastTouch != null && Ball.LastTouch.Team != team ? "Own goal" : "Goal!";
                    kickOff = 1 - team;
                    Pause = 1.8f;
                    passTo = null;
                    shooting = false;
                }
                if (Mathf.Abs(p.x) > HalfLength + 1.2f) Ball.Velocity *= 0.2f; // the net
                Ball.Position = new Vector2(Mathf.Clamp(p.x, -HalfLength - 1.4f, HalfLength + 1.4f), Mathf.Clamp(p.y, -GoalHalf + 0.2f, GoalHalf - 0.2f));
                return;
            }
            if (Mathf.Abs(p.x) > HalfLength - 0.15f && Mathf.Abs(p.y) >= GoalHalf)
            {
                p.x = Mathf.Sign(p.x) * (HalfLength - 0.15f);
                Ball.Velocity.x *= -0.6f;
            }
            if (Mathf.Abs(p.y) > HalfWidth - 0.15f)
            {
                p.y = Mathf.Sign(p.y) * (HalfWidth - 0.15f);
                Ball.Velocity.y *= -0.7f;
            }
            Ball.Position = p;
        }

        void Control()
        {
            Man best = null;
            float bestD = float.MaxValue;
            foreach (var m in Men)
            {
                if (m.KickWait > 0f || m.Stun > 0f) continue;
                float d = Vector2.Distance(m.Position, Ball.Position);
                if (d > (m.Keeper ? KeeperReach : Reach) || d >= bestD) continue;
                bestD = d;
                best = m;
            }
            if (best == null) return;
            float speed = Ball.Velocity.magnitude;
            if (best.Keeper || speed < 16f)
            {
                Take(best);
                return;
            }
            // Too fast to control: it comes off the body
            var n = (Ball.Position - best.Position).normalized;
            float into = Vector2.Dot(Ball.Velocity, n);
            if (into < 0f) Ball.Velocity = (Ball.Velocity - n * (1.6f * into)) * 0.45f;
            best.KickWait = 0.25f;
            Ball.LastTouch = best;
            passTo = null;
            shooting = false;
            Call = "Blocked";
        }

        // ───────────────────────────── Looking ahead ─────────────────────────────

        /// <summary> Where a ball rolling at a speed will be after a time </summary>
        public static Vector2 BallAt(Vector2 from, Vector2 velocity, float t)
        {
            float v = velocity.magnitude;
            if (v < 1e-3f) return from;
            t = Mathf.Min(t, v / Friction);
            return Clamp(from + velocity / v * (v * t - 0.5f * Friction * t * t), 0.15f);
        }

        /// <summary> How long a rolling ball takes to cover a distance, or infinity if it stops before </summary>
        public static float RollTime(float speed, float distance)
        {
            float disc = speed * speed - 2f * Friction * distance;
            return disc < 0f ? float.PositiveInfinity : (speed - Mathf.Sqrt(disc)) / Friction;
        }

        /// <summary> How long a man needs to a point, counting the speed he already has </summary>
        public static float RunTime(Man m, Vector2 to, float reach = Reach)
        {
            var d = to - m.Position;
            float len = d.magnitude;
            if (len <= reach) return 0f;
            float along = Vector2.Dot(m.Velocity, d / len);
            return m.Stun + (len - reach) / m.Speed + (m.Speed - along) / Acceleration * 0.5f;
        }

        /// <summary> The first moment a man can be where the loose ball will be </summary>
        public (float time, Vector2 at) Intercept(Man m)
        {
            for (float t = 0f; t < 4f; t += 0.08f)
            {
                var p = BallAt(Ball.Position, Ball.Velocity, t);
                if (RunTime(m, p, m.Keeper ? KeeperReach : Reach) <= t) return (t, p);
            }
            var end = BallAt(Ball.Position, Ball.Velocity, 9f);
            return (RunTime(m, end), end);
        }

        /// <summary>
        ///     Seconds of margin before any rival could cut a pass: along the lane, how much later than the ball the
        ///     quickest rival arrives. Below zero someone gets there first
        /// </summary>
        public float LaneMargin(int team, Vector2 from, Vector2 to, float speed, bool keeperToo = true)
        {
            float length = Vector2.Distance(from, to), margin = 2f;
            for (int k = 1; k <= 7; k++)
            {
                var p = Vector2.Lerp(from, to, k / 7f);
                float ball = RollTime(speed, length * k / 7f);
                if (float.IsInfinity(ball)) return -1f;
                foreach (var r in Men)
                    if (r.Team != team && (keeperToo || !r.Keeper)) margin = Mathf.Min(margin, RunTime(r, p) - ball);
            }
            return margin;
        }

        /// <summary>
        ///     The same margin for a pass to a mate who comes to meet the ball: what counts is who gets to it first along the
        ///     way, so a marked man can still be found on the side away from his marker. Also tells where it would be cut
        /// </summary>
        public float PassMargin(Man mate, Vector2 from, Vector2 to, float speed, out Vector2 cut)
        {
            float length = Vector2.Distance(from, to), margin = 2f;
            cut = to;
            for (int k = 1; k <= 14; k++)
            {
                var p = Vector2.Lerp(from, to, k / 14f);
                float ball = RollTime(speed, length * k / 14f);
                if (float.IsInfinity(ball)) return -1f;
                float mine = RunTime(mate, p, mate.Keeper ? KeeperReach : Reach);
                foreach (var r in Men)
                {
                    if (r.Team == mate.Team) continue;
                    float late = RunTime(r, p, r.Keeper ? KeeperReach : Reach) - ball;
                    if (late >= margin) continue;
                    margin = late;
                    cut = p;
                }
                if (margin < 0f || mine <= ball) return margin;
            }
            return margin;
        }

        /// <summary> -1 to 1: which team would reach a point first, 1 for team 0 </summary>
        public float Space(Vector2 p)
        {
            float a = float.MaxValue, b = float.MaxValue;
            foreach (var m in Men)
            {
                float t = RunTime(m, p, 0f);
                if (m.Team == 0) a = Mathf.Min(a, t);
                else b = Mathf.Min(b, t);
            }
            return (float)Math.Tanh((b - a) * 2.0);
        }
    }
}
