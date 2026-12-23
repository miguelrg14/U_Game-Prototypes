// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Prototypes.Shared;

namespace Prototypes.LongWayRound
{
    /// <summary> The tailor of a planet of quilt, so small that a needle thrown well goes right round it and comes back to your hand </summary>
    [DemoScene("LW_LongWayRound")]
    public class LongWayRoundDemo : MonoBehaviour
    {
        sealed class Puppet { public Transform Root; public readonly List<Transform> Parts = new List<Transform>(); public readonly List<MeshRenderer> Looks = new List<MeshRenderer>(); public int Frame; }
        struct Speck { public Vector3 At, Velocity; public float Life, Long, Size; public Color Colour; }

        static readonly Color[] Cloths = { new Color(0.95f, 0.88f, 0.72f), new Color(0.95f, 0.53f, 0.45f), new Color(0.92f, 0.71f, 0.27f), new Color(0.58f, 0.81f, 0.65f), new Color(0.51f, 0.72f, 0.9f), new Color(0.73f, 0.62f, 0.86f) };
        static readonly Color Thread = new Color(1f, 0.97f, 0.9f), GoldThread = new Color(1f, 0.8f, 0.2f), Cyan = new Color(0.3f, 0.95f, 1f), Dim = new Color(1f, 1f, 1f, 0.16f), Night = new Color(0.1f, 0.08f, 0.16f, 0.78f);

        Planet planet; World world; Tailor tailor; Synth sounds; Ribbon ribbon;
        Camera cam; Light sun; UniversalRenderPipelineAsset pipeline; float shadowDistance;
        Material quilt, things, sky, hollow;
        readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
        readonly Dictionary<object, Puppet> puppets = new Dictionary<object, Puppet>();
        readonly Dictionary<Needle, List<Vector3>> trails = new Dictionary<Needle, List<Vector3>>();
        readonly Dictionary<Tear, Mesh> rips = new Dictionary<Tear, Mesh>();
        readonly List<Speck> specks = new List<Speck>();
        readonly List<object> gone = new List<object>();
        readonly List<Vector3> path = new List<Vector3>(), loop = new List<Vector3>();
        readonly List<Transform> clouds = new List<Transform>();
        Transform stage; Puppet doll; Transform held; MaterialPropertyBlock block;

        int level, seed = 1; bool autopilot, help = true, map = true, still, mouse, started, waitRelease;
        float accumulator, clock, shake, ended, stepped, pull, drawPose;
        Vector3 up = Vector3.up, heading = Vector3.forward, dollUp = Vector3.up;
        float pitch = 14f, lookPitch;
        bool jump, pins;
        string news = ""; float newsFor;
        string show;
        bool measure; int frames; float spent;

        // the marked target and the two ways of reaching it
        object marked; Aimer near, far; float askIn; Shot? shortShot, longShot; Vector3 askedFrom;
        Needle riding; readonly HashSet<Needle> golden = new HashSet<Needle>();
        // a hundred shots from anywhere
        Aimer lab; System.Random labRandom; int labDone = 100, labAsk; readonly int[] labGot = new int[2]; long labFlights; double labMs; bool labRan; Vector3 labFrom, labTo;

        // ───────────────────────────── Setting up ─────────────────────────────

        void Awake()
        {
            cam = Camera.main; cam.orthographic = false; cam.fieldOfView = 60f; cam.nearClipPlane = 0.1f; cam.farClipPlane = 200f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.95f, 0.75f, 0.6f);
            if (cam.GetComponent<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();
            sun = FindFirstObjectByType<Light>(); if (sun == null) sun = new GameObject("Sun", typeof(Light)).GetComponent<Light>();
            sun.type = LightType.Directional; sun.shadows = LightShadows.Soft; sun.intensity = 1.2f;
            pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (pipeline != null) { shadowDistance = pipeline.shadowDistance; pipeline.shadowDistance = 45f; }

            var cloth = Resources.Load<Shader>("LongWayRound-Cloth"); var glow = Resources.Load<Shader>("LongWayRound-Glow");
            quilt = new Material(cloth) { hideFlags = HideFlags.HideAndDontSave }; quilt.SetFloat("_Kind", 0f);
            things = new Material(cloth) { hideFlags = HideFlags.HideAndDontSave }; things.SetFloat("_Kind", 1f);
            sky = new Material(glow) { hideFlags = HideFlags.HideAndDontSave, renderQueue = 1000 }; sky.SetFloat("_Kind", 2f);
            hollow = new Material(glow) { hideFlags = HideFlags.HideAndDontSave, renderQueue = 2900 }; hollow.SetFloat("_Kind", 1f);
            ribbon = new Ribbon(glow); block = new MaterialPropertyBlock();
            sounds = Sounds.Make(gameObject);
            planet = new Planet();
            near = new Aimer(planet); far = new Aimer(planet); lab = new Aimer(planet);
            Sew();

            meshes["planet"] = planet.Build();
            meshes["sky"] = new Shaper().Ball(Vector3.zero, Vector3.one * 90f, Color.white, null, 24).Done("Sky");
            meshes["body"] = Models.Body(); meshes["head"] = Models.Head(); meshes["leg"] = Models.Leg(); meshes["arm"] = Models.Arm();
            meshes["grub"] = Models.GrubHead(); meshes["ring0"] = Models.GrubRing(false); meshes["ring1"] = Models.GrubRing(true);
            meshes["weevil"] = Models.Weevil(); meshes["beetle"] = Models.Beetle(); meshes["needle"] = Models.Needle(Models.Steel); meshes["gold"] = Models.Needle(Models.Gold); meshes["lint"] = Models.Lint();
            for (int i = 0; i < 6; i++) { meshes["button" + i] = Models.Button(Models.Buttons[i]); meshes["home" + i] = Models.Home(Models.Buttons[i]); }
            for (int i = 0; i < 3; i++) meshes["cloud" + i] = Models.Cloud(i + 2);

            var args = Environment.GetCommandLineArgs();
            string Text(string flag) { int i = Array.IndexOf(args, flag); return i >= 0 && i + 1 < args.Length ? args[i + 1] : null; }
            float Number(string flag, float other) => float.TryParse(Text(flag), NumberStyles.Float, CultureInfo.InvariantCulture, out float v) ? v : other;
            bool Has(string flag) => Array.IndexOf(args, flag) >= 0;
            // -lwBot, -lwLevel N, -lwSeed N, -lwWave N, -lwTime SECONDS (the bot plays that long first), -lwAim (a throw being drawn), -lwMap 0, -lwStill,
            // -lwShow tailor|grub|weevil|beetle|tear|long: for pictures
            autopilot = started = Has("-lwBot"); level = Mathf.Clamp((int)Number("-lwLevel", 0f), 0, 2); seed = (int)Number("-lwSeed", 1f); map = Number("-lwMap", 1f) > 0f; still = Has("-lwStill"); show = Text("-lwShow");
            New();
            help = level == 0;
            if (Has("-lwFps")) { measure = true; QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; }
            int wave = (int)Number("-lwWave", 0f); if (wave > 1) { world.Wave = wave - 1; world.Rest = 0.1f; }
            float ahead = Number("-lwTime", 0f);
            if (ahead > 0f) { var bot = new Tailor(world); for (int i = 0; i < ahead / World.Dt && !world.Over; i++) Advance(bot.Think(40000), false); tailor = bot; heading = world.Facing; }
            up = planet.Up(world.Feet); heading = World.Flat(world.Facing, world.Feet); dollUp = up;
            if (show != null) Pose();
            if (Has("-lwAim")) PoseAim();
        }

        /// <summary> Thirty two patches of cloth, no two neighbours of one colour </summary>
        void Sew()
        {
            var at = new Vector4[32]; var colour = new Vector4[32]; var chosen = new int[32]; var r = new System.Random(12);
            for (int i = 0; i < 32; i++)
            {
                float y = 1f - (2f * i + 1f) / 32f, a = i * 2.39996f, q = Mathf.Sqrt(1f - y * y);
                var d = (new Vector3(q * Mathf.Cos(a), y, q * Mathf.Sin(a)) + Planet.Somewhere(r) * 0.14f).normalized;
                var taken = new bool[6];
                for (int j = 0; j < i; j++) if (Vector3.Dot(d, at[j]) > 0.72f) taken[chosen[j]] = true;
                int c = r.Next(6); for (int k = 0; k < 6 && taken[c]; k++) c = (c + 1) % 6;
                chosen[i] = c; at[i] = new Vector4(d.x, d.y, d.z, (i * 3 + 1) % 5); colour[i] = Cloths[c];
            }
            Shader.SetGlobalVectorArray("_LwPatch", at); Shader.SetGlobalVectorArray("_LwCloth", colour);
        }

        void New()
        {
            world = new World(planet, seed, World.Levels[level]); riding = null; golden.Clear(); tailor = new Tailor(world);
            if (stage != null) Destroy(stage.gameObject);
            foreach (var m in rips.Values) Destroy(m);
            puppets.Clear(); trails.Clear(); rips.Clear(); specks.Clear(); clouds.Clear(); held = null; marked = null; ended = 0f; news = ""; newsFor = 0f; accumulator = 0f;
            stage = new GameObject("Planet").transform;
            Show("Ground", meshes["planet"], quilt, stage, false);
            Show("Sky", meshes["sky"], sky, stage, false).name = "Sky";
            var strewn = Models.Strewn(planet, 21, d => { foreach (var b in world.Buttons) if (Planet.Angle(d, b.Home) < 0.09f) return false; return true; });
            if (meshes.TryGetValue("strewn", out var old)) Destroy(old);
            meshes["strewn"] = strewn; Show("Strewn", strewn, things, stage, true);
            for (int i = 0; i < 6; i++)
            {
                var h = world.Buttons[i].Home;
                var t = Show("Home", meshes["home" + i], things, stage, false); t.SetPositionAndRotation(h, Quaternion.FromToRotation(Vector3.up, planet.Normal(h)));
            }
            var r = new System.Random(8);
            for (int i = 0; i < 14; i++)
            {
                var d = Planet.Somewhere(r); var t = Show("Cloud", meshes["cloud" + i % 3], things, stage, false);
                t.SetPositionAndRotation(d * (33f + 14f * (float)r.NextDouble()), Quaternion.FromToRotation(Vector3.up, d) * Quaternion.Euler(0f, 360f * (float)r.NextDouble(), 0f)); clouds.Add(t);
            }
            doll = new Puppet { Root = new GameObject("Tailor").transform }; doll.Root.SetParent(stage, false);
            Part(doll, "body", Vector3.zero); Part(doll, "head", new Vector3(0f, 0.86f, 0f));
            Part(doll, "leg", new Vector3(-0.13f, 0.4f, 0f)); Part(doll, "leg", new Vector3(0.13f, 0.4f, 0f));
            Part(doll, "arm", new Vector3(-0.24f, 0.77f, 0f)); Part(doll, "arm", new Vector3(0.24f, 0.77f, 0f));
            held = Show("Held", meshes["needle"], things, stage, true);
            up = planet.Up(world.Feet); dollUp = up; heading = world.Facing; pitch = 14f; waitRelease = true;
        }

        Transform Show(string name, Mesh mesh, Material with, Transform under, bool shadow)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)); go.transform.SetParent(under, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.GetComponent<MeshRenderer>(); r.sharedMaterial = with; r.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return go.transform;
        }

        Transform Part(Puppet p, string mesh, Vector3 at)
        {
            var t = Show(mesh, meshes[mesh], things, p.Root, true); t.localPosition = at; p.Parts.Add(t); p.Looks.Add(t.GetComponent<MeshRenderer>()); return t;
        }

        void OnDestroy()
        {
            Mouse(false);
            if (pipeline != null) pipeline.shadowDistance = shadowDistance;
            sounds?.Dispose(); ribbon?.Dispose();
            foreach (var m in meshes.Values) Destroy(m);
            foreach (var m in rips.Values) Destroy(m);
            foreach (var m in new[] { quilt, things, sky, hollow }) Destroy(m);
        }

        // ───────────────────────────── Pictures ─────────────────────────────

        void Pose()
        {
            still = true; started = true; autopilot = true;
            if (show == "long")
            {
                // the bot plays until a needle of its own is well on its way round
                for (int i = 0; i < 60 * 400 && !world.Over; i++)
                {
                    Advance(tailor.Think(40000), false);
                    if (world.Flying.Exists(n => n.Stuck == 0f && n.Swept > 3.9f && !n.Spent)) break;
                }
                return;
            }
            world.Creatures.Clear(); world.Tears.Clear(); world.Flying.Clear(); world.Lints.Clear(); world.Rest = 1e9f; world.Wave = 2;
            var front = World.Flat(heading, world.Feet);
            if (show == "tear")
            {
                var t = world.Open(planet.Walk(world.Feet, front, 3.2f), 1e9f);
                t.Stitches.Add(World.Flat(Quaternion.AngleAxis(70f, t.At.normalized) * front, t.At));
                var b = world.Buttons[0]; b.Place = Place.Gone; t.Inside.Add(b);
            }
            else if (show != "tailor" && Enum.TryParse(show, true, out Kind kind))
            {
                var c = world.Add(kind, planet.Walk(world.Feet, front, 3f));
                c.Facing = World.Flat(Quaternion.AngleAxis(35f, c.At.normalized) * -front, c.At); c.Wait = 2f;
            }
        }

        void PoseAim()
        {
            still = true; started = true; autopilot = false;
            if (world.Tears.Count == 0) world.Open(planet.Walk(world.Feet, World.Flat(Quaternion.AngleAxis(20f, up) * heading, world.Feet), 9f), 1e9f);
            marked = world.Tears[0];
            var tear = (Tear)marked; var to = tear.At + tear.At.normalized * 0.8f;
            foreach (var (aimer, way) in new[] { (near, Way.Short), (far, Way.Long) })
            {
                aimer.Ask(world.Eye, _ => to, new float[] { 10f, 10.5f, 11f, 11.5f, 12f }, null, way);
                while (!aimer.Run(100000)) { }
            }
            shortShot = near.Best; longShot = far.Best; askIn = 1e9f;
            var s = longShot;
            float Steep(Shot? x) => x.HasValue ? Mathf.Abs(90f - Vector3.Angle(up, x.Value.Dir)) : 999f;
            if (Steep(longShot) > 35f && Steep(shortShot) < Steep(longShot)) s = shortShot;
            if (!s.HasValue) return;
            heading = World.Flat(s.Value.Dir, world.Feet); world.Facing = heading;
            pitch = 90f - Vector3.Angle(up, s.Value.Dir); world.Drawn = World.DrawTime(s.Value.Speed);
        }

        // ───────────────────────────── Playing ─────────────────────────────

        void Mouse(bool on)
        {
            mouse = on;
            Cursor.lockState = on ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !on;
        }

        bool Playing => autopilot || mouse;

        void Keys()
        {
            if (LabInput.KeyDown(Key.P)) { autopilot = !autopilot; started = true; still = false; if (autopilot) { tailor = new Tailor(world); Mouse(false); } else heading = World.Flat(cam.transform.forward, world.Feet); }
            if (LabInput.KeyDown(Key.Digit1)) Restart(0); if (LabInput.KeyDown(Key.Digit2)) Restart(1); if (LabInput.KeyDown(Key.Digit3)) Restart(2);
            if (LabInput.KeyDown(Key.N)) { seed++; New(); }
            if (LabInput.KeyDown(Key.Enter)) New();
            if (LabInput.KeyDown(Key.Tab)) Mouse(false);
            if (LabInput.KeyDown(Key.F)) MarkNext();
            if (LabInput.KeyDown(Key.G)) help = !help;
            if (LabInput.KeyDown(Key.V)) riding = riding == null ? Latest() : null;
            if (mouse && Cursor.lockState != CursorLockMode.Locked) Mouse(false);
            bool took = false;
            if (!autopilot && !mouse && LabInput.LeftDown && !LabInput.MouseOverPanel && LabInput.MousePosition.x > PanelGUI.LeftInset)
            {
                Mouse(true); took = true; started = true; still = false; waitRelease = true;
            }
            if (!LabInput.LeftHeld && !took) waitRelease = false;
            if (mouse && !took)
            {
                var d = LabInput.MouseDelta * 0.11f;
                heading = Quaternion.AngleAxis(d.x, up) * heading;
                pitch = Mathf.Clamp(pitch + d.y, -30f, 80f);
            }
            if (mouse) { jump |= LabInput.KeyDown(Key.Space); pins |= LabInput.KeyDown(Key.E); }
        }

        void Restart(int n) { level = n; help = n == 0; New(); }

        Needle Latest() { for (int i = world.Flying.Count - 1; i >= 0; i--) if (world.Flying[i].Stuck == 0f) return world.Flying[i]; return null; }

        Vector3 AimDir => Quaternion.AngleAxis(-pitch, Vector3.Cross(up, heading)) * heading;

        void MarkNext()
        {
            var all = new List<object>(); all.AddRange(world.Tears); all.AddRange(world.Creatures);
            marked = all.Count == 0 ? null : all[(all.IndexOf(marked) + 1) % all.Count];
            shortShot = longShot = null; near.Drop(); far.Drop(); askIn = 0f;
        }

        Vector3 Mark3 => marked is Tear t ? t.At + t.At.normalized * 0.8f : marked is Creature c ? c.At + c.At.normalized * 0.5f : default;

        /// <summary> Looks for the short and the long answer to the marked target, a slice each frame </summary>
        void Solve(int budget)
        {
            if (marked is Tear t && !world.Tears.Contains(t) || marked is Creature c && !world.Creatures.Contains(c)) { marked = null; shortShot = longShot = null; }
            if (marked == null) return;
            askIn -= Time.deltaTime;
            if (askIn <= 0f && !near.Busy && !far.Busy && (world.Drawn <= 0f || marked is Creature))
            {
                askIn = 0.5f; var eye = world.Eye; var target = marked; askedFrom = eye; float drawnAlready = world.Drawn;
                Func<float, float> delay = v => Mathf.Max(0f, World.DrawTime(v) - drawnAlready);
                Func<float, Vector3> at; Func<Shot, bool> wanted = null;
                if (target is Tear tear)
                {
                    var m = Mark3; at = _ => m;
                    wanted = s => { var h = World.Flat(s.Arrival, tear.At); foreach (var k in tear.Stitches) if (Vector3.Dot(k, h) >= 0.42f) return false; return true; };
                }
                else { var creature = (Creature)target; at = x => world.Expected(creature, x); }
                float[] speeds = { 9f, 10f, 11f, 12f, 13f };
                near.Ask(eye, at, speeds, wanted, Way.Short, delay); far.Ask(eye, at, speeds, wanted, Way.Long, delay);
            }
            if (near.Busy) { if (near.Run(budget / 2)) shortShot = near.Best; }
            if (far.Busy) { if (far.Run(budget / 2)) longShot = far.Best; }
        }

        Orders Hand()
        {
            var o = new Orders { Aim = AimDir };
            var right = Vector3.Cross(up, heading);
            if (LabInput.KeyHeld(Key.W) || LabInput.KeyHeld(Key.UpArrow)) o.Move += heading;
            if (LabInput.KeyHeld(Key.S) || LabInput.KeyHeld(Key.DownArrow)) o.Move -= heading;
            if (LabInput.KeyHeld(Key.D) || LabInput.KeyHeld(Key.RightArrow)) o.Move += right;
            if (LabInput.KeyHeld(Key.A) || LabInput.KeyHeld(Key.LeftArrow)) o.Move -= right;
            o.Draw = LabInput.LeftHeld && !waitRelease; o.Catch = LabInput.RightHeld; o.Jump = jump; o.Pins = pins; jump = pins = false;
            if (help && !o.Draw && world.Drawn > 0f && marked != null) Assist(ref o);
            return o;
        }

        void Assist(ref Orders o)
        {
            float speed = World.SpeedAt(world.Drawn);
            if ((world.Eye - askedFrom).sqrMagnitude > 0.06f) return;
            foreach (var s in new[] { shortShot, longShot })
                if (s.HasValue && Vector3.Angle(o.Aim, s.Value.Dir) < 2.5f && Mathf.Abs(speed - s.Value.Speed) < 0.4f) { o.Aim = s.Value.Dir; o.Speed = s.Value.Speed; Say("aim help took it", 1.2f); return; }
        }

        /// <summary> One step of the rules, and what follows from it </summary>
        void Advance(in Orders o, bool loud)
        {
            world.Step(o);
            foreach (var n in world.Flying)
            {
                if (!trails.TryGetValue(n, out var trail)) trails[n] = trail = new List<Vector3> { n.At };
                if (n.Stuck > 0f) { if (trail.Count > 1) trail.RemoveAt(0); continue; }
                trail.Add(n.At); if (trail.Count > 90) trail.RemoveAt(0);
            }
            if (!loud) return;
            foreach (var n in world.Flying)
                if (n.Gold && n.Stuck == 0f && golden.Add(n)) { sounds.Play("gold", 0.7f); Puff(n.At, GoldThread, 16, 2f, 0.08f); }
            foreach (var (mark, at, worth) in world.Marks) React(mark, at, worth);
        }

        void Say(string s, float seconds = 3f) { news = s; newsFor = seconds; }

        void Sound(string name, Vector3 at, float loud = 1f, float tune = 1f)
        {
            float d = (at - world.Feet).magnitude; var side = cam.transform.InverseTransformPoint(at);
            sounds.Play(name, loud * Mathf.Clamp(1.2f - d / 30f, 0.25f, 1f), d < 1f ? 0f : side.x / (side.magnitude + 0.1f) * 0.6f, tune);
        }

        void Puff(Vector3 at, Color colour, int many, float speed, float size)
        {
            for (int i = 0; i < many; i++)
            {
                var d = UnityEngine.Random.onUnitSphere; if (Vector3.Dot(d, at) < 0f) d = -d * 0.5f;
                specks.Add(new Speck { At = at, Velocity = d * speed * UnityEngine.Random.Range(0.4f, 1f), Long = UnityEngine.Random.Range(0.4f, 0.9f), Size = size * UnityEngine.Random.Range(0.6f, 1.3f), Colour = colour });
            }
        }

        void React(Mark mark, Vector3 at, float worth)
        {
            var over = at + at.normalized * 0.5f;
            switch (mark)
            {
                case Mark.Throw: Sound("throw", at); break;
                case Mark.Stick: Sound("stick", at); Puff(at, Thread, 4, 1f, 0.05f); break;
                case Mark.Hit: Sound("hit", at); Puff(at, worth > 0f ? GoldThread : Thread, 10, 2.5f, 0.09f); break;
                case Mark.Clink: Sound("clink", at); Puff(at, Cyan, 8, 3f, 0.05f); Say("It rang off the shell: come from behind, from above, or gold", 3f); break;
                case Mark.Kill: Sound("kill", at); Puff(over, Thread, 26, 3f, 0.14f); break;
                case Mark.Stitch: Sound("stitch", at, 1f, 1f + 0.18f * (worth - 1f)); Puff(over, GoldThread, 18, 2.5f, 0.06f); if (worth < 3f) Say(worth < 2f ? "One stitch. Two more, from other sides" : "Two stitches. One more, from the side still free", 3f); break;
                case Mark.Sewn: Sound("sewn", at); Puff(over, GoldThread, 50, 4f, 0.09f); Shader.SetGlobalVector("_LwWave", new Vector4(at.x, at.y, at.z, 0f)); wave = 0f; waveAt = at; Say("Sewn shut"); break;
                case Mark.Catch: Sound("catch", at); Puff(at, Cyan, 8, 1.5f, 0.05f); break;
                case Mark.Prick: Sound("prick", at); Say("Your own needle pricked you: hold the right button to catch it", 3f); break;
                case Mark.Hurt: Sound("hurt", at); shake = 0.25f; Puff(at, Models.Coat, 14, 2f, 0.08f); break;
                case Mark.Lint: Sound("lint", at); break;
                case Mark.Open: Sound("open", at, 0.8f); break;
                case Mark.Stolen: Sound("stolen", at, 1.2f); Say("A button has been carried into a tear"); break;
                case Mark.Taken: Sound("catch", at, 0.6f, 0.6f); break;
                case Mark.Back: Sound("back", at); Puff(over, GoldThread, 20, 2f, 0.07f); Say("Button sewn back where it belongs"); break;
                case Mark.Wave: Sound("wave", at); Say($"The planet holds: +{worth:0} for the buttons at home"); break;
                case Mark.Pins: Sound("throw", at, 1f, 1.7f); for (int i = -4; i <= 4; i++) { var d = Quaternion.AngleAxis(i * 8f, at.normalized) * World.Flat(autopilot ? world.Facing : AimDir, at); specks.Add(new Speck { At = at + d * 0.5f, Velocity = d * 9f, Long = 0.3f, Size = 0.07f, Colour = Models.Steel }); } break;
                case Mark.Won: Sound("won", at); break;
                case Mark.Lost: Sound("lost", at); break;
            }
        }

        float wave = 10f; Vector3 waveAt;

        // ───────────────────────────── The frame ─────────────────────────────

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f); clock += dt; newsFor -= dt; shake = Mathf.MoveTowards(shake, 0f, dt);
            Keys();
            if (measure && clock > 3f) { frames++; spent += Time.unscaledDeltaTime; if (spent >= 4f) { UnityEngine.Debug.Log("LW fps " + (frames / spent).ToString("0", CultureInfo.InvariantCulture)); measure = false; } }
#if UNITY_WEBGL && !UNITY_EDITOR
            const int Budget = 5000;
#else
            const int Budget = 12000;
#endif
            if (!still && Playing)
            {
                accumulator += dt; int steps = 0;
                while (accumulator >= World.Dt && steps < 4)
                {
                    accumulator -= World.Dt; steps++;
                    Advance(autopilot ? tailor.Think(steps == 1 ? Budget : 0) : Hand(), true);
                }
                if (steps == 4) accumulator = 0f;
            }
            if (world.Over && !still) { ended += dt; if (mouse && ended > 0.5f) Mouse(false); if (autopilot && ended > 6f) { seed++; New(); } }
            if (!autopilot) Solve(Budget);
            Lab();
            if (wave < 3f) { wave += dt; Shader.SetGlobalVector("_LwWave", new Vector4(waveAt.x, waveAt.y, waveAt.z, wave)); }
            else Shader.SetGlobalVector("_LwWave", new Vector4(0f, 0f, 0f, 10f));
            FollowCamera(dt);
            Puppets(still ? 0f : dt);
            Draw(still ? 0f : dt);
        }

        void FollowCamera(float dt)
        {
            var feet = world.Feet; var real = planet.Up(feet);
            var next = Vector3.Slerp(up, real, 1f - Mathf.Exp(-dt * 8f)); if (dt <= 0f || still) next = real;
            heading = Vector3.ProjectOnPlane(Quaternion.FromToRotation(up, next) * heading, next).normalized; up = next;
            if (autopilot && show != "long")
            {
                var want = World.Flat(world.Facing, feet);
                if (tailor.Plan.HasValue) want = World.Flat(tailor.Plan.Value.Dir, feet);
                if (!still) heading = Vector3.Slerp(heading, want, 1f - Mathf.Exp(-dt * 1.6f)).normalized;
            }
            var right = Vector3.Cross(up, heading);
            pull = Mathf.MoveTowards(pull, world.Drawn > 0f ? 1f : 0f, (still ? 100f : dt) * 2.2f);
            float aimed = autopilot ? (tailor.Plan.HasValue ? 8f : 0f) : pitch;
            float wantLook = aimed * 0.55f + Mathf.Max(0f, aimed - 40f) * 0.45f - 17f - (autopilot ? 8f : 0f) - pull * 6f;
            lookPitch = still || dt <= 0f ? wantLook : Mathf.Lerp(lookPitch, wantLook, 1f - Mathf.Exp(-dt * 12f));
            // drawing, the eye steps aside and turns in, or the orbit would be seen edge on
            var look = Quaternion.AngleAxis(-17f * pull, up) * (Quaternion.AngleAxis(-lookPitch, right) * heading);
            float back = autopilot ? 7.5f : Mathf.Lerp(5f, 9f, pull), high = autopilot ? 2.2f : Mathf.Lerp(2.3f, 4f, pull);
            var place = feet + up * high - look * back + right * Mathf.Lerp(0.8f, 3.4f, pull);
            if (planet.Altitude(place) < 0.6f) place = planet.On(place, 0.6f);
            var rotation = Quaternion.LookRotation(look, up);

            if (show != null && show != "long")
            {
                // close ups
                var front = World.Flat(heading, feet);
                if (show == "tailor") { var face = feet + up * 0.95f; var from = Quaternion.AngleAxis(16f, up) * front; place = face + from * 2.1f + up * 0.3f; rotation = Quaternion.LookRotation(face - up * 0.12f - place, up); }
                else if (show == "tear" && world.Tears.Count > 0) { var t = world.Tears[0].At; var n = t.normalized; place = t + n * 3.1f - World.Flat(front, t) * 2.9f; rotation = Quaternion.LookRotation(t + n * 0.3f - place, n); }
                else if (world.Creatures.Count > 0) { var c = world.Creatures[0].At; var n = c.normalized; var from = Quaternion.AngleAxis(world.Creatures[0].Kind == Kind.Grub ? 52f : 25f, n) * World.Flat(world.Creatures[0].Facing, c); place = c + n * 1.25f + from * 2.4f; rotation = Quaternion.LookRotation(c + n * 0.45f - place, n); }
            }
            if (show == "long")
            {
                var n = world.Flying.Find(x => x.Stuck == 0f && x.Swept > 3f);
                if (n != null && trails.TryGetValue(n, out var trail) && trail.Count > 10)
                {
                    // from outside the plane of the throw, so that the whole circle shows
                    var normal = Vector3.Cross(n.At, n.Velocity).normalized;
                    if (Vector3.Dot(normal, feet) < 0f) normal = -normal;
                    place = (normal * 2.2f + feet.normalized).normalized * 37f;
                    rotation = Quaternion.LookRotation(-place, up);
                }
            }
            if (riding != null && (!world.Flying.Contains(riding) || riding.Stuck > 0f)) riding = null;
            if (riding != null)
            {
                var over = riding.At.normalized; var way = riding.Velocity.normalized;
                place = riding.At - way * 3.5f + over * 1.6f; rotation = Quaternion.LookRotation(riding.At + way * 3f - place, over);
            }
            if (shake > 0f) place += UnityEngine.Random.insideUnitSphere * shake * 0.3f;
            cam.transform.SetPositionAndRotation(place, rotation);
            cam.ResetProjectionMatrix(); var m = cam.projectionMatrix; m.m02 += -(PanelGUI.LeftInset - PanelGUI.ScreenWidth) / Screen.width; cam.projectionMatrix = m;

            var light = (up * 0.75f + cam.transform.right * 0.55f - cam.transform.forward * 0.35f).normalized;
            sun.transform.rotation = Quaternion.LookRotation(-light);
            Shader.SetGlobalVector("_LwSun", light); Shader.SetGlobalVector("_LwUp", show == "long" ? cam.transform.up : up);
            // the moon hangs a little over the horizon, wherever you stand
            Shader.SetGlobalVector("_LwMoon", (new Vector3(0.25f, 0.35f, 0.9f)).normalized);
            stage.Find("Sky").position = place;
        }

        // ───────────────────────────── Puppets ─────────────────────────────

        Puppet Get(object key, Func<Puppet> make)
        {
            if (!puppets.TryGetValue(key, out var p)) puppets[key] = p = make();
            p.Frame = Time.frameCount;
            return p;
        }

        Puppet Make(string name) { var p = new Puppet { Root = new GameObject(name).transform }; p.Root.SetParent(stage, false); return p; }
        Puppet Single(string mesh) { var p = Make(mesh); Part(p, mesh, Vector3.zero); return p; }

        Quaternion Stand(Vector3 at, Vector3 facing)
        {
            var n = planet.Normal(at); var f = Vector3.ProjectOnPlane(facing, n);
            if (f.sqrMagnitude < 1e-6f) f = Vector3.ProjectOnPlane(Vector3.forward, n);
            return Quaternion.LookRotation(f.normalized, n);
        }

        void Flash(Puppet p, float amount)
        {
            block.Clear(); block.SetFloat("_Flash", amount);
            foreach (var r in p.Looks) r.SetPropertyBlock(block);
        }

        void Puppets(float dt)
        {
            DressDoll(dt);
            foreach (var c in world.Creatures)
            {
                var p = Get(c, () =>
                {
                    if (c.Kind != Kind.Grub) return Single(c.Kind == Kind.Weevil ? "weevil" : "beetle");
                    var g = Make("Grub"); Part(g, "grub", Vector3.zero); for (int i = 0; i < 5; i++) Part(g, "ring" + i % 2, Vector3.zero); return g;
                });
                p.Root.SetPositionAndRotation(c.At, Stand(c.At, c.Facing));
                if (c.Kind == Kind.Grub)
                {
                    float gnaw = c.Gnaw > 0f ? Mathf.Sin(clock * 22f) * 0.06f : 0f;
                    for (int i = 0; i < 6; i++)
                    {
                        float ripple = Mathf.Max(0f, Mathf.Sin(c.Stride * 9f - i * 1.1f));
                        float size = i == 0 ? 1f : 1.04f - i * 0.11f;
                        p.Parts[i].localScale = Vector3.one * size;
                        p.Parts[i].localPosition = new Vector3(0f, (i == 0 ? 0.36f + gnaw : 0.23f * size) + 0.13f * ripple, 0.38f - i * 0.25f);
                        p.Parts[i].localRotation = i == 0 ? Quaternion.Euler(-12f, 0f, 0f) : Quaternion.identity;
                    }
                }
                else
                {
                    float swell = c.Kind == Kind.Weevil && c.Wait < 1f && c.Wait > 0f ? (1f - c.Wait) * 0.28f : 0f;
                    var body = p.Parts[0];
                    body.localScale = Vector3.one * (1f + swell + (swell > 0f ? Mathf.Sin(clock * 30f) * 0.02f : 0f));
                    body.localPosition = Vector3.up * Mathf.Abs(Mathf.Sin(c.Stride * 8f)) * 0.05f;
                    body.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(c.Stride * 8f) * 4f);
                }
                Flash(p, Mathf.Clamp01(c.Hurt * 2.5f));
            }
            foreach (var n in world.Flying)
            {
                var p = Get(n, () => Single("needle"));
                p.Parts[0].GetComponent<MeshFilter>().sharedMesh = meshes[n.Gold ? "gold" : "needle"];
                var d = n.Velocity.normalized;
                p.Root.SetPositionAndRotation(n.Stuck > 0f ? n.At - d * 0.2f : n.At, Quaternion.LookRotation(d, n.At.normalized));
                p.Root.localScale = Vector3.one * (n.Stuck > 0f ? 1f : 1.25f);
            }
            foreach (var l in world.Lints)
            {
                var p = Get(l, () => Single("lint"));
                p.Root.SetPositionAndRotation(l.At, Quaternion.Euler(clock * 290f, clock * 170f, l.Time * 90f));
            }
            for (int i = 0; i < world.Buttons.Count; i++)
            {
                var b = world.Buttons[i]; int k = i;
                var p = Get(b, () => Single("button" + k));
                var n = b.At.normalized;
                p.Root.gameObject.SetActive(b.Place != Place.Gone);
                if (b.Place == Place.Home) p.Root.SetPositionAndRotation(planet.On(b.At, 0.02f), Stand(b.At, Vector3.right));
                else if (b.Place == Place.Loose) p.Root.SetPositionAndRotation(planet.On(b.At, 0.35f + 0.12f * Mathf.Sin(clock * 4f + k)), Stand(b.At, Vector3.right) * Quaternion.Euler(Mathf.Sin(clock * 2f) * 25f, clock * 90f, 25f));
                else if (b.Place == Place.Carried)
                {
                    var c = world.Creatures.Find(x => x.Holds == b);
                    if (c != null) p.Root.SetPositionAndRotation(c.At + c.At.normalized * 0.86f, Stand(c.At, c.Facing) * Quaternion.Euler(12f, 0f, 0f));
                }
                else if (b.Place == Place.Mine) p.Root.SetPositionAndRotation(doll.Root.TransformPoint(new Vector3(0f, 0.68f, -0.38f)), doll.Root.rotation * Quaternion.Euler(-90f, 0f, 0f));
                p.Root.localScale = Vector3.one * (b.Place == Place.Mine ? 0.8f : 1f);
            }
            foreach (var t in world.Tears)
            {
                var p = Get(t, () =>
                {
                    var tear = Make("Tear"); var mesh = Rip(t.At); rips[t] = mesh;
                    var at = Show("Rip", mesh, hollow, tear.Root, false); tear.Looks.Add(at.GetComponent<MeshRenderer>()); return tear;
                });
                float open = Mathf.Clamp01(t.Age * 1.6f + (still ? 1f : 0f)) * (1f - t.Stitches.Count / 3.6f);
                block.Clear(); block.SetFloat("_Open", open); p.Looks[0].SetPropertyBlock(block);
            }
            gone.Clear();
            foreach (var pair in puppets) if (pair.Value.Frame != Time.frameCount) gone.Add(pair.Key);
            foreach (var key in gone)
            {
                Destroy(puppets[key].Root.gameObject); puppets.Remove(key);
                if (key is Needle n) trails.Remove(n);
                if (key is Tear t && rips.TryGetValue(t, out var mesh)) { Destroy(mesh); rips.Remove(t); }
            }
            for (int i = 0; i < clouds.Count; i++) clouds[i].RotateAround(Vector3.zero, Vector3.up, dt * (0.6f + 0.1f * (i % 4)));
        }

        /// <summary> A lens of darkness lying on the ground, following its shape </summary>
        Mesh Rip(Vector3 at)
        {
            const int Along = 28, Across = 8;
            var n = at.normalized; var x = Vector3.Cross(n, Mathf.Abs(n.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
            x = Quaternion.AngleAxis(Mathf.Repeat(at.x * 77f + at.z * 31f, 180f), n) * x; var y = Vector3.Cross(n, x);
            var v = new List<Vector3>(); var uv = new List<Vector4>(); var tri = new List<int>();
            for (int j = 0; j <= Across; j++)
                for (int i = 0; i <= Along; i++)
                {
                    float a = 2f * i / Along - 1f, b = 2f * j / Across - 1f;
                    v.Add(planet.On(at + x * (a * 1.45f) + y * (b * 0.72f), 0.05f)); uv.Add(new Vector4(a, b * 1.2f, 0f, 0f));
                    if (i == Along || j == Across) continue;
                    int k = j * (Along + 1) + i; tri.AddRange(new[] { k, k + Along + 1, k + 1, k + 1, k + Along + 1, k + Along + 2 });
                }
            var m = new Mesh { name = "Rip", hideFlags = HideFlags.HideAndDontSave }; m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(tri, 0); m.RecalculateBounds(); return m;
        }

        void DressDoll(float dt)
        {
            var feet = world.Feet;
            dollUp = still || dt <= 0f ? planet.Up(feet) : Vector3.Slerp(dollUp, planet.Up(feet), 1f - Mathf.Exp(-dt * 12f));
            var f = Vector3.ProjectOnPlane(world.Facing, dollUp).normalized;
            var want = Quaternion.LookRotation(f, dollUp);
            doll.Root.rotation = still || dt <= 0f ? want : Quaternion.Slerp(doll.Root.rotation, want, 1f - Mathf.Exp(-dt * 16f));
            float moved = (feet - doll.Root.position).magnitude;
            if (moved < 1f && world.Grounded) stepped += moved;
            float walking = moved > 0.005f ? 1f : 0f;
            doll.Root.position = feet;
            float swing = Mathf.Sin(stepped * 5.2f) * 42f * walking;
            drawPose = Mathf.MoveTowards(drawPose, world.Drawn > 0f ? 1f : 0f, (still ? 100f : dt) * 8f);
            float drawn = Mathf.Clamp01(world.Drawn / World.FullDraw);
            doll.Parts[0].localPosition = Vector3.up * Mathf.Abs(Mathf.Cos(stepped * 5.2f)) * 0.035f * walking;
            doll.Parts[1].localPosition = new Vector3(0f, 0.86f, 0f) + doll.Parts[0].localPosition + Vector3.up * Mathf.Sin(clock * 2.2f) * 0.008f;
            doll.Parts[1].localRotation = Quaternion.Euler(Mathf.Sin(clock * 0.9f) * 2f, 0f, Mathf.Sin(clock * 0.7f) * 3f);
            doll.Parts[2].localRotation = Quaternion.Euler(world.Grounded ? swing : -35f, 0f, 0f);
            doll.Parts[3].localRotation = Quaternion.Euler(world.Grounded ? -swing : 20f, 0f, 0f);
            var rest = Quaternion.Euler(-swing * 0.8f, 0f, -16f);
            var aim = Quaternion.Euler(-85f - (autopilot ? 0f : pitch), 0f, 12f);
            var cock = Quaternion.Euler(115f + 40f * drawn, 0f, 24f);
            doll.Parts[4].localRotation = Quaternion.Slerp(rest, aim, drawPose);
            doll.Parts[5].localRotation = Quaternion.Slerp(Quaternion.Euler(swing * 0.8f, 0f, 16f), cock, drawPose);
            held.gameObject.SetActive(drawPose > 0.5f);
            held.SetPositionAndRotation(doll.Parts[5].TransformPoint(new Vector3(0f, -0.4f, 0f)), Quaternion.LookRotation(autopilot && tailor.Plan.HasValue ? tailor.Plan.Value.Dir : AimDir, dollUp));
            Flash(doll, world.Safe > 0f && !still ? 0.45f * Mathf.Max(0f, Mathf.Sin(clock * 24f)) : 0f);
            bool close = show == null && (cam.transform.position - (feet + dollUp * 0.8f)).sqrMagnitude < 1.1f;
            foreach (var r in doll.Looks) r.shadowCastingMode = close ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
        }

        // ───────────────────────────── Threads ─────────────────────────────

        void Circle(Vector3 middle, Vector3 normal, float radius, float width, Color colour, int parts = 28)
        {
            var x = Vector3.Cross(normal, Mathf.Abs(normal.y) < 0.9f ? Vector3.up : Vector3.right).normalized; var y = Vector3.Cross(normal, x);
            loop.Clear(); for (int i = 0; i <= parts; i++) { float a = i * 2f * Mathf.PI / parts; loop.Add(middle + (x * Mathf.Cos(a) + y * Mathf.Sin(a)) * radius); }
            ribbon.Add(loop, width, colour, colour);
        }

        /// <summary> A predicted orbit: stitches, gold from half way round, and a ring where it lands </summary>
        void DrawOrbit(Vector3 from, Vector3 velocity, float seconds, float width, float alpha, Color first, float dash)
        {
            int steps = Orbit.Predict(planet, from, velocity, seconds, path);
            float swept = 0f; int half = path.Count - 1;
            for (int i = 1; i < path.Count; i++) { swept += Vector3.Angle(path[i - 1], path[i]) * Mathf.Deg2Rad; if (swept > Mathf.PI) { half = i; break; } }
            first.a = alpha; var gold = GoldThread; gold.a = alpha;
            ribbon.Add(path.GetRange(0, half + 1), width, first, first, dash);
            if (half < path.Count - 1) ribbon.Add(path.GetRange(half, path.Count - half), width, gold, gold, dash);
            if (steps < (int)(seconds / Orbit.Dt)) { var end = path[path.Count - 1]; Circle(end + end.normalized * 0.08f, planet.Normal(end), 0.45f, width * 1.3f, swept > Mathf.PI ? gold : first, 20); }
        }

        void Draw(float dt)
        {
            ribbon.Clear(cam);
            foreach (var pair in trails)
            {
                var n = pair.Key; if (pair.Value.Count < 2) continue;
                var colour = n.Gold ? GoldThread : new Color(1f, 0.35f, 0.4f); var tail = colour; tail.a = 0f;
                ribbon.Add(pair.Value, n.Gold ? 0.11f : 0.07f, tail, colour);
                if (n.Stuck == 0f) ribbon.Dot(n.At, n.Gold ? 0.2f : 0.08f, new Color(colour.r, colour.g, colour.b, n.Gold ? 0.45f : 0.6f));
                else { float beat = 0.5f + 0.5f * Mathf.Sin(clock * 5f); ribbon.Dot(n.At + n.At.normalized * (0.75f + beat * 0.12f), 0.07f, new Color(0.3f, 0.95f, 1f, 0.9f)); }
            }
            if (show == "long")
                foreach (var n in world.Flying) if (n.Stuck == 0f) DrawOrbit(n.At, n.Velocity, 12f, 0.13f, 0.75f, Thread, 0.6f);
            foreach (var t in world.Tears) Hoop(t);
            if (!autopilot && world.Drawn > 0f && !world.Over) DrawOrbit(world.Eye, AimDir * World.SpeedAt(world.Drawn), 14f, 0.11f, 0.95f, Thread, 0.45f);
            if (autopilot && tailor.Plan.HasValue) DrawOrbit(world.Eye, tailor.Plan.Value.Dir * tailor.Plan.Value.Speed, tailor.Plan.Value.Time, 0.06f, 0.8f, Thread, 0.45f);
            if (!autopilot && marked != null)
            {
                var m = Mark3; float beat = 1f + 0.08f * Mathf.Sin(clock * 6f);
                Circle(m, (cam.transform.position - m).normalized, 0.7f * beat, 0.05f, Cyan);
                if (shortShot.HasValue) Answer(shortShot.Value, Cyan);
                if (longShot.HasValue) Answer(longShot.Value, GoldThread);
            }
            if (world.Carrying != null) { var h = world.Carrying.Home; var c = Models.Buttons[world.Buttons.IndexOf(world.Carrying)]; c.a = 0.55f; ribbon.Line(h, h + h.normalized * 6f, 0.16f, c); }
            for (int i = specks.Count - 1; i >= 0; i--)
            {
                var s = specks[i]; s.Life += dt; s.Velocity -= s.At.normalized * 4f * dt; s.Velocity *= 1f - 2f * dt; s.At += s.Velocity * dt;
                if (s.Life > s.Long) { specks.RemoveAt(i); continue; }
                specks[i] = s; var c = s.Colour; c.a = 1f - s.Life / s.Long;
                ribbon.Dot(s.At, s.Size, c);
            }
            ribbon.Render();
        }

        void Answer(Shot s, Color colour)
        {
            DrawOrbit(world.Eye, s.Dir * s.Speed, s.Time, 0.025f, 0.5f, colour, 0f);
            // where to point
            var at = world.Eye + s.Dir * 6f;
            Circle(at, (cam.transform.position - at).normalized, 0.13f, 0.035f, colour, 16);
        }

        /// <summary> The hoop over a tear, with the sides already used filled in, and the threads across it </summary>
        void Hoop(Tear t)
        {
            var n = t.At.normalized; var middle = t.At + n * 0.8f;
            Circle(middle, n, 1.1f, 0.035f, new Color(1f, 0.95f, 0.85f, 0.65f), 36);
            foreach (var s in t.Stitches)
            {
                // a needle going the way of s came from the other side
                Vector3 last = default;
                for (int i = 0; i <= 10; i++)
                {
                    var rim = middle + Quaternion.AngleAxis(-60f + i * 12f, n) * -s * 1.08f;
                    if (i > 0) ribbon.Triangle(middle, last, rim, new Color(1f, 0.45f, 0.4f, 0.3f));
                    last = rim;
                }
                var side = Vector3.Cross(n, s);
                loop.Clear(); for (int i = 0; i <= 10; i++) loop.Add(planet.On(t.At + s * (-0.85f + i * 0.17f), 0.13f));
                ribbon.Add(loop, 0.09f, GoldThread, GoldThread);
                foreach (float e in new[] { -0.85f, 0.85f }) ribbon.Line(planet.On(t.At + s * e - side * 0.13f, 0.13f), planet.On(t.At + s * e + side * 0.13f, 0.13f), 0.07f, Thread);
            }
        }

        // ───────────────────────────── The lab ─────────────────────────────

        void Lab()
        {
            if (labDone >= 100) return;
            var watch = Stopwatch.StartNew();
            while (watch.Elapsed.TotalMilliseconds < 6 && labDone < 100)
            {
                if (!lab.Busy)
                {
                    if (labAsk == 0) { labFrom = planet.On(Planet.Somewhere(labRandom), 1.3f); labTo = planet.On(Planet.Somewhere(labRandom), 0.7f); }
                    var to = labTo; lab.Ask(labFrom, _ => to, new float[] { 7, 8, 9, 10, 11, 12, 13 }, null, labAsk == 0 ? Way.Short : Way.Long);
                }
                if (lab.Run(3000)) { if (lab.Best.HasValue) labGot[labAsk]++; labFlights += lab.Flights; labAsk ^= 1; if (labAsk == 0) labDone++; }
            }
            labMs += watch.Elapsed.TotalMilliseconds;
        }

        // ───────────────────────────── What is written ─────────────────────────────

        void OnGUI()
        {
            float k = OverlayScale.Current; GUI.skin = LabSkin.Get(k);
            float left = PanelGUI.LeftInset, right = Screen.width - PanelGUI.ScreenWidth, wide = right - left, cx = (left + right) * 0.5f;
            void Line(string s, float y, float size, Color c, FontStyle style = FontStyle.Bold)
            {
                var look = LabSkin.Label(size, k, style, c, TextAnchor.MiddleCenter);
                float w = Mathf.Min(wide - 24f * k, look.CalcSize(new GUIContent(s)).x + 36f * k), h = look.CalcHeight(new GUIContent(s), w - 20f * k) + 10f * k;
                Pill(new Rect(cx - w * 0.5f, y, w, h), Night, k);
                GUI.Label(new Rect(cx - w * 0.5f + 10f * k, y + 5f * k, w - 20f * k, h - 10f * k), s, look);
            }
            if (show == null)
            {
                Top(cx, k);
                string mind = autopilot ? "Autopilot: " + tailor.Mind : newsFor > 0f ? news : world.Tears.Count == 0 && world.Creatures.Count == 0 ? "A moment of peace" : world.Carrying != null ? "Take the button home: the ribbon marks the place" : "";
                if (autopilot && newsFor > 0f) mind = news;
                if (mind.Length > 0 && !world.Over) Line(mind, 80f * k, 16f, Color.white);
                if (world.Wave <= 1 && !world.Over && !autopilot && started)
                {
                    string hint = world.Throws == 0 ? "Hold left to draw, let go to throw. The stitched line is where the needle will go." : world.Stitches < 2 ? "A tear closes when needles cross it from three different sides. Walk round it, or throw the long way." : "Your needle comes back: hold the right button to catch it, or it pricks you.";
                    Line(hint, 118f * k, 15f, new Color(1f, 0.93f, 0.7f), FontStyle.Normal);
                }
                Kit(left, k);
                if (map) Map(right, k);
                if (!autopilot && !world.Over) Sight(cx, k);
                Edges(left, right, k);
                if (!Playing && !still && !world.Over) Card(cx, Screen.height * 0.34f, k, "Long Way Round", started ? "Paused. Click the planet to go on, P for the autopilot." : "Click the planet to take the mouse and play, or press P to watch.", -1);
            }
            if (world.Over) Card(cx, Screen.height * 0.3f, k, world.Won ? "The planet holds" : "The planet came apart", $"Score {world.Score}   |   wave {world.Wave} of 6   |   {world.Stitches} stitches, {world.LongStitches} gold\n{(world.Won ? "Stars: finished, no button lost to a tear, twelve gold stitches.\n" : "")}Enter to start again, N for another order.", world.Stars);
            Panel();
        }

        static void Pill(Rect r, Color c, float k) => LabSkin.DrawRounded(r, 9f * k, c);

        void Top(float cx, float k)
        {
            float w = 470f * k;
            Pill(new Rect(cx - w * 0.5f, 10f * k, w, 64f * k), Night, k);
            GUI.Label(new Rect(cx - w * 0.5f, 14f * k, w, 26f * k), $"Wave {Mathf.Max(1, world.Wave)} of 6      Score {world.Score}      {world.Level.Name}", LabSkin.Label(18f, k, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter));
            for (int i = 0; i < 6; i++)
            {
                var b = world.Buttons[i]; var c = Models.Buttons[i]; var at = new Vector2(cx + (i - 2.5f) * 68f * k, 56f * k);
                if (b.Place == Place.Gone) c = Color.Lerp(c, new Color(0.15f, 0.05f, 0.25f), 0.7f);
                float s = 11f * k;
                LabSkin.DrawRounded(new Rect(at.x - 25f * k, at.y - s, 2f * s, 2f * s), s, c);
                for (int h = 0; h < 4; h++) LabSkin.DrawRounded(new Rect(at.x - 25f * k + s + (h % 2 == 0 ? -5f : 1.5f) * k, at.y - (h < 2 ? 5f : -1.5f) * k, 3.5f * k, 3.5f * k), 1.75f * k, new Color(0f, 0f, 0f, 0.6f));
                GUI.Label(new Rect(at.x - 1f * k, at.y - 9f * k, 40f * k, 18f * k), b.Place == Place.Home ? "home" : b.Place == Place.Gone ? "gone" : b.Place == Place.Mine ? "you" : "loose", LabSkin.Label(11f, k, FontStyle.Bold, b.Place == Place.Home ? LabSkin.Text : new Color(1f, 0.75f, 0.4f), TextAnchor.MiddleLeft));
            }
        }

        /// <summary> Health as spools and the needles in hand </summary>
        void Kit(float left, float k)
        {
            float x = left + 16f * k, y = Screen.height - 160f * k;
            Pill(new Rect(x, y, 196f * k, 92f * k), Night, k);
            for (int i = 0; i < world.Level.Health; i++)
            {
                float sx = x + 14f * k + i * 34f * k, sy = y + 10f * k; bool on = i < world.Health;
                var wood = on ? new Color(0.75f, 0.52f, 0.3f) : Dim; var thread = on ? Models.Coat : new Color(1f, 1f, 1f, 0.07f);
                Pill(new Rect(sx, sy, 24f * k, 7f * k), wood, k * 0.4f); Pill(new Rect(sx + 4f * k, sy + 7f * k, 16f * k, 22f * k), thread, k * 0.3f); Pill(new Rect(sx, sy + 29f * k, 24f * k, 7f * k), wood, k * 0.4f);
            }
            for (int i = 0; i < World.MostNeedles; i++)
            {
                float nx = x + 20f * k + i * 28f * k, ny = y + 52f * k; var c = i < world.Needles ? Models.Steel : Dim;
                LabSkin.DrawRounded(new Rect(nx, ny, 5f * k, 30f * k), 2.5f * k, c); LabSkin.DrawRounded(new Rect(nx - 2f * k, ny - 1f * k, 9f * k, 11f * k), 4.5f * k, c); LabSkin.DrawRounded(new Rect(nx + 1f * k, ny + 2f * k, 3f * k, 5f * k), 1.5f * k, Night);
            }
        }

        /// <summary> The whole planet seen from where you stand: you in the middle, the far side at the rim </summary>
        void Map(float right, float k)
        {
            float r = 92f * k; var c = new Vector2(right - r - 14f * k, Screen.height - r - 14f * k);
            void Spot(Vector2 p, float size, Color colour) => LabSkin.DrawRounded(new Rect(p.x - size * k, p.y - size * k, size * 2f * k, size * 2f * k), size * k, colour);
            var feet = world.Feet.normalized; var ahead = World.Flat(heading, feet); var side = Vector3.Cross(feet, ahead);
            Vector2 At(Vector3 p)
            {
                var d = p.normalized; float a = Planet.Angle(feet, d) / Mathf.PI; var t = Planet.Towards(feet, d);
                return c + new Vector2(Vector3.Dot(t, side), -Vector3.Dot(t, ahead)) * (a * (r - 8f * k));
            }
            LabSkin.DrawRounded(new Rect(c.x - r, c.y - r, 2f * r, 2f * r), r - 2f, new Color(0.11f, 0.09f, 0.18f, 0.82f));
            LabSkin.DrawRounded(new Rect(c.x - r * 0.5f, c.y - r * 0.5f, r, r), r * 0.5f - 2f, new Color(1f, 0.9f, 0.8f, 0.07f));
            for (int i = 0; i < 6; i++) { var b = world.Buttons[i]; if (b.Place != Place.Gone) { var col = Models.Buttons[i]; Spot(At(b.At), b.Place == Place.Home ? 4.5f : 6f + Mathf.Sin(clock * 6f), col); } }
            foreach (var t in world.Tears) { var p = At(t.At); Spot(p, 9f, new Color(0.95f, 0.45f, 1f)); Spot(p, 6f, new Color(0.14f, 0.03f, 0.24f)); for (int i = 0; i < t.Stitches.Count; i++) Spot(p + new Vector2((i - (t.Stitches.Count - 1) * 0.5f) * 4f * k, 0f), 1.7f, GoldThread); }
            foreach (var cr in world.Creatures) Spot(At(cr.At), cr.Kind == Kind.Grub ? 3.5f : 4.5f, cr.Kind == Kind.Grub ? new Color(0.65f, 0.9f, 0.25f) : cr.Kind == Kind.Weevil ? new Color(0.78f, 0.45f, 0.9f) : new Color(0.3f, 0.55f, 1f));
            foreach (var l in world.Lints) Spot(At(l.At), 3f, new Color(1f, 0.3f, 0.3f));
            bool aiming = !autopilot && world.Drawn > 0f, planned = autopilot && tailor.Plan.HasValue;
            if (aiming || planned)
            {
                Orbit.Predict(planet, world.Eye, planned ? tailor.Plan.Value.Dir * tailor.Plan.Value.Speed : AimDir * World.SpeedAt(world.Drawn), 14f, path, 6);
                for (int i = 2; i < path.Count; i += 2) Spot(At(path[i]), 1.4f, Color.white);
            }
            foreach (var n in world.Flying) Spot(At(n.At), 3f, n.Gold ? GoldThread : Color.white);
            Spot(c, 5f, Models.Coat); Spot(c + new Vector2(0f, -7f * k), 2.5f, Color.white);
        }

        /// <summary> The crosshair, the draw, and what speed each answer wants </summary>
        void Sight(float cx, float k)
        {
            var p = cam.WorldToScreenPoint(world.Eye + AimDir * 6f);
            if (p.z > 0f)
            {
                var at = new Vector2(p.x, Screen.height - p.y);
                LabSkin.DrawRounded(new Rect(at.x - 4f * k, at.y - 4f * k, 8f * k, 8f * k), 4f * k, new Color(0.1f, 0.05f, 0.12f, 0.7f));
                LabSkin.DrawRounded(new Rect(at.x - 2.5f * k, at.y - 2.5f * k, 5f * k, 5f * k), 2.5f * k, Color.white);
            }
            if (world.Drawn <= 0f && marked == null) return;
            float w = 240f * k; var bar = new Rect(cx - w * 0.5f, Screen.height - 64f * k, w, 14f * k);
            Pill(new Rect(bar.x - 8f * k, bar.y - 26f * k, w + 16f * k, 50f * k), Night, k);
            GUI.Label(new Rect(bar.x, bar.y - 23f * k, w, 20f * k), marked == null ? "draw" : $"short {(shortShot.HasValue ? "in blue" : "none")}, long {(longShot.HasValue ? "in gold" : "none")}{(help ? ", help on" : "")}", LabSkin.Label(13f, k, FontStyle.Bold, LabSkin.Text, TextAnchor.MiddleCenter));
            LabSkin.DrawRounded(bar, 6f * k, Dim);
            if (world.Drawn > 0f) LabSkin.DrawRounded(new Rect(bar.x, bar.y, Mathf.Max(12f * k, w * Mathf.Clamp01(world.Drawn / World.FullDraw)), bar.height), 6f * k, Models.Coat);
            foreach (var (s, col) in new[] { (shortShot, Cyan), (longShot, GoldThread) })
                if (marked != null && s.HasValue) LabSkin.DrawRounded(new Rect(bar.x + w * Mathf.Clamp01((s.Value.Speed - 7f) / 6f) - 2.5f * k, bar.y - 2f * k, 5f * k, bar.height + 4f * k), 2.5f * k, col);
        }

        /// <summary> An arrow at the edge for what will arrive within a second and a half </summary>
        void Edges(float left, float right, float k)
        {
            if (Event.current.type != EventType.Repaint) return;
            var body = world.Body;
            void Warn(Vector3 p, Vector3 v, Vector3 a, Color colour)
            {
                bool coming = false; var q = p; var w = v; var g = a;
                for (int i = 0; i < 15 && !coming; i++) { Orbit.Step(planet, ref q, ref w, ref g, 0.1f); coming = (q - body).sqrMagnitude < 4f; }
                if (!coming) return;
                var s = cam.WorldToViewportPoint(p);
                if (s.z > 0f && s.x > 0.15f && s.x < 0.85f && s.y > 0.1f && s.y < 0.9f) return;
                var local = cam.transform.InverseTransformPoint(p); var d = new Vector2(local.x, -local.y); if (d.sqrMagnitude < 0.01f) d = Vector2.up;
                d.Normalize(); var mid = new Vector2((left + right) * 0.5f, Screen.height * 0.5f);
                var at = mid + Vector2.Scale(d, new Vector2((right - left) * 0.42f, Screen.height * 0.36f));
                for (int i = 0; i < 4; i++) { float size = (15f - i * 3.2f) * k; var o = at + d * (i * 11f * k); LabSkin.DrawRounded(new Rect(o.x - size * 0.5f, o.y - size * 0.5f, size, size), size * 0.5f, colour); }
            }
            foreach (var n in world.Flying) if (n.Stuck == 0f && n.Time > 0.8f) Warn(n.At, n.Velocity, n.Pull, Cyan);
            foreach (var l in world.Lints) Warn(l.At, l.Velocity, l.Pull, new Color(1f, 0.35f, 0.3f));
        }

        void Card(float cx, float y, float k, string title, string body, int stars)
        {
            float w = Mathf.Min(560f * k, Screen.width - PanelGUI.ScreenWidth - PanelGUI.LeftInset - 16f * k), h = (stars < 0 ? 116f : 188f) * k;
            Pill(new Rect(cx - w * 0.5f, y, w, h), new Color(0.1f, 0.07f, 0.16f, 0.9f), k);
            GUI.Label(new Rect(cx - w * 0.5f, y + 10f * k, w, 38f * k), title, LabSkin.Label(28f, k, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter));
            float ty = y + 52f * k;
            if (stars >= 0) { for (int i = 0; i < 3; i++) LabSkin.DrawRounded(new Rect(cx + ((i - 1) * 40f - 13f) * k, y + 54f * k, 26f * k, 26f * k), 13f * k, i < stars ? GoldThread : Dim); ty = y + 90f * k; }
            GUI.Label(new Rect(cx - w * 0.5f + 16f * k, ty, w - 32f * k, h - (ty - y) - 6f * k), body, LabSkin.Label(15f, k, FontStyle.Normal, LabSkin.Text, TextAnchor.UpperCenter));
        }

        void Panel()
        {
            var inv = CultureInfo.InvariantCulture;
            PanelGUI.Begin(); PanelGUI.Title("Long Way Round", "The tailor of a planet of quilt");
            int l = PanelGUI.Toolbar(level, new[] { "Calm", "Windy", "Storm" }); if (l != level) Restart(l);
            help = PanelGUI.Toggle("Aim help on a marked target (G)", help);
            map = PanelGUI.Toggle("Round map", map);
            if (PanelGUI.Button(autopilot ? "Take it back (P)" : "Watch the autopilot (P)")) { autopilot = !autopilot; started = true; still = false; if (autopilot) { tailor = new Tailor(world); Mouse(false); } }
            GUILayout.BeginHorizontal(); if (PanelGUI.Button("Again (Enter)")) New(); if (PanelGUI.Button("Another order (N)")) { seed++; New(); } GUILayout.EndHorizontal();
            PanelGUI.Header("This game");
            PanelGUI.Value("Needles thrown", world.Throws.ToString());
            PanelGUI.Value("Creatures hit", world.Hits.ToString());
            PanelGUI.Value("Stitches, of them gold", $"{world.Stitches}, {world.LongStitches}", GoldThread);
            PanelGUI.Value("Caught, pricked", $"{world.Caught}, {world.Pricked}");
            PanelGUI.Header("The long way");
            PanelGUI.Muted("A hundred random pairs of places: can a needle get there, the short way and the long way?");
            if (labDone >= 100 && PanelGUI.Button("100 shots from anywhere")) { labRandom = new System.Random(5); labDone = 0; labAsk = 0; labGot[0] = labGot[1] = 0; labFlights = 0; labMs = 0; labRan = true; }
            if (labRan)
            {
                int n = Mathf.Max(1, labDone);
                PanelGUI.Value("Pairs tried", $"{labDone} of 100");
                PanelGUI.Value("Short way found", (labGot[0] * 100 / n) + " %", Cyan);
                PanelGUI.Value("Long way found", (labGot[1] * 100 / n) + " %", GoldThread);
                PanelGUI.Value("Trial flights a pair", (labFlights / n).ToString(inv));
                PanelGUI.Value("Time a pair", (labMs / n).ToString("0.0", inv) + " ms");
            }
            PanelGUI.Header("Keys");
            PanelGUI.Muted("WASD walk, mouse aim, Space jump\nHold left: draw, let go: throw\nHold right: catch\nE pins, F mark, G aim help, V ride the needle\nTab free the mouse");
            PanelGUI.End();
        }
    }
}
