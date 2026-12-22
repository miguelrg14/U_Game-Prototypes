// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;

namespace Prototypes.BorrowedTime
{
    public enum Room { Fight, Elite, Workshop, Top }
    public enum Stage { Map, Fight, Cards, Relic, Workshop, Won, Lost }

    public sealed class Node
    {
        public Room Room;
        public int Floor, Lane;
        public readonly List<int> Up = new List<int>(); // lanes of the next floor
    }

    /// <summary> A whole climb: the map, the deck that grows and what is won and lost on the way </summary>
    public sealed class Climb
    {
        public const int Floors = 10, Lanes = 4;

        public readonly Node[,] Map = new Node[Floors, Lanes];
        public readonly List<Card> Deck = Card.Starter();
        public readonly List<Relic> Relics = new List<Relic>();
        public readonly List<Card> Offer = new List<Card>();
        public readonly List<Relic> Gifts = new List<Relic>();
        public readonly List<(int floor, int lane)> Trail = new List<(int, int)>();
        public int Life = 75, Most = 75, Floor = -1, Lane;
        public Stage Stage;
        public Fight Fight;
        public readonly int Seed;
        /// <summary> How much life they have, against what their table says </summary>
        public readonly float Tough;
        public static readonly float[] Levels = { 0.62f, 0.75f, 0.9f };
        readonly Random random;
        int fights;

        public Node Here => Floor < 0 ? null : Map[Floor, Lane];

        public Climb(int seed, float tough = 1f)
        {
            Seed = seed;
            Tough = tough;
            random = new Random(seed * 31 + 7);
            // Three walks from the bottom to the top that may meet but never cross
            int[] starts = { 0, random.Next(1, 3), 3 };
            foreach (int start in starts)
            {
                int lane = start;
                for (int f = 0; f < Floors - 1; f++)
                {
                    At(f, lane);
                    int to = f == Floors - 2 ? 1 : lane + random.Next(-1, 2);
                    to = Math.Max(0, Math.Min(Lanes - 1, to));
                    if (f < Floors - 2)
                    {
                        if (to < lane && Map[f, lane - 1] != null && Map[f, lane - 1].Up.Contains(lane)) to = lane;
                        if (to > lane && Map[f, lane + 1] != null && Map[f, lane + 1].Up.Contains(lane)) to = lane;
                    }
                    if (!Map[f, lane].Up.Contains(to)) Map[f, lane].Up.Add(to);
                    lane = to;
                }
                At(Floors - 1, 1);
            }
            foreach (var n in Map)
            {
                if (n == null) continue;
                if (n.Floor == Floors - 1) n.Room = Room.Top;
                else if (n.Floor == Floors - 2) n.Room = Room.Workshop;
                else if (n.Floor < 2) n.Room = Room.Fight;
                else
                {
                    double r = random.NextDouble();
                    n.Room = r < 0.2 ? Room.Workshop : r < 0.42 && n.Floor > 2 ? Room.Elite : Room.Fight;
                }
            }
        }

        void At(int f, int lane)
        {
            if (Map[f, lane] == null) Map[f, lane] = new Node { Floor = f, Lane = lane };
        }

        public bool CanGo(int floor, int lane) =>
            Stage == Stage.Map && floor == Floor + 1 && floor < Floors && lane >= 0 && lane < Lanes && Map[floor, lane] != null && (Floor < 0 || Here.Up.Contains(lane));

        public bool Go(int lane)
        {
            if (!CanGo(Floor + 1, lane)) return false;
            Floor++;
            Lane = lane;
            Trail.Add((Floor, lane));
            if (Here.Room == Room.Workshop)
            {
                Stage = Stage.Workshop;
                return true;
            }
            Fight = new Fight(Deck, Life, Most, Who(), Relics, random.Next(), Tough);
            Stage = Stage.Fight;
            return true;
        }

        Foe[] Who()
        {
            if (Here.Room == Room.Top) return new[] { Foe.Escapement };
            if (Here.Room == Room.Elite) return random.Next(2) == 0 ? new[] { Foe.Pendulum } : new[] { Foe.Bell, Foe.Bell };
            fights++;
            Foe[][] early = { new[] { Foe.Rat, Foe.Rat }, new[] { Foe.Sentry }, new[] { Foe.Moth, Foe.Rat }, new[] { Foe.Crab } };
            Foe[][] late = { new[] { Foe.Sentry, Foe.Moth }, new[] { Foe.Stoker, Foe.Rat }, new[] { Foe.Crab, Foe.Crab }, new[] { Foe.Rat, Foe.Rat, Foe.Rat, Foe.Rat }, new[] { Foe.Stoker, Foe.Moth }, new[] { Foe.Sentry, Foe.Crab } };
            var from = fights <= 3 ? early : late;
            return from[random.Next(from.Length)];
        }

        /// <summary> Call it when a fight is over </summary>
        public void Settle()
        {
            if (Stage != Stage.Fight || !Fight.Over) return;
            Life = Fight.Life;
            if (Fight.Lost) { Stage = Stage.Lost; return; }
            if (Here.Room == Room.Top) { Stage = Stage.Won; return; }
            if (Relics.Contains(Relic.Bandage)) Life = Math.Min(Most, Life + 4);
            Offer.Clear();
            while (Offer.Count < 3)
            {
                var c = Card.Pool[random.Next(Card.Pool.Count)];
                if (random.NextDouble() < 0.04 * Floor) c = c.Better;
                if (!Offer.Exists(o => o == c || o == c.Better || o.Better == c)) Offer.Add(c);
            }
            Gifts.Clear();
            if (Here.Room == Room.Elite)
                for (int guard = 0; Gifts.Count < 2 && guard < 200; guard++)
                {
                    var r = (Relic)random.Next(7);
                    if (!Relics.Contains(r) && !Gifts.Contains(r)) Gifts.Add(r);
                }
            Stage = Stage.Cards;
        }

        /// <summary> −1 leaves them all: a small deck comes round sooner </summary>
        public void Take(int k)
        {
            if (Stage != Stage.Cards) return;
            if (k >= 0) Deck.Add(Offer[k]);
            Stage = Gifts.Count > 0 ? Stage.Relic : Stage.Map;
        }

        public void TakeGift(int k)
        {
            if (Stage != Stage.Relic) return;
            Relics.Add(Gifts[k]);
            Stage = Stage.Map;
        }

        public int RestHeals => Math.Min(Most - Life, 22);

        public void Rest()
        {
            if (Stage != Stage.Workshop) return;
            Life += RestHeals;
            Stage = Stage.Map;
        }

        public bool Improve(int k)
        {
            if (Stage != Stage.Workshop || Deck[k].Better == null) return false;
            Deck[k] = Deck[k].Better;
            Stage = Stage.Map;
            return true;
        }

        public bool Scrap(int k)
        {
            if (Stage != Stage.Workshop || Deck.Count <= 5) return false;
            Deck.RemoveAt(k);
            Stage = Stage.Map;
            return true;
        }
    }
}
