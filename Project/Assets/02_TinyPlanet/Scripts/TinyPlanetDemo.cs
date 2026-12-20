// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Prototypes.Shared;

namespace Prototypes.TinyPlanet
{
    /// <summary> Walk around a planet a few seconds across, take crystals, and keep out from under the comets </summary>
    [DemoScene("TP_TinyPlanet")]
    public class TinyPlanetDemo : MonoBehaviour
    {
        const float Dt = 1f / 120f;
        const string BestKey = "Prototypes.TinyPlanet.Best";

        PlanetGame game;
        int seed = Environment.TickCount;
        float accumulator;
        bool autopilot;
        bool jumpQueued;
        int best;

        Transform world, player, nose;
        readonly Dictionary<Comet, (Transform rock, Transform mark)> cometViews = new Dictionary<Comet, (Transform, Transform)>();
        readonly List<Transform> crystalViews = new List<Transform>();
        readonly List<(Transform shell, float age)> blasts = new List<(Transform, float)>();
        readonly List<(Vector3 at, float age)> pickups = new List<(Vector3, float)>();
        Camera cam;
        Vector3 cameraUp = Vector3.up;
        ShapeBatch shapes;
        readonly List<Vector3> trail = new List<Vector3>();

        static readonly Color Ground = new Color(0.45f, 0.68f, 0.42f);
        static readonly Color Crystal = new Color(0.4f, 0.85f, 1f);
        static readonly Color Rock = new Color(0.95f, 0.5f, 0.25f);
        static readonly Color Warning = new Color(0.95f, 0.25f, 0.2f);

        void Awake()
        {
            cam = Camera.main;
            if (cam != null)
            {
                cam.backgroundColor = new Color32(12, 14, 24, 255);
                cam.nearClipPlane = 0.05f;
                cam.fieldOfView = 55f;
                // The demo drives the camera itself
                if (cam.TryGetComponent(out OrbitCamera orbit)) orbit.enabled = false;
                if (cam.TryGetComponent(out Camera2D flat)) flat.enabled = false;
                cam.orthographic = false;
            }
            shapes = new ShapeBatch();
            best = PlayerPrefs.GetInt(BestKey, 0);
            autopilot = Array.IndexOf(Environment.GetCommandLineArgs(), "-tpBot") >= 0;
            if (autopilot) seed = 7;
            BuildWorld();
            NewGame();
        }

        void OnDestroy() => shapes?.Dispose();

        void BuildWorld()
        {
            world = new GameObject("Planet").transform;
            var planet = LevelKit.Visual(world, PrimitiveType.Sphere, Ground).transform;
            planet.localScale = Vector3.one * PlanetGame.Radius * 2f;

            // Scenery: rocks and little trees scattered over the surface, never on the starting spot
            var random = new System.Random(2);
            for (int i = 0; i < 70; i++)
            {
                Vector3 n = new Vector3((float)random.NextDouble() - 0.5f, (float)random.NextDouble() - 0.5f, (float)random.NextDouble() - 0.5f).normalized;
                if (Vector3.Angle(n, Vector3.up) < 12f) continue;
                bool tree = i % 3 != 0;
                var piece = LevelKit.Visual(world, tree ? PrimitiveType.Cylinder : PrimitiveType.Cube,
                    tree ? new Color(0.25f, 0.5f, 0.3f) : new Color(0.55f, 0.55f, 0.6f)).transform;
                piece.position = n * PlanetGame.Radius;
                piece.rotation = Quaternion.FromToRotation(Vector3.up, n) * Quaternion.Euler(0f, (float)random.NextDouble() * 360f, 0f);
                piece.localScale = tree ? new Vector3(0.16f, 0.4f, 0.16f) : Vector3.one * (0.25f + (float)random.NextDouble() * 0.3f);
                if (tree)
                {
                    var crown = LevelKit.Visual(piece, PrimitiveType.Sphere, new Color(0.3f, 0.62f, 0.35f)).transform;
                    crown.localPosition = new Vector3(0f, 1.1f, 0f);
                    crown.localScale = new Vector3(3f, 1.6f, 3f);
                }
            }

            player = new GameObject("Player").transform;
            var body = LevelKit.Visual(player, PrimitiveType.Capsule, new Color(1f, 0.8f, 0.35f)).transform;
            body.localScale = new Vector3(0.45f, 0.35f, 0.45f);
            body.localPosition = new Vector3(0f, 0.35f, 0f);
            nose = LevelKit.Visual(player, PrimitiveType.Cube, new Color(0.2f, 0.2f, 0.25f)).transform;
            nose.localScale = new Vector3(0.18f, 0.1f, 0.2f);
            nose.localPosition = new Vector3(0f, 0.5f, 0.22f);
        }

        void NewGame()
        {
            foreach (var view in cometViews.Values)
            {
                Destroy(view.rock.gameObject);
                Destroy(view.mark.gameObject);
            }
            cometViews.Clear();
            game = new PlanetGame(seed++);
            game.Impact += OnImpact;
            game.Collected += at => pickups.Add((at, 0f));
            while (crystalViews.Count < game.Crystals.Count)
            {
                var c = LevelKit.Visual(world, PrimitiveType.Cube, Crystal).transform;
                c.localScale = Vector3.one * 0.32f;
                crystalViews.Add(c);
            }
        }

        void OnImpact(Vector3 at, bool hit)
        {
            var shell = LevelKit.Visual(world, PrimitiveType.Sphere, hit ? Warning : Rock).transform;
            shell.position = at;
            blasts.Add((shell, 0f));
        }

        void Update()
        {
            if (LabInput.KeyDown(Key.P)) autopilot = !autopilot;
            if (LabInput.KeyDown(Key.Space)) jumpQueued = true;
            if (game.State == PlanetState.Over && (jumpQueued || autopilot && game.Time > 0f && Time.frameCount % 240 == 0))
            {
                jumpQueued = false;
                NewGame();
            }

            float forward = 0f, turn = 0f;
            if (LabInput.KeyHeld(Key.W) || LabInput.KeyHeld(Key.UpArrow)) forward += 1f;
            if (LabInput.KeyHeld(Key.S) || LabInput.KeyHeld(Key.DownArrow)) forward -= 1f;
            if (LabInput.KeyHeld(Key.D) || LabInput.KeyHeld(Key.RightArrow)) turn += 1f;
            if (LabInput.KeyHeld(Key.A) || LabInput.KeyHeld(Key.LeftArrow)) turn -= 1f;

            accumulator = Mathf.Min(accumulator + Time.deltaTime, 0.1f);
            while (accumulator >= Dt)
            {
                accumulator -= Dt;
                bool jump = jumpQueued;
                float f = forward, t = turn;
                if (autopilot)
                {
                    var steer = PlanetBot.Steer(game);
                    f = steer.forward;
                    t = steer.turn;
                    jump = steer.jump;
                }
                game.Step(f, 0f, t, jump, Dt);
                jumpQueued = false;
            }
            if (game.State == PlanetState.Over && game.Score > best)
            {
                best = game.Score;
                PlayerPrefs.SetInt(BestKey, best);
            }
            UpdateViews();
        }

        void UpdateViews()
        {
            var p = game.Player;
            player.position = p.Position;
            player.rotation = Quaternion.LookRotation(p.Heading, p.Up);
            // Blink while invulnerable
            player.gameObject.SetActive(game.State == PlanetState.Playing && (game.Invulnerable <= 0f || Time.time % 0.2f < 0.12f));

            for (int i = 0; i < crystalViews.Count; i++)
            {
                Vector3 n = game.Crystals[i].normalized;
                crystalViews[i].position = game.Crystals[i] + n * (0.35f + 0.08f * Mathf.Sin(Time.time * 3f + i));
                crystalViews[i].rotation = Quaternion.FromToRotation(Vector3.up, n) * Quaternion.Euler(45f, Time.time * 90f + i * 40f, 45f);
            }

            // Comets: a glowing rock and a red mark on the spot it will hit, which grows as it comes
            var live = new HashSet<Comet>(game.Comets);
            var gone = new List<Comet>();
            foreach (var c in cometViews.Keys)
                if (!live.Contains(c)) gone.Add(c);
            foreach (var c in gone)
            {
                Destroy(cometViews[c].rock.gameObject);
                Destroy(cometViews[c].mark.gameObject);
                cometViews.Remove(c);
            }
            foreach (var c in game.Comets)
            {
                if (!cometViews.TryGetValue(c, out var view))
                {
                    var rock = LevelKit.Visual(world, PrimitiveType.Sphere, Rock).transform;
                    rock.localScale = Vector3.one * 0.6f;
                    var mark = LevelKit.Visual(world, PrimitiveType.Cylinder, Warning).transform;
                    mark.rotation = Quaternion.FromToRotation(Vector3.up, c.Target.normalized);
                    cometViews[c] = view = (rock, mark);
                }
                view.rock.position = c.Position;
                float closeness = Mathf.Clamp01(1f - c.WarningTime / 2.5f);
                float size = PlanetGame.BlastRadius * 2f * Mathf.Lerp(0.3f, 1f, closeness);
                view.mark.position = c.Target + c.Target.normalized * 0.02f;
                view.mark.localScale = new Vector3(size, 0.01f, size);
            }

            for (int i = blasts.Count - 1; i >= 0; i--)
            {
                var (shell, age) = blasts[i];
                age += Time.deltaTime;
                if (age > 0.4f)
                {
                    Destroy(shell.gameObject);
                    blasts.RemoveAt(i);
                    continue;
                }
                shell.localScale = Vector3.one * PlanetGame.BlastRadius * 2f * (age / 0.4f);
                blasts[i] = (shell, age);
            }
            for (int i = pickups.Count - 1; i >= 0; i--)
            {
                var (at, age) = pickups[i];
                age += Time.deltaTime;
                if (age > 0.6f) pickups.RemoveAt(i);
                else pickups[i] = (at, age);
            }
        }

        void LateUpdate()
        {
            if (cam == null) return;
            var p = game.Player;
            // Behind and above the player, the camera's up turning smoothly with the player's
            float k = 1f - Mathf.Exp(-Time.deltaTime * 4f);
            cameraUp = Vector3.Slerp(cameraUp, p.Up, k).normalized;
            Vector3 wanted = p.Position + p.Up * 4.2f - p.Heading * 4.8f;
            cam.transform.position = Vector3.Lerp(cam.transform.position, wanted, k);
            cam.transform.rotation = Quaternion.LookRotation(p.Position + p.Up * 0.4f + p.Heading * 2f - cam.transform.position, cameraUp);

            shapes.Clear();
            foreach (var c in game.Comets)
            {
                trail.Clear();
                for (int i = 0; i < 8; i++) trail.Add(c.Position - c.Velocity.normalized * (i * 0.35f));
                shapes.Trail(trail, new Color(1f, 0.75f, 0.4f, 0.9f));
            }
            foreach (var (at, age) in pickups)
            {
                Vector3 n = at.normalized;
                for (int i = 0; i < 6; i++)
                {
                    Vector3 side = Quaternion.AngleAxis(i * 60f, n) * Vector3.ProjectOnPlane(Vector3.right + Vector3.forward * 0.3f, n).normalized;
                    shapes.Line(at + n * 0.3f, at + n * (0.3f + age * 2f) + side * age * 1.5f, new Color(0.5f, 0.9f, 1f, 1f - age / 0.6f));
                }
            }
            shapes.Render();
        }

        // ------------------------------------------------------------------ UI

        GUIStyle big;

        void OnGUI()
        {
            big ??= new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = false };
            big.fontSize = Mathf.RoundToInt(40 * PanelGUI.Scale);
            big.normal.textColor = Color.white;
            float centre = (Screen.width - PanelGUI.ScreenWidth + PanelGUI.LeftInset) / 2f;
            GUI.Label(new Rect(centre - 200f, 16f * PanelGUI.Scale, 400f, 60f * PanelGUI.Scale), $"{game.Score} crystals   ·   {game.Lives} lives", big);
            if (game.State == PlanetState.Over)
            {
                GUI.Label(new Rect(centre - 300f, Screen.height * 0.35f, 600f, 60f * PanelGUI.Scale), game.Score >= best && game.Score > 0 ? "NEW BEST!" : "GAME OVER", big);
                var small = new GUIStyle(big) { fontSize = Mathf.RoundToInt(20 * PanelGUI.Scale), fontStyle = FontStyle.Normal };
                GUI.Label(new Rect(centre - 300f, Screen.height * 0.35f + 60f * PanelGUI.Scale, 600f, 40f), "Space to play again", small);
            }

            PanelGUI.Begin();
            PanelGUI.Title("Tiny Planet", "Gravity that points at the centre");
            PanelGUI.Header("Run");
            PanelGUI.Value("Crystals · best", $"{game.Score} · {best}");
            PanelGUI.Value("Lives", $"{game.Lives}");
            PanelGUI.Value("Time", $"{game.Time:0.0} s");
            PanelGUI.Value("A comet every", $"{game.CometInterval:0.00} s");
            PanelGUI.Header("Player");
            var p = game.Player;
            PanelGUI.Value("Altitude", $"{p.Altitude:0.00} m");
            PanelGUI.Value("Gravity here", $"{p.GravityAt(p.Position.magnitude):0.0} m/s²");
            PanelGUI.Value("Once round the planet", $"{2f * Mathf.PI * PlanetGame.Radius:0.0} m · {2f * Mathf.PI * PlanetGame.Radius / p.WalkSpeed:0.0} s");
            float escape = Mathf.Sqrt(2f * p.Gravity * PlanetGame.Radius);
            p.JumpSpeed = PanelGUI.Slider("Jump speed", p.JumpSpeed, 3f, 14f, "0.0 m/s");
            PanelGUI.Muted($"Escape speed is √(2 g R) = {escape:0.0} m/s: any faster and a jump never comes down, so the slider stops at 14.");
            PanelGUI.Header("Play");
            autopilot = PanelGUI.Toggle("Autopilot (P)", autopilot);
            if (PanelGUI.Button("New game")) NewGame();
            PanelGUI.End();
        }
    }
}
