// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using System.Linq;

namespace Prototypes.GalleyRush
{
    /// <summary>
    ///     Runs the cooks the player does not. Each tick it matches every plate and ingredient in the kitchen, whoever
    ///     put it there, to the orders that need it; what an order still lacks is a job. A free cook takes the most
    ///     pressing job it can walk to, and what it claims is out of reach for the others, so nobody does the same thing twice
    /// </summary>
    public sealed class Crew
    {
        readonly Kitchen k;

        sealed class Need
        {
            public Order Order;
            public Item Plate;
            public Station PlateAt;
            public readonly List<(Item item, Station at)> Loose = new List<(Item, Station)>();
            public readonly List<Food> Missing = new List<Food>();
        }

        struct Goal
        {
            public Station At;
            public bool Work;
            public string Why;
        }

        List<Need> needs = new List<Need>();
        readonly HashSet<Station> claimed = new HashSet<Station>();
        readonly HashSet<(int, string)> claimedJobs = new HashSet<(int, string)>();
        readonly (int x, int y)[] next; // where each cook will stand after this tick

        public Crew(Kitchen kitchen)
        {
            k = kitchen;
            next = new (int, int)[k.Cooks.Count];
        }

        /// <summary>
        ///     Paths avoid where the other cooks are going, not where they are. With both planning around the old
        ///     positions, two cooks meeting in a corridor would step aside to the same side for ever
        /// </summary>
        (int dx, int dy)? Path(Cook c, Func<int, int, bool> goal, out int length) => k.FirstStep(c, goal, out length, (x, y) =>
        {
            for (int i = 0; i < next.Length; i++)
                if (i != c.Id && next[i] == (x, y)) return true;
            return false;
        });

        public CookInput[] Decide(Func<Cook, bool> runs)
        {
            var inputs = new CookInput[k.Cooks.Count];
            Match();
            foreach (var c in k.Cooks) next[c.Id] = (c.X, c.Y);
            claimed.Clear();
            claimedJobs.Clear();
            foreach (var c in k.Cooks)
                if (c.Working) claimed.Add(k.At(c.FrontX, c.FrontY));
            foreach (var c in k.Cooks)
            {
                if (!runs(c) || c.Moving) continue;
                var goal = Choose(c);
                if (goal == null)
                {
                    c.Doing = "waiting";
                    // Out of the way of stations with a single tile in front of them
                    var home = c.Id == 0 ? (3, 3) : (7, 3);
                    var step = Path(c, (x, y) => (x, y) == home, out _);
                    if (step.HasValue) inputs[c.Id] = new CookInput { Dx = step.Value.dx, Dy = step.Value.dy };
                    Plan(c, inputs[c.Id]);
                    continue;
                }
                c.Doing = goal.Value.Why;
                claimed.Add(goal.Value.At);
                inputs[c.Id] = Towards(c, goal.Value);
                Plan(c, inputs[c.Id]);
            }
            return inputs;
        }

        void Plan(Cook c, CookInput i)
        {
            int x = c.X + i.Dx, y = c.Y + i.Dy;
            if (k.Floor(x, y)) next[c.Id] = (x, y);
        }

        // ───────────────────────────── What each order has and lacks ─────────────────────────────

        void Match()
        {
            needs = new List<Need>();
            var plates = new List<(Item item, Station at)>();
            var loose = new List<(Item item, Station at)>();
            foreach (var s in k.Stations)
                if (s.Item != null) (s.Item.IsPlate ? plates : loose).Add((s.Item, s));
            foreach (var c in k.Cooks)
                if (c.Held != null) (c.Held.IsPlate ? plates : loose).Add((c.Held, null));
            foreach (var o in k.Orders.OrderBy(o => o.Left))
            {
                var n = new Need { Order = o };
                // The fullest plate that can still become this dish
                var best = plates.Where(p => o.Recipe.Allows(p.item.On)).OrderByDescending(p => p.item.On.Count).ThenBy(p => p.at == null ? 1 : 0).FirstOrDefault();
                if (best.item != null)
                {
                    n.Plate = best.item;
                    n.PlateAt = best.at;
                    plates.Remove(best);
                }
                var missing = o.Recipe.Needs.ToList();
                if (n.Plate != null)
                    foreach (var i in n.Plate.On) missing.Remove(i.Food);
                foreach (var f in missing.ToList())
                {
                    // Take the most advanced one: ready before cooking before raw
                    var found = loose.Where(l => l.item.Food == f && l.item.Prep != Prep.Burnt).OrderByDescending(l => l.item.IsReady).ThenByDescending(l => l.item.Progress).FirstOrDefault();
                    if (found.item == null) continue;
                    n.Loose.Add(found);
                    loose.Remove(found);
                    missing.Remove(f);
                }
                n.Missing.AddRange(missing);
                needs.Add(n);
            }
        }

        Need Owner(Item i) => needs.FirstOrDefault(n => n.Plate == i || n.Loose.Any(l => l.item == i));

        // ───────────────────────────── Choosing a job ─────────────────────────────

        Goal? Choose(Cook c)
        {
            if (c.Held != null) return Carry(c);

            // Finished dishes first, then anything about to burn
            var done = needs.Where(n => n.PlateAt != null && n.Order.Recipe.Complete(n.Plate.On)).Select(n => n.PlateAt);
            var g = Nearest(c, done, "takes a finished dish");
            if (g != null) return g;
            var stoves = k.Stations.Where(s => s.Kind == Tile.Stove && s.Item != null);
            g = Nearest(c, stoves.Where(s => s.Item.Prep == Prep.Burnt), "clears burnt meat")
                ?? Nearest(c, stoves.Where(s => s.Item.Prep == Prep.Cooked && Owner(s.Item) != null), "takes the cooked meat");
            if (g != null) return g;
            // Chopping
            g = Nearest(c, k.Stations.Where(s => s.Kind == Tile.Board && s.Item != null && s.Item.Choppable), "chops", work: true);
            if (g != null) return g;
            // Ready ingredients that have a plate waiting for them
            g = Nearest(c, needs.Where(n => n.PlateAt != null).SelectMany(n => n.Loose).Where(l => l.at != null && l.item.IsReady).Select(l => l.at), "takes a ready ingredient");
            if (g != null) return g;
            // Raw food parked on a counter, once there is room to work it
            int boards = FreeStations(Tile.Board), stovesFree = FreeStations(Tile.Stove);
            g = Nearest(c, needs.SelectMany(n => n.Loose).Where(l => l.at != null && l.at.Kind == Tile.Counter
                && (l.item.Choppable && boards > 0 || l.item.Food == Food.Meat && l.item.Prep == Prep.Raw && stovesFree > 0)).Select(l => l.at), "takes raw food to work");
            if (g != null) return g;
            // Orders with no plate, then their missing ingredients, most urgent order first
            foreach (var n in needs)
            {
                if (n.Plate == null && claimedJobs.Add((n.Order.Id, "plate")))
                {
                    g = Nearest(c, k.Stations.Where(s => s.Kind == Tile.Plates), "gets a plate", shared: true);
                    if (g != null) return g;
                }
                foreach (var f in n.Missing)
                {
                    bool work = f != Food.Bread;
                    int room = f == Food.Meat ? stovesFree : boards;
                    int queued = needs.SelectMany(x => x.Loose).Count(l => l.item.Food == Food.Meat == (f == Food.Meat) && l.item.Food != Food.Bread && !l.item.IsReady && (l.at == null || l.at.Kind == Tile.Counter));
                    if (work && queued >= room) continue; // no room to work it yet
                    if (!claimedJobs.Add((n.Order.Id, f.ToString()))) continue;
                    g = Nearest(c, k.Stations.Where(s => s.Kind == Tile.Crate && s.Crate == f), $"fetches {f.ToString().ToLower()}", shared: true);
                    if (g != null) return g;
                }
            }
            // Tidy up when the counters fill with things no order wants
            if (FreeStations(Tile.Counter) < 4)
                return Nearest(c, k.Stations.Where(s => s.Kind == Tile.Counter && s.Item != null && Owner(s.Item) == null), "tidies up");
            return null;
        }

        /// <summary> What to do with what is already in the cook's hands </summary>
        Goal? Carry(Cook c)
        {
            var h = c.Held;
            var owner = Owner(h);
            if (h.IsPlate)
            {
                if (owner != null && owner.Order.Recipe.Complete(h.On)) return Nearest(c, k.Stations.Where(s => s.Kind == Tile.Window), "serves", shared: true);
                if (owner == null)
                    return h.On.Count > 0 ? Nearest(c, k.Stations.Where(s => s.Kind == Tile.Trash), "empties a plate", shared: true)
                        : Nearest(c, k.Stations.Where(s => s.Kind == Tile.Plates), "puts a plate back", shared: true);
                // Collect ready pieces on the way, or set the plate down by the window for others to fill
                var ready = Nearest(c, owner.Loose.Where(l => l.at != null && l.item.IsReady).Select(l => l.at), "collects onto the plate");
                return ready ?? Counter(c, "sets the plate down");
            }
            if (h.Prep == Prep.Burnt || owner == null) return Nearest(c, k.Stations.Where(s => s.Kind == Tile.Trash), "throws it away", shared: true);
            if (h.Choppable)
                return Nearest(c, k.Stations.Where(s => s.Kind == Tile.Board && s.Item == null), "to the board") ?? Counter(c, "parks it");
            if (h.Food == Food.Meat && h.Prep == Prep.Raw)
                return Nearest(c, k.Stations.Where(s => s.Kind == Tile.Stove && s.Item == null), "to the stove") ?? Counter(c, "parks it");
            if (owner.PlateAt != null) return Nearest(c, new[] { owner.PlateAt }, "plates it", shared: true) ?? Counter(c, "parks it");
            return Counter(c, "parks it");
        }

        int FreeStations(Tile kind) => k.Stations.Count(s => s.Kind == kind && s.Item == null && !claimed.Contains(s));

        /// <summary> A free counter, preferring those near the serving window </summary>
        Goal? Counter(Cook c, string why)
        {
            var window = k.Stations.First(s => s.Kind == Tile.Window);
            var free = k.Stations.Where(s => s.Kind == Tile.Counter && s.Item == null && !claimed.Contains(s));
            Goal? best = null;
            float bestCost = float.MaxValue;
            foreach (var s in free)
            {
                if (Path(c, (x, y) => Next(x, y, s), out int len) == null) continue;
                float cost = len + 0.6f * (Math.Abs(s.X - window.X) + Math.Abs(s.Y - window.Y));
                if (cost < bestCost)
                {
                    bestCost = cost;
                    best = new Goal { At = s, Why = why };
                }
            }
            return best;
        }

        static bool Next(int x, int y, Station s) => Math.Abs(x - s.X) + Math.Abs(y - s.Y) == 1;

        /// <summary> The closest reachable station of these; shared ones (crates, plates, window) can serve several cooks </summary>
        Goal? Nearest(Cook c, IEnumerable<Station> stations, string why, bool work = false, bool shared = false)
        {
            Goal? best = null;
            int bestLen = int.MaxValue;
            foreach (var s in stations)
            {
                if (!shared && claimed.Contains(s) && !(work && k.At(c.FrontX, c.FrontY) == s && c.Working)) continue;
                if (Path(c, (x, y) => Next(x, y, s), out int len) == null) continue;
                if (len < bestLen)
                {
                    bestLen = len;
                    best = new Goal { At = s, Work = work, Why = why };
                }
            }
            return best;
        }

        CookInput Towards(Cook c, Goal g)
        {
            if (Next(c.X, c.Y, g.At))
                return new CookInput { Dx = g.At.X - c.X, Dy = g.At.Y - c.Y, Interact = !g.Work, Work = g.Work };
            var step = Path(c, (x, y) => Next(x, y, g.At), out _);
            return step.HasValue ? new CookInput { Dx = step.Value.dx, Dy = step.Value.dy } : default;
        }
    }
}
