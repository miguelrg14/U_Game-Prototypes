// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;

namespace Prototypes.YesSpeaker
{
    public sealed class Promise
    {
        public Card Card;
        public int Due;
        public string By;
    }

    public sealed class Term
    {
        public string Name, Ending;
        public int Days;
    }

    /// <summary>
    ///     A city on the back of a beast, one question a day, and a Speaker who says yes or no. Any of the four measures that runs dry or over
    ///     ends the term, but not the city: what was done stays done for the next Speaker
    /// </summary>
    public sealed class City
    {
        static readonly string[] Names = { "Anwen", "Bero", "Cass", "Dunya", "Ebo", "Fenna", "Goran", "Hale", "Ines", "Joss", "Kaya", "Lorne", "Mirel", "Nuno", "Oda", "Pell", "Quim", "Runa", "Sorrel", "Tam", "Ulla", "Vesna", "Wick", "Yara", "Zeno" };
        // What each land does by itself, every other day
        static readonly int[][] Drift = { new[] { -1, 1, 0, 0 }, new[] { 0, -2, 0, 1 }, new[] { 1, 0, -1, 0 }, new[] { 0, -1, 1, -1 } };

        public readonly Deck Deck;
        readonly Random random;
        public readonly float[] Measures = new float[4];
        public readonly HashSet<string> Flags = new HashSet<string>();
        public readonly HashSet<string> Seen = new HashSet<string>();
        public readonly HashSet<string> Found = new HashSet<string>(); // endings, across terms
        public readonly List<Promise> Promises = new List<Promise>();
        public readonly List<Term> Past = new List<Term>();
        readonly Dictionary<string, int> last = new Dictionary<string, int>();
        public Land Land;
        public int Day, TermNumber, Total;
        public string Name { get; private set; }
        public Card Card { get; private set; }
        public string Ending { get; private set; }
        Card next;

        public City(Deck deck, int seed)
        {
            Deck = deck;
            random = new Random(seed);
            Land = (Land)random.Next(4);
            Begin();
        }

        /// <summary> A new Speaker takes the chair. Promises of the last one still have to be kept </summary>
        public void Begin()
        {
            TermNumber++;
            Day = 1;
            Ending = null;
            for (int m = 0; m < 4; m++) Measures[m] = 50;
            Name = Names[random.Next(Names.Length)];
            foreach (var p in Promises) p.Due = Math.Max(3, p.Due - Total);
            for (int i = 0; i < Promises.Count; i++) Promises[i].Due += Total;
            Card = Deck.ById[TermNumber == 1 ? "welcome" : "welcome_again"];
            next = null;
        }

        /// <summary> Each day weighs more than the last: nobody is Speaker for ever </summary>
        public float Weight => 1.35f + Day * 0.018f;
        public float Effect(Answer a, int m) => a.Change[m] * Weight;

        public float this[Measure m] => Measures[(int)m];

        bool Holds(Condition c)
        {
            bool yes;
            if (c.Land.HasValue) yes = Land == c.Land.Value;
            else if (c.Sign == ' ') yes = Flags.Contains(c.Word);
            else
            {
                float v = c.Measure.HasValue ? this[c.Measure.Value] : c.Word == "day" ? Day : TermNumber;
                yes = c.Sign == '<' ? v < c.Than : v > c.Than;
            }
            return yes != c.Not;
        }

        public bool CanCome(Card c)
        {
            if (c.Called || c.Once && Seen.Contains(c.Id)) return false;
            foreach (var w in c.When) if (!Holds(w)) return false;
            return true;
        }

        void Draw()
        {
            if (next != null)
            {
                Card = next;
                next = null;
                return;
            }
            // What was promised comes first, on its day
            for (int i = 0; i < Promises.Count; i++)
            {
                if (Promises[i].Due > Total) continue;
                Card = Promises[i].Card;
                Promises.RemoveAt(i);
                return;
            }
            float sum = 0f;
            var can = new List<(Card card, float weight)>();
            foreach (var c in Deck.Cards)
            {
                if (!CanCome(c)) continue;
                // The longer since it was asked, the likelier; never twice within a week
                float rest = last.TryGetValue(c.Id, out int day) ? Math.Min(1f, Math.Max(0f, Total - day - 7) / 16f) : 1.4f;
                float w = c.Weight * rest * (Card != null && Card.Who == c.Who ? 0.35f : 1f);
                if (w <= 0f) continue;
                can.Add((c, w));
                sum += w;
            }
            float roll = (float)random.NextDouble() * sum;
            foreach (var (card, weight) in can)
            {
                Card = card;
                if ((roll -= weight) <= 0f) return;
            }
        }

        public void Say(bool right)
        {
            if (Ending != null) return;
            var a = right ? Card.Right : Card.Left;
            Seen.Add(Card.Id);
            last[Card.Id] = Total;
            float weight = Weight;
            for (int m = 0; m < 4; m++) Measures[m] += a.Change[m] * weight;
            foreach (string f in a.Set) Flags.Add(f);
            foreach (string f in a.Clear) Flags.Remove(f);
            if (a.Go.HasValue) Land = a.Go.Value;
            if (a.Next != null) next = Deck.ById[a.Next];
            if (a.Promise != null) Promises.Add(new Promise { Card = Deck.ById[a.Promise], Due = Total + a.PromiseDays, By = Card.Who });
            Day++;
            Total++;
            if (Total % 2 == 0) for (int m = 0; m < 4; m++) Measures[m] += Drift[(int)Land][m];
            string end = a.End;
            for (int m = 0; m < 4 && end == null; m++)
            {
                if (Measures[m] <= 0f) end = ((Measure)m).ToString().ToLowerInvariant() + "0";
                else if (Measures[m] >= 100f) end = ((Measure)m).ToString().ToLowerInvariant() + "100";
            }
            for (int m = 0; m < 4; m++) Measures[m] = Math.Max(0f, Math.Min(100f, Measures[m]));
            if (end == null) { Draw(); return; }
            Ending = end;
            Found.Add(end);
            Past.Add(new Term { Name = Name, Days = Day - 1, Ending = end });
        }
    }
}
