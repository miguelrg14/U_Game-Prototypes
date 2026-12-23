// Miguel Rodríguez Gallego
using System.Collections.Generic;
using UnityEngine;

namespace Prototypes.RainySunday
{
    /// <summary> A babysitter that plays by itself. It only gives back hands, so it plays by the same rules as you </summary>
    public class Sitter
    {
        readonly Evening e; readonly System.Random random;
        Kind kind; int index = -1; float think, stuck, noiseX, noiseY; Vector2 was;
        Job job; Vector2 hand = new Vector2(0.5f, 0.5f); int stroke, point; float wait, along; bool clicked;
        Piece plan; Vector2 place; float angle;

        public Sitter(Evening e, int seed) { this.e = e; random = new System.Random(seed * 337 + 5); }

        float Gauss() => Mathf.Sqrt(-2f * Mathf.Log(1f - (float)random.NextDouble())) * Mathf.Cos(2f * Mathf.PI * (float)random.NextDouble());

        public Hands Think(float dt)
        {
            var h = new Hands { Yaw = e.Yaw, At = hand };
            if (e.Over) return h;
            foreach (var c in e.Children) if (c.PraiseLeft > 0f && c.PraiseLeft < Rules.PraiseWindow - 1f && c.LastScore >= 0.5f) h.Praise = true;
            if (e.Job != job) { job = e.Job; stroke = point = 0; wait = along = 0f; plan = null; clicked = false; hand = new Vector2(0.5f, 0.5f); }
            if (job != null && job.Seated)
            {
                foreach (var c in e.Children) if (c.Doing == Doing.Ask && !c.Promised) h.Promise = true;
                if (job is WindowJob w) Draw(w, ref h, dt); else if (job is GlassesJob g) Fill(g, ref h, dt); else Build((TowerJob)job, ref h, dt);
                h.At = hand;
                return h;
            }
            if (e.Counting) return h;
            if ((think -= dt) <= 0f) { think = 0.5f; Choose(); }
            Go(ref h, dt);
            return h;
        }

        // ───────────────────────────── What to do next ─────────────────────────────

        bool Where(Kind k, int i, out Vector2 stand, out Vector2 look, out float near)
        {
            stand = look = default; near = 0.3f;
            switch (k)
            {
                case Kind.Child: stand = look = e.Children[i].At; near = 0.9f; return true;
                case Kind.Flame: look = e.Flames[i].At; stand = e.Flames[i].Stand; return !e.Flames[i].Lit && !e.Power;
                case Kind.Window:
                    var o = e.Flat.Openings[i]; look = o.Mid; stand = o.Mid + o.Normal * 0.9f;
                    if (i == Flat.WinParents) stand = new Vector2(5.15f, 8.55f);
                    return o.Open;
                case Kind.Wall: stand = Evening.WallStand; look = Evening.WallAt; return e.Wall > 0f;
                case Kind.Tub: stand = Evening.TubStand; look = Evening.TubAt; return e.Flood > 0f;
                case Kind.Spot: stand = HideJob.Stands[i]; look = HideJob.Spots[i]; return e.Job is HideJob;
            }
            return false;
        }

        void Choose()
        {
            float best = -10f; var k = Kind.None; int at = -1;
            void Offer(Kind what, int i, float value)
            {
                if (!Where(what, i, out var stand, out _, out _)) return;
                value -= 0.06f * Mathf.Min(20f, e.Flat.Walk(e.At, stand));
                if (what == kind && i == index) value += 0.15f;
                if (value > best) { best = value; k = what; at = i; }
            }
            if (e.Job is HideJob hide)
            {
                float most = -1f;
                for (int i = 0; i < hide.Belief.Length; i++) { float v = hide.Belief[i] / (e.Flat.Walk(e.At, HideJob.Stands[i]) + 2f); if (v > most) { most = v; at = i; } }
                // Once on the way to a place it goes there
                if (kind == Kind.Spot && index >= 0 && hide.Belief[index] > 0.6f * hide.Belief[at]) return;
                kind = Kind.Spot; index = at; return;
            }
            foreach (var c in e.Children)
            {
                float left = Mathf.Clamp01(c.Patience / c.Full);
                if (c.Doing == Doing.Ask && e.Job == null) Offer(Kind.Child, c.Index, 1.9f - left + (c.PromiseLeft > 0f ? 0.3f : 0f));
                if (c.Doing == Doing.Come && e.Job == null) Offer(Kind.Child, c.Index, 2.2f - left);
                if (c.Doing == Doing.Wait && c.Arrived && e.Job == null) Offer(Kind.Child, c.Index, 0.9f);
                if (c.Doing == Doing.Trouble) Offer(Kind.Child, c.Index, 1.5f);
            }
            int lit = 0; foreach (var f in e.Flames) if (f.Lit) lit++;
            if (!e.Power) for (int i = 0; i < e.Flames.Length; i++) if (lit < 6) Offer(Kind.Flame, i, lit < 5 ? 1.4f : 0.4f);
            for (int i = Flat.WinLiving; i <= Flat.WinBath; i++) Offer(Kind.Window, i, e.Power ? 0.6f : 1.6f + e.Flat.Openings[i].Speed * 0.01f);
            Offer(Kind.Wall, 0, 0.7f); Offer(Kind.Tub, 0, 0.8f);
            if (k == Kind.None)
            {
                // Nothing to do: keep company
                float low = 2f; foreach (var c in e.Children) if (c.Attention < low) { low = c.Attention; at = c.Index; }
                k = Kind.Child;
            }
            kind = k; index = at;
        }

        void Go(ref Hands h, float dt)
        {
            if (kind == Kind.None || !Where(kind, index, out var stand, out var look, out float near)) { think = 0f; return; }
            var t = e.Near();
            bool there = t.Kind == kind && t.Index == index && (kind != Kind.Child || Vector2.Distance(e.At, stand) < 1.2f);
            if (there)
            {
                h.Use = true; h.UseDown = e.Holding <= 0f;
                if (t.Hold <= 0f) think = 0f;
                return;
            }
            float d = Vector2.Distance(e.At, stand); bool arrived = d < near && (d < 0.4f || e.Flat.Sees(e.At, stand));
            var next = arrived ? look : d < 0.5f ? stand : e.Flat.Next(e.Flat.Field(stand), e.At);
            var way = next - e.At;
            float want = way.sqrMagnitude > 1e-4f ? Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg : e.Yaw;
            h.Yaw = Mathf.MoveTowardsAngle(e.Yaw, want, 200f * dt);
            float off = Mathf.Abs(Mathf.DeltaAngle(h.Yaw, want));
            if (!arrived && off < 60f) h.Move = new Vector2(0f, off < 25f ? 1f : 0.5f);
            if (t.Kind == Kind.Door && !e.Flat.Openings[t.Index].Open) { h.Use = h.UseDown = true; }
            // Against a corner: a step to the side
            stuck = h.Move.y > 0f && Vector2.Distance(e.At, was) < 0.01f ? stuck + dt : 0f; was = e.At;
            if (stuck > 0.6f) { h.Move = new Vector2(random.Next(2) * 2 - 1, -0.3f); if (stuck > 1f) stuck = 0f; }
        }

        // ───────────────────────────── The jobs at a table ─────────────────────────────

        bool Move(Vector2 to, float speed, float dt) { hand = Vector2.MoveTowards(hand, to, speed * dt); return (hand - to).sqrMagnitude < 1e-6f; }

        void Draw(WindowJob w, ref Hands h, float dt)
        {
            var lines = Picture.All[w.Asked].Lines;
            if (stroke >= lines.Length) { if ((wait += dt) > 0.6f) h.Use = h.UseDown = true; return; }
            var line = lines[stroke];
            if (point == 0)
            {
                if (Move(line[0], 1.2f, dt)) { point = 1; h.ActDown = h.Act = true; }
                return;
            }
            h.Act = true;
            noiseX = noiseX * 0.9f + Gauss() * 0.008f * 0.436f; noiseY = noiseY * 0.9f + Gauss() * 0.008f * 0.436f;
            var to = line[point] + new Vector2(noiseX, noiseY);
            if (Move(to, 0.55f, dt) && ++point >= line.Length) { point = 0; stroke++; }
        }

        void Fill(GlassesJob g, ref Hands h, float dt)
        {
            if (g.Now == GlassesJob.Part.Tune)
            {
                int glass = -1; for (int i = 0; i < GlassesJob.Count; i++) if (Mathf.Abs(g.Cents(i)) > 12f) { glass = i; break; }
                if (glass < 0) return;
                if (!Move(new Vector2(GlassesJob.At(glass), 0.5f), 1.2f, dt)) return;
                if (g.Cents(glass) > 0f) { h.Act = true; h.ActDown = !clicked; clicked = true; }
                else { h.Second = true; clicked = false; }
                return;
            }
            if (g.Now == GlassesJob.Part.Sing) { wait = 0.3f; clicked = false; stroke = -1; return; }
            if (stroke != g.Next)
            {
                stroke = g.Next; point = g.Tune[g.Next];
                if (random.NextDouble() < 0.03) point = (point + 1) % GlassesJob.Count;
            }
            if (clicked) { clicked = false; stroke = -1; wait = 0.42f; return; }
            if ((wait -= dt) > 0f) return;
            if (Move(new Vector2(GlassesJob.At(point), 0.5f), 2.5f, dt)) { h.Act = h.ActDown = true; clicked = true; }
        }

        static readonly string[] Order = { "dictionary", "frying pan", "shoe box", "biscuit tin", "toy drum", "flour jar", "cereal box" };

        void Aim(TowerJob t)
        {
            var pile = new List<Piece>(t.Pile); var p = plan; var was_ = p.At; float turn = p.Turn;
            var middle = TowerJob.Base;
            if (pile.Count > 0) { var sum = Vector2.zero; float kg = 0f; foreach (var q in pile) { sum += q.Centre * q.Kg; kg += q.Kg; } middle = sum / kg; }
            pile.Add(p);
            float best = -10f;
            for (int a = 0; a < 4; a++)
            {
                p.Turn = a * 90f;
                for (int x = -3; x <= 3; x++) for (int z = -3; z <= 3; z++)
                {
                    p.At = middle - Piece.Spin(p.Mass, p.Turn) + new Vector2(x, z) * 0.01f;
                    float m = pile.Count == 1 ? Statics.Inside(TowerJob.Base, p.Outline()) - (p.At - TowerJob.Base).magnitude : Statics.Weakest(pile).margin - 0.1f * new Vector2(x, z).magnitude * 0.01f;
                    if (m > best) { best = m; place = p.At; angle = p.Turn; }
                }
            }
            p.At = was_; p.Turn = turn;
            place += new Vector2(Gauss(), Gauss()) * 0.006f;
        }

        void Build(TowerJob t, ref Hands h, float dt)
        {
            if (t.FallFrom >= 0) { plan = null; wait = 0.5f; return; }
            if (t.High >= Rules.Goal - 1e-4f && t.Held == null) return;
            if (t.Held == null)
            {
                plan = null; foreach (var name in Order) { plan = t.Free.Find(p => p.Name == name); if (plan != null) break; }
                if (plan == null) return;
                if (!Move(TowerJob.Screen(plan.At), 1.2f, dt)) { wait = 0.25f; return; }
                if ((wait -= dt) > 0f) return;
                h.ActDown = h.Act = true; wait = 0.25f; point = 0;
                return;
            }
            if (plan != t.Held || point == 0) { plan = t.Held; Aim(t); point = 1; h.Wheel = Mathf.Round(Mathf.DeltaAngle(plan.Turn, angle) / 15f); }
            if (!Move(TowerJob.Screen(place), 0.9f, dt)) { wait = 0.3f; return; }
            if ((wait -= dt) > 0f) return;
            h.ActDown = h.Act = true; wait = 0.3f; point = 0;
        }
    }
}
