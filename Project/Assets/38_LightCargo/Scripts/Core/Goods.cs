// Miguel Rodríguez Gallego
using System;

namespace Prototypes.LightCargo
{
    public enum Good { Fish, Ice, Wool, Glass, Stove, Eggs, Bell, Cat, Bees, Hay, Anvil, Clock, Plant, Cheese, Cello }

    /// <summary> What a kind of cargo is like: the cells it takes, what it weighs, and what everybody at the docks knows about it </summary>
    public class Kind
    {
        public string Name, About;
        public (int x, int y)[] Cells;
        public float Weight, Value;
        public bool Upright; // this way up: it cannot be turned

        public static readonly Kind[] All =
        {
            new Kind { Name = "Fish", About = "Goes off in a day unless ice touches it. A cat beside it is worse.", Cells = new[] { (0, 0), (1, 0) }, Weight = 5, Value = 1.5f },
            new Kind { Name = "Ice", About = "Keeps what touches it cold. Melts slowly, and fast beside a stove.", Cells = new[] { (0, 0) }, Weight = 4, Value = 0.7f },
            new Kind { Name = "Wool", About = "Soft: what touches it does not break in a storm. Burns beside a stove.", Cells = new[] { (0, 0), (1, 0), (0, 1) }, Weight = 2, Value = 1f },
            new Kind { Name = "Vase", About = "Breaks in storms unless wool touches it, and under anything heavy.", Cells = new[] { (0, 0), (0, 1) }, Weight = 2, Value = 2.4f, Upright = true },
            new Kind { Name = "Stove", About = "Travels lit. Burns hay and wool, melts ice and cheese.", Cells = new[] { (0, 0), (1, 0), (0, 1) }, Weight = 11, Value = 2.1f, Upright = true },
            new Kind { Name = "Eggs", About = "Break under anything heavy, and in storms unless wool touches them.", Cells = new[] { (0, 0), (1, 0) }, Weight = 2, Value = 1.9f, Upright = true },
            new Kind { Name = "Bell", About = "Heavy, and it rings all the way. Animals cannot stand it.", Cells = new[] { (0, 0), (1, 0), (0, 1), (1, 1) }, Weight = 16, Value = 2.6f, Upright = true },
            new Kind { Name = "Cat", About = "Eats the fish beside it. Hates bells and cold.", Cells = new[] { (0, 0), (1, 0), (0, 1) }, Weight = 2, Value = 2f, Upright = true },
            new Kind { Name = "Bees", About = "Make the tree beside them flower. Hate bells and cold.", Cells = new[] { (0, 0), (0, 1) }, Weight = 3, Value = 1.9f, Upright = true },
            new Kind { Name = "Hay", About = "Light and cheap. Burns beside a stove.", Cells = new[] { (0, 0), (1, 0), (2, 0) }, Weight = 2, Value = 1f },
            new Kind { Name = "Anvil", About = "Very heavy. Where it goes, the ship leans.", Cells = new[] { (0, 0), (1, 0) }, Weight = 20, Value = 2.2f, Upright = true },
            new Kind { Name = "Clock", About = "Stops if the ship leans or a storm shakes it.", Cells = new[] { (0, 0), (0, 1), (0, 2) }, Weight = 7, Value = 2.7f, Upright = true },
            new Kind { Name = "Tree", About = "Needs light: some of it in the top row. With bees beside it, it is worth more.", Cells = new[] { (1, 0), (0, 1), (1, 1), (2, 1) }, Weight = 6, Value = 2.6f, Upright = true },
            new Kind { Name = "Cheese", About = "No trouble, unless there is a stove beside it.", Cells = new[] { (0, 0) }, Weight = 3, Value = 0.8f },
            new Kind { Name = "Cello", About = "An awkward shape. Goes out of tune beside ice or a stove, and under anything heavy.", Cells = new[] { (0, 0), (1, 0), (0, 1), (1, 1), (0, 2), (0, 3) }, Weight = 5, Value = 4f },
        };

        public static readonly int Count = All.Length;

        /// <summary> Cells of each kind for each quarter turn, moved so that the lowest and the leftmost are 0 </summary>
        static readonly (int x, int y)[][] turned = Turned();

        static (int, int)[][] Turned()
        {
            var all = new (int, int)[All.Length * 4][];
            for (int g = 0; g < All.Length; g++)
            {
                var c = All[g].Cells;
                for (int t = 0; t < 4; t++)
                {
                    int lowX = int.MaxValue, lowY = int.MaxValue;
                    foreach (var (x, y) in c) { lowX = Math.Min(lowX, x); lowY = Math.Min(lowY, y); }
                    var moved = new (int, int)[c.Length];
                    for (int i = 0; i < c.Length; i++) moved[i] = (c[i].x - lowX, c[i].y - lowY);
                    all[g * 4 + t] = moved;
                    var next = new (int x, int y)[c.Length];
                    for (int i = 0; i < c.Length; i++) next[i] = (-c[i].y, c[i].x);
                    c = next;
                }
            }
            return all;
        }

        public static (int x, int y)[] Shape(Good g, int turn) => turned[(int)g * 4 + turn];
        public static Kind Of(Good g) => All[(int)g];
    }

    /// <summary> Something to carry: from where, to where, for how much and until when </summary>
    public class Piece
    {
        public Good Good;
        public int Turn, X, Y;
        public bool Aboard;
        public float State = 1f; // 1 as new; a tree in flower goes over it
        public int From, To, Pay;
        public float Due, Until; // hour it has to be there, and hour the offer goes away
        public float Loss;       // what it is losing an hour, as things are
        public string Why;
        public Kind Kind => Kind.Of(Good);
        public Piece Copy() => (Piece)MemberwiseClone();
    }
}
