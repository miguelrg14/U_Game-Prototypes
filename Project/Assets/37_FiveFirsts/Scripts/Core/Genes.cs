// Miguel Rodríguez Gallego
using System;

namespace Prototypes.FiveFirsts
{
    public enum Gene { Size, Length, Girth, Neck, Legs, LegLength, Jaw, Horns, Tail, Eyes, Spikes, Hue, Tint, Pattern }

    /// <summary> Small and always the same for the same seed </summary>
    public sealed class Dice
    {
        uint s;
        public Dice(int seed) => s = (uint)seed * 2654435761u + 0x9E3779B9u | 1u;
        public float Next() { s ^= s << 13; s ^= s >> 17; s ^= s << 5; return (s & 0xFFFFFF) / 16777216f; }
        public float Between(float a, float b) => a + (b - a) * Next();
        public float Bell() => (Next() + Next() + Next() + Next() - 2f) * 0.87f;
    }

    /// <summary>
    ///     A body as fourteen numbers from 0 to 1, and all that follows from them. Nothing is free: each part costs matter. Whoever edits
    ///     a body has so much matter to spend; a wild one pays for it in hunger
    /// </summary>
    public sealed class Genes
    {
        public const int Count = 14, Parts = 11;
        static readonly float[] price = { 2.5f, 0.5f, 0.8f, 2.5f, 1.2f, 2f, 1.5f, 1.5f, 3.4f, 1.5f, 1.5f };

        public readonly float[] G = new float[Count];
        public float this[Gene g] { get => G[(int)g]; set => G[(int)g] = Math.Min(1f, Math.Max(0f, value)); }

        public float Scale, LegLength, Reach, Speed, Swim, Sight, Attack, Health, Hide, Mass, Cost, Upkeep;
        public int Pairs;

        public Genes() { }
        public Genes(params float[] g) { Array.Copy(g, G, g.Length); Work(); }
        public Genes Copy() => new Genes(G);

        public static Genes Starter() => new Genes(0.15f, 0.3f, 0.3f, 0.1f, 0.5f, 0.2f, 0.1f, 0f, 0.1f, 0.2f, 0f, 0.08f, 0.5f, 0.6f);

        public static float Price(Gene g) => (int)g < Parts ? price[(int)g] : 0f;

        public Genes Work()
        {
            float size = G[0], neck = G[3], leg = G[5], jaw = G[6], horns = G[7], tail = G[8], spikes = G[10], girth = G[2];
            Scale = 0.6f + 1.2f * size;
            Pairs = 1 + Math.Min(2, (int)(G[4] * 3f));
            LegLength = Scale * (0.3f + 0.9f * leg);
            Reach = LegLength + Scale * (0.4f + 1.5f * neck);
            Speed = 2.7f * (0.7f + 1.5f * leg) * MathF.Pow(Scale, 0.3f) * (Pairs == 1 ? 1.08f : Pairs == 2 ? 1f : 0.92f) / (1f + 0.3f * (horns + spikes) + 0.25f * girth + 0.2f * neck);
            Swim = (0.7f + 3.6f * tail) * (1f - 0.45f * leg) * (1f - 0.35f * spikes);
            Sight = 6f + 14f * G[9];
            float strong = MathF.Pow(Scale, 1.5f);
            Attack = strong * (0.25f + 1.6f * jaw + 1.5f * horns);
            Health = 4f * Scale * Scale * (0.7f + girth);
            Hide = 1f / (1f + 1.8f * spikes);
            Mass = Scale * Scale * Scale * (0.5f + girth) * (0.7f + 0.6f * G[1]);
            Cost = 0f;
            for (int k = 0; k < Parts; k++) Cost += k == 4 ? price[k] * Pairs / 3f : price[k] * G[k];
            Upkeep = 0.012f * MathF.Pow(Mass, 0.7f) + 0.0032f * Cost;
            return this;
        }

        public float Graze => 1f - 0.85f * G[6];
        public float Meat => MathF.Max(0f, G[6] - 0.25f) / 0.75f;

        public Genes Child(Dice dice, float change)
        {
            var c = new Genes();
            for (int k = 0; k < Count; k++)
            {
                float g = G[k] + (dice.Next() < 0.35f ? dice.Bell() * change : 0f);
                c.G[k] = k == (int)Gene.Hue ? g - MathF.Floor(g) : Math.Min(1f, Math.Max(0f, g));
            }
            return c.Work();
        }

        public static Genes Random(Dice dice)
        {
            var g = new Genes();
            for (int k = 0; k < Count; k++) g.G[k] = k < Parts ? MathF.Pow(dice.Next(), 1.6f) : dice.Next();
            return g.Work();
        }
    }
}
