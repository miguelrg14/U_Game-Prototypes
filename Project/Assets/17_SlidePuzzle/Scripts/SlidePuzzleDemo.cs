// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using Prototypes.Shared;

namespace Prototypes.SlidePuzzle
{
    /// <summary> The sliding tile puzzle in three sizes, with an IDA* solver that finds shortest solutions </summary>
    [DemoScene("SP_SlidePuzzle")]
    public class SlidePuzzleDemo : MonoBehaviour
    {
        SlideBoard board;
        int size = 4, seed = Environment.TickCount & 0xffff, moves;
        float time, stepDelay = 0.12f, stepTimer, endTimer;
        bool autopilot, showNumbers = true;
        Task<(List<int> line, bool shortest, long nodes, float weight)> solving;
        List<int> plan;
        int planIndex;
        string solverNote = "–";
        int tray, solverTray;
        SlideSolver running;
        readonly Dictionary<int, Vector2> drawn = new Dictionary<int, Vector2>();

        ShapeBatch shapes;
        Camera2D camera2D;

        void Awake()
        {
            shapes = new ShapeBatch();
            var cam = Camera.main;
            if (cam != null)
            {
                if (!cam.TryGetComponent(out camera2D)) camera2D = cam.gameObject.AddComponent<Camera2D>();
                cam.backgroundColor = new Color32(30, 28, 40, 255);
                camera2D.AllowPan = false;
            }
            autopilot = Array.IndexOf(Environment.GetCommandLineArgs(), "-spBot") >= 0;
            if (autopilot) seed = 1;
            NewTray();
        }

        void OnDestroy()
        {
            if (running != null) running.Cancel = true;
            shapes?.Dispose();
        }

        void NewTray()
        {
            if (running != null) running.Cancel = true;
            board = SlideBoard.Random(size, seed++);
            tray++;
            moves = 0;
            time = endTimer = 0f;
            plan = null;
            solving = null;
            drawn.Clear();
            if (camera2D != null) camera2D.View = new Rect(-0.5f, -0.5f, size + 1f, size + 1f);
        }

        /// <summary>
        ///     Shortest first: on 3×3 always, on 4×4 within a budget, and if that runs out, a weighted search that
        ///     trusts the estimate more. 5×5 goes straight to the weighted one
        /// </summary>
        void StartSolver()
        {
            var copy = board.Clone();
            int n = size;
            var optimal = new SlideSolver { NodeLimit = n == 3 ? long.MaxValue : Threads.Available ? 600000 : 120000 };
            var weighted = new SlideSolver { Weight = n == 5 ? 2.2f : 1.6f, NodeLimit = Threads.Available ? 20000000 : 600000 };
            running = optimal;
            solverTray = tray;
            solving = Threads.Run(() =>
            {
                if (n <= 4)
                {
                    var line = optimal.Solve(copy);
                    if (line != null) return (line, true, optimal.Nodes, 1f);
                }
                running = weighted;
                if (optimal.Cancel) return ((List<int>)null, false, 0L, 0f);
                var w = weighted.Solve(copy);
                return (w, false, optimal.Nodes + weighted.Nodes, weighted.Weight);
            });
        }

        void Update()
        {
            if (LabInput.KeyDown(Key.Enter)) NewTray();
            if (LabInput.KeyDown(Key.P))
            {
                autopilot = !autopilot;
                plan = null;
            }
            if (LabInput.KeyDown(Key.Tab) && solving == null && !board.Solved) StartSolver();
            if (!board.Solved) time += Time.deltaTime;

            if (solving != null && solving.IsCompleted)
            {
                var (line, shortest, nodes, weight) = solving.IsFaulted ? (null, false, 0L, 0f) : solving.Result;
                solving = null;
                if (solverTray == tray) // an answer for an earlier tray is dropped
                {
                    solverNote = line == null ? $"gave up · {Compact(nodes)} tried"
                        : shortest ? $"{line.Count} moves, shortest · {Compact(nodes)}"
                        : $"{line.Count} moves, weight {weight:0.0} · {Compact(nodes)}";
                    plan = line;
                    planIndex = 0;
                }
            }

            if (plan != null && planIndex < plan.Count)
            {
                stepTimer -= Time.deltaTime;
                while (stepTimer <= 0f && planIndex < plan.Count)
                {
                    stepTimer += stepDelay;
                    board.MoveGap(plan[planIndex++]);
                    moves++;
                }
                return;
            }

            if (autopilot)
            {
                if (board.Solved)
                {
                    endTimer += Time.deltaTime;
                    if (endTimer > 1.5f) NewTray();
                }
                else if (solving == null && plan == null) StartSolver();
                return;
            }
            if (board.Solved) return;

            // Arrows push a tile into the gap: the gap moves the other way
            int d = LabInput.KeyDown(Key.UpArrow) || LabInput.KeyDown(Key.W) ? 1
                : LabInput.KeyDown(Key.DownArrow) || LabInput.KeyDown(Key.S) ? 0
                : LabInput.KeyDown(Key.LeftArrow) || LabInput.KeyDown(Key.A) ? 3
                : LabInput.KeyDown(Key.RightArrow) || LabInput.KeyDown(Key.D) ? 2 : -1;
            if (d >= 0 && board.CanMoveGap(d)) PlayerMoved(new List<int> { d });

            if (LabInput.LeftDown && !LabInput.MouseOverPanel)
            {
                Vector2 p = camera2D.Camera.ScreenToWorldPoint(LabInput.MousePosition);
                int c = Mathf.FloorToInt(p.x), r = size - 1 - Mathf.FloorToInt(p.y);
                if (c >= 0 && c < size && r >= 0 && r < size)
                {
                    var made = new List<int>();
                    var slid = board.SlideFrom(r * size + c);
                    made.AddRange(slid);
                    if (made.Count > 0) PlayerMoved(made, true);
                }
            }
        }

        void PlayerMoved(List<int> gapMoves, bool alreadyMade = false)
        {
            if (!alreadyMade)
                foreach (int d in gapMoves) board.MoveGap(d);
            moves += gapMoves.Count;
            plan = null;
        }

        Vector2 CellPos(int cell) => new Vector2(cell % size, size - 1 - cell / size);

        /// <summary> Each tile's colour comes from where it belongs, so the finished tray shows one smooth picture </summary>
        Color HomeColour(int tile)
        {
            int home = tile - 1;
            float u = (home % size) / (float)(size - 1), v = (home / size) / (float)(size - 1);
            var top = Color.Lerp(new Color(0.98f, 0.55f, 0.35f), new Color(0.95f, 0.85f, 0.4f), u);
            var bottom = Color.Lerp(new Color(0.35f, 0.3f, 0.75f), new Color(0.25f, 0.65f, 0.7f), u);
            return Color.Lerp(top, bottom, v);
        }

        void LateUpdate()
        {
            shapes.Clear();
            shapes.FillRect(new Rect(-0.15f, -0.15f, size + 0.3f, size + 0.3f), new Color(0.13f, 0.12f, 0.18f));
            float k = 1f - Mathf.Exp(-22f * Time.deltaTime);
            for (int cell = 0; cell < board.Cells.Length; cell++)
            {
                int t = board.Cells[cell];
                if (t == 0) continue;
                var target = CellPos(cell);
                drawn[t] = drawn.TryGetValue(t, out var at) ? Vector2.Lerp(at, target, k) : target;
                var p = drawn[t];
                bool home = cell == t - 1;
                var c = HomeColour(t);
                shapes.FillRect(new Rect(p.x + 0.05f, p.y + 0.02f, 0.9f, 0.9f), c * 0.6f + new Color(0, 0, 0, 0.4f));
                shapes.FillRect(new Rect(p.x + 0.05f, p.y + 0.05f, 0.9f, 0.9f), c);
                shapes.FillRect(new Rect(p.x + 0.05f, p.y + 0.87f, 0.9f, 0.08f), Color.Lerp(c, Color.white, 0.35f));
                if (home && !board.Solved) shapes.Disc(new Vector2(p.x + 0.85f, p.y + 0.15f), 0.04f, new Color(1f, 1f, 1f, 0.8f));
            }
            if (board.Solved)
            {
                // The gap's tile slides in to finish the picture
                var last = CellPos(board.Cells.Length - 1);
                var c = HomeColour(board.Cells.Length);
                shapes.FillRect(new Rect(last.x + 0.05f, last.y + 0.05f, 0.9f, 0.9f), c);
            }
            shapes.Render();
        }

        void OnGUI()
        {
            var cam = camera2D.Camera;
            if (showNumbers)
            {
                float ppu = cam.pixelHeight / (2f * cam.orthographicSize);
                var num = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, fontSize = Mathf.RoundToInt(ppu * 0.36f), alignment = TextAnchor.MiddleCenter };
                num.normal.textColor = new Color(1f, 1f, 1f, 0.92f);
                foreach (var pair in drawn)
                {
                    Vector3 s = cam.WorldToScreenPoint(pair.Value + new Vector2(0.5f, 0.5f));
                    GUI.Label(new Rect(s.x - 60f, Screen.height - s.y - 30f, 120f, 60f), pair.Key.ToString(), num);
                }
            }

            var style = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(20 * PanelGUI.Scale), wordWrap = false };
            style.normal.textColor = Color.white;
            float centre = (Screen.width - PanelGUI.ScreenWidth + PanelGUI.LeftInset) / 2f;
            string top = board.Solved ? $"Solved in {moves} moves · {time:0} s · Enter for a new tray" : $"{moves} moves   ·   {time:0} s";
            GUI.Label(new Rect(centre - 350f, 6f * PanelGUI.Scale, 700f, 30f * PanelGUI.Scale), top, style);

            PanelGUI.Begin();
            PanelGUI.Title("Slide Puzzle", "Tiles, a gap, and a shortest-path search");
            PanelGUI.Header("Tray");
            int newSize = PanelGUI.IntSlider("Size", size, 3, 5);
            if (newSize != size)
            {
                size = newSize;
                NewTray();
            }
            showNumbers = PanelGUI.Toggle("Show numbers", showNumbers);
            PanelGUI.Value("Tiles home", $"{CountHome()} of {board.Cells.Length - 1}");
            PanelGUI.Value("Manhattan distance", $"{board.Manhattan()}");
            PanelGUI.Value("+ linear conflicts", $"{board.LinearConflict()}");
            PanelGUI.Value("At least this many moves left", $"{board.Estimate()}");
            PanelGUI.Muted("Two tiles in their home row but in the wrong order cost two moves more than their distance: one has to step out to let the other pass. The estimate never overshoots, which is what makes the search's first answer a shortest one.");

            PanelGUI.Header("Solver");
            autopilot = PanelGUI.Toggle("Autopilot (P)", autopilot);
            stepDelay = PanelGUI.Slider("Seconds per move", stepDelay, 0.01f, 0.4f, "0.00");
            PanelGUI.Value("Last search", solverNote);
            if (PanelGUI.Button(solving != null ? "Searching…" : "Solve from here (Tab)") && solving == null && !board.Solved) StartSolver();
            PanelGUI.Muted("Iterative deepening A*: depth-first searches with a growing limit on moves made plus moves still needed. On 4×4 it looks for the shortest answer within a budget, then settles for a weighted search.");
            if (PanelGUI.Button("New tray (Enter)")) NewTray();
            PanelGUI.End();
        }

        static string Compact(long n) => n >= 1000000 ? $"{n / 1e6:0.0} M" : n >= 1000 ? $"{n / 1e3:0} k" : n.ToString();

        int CountHome()
        {
            int n = 0;
            for (int i = 0; i < board.Cells.Length; i++)
                if (board.Cells[i] == i + 1) n++;
            return n;
        }
    }
}
