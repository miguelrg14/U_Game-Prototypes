// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using System.Linq;

namespace Prototypes.GalleyRush
{
    public enum Food { Tomato, Lettuce, Bread, Meat }
    public enum Prep { Raw, Chopped, Cooked, Burnt }
    public enum Tile { Floor, Counter, Crate, Board, Stove, Plates, Window, Trash }

    /// <summary> Something a cook can carry: one ingredient, or a plate with ingredients on it </summary>
    public sealed class Item
    {
        public bool IsPlate;
        public Food Food;
        public Prep Prep;
        public float Progress, Burn;
        public readonly List<Item> On = new List<Item>();

        public static Item Plate() => new Item { IsPlate = true };
        public static Item Of(Food f, Prep p = Prep.Raw) => new Item { Food = f, Prep = p };

        /// <summary> The state an ingredient must reach before it goes on a plate </summary>
        public static Prep Ready(Food f) => f switch { Food.Tomato => Prep.Chopped, Food.Lettuce => Prep.Chopped, Food.Meat => Prep.Cooked, _ => Prep.Raw };

        public bool IsReady => !IsPlate && Prep == Ready(Food);
        public bool Choppable => !IsPlate && (Food == Food.Tomato || Food == Food.Lettuce) && Prep == Prep.Raw;
        public bool Cookable => !IsPlate && Food == Food.Meat && Prep != Prep.Chopped;
        public override string ToString() => IsPlate ? $"plate [{string.Join(", ", On)}]" : $"{Prep} {Food}".ToLower();
    }

    public sealed class Recipe
    {
        public string Name;
        public Food[] Needs;
        public int Reward;

        public static readonly Recipe Salad = new Recipe { Name = "Salad", Needs = new[] { Food.Lettuce, Food.Tomato }, Reward = 20 };
        public static readonly Recipe Burger = new Recipe { Name = "Burger", Needs = new[] { Food.Bread, Food.Meat }, Reward = 25 };
        public static readonly Recipe Deluxe = new Recipe { Name = "Deluxe", Needs = new[] { Food.Bread, Food.Meat, Food.Lettuce, Food.Tomato }, Reward = 45 };
        public static readonly Recipe[] All = { Salad, Burger, Deluxe };

        /// <summary> Could these ingredients still become this dish? Each must be ready and not one too many </summary>
        public bool Allows(IEnumerable<Item> items)
        {
            var left = Needs.ToList();
            foreach (var i in items)
                if (!i.IsReady || !left.Remove(i.Food)) return false;
            return true;
        }

        public bool Complete(IEnumerable<Item> items) => Allows(items) && items.Count() == Needs.Length;
    }

    public sealed class Order
    {
        public int Id;
        public Recipe Recipe;
        public float Left, Patience;
    }

    public sealed class Station
    {
        public int X, Y;
        public Tile Kind;
        public Food Crate;
        public Item Item;
        public bool Holds => Kind == Tile.Counter || Kind == Tile.Board || Kind == Tile.Stove;
    }

    public struct CookInput
    {
        public int Dx, Dy;
        public bool Interact, Work;
    }

    public sealed class Cook
    {
        public int Id, X, Y, FaceX, FaceY = 1, FromX, FromY;
        public float Move = 1f; // 0..1 along a step from (FromX, FromY) to (X, Y)
        public Item Held;
        public bool Working;
        public string Doing = "";
        public bool Moving => Move < 1f;
        public int FrontX => X + FaceX;
        public int FrontY => Y + FaceY;
    }

    /// <summary>
    ///     A kitchen on a grid. Cooks walk between tiles and work the station in front of them: crates hand out raw
    ///     food, boards chop while someone works them, stoves cook meat on their own and burn it if left, plates
    ///     collect ready ingredients, and the window takes a finished dish for an order before its patience runs out
    /// </summary>
    public sealed class Kitchen
    {
        public const float StepTime = 0.13f, ChopTime = 1.2f, CookTime = 4f, BurnTime = 5f, Dt = 0.05f, OrderEvery = 11f;
        public const int MaxOrders = 4;

        public static readonly string[] Layout =
        {
            // Top row first; T L B M crates, C boards, O stoves, P plates, W window, X bin, # counters
            "##T#L#B#M##",
            "#.........C",
            "O..##.##..C",
            "O.........#",
            "#..##.##..P",
            "#.........W",
            "##X#####W##",
        };

        public readonly int W, H;
        public readonly Station[,] Map;
        public readonly List<Cook> Cooks = new List<Cook>();
        public readonly List<Order> Orders = new List<Order>();
        public readonly List<string> Log = new List<string>();
        public float Time, NextOrder = 3f;
        public int Score, Served, Expired, NextId;
        readonly Random random;

        public Kitchen(int seed, int cooks = 2)
        {
            random = new Random(seed);
            H = Layout.Length;
            W = Layout[0].Length;
            Map = new Station[W, H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    char c = Layout[H - 1 - y][x];
                    var s = new Station { X = x, Y = y };
                    switch (c)
                    {
                        case '.': s.Kind = Tile.Floor; break;
                        case 'T': s.Kind = Tile.Crate; s.Crate = Food.Tomato; break;
                        case 'L': s.Kind = Tile.Crate; s.Crate = Food.Lettuce; break;
                        case 'B': s.Kind = Tile.Crate; s.Crate = Food.Bread; break;
                        case 'M': s.Kind = Tile.Crate; s.Crate = Food.Meat; break;
                        case 'C': s.Kind = Tile.Board; break;
                        case 'O': s.Kind = Tile.Stove; break;
                        case 'P': s.Kind = Tile.Plates; break;
                        case 'W': s.Kind = Tile.Window; break;
                        case 'X': s.Kind = Tile.Trash; break;
                        default: s.Kind = Tile.Counter; break;
                    }
                    Map[x, y] = s;
                }
            var starts = new[] { (2, 3), (8, 3) };
            for (int i = 0; i < cooks; i++) Cooks.Add(new Cook { Id = i, X = starts[i].Item1, Y = starts[i].Item2, FromX = starts[i].Item1, FromY = starts[i].Item2 });
            AddOrder();
        }

        public bool Inside(int x, int y) => x >= 0 && y >= 0 && x < W && y < H;
        public bool Floor(int x, int y) => Inside(x, y) && Map[x, y].Kind == Tile.Floor;
        public Station At(int x, int y) => Inside(x, y) ? Map[x, y] : null;
        public IEnumerable<Station> Stations => Map.Cast<Station>().Where(s => s.Kind != Tile.Floor);

        public bool Taken(int x, int y, Cook except = null) => Cooks.Any(c => c != except && (c.X == x && c.Y == y));

        void Say(string line)
        {
            Log.Add(line);
            if (Log.Count > 6) Log.RemoveAt(0);
        }

        public void AddOrder()
        {
            var r = Recipe.All[random.Next(Recipe.All.Length)];
            float patience = 60f + 12f * r.Needs.Length;
            Orders.Add(new Order { Id = NextId++, Recipe = r, Left = patience, Patience = patience });
        }

        // ───────────────────────────── Step ─────────────────────────────

        public void Step(IReadOnlyList<CookInput> inputs)
        {
            Time += Dt;
            for (int i = 0; i < Cooks.Count; i++) Control(Cooks[i], i < inputs.Count ? inputs[i] : default);
            foreach (var s in Stations)
            {
                if (s.Kind != Tile.Stove || s.Item == null || !s.Item.Cookable) continue;
                var it = s.Item;
                if (it.Prep == Prep.Raw)
                {
                    it.Progress += Dt / CookTime;
                    if (it.Progress >= 1f) it.Prep = Prep.Cooked;
                }
                else if (it.Prep == Prep.Cooked)
                {
                    it.Burn += Dt / BurnTime;
                    if (it.Burn >= 1f)
                    {
                        it.Prep = Prep.Burnt;
                        Say("Meat burnt on the stove!");
                    }
                }
            }
            foreach (var o in Orders.ToList())
            {
                o.Left -= Dt;
                if (o.Left > 0f) continue;
                Orders.Remove(o);
                Expired++;
                Score -= 10;
                Say($"{o.Recipe.Name} order walked out (−10)");
            }
            NextOrder -= Dt;
            if (NextOrder <= 0f || Orders.Count == 0)
            {
                NextOrder = OrderEvery;
                if (Orders.Count < MaxOrders) AddOrder();
            }
        }

        void Control(Cook c, CookInput input)
        {
            c.Working = false;
            if (c.Moving)
            {
                c.Move = Math.Min(1f, c.Move + Dt / StepTime);
                return;
            }
            if (input.Dx != 0 || input.Dy != 0)
            {
                int dx = Math.Sign(input.Dx), dy = dx != 0 ? 0 : Math.Sign(input.Dy);
                c.FaceX = dx;
                c.FaceY = dy;
                int nx = c.X + dx, ny = c.Y + dy;
                if (Floor(nx, ny) && !Taken(nx, ny, c))
                {
                    c.FromX = c.X;
                    c.FromY = c.Y;
                    c.X = nx;
                    c.Y = ny;
                    c.Move = 0f;
                    return;
                }
            }
            var s = At(c.FrontX, c.FrontY);
            if (s == null) return;
            if (input.Interact) Interact(c, s);
            if (input.Work && c.Held == null && s.Kind == Tile.Board && s.Item != null && s.Item.Choppable)
            {
                c.Working = true;
                s.Item.Progress += Dt / ChopTime;
                if (s.Item.Progress >= 1f) s.Item.Prep = Prep.Chopped;
            }
        }

        /// <summary> The one button: take, put down, plate, serve or throw away, depending on hands and station </summary>
        public void Interact(Cook c, Station s)
        {
            var held = c.Held;
            switch (s.Kind)
            {
                case Tile.Crate:
                    if (held == null) c.Held = Item.Of(s.Crate);
                    else if (!held.IsPlate && held.Food == s.Crate && held.Prep == Prep.Raw) c.Held = null; // put it back
                    return;
                case Tile.Plates:
                    if (held == null) c.Held = Item.Plate();
                    else if (held.IsPlate && held.On.Count == 0) c.Held = null;
                    return;
                case Tile.Trash:
                    if (held == null) return;
                    if (held.IsPlate) held.On.Clear();
                    else c.Held = null;
                    return;
                case Tile.Window:
                    if (held != null && held.IsPlate && Serve(held)) c.Held = null;
                    return;
                case Tile.Floor:
                    return;
            }
            // Counters, boards and stoves hold one thing
            var there = s.Item;
            if (held == null)
            {
                c.Held = there;
                s.Item = null;
            }
            else if (there == null)
            {
                if (s.Kind == Tile.Stove && !held.Cookable) return;
                if (s.Kind == Tile.Board && held.IsPlate) return;
                s.Item = held;
                c.Held = null;
            }
            else if (held.IsPlate && !there.IsPlate && CanPlate(held, there))
            {
                held.On.Add(there);
                s.Item = null;
            }
            else if (there.IsPlate && !held.IsPlate && CanPlate(there, held))
            {
                there.On.Add(held);
                c.Held = null;
            }
        }

        public static bool CanPlate(Item plate, Item add) => add.IsReady && Recipe.All.Any(r => r.Allows(plate.On.Append(add)));

        /// <summary> A finished dish goes to the oldest order it matches, with a tip for the time left </summary>
        public bool Serve(Item plate)
        {
            var o = Orders.FirstOrDefault(x => x.Recipe.Complete(plate.On));
            if (o == null) return false;
            Orders.Remove(o);
            int tip = (int)Math.Round(o.Recipe.Reward * 0.5f * o.Left / o.Patience);
            Score += o.Recipe.Reward + tip;
            Served++;
            Say($"{o.Recipe.Name} served (+{o.Recipe.Reward + tip})");
            return true;
        }

        // ───────────────────────────── Paths ─────────────────────────────

        /// <summary> Breadth-first steps over free floor; returns the first step towards any goal tile, or null. Other cooks are walls unless blocked says otherwise </summary>
        public (int dx, int dy)? FirstStep(Cook c, Func<int, int, bool> goal, out int length, Func<int, int, bool> blocked = null)
        {
            length = -1;
            if (goal(c.X, c.Y))
            {
                length = 0;
                return (0, 0);
            }
            var prev = new (int, int)?[W, H];
            var queue = new Queue<(int, int)>();
            queue.Enqueue((c.X, c.Y));
            prev[c.X, c.Y] = (c.X, c.Y);
            while (queue.Count > 0)
            {
                var (x, y) = queue.Dequeue();
                foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                {
                    int nx = x + dx, ny = y + dy;
                    if (!Floor(nx, ny) || prev[nx, ny] != null || (blocked != null ? blocked(nx, ny) : Taken(nx, ny, c))) continue;
                    prev[nx, ny] = (x, y);
                    if (goal(nx, ny))
                    {
                        // Walk back to the step out of the start
                        length = 1;
                        int bx = nx, by = ny;
                        while (prev[bx, by].Value != (c.X, c.Y))
                        {
                            (bx, by) = prev[bx, by].Value;
                            length++;
                        }
                        return (bx - c.X, by - c.Y);
                    }
                    queue.Enqueue((nx, ny));
                }
            }
            return null;
        }
    }
}
