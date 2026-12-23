// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;

namespace Prototypes.HomeMade
{
    public enum Pose { Stand, Walk, Sit, Lie, Wash, Cook, Away }

    /// <summary> Somebody who lives in the house. Has five needs and does whatever would do most good for each minute it takes </summary>
    public sealed class Person
    {
        public string Name; public int Id; public float X, Y, FaceX, FaceY = -1f; public readonly float[] Needs = { 0.6f, 0.7f, 0.5f, 0.6f, 0.7f };
        public Pose Pose; public string Doing = "Coming home"; public Item On; public int Seat; public bool Home = true;
        internal readonly Queue<Step> Steps = new Queue<Step>(); internal Step Now; internal float Left; internal readonly List<(int x, int y)> Path = new List<(int, int)>(); internal int PathAt; internal float Along;
        public IReadOnlyList<(int x, int y)> Way => Path; public int WayAt => PathAt;
        public float Mood;
    }

    internal sealed class Step { public (int x, int y) At; public Item Item; public Item Hold; public Pose Pose; public float Minutes; public readonly float[] Gives = new float[5]; public string Doing; public bool Work; }

    public struct Report { public float Mood, Walk, Wait, Nice, Late; public float[] Needs; public float Score; public float[,] Steps; }

    /// <summary> Two people and a clock. The same rules move them on screen and judge a house in a blink </summary>
    public sealed class Life
    {
        public House House { get; private set; } public readonly List<Person> People = new List<Person>(); public float Time = 17f * 60f; public float Earned;
        public readonly float[,] Steps = new float[House.Wide, House.Deep]; // times somebody has trodden each square
        static readonly float[] Fall = { 1f / 620f, 1f / 1150f, 1f / 720f, 1f / 1300f, 1f / 430f }, Weight = { 1.2f, 1.2f, 0.9f, 0.8f, 1.1f };
        public const float PerSquare = 0.75f; public static readonly (int x, int y) Gate = (House.Wide / 2, 0);
        readonly Dictionary<Item, int> used = new Dictionary<Item, int>(); int[,] far; readonly int[][,] fields = new int[House.Wide * House.Deep][,]; readonly Dictionary<Item, (int x, int y)[]> reach = new Dictionary<Item, (int, int)[]>(); float[,] niceness; readonly Queue<(int x, int y)> open = new Queue<(int, int)>(); readonly List<(int x, int y)> spots = new List<(int, int)>();
        float samples, mood, walk, wait, nice, late; readonly float[] sums = new float[5];

        public Life(House house, int people = 2) { House = house; for (int i = 0; i < people; i++) People.Add(new Person { Id = i, Name = i == 0 ? "Ada" : i == 1 ? "Bruno" : "Cleo", X = Gate.x + 0.5f + i, Y = Gate.y + 0.5f }); Refresh(); }

        /// <summary> After the house changes: distances and places are worked out once and kept </summary>
        public void Refresh()
        {
            Array.Clear(fields, 0, fields.Length); reach.Clear(); niceness = new float[House.Rooms.Count, 2]; for (int r = 0; r < House.Rooms.Count; r++) { niceness[r, 0] = House.Niceness(r, false); niceness[r, 1] = House.Niceness(r, true); }
            foreach (var i in House.Items) { House.Spots(i, spots); reach[i] = spots.ToArray(); }
        }

        /// <summary> The same people in a house that has changed </summary>
        public void Move(House house) { House = house; used.Clear(); foreach (var h in held) h.Clear(); foreach (var p in People) p.On = p.On != null ? house.Items.Find(i => i.Id == p.On.Id) ?? p.On : null; Startle(); }

        /// <summary> Everybody leaves what they were doing, for when the walls have moved </summary>
        public void Startle()
        {
            Refresh(); foreach (var p in People) { if (!p.Home) continue; Free(p); p.Steps.Clear(); p.Now = null; p.Path.Clear(); p.PathAt = 0; p.Along = 0f; var (x, y) = Cell(p); p.On = null; p.Pose = Pose.Stand; if (House.Solid(x, y)) (x, y) = Gate; p.X = x + 0.5f; p.Y = y + 0.5f; }
        }

        public int Day => (int)(Time / 1440f); public float Hour => Time % 1440f / 60f; public bool Night => Hour < 7f || Hour >= 20.5f;

        // ───────────────────────────── Every minute ─────────────────────────────

        public void Run(float minutes, bool count = true) { while (minutes > 1e-4f) { float dt = Math.Min(minutes, 0.75f); minutes -= dt; Time += dt; foreach (var p in People) Go(p, dt, count); } }

        void Go(Person p, float dt, bool count)
        {
            bool asleep = p.Pose == Pose.Lie; for (int n = 0; n < 5; n++) p.Needs[n] = Math.Max(0f, p.Needs[n] - Fall[n] * dt * (asleep ? n == (int)Need.Rest ? 0f : 0.45f : 1f));
            if (p.Needs[(int)Need.Toilet] <= 0f) { p.Needs[(int)Need.Toilet] = 0.6f; p.Needs[(int)Need.Clean] = Math.Max(0f, p.Needs[(int)Need.Clean] - 0.5f); }
            float health = 0f, all = 0f; for (int n = 0; n < 5; n++) { health += Weight[n] * (1f - (1f - p.Needs[n]) * (1f - p.Needs[n])); all += Weight[n]; } float here = p.Home ? niceness[Room(p), Night && Hour > 7f ? 1 : 0] : 0.5f;
            p.Mood = 0.78f * health / all + 0.22f * here; if (count && p.Home) { samples += dt; mood += p.Mood * dt; nice += here * dt; for (int n = 0; n < 5; n++) sums[n] += p.Needs[n] * dt; }
            for (int guard = 0; dt > 1e-5f && guard < 60; guard++)
            {
                if (p.Now == null) { if (p.Steps.Count == 0) Decide(p); p.Now = p.Steps.Dequeue(); if (!Begin(p)) { p.Now = null; Free(p); p.Steps.Clear(); wait += dt; p.Pose = Pose.Stand; p.Doing = "Waiting"; return; } }
                if (p.PathAt + 1 < p.Path.Count)
                {
                    var (ax, ay) = p.Path[p.PathAt]; var (bx, by) = p.Path[p.PathAt + 1]; p.Pose = Pose.Walk; float need = (1f - p.Along) * PerSquare, go = Math.Min(dt, need); p.Along += go / PerSquare; dt -= go; if (count) walk += go;
                    p.X = ax + (bx - ax) * p.Along + 0.5f; p.Y = ay + (by - ay) * p.Along + 0.5f; p.FaceX = bx - ax; p.FaceY = by - ay; if (p.Along > 0.9999f) { p.Along = 0f; p.PathAt++; Steps[bx, by]++; }
                    if (p.PathAt + 1 >= p.Path.Count) Arrive(p); continue;
                }
                float t = Math.Min(dt, p.Left); p.Left -= t; dt -= t; var s = p.Now; for (int n = 0; n < 5; n++) if (s.Gives[n] != 0f) p.Needs[n] = Math.Max(0f, Math.Min(1f, p.Needs[n] + s.Gives[n] * t / Math.Max(1f, s.Minutes)));
                // Out of bed once rested and it is day
                if (s.Pose == Pose.Lie && p.Needs[(int)Need.Rest] > 0.97f && Hour > 6.4f && Hour < 20f) p.Left = 0f;
                if (p.Left <= 1e-4f) { if (s.Work) Return(p); p.Now = null; if (p.Steps.Count == 0) Free(p); }
            }
        }

        int Room(Person p) { int x = Math.Max(0, Math.Min(House.Wide - 1, (int)p.X)), y = Math.Max(0, Math.Min(House.Deep - 1, (int)p.Y)); return House.RoomAt[x, y]; }

        bool Begin(Person p)
        {
            var from = Cell(p); if (p.On != null) { p.On = null; p.X = from.x + 0.5f; p.Y = from.y + 0.5f; } var s = p.Now; p.Along = 0f; p.PathAt = 0; Spread(from); if (far[s.At.x, s.At.y] < 0) return false;
            p.Path.Clear(); var c = s.At; p.Path.Add(c); while (far[c.x, c.y] > 0) { foreach (var (dx, dy) in Ways) if (House.Inside(c.x + dx, c.y + dy) && far[c.x + dx, c.y + dy] == far[c.x, c.y] - 1 && House.Pass(c.x, c.y, dx, dy)) { c = (c.x + dx, c.y + dy); break; } p.Path.Add(c); } p.Path.Reverse();
            p.Left = s.Minutes; p.Doing = s.Doing; last[p.Id] = s.At; if (p.Path.Count < 2) Arrive(p); return true;
        }
        readonly (int x, int y)[] last = new (int, int)[8];

        (int x, int y) Cell(Person p) { if (p.On != null) return last[p.Id]; return (Math.Max(0, Math.Min(House.Wide - 1, (int)p.X)), Math.Max(0, Math.Min(House.Deep - 1, (int)p.Y))); }

        void Arrive(Person p)
        {
            var s = p.Now; p.Pose = s.Pose; p.X = s.At.x + 0.5f; p.Y = s.At.y + 0.5f; if (s.Work) { p.Home = false; p.Pose = Pose.Away; if (Hour > 8.8f && Hour < 16f) late += Hour * 60f - 528f; p.Left = Hour < 17f ? 17f * 60f - Hour * 60f : 1f; return; }
            if (s.Item == null) return; float dx = s.Item.Cx - p.X, dy = s.Item.Cy - p.Y; if (Math.Abs(dx) > Math.Abs(dy)) { p.FaceX = Math.Sign(dx); p.FaceY = 0f; } else { p.FaceX = 0f; p.FaceY = Math.Sign(dy); }
            if (s.Pose == Pose.Sit || s.Pose == Pose.Lie || s.Pose == Pose.Wash) { p.On = s.Item; used.TryGetValue(s.Item, out int n); p.Seat = 0; foreach (var o in People) if (o != p && o.On == s.Item && o.Seat == 0) p.Seat = 1; var (fx, fy) = s.Item.Front; p.FaceX = fx; p.FaceY = fy; }
        }

        void Return(Person p) { p.Home = true; Steps[Gate.x, Gate.y]++; p.X = Gate.x + 0.5f; p.Y = Gate.y + 0.5f; p.Pose = Pose.Stand; p.Needs[(int)Need.Toilet] = Math.Max(p.Needs[(int)Need.Toilet], 0.6f); p.Needs[(int)Need.Food] = Math.Max(p.Needs[(int)Need.Food], 0.4f); Earned += 60f + 180f * p.Mood; }

        void Hold(Item i) { used.TryGetValue(i, out int n); used[i] = n + 1; }
        void Free(Person p) { foreach (var i in held[p.Id]) { used[i]--; } held[p.Id].Clear(); }
        readonly List<Item>[] held = { new List<Item>(), new List<Item>(), new List<Item>(), new List<Item>() };
        bool Taken(Item i) { used.TryGetValue(i, out int n); if (n >= i.Kind.Seats) return true; if (i.Good != Good.Toilet && i.Good != Good.Shower && i.Good != Good.Bath) return false; int r = House.RoomAt[i.X, i.Y]; if (r == 0) return false; foreach (var kv in used) if (kv.Value > 0 && House.RoomAt[kv.Key.X, kv.Key.Y] == r && (kv.Key.Good == Good.Toilet || kv.Key.Good == Good.Shower || kv.Key.Good == Good.Bath)) return true; return false; }

        // ───────────────────────────── Choosing ─────────────────────────────

        static readonly (int x, int y)[] Ways = { (1, 0), (-1, 0), (0, 1), (0, -1) };

        /// <summary> Squares to walk to everywhere from here, -1 where one cannot get </summary>
        void Spread((int x, int y) from)
        {
            far = fields[from.y * House.Wide + from.x]; if (far != null) return; far = fields[from.y * House.Wide + from.x] = new int[House.Wide, House.Deep];
            for (int x = 0; x < House.Wide; x++) for (int y = 0; y < House.Deep; y++) far[x, y] = -1; open.Clear(); open.Enqueue(from); far[from.x, from.y] = 0;
            while (open.Count > 0) { var (x, y) = open.Dequeue(); int d = far[x, y] + 1; foreach (var (dx, dy) in Ways) { int a = x + dx, b = y + dy; if (!House.Pass(x, y, dx, dy) || far[a, b] >= 0 || House.Solid(a, b)) continue; far[a, b] = d; open.Enqueue((a, b)); } }
        }

        bool Nearest(Item i, out (int x, int y) at, out int steps) { at = default; steps = int.MaxValue; foreach (var s in reach[i]) { int d = far[s.x, s.y]; if (d >= 0 && d < steps) { steps = d; at = s; } } return steps < int.MaxValue; }

        float Worth(Person p, float[] gives, float minutes) { float sum = 0f; for (int n = 0; n < 5; n++) { if (gives[n] == 0f) continue; float a = p.Needs[n], b = Math.Max(0f, Math.Min(1f, a + gives[n])); sum += Weight[n] * ((1f - a) * (1f - a) * (1.6f - 0.6f * a) - (1f - b) * (1f - b) * (1.6f - 0.6f * b)); } return sum / (minutes + 6f); }

        readonly float[] gives = new float[5];

        void Decide(Person p)
        {
            Free(p); Spread(Cell(p)); float best = 0.0009f; Action choose = null; bool night = Hour < 6.4f || Hour >= 21.5f;
            if (Hour >= 8.2f && Hour < 15f && far[Gate.x, Gate.y] >= 0) { p.Steps.Enqueue(new Step { At = Gate, Work = true, Pose = Pose.Away, Minutes = 1f, Doing = "Off to work" }); return; }
            foreach (var i in House.Items)
            {
                var k = i.Kind; if (k.Use == Use.Nothing || k.Minutes == 0 && !k.Seat || i.Good == Good.Fridge || i.Good == Good.Stove || Taken(i)) continue; if (!Nearest(i, out var at, out int d)) continue; Array.Clear(gives, 0, 5);
                if (i.Good == Good.Tv)
                {
                    // From a seat that looks at it, or standing for half the fun
                    if (Best(i, at, out var seat, out var seatAt, out int sd)) { gives[(int)Need.Fun] = 0.55f; gives[(int)Need.Rest] = 0.03f; float w = Worth(p, gives, k.Minutes + sd * PerSquare); if (w > best) { best = w; choose = () => Take(p, new Step { At = seatAt, Item = seat, Hold = i, Pose = Pose.Sit, Minutes = 60f, Doing = "Watching television" }, Need.Fun, 0.55f, i); } continue; }
                    gives[(int)Need.Fun] = 0.25f; float v = Worth(p, gives, k.Minutes + d * PerSquare); if (v > best) { best = v; choose = () => Take(p, new Step { At = at, Item = i, Pose = Pose.Stand, Minutes = 60f, Doing = "Watching television on foot" }, Need.Fun, 0.25f); } continue;
                }
                if (k.Seat) { gives[(int)Need.Rest] = 0.04f; gives[(int)Need.Fun] = 0.03f; float w = Worth(p, gives, 30f + d * PerSquare) * (night ? 0.3f : 1f); if (w > best) { best = w; choose = () => { Take(p, new Step { At = at, Item = i, Pose = Pose.Sit, Minutes = 30f, Doing = "Sitting for a while" }, Need.Rest, 0.04f); }; } continue; }
                Array.Copy(k.Gives, gives, 5); bool bed = gives[(int)Need.Rest] > 0f; float minutes = k.Minutes; if (bed && night) minutes = Math.Max(240f, ((6.6f - Hour + 24f) % 24f) * 60f); if (bed && !night) { if (p.Needs[(int)Need.Rest] > 0.12f) continue; minutes = 90f; gives[(int)Need.Rest] *= 0.3f; } // a nap
                float worth = Worth(p, gives, (bed && night ? 200f : minutes) + d * PerSquare) * (bed && night ? 2.2f : 1f); if (worth <= best) continue; best = worth; var given = (float[])gives.Clone();
                choose = () => { var s = new Step { At = at, Item = i, Pose = bed ? Pose.Lie : i.Good == Good.Shower || i.Good == Good.Bath ? Pose.Wash : i.Good == Good.Toilet || i.Good == Good.Desk || i.Good == Good.Piano ? Pose.Sit : Pose.Stand, Minutes = minutes, Doing = Verb(i.Good) }; Array.Copy(given, s.Gives, 5); Hold(i); held[p.Id].Add(i); p.Steps.Enqueue(s); };
            }
            Meal(p, ref best, ref choose);
            if (night && p.Needs[(int)Need.Rest] < 0.55f) { gives[0] = gives[2] = gives[3] = gives[4] = 0f; gives[1] = 0.35f; float w = Worth(p, gives, 200f); if (w > best) { best = w; var c = Cell(p); choose = () => { var s = new Step { At = c, Pose = Pose.Lie, Minutes = Math.Max(240f, ((6.6f - Hour + 24f) % 24f) * 60f), Doing = "Asleep on the floor" }; s.Gives[1] = 0.35f; p.Steps.Enqueue(s); }; } }
            if (choose != null) { choose(); return; }
            var here = Cell(p); p.Steps.Enqueue(new Step { At = here, Pose = Pose.Stand, Minutes = 6f, Doing = "Looking round" });
        }

        void Take(Person p, Step s, Need n, float gives, Item also = null) { s.Gives[(int)n] = gives; Hold(s.Item); held[p.Id].Add(s.Item); if (also != null) { Hold(also); held[p.Id].Add(also); } p.Steps.Enqueue(s); }

        /// <summary> Fridge, then stove if there is one, then a chair at a table if there is one. Each square between them is walked every day </summary>
        void Meal(Person p, ref float best, ref Action choose)
        {
            if (p.Needs[0] > 0.72f) return; Item fridge = null; (int x, int y) fridgeAt = default; int fd = int.MaxValue;
            foreach (var i in House.Items) if (i.Good == Good.Fridge && !Taken(i) && Nearest(i, out var at, out int d) && d < fd) { fridge = i; fridgeAt = at; fd = d; } if (fridge == null) return;
            Spread(fridgeAt); Item stove = null, chair = null; (int x, int y) stoveAt = default, chairAt = default; int sd = int.MaxValue, cd = int.MaxValue;
            foreach (var i in House.Items) if (i.Good == Good.Stove && !Taken(i) && Nearest(i, out var at, out int d) && d < sd) { stove = i; stoveAt = at; sd = d; }
            var last_ = fridgeAt; if (stove != null) { Spread(stoveAt); last_ = stoveAt; }
            foreach (var i in House.Items) { if (!i.Kind.Seat || Taken(i) || !Nearest(i, out var at, out int d)) continue; bool table = AtTable(i); if (!table) d += 25; if (d < cd) { chair = i; chairAt = at; cd = d; } }
            Array.Clear(gives, 0, 5); gives[0] = stove != null ? 0.75f : 0.25f; bool sits = chair != null, proper = sits && AtTable(chair); if (proper) gives[0] += 0.1f; float minutes = 4f + (stove != null ? 14f : 0f) + 20f + (fd + (stove != null ? sd : 0) + (sits ? cd % 25 : 0)) * PerSquare;
            float w = Worth(p, gives, minutes) * (Hour < 5.5f || Hour > 23f ? 0.5f : 1f); if (w <= best) return; best = w; float food = gives[0];
            choose = () =>
            {
                Hold(fridge); held[p.Id].Add(fridge); p.Steps.Enqueue(new Step { At = fridgeAt, Item = fridge, Pose = Pose.Stand, Minutes = 4f, Doing = "Looking in the fridge" });
                if (stove != null) { Hold(stove); held[p.Id].Add(stove); p.Steps.Enqueue(new Step { At = stoveAt, Item = stove, Pose = Pose.Cook, Minutes = 14f, Doing = "Cooking" }); }
                var eat = new Step { At = sits ? chairAt : last_, Item = sits ? chair : null, Pose = sits ? Pose.Sit : Pose.Stand, Minutes = 20f, Doing = proper ? "Eating at the table" : sits ? "Eating off the knees" : "Eating on foot" }; eat.Gives[0] = food; eat.Gives[2] = (proper ? 0.05f : 0f) + (stove != null ? 0.05f : 0f); if (sits) { Hold(chair); held[p.Id].Add(chair); } p.Steps.Enqueue(eat);
            };
        }

        public bool AtTable(Item chair) { var (fx, fy) = chair.Front; for (int x = chair.X; x < chair.X + chair.Across; x++) for (int y = chair.Y; y < chair.Y + chair.Up; y++) { int a = x + fx, b = y + fy; if (!House.Inside(a, b) || House.Between(x, y, fx, fy) != Edge.None) continue; foreach (var t in House.Items) if (t.Good == Good.Table && t.Covers(a, b)) return true; } return false; }

        /// <summary> In the same room, before the screen and not too much to a side, and looking towards it </summary>
        public bool Sees(Item seat, Item tv)
        {
            if (House.RoomAt[seat.X, seat.Y] != House.RoomAt[tv.X, tv.Y]) return false; var (fx, fy) = tv.Front; float dx = seat.Cx - tv.Cx, dy = seat.Cy - tv.Cy, ahead = dx * fx + dy * fy, side = Math.Abs(dx * fy - dy * fx); var (sx, sy) = seat.Front;
            return ahead > 0.9f && ahead < 6f && side < ahead * 0.6f + 0.6f && sx * fx + sy * fy < 0;
        }

        bool Best(Item tv, (int x, int y) unused, out Item seat, out (int x, int y) at, out int steps) { seat = null; at = default; steps = int.MaxValue; foreach (var i in House.Items) if (i.Kind.Seat && !Taken(i) && Sees(i, tv) && Nearest(i, out var s, out int d) && d < steps) { seat = i; at = s; steps = d; } return seat != null; }

        static string Verb(Good g) => g switch { Good.Bed => "Asleep", Good.WideBed => "Asleep", Good.Toilet => "In the bathroom", Good.Shower => "In the shower", Good.Bath => "In the bath", Good.Sink => "Washing hands", Good.Books => "Reading", Good.Piano => "Playing the piano", Good.Desk => "At the computer", _ => "Busy" };

        // ───────────────────────────── The verdict ─────────────────────────────

        public Report Tell(float days)
        {
            float s = Math.Max(1f, samples); int n = People.Count; var r = new Report { Mood = mood / s, Walk = walk / days / n, Wait = wait / days / n, Nice = nice / s, Late = late / days / n, Needs = new float[5], Steps = Steps }; for (int k = 0; k < 5; k++) r.Needs[k] = sums[k] / s;
            r.Score = Math.Max(0f, 100f * r.Mood - 0.05f * r.Walk - 0.08f * r.Wait - 0.03f * r.Late); return r;
        }

        /// <summary> Lives in it for some days, without a screen, and says how it went </summary>
        public static Report Judge(House house, int days = 2, int people = 2) { var l = new Life(house, people); l.Run(720f, false); l.Run(days * 1440f); return l.Tell(days); }

        public static List<string> Advice(House h, Report r)
        {
            var said = new List<string>(); bool Has(params Good[] g) { foreach (var i in h.Items) foreach (var k in g) if (i.Good == k) return true; return false; }
            if (h.Rooms.Count < 2) { said.Add("No closed room yet: nothing keeps the rain out"); return said; }
            var l = new Life(h); l.Spread(Gate); bool door = false; for (int x = 0; x < House.Wide; x++) for (int y = 0; y < House.Deep; y++) if (h.RoomAt[x, y] > 0 && l.far[x, y] >= 0) door = true; if (!door) said.Add("There is no way in: it needs a door to the street");
            if (!Has(Good.Bed, Good.WideBed)) said.Add("Nowhere to sleep"); if (!Has(Good.Fridge)) said.Add("Nothing to eat: no fridge"); else if (!Has(Good.Stove)) said.Add("Without a stove they eat cold"); if (!Has(Good.Toilet)) said.Add("There is no toilet"); if (!Has(Good.Shower, Good.Bath)) said.Add("Nowhere to have a wash"); if (!Has(Good.Tv, Good.Books, Good.Piano, Good.Desk)) said.Add("Nothing to do for fun");
            if (door) { int k = 0; foreach (var i in h.Items) if (i.Kind.Use != Use.Nothing && !l.Nearest(i, out _, out _) && k++ < 3) said.Add($"{i.Kind.Name}: nobody can get to it"); }
            foreach (var i in h.Items) if (i.Good == Good.Tv) { bool seen = false; foreach (var s in h.Items) seen |= s.Kind.Seat && l.Sees(s, i); if (!seen) said.Add("No seat looks at the television"); }
            if (Has(Good.Table)) { bool any = false; foreach (var i in h.Items) any |= i.Kind.Seat && l.AtTable(i); if (!any) said.Add("No chair faces the table"); }
            if (r.Wait > 12f) said.Add($"They wait {r.Wait:0} minutes a day for each other"); if (r.Walk > 95f) said.Add($"They walk {r.Walk:0} minutes a day: things are far apart");
            foreach (var room in h.Rooms) if (room.Id > 0 && room.Area > 3) { if (room.Windows == 0) said.Add($"{room.Name}: no window"); else if (room.Light == 0f) said.Add($"{room.Name}: dark at night"); }
            return said;
        }
    }
}
