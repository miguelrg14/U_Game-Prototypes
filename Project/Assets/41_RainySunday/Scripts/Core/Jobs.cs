// Miguel Rodríguez Gallego
// The five things the children ask for. Each one only sees the hands, so the player and the autopilot play alike.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Prototypes.RainySunday
{
    /// <summary> What the player does in one step. At is where the hand is on the plane of a job, 0..1, right and up on the screen </summary>
    public struct Hands { public Vector2 Move; public float Yaw; public bool Hurry, Use, UseDown, Promise, Praise, Leave; public Vector2 At; public bool Act, ActDown, Second; public float Wheel; }

    public enum Task { Window, Glasses, Tower, Lights, Hide }

    /// <summary> A sound to be played </summary>
    public struct Cue { public string Name; public float Volume, Pitch, Side; }

    public abstract class Job
    {
        public Task Task; public int For = -1; public float Time, Score; public bool Done; public string Says = "";
        public List<Cue> Cues = new List<Cue>();
        protected void Play(string name, float volume = 1f, float pitch = 1f, float side = 0f) => Cues.Add(new Cue { Name = name, Volume = volume, Pitch = pitch, Side = side });
        public virtual void Step(Hands h, float dt) => Time += dt;
        public virtual void Leave() { }
        /// <summary> Jobs done on the spot; in the others you keep walking </summary>
        public bool Seated => Task == Task.Window || Task == Task.Glasses || Task == Task.Tower;
    }

    // ───────────────────────────── Drawing on the misted window ─────────────────────────────

    public class Line { public readonly List<Vector2> P = new List<Vector2>(); public readonly List<float> Born = new List<float>(); }

    public class WindowJob : Job
    {
        public const int Side = 256;
        public const float Wiped = 0.017f;
        public readonly List<Line> Lines = new List<Line>(); public readonly float[] Mist = new float[Side * Side];
        public readonly int Asked; public int Looks = -1; public bool Dirty = true;
        Line line; float quiet, judge;

        public WindowJob(int asked) { Task = Task.Window; Asked = asked; Wipe(); Says = "Draw me a " + Picture.All[asked].Name + "!"; }

        void Wipe() { for (int i = 0; i < Mist.Length; i++) Mist[i] = 1f; Dirty = true; }

        void Clear(Vector2 p)
        {
            float r = Wiped * Side; Vector2 c = p * Side;
            for (int y = Mathf.Max(0, (int)(c.y - r)); y <= Mathf.Min(Side - 1, (int)(c.y + r + 1)); y++)
                for (int x = Mathf.Max(0, (int)(c.x - r)); x <= Mathf.Min(Side - 1, (int)(c.x + r + 1)); x++)
                    if (new Vector2(x + 0.5f - c.x, y + 0.5f - c.y).sqrMagnitude <= r * r) Mist[y * Side + x] = 0f;
            Dirty = true;
        }

        /// <summary> What can still be seen of the drawing </summary>
        public List<List<Vector2>> Fresh()
        {
            var all = new List<List<Vector2>>();
            foreach (var l in Lines)
            {
                var s = new List<Vector2>();
                for (int i = 0; i < l.P.Count; i++) if (l.Born[i] > Time - Rules.MistBack) s.Add(l.P[i]);
                if (s.Count > 1) all.Add(s);
            }
            return all;
        }

        void Judge() { var (p, score) = Strokes.Judge(Fresh(), Asked); Looks = p; Score = score; }

        public override void Step(Hands h, float dt)
        {
            Time += dt; quiet += dt;
            for (int i = 0; i < Mist.Length; i++) Mist[i] = Mathf.Min(1f, Mist[i] + dt / Rules.MistBack);
            var at = new Vector2(Mathf.Clamp01(h.At.x), Mathf.Clamp01(h.At.y));
            if (h.Second) { Lines.Clear(); line = null; Wipe(); Score = 0f; Looks = -1; }
            if (h.Act)
            {
                if (line == null || h.ActDown) { line = new Line(); Lines.Add(line); }
                if (line.P.Count == 0 || Vector2.Distance(line.P[line.P.Count - 1], at) >= 0.008f)
                {
                    if (line.P.Count > 0) { Vector2 from = line.P[line.P.Count - 1]; for (float t = 0.25f; t < 1f; t += 0.25f) Clear(Vector2.Lerp(from, at, t)); }
                    line.P.Add(at); line.Born.Add(Time); Clear(at); quiet = 0f;
                }
            }
            else line = null;
            if ((judge -= dt) <= 0f) { judge = 0.2f; Judge(); if (Lines.Count > 0) Dirty = true; }
            bool drawn = Strokes.Length(Fresh()) >= Strokes.Enough;
            if (h.UseDown && drawn || quiet > 2.5f && Score > 0.8f) { Judge(); Done = true; Play("done"); }
        }
    }

    // ───────────────────────────── Water glasses ─────────────────────────────

    public class GlassesJob : Job
    {
        public enum Part { Tune, Sing, Play }
        public const int Count = 5;
        public static readonly float[] Notes = { 880f, 784f, 659.3f, 587.3f, 523.3f };
        public readonly float[] Level = new float[Count], Target = new float[Count];
        public int[] Tune; public int Round, Next, Slips, Pointed, Sung = -1; public Part Now; public bool Pouring, Sipping; public readonly float[] Rung = { 9f, 9f, 9f, 9f, 9f };
        readonly System.Random random; float held, sound, wait; bool was;

        /// <summary> A glass rings lower the more water it holds: full is an octave down (form after French 1983) </summary>
        public static float Pitch(float level) => 880f / Mathf.Sqrt(1f + 3f * level * level * level * level);
        public static float LevelFor(float pitch) => Mathf.Pow(Mathf.Max(0f, 880f * 880f / (pitch * pitch) - 1f) / 3f, 0.25f);
        public static float At(int glass) => 0.1f + 0.2f * glass;

        public GlassesJob(System.Random random)
        {
            this.random = random; Task = Task.Glasses;
            for (int i = 0; i < Count; i++) Level[i] = Target[i] = LevelFor(Notes[i]);
            int a = 1 + random.Next(4), b = 1 + random.Next(3); if (b >= a) b++;
            foreach (int i in new[] { a, b }) Level[i] = Mathf.Max(0f, Target[i] - 0.12f - 0.18f * (float)random.NextDouble());
            Says = "Somebody drank from them!";
        }

        public float Cents(int i) => 1200f * Mathf.Log(Pitch(Level[i]) / Notes[i], 2f);
        public bool AllTuned { get { for (int i = 0; i < Count; i++) if (Mathf.Abs(Cents(i)) > Rules.Tuned) return false; return true; } }

        void Ring(int i, float volume) { Play("glass", volume, Pitch(Level[i]) / 880f, (At(i) - 0.5f) * -0.8f); Rung[i] = 0f; }

        void Start(float after)
        {
            Now = Part.Sing; Next = 0; Sung = -1; sound = after;
            Says = "Listen to my song";
        }

        void Compose()
        {
            Tune = new int[3 + Round]; int at = random.Next(Count);
            for (int i = 0; i < Tune.Length; i++) { Tune[i] = at; int to; do to = at + random.Next(-2, 3); while (to < 0 || to >= Count || to == at); at = to; }
        }

        void Mark()
        {
            float off = 0f; for (int i = 0; i < Count; i++) off += Mathf.Abs(Cents(i)) / Count;
            Score = 0.35f * (1f - Mathf.Clamp01(off / Rules.Tuned)) + 0.65f * Mathf.Pow(0.85f, Slips);
        }

        public override void Leave() { Mark(); Score *= Round / 3f; }

        public override void Step(Hands h, float dt)
        {
            Time += dt; for (int i = 0; i < Count; i++) Rung[i] += dt;
            Pointed = Mathf.Clamp((int)(h.At.x * Count), 0, Count - 1); Pouring = Sipping = false;
            bool tap = false;
            if (h.Act) { if (h.ActDown || !was) held = 0f; held += dt; }
            else if (was && held < 0.18f) tap = true;
            was = h.Act;
            if (Now != Part.Sing)
            {
                if (Now == Part.Tune || !AllTuned)
                {
                    float before = Level[Pointed];
                    if (h.Act && held >= 0.18f) { Level[Pointed] += 0.08f * dt; Pouring = true; }
                    if (h.Second) { Level[Pointed] -= 0.05f * dt; Sipping = true; }
                    Level[Pointed] += h.Wheel * 0.004f;
                    Level[Pointed] = Mathf.Clamp01(Level[Pointed]);
                    if (Level[Pointed] != before && (sound -= dt) <= 0f) { sound = 0.3f; Ring(Pointed, 0.35f); if (Pouring) Play("pour", 0.5f); }
                }
            }
            if (tap)
            {
                Ring(Pointed, 1f);
                if (Now == Part.Play)
                {
                    if (Pointed == Tune[Next]) Next++;
                    else { Slips++; Start(1.1f); Says = "Not that one. Again!"; return; }
                    if (Next >= Tune.Length)
                    {
                        Round++; Mark();
                        if (Round >= 3) { Done = true; Play("done"); return; }
                        Compose(); Start(1.1f); Says = "Longer now!";
                    }
                }
            }
            if (Now == Part.Tune)
            {
                wait = AllTuned && !h.Act && !h.Second ? wait + dt : 0f;
                if (wait > 0.8f) { Compose(); Start(0.3f); }
                Mark();
            }
            else if (Now == Part.Sing && (sound -= dt) <= 0f)
            {
                Sung++;
                if (Sung >= Tune.Length) { Now = Part.Play; Sung = -1; Says = "Your turn"; return; }
                sound = 0.42f; Play("sing", 0.8f, Notes[Tune[Sung]] / 880f); Rung[Tune[Sung]] = 0f;
            }
        }
    }

    // ───────────────────────────── The lookout for a toy penguin ─────────────────────────────

    public class TowerJob : Job
    {
        public static readonly Vector2 Table = new Vector2(3.4f, 2.7f), Base = new Vector2(3.4f, 2.73f);
        public const float TableHigh = 0.42f, Wide = 1.1f, Deep = 0.75f;
        public readonly List<Piece> Free = new List<Piece>(), Pile = new List<Piece>();
        public Piece Held; public Vector2 Hand; public bool CanDrop; public float High, Steady; public int Falls;
        // While it falls: the pieces from this level up turn about an edge and then drop
        public int FallFrom = -1; public Vector2 PivotA, PivotB; public float PivotY, Tilt, Drop;
        float spin, lean, arm, k2, dropSpeed, air;
        Vector2 last, speed; bool was;

        public TowerJob()
        {
            Task = Task.Tower; Says = "A lookout for Mr Penguin!";
            float[] home = { 3.02f, 2.50f, 3.77f, 2.50f, 3.04f, 2.97f, 3.82f, 2.73f, 3.0f, 2.74f, 3.83f, 2.95f, 3.42f, 2.45f };
            var all = Piece.All();
            for (int i = 0; i < all.Count; i++) { all[i].At = all[i].Home = new Vector2(home[i * 2], home[i * 2 + 1]); Free.Add(all[i]); }
        }

        /// <summary> Seen from the north, so the right of the screen is west </summary>
        public static Vector2 Plan(Vector2 at) => new Vector2(Table.x - (at.x - 0.5f) * Wide, Table.y - (at.y - 0.5f) * Deep);
        public static Vector2 Screen(Vector2 plan) => new Vector2(0.5f - (plan.x - Table.x) / Wide, 0.5f - (plan.y - Table.y) / Deep);

        public float Margin => Pile.Count == 0 ? 0.1f : Statics.Weakest(Pile).margin;

        float Sum() { float h = 0f; foreach (var p in Pile) h += p.High; return h; }

        Piece Under(Vector2 p)
        {
            if (Pile.Count > 0 && Statics.Inside(p, Pile[Pile.Count - 1].Outline()) > 0f) return Pile[Pile.Count - 1];
            Piece best = null; float near = -0.05f;
            foreach (var f in Free) { float d = Statics.Inside(p, f.Outline()); if (d > near) { near = d; best = f; } }
            return best;
        }

        bool Fits(Piece p)
        {
            if (Pile.Count == 0) return Mathf.Abs(p.At.x - Base.x) < 0.2f && Mathf.Abs(p.At.y - Base.y) < 0.14f;
            return Statics.Overlap(p.Outline(), Pile[Pile.Count - 1].Outline()).Count >= 3;
        }

        void PutBack() { Held.At = Held.Home; Held.Turn = 0f; Free.Add(Held); Held = null; }

        public override void Step(Hands h, float dt)
        {
            Time += dt;
            var to = Plan(new Vector2(Mathf.Clamp01(h.At.x), Mathf.Clamp01(h.At.y)));
            speed = Vector2.Lerp(speed, (to - last) / dt, Time <= dt ? 0f : 0.5f); if (Time <= dt) speed = Vector2.zero; last = Hand = to;
            bool second = h.Second && !was; was = h.Second;
            if (FallFrom >= 0) { Fall(dt); return; }
            if (Held != null)
            {
                if (Mathf.Abs(h.Wheel) > 0.01f) Held.Turn += 15f * (Mathf.Round(h.Wheel) != 0f ? Mathf.Round(h.Wheel) : Mathf.Sign(h.Wheel));
                Held.At = Hand; CanDrop = Fits(Held);
                if (second) { PutBack(); Play("knock", 0.4f); }
                else if (h.ActDown)
                {
                    // A hasty hand lets go on the move
                    Held.At = Hand + speed * 0.06f;
                    if (Fits(Held)) { Pile.Add(Held); Held = null; Play("knock", 0.8f, 1.2f - Pile.Count * 0.05f); Check(); }
                    else if (Pile.Count == 0 || Vector2.Distance(Hand, Held.Home) < 0.12f) { PutBack(); Play("knock", 0.4f); }
                    else Held.At = Hand;
                }
            }
            else if (h.ActDown)
            {
                var p = Under(Hand);
                if (p != null) { if (!Free.Remove(p)) Pile.Remove(p); Held = p; Play("knock", 0.3f, 1.6f); }
            }
            High = Sum();
            Steady = High >= Rules.Goal - 1e-4f && Held == null && FallFrom < 0 ? Steady + dt : 0f;
            Score = Mathf.Max(0.3f, 1f - 0.2f * Falls);
            if (Steady >= 2f) { Done = true; Play("done"); }
        }

        void Check()
        {
            var (level, margin) = Statics.Weakest(Pile);
            if (margin >= 0f) return;
            var contact = level == 0 ? Pile[0].Outline() : Statics.Overlap(Pile[level].Outline(), Pile[level - 1].Outline());
            var mass = Vector2.zero; float kg = 0f, up = 0f, high = 0f;
            for (int i = level; i < Pile.Count; i++) { mass += Pile[i].Centre * Pile[i].Kg; kg += Pile[i].Kg; up += (high + Pile[i].High * 0.5f) * Pile[i].Kg; high += Pile[i].High; }
            mass /= kg; up /= kg;
            PivotA = mass; PivotB = mass + Vector2.right * 0.1f; float over = 0.01f;
            if (contact.Count >= 3) { over = -Statics.Inside(mass, contact, out var a, out var b); PivotA = a; PivotB = b; }
            PivotY = 0f; for (int i = 0; i < level; i++) PivotY += Pile[i].High;
            float r2 = over * over + up * up; arm = Mathf.Sqrt(r2); lean = Mathf.Atan2(Mathf.Max(0.004f, over), up); k2 = (high * high + 0.04f) / 12f;
            FallFrom = level; Tilt = spin = Drop = dropSpeed = air = 0f; Falls++;
            Play("crash");
        }

        void Fall(float dt)
        {
            if (Tilt < 50f * Mathf.Deg2Rad) { spin += 9.81f * arm * Mathf.Sin(lean + Tilt) / (k2 + arm * arm) * dt; Tilt += spin * dt; return; }
            air += dt; dropSpeed += 9.81f * dt; Drop += dropSpeed * dt;
            if (air < 0.7f) return;
            while (Pile.Count > FallFrom) { Held = Pile[Pile.Count - 1]; Pile.RemoveAt(Pile.Count - 1); PutBack(); }
            FallFrom = -1; High = Sum(); Score = Mathf.Max(0.3f, 1f - 0.2f * Falls); Says = "Crash! Again!";
        }
    }

    // ───────────────────────────── Tea lights ─────────────────────────────

    public class Flame
    {
        public static readonly Vector3[] Places = { new Vector3(3.74f, 0.42f, 3.12f), new Vector3(9.2f, 0.74f, 2.6f), new Vector3(2.6f, 1.05f, 4.52f), new Vector3(2.5f, 0.45f, 8.7f), new Vector3(7.3f, 0.55f, 8.7f), new Vector3(9.2f, 0.85f, 8.7f) };
        public static readonly Vector2[] Stands = { new Vector2(3.9f, 3.4f), new Vector2(9.2f, 3.1f), new Vector2(2.6f, 5f), new Vector2(2.5f, 8.1f), new Vector2(7.3f, 8.1f), new Vector2(9.2f, 8.1f) };
        public Vector2 At, Stand, Lean; public float Y, Health; public bool Lit;

        public static Flame[] All()
        {
            var f = new Flame[Places.Length];
            for (int i = 0; i < f.Length; i++) f[i] = new Flame { At = new Vector2(Places[i].x, Places[i].z), Y = Places[i].y, Stand = Stands[i] };
            return f;
        }

        public void Light() { Lit = true; Health = 1f; }

        /// <summary> True when this step blew it out </summary>
        public bool Step(Vector2 air, float dt)
        {
            Lean = air / 0.4f;
            if (!Lit) return false;
            Health += (0.6f * (1f - Health) - 2.2f * Mathf.Max(0f, air.magnitude - 0.3f)) * dt;
            if (Health > 0f) return false;
            Health = 0f; Lit = false; return true;
        }
    }

    public class LightsJob : Job
    {
        public const int Enough = 5;
        public readonly Flame[] Flames; public int Lit, Blown; public float Kept;

        public LightsJob(Flame[] flames) { Task = Task.Lights; Flames = flames; Says = "Light the little candles!"; }

        public override void Step(Hands h, float dt)
        {
            Time += dt; Lit = 0; foreach (var f in Flames) if (f.Lit) Lit++;
            Kept = Lit >= Enough ? Kept + dt : 0f; Score = Mathf.Max(0.3f, 1f - 0.08f * Blown);
            if (Kept >= 5f) { Done = true; Play("done"); }
        }

        public override void Leave() => Score *= Mathf.Min(1f, Lit / (float)Enough);
    }

    // ───────────────────────────── Hide and seek ─────────────────────────────

    public class HideJob : Job
    {
        public static readonly string[] Names = { "behind the curtain", "behind the sofa", "under the kitchen table", "among the coats", "under the bunk", "behind the wardrobe", "behind the big bed", "in the big wardrobe", "in the tub" };
        public static readonly Vector2[] Spots = { new Vector2(4.9f, 0.35f), new Vector2(0.5f, 3.85f), new Vector2(8.7f, 2.4f), new Vector2(0.4f, 5f), new Vector2(0.6f, 7.6f), new Vector2(4f, 8.2f), new Vector2(6.2f, 8f), new Vector2(7.9f, 6.4f), new Vector2(10.5f, 7.1f) };
        public static readonly Vector2[] Stands = { new Vector2(4.9f, 0.9f), new Vector2(1.3f, 3.8f), new Vector2(9.7f, 2.4f), new Vector2(0.95f, 5f), new Vector2(1.4f, 7.6f), new Vector2(3.4f, 8.2f), new Vector2(5f, 8f), new Vector2(7.2f, 6.4f), new Vector2(9.9f, 7.1f) };
        public const float Counting = 6f;
        public readonly int Spot; public int Looks; public float NextGiggle = 2f, Told; public readonly float[] Belief = new float[9];
        readonly Flat flat; readonly System.Random random; readonly bool eager;
        public bool Seeking => Time >= Counting;

        public HideJob(Flat flat, System.Random random, bool eager, int not = -1)
        {
            Task = Task.Hide; this.flat = flat; this.random = random; this.eager = eager;
            Spot = random.Next(Spots.Length); if (Spot == not) Spot = (Spot + 1 + random.Next(Spots.Length - 1)) % Spots.Length;
            for (int i = 0; i < Belief.Length; i++) Belief[i] = 1f / Belief.Length;
            Says = "Count to six! No looking!";
        }

        /// <summary> How loud a giggle from a spot is at a place, going round by the doors </summary>
        public float Loudness(Vector2 from, int spot) { float w = flat.Walk(from, Stands[spot]) / 3f; return 1f / (1f + w * w); }

        float Gauss() => Mathf.Sqrt(-2f * Mathf.Log(1f - (float)random.NextDouble())) * Mathf.Cos(2f * Mathf.PI * (float)random.NextDouble());

        /// <summary> A giggle: the places where it would sound as loud as that become more likely </summary>
        public void Hear(Vector2 me, float yaw = 0f)
        {
            float loud = Loudness(me, Spot), heard = loud * Mathf.Exp(0.35f * Gauss()), sum = 0f;
            for (int i = 0; i < Belief.Length; i++)
            {
                float off = Mathf.Log(heard) - Mathf.Log(Loudness(me, i));
                sum += Belief[i] *= Mathf.Exp(-off * off / (2f * 0.35f * 0.35f)) + 1e-4f;
            }
            for (int i = 0; i < Belief.Length; i++) Belief[i] /= sum;
            var d = Spots[Spot] - me; float side = Mathf.Sin(Mathf.Atan2(d.x, d.y) - yaw * Mathf.Deg2Rad);
            Play("giggle" + random.Next(3), 0.2f + loud, 1f, side);
            Told = 1.2f;
        }

        public void Seek(Vector2 me, float yaw, float dt)
        {
            Told -= dt;
            if (!Seeking) return;
            if ((NextGiggle -= dt) > 0f) return;
            NextGiggle = eager && Vector2.Distance(me, Spots[Spot]) < 2.5f ? 3f : 3f + 4f * (float)random.NextDouble();
            Hear(me, yaw);
        }

        public bool Look(int spot)
        {
            Looks++;
            if (spot == Spot) { Done = true; Score = Mathf.Max(0.4f, 1f - 0.1f * Mathf.Max(0, Looks - 2)); Play("done"); return true; }
            Belief[spot] = 0f; float sum = 0f; foreach (float b in Belief) sum += b;
            for (int i = 0; i < Belief.Length; i++) Belief[i] = sum > 0f ? Belief[i] / sum : 0f;
            Play("knock", 0.3f, 0.8f);
            return false;
        }
    }
}
