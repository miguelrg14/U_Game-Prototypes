// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;

namespace Prototypes.LightCargo
{
    /// <summary> One thing does something to another that touches it </summary>
    public struct Tie { public int From, To; public bool Good; }

    /// <summary> The hold: a hull of cells. Where things go decides how the ship leans and what they do to each other </summary>
    public class Hold
    {
        public const int Wide = 8, High = 4;
        public const float Lift = 75f, Own = 40f, Heavy = 5f;

        readonly int[] at = new int[Wide * High]; // piece in each cell + 1

        /// <summary> The hull narrows towards the keel </summary>
        public static bool Inside(int x, int y) => y >= 0 && y < High && x >= Margin(y) && x < Wide - Margin(y);
        static int Margin(int y) => y == 0 ? 1 : 0;
        public static int Cells { get { int n = 0; for (int y = 0; y < High; y++) n += Wide - 2 * Margin(y); return n; } }

        public float Mass, Lean, Height; // Lean: cells the weight is off the middle, forwards is positive
        public readonly List<Tie> Ties = new List<Tie>();
        public bool Remember; // keep the ties, to draw them

        public int At(int x, int y) => Inside(x, y) ? at[y * Wide + x] - 1 : -1;

        public void Lay(List<Piece> pieces)
        {
            Array.Clear(at, 0, at.Length);
            Mass = 0f;
            float sx = 0f, sy = 0f;
            for (int i = 0; i < pieces.Count; i++)
            {
                var p = pieces[i];
                if (!p.Aboard) continue;
                var shape = Kind.Shape(p.Good, p.Turn);
                float each = p.Kind.Weight / shape.Length;
                foreach (var (x, y) in shape) { at[(p.Y + y) * Wide + p.X + x] = i + 1; sx += each * (p.X + x - (Wide - 1) * 0.5f); sy += each * (p.Y + y); }
                Mass += p.Kind.Weight;
            }
            Lean = sx / (Mass + Own);
            Height = Mass > 0f ? sy / Mass : 0f;
        }

        /// <summary> Whether a piece could be there, as if it was not aboard now </summary>
        public bool Fits(List<Piece> pieces, Piece p, int turn, int x, int y)
        {
            int self = pieces.IndexOf(p) + 1;
            foreach (var (cx, cy) in Kind.Shape(p.Good, turn))
            {
                if (!Inside(x + cx, y + cy)) return false;
                int o = at[(y + cy) * Wide + x + cx];
                if (o != 0 && o != self) return false;
            }
            return true;
        }

        /// <summary> Part of the full speed it goes at: weight slows it down, and so does leaning </summary>
        public float Pace => (1f - 0.35f * Math.Min(1f, Mass / Lift)) * (1f - Math.Min(0.65f, Math.Max(0f, Math.Abs(Lean) - 0.1f) * 0.7f));
        /// <summary> A storm shakes more a ship with the weight on top </summary>
        public float Sway => 1f + Math.Max(0f, Height - 1.3f) * 0.5f;

        const int Cold = 1, Hot = 2, Loud = 4, Soft = 8, Cat = 16, Flower = 32, Pressed = 64, Light = 128;
        int[] around = new int[64], who = new int[64 * 8];

        static int Gives(Good g)
        {
            switch (g)
            {
                case Good.Ice: return Cold;
                case Good.Stove: return Hot;
                case Good.Bell: return Loud;
                case Good.Wool: return Soft;
                case Good.Cat: return Cat;
                case Good.Bees: return Flower;
                default: return 0;
            }
        }

        /// <summary> Works out what each piece loses in an hour with this much shaking. Needs <see cref="Lay"/> before </summary>
        public void Judge(List<Piece> pieces, float shake)
        {
            int n = pieces.Count;
            if (around.Length < n) { around = new int[n * 2]; who = new int[n * 16]; }
            Array.Clear(around, 0, n);
            Ties.Clear();
            for (int y = 0; y < High; y++)
                for (int x = 0; x < Wide; x++)
                {
                    int a = at[y * Wide + x] - 1;
                    if (a < 0) continue;
                    if (y == High - 1) around[a] |= Light;
                    int right = x + 1 < Wide ? at[y * Wide + x + 1] - 1 : -1, up = y + 1 < High ? at[(y + 1) * Wide + x] - 1 : -1;
                    if (right >= 0 && right != a) { Touch(pieces, a, right); Touch(pieces, right, a); }
                    if (up >= 0 && up != a)
                    {
                        Touch(pieces, a, up); Touch(pieces, up, a);
                        if (pieces[up].Kind.Weight >= Heavy) Mark(a, Pressed, up);
                    }
                }
            shake *= Sway;
            float lean = Math.Max(0f, Math.Abs(Lean) - 0.25f);
            for (int i = 0; i < n; i++)
            {
                var p = pieces[i];
                p.Loss = 0f; p.Why = null;
                if (!p.Aboard) continue;
                int w = around[i];
                switch (p.Good)
                {
                    case Good.Fish:
                        if ((w & Cold) == 0) Add(p, 0.045f, "no ice beside it"); else Tied(i, Cold, true);
                        if ((w & Cat) != 0) { Add(p, 0.15f, "the cat is eating it"); Tied(i, Cat, false); }
                        break;
                    case Good.Ice: Add(p, 0.015f, "melting"); Burn(p, i, w, 0.1f, "melting by the stove"); break;
                    case Good.Wool: Burn(p, i, w, 0.12f, "burning"); break;
                    case Good.Hay: Burn(p, i, w, 0.25f, "burning"); break;
                    case Good.Cheese: Burn(p, i, w, 0.12f, "melting"); break;
                    case Good.Glass: case Good.Eggs:
                        if ((w & Pressed) != 0) { Add(p, 0.3f, "something heavy on top"); Tied(i, Pressed, false); }
                        if ((w & Soft) != 0) Tied(i, Soft, true); else if (shake > 0f) Add(p, (p.Good == Good.Glass ? 0.3f : 0.22f) * shake, "breaking in the storm");
                        break;
                    case Good.Cat: Upset(p, i, w); break;
                    case Good.Bees: Upset(p, i, w); break;
                    case Good.Clock:
                        if (lean > 0f) Add(p, 0.25f * lean, "the ship leans");
                        if (shake > 0f) Add(p, 0.12f * shake, "shaken by the storm");
                        break;
                    case Good.Plant:
                        if ((w & Light) == 0) Add(p, 0.05f, "no light"); else if ((w & Flower) != 0) { p.Loss -= 0.02f; p.Why = "in flower"; Tied(i, Flower, true); }
                        Burn(p, i, w, 0.06f, "too hot");
                        break;
                    case Good.Cello:
                        if ((w & Pressed) != 0) { Add(p, 0.15f, "something heavy on top"); Tied(i, Pressed, false); }
                        if ((w & Cold) != 0) { Add(p, 0.06f, "too cold"); Tied(i, Cold, false); }
                        Burn(p, i, w, 0.06f, "too hot");
                        break;
                }
            }
        }

        void Touch(List<Piece> pieces, int a, int by) { int g = Gives(pieces[by].Good); if (g != 0) Mark(a, g, by); }
        void Mark(int a, int what, int by) { around[a] |= what; if (Remember) who[a * 8 + Bit(what)] = by; }
        static int Bit(int what) { int b = 0; while ((what >>= 1) != 0) b++; return b; }
        void Tied(int a, int what, bool good) { if (Remember) Ties.Add(new Tie { From = who[a * 8 + Bit(what)], To = a, Good = good }); }
        void Burn(Piece p, int i, int w, float loss, string why) { if ((w & Hot) != 0) { Add(p, loss, why); Tied(i, Hot, false); } }
        void Upset(Piece p, int i, int w)
        {
            if ((w & Loud) != 0) { Add(p, 0.12f, "the bell"); Tied(i, Loud, false); }
            if ((w & Cold) != 0) { Add(p, 0.07f, "too cold"); Tied(i, Cold, false); }
        }

        static void Add(Piece p, float loss, string why) { if (loss > p.Loss || p.Why == null) p.Why = why; p.Loss += loss; }
    }
}
