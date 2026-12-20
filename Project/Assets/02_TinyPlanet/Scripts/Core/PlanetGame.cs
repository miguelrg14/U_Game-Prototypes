// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Prototypes.TinyPlanet
{
    /// <summary>
    ///     Something that walks and jumps on a sphere centred on the origin. "Up" is always away from the centre.
    ///     The heading is a tangent vector carried along with each step (parallel transport), so walking straight
    ///     ahead follows a great circle and comes back to where it started
    /// </summary>
    public sealed class SphereWalker
    {
        public readonly float PlanetRadius;
        public Vector3 Position;
        public Vector3 Velocity;      // used while airborne
        public Vector3 Heading;       // unit, tangent to the sphere
        public bool Grounded = true;
        public float Gravity = 20f;   // at the surface; falls off as 1 / r²
        public float WalkSpeed = 5f;
        public float TurnSpeed = 180f; // degrees per second
        public float JumpSpeed = 8f;

        public SphereWalker(float planetRadius, Vector3 direction, Vector3 heading)
        {
            PlanetRadius = planetRadius;
            Position = direction.normalized * planetRadius;
            Heading = Vector3.ProjectOnPlane(heading, Position).normalized;
        }

        public Vector3 Up => Position.normalized;
        public Vector3 Right => Vector3.Cross(Up, Heading);
        public float Altitude => Position.magnitude - PlanetRadius;

        public float GravityAt(float radius) => Gravity * (PlanetRadius / radius) * (PlanetRadius / radius);

        Vector3 GravityVector(Vector3 at) => -at.normalized * GravityAt(at.magnitude);

        /// <summary> Turn the heading about the local up </summary>
        public void Turn(float degrees) => Heading = Quaternion.AngleAxis(degrees, Up) * Heading;

        /// <summary>
        ///     <paramref name="forward"/> and <paramref name="strafe"/> in −1…1 along the heading and its right.
        ///     On the ground the walker moves along the surface by rotating about the centre; in the air it keeps its
        ///     velocity under gravity, with a little steering
        /// </summary>
        public void Step(float forward, float strafe, bool jump, float dt)
        {
            Vector3 up = Up;
            Vector3 wish = Heading * forward + Right * strafe;
            if (wish.sqrMagnitude > 1f) wish.Normalize();

            if (Grounded)
            {
                if (jump)
                {
                    Grounded = false;
                    Velocity = up * JumpSpeed + wish * WalkSpeed;
                }
                else
                {
                    float distance = wish.magnitude * WalkSpeed * dt;
                    if (distance > 0f)
                    {
                        // Rotate about the axis perpendicular to up and the wish direction: an arc of the great circle
                        Vector3 axis = Vector3.Cross(up, wish).normalized;
                        var rotation = Quaternion.AngleAxis(distance / PlanetRadius * Mathf.Rad2Deg, axis);
                        Position = rotation * Position;
                        Heading = rotation * Heading;
                    }
                    Position = Position.normalized * PlanetRadius;
                    Velocity = Vector3.zero;
                    return;
                }
            }

            // Airborne: gravity toward the centre with velocity Verlet (keeps the energy, so jump heights are right),
            // and a little air control
            Vector3 before = Position;
            Vector3 accelerationBefore = GravityVector(Position) + wish * (WalkSpeed * 2f);
            Position += Velocity * dt + accelerationBefore * (0.5f * dt * dt);
            Velocity += (accelerationBefore + GravityVector(Position) + wish * (WalkSpeed * 2f)) * (0.5f * dt);
            // Carry the heading with the change of up, so it stays tangent
            Heading = Vector3.ProjectOnPlane(Quaternion.FromToRotation(before.normalized, Position.normalized) * Heading, Position).normalized;
            if (Position.magnitude <= PlanetRadius && Vector3.Dot(Velocity, Position) < 0f)
            {
                Position = Position.normalized * PlanetRadius;
                Velocity = Vector3.zero;
                Grounded = true;
            }
        }
    }

    public sealed class Comet
    {
        public Vector3 Position, Velocity;
        public Vector3 Target;     // impact point on the surface
        public float WarningTime;  // seconds left until impact, as predicted at launch
    }

    public enum PlanetState { Playing, Over }

    /// <summary>
    ///     The game: crystals appear on the surface, comets fall toward marked spots, the player collects crystals
    ///     and keeps out of the blasts. Three lives; comets come more often as time goes on
    /// </summary>
    public sealed class PlanetGame
    {
        public const float Radius = 6f;
        public const float CometStart = 26f, CometSpeed = 9f;
        public const float BlastRadius = 1.6f, PickupRadius = 0.9f;
        public const int CrystalsOnPlanet = 5, StartLives = 3;

        public readonly SphereWalker Player;
        public readonly List<Comet> Comets = new List<Comet>();
        public readonly List<Vector3> Crystals = new List<Vector3>();
        public PlanetState State { get; private set; } = PlanetState.Playing;
        public int Score { get; private set; }
        public int Lives { get; private set; } = StartLives;
        public float Time { get; private set; }
        public float Invulnerable { get; private set; }
        public event Action<Vector3, bool> Impact; // where, and whether it hit the player
        public event Action<Vector3> Collected;
        /// <summary> Off in tests that drop their own comets </summary>
        public bool AutoComets = true;

        readonly System.Random random;
        float untilComet = 2f;

        public PlanetGame(int seed)
        {
            random = new System.Random(seed);
            Player = new SphereWalker(Radius, Vector3.up, Vector3.forward);
            for (int i = 0; i < CrystalsOnPlanet; i++) Crystals.Add(RandomSurfacePoint(minDistanceFromPlayer: 2f));
        }

        public static float ArcDistance(Vector3 a, Vector3 b) => Vector3.Angle(a, b) * Mathf.Deg2Rad * Radius;

        /// <summary> Uniform on the sphere: a normalised Gaussian vector </summary>
        public Vector3 RandomDirection()
        {
            Vector3 v;
            do
            {
                v = new Vector3(Gaussian(), Gaussian(), Gaussian());
            } while (v.sqrMagnitude < 1e-6f);
            return v.normalized;
        }

        float Gaussian()
        {
            double u = 1.0 - random.NextDouble(), w = random.NextDouble();
            return (float)(Math.Sqrt(-2.0 * Math.Log(u)) * Math.Cos(2.0 * Math.PI * w));
        }

        Vector3 RandomSurfacePoint(float minDistanceFromPlayer)
        {
            for (int tries = 0; tries < 50; tries++)
            {
                var p = RandomDirection() * Radius;
                if (ArcDistance(p, Player.Position) >= minDistanceFromPlayer) return p;
            }
            return -Player.Position;
        }

        public float CometInterval => Mathf.Lerp(2.2f, 0.6f, 1f - Mathf.Exp(-Time / 40f));

        public void LaunchComet(Vector3 target)
        {
            target = target.normalized * Radius;
            // Comes in from above the target, a little slanted
            Vector3 tangent = Vector3.ProjectOnPlane(RandomDirection(), target).normalized;
            Vector3 start = target.normalized * CometStart + tangent * 6f;
            Vector3 velocity = (target - start).normalized * CometSpeed;
            Comets.Add(new Comet { Position = start, Velocity = velocity, Target = target, WarningTime = (target - start).magnitude / CometSpeed });
        }

        public void Step(float forward, float strafe, float turn, bool jump, float dt)
        {
            if (State != PlanetState.Playing) return;
            Time += dt;
            Invulnerable = Mathf.Max(0f, Invulnerable - dt);
            Player.Turn(turn * Player.TurnSpeed * dt);
            Player.Step(forward, strafe, jump, dt);

            // Half the comets aim near the player, the rest anywhere
            untilComet -= dt;
            if (AutoComets && untilComet <= 0f)
            {
                untilComet = CometInterval;
                bool aimed = random.NextDouble() < 0.5;
                Vector3 target = aimed
                    ? Quaternion.AngleAxis((float)random.NextDouble() * 360f, Player.Up) * Player.Heading * ((float)random.NextDouble() * 2.5f) + Player.Position
                    : RandomDirection() * Radius;
                LaunchComet(target);
            }

            for (int i = Comets.Count - 1; i >= 0; i--)
            {
                var c = Comets[i];
                c.Position += c.Velocity * dt;
                c.WarningTime -= dt;
                if (c.Position.magnitude > Radius) continue;
                Comets.RemoveAt(i);
                // Only a player on the ground near the spot is hit: a jump at the right time saves you
                bool hit = Invulnerable <= 0f && Vector3.Distance(Player.Position, c.Target) < BlastRadius && Player.Altitude < 0.6f;
                Impact?.Invoke(c.Target, hit);
                if (!hit) continue;
                Lives--;
                Invulnerable = 1.5f;
                if (Lives <= 0) State = PlanetState.Over;
            }

            for (int i = 0; i < Crystals.Count; i++)
            {
                if (Vector3.Distance(Player.Position, Crystals[i]) > PickupRadius) continue;
                Score++;
                Collected?.Invoke(Crystals[i]);
                Crystals[i] = RandomSurfacePoint(minDistanceFromPlayer: 3f);
            }
        }
    }

    /// <summary>
    ///     Walks to the nearest crystal that is not under a falling comet, and steps away from any spot about to be
    ///     hit. Drives the attract mode and checks that the game can be played
    /// </summary>
    public static class PlanetBot
    {
        public static (float forward, float turn, bool jump) Steer(PlanetGame game)
        {
            var player = game.Player;
            Vector3 goal = Vector3.zero;
            float best = float.MaxValue;
            foreach (var crystal in game.Crystals)
            {
                float danger = 0f;
                foreach (var c in game.Comets)
                    if (Vector3.Distance(c.Target, crystal) < PlanetGame.BlastRadius + 0.5f && c.WarningTime < 3f) danger += 100f;
                float cost = PlanetGame.ArcDistance(player.Position, crystal) + danger;
                if (cost < best)
                {
                    best = cost;
                    goal = crystal;
                }
            }
            Vector3 desired = Vector3.ProjectOnPlane(goal - player.Position, player.Up);

            // Flee: push away from close, imminent impacts
            Vector3 flee = Vector3.zero;
            bool jump = false;
            foreach (var c in game.Comets)
            {
                float d = Vector3.Distance(c.Target, player.Position);
                if (d > PlanetGame.BlastRadius + 1f || c.WarningTime > 1.6f) continue;
                Vector3 away = Vector3.ProjectOnPlane(player.Position - c.Target, player.Up);
                flee += (away.sqrMagnitude > 1e-4f ? away.normalized : player.Right) * 4f;
                // Too late to run: jump just before it lands
                if (c.WarningTime < 0.25f && d < PlanetGame.BlastRadius) jump = true;
            }
            if (flee != Vector3.zero) desired = flee;

            if (desired.sqrMagnitude < 1e-6f) return (0f, 0f, jump);
            float angle = Vector3.SignedAngle(player.Heading, desired, player.Up);
            float turn = Mathf.Clamp(angle / 30f, -1f, 1f);
            float forward = Mathf.Abs(angle) < 70f ? 1f : 0.2f;
            return (forward, turn, jump);
        }
    }
}
