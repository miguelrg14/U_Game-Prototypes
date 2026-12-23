// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;

namespace Prototypes.HomeMade
{
    /// <summary> Draws a house by itself, and makes any house better by moving things and living in it again and again </summary>
    public static class Architect
    {
        /// <summary> A house to start with: right, but furnished by somebody in a hurry </summary>
        public static House Draw(int seed)
        {
            for (int k = 0; ; k++) { var h = Try(new Random(seed * 977 + k * 31 + 1)); if (h != null || k > 60) return h ?? new House(); }
        }

        static House Try(Random random)
        {
            int N(int a, int b) => a + random.Next(b - a + 1); var h = new House(); int w = N(10, 13), d = N(8, 9), x0 = (House.Wide - w) / 2, y0 = N(3, 4), hall = N(4, w - 5), kitchen = N(3, 4); bool flip = random.Next(2) == 0;
            int X(int x) => flip ? x0 + w - 1 - x : x0 + x; byte paint = (byte)N(1, 5);
            void Room(int a, int b, int c, int e, byte floor, byte color) { int l = Math.Min(X(a), X(c)), r = Math.Max(X(a), X(c)); h.MakeRoom(l, y0 + b, r, y0 + e, floor, color); }
            // Living room in front, kitchen behind it; bath and bedrooms at the other side
            int split = d - kitchen, bath = N(3, d - 6); if (bath < 2) bath = 2;
            Room(0, 0, hall - 1, split - 1, 1, paint); Room(0, split, hall - 1, d - 1, 2, 2); Room(hall, 0, w - 1, d - bath - 1 - 0, 1, (byte)N(1, 5)); Room(hall, d - bath, w - 1, d - 1, 3, 4);
            bool Open(int x, int y, bool flat, Edge e) { if (h.At(x, y, flat) != Edge.Wall) return false; h.Raise(x, y, flat, e); return true; }
            int Side(int x) => flip ? X(x) + 1 : X(x); // the upright line before a column
            Open(X(N(1, hall - 2)), y0, true, Edge.Door); Open(X(N(1, hall - 2)), y0 + split, true, Edge.Door); Open(Side(hall), y0 + N(1, Math.Min(split, d - bath) - 2), false, Edge.Door);
            int yb = d - bath + (split > d - bath ? 0 : 0); Open(Side(hall), y0 + d - 1, false, Edge.Door);
            for (int x = 1; x < w - 1; x += 2) { if (x != hall - 1) { Open(X(x), y0 + d, true, Edge.Window); if (h.Flat[X(x), y0] == Edge.Wall) Open(X(x), y0, true, Edge.Window); } } for (int y = 1; y < d - 1; y += 3) { Open(Side(0), y0 + y, false, Edge.Window); Open(flip ? X(w - 1) : X(w - 1) + 1, y0 + y, false, Edge.Window); }
            for (int x = 0; x <= House.Wide; x++) for (int y = 0; y <= House.Deep; y++) { if (x < House.Wide) { h.FlatLow[x, y] = y == y0 || h.FlatLow[x, y] == 0 ? (byte)0 : h.FlatLow[x, y]; } }
            h.Survey(); int R(int x, int y) => h.RoomAt[X(x), y0 + y]; int living = R(0, 0), cook = R(0, d - 1), sleep = R(w - 1, 0), wash = R(w - 1, d - 1);
            var want = new (Good good, int room)[] { (Good.WideBed, sleep), (Good.Fridge, cook), (Good.Stove, cook), (Good.Table, cook), (Good.Toilet, wash), (Good.Shower, wash), (Good.Sink, wash), (Good.Tv, living), (Good.Sofa, living), (Good.Counter, cook), (Good.Wardrobe, sleep), (Good.Nightstand, sleep), (Good.Lamp, living), (Good.Lamp, cook), (Good.Lamp, wash), (Good.Books, living), (Good.Armchair, living), (Good.Plant, living), (Good.Rug, living), (Good.Picture, living), (Good.Picture, sleep), (Good.Plant, wash) };
            foreach (var (good, room) in want)
            {
                Item put = null; for (int t = 0; t < 400 && put == null; t++) { int x = random.Next(House.Wide), y = random.Next(House.Deep), turn = random.Next(4); if (h.RoomAt[x, y] != room || !h.Fits(good, x, y, turn) || !Sound(h, good, x, y, turn, t < 250)) continue; put = h.Put(good, x, y, turn, random.Next(6)); h.Survey(); if (!All(h)) { h.Items.Remove(put); h.Survey(); put = null; } }
                if (put == null && good <= Good.Shower) return null;
                if (good == Good.Table) for (int c = 0, t = 0; c < 2 && t < 4000; t++) { int turn = random.Next(4); var chair = new Item { Good = Good.Chair, X = random.Next(House.Wide), Y = random.Next(House.Deep), Turn = turn }; var (fx, fy) = chair.Front; if (!put.Covers(chair.X + fx, chair.Y + fy) || h.RoomAt[chair.X, chair.Y] != room || !h.Fits(Good.Chair, chair.X, chair.Y, turn)) continue; var q = h.Put(Good.Chair, chair.X, chair.Y, turn); h.Survey(); if (!All(h)) { h.Items.Remove(q); h.Survey(); } else c++; }
            }
            return h;
        }

        /// <summary> Backs to the wall, unless it is something that stands anywhere </summary>
        static bool Sound(House h, Good g, int x, int y, int turn, bool strict)
        {
            var i = new Item { Good = g, X = x, Y = y, Turn = turn }; if (!strict || i.Kind.Flat || g == Good.Table || g == Good.Chair) return true; var (fx, fy) = i.Front;
            for (int a = i.X; a < i.X + i.Across; a++) for (int b = i.Y; b < i.Y + i.Up; b++) if (!i.Covers(a - fx, b - fy)) { var e = h.Between(a, b, -fx, -fy); if (e != Edge.Wall && !(e == Edge.Window && g != Good.Shower && g != Good.Fridge)) return false; }
            return true;
        }

        /// <summary> Everything that is used can be got to </summary>
        static readonly List<(int x, int y)> spots = new List<(int, int)>();
        static bool All(House h)
        {
            var seen = new bool[House.Wide, House.Deep]; var open = new Queue<(int x, int y)>(); open.Enqueue(Life.Gate); seen[Life.Gate.x, Life.Gate.y] = true; if (h.Solid(Life.Gate.x, Life.Gate.y)) return false;
            while (open.Count > 0) { var (x, y) = open.Dequeue(); foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }) { int a = x + dx, b = y + dy; if (h.Pass(x, y, dx, dy) && !seen[a, b] && !h.Solid(a, b)) { seen[a, b] = true; open.Enqueue((a, b)); } } }
            foreach (var i in h.Items) { if (i.Kind.Use == Use.Nothing) continue; h.Spots(i, spots); bool ok = false; foreach (var s in spots) ok |= seen[s.x, s.y]; if (!ok) return false; } return true;
        }

        /// <summary> Tries one change after another, lives two days in each and keeps the good ones. Only ornaments change rooms. Gives the best so far each time </summary>
        public static IEnumerable<(House best, float score, int tries)> Improve(House start, int tries, int seed)
        {
            var random = new Random(seed); var now = start.Copy(); var best = now.Copy(); float value = Judge(now), top = value;
            for (int k = 0; k < tries; k++)
            {
                if (now.Items.Count == 0) yield break; float heat = 1.6f * (1f - k / (float)tries) + 0.02f; var i = now.Items[random.Next(now.Items.Count)]; var (x, y, t) = (i.X, i.Y, i.Turn); int room = now.RoomAt[x, y], there = 0; bool Stays(Item who, int home) => who.Kind.Group == "Decor" ? now.RoomAt[who.X, who.Y] > 0 : now.RoomAt[who.X, who.Y] == home; Item other = null; (int x, int y, int t) was = default; bool ok = false;
                for (int a = 0; a < 40 && !ok; a++)
                {
                    double what = random.NextDouble(); other = null;
                    if (what < 0.35) (i.X, i.Y) = (x + random.Next(5) - 2, y + random.Next(5) - 2); else if (what < 0.75) (i.X, i.Y) = (random.Next(House.Wide), random.Next(House.Deep)); else if (what < 0.88) { other = now.Items[random.Next(now.Items.Count)]; if (other == i) continue; there = now.RoomAt[other.X, other.Y]; was = (other.X, other.Y, other.Turn); (i.X, i.Y, other.X, other.Y) = (other.X, other.Y, x, y); other.Turn = random.Next(4); }
                    i.Turn = random.Next(4); ok = House.Inside(i.X, i.Y) && Stays(i, room) && now.Fits(i.Good, i.X, i.Y, i.Turn, i) && Sound(now, i.Good, i.X, i.Y, i.Turn, true) && (other == null || Stays(other, there) && now.Fits(other.Good, other.X, other.Y, other.Turn, other) && Sound(now, other.Good, other.X, other.Y, other.Turn, true));
                    if (!ok) { (i.X, i.Y, i.Turn) = (x, y, t); if (other != null) (other.X, other.Y, other.Turn) = was; }
                }
                if (!ok) continue; now.Survey(); float v = All(now) ? Judge(now) : -1f;
                if (v >= value || v > 0f && random.NextDouble() < Math.Exp((v - value) / heat)) { value = v; if (v > top) { top = v; best = now.Copy(); } } else { (i.X, i.Y, i.Turn) = (x, y, t); if (other != null) (other.X, other.Y, other.Turn) = was; now.Survey(); }
                yield return (best, top, k + 1);
            }
        }

        static float Judge(House h) => Life.Judge(h, 2).Score;
    }
}
