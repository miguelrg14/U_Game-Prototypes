// Miguel Rodríguez Gallego
using System;

namespace Prototypes.FiveFirsts
{
    public enum First { Crown, Islet, Flit, Tusker, Flower }

    /// <summary>
    ///     Five things nobody has ever done, and one body at a time to do them with. Bodies are changed at the nest, with as much
    ///     matter as has been earned: by eating, and by each first
    /// </summary>
    public sealed class Game
    {
        public const float CrownHeight = 4.7f, NestX = 0f, NestY = -4f, NestR = 3f, CrownX = -25f, CrownY = 19f, FlitSpeed = 7.2f, ByNight = 0.6f, TuskerHealth = 34f;
        public const int Firsts = 5;
        public const float Begin = 4f, Grown = 3f, PerMatter = 5f;
        public static readonly string[] Names = { "Taste the crown fruit", "Set foot on the islet", "Touch the flit", "Bring down the old tusker", "Smell the night flower" };

        public readonly Island Island;
        public readonly Beast Me;
        public readonly Plant Crown;
        public readonly Beast Flit, Tusker;
        public readonly bool[] Done = new bool[Firsts];
        public readonly float[] When = new float[Firsts];
        public float FlowerX, FlowerY, Eaten, Time, SaidAge = 9f;
        public bool Blooming, FlowerSeen;
        public int Falls, Changes;
        public string Said = "";
        readonly Dice dice;
        float flitGo;

        public Game(int seed)
        {
            Island = new Island(seed);
            dice = new Dice(seed + 77);
            Island.Plants.Add(Crown = new Plant { X = CrownX, Y = CrownY, Height = CrownHeight, Food = 1f, Great = true });
            Island.Plants.RemoveAll(p => p != Crown && (p.X - CrownX) * (p.X - CrownX) + (p.Y - CrownY) * (p.Y - CrownY) < 16f || Home(p.X, p.Y) || p.Height > 0.9f && (p.X - NestX) * (p.X - NestX) + (p.Y - NestY) * (p.Y - NestY) < 100f);
            Me = Island.Add(Genes.Starter(), NestX, NestY, -1, 0);
            Island.Mine = Me;
            // These two are not from here: they are always the same
            Flit = new Beast { Genes = new Genes(0.2f, 0.2f, 0f, 0.25f, 0f, 1f, 0f, 0f, 0.5f, 0.6f, 0f, 0.14f, 0.9f, 0.1f), X = -22f, Y = -28f, Id = 7 };
            Flit.Genes.Speed = FlitSpeed;
            Tusker = new Beast { Genes = new Genes(1f, 0.9f, 1f, 0.15f, 0.9f, 0.3f, 0.3f, 1f, 0.2f, 0.2f, 0.6f, 0.75f, 0.2f, 0.8f), X = 28f, Y = -24f, Id = 8 };
            Tusker.Genes.Health = TuskerHealth; Tusker.Genes.Hide = 0.6f; Tusker.Genes.Attack = 9f; Tusker.Genes.Speed = 2.2f;
            Tusker.Health = TuskerHealth;
            Say("Eat, and spend what you gain at the nest");
        }

        public void Say(string text) { Said = text; SaidAge = 0f; }
        public int Count { get { int n = 0; foreach (bool d in Done) if (d) n++; return n; } }
        public bool Won => Count == Firsts;
        /// <summary> How much a body may cost: something to begin with, more for having eaten, and more for each first </summary>
        public float Matter => Begin + MathF.Min(Grown, Eaten / PerMatter) + Count;
        public static bool Home(float x, float y) => (x - NestX) * (x - NestX) + (y - NestY) * (y - NestY) < NestR * NestR;
        public bool AtNest => Home(Me.X, Me.Y);

        /// <summary> Changes one number of the body, as far as the matter goes </summary>
        public bool Set(Gene gene, float value)
        {
            if (!AtNest) return false;
            var g = Me.Genes;
            float old = g[gene];
            g[gene] = value;
            g.Work();
            if (g.Cost > Matter + 1e-3f && value > old)
            {
                float a = old, b = g[gene];
                for (int k = 0; k < 14; k++) { g[gene] = (a + b) / 2f; if (g.Work().Cost > Matter) b = g[gene]; else a = g[gene]; }
                g[gene] = a;
                g.Work();
            }
            Me.Health = g.Health;
            return g[gene] != old;
        }

        public bool Become(Genes g)
        {
            if (!AtNest || g.Work().Cost > Matter + 1e-3f) return false;
            Array.Copy(g.G, Me.Genes.G, Genes.Count);
            Me.Health = Me.Genes.Work().Health;
            Changes++;
            return true;
        }

        void Did(First f, string say) { if (Done[(int)f]) return; Done[(int)f] = true; When[(int)f] = Time; Say(say); }

        public void Step(float ix, float iy, bool use)
        {
            Time += Island.Dt;
            SaidAge += Island.Dt;
            Island.Step();
            float close = float.MaxValue;
            Plant food = null;
            foreach (var p in Island.Plants)
            {
                float d = (p.X - Me.X) * (p.X - Me.X) + (p.Y - Me.Y) * (p.Y - Me.Y), reach = Me.Radius + (p.Great ? 1.6f : 0.8f);
                if (d < close && d < reach * reach && p.Food > 0.02f && p.Height <= Me.Genes.Reach) { close = d; food = p; }
            }
            Beast prey = null;
            foreach (var b in Island.Beasts) if (b != Me && !b.Dead && Island.Touch(Me, b)) prey = b;
            if (!Done[(int)First.Tusker] && Island.Touch(Me, Tusker)) prey = Tusker;
            Near = prey; Food = food;
            if (use && prey != null && Me.Genes.Attack > 0.3f)
            {
                Island.Bite(Me, prey);
                if (prey.Dead) Eaten += prey.Genes.Mass * 0.8f * Me.Genes.Meat;
                if (Tusker.Dead) Did(First.Tusker, "The old tusker is down. The ground knew it first");
            }
            else if (use && food != null)
            {
                if (food.Great) { Me.Eating = 1f; Did(First.Crown, "The crown fruit tastes of everything below it"); }
                else Eaten += Island.Graze(Me, food);
            }
            Island.Move(Me, ix, iy);
            float far = MathF.Sqrt(Me.X * Me.X + Me.Y * Me.Y);
            if (far > 84f) { Me.X *= 84f / far; Me.Y *= 84f / far; }
            if (MathF.Pow(Me.X - Island.IsletX, 2f) + MathF.Pow(Me.Y - Island.IsletY, 2f) < Island.IsletR * Island.IsletR) Did(First.Islet, "Nobody had ever stood here. The sand is warm");
            StepFlit();
            StepTusker();
            StepFlower();
            if (Me.Health <= 0f) Fall("You were too soft for that. Back at the nest");
            else if (Me.Breath <= 0f) Fall("The sea spat you out. It wants a tail");
        }

        public Beast Near;
        public Plant Food;

        void Fall(string why)
        {
            Falls++;
            Me.X = NestX; Me.Y = NestY; Me.Speed = 0f; Me.Health = Me.Genes.Health; Me.Breath = Island.Breath;
            Tusker.Health = Tusker.Dead ? 0f : Tusker.Genes.Health;
            Say(why);
        }

        void StepFlit()
        {
            if (Done[(int)First.Flit]) return;
            float dx = Flit.X - Me.X, dy = Flit.Y - Me.Y, d = MathF.Sqrt(dx * dx + dy * dy) + 0.01f;
            if (d < Me.Radius + 0.75f) { Did(First.Flit, "You touched the flit. It looked surprised"); return; }
            float r = MathF.Sqrt(Flit.X * Flit.X + Flit.Y * Flit.Y) + 0.01f, x = 0f, y = 0f;
            if (d < 11f)
            {
                // Away, but around the island rather than into the sea
                x = dx / d; y = dy / d;
                float edge = Math.Max(0f, (r - 32f) / 10f), side = x * -Flit.Y + y * Flit.X > 0f ? 1f : -1f;
                x += (-Flit.Y / r * side * 1.4f - Flit.X / r) * edge; y += (Flit.X / r * side * 1.4f - Flit.Y / r) * edge;
                float l = MathF.Sqrt(x * x + y * y); x /= l; y /= l;
            }
            else if ((flitGo -= Island.Dt) < 0f) { flitGo = 1.5f + dice.Next() * 2f; Flit.Think = dice.Next() * 6.28f; if (r > 34f) Flit.Think = MathF.Atan2(-Flit.Y, -Flit.X); }
            else if (flitGo > 1.4f) { x = MathF.Cos(Flit.Think) * 0.35f; y = MathF.Sin(Flit.Think) * 0.35f; }
            Island.Move(Flit, x, y);
        }

        void StepTusker()
        {
            if (Tusker.Dead) return;
            Tusker.Hurt = MathF.Max(0f, Tusker.Hurt - Island.Dt * 2f);
            float dx = Me.X - Tusker.X, dy = Me.Y - Tusker.Y, d = MathF.Sqrt(dx * dx + dy * dy) + 0.01f;
            if (Tusker.Hurt > 0f || Tusker.Health < Tusker.Genes.Health * 0.98f && d < 9f)
            {
                // It has been angered: it comes, and it hits
                Island.Move(Tusker, dx / d, dy / d);
                if (Island.Touch(Me, Tusker)) { Me.Health -= Island.Dt * Tusker.Genes.Attack * Me.Genes.Hide * 0.6f; Me.Hurt = 1f; }
                return;
            }
            Tusker.Health = MathF.Min(Tusker.Genes.Health, Tusker.Health + Island.Dt * 2f);
            float a = Time * 0.12f, gx = 28f + 5f * MathF.Cos(a) - Tusker.X, gy = -24f + 5f * MathF.Sin(a) - Tusker.Y, l = MathF.Sqrt(gx * gx + gy * gy) + 0.01f;
            Island.Move(Tusker, gx / l * 0.4f, gy / l * 0.4f);
        }

        void StepFlower()
        {
            bool night = Island.Hour > 21f || Island.Hour < 5f;
            if (night && !Blooming && !Done[(int)First.Flower])
            {
                float a = dice.Next() * 6.28f, r = 14f + 26f * MathF.Sqrt(dice.Next());
                FlowerX = r * MathF.Cos(a); FlowerY = r * MathF.Sin(a);
                FlowerSeen = false;
                Say("Somewhere on the island, something opens");
            }
            Blooming = night && !Done[(int)First.Flower];
            if (!Blooming) return;
            float d = MathF.Sqrt(MathF.Pow(Me.X - FlowerX, 2f) + MathF.Pow(Me.Y - FlowerY, 2f));
            if (d < Me.Genes.Sight * ByNight) FlowerSeen = true;
            if (d < Me.Radius + 0.9f && FlowerSeen) Did(First.Flower, "It smells of the day it will never see");
        }
    }
}
