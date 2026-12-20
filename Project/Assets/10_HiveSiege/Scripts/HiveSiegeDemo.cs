// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Prototypes.Shared;

namespace Prototypes.HiveSiege
{
    /// <summary> A marching swarm of beetles, wax walls that crumble, and one shot at a time </summary>
    [DemoScene("HS_HiveSiege")]
    public class HiveSiegeDemo : MonoBehaviour
    {
        const float Dt = 1f / 120f;

        SiegeGame game;
        int seed = Environment.TickCount;
        float accumulator, clearedTimer;
        bool autopilot, legsUp, showLead;
        int best;
        readonly List<(Vector2 at, float age, int points)> pops = new List<(Vector2, float, int)>();
        readonly List<Vector3> poly = new List<Vector3>();

        ShapeBatch shapes;
        Camera2D camera2D;

        static readonly Color[] RowColors =
        {
            new Color(0.95f, 0.45f, 0.75f), new Color(0.55f, 0.6f, 1f), new Color(0.55f, 0.6f, 1f), new Color(0.45f, 0.9f, 0.6f), new Color(0.45f, 0.9f, 0.6f),
        };

        void Awake()
        {
            shapes = new ShapeBatch();
            var cam = Camera.main;
            if (cam != null)
            {
                if (!cam.TryGetComponent(out camera2D)) camera2D = cam.gameObject.AddComponent<Camera2D>();
                cam.backgroundColor = new Color32(14, 18, 30, 255);
                camera2D.AllowPan = false;
                camera2D.View = new Rect(-SiegeGame.HalfWidth - 0.5f, -0.6f, 2f * SiegeGame.HalfWidth + 1f, SiegeGame.Top + 2.2f);
            }
            best = PlayerPrefs.GetInt("Prototypes.HiveSiege.Best", 0);
            autopilot = Array.IndexOf(Environment.GetCommandLineArgs(), "-hsBot") >= 0;
            if (autopilot) seed = 1;
            NewGame();
        }

        void OnDestroy() => shapes?.Dispose();

        void NewGame()
        {
            game = new SiegeGame(seed++);
            game.BugKilled += (at, points) => pops.Add((at, 0f, points));
            game.PlayerHit += at => pops.Add((at, 0f, 0));
            game.Marched += () => legsUp = !legsUp;
        }

        void Update()
        {
            if (LabInput.KeyDown(Key.P)) autopilot = !autopilot;
            if (game.State == SiegeState.Lost && (LabInput.KeyDown(Key.Enter) || autopilot && Time.frameCount % 300 == 0)) NewGame();
            if (game.State == SiegeState.WaveCleared)
            {
                clearedTimer += Time.deltaTime;
                if (clearedTimer > 1.5f)
                {
                    clearedTimer = 0f;
                    game.NewWave();
                }
            }

            float move = (LabInput.KeyHeld(Key.D) || LabInput.KeyHeld(Key.RightArrow) ? 1f : 0f) - (LabInput.KeyHeld(Key.A) || LabInput.KeyHeld(Key.LeftArrow) ? 1f : 0f);
            bool fire = LabInput.KeyHeld(Key.Space) || LabInput.LeftHeld && !LabInput.MouseOverPanel;
            accumulator = Mathf.Min(accumulator + Time.deltaTime, 0.1f);
            while (accumulator >= Dt)
            {
                accumulator -= Dt;
                if (autopilot)
                {
                    var (m, f) = SiegeBot.Steer(game);
                    game.Step(m, f, Dt);
                }
                else game.Step(move, fire, Dt);
            }
            if (game.Score > best && !autopilot)
            {
                best = game.Score;
                PlayerPrefs.SetInt("Prototypes.HiveSiege.Best", best);
            }
            for (int i = pops.Count - 1; i >= 0; i--)
            {
                var (at, age, points) = pops[i];
                age += Time.deltaTime;
                if (age > 0.8f) pops.RemoveAt(i);
                else pops[i] = (at, age, points);
            }
        }

        void Beetle(Vector2 p, Color c, int row)
        {
            float leg = legsUp ? 0.12f : -0.12f;
            for (int s = -1; s <= 1; s += 2)
            {
                shapes.ThickLine(p + new Vector2(s * 0.2f, 0.05f), p + new Vector2(s * 0.42f, 0.15f + leg), 0.05f, c * 0.7f);
                shapes.ThickLine(p + new Vector2(s * 0.2f, -0.1f), p + new Vector2(s * 0.42f, -0.25f - leg), 0.05f, c * 0.7f);
                shapes.ThickLine(p + new Vector2(s * 0.08f, 0.25f), p + new Vector2(s * (0.2f + (row == 0 ? 0.1f : 0f)), 0.42f), 0.04f, c * 0.8f);
            }
            shapes.Disc(p + new Vector2(0f, -0.05f), 0.27f, c);
            shapes.Disc(p + new Vector2(0f, 0.2f), 0.14f, c * 0.75f);
            shapes.Line(p + new Vector2(0f, 0.12f), p + new Vector2(0f, -0.3f), c * 0.5f);
        }

        void LateUpdate()
        {
            shapes.Clear();
            // Grass along the ground and a few stars
            for (int i = 0; i < 40; i++)
            {
                float x = -SiegeGame.HalfWidth + i * 0.47f;
                shapes.Disc(new Vector2(Mathf.Repeat(x * 7.3f, 18f) - 9f, 4f + Mathf.Repeat(x * 13.1f, 8.5f)), 0.03f, new Color(1f, 1f, 1f, 0.4f));
            }
            shapes.FillRect(new Rect(-SiegeGame.HalfWidth - 0.5f, -0.6f, 2f * SiegeGame.HalfWidth + 1f, 0.5f), new Color(0.15f, 0.3f, 0.18f));

            for (int w = 0; w < SiegeGame.Walls; w++)
            for (int x = 0; x < SiegeGame.WallCols; x++)
            for (int y = 0; y < SiegeGame.WallRows; y++)
            {
                if (!game.WallCells[w, x, y]) continue;
                Vector2 c = SiegeGame.WallCellPosition(w, x, y);
                float h = SiegeGame.WallCell / 2f;
                shapes.FillRect(new Rect(c.x - h, c.y - h, 2f * h, 2f * h), (x + y) % 2 == 0 ? new Color(0.95f, 0.7f, 0.25f) : new Color(0.85f, 0.6f, 0.2f));
            }

            foreach (var b in game.Bugs)
                if (b.Alive) Beetle(game.BugPosition(b), RowColors[b.Row], b.Row);
            if (showLead)
                for (int c = 0; c < SiegeGame.Columns; c++)
                {
                    int i = game.LowestIn(c);
                    if (i < 0) continue;
                    Vector2 lead = SiegeBot.Lead(game, game.BugPosition(game.Bugs[i]));
                    shapes.Circle(lead, 0.3f, new Color(1f, 1f, 1f, 0.35f));
                }

            if (game.Queen.HasValue)
            {
                Vector2 q = game.Queen.Value;
                shapes.Disc(q, 0.5f, new Color(0.95f, 0.85f, 0.3f));
                shapes.Disc(q + new Vector2(0f, 0.1f), 0.28f, new Color(0.6f, 0.35f, 0.15f));
                for (int k = -1; k <= 1; k++) shapes.Disc(q + new Vector2(k * 0.2f, 0.45f), 0.08f, new Color(1f, 0.9f, 0.4f));
            }
            if (game.Shot.HasValue) shapes.ThickLine(game.Shot.Value, game.Shot.Value - new Vector2(0f, 0.45f), 0.08f, new Color(0.8f, 1f, 0.9f));
            foreach (var s in game.Spores)
            {
                float wob = Mathf.Sin(s.y * 6f) * 0.08f;
                shapes.Disc(s + new Vector2(wob, 0f), 0.13f, new Color(0.75f, 1f, 0.35f));
                shapes.Disc(s + new Vector2(-wob, 0.2f), 0.07f, new Color(0.75f, 1f, 0.35f, 0.5f));
            }

            bool blink = game.Respawn > 0f && Mathf.Repeat(Time.time * 8f, 1f) < 0.5f;
            if (!blink && game.State != SiegeState.Lost)
            {
                Vector2 p = new Vector2(game.PlayerX, SiegeGame.PlayerY);
                poly.Clear();
                poly.Add(p + new Vector2(-0.55f, -0.3f));
                poly.Add(p + new Vector2(0.55f, -0.3f));
                poly.Add(p + new Vector2(0.35f, 0.05f));
                poly.Add(p + new Vector2(-0.35f, 0.05f));
                shapes.ConvexPolygon(poly, new Color(0.3f, 0.75f, 0.95f));
                shapes.ThickLine(p, p + new Vector2(0f, 0.45f), 0.14f, new Color(0.6f, 0.9f, 1f));
            }
            foreach (var (at, age, points) in pops)
            {
                float t = age / 0.8f;
                Color c = points == 0 ? new Color(1f, 0.4f, 0.3f, 1f - t) : new Color(1f, 1f, 0.7f, 1f - t);
                for (int k = 0; k < 8; k++)
                {
                    float a = k * Mathf.PI / 4f;
                    shapes.Disc(at + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * t * 0.9f, 0.08f * (1f - t), c);
                }
            }
            shapes.Render();
        }

        void OnGUI()
        {
            var style = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(24 * PanelGUI.Scale), wordWrap = false };
            style.normal.textColor = Color.white;
            float centre = (Screen.width - PanelGUI.ScreenWidth + PanelGUI.LeftInset) / 2f;
            GUI.Label(new Rect(centre - 300f, 8f * PanelGUI.Scale, 600f, 34f * PanelGUI.Scale), $"{game.Score:N0}   ·   wave {game.Wave}   ·   {new string('♥', Mathf.Max(0, game.Lives))}", style);
            style.fontSize = Mathf.RoundToInt(38 * PanelGUI.Scale);
            if (game.State == SiegeState.Lost) GUI.Label(new Rect(centre - 300f, Screen.height * 0.45f, 600f, 60f), "THE HIVE WINS · Enter", style);
            if (game.State == SiegeState.WaveCleared) GUI.Label(new Rect(centre - 300f, Screen.height * 0.45f, 600f, 60f), "WAVE CLEARED", style);

            PanelGUI.Begin();
            PanelGUI.Title("Hive Siege", "A marching swarm and one shot at a time");
            PanelGUI.Header("Game");
            PanelGUI.Value("Score · best", $"{game.Score:N0} · {best:N0}");
            PanelGUI.Value("Wave · lives", $"{game.Wave} · {game.Lives}");
            PanelGUI.Value("Shots fired", game.ShotsFired.ToString());
            PanelGUI.Header("The march");
            PanelGUI.Value("Beetles left", $"{game.Alive} of {SiegeGame.Columns * SiegeGame.Rows}");
            PanelGUI.Value("Step every", $"{game.StepInterval * 1000f:0} ms");
            PanelGUI.Value("Steps so far", game.MarchSteps.ToString());
            PanelGUI.Muted("The swarm moves one step at a time and waits in proportion to how many beetles are left: the last one " +
                           "runs eleven times faster than the full swarm. At a wall it drops a row and turns.");
            PanelGUI.Header("Autopilot");
            autopilot = PanelGUI.Toggle("Autopilot (P)", autopilot);
            showLead = PanelGUI.Toggle("Show where shots must aim", showLead);
            PanelGUI.Muted("The bot keeps out from under each spore's landing spot and fires where the lowest beetle will be when the shot gets there.");
            if (PanelGUI.Button("New game (Enter)")) NewGame();
            PanelGUI.End();
        }
    }
}
