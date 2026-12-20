// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using System.Linq;

namespace Prototypes.AutoBattler
{
    /// <summary> Something that spends a player's gold and sets out its board before a fight </summary>
    public interface IShopper
    {
        void Shop(Player me, Pool pool, int round);
    }

    /// <summary>
    ///     A simple plan that plays decently: keep gold banked for interest once the early rounds are over, buy copies of
    ///     what it already owns (merges are the biggest jump in strength) and units that complete a trait, level up when
    ///     the gold is spare, and spend everything when its health runs low. Tanks stand in the front row, ranged units at
    ///     the back
    /// </summary>
    public sealed class Brain : IShopper
    {
        static readonly int[] Columns = { 3, 2, 4, 1, 5, 0, 6 };

        public static int Reserve(Player me, int round)
        {
            if (me.Hp <= 35) return 0; // no point in saving when the next losses could end the game
            return round < 4 ? 0 : Math.Min(50, (round - 3) * 10);
        }

        public void Shop(Player me, Pool pool, int round)
        {
            int reserve = Reserve(me, round);
            // Level up only once the board is full: a bigger board with nothing to put on it is wasted gold
            while (me.Level < 8 && round >= 2 && me.AllPieces().Count() >= me.Level && me.Gold - 4 >= reserve && (me.XpLeft <= 4 || me.Gold - 4 >= reserve + 10)) me.BuyXp();
            BuyWhatHelps(me, reserve);
            int rolls = 0;
            while (me.Gold - 2 >= reserve + 3 && (round >= 6 || me.Hp <= 35) && rolls++ < 8)
            {
                me.Reroll(pool);
                BuyWhatHelps(me, reserve);
            }
            Arrange(me);
            // Keep a free bench slot for the next round's buys: sell the bench piece worth least to the plan
            while (me.FreeBench() < 0)
            {
                var worst = me.Bench.Where(p => p != null).OrderBy(p => Keep(me, p)).First();
                me.Sell(worst, pool);
            }
        }

        void BuyWhatHelps(Player me, int reserve)
        {
            while (true)
            {
                int best = -1;
                float bestScore = float.MinValue;
                for (int i = 0; i < me.Shop.Length; i++)
                {
                    if (!me.CanBuy(i)) continue;
                    var d = me.Shop[i];
                    int copies = me.AllPieces().Count(p => p.Def == d);
                    bool roomOnBoard = me.AllPieces().Count() < me.Level;
                    bool affordable = me.Gold - d.Cost >= reserve;
                    if (!affordable && copies == 0 && !roomOnBoard) continue;
                    if (!affordable && me.Gold - d.Cost < reserve - 10) continue; // a pair is worth dipping into the bank a little, not much
                    float score = Score(me, d);
                    if (score > bestScore)
                    {
                        bestScore = score;
                        best = i;
                    }
                }
                if (best < 0 || bestScore < 1f) return;
                me.Buy(best);
            }
        }

        /// <summary> How much a unit from the shop would add: copies towards a merge, traits it completes, its cost </summary>
        public static float Score(Player me, UnitDef d)
        {
            var owned = me.AllPieces().ToList();
            float score = d.Cost * 2f;
            int copies = owned.Count(p => p.Def == d && p.Stars == 1);
            score += copies == 2 ? 30f : copies == 1 ? 12f : 0f;
            if (owned.Any(p => p.Def == d && p.Stars == 2)) score += 4f;
            if (!owned.Any(p => p.Def == d))
            {
                var counts = Combat.TraitCounts(owned);
                foreach (var t in new[] { d.A, d.B })
                {
                    int c = counts[(int)t];
                    score += c == 1 || c == 3 ? 8f : c > 0 ? 2f : 0.5f;
                }
            }
            // A full bench and no merge: only buy what beats the weakest piece already owned
            if (me.FreeBench() < 0 && copies < 2) score = -1f;
            return score;
        }

        /// <summary> How much the plan wants to keep a piece: strength, then copies waiting for a merge </summary>
        static float Keep(Player me, Piece p)
        {
            int copies = me.AllPieces().Count(o => o.Def == p.Def && o.Stars == p.Stars);
            return p.Def.Cost * p.Multiplier * 10f + (copies >= 2 ? 15f : 0f);
        }

        /// <summary> Fields the strongest pieces the level allows, favouring traits that reach a bonus </summary>
        public static void Arrange(Player me)
        {
            var all = me.AllPieces().ToList();
            me.Board.Clear();
            Array.Clear(me.Bench, 0, Player.BenchSize);
            var chosen = new List<Piece>();
            var pool = new List<Piece>(all);
            while (chosen.Count < me.Level && pool.Count > 0)
            {
                var counts = Combat.TraitCounts(chosen);
                Piece best = null;
                float bestValue = float.MinValue;
                foreach (var p in pool)
                {
                    float v = p.Def.Cost * p.Multiplier * 10f + p.Def.Hp * p.Multiplier / 200f;
                    if (!chosen.Any(c => c.Def == p.Def))
                        foreach (var t in new[] { p.Def.A, p.Def.B })
                        {
                            int c = counts[(int)t];
                            v += c == 1 || c == 3 ? 6f : 1f;
                        }
                    else v -= 4f;
                    if (v > bestValue)
                    {
                        bestValue = v;
                        best = p;
                    }
                }
                chosen.Add(best);
                pool.Remove(best);
            }
            var front = chosen.Where(p => p.Def.Range <= 1).OrderByDescending(p => p.Def.Hp * p.Multiplier).ToList();
            var back = chosen.Where(p => p.Def.Range > 1).OrderByDescending(p => p.Def.Damage * p.Multiplier).ToList();
            Place(me, front, new[] { 3, 2, 1 });
            Place(me, back, new[] { 0, 1, 2 });
            int slot = 0;
            foreach (var p in pool) me.Bench[slot++] = p;
        }

        static void Place(Player me, List<Piece> pieces, int[] rows)
        {
            int i = 0;
            foreach (int row in rows)
                foreach (int col in Columns)
                {
                    if (i >= pieces.Count) return;
                    if (me.Board.ContainsKey((col, row))) continue;
                    me.Board[(col, row)] = pieces[i++];
                }
        }
    }

    /// <summary> A baseline that buys at random and sets its units anywhere: the brain should beat it most games </summary>
    public sealed class RandomShopper : IShopper
    {
        readonly Random random;
        public RandomShopper(int seed) => random = new Random(seed);

        public void Shop(Player me, Pool pool, int round)
        {
            for (int tries = 0; tries < 10; tries++)
            {
                int i = random.Next(me.Shop.Length);
                if (random.Next(3) > 0) me.Buy(i);
                if (random.Next(8) == 0) me.BuyXp();
            }
            for (int b = 0; b < Player.BenchSize && !me.BoardFull; b++)
            {
                if (me.Bench[b] == null) continue;
                for (int tries = 0; tries < 30; tries++)
                {
                    var spot = Spot.OnBoard(random.Next(Hex.Cols), random.Next(Player.OwnRows));
                    if (me.At(spot) == null && me.Move(Spot.OnBench(b), spot)) break;
                }
            }
            while (me.FreeBench() < 0) me.Sell(me.Bench[random.Next(Player.BenchSize)], pool);
        }
    }
}
