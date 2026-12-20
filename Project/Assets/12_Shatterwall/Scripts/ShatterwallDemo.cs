// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Prototypes.Shared;

namespace Prototypes.Shatterwall
{
    /// <summary> Bat and ball against a wall of glass bricks, with the angle set by where the ball meets the bat </summary>
    [DemoScene("SW_Shatterwall")]
    public class ShatterwallDemo : MonoBehaviour
    {
        const float Dt = 1f / 120f;

        WallGame game;
        int seed = Environment.TickCount, startLevel;
        float accumulator, clearedTimer, shake;
        bool autopilot, showPath = true, mouseControl = true;
        int best, totalScore;
        Vector2 lastMouse;
        readonly List<(Vector2 at, float age, Color color)> shards = new List<(Vector2, float, Color)>();

        ShapeBatch shapes;
        Camera2D camera2D;
        Camera cam;

        static readonly Color[] RowColors =
        {
            new Color(0.95f, 0.35f, 0.45f), new Color(0.98f, 0.6f, 0.3f), new Color(0.95f, 0.85f, 0.35f),
            new Color(0.45f, 0.85f, 0.5f), new Color(0.35f, 0.7f, 0.95f), new Color(0.6f, 0.5f, 0.95f),
        };

        void Awake()
        {
            shapes = new ShapeBatch();
            cam = Camera.main;
            if (cam != null)
            {
                if (!cam.TryGetComponent(out camera2D)) camera2D = cam.gameObject.AddComponent<Camera2D>();
                cam.backgroundColor = new Color32(16, 20, 32, 255);
                camera2D.AllowPan = false;
                camera2D.View = new Rect(-WallGame.HalfWidth - 0.5f, -0.5f, 2f * WallGame.HalfWidth + 1f, WallGame.Top + 1f);
            }
            best = PlayerPrefs.GetInt("Prototypes.Shatterwall.Best", 0);
            autopilot = Array.IndexOf(Environment.GetCommandLineArgs(), "-swBot") >= 0;
            if (autopilot) seed = 1;
            NewGame();
        }

        void OnDestroy() => shapes?.Dispose();

        void NewGame()
        {
            totalScore = 0;
            Setup(new WallGame(seed++, startLevel));
        }

        void Setup(WallGame g)
        {
            game = g;
            game.BrickBroken += (at, row) =>
            {
                shake = 0.12f;
                for (int k = 0; k < 6; k++) shards.Add((at + new Vector2((k - 2.5f) * 0.15f, 0f), -k * 0.01f, RowColors[Mathf.Min(row, RowColors.Length - 1)]));
            };
        }

        void Update()
        {
            if (LabInput.KeyDown(Key.P)) autopilot = !autopilot;
            if (game.State == WallState.Lost && (LabInput.KeyDown(Key.Enter) || autopilot && Time.frameCount % 300 == 0)) NewGame();
            if (game.State == WallState.Cleared)
            {
                clearedTimer += Time.deltaTime;
                if (clearedTimer > 1.5f)
                {
                    clearedTimer = 0f;
                    totalScore += game.Score;
                    int lives = game.Lives;
                    var next = new WallGame(seed++, game.Level + 1) { Lives = lives };
                    Setup(next);
                }
            }

            float move = (LabInput.KeyHeld(Key.D) || LabInput.KeyHeld(Key.RightArrow) ? 1f : 0f) - (LabInput.KeyHeld(Key.A) || LabInput.KeyHeld(Key.LeftArrow) ? 1f : 0f);
            bool launch = LabInput.KeyDown(Key.Space) || LabInput.LeftDown && !LabInput.MouseOverPanel;
            // The mouse steers the bat when it moves over the field
            Vector2 mouse = LabInput.MousePosition;
            float? mouseTarget = null;
            if (mouseControl && cam != null && !LabInput.MouseOverPanel && (mouse - lastMouse).sqrMagnitude > 1f) mouseTarget = cam.ScreenToWorldPoint(mouse).x;
            lastMouse = mouse;

            accumulator = Mathf.Min(accumulator + Time.deltaTime, 0.1f);
            while (accumulator >= Dt)
            {
                accumulator -= Dt;
                if (autopilot)
                {
                    var (m, l) = WallBot.Steer(game);
                    game.Step(m, l, Dt);
                    continue;
                }
                float step = move;
                if (mouseTarget.HasValue && move == 0f) step = Mathf.Clamp((mouseTarget.Value - game.BatX) * 8f, -1f, 1f);
                game.Step(step, launch, Dt);
                launch = false;
            }
            int score = totalScore + game.Score;
            if (score > best && !autopilot)
            {
                best = score;
                PlayerPrefs.SetInt("Prototypes.Shatterwall.Best", best);
            }
            shake = Mathf.Max(0f, shake - Time.deltaTime);
            for (int i = shards.Count - 1; i >= 0; i--)
            {
                var (at, age, color) = shards[i];
                age += Time.deltaTime;
                if (age > 0.8f) shards.RemoveAt(i);
                else shards[i] = (at, age, color);
            }
        }

        void LateUpdate()
        {
            shapes.Clear();
            Vector2 jolt = shake > 0f ? new Vector2(Mathf.Sin(Time.time * 90f), Mathf.Cos(Time.time * 77f)) * shake * 0.4f : Vector2.zero;
            shapes.FillRect(new Rect(-WallGame.HalfWidth, 0f, 2f * WallGame.HalfWidth, WallGame.Top), new Color(0.07f, 0.09f, 0.15f));
            for (float y = 1f; y < WallGame.Top; y += 1f) shapes.Line(new Vector2(-WallGame.HalfWidth, y), new Vector2(WallGame.HalfWidth, y), new Color(1f, 1f, 1f, 0.025f));
            shapes.ThickLine(new Vector2(-WallGame.HalfWidth, 0f), new Vector2(-WallGame.HalfWidth, WallGame.Top), 0.15f, new Color(0.4f, 0.45f, 0.6f));
            shapes.ThickLine(new Vector2(WallGame.HalfWidth, 0f), new Vector2(WallGame.HalfWidth, WallGame.Top), 0.15f, new Color(0.4f, 0.45f, 0.6f));
            shapes.ThickLine(new Vector2(-WallGame.HalfWidth, WallGame.Top), new Vector2(WallGame.HalfWidth, WallGame.Top), 0.15f, new Color(0.4f, 0.45f, 0.6f));

            foreach (var b in game.Bricks)
            {
                var r = b.Rect;
                r.position += jolt;
                if (b.Steel)
                {
                    shapes.FillRect(r, new Color(0.55f, 0.58f, 0.65f));
                    shapes.Line(r.min + new Vector2(0.1f, 0.1f), r.max - new Vector2(0.1f, 0.1f), new Color(0.8f, 0.82f, 0.9f));
                    continue;
                }
                Color c = RowColors[Mathf.Min(b.Y, RowColors.Length - 1)];
                shapes.FillRect(r, c * (0.55f + 0.15f * b.Health));
                shapes.FillRect(new Rect(r.x, r.yMax - 0.1f, r.width, 0.1f), Color.Lerp(c, Color.white, 0.5f));
                if (b.Health > 1) shapes.Rect(new Rect(r.x + 0.08f, r.y + 0.08f, r.width - 0.16f, r.height - 0.16f), new Color(1f, 1f, 1f, 0.15f * b.Health));
            }

            if (showPath)
                foreach (var ball in game.Balls)
                {
                    if (ball.Velocity.y >= 0f || game.State != WallState.Playing) continue;
                    float x = WallGame.LandingX(ball.Position, ball.Velocity);
                    shapes.Circle(new Vector2(x, WallGame.BatY + 0.4f), 0.25f, new Color(1f, 1f, 1f, 0.4f));
                }

            foreach (var d in game.Drops)
            {
                Color c = d.Power == Power.Wide ? new Color(0.4f, 0.9f, 0.5f) : d.Power == Power.Multi ? new Color(0.95f, 0.75f, 0.3f) : new Color(0.5f, 0.7f, 1f);
                shapes.FillRect(new Rect(d.Position.x - 0.45f, d.Position.y - 0.18f, 0.9f, 0.36f), c);
                shapes.Rect(new Rect(d.Position.x - 0.45f, d.Position.y - 0.18f, 0.9f, 0.36f), Color.white);
            }

            var bat = new Rect(game.BatX - game.BatWidth / 2f, WallGame.BatY - WallGame.BatHeight / 2f, game.BatWidth, WallGame.BatHeight);
            shapes.FillRect(bat, new Color(0.85f, 0.88f, 0.95f));
            shapes.FillRect(new Rect(bat.x, bat.y, 0.3f, bat.height), new Color(0.95f, 0.4f, 0.35f));
            shapes.FillRect(new Rect(bat.xMax - 0.3f, bat.y, 0.3f, bat.height), new Color(0.95f, 0.4f, 0.35f));
            foreach (var ball in game.Balls)
            {
                shapes.Disc(ball.Position - ball.Velocity.normalized * 0.2f, WallGame.BallRadius * 0.8f, new Color(1f, 1f, 1f, 0.2f));
                shapes.Disc(ball.Position, WallGame.BallRadius, game.SlowTimer > 0f ? new Color(0.6f, 0.8f, 1f) : Color.white);
            }
            foreach (var (at, age, color) in shards)
            {
                if (age < 0f) continue;
                Vector2 p = at + new Vector2(Mathf.Sin(at.x * 13f) * age * 2f, -age * age * 9f);
                shapes.FillRect(new Rect(p.x - 0.07f, p.y - 0.07f, 0.14f, 0.14f), color * new Color(1f, 1f, 1f, 1f - age / 0.8f));
            }
            shapes.Render();
        }

        void OnGUI()
        {
            var style = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(24 * PanelGUI.Scale), wordWrap = false };
            style.normal.textColor = Color.white;
            float centre = (Screen.width - PanelGUI.ScreenWidth + PanelGUI.LeftInset) / 2f;
            GUI.Label(new Rect(centre - 300f, 6f * PanelGUI.Scale, 600f, 30f * PanelGUI.Scale), $"{totalScore + game.Score:N0}   ·   wall {game.Level + 1}   ·   {new string('●', Mathf.Max(0, game.Lives))}", style);
            style.fontSize = Mathf.RoundToInt(34 * PanelGUI.Scale);
            if (game.State == WallState.Serving) GUI.Label(new Rect(centre - 300f, Screen.height * 0.6f, 600f, 50f), "Space or click to serve", style);
            if (game.State == WallState.Cleared) GUI.Label(new Rect(centre - 300f, Screen.height * 0.45f, 600f, 50f), "WALL DOWN", style);
            if (game.State == WallState.Lost) GUI.Label(new Rect(centre - 300f, Screen.height * 0.45f, 600f, 50f), "OUT OF BALLS · Enter", style);

            PanelGUI.Begin();
            PanelGUI.Title("Shatterwall", "Bat, ball and a wall of bricks");
            PanelGUI.Header("Game");
            PanelGUI.Value("Score · best", $"{totalScore + game.Score:N0} · {best:N0}");
            PanelGUI.Value("Bricks left", game.Breakable.ToString());
            PanelGUI.Value("Ball speed", $"{game.Speed:0.0} m/s of {WallGame.MaxSpeed:0}" + (game.SlowTimer > 0f ? " (slowed)" : ""));
            PanelGUI.Value("Wide bat · slow ball", $"{game.WideTimer:0} s · {game.SlowTimer:0} s");
            PanelGUI.Muted("Where the ball meets the bat sets its way out: straight up in the middle, 60° at the ends. " +
                           "Every brick broken makes it a little faster.");
            int level = PanelGUI.IntSlider("Start at wall", startLevel + 1, 1, WallGame.Layouts.Length) - 1;
            if (level != startLevel)
            {
                startLevel = level;
                NewGame();
            }
            showPath = PanelGUI.Toggle("Show where the ball will land", showPath);
            mouseControl = PanelGUI.Toggle("Mouse moves the bat", mouseControl);
            PanelGUI.Header("Autopilot");
            autopilot = PanelGUI.Toggle("Autopilot (P)", autopilot);
            PanelGUI.Muted("The bot folds the ball's path at the walls to find where it lands, then stands so the ball leaves towards a column with bricks left.");
            if (PanelGUI.Button("New game (Enter)")) NewGame();
            PanelGUI.End();
        }
    }
}
