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

namespace Prototypes.HomeMade
{
    /// <summary> Build a house and watch two people live in it. They tell you what is wrong with it by how their days go </summary>
    [DemoScene("HM_HomeMade")]
    public class HomeMadeDemo : MonoBehaviour
    {
        enum Tool { Hand, Room, Wall, Door, Window, Floor, Paint, Clear }
        sealed class View { public GameObject Go; public Renderer Look; public Vector3 At; public float Turn, Pop; public Item Item; public bool Used; }
        sealed class Body { public Transform Root, Trunk; public Transform[] Thigh = new Transform[2], Shin = new Transform[2], Arm = new Transform[2]; public GameObject Stool; public Vector3 At; public float Yaw, Sit, Lie, Up; public Renderer[] All; }

        static readonly int TintId = Shader.PropertyToID("_Tint"), MarkId = Shader.PropertyToID("_Mark"), OnId = Shader.PropertyToID("_On"), SunId = Shader.PropertyToID("_HomeSun"), SunColorId = Shader.PropertyToID("_HomeSunColor"), SkyId = Shader.PropertyToID("_HomeSky"), FogId = Shader.PropertyToID("_HomeFog"), LampId = Shader.PropertyToID("_HomeLamp"), ShowId = Shader.PropertyToID("_HomeShow"), MapId = Shader.PropertyToID("_HomeMap");
        static readonly Color Good_ = new Color(0.5f, 0.93f, 0.55f), Bad = new Color(1f, 0.5f, 0.42f), Coin = new Color(1f, 0.85f, 0.42f), Soft = new Color(0.78f, 0.82f, 0.9f), Glassy = new Color(0.06f, 0.07f, 0.11f, 0.86f);
        static readonly string[] Tools = { "Hand", "Room", "Wall", "Door", "Window", "Floor", "Paint", "Clear" }, Groups = { "Rest", "Kitchen", "Bath", "Fun", "Decor" }, Needs = { "Food", "Rest", "Fun", "Clean", "Toilet" }, Shows = { "Roof", "Walls", "Cut", "Low" };
        static readonly Color[] NeedColors = { new Color(1f, 0.66f, 0.3f), new Color(0.55f, 0.65f, 1f), new Color(1f, 0.5f, 0.72f), new Color(0.4f, 0.85f, 0.95f), new Color(0.75f, 0.9f, 0.45f) };
        static readonly float[] Stars = { 60f, 68f, 74f, 79f, 84f };

        House house; Life life; Report report; readonly List<string> advice = new List<string>(); readonly List<string> past = new List<string>(), future = new List<string>();
        int seed = 1, fund, group, picked; Tool tool; Good? buying; Item held; int turn, color, floor = 1, paint = 2; bool turned, feet, still, paused; Show show = Show.Cutaway; float pace = 1.6f, judged = -1f, clock, before; int stars;
        IEnumerator<(House best, float score, int tries)> thinking; float from, reached; int tries; const int Tries = 700;
        bool dragging; Vector2 start, now; (int x, int y, bool flat, bool high)? edge; bool overGround; string word; float wordAge = 9f; Color wordColor;

        Camera cam; OrbitCamera orbit; Light sun; Synth sounds; UniversalRenderPipelineAsset pipeline; float shadowDistance; Material body, glass, mark; MaterialPropertyBlock block; Transform root; Mesh shellMesh, shadowMesh, roofMesh, quad, box; MeshFilter shell, shadow; GameObject roof; Texture2D map; Color[] pixels;
        readonly Mesh[] goods = new Mesh[Kind.All.Length]; readonly RenderTexture[] icons = new RenderTexture[Kind.All.Length]; bool iconsMade; readonly Dictionary<int, View> views = new Dictionary<int, View>(); readonly List<Body> bodies = new List<Body>(); readonly List<UnityEngine.Object> made = new List<UnityEngine.Object>(); readonly List<(Matrix4x4 at, Color color, Mesh mesh)> marks = new List<(Matrix4x4, Color, Mesh)>();
        float sideX, sideY; Show shown; float lamps; Rect bar; readonly List<Rect> hud = new List<Rect>();

        int Money => fund + (int)life.Earned - house.Worth() - (held != null ? held.Kind.Price : 0);

        void Awake()
        {
            cam = Camera.main; cam.orthographic = false; cam.fieldOfView = 34f; cam.nearClipPlane = 0.5f; cam.farClipPlane = 300f; cam.clearFlags = CameraClearFlags.SolidColor; if (cam.GetComponent<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();
            orbit = cam.GetComponent<OrbitCamera>(); if (orbit == null) orbit = cam.gameObject.AddComponent<OrbitCamera>(); orbit.Target = new Vector3(0f, 0.2f, -0.3f); orbit.Distance = 29f; orbit.Yaw = 28f; orbit.Pitch = 47f; orbit.MinDistance = 6f; orbit.MaxDistance = 48f;
            sun = FindFirstObjectByType<Light>(); if (sun == null) sun = new GameObject("Sun", typeof(Light)).GetComponent<Light>(); sun.type = LightType.Directional; sun.shadows = LightShadows.Soft; pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset; if (pipeline != null) { shadowDistance = pipeline.shadowDistance; pipeline.shadowDistance = 60f; }
            sounds = Sounds.Create(gameObject); Build();
            // -hmSeed N, -hmHour H (lives until then), -hmYaw, -hmPitch, -hmFar, -hmShow 0..3, -hmFeet, -hmBest N (tries of the architect first), -hmTool N, -hmBuy N, -hmX, -hmY (the mouse, in squares), -hmStill
            var args = Environment.GetCommandLineArgs(); float Number(string flag, float other) { int at = Array.IndexOf(args, flag); return at >= 0 && at + 1 < args.Length && float.TryParse(args[at + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out float n) ? n : other; }
            still = Array.IndexOf(args, "-hmStill") >= 0; seed = (int)Number("-hmSeed", 1); Enter(false); int best = (int)Number("-hmBest", 0);
            if (best > 0) { House h = house; from = report.Score; foreach (var step in Architect.Improve(house, best, 3)) (h, reached, tries) = step; Change(h); }
            float hour = Number("-hmHour", -1f); if (hour >= 0f) { life.Run(24f * 60f, false); while (Mathf.Abs(life.Hour - hour) > 0.02f) life.Run(1f, false); } if (still) { paused = true; foreach (var b in bodies) b.At = Vector3.zero; }
            orbit.Yaw = Number("-hmYaw", orbit.Yaw); orbit.Pitch = Number("-hmPitch", orbit.Pitch); orbit.Distance = Number("-hmFar", orbit.Distance); show = (Show)(int)Number("-hmShow", (int)show); feet = Array.IndexOf(args, "-hmFeet") >= 0; tool = (Tool)(int)Number("-hmTool", 0); int buy = (int)Number("-hmBuy", -1f); if (buy >= 0) { buying = (Good)buy; group = Array.IndexOf(Groups, Kind.All[buy].Group); }
            if (still) { now = new Vector2(Number("-hmX", -9f), Number("-hmY", -9f)); overGround = now.x > -5f; }
            lamps = LampsWanted(); Rebuild();
        }

        void Build()
        {
            var shader = Resources.Load<Shader>("HomeMade-Body"); Material M(float clear) { var m = new Material(shader) { hideFlags = HideFlags.HideAndDontSave }; m.SetFloat("_Clear", clear); if (clear > 0f) { m.SetFloat("_Src", (float)BlendMode.SrcAlpha); m.SetFloat("_Dst", (float)BlendMode.OneMinusSrcAlpha); m.SetFloat("_Write", 0f); m.renderQueue = 3000 + (int)clear; } made.Add(m); return m; }
            body = M(0f); glass = M(1f); mark = M(2f); block = new MaterialPropertyBlock(); Mesh Keep(Mesh m) { made.Add(m); return m; } root = new GameObject("Home made").transform; for (int i = 0; i < goods.Length; i++) goods[i] = Keep(Models.Make((Good)i));
            var q = new Shapes().Face(new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 1f), new Vector3(1f, 0f, 1f), new Vector3(1f, 0f, 0f), Vector3.up, Color.white); quad = Keep(q.Mesh("Quad")); box = Keep(new Shapes().Box(1f, 1f, 1f, Color.white, 0.001f).Mesh("Box"));
            // The street, the lawn and what grows round the plot
            var g = new Shapes().Of(Stuff.Grass).Face(new Vector3(-70f, 0f, -70f), new Vector3(-70f, 0f, 70f), new Vector3(70f, 0f, 70f), new Vector3(70f, 0f, -70f), Vector3.up, Shapes.Rgb(0x7FA653)); float gx = Shell.World(Life.Gate.x + 0.5f, 0f).x;
            g.Of(Stuff.Paving).Face(new Vector3(-70f, 0.012f, -9.4f), new Vector3(-70f, 0.012f, -7.7f), new Vector3(70f, 0.012f, -7.7f), new Vector3(70f, 0.012f, -9.4f), Vector3.up, Shapes.Rgb(0xC9C2B4)); g.Of(Stuff.Plain).Face(new Vector3(-70f, 0.006f, -14.5f), new Vector3(-70f, 0.006f, -9.4f), new Vector3(70f, 0.006f, -9.4f), new Vector3(70f, 0.006f, -14.5f), Vector3.up, Shapes.Rgb(0x6B6F78));
            for (int i = -14; i < 15; i++) g.Put(i * 3.2f, 0.004f, -12f, 1.5f, 0.012f, 0.13f, Shapes.Rgb(0xE8E4D8), 0.003f); g.Of(Stuff.Paving).Put(gx, 0.002f, -7.4f, 1.3f, 0.02f, 0.9f, Shapes.Rgb(0xC9C2B4), 0.005f); g.Of(Stuff.Wood); var white = Shapes.Rgb(0xF3EFE4);
            void Fence(Vector3 a, Vector3 b) { int n = Mathf.RoundToInt((b - a).magnitude / 0.4f); bool across = Mathf.Abs(b.x - a.x) > 0.1f; for (int i = 0; i <= n; i++) { var p = Vector3.Lerp(a, b, (float)i / n); g.Put(p.x, 0f, p.z, across ? 0.13f : 0.05f, 0.62f + 0.04f * (i % 2), across ? 0.05f : 0.13f, white, 0.02f); } var m = (a + b) / 2f; float l = (b - a).magnitude; foreach (float y in new[] { 0.17f, 0.44f }) g.Put(m.x, y, m.z, across ? l : 0.035f, 0.07f, across ? 0.035f : l, white, 0.01f); }
            const float fx = 9.35f, fz = 7.35f; Fence(new Vector3(-fx, 0f, fz), new Vector3(fx, 0f, fz)); Fence(new Vector3(-fx, 0f, -fz), new Vector3(-fx, 0f, fz)); Fence(new Vector3(fx, 0f, -fz), new Vector3(fx, 0f, fz)); Fence(new Vector3(-fx, 0f, -fz), new Vector3(gx - 0.8f, 0f, -fz)); Fence(new Vector3(gx + 0.8f, 0f, -fz), new Vector3(fx, 0f, -fz));
            Add("Ground", Keep(g.Mesh("Ground")), root); var trees = new Mesh[6]; for (int i = 0; i < 6; i++) trees[i] = Keep(Models.Tree(i)); var bush = Keep(Models.Bush()); var random = new System.Random(8);
            for (int i = 0; i < 46; i++) { float a = i * 2.39996f, r = 11.5f + i * 0.55f; var p = new Vector3(Mathf.Cos(a) * r * 1.1f, 0f, Mathf.Sin(a) * r); if (p.z < -7f && p.z > -16f || Mathf.Abs(p.x) < 10.6f && Mathf.Abs(p.z) < 9f) continue; var t = Add("Tree", trees[i % 6], root).transform; t.localPosition = p; t.localRotation = Quaternion.Euler(0f, i * 77f, 0f); t.localScale = Vector3.one * (0.8f + (float)random.NextDouble() * 0.6f); }
            for (int i = 0; i < 9; i++) { var b = Add("Bush", bush, root).transform; b.localPosition = new Vector3(-9.9f + (i % 3) * 0.1f, 0f, -5.5f + i * 1.4f); b.localRotation = Quaternion.Euler(0f, 90f, 0f); var c = Add("Bush", bush, root).transform; c.localPosition = new Vector3(9.95f, 0f, -5.8f + i * 1.45f); c.localRotation = Quaternion.Euler(0f, -90f, 0f); }
            shell = Add("Walls", null, root).GetComponent<MeshFilter>(); shell.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off; shadow = Add("Shade", null, root).GetComponent<MeshFilter>(); shadow.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.ShadowsOnly; roof = Add("Roof", null, root); roof.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            int w = (House.Wide + Shell.Margin * 2) * Shell.Fine, d = (House.Deep + Shell.Margin * 2) * Shell.Fine; map = new Texture2D(w, d, TextureFormat.RGBAHalf, false, true) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave }; pixels = new Color[w * d]; made.Add(map); Shader.SetGlobalTexture(MapId, map); var stool = Keep(Models.Stool());
            for (int i = 0; i < 2; i++)
            {
                var b = new Body { Root = new GameObject("Person").transform }; b.Root.SetParent(root, false); var trunk = Keep(Models.Trunk(i)); Mesh thigh = Keep(Models.Limb(i, 0)), shin = Keep(Models.Limb(i, 1)), arm = Keep(Models.Limb(i, 2)); b.Trunk = Add("Trunk", trunk, b.Root).transform;
                for (int s = 0; s < 2; s++) { float x = s == 0 ? -0.09f : 0.09f; b.Thigh[s] = Add("Thigh", thigh, b.Trunk).transform; b.Thigh[s].localPosition = new Vector3(x, -0.02f, 0f); b.Shin[s] = Add("Shin", shin, b.Thigh[s]).transform; b.Shin[s].localPosition = new Vector3(0f, -0.42f, 0f); b.Arm[s] = Add("Arm", arm, b.Trunk).transform; b.Arm[s].localPosition = new Vector3(x * 2.55f, 0.48f, 0f); }
                b.All = b.Root.GetComponentsInChildren<Renderer>(); b.Stool = Add("Stool", stool, root); b.Stool.SetActive(false); bodies.Add(b);
            }
        }

        GameObject Add(string name, Mesh mesh, Transform under) { var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)); go.transform.SetParent(under, false); go.GetComponent<MeshFilter>().sharedMesh = mesh; go.GetComponent<MeshRenderer>().sharedMaterials = new[] { body, glass }; return go; }

        void OnDestroy()
        {
            if (pipeline != null) pipeline.shadowDistance = shadowDistance; if (cam != null) cam.ResetProjectionMatrix(); sounds?.Dispose(); foreach (var o in made) if (o != null) Destroy(o); foreach (var o in new UnityEngine.Object[] { shellMesh, shadowMesh, roofMesh }) if (o != null) Destroy(o); foreach (var i in icons) if (i != null) { i.Release(); Destroy(i); } if (root != null) Destroy(root.gameObject);
        }

        void Enter(bool empty)
        {
            thinking = null; held = null; buying = null; dragging = false; past.Clear(); future.Clear(); reached = 0f; house = empty ? new House() : Architect.Draw(seed); house.Survey(); life = new Life(house); fund = empty ? 16000 : house.Worth() + 2500; Judge(); before = report.Score; stars = Count(report.Score); if (root != null) Rebuild();
        }

        // ───────────────────────────── Changes ─────────────────────────────

        static int Count(float score) { int n = 0; foreach (float s in Stars) if (score >= s) n++; return n; }
        void Say(string text, Color c, string sound = null) { word = text; wordAge = 0f; wordColor = c; if (sound != null) sounds.Play(sound, 0.6f); }

        /// <summary> Before touching anything, so that it can be taken back </summary>
        void Remember() { past.Add(house.Write()); if (past.Count > 80) past.RemoveAt(0); future.Clear(); }

        void Changed() { house.Tidy(); house.Survey(); life.Move(house); judged = 0.35f; Rebuild(); }
        void Change(House h) { house = h; life.Move(house); Judge(); Rebuild(); }

        void Judge()
        {
            judged = -1f; report = Life.Judge(house); advice.Clear(); advice.AddRange(Life.Advice(house, report)); int n = Count(report.Score); if (n > stars) Say(n == 5 ? "Five stars: nobody would ever move out" : $"{n} star{(n > 1 ? "s" : "")}", Coin, "better"); stars = n; if (map != null) Shell.Light(house, report.Steps, map, pixels);
        }

        void Back(List<string> a, List<string> b) { if (a.Count == 0 || thinking != null) return; b.Add(house.Write()); var h = House.Read(a[a.Count - 1]); a.RemoveAt(a.Count - 1); held = null; buying = null; if (h != null) Change(h); sounds.Play("take", 0.5f); }

        void Rebuild()
        {
            var s = new Shell(house, sideX = Side(true), sideY = Side(false), shown = show); void Swap(ref Mesh keep, Shapes with, string name) { if (keep != null) Destroy(keep); keep = with.Mesh(name); } Swap(ref shellMesh, s.Seen, "Walls"); Swap(ref shadowMesh, s.Shadow, "Shade"); Swap(ref roofMesh, s.Top, "Roof"); shell.sharedMesh = shellMesh; shadow.sharedMesh = shadowMesh; roof.GetComponent<MeshFilter>().sharedMesh = roofMesh; roof.SetActive(show == Show.Roof); Shell.Light(house, report.Steps, map, pixels);
        }

        float Side(bool x) { float a = orbit.Yaw * Mathf.Deg2Rad; return x ? Mathf.Sin(a) > 0f ? -1f : 1f : Mathf.Cos(a) > 0f ? -1f : 1f; }

        // ───────────────────────────── Every frame ─────────────────────────────

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f); clock += dt; wordAge += dt; Keys(); orbit.Pitch = Mathf.Clamp(orbit.Pitch, 14f, 86f); orbit.Target = new Vector3(Mathf.Clamp(orbit.Target.x, -9f, 9f), Mathf.Clamp(orbit.Target.y, 0f, 2f), Mathf.Clamp(orbit.Target.z, -8f, 8f));
            if (!still) Mouse_(); if (!paused) { bool idle = life.People.TrueForAll(p => p.Pose == Pose.Lie || p.Pose == Pose.Away); life.Run(dt * pace * (LabInput.KeyHeld(Key.T) ? 10f : idle ? 25f : 1f)); }
            if (judged >= 0f && (judged -= dt) < 0f) Judge(); Think(); if (sideX != Side(true) || sideY != Side(false) || shown != show) Rebuild(); Sky(dt); Things(dt); foreach (var b in bodies) Move(b, life.People[bodies.IndexOf(b)], dt); Preview();
            cam.ResetProjectionMatrix(); var m = cam.projectionMatrix; m.m02 -= (PanelGUI.LeftInset - PanelGUI.ScreenWidth) / Mathf.Max(1, Screen.width); m.m12 -= 0.09f; cam.projectionMatrix = m;
        }

        void Keys()
        {
            for (int i = 0; i < Tools.Length; i++) if (LabInput.KeyDown(Key.Digit1 + i)) Choose((Tool)i);
            if (LabInput.KeyDown(Key.V)) show = (Show)(((int)show + 1) % 4); if (LabInput.KeyDown(Key.F)) feet = !feet; if (LabInput.KeyDown(Key.Space)) paused = !paused; if (LabInput.KeyDown(Key.Tab)) picked = (picked + 1) % life.People.Count;
            if (LabInput.KeyDown(Key.Z)) Back(past, future); if (LabInput.KeyDown(Key.Y)) Back(future, past); if (LabInput.KeyDown(Key.R)) { turn = (turn + 1) % 4; turned = true; } if (LabInput.KeyDown(Key.C)) color = (color + 1) % Models.Fabrics.Length;
            if (LabInput.KeyDown(Key.Delete) || LabInput.KeyDown(Key.X)) { if (held != null) { Say($"Sold for {held.Kind.Price}", Coin, "sell"); held = null; buying = null; Changed(); } else if (tool == Tool.Hand && buying == null) Sell(Under()); } if (LabInput.KeyDown(Key.P)) Architects(); if (LabInput.KeyDown(Key.N)) { seed++; Enter(false); } if (LabInput.KeyDown(Key.E)) Enter(true);
        }

        void Choose(Tool t) { PutBack(); tool = t; buying = null; dragging = false; }

        /// <summary> What was in the hand goes where it was </summary>
        void PutBack() { if (held == null) return; held = null; buying = null; Back(past, future); future.Clear(); }

        void Sell(Item i) { if (i == null || thinking != null) return; Remember(); house.Items.Remove(i); Say($"{i.Kind.Name} sold for {i.Kind.Price}", Coin, "sell"); Changed(); }

        void Architects() { PutBack(); buying = null; if (thinking != null) { thinking = null; Changed(); return; } if (house.Items.Count < 3 || house.Rooms.Count < 2) { Say("The architect needs a room with things in it", Bad, "no"); return; } Judge(); Remember(); from = reached = report.Score; tries = 0; thinking = Architect.Improve(house, Tries, seed * 31 + past.Count).GetEnumerator(); }

        void Think()
        {
            if (thinking == null) return; var w = Stopwatch.StartNew(); House h = null; bool more = true; while (w.ElapsedMilliseconds < 9 && (more = thinking.MoveNext())) { var (best, score, n) = thinking.Current; tries = n; if (score > reached) { reached = score; h = best; } }
            if (h != null) Change(h.Copy()); if (!more) { thinking = null; if (reached > from) Say($"From {from:0} to {reached:0} by moving things about", Good_, "better"); else Say("Nothing better was found", Soft); }
        }

        bool Busy() { if (LabInput.MouseOverPanel) return true; var p = LabInput.MousePosition; p.y = Screen.height - p.y; if (bar.Contains(p) || p.x < PanelGUI.LeftInset && p.y > 0f) return true; foreach (var r in hud) if (r.Contains(p)) return true; return false; }

        Item Under()
        {
            // Down the ray until something is as high as this
            var ray = cam.ScreenPointToRay(LabInput.MousePosition); if (ray.direction.y > -0.02f) return null; float a = (2.1f - ray.origin.y) / ray.direction.y, b = -ray.origin.y / ray.direction.y;
            for (int i = 0; i <= 90; i++) { var p = ray.GetPoint(Mathf.Lerp(a, b, i / 90f)); var q = Shell.Plan(p); int x = Mathf.FloorToInt(q.x), y = Mathf.FloorToInt(q.y); foreach (var it in house.Items) if (!it.Kind.Flat && it.Covers(x, y) && p.y <= Models.Heights[(int)it.Good]) return it; }
            var g = Shell.Plan(ray.GetPoint(b)); foreach (var it in house.Items) if (it.Kind.Flat && it.Covers(Mathf.FloorToInt(g.x), Mathf.FloorToInt(g.y))) return it; return null;
        }

        /// <summary> The wall that is seen under the mouse, and on which side. If there is none, the nearest line </summary>
        (int x, int y, bool flat, bool high)? Wall_(bool mustBe)
        {
            var ray = cam.ScreenPointToRay(LabInput.MousePosition); if (ray.direction.y > -0.02f) return null; float a = (2.5f - ray.origin.y) / ray.direction.y, b = -ray.origin.y / ray.direction.y; var last = Shell.Plan(ray.GetPoint(a));
            for (int i = 1; i <= 160; i++)
            {
                var p = ray.GetPoint(Mathf.Lerp(a, b, i / 160f)); var q = Shell.Plan(p); int x0 = Mathf.FloorToInt(last.x), x1 = Mathf.FloorToInt(q.x), y0 = Mathf.FloorToInt(last.y), y1 = Mathf.FloorToInt(q.y);
                if (x0 != x1) { int x = Mathf.Max(x0, x1); if (x >= 0 && x <= House.Wide && y1 >= 0 && y1 < House.Deep && house.Upright[x, y1] != Edge.None && p.y < Shell.HeightOf(house, x, y1, false, sideX, sideY, show)) return (x, y1, false, x0 > x1); }
                if (y0 != y1) { int y = Mathf.Max(y0, y1); if (y >= 0 && y <= House.Deep && x1 >= 0 && x1 < House.Wide && house.Flat[x1, y] != Edge.None && p.y < Shell.HeightOf(house, x1, y, true, sideX, sideY, show)) return (x1, y, true, y0 > y1); } last = q;
            }
            if (!House.Inside(Mathf.FloorToInt(last.x), Mathf.FloorToInt(last.y))) return null; float fx = last.x - Mathf.Round(last.x), fy = last.y - Mathf.Round(last.y); bool flat = Mathf.Abs(fy) < Mathf.Abs(fx); int ex = flat ? Mathf.FloorToInt(last.x) : Mathf.RoundToInt(last.x), ey = flat ? Mathf.RoundToInt(last.y) : Mathf.FloorToInt(last.y);
            if (mustBe && (house.At(ex, ey, flat) == Edge.None || Mathf.Min(Mathf.Abs(fx), Mathf.Abs(fy)) > 0.35f)) return null; return (ex, ey, flat, flat ? fy > 0f : fx > 0f);
        }

        void Mouse_()
        {
            bool busy = Busy(); var ray = cam.ScreenPointToRay(LabInput.MousePosition); overGround = !busy && ray.direction.y < -0.02f; if (overGround) now = Shell.Plan(ray.GetPoint(-ray.origin.y / ray.direction.y)); edge = null; if (thinking != null) { dragging = false; return; }
            if (buying is Good g)
            {
                if (!overGround) return; var (x, y, t) = Aim(g); if (LabInput.LeftUp && held != null && dragging || LabInput.LeftDown) { dragging = false; Place(g, x, y, t); } return;
            }
            if (tool == Tool.Hand)
            {
                if (!LabInput.LeftDown || busy) return; int who = -1; float near = 40f * OverlayScale.Current; for (int i = 0; i < bodies.Count; i++) { if (!life.People[i].Home) continue; var s = cam.WorldToScreenPoint(bodies[i].Root.position + Vector3.up * 1.1f); float d = ((Vector2)s - LabInput.MousePosition).magnitude; if (d < near) { near = d; who = i; } } if (who >= 0) { picked = who; sounds.Play("take", 0.3f); return; }
                var it = Under(); if (it == null) return; Remember(); house.Items.Remove(it); held = it; buying = it.Good; turn = it.Turn; color = it.Color; turned = true; dragging = true; sounds.Play("take", 0.5f); house.Survey(); life.Move(house); Rebuild(); return;
            }
            if (tool == Tool.Door || tool == Tool.Window)
            {
                if (busy) return; edge = Wall_(true); if (edge == null || !LabInput.LeftDown) return; var (x, y, flat, _) = edge.Value; var want = tool == Tool.Door ? Edge.Door : Edge.Window; if (house.At(x, y, flat) == want) want = Edge.Wall; if (!house.CanOpen(x, y, flat, want)) { Say("Something is in the way", Bad, "no"); return; } int cost = want == Edge.Door ? House.DoorPrice : want == Edge.Window ? House.WindowPrice : 0; if (Money < cost) { Poor(); return; } Remember(); house.Raise(x, y, flat, want); sounds.Play("wall", 0.6f); Changed(); return;
            }
            if (tool == Tool.Paint)
            {
                if (busy) return; edge = Wall_(true); if (edge == null || !LabInput.LeftDown) return; Remember(); var (x, y, flat, high) = edge.Value; if (LabInput.Shift) PaintRoom(x, y, flat, high); else Set(x, y, flat, high, (byte)paint); sounds.Play("take", 0.4f); Changed(); return;
            }
            // Those that are dragged over the ground
            if (LabInput.LeftDown && overGround) { dragging = true; start = now; } if (!dragging) return; if (LabInput.RightDown) { dragging = false; return; } if (!LabInput.LeftUp) return; dragging = false; if (!overGround) return; Apply();
        }

        void Poor() => Say("There is not enough money", Bad, "no");
        void Set(int x, int y, bool flat, bool high, byte p) { if (flat) (high ? house.FlatHigh : house.FlatLow)[x, y] = p; else (high ? house.UprightHigh : house.UprightLow)[x, y] = p; }

        void PaintRoom(int x, int y, bool flat, bool high)
        {
            int cx = flat ? x : high ? x : x - 1, cy = flat ? high ? y : y - 1 : y, room = House.Inside(cx, cy) ? house.RoomAt[cx, cy] : 0; int At(int a, int b) => House.Inside(a, b) ? house.RoomAt[a, b] : 0;
            for (int a = 0; a < House.Wide; a++) for (int b = 0; b <= House.Deep; b++) if (house.Flat[a, b] != Edge.None) { if (At(a, b - 1) == room) Set(a, b, true, false, (byte)paint); if (At(a, b) == room) Set(a, b, true, true, (byte)paint); }
            for (int a = 0; a <= House.Wide; a++) for (int b = 0; b < House.Deep; b++) if (house.Upright[a, b] != Edge.None) { if (At(a - 1, b) == room) Set(a, b, false, false, (byte)paint); if (At(a, b) == room) Set(a, b, false, true, (byte)paint); }
        }

        /// <summary> The square for the middle of a thing to be under the mouse, and its back to a wall if there is one </summary>
        (int x, int y, int t) Aim(Good g)
        {
            int best = turn; if (!turned && Kind.Of(g).Use != Use.Around) { for (int k = 0; k < 4; k++) { int t = (turn + k) % 4; var (x, y) = Cell(g, t); if (house.Fits(g, x, y, t) && Backed(g, x, y, t)) { best = t; break; } } } var c = Cell(g, best); return (c.x, c.y, best);
        }

        (int x, int y) Cell(Good g, int t) { var i = new Item { Good = g, Turn = t }; return (Mathf.Clamp(Mathf.RoundToInt(now.x - i.Across * 0.5f), 0, House.Wide - i.Across), Mathf.Clamp(Mathf.RoundToInt(now.y - i.Up * 0.5f), 0, House.Deep - i.Up)); }
        bool Backed(Good g, int x, int y, int t) { var i = new Item { Good = g, X = x, Y = y, Turn = t }; var (fx, fy) = i.Front; for (int a = x; a < x + i.Across; a++) for (int b = y; b < y + i.Up; b++) if (!i.Covers(a - fx, b - fy) && house.Between(a, b, -fx, -fy) == Edge.None) return false; return true; }

        void Place(Good g, int x, int y, int t)
        {
            if (!house.Fits(g, x, y, t)) { Say(Kind.Of(g).OnWall ? "It needs a whole wall behind it" : "It does not fit there", Bad, "no"); return; } if (held == null && Money < Kind.Of(g).Price) { Poor(); return; } if (held == null) Remember(); var i = house.Put(g, x, y, t, color); if (held != null) { i.Id = held.Id; held = null; buying = null; } sounds.Play("put", 0.8f); Changed();
        }

        (int x0, int y0, int x1, int y1) Area() { int C(float v, int top) => Mathf.Clamp(Mathf.FloorToInt(v), 0, top - 1); int a = C(start.x, House.Wide), b = C(start.y, House.Deep), c = C(now.x, House.Wide), d = C(now.y, House.Deep); return (Mathf.Min(a, c), Mathf.Min(b, d), Mathf.Max(a, c), Mathf.Max(b, d)); }

        /// <summary> A straight line of edges from corner to corner </summary>
        List<(int x, int y, bool flat)> Line()
        {
            var l = new List<(int, int, bool)>(); int x0 = Mathf.Clamp(Mathf.RoundToInt(start.x), 0, House.Wide), y0 = Mathf.Clamp(Mathf.RoundToInt(start.y), 0, House.Deep), x1 = Mathf.Clamp(Mathf.RoundToInt(now.x), 0, House.Wide), y1 = Mathf.Clamp(Mathf.RoundToInt(now.y), 0, House.Deep);
            if (Mathf.Abs(x1 - x0) >= Mathf.Abs(y1 - y0)) for (int x = Mathf.Min(x0, x1); x < Mathf.Max(x0, x1); x++) l.Add((x, y0, true)); else for (int y = Mathf.Min(y0, y1); y < Mathf.Max(y0, y1); y++) l.Add((x0, y, false)); return l;
        }

        void Apply()
        {
            string was = house.Write(); int worth = house.Worth(), money = Money, things = house.Items.Count; var (x0, y0, x1, y1) = Area();
            if (tool == Tool.Room) { if (x1 == x0 || y1 == y0) { Say("A room is two squares wide at least", Soft); return; } house.MakeRoom(x0, y0, x1, y1, (byte)Mathf.Max(1, floor), (byte)paint); }
            else if (tool == Tool.Wall) { foreach (var (x, y, flat) in Line()) if (house.At(x, y, flat) == Edge.None) house.Raise(x, y, flat, Edge.Wall); }
            else if (tool == Tool.Floor) { for (int x = x0; x <= x1; x++) for (int y = y0; y <= y1; y++) house.Floor[x, y] = (byte)floor; }
            else if (tool == Tool.Clear)
            {
                // A click takes one thing or one wall. A drag along a line, that line
                if ((now - start).magnitude < 0.3f) { var it = Under(); var e = Wall_(true); if (it != null) house.Items.Remove(it); else if (e != null) house.Raise(e.Value.x, e.Value.y, e.Value.flat, Edge.None); else if (House.Inside(x0, y0)) house.Floor[x0, y0] = 0; } else foreach (var (x, y, flat) in Line()) house.Raise(x, y, flat, Edge.None);
            }
            if (house.Write() == was) return; if (house.Worth() - worth > money && house.Worth() > worth) { house = House.Read(was); life.Move(house); Poor(); return; } past.Add(was); if (past.Count > 80) past.RemoveAt(0); future.Clear(); sounds.Play(tool == Tool.Clear ? "sell" : "wall", 0.6f); int n = house.Items.Count; Changed(); if (tool != Tool.Clear && house.Items.Count < n) Say($"{n - house.Items.Count} thing{(n - house.Items.Count > 1 ? "s" : "")} in the way sold", Coin);
        }

        // ───────────────────────────── What is seen ─────────────────────────────

        float LampsWanted() { float h = life.Hour; bool dark = h < 7.2f || h > 18.6f, up = life.People.Exists(p => p.Home && p.Pose != Pose.Lie); return !dark ? 0f : up ? 1f : 0.16f; }

        void Sky(float dt)
        {
            float h = life.Hour, a = (h - 6.2f) / 14.2f, day = Mathf.Clamp01(Mathf.Sin(a * Mathf.PI) * 3.2f) * (a > 0f && a < 1f ? 1f : 0f), low = day * (1f - Mathf.Clamp01(Mathf.Sin(a * Mathf.PI) * 1.5f)); bool moon = day <= 0.001f; float az = moon ? 40f : Mathf.Lerp(100f, 262f, a), up = moon ? 52f : 14f + 44f * Mathf.Sin(a * Mathf.PI);
            var dir = Quaternion.Euler(up, az + 180f, 0f) * Vector3.forward; sun.transform.rotation = Quaternion.LookRotation(dir); var warm = Color.Lerp(new Color(1f, 0.95f, 0.84f), new Color(1f, 0.66f, 0.38f), low); lamps = Mathf.MoveTowards(lamps, LampsWanted(), dt * 0.8f);
            Shader.SetGlobalVector(SunId, new Vector4(-dir.x, -dir.y, -dir.z, moon ? 0.3f : 0.3f + 1.05f * day)); Shader.SetGlobalColor(SunColorId, moon ? new Color(0.45f, 0.6f, 1f) : warm); var sky = Color.Lerp(new Color(0.12f, 0.17f, 0.34f), Color.Lerp(new Color(0.55f, 0.63f, 0.75f), new Color(0.58f, 0.5f, 0.55f), low), day); var fog = Color.Lerp(new Color(0.06f, 0.09f, 0.19f), Color.Lerp(new Color(0.68f, 0.83f, 0.93f), new Color(0.95f, 0.72f, 0.58f), low), day);
            Shader.SetGlobalColor(SkyId, sky); Shader.SetGlobalColor(FogId, fog.linear); cam.backgroundColor = fog; Shader.SetGlobalColor(LampId, new Color(1f, 0.66f, 0.34f) * lamps); bool lines = tool != Tool.Hand && tool != Tool.Paint || buying != null; Shader.SetGlobalVector(ShowId, new Vector4(lines ? 1f : 0f, feet ? 1f : 0f, clock, 0f));
        }

        void Things(float dt)
        {
            foreach (var v in views.Values) v.Used = false; foreach (var i in house.Items) Draw(i, dt, false, Color.clear);
            List<int> gone = null; foreach (var kv in views) if (!kv.Value.Used) (gone ??= new List<int>()).Add(kv.Key); if (gone != null) foreach (int k in gone) { Destroy(views[k].Go); views.Remove(k); }
        }
        void Draw(Item i, float dt, bool shadowy, Color over)
        {
            var at = Shell.World(i.Cx, i.Cy, 0.02f); float angle = -90f * i.Turn; if (!views.TryGetValue(i.Id, out var v)) { v = new View { Go = Add(i.Good.ToString(), goods[(int)i.Good], root), At = at, Turn = angle, Pop = still ? 1f : 0f }; v.Look = v.Go.GetComponent<Renderer>(); views[i.Id] = v; }
            v.Used = true; v.Item = i; float k = 1f - Mathf.Exp(-dt * 9f); v.At = Vector3.Lerp(v.At, at, k); v.Turn = Mathf.LerpAngle(v.Turn, angle, k); v.Pop = Mathf.MoveTowards(v.Pop, 1f, dt * 4f); float s = 1f + 0.12f * Mathf.Sin(v.Pop * Mathf.PI); float moving = Mathf.Min(0.35f, (v.At - at).magnitude * 0.3f);
            v.Go.transform.localPosition = v.At + Vector3.up * moving; v.Go.transform.localRotation = Quaternion.Euler(0f, v.Turn, 0f); v.Go.transform.localScale = new Vector3(s, 2f - s, s); bool on = false; foreach (var p in life.People) on |= p.Pose != Pose.Walk && (p.On == i || i.Good == Good.Tv && p.Doing.StartsWith("Watching") && house.RoomAt[i.X, i.Y] == Room(p)); // on when somebody looks at it
            bool hang = i.Kind.OnWall && Shell.HeightOf(house, i.Front.x > 0 ? i.X : i.Front.x < 0 ? i.X + 1 : i.X, i.Front.y > 0 ? i.Y : i.Front.y < 0 ? i.Y + 1 : i.Y, i.Front.y != 0, sideX, sideY, show) < 1f; v.Look.enabled = !hang; block.Clear(); block.SetColor(TintId, Models.Fabrics[i.Color % Models.Fabrics.Length]); block.SetColor(MarkId, over); block.SetFloat(OnId, on ? 1f : 0f); v.Look.SetPropertyBlock(block, 0);
        }

        int Room(Person p) { int x = Mathf.Clamp((int)p.X, 0, House.Wide - 1), y = Mathf.Clamp((int)p.Y, 0, House.Deep - 1); return house.RoomAt[x, y]; }

        void Move(Body b, Person p, float dt)
        {
            b.Root.gameObject.SetActive(p.Home); bool stool = false; if (!p.Home) { b.Stool.SetActive(false); b.At = Vector3.zero; return; }
            Vector3 to = Shell.World(p.X, p.Y, 0.02f), face = new Vector3(p.FaceX, 0f, p.FaceY); bool sit = p.Pose == Pose.Sit, lie = p.Pose == Pose.Lie; float up = 0f;
            if (p.On != null)
            {
                var i = p.On; Vector3 mid = Shell.World(i.Cx, i.Cy, 0.02f), front = new Vector3(i.Front.x, 0f, i.Front.y), side = new Vector3(front.z, 0f, -front.x); to = mid; face = front;
                if (i.Good == Good.Desk || i.Good == Good.Piano) { to = mid + front * 0.72f + (i.Good == Good.Desk ? side * 0.15f : Vector3.zero); face = -front; stool = true; } else if (i.Good == Good.Sofa) to = mid + side * (p.Seat == 0 ? -0.42f : 0.42f) + front * 0.02f; else if (i.Good == Good.WideBed) to = mid + side * (p.Seat == 0 ? -0.46f : 0.46f); else if (i.Good == Good.Toilet) to = mid + front * 0.02f;
                up = lie ? 0.29f : i.Good == Good.Sofa || i.Good == Good.Armchair ? 0.03f : 0f; if (p.Pose == Pose.Wash && i.Good == Good.Bath) { sit = true; to = mid - side * 0.45f; face = side; up = -0.12f; } else if (p.Pose == Pose.Wash) up = 0.1f;
            }
            float k = b.At == Vector3.zero ? 1f : 1f - Mathf.Exp(-dt * 11f); b.At = Vector3.Lerp(b.At, to, k); if (face.sqrMagnitude > 0.01f) b.Yaw = Mathf.LerpAngle(b.Yaw, Mathf.Atan2(face.x, face.z) * Mathf.Rad2Deg, k); b.Sit = Mathf.Lerp(b.Sit, sit ? 1f : 0f, k); b.Lie = Mathf.Lerp(b.Lie, lie ? 1f : 0f, k); b.Up = Mathf.Lerp(b.Up, up, k);
            float walk = p.Pose == Pose.Walk && !paused || p.Pose == Pose.Walk && still ? Mathf.Sin((p.X + p.Y) * Mathf.PI * 1.35f) : 0f, bob = Mathf.Abs(walk) * 0.03f; const float hip = 0.87f; b.Root.localPosition = b.At; b.Root.localRotation = Quaternion.Euler(0f, b.Yaw, 0f);
            // Lying down the head goes to the back of the bed
            b.Trunk.localPosition = Vector3.Lerp(new Vector3(0f, Mathf.Lerp(hip + bob, 0.55f, b.Sit) + b.Up, 0f), new Vector3(0f, 0.14f + b.Up, p.On != null ? -0.05f : 0f), b.Lie); b.Trunk.localRotation = Quaternion.Euler(-90f * b.Lie - 4f * b.Sit, 0f, 0f);
            for (int s = 0; s < 2; s++)
            {
                float w = s == 0 ? walk : -walk, arm = -w * 32f, out_ = s == 0 ? -7f : 7f; if (p.Pose == Pose.Cook) arm = -58f + 12f * Mathf.Sin(clock * 7f + s * 2f); else if (p.Pose == Pose.Wash && !sit) arm = -140f + 15f * Mathf.Sin(clock * 6f + s * 3f); else if (p.Doing.StartsWith("Eating")) arm = -48f + (s == 0 ? 28f * Mathf.Max(0f, Mathf.Sin(clock * 3f)) * -1f : 0f); else if (stool || p.Doing == "Reading") arm = -62f + 4f * Mathf.Sin(clock * 11f + s * 2f); else if (sit) arm = -28f; else if (p.Doing == "Washing hands") arm = -60f + 6f * Mathf.Sin(clock * 12f);
                b.Thigh[s].localRotation = Quaternion.Euler(Mathf.Lerp(-w * 34f, -86f, b.Sit), 0f, 0f); b.Shin[s].localRotation = Quaternion.Euler(Mathf.Lerp(Mathf.Max(0f, w * 38f), InBath(p) ? 20f : 88f, b.Sit), 0f, 0f); b.Arm[s].localRotation = Quaternion.Euler(arm * (1f - b.Lie), 0f, out_);
            }
            b.Stool.SetActive(stool); if (stool) b.Stool.transform.localPosition = b.At;
        }
        static bool InBath(Person p) => p.On != null && p.On.Good == Good.Bath;

        void Mark(Vector3 at, Vector3 size, Color c, Mesh mesh) => marks.Add((Matrix4x4.TRS(at, Quaternion.identity, size), c, mesh));
        void MarkEdge(int x, int y, bool flat, Color c, float tall = 0.6f) => Mark(Shell.World(x + (flat ? 0.5f : 0f), y + (flat ? 0f : 0.5f), tall / 2f), flat ? new Vector3(1.02f, tall, 0.19f) : new Vector3(0.19f, tall, 1.02f), c, box);

        void Preview()
        {
            marks.Clear(); Color yes = new Color(0.35f, 0.95f, 0.5f, 0.45f), no = new Color(1f, 0.25f, 0.18f, 0.5f), draw = new Color(0.45f, 0.8f, 1f, 0.45f);
            if (buying is Good g && overGround)
            {
                var (x, y, t) = Aim(g); bool ok = house.Fits(g, x, y, t) && (held != null || Money >= Kind.Of(g).Price); var i = new Item { Good = g, X = x, Y = y, Turn = t }; block.Clear(); block.SetColor(TintId, Models.Fabrics[color % Models.Fabrics.Length]); Color over = ok ? new Color(0.4f, 1f, 0.55f, 0.18f) : new Color(1f, 0.15f, 0.1f, 0.5f); block.SetColor(MarkId, over);
                var at = Matrix4x4.TRS(Shell.World(i.Cx, i.Cy, 0.07f), Quaternion.Euler(0f, -90f * t, 0f), Vector3.one); Graphics.DrawMesh(goods[(int)g], at, body, 0, cam, 0, block); Mark(Shell.World(x, y, 0.05f), new Vector3(i.Across, 1f, i.Up), ok ? yes : no, quad);
                // The squares it is used from
                var probe = new List<(int x, int y)>(); if (ok) { house.Spots(i, probe); foreach (var (a, b) in probe) Mark(Shell.World(a + 0.2f, b + 0.2f, 0.045f), new Vector3(0.6f, 1f, 0.6f), new Color(1f, 0.85f, 0.35f, 0.4f), quad); }
            }
            else if (edge != null) { var (x, y, flat, high) = edge.Value; bool ok = tool == Tool.Paint || house.CanOpen(x, y, flat, tool == Tool.Door ? Edge.Door : Edge.Window); float tall = Shell.HeightOf(house, x, y, flat, sideX, sideY, show) + 0.03f; if (tool == Tool.Paint) { var c = Shell.Paints[paint]; c.a = 0.75f; float o = high ? 0.085f : -0.085f; Mark(Shell.World(x + (flat ? 0.5f : o), y + (flat ? o : 0.5f), tall / 2f), flat ? new Vector3(0.98f, tall, 0.02f) : new Vector3(0.02f, tall, 0.98f), c, box); } else MarkEdge(x, y, flat, ok ? yes : no, tall); }
            else if (dragging && buying == null && overGround)
            {
                var (x0, y0, x1, y1) = Area(); if (tool == Tool.Room) { Mark(Shell.World(x0, y0, 0.05f), new Vector3(x1 - x0 + 1, 1f, y1 - y0 + 1), draw, quad); for (int x = x0; x <= x1; x++) { MarkEdge(x, y0, true, draw); MarkEdge(x, y1 + 1, true, draw); } for (int y = y0; y <= y1; y++) { MarkEdge(x0, y, false, draw); MarkEdge(x1 + 1, y, false, draw); } }
                else if (tool == Tool.Floor) Mark(Shell.World(x0, y0, 0.05f), new Vector3(x1 - x0 + 1, 1f, y1 - y0 + 1), draw, quad); else if (tool == Tool.Wall || tool == Tool.Clear) foreach (var (x, y, flat) in Line()) MarkEdge(x, y, flat, tool == Tool.Clear ? no : draw);
            }
            else if (overGround && (tool == Tool.Room || tool == Tool.Wall)) Mark(Shell.World(Mathf.Round(now.x) - 0.1f, Mathf.Round(now.y) - 0.1f, 0.06f), new Vector3(0.2f, 1f, 0.2f), draw, quad);
            foreach (var (at, c, mesh) in marks) { block.Clear(); block.SetColor(MarkId, c); Graphics.DrawMesh(mesh, at, mark, 0, cam, 0, block, ShadowCastingMode.Off, false); }
        }

        void MakeIcons()
        {
            iconsMade = true; var cmd = new CommandBuffer(); int pass = body.FindPass("Icon"); for (int i = 0; i < goods.Length; i++)
            {
                var rt = new RenderTexture(128, 128, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4, hideFlags = HideFlags.HideAndDontSave }; rt.Create(); icons[i] = rt; var b = goods[i].bounds; if (Kind.All[i].Flat) b.Expand(0.15f); var turn_ = Quaternion.Euler(24f, 32f, 0f); float size = b.extents.magnitude * 0.93f;
                var view = Matrix4x4.Scale(new Vector3(1f, 1f, -1f)) * Matrix4x4.TRS(b.center - turn_ * Vector3.forward * 6f, turn_, Vector3.one).inverse; cmd.Clear(); cmd.SetRenderTarget(rt); cmd.ClearRenderTarget(true, true, Color.clear); cmd.SetViewProjectionMatrices(view, Matrix4x4.Ortho(-size, size, -size, size, 0.1f, 14f)); block.Clear(); block.SetColor(TintId, Models.Fabrics[i % 5]); cmd.DrawMesh(goods[i], Matrix4x4.identity, body, 0, pass, block); Graphics.ExecuteCommandBuffer(cmd);
            }
            cmd.Release();
        }

        // ───────────────────────────── On screen ─────────────────────────────

        readonly Dictionary<(int, TextAnchor, FontStyle), GUIStyle> styles = new Dictionary<(int, TextAnchor, FontStyle), GUIStyle>(); float K => OverlayScale.Current;
        void Label(Rect r, string text, float size, Color c, TextAnchor anchor = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Bold) { int px = Mathf.Max(8, Mathf.RoundToInt(size * K)); if (!styles.TryGetValue((px, anchor, style), out var s)) { if (styles.Count > 60) styles.Clear(); styles[(px, anchor, style)] = s = new GUIStyle(LabSkin.Label(15f, 1f, style, Color.white, anchor)) { fontSize = px, wordWrap = false, clipping = TextClipping.Overflow, padding = new RectOffset() }; } s.normal.textColor = c; GUI.Label(r, text, s); }
        static void Fill(Rect r, Color c) { var old = GUI.color; GUI.color = c; GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = old; }
        bool Hit(Rect r) { var e = Event.current; if (e.type != EventType.MouseDown || e.button != 0 || !r.Contains(e.mousePosition)) return false; e.Use(); return true; }

        void OnGUI()
        {
            GUI.skin = LabSkin.Get(K); if (!iconsMade && Event.current.type == EventType.Repaint) MakeIcons(); hud.Clear(); float left = PanelGUI.LeftInset + 12f * K, right = Screen.width - PanelGUI.ScreenWidth - 12f * K, mid = (left + right) / 2f;
            Bubbles(); Top(mid); Bar(left, right); if (wordAge < 3.2f) { var c = wordColor; c.a = Mathf.Clamp01(3.2f - wordAge); var r = new Rect(mid - 190f * K, 74f * K, 380f * K, 34f * K); LabSkin.DrawRounded(r, 9f * K, new Color(0.06f, 0.07f, 0.11f, 0.8f * c.a)); Label(r, word, 17f, c); } Panel();
        }

        void Top(float mid)
        {
            var r = new Rect(mid - 230f * K, 14f * K, 460f * K, 50f * K); hud.Add(r); LabSkin.DrawRounded(r, 11f * K, Glassy); Label(new Rect(r.x + 16f * K, r.y, 130f * K, r.height), Money.ToString("N0", CultureInfo.InvariantCulture).Replace(",", " "), 22f, Money < 0 ? Bad : Coin, TextAnchor.MiddleLeft);
            for (int i = 0; i < 5; i++) Star(new Vector2(r.center.x + (i - 2) * 26f * K, r.y + 19f * K), 11f * K, i < stars ? Coin : new Color(1f, 1f, 1f, 0.14f)); var b = new Rect(r.center.x - 65f * K, r.y + 36f * K, 130f * K, 5f * K); LabSkin.DrawRounded(b, 2.5f * K, new Color(1f, 1f, 1f, 0.12f)); float f = Mathf.InverseLerp(20f, 95f, report.Score); if (f > 0.03f) LabSkin.DrawRounded(new Rect(b.x, b.y, b.width * f, b.height), 2.5f * K, Coin);
            Label(new Rect(r.xMax - 146f * K, r.y, 130f * K, r.height), $"day {life.Day + 1}, {(int)life.Hour:00}:{(int)(life.Time % 60f):00}{(paused && !still ? "  ||" : "")}", 16f, Color.white, TextAnchor.MiddleRight);
        }

        Texture2D star; void Star(Vector2 at, float r, Color c)
        {
            if (star == null) { const int n = 48; star = new Texture2D(n, n, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave }; made.Add(star); for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { var p = new Vector2(x - 23.5f, y - 23.5f) / 23f; float a = Mathf.Repeat(Mathf.Atan2(p.x, p.y) + Mathf.PI / 5f, Mathf.PI * 0.4f) - Mathf.PI / 5f; var q = new Vector2(Mathf.Cos(a), Mathf.Abs(Mathf.Sin(a))) * p.magnitude; Vector2 tip = new Vector2(1f, 0f), dent = new Vector2(0.45f * 0.809f, 0.45f * 0.588f), e = dent - tip; float d = (e.x * (q.y - tip.y) - e.y * (q.x - tip.x)) / e.magnitude; star.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(d * 23f + 0.5f))); } star.Apply(); }
            var old = GUI.color; GUI.color = c; GUI.DrawTexture(new Rect(at.x - r, at.y - r, r * 2f, r * 2f), star); GUI.color = old;
        }

        Rect chosenBubble;
        void Bubbles()
        {
            for (int j = 1; j <= bodies.Count; j++)
            {
                int i = (picked + j) % bodies.Count; var p = life.People[i]; if (!p.Home) continue; var s = cam.WorldToScreenPoint(bodies[i].Trunk.position + Vector3.up * (p.Pose == Pose.Lie ? 0.5f : 1.15f)); if (s.z < 0f) continue; bool on = i == picked; int worst = 0; for (int n = 1; n < 5; n++) if (p.Needs[n] < p.Needs[worst]) worst = n; string text = on ? p.Doing : p.Name; float w = (text.Length * 7.3f + 34f) * K; var r = new Rect(s.x - w / 2f, Screen.height - s.y - 26f * K, w, 24f * K); if (on) chosenBubble = r;
                if (!on && r.Overlaps(chosenBubble)) r.y = chosenBubble.y - 26f * K; LabSkin.DrawRounded(r, 9f * K, new Color(0.06f, 0.07f, 0.11f, on ? 0.85f : 0.55f)); LabSkin.DrawRounded(new Rect(r.x + 8f * K, r.y + 7f * K, 10f * K, 10f * K), 5f * K, p.Needs[worst] < 0.3f ? NeedColors[worst] : Good_); Label(new Rect(r.x + 12f * K, r.y, r.width - 12f * K, r.height), text, 13f, Color.white);
            }
        }

        void Bar(float left, float right)
        {
            float h = 142f * K, w = Mathf.Min(right - left, 700f * K); left = (left + right - w) / 2f; bar = new Rect(left, Screen.height - h - 12f * K, w, h); LabSkin.DrawRounded(bar, 12f * K, Glassy); var e = Event.current; float x = bar.x + 10f * K, each = Mathf.Min(84f * K, (w - 20f * K) / Tools.Length);
            for (int i = 0; i < Tools.Length; i++) { var r = new Rect(x + i * each, bar.y + 8f * K, each - 5f * K, 28f * K); bool on = (int)tool == i && (buying == null || i == 0); LabSkin.DrawRounded(r, 7f * K, on ? new Color(0.32f, 0.62f, 0.86f, 0.95f) : new Color(1f, 1f, 1f, r.Contains(e.mousePosition) ? 0.16f : 0.07f)); Label(r, $"{i + 1} {Tools[i]}", 13.5f, Color.white); if (Hit(r)) Choose((Tool)i); }
            float y = bar.y + 44f * K, tall = h - 52f * K; string say = null;
            if (tool == Tool.Hand)
            {
                float tab = 74f * K, gh = tall / Groups.Length; for (int i = 0; i < Groups.Length; i++) { var r = new Rect(x, y + i * gh, tab, gh - 2f * K); LabSkin.DrawRounded(r, 5f * K, i == group ? new Color(1f, 1f, 1f, 0.24f) : new Color(1f, 1f, 1f, 0.06f)); Label(r, Groups[i], 12f, i == group ? Color.white : Soft); if (Hit(r)) group = i; }
                int count = 0; for (int i = 0; i < Kind.All.Length; i++) if (Kind.All[i].Group == Groups[group]) count++; float cell = Mathf.Min(tall * 1.02f, (w - 30f * K - tab) / Mathf.Max(count, 8)); float cx = x + tab + 8f * K;
                for (int i = 0; i < Kind.All.Length; i++) { var k = Kind.All[i]; if (k.Group != Groups[group]) continue; var r = new Rect(cx, y, cell - 5f * K, tall); cx += cell; bool on = buying == (Good)i, over = r.Contains(e.mousePosition), can = Money >= k.Price; LabSkin.DrawRounded(r, 8f * K, on ? new Color(0.32f, 0.62f, 0.86f, 0.85f) : new Color(1f, 1f, 1f, over ? 0.2f : 0.09f)); float pic = Mathf.Min(r.width, tall - 26f * K); if (icons[i] != null) { var old = GUI.color; GUI.color = new Color(1f, 1f, 1f, can ? 1f : 0.35f); GUI.DrawTexture(new Rect(r.center.x - pic / 2f, r.y + 1f * K, pic, pic), icons[i]); GUI.color = old; } Label(new Rect(r.x, r.yMax - 29f * K, r.width, 14f * K), k.Name, 10.5f, Color.white, style: FontStyle.Normal); Label(new Rect(r.x, r.yMax - 16f * K, r.width, 14f * K), k.Price.ToString(), 11.5f, can ? Coin : Bad); if (Hit(r)) { PutBack(); buying = on ? (Good?)null : (Good)i; turned = false; color = i % 6; } }
            }
            else if (tool == Tool.Door || tool == Tool.Window) say = tool == Tool.Door ? $"Click on a wall: {House.DoorPrice}. Click on a door to close it up" : $"Click on a wall: {House.WindowPrice}. By day the light comes in through it";
            else if (tool == Tool.Clear) say = "Click on a thing or a wall, or drag along a line. All of the money comes back";
            else if (tool == Tool.Wall) say = $"Drag from corner to corner: {House.WallPrice} a metre";
            else
            {
                bool walls = tool == Tool.Paint; var colors = walls ? Shell.Paints : Shell.Floors; var names = walls ? Shell.PaintNames : Shell.FloorNames; float cell = Mathf.Min(86f * K, (w - 20f * K) / colors.Length); for (int i = 0; i < colors.Length; i++) { var r = new Rect(x + i * cell, y, cell - 6f * K, tall - 24f * K); bool on = i == (walls ? paint : floor); LabSkin.DrawRounded(r, 8f * K, on ? Color.white : new Color(1f, 1f, 1f, r.Contains(e.mousePosition) ? 0.4f : 0.1f)); LabSkin.DrawRounded(new Rect(r.x + 3f * K, r.y + 3f * K, r.width - 6f * K, r.height - 22f * K), 6f * K, colors[i]); Label(new Rect(r.x, r.yMax - 18f * K, r.width, 16f * K), names[i], 10.5f, on ? Color.black : Color.white, style: FontStyle.Normal); if (Hit(r)) { if (walls) paint = i; else floor = i; } }
                Label(new Rect(x, bar.yMax - 26f * K, w, 20f * K), tool == Tool.Room ? "Drag a rectangle: walls and floor at once. Rooms that touch share the wall" : tool == Tool.Floor ? "Drag to lay it" : "Click on one side of a wall. With Shift, the whole room", 12.5f, Soft, TextAnchor.MiddleLeft, FontStyle.Normal);
            }
            if (say != null) Label(new Rect(x + 4f * K, y, w, tall), say, 15f, Soft, TextAnchor.MiddleLeft, FontStyle.Normal);
        }

        void Need_(Rect r, string name, float v, Color c, float usual) { Label(new Rect(r.x, r.y, 62f * K, r.height), name, 13f, Soft, TextAnchor.MiddleLeft, FontStyle.Normal); var b = new Rect(r.x + 64f * K, r.y + 5f * K, r.width - 64f * K, r.height - 10f * K); LabSkin.DrawRounded(b, 4f * K, new Color(1f, 1f, 1f, 0.09f)); if (v > 0.03f) LabSkin.DrawRounded(new Rect(b.x, b.y, b.width * v, b.height), 4f * K, c); Fill(new Rect(b.x + b.width * usual - 1f * K, b.y - 2f * K, 2f * K, b.height + 4f * K), Color.white); }

        void Panel()
        {
            PanelGUI.Begin(); var p = life.People[picked]; PanelGUI.Title("Home Made", house.Rooms.Count < 2 ? "An empty plot" : $"{house.Rooms.Count - 1} rooms, worth {house.Worth()}");
            PanelGUI.Header($"{p.Name}: {(p.Home ? p.Doing.ToLowerInvariant() : "at work")}"); for (int n = 0; n < 5; n++) Need_(PanelGUI.Reserve(20f), Needs[n], p.Needs[n], NeedColors[n], report.Needs[n]); PanelGUI.Muted("White line: a usual day in this house"); if (PanelGUI.Button("The other one (Tab)")) picked = (picked + 1) % life.People.Count;
            PanelGUI.Header("Two days in this house"); PanelGUI.Value("Score", $"{report.Score:0.0}  of 100", report.Score > before + 0.5f ? Good_ : report.Score < before - 0.5f ? Bad : (Color?)null); PanelGUI.Value("Walking, each a day", $"{report.Walk:0} min"); PanelGUI.Value("Waiting for the other", $"{report.Wait:0} min", report.Wait > 12f ? Bad : (Color?)null); PanelGUI.Value("How nice it is", $"{report.Nice * 100f:0} %");
            int said = 0; foreach (var a in advice) { if (said++ == 4) break; PanelGUI.Text("•  " + a); } if (advice.Count == 0) PanelGUI.Text("•  Nothing to complain about");
            PanelGUI.Header("Look"); show = (Show)PanelGUI.Toolbar((int)show, Shows); feet = PanelGUI.Toggle("Footsteps of two days (F)", feet); pace = PanelGUI.Slider("Minutes a second (hold T: ×10)", pace, 0.3f, 8f, "0.0"); sounds.Volume = PanelGUI.Slider("Sound", sounds.Volume, 0f, 1f);
            PanelGUI.Header("The architect"); if (thinking != null || reached > 0f) PanelGUI.Value($"{tries} houses lived in", $"{from:0.0} to {reached:0.0}", Good_); if (PanelGUI.Button(thinking != null ? "Leave it like this (P)" : "Move things about for me (P)")) Architects(); if (PanelGUI.Button("Undo (Z)")) Back(past, future); if (PanelGUI.Button("Another house (N)")) { seed++; Enter(false); } if (PanelGUI.Button("Empty plot (E)")) Enter(true); PanelGUI.End();
        }
    }
}
