// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using Prototypes.Shared;

namespace Prototypes.StoryEngine
{
    /// <summary>
    ///     A visual novel base: a script language, a stage of characters with moods, a typewriter text box, choices,
    ///     a backlog, auto and skip modes, save and load, and a checker that walks every path of the story
    /// </summary>
    [DemoScene("SE_StoryEngine")]
    public class StoryEngineDemo : MonoBehaviour
    {
        const float StageW = 16f, StageH = 9f;

        Script script;
        StoryRunner runner;
        Beat beat;
        StoryCheck.Report report;
        float shown, charsPerSecond = 45f, autoDelay = 1.6f, autoTimer, endTimer;
        bool auto, skip, showLog, bot;
        string toast;
        float toastTimer;
        readonly Dictionary<string, float> presence = new Dictionary<string, float>();
        readonly Dictionary<string, Vector2> placeNow = new Dictionary<string, Vector2>();
        System.Random random = new System.Random(1);

        ShapeBatch shapes;
        Camera2D camera2D;

        static readonly Dictionary<string, (Color body, Color hair, string full)> Cast = new Dictionary<string, (Color, Color, string)>
        {
            ["ines"] = (new Color(0.25f, 0.42f, 0.55f), new Color(0.75f, 0.42f, 0.2f), "Ines"),
            ["oren"] = (new Color(0.55f, 0.32f, 0.28f), new Color(0.18f, 0.16f, 0.2f), "Oren"),
        };

        void Awake()
        {
            shapes = new ShapeBatch();
            var cam = Camera.main;
            if (cam != null)
            {
                if (!cam.TryGetComponent(out camera2D)) camera2D = cam.gameObject.AddComponent<Camera2D>();
                cam.backgroundColor = new Color32(14, 14, 20, 255);
                camera2D.AllowPan = false;
                camera2D.View = new Rect(0f, 0f, StageW, StageH);
            }
            bot = Array.IndexOf(Environment.GetCommandLineArgs(), "-seBot") >= 0;
            if (bot)
            {
                auto = true;
                autoDelay = 0.6f;
                charsPerSecond = 120f;
            }
            script = Script.Parse(Stories.LastFerry);
            report = StoryCheck.Walk(script);
            Restart();
        }

        void OnDestroy() => shapes?.Dispose();

        void Restart()
        {
            runner = new StoryRunner(script);
            Show(runner.Next());
            presence.Clear();
            endTimer = 0f;
        }

        void Show(Beat b)
        {
            beat = b;
            shown = 0f;
            autoTimer = 0f;
        }

        bool Typing => beat.Text != null && shown < beat.Text.Length;

        void Advance()
        {
            if (beat.Ended || beat.Choices.Count > 0) return;
            if (Typing)
            {
                shown = beat.Text.Length;
                return;
            }
            Show(runner.Next());
        }

        void Choose(int index) => Show(runner.Choose(index));

        void Update()
        {
            float dt = Time.deltaTime;
            toastTimer -= dt;
            if (LabInput.KeyDown(Key.L)) showLog = !showLog;
            if (LabInput.KeyDown(Key.A)) auto = !auto;
            if (LabInput.KeyDown(Key.F5)) Save();
            if (LabInput.KeyDown(Key.F9)) Load();
            if (LabInput.KeyDown(Key.R)) Restart();
            skip = LabInput.KeyHeld(Key.LeftCtrl) || LabInput.KeyHeld(Key.RightCtrl);

            if (beat.Text != null) shown = Mathf.Min(beat.Text.Length, shown + charsPerSecond * dt);

            // Characters fade in and out, and glide to their place
            foreach (var a in runner.Stage)
            {
                presence.TryGetValue(a.Name, out float p);
                presence[a.Name] = Mathf.MoveTowards(p, 1f, dt * 3f);
                var target = PlaceX(a.Place);
                placeNow[a.Name] = placeNow.TryGetValue(a.Name, out var now) ? Vector2.Lerp(now, target, 1f - Mathf.Exp(-6f * dt)) : target;
            }
            foreach (var name in presence.Keys.ToList())
                if (runner.Stage.All(a => a.Name != name))
                {
                    presence[name] = Mathf.MoveTowards(presence[name], 0f, dt * 3f);
                    if (presence[name] <= 0f) presence.Remove(name);
                }

            if (beat.Ended)
            {
                if (bot)
                {
                    endTimer += dt;
                    if (endTimer > 3f) Restart();
                }
                return;
            }
            if (showLog) return;

            if (beat.Choices.Count > 0)
            {
                for (int i = 0; i < beat.Choices.Count && i < 9; i++)
                    if (LabInput.KeyDown(Key.Digit1 + i)) Choose(beat.Choices[i].index);
                if (bot)
                {
                    autoTimer += dt;
                    if (autoTimer > 1.2f) Choose(beat.Choices[random.Next(beat.Choices.Count)].index);
                }
                return;
            }

            // Skipping runs through lines already read, and stops at the first new one
            if (skip && Seen())
            {
                Show(runner.Next());
                return;
            }
            if (LabInput.KeyDown(Key.Space) || LabInput.KeyDown(Key.Enter) || LabInput.LeftDown && !LabInput.MouseOverPanel) Advance();
            else if (auto && !Typing)
            {
                autoTimer += dt;
                if (autoTimer > autoDelay + beat.Text.Length * 0.015f) Advance();
            }
        }

        readonly HashSet<string> readBefore = new HashSet<string>();

        /// <summary> Lines from earlier play-throughs in this session count as read </summary>
        bool Seen() => beat.Text != null && readBefore.Contains(beat.Text);

        void LateUpdate()
        {
            if (beat.Text != null && !Typing) readBefore.Add(beat.Text);
            shapes.Clear();
            Backdrop(runner.Scene);
            foreach (var a in runner.Stage) Person(a.Name, a.Mood, presence.TryGetValue(a.Name, out float p) ? p : 0f);
            foreach (var name in presence.Keys)
                if (runner.Stage.All(a => a.Name != name)) Person(name, "calm", presence[name]);

            // The text box
            shapes.FillRect(new Rect(0.6f, 0.25f, StageW - 1.2f, 2.35f), new Color(0.05f, 0.06f, 0.1f, 0.86f));
            shapes.Rect(new Rect(0.6f, 0.25f, StageW - 1.2f, 2.35f), new Color(1f, 1f, 1f, 0.25f));
            if (beat.Speaker != null)
            {
                var c = Cast.TryGetValue(beat.Speaker, out var cast) ? cast.body : new Color(0.4f, 0.4f, 0.45f);
                shapes.FillRect(new Rect(0.9f, 2.45f, 2.6f, 0.6f), c);
            }
            if (!Typing && beat.Choices.Count == 0 && !beat.Ended)
                shapes.Disc(new Vector2(StageW - 1.1f, 0.6f + Mathf.Abs(Mathf.Sin(Time.time * 4f)) * 0.08f), 0.09f, new Color(1f, 1f, 1f, 0.8f));
            shapes.Render();
        }

        Vector2 PlaceX(string place) => new Vector2(place == "left" ? 4.3f : place == "right" ? 11.7f : 8f, 2.1f);

        // ---------------------------------------------------------------------------------------------- Stage art

        void Gradient(Color bottom, Color top, float y0, float y1, int bands = 14)
        {
            for (int i = 0; i < bands; i++)
            {
                float a = i / (float)bands, b = (i + 1) / (float)bands;
                shapes.FillRect(new Rect(0f, Mathf.Lerp(y0, y1, a), StageW, (y1 - y0) / bands + 0.01f), Color.Lerp(bottom, top, a));
            }
        }

        bool Lit => runner.Vars.TryGetValue("lamp", out int l) && l >= 1;

        void Backdrop(string scene)
        {
            float t = Time.time;
            switch (scene)
            {
                case "lighthouse":
                    // Inside the tower: curved stone, a window on the fog, the lamp above
                    shapes.FillRect(new Rect(0f, 0f, StageW, StageH), new Color(0.2f, 0.19f, 0.22f));
                    for (int row = 0; row < 12; row++)
                        for (int k = 0; k < 9; k++)
                        {
                            float x = k * 2f + (row % 2) * 1f - 1f;
                            shapes.Rect(new Rect(x, row * 0.75f, 2f, 0.75f), new Color(0.13f, 0.12f, 0.15f));
                        }
                    shapes.FillRect(new Rect(6.5f, 4.2f, 3f, 3.2f), new Color(0.55f, 0.6f, 0.68f));
                    for (int i = 0; i < 4; i++) shapes.FillRect(new Rect(6.5f, 4.6f + i * 0.7f, 3f, 0.2f), new Color(0.75f, 0.78f, 0.82f, 0.5f));
                    shapes.ThickLine(new Vector2(8f, 4.2f), new Vector2(8f, 7.4f), 0.12f, new Color(0.13f, 0.12f, 0.15f));
                    shapes.Disc(new Vector2(8f, 8.4f), 0.4f, Lit ? new Color(1f, 0.92f, 0.6f) : new Color(0.3f, 0.28f, 0.25f));
                    if (Lit)
                        for (int r = 1; r <= 5; r++) shapes.Circle(new Vector2(8f, 8.4f), 0.4f + r * 0.35f + Mathf.Sin(t * 3f) * 0.05f, new Color(1f, 0.9f, 0.6f, 0.35f / r));
                    break;
                case "sea":
                    Gradient(new Color(0.16f, 0.2f, 0.28f), new Color(0.32f, 0.36f, 0.44f), 3f, StageH);
                    shapes.FillRect(new Rect(0f, 0f, StageW, 3.2f), new Color(0.08f, 0.12f, 0.18f));
                    for (int w = 0; w < 8; w++)
                        for (int k = 0; k < 10; k++)
                        {
                            float x = Mathf.Repeat(k * 1.9f + w * 0.7f + t * (0.3f + w * 0.05f), StageW - 0.8f);
                            shapes.ThickLine(new Vector2(x, 0.4f + w * 0.38f), new Vector2(x + 0.8f, 0.45f + w * 0.38f), 0.04f, new Color(0.4f, 0.5f, 0.6f, 0.35f));
                        }
                    if (Lit)
                    {
                        // The beam from the far tower sweeps the fog
                        float angle = Mathf.Sin(t * 0.7f) * 0.5f;
                        var from = new Vector2(14.5f, 4.4f);
                        var dir = new Vector2(-Mathf.Cos(angle), Mathf.Sin(angle) * 0.3f);
                        poly.Clear();
                        poly.Add(from);
                        poly.Add(from + dir * 16f + new Vector2(0f, 1.2f));
                        poly.Add(from + dir * 16f - new Vector2(0f, 1.2f));
                        shapes.ConvexPolygon(poly, new Color(1f, 0.95f, 0.7f, 0.15f));
                        shapes.FillRect(new Rect(14.3f, 3.1f, 0.4f, 1.3f), new Color(0.12f, 0.12f, 0.16f));
                        shapes.Disc(from, 0.18f, new Color(1f, 0.95f, 0.7f));
                    }
                    Fog(t, 0.22f);
                    break;
                default: // dock
                    Gradient(new Color(0.85f, 0.5f, 0.38f), new Color(0.25f, 0.24f, 0.4f), 3.4f, StageH);
                    shapes.Disc(new Vector2(12.5f, 4.3f), 0.9f, new Color(1f, 0.75f, 0.5f, 0.6f));
                    shapes.FillRect(new Rect(0f, 2.6f, StageW, 1.1f), new Color(0.2f, 0.25f, 0.35f));
                    shapes.FillRect(new Rect(14.2f, 3.6f, 0.35f, 1.8f), new Color(0.15f, 0.15f, 0.2f));
                    shapes.Disc(new Vector2(14.37f, 5.5f), 0.14f, Lit ? new Color(1f, 0.95f, 0.7f) : new Color(0.25f, 0.25f, 0.28f));
                    // Planks of the pier
                    shapes.FillRect(new Rect(0f, 0f, StageW, 2.7f), new Color(0.32f, 0.24f, 0.2f));
                    for (int i = 0; i < 6; i++) shapes.Line(new Vector2(0f, i * 0.45f), new Vector2(StageW, i * 0.45f), new Color(0.2f, 0.15f, 0.12f));
                    for (int i = 0; i < 5; i++) shapes.FillRect(new Rect(1f + i * 3.6f, 2.55f, 0.25f, 0.9f), new Color(0.22f, 0.16f, 0.14f));
                    Fog(t, 0.14f);
                    break;
            }
        }

        void Fog(float t, float alpha)
        {
            for (int i = 0; i < 6; i++)
            {
                float x = Mathf.Repeat(i * 3.3f + t * (0.2f + i * 0.04f), StageW + 6f) - 3f;
                // Kept inside the stage
                float x0 = Mathf.Max(0f, x), x1 = Mathf.Min(StageW, x + 5f);
                if (x1 > x0) shapes.FillRect(new Rect(x0, 2.8f + i * 0.6f, x1 - x0, 0.5f), new Color(0.85f, 0.88f, 0.92f, alpha));
            }
        }

        readonly List<Vector3> poly = new List<Vector3>();

        void Poly(Color c, params Vector2[] points)
        {
            poly.Clear();
            foreach (var p in points) poly.Add(p);
            shapes.ConvexPolygon(poly, c);
        }

        /// <summary> A character from plain shapes; the face changes with the mood, and whoever is not speaking dims </summary>
        void Person(string name, string mood, float presenceAmount)
        {
            if (presenceAmount <= 0f) return;
            var look = Cast.TryGetValue(name, out var c) ? c : (body: new Color(0.4f, 0.4f, 0.45f), hair: Color.gray, full: name);
            bool speaking = beat.Speaker == name;
            float dim = speaking || beat.Speaker == null ? 1f : 0.62f;
            var at = placeNow.TryGetValue(name, out var p) ? p : PlaceX("centre");
            at.y += Mathf.Sin(Time.time * 1.6f + name.Length) * 0.03f + (speaking ? 0.08f : 0f);
            Color Fade(Color k) => new Color(k.r * dim, k.g * dim, k.b * dim, presenceAmount);
            var skin = Fade(new Color(0.93f, 0.78f, 0.66f));
            Poly(Fade(look.body), at + new Vector2(-1.2f, -1.9f), at + new Vector2(1.2f, -1.9f), at + new Vector2(0.75f, 1.3f), at + new Vector2(-0.75f, 1.3f));
            shapes.FillRect(new Rect(at.x - 0.22f, at.y + 1.2f, 0.44f, 0.4f), skin);
            var head = at + new Vector2(0f, 2.35f);
            shapes.Disc(head, 0.85f, skin);
            // Hair: a cap over the top of the head
            Poly(Fade(look.hair), head + new Vector2(-0.9f, 0.1f), head + new Vector2(-0.6f, 0.8f), head + new Vector2(0f, 1.0f), head + new Vector2(0.6f, 0.8f), head + new Vector2(0.9f, 0.1f), head + new Vector2(0.5f, 0.45f), head + new Vector2(-0.5f, 0.45f));
            var ink = Fade(new Color(0.15f, 0.12f, 0.14f));
            for (int s = -1; s <= 1; s += 2)
            {
                var eye = head + new Vector2(0.32f * s, 0.05f);
                switch (mood)
                {
                    case "happy":
                    case "soft":
                        shapes.ThickLine(eye + new Vector2(-0.12f, -0.02f), eye + new Vector2(0f, 0.06f), 0.05f, ink);
                        shapes.ThickLine(eye + new Vector2(0f, 0.06f), eye + new Vector2(0.12f, -0.02f), 0.05f, ink);
                        break;
                    case "cold":
                        shapes.ThickLine(eye + new Vector2(-0.13f, 0f), eye + new Vector2(0.13f, 0f), 0.06f, ink);
                        break;
                    default:
                        shapes.Disc(eye, 0.08f, ink);
                        break;
                }
                if (mood == "worried") shapes.ThickLine(eye + new Vector2(-0.15f * s, 0.2f), eye + new Vector2(0.12f * s, 0.28f), 0.045f, ink);
                if (mood == "cold") shapes.ThickLine(eye + new Vector2(-0.15f * s, 0.24f), eye + new Vector2(0.12f * s, 0.16f), 0.045f, ink);
            }
            var mouth = head + new Vector2(0f, -0.38f);
            switch (mood)
            {
                case "happy":
                    Poly(ink, mouth + new Vector2(-0.22f, 0.05f), mouth + new Vector2(0.22f, 0.05f), mouth + new Vector2(0f, -0.12f));
                    break;
                case "worried":
                    shapes.ThickLine(mouth + new Vector2(-0.16f, -0.04f), mouth + new Vector2(0f, 0.03f), 0.045f, ink);
                    shapes.ThickLine(mouth + new Vector2(0f, 0.03f), mouth + new Vector2(0.16f, -0.04f), 0.045f, ink);
                    break;
                case "soft":
                    shapes.ThickLine(mouth + new Vector2(-0.12f, 0.02f), mouth + new Vector2(0f, -0.03f), 0.04f, ink);
                    shapes.ThickLine(mouth + new Vector2(0f, -0.03f), mouth + new Vector2(0.12f, 0.02f), 0.04f, ink);
                    break;
                default:
                    shapes.ThickLine(mouth + new Vector2(-0.15f, 0f), mouth + new Vector2(0.15f, 0f), 0.045f, ink);
                    break;
            }
        }

        // ---------------------------------------------------------------------------------------------- Save, UI

        void Save()
        {
            PlayerPrefs.SetString("Prototypes.StoryEngine.Save", runner.Save());
            toast = "Saved";
            toastTimer = 1.5f;
        }

        void Load()
        {
            string save = PlayerPrefs.GetString("Prototypes.StoryEngine.Save", "");
            if (save == "") return;
            runner = new StoryRunner(script);
            runner.Load(save);
            Show(runner.Current);
            toast = "Loaded";
            toastTimer = 1.5f;
        }

        Rect ScreenRect(Rect world)
        {
            var cam = camera2D.Camera;
            Vector3 a = cam.WorldToScreenPoint(new Vector3(world.xMin, world.yMax, 0f));
            Vector3 b = cam.WorldToScreenPoint(new Vector3(world.xMax, world.yMin, 0f));
            return new Rect(a.x, Screen.height - a.y, b.x - a.x, a.y - b.y);
        }

        void OnGUI()
        {
            var cam = camera2D.Camera;
            float ppu = cam.pixelHeight / (2f * cam.orthographicSize);
            var text = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(ppu * 0.3f), wordWrap = true, alignment = TextAnchor.UpperLeft, richText = false };
            text.normal.textColor = new Color(0.95f, 0.94f, 0.9f);
            var name = new GUIStyle(text) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = false };

            if (beat.Speaker != null)
                GUI.Label(ScreenRect(new Rect(0.9f, 2.45f, 2.6f, 0.6f)), Cast.TryGetValue(beat.Speaker, out var c) ? c.full : beat.Speaker, name);
            if (beat.Text != null)
            {
                var style = beat.Speaker == null ? new GUIStyle(text) { fontStyle = FontStyle.Italic } : text;
                GUI.Label(ScreenRect(new Rect(1.1f, 0.4f, StageW - 2.4f, 1.95f)), beat.Text.Substring(0, Mathf.FloorToInt(shown)), style);
            }
            if (beat.Ended)
            {
                var end = new GUIStyle(name) { fontSize = Mathf.RoundToInt(ppu * 0.45f) };
                string which = runner.Vars.TryGetValue("ending", out int e) ? $"Ending {e} of 3" : "The end";
                GUI.Label(ScreenRect(new Rect(1f, 0.6f, StageW - 2f, 1.6f)), $"{which}   ·   R to begin again", end);
            }
            if (beat.Choices.Count > 0 && !showLog)
            {
                var button = new GUIStyle(GUI.skin.button) { fontSize = Mathf.RoundToInt(ppu * 0.28f), wordWrap = true };
                for (int i = 0; i < beat.Choices.Count; i++)
                {
                    var r = ScreenRect(new Rect(3.5f, 6.4f - i * 1.05f, StageW - 7f, 0.85f));
                    if (GUI.Button(r, $"{i + 1}.  {beat.Choices[i].text}", button)) Choose(beat.Choices[i].index);
                }
            }
            if (showLog)
            {
                var r = ScreenRect(new Rect(1f, 2.8f, StageW - 2f, 5.9f));
                GUI.Box(r, "");
                var log = new GUIStyle(text) { fontSize = Mathf.RoundToInt(ppu * 0.22f) };
                var lines = runner.Log.Skip(Math.Max(0, runner.Log.Count - 14)).Select(l => l.speaker == null ? l.text : $"{(Cast.TryGetValue(l.speaker, out var k) ? k.full : l.speaker)}: {l.text}");
                GUI.Label(new Rect(r.x + 12f, r.y + 8f, r.width - 24f, r.height - 16f), string.Join("\n", lines), log);
            }
            if (toastTimer > 0f) GUI.Label(ScreenRect(new Rect(6f, 8.2f, 4f, 0.6f)), toast, name);

            PanelGUI.Begin();
            PanelGUI.Title("Story Engine", "A visual novel base");
            PanelGUI.Header("Reading");
            charsPerSecond = PanelGUI.Slider("Text speed (letters/s)", charsPerSecond, 10f, 200f, "0");
            auto = PanelGUI.Toggle("Auto advance (A)", auto);
            autoDelay = PanelGUI.Slider("Auto pause", autoDelay, 0.3f, 4f, "0.0 s");
            showLog = PanelGUI.Toggle("Backlog (L)", showLog);
            PanelGUI.Muted("Hold Ctrl to skip lines you have already read. F5 saves, F9 loads: the save is one line of text with the place, the stage and the numbers.");
            PanelGUI.Header("The story's numbers");
            if (runner.Vars.Count == 0) PanelGUI.Muted("None set yet.");
            foreach (var kv in runner.Vars) PanelGUI.Value(kv.Key, kv.Value.ToString());
            PanelGUI.Header("Checker");
            PanelGUI.Value("Paths through the story", $"{report.Paths}");
            PanelGUI.Value("Endings reached", string.Join(" · ", report.Endings.OrderBy(x => x)));
            PanelGUI.Value("Labels never reached", report.Unreached.Count == 0 ? "none" : string.Join(", ", report.Unreached));
            PanelGUI.Value("Script errors", script.Errors.Count == 0 ? "none" : script.Errors.Count.ToString());
            PanelGUI.Muted("The checker plays every choice from every branch point on copies of the story, skipping positions already explored with the same numbers.");
            if (PanelGUI.Button("Begin again (R)")) Restart();
            PanelGUI.End();
        }
    }
}
