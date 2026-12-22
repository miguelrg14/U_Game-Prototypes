// Miguel Rodríguez Gallego
using System;

namespace Prototypes.FiveFirsts
{
    /// <summary> Dreams of bodies: tries thousands of small changes in its head, and keeps those that would do better at one thing </summary>
    public static class Dreamer
    {
        /// <summary> How ready a body is for a first. From 1 on, it should be able to </summary>
        public static float Ready(Genes g, First f)
        {
            switch (f)
            {
                case First.Crown: return g.Reach / (Game.CrownHeight * 1.01f);
                case First.Islet: return g.Swim * Island.Breath / ((MathF.Sqrt(Island.IsletX * Island.IsletX + Island.IsletY * Island.IsletY) - Island.IsletR - Island.Shore) * 1.15f);
                case First.Flit: return g.Speed / (Game.FlitSpeed * 1.04f);
                case First.Tusker:
                    // Seconds that I last, over seconds that it lasts
                    float mine = g.Health / (9f * (0.7f + 0.6f) * g.Hide + 0.6f * 1.5f * g.Hide), its = Game.TuskerHealth / (g.Attack * 0.6f * 2f);
                    return MathF.Sqrt(mine / its) / 1.1f;
                default: return MathF.Sqrt(g.Sight * Game.ByNight * g.Speed / 75f);
            }
        }

        /// <summary> The best body for one thing that so much matter can pay for </summary>
        public static Genes Dream(First f, float matter, int seed, int tries = 3000)
        {
            var dice = new Dice(seed * 5 + (int)f);
            Genes best = null;
            float top = float.MinValue;
            for (int start = 0; start < 3; start++)
            {
                var g = Genes.Starter();
                float at = Worth(g, f, matter);
                for (int k = 0; k < tries / 3; k++)
                {
                    var c = g.Child(dice, 0.3f * (1f - (float)k * 3 / tries) + 0.02f);
                    float w = Worth(c, f, matter);
                    if (w <= at) continue;
                    g = c; at = w;
                }
                if (at > top) { top = at; best = g; }
            }
            return best;
        }

        static float Worth(Genes g, First f, float matter)
        {
            float over = MathF.Max(0f, g.Cost - matter), ready = Ready(g, f);
            // Once it is enough, being quick, seeing far and costing little are what is left to want
            return MathF.Min(ready, 1.08f) * 10f + MathF.Min(ready, 2f) * 0.2f + g.Speed * 0.05f + g.Sight * 0.01f - g.Cost * 0.02f - over * 100f;
        }
    }

    /// <summary> Plays by itself: dreams a body for each first, goes for the one it is readiest for, and eats while it is not ready for any </summary>
    public sealed class Pilot
    {
        readonly Game game;
        readonly int seed;
        public First? Goal;
        public string Doing = "";
        public Genes Next;
        readonly Genes[] dreams = new Genes[Game.Firsts];
        float dreamt = -1f, turn, stuck;
        int falls;
        Plant food;

        public Pilot(Game game, int seed) { this.game = game; this.seed = seed; }

        void Choose()
        {
            if (game.Matter - dreamt >= 0.25f || dreamt < 0f || game.Matter == Game.Begin + Game.Grown + game.Count && dreamt < game.Matter)
            {
                dreamt = game.Matter;
                for (int k = 0; k < Game.Firsts; k++) if (!game.Done[k]) dreams[k] = Dreamer.Dream((First)k, dreamt, seed);
            }
            Goal = null; Next = null;
            float best = 1f;
            for (int k = 0; k < Game.Firsts; k++)
            {
                if (game.Done[k]) continue;
                float hour = game.Island.Hour, r = Dreamer.Ready(dreams[k], (First)k);
                if (k == (int)First.Flower && hour > 2f && hour < 18f) continue; // not now
                if (r < best) continue;
                best = r; Goal = (First)k; Next = dreams[k];
            }
        }

        public (float x, float y, bool use) Act()
        {
            var me = game.Me;
            if (game.Falls != falls) { falls = game.Falls; Goal = null; }
            if (Goal is First g && (game.Done[(int)g] || g == First.Flower && game.Island.Hour > 5f && game.Island.Hour < 18f)) Goal = null;
            if (Goal == null) Choose();
            if (Goal == null) return Eat();
            if (Next != null)
            {
                Doing = "To the nest, for another body";
                if (!game.AtNest) return To(Game.NestX, Game.NestY);
                game.Become(Next.Copy());
                Next = null;
            }
            Doing = Game.Names[(int)Goal.Value];
            switch (Goal.Value)
            {
                case First.Crown: { var (x, y, _) = To(Game.CrownX, Game.CrownY); return (x, y, game.Food != null && game.Food.Great); }
                case First.Islet:
                    // To the nearest beach first, to go in with all the air
                    return To(Island.IsletX, Island.IsletY);
                case First.Flit:
                {
                    float d = MathF.Sqrt(MathF.Pow(game.Flit.X - me.X, 2f) + MathF.Pow(game.Flit.Y - me.Y, 2f)), ahead = MathF.Min(1.5f, d / 9f) * game.Flit.Speed;
                    return To(game.Flit.X + MathF.Cos(game.Flit.Face) * ahead, game.Flit.Y + MathF.Sin(game.Flit.Face) * ahead);
                }
                case First.Tusker: { var (x, y, _) = To(game.Tusker.X, game.Tusker.Y); return (x, y, true); }
                default:
                    if (!game.Blooming) { Doing = "Waiting for the night"; return Home2(); }
                    if (game.FlowerSeen) return To(game.FlowerX, game.FlowerY);
                    // Round and round, one look apart from the last round
                    turn += Island.Dt * me.Genes.Speed / MathF.Max(8f, Round);
                    if (turn > 6.28f) { turn -= 6.28f; ring++; }
                    return To(Round * MathF.Cos(turn), Round * MathF.Sin(turn));
            }
        }

        int ring;
        float Round => ring % 2 == 0 ? 33f : 17f;
        (float, float, bool) Home2() { turn = 0f; ring = 0; return To(30f, 0f); }

        (float, float, bool) To(float x, float y)
        {
            var me = game.Me;
            float dx = x - me.X, dy = y - me.Y, d = MathF.Sqrt(dx * dx + dy * dy);
            return d < 0.2f ? (0f, 0f, false) : (dx / d, dy / d, false);
        }

        (float, float, bool) Eat()
        {
            Doing = "Eating, to have more to be made of";
            var me = game.Me;
            stuck += Island.Dt;
            if (food == null || food.Food < 0.05f || stuck > 9f)
            {
                stuck = 0f; food = null;
                float best = 0f;
                foreach (var p in game.Island.Plants)
                {
                    if (p.Great || p.Height > me.Genes.Reach) continue;
                    float w = p.Food / (3f + MathF.Sqrt((p.X - me.X) * (p.X - me.X) + (p.Y - me.Y) * (p.Y - me.Y)));
                    if (w > best) { best = w; food = p; }
                }
            }
            // Whoever could eat me goes first
            foreach (var b in game.Island.Beasts)
            {
                if (b.Prey != me) continue;
                float dx = me.X - b.X, dy = me.Y - b.Y, d = MathF.Sqrt(dx * dx + dy * dy) + 0.01f;
                if (d < 9f) return (dx / d - me.X * 0.02f, dy / d - me.Y * 0.02f, false);
            }
            if (food == null) return (0f, 0f, false);
            var (x, y, _) = To(food.X, food.Y);
            return game.Food == food ? (0f, 0f, true) : (x, y, false);
        }
    }
}
