// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;

namespace Prototypes.BorrowedTime
{
    public enum Skill { Random, Greedy, Search }

    /// <summary>
    ///     Plays a climb. In a fight it tries every order of the cards in its hand on copies, up to a limit, and keeps the first
    ///     step of the best. The copies have the pile face down, so it never knows what it will draw
    /// </summary>
    public sealed class Player
    {
        public Skill Skill = Skill.Search;
        public int Limit = 900;
        /// <summary> Takes any card, to measure what each is worth without the taste of whoever chooses </summary>
        public bool AnyCard;
        public int Looked { get; private set; }
        public float Worth { get; private set; }

        readonly Random random;
        readonly Fight[] table = new Fight[12];
        float best;
        int bestCard, bestTarget;

        public Player(int seed) => random = new Random(seed);

        // ───────────────────────────── In a fight ─────────────────────────────

        /// <summary> The card to play and at whom; −1 to wind </summary>
        public (int card, int target) Choose(Fight f)
        {
            if (Skill == Skill.Random)
            {
                if (f.Hand.Count == 0) return (-1, -1);
                int k = random.Next(f.Hand.Count), t;
                do t = random.Next(f.Foes.Length); while (!f.Foes[t].Alive);
                return (k, t);
            }
            Looked = 0;
            best = float.MinValue;
            bestCard = bestTarget = -1;
            Try(f, 0, -1, -1);
            Worth = best;
            return (bestCard, bestTarget);
        }

        void Try(Fight f, int depth, int firstCard, int firstTarget)
        {
            Looked++;
            // Stopping here means winding, and winding takes time
            var end = table[depth] ??= f.Copy();
            end.Set(f);
            if (!end.Over) end.Wind();
            float v = Value(end) + Drawn * f.Unknown;
            if (v > best)
            {
                best = v;
                bestCard = firstCard;
                bestTarget = firstTarget;
            }
            if (f.Over || Looked > Limit || depth >= table.Length - 1 || Skill == Skill.Greedy && depth > 0) return;
            for (int k = 0; k < f.Hand.Count; k++)
            {
                var c = f.Hand[k];
                bool twin = false;
                for (int j = 0; j < k; j++) twin |= f.Hand[j] == c;
                if (twin) continue;
                for (int t = 0; t < f.Foes.Length; t++)
                {
                    if (!f.Foes[t].Alive) continue;
                    var next = f.Copy();
                    next.Play(k, t);
                    Try(next, depth + 1, depth == 0 ? k : firstCard, depth == 0 ? t : firstTarget);
                    if (!c.Aimed) break;
                }
            }
        }

        public static float Coming = 1.1f, Tick = 0.2f, Harm = 0.9f, Drawn = 2.2f;

        static float Value(Fight f)
        {
            if (f.Lost) return -1000f;
            float v = 1.6f * f.Life + (f.Life < 20 ? 0.8f * (f.Life - 20) : 0f) + 5f * f.Might - 3f * f.Rust - Tick * f.Clock;
            foreach (var e in f.Foes)
            {
                if (!e.Alive) continue;
                float burn = e.Burn * (e.Burn + 1) / 2f;
                v -= 7f + Harm * Math.Max(1f, e.Life + e.Guard - 0.8f * burn) + 3f * e.Might - 2.2f * Math.Min(e.Rust, 4);
                // A blow is paid for little by little as its time comes. Charged only when it lands, letting time pass would look
                // free up to the last tick and terrible after it, and the machine would do nothing at all to put it off
                if (e.Move.Damage > 0) v -= Coming * (e.Move.Damage + e.Might) * e.Move.Hits * Math.Max(-1f, 1f - (e.Next - f.Clock) / (float)e.Move.Wait);
            }
            return f.Won ? 500f + v : v;
        }

        // ───────────────────────────── Between fights ─────────────────────────────

        /// <summary> Does the next thing of a climb, whatever it is </summary>
        public void Step(Climb c)
        {
            switch (c.Stage)
            {
                case Stage.Map: c.Go(Way(c)); break;
                case Stage.Fight:
                {
                    var (card, target) = Choose(c.Fight);
                    if (card < 0) c.Fight.Wind();
                    else c.Fight.Play(card, target);
                    c.Settle();
                    break;
                }
                case Stage.Cards:
                {
                    int take = random.Next(3);
                    if (!AnyCard && Skill == Skill.Search)
                    {
                        take = c.Deck.Count > 17 ? -1 : 0;
                        for (int k = 1; k < 3 && take >= 0; k++) if (Liking(c.Offer[k], c.Deck) > Liking(c.Offer[take], c.Deck)) take = k;
                        if (take >= 0 && Liking(c.Offer[take], c.Deck) < 4f) take = -1;
                    }
                    c.Take(take);
                    break;
                }
                case Stage.Relic: c.TakeGift(random.Next(c.Gifts.Count)); break;
                case Stage.Workshop:
                {
                    if (c.Life < 0.62f * c.Most) { c.Rest(); break; }
                    int which = -1;
                    for (int k = 0; k < c.Deck.Count; k++)
                        if (c.Deck[k].Better != null && (which < 0 || Gain(c.Deck[k]) > Gain(c.Deck[which]))) which = k;
                    if (which < 0 || !c.Improve(which)) c.Rest();
                    break;
                }
            }
        }

        static float Gain(Card c) => Liking(c.Better, null) - Liking(c, null);

        /// <summary> About what a card gives, less what its time costs </summary>
        public static float Liking(Card c, List<Card> deck)
        {
            float v = c.Damage * c.Hits * (c.All ? 1.5f : 1f) + 0.8f * c.Guard + 2.6f * c.Draw + 1.3f * c.Delay * (c.All ? 1.4f : 1f) + 2.4f * Math.Min(c.Rust, 4) + 1.7f * c.Burn * (c.All ? 1.4f : 1f) + 5f * c.Might + 0.8f * c.Heal;
            v += c.Twist == Twist.Counter ? 3f : c.Twist == Twist.Finisher ? 6f : c.Twist == Twist.Late ? 4f : c.Twist == Twist.FromGuard ? 7f : 0f;
            if (deck != null) foreach (var d in deck) if (d == c || d.Better == c || c.Better == d) v -= 1.5f;
            return v - 2f * c.Cost + (c.Spent ? -1f : 0f);
        }

        int Way(Climb c)
        {
            int best = -1;
            float most = float.MinValue;
            for (int l = 0; l < Climb.Lanes; l++)
            {
                if (!c.CanGo(c.Floor + 1, l)) continue;
                var room = c.Map[c.Floor + 1, l].Room;
                float health = c.Life / (float)c.Most, v = (float)random.NextDouble() * 0.2f;
                v += room == Room.Elite ? health > 0.75f ? 1f : -2f : room == Room.Workshop ? health < 0.6f ? 2f : 0.5f : 0.3f;
                if (v > most) { most = v; best = l; }
            }
            return best;
        }
    }
}
