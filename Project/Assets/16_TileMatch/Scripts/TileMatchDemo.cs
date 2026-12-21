// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using Prototypes.Shared;

namespace Prototypes.TileMatch
{
    /// <summary> Pairs of free tiles taken from a stack, deals that can always be cleared, and a solver for hints and autoplay </summary>
    [DemoScene("TM_TileMatch")]
    public class TileMatchDemo : MonoBehaviour
    {
        const float TW = 1f, TH = 1.3f, Lift = 0.13f;

        TileBoard board;
        int seed = Environment.TickCount & 0xffff, dealSeed, shuffles;
        int selected = -1, wrongTile = -1;
        float wrongTimer, time, stepTimer, stepDelay = 0.25f, endTimer;
        bool autopilot, dimBlocked = true;
        (int a, int b)? hint;
        Task<List<(int a, int b)>> solving;
        bool solvingForHint;
        List<(int a, int b)> plan;
        int planIndex;
        TileSolver lastSolver = new TileSolver();
        string solverNote = "–";
        readonly List<(Vector2 at, float age, Color color)> bursts = new List<(Vector2, float, Color)>();

        ShapeBatch shapes;
        Camera2D camera2D;

        static readonly Color[] Inks =
        {
            new Color(0.85f, 0.22f, 0.22f), new Color(0.2f, 0.42f, 0.85f), new Color(0.18f, 0.6f, 0.32f),
            new Color(0.88f, 0.62f, 0.1f), new Color(0.55f, 0.3f, 0.75f),
        };

        void Awake()
        {
            shapes = new ShapeBatch();
            var cam = Camera.main;
            if (cam != null)
            {
                if (!cam.TryGetComponent(out camera2D)) camera2D = cam.gameObject.AddComponent<Camera2D>();
                cam.backgroundColor = new Color32(36, 44, 62, 255);
                camera2D.AllowPan = false;
                camera2D.View = new Rect(-0.9f, -0.9f, TileBoard.Width * TW + 1.6f, TileBoard.Height * TH + 1.8f);
            }
            autopilot = Array.IndexOf(Environment.GetCommandLineArgs(), "-tmBot") >= 0;
            if (autopilot) seed = 1;
            NewDeal();
        }

        void OnDestroy() => shapes?.Dispose();

        void NewDeal()
        {
            dealSeed = seed++;
            board = TileBoard.Deal(dealSeed);
            selected = -1;
            hint = null;
            plan = null;
            solving = null;
            shuffles = 0;
            time = endTimer = 0f;
            bursts.Clear();
        }

        void Take(int a, int b)
        {
            board.Remove(a, b);
            bursts.Add((Centre(a), 0f, Inks[board.Tiles[a].Kind / 8]));
            bursts.Add((Centre(b), 0f, Inks[board.Tiles[b].Kind / 8]));
            selected = -1;
            hint = null;
        }

        void Shuffle()
        {
            board.Shuffle(dealSeed * 31 + ++shuffles);
            selected = -1;
            hint = null;
            plan = null;
        }

        void StartSolver(bool forHint)
        {
            // The solver works on its own copy of the board, so the one on screen is never touched from another thread
            var copy = TileBoard.Deal(dealSeed);
            for (int i = 0; i < board.Tiles.Count; i++)
            {
                copy.Tiles[i].Kind = board.Tiles[i].Kind;
                copy.Tiles[i].Removed = board.Tiles[i].Removed;
            }
            foreach (var p in board.Removed) copy.Removed.Add(p);
            var s = new TileSolver();
            lastSolver = s;
            solvingForHint = forHint;
            solving = Threads.Run(() => s.Solve(copy));
        }

        void Update()
        {
            if (LabInput.KeyDown(Key.Enter)) NewDeal();
            if (LabInput.KeyDown(Key.P))
            {
                autopilot = !autopilot;
                plan = null;
            }
            if (LabInput.KeyDown(Key.Backspace) || LabInput.KeyDown(Key.U))
            {
                board.Undo();
                plan = null;
                hint = null;
            }
            if (LabInput.KeyDown(Key.S)) Shuffle();
            if (LabInput.KeyDown(Key.Tab) && solving == null && !board.Cleared) StartSolver(true);
            if (!board.Cleared) time += Time.deltaTime;
            wrongTimer -= Time.deltaTime;
            for (int i = bursts.Count - 1; i >= 0; i--)
            {
                var (at, age, c) = bursts[i];
                age += Time.deltaTime;
                if (age > 0.5f) bursts.RemoveAt(i);
                else bursts[i] = (at, age, c);
            }

            if (solving != null && solving.IsCompleted)
            {
                var line = solving.IsFaulted ? null : solving.Result;
                solving = null;
                solverNote = line != null
                    ? $"clears it in {line.Count} pairs ({lastSolver.Nodes:N0} positions, {lastSolver.Attempts} {(lastSolver.Attempts == 1 ? "try" : "tries")})"
                    : $"no way found in {lastSolver.Nodes:N0} positions";
                if (solvingForHint)
                {
                    if (!autopilot) hint = line != null && line.Count > 0 ? line[0] : (board.FreePairs().Count > 0 ? board.FreePairs()[0] : ((int, int)?)null);
                }
                else
                {
                    plan = line;
                    planIndex = 0;
                    if (plan == null) Shuffle(); // stuck: shuffle and search again
                }
            }

            if (autopilot)
            {
                if (board.Cleared)
                {
                    endTimer += Time.deltaTime;
                    if (endTimer > 2.5f) NewDeal();
                    return;
                }
                if (plan == null && solving == null) StartSolver(false);
                if (plan != null && planIndex < plan.Count)
                {
                    stepTimer -= Time.deltaTime;
                    if (stepTimer <= 0f)
                    {
                        stepTimer = stepDelay;
                        var (a, b) = plan[planIndex++];
                        if (board.CanMatch(a, b)) Take(a, b);
                        else plan = null;
                    }
                }
                return;
            }

            if (LabInput.LeftDown && !LabInput.MouseOverPanel) Click();
        }

        Vector2 Corner(int i)
        {
            var t = board.Tiles[i];
            return new Vector2(t.X * TW - t.Z * Lift, (TileBoard.Height - 1 - t.Y) * TH + t.Z * Lift);
        }

        Vector2 Centre(int i) => Corner(i) + new Vector2(TW / 2f, TH / 2f);

        readonly List<int> order = new List<int>(160);

        /// <summary> Back to front: lower layers first, then rows from the top, then left to right, so each tile's side is covered by its neighbour </summary>
        void SortOrder()
        {
            order.Clear();
            for (int i = 0; i < board.Tiles.Count; i++)
                if (!board.Tiles[i].Removed) order.Add(i);
            order.Sort((p, q) =>
            {
                var a = board.Tiles[p];
                var b = board.Tiles[q];
                if (a.Z != b.Z) return a.Z.CompareTo(b.Z);
                if (a.Y != b.Y) return a.Y.CompareTo(b.Y);
                return a.X.CompareTo(b.X);
            });
        }

        void Click()
        {
            Vector2 p = camera2D.Camera.ScreenToWorldPoint(LabInput.MousePosition);
            SortOrder();
            for (int k = order.Count - 1; k >= 0; k--)
            {
                int i = order[k];
                var c = Corner(i);
                if (p.x < c.x || p.x > c.x + TW || p.y < c.y || p.y > c.y + TH) continue;
                if (!board.IsFree(i))
                {
                    wrongTile = i;
                    wrongTimer = 0.35f;
                    return;
                }
                if (selected >= 0 && board.CanMatch(selected, i)) Take(selected, i);
                else selected = selected == i ? -1 : i;
                return;
            }
            selected = -1;
        }

        void LateUpdate()
        {
            shapes.Clear();
            SortOrder();
            foreach (int i in order)
            {
                var c = Corner(i);
                bool free = board.IsFree(i);
                float shade = dimBlocked && !free ? 0.72f : 1f;
                var face = new Color(0.95f, 0.92f, 0.84f) * shade;
                face.a = 1f;
                // The tile's side shows to the right and below
                shapes.FillRect(new Rect(c.x + 0.1f, c.y - 0.1f, TW - 0.04f, TH - 0.04f), new Color(0.45f, 0.38f, 0.3f) * shade + new Color(0, 0, 0, 1));
                shapes.FillRect(new Rect(c.x + 0.05f, c.y - 0.05f, TW - 0.04f, TH - 0.04f), new Color(0.72f, 0.62f, 0.48f) * shade + new Color(0, 0, 0, 1));
                shapes.FillRect(new Rect(c.x, c.y, TW - 0.04f, TH - 0.04f), face);
                shapes.Rect(new Rect(c.x, c.y, TW - 0.04f, TH - 0.04f), new Color(0.5f, 0.44f, 0.36f));
                var ink = Inks[board.Tiles[i].Kind / 8] * shade;
                ink.a = 1f;
                Symbol(board.Tiles[i].Kind % 8, c + new Vector2(TW / 2f - 0.02f, TH / 2f - 0.02f), 0.3f, ink, face);
                if (i == selected) Outline(c, new Color(0.2f, 0.75f, 1f));
                if (hint.HasValue && (i == hint.Value.a || i == hint.Value.b)) Outline(c, new Color(1f, 0.85f, 0.2f));
                if (i == wrongTile && wrongTimer > 0f) Outline(c, new Color(0.95f, 0.25f, 0.2f));
            }
            foreach (var (at, age, color) in bursts)
            {
                float k = age / 0.5f;
                shapes.Circle(at, 0.3f + k * 0.9f, new Color(color.r, color.g, color.b, 1f - k));
                shapes.Circle(at, 0.2f + k * 0.6f, new Color(1f, 1f, 1f, 0.6f * (1f - k)));
            }
            shapes.Render();
        }

        void Outline(Vector2 c, Color color)
        {
            for (int k = 0; k < 3; k++)
                shapes.Rect(new Rect(c.x - 0.02f * k, c.y - 0.02f * k, TW - 0.04f + 0.04f * k, TH - 0.04f + 0.04f * k), color);
        }

        readonly List<Vector3> poly = new List<Vector3>();

        void Poly(Vector2 c, float s, Color ink, params Vector2[] points)
        {
            poly.Clear();
            foreach (var p in points) poly.Add(c + p * s);
            shapes.ConvexPolygon(poly, ink);
        }

        /// <summary> Eight shapes in five colours make the forty kinds </summary>
        void Symbol(int shape, Vector2 c, float s, Color ink, Color face)
        {
            switch (shape)
            {
                case 0: shapes.Disc(c, s, ink); break;
                case 1:
                    shapes.Disc(c, s, ink);
                    shapes.Disc(c, s * 0.55f, face);
                    break;
                case 2: shapes.FillRect(new Rect(c.x - s * 0.85f, c.y - s * 0.85f, s * 1.7f, s * 1.7f), ink); break;
                case 3: Poly(c, s, ink, new Vector2(0f, 1.15f), new Vector2(0.85f, 0f), new Vector2(0f, -1.15f), new Vector2(-0.85f, 0f)); break;
                case 4: Poly(c, s, ink, new Vector2(0f, 1.05f), new Vector2(1f, -0.75f), new Vector2(-1f, -0.75f)); break;
                case 5:
                    shapes.FillRect(new Rect(c.x - s * 0.3f, c.y - s, s * 0.6f, s * 2f), ink);
                    shapes.FillRect(new Rect(c.x - s, c.y - s * 0.3f, s * 2f, s * 0.6f), ink);
                    break;
                case 6:
                    for (int k = -1; k <= 1; k++) shapes.FillRect(new Rect(c.x - s, c.y + k * s * 0.7f - s * 0.18f, s * 2f, s * 0.36f), ink);
                    break;
                default:
                    // A six-pointed star from two triangles
                    Poly(c, s, ink, new Vector2(0f, 1.1f), new Vector2(0.95f, -0.55f), new Vector2(-0.95f, -0.55f));
                    Poly(c, s, ink, new Vector2(0f, -1.1f), new Vector2(0.95f, 0.55f), new Vector2(-0.95f, 0.55f));
                    break;
            }
        }

        void OnGUI()
        {
            var style = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(20 * PanelGUI.Scale), wordWrap = false };
            style.normal.textColor = Color.white;
            float centre = (Screen.width - PanelGUI.ScreenWidth + PanelGUI.LeftInset) / 2f;
            int pairs = board.FreePairs().Count;
            string top = board.Cleared ? $"Cleared in {time:0} s · Enter for a new deal"
                : pairs == 0 ? "No pairs left · S to shuffle or Backspace to undo"
                : $"{board.Left} tiles   ·   {pairs} pairs open   ·   {time:0} s";
            GUI.Label(new Rect(centre - 350f, Screen.height - 34f * PanelGUI.Scale, 700f, 30f * PanelGUI.Scale), top, style);

            PanelGUI.Begin();
            PanelGUI.Title("Tile Match", "Free pairs from a stack of tiles");
            PanelGUI.Header("Board");
            PanelGUI.Value("Tiles left", $"{board.Left} of {board.Tiles.Count}");
            PanelGUI.Value("Free tiles · pairs open", $"{board.FreeTiles().Count} · {pairs}");
            PanelGUI.Value("Shuffles", $"{shuffles}");
            dimBlocked = PanelGUI.Toggle("Shade tiles that are not free", dimBlocked);
            PanelGUI.Muted("A tile is free when nothing lies on it and its left or right side is open. Every deal is made by taking free pairs out of the full stack at random, so it can always be cleared.");
            if (PanelGUI.Button("Undo (Backspace)"))
            {
                board.Undo();
                plan = null;
            }
            if (PanelGUI.Button("Shuffle (S)")) Shuffle();

            PanelGUI.Header("Solver");
            autopilot = PanelGUI.Toggle("Autopilot (P)", autopilot);
            stepDelay = PanelGUI.Slider("Seconds per pair", stepDelay, 0.02f, 1f, "0.00");
            PanelGUI.Value("Last search", solverNote);
            if (PanelGUI.Button(solving != null ? "Searching…" : "Hint (Tab)") && solving == null && !board.Cleared) StartSolver(true);
            PanelGUI.Muted("Short searches restarted with a little randomness. Taking every tile left of a kind is never wrong; otherwise pairs that free the most tiles go first, then those holding up the most.");
            if (PanelGUI.Button("New deal (Enter)")) NewDeal();
            PanelGUI.End();
        }
    }
}
