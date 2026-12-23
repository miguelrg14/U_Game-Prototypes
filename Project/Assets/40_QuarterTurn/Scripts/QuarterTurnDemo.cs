// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Prototypes.Shared;

namespace Prototypes.QuarterTurn
{
    /// <summary> A cube of coloured layers to turn by hand, a ladder of twelve to climb, and two that know the way: one as people do and one that looks for the shortest </summary>
    [DemoScene("QT_QuarterTurn")]
    public class QuarterTurnDemo : MonoBehaviour
    {
        sealed class Bit { public Transform At; public Vector3 Home; public int X, Y, Z; }
        sealed class Tile { public Renderer Look; public int Index; }
        struct Job { public Turn Turn; public float Time; public bool Counts, Undone, Redone; }

        // By the face where each colour belongs: right, left, up, down, back, front
        static readonly Color[] Inks = { new Color(1f, 0.57f, 0.05f), new Color(0.86f, 0.1f, 0.13f), new Color(1f, 0.84f, 0.1f), new Color(0.95f, 0.95f, 0.93f), new Color(0.08f, 0.38f, 0.88f), new Color(0.06f, 0.67f, 0.32f) };
        static readonly Color Star = new Color(1f, 0.8f, 0.3f), Dim = new Color(1f, 1f, 1f, 0.16f);
        const float Big = 3f, Away = 1.9f;

        Cube cube; readonly List<Bit> bits = new List<Bit>(); readonly List<Tile> tiles = new List<Tile>(), mirror = new List<Tile>(); Transform root; Material plastic, tile, glass, ground; MaterialPropertyBlock block; Mesh box, square, floor; Camera cam; Synth sounds; UniversalRenderPipelineAsset pipeline; float shadowDistance;
        readonly Queue<Job> jobs = new Queue<Job>(); readonly Stack<Turn> done = new Stack<Turn>(), undone = new Stack<Turn>(); Turn turning; float angle, goal, speed; Job job; bool busy;
        float yaw = 32f, pitch = 27f, yawTo = 32f, pitchTo = 27f, clock, party = 9f, time; bool mirrors = true, timing, still;
        int size = 3, moves, rung, seed = 1, free; bool won; List<Rung> ladder; readonly int[] stars = new int[12], best = new int[12]; Pieces target = new Pieces();
        readonly Atlas atlas = new Atlas(); IEnumerator<int> learning;

        void Awake()
        {
            cam = Camera.main; cam.orthographic = false; cam.fieldOfView = 30f; cam.nearClipPlane = 1f; cam.farClipPlane = 60f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.085f, 0.092f, 0.115f); if (cam.GetComponent<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();
            var sun = FindFirstObjectByType<Light>(); if (sun == null) sun = new GameObject("Sun", typeof(Light)).GetComponent<Light>(); sun.type = LightType.Directional; sun.shadows = LightShadows.Soft; sun.transform.rotation = Quaternion.LookRotation(new Vector3(0.42f, -1f, 0.62f)); Shader.SetGlobalVector("_QtSun", -sun.transform.forward);
            pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset; if (pipeline != null) { shadowDistance = pipeline.shadowDistance; pipeline.shadowDistance = 22f; }
            sounds = new Synth(gameObject); sounds.Make("turn", 0.13f, (t, n) => (n(1500f) * 0.5f * Synth.Fade(t, 0.03f) + (t > 0.055f ? (n(2600f) * 0.7f + Mathf.Sin(t * 5200f) * 0.25f) * Synth.Fade(t - 0.055f, 0.012f) : 0f)) * 0.7f);
            sounds.Make("won", 1.8f, (t, n) => { float s = 0f; float[] f = { 523f, 659f, 784f, 1047f }; for (int i = 0; i < 4; i++) { float u = t - i * 0.09f; if (u > 0f) s += Mathf.Sin(u * f[i] * Mathf.PI * 2f) * Synth.Fade(u, 0.45f); } return s * 0.13f; });
            var shader = Resources.Load<Shader>("QuarterTurn-Studio"); Material Make(float kind, int queue, float z) { var m = new Material(shader) { hideFlags = HideFlags.HideAndDontSave, renderQueue = queue }; m.SetFloat("_Kind", kind); m.SetFloat("_Z", z); return m; }
            plastic = Make(0f, 2000, 1f); tile = Make(1f, 2000, 1f); glass = Make(2f, 2900, 1f); ground = Make(3f, 2800, 0f); block = new MaterialPropertyBlock(); box = Models.Box(0.09f); square = Models.Tile(0.44f, 0.11f, 0.035f); floor = Models.Ground(9f);
            learning = atlas.Work().GetEnumerator();
            // -qtRung N (0 is the first), -qtFree SIZE, -qtMess SEED, -qtTurn A (a layer at half a turn), -qtPlay N (moves of the person's way already done), -qtFast N (of the machine's), -qtYaw, -qtPitch, -qtLab N, -qtDo "moves": for pictures
            string[] args = Environment.GetCommandLineArgs(); string Text(string flag) { int i = Array.IndexOf(args, flag); return i >= 0 && i + 1 < args.Length ? args[i + 1] : null; } float Number(string flag, float other) => float.TryParse(Text(flag), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float v) ? v : other;
            yaw = yawTo = Number("-qtYaw", yaw); pitch = pitchTo = Number("-qtPitch", pitch); rung = (int)Number("-qtRung", 0f); free = (int)Number("-qtFree", 0f); if (free > 0) size = free; still = Array.IndexOf(args, "-qtStill") >= 0;
            if (still || rung > 0) { atlas.Build(); learning = null; } if (free > 0) { Fresh(free); int mess = (int)Number("-qtMess", 0f); if (mess > 0) Mess(mess, true); } else Climb(rung);
            string text = Text("-qtDo"); if (text != null) { cube.Do(Cube.Read(text)); moves = Cube.Read(text).Length; Paint(); }
            int play = (int)Number("-qtPlay", -1f), fast = (int)Number("-qtFast", -1f); if (play >= 0) { Ask(false); foreach (int m in plan.SelectMany(s => s.Moves).Take(play)) Now(m); at = play; paused = still; } if (fast >= 0) { Ask(true); while (searching != null) Search(100f); foreach (int m in plan[0].Moves.Take(fast)) Now(m); at = fast; paused = still; }
            float turn = Number("-qtTurn", 0f); if (turn != 0f) { turning = new Turn(1, size - 1, 1); angle = turn; Bend(); }
            int races = (int)Number("-qtLab", 0f); if (races > 0) { racing = races; }
        }

        void OnDestroy() { if (pipeline != null) pipeline.shadowDistance = shadowDistance; if (cam != null) cam.ResetProjectionMatrix(); sounds?.Dispose(); foreach (var o in new UnityEngine.Object[] { plastic, tile, glass, ground, box, square, floor }) Destroy(o); if (root != null) Destroy(root.gameObject); }

        // ───────────────────────────── The cube that is seen ─────────────────────────────

        void Fresh(int n)
        {
            bool same = cube != null && cube.Size == n; cube = new Cube(n); size = n; jobs.Clear(); done.Clear(); undone.Clear(); busy = false; held = false; angle = 0f; moves = 0; won = false; timing = false; time = 0f; party = 9f; Forget(); target = new Pieces(); if (!same) Build(); Bend(); Paint();
        }

        void Build()
        {
            if (root != null) Destroy(root.gameObject); root = new GameObject("Cube").transform; bits.Clear(); tiles.Clear(); mirror.Clear(); float cell = Big / size;
            Renderer Show(string name, Mesh mesh, Material with, Transform under, bool shadow) { var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)); go.transform.SetParent(under, false); go.GetComponent<MeshFilter>().sharedMesh = mesh; var r = go.GetComponent<MeshRenderer>(); r.sharedMaterial = with; r.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off; return r; }
            for (int x = 0; x < size; x++) for (int y = 0; y < size; y++) for (int z = 0; z < size; z++)
            {
                if (x > 0 && x < size - 1 && y > 0 && y < size - 1 && z > 0 && z < size - 1) continue; var b = new Bit { X = x, Y = y, Z = z, Home = (new Vector3(x, y, z) - Vector3.one * ((size - 1) * 0.5f)) * cell }; b.At = Show("Piece", box, plastic, root, true).transform; b.At.localScale = Vector3.one * (cell * 0.985f); bits.Add(b);
                for (int f = 0; f < 6; f++) { int w = f >> 1 == 0 ? x : f >> 1 == 1 ? y : z; if (w != ((f & 1) == 0 ? size - 1 : 0)) continue; var n = Normal(f); var t = Show("Tile", square, tile, b.At, false); t.transform.localPosition = n * 0.5f; t.transform.localRotation = Quaternion.LookRotation(n); tiles.Add(new Tile { Look = t, Index = Cube.Index(size, f, x, y, z) }); }
            }
            for (int i = 0; i < cube.Stickers.Length; i++) { var (x, y, z) = Cube.Cell(size, i); int f = i / (size * size); var n = Normal(f); var t = Show("Mirror", square, glass, root, false); t.transform.localPosition = (new Vector3(x, y, z) - Vector3.one * ((size - 1) * 0.5f)) * cell + n * (cell * 0.5f + Away); t.transform.localRotation = Quaternion.LookRotation(n); t.transform.localScale = Vector3.one * cell; mirror.Add(new Tile { Look = t, Index = i }); }
            Show("Ground", floor, ground, root, false).transform.localPosition = Vector3.down * 2.15f;
        }

        static Vector3 Normal(int f) { var n = Vector3.zero; n[f >> 1] = (f & 1) == 0 ? 1f : -1f; return n; }

        void Paint()
        {
            foreach (var t in tiles) { block.Clear(); block.SetColor("_Ink", Inks[cube.Stickers[t.Index]]); t.Look.SetPropertyBlock(block); }
            foreach (var t in mirror) { var c = Inks[cube.Stickers[t.Index]]; c.a = 0.62f; block.Clear(); block.SetColor("_Ink", c); t.Look.SetPropertyBlock(block); }
        }

        void Bend()
        {
            var axis = Vector3.zero; axis[turning.Axis] = 1f; var q = Quaternion.AngleAxis(angle, axis);
            foreach (var b in bits)
            {
                bool turns = angle != 0f && (turning.Axis == 0 ? b.X : turning.Axis == 1 ? b.Y : b.Z) == turning.Layer; var p = b.Home; if (party < 2.5f) p *= 1f + 0.22f * Mathf.Exp(-party * 1.6f) * Mathf.Max(0f, Mathf.Sin(party * 9f - b.Home.y * 1.1f - b.Home.x * 0.6f)) * Mathf.Min(1f, party * 6f);
                b.At.localPosition = turns ? q * p : p; b.At.localRotation = turns ? q : Quaternion.identity;
            }
        }

        // ───────────────────────────── Games ─────────────────────────────

        void Climb(int n) { rung = n; free = 0; Fresh(3); if (ladder == null) { if (!atlas.Done) return; ladder = Ladder.Make(atlas, seed); } cube.Do(ladder[n].Start); target = ladder[n].Target; Paint(); }
        void Mess(int s, bool quick) { Fresh(size); var r = new System.Random(s); int last = -1; for (int i = 0; i < (size == 2 ? 14 : 10 * size - 4); i++) { int a = r.Next(3); if (a == last) a = (a + 1) % 3; last = a; int layer = size == 3 ? r.Next(2) * 2 : r.Next(size); var t = new Turn(a, layer, 1 + r.Next(3)); if (quick) cube.Do(t); else jobs.Enqueue(new Job { Turn = t, Time = 0.045f }); } Paint(); }

        /// <summary> What is missing, for the solvers: the way from here to the picture </summary>
        Pieces Missing(out int[] where) => target.Inverse() * new Pieces(cube.Upright(out where));

        void After(bool counts)
        {
            Paint(); if (!counts || won) return; bool home = size == 3 && free == 0 ? Missing(out _).Solved : cube.Solved; if (!home) return; won = true; timing = false; party = 0f; sounds.Play("won", 0.9f); if (free != 0 || ladder == null) return; if (helped) return; int s = Ladder.Stars(ladder[rung], moves); stars[rung] = Mathf.Max(stars[rung], s); if (best[rung] == 0 || moves < best[rung]) best[rung] = moves;
        }

        // ───────────────────────────── Those who know the way ─────────────────────────────

        List<Step> plan = new List<Step>(); int at; int[] places; bool paused, helped, short_; Machine searching; float searched; int racing; readonly List<int> people = new List<int>(), machines = new List<int>(); Machine racer; Pieces raced;

        void Forget() { plan.Clear(); at = 0; searching = null; paused = false; helped = false; }
        void Drop() { if (plan.Count > 0 || searching != null) { bool h = helped; Forget(); helped = h; jobs.Clear(); } }

        void Ask(bool shortest)
        {
            if (size != 3 || !atlas.Done || busy || jobs.Count > 0) return; bool h = helped; Forget(); helped = h; short_ = shortest; var p = Missing(out places); if (p.Solved) return; if (shortest) { searching = new Machine(atlas, p); searched = 0f; } else plan = Person.Solve(p); }

        void Search(float ms)
        {
            var w = Stopwatch.StartNew(); while (w.Elapsed.TotalMilliseconds < ms && !searching.Run(20000)) { } searched += ms / 1000f; if (searching.Best == null || !searching.Finished && searched < 1.6f) return; plan = new List<Step> { new Step { Stage = 0, What = searching.Finished && searching.AtLeast >= searching.Best.Length ? "The shortest way there is" : $"None has fewer than {searching.AtLeast}, that is sure", Moves = searching.Best } }; searching = null;
        }

        Turn Real(int m) => Cube.Face(3, places[m / 3] * 3 + m % 3);
        void Now(int m) { cube.Do(Real(m)); moves++; Paint(); }
        int PlanLength => plan.Sum(s => s.Moves.Length);
        int Planned(int i, out int step) { step = 0; foreach (var s in plan) { if (i < s.Moves.Length) return s.Moves[i]; i -= s.Moves.Length; step++; } return -1; }

        void Think()
        {
            if (learning != null) { var w = Stopwatch.StartNew(); while (w.ElapsedMilliseconds < 9) if (!learning.MoveNext()) { learning = null; if (free == 0 && ladder == null) Climb(rung); break; } return; }
            if (searching != null) Search(7f);
            if (plan.Count > 0 && !paused && !busy && jobs.Count == 0) { int m = Planned(at, out _); if (m < 0) { bool h = helped; Forget(); helped = h; } else { helped = true; at++; jobs.Enqueue(new Job { Turn = Real(m), Time = short_ ? 0.32f : 0.2f, Counts = true }); } }
            if (racing > 0)
            {
                if (racer == null) { raced = Pieces.Of(Ladder.Lost(5000 + racing)); racer = new Machine(atlas, raced); people.Add(Person.Solve(raced).Sum(s => s.Moves.Length)); }
                var w = Stopwatch.StartNew(); while (w.ElapsedMilliseconds < 7 && racer != null) { racer.Run(30000); if (racer.Best != null && racer.Looked >= 600000) { machines.Add(racer.Best.Length); racer = null; racing--; } }
            }
        }

        // ───────────────────────────── Hands ─────────────────────────────

        bool held, chosen, orbiting; int heldFace; Vector3 heldAt; Vector2 heldFrom, along; float perPixel, flick, lastAngle;

        bool Hit(Vector2 mouse, out int face, out Vector3 at)
        {
            var ray = cam.ScreenPointToRay(mouse); face = -1; at = default; float best = 1e9f, h = Big * 0.5f + 0.02f;
            for (int f = 0; f < 6; f++) { var n = Normal(f); float d = Vector3.Dot(ray.direction, n); if (d >= -1e-4f) continue; float t = (h - Vector3.Dot(ray.origin, n)) / d; var p = ray.GetPoint(t); int a = f >> 1; if (t < best && Mathf.Abs(p[(a + 1) % 3]) <= h && Mathf.Abs(p[(a + 2) % 3]) <= h) { best = t; face = f; at = p; } }
            return face >= 0;
        }

        void Mouse()
        {
            var m = LabInput.MousePosition; bool free = !LabInput.MouseOverPanel && m.x > PanelGUI.LeftInset;
            if (LabInput.LeftDown && free && !held) { if (!busy && jobs.Count == 0 && Hit(m, out heldFace, out heldAt)) { Drop(); held = true; chosen = false; heldFrom = m; } else if (!Hit(m, out _, out _)) orbiting = true; } if (LabInput.RightDown && free) orbiting = true;
            if (orbiting) { var d = LabInput.MouseDelta * 0.32f; yawTo += d.x; pitchTo = Mathf.Clamp(pitchTo - d.y, -78f, 78f); if (!LabInput.LeftHeld && !LabInput.RightHeld) orbiting = false; }
            if (!held) return; var drag = m - heldFrom;
            if (!chosen && drag.magnitude > 9f * OverlayScale.Current)
            {
                // The way of the finger that a sticker could follow decides the layer
                float score = 0f; for (int k = 1; k <= 2; k++) { var t = Vector3.zero; t[((heldFace >> 1) + k) % 3] = 1f; Vector2 s = cam.WorldToScreenPoint(heldAt + t * 0.5f) - cam.WorldToScreenPoint(heldAt - t * 0.5f); float v = Mathf.Abs(Vector2.Dot(drag.normalized, s.normalized)); if (v <= score) continue; score = v; var w = Vector3.Cross(Normal(heldFace), t); int a = Mathf.Abs(w.x) > 0.5f ? 0 : Mathf.Abs(w.y) > 0.5f ? 1 : 2; along = s.normalized; perPixel = Mathf.Sign(w[a]) / s.magnitude * 62f; turning = new Turn(a, Mathf.Clamp((int)((heldAt[a] / Big + 0.5f) * size), 0, size - 1), 1); }
                chosen = true; flick = lastAngle = 0f;
            }
            if (chosen) { angle = Vector2.Dot(drag, along) * perPixel; flick = Mathf.Lerp(flick, (angle - lastAngle) / Mathf.Max(Time.deltaTime, 1e-3f), 0.35f); lastAngle = angle; Bend(); }
            if (LabInput.LeftHeld) return; held = false; if (!chosen) return; int q = Mathf.RoundToInt((angle + Mathf.Clamp(flick * 0.09f, -50f, 50f)) / 90f); goal = q * 90f; busy = true; speed = 620f; job = new Job { Turn = new Turn(turning.Axis, turning.Layer, q), Counts = true };
        }

        void Keys()
        {
            int turn = LabInput.Shift ? 3 : 1; var look = Quaternion.Euler(0f, yawTo, 0f) * Vector3.forward; int back = Mathf.Abs(look.x) > Mathf.Abs(look.z) ? (look.x > 0f ? 0 : 1) : look.z > 0f ? 4 : 5, right = back == 4 ? 0 : back == 0 ? 5 : back == 5 ? 1 : 4;
            void Face(Key k, int f) { if (!LabInput.KeyDown(k)) return; Drop(); jobs.Enqueue(new Job { Turn = Cube.Face(size, f * 3 + turn - 1), Time = 0.13f, Counts = true }); } Face(Key.U, 2); Face(Key.D, 3); Face(Key.R, right); Face(Key.L, right ^ 1); Face(Key.F, back ^ 1); Face(Key.B, back);
            if (LabInput.KeyDown(Key.Z)) Undo(); if (LabInput.KeyDown(Key.Y)) Redo(); if (LabInput.KeyDown(Key.M)) mirrors = !mirrors; if (LabInput.KeyDown(Key.Enter)) Again(); if (LabInput.KeyDown(Key.N)) Next(); if (LabInput.KeyDown(Key.Space) && plan.Count > 0) paused = !paused;
            if (LabInput.KeyHeld(Key.LeftArrow)) yawTo += 120f * Time.deltaTime; if (LabInput.KeyHeld(Key.RightArrow)) yawTo -= 120f * Time.deltaTime; if (LabInput.KeyHeld(Key.UpArrow)) pitchTo = Mathf.Min(78f, pitchTo + 90f * Time.deltaTime); if (LabInput.KeyHeld(Key.DownArrow)) pitchTo = Mathf.Max(-78f, pitchTo - 90f * Time.deltaTime);
        }

        void Undo() { if (busy || jobs.Count > 0 || done.Count == 0) return; Drop(); jobs.Enqueue(new Job { Turn = done.Peek().Back, Time = 0.13f, Undone = true }); }
        void Redo() { if (busy || jobs.Count > 0 || undone.Count == 0) return; Drop(); jobs.Enqueue(new Job { Turn = undone.Peek(), Time = 0.13f, Redone = true, Counts = true }); }
        void Again() { if (free > 0) Mess(Environment.TickCount, false); else Climb(rung); }
        void Next() { if (free == 0) Climb((rung + 1) % 12); else Again(); }

        /// <summary> A layer in the middle is two turns of faces: the two on its sides, the other way </summary>
        int Cost(Turn t) => t.Layer > 0 && t.Layer < size - 1 ? 2 : 1;

        void Move(float dt)
        {
            if (!busy && !held && jobs.Count > 0) { job = jobs.Dequeue(); turning = job.Turn; goal = turning.Quarters == 3 ? -90f : turning.Quarters * 90f; angle = 0f; speed = Mathf.Abs(goal) / Mathf.Max(0.01f, job.Time * (turning.Quarters == 2 ? 1.5f : 1f)); busy = true; }
            if (!busy) return; float left = Mathf.Abs(goal - angle); angle = Mathf.MoveTowards(angle, goal, dt * speed * Mathf.Lerp(0.55f, 1.25f, Mathf.Clamp01(left / 60f)));
            if (Mathf.Abs(goal - angle) < 0.01f)
            {
                busy = false; angle = 0f; var t = job.Turn; if (t.Quarters != 0) { cube.Do(t); sounds.Play("turn", 0.55f + 0.2f * UnityEngine.Random.value); if (job.Undone) { undone.Push(done.Pop()); moves -= Cost(t); } else if (job.Counts) { if (job.Redone) undone.Pop(); else undone.Clear(); done.Push(t); moves += Cost(t); if (!won) timing = true; } After(job.Counts); }
            }
            Bend();
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f); clock += dt; Think(); Keys(); Mouse(); if (!still) Move(dt); if (timing) time += dt; if (party < 2.5f) { party += dt; Bend(); }
            float k = 1f - Mathf.Exp(-dt * 12f); yaw = Mathf.Lerp(yaw, yawTo, k); pitch = Mathf.Lerp(pitch, pitchTo, k); var rot = Quaternion.Euler(pitch, yaw, 0f); float wide = PanelGUI.FreeScreenFraction * Screen.width / Screen.height; float far = 13.5f * Mathf.Max(1f, 1.12f / Mathf.Max(0.3f, wide)) * (mirrors ? 1.12f : 0.9f);
            cam.transform.SetPositionAndRotation(rot * Vector3.back * far - rot * Vector3.up * 0.35f, rot); cam.ResetProjectionMatrix(); var m = cam.projectionMatrix; m.m02 += -(PanelGUI.LeftInset - PanelGUI.ScreenWidth) / Screen.width; cam.projectionMatrix = m;
            for (int i = 0; i < mirror.Count; i++) { int f = mirror[i].Index / (size * size); mirror[i].Look.enabled = mirrors && Vector3.Dot(cam.transform.position - Normal(f) * (Big * 0.5f), Normal(f)) < 0f; }
        }

        // ───────────────────────────── What is written ─────────────────────────────

        void OnGUI()
        {
            float k = OverlayScale.Current; GUI.skin = LabSkin.Get(k); float cx = (Screen.width + PanelGUI.LeftInset - PanelGUI.ScreenWidth) * 0.5f; bool climbing = free == 0;
            void Line(string s, float y, float big, Color c, FontStyle style = FontStyle.Bold) => GUI.Label(new Rect(cx - 320f * k, y * k, 640f * k, big * 1.6f * k), s, LabSkin.Label(big, k, style, c, TextAnchor.UpperCenter));
            if (!atlas.Done) Line($"The solvers are learning the cube… {atlas.Progress * 100f:0} %", 22f, 15f, LabSkin.MutedText);
            else if (climbing && ladder != null)
            {
                var r = ladder[rung]; Line($"{rung + 1} · {r.Name}", 18f, 26f, Color.white); Line(r.Says, 54f, 14f, LabSkin.MutedText, FontStyle.Normal);
                if (won) { int s = helped ? 0 : Ladder.Stars(r, moves); Line(helped ? "Solved, with help" : $"{moves} moves", 84f, 20f, Color.white); if (!helped) for (int i = 0; i < 3; i++) LabSkin.DrawRounded(new Rect(cx + ((i - 1) * 30f - 9f) * k, 118f * k, 18f * k, 18f * k), 9f * k, i < s ? Star : Dim); } else Line($"{moves} of {r.Par} moves", 82f, 18f, moves > r.Par ? new Color(1f, 0.6f, 0.45f) : Star);
                if (r.Goal.Length > 0) { var g = new Cube(3); g.Do(r.Goal); float s = 11f * k, x = PanelGUI.LeftInset + 24f * k, y = Screen.height - 9f * s - 96f * k; GUI.Label(new Rect(x, y - 26f * k, 200f * k, 22f * k), "The picture", LabSkin.Label(13f, k, FontStyle.Bold, LabSkin.MutedText)); Net(g, x, y, s); }
            }
            else if (!climbing) { Line($"{size} × {size} × {size}", 18f, 26f, Color.white); Line($"{moves} moves  ·  {(int)time / 60}:{time % 60f:00.0}{(won ? helped ? "  ·  solved, with help" : "  ·  solved" : "")}", 54f, 16f, won ? Star : LabSkin.MutedText); }
            Way(cx, k); Panel(climbing);
        }

        void Net(Cube c, float x, float y, float s)
        {
            // Unfolded: up, then left front right back, then down
            void Face(int f, int col, int row, Func<int, int, (int, int, int)> cell) { for (int j = 0; j < 3; j++) for (int i = 0; i < 3; i++) { var (a, b, d) = cell(i, j); LabSkin.DrawRounded(new Rect(x + (col * 3 + i) * s + col * 2f, y + (row * 3 + j) * s + row * 2f, s - 1.5f, s - 1.5f), 2f, Inks[c.Stickers[Cube.Index(3, f, a, b, d)]]); } }
            Face(2, 1, 0, (i, j) => (i, 2, 2 - j)); Face(1, 0, 1, (i, j) => (0, 2 - j, 2 - i)); Face(5, 1, 1, (i, j) => (i, 2 - j, 0)); Face(0, 2, 1, (i, j) => (2, 2 - j, i)); Face(4, 3, 1, (i, j) => (2 - i, 2 - j, 2)); Face(3, 1, 2, (i, j) => (i, 0, j));
        }

        /// <summary> The moves to come, as the colour of the middle of the face to turn </summary>
        void Way(float cx, float k)
        {
            float y = Screen.height - 92f * k; if (searching != null) { Box(cx, y, 330f * k, 34f * k, searching.Best == null ? "Looking for a way…" : $"Found one of {searching.Best.Length}. Looking for less…", k); return; }
            if (plan.Count == 0) return; int total = PlanLength; Planned(Mathf.Min(at, total - 1), out int step); var now = plan[step]; string what = short_ ? now.What : $"{Person.Stages[now.Stage]}: {now.What.ToLowerInvariant()}"; Box(cx, y - 42f * k, 640f * k, 32f * k, $"{what}  ({at} of {total})", k);
            const int Show = 11; float s = 38f * k; int from = Mathf.Max(0, at - 3); for (int i = 0; i < Show && from + i < total; i++) { int n = from + i, m = Planned(n, out int st); var c = Inks[m / 3]; bool past = n < at; c.a = past ? 0.28f : 1f; var r = new Rect(cx + (i - Show * 0.5f) * s, y, s - 5f * k, s - 5f * k); if (n == at) LabSkin.DrawRounded(new Rect(r.x - 3f * k, r.y - 3f * k, r.width + 6f * k, r.height + 6f * k), 9f * k, Color.white); LabSkin.DrawRounded(r, 7f * k, c); GUI.Label(r, m % 3 == 0 ? "+" : m % 3 == 1 ? "2" : "–", LabSkin.Label(19f, k, FontStyle.Bold, new Color(0f, 0f, 0f, past ? 0.4f : 0.8f), TextAnchor.MiddleCenter)); }
        }

        static void Box(float cx, float y, float w, float h, string text, float k) { var r = new Rect(cx - w * 0.5f, y, w, h); LabSkin.DrawRounded(r, 9f * k, new Color(0.05f, 0.06f, 0.09f, 0.8f)); GUI.Label(r, text, LabSkin.Label(14f, k, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter)); }

        void Panel(bool climbing)
        {
            PanelGUI.Begin(); PanelGUI.Title("Quarter turn", climbing ? $"{stars.Sum()} of 36 stars" : "Free cube"); int mode = PanelGUI.Toolbar(climbing ? 0 : 1, new[] { "Ladder", "Free" }); if (mode == 1 && climbing) { free = 3; Fresh(3); } else if (mode == 0 && !climbing) Climb(rung);
            if (climbing)
            {
                var area = PanelGUI.Reserve(104f); float w = area.width / 6f, h = area.height / 2f; float k = PanelGUI.Scale;
                for (int i = 0; i < 12; i++) { var r = new Rect(area.x + i % 6 * w, area.y + i / 6 * h, w - 5f * k, h - 5f * k); LabSkin.DrawRounded(r, 7f * k, i == rung ? new Color(0.16f, 0.36f, 0.46f) : new Color(1f, 1f, 1f, 0.07f)); GUI.Label(new Rect(r.x, r.y + 3f * k, r.width, r.height * 0.55f), (i + 1).ToString(), LabSkin.Label(15f, k, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter)); for (int s = 0; s < 3; s++) LabSkin.DrawRounded(new Rect(r.center.x + (s - 1) * 11f * k - 3.5f * k, r.yMax - 14f * k, 7f * k, 7f * k), 3.5f * k, s < stars[i] ? Star : Dim); if (GUI.Button(r, GUIContent.none, GUIStyle.none)) Climb(i); }
                if (won && rung < 11) { if (PanelGUI.Button("Next one (N)")) Next(); } else if (PanelGUI.Button("Start again (Enter)")) Again(); if (best[rung] > 0) PanelGUI.Value("Your best here", $"{best[rung]} moves");
            }
            else { int n = PanelGUI.IntSlider("Layers", size, 2, 5); if (n != size) { free = n; Fresh(n); } if (PanelGUI.Button("Mix it (Enter)")) Again(); }
            GUILayout.BeginHorizontal(); GUI.enabled = done.Count > 0; if (PanelGUI.Button("Undo (Z)")) Undo(); GUI.enabled = undone.Count > 0; if (PanelGUI.Button("Redo (Y)")) Redo(); GUI.enabled = true; GUILayout.EndHorizontal(); mirrors = PanelGUI.Toggle("Show the hidden faces (M)", mirrors);
            PanelGUI.Header("Ask for the way"); if (size != 3) PanelGUI.Muted("Both only know the cube of three."); else
            {
                GUI.enabled = atlas.Done && target.Solved; if (PanelGUI.Button("As people do it, layer by layer")) Ask(false); GUI.enabled = atlas.Done; if (PanelGUI.Button("The shortest it can find")) Ask(true); if (plan.Count > 0 && PanelGUI.Button(paused ? "Go on (Space)" : "Stop (Space)")) paused = !paused; GUI.enabled = true;
                PanelGUI.Header("A hundred lost cubes"); if (racing == 0 && people.Count == 0) { if (atlas.Done && PanelGUI.Button("Let both of them solve them")) racing = 100; } else { Bars(PanelGUI.Reserve(92f)); PanelGUI.Value("People's way", $"{people.Average():0.0} moves"); if (machines.Count > 0) PanelGUI.Value("Machine", $"{machines.Average():0.0} moves, {machines.Max()} at most", LabSkin.Accent); }
            }
            PanelGUI.End();
        }

        void Bars(Rect r)
        {
            LabSkin.DrawRounded(r, 6f * PanelGUI.Scale, new Color(1f, 1f, 1f, 0.05f)); const int Slots = 45; void Draw(List<int> l, Color c) { var n = new int[Slots]; foreach (int v in l) n[Mathf.Min(v / 3, Slots - 1)]++; int top = Mathf.Max(1, n.Max()); for (int i = 0; i < Slots; i++) if (n[i] > 0) { float h = (r.height - 26f * PanelGUI.Scale) * n[i] / top; GUI.color = c; GUI.DrawTexture(new Rect(r.x + r.width * i / Slots, r.yMax - 18f * PanelGUI.Scale - h, r.width / Slots - 1f, h), Texture2D.whiteTexture); GUI.color = Color.white; } }
            Draw(people, new Color(0.85f, 0.87f, 0.92f, 0.8f)); Draw(machines, LabSkin.Accent); for (int v = 0; v <= 120; v += 30) GUI.Label(new Rect(r.x + r.width * v / (3f * Slots) - 2f, r.yMax - 18f * PanelGUI.Scale, 50f * PanelGUI.Scale, 18f * PanelGUI.Scale), v.ToString(), LabSkin.Label(11f, PanelGUI.Scale, FontStyle.Normal, LabSkin.MutedText));
        }
    }
}
