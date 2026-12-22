// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;

namespace Prototypes.YesSpeaker
{
    public enum Mind { Coin, Pleaser, Careful, Curious }

    /// <summary> Speakers that answer by themselves, from tossing a coin to weighing where each answer leaves the city </summary>
    public static class Minds
    {
        public static bool Choose(City city, Mind mind, Random r)
        {
            if (mind == Mind.Coin) return r.Next(2) == 1;
            float left = Worth(city, city.Card.Left, mind), right = Worth(city, city.Card.Right, mind);
            return Math.Abs(left - right) < 1e-4f ? r.Next(2) == 1 : right > left;
        }

        static float Worth(City city, Answer a, Mind mind)
        {
            if (mind == Mind.Pleaser) return a.Change[(int)Measure.People];
            float worth = 0f;
            for (int m = 0; m < 4; m++)
            {
                // Danger grows fast near either end
                float off = Math.Min(1.2f, Math.Abs(city.Measures[m] + city.Effect(a, m) - 50f) / 50f);
                worth -= off * off + 4f * (float)Math.Pow(off, 8);
            }
            if (mind != Mind.Curious) return worth;
            // Would rather see what happens
            if (a.End != null) worth += 5f;
            foreach (string f in a.Set) if (!city.Flags.Contains(f) && f != "asked_way") worth += 0.6f;
            if (a.Next != null || a.Promise != null) worth += 0.6f;
            return worth;
        }
    }

    /// <summary> Lives through many cities a slice at a time, to know how long terms last, how they end and which cards nobody sees </summary>
    public sealed class Census
    {
        public readonly Mind Mind;
        public readonly int Cities, TermsEach;
        public int Lived, Terms, Days;
        public readonly Dictionary<string, int> Endings = new Dictionary<string, int>(), Shown = new Dictionary<string, int>();
        readonly Deck deck;

        public Census(Deck deck, Mind mind, int cities, int termsEach = 6)
        {
            this.deck = deck;
            Mind = mind;
            Cities = cities;
            TermsEach = termsEach;
        }

        public bool Done => Lived >= Cities;
        public float Mean => Terms == 0 ? 0f : (float)Days / Terms;

        public void Step()
        {
            var city = new City(deck, 1000 + Lived);
            var r = new Random(Lived);
            for (int t = 0; t < TermsEach; t++)
            {
                if (t > 0) city.Begin();
                while (city.Ending == null && city.Day < 400)
                {
                    Shown[city.Card.Id] = Shown.TryGetValue(city.Card.Id, out int n) ? n + 1 : 1;
                    city.Say(Minds.Choose(city, Mind, r));
                }
                Terms++;
                Days += city.Day - 1;
                string end = city.Ending ?? "still going";
                Endings[end] = Endings.TryGetValue(end, out int k) ? k + 1 : 1;
            }
            Lived++;
        }
    }
}
