// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Prototypes.Shared;

namespace Prototypes.Racing
{
    /// <summary> Top-down race against three AI drivers: grip-limited cars, a racing line, braking points and whiskers </summary>
    [DemoScene("RC_Racing")]
    public class RacingDemo : MonoBehaviour
    {
        const float Dt = 1f / 120f;

        Race race;
        Track track;
        float accumulator;
        bool autopilot, followCamera = true, showSensors = true;
        int laps = 3;
        float bestLap = float.MaxValue, lapStart;
        int lastLap;
        readonly List<Vector3> line = new List<Vector3>();
        readonly List<Vector3> poly = new List<Vector3>();
        readonly List<(Vector2 at, float age)> skids = new List<(Vector2, float)>();

        ShapeBatch shapes;
        Camera2D camera2D;
        Vector2 view;
        float viewAngle;

        void Awake()
        {
            shapes = new ShapeBatch();
            var cam = Camera.main;
            if (cam != null)
            {
                if (!cam.TryGetComponent(out camera2D)) camera2D = cam.gameObject.AddComponent<Camera2D>();
                camera2D.AllowPan = false;
                cam.backgroundColor = new Color32(86, 140, 70, 255);
            }
            bestLap = PlayerPrefs.GetFloat("Prototypes.Racing.BestLap", float.MaxValue);
            autopilot = Array.IndexOf(Environment.GetCommandLineArgs(), "-rcBot") >= 0;
            track = Track.Default();
            NewRace();
        }

        void OnDestroy() => shapes?.Dispose();

        void NewRace()
        {
            race = new Race(track, laps, 4, true);
            lastLap = 1;
            lapStart = 0f;
            skids.Clear();
            view = race.Racers[0].Car.Position;
        }

        Racer Player => race.Racers[0];

        void Update()
        {
            if (LabInput.KeyDown(Key.P)) autopilot = !autopilot;
            if (LabInput.KeyDown(Key.C)) followCamera = !followCamera;
            if (LabInput.KeyDown(Key.R) || race.State == RaceState.Finished && autopilot && Time.frameCount % 400 == 0) NewRace();

            float throttle = LabInput.KeyHeld(Key.W) || LabInput.KeyHeld(Key.UpArrow) ? 1f : 0f;
            float brake = LabInput.KeyHeld(Key.S) || LabInput.KeyHeld(Key.DownArrow) || LabInput.KeyHeld(Key.Space) ? 1f : 0f;
            float steer = (LabInput.KeyHeld(Key.A) || LabInput.KeyHeld(Key.LeftArrow) ? 1f : 0f) - (LabInput.KeyHeld(Key.D) || LabInput.KeyHeld(Key.RightArrow) ? 1f : 0f);
            Player.Driver = autopilot || Player.Progress.FinishTime.HasValue ? Player.Driver ?? new AiDriver() : null;

            accumulator = Mathf.Min(accumulator + Time.deltaTime, 0.1f);
            while (accumulator >= Dt)
            {
                accumulator -= Dt;
                race.Step(throttle, brake, steer, Dt);
            }

            int lap = Player.Progress.CompletedLaps;
            if (lap >= lastLap && race.State != RaceState.Countdown)
            {
                float time = race.Clock - lapStart;
                if (!autopilot && time < bestLap)
                {
                    bestLap = time;
                    PlayerPrefs.SetFloat("Prototypes.Racing.BestLap", bestLap);
                }
                lapStart = race.Clock;
                lastLap = lap + 1;
            }

            foreach (var r in race.Racers)
                if (Mathf.Abs(r.Car.LateralAcceleration) > Car.Grip * 0.97f && r.Car.Speed > 10f || r.Car.OnGrass && r.Car.Speed > 5f)
                    skids.Add((r.Car.Position, 0f));
            for (int i = skids.Count - 1; i >= 0; i--)
            {
                var (at, age) = skids[i];
                age += Time.deltaTime;
                if (age > 4f) skids.RemoveAt(i);
                else skids[i] = (at, age);
            }

            if (camera2D != null)
            {
                if (followCamera)
                {
                    float k = 1f - Mathf.Exp(-Time.deltaTime * 4f);
                    view = Vector2.Lerp(view, Player.Car.Position + Player.Car.Forward * Player.Car.Speed * 0.6f, k);
                    float zoom = 22f + Player.Car.Speed * 0.6f;
                    camera2D.View = new Rect(view.x - zoom * 1.6f, view.y - zoom, zoom * 3.2f, zoom * 2f);
                }
                else camera2D.View = new Rect(-72f, -50f, 144f, 110f);
            }
        }

        void LateUpdate()
        {
            shapes.Clear();
            // Kerbs, tarmac, centre dashes
            int n = 360;
            float step = track.Length / n;
            for (int i = 0; i < n; i++)
            {
                float s0 = i * step, s1 = s0 + step;
                Vector2 a = track.PointAt(s0), b = track.PointAt(s1);
                Vector2 na = track.NormalAt(s0), nb = track.NormalAt(s1);
                float half = track.Width * 0.5f;
                Quad(a + na * (half + 1f), b + nb * (half + 1f), b - nb * (half + 1f), a - na * (half + 1f), (i / 3) % 2 == 0 ? new Color(0.9f, 0.2f, 0.2f) : Color.white);
                Quad(a + na * half, b + nb * half, b - nb * half, a - na * half, new Color(0.3f, 0.31f, 0.34f));
                if (i % 4 < 2) shapes.ThickLine(a, b, 0.25f, new Color(1f, 1f, 1f, 0.5f));
            }
            // Start line, chequered
            for (int k = -4; k < 4; k++)
            {
                Vector2 p = track.PointAt(race.StartS) + track.NormalAt(race.StartS) * (k + 0.5f) * track.Width / 8f;
                shapes.Disc(p, 0.5f, k % 2 == 0 ? Color.white : Color.black, 4);
            }
            foreach (var (at, age) in skids) shapes.Disc(at, 0.35f, new Color(0.1f, 0.1f, 0.1f, 0.35f * (1f - age / 4f)), 6);

            foreach (var r in race.Racers)
            {
                var car = r.Car;
                Vector2 f = car.Forward, side = new Vector2(-f.y, f.x);
                Quad(car.Position + f * 2.2f + side * 1f, car.Position - f * 2f + side * 1.1f, car.Position - f * 2f - side * 1.1f, car.Position + f * 2.2f - side * 1f, r.Color);
                Quad(car.Position + f * 0.9f + side * 0.75f, car.Position - f * 0.6f + side * 0.8f, car.Position - f * 0.6f - side * 0.8f, car.Position + f * 0.9f - side * 0.75f, new Color(0.15f, 0.2f, 0.3f));
                if (car.Brake > 0.1f)
                {
                    shapes.Disc(car.Position - f * 2f + side * 0.7f, 0.25f, new Color(1f, 0.1f, 0.1f));
                    shapes.Disc(car.Position - f * 2f - side * 0.7f, 0.25f, new Color(1f, 0.1f, 0.1f));
                }
                if (showSensors && r.Driver != null)
                {
                    for (int w = 0; w < AiDriver.WhiskerAngles.Length; w++)
                    {
                        float h = car.Heading + AiDriver.WhiskerAngles[w];
                        Vector2 dir = new Vector2(Mathf.Cos(h), Mathf.Sin(h));
                        float hit = r.Driver.Whiskers[w];
                        float length = hit > 0f ? (1f - hit) * AiDriver.WhiskerLength : AiDriver.WhiskerLength;
                        shapes.Line(car.Position + f * 2f, car.Position + dir * length, hit > 0f ? new Color(1f, 0.3f, 0.3f, 0.9f) : new Color(0.4f, 1f, 0.4f, 0.4f));
                    }
                }
            }
            shapes.Render();
        }

        void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color color)
        {
            poly.Clear();
            poly.Add(a);
            poly.Add(b);
            poly.Add(c);
            poly.Add(d);
            shapes.ConvexPolygon(poly, color);
        }

        static string Clock(float t) => t >= float.MaxValue * 0.5f ? "—" : $"{(int)(t / 60f)}:{t % 60f:00.00}";

        void OnGUI()
        {
            var style = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(26 * PanelGUI.Scale), wordWrap = false };
            style.normal.textColor = Color.white;
            float centre = (Screen.width - PanelGUI.ScreenWidth + PanelGUI.LeftInset) / 2f;
            GUI.Label(new Rect(centre - 300f, 12f * PanelGUI.Scale, 600f, 36f * PanelGUI.Scale),
                $"P{race.Position(Player)} / {race.Racers.Count}   ·   lap {Player.Progress.Lap(race.Laps)} / {race.Laps}   ·   {Player.Car.Speed * 3.6f:0} km/h", style);
            if (race.State == RaceState.Countdown)
            {
                style.fontSize = Mathf.RoundToInt(70 * PanelGUI.Scale);
                GUI.Label(new Rect(centre - 200f, Screen.height * 0.35f, 400f, 100f), Mathf.CeilToInt(-race.Clock).ToString(), style);
            }
            else if (Player.Progress.FinishTime.HasValue)
            {
                style.fontSize = Mathf.RoundToInt(40 * PanelGUI.Scale);
                GUI.Label(new Rect(centre - 300f, Screen.height * 0.35f, 600f, 60f), $"FINISHED P{race.Position(Player)} · R", style);
            }

            PanelGUI.Begin();
            PanelGUI.Title("Racing", "Grip, a racing line and AI drivers");
            PanelGUI.Header("Standings");
            int place = 1;
            foreach (var r in race.Standings())
            {
                string state = r.Progress.FinishTime.HasValue ? Clock(r.Progress.FinishTime.Value) : $"lap {r.Progress.Lap(race.Laps)} · cp {r.Progress.CheckpointsPassed % RaceProgress.Checkpoints}";
                PanelGUI.Value($"{place++}. {r.Name}", state, r.Color);
            }
            PanelGUI.Header("Your car");
            PanelGUI.Value("Lap time · best", $"{Clock(Mathf.Max(0f, race.Clock - lapStart))} · {Clock(bestLap)}");
            PanelGUI.Value("Sideways load", $"{Mathf.Abs(Player.Car.LateralAcceleration) / 9.81f:0.00} g of {Car.Grip / 9.81f:0.00} g", Mathf.Abs(Player.Car.LateralAcceleration) > Car.Grip * 0.97f ? new Color(1f, 0.5f, 0.4f) : (Color?)null);
            PanelGUI.Value("Surface", Player.Car.OnGrass ? "grass" : "tarmac");
            PanelGUI.Value("Top speed", $"{Car.TopSpeed * 3.6f:0} km/h");
            PanelGUI.Muted("Past the grip limit the car runs wide instead of turning tighter. The AI brakes so that every corner " +
                           "in sight can still be taken: v ≤ √(v_corner² + 2·a·d).");
            PanelGUI.Header("Race");
            int newLaps = PanelGUI.IntSlider("Laps", laps, 1, 10);
            if (newLaps != laps)
            {
                laps = newLaps;
                NewRace();
            }
            autopilot = PanelGUI.Toggle("Autopilot (P)", autopilot);
            followCamera = PanelGUI.Toggle("Follow camera (C)", followCamera);
            showSensors = PanelGUI.Toggle("Show AI whiskers", showSensors);
            if (PanelGUI.Button("Restart (R)")) NewRace();
            PanelGUI.End();
        }
    }
}
