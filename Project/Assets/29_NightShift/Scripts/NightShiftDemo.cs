// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using Prototypes.Shared;

namespace Prototypes.NightShift
{
    /// <summary> The basement of an archive with the power out, and something down there that listens </summary>
    [DemoScene("NS_NightShift")]
    public class NightShiftDemo : MonoBehaviour
    {
        Night night;
        Worker worker;
        ColumnsView view;
        Synth sounds;
        Camera cam;
        Texture2D mind;
        Color32[] texels;

        int seed = 1;
        float clock, yaw = 45f, pitch, sensitivity = 0.12f, noteAge = 9f, beat, mindAge, over, light1 = 1f;
        bool mouse, autopilot, showMind, torch, use, toss, flash, director = true;
        string note = "";
        Vector3 torchAim = Vector3.forward;

        void Awake()
        {
            view = new ColumnsView();
            sounds = Sounds.Create(gameObject);
            cam = Camera.main;
            if (cam != null)
            {
                cam.orthographic = false;
                cam.fieldOfView = 68f;
                cam.nearClipPlane = 0.05f;
                cam.farClipPlane = 80f;
                cam.backgroundColor = Color.black;
                if (cam.GetComponent<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();
            }
            mind = new Texture2D(Basement.Size, Basement.Size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, hideFlags = HideFlags.HideAndDontSave };
            texels = new Color32[Basement.Size * Basement.Size];
            autopilot = showMind = Array.IndexOf(Environment.GetCommandLineArgs(), "-nsBot") >= 0;
            Enter(seed);
        }

        void OnDestroy()
        {
            Mouse(false);
            view?.Dispose();
            sounds?.Dispose();
            Destroy(mind);
        }

        void Enter(int s)
        {
            seed = s;
            night = new Night(s) { Director = director };
            worker = new Worker(night);
            yaw = 45f;
            pitch = 0f;
            over = 0f;
            var b = night.Place;
            view.Build(Basement.Size, Basement.Size, (x, z) => b.World[x, z], (x, z, top) =>
            {
                switch (b.Fittings[x, z])
                {
                    case Fitting.Wall: return (new Color32(126, 132, 124, 255), ColumnsView.Pattern.Bricks);
                    case Fitting.Shelf: return (new Color32(150, 118, 82, 255), ColumnsView.Pattern.Planks);
                    case Fitting.Desk: return (new Color32(128, 88, 58, 255), ColumnsView.Pattern.Planks);
                    case Fitting.Box: return (new Color32(168, 138, 96, 255), ColumnsView.Pattern.None);
                    case Fitting.Locker: return (new Color32(74, 112, 116, 255), ColumnsView.Pattern.None);
                    case Fitting.Rubble: return (new Color32(110, 96, 84, 255), ColumnsView.Pattern.Planks);
                    default: return (new Color32(104, 106, 110, 255), ColumnsView.Pattern.Slabs);
                }
            });
            view.Sun(Vector3.up, Color.black, new Color(0.022f, 0.026f, 0.036f));
            view.Fog(Color.black, 6f, 34f);
            Say("The power is out. Find four fuses, set them in the box, and come back to the lift");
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
            if (LabInput.KeyDown(Key.P))
            {
                autopilot = !autopilot;
                if (autopilot) Mouse(false);
            }
            if (LabInput.KeyDown(Key.M)) showMind = !showMind;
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
            if (mouse && !took)
            {
                var d = LabInput.MouseDelta * sensitivity;
                yaw += d.x;
                pitch = Mathf.Clamp(pitch - d.y, -80f, 80f);
                torch |= LabInput.LeftDown;
                toss |= LabInput.RightDown;
            }
            torch |= LabInput.KeyDown(Key.T);
            use |= LabInput.KeyDown(Key.E);
            toss |= LabInput.KeyDown(Key.G);
            flash |= LabInput.KeyDown(Key.F);

            for (clock += dt; clock >= Night.Dt; clock -= Night.Dt)
            {
                Intent i;
                if (autopilot)
                {
                    i = worker.Think();
                    if (i.Look.sqrMagnitude > 0.1f)
                    {
                        float to = Mathf.Atan2(i.Look.x, i.Look.z) * Mathf.Rad2Deg, up = -Mathf.Asin(Mathf.Clamp(i.Look.normalized.y, -1f, 1f)) * Mathf.Rad2Deg;
                        yaw = Mathf.LerpAngle(yaw, to, night.Mood == Mood.Chase ? 0.3f : 0.12f);
                        pitch = Mathf.Lerp(pitch, up, 0.12f);
                    }
                }
                else
                {
                    float Axis(Key plus, Key minus) => (LabInput.KeyHeld(plus) ? 1f : 0f) - (LabInput.KeyHeld(minus) ? 1f : 0f);
                    i = new Intent
                    {
                        Move = Quaternion.Euler(0f, yaw, 0f) * new Vector3(Axis(Key.D, Key.A), 0f, Axis(Key.W, Key.S)), Look = Quaternion.Euler(pitch, yaw, 0f) * Vector3.forward,
                        Run = LabInput.Shift, Sneak = LabInput.KeyHeld(Key.C) || LabInput.KeyHeld(Key.LeftCtrl), Torch = torch, Use = use, Throw = toss, Flash = flash
                    };
                }
                night.Step(i);
                torch = use = toss = flash = false;
                foreach (var n in night.News) Hear(n);
            }
            Heart(dt);
            if (night.Ending != Ending.None && (over += dt) > 6f && autopilot) Enter(seed + 1);
        }

        void Hear(string n)
        {
            // What it does is heard from where the sound comes round the last corner, fainter the longer the way
            var to = night.Beast - night.Position;
            float near = Mathf.Clamp01(1.1f - Mathf.Max(0, night.Apart) / 20f), side = Vector3.Dot(to.normalized, Quaternion.Euler(0f, yaw, 0f) * Vector3.right) * 0.8f;
            float vary = 0.94f + 0.12f * Mathf.Repeat(night.Time * 7.31f, 1f);
            switch (n)
            {
                case "step": sounds.Play(n, 0.3f, 0f, vary); break;
                case "run": sounds.Play(n, 0.5f, 0f, vary); break;
                case "sneak": sounds.Play(n, 0.25f, 0f, vary); break;
                case "thud": sounds.Play(n, near * near, side, vary * (night.Mood == Mood.Chase ? 1.2f : 1f)); break;
                case "heard":
                case "leaves": sounds.Play("heard", near, side, n == "leaves" ? 0.75f : 1f); break;
                case "open": sounds.Play("door", near, side); break;
                case "seen": sounds.Play(n, 0.8f); break;
                case "caught": sounds.Play(n, 1f); break;
                case "can": sounds.Play(n, 0.7f); break;
                case "dazzled": sounds.Play("heard", near, side, 1.7f); break;
                default:
                    if (n.Contains(" "))
                    {
                        Say(n);
                        sounds.Play("fuse", 0.6f);
                    }
                    else sounds.Play(n, 0.6f, 0f, vary);
                    break;
            }
        }

        void Heart(float dt)
        {
            float fear = night.Ending != Ending.None ? 0f : night.Mood == Mood.Chase ? 1f : Mathf.Clamp01(1f - night.Apart / 14f);
            sounds.Hum(0.35f + 0.5f * fear, night.PowerOn ? 1.25f : 1f);
            if (fear < 0.15f) return;
            beat -= dt;
            if (beat > 0f) return;
            beat = Mathf.Lerp(1.15f, 0.42f, fear);
            sounds.Play("beat", 0.3f + 0.6f * fear);
        }

        // ───────────────────────────── Drawing ─────────────────────────────

        void LateUpdate()
        {
            if (cam == null) return;
            float dt = Time.deltaTime;
            var look = Quaternion.Euler(pitch, yaw, 0f);
            var eye = night.Eye;
            if (night.Hidden < 0) eye.y += Mathf.Sin(night.Stride * 3.9f) * (night.Running ? 0.055f : 0.03f);
            if (night.Ending == Ending.Caught)
            {
                // It turns you round
                var to = night.Beast + Vector3.up * 1.95f - eye;
                look = Quaternion.Slerp(look, Quaternion.LookRotation(to), Mathf.Clamp01(over * 4f)) * Quaternion.Euler(Mathf.Sin(over * 60f) * 2f, Mathf.Sin(over * 47f) * 2f, 0f);
            }
            cam.transform.SetPositionAndRotation(eye, look);

            view.Begin();
            var b = night.Place;
            float mid = Basement.Size / 2f;
            view.Box(new Vector3(mid, Basement.Ceiling + 0.1f, mid), new Vector3(Basement.Size, 0.2f, Basement.Size), new Color32(92, 94, 96, 255), 0f, ColumnsView.Pattern.Slabs);

            // The torch trails a little behind the eyes, and trembles when it is close
            torchAim = Vector3.Slerp(torchAim, look * Vector3.forward, 1f - Mathf.Exp(-14f * dt)).normalized;
            bool shaky = night.Apart >= 0 && night.Apart < 7 && night.Mood != Mood.Dazzled || night.Battery < 0.12f;
            float target = shaky && Mathf.PerlinNoise(Time.time * 13f, 0f) > 0.62f ? 0.25f : 1f;
            light1 = Mathf.Lerp(light1, target, 1f - Mathf.Exp(-30f * dt));
            bool lit = night.Torch && night.Hidden < 0 && night.Ending != Ending.Caught;
            float burst = Mathf.Clamp01(1f - night.FlashAge / 0.35f);
            var beam = new Color(1.5f, 1.38f, 1.12f) * (lit ? light1 : 0f) + new Color(6f, 6.4f, 7f) * burst;
            view.Torch(eye + look * new Vector3(0.18f, -0.22f, 0.05f), torchAim, beam, 25f + 14f * burst, 22f);

            Lights();
            Things();
            Creature();
            view.Render(b.World);
            Mind(dt);
        }

        void Lights()
        {
            var b = night.Place;
            var red = new Color(1.5f, 0.16f, 0.1f) * (0.75f + 0.25f * Mathf.Sin(Time.time * 5f));
            // A weak lamp over the lift and the box; with the power back, red ones at every crossing
            view.AddLamp(b.World.Top(b.Lift) + Vector3.up * 2.6f, 5f, night.PowerOn ? new Color(0.5f, 1.4f, 0.7f) : new Color(0.32f, 0.36f, 0.3f));
            view.AddLamp(b.World.Top(b.Panel) + Vector3.up * 2.4f, 4f, night.PowerOn ? red : new Color(0.75f, 0.45f, 0.12f) * (0.7f + 0.3f * Mathf.Sin(Time.time * 3f)));
            if (night.Ending == Ending.Caught) view.AddLamp(night.Beast + Vector3.up * 2.2f + (night.Position - night.Beast).normalized * 0.6f, 4f, new Color(1.4f, 0.3f, 0.2f));
            if (!night.PowerOn) return;
            foreach (var c in b.Lamps.OrderBy(c => (b.World.Top(c) - night.Position).sqrMagnitude).Take(6))
            {
                var at = b.World.Top(c) + new Vector3(0.5f, 2.8f, 0.5f);
                view.AddLamp(at, 9f, red);
                view.Box(at + Vector3.up * 0.1f, new Vector3(0.4f, 0.12f, 0.4f), new Color32(255, 60, 40, 255), 1.5f);
            }
        }

        void Things()
        {
            var b = night.Place;
            float bob = 0.04f * Mathf.Sin(Time.time * 2f);
            foreach (var c in night.Fuses)
            {
                var at = b.World.Top(c) + Vector3.up * (0.5f + bob);
                view.Box(at, new Vector3(0.12f, 0.34f, 0.12f), new Color32(240, 210, 120, 255), 0.35f);
                view.Box(at + Vector3.up * 0.19f, new Vector3(0.15f, 0.07f, 0.15f), new Color32(190, 190, 200, 255));
                view.Box(at + Vector3.down * 0.19f, new Vector3(0.15f, 0.07f, 0.15f), new Color32(190, 190, 200, 255));
            }
            foreach (var c in night.Batteries)
            {
                var at = b.World.Top(c) + Vector3.up * 0.12f;
                view.Box(at, new Vector3(0.12f, 0.2f, 0.12f), new Color32(60, 140, 220, 255), 0.25f);
                view.Box(at + Vector3.up * 0.12f, new Vector3(0.05f, 0.05f, 0.05f), new Color32(220, 220, 220, 255));
            }
            foreach (var c in night.CansLeft) Tin(b.World.Top(c) + Vector3.up * 0.1f, Quaternion.identity);
            foreach (var c in night.Thrown) Tin(c.At, c.Landed ? Quaternion.Euler(90f, 30f, 0f) : Quaternion.Euler(Time.time * 700f, 0f, 90f));

            // The box, open on its stand, with a light for each fuse in place
            var p = b.World.Top(b.Panel);
            view.Box(p + Vector3.up * 0.6f, new Vector3(0.12f, 1.2f, 0.12f), new Color32(70, 72, 78, 255));
            view.Box(p + Vector3.up * 1.35f, new Vector3(0.6f, 0.7f, 0.24f), new Color32(96, 104, 96, 255));
            for (int k = 0; k < Basement.Fuses; k++)
                foreach (float side in new[] { -0.13f, 0.13f })
                    view.Box(p + new Vector3(-0.2f + k * 0.133f, 1.4f, side), new Vector3(0.08f, 0.2f, 0.03f), k < night.Set ? new Color32(120, 255, 140, 255) : new Color32(120, 40, 30, 255), k < night.Set ? 1.2f : 0.5f);

            // The lift doors, in the corner of the building
            var l = b.World.Top(b.Lift);
            view.Box(l + new Vector3(-0.47f, 1.15f, 0f), new Vector3(0.06f, 2.3f, 0.98f), new Color32(150, 156, 164, 255));
            view.Box(l + new Vector3(-0.44f, 1.15f, 0f), new Vector3(0.05f, 2.3f, 0.03f), new Color32(30, 30, 34, 255));
            view.Box(l + new Vector3(-0.45f, 2.5f, 0f), new Vector3(0.06f, 0.18f, 0.5f), night.PowerOn ? new Color32(90, 255, 130, 255) : new Color32(140, 60, 40, 255), night.PowerOn ? 1.4f : 0.3f);

            foreach (var k in b.Lockers)
            {
                // The gap between the doors and the slits to look through
                var way = new Vector3(k.front.x - k.at.x, 0f, k.front.y - k.at.y);
                var side = Vector3.Cross(Vector3.up, way);
                var face = new Vector3(k.at.x + 0.5f, 0f, k.at.y + 0.5f) + way * 0.505f;
                Vector3 Size(float w, float h) => new Vector3(Mathf.Abs(side.x) * w + Mathf.Abs(way.x) * 0.02f, h, Mathf.Abs(side.z) * w + Mathf.Abs(way.z) * 0.02f);
                view.Box(face + Vector3.up * 1.1f, Size(0.025f, 2.1f), new Color32(20, 28, 30, 255));
                for (int s = -1; s <= 1; s += 2)
                {
                    for (int j = 0; j < 4; j++) view.Box(face + side * 0.24f * s + Vector3.up * (1.45f + j * 0.09f), Size(0.26f, 0.03f), new Color32(16, 22, 24, 255));
                    view.Box(face + side * 0.07f * s + way * 0.02f + Vector3.up * 1.05f, Size(0.03f, 0.2f), new Color32(170, 176, 180, 255));
                }
            }
        }

        void Tin(Vector3 at, Quaternion turn)
        {
            var m = Matrix4x4.TRS(at, turn, Vector3.one);
            view.Box(m, Vector3.zero, new Vector3(0.11f, 0.17f, 0.11f), new Color32(200, 60, 50, 255), 0.12f);
            view.Box(m, Vector3.up * 0.09f, new Vector3(0.1f, 0.02f, 0.1f), new Color32(200, 204, 210, 255));
        }

        static Matrix4x4 Joint(Matrix4x4 parent, Vector3 at, float x, float z = 0f) => parent * Matrix4x4.TRS(at, Quaternion.Euler(x, 0f, z), Vector3.one);

        /// <summary> Too tall and too thin, with arms that reach the floor </summary>
        void Creature()
        {
            var feet = night.Beast;
            if ((feet - night.Position).sqrMagnitude > 34f * 34f) return;
            view.AddBody(feet, 0.6f);
            bool chase = night.Mood == Mood.Chase, dazzled = night.Mood == Mood.Dazzled, listens = night.Mood == Mood.Listen;
            Color32 skin = new Color32(118, 108, 104, 255), dark = new Color32(66, 56, 56, 255), eye = new Color32(255, 236, 190, 255);
            float step = Mathf.Sin(night.BeastStride * 2.4f), breathe = Mathf.Sin(Time.time * 2.2f) * 0.03f;
            float bend = chase ? 34f : dazzled ? -14f : 16f;
            var facing = night.Ending == Ending.Caught ? night.Position - feet : night.Facing;
            facing.y = 0f;
            var root = Matrix4x4.TRS(feet, Quaternion.LookRotation(facing), Vector3.one);
            for (int s = -1; s <= 1; s += 2)
            {
                var hip = Joint(root, new Vector3(0.13f * s, 1.12f, 0f), step * s * (chase ? 42f : 24f));
                view.Box(hip, new Vector3(0f, -0.28f, 0f), new Vector3(0.13f, 0.58f, 0.14f), dark);
                var knee = Joint(hip, new Vector3(0f, -0.55f, 0f), Mathf.Max(0f, -step * s) * 50f + 8f);
                view.Box(knee, new Vector3(0f, -0.28f, 0f), new Vector3(0.1f, 0.58f, 0.11f), skin);
            }
            var trunk = Joint(root, new Vector3(0f, 1.1f, 0f), bend);
            view.Box(trunk, new Vector3(0f, 0.14f, 0f), new Vector3(0.3f, 0.3f, 0.2f), dark);
            view.Box(trunk, new Vector3(0f, 0.52f + breathe, 0f), new Vector3(0.42f, 0.52f, 0.25f), skin);
            for (int k = 0; k < 3; k++) view.Box(trunk, new Vector3(0f, 0.38f + k * 0.13f + breathe, 0.125f), new Vector3(0.34f, 0.035f, 0.02f), dark);
            for (int s = -1; s <= 1; s += 2)
            {
                float swing = night.Ending == Ending.Caught ? -120f : dazzled ? -150f + 10f * Mathf.Sin(Time.time * 20f + s) : chase ? -70f - step * s * 26f : -bend - step * s * 20f;
                var arm = Joint(trunk, new Vector3(0.27f * s, 0.72f, 0f), swing, 6f * s);
                view.Box(arm, new Vector3(0f, -0.32f, 0f), new Vector3(0.1f, 0.66f, 0.1f), skin);
                var elbow = Joint(arm, new Vector3(0f, -0.62f, 0f), chase ? -28f : -10f);
                view.Box(elbow, new Vector3(0f, -0.32f, 0f), new Vector3(0.08f, 0.66f, 0.08f), skin);
                for (int k = -1; k <= 1; k++) view.Box(Joint(elbow, new Vector3(0.035f * k, -0.64f, 0f), -14f, k * 9f), new Vector3(0f, -0.13f, 0f), new Vector3(0.022f, 0.28f, 0.022f), dark);
            }
            // The head tilts to listen
            var head = Joint(trunk, new Vector3(0f, 0.84f, 0.04f), -bend * 0.8f, listens ? 28f * Mathf.Sin(night.Clock * 5f) : 5f * Mathf.Sin(Time.time * 0.9f));
            view.Box(head, new Vector3(0f, 0.17f, 0.02f), new Vector3(0.24f, 0.36f, 0.26f), skin);
            view.Box(head, new Vector3(0f, 0.05f, 0.15f), new Vector3(0.15f, chase || night.Ending == Ending.Caught ? 0.15f : 0.04f, 0.02f), new Color32(20, 8, 8, 255));
            for (int s = -1; s <= 1; s += 2)
            {
                view.Box(head, new Vector3(0.06f * s, 0.21f, 0.145f), new Vector3(0.07f, 0.07f, 0.02f), new Color32(18, 14, 14, 255));
                if (!dazzled) view.Box(head, new Vector3(0.06f * s, 0.21f, 0.158f), new Vector3(0.028f, 0.028f, 0.01f), eye, chase ? 2.2f : 1f);
                // Ears like open hands
                view.Box(Joint(head, new Vector3(0.12f * s, 0.24f, -0.02f), 0f, -34f * s), new Vector3(0.05f * s, 0.12f, 0f), new Vector3(0.03f, 0.3f, 0.16f), skin);
            }
        }

        // ───────────────────────────── What it thinks ─────────────────────────────

        void Mind(float dt)
        {
            mindAge += dt;
            if (!showMind || mindAge < 0.1f) return;
            mindAge = 0f;
            var b = night.Place;
            float most = 1e-6f;
            foreach (float p in night.Belief.P) most = Mathf.Max(most, p);
            for (int z = 0; z < Basement.Size; z++)
                for (int x = 0; x < Basement.Size; x++)
                {
                    int i = z * Basement.Size + x;
                    var f = b.Fittings[x, z];
                    var c = f == Fitting.None ? new Color(0.09f, 0.1f, 0.13f) : f == Fitting.Locker ? new Color(0.2f, 0.42f, 0.44f) : f == Fitting.Wall ? new Color(0.36f, 0.38f, 0.42f) : new Color(0.3f, 0.26f, 0.22f);
                    c = Color.Lerp(c, new Color(1f, 0.25f, 0.1f), Mathf.Pow(night.Belief.P[i] / most, 0.45f) * 0.9f);
                    c.a = 0.92f;
                    texels[i] = c;
                }
            mind.SetPixels32(texels);
            mind.Apply(false);
        }

        // ───────────────────────────── GUI ─────────────────────────────

        static void Fill(Rect r, Color c)
        {
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        void OnGUI()
        {
            float sc = PanelGUI.Scale, centre = Screen.width / 2f;
            var style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, fontSize = Mathf.RoundToInt(18f * sc), normal = { textColor = new Color(0.92f, 0.92f, 0.88f) } };
            if (night.Hidden >= 0 && night.Ending == Ending.None)
            {
                // Through the slits of the locker
                float gap = Screen.height * 0.075f;
                Fill(new Rect(0f, 0f, Screen.width, Screen.height * 0.3f), Color.black);
                for (int k = 0; k < 4; k++) Fill(new Rect(0f, Screen.height * 0.3f + k * gap + gap * 0.62f, Screen.width, gap * 0.38f), Color.black);
                Fill(new Rect(0f, Screen.height * 0.3f + 4f * gap, Screen.width, Screen.height), Color.black);
            }
            if (night.Ending == Ending.Caught) Fill(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0f, 0f, 0f, Mathf.Clamp01(over - 1.1f)));
            if (night.Ending == Ending.Out) Fill(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0.75f, 0.85f, 0.78f, Mathf.Clamp01(over * 0.6f) * 0.8f));

            // Torch, breath, fuses and cans along the top
            Meter(new Rect(centre - 150f * sc, 18f * sc, 140f * sc, 7f * sc), night.Battery, new Color(1f, 0.86f, 0.45f));
            Meter(new Rect(centre + 10f * sc, 18f * sc, 140f * sc, 7f * sc), Mathf.Max(0f, night.Stamina), new Color(0.5f, 0.8f, 0.95f));
            for (int k = 0; k < Basement.Fuses; k++) Meter(new Rect(centre - 150f * sc + k * 22f * sc, 34f * sc, 14f * sc, 16f * sc), k < night.Set + night.Held ? 1f : 0f, k < night.Set ? new Color(0.45f, 1f, 0.55f) : new Color(0.95f, 0.8f, 0.4f));
            for (int k = 0; k < 3; k++) Meter(new Rect(centre + 10f * sc + k * 22f * sc, 34f * sc, 12f * sc, 16f * sc), k < night.Cans ? 1f : 0f, new Color(0.85f, 0.3f, 0.25f));
            // How close it is to noticing
            if (night.Seen > 0.02f && night.Ending == Ending.None) Meter(new Rect(centre - 50f * sc, 60f * sc, 100f * sc, 5f * sc), night.Seen, Color.Lerp(new Color(0.9f, 0.9f, 0.9f), new Color(1f, 0.15f, 0.1f), night.Seen));

            string hint = night.Ending == Ending.Caught ? over > 1.5f ? "It found you  ·  R: again  ·  N: another basement" : ""
                : night.Ending == Ending.Out ? $"Out in {night.Time:0} s  ·  N: another basement"
                : !autopilot && !mouse ? "Click to take the mouse  ·  Tab gives it back"
                : night.Hidden >= 0 ? "E: step out" : night.AtPanel && night.Held > 0 ? "E: set the fuses" : night.NearLocker >= 0 ? "E: hide" : "";
            if (night.Ending == Ending.Out) style.normal.textColor = new Color(0.1f, 0.14f, 0.12f);
            GUI.Label(new Rect(centre - 400f * sc, Screen.height * 0.6f, 800f * sc, 30f * sc), hint, style);
            if (noteAge < 5f && night.Ending == Ending.None) GUI.Label(new Rect(centre - 450f * sc, 84f * sc, 900f * sc, 30f * sc), note, style);

            if (showMind)
            {
                float size = 250f * sc, left = centre - size / 2f, top = Screen.height - size - 14f * sc, cell = size / Basement.Size;
                GUI.DrawTexture(new Rect(left, top, size, size), mind);
                void Dot(Vector3 at, float r, Color c) => Fill(new Rect(left + at.x * cell - r * cell, top + size - at.z * cell - r * cell, 2f * r * cell, 2f * r * cell), c);
                var b = night.Place;
                Dot(b.World.Top(b.Lift), 0.8f, new Color(0.4f, 1f, 0.6f));
                Dot(b.World.Top(b.Panel), 0.8f, new Color(1f, 0.7f, 0.2f));
                foreach (var f in night.Fuses) Dot(b.World.Top(f), 0.6f, new Color(1f, 0.95f, 0.5f));
                if (night.NoiseAge < 0.8f) Dot(night.NoiseAt, 0.5f + night.NoiseAge * 2f, new Color(1f, 1f, 1f, 0.5f * (1f - night.NoiseAge / 0.8f)));
                Dot(night.Beast, 0.9f, new Color(0.95f, 0.1f, 0.15f));
                Dot(night.Beast + night.Facing * 1.3f, 0.45f, new Color(0.95f, 0.1f, 0.15f));
                Dot(night.Position, 0.8f, new Color(0.4f, 0.8f, 1f));
            }

            PanelGUI.Begin();
            PanelGUI.Title("Night Shift", "It does not know where you are. It guesses");
            PanelGUI.Header("Night");
            bool auto = PanelGUI.Toggle("Autopilot (P)", autopilot);
            if (auto != autopilot)
            {
                autopilot = auto;
                Mouse(false);
            }
            if (autopilot) PanelGUI.Value("Doing", worker.Doing);
            PanelGUI.Value("Time · chases", $"{night.Time:0} s · {night.Chases}");
            if (PanelGUI.Button("Start again (R)")) Enter(seed);
            if (PanelGUI.Button("Another basement (N)")) Enter(seed + 1);
            PanelGUI.Header("The creature");
            showMind = PanelGUI.Toggle("Show what it believes (M)", showMind);
            if (showMind)
            {
                PanelGUI.Value("Mood", night.Mood.ToString());
                PanelGUI.Value("Metres away on foot", night.Apart.ToString());
                PanelGUI.Muted("Red is where it thinks you may be. The stain spreads as you could have walked; its eyes wipe it clean, noise gathers it. It cannot see into lockers, so doubt collects there.");
            }
            night.Awake = PanelGUI.Toggle("It hears and sees", night.Awake);
            director = night.Director = PanelGUI.Toggle("Director: rests between scares", director);
            PanelGUI.Header("Settings");
            sensitivity = PanelGUI.Slider("Mouse sensitivity", sensitivity, 0.03f, 0.4f, "0.00");
            sounds.Volume = PanelGUI.Slider("Sound", sounds.Volume, 0f, 1f, "0.00");
            PanelGUI.End();
        }

        static void Meter(Rect r, float fill, Color c)
        {
            Fill(new Rect(r.x - 2f, r.y - 2f, r.width + 4f, r.height + 4f), new Color(0.1f, 0.1f, 0.12f, 0.7f));
            Fill(new Rect(r.x, r.y, r.width * Mathf.Clamp01(fill), r.height), c);
        }
    }
}
