// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Prototypes.Shared;

namespace Prototypes.FirstGame
{
    /// <summary> The best score, kept between sessions </summary>
    sealed class PlayerPrefsScoreStore : IScoreStore
    {
        const string Key = "Prototypes.FirstGame.Best";
        public int Best
        {
            get => PlayerPrefs.GetInt(Key, 0);
            set
            {
                PlayerPrefs.SetInt(Key, value);
                PlayerPrefs.Save();
            }
        }
    }

    /// <summary> A complete little game: title, play, rising difficulty, score, best score, game over, again </summary>
    [DemoScene("FG_FirstGame")]
    public class FirstGameDemo : MonoBehaviour
    {
        const float Dt = 1f / 120f;

        DodgeGame game;
        ShapeBatch shapes;
        Camera2D camera2D;
        Camera cam;
        float accumulator, shake, flash;
        bool botPlays;
        readonly ChartSeries difficultySeries = new ChartSeries(new Color32(240, 150, 90, 255), 300);

        // Effects
        struct Particle { public Vector2 Position, Velocity; public float Life; public Color Color; }
        readonly List<Particle> particles = new List<Particle>();
        readonly List<(Vector2 at, float life)> popups = new List<(Vector2, float)>();
        readonly System.Random fx = new System.Random(9);

        // Bot benchmark
        string benchmark = "—";

        void Awake()
        {
            shapes = new ShapeBatch();
            cam = Camera.main;
            if (cam != null)
            {
                if (!cam.TryGetComponent(out camera2D)) camera2D = cam.gameObject.AddComponent<Camera2D>();
                camera2D.View = new Rect(-DodgeGame.HalfWidth - 0.6f, -1.2f, DodgeGame.HalfWidth * 2f + 1.2f, DodgeGame.Top + 2.2f);
                cam.backgroundColor = new Color32(16, 18, 26, 255);
            }
            game = new DodgeGame(new PlayerPrefsScoreStore(), Environment.TickCount);
            game.Landed += p => Burst(p, new Color(0.6f, 0.65f, 0.8f), 6, 3f);
            game.NearMiss += p =>
            {
                popups.Add((p + Vector2.up * 1.2f, 1f));
                flash = 0.25f;
            };
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-fgBot") >= 0)
            {
                botPlays = true;
                game.Start(12);
            }
        }

        void OnDestroy() => shapes?.Dispose();

        void Burst(Vector2 at, Color color, int count, float speed)
        {
            for (int i = 0; i < count; i++)
            {
                float a = (float)fx.NextDouble() * Mathf.PI, s = speed * (0.4f + (float)fx.NextDouble());
                particles.Add(new Particle { Position = at, Velocity = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * s, Life = 0.6f, Color = color });
            }
        }

        void Update()
        {
            bool start = LabInput.KeyDown(Key.Space) || LabInput.KeyDown(Key.Enter) || (LabInput.LeftDown && !LabInput.MouseOverPanel);
            if (game.State != GameState.Playing && start)
            {
                game.Start(Environment.TickCount);
                difficultySeries.Clear();
            }

            float steer = 0f;
            if (LabInput.KeyHeld(Key.A) || LabInput.KeyHeld(Key.LeftArrow)) steer -= 1f;
            if (LabInput.KeyHeld(Key.D) || LabInput.KeyHeld(Key.RightArrow)) steer += 1f;
            if (steer != 0f) botPlays = false;

            var before = game.State;
            accumulator = Mathf.Min(accumulator + Time.deltaTime, 0.1f);
            while (accumulator >= Dt)
            {
                accumulator -= Dt;
                game.Step(botPlays ? DodgeBot.Steer(game) : steer, Dt);
            }
            if (before == GameState.Playing && game.State == GameState.GameOver)
            {
                shake = 0.4f;
                Burst(new Vector2(game.PlayerX, DodgeGame.PlayerHeight / 2f), new Color(1f, 0.45f, 0.35f), 40, 7f);
                // The bot starts over by itself after a pause
                if (botPlays) Invoke(nameof(BotRestart), 1.5f);
            }
            if (game.State == GameState.Playing && Time.frameCount % 6 == 0) difficultySeries.Add(game.Time, game.Difficulty * 100f);

            for (int i = particles.Count - 1; i >= 0; i--)
            {
                var p = particles[i];
                p.Velocity += Vector2.down * 14f * Time.deltaTime;
                p.Position += p.Velocity * Time.deltaTime;
                if (p.Position.y < 0.07f && p.Velocity.y < 0f)
                {
                    p.Position.y = 0.07f;
                    p.Velocity = new Vector2(p.Velocity.x * 0.6f, -p.Velocity.y * 0.4f);
                }
                p.Life -= Time.deltaTime;
                if (p.Life <= 0f) particles.RemoveAt(i);
                else particles[i] = p;
            }
            for (int i = popups.Count - 1; i >= 0; i--)
            {
                var (at, life) = popups[i];
                life -= Time.deltaTime;
                if (life <= 0f) popups.RemoveAt(i);
                else popups[i] = (at + Vector2.up * Time.deltaTime, life);
            }
            shake = Mathf.Max(0f, shake - Time.deltaTime);
            flash = Mathf.Max(0f, flash - Time.deltaTime);
        }

        void BotRestart()
        {
            if (!botPlays || game.State == GameState.Playing) return;
            game.Start(Environment.TickCount);
            difficultySeries.Clear();
        }

        void LateUpdate()
        {
            shapes.Clear();
            Vector2 jolt = shake > 0f ? new Vector2((float)fx.NextDouble() - 0.5f, (float)fx.NextDouble() - 0.5f) * shake : Vector2.zero;

            // Arena: walls, floor, a faint lane grid
            float w = DodgeGame.HalfWidth;
            for (int x = -8; x <= 8; x += 2) shapes.Line(new Vector2(x, 0f) + jolt, new Vector2(x, DodgeGame.Top) + jolt, new Color(0.15f, 0.17f, 0.23f));
            shapes.FillRect(new Rect(new Vector2(-w, -0.3f) + jolt, new Vector2(2f * w, 0.3f)), new Color(0.3f, 0.34f, 0.45f));
            shapes.Line(new Vector2(-w, 0f) + jolt, new Vector2(-w, DodgeGame.Top) + jolt, new Color(1f, 1f, 1f, 0.2f));
            shapes.Line(new Vector2(w, 0f) + jolt, new Vector2(w, DodgeGame.Top) + jolt, new Color(1f, 1f, 1f, 0.2f));

            foreach (var b in game.Blocks)
            {
                // Faster blocks are hotter
                float heat = Mathf.InverseLerp(DodgeGame.StartFallSpeed, DodgeGame.MaxFallSpeed, b.Speed);
                var color = Color.Lerp(new Color(0.35f, 0.65f, 0.95f), new Color(1f, 0.4f, 0.35f), heat);
                var rect = new Rect(b.Position - b.Size / 2f + jolt, b.Size);
                shapes.FillRect(rect, color);
                // Where it will land
                shapes.Line(new Vector2(rect.xMin, 0.02f) + new Vector2(jolt.x, 0f), new Vector2(rect.xMax, 0.02f) + new Vector2(jolt.x, 0f), new Color(color.r, color.g, color.b, 0.35f));
            }

            if (game.State != GameState.GameOver)
            {
                var player = game.PlayerRect;
                player.position += jolt;
                shapes.FillRect(player, flash > 0f ? Color.white : new Color(0.45f, 0.95f, 0.65f));
                // A little motion streak
                shapes.FillRect(new Rect(player.x - game.PlayerVelocity * 0.03f, player.y + 0.15f, player.width, 0.3f), new Color(0.45f, 0.95f, 0.65f, 0.25f));
            }
            foreach (var p in particles) shapes.FillRect(new Rect(p.Position - Vector2.one * 0.07f, Vector2.one * 0.14f), new Color(p.Color.r, p.Color.g, p.Color.b, p.Life / 0.6f));
            shapes.Render();
        }

        // ------------------------------------------------------------------ UI

        GUIStyle big, medium;

        void Centered(string text, GUIStyle style, float y)
        {
            var size = style.CalcSize(new GUIContent(text));
            float centre = (Screen.width - PanelGUI.ScreenWidth + PanelGUI.LeftInset) / 2f;
            GUI.Label(new Rect(centre - size.x / 2f, y, size.x, size.y), text, style);
        }

        void OnGUI()
        {
            big ??= new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = false };
            medium ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = false };
            big.fontSize = Mathf.RoundToInt(44 * PanelGUI.Scale);
            medium.fontSize = Mathf.RoundToInt(20 * PanelGUI.Scale);
            big.normal.textColor = medium.normal.textColor = Color.white;

            // In-game score, near misses floating up
            if (game.State == GameState.Playing) Centered($"{game.Score}", big, 20f * PanelGUI.Scale);
            foreach (var (at, life) in popups)
            {
                if (cam == null) break;
                Vector3 s = cam.WorldToScreenPoint(at);
                medium.normal.textColor = new Color(1f, 0.9f, 0.4f, life);
                GUI.Label(new Rect(s.x - 60f, Screen.height - s.y - 15f, 120f, 30f), "close! +15", medium);
                medium.normal.textColor = Color.white;
            }
            if (game.State == GameState.Title)
            {
                Centered("DODGE", big, Screen.height * 0.3f);
                Centered("A / D or arrows to move · Space to start", medium, Screen.height * 0.3f + 70f * PanelGUI.Scale);
                Centered($"Best {game.Best}", medium, Screen.height * 0.3f + 105f * PanelGUI.Scale);
            }
            else if (game.State == GameState.GameOver)
            {
                Centered(game.NewBest ? "NEW BEST!" : "GAME OVER", big, Screen.height * 0.3f);
                Centered($"Score {game.Score}   ·   Best {game.Best}", medium, Screen.height * 0.3f + 70f * PanelGUI.Scale);
                Centered($"{game.Time:0.0} s · {game.Dodged} dodged · {game.NearMisses} near misses", medium, Screen.height * 0.3f + 100f * PanelGUI.Scale);
                if (!botPlays) Centered("Space to play again", medium, Screen.height * 0.3f + 135f * PanelGUI.Scale);
            }

            PanelGUI.Begin();
            PanelGUI.Title("Dodge", "A whole game loop, small");
            PanelGUI.Header("Run");
            PanelGUI.Value("State", game.State.ToString());
            PanelGUI.Value("Score · best", $"{game.Score} · {game.Best}");
            PanelGUI.Value("Time", $"{game.Time:0.0} s");
            PanelGUI.Value("Dodged · near misses", $"{game.Dodged} · {game.NearMisses}");

            PanelGUI.Header("Difficulty");
            PanelGUI.Value("Ramp", $"{game.Difficulty * 100f:0}%");
            PanelGUI.Value("A block every", $"{game.SpawnInterval:0.00} s");
            PanelGUI.Value("Fall speed", $"{game.FallSpeed:0.0} m/s");
            LineChart.Draw(PanelGUI.Reserve(60), new[] { difficultySeries }, 0f, 100f, "0", caption: "difficulty %, this run");

            PanelGUI.Header("Bot");
            botPlays = PanelGUI.Toggle("Let the bot play", botPlays);
            if (botPlays && game.State != GameState.Playing && !IsInvoking(nameof(BotRestart))) Invoke(nameof(BotRestart), 0.5f);
            if (PanelGUI.Button("Measure: 20 bot games")) benchmark = Benchmark();
            PanelGUI.Muted(benchmark);
            if (PanelGUI.Button("Forget the best score")) PlayerPrefs.DeleteKey("Prototypes.FirstGame.Best");
            PanelGUI.End();
        }

        /// <summary> Twenty seeded games played by the bot, off screen, against standing still </summary>
        static string Benchmark()
        {
            var times = new List<float>();
            float idle = 0f;
            for (int seed = 1; seed <= 20; seed++)
            {
                var bot = new DodgeGame(new MemoryScoreStore(), seed);
                bot.Start();
                while (bot.State == GameState.Playing && bot.Time < 600f) bot.Step(DodgeBot.Steer(bot), Dt);
                times.Add(bot.Time);
                var still = new DodgeGame(new MemoryScoreStore(), seed);
                still.Start();
                while (still.State == GameState.Playing && still.Time < 600f) still.Step(0f, Dt);
                idle += still.Time / 20f;
            }
            times.Sort();
            return $"Bot survives {times[10]:0.0} s (median; {times[0]:0.0} – {times[19]:0.0}); standing still, {idle:0.0} s";
        }
    }
}
