// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;

namespace Prototypes.LightCargo
{
    public struct Spot
    {
        public float X, Y;
        public Spot(float x, float y) { X = x; Y = y; }
        public float To(Spot o) { float dx = o.X - X, dy = o.Y - Y; return (float)Math.Sqrt(dx * dx + dy * dy); }
        public Spot Towards(Spot o, float t) => new Spot(X + (o.X - X) * t, Y + (o.Y - Y) * t);
    }

    public class Island
    {
        public string Name;
        public Spot At;
        public Good[] Makes;
        public int First, Second; // where most of what it makes is wanted
        public float Next;        // hour of its next offer
        public readonly List<Piece> Offers = new List<Piece>();
    }

    public struct Storm { public Spot At; public float Radius, VX, VY; }

    /// <summary> What happened, for whoever tells it </summary>
    public struct News { public Piece Piece; public int Paid; public bool Late; }

    /// <summary> Six islands in the sky, what they want moved, the storms between them, and one ship. Time only runs while it flies </summary>
    public class World
    {
        public const float East = 100f, North = 76f, Speed = 8f, Dock = 1f, End = 144f;
        public const int Debt = 2200, OnPier = 8;
        const float Every = 2.5f; // hours between one offer and the next at each island
        static readonly string[] Names = { "Saltmere", "Thornby", "High Fennick", "Oddle", "Brasswick", "Pell" };

        public readonly Island[] Islands = new Island[6];
        readonly Storm[] storms = new Storm[4];
        readonly Random random;

        public readonly List<Piece> Cargo = new List<Piece>();
        public readonly Hold Hold = new Hold { Remember = true };
        public readonly List<News> Told = new List<News>();
        public float Hour { get; private set; }
        public int Money { get; private set; }
        public int Delivered { get; private set; }
        public int Here { get; private set; }    // the island it is at, or the one it left
        public int Bound { get; private set; } = -1;
        public Spot At { get; private set; }
        public float Shaking { get; private set; }
        public readonly List<Spot> Way = new List<Spot>();
        int leg;

        public bool Flying => Bound >= 0;
        public bool Over => Hour >= End && !Flying;
        public bool TooHeavy => Hold.Mass > Hold.Lift;
        public int StormCount => storms.Length;

        public World(int seed)
        {
            random = new Random(seed);
            for (int i = 0; i < Islands.Length; i++)
            {
                // The one of many places that is furthest from the rest
                Spot best = default; float far = -1f;
                for (int k = 0; k < 40; k++)
                {
                    var s = new Spot(8f + Next() * (East - 16f), 8f + Next() * (North - 16f));
                    float near = 1e9f;
                    for (int j = 0; j < i; j++) near = Math.Min(near, s.To(Islands[j].At));
                    if (near > far) { far = near; best = s; }
                }
                Islands[i] = new Island { Name = Names[i], At = best, Makes = new Good[5] };
            }
            // Each makes five kinds of things, and every kind is made somewhere
            var kinds = new List<Good>();
            foreach (var island in Islands)
                for (int k = 0; k < 5; k++)
                {
                    if (kinds.Count == 0) for (int g = 0; g < Kind.Count; g++) kinds.Add((Good)g);
                    int pick = random.Next(kinds.Count);
                    for (int tries = 0; tries < 20 && Array.IndexOf(island.Makes, kinds[pick], 0, k) >= 0; tries++) pick = random.Next(kinds.Count);
                    island.Makes[k] = kinds[pick]; kinds.RemoveAt(pick);
                }
            for (int i = 0; i < storms.Length; i++)
            {
                float a = Next() * 6.283f, v = 0.6f + Next() * 1.4f;
                storms[i] = new Storm { At = new Spot(Next() * East, Next() * North), Radius = 8f + Next() * 6f, VX = (float)Math.Cos(a) * v, VY = (float)Math.Sin(a) * v };
            }
            for (int i = 0; i < Islands.Length; i++)
            {
                Islands[i].First = Other(i); do Islands[i].Second = Other(i); while (Islands[i].Second == Islands[i].First);
                Islands[i].Next = Every; while (Islands[i].Offers.Count < OnPier) Islands[i].Offers.Add(Offer(i));
            }
            Here = 0; At = Islands[0].At;
            Settle();
        }

        float Next() => (float)random.NextDouble();

        Piece Offer(int from)
        {
            var good = Islands[from].Makes[random.Next(5)];
            float any = Next();
            int to = any < 0.42f ? Islands[from].First : any < 0.72f ? Islands[from].Second : Other(from);
            float far = Islands[from].At.To(Islands[to].At);
            return new Piece
            {
                Good = good, From = from, To = to, Pay = (int)Math.Round(Kind.Of(good).Value * (5f + far * 0.3f) * (0.75f + 0.5f * Next())),
                Due = Hour + far / Speed * 1.5f + 6f + Next() * 16f, Until = Hour + 12f + Next() * 24f,
            };
        }

        int Other(int from) { int to = random.Next(Islands.Length - 1); return to >= from ? to + 1 : to; }

        /// <summary> Offers come one by one, and go if nobody takes them. Now and then other islands want what this one makes </summary>
        void Fill(int i)
        {
            var o = Islands[i];
            o.Offers.RemoveAll(p => p.Until < Hour);
            for (; o.Next <= Hour; o.Next += Every)
            {
                if (Next() < 0.12f) { o.First = o.Second; o.Second = Other(i); }
                if (o.Offers.Count < OnPier) o.Offers.Add(Offer(i));
            }
        }

        /// <summary> Where a storm is at an hour. They go round the map, and come back by the other side </summary>
        public Storm StormAt(int i, float hour)
        {
            var s = storms[i];
            float m = s.Radius;
            s.At = new Spot(Wrap(s.At.X + s.VX * hour + m, East + 2f * m) - m, Wrap(s.At.Y + s.VY * hour + m, North + 2f * m) - m);
            return s;
        }

        static float Wrap(float v, float size) { v %= size; return v < 0f ? v + size : v; }

        /// <summary> How much it shakes at a place: 1 well inside a storm </summary>
        public float Shake(Spot at, float hour)
        {
            float most = 0f;
            for (int i = 0; i < storms.Length; i++) { var s = StormAt(i, hour); most = Math.Max(most, Math.Min(1f, (s.Radius - s.At.To(at)) / 3f)); }
            return most;
        }

        // ───────────────────────────── The cargo ─────────────────────────────

        /// <summary> Has to be called after moving anything: works out the balance and what each thing is doing to the rest </summary>
        public void Settle() { Hold.Lay(Cargo); Hold.Judge(Cargo, Shaking); }

        /// <summary> Puts a piece aboard or moves it. From the pier, only while at its island </summary>
        public bool Place(Piece p, int turn, int x, int y)
        {
            if (p.Kind.Upright && turn != 0) return false;
            bool new_ = !Cargo.Contains(p);
            if (new_ && (Flying || !Islands[Here].Offers.Contains(p))) return false;
            if (!Hold.Fits(Cargo, p, turn, x, y)) return false;
            if (new_) { Islands[Here].Offers.Remove(p); Cargo.Add(p); }
            p.Turn = turn; p.X = x; p.Y = y; p.Aboard = true;
            Settle();
            return true;
        }

        /// <summary> Leaves a piece on the pier. If it came from another island, nobody will pay for it any more </summary>
        public bool Unload(Piece p)
        {
            if (Flying || !Cargo.Remove(p)) return false;
            p.Aboard = false; p.Turn = 0;
            if (p.From == Here) Islands[Here].Offers.Add(p);
            Settle();
            return true;
        }

        /// <summary> Puts everything as in a plan at once. The plan is right by construction, but pieces in it may swap places </summary>
        public void Arrange(List<Piece> plan)
        {
            foreach (var p in new List<Piece>(Cargo)) if (!plan.Exists(q => q.Aboard && Same(p, q))) Unload(p);
            foreach (var q in plan)
            {
                if (!q.Aboard) continue;
                var p = Cargo.Find(c => Same(c, q)) ?? Islands[Here].Offers.Find(c => Same(c, q));
                if (p == null) continue;
                if (Islands[Here].Offers.Remove(p)) Cargo.Add(p);
                p.Turn = q.Turn; p.X = q.X; p.Y = q.Y; p.Aboard = true;
            }
            Settle();
        }

        public static bool Same(Piece a, Piece b) => a.Good == b.Good && a.From == b.From && a.To == b.To && a.Due == b.Due && a.Pay == b.Pay;

        // ───────────────────────────── Flying ─────────────────────────────

        /// <summary> Hours a way takes at a pace, and how much of it is spent shaking </summary>
        public float Hours(List<Spot> way, float start, float pace, out float shaken)
        {
            float hours = 0f; shaken = 0f;
            const float step = 0.25f;
            for (int i = 0; i + 1 < way.Count; i++)
            {
                float leg = way[i].To(way[i + 1]) / (Speed * pace);
                for (float t = 0f; t < leg; t += step) shaken += Shake(way[i].Towards(way[i + 1], t / leg), start + hours + t) * Math.Min(step, leg - t);
                hours += leg;
            }
            return hours;
        }

        /// <summary> The straight way, or with one turn if that keeps out of the storms </summary>
        public List<Spot> Find(Spot from, Spot to, float start, float pace, bool around)
        {
            var best = new List<Spot> { from, to };
            if (!around) return best;
            float cost = Hours(best, start, pace, out float s) + s * 4f;
            if (s <= 0f) return best;
            float dx = to.X - from.X, dy = to.Y - from.Y, d = Math.Max(1f, from.To(to));
            for (int k = -5; k <= 5; k++)
                for (int m = 1; m <= 3; m++)
                {
                    if (k == 0) continue;
                    var turn = from.Towards(to, m * 0.25f);
                    turn = new Spot(turn.X - dy / d * k * 6f, turn.Y + dx / d * k * 6f);
                    var way = new List<Spot> { from, turn, to };
                    float c = Hours(way, start, pace, out s) + s * 4f;
                    if (c < cost) { cost = c; best = way; }
                }
            return best;
        }

        public bool Leave(int to, bool around)
        {
            if (Flying || Over || to == Here || TooHeavy) return false;
            Way.Clear(); Way.AddRange(Find(At, Islands[to].At, Hour, Hold.Pace, around));
            leg = 0; Bound = to; Told.Clear();
            return true;
        }

        public void Step(float hours)
        {
            while (Flying && hours > 1e-5f)
            {
                float dt = Math.Min(hours, 0.1f);
                hours -= dt; Hour += dt;
                float shake = Shake(At, Hour);
                if (shake != Shaking) { Shaking = shake; Hold.Judge(Cargo, shake); }
                foreach (var p in Cargo) p.State = Math.Max(0f, Math.Min(1.3f, p.State - p.Loss * dt));
                float far = Speed * Hold.Pace * dt;
                while (far > 0f && Flying)
                {
                    float left = At.To(Way[leg + 1]);
                    if (left > far) { At = At.Towards(Way[leg + 1], far / left); break; }
                    far -= left; At = Way[++leg];
                    if (leg + 1 >= Way.Count) Arrive();
                }
            }
        }

        void Arrive()
        {
            Here = Bound; Bound = -1; Shaking = 0f;
            for (int i = Cargo.Count - 1; i >= 0; i--)
            {
                var p = Cargo[i];
                if (p.To != Here) continue;
                bool late = Hour > p.Due;
                int paid = Paid(p, Hour);
                Money += paid; Delivered++;
                Told.Add(new News { Piece = p, Paid = paid, Late = late });
                Cargo.RemoveAt(i);
            }
            Hour += Dock;
            for (int i = 0; i < Islands.Length; i++) Fill(i);
            Settle();
        }

        /// <summary> Half if it is late, and nothing for what is nearly ruined </summary>
        public static int Paid(Piece p, float hour) => p.State < 0.15f ? 0 : (int)Math.Round(p.Pay * p.State * (hour > p.Due ? 0.5f : 1f));
    }
}
