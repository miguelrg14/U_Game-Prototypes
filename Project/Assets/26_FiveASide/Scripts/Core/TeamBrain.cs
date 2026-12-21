// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Prototypes.FiveASide
{
    public interface ITeamBrain
    {
        void Think(Match m, int team, Order[] orders);
    }

    /// <summary> What the man on the ball could do, kept so it can be drawn </summary>
    public struct Option
    {
        public string Kind;
        public Vector2 To;
        public float Value, Safety;
        public Man Mate;
        public Vector2 Velocity;
    }

    /// <summary>
    ///     The man on the ball weighs every shot, pass and run by what it is worth and how likely it is to come off. Mates
    ///     look for spots he can reach; without the ball one man presses and the rest stand between their man and the goal
    /// </summary>
    public sealed class TeamBrain : ITeamBrain
    {
        readonly System.Random random;
        readonly Vector2[] spots = new Vector2[Match.Side];
        float nextChoice, nextSpots;
        Option choice;
        Man chooser;

        public readonly List<Option> Options = new List<Option>();
        public Option Choice => choice;

        public TeamBrain(int seed) => random = new System.Random(seed);

        float Range(float a, float b) => a + (float)random.NextDouble() * (b - a);

        /// <summary> What having the ball at a point is worth: little at the back, much in front of the goal </summary>
        public static float Worth(int team, Vector2 p)
        {
            float forward = Mathf.InverseLerp(-Match.HalfLength, Match.HalfLength, p.x * Match.Way(team));
            var toGoal = Match.Goal(team) - p;
            toGoal.y *= 1.3f; // wide spots are worse than their distance says
            return 0.06f + 0.2f * forward + 0.5f * Mathf.Exp(-toGoal.magnitude / 7f);
        }

        public void Think(Match m, int team, Order[] orders)
        {
            var owner = m.Ball.Owner;
            bool ours = owner != null && owner.Team == team || owner == null && m.Ball.LastTouch != null && m.Ball.LastTouch.Team == team;
            if (ours) Attack(m, team, orders);
            else Defend(m, team, orders);
            Keep(m, team, orders);
            if (owner == null) Chase(m, team, orders);
            else if (owner.Team == team) orders[Array.IndexOf(m.Men, owner)] = OnTheBall(m, owner);
            if (owner == null || owner.Team != team) Options.Clear();
        }

        static Order Go(Man man, Vector2 to, float slack = 0.15f)
        {
            var d = to - man.Position;
            // Slows down near the spot instead of running past it
            return new Order { Move = d.magnitude < slack ? Vector2.zero : Vector2.ClampMagnitude(d * 1.2f, 1f) };
        }

        // ───────────────────────────── On the ball ─────────────────────────────

        Order OnTheBall(Match m, Man me)
        {
            nextChoice -= Match.Dt;
            if (nextChoice <= 0f || chooser != me)
            {
                bool fresh = chooser != me;
                chooser = me;
                nextChoice = fresh ? 0.22f : 0.12f; // a moment to look up after receiving
                Weigh(m, me);
                if (fresh && choice.Kind != "shoot") return new Order { Move = me.Velocity.normalized * 0.6f };
            }
            if (choice.Kind == "run") return Go(me, choice.To);
            var o = new Order { Kick = true, KickVelocity = choice.Velocity, PassTo = choice.Mate, Move = me.Velocity.normalized };
            nextChoice = 0f;
            return o;
        }

        public void Weigh(Match m, Man me)
        {
            int team = me.Team;
            Options.Clear();
            var from = me.Position;
            var goal = Match.Goal(team);
            var keeper = m.Get(1 - team, 0);
            if (!me.Keeper && Vector2.Distance(from, goal) < 15f)
                for (int k = -2; k <= 2; k++)
                {
                    var to = goal + new Vector2(0f, k * (Match.GoalHalf - 0.45f) / 2f);
                    float lane = m.LaneMargin(team, from, to, Match.ShotSpeed, false);
                    // The keeper only has to get in the way somewhere near the line
                    var near = to + (from - to).normalized * 1.2f;
                    float late = Match.RunTime(keeper, near, Match.KeeperReach) - Match.RollTime(Match.ShotSpeed, Vector2.Distance(from, near));
                    float wide = Mathf.Exp(-Vector2.Distance(from, goal) / 22f);
                    float chance = Chance(lane, 9f) * Chance(late, 7f) * wide;
                    Options.Add(new Option { Kind = "shoot", To = to, Value = chance, Safety = chance, Velocity = (to - from).normalized * Match.ShotSpeed });
                }
            for (int i = 0; i < Match.Side; i++)
            {
                var mate = m.Get(team, i);
                if (mate == me) continue;
                float d = Vector2.Distance(from, mate.Position);
                if (d < 3f || d > 26f) continue;
                // Fast enough to arrive still rolling, and ahead of a mate who is moving
                float speed = Mathf.Min(19f, Mathf.Sqrt(2f * Match.Friction * d + 36f));
                var to = mate.Position + mate.Velocity * (Match.RollTime(speed, d) * 0.6f);
                to.x = Mathf.Clamp(to.x, -Match.HalfLength + 1f, Match.HalfLength - 1f);
                to.y = Mathf.Clamp(to.y, -Match.HalfWidth + 1f, Match.HalfWidth - 1f);
                float safe = Chance(m.PassMargin(mate, from, to, speed, out var cut) - 0.05f, 9f);
                float worth = Worth(team, to) * Room(m, team, to);
                // Lost, the ball is worth to them what the spot where they cut it is on their side
                float value = safe * worth - (1f - safe) * Worth(1 - team, cut) * 1.2f;
                if (mate.Keeper) value -= 0.05f;
                Options.Add(new Option { Kind = "pass", To = to, Value = value, Safety = safe, Mate = mate, Velocity = (to - from).normalized * speed });
            }
            if (!me.Keeper)
                for (int k = 0; k < 12; k++)
                {
                    float a = k * Mathf.PI / 6f;
                    var to = from + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 2.6f;
                    if (Mathf.Abs(to.x) > Match.HalfLength - 0.6f || Mathf.Abs(to.y) > Match.HalfWidth - 0.6f) continue;
                    // A run is safe if no rival is on the spot, or on the way to it, by the time the ball gets there
                    float margin = 2f;
                    foreach (var r in m.Men)
                        if (r.Team != team)
                            margin = Mathf.Min(margin, Mathf.Min(Match.RunTime(r, to, 1f) - 0.5f, Match.RunTime(r, Vector2.Lerp(from, to, 0.5f), 1f) - 0.25f));
                    float safe = Chance(margin + 0.2f, 7f);
                    // The longer he keeps it the more a run loses to letting it go
                    float value = safe * Worth(team, to) - (1f - safe) * Worth(1 - team, to) - Mathf.Min(0.08f, 0.02f + me.Held * 0.03f);
                    Options.Add(new Option { Kind = "run", To = to, Value = value, Safety = safe });
                }
            choice = default;
            float best = float.MinValue;
            foreach (var o in Options)
                if (o.Value > best)
                {
                    best = o.Value;
                    choice = o;
                }
            if (choice.Kind == null)
                choice = new Option { Kind = "pass", Mate = m.Get(team, 1), To = m.Get(team, 1).Position, Velocity = (m.Get(team, 1).Position - from).normalized * 12f };
        }

        static float Chance(float margin, float sharp) => 1f / (1f + Mathf.Exp(-margin * sharp));

        /// <summary> 0 with a rival on the spot, 1 with none within three metres </summary>
        static float Room(Match m, int team, Vector2 p)
        {
            float near = 3f;
            foreach (var r in m.Men)
                if (r.Team != team) near = Mathf.Min(near, Vector2.Distance(r.Position + r.Velocity * 0.15f, p));
            return Mathf.Clamp01(near / 3f);
        }

        // ───────────────────────────── Off the ball ─────────────────────────────

        void Attack(Match m, int team, Order[] orders)
        {
            nextSpots -= Match.Dt;
            var ball = m.Ball.Position;
            int way = Match.Way(team);
            if (nextSpots <= 0f)
            {
                nextSpots = 0.35f;
                for (int i = 1; i < Match.Side; i++)
                {
                    var man = m.Get(team, i);
                    var slot = Match.Slot(team, i);
                    // The whole shape follows the ball, further up the pitch than across it
                    slot.x = Mathf.Clamp(slot.x + ball.x * 0.65f + way * (i == 1 ? 2f : 6f), -17f, 17f);
                    slot.y = Mathf.Clamp(slot.y + ball.y * 0.25f, -10.5f, 10.5f);
                    float best = float.MinValue;
                    for (int k = 0; k < 14; k++)
                    {
                        var p = k == 0 ? slot : k == 1 ? spots[i] : slot + new Vector2(Range(-5f, 5f), Range(-4.5f, 4.5f));
                        if (Mathf.Abs(p.x) > 18f || Mathf.Abs(p.y) > 11f) continue;
                        float d = Vector2.Distance(ball, p);
                        float lane = Chance(m.LaneMargin(team, ball, p, Mathf.Min(19f, Mathf.Sqrt(2f * Match.Friction * d + 36f))), 5f);
                        float score = Worth(team, p) * 1.2f + 0.35f * lane + 0.2f * Room(m, team, p) - 0.02f * Vector2.Distance(p, slot) - 0.012f * Vector2.Distance(p, man.Position);
                        for (int j = 1; j < Match.Side; j++)
                            if (j != i) score -= 0.12f * Mathf.Clamp01(1f - Vector2.Distance(j < i ? spots[j] : m.Get(team, j).Position, p) / 5f);
                        if (d < 4f) score -= 0.15f;
                        if (score <= best) continue;
                        best = score;
                        spots[i] = p;
                    }
                }
            }
            for (int i = 1; i < Match.Side; i++) orders[team * Match.Side + i] = Go(m.Get(team, i), spots[i], 0.4f);
        }

        void Defend(Match m, int team, Order[] orders)
        {
            var own = -Match.Goal(team);
            var owner = m.Ball.Owner;
            Man presser = null;
            if (owner != null)
            {
                float best = float.MaxValue;
                for (int i = 1; i < Match.Side; i++)
                {
                    var man = m.Get(team, i);
                    // A man already goal side of the ball presses sooner than one chasing from behind
                    float t = Match.RunTime(man, m.Ball.Position) + (Vector2.Distance(man.Position, own) > Vector2.Distance(m.Ball.Position, own) ? 0.35f : 0f);
                    if (t >= best) continue;
                    best = t;
                    presser = man;
                }
                var meet = m.Ball.Position + owner.Velocity * 0.25f + (own - m.Ball.Position).normalized * 0.35f;
                var o = Go(presser, meet, 0.05f);
                float d = Vector2.Distance(presser.Position, m.Ball.Position);
                o.Tackle = d < Match.TackleReach * 0.8f && !owner.Keeper && random.NextDouble() < 0.09;
                orders[team * Match.Side + presser.Index] = o;
            }
            // The most dangerous rivals are taken first, each by the nearest free man
            var rivals = new List<Man>();
            for (int i = 1; i < Match.Side; i++)
                if (m.Get(1 - team, i) != owner) rivals.Add(m.Get(1 - team, i));
            rivals.Sort((a, b) => Worth(1 - team, b.Position).CompareTo(Worth(1 - team, a.Position)));
            var free = new List<Man>();
            for (int i = 1; i < Match.Side; i++)
                if (m.Get(team, i) != presser) free.Add(m.Get(team, i));
            foreach (var r in rivals)
            {
                if (free.Count == 0) break;
                var spot = r.Position + (own - r.Position).normalized * 1.3f + (m.Ball.Position - r.Position).normalized * 0.8f;
                Man man = null;
                foreach (var f in free)
                    if (man == null || Vector2.Distance(f.Position, spot) < Vector2.Distance(man.Position, spot)) man = f;
                free.Remove(man);
                orders[team * Match.Side + man.Index] = Go(man, spot, 0.2f);
            }
            foreach (var f in free) orders[team * Match.Side + f.Index] = Go(f, Vector2.Lerp(m.Ball.Position, own, 0.55f));
        }

        void Chase(Match m, int team, Order[] orders)
        {
            Man first = null;
            float best = float.MaxValue;
            var at = Vector2.zero;
            for (int i = 0; i < Match.Side; i++)
            {
                var man = m.Get(team, i);
                var (t, p) = m.Intercept(man);
                if (man.KickWait > 0f) t += man.KickWait;
                if (man.Keeper && Vector2.Distance(p, -Match.Goal(team)) > 5f) continue;
                if (t >= best) continue;
                best = t;
                first = man;
                at = p;
            }
            if (first != null && !first.Keeper) orders[team * Match.Side + first.Index] = Go(first, at, 0.05f);
        }

        void Keep(Match m, int team, Order[] orders)
        {
            var me = m.Get(team, 0);
            var goal = -Match.Goal(team);
            var ball = m.Ball.Position;
            Vector2 to;
            bool shot = m.Ball.Owner == null && m.Ball.Velocity.x * Match.Way(team) < -7f;
            var (t, p) = m.Intercept(me);
            if (shot)
            {
                // Straight to where the ball will cross in front of the goal
                float x = goal.x + Match.Way(team) * 0.9f;
                float y = ball.y + m.Ball.Velocity.y / m.Ball.Velocity.x * (x - ball.x);
                to = Mathf.Abs(y) < Match.GoalHalf + 1f ? new Vector2(x, y) : new Vector2(x, Mathf.Clamp(ball.y, -1.5f, 1.5f));
            }
            else if (m.Ball.Owner == null && Vector2.Distance(p, goal) < 5f && t < 1f) to = p;
            else
            {
                // On the line from the ball to the goal, further out the further the ball
                var d = ball - goal;
                to = goal + d.normalized * Mathf.Clamp(d.magnitude * 0.16f, 0.9f, 2.6f);
                to.y = Mathf.Clamp(to.y, -Match.GoalHalf, Match.GoalHalf);
            }
            var o = Go(me, to, 0.05f);
            if ((to - me.Position).magnitude > 0.3f && shot) o.Move = (to - me.Position).normalized;
            orders[team * Match.Side] = o;
        }
    }

    /// <summary> Playground football: everyone runs at the ball and whoever has it kicks it at the goal </summary>
    public sealed class SwarmBrain : ITeamBrain
    {
        public void Think(Match m, int team, Order[] orders)
        {
            for (int i = 0; i < Match.Side; i++)
            {
                var man = m.Get(team, i);
                var to = i == 0 ? new Vector2(-Match.Goal(team).x * 0.95f, Mathf.Clamp(m.Ball.Position.y, -2f, 2f)) : m.Ball.Position;
                var o = new Order { Move = Vector2.ClampMagnitude(to - man.Position, 1f), Tackle = m.Ball.Owner != null && m.Ball.Owner.Team != team && i > 0 && Vector2.Distance(man.Position, m.Ball.Position) < 1f };
                if (m.Ball.Owner == man)
                {
                    o.Move = (Match.Goal(team) - man.Position).normalized;
                    o.Kick = man.Held > 0.3f && (i == 0 || Vector2.Distance(man.Position, Match.Goal(team)) < 14f);
                    o.KickVelocity = (Match.Goal(team) - man.Position).normalized * Match.ShotSpeed;
                }
                orders[team * Match.Side + i] = o;
            }
        }
    }
}
