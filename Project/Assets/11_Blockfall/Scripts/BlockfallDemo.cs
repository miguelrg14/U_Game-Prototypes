// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Prototypes.Shared;

namespace Prototypes.Blockfall
{
    /// <summary> The falling-block puzzle, with a bot that weighs height, holes, bumps and rows </summary>
    [DemoScene("BF_Blockfall")]
    public class BlockfallDemo : MonoBehaviour
    {
        const float Dt = 1f / 120f;
        const float RepeatDelay = 0.17f, RepeatRate = 0.05f;

        Board board;
        readonly BlockBot bot = new BlockBot();
        int seed = Environment.TickCount;
        float accumulator, repeatTimer, botTimer, botRate = 0.04f;
        int heldDirection;
        bool autopilot, showGhost = true, showBotTarget;
        int best;
        readonly List<(int row, float age)> flashes = new List<(int, float)>();

        ShapeBatch shapes;
        Camera2D camera2D;

        static readonly Color[] Colors =
        {
            new Color(0.3f, 0.85f, 0.95f), new Color(0.98f, 0.85f, 0.3f), new Color(0.7f, 0.4f, 0.9f), new Color(0.45f, 0.85f, 0.4f),
            new Color(0.95f, 0.35f, 0.35f), new Color(0.35f, 0.5f, 0.95f), new Color(0.98f, 0.6f, 0.25f),
        };

        void Awake()
        {
            shapes = new ShapeBatch();
            var cam = Camera.main;
            if (cam != null)
            {
                if (!cam.TryGetComponent(out camera2D)) camera2D = cam.gameObject.AddComponent<Camera2D>();
                cam.backgroundColor = new Color32(22, 22, 34, 255);
                camera2D.AllowPan = false;
                camera2D.View = new Rect(-7f, -1f, Board.Width + 14f, Board.Visible + 2f);
            }
            best = PlayerPrefs.GetInt("Prototypes.Blockfall.Best", 0);
            autopilot = Array.IndexOf(Environment.GetCommandLineArgs(), "-bfBot") >= 0;
            if (autopilot) seed = 1;
            NewGame();
        }

        void OnDestroy() => shapes?.Dispose();

        void NewGame()
        {
            board = new Board(seed++);
            bot.Target = null;
            flashes.Clear();
            board.RowsCleared += rows =>
            {
                foreach (int r in rows) flashes.Add((r, 0f));
            };
        }

        void Update()
        {
            if (LabInput.KeyDown(Key.P))
            {
                autopilot = !autopilot;
                bot.Target = null;
            }
            if (board.Over && (LabInput.KeyDown(Key.Enter) || autopilot && Time.frameCount % 200 == 0)) NewGame();

            if (autopilot)
            {
                botTimer -= Time.deltaTime;
                while (botTimer <= 0f && !board.Over)
                {
                    botTimer += botRate;
                    bot.Play(board);
                }
            }
            else if (!board.Over) HandleKeys();

            accumulator = Mathf.Min(accumulator + Time.deltaTime, 0.1f);
            bool soft = !autopilot && (LabInput.KeyHeld(Key.DownArrow) || LabInput.KeyHeld(Key.S));
            while (accumulator >= Dt)
            {
                accumulator -= Dt;
                board.Step(soft, Dt);
            }
            if (board.Score > best && !autopilot)
            {
                best = board.Score;
                PlayerPrefs.SetInt("Prototypes.Blockfall.Best", best);
            }
            for (int i = flashes.Count - 1; i >= 0; i--)
            {
                var (row, age) = flashes[i];
                age += Time.deltaTime;
                if (age > 0.35f) flashes.RemoveAt(i);
                else flashes[i] = (row, age);
            }
        }

        void HandleKeys()
        {
            if (LabInput.KeyDown(Key.UpArrow) || LabInput.KeyDown(Key.X) || LabInput.KeyDown(Key.W)) board.Turn(1);
            if (LabInput.KeyDown(Key.Z) || LabInput.KeyDown(Key.Q)) board.Turn(-1);
            if (LabInput.KeyDown(Key.C) || LabInput.KeyDown(Key.LeftShift)) board.Hold();
            if (LabInput.KeyDown(Key.Space))
            {
                board.HardDrop();
                return;
            }
            // Held sideways keys repeat after a short wait, the way game pads do
            int dir = (LabInput.KeyHeld(Key.RightArrow) || LabInput.KeyHeld(Key.D) ? 1 : 0) - (LabInput.KeyHeld(Key.LeftArrow) || LabInput.KeyHeld(Key.A) ? 1 : 0);
            if (dir != heldDirection)
            {
                heldDirection = dir;
                repeatTimer = RepeatDelay;
                if (dir != 0) board.Move(dir);
            }
            else if (dir != 0)
            {
                repeatTimer -= Time.deltaTime;
                while (repeatTimer <= 0f)
                {
                    repeatTimer += RepeatRate;
                    board.Move(dir);
                }
            }
        }

        void Cell(float x, float y, Color c, float inset = 0.06f)
        {
            shapes.FillRect(new Rect(x + inset, y + inset, 1f - 2f * inset, 1f - 2f * inset), c);
            shapes.FillRect(new Rect(x + inset, y + 1f - inset - 0.12f, 1f - 2f * inset, 0.12f), Color.Lerp(c, Color.white, 0.35f));
        }

        void Mini(Shape s, Vector2 at, float scale)
        {
            foreach (var c in Shapes.Cells(s, 0))
                shapes.FillRect(new Rect(at.x + c.x * scale, at.y + c.y * scale, scale * 0.92f, scale * 0.92f), Colors[(int)s]);
        }

        void LateUpdate()
        {
            shapes.Clear();
            shapes.FillRect(new Rect(-0.15f, -0.15f, Board.Width + 0.3f, Board.Visible + 0.3f), new Color(0.35f, 0.35f, 0.5f));
            shapes.FillRect(new Rect(0f, 0f, Board.Width, Board.Visible), new Color(0.08f, 0.08f, 0.13f));
            for (int x = 1; x < Board.Width; x++) shapes.Line(new Vector2(x, 0f), new Vector2(x, Board.Visible), new Color(1f, 1f, 1f, 0.04f));
            for (int y = 1; y < Board.Visible; y++) shapes.Line(new Vector2(0f, y), new Vector2(Board.Width, y), new Color(1f, 1f, 1f, 0.04f));

            for (int x = 0; x < Board.Width; x++)
            for (int y = 0; y < Board.Visible; y++)
                if (board.Cells[x, y] != 0) Cell(x, y, board.Over ? Colors[board.Cells[x, y] - 1] * 0.5f + new Color(0, 0, 0, 0.5f) : Colors[board.Cells[x, y] - 1]);

            if (!board.Over)
            {
                if (showGhost)
                    foreach (var c in board.Landing().Cells())
                        if (c.y < Board.Visible) shapes.Rect(new Rect(c.x + 0.1f, c.y + 0.1f, 0.8f, 0.8f), Colors[(int)board.Current.Shape] * new Color(1, 1, 1, 0.5f));
                if (showBotTarget && autopilot && bot.Target.HasValue)
                {
                    var p = board.Current;
                    p.Turn = bot.Target.Value.turn;
                    p.Position = new Vector2Int(bot.Target.Value.x, Board.Height - 4);
                    if (board.Fits(p))
                    {
                        while (board.Fits(new Piece { Shape = p.Shape, Turn = p.Turn, Position = p.Position + Vector2Int.down })) p.Position.y--;
                        foreach (var c in p.Cells())
                            if (c.y < Board.Visible) shapes.FillRect(new Rect(c.x + 0.3f, c.y + 0.3f, 0.4f, 0.4f), new Color(1f, 1f, 1f, 0.6f));
                    }
                }
                foreach (var c in board.Current.Cells())
                    if (c.y < Board.Visible) Cell(c.x, c.y, Colors[(int)board.Current.Shape]);
            }
            foreach (var (row, age) in flashes)
                if (row < Board.Visible) shapes.FillRect(new Rect(0f, row, Board.Width, 1f), new Color(1f, 1f, 1f, 0.8f * (1f - age / 0.35f)));

            // Hold on the left, the next five on the right
            shapes.Rect(new Rect(-5.5f, Board.Visible - 4f, 4.5f, 3.5f), new Color(1f, 1f, 1f, 0.2f));
            if (board.Held.HasValue) Mini(board.Held.Value, new Vector2(-4.7f, Board.Visible - 3.6f), 0.7f);
            shapes.Rect(new Rect(Board.Width + 1f, Board.Visible - 14f, 4.5f, 13.5f), new Color(1f, 1f, 1f, 0.2f));
            for (int i = 0; i < 5; i++) Mini(board.Bag.Peek(i), new Vector2(Board.Width + 1.6f, Board.Visible - 3.4f - i * 2.6f), i == 0 ? 0.7f : 0.55f);
            shapes.Render();
        }

        void OnGUI()
        {
            var style = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(24 * PanelGUI.Scale), wordWrap = false };
            style.normal.textColor = Color.white;
            float centre = (Screen.width - PanelGUI.ScreenWidth + PanelGUI.LeftInset) / 2f;
            GUI.Label(new Rect(centre - 300f, 6f * PanelGUI.Scale, 600f, 30f * PanelGUI.Scale), $"{board.Score:N0}   ·   level {board.Level}   ·   {board.Lines} rows", style);
            if (board.Over)
            {
                style.fontSize = Mathf.RoundToInt(36 * PanelGUI.Scale);
                GUI.Label(new Rect(centre - 300f, Screen.height * 0.45f, 600f, 60f), "STACKED OUT · Enter", style);
            }

            PanelGUI.Begin();
            PanelGUI.Title("Blockfall", "Falling blocks, kicks, a bag and a bot");
            PanelGUI.Header("Game");
            PanelGUI.Value("Score · best", $"{board.Score:N0} · {best:N0}");
            PanelGUI.Value("Rows · pieces", $"{board.Lines} · {board.Pieces}");
            PanelGUI.Value("1 · 2 · 3 · 4 rows at once", $"{board.Cleared[1]} · {board.Cleared[2]} · {board.Cleared[3]} · {board.Cleared[4]}");
            PanelGUI.Value("Falls a row every", $"{Board.FallInterval(board.Level) * 1000f:0} ms");
            PanelGUI.Value("Lock wait · resets left", $"{Mathf.Max(0f, Board.LockDelay - board.LockTimer):0.00} s · {Board.MaxLockResets - board.LockResets}");
            showGhost = PanelGUI.Toggle("Show where it lands", showGhost);
            PanelGUI.Muted("Shapes come in shuffled sets of seven. A blocked turn tries small shifts sideways and up before it gives up.");

            PanelGUI.Header("Bot");
            autopilot = PanelGUI.Toggle("Autopilot (P)", autopilot);
            showBotTarget = PanelGUI.Toggle("Show the bot's chosen spot", showBotTarget);
            botRate = PanelGUI.Slider("Seconds per input", botRate, 0.005f, 0.2f, "0.000");
            bot.HeightWeight = PanelGUI.Slider("Weight: total height", bot.HeightWeight, -1f, 0f, "0.00");
            bot.HolesWeight = PanelGUI.Slider("Weight: holes", bot.HolesWeight, -1f, 0f, "0.00");
            bot.BumpWeight = PanelGUI.Slider("Weight: bumpiness", bot.BumpWeight, -1f, 0f, "0.00");
            bot.LinesWeight = PanelGUI.Slider("Weight: rows cleared", bot.LinesWeight, 0f, 2f, "0.00");
            PanelGUI.Muted($"Each piece, the bot drops every turn and column on a copy of the board ({bot.Evaluated} tried last time) " +
                           "and keeps the best by these weights. Set holes to zero and watch it bury itself.");
            if (PanelGUI.Button("New game (Enter)")) NewGame();
            PanelGUI.End();
        }
    }
}
