// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using Prototypes.Shared;

namespace Prototypes.RainySunday
{
    /// <summary> It rains, the parents are back at six, and three children want you at once </summary>
    [DemoScene("RS_RainySunday")]
    public partial class RainySundayDemo : MonoBehaviour
    {
        Evening e; Sitter sitter; int seed = 1;
        bool bot, mouse, sound = true, showAir, still, noPanel;
        Camera cam; Synth sounds; Material home, clear, pane, street; LightMaps maps; Transform root;
        readonly List<UnityEngine.Object> made = new List<UnityEngine.Object>();
        readonly Puppet[] kids = new Puppet[3]; readonly float[] talk = new float[3], yaws = new float[3]; readonly string[] said = new string[3];
        readonly Transform[] doors = new Transform[Flat.Front + 1], sashes = new Transform[12], flames = new Transform[6], glasses = new Transform[5], water = new Transform[5];
        readonly List<(Transform t, int window)> curtains = new List<(Transform, int)>();
        readonly Dictionary<string, Transform> pieces = new Dictionary<string, Transform>();
        Transform penguin, hand, horse, flood, stream;
        ShapeBatch arrows; Texture2D mist; readonly float[] wet = new float[WindowJob.Side * WindowJob.Side]; readonly byte[] wetBytes = new byte[WindowJob.Side * WindowJob.Side];
        TowerJob tower; GlassesJob glassJob; WindowJob drawing;
        // What the player does, gathered between steps
        Hands next; float yaw = 270f, pitch = 6f, clock, time, inJob, bob, fps = 60f; Vector2 virtualHand = new Vector2(0.5f, 0.5f), before; readonly Vector2[] kidsBefore = new Vector2[3];
        float flash, nextFlash = 9f, thunder = -1f, lampLevel = 1f, stepped;
        List<Note> letter; float letterAge, overAge;
        readonly Vector4[] flameLight = new Vector4[6];

        static float Number(string[] args, string flag, float other)
        {
            int at = Array.IndexOf(args, flag);
            return at >= 0 && at + 1 < args.Length && float.TryParse(args[at + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out float n) ? n : other;
        }

        void Awake()
        {
            cam = Camera.main; cam.orthographic = false; cam.fieldOfView = 66f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 60f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.05f, 0.06f, 0.09f);
            if (cam.GetComponent<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();
            sounds = Sounds.Create(gameObject);
            // -rsSeed N, -rsBot, -rsTime T (the autopilot has played until then), -rsJob 0..4, -rsRun S (of the autopilot after that),
            // -rsX -rsZ -rsYaw -rsPitch, -rsStill, -rsEnd, -rsAir, -rsOpen, -rsFace N with -rsMood 0..3, -rsClean (no panel)
            var args = Environment.GetCommandLineArgs(); bool Has(string f) => Array.IndexOf(args, f) >= 0;
            seed = (int)Number(args, "-rsSeed", 1); bot = Has("-rsBot"); showAir = Has("-rsAir"); noPanel = Has("-rsClean");
            Build(); Enter(seed);

            float until = Number(args, "-rsTime", -1f); if (Has("-rsEnd")) until = Rules.Evening;
            while (!e.Over && e.Time < until) Step(sitter.Think(Rules.Dt), false);
            int job = (int)Number(args, "-rsJob", -1f);
            if (job >= 0)
            {
                e.Force((Task)job, (int)Number(args, "-rsKid", job == 0 ? 1 : job == 1 ? 2 : 0)); sitter = new Sitter(e, seed);
                float run = Number(args, "-rsRun", 0f); for (float t = 0f; t < run && !e.Over; t += Rules.Dt) Step(sitter.Think(Rules.Dt), false);
                inJob = e.Job != null && e.Job.Seated ? 1f : 0f;
            }
            if (Has("-rsOpen")) { e.Flat.Set(Flat.WinLiving, true); e.Flat.Set(Flat.WinKids, true); e.Flat.Set(Flat.DoorLiving, true); e.Flat.Set(Flat.DoorKids, true); for (int i = 0; i < 40; i++) e.Air.Solve(60); }
            yaw = e.Yaw;
            if (Has("-rsX") || Has("-rsZ")) e.At = new Vector2(Number(args, "-rsX", e.At.x), Number(args, "-rsZ", e.At.y));
            if (Has("-rsYaw")) yaw = e.Yaw = Number(args, "-rsYaw", yaw);
            pitch = Number(args, "-rsPitch", pitch); before = e.At; for (int i = 0; i < 3; i++) { kidsBefore[i] = e.Children[i].At; yaws[i] = e.Children[i].Yaw; }
            still = Has("-rsStill");
            face = (int)Number(args, "-rsFace", -1f); if (face >= 0) { still = true; faceMood = (int)Number(args, "-rsMood", 1f); noPanel = true; }
            if (e.Over) { Finish(); if (Has("-rsEnd")) letterAge = 60f; }
            if (still) { for (int i = 0; i < 40; i++) View(0.1f); }
        }

        int face = -1, faceMood;

        void Build()
        {
            var shader = Resources.Load<Shader>("RainySunday-Home"); var glass = Resources.Load<Shader>("RainySunday-Glass");
            Material M(Shader s) { var m = new Material(s) { hideFlags = HideFlags.HideAndDontSave }; made.Add(m); return m; }
            home = M(shader); clear = M(shader); clear.SetFloat("_Clear", 1f); clear.SetFloat("_Src", (float)BlendMode.SrcAlpha); clear.SetFloat("_Dst", (float)BlendMode.OneMinusSrcAlpha); clear.SetFloat("_Write", 0f); clear.renderQueue = 3000;
            pane = M(glass); street = M(glass); street.SetFloat("_Pane", 0f);
            mist = new Texture2D(WindowJob.Side, WindowJob.Side, TextureFormat.R8, false, true) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave }; made.Add(mist);
            pane.SetTexture("_Mist", mist); pane.SetVector("_Area", new Vector4(3.3f, 1.65f, 1.3f, 1f));
            Color[] walls = { Models.Rgb(0xD9A766), Models.Rgb(0xA9C7B4), Models.Rgb(0xE6D6B8), Models.Rgb(0x8FB4CC), Models.Rgb(0xA98299), Models.Rgb(0xF1EFE8) };
            var lin = new Vector4[6]; for (int i = 0; i < 6; i++) lin[i] = walls[i].linear; Shader.SetGlobalVectorArray("_RsWall", lin);
            arrows = new ShapeBatch { Front = true };

            root = new GameObject("Rainy Sunday").transform;
            var flat = new Flat();
            Put("Shell", Models.Shell(flat), root); Put("Furniture", Models.Furniture(), root);
            for (int i = 0; i <= Flat.Front; i++)
            {
                if (i == Flat.Arch) continue;
                var o = flat.Openings[i];
                doors[i] = Put("Door", Models.Door(Models.Rgb(i == Flat.Front ? 0x8A4B38 : i == Flat.DoorKids ? 0x7FA9C4 : 0xE9DFC8)), root);
                doors[i].localPosition = o.AlongX ? new Vector3(o.Mid.x - 0.43f, 0f, o.Mid.y) : new Vector3(o.Mid.x, 0f, o.Mid.y - 0.43f);
            }
            var quad = new Shapes().Face(new Vector3(0f, 0f, 0f), new Vector3(1f, 0f, 0f), new Vector3(1f, 1f, 0f), new Vector3(0f, 1f, 0f), Vector3.back, Color.white).Mesh("Quad"); made.Add(quad);
            Transform Pane(float x, float y, float z, float w, float h, Material m, Transform under)
            {
                var go = new GameObject("Pane", typeof(MeshFilter), typeof(MeshRenderer)); go.transform.SetParent(under, false); go.transform.localPosition = new Vector3(x, y, z); go.transform.localScale = new Vector3(w, h, 1f);
                go.GetComponent<MeshFilter>().sharedMesh = quad; go.GetComponent<MeshRenderer>().sharedMaterial = m; return go.transform;
            }
            for (int i = Flat.WinLiving; i <= Flat.WinBath; i++)
            {
                var o = flat.Openings[i]; float a = o.Mid.x - o.Width / 2f, b = o.Mid.x + o.Width / 2f, z = o.Mid.y, high = o.High - o.Low, into = o.Normal.y;
                Pane(a, o.Low, z - into * 0.055f, o.Width, high, street, root);
                float from = a, wide = o.Width;
                if (i == Flat.WinLiving) { Pane(a, o.Low, z, 2.65f - a, high, pane, root); Pane(2.65f, o.Low, z, 1.3f, high, pane, root); from = 3.975f; wide = b - from; }
                sashes[i] = Put("Sash", Models.Sash(wide, high), root); sashes[i].localPosition = new Vector3(from, o.Low, z + into * 0.02f);
                Pane(0f, 0f, 0f, wide, high, pane, sashes[i]);
                var cloth = Models.Curtain(Models.Rgb(i == Flat.WinLiving ? 0xB5533F : i == Flat.WinKitchen ? 0xE8C25A : i == Flat.WinKids ? 0xE8756A : i == Flat.WinParents ? 0x74557A : 0x57A39B)); made.Add(cloth);
                for (int s = 0; s < 2; s++)
                {
                    // The long curtain by the big window hangs away from the wall: there is room behind it
                    bool hide = i == Flat.WinLiving && s == 1;
                    var t = Put("Curtain", cloth, root); float top = o.High + 0.16f, foot = hide ? 0.04f : i == Flat.WinLiving ? 0.55f : i == Flat.WinBath ? 1.25f : 0.62f;
                    t.localPosition = new Vector3(s == 0 ? a - 0.3f : hide ? b + 0.08f : b - 0.08f, top, z + into * (hide ? 0.56f : 0.14f));
                    t.localScale = new Vector3(i == Flat.WinBath ? 0.7f : hide ? 1.15f : 0.9f, -(top - foot), 1f); t.localRotation = Quaternion.identity;
                    curtains.Add((t, i));
                }
            }
            var candle = Models.Candle(); var fire = Models.Flame(); made.Add(candle); made.Add(fire);
            for (int i = 0; i < 6; i++)
            {
                var p = Flame.Places[i]; var c = Put("Candle", candle, root); c.localPosition = p;
                flames[i] = Put("Flame", fire, root); flames[i].localPosition = p + new Vector3(0f, 0.04f, 0f); flames[i].gameObject.SetActive(false);
            }
            var tumbler = Models.Glass(); var column = Models.Water(); made.Add(tumbler); made.Add(column);
            for (int i = 0; i < 5; i++) { glasses[i] = Put("Glass", tumbler, root); water[i] = Put("Water", column, root); }
            foreach (var p in Piece.All()) pieces[p.Name] = Put(p.Name, Models.Piece(p), root);
            penguin = Put("Penguin", Models.Penguin(), root);
            hand = Put("Hand", Models.Hand(), root);
            horse = Put("Horse", Models.Horse(), root); horse.localPosition = new Vector3(1.6f, 1.05f, 5.525f);
            var sheet = new Shapes().Of(Stuff.Glass).Face(new Vector3(8.26f, 0f, 5.66f), new Vector3(8.26f, 0f, 8.94f), new Vector3(10.94f, 0f, 8.94f), new Vector3(10.94f, 0f, 5.66f), Vector3.up, Models.Rgb(0x6FBBE0)).Mesh("Flood");
            flood = Put("Flood", sheet, root);
            var jet = new Shapes().Of(Stuff.Glass).Stick(new Vector3(10.68f, 0.68f, 7.1f), new Vector3(10.64f, 0.16f, 7.1f), 0.014f, Models.Rgb(0x9FD6F0)).Mesh("Stream");
            stream = Put("Stream", jet, root);
            for (int i = 0; i < 3; i++) kids[i] = new Puppet(i, home, root, made);
        }

        Transform Put(string name, Mesh mesh, Transform under)
        {
            if (!made.Contains(mesh)) made.Add(mesh);
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)); go.transform.SetParent(under, false); go.GetComponent<MeshFilter>().sharedMesh = mesh; go.GetComponent<MeshRenderer>().sharedMaterials = new[] { home, clear };
            return go.transform;
        }

        void Enter(int s)
        {
            seed = s; e = new Evening(seed); sitter = new Sitter(e, seed); maps?.Dispose(); maps = new LightMaps(e.Flat); maps.Update(2000f);
            Shader.SetGlobalTexture("_RsLight", maps.Sky); Shader.SetGlobalTexture("_RsNear", maps.Near);
            tower = new TowerJob(); glassJob = new GlassesJob(new System.Random(seed)); drawing = null; letter = null; next = default; clock = inJob = 0f; overAge = 0f;
            yaw = e.Yaw; pitch = 6f; before = e.At; for (int i = 0; i < wet.Length; i++) wet[i] = 1f;
            for (int i = 0; i < 3; i++) { kidsBefore[i] = e.Children[i].At; yaws[i] = e.Children[i].Yaw; said[i] = ""; }
        }

        void OnDestroy()
        {
            if (cam != null) cam.ResetProjectionMatrix(); sounds?.Dispose(); maps?.Dispose(); arrows?.Dispose(); foreach (var o in made) if (o != null) Destroy(o); if (root != null) Destroy(root.gameObject);
            if (mouse) Mouse(false);
        }

        void Mouse(bool on)
        {
            mouse = on;
            Cursor.lockState = on ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !on;
        }

        // ───────────────────────────── Every frame ─────────────────────────────

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.1f); fps = Mathf.Lerp(fps, 1f / Mathf.Max(1e-4f, Time.unscaledDeltaTime), 0.02f);
            Keys();
            if (!still)
            {
                if (!e.Over)
                {
                    for (clock += dt; clock >= Rules.Dt && !e.Over; clock -= Rules.Dt)
                    {
                        Step(bot ? sitter.Think(Rules.Dt) : next, true);
                        next.UseDown = next.ActDown = next.Promise = next.Praise = next.Leave = false; next.Wheel = 0f;
                    }
                    if (e.Over) Finish();
                }
                else
                {
                    letterAge += dt; overAge += dt;
                    if (bot && letter != null && overAge > letter.Count * 0.8f + 9f) Enter(seed + 1);
                }
                Storm(dt);
            }
            View(dt);
        }

        void Keys()
        {
            if (LabInput.KeyDown(Key.P)) { bot = !bot; sitter = new Sitter(e, seed); if (bot) Mouse(false); else yaw = e.Yaw; }
            if (LabInput.KeyDown(Key.N)) Enter(seed + 1);
            if (LabInput.KeyDown(Key.R)) Enter(seed);
            if (LabInput.KeyDown(Key.V)) showAir = !showAir;
            if (LabInput.KeyDown(Key.Tab)) Mouse(false);
            if (mouse && Cursor.lockState != CursorLockMode.Locked) Mouse(false);
            bool took = false;
            if (!bot && !mouse && !e.Over && LabInput.LeftDown && !LabInput.MouseOverPanel) { Mouse(true); took = true; }
            if (bot || e.Over) return;
            bool seated = e.Job != null && e.Job.Seated;
            if (mouse && !took)
            {
                var d = LabInput.MouseDelta;
                if (seated) virtualHand = new Vector2(Mathf.Clamp01(virtualHand.x + d.x / 620f), Mathf.Clamp01(virtualHand.y + d.y / 620f));
                else if (!e.Counting) { yaw += d.x * 0.12f; pitch = Mathf.Clamp(pitch - d.y * 0.12f, -70f, 70f); }
                next.ActDown |= LabInput.LeftDown; next.Wheel += LabInput.Scroll;
            }
            next.At = virtualHand; next.Act = mouse && !took && LabInput.LeftHeld; next.Second = mouse && LabInput.RightHeld;
            float Axis(Key plus, Key minus) => (LabInput.KeyHeld(plus) ? 1f : 0f) - (LabInput.KeyHeld(minus) ? 1f : 0f);
            next.Move = new Vector2(Axis(Key.D, Key.A), Axis(Key.W, Key.S)); next.Yaw = yaw; next.Hurry = LabInput.Shift;
            next.Use = LabInput.KeyHeld(Key.E); next.UseDown |= LabInput.KeyDown(Key.E); next.Promise |= LabInput.KeyDown(Key.Q); next.Praise |= LabInput.KeyDown(Key.F); next.Leave |= LabInput.KeyDown(Key.X);
        }

        void Step(Hands h, bool heard)
        {
            before = e.At; for (int i = 0; i < 3; i++) kidsBefore[i] = e.Children[i].At;
            var job = e.Job;
            e.Step(h, Rules.Dt);
            if (e.Job != job)
            {
                virtualHand = new Vector2(0.5f, 0.5f);
                if (e.Job == null && job != null && job.Seated) { yaw = e.Yaw = 180f; pitch = 14f; }
                if (e.Job != null && e.Job.Seated) { before = e.At; if (heard) pitch = 14f; }
            }
            if (e.Job is TowerJob t) tower = t; if (e.Job is GlassesJob g) glassJob = g; if (e.Job is WindowJob w) drawing = w;
            if (e.Job is WindowJob wj) Array.Copy(wj.Mist, wet, wet.Length);
            else for (int i = 0; i < wet.Length; i++) wet[i] = Mathf.Min(1f, wet[i] + Rules.Dt / Rules.MistBack);
            if (e.Job != null && e.Job.Seated) virtualHand = bot ? h.At : virtualHand;
            if (bot) { next.At = h.At; yaw = e.Yaw; }
            if (!heard) return;
            foreach (var c in e.Cues) if (sound) sounds.Play(c.Name, c.Volume * 0.8f, c.Side, c.Pitch);
            if (e.Walked - stepped > 0.65f) { stepped = e.Walked; if (sound) sounds.Play("step", 0.25f, 0f, 0.9f + UnityEngine.Random.value * 0.2f); }
        }

        void Finish() { letter = Letter.Write(e); letterAge = 0f; overAge = 0f; if (mouse) Mouse(false); }

        void Storm(float dt)
        {
            if ((nextFlash -= dt) < 0f) { nextFlash = 14f + 16f * UnityEngine.Random.value; flash = 0.22f; thunder = 1f + 2f * UnityEngine.Random.value; }
            flash -= dt;
            if (thunder > 0f && (thunder -= dt) <= 0f && sound) sounds.Play("thunder", 0.8f);
        }

        // ───────────────────────────── What is seen ─────────────────────────────

        void View(float dt)
        {
            time += dt; float blend = still ? 1f : Mathf.Clamp01(clock / Rules.Dt);
            maps.Update();
            var flat = e.Flat;
            // The light
            float want = e.Power ? 1f : 0f;
            if (!still && !e.Power && lampLevel > 0.01f) lampLevel = Mathf.MoveTowards(lampLevel, 0f, dt * 1.7f); else lampLevel = still ? want : Mathf.MoveTowards(lampLevel, want, dt * 3f);
            float flicker = !e.Power && lampLevel > 0.01f ? (Mathf.Sin(time * 60f) > 0f ? 0.4f : 1f) : 1f;
            float day = flash > 0.1f || flash > 0f && flash < 0.05f ? 3.5f : 1f;
            Shader.SetGlobalVector("_RsSky", new Vector4(0.42f, 0.55f, 0.85f) * (day * Mathf.Lerp(0.27f, 0.85f, lampLevel)));
            Shader.SetGlobalVector("_RsLamp", new Vector4(0.95f, 0.71f, 0.46f, lampLevel * flicker));
            Shader.SetGlobalVector("_RsAmbient", Vector4.Lerp(new Vector4(0.02f, 0.027f, 0.05f), new Vector4(0.27f, 0.235f, 0.235f), lampLevel));
            Shader.SetGlobalFloat("_RsDay", day); Shader.SetGlobalFloat("_RsTime", time);
            for (int i = 0; i < 6; i++)
            {
                var f = e.Flames[i]; flames[i].gameObject.SetActive(f.Lit);
                float flick = 0.88f + 0.12f * Mathf.PerlinNoise(time * 7f, i * 3.1f);
                flameLight[i] = new Vector4(f.At.x, f.Y + 0.12f, f.At.y, f.Lit ? f.Health * flick : 0f);
                if (!f.Lit) continue;
                var lean = new Vector3(f.Lean.x, 0f, f.Lean.y); float bent = Mathf.Min(65f, lean.magnitude * 38f);
                flames[i].localRotation = bent > 0.5f ? Quaternion.AngleAxis(bent + 8f * (Mathf.PerlinNoise(time * 11f, i) - 0.5f), Vector3.Cross(Vector3.up, lean.normalized)) : Quaternion.identity;
                flames[i].localScale = new Vector3(1f, (0.4f + 0.6f * f.Health) * flick * 1.15f, 1f) * (0.7f + 0.3f * f.Health);
            }
            Shader.SetGlobalVectorArray("_RsFlame", flameLight);

            // Doors, windows and curtains
            for (int i = 0; i <= Flat.Front; i++)
            {
                if (doors[i] == null) continue;
                var o = flat.Openings[i];
                float to = o.AlongX ? (o.Open ? -88f * o.Normal.y : 0f) : -90f;
                doors[i].localRotation = still ? Quaternion.Euler(0f, to, 0f) : Quaternion.RotateTowards(doors[i].localRotation, Quaternion.Euler(0f, to, 0f), 260f * dt);
            }
            for (int i = Flat.WinLiving; i <= Flat.WinBath; i++)
            {
                var o = flat.Openings[i]; var q = Quaternion.Euler(0f, o.Open ? -72f * o.Normal.y : 0f, 0f);
                sashes[i].localRotation = still ? q : Quaternion.RotateTowards(sashes[i].localRotation, q, 200f * dt);
            }
            foreach (var (t, i) in curtains)
            {
                var o = flat.Openings[i];
                float blow = o.Open ? Mathf.Clamp(o.Flow / Mathf.Max(0.1f, o.Area) * 9f, -6f, 30f) + 4f * Mathf.Sin(time * 4.3f + t.localPosition.x * 3f) * Mathf.Min(1f, o.Speed) : 0.6f * Mathf.Sin(time * 0.7f + t.localPosition.x);
                if (t.localScale.y < -2f) blow *= 0.25f;
                t.localRotation = Quaternion.Euler(-o.Normal.y * blow, 0f, 0f);
            }

            Children(dt, blend);
            Table(dt);

            horse.gameObject.SetActive(e.Wall > 0f || e.Children[1].Doing == Doing.Trouble && e.Children[1].Progress > 0f);
            horse.localScale = Vector3.one * (e.Wall > 0f ? 1f : Mathf.Max(0.1f, e.Children[1].Progress));
            flood.gameObject.SetActive(e.Flood > 0.005f); flood.localPosition = new Vector3(0f, 0.008f + 0.05f * e.Flood, 0f);
            stream.gameObject.SetActive(e.Running || e.Children[2].Doing == Doing.Trouble && e.Children[2].Progress > 0f);

            for (int i = 0; i < wet.Length; i++) wetBytes[i] = (byte)(wet[i] * 255f);
            mist.SetPixelData(wetBytes, 0); mist.Apply(false);

            Camera_(dt, blend);
            if (sound && !still) { float open = 0f; foreach (var o in flat.Openings) if (o.Window) open = Mathf.Max(open, (o.Open ? 1f : 0.25f) / (1f + (o.Mid - e.At).sqrMagnitude * 0.25f)); sounds.Hum(0.22f + 0.5f * open, 1f); } else sounds.Hum(0f, 1f);

            arrows.Clear();
            if (showAir) Arrows();
            arrows.Render();
        }

        /// <summary> Arrows of air through every opening, longer the more goes through </summary>
        void Arrows()
        {
            foreach (var o in e.Flat.Openings)
            {
                float q = o.Flow; if (Mathf.Abs(q) < 0.006f) continue;
                var into = new Vector3(o.Normal.x, 0f, o.Normal.y) * Mathf.Sign(q); var side = Vector3.Cross(Vector3.up, into);
                float y = o.Window ? (o.Low + o.High) / 2f : 1.3f, length = 0.25f + Mathf.Min(1.1f, Mathf.Sqrt(Mathf.Abs(q)) * 1.1f);
                var colour = new Color(0.45f, 0.85f, 1f, Mathf.Clamp(0.35f + Mathf.Abs(q) * 2f, 0.35f, 0.9f));
                var mid = new Vector3(o.Mid.x, y, o.Mid.y);
                for (int k = -1; k <= 1; k++)
                {
                    float slide = Mathf.Repeat(time * (0.4f + Mathf.Abs(q)) + k * 0.33f, 1f) - 0.5f;
                    var a = mid + side * (k * 0.2f) + Vector3.up * (k * 0.12f) + into * (slide * 0.5f - length / 2f); var b = a + into * length;
                    arrows.ThickLine(a, b, 0.028f, colour); arrows.ThickLine(b, b - into * 0.11f + side * 0.06f, 0.028f, colour); arrows.ThickLine(b, b - into * 0.11f - side * 0.06f, 0.028f, colour);
                }
            }
        }

        void Children(float dt, float blend)
        {
            for (int i = 0; i < 3; i++)
            {
                var c = e.Children[i]; var p = kids[i];
                if (c.Says != said[i] || c.SaysFor > 3.3f && talk[i] <= -1f) { said[i] = c.Says; talk[i] = 1.3f; }
                talk[i] -= dt;
                var at = Vector2.Lerp(kidsBefore[i], c.At, blend); if (Vector2.Distance(kidsBefore[i], c.At) > 0.5f) at = c.At;
                yaws[i] = still ? c.Yaw : Mathf.MoveTowardsAngle(yaws[i], c.Yaw, 420f * dt);
                var look = cam.transform.position;
                var s = new Show { Mood = c.Mood, Fear = c.Fear, Talk = talk[i], Walked = c.Walked, Time = time, Look = look, Angry = c.Doing == Doing.Trouble, Pose = Pose.Stand };
                if (c.Moving) s.Pose = Pose.Walk;
                else switch (c.Doing)
                {
                    case Doing.Play: s.Pose = c.Cheer > 0f ? Pose.Cheer : Vector2.Distance(e.At, c.At) < 1.3f ? Pose.Stand : Pose.Sit; break;
                    case Doing.Ask: case Doing.Come: s.Pose = c.Patience < c.Full * 0.3f ? Pose.Stamp : c.Doing == Doing.Ask ? Pose.Ask : Pose.Stand; break;
                    case Doing.Together:
                        if (e.Job is GlassesJob g && g.Now == GlassesJob.Part.Sing) s.Talk = 1f;
                        if (e.Job != null && e.Job.Score > 0.8f && e.Job is WindowJob) s.Mood = 1f;
                        if (e.Job is TowerJob tj && tj.FallFrom >= 0) s.Mood = -0.3f;
                        if (e.Job != null && e.Job.Seated) s.Look = hand.gameObject.activeSelf ? hand.position : look;
                        break;
                    case Doing.Trouble: s.Pose = c.Progress <= 0f ? Pose.Stamp : i == 2 ? Pose.Lean : Pose.Scribble; s.Look = c.Progress > 0f ? p.Root.position + p.Root.forward + Vector3.up * p.Height * 0.8f : look; break;
                    case Doing.Hide: s.Pose = Pose.Crouch; break;
                    case Doing.Afraid: s.Pose = Pose.Cry; s.Fear = 1f; s.Tears = true; break;
                }
                float up = c.Doing == Doing.Hide && e.Job is HideJob h && h.Seeking && h.Spot == 8 ? 0.14f : 0f;
                p.Root.localPosition = new Vector3(at.x, up, at.y); p.Root.localRotation = Quaternion.Euler(0f, yaws[i], 0f);
                if (face == i) { Portrait(p, ref s); p.Snap(s); }
                else if (still) p.Snap(s);
                else p.Animate(s, dt);
            }
        }

        /// <summary> For looking at a face closely </summary>
        void Portrait(Puppet p, ref Show s)
        {
            p.Root.localPosition = new Vector3(5.1f, 0f, 2.3f); p.Root.localRotation = Quaternion.Euler(0f, 195f, 0f);
            s = new Show { Time = 1f, Pose = Pose.Stand, Look = new Vector3(4.9f, p.Height - p.HeadRadius, 1.5f), Mood = faceMood == 1 ? 0.8f : faceMood == 2 ? -0.8f : faceMood == 3 ? -0.3f : 0.1f, Fear = faceMood == 3 ? 1f : 0f, Talk = 0f };
        }

        void Table(float dt)
        {
            var g = e.Job as GlassesJob ?? glassJob;
            for (int i = 0; i < 5; i++)
            {
                float x = 8.7f - (GlassesJob.At(i) - 0.5f) * 1f, ring = Mathf.Max(0f, 0.35f - g.Rung[i]) * 0.25f;
                glasses[i].localPosition = water[i].localPosition = new Vector3(x, 0.74f, 2.4f);
                water[i].localPosition += new Vector3(0f, 0.003f, 0f);
                glasses[i].localScale = new Vector3(1f + ring * Mathf.Sin(time * 70f), 1f, 1f - ring * Mathf.Sin(time * 70f));
                water[i].gameObject.SetActive(g.Level[i] > 0.004f); water[i].localScale = new Vector3(1f, g.Level[i] * 0.19f, 1f);
            }
            var t = e.Job as TowerJob ?? tower;
            foreach (var p in t.Free) Place(pieces[p.Name], p, TowerJob.TableHigh);
            float y = TowerJob.TableHigh;
            for (int i = 0; i < t.Pile.Count; i++)
            {
                var p = t.Pile[i]; var tr = pieces[p.Name]; Place(tr, p, y); y += p.High;
                if (t.FallFrom < 0 || i < t.FallFrom) continue;
                var a = new Vector3(t.PivotA.x, TowerJob.TableHigh + t.PivotY, t.PivotA.y); var axis = new Vector3(t.PivotB.x - t.PivotA.x, 0f, t.PivotB.y - t.PivotA.y).normalized;
                // Whichever way takes the weight down
                var probe = a + Vector3.up * 0.3f; var outward = Vector3.Cross(axis, Vector3.up);
                var com = tr.localPosition; if (Vector3.Dot(com - a, outward) < 0f) outward = -outward;
                float sign = (Quaternion.AngleAxis(5f, axis) * (probe - a) - (probe - a)).x * outward.x + (Quaternion.AngleAxis(5f, axis) * (probe - a) - (probe - a)).z * outward.z > 0f ? 1f : -1f;
                var q = Quaternion.AngleAxis(sign * t.Tilt * Mathf.Rad2Deg, axis);
                tr.localPosition = a + q * (tr.localPosition - a) + Vector3.down * t.Drop; tr.localRotation = q * tr.localRotation;
                if (tr.localPosition.y < 0.02f) tr.localPosition = new Vector3(tr.localPosition.x, 0.02f, tr.localPosition.z);
            }
            if (t.Held != null) Place(pieces[t.Held.Name], t.Held, TowerJob.TableHigh + HeldAbove(t));
            bool up = t.High >= Rules.Goal - 1e-4f && t.FallFrom < 0 && t.Pile.Count > 0;
            penguin.localPosition = up ? new Vector3(t.Pile[t.Pile.Count - 1].Centre.x, y, t.Pile[t.Pile.Count - 1].Centre.y) : new Vector3(3.64f, TowerJob.TableHigh, 2.98f);
            penguin.localRotation = Quaternion.Euler(0f, up ? 0f : -20f, up ? 0f : 0f);

            // Your hand, seen at the point
            var job = e.Job; hand.gameObject.SetActive(job != null && job.Seated && face < 0);
            if (!hand.gameObject.activeSelf) return;
            var at = bot || still ? next.At : virtualHand; if (still) at = HandOf(job);
            Vector3 point, from;
            if (job is WindowJob) { point = new Vector3(3.3f - (at.x - 0.5f) * 1.3f, 1.65f + (at.y - 0.5f) * 1.3f, 0.012f); if (!(next.Act || bot && ((WindowJob)job).Lines.Count > 0)) point.z += 0.05f; from = new Vector3(point.x - 0.16f, point.y - 0.2f, point.z + 0.4f); }
            else if (job is GlassesJob) { point = new Vector3(8.7f - (at.x - 0.5f) * 1f, 0.99f, 2.4f); from = point + new Vector3(-0.14f, 0.36f, 0.22f); }
            else { var plan = TowerJob.Plan(at); var w = (TowerJob)job; point = new Vector3(plan.x, TowerJob.TableHigh + HeldAbove(w) + (w.Held != null ? w.Held.High + 0.008f : 0.14f), plan.y); from = point + new Vector3(-0.1f, 0.2f, 0.3f); }
            // The arm always comes in from your right, clear of what you are looking at
            var eye = cam.transform;
            from = point + eye.right * 0.26f - eye.forward * 0.16f + eye.up * (job is WindowJob ? -0.2f : 0.1f);
            hand.position = point; hand.rotation = Quaternion.LookRotation(point - from, Vector3.up);
        }

        static Vector2 HandOf(Job job) => job is WindowJob w && w.Lines.Count > 0 && w.Lines[w.Lines.Count - 1].P.Count > 0 ? w.Lines[w.Lines.Count - 1].P[w.Lines[w.Lines.Count - 1].P.Count - 1] : job is GlassesJob g ? new Vector2(GlassesJob.At(g.Pointed), 0.5f) : job is TowerJob t ? TowerJob.Screen(t.Hand) : new Vector2(0.5f, 0.5f);

        static float HeldAbove(TowerJob t) { float h = 0f; foreach (var p in t.Pile) h += p.High; return h + 0.05f; }

        static void Place(Transform tr, Piece p, float y) { tr.localPosition = new Vector3(p.At.x, y, p.At.y); tr.localRotation = Quaternion.Euler(0f, -p.Turn, 0f); }

        void Camera_(float dt, float blend)
        {
            var at = Vector2.Lerp(before, e.At, blend); var job = e.Job; bool seated = job != null && job.Seated;
            float walked = Vector2.Distance(before, e.At); bob += walked > 0.001f ? dt * 11f : 0f;
            var pos = new Vector3(at.x, 1.62f + (walked > 0.001f ? Mathf.Sin(bob) * 0.018f : 0f), at.y);
            float lookYaw = yaw, lookPitch = pitch;
            if (bot)
            {
                lookYaw = e.Yaw; var t = e.Near(); float down = 9f;
                if (t.Kind != Kind.None) down = Mathf.Clamp(Mathf.Atan2(1.45f - t.Y * 0.8f, Vector2.Distance(at, t.At)) * Mathf.Rad2Deg, 5f, 34f);
                pitch = Mathf.Lerp(pitch, down, 1f - Mathf.Exp(-3f * dt)); lookPitch = pitch;
                yaw = Mathf.LerpAngle(cam.transform.eulerAngles.y, e.Yaw, 1f - Mathf.Exp(-10f * dt)); if (inJob <= 0f && !still) lookYaw = yaw;
            }
            var rot = Quaternion.Euler(lookPitch, lookYaw, 0f); float fov = 66f;
            inJob = Mathf.MoveTowards(inJob, seated ? 1f : 0f, dt * 2f);
            if (seated) seatedTask = job.Task;
            if (inJob > 0f)
            {
                Vector3 from, to;
                if (seatedTask == Task.Window) { from = new Vector3(3.3f, 1.6f, 1.55f); to = new Vector3(3.3f, 1.62f, 0f); fov = 62f; }
                else if (seatedTask == Task.Glasses) { from = new Vector3(8.7f, 1.45f, 3.45f); to = new Vector3(8.7f, 0.83f, 2.4f); fov = 52f; }
                else { float high = (e.Job as TowerJob ?? tower).High; from = new Vector3(3.4f, 1.2f + high * 0.55f, 3.72f); to = new Vector3(3.4f, 0.6f + high * 0.45f, 2.7f); fov = 56f; }
                float k = inJob * inJob * (3f - 2f * inJob);
                pos = Vector3.Lerp(pos, from, k); rot = Quaternion.Slerp(rot, Quaternion.LookRotation(to - from), k); fov = Mathf.Lerp(66f, fov, k);
            }
            if (face >= 0) { var p = kids[face]; var to = p.Face; pos = to + p.Root.forward * 0.62f + new Vector3(0f, 0.03f, 0f); rot = Quaternion.LookRotation(to - pos + new Vector3(0f, -0.02f, 0f)); fov = 42f; }
            cam.transform.SetPositionAndRotation(pos, rot); cam.fieldOfView = fov;
            // The middle of the picture is the middle of what the panel leaves free
            cam.ResetProjectionMatrix(); var m = cam.projectionMatrix; m.m02 -= (PanelGUI.LeftInset - (noPanel ? 0f : PanelGUI.ScreenWidth)) / Mathf.Max(1, Screen.width); cam.projectionMatrix = m;
        }

        Task seatedTask;
    }
}
