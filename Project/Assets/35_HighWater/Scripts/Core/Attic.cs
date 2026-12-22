// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;

namespace Prototypes.HighWater
{
    public enum End { None, Engine, Boat, Hills, Lost }

    public sealed class Person
    {
        public string Name;
        public Thing? Is;
        public int Hunger, Thirst, Hurt, Sick, Away;
        public float Spirit = 7f;
        public bool Here = true, Eat, Drink;
        public string Fate;
        public bool Inside => Here && Away == 0;
        public bool Weak => Hunger > 4 || Thirst > 2;
        public bool Fit => Inside && Hurt == 0 && Sick == 0 && !Weak;
    }

    /// <summary>
    ///     The days in the attic, adrift. Food and water are given out by the head, somebody may take the door and row to a roof, and one thing
    ///     happens each day. There are three ways out, and each needs other things: an engine in the sky, a boat called by radio, the hills
    /// </summary>
    public sealed class Attic
    {
        public const int HillFar = 60, Clues = 5;
        public static readonly string[] Places = { "A shop roof", "A drowned farm", "The chemist", "A barge" };

        public readonly List<Person> People = new List<Person>();
        public readonly int[] Kit = new int[Things.Many];
        public readonly List<string> Diary = new List<string>();
        public int Day = 1, Food, Water, Medicine, Hills, Heard, BoatDay = -1, Place;
        public bool Rain, Row;
        public Happening Today;
        public Choice Answer;
        public Person Healing, Going;
        public End End;
        readonly Random random;
        readonly List<Happening> lately = new List<Happening>();

        public Attic(IEnumerable<Thing> saved, int seed)
        {
            random = new Random(seed);
            People.Add(new Person { Name = "Vera" });
            foreach (var t in saved)
            {
                if (Things.Person(t)) People.Add(new Person { Name = Things.Names[(int)t], Is = t });
                else if (t == Thing.Water) Water += 4;
                else if (t == Thing.Food) Food += 3;
                else if (t == Thing.Medicine) Medicine += 3;
                Kit[(int)t]++;
            }
            Morning();
        }

        public bool Has(Thing t) => Things.Person(t) ? People.Exists(p => p.Is == t && p.Inside) : t == Thing.Medicine ? Medicine > 0 : t == Thing.Food ? Food > 0 : t == Thing.Water ? Water > 0 : Kit[(int)t] > 0;
        public int Aboard { get { int n = 0; foreach (var p in People) if (p.Here) n++; return n; } }
        public bool Can(Choice c) => !c.Needs.HasValue || Has(c.Needs.Value);
        Person Someone(Predicate<Person> of)
        {
            var who = People.FindAll(of);
            return who.Count == 0 ? null : who[random.Next(who.Count)];
        }

        void Morning()
        {
            Rain = random.NextDouble() < 0.3;
            Place = random.Next(Places.Length);
            Row = false;
            Answer = null;
            Healing = Going = null;
            foreach (var p in People) p.Eat = p.Drink = false;
            if (Day >= Happenings.Engine.From && random.NextDouble() < 0.025) { Today = Happenings.Engine; return; }
            var can = new List<Happening>();
            foreach (var h in Happenings.All) if (h.From <= Day && !lately.Contains(h) && (!h.If.HasValue || Has(h.If.Value))) can.Add(h);
            Today = can.Count == 0 || random.NextDouble() < 0.3 ? null : can[random.Next(can.Count)];
            if (Today == null) return;
            lately.Add(Today);
            if (lately.Count > 9) lately.RemoveAt(0);
        }

        /// <summary> The day ends: what was decided is done, and the night does the rest </summary>
        public void Night()
        {
            if (End != End.None) return;
            Diary.Clear();
            foreach (var p in People)
            {
                if (!p.Inside) continue;
                if (p.Eat && Food > 0) { Food--; p.Hunger = 0; }
                if (p.Drink && Water > 0) { Water--; p.Thirst = 0; }
            }
            if (Healing != null && Medicine > 0 && Healing.Inside && Healing.Hurt + Healing.Sick > 0)
            {
                Medicine--;
                Healing.Hurt = Healing.Sick = 0;
                Diary.Add($"{Healing.Name} is better.");
            }
            if (Today != null)
            {
                var c = Answer != null && Can(Answer) ? Answer : Today.Choices[Today.Choices.Length - 1];
                bool good = random.NextDouble() < c.Chance;
                Diary.Add(good ? c.GoodText : c.BadText);
                Do(good ? c.Good : c.Bad);
                if (End != End.None) return;
            }
            Leave();
            Return();
            Drift();
            if (End != End.None) return;
            foreach (var p in People) if (p.Here) Live(p);
            if (Aboard == 0) { End = End.Lost; return; }
            Day++;
            if (Day == BoatDay)
            {
                End = End.Boat;
                Diary.Add("A horn in the fog, exactly when the radio had said.");
                return;
            }
            Morning();
        }

        void Leave()
        {
            if (Going == null || !Going.Inside) return;
            Going.Away = 1 + random.Next(3);
            Diary.Add($"{Going.Name} took the door, and paddled towards {Places[Place].ToLowerInvariant()}.");
            target[Going] = Place;
        }

        readonly Dictionary<Person, int> target = new Dictionary<Person, int>();

        void Return()
        {
            foreach (var p in People)
            {
                if (!p.Here || p.Away == 0 || p == Going) continue;
                if (--p.Away > 0) continue;
                // A rope makes it safe, an axe opens what is shut, and Otto is good with doors
                double risk = (Kit[(int)Thing.Rope] > 0 ? 0.1 : 0.24) + (p.Is == Thing.Nana || p.Is == Thing.Pip ? 0.12 : 0) + (p.Weak ? 0.15 : 0);
                double roll = random.NextDouble();
                if (roll < risk * 0.22)
                {
                    p.Here = false;
                    p.Fate = "did not come back";
                    Diary.Add($"The door came back without {p.Name}.");
                    foreach (var o in People) o.Spirit -= 2f;
                    continue;
                }
                int more = (Kit[(int)Thing.Axe] > 0 ? 1 : 0) + (p.Is == Thing.Otto ? 1 : 0), food = 0, water = 0, medicine = 0;
                switch (target[p])
                {
                    case 0: food = 2 + random.Next(3) + more; water = random.Next(3); break;
                    case 1: food = 1 + random.Next(3); water = 2 + random.Next(3) + more; break;
                    case 2: medicine = 1 + random.Next(2); water = 1 + more; break;
                    default: food = random.Next(3); water = 1 + random.Next(3); break;
                }
                Food += food;
                Water += water;
                Medicine += medicine;
                string found = $"{p.Name} is back with {food} of food and {water} of water" + (medicine > 0 ? ", and medicine" : "");
                if (random.NextDouble() < (target[p] == 3 ? 0.55 : 0.18))
                {
                    var t = (Thing)((int)Thing.Radio + random.Next((int)Thing.Guitar - (int)Thing.Radio + 1));
                    if (Kit[(int)t] == 0) { Kit[(int)t]++; found += $". Also: {Things.Names[(int)t].ToLowerInvariant()}"; }
                }
                if (roll < risk) { p.Hurt = 1; found += ". Limping"; }
                Diary.Add(found + ".");
            }
        }

        void Drift()
        {
            if (Rain && Kit[(int)Thing.Tarp] > 0) { Water += 3; Diary.Add("The tarp caught three jars of rain."); }
            
            if (Kit[(int)Thing.Rod] > 0 && random.NextDouble() < 0.4) { Food++; Diary.Add("A fish."); }
            if (Kit[(int)Thing.Radio] > 0 && BoatDay < 0 && random.NextDouble() < 0.12) Hear();
            // The current goes to the hills by itself, slowly; the map says when to let it, the oars do the rest
            if (random.NextDouble() < (Kit[(int)Thing.Map] > 0 ? 0.6 : 0.33)) Hills++;
            var rower = Row && Kit[(int)Thing.Oars] > 0 ? People.Find(p => p.Fit && p != Going) : null;
            if (rower != null) { Hills++; rower.Hunger++; }
            if (Hills < HillFar) return;
            End = End.Hills;
            Diary.Add("The house stopped, and did not start again. There was grass outside the window.");
        }

        void Hear()
        {
            Heard++;
            if (Heard < Clues) { Diary.Add($"The radio: a voice, for a moment. We wrote down what we could ({Heard} of {Clues})."); return; }
            BoatDay = Day + 4;
            Diary.Add("The radio: they know where we are. A boat, in four days.");
        }

        void Live(Person p)
        {
            bool inside = p.Away == 0;
            p.Hunger++;
            p.Thirst++;
            if (!inside && p.Thirst > 3) p.Thirst = 3; // rain in a hat
            float change = -0.36f - (p.Weak ? 0.5f : 0f) - (p.Hurt + p.Sick > 0 ? 0.3f : 0f);
            if (Kit[(int)Thing.Book] > 0) change += 0.12f;
            if (Kit[(int)Thing.Guitar] > 0) change += 0.17f;
            if (People.Exists(o => o.Is == Thing.Pip && o.Inside)) change += 0.08f;
            p.Spirit = Math.Min(10f, p.Spirit + change);
            if (inside && p.Sick == 0 && random.NextDouble() < (Kit[(int)Thing.Blanket] > 0 ? 0.016 : 0.045) + (p.Weak ? 0.05 : 0)) { p.Sick = 1; Diary.Add($"{p.Name} woke up with a fever."); }
            if (p.Hurt > 0) p.Hurt = random.NextDouble() < 0.12 ? 0 : p.Hurt + 1;
            // Nana knows what to do with a fever
            if (p.Sick > 0) p.Sick = random.NextDouble() < (People.Exists(o => o.Is == Thing.Nana && o.Inside && o != p) ? 0.24 : 0.1) ? 0 : p.Sick + 1;
            string fate = p.Thirst > 4 ? "of thirst" : p.Hunger > 7 ? "of hunger" : p.Sick > 5 && random.NextDouble() < 0.12 ? "of a fever" : p.Hurt > 7 && random.NextDouble() < 0.1 ? "of a bad wound" : null;
            if (fate != null)
            {
                p.Here = false;
                p.Fate = "died " + fate;
                Diary.Add($"{p.Name} died in the night, {fate}.");
                foreach (var o in People) o.Spirit -= 2f;
            }
            else if (p.Spirit <= 0f && inside)
            {
                p.Here = false;
                p.Fate = "left";
                Diary.Add($"{p.Name} could not stand it any longer, and left on a passing roof.");
                foreach (var o in People) if (o != p) o.Spirit -= 1f;
            }
        }

        void Do(string what)
        {
            if (string.IsNullOrEmpty(what)) return;
            string[] w = what.Split(' ');
            for (int i = 0; i < w.Length; i++)
            {
                switch (w[i])
                {
                    case "hurt": var h = Someone(p => p.Inside); if (h != null && h.Hurt == 0) h.Hurt = 1; continue;
                    case "sick": var s = Someone(p => p.Inside); if (s != null && s.Sick == 0) s.Sick = 1; continue;
                    case "clue": if (BoatDay < 0) Hear(); continue;
                    case "rescue": End = End.Engine; continue;
                    case "gain":
                        var gained = (Thing)Enum.Parse(typeof(Thing), w[++i]);
                        if (gained == Thing.Medicine) Medicine++; else Kit[(int)gained]++;
                        continue;
                    case "lose": Kit[(int)Enum.Parse(typeof(Thing), w[++i])] = 0; continue;
                }
                int at = w[i].IndexOfAny(new[] { '+', '-' }), by = int.Parse(w[i].Substring(at));
                switch (w[i].Substring(0, at))
                {
                    case "food": Food = Math.Max(0, Food + by); break;
                    case "water": Water = Math.Max(0, Water + by); break;
                    case "hill": Hills = Math.Min(HillFar - 1, Hills + by); break;
                    case "spirit": foreach (var p in People) if (p.Inside) p.Spirit = Math.Min(10f, p.Spirit + by); break;
                    default: throw new FormatException(w[i]);
                }
            }
        }
    }
}
