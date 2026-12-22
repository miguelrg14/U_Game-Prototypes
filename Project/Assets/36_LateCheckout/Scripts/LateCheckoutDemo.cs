// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Prototypes.Shared;

namespace Prototypes.LateCheckout
{
    /// <summary> A hotel with excellent service, a strict timetable and no way of leaving. There are three </summary>
    [DemoScene("LC_LateCheckout")]
    public class LateCheckoutDemo : MonoBehaviour
    {
        static readonly string[] WayNames = { "Tunnel", "Front door", "Glider" };
        static readonly string[] ZoneNames = { "", "Upper hall", "Lower hall", "Middle hall", "Dining room", "Kitchen", "Theatre", "Terrace", "Room 1", "Your room", "Room 3", "Room 4", "Room 5", "Room 6", "Cellar", "Library", "Lobby", "Office", "Laundry" };
        static readonly Color32[] Coats = { new Color32(58, 52, 66, 255), new Color32(146, 44, 58, 255), new Color32(146, 44, 58, 255), new Color32(62, 92, 122, 255), new Color32(236, 236, 230, 255), new Color32(86, 124, 112, 255) };
        static readonly Color32[] Robes = { new Color32(168, 186, 204, 255), new Color32(204, 178, 196, 255), new Color32(186, 204, 172, 255), new Color32(222, 206, 166, 255), new Color32(182, 172, 210, 255), new Color32(206, 188, 172, 255) };
        static readonly Color32[] Skins = { new Color32(232, 190, 160, 255), new Color32(196, 144, 110, 255), new Color32(140, 96, 72, 255), new Color32(240, 206, 180, 255) };
        static readonly Color32[] Hairs = { new Color32(58, 44, 40, 255), new Color32(150, 102, 62, 255), new Color32(196, 192, 188, 255), new Color32(36, 32, 38, 255) };

        ColumnsView view;
        Columns world;
        ShapeBatch cones, overlay;
        Synth sounds;
        Camera cam;
        Stay stay;
        Employee[] guests;
        Guest guest;
        readonly List<Vector3> points = new List<Vector3>();
        readonly Dictionary<int, float> doors = new Dictionary<int, float>();
        int seed = 1, shownCaught, had, escapes;
        bool autopilot, showPlan = true, showCones = true, wasUsing;
        Way way = Way.Tunnel;
        float clock, pace = 1f, zoom = 21f, overAge, scrape, stepped;
        Vector3 look;
        float[] shownSuspicion;

        void Awake()
        {
            view = new ColumnsView();
            cones = new ShapeBatch();
            overlay = new ShapeBatch { Front = true };
            sounds = Sounds.Create(gameObject);
            cam = Camera.main;
            if (cam != null)
            {
                cam.orthographic = false;
                cam.fieldOfView = 38f;
                cam.nearClipPlane = 0.1f;
                cam.farClipPlane = 200f;
                cam.clearFlags = CameraClearFlags.SolidColor;
                if (cam.GetComponent<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();
            }
            // -lcSeed N, -lcHour H (live until that hour, by itself), -lcWay 1-3, -lcBot, -lcZoom Z, -lcEnd: for pictures
            var args = Environment.GetCommandLineArgs();
            int Number(string flag, int other) { int at = Array.IndexOf(args, flag); return at >= 0 && at + 1 < args.Length && int.TryParse(args[at + 1], out int n) ? n : other; }
            seed = Number("-lcSeed", 1);
            way = (Way)Number("-lcWay", 1);
            zoom = Number("-lcZoom", 21);
            autopilot = Array.IndexOf(args, "-lcBot") >= 0;
            Enter();
            int ticks = Number("-lcTicks", 0);
            bool end = Array.IndexOf(args, "-lcEnd") >= 0;
            for (int k = 0; k < (end ? 40000 : ticks) && stay.Out == Way.None; k++) Advance(true);
            int hold = Number("-lcHold", 0);
            for (int k = 0; k < hold; k++) Advance(false);
            if (ticks > 0 || hold > 0) pace = 0f;
            look = new Vector3(stay.X, 0f, stay.Y);
        }

        void OnDestroy()
        {
            view?.Dispose();
            cones?.Dispose();
            overlay?.Dispose();
            sounds?.Dispose();
        }

        void Enter()
        {
            stay = new Stay(seed);
            guests = Guests.Everybody();
            foreach (var g in guests) g.Start(stay.Hour);
            guest = new Guest(stay, way);
            shownSuspicion = new float[stay.Staff.Length];
            shownCaught = had = 0;
            overAge = 0f;
            doors.Clear();
            look = new Vector3(stay.X, 0f, stay.Y);
            Build();
        }

        void Build()
        {
            var h = stay.Hotel;
            world = new Columns(Hotel.Wide, Hotel.Tall);
            for (int z = 0; z < Hotel.Tall; z++) for (int x = 0; x < Hotel.Wide; x++) world[x, z] = Height(h, x, z);
            view.Build(Hotel.Wide, Hotel.Tall, (x, z) => h[x, z] == Hotel.Door ? 0f : world[x, z], (x, z, top) =>
            {
                byte c = h[x, z];
                if (c == Hotel.Wall) return top ? (new Color32(64, 54, 62, 255), ColumnsView.Pattern.None) : (Paper(h, x, z), ColumnsView.Pattern.None);
                if (c == Hotel.Low && h.Fixtures.Exists(f => f.X == x && f.Y == z)) return (new Color32(122, 84, 62, 255), ColumnsView.Pattern.None);
                if (c == Hotel.Low) return Table(h.At(x, z), top);
                return Ground(h.At(x, z), x, z);
            });
        }

        static float Height(Hotel h, int x, int z)
        {
            if (h[x, z] == Hotel.Wall)
            {
                bool rail = x >= 36 && (z == Hotel.Tall - 1 || x == Hotel.Wide - 1 && z >= 20);
                return rail ? 0.55f : 1.25f;
            }
            if (h[x, z] != Hotel.Low) return h[x, z] == Hotel.Door ? 1.2f : 0f;
            if (h.Fixtures.Exists(f => f.X == x && f.Y == z)) return 0.62f;
            var zone = h.At(x, z);
            return Hotel.Bedroom(zone) ? 0.34f : zone == Zone.Theatre ? 0.32f : 0.52f;
        }

        static Color32 Paper(Hotel h, int x, int z)
        {
            // The wall takes the colour of whatever room it faces, seen from the south
            var zone = h.At(x, z - 1);
            if (zone == Zone.None) zone = h.At(x - 1, z);
            if (zone == Zone.None) zone = h.At(x + 1, z);
            if (Hotel.Bedroom(zone)) return new Color32(132, 158, 150, 255);
            switch (zone)
            {
                case Zone.Dining: return new Color32(190, 150, 96, 255);
                case Zone.Theatre: return new Color32(118, 52, 66, 255);
                case Zone.Kitchen: case Zone.Laundry: return new Color32(196, 206, 202, 255);
                case Zone.Library: case Zone.Office: return new Color32(86, 104, 88, 255);
                case Zone.Cellar: return new Color32(112, 106, 104, 255);
                default: return new Color32(202, 176, 142, 255);
            }
        }

        static (Color32, ColumnsView.Pattern) Ground(Zone zone, int x, int z)
        {
            if (zone == Zone.UpperHall || zone == Zone.LowerHall || zone == Zone.MiddleHall) return (new Color32(148, 48, 56, 255), ColumnsView.Pattern.None);
            if (Hotel.Bedroom(zone)) return (zone == Hotel.Yours ? new Color32(188, 142, 96, 255) : new Color32(160, 124, 92, 255), ColumnsView.Pattern.Planks);
            switch (zone)
            {
                case Zone.Kitchen: case Zone.Laundry: return ((x + z) % 2 == 0 ? new Color32(214, 218, 214, 255) : new Color32(128, 142, 146, 255), ColumnsView.Pattern.None);
                case Zone.Lobby: return ((x + z) % 2 == 0 ? new Color32(226, 214, 192, 255) : new Color32(58, 54, 62, 255), ColumnsView.Pattern.None);
                case Zone.Cellar: return (new Color32(118, 112, 110, 255), ColumnsView.Pattern.Slabs);
                case Zone.Terrace: return (new Color32(176, 170, 156, 255), ColumnsView.Pattern.Slabs);
                case Zone.Theatre: return (new Color32(72, 44, 66, 255), ColumnsView.Pattern.None);
                case Zone.Office: return (new Color32(70, 98, 92, 255), ColumnsView.Pattern.None);
                default: return (new Color32(142, 100, 70, 255), ColumnsView.Pattern.Planks);
            }
        }

        static (Color32, ColumnsView.Pattern) Table(Zone zone, bool top)
        {
            if (Hotel.Bedroom(zone)) return (top ? zone == Hotel.Yours ? new Color32(226, 132, 62, 255) : new Color32(104, 134, 160, 255) : new Color32(98, 70, 56, 255), ColumnsView.Pattern.None);
            switch (zone)
            {
                case Zone.Dining: case Zone.Terrace: return (new Color32(238, 232, 218, 255), ColumnsView.Pattern.None);
                case Zone.Theatre: return (new Color32(178, 50, 58, 255), ColumnsView.Pattern.None);
                case Zone.Kitchen: case Zone.Laundry: return (new Color32(170, 180, 186, 255), ColumnsView.Pattern.None);
                default: return (new Color32(116, 78, 56, 255), top ? ColumnsView.Pattern.Planks : ColumnsView.Pattern.None);
            }
        }

        // ───────────────────────────── Update ─────────────────────────────

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (LabInput.KeyDown(Key.P)) { autopilot = !autopilot; guest = new Guest(stay, way); }
            if (LabInput.KeyDown(Key.N)) { seed++; Enter(); }
            if (LabInput.KeyDown(Key.V)) showCones = !showCones;
            if (LabInput.KeyDown(Key.C)) foreach (var r in Stay.Recipes) if (stay.Combine(r)) { Made(r); break; }
            if (LabInput.KeyDown(Key.U)) stay.Dress();
            if (!LabInput.MouseOverPanel) zoom = Mathf.Clamp(zoom - LabInput.Scroll * 1.5f, 8f, 44f);
            if (stay.Out != Way.None)
            {
                overAge += dt;
                if (overAge > 1.5f && (LabInput.KeyDown(Key.Space) || LabInput.LeftDown && !LabInput.MouseOverPanel) || autopilot && overAge > 6f)
                {
                    if (autopilot) way = (Way)((int)way % 3 + 1);
                    seed++;
                    Enter();
                }
            }
            else
            {
                float fast = LabInput.KeyHeld(Key.T) ? 6f : 1f;
                for (clock += dt * pace * fast; clock >= Stay.Dt; clock -= Stay.Dt) Advance(autopilot);
            }
            for (int k = 0; k < shownSuspicion.Length; k++) shownSuspicion[k] = Mathf.Lerp(shownSuspicion[k], stay.Staff[k].Mood == Mood.Chasing ? 1f : stay.Staff[k].Suspicion, 1f - Mathf.Exp(-dt * 10f));
        }

        void Advance(bool alone)
        {
            if (stay.Out != Way.None) return;
            float x, y;
            bool use;
            if (alone) (x, y, use) = guest.Act();
            else
            {
                float Axis(Key plus, Key plus2, Key minus, Key minus2) => (LabInput.KeyHeld(plus) || LabInput.KeyHeld(plus2) ? 1f : 0f) - (LabInput.KeyHeld(minus) || LabInput.KeyHeld(minus2) ? 1f : 0f);
                x = Axis(Key.D, Key.RightArrow, Key.A, Key.LeftArrow);
                y = Axis(Key.W, Key.UpArrow, Key.S, Key.DownArrow);
                use = LabInput.KeyHeld(Key.E) || LabInput.KeyHeld(Key.Space);
            }
            bool chased = stay.Chased, missed = stay.Missed;
            string plan = Stay.Plan(stay.Hour).name;
            stay.Step(x, y, use);
            foreach (var g in guests) g.Step(stay.Hotel, stay.Hour, Stay.Dt);
            if (Stay.Plan(stay.Hour).name != plan) sounds.Play("bell", 0.6f);
            if (stay.Chased && !chased) sounds.Play("seen", 0.6f);
            if (stay.Missed && !missed) sounds.Play("no", 0.6f);
            if (stay.Caught != shownCaught) { shownCaught = stay.Caught; sounds.Play("caught", 0.7f); }
            if (stay.Carried.Count > had) sounds.Play("item", 0.5f);
            had = stay.Carried.Count;
            if (stay.Walked - stepped > 1.1f || stay.Walked < stepped) { stepped = stay.Walked; sounds.Play("step", 0.25f, 0f, UnityEngine.Random.Range(0.9f, 1.1f)); }
            bool working = use && stay.At != null && stay.Lacks(stay.At) == null;
            if (working && !wasUsing) sounds.Play("open", 0.4f);
            if (working && stay.At.Kind == Kind.Grille && (scrape += Stay.Dt) > 0.3f) { scrape = 0f; sounds.Play("scrape", 0.4f, 0f, UnityEngine.Random.Range(0.8f, 1.2f)); }
            wasUsing = working;
            if (stay.Out == Way.None) return;
            escapes++;
            overAge = 0f;
            sounds.Play("out", 0.8f);
        }

        void Made(Recipe r)
        {
            sounds.Play("make", 0.6f);
            stay.Say($"You made a {r.Makes.ToString().ToLowerInvariant()}");
        }

        // ───────────────────────────── Drawing ─────────────────────────────

        static float Daylight(float hour) => Mathf.Clamp01(Mathf.Min((hour - 5.5f) / 1.8f, (21.2f - hour) / 2f));

        void LateUpdate()
        {
            if (cam == null) return;
            cam.ResetProjectionMatrix();
            var m = cam.projectionMatrix;
            // Off centre by hand: what is shown is centred in the part of the screen the panels leave
            m.m02 -= (PanelGUI.LeftInset - PanelGUI.ScreenWidth) / Screen.width;
            cam.projectionMatrix = m;
            look = Vector3.Lerp(look, new Vector3(stay.X, 0f, stay.Y), 1f - Mathf.Exp(-Time.deltaTime * 5f));
            var target = Vector3.Lerp(look, new Vector3(Hotel.Wide / 2f, 0f, Hotel.Tall / 2f), Mathf.InverseLerp(16f, 40f, zoom));
            var turn = Quaternion.Euler(60f, 0f, 0f);
            cam.transform.SetPositionAndRotation(target - turn * Vector3.forward * zoom, turn);

            float day = Daylight(stay.Hour), low = Mathf.Clamp((stay.Hour - 13.5f) / 7.5f, -1f, 1f);
            var sky = Color.Lerp(new Color(0.03f, 0.035f, 0.07f), new Color(0.32f, 0.42f, 0.5f), day);
            cam.backgroundColor = sky;
            view.Fog(sky, 60f, 160f);
            // The sun crosses from east to west; at night, a little moon
            if (day > 0f) view.Sun(new Vector3(-low * 0.8f, 0.9f - 0.45f * Mathf.Abs(low), -0.4f).normalized, Color.Lerp(new Color(1f, 0.55f, 0.3f), new Color(1.05f, 0.98f, 0.84f), 1f - Mathf.Abs(low)) * day, Color.Lerp(new Color(0.13f, 0.14f, 0.24f), new Color(0.46f, 0.48f, 0.54f), day));
            else view.Sun(new Vector3(0.3f, 0.9f, 0.3f).normalized, new Color(0.05f, 0.07f, 0.13f), new Color(0.12f, 0.13f, 0.22f));

            view.Begin();
            Garden();
            Doors();
            Lamps(day);
            Things();
            for (int k = 0; k < guests.Length; k++) Body(guests[k].X, guests[k].Y, guests[k].Face, guests[k].Walked, Robes[k], Skins[k % 4], Hairs[(k * 3 + 1) % 4], 0, guests[k].Asleep, 0.95f);
            for (int k = 0; k < stay.Staff.Length; k++)
            {
                var s = stay.Staff[k];
                Body(s.X, s.Y, s.Face, s.Walked, Coats[k], Skins[(k * 3) % 4], Hairs[k % 4], k == 4 ? 2 : k == 5 ? 3 : k == 0 ? 4 : 1, s.Asleep, 1.05f);
            }
            if (stay.Out == Way.None) Body(stay.X, stay.Y, stay.Face, stay.Walked, stay.Dressed ? Coats[1] : new Color32(240, 134, 48, 255), Skins[0], new Color32(120, 56, 38, 255), stay.Dressed ? 1 : 0, false, 1f);
            // At night, the nearest one awake carries a torch
            Employee near = null;
            foreach (var s in stay.Staff) if (!s.Asleep && (near == null || Far(s) < Far(near))) near = s;
            if (day < 0.5f && near != null)
            {
                float a = near.Face * Mathf.Deg2Rad;
                view.Torch(new Vector3(near.X + 0.3f * Mathf.Cos(a), 0.95f, near.Y + 0.3f * Mathf.Sin(a)), new Vector3(Mathf.Cos(a), -0.13f, Mathf.Sin(a)).normalized, new Color(1.9f, 1.7f, 1.2f) * (1f - day), 34f, 11f);
            }
            else view.Torch(Vector3.zero, Vector3.forward, Color.black, 1f, 1f);
            view.Render(world);

            cones.Clear();
            if (showCones) foreach (var s in stay.Staff) Cone(s, Array.IndexOf(stay.Staff, s));
            if (autopilot && showPlan) Plan();
            cones.Render();
            overlay.Clear();
            Hud();
            overlay.Render();
        }

        float Far(Employee s) => (s.X - look.x) * (s.X - look.x) + (s.Y - look.z) * (s.Y - look.z);

        void Doors()
        {
            var h = stay.Hotel;
            for (int z = 0; z < Hotel.Tall; z++)
                for (int x = 0; x < Hotel.Wide; x++)
                {
                    if (h[x, z] != Hotel.Door) continue;
                    int id = x + Hotel.Wide * z;
                    bool Close(float ax, float az) => Mathf.Abs(ax - x - 0.5f) < 0.95f && Mathf.Abs(az - z - 0.5f) < 0.95f;
                    bool open = Close(stay.X, stay.Y) || Array.Exists(stay.Staff, s => Close(s.X, s.Y)) || Array.Exists(guests, s => Close(s.X, s.Y));
                    doors.TryGetValue(id, out float a);
                    a = Mathf.MoveTowards(a, open ? 1f : 0f, Mathf.Max(Time.deltaTime, 0.001f) * 5f);
                    doors[id] = a;
                    float height = a > 0.3f ? 0f : 1.2f;
                    if (world[x, z] != height) world[x, z] = height;
                    bool across = h[x - 1, z] == Hotel.Wall || h[x - 1, z] == Hotel.Door; // the wall runs east to west
                    var color = Hotel.Staff(h.At(x, z)) ? new Color32(96, 116, 108, 255) : h.At(x, z) == Hotel.Yours ? new Color32(226, 132, 62, 255) : new Color32(150, 98, 62, 255);
                    var hinge = across ? new Vector3(x + 0.02f, 0f, z + 0.5f) : new Vector3(x + 0.5f, 0f, z + 0.02f);
                    var frame = Matrix4x4.TRS(hinge, Quaternion.Euler(0f, (across ? 0f : -90f) + a * 86f, 0f), Vector3.one);
                    view.Box(frame, new Vector3(0.48f, 0.58f, 0f), new Vector3(0.94f, 1.14f, 0.1f), color);
                    view.Box(frame, new Vector3(0.82f, 0.55f, 0f), new Vector3(0.07f, 0.07f, 0.2f), new Color32(236, 190, 90, 255), 0.2f);
                }
        }

        /// <summary> Lawns, a gravel path and hedges, on the other side of the walls </summary>
        void Garden()
        {
            view.Box(new Vector3(22f, -0.3f, 14f), new Vector3(150f, 0.5f, 120f), new Color32(92, 124, 82, 255));
            view.Box(new Vector3(24.5f, -0.045f, -14f), new Vector3(3.4f, 0.04f, 28f), new Color32(196, 178, 144, 255));
            for (int k = 0; k < 40; k++)
            {
                float along = k % 20 * 4.4f - 20f;
                bool north = k >= 20;
                if (!north && Mathf.Abs(along - 24.5f) < 2.6f) continue;
                view.Box(new Vector3(along, 0.3f, north ? 32f : -4f), new Vector3(3.6f, 0.7f, 1.1f), k % 2 == 0 ? new Color32(58, 98, 62, 255) : new Color32(66, 108, 66, 255));
            }
        }

        static readonly Vector3[] lamps =
        {
            new Vector3(6f, 1.7f, 8f), new Vector3(14f, 1.7f, 8f), new Vector3(29f, 1.7f, 8f), new Vector3(37f, 1.7f, 8f), new Vector3(20.5f, 1.7f, 13f), new Vector3(9f, 1.7f, 18f), new Vector3(26f, 1.7f, 18f), new Vector3(37f, 1.7f, 18f),
            new Vector3(7.5f, 1.8f, 23.5f), new Vector3(19.5f, 1.8f, 24.5f), new Vector3(29.5f, 1.8f, 25.5f), new Vector3(22.5f, 1.8f, 3.5f), new Vector3(12.5f, 1.8f, 4.5f), new Vector3(31.5f, 1.8f, 4.5f), new Vector3(39f, 1.8f, 4.5f), new Vector3(4f, 1.8f, 3.5f), new Vector3(9.5f, 1.7f, 13f),
        };

        void Lamps(float day)
        {
            float night = 1f - day;
            if (night < 0.05f) return;
            var order = new List<Vector3>(lamps);
            order.Sort((a, b) => ((a - look).sqrMagnitude).CompareTo((b - look).sqrMagnitude));
            bool late = stay.Hour >= 22f || stay.Hour < 6f;
            for (int k = 0; k < ColumnsView.MaxLamps && k < order.Count; k++)
            {
                bool hall = Mathf.Abs(order[k].z - 8f) < 0.5f || Mathf.Abs(order[k].z - 18f) < 0.5f || Mathf.Abs(order[k].x - 20.5f) < 0.2f;
                float power = late ? hall ? 0.55f : 0.16f : 1f;
                view.AddLamp(order[k], 7.5f, new Color(1.25f, 0.82f, 0.45f) * (night * power));
            }
            foreach (var l in lamps) view.Box(new Vector3(l.x, 0.02f, l.z), new Vector3(0.22f, 0.02f, 0.22f), new Color32(255, 210, 130, 255), 0.4f * night);
        }

        void Things()
        {
            var h = stay.Hotel;
            for (int k = 0; k < 6; k++)
            {
                float x = new[] { 1f, 7f, 13f, 23f, 29f, 35f }[k];
                view.Box(new Vector3(x + 1f, 0.4f, 15.65f), new Vector3(1.5f, 0.16f, 0.5f), new Color32(244, 240, 230, 255));
            }
            foreach (var f in h.Fixtures)
            {
                var at = new Vector3(f.X + 0.5f, 0f, f.Y + 0.5f);
                bool hot = stay.At == f && stay.Out == Way.None;
                float glow = hot ? 0.35f + 0.15f * Mathf.Sin(Time.time * 6f) : 0f;
                switch (f.Kind)
                {
                    case Kind.Drawer:
                    case Kind.Chest:
                        // The front looks to where one can stand
                        int k = 0;
                        for (int i = 0; i < 4; i++) if (h.Walk(f.X + Hotel.Dx[i], f.Y + Hotel.Dy[i])) { k = i; break; }
                        for (int i = 3; i >= 0; i--) if (h.Walk(f.X + Hotel.Dx[i], f.Y + Hotel.Dy[i])) { k = i; break; }
                        var way = new Vector3(Hotel.Dx[k], 0f, Hotel.Dy[k]);
                        var frame = Matrix4x4.TRS(at, Quaternion.LookRotation(way), Vector3.one);
                        var wood = f.Kind == Kind.Chest ? new Color32(226, 132, 62, 255) : new Color32(168, 116, 78, 255);
                        float open = hot && stay.Busy || hot && f.Work > 0f ? 0.22f : 0f;
                        for (int d = 0; d < 2; d++)
                        {
                            view.Box(frame, new Vector3(0f, 0.17f + 0.27f * d, 0.46f + (d == 1 ? open : 0f)), new Vector3(0.82f, 0.22f, 0.12f), wood, glow);
                            view.Box(frame, new Vector3(0f, 0.17f + 0.27f * d, 0.54f + (d == 1 ? open : 0f)), new Vector3(0.18f, 0.05f, 0.06f), new Color32(236, 190, 90, 255), 0.15f + glow);
                        }
                        view.Box(frame, new Vector3(0f, 0.65f, 0f), new Vector3(0.96f, 0.07f, 0.96f), f.Known && f.Inside.Count == 0 ? new Color32(110, 84, 70, 255) : wood, glow);
                        break;
                    case Kind.KeyBoard:
                        view.Box(at + new Vector3(-0.45f, 0.8f, 0f), new Vector3(0.08f, 0.5f, 0.7f), new Color32(78, 54, 46, 255), glow);
                        for (int i = 0; i < 3; i++) view.Box(at + new Vector3(-0.38f, 0.78f, -0.2f + 0.2f * i), new Vector3(0.05f, 0.22f, 0.06f), new Color32(248, 204, 96, 255), 0.5f + glow);
                        break;
                    case Kind.Grille:
                        float gone = f.Work / f.Needs;
                        view.Box(at + new Vector3(-0.47f, 0.45f, 0f), new Vector3(0.06f, 0.9f, 0.9f), new Color32(16, 14, 18, 255));
                        for (int i = 0; i < 12; i++)
                            if (i >= gone * 12f) view.Box(at + new Vector3(-0.42f, 0.12f + 0.22f * (i / 3), -0.3f + 0.3f * (i % 3) + (i / 3 % 2) * 0.05f), new Vector3(0.1f, 0.2f, 0.27f), new Color32(158, 92, 74, 255), glow);
                        break;
                    case Kind.FrontDoor:
                        for (int i = -1; i <= 1; i += 2) { view.Box(at + new Vector3(i * 0.45f, 0.65f, -0.46f), new Vector3(0.86f, 1.3f, 0.12f), new Color32(56, 92, 84, 255), glow); view.Box(at + new Vector3(i * 0.12f, 0.6f, -0.36f), new Vector3(0.07f, 0.3f, 0.08f), new Color32(248, 204, 96, 255), 0.4f + glow); }
                        view.Box(at + new Vector3(0f, 0.012f, 0.15f), new Vector3(1.5f, 0.02f, 0.8f), new Color32(120, 60, 60, 255));
                        break;
                    default:
                        view.Box(at + new Vector3(0.42f, 0.62f, 0f), new Vector3(0.1f, 0.1f, 1.6f), new Color32(236, 200, 120, 255), 0.2f + glow);
                        break;
                }
            }
            // The stage, and a palm in each corner of the lobby
            view.Box(new Vector3(29.5f, 0.12f, 26.3f), new Vector3(8f, 0.24f, 1.2f), new Color32(150, 104, 72, 255), 0f, ColumnsView.Pattern.Planks);
            foreach (var p in new[] { new Vector3(18.5f, 0f, 5.5f), new Vector3(1.5f, 0f, 17.4f), new Vector3(42.4f, 0f, 17.5f), new Vector3(36.5f, 0f, 26.5f) })
            {
                view.Box(p + Vector3.up * 0.15f, new Vector3(0.36f, 0.3f, 0.36f), new Color32(186, 104, 72, 255));
                for (int k = 0; k < 6; k++)
                {
                    var leaf = Matrix4x4.TRS(p + Vector3.up * 0.55f, Quaternion.Euler(-28f, k * 60f + 4f * Mathf.Sin(Time.time + k), 0f), Vector3.one);
                    view.Box(leaf, new Vector3(0f, 0f, 0.26f), new Vector3(0.12f, 0.03f, 0.5f), k % 2 == 0 ? new Color32(78, 142, 82, 255) : new Color32(98, 166, 92, 255));
                }
            }
        }

        /// <summary> Hat: none, porter's cap, cook's hat, maid's band, bald manager </summary>
        void Body(float x, float y, float face, float walked, Color32 coat, Color32 skin, Color32 hair, int hat, bool asleep, float tall)
        {
            var at = new Vector3(x, 0f, y);
            view.AddBody(at, 0.42f);
            float swing = Mathf.Sin(walked * 5.2f) * 24f, breath = Mathf.Sin(Time.time * 2f + x) * 0.008f;
            var turn = Quaternion.Euler(0f, 90f - face, 0f);
            var m = Matrix4x4.TRS(at, turn * Quaternion.Euler(asleep ? 12f : 0f, 0f, 0f), Vector3.one);
            Color32 dark = Color32.Lerp(coat, new Color32(20, 18, 28, 255), 0.45f);
            for (int k = -1; k <= 1; k += 2)
            {
                var leg = m * Matrix4x4.TRS(new Vector3(k * 0.1f, 0.38f * tall, 0f), Quaternion.Euler(k * swing, 0f, 0f), Vector3.one);
                view.Box(leg, new Vector3(0f, -0.17f * tall, 0f), new Vector3(0.14f, 0.36f * tall, 0.16f), dark);
                view.Box(leg, new Vector3(0f, -0.34f * tall, 0.05f), new Vector3(0.15f, 0.08f, 0.26f), new Color32(34, 28, 34, 255));
                var arm = m * Matrix4x4.TRS(new Vector3(k * 0.27f, 0.8f * tall, 0f), Quaternion.Euler(-k * swing * 0.9f, 0f, k * 5f), Vector3.one);
                view.Box(arm, new Vector3(0f, -0.17f, 0f), new Vector3(0.12f, 0.38f, 0.14f), coat);
                view.Box(arm, new Vector3(0f, -0.38f, 0f), new Vector3(0.1f, 0.09f, 0.11f), skin);
            }
            view.Box(m, new Vector3(0f, 0.62f * tall + breath, 0f), new Vector3(0.42f, 0.5f * tall, 0.26f), coat);
            view.Box(m, new Vector3(0f, 0.42f * tall, 0f), new Vector3(0.44f, 0.08f, 0.28f), dark);
            view.Box(m, new Vector3(0f, 0.68f * tall, 0.135f), new Vector3(0.05f, 0.3f, 0.02f), hat == 0 ? dark : new Color32(248, 204, 96, 255));
            var head = m * Matrix4x4.TRS(new Vector3(0f, 0.88f * tall + breath, 0f), Quaternion.Euler(asleep ? 26f : 0f, 0f, 0f), Vector3.one);
            view.Box(head, new Vector3(0f, 0.17f, 0f), new Vector3(0.32f, 0.32f, 0.3f), skin);
            view.Box(head, new Vector3(0f, 0.15f, 0.165f), new Vector3(0.06f, 0.07f, 0.05f), Color32.Lerp(skin, new Color32(170, 90, 70, 255), 0.3f));
            if (hat != 4) { view.Box(head, new Vector3(0f, 0.32f, -0.02f), new Vector3(0.35f, 0.1f, 0.34f), hair); view.Box(head, new Vector3(0f, 0.2f, -0.15f), new Vector3(0.35f, 0.26f, 0.09f), hair); }
            else view.Box(head, new Vector3(0f, 0.13f, -0.13f), new Vector3(0.35f, 0.14f, 0.12f), hair);
            for (int k = -1; k <= 1; k += 2) view.Box(head, new Vector3(k * 0.075f, 0.2f, 0.152f), asleep ? new Vector3(0.07f, 0.015f, 0.01f) : new Vector3(0.045f, 0.06f, 0.01f), new Color32(30, 26, 34, 255));
            if (hat == 1) { view.Box(head, new Vector3(0f, 0.42f, 0f), new Vector3(0.3f, 0.14f, 0.3f), coat); view.Box(head, new Vector3(0f, 0.37f, 0f), new Vector3(0.36f, 0.04f, 0.36f), new Color32(248, 204, 96, 255), 0.2f); }
            if (hat == 2) { view.Box(head, new Vector3(0f, 0.44f, 0f), new Vector3(0.3f, 0.2f, 0.3f), coat); view.Box(head, new Vector3(0f, 0.6f, 0f), new Vector3(0.4f, 0.16f, 0.4f), coat); }
            if (hat == 3) { view.Box(head, new Vector3(0f, 0.4f, 0.08f), new Vector3(0.34f, 0.09f, 0.08f), new Color32(248, 248, 244, 255)); view.Box(m, new Vector3(0f, 0.52f * tall, 0.14f), new Vector3(0.34f, 0.42f, 0.02f), new Color32(248, 248, 244, 255)); }
            if (!asleep) return;
            for (int k = 0; k < 3; k++)
            {
                float t = Mathf.Repeat(Time.time * 0.4f + k / 3f + x, 1f);
                view.Box(at + new Vector3(0.2f + 0.25f * t, 1.3f + 0.7f * t, 0f), Vector3.one * (0.05f + 0.06f * t) * (1f - t), new Color32(210, 220, 255, 255), 0.6f);
            }
        }

        void Cone(Employee s, int k)
        {
            if (s.Asleep) return;
            const int Rays = 26;
            float hot = shownSuspicion[k], reach = stay.Reach;
            var c = hot < 0.5f ? Color.Lerp(new Color(0.9f, 0.95f, 1f, 0.13f), new Color(1f, 0.75f, 0.15f, 0.3f), hot * 2f) : Color.Lerp(new Color(1f, 0.75f, 0.15f, 0.3f), new Color(1f, 0.12f, 0.08f, 0.42f), hot * 2f - 1f);
            var from = new Vector3(s.X, 0.03f, s.Y);
            Vector3 last = from;
            for (int i = 0; i <= Rays; i++)
            {
                float a = (s.Face + Mathf.Lerp(-Employee.HalfAngle, Employee.HalfAngle, (float)i / Rays)) * Mathf.Deg2Rad, dx = Mathf.Cos(a), dy = Mathf.Sin(a), far = 0.4f;
                while (far < reach && stay.Hotel.Sees(s.X, s.Y, s.X + dx * far, s.Y + dy * far)) far += 0.2f;
                var at = from + new Vector3(dx, 0f, dy) * Mathf.Min(far, reach);
                if (i > 0)
                {
                    points.Clear();
                    points.Add(from); points.Add(last); points.Add(at);
                    cones.ConvexPolygon(points, c);
                }
                last = at;
            }
            if (hot < 0.04f) return;
            // How sure they are, over their heads
            var over = new Vector3(s.X, 1.75f, s.Y);
            var right = cam.transform.right * 0.36f;
            cones.ThickLine(over - right, over + right, 0.12f, new Color(0f, 0f, 0f, 0.6f));
            cones.ThickLine(over - right, over - right + right * 2f * hot, 0.09f, new Color(c.r, c.g, c.b, 1f));
        }

        void Plan()
        {
            var g = guest.Ghost;
            float t = (stay.Ticks - g.Start) * Stay.Dt / Ghost.Tick;
            for (int k = Mathf.Max(0, (int)t); k < g.Path.Count; k++)
            {
                int cell = g.Path[k];
                var at = new Vector3(cell % Hotel.Wide + 0.5f, 0.05f, cell / Hotel.Wide + 0.5f);
                if (k > 0 && g.Path[k - 1] != cell) Spot(at, 0.09f, new Color(0.4f, 1f, 0.7f, 0.75f));
                else if (k > 0) Spot(at, 0.09f + 0.02f * Mathf.Min(12, k - (int)t) * 0.5f, new Color(1f, 0.85f, 0.3f, 0.12f)); // waits there
            }
            // Where it will be in two seconds, and what will be watched by then
            int soon = Mathf.Min((int)t + 8, g.Path.Count - 1);
            if (soon > 0) Spot(new Vector3(g.Path[soon] % Hotel.Wide + 0.5f, 0.06f, g.Path[soon] / Hotel.Wide + 0.5f), 0.3f, new Color(0.4f, 1f, 0.7f, 0.5f));
            int tick = Mathf.Clamp((int)t + 8, 0, Ghost.Ticks - 1);
            for (int cell = 0; cell < Ghost.Cells; cell++)
            {
                float seen = g.Seen[tick * Ghost.Cells + cell];
                if (seen <= 0f) continue;
                var at = new Vector3(cell % Hotel.Wide, 0.02f, cell / Hotel.Wide);
                points.Clear();
                points.Add(at + new Vector3(0.4f, 0f, 0.4f)); points.Add(at + new Vector3(0.4f, 0f, 0.6f)); points.Add(at + new Vector3(0.6f, 0f, 0.6f)); points.Add(at + new Vector3(0.6f, 0f, 0.4f));
                cones.ConvexPolygon(points, new Color(1f, 0.3f, 0.2f, 0.25f + 0.45f * seen));
            }
        }

        void Spot(Vector3 at, float r, Color c)
        {
            points.Clear();
            for (int k = 0; k < 14; k++) points.Add(at + new Vector3(Mathf.Cos(k * Mathf.PI / 7f), 0f, -Mathf.Sin(k * Mathf.PI / 7f)) * r);
            cones.ConvexPolygon(points, c);
        }

        // ───────────────────────────── On the glass ─────────────────────────────

        Vector2 pin;
        float scale = 1f;

        /// <summary> A point of the screen, ten units high, as a place just in front of the camera </summary>
        Vector3 G(float x, float y)
        {
            Vector2 p = pin + new Vector2(x, y) * scale;
            float unit = Screen.height / 10f, middle = (PanelGUI.LeftInset + Screen.width - PanelGUI.ScreenWidth) / 2f;
            return cam.ScreenToWorldPoint(new Vector3(middle + p.x * unit, Screen.height / 2f + p.y * unit, 1f));
        }

        void P(Color32 color, params float[] xy)
        {
            points.Clear();
            for (int k = 0; k < xy.Length; k += 2) points.Add(G(xy[k], xy[k + 1]));
            overlay.ConvexPolygon(points, color);
        }

        void B(float x, float y, float w, float h, Color32 c) => P(c, x - w / 2f, y - h / 2f, x - w / 2f, y + h / 2f, x + w / 2f, y + h / 2f, x + w / 2f, y - h / 2f);

        void E(float x, float y, float rx, float ry, Color32 c)
        {
            points.Clear();
            for (int k = 0; k < 20; k++) points.Add(G(x + rx * Mathf.Cos(k * Mathf.PI / 10f), y - ry * Mathf.Sin(k * Mathf.PI / 10f)));
            overlay.ConvexPolygon(points, c);
        }

        void S(float ax, float ay, float bx, float by, float w, Color32 c)
        {
            float dx = bx - ax, dy = by - ay, l = Mathf.Sqrt(dx * dx + dy * dy), nx = -dy / l * w / 2f, ny = dx / l * w / 2f;
            P(c, ax + nx, ay + ny, bx + nx, by + ny, bx - nx, by - ny, ax - nx, ay - ny);
        }

        void Hud()
        {
            float half = 5f * Screen.width / Screen.height * PanelGUI.FreeScreenFraction;
            // The day as a band, with now in the middle of it all
            pin = new Vector2(0f, 4.62f);
            scale = 1f;
            float w = Mathf.Min(8.6f, 2f * half - 0.4f);
            B(0f, -0.14f, w + 0.12f, 0.86f, new Color32(22, 20, 30, 240));
            for (int k = 0; k < 96; k++)
            {
                float hour = (7f + k * 0.25f) % 24f;
                var plan = Stay.Plan(hour);
                var c = plan.zone == Hotel.Yours ? new Color32(62, 66, 112, 255) : plan.must ? new Color32(204, 104, 74, 255) : plan.zone == Zone.Theatre ? new Color32(142, 84, 132, 255) : new Color32(96, 146, 112, 255);
                B(-w / 2f + (k + 0.5f) * w / 96f, 0.14f, w / 96f + 0.004f, 0.16f, c);
            }
            float now = -w / 2f + w * Mathf.Repeat(stay.Hour - 7f, 24f) / 24f;
            P(new Color32(255, 244, 220, 255), now, 0.04f, now - 0.09f, 0.28f, now + 0.09f, 0.28f);
            // Pockets
            for (int k = 0; k < Stay.Pockets; k++)
            {
                pin = new Vector2((k - (Stay.Pockets - 1) / 2f) * 0.86f, -4.4f);
                scale = 1f;
                B(0f, 0f, 0.8f, 0.86f, new Color32(22, 20, 30, 240));
                if (k >= stay.Carried.Count) continue;
                B(0f, 0f, 0.74f, 0.8f, stay.Dressed && stay.Carried[k] == Item.Uniform ? new Color32(120, 70, 60, 255) : new Color32(52, 50, 66, 255));
                pin += new Vector2(0f, 0.08f);
                scale = 0.58f;
                Icon(stay.Carried[k]);
            }
            if (stay.At == null || stay.Out != Way.None || stay.At.Work <= 0f) return;
            var p = cam.WorldToScreenPoint(new Vector3(stay.At.X + 0.5f, 1.1f, stay.At.Y + 0.5f));
            pin = new Vector2((p.x - (PanelGUI.LeftInset + Screen.width - PanelGUI.ScreenWidth) / 2f) / (Screen.height / 10f), (p.y - Screen.height / 2f) / (Screen.height / 10f));
            scale = 1f;
            B(0f, 0f, 1.1f, 0.16f, new Color32(22, 20, 30, 230));
            float done = stay.At.Work / stay.At.Needs;
            B(-0.52f + 0.52f * done, 0f, 1.04f * done, 0.1f, new Color32(255, 200, 90, 255));
        }

        void Icon(Item i)
        {
            Color32 steel = new Color32(196, 204, 214, 255), wood = new Color32(166, 114, 76, 255), gold = new Color32(248, 204, 96, 255), dark = new Color32(34, 30, 40, 255), red = new Color32(196, 62, 66, 255), white = new Color32(244, 240, 230, 255);
            switch (i)
            {
                case Item.Spoon: S(-0.35f, -0.4f, 0.12f, 0.12f, 0.1f, steel); E(0.24f, 0.26f, 0.17f, 0.22f, steel); break;
                case Item.Fork: S(-0.35f, -0.42f, 0.08f, 0.06f, 0.1f, steel); for (int k = 0; k < 3; k++) S(0f + 0.1f * k, 0.16f - 0.1f * k, 0.22f + 0.1f * k, 0.44f - 0.1f * k, 0.06f, steel); S(-0.02f, 0.18f, 0.22f, -0.06f, 0.08f, steel); break;
                case Item.Soap: B(0f, -0.05f, 0.8f, 0.42f, new Color32(238, 172, 186, 255)); B(0f, 0f, 0.5f, 0.16f, new Color32(250, 206, 214, 255)); for (int k = 0; k < 3; k++) E(0.2f + 0.13f * k, 0.3f + 0.08f * (k % 2), 0.07f, 0.07f, white); break;
                case Item.Poker: S(-0.4f, -0.42f, 0.34f, 0.32f, 0.09f, new Color32(110, 112, 126, 255)); S(0.34f, 0.32f, 0.44f, 0.12f, 0.08f, new Color32(110, 112, 126, 255)); E(-0.4f, -0.42f, 0.11f, 0.11f, gold); break;
                case Item.Cord: for (int k = 0; k < 3; k++) { E(0f, -0.22f + 0.2f * k, 0.38f, 0.14f, new Color32(150, 60, 80, 255)); E(0f, -0.18f + 0.2f * k, 0.32f, 0.09f, new Color32(206, 96, 112, 255)); } S(0.3f, -0.2f, 0.4f, -0.5f, 0.08f, gold); break;
                case Item.Sheet: B(0f, -0.2f, 0.86f, 0.2f, white); B(0f, 0f, 0.82f, 0.18f, new Color32(214, 220, 228, 255)); B(0f, 0.18f, 0.86f, 0.18f, white); break;
                case Item.Umbrella: S(0f, 0.3f, 0f, -0.4f, 0.06f, wood); S(0f, -0.4f, 0.14f, -0.42f, 0.06f, wood); P(new Color32(72, 88, 140, 255), -0.48f, 0f, -0.3f, 0.32f, 0f, 0.46f, 0.3f, 0.32f, 0.48f, 0f); break;
                case Item.Lamp: B(0f, -0.4f, 0.4f, 0.12f, dark); E(0f, -0.06f, 0.22f, 0.3f, new Color32(255, 224, 140, 255)); P(new Color32(244, 130, 50, 255), -0.08f, -0.24f, 0f, 0.08f, 0.08f, -0.24f); B(0f, 0.26f, 0.3f, 0.1f, dark); S(-0.14f, 0.3f, 0f, 0.48f, 0.05f, dark); S(0f, 0.48f, 0.14f, 0.3f, 0.05f, dark); break;
                case Item.Uniform: P(new Color32(146, 44, 58, 255), -0.3f, -0.42f, -0.3f, 0.1f, -0.16f, 0.36f, 0.16f, 0.36f, 0.3f, 0.1f, 0.3f, -0.42f); S(-0.26f, 0.24f, -0.48f, -0.16f, 0.16f, new Color32(120, 34, 48, 255)); S(0.26f, 0.24f, 0.48f, -0.16f, 0.16f, new Color32(120, 34, 48, 255)); for (int k = 0; k < 3; k++) E(0f, 0.16f - 0.2f * k, 0.045f, 0.045f, gold); break;
                case Item.Candle: B(0f, -0.1f, 0.22f, 0.6f, white); E(0f, 0.32f, 0.08f, 0.14f, new Color32(255, 180, 70, 255)); E(0f, -0.42f, 0.32f, 0.08f, gold); break;
                case Item.Novel: B(0f, 0f, 0.6f, 0.8f, new Color32(70, 120, 126, 255)); B(-0.24f, 0f, 0.1f, 0.8f, new Color32(48, 88, 94, 255)); B(0.06f, 0.16f, 0.34f, 0.14f, gold); break;
                case Item.Crowbar: S(-0.4f, -0.42f, 0.28f, 0.3f, 0.12f, red); S(0.28f, 0.3f, 0.46f, 0.26f, 0.12f, red); S(-0.4f, -0.42f, -0.46f, -0.24f, 0.1f, red); break;
                case Item.Mould: B(0f, 0f, 0.86f, 0.5f, new Color32(238, 172, 186, 255)); E(-0.2f, 0f, 0.13f, 0.13f, new Color32(186, 112, 130, 255)); S(-0.1f, 0f, 0.32f, 0f, 0.07f, new Color32(186, 112, 130, 255)); S(0.26f, 0f, 0.26f, -0.13f, 0.07f, new Color32(186, 112, 130, 255)); break;
                case Item.Key: E(-0.26f, 0.12f, 0.21f, 0.21f, gold); E(-0.26f, 0.12f, 0.1f, 0.1f, dark); S(-0.1f, 0.04f, 0.42f, -0.24f, 0.1f, gold); S(0.26f, -0.16f, 0.18f, -0.34f, 0.09f, gold); S(0.4f, -0.22f, 0.32f, -0.4f, 0.09f, gold); break;
                default: P(white, -0.52f, 0.06f, 0f, 0.4f, 0f, 0.02f); P(new Color32(206, 214, 226, 255), 0f, 0.4f, 0.52f, 0.06f, 0f, 0.02f); S(-0.5f, 0.06f, 0.02f, -0.4f, 0.04f, wood); S(0.5f, 0.06f, -0.02f, -0.4f, 0.04f, wood); break;
            }
        }

        void Label(float x, float y, float w, float h, string text, int size, Color color, TextAnchor anchor = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Bold)
        {
            float unit = Screen.height / 10f, middle = (PanelGUI.LeftInset + Screen.width - PanelGUI.ScreenWidth) / 2f;
            var s = LabSkin.Label(100, 1f, style, color, anchor);
            s.fontSize = Mathf.Max(6, Mathf.RoundToInt(size * unit / 90f));
            GUI.Label(new Rect(middle + (x - w / 2f) * unit, Screen.height / 2f - (y + h / 2f) * unit, w * unit, h * unit), text, s);
        }

        void OnGUI()
        {
            float sc = OverlayScale.Current;
            GUI.skin = LabSkin.Get(sc);
            var plan = Stay.Plan(stay.Hour);
            var cream = new Color(1f, 0.95f, 0.85f);
            var zone = stay.Hotel.At((int)stay.X, (int)stay.Y);
            bool wrong = !Stay.Allowed(zone, stay.Hour);
            float half = 5f * Screen.width / Screen.height * PanelGUI.FreeScreenFraction, w = Mathf.Min(8.6f, 2f * half - 0.4f);
            Label(-w / 2f + 1.6f, 4.3f, 3.2f, 0.4f, $"Day {stay.Day}, {(int)stay.Hour:00}:{(int)(stay.Hour % 1f * 60f) / 5 * 5:00}   {plan.name}", 19, cream, TextAnchor.MiddleLeft);
            Label(w / 2f - 2.2f, 4.3f, 4.4f, 0.4f, wrong ? $"{ZoneNames[(int)zone]}: you should not be here" : ZoneNames[(int)zone], 19, wrong ? new Color(1f, 0.5f, 0.36f) : new Color(0.7f, 0.95f, 0.75f), TextAnchor.MiddleRight);
            for (int k = 0; k < stay.Carried.Count; k++) Label((k - (Stay.Pockets - 1) / 2f) * 0.86f, -4.7f, 0.9f, 0.3f, stay.Carried[k].ToString(), 12, cream);
            if (stay.Out == Way.None)
            {
                if (stay.SaidAge < 4f) Label(0f, 3.62f, w, 0.5f, stay.Said, 22, new Color(1f, 0.93f, 0.7f, Mathf.Clamp01(4f - stay.SaidAge)));
                if (stay.At != null && !autopilot)
                {
                    var p = cam.WorldToScreenPoint(new Vector3(stay.At.X + 0.5f, 1.5f, stay.At.Y + 0.5f));
                    var s = LabSkin.Label(15, sc, FontStyle.Bold, cream, TextAnchor.MiddleCenter);
                    GUI.Label(new Rect(p.x - 130f * sc, Screen.height - p.y - 14f * sc, 260f * sc, 28f * sc), $"Hold E: {Verb(stay.At)}", s);
                }
            }
            else
            {
                float a = Mathf.Clamp01(overAge);
                float unit = Screen.height / 10f, middle = (PanelGUI.LeftInset + Screen.width - PanelGUI.ScreenWidth) / 2f;
                LabSkin.DrawRounded(new Rect(middle - 3.6f * unit, 3.2f * unit, 7.2f * unit, 2.7f * unit), 12f * sc, new Color(0.08f, 0.07f, 0.11f, 0.92f * a));
                Label(0f, 1.25f, 7f, 0.6f, stay.Out == Way.Tunnel ? "Out through the cellar" : stay.Out == Way.Door ? "Out through the front door" : "Out over the railing", 36, new Color(1f, 0.93f, 0.75f, a));
                Label(0f, 0.5f, 6.6f, 0.8f, stay.Out == Way.Tunnel ? "The tunnel came out among vines. It smelled of rain, and nobody rang a bell." : stay.Out == Way.Door ? "The concierge said good evening. So did you. Then there was a street." : "The sheet filled, the umbrella held. Down in the hotel they were counting, and one was missing.", 20, new Color(1f, 1f, 1f, 0.85f * a), TextAnchor.MiddleCenter, FontStyle.Normal);
                Label(0f, -0.3f, 7f, 0.4f, $"Day {stay.Day}, {(int)stay.Hour:00}:{(int)(stay.Hour % 1f * 60f) / 5 * 5:00}  ·  walked back {stay.Caught} times  ·  Space for another stay", 17, new Color(1f, 1f, 1f, 0.6f * a));
            }
            Panel();
        }

        static string Verb(Fixture f) => f.Kind switch
        {
            Kind.Drawer => "look inside", Kind.Chest => "your chest", Kind.KeyBoard => "take the key's shape", Kind.Grille => "loosen the bricks", Kind.FrontDoor => "open", _ => "jump",
        };

        void Panel()
        {
            PanelGUI.Begin();
            PanelGUI.Title("Late Checkout", "Three ways out of a hotel");
            PanelGUI.Header("Put together (C)");
            foreach (var r in Stay.Recipes)
            {
                bool can = true;
                string parts = "";
                foreach (var i in r.From) { can &= stay.Has(i); parts += (parts == "" ? "" : " + ") + (stay.Has(i) ? i.ToString() : i.ToString().ToLowerInvariant() + "?"); }
                if (can) { if (PanelGUI.Button($"Make: {r.Makes}")) { stay.Combine(r); Made(r); } }
                else PanelGUI.Value(r.Makes.ToString(), stay.Has(r.Makes) ? "made" : parts);
            }
            if (stay.Has(Item.Uniform) && PanelGUI.Button(stay.Dressed ? "Take the uniform off (U)" : "Put the uniform on (U)")) stay.Dress();

            PanelGUI.Header("Ways out");
            PanelGUI.Value("Cellar", "a tool and a lamp");
            PanelGUI.Value("Front door", "a key and a uniform");
            PanelGUI.Value("Terrace", "something that glides");
            PanelGUI.Value("Walked back to your room", stay.Caught.ToString());
            PanelGUI.Value("Escapes", escapes.ToString());

            PanelGUI.Header("Autopilot");
            bool was = autopilot;
            autopilot = PanelGUI.Toggle("Escape by itself (P)", autopilot);
            var before = way;
            way = (Way)(PanelGUI.Toolbar((int)way - 1, WayNames) + 1);
            if (autopilot != was || way != before) guest = new Guest(stay, way);
            if (autopilot)
            {
                showPlan = PanelGUI.Toggle("Show what it foresees", showPlan);
                PanelGUI.Value("After", guest.Doing);
                PanelGUI.Value("Plans made", guest.Plans.ToString());
                PanelGUI.Value("Squares and moments looked at", $"{guest.Ghost.Opened:N0}");
            }
            showCones = PanelGUI.Toggle("Show what they see (V)", showCones);
            PanelGUI.Header("Settings");
            pace = PanelGUI.Slider("Speed of time (hold T: ×6)", pace, 0f, 6f, "0.0");
            zoom = PanelGUI.Slider("Distance (wheel)", zoom, 8f, 44f, "0");
            sounds.Volume = PanelGUI.Slider("Sound", sounds.Volume, 0f, 1f, "0.00");
            if (PanelGUI.Button("Another stay (N)")) { seed++; Enter(); }
            PanelGUI.End();
        }
    }
}
