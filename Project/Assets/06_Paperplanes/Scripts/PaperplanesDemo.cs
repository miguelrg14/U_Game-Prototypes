// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Prototypes.Shared;

namespace Prototypes.Paperplanes
{
    /// <summary> A paper plane over a desk against waves of enemy planes that fire back </summary>
    [DemoScene("PP_Paperplanes")]
    public class PaperplanesDemo : MonoBehaviour
    {
        const float Dt = 1f / 120f;

        PaperGame game;
        int seed = Environment.TickCount;
        float accumulator;
        bool autopilot;
        int best;
        readonly List<(Vector2 at, float age, bool player)> bursts = new List<(Vector2, float, bool)>();
        readonly List<Vector3> poly = new List<Vector3>();

        ShapeBatch shapes;
        Camera2D camera2D;

        static readonly (Vector2 at, Vector2 size, float angle, Color color)[] Desk =
        {
            (new Vector2(-5.5f, 4f), new Vector2(2.2f, 3f), 12f, new Color(0.95f, 0.85f, 0.35f)),   // sticky note
            (new Vector2(4.5f, -2f), new Vector2(0.35f, 5f), -25f, new Color(0.95f, 0.75f, 0.25f)), // pencil
            (new Vector2(-4f, -6f), new Vector2(1.6f, 0.8f), 30f, new Color(0.95f, 0.55f, 0.6f)),   // eraser
            (new Vector2(5f, 7f), new Vector2(1.2f, 3.2f), 70f, new Color(0.45f, 0.5f, 0.6f)),      // stapler
            (new Vector2(0.5f, 1f), new Vector2(2f, 2f), 20f, new Color(0.35f, 0.6f, 0.9f)),        // cube
        };

        void Awake()
        {
            shapes = new ShapeBatch();
            var cam = Camera.main;
            if (cam != null)
            {
                if (!cam.TryGetComponent(out camera2D)) camera2D = cam.gameObject.AddComponent<Camera2D>();
                cam.backgroundColor = new Color32(214, 200, 176, 255);
                camera2D.AllowPan = false;
                camera2D.View = new Rect(-PaperGame.HalfWidth - 1f, -PaperGame.HalfHeight - 0.5f, 2f * PaperGame.HalfWidth + 2f, 2f * PaperGame.HalfHeight + 1f);
            }
            best = PlayerPrefs.GetInt("Prototypes.Paperplanes.Best", 0);
            autopilot = Array.IndexOf(Environment.GetCommandLineArgs(), "-ppBot") >= 0;
            if (autopilot) seed = 1;
            NewGame();
        }

        void OnDestroy() => shapes?.Dispose();

        void NewGame()
        {
            game = new PaperGame(seed++);
            game.Exploded += (at, player) => bursts.Add((at, 0f, player));
        }

        void Update()
        {
            if (LabInput.KeyDown(Key.P)) autopilot = !autopilot;
            if (game.State != SkyState.Playing && (LabInput.KeyDown(Key.Enter) || autopilot && Time.frameCount % 300 == 0)) NewGame();

            Vector2 input = Vector2.zero;
            if (LabInput.KeyHeld(Key.W) || LabInput.KeyHeld(Key.UpArrow)) input.y += 1f;
            if (LabInput.KeyHeld(Key.S) || LabInput.KeyHeld(Key.DownArrow)) input.y -= 1f;
            if (LabInput.KeyHeld(Key.D) || LabInput.KeyHeld(Key.RightArrow)) input.x += 1f;
            if (LabInput.KeyHeld(Key.A) || LabInput.KeyHeld(Key.LeftArrow)) input.x -= 1f;
            bool fire = LabInput.KeyHeld(Key.Space) || LabInput.LeftHeld && !LabInput.MouseOverPanel;

            accumulator = Mathf.Min(accumulator + Time.deltaTime, 0.1f);
            while (accumulator >= Dt)
            {
                accumulator -= Dt;
                if (autopilot) game.Step(PaperBot.Steer(game), true, Dt);
                else game.Step(input, fire, Dt);
            }
            if (game.Score > best)
            {
                best = game.Score;
                PlayerPrefs.SetInt("Prototypes.Paperplanes.Best", best);
            }
            for (int i = bursts.Count - 1; i >= 0; i--)
            {
                var (at, age, player) = bursts[i];
                age += Time.deltaTime;
                if (age > 0.6f) bursts.RemoveAt(i);
                else bursts[i] = (at, age, player);
            }
        }

        void Plane(Vector2 at, Vector2 forward, float size, Color body, Color fold)
        {
            Vector2 side = new Vector2(-forward.y, forward.x);
            poly.Clear();
            poly.Add(at + forward * size);
            poly.Add(at - forward * size * 0.7f + side * size * 0.8f);
            poly.Add(at - forward * size * 0.45f);
            shapes.ConvexPolygon(poly, body);
            poly.Clear();
            poly.Add(at + forward * size);
            poly.Add(at - forward * size * 0.45f);
            poly.Add(at - forward * size * 0.7f - side * size * 0.8f);
            shapes.ConvexPolygon(poly, fold);
            shapes.ThickLine(at + forward * size, at - forward * size * 0.5f, size * 0.08f, fold * 0.8f);
        }

        void LateUpdate()
        {
            shapes.Clear();
            // The desk scrolls under the planes
            float scroll = Time.time * 2.5f;
            for (int i = -12; i <= 12; i++)
            {
                float y = Mathf.Repeat(i * 1.6f - scroll, 38.4f) - 19.2f;
                shapes.Line(new Vector2(-PaperGame.HalfWidth, y), new Vector2(PaperGame.HalfWidth, y), new Color(0.6f, 0.68f, 0.85f, 0.35f));
            }
            shapes.Line(new Vector2(-PaperGame.HalfWidth + 1.4f, -PaperGame.HalfHeight), new Vector2(-PaperGame.HalfWidth + 1.4f, PaperGame.HalfHeight), new Color(0.9f, 0.4f, 0.4f, 0.4f));
            foreach (var (at, size, angle, color) in Desk)
            {
                Vector2 c = new Vector2(at.x, Mathf.Repeat(at.y - scroll * 0.6f + 10.5f, 21f) - 10.5f);
                Quaternion r = Quaternion.Euler(0f, 0f, angle);
                poly.Clear();
                poly.Add(c + (Vector2)(r * new Vector2(-size.x, -size.y) * 0.5f));
                poly.Add(c + (Vector2)(r * new Vector2(size.x, -size.y) * 0.5f));
                poly.Add(c + (Vector2)(r * new Vector2(size.x, size.y) * 0.5f));
                poly.Add(c + (Vector2)(r * new Vector2(-size.x, size.y) * 0.5f));
                shapes.ConvexPolygon(poly, color * new Color(1f, 1f, 1f, 0.55f));
            }

            foreach (var s in game.Shots)
            {
                if (s.FromPlayer) shapes.ThickLine(s.Position, s.Position - new Vector2(0f, 0.5f), 0.1f, new Color(0.2f, 0.3f, 0.75f));
                else shapes.Disc(s.Position, 0.16f, new Color(0.85f, 0.2f, 0.2f));
            }
            foreach (var e in game.Enemies)
            {
                Vector2 forward = (PaperGame.Path(e.Kind, e.SpawnX, e.Age + 0.05f) - e.Position).normalized;
                if (forward.sqrMagnitude < 0.5f) forward = Vector2.down;
                switch (e.Kind)
                {
                    case EnemyKind.Glider: Plane(e.Position, forward, 0.55f, new Color(0.35f, 0.35f, 0.4f), new Color(0.22f, 0.22f, 0.27f)); break;
                    case EnemyKind.Weaver: Plane(e.Position, forward, 0.55f, new Color(0.55f, 0.3f, 0.55f), new Color(0.38f, 0.2f, 0.4f)); break;
                    default:
                        Plane(e.Position, Vector2.down, 0.9f, new Color(0.6f, 0.25f, 0.2f), new Color(0.42f, 0.16f, 0.13f));
                        for (int h = 0; h < e.Health; h++) shapes.Disc(e.Position + new Vector2(-0.5f + h * 0.2f, 1.1f), 0.07f, new Color(0.3f, 0.8f, 0.3f));
                        break;
                }
            }
            bool blink = game.Invulnerability > 0f && Mathf.Repeat(Time.time * 10f, 1f) < 0.5f;
            if (game.State != SkyState.Lost && !blink)
            {
                shapes.Disc(game.Player + new Vector2(0.3f, -0.4f), 0.5f, new Color(0f, 0f, 0f, 0.12f));
                Plane(game.Player, Vector2.up, 0.65f, Color.white, new Color(0.82f, 0.84f, 0.9f));
            }
            foreach (var (at, age, player) in bursts)
            {
                float t = age / 0.6f;
                shapes.Disc(at, 0.3f + t * 1.2f, new Color(1f, player ? 0.4f : 0.75f, 0.2f, 1f - t));
                shapes.Circle(at, 0.5f + t * 1.6f, new Color(1f, 1f, 1f, 1f - t));
            }
            shapes.Render();
        }

        void OnGUI()
        {
            var style = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(26 * PanelGUI.Scale), wordWrap = false };
            style.normal.textColor = new Color(0.15f, 0.15f, 0.2f);
            float centre = (Screen.width - PanelGUI.ScreenWidth + PanelGUI.LeftInset) / 2f;
            GUI.Label(new Rect(centre - 300f, 12f * PanelGUI.Scale, 600f, 36f * PanelGUI.Scale),
                $"{game.Score:N0}   ·   wave {Mathf.Min(game.WaveIndex + 1, PaperGame.Waves.Length)} / {PaperGame.Waves.Length}   ·   {new string('♥', Mathf.Max(0, game.Lives))}", style);
            if (game.State != SkyState.Playing)
            {
                style.fontSize = Mathf.RoundToInt(40 * PanelGUI.Scale);
                GUI.Label(new Rect(centre - 300f, Screen.height * 0.4f, 600f, 60f), game.State == SkyState.Won ? "SKY CLEARED · Enter" : "SHOT DOWN · Enter", style);
            }
            else if (game.Spawner == SpawnerState.Counting)
            {
                style.fontSize = Mathf.RoundToInt(30 * PanelGUI.Scale);
                GUI.Label(new Rect(centre - 300f, Screen.height * 0.4f, 600f, 50f), $"Wave {game.WaveIndex + 1}: {game.CurrentWave.Count} × {game.CurrentWave.Kind}", style);
            }

            PanelGUI.Begin();
            PanelGUI.Title("Paperplanes", "Waves of enemy planes that fire back");
            PanelGUI.Header("Flight");
            PanelGUI.Value("Score · best", $"{game.Score:N0} · {best:N0}");
            PanelGUI.Value("Lives", game.Lives.ToString());
            PanelGUI.Value("Shot down · escaped", $"{game.Kills} · {game.Escaped}");
            PanelGUI.Header("Wave spawner");
            PanelGUI.Value("Wave", $"{Mathf.Min(game.WaveIndex + 1, PaperGame.Waves.Length)} of {PaperGame.Waves.Length}");
            PanelGUI.Value("State", game.Spawner switch
            {
                SpawnerState.Counting => $"counting down {game.SpawnerTimer:0.0} s",
                SpawnerState.Spawning => $"spawning, {game.LeftToSpawn} to go",
                _ => $"waiting for {game.Enemies.Count} planes",
            });
            PanelGUI.Muted("Counting, spawning one plane at a time, then waiting until the whole wave is shot down or gone. " +
                           "Gliders fly straight, weavers swing, bombers stay up and aim at you.");
            autopilot = PanelGUI.Toggle("Autopilot (P)", autopilot);
            PanelGUI.Muted("The bot follows each of eleven moves for half a second against every shot and plane, and takes the safest one under a target.");
            if (PanelGUI.Button("New game")) NewGame();
            PanelGUI.End();
        }
    }
}
