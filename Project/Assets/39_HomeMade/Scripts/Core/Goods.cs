// Miguel Rodríguez Gallego
using System.Collections.Generic;

namespace Prototypes.HomeMade
{
    public enum Need { Food, Rest, Fun, Clean, Toilet }
    public enum Use { Nothing, Front, Beside, Around }
    public enum Good { Bed, WideBed, Sofa, Armchair, Chair, Table, Fridge, Stove, Counter, Sink, Toilet, Shower, Bath, Tv, Books, Piano, Desk, Lamp, Plant, Rug, Wardrobe, Picture, Fireplace, FishTank, Nightstand }

    /// <summary> What a thing is, what it costs and what it gives to whoever uses it. The people only ever see this </summary>
    public sealed class Kind
    {
        public string Name, Group; public int Wide = 1, Deep = 1, Price, Seats = 1, Minutes; public float Beauty, Light; public Use Use; public bool Flat, OnWall, Seat; public float[] Gives = new float[5];

        static Kind K(string group, string name, int price, int wide = 1, int deep = 1, float beauty = 0f) => new Kind { Group = group, Name = name, Price = price, Wide = wide, Deep = deep, Beauty = beauty };
        Kind For(Need n, float gives, int minutes, Use use, int seats = 1) { Gives[(int)n] = gives; Minutes = minutes; Use = use; Seats = seats; return this; }
        Kind Sit(int seats = 1) { Seat = true; Seats = seats; Use = Use.Around; return this; }
        Kind Lit(float light) { Light = light; return this; }

        public static readonly Kind[] All =
        {
            K("Rest", "Bed", 400, 1, 2).For(Need.Rest, 0.95f, 420, Use.Beside), K("Rest", "Wide bed", 900, 2, 2, 1f).For(Need.Rest, 1.05f, 420, Use.Beside, 2),
            K("Rest", "Sofa", 500, 2, 1, 1f).Sit(2), K("Rest", "Armchair", 250, 1, 1, 1f).Sit(), K("Rest", "Chair", 60).Sit(),
            K("Kitchen", "Table", 180, 2, 1), K("Kitchen", "Fridge", 600).For(Need.Food, 0f, 4, Use.Front), K("Kitchen", "Stove", 450).For(Need.Food, 0f, 14, Use.Front), K("Kitchen", "Counter", 120, 1, 1, 0.3f),
            K("Bath", "Washbasin", 180).For(Need.Clean, 0.22f, 6, Use.Front), K("Bath", "Toilet", 300).For(Need.Toilet, 1f, 7, Use.Front), K("Bath", "Shower", 550).For(Need.Clean, 0.9f, 16, Use.Front), K("Bath", "Bathtub", 800, 2, 1, 1f).For(Need.Clean, 1f, 28, Use.Front),
            K("Fun", "Television", 700, 2, 1).For(Need.Fun, 0.55f, 60, Use.Front, 3), K("Fun", "Bookcase", 250, 1, 1, 1f).For(Need.Fun, 0.35f, 45, Use.Front, 2), K("Fun", "Piano", 1500, 2, 1, 3f).For(Need.Fun, 0.6f, 50, Use.Front), K("Fun", "Desk", 900, 2, 1).For(Need.Fun, 0.6f, 60, Use.Front),
            K("Decor", "Lamp", 80, 1, 1, 0.3f).Lit(1f), K("Decor", "Plant", 60, 1, 1, 1.2f), K("Decor", "Rug", 120, 2, 2, 1.5f), K("Decor", "Wardrobe", 350, 1, 1, 0.6f), K("Decor", "Picture", 150, 1, 1, 1.8f), K("Decor", "Fireplace", 1200, 2, 1, 3f).Lit(1.2f), K("Decor", "Fish tank", 400, 1, 1, 2f), K("Decor", "Night table", 90, 1, 1, 0.3f).Lit(0.7f),
        };

        static Kind() { Of(Good.Rug).Flat = true; Of(Good.Picture).Flat = true; Of(Good.Picture).OnWall = true; }
        public static Kind Of(Good g) => All[(int)g];
    }

    /// <summary> One thing in its place. Its front looks to -y when it is not turned, and each turn is a quarter to the left </summary>
    public sealed class Item
    {
        public Good Good; public int X, Y, Turn, Id, Color;
        public Kind Kind => Kind.Of(Good);
        public int Across => Turn % 2 == 0 ? Kind.Wide : Kind.Deep; public int Up => Turn % 2 == 0 ? Kind.Deep : Kind.Wide;
        public float Cx => X + Across * 0.5f; public float Cy => Y + Up * 0.5f;
        public (int x, int y) Front => Turn switch { 0 => (0, -1), 1 => (1, 0), 2 => (0, 1), _ => (-1, 0) };
        public bool Covers(int x, int y) => x >= X && y >= Y && x < X + Across && y < Y + Up;
        public Item Copy() => new Item { Good = Good, X = X, Y = Y, Turn = Turn, Id = Id, Color = Color };
    }
}
