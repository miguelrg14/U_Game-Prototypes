// Miguel Rodríguez Gallego
using System.Collections.Generic;

namespace Prototypes.BorrowedTime
{
    public enum Twist { None, Counter, Finisher, FromGuard, Late }

    /// <summary>
    ///     A card is only numbers. What it says is written from them, so the text cannot be wrong, and so are the rules, the
    ///     picture and the machine that plays
    /// </summary>
    public sealed class Card
    {
        public string Name;
        /// <summary> In ticks: this is all it costs, and the others move meanwhile </summary>
        public int Cost;
        public int Damage, Hits = 1, Guard, Draw, Delay, Rust, Burn, Might, Heal;
        public bool All, Spent, Basic, Junk;
        public Twist Twist;
        public int Id;
        /// <summary> The better one a workshop turns it into, or null if it is that one already </summary>
        public Card Better;

        public bool Attack => Damage > 0 || Twist == Twist.FromGuard;
        public bool Aimed => !All && (Attack || Delay > 0 || Rust > 0 || Burn > 0);

        public string Text
        {
            get
            {
                var s = new List<string>();
                string who = All ? " to all" : "";
                if (Twist == Twist.FromGuard) s.Add("Hit for your guard" + who);
                else if (Damage > 0) s.Add(Hits > 1 ? $"Hit {Damage}, {Hits} times{who}" : $"Hit {Damage}{who}");
                if (Twist == Twist.Counter) s.Add("Double if it acts within 2");
                if (Twist == Twist.Finisher) s.Add("+3 per card played this hand");
                if (Twist == Twist.Late) s.Add("+1 per tick since winding");
                if (Guard > 0) s.Add($"Guard {Guard}");
                if (Delay > 0) s.Add(All ? $"Delay all {Delay}" : $"Delay {Delay}");
                if (Rust > 0) s.Add($"Rust {Rust}{who}");
                if (Burn > 0) s.Add($"Burn {Burn}{who}");
                if (Might > 0) s.Add($"Might {Might}");
                if (Heal > 0) s.Add($"Heal {Heal}");
                if (Draw > 0) s.Add($"Draw {Draw}");
                if (Spent) s.Add("Once a fight");
                return string.Join("\n", s);
            }
        }

        // ───────────────────────────── All of them ─────────────────────────────

        public static readonly List<Card> All_ = new List<Card>();
        /// <summary> Those that can be won </summary>
        public static readonly List<Card> Pool = new List<Card>();
        public static readonly Card Strike, Ward, Tap, Grit;

        static Card Add(Card c, Card better = null)
        {
            c.Id = All_.Count;
            All_.Add(c);
            if (better != null)
            {
                better.Name = c.Name + "+";
                better.Id = All_.Count;
                better.Basic = c.Basic;
                All_.Add(better);
                c.Better = better;
                if (!c.Basic) Pool.Add(c);
            }
            return c;
        }

        static Card()
        {
            Strike = Add(new Card { Name = "Hammer", Cost = 2, Damage = 7, Basic = true }, new Card { Cost = 2, Damage = 10 });
            Ward = Add(new Card { Name = "Brace", Cost = 2, Guard = 7, Basic = true }, new Card { Cost = 2, Guard = 10 });
            Tap = Add(new Card { Name = "Tap", Cost = 1, Damage = 2, Delay = 2, Basic = true }, new Card { Cost = 1, Damage = 4, Delay = 3 });
            Grit = Add(new Card { Name = "Grit", Cost = 1, Spent = true, Junk = true });

            Add(new Card { Name = "Quick File", Cost = 0, Damage = 4 }, new Card { Cost = 0, Damage = 6 });
            Add(new Card { Name = "Double Tap", Cost = 2, Damage = 5, Hits = 2 }, new Card { Cost = 2, Damage = 6, Hits = 2 });
            Add(new Card { Name = "Sledge", Cost = 4, Damage = 18 }, new Card { Cost = 4, Damage = 24 });
            Add(new Card { Name = "Sweep", Cost = 2, Damage = 8, All = true }, new Card { Cost = 2, Damage = 11, All = true });
            Add(new Card { Name = "Riposte", Cost = 1, Damage = 5, Twist = Twist.Counter }, new Card { Cost = 1, Damage = 7, Twist = Twist.Counter });
            Add(new Card { Name = "Chain Drive", Cost = 2, Damage = 3, Twist = Twist.Finisher }, new Card { Cost = 1, Damage = 3, Twist = Twist.Finisher });
            Add(new Card { Name = "Overtime", Cost = 1, Damage = 4, Twist = Twist.Late }, new Card { Cost = 1, Damage = 8, Twist = Twist.Late });
            Add(new Card { Name = "Shield Bash", Cost = 2, Guard = 4, Twist = Twist.FromGuard }, new Card { Cost = 1, Guard = 4, Twist = Twist.FromGuard });
            Add(new Card { Name = "Acid", Cost = 1, Rust = 3 }, new Card { Cost = 1, Rust = 5 });
            Add(new Card { Name = "Corrode", Cost = 2, Damage = 6, Rust = 2 }, new Card { Cost = 2, Damage = 8, Rust = 3 });
            Add(new Card { Name = "Ember", Cost = 1, Burn = 4 }, new Card { Cost = 1, Burn = 6 });
            Add(new Card { Name = "Furnace", Cost = 3, Burn = 4, All = true }, new Card { Cost = 3, Burn = 6, All = true });
            Add(new Card { Name = "Iron Plate", Cost = 2, Guard = 11 }, new Card { Cost = 2, Guard = 15 });
            Add(new Card { Name = "Flinch", Cost = 0, Guard = 4 }, new Card { Cost = 0, Guard = 6 });
            Add(new Card { Name = "Buckler", Cost = 2, Damage = 6, Guard = 5 }, new Card { Cost = 2, Damage = 8, Guard = 7 });
            Add(new Card { Name = "Spanner", Cost = 1, Delay = 4 }, new Card { Cost = 1, Delay = 6 });
            Add(new Card { Name = "Stop the Clock", Cost = 1, Delay = 4, All = true, Spent = true }, new Card { Cost = 0, Delay = 6, All = true, Spent = true });
            Add(new Card { Name = "Blueprint", Cost = 1, Draw = 3 }, new Card { Cost = 0, Draw = 3 });
            Add(new Card { Name = "Tinker", Cost = 1, Guard = 4, Draw = 1 }, new Card { Cost = 1, Guard = 7, Draw = 1 });
            Add(new Card { Name = "Mainspring", Cost = 2, Might = 2, Spent = true }, new Card { Cost = 2, Might = 3, Spent = true });
            Add(new Card { Name = "Patch Up", Cost = 2, Heal = 6, Spent = true }, new Card { Cost = 1, Heal = 8, Spent = true });
        }

        public static List<Card> Starter()
        {
            var d = new List<Card>();
            for (int k = 0; k < 4; k++) d.Add(Strike);
            for (int k = 0; k < 4; k++) d.Add(Ward);
            d.Add(Tap);
            d.Add(Tap);
            return d;
        }
    }
}
