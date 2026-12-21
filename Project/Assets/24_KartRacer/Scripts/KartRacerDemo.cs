// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using Prototypes.Shared;

namespace Prototypes.KartRacer
{
    /// <summary> Kart racing seen from behind: drift to charge a boost, take boxes, and use what they give </summary>
    [DemoScene("KR_KartRacer")]
    public class KartRacerDemo : MonoBehaviour
    {
        const float Horizon = 1.5f, Focal = 5.6f, CameraHeight = 3.3f, CameraBack = 6.6f, Near = 0.7f, Far = 130f;
        const int Grid = 8;

        static readonly Color[] Colors =
        {
            new Color(0.95f, 0.25f, 0.25f), new Color(0.25f, 0.6f, 1f), new Color(0.35f, 0.85f, 0.4f), new Color(1f, 0.8f, 0.2f),
            new Color(0.8f, 0.4f, 0.95f), new Color(1f, 0.55f, 0.2f), new Color(0.3f, 0.9f, 0.9f), new Color(1f, 0.6f, 0.75f)
        };
        static readonly Color[] TierColors = { new Color(0.8f, 0.8f, 0.8f), new Color(0.4f, 0.75f, 1f), new Color(1f, 0.65f, 0.2f), new Color(1f, 0.35f, 0.9f) };

        Race race;
        Driver[] drivers;
        KartInput[] inputs;
        int trackIndex, seed = 1, laps = 3;
        bool autopilot, use;
        float accumulator, steer, yaw, overFor;
        readonly List<(Vector2 at, float size, Color color)> trees = new List<(Vector2, float, Color)>();

        ShapeBatch shapes;
        Camera2D camera2D;

        Kart Me => race.Karts[Grid - 1]; // starts at the back of the grid

        void Awake()
        {
            shapes = new ShapeBatch();
            var cam = Camera.main;
            if (cam != null)
            {
                if (!cam.TryGetComponent(out camera2D)) camera2D = cam.gameObject.AddComponent<Camera2D>();
                cam.backgroundColor = new Color32(110, 180, 235, 255);
                camera2D.AllowPan = false;
                camera2D.View = new Rect(-4.6f, -4.6f, 9.2f, 9.2f);
            }
            autopilot = Array.IndexOf(Environment.GetCommandLineArgs(), "-krBot") >= 0;
            Restart();
        }

        void OnDestroy() => shapes?.Dispose();

        void Restart()
        {
            race = new Race(Track.All[trackIndex], Grid, laps, seed);
            drivers = Enumerable.Range(0, Grid).Select(i => new Driver(seed * 31 + i)).ToArray();
            inputs = new KartInput[Grid];
            accumulator = overFor = steer = 0f;
            yaw = Me.Heading;
            PlantTrees();
        }

        void PlantTrees()
        {
            trees.Clear();
            var t = race.Track;
            var random = new System.Random(trackIndex + 5);
            for (int i = 0; i < t.Count; i += 2)
                for (int side = -1; side <= 1; side += 2)
                {
                    if (random.NextDouble() < 0.35) continue;
                    var p = t.At(i * t.Step, side * (Track.Half + Track.Verge + 2f + (float)random.NextDouble() * 12f));
                    if (t.Points.Any(q => (q - p).sqrMagnitude < 81f)) continue;
                    float g = (float)random.NextDouble();
                    trees.Add((p, 1.6f + g * 1.2f, Color.Lerp(new Color(0.12f, 0.42f, 0.22f), new Color(0.3f, 0.6f, 0.25f), (float)random.NextDouble())));
                }
        }

        void Update()
        {
            if (LabInput.KeyDown(Key.P)) autopilot = !autopilot;
            if (LabInput.KeyDown(Key.R)) Restart();
            if (LabInput.KeyDown(Key.E)) use = true;
            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            // A key is all or nothing, so the wheel turns towards it instead of jumping
            float wish = (LabInput.KeyHeld(Key.A) || LabInput.KeyHeld(Key.LeftArrow) ? 1f : 0f) - (LabInput.KeyHeld(Key.D) || LabInput.KeyHeld(Key.RightArrow) ? 1f : 0f);
            steer = Mathf.MoveTowards(steer, wish, dt * 7f);

            accumulator += dt;
            while (accumulator >= Race.Dt)
            {
                accumulator -= Race.Dt;
                for (int i = 0; i < Grid; i++) inputs[i] = drivers[i].Drive(race, race.Karts[i]);
                if (!autopilot && !Me.Finished)
                {
                    inputs[Me.Id] = new KartInput
                    {
                        Steer = steer,
                        Gas = LabInput.KeyHeld(Key.W) || LabInput.KeyHeld(Key.UpArrow),
                        Brake = LabInput.KeyHeld(Key.S) || LabInput.KeyHeld(Key.DownArrow),
                        Drift = LabInput.KeyHeld(Key.Space),
                        Use = use && Me.Item != ItemKind.None
                    };
                    use = false;
                }
                race.Step(inputs);
            }
            yaw += Mathf.DeltaAngle(yaw * Mathf.Rad2Deg, Me.Heading * Mathf.Rad2Deg) * Mathf.Deg2Rad * (1f - Mathf.Exp(-dt * 6f));
            if (Me.Finished)
            {
                overFor += dt;
                if (autopilot && overFor > 8f)
                {
                    trackIndex = (trackIndex + 1) % Track.All.Length;
                    Restart();
                }
            }
        }

        // ───────────────────────────── Projection ─────────────────────────────

        Vector2 eye, ahead, right;
        readonly List<Vector3> clip = new List<Vector3>(8), screen = new List<Vector3>(8);

        /// <summary> x to the right, y up from the eye, z ahead </summary>
        Vector3 ToCamera(Vector2 p, float h)
        {
            var d = p - eye;
            return new Vector3(Vector2.Dot(d, right), h - CameraHeight, Vector2.Dot(d, ahead));
        }

        static Vector3 ToScreen(Vector3 c) => new Vector3(c.x * Focal / c.z, Horizon + c.y * Focal / c.z, 0f);

        /// <summary> A flat polygon in space: the part behind the eye is cut off before projecting </summary>
        void Quad3(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color)
        {
            clip.Clear();
            Cut(a, b);
            Cut(b, c);
            Cut(c, d);
            Cut(d, a);
            if (clip.Count < 3) return;
            screen.Clear();
            foreach (var p in clip) screen.Add(ToScreen(p));
            shapes.ConvexPolygon(screen, color);
        }

        void Cut(Vector3 from, Vector3 to)
        {
            bool fromIn = from.z >= Near, toIn = to.z >= Near;
            if (fromIn) clip.Add(from);
            if (fromIn != toIn) clip.Add(Vector3.Lerp(from, to, (Near - from.z) / (to.z - from.z)));
        }

        static readonly int[,] Faces = { { 0, 1, 5, 4 }, { 1, 2, 6, 5 }, { 2, 3, 7, 6 }, { 3, 0, 4, 7 }, { 4, 5, 6, 7 } };
        static readonly float[] Shade = { 0.72f, 0.85f, 0.72f, 0.62f, 1f };
        readonly Vector3[] corner = new Vector3[8];

        /// <summary> A box standing on the ground plane, turned by an angle; faces looking away are skipped </summary>
        void Box3(Vector2 at, float bottom, float height, float length, float width, float angle, Color color)
        {
            var f = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (length / 2f);
            var l = new Vector2(-Mathf.Sin(angle), Mathf.Cos(angle)) * (width / 2f);
            for (int i = 0; i < 2; i++)
            {
                float h = bottom + i * height;
                corner[i * 4] = ToCamera(at - f - l, h);
                corner[i * 4 + 1] = ToCamera(at + f - l, h);
                corner[i * 4 + 2] = ToCamera(at + f + l, h);
                corner[i * 4 + 3] = ToCamera(at - f + l, h);
            }
            for (int i = 0; i < 5; i++)
            {
                Vector3 a = corner[Faces[i, 0]], b = corner[Faces[i, 1]], c = corner[Faces[i, 2]], d = corner[Faces[i, 3]];
                if (a.z < Near || b.z < Near || c.z < Near || d.z < Near) continue;
                // On screen a face seen from outside runs one way round, from inside the other
                Vector3 pa = ToScreen(a), pb = ToScreen(b), pc = ToScreen(c);
                if ((pb.x - pa.x) * (pc.y - pa.y) - (pb.y - pa.y) * (pc.x - pa.x) <= 0f) continue;
                Quad3(a, b, c, d, new Color(color.r * Shade[i], color.g * Shade[i], color.b * Shade[i], color.a));
            }
        }

        void Ball(Vector2 at, float h, float radius, Color color)
        {
            var c = ToCamera(at, h);
            if (c.z < Near) return;
            shapes.Disc(ToScreen(c), radius * Focal / c.z, color);
        }

        // ───────────────────────────── Scene ─────────────────────────────

        readonly List<(float depth, Action draw)> standing = new List<(float, Action)>();

        void Stand(Vector2 at, Action draw, float bias = 0f)
        {
            float z = Vector2.Dot(at - eye, ahead);
            if (z > Near && z < Far) standing.Add((z + bias, draw));
        }

        void LateUpdate()
        {
            shapes.Clear();
            ahead = new Vector2(Mathf.Cos(yaw), Mathf.Sin(yaw));
            right = new Vector2(ahead.y, -ahead.x);
            eye = Me.Position - ahead * CameraBack;

            // Sky, hills that turn with the view, and grass up to the horizon
            for (int i = 0; i < 12; i++)
                shapes.FillRect(new Rect(-12f, Horizon + i * 0.4f, 24f, 0.41f), Color.Lerp(new Color(0.75f, 0.9f, 1f), new Color(0.3f, 0.6f, 0.95f), i / 11f));
            for (int i = 0; i < 24; i++)
            {
                float a = Mathf.DeltaAngle(yaw * Mathf.Rad2Deg, i * 15f);
                if (Mathf.Abs(a) > 75f) continue;
                shapes.Disc(new Vector2(-Mathf.Tan(a * Mathf.Deg2Rad) * Focal, Horizon - 1.3f), 1.7f + (i * 7 % 5) * 0.16f, i % 2 == 0 ? new Color(0.35f, 0.55f, 0.6f) : new Color(0.42f, 0.62f, 0.62f));
            }
            shapes.FillRect(new Rect(-12f, -9f, 24f, 9f + Horizon), new Color(0.33f, 0.6f, 0.28f));

            var t = race.Track;
            for (int layer = 0; layer < 2; layer++)
                for (int i = 0; i < t.Count; i++) Ground(t, i, layer);
            standing.Clear();
            for (int i = 0; i < t.Count; i += 2) Barrier(t, i);
            foreach (var tree in trees) Stand(tree.at, () => Tree(tree.at, tree.size, tree.color));
            foreach (var b in race.Boxes)
                if (b.Up) Stand(b.Position, () => ItemBox(b.Position));
            foreach (var h in race.Hazards)
                if (h.Moving) Stand(h.Position, () => SparkBall(h.Position));
                else Puddle(h.Position);
            foreach (var k in race.Karts) Stand(k.Position, () => DrawKart(k));
            standing.Sort((a, b) => b.depth.CompareTo(a.depth));
            foreach (var s in standing) s.draw();
            Map(t);
            shapes.Render();
        }

        void Strip(Track t, int i, float from, float to, Color color)
        {
            float s = i * t.Step;
            Quad3(ToCamera(t.At(s, from), 0f), ToCamera(t.At(s + t.Step, from), 0f), ToCamera(t.At(s + t.Step, to), 0f), ToCamera(t.At(s, to), 0f), color);
        }

        void Ground(Track t, int i, int layer)
        {
            float z = Vector2.Dot(t.Points[i] - eye, ahead);
            if (z < -12f || z > Far) return;
            const float wall = Track.Half + Track.Verge;
            if (layer == 0)
            {
                Strip(t, i, -wall, wall, i / 4 % 2 == 0 ? new Color(0.45f, 0.72f, 0.33f) : new Color(0.41f, 0.67f, 0.3f));
                return;
            }
            Strip(t, i, -Track.Half, Track.Half, i / 4 % 2 == 0 ? new Color(0.36f, 0.36f, 0.4f) : new Color(0.34f, 0.34f, 0.38f));
            var kerb = i / 2 % 2 == 0 ? new Color(0.92f, 0.92f, 0.92f) : new Color(0.85f, 0.25f, 0.22f);
            Strip(t, i, -Track.Half - 0.35f, -Track.Half + 0.1f, kerb);
            Strip(t, i, Track.Half - 0.1f, Track.Half + 0.35f, kerb);
            if (i / 3 % 2 == 0) Strip(t, i, -0.08f, 0.08f, new Color(0.9f, 0.9f, 0.85f, 0.7f));
            if (i > 1) return;
            for (int k = 0; k < 10; k++)
                Strip(t, i, -Track.Half + k * 0.9f, -Track.Half + (k + 1) * 0.9f, (k + i) % 2 == 0 ? Color.white : new Color(0.08f, 0.08f, 0.08f));
        }

        void Barrier(Track t, int i)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                float lat = side * (Track.Half + Track.Verge), s = i * t.Step;
                Vector2 a = t.At(s, lat), b = t.At(s + 2f * t.Step, lat);
                var color = i / 2 % 2 == 0 ? new Color(0.85f, 0.87f, 0.9f) : new Color(0.3f, 0.5f, 0.8f);
                float z = Mathf.Max(Vector2.Dot(a - eye, ahead), Vector2.Dot(b - eye, ahead));
                if (z < Near || z > Far * 0.8f) continue;
                standing.Add((z, () => Quad3(ToCamera(a, 0f), ToCamera(b, 0f), ToCamera(b, 0.75f), ToCamera(a, 0.75f), color)));
            }
        }

        void Tree(Vector2 at, float size, Color color)
        {
            Vector3 low = ToCamera(at, 0f), high = ToCamera(at, size);
            shapes.ThickLine(ToScreen(low), ToScreen(high), 0.35f * Focal / low.z, new Color(0.35f, 0.24f, 0.15f));
            Ball(at, size * 1.25f, size * 0.62f, color * 0.85f + new Color(0f, 0f, 0f, 1f));
            Ball(at, size * 1.7f, size * 0.45f, color);
        }

        void ItemBox(Vector2 at)
        {
            float h = 0.45f + Mathf.Sin(Time.time * 3f + at.x) * 0.12f;
            Box3(at, h, 0.95f, 0.95f, 0.95f, Time.time * 1.6f + at.y, new Color(0.35f, 0.9f, 1f, 0.8f));
            Ball(at, h + 0.48f, 0.2f, new Color(1f, 0.95f, 0.5f));
        }

        void SparkBall(Vector2 at)
        {
            Ball(at, 0.6f, 0.62f, new Color(1f, 0.85f, 0.2f, 0.4f));
            Ball(at, 0.6f, 0.36f, new Color(1f, 0.95f, 0.6f));
        }

        void Puddle(Vector2 at)
        {
            for (int i = 0; i < 3; i++)
            {
                var o = at + new Vector2(Mathf.Cos(i * 2.1f), Mathf.Sin(i * 2.1f)) * 0.35f;
                Quad3(ToCamera(o + new Vector2(0.75f, 0f), 0.01f), ToCamera(o + new Vector2(0f, 0.75f), 0.01f), ToCamera(o - new Vector2(0.75f, 0f), 0.01f), ToCamera(o - new Vector2(0f, 0.75f), 0.01f), new Color(0.12f, 0.08f, 0.2f, 0.9f));
            }
        }

        readonly List<(float depth, Vector2 at, float bottom, float height, float length, float width, Color color)> parts = new List<(float, Vector2, float, float, float, float, Color)>();

        void DrawKart(Kart k)
        {
            var color = Colors[k.Id];
            float angle = k.Heading + k.DriftDir * 0.38f + (k.Spin > 0f ? k.Spin * 11f : 0f);
            var f = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            var l = new Vector2(-f.y, f.x);
            // Shadow
            Quad3(ToCamera(k.Position - f * 1.1f - l * 0.8f, 0.01f), ToCamera(k.Position + f * 1.1f - l * 0.8f, 0.01f), ToCamera(k.Position + f * 1.1f + l * 0.8f, 0.01f), ToCamera(k.Position - f * 1.1f + l * 0.8f, 0.01f), new Color(0f, 0f, 0f, 0.35f));
            parts.Clear();
            void Part(float along, float side, float bottom, float height, float length, float width, Color c)
            {
                var at = k.Position + f * along + l * side;
                parts.Add((Vector2.Dot(at - eye, ahead) - bottom * 0.4f, at, bottom, height, length, width, c));
            }
            var tyre = new Color(0.13f, 0.13f, 0.15f);
            foreach (int side in new[] { -1, 1 })
            {
                Part(0.65f, side * 0.62f, 0f, 0.42f, 0.45f, 0.28f, tyre);
                Part(-0.65f, side * 0.66f, 0f, 0.5f, 0.52f, 0.34f, tyre);
            }
            Part(0.05f, 0f, 0.15f, 0.3f, 1.9f, 0.85f, color);
            Part(-0.45f, 0f, 0.45f, 0.45f, 0.3f, 0.7f, color * 0.7f + new Color(0f, 0f, 0f, 0.3f));
            Part(-0.15f, 0f, 0.45f, 0.55f, 0.35f, 0.5f, new Color(0.92f, 0.92f, 0.95f));
            parts.Sort((a, b) => b.depth.CompareTo(a.depth));
            foreach (var p in parts) Box3(p.at, p.bottom, p.height, p.length, p.width, angle, p.color);
            var head = k.Position - f * 0.15f;
            Ball(head, 1.24f, 0.29f, color);
            Ball(head + f * 0.12f, 1.22f, 0.2f, Vector2.Dot(f, ahead) < 0f ? new Color(0.1f, 0.12f, 0.2f) : color);

            foreach (int side in new[] { -1, 1 })
            {
                var wheel = k.Position - f * 0.95f + l * (side * 0.66f);
                if (k.DriftDir != 0)
                {
                    float flick = Mathf.Repeat(Time.time * 7f + side * 0.3f, 1f);
                    Ball(wheel - f * (flick * 0.6f), 0.12f + flick * 0.35f, 0.16f * (1.2f - flick) * (1f + k.Tier * 0.35f), TierColors[k.Tier]);
                    Ball(wheel, 0.1f, 0.12f + k.Tier * 0.03f, TierColors[k.Tier]);
                }
                if (k.Boost > 0f)
                {
                    Ball(wheel - f * 0.2f, 0.32f, 0.24f + 0.06f * Mathf.Sin(Time.time * 60f), new Color(1f, 0.55f, 0.15f, 0.9f));
                    Ball(wheel - f * 0.1f, 0.32f, 0.13f, new Color(1f, 0.95f, 0.6f));
                }
            }
            if (k.Shield > 0f) Ball(k.Position, 0.7f, 1.35f, new Color(0.4f, 0.8f, 1f, 0.28f));
            if (k.Slow > 0f)
                for (int i = -1; i <= 1; i++) Ball(k.Position + l * (i * 0.45f), 2.2f + (i == 0 ? 0.18f : 0f), 0.4f, new Color(0.25f, 0.27f, 0.35f, 0.9f));
        }

        void Map(Track t)
        {
            Vector2 min = t.Points[0], max = min;
            foreach (var p in t.Points)
            {
                min = Vector2.Min(min, p);
                max = Vector2.Max(max, p);
            }
            float scale = 2.1f / Mathf.Max(max.x - min.x, max.y - min.y);
            var corner0 = new Vector2(-4.4f, 4.75f - (max.y - min.y) * scale);
            Vector2 At(Vector2 p) => corner0 + (p - min) * scale;
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < t.Count; i += 3)
                    shapes.ThickLine(At(t.Points[i]), At(t.Points[(i + 3) % t.Count]), pass == 0 ? 0.17f : 0.09f, pass == 0 ? new Color(0.1f, 0.15f, 0.25f) : Color.white);
            foreach (var k in race.Order.AsEnumerable().Reverse())
            {
                if (k == Me) shapes.Disc(At(k.Position), 0.14f, Color.black);
                shapes.Disc(At(k.Position), k == Me ? 0.11f : 0.08f, Colors[k.Id]);
            }
        }

        // ───────────────────────────── GUI ─────────────────────────────

        static string Ordinal(int n) => n + (n == 1 ? "st" : n == 2 ? "nd" : n == 3 ? "rd" : "th");
        static string Clock(float t) => $"{(int)t / 60}:{t % 60f:00.00}";

        void OnGUI()
        {
            if (camera2D == null) return;
            var cam = camera2D.Camera;
            float sc = PanelGUI.Scale;
            var style = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };

            void Label(Vector2 at, string text, int size, Color color)
            {
                var sp = cam.WorldToScreenPoint(at);
                style.fontSize = Mathf.RoundToInt(size * sc);
                style.normal.textColor = new Color(0f, 0f, 0f, 0.6f);
                GUI.Label(new Rect(sp.x - 298f, Screen.height - sp.y - 38f, 600f, 80f), text, style);
                style.normal.textColor = color;
                GUI.Label(new Rect(sp.x - 300f, Screen.height - sp.y - 40f, 600f, 80f), text, style);
            }

            var me = Me;
            Label(new Vector2(3.7f, 4.4f), Ordinal(race.Place(me)), 40, new Color(1f, 0.9f, 0.3f));
            Label(new Vector2(3.7f, 3.8f), $"Lap {Mathf.Clamp(me.Lap + 1, 1, race.Laps)}/{race.Laps}", 18, Color.white);
            Label(new Vector2(0f, 4.6f), me.Item == ItemKind.None ? "No item" : $"{me.Item}  (E)", 20, me.Item == ItemKind.None ? new Color(1f, 1f, 1f, 0.5f) : new Color(1f, 0.95f, 0.5f));
            if (race.Time < 0f) Label(new Vector2(0f, 2.4f), Mathf.CeilToInt(-race.Time).ToString(), 70, Color.white);
            else if (race.Time < 0.8f) Label(new Vector2(0f, 2.4f), "Go!", 70, new Color(0.5f, 1f, 0.5f));
            if (me.Slow > 0f) Label(new Vector2(0f, 2.9f), "Storm!", 26, new Color(0.7f, 0.75f, 1f));
            if (me.Finished)
            {
                Label(new Vector2(0f, 3.4f), $"{Ordinal(race.Place(me))} place", 40, new Color(1f, 0.9f, 0.3f));
                Label(new Vector2(0f, 2.7f), $"{Clock(me.Finish)}  ·  best lap {Clock(me.BestLap)}  ·  R to race again", 18, Color.white);
            }

            PanelGUI.Begin();
            PanelGUI.Title("Kart Racer", "Drift, boost, items");
            PanelGUI.Header("Race");
            for (int i = 0; i < Track.All.Length; i++)
                if (PanelGUI.Button(i == trackIndex ? $"• {Track.All[i].Name}" : Track.All[i].Name))
                {
                    trackIndex = i;
                    Restart();
                }
            int l = PanelGUI.IntSlider("Laps", laps, 1, 7);
            if (l != laps)
            {
                laps = l;
                Restart();
            }
            autopilot = PanelGUI.Toggle("Autopilot (P)", autopilot);
            if (PanelGUI.Button("New race (R)"))
            {
                seed++;
                Restart();
            }
            PanelGUI.Header("Standings");
            foreach (var k in race.Order)
            {
                string gap = k.Finished ? Clock(k.Finish) : k == race.Order[0] ? "leads" : $"+{Mathf.Max(0f, race.Order[0].Progress - k.Progress):0} m";
                PanelGUI.Value($"{race.Place(k)}  {(k == me ? "You" : $"Kart {k.Id + 1}")}", gap);
            }
            PanelGUI.Header("Drift");
            PanelGUI.Value("Charge", me.DriftDir == 0 ? "–" : $"{me.Charge:0.0} · boost {me.Tier}");
            PanelGUI.Value("Speed", $"{me.Speed * 3.6f:0} km/h");
            PanelGUI.Header("Box odds in your place");
            var odds = Race.Odds(race.Place(me), Grid);
            float sum = odds.Sum();
            PanelGUI.Muted(string.Join("  ·  ", odds.Select((o, i) => $"{(ItemKind)(i + 1)} {100f * o / sum:0}%")));
            PanelGUI.End();
        }
    }
}
