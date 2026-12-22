// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;

namespace Prototypes.LateCheckout
{
    /// <summary>
    ///     Gets to a place unseen. The staff are walked ahead of time in the mind, a minute and a half of it, to know which squares each quarter
    ///     of a second is watched. Then the shortest way is looked for in space and time, where standing still behind a door is one more step
    /// </summary>
    public sealed class Ghost
    {
        public const float Tick = 0.25f;
        public const int Ticks = 360, Cells = Hotel.Wide * Hotel.Tall;

        public readonly float[] Seen = new float[Ticks * Cells]; // how well a square is seen at each tick, by whoever sees it best
        readonly float[] cost = new float[Ticks * Cells];
        readonly int[] from = new int[Ticks * Cells];
        readonly float[] after = new float[(Ticks + 1) * Cells]; // from each square and tick, the least that would be seen from then on
        public readonly List<int> Path = new List<int>(); // a square for each tick
        public long Start;
        public float Risk; // what of the way would be seen while it should not
        public int Opened;
        public bool Blind; // ignore everybody: the shortest way, to compare

        /// <summary> Walks the staff ahead. Exactly what will happen, while nobody notices anything </summary>
        public void Foresee(Stay stay)
        {
            Array.Clear(Seen, 0, Seen.Length);
            Start = stay.Ticks;
            var staff = new Employee[stay.Staff.Length];
            for (int k = 0; k < staff.Length; k++) staff[k] = stay.Staff[k].Copy();
            int each = (int)Math.Round(Tick / Stay.Dt * 2) / 2;
            float hour = stay.Hour, reach = stay.Reach + 0.7f; // a little further, to keep a margin
            int step = 0;
            for (int t = 0; t < Ticks; t++)
            {
                while (step * Stay.Dt < t * Tick)
                {
                    hour = Stay.Later(hour, Stay.Dt);
                    foreach (var s in staff) if (s.Mood == Mood.Routine) s.Step(stay.Hotel, hour, Stay.Dt);
                    step++;
                }
                foreach (var s in staff)
                {
                    if (s.Asleep) continue;
                    int r = (int)reach + 1, sx = (int)s.X, sy = (int)s.Y;
                    for (int y = Math.Max(0, sy - r); y <= Math.Min(Hotel.Tall - 1, sy + r); y++)
                        for (int x = Math.Max(0, sx - r); x <= Math.Min(Hotel.Wide - 1, sx + r); x++)
                        {
                            int at = x + Hotel.Wide * y;
                            if (!stay.Hotel.Walk(x, y)) continue;
                            float sight = s.Sight(stay.Hotel, x + 0.5f, y + 0.5f, reach);
                            if (sight > Seen[t * Cells + at]) Seen[t * Cells + at] = sight;
                        }
                }
            }
        }

        float Danger(Stay stay, int t, int cell, bool busy)
        {
            if (Blind) return 0f;
            float s = Math.Max(Seen[t * Cells + cell], t + 1 < Ticks ? 0.7f * Seen[(t + 1) * Cells + cell] : 0f);
            if (s <= 0f) return 0f;
            if (!busy && Stay.Allowed(stay.Hotel.Zones[cell], Stay.Later(stay.Hour, t * Tick))) return 0f;
            return s;
        }

        /// <summary> Back from the end: what it costs to keep out of sight for the rest of the time, moving as well as one can </summary>
        void Rest(Stay stay)
        {
            for (int t = Ticks - 1; t >= 0; t--)
                for (int cell = 0; cell < Cells; cell++)
                {
                    int x = cell % Hotel.Wide, y = cell / Hotel.Wide;
                    if (!stay.Hotel.Walk(x, y)) continue;
                    float best = after[(t + 1) * Cells + cell];
                    for (int k = 0; k < 4 && best > 0f; k++)
                        if (stay.Hotel.Walk(x + Hotel.Dx[k], y + Hotel.Dy[k])) best = Math.Min(best, after[(t + 1) * Cells + cell + Hotel.Dx[k] + Hotel.Wide * Hotel.Dy[k]]);
                    after[t * Cells + cell] = best + 60f * Danger(stay, t, cell, false);
                }
        }

        /// <summary> No errand: only not to be seen where one should not be, for some seconds </summary>
        public void Hide(Stay stay, float seconds)
        {
            Path.Clear();
            int cell = (int)stay.X + Hotel.Wide * (int)stay.Y;
            for (int t = 0; t < seconds / Tick; t++)
            {
                Path.Add(cell);
                int best = cell;
                for (int k = 0; k < 4; k++)
                {
                    int next = cell + Hotel.Dx[k] + Hotel.Wide * Hotel.Dy[k];
                    if (stay.Hotel.Walk(next % Hotel.Wide, next / Hotel.Wide) && after[(t + 1) * Cells + next] < after[(t + 1) * Cells + best] - 0.01f) best = next;
                }
                cell = best;
            }
        }

        /// <summary> The cheapest way to a square, and to stay in it for some seconds doing what should not be seen </summary>
        public bool Plan(Stay stay, int goal, float stayFor)
        {
            Foresee(stay);
            if (!Blind) Rest(stay);
            var field = stay.Hotel.To(goal);
            for (int i = 0; i < cost.Length; i++) cost[i] = float.MaxValue;
            int dwell = (int)Math.Ceiling(stayFor / Tick) + 1, start = (int)stay.X + Hotel.Wide * (int)stay.Y;
            // What it would cost to work there from each tick on
            var there = new float[Ticks + 1];
            for (int t = Ticks - 1; t >= 0; t--) there[t] = there[t + 1] + 60f * Danger(stay, t, goal, true);
            var buckets = new List<List<int>>();
            void Push(int state, float c)
            {
                int b = (int)(c + field[state % Cells]);
                while (buckets.Count <= b) buckets.Add(null);
                (buckets[b] = buckets[b] ?? new List<int>()).Add(state);
            }
            cost[start] = 0f;
            from[start] = -1;
            Push(start, 0f);
            int end = -1;
            float least = float.MaxValue;
            Opened = 0;
            for (int b = 0; b < buckets.Count && b < least; b++)
            {
                var bucket = buckets[b];
                if (bucket == null) continue;
                for (int i = 0; i < bucket.Count; i++)
                {
                    int state = bucket[i], t = state / Cells, cell = state % Cells;
                    if ((int)(cost[state] + field[cell]) < b) continue;
                    Opened++;
                    if (cell == goal && t + dwell < Ticks)
                    {
                        float all = cost[state] + there[t] - there[t + dwell] + after[(t + dwell) * Cells + goal];
                        if (all < least) { least = all; end = state; }
                    }
                    if (t + 1 >= Ticks) continue;
                    int x = cell % Hotel.Wide, y = cell / Hotel.Wide;
                    for (int k = -1; k < 4; k++)
                    {
                        int nx = k < 0 ? x : x + Hotel.Dx[k], ny = k < 0 ? y : y + Hotel.Dy[k];
                        if (k >= 0 && !stay.Hotel.Walk(nx, ny)) continue;
                        int next = (t + 1) * Cells + nx + Hotel.Wide * ny;
                        float c = cost[state] + 1f + 60f * Danger(stay, t + 1, nx + Hotel.Wide * ny, false);
                        if (c >= cost[next]) continue;
                        cost[next] = c;
                        from[next] = state;
                        Push(next, c);
                    }
                }
            }
            Path.Clear();
            if (end < 0) return false;
            Risk = 0f;
            for (int s = end; s >= 0; s = from[s]) { Path.Insert(0, s % Cells); Risk += Danger(stay, s / Cells, s % Cells, false); }
            Risk += (there[end / Cells] - there[end / Cells + dwell] + after[(end / Cells + dwell) * Cells + goal]) / 60f;
            return true;
        }

        /// <summary> Where to be now, going along the way without its corners </summary>
        public (float x, float y) Now(Stay stay, float ahead)
        {
            float t = (stay.Ticks - Start) * Stay.Dt / Tick + ahead, x = 0f, y = 0f;
            for (int k = 0; k < 4; k++)
            {
                float at = Math.Max(0f, Math.Min(Path.Count - 1, t + (k - 1.5f) * 0.5f));
                int i = (int)at, j = Math.Min(Path.Count - 1, i + 1);
                float f = at - i;
                x += (1f - f) * (Path[i] % Hotel.Wide) + f * (Path[j] % Hotel.Wide);
                y += (1f - f) * (Path[i] / Hotel.Wide) + f * (Path[j] / Hotel.Wide);
            }
            return (x / 4f + 0.5f, y / 4f + 0.5f);
        }

        public bool Arrived(Stay stay) => (stay.Ticks - Start) * Stay.Dt / Tick >= Path.Count - 1;
    }

    /// <summary> Escapes by itself. It knows what is in each drawer; what it has to work out is how not to be seen going there </summary>
    public sealed class Guest
    {
        readonly Stay stay;
        public readonly Way Way;
        public readonly Ghost Ghost = new Ghost();
        public Fixture Goal;
        public string Doing = "";
        public int Plans;
        public float Patience = 0.6f;
        bool hiding;

        public Guest(Stay stay, Way way, bool blind = false)
        {
            this.stay = stay;
            Way = way;
            Ghost.Blind = blind;
        }

        static readonly Item[][] needs = { null, new[] { Item.Lamp, Item.Crowbar }, new[] { Item.Uniform, Item.Key }, new[] { Item.Glider } };

        /// <summary> The next thing to get, taking apart what has to be made </summary>
        Fixture Next()
        {
            foreach (var item in needs[(int)Way])
            {
                var f = Get(item);
                if (f != null) return f;
            }
            var kind = Way == Way.Tunnel ? Kind.Grille : Way == Way.Door ? Kind.FrontDoor : Kind.Railing;
            Doing = "Out";
            return stay.Hotel.Fixtures.Find(f => f.Kind == kind);
        }

        Fixture Get(Item item)
        {
            if (stay.Has(item)) return null;
            foreach (var r in Stay.Recipes)
            {
                if (r.Makes != item) continue;
                foreach (var part in r.From)
                {
                    var f = Get(part);
                    if (f != null) return f;
                }
                stay.Combine(r);
                return null;
            }
            if (item == Item.Mould)
            {
                var f = Get(Item.Soap);
                Doing = f == null ? "The key" : Doing;
                return f ?? stay.Hotel.Fixtures.Find(k => k.Kind == Kind.KeyBoard);
            }
            Doing = item.ToString();
            return stay.Hotel.Fixtures.Find(f => f.Kind == Kind.Drawer && f.Inside.Contains(item));
        }

        /// <summary> The square to stand on to use it </summary>
        int Beside(Fixture f)
        {
            if (stay.Hotel.Walk(f.X, f.Y)) return f.X + Hotel.Wide * f.Y;
            for (int k = 0; k < 4; k++) if (stay.Hotel.Walk(f.X + Hotel.Dx[k], f.Y + Hotel.Dy[k])) return f.X + Hotel.Dx[k] + Hotel.Wide * (f.Y + Hotel.Dy[k]);
            return -1;
        }

        public (float x, float y, bool use) Act()
        {
            if (stay.Chased && !Ghost.Blind) return Flee();
            if (hiding && !Ghost.Arrived(stay)) return Follow();
            var goal = Next();
            if (goal == null) return (0f, 0f, false);
            if (Way == Way.Door && stay.Has(Item.Key) && stay.Has(Item.Uniform) && !stay.Dressed) stay.Dress();
            if (goal != Goal || Ghost.Path.Count == 0 || hiding)
            {
                Goal = goal;
                hiding = false;
                float seconds = goal.Kind == Kind.Grille && stay.Has(Item.Crowbar) ? goal.Needs / 3f : goal.Needs;
                Plans++;
                // If every way is watched for the next minute and a half, better to keep out of sight and think again
                if (!Ghost.Plan(stay, Beside(goal), seconds) || Ghost.Risk > Patience)
                {
                    Ghost.Hide(stay, 2f);
                    hiding = true;
                    return Follow();
                }
            }
            if (Ghost.Arrived(stay) && stay.Near() == goal)
            {
                float left = goal.Needs - goal.Work;
                if (left < Stay.Dt * 1.5f) { Goal = goal.Kind >= Kind.Grille ? goal : null; }
                return (0f, 0f, true);
            }
            if (Ghost.Arrived(stay) && (stay.Ticks - Ghost.Start) * Stay.Dt > Ghost.Path.Count * Ghost.Tick + 2f) { Goal = null; Ghost.Path.Clear(); return (0f, 0f, false); }
            return Follow();
        }

        (float, float, bool) Follow()
        {
            var (x, y) = Ghost.Now(stay, 0.45f);
            return ((x - stay.X) * 5f, (y - stay.Y) * 5f, false);
        }

        (float, float, bool) Flee()
        {
            Goal = null;
            hiding = false;
            Ghost.Path.Clear();
            // Away from whoever runs after it, along the way that keeps the most distance
            Employee by = Array.Find(stay.Staff, s => s.Mood == Mood.Chasing);
            var field = stay.Hotel.To((int)by.X + Hotel.Wide * (int)by.Y);
            int x = (int)stay.X, y = (int)stay.Y, best = -1;
            for (int k = 0; k < 4; k++)
            {
                int nx = x + Hotel.Dx[k], ny = y + Hotel.Dy[k];
                if (stay.Hotel.Walk(nx, ny) && (best < 0 || field[nx + Hotel.Wide * ny] > field[x + Hotel.Dx[best] + Hotel.Wide * (y + Hotel.Dy[best])])) best = k;
            }
            return best < 0 ? (0f, 0f, false) : (x + Hotel.Dx[best] + 0.5f - stay.X, y + Hotel.Dy[best] + 0.5f - stay.Y, false);
        }
    }
}
