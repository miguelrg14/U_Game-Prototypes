// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Prototypes.FirstGame
{
    public enum GameState { Title, Playing, GameOver }

    public struct Block
    {
        public Vector2 Position; // centre
        public Vector2 Size;
        public float Speed;
        public bool Passed;      // already counted as dodged
    }

    /// <summary> Where the best score lives between runs: player prefs in the game, memory in tests </summary>
    public interface IScoreStore
    {
        int Best { get; set; }
    }

    public sealed class MemoryScoreStore : IScoreStore
    {
        public int Best { get; set; }
    }

    /// <summary>
    ///     Blocks fall, the player slides along the floor to dodge them. Everything that matters for play is here and
    ///     runs on a fixed step from a seed, so a run can be replayed and tested: spawning, the difficulty ramp,
    ///     collisions, scoring and the best score
    /// </summary>
    public sealed class DodgeGame
    {
        // Arena: x in [−HalfWidth, HalfWidth], floor at y = 0, blocks spawn above Top
        public const float HalfWidth = 8f, Top = 10f;
        public const float PlayerWidth = 1f, PlayerHeight = 0.6f;
        public const float PlayerSpeed = 11f, PlayerAcceleration = 90f;

        // Difficulty: how often blocks come and how fast they fall, both easing toward a limit over about a minute
        public const float StartInterval = 0.75f, MinInterval = 0.16f;
        public const float StartFallSpeed = 5f, MaxFallSpeed = 13f;
        public const float RampSeconds = 45f;

        public GameState State { get; private set; } = GameState.Title;
        public float Time { get; private set; }
        public float PlayerX, PlayerVelocity;
        public readonly List<Block> Blocks = new List<Block>();
        public int Dodged { get; private set; }
        public int NearMisses { get; private set; }
        public bool NewBest { get; private set; }
        public event Action<Vector2> Landed;   // a block hit the floor, at this point
        public event Action<Vector2> NearMiss; // a block passed close by

        readonly IScoreStore store;
        System.Random random;
        float untilSpawn;
        int seed;

        public DodgeGame(IScoreStore store, int seed = 1)
        {
            this.store = store;
            this.seed = seed;
        }

        public int Best => store.Best;

        /// <summary> Score: tenths of a second survived, plus 5 per block dodged and 15 per near miss </summary>
        public int Score => Mathf.FloorToInt(Time * 10f) + Dodged * 5 + NearMisses * 15;

        /// <summary> 0 at the start, 1 at full difficulty, easing in </summary>
        public float Difficulty => 1f - Mathf.Exp(-Time / (RampSeconds / 3f));

        public float SpawnInterval => Mathf.Lerp(StartInterval, MinInterval, Difficulty);
        public float FallSpeed => Mathf.Lerp(StartFallSpeed, MaxFallSpeed, Difficulty);

        public void Start(int? newSeed = null)
        {
            if (newSeed.HasValue) seed = newSeed.Value;
            random = new System.Random(seed);
            State = GameState.Playing;
            Time = 0f;
            PlayerX = 0f;
            PlayerVelocity = 0f;
            Blocks.Clear();
            Dodged = NearMisses = 0;
            NewBest = false;
            untilSpawn = 0.5f;
        }

        float Range(float a, float b) => a + (float)random.NextDouble() * (b - a);

        /// <param name="steer"> −1 … 1 </param>
        public void Step(float steer, float dt)
        {
            if (State != GameState.Playing) return;
            Time += dt;

            // Player: accelerate toward the wanted speed, stop at the walls
            float wanted = Mathf.Clamp(steer, -1f, 1f) * PlayerSpeed;
            PlayerVelocity = Mathf.MoveTowards(PlayerVelocity, wanted, PlayerAcceleration * dt);
            PlayerX += PlayerVelocity * dt;
            float limit = HalfWidth - PlayerWidth / 2f;
            if (Mathf.Abs(PlayerX) > limit)
            {
                PlayerX = Mathf.Sign(PlayerX) * limit;
                PlayerVelocity = 0f;
            }

            // Spawning
            untilSpawn -= dt;
            while (untilSpawn <= 0f)
            {
                untilSpawn += SpawnInterval * Range(0.7f, 1.3f);
                float w = Range(0.6f, 2.2f), h = Range(0.6f, 1.4f);
                Blocks.Add(new Block
                {
                    Position = new Vector2(Range(-HalfWidth + w / 2f, HalfWidth - w / 2f), Top + h),
                    Size = new Vector2(w, h),
                    Speed = FallSpeed * Range(0.85f, 1.15f),
                });
            }

            // Falling, landing, scoring
            var player = PlayerRect;
            for (int i = Blocks.Count - 1; i >= 0; i--)
            {
                var b = Blocks[i];
                b.Position.y -= b.Speed * dt;
                var rect = new Rect(b.Position - b.Size / 2f, b.Size);
                if (rect.Overlaps(player))
                {
                    Blocks[i] = b;
                    End();
                    return;
                }
                if (!b.Passed && rect.yMax < player.yMin)
                {
                    b.Passed = true;
                    Dodged++;
                    // Near miss: passed within a quarter of a metre of the player's side
                    float gap = Mathf.Max(rect.xMin - player.xMax, player.xMin - rect.xMax);
                    if (gap < 0.25f)
                    {
                        NearMisses++;
                        NearMiss?.Invoke(new Vector2(PlayerX, PlayerHeight));
                    }
                }
                if (rect.yMax < 0f)
                {
                    Landed?.Invoke(new Vector2(b.Position.x, 0f));
                    Blocks.RemoveAt(i);
                    continue;
                }
                Blocks[i] = b;
            }
        }

        public Rect PlayerRect => new Rect(PlayerX - PlayerWidth / 2f, 0f, PlayerWidth, PlayerHeight);

        void End()
        {
            State = GameState.GameOver;
            if (Score > store.Best)
            {
                store.Best = Score;
                NewBest = true;
            }
        }

        public void ToTitle() => State = GameState.Title;
    }

    /// <summary>
    ///     A simple dodging bot: looks at the blocks that will reach the player's height soonest and moves to the
    ///     free spot nearest to it. Used for the attract mode and to measure how hard the difficulty ramp is
    /// </summary>
    public static class DodgeBot
    {
        public static float Steer(DodgeGame game, float lookAhead = 1.1f)
        {
            // Sample candidate positions across the arena and score each by the danger over the next lookAhead seconds
            float best = game.PlayerX, bestCost = float.MaxValue;
            float limit = DodgeGame.HalfWidth - DodgeGame.PlayerWidth / 2f;
            for (int c = 0; c <= 64; c++)
            {
                float x = Mathf.Lerp(-limit, limit, c / 64f);
                float travel = Mathf.Abs(x - game.PlayerX);
                float arrival = travel / DodgeGame.PlayerSpeed + 0.05f;
                float cost = travel * 0.05f;
                foreach (var b in game.Blocks)
                {
                    // When does this block cross the player's band, and does it overlap x then?
                    float bottom = b.Position.y - b.Size.y / 2f;
                    float reach = (bottom - DodgeGame.PlayerHeight) / b.Speed;
                    if (reach > lookAhead || b.Position.y + b.Size.y / 2f < 0f) continue;
                    float halfGap = (b.Size.x + DodgeGame.PlayerWidth) / 2f + 0.15f;
                    // Danger to the spot itself, and to the path from here to it if the block arrives first
                    if (Mathf.Abs(b.Position.x - x) < halfGap) cost += 100f / (0.2f + Mathf.Max(0f, reach));
                    float lo = Mathf.Min(x, game.PlayerX), hi = Mathf.Max(x, game.PlayerX);
                    if (reach < arrival && b.Position.x + halfGap > lo && b.Position.x - halfGap < hi) cost += 60f;
                }
                if (cost < bestCost)
                {
                    bestCost = cost;
                    best = x;
                }
            }
            float delta = best - game.PlayerX;
            return Mathf.Abs(delta) < 0.05f ? 0f : Mathf.Clamp(delta * 3f, -1f, 1f);
        }
    }
}
