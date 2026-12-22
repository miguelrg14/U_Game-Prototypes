// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Prototypes.Shared;

namespace Prototypes.BorrowedTime
{
    /// <summary>
    ///     A climb up a clock tower with a deck of tools. No turns and no energy: every card costs ticks, and the clock on top shows
    ///     who acts before you are done
    /// </summary>
    [DemoScene("BT_BorrowedTime")]
    public class BorrowedTimeDemo : MonoBehaviour
    {
        struct Words
        {
            public Vector2 At, Size;
            public string Text;
            public float Tall;
            public Color Ink;
            public TextAnchor Anchor;
        }

        struct Floating
        {
            public Beat Beat;
            public float Start;
            public bool Heard;
        }

        static readonly string[] LevelNames = { "Easy", "Fair", "Hard" };
        static readonly string[] RelicNames = { "Spare Spring", "Thick Apron", "Oil Can", "Big Pocket", "Bandage", "Magnet", "Flint" };
        static readonly string[] RelicText = { "Start with might 1", "Start with guard 8", "Winding takes 2", "Hands of 6", "Heal 4 after each fight", "They all start 2 later", "Attacks leave burn 1" };
        static readonly Color Brass = new Color(0.8f, 0.62f, 0.32f), Steel = new Color(0.55f, 0.62f, 0.7f), Paper = new Color(0.93f, 0.89f, 0.79f), Ink = new Color(0.2f, 0.16f, 0.14f);
        static readonly Color Red = new Color(0.82f, 0.3f, 0.26f), Blue = new Color(0.3f, 0.56f, 0.8f), Green = new Color(0.42f, 0.68f, 0.38f), Violet = new Color(0.62f, 0.44f, 0.76f), Orange = new Color(0.95f, 0.56f, 0.2f);
        const float CardWide = 1.56f, CardTall = 2.36f, Tick = 0.13f;

        readonly List<Words> words = new List<Words>();
        readonly List<Floating> floats = new List<Floating>();
        readonly List<Vector3> points = new List<Vector3>();
        readonly float[] shownFoe = new float[8], lunge = new float[8], struck = new float[8];
        Climb climb;
        Player player;
        Lab lab;
        ShapeBatch shapes;
        Synth sounds;
        Camera cam;

        int seed = 1, level = 1, held = -1, over = -1, overFoe = -1, tidy, wasClock;
        bool autopilot;
        float pace = 0.6f, wait, shownClock, shownLife, hurt, noteAge = 9f, half = 5f;
        string note = "";
        bool pressed;
        Vector2 mouse;

        void Awake()
        {
            shapes = new ShapeBatch();
            sounds = Sounds.Create(gameObject);
            cam = Camera.main;
            if (cam != null)
            {
                cam.orthographic = true;
                cam.orthographicSize = 5f;
                cam.transform.SetPositionAndRotation(new Vector3(0f, 0f, -10f), Quaternion.identity);
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.075f, 0.07f, 0.085f);
                if (cam.GetComponent<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();
            }
            string[] args = Environment.GetCommandLineArgs();
            autopilot = Array.IndexOf(args, "-btBot") >= 0;
            Enter();
            // For screenshots: play on until some floor or stage
            string Value(string flag)
            {
                int i = Array.IndexOf(args, flag);
                return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
            }
            string stage = Value("-btStage");
            if (Value("-btLab") is string many && int.TryParse(many, out int climbs))
            {
                lab = new Lab(climbs, Climb.Levels[level]);
                while (!lab.Done) lab.Step();
            }
            if (stage == null) return;
            int.TryParse(Value("-btFloor"), out int floor);
            for (int k = 0; k < 4000 && !(climb.Floor >= floor && climb.Stage.ToString() == stage) && climb.Stage != Stage.Lost && climb.Stage != Stage.Won; k++) player.Step(climb);
            if (climb.Stage == Stage.Fight) for (int k = 0; k < 5 && climb.Stage == Stage.Fight; k++) player.Step(climb);
            Catch();
            if (Value("-btHold") is string h && int.TryParse(h, out int card)) held = card;
        }

        void OnDestroy()
        {
            shapes?.Dispose();
            sounds?.Dispose();
        }

        void Enter()
        {
            climb = new Climb(seed, Climb.Levels[level]);
            player = new Player(seed);
            held = -1;
            tidy = 0;
            wait = 0f;
            Catch();
            Say("Choose where to start");
        }

        /// <summary> Shows things as they are, with nothing left to play out </summary>
        void Catch()
        {
            floats.Clear();
            shownLife = climb.Life;
            if (climb.Fight == null) return;
            climb.Fight.Beats.Clear();
            shownLife = climb.Fight.Life;
            shownClock = wasClock = climb.Fight.Clock;
            for (int i = 0; i < climb.Fight.Foes.Length; i++) shownFoe[i] = climb.Fight.Foes[i].Life;
        }

        void Say(string text)
        {
            note = text;
            noteAge = 0f;
        }

        // ───────────────────────────── Update ─────────────────────────────

        bool Settled => climb.Fight == null || shownClock >= climb.Fight.Clock && (floats.Count == 0 || Time.time > floats[floats.Count - 1].Start + 0.15f);

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            noteAge += dt;
            hurt = Mathf.Max(0f, hurt - dt * 2.5f);
            if (LabInput.KeyDown(Key.P)) autopilot = !autopilot;
            if (LabInput.KeyDown(Key.Enter)) Enter();
            if (LabInput.KeyDown(Key.N)) Next();
            pressed = LabInput.LeftDown && !LabInput.MouseOverPanel;
            mouse = cam != null ? (Vector2)cam.ScreenToWorldPoint(LabInput.MousePosition) : Vector2.zero;

            Advance(dt);
            if (lab != null && !lab.Done)
            {
                float until = Time.realtimeSinceStartup + 0.008f;
                while (!lab.Done && Time.realtimeSinceStartup < until) lab.Step();
            }
            if (climb.Stage == Stage.Fight && climb.Fight.Over)
            {
                held = -1;
                if (Settled && (wait += dt) > 0.7f)
                {
                    wait = 0f;
                    bool won = climb.Fight.Won;
                    climb.Settle();
                    sounds.Play(won ? "won" : "lost", 0.7f);
                }
                return;
            }
            if (autopilot)
            {
                if (!Settled || (wait += dt) < pace * (climb.Stage == Stage.Fight ? 1f : 1.8f)) return;
                wait = 0f;
                if (climb.Stage == Stage.Won || climb.Stage == Stage.Lost) Next();
                else if (climb.Stage == Stage.Fight)
                {
                    var (card, target) = player.Choose(climb.Fight);
                    if (card < 0) Wind();
                    else Use(card, target);
                }
                else
                {
                    var before = climb.Stage;
                    player.Step(climb);
                    if (before == Stage.Map) Arrive();
                }
                return;
            }
            if (climb.Stage != Stage.Fight || !Settled) return;
            if (LabInput.KeyDown(Key.Space)) Wind();
            for (int k = 0; k < 9; k++) if (LabInput.KeyDown(Key.Digit1 + k)) Pick(k);
            if (LabInput.RightDown) held = -1;
        }

        void Next()
        {
            seed++;
            Enter();
        }

        void Arrive()
        {
            Catch();
            sounds.Play("wind", 0.4f);
            if (climb.Stage != Stage.Fight) return;
            string who = "";
            foreach (var f in climb.Fight.Foes) who += (who == "" ? "" : " and ") + f.Type.Name;
            Say(who);
        }

        void Pick(int k)
        {
            var f = climb.Fight;
            if (k >= f.Hand.Count) return;
            if (held == k)
            {
                held = -1;
                return;
            }
            int alone = -1, alive = 0;
            for (int i = 0; i < f.Foes.Length; i++) if (f.Foes[i].Alive) { alone = i; alive++; }
            if (!f.Hand[k].Aimed || alive == 1) Use(k, alone);
            else held = k;
        }

        void Use(int card, int target)
        {
            if (!climb.Fight.Play(card, target)) return;
            held = -1;
            sounds.Play("card", 0.5f, 0f, UnityEngine.Random.Range(0.9f, 1.1f));
            Collect();
        }

        void Wind()
        {
            held = -1;
            climb.Fight.Wind();
            sounds.Play("wind", 0.5f);
            Collect();
        }

        /// <summary> What has happened already is played out along the clock </summary>
        void Collect()
        {
            float at = Time.time;
            for (int k = 0; k < climb.Fight.Beats.Count; k++)
            {
                var b = climb.Fight.Beats[k];
                at = Mathf.Max(at + (k > 0 && b.What != "lunge" ? 0.09f : 0f), Time.time + (b.Tick - wasClock) * Tick);
                floats.Add(new Floating { Beat = b, Start = at });
            }
            climb.Fight.Beats.Clear();
            wasClock = climb.Fight.Clock;
        }

        void Advance(float dt)
        {
            for (int i = 0; i < floats.Count; i++)
            {
                var f = floats[i];
                if (Time.time < f.Start || f.Heard) continue;
                f.Heard = true;
                floats[i] = f;
                var b = f.Beat;
                if (b.What == "lunge") lunge[b.Who] = 1f;
                else sounds.Play(b.What == "shield" ? "guard" : b.What == "heal" ? "guard" : b.What, 0.5f, b.Who < 0 ? -0.3f : 0.3f, UnityEngine.Random.Range(0.93f, 1.07f));
                if (b.What == "hit" || b.What == "burn")
                {
                    struck[b.Who] = 1f;
                    shownFoe[b.Who] = Mathf.Max(0f, shownFoe[b.Who] - b.Amount);
                }
                if (b.What == "hurt") { hurt = 1f; shownLife = Mathf.Max(0f, shownLife - b.Amount); }
                if (b.What == "heal") shownLife += b.Amount;
            }
            floats.RemoveAll(f => Time.time > f.Start + 0.9f);
            if (climb.Fight == null || climb.Stage != Stage.Fight) { shownLife = climb.Life; return; }
            int before = Mathf.FloorToInt(shownClock);
            shownClock = Mathf.Min(climb.Fight.Clock, shownClock + dt / Tick);
            if (Mathf.FloorToInt(shownClock) != before) sounds.Play("tick", 0.35f, 0f, before % 2 == 0 ? 1f : 0.85f);
            for (int i = 0; i < lunge.Length; i++)
            {
                lunge[i] = Mathf.Max(0f, lunge[i] - dt * 3.5f);
                struck[i] = Mathf.Max(0f, struck[i] - dt * 4f);
            }
        }

        // ───────────────────────────── Shapes ─────────────────────────────

        void LateUpdate()
        {
            if (cam == null) return;
            cam.ResetProjectionMatrix();
            var m = cam.projectionMatrix;
            m.m03 = (PanelGUI.LeftInset - PanelGUI.ScreenWidth) / Screen.width;
            cam.projectionMatrix = m;
            half = 5f * cam.aspect * PanelGUI.FreeScreenFraction;
            shapes.Clear();
            words.Clear();
            over = overFoe = -1;
            Tower();
            switch (climb.Stage)
            {
                case Stage.Map: Map(); break;
                case Stage.Fight: Battle(); break;
                case Stage.Cards: Offer(); break;
                case Stage.Relic: Gifts(); break;
                case Stage.Workshop: Workshop(); break;
                default: End(); break;
            }
            shapes.Render();
        }

        /// <summary> Big wheels turning behind everything; they go as fast as the clock does </summary>
        void Tower()
        {
            float turn = climb.Stage == Stage.Fight ? shownClock * 7f : Time.time * 4f;
            Gear(new Vector2(-3.6f, 1.2f), 3.1f, 28, turn, new Color(0.105f, 0.098f, 0.115f));
            Gear(new Vector2(1.3f, 3f), 1.9f, 17, -turn * 28f / 17f + 5f, new Color(0.12f, 0.108f, 0.12f));
            Gear(new Vector2(4.2f, -0.6f), 2.6f, 23, turn * 28f / 23f, new Color(0.1f, 0.095f, 0.112f));
        }

        void Gear(Vector2 at, float radius, int teeth, float degrees, Color c, float hole = 0.3f)
        {
            points.Clear();
            float deep = Mathf.Min(0.18f * radius, 5f * radius / teeth * 0.5f);
            for (int k = 0; k < teeth; k++)
                for (int j = 0; j < 4; j++)
                {
                    float a = (k + (j == 0 ? 0f : j == 1 ? 0.14f : j == 2 ? 0.42f : 0.56f)) / teeth * 2f * Mathf.PI + degrees * Mathf.Deg2Rad, r = j == 1 || j == 2 ? radius : radius - deep;
                    points.Add(at + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r);
                }
            shapes.StarPolygon(at, points, c);
            if (hole <= 0f) return;
            var dark = Color.Lerp(c, new Color(0.075f, 0.07f, 0.085f), 0.65f);
            shapes.Disc(at, radius * hole, dark, 28);
            for (int k = 0; k < 5; k++)
            {
                float a = k / 5f * 2f * Mathf.PI + degrees * Mathf.Deg2Rad;
                shapes.Disc(at + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius * 0.57f, radius * 0.13f, dark, 16);
            }
        }

        void Box(Vector2 at, Vector2 size, Color c) => shapes.FillRect(new Rect(at - size / 2f, size), c);

        /// <summary> A rectangle with round corners </summary>
        void Plate(Vector2 at, Vector2 size, float r, Color c)
        {
            points.Clear();
            for (int q = 0; q < 4; q++)
                for (int k = 0; k <= 5; k++)
                {
                    float a = (q + k / 5f) * Mathf.PI / 2f;
                    var corner = new Vector2(q == 0 || q == 3 ? 1f : -1f, q < 2 ? 1f : -1f);
                    points.Add(at + Vector2.Scale(corner, size / 2f - Vector2.one * r) + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r);
                }
            shapes.ConvexPolygon(points, c);
        }

        void Poly(Color c, Vector2 at, float s, params float[] xy)
        {
            points.Clear();
            for (int k = 0; k < xy.Length; k += 2) points.Add(at + new Vector2(xy[k], xy[k + 1]) * s);
            shapes.ConvexPolygon(points, c);
        }

        void Say(Vector2 at, float wide, float high, string text, float tall, Color ink, TextAnchor anchor = TextAnchor.MiddleCenter) =>
            words.Add(new Words { At = at, Size = new Vector2(wide, high), Text = text, Tall = tall, Ink = ink, Anchor = anchor });

        bool Over(Vector2 at, Vector2 size) => Mathf.Abs(mouse.x - at.x) < size.x / 2f && Mathf.Abs(mouse.y - at.y) < size.y / 2f && !LabInput.MouseOverPanel;

        bool Press(Vector2 at, Vector2 size, string text, Color c, bool on = true)
        {
            bool hot = on && !autopilot && Over(at, size);
            Plate(at, size + Vector2.one * 0.06f, 0.12f, hot ? Color.white : Color.Lerp(c, Color.black, 0.5f));
            Plate(at, size, 0.1f, on ? hot ? Color.Lerp(c, Color.white, 0.2f) : c : new Color(0.2f, 0.2f, 0.22f));
            Say(at, size.x, size.y, text, 0.2f, on ? Color.white : new Color(0.5f, 0.5f, 0.52f));
            return hot && pressed;
        }

        // ───────────────────────────── Cards ─────────────────────────────

        static Color Tint(Card c) => c.Junk ? new Color(0.4f, 0.38f, 0.36f) : c.Burn > 0 ? Orange : c.Attack ? Red : c.Delay > 0 || c.Draw > 0 && c.Guard == 0 ? Violet : c.Guard > 0 ? Blue : Green;

        void Draw(Card c, Vector2 at, float s, bool lit, string text = null)
        {
            var size = new Vector2(CardWide, CardTall) * s;
            var tint = Tint(c);
            Plate(at + new Vector2(0.04f, -0.05f) * s, size + Vector2.one * 0.04f, 0.13f * s, new Color(0f, 0f, 0f, 0.4f));
            Plate(at, size, 0.12f * s, lit ? new Color(1f, 0.86f, 0.45f) : Color.Lerp(tint, Color.black, 0.45f));
            Plate(at, size - Vector2.one * 0.08f * s, 0.09f * s, Paper);
            Box(at + new Vector2(0f, 0.36f * s), new Vector2(1.36f, 0.94f) * s, Color.Lerp(tint, Color.black, 0.35f));
            Gear(at + new Vector2(0.34f, 0.2f) * s, 0.3f * s, 11, Time.time * 14f, Color.Lerp(tint, Color.black, 0.2f), 0f);
            Art(c, at + new Vector2(0f, 0.36f * s), s);
            // What it costs, on a clock face with that many marks lit
            var dial = at + new Vector2(-0.57f, 0.97f) * s;
            shapes.Disc(dial, 0.25f * s, Ink, 24);
            shapes.Disc(dial, 0.215f * s, new Color(0.97f, 0.88f, 0.6f), 24);
            for (int k = 0; k < c.Cost; k++)
            {
                float a = Mathf.PI / 2f - k * Mathf.PI / 4f;
                shapes.Disc(dial + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.165f * s, 0.03f * s, Red, 8);
            }
            Say(dial, 0.4f * s, 0.4f * s, c.Cost.ToString(), 0.21f * s, Ink);
            Say(at + new Vector2(0.19f, 0.98f) * s, 1.12f * s, 0.3f * s, c.Name, (c.Name.Length > 11 ? 0.118f : c.Name.Length > 8 ? 0.142f : 0.17f) * s, Ink);
            Say(at + new Vector2(0f, -0.61f) * s, 1.44f * s, 0.95f * s, text ?? c.Text, (c.Text.Length > 34 ? 0.15f : 0.18f) * s, Ink);
        }

        void Art(Card c, Vector2 at, float s)
        {
            var light = new Color(0.97f, 0.93f, 0.84f);
            if (c.Junk)
            {
                for (int k = 0; k < 9; k++) shapes.Disc(at + new Vector2(Mathf.Sin(k * 2.4f), Mathf.Cos(k * 3.7f)) * 0.3f * s, (0.05f + 0.015f * (k % 3)) * s, new Color(0.7f, 0.66f, 0.6f), 8);
                return;
            }
            if (c.Burn > 0)
            {
                Poly(Orange, at, s, 0f, 0.4f, 0.2f, 0.08f, 0.22f, -0.16f, 0.1f, -0.34f, -0.1f, -0.34f, -0.22f, -0.16f, -0.16f, 0.06f);
                Poly(new Color(1f, 0.85f, 0.4f), at, s, 0.02f, 0.12f, 0.11f, -0.1f, 0.07f, -0.3f, -0.07f, -0.3f, -0.11f, -0.12f);
            }
            else if (c.Rust > 0 && c.Damage == 0)
            {
                Poly(new Color(0.6f, 0.85f, 0.4f), at, s, 0f, 0.38f, 0.17f, 0.02f, -0.17f, 0.02f);
                shapes.Disc(at + new Vector2(0f, -0.1f) * s, 0.21f * s, new Color(0.6f, 0.85f, 0.4f), 20);
            }
            else if (c.Attack)
            {
                // As many hammers as blows
                for (int k = 0; k < Mathf.Min(c.Hits, 2); k++)
                {
                    var p = at + new Vector2(c.Hits > 1 ? -0.2f + 0.4f * k : 0f, 0f) * s;
                    float big = c.Cost >= 4 ? 1.35f : c.Cost == 0 ? 0.75f : 1f;
                    Poly(new Color(0.75f, 0.55f, 0.34f), p, s * big, -0.24f, -0.33f, -0.17f, -0.37f, 0.1f, 0.12f, 0.03f, 0.16f);
                    Poly(light, p, s * big, -0.16f, 0.19f, 0.22f, -0.02f, 0.31f, 0.13f, -0.07f, 0.35f);
                }
                if (c.All) for (int k = -1; k <= 1; k++) Poly(new Color(1f, 0.9f, 0.6f, 0.7f), at + new Vector2(0.42f * k, -0.34f) * s, s, -0.12f, 0f, 0.12f, 0f, 0f, 0.1f);
            }
            else if (c.Delay > 0)
            {
                Poly(light, at, s, -0.2f, 0.34f, 0.2f, 0.34f, 0f, 0f);
                Poly(light, at, s, -0.2f, -0.34f, 0.2f, -0.34f, 0f, 0f);
                Poly(Brass, at, s, -0.13f, -0.3f, 0.13f, -0.3f, 0f, -0.08f);
                Box(at + new Vector2(0f, 0.36f) * s, new Vector2(0.5f, 0.06f) * s, Brass);
                Box(at - new Vector2(0f, 0.36f) * s, new Vector2(0.5f, 0.06f) * s, Brass);
            }
            else if (c.Draw > 0 && c.Guard == 0)
                for (int k = 0; k < 3; k++) Plate(at + new Vector2(-0.14f + 0.14f * k, 0.06f - 0.06f * k) * s, new Vector2(0.36f, 0.5f) * s, 0.04f * s, k == 2 ? light : new Color(0.7f - 0.1f * k, 0.72f, 0.85f));
            if (c.Guard > 0)
            {
                var p = at + new Vector2(c.Attack ? 0.38f : 0f, c.Attack ? -0.14f : 0f) * s;
                float k = s * (c.Attack ? 0.6f : 1f);
                Poly(light, p, k, -0.28f, 0.32f, 0.28f, 0.32f, 0.28f, 0f, 0f, -0.38f, -0.28f, 0f);
                Poly(Blue, p, k, -0.21f, 0.25f, 0.21f, 0.25f, 0.21f, 0f, 0f, -0.28f, -0.21f, 0f);
            }
            if (c.Might > 0) for (int k = 0; k < 5; k++) Poly(k % 2 == 0 ? light : Brass, at + new Vector2(0f, -0.3f + 0.14f * k) * s, s, -0.22f, 0f, 0.22f, 0.09f, 0.22f, 0.17f, -0.22f, 0.08f);
            if (c.Heal > 0)
            {
                Box(at, new Vector2(0.5f, 0.17f) * s, light);
                Box(at, new Vector2(0.17f, 0.5f) * s, light);
            }
        }

        // ───────────────────────────── The fight ─────────────────────────────

        Vector2 Place(int i)
        {
            int n = climb.Fight.Foes.Length;
            return new Vector2(n == 1 ? 1.9f : Mathf.Lerp(n > 3 ? -1.3f : -0.2f, half - 1.1f, i / (n - 1f)), 0.75f);
        }

        void Battle()
        {
            var f = climb.Fight;
            bool mine = !autopilot && Settled && !f.Over;
            // Hand
            int n = f.Hand.Count;
            float step = Mathf.Min(CardWide + 0.1f, (2f * half - 0.3f) / Mathf.Max(1, n)), s = Mathf.Min(1f, step / (CardWide + 0.06f));
            for (int k = 0; k < n && mine; k++)
                if (Over(new Vector2((k - (n - 1) / 2f) * step, -3.45f), new Vector2(step, CardTall * s))) over = k;
            for (int i = 0; i < f.Foes.Length && mine; i++)
                if (f.Foes[i].Alive && Over(Place(i), new Vector2(1.7f, 2.4f))) overFoe = i;
            int shown = held >= 0 ? held : over;
            var card = shown >= 0 && shown < n ? f.Hand[shown] : null;
            bool onWind = false;

            var button = new Vector2(half - 0.95f, -1.75f);
            if (mine) onWind = Over(button, new Vector2(1.7f, 0.5f));
            Clock(f, card != null ? card.Cost : onWind ? f.WindCost : 0);
            Maker(f);
            for (int i = 0; i < f.Foes.Length; i++) if (f.Foes[i].Alive || shownFoe[i] > 0f || struck[i] > 0f) Draw(f, i, card);

            for (int k = 0; k < n; k++)
            {
                var at = new Vector2((k - (n - 1) / 2f) * step, -3.45f + (k == shown ? 0.22f : 0f));
                Draw(f.Hand[k], at, s, k == held);
                if (k == over && pressed) { Pick(k); return; }
            }
            if (Press(button, new Vector2(1.7f, 0.46f), $"Wind, {f.WindCost} (Space)", new Color(0.45f, 0.35f, 0.2f), !f.Over) && mine) { Wind(); return; }
            Say(new Vector2(-half + 1.3f, -1.75f), 2.4f, 0.3f, $"Pile {f.Pile.Count}  ·  Used {f.Discard.Count}", 0.17f, new Color(0.65f, 0.62f, 0.58f));
            if (n == 0 && !f.Over && Settled) Say(new Vector2(0f, -3.4f), 6f, 0.4f, "Nothing left in the hand: wind", 0.24f, new Color(0.7f, 0.67f, 0.62f));
            if (held >= 0) Say(new Vector2(0f, -1.75f), 4f, 0.4f, "At whom?", 0.24f, new Color(1f, 0.86f, 0.45f));
            if (held >= 0 && overFoe >= 0 && pressed) { Use(held, overFoe); return; }

            foreach (var b in floats)
            {
                float a = (Time.time - b.Start) / 0.9f;
                if (a < 0f || b.Beat.What == "lunge") continue;
                var at = (b.Beat.Who < 0 ? new Vector2(-half + 1.2f, 1.6f) : Place(b.Beat.Who) + new Vector2(0.3f, 0.7f)) + new Vector2(0.25f * Mathf.Sin(b.Start * 40f), 0.8f * a);
                string t = b.Beat.What switch
                {
                    "hit" or "hurt" => b.Beat.Amount == 0 ? "held" : $"−{b.Beat.Amount}", "burn" => $"−{b.Beat.Amount}", "held" => "held", "guard" or "shield" => $"+{b.Beat.Amount}",
                    "heal" => $"+{b.Beat.Amount}", "delay" => $"+{b.Beat.Amount} ticks", "junk" => "grit", _ => b.Beat.What,
                };
                var ink = b.Beat.What == "burn" ? Orange : b.Beat.What == "hit" ? new Color(1f, 0.9f, 0.6f) : b.Beat.What == "hurt" ? new Color(1f, 0.4f, 0.35f) : b.Beat.What == "heal" ? Green : b.Beat.What == "delay" ? new Color(0.8f, 0.65f, 1f) : new Color(0.6f, 0.82f, 1f);
                ink.a = Mathf.Clamp01(3f * (1f - a));
                Say(at, 2f, 0.5f, t, b.Beat.What == "hit" || b.Beat.What == "hurt" ? 0.4f : 0.28f, ink);
            }
        }

        /// <summary> The next sixteen ticks, with whoever acts in each, and how far the card in hand would take the clock </summary>
        void Clock(Fight f, int cost)
        {
            const int span = 16;
            float left = -half + 0.5f, wide = 2f * half - 1f, y = 3.55f, each = wide / span;
            Plate(new Vector2(0f, y), new Vector2(wide + 0.5f, 0.5f), 0.14f, new Color(0.17f, 0.155f, 0.17f));
            float now = shownClock;
            if (cost > 0) shapes.FillRect(new Rect(left, y - 0.21f, cost * each, 0.42f), new Color(1f, 0.8f, 0.35f, 0.3f));
            for (int t = Mathf.CeilToInt(now); t <= now + span; t++)
            {
                float x = left + (t - now) * each;
                bool pulse = t % Fight.Pulse == 0;
                Box(new Vector2(x, y), new Vector2(pulse ? 0.035f : 0.018f, pulse ? 0.36f : 0.2f), pulse ? new Color(0.62f, 0.5f, 0.34f) : new Color(0.4f, 0.37f, 0.36f));
            }
            // Those who act on the same tick go one under the other
            for (int i = 0; i < f.Foes.Length; i++)
            {
                var e = f.Foes[i];
                if (!e.Alive) continue;
                float gap = e.Next - now;
                if (gap > span) continue;
                int row = 0;
                for (int j = 0; j < i; j++) if (f.Foes[j].Alive && f.Foes[j].Next == e.Next) row++;
                bool comes = cost > 0 && e.Next <= f.Clock + cost;
                var at = new Vector2(left + Mathf.Max(0f, gap) * each, y - 0.5f - 0.5f * row);
                var c = e.Move.Damage > 0 ? Red : e.Move.Guard > 0 ? Blue : Violet;
                Poly(comes ? new Color(1f, 0.85f, 0.4f) : c, at, 1f, -0.09f, 0.2f, 0.09f, 0.2f, 0f, 0.34f);
                Plate(at, new Vector2(0.62f, 0.42f), 0.1f, comes ? new Color(1f, 0.85f, 0.4f) : Color.Lerp(c, Color.black, 0.4f));
                Plate(at, new Vector2(0.56f, 0.36f), 0.08f, c);
                Say(at, 0.7f, 0.4f, e.Move.Damage > 0 ? e.Move.Hits > 1 ? $"{e.Move.Damage + e.Might}×{e.Move.Hits}" : (e.Move.Damage + e.Might).ToString() : e.Move.Text, e.Move.Damage > 0 ? 0.2f : 0.145f, Color.white);
                if (f.Foes.Length > 1) Say(at + new Vector2(0f, -0.29f), 0.7f, 0.2f, (i + 1).ToString(), 0.13f, new Color(0.75f, 0.72f, 0.68f));
            }
            Box(new Vector2(left, y), new Vector2(0.06f, 0.56f), new Color(1f, 0.9f, 0.6f));
        }

        void Bar(Vector2 at, float wide, float part, float loss, Color c, string text)
        {
            Plate(at, new Vector2(wide + 0.06f, 0.26f), 0.06f, new Color(0.03f, 0.03f, 0.04f));
            float x = at.x - wide / 2f;
            part = Mathf.Clamp01(part);
            loss = Mathf.Clamp(loss, 0f, part);
            shapes.FillRect(new Rect(x, at.y - 0.1f, wide * (part - loss), 0.2f), c);
            if (loss > 0f) shapes.FillRect(new Rect(x + wide * (part - loss), at.y - 0.1f, wide * loss, 0.2f), new Color(1f, 0.92f, 0.65f, 0.55f + 0.35f * Mathf.Sin(Time.time * 8f)));
            Say(at, wide, 0.3f, text, 0.155f, Color.white);
        }

        /// <summary> The clockmaker: an apron, a hat and a lamp </summary>
        void Maker(Fight f)
        {
            var at = new Vector2(-half + 1.2f - 0.12f * hurt * Mathf.Sin(Time.time * 60f), 0.55f + 0.02f * Mathf.Sin(Time.time * 2f));
            var coat = Color.Lerp(new Color(0.28f, 0.38f, 0.46f), Red, hurt * 0.7f);
            shapes.Disc(at + new Vector2(0.62f, 0.02f), 0.6f, new Color(1f, 0.8f, 0.4f, 0.1f), 28);
            shapes.Disc(at + new Vector2(0.62f, 0.02f), 0.34f, new Color(1f, 0.8f, 0.4f, 0.14f), 28);
            Poly(new Color(0f, 0f, 0f, 0.3f), at, 1f, -0.7f, -0.9f, 0.7f, -0.9f, 0.55f, -0.98f, -0.55f, -0.98f);
            Box(at + new Vector2(-0.17f, -0.75f), new Vector2(0.2f, 0.34f), new Color(0.2f, 0.2f, 0.24f));
            Box(at + new Vector2(0.17f, -0.75f), new Vector2(0.2f, 0.34f), new Color(0.2f, 0.2f, 0.24f));
            Poly(coat, at, 1f, -0.42f, -0.62f, 0.42f, -0.62f, 0.3f, 0.28f, -0.3f, 0.28f);
            Poly(new Color(0.62f, 0.45f, 0.28f), at, 1f, -0.26f, -0.6f, 0.26f, -0.6f, 0.18f, 0.12f, -0.18f, 0.12f);
            Poly(coat * 0.85f, at, 1f, 0.2f, 0.2f, 0.32f, 0.12f, 0.64f, 0.2f, 0.62f, 0.32f);
            shapes.Disc(at + new Vector2(0f, 0.5f), 0.27f, new Color(0.9f, 0.72f, 0.58f), 24);
            Box(at + new Vector2(0f, 0.66f), new Vector2(0.78f, 0.09f), new Color(0.3f, 0.2f, 0.16f));
            Box(at + new Vector2(0f, 0.84f), new Vector2(0.46f, 0.3f), new Color(0.36f, 0.24f, 0.18f));
            shapes.Disc(at + new Vector2(0.12f, 0.5f), 0.1f, Brass, 16);
            shapes.Disc(at + new Vector2(0.12f, 0.5f), 0.07f, new Color(0.75f, 0.9f, 1f), 16);
            Box(at + new Vector2(0.62f, 0.02f), new Vector2(0.18f, 0.26f), Brass);
            Box(at + new Vector2(0.62f, 0.02f), new Vector2(0.12f, 0.18f), new Color(1f, 0.92f, 0.6f));
            if (f.Guard > 0)
            {
                var g = at + new Vector2(-0.62f, -0.1f);
                Poly(new Color(0.85f, 0.93f, 1f), g, 0.95f, -0.3f, 0.34f, 0.3f, 0.34f, 0.3f, 0f, 0f, -0.4f, -0.3f, 0f);
                Poly(Blue, g, 0.95f, -0.23f, 0.27f, 0.23f, 0.27f, 0.23f, 0f, 0f, -0.3f, -0.23f, 0f);
                Say(g + new Vector2(0f, 0.05f), 0.6f, 0.4f, f.Guard.ToString(), 0.24f, Color.white);
            }
            Bar(new Vector2(-half + 1.2f, -0.72f), 1.9f, shownLife / f.Most, 0f, Red, $"{shownLife:0} / {f.Most}");
            Say(new Vector2(-half + 1.2f, -1.03f), 2.4f, 0.26f, Signs(f.Might, f.Rust, 0), 0.155f, new Color(0.85f, 0.8f, 0.7f));
        }

        static string Signs(int might, int rust, int burn)
        {
            string s = "";
            if (might > 0) s += $"might {might}  ";
            if (rust > 0) s += $"rust {rust}  ";
            if (burn > 0) s += $"burn {burn}";
            return s.Trim();
        }

        void Draw(Fight f, int i, Card card)
        {
            var e = f.Foes[i];
            var home = Place(i);
            bool aimed = card != null && e.Alive && (card.All || !card.Aimed ? card.All : held >= 0 ? overFoe == i : f.Foes.Length == 1);
            float t = Time.time + i * 1.7f, shake = struck[i];
            var at = home + new Vector2(-0.7f * Mathf.Sin(lunge[i] * Mathf.PI) + 0.06f * shake * Mathf.Sin(t * 70f), 0.03f * Mathf.Sin(t * 2.2f));
            float gone = e.Alive ? 0f : 1f - shake;
            Color C(Color c)
            {
                c = Color.Lerp(c, Color.white, 0.6f * shake);
                c.a *= 1f - gone;
                return c;
            }
            float turn = shownClock * 24f + t * 6f;
            if (held >= 0 && e.Alive) Plate(home + new Vector2(0f, -0.05f), new Vector2(1.75f, 2.3f), 0.2f, new Color(1f, 0.85f, 0.45f, overFoe == i ? 0.22f : 0.07f));
            Poly(new Color(0f, 0f, 0f, 0.3f * (1f - gone)), home, 1f, -0.75f, -0.85f, 0.75f, -0.85f, 0.6f, -0.94f, -0.6f, -0.94f);
            var eye = C(new Color(1f, 0.85f, 0.4f));
            var dark = C(new Color(0.16f, 0.15f, 0.18f));
            switch (e.Kind)
            {
                case Foe.Rat:
                    for (int k = 0; k < 5; k++) shapes.Disc(at + new Vector2(0.55f + 0.11f * k, -0.5f + 0.06f * Mathf.Sin(t * 5f + k)), 0.045f, C(Brass * 0.8f), 8);
                    Gear(at + new Vector2(0.18f, -0.4f), 0.42f, 12, turn, C(Brass));
                    Poly(C(new Color(0.5f, 0.45f, 0.45f)), at, 1f, -0.72f, -0.52f, -0.2f, -0.74f, 0.05f, -0.4f, -0.2f, -0.16f, -0.42f, -0.24f);
                    shapes.Disc(at + new Vector2(-0.22f, -0.12f), 0.13f, C(new Color(0.62f, 0.52f, 0.52f)), 16);
                    shapes.Disc(at + new Vector2(-0.4f, -0.42f), 0.055f, eye, 12);
                    break;
                case Foe.Sentry:
                    Box(at + new Vector2(-0.22f, -0.68f), new Vector2(0.2f, 0.36f), dark);
                    Box(at + new Vector2(0.22f, -0.68f), new Vector2(0.2f, 0.36f), dark);
                    Plate(at + new Vector2(0f, -0.14f), new Vector2(0.86f, 0.8f), 0.12f, C(Steel));
                    Gear(at + new Vector2(0f, -0.14f), 0.26f, 9, turn, C(Brass));
                    Plate(at + new Vector2(0f, 0.46f), new Vector2(0.56f, 0.38f), 0.1f, C(Steel * 0.85f));
                    Box(at + new Vector2(-0.04f, 0.46f), new Vector2(0.4f, 0.09f), dark);
                    shapes.Disc(at + new Vector2(-0.1f + 0.1f * Mathf.Sin(t * 1.5f), 0.46f), 0.045f, eye, 10);
                    Poly(C(new Color(0.8f, 0.84f, 0.88f)), at + new Vector2(-0.6f, 0.05f), 1f, -0.05f, -0.75f, 0.05f, -0.75f, 0.05f, 0.7f, 0f, 0.88f, -0.05f, 0.7f);
                    break;
                case Foe.Moth:
                {
                    float flap = 0.75f + 0.25f * Mathf.Sin(t * 14f);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Poly(C(new Color(0.66f, 0.58f, 0.44f)), at, 1f, 0f, 0.1f, side * 0.8f * flap, 0.62f, side * 0.88f * flap, 0.1f, side * 0.3f * flap, -0.12f);
                        Poly(C(new Color(0.52f, 0.44f, 0.36f)), at, 1f, 0f, 0f, side * 0.6f * flap, -0.1f, side * 0.45f * flap, -0.55f, 0f, -0.2f);
                        Gear(at + new Vector2(side * 0.52f * flap, 0.26f), 0.13f, 8, turn * 2f * side, C(Brass), 0f);
                    }
                    Poly(C(new Color(0.34f, 0.3f, 0.3f)), at, 1f, -0.1f, 0.22f, 0.1f, 0.22f, 0.08f, -0.5f, 0f, -0.62f, -0.08f, -0.5f);
                    shapes.Disc(at + new Vector2(0f, 0.3f), 0.14f, C(new Color(0.42f, 0.36f, 0.34f)), 16);
                    shapes.Disc(at + new Vector2(-0.06f, 0.32f), 0.04f, eye, 8);
                    shapes.Disc(at + new Vector2(0.06f, 0.32f), 0.04f, eye, 8);
                    break;
                }
                case Foe.Stoker:
                    Plate(at + new Vector2(0f, -0.25f), new Vector2(1.06f, 1.16f), 0.3f, C(new Color(0.34f, 0.32f, 0.36f)));
                    Box(at + new Vector2(0.3f, 0.56f), new Vector2(0.2f, 0.5f), C(new Color(0.28f, 0.26f, 0.3f)));
                    for (int k = 0; k < 4; k++)
                    {
                        float a = Mathf.Repeat(t * 0.5f + k * 0.25f, 1f);
                        shapes.Disc(at + new Vector2(0.3f + 0.15f * a, 0.85f + 0.55f * a), 0.07f + 0.13f * a, C(new Color(0.6f, 0.58f, 0.6f, 0.4f * (1f - a))), 14);
                    }
                    Plate(at + new Vector2(0f, -0.38f), new Vector2(0.66f, 0.42f), 0.12f, dark);
                    for (int k = 0; k < 4; k++) Poly(C(k % 2 == 0 ? Orange : new Color(1f, 0.8f, 0.35f)), at + new Vector2(-0.22f + 0.15f * k, -0.56f), 1f, -0.09f, 0f, 0.09f, 0f, 0f, 0.2f + 0.1f * Mathf.Sin(t * 11f + k * 2f));
                    shapes.Disc(at + new Vector2(-0.22f, 0.06f), 0.09f, eye, 14);
                    shapes.Disc(at + new Vector2(0.14f, 0.06f), 0.09f, eye, 14);
                    break;
                case Foe.Crab:
                    for (int k = 0; k < 6; k++)
                    {
                        float side = k < 3 ? -1f : 1f;
                        Poly(C(new Color(0.46f, 0.27f, 0.2f)), at + new Vector2(side * (0.3f + 0.14f * (k % 3)), -0.6f), 1f, -0.05f, 0.2f, 0.05f, 0.2f, side * 0.16f, -0.24f + 0.04f * Mathf.Sin(t * 6f + k));
                    }
                    Poly(C(new Color(0.7f, 0.38f, 0.24f)), at, 1f, -0.72f, -0.45f, 0.72f, -0.45f, 0.5f, 0f, 0.2f, 0.18f, -0.2f, 0.18f, -0.5f, 0f);
                    Gear(at + new Vector2(0.1f, -0.2f), 0.24f, 10, turn, C(new Color(0.56f, 0.3f, 0.2f)));
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Gear(at + new Vector2(side * 0.8f, 0.12f + 0.05f * Mathf.Sin(t * 3f + side)), 0.24f, 7, -turn * side, C(new Color(0.8f, 0.46f, 0.3f)));
                        shapes.Disc(at + new Vector2(-0.12f + side * 0.12f, 0.3f), 0.07f, eye, 10);
                    }
                    break;
                case Foe.Pendulum:
                {
                    float swing = 0.55f * Mathf.Sin(shownClock * Mathf.PI / 4f + Time.time * 1.2f);
                    Plate(at + new Vector2(0f, 0.05f), new Vector2(1.2f, 1.86f), 0.12f, C(new Color(0.36f, 0.24f, 0.18f)));
                    Plate(at + new Vector2(0f, -0.25f), new Vector2(0.92f, 1.06f), 0.06f, dark);
                    Vector2 top = at + new Vector2(0f, 0.3f), bob = top + new Vector2(Mathf.Sin(swing), -Mathf.Cos(swing)) * 0.85f;
                    shapes.ThickLine(top, bob, 0.05f, C(Brass));
                    shapes.Disc(bob, 0.2f, C(Brass), 24);
                    shapes.Disc(at + new Vector2(0f, 0.6f), 0.36f, C(Paper), 32);
                    for (int side = -1; side <= 1; side += 2) shapes.Disc(at + new Vector2(side * 0.13f, 0.66f), 0.06f, C(Red), 12);
                    shapes.ThickLine(at + new Vector2(-0.15f, 0.46f), at + new Vector2(0.15f, 0.5f), 0.04f, dark);
                    Poly(C(new Color(0.46f, 0.31f, 0.22f)), at, 1f, -0.72f, 0.96f, 0.72f, 0.96f, 0f, 1.28f);
                    break;
                }
                case Foe.Bell:
                {
                    float a = 0.12f * Mathf.Sin(t * 4f);
                    shapes.Disc(at + new Vector2(a * 2f, -0.66f), 0.14f, C(new Color(0.5f, 0.38f, 0.24f)), 16);
                    Poly(C(Brass), at, 1f, -0.66f, -0.58f, 0.66f, -0.58f, 0.44f, -0.2f, 0.36f, 0.3f, 0.16f, 0.52f, -0.16f, 0.52f, -0.36f, 0.3f, -0.44f, -0.2f);
                    Box(at + new Vector2(0f, -0.5f), new Vector2(1.16f, 0.09f), C(Brass * 0.7f));
                    shapes.Disc(at + new Vector2(0f, 0.6f), 0.13f, C(Brass * 0.8f), 16);
                    shapes.Disc(at + new Vector2(-0.16f, 0.06f), 0.09f, dark, 14);
                    shapes.Disc(at + new Vector2(0.16f, 0.06f), 0.09f, dark, 14);
                    shapes.Disc(at + new Vector2(-0.18f, 0.06f), 0.04f, eye, 10);
                    shapes.Disc(at + new Vector2(0.14f, 0.06f), 0.04f, eye, 10);
                    break;
                }
                default:
                {
                    Gear(at + new Vector2(0.85f, 0.45f), 0.52f, 14, -turn * 1.5f, C(Steel * 0.8f));
                    Gear(at + new Vector2(-0.9f, -0.3f), 0.46f, 12, -turn * 1.7f + 9f, C(Steel * 0.7f));
                    Gear(at + new Vector2(0f, 0.12f), 1.02f, 22, turn, C(Brass * 0.85f), 0f);
                    shapes.Disc(at + new Vector2(0f, 0.12f), 0.74f, C(Paper), 40);
                    for (int k = 0; k < 12; k++)
                    {
                        float a = k * Mathf.PI / 6f;
                        shapes.Disc(at + new Vector2(0f, 0.12f) + new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * 0.64f, k % 3 == 0 ? 0.05f : 0.028f, dark, 8);
                    }
                    float hand = shownClock * Mathf.PI / 8f;
                    shapes.ThickLine(at + new Vector2(0f, 0.12f), at + new Vector2(0f, 0.12f) + new Vector2(Mathf.Sin(hand), Mathf.Cos(hand)) * 0.58f, 0.055f, dark);
                    shapes.ThickLine(at + new Vector2(0f, 0.12f), at + new Vector2(0f, 0.12f) + new Vector2(Mathf.Sin(hand / 12f), Mathf.Cos(hand / 12f)) * 0.36f, 0.08f, dark);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        shapes.Disc(at + new Vector2(side * 0.26f, 0.3f), 0.13f, dark, 18);
                        shapes.Disc(at + new Vector2(side * 0.26f - 0.03f, 0.3f), 0.06f, C(Red), 12);
                    }
                    break;
                }
            }
            if (!e.Alive) return;
            float loss = 0f;
            if (aimed && card.Attack && Settled)
            {
                // On a copy, so that rust, guard and every blow count
                var copy = f.Copy();
                int before = copy.Foes[i].Life, k = f.Hand.IndexOf(card);
                if (k >= 0) { copy.Play(k, i); loss = Mathf.Max(0, before - copy.Foes[i].Life); }
            }
            var bar = home + new Vector2(0f, -1.12f);
            float wide = f.Foes.Length > 3 ? 1.15f : 1.5f;
            Bar(bar, wide, shownFoe[i] / Mathf.Max(1f, e.Type.Life * climb.Tough), loss / Mathf.Max(1f, e.Type.Life * climb.Tough), new Color(0.72f, 0.32f, 0.3f), loss > 0f ? $"{shownFoe[i]:0} − {loss:0}" : $"{shownFoe[i]:0}");
            if (e.Guard > 0)
            {
                var g = bar + new Vector2(-wide / 2f - 0.02f, 0.02f);
                Poly(Blue, g, 0.62f, -0.3f, 0.34f, 0.3f, 0.34f, 0.3f, 0f, 0f, -0.4f, -0.3f, 0f);
                Say(g + new Vector2(0f, 0.03f), 0.5f, 0.3f, e.Guard.ToString(), 0.16f, Color.white);
            }
            Say(bar + new Vector2(0f, -0.27f), 2.2f, 0.24f, (f.Foes.Length > 1 ? $"{i + 1} · " : "") + e.Type.Name, 0.155f, new Color(0.85f, 0.82f, 0.76f));
            Say(bar + new Vector2(0f, -0.48f), 2.2f, 0.24f, Signs(e.Might, e.Rust, e.Burn), 0.145f, Orange);
        }

        // ───────────────────────────── Between fights ─────────────────────────────

        Vector2 Spot(int floor, int lane) => new Vector2(Mathf.Lerp(-half + 0.6f, half - 0.7f, floor / (Climb.Floors - 1f)), 2.2f - 1.12f * lane + 0.12f * Mathf.Sin(floor * 5f + lane * 3f));

        void Map()
        {
            Say(new Vector2(0f, 3.75f), 9f, 0.5f, climb.Floor < 0 ? "The tower stopped at noon. Climb it" : $"Floor {climb.Floor + 1} of {Climb.Floors}  ·  life {climb.Life} of {climb.Most}  ·  {climb.Deck.Count} cards", 0.28f, Paper);
            foreach (var n in climb.Map)
                if (n != null)
                    foreach (int up in n.Up)
                    {
                        bool walked = climb.Trail.Contains((n.Floor, n.Lane)) && climb.Trail.Contains((n.Floor + 1, up)), open = climb.Here == n;
                        shapes.ThickLine(Spot(n.Floor, n.Lane), Spot(n.Floor + 1, up), walked || open ? 0.07f : 0.035f, walked ? Brass : open ? new Color(0.95f, 0.85f, 0.6f) : new Color(0.32f, 0.29f, 0.3f));
                    }
            foreach (var n in climb.Map)
            {
                if (n == null) continue;
                var at = Spot(n.Floor, n.Lane);
                bool can = climb.CanGo(n.Floor, n.Lane), hot = can && !autopilot && Over(at, Vector2.one * 0.8f), been = climb.Trail.Contains((n.Floor, n.Lane));
                float r = n.Room == Room.Top ? 0.5f : 0.33f;
                var c = n.Room == Room.Fight ? new Color(0.62f, 0.4f, 0.36f) : n.Room == Room.Elite ? new Color(0.72f, 0.42f, 0.72f) : n.Room == Room.Workshop ? new Color(0.42f, 0.62f, 0.46f) : Brass;
                if (!can && !been) c = Color.Lerp(c, new Color(0.16f, 0.15f, 0.17f), 0.45f);
                if (can) shapes.Disc(at, r + 0.1f + 0.03f * Mathf.Sin(Time.time * 5f), hot ? Color.white : new Color(1f, 0.86f, 0.5f), 28);
                Gear(at, r, n.Room == Room.Top ? 16 : 11, (n.Floor + n.Lane) % 2 == 0 ? Time.time * 10f : -Time.time * 10f, c, 0f);
                shapes.Disc(at, r * 0.66f, Color.Lerp(c, Color.black, 0.55f), 24);
                if (n.Room == Room.Workshop)
                {
                    Box(at, new Vector2(0.24f, 0.08f), Paper);
                    Box(at, new Vector2(0.08f, 0.24f), Paper);
                }
                else if (n.Room == Room.Elite) Poly(Paper, at, 0.36f, -0.3f, -0.3f, 0.3f, -0.3f, 0.4f, 0.25f, 0.14f, 0.02f, 0f, 0.4f, -0.14f, 0.02f, -0.4f, 0.25f);
                else if (n.Room == Room.Fight) Poly(Paper, at, 0.4f, -0.22f, -0.3f, -0.12f, -0.36f, 0.24f, 0.24f, 0.26f, 0.38f, 0.12f, 0.3f);
                else
                {
                    shapes.ThickLine(at, at + new Vector2(0f, 0.25f), 0.05f, Paper);
                    shapes.ThickLine(at, at + new Vector2(0.15f, 0.06f), 0.05f, Paper);
                }
                if (climb.Here == n) shapes.Circle(at, r + 0.12f, Color.white);
                if (hot) Say(at + new Vector2(0f, -0.6f), 2f, 0.3f, n.Room == Room.Top ? "The Escapement" : n.Room.ToString(), 0.18f, Color.white);
                if (!hot || !pressed) continue;
                climb.Go(n.Lane);
                Arrive();
                return;
            }
            Row(-3.15f, "What you carry");
        }

        /// <summary> The deck, each kind once with how many there are </summary>
        void Row(float y, string title)
        {
            var kinds = new List<Card>();
            var many = new List<int>();
            foreach (var c in climb.Deck)
            {
                int k = kinds.IndexOf(c);
                if (k < 0) { kinds.Add(c); many.Add(1); }
                else many[k]++;
            }
            float step = Mathf.Min(1.2f, (2f * half - 0.3f) / kinds.Count), s = Mathf.Min(0.7f, step / (CardWide + 0.08f));
            Say(new Vector2(0f, y + CardTall * s / 2f + 0.25f), 6f, 0.3f, title, 0.18f, new Color(0.65f, 0.62f, 0.58f));
            for (int k = 0; k < kinds.Count; k++)
            {
                var at = new Vector2((k - (kinds.Count - 1) / 2f) * step, y);
                Draw(kinds[k], at, s, false);
                if (many[k] > 1) Say(at + new Vector2(0f, -CardTall * s / 2f - 0.17f), 1f, 0.3f, $"× {many[k]}", 0.18f, Paper);
            }
        }

        void Offer()
        {
            Say(new Vector2(0f, 3.1f), 9f, 0.5f, "Take one, or none: a small deck comes round sooner", 0.27f, Paper);
            for (int k = 0; k < climb.Offer.Count; k++)
            {
                var at = new Vector2((k - 1) * 2.6f, 0.95f);
                bool hot = !autopilot && Over(at, new Vector2(CardWide, CardTall) * 1.4f);
                Draw(climb.Offer[k], at, hot ? 1.5f : 1.4f, hot);
                if (!hot || !pressed) continue;
                sounds.Play("card", 0.6f);
                climb.Take(k);
                return;
            }
            if (Press(new Vector2(0f, -1.25f), new Vector2(1.9f, 0.46f), "Leave them", new Color(0.35f, 0.32f, 0.36f))) { climb.Take(-1); return; }
            Row(-3.15f, "What you carry");
        }

        void Gifts()
        {
            Say(new Vector2(0f, 2.6f), 9f, 0.5f, "It left something behind", 0.27f, Paper);
            for (int k = 0; k < climb.Gifts.Count; k++)
            {
                var at = new Vector2((k - (climb.Gifts.Count - 1) / 2f) * 3.4f, 0.5f);
                bool hot = !autopilot && Over(at, new Vector2(2.8f, 2.2f));
                Plate(at, new Vector2(2.8f, 2.2f), 0.2f, hot ? Brass : new Color(0.3f, 0.26f, 0.24f));
                Plate(at, new Vector2(2.7f, 2.1f), 0.17f, new Color(0.16f, 0.145f, 0.16f));
                Gear(at + new Vector2(0f, 0.35f), 0.5f, 12, Time.time * 20f, Brass);
                Say(at + new Vector2(0f, -0.4f), 2.6f, 0.4f, RelicNames[(int)climb.Gifts[k]], 0.24f, Paper);
                Say(at + new Vector2(0f, -0.74f), 2.6f, 0.3f, RelicText[(int)climb.Gifts[k]], 0.17f, new Color(0.75f, 0.72f, 0.66f));
                if (!hot || !pressed) continue;
                sounds.Play("might", 0.5f);
                climb.TakeGift(k);
                return;
            }
        }

        void Workshop()
        {
            Say(new Vector2(0f, 4f), 9f, 0.5f, "A workshop. One thing, and on you go", 0.27f, Paper);
            if (Press(new Vector2(-2.7f, 3.35f), new Vector2(2.4f, 0.46f), $"Rest, +{climb.RestHeals} life", new Color(0.3f, 0.48f, 0.34f))) { climb.Rest(); sounds.Play("guard", 0.6f); return; }
            if (Press(new Vector2(0f, 3.35f), new Vector2(2.4f, 0.46f), "Better a card", tidy == 0 ? new Color(0.62f, 0.46f, 0.2f) : new Color(0.32f, 0.3f, 0.33f))) tidy = 0;
            if (Press(new Vector2(2.7f, 3.35f), new Vector2(2.4f, 0.46f), "Scrap a card", tidy == 1 ? new Color(0.62f, 0.3f, 0.26f) : new Color(0.32f, 0.3f, 0.33f))) tidy = 1;
            int n = climb.Deck.Count, across = Mathf.Max(6, Mathf.CeilToInt(n / 3f)), rows = Mathf.CeilToInt(n / (float)across);
            float step = Mathf.Min(1.6f, (2f * half - 0.2f) / across), s = Mathf.Min(0.92f, step / (CardWide + 0.1f)), down = CardTall * s + 0.18f;
            for (int k = 0; k < n; k++)
            {
                var at = new Vector2((k % across - (across - 1) / 2f) * step, 2.8f - down / 2f - down * (k / across));
                var c = climb.Deck[k];
                bool can = tidy == 1 || c.Better != null, hot = can && !autopilot && Over(at, new Vector2(CardWide, CardTall) * s);
                Draw(hot && tidy == 0 ? c.Better : c, at, s, hot);
                if (!hot || !pressed) continue;
                if (tidy == 0 ? climb.Improve(k) : climb.Scrap(k)) sounds.Play("hit", 0.6f);
                return;
            }
        }

        void End()
        {
            bool won = climb.Stage == Stage.Won;
            Gear(new Vector2(0f, 1f), 1.5f, 20, won ? Time.time * 30f : 0f, won ? Brass : new Color(0.32f, 0.3f, 0.32f));
            Say(new Vector2(0f, -1.1f), 9f, 0.6f, won ? "The tower strikes one" : $"Time ran out on floor {climb.Floor + 1}", 0.42f, Paper);
            Say(new Vector2(0f, -1.65f), 9f, 0.4f, won ? $"{climb.Life} of life left, {climb.Deck.Count} cards" : "Enter: the same tower  ·  N: another", 0.2f, new Color(0.7f, 0.67f, 0.62f));
            if (Press(new Vector2(0f, -2.5f), new Vector2(2.4f, 0.5f), "Another tower (N)", new Color(0.45f, 0.35f, 0.2f))) Next();
        }

        // ───────────────────────────── GUI ─────────────────────────────

        void OnGUI()
        {
            float sc = OverlayScale.Current, unit = Screen.height / 10f;
            GUI.skin = LabSkin.Get(sc);
            if (Event.current.type == EventType.Repaint && cam != null)
                foreach (var w in words)
                {
                    var p = cam.WorldToScreenPoint(w.At);
                    var style = LabSkin.Label(100, 1f, FontStyle.Bold, w.Ink, w.Anchor);
                    style.fontSize = Mathf.Max(6, Mathf.RoundToInt(w.Tall * unit));
                    style.padding = new RectOffset();
                    GUI.Label(new Rect(p.x - w.Size.x * unit / 2f, Screen.height - p.y - w.Size.y * unit / 2f, w.Size.x * unit, w.Size.y * unit), w.Text, style);
                }
            if (noteAge < 2.6f && climb.Stage == Stage.Fight)
            {
                float left = PanelGUI.LeftInset, right = Screen.width - PanelGUI.ScreenWidth;
                GUI.Label(new Rect(left, 0.055f * Screen.height, right - left, 0.05f * Screen.height), note, LabSkin.Label(20, sc, FontStyle.Bold, new Color(0.96f, 0.9f, 0.78f, Mathf.Clamp01(2.6f - noteAge)), TextAnchor.MiddleCenter));
            }
            Panel();
        }

        void Panel()
        {
            PanelGUI.Begin();
            PanelGUI.Title("Borrowed Time", "Cards that cost time, and nobody waits their turn");
            PanelGUI.Header("Climb");
            int pick = PanelGUI.Toolbar(level, LevelNames);
            if (pick != level)
            {
                level = pick;
                Enter();
            }
            PanelGUI.Value("Floor", $"{climb.Floor + 1} of {Climb.Floors}");
            PanelGUI.Value("Life", $"{(climb.Stage == Stage.Fight ? climb.Fight.Life : climb.Life)} of {climb.Most}");
            foreach (var r in climb.Relics) PanelGUI.Value(RelicNames[(int)r], RelicText[(int)r]);
            autopilot = PanelGUI.Toggle("Autopilot (P)", autopilot);
            if (autopilot)
            {
                pace = PanelGUI.Slider("Seconds per card", pace, 0.05f, 1.5f, "0.00");
                PanelGUI.Value("Orders tried", player.Looked.ToString());
            }
            if (PanelGUI.Button("Same tower again (Enter)")) Enter();
            if (PanelGUI.Button("Another tower (N)")) Next();

            PanelGUI.Header("Words");
            PanelGUI.Muted("Guard goes when you wind. Rust: the next blows do half as much again. Burn bites on every fourth tick, the tall marks, and goes down by one. Might adds to every blow.");

            PanelGUI.Header("Balance");
            if (lab == null || lab.Done)
            {
                if (PanelGUI.Button("Measure: play 300 climbs")) lab = new Lab(300, Climb.Levels[level]);
            }
            else PanelGUI.Value("Climbs", $"{lab.Climbs} of {lab.Many}");
            if (lab != null && lab.Climbs > 0)
            {
                PanelGUI.Value("Got to the top", $"{100f * lab.Tops / lab.Climbs:0} %");
                var ranked = lab.Ranked();
                foreach (var c in ranked)
                {
                    var r = PanelGUI.Reserve(17f);
                    float s = PanelGUI.Scale, rate = lab.Rate(c);
                    GUI.Label(new Rect(r.x, r.y - 3f * s, 130f * s, r.height + 6f * s), c.Name, LabSkin.Label(13, s, FontStyle.Normal, new Color(0.8f, 0.8f, 0.82f), TextAnchor.MiddleLeft));
                    var bar = new Rect(r.x + 132f * s, r.y + 3f * s, r.width - 176f * s, r.height - 6f * s);
                    GUI.color = new Color(1f, 1f, 1f, 0.08f);
                    GUI.DrawTexture(bar, Texture2D.whiteTexture);
                    GUI.color = Tint(c);
                    GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * rate, bar.height), Texture2D.whiteTexture);
                    GUI.color = Color.white;
                    GUI.Label(new Rect(bar.xMax + 4f * s, r.y - 3f * s, 40f * s, r.height + 6f * s), $"{100f * rate:0} %", LabSkin.Label(13, s, FontStyle.Bold, Color.white, TextAnchor.MiddleRight));
                }
                PanelGUI.Muted("How many of the decks with that card got to the top, when any card is taken as it comes.");
            }
            PanelGUI.Header("Settings");
            sounds.Volume = PanelGUI.Slider("Sound", sounds.Volume, 0f, 1f, "0.00");
            PanelGUI.End();
        }
    }
}
