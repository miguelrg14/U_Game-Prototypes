// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Prototypes.Shared;

namespace Prototypes.FiveASide
{
    /// <summary> Five a side seen from above: you are the man nearest the ball, the other nine think for themselves </summary>
    [DemoScene("FS_FiveASide")]
    public class FiveASideDemo : MonoBehaviour
    {
        static readonly Color[] Shirts = { new Color(0.98f, 0.8f, 0.25f), new Color(0.35f, 0.6f, 1f) };
        static readonly Color[] KeeperShirts = { new Color(0.3f, 0.85f, 0.5f), new Color(0.95f, 0.45f, 0.65f) };
        static readonly string[] Roles = { "keeper", "back", "left wing", "right wing", "forward" };

        Match match;
        TeamBrain[] brains;
        readonly Order[] orders = new Order[Match.Side * 2];
        readonly List<Vector2> trail = new List<Vector2>();
        int seed = 1;
        float accumulator, overFor, callAge = 9f, charge, switchWait;
        bool autopilot, showOptions = true, showSpace;
        bool pass, tackle, shoot;
        string lastCall = "";
        Man me;

        ShapeBatch shapes;
        Camera2D camera2D;

        void Awake()
        {
            shapes = new ShapeBatch();
            var cam = Camera.main;
            if (cam != null)
            {
                if (!cam.TryGetComponent(out camera2D)) camera2D = cam.gameObject.AddComponent<Camera2D>();
                cam.backgroundColor = new Color32(18, 26, 30, 255);
                camera2D.AllowPan = false;
                camera2D.View = new Rect(-22.5f, -16f, 45f, 32f);
            }
            autopilot = Array.IndexOf(Environment.GetCommandLineArgs(), "-fsBot") >= 0;
            showSpace = autopilot;
            Restart();
        }

        void OnDestroy() => shapes?.Dispose();

        void Restart()
        {
            match = new Match(seed);
            brains = new[] { new TeamBrain(seed), new TeamBrain(seed + 40) };
            accumulator = overFor = charge = 0f;
            pass = tackle = shoot = false;
            lastCall = "";
            me = null;
            trail.Clear();
        }

        void NextGame()
        {
            seed++;
            Restart();
        }

        void Update()
        {
            if (LabInput.KeyDown(Key.P)) autopilot = !autopilot;
            if (LabInput.KeyDown(Key.O)) showOptions = !showOptions;
            if (LabInput.KeyDown(Key.V)) showSpace = !showSpace;
            if (LabInput.KeyDown(Key.R)) NextGame();
            if (LabInput.KeyDown(Key.Space)) pass = tackle = true;
            if (LabInput.KeyDown(Key.E)) shoot = true;
            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            callAge += dt;
            if (match.Over)
            {
                overFor += dt;
                if (autopilot && overFor > 5f) NextGame();
                return;
            }
            accumulator += dt;
            while (accumulator >= Match.Dt && !match.Over)
            {
                accumulator -= Match.Dt;
                brains[0].Think(match, 0, orders);
                brains[1].Think(match, 1, orders);
                if (autopilot) me = null;
                else Steer();
                match.Step(orders);
                trail.Add(match.Ball.Position);
                if (trail.Count > 40) trail.RemoveAt(0);
            }
            if (match.Call != lastCall || match.Pause > 1.7f)
            {
                lastCall = match.Call;
                callAge = 0f;
            }
        }

        // ───────────────────────────── The player ─────────────────────────────

        /// <summary> The man on the ball, or the one who can get to it first; it does not flicker between two of them </summary>
        void Pick()
        {
            switchWait -= Match.Dt;
            var owner = match.Ball.Owner;
            if (owner != null && owner.Team == 0)
            {
                me = owner;
                return;
            }
            if (me != null && !me.Keeper && switchWait > 0f) return;
            Man best = null;
            float bestTime = float.MaxValue;
            for (int i = 1; i < Match.Side; i++)
            {
                var man = match.Get(0, i);
                float t = owner == null ? match.Intercept(man).time : Match.RunTime(man, match.Ball.Position);
                if (man == me) t -= 0.25f;
                if (t >= bestTime) continue;
                bestTime = t;
                best = man;
            }
            if (best != me) switchWait = 0.4f;
            me = best;
        }

        static Vector2 Keys()
        {
            var v = new Vector2((LabInput.KeyHeld(Key.D) || LabInput.KeyHeld(Key.RightArrow) ? 1f : 0f) - (LabInput.KeyHeld(Key.A) || LabInput.KeyHeld(Key.LeftArrow) ? 1f : 0f),
                                (LabInput.KeyHeld(Key.W) || LabInput.KeyHeld(Key.UpArrow) ? 1f : 0f) - (LabInput.KeyHeld(Key.S) || LabInput.KeyHeld(Key.DownArrow) ? 1f : 0f));
            return Vector2.ClampMagnitude(v, 1f);
        }

        void Steer()
        {
            Pick();
            var keys = Keys();
            var order = new Order { Move = keys };
            if (match.Ball.Owner == me)
            {
                // The keys aim as well: with none held, the way he faces
                var aim = keys.sqrMagnitude > 0.01f ? keys.normalized : me.Face;
                if (pass && TryPass(aim, out var to))
                {
                    order.Kick = true;
                    order.PassTo = to.Mate;
                    order.KickVelocity = to.Velocity;
                }
                else if (shoot)
                {
                    // Up or down picks the post, anything else goes to the side the keeper has left open
                    var keeper = match.Get(1, 0);
                    float y = Mathf.Abs(keys.y) > 0.3f ? Mathf.Sign(keys.y) : keeper.Position.y > 0f ? -1f : 1f;
                    var target = Match.Goal(0) + new Vector2(0f, y * (Match.GoalHalf - 0.5f));
                    order.Kick = true;
                    order.KickVelocity = (target - me.Position).normalized * Match.ShotSpeed;
                }
            }
            else order.Tackle = tackle;
            pass = tackle = shoot = false;
            orders[Array.IndexOf(match.Men, me)] = order;
        }

        /// <summary> The mate closest to where the keys point, helped by how safe the pass is </summary>
        bool TryPass(Vector2 aim, out Option choice)
        {
            brains[0].Weigh(match, me);
            choice = default;
            float best = float.MinValue;
            foreach (var o in brains[0].Options)
            {
                if (o.Mate == null) continue;
                float score = Vector2.Dot((o.To - me.Position).normalized, aim) * 1.5f + o.Safety * 0.4f;
                if (score <= best) continue;
                best = score;
                choice = o;
            }
            return choice.Mate != null;
        }

        // ───────────────────────────── Drawing ─────────────────────────────

        void LateUpdate()
        {
            if (camera2D == null) return;
            shapes.Clear();
            Pitch();
            if (showSpace) SpaceMap();
            Markings();
            if (showOptions) DrawOptions();
            for (int i = 1; i < trail.Count; i++)
                if ((trail[i] - trail[i - 1]).sqrMagnitude < 1f) shapes.ThickLine(trail[i - 1], trail[i], 0.16f, new Color(1f, 1f, 1f, 0.35f * i / trail.Count));
            foreach (var m in match.Men) DrawMan(m);
            var b = match.Ball.Position;
            shapes.Disc(b + new Vector2(0.06f, -0.08f), 0.24f, new Color(0f, 0f, 0f, 0.35f));
            shapes.Disc(b, 0.25f, new Color(0.15f, 0.15f, 0.18f));
            shapes.Disc(b, 0.21f, Color.white);
            shapes.Render();
        }

        void Pitch()
        {
            const float L = Match.HalfLength, W = Match.HalfWidth;
            shapes.FillRect(new Rect(-L - 0.5f, -W - 0.5f, 2f * L + 1f, 2f * W + 1f), new Color(0.75f, 0.45f, 0.25f)); // the boards
            for (int i = 0; i < 10; i++)
                shapes.FillRect(new Rect(-L + i * L / 5f, -W, L / 5f + 0.01f, 2f * W), i % 2 == 0 ? new Color(0.16f, 0.44f, 0.27f) : new Color(0.18f, 0.48f, 0.3f));
        }

        /// <summary> Every square in the colour of the team that would get there first </summary>
        void SpaceMap()
        {
            const float step = 1f;
            for (float x = -Match.HalfLength; x < Match.HalfLength; x += step)
                for (float y = -Match.HalfWidth; y < Match.HalfWidth; y += step)
                {
                    float s = match.Space(new Vector2(x + step / 2f, y + step / 2f));
                    var c = Shirts[s > 0f ? 0 : 1];
                    shapes.FillRect(new Rect(x, y, step, step), new Color(c.r, c.g, c.b, 0.3f * Mathf.Abs(s)));
                }
        }

        void Markings()
        {
            const float L = Match.HalfLength, W = Match.HalfWidth, G = Match.GoalHalf;
            var line = new Color(1f, 1f, 1f, 0.7f);
            shapes.ThickLine(new Vector2(0f, -W), new Vector2(0f, W), 0.1f, line);
            Arc(Vector2.zero, 3f, 0f, 360f, line);
            shapes.Disc(Vector2.zero, 0.18f, line);
            for (int s = -1; s <= 1; s += 2)
            {
                Arc(new Vector2(s * L, 0f), 5f, s > 0 ? 90f : -90f, s > 0 ? 270f : 90f, line);
                shapes.ThickLine(new Vector2(s * L, -W), new Vector2(s * L, -G), 0.1f, line);
                shapes.ThickLine(new Vector2(s * L, G), new Vector2(s * L, W), 0.1f, line);
                // The goal, in the colour of who defends it, with its net
                var c = Shirts[s > 0 ? 1 : 0];
                shapes.FillRect(new Rect(s > 0 ? L : -L - 1.5f, -G, 1.5f, 2f * G), new Color(0.1f, 0.13f, 0.15f));
                for (float y = -G; y <= G + 0.01f; y += 0.6f) shapes.ThickLine(new Vector2(s * L, y), new Vector2(s * (L + 1.5f), y), 0.04f, new Color(1f, 1f, 1f, 0.3f));
                for (float x = 0f; x <= 1.5f; x += 0.5f) shapes.ThickLine(new Vector2(s * (L + x), -G), new Vector2(s * (L + x), G), 0.04f, new Color(1f, 1f, 1f, 0.3f));
                shapes.ThickLine(new Vector2(s * L, G), new Vector2(s * (L + 1.5f), G), 0.2f, c);
                shapes.ThickLine(new Vector2(s * L, -G), new Vector2(s * (L + 1.5f), -G), 0.2f, c);
            }
        }

        void Arc(Vector2 centre, float radius, float from, float to, Color c)
        {
            const int n = 32;
            var last = Vector2.zero;
            for (int i = 0; i <= n; i++)
            {
                float a = Mathf.Lerp(from, to, i / (float)n) * Mathf.Deg2Rad;
                var p = centre + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
                if (i > 0) shapes.ThickLine(last, p, 0.1f, c);
                last = p;
            }
        }

        /// <summary> What the man on the ball is weighing: red to green by how safe, thicker for the one he would choose </summary>
        void DrawOptions()
        {
            var owner = match.Ball.Owner;
            if (owner == null) return;
            var brain = brains[owner.Team];
            foreach (var o in brain.Options)
            {
                if (o.Kind == "run") continue;
                bool chosen = o.Kind == brain.Choice.Kind && o.To == brain.Choice.To;
                var c = Color.Lerp(new Color(1f, 0.3f, 0.25f), new Color(0.45f, 1f, 0.5f), o.Safety);
                c.a = chosen ? 0.95f : o.Kind == "shoot" ? 0.3f : 0.55f;
                shapes.ThickLine(owner.Position, o.To, chosen ? 0.2f : 0.08f, c);
                shapes.Disc(o.To, chosen ? 0.35f : 0.2f, c);
            }
        }

        void DrawMan(Man m)
        {
            var p = m.Position;
            var side = new Vector2(-m.Face.y, m.Face.x);
            var shirt = m.Keeper ? KeeperShirts[m.Team] : Shirts[m.Team];
            shapes.Disc(p + new Vector2(0.1f, -0.14f), 0.55f, new Color(0f, 0f, 0f, 0.3f));
            if (m == me)
            {
                shapes.Disc(p, 0.88f, new Color(1f, 1f, 1f, 0.9f));
                shapes.Disc(p, 0.74f, new Color(0.16f, 0.44f, 0.27f));
            }
            // Boots stepping, shoulders and head, seen from above
            float stride = m.Velocity.magnitude > 0.5f ? Mathf.Sin(Time.time * 13f + m.Index * 2f) * 0.42f : 0.1f;
            shapes.Disc(p + side * 0.22f + m.Face * stride, 0.16f, new Color(0.12f, 0.12f, 0.15f));
            shapes.Disc(p - side * 0.22f - m.Face * stride, 0.16f, new Color(0.12f, 0.12f, 0.15f));
            var dark = new Color(shirt.r * 0.55f, shirt.g * 0.55f, shirt.b * 0.55f);
            shapes.ThickLine(p - side * 0.36f, p + side * 0.36f, 0.62f, dark);
            shapes.Disc(p - side * 0.36f, 0.31f, dark);
            shapes.Disc(p + side * 0.36f, 0.31f, dark);
            shapes.ThickLine(p - side * 0.36f, p + side * 0.36f, 0.48f, shirt);
            shapes.Disc(p - side * 0.36f, 0.24f, shirt);
            shapes.Disc(p + side * 0.36f, 0.24f, shirt);
            shapes.Disc(p + m.Face * 0.08f, 0.24f, new Color(0.25f, 0.17f, 0.12f));
            shapes.Disc(p + m.Face * 0.16f, 0.17f, new Color(0.87f, 0.68f, 0.53f));
            if (m.Stun > 0.1f)
                for (int i = 0; i < 3; i++) shapes.Disc(p + new Vector2(Mathf.Cos(Time.time * 7f + i * 2.1f), Mathf.Sin(Time.time * 7f + i * 2.1f)) * 0.75f, 0.09f, new Color(1f, 0.95f, 0.5f));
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

            Label(-110f, 14f, match.Score[0].ToString(), 44, Shirts[0]);
            Label(110f, 14f, match.Score[1].ToString(), 44, Shirts[1]);
            float left = Mathf.Max(0f, match.Length - match.Time);
            Label(0f, 24f, $"{(int)left / 60}:{(int)left % 60:00}", 26, Color.white);
            if (callAge < 1.4f && !match.Over) Label(0f, 72f, match.Call, 30, new Color(1f, 0.9f, 0.4f, 1f - Mathf.Clamp01(callAge - 0.6f)));
            if (match.Over)
            {
                int a = match.Score[0], b = match.Score[1];
                Label(0f, 76f, a == b ? "Draw" : a > b ? "Yellow wins" : "Blue wins", 40, a == b ? Color.white : Shirts[a > b ? 0 : 1]);
                Label(0f, 132f, "R for another match", 18, Color.white);
            }

            PanelGUI.Begin();
            PanelGUI.Title("Five a Side", "Pass, move, find the free man");
            PanelGUI.Header("Match");
            autopilot = PanelGUI.Toggle("Autopilot (P)", autopilot);
            showOptions = PanelGUI.Toggle("What the man on the ball weighs (O)", showOptions);
            showSpace = PanelGUI.Toggle("Who gets there first (V)", showSpace);
            if (PanelGUI.Button("New match (R)")) NextGame();
            var owner = match.Ball.Owner;
            PanelGUI.Header("On the ball");
            PanelGUI.Value("Man", owner == null ? "nobody" : $"{(owner.Team == 0 ? "yellow" : "blue")} {Roles[owner.Index]}");
            var choice = owner == null ? default : brains[owner.Team].Choice;
            PanelGUI.Value("Best idea", owner == null || choice.Kind == null ? "–" : choice.Mate != null ? $"pass to {Roles[choice.Mate.Index]}" : choice.Kind);
            PanelGUI.Value("Would come off", owner == null || choice.Kind == null ? "–" : $"{choice.Safety * 100f:0}%");
            float held = Mathf.Max(0.01f, match.Possession[0] + match.Possession[1]);
            for (int t = 0; t < 2; t++)
            {
                PanelGUI.Header(t == 0 ? "Yellow" : "Blue");
                PanelGUI.Value("Possession", $"{100f * match.Possession[t] / held:0}%");
                PanelGUI.Value("Passes completed", $"{match.Completed[t]} / {match.Passes[t]}");
                PanelGUI.Value("Shots · saves · tackles", $"{match.Shots[t]} · {match.Saves[t]} · {match.Tackles[t]}");
            }
            PanelGUI.End();
        }
    }
}
