// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using Prototypes.Shared;

namespace Prototypes.BoardGames
{
    /// <summary>
    ///     Chess and checkers on one board against a search. Click a piece, then a lit square. The machine thinks on a
    ///     worker thread so the frame never stalls, and it can play both sides
    /// </summary>
    [DemoScene("BG_BoardGames")]
    public class BoardGamesDemo : MonoBehaviour
    {
        enum GameKind { Chess, Checkers }

        GameKind kind = GameKind.Chess;
        Chess chess;
        Checkers checkers;
        readonly ChessAi chessAi = new ChessAi();
        readonly CheckersAi checkersAi = new CheckersAi();
        readonly List<string> history = new List<string>();

        int selected = -1;
        int lastFrom = -1, lastTo = -1;
        bool machineWhite, machineBlack = true, showThreats;
        float moveDelay = 0.35f, waitTimer;
        Task<object> thinking;
        int thinkingGame;
        int gameNumber;
        int lastScore, lastNodes;
        float lastThinkTime;
        float thinkStart;
        string result;

        ShapeBatch shapes;
        Camera2D camera2D;

        static readonly Color Light = new Color(0.86f, 0.8f, 0.68f), Dark = new Color(0.42f, 0.53f, 0.45f);
        static readonly Color WhiteInk = new Color(0.97f, 0.95f, 0.9f), BlackInk = new Color(0.16f, 0.14f, 0.18f);

        void Awake()
        {
            shapes = new ShapeBatch();
            var cam = Camera.main;
            if (cam != null)
            {
                if (!cam.TryGetComponent(out camera2D)) camera2D = cam.gameObject.AddComponent<Camera2D>();
                cam.backgroundColor = new Color32(28, 30, 34, 255);
                camera2D.AllowPan = false;
                camera2D.View = new Rect(-0.8f, -0.9f, 9.6f, 9.6f);
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-bgBot") >= 0) machineWhite = machineBlack = true;
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-bgCheckers") >= 0) kind = GameKind.Checkers;
            NewGame();
        }

        void OnDestroy() => shapes?.Dispose();

        void NewGame()
        {
            gameNumber++;
            thinking = null;
            chess = Chess.FromFen(Chess.Start);
            checkers = Checkers.Start();
            history.Clear();
            chessUndo.Clear();
            checkersUndo.Clear();
            selected = lastFrom = lastTo = -1;
            result = null;
            waitTimer = moveDelay;
        }

        int Side => kind == GameKind.Chess ? chess.Side : checkers.Side;
        bool MachineToMove => Side > 0 ? machineWhite : machineBlack;

        void Update()
        {
            if (LabInput.KeyDown(Key.Enter)) NewGame();
            if (LabInput.KeyDown(Key.Tab))
            {
                kind = kind == GameKind.Chess ? GameKind.Checkers : GameKind.Chess;
                NewGame();
            }
            if (LabInput.KeyDown(Key.P)) machineWhite = !machineWhite;
            if (LabInput.KeyDown(Key.Backspace)) Undo();
            if (result != null)
            {
                if (machineWhite && machineBlack)
                {
                    waitTimer -= Time.deltaTime;
                    if (waitTimer < -3f) NewGame();
                }
                return;
            }

            if (MachineToMove) RunMachine();
            else if (LabInput.LeftDown && !LabInput.MouseOverPanel) Click();
        }

        void RunMachine()
        {
            if (thinking == null)
            {
                waitTimer -= Time.deltaTime;
                if (waitTimer > 0f) return;
                thinkingGame = gameNumber;
                thinkStart = Time.realtimeSinceStartup;
                if (kind == GameKind.Chess)
                {
                    var board = chess.Clone();
                    thinking = Threads.Run(() =>
                    {
                        var m = chessAi.Best(board, out int s);
                        lastScore = s * board.Side;
                        lastNodes = chessAi.Nodes;
                        return (object)m;
                    });
                }
                else
                {
                    var board = checkers.Clone();
                    thinking = Threads.Run(() =>
                    {
                        var m = checkersAi.Best(board, out int s);
                        lastScore = s * board.Side;
                        lastNodes = checkersAi.Nodes;
                        return (object)m;
                    });
                }
                return;
            }
            if (!thinking.IsCompleted) return;
            var task = thinking;
            thinking = null;
            if (thinkingGame != gameNumber || task.IsFaulted) return;
            lastThinkTime = Time.realtimeSinceStartup - thinkStart;
            waitTimer = moveDelay;
            if (task.Result is ChessMove cm) PlayChess(cm);
            else if (task.Result is CheckersMove km) PlayCheckers(km);
        }

        void Click()
        {
            Vector2 world = camera2D.Camera.ScreenToWorldPoint(LabInput.MousePosition);
            int f = Mathf.FloorToInt(world.x), r = Mathf.FloorToInt(world.y);
            if (f < 0 || f > 7 || r < 0 || r > 7)
            {
                selected = -1;
                return;
            }
            int sq = r * 8 + f;
            if (selected >= 0)
            {
                if (kind == GameKind.Chess)
                {
                    // A pawn reaching the last row becomes a queen; hold N for a knight instead
                    int promotion = LabInput.KeyHeld(Key.N) ? Chess.Knight : Chess.Queen;
                    var moves = chess.LegalMoves().Where(m => m.From == selected && m.To == sq).ToList();
                    if (moves.Count > 0)
                    {
                        PlayChess(moves.FirstOrDefault(m => m.Promotion == 0 || m.Promotion == promotion));
                        return;
                    }
                }
                else
                {
                    var move = checkers.LegalMoves().FirstOrDefault(m => m.From == selected && m.To == sq);
                    if (move != null)
                    {
                        PlayCheckers(move);
                        return;
                    }
                }
            }
            int piece = kind == GameKind.Chess ? chess.Squares[sq] : checkers.Squares[sq];
            selected = piece * Side > 0 ? sq : -1;
        }

        readonly List<Chess> chessUndo = new List<Chess>();
        readonly List<Checkers> checkersUndo = new List<Checkers>();

        void PlayChess(ChessMove m)
        {
            chessUndo.Add(chess);
            history.Add(m.ToString());
            chess = chess.Play(m);
            lastFrom = m.From;
            lastTo = m.To;
            selected = -1;
            var status = chess.Status();
            result = status switch
            {
                ChessStatus.Checkmate => (chess.Side > 0 ? "Black" : "White") + " mates",
                ChessStatus.Stalemate => "Stalemate: draw",
                ChessStatus.FiftyMoves => "Fifty quiet moves: draw",
                ChessStatus.Material => "Too little to mate: draw",
                _ => null,
            };
            if (result != null) waitTimer = 0f;
        }

        void PlayCheckers(CheckersMove m)
        {
            checkersUndo.Add(checkers);
            history.Add(m.ToString());
            checkers = checkers.Play(m);
            lastFrom = m.From;
            lastTo = m.To;
            selected = -1;
            int? r = checkers.Result();
            result = r switch
            {
                1 => "Light wins",
                -1 => "Dark wins",
                0 => "Forty quiet moves each: draw",
                _ => null,
            };
            if (result != null) waitTimer = 0f;
        }

        /// <summary> Takes back the last move of each side, so it is the player's turn again </summary>
        void Undo()
        {
            gameNumber++; // drop any search in flight
            thinking = null;
            for (int i = 0; i < 2 && history.Count > 0; i++)
            {
                history.RemoveAt(history.Count - 1);
                if (kind == GameKind.Chess && chessUndo.Count > 0)
                {
                    chess = chessUndo[^1];
                    chessUndo.RemoveAt(chessUndo.Count - 1);
                }
                else if (kind == GameKind.Checkers && checkersUndo.Count > 0)
                {
                    checkers = checkersUndo[^1];
                    checkersUndo.RemoveAt(checkersUndo.Count - 1);
                }
                if (!MachineToMove) break;
            }
            result = null;
            selected = lastFrom = lastTo = -1;
            waitTimer = moveDelay;
        }

        // ---------------------------------------------------------------------------------------------- Drawing

        readonly List<Vector3> poly = new List<Vector3>();

        void Poly(Vector2 at, float s, Color c, params Vector2[] points)
        {
            poly.Clear();
            foreach (var p in points) poly.Add(at + p * s);
            shapes.ConvexPolygon(poly, c);
        }

        void Base(Vector2 at, Color ink, Color edge)
        {
            shapes.FillRect(new Rect(at.x - 0.3f, at.y - 0.36f, 0.6f, 0.1f), edge);
            shapes.FillRect(new Rect(at.x - 0.27f, at.y - 0.33f, 0.54f, 0.05f), ink);
        }

        /// <summary> Each chess piece is a small stack of plain shapes: my own set, not a copy of any typeface </summary>
        void ChessPiece(int piece, Vector2 at)
        {
            bool white = piece > 0;
            Color ink = white ? WhiteInk : BlackInk, edge = white ? new Color(0.35f, 0.3f, 0.28f) : new Color(0.75f, 0.72f, 0.7f);
            switch (Math.Abs(piece))
            {
                case Chess.Pawn:
                    Poly(at, 1f, edge, new Vector2(-0.17f, -0.28f), new Vector2(0.17f, -0.28f), new Vector2(0.08f, 0.05f), new Vector2(-0.08f, 0.05f));
                    Poly(at, 1f, ink, new Vector2(-0.13f, -0.26f), new Vector2(0.13f, -0.26f), new Vector2(0.06f, 0.04f), new Vector2(-0.06f, 0.04f));
                    shapes.Disc(at + new Vector2(0f, 0.1f), 0.13f, edge);
                    shapes.Disc(at + new Vector2(0f, 0.1f), 0.1f, ink);
                    break;
                case Chess.Knight:
                    Poly(at, 1f, edge, new Vector2(-0.2f, -0.3f), new Vector2(0.2f, -0.3f), new Vector2(0.14f, 0.12f), new Vector2(-0.02f, 0.32f), new Vector2(-0.12f, 0.2f));
                    Poly(at, 1f, ink, new Vector2(-0.16f, -0.27f), new Vector2(0.16f, -0.27f), new Vector2(0.11f, 0.1f), new Vector2(-0.02f, 0.27f), new Vector2(-0.09f, 0.18f));
                    Poly(at, 1f, edge, new Vector2(-0.02f, 0.3f), new Vector2(0.3f, 0.14f), new Vector2(0.26f, 0.04f), new Vector2(0.06f, 0.1f));
                    shapes.Disc(at + new Vector2(0.05f, 0.18f), 0.03f, edge);
                    break;
                case Chess.Bishop:
                    Poly(at, 1f, edge, new Vector2(-0.18f, -0.3f), new Vector2(0.18f, -0.3f), new Vector2(0.17f, 0.05f), new Vector2(0f, 0.33f), new Vector2(-0.17f, 0.05f));
                    Poly(at, 1f, ink, new Vector2(-0.14f, -0.27f), new Vector2(0.14f, -0.27f), new Vector2(0.13f, 0.04f), new Vector2(0f, 0.28f), new Vector2(-0.13f, 0.04f));
                    shapes.ThickLine(at + new Vector2(-0.07f, 0.02f), at + new Vector2(0.08f, 0.17f), 0.035f, edge);
                    break;
                case Chess.Rook:
                    shapes.FillRect(new Rect(at.x - 0.19f, at.y - 0.3f, 0.38f, 0.56f), edge);
                    shapes.FillRect(new Rect(at.x - 0.15f, at.y - 0.27f, 0.3f, 0.48f), ink);
                    for (int i = 0; i < 3; i++) shapes.FillRect(new Rect(at.x - 0.19f + i * 0.15f, at.y + 0.26f, 0.08f, 0.08f), edge);
                    break;
                case Chess.Queen:
                    Poly(at, 1f, edge, new Vector2(-0.2f, -0.3f), new Vector2(0.2f, -0.3f), new Vector2(0.24f, 0.2f), new Vector2(-0.24f, 0.2f));
                    Poly(at, 1f, ink, new Vector2(-0.16f, -0.27f), new Vector2(0.16f, -0.27f), new Vector2(0.2f, 0.17f), new Vector2(-0.2f, 0.17f));
                    for (int i = -2; i <= 2; i++) shapes.Disc(at + new Vector2(i * 0.11f, 0.26f + (i == 0 ? 0.06f : 0f)), 0.05f, edge);
                    break;
                case Chess.King:
                    Poly(at, 1f, edge, new Vector2(-0.2f, -0.3f), new Vector2(0.2f, -0.3f), new Vector2(0.2f, 0.16f), new Vector2(-0.2f, 0.16f));
                    Poly(at, 1f, ink, new Vector2(-0.16f, -0.27f), new Vector2(0.16f, -0.27f), new Vector2(0.16f, 0.13f), new Vector2(-0.16f, 0.13f));
                    shapes.FillRect(new Rect(at.x - 0.035f, at.y + 0.14f, 0.07f, 0.24f), edge);
                    shapes.FillRect(new Rect(at.x - 0.11f, at.y + 0.24f, 0.22f, 0.06f), edge);
                    break;
            }
            Base(at, ink, edge);
        }

        void CheckersPiece(int piece, Vector2 at)
        {
            bool light = piece > 0;
            Color ink = light ? new Color(0.93f, 0.4f, 0.32f) : new Color(0.2f, 0.2f, 0.26f);
            Color rim = light ? new Color(0.6f, 0.2f, 0.18f) : new Color(0.55f, 0.55f, 0.62f);
            shapes.Disc(at + new Vector2(0f, -0.05f), 0.38f, rim);
            shapes.Disc(at, 0.36f, ink);
            shapes.Circle(at, 0.25f, rim);
            if (Math.Abs(piece) == 2)
            {
                // A crown of three points
                Poly(at, 1f, new Color(0.98f, 0.82f, 0.3f), new Vector2(-0.16f, -0.08f), new Vector2(0.16f, -0.08f), new Vector2(0.16f, 0.06f), new Vector2(-0.16f, 0.06f));
                for (int i = -1; i <= 1; i++) Poly(at, 1f, new Color(0.98f, 0.82f, 0.3f), new Vector2(i * 0.11f - 0.05f, 0.05f), new Vector2(i * 0.11f + 0.05f, 0.05f), new Vector2(i * 0.11f, 0.16f));
            }
        }

        void LateUpdate()
        {
            shapes.Clear();
            shapes.FillRect(new Rect(-0.25f, -0.25f, 8.5f, 8.5f), new Color(0.24f, 0.2f, 0.17f));
            for (int sq = 0; sq < 64; sq++)
            {
                int f = Chess.File(sq), r = Chess.Rank(sq);
                Color c = (f + r) % 2 == 0 ? Dark : Light;
                if (sq == lastFrom || sq == lastTo) c = Color.Lerp(c, new Color(0.95f, 0.85f, 0.35f), 0.45f);
                if (sq == selected) c = Color.Lerp(c, new Color(0.4f, 0.75f, 0.95f), 0.55f);
                shapes.FillRect(new Rect(f, r, 1f, 1f), c);
            }

            if (kind == GameKind.Chess)
            {
                if (chess.InCheck(chess.Side))
                {
                    int k = chess.KingSquare(chess.Side);
                    shapes.FillRect(new Rect(Chess.File(k), Chess.Rank(k), 1f, 1f), new Color(0.9f, 0.25f, 0.2f, 0.55f));
                }
                if (showThreats)
                    for (int sq = 0; sq < 64; sq++)
                        if (chess.Squares[sq] * chess.Side > 0 && chess.Attacked(sq, -chess.Side))
                            shapes.Rect(new Rect(Chess.File(sq) + 0.06f, Chess.Rank(sq) + 0.06f, 0.88f, 0.88f), new Color(0.9f, 0.25f, 0.2f));
                for (int sq = 0; sq < 64; sq++)
                    if (chess.Squares[sq] != 0) ChessPiece(chess.Squares[sq], new Vector2(Chess.File(sq) + 0.5f, Chess.Rank(sq) + 0.5f));
                if (selected >= 0)
                    foreach (var m in chess.LegalMoves())
                        if (m.From == selected) Target(m.To, chess.Squares[m.To] != 0);
            }
            else
            {
                var legal = checkers.LegalMoves();
                for (int sq = 0; sq < 64; sq++)
                    if (checkers.Squares[sq] != 0) CheckersPiece(checkers.Squares[sq], new Vector2(Chess.File(sq) + 0.5f, Chess.Rank(sq) + 0.5f));
                // When a capture is forced, ring every piece that must take
                if (!MachineToMove && legal.Count > 0 && legal[0].Captured.Count > 0)
                    foreach (int from in legal.Select(m => m.From).Distinct())
                        shapes.Circle(new Vector2(Chess.File(from) + 0.5f, Chess.Rank(from) + 0.5f), 0.44f, new Color(0.98f, 0.82f, 0.3f));
                if (selected >= 0)
                    foreach (var m in legal)
                        if (m.From == selected)
                        {
                            for (int i = 1; i < m.Path.Count; i++)
                                shapes.ThickLine(Centre(m.Path[i - 1]), Centre(m.Path[i]), 0.06f, new Color(0.4f, 0.75f, 0.95f, 0.7f));
                            Target(m.To, false);
                        }
            }
            shapes.Render();
        }

        static Vector2 Centre(int sq) => new Vector2(Chess.File(sq) + 0.5f, Chess.Rank(sq) + 0.5f);

        void Target(int sq, bool capture)
        {
            if (capture) shapes.Circle(Centre(sq), 0.45f, new Color(0.15f, 0.15f, 0.2f, 0.6f));
            else shapes.Disc(Centre(sq), 0.13f, new Color(0.15f, 0.15f, 0.2f, 0.45f));
        }

        void OnGUI()
        {
            var cam = camera2D.Camera;
            var label = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(13 * PanelGUI.Scale) };
            label.normal.textColor = new Color(0.8f, 0.8f, 0.8f);
            for (int i = 0; i < 8; i++)
            {
                Vector3 file = cam.WorldToScreenPoint(new Vector3(i + 0.5f, -0.45f, 0f));
                GUI.Label(new Rect(file.x - 20f, Screen.height - file.y - 10f, 40f, 20f), ((char)('a' + i)).ToString(), label);
                Vector3 rank = cam.WorldToScreenPoint(new Vector3(-0.45f, i + 0.5f, 0f));
                GUI.Label(new Rect(rank.x - 20f, Screen.height - rank.y - 10f, 40f, 20f), (i + 1).ToString(), label);
            }

            var style = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(22 * PanelGUI.Scale), wordWrap = false };
            style.normal.textColor = Color.white;
            float centre = (Screen.width - PanelGUI.ScreenWidth + PanelGUI.LeftInset) / 2f;
            string sideName = kind == GameKind.Chess ? (Side > 0 ? "White" : "Black") : (Side > 0 ? "Light" : "Dark");
            string top = result ?? $"{sideName} to move" + (thinking != null ? " · thinking…" : "");
            GUI.Label(new Rect(centre - 300f, 4f * PanelGUI.Scale, 600f, 30f * PanelGUI.Scale), top, style);

            PanelGUI.Begin();
            PanelGUI.Title("Board Games", "Chess and checkers against a search");
            PanelGUI.Header("Game");
            if (PanelGUI.Button(kind == GameKind.Chess ? "Switch to checkers (Tab)" : "Switch to chess (Tab)"))
            {
                kind = kind == GameKind.Chess ? GameKind.Checkers : GameKind.Chess;
                NewGame();
            }
            machineWhite = PanelGUI.Toggle(kind == GameKind.Chess ? "Machine plays white (P)" : "Machine plays light (P)", machineWhite);
            machineBlack = PanelGUI.Toggle(kind == GameKind.Chess ? "Machine plays black" : "Machine plays dark", machineBlack);
            PanelGUI.Value("Moves played", $"{history.Count}");
            PanelGUI.Value("Last moves", string.Join(" ", history.Skip(Math.Max(0, history.Count - 4))));
            if (kind == GameKind.Chess)
            {
                PanelGUI.Value("Castling · en passant", $"{chess.ToFen().Split(' ')[2]} · {(chess.EnPassant < 0 ? "–" : Chess.Square(chess.EnPassant))}");
                PanelGUI.Value("Quiet half-moves", $"{chess.HalfMoves} of 100");
                showThreats = PanelGUI.Toggle("Show attacked pieces", showThreats);
                PanelGUI.Muted("Castling may not start, pass or end on an attacked square. A pawn reaching the last row becomes a queen; hold N while clicking for a knight.");
            }
            else
            {
                PanelGUI.Value("Men · kings (light)", $"{checkers.Count(1, false)} · {checkers.Count(1, true)}");
                PanelGUI.Value("Men · kings (dark)", $"{checkers.Count(-1, false)} · {checkers.Count(-1, true)}");
                PanelGUI.Muted("Taking is compulsory and a jump goes on while it can. A man that reaches the far row is crowned and the move ends.");
            }

            PanelGUI.Header("The search");
            if (kind == GameKind.Chess)
                chessAi.Depth = PanelGUI.IntSlider("Depth (half-moves)", chessAi.Depth, 1, 4);
            else
                checkersAi.Depth = PanelGUI.IntSlider("Depth (moves)", checkersAi.Depth, 1, 9);
            moveDelay = PanelGUI.Slider("Pause before a move", moveDelay, 0f, 1.5f, "0.00 s");
            PanelGUI.Value("Positions looked at", $"{lastNodes:N0} in {lastThinkTime * 1000f:0} ms");
            PanelGUI.Value("Score (+ is " + (kind == GameKind.Chess ? "white" : "light") + ")", $"{lastScore / 100f:+0.00;-0.00}");
            PanelGUI.Muted(kind == GameKind.Chess
                ? "Alpha-beta to the set depth, then captures only until the board is quiet, so it never stops halfway through a trade. Captures are tried first, the most valuable victim by the cheapest attacker."
                : "Alpha-beta over whole moves, and it keeps going past the depth while a capture is forced. Men are worth 100, kings 160.");
            if (PanelGUI.Button("Take back (Backspace)")) Undo();
            if (PanelGUI.Button("New game (Enter)")) NewGame();
            PanelGUI.End();
        }
    }
}
