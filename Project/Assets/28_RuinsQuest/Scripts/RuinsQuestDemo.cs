// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using Prototypes.Shared;

namespace Prototypes.RuinsQuest
{
    /// <summary> A ruin to explore from behind the hero's shoulder: three keys, three gates, a warden and a relic </summary>
    [DemoScene("RQ_RuinsQuest")]
    public class RuinsQuestDemo : MonoBehaviour
    {
        static readonly Color32[] KeyColors = { new Color32(255, 190, 60, 255), new Color32(80, 220, 140, 255), new Color32(180, 120, 255, 255) };
        static readonly Color32 Stone = new Color32(150, 146, 134, 255), Floor = new Color32(134, 130, 112, 255), Moss = new Color32(104, 122, 78, 255), Wood = new Color32(150, 104, 62, 255);

        Quest quest;
        Explorer bot;
        ChaseCamera chase;
        ColumnsView view;
        Camera cam;
        Guard locked;

        int seed = 1;
        float clock, noteAge = 9f, sensitivity = 0.12f, shake, hold;
        bool mouse, autopilot, attack, roll, jump, showWay;
        string note = "";
        readonly HashSet<Room> visited = new HashSet<Room>();
        readonly Dictionary<Door, float> sinking = new Dictionary<Door, float>();
        Vector3 crateAt;
        float plateDown;

        void Awake()
        {
            view = new ColumnsView();
            cam = Camera.main;
            if (cam != null)
            {
                cam.orthographic = false;
                cam.fieldOfView = 60f;
                cam.nearClipPlane = 0.08f;
                cam.farClipPlane = 200f;
                cam.backgroundColor = new Color(0.86f, 0.66f, 0.5f);
            }
            autopilot = Array.IndexOf(Environment.GetCommandLineArgs(), "-rqBot") >= 0;
            Enter(seed);
        }

        void OnDestroy()
        {
            Mouse(false);
            view?.Dispose();
        }

        void Enter(int s)
        {
            seed = s;
            quest = new Quest(s);
            bot = new Explorer(quest);
            chase = new ChaseCamera { Yaw = Mathf.Atan2(quest.Hero.Facing.x, quest.Hero.Facing.z) * Mathf.Rad2Deg };
            visited.Clear();
            sinking.Clear();
            locked = null;
            plateDown = hold = 0f;
            var r = quest.Ruins;
            crateAt = r.World.Top(r.Rooms.First(x => x.Kind == RoomKind.Crate).Crate);
            var mossy = new System.Random(s);
            float[] tone = Enumerable.Range(0, Ruins.Size * Ruins.Size).Select(_ => (float)mossy.NextDouble()).ToArray();
            view.Build(Ruins.Size, Ruins.Size, (x, z) => r.Built[x, z], (x, z, top) =>
            {
                float t = tone[z * Ruins.Size + x];
                bool ground = r.Built[x, z] < 0.05f;
                if (top) return ground ? (Color32.Lerp(Floor, Moss, t > 0.8f ? 0.55f : t * 0.25f), ColumnsView.Pattern.Slabs) : (Color32.Lerp(Stone, Moss, t * 0.8f), ColumnsView.Pattern.None);
                return (Color32.Lerp(Stone, Moss, r.Wall[x, z] ? t * 0.2f : 0f), ColumnsView.Pattern.Bricks);
            });
            view.Sun(new Vector3(0.55f, 0.62f, -0.4f), new Color(1.25f, 0.95f, 0.68f), new Color(0.34f, 0.38f, 0.5f));
            view.Fog(new Color(0.86f, 0.66f, 0.5f) * 0.75f, 25f, 90f);
            Say("Find three keys. The relic is behind the last gate");
        }

        void Say(string text)
        {
            note = text;
            noteAge = 0f;
        }

        void Mouse(bool on)
        {
            mouse = on;
            Cursor.lockState = on ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !on;
        }

        // ───────────────────────────── Update ─────────────────────────────

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            noteAge += dt;
            shake = Mathf.MoveTowards(shake, 0f, dt * 1.6f);
            if (LabInput.KeyDown(Key.P))
            {
                autopilot = !autopilot;
                if (autopilot) Mouse(false);
            }
            if (LabInput.KeyDown(Key.R)) Enter(seed);
            if (LabInput.KeyDown(Key.N)) Enter(seed + 1);
            if (LabInput.KeyDown(Key.Tab)) Mouse(false);
            if (mouse && Cursor.lockState != CursorLockMode.Locked) Mouse(false);

            bool took = false;
            if (!autopilot && !mouse && LabInput.LeftDown && !LabInput.MouseOverPanel)
            {
                Mouse(true);
                took = true;
            }
            // Presses wait here for the next step, so that none is lost between two
            attack |= mouse && !took && LabInput.LeftDown || LabInput.KeyDown(Key.J);
            roll |= mouse && LabInput.RightDown || LabInput.KeyDown(Key.C) || LabInput.KeyDown(Key.K);
            jump |= LabInput.KeyDown(Key.Space);
            if (LabInput.KeyDown(Key.F)) locked = locked == null ? Nearest() : null;
            if (locked != null && (!locked.Alive || locked.Room != quest.Room)) locked = locked.Alive ? null : Nearest();

            var look = mouse && !took ? LabInput.MouseDelta * sensitivity : Vector2.zero;
            chase.Step(quest.Ruins.World, quest.Hero.Position, locked != null ? locked.Position : (Vector3?)null, new Vector2(look.x, -look.y), dt);
            if (autopilot) Follow(dt);

            for (clock += dt; clock >= Quest.Dt; clock -= Quest.Dt)
            {
                Command c;
                if (autopilot)
                {
                    c = bot.Think();
                    locked = c.Lock;
                }
                else
                {
                    float Axis(Key plus, Key minus, Key plus2, Key minus2) => (LabInput.KeyHeld(plus) || LabInput.KeyHeld(plus2) ? 1f : 0f) - (LabInput.KeyHeld(minus) || LabInput.KeyHeld(minus2) ? 1f : 0f);
                    var wish = Quaternion.Euler(0f, chase.Yaw, 0f) * new Vector3(Axis(Key.D, Key.A, Key.RightArrow, Key.LeftArrow), 0f, Axis(Key.W, Key.S, Key.UpArrow, Key.DownArrow));
                    c = new Command { Move = wish, Run = LabInput.Shift, Jump = jump, Attack = attack, Roll = roll, Lock = locked };
                }
                quest.Step(c);
                attack = roll = jump = false;
                foreach (var n in quest.News)
                {
                    if (n == "ouch") shake = 0.5f;
                    else if (n == "hit") shake = Mathf.Max(shake, 0.15f);
                    else if (n.Contains(" ")) Say(n);
                }
            }
            if (quest.Room != null) visited.Add(quest.Room);
            if (quest.Won && autopilot && (hold += dt) > 6f) Enter(seed + 1);
        }

        Guard Nearest() => quest.Guards.Where(g => g.Alive && g.Room == quest.Room).OrderBy(g => (g.Position - quest.Hero.Position).sqrMagnitude).FirstOrDefault();

        /// <summary> With nobody at the mouse the camera drifts round behind the hero </summary>
        void Follow(float dt)
        {
            if (locked != null) return;
            var f = quest.Hero.Facing;
            chase.Yaw = Mathf.LerpAngle(chase.Yaw, Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg, 1f - Mathf.Exp(-1.6f * dt));
            chase.Pitch = Mathf.Lerp(chase.Pitch, 24f, 1f - Mathf.Exp(-2f * dt));
        }

        // ───────────────────────────── Drawing ─────────────────────────────

        void LateUpdate()
        {
            if (cam == null) return;
            var jolt = shake * 0.12f * new Vector3(Mathf.Sin(Time.time * 71f), Mathf.Sin(Time.time * 83f), 0f);
            cam.transform.SetPositionAndRotation(chase.Position, chase.Rotation * Quaternion.Euler(jolt * 12f));
            float dt = Time.deltaTime;
            var r = quest.Ruins;
            view.Begin();
            Lights();
            foreach (var d in r.Doors.Where(d => d.Lock >= 0)) Gate(d, dt);
            Trials(dt);
            foreach (var (at, _) in quest.Hearts)
            {
                var m = Matrix4x4.TRS(at + Vector3.up * (0.5f + 0.08f * Mathf.Sin(Time.time * 3f)), Quaternion.Euler(0f, Time.time * 90f, 45f), Vector3.one);
                view.Box(m, Vector3.zero, new Vector3(0.26f, 0.26f, 0.16f), new Color32(235, 60, 80, 255), 0.5f);
                view.Box(m, new Vector3(0.13f, 0.13f, 0f), new Vector3(0.18f, 0.18f, 0.15f), new Color32(235, 60, 80, 255), 0.5f);
            }
            foreach (var g in quest.Guards)
                if ((g.Position - chase.Position).sqrMagnitude < 45f * 45f) Soldier(g);
            // Too close to be seen through
            if (chase.Arm > 1.1f) Traveller();
            if (showWay && autopilot && bot.Route != null)
                foreach (var c in bot.Route) view.Box(r.World.Top(c) + Vector3.up * 0.06f, new Vector3(0.2f, 0.06f, 0.2f), new Color32(90, 200, 255, 255), 0.8f);
            view.Render(r.World);
        }

        void Lights()
        {
            var r = quest.Ruins;
            var places = new List<(Vector3 at, Color color, float reach)>();
            foreach (var d in r.Doors.Where(d => d.Lock >= 0 && !d.Open)) places.Add((d.Middle + Vector3.up * 2.6f, KeyColors[d.Lock], 6f));
            for (int k = 0; k < Ruins.Keys; k++)
                if (quest.KeyShown(k)) places.Add((r.World.Top(r.KeyRooms[k].KeyAt) + Vector3.up * 1.2f, KeyColors[k], 5f));
            foreach (var x in new[] { -1, 1 })
                foreach (var z in new[] { -1, 1 })
                {
                    var at = r.World.Top(r.Relic.Middle + new Vector2Int(4 * x, 4 * z)) + Vector3.up * 0.35f;
                    places.Add((at + new Vector3(-0.8f * x, 0.4f, -0.8f * z), new Color(1.5f, 0.7f, 0.25f) * (1f + 0.1f * Mathf.Sin(Time.time * 9f + x * 2f + z)), 7f));
                    view.Box(at, new Vector3(0.5f, 0.7f, 0.5f), new Color32(255, 150, 50, 255), 1.2f);
                }
            var eye = quest.Hero.Position;
            foreach (var p in places.OrderBy(p => (p.at - eye).sqrMagnitude).Take(ColumnsView.MaxLamps)) view.AddLamp(p.at, p.reach, p.color);
        }

        void Gate(Door d, float dt)
        {
            sinking.TryGetValue(d, out float down);
            if (d.Open) sinking[d] = down = Mathf.MoveTowards(down, 1f, dt * 0.9f);
            if (down >= 1f) return;
            float y = -down * Ruins.WallHeight;
            bool alongX = d.Cells[0].y == d.Cells[1].y;
            Vector3 along = alongX ? Vector3.right : Vector3.forward;
            for (int k = -3; k <= 3; k++) view.Box(d.Middle + along * k * 0.45f + Vector3.up * (y + 2.2f), new Vector3(0.14f, 4.4f, 0.14f), new Color32(74, 72, 80, 255));
            foreach (float h in new[] { 0.9f, 3.4f }) view.Box(d.Middle + Vector3.up * (y + h), along * 3f + new Vector3(0.1f, 0.16f, 0.1f), new Color32(74, 72, 80, 255));
            var c = KeyColors[d.Lock];
            view.Box(d.Middle + Vector3.up * (y + 2.1f), (alongX ? new Vector3(0.9f, 0.9f, 0.3f) : new Vector3(0.3f, 0.9f, 0.9f)), c, 0.6f);
            view.Box(d.Middle + Vector3.up * (y + 2.05f), (alongX ? new Vector3(0.16f, 0.4f, 0.34f) : new Vector3(0.34f, 0.4f, 0.16f)), new Color32(20, 20, 26, 255));
        }

        void Trials(float dt)
        {
            var r = quest.Ruins;
            for (int k = 0; k < Ruins.Keys; k++)
            {
                var room = r.KeyRooms[k];
                if (room.Kind == RoomKind.Crate)
                {
                    var home = r.World.Top(room.Crate);
                    home.y = 0f;
                    crateAt.y = 0f;
                    crateAt = (crateAt - home).magnitude > 1.5f ? home : Vector3.MoveTowards(crateAt, home, dt * 5f);
                    plateDown = Mathf.MoveTowards(plateDown, room.Pressed ? 1f : 0f, dt * 2f);
                    var plate = r.World.Top(room.Plate);
                    plate.y = 0.06f - 0.05f * plateDown;
                    view.Box(plate, new Vector3(0.9f, 0.12f, 0.9f), KeyColors[k], 0.25f + 0.5f * plateDown);
                    view.Box(crateAt + Vector3.up * Ruins.CrateHeight / 2f, new Vector3(0.94f, Ruins.CrateHeight, 0.94f), Wood, 0f, ColumnsView.Pattern.Planks);
                    foreach (float y in new[] { 0.08f, Ruins.CrateHeight - 0.08f }) view.Box(crateAt + Vector3.up * y, new Vector3(0.98f, 0.12f, 0.98f), new Color32(104, 68, 38, 255));
                    // The cage sinks into the floor
                    if (plateDown < 1f)
                    {
                        var cage = r.World.Top(room.KeyAt);
                        cage.y = -plateDown * 2.4f;
                        for (int i = 0; i < 8; i++)
                        {
                            float a = i * Mathf.PI / 4f;
                            view.Box(cage + new Vector3(Mathf.Cos(a) * 0.42f, 1.1f, Mathf.Sin(a) * 0.42f), new Vector3(0.07f, 2.2f, 0.07f), new Color32(74, 72, 80, 255));
                        }
                        view.Box(cage + Vector3.up * 2.2f, new Vector3(0.95f, 0.1f, 0.95f), new Color32(74, 72, 80, 255));
                    }
                }
                if (quest.Keys[k] || room.Kind == RoomKind.Guarded && !quest.KeyShown(k)) continue;
                var at = r.World.Top(room.KeyAt);
                if (room.Kind == RoomKind.Crate) at.y = 0f;
                var m = Matrix4x4.TRS(at + Vector3.up * (1f + 0.1f * Mathf.Sin(Time.time * 2f)), Quaternion.Euler(0f, Time.time * 80f, 0f), Vector3.one);
                view.Box(m, new Vector3(0f, 0.22f, 0f), new Vector3(0.34f, 0.3f, 0.08f), KeyColors[k], 0.9f);
                view.Box(m, new Vector3(0f, -0.1f, 0f), new Vector3(0.09f, 0.46f, 0.08f), KeyColors[k], 0.9f);
                view.Box(m, new Vector3(0.1f, -0.26f, 0f), new Vector3(0.16f, 0.08f, 0.08f), KeyColors[k], 0.9f);
            }
            // The relic, under a slab of light once the warden is gone
            var altar = r.World.Top(r.Relic.Middle);
            if (quest.RelicShown && !quest.Won)
            {
                var m = Matrix4x4.TRS(altar + Vector3.up * (1.1f + 0.12f * Mathf.Sin(Time.time * 1.7f)), Quaternion.Euler(45f, Time.time * 60f, 35f), Vector3.one);
                view.Box(m, Vector3.zero, Vector3.one * 0.5f, new Color32(120, 230, 255, 255), 1.2f);
            }
        }

        // ───────────────────────────── Bodies ─────────────────────────────

        static Matrix4x4 Stand(Vector3 feet, Vector3 facing, float lean = 0f) => Matrix4x4.TRS(feet, Quaternion.LookRotation(facing) * Quaternion.Euler(lean, 0f, 0f), Vector3.one);

        /// <summary> A joint at <paramref name="at"/> of the parent, turned by the given angles </summary>
        static Matrix4x4 Joint(Matrix4x4 parent, Vector3 at, float x, float y = 0f, float z = 0f) => parent * Matrix4x4.TRS(at, Quaternion.Euler(x, y, z), Vector3.one);

        void Traveller()
        {
            var h = quest.Hero;
            Color32 cloth = new Color32(46, 98, 150, 255), skin = new Color32(232, 184, 144, 255), dark = new Color32(58, 48, 48, 255), scarf = new Color32(220, 70, 50, 255), steel = new Color32(210, 216, 226, 255);
            view.AddBody(h.Position, 0.5f);
            float speed = new Vector3(h.Velocity.x, 0f, h.Velocity.z).magnitude;
            float swing = Mathf.Sin(h.Stride * 2.6f) * Mathf.Clamp01(speed / Hero.Walk) * (speed > 4.5f ? 48f : 32f);
            float legs = swing, arms = -swing, lean = speed > 4.5f ? 14f : speed * 1.5f, drop = Mathf.Abs(Mathf.Sin(h.Stride * 2.6f)) * 0.05f * Mathf.Clamp01(speed);
            var body = Stand(h.Position + Vector3.down * drop, h.Facing, lean);
            float right = arms, rightTurn = 0f, left = -arms;
            if (!h.Grounded && h.State == HeroState.Free)
            {
                legs = 30f;
                right = left = -50f;
            }
            switch (h.State)
            {
                case HeroState.Swing:
                {
                    // Back and round: each blow of the three comes from another side
                    float t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.04f, 0.2f, h.Clock));
                    right = h.Combo == 2 ? Mathf.Lerp(-190f, -30f, t) : -85f;
                    rightTurn = h.Combo == 0 ? Mathf.Lerp(80f, -80f, t) : h.Combo == 1 ? Mathf.Lerp(-90f, 70f, t) : 0f;
                    legs = 22f;
                    break;
                }
                case HeroState.Roll:
                    body = Stand(h.Position + Vector3.up * 0.55f, h.Facing) * Matrix4x4.Rotate(Quaternion.Euler(h.Clock / Hero.RollTime * 360f, 0f, 0f)) * Matrix4x4.Translate(Vector3.down * 0.75f);
                    legs = 0f;
                    right = left = -70f;
                    break;
                case HeroState.Climb:
                    right = left = Mathf.Lerp(-175f, -30f, h.Clock / Hero.ClimbTime);
                    legs = Mathf.Sin(h.Clock * 16f) * 25f;
                    break;
                case HeroState.Hurt:
                    body = Stand(h.Position, h.Facing, -18f);
                    break;
                case HeroState.Dead:
                    body = Stand(h.Position + Vector3.up * 0.2f * Mathf.Clamp01(h.Clock * 3f), h.Facing, -88f * Mathf.Clamp01(h.Clock * 2.5f));
                    legs = 0f;
                    break;
            }
            if (quest.PushClock > 0f) right = left = -80f;
            float hurt = h.State == HeroState.Hurt ? 0.6f : 0f;
            for (int s = -1; s <= 1; s += 2)
            {
                var hip = Joint(body, new Vector3(0.12f * s, 0.8f, 0f), legs * s);
                view.Box(hip, new Vector3(0f, -0.2f, 0f), new Vector3(0.19f, 0.44f, 0.22f), dark, hurt);
                var knee = Joint(hip, new Vector3(0f, -0.4f, 0f), Mathf.Max(0f, -legs * s) * 0.9f);
                view.Box(knee, new Vector3(0f, -0.2f, 0.02f), new Vector3(0.18f, 0.42f, 0.24f), new Color32(92, 66, 44, 255), hurt);
            }
            view.Box(body, new Vector3(0f, 1.08f, 0f), new Vector3(0.46f, 0.6f, 0.28f), cloth, hurt);
            view.Box(body, new Vector3(0f, 0.82f, 0f), new Vector3(0.48f, 0.1f, 0.3f), new Color32(92, 66, 44, 255), hurt);
            view.Box(body, new Vector3(0f, 1.4f, 0f), new Vector3(0.36f, 0.12f, 0.34f), scarf, hurt);
            // The end of the scarf streams behind
            var tail = Joint(body, new Vector3(0.08f, 1.4f, -0.16f), 20f + Mathf.Min(60f, speed * 10f) + 6f * Mathf.Sin(Time.time * 7f));
            view.Box(tail, new Vector3(0f, -0.25f, 0f), new Vector3(0.14f, 0.5f, 0.04f), scarf, hurt);
            view.Box(body, new Vector3(0f, 1.6f, 0f), new Vector3(0.28f, 0.28f, 0.28f), skin, hurt);
            view.Box(body, new Vector3(0f, 1.72f, -0.03f), new Vector3(0.32f, 0.14f, 0.33f), new Color32(74, 46, 32, 255), hurt);
            view.Box(body, new Vector3(0f, 1.62f, -0.13f), new Vector3(0.31f, 0.24f, 0.1f), new Color32(74, 46, 32, 255), hurt);
            var arm = Joint(body, new Vector3(-0.3f, 1.32f, 0f), left);
            view.Box(arm, new Vector3(0f, -0.26f, 0f), new Vector3(0.15f, 0.56f, 0.17f), cloth, hurt);
            arm = body * Matrix4x4.TRS(new Vector3(0.3f, 1.32f, 0f), Quaternion.Euler(0f, rightTurn, 0f) * Quaternion.Euler(right, 0f, 0f), Vector3.one);
            view.Box(arm, new Vector3(0f, -0.26f, 0f), new Vector3(0.15f, 0.56f, 0.17f), cloth, hurt);
            var hand = Joint(arm, new Vector3(0f, -0.55f, 0f), h.State == HeroState.Swing ? 0f : 75f);
            view.Box(hand, new Vector3(0f, -0.08f, 0f), new Vector3(0.24f, 0.05f, 0.07f), new Color32(190, 150, 70, 255), hurt);
            view.Box(hand, new Vector3(0f, -0.5f, 0f), new Vector3(0.08f, 0.8f, 0.03f), steel, h.State == HeroState.Swing ? 0.5f : 0.1f);
        }

        void Soldier(Guard g)
        {
            float size = g.Boss ? 1.55f : 1f;
            float fall = g.Alive ? 0f : Mathf.Clamp01(g.Clock * 2.5f);
            if (!g.Alive && g.Clock > 5f) return;
            var facing = g.Facing;
            facing.y = 0f;
            var feet = g.Position + Vector3.down * (g.Alive ? 0f : Mathf.Clamp01((g.Clock - 3.5f) / 1.5f) * 0.8f);
            view.AddBody(g.Position, 0.55f * size);
            var body = Stand(feet, facing, -88f * fall + (g.State == GuardState.Stunned ? -16f : 0f));
            float glow = g.Flash > 0f ? 1f : 0f;
            Color32 stone = g.Boss ? new Color32(108, 92, 118, 255) : new Color32(128, 122, 118, 255), rust = g.Boss ? new Color32(150, 60, 50, 255) : new Color32(140, 86, 60, 255);
            Color32 eye = g.State == GuardState.WindUp ? new Color32(255, 70, 40, 255) : g.Awake ? new Color32(255, 170, 60, 255) : new Color32(90, 110, 130, 255);
            float legs = Mathf.Sin(g.Stride * 3.2f / size) * (g.Awake || g.Stride > 0f ? 26f : 0f), arm = -20f, turn = 0f;
            float up = Mathf.Clamp01(g.Clock / g.WindUp);
            if (g.State == GuardState.WindUp) (arm, turn) = g.Heavy ? (-90f, Mathf.Lerp(0f, 150f, up)) : (Mathf.Lerp(-20f, -200f, Mathf.Sqrt(up)), 0f);
            else if (g.State == GuardState.Strike) (arm, turn) = g.Heavy ? (-90f, Mathf.Lerp(150f, -210f, g.Clock / 0.18f)) : (Mathf.Lerp(-200f, -35f, g.Clock / 0.12f), 0f);
            else if (g.State == GuardState.Recover) arm = -30f;
            Vector3 V(float x, float y, float z) => new Vector3(x, y, z) * size;
            for (int s = -1; s <= 1; s += 2)
            {
                var hip = Joint(body, V(0.15f * s, 0.8f, 0f), legs * s);
                view.Box(hip, V(0f, -0.4f, 0f), V(0.22f, 0.8f, 0.24f), stone, glow);
                view.Box(body, V(0.36f * s, 1.42f, 0f), V(0.26f, 0.2f, 0.34f), rust, glow);
            }
            view.Box(body, V(0f, 1.12f, 0f), V(0.56f, 0.68f, 0.34f), stone, glow);
            view.Box(body, V(0f, 1.12f, 0.02f), V(0.3f, 0.5f, 0.34f), rust, glow);
            view.Box(body, V(0f, 1.62f, 0f), V(0.3f, 0.3f, 0.3f), stone, glow);
            view.Box(body, V(0f, 1.64f, 0.02f), V(0.24f, 0.06f, 0.3f), eye, g.Alive ? 1.6f : 0f);
            if (g.Boss)
                for (int s = -1; s <= 1; s += 2) view.Box(Joint(body, V(0.15f * s, 1.78f, 0f), 0f, 0f, -24f * s), V(0f, 0.14f, 0f), V(0.07f, 0.32f, 0.07f), new Color32(220, 200, 160, 255), glow);
            view.Box(Joint(body, V(-0.36f, 1.36f, 0f), -legs), V(0f, -0.3f, 0f), V(0.17f, 0.62f, 0.2f), stone, glow);
            var right = body * Matrix4x4.TRS(V(0.36f, 1.36f, 0f), Quaternion.Euler(0f, turn, 0f) * Quaternion.Euler(arm, 0f, 0f), Vector3.one);
            view.Box(right, V(0f, -0.3f, 0f), V(0.17f, 0.62f, 0.2f), stone, glow);
            var grip = Joint(right, V(0f, -0.58f, 0f), g.State == GuardState.Chase || g.State == GuardState.Idle ? -60f : 0f);
            view.Box(grip, V(0f, -0.4f, 0f), V(0.07f, 1f, 0.07f), new Color32(84, 60, 42, 255), glow);
            view.Box(grip, V(0f, -0.82f, 0f), V(0.12f, 0.34f, 0.42f), new Color32(176, 180, 188, 255), glow + (g.State == GuardState.WindUp ? up * 0.7f : 0f));
        }

        // ───────────────────────────── GUI ─────────────────────────────

        void Bar(Rect r, float fill, Color color)
        {
            GUI.color = new Color(0f, 0f, 0f, 0.55f);
            GUI.DrawTexture(new Rect(r.x - 2f, r.y - 2f, r.width + 4f, r.height + 4f), Texture2D.whiteTexture);
            GUI.color = color;
            GUI.DrawTexture(new Rect(r.x, r.y, r.width * Mathf.Clamp01(fill), r.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        void OnGUI()
        {
            float sc = PanelGUI.Scale, centre = Screen.width / 2f;
            var style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, fontSize = Mathf.RoundToInt(19f * sc), normal = { textColor = Color.white } };
            var h = quest.Hero;
            for (int i = 0; i < Hero.MaxHealth; i++) Bar(new Rect(centre + (i - 3f) * 34f * sc, 18f * sc, 28f * sc, 12f * sc), i < h.Health ? 1f : 0f, new Color(0.9f, 0.25f, 0.3f));
            Bar(new Rect(centre - 102f * sc, 38f * sc, 198f * sc, 5f * sc), h.Stamina, new Color(0.45f, 0.85f, 0.4f));
            for (int k = 0; k < Ruins.Keys; k++) Bar(new Rect(centre + (k - 1.5f) * 30f * sc + 3f * sc, 52f * sc, 22f * sc, 14f * sc), quest.Keys[k] ? 1f : 0f, KeyColors[k]);
            if (noteAge < 4f) Shadowed(new Rect(centre - 400f * sc, 84f * sc, 800f * sc, 30f * sc), note, style);
            if (quest.Won) Shadowed(new Rect(centre - 400f * sc, Screen.height * 0.4f, 800f * sc, 40f * sc), $"The relic is yours  ·  {quest.Time:0} s  ·  {quest.Deaths} falls  ·  N: another ruin", style);
            else if (!autopilot && !mouse) Shadowed(new Rect(centre - 400f * sc, Screen.height * 0.6f, 800f * sc, 30f * sc), "Click to take the mouse  ·  Tab gives it back", style);
            foreach (var g in quest.Guards)
                if (g.Awake && cam != null)
                {
                    var p = cam.WorldToScreenPoint(g.Position + Vector3.up * (g.Boss ? 3.1f : 2.1f));
                    if (p.z > 0f && p.z < 20f) Bar(new Rect(p.x - 26f * sc, Screen.height - p.y, (g.Boss ? 90f : 52f) * sc, 5f * sc), g.Health / (float)g.MaxHealth, g == locked ? new Color(1f, 0.8f, 0.3f) : new Color(0.85f, 0.3f, 0.25f));
                }
            Map(sc, centre);

            PanelGUI.Begin();
            PanelGUI.Title("Ruins Quest", "Three keys, three gates, one relic");
            PanelGUI.Header("Quest");
            bool auto = PanelGUI.Toggle("Autopilot (P)", autopilot);
            if (auto != autopilot)
            {
                autopilot = auto;
                Mouse(false);
            }
            showWay = PanelGUI.Toggle("Show the autopilot's route", showWay);
            if (autopilot) PanelGUI.Value("Doing", bot.Doing);
            PanelGUI.Value("Time · falls", $"{quest.Time:0} s · {quest.Deaths}");
            PanelGUI.Value("Guards beaten", $"{quest.Slain} of {quest.Guards.Count}");
            if (PanelGUI.Button("Start again (R)")) Enter(seed);
            if (PanelGUI.Button("Another ruin (N)")) Enter(seed + 1);
            PanelGUI.Header("Camera");
            chase.Distance = PanelGUI.Slider("Arm length (m)", chase.Distance, 2f, 9f, "0.0");
            PanelGUI.Value("Room it has now", $"{chase.Arm:0.0} m");
            sensitivity = PanelGUI.Slider("Mouse sensitivity", sensitivity, 0.03f, 0.4f, "0.00");
            PanelGUI.Header("Guards");
            quest.MaxAttackers = PanelGUI.IntSlider("Strike at the same time", quest.MaxAttackers, 1, 3);
            PanelGUI.Muted("The rest go round you while they wait. Their weapon glows before the blow: roll through it, or step back.");
            PanelGUI.End();
        }

        static void Shadowed(Rect r, string text, GUIStyle style)
        {
            var c = style.normal.textColor;
            style.normal.textColor = new Color(0f, 0f, 0f, 0.7f);
            GUI.Label(new Rect(r.x + 2f, r.y + 2f, r.width, r.height), text, style);
            style.normal.textColor = c;
            GUI.Label(r, text, style);
        }

        /// <summary> The rooms seen so far, and the gates between them </summary>
        void Map(float sc, float centre)
        {
            float cell = 26f * sc, left = centre - Ruins.Across * cell / 2f, bottom = Screen.height - 16f * sc;
            void Fill(Rect r, Color c)
            {
                GUI.color = c;
                GUI.DrawTexture(r, Texture2D.whiteTexture);
                GUI.color = Color.white;
            }
            Fill(new Rect(left - 6f * sc, bottom - Ruins.Across * cell - 6f * sc, Ruins.Across * cell + 12f * sc, Ruins.Across * cell + 12f * sc), new Color(0f, 0f, 0f, 0.5f));
            foreach (var room in quest.Ruins.Rooms)
            {
                if (!visited.Contains(room)) continue;
                var c = room == quest.Room ? new Color(1f, 1f, 1f, 0.95f) : new Color(0.65f, 0.66f, 0.7f, 0.8f);
                Fill(new Rect(left + room.X * cell + 3f * sc, bottom - (room.Z + 1) * cell + 3f * sc, cell - 6f * sc, cell - 6f * sc), c);
                if (room.Key >= 0 && !quest.Keys[room.Key]) Fill(new Rect(left + (room.X + 0.5f) * cell - 4f * sc, bottom - (room.Z + 0.5f) * cell - 4f * sc, 8f * sc, 8f * sc), KeyColors[room.Key]);
            }
            foreach (var d in quest.Ruins.Doors)
            {
                if (!visited.Contains(d.A) && !visited.Contains(d.B)) continue;
                float x = left + (d.Middle.x / Ruins.Pitch) * cell, y = bottom - (d.Middle.z / Ruins.Pitch) * cell;
                Fill(new Rect(x - 4f * sc, y - 4f * sc, 8f * sc, 8f * sc), d.Open ? new Color(0.65f, 0.66f, 0.7f, 0.8f) : (Color)KeyColors[d.Lock]);
            }
        }
    }
}
