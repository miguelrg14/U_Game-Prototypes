// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Prototypes.Updraft
{
    /// <summary> A pair of bamboo stalks with a gap to fly through, and sometimes a warm vent below the gap </summary>
    public struct Gate
    {
        public float X, GapCentre, GapHeight;
        public bool Vent;
        public bool Passed;
    }

    public enum FlightState { Ready, Flying, Crashed }

    /// <summary>
    ///     One-button flight: a paper lantern falls under gravity and every tap sets its upward speed. The world
    ///     scrolls left past gates with a gap; each gate passed scores and makes the next ones a little faster and
    ///     tighter. Gap centres move at most a reachable step from one gate to the next. Some gates have a vent below
    ///     them, warm air that pushes the lantern up while it is over it
    /// </summary>
    public sealed class UpdraftGame
    {
        public const float Gravity = 26f, FlapSpeed = 7.5f, Radius = 0.35f;
        public const float Height = 10f, PlayerX = 0f, GateWidth = 0.9f, Spacing = 5f;
        public const float StartSpeed = 4f, MaxSpeed = 7f, SpeedPerGate = 0.06f;
        public const float StartGap = 3.2f, MinGap = 2.6f, GapPerGate = 0.025f;
        public const float VentLift = 15f, VentWidth = 1.6f;
        public const float MaxStep = 2.6f;

        public float Y = Height / 2f, Velocity;
        public float Distance; // world scrolled so far
        public float Speed = StartSpeed;
        public int Score;
        public FlightState State = FlightState.Ready;
        public readonly List<Gate> Gates = new List<Gate>();
        public float Time;

        readonly System.Random random;
        float nextGateX = 9f;
        float lastCentre = Height / 2f;
        int generated;

        public event Action Flapped, Crashed, Scored;

        public UpdraftGame(int seed)
        {
            random = new System.Random(seed);
            while (Gates.Count < 5) Spawn();
        }

        /// <summary> A copy for looking ahead: same physics and gates, events and random generator left out </summary>
        UpdraftGame(UpdraftGame other)
        {
            Y = other.Y;
            Velocity = other.Velocity;
            Distance = other.Distance;
            Speed = other.Speed;
            Score = other.Score;
            State = other.State;
            Gates.AddRange(other.Gates);
        }

        public UpdraftGame Clone() => new UpdraftGame(this);

        float Next() => (float)random.NextDouble();

        /// <summary> Adds the next gate at the end of the course </summary>
        public void Spawn()
        {
            float gap = Mathf.Max(MinGap, StartGap - GapPerGate * generated);
            float lo = Mathf.Max(gap / 2f + 0.6f, lastCentre - MaxStep);
            float hi = Mathf.Min(Height - gap / 2f - 0.6f, lastCentre + MaxStep);
            float centre = Mathf.Lerp(lo, hi, Next());
            bool vent = generated >= 3 && Next() < 0.3f;
            Gates.Add(new Gate { X = nextGateX, GapCentre = centre, GapHeight = gap, Vent = vent });
            lastCentre = centre;
            nextGateX += Spacing;
            generated++;
        }

        /// <summary> A gate's position on screen, given how far the world has scrolled </summary>
        public float ScreenX(in Gate g) => g.X - Distance;

        /// <summary> Peak height gain of one flap: v² / 2g </summary>
        public static float FlapRise => FlapSpeed * FlapSpeed / (2f * Gravity);

        public void Flap()
        {
            if (State == FlightState.Crashed) return;
            State = FlightState.Flying;
            Velocity = FlapSpeed;
            Flapped?.Invoke();
        }

        public bool InVent(out float lift)
        {
            lift = 0f;
            foreach (var g in Gates)
            {
                if (!g.Vent) continue;
                float dx = ScreenX(g) - PlayerX;
                // The vent sits just before the gate, along the bottom of the gap's column
                if (dx > 0f && dx < VentWidth + GateWidth && Y < g.GapCentre)
                {
                    lift = VentLift;
                    return true;
                }
            }
            return false;
        }

        public void Step(bool flap, float dt)
        {
            if (flap) Flap();
            if (State != FlightState.Flying) return;
            Time += dt;
            InVent(out float lift);
            Velocity += (lift - Gravity) * dt;
            Velocity = Mathf.Max(Velocity, -18f);
            Y += Velocity * dt;
            if (Y > Height - Radius)
            {
                // The sky is a soft ceiling: it stops the climb but does not crash
                Y = Height - Radius;
                Velocity = Mathf.Min(Velocity, 0f);
            }
            Distance += Speed * dt;

            for (int i = 0; i < Gates.Count; i++)
            {
                var g = Gates[i];
                float x = ScreenX(g);
                if (!g.Passed && x + GateWidth / 2f < PlayerX - Radius)
                {
                    g.Passed = true;
                    Gates[i] = g;
                    Score++;
                    Speed = Mathf.Min(MaxSpeed, Speed + SpeedPerGate);
                    Scored?.Invoke();
                }
                if (Hits(g)) Crash();
            }
            if (Y < Radius) Crash();
            if (Gates.Count > 0 && ScreenX(Gates[0]) < -12f) Gates.RemoveAt(0);
            while (random != null && Gates.Count < 5) Spawn();
        }

        /// <summary> Circle against the two stalks: the closest point of each rectangle within the radius </summary>
        public bool Hits(in Gate g)
        {
            float x = ScreenX(g);
            float half = GateWidth / 2f;
            float cx = Mathf.Clamp(PlayerX, x - half, x + half);
            float dx = PlayerX - cx;
            float top = g.GapCentre + g.GapHeight / 2f, bottom = g.GapCentre - g.GapHeight / 2f;
            float lowY = Mathf.Clamp(Y, -10f, bottom);
            float highY = Mathf.Clamp(Y, top, Height + 10f);
            return dx * dx + (Y - lowY) * (Y - lowY) < Radius * Radius || dx * dx + (Y - highY) * (Y - highY) < Radius * Radius;
        }

        void Crash()
        {
            if (State == FlightState.Crashed) return;
            State = FlightState.Crashed;
            Crashed?.Invoke();
        }
    }

    /// <summary>
    ///     Plans by searching every pattern of flaps over the next second as a tree: time is cut into short slices,
    ///     each slice starts with a flap or not, and each branch is flown on a copy of the game, so a shared start is
    ///     flown once and a branch that crashes is cut there. Of the branches that stay up it keeps the one closest
    ///     to the middle of the next gap, plays its first slice, then plans again
    /// </summary>
    public sealed class UpdraftBot
    {
        public const float Slice = 0.075f;
        public const int Depth = 9, StepsPerSlice = 9; // 1/120 s steps, the same as the game
        const float Crash = 1e6f;
        float timer;

        /// <summary> Branches flown at the last decision, and how many of them reached the end without crashing </summary>
        public int Flown { get; private set; }
        public int Safe { get; private set; }

        public bool Step(UpdraftGame game, float dt)
        {
            if (game.State == FlightState.Ready) return true;
            timer -= dt;
            if (timer > 1e-5f) return false;
            timer += Slice;
            return Plan(game);
        }

        public bool Plan(UpdraftGame game)
        {
            Flown = Safe = 0;
            float skip = Search(game, Depth, false);
            float flap = Search(game, Depth, true);
            return flap < skip;
        }

        float Search(UpdraftGame from, int depth, bool flap)
        {
            Flown++;
            var g = from.Clone();
            const float h = Slice / StepsPerSlice;
            for (int k = 0; k < StepsPerSlice; k++)
            {
                g.Step(flap && k == 0, h);
                // Crashing later is less bad than crashing sooner, when every branch crashes
                if (g.State == FlightState.Crashed) return Crash * depth;
            }
            float off = g.Y - TargetY(g);
            float cost = off * off + (flap ? 0.05f : 0f);
            if (depth == 1)
            {
                Safe++;
                return cost;
            }
            return cost + Mathf.Min(Search(g, depth - 1, false), Search(g, depth - 1, true));
        }

        static float TargetY(UpdraftGame g)
        {
            foreach (var gate in g.Gates)
                if (g.ScreenX(gate) + UpdraftGame.GateWidth / 2f >= UpdraftGame.PlayerX - UpdraftGame.Radius)
                    return gate.GapCentre;
            return UpdraftGame.Height / 2f;
        }
    }
}
