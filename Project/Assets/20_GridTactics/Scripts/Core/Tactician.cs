// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using System.Linq;

namespace Prototypes.GridTactics
{
    /// <summary> One unit's turn: where it ends up and what it acts on (null to wait) </summary>
    public sealed class Order
    {
        public Unit Unit, Target;
        public int X, Y;
        public float Score;
        public string Why = "";
    }

    public interface ICommander
    {
        /// <summary> The next order for the side to move, or null when it has nothing left to do </summary>
        Order Next(Battle battle);
    }

    /// <summary>
    ///     Tries every tile each unit can reach and every action from there, and scores them: damage dealt, a bonus for a
    ///     kill, minus the counterattack, minus how much enemy damage could land on that tile next turn, plus cover, plus
    ///     getting closer to the fight. Units that can finish someone off go first
    /// </summary>
    public sealed class Tactician : ICommander
    {
        public float ThreatWeight = 0.18f, ApproachWeight = 0.5f;

        public Order Next(Battle b)
        {
            Order best = null;
            var threat = b.Threat(b.Team);
            foreach (var u in b.Living(b.Team).ToList())
            {
                if (u.Acted) continue;
                var o = Best(b, u, threat);
                if (best == null || o.Score > best.Score) best = o;
            }
            return best;
        }

        public Order Best(Battle b, Unit u, int[,] threat)
        {
            var goal = Distances(b, u);
            // Caution fades as the battle drags on, so two careful sides do not stare at each other forever
            float caution = ThreatWeight * Math.Max(0f, 1f - b.Turn / 12f);
            Order best = null;
            foreach (var kv in b.Reach(u))
            {
                var (x, y) = kv.Key;
                float place = Cover(b, x, y) * 1.2f - threat[x, y] * caution - goal[x, y] * ApproachWeight;
                if (threat[x, y] >= u.Hp) place -= 6f;
                Consider(ref best, new Order { Unit = u, X = x, Y = y, Score = place - 0.5f, Why = "moves" });
                foreach (var t in b.Targets(u, x, y))
                {
                    float s = place;
                    string why;
                    if (u.Stats.Heals)
                    {
                        int healed = Math.Min(Battle.HealAmount, t.Stats.Hp - t.Hp);
                        s += healed * 1.3f + (1f - (float)t.Hp / t.Stats.Hp) * 6f;
                        why = $"heals {t.Stats.Name} for {healed}";
                    }
                    else
                    {
                        // Predict needs the attacker on the tile it would attack from
                        var f = b.Predict(u, x, y, t);
                        s += f.Dealt + t.Stats.Attack * 0.3f - f.Taken * 0.8f;
                        if (f.Kills) s += 12f + t.Stats.Attack;
                        if (f.Dies) s -= 30f;
                        why = f.Kills ? $"finishes {t.Stats.Name}" : $"hits {t.Stats.Name} for {f.Dealt}" + (f.Counter ? $", takes {f.Taken}" : "");
                    }
                    Consider(ref best, new Order { Unit = u, X = x, Y = y, Target = t, Score = s, Why = why });
                }
            }
            return best;
        }

        static void Consider(ref Order best, Order o)
        {
            if (best == null || o.Score > best.Score) best = o;
        }

        static float Cover(Battle b, int x, int y) => Battle.Cover(b.Map[x, y]);

        /// <summary>
        ///     Steps over open ground to where the unit wants to be: next to an enemy, or for a cleric next to the most hurt
        ///     friend. Units are ignored here, so the distance stays smooth
        /// </summary>
        static int[,] Distances(Battle b, Unit u)
        {
            var d = new int[Battle.W, Battle.H];
            for (int x = 0; x < Battle.W; x++)
                for (int y = 0; y < Battle.H; y++)
                    d[x, y] = 99;
            var queue = new Queue<(int, int)>();
            IEnumerable<Unit> goals = u.Stats.Heals
                ? b.Living(u.Team).Where(o => o != u).OrderBy(o => (float)o.Hp / o.Stats.Hp).Take(1)
                : b.Living(1 - u.Team);
            foreach (var g in goals)
            {
                d[g.X, g.Y] = 0;
                queue.Enqueue((g.X, g.Y));
            }
            while (queue.Count > 0)
            {
                var (x, y) = queue.Dequeue();
                foreach (var (nx, ny) in Battle.Neighbours(x, y))
                {
                    if (!Battle.Passable(b.Map[nx, ny]) || d[nx, ny] <= d[x, y] + Battle.Cost(b.Map[nx, ny])) continue;
                    d[nx, ny] = d[x, y] + Battle.Cost(b.Map[nx, ny]);
                    queue.Enqueue((nx, ny));
                }
            }
            return d;
        }
    }

    /// <summary> Moves somewhere at random and attacks something if it can: the baseline the tactician must beat </summary>
    public sealed class RandomCommander : ICommander
    {
        readonly Random random;
        public RandomCommander(int seed) => random = new Random(seed);

        public Order Next(Battle b)
        {
            var u = b.Living(b.Team).FirstOrDefault(o => !o.Acted);
            if (u == null) return null;
            var tiles = b.Reach(u).Keys.ToList();
            var (x, y) = tiles[random.Next(tiles.Count)];
            var targets = b.Targets(u, x, y).ToList();
            return new Order { Unit = u, X = x, Y = y, Target = targets.Count > 0 ? targets[random.Next(targets.Count)] : null };
        }
    }

    public static class Play
    {
        /// <summary> Carries out an order: move, then act or wait </summary>
        public static void Apply(Battle b, Order o)
        {
            b.Move(o.Unit, o.X, o.Y);
            if (o.Target != null) b.Act(o.Unit, o.Target);
            else b.Wait(o.Unit);
        }

        /// <summary> Plays a whole battle with no screen; returns the winner </summary>
        public static int Run(Battle b, ICommander blue, ICommander red)
        {
            while (!b.Over)
            {
                var o = (b.Team == 0 ? blue : red).Next(b);
                if (o == null) b.EndTurn();
                else Apply(b, o);
            }
            return b.Winner;
        }
    }
}
