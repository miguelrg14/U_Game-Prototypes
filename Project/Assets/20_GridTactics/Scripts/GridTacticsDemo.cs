// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using Prototypes.Shared;

namespace Prototypes.GridTactics
{
    /// <summary> Turn-based tactics on a square map: terrain costs and cover, ranges, counterattacks, and a machine side that weighs threat </summary>
    [DemoScene("GT_GridTactics")]
    public class GridTacticsDemo : MonoBehaviour
    {
        Battle battle;
        int seed = Environment.TickCount & 0xffff, mapSeed;
        bool autopilot, showThreat;
        float stepTimer, stepDelay = 0.55f, endTimer;
        readonly Tactician tactician = new Tactician();

        // The player's unit in hand: picked, maybe moved (and not yet acting), with its starting tile to step back to
        Unit picked;
        bool pickedMoved;
        int fromX, fromY;
        Dictionary<(int x, int y), int> reach;

        readonly Dictionary<Unit, Vector2> shown = new Dictionary<Unit, Vector2>();
        readonly List<(Vector2 at, string text, Color color, float age)> floaters = new List<(Vector2, string, Color, float)>();
        readonly List<string> log = new List<string>();
        readonly Dictionary<Unit, float> flash = new Dictionary<Unit, float>();
        int[,] threat;

        ShapeBatch shapes;
        Camera2D camera2D;

        static readonly Color[] TeamColors = { new Color(0.28f, 0.52f, 0.95f), new Color(0.9f, 0.3f, 0.27f) };
        static readonly string[] TeamNames = { "Blue", "Red" };

        void Awake()
        {
            shapes = new ShapeBatch();
            var cam = Camera.main;
            if (cam != null)
            {
                if (!cam.TryGetComponent(out camera2D)) camera2D = cam.gameObject.AddComponent<Camera2D>();
                cam.backgroundColor = new Color32(28, 32, 40, 255);
                camera2D.AllowPan = false;
                camera2D.View = new Rect(-0.7f, -1.0f, Battle.W + 1.4f, Battle.H + 1.8f);
            }
            autopilot = Array.IndexOf(Environment.GetCommandLineArgs(), "-gtBot") >= 0;
            if (autopilot)
            {
                seed = 1;
                showThreat = true;
                stepDelay = 0.3f;
            }
            NewBattle();
        }

        void OnDestroy() => shapes?.Dispose();

        void NewBattle()
        {
            mapSeed = seed++;
            battle = Battle.Generate(mapSeed);
            shown.Clear();
            foreach (var u in battle.Units) shown[u] = new Vector2(u.X + 0.5f, u.Y + 0.5f);
            floaters.Clear();
            log.Clear();
            flash.Clear();
            Drop();
            endTimer = 0f;
            Log($"New map {mapSeed}. Blue moves first.");
            Rethreat();
        }

        void Log(string line)
        {
            log.Add(line);
            if (log.Count > 7) log.RemoveAt(0);
        }

        void Rethreat() => threat = battle.Threat(0);

        bool HumanTurn => !autopilot && battle.Team == 0 && !battle.Over;

        // ───────────────────────────── Update ─────────────────────────────

        void Update()
        {
            float dt = Time.deltaTime;
            for (int i = floaters.Count - 1; i >= 0; i--)
            {
                var f = floaters[i];
                f.age += dt;
                if (f.age > 1.1f) floaters.RemoveAt(i);
                else floaters[i] = f;
            }
            foreach (var u in flash.Keys.ToList()) flash[u] = Mathf.Max(0f, flash[u] - dt * 3f);
            foreach (var u in battle.Units)
                shown[u] = Vector2.MoveTowards(shown[u], new Vector2(u.X + 0.5f, u.Y + 0.5f), dt * 9f);

            if (LabInput.KeyDown(Key.N)) NewBattle();
            if (LabInput.KeyDown(Key.P))
            {
                autopilot = !autopilot;
                Drop();
            }
            if (LabInput.KeyDown(Key.T)) showThreat = !showThreat;

            if (battle.Over)
            {
                endTimer += dt;
                if (autopilot && endTimer > 3f) NewBattle();
                return;
            }

            if (HumanTurn)
            {
                if (LabInput.KeyDown(Key.Enter) || LabInput.KeyDown(Key.E)) EndTurn();
                if (LabInput.KeyDown(Key.W) && picked != null) WaitPicked();
                if (LabInput.RightDown) StepBack();
                if (LabInput.LeftDown && !LabInput.MouseOverPanel) Click();
                return;
            }

            // The machine's turn, one order at a time so it can be followed
            if (Moving()) return;
            stepTimer -= dt;
            if (stepTimer > 0f) return;
            stepTimer = stepDelay;
            var order = tactician.Next(battle);
            if (order == null) EndTurn();
            else Carry(order);
        }

        bool Moving()
        {
            foreach (var u in battle.Units)
                if ((shown[u] - new Vector2(u.X + 0.5f, u.Y + 0.5f)).sqrMagnitude > 0.0001f) return true;
            return false;
        }

        void EndTurn()
        {
            Drop();
            battle.EndTurn();
            Rethreat();
            stepTimer = stepDelay;
            if (battle.Over) Log(battle.Winner == 2 ? "Both armies fell." : $"{TeamNames[battle.Winner]} wins on turn {battle.Turn}.");
            else Log($"Turn {battle.Turn}: {TeamNames[battle.Team]} moves.");
        }

        void Carry(Order o)
        {
            battle.Move(o.Unit, o.X, o.Y);
            if (o.Target != null) Strike(o.Unit, o.Target);
            else battle.Wait(o.Unit);
            Log($"{TeamNames[o.Unit.Team]} {o.Unit.Stats.Name} {o.Why}");
            Rethreat();
        }

        void Strike(Unit u, Unit target)
        {
            var f = battle.Act(u, target);
            var at = new Vector2(target.X + 0.5f, target.Y + 0.9f);
            if (u.Stats.Heals)
            {
                floaters.Add((at, $"+{-f.Dealt}", new Color(0.45f, 1f, 0.5f), 0f));
                return;
            }
            flash[target] = 1f;
            floaters.Add((at, f.Kills ? $"-{f.Dealt}  KO" : $"-{f.Dealt}", Color.white, 0f));
            if (f.Counter)
            {
                flash[u] = 1f;
                floaters.Add((new Vector2(u.X + 0.5f, u.Y + 0.9f), f.Dies ? $"-{f.Taken}  KO" : $"-{f.Taken}", new Color(1f, 0.8f, 0.6f), 0f));
            }
            if (battle.Over) Log($"{TeamNames[battle.Winner]} wins on turn {battle.Turn}.");
        }

        // ───────────────────────────── Player input ─────────────────────────────

        void Drop()
        {
            picked = null;
            pickedMoved = false;
            reach = null;
        }

        void Pick(Unit u)
        {
            picked = u;
            pickedMoved = false;
            fromX = u.X;
            fromY = u.Y;
            reach = battle.Reach(u);
        }

        void StepBack()
        {
            if (picked == null) return;
            if (pickedMoved)
            {
                // Taking back a move that was not followed by an action
                picked.X = fromX;
                picked.Y = fromY;
                picked.Moved = false;
                Pick(picked);
            }
            else Drop();
        }

        void WaitPicked()
        {
            battle.Wait(picked);
            Drop();
            Rethreat();
        }

        (int x, int y) Mouse()
        {
            Vector2 w = camera2D.Camera.ScreenToWorldPoint(LabInput.MousePosition);
            return (Mathf.FloorToInt(w.x), Mathf.FloorToInt(w.y));
        }

        void Click()
        {
            var (x, y) = Mouse();
            if (!Battle.Inside(x, y))
            {
                StepBack();
                return;
            }
            var there = battle.At(x, y);
            if (picked == null)
            {
                if (there != null && there.Team == 0 && !there.Acted) Pick(there);
                return;
            }
            if (there != null && battle.Targets(picked, picked.X, picked.Y).Contains(there))
            {
                Strike(picked, there);
                Drop();
                Rethreat();
                return;
            }
            if (!pickedMoved && there != null && there != picked && (there.Team != 0 || picked.Stats.Heals))
            {
                // Clicking a target out of reach from here: walk to the best tile to act on it from, then act
                var spot = BestSpotFor(picked, there);
                if (spot.HasValue)
                {
                    battle.Move(picked, spot.Value.x, spot.Value.y);
                    Strike(picked, there);
                    Drop();
                    Rethreat();
                    return;
                }
            }
            if (there == picked)
            {
                if (pickedMoved) WaitPicked();
                else Drop();
                return;
            }
            if (!pickedMoved && reach.ContainsKey((x, y)))
            {
                battle.Move(picked, x, y);
                pickedMoved = true;
                if (!battle.Targets(picked, x, y).Any()) WaitPicked();
                return;
            }
            if (there != null && there.Team == 0 && !there.Acted && !pickedMoved) Pick(there);
        }

        (int x, int y)? BestSpotFor(Unit u, Unit target)
        {
            (int, int)? best = null;
            float bestScore = float.MinValue;
            foreach (var (x, y) in reach.Keys)
            {
                if (!battle.Targets(u, x, y).Contains(target)) continue;
                var f = u.Stats.Heals ? default : battle.Predict(u, x, y, target);
                float s = -f.Taken * 2f + Battle.Cover(battle.Map[x, y]) - threat[x, y] * 0.1f;
                if (s > bestScore)
                {
                    bestScore = s;
                    best = (x, y);
                }
            }
            return best;
        }

        // ───────────────────────────── Drawing ─────────────────────────────

        readonly List<Vector3> poly = new List<Vector3>();

        void Poly(Color c, params Vector2[] points)
        {
            poly.Clear();
            foreach (var p in points) poly.Add(p);
            shapes.ConvexPolygon(poly, c);
        }

        void LateUpdate()
        {
            shapes.Clear();
            for (int x = 0; x < Battle.W; x++)
                for (int y = 0; y < Battle.H; y++)
                    Tile(x, y);

            int maxThreat = 1;
            if (showThreat && threat != null)
            {
                foreach (int t in threat) maxThreat = Mathf.Max(maxThreat, t);
                for (int x = 0; x < Battle.W; x++)
                    for (int y = 0; y < Battle.H; y++)
                        if (threat[x, y] > 0 && Battle.Passable(battle.Map[x, y]))
                            shapes.FillRect(new Rect(x + 0.04f, y + 0.04f, 0.92f, 0.92f), new Color(1f, 0.15f, 0.1f, 0.05f + 0.22f * threat[x, y] / maxThreat));
            }

            if (picked != null)
            {
                if (!pickedMoved)
                {
                    var hit = new HashSet<(int, int)>();
                    foreach (var (x, y) in reach.Keys)
                    {
                        shapes.FillRect(new Rect(x + 0.06f, y + 0.06f, 0.88f, 0.88f), new Color(0.3f, 0.6f, 1f, 0.35f));
                        foreach (var t in battle.Targets(picked, x, y)) hit.Add((t.X, t.Y));
                    }
                    foreach (var (x, y) in hit) Frame(x, y, picked.Stats.Heals ? new Color(0.4f, 1f, 0.5f) : new Color(1f, 0.35f, 0.3f), 0.05f);
                }
                else
                    foreach (var t in battle.Targets(picked, picked.X, picked.Y))
                        Frame(t.X, t.Y, picked.Stats.Heals ? new Color(0.4f, 1f, 0.5f) : new Color(1f, 0.35f, 0.3f), 0.07f);
                Frame(picked.X, picked.Y, Color.white, 0.06f);
            }

            foreach (var u in battle.Units)
                if (u.Alive) Token(u);
            shapes.Render();
        }

        void Frame(int x, int y, Color c, float w)
        {
            shapes.FillRect(new Rect(x + 0.04f, y + 0.04f, 0.92f, w), c);
            shapes.FillRect(new Rect(x + 0.04f, y + 0.96f - w, 0.92f, w), c);
            shapes.FillRect(new Rect(x + 0.04f, y + 0.04f, w, 0.92f), c);
            shapes.FillRect(new Rect(x + 0.96f - w, y + 0.04f, w, 0.92f), c);
        }

        void Tile(int x, int y)
        {
            var t = battle.Map[x, y];
            // A little variation per tile so the ground does not look flat
            float n = ((x * 73 + y * 151 + mapSeed * 7) % 13) / 13f * 0.04f;
            var ground = new Color(0.36f + n, 0.52f + n, 0.3f + n);
            shapes.FillRect(new Rect(x, y, 1f, 1f), ground * 0.85f + new Color(0, 0, 0, 1));
            shapes.FillRect(new Rect(x + 0.02f, y + 0.02f, 0.96f, 0.96f), ground);
            var c = new Vector2(x + 0.5f, y + 0.5f);
            switch (t)
            {
                case Terrain.Forest:
                    foreach (var o in new[] { new Vector2(-0.2f, -0.12f), new Vector2(0.18f, -0.2f), new Vector2(0.02f, 0.16f) })
                    {
                        var p = c + o;
                        shapes.FillRect(new Rect(p.x - 0.03f, p.y - 0.2f, 0.06f, 0.1f), new Color(0.35f, 0.24f, 0.15f));
                        Poly(new Color(0.15f, 0.36f, 0.18f), p + new Vector2(0f, 0.24f), p + new Vector2(0.17f, -0.12f), p + new Vector2(-0.17f, -0.12f));
                    }
                    break;
                case Terrain.Hill:
                    shapes.FillRect(new Rect(x + 0.02f, y + 0.02f, 0.96f, 0.96f), new Color(0.62f, 0.56f, 0.38f));
                    Poly(new Color(0.5f, 0.44f, 0.29f), c + new Vector2(-0.4f, -0.3f), c + new Vector2(-0.05f, 0.25f), c + new Vector2(0.3f, -0.3f));
                    Poly(new Color(0.56f, 0.5f, 0.33f), c + new Vector2(-0.05f, -0.3f), c + new Vector2(0.2f, 0.08f), c + new Vector2(0.44f, -0.3f));
                    break;
                case Terrain.Water:
                    shapes.FillRect(new Rect(x, y, 1f, 1f), new Color(0.18f, 0.38f, 0.62f));
                    for (int k = 0; k < 2; k++)
                    {
                        float wy = y + 0.3f + k * 0.4f + Mathf.Sin(Time.time * 1.5f + x + k) * 0.04f;
                        shapes.Line(new Vector2(x + 0.15f, wy), new Vector2(x + 0.45f, wy + 0.05f), new Color(0.6f, 0.8f, 1f, 0.6f));
                        shapes.Line(new Vector2(x + 0.45f, wy + 0.05f), new Vector2(x + 0.8f, wy), new Color(0.6f, 0.8f, 1f, 0.6f));
                    }
                    break;
                case Terrain.Rock:
                    Poly(new Color(0.42f, 0.42f, 0.45f), c + new Vector2(-0.38f, -0.32f), c + new Vector2(-0.25f, 0.2f), c + new Vector2(0.05f, 0.36f), c + new Vector2(0.36f, 0.1f), c + new Vector2(0.38f, -0.32f));
                    Poly(new Color(0.55f, 0.55f, 0.58f), c + new Vector2(-0.25f, 0.2f), c + new Vector2(0.05f, 0.36f), c + new Vector2(0.1f, 0.02f), c + new Vector2(-0.2f, -0.1f));
                    break;
            }
        }

        void Token(Unit u)
        {
            var c = shown[u];
            float dim = u.Acted && battle.Team == u.Team ? 0.55f : 1f;
            var team = TeamColors[u.Team] * dim;
            team.a = 1f;
            float f = flash.TryGetValue(u, out var v) ? v : 0f;
            shapes.Disc(c + new Vector2(0.03f, -0.04f), 0.36f, new Color(0, 0, 0, 0.35f));
            shapes.Disc(c, 0.36f, Color.Lerp(new Color(0.12f, 0.13f, 0.16f), Color.white, f));
            shapes.Disc(c, 0.31f, Color.Lerp(team, Color.white, f * 0.6f));
            var ink = new Color(0.96f, 0.95f, 0.9f) * dim;
            ink.a = 1f;
            switch (u.Kind)
            {
                case Kind.Knight: // a shield
                    Poly(ink, c + new Vector2(-0.15f, 0.15f), c + new Vector2(0.15f, 0.15f), c + new Vector2(0.15f, -0.02f), c + new Vector2(0f, -0.19f), c + new Vector2(-0.15f, -0.02f));
                    break;
                case Kind.Archer: // an arrow
                    shapes.ThickLine(c + new Vector2(-0.15f, -0.15f), c + new Vector2(0.12f, 0.12f), 0.05f, ink);
                    Poly(ink, c + new Vector2(0.19f, 0.19f), c + new Vector2(0.02f, 0.14f), c + new Vector2(0.14f, 0.02f));
                    break;
                case Kind.Mage: // a four-pointed star
                    Poly(ink, c + new Vector2(0f, 0.2f), c + new Vector2(0.06f, 0f), c + new Vector2(0f, -0.2f), c + new Vector2(-0.06f, 0f));
                    Poly(ink, c + new Vector2(0.2f, 0f), c + new Vector2(0f, 0.06f), c + new Vector2(-0.2f, 0f), c + new Vector2(0f, -0.06f));
                    break;
                case Kind.Cleric: // a cross
                    shapes.FillRect(new Rect(c.x - 0.045f, c.y - 0.17f, 0.09f, 0.34f), ink);
                    shapes.FillRect(new Rect(c.x - 0.15f, c.y - 0.045f, 0.3f, 0.09f), ink);
                    break;
                default: // a rider's chevron
                    Poly(ink, c + new Vector2(-0.17f, -0.05f), c + new Vector2(0f, 0.17f), c + new Vector2(0f, 0.05f), c + new Vector2(-0.17f, -0.17f));
                    Poly(ink, c + new Vector2(0.17f, -0.05f), c + new Vector2(0.17f, -0.17f), c + new Vector2(0f, 0.05f), c + new Vector2(0f, 0.17f));
                    break;
            }
            float hp = (float)u.Hp / u.Stats.Hp;
            shapes.FillRect(new Rect(c.x - 0.36f, c.y - 0.5f, 0.72f, 0.1f), new Color(0.05f, 0.05f, 0.07f));
            shapes.FillRect(new Rect(c.x - 0.34f, c.y - 0.48f, 0.68f * hp, 0.06f), Color.Lerp(new Color(0.95f, 0.25f, 0.2f), new Color(0.35f, 0.9f, 0.4f), hp));
        }

        // ───────────────────────────── GUI ─────────────────────────────

        void OnGUI()
        {
            if (camera2D == null) return;
            var cam = camera2D.Camera;
            float ppu = cam.pixelHeight / (2f * cam.orthographicSize);
            var floatStyle = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, fontSize = Mathf.Max(9, Mathf.RoundToInt(ppu * 0.32f)) };
            foreach (var (at, text, color, age) in floaters)
            {
                var sp = cam.WorldToScreenPoint(at + new Vector2(0f, age * 0.6f));
                floatStyle.normal.textColor = new Color(0f, 0f, 0f, 1f - age / 1.1f);
                GUI.Label(new Rect(sp.x - 99f, Screen.height - sp.y - 19f, 200f, 40f), text, floatStyle);
                floatStyle.normal.textColor = new Color(color.r, color.g, color.b, 1f - age / 1.1f);
                GUI.Label(new Rect(sp.x - 100f, Screen.height - sp.y - 20f, 200f, 40f), text, floatStyle);
            }

            // What the pointer is over: a forecast if the unit in hand could act on it
            string hover = null;
            var (mx, my) = Mouse();
            var over = Battle.Inside(mx, my) ? battle.At(mx, my) : null;
            if (HumanTurn && picked != null && over != null && over.Team != picked.Team && !picked.Stats.Heals)
            {
                (int x, int y)? spot = null;
                if (battle.Targets(picked, picked.X, picked.Y).Contains(over)) spot = (picked.X, picked.Y);
                else if (!pickedMoved) spot = BestSpotFor(picked, over);
                if (spot.HasValue)
                {
                    var f = battle.Predict(picked, spot.Value.x, spot.Value.y, over);
                    hover = $"Deals {f.Dealt}{(f.Kills ? " and defeats it" : "")}" + (f.Counter ? $" · takes {f.Taken} back{(f.Dies ? " and falls" : "")}" : " · no counter");
                }
            }

            var status = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(20 * PanelGUI.Scale), wordWrap = false };
            status.normal.textColor = Color.white;
            float centre = (Screen.width - PanelGUI.ScreenWidth + PanelGUI.LeftInset) / 2f;
            string line = battle.Over ? $"{TeamNames[battle.Winner]} wins on turn {battle.Turn} · N for a new map"
                : hover ?? (HumanTurn ? picked == null ? $"Turn {battle.Turn} · pick a blue unit · Enter ends the turn" : pickedMoved ? "Pick a target, or W to wait · right click takes the move back" : "Click a blue tile to move, or a target to walk up and act"
                    : $"Turn {battle.Turn} · {TeamNames[battle.Team]} is thinking");
            GUI.Label(new Rect(centre - 400f, Screen.height - 36f * PanelGUI.Scale, 800f, 30f * PanelGUI.Scale), line, status);

            PanelGUI.Begin();
            PanelGUI.Title("Grid Tactics", "Ground, range and counterattacks");
            PanelGUI.Header($"Turn {battle.Turn} · {TeamNames[battle.Team]} to move");
            for (int t = 0; t < 2; t++)
                PanelGUI.Value($"{TeamNames[t]}", $"{battle.Living(t).Count()} units · {battle.Health(t)} health");
            var info = picked ?? over;
            if (info != null)
            {
                var s = info.Stats;
                PanelGUI.Value($"{TeamNames[info.Team]} {s.Name}", $"{info.Hp}/{s.Hp} health");
                PanelGUI.Value("Attack · defence · move", $"{s.Attack} · {s.Defence} · {s.Move}");
                PanelGUI.Value("Range", (s.MinRange == s.MaxRange ? $"{s.MaxRange}" : $"{s.MinRange}–{s.MaxRange}") + (s.Magic ? " · magic" : s.Heals ? " · heals 8" : ""));
                var ground = battle.Map[info.X, info.Y];
                PanelGUI.Value("Standing on", $"{ground}" + (Battle.Cover(ground) > 0 ? $" (+{Battle.Cover(ground)} defence)" : ""));
            }
            if (HumanTurn)
            {
                if (picked != null && PanelGUI.Button("Wait here (W)")) WaitPicked();
                if (PanelGUI.Button("End turn (Enter)")) EndTurn();
            }
            PanelGUI.Muted("Plains cost 1 to cross, forests and hills 2. Forest gives +2 defence, hills +1 and an archer on a hill shoots one tile further. Magic ignores cover and half of armour. A target that survives strikes back if the attacker is within its own range.");

            PanelGUI.Header("Machine side");
            autopilot = PanelGUI.Toggle("Autopilot: it plays Blue too (P)", autopilot);
            showThreat = PanelGUI.Toggle("Show where Red can strike (T)", showThreat);
            tactician.ThreatWeight = PanelGUI.Slider("Caution", tactician.ThreatWeight, 0f, 0.6f, "0.00");
            stepDelay = PanelGUI.Slider("Seconds per order", stepDelay, 0.05f, 1.5f, "0.00");
            PanelGUI.Muted("For every unit it tries each reachable tile and each action from it, adding damage, kills and cover and taking off the counterattack and the enemy damage that could reach that tile. Caution fades over the turns so a stand-off cannot last.");
            foreach (var l in log) PanelGUI.Muted(l);
            if (PanelGUI.Button("New map (N)")) NewBattle();
            PanelGUI.End();
        }
    }
}
