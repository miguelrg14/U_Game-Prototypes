// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Prototypes.Skirmish
{
    public enum UnitKind { Base, Worker, Soldier, Artillery }
    public enum Order { Idle, Move, AttackMove, Attack, Harvest }
    public enum HarvestPhase { ToNode, Waiting, Gathering, ToBase }

    public readonly struct UnitStats
    {
        public readonly float Health, Speed, Vision, Range, MinRange, Damage, Cooldown, Radius, BuildTime, Splash;
        public readonly int Cost;

        public UnitStats(float health, float speed, float vision, float range, float minRange, float damage, float cooldown,
                         float radius, int cost, float buildTime, float splash = 0f)
        {
            Health = health;
            Speed = speed;
            Vision = vision;
            Range = range;
            MinRange = minRange;
            Damage = damage;
            Cooldown = cooldown;
            Radius = radius;
            Cost = cost;
            BuildTime = buildTime;
            Splash = splash;
        }

        public static UnitStats Of(UnitKind kind) => kind switch
        {
            UnitKind.Base => new UnitStats(800f, 0f, 9f, 0f, 0f, 0f, 0f, 2.5f, 0, 0f),
            UnitKind.Worker => new UnitStats(40f, 5f, 6f, 0f, 0f, 0f, 0f, 0.5f, 50, 3f),
            UnitKind.Soldier => new UnitStats(90f, 4f, 8f, 0.6f, 0f, 9f, 0.8f, 0.6f, 70, 4f),
            _ => new UnitStats(55f, 3f, 11f, 10f, 3.5f, 28f, 3f, 0.7f, 110, 6f, 1.6f),
        };
    }

    public sealed class Unit : IVisionAgent
    {
        public int Id, Team;
        public UnitKind Kind;
        public UnitStats Stats;
        public Vector2 Position { get; set; }
        public float Health, Cooldown;
        public Order Order;
        public Vector2 Destination;
        public Unit Target;
        public Crystal Node;
        public HarvestPhase Phase;
        public float Timer;
        public int Carrying;
        public bool Dead;
        public readonly HashSet<Unit> Visible = new HashSet<Unit>();

        public float VisionRadius => Stats.Vision;
        public float Radius => Stats.Radius;
        public bool Combat => Kind == UnitKind.Soldier || Kind == UnitKind.Artillery;
    }

    public sealed class Crystal
    {
        public Vector2 Position;
        public int Amount;
        public readonly HarvestSpots<Unit> Spots = new HarvestSpots<Unit>(2);
        public Vector2 SpotPosition(int spot) => Position + new Vector2(spot == 0 ? -1.4f : 1.4f, -0.6f);
    }

    public sealed class Shell
    {
        public Vector2 From, To;
        public float Age, Flight;
        public int Team;
        public float Damage, Splash;
    }

    /// <summary>
    ///     Two bases, workers that carry crystals home, soldiers and artillery. Every unit runs a small state machine
    ///     on its order (idle, move, attack-move, attack, harvest); idle and attack-moving units fight whatever the
    ///     vision matrix says they can see. A base trains one unit at a time from a paid queue
    /// </summary>
    public sealed class Battle
    {
        public const float Width = 80f, Height = 50f;
        public const float GatherSeconds = 1.5f;
        public const int Load = 10, CrystalAmount = 1200, StartResources = 150;

        public readonly List<Unit> Units = new List<Unit>();
        public readonly List<Crystal> Crystals = new List<Crystal>();
        public readonly List<Shell> Shells = new List<Shell>();
        public readonly int[] Resources = { StartResources, StartResources };
        public readonly int[] Mined = new int[2];
        public readonly Unit[] Bases = new Unit[2];
        public readonly List<UnitKind>[] Queue = { new List<UnitKind>(), new List<UnitKind>() };
        public readonly float[] Training = new float[2];
        public readonly VisionMatrix<Unit> Vision = new VisionMatrix<Unit>();
        public int Winner = -1;
        public float Time;

        /// <summary> Shooter, target position: for drawing shots </summary>
        public event Action<Unit, Vector2> Fired;
        public event Action<Unit> Died;

        int nextId;

        public Battle()
        {
            Vision.Entered += (observer, enemy) => observer.Visible.Add(enemy);
            Vision.Left += (observer, enemy) => observer.Visible.Remove(enemy);

            for (int team = 0; team < 2; team++)
            {
                float side = team == 0 ? 1f : -1f;
                float x = team == 0 ? 8f : Width - 8f;
                Bases[team] = Spawn(team, UnitKind.Base, new Vector2(x, Height / 2f));
                Crystals.Add(new Crystal { Position = new Vector2(x + side * 2f, Height / 2f + 11f), Amount = CrystalAmount });
                Crystals.Add(new Crystal { Position = new Vector2(x + side * 2f, Height / 2f - 11f), Amount = CrystalAmount });
                Crystals.Add(new Crystal { Position = new Vector2(x + side * 12f, Height / 2f), Amount = CrystalAmount });
                for (int i = 0; i < 3; i++) Spawn(team, UnitKind.Worker, new Vector2(x + side * 4f, Height / 2f - 2f + 2f * i));
                for (int i = 0; i < 2; i++) Spawn(team, UnitKind.Soldier, new Vector2(x + side * 6f, Height / 2f - 1.5f + 3f * i));
            }
            Crystals.Add(new Crystal { Position = new Vector2(Width / 2f, Height / 2f + 14f), Amount = CrystalAmount * 2 });
            Crystals.Add(new Crystal { Position = new Vector2(Width / 2f, Height / 2f - 14f), Amount = CrystalAmount * 2 });
        }

        public Unit Spawn(int team, UnitKind kind, Vector2 at)
        {
            var stats = UnitStats.Of(kind);
            var u = new Unit { Id = nextId++, Team = team, Kind = kind, Stats = stats, Position = at, Health = stats.Health, Destination = at };
            Units.Add(u);
            Vision.Add(u, team);
            return u;
        }

        public int Count(int team, UnitKind kind)
        {
            int n = 0;
            foreach (var u in Units) if (u.Team == team && u.Kind == kind && !u.Dead) n++;
            foreach (var k in Queue[team]) if (k == kind) n++;
            return n;
        }

        /// <summary> Pays and queues a unit at the base; false when it cannot be afforded </summary>
        public bool Train(int team, UnitKind kind)
        {
            if (kind == UnitKind.Base || Winner >= 0) return false;
            int cost = UnitStats.Of(kind).Cost;
            if (Resources[team] < cost || Queue[team].Count >= 5) return false;
            Resources[team] -= cost;
            if (Queue[team].Count == 0) Training[team] = 0f;
            Queue[team].Add(kind);
            return true;
        }

        public Unit UnitAt(Vector2 p, float slack = 0.4f)
        {
            Unit best = null;
            float bestD = float.MaxValue;
            foreach (var u in Units)
            {
                if (u.Dead) continue;
                float d = (u.Position - p).magnitude - u.Radius - slack;
                if (d <= 0f && d < bestD)
                {
                    best = u;
                    bestD = d;
                }
            }
            return best;
        }

        public Crystal CrystalAt(Vector2 p)
        {
            foreach (var c in Crystals) if (c.Amount > 0 && (c.Position - p).sqrMagnitude < 2.5f * 2.5f) return c;
            return null;
        }

        public Crystal NearestCrystal(Vector2 p)
        {
            Crystal best = null;
            float bestD = float.MaxValue;
            foreach (var c in Crystals)
            {
                if (c.Amount <= 0) continue;
                // Busy crystals count as farther away, so workers spread out
                float d = (c.Position - p).magnitude + 4f * c.Spots.Waiting;
                if (d < bestD)
                {
                    best = c;
                    bestD = d;
                }
            }
            return best;
        }

        /// <summary> Right click: attack an enemy, harvest a crystal (workers) or go there (combat units fight on the way) </summary>
        public void Command(IEnumerable<Unit> units, Vector2 point)
        {
            var enemy = UnitAt(point);
            var crystal = CrystalAt(point);
            var list = new List<Unit>(units);
            for (int i = 0; i < list.Count; i++)
            {
                var u = list[i];
                if (u.Dead || u.Kind == UnitKind.Base) continue;
                // Spread the group round the point instead of stacking it on one spot
                Vector2 slot = point + (list.Count > 1 ? new Vector2(Mathf.Cos(i * 2.4f), Mathf.Sin(i * 2.4f)) * Mathf.Sqrt(i) * 1.2f : Vector2.zero);
                if (u.Kind == UnitKind.Worker)
                {
                    if (crystal != null) Harvest(u, crystal);
                    else MoveTo(u, slot);
                }
                else if (enemy != null && enemy.Team != u.Team) Attack(u, enemy);
                else AttackMove(u, slot);
            }
        }

        void ClearWork(Unit u)
        {
            if (u.Node != null) u.Node.Spots.Leave(u);
            u.Node = null;
            u.Target = null;
        }

        public void MoveTo(Unit u, Vector2 p)
        {
            ClearWork(u);
            u.Order = Order.Move;
            u.Destination = Clamp(p);
        }

        public void AttackMove(Unit u, Vector2 p)
        {
            ClearWork(u);
            u.Order = Order.AttackMove;
            u.Destination = Clamp(p);
        }

        public void Attack(Unit u, Unit target)
        {
            ClearWork(u);
            u.Order = Order.Attack;
            u.Target = target;
        }

        public void Harvest(Unit u, Crystal c)
        {
            if (u.Kind != UnitKind.Worker || c == null) return;
            ClearWork(u);
            u.Order = Order.Harvest;
            u.Node = c;
            u.Phase = u.Carrying > 0 ? HarvestPhase.ToBase : HarvestPhase.ToNode;
        }

        static Vector2 Clamp(Vector2 p) => new Vector2(Mathf.Clamp(p.x, 1f, Width - 1f), Mathf.Clamp(p.y, 1f, Height - 1f));

        public void Step(float dt)
        {
            if (Winner >= 0) return;
            Time += dt;
            for (int team = 0; team < 2; team++) Produce(team, dt);
            Vision.Update();
            for (int i = 0; i < Units.Count; i++)
            {
                var u = Units[i];
                if (u.Dead || u.Kind == UnitKind.Base) continue;
                u.Cooldown -= dt;
                if (u.Kind == UnitKind.Worker) Work(u, dt);
                else Fight(u, dt);
            }
            Separate();
            StepShells(dt);
            for (int i = Units.Count - 1; i >= 0; i--)
            {
                var u = Units[i];
                if (!u.Dead) continue;
                ClearWork(u);
                Vision.Remove(u);
                Units.RemoveAt(i);
                Died?.Invoke(u);
                foreach (var other in Units)
                    if (other.Target == u) other.Target = null;
                if (u.Kind == UnitKind.Base) Winner = 1 - u.Team;
            }
        }

        void Produce(int team, float dt)
        {
            var queue = Queue[team];
            if (queue.Count == 0 || Bases[team].Dead) return;
            Training[team] += dt;
            if (Training[team] < UnitStats.Of(queue[0]).BuildTime) return;
            Training[team] = 0f;
            var kind = queue[0];
            queue.RemoveAt(0);
            float side = team == 0 ? 1f : -1f;
            var u = Spawn(team, kind, Bases[team].Position + new Vector2(side * 3.5f, (Units.Count % 5 - 2) * 1.2f));
            if (kind == UnitKind.Worker) Harvest(u, NearestCrystal(u.Position));
        }

        bool MoveTowards(Unit u, Vector2 p, float dt, float stopAt = 0.2f)
        {
            Vector2 d = p - u.Position;
            float dist = d.magnitude;
            if (dist <= stopAt) return true;
            u.Position = Clamp(u.Position + d / dist * Mathf.Min(dist, u.Stats.Speed * dt));
            return false;
        }

        void Work(Unit u, float dt)
        {
            if (u.Order == Order.Move)
            {
                if (MoveTowards(u, u.Destination, dt)) u.Order = Order.Idle;
                return;
            }
            if (u.Order != Order.Harvest) return;
            if (u.Node == null || u.Node.Amount <= 0 && u.Phase != HarvestPhase.ToBase)
            {
                var next = NearestCrystal(u.Position);
                if (next == null)
                {
                    u.Order = u.Carrying > 0 ? Order.Harvest : Order.Idle;
                    if (u.Carrying == 0) return;
                }
                else Harvest(u, next);
            }
            var node = u.Node;
            var home = Bases[u.Team];
            if (node == null && u.Phase != HarvestPhase.ToBase) return;
            switch (u.Phase)
            {
                case HarvestPhase.ToNode:
                    if (!MoveTowards(u, node.Position, dt, 2.2f)) break;
                    u.Phase = node.Spots.Request(u) >= 0 ? HarvestPhase.Gathering : HarvestPhase.Waiting;
                    u.Timer = GatherSeconds;
                    break;
                case HarvestPhase.Waiting:
                    if (node.Spots.SpotOf(u) < 0) break;
                    u.Phase = HarvestPhase.Gathering;
                    u.Timer = GatherSeconds;
                    break;
                case HarvestPhase.Gathering:
                    MoveTowards(u, node.SpotPosition(node.Spots.SpotOf(u)), dt, 0.1f);
                    u.Timer -= dt;
                    if (u.Timer > 0f) break;
                    u.Carrying = Mathf.Min(Load, node.Amount);
                    node.Amount -= u.Carrying;
                    node.Spots.Leave(u);
                    u.Phase = HarvestPhase.ToBase;
                    break;
                case HarvestPhase.ToBase:
                    if (home.Dead || !MoveTowards(u, home.Position, dt, home.Radius + 1f)) break;
                    Resources[u.Team] += u.Carrying;
                    Mined[u.Team] += u.Carrying;
                    u.Carrying = 0;
                    u.Phase = HarvestPhase.ToNode;
                    break;
            }
        }

        Unit NearestVisible(Unit u)
        {
            Unit best = null;
            float bestD = float.MaxValue;
            foreach (var e in u.Visible)
            {
                if (e.Dead) continue;
                // Fighting units first, then workers, the base last
                float d = (e.Position - u.Position).sqrMagnitude + (e.Kind == UnitKind.Base ? 400f : e.Kind == UnitKind.Worker ? 30f : 0f);
                if (d < bestD)
                {
                    best = e;
                    bestD = d;
                }
            }
            return best;
        }

        void Fight(Unit u, float dt)
        {
            switch (u.Order)
            {
                case Order.Move:
                    if (MoveTowards(u, u.Destination, dt)) u.Order = Order.Idle;
                    return;
                case Order.Attack:
                    if (u.Target == null || u.Target.Dead)
                    {
                        u.Order = Order.Idle;
                        return;
                    }
                    Engage(u, u.Target, dt);
                    return;
                case Order.AttackMove:
                    var seen = NearestVisible(u);
                    if (seen != null) Engage(u, seen, dt);
                    else if (MoveTowards(u, u.Destination, dt)) u.Order = Order.Idle;
                    return;
                default:
                    var near = NearestVisible(u);
                    if (near != null) Engage(u, near, dt);
                    return;
            }
        }

        void Engage(Unit u, Unit target, float dt)
        {
            Vector2 d = target.Position - u.Position;
            float gap = d.magnitude - u.Radius - target.Radius;
            if (u.Stats.MinRange > 0f && gap < u.Stats.MinRange)
            {
                // Too close for a gun that fires in an arc: back off
                MoveTowards(u, u.Position - d.normalized * 3f, dt, 0f);
                return;
            }
            if (gap > u.Stats.Range)
            {
                MoveTowards(u, target.Position, dt, u.Radius + target.Radius + u.Stats.Range * 0.9f);
                return;
            }
            if (u.Cooldown > 0f) return;
            u.Cooldown = u.Stats.Cooldown;
            Fired?.Invoke(u, target.Position);
            if (u.Stats.Splash > 0f)
                Shells.Add(new Shell { From = u.Position, To = target.Position, Flight = 0.9f, Team = u.Team, Damage = u.Stats.Damage, Splash = u.Stats.Splash });
            else Damage(target, u.Stats.Damage);
        }

        void Damage(Unit target, float amount)
        {
            target.Health -= amount;
            if (target.Health <= 0f) target.Dead = true;
        }

        void StepShells(float dt)
        {
            for (int i = Shells.Count - 1; i >= 0; i--)
            {
                var s = Shells[i];
                s.Age += dt;
                if (s.Age < s.Flight) continue;
                // A shell lands where the target was, and hurts every enemy near there
                foreach (var u in Units)
                {
                    if (u.Dead || u.Team == s.Team) continue;
                    if ((u.Position - s.To).magnitude - u.Radius <= s.Splash) Damage(u, s.Damage);
                }
                Shells.RemoveAt(i);
            }
        }

        /// <summary> Pushes overlapping units apart; bases do not move </summary>
        void Separate()
        {
            for (int i = 0; i < Units.Count; i++)
            for (int j = i + 1; j < Units.Count; j++)
            {
                Unit a = Units[i], b = Units[j];
                if (a.Dead || b.Dead) continue;
                if (a.Kind == UnitKind.Worker && a.Phase == HarvestPhase.Gathering || b.Kind == UnitKind.Worker && b.Phase == HarvestPhase.Gathering) continue;
                Vector2 d = b.Position - a.Position;
                float min = a.Radius + b.Radius, dist = d.magnitude;
                if (dist >= min) continue;
                Vector2 n = dist > 1e-4f ? d / dist : new Vector2(1f, 0f);
                float push = min - dist;
                bool aFixed = a.Kind == UnitKind.Base, bFixed = b.Kind == UnitKind.Base;
                if (aFixed && bFixed) continue;
                if (aFixed) b.Position = Clamp(b.Position + n * push);
                else if (bFixed) a.Position = Clamp(a.Position - n * push);
                else
                {
                    a.Position = Clamp(a.Position - n * push * 0.5f);
                    b.Position = Clamp(b.Position + n * push * 0.5f);
                }
            }
        }
    }

    /// <summary>
    ///     The AI player: keeps its workers busy, builds up to six of them, then trains two soldiers for each artillery
    ///     piece. When its army is big enough it attack-moves on the enemy base, and needs a bigger army each time; when
    ///     enemies come near its base, the army turns to defend it
    /// </summary>
    public sealed class Commander
    {
        public readonly int Team;
        public int AttackSize = 6;
        public string Plan = "building up";
        float timer;
        int trained;

        public Commander(int team) => Team = team;

        public void Think(Battle battle, float dt)
        {
            timer -= dt;
            if (timer > 0f || battle.Winner >= 0) return;
            timer = 0.5f;
            var home = battle.Bases[Team];
            var enemyBase = battle.Bases[1 - Team];
            var army = new List<Unit>();
            foreach (var u in battle.Units)
            {
                if (u.Team != Team || u.Dead) continue;
                if (u.Kind == UnitKind.Worker && u.Order == Order.Idle) battle.Harvest(u, battle.NearestCrystal(u.Position));
                if (u.Combat) army.Add(u);
            }

            if (battle.Queue[Team].Count < 2)
            {
                if (battle.Count(Team, UnitKind.Worker) < 6) battle.Train(Team, UnitKind.Worker);
                else if (battle.Train(Team, trained % 3 == 2 ? UnitKind.Artillery : UnitKind.Soldier)) trained++;
            }

            // Defend: an enemy within 18 m of home
            Unit intruder = null;
            foreach (var u in battle.Units)
                if (u.Team != Team && !u.Dead && u.Kind != UnitKind.Base && (u.Position - home.Position).sqrMagnitude < 18f * 18f) intruder = u;
            if (intruder != null)
            {
                Plan = "defending the base";
                foreach (var u in army)
                    if (u.Order != Order.Attack || u.Target == null) battle.AttackMove(u, intruder.Position);
                return;
            }

            int ready = 0;
            foreach (var u in army) if (u.Order != Order.AttackMove) ready++;
            if (ready >= AttackSize)
            {
                Plan = $"attacking with {ready}";
                foreach (var u in army) battle.AttackMove(u, enemyBase.Position);
                AttackSize += 2;
            }
            else if (ready > 0 && Plan.StartsWith("defending"))
            {
                Plan = "building up";
                foreach (var u in army)
                    if (u.Order == Order.Idle) battle.MoveTo(u, home.Position + new Vector2(Team == 0 ? 7f : -7f, 0f));
            }
        }
    }
}
