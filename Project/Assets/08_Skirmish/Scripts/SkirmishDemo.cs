// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Prototypes.Shared;

namespace Prototypes.Skirmish
{
    /// <summary> A small real-time strategy skirmish against an AI commander </summary>
    [DemoScene("SK_Skirmish")]
    public class SkirmishDemo : MonoBehaviour
    {
        const float Dt = 1f / 60f;
        const float Look = 1.5f; // units are drawn larger than they collide, to read at this zoom

        Battle battle;
        Commander enemy, helper;
        float accumulator, speed = 1f;
        bool autopilot, showVision = true;
        readonly List<Unit> selected = new List<Unit>();
        Vector2? dragStart;
        Vector2 mouseWorld;
        readonly List<(Vector2 from, Vector2 to, float age, bool shell)> flashes = new List<(Vector2, Vector2, float, bool)>();
        readonly List<(Vector2 at, float age)> marks = new List<(Vector2, float)>();
        readonly List<Vector3> poly = new List<Vector3>();

        ShapeBatch shapes;
        Camera2D camera2D;
        Camera cam;

        static readonly Color[] TeamColors = { new Color(0.3f, 0.6f, 1f), new Color(1f, 0.38f, 0.32f) };

        void Awake()
        {
            shapes = new ShapeBatch();
            cam = Camera.main;
            if (cam != null)
            {
                if (!cam.TryGetComponent(out camera2D)) camera2D = cam.gameObject.AddComponent<Camera2D>();
                camera2D.AllowPan = false;
                camera2D.View = new Rect(-2f, -2f, Battle.Width + 4f, Battle.Height + 4f);
                cam.backgroundColor = new Color32(120, 150, 92, 255);
            }
            autopilot = Array.IndexOf(Environment.GetCommandLineArgs(), "-skBot") >= 0;
            if (autopilot) speed = 3f; // the bot flag is for captures: get to the fighting sooner
            NewBattle();
        }

        void OnDestroy() => shapes?.Dispose();

        void NewBattle()
        {
            battle = new Battle();
            enemy = new Commander(1);
            helper = new Commander(0);
            selected.Clear();
            battle.Fired += (u, at) => flashes.Add((u.Position, at, 0f, u.Kind == UnitKind.Artillery));
            battle.Died += u => marks.Add((u.Position, 0f));
        }

        void Update()
        {
            if (LabInput.KeyDown(Key.P)) autopilot = !autopilot;
            if (LabInput.KeyDown(Key.Digit1)) battle.Train(0, UnitKind.Worker);
            if (LabInput.KeyDown(Key.Digit2)) battle.Train(0, UnitKind.Soldier);
            if (LabInput.KeyDown(Key.Digit3)) battle.Train(0, UnitKind.Artillery);
            if (LabInput.KeyDown(Key.R) || battle.Winner >= 0 && autopilot && Time.frameCount % 400 == 0) NewBattle();

            if (cam != null)
            {
                mouseWorld = cam.ScreenToWorldPoint(LabInput.MousePosition);
                if (!LabInput.MouseOverPanel)
                {
                    if (LabInput.LeftDown) dragStart = mouseWorld;
                    if (LabInput.RightDown && selected.Count > 0)
                    {
                        battle.Command(selected, mouseWorld);
                        marks.Add((mouseWorld, -1f));
                    }
                }
                if (LabInput.LeftUp && dragStart.HasValue)
                {
                    selected.Clear();
                    if ((mouseWorld - dragStart.Value).magnitude < 0.5f)
                    {
                        var u = battle.UnitAt(mouseWorld);
                        if (u != null && u.Team == 0 && u.Kind != UnitKind.Base) selected.Add(u);
                    }
                    else selected.AddRange(Selection.Box(battle.Units, 0, dragStart.Value, mouseWorld));
                    dragStart = null;
                }
            }
            selected.RemoveAll(u => u.Dead);

            accumulator = Mathf.Min(accumulator + Time.deltaTime * speed, 0.25f);
            while (accumulator >= Dt)
            {
                accumulator -= Dt;
                enemy.Think(battle, Dt);
                if (autopilot) helper.Think(battle, Dt);
                battle.Step(Dt);
            }
            for (int i = flashes.Count - 1; i >= 0; i--)
            {
                var f = flashes[i];
                f.age += Time.deltaTime * speed;
                if (f.age > (f.shell ? 0.9f : 0.12f)) flashes.RemoveAt(i);
                else flashes[i] = f;
            }
            for (int i = marks.Count - 1; i >= 0; i--)
            {
                var (at, age) = marks[i];
                age += Time.deltaTime;
                if (age > 1f || age > -0.5f && age < 0f) marks.RemoveAt(i);
                else marks[i] = (at, age);
            }
        }

        void Shape(Vector2 c, float r, int sides, float angle, Color color)
        {
            poly.Clear();
            for (int i = 0; i < sides; i++)
            {
                float a = angle + i * Mathf.PI * 2f / sides;
                poly.Add(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r);
            }
            shapes.ConvexPolygon(poly, color);
        }

        void LateUpdate()
        {
            shapes.Clear();
            shapes.FillRect(new Rect(0f, 0f, Battle.Width, Battle.Height), new Color(0.5f, 0.62f, 0.38f));
            for (int x = 0; x <= Battle.Width; x += 10) shapes.Line(new Vector2(x, 0f), new Vector2(x, Battle.Height), new Color(0f, 0f, 0f, 0.06f));
            for (int y = 0; y <= Battle.Height; y += 10) shapes.Line(new Vector2(0f, y), new Vector2(Battle.Width, y), new Color(0f, 0f, 0f, 0.06f));

            foreach (var c in battle.Crystals)
            {
                if (c.Amount <= 0) continue;
                float size = 0.6f + 1.2f * Mathf.Sqrt(c.Amount / (float)(Battle.CrystalAmount * 2));
                Shape(c.Position + new Vector2(-0.6f, 0.3f), size * 0.7f, 4, 0f, new Color(0.45f, 0.85f, 0.95f));
                Shape(c.Position, size, 4, 0f, new Color(0.6f, 0.95f, 1f));
                Shape(c.Position + new Vector2(0.7f, -0.2f), size * 0.6f, 4, 0f, new Color(0.35f, 0.75f, 0.9f));
            }

            if (showVision)
                foreach (var u in selected) shapes.Circle(u.Position, u.VisionRadius, new Color(1f, 1f, 1f, 0.25f));

            foreach (var u in battle.Units)
            {
                Color team = TeamColors[u.Team];
                switch (u.Kind)
                {
                    case UnitKind.Base:
                        shapes.FillRect(new Rect(u.Position.x - 2.5f, u.Position.y - 2.5f, 5f, 5f), team * 0.7f + new Color(0f, 0f, 0f, 0.3f));
                        shapes.FillRect(new Rect(u.Position.x - 1.6f, u.Position.y - 1.6f, 3.2f, 3.2f), team);
                        break;
                    case UnitKind.Worker:
                        shapes.Disc(u.Position, u.Radius * Look, team);
                        if (u.Carrying > 0) Shape(u.Position + new Vector2(0f, 0.6f), 0.3f, 4, 0f, new Color(0.6f, 0.95f, 1f));
                        break;
                    case UnitKind.Soldier:
                        Shape(u.Position, u.Radius * 1.2f * Look, 3, Mathf.PI / 2f, team);
                        break;
                    default:
                        shapes.FillRect(new Rect(u.Position.x - 0.6f * Look, u.Position.y - 0.6f * Look, 1.2f * Look, 1.2f * Look), team);
                        shapes.ThickLine(u.Position, u.Position + new Vector2(u.Team == 0 ? 0.9f : -0.9f, 0.5f) * Look, 0.25f, team * 0.6f + new Color(0f, 0f, 0f, 0.4f));
                        break;
                }
                if (selected.Contains(u)) shapes.Circle(u.Position, u.Radius * Look + 0.35f, new Color(1f, 1f, 1f, 0.9f));
                if (u.Health < u.Stats.Health)
                {
                    float w = Mathf.Max(1.2f, u.Radius * 2f);
                    var bar = new Rect(u.Position.x - w / 2f, u.Position.y + u.Radius + 0.3f, w, 0.18f);
                    shapes.FillRect(bar, new Color(0f, 0f, 0f, 0.5f));
                    shapes.FillRect(new Rect(bar.x, bar.y, w * u.Health / u.Stats.Health, bar.height), Color.Lerp(new Color(1f, 0.2f, 0.2f), new Color(0.3f, 1f, 0.3f), u.Health / u.Stats.Health));
                }
            }

            foreach (var (from, to, age, shell) in flashes)
            {
                if (!shell)
                {
                    shapes.Line(from, to, new Color(1f, 1f, 0.7f, 0.8f));
                    continue;
                }
                float t = age / 0.9f;
                Vector2 p = Vector2.Lerp(from, to, t) + Vector2.up * Mathf.Sin(t * Mathf.PI) * 3f;
                shapes.Disc(p, 0.25f, new Color(0.15f, 0.15f, 0.15f));
            }
            foreach (var s in battle.Shells) shapes.Circle(s.To, s.Splash, new Color(1f, 0.4f, 0.2f, 0.25f + 0.5f * s.Age / s.Flight));
            foreach (var (at, age) in marks)
            {
                if (age < 0f) shapes.Circle(at, 0.4f + (1f + age) * 0.8f, new Color(0.4f, 1f, 0.4f, -age));
                else shapes.Disc(at, 0.3f + age * 1.5f, new Color(1f, 0.6f, 0.2f, 1f - age));
            }
            if (dragStart.HasValue)
            {
                var min = Vector2.Min(dragStart.Value, mouseWorld);
                var max = Vector2.Max(dragStart.Value, mouseWorld);
                var r = new Rect(min, max - min);
                shapes.FillRect(r, new Color(0.4f, 1f, 0.4f, 0.12f));
                shapes.Rect(r, new Color(0.4f, 1f, 0.4f, 0.8f));
            }
            shapes.Render();
        }

        string Describe(Unit u) => u.Order switch
        {
            Order.Harvest => u.Phase switch
            {
                HarvestPhase.ToNode => "going to the crystals",
                HarvestPhase.Waiting => $"waiting, {u.Node?.Spots.PlaceInQueue(u) + 1} in the queue",
                HarvestPhase.Gathering => $"mining {u.Timer:0.0} s",
                _ => $"carrying {u.Carrying} home",
            },
            Order.Attack => "attacking",
            Order.AttackMove => u.Visible.Count > 0 ? "fighting on the way" : "attack-moving",
            Order.Move => "moving",
            _ => u.Visible.Count > 0 ? "fighting" : "idle",
        };

        void OnGUI()
        {
            var style = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(24 * PanelGUI.Scale), wordWrap = false };
            style.normal.textColor = Color.white;
            float centre = (Screen.width - PanelGUI.ScreenWidth + PanelGUI.LeftInset) / 2f;
            GUI.Label(new Rect(centre - 300f, 8f * PanelGUI.Scale, 600f, 34f * PanelGUI.Scale), $"◆ {battle.Resources[0]}   ·   {(int)(battle.Time / 60f)}:{(int)(battle.Time % 60f):00}", style);
            if (battle.Winner >= 0)
            {
                style.fontSize = Mathf.RoundToInt(40 * PanelGUI.Scale);
                GUI.Label(new Rect(centre - 300f, Screen.height * 0.4f, 600f, 60f), battle.Winner == 0 ? "VICTORY · R" : "DEFEAT · R", style);
            }

            PanelGUI.Begin();
            PanelGUI.Title("Skirmish", "Harvest, train, attack an AI commander");
            PanelGUI.Header("Your base");
            PanelGUI.Value("Crystals", battle.Resources[0].ToString(), new Color(0.6f, 0.95f, 1f));
            PanelGUI.Value("Workers · soldiers · artillery", $"{battle.Count(0, UnitKind.Worker)} · {battle.Count(0, UnitKind.Soldier)} · {battle.Count(0, UnitKind.Artillery)}");
            PanelGUI.Value("Base", $"{battle.Bases[0].Health:0} / {UnitStats.Of(UnitKind.Base).Health:0}");
            GUILayout.BeginHorizontal();
            foreach (var (kind, key) in new[] { (UnitKind.Worker, 1), (UnitKind.Soldier, 2), (UnitKind.Artillery, 3) })
                if (GUILayout.Button($"{key} {kind} {UnitStats.Of(kind).Cost}")) battle.Train(0, kind);
            GUILayout.EndHorizontal();
            if (battle.Queue[0].Count > 0)
                PanelGUI.Value("Training", $"{battle.Queue[0][0]} {battle.Training[0] / UnitStats.Of(battle.Queue[0][0]).BuildTime:P0}" + (battle.Queue[0].Count > 1 ? $" (+{battle.Queue[0].Count - 1})" : ""));

            PanelGUI.Header("Selection");
            if (selected.Count == 0) PanelGUI.Muted("Drag a box or click a unit. Right click: move, attack, or send workers to a crystal. Soldiers fight anything they see on the way.");
            else if (selected.Count == 1) PanelGUI.Value(selected[0].Kind.ToString(), Describe(selected[0]));
            else PanelGUI.Value($"{selected.Count} units", Describe(selected[0]));

            PanelGUI.Header("Enemy commander");
            PanelGUI.Value("Plan", enemy.Plan);
            PanelGUI.Value("Army · next attack at", $"{battle.Count(1, UnitKind.Soldier) + battle.Count(1, UnitKind.Artillery)} · {enemy.AttackSize}");
            PanelGUI.Value("Base", $"{battle.Bases[1].Health:0} / {UnitStats.Of(UnitKind.Base).Health:0}");

            PanelGUI.Header("Vision matrix");
            PanelGUI.Value("Pairs measured this step", $"{battle.Vision.PairsMeasured} of {battle.Units.FindAll(u => u.Team == 0).Count * battle.Units.FindAll(u => u.Team == 1).Count}");
            PanelGUI.Muted("Rows are your units and columns the enemy's: each pair is measured once for both, and only when it is close on both axes.");
            showVision = PanelGUI.Toggle("Show the sight of the selection", showVision);
            speed = PanelGUI.Slider("Game speed", speed, 0.5f, 4f, "0.0×");
            autopilot = PanelGUI.Toggle("Autopilot: a commander plays for you (P)", autopilot);
            if (PanelGUI.Button("New battle (R)")) NewBattle();
            PanelGUI.End();
        }
    }
}
