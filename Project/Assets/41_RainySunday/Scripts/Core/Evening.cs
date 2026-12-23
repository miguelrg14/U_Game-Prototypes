// Miguel Rodríguez Gallego
// One rainy Sunday afternoon: the flat, the air in it, three children and you.
using System.Collections.Generic;
using UnityEngine;

namespace Prototypes.RainySunday
{
    public enum What { Asked, Promised, Kept, Broke, Began, Left, Finished, Praised, TroubleBegan, TroubleDone, Mended, Cut, Back, Blown, Lit, Fell, Found, Scared, Shut, Gust, Over }
    public struct Event { public float Time; public What What; public int Child; public Task Task; public float Value; public int Count; }

    public enum Kind { None, Child, Door, Window, Flame, Spot, Wall, Tub }
    /// <summary> What E would do now </summary>
    public struct Target { public Kind Kind; public int Index; public Vector2 At; public float Y, Hold; public string Prompt; }

    public struct Report { public float Score, Care, Done, House; public int Stars, Finished, Kept, Promises, Afraid; }

    public class Evening
    {
        public static readonly Vector2 WallAt = new Vector2(1.6f, 5.54f), WallStand = new Vector2(1.6f, 5f), TubAt = new Vector2(10.5f, 7.1f), TubStand = new Vector2(9.9f, 7.1f), Start = new Vector2(10.3f, 5f);
        public static readonly float[] Stars = { 40f, 55f, 68f, 78f, 86f };

        public readonly int Seed; public readonly Flat Flat = new Flat(); public readonly Air Air; public readonly Child[] Children = new Child[3]; public readonly Flame[] Flames = Flame.All();
        public Job Job; public Vector2 At = Start; public float Yaw = 270f, Time, Wall, Flood, Holding, Walked; public bool Power = true, Over, Running;
        public readonly List<Event> Log = new List<Event>(); public readonly List<Cue> Cues = new List<Cue>();
        readonly System.Random random; readonly float phase; double care; int ticks, afraid, aired, lastHide = -1; float finished; bool gust, cut, back; Target held;

        public Evening(int seed)
        {
            Seed = seed; random = new System.Random(seed * 7919 + 13); phase = (float)random.NextDouble() * 6.28f;
            Air = new Air(Flat) { Wind = Air.WindAt(0f, phase) }; Air.Solve();
            for (int i = 0; i < 3; i++) { var t = Temper.All[i]; Children[i] = new Child { Index = i, Temper = t, At = t.Plays[0], Attention = t.Start, Yaw = 180f, Idle = 8f + i * 5f }; }
        }

        float Chance() => (float)random.NextDouble();
        public float Clock => 16f * 60f + Time / Rules.Evening * 120f;

        public void Add(What what, int child = -1, float value = 0f, int count = 0, Task task = Task.Window)
            => Log.Add(new Event { Time = Time, What = what, Child = child, Value = value, Count = count, Task = task });

        void Play(string name, float volume = 1f, float pitch = 1f, float side = 0f) => Cues.Add(new Cue { Name = name, Volume = volume, Pitch = pitch, Side = side });

        /// <summary> How loud something there is for you </summary>
        public float Near(Vector2 p) => 1f / (1f + Vector2.Distance(At, p) * Vector2.Distance(At, p) / 9f);

        public void Step(Hands h, float dt)
        {
            Cues.Clear();
            if (Over) return;
            Time += dt;
            Script();
            Air.Wind = Air.WindAt(Time, phase); if (ticks % 3 == 0) Air.Solve(8); if (Flat.Version != aired) { aired = Flat.Version; Air.Solve(60); }
            Move(h, dt);
            if (h.Promise) Promise();
            if (h.Praise) Praise();
            Use(h, dt);
            Work(h, dt);
            foreach (var c in Children) Think(c, dt);
            for (int i = 0; i < Flames.Length; i++)
                if (Flames[i].Step(Air.At(Flames[i].At), dt))
                {
                    Add(What.Blown, -1, 0f, i); Play("blow", Near(Flames[i].At));
                    if (Job is LightsJob l) l.Blown++;
                }
            if (Flood > 0f) Flood = Mathf.Min(1f, Flood + (Running ? 0.03f * dt : 0f));
            foreach (var c in Children) care += Mathf.Clamp01(0.5f * c.Attention + 0.25f * (c.Mood + 1f)) / 3f;
            ticks++;
            if (Time >= Rules.Evening) { Over = true; Holding = 0f; Add(What.Over); Job = null; }
        }

        void Script()
        {
            if (!gust && Time >= Rules.Gust) { gust = true; Flat.Set(Flat.WinKitchen, true); Add(What.Gust); Play("gust", 1f); }
            if (!cut && Time >= Rules.PowerOff) { cut = true; Power = false; Add(What.Cut); Play("switch"); }
            if (!back && Time >= Rules.PowerOn)
            {
                back = true; Power = true; Add(What.Back); Play("switch", 1f, 1.3f);
                if (Job is LightsJob l) { l.Leave(); Finish(); }
                foreach (var f in Flames) f.Lit = false;
                foreach (var c in Children) { c.Fear = 0f; if (c.Doing == Doing.Afraid) c.Doing = Doing.Play; if ((c.Doing == Doing.Ask || c.Doing == Doing.Wait) && c.Wants == Task.Lights) { c.Doing = Doing.Play; c.PromiseLeft = 0f; } }
            }
        }

        public Vector2 Forward => new Vector2(Mathf.Sin(Yaw * Mathf.Deg2Rad), Mathf.Cos(Yaw * Mathf.Deg2Rad));
        public bool Counting => Job is HideJob hide && !hide.Seeking;

        void Move(Hands h, float dt)
        {
            if (Job != null && Job.Seated) return;
            if (Counting) { Yaw = Mathf.MoveTowardsAngle(Yaw, 90f, 200f * dt); return; }
            Yaw = h.Yaw;
            var m = Vector2.ClampMagnitude(h.Move, 1f);
            if (m.sqrMagnitude < 1e-4f) return;
            var f = Forward; var way = f * m.y + new Vector2(f.y, -f.x) * m.x; float speed = h.Hurry ? Rules.Hurry : Rules.Walk;
            var from = At; At = Flat.Push(At + way * speed * dt, 0.2f); Walked += (At - from).magnitude;
        }

        // ───────────────────────────── The E key ─────────────────────────────

        public Target Near()
        {
            var best = new Target(); float near = 1.4f; var f = Forward;
            bool Consider(Vector2 p, float reach, out float d)
            {
                var to = p - At; d = to.magnitude;
                return d < reach && (d < 0.3f || Vector2.Dot(to / d, f) > 0.64f);
            }
            if (Job != null && Job.Seated) return best;
            foreach (var c in Children)
            {
                bool wants = c.Doing == Doing.Ask && Job == null || (c.Doing == Doing.Come || c.Doing == Doing.Wait) && c.Arrived && Job == null || c.Doing == Doing.Trouble;
                if (!wants || !Consider(c.At, 1.4f, out float d) || d >= (best.Kind == Kind.Child ? near : 1.4f) || !Flat.Sees(At, c.At)) continue;
                near = d; best = new Target { Kind = Kind.Child, Index = c.Index, At = c.At, Y = 1.1f, Hold = c.Doing == Doing.Trouble ? 0.8f : 0f,
                    Prompt = c.Doing == Doing.Trouble ? "Hold E: stop " + c.Name : c.Doing == Doing.Ask ? "E: " + c.Name + " wants " + Wish(c.Wants) + "   Q: in a minute" : "E: start with " + c.Name };
            }
            if (best.Kind == Kind.Child) return best;
            near = 1f;
            void Offer(Kind kind, int i, Vector2 p, float y, float hold, string prompt, float reach = 1.1f)
            {
                // The one that is closest for how far it can be reached
                if (Consider(p, reach, out float d) && d / reach < near) { near = d / reach; best = new Target { Kind = kind, Index = i, At = p, Y = y, Hold = hold, Prompt = prompt }; }
            }
            if (Job is HideJob hide)
            {
                if (hide.Seeking) for (int i = 0; i < HideJob.Spots.Length; i++)
                    if (Vector2.Distance(At, HideJob.Stands[i]) < 0.8f) Offer(Kind.Spot, i, HideJob.Spots[i], 0.8f, 0.5f, "Hold E: look " + HideJob.Names[i], 1.9f);
                if (best.Kind == Kind.Spot) return best;
            }
            if (!Power) for (int i = 0; i < Flames.Length; i++) if (!Flames[i].Lit) Offer(Kind.Flame, i, Flames[i].At, Flames[i].Y, 0.8f, "Hold E: light the candle");
            if (Wall > 0f && Vector2.Distance(At, WallStand) < 0.8f) Offer(Kind.Wall, 0, WallAt, 1f, 3f, "Hold E: clean the wall");
            if (Flood > 0f) Offer(Kind.Tub, 0, TubAt, 0.6f, 4f, "Hold E: shut the tap and mop", 1.3f);
            for (int i = 0; i < Flat.Openings.Length; i++)
            {
                var o = Flat.Openings[i];
                if (o.Fixed) continue;
                if (o.Window) Offer(Kind.Window, i, o.Nearest(At), 1.4f, 0.6f, (o.Open ? "Hold E: shut the " : "Hold E: open the ") + o.Name);
                else Offer(Kind.Door, i, o.Mid, 1f, 0f, (o.Open ? "E: shut the " : "E: open the ") + o.Name, 0.95f);
            }
            return best;
        }

        public static string Wish(Task t) => t == Task.Window ? "a drawing" : t == Task.Glasses ? "the water glasses" : t == Task.Tower ? "a tower" : t == Task.Lights ? "the candles" : "hide and seek";

        void Use(Hands h, float dt)
        {
            if (!h.Use && !h.UseDown) { Holding = 0f; held = default; return; }
            var t = Near();
            if (t.Kind == Kind.None) { Holding = 0f; return; }
            if (t.Hold <= 0f) { if (h.UseDown) Act(t); return; }
            if (t.Kind != held.Kind || t.Index != held.Index) { if (!h.UseDown) return; held = t; Holding = 0f; }
            Holding += dt / t.Hold;
            if (Holding < 1f) return;
            Holding = 0f; held = default; Act(t);
        }

        void Act(Target t)
        {
            switch (t.Kind)
            {
                case Kind.Door: Flat.Set(t.Index, !Flat.Openings[t.Index].Open); Play("switch", 0.5f, 0.6f); break;
                case Kind.Window:
                    bool open = !Flat.Openings[t.Index].Open; Flat.Set(t.Index, open); Play("switch", 0.6f, 0.8f);
                    if (!open) Add(What.Shut, -1, 0f, t.Index);
                    break;
                case Kind.Flame: Flames[t.Index].Light(); Add(What.Lit, -1, 0f, t.Index); Play("match"); break;
                case Kind.Wall: Wall = 0f; Add(What.Mended, -1, 0f); Play("done"); break;
                case Kind.Tub: Flood = 0f; Running = false; Add(What.Mended, -1, 1f); Play("done"); break;
                case Kind.Spot:
                    if (Job is HideJob hide && hide.Look(t.Index)) { var c = Children[hide.For]; c.At = Flat.Push(HideJob.Stands[t.Index], 0.16f); c.Say("You found me!"); Add(What.Found, hide.For, hide.Time - HideJob.Counting, hide.Looks, Task.Hide); }
                    break;
                case Kind.Child:
                    var child = Children[t.Index];
                    if (child.Doing == Doing.Trouble) { Add(What.Mended, child.Index, 2f); child.Doing = Doing.Play; child.Attention = Mathf.Min(1f, child.Temper.AsksBelow + 0.2f); child.Idle = 6f; child.Say("All right..."); Play("done", 0.6f); }
                    else if (child.Doing == Doing.Ask)
                    {
                        if (child.Unfinished != null && child.Unfinished.Task == child.Wants && child.Unfinished.Seated) child.Say("Where were we?");
                        if (child.Wants == Task.Lights || child.Wants == Task.Hide) Begin(child);
                        else { child.Doing = Doing.Come; child.Arrived = false; child.Patience = Mathf.Max(child.Patience, child.Full); child.Say("Come on!"); Play("yes"); }
                    }
                    else Begin(child);
                    break;
            }
        }

        /// <summary> Where you sit down to a job </summary>
        public static Vector2 Stand(Task t) => t == Task.Window ? new Vector2(3.3f, 0.9f) : t == Task.Glasses ? new Vector2(8.7f, 3.2f) : new Vector2(3.4f, 3.5f);

        /// <summary> Starts a job at once, for looking at it </summary>
        public void Force(Task task, int child)
        {
            var c = Children[child]; c.Doing = Doing.Ask; c.Wants = task; c.Patience = c.Full; Job = null;
            if (task == Task.Lights) Power = false;
            if (task == Task.Window || task == Task.Glasses || task == Task.Tower) c.At = Child.Station(task);
            Begin(c);
        }

        void Begin(Child c)
        {
            if (Job != null) return;
            var job = c.Unfinished != null && c.Unfinished.Task == c.Wants && c.Wants != Task.Hide ? c.Unfinished
                : c.Wants == Task.Window ? new WindowJob(random.Next(Picture.All.Length))
                : c.Wants == Task.Glasses ? new GlassesJob(new System.Random(random.Next()))
                : c.Wants == Task.Tower ? new TowerJob()
                : c.Wants == Task.Lights ? (Job)new LightsJob(Flames)
                : new HideJob(Flat, new System.Random(random.Next()), c.Index == 0, lastHide);
            if (job.Seated) { At = Stand(job.Task); Yaw = 180f; }
            job.For = c.Index; job.Done = false; Job = job; c.Unfinished = null; c.Doing = Doing.Together; c.Moving = false;
            if (job is HideJob hide) { c.Doing = Doing.Hide; lastHide = hide.Spot; }
            c.Say(job is WindowJob w ? "Draw me a " + Picture.All[w.Asked].Name + "!" : job.Says, 4f);
            Add(What.Began, c.Index, 0f, 0, job.Task);
            if (c.PromiseLeft > 0f) { c.PromiseLeft = 0f; c.Trust = Mathf.Min(1f, c.Trust + 0.1f); Feel(c, 0.15f); Add(What.Kept, c.Index, 0f, 0, job.Task); }
            Play("yes");
        }

        void Promise()
        {
            Child best = null; float near = float.MaxValue;
            foreach (var c in Children)
            {
                if (c.Doing != Doing.Ask || c.Promised) continue;
                float d = Vector2.Distance(At, c.At); if (d < near) { near = d; best = c; }
            }
            if (best == null || (Job == null || !Job.Seated) && near > 2.5f) return;
            best.Promised = true; best.PromiseLeft = Rules.Promise; best.Patience += Rules.Promise; best.Say("You promise?"); Add(What.Promised, best.Index, 0f, 0, best.Wants); Play("yes", 0.6f, 0.8f);
        }

        void Praise()
        {
            Child best = null; foreach (var c in Children) if (c.PraiseLeft > 0f && (best == null || c.PraiseLeft > best.PraiseLeft)) best = c;
            if (best == null) return;
            float gain;
            if (best.LastScore >= 0.5f) { gain = 0.25f * Mathf.Pow(0.6f, best.Praises); best.Praises++; best.Say(best.Praises < 3 ? "Really?" : "You always say that"); }
            else if (best.Index == 0) { gain = 0.15f; best.Say("I know!"); }
            else { gain = 0.03f; best.Say("It was not very good"); }
            best.PraiseLeft = 0f; Feel(best, gain); Add(What.Praised, best.Index, gain); Play("yes", 0.7f, 1.2f);
        }

        static void Feel(Child c, float by) => c.Mood = Mathf.Clamp(c.Mood + by, -1f, 1f);

        // ───────────────────────────── Jobs ─────────────────────────────

        void Work(Hands h, float dt)
        {
            var job = Job;
            if (job == null) return;
            if (h.Leave) { Give(); return; }
            job.Cues.RemoveAll(q => q.Name != "giggle0" && q.Name != "giggle1" && q.Name != "giggle2" && q.Name != "done" && q.Name != "knock");
            Cues.AddRange(job.Cues); job.Cues.Clear();
            int falls = job is TowerJob t0 ? t0.Falls : 0;
            job.Step(h, dt);
            if (job is HideJob hide) hide.Seek(At, Yaw, dt);
            if (job is TowerJob tower && tower.Falls > falls) { Add(What.Fell, job.For, 0f, tower.Falls, Task.Tower); Children[job.For].Say("Crash!"); }
            Cues.AddRange(job.Cues); job.Cues.Clear();
            if (job.Done) Finish();
        }

        void Finish()
        {
            var job = Job; var c = Children[job.For]; Job = null;
            finished += job.Score; c.Times[(int)job.Task]++; Feel(c, 0.35f * job.Score); c.LastScore = job.Score; c.PraiseLeft = Rules.PraiseWindow;
            c.Attention = Mathf.Max(c.Attention, 0.85f); c.Doing = Doing.Play; c.Idle = 5f; c.Cheer = 2.5f;
            c.Say(job.Score > 0.75f ? "Look at that!" : job.Score > 0.45f ? "That will do" : "Hmm.");
            Add(What.Finished, c.Index, job.Score, c.Times[(int)job.Task], job.Task);
        }

        void Give()
        {
            var job = Job; var c = Children[job.For]; Job = null; job.Leave();
            c.Unfinished = job; c.Doing = Doing.Wait; c.Wants = job.Task; c.Waiting = 15f; c.Trust = Mathf.Max(0f, c.Trust - 0.12f); Feel(c, -0.2f); c.Say("Where are you going?");
            c.Arrived = job.Seated;
            Add(What.Left, c.Index, job.Score, 0, job.Task);
        }

        // ───────────────────────────── Children ─────────────────────────────

        void Think(Child c, float dt)
        {
            c.SaysFor -= dt; c.PraiseLeft -= dt; c.Cheer -= dt; c.Moving = false;
            float d = Vector2.Distance(At, c.At); bool with = Flat.At(At) == Flat.At(c.At) && d < 3.5f && Flat.Sees(At, c.At);
            if (c.Doing == Doing.Together || c.Doing == Doing.Hide) c.Attention += 0.04f * dt;
            else if (with) c.Attention -= c.Temper.Drain * 0.4f * dt;
            else c.Attention -= c.Temper.Drain * dt;
            c.Attention = Mathf.Clamp01(c.Attention);
            c.Mood = Mathf.MoveTowards(c.Mood, Mathf.Clamp((c.Attention - 0.4f) * 1.5f, -1f, 1f), 0.02f * dt);
            Fear(c, d, dt);
            if (c.PromiseLeft > 0f && (c.PromiseLeft -= dt) <= 0f && c.Doing != Doing.Together && c.Doing != Doing.Hide) Break(c);

            switch (c.Doing)
            {
                case Doing.Play:
                    var spot = c.Temper.Plays[c.Spot];
                    if (c.Go(Flat, spot, 0.15f, dt)) { c.Idle -= dt; if (c.Idle <= 0f) { c.Spot = (c.Spot + 1 + random.Next(2)) % 3; c.Idle = 18f + 14f * Chance(); } if (with) c.Turn(At - c.At, dt); }
                    if (Time > Rules.NobodyAsks && c.Attention < c.Temper.AsksBelow) Ask(c);
                    break;
                case Doing.Ask:
                    bool busy = Job != null && Job.For != c.Index;
                    if (c.Go(Flat, At, 0.9f, dt)) { c.Turn(At - c.At, dt); c.Arrived = true; if (c.SaysFor <= -4f) c.Say(c.Wants == Task.Window ? "Draw with me?" : c.Wants == Task.Glasses ? "Can we do the glasses?" : c.Wants == Task.Tower ? "Build with me!" : c.Wants == Task.Lights ? "It is dark. Candles?" : "Play hide and seek?"); }
                    c.Patience -= dt * (busy ? 2f : 1f);
                    if (c.Patience <= 0f) Misbehave(c);
                    break;
                case Doing.Come:
                    if (c.Go(Flat, Child.Station(c.Wants), 0.15f, dt)) { c.Turn(At - c.At, dt); c.Arrived = true; }
                    else c.Arrived = false;
                    c.Patience -= dt * (Job != null ? 2f : c.Arrived ? 1f : 0.3f);
                    if (c.Patience <= 0f) Misbehave(c);
                    break;
                case Doing.Wait:
                    if (with) c.Turn(At - c.At, dt);
                    if ((c.Waiting -= dt) <= 0f) { c.Doing = Doing.Play; c.Idle = 4f; }
                    break;
                case Doing.Together:
                    if (Job is LightsJob) { if (!c.Go(Flat, At - Forward * 0.55f, 0.35f, dt, d > 2f ? 2.4f : Rules.ChildWalk)) break; c.Turn(At - c.At, dt); }
                    else c.Turn(Job is TowerJob ? TowerJob.Table - c.At : At - c.At, dt);
                    break;
                case Doing.Hide:
                    if (Job is HideJob hide) { var p = HideJob.Spots[hide.Spot]; if (hide.Seeking) { c.At = p; var out_ = HideJob.Stands[hide.Spot] - p; c.Yaw = Mathf.Atan2(out_.x, out_.y) * Mathf.Rad2Deg; } else if (hide.Time > 3f) c.At = p; else c.Go(Flat, HideJob.Stands[hide.Spot], 0.2f, dt, 3f); }
                    break;
                case Doing.Trouble:
                    if (!c.Go(Flat, c.Temper.Stand, 0.2f, dt)) break;
                    c.Turn(c.Index == 0 ? Vector2.up : c.Index == 1 ? Vector2.up : TubAt - c.At, dt);
                    c.Progress += dt / Rules.TroubleTime;
                    if (c.Progress < 1f) break;
                    if (c.Index == 0) { Flat.Set(Flat.WinKids, true); Play("gust", Near(c.At)); }
                    else if (c.Index == 1) Wall = 1f;
                    else { Running = true; Flood = Mathf.Max(Flood, 0.02f); }
                    Add(What.TroubleDone, c.Index); c.Doing = Doing.Play; c.Attention = Mathf.Min(1f, c.Temper.AsksBelow + 0.15f); c.Idle = 3f;
                    break;
                case Doing.Afraid:
                    if (c.Go(Flat, At, 0.6f, dt, 2f)) c.Turn(At - c.At, dt);
                    if (c.SaysFor <= -3f) c.Say("I do not like the dark", 2.5f);
                    if (c.Fear < 0.3f) { c.Doing = Doing.Play; c.Idle = 2f; c.Say("Stay close"); }
                    break;
            }
        }

        void Fear(Child c, float d, float dt)
        {
            if (Power) { c.Fear = 0f; return; }
            bool safe = d < 2f;
            foreach (var f in Flames) if (f.Lit && Vector2.Distance(f.At, c.At) < 3f && Flat.Sees(c.At, f.At)) safe = true;
            c.Fear = Mathf.Clamp01(c.Fear + (safe ? -0.15f : 0.05f * c.Temper.Bold) * dt);
            if (c.Fear < 1f || c.Doing == Doing.Afraid || c.Doing == Doing.Together || c.Doing == Doing.Hide) return;
            if (c.PromiseLeft > 0f) Break(c);
            c.Doing = Doing.Afraid; afraid++; Feel(c, -0.3f); c.Say("I am scared!"); Add(What.Scared, c.Index); Play("cry", Near(c.At));
        }

        void Ask(Child c)
        {
            float best = -10f; var task = Task.Window;
            for (int k = 0; k < 5; k++)
            {
                var t = (Task)k;
                if (t == Task.Lights && Power) continue;
                float like = c.Temper.Likes[k] * Mathf.Pow(0.65f, c.Times[k]) + 0.15f * Chance();
                if (t == Task.Lights && c.Index != 1) like += 1f;
                foreach (var o in Children) if (o != c && o.Wants == t && (o.Doing == Doing.Ask || o.Doing == Doing.Come || o.Doing == Doing.Together || o.Doing == Doing.Hide || o.Doing == Doing.Wait)) like -= 2f;
                if (like > best) { best = like; task = t; }
            }
            c.Doing = Doing.Ask; c.Wants = task; c.Patience = c.Full; c.Promised = false; c.PromiseLeft = 0f; c.Arrived = false; c.AskedAt = Time; c.SaysFor = -9f;
            Add(What.Asked, c.Index, 0f, 0, task); Play("call", Near(c.At), c.Index == 0 ? 1.3f : c.Index == 1 ? 1.1f : 0.95f);
        }

        void Break(Child c)
        {
            c.PromiseLeft = 0f; c.Trust = Mathf.Max(0f, c.Trust - 0.25f); Feel(c, -0.3f); c.Say("You said a minute!"); Add(What.Broke, c.Index, Time - c.AskedAt, 0, c.Wants);
        }

        void Misbehave(Child c)
        {
            if (c.PromiseLeft > 0f) Break(c);
            c.Doing = Doing.Trouble; c.Progress = 0f; c.Say(c.Temper.Mischief, 4f); Add(What.TroubleBegan, c.Index, 0f, 0, c.Wants);
        }

        // ───────────────────────────── The end ─────────────────────────────

        public Report Judge()
        {
            var r = new Report { Care = ticks > 0 ? (float)(care / ticks) : 0f, Done = Mathf.Min(1f, finished / 7f), Afraid = afraid };
            bool open = false; foreach (var o in Flat.Openings) if (o.Window && o.Open) open = true;
            r.House = Mathf.Max(0f, 1f - (open ? 0.25f : 0f) - (Wall > 0f ? 0.25f : 0f) - (Flood > 0.1f ? 0.25f : 0f) - 0.25f * Mathf.Min(1f, afraid / 2f));
            r.Score = 55f * r.Care + 25f * r.Done + 20f * r.House;
            foreach (float s in Stars) if (r.Score >= s) r.Stars++;
            foreach (var e in Log) { if (e.What == What.Finished) r.Finished++; if (e.What == What.Kept) r.Kept++; if (e.What == What.Kept || e.What == What.Broke) r.Promises++; }
            return r;
        }
    }
}
