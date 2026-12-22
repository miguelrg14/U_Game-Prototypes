// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Prototypes.Shared;

namespace Prototypes.FiveFirsts
{
    /// <summary> Five things nobody has done, one body at a time to do them with, and an island that goes on changing by itself </summary>
    [DemoScene("FF_FiveFirsts")]
    public class FiveFirstsDemo : MonoBehaviour
    {
        static readonly string[] Labels = { "Size", "Length", "Girth", "Neck", "Pairs of legs", "Legs", "Jaw", "Horns", "Tail fin", "Eyes", "Thorns", "Colour", "Tint", "Pattern" };
        static readonly string[] Short = { "Crown fruit", "The islet", "The flit", "Old tusker", "Night flower" };
        static readonly string[] Wants = { "reach", "swimming", "speed", "strength", "sight" };

        sealed class Seen { public Creature Look; public float Face; public int Id; public bool Used; }

        Game game;
        Pilot pilot;
        Camera cam;
        Synth sounds;
        Limbs limbs;
        ShapeBatch glass;
        Mesh ground, flora;
        Material flesh, shadow, land;
        MaterialPropertyBlock plants;
        List<(Vector3 at, float r, Color color, Plant of)> fruits;
        readonly Dictionary<int, Seen> seen = new Dictionary<int, Seen>();
        readonly List<int> gone = new List<int>();
        readonly List<Vector3> points = new List<Vector3>();
        readonly ChartSeries reach = new ChartSeries(new Color(1f, 0.72f, 0.3f)), speed = new ChartSeries(new Color(0.4f, 0.85f, 1f)), sight = new ChartSeries(new Color(0.7f, 1f, 0.5f));
        readonly List<ChartSeries> charts = new List<ChartSeries>();
        Seen mine, flit, tusker;
        Genes dream;
        float clock, pace = 1f, yaw = 0f, tilt = 24f, zoom = 9f, charted, editing, stepped, chew, morph;
        bool autopilot, edit, wasWet;
        int seed = 1, done, falls, handle = -1, built;
        Vector3 look;
        float fine = 0.055f;

        // The same start on three islands, a little in each frame
        Island[] lab;
        int labSteps;
        const int LabSteps = 20 * 1200;
        static readonly string[] LabNames = { "All food low", "All food high", "Hunters about" };

        void Awake()
        {
            cam = Camera.main;
            if (cam != null)
            {
                cam.orthographic = false; cam.fieldOfView = 45f; cam.nearClipPlane = 0.1f; cam.farClipPlane = 500f; cam.clearFlags = CameraClearFlags.SolidColor;
                if (cam.GetComponent<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();
            }
            Material Load(string name) => new Material(Resources.Load<Shader>(name)) { hideFlags = HideFlags.HideAndDontSave };
            flesh = Load("FiveFirsts-Flesh"); shadow = Load("FiveFirsts-Shadow"); land = Load("FiveFirsts-Ground");
            plants = new MaterialPropertyBlock();
            plants.SetVector("_Kind", new Vector4(2f, 0f, 0f, 0f));
            limbs = new Limbs();
            glass = new ShapeBatch { Front = true };
            sounds = Sounds.Create(gameObject);
            ground = new Mesh { vertices = new[] { new Vector3(-600f, 0f, -600f), new Vector3(-600f, 0f, 600f), new Vector3(600f, 0f, 600f), new Vector3(600f, 0f, -600f) }, triangles = new[] { 0, 1, 2, 0, 2, 3 } };
            charts.Add(reach); charts.Add(speed); charts.Add(sight);
            if (Application.platform == RuntimePlatform.WebGLPlayer) fine = 0.075f;

            // -ffSeed N, -ffTicks T (played by itself), -ffWild T (only the island), -ffEdit, -ffBody N (a dream for the first N), -ffHour H, -ffYaw, -ffTilt, -ffZoom, -ffLab: for pictures
            var args = Environment.GetCommandLineArgs();
            int Number(string flag, int other) { int at = Array.IndexOf(args, flag); return at >= 0 && at + 1 < args.Length && int.TryParse(args[at + 1], out int n) ? n : other; }
            seed = Number("-ffSeed", 1);
            Enter();
            for (int k = Number("-ffWild", 0); k > 0; k--) { game.Island.Step(); game.Me.Health = 9f; if (k % 100 == 0) Chart(); }
            int ticks = Number("-ffTicks", 0);
            if (ticks > 0) { autopilot = true; pilot = new Pilot(game, seed); }
            for (int k = 0; k < ticks && !game.Won; k++) { var (x, y, use) = pilot.Act(); game.Step(x, y, use); if (k % 100 == 0) Chart(); }
            int body = Number("-ffBody", -1);
            if (body >= 0) { game.Eaten = 99f; if (body > 2) for (int k = 0; k < 3; k++) game.Done[k] = true; game.Become(Dreamer.Dream((First)body, game.Matter, 3)); game.Me.Face = 0f; }
            Remake();
            int hour = Number("-ffHour", -1);
            if (hour >= 0) { game.Island.Time = Mathf.Ceil(game.Island.Time / Island.DayLength) * Island.DayLength + hour / 24f * Island.DayLength; pace = 0f; }
            edit = Array.IndexOf(args, "-ffEdit") >= 0;
            if (Array.IndexOf(args, "-ffLab") >= 0) StartLab();
            yaw = Number("-ffYaw", 0); tilt = Number("-ffTilt", 24); zoom = Number("-ffZoom", 9);
            look = At(game.Me);
            done = game.Count; falls = game.Falls;
        }

        void OnDestroy()
        {
            foreach (var s in seen.Values) if (s.Look.Mesh != null) Destroy(s.Look.Mesh);
            foreach (var s in new[] { mine, flit, tusker }) if (s?.Look.Mesh != null) Destroy(s.Look.Mesh);
            limbs?.Dispose(); glass?.Dispose(); sounds?.Dispose();
            Destroy(ground); Destroy(flora); Destroy(flesh); Destroy(shadow); Destroy(land);
        }

        void Enter()
        {
            game = new Game(seed);
            pilot = new Pilot(game, seed);
            foreach (var s in seen.Values) if (s.Look.Mesh != null) Destroy(s.Look.Mesh);
            seen.Clear();
            if (flora != null) Destroy(flora);
            flora = Flora.Make(game, out fruits);
            Remake();
            Seen Once(Beast b, float cell) { var s = new Seen { Look = new Creature(b.Genes), Face = b.Face }; s.Look.Build(cell); return s; }
            if (flit == null) { flit = Once(game.Flit, 0.06f); tusker = Once(game.Tusker, 0.05f); }
            foreach (var c in charts) c.Clear();
            charted = 0f; done = falls = 0; edit = false; dream = null;
            look = At(game.Me);
        }

        /// <summary> The skin of mine again, on the mesh it had </summary>
        void Remake()
        {
            var old = mine?.Look.Mesh;
            mine = new Seen { Look = new Creature(game.Me.Genes) { Mesh = old }, Face = game.Me.Face };
            mine.Look.Build(fine);
        }

        static Vector3 At(Beast b) => new Vector3(b.X, 0f, b.Y);

        // ───────────────────────────── Update ─────────────────────────────

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (LabInput.KeyDown(Key.P)) { autopilot = !autopilot; pilot = new Pilot(game, seed); edit = false; }
            if (LabInput.KeyDown(Key.N)) { seed++; Enter(); }
            if (LabInput.KeyDown(Key.Tab) || LabInput.KeyDown(Key.C)) Edit(!edit);
            if (edit && !game.AtNest) edit = false;
            editing = Mathf.MoveTowards(editing, edit ? 1f : 0f, dt * 2.5f);
            if (!LabInput.MouseOverPanel)
            {
                if (LabInput.RightHeld) { yaw += LabInput.MouseDelta.x * 0.25f; tilt = Mathf.Clamp(tilt - LabInput.MouseDelta.y * 0.2f, 4f, 80f); }
                zoom = Mathf.Clamp(zoom * Mathf.Pow(0.9f, LabInput.Scroll), 3f, 70f);
            }
            if (edit) { Handles(); Morph(dt); }
            else
                for (clock += dt * pace * (LabInput.KeyHeld(Key.T) ? 5f : 1f); clock >= Island.Dt; clock -= Island.Dt) Advance();
            if (lab != null && labSteps < LabSteps)
                for (int k = 0; k < 120 && labSteps < LabSteps; k++, labSteps++) foreach (var i in lab) i.Step();
        }

        void Advance()
        {
            float x, y; bool use;
            var before = game.Me.Genes.Cost;
            int changes = game.Changes;
            if (autopilot && !game.Won) (x, y, use) = pilot.Act();
            else
            {
                float Axis(Key a, Key b, Key c, Key d) => (LabInput.KeyHeld(a) || LabInput.KeyHeld(b) ? 1f : 0f) - (LabInput.KeyHeld(c) || LabInput.KeyHeld(d) ? 1f : 0f);
                float side = Axis(Key.D, Key.RightArrow, Key.A, Key.LeftArrow), ahead = Axis(Key.W, Key.UpArrow, Key.S, Key.DownArrow), a = yaw * Mathf.Deg2Rad;
                x = side * Mathf.Cos(a) + ahead * Mathf.Sin(a); y = ahead * Mathf.Cos(a) - side * Mathf.Sin(a);
                float l = Mathf.Sqrt(x * x + y * y);
                if (l > 1f) { x /= l; y /= l; }
                use = LabInput.KeyHeld(Key.Space) || LabInput.KeyHeld(Key.E);
            }
            game.Step(x, y, use);
            if (game.Changes != changes) { Remake(); sounds.Play("change", 0.6f); }
            if (game.Count != done) { done = game.Count; sounds.Play("first", 0.8f); }
            if (game.Falls != falls) { falls = game.Falls; sounds.Play("fall", 0.6f); }
            if (game.Me.Wet != wasWet) { wasWet = game.Me.Wet; sounds.Play("splash", 0.5f); }
            if (!game.Me.Wet && game.Me.Walked - stepped > game.Me.Genes.LegLength * 1.1f) { stepped = game.Me.Walked; sounds.Play("step", 0.25f, 0f, UnityEngine.Random.Range(0.85f, 1.15f)); }
            if (use && game.Me.Eating > 0.9f && (chew += Island.Dt) > 0.3f) { chew = 0f; sounds.Play(game.Near != null ? "bite" : "eat", 0.45f, 0f, UnityEngine.Random.Range(0.85f, 1.2f)); }
            if ((charted += Island.Dt) > 5f) { charted = 0f; Chart(); }
        }

        void Chart()
        {
            var i = game.Island;
            if (i.Mean(g => 1f) == 0f) return;
            reach.Add(i.Time, i.Mean(g => g.Reach)); speed.Add(i.Time, i.Mean(g => g.Speed)); sight.Add(i.Time, i.Mean(g => g.Sight) / 3f);
        }

        void Edit(bool on)
        {
            if (on && !game.AtNest) { game.Say("Bodies are changed at the nest"); return; }
            edit = on; dream = null; handle = -1;
            autopilot = false;
            if (on) game.Me.Speed = 0f;
        }

        /// <summary> A dream is not put on at once: the body goes to it little by little </summary>
        void Morph(float dt)
        {
            if (dream == null || (morph += dt) < 0.05f) return;
            morph = 0f;
            var g = game.Me.Genes;
            float far = 0f;
            for (int k = 0; k < Genes.Count; k++) { float d = dream.G[k] - g.G[k]; far = Mathf.Max(far, Mathf.Abs(d)); g.G[k] += Mathf.Abs(d) < 0.02f ? d : d * 0.22f; }
            g.Work();
            game.Me.Health = g.Health;
            if (far < 0.01f) { dream = null; game.Changes++; }
            Remake();
        }

        // What can be taken hold of: where it is on the body, which gene, and how much of it a metre is
        static readonly Gene[] Held = { Gene.Neck, Gene.LegLength, Gene.Girth, Gene.Length, Gene.Tail, Gene.Horns, Gene.Size };
        static readonly string[] HeldNames = { "Neck", "Legs", "Girth", "Length", "Fin", "Horns", "Size" };

        Vector3 Hold(int k)
        {
            var l = mine.Look;
            float s = game.Me.Genes.Scale, leg = game.Me.Genes.LegLength;
            Vector3 p = k switch
            {
                0 => l.HeadAt + new Vector3(0f, 0f, s * 0.42f), 1 => new Vector3(0f, -leg + 0.05f, l.Half * 0.55f), 2 => new Vector3(0f, -s * (0.19f + 0.2f * game.Me.Genes[Gene.Girth]) * 1.1f, 0f),
                3 => new Vector3(0f, 0.05f, -l.Half), 4 => new Vector3(0f, s * 0.5f * game.Me.Genes[Gene.Tail] + 0.2f, -l.Half - s * 0.75f), 5 => l.HeadAt + new Vector3(0f, s * (0.45f + 0.5f * game.Me.Genes[Gene.Horns]), s * 0.15f), _ => new Vector3(0f, s * 0.75f, -l.Half * 0.2f),
            };
            return Matrix4x4.TRS(At(game.Me) + Vector3.up * leg, Quaternion.Euler(0f, 90f - game.Me.Face * Mathf.Rad2Deg, 0f), Vector3.one).MultiplyPoint3x4(p);
        }

        void Handles()
        {
            if (editing < 1f) return;
            Vector2 mouse = LabInput.MousePosition;
            if (LabInput.LeftDown && !LabInput.MouseOverPanel)
            {
                float best = 34f * OverlayScale.Current;
                for (int k = 0; k < Held.Length; k++) { float d = ((Vector2)cam.WorldToScreenPoint(Hold(k)) - mouse).magnitude; if (d < best) { best = d; handle = k; } }
                if (handle >= 0) dream = null;
            }
            if (!LabInput.LeftHeld) { if (handle >= 0) game.Changes++; handle = -1; }
            if (handle < 0) return;
            Vector2 move = LabInput.MouseDelta;
            if (move == Vector2.zero) return;
            // Seen from its side, with the head to the right
            float unit = 420f * OverlayScale.Current, by = handle == 1 || handle == 2 ? -move.y : handle == 3 || handle == 4 ? -move.x + (handle == 4 ? move.y : 0f) : move.y;
            Change(Held[handle], game.Me.Genes[Held[handle]] + by / unit);
        }

        void Change(Gene g, float to) { if (game.Set(g, to)) Remake(); }

        // ───────────────────────────── Drawing ─────────────────────────────

        void LateUpdate()
        {
            if (cam == null) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f), moving = edit ? dt : dt * Mathf.Min(3f, pace);
            var me = game.Me;
            float s = me.Genes.Scale, e = Mathf.SmoothStep(0f, 1f, editing);
            look = Vector3.Lerp(look, At(me), 1f - Mathf.Exp(-dt * 8f));
            var turn = Quaternion.Euler(Mathf.Lerp(tilt, 9f, e), Mathf.LerpAngle(yaw, -me.Face * Mathf.Rad2Deg, e), 0f);
            var eye = look + Vector3.up * Mathf.Lerp(s * 1.1f + zoom * 0.04f, me.Genes.Reach * 0.5f + 0.1f, e);
            cam.transform.SetPositionAndRotation(eye - turn * Vector3.forward * Mathf.Lerp(zoom, 2.6f + me.Genes.Reach * 1.1f + s, e), turn);
            if (cam.transform.position.y < 0.3f) cam.transform.position = new Vector3(cam.transform.position.x, 0.3f, cam.transform.position.z);
            cam.ResetProjectionMatrix();
            var m = cam.projectionMatrix;
            m.m02 -= (PanelGUI.LeftInset - PanelGUI.ScreenWidth) / Screen.width;
            cam.projectionMatrix = m;
            Light();

            limbs.Clear();
            Graphics.RenderMesh(new RenderParams(land) { worldBounds = new Bounds(Vector3.zero, Vector3.one * 1200f) }, ground, 0, Matrix4x4.identity);
            var all = new Bounds(Vector3.zero, Vector3.one * 200f);
            Graphics.RenderMesh(new RenderParams(flesh) { matProps = plants, worldBounds = all }, flora, 0, Matrix4x4.identity);
            Graphics.RenderMesh(new RenderParams(shadow) { matProps = plants, worldBounds = all }, flora, 0, Matrix4x4.identity);
            foreach (var f in fruits)
                if (f.of.Food > 0.12f && Near(f.at, 2f, f.of.Great ? 90f : 34f) && !Hides(f.at)) limbs.Ball(f.at, f.r * Mathf.Sqrt(f.of.Food), f.color, f.of.Great ? 0.35f + 0.15f * Mathf.Sin(Time.time * 2f) : 0f);

            Draw(me, mine, moving, true);
            if (!game.Done[(int)First.Flit]) Draw(game.Flit, flit, moving, true);
            if (!game.Tusker.Dead) Draw(game.Tusker, tusker, moving, true);
            Wild(moving);
            if (game.Blooming)
            {
                var at = new Vector3(game.FlowerX, 0f, game.FlowerY);
                limbs.Add(at, 0.05f, at + Vector3.up * 0.7f, 0.03f, new Color(0.3f, 0.5f, 0.4f));
                if (game.FlowerSeen) for (int k = 0; k < 6; k++) { float w = k * Mathf.PI / 3f + Time.time * 0.2f; limbs.Add(at + Vector3.up * 0.72f, 0.06f, at + new Vector3(Mathf.Cos(w) * 0.32f, 0.92f, Mathf.Sin(w) * 0.32f), 0.1f, new Color(0.6f, 0.75f, 1f), 0.9f); }
            }
            limbs.Render(flesh, shadow);
            Glass(e);
        }

        void Light()
        {
            float hour = game.Island.Hour, day = Mathf.Clamp01(Mathf.Min((hour - 4.6f) / 2.2f, (21.2f - hour) / 2.4f)), low = Mathf.Clamp((hour - 13f) / 8f, -1f, 1f), warm = Mathf.Pow(Mathf.Abs(low), 2.5f);
            var sun = day > 0f ? new Vector3(-low * 0.95f, 0.92f - 0.5f * Mathf.Abs(low), -0.35f).normalized : new Vector3(0.45f, 0.8f, 0.4f).normalized;
            Color light = Color.Lerp(new Color(0.09f, 0.13f, 0.26f), Color.Lerp(new Color(1.05f, 0.97f, 0.84f), new Color(1.1f, 0.55f, 0.3f), warm), day);
            Color sky = Color.Lerp(new Color(0.05f, 0.075f, 0.17f), new Color(0.36f, 0.42f, 0.5f), day), fog = Color.Lerp(new Color(0.02f, 0.03f, 0.085f), Color.Lerp(new Color(0.5f, 0.68f, 0.76f), new Color(0.75f, 0.42f, 0.32f), warm), day);
            Shader.SetGlobalVector("_FfSun", new Vector4(sun.x, sun.y, sun.z, 0.55f + 0.45f * day));
            Shader.SetGlobalVector("_FfSunColor", light); Shader.SetGlobalVector("_FfSky", sky); Shader.SetGlobalVector("_FfFog", fog);
            bool glow = game.Blooming && game.FlowerSeen;
            Shader.SetGlobalVector("_FfGlow", new Vector4(game.FlowerX, 0.9f, game.FlowerY, glow ? 1f : 0f));
            Shader.SetGlobalVector("_FfGlowColor", new Vector4(0.35f, 0.6f, 1.3f, 0f));
            Vector3 eye = look + Vector3.up * game.Me.Genes.Reach * 0.5f;
            Shader.SetGlobalVector("_FfEye", new Vector4(eye.x, eye.y, eye.z, game.Me.Genes.Scale));
            cam.backgroundColor = fog.gamma;
        }

        /// <summary> Is it in the way, between the camera and me? </summary>
        bool Hides(Vector3 at)
        {
            Vector3 way = look + Vector3.up * game.Me.Genes.Reach * 0.5f - cam.transform.position, d = at - cam.transform.position;
            float far = way.magnitude, along = Vector3.Dot(d, way) / far;
            return along < far - game.Me.Genes.Scale && (d - way / far * along).magnitude < 0.8f + 0.05f * far;
        }

        bool Near(Vector3 at, float round, float far)
        {
            Vector3 d = at - cam.transform.position;
            float ahead = Vector3.Dot(d, cam.transform.forward);
            return ahead > -round && d.sqrMagnitude < (far + zoom) * (far + zoom) && Mathf.Abs(Vector3.Dot(d, cam.transform.right)) < ahead * 1.1f + round * 2f;
        }

        void Draw(Beast b, Seen s, float dt, bool always)
        {
            var at = At(b);
            float delta = Island.Turn(s.Face, b.Face);
            s.Face += delta * (1f - Mathf.Exp(-dt * 14f));
            if (!always && !Near(at, 3f, 75f)) return;
            float? mouth = null;
            if (b.Eating > 0.3f) mouth = b == game.Me ? game.Near != null ? game.Near.Genes.LegLength : game.Food != null ? game.Food.Height : 0.4f : b.Prey != null ? b.Prey.Genes.LegLength : b.Food != null ? b.Food.Height : (float?)null;
            s.Look.Draw(limbs, flesh, shadow, at, s.Face, b.Speed, dt, mouth, -delta * 1.5f, b.Wet, b.Hurt);
        }

        void Wild(float dt)
        {
            foreach (var s in seen.Values) s.Used = false;
            var watch = System.Diagnostics.Stopwatch.StartNew();
            foreach (var b in game.Island.Beasts)
            {
                if (b == game.Me) continue;
                if (!seen.TryGetValue(b.Id, out var s)) seen[b.Id] = s = new Seen { Look = new Creature(b.Genes), Face = b.Face, Id = b.Id };
                s.Used = true;
                var at = At(b);
                if (s.Look.Mesh == null)
                {
                    if (!Near(at, 3f, 75f)) continue;
                    if (watch.Elapsed.TotalMilliseconds > (Time.frameCount < 5 ? 2000f : 5f))
                    {
                        // An egg, until there is time to work out who is inside
                        limbs.Add(at + Vector3.up * 0.2f, 0.2f, at + Vector3.up * 0.34f, 0.14f, s.Look.Skin);
                        continue;
                    }
                    s.Look.Build(0.085f);
                    built++;
                }
                Draw(b, s, dt, false);
            }
            gone.Clear();
            foreach (var p in seen) if (!p.Value.Used) gone.Add(p.Key);
            foreach (int id in gone) { if (seen[id].Look.Mesh != null) Destroy(seen[id].Look.Mesh); seen.Remove(id); }
        }

        // ───────────────────────────── On the glass ─────────────────────────────

        float Middle => (PanelGUI.LeftInset + Screen.width - PanelGUI.ScreenWidth) / 2f;
        float Unit => Screen.height / 10f;
        Vector3 G(float x, float y) => cam.ScreenToWorldPoint(new Vector3(Middle + x * Unit, Screen.height / 2f + y * Unit, 1f));

        void Bar(float x, float y, float w, float h, Color c)
        {
            points.Clear();
            points.Add(G(x, y - h / 2f)); points.Add(G(x, y + h / 2f)); points.Add(G(x + w, y + h / 2f)); points.Add(G(x + w, y - h / 2f));
            glass.ConvexPolygon(points, c);
        }

        void Disc(float x, float y, float r, Color c)
        {
            points.Clear();
            for (int k = 0; k < 22; k++) points.Add(G(x + r * Mathf.Cos(k * Mathf.PI / 11f), y - r * Mathf.Sin(k * Mathf.PI / 11f)));
            glass.ConvexPolygon(points, c);
        }

        static readonly Color Ink = new Color(0.08f, 0.09f, 0.13f, 0.88f);

        void Glass(float e)
        {
            glass.Clear();
            for (int k = 0; k < Game.Firsts; k++)
            {
                float x = (k - 2) * 1.62f, ready = Mathf.Clamp01(Dreamer.Ready(game.Me.Genes, (First)k));
                Bar(x - 0.76f, 4.45f, 1.52f, 0.78f, Ink);
                var c = game.Done[k] ? new Color(1f, 0.8f, 0.3f) : ready >= 1f ? new Color(0.45f, 0.95f, 0.6f) : new Color(0.5f, 0.6f, 0.72f);
                Bar(x - 0.66f, 4.2f, 1.32f, 0.09f, new Color(1f, 1f, 1f, 0.12f));
                Bar(x - 0.66f, 4.2f, 1.32f * (game.Done[k] ? 1f : ready), 0.09f, c);
            }
            if (e < 0.5f)
            {
                var me = game.Me;
                bool under = me.Breath < Island.Breath - 0.05f, hurt = me.Health < me.Genes.Health * 0.98f;
                if (under) { Bar(-1.3f, -4.1f, 2.6f, 0.2f, Ink); Bar(-1.26f, -4.1f, 2.52f * Mathf.Clamp01(me.Breath / Island.Breath), 0.12f, new Color(0.4f, 0.85f, 1f)); }
                if (hurt) { Bar(-1.3f, -4.35f, 2.6f, 0.2f, Ink); Bar(-1.26f, -4.35f, 2.52f * Mathf.Clamp01(me.Health / me.Genes.Health), 0.12f, new Color(1f, 0.4f, 0.35f)); }
                if (!game.Tusker.Dead && game.Tusker.Health < game.Tusker.Genes.Health * 0.99f)
                {
                    var p = cam.WorldToScreenPoint(At(game.Tusker) + Vector3.up * 4f);
                    if (p.z > 0f) { float x = (p.x - Middle) / Unit, y = (p.y - Screen.height / 2f) / Unit; Bar(x - 0.7f, y, 1.4f, 0.16f, Ink); Bar(x - 0.67f, y, 1.34f * game.Tusker.Health / game.Tusker.Genes.Health, 0.1f, new Color(1f, 0.5f, 0.3f)); }
                }
            }
            else if (editing >= 1f)
                for (int k = 0; k < Held.Length; k++)
                {
                    var p = cam.WorldToScreenPoint(Hold(k));
                    float x = (p.x - Middle) / Unit, y = (p.y - Screen.height / 2f) / Unit;
                    bool on = handle == k || handle < 0 && ((Vector2)p - LabInput.MousePosition).magnitude < 34f * OverlayScale.Current;
                    Disc(x, y, on ? 0.17f : 0.13f, Ink);
                    Disc(x, y, on ? 0.12f : 0.085f, on ? new Color(1f, 0.8f, 0.3f) : new Color(1f, 1f, 1f, 0.95f));
                }
            glass.Render();
        }

        void Label(float x, float y, float w, float h, string text, int size, Color color, TextAnchor anchor = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Bold)
        {
            var s = LabSkin.Label(100, 1f, style, color, anchor);
            s.fontSize = Mathf.Max(6, Mathf.RoundToInt(size * Unit / 90f));
            GUI.Label(new Rect(Middle + (x - w / 2f) * Unit, Screen.height / 2f - (y + h / 2f) * Unit, w * Unit, h * Unit), text, s);
        }

        void OnGUI()
        {
            float sc = OverlayScale.Current;
            GUI.skin = LabSkin.Get(sc);
            for (int k = 0; k < Game.Firsts; k++) Label((k - 2) * 1.62f, 4.53f, 1.5f, 0.4f, Short[k], 15, game.Done[k] ? new Color(1f, 0.85f, 0.45f) : Color.white);
            if (game.Won)
            {
                float a = Mathf.Clamp01(game.SaidAge * 0.4f - 0.8f);
                if (a > 0f && game.SaidAge < 16f)
                {
                    LabSkin.DrawRounded(new Rect(Middle - 3.5f * Unit, 2.4f * Unit, 7f * Unit, 1.9f * Unit), 12f * sc, new Color(0.08f, 0.07f, 0.11f, 0.86f * a));
                    Label(0f, 1.95f, 7f, 0.7f, "All five, and nobody saw it coming", 32, new Color(1f, 0.9f, 0.65f, a));
                    Label(0f, 1.25f, 6.6f, 0.5f, $"{(int)game.Time / 60} min {(int)game.Time % 60:00} s  ·  {game.Changes} bodies  ·  {game.Falls} falls  ·  N: another island", 18, new Color(1f, 1f, 1f, 0.8f * a), TextAnchor.MiddleCenter, FontStyle.Normal);
                }
            }
            if (game.SaidAge < 5f && !edit) { var c = new Color(0f, 0f, 0f, 0.7f * Mathf.Clamp01(5f - game.SaidAge)); Label(0.02f, 3.63f, 9f, 0.6f, game.Said, 24, c); c = new Color(1f, 0.95f, 0.8f, Mathf.Clamp01(5f - game.SaidAge)); Label(0f, 3.65f, 9f, 0.6f, game.Said, 24, c); }
            if (edit && editing >= 1f)
            {
                for (int k = 0; k < Held.Length; k++)
                {
                    var p = cam.WorldToScreenPoint(Hold(k));
                    Label((p.x - Middle) / Unit, (p.y - Screen.height / 2f) / Unit + 0.27f, 2f, 0.3f, HeldNames[k], 14, Color.white);
                }
                Label(0f, -4.4f, 9f, 0.4f, "Take hold of a part and pull  ·  Tab: back to the island", 18, Color.white);
            }
            else if (!autopilot)
            {
                string can = game.Near != null ? "Hold Space: bite" : game.Food != null && game.Food.Food > 0.05f ? "Hold Space: eat" : game.AtNest ? "Tab: another body" : null;
                if (can != null) Label(0f, -3.7f, 5f, 0.4f, can, 20, new Color(1f, 0.95f, 0.8f));
            }
            Panel();
        }

        void Panel()
        {
            PanelGUI.Begin();
            PanelGUI.Title("Five Firsts", "One body at a time");
            var g = game.Me.Genes;
            PanelGUI.Value("Matter: in the body, and all there is", $"{g.Cost:0.0} of {game.Matter:0.0}", g.Cost > game.Matter - 0.3f ? new Color(1f, 0.8f, 0.4f) : (Color?)null);
            if (edit)
            {
                PanelGUI.Header("Body");
                for (int k = 0; k < Genes.Count; k++)
                {
                    float was = g.G[k], now = k == (int)Gene.Legs ? (PanelGUI.IntSlider(Labels[k], g.Pairs, 1, 3) - 0.5f) / 3f : PanelGUI.Slider(Labels[k], was, 0f, 1f);
                    if (k == (int)Gene.Legs ? 1 + (int)(now * 3f) != g.Pairs : Mathf.Abs(now - was) > 1e-4f) { dream = null; Change((Gene)k, now); }
                }
                PanelGUI.Header("Dream a body for");
                for (int k = 0; k < Game.Firsts; k++) if (PanelGUI.Button($"{Short[k]}  ({Wants[k]})")) { dream = Dreamer.Dream((First)k, game.Matter, UnityEngine.Random.Range(1, 999)); dream[Gene.Hue] = g[Gene.Hue]; dream[Gene.Pattern] = g[Gene.Pattern]; dream[Gene.Tint] = g[Gene.Tint]; dream.Work(); }
                if (PanelGUI.Button("Back to the island (Tab)")) Edit(false);
                PanelGUI.End();
                return;
            }
            PanelGUI.Value("Reach", $"{g.Reach:0.0} m"); PanelGUI.Value("Speed, and in water", $"{g.Speed:0.0}, {g.Swim:0.0} m/s"); PanelGUI.Value("Sight", $"{g.Sight:0} m"); PanelGUI.Value("Strength, and life", $"{g.Attack:0.0}, {g.Health:0.0}");
            if (PanelGUI.Button("Change the body, at the nest (Tab)")) Edit(true);
            bool was2 = autopilot;
            autopilot = PanelGUI.Toggle("Autopilot (P)", autopilot);
            if (autopilot != was2) pilot = new Pilot(game, seed);
            if (autopilot) PanelGUI.Muted(pilot.Doing);

            PanelGUI.Header("The island, by itself");
            int top = 0;
            foreach (var b in game.Island.Beasts) top = Mathf.Max(top, b.Generation);
            PanelGUI.Value("Alive, and generations", $"{game.Island.Beasts.Count - 1}, {top}");
            PanelGUI.Value("Born, eaten, starved", $"{game.Island.Births}, {game.Island.Eaten}, {game.Island.Starved}");
            LineChart.Draw(PanelGUI.Reserve(96f), charts, float.NaN, float.NaN, "0.#", "Means of those who graze");
            PanelGUI.Value("Reach (m)", $"{game.Island.Mean(x => x.Reach):0.0}", reach.Color); PanelGUI.Value("Speed (m/s)", $"{game.Island.Mean(x => x.Speed):0.0}", speed.Color); PanelGUI.Value("Sight (3 m)", $"{game.Island.Mean(x => x.Sight) / 3f:0.0}", sight.Color);

            if (lab == null) { if (PanelGUI.Button("Lab: the same start on three islands")) StartLab(); }
            else
            {
                PanelGUI.Header(labSteps < LabSteps ? $"Lab: {100 * labSteps / LabSteps} %" : "Lab: 20 minutes later");
                for (int k = 0; k < 3; k++) PanelGUI.Value(LabNames[k], $"reach {lab[k].Mean(x => x.Reach):0.0}  sight {lab[k].Mean(x => x.Sight):0}");
            }
            PanelGUI.Header("Settings");
            pace = PanelGUI.Slider("Speed of time (hold T: ×5)", pace, 0f, 8f, "0.0");
            sounds.Volume = PanelGUI.Slider("Sound", sounds.Volume, 0f, 1f);
            if (PanelGUI.Button("Another island (N)")) { seed++; Enter(); }
            PanelGUI.End();
        }

        void StartLab() { lab = new[] { new Island(seed, 0.25f, 0.9f, false), new Island(seed, 0.4f, 3.6f, false, 0.7f), new Island(seed) }; labSteps = 0; }
    }
}
