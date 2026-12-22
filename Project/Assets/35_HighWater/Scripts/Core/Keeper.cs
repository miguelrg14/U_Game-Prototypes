// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;

namespace Prototypes.HighWater
{
    /// <summary> Runs the attic by itself: feeds at the last safe moment, heals the worst, and sends out who can best be spared </summary>
    public static class Keeper
    {
        public static void Decide(Attic a)
        {
            int food = a.Food, water = a.Water;
            var in_ = a.People.FindAll(p => p.Inside);
            in_.Sort((x, y) => y.Thirst.CompareTo(x.Thirst));
            foreach (var p in in_)
            {
                p.Drink = water > 0 && p.Thirst >= (water > 3 * in_.Count ? 1 : 2);
                if (p.Drink) water--;
            }
            in_.Sort((x, y) => y.Hunger.CompareTo(x.Hunger));
            foreach (var p in in_)
            {
                p.Eat = food > 0 && p.Hunger >= (food > 3 * in_.Count ? 2 : 4);
                if (p.Eat) food--;
            }
            Person worst = null;
            foreach (var p in in_) if (p.Hurt + p.Sick > 0 && (worst == null || p.Hurt + p.Sick > worst.Hurt + worst.Sick)) worst = p;
            a.Healing = worst != null && a.Medicine > 0 ? worst : null;
            a.Row = a.Has(Thing.Oars) && food > in_.Count;
            // Somebody goes out when there is little left, if somebody else stays
            bool someoneOut = a.People.Exists(p => p.Here && p.Away > 0);
            if (!someoneOut && in_.Count > 1 && (water < 2 * in_.Count || food < in_.Count || a.Medicine == 0 && worst != null))
            {
                var go = in_.Find(p => p.Fit && p.Is == Thing.Otto) ?? in_.Find(p => p.Fit && p.Is == null) ?? in_.Find(p => p.Fit);
                if (go != null)
                {
                    a.Going = go;
                    go.Drink = go.Drink || water > 0;
                    go.Eat = go.Eat || food > 1;
                }
            }
            else if (in_.Count == 1 && !someoneOut && (water == 0 || food == 0) && in_[0].Fit) a.Going = in_[0];
            if (a.Today == null) return;
            // The answer that needs something we have is the one somebody wrote with care; otherwise, the likeliest to go well
            float best = float.MinValue;
            foreach (var c in a.Today.Choices)
            {
                if (!a.Can(c)) continue;
                float worth = c.Chance * Value(c.Good) + (1f - c.Chance) * Value(c.Bad);
                if (worth > best) { best = worth; a.Answer = c; }
            }
        }

        static float Value(string what)
        {
            if (string.IsNullOrEmpty(what)) return 0f;
            float v = 0f;
            string[] w = what.Split(' ');
            for (int i = 0; i < w.Length; i++)
            {
                if (w[i] == "rescue") v += 100f;
                else if (w[i] == "hurt" || w[i] == "sick") v -= 5f;
                else if (w[i] == "clue") v += 5f;
                else if (w[i] == "gain") { v += 3f; i++; }
                else if (w[i] == "lose") { v -= 3f; i++; }
                else v += int.Parse(w[i].Substring(w[i].IndexOfAny(new[] { '+', '-' }))) * (w[i][0] == 's' ? 1.6f : w[i][0] == 'h' ? 1.5f : 1f);
            }
            return v;
        }

        public static Attic Live(IEnumerable<Thing> saved, int seed, int most = 200)
        {
            var a = new Attic(saved, seed);
            while (a.End == End.None && a.Day < most) { Decide(a); a.Night(); }
            return a;
        }

        /// <summary> People taken out of there; nobody if it ended badly </summary>
        public static int Rescued(Attic a) => a.End == End.None || a.End == End.Lost ? 0 : a.Aboard;
    }

    /// <summary>
    ///     What is each thing worth? Fills attics at random, and lives through each one twice, with the thing and without it, with the same luck.
    ///     The difference in people rescued is what it is worth
    /// </summary>
    public sealed class Lab
    {
        public readonly int Many;
        public int Done;
        public readonly float[] With = new float[Things.Many], Without = new float[Things.Many];
        public int Tried;

        public Lab(int many) => Many = many;
        public bool Over => Done >= Many;
        public float Worth(Thing t) => Done == 0 ? 0f : (With[(int)t] - Without[(int)t]) / Done;

        public void Step()
        {
            var r = new Random(Done);
            var kit = new List<Thing>();
            for (var t = Thing.Water; t <= Thing.Pip; t++)
                for (int k = 0; k < (t <= Thing.Food ? 6 : 1); k++) if (r.NextDouble() < 0.6) kit.Add(t);
            for (var t = Thing.Water; t <= Thing.Pip; t++)
            {
                var without = new List<Thing>(kit);
                without.Remove(t);
                var with = new List<Thing>(without) { t };
                With[(int)t] += Keeper.Rescued(Keeper.Live(with, Done));
                Without[(int)t] += Keeper.Rescued(Keeper.Live(without, Done));
                Tried += 2;
            }
            Done++;
        }
    }
}
