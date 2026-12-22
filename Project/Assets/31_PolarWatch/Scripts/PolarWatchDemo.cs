// Miguel Rodríguez Gallego
using System;
using UnityEngine;
using UnityEngine.InputSystem;
using Prototypes.Shared;

namespace Prototypes.PolarWatch
{
    /// <summary>
    ///     A night alone at the controls of a polar station. Things have come out of the ice, each led by one sense, and a small
    ///     generator that cannot keep everything on at once stands between them and the watch room
    /// </summary>
    [DemoScene("PW_PolarWatch")]
    public class PolarWatchDemo : MonoBehaviour
    {
        static readonly string[] Senses = { "Moves when nobody looks", "Goes to the brightest lamp", "Goes to the last loud noise", "Goes to the warmth" };
        static readonly Color[] Tints = { new Color(0.6f, 0.85f, 1f), new Color(1f, 0.85f, 0.4f), new Color(0.75f, 0.6f, 1f), new Color(1f, 0.45f, 0.25f) };
        static readonly string[] Sides = { "West", "North", "East" };

        readonly Vector3 eye = new Vector3(15.5f, 1.55f, 9.45f);
        readonly float[] door = new float[3], bang = new float[3];
        readonly bool[] scratched = new bool[3];
        Station place;
        Watch watch;
        Keeper keeper;
        ColumnsView view;
        Synth sounds;
        Camera cam;
        Texture2D lines, grain;

        int night = 1, seed = 1, shownBefore = -1;
        float clock, yaw, over, burst, noteAge = 9f, flicker = 1f;
        bool autopilot, truth;
        string note = "";

        void Awake()
        {
            place = new Station();
            view = new ColumnsView();
            sounds = Sounds.Create(gameObject);
            cam = Camera.main;
            if (cam != null)
            {
                cam.orthographic = false;
                cam.nearClipPlane = 0.05f;
                cam.farClipPlane = 80f;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Color.black;
                if (cam.GetComponent<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();
            }
            lines = new Texture2D(1, 4, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Repeat, hideFlags = HideFlags.HideAndDontSave };
            for (int y = 0; y < 4; y++) lines.SetPixel(0, y, new Color(0f, 0.03f, 0.02f, y < 2 ? 0.34f : 0.04f));
            lines.Apply();
            grain = new Texture2D(128, 128, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat, hideFlags = HideFlags.HideAndDontSave };
            var r = new System.Random(5);
            var texels = new Color32[128 * 128];
            for (int i = 0; i < texels.Length; i++)
            {
                byte v = (byte)r.Next(256);
                texels[i] = new Color32(v, v, v, 255);
            }
            grain.SetPixels32(texels);
            grain.Apply();
            view.Build(Station.Width, Station.Depth, (x, z) => place.Fittings[x, z] == Fitting.Hatch ? 0f : place.World[x, z], Look);
            view.Fog(new Color(0.012f, 0.018f, 0.026f), 7f, 26f);
            autopilot = Array.IndexOf(Environment.GetCommandLineArgs(), "-pwBot") >= 0;
            if (autopilot) night = 4;
            Enter();
            // For screenshots: start some way into the night
            string[] args = Environment.GetCommandLineArgs();
            int skip = Array.IndexOf(args, "-pwSkip");
            if (skip < 0 || skip + 1 >= args.Length || !float.TryParse(args[skip + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float ahead)) return;
            while (watch.Time < ahead && watch.Ending == Ending.None)
            {
                watch.Step();
                keeper.Think();
                foreach (string n in watch.News) Hear(n);
            }
        }

        void OnDestroy()
        {
            view?.Dispose();
            sounds?.Dispose();
            Destroy(lines);
            Destroy(grain);
        }

        (Color32, ColumnsView.Pattern) Look(int x, int z, bool top)
        {
            switch (place.Fittings[x, z])
            {
                case Fitting.Wall: return (new Color32(132, 146, 152, 255), ColumnsView.Pattern.Slabs);
                case Fitting.Crate: return (new Color32(196, 128, 58, 255), ColumnsView.Pattern.Planks);
                case Fitting.Planter: return top ? (new Color32(66, 130, 62, 255), ColumnsView.Pattern.None) : (new Color32(120, 98, 74, 255), ColumnsView.Pattern.Planks);
                case Fitting.Machine: return (new Color32(150, 62, 48, 255), ColumnsView.Pattern.Slabs);
                case Fitting.Rack: return (new Color32(82, 96, 112, 255), ColumnsView.Pattern.Planks);
                case Fitting.Ice: return (new Color32(150, 205, 230, 255), ColumnsView.Pattern.None);
                case Fitting.Snow: return (new Color32(210, 222, 236, 255), ColumnsView.Pattern.None);
                default: return (new Color32(104, 110, 116, 255), ColumnsView.Pattern.Slabs);
            }
        }

        void Enter()
        {
            for (int s = 0; s < 3; s++)
            {
                door[s] = bang[s] = 0f;
                scratched[s] = false;
                place.World[place.Hatches[s]] = 0f;
            }
            watch = new Watch(place, night, seed);
            keeper = new Keeper(watch);
            over = 0f;
            Say(night == 1 ? "The plane lands at dawn. Keep the hatches, the heat and the fuel until then" : $"Night {night}");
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
            burst = Mathf.Max(0f, burst - dt * 3f);
            if (LabInput.KeyDown(Key.P)) autopilot = !autopilot;
            if (LabInput.KeyDown(Key.M)) truth = !truth;
            if (LabInput.KeyDown(Key.N)) Next();
            if (LabInput.KeyDown(Key.Enter) || LabInput.KeyDown(Key.R)) Again();
            if (!autopilot) Hands();

            for (clock += dt; clock >= Watch.Dt; clock -= Watch.Dt)
            {
                watch.Step();
                if (autopilot) keeper.Think();
                foreach (string n in watch.News) Hear(n);
            }
            for (int s = 0; s < 3; s++)
            {
                door[s] = Mathf.MoveTowards(door[s], watch.Shut[s] ? 1f : 0f, dt * (watch.Shut[s] ? 5f : 1.8f));
                place.World[place.Hatches[s]] = watch.Shut[s] && door[s] > 0.9f ? Station.Ceiling : 0f;
                bang[s] = Mathf.Max(0f, bang[s] - dt * 3f);
            }
            int shown = watch.Monitor ? watch.Camera : -1;
            if (shown != shownBefore)
            {
                burst = shown >= 0 ? 1f : 0f;
                sounds.Play(shown >= 0 ? "static" : "click", 0.5f);
                shownBefore = shown;
            }
            sounds.Hum(watch.Powered ? 0.45f : 0.18f, watch.Powered ? 0.9f + 0.05f * watch.Load : 0.5f);
            if (watch.Ending == Ending.None) return;
            over += dt;
            if (autopilot && over > 6f)
            {
                if (watch.Ending == Ending.Dawn) Next();
                else Again();
            }
        }

        void Again()
        {
            seed++;
            Enter();
        }

        void Next()
        {
            night = night % 5 + 1;
            Enter();
        }

        void Hands()
        {
            if (LabInput.KeyDown(Key.A)) watch.Hatch(0);
            if (LabInput.KeyDown(Key.W)) watch.Hatch(1);
            if (LabInput.KeyDown(Key.D)) watch.Hatch(2);
            if (LabInput.KeyDown(Key.Q)) watch.ToggleHeater();
            if (LabInput.KeyDown(Key.Space)) ToggleMonitor();
            for (int k = 0; k < 10; k++)
                if (LabInput.KeyDown(Key.Digit1 + k)) Turn(k + 1);
            if (!watch.Monitor) return;
            if (LabInput.KeyDown(Key.L)) watch.ToggleLamp(watch.Camera);
            if (LabInput.KeyDown(Key.F)) watch.Speak(watch.Camera);
        }

        void ToggleMonitor()
        {
            if (watch.Powered && watch.Ending == Ending.None) watch.Monitor = !watch.Monitor;
        }

        void Turn(int room)
        {
            if (!watch.Powered || watch.Ending != Ending.None) return;
            watch.Monitor = true;
            watch.Camera = room;
        }

        void Hear(string n)
        {
            int side = n[n.Length - 1] - '0';
            float pan = side >= 0 && side < 3 ? (side - 1) * 0.85f : 0f;
            if (n.StartsWith("scratch"))
            {
                scratched[side] = true;
                sounds.Play("scratch", 0.9f, pan, 0.85f + 0.1f * side);
                Say($"Something is at the {Sides[side].ToLowerInvariant()} hatch");
            }
            else if (n.StartsWith("leaves"))
            {
                scratched[side] = false;
                sounds.Play("leaves", 0.7f, pan);
            }
            else if (n.StartsWith("shut"))
            {
                bang[side] = 1f;
                sounds.Play("shut", 0.8f, pan);
            }
            else if (n.StartsWith("open")) sounds.Play("open", 0.6f, pan);
            else
                switch (n)
                {
                    case "lamp":
                    case "heater": sounds.Play("click", 0.7f); break;
                    case "trip":
                        sounds.Play(n, 0.9f);
                        Say("Too much at once: the generator tripped");
                        break;
                    case "empty":
                        sounds.Play("trip", 0.9f);
                        Say("Out of fuel. Nothing will shut now");
                        break;
                    case "smash":
                        sounds.Play(n, 0.6f);
                        Say("A lamp was broken");
                        break;
                    default: sounds.Play(n, 0.9f); break;
                }
        }

        // ───────────────────────────── Drawing ─────────────────────────────

        void LateUpdate()
        {
            if (cam == null) return;
            float dt = Time.deltaTime;
            bool feed = watch.Monitor && watch.Ending == Ending.None;
            view.Begin();
            float mid = Station.Width / 2f, deep = Station.Depth / 2f;
            view.Box(new Vector3(mid, Station.Ceiling + 0.1f, deep), new Vector3(Station.Width, 0.2f, Station.Depth), new Color32(96, 106, 112, 255), 0f, ColumnsView.Pattern.Slabs);
            view.Sun(Vector3.up, Color.black, new Color(0.016f, 0.021f, 0.03f));
            flicker = Mathf.Lerp(flicker, watch.Powered ? Mathf.PerlinNoise(Time.time * 9f, 0f) > 0.75f && watch.Load > Watch.Capacity - 1f ? 0.5f : 1f : 0f, 1f - Mathf.Exp(-18f * dt));

            if (feed) Feed();
            else Desk(dt);
            Hatches();
            Fixtures();
            foreach (var t in watch.Things) Creature(t);
            view.Render(place.World);
        }

        void Feed()
        {
            var r = place.Room[watch.Camera];
            var to = place.World.Top(r.Spot) + Vector3.up * (r.Id <= Station.East ? 1.25f : 0.7f) - r.Camera;
            var look = Quaternion.LookRotation(to) * Quaternion.Euler(0f, 5f * Mathf.Sin(Time.time * 0.35f), 0f);
            cam.fieldOfView = r.Id <= Station.East ? 88f : 74f;
            cam.transform.SetPositionAndRotation(r.Camera, look);
            view.Torch(r.Camera, look * Vector3.forward, new Color(0.55f, 0.75f, 0.68f) * 1.5f, 62f, 15f);
            if (watch.Lamp[r.Id]) view.AddLamp(r.Lamp, 9f, new Color(2.1f, 1.6f, 0.9f));
            for (int n = 1; n < Station.Rooms; n++)
                if (n != r.Id && watch.Lamp[n]) view.AddLamp(place.Room[n].Lamp, 9f, new Color(2.1f, 1.6f, 0.9f));
        }

        void Desk(float dt)
        {
            float want = Mathf.Clamp((LabInput.MousePosition.x / Mathf.Max(1, Screen.width) - 0.5f) * 150f, -62f, 62f);
            if (autopilot || watch.Ending != Ending.None)
            {
                want = 9f * Mathf.Sin(Time.time * 0.4f);
                for (int s = 0; s < 3; s++)
                    if (scratched[s]) want = (s - 1) * 48f;
            }
            yaw = Mathf.LerpAngle(yaw, want, 1f - Mathf.Exp(-6f * dt));
            var look = Quaternion.Euler(4f, yaw, 0f);
            if (watch.Ending == Ending.Taken) look = Quaternion.Slerp(look, Quaternion.LookRotation(Lunge() + Vector3.up * 1.5f - eye), Mathf.Clamp01(over * 5f)) * Quaternion.Euler(Mathf.Sin(over * 61f) * 2f, Mathf.Sin(over * 47f) * 2f, 0f);
            cam.fieldOfView = 70f;
            cam.transform.SetPositionAndRotation(eye + new Vector3(0f, 0.012f * Mathf.Sin(Time.time * 1.4f), 0f), look);
            view.Torch(Vector3.zero, Vector3.forward, Color.black, 10f, 1f);

            // A desk lamp, a glow from the heater, and a weak bulb in each airlock
            view.AddLamp(new Vector3(14.2f, 1.75f, 10.6f), 6.5f, new Color(1.25f, 0.95f, 0.6f) * flicker);
            view.AddLamp(new Vector3(17.2f, 0.7f, 9.9f), 3.5f, new Color(1.6f, 0.45f, 0.14f) * (watch.Heater && watch.Powered ? 1f : 0f));
            for (int s = 0; s < 3; s++)
            {
                var c = scratched[s] ? new Color(1.5f, 0.25f, 0.16f) * (0.7f + 0.3f * Mathf.Sin(Time.time * 7f)) : new Color(0.32f, 0.5f, 0.62f);
                view.AddLamp(place.Room[s + 1].Lamp, 5f, c * (watch.Powered ? 1f : 0.35f));
            }
            if (watch.Ending == Ending.Taken) view.AddLamp(eye + look * new Vector3(0f, 0.3f, 0.3f), 3.5f, new Color(0.9f, 0.75f, 0.65f));
            if (watch.Ending == Ending.Dawn) view.Sun(new Vector3(0.3f, 1f, -0.4f), Color.black, Color.Lerp(new Color(0.016f, 0.021f, 0.03f), new Color(0.55f, 0.42f, 0.36f), over * 0.4f));
        }

        void Hatches()
        {
            for (int s = 0; s < 3; s++)
            {
                var c = place.Hatches[s];
                var at = new Vector3(c.x + 0.5f, 0f, c.y + 0.5f);
                float low = Station.Ceiling * (1f - door[s]) + 0.02f * bang[s];
                bool turned = s != 1;
                Vector3 Size(float across, float h, float thick) => turned ? new Vector3(thick, h, across) : new Vector3(across, h, thick);
                if (door[s] > 0.01f)
                {
                    float h = Station.Ceiling;
                    view.Box(at + Vector3.up * (low + h / 2f), Size(0.98f, h, 0.3f), new Color32(176, 184, 188, 255), 0f, ColumnsView.Pattern.Slabs);
                    for (int k = 0; k < 4; k++) view.Box(at + Vector3.up * (low + 0.12f + k * 0.18f), Size(0.99f, 0.08f, 0.32f), k % 2 == 0 ? new Color32(236, 178, 40, 255) : new Color32(40, 40, 42, 255));
                }
                // A frame with a light over it: green open, amber shut, red with something behind it
                var inside = Vector3.Normalize(new Vector3(15.5f, 0f, 11.5f) - at);
                var light = !watch.Powered ? new Color32(40, 40, 44, 255) : scratched[s] ? new Color32(255, 50, 40, 255) : watch.Shut[s] ? new Color32(255, 180, 50, 255) : new Color32(70, 230, 130, 255);
                view.Box(at + inside * 0.52f + Vector3.up * 2.55f, Size(0.5f, 0.1f, 0.06f), light, watch.Powered ? 1.6f : 0f);
            }
        }

        void Fixtures()
        {
            // The desk and its instruments
            var wood = new Color32(92, 76, 62, 255);
            var steel = new Color32(70, 80, 90, 255);
            view.Box(new Vector3(15.5f, 0.78f, 10.55f), new Vector3(3.1f, 0.06f, 0.75f), wood, 0f, ColumnsView.Pattern.Planks);
            view.Box(new Vector3(14.05f, 0.39f, 10.55f), new Vector3(0.08f, 0.76f, 0.7f), steel);
            view.Box(new Vector3(16.95f, 0.39f, 10.55f), new Vector3(0.08f, 0.76f, 0.7f), steel);
            var tilt = Matrix4x4.TRS(new Vector3(15.5f, 0.99f, 10.65f), Quaternion.Euler(-14f, 0f, 0f), Vector3.one);
            view.Box(tilt, Vector3.zero, new Vector3(0.74f, 0.46f, 0.12f), steel);
            view.Box(tilt, new Vector3(0f, 0f, -0.065f), new Vector3(0.64f, 0.37f, 0.01f), watch.Powered ? new Color32(24, 58, 54, 255) : new Color32(12, 16, 18, 255), watch.Powered ? 0.3f : 0f);
            // The station drawn on the small screen
            if (watch.Powered)
                foreach (var r in place.Room)
                {
                    bool alarm = r.Id >= Station.West && r.Id <= Station.East && scratched[r.Id - 1];
                    view.Box(tilt, new Vector3((r.Area.center.x / Station.Width - 0.5f) * 0.58f, (r.Area.center.y / Station.Depth - 0.5f) * 0.33f, -0.072f),
                        new Vector3(r.Area.width / (float)Station.Width * 0.54f, r.Area.height / (float)Station.Depth * 0.3f, 0.004f),
                        alarm ? new Color32(255, 60, 40, 255) : watch.Lamp[r.Id] ? new Color32(255, 200, 90, 255) : new Color32(120, 230, 190, 255), 0.9f);
                }
            for (int k = 0; k < 6; k++)
            {
                bool on = watch.Powered && watch.Load > k + 0.5f;
                view.Box(new Vector3(16.15f + k * 0.11f, 0.87f, 10.5f), new Vector3(0.07f, 0.12f, 0.07f), on ? k > 4 ? new Color32(255, 80, 50, 255) : new Color32(110, 230, 140, 255) : new Color32(36, 42, 46, 255), on ? 1f : 0f);
            }
            view.Box(new Vector3(14.2f, 1.02f, 10.7f), new Vector3(0.05f, 0.44f, 0.05f), steel);
            view.Box(new Vector3(14.2f, 1.28f, 10.65f), new Vector3(0.3f, 0.1f, 0.22f), new Color32(200, 160, 80, 255), 0.5f * flicker);
            view.Box(new Vector3(14.65f, 0.86f, 10.42f), new Vector3(0.1f, 0.12f, 0.1f), new Color32(200, 60, 50, 255));
            // The heater, with bars that glow
            view.Box(new Vector3(17.6f, 0.45f, 9.9f), new Vector3(0.3f, 0.8f, 0.9f), steel);
            bool hot = watch.Heater && watch.Powered;
            for (int k = 0; k < 4; k++) view.Box(new Vector3(17.43f, 0.2f + k * 0.17f, 9.9f), new Vector3(0.04f, 0.05f, 0.75f), hot ? new Color32(255, 110, 40, 255) : new Color32(60, 44, 40, 255), hot ? 1.8f : 0f);
            // Lamps and speakers in the rooms
            for (int r = 1; r < Station.Rooms; r++)
            {
                var room = place.Room[r];
                bool lit = watch.Lamp[r], broken = watch.LampBroken[r] > 0f;
                view.Box(room.Lamp + Vector3.up * 0.2f, new Vector3(0.5f, 0.1f, 0.18f), broken ? new Color32(40, 36, 34, 255) : new Color32(255, 226, 160, 255), lit ? 2f : broken ? 0f : 0.05f);
                if (r > Station.East) view.Box(new Vector3(room.Area.xMin + 0.3f, 2.4f, room.Area.yMax - 0.1f), new Vector3(0.4f, 0.4f, 0.18f), new Color32(38, 40, 44, 255), watch.NoiseRoom == r && watch.NoiseAge < 1.2f ? 0.8f : 0f);
            }
        }

        // ───────────────────────────── What came out of the ice ─────────────────────────────

        static Matrix4x4 Joint(Matrix4x4 parent, Vector3 at, float x, float z = 0f, float y = 0f) => parent * Matrix4x4.TRS(at, Quaternion.Euler(x, y, z), Vector3.one);

        /// <summary> Where the one that came in is during the last second </summary>
        Vector3 Lunge()
        {
            var t = watch.Taker;
            var from = place.World.Top(place.Room[t.Room].Spot);
            var to = eye + (from - eye).normalized * 0.95f;
            to.y = 0f;
            return Vector3.Lerp(from, to, Mathf.Clamp01(over * 2.4f));
        }

        void Creature(Thing t)
        {
            var feet = watch.Position(t, out var facing);
            if (t == watch.Taker)
            {
                feet = Lunge();
                facing = eye - feet;
                facing.y = 0f;
            }
            // Only what the current view could show
            if ((feet - cam.transform.position).sqrMagnitude > 18f * 18f) return;
            view.AddBody(feet, 0.6f);
            var root = Matrix4x4.TRS(feet, Quaternion.LookRotation(facing), Vector3.one);
            float walk = t.Moving && !t.Frozen ? Mathf.Sin(t.Share * place.Length(t.Room, t.To) * 4f) : 0f;
            float now = t.Frozen ? 0f : Time.time;
            switch (t.Kind)
            {
                case Kind.Rime: Rime(root, walk, t); break;
                case Kind.Lantern: Lantern(root, walk, now); break;
                case Kind.Echo: Echo(root, walk, now); break;
                default: Thaw(root, walk, now); break;
            }
        }

        /// <summary> A figure of splintered ice, stopped halfway through a step; every stop is another pose </summary>
        void Rime(Matrix4x4 root, float walk, Thing t)
        {
            Color32 ice = new Color32(170, 214, 240, 255), deep = new Color32(84, 132, 176, 255);
            float pose = t.Moving ? walk : Mathf.Sin(t.Room * 2.4f + 1f);
            for (int s = -1; s <= 1; s += 2)
            {
                var hip = Joint(root, new Vector3(0.14f * s, 0.95f, 0f), pose * s * 32f);
                view.Box(hip, new Vector3(0f, -0.24f, 0f), new Vector3(0.15f, 0.5f, 0.16f), deep, 0.08f);
                view.Box(Joint(hip, new Vector3(0f, -0.47f, 0f), 14f), new Vector3(0f, -0.23f, 0f), new Vector3(0.11f, 0.5f, 0.12f), ice, 0.08f);
            }
            var trunk = Joint(root, new Vector3(0f, 0.95f, 0f), 12f, pose * 8f);
            view.Box(trunk, new Vector3(0f, 0.36f, 0f), new Vector3(0.42f, 0.7f, 0.26f), ice, 0.08f);
            for (int k = 0; k < 7; k++)
            {
                float a = k * 51f;
                view.Box(Joint(trunk, new Vector3(0.16f * Mathf.Sin(a), 0.35f + 0.06f * k, -0.1f), -58f + 9f * k, 24f * Mathf.Sin(a * 1.7f)), new Vector3(0f, 0.2f, 0f), new Vector3(0.07f, 0.46f - 0.03f * k, 0.07f), k % 2 == 0 ? ice : deep, 0.12f);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                var arm = Joint(trunk, new Vector3(0.27f * s, 0.62f, 0f), -52f - 45f * pose * s, 10f * s);
                view.Box(arm, new Vector3(0f, -0.26f, 0f), new Vector3(0.1f, 0.54f, 0.1f), deep, 0.08f);
                view.Box(Joint(arm, new Vector3(0f, -0.52f, 0f), -34f), new Vector3(0f, -0.3f, 0f), new Vector3(0.07f, 0.62f, 0.07f), ice, 0.12f);
            }
            var head = Joint(trunk, new Vector3(0f, 0.78f, 0.03f), -8f, 14f * pose);
            view.Box(head, new Vector3(0f, 0.14f, 0f), new Vector3(0.22f, 0.3f, 0.22f), ice, 0.1f);
            view.Box(head, new Vector3(0f, 0.16f, 0.115f), new Vector3(0.17f, 0.05f, 0.01f), new Color32(14, 24, 36, 255));
            view.Box(Joint(head, new Vector3(0f, 0.28f, -0.03f), -30f), new Vector3(0f, 0.12f, 0f), new Vector3(0.06f, 0.3f, 0.06f), deep, 0.12f);
        }

        /// <summary> Tall and winged, with a pale disc for a face that gives back the light it came for </summary>
        void Lantern(Matrix4x4 root, float walk, float now)
        {
            Color32 dust = new Color32(120, 104, 84, 255), dark = new Color32(58, 50, 46, 255), face = new Color32(255, 226, 150, 255);
            float hover = 0.12f + 0.05f * Mathf.Sin(now * 2.1f), beat = Mathf.Sin(now * 9f);
            var body = Joint(root, new Vector3(0f, 1.2f + hover, 0f), 10f);
            view.Box(body, Vector3.zero, new Vector3(0.26f, 1.0f, 0.24f), dark);
            for (int k = 0; k < 4; k++) view.Box(body, new Vector3(0f, -0.4f + k * 0.2f, 0f), new Vector3(0.3f, 0.06f, 0.28f), dust);
            for (int s = -1; s <= 1; s += 2)
                for (int k = 0; k < 3; k++)
                {
                    var wing = Joint(body, new Vector3(0.12f * s, 0.35f - 0.3f * k, -0.08f), 0f, (14f - 26f * k) * s, (38f + 14f * beat) * s);
                    view.Box(wing, new Vector3(0.36f * s, 0f, 0f), new Vector3(0.7f - 0.12f * k, 0.3f, 0.02f), dust, 0.05f);
                    view.Box(wing, new Vector3(0.42f * s, 0f, 0.015f), new Vector3(0.13f, 0.13f, 0.01f), face, 0.5f);
                }
            for (int s = -1; s <= 1; s += 2)
                view.Box(Joint(body, new Vector3(0.07f * s, -0.45f, 0.05f), 20f + 18f * walk * s), new Vector3(0f, -0.38f, 0f), new Vector3(0.05f, 0.8f, 0.05f), dark);
            var head = Joint(body, new Vector3(0f, 0.6f, 0.06f), 6f * Mathf.Sin(now * 1.3f), 10f * Mathf.Sin(now * 0.8f));
            view.Box(head, new Vector3(0f, 0.12f, 0f), new Vector3(0.36f, 0.36f, 0.06f), dark);
            view.Box(head, new Vector3(0f, 0.12f, 0.035f), new Vector3(0.28f, 0.28f, 0.02f), face, 0.9f);
            for (int s = -1; s <= 1; s += 2)
            {
                view.Box(head, new Vector3(0.07f * s, 0.15f, 0.05f), new Vector3(0.05f, 0.09f, 0.01f), new Color32(20, 14, 8, 255));
                view.Box(Joint(head, new Vector3(0.1f * s, 0.3f, 0f), -20f, -28f * s), new Vector3(0f, 0.2f, 0f), new Vector3(0.03f, 0.42f, 0.09f), dust);
            }
        }

        /// <summary> Low, on four long limbs, blind, and mostly ears </summary>
        void Echo(Matrix4x4 root, float walk, float now)
        {
            Color32 hide = new Color32(116, 98, 132, 255), dark = new Color32(54, 44, 66, 255), inner = new Color32(214, 130, 150, 255);
            var body = Joint(root, new Vector3(0f, 0.72f + 0.02f * Mathf.Sin(now * 2.6f), 0f), 0f);
            view.Box(body, new Vector3(0f, 0f, 0.28f), new Vector3(0.36f, 0.32f, 0.5f), hide);
            view.Box(body, new Vector3(0f, -0.04f, -0.25f), new Vector3(0.28f, 0.24f, 0.62f), hide);
            for (int k = 0; k < 6; k++) view.Box(body, new Vector3(0f, 0.17f - 0.012f * k, 0.42f - k * 0.18f), new Vector3(0.06f, 0.08f, 0.09f), dark);
            for (int f = -1; f <= 1; f += 2)
                for (int s = -1; s <= 1; s += 2)
                {
                    var leg = Joint(body, new Vector3(0.18f * s, 0f, f * 0.38f), walk * s * f * 34f - 24f * f, 24f * s);
                    view.Box(leg, new Vector3(0f, -0.02f, 0f), new Vector3(0.1f, 0.5f, 0.1f), hide);
                    var shin = Joint(leg, new Vector3(0f, -0.24f, 0f), 26f * f, -30f * s);
                    view.Box(shin, new Vector3(0f, -0.26f, 0f), new Vector3(0.06f, 0.56f, 0.06f), dark);
                }
            float turn = 24f * Mathf.Sin(now * 1.1f);
            var head = Joint(body, new Vector3(0f, 0.16f, 0.56f), -6f, 12f * Mathf.Sin(now * 0.7f), turn);
            view.Box(head, new Vector3(0f, 0.04f, 0.12f), new Vector3(0.2f, 0.18f, 0.34f), hide);
            view.Box(head, new Vector3(0f, -0.05f, 0.28f), new Vector3(0.16f, 0.03f, 0.1f), new Color32(236, 226, 214, 255), 0.1f);
            for (int s = -1; s <= 1; s += 2)
            {
                var ear = Joint(head, new Vector3(0.1f * s, 0.12f, 0f), 8f * Mathf.Sin(now * 5f + s), -40f * s, 18f * s);
                view.Box(ear, new Vector3(0f, 0.3f, 0f), new Vector3(0.34f, 0.6f, 0.04f), hide);
                view.Box(ear, new Vector3(0f, 0.3f, 0.025f), new Vector3(0.22f, 0.46f, 0.01f), inner, 0.12f);
            }
        }

        /// <summary> A heavy heap that steams and drips, with embers between its ribs </summary>
        void Thaw(Matrix4x4 root, float walk, float now)
        {
            Color32 wet = new Color32(74, 82, 88, 255), dark = new Color32(38, 42, 48, 255), ember = new Color32(255, 104, 34, 255);
            float breathe = 0.04f * Mathf.Sin(now * 1.6f), glow = 1.1f + 0.4f * Mathf.Sin(now * 1.6f);
            for (int s = -1; s <= 1; s += 2) view.Box(Joint(root, new Vector3(0.26f * s, 0.55f, 0f), walk * s * 18f), new Vector3(0f, -0.26f, 0f), new Vector3(0.28f, 0.58f, 0.32f), dark);
            var body = Joint(root, new Vector3(0f, 0.55f, 0f), 14f, walk * 5f);
            view.Box(body, new Vector3(0f, 0.42f, 0f), new Vector3(0.86f + breathe, 0.86f, 0.6f + breathe), wet);
            view.Box(body, new Vector3(0f, 0.84f, -0.08f), new Vector3(0.68f, 0.3f, 0.56f), dark);
            for (int k = 0; k < 4; k++) view.Box(body, new Vector3(0f, 0.16f + k * 0.15f, 0.305f + breathe / 2f), new Vector3(0.5f - 0.05f * k, 0.05f, 0.02f), ember, glow);
            for (int s = -1; s <= 1; s += 2)
            {
                var arm = Joint(body, new Vector3(0.5f * s, 0.72f, 0.05f), -18f - walk * s * 22f, 9f * s);
                view.Box(arm, new Vector3(0f, -0.4f, 0f), new Vector3(0.24f, 0.86f, 0.26f), wet);
                view.Box(arm, new Vector3(0f, -0.88f, 0.03f), new Vector3(0.3f, 0.2f, 0.32f), dark);
            }
            for (int k = 0; k < 5; k++)
            {
                float fall = Mathf.Repeat(now * 0.6f + k * 0.37f, 1f);
                view.Box(root.MultiplyPoint3x4(new Vector3(0.36f * Mathf.Sin(k * 2.3f), 0.9f * (1f - fall * fall), 0.34f * Mathf.Cos(k * 1.7f))), new Vector3(0.025f, 0.07f, 0.025f), new Color32(150, 200, 230, 255), 0.15f);
            }
            var head = Joint(body, new Vector3(0f, 0.86f, 0.28f), 10f, 7f * Mathf.Sin(now * 0.9f));
            view.Box(head, new Vector3(0f, 0.05f, 0.06f), new Vector3(0.32f, 0.26f, 0.26f), wet);
            for (int s = -1; s <= 1; s += 2) view.Box(head, new Vector3(0.08f * s, 0.08f, 0.195f), new Vector3(0.06f, 0.04f, 0.01f), ember, 2f);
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
            float sc = PanelGUI.Scale;
            float left = PanelGUI.LeftInset, right = Screen.width - PanelGUI.ScreenWidth, centre = (left + right) / 2f;
            bool feed = watch.Monitor && watch.Ending == Ending.None;
            if (Event.current.type == EventType.Repaint)
            {
                if (feed) Screenwork(sc);
                float cold = Mathf.InverseLerp(2f, -18f, watch.Warmth);
                if (cold > 0f && !feed) Frost(cold);
                if (!watch.Powered && watch.Ending == Ending.None) Fill(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0f, 0f, 0f, 0.35f));
                if (watch.Ending == Ending.Taken) Fill(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0f, 0f, 0f, Mathf.Clamp01((over - 0.9f) * 2f)));
                if (watch.Ending == Ending.Frozen) Fill(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0.75f, 0.86f, 0.95f, Mathf.Clamp01(over * 0.5f) * 0.85f));
            }

            GUI.skin = LabSkin.Get(sc);
            var big = LabSkin.Label(20, sc, FontStyle.Bold, new Color(0.94f, 0.95f, 0.92f), TextAnchor.MiddleCenter);
            var small = LabSkin.Label(13, sc, FontStyle.Bold, new Color(0.75f, 0.8f, 0.84f), TextAnchor.LowerLeft);
            Gauges(centre, sc, small);

            string hint = watch.Ending == Ending.Taken ? over > 1.4f ? $"{watch.Taker.Kind} came in by the {Sides[watch.Taker.Room - 1].ToLowerInvariant()} hatch  ·  Enter: again" : ""
                : watch.Ending == Ending.Frozen ? "The cold got in before anything else did  ·  Enter: again"
                : watch.Ending == Ending.Dawn ? $"The plane is down. {watch.Left:0} % of the fuel left  ·  N: next night"
                : noteAge < 4f ? note : "";
            if (hint != "") GUI.Label(new Rect(left, 96f * sc, right - left, 34f * sc), hint, big);

            if (watch.Ending == Ending.None) Buttons(centre, sc);
            if (feed || truth || watch.Ending != Ending.None) Map(centre, sc);
            Panel();
        }

        /// <summary> Scan lines, grain and a burst of static when the picture changes </summary>
        void Screenwork(float sc)
        {
            var all = new Rect(0f, 0f, Screen.width, Screen.height);
            GUI.color = new Color(1f, 1f, 1f, 0.06f + 0.3f * burst * burst);
            GUI.DrawTextureWithTexCoords(all, grain, new Rect(UnityEngine.Random.value, UnityEngine.Random.value, Screen.width / 256f, Screen.height / 256f));
            GUI.color = Color.white;
            GUI.DrawTextureWithTexCoords(all, lines, new Rect(0f, 0f, 1f, Screen.height / (4f * Mathf.Max(1f, sc))));
            float roll = Mathf.Repeat(Time.time * 0.13f, 1.3f) - 0.15f;
            Fill(new Rect(0f, roll * Screen.height, Screen.width, 46f * sc), new Color(0.7f, 1f, 0.9f, 0.035f));
        }

        static void Frost(float cold)
        {
            // Creeps in from the edges
            for (int k = 0; k < 14; k++)
            {
                float w = Screen.width * 0.012f * cold * (14 - k), h = Screen.height * 0.014f * cold * (14 - k);
                var c = new Color(0.8f, 0.92f, 1f, 0.05f * cold);
                Fill(new Rect(0f, 0f, w, Screen.height), c);
                Fill(new Rect(Screen.width - w, 0f, w, Screen.height), c);
                Fill(new Rect(0f, 0f, Screen.width, h), c);
                Fill(new Rect(0f, Screen.height - h, Screen.width, h), c);
            }
        }

        void Gauges(float centre, float sc, GUIStyle small)
        {
            void Bar(float x, string label, float fill, Color c)
            {
                var r = new Rect(centre + x * sc, 40f * sc, 150f * sc, 9f * sc);
                GUI.Label(new Rect(r.x, 14f * sc, r.width, 22f * sc), label, small);
                Fill(new Rect(r.x - 2f, r.y - 2f, r.width + 4f, r.height + 4f), new Color(0.05f, 0.06f, 0.08f, 0.8f));
                Fill(new Rect(r.x, r.y, r.width * Mathf.Clamp01(fill), r.height), c);
            }
            float to = Mathf.Max(0f, Watch.Length - watch.Time);
            Bar(-335f, $"Dawn in {(int)to / 60}:{(int)to % 60:00}", watch.Hour, new Color(0.95f, 0.75f, 0.5f));
            Bar(-165f, $"Fuel {watch.Left:0} %", watch.Left / Watch.Fuel, watch.Left < 20f ? new Color(1f, 0.35f, 0.25f) : new Color(0.55f, 0.8f, 0.95f));
            Bar(5f, watch.Blackout > 0f ? "Tripped" : $"Load {watch.Load:0} of {Watch.Capacity:0}", watch.Load / Watch.Capacity, watch.Load > Watch.Capacity ? new Color(1f, 0.25f, 0.2f) : new Color(0.45f, 0.9f, 0.55f));
            Bar(175f, $"{watch.Warmth:0} °C", Mathf.InverseLerp(Watch.Freezing, 22f, watch.Warmth), Color.Lerp(new Color(0.5f, 0.75f, 1f), new Color(1f, 0.55f, 0.25f), Mathf.InverseLerp(-10f, 15f, watch.Warmth)));
        }

        void Buttons(float centre, float sc)
        {
            bool Press(float x, float y, float w, string label, bool on, bool alarm = false)
            {
                var r = new Rect(centre + x * sc, Screen.height - y * sc, w * sc, 36f * sc);
                if (on) Fill(new Rect(r.x - 2f, r.y - 2f, r.width + 4f, r.height + 4f), new Color(1f, 0.72f, 0.25f, 0.9f));
                if (alarm) Fill(new Rect(r.x - 2f, r.y - 2f, r.width + 4f, r.height + 4f), new Color(1f, 0.2f, 0.15f, 0.55f + 0.45f * Mathf.Sin(Time.time * 7f)));
                return GUI.Button(r, label) && !autopilot;
            }
            string[] keys = { "A", "W", "D" };
            for (int s = 0; s < 3; s++)
                if (Press(-330f + s * 134f, 56f, 128f, $"{Sides[s]} ({keys[s]})", watch.Shut[s], scratched[s])) watch.Hatch(s);
            if (Press(76f, 56f, 124f, "Heater (Q)", watch.Heater)) watch.ToggleHeater();
            if (Press(206f, 56f, 124f, "Screen (Spc)", watch.Monitor)) ToggleMonitor();
            if (!watch.Monitor) return;
            if (Press(206f, 100f, 124f, watch.LampBroken[watch.Camera] > 0f ? "Lamp broken" : "Lamp (L)", watch.Lamp[watch.Camera])) watch.ToggleLamp(watch.Camera);
            if (Press(206f, 144f, 124f, watch.SpeakerWait > 0f ? $"Speaker {watch.SpeakerWait:0}" : "Speaker (F)", false)) watch.Speak(watch.Camera);
        }

        void Map(float centre, float sc)
        {
            float cell = 7.2f * sc;
            var origin = new Vector2(centre - 330f * sc, Screen.height - 74f * sc);
            Fill(new Rect(origin.x - 8f * sc, origin.y - Station.Depth * cell - 8f * sc, Station.Width * cell + 16f * sc, Station.Depth * cell + 12f * sc), new Color(0.03f, 0.05f, 0.06f, 0.78f));
            Rect On(RectInt a) => new Rect(origin.x + a.xMin * cell, origin.y - a.yMax * cell, a.width * cell, a.height * cell);
            for (int x = 0; x < Station.Width; x++)
                for (int z = 0; z < Station.Depth; z++)
                    if (place.Fittings[x, z] == Fitting.Floor && place.RoomAt(new Vector3(x + 0.5f, 0f, z + 0.5f)) < 0) Fill(On(new RectInt(x, z, 1, 1)), new Color(0.2f, 0.3f, 0.32f, 0.9f));
            var tag = LabSkin.Label(12, sc, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            foreach (var r in place.Room)
            {
                var at = On(r.Area);
                bool alarm = r.Id >= 1 && r.Id <= 3 && scratched[r.Id - 1];
                var c = r.Id == 0 ? new Color(0.25f, 0.45f, 0.5f) : alarm ? new Color(0.8f, 0.15f, 0.12f) * (0.8f + 0.2f * Mathf.Sin(Time.time * 7f)) : watch.Lamp[r.Id] ? new Color(0.75f, 0.6f, 0.25f) : new Color(0.16f, 0.25f, 0.28f);
                c.a = 1f;
                if (r.Id == watch.Camera && watch.Monitor) Fill(new Rect(at.x - 2f, at.y - 2f, at.width + 4f, at.height + 4f), new Color(0.6f, 1f, 0.85f));
                Fill(at, c);
                if (r.Id == 0) continue;
                GUI.Label(at, (r.Id % 10).ToString(), tag);
                if (Event.current.type == EventType.MouseDown && at.Contains(Event.current.mousePosition) && !autopilot) Turn(r.Id);
            }
            if (watch.NoiseAge < 1.5f && watch.NoiseRoom > 0)
            {
                var at = On(place.Room[watch.NoiseRoom].Area);
                float grow = watch.NoiseAge * 12f * sc;
                Fill(new Rect(at.x - grow, at.y - grow, at.width + 2f * grow, at.height + 2f * grow), new Color(1f, 1f, 1f, 0.2f * (1f - watch.NoiseAge / 1.5f)));
            }
            if (!truth && watch.Ending == Ending.None) return;
            foreach (var t in watch.Things)
            {
                var p = watch.Position(t, out _);
                Fill(new Rect(origin.x + p.x * cell - 5f * sc, origin.y - p.z * cell - 5f * sc, 10f * sc, 10f * sc), Tints[(int)t.Kind]);
            }
        }

        void Panel()
        {
            PanelGUI.Begin();
            PanelGUI.Title("Polar Watch", "Not enough power for everything");
            PanelGUI.Header("Night");
            int pick = PanelGUI.IntSlider("Night", night, 1, 5);
            if (pick != night)
            {
                night = pick;
                Enter();
            }
            autopilot = PanelGUI.Toggle("Autopilot (P)", autopilot);
            if (autopilot) PanelGUI.Value("Doing", keeper.Doing);
            if (PanelGUI.Button("Start again (Enter)")) Again();
            if (PanelGUI.Button("Next night (N)")) Next();
            PanelGUI.Header("What is out there");
            foreach (var t in watch.Things)
            {
                PanelGUI.Value(t.Kind.ToString(), truth ? place.Room[t.Moving ? t.To : t.Room].Name : "", Tints[(int)t.Kind]);
                PanelGUI.Muted(Senses[(int)t.Kind]);
            }
            truth = PanelGUI.Toggle("Show where they are (M)", truth);
            PanelGUI.Header("The generator");
            PanelGUI.Muted($"Desk 1 · screen 1 · each lamp 1 · heater 2 · each hatch 2. Over {Watch.Capacity:0} for {Watch.TripAfter:0} s and it trips: everything goes off for {Watch.BlackoutTime:0} s.");
            PanelGUI.Header("Settings");
            sounds.Volume = PanelGUI.Slider("Sound", sounds.Volume, 0f, 1f, "0.00");
            PanelGUI.End();
        }
    }
}
