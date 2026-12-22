// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;

namespace Prototypes.LateCheckout
{
    public enum Way { None, Tunnel, Door, Glider }

    public sealed class Recipe
    {
        public Item Makes;
        public Item[] From;
        public Recipe(Item makes, params Item[] from) { Makes = makes; From = from; }
    }

    /// <summary> A stay at a hotel nobody checks out of: the hours, what is allowed at each, who is looking, and what you carry </summary>
    public sealed class Stay
    {
        public const float Dt = 1f / 30f, HourLength = 12f, Pace = 4f, Radius = 0.28f, Touch = 1.45f;
        public const int Pockets = 6;

        public static readonly Recipe[] Recipes =
        {
            new Recipe(Item.Crowbar, Item.Poker, Item.Cord),
            new Recipe(Item.Key, Item.Mould, Item.Fork),
            new Recipe(Item.Glider, Item.Umbrella, Item.Sheet, Item.Cord),
        };

        public readonly Hotel Hotel;
        public readonly Employee[] Staff = Employee.Everybody();
        public readonly List<Item> Carried = new List<Item>();
        readonly List<(Item item, Fixture from)> taken = new List<(Item, Fixture)>();
        public float X, Y, Face = 90f, Vx, Vy, Walked;
        public float Hour = 7f;
        public int Day = 1, Caught;
        public bool Busy, Dressed, Missed, Present;
        public Fixture At;
        public Way Out;
        public string Said = "";
        public float SaidAge = 9f;
        public long Ticks;

        public Stay(int seed)
        {
            Hotel = new Hotel(seed);
            X = 9.5f;
            Y = 12.5f;
            foreach (var s in Staff) s.Start(Hour);
        }

        /// <summary> Where everybody has to be at an hour, and whether they really have to </summary>
        public static (Zone zone, string name, bool must) Plan(float hour) =>
            hour < 7f || hour >= 22f ? (Hotel.Yours, "Lights out", true) :
            hour < 9f ? (Zone.Dining, "Breakfast", true) :
            hour < 12f ? (Zone.None, "Free time", false) :
            hour < 13f ? (Zone.Terrace, "Exercise", true) :
            hour < 18f ? (Zone.None, "Free time", false) :
            hour < 20f ? (Zone.Dining, "Dinner", true) : (Zone.Theatre, "The show", false);

        /// <summary> May a guest be there at that hour? On the way to where they must be, the halls are fine for the first half hour </summary>
        public static bool Allowed(Zone z, float hour)
        {
            if (z == Hotel.Yours) return true;
            if (Hotel.Staff(z) || Hotel.Bedroom(z)) return false;
            var plan = Plan(hour);
            if (!plan.must) return z != Zone.Terrace || hour < 20f;
            if (z == plan.zone) return true;
            float since = hour >= 22f ? hour - 22f : hour < 7f ? 9f : hour >= 18f ? hour - 18f : hour >= 12f ? hour - 12f : hour - 7f;
            // A moment to get up from wherever they were, and then the halls; it is a longer way to bed
            if (since < 0.3f) return true;
            return since < (hour >= 22f ? 1.2f : 0.8f) && (z == Zone.UpperHall || z == Zone.LowerHall || z == Zone.MiddleHall);
        }

        public static float Later(float hour, float seconds) => (hour + seconds / HourLength) % 24f;

        /// <summary> When somebody was missed at a meal, everybody looks further until it is over </summary>
        public float Reach => Missed ? Employee.Reach * 1.35f : Employee.Reach;
        public bool Wrong => Busy || !Allowed(Hotel.At((int)X, (int)Y), Hour);
        public bool Chased => Array.Exists(Staff, s => s.Mood == Mood.Chasing);
        public bool Has(Item i) => Carried.Contains(i);

        public void Say(string what) { Said = what; SaidAge = 0f; }

        public Fixture Near()
        {
            Fixture best = null;
            float near = Touch * Touch;
            foreach (var f in Hotel.Fixtures)
            {
                float dx = f.X + 0.5f - X, dy = f.Y + 0.5f - Y, d = dx * dx + dy * dy;
                if (d >= near || !Hotel.Sees(X, Y, f.X + 0.5f, f.Y + 0.5f)) continue;
                near = d;
                best = f;
            }
            return best;
        }

        /// <summary> Why nothing can be done with it, or null if something can </summary>
        public string Lacks(Fixture f)
        {
            switch (f.Kind)
            {
                case Kind.KeyBoard: return Has(Item.Mould) || Has(Item.Key) ? "The shape is taken" : Has(Item.Soap) ? null : "The master key. Something soft would take its shape";
                case Kind.Grille: return !Has(Item.Spoon) && !Has(Item.Crowbar) ? "Loose bricks. A spoon would do, a crowbar would do better" : !Has(Item.Lamp) ? "Too dark in there without a lamp" : null;
                case Kind.FrontDoor: return !Has(Item.Key) ? "Locked, day and night" : !Dressed ? "They would know a guest at once. Staff go out in uniform" : null;
                case Kind.Railing: return Has(Item.Glider) ? null : "A long way down, and a fine wind";
                default: return null;
            }
        }

        public bool Combine(Recipe r)
        {
            var left = new List<Item>(Carried);
            foreach (var i in r.From) if (!left.Remove(i)) return false;
            foreach (var i in r.From) Carried.Remove(i);
            Carried.Add(r.Makes);
            return true;
        }

        public void Dress() { if (Has(Item.Uniform)) Dressed = !Dressed; }

        public void Step(float ix, float iy, bool use)
        {
            if (Out != Way.None) return;
            Ticks++;
            SaidAge += Dt;
            float before = Hour;
            Hour = Later(Hour, Dt);
            if (Hour < before) Day++;
            Roll(before);
            foreach (var s in Staff) Watch(s);

            At = Near();
            Busy = false;
            if (use && At != null)
            {
                string lacks = Lacks(At);
                if (lacks != null) { if (SaidAge > 1.5f || Said != lacks) Say(lacks); }
                else
                {
                    ix = iy = 0f;
                    Busy = At.Kind != Kind.Chest;
                    Use(At);
                }
            }
            Move(ix, iy);
        }

        void Roll(float before)
        {
            var plan = Plan(Hour);
            bool Passed(float h) => before < h && Hour >= h;
            // They count heads an hour in
            if (Passed(8f) || Passed(12.75f) || Passed(19f) || Passed(23f))
            {
                Present = Hotel.At((int)X, (int)Y) == plan.zone;
                Missed = !Present;
                if (Missed) Say("They have counted, and one is missing. They will look harder");
            }
            if (Passed(9f) || Passed(13f) || Passed(20f) || Passed(7f)) Missed = false;
        }

        void Use(Fixture f)
        {
            f.Work += Dt * (f.Kind == Kind.Grille && Has(Item.Crowbar) ? 3f : 1f);
            if (f.Work < f.Needs) return;
            switch (f.Kind)
            {
                case Kind.Drawer:
                    f.Work = 0f;
                    f.Known = true;
                    if (f.Inside.Count == 0) { Say("Empty"); break; }
                    if (Carried.Count >= Pockets) { Say("Your pockets are full"); break; }
                    Say(f.Inside[0].ToString());
                    Carried.Add(f.Inside[0]);
                    taken.Add((f.Inside[0], f));
                    f.Inside.RemoveAt(0);
                    break;
                case Kind.Chest:
                    // Your own: everything in, or everything out
                    f.Work = 0f;
                    if (Carried.Count > 0) { f.Inside.AddRange(Carried); Carried.Clear(); Dressed = false; Say("Under the shirts"); }
                    else { while (f.Inside.Count > 0 && Carried.Count < Pockets) { Carried.Add(f.Inside[0]); f.Inside.RemoveAt(0); } }
                    break;
                case Kind.KeyBoard:
                    f.Work = 0f;
                    Carried.Remove(Item.Soap);
                    Carried.Add(Item.Mould);
                    Say("The key's shape, in soap");
                    break;
                case Kind.Grille: Out = Way.Tunnel; break;
                case Kind.FrontDoor: Out = Way.Door; break;
                default: Out = Way.Glider; break;
            }
        }

        void Watch(Employee s)
        {
            float sight = s.Sight(Hotel, X, Y, Reach);
            // In uniform, one is only known from near
            if (Dressed && !Busy && (s.X - X) * (s.X - X) + (s.Y - Y) * (s.Y - Y) > 9f) sight = 0f;
            if (s.Mood == Mood.Chasing)
            {
                if (sight > 0f) { s.Lost = 0f; s.Target = (int)X + Hotel.Wide * (int)Y; } else s.Lost += Dt;
                float dx = X - s.X, dy = Y - s.Y;
                if (dx * dx + dy * dy < 0.75f && sight > 0f) { Catch(s); return; }
                bool there = s.Go(Hotel, s.Target, Employee.Hurry, Dt);
                if (there && s.Lost > 0.4f || s.Lost > 5f) { s.Mood = Mood.Searching; s.Lost = 0f; s.Suspicion = 0.6f; }
                return;
            }
            if (s.Mood == Mood.Searching)
            {
                s.Lost += Dt;
                s.Face += 150f * Dt * (s.Lost % 2.4f < 1.2f ? 1f : -1f);
                if (s.Lost > 3.6f) { s.Mood = Mood.Routine; s.Waited = 0f; }
            }
            else s.Step(Hotel, Hour, Dt);
            if (sight > 0f && Wrong) s.Suspicion += Dt * (0.5f + 2.2f * sight);
            else s.Suspicion = Math.Max(0f, s.Suspicion - 0.22f * Dt);
            if (s.Suspicion < 1f) return;
            s.Mood = Mood.Chasing;
            s.Lost = 0f;
            s.Target = (int)X + Hotel.Wide * (int)Y;
            Say($"The {s.Name.ToLowerInvariant()} has seen you");
        }

        void Catch(Employee by)
        {
            Caught++;
            Say($"The {by.Name.ToLowerInvariant()} walked you back to your room, and everything back to its drawer");
            // Things made come apart, and each part goes back where it was
            foreach (var (item, from) in taken) if (!Kept(item)) from.Inside.Add(item);
            taken.RemoveAll(t => !Kept(t.item));
            Carried.Clear();
            Dressed = false;
            X = 9.5f;
            Y = 12.5f;
            Vx = Vy = 0f;
            foreach (var s in Staff) { s.Mood = Mood.Routine; s.Suspicion = 0f; s.Waited = 0f; }
        }

        bool Kept(Item item)
        {
            foreach (var i in Hotel.Fixtures[0].Inside)
            {
                if (i == item || i == Item.Mould && item == Item.Soap) return true;
                foreach (var r in Recipes) if (r.Makes == i && (Array.IndexOf(r.From, item) >= 0 || item == Item.Soap && i == Item.Key)) return true;
            }
            return false;
        }

        void Move(float ix, float iy)
        {
            float size = (float)Math.Sqrt(ix * ix + iy * iy);
            if (size > 1f) { ix /= size; iy /= size; }
            float k = 1f - (float)Math.Exp(-Dt * 22f);
            Vx += (ix * Pace - Vx) * k;
            Vy += (iy * Pace - Vy) * k;
            X += Vx * Dt;
            Push(true);
            Y += Vy * Dt;
            Push(false);
            float speed = (float)Math.Sqrt(Vx * Vx + Vy * Vy);
            Walked += speed * Dt;
            if (speed > 0.5f) Face += Employee.Turn(Face, (float)(Math.Atan2(Vy, Vx) * 180 / Math.PI)) * Math.Min(1f, Dt * 14f);
        }

        void Push(bool side)
        {
            for (int y = (int)(Y - Radius); y <= (int)(Y + Radius); y++)
                for (int x = (int)(X - Radius); x <= (int)(X + Radius); x++)
                {
                    if (Hotel.Walk(x, y)) continue;
                    float nx = Math.Max(x, Math.Min(X, x + 1)), ny = Math.Max(y, Math.Min(Y, y + 1)), dx = X - nx, dy = Y - ny, d = dx * dx + dy * dy;
                    if (d >= Radius * Radius) continue;
                    float far = (float)Math.Sqrt(d);
                    if (far > 1e-4f) { X = nx + dx / far * Radius; Y = ny + dy / far * Radius; }
                    else if (side) X = X > x + 0.5f ? x + 1 + Radius : x - Radius;
                    else Y = Y > y + 0.5f ? y + 1 + Radius : y - Radius;
                }
        }
    }
}
