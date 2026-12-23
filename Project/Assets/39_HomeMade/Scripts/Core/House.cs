// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Prototypes.HomeMade
{
    public enum Edge : byte { None, Wall, Door, Window }

    public sealed class Room { public int Id, Area; public float Beauty, Light, Windows; public string Name = "Room"; public bool Bath; }

    /// <summary> The plot: squares of a metre, walls on the lines between them, and what has been bought </summary>
    public sealed class House
    {
        public const int Wide = 18, Deep = 14;
        public const int WallPrice = 40, DoorPrice = 140, WindowPrice = 110, FloorPrice = 12, PaintPrice = 6;

        public readonly Edge[,] Flat = new Edge[Wide, Deep + 1], Upright = new Edge[Wide + 1, Deep]; // below each square, and at its left
        public readonly byte[,] Floor = new byte[Wide, Deep], FlatLow = new byte[Wide, Deep + 1], FlatHigh = new byte[Wide, Deep + 1], UprightLow = new byte[Wide + 1, Deep], UprightHigh = new byte[Wide + 1, Deep];
        public readonly List<Item> Items = new List<Item>(); public int NextId = 1;

        public readonly int[,] RoomAt = new int[Wide, Deep]; // 0 is outside
        public readonly List<Room> Rooms = new List<Room>(); readonly bool[,] solid = new bool[Wide, Deep];

        public static bool Inside(int x, int y) => x >= 0 && y >= 0 && x < Wide && y < Deep;
        public bool Solid(int x, int y) => solid[x, y];

        /// <summary> What there is between a square and the one beside it </summary>
        public Edge Between(int x, int y, int dx, int dy) => dx == 1 ? Upright[x + 1, y] : dx == -1 ? Upright[x, y] : dy == 1 ? Flat[x, y + 1] : Flat[x, y];
        public bool Pass(int x, int y, int dx, int dy) { int a = x + dx, b = y + dy; if (!Inside(a, b)) return false; var e = Between(x, y, dx, dy); return e == Edge.None || e == Edge.Door; }

        static readonly (int x, int y)[] Ways = { (1, 0), (-1, 0), (0, 1), (0, -1) };

        // ───────────────────────────── Rooms ─────────────────────────────

        /// <summary> Floods from the border: what it does not reach is inside, and each closed part is a room </summary>
        public void Survey()
        {
            Array.Clear(solid, 0, solid.Length); foreach (var i in Items) if (!i.Kind.Flat) for (int x = i.X; x < i.X + i.Across; x++) for (int y = i.Y; y < i.Y + i.Up; y++) solid[x, y] = true;
            for (int x = 0; x < Wide; x++) for (int y = 0; y < Deep; y++) RoomAt[x, y] = -1;
            Rooms.Clear(); Rooms.Add(new Room { Name = "Outside" }); var open = new Stack<(int x, int y)>();
            void Flood(int id) { while (open.Count > 0) { var (x, y) = open.Pop(); foreach (var (dx, dy) in Ways) { int a = x + dx, b = y + dy; if (Inside(a, b) && RoomAt[a, b] < 0 && Between(x, y, dx, dy) == Edge.None) { RoomAt[a, b] = id; Rooms[id].Area++; open.Push((a, b)); } } } }
            void Enter(int x, int y, int id) { if (RoomAt[x, y] >= 0) return; RoomAt[x, y] = id; Rooms[id].Area++; open.Push((x, y)); }
            for (int x = 0; x < Wide; x++) { if (Flat[x, 0] == Edge.None) Enter(x, 0, 0); if (Flat[x, Deep] == Edge.None) Enter(x, Deep - 1, 0); }
            for (int y = 0; y < Deep; y++) { if (Upright[0, y] == Edge.None) Enter(0, y, 0); if (Upright[Wide, y] == Edge.None) Enter(Wide - 1, y, 0); }
            Flood(0);
            for (int y = 0; y < Deep; y++) for (int x = 0; x < Wide; x++) if (RoomAt[x, y] < 0) { Rooms.Add(new Room { Id = Rooms.Count }); Enter(x, y, Rooms.Count - 1); Flood(Rooms.Count - 1); }
            for (int x = 0; x < Wide; x++) for (int y = 0; y <= Deep; y++) if (Flat[x, y] == Edge.Window) { if (y > 0) Rooms[RoomAt[x, y - 1]].Windows++; if (y < Deep) Rooms[RoomAt[x, y]].Windows++; }
            for (int x = 0; x <= Wide; x++) for (int y = 0; y < Deep; y++) if (Upright[x, y] == Edge.Window) { if (x > 0) Rooms[RoomAt[x - 1, y]].Windows++; if (x < Wide) Rooms[RoomAt[x, y]].Windows++; }
            var has = new bool[Rooms.Count, Kind.All.Length];
            foreach (var i in Items) { var r = Rooms[RoomAt[i.X, i.Y]]; r.Beauty += i.Kind.Beauty; r.Light += i.Kind.Light; has[r.Id, (int)i.Good] = true; }
            foreach (var r in Rooms)
            {
                if (r.Id == 0) continue; bool Has(Good g) => has[r.Id, (int)g]; r.Bath = Has(Good.Toilet) || Has(Good.Shower) || Has(Good.Bath);
                r.Name = Has(Good.Bed) || Has(Good.WideBed) ? "Bedroom" : r.Bath ? "Bathroom" : Has(Good.Fridge) || Has(Good.Stove) ? Has(Good.Sofa) || Has(Good.Tv) ? "Kitchen and living room" : "Kitchen" : Has(Good.Sofa) || Has(Good.Tv) || Has(Good.Piano) ? "Living room" : Has(Good.Desk) || Has(Good.Books) ? "Study" : r.Area < 6 ? "Hall" : "Empty room";
            }
        }

        /// <summary> How nice it is to be there, from 0 to 1 </summary>
        public float Niceness(int room, bool night)
        {
            var r = Rooms[room]; if (room == 0) return 0.45f; float beauty = 1f - (float)Math.Exp(-r.Beauty / (2f + r.Area * 0.16f)), light = night ? Math.Min(1f, r.Light * 9f / Math.Max(6, r.Area)) : Math.Min(1f, r.Windows * 7f / Math.Max(6, r.Area)), space = Math.Min(1f, r.Area / 9f);
            return 0.45f * beauty + 0.35f * light + 0.2f * space;
        }

        // ───────────────────────────── Placing ─────────────────────────────

        public bool Fits(Good good, int x, int y, int turn, Item but = null)
        {
            var i = new Item { Good = good, X = x, Y = y, Turn = turn }; int w = i.Across, d = i.Up; if (x < 0 || y < 0 || x + w > Wide || y + d > Deep) return false;
            for (int a = x; a < x + w; a++) for (int b = y; b < y + d; b++)
            {
                if (a + 1 < x + w && Between(a, b, 1, 0) != Edge.None || b + 1 < y + d && Between(a, b, 0, 1) != Edge.None) return false;
                // Never in the way of a door
                if (!i.Kind.Flat) foreach (var (dx, dy) in Ways) if (Between(a, b, dx, dy) == Edge.Door) return false;
            }
            foreach (var o in Items) if (o != but && o.Kind.Flat == i.Kind.Flat && o.Kind.OnWall == i.Kind.OnWall && x < o.X + o.Across && o.X < x + w && y < o.Y + o.Up && o.Y < y + d && (!i.Kind.OnWall || o.Turn == turn)) return false;
            if (i.Kind.OnWall) { var (fx, fy) = i.Front; if (Between(x, y, -fx, -fy) != Edge.Wall) return false; }
            return true;
        }

        public Item Put(Good good, int x, int y, int turn, int color = 0) { if (!Fits(good, x, y, turn)) return null; var i = new Item { Good = good, X = x, Y = y, Turn = turn, Color = color, Id = NextId++ }; Items.Add(i); return i; }

        /// <summary> Squares from where a thing is used: free, and with no wall between </summary>
        public void Spots(Item i, List<(int x, int y)> found)
        {
            found.Clear(); var (fx, fy) = i.Front; var use = i.Kind.Use; if (use == Use.Nothing) return;
            for (int x = i.X; x < i.X + i.Across; x++) for (int y = i.Y; y < i.Y + i.Up; y++) foreach (var (dx, dy) in Ways)
            {
                int a = x + dx, b = y + dy; if (i.Covers(a, b) || !Inside(a, b) || solid[a, b] || Between(x, y, dx, dy) != Edge.None) continue;
                bool front = dx == fx && dy == fy, back = dx == -fx && dy == -fy; if (use == Use.Front ? !front : use == Use.Beside && (front || back)) continue;
                if (!found.Contains((a, b))) found.Add((a, b));
            }
        }

        // ───────────────────────────── Building ─────────────────────────────

        public void Raise(int x, int y, bool flat, Edge what) { if (flat) Flat[x, y] = what; else Upright[x, y] = what; }
        public Edge At(int x, int y, bool flat) => flat ? Flat[x, y] : Upright[x, y];

        /// <summary> Walls round a rectangle and a floor in it. Doors and windows that were there stay </summary>
        public void MakeRoom(int x0, int y0, int x1, int y1, byte floor, byte paint)
        {
            for (int x = x0; x <= x1; x++) { if (Flat[x, y0] == Edge.None) Flat[x, y0] = Edge.Wall; if (Flat[x, y1 + 1] == Edge.None) Flat[x, y1 + 1] = Edge.Wall; FlatHigh[x, y0] = paint; FlatLow[x, y1 + 1] = paint; }
            for (int y = y0; y <= y1; y++) { if (Upright[x0, y] == Edge.None) Upright[x0, y] = Edge.Wall; if (Upright[x1 + 1, y] == Edge.None) Upright[x1 + 1, y] = Edge.Wall; UprightHigh[x0, y] = paint; UprightLow[x1 + 1, y] = paint; }
            for (int x = x0; x <= x1; x++) for (int y = y0; y <= y1; y++) Floor[x, y] = floor;
        }

        /// <summary> Can a door or a window go here? Things on or before the wall count </summary>
        public bool CanOpen(int x, int y, bool flat, Edge what)
        {
            if (At(x, y, flat) == Edge.None) return false; if (what == Edge.Wall) return true;
            int ax = flat ? x : x - 1, ay = flat ? y - 1 : y;
            foreach (var i in Items) foreach (var (cx, cy) in new[] { (ax, ay), (x, y) }) if (i.Covers(cx, cy)) { if (what == Edge.Door && !i.Kind.Flat) return false; if (i.Kind.OnWall) { var (fx, fy) = i.Front; if (Inside(cx, cy) && (flat ? fy != 0 && (cy == y) == (fy > 0) : fx != 0 && (cx == x) == (fx > 0))) return false; } }
            return true;
        }

        /// <summary> Pictures fall when their wall goes </summary>
        public void Tidy() { for (int k = Items.Count - 1; k >= 0; k--) { var i = Items[k]; if (!Fits(i.Good, i.X, i.Y, i.Turn, i)) Items.RemoveAt(k); } }

        public int Worth()
        {
            int sum = 0; void Count(Edge e) => sum += e == Edge.Wall ? WallPrice : e == Edge.Door ? DoorPrice : e == Edge.Window ? WindowPrice : 0;
            foreach (var e in Flat) Count(e); foreach (var e in Upright) Count(e); foreach (byte f in Floor) if (f > 0) sum += FloorPrice; foreach (var i in Items) sum += i.Kind.Price; return sum;
        }

        // ───────────────────────────── As text ─────────────────────────────

        public string Write()
        {
            var s = new StringBuilder(); void Grid<T>(string name, T[,] g) { s.Append(name); for (int y = 0; y < g.GetLength(1); y++) { s.Append(' '); for (int x = 0; x < g.GetLength(0); x++) s.Append((char)('0' + Convert.ToInt32(g[x, y]))); } s.Append('\n'); }
            Grid("flat", Flat); Grid("upright", Upright); Grid("floor", Floor); Grid("a", FlatLow); Grid("b", FlatHigh); Grid("c", UprightLow); Grid("d", UprightHigh);
            foreach (var i in Items) s.Append(string.Join(" ", "item", i.Good, i.X, i.Y, i.Turn, i.Color, i.Id)).Append('\n'); return s.ToString();
        }

        public static House Read(string text)
        {
            if (string.IsNullOrEmpty(text) || text.Length > 60000) return null; var h = new House(); int grids = 0;
            foreach (var row in text.Split('\n'))
            {
                var w = row.Trim().Split(' '); if (w[0].Length == 0) continue;
                bool Grid(int wide, int deep, int top, Action<int, int, byte> set) { if (w.Length != deep + 1) return false; for (int y = 0; y < deep; y++) { if (w[y + 1].Length != wide) return false; for (int x = 0; x < wide; x++) { int v = w[y + 1][x] - '0'; if (v < 0 || v > top) return false; set(x, y, (byte)v); } } grids++; return true; }
                bool ok = w[0] switch
                {
                    "flat" => Grid(Wide, Deep + 1, 3, (x, y, v) => h.Flat[x, y] = (Edge)v), "upright" => Grid(Wide + 1, Deep, 3, (x, y, v) => h.Upright[x, y] = (Edge)v), "floor" => Grid(Wide, Deep, 9, (x, y, v) => h.Floor[x, y] = v),
                    "a" => Grid(Wide, Deep + 1, 9, (x, y, v) => h.FlatLow[x, y] = v), "b" => Grid(Wide, Deep + 1, 9, (x, y, v) => h.FlatHigh[x, y] = v), "c" => Grid(Wide + 1, Deep, 9, (x, y, v) => h.UprightLow[x, y] = v), "d" => Grid(Wide + 1, Deep, 9, (x, y, v) => h.UprightHigh[x, y] = v),
                    "item" => ReadItem(h, w), _ => false
                };
                if (!ok) return null;
            }
            if (grids != 7) return null; h.Survey(); return h;
        }

        static bool ReadItem(House h, string[] w)
        {
            if (w.Length != 7 || !Enum.TryParse(w[1], out Good g) || (int)g < 0 || (int)g >= Kind.All.Length) return false; var n = new int[5];
            for (int k = 0; k < 5; k++) if (!int.TryParse(w[k + 2], NumberStyles.Integer, CultureInfo.InvariantCulture, out n[k]) || n[k] < 0) return false;
            if (n[2] > 3) return false; var i = h.Put(g, n[0], n[1], n[2], n[3] % 8); if (i == null) return false; i.Id = n[4]; h.NextId = Math.Max(h.NextId, n[4] + 1); return true;
        }

        public House Copy()
        {
            var h = new House { NextId = NextId }; Array.Copy(Flat, h.Flat, Flat.Length); Array.Copy(Upright, h.Upright, Upright.Length); Array.Copy(Floor, h.Floor, Floor.Length); Array.Copy(FlatLow, h.FlatLow, FlatLow.Length); Array.Copy(FlatHigh, h.FlatHigh, FlatHigh.Length); Array.Copy(UprightLow, h.UprightLow, UprightLow.Length); Array.Copy(UprightHigh, h.UprightHigh, UprightHigh.Length);
            foreach (var i in Items) h.Items.Add(i.Copy()); h.Survey(); return h;
        }
    }
}
