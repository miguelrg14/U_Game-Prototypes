// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Prototypes.Shared;

namespace Prototypes.ArenaBreach
{
    /// <summary> A yard to hold against waves of robots that fight as a squad </summary>
    [DemoScene("AB_ArenaBreach")]
    public class ArenaBreachDemo : MonoBehaviour
    {
        struct Trail
        {
            public Vector3 From, To;
            public float Age;
            public int Weapon;
        }

        struct Spark
        {
            public Vector3 At, Velocity;
            public float Age, Life, Size;
            public Color32 Color;
        }

        static readonly Color32 Steel = new Color32(92, 100, 112, 255), Dark = new Color32(44, 48, 56, 255);
        static readonly Color32[] Coats = { new Color32(214, 120, 52, 255), new Color32(196, 58, 58, 255), new Color32(122, 92, 200, 255) };

        Battle battle;
        Gunner gunner;
        ColumnsView view;
        Synth sounds;
        Camera cam;
        Texture2D map;
        Color32[] texels;
        readonly float[] worth = new float[Arena.Size * Arena.Size];
        readonly List<Trail> trails = new List<Trail>();
        readonly List<Spark> sparks = new List<Spark>();
        readonly List<(float angle, float age)> wounds = new List<(float, float)>();
        readonly System.Random random = new System.Random(4);

        int seed = 1, weapon, wave, cursor;
        float clock, yaw, pitch, sensitivity = 0.12f, markAge = 9f, over, step, swayX, swayY, drop, mapAge;
        bool mouse, autopilot, showMind, tactics = true, jump, slide, reload, fire, markHead, markKill;

        void Awake()
        {
            view = new ColumnsView();
            sounds = Sounds.Create(gameObject);
            cam = Camera.main;
            var sky = new Color(0.62f, 0.74f, 0.84f);
            if (cam != null)
            {
                cam.orthographic = false;
                cam.fieldOfView = 72f;
                cam.nearClipPlane = 0.04f;
                cam.farClipPlane = 150f;
                cam.backgroundColor = sky;
                if (cam.GetComponent<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();
            }
            view.Sun(new Vector3(0.55f, 0.75f, 0.35f).normalized, new Color(1.05f, 0.96f, 0.8f), new Color(0.36f, 0.42f, 0.52f));
            view.Fog(sky, 30f, 130f);
            map = new Texture2D(Arena.Size, Arena.Size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, hideFlags = HideFlags.HideAndDontSave };
            texels = new Color32[Arena.Size * Arena.Size];
            autopilot = showMind = Array.IndexOf(Environment.GetCommandLineArgs(), "-abBot") >= 0;
            Enter(seed);
        }

        void OnDestroy()
        {
            Mouse(false);
            view?.Dispose();
            sounds?.Dispose();
            Destroy(map);
        }

        void Enter(int s)
        {
            seed = s;
            battle = new Battle(s, tactics);
            gunner = new Gunner(battle);
            yaw = battle.Yaw;
            pitch = over = 0f;
            wave = 0;
            trails.Clear();
            sparks.Clear();
            wounds.Clear();
            Array.Clear(worth, 0, worth.Length);
            var w = battle.World;
            view.Build(Arena.Size, Arena.Size, (x, z) => w[x, z], (x, z, top) =>
            {
                float h = w[x, z];
                if (h == 0f) return ((x / 5 + z / 5) % 2 == 0 ? new Color32(150, 152, 150, 255) : new Color32(138, 141, 141, 255), ColumnsView.Pattern.Slabs);
                if (h == Arena.Low) return (top ? new Color32(226, 172, 70, 255) : new Color32(204, 148, 56, 255), ColumnsView.Pattern.Planks);
                if (h == Arena.High) return (new Color32(92, 124, 146, 255), top ? ColumnsView.Pattern.None : ColumnsView.Pattern.Bricks);
                if (h == Arena.Outer) return (new Color32(178, 172, 158, 255), top ? ColumnsView.Pattern.None : ColumnsView.Pattern.Bricks);
                return (new Color32(168, 178, 176, 255), top ? ColumnsView.Pattern.Slabs : ColumnsView.Pattern.Bricks);
            });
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
            if (LabInput.KeyDown(Key.P))
            {
                autopilot = !autopilot;
                yaw = battle.Yaw;
                pitch = battle.Pitch;
                if (autopilot)
                {
                    gunner = new Gunner(battle);
                    Mouse(false);
                }
            }
            if (LabInput.KeyDown(Key.M)) showMind = !showMind;
            if (LabInput.KeyDown(Key.N)) Enter(seed + 1);
            if (LabInput.KeyDown(Key.Enter)) Enter(seed);
            if (LabInput.KeyDown(Key.Tab)) Mouse(false);
            if (mouse && Cursor.lockState != CursorLockMode.Locked) Mouse(false);
            bool took = false;
            if (!autopilot && !mouse && LabInput.LeftDown && !LabInput.MouseOverPanel)
            {
                Mouse(true);
                took = true;
            }
            if (mouse && !took)
            {
                var d = LabInput.MouseDelta * sensitivity;
                yaw += d.x;
                pitch = Mathf.Clamp(pitch - d.y, -85f, 85f);
                swayX = Mathf.Clamp(swayX - d.x * 0.01f, -0.06f, 0.06f);
                swayY = Mathf.Clamp(swayY - d.y * 0.01f, -0.05f, 0.05f);
                fire |= LabInput.LeftDown;
                float scroll = LabInput.Scroll;
                if (scroll != 0f) weapon = (battle.Held + (scroll > 0f ? 2 : 1)) % 3 + 1;
            }
            if (LabInput.KeyDown(Key.Digit1)) weapon = 1;
            if (LabInput.KeyDown(Key.Digit2)) weapon = 2;
            if (LabInput.KeyDown(Key.Digit3)) weapon = 3;
            jump |= LabInput.KeyDown(Key.Space);
            slide |= LabInput.KeyDown(Key.C) || LabInput.KeyDown(Key.LeftCtrl) || LabInput.KeyDown(Key.LeftShift);
            reload |= LabInput.KeyDown(Key.R);

            for (clock += dt; clock >= Battle.Dt; clock -= Battle.Dt)
            {
                Orders o;
                if (autopilot) o = gunner.Think();
                else
                {
                    float Axis(Key plus, Key minus) => (LabInput.KeyHeld(plus) ? 1f : 0f) - (LabInput.KeyHeld(minus) ? 1f : 0f);
                    o = new Orders
                    {
                        Move = Quaternion.Euler(0f, yaw, 0f) * new Vector3(Axis(Key.D, Key.A), 0f, Axis(Key.W, Key.S)), Yaw = yaw, Pitch = pitch,
                        Fire = mouse && (fire || LabInput.LeftHeld && !took), Reload = reload, Jump = jump, Slide = slide, Weapon = weapon
                    };
                }
                Advance(o);
                fire = jump = slide = reload = false;
                weapon = 0;
            }
            Age(dt);
            if (battle.Over && (over += dt) > 6f && autopilot) Enter(seed + 1);
        }

        void Advance(Orders o)
        {
            int shots = battle.Shots, held = battle.Held;
            bool loading = battle.Reloading > 0f, sliding = battle.Sliding > 0f;
            float health = battle.Health;
            battle.Step(o);
            if (battle.Shots != shots)
            {
                sounds.Play("gun" + battle.Held, battle.Held == 0 ? 0.35f : 0.6f, 0f, 0.96f + (float)random.NextDouble() * 0.08f);
                drop = Mathf.Min(1f, drop + (battle.Held == 0 ? 0.3f : 1f));
            }
            if (battle.Reloading > 0f && !loading) sounds.Play("reload", 0.5f, 0f, 0.6f / battle.Gun.Reload + 0.4f);
            if (battle.Sliding > 0f && !sliding) sounds.Play("slide", 0.6f);
            if (battle.Health > health) sounds.Play("repair", 0.7f);
            if (battle.Grounded && battle.Stride - step > 2.2f)
            {
                step = battle.Stride;
                if (battle.Sliding <= 0f) sounds.Play("step", 0.25f, 0f, 0.9f + (float)random.NextDouble() * 0.2f);
            }
            if (battle.Wave != wave)
            {
                wave = battle.Wave;
                sounds.Play("wave", 0.35f);
            }
            var look = cam != null ? cam.transform : transform;
            foreach (var (mark, at, from) in battle.Marks)
            {
                var way = at - battle.Eye;
                float near = 1f / (1f + way.magnitude * 0.08f), side = Vector3.Dot(way.normalized, look.right) * 0.7f;
                switch (mark)
                {
                    case Mark.Shot: trails.Add(new Trail { From = Muzzle(), To = at, Weapon = held }); break;
                    case Mark.Wall: Burst(at, new Color32(235, 220, 180, 255), 4, 2.4f); break;
                    case Mark.Hit:
                    case Mark.Head:
                    case Mark.Kill:
                        markAge = 0f;
                        markHead = mark == Mark.Head;
                        markKill = mark == Mark.Kill;
                        sounds.Play(markKill ? "kill" : markHead ? "head" : "hit", 0.5f);
                        Burst(at, new Color32(255, 190, 70, 255), markKill ? 26 : 5, markKill ? 6f : 3.5f);
                        if (markKill) Burst(at, new Color32(80, 86, 96, 255), 16, 4.5f);
                        break;
                    case Mark.RobotShot: sounds.Play("robot", 0.5f * near, side, 0.92f + (float)random.NextDouble() * 0.16f); break;
                    case Mark.Whiz: sounds.Play("whiz", 0.4f, side); break;
                    case Mark.Hurt:
                        sounds.Play("hurt", 0.7f);
                        wounds.Add((Mathf.Atan2(from.x - battle.Position.x, from.z - battle.Position.z) * Mathf.Rad2Deg, 0f));
                        break;
                }
            }
        }

        void Burst(Vector3 at, Color32 color, int count, float speed)
        {
            if (sparks.Count > 220) return;
            for (int k = 0; k < count; k++)
            {
                var v = new Vector3((float)random.NextDouble() - 0.5f, (float)random.NextDouble() * 0.8f, (float)random.NextDouble() - 0.5f) * 2f * speed;
                sparks.Add(new Spark { At = at, Velocity = v, Life = 0.25f + (float)random.NextDouble() * 0.45f, Size = 0.03f + (float)random.NextDouble() * 0.05f, Color = color });
            }
        }

        void Age(float dt)
        {
            markAge += dt;
            drop = Mathf.MoveTowards(drop, 0f, dt * 6f);
            swayX = Mathf.Lerp(swayX, 0f, 1f - Mathf.Exp(-9f * dt));
            swayY = Mathf.Lerp(swayY, 0f, 1f - Mathf.Exp(-9f * dt));
            for (int i = trails.Count - 1; i >= 0; i--)
            {
                var t = trails[i];
                t.Age += dt;
                trails[i] = t;
                if (t.Age > (t.Weapon == 2 ? 0.45f : 0.07f)) trails.RemoveAt(i);
            }
            for (int i = sparks.Count - 1; i >= 0; i--)
            {
                var s = sparks[i];
                s.Age += dt;
                s.Velocity.y -= 14f * dt;
                s.At += s.Velocity * dt;
                sparks[i] = s;
                if (s.Age > s.Life) sparks.RemoveAt(i);
            }
            for (int i = wounds.Count - 1; i >= 0; i--)
            {
                wounds[i] = (wounds[i].angle, wounds[i].age + dt);
                if (wounds[i].age > 1f) wounds.RemoveAt(i);
            }
        }

        // ───────────────────────────── Drawing ─────────────────────────────

        Quaternion Look => Quaternion.Euler((autopilot ? battle.Pitch : pitch) - battle.Recoil.y, (autopilot ? battle.Yaw : yaw) + battle.Recoil.x, 0f);

        /// <summary> The gun, held low on the right. Everything on it hangs from here </summary>
        Matrix4x4 Hands()
        {
            float run = Mathf.Clamp01(new Vector2(battle.Velocity.x, battle.Velocity.z).magnitude / 6f) * (battle.Grounded ? 1f : 0.2f);
            float load = battle.Reloading > 0f ? Mathf.Sin(Mathf.Clamp01(battle.Reloading / battle.Gun.Reload) * Mathf.PI) : 0f;
            var at = new Vector3(0.15f + swayX + Mathf.Sin(battle.Stride * 1.45f) * 0.008f * run, -0.135f + swayY - load * 0.1f - Mathf.Abs(Mathf.Sin(battle.Stride * 1.45f)) * 0.01f * run, 0.34f - drop * 0.04f);
            return Matrix4x4.TRS(battle.Eye, Look, Vector3.one) * Matrix4x4.TRS(at, Quaternion.Euler(load * 38f - drop * 5f, -2f, load * 18f), Vector3.one * 0.38f);
        }

        Vector3 Muzzle() => Hands().MultiplyPoint3x4(new Vector3(0f, 0.04f, 0.62f));

        void LateUpdate()
        {
            if (cam == null) return;
            var look = Look;
            float tilt = battle.Sliding > 0f ? 4f : 0f;
            cam.transform.SetPositionAndRotation(battle.Eye + (battle.Lost ? Vector3.down * Mathf.Min(1.1f, over * 2f) : Vector3.zero), look * Quaternion.Euler(0f, 0f, tilt + (battle.Lost ? Mathf.Min(50f, over * 90f) : 0f)));

            view.Begin();
            foreach (var r in battle.Robots) Body(r);
            foreach (var p in battle.Repairs)
            {
                var m = Matrix4x4.TRS(p + Vector3.up * (0.45f + 0.08f * Mathf.Sin(Time.time * 3f)), Quaternion.Euler(0f, Time.time * 80f, 0f), Vector3.one);
                view.Box(m, Vector3.zero, new Vector3(0.34f, 0.12f, 0.12f), new Color32(90, 235, 130, 255), 0.7f);
                view.Box(m, Vector3.zero, new Vector3(0.12f, 0.34f, 0.12f), new Color32(90, 235, 130, 255), 0.7f);
            }
            foreach (var b in battle.Bullets) Rod(b.At, b.At - b.Velocity.normalized * (b.Heavy ? 1.6f : 0.6f), b.Heavy ? 0.07f : 0.045f, b.Heavy ? new Color32(210, 150, 255, 255) : new Color32(255, 120, 60, 255), 2f);
            foreach (var t in trails)
            {
                if (t.Weapon == 2) Rod(t.From, t.To, 0.05f * (1f - t.Age / 0.45f), new Color32(120, 220, 255, 255), 2f);
                else
                {
                    // A short streak that runs along the path
                    float a = Mathf.Clamp01(t.Age / 0.07f);
                    Rod(Vector3.Lerp(t.From, t.To, a), Vector3.Lerp(t.From, t.To, Mathf.Min(1f, a + 0.3f)), 0.018f, new Color32(255, 232, 150, 255), 1.6f);
                }
            }
            foreach (var s in sparks) view.Box(s.At, Vector3.one * s.Size * (1f - s.Age / s.Life), s.Color, 0.6f);
            if (!battle.Lost) Gun();
            view.Render(battle.World);
            Minds();
        }

        void Rod(Vector3 a, Vector3 b, float thick, Color32 color, float glow)
        {
            var d = b - a;
            if (d.sqrMagnitude < 1e-4f || thick <= 0f) return;
            view.Box(Matrix4x4.TRS((a + b) * 0.5f, Quaternion.LookRotation(d), Vector3.one), Vector3.zero, new Vector3(thick, thick, d.magnitude), color, glow);
        }

        void Gun()
        {
            var m = Hands();
            var glove = new Color32(60, 66, 78, 255);
            view.Box(m, new Vector3(0.02f, -0.14f, -0.05f), new Vector3(0.1f, 0.12f, 0.14f), glove);
            view.Box(m, new Vector3(0.05f, -0.24f, -0.28f), new Vector3(0.11f, 0.12f, 0.4f), new Color32(70, 98, 120, 255));
            view.Box(m, new Vector3(0f, -0.1f, -0.02f), new Vector3(0.05f, 0.18f, 0.07f), Dark);
            switch (battle.Held)
            {
                case 0:
                    view.Box(m, new Vector3(0f, 0.03f, 0.08f), new Vector3(0.08f, 0.12f, 0.46f), Steel);
                    view.Box(m, new Vector3(0f, 0.03f, 0.42f), new Vector3(0.035f, 0.035f, 0.34f), Dark);
                    view.Box(m, new Vector3(0f, -0.1f, 0.14f), new Vector3(0.05f, 0.18f, 0.08f), Coats[0]);
                    view.Box(m, new Vector3(0f, 0.115f, 0.05f), new Vector3(0.04f, 0.05f, 0.12f), Dark);
                    view.Box(m, new Vector3(0f, -0.05f, 0.3f), new Vector3(0.1f, 0.09f, 0.12f), glove);
                    break;
                case 1:
                    view.Box(m, new Vector3(0f, 0.03f, 0.06f), new Vector3(0.1f, 0.13f, 0.36f), new Color32(128, 84, 54, 255));
                    foreach (float x in new[] { -0.027f, 0.027f }) view.Box(m, new Vector3(x, 0.05f, 0.4f), new Vector3(0.05f, 0.05f, 0.44f), Dark);
                    view.Box(m, new Vector3(0f, -0.02f, 0.36f + drop * -0.1f), new Vector3(0.12f, 0.08f, 0.16f), new Color32(128, 84, 54, 255));
                    break;
                default:
                    view.Box(m, new Vector3(0f, 0.03f, 0.05f), new Vector3(0.1f, 0.14f, 0.4f), new Color32(214, 220, 226, 255));
                    foreach (float y in new[] { 0f, 0.09f }) view.Box(m, new Vector3(0f, y, 0.46f), new Vector3(0.04f, 0.03f, 0.5f), Steel);
                    view.Box(m, new Vector3(0f, 0.045f, 0.4f), new Vector3(0.02f, 0.03f, 0.36f), new Color32(110, 220, 255, 255), battle.Rounds[2] > 0 ? 1.6f : 0.1f);
                    break;
            }
            if (battle.FiredAgo < 0.04f && battle.Held != 2)
            {
                var flash = Matrix4x4.TRS(Muzzle(), Look * Quaternion.Euler(0f, 0f, random.Next(90)), Vector3.one * (battle.Held == 1 ? 1.5f : 1f));
                view.Box(flash, Vector3.zero, new Vector3(0.13f, 0.03f, 0.05f), new Color32(255, 236, 160, 255), 3f);
                view.Box(flash, Vector3.zero, new Vector3(0.03f, 0.13f, 0.05f), new Color32(255, 236, 160, 255), 3f);
                view.AddLamp(Muzzle(), 7f, new Color(1.1f, 0.85f, 0.4f));
            }
        }

        static Matrix4x4 Joint(Matrix4x4 parent, Vector3 at, float x) => parent * Matrix4x4.TRS(at, Quaternion.Euler(x, 0f, 0f), Vector3.one);

        void Body(Robot r)
        {
            view.AddBody(r.Position, 0.4f);
            var coat = r.Flash > 0f ? new Color32(255, 250, 230, 255) : Coats[(int)r.Kind];
            float glow = r.Flash > 0f ? 0.8f : 0f, wide = r.Kind == Kind.Rusher ? 1.25f : r.Kind == Kind.Marksman ? 0.8f : 1f;
            var root = Matrix4x4.TRS(r.Position, Quaternion.LookRotation(r.Facing), Vector3.one);
            float crouch = Mathf.InverseLerp(1.7f, 0.95f, r.Height), hipY = Mathf.Lerp(0.8f, 0.36f, crouch), walk = Mathf.Sin(r.Stride * 3.2f) * 32f * (1f - crouch);
            for (int s = -1; s <= 1; s += 2)
            {
                var hip = Joint(root, new Vector3(0.12f * s * wide, hipY, 0f), walk * s - 62f * crouch);
                view.Box(hip, new Vector3(0f, -0.19f, 0f), new Vector3(0.13f, 0.4f, 0.15f), Steel);
                var knee = Joint(hip, new Vector3(0f, -0.38f, 0f), Mathf.Max(0f, -walk * s) + 112f * crouch);
                view.Box(knee, new Vector3(0f, -0.2f, 0f), new Vector3(0.11f, 0.42f, 0.12f), Dark);
            }
            var trunk = Joint(root, new Vector3(0f, hipY, 0f), 12f * crouch);
            view.Box(trunk, new Vector3(0f, 0.06f, 0f), new Vector3(0.28f * wide, 0.14f, 0.2f), Dark);
            float tall = r.Height - hipY - 0.31f;
            view.Box(trunk, new Vector3(0f, 0.1f + tall / 2f, 0f), new Vector3(0.44f * wide, tall, 0.28f), coat, glow);
            view.Box(trunk, new Vector3(0f, 0.12f + tall / 2f, -0.17f), new Vector3(0.26f, tall * 0.7f, 0.1f), Steel);
            // The head is the part that counts double
            var head = root * Matrix4x4.Translate(new Vector3(0f, r.Height - 0.12f, 0.02f + 0.08f * crouch));
            view.Box(head, Vector3.zero, new Vector3(0.24f, 0.24f, 0.26f), Steel, glow);
            bool aims = r.Doing == Doing.Aim || r.Doing == Doing.Fire;
            view.Box(head, new Vector3(0f, 0.02f, 0.135f), new Vector3(0.19f, 0.06f, 0.02f), aims ? new Color32(255, 60, 40, 255) : new Color32(90, 220, 255, 255), aims ? 2f : 1f);
            var toAim = aims ? r.AimAt - r.Eye : r.Facing;
            float up = -Mathf.Atan2(toAim.y, new Vector2(toAim.x, toAim.z).magnitude) * Mathf.Rad2Deg;
            var arms = Joint(root, new Vector3(0f, r.Height - 0.38f, 0.02f), aims ? up : 24f);
            foreach (int s in new[] { -1, 1 }) view.Box(arms, new Vector3(0.22f * s * wide, -0.02f, 0.18f), new Vector3(0.1f, 0.1f, 0.42f), Steel);
            float barrel = r.Kind == Kind.Marksman ? 0.95f : r.Kind == Kind.Rusher ? 0.45f : 0.6f;
            view.Box(arms, new Vector3(0.05f, 0.02f, 0.3f + barrel / 2f), new Vector3(r.Kind == Kind.Rusher ? 0.12f : 0.07f, 0.09f, barrel), Dark);
            // A marksman gives itself away before it fires
            if (r.Kind == Kind.Marksman && r.Doing == Doing.Aim && r.SeenAgo == 0f) Rod(r.Eye + r.Facing * 0.6f, r.AimAt + (r.AimAt - r.Eye).normalized * 0.2f, 0.012f, new Color32(255, 40, 60, 255), 1.6f);
        }

        // ───────────────────────────── What they think ─────────────────────────────

        Robot Chosen()
        {
            Robot best = null;
            foreach (var r in battle.Robots)
                if (best == null || r.Role == Role.Flank) best = r;
            return best;
        }

        /// <summary> What each cell is worth to one of them, worked out a few rows at a time </summary>
        void Minds()
        {
            if (!showMind) return;
            var r = Chosen();
            for (int k = 0; k < 120; k++)
            {
                cursor = (cursor + 1) % worth.Length;
                var c = new Vector2Int(cursor % Arena.Size, cursor / Arena.Size);
                float w = r != null && battle.World[c] < 2.5f ? battle.Squad.Worth(r, c, 0, out _) : -9f;
                worth[cursor] = w;
            }
            if ((mapAge += Time.deltaTime) < 0.1f) return;
            mapAge = 0f;
            for (int i = 0; i < texels.Length; i++)
            {
                float h = battle.World[i % Arena.Size, i / Arena.Size];
                var c = h == 0f ? new Color(0.13f, 0.15f, 0.19f) : h == Arena.Low ? new Color(0.5f, 0.4f, 0.2f) : h >= Arena.High ? new Color(0.45f, 0.52f, 0.58f) : new Color(0.24f, 0.28f, 0.33f);
                c = Color.Lerp(c, new Color(0.25f, 0.95f, 0.5f), Mathf.Clamp01((worth[i] - 3f) / 11f) * 0.85f);
                c.a = 0.92f;
                texels[i] = c;
            }
            map.SetPixels32(texels);
            map.Apply(false);
        }

        // ───────────────────────────── GUI ─────────────────────────────

        static void Fill(Rect r, Color c)
        {
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        static void Meter(Rect r, float fill, Color c)
        {
            Fill(new Rect(r.x - 2f, r.y - 2f, r.width + 4f, r.height + 4f), new Color(0.06f, 0.07f, 0.1f, 0.65f));
            Fill(new Rect(r.x, r.y, r.width * Mathf.Clamp01(fill), r.height), c);
        }

        void OnGUI()
        {
            float sc = PanelGUI.Scale, cx = Screen.width / 2f, cy = Screen.height / 2f;
            var style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, fontSize = Mathf.RoundToInt(18f * sc), normal = { textColor = Color.white } };
            void Write(float x, float y, float w, string text, Color c, int size = 18)
            {
                style.fontSize = Mathf.RoundToInt(size * sc);
                style.normal.textColor = new Color(0f, 0f, 0f, c.a * 0.6f);
                GUI.Label(new Rect(x - w / 2f + 1.5f * sc, y + 1.5f * sc, w, size * 1.7f * sc), text, style);
                style.normal.textColor = c;
                GUI.Label(new Rect(x - w / 2f, y, w, size * 1.7f * sc), text, style);
            }

            if (battle.HurtAgo < 0.4f) Fill(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0.8f, 0.05f, 0.05f, 0.22f * (1f - battle.HurtAgo / 0.4f)));
            if (battle.Lost) Fill(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0f, 0f, 0f, Mathf.Clamp01(over) * 0.55f));

            if (!battle.Over)
            {
                // The gap of the crosshair is where shots may land
                float gap = Mathf.Tan(battle.Spread * Mathf.Deg2Rad) / Mathf.Tan(36f * Mathf.Deg2Rad) * cy + 3f * sc, arm = 7f * sc, thin = 2f * sc;
                var white = new Color(1f, 1f, 1f, 0.9f);
                Fill(new Rect(cx - gap - arm, cy - thin / 2f, arm, thin), white);
                Fill(new Rect(cx + gap, cy - thin / 2f, arm, thin), white);
                Fill(new Rect(cx - thin / 2f, cy - gap - arm, thin, arm), white);
                Fill(new Rect(cx - thin / 2f, cy + gap, thin, arm), white);
                var old = GUI.matrix;
                if (markAge < 0.18f)
                {
                    var c = markKill ? new Color(1f, 0.25f, 0.2f) : markHead ? new Color(1f, 0.85f, 0.3f) : Color.white;
                    for (int k = 0; k < 4; k++)
                    {
                        GUIUtility.RotateAroundPivot(k == 0 ? 45f : 90f, new Vector2(cx, cy));
                        Fill(new Rect(cx - thin / 2f, cy - (markKill ? 20f : 15f) * sc, thin, 8f * sc), c);
                    }
                    GUI.matrix = old;
                }
                // Where it came from
                foreach (var (angle, age) in wounds)
                {
                    GUIUtility.RotateAroundPivot(angle - Look.eulerAngles.y, new Vector2(cx, cy));
                    Fill(new Rect(cx - 26f * sc, cy - 95f * sc, 52f * sc, 6f * sc), new Color(1f, 0.2f, 0.15f, 1f - age));
                    GUI.matrix = old;
                }
            }

            // Health and rounds along the top, so that the map below never covers them
            Meter(new Rect(cx - 170f * sc, 20f * sc, 150f * sc, 10f * sc), battle.Health / 100f, battle.Health < 35f ? new Color(1f, 0.3f, 0.25f) : new Color(0.4f, 0.9f, 0.55f));
            var gun = battle.Gun;
            Meter(new Rect(cx + 20f * sc, 20f * sc, 150f * sc, 10f * sc), battle.Reloading > 0f ? 1f - battle.Reloading / gun.Reload : battle.Rounds[battle.Held] / (float)gun.Magazine, battle.Reloading > 0f ? new Color(0.6f, 0.6f, 0.65f) : new Color(1f, 0.8f, 0.35f));
            Write(cx + 95f * sc, 32f * sc, 260f * sc, $"{gun.Name}  {battle.Rounds[battle.Held]} / {(battle.Held == 2 ? battle.RailCells.ToString() : gun.Magazine.ToString())}", Color.white, 14);
            Write(cx - 95f * sc, 32f * sc, 260f * sc, battle.Wave == 0 ? "Get ready" : $"Wave {battle.Wave} of {Battle.Waves}  ·  {battle.Robots.Count} left", Color.white, 14);

            string text = battle.Lost ? "You went down  ·  Enter: again  ·  N: another yard" : battle.Won ? $"The yard is yours in {battle.Time:0} s  ·  N: another yard" : !autopilot && !mouse ? "Click to take the mouse  ·  Tab gives it back" : battle.Robots.Count == 0 && battle.Wave > 0 && battle.Wave < Battle.Waves ? $"Wave {battle.Wave + 1} in {Mathf.CeilToInt(battle.Break)}" : "";
            if (text != "") Write(cx, Screen.height * 0.3f, 800f * sc, text, Color.white, 22);

            if (showMind)
            {
                float size = 230f * sc, left = cx - size / 2f, top = Screen.height - size - 14f * sc, cell = size / Arena.Size;
                GUI.DrawTexture(new Rect(left, top, size, size), map);
                void Dot(Vector3 at, float r, Color c) => Fill(new Rect(left + at.x * cell - r * cell, top + size - at.z * cell - r * cell, 2f * r * cell, 2f * r * cell), c);
                var chosen = Chosen();
                foreach (var r in battle.Robots)
                {
                    if (r.HasSpot) Dot(battle.World.Top(r.Spot), r == chosen ? 0.75f : 0.45f, new Color(1f, 1f, 1f, 0.75f));
                    Dot(r.Position, 0.8f, Coats[(int)r.Kind]);
                    Dot(r.Position + r.Facing * 1.1f, 0.4f, Coats[(int)r.Kind]);
                }
                Dot(battle.Squad.Known, 1.1f, new Color(1f, 0.95f, 0.2f, 0.55f));
                Dot(battle.Position, 0.7f, new Color(0.35f, 0.8f, 1f));
                Dot(battle.Position + Quaternion.Euler(0f, battle.Yaw, 0f) * Vector3.forward * 1.2f, 0.4f, new Color(0.35f, 0.8f, 1f));
            }

            PanelGUI.Begin();
            PanelGUI.Title("Arena Breach", "They only know where they last saw you");
            PanelGUI.Header("Fight");
            bool auto = PanelGUI.Toggle("Autopilot (P)", autopilot);
            if (auto != autopilot)
            {
                autopilot = auto;
                yaw = battle.Yaw;
                pitch = battle.Pitch;
                gunner = new Gunner(battle);
                Mouse(false);
            }
            if (autopilot) PanelGUI.Value("Doing", gunner.Doing);
            PanelGUI.Value("Robots down", battle.Kills.ToString());
            PanelGUI.Value("Shots on target", battle.Shots == 0 ? "none yet" : $"{100f * battle.Hits / battle.Shots:0}%");
            if (PanelGUI.Button("Start again (Enter)")) Enter(seed);
            if (PanelGUI.Button("Another yard (N)")) Enter(seed + 1);
            PanelGUI.Header("The squad");
            tactics = battle.Squad.Tactics = PanelGUI.Toggle("Fights as a squad", tactics);
            battle.Squad.MostFiring = PanelGUI.IntSlider("How many shoot at once", battle.Squad.MostFiring, 1, 6);
            showMind = PanelGUI.Toggle("Show what they think (M)", showMind);
            if (showMind)
            {
                var c = Chosen();
                if (c != null) PanelGUI.Value($"{c.Kind} · {c.Role}", c.Doing.ToString());
                PanelGUI.Value("Last saw you", battle.Squad.KnownAgo < 0.1f ? "now" : battle.Squad.KnownAgo > 60f ? "never" : $"{battle.Squad.KnownAgo:0.0} s ago");
                PanelGUI.Muted("Green is good ground for one of them: hidden from you, with a place beside it to shoot from. White, where each is going. Yellow, where they believe you are.");
            }
            PanelGUI.Header("Settings");
            sensitivity = PanelGUI.Slider("Mouse sensitivity", sensitivity, 0.03f, 0.4f, "0.00");
            sounds.Volume = PanelGUI.Slider("Sound", sounds.Volume, 0f, 1f, "0.00");
            PanelGUI.End();
        }
    }
}
