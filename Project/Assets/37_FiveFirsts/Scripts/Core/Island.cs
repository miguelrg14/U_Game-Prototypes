// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;

namespace Prototypes.FiveFirsts
{
    public sealed class Plant { public float X, Y, Height, Food; public bool Great; }

    public sealed class Beast
    {
        public Genes Genes;
        public int Id, Line, Generation;
        public float X, Y, Face, Speed, Energy, Health, Age, Breath = Island.Breath, Think, GoX, GoY, Hurt, Eating, Walked;
        public bool Dead, Wet, Run;
        public Beast Prey, Fear;
        public Plant Food;
        public float Room => 0.6f + Genes.Mass;
        public float Radius => Genes.Scale * 0.45f;
    }

    /// <summary>
    ///     An island where bodies are tried out. Everybody eats what they can reach, runs from what could eat them, and whoever has
    ///     something to spare leaves an egg that is nearly the same as they are. Nobody picks who does well
    /// </summary>
    public sealed class Island
    {
        public const float Dt = 1f / 20f, Shore = 46f, Breath = 5.5f, DayLength = 150f;
        public const int Most = 80, Lines = 5, PerLine = 22;
        public const float IsletX = 55f, IsletY = 46f, IsletR = 6f;

        public readonly List<Beast> Beasts = new List<Beast>();
        public readonly List<Plant> Plants = new List<Plant>();
        public readonly Dice Dice;
        public float Time = 40f, Change = 0.16f;
        public int Births, Eaten, Starved;
        /// <summary> One that is moved from outside, by hand or by a plan </summary>
        public Beast Mine;
        int ids;
        readonly bool hunters;
        readonly float[] empty = new float[Lines];

        public Island(int seed, float low = 0.25f, float high = 3.4f, bool hunters = true, float bend = 2f, int plants = 230)
        {
            Dice = new Dice(seed);
            this.hunters = hunters;
            for (int k = 0; k < plants; k++)
            {
                float a = Dice.Next() * MathF.PI * 2f, r = 4f + (Shore - 7f) * MathF.Sqrt(Dice.Next()), t = Dice.Next();
                // Most of what grows, grows low
                Plants.Add(new Plant { X = r * MathF.Cos(a), Y = r * MathF.Sin(a), Height = low + (high - low) * MathF.Pow(t, bend), Food = Dice.Next() });
            }
            for (int line = 0; line < 5; line++)
            {
                bool hunter = line == 4;
                if (hunter && !hunters) break;
                var g = Genes.Starter();
                for (int k = 0; k < Genes.Parts; k++) g.G[k] = Math.Min(1f, Math.Max(0f, g.G[k] + Dice.Bell() * 0.25f));
                g[Gene.Hue] = 0.2f + 0.17f * line; g[Gene.Tint] = Dice.Next(); g[Gene.Pattern] = Dice.Next();
                if (hunter) { g[Gene.Jaw] = 0.8f; g[Gene.Size] = 0.4f; g[Gene.LegLength] = 0.45f; g[Gene.Eyes] = 0.5f; g[Gene.Hue] = 0.97f; }
                float a = line * 1.26f + 0.5f;
                for (int k = 0; k < (hunter ? 5 : 9); k++) Add(g.Child(Dice, Change), 26f * MathF.Cos(a) + Dice.Bell() * 9f, 26f * MathF.Sin(a) + Dice.Bell() * 9f, line, 0);
            }
        }

        public Beast Add(Genes g, float x, float y, int line, int generation)
        {
            var b = new Beast { Genes = g, X = x, Y = y, GoX = x, GoY = y, Line = line, Generation = generation, Id = ++ids, Face = Dice.Next() * 6.28f, Health = g.Health, Think = Dice.Next() * 0.4f };
            b.Energy = b.Room * 0.55f;
            Beasts.Add(b);
            return b;
        }

        public static bool Water(float x, float y) => x * x + y * y > Shore * Shore && (x - IsletX) * (x - IsletX) + (y - IsletY) * (y - IsletY) > IsletR * IsletR;
        public float Hour => Time % DayLength / DayLength * 24f;
        public bool Night => Hour < 5.5f || Hour > 20.5f;

        static float Far(Beast a, Beast b) => (a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y);
        /// <summary> Would <paramref name="a"/> win against <paramref name="b"/>, and by how much? Over 1, yes </summary>
        public static float Edge(Genes a, Genes b) => a.Attack * b.Hide * a.Health / MathF.Max(0.01f, b.Attack * a.Hide * b.Health);

        public void Step()
        {
            Time += Dt;
            foreach (var p in Plants) if (!p.Great) p.Food = MathF.Min(1f, p.Food + Dt * 0.02f);
            Settle();
            for (int k = Beasts.Count - 1; k >= 0; k--)
            {
                var b = Beasts[k];
                b.Hurt = MathF.Max(0f, b.Hurt - Dt * 2f);
                b.Eating = MathF.Max(0f, b.Eating - Dt * 3f);
                if (b.Dead) { Beasts.RemoveAt(k); continue; }
                b.Age += Dt;
                if (b != Mine)
                {
                    if ((b.Think -= Dt) <= 0f) { b.Think = 0.35f; Decide(b); }
                    Act(b);
                    float effort = b.Speed / MathF.Max(0.1f, b.Genes.Speed);
                    b.Energy -= Dt * b.Genes.Upkeep * (0.5f + 0.9f * effort * effort);
                    if (b.Energy <= 0f) { b.Dead = true; Starved++; continue; }
                    if (b.Age > 170f) { b.Dead = true; continue; }
                    if (b.Age > 14f && b.Energy > b.Room * 0.85f && Beasts.Count < Most && Of(b.Line) < PerLine)
                    {
                        b.Energy *= 0.45f;
                        Births++;
                        Add(b.Genes.Child(Dice, Change), b.X + Dice.Bell() * 1.5f, b.Y + Dice.Bell() * 1.5f, b.Line, b.Generation + 1);
                    }
                }
                b.Health = MathF.Min(b.Genes.Health, b.Health + Dt * b.Genes.Health * 0.03f);
            }
        }

        /// <summary> A place left empty is taken by a few who come ashore: children of somebody who does well elsewhere </summary>
        void Settle()
        {
            for (int line = 0; line < Lines; line++)
            {
                if (line == 4 && !hunters || Of(line) > 0) { empty[line] = 0f; continue; }
                if ((empty[line] += Dt) < (line == 4 ? 12f : 25f) || Beasts.Count == 0) continue;
                Beast like = null;
                for (int k = 0; k < 20 && (like == null || like == Mine); k++) like = Beasts[(int)(Dice.Next() * Beasts.Count)];
                if (like == null || like == Mine) continue;
                var g = like.Genes.Child(Dice, 0.5f);
                g[Gene.Hue] = Dice.Next(); g[Gene.Pattern] = Dice.Next(); g[Gene.Tint] = Dice.Next();
                g[Gene.Jaw] = line == 4 ? 0.8f : g[Gene.Jaw] * 0.3f;
                float a = Dice.Next() * 6.28f;
                for (int k = 0; k < 6; k++) Add(g.Child(Dice, Change), 38f * MathF.Cos(a) + Dice.Bell() * 3f, 38f * MathF.Sin(a) + Dice.Bell() * 3f, line, like.Generation + 1);
            }
        }

        void Decide(Beast b)
        {
            var g = b.Genes;
            float sight = g.Sight * (Night ? 0.6f : 1f), danger = sight * sight, best = 0f;
            b.Fear = null; b.Prey = null; b.Food = null;
            foreach (var o in Beasts)
            {
                if (o == b || o.Dead || o.Line == b.Line && o != Mine || o == Mine && Game.Home(o.X, o.Y)) continue;
                float d = Far(o, b);
                if (d > sight * sight) continue;
                if (o.Genes.Meat > 0.2f && d < danger && Edge(o.Genes, g) > 1.1f) { danger = d; b.Fear = o; }
                if (g.Meat > 0.2f && b.Energy < b.Room * 0.9f && Edge(g, o.Genes) > 1.3f)
                {
                    // Worth: what is on it, by how likely it is to be caught before it is far
                    float worth = o.Genes.Mass * g.Meat * MathF.Min(1.5f, g.Speed / o.Genes.Speed) / (3f + MathF.Sqrt(d));
                    if (worth > best) { best = worth; b.Prey = o; }
                }
            }
            if (b.Fear != null && danger < MathF.Pow(4f + b.Fear.Genes.Speed, 2f))
            {
                float dx = b.X - b.Fear.X, dy = b.Y - b.Fear.Y, l = MathF.Sqrt(dx * dx + dy * dy) + 0.01f;
                b.GoX = b.X + dx / l * 8f; b.GoY = b.Y + dy / l * 8f;
                if (Water(b.GoX, b.GoY)) { float side = b.Id % 2 == 0 ? 1f : -1f; b.GoX = b.X - dy / l * 8f * side - b.X * 0.1f; b.GoY = b.Y + dx / l * 8f * side - b.Y * 0.1f; }
                b.Run = true; b.Prey = null;
                return;
            }
            b.Run = b.Prey != null;
            if (b.Prey != null) return;
            if (g.Graze > 0.25f && b.Energy < b.Room * 0.98f)
                foreach (var p in Plants)
                {
                    if (p.Great || p.Food < 0.25f || p.Height > g.Reach || p.Height < g.LegLength * 0.45f - g.G[3] * 0.8f) continue;
                    float d = MathF.Sqrt((p.X - b.X) * (p.X - b.X) + (p.Y - b.Y) * (p.Y - b.Y));
                    if (d > sight) continue;
                    float worth = p.Food / (2f + d);
                    if (worth > best) { best = worth; b.Food = p; }
                }
            if (b.Food != null) { b.GoX = b.Food.X; b.GoY = b.Food.Y; return; }
            if (MathF.Abs(b.GoX - b.X) + MathF.Abs(b.GoY - b.Y) > 1.5f && Dice.Next() > 0.05f) return;
            float a = b.Face + Dice.Bell() * 1.6f, far = 7f;
            b.GoX = b.X + far * MathF.Cos(a); b.GoY = b.Y + far * MathF.Sin(a);
            if (Water(b.GoX * 1.05f, b.GoY * 1.05f)) { b.GoX = b.X * 0.6f; b.GoY = b.Y * 0.6f; }
        }

        void Act(Beast b)
        {
            if (b.Prey != null) { if (b.Prey.Dead || b.Prey == Mine && Game.Home(Mine.X, Mine.Y)) b.Prey = null; else { b.GoX = b.Prey.X; b.GoY = b.Prey.Y; } }
            float dx = b.GoX - b.X, dy = b.GoY - b.Y, d = MathF.Sqrt(dx * dx + dy * dy);
            if (b.Food != null && d < b.Radius + 0.5f) { Move(b, 0f, 0f); b.Face += Turn(b.Face, MathF.Atan2(dy, dx)) * 0.2f; Graze(b, b.Food); return; }
            float pace = b.Run ? 1f : 0.55f;
            if (d < 0.3f) pace = 0f;
            Move(b, dx / (d + 0.001f) * pace, dy / (d + 0.001f) * pace);
            if (b.Prey != null && Touch(b, b.Prey)) Bite(b, b.Prey);
        }

        public static bool Touch(Beast a, Beast b) => Far(a, b) < MathF.Pow(a.Radius + b.Radius + 0.35f, 2f);

        public static float Turn(float from, float to) { float d = (to - from) % (2f * MathF.PI); return d > MathF.PI ? d - 2f * MathF.PI : d < -MathF.PI ? d + 2f * MathF.PI : d; }

        public void Move(Beast b, float ix, float iy)
        {
            float l = MathF.Sqrt(ix * ix + iy * iy);
            b.Wet = Water(b.X, b.Y);
            float want = MathF.Min(1f, l) * (b.Wet ? b.Genes.Swim : b.Genes.Speed);
            b.Speed += (want - b.Speed) * 0.25f;
            if (l > 0.01f) b.Face += Turn(b.Face, MathF.Atan2(iy, ix)) * 0.28f;
            float x = b.X + MathF.Cos(b.Face) * b.Speed * Dt, y = b.Y + MathF.Sin(b.Face) * b.Speed * Dt;
            // The wild ones do not go in
            if (b != Mine && Water(x, y)) { float r = MathF.Sqrt(x * x + y * y); x *= (Shore - 0.1f) / r; y *= (Shore - 0.1f) / r; }
            b.X = x; b.Y = y;
            b.Walked += b.Speed * Dt;
            b.Breath = b.Wet ? b.Breath - Dt : MathF.Min(Breath, b.Breath + Dt * 3f);
        }

        public float Graze(Beast b, Plant p)
        {
            float bite = MathF.Min(p.Food, Dt * 0.55f * MathF.Sqrt(b.Genes.Scale));
            p.Food -= bite;
            float good = bite * 0.6f * b.Genes.Graze;
            b.Energy = MathF.Min(b.Room, b.Energy + good);
            b.Eating = 1f;
            return good;
        }

        public void Bite(Beast b, Beast prey)
        {
            prey.Health -= Dt * b.Genes.Attack * prey.Genes.Hide * 2f;
            prey.Hurt = 1f;
            // Whoever is bitten bites back, and thorns do it by themselves
            b.Health -= Dt * (prey.Genes.Attack * 0.7f + prey.Genes.G[10] * 1.5f) * b.Genes.Hide;
            b.Eating = 1f;
            if (b.Health <= 0f && b != Mine) { b.Dead = true; b.Hurt = 1f; }
            if (prey.Health > 0f || prey == Mine) return;
            prey.Dead = true;
            Eaten++;
            b.Energy = MathF.Min(b.Room, b.Energy + prey.Genes.Mass * 1.9f * b.Genes.Meat);
            b.Prey = null;
        }

        public float Mean(Func<Genes, float> of, int line = -1)
        {
            float sum = 0f; int n = 0;
            foreach (var b in Beasts) if (b != Mine && (line < 0 ? b.Genes.Meat < 0.2f : b.Line == line)) { sum += of(b.Genes); n++; }
            return n == 0 ? 0f : sum / n;
        }

        public int Of(int line) { int n = 0; foreach (var b in Beasts) if (b.Line == line) n++; return n; }
    }
}
