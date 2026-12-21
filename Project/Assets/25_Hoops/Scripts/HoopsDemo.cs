// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Prototypes.Shared;

namespace Prototypes.Hoops
{
    /// <summary> One-on-one street basketball seen from the side, against the machine or a second player </summary>
    [DemoScene("HP_Hoops")]
    public class HoopsDemo : MonoBehaviour
    {
        const float ViewWidth = 10.5f;
        static readonly Color[] Shirts = { new Color(0.95f, 0.45f, 0.2f), new Color(0.3f, 0.6f, 1f) };

        Match match;
        Brain[] brains;
        int seed = 1;
        float skill = 0.6f, accumulator, overFor, focus = Match.Court / 2f, callAge = 9f;
        bool autopilot, twoPlayers, arc = true;
        string lastCall = "";
        readonly bool[] jump = new bool[2], steal = new bool[2];
        readonly List<Vector2> trail = new List<Vector2>();

        ShapeBatch shapes;
        Camera2D camera2D;

        void Awake()
        {
            shapes = new ShapeBatch();
            var cam = Camera.main;
            if (cam != null)
            {
                if (!cam.TryGetComponent(out camera2D)) camera2D = cam.gameObject.AddComponent<Camera2D>();
                cam.backgroundColor = new Color32(24, 22, 44, 255);
                camera2D.AllowPan = false;
            }
            autopilot = Array.IndexOf(Environment.GetCommandLineArgs(), "-hpBot") >= 0;
            Restart();
        }

        void OnDestroy() => shapes?.Dispose();

        void Restart()
        {
            match = new Match(seed);
            brains = new[] { new Brain(seed * 7 + 1, skill), new Brain(seed * 7 + 2, skill) };
            accumulator = overFor = 0f;
            lastCall = "";
            trail.Clear();
        }

        bool Human(int i) => !autopilot && (i == 0 || twoPlayers);

        void Update()
        {
            if (LabInput.KeyDown(Key.P)) autopilot = !autopilot;
            if (LabInput.KeyDown(Key.R))
            {
                seed++;
                Restart();
            }
            jump[0] |= LabInput.KeyDown(Key.W);
            steal[0] |= LabInput.KeyDown(Key.E);
            jump[1] |= LabInput.KeyDown(Key.UpArrow);
            steal[1] |= LabInput.KeyDown(Key.RightShift);
            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            callAge += dt;
            if (match.Over)
            {
                overFor += dt;
                if (autopilot && overFor > 5f)
                {
                    seed++;
                    Restart();
                }
                return;
            }
            accumulator += dt;
            while (accumulator >= Match.Dt && !match.Over)
            {
                accumulator -= Match.Dt;
                match.Step(Input(0, Key.A, Key.D, Key.Space), Input(1, Key.LeftArrow, Key.RightArrow, Key.Enter));
                if (match.Ball.Holder < 0) trail.Add(match.Ball.Position);
                else trail.Clear();
                if (trail.Count > 240) trail.RemoveAt(0);
            }
            if (match.Call != lastCall)
            {
                lastCall = match.Call;
                callAge = 0f;
            }
        }

        PlayerInput Input(int i, Key left, Key right, Key shoot)
        {
            if (!Human(i)) return brains[i].Think(match, match.Players[i]);
            var input = new PlayerInput
            {
                Move = (LabInput.KeyHeld(right) ? 1f : 0f) - (LabInput.KeyHeld(left) ? 1f : 0f),
                Jump = jump[i],
                Steal = steal[i],
                Shoot = LabInput.KeyHeld(shoot)
            };
            // Without the ball the shoot key jumps too, to block
            if (!match.Players[i].HasBall && input.Shoot) input.Jump = true;
            jump[i] = steal[i] = false;
            return input;
        }

        // ───────────────────────────── Drawing ─────────────────────────────

        void LateUpdate()
        {
            if (camera2D == null) return;
            float want = Mathf.Lerp(match.Ball.Position.x, (match.Players[0].Position.x + match.Players[1].Position.x) / 2f, 0.4f);
            // Near a hoop the view leans towards it, so a shooter always sees the target
            float hoopX = match.Ball.Position.x > Match.Court / 2f ? Match.HoopX(0) : Match.HoopX(1);
            want = Mathf.Lerp(want, hoopX, 0.55f * Mathf.Clamp01((11f - Mathf.Abs(hoopX - want)) / 3f));
            focus = Mathf.Lerp(focus, Mathf.Clamp(want, ViewWidth / 2f - 1.5f, Match.Court - ViewWidth / 2f + 1.5f), 1f - Mathf.Exp(-Time.deltaTime * 4f));
            camera2D.View = new Rect(focus - ViewWidth / 2f, -1.1f, ViewWidth, 9f);

            shapes.Clear();
            Backdrop();
            // Court
            shapes.FillRect(new Rect(-20f, -9f, Match.Court + 40f, 9f), new Color(0.2f, 0.27f, 0.36f));
            shapes.FillRect(new Rect(0f, -0.9f, Match.Court, 0.9f), new Color(0.27f, 0.42f, 0.5f));
            shapes.FillRect(new Rect(0f, -0.06f, Match.Court, 0.06f), new Color(0.9f, 0.92f, 0.95f));
            for (int team = 0; team < 2; team++)
            {
                float hoop = Match.HoopX(team), line = hoop - Match.Way(team) * Match.ThreeLine;
                shapes.FillRect(new Rect(Mathf.Min(hoop, hoop - Match.Way(team) * 2.4f), -0.75f, 2.4f, 0.55f), new Color(Shirts[team].r, Shirts[team].g, Shirts[team].b, 0.35f));
                shapes.ThickLine(new Vector2(line, -0.06f), new Vector2(line - Match.Way(team) * 0.35f, -0.9f), 0.08f, Color.white);
            }
            shapes.ThickLine(new Vector2(Match.Court / 2f, -0.06f), new Vector2(Match.Court / 2f, -0.9f), 0.08f, Color.white);

            for (int team = 0; team < 2; team++) HoopBack(team);
            foreach (var p in match.Players)
                shapes.FillRect(new Rect(p.Position.x - 0.35f, -0.2f, 0.7f, 0.1f), new Color(0f, 0f, 0f, 0.35f));
            if (arc)
                for (int i = 0; i < trail.Count; i += 3) shapes.Disc(trail[i], 0.035f, new Color(1f, 1f, 1f, 0.15f + 0.5f * i / trail.Count));
            int first = match.Ball.Holder == 0 ? 1 : 0;
            Figure(match.Players[first]);
            Figure(match.Players[1 - first]);
            DrawBall();
            for (int team = 0; team < 2; team++) HoopFront(team);
            foreach (var p in match.Players) Meter(p);
            shapes.Render();
        }

        void Backdrop()
        {
            for (int i = 0; i < 12; i++)
                shapes.FillRect(new Rect(-20f, i * 0.8f, Match.Court + 40f, 0.81f), Color.Lerp(new Color(0.42f, 0.24f, 0.4f), new Color(0.1f, 0.09f, 0.2f), i / 11f));
            // City blocks move at half the speed of the court
            for (int i = 0; i < 26; i++)
            {
                float x = -14f + i * 2.1f + focus * 0.5f - 6f, h = 2.4f + (i * 37 % 11) * 0.28f;
                shapes.FillRect(new Rect(x, 0f, 1.9f, h), new Color(0.13f, 0.12f, 0.24f));
                for (int r = 0; r < 7; r++)
                    for (int c = 0; c < 3; c++)
                        if ((i * 7 + r * 5 + c * 3) % 4 == 0 && r * 0.5f + 0.7f < h) shapes.FillRect(new Rect(x + 0.3f + c * 0.5f, 0.4f + r * 0.5f, 0.22f, 0.26f), new Color(1f, 0.85f, 0.5f, 0.55f));
            }
            // The cage
            var wire = new Color(0.6f, 0.65f, 0.75f, 0.22f);
            for (float x = 0f; x <= Match.Court; x += 0.6f)
            {
                shapes.ThickLine(new Vector2(x, 0f), new Vector2(Mathf.Min(x + 4.2f, Match.Court), Mathf.Min(4.2f, Match.Court - x)), 0.018f, wire);
                shapes.ThickLine(new Vector2(x, 0f), new Vector2(Mathf.Max(x - 4.2f, 0f), Mathf.Min(4.2f, x)), 0.018f, wire);
            }
            for (int i = 0; i <= 6; i++) shapes.FillRect(new Rect(i * 4f - 0.05f, 0f, 0.1f, 4.3f), new Color(0.35f, 0.38f, 0.46f));
            shapes.FillRect(new Rect(0f, 4.2f, Match.Court, 0.09f), new Color(0.35f, 0.38f, 0.46f));
        }

        void HoopBack(int team)
        {
            float x = Match.HoopX(team);
            int way = Match.Way(team);
            float board = x + way * (Match.RimHalf + 0.12f);
            var steel = new Color(0.5f, 0.53f, 0.6f);
            shapes.ThickLine(new Vector2(x + way * 1.2f, 0f), new Vector2(x + way * 1.2f, 3.3f), 0.16f, steel);
            shapes.ThickLine(new Vector2(x + way * 1.2f, 3.3f), new Vector2(board, 3.5f), 0.12f, steel);
            shapes.ThickLine(new Vector2(board, Match.HoopHeight - 0.1f), new Vector2(board, Match.HoopHeight + 1f), 0.08f, Color.white);
            shapes.ThickLine(new Vector2(x - Match.RimHalf, Match.HoopHeight + 0.03f), new Vector2(board, Match.HoopHeight + 0.03f), 0.04f, new Color(0.7f, 0.25f, 0.1f));
        }

        void HoopFront(int team)
        {
            float x = Match.HoopX(team);
            bool swish = match.Pause > 0f && match.Ball.LastShooter == team;
            float sway = swish ? Mathf.Sin(Time.time * 30f) * 0.05f * match.Pause : 0f;
            for (int i = 0; i <= 4; i++)
            {
                float t = i / 4f * 2f - 1f;
                var top = new Vector2(x + t * Match.RimHalf, Match.HoopHeight);
                for (int s = -1; s <= 1; s += 2)
                {
                    float to = Mathf.Clamp(t + s * 0.5f, -1f, 1f);
                    shapes.ThickLine(top, new Vector2(x + to * Match.RimHalf * 0.62f + sway, Match.HoopHeight - 0.42f), 0.018f, new Color(1f, 1f, 1f, 0.75f));
                }
            }
            shapes.ThickLine(new Vector2(x - Match.RimHalf, Match.HoopHeight), new Vector2(x + Match.RimHalf, Match.HoopHeight), 0.07f, new Color(1f, 0.4f, 0.15f));
        }

        void DrawBall()
        {
            var b = match.Ball.Position;
            shapes.Disc(b, Match.BallRadius + 0.02f, new Color(0.35f, 0.15f, 0.05f));
            shapes.Disc(b, Match.BallRadius, new Color(0.95f, 0.52f, 0.18f));
            float a = -b.x * 3f;
            var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Match.BallRadius;
            shapes.ThickLine(b - d, b + d, 0.02f, new Color(0.35f, 0.15f, 0.05f));
            shapes.ThickLine(b - new Vector2(-d.y, d.x), b + new Vector2(-d.y, d.x), 0.02f, new Color(0.35f, 0.15f, 0.05f));
        }

        /// <summary> The bend of a two-part limb between two points </summary>
        static Vector2 Joint(Vector2 a, Vector2 b, float part, int side)
        {
            var d = b - a;
            float len = Mathf.Min(d.magnitude, part * 1.98f);
            var n = d.normalized;
            return a + n * (len / 2f) + new Vector2(-n.y, n.x) * (side * Mathf.Sqrt(Mathf.Max(0f, part * part - len * len / 4f)));
        }

        void Limb(Vector2 a, Vector2 b, float part, int side, float width, Color upper, Color lower)
        {
            if ((b - a).magnitude > part * 1.98f) b = a + (b - a).normalized * (part * 1.98f);
            var j = Joint(a, b, part, side);
            shapes.ThickLine(a, j, width, upper);
            shapes.Disc(j, width / 2f, upper);
            shapes.ThickLine(j, b, width * 0.85f, lower);
            shapes.Disc(b, width * 0.55f, lower);
        }

        void Figure(Player p)
        {
            var shirt = Shirts[p.Team];
            var skin = p.Team == 0 ? new Color(0.55f, 0.36f, 0.25f) : new Color(0.9f, 0.7f, 0.55f);
            var dark = new Color(shirt.r * 0.65f, shirt.g * 0.65f, shirt.b * 0.65f);
            bool air = !p.Grounded;
            float run = Mathf.Abs(p.Velocity.x) > 0.6f && !air ? p.Position.x * 2.6f : 0f;
            bool guards = !p.HasBall && !air && match.Ball.Holder >= 0;
            float crouch = air ? 0f : guards ? 0.16f : 0.06f + 0.03f * Mathf.Sin(run * 2f);
            var hip = p.Position + new Vector2(0f, 0.92f - crouch);
            var neck = hip + new Vector2(p.Face * (guards ? 0.12f : 0.05f) + p.Velocity.x * 0.012f, 0.58f);
            for (int s = -1; s <= 1; s += 2)
            {
                float swing = run != 0f ? Mathf.Sin(run + (s > 0 ? Mathf.PI : 0f)) : s * (guards ? 0.8f : 0.45f);
                float lift = run != 0f ? Mathf.Max(0f, Mathf.Cos(run + (s > 0 ? Mathf.PI : 0f))) * 0.22f * Mathf.Sign(1f) : 0f;
                var foot = air ? hip + new Vector2(-p.Face * (0.12f + s * 0.12f), -0.72f + s * 0.08f) : p.Position + new Vector2(swing * 0.38f, lift + 0.05f);
                Limb(hip, foot, 0.47f, p.Face, 0.17f, dark, skin);
                shapes.ThickLine(foot + new Vector2(-0.06f * p.Face, -0.01f), foot + new Vector2(0.17f * p.Face, -0.01f), 0.1f, Color.white);
            }
            shapes.ThickLine(hip + new Vector2(0f, -0.06f), neck, 0.36f, shirt);
            shapes.Disc(neck, 0.18f, shirt);
            var shoulder = neck + new Vector2(0f, -0.04f);
            Vector2 near, far;
            if (p.HasBall)
            {
                near = match.Ball.Position + new Vector2(0f, air ? -0.12f : 0.12f);
                if (!air) near.y = Mathf.Max(near.y, p.Position.y + 0.72f);
                far = air ? near + new Vector2(p.Face * 0.1f, 0f) : shoulder + new Vector2(p.Face * 0.4f, -0.25f);
            }
            else if (air)
            {
                near = p.Hand;
                far = p.Hand - new Vector2(p.Face * 0.25f, 0.15f);
            }
            else if (guards)
            {
                float reach = p.StealWait > 0.5f ? 0.35f : 0f;
                near = shoulder + new Vector2(p.Face * (0.45f + reach), -0.35f);
                far = shoulder + new Vector2(p.Face * 0.4f, 0.4f);
            }
            else
            {
                near = shoulder + new Vector2(Mathf.Sin(run) * 0.35f, -0.45f);
                far = shoulder + new Vector2(-Mathf.Sin(run) * 0.35f, -0.45f);
            }
            Limb(shoulder, far, 0.37f, -p.Face, 0.11f, skin * 0.85f + new Color(0f, 0f, 0f, 0.15f), skin * 0.85f + new Color(0f, 0f, 0f, 0.15f));
            Limb(shoulder, near, 0.37f, -p.Face, 0.12f, skin, skin);
            var head = neck + new Vector2(p.Face * 0.04f, 0.3f);
            shapes.Disc(head, 0.18f, skin);
            shapes.ThickLine(head + new Vector2(-0.17f, 0.07f), head + new Vector2(0.17f, 0.07f), 0.07f, Color.white);
            if (p.Stagger > 0f)
                for (int i = 0; i < 3; i++) shapes.Disc(head + new Vector2(Mathf.Cos(Time.time * 7f + i * 2.1f) * 0.28f, 0.28f), 0.04f, new Color(1f, 0.9f, 0.3f));
        }

        /// <summary> The release meter beside a shooter: the marker falls with the jump, the green band is its top </summary>
        void Meter(Player p)
        {
            if (!p.Charging) return;
            var at = p.Position + new Vector2(-p.Face * 0.75f, 1f);
            shapes.FillRect(new Rect(at.x - 0.08f, at.y - 0.65f, 0.16f, 1.3f), new Color(0f, 0f, 0f, 0.7f));
            shapes.FillRect(new Rect(at.x - 0.06f, at.y - 0.12f * 0.6f, 0.12f, 0.24f * 0.6f), new Color(0.3f, 1f, 0.4f));
            shapes.FillRect(new Rect(at.x - 0.13f, at.y + Mathf.Clamp(Match.Timing(p), -1f, 1f) * 0.6f - 0.025f, 0.26f, 0.05f), Color.white);
        }

        // ───────────────────────────── GUI ─────────────────────────────

        void OnGUI()
        {
            if (camera2D == null) return;
            float sc = PanelGUI.Scale;
            float centre = (Screen.width - PanelGUI.ScreenWidth + PanelGUI.LeftInset) / 2f;
            var style = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };

            void Label(float x, float y, string text, int size, Color color)
            {
                style.fontSize = Mathf.RoundToInt(size * sc);
                style.normal.textColor = color;
                GUI.Label(new Rect(centre + x * sc - 300f, y * sc, 600f, size * 1.6f * sc), text, style);
            }

            Label(-110f, 14f, match.Players[0].Score.ToString(), 44, Shirts[0]);
            Label(110f, 14f, match.Players[1].Score.ToString(), 44, Shirts[1]);
            float left = Mathf.Max(0f, match.Length - match.Time);
            Label(0f, 20f, $"{(int)left / 60}:{(int)left % 60:00}", 26, Color.white);
            Label(0f, 58f, match.Ball.Holder >= 0 ? $"shot clock {Mathf.CeilToInt(match.ShotClock)}" : " ", 15, match.ShotClock < 4f ? new Color(1f, 0.5f, 0.4f) : new Color(1f, 1f, 1f, 0.7f));
            if (callAge < 1.4f && !match.Over) Label(0f, 100f, match.Call, 32, new Color(1f, 0.9f, 0.4f, 1f - Mathf.Clamp01(callAge - 0.6f)));
            if (match.Over)
            {
                int a = match.Players[0].Score, b = match.Players[1].Score;
                Label(0f, 110f, a == b ? "Draw" : a > b ? "Orange wins" : "Blue wins", 44, a == b ? Color.white : Shirts[a > b ? 0 : 1]);
                Label(0f, 175f, "R for another game", 18, Color.white);
            }

            PanelGUI.Begin();
            PanelGUI.Title("Hoops", "One on one, first to read the other");
            PanelGUI.Header("Game");
            autopilot = PanelGUI.Toggle("Autopilot (P)", autopilot);
            twoPlayers = PanelGUI.Toggle("Second player on the arrows", twoPlayers);
            arc = PanelGUI.Toggle("Draw the ball's path", arc);
            float s = PanelGUI.Slider("Machine skill", skill, 0f, 1f, "0.00");
            if (!Mathf.Approximately(s, skill))
            {
                skill = s;
                brains = new[] { new Brain(seed * 7 + 1, skill), new Brain(seed * 7 + 2, skill) };
            }
            if (PanelGUI.Button("New game (R)"))
            {
                seed++;
                Restart();
            }
            for (int i = 0; i < 2; i++)
            {
                var p = match.Players[i];
                PanelGUI.Header(i == 0 ? "Orange" : "Blue");
                PanelGUI.Value("Shots made", $"{p.Made} / {p.Shots}");
                PanelGUI.Value("Dunks · steals · blocks", $"{p.Dunks} · {p.Steals} · {p.Blocks}");
                if (!Human(i)) PanelGUI.Value("Thinking", brains[i].Doing);
            }
            PanelGUI.Header("Reading the play");
            PanelGUI.Muted("Let the shot go at the top of the jump: the green band on the meter. Steal while the ball is on its way to the floor. Turning your back to the defender protects it.");
            PanelGUI.End();
        }
    }
}
