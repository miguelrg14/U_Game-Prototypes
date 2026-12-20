// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Prototypes.Shared;

namespace Prototypes.DuneDash
{
    /// <summary> An endless desert run: jump rocks, duck hawks, faster all the time </summary>
    [DemoScene("DR_DuneDash")]
    public class DuneDashDemo : MonoBehaviour
    {
        const float Dt = 1f / 120f;
        const float ViewBehind = 4f, ViewWidth = 20f, Margin = 14f;

        DashGame game;
        readonly DashBot bot = new DashBot();
        int seed = Environment.TickCount;
        float accumulator, flash;
        bool autopilot, showSensor;
        int best;
        readonly List<Vector3> poly = new List<Vector3>();
        readonly List<(Vector2 at, float age)> dust = new List<(Vector2, float)>();

        ShapeBatch shapes;
        Camera2D camera2D;

        void Awake()
        {
            shapes = new ShapeBatch();
            var cam = Camera.main;
            if (cam != null)
            {
                if (!cam.TryGetComponent(out camera2D)) camera2D = cam.gameObject.AddComponent<Camera2D>();
                camera2D.AllowPan = false;
                camera2D.View = new Rect(-ViewBehind, -1.5f, ViewWidth, 7.5f);
            }
            best = PlayerPrefs.GetInt("Prototypes.DuneDash.Best", 0);
            autopilot = Array.IndexOf(Environment.GetCommandLineArgs(), "-ddBot") >= 0;
            if (autopilot) seed = 1;
            NewGame();
        }

        void OnDestroy() => shapes?.Dispose();

        void NewGame()
        {
            game = new DashGame(seed++);
            game.Milestone += _ => flash = 1f;
            game.Jumped += () => dust.Add((new Vector2(DashGame.RunnerX, 0f), 0f));
        }

        void Update()
        {
            if (LabInput.KeyDown(Key.P)) autopilot = !autopilot;
            bool jump = LabInput.KeyHeld(Key.Space) || LabInput.KeyHeld(Key.UpArrow) || LabInput.KeyHeld(Key.W) || LabInput.LeftHeld && !LabInput.MouseOverPanel;
            bool down = LabInput.KeyHeld(Key.DownArrow) || LabInput.KeyHeld(Key.S);
            if (game.State == RunState.Over)
            {
                if (LabInput.KeyDown(Key.Enter) || LabInput.KeyDown(Key.Space) || autopilot && Time.frameCount % 200 == 0) NewGame();
                jump = false;
            }
            accumulator = Mathf.Min(accumulator + Time.deltaTime, 0.1f);
            while (accumulator >= Dt)
            {
                accumulator -= Dt;
                if (autopilot)
                {
                    var (j, d) = bot.Step(game);
                    game.Step(j, d, Dt);
                }
                else game.Step(jump, down, Dt);
            }
            if ((int)game.Score > best && !autopilot)
            {
                best = (int)game.Score;
                PlayerPrefs.SetInt("Prototypes.DuneDash.Best", best);
            }
            flash = Mathf.Max(0f, flash - Time.deltaTime * 1.5f);
            for (int i = dust.Count - 1; i >= 0; i--)
            {
                var (at, age) = dust[i];
                age += Time.deltaTime;
                if (age > 0.5f) dust.RemoveAt(i);
                else dust[i] = (at, age);
            }
            // Day turns to night and back every 700 m
            if (Camera.main != null) Camera.main.backgroundColor = Sky(Day);
        }

        /// <summary> 1 at noon, 0 at midnight: day turns to night and back every 700 m </summary>
        float Day => 0.5f + 0.5f * Mathf.Cos(game.Distance / 700f * 2f * Mathf.PI);

        /// <summary> Night, dusk and day colours, blended by the time of day </summary>
        static Color Blend(float day, Color night, Color dusk, Color noon) =>
            day < 0.5f ? Color.Lerp(night, dusk, day * 2f) : Color.Lerp(dusk, noon, (day - 0.5f) * 2f);

        static Color Sky(float day) => Blend(day, new Color(0.07f, 0.08f, 0.2f), new Color(0.95f, 0.55f, 0.4f), new Color(0.62f, 0.8f, 0.95f));

        void Poly(params Vector2[] points)
        {
            poly.Clear();
            foreach (var p in points) poly.Add(p);
        }

        void LateUpdate()
        {
            shapes.Clear();
            float day = Day;
            Color sand = Blend(day, new Color(0.28f, 0.24f, 0.3f), new Color(0.85f, 0.55f, 0.38f), new Color(0.93f, 0.76f, 0.5f));
            Color far = Blend(day, new Color(0.18f, 0.16f, 0.28f), new Color(0.7f, 0.4f, 0.38f), new Color(0.85f, 0.62f, 0.45f));

            // Sun or moon, distant dunes, the ground
            shapes.Disc(new Vector2(14f, 4.5f + 1.5f * day), 0.9f, day > 0.5f ? new Color(1f, 0.95f, 0.7f) : new Color(0.9f, 0.92f, 1f));
            for (float x = -ViewBehind - Margin; x < ViewWidth + Margin; x += 0.4f)
            {
                float wx = x + game.Distance * 0.2f;
                float h = 1f + Mathf.Sin(wx * 0.18f) * 0.8f + Mathf.Sin(wx * 0.47f) * 0.3f;
                shapes.FillRect(new Rect(x, 0f, 0.42f, Mathf.Max(0.1f, h)), far);
            }
            shapes.FillRect(new Rect(-ViewBehind - Margin, -12f, ViewWidth + 2f * Margin, 12f), sand);
            for (int i = 0; i < 50; i++)
            {
                float x = Mathf.Repeat(i * 3.7f - game.Distance, ViewWidth + 2f * Margin) - ViewBehind - Margin;
                shapes.FillRect(new Rect(x, -0.4f - (i % 3) * 0.45f, 0.25f, 0.06f), sand * 0.85f);
            }

            foreach (var o in game.Obstacles)
            {
                float x = o.X - game.Distance;
                if (x > ViewWidth + Margin || x + o.Width < -ViewBehind - Margin) continue;
                if (!o.Flying)
                {
                    Color rock = Color.Lerp(new Color(0.25f, 0.2f, 0.25f), new Color(0.6f, 0.42f, 0.32f), day);
                    int lumps = Mathf.Max(1, Mathf.RoundToInt(o.Width / 0.55f));
                    for (int k = 0; k < lumps; k++)
                    {
                        float w = o.Width / lumps;
                        float h = o.Top * (k % 2 == 0 ? 1f : 0.85f);
                        Poly(new Vector2(x + k * w, 0f), new Vector2(x + (k + 1) * w, 0f), new Vector2(x + (k + 0.8f) * w, h), new Vector2(x + (k + 0.25f) * w, h * 0.95f));
                        shapes.ConvexPolygon(poly, rock * (k % 2 == 0 ? 1f : 0.85f) + new Color(0, 0, 0, 1));
                    }
                }
                else
                {
                    Vector2 c = new Vector2(x + o.Width / 2f, (o.Bottom + o.Top) / 2f);
                    float flap = Mathf.Sin(Time.time * 12f + o.X) * 0.35f;
                    Color body = Color.Lerp(new Color(0.15f, 0.12f, 0.15f), new Color(0.45f, 0.3f, 0.22f), day);
                    Poly(c + new Vector2(-0.1f, 0f), c + new Vector2(0.25f, 0f), c + new Vector2(-0.1f, 0.4f + flap));
                    shapes.ConvexPolygon(poly, body * 0.8f + new Color(0, 0, 0, 1));
                    shapes.Disc(c, 0.22f, body);
                    shapes.Disc(c + new Vector2(-0.35f, 0.05f), 0.13f, body);
                    Poly(c + new Vector2(-0.5f, 0.05f), c + new Vector2(-0.62f, -0.02f), c + new Vector2(-0.45f, -0.05f));
                    shapes.ConvexPolygon(poly, new Color(0.95f, 0.75f, 0.25f));
                    Poly(c + new Vector2(0.2f, 0f), c + new Vector2(0.55f, 0.12f), c + new Vector2(0.55f, -0.12f));
                    shapes.ConvexPolygon(poly, body);
                }
            }

            if (showSensor)
            {
                float reach = game.Speed * DashBot.Horizon;
                shapes.Line(new Vector2(DashGame.RunnerX, game.Y + 0.7f), new Vector2(DashGame.RunnerX + reach, game.Y + 0.7f), new Color(1f, 1f, 1f, 0.5f));
                shapes.Rect(new Rect(DashGame.RunnerX + reach - 0.1f, game.Y + 0.6f, 0.2f, 0.2f), new Color(1f, 1f, 1f, 0.5f));
            }

            foreach (var (at, age) in dust)
                shapes.Disc(at + new Vector2(-age * game.Speed * 0.5f, age * 0.5f), 0.15f + age * 0.6f, sand * new Color(1f, 1f, 1f, 0.7f * (1f - age / 0.5f)));

            // The fox: a body, a head with two ears, a tail; legs move with the run
            Vector2 f = new Vector2(DashGame.RunnerX, game.Y);
            bool duck = game.Ducking && game.Grounded;
            Color fur = game.State == RunState.Over ? new Color(0.5f, 0.4f, 0.35f) : new Color(0.95f, 0.55f, 0.2f);
            float h0 = duck ? 0.35f : 0.6f;
            float stride = game.Grounded && game.State == RunState.Running ? Mathf.Sin(game.Distance * 3f) * 0.2f : 0.15f;
            shapes.ThickLine(f + new Vector2(-0.2f, h0 - 0.1f), f + new Vector2(-0.2f + stride, 0f), 0.09f, fur * 0.7f);
            shapes.ThickLine(f + new Vector2(0.2f, h0 - 0.1f), f + new Vector2(0.2f - stride, 0f), 0.09f, fur * 0.7f);
            Poly(f + new Vector2(-0.45f, h0), f + new Vector2(0.35f, h0 - 0.05f), f + new Vector2(0.4f, h0 + (duck ? 0.25f : 0.35f)), f + new Vector2(-0.4f, h0 + (duck ? 0.25f : 0.38f)));
            shapes.ConvexPolygon(poly, fur);
            Vector2 head = f + (duck ? new Vector2(0.55f, 0.55f) : new Vector2(0.45f, 1.05f));
            shapes.Disc(head, 0.24f, fur);
            Poly(head + new Vector2(0.15f, -0.05f), head + new Vector2(0.45f, -0.1f), head + new Vector2(0.15f, 0.08f));
            shapes.ConvexPolygon(poly, new Color(1f, 0.92f, 0.8f));
            Poly(head + new Vector2(-0.15f, 0.12f), head + new Vector2(-0.02f, 0.15f), head + new Vector2(-0.12f, 0.45f));
            shapes.ConvexPolygon(poly, fur * 0.85f + new Color(0, 0, 0, 1));
            Poly(head + new Vector2(0.02f, 0.15f), head + new Vector2(0.15f, 0.12f), head + new Vector2(0.1f, 0.45f));
            shapes.ConvexPolygon(poly, fur * 0.85f + new Color(0, 0, 0, 1));
            shapes.Disc(head + new Vector2(0.08f, 0.03f), 0.04f, new Color(0.1f, 0.08f, 0.08f));
            Vector2 tail = f + new Vector2(-0.45f, h0 + 0.2f);
            shapes.ThickLine(tail, tail + new Vector2(-0.45f, 0.15f + stride * 0.3f), 0.2f, fur);
            shapes.Disc(tail + new Vector2(-0.5f, 0.17f + stride * 0.3f), 0.1f, new Color(1f, 0.95f, 0.9f));

            if (flash > 0f) shapes.FillRect(new Rect(-ViewBehind - Margin, -4f, ViewWidth + 2f * Margin, 12f), new Color(1f, 1f, 1f, 0.15f * flash));
            shapes.Render();
        }

        void OnGUI()
        {
            var style = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(26 * PanelGUI.Scale), wordWrap = false };
            style.normal.textColor = new Color(0.15f, 0.12f, 0.15f);
            if (Camera.main != null && Camera.main.backgroundColor.grayscale < 0.4f) style.normal.textColor = Color.white;
            float centre = (Screen.width - PanelGUI.ScreenWidth + PanelGUI.LeftInset) / 2f;
            GUI.Label(new Rect(centre - 300f, 10f * PanelGUI.Scale, 600f, 34f * PanelGUI.Scale), $"{game.Score:00000} m   ·   best {best:00000}", style);
            style.fontSize = Mathf.RoundToInt(32 * PanelGUI.Scale);
            if (game.State == RunState.Ready) GUI.Label(new Rect(centre - 300f, Screen.height * 0.3f, 600f, 50f), "Space to run", style);
            if (game.State == RunState.Over) GUI.Label(new Rect(centre - 300f, Screen.height * 0.3f, 600f, 50f), "TUMBLED · Space", style);

            PanelGUI.Begin();
            PanelGUI.Title("Dune Dash", "Jump, duck, and keep running");
            PanelGUI.Header("Run");
            PanelGUI.Value("Distance · best", $"{game.Score:0} m · {best} m");
            PanelGUI.Value("Speed", $"{game.Speed:0.0} m/s of {DashGame.MaxSpeed:0}");
            PanelGUI.Value("Jumps · ducks", $"{game.Jumps} · {game.Ducks}");
            PanelGUI.Header("Jump");
            PanelGUI.Value("Tap · held height", $"{DashGame.TapJumpHeight:0.00} m · {DashGame.FullJumpHeight:0.00} m");
            PanelGUI.Value("Held jump lasts", $"{DashGame.FullJumpTime:0.00} s");
            PanelGUI.Value("Shortest gap now", $"{DashGame.MinGap(game.Speed):0.0} m");
            PanelGUI.Muted("Holding the key halves gravity while rising, so a tap clears a small rock and a hold clears a tall one. " +
                           "Gaps are set by time: a full jump plus a third of a second to react, at the speed you will have.");
            PanelGUI.Header("Autopilot");
            autopilot = PanelGUI.Toggle("Autopilot (P)", autopilot);
            showSensor = PanelGUI.Toggle("Show how far the bot looks", showSensor);
            PanelGUI.Value("Bot is", bot.Choice);
            PanelGUI.Muted("Each step the bot runs a copy one second ahead: if running on crashes, it tries ducking, then a held jump, and waits for the moment one clears.");
            if (PanelGUI.Button("New run (Enter)")) NewGame();
            PanelGUI.End();
        }
    }
}
