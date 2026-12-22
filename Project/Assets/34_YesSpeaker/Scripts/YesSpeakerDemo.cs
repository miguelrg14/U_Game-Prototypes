// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Prototypes.Shared;

namespace Prototypes.YesSpeaker
{
    /// <summary> One question a day, two answers, and a city on the back of a beast that has to live with them </summary>
    [DemoScene("YS_YesSpeaker")]
    public class YesSpeakerDemo : MonoBehaviour
    {
        struct Words { public Vector2 At, Size; public string Text; public float Tall; public Color Ink; public TextAnchor Anchor; public bool Bold; }

        static Color C(byte r, byte g, byte b, byte a = 255) => ((Color)new Color32(r, g, b, a)).linear;
        static Color Faded(Color c, float a) { c.a = a; return c; }

        static readonly Color Paper = C(243, 232, 208), Ink = C(48, 40, 48), Gold = C(240, 190, 90), Red = C(214, 84, 70), Green = C(112, 176, 96), Night = C(22, 22, 34);
        static readonly Color[] Tints = { C(150, 128, 178), C(226, 178, 86), C(214, 108, 88), C(112, 168, 164) };
        static readonly string[] MeasureNames = { "Beast", "Grain", "People", "Coin" };
        static readonly string[] MindNames = { "A coin", "Pleaser", "Careful", "Curious" };
        // Sky above, sky below, far hills, near hills, ground
        static readonly Color[][] Lands =
        {
            new[] { C(112, 168, 176), C(238, 214, 168), C(110, 146, 138), C(66, 108, 92), C(52, 82, 66) },
            new[] { C(104, 158, 190), C(250, 218, 164), C(222, 176, 126), C(206, 150, 100), C(184, 126, 82) },
            new[] { C(92, 104, 128), C(196, 184, 162), C(102, 112, 112), C(76, 90, 82), C(58, 72, 62) },
            new[] { C(108, 134, 178), C(232, 222, 226), C(170, 184, 206), C(206, 216, 230), C(226, 232, 240) },
        };

        readonly List<Words> words = new List<Words>();
        readonly List<Vector3> points = new List<Vector3>();
        readonly float[] shown = { 50f, 50f, 50f, 50f }, flash = new float[4], flashTo = new float[4];
        readonly Color[] land = new Color[5];
        City city;
        Deck deck;
        Census[] census;
        System.Random random = new System.Random(5);
        ShapeBatch shapes;
        Synth sounds;
        Camera cam;
        Vector2 mouse;
        int seed = 1, best, wasStep;
        Mind mind = Mind.Curious;
        bool autopilot, still;
        float half = 5f, lean, wantLean, gone, turn, walked, wait, pace = 1.6f, homes = 9f, endAge;
        Card leaving;
        bool wentRight, wasRight, wasLeaning;

        void Awake()
        {
            shapes = new ShapeBatch();
            sounds = Sounds.Create(gameObject);
            cam = Camera.main;
            if (cam != null)
            {
                cam.orthographic = true;
                cam.orthographicSize = 5f;
                cam.transform.SetPositionAndRotation(new Vector3(0f, 0f, -10f), Quaternion.identity);
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color32(22, 22, 34, 255);
                if (cam.GetComponent<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();
            }
            deck = Deck.Read(Resources.Load<TextAsset>("YesSpeaker-Story").text);
            // -ysSeed N, -ysDays N, -ysLean -1|1, -ysEnd, -ysLand N, -ysCensus: for pictures
            var args = Environment.GetCommandLineArgs();
            int Number(string flag, int other) { int at = Array.IndexOf(args, flag); return at >= 0 && at + 1 < args.Length && int.TryParse(args[at + 1], out int n) ? n : other; }
            seed = Number("-ysSeed", 1);
            autopilot = Array.IndexOf(args, "-ysBot") >= 0;
            Restart();
            int days = Number("-ysDays", 0);
            bool toEnd = Array.IndexOf(args, "-ysEnd") >= 0;
            for (int i = 0; i < 4000 && (days > 0 && city.Total < days || toEnd && city.Ending == null); i++)
            {
                if (city.Ending != null) city.Begin();
                city.Say(Minds.Choose(city, mind, random));
            }
            if (city.Ending != null && !toEnd) city.Begin();
            int to = Number("-ysLand", -1);
            if (to >= 0) city.Land = (Land)(to % 4);
            wantLean = Number("-ysLean", 0);
            still = days > 0 || toEnd;
            if (Array.IndexOf(args, "-ysCensus") >= 0) StartCensus();
            Settle();
        }

        void OnDestroy()
        {
            shapes?.Dispose();
            sounds?.Dispose();
        }

        void Restart()
        {
            city = new City(deck, seed);
            Settle();
        }

        void Settle()
        {
            for (int m = 0; m < 4; m++) shown[m] = city.Measures[m];
            for (int k = 0; k < 5; k++) land[k] = Lands[(int)city.Land][k];
            homes = 5f + city.Measures[(int)Measure.People] * 0.13f;
            turn = 1f;
            gone = 1f;
            lean = 0f;
        }

        void StartCensus()
        {
            census = new Census[4];
            for (int m = 0; m < 4; m++) census[m] = new Census(deck, (Mind)m, 120);
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            mouse = cam != null ? (Vector2)cam.ScreenToWorldPoint(LabInput.MousePosition) : Vector2.zero;
            bool free = !LabInput.MouseOverPanel;
            if (LabInput.KeyDown(Key.P)) autopilot = !autopilot;
            if (LabInput.KeyDown(Key.N)) { seed++; Restart(); }
            bool left = LabInput.KeyDown(Key.A) || LabInput.KeyDown(Key.LeftArrow), right = LabInput.KeyDown(Key.D) || LabInput.KeyDown(Key.RightArrow);
            if (left || right || LabInput.LeftDown && free) still = false;

            if (city.Ending != null)
            {
                endAge += dt;
                if (endAge > 0.8f && (LabInput.LeftDown && free || left || right || LabInput.KeyDown(Key.Space)) || autopilot && endAge > pace * 2.5f)
                {
                    city.Begin();
                    turn = 0f;
                    sounds.Play("card", 0.5f);
                }
            }
            else if (autopilot)
            {
                wait += dt;
                bool to = Minds.Choose(city, mind, new System.Random(city.Total * 31 + seed));
                wantLean = wait > pace * 0.35f ? to ? 1f : -1f : 0f;
                if (wait > pace) Answer(to);
            }
            else if (!still)
            {
                // The card follows the hand; far enough to one side, that is the answer
                float x = free && Mathf.Abs(mouse.y - 0.9f) < 2.6f ? mouse.x : 0f;
                wantLean = Mathf.Abs(x) < 0.35f ? 0f : Mathf.Clamp(x / 1.9f, -1f, 1f);
                if (turn >= 0.9f)
                {
                    if (left || right) Answer(right);
                    else if (LabInput.LeftDown && free && Mathf.Abs(wantLean) > 0.35f) Answer(wantLean > 0f);
                }
            }
            bool leaning = Mathf.Abs(wantLean) > 0.35f;
            if (leaning && (!wasLeaning || wasRight != wantLean > 0f)) sounds.Play("lean", 0.35f, wantLean * 0.4f);
            wasLeaning = leaning;
            wasRight = wantLean > 0f;

            lean = Mathf.Lerp(lean, wantLean, 1f - Mathf.Exp(-dt * 13f));
            turn = Mathf.MoveTowards(turn, 1f, dt * 3.2f);
            gone = Mathf.MoveTowards(gone, 1f, dt * 2.6f);
            for (int m = 0; m < 4; m++)
            {
                shown[m] = Mathf.Lerp(shown[m], city.Measures[m], 1f - Mathf.Exp(-dt * 5f));
                flash[m] = Mathf.MoveTowards(flash[m], 0f, dt * 1.1f);
            }
            for (int k = 0; k < 5; k++) land[k] = Color.Lerp(land[k], Lands[(int)city.Land][k], 1f - Mathf.Exp(-dt * 1.3f));
            homes = Mathf.Lerp(homes, 5f + city.Measures[(int)Measure.People] * 0.13f, 1f - Mathf.Exp(-dt * 0.9f));
            bool lies = city.Ending == "beast0" || city.Ending == "valley";
            down = Mathf.MoveTowards(down, lies ? 1f : 0f, dt * 0.5f);
            walked += dt * (0.45f + city.Measures[0] * 0.006f) * (1f - down);
            int step = Mathf.FloorToInt(walked / 0.72f);
            if (step != wasStep) { wasStep = step; sounds.Play("step", 0.16f, step % 2 == 0 ? -0.3f : 0.3f, 0.9f + 0.1f * (step % 3)); }

            if (census != null)
            {
                float until = Time.realtimeSinceStartup + 0.008f;
                foreach (var c in census) while (!c.Done && Time.realtimeSinceStartup < until) c.Step();
            }
        }

        float down;

        void Answer(bool right)
        {
            wait = 0f;
            leaving = city.Card;
            wentRight = right;
            var before = (float[])city.Measures.Clone();
            city.Say(right);
            float sum = 0f;
            for (int m = 0; m < 4; m++)
            {
                float by = city.Measures[m] - before[m];
                sum += by;
                if (Mathf.Abs(by) < 1.5f) continue;
                flash[m] = 1f;
                flashTo[m] = by;
            }
            gone = 0f;
            turn = 0f;
            wantLean = 0f;
            lean = 0f;
            sounds.Play("card", 0.6f, right ? 0.3f : -0.3f);
            best = Mathf.Max(best, city.Day - 1);
            if (city.Ending == null) { if (Mathf.Abs(sum) > 4f) sounds.Play(sum > 0f ? "up" : "down", 0.4f); return; }
            endAge = 0f;
            sounds.Play(Good(city.Ending) ? "home" : "end", 0.7f);
        }

        static bool Good(string ending) => ending == "met" || ending == "valley" || ending == "sea";

        // ───────────────────────────── Drawing ─────────────────────────────

        void LateUpdate()
        {
            if (cam == null) return;
            cam.ResetProjectionMatrix();
            var m = cam.projectionMatrix;
            m.m03 = (PanelGUI.LeftInset - PanelGUI.ScreenWidth) / Screen.width;
            cam.projectionMatrix = m;
            half = 5f * cam.aspect * PanelGUI.FreeScreenFraction;
            shapes.Clear();
            words.Clear();
            World();
            Bars();
            if (city.Ending == null) Question();
            else TheEnd();
            shapes.Render();
        }

        void Poly(Color c, params float[] xy)
        {
            points.Clear();
            for (int k = 0; k < xy.Length; k += 2) points.Add(new Vector3(xy[k], xy[k + 1]));
            shapes.ConvexPolygon(points, c);
        }

        void Oval(Vector2 at, float rx, float ry, Color c, float degrees = 0f)
        {
            points.Clear();
            float cs = Mathf.Cos(degrees * Mathf.Deg2Rad), sn = Mathf.Sin(degrees * Mathf.Deg2Rad);
            for (int k = 0; k < 28; k++)
            {
                float a = k / 28f * 2f * Mathf.PI, x = Mathf.Cos(a) * rx, y = Mathf.Sin(a) * ry;
                points.Add(at + new Vector2(x * cs - y * sn, x * sn + y * cs));
            }
            shapes.ConvexPolygon(points, c);
        }

        void Box(float x, float y, float w, float h, Color c) => shapes.FillRect(new Rect(x - w / 2f, y, w, h), c);

        // Tilted things: everything on a card goes through this
        Vector2 pivot;
        float cs = 1f, sn, wide = 1f;
        Vector2 T(float x, float y) => pivot + new Vector2(x * wide * cs - y * sn, x * wide * sn + y * cs);

        void Tilt(Vector2 at, float degrees, float width)
        {
            pivot = at;
            cs = Mathf.Cos(degrees * Mathf.Deg2Rad);
            sn = Mathf.Sin(degrees * Mathf.Deg2Rad);
            wide = width;
        }

        void Plate(float x, float y, float w, float h, float r, Color c)
        {
            points.Clear();
            for (int q = 0; q < 4; q++)
                for (int k = 0; k <= 5; k++)
                {
                    float a = (q + k / 5f) * Mathf.PI / 2f;
                    points.Add(T(x + (q == 0 || q == 3 ? 1f : -1f) * (w / 2f - r) + Mathf.Cos(a) * r, y + (q < 2 ? 1f : -1f) * (h / 2f - r) + Mathf.Sin(a) * r));
                }
            shapes.ConvexPolygon(points, c);
        }

        void P(Color c, params float[] xy)
        {
            points.Clear();
            for (int k = 0; k < xy.Length; k += 2) points.Add(T(xy[k], xy[k + 1]));
            shapes.ConvexPolygon(points, c);
        }

        void E(float x, float y, float rx, float ry, Color c)
        {
            points.Clear();
            for (int k = 0; k < 24; k++)
            {
                float a = k / 24f * 2f * Mathf.PI;
                points.Add(T(x + Mathf.Cos(a) * rx, y + Mathf.Sin(a) * ry));
            }
            shapes.ConvexPolygon(points, c);
        }

        void L(float ax, float ay, float bx, float by, float w, Color c) => shapes.ThickLine(T(ax, ay), T(bx, by), w, c);

        void Say(Vector2 at, float w, float h, string text, float tall, Color ink, TextAnchor anchor = TextAnchor.MiddleCenter, bool bold = true) =>
            words.Add(new Words { At = at, Size = new Vector2(w, h), Text = text, Tall = tall, Ink = ink, Anchor = anchor, Bold = bold });

        // ───────────────────────────── The beast and its city ─────────────────────────────

        const float Floor = -4.15f;
        /// <summary> Past the edges of the screen, panel and all </summary>
        float Wide => 5f * cam.aspect * (1f + Mathf.Abs(cam.projectionMatrix.m03)) + 0.5f;

        void World()
        {
            float w = Wide;
            for (int i = 0; i < 22; i++)
            {
                float a = i / 22f;
                shapes.FillRect(new Rect(-w, Mathf.Lerp(5.2f, Floor, a + 1f / 22f), 2f * w, 9.4f / 22f + 0.01f), Color.Lerp(land[0], land[1], Mathf.Pow(a, 1.3f)));
            }
            shapes.Disc(new Vector2(-half * 0.62f, -0.4f), 0.75f, Faded(Color.Lerp(land[1], Color.white, 0.6f), 0.85f), 36);
            for (int i = 0; i < 5; i++)
            {
                float x = Mathf.Repeat(i * 3.7f - walked * 0.12f - Time.time * 0.03f, 2f * w + 3f) - w - 1.5f, y = -0.7f + 0.8f * Mathf.Sin(i * 2.3f);
                var cloud = Faded(Color.Lerp(land[1], Color.white, 0.5f), 0.4f);
                Oval(new Vector2(x, y), 1.1f, 0.13f, cloud);
                Oval(new Vector2(x + 0.35f, y + 0.12f), 0.5f, 0.14f, cloud);
            }
            Hills(0.35f, 1.5f, land[2], 2.4f, 0.28f);
            Hills(0.8f, 0.85f, land[3], 5.9f, 0.5f);
            if (city.Flags.Contains("grown")) Beast(new Vector2(-Mathf.Min(half - 0.7f, 4.4f), Floor), 0.2f, 1.9f, true);
            Beast(new Vector2(-0.1f, Floor), Mathf.Min(1f, half / 5f), 0f, false);
            shapes.FillRect(new Rect(-w, -5.2f, 2f * w, Floor + 5.2f - 0.03f), land[4]);
            // What grows in front, going by
            for (int i = 0; i < 48; i++)
            {
                float x = Mathf.Repeat(i * 0.89f + Mathf.Sin(i * 7f) * 0.5f - walked * 1.25f, 2f * w) - w, h = 0.16f + 0.14f * Mathf.Repeat(i * 0.37f, 1f), y = Floor - 0.12f - 0.7f * Mathf.Repeat(i * 0.61f, 1f);
                var c = Color.Lerp(land[4], i % 2 == 0 ? Color.black : land[1], 0.22f);
                switch (city.Land)
                {
                    case Land.Forest:
                        h *= 2.4f;
                        Poly(c, x - h * 0.3f, y, x + h * 0.3f, y, x, y + h);
                        break;
                    case Land.Desert:
                        if (i % 4 == 0) { shapes.ThickLine(new Vector2(x, y), new Vector2(x, y + h * 1.5f), 0.07f, C(96, 126, 82)); shapes.ThickLine(new Vector2(x, y + h * 0.7f), new Vector2(x + 0.14f, y + h * 1.1f), 0.06f, C(96, 126, 82)); }
                        else Oval(new Vector2(x, y), 0.3f, 0.035f, c);
                        break;
                    case Land.Marsh:
                        shapes.ThickLine(new Vector2(x, y), new Vector2(x + 0.05f * Mathf.Sin(Time.time + i), y + h * 1.8f), 0.025f, c);
                        Oval(new Vector2(x + 0.05f * Mathf.Sin(Time.time + i), y + h * 1.8f), 0.028f, 0.09f, C(110, 80, 58));
                        break;
                    default: Oval(new Vector2(x, y), 0.26f, 0.09f, Color.Lerp(land[4], Color.white, 0.5f)); break;
                }
            }
            if (city.Land == Land.Snow)
                for (int i = 0; i < 120; i++)
                    shapes.Disc(new Vector2(Mathf.Repeat(i * 1.37f - Time.time * 0.5f - walked, 2f * w) - w, 5f - Mathf.Repeat(i * 0.77f + Time.time * (0.5f + 0.02f * i), 10f)), 0.025f + 0.01f * (i % 3), new Color(1f, 1f, 1f, 0.7f), 6);
        }

        void Hills(float follow, float height, Color c, float key, float waves)
        {
            const int Steps = 72;
            float before = 0f, w = Wide;
            for (int i = 0; i <= Steps; i++)
            {
                float x = -w + 2f * w * i / Steps, a = (x + walked * follow) * waves + key, h = height * (0.65f + 0.35f * Mathf.Sin(a) + 0.16f * Mathf.Sin(a * 2.7f + key));
                if (i > 0) Poly(c, x - 2f * w / Steps, Floor - 0.1f, x - 2f * w / Steps, Floor + before, x, Floor + h, x, Floor - 0.1f);
                before = h;
            }
        }

        /// <summary> Six legs, a long neck and a slow step. The feet stay where they are put until it is their turn </summary>
        void Beast(Vector2 foot, float s, float late, bool calf)
        {
            Color hide = calf ? C(150, 128, 132) : C(112, 98, 116), dark = Color.Lerp(hide, Night, 0.35f), belly = Color.Lerp(hide, C(220, 190, 170), 0.3f);
            float w = walked / Mathf.Lerp(1f, 0.3f, calf ? 1f : 0f) + late, sleep = down * (calf ? 0f : 1f);
            float bob = 0.05f * Mathf.Sin(w * Mathf.PI * 2f / 0.72f) * (1f - sleep) - 0.72f * sleep;
            Vector2 body = foot + new Vector2(0f, 1.12f + bob) * s;
            for (int pass = 0; pass < 2; pass++)
            {
                var tone = pass == 0 ? dark : hide;
                for (int k = 0; k < 3; k++)
                {
                    float cycle = Mathf.Repeat(w / 1.44f + k * 0.333f + pass * 0.5f, 1f), x = -1.75f + k * 1.7f + pass * 0.24f;
                    // Two thirds of the time on the ground, going back with it; one third in the air
                    float reach = cycle < 0.66f ? Mathf.Lerp(0.48f, -0.48f, cycle / 0.66f) : Mathf.Lerp(-0.48f, 0.48f, Mathf.SmoothStep(0f, 1f, (cycle - 0.66f) / 0.34f));
                    float lift = cycle < 0.66f ? 0f : Mathf.Sin((cycle - 0.66f) / 0.34f * Mathf.PI) * 0.26f;
                    Vector2 hip = body + new Vector2(x, -0.12f) * s, toe = foot + new Vector2(x + reach * (1f - sleep), lift) * s;
                    Vector2 knee = Vector2.Lerp(hip, toe, 0.5f) + new Vector2(0.13f + lift * 0.5f + sleep * 0.45f, 0.05f) * s;
                    shapes.ThickLine(hip, knee, 0.44f * s, tone);
                    shapes.Disc(knee, 0.2f * s, tone, 14);
                    shapes.ThickLine(knee, toe + new Vector2(0f, 0.1f) * s, 0.31f * s, tone);
                    Oval(toe + new Vector2(0.05f, 0.08f) * s, 0.25f * s, 0.12f * s, Color.Lerp(tone, Night, 0.25f));
                }
                if (pass == 1) break;
                // Tail
                for (int k = 0; k < 9; k++) shapes.Disc(body + new Vector2(-2.5f - k * 0.14f, 0.02f - k * 0.05f + 0.07f * k * 0.25f * Mathf.Sin(Time.time * 1.3f - k * 0.4f)) * s, (0.24f - k * 0.02f) * s, hide, 12);
                Oval(body, 2.75f * s, 0.62f * s, hide);
                Oval(body + new Vector2(0f, -0.2f) * s, 2.3f * s, 0.4f * s, belly);
            }
            // Neck and head; how it holds them says how it is
            float mood = calf ? 0.8f : Mathf.Clamp01(shown[0] / 100f);
            Vector2 neck = body + new Vector2(2.3f, 0.12f) * s, head = body + new Vector2(3.5f + 0.1f * Mathf.Sin(w * 2f), Mathf.Lerp(-0.45f, 1.05f, mood) + 0.05f * Mathf.Sin(w * 4f)) * s;
            head = Vector2.Lerp(head, foot + new Vector2(3.6f, 0.3f) * s, sleep);
            for (int k = 0; k <= 10; k++)
            {
                float t = k / 10f;
                shapes.Disc(Vector2.Lerp(neck, head, t) + new Vector2(0f, -0.22f * Mathf.Sin(t * Mathf.PI)) * s, Mathf.Lerp(0.42f, 0.25f, t) * s, hide, 16);
            }
            Oval(head + new Vector2(0.22f, -0.02f) * s, 0.5f * s, 0.27f * s, hide, -8f);
            Oval(head + new Vector2(0.5f, -0.08f) * s, 0.24f * s, 0.19f * s, belly, -8f);
            shapes.Disc(head + new Vector2(0.62f, -0.02f) * s, 0.03f * s, dark, 8);
            for (int k = 0; k < 2; k++) Oval(head + new Vector2(-0.12f - 0.1f * k, 0.3f) * s, 0.08f * s, 0.26f * s, k == 0 ? hide : dark, 18f + 7f * Mathf.Sin(Time.time * 0.9f + k));
            bool shut = sleep > 0.5f || Mathf.Repeat(Time.time, 4.3f) < 0.13f;
            if (shut) shapes.ThickLine(head + new Vector2(0.13f, 0.07f) * s, head + new Vector2(0.29f, 0.06f) * s, 0.035f * s, Night);
            else { shapes.Disc(head + new Vector2(0.21f, 0.07f) * s, 0.075f * s, Night, 12); shapes.Disc(head + new Vector2(0.235f, 0.095f) * s, 0.026f * s, Color.white, 8); }
            if (!calf) Homes(body, s);
        }

        void Homes(Vector2 body, float s)
        {
            float Back(float x) => 0.62f * Mathf.Sqrt(Mathf.Max(0f, 1f - x * x / 7.56f)) - 0.05f;
            Color[] walls = { C(236, 214, 176), C(222, 178, 142), C(204, 196, 184), C(238, 226, 202) }, roofs = { C(186, 84, 66), C(150, 70, 72), C(98, 108, 132), C(196, 130, 70) };
            bool dusk = shown[3] > 20f;
            int count = Mathf.CeilToInt(homes);
            for (int row = 1; row >= 0; row--)
                for (int i = row; i < count; i += 2)
                {
                    // From the middle outwards, so that the city grows and shrinks at its edges
                    float side = i / 2 % 2 == 0 ? 1f : -1f, x = side * (0.18f + (i / 4) * 0.52f + (row == 1 ? 0.22f : 0f)), up = Mathf.Clamp01(homes - i);
                    if (Mathf.Abs(x) > 2.35f) continue;
                    float h = (0.42f + 0.34f * Mathf.Repeat(i * 0.618f, 1f) + (row == 1 ? 0.35f : 0f) - Mathf.Abs(x) * 0.08f) * up, wide = 0.42f + 0.1f * Mathf.Repeat(i * 0.37f, 1f), y = Back(x);
                    Vector2 at = body + new Vector2(x, y) * s;
                    var wall = Color.Lerp(walls[i % 4], land[0], row == 1 ? 0.25f : 0.06f);
                    Box(at.x, at.y - 0.12f * s, wide * s, (h + 0.12f) * s, wall);
                    float top = at.y + h * s;
                    Poly(Color.Lerp(roofs[(i * 7 + 1) % 4], land[0], row == 1 ? 0.25f : 0.03f), at.x - (wide / 2f + 0.06f) * s, top, at.x + (wide / 2f + 0.06f) * s, top, at.x + 0.03f * s, top + 0.27f * up * s);
                    for (int k = 0; k < 2 && h > 0.3f; k++) Box(at.x + (k - 0.5f) * 0.19f * s, at.y + (h - 0.24f) * s, 0.085f * s, 0.12f * s, dusk && (i + k) % 3 != 0 ? C(255, 220, 130) : C(80, 74, 88));
                    // A chimney smokes while there is work
                    if (i % 5 != 0 || shown[3] < 12f) continue;
                    for (int k = 0; k < 5; k++)
                    {
                        float t = Mathf.Repeat(Time.time * 0.22f + k * 0.2f + i, 1f);
                        shapes.Disc(new Vector2(at.x + 0.12f * s - t * 0.55f, top + 0.24f * s + t * 0.75f), 0.05f + 0.1f * t, new Color(1f, 1f, 1f, 0.32f * (1f - t) * Mathf.Clamp01(shown[3] / 60f)), 10);
                    }
                }
            // The mill, whose sails turn as fast as there is grain
            Vector2 mill = body + new Vector2(-1.98f, Back(-1.98f)) * s;
            Poly(C(232, 222, 206), mill.x - 0.2f * s, mill.y - 0.1f * s, mill.x + 0.2f * s, mill.y - 0.1f * s, mill.x + 0.13f * s, mill.y + 0.78f * s, mill.x - 0.13f * s, mill.y + 0.78f * s);
            Poly(C(150, 70, 72), mill.x - 0.17f * s, mill.y + 0.76f * s, mill.x + 0.17f * s, mill.y + 0.76f * s, mill.x, mill.y + 1f * s);
            sails += Time.deltaTime * (0.15f + shown[1] * 0.022f);
            for (int k = 0; k < 4; k++)
            {
                float a = sails + k * Mathf.PI / 2f;
                Vector2 hub = mill + new Vector2(0f, 0.72f) * s, way = new Vector2(Mathf.Cos(a), Mathf.Sin(a)), sideways = new Vector2(-way.y, way.x);
                shapes.ThickLine(hub, hub + way * 0.56f * s, 0.03f * s, C(110, 84, 66));
                points.Clear();
                points.Add(hub + way * 0.15f * s); points.Add(hub + way * 0.55f * s); points.Add(hub + (way * 0.55f + sideways * 0.13f) * s); points.Add(hub + (way * 0.15f + sideways * 0.13f) * s);
                shapes.ConvexPolygon(points, Faded(C(248, 240, 222), 0.9f));
            }
            if (city.Flags.Contains("temple"))
            {
                Vector2 t = body + new Vector2(1.95f, Back(1.95f)) * s;
                Box(t.x, t.y - 0.1f * s, 0.22f * s, 1.25f * s, C(214, 206, 214));
                shapes.Disc(t + new Vector2(0f, 1.25f) * s, 0.17f * s, Gold, 18);
            }
            if (city.Flags.Contains("tree"))
            {
                Vector2 t = body + new Vector2(-1.35f, Back(-1.35f)) * s;
                shapes.ThickLine(t, t + new Vector2(0.05f, 1.3f) * s, 0.13f * s, C(112, 80, 62));
                for (int k = 0; k < 6; k++) shapes.Disc(t + new Vector2(0.05f + 0.33f * Mathf.Cos(k * 1.05f), 1.5f + 0.26f * Mathf.Sin(k * 1.05f)) * s, 0.28f * s, k % 2 == 0 ? C(104, 168, 92) : C(126, 188, 104), 16);
            }
            if (city.Flags.Contains("school"))
            {
                Vector2 t = body + new Vector2(0.85f, Back(0.85f) + 1.2f) * s;
                shapes.ThickLine(t - new Vector2(0f, 0.5f) * s, t + new Vector2(0f, 0.35f) * s, 0.025f * s, Ink);
                Poly(C(232, 120, 80), t.x, t.y + 0.35f * s, t.x - 0.36f * s, t.y + (0.24f + 0.03f * Mathf.Sin(Time.time * 5f)) * s, t.x, t.y + 0.1f * s);
            }
        }

        float sails;

        // ───────────────────────────── The four measures ─────────────────────────────

        void Bars()
        {
            var chosen = city.Ending != null || Mathf.Abs(wantLean) < 0.35f ? null : wantLean > 0f ? city.Card.Right : city.Card.Left;
            Tilt(new Vector2(0f, 4.42f), 0f, 1f);
            Plate(0f, 0f, 6.3f, 0.98f, 0.2f, Faded(Night, 0.82f));
            for (int m = 0; m < 4; m++)
            {
                float x = -2.25f + m * 1.5f, v = shown[m];
                bool danger = v < 18f || v > 82f;
                var tint = danger ? Color.Lerp(Tints[m], Red, 0.5f + 0.5f * Mathf.Sin(Time.time * 6f)) : Tints[m];
                Tilt(new Vector2(x, 4.42f), 0f, 1f);
                // The picture fills up from below
                Icon(m, C(98, 98, 124));
                fillTo = -0.36f + 0.72f * v / 100f;
                clip = true;
                Icon(m, tint);
                clip = false;
                if (flash[m] > 0f)
                {
                    float up = flashTo[m] > 0f ? 1f : -1f, y = up * 0.12f * (1f - flash[m]);
                    P(Faded(up > 0f ? Green : Red, flash[m]), 0.42f, y - 0.09f * up, 0.6f, y - 0.09f * up, 0.51f, y + 0.12f * up);
                }
                float by = chosen == null ? 0f : Mathf.Abs(city.Effect(chosen, m));
                if (by > 0.5f) E(0f, -0.62f, Mathf.Lerp(0.05f, 0.14f, by / 26f), Mathf.Lerp(0.05f, 0.14f, by / 26f), Paper);
            }
        }

        bool clip;
        float fillTo;

        /// <summary> A piece of a picture; while clipping, only what is under the line </summary>
        void Q(Color c, params float[] xy)
        {
            if (!clip) { P(c, xy); return; }
            points.Clear();
            int n = xy.Length / 2;
            for (int k = 0; k < n; k++)
            {
                Vector2 a = new Vector2(xy[2 * k], xy[2 * k + 1]), b = new Vector2(xy[2 * ((k + 1) % n)], xy[2 * ((k + 1) % n) + 1]);
                if (a.y <= fillTo) points.Add(T(a.x, a.y));
                if (a.y <= fillTo != b.y <= fillTo)
                {
                    var cut = Vector2.Lerp(a, b, (fillTo - a.y) / (b.y - a.y));
                    points.Add(T(cut.x, cut.y));
                }
            }
            if (points.Count > 2) shapes.ConvexPolygon(points, c);
        }

        void Round(float x, float y, float rx, float ry, Color c)
        {
            var xy = new float[32];
            for (int k = 0; k < 16; k++)
            {
                xy[2 * k] = x + Mathf.Cos(k * Mathf.PI / 8f) * rx;
                xy[2 * k + 1] = y + Mathf.Sin(k * Mathf.PI / 8f) * ry;
            }
            Q(c, xy);
        }

        void Icon(int m, Color c)
        {
            switch (m)
            {
                case 0:
                    Round(-0.06f, -0.02f, 0.3f, 0.17f, c);
                    for (int k = 0; k < 3; k++) Q(c, -0.31f + k * 0.18f, -0.36f, -0.19f + k * 0.18f, -0.36f, -0.17f + k * 0.18f, 0f, -0.31f + k * 0.18f, 0f);
                    Q(c, 0.12f, -0.02f, 0.26f, -0.02f, 0.4f, 0.24f, 0.24f, 0.3f);
                    Round(0.33f, 0.25f, 0.13f, 0.09f, c);
                    Q(c, -0.2f, 0.12f, 0.06f, 0.12f, 0.06f, 0.26f, -0.07f, 0.36f, -0.2f, 0.26f);
                    break;
                case 1:
                    Q(c, -0.025f, -0.36f, 0.025f, -0.36f, 0.025f, 0.2f, -0.025f, 0.2f);
                    Round(0f, 0.27f, 0.065f, 0.1f, c);
                    for (int k = 0; k < 3; k++)
                        for (int side = -1; side <= 1; side += 2)
                            Q(c, side * 0.03f, -0.1f + k * 0.14f, side * 0.21f, 0f + k * 0.14f, side * 0.2f, 0.13f + k * 0.12f, side * 0.05f, 0.05f + k * 0.14f);
                    break;
                case 2:
                    for (int k = -1; k <= 1; k++)
                    {
                        float s = k == 0 ? 1f : 0.8f, x = k * 0.23f;
                        Round(x, 0.2f * s + 0.02f, 0.105f * s, 0.12f * s, c);
                        Q(c, x - 0.15f * s, -0.36f, x + 0.15f * s, -0.36f, x + 0.12f * s, 0.04f * s, x, 0.09f * s, x - 0.12f * s, 0.04f * s);
                    }
                    break;
                default:
                    for (int k = 0; k < 4; k++) Round(-0.04f + 0.03f * (k % 2), -0.27f + k * 0.13f, 0.25f, 0.082f, k % 2 == 0 ? c : Color.Lerp(c, Color.black, 0.25f));
                    Round(0.2f, 0.22f, 0.13f, 0.13f, c);
                    break;
            }
        }

        // ───────────────────────────── The card ─────────────────────────────

        void Question()
        {
            var card = city.Card;
            Tilt(new Vector2(0f, 3.22f), 0f, 1f);
            Plate(0f, 0f, Mathf.Min(8.6f, 2f * half - 0.5f), 1.16f, 0.16f, Faded(Paper, 0.95f));
            float show = Mathf.Clamp01(turn * 2f - 0.8f);
            Say(new Vector2(0f, 3.22f), Mathf.Min(8.2f, 2f * half - 0.9f), 1.14f, card.Text, card.Text.Length > 150 ? 0.215f : 0.245f, new Color(0.2f, 0.16f, 0.19f, show), bold: false);

            Vector2 home = new Vector2(0f, 0.8f);
            Tilt(home + new Vector2(0.07f, -0.09f), 3f, 1f);
            Plate(0f, 0f, 2.7f, 3.3f, 0.16f, Faded(C(120, 98, 92), 0.9f));
            if (gone < 1f && leaving != null)
            {
                float t = gone * gone;
                Tilt(home + new Vector2((wentRight ? 1f : -1f) * (0.9f + 7f * t), -1.5f * t), (wentRight ? -1f : 1f) * (10f + 40f * t), 1f);
                Portrait(leaving.Who, 1f);
            }
            // The next one turns over in its place
            float flip = Mathf.Clamp01(turn * 1.25f - 0.25f), face = Mathf.Cos((1f - flip) * Mathf.PI);
            Tilt(home + new Vector2(lean * 0.95f, -0.06f * lean * lean), -lean * 9f, Mathf.Max(0.02f, Mathf.Abs(face)));
            if (face < 0f)
            {
                Plate(0f, 0f, 2.7f, 3.3f, 0.16f, C(92, 78, 104));
                Plate(0f, 0f, 2.45f, 3.05f, 0.12f, C(120, 104, 134));
                E(0f, 0f, 0.6f, 0.6f, C(92, 78, 104));
            }
            else
            {
                Portrait(card.Who, 1f);
                P(Faded(Night, 0.7f), -1.28f, -1.2f, 1.28f, -1.2f, 1.28f, -1.52f, -1.28f, -1.52f);
                Say(T(0f, -1.36f), 2.5f, 0.34f, "The " + card.Who, 0.2f, new Color(1f, 0.95f, 0.84f, show));
                if (Mathf.Abs(lean) > 0.2f && turn >= 0.9f)
                {
                    bool right = lean > 0f;
                    float a = Mathf.Clamp01((Mathf.Abs(lean) - 0.2f) * 3f);
                    P(Faded(Night, 0.86f * a), -1.35f, 1.65f, 1.35f, 1.65f, 1.35f, 0.92f, -1.35f, 0.92f);
                    Say(T(0f, 1.29f), 2.5f, 0.8f, (right ? card.Right : card.Left).Text, 0.235f, new Color(1f, 0.95f, 0.84f, a));
                }
            }

            // What has been promised, and for when
            for (int i = 0; i < Mathf.Min(3, city.Promises.Count); i++)
            {
                var p = city.Promises[i];
                int days = Mathf.Max(0, p.Due - city.Total);
                float x = Mathf.Min(half - 0.95f, 3.6f), y = 1.75f - i * 0.72f;
                Tilt(new Vector2(x, y), -2f + 3f * i, 1f);
                P(Tints[(i + 2) % 4], -0.75f, 0.28f, 0.75f, 0.28f, 0.75f, -0.28f, -0.75f, -0.28f, -0.6f, 0f);
                Say(new Vector2(x + 0.05f, y), 1.4f, 0.5f, days == 0 ? $"{p.By}: today" : $"{p.By}: in {days} day{(days == 1 ? "" : "s")}", 0.15f, Color.white);
            }
            float left = -Mathf.Min(half - 0.95f, 3.6f);
            Say(new Vector2(left, 1.7f), 1.9f, 0.4f, $"Day {city.Day}", 0.34f, new Color(0.13f, 0.11f, 0.17f));
            Say(new Vector2(left, 1.28f), 1.9f, 0.4f, $"Speaker {city.Name}", 0.19f, new Color(0.13f, 0.11f, 0.17f));
        }

        void TheEnd()
        {
            float a = Mathf.Clamp01(endAge * 1.5f);
            bool good = Good(city.Ending);
            Tilt(new Vector2(0f, 1.6f), 0f, 1f);
            Plate(0f, 0f, Mathf.Min(7.6f, 2f * half - 0.6f), 3.5f, 0.2f, Faded(good ? C(250, 236, 200) : C(52, 46, 62), 0.95f * a));
            var ink = good ? new Color(0.25f, 0.18f, 0.12f, a) : new Color(0.96f, 0.9f, 0.82f, a);
            Say(new Vector2(0f, 2.8f), 7f, 0.6f, $"Speaker {city.Name}  ·  {city.Day - 1} days", 0.36f, ink);
            Say(new Vector2(0f, 1.6f), Mathf.Min(6.9f, 2f * half - 1.3f), 1.8f, deck.Endings[city.Ending], 0.265f, ink, bold: false);
            if (endAge > 0.8f) Say(new Vector2(0f, 0.25f), 7f, 0.5f, good ? "Somewhere, another city needs a Speaker. Click" : "The city goes on. Click for the next Speaker", 0.2f, new Color(ink.r, ink.g, ink.b, 0.55f + 0.3f * Mathf.Sin(Time.time * 3f)));
        }

        /// <summary> Everybody is the same few shapes with something of their own </summary>
        void Portrait(string who, float shade)
        {
            int k = Array.IndexOf(People, who);
            Color back = Backs[k], cloth = Cloths[k], skin = Skins[k], hair = Hairs[k];
            Plate(0f, 0f, 2.7f, 3.3f, 0.16f, Color.Lerp(back, Color.black, 0.45f));
            Plate(0f, 0f, 2.56f, 3.16f, 0.13f, back);
            E(0f, 0.2f, 1.06f, 1.06f, Color.Lerp(back, Color.white, 0.14f));
            float breath = 0.02f * Mathf.Sin(Time.time * 1.6f), s = who == "Child" ? 0.82f : 1f, y = (who == "Child" ? -0.35f : 0f) + breath;
            var dark = Color.Lerp(skin, C(90, 40, 40), 0.35f);
            // Hair behind
            if (who == "Midwife") E(0f, 0.36f + y, 0.62f, 0.72f, hair);
            if (who == "Pathfinder") { E(-0.44f, 0f + y, 0.2f, 0.62f, hair); E(0.44f, 0f + y, 0.2f, 0.62f, hair); }
            if (who == "Stranger") P(cloth, -0.86f, -1.5f, 0.86f, -1.5f, 0.68f, 0.7f + y, 0f, 1.22f + y, -0.68f, 0.7f + y);
            // Shoulders
            P(cloth, -1.12f * s, -1.51f, 1.12f * s, -1.51f, 0.98f * s, -0.82f * s + y, 0.52f * s, -0.52f * s + y, -0.52f * s, -0.52f * s + y, -0.98f * s, -0.82f * s + y);
            P(dark, -0.2f * s, -0.8f * s + y, 0.2f * s, -0.8f * s + y, 0.2f * s, -0.2f * s + y, -0.2f * s, -0.2f * s + y);
            P(Color.Lerp(cloth, Color.white, 0.25f), -0.3f * s, -0.5f * s + y, 0f, -0.86f * s + y, 0.3f * s, -0.5f * s + y, 0.2f * s, -0.45f * s + y, 0f, -0.68f * s + y, -0.2f * s, -0.45f * s + y);
            // Face
            for (int side = -1; side <= 1; side += 2) E(side * 0.47f * s, 0.16f * s + y, 0.1f, 0.14f, dark);
            float wideFace = who == "Cook" || who == "Miller" ? 0.52f : who == "Listener" || who == "Weigher" ? 0.42f : 0.47f;
            E(0f, 0.2f * s + y, wideFace * s, 0.6f * s, skin);
            float look = lean * 0.05f;
            bool shut = who == "Listener" || Mathf.Repeat(Time.time + k * 1.3f, 3.9f) < 0.12f;
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 0.19f * s;
                if (shut) L(x - 0.08f, 0.24f * s + y, x + 0.08f, 0.24f * s + y, 0.035f, Ink);
                else { E(x, 0.25f * s + y, 0.095f, who == "Child" ? 0.11f : 0.075f, Color.white); E(x + look, 0.25f * s + y, 0.05f, 0.06f, Ink); }
                float brow = who == "Captain" ? -0.05f : who == "Midwife" || who == "Child" ? 0.03f : 0f;
                L(x - side * 0.1f, 0.4f * s + brow + y, x + side * 0.11f, 0.41f * s - brow * 0.4f + y, 0.045f, Color.Lerp(hair, Ink, 0.3f));
                E(side * 0.28f * s, 0.05f * s + y, 0.1f, 0.06f, Faded(C(230, 110, 90), 0.3f));
            }
            P(dark, -0.05f, 0.06f * s + y, 0.09f, 0.06f * s + y, 0.03f, 0.24f * s + y);
            float smile = who == "Captain" || who == "Weigher" ? -0.02f : 0.035f;
            for (int m = 0; m < 4; m++)
            {
                float x0 = (-0.13f + m * 0.065f) * s, x1 = x0 + 0.065f * s, y0 = smile * Mathf.Pow(x0 / 0.13f, 2f), y1 = smile * Mathf.Pow(x1 / 0.13f, 2f);
                L(x0, -0.12f * s + y0 + y, x1, -0.12f * s + y1 + y, 0.035f, C(120, 50, 50));
            }
            switch (who)
            {
                case "Pathfinder":
                    P(cloth, -0.98f, 0.62f + y, 0.98f, 0.62f + y, 0.86f, 0.72f + y, -0.86f, 0.72f + y);
                    P(cloth, -0.5f, 0.68f + y, 0.5f, 0.68f + y, 0.36f, 1.16f + y, -0.3f, 1.12f + y);
                    P(Gold, -0.49f, 0.7f + y, 0.49f, 0.7f + y, 0.46f, 0.8f + y, -0.46f, 0.8f + y);
                    P(Red, 0.4f, 0.76f + y, 0.52f, 0.8f + y, 0.7f, 1.32f + y, 0.56f, 1.24f + y);
                    break;
                case "Drover":
                    E(0f, 0.72f + y, 0.52f, 0.22f, hair);
                    E(0f, -0.2f + y, 0.4f, 0.26f, hair);
                    E(0f, -0.09f + y, 0.17f, 0.06f, C(120, 50, 50));
                    L(0.82f, -1.4f, 0.98f, 1.1f, 0.08f, C(120, 86, 58));
                    L(0.98f, 1.1f, 0.74f, 1.2f, 0.08f, C(120, 86, 58));
                    break;
                case "Miller":
                    P(C(246, 240, 226), -0.54f, 0.56f + y, 0.54f, 0.56f + y, 0.62f, 0.92f + y, 0.1f, 1.06f + y, -0.56f, 0.98f + y);
                    L(-0.2f, 0.02f + y, 0.24f, 0.02f + y, 0.09f, hair);
                    for (int i = 0; i < 7; i++) E(-0.7f + i * 0.23f, -1.1f + 0.2f * Mathf.Sin(i * 2f), 0.05f, 0.05f, Faded(Color.white, 0.6f));
                    break;
                case "Weigher":
                    E(0f, 0.7f + y, 0.45f, 0.17f, hair);
                    shapes.Circle(T(0.19f, 0.25f + y), 0.15f, Gold, 24);
                    L(0.34f, 0.22f + y, 0.44f, -0.5f + y, 0.02f, Gold);
                    P(Gold, -0.62f, -0.86f, -0.5f, -0.72f, 0f, -1.06f, 0.5f, -0.72f, 0.62f, -0.86f, 0f, -1.24f);
                    E(0f, -1.18f, 0.15f, 0.15f, Gold);
                    break;
                case "Midwife":
                    E(0f, 0.74f + y, 0.5f, 0.2f, hair);
                    E(0f, 1.05f + y, 0.24f, 0.22f, hair);
                    P(C(240, 232, 214), -0.5f, -1.51f, 0.5f, -1.51f, 0.36f, -0.84f, -0.36f, -0.84f);
                    break;
                case "Captain":
                    P(C(170, 178, 194), -0.52f, 0.5f + y, 0.52f, 0.5f + y, 0.47f, 0.86f + y, 0.24f, 1.06f + y, -0.24f, 1.06f + y, -0.47f, 0.86f + y);
                    P(C(136, 144, 162), -0.08f, 0.2f + y, 0.08f, 0.2f + y, 0.06f, 0.54f + y, -0.06f, 0.54f + y);
                    P(Red, -0.08f, 1.02f + y, 0.08f, 1.02f + y, 0.2f, 1.44f + y, -0.2f, 1.44f + y);
                    L(-0.36f, 0.34f + y, -0.25f, -0.06f + y, 0.025f, dark);
                    break;
                case "Listener":
                    P(hair, -0.3f, -0.06f + y, 0.3f, -0.06f + y, 0.2f, -0.9f + y, 0f, -1.16f + y, -0.2f, -0.9f + y);
                    E(0f, -0.1f + y, 0.13f, 0.04f, C(120, 50, 50));
                    // A horn held to the ear
                    P(Gold, 0.46f, 0.12f + y, 0.54f, 0.24f + y, 1.08f, 0.62f + y, 1.16f, 0.2f + y);
                    break;
                case "Cook":
                    P(Color.white, -0.44f, 0.58f + y, 0.44f, 0.58f + y, 0.44f, 0.84f + y, -0.44f, 0.84f + y);
                    for (int i = 0; i < 3; i++) E(-0.34f + i * 0.34f, 1f + 0.06f * (i % 2) + y, 0.28f, 0.25f, Color.white);
                    L(-0.18f, 0f + y, 0.2f, 0f + y, 0.07f, hair);
                    break;
                case "Child":
                    E(0f, 0.5f + y, 0.45f, 0.22f, hair);
                    for (int i = 0; i < 4; i++) P(hair, -0.34f + i * 0.17f, 0.56f + y, -0.14f + i * 0.17f, 0.58f + y, -0.2f + i * 0.19f, 0.86f + y);
                    L(0.7f, -1.4f, 0.86f, 0.5f, 0.02f, Ink);
                    P(Red, 0.86f, 0.5f, 1.08f, 0.8f, 0.92f, 1.16f, 0.68f, 0.86f);
                    break;
                default:
                    P(Color.Lerp(cloth, Color.black, 0.25f), -0.6f, 0.3f + y, -0.42f, 0.32f + y, -0.3f, 0.74f + y, 0f, 0.9f + y, 0.3f, 0.74f + y, 0.42f, 0.32f + y, 0.6f, 0.3f + y, 0.52f, 0.86f + y, 0f, 1.16f + y, -0.52f, 0.86f + y);
                    break;
            }
        }

        static readonly string[] People = { "Pathfinder", "Drover", "Miller", "Weigher", "Midwife", "Captain", "Listener", "Cook", "Child", "Stranger" };
        static readonly Color[] Backs = { C(112, 156, 150), C(156, 128, 110), C(214, 176, 104), C(108, 120, 152), C(206, 134, 116), C(128, 136, 156), C(142, 122, 164), C(222, 156, 98), C(140, 184, 196), C(84, 84, 108) };
        static readonly Color[] Cloths = { C(66, 98, 82), C(116, 74, 56), C(196, 184, 160), C(66, 58, 92), C(152, 72, 84), C(92, 74, 72), C(92, 74, 122), C(238, 232, 220), C(226, 164, 74), C(58, 60, 82) };
        static readonly Color[] Skins = { C(176, 122, 88), C(222, 168, 134), C(240, 198, 166), C(206, 162, 128), C(120, 80, 62), C(196, 140, 106), C(150, 106, 82), C(238, 188, 158), C(226, 176, 138), C(168, 142, 132) };
        static readonly Color[] Hairs = { C(44, 34, 38), C(170, 92, 48), C(204, 200, 196), C(58, 56, 66), C(36, 28, 32), C(60, 44, 40), C(226, 222, 216), C(70, 46, 36), C(110, 68, 44), C(60, 60, 70) };

        // ───────────────────────────── Words and panel ─────────────────────────────

        void OnGUI()
        {
            float sc = OverlayScale.Current, unit = Screen.height / 10f;
            GUI.skin = LabSkin.Get(sc);
            if (Event.current.type == EventType.Repaint && cam != null)
                foreach (var w in words)
                {
                    var p = cam.WorldToScreenPoint(w.At);
                    var style = LabSkin.Label(100, 1f, w.Bold ? FontStyle.Bold : FontStyle.Normal, w.Ink, w.Anchor);
                    style.fontSize = Mathf.Max(6, Mathf.RoundToInt(w.Tall * unit));
                    style.padding = new RectOffset();
                    GUI.Label(new Rect(p.x - w.Size.x * unit / 2f, Screen.height - p.y - w.Size.y * unit / 2f, w.Size.x * unit, w.Size.y * unit), w.Text, style);
                }
            PanelGUI.Begin();
            PanelGUI.Title("Yes, Speaker", "A question a day");
            PanelGUI.Header("The city");
            for (int m = 0; m < 4; m++) PanelGUI.Value(MeasureNames[m], $"{city.Measures[m]:0}");
            PanelGUI.Value("Where", city.Land.ToString());
            PanelGUI.Value("Weight of an answer today", $"×{city.Weight:0.00}");
            autopilot = PanelGUI.Toggle("Autopilot (P)", autopilot);
            if (autopilot)
            {
                mind = PanelGUI.Toolbar(mind, MindNames);
                pace = PanelGUI.Slider("Seconds per answer", pace, 0.1f, 4f, "0.0");
            }
            if (PanelGUI.Button("Another city (N)")) { seed++; Restart(); }

            PanelGUI.Header("Remembered");
            PanelGUI.Value("Longest term", $"{best} days");
            PanelGUI.Value("Endings found", $"{city.Found.Count} of {deck.Endings.Count}");
            PanelGUI.Value("Questions heard", $"{city.Seen.Count} of {deck.Cards.Count}");
            for (int i = city.Past.Count - 1; i >= Mathf.Max(0, city.Past.Count - 5); i--) PanelGUI.Value(city.Past[i].Name, $"{city.Past[i].Days} days  ·  {Cause(city.Past[i].Ending)}");

            PanelGUI.Header("Balance");
            if (census == null) { if (PanelGUI.Button("Measure: 2,880 Speakers")) StartCensus(); }
            else
            {
                foreach (var c in census) PanelGUI.Value(MindNames[(int)c.Mind], c.Done ? $"{c.Mean:0} days  ·  {Most(c)}" : $"{100 * c.Lived / c.Cities} %");
                PanelGUI.Muted("Mean length of a term for each way of answering, and what ends most of them.");
            }
            PanelGUI.Header("Settings");
            sounds.Volume = PanelGUI.Slider("Sound", sounds.Volume, 0f, 1f, "0.00");
            PanelGUI.End();
        }

        static string Cause(string ending) => ending switch
        {
            "beast0" => "the beast lay down", "beast100" => "it rolled over", "grain0" => "hunger", "grain100" => "the store burst", "people0" => "nobody left", "people100" => "too loved",
            "coin0" => "ruin", "coin100" => "a statue", "met" => "met another", "valley" => "a valley", "sea" => "the sea", _ => ending,
        };

        static string Most(Census c)
        {
            string best = "";
            int most = 0;
            foreach (var e in c.Endings) if (e.Value > most) { most = e.Value; best = e.Key; }
            return $"{Cause(best)} {100 * most / Mathf.Max(1, c.Terms)} %";
        }
    }
}
