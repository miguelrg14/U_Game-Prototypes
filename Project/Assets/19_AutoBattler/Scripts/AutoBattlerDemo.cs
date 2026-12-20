// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using Prototypes.Shared;

namespace Prototypes.AutoBattler
{
    /// <summary> Buy units from a shared pool, merge copies into stars, field traits, and watch the board fight on its own </summary>
    [DemoScene("AB_AutoBattler")]
    public class AutoBattlerDemo : MonoBehaviour
    {
        const float R = 0.6f, RowStep = 0.9f, BenchY = -1.45f, ShopY = -3.05f, CardW = 1.5f, CardH = 1.2f;
        static readonly float ColStep = Mathf.Sqrt(3f) * R;
        static readonly float MidX = 3.25f * ColStep;

        enum Phase { Shop, Fight, Result, GameOver }

        Game game;
        Phase phase;
        Combat fight;
        int seed = Environment.TickCount & 0xffff;
        float timer, accumulator, speed = 1.5f;
        bool autopilot;
        Spot? selected;
        string note = "";
        float noteTimer;
        readonly Brain brain = new Brain();
        readonly Dictionary<Fighter, Vector2> shown = new Dictionary<Fighter, Vector2>();
        readonly List<(Vector2 a, Vector2 b, float age, float life, Color color, int kind)> effects = new List<(Vector2, Vector2, float, float, Color, int)>();

        ShapeBatch shapes;
        Camera2D camera2D;

        static readonly Color[] TraitColors =
        {
            new Color(0.45f, 0.62f, 0.85f), new Color(0.95f, 0.45f, 0.2f), new Color(0.35f, 0.8f, 0.45f), new Color(0.72f, 0.45f, 0.92f),
        };

        static readonly Color[] CostColors = { new Color(0.42f, 0.45f, 0.5f), new Color(0.25f, 0.55f, 0.62f), new Color(0.78f, 0.6f, 0.22f) };
        static readonly Color Gold = new Color(1f, 0.82f, 0.25f);

        void Awake()
        {
            shapes = new ShapeBatch();
            var cam = Camera.main;
            if (cam != null)
            {
                if (!cam.TryGetComponent(out camera2D)) camera2D = cam.gameObject.AddComponent<Camera2D>();
                cam.backgroundColor = new Color32(30, 34, 46, 255);
                camera2D.AllowPan = false;
                camera2D.View = new Rect(-1.1f, -4.6f, 9f, 11.8f);
            }
            autopilot = Array.IndexOf(Environment.GetCommandLineArgs(), "-abBot") >= 0;
            if (autopilot)
            {
                seed = 1;
                speed = 2.5f;
            }
            NewGame();
        }

        void OnDestroy() => shapes?.Dispose();

        void NewGame()
        {
            game = new Game(seed++);
            fight = null;
            selected = null;
            effects.Clear();
            OpenShop();
        }

        void OpenShop()
        {
            phase = Phase.Shop;
            timer = 0f;
            brain.Shop(game.Players[1], game.Pool, game.Round);
            if (autopilot) brain.Shop(game.Players[0], game.Pool, game.Round);
        }

        void BeginFight()
        {
            selected = null;
            fight = game.StartFight();
            shown.Clear();
            foreach (var f in fight.Fighters) shown[f] = HexCentre(f.Col, f.Row);
            accumulator = 0f;
            phase = Phase.Fight;
        }

        void Say(string text)
        {
            note = text;
            noteTimer = 1.6f;
        }

        static Vector2 HexCentre(float col, float row) => new Vector2(col * ColStep + ((int)row & 1) * ColStep * 0.5f, row * RowStep);
        static Vector2 BenchCentre(int i) => new Vector2(MidX + (i - 3.5f) * 1.02f, BenchY);
        static Vector2 CardCorner(int i) => new Vector2(MidX + (i - 2f) * 1.62f - CardW / 2f, ShopY - CardH / 2f);

        // ───────────────────────────── Update ─────────────────────────────

        void Update()
        {
            float dt = Time.deltaTime;
            noteTimer -= dt;
            for (int i = effects.Count - 1; i >= 0; i--)
            {
                var e = effects[i];
                e.age += dt * Mathf.Max(1f, speed * 0.7f);
                if (e.age >= e.life) effects.RemoveAt(i);
                else effects[i] = e;
            }
            if (LabInput.KeyDown(Key.Enter)) NewGame();
            if (LabInput.KeyDown(Key.P)) SetAutopilot(!autopilot);

            switch (phase)
            {
                case Phase.Shop:
                    timer += dt;
                    if (autopilot)
                    {
                        if (timer > 1.4f / Mathf.Sqrt(speed)) BeginFight();
                        break;
                    }
                    if (LabInput.KeyDown(Key.D)) Reroll();
                    if (LabInput.KeyDown(Key.F)) BuyXp();
                    if (LabInput.KeyDown(Key.S)) SellSelected();
                    if (LabInput.KeyDown(Key.Space)) BeginFight();
                    if (LabInput.LeftDown && !LabInput.MouseOverPanel) Click();
                    if (LabInput.RightDown) selected = null;
                    break;
                case Phase.Fight:
                    accumulator += dt * speed;
                    while (accumulator >= Combat.Dt && !fight.Over)
                    {
                        accumulator -= Combat.Dt;
                        fight.Step();
                        foreach (var ev in fight.Events) Effect(ev);
                    }
                    if (fight.Over)
                    {
                        game.EndFight();
                        phase = Phase.Result;
                        timer = 0f;
                    }
                    break;
                case Phase.Result:
                    timer += dt;
                    if (timer > 2f / Mathf.Sqrt(speed))
                    {
                        if (game.Over)
                        {
                            phase = Phase.GameOver;
                            timer = 0f;
                        }
                        else
                        {
                            game.StartRound();
                            fight = null;
                            OpenShop();
                        }
                    }
                    break;
                case Phase.GameOver:
                    timer += dt;
                    if (autopilot && timer > 3f) NewGame();
                    break;
            }

            if (fight != null)
                foreach (var f in fight.Fighters)
                    shown[f] = Vector2.Lerp(shown[f], HexCentre(f.Col, f.Row), 1f - Mathf.Exp(-dt * 7f * Mathf.Sqrt(speed)));
        }

        void SetAutopilot(bool on)
        {
            autopilot = on;
            if (on && phase == Phase.Shop)
            {
                selected = null;
                brain.Shop(game.Players[0], game.Pool, game.Round);
            }
        }

        Player Me => game.Players[0];

        void Reroll()
        {
            if (!Me.Reroll(game.Pool)) Say("A reroll costs 2 gold");
        }

        void BuyXp()
        {
            if (!Me.BuyXp()) Say(Me.Level >= 8 ? "Already at the top level" : "Experience costs 4 gold");
        }

        void SellSelected()
        {
            if (selected == null) return;
            var p = Me.At(selected.Value);
            if (p == null) return;
            Me.Sell(p, game.Pool);
            Say($"Sold {p.Def.Name} for {p.Value} gold");
            selected = null;
        }

        void Click()
        {
            Vector2 w = camera2D.Camera.ScreenToWorldPoint(LabInput.MousePosition);
            for (int i = 0; i < Me.Shop.Length; i++)
            {
                var c = CardCorner(i);
                if (w.x < c.x || w.x > c.x + CardW || w.y < c.y || w.y > c.y + CardH) continue;
                var d = Me.Shop[i];
                if (d == null) return;
                if (!Me.Buy(i)) Say(Me.Gold < d.Cost ? $"{d.Name} costs {d.Cost} gold" : "The bench is full");
                selected = null;
                return;
            }
            Spot? at = null;
            for (int i = 0; i < Player.BenchSize; i++)
                if ((w - BenchCentre(i)).sqrMagnitude < 0.48f * 0.48f) at = Spot.OnBench(i);
            for (int c = 0; c < Hex.Cols; c++)
                for (int r = 0; r < Player.OwnRows; r++)
                    if ((w - HexCentre(c, r)).sqrMagnitude < R * R * 0.8f) at = Spot.OnBoard(c, r);
            if (at == null)
            {
                selected = null;
                return;
            }
            if (selected == null)
            {
                if (Me.At(at.Value) != null) selected = at;
                return;
            }
            if (selected.Value.Equals(at.Value))
            {
                selected = null;
                return;
            }
            if (!Me.Move(selected.Value, at.Value))
            {
                if (Me.At(at.Value) != null) selected = at;
                else
                {
                    Say($"Level {Me.Level} fields {Me.Level} units: buy experience for more");
                    selected = null;
                }
                return;
            }
            selected = null;
        }

        void Effect(CombatEvent ev)
        {
            if (!shown.TryGetValue(ev.From, out var a)) return;
            var b = ev.To != null && shown.TryGetValue(ev.To, out var t) ? t : a;
            var colour = TraitColors[(int)ev.From.Piece.Def.A];
            switch (ev.Kind)
            {
                case "hit":
                    if (ev.From.Range > 1) effects.Add((a, b, 0f, 0.22f, colour, 0));
                    else effects.Add((b, b, 0f, 0.18f, Color.white, 2));
                    break;
                case "spell":
                    effects.Add((a, b, 0f, 0.35f, colour, 3));
                    break;
                case "cast":
                    effects.Add((a, a, 0f, 0.6f, colour, 1));
                    break;
                case "die":
                    effects.Add((b, b, 0f, 0.7f, new Color(1f, 0.4f, 0.3f), 1));
                    break;
            }
        }

        // ───────────────────────────── Drawing ─────────────────────────────

        readonly List<Vector3> poly = new List<Vector3>(6);

        void HexShape(Vector2 c, float radius, Color color)
        {
            poly.Clear();
            for (int k = 0; k < 6; k++)
            {
                float a = Mathf.Deg2Rad * (90f + 60f * k);
                poly.Add(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius);
            }
            shapes.ConvexPolygon(poly, color);
        }

        void LateUpdate()
        {
            shapes.Clear();
            // The board: our half below, the rival's above
            for (int r = 0; r < Hex.Rows; r++)
                for (int c = 0; c < Hex.Cols; c++)
                {
                    bool own = r < Player.OwnRows;
                    var centre = HexCentre(c, r);
                    HexShape(centre, R * 1.02f, new Color(0.13f, 0.15f, 0.2f));
                    HexShape(centre, R * 0.92f, own ? new Color(0.24f, 0.31f, 0.27f) : new Color(0.3f, 0.24f, 0.25f));
                    if (phase == Phase.Shop && own && selected.HasValue && !selected.Value.Bench && selected.Value.Col == c && selected.Value.Row == r)
                        HexShape(centre, R * 0.92f, new Color(0.3f, 0.55f, 0.75f));
                }
            shapes.ThickLine(new Vector2(-0.7f, 3.5f * RowStep), new Vector2(7.5f * ColStep, 3.5f * RowStep), 0.04f, new Color(1f, 1f, 1f, 0.25f));

            // Bench and shop
            for (int i = 0; i < Player.BenchSize; i++)
            {
                var c = BenchCentre(i);
                bool sel = phase == Phase.Shop && selected.HasValue && selected.Value.Bench && selected.Value.Index == i;
                shapes.FillRect(new Rect(c.x - 0.46f, c.y - 0.46f, 0.92f, 0.92f), sel ? new Color(0.3f, 0.55f, 0.75f) : new Color(0.2f, 0.22f, 0.28f));
                shapes.Rect(new Rect(c.x - 0.46f, c.y - 0.46f, 0.92f, 0.92f), new Color(0.35f, 0.38f, 0.46f));
                if (Me.Bench[i] != null) Unit(c, Me.Bench[i], 0, 0.36f);
            }
            for (int i = 0; i < Me.Shop.Length; i++)
            {
                var c = CardCorner(i);
                var d = Me.Shop[i];
                shapes.FillRect(new Rect(c.x, c.y, CardW, CardH), d == null ? new Color(0.16f, 0.17f, 0.22f) : CostColors[d.Cost - 1] * 0.55f + new Color(0, 0, 0, 1));
                if (d == null) continue;
                shapes.Rect(new Rect(c.x, c.y, CardW, CardH), CostColors[d.Cost - 1]);
                if (Me.AllPieces().Count(p => p.Def == d && p.Stars == 1) >= 2)
                    for (int k = 1; k <= 3; k++) shapes.Rect(new Rect(c.x - 0.025f * k, c.y - 0.025f * k, CardW + 0.05f * k, CardH + 0.05f * k), Gold);
                Unit(c + new Vector2(CardW / 2f, CardH * 0.66f), new Piece { Def = d }, 0, 0.3f);
            }

            // Units: in a fight the fighters, otherwise both players' boards
            if (fight != null)
                foreach (var f in fight.Fighters)
                {
                    if (!f.Alive) continue;
                    var at = shown[f];
                    Unit(at, f.Piece, f.Team, 0.4f, f.Flash);
                    Bars(at, f.Hp / f.MaxHp, f.Shield / f.MaxHp, f.Mana / f.ManaMax);
                    if (f.StunTimer > 0f)
                        for (int k = 0; k < 3; k++)
                        {
                            float a = Time.time * 5f + k * 2.1f;
                            shapes.Disc(at + new Vector2(Mathf.Cos(a) * 0.3f, 0.5f + Mathf.Sin(a) * 0.08f), 0.05f, Gold);
                        }
                    if (f.CastFlash > 0f) shapes.Circle(at, 0.45f + (1f - f.CastFlash) * 0.5f, new Color(1f, 1f, 1f, f.CastFlash));
                }
            else
            {
                foreach (var kv in Me.Board) Unit(HexCentre(kv.Key.col, kv.Key.row), kv.Value, 0, 0.4f);
                foreach (var kv in game.Players[1].Board)
                    Unit(HexCentre(Hex.Cols - 1 - kv.Key.col, Hex.Rows - 1 - kv.Key.row), kv.Value, 1, 0.4f);
            }

            foreach (var e in effects)
            {
                float k = e.age / e.life;
                var col = new Color(e.color.r, e.color.g, e.color.b, 1f - k);
                switch (e.kind)
                {
                    case 0: // a bolt flying from shooter to target
                        var head = Vector2.Lerp(e.a, e.b, Mathf.Min(1f, k * 1.6f));
                        shapes.ThickLine(Vector2.Lerp(e.a, head, 0.6f), head, 0.07f, col);
                        break;
                    case 1:
                        shapes.Circle(e.a, 0.3f + k * 0.9f, col);
                        shapes.Circle(e.a, 0.25f + k * 0.7f, col);
                        break;
                    case 2:
                        for (int s = 0; s < 4; s++)
                        {
                            float a = s * Mathf.PI / 2f + 0.6f;
                            var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                            shapes.Line(e.a + dir * (0.15f + k * 0.2f), e.a + dir * (0.3f + k * 0.25f), col);
                        }
                        break;
                    default:
                        shapes.ThickLine(e.a, e.b, 0.12f * (1f - k), col);
                        shapes.Disc(e.b, 0.2f + k * 0.3f, new Color(col.r, col.g, col.b, col.a * 0.5f));
                        break;
                }
            }
            shapes.Render();
        }

        /// <summary> A unit token: outer ring in its second trait, centre in its first, stars on top, team rim </summary>
        void Unit(Vector2 c, Piece p, int team, float radius, float flash = 0f)
        {
            var d = p.Def;
            shapes.Disc(c, radius * 1.12f, team == 0 ? new Color(0.92f, 0.95f, 1f) : new Color(0.9f, 0.25f, 0.25f));
            shapes.Disc(c, radius, TraitColors[(int)d.B]);
            shapes.Disc(c, radius * 0.72f, Color.Lerp(TraitColors[(int)d.A] * 0.8f + new Color(0, 0, 0, 1), Color.white, flash * 0.7f));
            if (d.Range > 1) shapes.Circle(c, radius * 0.5f, new Color(1f, 1f, 1f, 0.5f)); // ranged units carry an inner ring
            for (int s = 0; s < p.Stars; s++)
            {
                var at = c + new Vector2((s - (p.Stars - 1) / 2f) * radius * 0.42f, -radius * 1.08f);
                shapes.Disc(at, radius * 0.17f, new Color(0.15f, 0.12f, 0.05f));
                shapes.Disc(at, radius * 0.13f, Gold);
            }
        }

        void Bars(Vector2 c, float hp, float shield, float mana)
        {
            float w = 0.74f, x = c.x - w / 2f, y = c.y + 0.5f;
            shapes.FillRect(new Rect(x - 0.02f, y - 0.09f, w + 0.04f, 0.2f), new Color(0.05f, 0.05f, 0.07f));
            shapes.FillRect(new Rect(x, y, w * Mathf.Clamp01(hp), 0.09f), Color.Lerp(new Color(0.9f, 0.25f, 0.2f), new Color(0.35f, 0.85f, 0.35f), hp));
            if (shield > 0f) shapes.FillRect(new Rect(x, y + 0.06f, w * Mathf.Clamp01(shield), 0.03f), Color.white);
            shapes.FillRect(new Rect(x, y - 0.07f, w * Mathf.Clamp01(mana), 0.05f), new Color(0.35f, 0.6f, 1f));
        }

        // ───────────────────────────── GUI ─────────────────────────────

        float Ppu => camera2D.Camera.pixelHeight / (2f * camera2D.Camera.orthographicSize);

        void Label(Vector2 world, string text, GUIStyle style, float width = 200f)
        {
            var sp = camera2D.Camera.WorldToScreenPoint(world);
            float h = style.fontSize * 2.4f;
            GUI.Label(new Rect(sp.x - width / 2f, Screen.height - sp.y - h / 2f, width, h), text, style);
        }

        static string Short(UnitDef d) => d.Name.Substring(0, 2);

        void OnGUI()
        {
            if (camera2D == null) return;
            float ppu = Ppu;
            var token = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, fontSize = Mathf.Max(8, Mathf.RoundToInt(ppu * 0.24f)), wordWrap = false };
            token.normal.textColor = Color.white;
            var small = new GUIStyle(token) { fontSize = Mathf.Max(8, Mathf.RoundToInt(ppu * 0.16f)) };
            var cardName = new GUIStyle(token) { fontSize = Mathf.Max(8, Mathf.RoundToInt(ppu * 0.2f)) };

            for (int i = 0; i < Player.BenchSize; i++)
                if (Me.Bench[i] != null) Label(BenchCentre(i), Short(Me.Bench[i].Def), small);
            for (int i = 0; i < Me.Shop.Length; i++)
            {
                var d = Me.Shop[i];
                if (d == null) continue;
                var c = CardCorner(i);
                Label(c + new Vector2(CardW / 2f, CardH * 0.66f), Short(d), small);
                Label(c + new Vector2(CardW / 2f, CardH * 0.3f), $"{d.Name}  {d.Cost}g", cardName);
                var traits = new GUIStyle(small) { richText = true };
                Label(c + new Vector2(CardW / 2f, CardH * 0.12f), $"<color=#{ColorUtility.ToHtmlStringRGB(TraitColors[(int)d.A])}>{d.A}</color> · <color=#{ColorUtility.ToHtmlStringRGB(TraitColors[(int)d.B])}>{d.B}</color>", traits);
            }
            if (fight != null)
            {
                foreach (var f in fight.Fighters)
                    if (f.Alive) Label(shown[f], Short(f.Piece.Def), token);
            }
            else
            {
                foreach (var kv in Me.Board) Label(HexCentre(kv.Key.col, kv.Key.row), Short(kv.Value.Def), token);
                foreach (var kv in game.Players[1].Board) Label(HexCentre(Hex.Cols - 1 - kv.Key.col, Hex.Rows - 1 - kv.Key.row), Short(kv.Value.Def), token);
            }

            // Status line along the bottom
            var status = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(20 * PanelGUI.Scale), wordWrap = false };
            status.normal.textColor = Color.white;
            float centre = (Screen.width - PanelGUI.ScreenWidth + PanelGUI.LeftInset) / 2f;
            var rival = game.Players[1];
            string line = phase switch
            {
                Phase.Shop => autopilot ? $"Round {game.Round} · both sides shop" : $"Round {game.Round} · shop and place your units · Space to fight",
                Phase.Fight => $"Round {game.Round} · {fight.Survivors(0)} against {fight.Survivors(1)} · {fight.Time:0.0} s",
                Phase.Result => game.LastResult,
                _ => Me.Alive ? $"You won in {game.Round} rounds · Enter for a new game" : $"The rival won in {game.Round} rounds · Enter for a new game",
            };
            if (noteTimer > 0f) line = note;
            GUI.Label(new Rect(centre - 400f, 8f * PanelGUI.Scale, 800f, 30f * PanelGUI.Scale), line, status);

            PanelGUI.Begin();
            PanelGUI.Title("Auto Battler", "Shop, merge, and let the board fight");
            PanelGUI.Header($"You · round {game.Round}");
            PanelGUI.Value("Health · rival", $"{Me.Hp} · {rival.Hp}");
            PanelGUI.Value("Gold (next income)", $"{Me.Gold} (+{Me.Income()})");
            PanelGUI.Value("Level · experience", Me.Level >= 8 ? "8 · top" : $"{Me.Level} · {Me.Xp}/{Player.XpToNext[Me.Level]}");
            PanelGUI.Value("Units fielded", $"{Me.Board.Count} of {Me.Level}");
            PanelGUI.Value("Streak · rival", $"{Me.Streak:+0;-0;0} · {rival.Streak:+0;-0;0}");
            if (phase == Phase.Shop && !autopilot)
            {
                if (PanelGUI.Button("Reroll the shop · 2 gold (D)")) Reroll();
                if (PanelGUI.Button("Buy 4 experience · 4 gold (F)")) BuyXp();
                if (selected.HasValue && Me.At(selected.Value) is Piece sp && PanelGUI.Button($"Sell {sp.Def.Name} · {sp.Value} gold (S)")) SellSelected();
                if (PanelGUI.Button("Fight (Space)")) BeginFight();
            }

            PanelGUI.Header("Your traits");
            var counts = Combat.TraitCounts(Me.Board.Values);
            for (int t = 0; t < 4; t++)
            {
                int level = Roster.TraitLevel(counts[t]);
                PanelGUI.Value($"{(Trait)t} {counts[t]}/{(counts[t] >= 2 ? 4 : 2)}", Roster.TraitBonus((Trait)t, level));
            }
            PanelGUI.Muted("Click a card to buy. Click a unit, then a hex or bench slot, to move it. Three copies merge into a star; three two-stars into a three-star. Different units with a trait turn on its bonus at 2 and 4.");

            PanelGUI.Header("Fight");
            bool want = PanelGUI.Toggle("Autopilot: the brain plays you too (P)", autopilot);
            if (want != autopilot) SetAutopilot(want);
            speed = PanelGUI.Slider("Speed", speed, 0.5f, 6f, "0.0");
            PanelGUI.Muted("Each unit walks to the nearest enemy along a free path, hits it, and fills its mana bar by hitting and being hit; a full bar casts its ability. The rival banks gold for interest, buys copies for merges and units that finish a trait.");
            if (PanelGUI.Button("New game (Enter)")) NewGame();
            PanelGUI.End();
        }
    }
}
