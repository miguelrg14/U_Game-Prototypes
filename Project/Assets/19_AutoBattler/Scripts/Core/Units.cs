// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;

namespace Prototypes.AutoBattler
{
    public enum Trait { Guard, Blaze, Swift, Arcane }
    public enum Ability { Shield, Fireball, Flurry, Heal, Stun, Quake }

    /// <summary> One kind of unit: its cost, its two traits and its numbers at one star </summary>
    public sealed class UnitDef
    {
        public int Id, Cost;
        public string Name;
        public Trait A, B;
        public float Hp, Damage, Interval, Armor;
        public int Range, Mana;
        public Ability Ability;
    }

    /// <summary> The roster: twelve units of my own, three costs, four traits </summary>
    public static class Roster
    {
        public static readonly UnitDef[] All =
        {
            // Name, cost, traits, hp, damage, seconds per hit, armour, range, mana, ability
            Def("Pebble", 1, Trait.Guard, Trait.Swift, 620, 45, 1.0f, 25, 1, 60, Ability.Shield),
            Def("Cinder", 1, Trait.Blaze, Trait.Arcane, 420, 50, 1.1f, 10, 3, 70, Ability.Fireball),
            Def("Dart", 1, Trait.Swift, Trait.Blaze, 450, 40, 0.7f, 10, 2, 80, Ability.Flurry),
            Def("Moss", 1, Trait.Guard, Trait.Arcane, 560, 35, 1.1f, 20, 2, 60, Ability.Heal),
            Def("Bastion", 2, Trait.Guard, Trait.Blaze, 900, 55, 1.0f, 35, 1, 80, Ability.Quake),
            Def("Wisp", 2, Trait.Arcane, Trait.Swift, 520, 60, 0.9f, 10, 3, 60, Ability.Stun),
            Def("Flint", 2, Trait.Blaze, Trait.Swift, 650, 70, 0.85f, 20, 1, 70, Ability.Flurry),
            Def("Lantern", 2, Trait.Arcane, Trait.Guard, 600, 55, 1.0f, 20, 3, 70, Ability.Heal),
            Def("Colossus", 3, Trait.Guard, Trait.Arcane, 1300, 80, 1.1f, 45, 1, 100, Ability.Quake),
            Def("Pyre", 3, Trait.Blaze, Trait.Arcane, 750, 95, 1.0f, 15, 3, 80, Ability.Fireball),
            Def("Gale", 3, Trait.Swift, Trait.Guard, 850, 85, 0.6f, 25, 1, 90, Ability.Flurry),
            Def("Oracle", 3, Trait.Arcane, Trait.Swift, 700, 75, 0.9f, 15, 3, 80, Ability.Stun),
        };

        static int next;

        static UnitDef Def(string name, int cost, Trait a, Trait b, float hp, float damage, float interval, float armor, int range, int mana, Ability ability) =>
            new UnitDef { Id = next++, Name = name, Cost = cost, A = a, B = b, Hp = hp, Damage = damage, Interval = interval, Armor = armor, Range = range, Mana = mana, Ability = ability };

        /// <summary> Copies of each unit in the shared pool, by cost: cheap ones are common </summary>
        public static int PoolSize(int cost) => cost switch { 1 => 18, 2 => 13, _ => 10 };

        /// <summary> Chance in percent of each cost showing in a shop slot, by player level </summary>
        public static int[] Odds(int level) => level switch
        {
            <= 2 => new[] { 100, 0, 0 },
            3 => new[] { 75, 25, 0 },
            4 => new[] { 55, 35, 10 },
            5 => new[] { 40, 40, 20 },
            6 => new[] { 30, 40, 30 },
            _ => new[] { 20, 40, 40 },
        };

        /// <summary> Fielding 2 or 4 different units of a trait turns on its bonus </summary>
        public static int TraitLevel(int count) => count >= 4 ? 2 : count >= 2 ? 1 : 0;

        public static string TraitBonus(Trait t, int level)
        {
            if (level == 0) return "–";
            return t switch
            {
                Trait.Guard => $"+{(level == 1 ? 25 : 60)} armour for everyone",
                Trait.Blaze => $"hits burn for {(level == 1 ? 3 : 6)}% of the target's health",
                Trait.Swift => $"{(level == 1 ? 20 : 45)}% faster attacks",
                _ => $"start with {(level == 1 ? 30 : 60)} mana",
            };
        }
    }

    /// <summary> A unit a player owns: which kind, how many stars </summary>
    public sealed class Piece
    {
        public UnitDef Def;
        public int Stars = 1;
        public float Multiplier => Stars == 1 ? 1f : Stars == 2 ? 1.8f : 3.2f;
        public int Value => Def.Cost * (Stars == 1 ? 1 : Stars == 2 ? 3 : 9);
    }

    /// <summary> Hexagonal board in offset rows: odd rows are shifted half a cell right </summary>
    public static class Hex
    {
        public const int Cols = 7, Rows = 8;

        public static (int q, int r) ToAxial(int col, int row) => (col - (row - (row & 1)) / 2, row);

        public static int Distance(int c1, int r1, int c2, int r2)
        {
            var (q1, a) = ToAxial(c1, r1);
            var (q2, b) = ToAxial(c2, r2);
            int dq = q1 - q2, dr = a - b;
            return (Math.Abs(dq) + Math.Abs(dq + dr) + Math.Abs(dr)) / 2;
        }

        static readonly (int dc, int dr)[] Even = { (1, 0), (-1, 0), (0, -1), (-1, -1), (0, 1), (-1, 1) };
        static readonly (int dc, int dr)[] Odd = { (1, 0), (-1, 0), (1, -1), (0, -1), (1, 1), (0, 1) };

        public static IEnumerable<(int c, int r)> Neighbours(int c, int r)
        {
            foreach (var (dc, dr) in (r & 1) == 0 ? Even : Odd)
            {
                int nc = c + dc, nr = r + dr;
                if (nc >= 0 && nc < Cols && nr >= 0 && nr < Rows) yield return (nc, nr);
            }
        }
    }
}
