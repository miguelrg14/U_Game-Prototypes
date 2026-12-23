// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Prototypes.Shared;

namespace Prototypes.LightCargo
{
    /// <summary> An airship with its hold in sight. What goes aboard has a shape, a weight and a character, and where it goes decides how it arrives </summary>
    [DemoScene("LC_LightCargo")]
    public class LightCargoDemo : MonoBehaviour
    {
        sealed class View { public GameObject Go; public Renderer Look; public Vector3 At; public float Scale = 0.62f, Angle, Age; public bool Used; }
        struct Word { public string Text; public Color Color; public float Age; }

        const float PierY = -4.95f, ShipY = 1.45f, Step = 1.9f;
        static readonly int WornId = Shader.PropertyToID("_Worn"), FireId = Shader.PropertyToID("_Fire"), LitId = Shader.PropertyToID("_Lit"), KindId = Shader.PropertyToID("_Kind");
        static readonly Color Good_ = new Color(0.5f, 0.95f, 0.55f), Bad = new Color(1f, 0.5f, 0.42f), Coin = new Color(1f, 0.85f, 0.42f);
        static readonly string[] Ways = { "Anywhere it fits", "As tight as it goes", "With care" };

        World world;
        Pilot pilot;
        int seed = 1, goal = -1;
        IEnumerator<int> thinking;
        bool autopilot, packing, around = true, still;
        float rest, pace = 0.9f, clock, storm, flash, bolt, lean, ended;

        Camera cam;
        Light sun;
        Synth sounds;
        UniversalRenderPipelineAsset pipeline;
        float shadowDistance;
        Material body, sky, cloud;
        MaterialPropertyBlock block;
        readonly Mesh[] goods = new Mesh[Kind.Count], flags = new Mesh[6], islands = new Mesh[6];
        Mesh yes, no, badgeGood, badgeBad, disc;
        Transform ship, screw, root;
        readonly GameObject[] shores = new GameObject[6];
        readonly List<(Transform t, float speed)> clouds = new List<(Transform, float)>();
        readonly List<Mesh> made = new List<Mesh>();
        readonly Dictionary<Piece, View> views = new Dictionary<Piece, View>();
        readonly List<Piece> gone = new List<Piece>();
        readonly List<Word> words = new List<Word>();
        Texture2D round;

        Piece held, over;
        int heldTurn, wasTurn, wasX, wasY;
        bool wasAboard;
        Vector2 grab;

        // The same six days for three ways of packing, one career in each frame
        readonly List<float>[] lab = { new List<float>(), new List<float>(), new List<float>() };
        int labAt = -1;
        const int LabCareers = 12;

        void Awake()
        {
            cam = Camera.main;
            cam.orthographic = false; cam.nearClipPlane = 1f; cam.farClipPlane = 600f; cam.clearFlags = CameraClearFlags.SolidColor;
            if (cam.GetComponent<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();
            sun = FindFirstObjectByType<Light>();
            if (sun == null) sun = new GameObject("Sun", typeof(Light)).GetComponent<Light>();
            sun.type = LightType.Directional; sun.shadows = LightShadows.Soft;
            pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (pipeline != null) { shadowDistance = pipeline.shadowDistance; pipeline.shadowDistance = 52f; }
            sounds = Sounds.Create(gameObject);
            sounds.Loop(4f, t => 0.25f * Mathf.Sin(t * Mathf.PI * 2f * 55f) * (0.6f + 0.4f * Mathf.Sin(t * Mathf.PI * 2f * 7f)) + 0.12f * Mathf.Sin(t * Mathf.PI * 2f * 110.25f));
            Build();
            var args = Environment.GetCommandLineArgs();
            float Number(string flag, float other) { int at = Array.IndexOf(args, flag); return at >= 0 && at + 1 < args.Length && float.TryParse(args[at + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float n) ? n : other; }
            // -lcSeed N, -lcTrips N (made by the pilot), -lcPack (loaded and still), -lcFly H (hours into the next trip), -lcBad (loaded without care), -lcLab: for pictures
            seed = (int)Number("-lcSeed", 1);
            Enter();
            for (int k = (int)Number("-lcTrips", 0); k > 0 && !world.Over; k--) { pilot.Decide(world); world.Arrange(pilot.Plan); world.Leave(pilot.Stops[0], true); while (world.Flying) world.Step(1f); }
            float fly = Number("-lcFly", -1f);
            bool bad = Array.IndexOf(args, "-lcBad") >= 0;
            if (fly >= 0f || bad || Array.IndexOf(args, "-lcPack") >= 0)
            {
                still = true;
                var p = bad ? new Pilot(seed, Way.Tight) : pilot;
                p.Decide(world); world.Arrange(p.Plan); goal = p.Stops[0];
                if (fly >= 0f) { world.Leave(goal, !bad); world.Step(fly); }
            }
            if (Array.IndexOf(args, "-lcLab") >= 0) { still = true; labAt = 0; }
            if (Array.IndexOf(args, "-lcEnd") >= 0) { still = true; world = Pilot.Career(seed, 1, Way.Careful); }
        }

        void Build()
        {
            var shader = Resources.Load<Shader>("LightCargo-Body");
            Material Make(float kind) { var m = new Material(shader) { hideFlags = HideFlags.HideAndDontSave }; m.SetFloat(KindId, kind); return m; }
            body = Make(0f); sky = Make(1f); cloud = Make(2f); block = new MaterialPropertyBlock();
            Mesh Keep(Mesh m) { made.Add(m); return m; }
            for (int i = 0; i < goods.Length; i++) goods[i] = Keep(Models.Make((Good)i));
            for (int i = 0; i < 6; i++) { flags[i] = Keep(new Shapes().At(0f, 0f, 0f, 90f).Turn(Color.white, new[] { 0.13f, 0f, 0.17f, 0f }, 18).Turn(Models.Flags[i], new[] { 0f, 0.01f, 0.14f, 0.01f }, 18).Mesh("Flag")); islands[i] = Keep(Models.Island(i, Models.Flags[i])); }
            Mesh Frame(Color c) { c.a = 0f; var s = new Shapes(); foreach (float d in new[] { -0.45f, 0.45f }) { s.At(d, 0f, 0f).Box(0.06f, 0.96f, 0.05f, c); s.At(0f, d, 0f).Box(0.96f, 0.06f, 0.05f, c); } return Keep(s.Mesh("Frame")); }
            yes = Frame(new Color(0.45f, 1f, 0.5f)); no = Frame(new Color(1f, 0.3f, 0.22f));
            Mesh Badge(Color c, bool plus)
            {
                Color own = c; own.a = 0f; var s = new Shapes().At(0f, 0f, 0f).Ball(0.19f, 0.19f, 0.08f, own, 18);
                if (plus) s.At(0f, 0f, -0.08f).Box(0.2f, 0.055f, 0.03f, new Color(1f, 1f, 1f, 0f)).Box(0.055f, 0.2f, 0.03f, new Color(1f, 1f, 1f, 0f));
                else { s.At(0f, 0.035f, -0.08f).Box(0.055f, 0.16f, 0.03f, new Color(1f, 1f, 1f, 0f)); s.At(0f, -0.09f, -0.08f).Box(0.055f, 0.05f, 0.03f, new Color(1f, 1f, 1f, 0f)); }
                return Keep(s.Mesh("Badge"));
            }
            badgeGood = Badge(new Color(0.2f, 0.72f, 0.35f), true); badgeBad = Badge(new Color(0.88f, 0.2f, 0.14f), false);

            root = new GameObject("Light cargo").transform;
            ship = new GameObject("Ship").transform; ship.SetParent(root, false);
            Show("Hull", Keep(Models.Ship()), body, ship); var balloon = Show("Balloon", Keep(Models.Balloon()), body, ship); balloon.transform.localPosition = new Vector3(0.2f, 8.7f, 1f);
            screw = Show("Screw", Keep(Models.Screw()), body, ship).transform; screw.localPosition = new Vector3(-5.55f, -0.2f, 0.5f);
            for (int i = 0; i < 6; i++) shores[i] = Show("Island", islands[i], body, root);
            Show("Sky", Keep(Models.Sky()), sky, root).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            var shapes = new Mesh[5];
            for (int i = 0; i < shapes.Length; i++) shapes[i] = Keep(Models.Cloud(i));
            var random = new System.Random(4);
            for (int i = 0; i < 26; i++)
            {
                float z = 14f + 60f * i / 26f;
                var c = Show("Cloud", shapes[i % shapes.Length], cloud, root);
                c.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                float wide = 14f + z * 0.55f;
                c.transform.localPosition = new Vector3(((float)random.NextDouble() * 2f - 1f) * wide, i % 3 == 0 ? 2f + (float)random.NextDouble() * (5f + z * 0.12f) : -7f - z * 0.13f + (float)random.NextDouble() * 3.5f, z);
                c.transform.localScale = Vector3.one * (0.8f + (float)random.NextDouble() * 1.4f + z * 0.02f);
                clouds.Add((c.transform, 34f / (34f + z)));
            }
            round = new Texture2D(32, 32, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
            for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++) round.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(15.5f - new Vector2(x - 15.5f, y - 15.5f).magnitude)));
            round.Apply();
        }

        GameObject Show(string name, Mesh mesh, Material with, Transform under)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(under, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh; go.GetComponent<MeshRenderer>().sharedMaterial = with;
            return go;
        }

        void OnDestroy()
        {
            if (pipeline != null) pipeline.shadowDistance = shadowDistance;
            if (cam != null) cam.ResetProjectionMatrix();
            sounds?.Dispose();
            foreach (var m in made) Destroy(m);
            foreach (var o in new UnityEngine.Object[] { body, sky, cloud, round }) Destroy(o);
            if (root != null) Destroy(root.gameObject);
        }

        void Enter()
        {
            world = new World(seed); pilot = new Pilot(seed);
            goal = -1; thinking = null; packing = false; held = over = null; ended = 0f; words.Clear();
        }

        // ───────────────────────────── Update ─────────────────────────────

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            clock += dt;
            if (LabInput.KeyDown(Key.N)) { seed++; Enter(); }
            if (LabInput.KeyDown(Key.P)) SetPilot(!autopilot);
            if (LabInput.KeyDown(Key.Q)) Pack();
            if (LabInput.KeyDown(Key.A)) around = !around;
            if (LabInput.KeyDown(Key.Space)) Leave();
            Mouse();
            Think(dt);
            if (world.Flying && !still)
            {
                world.Step(dt * pace * (LabInput.KeyHeld(Key.T) ? 5f : 1f));
                if (!world.Flying) Arrived();
            }
            if (world.Over) ended += dt;
            for (int i = words.Count - 1; i >= 0; i--) { var w = words[i]; w.Age += dt; words[i] = w; if (w.Age > 5f) words.RemoveAt(i); }
            if (labAt >= 0 && labAt < LabCareers * 3) { lab[labAt % 3].Add(Pilot.Career(100 + labAt / 3, 1, (Way)(labAt % 3), 1500).Money); labAt++; }
            Weather(dt);
            Frame();
            Scene(dt);
        }

        void SetPilot(bool on) { autopilot = on; thinking = null; packing = false; rest = 0f; }
        void Say(string text, Color c) { words.Add(new Word { Text = text, Color = c }); if (words.Count > 7) words.RemoveAt(0); }

        void Pack() { if (!world.Flying && !world.Over && thinking == null && held == null) { packing = true; thinking = pilot.Think(world).GetEnumerator(); } }

        void Leave()
        {
            if (world.Flying || world.Over || held != null) return;
            if (goal < 0 || goal == world.Here) { Say("Choose an island on the map first", Bad); sounds.Play("no", 0.6f); return; }
            if (world.TooHeavy) { Say("Too heavy to leave the ground", Bad); sounds.Play("no", 0.6f); return; }
            if (world.Leave(goal, around)) sounds.Play("leave", 0.7f);
        }

        void Arrived()
        {
            goal = -1; rest = 0.7f;
            int sum = 0;
            foreach (var n in world.Told)
            {
                sum += n.Paid;
                Say($"{n.Piece.Kind.Name}  +{n.Paid}{(n.Late ? "  late: half" : "")}{(n.Piece.State < 0.95f ? $"  arrived at {n.Piece.State * 100f:0} %" : n.Piece.State > 1.02f ? "  in flower" : "")}", n.Late || n.Piece.State < 0.6f ? Bad : Coin);
            }
            if (sum > 0) sounds.Play("coins", 0.8f);
            if (world.Over) sounds.Play("end", 0.8f);
        }

        void Think(float dt)
        {
            if (world.Over || world.Flying) return;
            if (thinking != null)
            {
                var watch = Stopwatch.StartNew();
                bool more = true;
                while (more && watch.ElapsedMilliseconds < 5) more = thinking.MoveNext();
                if (more) return;
                thinking = null;
                world.Arrange(pilot.Plan); goal = pilot.Stops[0];
                sounds.Play("put", 0.7f);
                packing = false; rest = 1.8f;
                return;
            }
            if (!autopilot || (rest -= dt) > 0f) return;
            if (goal >= 0) { around = true; Leave(); } else thinking = pilot.Think(world).GetEnumerator();
        }

        // ───────────────────────────── Hands ─────────────────────────────

        static Vector2 Low(Piece p, int turn)
        {
            var low = new Vector2(99f, 99f);
            foreach (var (x, y) in p.Kind.Cells) { var q = Turned(new Vector2(x, y), turn); low = Vector2.Min(low, q); }
            return low;
        }

        static Vector2 Turned(Vector2 v, int turn) { for (int i = 0; i < turn; i++) v = new Vector2(-v.y, v.x); return v; }

        static Vector2 Size(Piece p, int turn) { var m = Vector2.zero; foreach (var (x, y) in Kind.Shape(p.Good, turn)) m = Vector2.Max(m, new Vector2(x + 1, y + 1)); return m; }

        /// <summary> The mouse on the plane of the cells </summary>
        Vector3 Point() { var r = cam.ScreenPointToRay(LabInput.MousePosition); return r.GetPoint((0f - r.origin.z) / r.direction.z); }
        Vector2 Cell(Vector3 at) { var l = ship.InverseTransformPoint(at); return new Vector2(l.x + 3.5f, l.y + 1.5f); }

        Vector3 Slot(int k) => new Vector3((k - (World.OnPier - 1) * 0.5f) * Step, PierY, 0f);

        void Mouse()
        {
            over = null;
            if (still || autopilot || thinking != null || world.Over) { Drop(true); return; }
            var at = Point(); var cell = Cell(at);
            bool free = !LabInput.MouseOverPanel && LabInput.MousePosition.x > PanelGUI.LeftInset;
            if (held == null && free)
            {
                int k = world.Hold.At(Mathf.RoundToInt(cell.x), Mathf.RoundToInt(cell.y));
                if (k >= 0) over = world.Cargo[k];
                else if (!world.Flying)
                {
                    var offers = world.Islands[world.Here].Offers;
                    for (int i = 0; i < offers.Count; i++) { var s = Slot(i); if (Mathf.Abs(at.x - s.x) < Step * 0.5f && at.y > s.y - 0.2f && at.y < s.y + 0.4f + Size(offers[i], 0).y * 0.62f) over = offers[i]; }
                }
                if (over != null && LabInput.LeftDown)
                {
                    held = over; heldTurn = wasTurn = held.Turn; wasX = held.X; wasY = held.Y; wasAboard = held.Aboard;
                    grab = held.Aboard ? cell - new Vector2(held.X, held.Y) : Size(held, 0) * 0.5f - Vector2.one * 0.5f;
                    sounds.Play("take", 0.7f);
                }
            }
            if (held == null) return;
            if ((LabInput.KeyDown(Key.R) || LabInput.RightDown) && !held.Kind.Upright)
            {
                heldTurn = (heldTurn + 1) & 3; grab = Size(held, heldTurn) * 0.5f - Vector2.one * 0.5f; sounds.Play("take", 0.4f);
            }
            if (!LabInput.LeftHeld) Drop(false);
        }

        Vector2Int Aim { get { var c = Cell(Point()) - grab; return new Vector2Int(Mathf.RoundToInt(c.x), Mathf.RoundToInt(c.y)); } }

        void Drop(bool back)
        {
            if (held == null) return;
            var p = held; held = null;
            if (back) return;
            var a = Aim;
            if (world.Place(p, heldTurn, a.x, a.y)) { sounds.Play("put", 0.8f); return; }
            // Far from the hold it is left on the pier; near it, it goes back where it was
            if (wasAboard && !world.Flying && Point().y < ShipY - 3f)
            {
                if (p.From != world.Here) Say($"{p.Kind.Name} left behind: nobody pays for it here", Bad);
                world.Unload(p); sounds.Play("put", 0.6f);
            }
            else sounds.Play("no", 0.5f);
        }

        // ───────────────────────────── The scene ─────────────────────────────

        float Day => Mathf.Repeat(8f + world.Hour, 24f);

        void Weather(float dt)
        {
            storm = still ? world.Shaking : Mathf.MoveTowards(storm, world.Shaking, dt * 1.2f);
            flash = Mathf.Max(0f, flash - dt * 4f);
            if (storm > 0.5f && (bolt -= dt) < 0f) { bolt = UnityEngine.Random.Range(0.8f, 3f); flash = 1f; sounds.Play("thunder", 0.6f, UnityEngine.Random.Range(-0.7f, 0.7f), UnityEngine.Random.Range(0.8f, 1.2f)); }
            float a = (Day - 6f) / 12f * Mathf.PI, high = Mathf.Sin(a), day = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.15f, 0.3f, high)), low = Mathf.Exp(-high * high * 12f);
            var from = new Vector3(-0.55f * Mathf.Cos(a) - 0.25f, 0.35f + 0.55f * Mathf.Abs(high), -0.8f).normalized; // always from the front, so the hold is never dark
            sun.transform.rotation = Quaternion.LookRotation(-from);
            Color Mix(Color night, Color noon, Color dusk) => Color.Lerp(night, Color.Lerp(noon, dusk, low), day);
            Shader.SetGlobalVector("_LcSun", from);
            Shader.SetGlobalColor("_LcSunColor", Mix(new Color(0.2f, 0.26f, 0.45f), new Color(1f, 0.94f, 0.84f), new Color(1f, 0.6f, 0.36f)));
            Shader.SetGlobalColor("_LcHigh", Mix(new Color(0.035f, 0.05f, 0.12f), new Color(0.13f, 0.36f, 0.7f), new Color(0.3f, 0.34f, 0.6f)));
            Shader.SetGlobalColor("_LcLow", Mix(new Color(0.12f, 0.15f, 0.28f), new Color(0.5f, 0.7f, 0.84f), new Color(0.98f, 0.62f, 0.42f)));
            Shader.SetGlobalFloat("_LcNight", 1f - day); Shader.SetGlobalFloat("_LcStorm", storm); Shader.SetGlobalFloat("_LcFlash", flash * flash); Shader.SetGlobalFloat("_LcTime", clock);
            Shader.SetGlobalVector("_LcLamp", new Vector4(0f, ShipY + 1.2f, -2.5f, Mathf.Max(1f - day, storm * 0.7f) * 0.75f));
            sounds.Hum(world.Flying ? 0.25f : 0f, 0.8f + 0.5f * world.Hold.Pace);
        }

        /// <summary> The whole ship and the pier always fit between the panels </summary>
        void Frame()
        {
            float free = Mathf.Max(0.2f, PanelGUI.FreeScreenFraction) * Screen.width, tall = Mathf.Max(15.5f, 15.8f * Screen.height / free);
            const float far = 34f;
            cam.fieldOfView = 2f * Mathf.Atan(tall * 0.5f / far) * Mathf.Rad2Deg;
            float jolt = storm * 0.1f;
            cam.transform.SetPositionAndRotation(new Vector3(Mathf.Sin(clock * 31f) * jolt, 1.55f + Mathf.Sin(clock * 27f + 1f) * jolt, -far), Quaternion.identity);
            cam.ResetProjectionMatrix();
            var m = cam.projectionMatrix;
            m.m02 -= (PanelGUI.LeftInset - PanelGUI.ScreenWidth) / Screen.width;
            cam.projectionMatrix = m;
        }

        float left, ahead; // map distance to the island it leaves and to the one it goes to

        void Scene(float dt)
        {
            bool flying = world.Flying;
            left = flying ? world.At.To(world.Islands[world.Here].At) : 0f; ahead = flying ? world.At.To(world.Islands[world.Bound].At) : 999f;
            const float scale = 2.1f;
            for (int i = 0; i < 6; i++)
            {
                float x = i == world.Here ? -left * scale : flying && i == world.Bound ? ahead * scale : 999f;
                shores[i].SetActive(Mathf.Abs(x) < 45f);
                shores[i].transform.localPosition = new Vector3(x, PierY - 0.02f, 0f);
            }
            float speed = flying && !still ? World.Speed * world.Hold.Pace * pace * scale * (LabInput.KeyHeld(Key.T) ? 5f : 1f) : 0.25f;
            foreach (var (t, s) in clouds)
            {
                var p = t.localPosition; p.x -= speed * s * dt * 0.8f;
                float wide = 18f + p.z * 0.6f; if (p.x < -wide) p.x += wide * 2f;
                t.localPosition = p;
            }
            float want = Mathf.Clamp(-world.Hold.Lean * 9f, -14f, 14f);
            lean = still ? want : Mathf.Lerp(lean, want, 1f - Mathf.Exp(-dt * 3f));
            ship.localRotation = Quaternion.Euler(0f, 0f, lean + Mathf.Sin(clock * 0.8f) * 0.35f + storm * world.Hold.Sway * 2.2f * Mathf.Sin(clock * 3.3f));
            ship.localPosition = new Vector3(0f, ShipY + Mathf.Sin(clock * 0.9f) * 0.05f + storm * 0.2f * Mathf.Sin(clock * 4.7f), 0f);
            screw.Rotate(flying ? 900f * dt : 60f * dt, 0f, 0f, Space.Self);

            foreach (var v in views.Values) v.Used = false;
            foreach (var p in world.Cargo) Put(p, dt);
            var pier = world.Islands[world.Here].Offers;
            for (int i = 0; i < pier.Count; i++) Stand(pier[i], i, -left * scale, dt);
            if (flying && ahead * scale < 30f) { var next = world.Islands[world.Bound].Offers; for (int i = 0; i < next.Count; i++) Stand(next[i], i, ahead * scale, dt); }
            gone.Clear();
            foreach (var kv in views) if (!kv.Value.Used) gone.Add(kv.Key);
            foreach (var p in gone)
            {
                // Down to the pier, and away
                var v = views[p]; v.Age += dt;
                v.At += new Vector3(0f, (PierY - v.At.y) * dt * 3f, -dt); v.Scale = Mathf.Lerp(0.8f, 0f, v.Age * 1.4f);
                if (v.Age > 0.7f) { Destroy(v.Go); views.Remove(p); } else { v.Go.transform.position = v.At; v.Go.transform.localScale = Vector3.one * v.Scale; }
            }

            if (held != null)
            {
                var a = Aim; bool fits = world.Hold.Fits(world.Cargo, held, heldTurn, a.x, a.y);
                foreach (var (x, y) in Kind.Shape(held.Good, heldTurn)) if (Hold.Inside(a.x + x, a.y + y)) Graphics.DrawMesh(fits ? yes : no, ship.localToWorldMatrix * Matrix4x4.Translate(new Vector3(a.x + x - 3.5f, a.y + y - 1.5f, -0.1f)), body, 0, null, 0, null, false, false);
            }
            foreach (var t in world.Hold.Ties)
            {
                if (held != null || !Meet(t, out var at)) continue;
                Graphics.DrawMesh(t.Good ? badgeGood : badgeBad, ship.localToWorldMatrix * Matrix4x4.TRS(at, Quaternion.identity, Vector3.one * (t.Good ? 0.9f : 1f + 0.12f * Mathf.Sin(clock * 7f))), body, 0, null, 0, null, false, false);
            }
        }

        /// <summary> Where two things touch </summary>
        bool Meet(Tie t, out Vector3 at)
        {
            at = default;
            for (int y = 0; y < Hold.High; y++)
                for (int x = 0; x < Hold.Wide; x++)
                {
                    if (world.Hold.At(x, y) != t.To) continue;
                    foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }) if (world.Hold.At(x + dx, y + dy) == t.From) { at = new Vector3(x + dx * 0.5f - 3.5f, y + dy * 0.5f - 1.5f, -0.22f); return true; }
                }
            return false;
        }

        View Get(Piece p, Vector3 at)
        {
            if (!views.TryGetValue(p, out var v))
            {
                views[p] = v = new View { Go = Show(p.Kind.Name, goods[(int)p.Good], body, root), At = at };
                v.Look = v.Go.GetComponent<Renderer>();
            }
            v.Used = true; v.Age = 0f;
            return v;
        }

        void Put(Piece p, float dt)
        {
            var low = Low(p, p.Turn);
            Move(p, ship.TransformPoint(new Vector3(p.X - low.x - 3.5f, p.Y - low.y - 1.5f, 0f)), p.Turn, 1f, lean, dt);
        }

        void Stand(Piece p, int slot, float x, float dt)
        {
            var size = Size(p, 0);
            Move(p, Slot(slot) + new Vector3(x - (size.x - 1f) * 0.31f, 0.3f, 0.2f), 0, 0.62f, 0f, dt);
        }

        void Move(Piece p, Vector3 to, int turn, float scale, float tilt, float dt)
        {
            var v = Get(p, to);
            float near = 1f - Mathf.Exp(-dt * 11f), z = 0f;
            if (p == held) { var low = Low(p, heldTurn); var at = Point(); to = at + new Vector3(-grab.x - low.x, -grab.y - low.y, -1.2f); turn = heldTurn; scale = 1f; near = 1f - Mathf.Exp(-dt * 30f); }
            if (still) near = 1f;
            // What moves with the ship or with the pier follows at once when it is already there
            v.At = (v.At - to).sqrMagnitude < 0.02f ? to : Vector3.Lerp(v.At, to, near);
            if ((v.At - to).sqrMagnitude > 1f && p != held) z = -1.2f;
            v.Angle = Mathf.LerpAngle(v.Angle, turn * 90f + tilt, near); v.Scale = Mathf.Lerp(v.Scale, scale, near);
            v.Go.transform.SetPositionAndRotation(v.At + new Vector3(0f, 0f, z), Quaternion.Euler(0f, 0f, v.Angle)); v.Go.transform.localScale = Vector3.one * v.Scale;
            block.SetFloat(WornId, Mathf.Clamp01(1f - p.State)); block.SetFloat(FireId, p.Aboard && p.Why == "burning" ? 1f : 0f); block.SetFloat(LitId, p == over || p == held ? 1f : 0f);
            v.Look.SetPropertyBlock(block);
            var cell = p.Kind.Cells[0]; // the flag of where it goes
            Graphics.DrawMesh(flags[p.To], v.Go.transform.localToWorldMatrix * Matrix4x4.TRS(new Vector3(cell.x, cell.y, -0.14f) + Quaternion.Euler(0f, 0f, -turn * 90f) * new Vector3(-0.29f, -0.29f, 0f), Quaternion.identity, Vector3.one * (scale < 0.8f ? 1.4f : 1f)), body, 0, null, 0, null, false, false);
        }

        // ───────────────────────────── On screen ─────────────────────────────

        readonly Dictionary<(int, TextAnchor, FontStyle), GUIStyle> styles = new Dictionary<(int, TextAnchor, FontStyle), GUIStyle>();
        float K => OverlayScale.Current;
        float Unit => (cam.WorldToScreenPoint(Vector3.right) - cam.WorldToScreenPoint(Vector3.zero)).x;

        void Label(Rect r, string text, float size, Color color, TextAnchor anchor = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Bold, bool dark = false)
        {
            int px = Mathf.Max(8, Mathf.RoundToInt(size));
            if (!styles.TryGetValue((px, anchor, style), out var s)) { if (styles.Count > 80) styles.Clear(); styles[(px, anchor, style)] = s = new GUIStyle(LabSkin.Label(15f, 1f, style, Color.white, anchor)) { fontSize = px, wordWrap = false, clipping = TextClipping.Overflow, padding = new RectOffset() }; }
            if (dark) { s.normal.textColor = new Color(0f, 0f, 0f, color.a * 0.7f); GUI.Label(new Rect(r.x + px * 0.07f, r.y + px * 0.08f, r.width, r.height), text, s); }
            s.normal.textColor = color; GUI.Label(r, text, s);
        }

        Rect On(Vector3 at, float w, float h) { var p = cam.WorldToScreenPoint(at); float u = Unit; return new Rect(p.x - w * u / 2f, Screen.height - p.y - h * u / 2f, w * u, h * u); }

        void OnGUI()
        {
            GUI.skin = LabSkin.Get(K);
            float u = Unit;
            // Money and time
            float top = 9.05f;
            var box = On(new Vector3(0f, top - 0.18f, 0f), 7.6f, 0.95f);
            LabSkin.DrawRounded(box, 10f * K, new Color(0.06f, 0.07f, 0.11f, 0.82f));
            Label(On(new Vector3(-2f, top, 0f), 3.2f, 0.5f), $"{world.Money} of {World.Debt}", 0.4f * u, world.Money >= World.Debt ? Good_ : Coin, TextAnchor.MiddleLeft);
            float hours = Mathf.Max(0f, World.End - world.Hour);
            Label(On(new Vector3(1.6f, top, 0f), 4f, 0.5f), $"day {(int)((8f + world.Hour) / 24f) + 1}, {(int)Day:00}:{(int)(Mathf.Repeat(Day, 1f) * 60f):00}  ·  {hours:0} h left", 0.27f * u, Color.white, TextAnchor.MiddleRight);
            var bar = On(new Vector3(0f, top - 0.42f, 0f), 7f, 0.12f);
            LabSkin.DrawRounded(bar, 3f * K, new Color(1f, 1f, 1f, 0.12f)); LabSkin.DrawRounded(new Rect(bar.x, bar.y, Mathf.Max(6f * K, bar.width * Mathf.Clamp01((float)world.Money / World.Debt)), bar.height), 3f * K, world.Money >= World.Debt ? Good_ : Coin);

            if (!world.Flying && !world.Over)
            {
                var offers = world.Islands[world.Here].Offers;
                for (int i = 0; i < offers.Count; i++)
                {
                    var p = offers[i]; if (p == held) continue;
                    var s = Slot(i);
                    Label(On(new Vector3(s.x, s.y - 0.35f, 0f), Step, 0.4f), p.Pay.ToString(), 0.34f * u, Coin, dark: true);
                    Label(On(new Vector3(s.x, s.y - 0.72f, 0f), Step, 0.3f), world.Islands[p.To].Name.Split(' ')[^1], 0.23f * u, Color.Lerp(Models.Flags[p.To], Color.white, 0.45f), dark: true);
                }
            }
            foreach (var p in world.Cargo)
            {
                if (p == held || p.State > 0.985f && Mathf.Abs(p.Loss) < 0.02f || !views.TryGetValue(p, out var v)) continue;
                var mid = v.Go.transform.TransformPoint((Vector3)(Vector2.zero + Middle(p)) + Vector3.back * 0.2f);
                Label(On(mid, 1f, 0.34f), $"{p.State * 100f:0} %", 0.27f * u, p.Loss < 0f ? Good_ : p.Loss > 0.02f ? Bad : Color.white, dark: true);
            }
            for (int i = 0; i < words.Count; i++) { var w = words[i]; var c = w.Color; c.a = Mathf.Clamp01(5f - w.Age); Label(On(new Vector3(0f, 7.9f - i * 0.45f, 0f), 12f, 0.45f), w.Text, 0.34f * u, c, dark: true); }
            string tell = thinking != null ? $"Moving things about in its head: {pilot.Looked:N0} arrangements" : world.Flying && storm > 0.2f ? "Storm" : null;
            if (tell != null) Label(On(new Vector3(0f, -2.1f, 0f), 12f, 0.5f), tell, 0.33f * u, Color.white, dark: true);
            if ((over ?? held) != null) Card(over ?? held, u);
            if (world.Over) End(u);
            Panel();
        }

        static Vector2 Middle(Piece p) { var m = Vector2.zero; foreach (var (x, y) in p.Kind.Cells) m += new Vector2(x, y); return m / p.Kind.Cells.Length; }

        void Card(Piece p, float u)
        {
            float w = 8.6f * u, h = 1.62f * u; var c = On(new Vector3(0f, p.Aboard || held != null ? -4.6f : 6.2f, 0f), 0f, 0f);
            var r = new Rect(c.x - w / 2f, c.y - h / 2f, w, h);
            LabSkin.DrawRounded(r, 9f * K, new Color(0.06f, 0.07f, 0.11f, 0.93f));
            float pad = 0.22f * u, line = 0.44f * u;
            var row = new Rect(r.x + pad, r.y + 0.12f * u, w - pad * 2f, line);
            Label(row, p.Kind.Name + (p.Kind.Upright ? "  ·  this way up" : "  ·  R turns it"), 0.33f * u, Color.white, TextAnchor.MiddleLeft);
            Label(row, $"{p.Kind.Weight:0} kg  ·  {p.Pay} coins", 0.29f * u, Coin, TextAnchor.MiddleRight);
            row.y += line; Label(row, p.Kind.About, 0.255f * u, new Color(0.8f, 0.84f, 0.92f), TextAnchor.MiddleLeft, FontStyle.Normal);
            row.y += line;
            Label(row, $"To {world.Islands[p.To].Name}, {(p.Due > world.Hour ? $"in {p.Due - world.Hour:0} h" : "late")}", 0.27f * u, Color.Lerp(Models.Flags[p.To], Color.white, 0.4f), TextAnchor.MiddleLeft);
            if (p.Aboard && p.Why != null) Label(row, p.Loss < 0f ? $"{p.Why}: gains {-p.Loss * 100f:0} % an hour" : $"{p.Why}: loses {p.Loss * 100f:0.#} % an hour", 0.27f * u, p.Loss < 0f ? Good_ : Bad, TextAnchor.MiddleRight);
        }

        void End(float u)
        {
            float a = still ? 1f : Mathf.Clamp01(ended - 0.6f); if (a <= 0f) return;
            bool won = world.Money >= World.Debt;
            LabSkin.DrawRounded(On(new Vector3(0f, -2.9f, 0f), 11f, 2.2f), 12f * K, new Color(0.06f, 0.07f, 0.11f, 0.92f * a));
            Label(On(new Vector3(0f, -2.4f, 0f), 11f, 0.8f), won ? world.Money > World.Debt * 1.25f ? "The ship is yours, and there is some left" : "The ship is yours" : "Not this time: the bank keeps the ship", 0.44f * u, won ? new Color(1f, 0.92f, 0.7f, a) : new Color(1f, 0.6f, 0.5f, a));
            Label(On(new Vector3(0f, -3.4f, 0f), 11f, 0.5f), $"{world.Money} of {World.Debt} coins  ·  {world.Delivered} things delivered  ·  N: another sky", 0.31f * u, new Color(1f, 1f, 1f, 0.85f * a), style: FontStyle.Normal);
        }

        void Panel()
        {
            PanelGUI.Begin();
            PanelGUI.Title("Light Cargo", world.Flying ? $"On the way to {world.Islands[world.Bound].Name}" : $"At {world.Islands[world.Here].Name}");
            Map(PanelGUI.Reserve(286f));
            if (!world.Flying && goal >= 0 && goal != world.Here)
            {
                float pace_ = world.Hold.Pace; var way = world.Find(world.At, world.Islands[goal].At, world.Hour, pace_, around);
                float hours = world.Hours(way, world.Hour, pace_, out float shaken); int pay = 0, full = 0;
                foreach (var p in world.Cargo) if (p.To == goal) { full += p.Pay; var q = p.Copy(); q.State = Mathf.Clamp(q.State - q.Loss * hours, 0f, 1.3f); pay += World.Paid(q, world.Hour + hours); }
                PanelGUI.Value(world.Islands[goal].Name, $"{hours:0.0} h{(shaken > 0.05f ? $", {shaken:0.0} in a storm" : "")}", shaken > 0.05f ? Bad : (Color?)null);
                PanelGUI.Value("Would be paid there", full > 0 ? $"{pay} of {full}" : "nothing for it aboard", pay < full * 0.9f ? Bad : Coin);
                if (PanelGUI.Button("Cast off (Space)")) Leave();
            }
            else if (!world.Flying && !world.Over) PanelGUI.Muted("Click an island to go there");
            around = PanelGUI.Toggle("Go round storms (A)", around);

            PanelGUI.Header("The ship");
            PanelGUI.Value("Weight", $"{world.Hold.Mass:0} of {Hold.Lift:0} kg", world.TooHeavy ? Bad : (Color?)null);
            PanelGUI.Value("Leans", Mathf.Abs(world.Hold.Lean) < 0.08f ? "no" : $"{Mathf.Abs(world.Hold.Lean) * 9f:0.0}° {(world.Hold.Lean > 0f ? "forwards" : "back")}", Mathf.Abs(world.Hold.Lean) > 0.3f ? Bad : (Color?)null);
            PanelGUI.Value("Speed", $"{world.Hold.Pace * 100f:0} %");

            PanelGUI.Header("Help");
            bool was = autopilot, now = PanelGUI.Toggle("Autopilot (P)", autopilot); if (now != was) SetPilot(now);
            if (!autopilot && PanelGUI.Button("Pack it for me (Q)")) Pack();
            pace = PanelGUI.Slider("Hours a second (hold T: ×5)", pace, 0.2f, 4f, "0.0");
            sounds.Volume = PanelGUI.Slider("Sound", sounds.Volume, 0f, 1f);
            if (PanelGUI.Button("Another sky (N)")) { seed++; Enter(); }

            if (labAt < 0) { if (PanelGUI.Button("Lab: three ways of packing")) labAt = 0; }
            else
            {
                PanelGUI.Header(labAt < LabCareers * 3 ? $"Lab: {labAt / 3} of {LabCareers} skies" : $"Lab: {LabCareers} skies, six days each");
                float best = 1f; foreach (var l in lab) foreach (float m in l) best = Mathf.Max(best, m);
                for (int k = 0; k < 3; k++)
                {
                    float sum = 0f; int paid = 0; foreach (float m in lab[k]) { sum += m; if (m >= World.Debt) paid++; }
                    if (lab[k].Count == 0) continue;
                    PanelGUI.Value(Ways[k], $"{sum / lab[k].Count:0}, paid {paid} of {lab[k].Count}");
                    var r = PanelGUI.Reserve(14f); LabSkin.DrawRounded(r, 3f * K, new Color(1f, 1f, 1f, 0.06f));
                    foreach (float m in lab[k]) Dot(new Vector2(r.x + r.width * m / best * 0.98f, r.center.y), 4f * K, m >= World.Debt ? Good_ : Bad);
                    Fill(new Rect(r.x + r.width * World.Debt / best * 0.98f - 1f, r.y - 2f, 2f, r.height + 4f), Coin);
                }
            }
            PanelGUI.End();
        }

        void Dot(Vector2 at, float r, Color c) { var old = GUI.color; GUI.color = c; GUI.DrawTexture(new Rect(at.x - r, at.y - r, r * 2f, r * 2f), round); GUI.color = old; }
        static void Fill(Rect r, Color c) { var old = GUI.color; GUI.color = c; GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = old; }

        void Line(Vector2 a, Vector2 b, Color c)
        {
            int n = Mathf.Max(1, Mathf.RoundToInt((b - a).magnitude / (7f * K)));
            for (int i = 0; i <= n; i++) Dot(Vector2.Lerp(a, b, (float)i / n), 1.6f * K, c);
        }

        void Map(Rect r)
        {
            LabSkin.DrawRounded(r, 8f * K, new Color(0.13f, 0.24f, 0.37f));
            var e = Event.current;
            GUI.BeginClip(r);
            Vector2 P(Spot s) => new Vector2(s.X / World.East * r.width, (1f - s.Y / World.North) * r.height);
            for (int i = 0; i < world.StormCount; i++)
            {
                // Where it is going, fainter
                for (int k = 2; k >= 0; k--) { var s = world.StormAt(i, world.Hour + k * 4f); Dot(P(s.At), s.Radius / World.East * r.width, k == 0 ? new Color(0.05f, 0.06f, 0.12f, 0.75f) : new Color(0.05f, 0.06f, 0.12f, 0.2f)); }
                var now = world.StormAt(i, world.Hour); Label(new Rect(P(now.At).x - 40f * K, P(now.At).y - 8f * K, 80f * K, 16f * K), "storm", 11f * K, new Color(1f, 1f, 1f, 0.5f), style: FontStyle.Normal);
            }
            if (world.Flying) for (int i = 0; i + 1 < world.Way.Count; i++) Line(P(world.Way[i]), P(world.Way[i + 1]), new Color(1f, 1f, 1f, 0.75f));
            else if (goal >= 0 && goal != world.Here) { var way = world.Find(world.At, world.Islands[goal].At, world.Hour, world.Hold.Pace, around); for (int i = 0; i + 1 < way.Count; i++) Line(P(way[i]), P(way[i + 1]), new Color(1f, 0.92f, 0.6f, 0.9f)); }
            for (int i = 0; i < world.Islands.Length; i++)
            {
                var at = P(world.Islands[i].At); int aboard = 0, here = 0;
                foreach (var p in world.Cargo) if (p.To == i) aboard++;
                foreach (var p in world.Islands[world.Here].Offers) if (p.To == i && !world.Flying) here++;
                bool near = (e.mousePosition - at).magnitude < 20f * K;
                if (i == goal || near) Dot(at, 15f * K, new Color(1f, 1f, 1f, i == goal ? 0.9f : 0.45f));
                Dot(at, 11.5f * K, Models.Flags[i]);
                if (aboard > 0) Label(new Rect(at.x - 12f * K, at.y - 10f * K, 24f * K, 20f * K), aboard.ToString(), 14f * K, Color.white, dark: true);
                string name = world.Islands[i].Name + (here > 0 ? $" · {here}" : "");
                float half = name.Length * 3.6f * K, mid = Mathf.Clamp(at.x, half, r.width - half);
                Label(new Rect(mid - 70f * K, at.y > r.height - 30f * K ? at.y - 29f * K : at.y + 11f * K, 140f * K, 18f * K), name, 12.5f * K, Color.white, dark: true);
                if (near && e.type == EventType.MouseDown && !world.Flying && !autopilot && i != world.Here) { goal = i; sounds.Play("take", 0.5f); e.Use(); }
            }
            var me = P(world.At); Dot(me, 7f * K, new Color(0.1f, 0.1f, 0.14f)); Dot(me, 5f * K, Color.white);
            GUI.EndClip();
        }
    }
}
