// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using Prototypes.Shared;

namespace Prototypes.VoxelSandbox
{
    /// <summary> An island of blocks to dig and build on, by day and by lamplight </summary>
    [DemoScene("VX_VoxelSandbox")]
    public class VoxelSandboxDemo : MonoBehaviour
    {
        const string SaveKey = "Prototypes.VoxelSandbox.Island";
        const float Reach = 6f, MeshBudget = 5f; // blocks, milliseconds of meshing per frame

        static readonly Block[] Bar = { Block.Grass, Block.Dirt, Block.Stone, Block.Sand, Block.Log, Block.Planks, Block.Brick, Block.Glass, Block.Lamp };
        static readonly Key[] Digits = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9 };

        sealed class Part
        {
            public Mesh Mesh;
            public int Faces, Quads;
        }

        World world;
        Walker me;
        readonly Mesher mesher = new Mesher();
        readonly Dictionary<Vector3Int, Part> parts = new Dictionary<Vector3Int, Part>();
        readonly List<Vector3Int> queue = new List<Vector3Int>();
        Material solid, clear;
        ShapeBatch shapes;
        Camera cam;

        int seed = 1, held = 6, lastLight;
        float yaw, pitch, hour = 10f, dayLength = 180f, sensitivity = 0.12f, digWait, noteAge = 9f;
        bool locked, autopilot, shade = true, pointing;
        double meshMs;
        string note = "";
        Vector3Int cell, normal;

        List<(Vector3Int at, Block block)> plan;
        Vector3 site;
        int planIndex;
        float planWait, turn;

        void Awake()
        {
            shapes = new ShapeBatch();
            cam = Camera.main;
            if (cam != null)
            {
                cam.orthographic = false;
                cam.fieldOfView = 65f;
                cam.nearClipPlane = 0.05f;
                cam.farClipPlane = 220f;
            }
            var shader = Resources.Load<Shader>("Prototypes-Voxel");
            solid = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            clear = new Material(shader) { hideFlags = HideFlags.HideAndDontSave, renderQueue = (int)RenderQueue.Transparent };
            clear.SetFloat("_Src", (float)BlendMode.SrcAlpha);
            clear.SetFloat("_Dst", (float)BlendMode.OneMinusSrcAlpha);
            clear.SetFloat("_ZWrite", 0f);
            autopilot = Array.IndexOf(Environment.GetCommandLineArgs(), "-vxBot") >= 0;
            Enter(new World(seed));
            if (autopilot) hour = 17.6f;
        }

        void OnDestroy()
        {
            Lock(false);
            shapes?.Dispose();
            foreach (var p in parts.Values) Destroy(p.Mesh);
            Destroy(solid);
            Destroy(clear);
        }

        void Enter(World w)
        {
            world = w;
            seed = w.Seed;
            plan = null;
            var s = Builder.Site(w);
            site = s + new Vector3(Builder.Wide / 2f, 0f, Builder.Deep / 2f);
                        me = new Walker(w, Builder.Lookout(w, s, out yaw) + new Vector3(0.5f, 0.01f, 0.5f));
            pitch = 8f;
        }

        void Say(string text)
        {
            note = text;
            noteAge = 0f;
        }

        void Lock(bool on)
        {
            locked = on;
            Cursor.lockState = on ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !on;
        }

        // ───────────────────────────── Update ─────────────────────────────

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            hour = Mathf.Repeat(hour + dt * 24f / dayLength, 24f);
            noteAge += dt;
            Keys();
            if (autopilot) Build(dt);
            else Play(dt);
            Remesh();
        }

        void Keys()
        {
            if (LabInput.KeyDown(Key.P))
            {
                autopilot = !autopilot;
                plan = null;
                if (autopilot) Lock(false);
            }
            if (LabInput.KeyDown(Key.R)) Enter(new World(seed + 1));
            if (LabInput.KeyDown(Key.K))
            {
                PlayerPrefs.SetString(SaveKey, world.Save());
                PlayerPrefs.Save();
                Say("Island saved");
            }
            if (LabInput.KeyDown(Key.L))
            {
                var w = World.Load(PlayerPrefs.GetString(SaveKey, ""));
                if (w != null) Enter(w);
                Say(w != null ? "Island loaded" : "Nothing saved yet");
            }
            if (LabInput.KeyDown(Key.Tab)) Lock(false);
            // The browser can take the lock away without asking
            if (locked && Cursor.lockState != CursorLockMode.Locked) Lock(false);
            for (int i = 0; i < Digits.Length; i++)
                if (LabInput.KeyDown(Digits[i])) held = i;
        }

        void Play(float dt)
        {
            bool justLocked = false;
            if (!locked && LabInput.LeftDown && !LabInput.MouseOverPanel)
            {
                Lock(true);
                justLocked = true;
            }
            if (locked && !justLocked)
            {
                var d = LabInput.MouseDelta;
                yaw += d.x * sensitivity;
                pitch = Mathf.Clamp(pitch - d.y * sensitivity, -89f, 89f);
                float wheel = LabInput.Scroll;
                if (Mathf.Abs(wheel) > 0.01f) held = (held + (wheel > 0f ? Bar.Length - 1 : 1)) % Bar.Length;
            }
            if (LabInput.KeyDown(Key.F)) me.Flying = !me.Flying;
            var flat = Quaternion.Euler(0f, yaw, 0f);
            float Axis(Key plus, Key minus) => (LabInput.KeyHeld(plus) ? 1f : 0f) - (LabInput.KeyHeld(minus) ? 1f : 0f);
            var wish = flat * new Vector3(Axis(Key.D, Key.A), 0f, Axis(Key.W, Key.S));
            if (me.Flying) wish.y = Axis(Key.Space, Key.C);
            me.Step(dt, wish, LabInput.KeyHeld(Key.Space), LabInput.Shift);

            var look = Quaternion.Euler(pitch, yaw, 0f);
            pointing = world.Raycast(me.Head, look * Vector3.forward, Reach, out cell, out normal);
            digWait -= dt;
            if (!locked || justLocked || !pointing) return;
            bool dig = LabInput.LeftDown || LabInput.LeftHeld && digWait <= 0f, put = LabInput.RightDown || LabInput.RightHeld && digWait <= 0f;
            if (dig && cell.y > 0) Change(cell, Block.Air);
            else if (put && normal != Vector3Int.zero && !me.Touches(cell + normal)) Change(cell + normal, Bar[held]);
            if (dig || put) digWait = 0.22f;
        }

        void Change(Vector3Int at, Block b)
        {
            // The sea comes back into a hole next to it instead of leaving a dry wall of water
            if (b == Block.Air && at.y <= World.Sea)
                foreach (var side in new[] { Vector3Int.up, Vector3Int.left, Vector3Int.right, new Vector3Int(0, 0, 1), new Vector3Int(0, 0, -1) })
                    if (world.Get(at + side) == Block.Water) b = Block.Water;
            if (world.Set(at, b)) lastLight = world.LightVisits;
        }

        /// <summary> The autopilot puts up a cottage a block at a time while the camera goes round it </summary>
        void Build(float dt)
        {
            turn += dt * 9f;
            pointing = false;
            if (plan == null)
            {
                plan = Builder.Cottage(world, Vector3Int.RoundToInt(site - new Vector3(Builder.Wide / 2f, 0f, Builder.Deep / 2f)));
                planIndex = 0;
                planWait = 0f;
            }
            planWait -= dt;
            while (planIndex < plan.Count && planWait <= 0f)
            {
                var (at, block) = plan[planIndex++];
                Change(at, block);
                planWait += block == Block.Air ? 0.008f : 0.035f;
            }
            if (planIndex >= plan.Count && planWait < -40f) Enter(new World(seed + 1));
        }

        /// <summary> The sections nearest the eye first, for as long as the frame allows </summary>
        void Remesh()
        {
            if (world.Dirty.Count == 0) return;
            var eye = cam != null ? cam.transform.position : Vector3.zero;
            queue.Clear();
            queue.AddRange(world.Dirty);
            float Far(Vector3Int s) => (((Vector3)s + Vector3.one * 0.5f) * World.Section - eye).sqrMagnitude;
            queue.Sort((a, b) => Far(a).CompareTo(Far(b)));
            var watch = Stopwatch.StartNew();
            int done = 0;
            foreach (var s in queue)
            {
                Mesh(s);
                world.Dirty.Remove(s);
                done++;
                if (watch.Elapsed.TotalMilliseconds > MeshBudget) break;
            }
            meshMs = watch.Elapsed.TotalMilliseconds / done;
        }

        void Mesh(Vector3Int s)
        {
            mesher.Build(world, s);
            if (!parts.TryGetValue(s, out var part))
            {
                part = new Part { Mesh = new Mesh { hideFlags = HideFlags.HideAndDontSave, indexFormat = IndexFormat.UInt32 } };
                parts[s] = part;
            }
            part.Faces = mesher.Faces;
            part.Quads = mesher.Quads;
            var m = part.Mesh;
            m.Clear();
            m.SetVertices(mesher.Vertices);
            m.SetNormals(mesher.Normals);
            m.SetColors(mesher.Colors);
            m.SetUVs(0, mesher.Lights);
            m.subMeshCount = 2;
            m.SetTriangles(mesher.Solid, 0);
            m.SetTriangles(mesher.Clear, 1);
        }

        // ───────────────────────────── Drawing ─────────────────────────────

        /// <summary> 0 at night, 1 by day, with an hour or so between </summary>
        float Daylight => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.12f, 0.3f, Mathf.Sin((hour - 6f) / 12f * Mathf.PI)));

        void LateUpdate()
        {
            if (cam == null) return;
            if (autopilot)
            {
                float a = turn * Mathf.Deg2Rad - 2f;
                var at = site + new Vector3(Mathf.Cos(a) * 15f, 9f, Mathf.Sin(a) * 15f);
                at.y = Mathf.Max(at.y, world.Top((int)at.x, (int)at.z) + 3f);
                cam.transform.SetPositionAndRotation(at, Quaternion.LookRotation(site + Vector3.up * 2.5f - at));
            }
            else cam.transform.SetPositionAndRotation(me.Head, Quaternion.Euler(pitch, yaw, 0f));

            float day = Daylight;
            // Orange while the sun is near the horizon
            float dusk = Mathf.Clamp01(1f - Mathf.Abs(day - 0.45f) / 0.45f);
            var sky = Color.Lerp(new Color(0.03f, 0.04f, 0.1f), new Color(0.53f, 0.74f, 0.96f), day);
            sky = Color.Lerp(sky, new Color(0.95f, 0.55f, 0.35f), dusk * 0.55f);
            bool under = !autopilot && world.Get(Vector3Int.FloorToInt(me.Head)) == Block.Water;
            if (under) sky = Color.Lerp(new Color(0.02f, 0.05f, 0.12f), new Color(0.1f, 0.3f, 0.5f), day);
            cam.backgroundColor = sky;
            foreach (var m in new[] { solid, clear })
            {
                m.SetFloat("_Day", day);
                m.SetFloat("_Shade", shade ? 1f : 0f);
                m.SetColor("_Fog", sky);
                m.SetVector("_FogRange", under ? new Vector4(1f, 16f) : new Vector4(45f, 115f));
            }

            var bounds = new Bounds(Vector3.one * (World.Section / 2f), Vector3.one * (World.Section + 1f));
            foreach (var (s, part) in parts)
            {
                if (part.Quads == 0) continue;
                var at = new Bounds(bounds.center + s * World.Section, bounds.size);
                Graphics.RenderMesh(new RenderParams(solid) { worldBounds = at }, part.Mesh, 0, Matrix4x4.identity);
                if (part.Mesh.GetIndexCount(1) > 0) Graphics.RenderMesh(new RenderParams(clear) { worldBounds = at }, part.Mesh, 1, Matrix4x4.identity);
            }

            shapes.Clear();
            if (pointing) Outline(cell);
            shapes.Render();
        }

        void Outline(Vector3Int c)
        {
            const float g = 0.004f;
            var color = new Color(0f, 0f, 0f, 0.8f);
            for (int axis = 0; axis < 3; axis++)
                for (int k = 0; k < 4; k++)
                {
                    Vector3 a = c, b;
                    a[(axis + 1) % 3] += (k & 1) == 0 ? -g : 1f + g;
                    a[(axis + 2) % 3] += k < 2 ? -g : 1f + g;
                    a[axis] -= g;
                    b = a;
                    b[axis] += 1f + 2f * g;
                    shapes.Line(a, b, color);
                }
        }

        // ───────────────────────────── GUI ─────────────────────────────

        void OnGUI()
        {
            float sc = PanelGUI.Scale;
            float centre = Screen.width / 2f, middle = Screen.height / 2f;
            var style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, fontSize = Mathf.RoundToInt(17f * sc) };
            if (!autopilot)
            {
                var old = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, 0.8f);
                GUI.DrawTexture(new Rect(centre - 9f * sc, middle - sc, 18f * sc, 2f * sc), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(centre - sc, middle - 9f * sc, 2f * sc, 18f * sc), Texture2D.whiteTexture);
                float size = 42f * sc, left = centre - Bar.Length * size / 2f, top = Screen.height - size - 14f * sc;
                for (int i = 0; i < Bar.Length; i++)
                {
                    var r = new Rect(left + i * size, top, size, size);
                    GUI.color = i == held ? Color.white : new Color(0f, 0f, 0f, 0.55f);
                    GUI.DrawTexture(r, Texture2D.whiteTexture);
                    Color c = Mesher.Tint(Bar[i], 1);
                    c.a = 1f;
                    GUI.color = c;
                    float edge = 5f * sc;
                    GUI.DrawTexture(new Rect(r.x + edge, r.y + edge, size - 2f * edge, size - 2f * edge), Texture2D.whiteTexture);
                }
                GUI.color = old;
                GUI.Label(new Rect(centre - 200f * sc, top - 28f * sc, 400f * sc, 26f * sc), Bar[held].ToString(), style);
                if (!locked) GUI.Label(new Rect(centre - 300f * sc, middle + 30f * sc, 600f * sc, 30f * sc), "Click to look around  ·  Tab gives the mouse back", style);
            }
            if (noteAge < 2f) GUI.Label(new Rect(centre - 300f * sc, 40f * sc, 600f * sc, 30f * sc), note, style);

            PanelGUI.Begin();
            PanelGUI.Title("Voxel Sandbox", "Dig, build, light the night");
            PanelGUI.Header("Island");
            bool auto = PanelGUI.Toggle("Autopilot: build a cottage (P)", autopilot);
            if (auto != autopilot)
            {
                autopilot = auto;
                plan = null;
            }
            me.Flying = PanelGUI.Toggle("Fly (F): Space up, C down", me.Flying);
            if (PanelGUI.Button("Another island (R)")) Enter(new World(seed + 1));
            PanelGUI.Header("Light");
            hour = PanelGUI.Slider("Hour", hour, 0f, 23.99f, "0.0");
            dayLength = PanelGUI.Slider("Length of a day (s)", dayLength, 30f, 600f, "0");
            shade = PanelGUI.Toggle("Shade in the corners", shade);
            PanelGUI.Value("Cells relit by the last change", lastLight.ToString("N0"));
            PanelGUI.Header("Mesh");
            int faces = 0, quads = 0;
            foreach (var p in parts.Values)
            {
                faces += p.Faces;
                quads += p.Quads;
            }
            PanelGUI.Value("Blocks in the world", (World.Width * World.Width * World.Height).ToString("N0"));
            PanelGUI.Value("Faces seen · quads drawn", $"{faces:N0} · {quads:N0}");
            PanelGUI.Value("One section of 16³", $"{meshMs:0.0} ms");
            PanelGUI.Header("Mouse");
            sensitivity = PanelGUI.Slider("Sensitivity", sensitivity, 0.03f, 0.4f, "0.00");
            PanelGUI.Muted("K saves the island and L brings it back. Only what you changed is written; the seed does the rest.");
            PanelGUI.End();
        }
    }
}
