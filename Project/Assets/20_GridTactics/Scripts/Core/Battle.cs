// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using System.Linq;

namespace Prototypes.GridTactics
{
    public enum Terrain { Plain, Forest, Hill, Water, Rock }
    public enum Kind { Knight, Archer, Mage, Cleric, Rider }

    /// <summary> The numbers of each kind of unit, all made for this demo </summary>
    public sealed class KindStats
    {
        public Kind Kind;
        public string Name;
        public int Hp, Attack, Defence, Move, MinRange, MaxRange;
        public bool Magic, Heals;

        public static readonly KindStats[] All =
        {
            new KindStats { Kind = Kind.Knight, Name = "Knight", Hp = 22, Attack = 9, Defence = 5, Move = 4, MinRange = 1, MaxRange = 1 },
            new KindStats { Kind = Kind.Archer, Name = "Archer", Hp = 15, Attack = 8, Defence = 2, Move = 4, MinRange = 2, MaxRange = 3 },
            new KindStats { Kind = Kind.Mage, Name = "Mage", Hp = 13, Attack = 9, Defence = 1, Move = 4, MinRange = 1, MaxRange = 2, Magic = true },
            new KindStats { Kind = Kind.Cleric, Name = "Cleric", Hp = 14, Attack = 3, Defence = 2, Move = 4, MinRange = 1, MaxRange = 1, Heals = true },
            new KindStats { Kind = Kind.Rider, Name = "Rider", Hp = 18, Attack = 8, Defence = 3, Move = 6, MinRange = 1, MaxRange = 1 },
        };

        public static KindStats Of(Kind k) => All[(int)k];
    }

    public sealed class Unit
    {
        public int Id, Team, X, Y, Hp;
        public KindStats Stats;
        public bool Moved, Acted;
        public bool Alive => Hp > 0;
        public bool Done => Acted;
        public Kind Kind => Stats.Kind;

        public Unit Clone() => (Unit)MemberwiseClone();
    }

    /// <summary> What one attack would do: damage each way and whether someone falls </summary>
    public struct Forecast
    {
        public int Dealt, Taken;
        public bool Kills, Dies, Counter;
    }

    /// <summary>
    ///     A square map of terrain and two small armies taking turns. A unit moves once, by the cost of the ground, then
    ///     attacks, heals or waits. A target that survives strikes back if the attacker stands within its own range
    /// </summary>
    public sealed class Battle
    {
        public const int W = 12, H = 10;
        public readonly Terrain[,] Map = new Terrain[W, H];
        public readonly List<Unit> Units = new List<Unit>();
        public int Turn, Team, Seed;
        public int Winner = -1;

        public static int Cost(Terrain t) => t switch { Terrain.Plain => 1, Terrain.Forest => 2, Terrain.Hill => 2, _ => 99 };
        public static int Cover(Terrain t) => t switch { Terrain.Forest => 2, Terrain.Hill => 1, _ => 0 };
        public static bool Passable(Terrain t) => t != Terrain.Water && t != Terrain.Rock;
        public static bool Inside(int x, int y) => x >= 0 && y >= 0 && x < W && y < H;
        public static int Distance(int x1, int y1, int x2, int y2) => Math.Abs(x1 - x2) + Math.Abs(y1 - y2);

        public bool Over => Winner >= 0;

        public Unit At(int x, int y)
        {
            foreach (var u in Units)
                if (u.Alive && u.X == x && u.Y == y) return u;
            return null;
        }

        public IEnumerable<Unit> Living(int team) => Units.Where(u => u.Alive && u.Team == team);

        public Battle Clone()
        {
            var b = new Battle { Turn = Turn, Team = Team, Seed = Seed, Winner = Winner };
            Array.Copy(Map, b.Map, Map.Length);
            foreach (var u in Units) b.Units.Add(u.Clone());
            return b;
        }

        // ───────────────────────────── Map ─────────────────────────────

        /// <summary>
        ///     Random terrain: clumps of forest and hills, a river with fords, a few rocks. Redrawn until every open tile
        ///     joins up, so no unit can be walled in
        /// </summary>
        public static Battle Generate(int seed)
        {
            var random = new Random(seed);
            for (int attempt = 0; ; attempt++)
            {
                var b = new Battle { Seed = seed };
                for (int i = 0; i < 5; i++) Clump(b, random, Terrain.Forest, 3 + random.Next(4));
                for (int i = 0; i < 3; i++) Clump(b, random, Terrain.Hill, 2 + random.Next(3));
                // A river crossing the middle from top to bottom, with two fords
                int rx = W / 2 - 1 + random.Next(2);
                int ford1 = 1 + random.Next(3), ford2 = H - 2 - random.Next(3);
                for (int y = 0; y < H; y++)
                {
                    if (y != ford1 && y != ford2) b.Map[rx, y] = Terrain.Water;
                    if (random.Next(3) == 0) rx = Math.Max(3, Math.Min(W - 4, rx + random.Next(3) - 1));
                }
                for (int i = 0; i < 4; i++) b.Map[random.Next(W), random.Next(H)] = Terrain.Rock;
                // Each army's corner is kept clear
                for (int x = 0; x < 3; x++)
                    for (int y = 0; y < 4; y++)
                    {
                        b.Map[x, y] = Terrain.Plain;
                        b.Map[W - 1 - x, H - 1 - y] = Terrain.Plain;
                    }
                if (!b.Connected()) continue;
                b.Deploy();
                return b;
            }
        }

        static void Clump(Battle b, Random random, Terrain t, int size)
        {
            int x = random.Next(W), y = random.Next(H);
            for (int i = 0; i < size; i++)
            {
                b.Map[x, y] = t;
                x = Math.Max(0, Math.Min(W - 1, x + random.Next(3) - 1));
                y = Math.Max(0, Math.Min(H - 1, y + random.Next(3) - 1));
            }
        }

        public bool Connected()
        {
            int open = 0;
            (int, int)? start = null;
            for (int x = 0; x < W; x++)
                for (int y = 0; y < H; y++)
                    if (Passable(Map[x, y]))
                    {
                        open++;
                        start ??= (x, y);
                    }
            var seen = new bool[W, H];
            var queue = new Queue<(int, int)>();
            queue.Enqueue(start.Value);
            seen[start.Value.Item1, start.Value.Item2] = true;
            int reached = 0;
            while (queue.Count > 0)
            {
                var (x, y) = queue.Dequeue();
                reached++;
                foreach (var (nx, ny) in Neighbours(x, y))
                    if (Passable(Map[nx, ny]) && !seen[nx, ny])
                    {
                        seen[nx, ny] = true;
                        queue.Enqueue((nx, ny));
                    }
            }
            return reached == open;
        }

        static readonly (int, int)[] Steps = { (1, 0), (-1, 0), (0, 1), (0, -1) };

        public static IEnumerable<(int x, int y)> Neighbours(int x, int y)
        {
            foreach (var (dx, dy) in Steps)
                if (Inside(x + dx, y + dy)) yield return (x + dx, y + dy);
        }

        /// <summary> Two mirrored armies of six in opposite corners </summary>
        void Deploy()
        {
            var army = new[]
            {
                (Kind.Knight, 2, 1), (Kind.Knight, 1, 2), (Kind.Rider, 2, 3), (Kind.Archer, 0, 1), (Kind.Mage, 1, 0), (Kind.Cleric, 0, 0),
            };
            foreach (var (k, x, y) in army)
            {
                Add(k, 0, x, y);
                Add(k, 1, W - 1 - x, H - 1 - y);
            }
        }

        public Unit Add(Kind k, int team, int x, int y)
        {
            var s = KindStats.Of(k);
            var u = new Unit { Id = Units.Count, Team = team, X = x, Y = y, Stats = s, Hp = s.Hp };
            Units.Add(u);
            return u;
        }

        // ───────────────────────────── Rules ─────────────────────────────

        /// <summary>
        ///     Every tile a unit can end its move on, with the cost to get there. Ground costs 1 or 2; enemies block the
        ///     way, friends can be walked through but not stopped on
        /// </summary>
        public Dictionary<(int x, int y), int> Reach(Unit u)
        {
            var best = new Dictionary<(int, int), int> { [(u.X, u.Y)] = 0 };
            if (u.Moved) return best;
            var open = new SortedSet<(int cost, int x, int y)> { (0, u.X, u.Y) };
            while (open.Count > 0)
            {
                var (c, x, y) = open.Min;
                open.Remove(open.Min);
                foreach (var (nx, ny) in Neighbours(x, y))
                {
                    var t = Map[nx, ny];
                    if (!Passable(t)) continue;
                    var other = At(nx, ny);
                    if (other != null && other.Team != u.Team) continue;
                    int nc = c + Cost(t);
                    if (nc > u.Stats.Move) continue;
                    if (best.TryGetValue((nx, ny), out int old) && old <= nc) continue;
                    best[(nx, ny)] = nc;
                    open.Add((nc, nx, ny));
                }
            }
            // Friends' tiles were for passing through only
            foreach (var key in best.Keys.ToList())
            {
                var other = At(key.Item1, key.Item2);
                if (other != null && other != u) best.Remove(key);
            }
            return best;
        }

        public static bool InRange(Unit u, int fromX, int fromY, int x, int y, Terrain standing)
        {
            int d = Distance(fromX, fromY, x, y);
            int max = u.Stats.MaxRange + (u.Kind == Kind.Archer && standing == Terrain.Hill ? 1 : 0); // archers see further from a hill
            return d >= u.Stats.MinRange && d <= max;
        }

        /// <summary> Enemies (or, for a cleric, hurt friends) a unit could act on from a tile </summary>
        public IEnumerable<Unit> Targets(Unit u, int fromX, int fromY)
        {
            foreach (var o in Units)
            {
                if (!o.Alive || o == u) continue;
                if (u.Stats.Heals ? o.Team != u.Team || o.Hp >= o.Stats.Hp : o.Team == u.Team) continue;
                if (InRange(u, fromX, fromY, o.X, o.Y, Map[fromX, fromY])) yield return o;
            }
        }

        public int Damage(Unit attacker, Unit target, int tx, int ty)
        {
            int defence = attacker.Stats.Magic ? target.Stats.Defence / 2 : target.Stats.Defence + Cover(Map[tx, ty]);
            return Math.Max(1, attacker.Stats.Attack - defence);
        }

        public static int HealAmount = 8;

        /// <summary> The outcome of attacking from a tile, counterattack included, without changing anything </summary>
        public Forecast Predict(Unit attacker, int fromX, int fromY, Unit target)
        {
            var f = new Forecast { Dealt = Damage(attacker, target, target.X, target.Y) };
            f.Kills = f.Dealt >= target.Hp;
            if (!f.Kills && InRange(target, target.X, target.Y, fromX, fromY, Map[target.X, target.Y]) && !target.Stats.Heals)
            {
                f.Counter = true;
                // The counter is computed against the attacker standing on its new tile
                int defence = target.Stats.Magic ? attacker.Stats.Defence / 2 : attacker.Stats.Defence + Cover(Map[fromX, fromY]);
                f.Taken = Math.Max(1, target.Stats.Attack - defence);
                f.Dies = f.Taken >= attacker.Hp;
            }
            return f;
        }

        public bool Move(Unit u, int x, int y)
        {
            if (u.Team != Team || u.Moved || u.Acted || !Reach(u).ContainsKey((x, y))) return false;
            u.X = x;
            u.Y = y;
            u.Moved = true;
            return true;
        }

        /// <summary> Attack or heal; returns the forecast that happened </summary>
        public Forecast Act(Unit u, Unit target)
        {
            if (u.Team != Team || u.Acted || !Targets(u, u.X, u.Y).Contains(target)) throw new InvalidOperationException("not a legal action");
            u.Moved = u.Acted = true;
            if (u.Stats.Heals)
            {
                int before = target.Hp;
                target.Hp = Math.Min(target.Stats.Hp, target.Hp + HealAmount);
                CheckEnd();
                return new Forecast { Dealt = -(target.Hp - before) };
            }
            var f = Predict(u, u.X, u.Y, target);
            target.Hp -= f.Dealt;
            if (f.Counter) u.Hp -= f.Taken;
            CheckEnd();
            return f;
        }

        public void Wait(Unit u)
        {
            if (u.Team != Team) return;
            u.Moved = u.Acted = true;
        }

        public void EndTurn()
        {
            foreach (var u in Units) u.Moved = u.Acted = false;
            Team = 1 - Team;
            if (Team == 0) Turn++;
            CheckEnd();
        }

        void CheckEnd()
        {
            bool a = Living(0).Any(), b = Living(1).Any();
            if (!a || !b) Winner = a ? 0 : b ? 1 : 2;
            // A long stand-off goes to whoever has more health left
            else if (Turn >= 40) Winner = Health(0) >= Health(1) ? 0 : 1;
        }

        public int Health(int team) => Living(team).Sum(u => u.Hp);

        /// <summary> How much damage enemies could bring onto each tile next turn: their reach plus their range </summary>
        public int[,] Threat(int team)
        {
            var threat = new int[W, H];
            foreach (var e in Units)
            {
                if (!e.Alive || e.Team == team || e.Stats.Heals) continue;
                var moved = e.Moved;
                e.Moved = false;
                var hit = new bool[W, H];
                foreach (var (x, y) in Reach(e).Keys)
                    for (int tx = 0; tx < W; tx++)
                        for (int ty = 0; ty < H; ty++)
                            if (!hit[tx, ty] && InRange(e, x, y, tx, ty, Map[x, y])) hit[tx, ty] = true;
                e.Moved = moved;
                for (int tx = 0; tx < W; tx++)
                    for (int ty = 0; ty < H; ty++)
                        if (hit[tx, ty]) threat[tx, ty] += e.Stats.Attack;
            }
            return threat;
        }
    }
}
