// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Prototypes.Shared;

namespace Prototypes.ChoreRush
{
    /// <summary> Keep the house in order: click a station to walk there, work by standing on it, beat the clock </summary>
    [DemoScene("CR_ChoreRush")]
    public class ChoreRushDemo : MonoBehaviour
    {
        const float Dt = 1f / 60f;
        static readonly string[] PolicyNames = { "Nearest", "Deadline", "Slack", "Nearest*" };

        ChoreGame game;
        int seed = Environment.TickCount;
        float accumulator;
        bool autopilot;
        Policy policy = Policy.NearestInTime;
        int best;
        string benchmark = "—";
        readonly List<(Vector2 at, float age, bool good)> pops = new List<(Vector2, float, bool)>();

        ShapeBatch shapes;
        Camera2D camera2D;
        Camera cam;
        GUIStyle label;

        void Awake()
        {
            shapes = new ShapeBatch();
            cam = Camera.main;
            if (cam != null)
            {
                if (!cam.TryGetComponent(out camera2D)) camera2D = cam.gameObject.AddComponent<Camera2D>();
                cam.backgroundColor = new Color32(16, 18, 26, 255);
            }
            best = PlayerPrefs.GetInt("Prototypes.ChoreRush.Best", 0);
            autopilot = Array.IndexOf(Environment.GetCommandLineArgs(), "-crBot") >= 0;
            if (autopilot) seed = 5;
            NewDay();
        }

        void OnDestroy() => shapes?.Dispose();

        void NewDay()
        {
            game = new ChoreGame(seed++);
            game.Finished += c => pops.Add((c.Station.Cell, 0f, true));
            game.Missed += c => pops.Add((c.Station.Cell, 0f, false));
            if (camera2D != null) camera2D.View = new Rect(-1f, -1.5f, game.House.Width + 1f, game.House.Height + 2f);
        }

        void Update()
        {
            if (LabInput.KeyDown(Key.P)) autopilot = !autopilot;
            if (game.State == ChoreState.Over && (LabInput.KeyDown(Key.Space) || autopilot && Time.frameCount % 300 == 0)) NewDay();

            // Click a station to walk there
            if (LabInput.LeftDown && !LabInput.MouseOverPanel && cam != null && game.State == ChoreState.Playing)
            {
                Vector2 m = cam.ScreenToWorldPoint(LabInput.MousePosition);
                foreach (var s in game.House.Stations)
                    if (Vector2.Distance(m, s.Cell) < 0.8f)
                    {
                        game.GoTo(s);
                        autopilot = false;
                    }
            }
            // Number keys pick stations too
            for (int i = 0; i < game.House.Stations.Count; i++)
                if (LabInput.KeyDown(Key.Digit1 + i)) game.GoTo(game.House.Stations[i]);

            accumulator = Mathf.Min(accumulator + Time.deltaTime, 0.1f);
            while (accumulator >= Dt)
            {
                accumulator -= Dt;
                if (autopilot && game.Idle)
                {
                    var next = Scheduler.Pick(game, policy);
                    if (next != null) game.GoTo(next);
                }
                game.Step(Dt);
            }
            if (game.State == ChoreState.Over && game.Done > best)
            {
                best = game.Done;
                PlayerPrefs.SetInt("Prototypes.ChoreRush.Best", best);
            }
            for (int i = pops.Count - 1; i >= 0; i--)
            {
                var (at, age, good) = pops[i];
                age += Time.deltaTime;
                if (age > 0.8f) pops.RemoveAt(i);
                else pops[i] = (at, age, good);
            }
        }

        readonly List<Vector3> line = new List<Vector3>();

        void LateUpdate()
        {
            shapes.Clear();
            var house = game.House;
            var wall = new Color(0.33f, 0.37f, 0.48f);
            var floor = new Color(0.13f, 0.15f, 0.2f);
            var door = new Color(0.2f, 0.22f, 0.29f);
            for (int x = 0; x < house.Width; x++)
                for (int y = 0; y < house.Height; y++)
                {
                    var c = new Vector2Int(x, y);
                    var r = new Rect(x - 0.5f, y - 0.5f, 1f, 1f);
                    if (!house.IsFloor(c)) shapes.FillRect(r, wall);
                    else shapes.FillRect(new Rect(r.x + 0.02f, r.y + 0.02f, 0.96f, 0.96f), house.IsDoor(c) ? door : floor);
                }

            // The planned walk
            line.Clear();
            line.Add(game.Position);
            foreach (var c in game.RemainingPath) line.Add((Vector2)c);
            if (line.Count > 1) shapes.ThickPolyline(line, 0.08f, new Color(1f, 0.85f, 0.4f, 0.6f));

            foreach (var s in house.Stations)
            {
                var chore = game.ChoreAt(s);
                var body = new Rect(s.Cell.x - 0.4f, s.Cell.y - 0.4f, 0.8f, 0.8f);
                shapes.FillRect(body, chore != null ? s.Color : new Color(s.Color.r * 0.4f, s.Color.g * 0.4f, s.Color.b * 0.4f));
                if (chore == null) continue;
                // Time left (green to red) and work left (white) as two bars above the station
                float left = Mathf.Clamp01((chore.Deadline - game.Time) / (chore.Deadline - chore.Appeared));
                var bar = new Rect(s.Cell.x - 0.5f, s.Cell.y + 0.55f, 1f, 0.14f);
                shapes.FillRect(bar, new Color(0f, 0f, 0f, 0.6f));
                shapes.FillRect(new Rect(bar.x, bar.y, bar.width * left, bar.height), Color.Lerp(new Color(1f, 0.3f, 0.25f), new Color(0.4f, 0.9f, 0.5f), left));
                float work = 1f - chore.Work / chore.TotalWork;
                if (work > 0f) shapes.FillRect(new Rect(bar.x, bar.y + 0.17f, bar.width * work, 0.08f), Color.white);
            }

            shapes.Disc(game.Position, 0.32f, new Color(1f, 0.85f, 0.4f));
            foreach (var (at, age, good) in pops)
                shapes.Disc(at + Vector2.up * age, 0.15f * (1f - age), good ? new Color(0.5f, 1f, 0.6f) : new Color(1f, 0.35f, 0.3f));
            shapes.Render();
        }

        void OnGUI()
        {
            label ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, wordWrap = false };
            label.fontSize = Mathf.RoundToInt(13 * PanelGUI.Scale);
            if (cam != null)
                for (int i = 0; i < game.House.Stations.Count; i++)
                {
                    var s = game.House.Stations[i];
                    Vector3 p = cam.WorldToScreenPoint(new Vector3(s.Cell.x, s.Cell.y - 0.75f));
                    label.normal.textColor = s.Color;
                    GUI.Label(new Rect(p.x - 60f, Screen.height - p.y - 10f, 120f, 20f), $"{i + 1} {s.Name}", label);
                }
            if (game.State == ChoreState.Over)
            {
                var big = new GUIStyle(label) { fontSize = Mathf.RoundToInt(36 * PanelGUI.Scale) };
                big.normal.textColor = Color.white;
                float centre = (Screen.width - PanelGUI.ScreenWidth + PanelGUI.LeftInset) / 2f;
                GUI.Label(new Rect(centre - 300f, Screen.height * 0.08f, 600f, 50f), $"The house won · {game.Done} chores in {game.Time:0} s · Space", big);
            }

            PanelGUI.Begin();
            PanelGUI.Title("Chore Rush", "Too much to do, too little time");
            PanelGUI.Header("Day");
            PanelGUI.Value("Chores done · best", $"{game.Done} · {best}");
            PanelGUI.Value("Mess", $"{game.Mess} / {ChoreGame.MessLimit}", game.Mess >= 3 ? new Color(1f, 0.45f, 0.4f) : (Color?)null);
            PanelGUI.Value("Time", $"{game.Time:0.0} s");
            PanelGUI.Value("A chore every", $"{game.Interval:0.0} s");
            PanelGUI.Value("Waiting", $"{game.Chores.Count}");

            PanelGUI.Header("Autopilot (P)");
            autopilot = PanelGUI.Toggle("Let the scheduler play", autopilot);
            policy = (Policy)PanelGUI.Toolbar((int)policy, PolicyNames);
            PanelGUI.Muted(policy switch
            {
                Policy.Nearest => "The chore with the shortest walk",
                Policy.EarliestDeadline => "The chore due soonest",
                Policy.LeastSlack => "The chore with least time to spare, skipping lost ones",
                _ => "The nearest chore that can still be finished in time",
            });
            if (PanelGUI.Button("Measure: 12 days per policy")) benchmark = Benchmark();
            PanelGUI.Muted(benchmark);
            if (PanelGUI.Button("New day")) NewDay();
            PanelGUI.End();
        }

        static string Benchmark()
        {
            var parts = new List<string>();
            for (int p = 0; p < 4; p++)
            {
                int done = 0;
                for (int s = 1; s <= 12; s++) done += Scheduler.Play(s, (Policy)p).done;
                parts.Add($"{PolicyNames[p]} {done / 12f:0.0}");
            }
            return "Chores a day: " + string.Join(" · ", parts);
        }
    }
}
