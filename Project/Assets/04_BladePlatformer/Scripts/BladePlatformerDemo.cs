// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Prototypes.Shared;

namespace Prototypes.BladePlatformer
{
    /// <summary> A short 2.5D course: run, jump, dash and cut through three kinds of enemy to the flag </summary>
    [DemoScene("BP_BladePlatformer")]
    public class BladePlatformerDemo : MonoBehaviour
    {
        const float Dt = 1f / 120f;
        const string BestKey = "Prototypes.BladePlatformer.BestTime";

        Level level;
        float accumulator;
        bool autopilot, jumpPressed, dashPressed, attackPressed;
        float best;
        float shake, hitStop;

        Transform root, player, sword;
        readonly Dictionary<Enemy, Transform> enemyViews = new Dictionary<Enemy, Transform>();
        readonly List<(Vector3 at, float age, Color color)> sparks = new List<(Vector3, float, Color)>();
        Camera cam;
        ShapeBatch shapes;
        Material flashMaterial;

        static readonly Color Stone = new Color(0.42f, 0.45f, 0.55f);
        static readonly Color PlayerColor = new Color(0.35f, 0.8f, 1f);

        void Awake()
        {
            cam = Camera.main;
            if (cam != null)
            {
                if (cam.TryGetComponent(out OrbitCamera orbit)) orbit.enabled = false;
                if (cam.TryGetComponent(out Camera2D flat)) flat.enabled = false;
                cam.orthographic = false;
                cam.fieldOfView = 40f;
                cam.backgroundColor = new Color32(20, 22, 34, 255);
            }
            shapes = new ShapeBatch();
            flashMaterial = LevelKit.Material(Color.white);
            best = PlayerPrefs.GetFloat(BestKey, 0f);
            autopilot = Array.IndexOf(Environment.GetCommandLineArgs(), "-bpBot") >= 0;
            Restart();
        }

        void OnDestroy() => shapes?.Dispose();

        void Restart()
        {
            if (root != null) Destroy(root.gameObject);
            enemyViews.Clear();
            level = new Level(Level.BuildCourse());
            level.EnemyHit += at =>
            {
                hitStop = 0.05f;
                shake = 0.15f;
                Spark(at, Color.white, 8);
            };
            level.EnemyKilled += at => Spark(at, new Color(1f, 0.6f, 0.3f), 20);
            level.PlayerHurt += at =>
            {
                shake = 0.3f;
                Spark(at + Vector2.up * 0.7f, new Color(1f, 0.3f, 0.3f), 12);
            };
            BuildViews();
        }

        void Spark(Vector2 at, Color color, int count)
        {
            for (int i = 0; i < count; i++) sparks.Add((new Vector3(at.x, at.y, UnityEngine.Random.Range(-0.5f, 0.5f)), -i * 0.004f, color));
        }

        void BuildViews()
        {
            root = new GameObject("Course").transform;
            var map = level.Map;
            // Solid tiles merged into horizontal runs, two metres deep
            for (int y = 0; y < map.Height; y++)
            {
                int x = 0;
                while (x < map.Width)
                {
                    if (!map.Solid(x, y))
                    {
                        if (map.Spike(x, y))
                        {
                            var spike = LevelKit.Visual(root, PrimitiveType.Cube, new Color(0.95f, 0.35f, 0.3f)).transform;
                            spike.position = new Vector3(x + 0.5f, y + 0.25f, 0f);
                            spike.rotation = Quaternion.Euler(0f, 0f, 45f);
                            spike.localScale = new Vector3(0.5f, 0.5f, 1.8f);
                        }
                        x++;
                        continue;
                    }
                    int start = x;
                    while (x < map.Width && map.Solid(x, y)) x++;
                    bool top = !map.Solid(start, y + 1);
                    var block = LevelKit.Visual(root, PrimitiveType.Cube, top ? new Color(0.5f, 0.7f, 0.45f) : Stone).transform;
                    block.position = new Vector3((start + x) / 2f, y + 0.5f, 0f);
                    block.localScale = new Vector3(x - start, 1f, 2f);
                }
            }
            // Far scenery for depth: slow-moving towers behind the course
            var random = new System.Random(4);
            for (int i = 0; i < 24; i++)
            {
                var tower = LevelKit.Visual(root, PrimitiveType.Cube, new Color(0.2f, 0.22f, 0.32f)).transform;
                float h = 3f + (float)random.NextDouble() * 9f;
                tower.position = new Vector3(i * 4f + (float)random.NextDouble() * 2f, h / 2f - 2f, 8f + (float)random.NextDouble() * 6f);
                tower.localScale = new Vector3(2f + (float)random.NextDouble() * 2f, h, 2f);
            }
            var pole = LevelKit.Visual(root, PrimitiveType.Cylinder, Color.white).transform;
            pole.position = new Vector3(map.Goal.x, map.Goal.y + 1.5f, 0f);
            pole.localScale = new Vector3(0.12f, 1.5f, 0.12f);
            var flag = LevelKit.Visual(root, PrimitiveType.Cube, new Color(1f, 0.8f, 0.3f)).transform;
            flag.position = new Vector3(map.Goal.x + 0.45f, map.Goal.y + 2.6f, 0f);
            flag.localScale = new Vector3(0.8f, 0.5f, 0.05f);

            player = new GameObject("Player").transform;
            player.SetParent(root);
            var body = LevelKit.Visual(player, PrimitiveType.Cube, PlayerColor).transform;
            body.localScale = new Vector3(level.Player.Size.x, level.Player.Size.y, 0.7f);
            body.localPosition = new Vector3(0f, level.Player.Size.y / 2f, 0f);
            var eye = LevelKit.Visual(player, PrimitiveType.Cube, new Color(0.1f, 0.1f, 0.15f)).transform;
            eye.localScale = new Vector3(0.15f, 0.15f, 0.72f);
            eye.localPosition = new Vector3(0.2f, 1.1f, 0f);
            sword = LevelKit.Visual(player, PrimitiveType.Cube, new Color(0.9f, 0.95f, 1f)).transform;
            sword.localScale = new Vector3(1.3f, 0.12f, 0.12f);
        }

        void Update()
        {
            if (LabInput.KeyDown(Key.P)) autopilot = !autopilot;
            if (LabInput.KeyDown(Key.R) || level.State != RunState.Playing && (LabInput.KeyDown(Key.Space) || autopilot && level.Time > 0f && Time.frameCount % 240 == 0))
            {
                Restart();
                return;
            }
            jumpPressed |= LabInput.KeyDown(Key.Space) || LabInput.KeyDown(Key.W) || LabInput.KeyDown(Key.UpArrow);
            dashPressed |= LabInput.KeyDown(Key.LeftShift) || LabInput.KeyDown(Key.K);
            attackPressed |= LabInput.KeyDown(Key.J) || LabInput.LeftDown && !LabInput.MouseOverPanel;
            float move = (LabInput.KeyHeld(Key.D) || LabInput.KeyHeld(Key.RightArrow) ? 1f : 0f) - (LabInput.KeyHeld(Key.A) || LabInput.KeyHeld(Key.LeftArrow) ? 1f : 0f);
            bool held = LabInput.KeyHeld(Key.Space) || LabInput.KeyHeld(Key.W) || LabInput.KeyHeld(Key.UpArrow);

            // A few frames of hit-stop make a hit feel solid
            if (hitStop > 0f)
            {
                hitStop -= Time.deltaTime;
                UpdateViews();
                return;
            }
            accumulator = Mathf.Min(accumulator + Time.deltaTime, 0.1f);
            while (accumulator >= Dt)
            {
                accumulator -= Dt;
                var input = autopilot ? CourseBot.Steer(level) : new PlayerInput { Move = move, Jump = jumpPressed, JumpHeld = held, Dash = dashPressed, Attack = attackPressed };
                jumpPressed = dashPressed = attackPressed = false;
                level.Step(input, Dt);
            }
            if (level.State == RunState.Won && (best <= 0f || level.Time < best))
            {
                best = level.Time;
                PlayerPrefs.SetFloat(BestKey, best);
            }
            UpdateViews();
        }

        void UpdateViews()
        {
            var p = level.Player;
            player.position = new Vector3(p.Position.x, p.Position.y, 0f);
            player.localScale = new Vector3(p.Facing, 1f, 1f);
            bool visible = p.Invulnerable <= 0f || Time.time % 0.16f < 0.1f;
            player.gameObject.SetActive(visible && level.State != RunState.Dead);

            // The sword sweeps from overhead to forward over the swing
            if (p.Attack == AttackPhase.None)
            {
                sword.localPosition = new Vector3(-0.25f, 0.9f, -0.4f);
                sword.localRotation = Quaternion.Euler(0f, 0f, 70f);
            }
            else
            {
                float total = Player.AttackStartup + Player.AttackActive;
                float s = Mathf.Clamp01(p.AttackTime / total);
                float angle = Mathf.Lerp(100f, -30f, s);
                sword.localRotation = Quaternion.Euler(0f, 0f, angle);
                sword.localPosition = new Vector3(0.2f, 0.85f, -0.4f) + sword.localRotation * new Vector3(0.65f, 0f, 0f);
            }

            var alive = new HashSet<Enemy>(level.Enemies);
            var gone = new List<Enemy>();
            foreach (var e in enemyViews.Keys)
                if (!alive.Contains(e)) gone.Add(e);
            foreach (var e in gone)
            {
                Destroy(enemyViews[e].gameObject);
                enemyViews.Remove(e);
            }
            foreach (var e in level.Enemies)
            {
                if (!enemyViews.TryGetValue(e, out var view))
                {
                    var color = e.Kind == EnemyKind.Walker ? new Color(0.95f, 0.55f, 0.3f) : e.Kind == EnemyKind.Charger ? new Color(0.85f, 0.3f, 0.45f) : new Color(0.65f, 0.45f, 0.95f);
                    view = LevelKit.Visual(root, PrimitiveType.Cube, color).transform;
                    view.localScale = new Vector3(e.Size.x, e.Size.y, 0.9f);
                    enemyViews[e] = view;
                }
                // A charger winding up shakes; anything just hit flashes white
                float jitter = e.WindingUp ? Mathf.Sin(Time.time * 80f) * 0.06f : 0f;
                view.position = new Vector3(e.Position.x + jitter, e.Position.y + e.Size.y / 2f, 0f);
                var renderer = view.GetComponent<MeshRenderer>();
                if (e.Flash > 0f) renderer.sharedMaterial = flashMaterial;
                else if (renderer.sharedMaterial == flashMaterial)
                    renderer.sharedMaterial = LevelKit.Material(e.Kind == EnemyKind.Walker ? new Color(0.95f, 0.55f, 0.3f) : e.Kind == EnemyKind.Charger ? new Color(0.85f, 0.3f, 0.45f) : new Color(0.65f, 0.45f, 0.95f));
            }
        }

        void LateUpdate()
        {
            if (cam == null) return;
            var p = level.Player;
            Vector3 wanted = new Vector3(p.Position.x + p.Facing * 2f, Mathf.Max(4.5f, p.Position.y + 2.5f), -21f);
            float k = 1f - Mathf.Exp(-Time.deltaTime * 5f);
            Vector3 position = Vector3.Lerp(cam.transform.position, wanted, k);
            shake = Mathf.Max(0f, shake - Time.deltaTime);
            cam.transform.position = position;
            cam.transform.rotation = Quaternion.Euler(6f, 0f, 0f);
            if (shake > 0f) cam.transform.position += (Vector3)UnityEngine.Random.insideUnitCircle * shake * 0.4f;

            shapes.Clear();
            for (int i = sparks.Count - 1; i >= 0; i--)
            {
                var (at, age, color) = sparks[i];
                age += Time.deltaTime;
                if (age > 0.35f)
                {
                    sparks.RemoveAt(i);
                    continue;
                }
                sparks[i] = (at, age, color);
                if (age < 0f) continue;
                float angle = i * 2.39996f;
                Vector3 dir = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                shapes.Line(at + dir * age * 4f, at + dir * (age * 4f + 0.3f), new Color(color.r, color.g, color.b, 1f - age / 0.35f));
            }
            shapes.Render();
        }

        void OnGUI()
        {
            var style = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(28 * PanelGUI.Scale), wordWrap = false };
            style.normal.textColor = Color.white;
            float centre = (Screen.width - PanelGUI.ScreenWidth + PanelGUI.LeftInset) / 2f;
            GUI.Label(new Rect(centre - 300f, 14f * PanelGUI.Scale, 600f, 40f * PanelGUI.Scale),
                $"Health {Mathf.Max(0, level.Player.Health)}   ·   {level.Time:0.0} s   ·   {level.Kills} down", style);
            if (level.State != RunState.Playing)
            {
                style.fontSize = Mathf.RoundToInt(44 * PanelGUI.Scale);
                GUI.Label(new Rect(centre - 300f, Screen.height * 0.3f, 600f, 60f * PanelGUI.Scale), level.State == RunState.Won ? $"FLAG! {level.Time:0.0} s" : "DOWN", style);
                style.fontSize = Mathf.RoundToInt(18 * PanelGUI.Scale);
                GUI.Label(new Rect(centre - 300f, Screen.height * 0.3f + 60f * PanelGUI.Scale, 600f, 40f), "Space to run it again", style);
            }

            PanelGUI.Begin();
            PanelGUI.Title("Blade Platformer", "Run, jump, dash, cut");
            PanelGUI.Header("Run");
            PanelGUI.Value("Best time", best > 0f ? $"{best:0.00} s" : "—");
            PanelGUI.Value("Enemies left", $"{level.Enemies.Count}");
            var p = level.Player;
            PanelGUI.Header("Player");
            PanelGUI.Value("Speed", $"{p.Velocity.x:0.0}, {p.Velocity.y:0.0} m/s");
            PanelGUI.Value("Grounded · since", p.Grounded ? "yes" : $"no · {p.SinceGrounded:0.00} s");
            PanelGUI.Value("Sword", p.Attack.ToString());
            PanelGUI.Value("Dash", p.DashLeft > 0f ? "dashing" : p.DashCooldownLeft > 0f ? $"{p.DashCooldownLeft:0.00} s" : p.AirDashUsed ? "used (land first)" : "ready");
            PanelGUI.Header("Tuning");
            PanelGUI.Value("Jump", $"{Player.JumpHeight} m · {Player.JumpSpeed:0.0} m/s");
            PanelGUI.Value("Coyote · buffer", $"{Player.Coyote * 1000f:0} · {Player.JumpBuffer * 1000f:0} ms");
            PanelGUI.Value("Swing: wind-up · hit · recover", $"{Player.AttackStartup * 1000f:0} · {Player.AttackActive * 1000f:0} · {Player.AttackRecovery * 1000f:0} ms");
            autopilot = PanelGUI.Toggle("Autopilot (P)", autopilot);
            if (PanelGUI.Button("Restart (R)")) Restart();
            PanelGUI.End();
        }
    }
}
