// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;

namespace Prototypes.LightCargo
{
    public enum Way { Anyhow, Tight, Careful }

    /// <summary>
    ///     Decides where to go and how to pack. It lists the routes worth the trip, and for the best ones moves things about
    ///     in its head, thousands of times, looking at what each arrangement would be paid at the end.
    /// </summary>
    public class Pilot
    {
        class Route { public int[] Stops; public float[] Hours, Shaken; public float Total, Guess; }

        readonly Random random;
        readonly Hold hold = new Hold();
        public readonly Way Way;
        public int Tries = 5000, Routes = 5;

        public List<Piece> Plan;       // copies, placed
        public int[] Stops;
        public float Worth;            // coins an hour
        public int Looked { get; private set; }

        public Pilot(int seed, Way way = Way.Careful) { random = new Random(seed); Way = way; }

        /// <summary> Thinks a bit each time it is asked for the next </summary>
        public IEnumerable<int> Think(World w)
        {
            Plan = null; Stops = null; Worth = -1f; Looked = 0;
            var all = new List<Piece>();
            foreach (var p in w.Cargo) all.Add(p.Copy());
            foreach (var p in w.Islands[w.Here].Offers) all.Add(p.Copy());
            var routes = List(w, all);
            int most = Math.Min(Routes, routes.Count);
            for (int r = 0; r < most; r++)
            {
                var route = routes[r];
                var pieces = new List<Piece>();
                foreach (var p in all) if (Array.IndexOf(route.Stops, p.To) >= 0 || p.Aboard) pieces.Add(p.Copy());
                foreach (int _ in Pack(pieces, route)) yield return r;
                float worth = Value(pieces, route) / route.Total;
                if (worth > Worth) { Worth = worth; Plan = pieces; Stops = route.Stops; }
            }
            if (Plan == null) { Plan = all; foreach (var p in all) if (!w.Cargo.Exists(c => World.Same(c, p))) p.Aboard = false; Stops = new[] { (w.Here + 1) % w.Islands.Length }; }
        }

        public void Decide(World w) { foreach (int _ in Think(w)) { } }

        /// <summary> Every order of up to three stops, by how much there is to earn on it for each hour </summary>
        List<Route> List(World w, List<Piece> all)
        {
            var goals = new List<int>();
            foreach (var p in all) if (!goals.Contains(p.To)) goals.Add(p.To);
            var routes = new List<Route>();
            var stops = new List<int>();
            const float pace = 0.8f;
            var known = new Dictionary<(int, int), float>();
            float Leg(int a, int b) { if (!known.TryGetValue((a, b), out float h)) known[(a, b)] = h = w.Islands[a].At.To(w.Islands[b].At) / (World.Speed * pace); return h; }
            void Go(int from, float hours)
            {
                foreach (int g in goals)
                {
                    if (stops.Contains(g)) continue;
                    float then = hours + Leg(from, g) + World.Dock;
                    if (w.Hour + then - World.Dock > World.End + 8f) continue;
                    stops.Add(g);
                    var route = new Route { Stops = stops.ToArray(), Total = then };
                    route.Guess = Guess(w, all, route, Leg) / then;
                    if (route.Guess > 0f) routes.Add(route);
                    if (stops.Count < 3) Go(g, then);
                    stops.RemoveAt(stops.Count - 1);
                }
            }
            Go(w.Here, 0f);
            routes.Sort((a, b) => b.Guess.CompareTo(a.Guess));
            // The same stops in a worse order are not worth a look
            for (int i = 0; i < routes.Count && i < 40; i++) routes.RemoveAll(r => routes.IndexOf(r) > i && r.Stops.Length == routes[i].Stops.Length && r.Stops[0] == routes[i].Stops[0] && Array.TrueForAll(r.Stops, s => Array.IndexOf(routes[i].Stops, s) >= 0));
            for (int i = 0; i < routes.Count && i < Routes; i++) Measure(w, routes[i], pace);
            return routes;
        }

        float Guess(World w, List<Piece> all, Route r, Func<int, int, float> leg)
        {
            var good = new List<(float, int)>();
            foreach (var p in all)
            {
                int k = Array.IndexOf(r.Stops, p.To);
                if (k < 0) continue;
                float t = w.Hour; int from = w.Here;
                for (int i = 0; i <= k; i++) { t += leg(from, r.Stops[i]) + (i > 0 ? World.Dock : 0f); from = r.Stops[i]; }
                good.Add((World.Paid(p, t), p.Kind.Cells.Length));
            }
            good.Sort((a, b) => (b.Item1 / b.Item2).CompareTo(a.Item1 / a.Item2));
            float sum = 0f; int cells = 0;
            foreach (var (pay, n) in good) { if (cells + n > Hold.Cells * 0.8f) continue; cells += n; sum += pay; }
            return sum;
        }

        void Measure(World w, Route r, float pace)
        {
            r.Hours = new float[r.Stops.Length]; r.Shaken = new float[r.Stops.Length];
            float t = w.Hour; var at = w.At;
            for (int i = 0; i < r.Stops.Length; i++)
            {
                var to = w.Islands[r.Stops[i]].At;
                r.Hours[i] = w.Hours(w.Find(at, to, t, pace, true), t, pace, out r.Shaken[i]);
                t += r.Hours[i] + World.Dock; at = to;
            }
            r.Total = t - w.Hour; start = w.Hour;
        }

        float start;

        /// <summary> What everything aboard would be paid at the end of the route, less what a slow ship costs </summary>
        float Value(List<Piece> pieces, Route r)
        {
            float sum = 0f, t = start;
            Looked++;
            int n = pieces.Count;
            if (state.Length < n) state = new float[n * 2];
            for (int i = 0; i < n; i++) { state[i] = pieces[i].State; gone[i & 63] = !pieces[i].Aboard; }
            float slow = 0f;
            for (int k = 0; k < r.Stops.Length; k++)
            {
                hold.Lay(pieces);
                if (hold.Mass > Hold.Lift) { for (int i = 0; i < n; i++) if (!gone[i & 63]) pieces[i].Aboard = true; return -1000f; }
                float hours = r.Hours[k] * 0.8f / hold.Pace;
                hold.Judge(pieces, r.Hours[k] > 0f ? r.Shaken[k] / r.Hours[k] : 0f);
                t += hours; slow += hours - r.Hours[k];
                for (int i = 0; i < n; i++)
                {
                    var p = pieces[i];
                    if (!p.Aboard) continue;
                    state[i] = Math.Max(0f, Math.Min(1.3f, state[i] - p.Loss * hours));
                    if (p.To != r.Stops[k]) continue;
                    if (state[i] >= 0.15f) sum += p.Pay * state[i] * (t > World.End + 6f ? 0f : t > p.Due - 0.3f ? 0.5f : 1f);
                    p.Aboard = false; // delivered: from here on it is not there
                }
                t += World.Dock;
            }
            // What is still aboard may be delivered another day
            for (int i = 0; i < n; i++) { var p = pieces[i]; if (p.Aboard && t < p.Due) sum += p.Pay * state[i] * 0.4f; if (!gone[i & 63]) p.Aboard = true; }
            return sum - slow * 5f;
        }

        float[] state = new float[64]; readonly bool[] gone = new bool[64];

        /// <summary> Annealing over where each piece goes. Leaving one on the pier is also a place </summary>
        IEnumerable<int> Pack(List<Piece> pieces, Route r)
        {
            if (Way == Way.Anyhow) { Fill(pieces, false); yield break; }
            if (Way == Way.Tight) { Fill(pieces, true); yield break; }
            Fill(pieces, true);
            float now = Value(pieces, r), best = now;
            var kept = Save(pieces);
            for (int n = 0; n < Tries; n++)
            {
                float heat = 12f * (1f - (float)n / Tries) * (1f - (float)n / Tries) + 0.05f;
                var p = pieces[random.Next(pieces.Count)];
                var was = (p.Aboard, p.Turn, p.X, p.Y);
                Piece other = null; (bool, int, int, int) his = default;
                double what = random.NextDouble();
                hold.Lay(pieces);
                if (what < 0.08 && p.Aboard) p.Aboard = false;
                else if (what < 0.35 && p.Aboard)
                {
                    // Changes places with another
                    other = pieces[random.Next(pieces.Count)];
                    if (other == p) continue;
                    his = (other.Aboard, other.Turn, other.X, other.Y);
                    p.Aboard = other.Aboard = false;
                    hold.Lay(pieces);
                    bool ok = !his.Item1 || Try(pieces, p, his.Item3, his.Item4);
                    if (ok) { hold.Lay(pieces); ok = Try(pieces, other, was.X, was.Y); }
                    if (!ok) { (p.Aboard, p.Turn, p.X, p.Y) = was; (other.Aboard, other.Turn, other.X, other.Y) = his; continue; }
                }
                else
                {
                    bool near = p.Aboard && what < 0.6;
                    int x = near ? p.X + random.Next(3) - 1 : random.Next(Hold.Wide), y = near ? p.Y + random.Next(3) - 1 : random.Next(Hold.High), turn = p.Kind.Upright ? 0 : random.Next(4);
                    if (!hold.Fits(pieces, p, turn, x, y)) continue;
                    p.Aboard = true; p.Turn = turn; p.X = x; p.Y = y;
                }
                float v = Value(pieces, r);
                if (v >= now || random.NextDouble() < Math.Exp((v - now) / heat)) { now = v; if (v > best) { best = v; kept = Save(pieces); } }
                else { (p.Aboard, p.Turn, p.X, p.Y) = was; if (other != null) (other.Aboard, other.Turn, other.X, other.Y) = his; }
                if (n % 250 == 249) yield return n;
            }
            for (int i = 0; i < pieces.Count; i++) (pieces[i].Aboard, pieces[i].Turn, pieces[i].X, pieces[i].Y) = kept[i];
        }

        bool Try(List<Piece> pieces, Piece p, int x, int y)
        {
            int first = p.Kind.Upright ? 0 : random.Next(4);
            for (int k = 0; k < (p.Kind.Upright ? 1 : 4); k++)
                if (hold.Fits(pieces, p, (first + k) & 3, x, y)) { p.Aboard = true; p.Turn = (first + k) & 3; p.X = x; p.Y = y; return true; }
            return false;
        }

        static (bool, int, int, int)[] Save(List<Piece> pieces) => pieces.ConvertAll(p => (p.Aboard, p.Turn, p.X, p.Y)).ToArray();

        /// <summary> Puts in what is not aboard yet, the best paid for its size first: where it touches most, or anywhere </summary>
        void Fill(List<Piece> pieces, bool tight)
        {
            var order = pieces.FindAll(p => !p.Aboard);
            order.Sort((a, b) => ((float)b.Pay / b.Kind.Cells.Length).CompareTo((float)a.Pay / a.Kind.Cells.Length));
            foreach (var p in order)
            {
                hold.Lay(pieces);
                if (hold.Mass + p.Kind.Weight > Hold.Lift) continue;
                int best = -1; (int, int, int) where = default;
                for (int turn = 0; turn < (p.Kind.Upright ? 1 : 4); turn++)
                    for (int y = 0; y < Hold.High; y++)
                        for (int x = 0; x < Hold.Wide; x++)
                        {
                            if (!hold.Fits(pieces, p, turn, x, y)) continue;
                            int score = tight ? 0 : random.Next(1000);
                            if (tight) foreach (var (cx, cy) in Kind.Shape(p.Good, turn))
                                foreach (var (dx, dy) in Sides) if (!Hold.Inside(x + cx + dx, y + cy + dy) || hold.At(x + cx + dx, y + cy + dy) >= 0) score++;
                            if (score > best) { best = score; where = (turn, x, y); }
                        }
                if (best >= 0) { p.Aboard = true; (p.Turn, p.X, p.Y) = where; }
            }
        }

        static readonly (int, int)[] Sides = { (1, 0), (-1, 0), (0, 1), (0, -1) };

        /// <summary> A whole career, without anybody watching </summary>
        public static World Career(int world, int seed, Way way, int tries = 2500)
        {
            var w = new World(world);
            var pilot = new Pilot(seed, way) { Tries = tries, Routes = 4 };
            while (!w.Over)
            {
                pilot.Decide(w);
                w.Arrange(pilot.Plan);
                if (!w.Leave(pilot.Stops[0], way == Way.Careful)) break;
                while (w.Flying) w.Step(1f);
            }
            return w;
        }
    }
}
