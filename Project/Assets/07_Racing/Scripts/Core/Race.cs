// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Prototypes.Racing
{
    /// <summary>
    ///     A top-down car: engine, brakes and drag along its heading, and a steering wheel that turns it like a bicycle
    ///     (yaw rate v · tan δ / wheelbase). The tyres can only give so much sideways grip: when v · yaw rate would ask
    ///     for more, the car runs wide (understeer) instead of turning tighter. Off the tarmac the grip and the speed drop
    /// </summary>
    public sealed class Car
    {
        public const float Engine = 9f;           // m/s² at full throttle
        public const float Brakes = 16f;          // m/s²
        public const float Drag = 0.0045f;        // 1/m, against v²
        public const float Rolling = 0.15f;       // 1/s
        public const float Grip = 13f;            // m/s² sideways, on the tarmac
        public const float GrassGrip = 6f, GrassDrag = 1.2f;
        public const float Wheelbase = 2.6f, MaxSteer = 0.55f; // rad
        public const float Radius = 1.3f;

        public Vector2 Position;
        public float Heading; // radians, 0 = +x
        public float Speed;
        public float Throttle, Brake, Steer;
        public bool OnGrass;
        public float LateralAcceleration; // last step, for the panel

        public Vector2 Forward => new Vector2(Mathf.Cos(Heading), Mathf.Sin(Heading));

        /// <summary> Speed where full throttle and drag balance </summary>
        public static float TopSpeed
        {
            get
            {
                // Engine = Rolling v + Drag v²
                return (-Rolling + Mathf.Sqrt(Rolling * Rolling + 4f * Drag * Engine)) / (2f * Drag);
            }
        }

        /// <summary> The fastest a corner of the given curvature can be taken on the tarmac </summary>
        public static float CornerSpeed(float curvature, float grip = Grip) => Mathf.Sqrt(grip / Mathf.Max(curvature, 1e-4f));

        public void Step(float dt)
        {
            Throttle = Mathf.Clamp01(Throttle);
            Brake = Mathf.Clamp01(Brake);
            Steer = Mathf.Clamp(Steer, -1f, 1f);
            float a = Throttle * Engine - Rolling * Speed - Drag * Speed * Speed - (OnGrass ? GrassDrag * Speed * 0.3f : 0f);
            Speed += a * dt;
            // Brakes stop the car, never reverse it
            Speed = Speed > 0f ? Mathf.Max(0f, Speed - Brake * Brakes * dt) : Speed;
            Speed = Mathf.Max(0f, Speed);

            float yawRate = Speed * Mathf.Tan(Steer * MaxSteer) / Wheelbase;
            float grip = OnGrass ? GrassGrip : Grip;
            float lateral = Speed * yawRate;
            if (Mathf.Abs(lateral) > grip)
            {
                yawRate *= grip / Mathf.Abs(lateral);
                lateral = Mathf.Sign(lateral) * grip;
            }
            LateralAcceleration = lateral;
            Heading += yawRate * dt;
            Position += Forward * Speed * dt;
        }
    }

    /// <summary>
    ///     How far round the race a car is, as one continuous number: the distance along the lap is unwrapped by
    ///     following its small changes, so a car only gains distance by driving forward and a lap counts only once all
    ///     of it is driven. The checkpoints are equal slices of that distance
    /// </summary>
    public sealed class RaceProgress
    {
        public const int Checkpoints = 12;
        readonly Track track;
        float lastS;
        public float Total { get; private set; }  // distance driven forward, may go down when reversing
        public float Best { get; private set; }   // furthest reached
        public float? FinishTime;

        public RaceProgress(Track track, float startS)
        {
            this.track = track;
            lastS = track.Wrap(startS);
            // Cars start a little behind the line, so they start slightly below zero
            Total = Best = Mathf.Repeat(startS + track.Length * 0.5f, track.Length) - track.Length * 0.5f;
        }

        public int Lap(int laps) => Mathf.Clamp(Mathf.FloorToInt(Best / track.Length) + 1, 1, laps);
        public int CheckpointsPassed => Mathf.Max(0, Mathf.FloorToInt(Best / (track.Length / Checkpoints)));
        public int CompletedLaps => Mathf.Max(0, Mathf.FloorToInt(Best / track.Length));

        public void Update(float s)
        {
            s = track.Wrap(s);
            float delta = s - lastS;
            if (delta > track.Length * 0.5f) delta -= track.Length;
            else if (delta < -track.Length * 0.5f) delta += track.Length;
            lastS = s;
            Total += delta;
            Best = Mathf.Max(Best, Total);
        }
    }

    public sealed class Racer
    {
        public string Name;
        public Color Color;
        public Car Car = new Car();
        public RaceProgress Progress;
        public AiDriver Driver; // null for the player
        public float S, Offset;
    }

    /// <summary>
    ///     Steers at a point a little ahead on the racing line and picks the speed it can still brake down from before
    ///     every corner within sight: v_max(d) = √(v_corner² + 2 · brakes · d). Whiskers ahead and to the sides push it
    ///     away from other cars and from the grass
    /// </summary>
    public sealed class AiDriver
    {
        public float Skill = 1f;   // share of the grip it dares to use
        public float Lane;         // preferred offset from the middle
        public float Avoid;        // last whisker correction, for drawing
        public readonly float[] Whiskers = new float[5];
        public static readonly float[] WhiskerAngles = { -0.6f, -0.25f, 0f, 0.25f, 0.6f };
        public const float WhiskerLength = 14f;

        public void Drive(Racer me, Track track, IReadOnlyList<Racer> all)
        {
            var car = me.Car;
            float look = 6f + car.Speed * 0.45f;
            Vector2 target = track.PointAt(me.S + look) + track.NormalAt(me.S + look) * Lane;
            Vector2 local = target - car.Position;
            float angle = Vector2.SignedAngle(car.Forward, local) * Mathf.Deg2Rad;

            // Whiskers: how close is something within each ray, 0 (nothing) to 1 (touching)
            Avoid = 0f;
            for (int w = 0; w < WhiskerAngles.Length; w++)
            {
                float h = car.Heading + WhiskerAngles[w];
                Vector2 dir = new Vector2(Mathf.Cos(h), Mathf.Sin(h));
                float hit = 0f;
                for (int k = 1; k <= 6 && hit == 0f; k++)
                {
                    float d = WhiskerLength * k / 6f;
                    Vector2 p = car.Position + dir * d;
                    bool blocked = !track.OnTrack(p, -0.5f);
                    foreach (var other in all)
                        if (other != me && (other.Car.Position - p).sqrMagnitude < Car.Radius * Car.Radius * 2.2f) blocked = true;
                    if (blocked) hit = 1f - d / WhiskerLength;
                }
                Whiskers[w] = hit;
                // A hit on the left pushes right and vice versa; the middle whisker pushes towards the freer side
                float side = WhiskerAngles[w] == 0f ? (Whiskers[0] + Whiskers[1] > Whiskers[3] + Whiskers[4] ? -1f : 1f) : -Mathf.Sign(WhiskerAngles[w]);
                Avoid += side * hit * (w == 2 ? 0.5f : Mathf.Abs(WhiskerAngles[w]) > 0.5f ? 0.35f : 0.6f);
            }
            car.Steer = Mathf.Clamp(angle * 1.8f + Avoid, -1f, 1f);

            // Speed: the tightest corner ahead, allowing for the braking distance to it
            float target_v = Car.TopSpeed;
            for (float d = 0f; d < 120f; d += 4f)
            {
                float vc = Car.CornerSpeed(track.CurvatureAt(me.S + d), Car.Grip * Skill * 0.92f);
                target_v = Mathf.Min(target_v, Mathf.Sqrt(vc * vc + 2f * Car.Brakes * 0.8f * d));
            }
            if (Whiskers[2] > 0.5f) target_v = Mathf.Min(target_v, car.Speed * 0.9f);
            car.Throttle = car.Speed < target_v ? 1f : 0f;
            car.Brake = car.Speed > target_v + 1f ? Mathf.Clamp01((car.Speed - target_v) / 4f) : 0f;
        }
    }

    public enum RaceState { Countdown, Racing, Finished }

    /// <summary> A race of a few cars on one track: countdown, laps, standings and car-to-car bumps </summary>
    public sealed class Race
    {
        public readonly Track Track;
        public readonly List<Racer> Racers = new List<Racer>();
        public readonly int Laps;
        public RaceState State = RaceState.Countdown;
        public float Clock = -3f; // the countdown runs to zero
        public float StartS;

        static readonly Color[] Colors =
        {
            new Color(0.95f, 0.3f, 0.25f), new Color(0.25f, 0.55f, 0.95f), new Color(0.3f, 0.8f, 0.35f), new Color(0.95f, 0.8f, 0.2f),
        };

        public Race(Track track, int laps, int cars, bool playerDrives)
        {
            Track = track;
            Laps = laps;
            StartS = track.Length * 0.03f;
            for (int i = 0; i < cars; i++)
            {
                // Grid: two columns, rows 7 m apart behind the line
                float s = StartS - 6f - (i / 2) * 7f;
                float side = (i % 2 == 0 ? 1f : -1f) * track.Width * 0.22f;
                var car = new Car { Position = track.PointAt(s) + track.NormalAt(s) * side };
                Vector2 t = track.TangentAt(s);
                car.Heading = Mathf.Atan2(t.y, t.x);
                var racer = new Racer
                {
                    Name = i == 0 && playerDrives ? "You" : $"AI {i + (playerDrives ? 0 : 1)}",
                    Color = Colors[i % Colors.Length],
                    Car = car,
                    Progress = new RaceProgress(track, s - StartS),
                    Driver = i == 0 && playerDrives ? null : new AiDriver { Skill = 0.97f - 0.04f * i, Lane = side * 0.3f },
                };
                racer.S = s;
                Racers.Add(racer);
            }
        }

        public IEnumerable<Racer> Standings()
        {
            var list = new List<Racer>(Racers);
            list.Sort((a, b) =>
            {
                if (a.Progress.FinishTime.HasValue || b.Progress.FinishTime.HasValue)
                    return (a.Progress.FinishTime ?? float.MaxValue).CompareTo(b.Progress.FinishTime ?? float.MaxValue);
                return b.Progress.Best.CompareTo(a.Progress.Best);
            });
            return list;
        }

        public int Position(Racer racer)
        {
            int i = 1;
            foreach (var r in Standings())
            {
                if (r == racer) return i;
                i++;
            }
            return i;
        }

        public void Step(float throttle, float brake, float steer, float dt)
        {
            Clock += dt;
            if (State == RaceState.Countdown)
            {
                if (Clock < 0f) return;
                State = RaceState.Racing;
            }

            foreach (var r in Racers)
            {
                var car = r.Car;
                if (r.Progress.FinishTime.HasValue)
                {
                    // Cool-down lap: roll on gently
                    r.Driver ??= new AiDriver { Skill = 0.5f };
                }
                if (r.Driver != null) r.Driver.Drive(r, Track, Racers);
                else
                {
                    car.Throttle = throttle;
                    car.Brake = brake;
                    car.Steer = steer;
                }
                if (r.Progress.FinishTime.HasValue) car.Throttle *= 0.5f;
            }
            foreach (var r in Racers)
            {
                r.Car.Step(dt);
                (r.S, r.Offset) = Track.Project(r.Car.Position);
                r.Car.OnGrass = Mathf.Abs(r.Offset) > Track.Width * 0.5f;
                r.Progress.Update(r.S - StartS);
                if (!r.Progress.FinishTime.HasValue && r.Progress.Best >= Laps * Track.Length) r.Progress.FinishTime = Clock;
            }
            Bump();
            bool allDone = true;
            foreach (var r in Racers) allDone &= r.Progress.FinishTime.HasValue;
            if (allDone) State = RaceState.Finished;
        }

        /// <summary> Cars are discs: overlapping ones are pushed apart and the one behind loses a little speed </summary>
        void Bump()
        {
            for (int i = 0; i < Racers.Count; i++)
            for (int j = i + 1; j < Racers.Count; j++)
            {
                Car a = Racers[i].Car, b = Racers[j].Car;
                Vector2 d = b.Position - a.Position;
                float dist = d.magnitude, min = 2f * Car.Radius;
                if (dist >= min || dist < 1e-4f) continue;
                Vector2 n = d / dist;
                float push = (min - dist) * 0.5f;
                a.Position -= n * push;
                b.Position += n * push;
                if (Vector2.Dot(a.Forward, n) > 0.5f) a.Speed *= 0.97f;
                if (Vector2.Dot(b.Forward, -n) > 0.5f) b.Speed *= 0.97f;
            }
        }
    }
}
