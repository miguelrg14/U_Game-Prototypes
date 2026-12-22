// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Prototypes.Shared;
using static Prototypes.HighWater.Painter;

namespace Prototypes.HighWater
{
    /// <summary> One minute to carry the house up to the attic, and then as many days as it takes, adrift on what was saved </summary>
    [DemoScene("HW_HighWater")]
    public class HighWaterDemo : MonoBehaviour
    {
        enum Stage { Ready, Dash, Counting, Attic, Over }
        struct Words { public Vector2 At, Size; public string Text; public float Tall; public Color Ink; public TextAnchor Anchor; public bool Bold; }

        static readonly string[] MindNames = { "Nearest", "Greedy", "Plans" };
        static readonly int[] Beams = { 0, 1, 120 };
        static readonly Color[] Floors = { C(150, 120, 92), C(196, 188, 170), C(170, 150, 120), C(140, 104, 76), C(176, 136, 98), C(182, 158, 132), C(158, 178, 180), C(156, 112, 80), C(164, 128, 104) };

        readonly List<Words> words = new List<Words>();
        Painter paint;
        Synth sounds;
        Camera cam;
        House house;
        Dash dash;
        Runner runner;
        Attic attic;
        Lab lab;
        Stage stage;
        Vector2 mouse;
        bool pressed, autopilot, showPlan, frozen;
        int seed = 1, mind = 2, best;
        float half = 5f, stageAge, wait, pace = 1.2f, facing = 90f, walk, wasLeft, slow, scale;
        float[] shownX, look;
        string whyNot = "";
        float whyAge = 9f;

        void Awake()
        {
            paint = new Painter();
            sounds = Sounds.Create(gameObject);
            cam = Camera.main;
            if (cam != null)
            {
                cam.orthographic = true;
                cam.orthographicSize = 5f;
                cam.transform.SetPositionAndRotation(new Vector3(0f, 0f, -10f), Quaternion.identity);
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color32(30, 38, 50, 255);
                if (cam.GetComponent<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();
            }
            // -hwSeed N, -hwClock S (run to that second), -hwDays N (live to that day), -hwPlan, -hwLab, -hwBot, -hwEnd: for pictures
            var args = Environment.GetCommandLineArgs();
            bool Flag(string f) => Array.IndexOf(args, f) >= 0;
            int Number(string flag, int other) { int at = Array.IndexOf(args, flag); return at >= 0 && at + 1 < args.Length && int.TryParse(args[at + 1], out int n) ? n : other; }
            seed = Number("-hwSeed", 1);
            autopilot = Flag("-hwBot");
            showPlan = Flag("-hwPlan");
            Restart();
            int clock = Number("-hwClock", 0), days = Number("-hwDays", 0);
            if (clock > 0 || days > 0 || Flag("-hwEnd"))
            {
                Go(Stage.Dash);
                Think();
                while (!dash.Over && (clock == 0 || dash.Clock < clock)) Run(1f / 60f, runner.Act());
                frozen = true;
                if (clock == 0)
                {
                    Climb();
                    while (attic.End == End.None && (days == 0 || attic.Day < days)) { Keeper.Decide(attic); attic.Night(); }
                    if (attic.End == End.None) Keeper.Decide(attic); else Go(Stage.Over);
                    stageAge = 9f;
                }
            }
            if (Flag("-hwLab")) lab = new Lab(250);
        }

        void OnDestroy()
        {
            paint?.Shapes.Dispose();
            sounds?.Dispose();
        }

        void Go(Stage s) { stage = s; stageAge = 0f; wait = 0f; }

        void Restart()
        {
            house = new House(seed);
            dash = new Dash(house);
            runner = null;
            attic = null;
            facing = 90f;
            Go(Stage.Ready);
        }

        void Think()
        {
            if (runner == null || runner.Beam != Beams[mind]) runner = new Runner(dash, Beams[mind]);
        }

        void Climb()
        {
            attic = new Attic(dash.Saved, seed * 7 + dash.Saved.Count);
            shownX = new float[attic.People.Count];
            look = new float[attic.People.Count];
            for (int k = 0; k < shownX.Length; k++) shownX[k] = Place(k);
            Go(Stage.Attic);
            sounds.Play("page", 0.5f);
        }

        float Place(int k) => attic.People.Count == 1 ? 0f : Mathf.Lerp(-1.86f, 1.86f, k / (attic.People.Count - 1f));

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            stageAge += dt;
            whyAge += dt;
            mouse = cam != null ? (Vector2)cam.ScreenToWorldPoint(LabInput.MousePosition) : Vector2.zero;
            pressed = LabInput.LeftDown && !LabInput.MouseOverPanel;
            if (LabInput.KeyDown(Key.P)) { autopilot = !autopilot; runner = null; frozen = false; }
            if (LabInput.KeyDown(Key.N)) { seed++; frozen = false; Restart(); }
            if (lab != null && !lab.Over)
            {
                float until = Time.realtimeSinceStartup + 0.008f;
                while (!lab.Over && Time.realtimeSinceStartup < until) lab.Step();
            }
            if (frozen && !pressed && !Keyboard.current.anyKey.isPressed) { sounds.Hum(0f, 1f); return; }
            frozen = false;
            bool use = LabInput.KeyDown(Key.Space) || LabInput.KeyDown(Key.E);
            float ix = 0f, iy = 0f;
            if (LabInput.KeyHeld(Key.A) || LabInput.KeyHeld(Key.LeftArrow)) ix--;
            if (LabInput.KeyHeld(Key.D) || LabInput.KeyHeld(Key.RightArrow)) ix++;
            if (LabInput.KeyHeld(Key.S) || LabInput.KeyHeld(Key.DownArrow)) iy--;
            if (LabInput.KeyHeld(Key.W) || LabInput.KeyHeld(Key.UpArrow)) iy++;
            sounds.Hum(stage == Stage.Dash ? 0.05f + 0.12f * dash.Clock / Dash.Length : 0.03f, stage == Stage.Dash ? 0.8f + dash.Clock / 90f : 0.5f);

            switch (stage)
            {
                case Stage.Ready:
                    if (ix != 0f || iy != 0f || use || pressed || autopilot && stageAge > 1f) { Go(Stage.Dash); sounds.Play("bell", 0.7f); }
                    break;
                case Stage.Dash:
                    if (autopilot) Think();
                    float left = dash.Left;
                    int arms = dash.Arms.Count, saved = dash.Saved.Count;
                    if (!autopilot && (use || pressed)) Use();
                    slow += dt;
                    // Fixed steps, so that a slow machine runs the same minute
                    while (slow > 1f / 60f)
                    {
                        slow -= 1f / 60f;
                        Run(1f / 60f, autopilot ? runner.Act() : (ix, iy));
                    }
                    if (dash.Saved.Count > saved) sounds.Play("save", 0.6f);
                    else if (dash.Arms.Count > arms) sounds.Play("grab", 0.6f);
                    if (left < 10.5f && Mathf.CeilToInt(left) != Mathf.CeilToInt(dash.Left)) sounds.Play("bell", 0.35f, 0f, left < 4f ? 1.3f : 1f);
                    if (dash.Over) { Go(Stage.Counting); sounds.Play("splash", 0.9f, 0f, 0.6f); }
                    break;
                case Stage.Counting:
                    if (stageAge > 1f && (use || pressed) || autopilot && stageAge > 3f) Climb();
                    break;
                case Stage.Attic:
                    for (int k = 0; k < shownX.Length; k++) shownX[k] = Mathf.Lerp(shownX[k], Place(k), 1f - Mathf.Exp(-dt * 3f));
                    if (autopilot)
                    {
                        if (wait == 0f) Keeper.Decide(attic);
                        if ((wait += dt) > pace) Night();
                    }
                    else
                    {
                        if (LabInput.KeyDown(Key.Enter) || LabInput.KeyDown(Key.Space)) Night();
                        for (int k = 0; k < 3 && attic.Today != null; k++)
                            if (LabInput.KeyDown(Key.Digit1 + k) && attic.Can(attic.Today.Choices[k])) { attic.Answer = attic.Today.Choices[k]; sounds.Play("choose", 0.5f); }
                    }
                    break;
                case Stage.Over:
                    if (stageAge > 1.5f && (use || pressed) || autopilot && stageAge > 5f) { seed++; Restart(); }
                    break;
            }
        }

        void Use()
        {
            if (dash.Busy > 0f) return;
            if (dash.Arms.Count > 0 && dash.AtLadder) { dash.Unload(); return; }
            int k = dash.Nearest();
            if (k < 0 || dash.Grab(k)) return;
            whyNot = "No arms left for that";
            whyAge = 0f;
            sounds.Play("full", 0.6f);
        }

        void Run(float dt, (float x, float y) to)
        {
            dash.Step(dt, to.x, to.y);
            float speed = Mathf.Sqrt(dash.Vx * dash.Vx + dash.Vy * dash.Vy);
            if (speed > 0.4f) facing = Mathf.LerpAngle(facing, Mathf.Atan2(dash.Vy, dash.Vx) * Mathf.Rad2Deg, 1f - Mathf.Exp(-dt * 14f));
            float before = walk;
            walk += speed * dt * 4.4f;
            if (Mathf.FloorToInt(before / Mathf.PI) != Mathf.FloorToInt(walk / Mathf.PI))
                sounds.Play(Dash.Depth(house, dash.X, dash.Y, dash.Clock) > 0.05f ? "splash" : "step", 0.3f, 0f, UnityEngine.Random.Range(0.9f, 1.15f));
        }

        void Night()
        {
            wait = 0f;
            int aboard = attic.Aboard;
            attic.Night();
            sounds.Play(attic.Aboard < aboard ? "grief" : "page", 0.6f);
            best = Mathf.Max(best, Keeper.Rescued(attic));
            if (attic.End == End.None) return;
            Go(Stage.Over);
            sounds.Play(attic.End == End.Lost ? "grief" : "rescue", 0.8f);
        }

        // ───────────────────────────── Drawing ─────────────────────────────

        void LateUpdate()
        {
            if (cam == null) return;
            cam.ResetProjectionMatrix();
            var m = cam.projectionMatrix;
            m.m03 = (PanelGUI.LeftInset - PanelGUI.ScreenWidth) / Screen.width;
            cam.projectionMatrix = m;
            half = 5f * cam.aspect * PanelGUI.FreeScreenFraction;
            paint.Shapes.Clear();
            words.Clear();
            if (stage <= Stage.Counting) Downstairs();
            else Upstairs();
            paint.Shapes.Render();
        }

        float Wide => 5f * cam.aspect * (1f + Mathf.Abs(cam.projectionMatrix.m03)) + 0.5f;

        void Say(Vector2 at, float w, float h, string text, float tall, Color ink, TextAnchor anchor = TextAnchor.MiddleCenter, bool bold = true) =>
            words.Add(new Words { At = at, Size = new Vector2(w, h), Text = text, Tall = tall, Ink = ink, Anchor = anchor, Bold = bold });

        bool Over(Vector2 at, float w, float h) => Mathf.Abs(mouse.x - at.x) < w / 2f && Mathf.Abs(mouse.y - at.y) < h / 2f && !LabInput.MouseOverPanel;

        // ───────────────────────────── The minute ─────────────────────────────

        Vector2 At(float x, float y) => new Vector2((x - House.Wide * House.Cell / 2f) * scale, (y - House.Tall * House.Cell / 2f) * scale - 0.35f);

        void Downstairs()
        {
            var s = paint.Shapes;
            scale = Mathf.Min((2f * half - 0.3f) / (House.Wide * House.Cell), 7.5f / (House.Tall * House.Cell));
            float cell = House.Cell * scale, clock = dash.Clock, t = Time.time;
            // The garden, and the river coming over it
            s.FillRect(new Rect(-Wide, -5.2f, 2f * Wide, 10.4f), C(84, 112, 82));
            for (int i = 0; i < 90; i++)
            {
                var at = new Vector2(Mathf.Repeat(i * 3.77f, 2f * Wide) - Wide, Mathf.Repeat(i * 2.39f, 10.4f) - 5.2f);
                paint.Tilt(at);
                paint.L(0f, 0f, 0.05f, 0.14f, 0.025f, C(116, 146, 98)); paint.L(0.03f, 0f, 0.12f, 0.1f, 0.025f, C(116, 146, 98));
            }
            Vector2 low = At(0f, 0f), high = At(House.Wide * House.Cell, House.Tall * House.Cell);
            s.FillRect(new Rect(low.x + 0.1f, low.y - 0.16f, high.x - low.x, high.y - low.y), new Color(0f, 0f, 0f, 0.3f));
            for (int room = 0; room < 9; room++)
            {
                var r = house.Room(room);
                Vector2 a = At((r.x0 - 0.5f) * House.Cell, (r.y0 - 0.5f) * House.Cell), b = At((r.x1 + 1.5f) * House.Cell, (r.y1 + 1.5f) * House.Cell);
                var c = Floors[room];
                s.FillRect(Rect.MinMaxRect(a.x, a.y, b.x, b.y), c);
                bool tiles = room == 1 || room == 6;
                float step = tiles ? 0.36f : 0.2f;
                var line = Color.Lerp(c, Ink, 0.13f);
                for (float y = a.y + step; y < b.y; y += step) s.FillRect(new Rect(a.x, y, b.x - a.x, 0.012f), line);
                if (tiles) for (float x = a.x + step; x < b.x; x += step) s.FillRect(new Rect(x, a.y, 0.012f, b.y - a.y), line);
                else for (int k = 0; k < 26; k++) s.FillRect(new Rect(Mathf.Lerp(a.x, b.x, Mathf.Repeat(k * 0.618f, 1f)), a.y + step * (k % Mathf.Max(1, (int)((b.y - a.y) / step))), 0.012f, step), line);
                if (room == 4 || room == 7 || room == 8 || room == 5)
                {
                    paint.Tilt((a + b) / 2f);
                    var rug = room == 4 ? C(150, 70, 66) : room == 5 ? C(98, 146, 150) : C(104, 86, 128);
                    paint.Plate(0f, 0f, (b.x - a.x) * 0.55f, (b.y - a.y) * 0.5f, 0.1f, rug);
                    paint.Plate(0f, 0f, (b.x - a.x) * 0.55f - 0.12f, (b.y - a.y) * 0.5f - 0.12f, 0.08f, Color.Lerp(rug, Paper, 0.2f));
                }
                Say((a + b) / 2f + new Vector2(0f, room == 4 ? -0.62f : 0f), 3f, 0.3f, House.RoomName(room), 0.15f, new Color(0.12f, 0.1f, 0.14f, 0.5f));
            }
            for (int y = 0; y < House.Tall; y++)
                for (int x = 0; x < House.Wide; x++)
                {
                    if (house[x, y] != House.Furniture || house[x - 1, y] == House.Furniture || house[x, y - 1] == House.Furniture) continue;
                    int w = 1, h = 1;
                    while (house[x + w, y] == House.Furniture) w++;
                    while (house[x, y + h] == House.Furniture) h++;
                    Vector2 a = At(x * House.Cell, y * House.Cell);
                    var wood = Color.Lerp(C(120, 82, 58), C(150, 108, 76), Mathf.Repeat((x * 7 + y * 3) * 0.17f, 1f));
                    s.FillRect(new Rect(a.x + 0.05f, a.y - 0.06f, w * cell, h * cell), new Color(0f, 0f, 0f, 0.25f));
                    s.FillRect(new Rect(a.x, a.y, w * cell, h * cell), Color.Lerp(wood, Ink, 0.35f));
                    s.FillRect(new Rect(a.x + 0.02f, a.y + 0.05f, w * cell - 0.04f, h * cell - 0.07f), wood);
                }
            // The ladder
            var ladder = At(house.LadderX, house.LadderY);
            float glow = dash.Load > 0 ? 0.5f + 0.3f * Mathf.Sin(t * 5f) : 0.18f;
            s.Disc(ladder, Dash.Reach * scale, new Color(1f, 0.85f, 0.4f, glow * 0.35f), 36);
            paint.Tilt(ladder);
            paint.B(0f, 0f, 0.42f, 0.5f, C(40, 34, 42));
            for (int k = -1; k <= 1; k += 2) paint.L(k * 0.13f, -0.27f, k * 0.13f, 0.27f, 0.05f, C(214, 166, 104));
            for (int k = 0; k < 5; k++) paint.L(-0.13f, -0.2f + 0.1f * k, 0.13f, -0.2f + 0.1f * k, 0.04f, C(236, 192, 128));

            Water(cell, clock, t);
            for (int y = 0; y < House.Tall; y++)
                for (int x = 0; x < House.Wide; x++)
                {
                    if (house[x, y] != House.Wall || house[x - 1, y] == House.Wall && x > 0) continue;
                    int w = 1;
                    while (x + w < House.Wide && house[x + w, y] == House.Wall) w++;
                    Vector2 a = At(x * House.Cell, y * House.Cell);
                    // Its side shows only where there is no more wall below
                    for (int k = 0; k < w; k++) if (house[x + k, y - 1] != House.Wall || y == 0) s.FillRect(new Rect(a.x + k * cell, a.y - 0.07f, cell + 0.002f, 0.08f), C(116, 100, 100));
                    s.FillRect(new Rect(a.x, a.y, w * cell + 0.002f, cell + 0.002f), C(226, 214, 196));
                }

            int near = stage == Stage.Dash && !autopilot && dash.Busy <= 0f ? dash.Nearest() : -1;
            float big = Mathf.Max(0.3f, 0.72f * scale);
            for (int k = 0; k < house.Spots.Count; k++)
            {
                if (dash.Gone[k]) continue;
                var spot = house.Spots[k];
                var at = At(spot.X, spot.Y);
                bool hot = k == near;
                if (hot) s.Disc(at + new Vector2(0f, 0.08f), 0.3f, new Color(1f, 1f, 1f, dash.Fits(k) ? 0.5f : 0.15f), 24);
                if (Things.Person(spot.Thing)) paint.FromAbove(Who(spot.Thing), at, big * 1.55f, 90f + 40f * Mathf.Sin(t * 1.4f + k), 0f);
                else paint.Draw(spot.Thing, at - new Vector2(0f, big * 0.38f), big * (hot ? 1.2f : 1f));
                if (!hot) continue;
                Say(at + new Vector2(0f, 0.42f), 2f, 0.3f, $"{Things.Names[(int)spot.Thing]}{(Things.Slots(spot.Thing) == 2 ? "  ··" : "  ·")}", 0.17f, Color.white);
            }
            if (showPlan && autopilot && runner != null)
            {
                Vector2 from = At(dash.X, dash.Y);
                for (int k = 0; k < runner.Plan.Count; k++)
                {
                    int to = runner.Plan[k];
                    var at = to < 0 ? ladder : At(house.Spots[to].X, house.Spots[to].Y);
                    s.ThickLine(from, at, 0.03f, new Color(1f, 0.9f, 0.5f, Mathf.Max(0.15f, 0.8f - 0.05f * k)));
                    from = at;
                }
            }
            // Vera, with what she carries over her head
            var me = At(dash.X, dash.Y);
            paint.FromAbove(0, me, big * 1.7f, facing, walk);
            for (int k = 0; k < dash.Arms.Count; k++)
            {
                var thing = house.Spots[dash.Arms[k]].Thing;
                float a = (facing + 180f + (k - (dash.Arms.Count - 1) / 2f) * 48f) * Mathf.Deg2Rad;
                var at = Things.Person(thing) ? me + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.38f : me + new Vector2((k - (dash.Arms.Count - 1) / 2f) * 0.26f, 0.27f);
                if (Things.Person(thing)) paint.FromAbove(Who(thing), at, big * 1.55f, facing, walk + k);
                else paint.Draw(thing, at, big * 0.8f);
            }
            Head();
        }

        void Water(float cell, float clock, float t)
        {
            if (clock < 10f) return;
            // Two squares at a time; the edge wobbles
            for (int y = 0; y < House.Tall; y += 1)
                for (int x = 0; x < House.Wide; x += 2)
                {
                    float wx = (x + 1f) * House.Cell, wy = (y + 0.5f) * House.Cell;
                    float d = Dash.Depth(house, wx, wy, clock + 1.2f * Mathf.Sin(wx * 1.3f + t * 1.1f) + Mathf.Sin(wy * 1.7f - t * 1.4f));
                    if (d <= 0.004f) continue;
                    Vector2 a = At(x * House.Cell, y * House.Cell);
                    float shine = 0.5f + 0.5f * Mathf.Sin(wx * 2.1f + t * 1.5f + 2f * Mathf.Sin(wy * 1.6f + t * 0.8f));
                    var c = Color.Lerp(C(104, 148, 152), C(44, 84, 108), Mathf.Clamp01(d * 1.6f));
                    c = Color.Lerp(c, C(190, 220, 216), d < 0.025f ? 0.45f : 0.12f * shine);
                    c.a = Mathf.Clamp01(0.35f + d * 0.9f);
                    paint.Shapes.FillRect(new Rect(a.x, a.y, 2f * cell, cell), c);
                    if (shine > 0.9f && d > 0.03f) paint.Shapes.FillRect(new Rect(a.x + cell * 0.3f, a.y + cell * 0.5f, cell * 1.3f, 0.02f), new Color(0.8f, 0.95f, 0.95f, 5f * (shine - 0.9f)));
                }
        }

        void Head()
        {
            var s = paint.Shapes;
            float w = Mathf.Min(8.8f, 2f * half - 0.3f), left = dash.Left;
            paint.Tilt(new Vector2(0f, 4.36f));
            paint.Plate(0f, 0f, w, 1.1f, 0.16f, C(26, 30, 42, 235));
            bool late = left < 10f && stage == Stage.Dash;
            Say(new Vector2(-w / 2f + 0.75f, 4.36f), 1.4f, 0.9f, $"{Mathf.CeilToInt(left)}", 0.72f, late && Mathf.Repeat(left, 1f) > 0.5f ? new Color(1f, 0.35f, 0.25f) : Color.white);
            // The gauge by the river
            float gx = -w / 2f + 1.5f, gw = w - 4.35f;
            paint.Plate(gx + gw / 2f, 0.2f, gw, 0.2f, 0.09f, C(62, 68, 86));
            if (left > 0.5f) paint.Plate(gx + gw * left / Dash.Length / 2f, 0.2f, gw * left / Dash.Length, 0.2f, Mathf.Min(0.09f, gw * left / Dash.Length / 2f), late ? Red : Blue);
            string say = stage == Stage.Ready ? "The river is over the wall. Run!" : stage == Stage.Counting ? "" : whyAge < 1.4f ? whyNot : dash.Load > 0 && dash.AtLadder ? "Up the ladder (Space)" : dash.Load >= Things.Hands ? "Your arms are full: to the ladder" : $"{dash.Saved.Count} things in the attic";
            Say(new Vector2(gx + gw / 2f, 4.13f), gw + 0.3f, 0.4f, say, 0.2f, new Color(0.95f, 0.9f, 0.78f));
            for (int k = 0; k < Things.Hands; k++) paint.Plate(w / 2f - 2.4f + k * 0.62f, 0f, 0.54f, 0.7f, 0.08f, C(62, 68, 86));
            int slot = 0;
            foreach (int k in dash.Arms)
            {
                var thing = house.Spots[k].Thing;
                int many = Things.Slots(thing);
                var at = new Vector2(w / 2f - 2.4f + (slot + (many - 1) / 2f) * 0.62f, 4.36f);
                paint.Tilt(at);
                if (many == 2) paint.Plate(0f, 0f, 1.16f, 0.7f, 0.08f, C(88, 98, 124));
                if (Things.Person(thing)) { paint.Tilt(at + new Vector2(0f, -0.02f), 0f, 1.05f); paint.Head(Who(thing), 0f, 0f, 0f, false, false, 1f); }
                else paint.Draw(thing, at - new Vector2(0f, 0.22f), 0.5f);
                paint.Tilt(new Vector2(0f, 4.36f));
                slot += many;
            }
            if (stage != Stage.Counting) return;
            float a = Mathf.Clamp01(stageAge * 2f);
            paint.Tilt(new Vector2(0f, -0.3f));
            paint.Plate(0f, 0f, w - 0.8f, 5.4f, 0.2f, Faded(C(30, 42, 58, 245), a));
            Say(new Vector2(0f, 1.95f), w, 0.6f, "The water is at the third step", 0.4f, new Color(1f, 0.95f, 0.84f, a));
            Say(new Vector2(0f, 1.42f), w, 0.4f, dash.Saved.Count == 0 ? "Nothing but yourself" : "This is what made it to the attic", 0.22f, new Color(0.75f, 0.82f, 0.86f, a));
            int row = Mathf.Max(6, Mathf.FloorToInt((w - 1.6f) / 0.8f));
            for (int k = 0; k < dash.Saved.Count; k++)
            {
                if (stageAge < 0.3f + k * 0.06f) break;
                var at = new Vector2((k % row - (Mathf.Min(row, dash.Saved.Count) - 1) / 2f) * 0.8f, 0.35f - k / row * 1.15f);
                if (Things.Person(dash.Saved[k])) paint.Figure(Who(dash.Saved[k]), at - new Vector2(0f, 0.12f), 0.58f, 0f, 0, 1f, false);
                else paint.Draw(dash.Saved[k], at, 0.62f);
            }
            if (stageAge > 1f) Say(new Vector2(0f, -2.65f), w, 0.4f, "Click to go up", 0.2f, new Color(1f, 0.95f, 0.84f, 0.6f + 0.3f * Mathf.Sin(Time.time * 3f)));
        }

        // ───────────────────────────── The attic ─────────────────────────────

        const float Sea = -4.05f, Boards = -3.55f, Eaves = -1.5f, Ridge = 1.05f, Side = 4.1f;

        void Upstairs()
        {
            var s = paint.Shapes;
            float t = Time.time, wide = Wide, bob = 0.04f * Mathf.Sin(t * 0.9f), size = Mathf.Min(1f, (half - 0.1f) / (Side + 0.35f));
            bool rain = attic.Rain;
            // From grey to clear as the hills come nearer
            float hope = Mathf.Clamp01((float)attic.Hills / Attic.HillFar), good = stage == Stage.Over && attic.End != End.Lost ? 1f : 0f;
            Color up = Color.Lerp(Color.Lerp(C(66, 82, 102), C(84, 132, 164), hope), C(104, 170, 204), good), down = Color.Lerp(Color.Lerp(C(150, 158, 160), C(236, 206, 164), hope), C(252, 226, 176), good);
            if (rain && good == 0f) { up = Color.Lerp(up, C(52, 60, 74), 0.6f); down = Color.Lerp(down, C(116, 124, 130), 0.6f); }
            for (int i = 0; i < 20; i++) s.FillRect(new Rect(-wide, Mathf.Lerp(5.2f, Sea, (i + 1) / 20f), 2f * wide, 9.25f / 20f + 0.01f), Color.Lerp(up, down, Mathf.Pow(i / 20f, 1.2f)));
            // The hills, small and far, then not so far
            float rise = 0.5f + 1.9f * hope;
            for (int i = 0; i < 6; i++)
            {
                float x = -wide + (i + 0.5f) * wide / 3f;
                paint.Tilt(new Vector2(x + 0.7f * Mathf.Sin(i * 3f), Sea));
                paint.E(0f, 0f, 1.9f + 0.6f * Mathf.Sin(i * 2f), rise * (0.7f + 0.3f * Mathf.Sin(i * 1.7f)), Color.Lerp(down, Color.Lerp(C(88, 104, 116), C(96, 136, 96), hope), 0.35f + 0.45f * hope), 32);
            }
            // What is left of the village, going by
            for (int i = 0; i < 4; i++)
            {
                float x = Mathf.Repeat(i * 5.3f - t * 0.12f - attic.Day * 0.9f, 2f * wide + 3f) - wide - 1.5f;
                paint.Tilt(new Vector2(x, Sea - 0.05f + 0.02f * Mathf.Sin(t + i)));
                var far = Color.Lerp(down, C(80, 74, 84), 0.55f);
                if (i % 2 == 0) { paint.P(far, -0.5f, 0f, 0.5f, 0f, 0f, 0.42f); paint.B(0.25f, 0.3f, 0.1f, 0.3f, far); }
                else { paint.B(0f, 0.4f, 0.32f, 0.9f, far); paint.P(far, -0.22f, 0.85f, 0.22f, 0.85f, 0f, 1.45f); }
            }
            Sheet(Sea + 0.03f, C(92, 124, 134), 0.35f, 0.05f, 0.7f, t);
            House_(bob, size, t);
            People_(bob, size);
            Sheet(Sea - 0.14f, C(64, 98, 112, 225), 0.6f, 0.07f, 1f, t);
            Sheet(Sea - 0.5f, C(46, 78, 96, 240), 0.8f, 0.07f, 1.4f, t + 3f);
            if (rain && stage == Stage.Attic)
                for (int i = 0; i < 110; i++)
                {
                    float x = Mathf.Repeat(i * 1.913f + t * 0.8f, 2f * wide) - wide, y = 5.2f - Mathf.Repeat(i * 0.717f + t * (7f + i % 3), 9.4f);
                    // Not inside: only above the roof
                    if (Mathf.Abs(x) < (Side + 0.3f) * size && y < Roof(x / size) * size + (1f - size) * Boards) continue;
                    s.ThickLine(new Vector2(x, y), new Vector2(x - 0.03f, y + 0.26f), 0.014f, new Color(0.8f, 0.9f, 1f, 0.45f));
                }
            if (stage == Stage.Over) Finale(); else Notebook();
        }

        static float Roof(float x) => Mathf.Lerp(Ridge, Eaves, Mathf.Abs(x) / Side);

        void Sheet(float y, Color c, float waves, float high, float speed, float t)
        {
            const int Steps = 64;
            float wide = Wide, step = 2f * wide / Steps;
            float H(float x) => y + high * (Mathf.Sin(x * waves * 2f + t * speed) + 0.5f * Mathf.Sin(x * waves * 5f - t * speed * 1.4f));
            paint.Tilt(Vector2.zero);
            for (int i = 0; i < Steps; i++)
            {
                float a = -wide + i * step, b = a + step;
                paint.P(c, a, -5.3f, b, -5.3f, b, H(b), a, H(a));
                paint.P(Faded(Color.Lerp(c, Color.white, 0.4f), 0.8f), a, H(a) - 0.03f, b, H(b) - 0.03f, b, H(b), a, H(a));
            }
        }

        Vector2 In(float x, float y, float bob, float size) => new Vector2(x * size, (y - Boards) * size + Boards + bob);

        void House_(float bob, float size, float t)
        {
            void Set() => paint.Tilt(new Vector2(0f, Boards + bob - Boards * size), 0f, size);
            Set();
            Color plank = C(116, 84, 66), dark = C(72, 54, 52), roof = C(158, 76, 62);
            // Walls down into the water, the attic cut open, and the roof
            paint.B(0f, -4.6f, 2f * Side - 0.5f, 2.1f, C(198, 182, 156));
            for (int k = -1; k <= 1; k++) paint.B(k * 2.4f, -4.35f, 0.8f, 0.75f, C(70, 84, 100));
            paint.P(dark, -Side + 0.15f, Boards, Side - 0.15f, Boards, Side - 0.15f, Eaves, 0f, Ridge - 0.08f, -Side + 0.15f, Eaves);
            for (int i = 0; i < 11; i++)
            {
                float x = -Side + 0.3f + i * 0.7f, w = 0.64f, a = Mathf.Min(Roof(x) - 0.12f, Roof(x + w) - 0.12f);
                paint.P(Color.Lerp(plank, dark, 0.35f + 0.2f * Mathf.Repeat(i * 0.61f, 1f)), x, Boards, x + w, Boards, x + w, Roof(x + w) - 0.14f, x, Roof(x) - 0.14f);
            }
            // A round window, with the light coming in
            paint.E(0f, -0.35f, 0.5f, 0.5f, C(178, 140, 100), 28);
            paint.E(0f, -0.35f, 0.41f, 0.41f, attic.Rain ? C(136, 152, 164) : C(216, 226, 214), 28);
            paint.B(0f, -0.35f, 0.06f, 0.82f, C(178, 140, 100)); paint.B(0f, -0.35f, 0.82f, 0.06f, C(178, 140, 100));
            paint.P(new Color(1f, 0.95f, 0.75f, attic.Rain ? 0.05f : 0.13f), -0.35f, -0.6f, 0.35f, -0.6f, 1.5f, Boards, -0.7f, Boards);
            paint.B(0f, Boards - 0.1f, 2f * Side + 0.1f, 0.22f, C(150, 112, 82));
            for (int k = -1; k <= 1; k += 2)
            {
                paint.L(k * (Side - 0.2f), Boards, k * (Side - 0.2f), Eaves, 0.16f, C(150, 112, 82));
                paint.P(roof, k * (Side + 0.4f), Eaves - 0.32f, k * (Side + 0.45f), Eaves - 0.08f, 0f, Ridge + 0.16f, 0f, Ridge - 0.12f);
                for (int i = 0; i < 9; i++) { float a = i / 9f; paint.L(k * (Side + 0.42f) * (1f - a), Mathf.Lerp(Eaves - 0.2f, Ridge + 0.03f, a) - 0.1f, k * (Side + 0.42f) * (1f - a), Mathf.Lerp(Eaves - 0.2f, Ridge + 0.03f, a) + 0.12f, 0.03f, Color.Lerp(roof, Ink, 0.3f)); }
                paint.L(k * 1.75f, Roof(1.75f) - 0.15f, k * 1.75f, Boards, 0.1f, C(134, 98, 74));
            }
            if (attic.Has(Thing.Tarp)) paint.P(C(84, 142, 196), 0.9f, Roof(0.9f) + 0.13f, 3.2f, Roof(3.2f) + 0.1f, 3.35f, Roof(3.35f) + 0.24f, 0.9f, Roof(0.9f) + 0.28f);
            if (attic.Has(Thing.Radio)) { paint.L(-1f, Roof(1f), -1f, Roof(1f) + 0.8f, 0.03f, Steel); for (int k = 0; k < 3; k++) paint.L(-1.2f + 0.05f * k, Roof(1f) + 0.45f + 0.13f * k, -0.8f - 0.05f * k, Roof(1f) + 0.45f + 0.13f * k, 0.025f, Steel); }
            // Two shelves with everything there is
            Shelf(-1f, bob, size, true);
            Shelf(1f, bob, size, false);
            if (attic.Has(Thing.Lamp))
            {
                var hook = In(-1.05f, -0.9f, bob, size);
                float swing = 5f * Mathf.Sin(t * 0.9f);
                paint.Shapes.Disc(hook + new Vector2(0f, -0.1f), 0.95f * size, new Color(1f, 0.8f, 0.4f, 0.1f + 0.01f * Mathf.Sin(t * 9f)), 30);
                paint.Draw(Thing.Lamp, hook - new Vector2(0f, 0.4f * size), 0.5f * size, 1f, swing);
            }
        }

        void Shelf(float side, float bob, float size, bool supplies)
        {
            for (int k = 0; k < 2; k++)
            {
                paint.Tilt(In(side * 2.95f, -2.1f - 0.72f * k, bob, size), 0f, size);
                paint.B(0f, -0.03f, 1.8f, 0.07f, C(176, 134, 96));
            }
            if (supplies)
            {
                Row(Thing.Water, attic.Water, -2.1f);
                Row(Thing.Food, attic.Food, -2.82f);
                return;
            }
            int n = 0;
            for (var t = Thing.Medicine; t <= Thing.Guitar; t++)
            {
                if (!attic.Has(t) || t == Thing.Lamp || t == Thing.Tarp) continue;
                // Long things lean on the wall underneath, the rest go on the boards
                bool tall = t == Thing.Oars || t == Thing.Rod || t == Thing.Guitar || t == Thing.Axe;
                if (tall) { paint.Draw(t, In(side * (2.45f + 0.4f * (t == Thing.Oars ? 0 : t == Thing.Rod ? 1 : t == Thing.Guitar ? 2 : 3)), Boards + 0.02f, bob, size), 0.52f * size); continue; }
                paint.Draw(t, In(side * (2.3f + 0.42f * (n % 4)), n < 4 ? -2.1f : -2.82f, bob, size), 0.42f * size);
                n++;
            }

            void Row(Thing t, int many, float y)
            {
                int shown = Mathf.Min(many, 10);
                for (int k = 0; k < shown; k++) paint.Draw(t, In(-3.4f + 0.14f * k, y, bob, size), 0.42f * size);
                paint.Tilt(In(-3.74f, y + 0.15f, bob, size), 0f, size);
                paint.E(0f, 0f, 0.2f, 0.17f, many == 0 ? Red : C(36, 32, 42));
                Say(In(-3.74f, y + 0.15f, bob, size), 0.6f, 0.4f, many.ToString(), 0.2f * size, Color.white);
            }
        }

        void People_(float bob, float size)
        {
            bool mine = stage == Stage.Attic && !autopilot && !frozen;
            for (int k = 0; k < attic.People.Count; k++)
            {
                var p = attic.People[k];
                if (!p.Here) continue;
                int who = Who(p.Is);
                float x = shownX[k];
                var foot = In(x, Boards, bob, size);
                var name = foot + new Vector2(0f, -0.34f * size);
                if (p.Away > 0)
                {
                    paint.Tilt(foot + new Vector2(0f, 0.5f * size), 0f, size);
                    paint.Head(who, 0f, 0.2f, 0f, false, false, 0f, 0.28f);
                    Say(foot + new Vector2(0f, 0.25f * size), 1.4f, 0.3f, "out", 0.17f * size, new Color(1f, 1f, 1f, 0.5f));
                    continue;
                }
                bool ill = p.Sick > 0, down = p.Sick > 0 || p.Hurt > 3;
                float want = Mathf.Clamp((mouse.x - foot.x) * 0.5f, -1f, 1f);
                look[k] = Mathf.Lerp(look[k], mine ? want : Mathf.Sin(Time.time * 0.5f + k * 2f), 0.1f);
                paint.Figure(who, foot, 0.92f * size, look[k], down ? 2 : p.Weak || p.Spirit < 2.5f ? 1 : 0, Mathf.Clamp(p.Spirit / 4f - 1f, -1f, 1f), ill);
                if (p.Hurt > 0) { paint.Tilt(foot + new Vector2(0.2f, (down ? 0.4f : 0.75f) * size), 20f, size); paint.B(0f, 0f, 0.22f, 0.09f, Color.white); paint.B(0f, 0f, 0.07f, 0.09f, Red); }
                if (attic.Going == p) Say(foot + new Vector2(0f, 1.72f * size), 1.6f, 0.3f, "takes the door", 0.16f * size, new Color(1f, 0.86f, 0.45f));
                // What each one needs is also what one gives: a glass, a bread, a plaster, the door
                paint.Tilt(name, 0f, size);
                paint.Plate(0f, 0f, 1.2f, 0.4f, 0.12f, C(34, 30, 40, 225));
                bool sore = p.Hurt + p.Sick > 0;
                if (Need(name + new Vector2(-0.42f * size, 0f), size, 0, 1f - p.Thirst / 4f, p.Drink, mine)) { p.Drink = !p.Drink && Given(true) < attic.Water; }
                if (Need(name + new Vector2(-0.14f * size, 0f), size, 1, 1f - p.Hunger / 7f, p.Eat, mine)) { p.Eat = !p.Eat && Given(false) < attic.Food; }
                if (Need(name + new Vector2(0.14f * size, 0f), size, 2, sore ? 0f : p.Spirit / 10f, attic.Healing == p, mine && sore && attic.Medicine > 0, sore)) attic.Healing = attic.Healing == p ? null : p;
                if (Need(name + new Vector2(0.42f * size, 0f), size, 3, p.Fit ? 1f : 0f, attic.Going == p, mine && p.Fit)) attic.Going = attic.Going == p ? null : p;
            }
        }

        int Given(bool water)
        {
            int n = 0;
            foreach (var p in attic.People) if (p.Inside && (water ? p.Drink : p.Eat)) n++;
            return n;
        }

        bool Need(Vector2 at, float size, int what, float full, bool on, bool can, bool sore = false)
        {
            bool hot = can && Over(at, 0.27f * size, 0.38f * size);
            full = Mathf.Clamp01(full);
            paint.Tilt(at, 0f, size);
            if (on) paint.E(0f, 0f, 0.155f, 0.155f, C(250, 206, 96));
            else if (hot) paint.E(0f, 0f, 0.155f, 0.155f, C(110, 108, 126));
            var empty = on ? C(120, 96, 60) : C(82, 80, 96);
            var tone = full < 0.3f ? Red : full < 0.55f ? Gold : Green;
            if (on) tone = Color.Lerp(tone, Ink, 0.35f);
            switch (what)
            {
                case 0:
                    paint.P(empty, 0f, 0.15f, 0.09f, -0.01f, -0.09f, -0.01f); paint.E(0f, -0.04f, 0.095f, 0.09f, empty, 14);
                    float s = Mathf.Lerp(0.35f, 1f, full);
                    paint.Tilt(at - new Vector2(0f, 0.13f * (1f - s) * size), 0f, size * s);
                    paint.P(tone, 0f, 0.15f, 0.09f, -0.01f, -0.09f, -0.01f); paint.E(0f, -0.04f, 0.095f, 0.09f, tone, 14);
                    break;
                case 1:
                    paint.Plate(0f, -0.02f, 0.22f, 0.17f, 0.05f, empty); paint.E(0f, 0.06f, 0.12f, 0.05f, empty, 14);
                    if (full > 0.08f) paint.Plate(-0.11f + 0.11f * full, -0.02f, 0.22f * full, 0.17f, Mathf.Min(0.05f, 0.1f * full), tone);
                    break;
                case 2:
                    if (sore) { paint.B(0f, 0f, 0.22f, 0.08f, on ? Color.white : Red); paint.B(0f, 0f, 0.08f, 0.22f, on ? Color.white : Red); break; }
                    paint.E(0f, 0f, 0.11f, 0.11f, tone, 16);
                    paint.E(-0.035f, 0.03f, 0.014f, 0.018f, Ink, 8); paint.E(0.035f, 0.03f, 0.014f, 0.018f, Ink, 8);
                    float m = (full - 0.45f) * 0.06f;
                    paint.L(-0.05f, -0.035f + m, 0f, -0.035f - m, 0.017f, Ink); paint.L(0f, -0.035f - m, 0.05f, -0.035f + m, 0.017f, Ink);
                    break;
                default:
                    var c = full > 0.5f ? on ? Ink : C(196, 146, 98) : empty;
                    paint.P(c, -0.12f, -0.07f, 0.12f, -0.07f, 0.09f, -0.13f, -0.09f, -0.13f);
                    paint.L(0f, -0.07f, 0f, 0.14f, 0.02f, c); paint.P(c, 0.02f, 0.14f, 0.02f, -0.03f, 0.12f, -0.03f);
                    break;
            }
            if (hot) Say(at + new Vector2(0f, 0.33f * size), 2.4f, 0.3f, what == 0 ? "Water" : what == 1 ? "Food" : what == 2 ? "Medicine" : $"To: {Attic.Places[attic.Place].ToLowerInvariant()}", 0.16f, Color.white);
            if (!hot || !pressed) return false;
            sounds.Play("choose", 0.5f);
            return true;
        }

        void Notebook()
        {
            float w = Mathf.Min(8.8f, 2f * half - 0.3f), page = w / 2f, y = 3.1f, h = 3.5f;
            var ink = new Color(0.2f, 0.16f, 0.2f);
            var soft = new Color(0.45f, 0.36f, 0.34f);
            paint.Tilt(new Vector2(0f, y));
            paint.Plate(0.06f, -0.08f, w + 0.1f, h + 0.1f, 0.12f, C(60, 44, 44, 200));
            paint.Plate(-page / 2f, 0f, page, h, 0.08f, Paper); paint.Plate(page / 2f, 0f, page, h, 0.08f, C(250, 242, 224));
            for (int k = 0; k < 6; k++) paint.B(-0.03f - 0.03f * k, 0f, 0.03f, h - 0.04f, new Color(0.3f, 0.2f, 0.15f, 0.14f - 0.022f * k));
            for (int k = 0; k < 9; k++) paint.B(0f, h / 2f - 0.75f - 0.3f * k, w - 0.4f, 0.008f, new Color(0.35f, 0.5f, 0.65f, 0.25f));
            Say(new Vector2(-page / 2f, y + h / 2f - 0.34f), page - 0.5f, 0.5f, $"Day {attic.Day}", 0.34f, ink, TextAnchor.MiddleLeft);
            string left = attic.Diary.Count == 0 && attic.Day > 1 ? "A quiet night. The water said what it always says." : attic.Diary.Count == 0 ? "We are in the attic. The house came off its stones in the night, and floats. Nobody can say why. We have what we have." : string.Join("\n", attic.Diary);
            Say(new Vector2(-page / 2f, y - 0.32f), page - 0.5f, h - 0.85f, left, left.Length > 260 ? 0.165f : left.Length > 170 ? 0.185f : 0.205f, ink, TextAnchor.UpperLeft, false);
            // How near each way out is
            string ways = $"Hills {100 * attic.Hills / Attic.HillFar} %" + (attic.BoatDay > 0 ? $"   ·   the boat comes on day {attic.BoatDay}" : attic.Heard > 0 ? $"   ·   radio {attic.Heard} of {Attic.Clues}" : "") + (attic.Rain ? "   ·   rain" : "");
            Say(new Vector2(page / 2f, y + h / 2f - 0.34f), page - 0.4f, 0.4f, ways, 0.165f, soft, TextAnchor.MiddleRight);
            bool mine = !autopilot && !frozen;
            if (attic.Today == null) Say(new Vector2(page / 2f, y + 0.55f), page - 0.5f, 1.2f, attic.Day == 1 ? "Water and food go by the head: the glass and the bread under each of us. Nobody lasts more than four days without water." : "Nothing today. Water on all sides, and a duck.", 0.205f, ink, TextAnchor.UpperLeft, false);
            else
            {
                Say(new Vector2(page / 2f, y + 0.72f), page - 0.5f, 0.95f, attic.Today.Text, 0.205f, ink, TextAnchor.UpperLeft, false);
                for (int k = 0; k < attic.Today.Choices.Length; k++)
                {
                    var c = attic.Today.Choices[k];
                    bool can = attic.Can(c), on = attic.Answer == c;
                    var at = new Vector2(page / 2f, y + 0.05f - 0.46f * k);
                    float bw = page - 0.5f;
                    bool hot = mine && can && Over(at, bw, 0.42f);
                    paint.Tilt(at);
                    paint.Plate(0f, 0f, bw, 0.4f, 0.09f, on ? C(238, 188, 88) : hot ? C(222, 206, 176) : can ? C(234, 222, 196) : C(238, 230, 214));
                    if (c.Needs.HasValue)
                    {
                        if (Things.Person(c.Needs.Value)) { paint.Tilt(at + new Vector2(-bw / 2f + 0.25f, 0f), 0f, 0.6f); paint.Head(Who(c.Needs), 0f, 0f, 0f, false, false, 1f); }
                        else paint.Draw(c.Needs.Value, at + new Vector2(-bw / 2f + 0.25f, -0.14f), 0.3f, can ? 1f : 0.35f);
                    }
                    Say(at + new Vector2(0.18f, 0f), bw - 0.6f, 0.4f, c.Text + (can ? "" : $"  (no {Things.Names[(int)c.Needs.Value].ToLowerInvariant()})"), 0.185f, can ? ink : new Color(0.2f, 0.16f, 0.2f, 0.4f), TextAnchor.MiddleLeft);
                    if (hot && pressed) { attic.Answer = on ? null : c; sounds.Play("choose", 0.5f); }
                }
            }
            var end = new Vector2(page - 1.05f, y - h / 2f + 0.28f);
            bool over = mine && Over(end, 1.8f, 0.4f);
            paint.Tilt(end);
            paint.Plate(0f, 0f, 1.8f, 0.4f, 0.1f, over ? C(96, 130, 160) : C(66, 92, 118));
            Say(end, 1.8f, 0.4f, "Until tomorrow", 0.18f, Color.white);
            if (over && pressed) Night();
            if (stage != Stage.Attic || !attic.Has(Thing.Oars)) return;
            var row = new Vector2(page - 2.75f, end.y);
            bool rowHot = mine && Over(row, 1.3f, 0.4f);
            paint.Tilt(row);
            paint.Plate(0f, 0f, 1.4f, 0.4f, 0.1f, attic.Row ? C(238, 188, 88) : rowHot ? C(222, 206, 176) : C(234, 222, 196));
            Say(row, 1.4f, 0.4f, attic.Row ? "Rowing" : "Row today", 0.18f, ink);
            if (rowHot && pressed) { attic.Row = !attic.Row; sounds.Play("choose", 0.5f); }
        }

        void Finale()
        {
            float w = Mathf.Min(8.2f, 2f * half - 0.4f), a = Mathf.Clamp01(stageAge);
            bool lost = attic.End == End.Lost;
            paint.Tilt(new Vector2(0f, 3.05f));
            paint.Plate(0f, 0f, w, 3.4f, 0.16f, Faded(lost ? C(40, 38, 50, 245) : C(250, 240, 216, 245), a));
            var ink = lost ? new Color(0.95f, 0.9f, 0.84f, a) : new Color(0.22f, 0.17f, 0.18f, a);
            string title = attic.End == End.Engine ? "The engine came down" : attic.End == End.Boat ? "The boat was on time" : attic.End == End.Hills ? "Grass" : "An empty attic, adrift";
            Say(new Vector2(0f, 4.3f), w, 0.6f, title, 0.4f, ink);
            Say(new Vector2(0f, 3.62f), w - 0.8f, 0.7f, attic.Diary.Count > 0 ? attic.Diary[attic.Diary.Count - 1] : "", 0.22f, ink, bold: false);
            for (int k = 0; k < 4; k++)
            {
                var p = attic.People.Find(o => Who(o.Is) == k);
                var at = new Vector2((k - 1.5f) * w / 4.6f, 2.72f);
                bool safe = p != null && p.Here && !lost;
                paint.Tilt(at, 0f, 1.25f);
                paint.Head(k, 0f, 0f, 0f, false, !safe, safe ? 1f : -1f, safe ? a : 0.3f * a);
                Say(at + new Vector2(0f, -0.52f), w / 4.6f, 0.3f, k == 0 ? "Vera" : Things.Names[(int)Thing.Otto + k - 1], 0.2f, ink);
                Say(at + new Vector2(0f, -0.76f), w / 4.4f, 0.3f, p == null ? "left downstairs" : safe ? "safe" : p.Fate ?? "", 0.155f, ink, bold: false);
            }
            Say(new Vector2(0f, 1.6f), w, 0.3f, $"{attic.Day} days  ·  click for another house", 0.18f, new Color(ink.r, ink.g, ink.b, a * (0.6f + 0.25f * Mathf.Sin(Time.time * 3f))));
        }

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
            PanelGUI.Title("High Water", "One minute, then many days");
            PanelGUI.Header(stage <= Stage.Counting ? "The minute" : "The attic");
            if (stage <= Stage.Counting)
            {
                PanelGUI.Value("Carrying", $"{dash.Load} of {Things.Hands}");
                PanelGUI.Value("Your speed now", $"{Dash.Speed(dash.Load, Dash.Depth(house, dash.X, dash.Y, dash.Clock)):0.0} m/s");
                PanelGUI.Value("Water where you stand", $"{100f * Dash.Depth(house, dash.X, dash.Y, dash.Clock):0} cm");
            }
            else
            {
                PanelGUI.Value("Day", attic.Day.ToString());
                PanelGUI.Value("Water, food, medicine", $"{attic.Water}, {attic.Food}, {attic.Medicine}");
                PanelGUI.Value("Nearer the hills", $"{attic.Hills} of {Attic.HillFar}");
            }
            PanelGUI.Value("Most people rescued", $"{best} of 4");
            bool was = autopilot;
            autopilot = PanelGUI.Toggle("Autopilot (P)", autopilot);
            if (autopilot != was) { runner = null; frozen = false; }
            if (autopilot)
            {
                mind = PanelGUI.Toolbar(mind, MindNames);
                showPlan = PanelGUI.Toggle("Show the plan", showPlan);
                if (runner != null) PanelGUI.Value("Orders looked at", $"{runner.Looked:N0}");
                pace = PanelGUI.Slider("Seconds per day", pace, 0.05f, 4f, "0.0");
            }
            if (PanelGUI.Button("Another house (N)")) { seed++; frozen = false; Restart(); }

            PanelGUI.Header("What is each thing worth?");
            if (lab == null) { if (PanelGUI.Button("Measure: 9,500 attics")) lab = new Lab(250); }
            else
            {
                var order = new List<Thing>();
                for (var t = Thing.Water; t <= Thing.Pip; t++) order.Add(t);
                order.Sort((a, b) => lab.Worth(b).CompareTo(lab.Worth(a)));
                float most = Mathf.Max(0.05f, lab.Worth(order[0]));
                for (int k = 0; k < 12; k++)
                {
                    var r = PanelGUI.Reserve(17f);
                    float s = PanelGUI.Scale, worth = Mathf.Max(0f, lab.Worth(order[k]));
                    GUI.Label(new Rect(r.x, r.y - 3f * s, 100f * s, r.height + 6f * s), Things.Names[(int)order[k]], LabSkin.Label(13, s, FontStyle.Normal, new Color(0.8f, 0.8f, 0.82f), TextAnchor.MiddleLeft));
                    var bar = new Rect(r.x + 100f * s, r.y + 3f * s, r.width - 150f * s, r.height - 6f * s);
                    GUI.color = new Color(1f, 1f, 1f, 0.08f);
                    GUI.DrawTexture(bar, Texture2D.whiteTexture);
                    GUI.color = Blue.gamma;
                    GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * worth / most, bar.height), Texture2D.whiteTexture);
                    GUI.color = Color.white;
                    GUI.Label(new Rect(bar.xMax + 4f * s, r.y - 3f * s, 46f * s, r.height + 6f * s), $"{worth:0.00}", LabSkin.Label(13, s, FontStyle.Bold, Color.white, TextAnchor.MiddleRight));
                }
                PanelGUI.Muted($"People rescued with it minus without it, everything else and the luck being the same. {(lab.Over ? "" : $"{100 * lab.Done / lab.Many} %")}");
            }
            PanelGUI.Header("Settings");
            sounds.Volume = PanelGUI.Slider("Sound", sounds.Volume, 0f, 1f, "0.00");
            PanelGUI.End();
        }
    }
}
