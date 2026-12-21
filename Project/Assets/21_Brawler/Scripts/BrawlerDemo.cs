// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using Prototypes.Shared;

namespace Prototypes.Brawler
{
    /// <summary> A one-on-one fighting game: frame data, motion inputs, guarding by height, combos, and a machine opponent with a reaction time </summary>
    [DemoScene("BR_Brawler")]
    public class BrawlerDemo : MonoBehaviour
    {
        Match match;
        Brain left, right;
        int seed = Environment.TickCount & 0xffff;
        bool autopilot, showBoxes;
        float camX, accumulator, shake, skill = 0.6f, endTimer;
        int reaction = 12;
        readonly List<(Vector2 at, float age, Color color, bool big)> sparks = new List<(Vector2, float, Color, bool)>();
        readonly List<(string text, float age)> banners = new List<(string, float)>();
        readonly List<int> inputs = new List<int>();
        readonly int[] comboShown = new int[2];
        readonly float[] comboTimer = new float[2];
        readonly float[] shownHp = { 100, 100 };

        ShapeBatch shapes;
        Camera2D camera2D;

        static readonly Color[] Skins = { new Color(0.3f, 0.55f, 0.95f), new Color(0.95f, 0.55f, 0.2f) };

        void Awake()
        {
            shapes = new ShapeBatch();
            var cam = Camera.main;
            if (cam != null)
            {
                if (!cam.TryGetComponent(out camera2D)) camera2D = cam.gameObject.AddComponent<Camera2D>();
                cam.backgroundColor = new Color32(30, 26, 44, 255);
                camera2D.AllowPan = false;
                camera2D.View = new Rect(-5.2f, -1.4f, 10.4f, 5.6f);
            }
            autopilot = Array.IndexOf(Environment.GetCommandLineArgs(), "-brBot") >= 0;
            if (autopilot) seed = 1;
            NewMatch();
        }

        void OnDestroy() => shapes?.Dispose();

        void NewMatch()
        {
            match = new Match();
            left = new Brain(seed * 2 + 1, skill) { Reaction = reaction };
            right = new Brain(seed * 2 + 2, skill) { Reaction = reaction };
            seed++;
            sparks.Clear();
            banners.Clear();
            banners.Add(("Round 1", 0f));
            endTimer = 0f;
        }

        // ───────────────────────────── Input ─────────────────────────────

        static bool Held(params Key[] keys) => keys.Any(LabInput.KeyHeld);

        Pad ReadPad()
        {
            int x = (Held(Key.D, Key.RightArrow) ? 1 : 0) - (Held(Key.A, Key.LeftArrow) ? 1 : 0);
            int y = (Held(Key.W, Key.UpArrow) ? 1 : 0) - (Held(Key.S, Key.DownArrow) ? 1 : 0);
            return new Pad(x, y, Held(Key.J, Key.Z), Held(Key.K, Key.X), Held(Key.L, Key.C));
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (LabInput.KeyDown(Key.Enter)) NewMatch();
            if (LabInput.KeyDown(Key.P)) autopilot = !autopilot;
            if (LabInput.KeyDown(Key.B)) showBoxes = !showBoxes;
            left.Skill = right.Skill = skill;
            left.Reaction = right.Reaction = reaction;

            accumulator += Mathf.Min(dt, 0.1f);
            while (accumulator >= 1f / Match.Fps)
            {
                accumulator -= 1f / Match.Fps;
                var p0 = autopilot ? left.Think(match, 0) : ReadPad();
                var p1 = right.Think(match, 1);
                match.Step(p0, p1);
                int digit = p0.Numpad(1);
                if (inputs.Count == 0 || inputs[inputs.Count - 1] != digit || p0.Light || p0.Heavy || p0.Kick) inputs.Add(digit * 10 + (p0.Light ? 1 : p0.Heavy ? 2 : p0.Kick ? 3 : 0));
                if (inputs.Count > 14) inputs.RemoveAt(0);
                foreach (var e in match.Events) Show(e);
            }

            for (int i = sparks.Count - 1; i >= 0; i--)
            {
                var s = sparks[i];
                s.age += dt;
                if (s.age > 0.35f) sparks.RemoveAt(i);
                else sparks[i] = s;
            }
            for (int i = banners.Count - 1; i >= 0; i--)
            {
                var b = banners[i];
                b.age += dt;
                if (b.age > 1.6f) banners.RemoveAt(i);
                else banners[i] = b;
            }
            for (int i = 0; i < 2; i++)
            {
                comboTimer[i] -= dt;
                shownHp[i] = Mathf.MoveTowards(shownHp[i], match.F[i].Hp, dt * (shownHp[i] > match.F[i].Hp + 0.5f && match.HitStop == 0 ? 40f : 400f));
                if (shownHp[i] < match.F[i].Hp) shownHp[i] = match.F[i].Hp;
            }
            shake = Mathf.Max(0f, shake - dt * 3f);
            if (match.Over)
            {
                endTimer += dt;
                if (autopilot && endTimer > 3f) NewMatch();
            }
        }

        void Show(FightEvent e)
        {
            switch (e.Kind)
            {
                case "hit":
                    sparks.Add((new Vector2(e.X, e.Y), 0f, new Color(1f, 0.85f, 0.35f), e.Damage >= 9));
                    shake = Mathf.Max(shake, e.Damage >= 9 ? 0.6f : 0.3f);
                    var d = match.F[1 - e.Attacker];
                    if (d.Combo >= 2)
                    {
                        comboShown[e.Attacker] = d.Combo;
                        comboTimer[e.Attacker] = 1.2f;
                    }
                    break;
                case "block":
                    sparks.Add((new Vector2(e.X, e.Y), 0f, new Color(0.5f, 0.8f, 1f), false));
                    break;
                case "ko":
                    banners.Add(("K.O.", 0f));
                    shake = 1f;
                    break;
                case "round":
                    if (match.Wins[0] < 2 && match.Wins[1] < 2) banners.Add(($"Round {match.Round + 1}", -1.2f));
                    if (e.Attacker < 0) banners.Add(("Time", 0f));
                    break;
            }
        }

        // ───────────────────────────── Drawing ─────────────────────────────

        /// <summary> Joint positions of a figure in its own frame: x forward, y up from the feet </summary>
        struct Pose
        {
            public Vector2 Hip, Neck, Head, ElbowF, HandF, ElbowB, HandB, KneeF, FootF, KneeB, FootB;
            public bool Lying;
        }

        static Pose Base(float bob, bool crouch)
        {
            if (crouch)
                return new Pose
                {
                    Hip = new Vector2(-0.05f, 0.58f), Neck = new Vector2(0.12f, 1.02f), Head = new Vector2(0.18f, 1.2f),
                    ElbowF = new Vector2(0.28f, 0.8f), HandF = new Vector2(0.38f, 1.0f), ElbowB = new Vector2(0.12f, 0.75f), HandB = new Vector2(0.26f, 0.95f),
                    KneeF = new Vector2(0.32f, 0.45f), FootF = new Vector2(0.28f, 0f), KneeB = new Vector2(-0.12f, 0.32f), FootB = new Vector2(-0.38f, 0f),
                };
            return new Pose
            {
                Hip = new Vector2(0f, 0.95f + bob), Neck = new Vector2(0.04f, 1.5f + bob), Head = new Vector2(0.07f, 1.69f + bob),
                ElbowF = new Vector2(0.2f, 1.22f + bob), HandF = new Vector2(0.34f, 1.44f + bob), ElbowB = new Vector2(0.05f, 1.2f + bob), HandB = new Vector2(0.2f, 1.38f + bob),
                KneeF = new Vector2(0.2f, 0.5f), FootF = new Vector2(0.26f, 0f), KneeB = new Vector2(-0.12f, 0.5f), FootB = new Vector2(-0.26f, 0f),
            };
        }

        Pose PoseOf(Fighter f)
        {
            float bob = Mathf.Sin(Time.time * 4f + f.X) * 0.02f;
            var p = Base(bob, f.Crouching && f.Act != Act.Jump);
            switch (f.Act)
            {
                case Act.Walk:
                {
                    float ph = f.X * 6f;
                    p.FootF = new Vector2(0.24f + Mathf.Sin(ph) * 0.2f, Mathf.Max(0f, Mathf.Cos(ph)) * 0.12f);
                    p.FootB = new Vector2(-0.24f - Mathf.Sin(ph) * 0.2f, Mathf.Max(0f, -Mathf.Cos(ph)) * 0.12f);
                    p.KneeF = new Vector2(p.FootF.x * 0.6f + 0.08f, 0.5f);
                    p.KneeB = new Vector2(p.FootB.x * 0.6f + 0.08f, 0.5f);
                    break;
                }
                case Act.Jump:
                    p.KneeF = new Vector2(0.3f, 0.75f);
                    p.FootF = new Vector2(0.1f, 0.45f);
                    p.KneeB = new Vector2(0.15f, 0.6f);
                    p.FootB = new Vector2(-0.2f, 0.35f);
                    break;
                case Act.Hitstun:
                    p.Neck += new Vector2(-0.18f, -0.05f);
                    p.Head += new Vector2(-0.26f, -0.06f);
                    p.HandF = new Vector2(-0.05f, 1.15f);
                    p.HandB = new Vector2(-0.3f, 1.25f);
                    break;
                case Act.Blockstun:
                    p.ElbowF += new Vector2(-0.05f, 0.05f);
                    p.HandF = p.Neck + new Vector2(0.18f, 0.0f);
                    p.HandB = p.Neck + new Vector2(0.2f, -0.12f);
                    break;
                case Act.Knockdown:
                case Act.KO:
                    if (!f.Airborne) p.Lying = true;
                    else
                    {
                        p.Neck += new Vector2(-0.4f, -0.3f);
                        p.Head += new Vector2(-0.55f, -0.4f);
                    }
                    break;
                case Act.Attack:
                    Strike(ref p, f);
                    break;
            }
            // Holding back while free shows a guard
            if (f.Free && f.Pad.X == -f.Facing && !f.Airborne)
            {
                p.HandF = p.Neck + new Vector2(0.2f, f.Crouching ? 0.02f : 0.0f);
                p.HandB = p.Neck + new Vector2(0.22f, -0.12f);
            }
            return p;
        }

        static void Strike(ref Pose p, Fighter f)
        {
            var m = f.Move;
            // Extension: winding up over the startup, full while active, easing back during recovery
            float e = f.Frame < m.Startup ? (float)f.Frame / m.Startup : f.Frame < m.Startup + m.Active ? 1f : 1f - (float)(f.Frame - m.Startup - m.Active) / Mathf.Max(1, m.Recovery);
            e = Mathf.Clamp01(e);
            if (m == Move.Jab) p.HandF = Vector2.Lerp(p.HandF, new Vector2(m.Reach - 0.05f, 1.45f), e);
            else if (m == Move.Strong)
            {
                p.Neck += new Vector2(0.12f * e, -0.04f * e);
                p.Head += new Vector2(0.14f * e, -0.04f * e);
                p.ElbowB = Vector2.Lerp(p.ElbowB, new Vector2(0.7f, 1.35f), e);
                p.HandB = Vector2.Lerp(p.HandB, new Vector2(m.Reach - 0.05f, 1.32f), e);
            }
            else if (m == Move.Kick)
            {
                p.KneeF = Vector2.Lerp(p.KneeF, new Vector2(0.55f, 0.8f), e);
                p.FootF = Vector2.Lerp(p.FootF, new Vector2(m.Reach - 0.05f, 0.78f), e);
                p.Neck += new Vector2(-0.12f * e, 0f);
                p.Head += new Vector2(-0.15f * e, 0f);
            }
            else if (m == Move.LowJab) p.HandF = Vector2.Lerp(p.HandF, new Vector2(m.Reach - 0.05f, 0.75f), e);
            else if (m == Move.Sweep)
            {
                p.KneeF = Vector2.Lerp(p.KneeF, new Vector2(0.7f, 0.2f), e);
                p.FootF = Vector2.Lerp(p.FootF, new Vector2(m.Reach - 0.05f, 0.08f), e);
            }
            else if (m == Move.Upper || m == Move.Rising)
            {
                p.ElbowF = Vector2.Lerp(p.ElbowF, new Vector2(0.35f, p.Neck.y + 0.15f), e);
                p.HandF = Vector2.Lerp(p.HandF, new Vector2(0.45f, p.Neck.y + 0.65f), e);
                if (m == Move.Rising)
                {
                    p.KneeF = new Vector2(0.3f, 0.7f);
                    p.FootF = new Vector2(0.15f, 0.35f);
                }
            }
            else if (m == Move.AirKick)
            {
                p.KneeF = Vector2.Lerp(new Vector2(0.3f, 0.75f), new Vector2(0.5f, 0.35f), e);
                p.FootF = Vector2.Lerp(new Vector2(0.1f, 0.45f), new Vector2(m.Reach - 0.1f, 0.05f), e);
                p.KneeB = new Vector2(0.15f, 0.6f);
                p.FootB = new Vector2(-0.2f, 0.35f);
            }
            else if (m.Projectile)
            {
                p.ElbowF = Vector2.Lerp(p.ElbowF, new Vector2(0.4f, 1.2f), e);
                p.HandF = Vector2.Lerp(p.HandF, new Vector2(0.72f, 1.15f), e);
                p.ElbowB = Vector2.Lerp(p.ElbowB, new Vector2(0.35f, 1.1f), e);
                p.HandB = Vector2.Lerp(p.HandB, new Vector2(0.68f, 1.05f), e);
            }
        }

        void Figure(Fighter f, Color skin)
        {
            var p = PoseOf(f);
            var o = new Vector2(f.X, f.Y);
            int s = f.Facing;
            Vector2 W(Vector2 v) => p.Lying ? o + new Vector2(-s * (v.y - 0.15f), 0.12f + v.x * 0.3f) : o + new Vector2(v.x * s, v.y);
            var dark = skin * 0.55f + new Color(0, 0, 0, 1);
            var cloth = new Color(0.16f, 0.16f, 0.2f);
            var belt = Color.Lerp(skin, Color.white, 0.3f);
            if (f.Invulnerable > 0 && f.Act != Act.Attack && (Time.frameCount / 3) % 2 == 0) skin = Color.Lerp(skin, Color.white, 0.5f);
            // Shadow on the floor
            for (int k = 0; k < 3; k++) shapes.FillRect(new Rect(f.X - 0.45f + k * 0.1f, -0.06f - k * 0.015f, 0.9f - k * 0.2f, 0.05f), new Color(0, 0, 0, 0.18f));
            // Back limbs first, darker
            shapes.ThickLine(W(p.Hip), W(p.KneeB), 0.2f, cloth * 0.8f + new Color(0, 0, 0, 1));
            shapes.ThickLine(W(p.KneeB), W(p.FootB), 0.17f, cloth * 0.8f + new Color(0, 0, 0, 1));
            shapes.ThickLine(W(p.Neck + new Vector2(0f, -0.06f)), W(p.ElbowB), 0.15f, dark);
            shapes.ThickLine(W(p.ElbowB), W(p.HandB), 0.13f, dark);
            shapes.Disc(W(p.HandB), 0.09f, dark);
            // Body
            shapes.ThickLine(W(p.Hip), W(p.Neck), 0.36f, skin);
            shapes.ThickLine(W(Vector2.Lerp(p.Hip, p.Neck, 0.05f)), W(Vector2.Lerp(p.Hip, p.Neck, 0.15f)), 0.38f, belt);
            shapes.Disc(W(p.Head), 0.18f, new Color(0.93f, 0.78f, 0.62f));
            shapes.Disc(W(p.Head + new Vector2(-0.04f, 0.06f)), 0.16f, new Color(0.15f, 0.12f, 0.1f));
            shapes.ThickLine(W(p.Head + new Vector2(-0.16f, 0.06f)), W(p.Head + new Vector2(0.14f, 0.06f)), 0.06f, skin); // a headband in the fighter's colour
            shapes.ThickLine(W(p.Hip), W(p.KneeF), 0.22f, cloth);
            shapes.ThickLine(W(p.KneeF), W(p.FootF), 0.19f, cloth);
            shapes.ThickLine(W(p.FootF), W(p.FootF + new Vector2(0.12f, 0f)), 0.09f, new Color(0.93f, 0.78f, 0.62f));
            shapes.ThickLine(W(p.Neck + new Vector2(0.02f, -0.06f)), W(p.ElbowF), 0.16f, skin);
            shapes.ThickLine(W(p.ElbowF), W(p.HandF), 0.14f, skin);
            shapes.Disc(W(p.HandF), 0.1f, new Color(0.93f, 0.78f, 0.62f));
        }

        void Stage()
        {
            // Sky bands, a far skyline, and a rooftop floor
            var top = new Color(0.12f, 0.1f, 0.22f);
            var low = new Color(0.55f, 0.3f, 0.35f);
            // The view is fitted by width, so sky and floor reach well past it above and below
            shapes.FillRect(new Rect(-20f, 4.8f, 40f, 10f), top);
            for (int i = 0; i < 12; i++)
                shapes.FillRect(new Rect(-20f, 0.4f * i, 40f, 0.41f), Color.Lerp(low, top, i / 11f));
            shapes.Disc(new Vector2(3.8f, 2.6f), 0.55f, new Color(1f, 0.78f, 0.55f, 0.85f));
            var rnd = new System.Random(5);
            for (float x = -20f; x < 20f;)
            {
                float w = 0.5f + (float)rnd.NextDouble() * 0.9f, h = 0.8f + (float)rnd.NextDouble() * 1.8f;
                shapes.FillRect(new Rect(x, 0f, w, h), new Color(0.16f, 0.13f, 0.22f));
                for (float wy = 0.25f; wy < h - 0.2f; wy += 0.35f)
                    for (float wx = x + 0.12f; wx < x + w - 0.15f; wx += 0.25f)
                        if (rnd.Next(3) == 0) shapes.FillRect(new Rect(wx, wy, 0.08f, 0.12f), new Color(1f, 0.85f, 0.5f, 0.5f));
                x += w + 0.05f;
            }
            shapes.FillRect(new Rect(-20f, -8f, 40f, 8f), new Color(0.24f, 0.22f, 0.27f));
            shapes.FillRect(new Rect(-20f, -0.06f, 40f, 0.06f), new Color(0.42f, 0.38f, 0.44f));
            for (float x = -20f; x < 20f; x += 1.2f) shapes.Line(new Vector2(x, -0.06f), new Vector2(x * 1.4f, -1.6f), new Color(1f, 1f, 1f, 0.06f));
            foreach (float edge in new[] { -Match.StageHalf - 0.45f, Match.StageHalf + 0.45f })
                shapes.FillRect(new Rect(edge - 0.08f, -0.06f, 0.16f, 0.9f), new Color(0.35f, 0.32f, 0.38f));
        }

        void LateUpdate()
        {
            shapes.Clear();
            if (camera2D != null)
            {
                                var jitter = shake > 0f ? new Vector2(Mathf.Sin(Time.time * 90f), Mathf.Cos(Time.time * 77f)) * shake * 0.05f : Vector2.zero;
                // The camera follows the middle of the two fighters and stops at the ends of the stage
                float half = (Match.MaxGap + 2f) / 2f, mid = (match.F[0].X + match.F[1].X) / 2f;
                float limit = Match.StageHalf + 0.7f - half;
                camX = Mathf.Lerp(camX, Mathf.Clamp(mid, -limit, limit), 1f - Mathf.Exp(-Time.deltaTime * 6f));
                camera2D.View = new Rect(camX - half + jitter.x, -1.4f + jitter.y, half * 2f, 5.6f);
            }
            Stage();
            // The fighter that acted last is drawn on top
            var order = match.F[0].Act == Act.Attack ? new[] { 1, 0 } : new[] { 0, 1 };
            foreach (int i in order) Figure(match.F[i], Skins[i]);
            foreach (var b in match.Bolts)
            {
                var c = Skins[b.Owner];
                float wob = Mathf.Sin(Time.time * 30f) * 0.03f;
                shapes.Disc(new Vector2(b.X - b.Vx * 3f, b.Y), 0.18f, new Color(c.r, c.g, c.b, 0.3f));
                shapes.Disc(new Vector2(b.X, b.Y), 0.24f + wob, new Color(c.r, c.g, c.b, 0.6f));
                shapes.Disc(new Vector2(b.X, b.Y), 0.14f, Color.white);
            }
            foreach (var (at, age, color, big) in sparks)
            {
                float k = age / 0.35f, r = (big ? 0.55f : 0.38f) * (0.4f + k);
                var c = new Color(color.r, color.g, color.b, 1f - k);
                for (int j = 0; j < 8; j++)
                {
                    float a = j * Mathf.PI / 4f + 0.3f;
                    var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    shapes.ThickLine(at + dir * r * 0.4f, at + dir * r, 0.05f, c);
                }
                shapes.Disc(at, 0.12f * (1f - k), c);
            }
            if (showBoxes)
                foreach (var f in match.F)
                {
                    shapes.Rect(new Rect(f.X - Fighter.Width / 2f, f.Y, Fighter.Width, f.Height), new Color(0.3f, 1f, 0.4f));
                    if (f.Act == Act.Attack && f.Move != null && !f.Move.Projectile)
                    {
                        float x0 = f.X + f.Facing * 0.2f, x1 = f.X + f.Facing * f.Move.Reach;
                        var box = new Rect(Mathf.Min(x0, x1), f.Y + f.Move.Low, Mathf.Abs(x1 - x0), f.Move.High - f.Move.Low);
                        if (f.Active) shapes.FillRect(box, new Color(1f, 0.2f, 0.2f, 0.35f));
                        shapes.Rect(box, f.Active ? new Color(1f, 0.25f, 0.25f) : new Color(1f, 0.6f, 0.6f, 0.4f));
                    }
                }
            shapes.Render();
        }

        // ───────────────────────────── GUI ─────────────────────────────

        static readonly string[] Arrows = { "", "↙", "↓", "↘", "←", "•", "→", "↖", "↑", "↗" };
        static readonly string[] Buttons = { "", "L", "H", "K" };

        void OnGUI()
        {
            float sc = PanelGUI.Scale;
            float left0 = PanelGUI.LeftInset + 20f * sc, right0 = Screen.width - PanelGUI.ScreenWidth - 20f * sc;
            float width = (right0 - left0 - 90f * sc) / 2f;
            var name = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, fontSize = Mathf.RoundToInt(17 * sc) };
            name.normal.textColor = Color.white;
            for (int i = 0; i < 2; i++)
            {
                var f = match.F[i];
                float x = i == 0 ? left0 : right0 - width;
                var bar = new Rect(x, 14f * sc, width, 22f * sc);
                GUI.color = new Color(0.08f, 0.08f, 0.1f);
                GUI.DrawTexture(bar, Texture2D.whiteTexture);
                float frac = f.Hp / 100f, ghost = shownHp[i] / 100f;
                var inner = new Rect(bar.x + 2, bar.y + 2, bar.width - 4, bar.height - 4);
                GUI.color = new Color(1f, 0.35f, 0.25f);
                GUI.DrawTexture(i == 0 ? new Rect(inner.xMax - inner.width * ghost, inner.y, inner.width * ghost, inner.height) : new Rect(inner.x, inner.y, inner.width * ghost, inner.height), Texture2D.whiteTexture);
                GUI.color = Color.Lerp(new Color(0.95f, 0.75f, 0.2f), new Color(0.35f, 0.85f, 0.4f), frac);
                GUI.DrawTexture(i == 0 ? new Rect(inner.xMax - inner.width * frac, inner.y, inner.width * frac, inner.height) : new Rect(inner.x, inner.y, inner.width * frac, inner.height), Texture2D.whiteTexture);
                GUI.color = Color.white;
                name.alignment = i == 0 ? TextAnchor.UpperLeft : TextAnchor.UpperRight;
                string who = i == 0 && !autopilot ? $"{f.Name} (you)" : $"{f.Name} (machine)";
                GUI.Label(new Rect(x, bar.yMax + 4f * sc, width, 26f * sc), who, name);
                for (int w = 0; w < 2; w++)
                {
                    float px = i == 0 ? bar.xMax - (w + 1) * 20f * sc : bar.x + w * 20f * sc + 4f * sc;
                    GUI.color = match.Wins[i] > w ? new Color(1f, 0.8f, 0.25f) : new Color(0.25f, 0.25f, 0.3f);
                    GUI.DrawTexture(new Rect(px, bar.yMax + 32f * sc, 14f * sc, 14f * sc), Texture2D.whiteTexture);
                }
                GUI.color = Color.white;
                if (comboTimer[i] > 0f)
                {
                    var combo = new GUIStyle(name) { fontSize = Mathf.RoundToInt(28 * sc), alignment = i == 0 ? TextAnchor.UpperLeft : TextAnchor.UpperRight };
                    combo.normal.textColor = new Color(1f, 0.85f, 0.3f, Mathf.Clamp01(comboTimer[i] * 2f));
                    GUI.Label(new Rect(x, 110f * sc, width, 40f * sc), $"{comboShown[i]} hits", combo);
                }
            }
            var timer = new GUIStyle(name) { fontSize = Mathf.RoundToInt(32 * sc), alignment = TextAnchor.UpperCenter };
            GUI.Label(new Rect((left0 + right0) / 2f - 45f * sc, 6f * sc, 90f * sc, 44f * sc), $"{Mathf.CeilToInt(match.Timer / (float)Match.Fps)}", timer);

            var banner = new GUIStyle(name) { fontSize = Mathf.RoundToInt(64 * sc), alignment = TextAnchor.MiddleCenter };
            foreach (var (text, age) in banners)
                if (age >= 0f)
                {
                    banner.normal.textColor = new Color(1f, 0.9f, 0.6f, Mathf.Clamp01((1.6f - age) * 2f));
                    GUI.Label(new Rect(left0, Screen.height * 0.28f, right0 - left0, 90f * sc), text, banner);
                }
            if (match.Over)
            {
                banner.normal.textColor = new Color(1f, 0.9f, 0.6f);
                GUI.Label(new Rect(left0, Screen.height * 0.28f, right0 - left0, 90f * sc), $"{match.F[match.MatchWinner].Name} wins", banner);
            }

            // Input history of the left fighter, newest on the right
            var hist = new GUIStyle(name) { fontSize = Mathf.RoundToInt(18 * sc), alignment = TextAnchor.MiddleCenter };
            string strip = string.Join(" ", inputs.Select(d => Arrows[d / 10] + Buttons[d % 10]));
            GUI.Label(new Rect(left0, Screen.height - 40f * sc, right0 - left0, 30f * sc), strip, hist);

            PanelGUI.Begin();
            PanelGUI.Title("Brawler", "Frame data, motions and guarding");
            PanelGUI.Header("Controls");
            PanelGUI.Muted("A / D walk, W jump, S crouch. J light, K heavy, L kick (or Z X C with the arrows). Hold away from the opponent to guard: crouch for low attacks, stand for jumping ones.");
            PanelGUI.Muted("↓ ↘ → + punch: bolt (heavy is faster).  → ↓ ↘ + punch: rising strike, untouchable as it starts. A light attack that lands can be cancelled into either, or into a heavy hit.");
            PanelGUI.Header("Last exchange");
            PanelGUI.Value("Frame advantage", match.LastAdvantage == "" ? "–" : match.LastAdvantage);
            PanelGUI.Value("Machine", right.Thought == "" ? "–" : right.Thought);
            showBoxes = PanelGUI.Toggle("Show bodies and hitboxes (B)", showBoxes);
            PanelGUI.Header("Machine opponent");
            skill = PanelGUI.Slider("Skill", skill, 0f, 1f, "0.00");
            reaction = PanelGUI.IntSlider("Reaction (frames)", reaction, 4, 30);
            autopilot = PanelGUI.Toggle("Autopilot: machine against machine (P)", autopilot);
            PanelGUI.Muted("It sees you a few frames late. Most normal attacks start faster than that, so up close it guards ahead of time; jumps and missed moves are slow enough to answer.");
            PanelGUI.Header("Moves (start · active · recover)");
            foreach (var m in new[] { Move.Jab, Move.Strong, Move.Kick, Move.Sweep, Move.Bolt, Move.Rising })
                PanelGUI.Value(m.Name, $"{m.Startup} · {m.Active} · {m.Recovery}  ({m.Height.ToString().ToLower()})");
            if (PanelGUI.Button("New match (Enter)")) NewMatch();
            PanelGUI.End();
        }
    }
}
