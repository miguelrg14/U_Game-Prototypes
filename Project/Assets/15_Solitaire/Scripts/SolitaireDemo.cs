// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using Prototypes.Shared;

namespace Prototypes.Solitaire
{
    /// <summary> Seven-column patience with click-to-move, undo, hints and a solver that can play the whole deal </summary>
    [DemoScene("SO_Solitaire")]
    public class SolitaireDemo : MonoBehaviour
    {
        const float W = 1f, H = 1.4f, Gap = 1.25f, TopY = 0f, TableauY = -1.9f;
        const float DownStep = 0.22f, UpStep = 0.38f;

        Klondike game;
        readonly List<SolitaireMove> history = new List<SolitaireMove>();
        int seed = Environment.TickCount & 0xffff, dealSeed, drawCount = 1;
        bool autopilot, autoHome = true;
        float stepDelay = 0.12f, stepTimer, endTimer, dealTime;
        bool givenUp;
        int nodeLimit = 150000;
        SolitaireSolver lastSolver = new SolitaireSolver();
        Task<List<SolitaireMove>> solving;
        bool solvingForHint;
        List<SolitaireMove> plan;
        int planIndex;
        SolitaireMove? hint;
        string solverNote = "";
        int wins, deals;

        readonly Vector2[] drawn = new Vector2[52];
        readonly bool[] placed = new bool[52];
        ShapeBatch shapes;
        Camera2D camera2D;

        void Awake()
        {
            shapes = new ShapeBatch();
            var cam = Camera.main;
            if (cam != null)
            {
                if (!cam.TryGetComponent(out camera2D)) camera2D = cam.gameObject.AddComponent<Camera2D>();
                cam.backgroundColor = new Color32(24, 70, 58, 255);
                camera2D.AllowPan = false;
                camera2D.View = new Rect(-0.5f, -11.2f, 9.75f, 11.9f);
            }
            autopilot = Array.IndexOf(Environment.GetCommandLineArgs(), "-soBot") >= 0;
            if (autopilot) seed = 1;
            NewDeal();
        }

        void OnDestroy() => shapes?.Dispose();

        void NewDeal()
        {
            dealSeed = seed++;
            game = Klondike.Deal(dealSeed, drawCount);
            history.Clear();
            Array.Clear(placed, 0, 52);
            solving = null;
            plan = null;
            hint = null;
            solverNote = "";
            givenUp = false;
            endTimer = 0f;
            dealTime = 0f;
            deals++;
        }

        void Play(SolitaireMove m)
        {
            history.Add(game.Apply(m));
            hint = null;
            if (!autopilot && autoHome) SendSafeCardsHome();
            if (game.Won) wins++;
        }

        void SendSafeCardsHome()
        {
            bool any = true;
            while (any && !game.Won)
            {
                any = false;
                for (int c = 0; c < 7 && !any; c++)
                {
                    var t = game.Tableau[c];
                    if (t.Count > 0 && game.CanGoHome(t[^1]) && SolitaireSolver.Safe(game, t[^1]))
                    {
                        history.Add(game.Apply(new SolitaireMove { Kind = MoveKind.TableauToFoundation, From = (sbyte)c }));
                        any = true;
                    }
                }
                if (!any && game.Waste.Count > 0 && game.CanGoHome(game.Waste[^1]) && SolitaireSolver.Safe(game, game.Waste[^1]))
                {
                    history.Add(game.Apply(new SolitaireMove { Kind = MoveKind.WasteToFoundation }));
                    any = true;
                }
            }
        }

        void Undo()
        {
            if (history.Count == 0) return;
            game.Undo(history[^1]);
            history.RemoveAt(history.Count - 1);
            plan = null;
            hint = null;
        }

        void StartSolver(bool forHint)
        {
            var copy = game.Clone();
            solvingForHint = forHint;
            solverNote = "searching…";
            // A fresh solver each time, so a search left running from an earlier deal never shares its tables
            var s = new SolitaireSolver { NodeLimit = nodeLimit };
            lastSolver = s;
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
            if (LabInput.KeyDown(Key.Backspace) || LabInput.KeyDown(Key.U)) Undo();
            if (LabInput.KeyDown(Key.Tab) && solving == null && !game.Won) StartSolver(true);
            if (!game.Won) dealTime += Time.deltaTime;

            if (solving != null && solving.IsCompleted)
            {
                var result = solving.IsFaulted ? null : solving.Result;
                solving = null;
                solverNote = result != null
                    ? $"won in {result.Count} moves ({lastSolver.Nodes:N0} positions)"
                    : lastSolver.HitLimit ? $"no win found in {lastSolver.NodeLimit:N0} positions" : $"no win possible from here ({lastSolver.Nodes:N0} positions)";
                if (solvingForHint)
                {
                    if (!autopilot) hint = result != null && result.Count > 0 ? result[0] : (SolitaireMove?)null;
                }
                else
                {
                    plan = result;
                    planIndex = 0;
                    givenUp = plan == null; // move on to the next deal after a pause
                }
            }

            if (autopilot)
            {
                if (game.Won || givenUp)
                {
                    endTimer += Time.deltaTime;
                    if (endTimer > 2.5f) NewDeal();
                    return;
                }
                if (plan == null && solving == null) StartSolver(false);
                if (plan != null)
                {
                    stepTimer -= Time.deltaTime;
                    while (stepTimer <= 0f && planIndex < plan.Count)
                    {
                        stepTimer += stepDelay;
                        Play(plan[planIndex++]);
                    }
                }
                return;
            }

            if (!game.Won && LabInput.LeftDown && !LabInput.MouseOverPanel) Click();
        }

        // ---------------------------------------------------------------------------------------------- Layout

        static Vector2 StockPos => new Vector2(0f, TopY);
        static Vector2 WastePos => new Vector2(Gap, TopY);
        static Vector2 HomePos(int s) => new Vector2((3 + s) * Gap, TopY);

        Vector2 TableauPos(int col, int index)
        {
            float y = TableauY;
            for (int i = 0; i < index; i++) y -= i < game.FaceDown[col] ? DownStep : UpStep;
            return new Vector2(col * Gap, y);
        }

        static bool Inside(Vector2 p, Vector2 topLeft, float height = H) =>
            p.x >= topLeft.x && p.x <= topLeft.x + W && p.y <= topLeft.y && p.y >= topLeft.y - height;

        void Click()
        {
            Vector2 p = camera2D.Camera.ScreenToWorldPoint(LabInput.MousePosition);
            if (Inside(p, StockPos))
            {
                if (game.Stock.Count > 0 || game.Waste.Count > 0) Play(new SolitaireMove { Kind = MoveKind.Draw });
                return;
            }
            if (game.Waste.Count > 0 && Inside(p, WasteTopPos()))
            {
                int w = game.Waste[^1];
                if (game.CanGoHome(w)) Play(new SolitaireMove { Kind = MoveKind.WasteToFoundation });
                else if (BestColumn(w, -1) is int to) Play(new SolitaireMove { Kind = MoveKind.WasteToTableau, To = (sbyte)to });
                return;
            }
            for (int s = 0; s < 4; s++)
                if (game.Home[s] > 0 && Inside(p, HomePos(s)) && BestColumn(s * 13 + game.Home[s] - 1, -1) is int to)
                {
                    Play(new SolitaireMove { Kind = MoveKind.FoundationToTableau, From = (sbyte)s, To = (sbyte)to });
                    return;
                }
            for (int c = 0; c < 7; c++)
            {
                var t = game.Tableau[c];
                // The topmost card under the pointer: walk from the end of the column back
                for (int i = t.Count - 1; i >= game.FaceDown[c]; i--)
                {
                    float height = i == t.Count - 1 ? H : UpStep;
                    if (!Inside(p, TableauPos(c, i), height)) continue;
                    if (i == t.Count - 1 && game.CanGoHome(t[i])) Play(new SolitaireMove { Kind = MoveKind.TableauToFoundation, From = (sbyte)c });
                    else if (BestColumn(t[i], c) is int to)
                        Play(new SolitaireMove { Kind = MoveKind.TableauToTableau, From = (sbyte)c, To = (sbyte)to, Count = (sbyte)(t.Count - i) });
                    return;
                }
            }
        }

        /// <summary> Where a click sends a card: a column with cards first, an empty one only if nothing else fits </summary>
        int? BestColumn(int card, int from)
        {
            int? empty = null;
            for (int to = 0; to < 7; to++)
            {
                if (to == from || !game.CanPlace(card, to)) continue;
                if (game.Tableau[to].Count > 0) return to;
                empty ??= to;
            }
            // A king alone at the back of its column gains nothing from an empty one
            if (from >= 0 && game.FaceDown[from] == 0 && game.Tableau[from][0] == card) return null;
            return empty;
        }

        Vector2 WasteTopPos()
        {
            int shown = Mathf.Min(game.DrawCount == 3 ? 3 : 1, game.Waste.Count);
            return WastePos + new Vector2((shown - 1) * 0.28f, 0f);
        }

        // ---------------------------------------------------------------------------------------------- Drawing

        readonly List<(int card, Vector2 at, bool up, bool label)> order = new List<(int, Vector2, bool, bool)>(52);
        readonly List<(int card, Vector2 at)> labels = new List<(int, Vector2)>(52);
        readonly List<Vector3> poly = new List<Vector3>();

        void LateUpdate()
        {
            shapes.Clear();
            order.Clear();
            // Empty places
            Slot(StockPos, game.Stock.Count == 0 && game.Waste.Count > 0);
            Slot(WastePos, false);
            for (int s = 0; s < 4; s++) Slot(HomePos(s), false);
            for (int c = 0; c < 7; c++) Slot(new Vector2(c * Gap, TableauY), false);

            for (int i = 0; i < game.Stock.Count; i++) order.Add((game.Stock[i], StockPos + new Vector2(0f, Mathf.Min(i, 6) * 0.015f), false, false));
            int fan = game.DrawCount == 3 ? 3 : 1;
            for (int i = 0; i < game.Waste.Count; i++)
            {
                int fromTop = game.Waste.Count - 1 - i;
                float x = fromTop < fan ? (Mathf.Min(fan, game.Waste.Count) - 1 - fromTop) * 0.28f : 0f;
                order.Add((game.Waste[i], WastePos + new Vector2(x, 0f), true, fromTop < fan));
            }
            for (int s = 0; s < 4; s++)
                for (int r = 1; r <= game.Home[s]; r++)
                    order.Add((s * 13 + r - 1, HomePos(s), true, r == game.Home[s]));
            for (int c = 0; c < 7; c++)
                for (int i = 0; i < game.Tableau[c].Count; i++)
                    order.Add((game.Tableau[c][i], TableauPos(c, i), i >= game.FaceDown[c], i >= game.FaceDown[c]));

            // Cards glide to where they belong; the ones still travelling are drawn last, on top
            float k = 1f - Mathf.Exp(-16f * Time.deltaTime);
            var moving = new List<(int, Vector2, bool, bool)>();
            labels.Clear();
            foreach (var (card, at, up, label) in order)
            {
                if (!placed[card])
                {
                    drawn[card] = StockPos;
                    placed[card] = true;
                }
                drawn[card] = Vector2.Lerp(drawn[card], at, k);
                if ((drawn[card] - at).sqrMagnitude > 0.01f) moving.Add((card, drawn[card], up, label));
                else Card(card, drawn[card], up, label);
            }
            foreach (var (card, at, up, label) in moving) Card(card, at, up, label);

            if (hint is SolitaireMove h) HighlightHint(h);
            shapes.Render();
        }

        void Slot(Vector2 topLeft, bool recycle)
        {
            shapes.Rect(new Rect(topLeft.x, topLeft.y - H, W, H), new Color(1f, 1f, 1f, 0.18f));
            if (recycle) shapes.Circle(topLeft + new Vector2(W / 2f, -H / 2f), 0.25f, new Color(1f, 1f, 1f, 0.4f));
        }

        void Card(int card, Vector2 topLeft, bool up, bool label)
        {
            var r = new Rect(topLeft.x, topLeft.y - H, W, H);
            shapes.FillRect(new Rect(r.x + 0.03f, r.y - 0.04f, W, H), new Color(0f, 0f, 0f, 0.25f));
            if (!up)
            {
                shapes.FillRect(r, new Color(0.93f, 0.9f, 0.84f));
                shapes.FillRect(new Rect(r.x + 0.06f, r.y + 0.06f, W - 0.12f, H - 0.12f), new Color(0.62f, 0.27f, 0.3f));
                // A lattice on the back, my own pattern
                for (int i = 1; i < 6; i++)
                    shapes.Line(new Vector2(r.x + 0.06f, r.y + 0.06f + i * 0.21f), new Vector2(r.xMax - 0.06f, r.y + 0.06f + i * 0.21f), new Color(1f, 0.85f, 0.7f, 0.25f));
                shapes.Disc(r.center, 0.16f, new Color(1f, 0.85f, 0.7f, 0.35f));
                return;
            }
            shapes.FillRect(r, new Color(0.97f, 0.96f, 0.92f));
            shapes.Rect(r, new Color(0.6f, 0.58f, 0.55f));
            Color ink = Klondike.Red(card) ? new Color(0.82f, 0.18f, 0.2f) : new Color(0.12f, 0.12f, 0.16f);
            SuitShape(Klondike.Suit(card), new Vector2(r.xMax - 0.2f, r.yMax - 0.19f), 0.11f, ink);
            SuitShape(Klondike.Suit(card), new Vector2(r.center.x, r.center.y - 0.15f), Klondike.Rank(card) > 10 ? 0.3f : 0.24f, ink);
            if (Klondike.Rank(card) > 10)
                shapes.Rect(new Rect(r.x + 0.18f, r.y + 0.12f, W - 0.36f, H - 0.56f), ink * new Color(1f, 1f, 1f, 0.5f));
            if (label) labels.Add((card, new Vector2(r.x, r.yMax)));
        }

        void P(Vector2 c, float s, Color ink, params Vector2[] points)
        {
            poly.Clear();
            foreach (var p in points) poly.Add(c + p * s);
            shapes.ConvexPolygon(poly, ink);
        }

        /// <summary> The four suits drawn from discs and polygons </summary>
        void SuitShape(int suit, Vector2 c, float s, Color ink)
        {
            switch (suit)
            {
                case 0: // clubs: three leaves and a stem
                    shapes.Disc(c + new Vector2(0f, 0.35f) * s, 0.36f * s, ink);
                    shapes.Disc(c + new Vector2(-0.38f, -0.05f) * s, 0.36f * s, ink);
                    shapes.Disc(c + new Vector2(0.38f, -0.05f) * s, 0.36f * s, ink);
                    P(c, s, ink, new Vector2(-0.12f, 0f), new Vector2(0.12f, 0f), new Vector2(0.3f, -0.85f), new Vector2(-0.3f, -0.85f));
                    break;
                case 1: // diamonds
                    P(c, s, ink, new Vector2(0f, 0.9f), new Vector2(0.62f, 0f), new Vector2(0f, -0.9f), new Vector2(-0.62f, 0f));
                    break;
                case 2: // hearts: two lobes over a point
                    shapes.Disc(c + new Vector2(-0.33f, 0.3f) * s, 0.4f * s, ink);
                    shapes.Disc(c + new Vector2(0.33f, 0.3f) * s, 0.4f * s, ink);
                    P(c, s, ink, new Vector2(-0.71f, 0.2f), new Vector2(0.71f, 0.2f), new Vector2(0f, -0.85f));
                    break;
                default: // spades: a heart upside down with a stem
                    shapes.Disc(c + new Vector2(-0.33f, -0.2f) * s, 0.38f * s, ink);
                    shapes.Disc(c + new Vector2(0.33f, -0.2f) * s, 0.38f * s, ink);
                    P(c, s, ink, new Vector2(-0.69f, -0.1f), new Vector2(0.69f, -0.1f), new Vector2(0f, 0.9f));
                    P(c, s, ink, new Vector2(-0.1f, -0.3f), new Vector2(0.1f, -0.3f), new Vector2(0.3f, -0.9f), new Vector2(-0.3f, -0.9f));
                    break;
            }
        }

        void HighlightHint(SolitaireMove m)
        {
            var c = new Color(1f, 0.85f, 0.3f);
            Vector2 from = m.Kind switch
            {
                MoveKind.Draw => StockPos,
                MoveKind.WasteToFoundation or MoveKind.WasteToTableau => WasteTopPos(),
                MoveKind.FoundationToTableau => HomePos(m.From),
                MoveKind.TableauToTableau => TableauPos(m.From, game.Tableau[m.From].Count - m.Count),
                _ => TableauPos(m.From, game.Tableau[m.From].Count - 1),
            };
            shapes.Rect(new Rect(from.x - 0.05f, from.y - H - 0.05f, W + 0.1f, H + 0.1f), c);
            shapes.Rect(new Rect(from.x - 0.08f, from.y - H - 0.08f, W + 0.16f, H + 0.16f), c);
        }

        static string RankText(int card) => Klondike.Rank(card) switch { 1 => "A", 11 => "J", 12 => "Q", 13 => "K", var r => r.ToString() };

        void OnGUI()
        {
            var cam = camera2D.Camera;
            float pixelsPerUnit = cam.pixelHeight / (2f * cam.orthographicSize);
            var cardStyle = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, fontSize = Mathf.RoundToInt(pixelsPerUnit * 0.26f), alignment = TextAnchor.UpperLeft, wordWrap = false };
            foreach (var (card, at) in labels)
            {
                cardStyle.normal.textColor = Klondike.Red(card) ? new Color(0.82f, 0.18f, 0.2f) : new Color(0.12f, 0.12f, 0.16f);
                Vector3 s = cam.WorldToScreenPoint(at + new Vector2(0.06f, -0.02f));
                GUI.Label(new Rect(s.x, Screen.height - s.y, 60f, 40f), RankText(card), cardStyle);
            }

            var style = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(20 * PanelGUI.Scale), wordWrap = false };
            style.normal.textColor = Color.white;
            float centre = (Screen.width - PanelGUI.ScreenWidth + PanelGUI.LeftInset) / 2f;
            string top = game.Won ? $"Won in {game.Moves} moves · Enter for a new deal" : $"Deal #{dealSeed}   ·   {game.HomeCards} of 52 home   ·   {game.Moves} moves   ·   {dealTime:0} s";
            GUI.Label(new Rect(centre - 350f, Screen.height - 34f * PanelGUI.Scale, 700f, 30f * PanelGUI.Scale), top, style);

            PanelGUI.Begin();
            PanelGUI.Title("Solitaire", "Seven columns and four home piles");
            PanelGUI.Header("Deal");
            PanelGUI.Value("Home · hidden", $"{game.HomeCards} · {game.HiddenCards}");
            PanelGUI.Value("Stock · waste", $"{game.Stock.Count} · {game.Waste.Count}");
            PanelGUI.Value("Moves · times round", $"{game.Moves} · {game.Recycles}");
            int newDraw = PanelGUI.Toggle("Draw three at a time", drawCount == 3) ? 3 : 1;
            if (newDraw != drawCount)
            {
                drawCount = newDraw;
                seed--;
                NewDeal();
            }
            autoHome = PanelGUI.Toggle("Send safe cards home by themselves", autoHome);
            PanelGUI.Muted("A card is safe to send home when both piles of the other colour are at most one rank behind: no card could still need it to build on.");
            if (PanelGUI.Button("Undo (Backspace)")) Undo();

            PanelGUI.Header("Solver");
            autopilot = PanelGUI.Toggle("Autopilot (P)", autopilot);
            stepDelay = PanelGUI.Slider("Seconds per move", stepDelay, 0.02f, 0.5f, "0.00");
            nodeLimit = PanelGUI.IntSlider("Positions to search (thousands)", nodeLimit / 1000, 10, 500) * 1000;
            PanelGUI.Value("Last search", solverNote == "" ? "–" : solverNote);
            PanelGUI.Value("Deals won", $"{wins} of {deals}");
            if (PanelGUI.Button(solving != null ? "Searching…" : "Hint (Tab)") && solving == null && !game.Won) StartSolver(true);
            PanelGUI.Muted("Depth-first search, never visiting a position twice. Safe cards go home as the only move, runs move only to turn a card over or empty a column, and a king never moves between empty columns.");
            if (PanelGUI.Button("New deal (Enter)")) NewDeal();
            PanelGUI.End();
        }
    }
}
