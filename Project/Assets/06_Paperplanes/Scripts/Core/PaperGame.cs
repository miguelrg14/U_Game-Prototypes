// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Prototypes.Paperplanes
{
    public enum EnemyKind { Glider, Weaver, Bomber }

    public sealed class Enemy
    {
        public EnemyKind Kind;
        public Vector2 Position;
        public float SpawnX, Age, NextShot;
        public int Health;
        public bool Dead;

        public float Radius => Kind == EnemyKind.Bomber ? 0.8f : 0.55f;
        public int Points => Kind switch { EnemyKind.Glider => 100, EnemyKind.Weaver => 150, _ => 400 };
    }

    public sealed class Shot
    {
        public Vector2 Position, Velocity;
        public bool FromPlayer, Dead;
    }

    /// <summary> One wave of the spawner: how many planes of which kind, one every <see cref="Interval"/> seconds </summary>
    public readonly struct Wave
    {
        public readonly EnemyKind Kind;
        public readonly int Count;
        public readonly float Interval;

        public Wave(EnemyKind kind, int count, float interval)
        {
            Kind = kind;
            Count = count;
            Interval = interval;
        }
    }

    public enum SpawnerState { Counting, Spawning, Waiting }
    public enum SkyState { Playing, Won, Lost }

    /// <summary>
    ///     A paper plane over a desk, against waves of enemy planes that fire back. The spawner counts down, spawns a wave
    ///     one plane at a time, then waits until every plane of it is shot down or has flown off the bottom before the
    ///     next. Three lives; a hit gives a moment of invulnerability. Everything runs on fixed steps with its own random
    ///     generator, so a seed always plays the same game
    /// </summary>
    public sealed class PaperGame
    {
        public const float HalfWidth = 8f, HalfHeight = 10f;
        public const float PlayerSpeed = 9f, PlayerRadius = 0.4f;
        public const float FireInterval = 0.16f, ShotSpeed = 20f, EnemyShotSpeed = 7f;
        public const float InvulnerableSeconds = 1.6f, BetweenWaves = 2f;
        public const float MinShotWait = 1.2f, MaxShotWait = 3f;
        public const int StartLives = 3;

        public static readonly Wave[] Waves =
        {
            new Wave(EnemyKind.Glider, 6, 0.6f),
            new Wave(EnemyKind.Weaver, 8, 0.5f),
            new Wave(EnemyKind.Glider, 12, 0.35f),
            new Wave(EnemyKind.Bomber, 3, 1.5f),
            new Wave(EnemyKind.Weaver, 14, 0.3f),
            new Wave(EnemyKind.Bomber, 5, 1.1f),
        };

        public Vector2 Player = new Vector2(0f, -HalfHeight + 2f);
        public int Lives = StartLives, Score, Kills, Escaped;
        public int WaveIndex;
        public float Invulnerability, Time;
        public SkyState State = SkyState.Playing;
        public SpawnerState Spawner = SpawnerState.Counting;
        public float SpawnerTimer = BetweenWaves;
        public int LeftToSpawn;

        public readonly List<Enemy> Enemies = new List<Enemy>();
        public readonly List<Shot> Shots = new List<Shot>();

        /// <summary> Where a plane went down, and whether it was the player's </summary>
        public event Action<Vector2, bool> Exploded;

        readonly System.Random random;
        float cooldown;

        public PaperGame(int seed) => random = new System.Random(seed);

        public Wave CurrentWave => Waves[Mathf.Min(WaveIndex, Waves.Length - 1)];

        float Range(float min, float max) => min + (float)random.NextDouble() * (max - min);

        public void Step(Vector2 move, bool fire, float dt)
        {
            if (State != SkyState.Playing) return;
            Time += dt;
            Invulnerability = Mathf.Max(0f, Invulnerability - dt);

            if (move.sqrMagnitude > 1f) move.Normalize();
            Player += move * PlayerSpeed * dt;
            Player.x = Mathf.Clamp(Player.x, -HalfWidth + 0.6f, HalfWidth - 0.6f);
            Player.y = Mathf.Clamp(Player.y, -HalfHeight + 0.8f, 0f);

            cooldown -= dt;
            if (fire && cooldown <= 0f)
            {
                cooldown = FireInterval;
                Shots.Add(new Shot { Position = Player + new Vector2(0f, 0.6f), Velocity = new Vector2(0f, ShotSpeed), FromPlayer = true });
            }

            StepSpawner(dt);
            StepEnemies(dt);
            foreach (var s in Shots)
            {
                s.Position += s.Velocity * dt;
                if (Mathf.Abs(s.Position.x) > HalfWidth + 1f || Mathf.Abs(s.Position.y) > HalfHeight + 1f) s.Dead = true;
            }
            Collide();
            Enemies.RemoveAll(e => e.Dead);
            Shots.RemoveAll(s => s.Dead);
        }

        void StepSpawner(float dt)
        {
            switch (Spawner)
            {
                case SpawnerState.Counting:
                    SpawnerTimer -= dt;
                    if (SpawnerTimer <= 0f)
                    {
                        Spawner = SpawnerState.Spawning;
                        LeftToSpawn = CurrentWave.Count;
                        SpawnerTimer = 0f;
                    }
                    break;
                case SpawnerState.Spawning:
                    SpawnerTimer -= dt;
                    if (SpawnerTimer <= 0f)
                    {
                        Spawn(CurrentWave.Kind);
                        SpawnerTimer = CurrentWave.Interval;
                        if (--LeftToSpawn == 0) Spawner = SpawnerState.Waiting;
                    }
                    break;
                case SpawnerState.Waiting:
                    if (Enemies.Count > 0) break;
                    if (++WaveIndex >= Waves.Length)
                    {
                        State = SkyState.Won;
                        return;
                    }
                    Spawner = SpawnerState.Counting;
                    SpawnerTimer = BetweenWaves;
                    break;
            }
        }

        void Spawn(EnemyKind kind)
        {
            float x = Range(-HalfWidth + 1.5f, HalfWidth - 1.5f);
            Enemies.Add(new Enemy
            {
                Kind = kind,
                Position = new Vector2(x, HalfHeight + 1f),
                SpawnX = x,
                Health = kind == EnemyKind.Bomber ? 6 : 1,
                NextShot = Range(MinShotWait, MaxShotWait),
            });
        }

        /// <summary> Where an enemy is <paramref name="age"/> seconds after it spawned: the flight paths are closed-form </summary>
        public static Vector2 Path(EnemyKind kind, float spawnX, float age)
        {
            float top = HalfHeight + 1f;
            switch (kind)
            {
                case EnemyKind.Glider:
                    return new Vector2(spawnX, top - 4f * age);
                case EnemyKind.Weaver:
                    float x = spawnX + 3f * Mathf.Sin(age * 2.2f);
                    return new Vector2(Mathf.Clamp(x, -HalfWidth + 0.8f, HalfWidth - 0.8f), top - 3f * age);
                default:
                    // Bombers come down to a third of the way and patrol side to side there
                    float y = Mathf.Max(top - 2.5f * age, HalfHeight * 0.45f);
                    return new Vector2(spawnX * Mathf.Cos(age * 0.6f), y);
            }
        }

        void StepEnemies(float dt)
        {
            foreach (var e in Enemies)
            {
                e.Age += dt;
                e.Position = Path(e.Kind, e.SpawnX, e.Age);
                if (e.Position.y < -HalfHeight - 1f)
                {
                    e.Dead = true;
                    Escaped++;
                    continue;
                }
                e.NextShot -= dt;
                if (e.NextShot <= 0f && e.Position.y < HalfHeight)
                {
                    e.NextShot = Range(MinShotWait, MaxShotWait) * (e.Kind == EnemyKind.Bomber ? 0.5f : 1f);
                    // Gliders and weavers fire straight down; bombers aim at the player
                    Vector2 direction = e.Kind == EnemyKind.Bomber ? (Player - e.Position).normalized : Vector2.down;
                    Shots.Add(new Shot { Position = e.Position + direction * e.Radius, Velocity = direction * EnemyShotSpeed });
                }
            }
        }

        void Collide()
        {
            foreach (var s in Shots)
            {
                if (s.Dead) continue;
                if (s.FromPlayer)
                {
                    foreach (var e in Enemies)
                    {
                        if (e.Dead || (s.Position - e.Position).sqrMagnitude > e.Radius * e.Radius) continue;
                        s.Dead = true;
                        if (--e.Health <= 0) Destroy(e);
                        break;
                    }
                }
                else if ((s.Position - Player).sqrMagnitude < PlayerRadius * PlayerRadius)
                {
                    s.Dead = true;
                    HitPlayer();
                }
            }
            foreach (var e in Enemies)
            {
                if (e.Dead) continue;
                float reach = e.Radius + PlayerRadius;
                if ((e.Position - Player).sqrMagnitude < reach * reach)
                {
                    if (e.Kind != EnemyKind.Bomber) Destroy(e);
                    HitPlayer();
                }
            }
        }

        void Destroy(Enemy e)
        {
            e.Dead = true;
            Kills++;
            Score += e.Points * (1 + WaveIndex / 2);
            Exploded?.Invoke(e.Position, false);
        }

        public void HitPlayer()
        {
            if (Invulnerability > 0f || State != SkyState.Playing) return;
            Lives--;
            Invulnerability = InvulnerableSeconds;
            Exploded?.Invoke(Player, true);
            if (Lives <= 0) State = SkyState.Lost;
        }
    }

    /// <summary>
    ///     Plays by scoring a handful of moves: each one is followed for half a second against where every shot and plane
    ///     will be, and the safest one that also lines up under a target wins
    /// </summary>
    public static class PaperBot
    {
        static readonly Vector2[] Moves =
        {
            Vector2.zero, Vector2.left, Vector2.right, Vector2.up, Vector2.down,
            new Vector2(-0.7f, 0.7f), new Vector2(0.7f, 0.7f), new Vector2(-0.7f, -0.7f), new Vector2(0.7f, -0.7f),
            new Vector2(-0.4f, 0f), new Vector2(0.4f, 0f),
        };

        public static Vector2 Steer(PaperGame game)
        {
            // Aim under the lowest enemy that is still on screen
            Enemy target = null;
            foreach (var e in game.Enemies)
                if (e.Position.y < PaperGame.HalfHeight && (target == null || e.Position.y < target.Position.y)) target = e;

            Vector2 best = Vector2.zero;
            float bestScore = float.MaxValue;
            foreach (var move in Moves)
            {
                float danger = 0f;
                for (int k = 1; k <= 6; k++)
                {
                    float t = k * 0.09f;
                    Vector2 p = game.Player + move * PaperGame.PlayerSpeed * t;
                    p.x = Mathf.Clamp(p.x, -PaperGame.HalfWidth + 0.6f, PaperGame.HalfWidth - 0.6f);
                    p.y = Mathf.Clamp(p.y, -PaperGame.HalfHeight + 0.8f, 0f);
                    foreach (var s in game.Shots)
                    {
                        if (s.FromPlayer) continue;
                        float d = (s.Position + s.Velocity * t - p).sqrMagnitude;
                        danger += Mathf.Exp(-d / 0.6f) * 10f;
                    }
                    foreach (var e in game.Enemies)
                    {
                        float d = (PaperGame.Path(e.Kind, e.SpawnX, e.Age + t) - p).sqrMagnitude;
                        float r = e.Radius + PaperGame.PlayerRadius + 0.3f;
                        danger += Mathf.Exp(-d / (r * r)) * 10f;
                    }
                }
                Vector2 end = game.Player + move * PaperGame.PlayerSpeed * 0.3f;
                float aim = target != null ? Mathf.Abs(end.x - target.Position.x) * 0.15f : 0f;
                // Stay low, where there is time to react
                float height = Mathf.Abs(end.y - (-PaperGame.HalfHeight + 3f)) * 0.05f;
                float score = danger + aim + height;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = move;
                }
            }
            return best;
        }
    }
}
