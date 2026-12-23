// Miguel Rodríguez Gallego
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using Prototypes.Shared;

namespace Prototypes.RainySunday
{
    public partial class RainySundayDemo
    {
        static readonly Color Ink = new Color(0.07f, 0.08f, 0.12f, 0.8f), White = Color.white, Soft = new Color(0.8f, 0.84f, 0.92f), Gold = new Color(1f, 0.82f, 0.35f), Good = new Color(0.5f, 0.9f, 0.55f), Bad = new Color(1f, 0.45f, 0.38f), Sky = new Color(0.5f, 0.82f, 1f);
        static readonly Color Halo = new Color(0.45f, 0.49f, 0.6f, 0.92f);
        static readonly Color[] KidColor = { new Color(0.93f, 0.73f, 0.23f), new Color(0.88f, 0.37f, 0.33f), new Color(0.25f, 0.7f, 0.66f) };
        static readonly Color[] KidSkin = { new Color32(244, 195, 160, 255), new Color32(201, 143, 104, 255), new Color32(240, 188, 156, 255) }, KidHair = { new Color32(185, 101, 43, 255), new Color32(58, 36, 28, 255), new Color32(132, 66, 36, 255) };
        Texture2D disc, rounded, star; GUIStyle words, slab; float s;
        readonly List<Rect> taken = new List<Rect>();

        static string F(float v, string format) => v.ToString(format, CultureInfo.InvariantCulture);

        Texture2D Picture_(int size, System.Func<float, float, float> inside)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp }; made.Add(t);
            var c = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float a = 0f; for (int i = 0; i < 9; i++) a += inside((x + (i % 3 + 0.5f) / 3f) / size * 2f - 1f, (y + (i / 3 + 0.5f) / 3f) / size * 2f - 1f) > 0f ? 1f / 9f : 0f;
                    c[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            t.SetPixels(c); t.Apply(); return t;
        }

        void Textures()
        {
            if (disc != null) return;
            disc = Picture_(64, (x, y) => 0.98f - Mathf.Sqrt(x * x + y * y));
            rounded = Picture_(32, (x, y) => { float dx = Mathf.Max(0f, Mathf.Abs(x) - 0.45f), dy = Mathf.Max(0f, Mathf.Abs(y) - 0.45f); return 0.55f - Mathf.Sqrt(dx * dx + dy * dy); });
            star = Picture_(64, (x, y) => Edge_(Mathf.Atan2(x, y)) - Mathf.Sqrt(x * x + y * y));
        }

        static float Edge_(float a)
        {
            float k = Mathf.Abs(Mathf.Repeat(a + Mathf.PI * 0.2f, Mathf.PI * 0.4f) - Mathf.PI * 0.2f);
            // The edge from a tip at 1 to the notch at 0.45, 36 degrees on
            float c = Mathf.PI * 0.2f, inner = 0.45f;
            return inner * Mathf.Sin(c) / (Mathf.Sin(k) * (1f - inner * Mathf.Cos(c)) + Mathf.Cos(k) * inner * Mathf.Sin(c));
        }

        void Fill(Rect r, Color c) { var old = GUI.color; GUI.color = c; GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = old; }
        void Disc(float x, float y, float rx, float ry, Color c) { var old = GUI.color; GUI.color = c; GUI.DrawTexture(new Rect(x - rx, y - ry, rx * 2f, ry * 2f), disc); GUI.color = old; }
        void Disc(float x, float y, float r, Color c) => Disc(x, y, r, r, c);
        void Box(Rect r, Color c) { slab.normal.background = rounded; var old = GUI.color; GUI.color = c; GUI.Label(r, GUIContent.none, slab); GUI.color = old; }

        void Segment(Vector2 a, Vector2 b, float wide, Color c)
        {
            var old = GUI.matrix; var d = b - a;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, a);
            Fill(new Rect(a.x, a.y - wide / 2f, d.magnitude, wide), c);
            GUI.matrix = old; Disc(b.x, b.y, wide / 2f, c); Disc(a.x, a.y, wide / 2f, c);
        }

        float Wide(string text, int size) { words.fontSize = Mathf.RoundToInt(size * s); words.wordWrap = false; return words.CalcSize(new GUIContent(text)).x; }

        /// <summary> Text centred on x, or from x with <paramref name="left"/>, with a shadow behind </summary>
        void Write(float x, float y, string text, Color c, int size = 18, bool left = false, bool shadow = true)
        {
            float w = Wide(text, size) + 8f * s, h = size * 1.5f * s; var r = new Rect(left ? x : x - w / 2f, y, w, h);
            words.alignment = left ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter;
            if (shadow) { words.normal.textColor = new Color(0f, 0f, 0f, c.a * 0.7f); GUI.Label(new Rect(r.x + 1.5f * s, r.y + 1.5f * s, r.width, r.height), text, words); }
            words.normal.textColor = c; GUI.Label(r, text, words);
        }

        void Plate(float cx, float y, string text, Color c, int size = 18)
        {
            float w = Wide(text, size) + 28f * s;
            Box(new Rect(cx - w / 2f, y - 4f * s, w, size * 1.5f * s + 8f * s), Ink); Write(cx, y, text, c, size, false, false);
        }

        void Face_(int i, float x, float y, float r, float mood)
        {
            var hair = Color.Lerp(KidHair[i], new Color(0.95f, 0.6f, 0.4f), 0.2f); var skin = Color.Lerp(KidSkin[i], White, 0.16f);
            Disc(x, y - r * 0.08f, r * 0.98f, hair);
            if (i == 1) { Disc(x - r * 0.92f, y + r * 0.45f, r * 0.28f, hair); Disc(x + r * 0.92f, y + r * 0.45f, r * 0.28f, hair); }
            if (i == 2) Fill(new Rect(x - r * 0.95f, y, r * 1.9f, r * 0.75f), hair);
            Disc(x, y + r * 0.14f, r * 0.74f, r * 0.72f, skin);
            if (i == 0) Disc(x + r * 0.2f, y - r * 1.02f, r * 0.2f, hair);
            foreach (int k in new[] { -1, 1 }) { Disc(x + k * r * 0.28f, y + r * 0.1f, r * 0.14f, r * 0.17f, new Color(0.12f, 0.09f, 0.08f)); Disc(x + k * r * 0.24f, y + r * 0.04f, r * 0.05f, White); Disc(x + k * r * 0.47f, y + r * 0.33f, r * 0.12f, r * 0.08f, new Color(0.95f, 0.45f, 0.42f, 0.55f)); }
            for (int k = -3; k < 3; k++) { Vector2 P(float u) => new Vector2(x + u * r * 0.26f, y + r * 0.46f + Mathf.Clamp(mood * 1.6f, -1f, 1f) * r * 0.12f * (1f - u * u)); Segment(P(k / 3f), P((k + 1) / 3f), r * 0.07f, new Color(0.45f, 0.13f, 0.14f)); }
        }

        void Icon(Task t, float x, float y, float r)
        {
            var c = White;
            switch (t)
            {
                case Task.Window: Segment(new Vector2(x - r * 0.6f, y + r * 0.6f), new Vector2(x + r * 0.45f, y - r * 0.45f), r * 0.32f, Gold); Disc(x + r * 0.55f, y - r * 0.55f, r * 0.16f, Bad); Disc(x - r * 0.66f, y + r * 0.66f, r * 0.1f, c); break;
                case Task.Glasses: Segment(new Vector2(x - r * 0.45f, y - r * 0.6f), new Vector2(x - r * 0.3f, y + r * 0.6f), r * 0.13f, c); Segment(new Vector2(x + r * 0.45f, y - r * 0.6f), new Vector2(x + r * 0.3f, y + r * 0.6f), r * 0.13f, c); Fill(new Rect(x - r * 0.3f, y, r * 0.6f, r * 0.58f), Sky); Segment(new Vector2(x - r * 0.3f, y + r * 0.6f), new Vector2(x + r * 0.3f, y + r * 0.6f), r * 0.13f, c); break;
                case Task.Tower: Fill(new Rect(x - r * 0.7f, y + r * 0.3f, r * 1.4f, r * 0.34f), Bad); Fill(new Rect(x - r * 0.45f, y - r * 0.12f, r * 0.9f, r * 0.34f), Sky); Fill(new Rect(x - r * 0.25f, y - r * 0.56f, r * 0.55f, r * 0.34f), Gold); break;
                case Task.Lights: Fill(new Rect(x - r * 0.35f, y + r * 0.05f, r * 0.7f, r * 0.62f), c); Disc(x, y - r * 0.32f, r * 0.24f, r * 0.38f, Gold); Disc(x, y - r * 0.22f, r * 0.12f, r * 0.2f, Bad); break;
                default: Disc(x, y, r * 0.75f, r * 0.46f, c); Disc(x, y, r * 0.3f, new Color(0.2f, 0.35f, 0.55f)); Disc(x + r * 0.08f, y - r * 0.08f, r * 0.08f, c); break;
            }
        }

        void Draw_(IList<List<Vector2>> lines, Rect r, float wide, Color c) { foreach (var l in lines) for (int i = 1; i < l.Count; i++) Segment(new Vector2(r.x + l[i - 1].x * r.width, r.yMax - l[i - 1].y * r.height), new Vector2(r.x + l[i].x * r.width, r.yMax - l[i].y * r.height), wide, c); }

        // ───────────────────────────── The screen ─────────────────────────────

        void OnGUI()
        {
            s = OverlayScale.Current;
            if (!noPanel) { PanelGUI.Begin(); Panel_(); PanelGUI.End(); }
            if (words == null) { GUI.skin = LabSkin.Get(s); words = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, padding = new RectOffset(0, 0, 0, 0), clipping = TextClipping.Overflow }; slab = new GUIStyle { border = new RectOffset(11, 11, 11, 11) }; }
            Textures(); taken.Clear();
            float left = PanelGUI.LeftInset, right = Screen.width - (noPanel ? 0f : PanelGUI.ScreenWidth), cx = (left + right) / 2f, h = Screen.height;
            if (face >= 0) return;
            if (e.Over) { Sheet(cx, right - left); return; }

            if (e.Counting)
            {
                var hide = (HideJob)e.Job;
                Fill(new Rect(0f, 0f, right + 40f * s, h), new Color(0.03f, 0.02f, 0.02f, 0.94f));
                Write(cx, h * 0.33f, Mathf.Clamp(1 + (int)hide.Time, 1, 6).ToString(), Gold, 96);
                Write(cx, h * 0.55f, "Eyes shut, facing the front door. " + e.Children[hide.For].Name + " is hiding.", Soft, 20);
                return;
            }

            // Clock
            string clock_ = Letter.Clock(e.Clock);
            Box(new Rect(cx - 76f * s, 12f * s, 152f * s, 58f * s), Ink); Write(cx, 14f * s, clock_, White, 26, false, false);
            Write(cx, 48f * s, e.Power ? "Back at 18:00" : "Power cut", e.Power ? Soft : Gold, 13, false, false);

            Children_(left, right);
            Speech(left, right);
            var job = e.Job;
            if (job != null) JobHud(job, left, right, cx, h);

            // What E would do
            var t = e.Near();
            float low = h - 92f * s;
            if (t.Kind != Kind.None)
            {
                Plate(cx, low, t.Prompt, White, 20);
                if (e.Holding > 0f) { Fill(new Rect(cx - 90f * s, low + 40f * s, 180f * s, 8f * s), Ink); Fill(new Rect(cx - 90f * s, low + 40f * s, 180f * s * Mathf.Clamp01(e.Holding), 8f * s), Gold); }
            }
            if ((job == null || !job.Seated) && t.Kind == Kind.None) Disc(cx, h / 2f, 3f * s, new Color(1f, 1f, 1f, 0.7f));
            string hint = bot ? "Autopilot  ·  P: take over" : !mouse ? "Click to take the mouse  ·  Tab gives it back" : job == null ? "WASD walk  ·  Shift hurry  ·  E use  ·  Q in a minute  ·  F praise  ·  V air"
                : job is WindowJob ? "Left button: draw  ·  Right: wipe all  ·  E: done  ·  X: leave" : job is GlassesJob ? "Click: tap  ·  Hold: pour  ·  Right: sip  ·  Wheel: drop by drop  ·  X: leave"
                : job is TowerJob ? "Click: take and put  ·  Wheel: turn  ·  Right: put back  ·  X: leave" : job is LightsJob ? "Hold E at a candle  ·  Shut windows to stop the draught  ·  X: leave" : "Listen  ·  Hold E to look  ·  X: give up";
            Write(cx, h - 34f * s, hint, Soft, 15);
            if (e.Time < 14f && job == null) Plate(cx, h * 0.2f, "Rainy Sunday. Nobody needs you yet: have a look around.", White, 18);
            if (!e.Power && job == null && e.Time < Rules.PowerOff + 9f) Plate(cx, h * 0.2f, "The lights are out. Hold E by a candle to light it.", Gold, 18);
        }

        void Children_(float left, float right)
        {
            float x = left + 56f * s;
            for (int i = 0; i < 3; i++)
            {
                var c = e.Children[i]; float y = (58f + i * 114f) * s, r = 30f * s;
                Disc(x, y, r + 11f * s, Halo);
                var ring = c.Attention > c.Temper.AsksBelow + 0.15f ? Good : c.Attention > c.Temper.AsksBelow - 0.1f ? Gold : Bad;
                for (int k = 0; k < 40; k++) { float a = k / 40f * Mathf.PI * 2f; Disc(x + Mathf.Sin(a) * (r + 6f * s), y - Mathf.Cos(a) * (r + 6f * s), 2.8f * s, k < c.Attention * 40f ? ring : new Color(1f, 1f, 1f, 0.12f)); }
                Face_(i, x, y, r, c.Fear > 0.6f ? -1f : c.Mood);
                Plate(x, y + r + 17f * s, c.Name, Color.Lerp(KidColor[i], White, 0.7f), 15);
                bool wants = c.Doing == Doing.Ask || c.Doing == Doing.Come || c.Doing == Doing.Wait;
                string state = c.Doing == Doing.Trouble ? "up to something" : c.Doing == Doing.Afraid ? "scared" : c.Doing == Doing.Come ? "waiting for you" : c.Doing == Doing.Ask ? "wants you" : "";
                if (wants)
                {
                    float ix = x + 68f * s; Disc(ix, y, 23f * s, Ink); Icon(c.Wants, ix, y, 17f * s);
                    float left_ = Mathf.Clamp01((c.Doing == Doing.Wait ? c.Waiting / 15f : c.Patience / c.Full));
                    Fill(new Rect(ix - 20f * s, y + 27f * s, 40f * s, 5f * s), Ink); Fill(new Rect(ix - 20f * s, y + 27f * s, 40f * s * left_, 5f * s), left_ > 0.4f ? Good : Bad);
                }
                if (state != "") Write(x + (wants ? 98f : 46f) * s, y - 10f * s, state, c.Doing == Doing.Trouble || c.Doing == Doing.Afraid ? Bad : White, 14, true);
                if (c.PromiseLeft > 0f) Write(x + 98f * s, y + 9f * s, "promised " + Mathf.CeilToInt(c.PromiseLeft) + " s", Gold, 13, true);

                // Where they are, when they call from out of sight
                if (!(c.Doing == Doing.Ask || c.Doing == Doing.Trouble || c.Doing == Doing.Afraid) || e.Job != null && e.Job.Seated) continue;
                var v = cam.WorldToViewportPoint(new Vector3(c.At.x, 0.9f, c.At.y));
                if (v.z > 0f && v.x > 0.1f && v.x < 0.7f && v.y > 0.05f && v.y < 0.95f) continue;
                var local = cam.transform.InverseTransformPoint(new Vector3(c.At.x, 0.9f, c.At.y));
                float side = local.x >= 0f ? 1f : -1f, px = side > 0f ? right - 46f * s : left + 46f * s, py = Screen.height * 0.5f + (i - 1) * 74f * s;
                Disc(px, py, 26f * s, Halo); Face_(i, px, py, 19f * s, c.Mood);
                Segment(new Vector2(px + side * 30f * s, py - 9f * s), new Vector2(px + side * 40f * s, py), 4f * s, KidColor[i]); Segment(new Vector2(px + side * 40f * s, py), new Vector2(px + side * 30f * s, py + 9f * s), 4f * s, KidColor[i]);
            }
        }

        void Speech(float left, float right)
        {
            for (int i = 0; i < 3; i++)
            {
                var c = e.Children[i]; if (c.SaysFor <= 0f || c.Says == "") continue;
                var v = cam.WorldToScreenPoint(kids[i].Face + Vector3.up * (kids[i].HeadRadius * 1.7f));
                if (v.z <= 0.1f || v.x < left - 60f * s || v.x > right + 60f * s || v.y < 0f) continue;
                float w = Wide(c.Says, 17) + 30f * s, x = Mathf.Clamp(v.x, Mathf.Min(left + w / 2f + 190f * s, right - w / 2f), right - w / 2f - 8f * s), y = Mathf.Clamp(Screen.height - v.y - 34f * s, 90f * s, Screen.height - 170f * s);
                var r = new Rect(x - w / 2f, y, w, 34f * s);
                for (int k = 0; k < 4; k++) foreach (var o in taken) if (o.Overlaps(r)) r.y = o.yMax + 4f * s;
                taken.Add(r);
                Box(r, new Color(0.98f, 0.96f, 0.9f, 0.95f)); Fill(new Rect(r.x + 14f * s, r.yMax - 4f * s, w - 28f * s, 3f * s), KidColor[i]);
                Write(r.center.x, r.y + 4f * s, c.Says, new Color(0.12f, 0.1f, 0.14f), 17, false, false);
            }
        }

        void JobHud(Job job, float left, float right, float cx, float h)
        {
            string who = e.Children[job.For].Name;
            if (job is WindowJob w)
            {
                // The card with what was asked for
                var card = new Rect(left + 24f * s, h - 320f * s, 200f * s, 236f * s);
                Box(card, new Color(0.97f, 0.95f, 0.89f));
                Write(card.center.x, card.y + 10f * s, who + " asks: a " + Picture.All[w.Asked].Name, Color.black, 16, false, false);
                Draw_(Strokes.Of(Picture.All[w.Asked]), new Rect(card.x + 20f * s, card.y + 44f * s, 160f * s, 160f * s), 4f * s, KidColor[job.For]);
                Bar(cx, h - 100f * s, "How like it is", w.Score, w.Score > 0.5f ? Good : Gold);
            }
            else if (job is GlassesJob g)
            {
                Plate(cx, 90f * s, g.Now == GlassesJob.Part.Tune ? who + ": tune the glasses, tall note to low" : g.Now == GlassesJob.Part.Sing ? "Listen" : "Your turn: " + g.Next + " of " + g.Tune.Length, White, 18);
                for (int i = 0; i < 5; i++)
                {
                    var v = cam.WorldToScreenPoint(glasses[i].position + Vector3.up * 0.28f); float x = v.x, y = h - v.y - 36f * s;
                    float cents = g.Cents(i); bool ok = Mathf.Abs(cents) <= Rules.Tuned;
                    Box(new Rect(x - 34f * s, y - 8f * s, 68f * s, 40f * s), Ink);
                    Fill(new Rect(x - 26f * s, y + 6f * s, 52f * s, 2f * s), new Color(1f, 1f, 1f, 0.3f)); Fill(new Rect(x - 1f, y - 1f * s, 2f, 16f * s), Good);
                    float off = Mathf.Clamp(cents / 300f, -1f, 1f) * 26f * s; Disc(x + off, y + 7f * s, 6f * s, ok ? Good : Gold);
                    Write(x, y + 15f * s, ok ? "in tune" : cents > 0f ? "add water" : "too full", ok ? Good : Soft, 11, false, false);
                    if (i == g.Pointed && g.Now != GlassesJob.Part.Sing) Fill(new Rect(x - 16f * s, y + 36f * s, 32f * s, 4f * s), White);
                }
            }
            else if (job is TowerJob t)
            {
                Plate(cx, 90f * s, who + ": a lookout " + F(Rules.Goal * 100f, "0") + " cm high for Mr Penguin", White, 18);
                float x = left + 190f * s, y0 = h - 110f * s, tall = 300f * s;
                Box(new Rect(x - 70f * s, y0 - tall - 42f * s, 140f * s, tall + 82f * s), Ink);
                Fill(new Rect(x - 36f * s, y0 - tall, 10f * s, tall), new Color(1f, 1f, 1f, 0.15f)); float up = Mathf.Clamp01(t.High / 0.75f); Fill(new Rect(x - 36f * s, y0 - tall * up, 10f * s, tall * up), Sky);
                float goal = y0 - tall * Rules.Goal / 0.75f; Fill(new Rect(x - 44f * s, goal, 26f * s, 3f * s), Gold);
                Write(x - 31f * s, y0 - tall - 34f * s, F(t.High * 100f, "0") + " cm", White, 14, false, false); Write(x - 31f * s, y0 + 8f * s, "height", Soft, 12, false, false);
                float m = Mathf.Clamp01(t.Margin / 0.08f); var mc = t.Margin > 0.035f ? Good : t.Margin > 0.012f ? Gold : Bad;
                Fill(new Rect(x + 26f * s, y0 - tall, 10f * s, tall), new Color(1f, 1f, 1f, 0.15f)); if (t.Pile.Count > 0) Fill(new Rect(x + 26f * s, y0 - tall * m, 10f * s, tall * m), mc);
                Write(x + 31f * s, y0 - tall - 34f * s, t.Pile.Count > 0 ? F(Mathf.Max(0f, t.Margin) * 100f, "0.0") + " cm" : "-", mc, 14, false, false); Write(x + 31f * s, y0 + 8f * s, "margin", Soft, 12, false, false);
                if (t.Held != null) Plate(cx, h - 134f * s, t.CanDrop ? t.Held.Name : t.Held.Name + ": not over the pile", t.CanDrop ? Good : Bad, 16);
            }
            else if (job is LightsJob l) Plate(cx, 90f * s, "Candles lit: " + l.Lit + " of 5" + (l.Blown > 0 ? "  ·  blown out " + l.Blown : ""), Gold, 18);
            else if (job is HideJob hide)
            {
                Plate(cx, 90f * s, "Where is " + who + "?  ·  looks " + hide.Looks, White, 18);
                if (hide.Told > 0f) Plate(cx, 130f * s, "hee hee", Gold, 16);
            }
        }

        void Bar(float cx, float y, string label, float value, Color c)
        {
            Box(new Rect(cx - 130f * s, y - 8f * s, 260f * s, 44f * s), Ink);
            Write(cx, y - 5f * s, label, Soft, 13, false, false);
            Fill(new Rect(cx - 110f * s, y + 20f * s, 220f * s, 8f * s), new Color(1f, 1f, 1f, 0.15f)); Fill(new Rect(cx - 110f * s, y + 20f * s, 220f * s * Mathf.Clamp01(value), 8f * s), c);
        }

        // ───────────────────────────── The letter ─────────────────────────────

        /// <summary> The letter, on a sheet as tall as what is written on it, in writing as big as fits </summary>
        void Sheet(float cx, float free)
        {
            float h = Screen.height, w = Mathf.Min(860f * s, free - 30f * s), wide = w - 88f * s;
            Fill(new Rect(0f, 0f, Screen.width, h), new Color(0.02f, 0.03f, 0.06f, 0.6f));
            if (letter == null) return;
            var ink = new Color(0.13f, 0.14f, 0.28f); var report = e.Judge();
            words.fontStyle = FontStyle.Normal;

            // Measured first, with every line there, so the sheet does not grow while it is read
            float size = 30f, body = 0f, gap = 0f, foot = 196f * s;
            var heights = new float[letter.Count];
            for (; ; size -= 1f)
            {
                words.fontSize = Mathf.RoundToInt(size * s); words.wordWrap = true; gap = size * 0.85f * s; body = 0f;
                for (int i = 0; i < letter.Count; i++)
                {
                    bool child = letter[i].Child >= 0;
                    heights[i] = words.CalcHeight(new GUIContent(letter[i].Text), wide - (child ? 66f * s : 0f));
                    body += Mathf.Max(heights[i], child ? 44f * s : 0f) + gap;
                }
                body += size * 1.5f * s;
                if (32f * s + body + foot <= h - 32f * s || size <= 15f) break;
            }
            float tall = 32f * s + body + foot;
            var sheet = new Rect(cx - w / 2f, (h - tall) / 2f, w, tall);
            Box(new Rect(sheet.x + 8f * s, sheet.y + 10f * s, sheet.width, sheet.height), new Color(0f, 0f, 0f, 0.35f)); Box(sheet, new Color(0.97f, 0.945f, 0.875f));

            float y = sheet.y + 32f * s, x = sheet.x + 44f * s; int shown = Mathf.Min(letter.Count, (int)(letterAge / 0.8f) + 1); string tip = null;
            for (int i = 0; i < shown; i++)
            {
                var line = letter[i];
                float indent = line.Child >= 0 ? 66f * s : 0f, high = heights[i];
                var r = new Rect(x + indent, y, wide - indent, high);
                if (line.Child >= 0) Face_(line.Child, x + 24f * s, y + 20f * s, 23f * s, e.Children[line.Child].Mood);
                if (new Rect(x, y - 4f * s, wide, high + 8f * s).Contains(UnityEngine.Event.current.mousePosition))
                {
                    Fill(new Rect(x - 8f * s, y - 3f * s, wide + 16f * s, high + 6f * s), new Color(1f, 0.85f, 0.3f, 0.25f));
                    var times = new List<string>(); foreach (int k in line.From) { string at = Letter.Clock(960f + e.Log[k].Time / Rules.Evening * 120f); if (!times.Contains(at) && times.Count < 6) times.Add(at); }
                    tip = "It happened at " + string.Join(", ", times);
                }
                words.fontSize = Mathf.RoundToInt(size * s); words.wordWrap = true; words.alignment = TextAnchor.UpperLeft; words.normal.textColor = ink;
                GUI.Label(r, line.Text, words);
                y += Mathf.Max(high, line.Child >= 0 ? 44f * s : 0f) + gap;
            }
            words.fontStyle = FontStyle.Bold; words.wordWrap = false;
            if (shown >= letter.Count)
            {
                int sign = Mathf.RoundToInt(size);
                Write(sheet.xMax - 52f * s - Wide("Nilo, Vera and Iris", sign), y, "Nilo, Vera and Iris", ink, sign, true, false);
                y = sheet.yMax - 160f * s;
                Fill(new Rect(x, y - 8f * s, wide, 1.5f * s), new Color(ink.r, ink.g, ink.b, 0.25f));
                for (int i = 0; i < 5; i++) { var old = GUI.color; GUI.color = i < report.Stars ? new Color(0.95f, 0.68f, 0.12f) : new Color(0f, 0f, 0f, 0.14f); GUI.DrawTexture(new Rect(cx + (i - 2.5f) * 46f * s, y, 42f * s, 42f * s), star); GUI.color = old; }
                Write(cx, y + 46f * s, F(report.Score, "0") + " of 100", ink, 26, false, false);
                Write(cx, y + 84f * s, "children " + F(report.Care * 55f, "0") + " of 55   \u00b7   games " + F(report.Done * 25f, "0") + " of 25   \u00b7   house " + F(report.House * 20f, "0") + " of 20", ink, 18, false, false);
            }
            Write(cx, sheet.yMax - 40f * s, tip ?? (bot ? "Next Sunday soon" : "R: this Sunday again  \u00b7  N: another  \u00b7  hover a line to see when"), tip != null ? new Color(0.6f, 0.35f, 0f) : new Color(0.35f, 0.33f, 0.4f), 17, false, false);
        }

        void Panel_()
        {
            PanelGUI.Title("Rainy Sunday", "Three children, one you, until six");
            bool auto = PanelGUI.Toggle("Autopilot (P)", bot); if (auto != bot) { bot = auto; sitter = new Sitter(e, seed); if (bot) Mouse(false); else yaw = e.Yaw; }
            sound = PanelGUI.Toggle("Sound", sound);
            showAir = PanelGUI.Toggle("Show the air (V)", showAir);
            if (PanelGUI.Button("Again (R)")) Enter(seed);
            if (PanelGUI.Button("Another Sunday (N)")) Enter(seed + 1);
            PanelGUI.Header("Air, wind " + F(e.Air.Wind, "0.0") + " m/s");
            foreach (var o in e.Flat.Openings)
            {
                if (!o.Window) continue;
                PanelGUI.Value(char.ToUpperInvariant(o.Name[0]) + o.Name.Substring(1), (o.Open ? "open  " : "shut  ") + F(Mathf.Abs(o.Flow) * 1000f, "0") + " L/s", o.Open ? Sky : (Color?)null);
            }
            PanelGUI.Muted("One open window does nothing. Two on opposite sides do.");
            var r = e.Judge();
            PanelGUI.Header("The afternoon");
            PanelGUI.Value("Children", F(r.Care * 55f, "0") + " / 55"); PanelGUI.Value("Games", F(r.Done * 25f, "0") + " / 25"); PanelGUI.Value("House", F(r.House * 20f, "0") + " / 20");
            PanelGUI.Value("Games finished", r.Finished.ToString());
            PanelGUI.Muted(F(fps, "0") + " frames a second");
        }
    }
}
