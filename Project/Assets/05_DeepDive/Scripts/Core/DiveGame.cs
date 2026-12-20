// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Prototypes.DeepDive
{
    /// <summary>
    ///     A diver in a 2D sea: the surface is y = 0, depth is −y. Thrust pushes, water drags (k·v + c·|v|·v, measured
    ///     against the water, which may be flowing), and the ballast makes the diver rise or sink. Out of the water
    ///     it is gravity and nothing else
    /// </summary>
    public sealed class Diver
    {
        public const float Thrust = 14f;          // m/s² at full input
        public const float LinearDrag = 0.4f;     // 1/s
        public const float QuadraticDrag = 0.9f;  // 1/m
        public const float BallastAcceleration = 3f; // m/s² at full ballast
        public const float Gravity = 9.8f;
        public const float OxygenSeconds = 40f, RefillSeconds = 3f;

        public Vector2 Position, Velocity;
        public float Ballast;   // −1 (sink) … 1 (float)
        public float Oxygen = 1f;
        public bool InWater => Position.y < 0f;

        /// <summary> Speed where thrust and drag balance: T = k v + c v² </summary>
        public static float TerminalSpeed(float thrust) =>
            (-LinearDrag + Mathf.Sqrt(LinearDrag * LinearDrag + 4f * QuadraticDrag * thrust)) / (2f * QuadraticDrag);

        public void Step(Vector2 input, Vector2 current, float dt)
        {
            if (input.sqrMagnitude > 1f) input.Normalize();
            if (InWater)
            {
                Vector2 relative = Velocity - current;
                // Drag is stiff at speed: integrate it implicitly along the relative velocity so big steps stay stable
                float k = LinearDrag + QuadraticDrag * relative.magnitude;
                Velocity = current + (relative + (input * Thrust + Vector2.up * (Ballast * BallastAcceleration)) * dt) / (1f + k * dt);
                Oxygen = Mathf.Max(0f, Oxygen - dt / OxygenSeconds);
            }
            else
            {
                Velocity += Vector2.down * Gravity * dt;
                Oxygen = Mathf.Min(1f, Oxygen + dt / RefillSeconds);
            }
            Position += Velocity * dt;
        }
    }

    public sealed class Jelly
    {
        public Vector2 Home, Position;
        public float Phase, Radius = 0.6f;
    }

    public enum DiveState { Playing, Over }

    /// <summary>
    ///     Pearls lie on a rolling seabed, deeper ones worth more; jellyfish drift in the middle water; a current runs
    ///     along one band of depth. Stay down too long and the air runs out
    /// </summary>
    public sealed class DiveGame
    {
        public const float Width = 80f;
        public readonly Diver Diver = new Diver { Position = new Vector2(0f, -0.5f) };
        public readonly List<Vector2> Pearls = new List<Vector2>();
        public readonly List<Jelly> Jellies = new List<Jelly>();
        public DiveState State { get; private set; } = DiveState.Playing;
        public int Score { get; private set; }
        public float Time { get; private set; }
        public float Stung { get; private set; }
        public float DeepestDive { get; private set; }
        public event Action<Vector2, int> Collected;
        public event Action<Vector2> Sting;

        readonly System.Random random;

        public DiveGame(int seed)
        {
            random = new System.Random(seed);
            for (int i = 0; i < 8; i++) Pearls.Add(NewPearl());
            for (int i = 0; i < 10; i++)
            {
                var home = new Vector2(Range(-Width / 2f, Width / 2f), Range(-14f, -5f));
                Jellies.Add(new Jelly { Home = home, Position = home, Phase = Range(0f, 6.28f) });
            }
        }

        float Range(float a, float b) => a + (float)random.NextDouble() * (b - a);

        public static float Seabed(float x) => -18f - 6f * Mathf.Sin(x * 0.11f) - 3f * Mathf.Sin(x * 0.37f + 1f);

        /// <summary> A band of current between 7 and 11 m deep, flowing right, strongest in the middle </summary>
        public static Vector2 Current(Vector2 at)
        {
            float depth = -at.y;
            float strength = Mathf.Clamp01(1f - Mathf.Abs(depth - 9f) / 2f);
            return new Vector2(2.5f * strength, 0f);
        }

        Vector2 NewPearl()
        {
            float x = Range(-Width / 2f + 2f, Width / 2f - 2f);
            return new Vector2(x, Seabed(x) + 0.4f);
        }

        public static int Value(Vector2 pearl) => 1 + Mathf.FloorToInt(-pearl.y / 8f);

        public void Step(Vector2 input, float ballast, float dt)
        {
            if (State != DiveState.Playing) return;
            Time += dt;
            Stung = Mathf.Max(0f, Stung - dt);
            var d = Diver;
            d.Ballast = Mathf.Clamp(ballast, -1f, 1f);
            d.Step(Stung > 0f ? Vector2.zero : input, Current(d.Position), dt);

            // Walls: the seabed and the sides
            float floor = Seabed(d.Position.x) + 0.3f;
            if (d.Position.y < floor)
            {
                d.Position.y = floor;
                if (d.Velocity.y < 0f) d.Velocity.y = 0f;
            }
            if (Mathf.Abs(d.Position.x) > Width / 2f)
            {
                d.Position.x = Mathf.Sign(d.Position.x) * Width / 2f;
                d.Velocity.x = 0f;
            }
            DeepestDive = Mathf.Max(DeepestDive, -d.Position.y);

            foreach (var j in Jellies)
            {
                j.Position = j.Home + new Vector2(Mathf.Sin(Time * 0.3f + j.Phase) * 3f, Mathf.Sin(Time * 0.8f + j.Phase * 2f) * 1.2f);
                if (Stung <= 0f && Vector2.Distance(j.Position, d.Position) < j.Radius + 0.35f)
                {
                    Stung = 1.2f;
                    d.Oxygen = Mathf.Max(0f, d.Oxygen - 0.15f);
                    d.Velocity = (d.Position - j.Position).normalized * 6f;
                    Sting?.Invoke(d.Position);
                }
            }

            for (int i = 0; i < Pearls.Count; i++)
            {
                if (Vector2.Distance(Pearls[i], d.Position) > 0.8f) continue;
                int value = Value(Pearls[i]);
                Score += value;
                Collected?.Invoke(Pearls[i], value);
                Pearls[i] = NewPearl();
            }
            if (d.Oxygen <= 0f) State = DiveState.Over;
        }
    }

    /// <summary>
    ///     Goes for the best pearl by value over distance, keeps enough air to swim back up with a margin, and steers
    ///     round jellyfish
    /// </summary>
    public static class DiveBot
    {
        public static (Vector2 input, float ballast) Steer(DiveGame game)
        {
            var d = game.Diver;
            float upSpeed = Diver.TerminalSpeed(Diver.Thrust + Diver.BallastAcceleration);
            float secondsToSurface = -d.Position.y / upSpeed + 2f;
            bool needAir = d.Oxygen * Diver.OxygenSeconds < secondsToSurface * 1.5f || d.Oxygen < 0.98f && d.Position.y > -1.5f;
            Vector2 goal;
            if (needAir) goal = new Vector2(d.Position.x, 1f);
            else
            {
                goal = d.Position;
                float best = float.MinValue;
                foreach (var p in game.Pearls)
                {
                    float score = DiveGame.Value(p) / (2f + Vector2.Distance(p, d.Position));
                    // Only if there is air to get there and back
                    float trip = Vector2.Distance(p, d.Position) / upSpeed + -p.y / upSpeed + 3f;
                    if (trip * 1.4f > d.Oxygen * Diver.OxygenSeconds) continue;
                    if (score > best)
                    {
                        best = score;
                        goal = p;
                    }
                }
            }
            Vector2 desired = (goal - d.Position).normalized;
            foreach (var j in game.Jellies)
            {
                Vector2 away = d.Position - j.Position;
                float dist = away.magnitude;
                if (dist < 2.5f) desired += away / (dist * dist) * 1.5f;
            }
            return (desired.normalized, needAir ? 1f : 0f);
        }
    }
}
