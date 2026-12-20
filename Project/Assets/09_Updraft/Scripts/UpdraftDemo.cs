// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Prototypes.Shared;

namespace Prototypes.Updraft
{
    /// <summary> One-button flight: a paper lantern through gaps in bamboo, with warm vents that lift it </summary>
    [DemoScene("UD_Updraft")]
    public class UpdraftDemo : MonoBehaviour
    {
        const float Dt = 1f / 120f;
        const float ViewLeft = -4f, ViewWidth = 18f;

        UpdraftGame game;
        UpdraftBot bot = new UpdraftBot();
        int seed = Environment.TickCount;
        float accumulator, flapGlow;
        bool autopilot, showPlan;
        int best;
        readonly List<(Vector2 at, float age)> sparks = new List<(Vector2, float)>();
        readonly List<Vector3> trail = new List<Vector3>();

        ShapeBatch shapes;
        Camera2D camera2D;

        void Awake()
        {
            shapes = new ShapeBatch();
            var cam = Camera.main;
            if (cam != null)
            {
                if (!cam.TryGetComponent(out camera2D)) camera2D = cam.gameObject.AddComponent<Camera2D>();
                cam.backgroundColor = new Color32(30, 36, 70, 255);
                camera2D.AllowPan = false;
                camera2D.View = new Rect(ViewLeft, -0.6f, ViewWidth, UpdraftGame.Height + 1.2f);
            }
            best = PlayerPrefs.GetInt("Prototypes.Updraft.Best", 0);
            autopilot = Array.IndexOf(Environment.GetCommandLineArgs(), "-udBot") >= 0;
            if (autopilot) seed = 1;
            NewGame();
        }

        void OnDestroy() => shapes?.Dispose();

        void NewGame()
        {
            game = new UpdraftGame(seed++);
            bot = new UpdraftBot();
            trail.Clear();
            game.Flapped += () => flapGlow = 1f;
            game.Scored += () => sparks.Add((new Vector2(UpdraftGame.PlayerX, game.Y), 0f));
        }

        void Update()
        {
            if (LabInput.KeyDown(Key.P)) autopilot = !autopilot;
            bool tap = LabInput.KeyDown(Key.Space) || LabInput.KeyDown(Key.UpArrow) || LabInput.KeyDown(Key.W) || LabInput.LeftDown && !LabInput.MouseOverPanel;
            if (game.State == FlightState.Crashed)
            {
                if (LabInput.KeyDown(Key.Enter) || LabInput.KeyDown(Key.R) || autopilot && Time.frameCount % 150 == 0) NewGame();
                tap = false;
            }

            accumulator = Mathf.Min(accumulator + Time.deltaTime, 0.1f);
            while (accumulator >= Dt)
            {
                accumulator -= Dt;
                bool flap = autopilot ? bot.Step(game, Dt) : tap;
                tap = false;
                game.Step(flap, Dt);
            }
            if (game.Score > best && !autopilot)
            {
                best = game.Score;
                PlayerPrefs.SetInt("Prototypes.Updraft.Best", best);
            }
            flapGlow = Mathf.Max(0f, flapGlow - Time.deltaTime * 4f);
            for (int i = sparks.Count - 1; i >= 0; i--)
            {
                var (at, age) = sparks[i];
                age += Time.deltaTime;
                if (age > 0.7f) sparks.RemoveAt(i);
                else sparks[i] = (at, age);
            }
            if (game.State == FlightState.Flying && Time.frameCount % 2 == 0)
            {
                trail.Add(new Vector3(game.Distance, game.Y));
                if (trail.Count > 60) trail.RemoveAt(0);
            }
        }

        void LateUpdate()
        {
            shapes.Clear();
            // Dusk sky in bands, hills that scroll slower than the bamboo
            for (int i = 0; i < 10; i++)
            {
                float t = i / 9f;
                shapes.FillRect(new Rect(ViewLeft - 12f, i * UpdraftGame.Height / 10f, ViewWidth + 24f, UpdraftGame.Height / 10f + 0.01f),
                    Color.Lerp(new Color(0.95f, 0.55f, 0.35f), new Color(0.16f, 0.18f, 0.38f), t));
            }
            for (int layer = 0; layer < 2; layer++)
            {
                float parallax = layer == 0 ? 0.15f : 0.35f;
                Color c = layer == 0 ? new Color(0.35f, 0.25f, 0.4f) : new Color(0.22f, 0.18f, 0.3f);
                for (float x = ViewLeft - 12f; x < ViewLeft + ViewWidth + 12f; x += 0.5f)
                {
                    float wx = x + game.Distance * parallax;
                    float h = 1.2f + layer * 0.4f + Mathf.Sin(wx * (0.35f - layer * 0.1f)) * 0.7f + Mathf.Sin(wx * 0.9f + layer) * 0.25f;
                    shapes.FillRect(new Rect(x, 0f, 0.52f, h), c);
                }
            }
            shapes.FillRect(new Rect(ViewLeft - 12f, -3f, ViewWidth + 24f, 3f), new Color(0.12f, 0.1f, 0.16f));
            shapes.FillRect(new Rect(ViewLeft - 12f, UpdraftGame.Height, ViewWidth + 24f, 3f), new Color(0.16f, 0.18f, 0.38f));

            foreach (var g in game.Gates)
            {
                float x = game.ScreenX(g);
                if (x < ViewLeft - 12f || x > ViewLeft + ViewWidth + 12f) continue;
                float top = g.GapCentre + g.GapHeight / 2f, bottom = g.GapCentre - g.GapHeight / 2f;
                Stalk(x, 0f, bottom);
                Stalk(x, top, UpdraftGame.Height + 6f);
                if (g.Vent)
                {
                    float left = x - UpdraftGame.GateWidth / 2f - UpdraftGame.VentWidth;
                    shapes.FillRect(new Rect(left, -0.15f, UpdraftGame.VentWidth + UpdraftGame.GateWidth / 2f, 0.3f), new Color(0.9f, 0.4f, 0.15f));
                    for (int k = 0; k < 5; k++)
                    {
                        float vx = left + 0.25f + k * 0.32f;
                        float phase = Mathf.Repeat(Time.time * 1.5f + k * 0.37f, 1f);
                        float y0 = phase * g.GapCentre;
                        shapes.ThickLine(new Vector2(vx + Mathf.Sin(y0 * 2f + k) * 0.08f, y0), new Vector2(vx + Mathf.Sin(y0 * 2f + k + 1f) * 0.08f, y0 + 0.7f), 0.05f,
                            new Color(1f, 0.75f, 0.4f, 0.5f * (1f - phase)));
                    }
                }
            }

            for (int i = 1; i < trail.Count; i++)
            {
                Vector2 a = new Vector2(UpdraftGame.PlayerX - (game.Distance - trail[i - 1].x), trail[i - 1].y);
                Vector2 b = new Vector2(UpdraftGame.PlayerX - (game.Distance - trail[i].x), trail[i].y);
                shapes.ThickLine(a, b, 0.05f * i / trail.Count, new Color(1f, 0.85f, 0.5f, 0.5f * i / trail.Count));
            }

            if (showPlan && game.State == FlightState.Flying)
            {
                bool flap = bot.Plan(game);
                shapes.Circle(new Vector2(UpdraftGame.PlayerX, game.Y), UpdraftGame.Radius + 0.3f, flap ? new Color(0.4f, 1f, 0.5f) : new Color(1f, 1f, 1f, 0.3f));
            }

            Vector2 p = new Vector2(UpdraftGame.PlayerX, game.Y);
            float tilt = Mathf.Clamp(game.Velocity * 0.03f, -0.35f, 0.35f);
            shapes.Disc(p, UpdraftGame.Radius * (1.9f + flapGlow * 0.6f), new Color(1f, 0.7f, 0.3f, 0.18f));
            shapes.Disc(p, UpdraftGame.Radius, game.State == FlightState.Crashed ? new Color(0.4f, 0.3f, 0.3f) : new Color(0.92f, 0.25f, 0.2f));
            shapes.Disc(p + new Vector2(-0.07f, 0.05f), UpdraftGame.Radius * 0.55f, new Color(1f, 0.8f, 0.4f, game.State == FlightState.Crashed ? 0.2f : 0.9f));
            shapes.ThickLine(p + new Vector2(tilt, UpdraftGame.Radius), p + new Vector2(tilt, UpdraftGame.Radius + 0.12f), 0.06f, new Color(0.25f, 0.15f, 0.1f));
            shapes.ThickLine(p + new Vector2(-tilt, -UpdraftGame.Radius), p + new Vector2(-tilt * 2f, -UpdraftGame.Radius - 0.18f), 0.04f, new Color(0.95f, 0.8f, 0.3f));

            foreach (var (at, age) in sparks)
            {
                float t = age / 0.7f;
                for (int k = 0; k < 6; k++)
                {
                    float a = k * Mathf.PI / 3f;
                    shapes.Disc(at + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * t * 1.1f, 0.07f * (1f - t), new Color(1f, 0.9f, 0.5f, 1f - t));
                }
            }
            shapes.Render();
        }

        void Stalk(float x, float y0, float y1)
        {
            if (y1 <= y0) return;
            float half = UpdraftGame.GateWidth / 2f;
            shapes.FillRect(new Rect(x - half, y0, UpdraftGame.GateWidth, y1 - y0), new Color(0.35f, 0.62f, 0.3f));
            shapes.FillRect(new Rect(x - half + 0.12f, y0, 0.14f, y1 - y0), new Color(0.55f, 0.8f, 0.45f));
            for (float y = y0 + 0.9f; y < y1; y += 1.1f) shapes.FillRect(new Rect(x - half - 0.04f, y, UpdraftGame.GateWidth + 0.08f, 0.1f), new Color(0.24f, 0.45f, 0.2f));
        }

        void OnGUI()
        {
            var style = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(40 * PanelGUI.Scale), wordWrap = false };
            style.normal.textColor = Color.white;
            float centre = (Screen.width - PanelGUI.ScreenWidth + PanelGUI.LeftInset) / 2f;
            GUI.Label(new Rect(centre - 200f, 14f * PanelGUI.Scale, 400f, 50f * PanelGUI.Scale), game.Score.ToString(), style);
            style.fontSize = Mathf.RoundToInt(28 * PanelGUI.Scale);
            if (game.State == FlightState.Ready) GUI.Label(new Rect(centre - 300f, Screen.height * 0.62f, 600f, 50f), "Space or click to rise", style);
            if (game.State == FlightState.Crashed) GUI.Label(new Rect(centre - 300f, Screen.height * 0.4f, 600f, 50f), $"{game.Score} gates · Enter to fly again", style);

            PanelGUI.Begin();
            PanelGUI.Title("Updraft", "One button, gravity and gaps");
            PanelGUI.Header("Flight");
            PanelGUI.Value("Gates · best", $"{game.Score} · {best}");
            PanelGUI.Value("Speed", $"{game.Speed:0.00} m/s of {UpdraftGame.MaxSpeed:0}");
            PanelGUI.Value("Vertical speed", $"{game.Velocity:+0.0;-0.0} m/s");
            PanelGUI.Value("One flap rises", $"v² / 2g = {UpdraftGame.FlapRise:0.00} m");
            PanelGUI.Value("Over a vent", game.InVent(out _) ? "falling slower" : "—");
            PanelGUI.Muted("Each tap sets the upward speed, it does not add to it, so the height of a flap never changes. Gaps get " +
                           "tighter and the world faster with every gate, but each gap is within reach of the last one.");
            PanelGUI.Header("Autopilot");
            autopilot = PanelGUI.Toggle("Autopilot (P)", autopilot);
            showPlan = PanelGUI.Toggle("Show the planner's choice", showPlan);
            PanelGUI.Value("Branches flown · safe", $"{bot.Flown} · {bot.Safe} of {1 << UpdraftBot.Depth}");
            PanelGUI.Muted($"Every {UpdraftBot.Slice:0.000} s the bot searches the tree of flap / no flap over the next {UpdraftBot.Depth} slices on copies " +
                           "of the game, cuts each branch where it crashes and keeps the one nearest the gap.");
            if (PanelGUI.Button("New flight (Enter)")) NewGame();
            PanelGUI.End();
        }
    }
}
