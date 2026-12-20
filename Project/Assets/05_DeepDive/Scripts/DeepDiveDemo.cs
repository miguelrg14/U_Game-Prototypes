// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Prototypes.Shared;

namespace Prototypes.DeepDive
{
    /// <summary> Dive for pearls with momentum, drag, ballast and a current, and come up before the air runs out </summary>
    [DemoScene("DD_DeepDive")]
    public class DeepDiveDemo : MonoBehaviour
    {
        const float Dt = 1f / 120f;

        DiveGame game;
        int seed = Environment.TickCount;
        float accumulator, ballast;
        bool autopilot;
        int best;
        readonly List<(Vector2 at, float age)> bubbles = new List<(Vector2, float)>();
        readonly List<(Vector2 at, float age, int value)> popups = new List<(Vector2, float, int)>();
        readonly System.Random fx = new System.Random(3);
        float bubbleTimer;

        ShapeBatch shapes;
        Camera2D camera2D;
        Camera cam;
        Vector2 view;

        void Awake()
        {
            shapes = new ShapeBatch();
            cam = Camera.main;
            if (cam != null)
            {
                if (!cam.TryGetComponent(out camera2D)) camera2D = cam.gameObject.AddComponent<Camera2D>();
                cam.backgroundColor = new Color32(150, 200, 235, 255);
            }
            best = PlayerPrefs.GetInt("Prototypes.DeepDive.Best", 0);
            autopilot = Array.IndexOf(Environment.GetCommandLineArgs(), "-ddBot") >= 0;
            if (autopilot) seed = 2;
            NewGame();
        }

        void OnDestroy() => shapes?.Dispose();

        void NewGame()
        {
            game = new DiveGame(seed++);
            game.Collected += (at, value) => popups.Add((at, 0f, value));
            ballast = 0f;
            view = game.Diver.Position;
        }

        void Update()
        {
            if (LabInput.KeyDown(Key.P)) autopilot = !autopilot;
            if (game.State == DiveState.Over && (LabInput.KeyDown(Key.Space) || autopilot && Time.frameCount % 240 == 0)) NewGame();

            Vector2 input = Vector2.zero;
            if (LabInput.KeyHeld(Key.W) || LabInput.KeyHeld(Key.UpArrow)) input.y += 1f;
            if (LabInput.KeyHeld(Key.S) || LabInput.KeyHeld(Key.DownArrow)) input.y -= 1f;
            if (LabInput.KeyHeld(Key.D) || LabInput.KeyHeld(Key.RightArrow)) input.x += 1f;
            if (LabInput.KeyHeld(Key.A) || LabInput.KeyHeld(Key.LeftArrow)) input.x -= 1f;
            if (LabInput.KeyHeld(Key.E)) ballast = Mathf.Min(1f, ballast + Time.deltaTime);
            if (LabInput.KeyHeld(Key.Q)) ballast = Mathf.Max(-1f, ballast - Time.deltaTime);

            accumulator = Mathf.Min(accumulator + Time.deltaTime, 0.1f);
            while (accumulator >= Dt)
            {
                accumulator -= Dt;
                if (autopilot)
                {
                    var steer = DiveBot.Steer(game);
                    game.Step(steer.input, steer.ballast, Dt);
                    ballast = steer.ballast;
                }
                else game.Step(input, ballast, Dt);
            }
            if (game.Score > best)
            {
                best = game.Score;
                PlayerPrefs.SetInt("Prototypes.DeepDive.Best", best);
            }

            // Bubbles while underwater, more when swimming hard
            var d = game.Diver;
            bubbleTimer -= Time.deltaTime * (1f + d.Velocity.magnitude);
            if (d.InWater && bubbleTimer <= 0f)
            {
                bubbleTimer = 0.4f;
                bubbles.Add((d.Position + new Vector2(0.3f, 0.2f), 0f));
            }
            for (int i = bubbles.Count - 1; i >= 0; i--)
            {
                var (at, age) = bubbles[i];
                age += Time.deltaTime;
                at += new Vector2(Mathf.Sin(age * 6f + i) * 0.3f, 1.5f) * Time.deltaTime + DiveGame.Current(at) * Time.deltaTime;
                if (at.y > 0f || age > 6f) bubbles.RemoveAt(i);
                else bubbles[i] = (at, age);
            }
            for (int i = popups.Count - 1; i >= 0; i--)
            {
                var (at, age, value) = popups[i];
                age += Time.deltaTime;
                if (age > 1f) popups.RemoveAt(i);
                else popups[i] = (at + Vector2.up * Time.deltaTime, age, value);
            }

            float k = 1f - Mathf.Exp(-Time.deltaTime * 3f);
            view = Vector2.Lerp(view, d.Position + d.Velocity * 0.4f, k);
            if (camera2D != null) camera2D.View = new Rect(view.x - 14f, view.y - 9f, 28f, 18f);
        }

        readonly List<Vector3> quad = new List<Vector3>();

        void LateUpdate()
        {
            shapes.Clear();
            float x0 = view.x - 30f, x1 = view.x + 30f;
            // Water darkening with depth, in bands
            for (int band = 0; band < 30; band++)
            {
                float bottom = -band - 1f;
                float t = Mathf.Clamp01(band / 26f);
                shapes.FillRect(new Rect(x0, bottom, x1 - x0, 1.01f), Color.Lerp(new Color(0.2f, 0.55f, 0.75f), new Color(0.03f, 0.08f, 0.18f), t));
            }
            // The current band: faint streaks that move with it
            for (int i = 0; i < 40; i++)
            {
                float y = -7f - (i * 0.37f % 4f);
                float x = Mathf.Repeat(i * 7.3f + Time.time * DiveGame.Current(new Vector2(0f, y)).x, 60f) + x0;
                float strength = DiveGame.Current(new Vector2(0f, y)).x / 2.5f;
                shapes.ThickLine(new Vector2(x, y), new Vector2(x + 1.2f, y), 0.04f, new Color(0.6f, 0.85f, 1f, 0.25f * strength));
            }
            // Seabed
            for (float x = Mathf.Floor(x0); x < x1; x += 0.5f)
            {
                quad.Clear();
                quad.Add(new Vector3(x, DiveGame.Seabed(x)));
                quad.Add(new Vector3(x + 0.5f, DiveGame.Seabed(x + 0.5f)));
                quad.Add(new Vector3(x + 0.5f, -40f));
                quad.Add(new Vector3(x, -40f));
                shapes.ConvexPolygon(quad, new Color(0.55f, 0.48f, 0.35f));
            }
            // Side walls of the area
            shapes.FillRect(new Rect(-DiveGame.Width / 2f - 20f, -40f, 20f, 40f), new Color(0.3f, 0.28f, 0.24f));
            shapes.FillRect(new Rect(DiveGame.Width / 2f, -40f, 20f, 40f), new Color(0.3f, 0.28f, 0.24f));

            foreach (var p in game.Pearls)
            {
                shapes.Disc(p + Vector2.down * 0.15f, 0.35f, new Color(0.35f, 0.3f, 0.4f));
                shapes.Disc(p, 0.16f + 0.04f * DiveGame.Value(p), new Color(0.97f, 0.95f, 1f));
            }
            foreach (var j in game.Jellies)
            {
                for (int t = 0; t < 4; t++)
                {
                    float sway = Mathf.Sin(Time.time * 2f + t + j.Phase) * 0.2f;
                    shapes.ThickLine(j.Position + new Vector2(-0.4f + t * 0.27f, 0f), j.Position + new Vector2(-0.4f + t * 0.27f + sway, -1.1f), 0.05f, new Color(1f, 0.6f, 0.9f, 0.7f));
                }
                shapes.Disc(j.Position, j.Radius, new Color(1f, 0.55f, 0.85f, 0.85f));
            }
            foreach (var (at, age) in bubbles) shapes.Disc(at, 0.08f + age * 0.02f, new Color(0.85f, 0.95f, 1f, 0.6f));

            var d = game.Diver;
            Vector2 heading = d.Velocity.sqrMagnitude > 0.05f ? d.Velocity.normalized : Vector2.right;
            Vector2 side = new Vector2(-heading.y, heading.x);
            var suit = game.Stung > 0f ? new Color(1f, 0.4f, 0.4f) : new Color(1f, 0.75f, 0.25f);
            shapes.Disc(d.Position, 0.38f, suit);
            shapes.Disc(d.Position + heading * 0.35f, 0.26f, suit);
            shapes.Disc(d.Position + heading * 0.48f + side * 0.08f, 0.12f, new Color(0.2f, 0.35f, 0.5f));
            shapes.ThickLine(d.Position - heading * 0.3f, d.Position - heading * 0.85f + side * Mathf.Sin(Time.time * 10f) * 0.2f, 0.18f, suit);
            shapes.Render();
        }

        void OnGUI()
        {
            var style = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(26 * PanelGUI.Scale), wordWrap = false };
            style.normal.textColor = Color.white;
            float centre = (Screen.width - PanelGUI.ScreenWidth + PanelGUI.LeftInset) / 2f;
            var d = game.Diver;
            GUI.Label(new Rect(centre - 300f, 12f * PanelGUI.Scale, 600f, 36f * PanelGUI.Scale), $"{game.Score} pearls   ·   {Mathf.Max(0f, -d.Position.y):0.0} m deep", style);
            // Air bar
            var bar = new Rect(centre - 150f * PanelGUI.Scale, 52f * PanelGUI.Scale, 300f * PanelGUI.Scale, 12f * PanelGUI.Scale);
            GUI.DrawTexture(bar, Texture2D.whiteTexture, ScaleMode.StretchToFill, false, 0f, new Color(0f, 0f, 0f, 0.5f), 0f, 4f);
            var fill = new Rect(bar.x, bar.y, bar.width * d.Oxygen, bar.height);
            GUI.DrawTexture(fill, Texture2D.whiteTexture, ScaleMode.StretchToFill, false, 0f, d.Oxygen < 0.25f ? new Color(1f, 0.35f, 0.3f) : new Color(0.5f, 0.9f, 1f), 0f, 4f);
            if (cam != null)
                foreach (var (at, age, value) in popups)
                {
                    Vector3 s = cam.WorldToScreenPoint(at);
                    style.fontSize = Mathf.RoundToInt(18 * PanelGUI.Scale);
                    style.normal.textColor = new Color(1f, 1f, 1f, 1f - age);
                    GUI.Label(new Rect(s.x - 40f, Screen.height - s.y - 30f, 80f, 24f), $"+{value}", style);
                }
            if (game.State == DiveState.Over)
            {
                style.fontSize = Mathf.RoundToInt(40 * PanelGUI.Scale);
                style.normal.textColor = Color.white;
                GUI.Label(new Rect(centre - 300f, Screen.height * 0.35f, 600f, 60f), "OUT OF AIR · Space", style);
            }

            PanelGUI.Begin();
            PanelGUI.Title("Deep Dive", "Momentum, drag, ballast, air");
            PanelGUI.Header("Dive");
            PanelGUI.Value("Score · best", $"{game.Score} · {best}");
            PanelGUI.Value("Air left", $"{d.Oxygen * Diver.OxygenSeconds:0.0} s");
            PanelGUI.Value("Deepest", $"{game.DeepestDive:0.0} m");
            PanelGUI.Value("Speed", $"{d.Velocity.magnitude:0.00} m/s");
            PanelGUI.Value("Current here", $"{DiveGame.Current(d.Position).x:0.0} m/s");
            PanelGUI.Header("Ballast (Q / E)");
            ballast = PanelGUI.Slider("Ballast", ballast, -1f, 1f, "+0.00;-0.00");
            PanelGUI.Muted(ballast > 0.05f ? "Floating up" : ballast < -0.05f ? "Sinking" : "Neutral: holds its depth");
            PanelGUI.Header("Water");
            PanelGUI.Value("Top speed (thrust)", $"{Diver.TerminalSpeed(Diver.Thrust):0.00} m/s");
            PanelGUI.Value("Rise speed (ballast)", $"{Diver.TerminalSpeed(Diver.BallastAcceleration):0.00} m/s");
            PanelGUI.Muted("Drag k·v + c·v² against the water, not the ground: in the current you drift with it.");
            autopilot = PanelGUI.Toggle("Autopilot (P)", autopilot);
            if (PanelGUI.Button("New dive")) NewGame();
            PanelGUI.End();
        }
    }
}
