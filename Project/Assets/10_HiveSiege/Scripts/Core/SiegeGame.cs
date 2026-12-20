// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Prototypes.HiveSiege
{
    public enum SiegeState { Playing, WaveCleared, Lost }

    public struct Bug
    {
        public int Row, Column;
        public bool Alive;
        public int Points => Row == 0 ? 30 : Row < 3 ? 20 : 10;
    }

    /// <summary>
    ///     A fixed-screen shooter. A grid of beetles marches sideways one step at a time; when its edge reaches a wall
    ///     it drops a row and turns. The march waits a time proportional to how many beetles are left, so it speeds up
    ///     as the swarm thins. The lowest beetle of a column drops spores. The player has one shot on screen at a time,
    ///     and hides behind wax walls made of cells that crumble one cell per hit. A queen crosses the top now and then
    /// </summary>
    public sealed class SiegeGame
    {
        public const int Columns = 11, Rows = 5;
        public const float HalfWidth = 9f, Top = 11f, PlayerY = 0.6f;
        public const float CellX = 1.1f, CellY = 0.9f, BugHalf = 0.38f;
        public const float StepX = 0.3f, DropY = 0.6f;
        public const float SlowestStep = 0.55f, FastestStep = 0.05f;
        public const float PlayerSpeed = 8f, ShotSpeed = 22f, SporeSpeed = 6f;
        public const float PlayerHalf = 0.5f;
        public const float WallY = 2.4f, WallCell = 0.25f;
        public const int WallCols = 8, WallRows = 4, Walls = 4;
        public const int StartLives = 3;

        public readonly Bug[] Bugs = new Bug[Columns * Rows];
        public Vector2 Origin;      // world position of the top-left beetle
        public int Direction = 1;
        public float StepTimer;
        public int Alive { get; private set; }
        public int Wave = 1;

        public float PlayerX;
        public Vector2? Shot;
        public readonly List<Vector2> Spores = new List<Vector2>();
        public readonly bool[,,] WallCells = new bool[Walls, WallCols, WallRows];
        public Vector2? Queen;
        public int QueenDirection = 1;
        public float QueenTimer = 18f;
        public int ShotsFired;

        public int Score, Lives = StartLives;
        public float Respawn;
        public SiegeState State = SiegeState.Playing;
        public float SporeTimer = 1f;
        public int MarchSteps;

        readonly System.Random random;

        public event Action<Vector2, int> BugKilled; // where, points
        public event Action<Vector2> PlayerHit;
        public event Action Marched;

        public SiegeGame(int seed)
        {
            random = new System.Random(seed);
            for (int w = 0; w < Walls; w++)
            for (int x = 0; x < WallCols; x++)
            for (int y = 0; y < WallRows; y++)
                // An arch: the two middle columns of the bottom row are open
                WallCells[w, x, y] = !(y == 0 && x >= 3 && x <= 4) && !(y == WallRows - 1 && (x == 0 || x == WallCols - 1));
            NewWave();
        }

        float Next() => (float)random.NextDouble();

        public void NewWave()
        {
            for (int r = 0; r < Rows; r++)
            for (int c = 0; c < Columns; c++)
                Bugs[r * Columns + c] = new Bug { Row = r, Column = c, Alive = true };
            Alive = Bugs.Length;
            // Each wave starts a row lower, down to four rows lower
            Origin = new Vector2(-(Columns - 1) * CellX / 2f, Top - Mathf.Min(Wave - 1, 4) * DropY);
            Direction = 1;
            StepTimer = StepInterval;
            Shot = null;
            Spores.Clear();
            State = SiegeState.Playing;
        }

        /// <summary> Time between march steps: proportional to the beetles left </summary>
        public float StepInterval => Mathf.Lerp(FastestStep, SlowestStep, (Alive - 1f) / (Bugs.Length - 1f));

        public Vector2 BugPosition(in Bug b) => Origin + new Vector2(b.Column * CellX, -b.Row * CellY);

        public static Vector2 WallCellPosition(int w, int x, int y)
        {
            float centre = -HalfWidth + (w + 0.5f) * 2f * HalfWidth / Walls;
            return new Vector2(centre + (x - (WallCols - 1) / 2f) * WallCell, WallY + y * WallCell);
        }

        /// <summary> The lowest living beetle of a column, or −1 </summary>
        public int LowestIn(int column)
        {
            for (int r = Rows - 1; r >= 0; r--)
                if (Bugs[r * Columns + column].Alive) return r * Columns + column;
            return -1;
        }

        public bool Fire()
        {
            if (Shot.HasValue || Respawn > 0f || State != SiegeState.Playing) return false;
            Shot = new Vector2(PlayerX, PlayerY + 0.4f);
            ShotsFired++;
            return true;
        }

        public void Step(float move, bool fire, float dt)
        {
            if (State != SiegeState.Playing) return;
            if (Respawn > 0f) Respawn -= dt;
            else PlayerX = Mathf.Clamp(PlayerX + Mathf.Clamp(move, -1f, 1f) * PlayerSpeed * dt, -HalfWidth + PlayerHalf, HalfWidth - PlayerHalf);
            if (fire) Fire();

            March(dt);
            MoveShot(dt);
            MoveSpores(dt);
            MoveQueen(dt);

            if (Alive == 0)
            {
                State = SiegeState.WaveCleared;
                Wave++;
            }
        }

        void March(float dt)
        {
            StepTimer -= dt;
            if (StepTimer > 0f) return;
            StepTimer += StepInterval;
            MarchSteps++;
            // Does the next step take the edge of the swarm past a wall?
            float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue;
            foreach (var b in Bugs)
            {
                if (!b.Alive) continue;
                Vector2 p = BugPosition(b);
                minX = Mathf.Min(minX, p.x);
                maxX = Mathf.Max(maxX, p.x);
                minY = Mathf.Min(minY, p.y);
            }
            float nextEdge = Direction > 0 ? maxX + StepX + BugHalf : minX - StepX - BugHalf;
            if (Mathf.Abs(nextEdge) > HalfWidth)
            {
                Origin.y -= DropY;
                Direction = -Direction;
                minY -= DropY;
            }
            else Origin.x += Direction * StepX;
            Marched?.Invoke();

            // Beetles chew through the walls they reach, and win when they reach the ground
            foreach (var b in Bugs)
                if (b.Alive) EatWalls(BugPosition(b));
            if (minY - BugHalf <= PlayerY + 0.3f) State = SiegeState.Lost;
        }

        void EatWalls(Vector2 p)
        {
            if (p.y - BugHalf > WallY + WallRows * WallCell) return;
            for (int w = 0; w < Walls; w++)
            for (int x = 0; x < WallCols; x++)
            for (int y = 0; y < WallRows; y++)
            {
                if (!WallCells[w, x, y]) continue;
                Vector2 c = WallCellPosition(w, x, y);
                if (Mathf.Abs(c.x - p.x) < BugHalf + WallCell / 2f && Mathf.Abs(c.y - p.y) < BugHalf + WallCell / 2f) WallCells[w, x, y] = false;
            }
        }

        /// <summary> The wall cell at a point, if any is left there </summary>
        public bool HitWall(Vector2 p, out (int w, int x, int y) cell)
        {
            cell = default;
            if (p.y < WallY - WallCell / 2f || p.y > WallY + (WallRows - 0.5f) * WallCell) return false;
            for (int w = 0; w < Walls; w++)
            {
                Vector2 origin = WallCellPosition(w, 0, 0);
                int x = Mathf.RoundToInt((p.x - origin.x) / WallCell);
                int y = Mathf.RoundToInt((p.y - origin.y) / WallCell);
                if (x < 0 || x >= WallCols || y < 0 || y >= WallRows || !WallCells[w, x, y]) continue;
                cell = (w, x, y);
                return true;
            }
            return false;
        }

        void MoveShot(float dt)
        {
            if (!Shot.HasValue) return;
            Vector2 s = Shot.Value;
            // Small sub-steps so the fast shot cannot skip a wall cell or a beetle
            int steps = Mathf.CeilToInt(ShotSpeed * dt / (WallCell * 0.5f));
            for (int k = 0; k < steps; k++)
            {
                s.y += ShotSpeed * dt / steps;
                if (HitWall(s, out var cell))
                {
                    WallCells[cell.w, cell.x, cell.y] = false;
                    Shot = null;
                    return;
                }
                for (int i = 0; i < Bugs.Length; i++)
                {
                    if (!Bugs[i].Alive) continue;
                    Vector2 p = BugPosition(Bugs[i]);
                    if (Mathf.Abs(p.x - s.x) > BugHalf || Mathf.Abs(p.y - s.y) > BugHalf * 0.8f) continue;
                    Bugs[i].Alive = false;
                    Alive--;
                    Score += Bugs[i].Points;
                    BugKilled?.Invoke(p, Bugs[i].Points);
                    Shot = null;
                    return;
                }
                if (Queen.HasValue && Mathf.Abs(Queen.Value.x - s.x) < 0.8f && Mathf.Abs(Queen.Value.y - s.y) < 0.4f)
                {
                    // The queen's worth follows the count of shots fired, not chance
                    int points = QueenPoints(ShotsFired);
                    Score += points;
                    BugKilled?.Invoke(Queen.Value, points);
                    Queen = null;
                    Shot = null;
                    return;
                }
                for (int j = Spores.Count - 1; j >= 0; j--)
                {
                    if ((Spores[j] - s).sqrMagnitude > 0.2f * 0.2f) continue;
                    Spores.RemoveAt(j);
                    Shot = null;
                    return;
                }
            }
            Shot = s.y > Top + 1f ? null : s;
        }

        public static int QueenPoints(int shotsFired) => (shotsFired % 15) switch { 0 => 300, 7 => 200, _ => 50 + (shotsFired % 3) * 50 };

        void MoveSpores(float dt)
        {
            SporeTimer -= dt;
            if (SporeTimer <= 0f && Spores.Count < 3 + Wave)
            {
                SporeTimer = Mathf.Lerp(0.4f, 1.4f, Alive / (float)Bugs.Length) * Mathf.Lerp(0.6f, 1.4f, Next());
                // Half the spores come from the column over the player, the rest from any column
                int column = Next() < 0.5f ? Mathf.Clamp(Mathf.RoundToInt((PlayerX - Origin.x) / CellX), 0, Columns - 1) : random.Next(Columns);
                int i = LowestIn(column);
                if (i < 0)
                    for (int c = 0; c < Columns && i < 0; c++) i = LowestIn((column + c) % Columns);
                if (i >= 0) Spores.Add(BugPosition(Bugs[i]) - new Vector2(0f, BugHalf));
            }
            for (int j = Spores.Count - 1; j >= 0; j--)
            {
                Vector2 s = Spores[j] + Vector2.down * SporeSpeed * dt;
                if (HitWall(s, out var cell))
                {
                    WallCells[cell.w, cell.x, cell.y] = false;
                    Spores.RemoveAt(j);
                    continue;
                }
                if (Respawn <= 0f && Mathf.Abs(s.x - PlayerX) < PlayerHalf && s.y < PlayerY + 0.35f && s.y > PlayerY - 0.35f)
                {
                    Spores.RemoveAt(j);
                    HitPlayer();
                    continue;
                }
                if (s.y < -0.5f) Spores.RemoveAt(j);
                else Spores[j] = s;
            }
        }

        void MoveQueen(float dt)
        {
            if (Queen.HasValue)
            {
                Vector2 q = Queen.Value + new Vector2(QueenDirection * 5f * dt, 0f);
                Queen = Mathf.Abs(q.x) > HalfWidth + 1.5f ? null : q;
                return;
            }
            QueenTimer -= dt;
            if (QueenTimer > 0f || Alive < 8) return;
            QueenTimer = 20f + 10f * Next();
            QueenDirection = Next() < 0.5f ? 1 : -1;
            Queen = new Vector2(-QueenDirection * (HalfWidth + 1f), Top + 1f);
        }

        public void HitPlayer()
        {
            Lives--;
            PlayerHit?.Invoke(new Vector2(PlayerX, PlayerY));
            Spores.Clear();
            Respawn = 1.5f;
            if (Lives <= 0) State = SiegeState.Lost;
        }
    }

    /// <summary>
    ///     Keeps out from under falling spores (where each one will be when it reaches the cannon's height), and
    ///     otherwise slides under the column whose lowest beetle is nearest, firing when lined up. It prefers to stand
    ///     where a wall covers it
    /// </summary>
    public static class SiegeBot
    {
        /// <summary> Where a beetle will be when a shot fired now reaches its height, if the swarm keeps marching the same way </summary>
        public static Vector2 Lead(SiegeGame g, Vector2 p)
        {
            float flight = (p.y - SiegeGame.PlayerY) / SiegeGame.ShotSpeed;
            int steps = Mathf.FloorToInt((flight - g.StepTimer) / g.StepInterval) + 1;
            return p + new Vector2(g.Direction * SiegeGame.StepX * Mathf.Max(0, steps), 0f);
        }

        public static (float move, bool fire) Steer(SiegeGame g)
        {
            float best = float.MaxValue, bestX = g.PlayerX;
            for (float x = -SiegeGame.HalfWidth + SiegeGame.PlayerHalf; x <= SiegeGame.HalfWidth - SiegeGame.PlayerHalf; x += 0.25f)
            {
                float travel = Mathf.Abs(x - g.PlayerX) / SiegeGame.PlayerSpeed;
                float danger = 0f;
                foreach (var s in g.Spores)
                {
                    float arrive = (s.y - SiegeGame.PlayerY) / SiegeGame.SporeSpeed;
                    if (arrive < 0f) continue;
                    // Each spore lands at its own x; it matters if it lands near the spot before or soon after the cannon gets there
                    float near = Mathf.Abs(s.x - x) - SiegeGame.PlayerHalf - 0.35f;
                    float passX = Mathf.Abs(s.x - g.PlayerX) < Mathf.Abs(x - g.PlayerX) && Mathf.Sign(s.x - g.PlayerX) == Mathf.Sign(x - g.PlayerX) ? 1f : 0f;
                    if (near < 0f && arrive < travel + 1.2f) danger += 100f;
                    // Crossing under a spore on the way there
                    if (passX > 0f && arrive < travel && arrive > Mathf.Abs(s.x - g.PlayerX) / SiegeGame.PlayerSpeed - 0.2f) danger += 100f;
                }
                float aim = float.MaxValue;
                for (int c = 0; c < SiegeGame.Columns; c++)
                {
                    int i = g.LowestIn(c);
                    if (i < 0) continue;
                    Vector2 p = Lead(g, g.BugPosition(g.Bugs[i]));
                    aim = Mathf.Min(aim, Mathf.Abs(p.x - x) + (p.y - SiegeGame.PlayerY) * 0.05f);
                }
                if (g.Queen.HasValue) aim = Mathf.Min(aim, Mathf.Abs(g.Queen.Value.x + g.QueenDirection * 2f - x));
                float cost = danger + aim + travel * 0.5f;
                if (cost < best)
                {
                    best = cost;
                    bestX = x;
                }
            }
            float dx = bestX - g.PlayerX;
            float move = Mathf.Abs(dx) < 0.05f ? 0f : Mathf.Clamp(dx * 4f, -1f, 1f);
            bool fire = false;
            for (int c = 0; c < SiegeGame.Columns && !fire; c++)
            {
                int i = g.LowestIn(c);
                if (i >= 0 && Mathf.Abs(Lead(g, g.BugPosition(g.Bugs[i])).x - g.PlayerX) < SiegeGame.BugHalf * 0.7f) fire = true;
            }
            if (g.Queen.HasValue && Mathf.Abs(g.Queen.Value.x + g.QueenDirection * 2f - g.PlayerX) < 0.4f) fire = true;
            return (move, fire);
        }
    }
}
