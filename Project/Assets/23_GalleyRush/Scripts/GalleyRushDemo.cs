// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Prototypes.Shared;

namespace Prototypes.GalleyRush
{
    /// <summary> A shift in a ship's galley: one or two players cook with a crew that works around them </summary>
    [DemoScene("GR_GalleyRush")]
    public class GalleyRushDemo : MonoBehaviour
    {
        const float ShiftLength = 180f;
        static readonly Color[] CookColors = { new Color(0.35f, 0.75f, 1f), new Color(1f, 0.6f, 0.3f) };

        Kitchen kitchen;
        Crew crew;
        int seed = 1, best;
        bool autopilot, twoPlayers, over;
        float accumulator, speed = 1f;
        readonly bool[] pressed = new bool[2];

        ShapeBatch shapes;
        Camera2D camera2D;

        void Awake()
        {
            shapes = new ShapeBatch();
            var cam = Camera.main;
            if (cam != null)
            {
                if (!cam.TryGetComponent(out camera2D)) camera2D = cam.gameObject.AddComponent<Camera2D>();
                cam.backgroundColor = new Color32(20, 28, 40, 255);
                camera2D.AllowPan = false;
                camera2D.View = new Rect(-0.8f, -1.2f, 11.6f, 10.4f);
            }
            autopilot = Array.IndexOf(Environment.GetCommandLineArgs(), "-grBot") >= 0;
            if (autopilot) speed = 1.5f;
            Restart();
        }

        void OnDestroy() => shapes?.Dispose();

        void Restart()
        {
            kitchen = new Kitchen(seed);
            crew = new Crew(kitchen);
            over = false;
            accumulator = 0f;
        }

        bool Human(int cook) => !autopilot && (cook == 0 || twoPlayers);

        void Update()
        {
            if (LabInput.KeyDown(Key.P)) autopilot = !autopilot;
            if (LabInput.KeyDown(Key.R)) Restart();
            if (over) return;
            // Presses are kept until a step reads them, so none is lost between two steps
            if (LabInput.KeyDown(Key.Space)) pressed[0] = true;
            if (LabInput.KeyDown(Key.Enter)) pressed[1] = true;

            accumulator += Mathf.Min(Time.deltaTime, 0.1f) * speed;
            while (accumulator >= Kitchen.Dt && !over)
            {
                accumulator -= Kitchen.Dt;
                var inputs = crew.Decide(c => !Human(c.Id));
                if (Human(0)) inputs[0] = Read(0, Key.A, Key.D, Key.S, Key.W, Key.E);
                if (Human(1)) inputs[1] = Read(1, Key.LeftArrow, Key.RightArrow, Key.DownArrow, Key.UpArrow, Key.RightShift);
                kitchen.Step(inputs);
                if (kitchen.Time >= ShiftLength)
                {
                    over = true;
                    best = Mathf.Max(best, kitchen.Score);
                }
            }
        }

        CookInput Read(int cook, Key left, Key right, Key down, Key up, Key work)
        {
            kitchen.Cooks[cook].Doing = "";
            var i = new CookInput
            {
                Dx = (LabInput.KeyHeld(right) ? 1 : 0) - (LabInput.KeyHeld(left) ? 1 : 0),
                Dy = (LabInput.KeyHeld(up) ? 1 : 0) - (LabInput.KeyHeld(down) ? 1 : 0),
                Work = LabInput.KeyHeld(work)
            };
            if (!kitchen.Cooks[cook].Moving)
            {
                i.Interact = pressed[cook];
                pressed[cook] = false;
            }
            return i;
        }

        // ───────────────────────────── Drawing ─────────────────────────────

        void LateUpdate()
        {
            shapes.Clear();
            for (int y = 0; y < kitchen.H; y++)
                for (int x = 0; x < kitchen.W; x++) DrawTile(kitchen.At(x, y));
            foreach (var c in kitchen.Cooks)
                if (Human(c.Id) && kitchen.At(c.FrontX, c.FrontY)?.Kind != Tile.Floor && !c.Moving)
                    shapes.Rect(new Rect(c.FrontX - 0.48f, c.FrontY - 0.48f, 0.96f, 0.96f), Color.white);
            foreach (var c in kitchen.Cooks) DrawCook(c);
            for (int i = 0; i < kitchen.Orders.Count; i++) DrawOrder(kitchen.Orders[i], i);
            shapes.Render();
        }

        void Box(float x, float y, float w, float h, Color color) => shapes.FillRect(new Rect(x - w / 2f, y - h / 2f, w, h), color);

        void DrawTile(Station s)
        {
            float x = s.X, y = s.Y;
            if (s.Kind == Tile.Floor)
            {
                Box(x, y, 1f, 1f, (s.X + s.Y) % 2 == 0 ? new Color(0.36f, 0.42f, 0.5f) : new Color(0.33f, 0.385f, 0.465f));
                return;
            }
            Box(x, y, 1f, 1f, new Color(0.3f, 0.19f, 0.12f));
            Box(x, y + 0.04f, 0.94f, 0.88f, new Color(0.56f, 0.38f, 0.24f));
            switch (s.Kind)
            {
                case Tile.Crate:
                    Box(x, y + 0.04f, 0.8f, 0.74f, new Color(0.36f, 0.24f, 0.14f));
                    DrawFood(s.Crate, Prep.Raw, new Vector2(x - 0.16f, y - 0.06f), 0.75f);
                    DrawFood(s.Crate, Prep.Raw, new Vector2(x + 0.17f, y + 0.12f), 0.75f);
                    break;
                case Tile.Board:
                    Box(x, y + 0.04f, 0.76f, 0.62f, new Color(0.88f, 0.76f, 0.55f));
                    Box(x + 0.3f, y + 0.12f, 0.06f, 0.36f, new Color(0.85f, 0.88f, 0.92f));
                    Box(x + 0.3f, y - 0.13f, 0.07f, 0.16f, new Color(0.2f, 0.2f, 0.24f));
                    break;
                case Tile.Stove:
                    Box(x, y + 0.04f, 0.86f, 0.8f, new Color(0.2f, 0.21f, 0.25f));
                    bool hot = s.Item != null;
                    shapes.Disc(new Vector2(x, y + 0.04f), 0.34f, hot ? new Color(1f, 0.4f, 0.12f) : new Color(0.32f, 0.33f, 0.38f));
                    shapes.Disc(new Vector2(x, y + 0.04f), 0.28f, new Color(0.12f, 0.12f, 0.15f));
                    break;
                case Tile.Plates:
                    for (int i = 0; i < 3; i++) DrawPlate(new Vector2(x, y - 0.06f + i * 0.08f));
                    break;
                case Tile.Window:
                    Box(x, y + 0.04f, 0.86f, 0.8f, new Color(0.2f, 0.55f, 0.4f));
                    for (int i = -1; i <= 1; i++) Box(x + i * 0.27f, y + 0.04f, 0.13f, 0.8f, new Color(0.85f, 0.95f, 0.9f));
                    break;
                case Tile.Trash:
                    shapes.Disc(new Vector2(x, y + 0.04f), 0.34f, new Color(0.45f, 0.48f, 0.52f));
                    shapes.Disc(new Vector2(x, y + 0.04f), 0.26f, new Color(0.12f, 0.13f, 0.15f));
                    break;
            }
            if (s.Item == null) return;
            var at = new Vector2(x, y + 0.04f);
            DrawItem(s.Item, at);
            var it = s.Item;
            if (s.Kind == Tile.Board && it.Choppable && it.Progress > 0f) Bar(at, it.Progress, new Color(0.5f, 1f, 0.5f));
            if (s.Kind == Tile.Stove && it.Prep == Prep.Raw) Bar(at, it.Progress, new Color(0.5f, 1f, 0.5f));
            if (s.Kind == Tile.Stove && it.Prep == Prep.Cooked) Bar(at, it.Burn, new Color(1f, 0.35f, 0.2f));
            if (s.Kind == Tile.Stove && it.Prep == Prep.Burnt)
                for (int i = 0; i < 3; i++)
                {
                    float r = Mathf.Repeat(Time.time * 0.5f + i / 3f, 1f);
                    shapes.Disc(at + new Vector2(Mathf.Sin(r * 6f + i) * 0.1f, r * 0.8f), 0.1f + r * 0.12f, new Color(0.1f, 0.1f, 0.1f, 0.6f * (1f - r)));
                }
        }

        void Bar(Vector2 at, float t, Color color)
        {
            Box(at.x, at.y + 0.42f, 0.76f, 0.13f, new Color(0f, 0f, 0f, 0.8f));
            float w = 0.7f * Mathf.Clamp01(t);
            shapes.FillRect(new Rect(at.x - 0.35f, at.y + 0.385f, w, 0.07f), color);
        }

        void DrawPlate(Vector2 at)
        {
            shapes.Disc(at, 0.31f, new Color(0.62f, 0.66f, 0.72f));
            shapes.Disc(at, 0.28f, new Color(0.95f, 0.96f, 0.98f));
            shapes.Disc(at, 0.2f, new Color(0.86f, 0.89f, 0.93f));
        }

        static readonly Vector2[] OnPlate = { new Vector2(-0.12f, 0.1f), new Vector2(0.12f, 0.1f), new Vector2(-0.12f, -0.1f), new Vector2(0.12f, -0.1f) };

        void DrawItem(Item i, Vector2 at)
        {
            if (!i.IsPlate)
            {
                DrawFood(i.Food, i.Prep, at, 1f);
                return;
            }
            DrawPlate(at);
            for (int k = 0; k < i.On.Count; k++) DrawFood(i.On[k].Food, i.On[k].Prep, at + OnPlate[k], 0.62f);
        }

        void DrawFood(Food f, Prep p, Vector2 at, float s)
        {
            switch (f)
            {
                case Food.Tomato:
                    var red = new Color(0.92f, 0.24f, 0.18f);
                    if (p == Prep.Raw)
                    {
                        shapes.Disc(at, 0.2f * s, red);
                        shapes.Disc(at + new Vector2(0f, 0.12f) * s, 0.07f * s, new Color(0.25f, 0.6f, 0.25f));
                    }
                    else
                        for (int i = -1; i <= 1; i++)
                        {
                            var c = at + new Vector2(i * 0.12f, i * 0.04f) * s;
                            shapes.Disc(c, 0.13f * s, red);
                            shapes.Disc(c, 0.08f * s, new Color(1f, 0.6f, 0.5f));
                        }
                    break;
                case Food.Lettuce:
                    if (p == Prep.Raw)
                    {
                        shapes.Disc(at, 0.23f * s, new Color(0.3f, 0.65f, 0.25f));
                        shapes.Disc(at + new Vector2(0.03f, 0.03f) * s, 0.14f * s, new Color(0.6f, 0.88f, 0.42f));
                    }
                    else
                        for (int i = 0; i < 5; i++)
                        {
                            var o = new Vector2(Mathf.Cos(i * 1.26f), Mathf.Sin(i * 1.26f)) * 0.13f * s;
                            shapes.ThickLine(at + o * 0.3f, at + o * 1.6f, 0.09f * s, i % 2 == 0 ? new Color(0.45f, 0.8f, 0.32f) : new Color(0.62f, 0.9f, 0.45f));
                        }
                    break;
                case Food.Bread:
                    shapes.Disc(at, 0.22f * s, new Color(0.8f, 0.52f, 0.22f));
                    shapes.Disc(at + new Vector2(0f, 0.03f) * s, 0.17f * s, new Color(0.95f, 0.73f, 0.4f));
                    break;
                default:
                    var meat = p == Prep.Raw ? new Color(0.9f, 0.42f, 0.45f) : p == Prep.Burnt ? new Color(0.08f, 0.07f, 0.07f) : new Color(0.45f, 0.24f, 0.12f);
                    shapes.Disc(at, 0.21f * s, meat * 0.75f);
                    shapes.Disc(at, 0.17f * s, meat);
                    break;
            }
        }

        static Vector2 Position(Cook c) => Vector2.Lerp(new Vector2(c.FromX, c.FromY), new Vector2(c.X, c.Y), c.Move);

        void DrawCook(Cook c)
        {
            var at = Position(c);
            var face = new Vector2(c.FaceX, c.FaceY);
            var side = new Vector2(-face.y, face.x);
            var color = CookColors[c.Id];
            shapes.Disc(at + new Vector2(0.03f, -0.05f), 0.36f, new Color(0f, 0f, 0f, 0.3f));
            float chop = c.Working ? Mathf.Abs(Mathf.Sin(Time.time * 14f)) * 0.14f : 0f;
            shapes.ThickLine(at + side * 0.27f, at + side * 0.16f + face * (0.42f - chop), 0.13f, color);
            shapes.ThickLine(at - side * 0.27f, at - side * 0.16f + face * (0.42f + chop - 0.1f), 0.13f, color);
            shapes.Disc(at, 0.33f, color);
            // A chef's hat seen from above
            shapes.Disc(at, 0.24f, new Color(0.86f, 0.88f, 0.92f));
            for (int i = 0; i < 5; i++)
                shapes.Disc(at + new Vector2(Mathf.Cos(i * 1.257f), Mathf.Sin(i * 1.257f)) * 0.12f, 0.11f, new Color(0.98f, 0.98f, 1f));
            if (c.Held != null) DrawItem(c.Held, at + face * 0.46f);
        }

        const float CardWidth = 2.6f, CardTop = 8.7f;

        void DrawOrder(Order o, int i)
        {
            float x = -0.5f + i * (CardWidth + 0.13f);
            float t = o.Left / o.Patience;
            shapes.FillRect(new Rect(x, CardTop - 1.7f, CardWidth, 1.7f), new Color(0.94f, 0.92f, 0.85f));
            shapes.FillRect(new Rect(x, CardTop - 0.14f, CardWidth, 0.14f), new Color(0.6f, 0.58f, 0.52f));
            shapes.FillRect(new Rect(x, CardTop - 0.14f, CardWidth * t, 0.14f), Color.Lerp(new Color(1f, 0.25f, 0.2f), new Color(0.3f, 0.8f, 0.4f), t));
            for (int k = 0; k < o.Recipe.Needs.Length; k++)
                DrawFood(o.Recipe.Needs[k], Item.Ready(o.Recipe.Needs[k]), new Vector2(x + 0.38f + k * 0.6f, CardTop - 1.25f), 0.95f);
        }

        // ───────────────────────────── GUI ─────────────────────────────

        void OnGUI()
        {
            if (camera2D == null) return;
            var cam = camera2D.Camera;
            float sc = PanelGUI.Scale;
            var style = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, fontSize = Mathf.RoundToInt(16 * sc), alignment = TextAnchor.MiddleCenter };

            void Label(Vector2 at, string text, Color color)
            {
                var sp = cam.WorldToScreenPoint(at);
                style.normal.textColor = color;
                GUI.Label(new Rect(sp.x - 200f, Screen.height - sp.y - 20f, 400f, 40f), text, style);
            }

            for (int i = 0; i < kitchen.Orders.Count; i++)
                Label(new Vector2(-0.5f + i * (CardWidth + 0.13f) + CardWidth / 2f, CardTop - 0.55f), $"{kitchen.Orders[i].Recipe.Name} · {kitchen.Orders[i].Left:0} s", new Color(0.2f, 0.17f, 0.12f));
            foreach (var c in kitchen.Cooks)
                if (!string.IsNullOrEmpty(c.Doing)) Label(Position(c) + new Vector2(0f, 0.58f), c.Doing, Color.white);
            float left = Mathf.Max(0f, ShiftLength - kitchen.Time);
            style.fontSize = Mathf.RoundToInt(24 * sc);
            Label(new Vector2(5f, -1.05f), $"{kitchen.Score} points  ·  {(int)left / 60}:{(int)left % 60:00}", Color.white);
            if (over)
            {
                style.fontSize = Mathf.RoundToInt(32 * sc);
                Label(new Vector2(5f, 3.2f), $"Shift over: {kitchen.Score} points", Color.white);
                style.fontSize = Mathf.RoundToInt(20 * sc);
                Label(new Vector2(5f, 2.6f), $"{kitchen.Served} served  ·  {kitchen.Expired} walked out  ·  R for another", Color.white);
            }

            PanelGUI.Begin();
            PanelGUI.Title("Galley Rush", "Cook together, or with the crew");
            PanelGUI.Header("Shift");
            PanelGUI.Value("Served · walked out", $"{kitchen.Served} · {kitchen.Expired}");
            PanelGUI.Value("Score · best", $"{kitchen.Score} · {best}");
            autopilot = PanelGUI.Toggle("Autopilot (P)", autopilot);
            twoPlayers = PanelGUI.Toggle("Second player on the arrows", twoPlayers);
            speed = PanelGUI.Slider("Speed", speed, 0.5f, 4f, "0.0");
            int next = PanelGUI.IntSlider("Seed", seed, 1, 50);
            if (next != seed)
            {
                seed = next;
                Restart();
            }
            if (PanelGUI.Button("New shift (R)")) Restart();
            PanelGUI.Header("Dishes");
            PanelGUI.Muted("Salad: chopped lettuce and tomato. Burger: bread and cooked meat. Deluxe: all four. Chop on the boards, cook on the stoves, and serve on a plate at the striped windows.");
            PanelGUI.Header("Log");
            foreach (var line in kitchen.Log) PanelGUI.Muted(line);
            PanelGUI.Header("How the crew thinks");
            PanelGUI.Muted("Every plate and ingredient, whoever put it there, is matched to the orders. What is missing becomes jobs, and each free cook claims the most pressing one it can walk to.");
            PanelGUI.End();
        }
    }
}
