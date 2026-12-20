// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using System.Linq;

namespace Prototypes.AutoBattler
{
    /// <summary> The pool of unit copies shared by both players, and the shop rolls drawn from it </summary>
    public sealed class Pool
    {
        public readonly int[] Left = new int[Roster.All.Length];
        readonly Random random;

        public Pool(int seed)
        {
            random = new Random(seed);
            foreach (var d in Roster.All) Left[d.Id] = Roster.PoolSize(d.Cost);
        }

        /// <summary> A cost by the level's odds, then a unit of that cost weighted by the copies left </summary>
        public UnitDef Draw(int level)
        {
            var odds = Roster.Odds(level);
            int roll = random.Next(100), cost = 1;
            for (int c = 0, sum = 0; c < 3; c++)
            {
                sum += odds[c];
                if (roll < sum)
                {
                    cost = c + 1;
                    break;
                }
            }
            for (; cost >= 1; cost--)
            {
                int total = 0;
                foreach (var d in Roster.All)
                    if (d.Cost == cost) total += Left[d.Id];
                if (total == 0) continue;
                int pick = random.Next(total);
                foreach (var d in Roster.All)
                {
                    if (d.Cost != cost) continue;
                    if (pick < Left[d.Id])
                    {
                        Left[d.Id]--;
                        return d;
                    }
                    pick -= Left[d.Id];
                }
            }
            return null;
        }

        public void Return(UnitDef d, int copies = 1) => Left[d.Id] += copies;

        public int Next(int n) => random.Next(n);
    }

    /// <summary> A place a piece can stand: a bench slot or a hex of the player's half </summary>
    public readonly struct Spot : IEquatable<Spot>
    {
        public readonly bool Bench;
        public readonly int Index, Col, Row;

        Spot(bool bench, int index, int col, int row)
        {
            Bench = bench;
            Index = index;
            Col = col;
            Row = row;
        }

        public static Spot OnBench(int index) => new Spot(true, index, 0, 0);
        public static Spot OnBoard(int col, int row) => new Spot(false, 0, col, row);
        public bool Equals(Spot o) => Bench == o.Bench && Index == o.Index && Col == o.Col && Row == o.Row;
        public override bool Equals(object o) => o is Spot s && Equals(s);
        public override int GetHashCode() => (Bench ? 1 : 0) + Index * 3 + Col * 31 + Row * 331;
    }

    public sealed class Player
    {
        public const int BenchSize = 8, OwnRows = 4;
        public static readonly int[] XpToNext = { 0, 2, 2, 6, 10, 20, 32, 50, int.MaxValue };

        public string Name;
        public int Hp = 100, Gold, Level = 1, Xp, Streak;
        public readonly Piece[] Bench = new Piece[BenchSize];
        public readonly Dictionary<(int col, int row), Piece> Board = new Dictionary<(int, int), Piece>();
        public readonly UnitDef[] Shop = new UnitDef[5];
        public bool Alive => Hp > 0;
        public int Wins, Losses;

        public IEnumerable<Piece> AllPieces() => Board.Values.Concat(Bench.Where(b => b != null));

        public int FreeBench()
        {
            for (int i = 0; i < BenchSize; i++)
                if (Bench[i] == null) return i;
            return -1;
        }

        public void RefreshShop(Pool pool)
        {
            for (int i = 0; i < Shop.Length; i++)
            {
                if (Shop[i] != null) pool.Return(Shop[i]);
                Shop[i] = pool.Draw(Level);
            }
        }

        public bool Reroll(Pool pool)
        {
            if (Gold < 2) return false;
            Gold -= 2;
            RefreshShop(pool);
            return true;
        }

        public bool BuyXp()
        {
            if (Gold < 4 || Level >= 8) return false;
            Gold -= 4;
            AddXp(4);
            return true;
        }

        public void AddXp(int xp)
        {
            Xp += xp;
            while (Level < 8 && Xp >= XpToNext[Level])
            {
                Xp -= XpToNext[Level];
                Level++;
            }
        }

        /// <summary> Would buying this make three of a kind? Then it fits even with a full bench </summary>
        bool Completes(UnitDef d) => AllPieces().Count(p => p.Def == d && p.Stars == 1) >= 2;

        public bool CanBuy(int slot) => Shop[slot] != null && Gold >= Shop[slot].Cost && (FreeBench() >= 0 || Completes(Shop[slot]));

        public bool Buy(int slot)
        {
            if (!CanBuy(slot)) return false;
            var d = Shop[slot];
            Gold -= d.Cost;
            Shop[slot] = null;
            // The new copy goes to the bench only if it does not merge at once, so a full bench is no obstacle to a merge
            Merge(new Piece { Def = d });
            return true;
        }

        /// <summary>
        ///     Three copies of a unit at the same stars become one with a star more, on the board if any of them was
        ///     there. It can chain: three two-stars make a three-star
        /// </summary>
        void Merge(Piece added)
        {
            var three = added.Stars >= 3 ? new List<Piece>()
                : AllPieces().Where(p => p != added && p.Def == added.Def && p.Stars == added.Stars).Take(2).ToList();
            if (three.Count < 2)
            {
                if (!AllPieces().Contains(added)) Bench[FreeBench()] = added;
                return;
            }
            three.Add(added);
            var star = new Piece { Def = added.Def, Stars = added.Stars + 1 };
            (int, int)? spot = null;
            foreach (var kv in Board.ToList())
                if (three.Contains(kv.Value))
                {
                    spot ??= kv.Key;
                    Board.Remove(kv.Key);
                }
            for (int i = 0; i < BenchSize; i++)
                if (three.Contains(Bench[i])) Bench[i] = null;
            if (spot.HasValue) Board[spot.Value] = star;
            else Bench[FreeBench()] = star;
            Merge(star);
        }

        /// <summary> The piece at a bench slot or a board hex, or null </summary>
        public Piece At(Spot s) => s.Bench ? Bench[s.Index] : Board.TryGetValue((s.Col, s.Row), out var p) ? p : null;

        void Put(Spot s, Piece p)
        {
            if (s.Bench) Bench[s.Index] = p;
            else if (p == null) Board.Remove((s.Col, s.Row));
            else Board[(s.Col, s.Row)] = p;
        }

        /// <summary> Moves or swaps two places; a bench unit joins the board only while the level leaves room for one more </summary>
        public bool Move(Spot from, Spot to)
        {
            var a = At(from);
            var b = At(to);
            if (a == null || from.Equals(to)) return false;
            if (!from.Bench && !OwnHalf(from.Col, from.Row) || !to.Bench && !OwnHalf(to.Col, to.Row)) return false;
            if (from.Bench && !to.Bench && b == null && BoardFull) return false;
            Put(from, b);
            Put(to, a);
            return true;
        }

        public void Sell(Piece p, Pool pool)
        {
            Gold += p.Value;
            pool.Return(p.Def, p.Stars == 1 ? 1 : p.Stars == 2 ? 3 : 9);
            foreach (var kv in Board.ToList())
                if (kv.Value == p) Board.Remove(kv.Key);
            for (int i = 0; i < BenchSize; i++)
                if (Bench[i] == p) Bench[i] = null;
        }

        public bool BoardFull => Board.Count >= Level;

        public int XpLeft => Level >= 8 ? 0 : XpToNext[Level] - Xp;

        /// <summary> Gold at the start of a round: 5, one per 10 banked (up to 5), and more for a run of wins or losses </summary>
        public int Income()
        {
            int interest = Math.Min(Gold / 10, 5);
            int run = Math.Abs(Streak);
            int streak = run >= 5 ? 3 : run >= 4 ? 2 : run >= 2 ? 1 : 0;
            return 5 + interest + streak;
        }

        public static bool OwnHalf(int col, int row) => col >= 0 && col < Hex.Cols && row >= 0 && row < OwnRows;
    }

    /// <summary> Two players, a shared pool, rounds of shopping then fighting, until one runs out of health </summary>
    public sealed class Game
    {
        public readonly Player[] Players = { new Player { Name = "You" }, new Player { Name = "Rival" } };
        public readonly Pool Pool;
        public int Round;
        public Combat Fight;
        public int Seed;
        public string LastResult = "";

        public Game(int seed)
        {
            Seed = seed;
            Pool = new Pool(seed);
            foreach (var p in Players)
            {
                p.Gold = 0;
                p.RefreshShop(Pool);
            }
            StartRound();
        }

        public bool Over => Players.Any(p => !p.Alive);

        public void StartRound()
        {
            Round++;
            foreach (var p in Players)
            {
                p.Gold += p.Income();
                if (Round > 1) p.AddXp(2);
                p.RefreshShop(Pool);
            }
        }

        public Combat StartFight()
        {
            Fight = new Combat();
            Fight.Add(Players[0].Board.Select(kv => (kv.Value, kv.Key.col, kv.Key.row)), 0);
            Fight.Add(Players[1].Board.Select(kv => (kv.Value, kv.Key.col, kv.Key.row)), 1);
            return Fight;
        }

        /// <summary> After the fight: the loser takes damage for each unit left standing against it </summary>
        public void EndFight()
        {
            int w = Fight.Winner;
            for (int i = 0; i < 2; i++)
            {
                var me = Players[i];
                if (w == i)
                {
                    me.Wins++;
                    me.Streak = me.Streak > 0 ? me.Streak + 1 : 1;
                }
                else if (w == 1 - i)
                {
                    me.Losses++;
                    me.Streak = me.Streak < 0 ? me.Streak - 1 : -1;
                    int damage = 2 + Round / 3 + 2 * Fight.Survivors(1 - i);
                    me.Hp -= damage;
                }
            }
            LastResult = w == 2 ? "Draw" : $"{Players[w].Name} won the round";
            Fight = null;
        }

        /// <summary> Plays a whole game with no screen; returns the winner's index, or -1 if neither fell in time </summary>
        public int Play(IShopper first, IShopper second, int maxRounds = 80)
        {
            while (Round <= maxRounds)
            {
                first.Shop(Players[0], Pool, Round);
                second.Shop(Players[1], Pool, Round);
                StartFight().Run();
                EndFight();
                if (Over) return Players[0].Alive ? 0 : 1;
                StartRound();
            }
            return -1;
        }
    }
}
