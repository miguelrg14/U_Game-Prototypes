// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Prototypes.Shared;

namespace Prototypes.KeepTheLight
{
    /// <summary>
    ///     A lighthouse and the things that come out of the sea to put it out. Towers stand on the shore and make the way longer;
    ///     the lamp is in the player's hand, and what it lights is hurt more
    /// </summary>
    [DemoScene("KL_KeepTheLight")]
    public class KeepTheLightDemo : MonoBehaviour
    {
        // The board sits inside a bigger piece of coast
        const int West = 9, East = 5, South = 5, North = 5;
        const int Across = West + Coast.Width + East, Deep = South + Coast.Depth + North;
        static readonly string[] SeaNames = { "Calm", "Rough", "Storm" };
        static readonly string[] BeastNames = { "crawlers", "runners", "shells", "mites", "broods", "leviathan" };
        static readonly Color32[] Tints =
        {
            new Color32(226, 188, 112, 255), new Color32(150, 160, 178, 255), new Color32(110, 190, 255, 255), new Color32(90, 215, 200, 255), new Color32(255, 150, 90, 255),
        };
        static readonly Color32[] Skins =
        {
            new Color32(74, 150, 128, 255), new Color32(214, 104, 92, 255), new Color32(128, 118, 158, 255), new Color32(190, 200, 90, 255), new Color32(170, 88, 160, 255), new Color32(56, 92, 140, 255),
        };

        readonly List<int> path = new List<int>(), ghost = new List<int>();
        readonly Dictionary<string, float> played = new Dictionary<string, float>();
        readonly Vector3[] corners = new Vector3[4], fan = new Vector3[3];
        Siege siege;
        Warden warden;
        ColumnsView view;
        Columns world;
        ShapeBatch shapes;
        Synth sounds;
        Camera cam;
        OrbitCamera orbit;

        int seed = 1, sea = 1, picked, speed = 1, hover = -1, ghostFor = -1, builtShown = -1;
        bool autopilot, showWay = true, hoverFree;
        Tower chosen;
        float clock, over, noteAge = 9f, shake;
        string note = "";

        void Awake()
        {
            view = new ColumnsView();
            shapes = new ShapeBatch();
            sounds = Sounds.Create(gameObject);
            cam = Camera.main;
            if (cam != null)
            {
                cam.orthographic = false;
                cam.fieldOfView = 36f;
                cam.nearClipPlane = 0.3f;
                cam.farClipPlane = 200f;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.03f, 0.05f, 0.09f);
                orbit = cam.GetComponent<OrbitCamera>();
                if (orbit == null) orbit = cam.gameObject.AddComponent<OrbitCamera>();
                orbit.Target = new Vector3(West + Coast.Width / 2f + 0.3f, 0f, South + Coast.Depth / 2f - 0.6f);
                orbit.Distance = 39.5f;
                orbit.Yaw = 0f;
                orbit.Pitch = 56f;
                orbit.MinDistance = 8f;
                orbit.MaxDistance = 60f;
                if (cam.GetComponent<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();
            }
            string[] args = Environment.GetCommandLineArgs();
            autopilot = Array.IndexOf(args, "-klBot") >= 0;
            Enter();
            // For screenshots: start at a later wave
            int skip = Array.IndexOf(args, "-klWave");
            if (skip < 0 || skip + 1 >= args.Length || !int.TryParse(args[skip + 1], out int wave)) return;
            for (int k = 0; k < 60 * 2400 && siege.Ending == Ending.None && !(siege.Wave >= wave && siege.Creatures.Count > 8); k++)
            {
                siege.Step();
                warden.Think();
            }
            if (Array.IndexOf(args, "-klPick") >= 0 && siege.Towers.Count > 4) chosen = siege.Towers[4];
        }

        void OnDestroy()
        {
            view?.Dispose();
            shapes?.Dispose();
            sounds?.Dispose();
        }

        void Enter()
        {
            siege = new Siege(seed, sea);
            warden = new Warden(siege);
            world = new Columns(Across, Deep);
            var random = new System.Random(seed);
            for (int z = 0; z < Deep; z++)
                for (int x = 0; x < Across; x++)
                {
                    int bx = x - West, bz = z - South;
                    float h = 0f;
                    if (Coast.Inside(bx, bz)) h = siege.Coast.Rock[Coast.Cell(bx, bz)] ? 0.55f + 0.55f * (float)random.NextDouble() : 0f;
                    else if (Sea(x, z)) h = -0.35f;
                    else
                    {
                        // Cliffs, higher the further out
                        float far = Mathf.Max(Mathf.Max(-bz, bz - Coast.Depth + 1), bx - Coast.Width + 1);
                        h = 0.5f + far * 0.42f + 0.6f * (float)random.NextDouble();
                        if (bx > Coast.Width - 5 && Mathf.Abs(bz - Coast.Depth / 2) < 3) h = 0.3f * (bx - Coast.Width + 1);
                    }
                    world[x, z] = h;
                }
            view.Build(Across, Deep, (x, z) => world[x, z], Look);
            chosen = null;
            hover = ghostFor = -1;
            builtShown = -1;
            over = 0f;
            Say("Build on the shore, then press Space");
        }

        static bool Sea(int x, int z) => x < West - 1 + Mathf.RoundToInt(1.2f * Mathf.Sin(z * 0.55f) - (z < South || z >= South + Coast.Depth ? 2f : 0f)) - 1;

        (Color32, ColumnsView.Pattern) Look(int x, int z, bool top)
        {
            int bx = x - West, bz = z - South;
            if (Sea(x, z)) return (new Color32(30, 62, 92, 255), ColumnsView.Pattern.None);
            if (Coast.Inside(bx, bz) && !siege.Coast.Rock[Coast.Cell(bx, bz)])
            {
                // Wet sand by the water, grass by the light, and a faint checker to count cells by
                float a = Mathf.Clamp01((bx - 1f) / 7f), b = Mathf.Clamp01((bx - 11f) / 9f + 0.12f * Mathf.Sin(bz * 1.7f + bx));
                var c = Color.Lerp(Color.Lerp(new Color(0.52f, 0.46f, 0.38f), new Color(0.76f, 0.67f, 0.5f), a), new Color(0.42f, 0.56f, 0.36f), b);
                return (c * ((bx + bz) % 2 == 0 ? 1f : 0.93f), ColumnsView.Pattern.None);
            }
            if (Coast.Inside(bx, bz) || !top || bx < 6) return (new Color32(126, 124, 128, 255), ColumnsView.Pattern.Slabs);
            return (new Color32(92, 124, 82, 255), ColumnsView.Pattern.None);
        }

        void Say(string text)
        {
            note = text;
            noteAge = 0f;
        }

        // ───────────────────────────── Update ─────────────────────────────

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            noteAge += dt;
            shake = Mathf.Max(0f, shake - dt * 3f);
            if (LabInput.KeyDown(Key.P)) autopilot = !autopilot;
            if (LabInput.KeyDown(Key.F)) speed = speed == 4 ? 1 : speed * 2;
            if (LabInput.KeyDown(Key.G)) showWay = !showWay;
            if (LabInput.KeyDown(Key.Enter)) Enter();
            if (LabInput.KeyDown(Key.N)) Next();
            Point();
            if (!autopilot) Hands();
            clock += dt * speed;
            for (; clock >= Siege.Dt; clock -= Siege.Dt)
            {
                siege.Step();
                if (autopilot) warden.Think();
                foreach (string n in siege.News) Hear(n);
            }
            if (chosen != null && !siege.Towers.Contains(chosen)) chosen = null;
            if (siege.Ending == Ending.None) return;
            over += dt;
            if (autopilot && over > 8f) Next();
        }

        void Next()
        {
            seed++;
            Enter();
        }

        void Point()
        {
            hover = -1;
            if (cam == null || LabInput.MouseOverPanel || OverBar(LabInput.MousePosition)) return;
            var ray = cam.ScreenPointToRay(LabInput.MousePosition);
            if (ray.direction.y > -0.01f) return;
            var at = ray.GetPoint(-ray.origin.y / ray.direction.y);
            var flat = new Vector2(at.x - West, at.z - South);
            if (!autopilot && siege.Ending == Ending.None)
            {
                var way = flat - Coast.Middle(siege.Coast.Goal);
                if (way.sqrMagnitude > 0.5f) siege.BeamWant = way.normalized;
            }
            int x = Mathf.FloorToInt(flat.x), z = Mathf.FloorToInt(flat.y);
            if (Coast.Inside(x, z)) hover = Coast.Cell(x, z);
        }

        void Hands()
        {
            for (int k = 0; k < 5; k++)
                if (LabInput.KeyDown(Key.Digit1 + k))
                {
                    picked = k;
                    chosen = null;
                }
            if (LabInput.KeyDown(Key.Space)) CallWave();
            if (chosen != null && LabInput.KeyDown(Key.U)) Raise();
            if (chosen != null && LabInput.KeyDown(Key.X)) siege.Sell(chosen);
            if (!LabInput.LeftDown || hover < 0 || siege.Ending != Ending.None) return;
            var there = siege.TowerAt(hover);
            if (there != null)
            {
                chosen = there;
                return;
            }
            if (chosen != null)
            {
                chosen = null;
                return;
            }
            var type = TowerType.All[picked];
            if (siege.Gold < type.Cost) Say($"A {type.Name} costs {type.Cost}");
            else if (!siege.Build(hover, (TowerKind)picked)) Say(siege.Coast.Closed(hover) ? "There is a rock" : "That would close the way");
            else foreach (string n in siege.News) Hear(n);
            siege.News.Clear();
        }

        void CallWave()
        {
            if (siege.Coming > 0) return;
            siege.Call();
            foreach (string n in siege.News) Hear(n);
            siege.News.Clear();
        }

        void Raise()
        {
            if (chosen.UpgradeCost == 0) return;
            if (!siege.Upgrade(chosen)) Say($"Raising it costs {chosen.UpgradeCost}");
            else sounds.Play("upgrade", 0.6f);
        }

        void Hear(string n)
        {
            // Twenty towers fire at once: each sound at most every so often
            if (played.TryGetValue(n, out float last) && Time.unscaledTime - last < 0.07f && Time.unscaledTime >= last) return;
            played[n] = Time.unscaledTime;
            float volume = n == "harpoon" ? 0.22f : n == "coil" ? 0.3f : n == "dies" ? 0.35f : n == "mortar" || n == "burst" ? 0.4f : 0.6f;
            sounds.Play(n, volume, 0f, UnityEngine.Random.Range(0.92f, 1.08f));
            switch (n)
            {
                case "wave": Say($"Wave {siege.Wave} of {Siege.Waves}: {Told(siege.Wave)}"); break;
                case "bite": shake = 1f; break;
                case "clear": Say("The shore is clear"); break;
            }
        }

        static string Told(int wave)
        {
            string s = "";
            foreach (var (kind, count) in Siege.Plan(wave)) s += (s == "" ? "" : ", ") + $"{count} {BeastNames[(int)kind]}";
            return s;
        }

        // ───────────────────────────── Drawing ─────────────────────────────

        static Vector3 At(Vector2 p, float y = 0f) => new Vector3(p.x + West, y, p.y + South);

        void LateUpdate()
        {
            if (cam == null) return;
            cam.ResetProjectionMatrix();
            var m = cam.projectionMatrix;
            m.m02 = (PanelGUI.ScreenWidth - PanelGUI.LeftInset) / Screen.width + 0.01f * shake * Mathf.Sin(Time.time * 70f);
            m.m12 = 0.05f;
            cam.projectionMatrix = m;

            float dawn = siege.Ending == Ending.Dawn ? Mathf.Clamp01(over / 5f) : 0f;
            bool dark = siege.Ending == Ending.Dark;
            view.Sun(new Vector3(-0.35f, 0.7f, 0.45f), Color.Lerp(new Color(0.13f, 0.18f, 0.29f), new Color(1.05f, 0.72f, 0.46f), dawn), Color.Lerp(new Color(0.075f, 0.1f, 0.16f), new Color(0.34f, 0.36f, 0.46f), dawn));
            view.Fog(Color.Lerp(new Color(0.012f, 0.022f, 0.045f), new Color(0.5f, 0.38f, 0.34f), dawn), 38f, 75f);
            view.Begin();
            shapes.Clear();
            Water();
            Lighthouse(dark);
            foreach (var t in siege.Towers) Draw(t);
            foreach (var c in siege.Creatures) Draw(c);
            foreach (var s in siege.Shots) Draw(s);
            // Towers throw shadows like any other column
            int built = siege.Towers.Count * 1000 + Sum();
            if (built != builtShown)
            {
                builtShown = built;
                for (int c = 0; c < Coast.Width * Coast.Depth; c++)
                    if (!siege.Coast.Rock[c]) world[c % Coast.Width + West, c / Coast.Width + South] = siege.Coast.Built[c] ? 0.5f : 0f;
                siege.Coast.Path(-1, path);
                ghostFor = -1;
            }
            if (!dark && dawn < 1f) Beam(1f - dawn);
            Marks();
            view.Render(world);
            shapes.Render();
        }

        int Sum()
        {
            int s = 0;
            foreach (var t in siege.Towers) s += t.Cell;
            return s;
        }

        void Water()
        {
            // Lines of foam that come in and die on the sand
            float time = Time.time;
            for (int z = 0; z < Deep; z++)
            {
                float edge = 0f;
                while (Sea((int)edge, z)) edge++;
                for (int k = 0; k < 3; k++)
                {
                    float a = Mathf.Repeat(time * 0.11f + k / 3f + 0.04f * Mathf.Sin(z * 0.9f + k * 2f), 1f), x = edge - 5f * (1f - a) + 0.3f * Mathf.Sin(z * 0.8f + time);
                    if (x < 0f) continue;
                    float tall = 0.1f * Mathf.Sin(a * Mathf.PI);
                    view.Box(new Vector3(Mathf.Min(x, edge - 0.08f), -0.35f + tall / 2f, z + 0.5f), new Vector3(0.16f, tall, 1f), Color32.Lerp(new Color32(46, 88, 122, 255), new Color32(190, 214, 226, 255), a * a), 0.02f);
                }
            }
        }

        void Lighthouse(bool dark)
        {
            var at = At(Coast.Middle(siege.Coast.Goal));
            view.AddBody(at, 1.3f);
            for (int k = 0; k < 5; k++)
            {
                float w = 1.05f - 0.11f * k;
                var c = k % 2 == 0 ? new Color32(226, 222, 212, 255) : new Color32(186, 58, 48, 255);
                Round(at + Vector3.up * (0.28f + 0.55f * k), w, 0.55f, c);
            }
            Round(at + Vector3.up * 2.84f, 0.95f, 0.08f, new Color32(60, 62, 70, 255));
            float glow = dark ? 0f : 1.4f + 0.1f * Mathf.Sin(Time.time * 9f);
            Round(at + Vector3.up * 3.06f, 0.42f, 0.36f, dark ? new Color32(50, 52, 58, 255) : new Color32(255, 226, 150, 255), glow);
            Round(at + Vector3.up * 3.3f, 0.66f, 0.12f, new Color32(150, 46, 40, 255));
            Round(at + Vector3.up * 3.42f, 0.3f, 0.14f, new Color32(150, 46, 40, 255));
            if (!dark) view.AddLamp(at + Vector3.up * 3.6f, 7f, new Color(1f, 0.76f, 0.42f) * (0.25f + 0.65f * siege.Lives / Siege.Light));
        }

        /// <summary> Two boxes turned an eighth make something round enough </summary>
        void Round(Vector3 at, float wide, float tall, Color32 c, float glow = 0f)
        {
            float w = wide * 0.86f;
            view.Box(at, new Vector3(w, tall, w), c, glow);
            view.Box(Matrix4x4.TRS(at, Quaternion.Euler(0f, 45f, 0f), Vector3.one), Vector3.zero, new Vector3(w, tall * 0.998f, w), c, glow);
        }

        void Draw(Tower t)
        {
            var at = At(Coast.Middle(t.Cell));
            var tint = Tints[(int)t.Kind];
            view.Box(at + Vector3.up * 0.24f, new Vector3(0.86f, 0.48f, 0.86f), new Color32(134, 130, 132, 255), 0f, ColumnsView.Pattern.Bricks);
            // One ring for each level
            for (int k = 1; k < t.Level; k++) view.Box(at + Vector3.up * (0.12f + 0.14f * k), new Vector3(0.9f, 0.05f, 0.9f), tint, 0.35f);
            float yaw = Mathf.Atan2(t.Aim.x, t.Aim.y) * Mathf.Rad2Deg, big = 0.9f + 0.1f * t.Level;
            var m = Matrix4x4.TRS(at + Vector3.up * 0.5f, Quaternion.Euler(0f, yaw, 0f), Vector3.one);
            switch (t.Kind)
            {
                case TowerKind.Harpoon:
                    view.Box(m, new Vector3(0f, 0.12f, 0f), new Vector3(0.16f, 0.24f, 0.16f), new Color32(92, 70, 48, 255));
                    view.Box(m, new Vector3(0f, 0.27f, -0.12f * t.Kick), new Vector3(0.1f, 0.1f, 0.8f) * big, new Color32(120, 88, 56, 255));
                    view.Box(m, new Vector3(0f, 0.28f, 0.12f), new Vector3(0.72f, 0.06f, 0.08f) * big, tint);
                    view.Box(m, new Vector3(0f, 0.34f, 0.24f - 0.3f * t.Kick), new Vector3(0.05f, 0.05f, 0.6f), new Color32(220, 226, 232, 255), 0.1f);
                    break;
                case TowerKind.Mortar:
                {
                    view.Box(m, new Vector3(0f, 0.1f, 0f), new Vector3(0.56f, 0.2f, 0.56f), new Color32(70, 72, 80, 255));
                    var up = m * Matrix4x4.TRS(new Vector3(0f, 0.22f, 0f), Quaternion.Euler(-52f, 0f, 0f), Vector3.one);
                    view.Box(up, new Vector3(0f, 0f, 0.18f - 0.12f * t.Kick), new Vector3(0.3f, 0.3f, 0.58f) * big, tint);
                    view.Box(up, new Vector3(0f, 0f, 0.44f - 0.12f * t.Kick), new Vector3(0.38f, 0.38f, 0.1f) * big, new Color32(84, 88, 98, 255), t.Kick * 0.8f);
                    break;
                }
                case TowerKind.Coil:
                    view.Box(m, new Vector3(0f, 0.3f, 0f), new Vector3(0.14f, 0.6f, 0.14f), new Color32(80, 74, 72, 255));
                    for (int k = 0; k < 3; k++) view.Box(m, new Vector3(0f, 0.16f + 0.17f * k, 0f), new Vector3(0.5f - 0.1f * k, 0.06f, 0.5f - 0.1f * k), new Color32(196, 118, 62, 255));
                    view.Box(m, new Vector3(0f, 0.7f, 0f), Vector3.one * 0.2f * big, tint, 0.5f + 1.6f * t.Kick);
                    break;
                case TowerKind.Spray:
                {
                    view.Box(m, new Vector3(0f, 0.16f, 0f), new Vector3(0.4f, 0.32f, 0.4f), new Color32(54, 112, 122, 255));
                    var spin = Matrix4x4.TRS(at + Vector3.up * 0.88f, Quaternion.Euler(0f, Time.time * (t.Target != null ? 320f : 40f), 0f), Vector3.one);
                    view.Box(spin, Vector3.zero, new Vector3(0.7f, 0.07f, 0.09f) * big, tint, 0.2f);
                    view.Box(spin, Vector3.zero, new Vector3(0.09f, 0.07f, 0.7f) * big, tint, 0.2f);
                    if (t.Target != null)
                        for (int k = 0; k < 10; k++)
                        {
                            // Drops on their way out
                            float a = Mathf.Repeat(Time.time * 1.4f + k * 0.1f, 1f), turn = k * 2.4f + Mathf.Floor(Time.time * 1.4f + k * 0.1f) * 1.3f, r = a * t.Range;
                            view.Box(at + new Vector3(Mathf.Cos(turn) * r, 0.9f + 0.7f * a - 1.55f * a * a, Mathf.Sin(turn) * r), Vector3.one * 0.07f, new Color32(150, 230, 240, 255), 0.35f);
                        }
                    break;
                }
                case TowerKind.Lens:
                    view.Box(m, new Vector3(0f, 0.16f, 0f), new Vector3(0.3f, 0.32f, 0.3f), new Color32(96, 78, 62, 255));
                    view.Box(m, new Vector3(0f, 0.55f, 0f), new Vector3(0.62f, 0.62f, 0.07f) * big, new Color32(176, 136, 62, 255));
                    view.Box(m, new Vector3(0f, 0.55f, 0f), new Vector3(0.46f, 0.46f, 0.1f) * big, tint, 0.25f + 1.3f * (t.Target != null ? t.Heat : 0f));
                    if (t.Target != null && !t.Target.Gone)
                    {
                        Rod(at + Vector3.up * 1.05f, At(t.Target.At, t.Target.Type.Size * 0.6f), 0.03f + 0.08f * t.Heat, Color32.Lerp(new Color32(255, 170, 80, 255), new Color32(255, 240, 210, 255), t.Heat), 0.8f + 1.4f * t.Heat);
                        if (t.Heat > 0.5f) view.AddLamp(At(t.Target.At, 0.6f), 2.2f, new Color(1.5f, 0.7f, 0.25f) * t.Heat);
                    }
                    break;
            }
        }

        void Rod(Vector3 a, Vector3 b, float thick, Color32 c, float glow)
        {
            var d = b - a;
            if (d.sqrMagnitude < 1e-4f || thick <= 0f) return;
            view.Box(Matrix4x4.TRS((a + b) * 0.5f, Quaternion.LookRotation(d), Vector3.one), Vector3.zero, new Vector3(thick, thick, d.magnitude), c, glow);
        }

        void Draw(Creature c)
        {
            float s = c.Type.Size, step = siege.Time * c.Type.Speed * c.Slow * 7f / Mathf.Max(0.5f, s * 2f) + c.Side * 40f;
            var m = Matrix4x4.TRS(At(c.At), Quaternion.LookRotation(new Vector3(c.Way.x, 0f, c.Way.y)), Vector3.one);
            Color skin = Skins[(int)c.Kind];
            if (c.Wet > 0f) skin = Color.Lerp(skin, new Color(0.45f, 0.75f, 0.85f), 0.4f);
            Color32 body = skin, back = skin * 0.62f;
            back.a = 255;
            float glow = 0.9f * c.Hurt * c.Hurt + (siege.Lit(c) ? 0.12f : 0f), lift = 0.03f * Mathf.Abs(Mathf.Sin(step));
            void Legs(int pairs, float wide, float tall)
            {
                for (int k = 0; k < pairs; k++)
                    for (int side = -1; side <= 1; side += 2)
                        view.Box(m, new Vector3(side * wide, tall / 2f, (k - (pairs - 1) / 2f) * s * 0.75f + 0.16f * s * Mathf.Sin(step + k * 2.1f + side)), new Vector3(0.22f * s, tall, 0.2f * s), back);
            }
            void Eyes(float y, float z, float apart)
            {
                view.Box(m, new Vector3(-apart, y, z), Vector3.one * 0.16f * s, new Color32(255, 240, 170, 255), 1.2f);
                view.Box(m, new Vector3(apart, y, z), Vector3.one * 0.16f * s, new Color32(255, 240, 170, 255), 1.2f);
            }
            switch (c.Kind)
            {
                case Beast.Crawler:
                    Legs(3, 0.62f * s, 0.35f * s);
                    view.Box(m, new Vector3(0f, 0.55f * s + lift, 0f), new Vector3(1.05f, 0.5f, 1.2f) * s, body, glow);
                    view.Box(m, new Vector3(0f, 0.5f * s + lift, 0.75f * s), new Vector3(0.7f, 0.36f, 0.4f) * s, back, glow);
                    Eyes(0.66f * s + lift, 0.95f * s, 0.2f * s);
                    break;
                case Beast.Runner:
                    Legs(2, 0.32f * s, 0.75f * s);
                    view.Box(m, new Vector3(0f, 1f * s + lift, 0f), new Vector3(0.55f, 0.5f, 1.5f) * s, body, glow);
                    view.Box(m, new Vector3(0f, 1.25f * s + lift, -0.3f * s), new Vector3(0.12f, 0.5f, 0.8f) * s, back, glow);
                    Eyes(1.12f * s + lift, 0.76f * s, 0.18f * s);
                    break;
                case Beast.Shell:
                    Legs(2, 0.66f * s, 0.25f * s);
                    for (int k = 0; k < 3; k++) view.Box(m, new Vector3(0f, (0.32f + 0.3f * k) * s, -0.06f * k * s), new Vector3(1.35f - 0.33f * k, 0.3f, 1.5f - 0.36f * k) * s, k % 2 == 0 ? body : back, glow * 0.7f);
                    view.Box(m, new Vector3(0f, 0.34f * s, 0.88f * s), new Vector3(0.5f, 0.3f, 0.35f) * s, new Color32(196, 168, 140, 255), glow);
                    Eyes(0.44f * s, 1.05f * s, 0.15f * s);
                    break;
                case Beast.Mite:
                    view.Box(m, new Vector3(0f, 0.45f * s + lift, 0f), new Vector3(0.8f, 0.6f, 1f) * s, body, glow);
                    Eyes(0.55f * s + lift, 0.5f * s, 0.2f * s);
                    break;
                case Beast.Brood:
                {
                    Legs(3, 0.55f * s, 0.3f * s);
                    float beat = 1f + 0.05f * Mathf.Sin(siege.Time * 6f + c.Side * 9f);
                    view.Box(m, new Vector3(0f, 0.72f * s, -0.15f * s), new Vector3(1.15f, 0.95f, 1.2f) * s * beat, body, glow);
                    for (int k = 0; k < 4; k++) view.Box(m, new Vector3((k % 2 - 0.5f) * 0.6f * s, 1.16f * s * beat, (k / 2 - 0.75f) * 0.6f * s), Vector3.one * 0.34f * s, Skins[(int)Beast.Mite], 0.25f);
                    view.Box(m, new Vector3(0f, 0.5f * s, 0.65f * s), new Vector3(0.6f, 0.45f, 0.5f) * s, back, glow);
                    Eyes(0.6f * s, 0.9f * s, 0.18f * s);
                    break;
                }
                default:
                    for (int k = 0; k < 5; k++)
                    {
                        // A long back that sways from side to side
                        float sway = 0.16f * Mathf.Sin(siege.Time * 3f - k * 0.9f), w = 1f - 0.16f * k;
                        view.Box(m, new Vector3(sway * k * 0.4f, 0.5f * w * s + 0.05f, (0.45f - 0.62f * k) * s), new Vector3(1.05f * w, 0.95f * w, 0.7f) * s, k % 2 == 0 ? body : back, glow * 0.6f);
                        view.Box(m, new Vector3(sway * k * 0.4f, 1.08f * w * s, (0.45f - 0.62f * k) * s), new Vector3(0.12f, 0.4f * w, 0.4f) * s, new Color32(230, 140, 80, 255), 0.3f);
                    }
                    view.Box(m, new Vector3(0f, 0.4f * s, 1f * s), new Vector3(0.85f, 0.5f, 0.6f) * s, back, glow * 0.6f);
                    Eyes(0.62f * s, 1.3f * s, 0.28f * s);
                    break;
            }
            // Life, only of those already hurt
            if (c.Life >= c.Most - 0.01f) return;
            var up = cam.transform.up;
            Vector3 right = cam.transform.right, head = At(c.At, s * 1.5f + 0.25f), from = head - right * 0.3f;
            float part = Mathf.Clamp01(c.Life / c.Most);
            Quad(from, right * 0.6f, up * 0.08f, new Color(0f, 0f, 0f, 0.6f));
            Quad(from, right * 0.6f * part, up * 0.08f, Color.Lerp(new Color(1f, 0.3f, 0.2f), new Color(0.5f, 0.95f, 0.45f), part));
        }

        void Quad(Vector3 a, Vector3 u, Vector3 v, Color c)
        {
            corners[0] = a;
            corners[1] = a + u;
            corners[2] = a + u + v;
            corners[3] = a + v;
            shapes.ConvexPolygon(corners, c);
        }

        void Draw(Shot s)
        {
            float a = Mathf.Clamp01(s.Age / s.Lasts);
            switch (s.Kind)
            {
                case TowerKind.Harpoon:
                {
                    Vector3 from = At(s.From, 0.8f), to = At(s.To, 0.25f);
                    Rod(Vector3.Lerp(from, to, Mathf.Max(0f, a - 0.35f)), Vector3.Lerp(from, to, a), 0.04f, new Color32(235, 235, 220, 255), 0.8f);
                    break;
                }
                case TowerKind.Coil:
                {
                    // Broken into pieces that jump about
                    Vector3 from = At(s.From, 0.7f), to = At(s.To, 0.3f), last = from;
                    for (int k = 1; k <= 5; k++)
                    {
                        var p = Vector3.Lerp(from, to, k / 5f);
                        if (k < 5) p += UnityEngine.Random.insideUnitSphere * 0.16f;
                        Rod(last, p, 0.045f * (1f - 0.6f * a), new Color32(170, 220, 255, 255), 2f);
                        last = p;
                    }
                    if (a < 0.6f) view.AddLamp(to + Vector3.up * 0.5f, 2.4f, new Color(0.5f, 0.9f, 1.7f) * (1f - a));
                    break;
                }
                case TowerKind.Mortar when s.From == s.To:
                {
                    view.AddLamp(At(s.To, 0.7f), 3.6f, new Color(2.2f, 1.1f, 0.4f) * (1f - a));
                    for (int k = 0; k < 12; k++)
                    {
                        float turn = k * 2.4f, r = s.Radius * a * (0.6f + 0.4f * Mathf.Sin(k * 7f));
                        view.Box(At(s.To) + new Vector3(Mathf.Cos(turn) * r, 0.15f + 0.8f * a * (1f - a) * (1f + k % 3), Mathf.Sin(turn) * r), Vector3.one * 0.2f * (1f - a), Color32.Lerp(new Color32(255, 214, 110, 255), new Color32(150, 70, 50, 255), a), 1f - a);
                    }
                    Ring(s.To, s.Radius * Mathf.Sqrt(a), 0.07f, new Color(1f, 0.7f, 0.35f, 0.5f * (1f - a)));
                    break;
                }
                case TowerKind.Mortar:
                {
                    var p = Vector3.Lerp(At(s.From, 0.9f), At(s.To, 0.1f), a) + Vector3.up * (4f * a * (1f - a) * 2.2f);
                    view.Box(Matrix4x4.TRS(p, Quaternion.Euler(a * 500f, 40f, 0f), Vector3.one), Vector3.zero, Vector3.one * 0.2f, new Color32(60, 60, 66, 255), 0.05f);
                    Ring(s.To, s.Radius, 0.04f, new Color(1f, 0.6f, 0.3f, 0.25f * a));
                    break;
                }
            }
        }

        void Beam(float strength)
        {
            // The torch gives light and shadows to a part of it; the wedge shows exactly who counts as lit
            Vector2 from = Coast.Middle(siege.Coast.Goal), way = siege.Beam;
            var eye = At(from, 3.1f);
            view.Torch(eye, (At(from + way * 11f) - eye).normalized, new Color(2.5f, 2.1f, 1.3f) * strength, 13f, 34f);
            Vector2 Turned(float degrees)
            {
                float r = degrees * Mathf.Deg2Rad, c = Mathf.Cos(r), s = Mathf.Sin(r);
                return new Vector2(way.x * c - way.y * s, way.x * s + way.y * c);
            }
            const int parts = 6, rings = 8;
            for (int k = 0; k < parts; k++)
            {
                Vector2 u = Turned(-Siege.BeamHalf + 2f * Siege.BeamHalf * k / parts), v = Turned(-Siege.BeamHalf + 2f * Siege.BeamHalf * (k + 1) / parts);
                for (int j = 0; j < rings; j++)
                {
                    float a = 0.8f + j * 3f, b = a + 3f;
                    corners[0] = At(from + u * a, 0.03f);
                    corners[1] = At(from + v * a, 0.03f);
                    corners[2] = At(from + v * b, 0.03f);
                    corners[3] = At(from + u * b, 0.03f);
                    shapes.ConvexPolygon(corners, new Color(1f, 0.9f, 0.6f, 0.11f * strength * (1f - 0.09f * j)));
                }
                // And the light itself, through the damp air
                fan[0] = eye;
                fan[1] = At(from + u * 22f, 0.3f);
                fan[2] = At(from + v * 22f, 0.3f);
                shapes.ConvexPolygon(fan, new Color(1f, 0.92f, 0.7f, 0.035f * strength));
            }
        }

        void Ring(Vector2 at, float radius, float thick, Color c)
        {
            const int n = 40;
            for (int k = 0; k < n; k++)
            {
                float a = 2f * Mathf.PI * k / n, b = 2f * Mathf.PI * (k + 1) / n;
                Vector2 u = new Vector2(Mathf.Cos(a), Mathf.Sin(a)), v = new Vector2(Mathf.Cos(b), Mathf.Sin(b));
                corners[0] = At(at + u * radius, 0.05f);
                corners[1] = At(at + v * radius, 0.05f);
                corners[2] = At(at + v * (radius - thick), 0.05f);
                corners[3] = At(at + u * (radius - thick), 0.05f);
                shapes.ConvexPolygon(corners, c);
            }
        }

        void Marks()
        {
            if (siege.Ending != Ending.None) return;
            if (showWay) Way(path, new Color(1f, 1f, 1f, 0.22f), true);
            if (chosen != null)
            {
                Ring(Coast.Middle(chosen.Cell), chosen.Range, 0.06f, new Color(1f, 0.9f, 0.5f, 0.8f));
                if (chosen.Type.Least > 0f) Ring(Coast.Middle(chosen.Cell), chosen.Type.Least, 0.04f, new Color(1f, 0.4f, 0.3f, 0.6f));
                return;
            }
            if (hover < 0 || autopilot || siege.TowerAt(hover) != null) return;
            // What the shore would be with a tower here
            if (hover != ghostFor)
            {
                ghostFor = hover;
                hoverFree = siege.CanBuild(hover);
                if (hoverFree) siege.Coast.Path(hover, ghost);
                else ghost.Clear();
            }
            var type = TowerType.All[picked];
            bool can = hoverFree && siege.Gold >= type.Cost;
            var c = can ? new Color(0.5f, 1f, 0.6f, 0.45f) : new Color(1f, 0.35f, 0.3f, 0.45f);
            var at = Coast.Middle(hover);
            Quad(At(at - Vector2.one * 0.46f, 0.06f), Vector3.right * 0.92f, Vector3.forward * 0.92f, c);
            c.a = 0.7f;
            Ring(at, type.Range, 0.05f, c);
            if (hoverFree) Way(ghost, new Color(1f, 0.75f, 0.3f, 0.5f), false);
        }

        void Way(List<int> cells, Color c, bool runs)
        {
            for (int k = 1; k < cells.Count; k++)
            {
                Vector2 a = Coast.Middle(cells[k - 1]), b = Coast.Middle(cells[k]), d = (b - a).normalized, side = new Vector2(-d.y, d.x);
                var p = Vector2.Lerp(a, b, runs ? Mathf.Repeat(Time.time * 0.8f, 1f) : 0.5f);
                fan[0] = At(p + d * 0.17f, 0.045f);
                fan[1] = At(p - d * 0.08f + side * 0.12f, 0.045f);
                fan[2] = At(p - d * 0.08f - side * 0.12f, 0.045f);
                shapes.ConvexPolygon(fan, c);
            }
        }

        // ───────────────────────────── GUI ─────────────────────────────

        static void Fill(Rect r, Color c)
        {
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        Rect Bar()
        {
            float sc = OverlayScale.Current, left = PanelGUI.LeftInset, right = Screen.width - PanelGUI.ScreenWidth, w = Mathf.Min(690f * sc, right - left - 16f * sc);
            return new Rect((left + right - w) / 2f, Screen.height - 74f * sc, w, 62f * sc);
        }

        bool OverBar(Vector2 mouse) => Bar().Contains(new Vector2(mouse.x, Screen.height - mouse.y));

        void OnGUI()
        {
            float sc = OverlayScale.Current;
            GUI.skin = LabSkin.Get(sc);
            float left = PanelGUI.LeftInset, right = Screen.width - PanelGUI.ScreenWidth, centre = (left + right) / 2f;
            var big = LabSkin.Label(20, sc, FontStyle.Bold, new Color(0.96f, 0.95f, 0.9f), TextAnchor.MiddleCenter);
            var small = LabSkin.Label(14, sc, FontStyle.Bold, new Color(0.86f, 0.88f, 0.9f), TextAnchor.MiddleCenter);
            void Top(float x, string label, float fill, Color c)
            {
                var r = new Rect(centre + (x - 95f) * sc, 14f * sc, 190f * sc, 26f * sc);
                Fill(r, new Color(0.03f, 0.05f, 0.08f, 0.75f));
                Fill(new Rect(r.x, r.yMax - 4f * sc, r.width * Mathf.Clamp01(fill), 4f * sc), c);
                GUI.Label(new Rect(r.x, r.y - 2f * sc, r.width, r.height), label, small);
            }
            Top(-200f, $"Light {siege.Lives}", siege.Lives / (float)Siege.Light, new Color(1f, 0.8f, 0.4f));
            Top(0f, $"Wave {siege.Wave} of {Siege.Waves}", siege.Wave / (float)Siege.Waves, new Color(0.5f, 0.8f, 1f));
            Top(200f, $"Gold {siege.Gold}", 0f, Color.clear);
            string hint = siege.Ending == Ending.Dawn ? $"Dawn, and the light still burns  ·  {siege.Killed} sent back  ·  N: another shore"
                : siege.Ending == Ending.Dark ? $"The light went out in wave {siege.Wave}  ·  Enter: again"
                : noteAge < 4f ? note : siege.Quiet && siege.Wave < Siege.Waves ? $"Next in {Mathf.Max(0f, siege.Rest):0} s: {Told(siege.Wave + 1)}" : "";
            if (hint != "") GUI.Label(new Rect(left, 46f * sc, right - left, 32f * sc), hint, big);

            var bar = Bar();
            float w = bar.width / 5f;
            for (int k = 0; k < 5; k++)
            {
                var type = TowerType.All[k];
                var r = new Rect(bar.x + k * w + 3f * sc, bar.y, w - 6f * sc, bar.height);
                bool on = k == picked && chosen == null && !autopilot;
                if (on) Fill(new Rect(r.x - 2f, r.y - 2f, r.width + 4f, r.height + 4f), new Color(1f, 0.78f, 0.3f, 0.95f));
                Fill(r, siege.Gold >= type.Cost ? new Color(0.1f, 0.14f, 0.2f, 0.95f) : new Color(0.09f, 0.09f, 0.11f, 0.95f));
                Fill(new Rect(r.x, r.y, 5f * sc, r.height), Tints[k]);
                GUI.Label(new Rect(r.x, r.y + 6f * sc, r.width, 26f * sc), $"{k + 1}  {type.Name}", small);
                GUI.Label(new Rect(r.x, r.y + 30f * sc, r.width, 26f * sc), type.Cost.ToString(), siege.Gold >= type.Cost ? small : LabSkin.Label(14, sc, FontStyle.Bold, new Color(0.9f, 0.4f, 0.35f), TextAnchor.MiddleCenter));
                if (Event.current.type != EventType.MouseDown || !r.Contains(Event.current.mousePosition) || autopilot) continue;
                picked = k;
                chosen = null;
            }
            Panel();
        }

        void Panel()
        {
            PanelGUI.Begin();
            PanelGUI.Title("Keep the Light", "Towers on the shore, the lamp in your hand");
            PanelGUI.Header("Night");
            int pick = PanelGUI.Toolbar(sea, SeaNames);
            if (pick != sea)
            {
                sea = pick;
                Enter();
            }
            autopilot = PanelGUI.Toggle("Autopilot (P)", autopilot);
            if (autopilot) PanelGUI.Value("Doing", warden.Doing);
            speed = 1 << PanelGUI.Toolbar(speed == 4 ? 2 : speed - 1, new[] { "×1", "×2", "×4 (F)" });
            showWay = PanelGUI.Toggle("Show the way they take (G)", showWay);
            if (siege.Ending == Ending.None && siege.Coming == 0 && siege.Wave < Siege.Waves && PanelGUI.Button(siege.Rest > 0f ? $"Call the wave now, +{Mathf.FloorToInt(siege.Rest)} gold (Space)" : "Call the next one too (Space)") && !autopilot) CallWave();
            if (PanelGUI.Button("Start again (Enter)")) Enter();
            if (PanelGUI.Button("Another shore (N)")) Next();

            if (chosen != null)
            {
                PanelGUI.Header($"{chosen.Type.Name}, level {chosen.Level}");
                PanelGUI.Muted(chosen.Type.Does);
                if (chosen.Kind == TowerKind.Spray) PanelGUI.Value("Leaves them at", $"{chosen.Slow * 100f:0} % speed");
                else
                {
                    PanelGUI.Value(chosen.Kind == TowerKind.Lens ? "Damage a second, hot" : "Damage", $"{chosen.Damage:0}");
                    PanelGUI.Value("Done so far", $"{chosen.Dealt:0}");
                }
                PanelGUI.Value("Reach", $"{chosen.Range:0.0} m");
                if (chosen.UpgradeCost > 0 && PanelGUI.Button($"Raise it, {chosen.UpgradeCost} (U)") && !autopilot) Raise();
                if (PanelGUI.Button($"Take it down, +{chosen.Worth} (X)") && !autopilot) siege.Sell(chosen);
            }
            else
            {
                PanelGUI.Header(TowerType.All[picked].Name);
                PanelGUI.Muted(TowerType.All[picked].Does);
            }

            PanelGUI.Header("The shore");
            PanelGUI.Value("Way to the light", $"{siege.Coast.Length:0.0} m");
            if (hover >= 0 && hover == ghostFor && hoverFree && !autopilot && chosen == null) PanelGUI.Value("With a tower there", $"{Length(ghost):0.0} m", new Color(1f, 0.78f, 0.35f));
            PanelGUI.Value("Towers · creatures", $"{siege.Towers.Count} · {siege.Creatures.Count}");
            PanelGUI.Muted($"Whatever stands in the beam takes {Siege.BeamBonus:0.0} times the damage. It follows the mouse, but it takes its time to turn.");
            PanelGUI.Header("Settings");
            sounds.Volume = PanelGUI.Slider("Sound", sounds.Volume, 0f, 1f, "0.00");
            PanelGUI.End();
        }

        static float Length(List<int> cells)
        {
            float d = 0f;
            for (int k = 1; k < cells.Count; k++) d += (Coast.Middle(cells[k]) - Coast.Middle(cells[k - 1])).magnitude;
            return d;
        }
    }
}
