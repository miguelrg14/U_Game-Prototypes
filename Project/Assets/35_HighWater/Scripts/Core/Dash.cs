// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;

namespace Prototypes.HighWater
{
    /// <summary> The minute: run, fill your arms, climb the ladder, go back. The more you carry and the deeper the water, the slower </summary>
    public sealed class Dash
    {
        public const float Length = 60f, Radius = 0.24f, Reach = 1.15f, GrabTime = 0.28f, LadderTime = 0.7f, Pace = 4.3f;

        public readonly House House;
        public readonly bool[] Gone;
        public readonly List<int> Arms = new List<int>();
        public readonly List<Thing> Saved = new List<Thing>();
        public float X, Y, Vx, Vy, Clock, Busy;
        public int Load;

        public Dash(House house)
        {
            House = house;
            Gone = new bool[house.Spots.Count];
            X = house.LadderX;
            Y = house.LadderY - 0.8f;
        }

        public bool Over => Clock >= Length;
        public float Left => Math.Max(0f, Length - Clock);
        public bool AtLadder => (X - House.LadderX) * (X - House.LadderX) + (Y - House.LadderY) * (Y - House.LadderY) < Reach * Reach;

        /// <summary> Metres of water at a point: it comes from the river's side, and climbs faster at the end </summary>
        public static float Depth(House h, float x, float y, float clock)
        {
            float w = House.Wide * House.Cell, t = House.Tall * House.Cell;
            float far = h.River == 0 ? x / w : h.River == 1 ? 1f - x / w : h.River == 2 ? y / t : 1f - y / t;
            float s = Math.Max(0f, clock - 14f) / (Length - 14f);
            return Math.Max(0f, 0.95f * s * (0.55f + 0.45f * s) - 0.42f * far);
        }

        public static float Speed(int load, float depth) => Pace * (1f - 0.095f * load) / (1f + 1.5f * depth);

        public int Nearest()
        {
            int best = -1;
            float near = Reach * Reach;
            for (int k = 0; k < Gone.Length; k++)
            {
                if (Gone[k]) continue;
                var s = House.Spots[k];
                float d = (s.X - X) * (s.X - X) + (s.Y - Y) * (s.Y - Y);
                if (d > near || !House.Sees(X, Y, s.X, s.Y)) continue;
                near = d;
                best = k;
            }
            return best;
        }

        public bool Fits(int k) => Load + Things.Slots(House.Spots[k].Thing) <= Things.Hands;

        public bool Grab(int k)
        {
            if (Over || Busy > 0f || k < 0 || Gone[k] || !Fits(k)) return false;
            Gone[k] = true;
            Arms.Add(k);
            Load += Things.Slots(House.Spots[k].Thing);
            Busy = GrabTime;
            return true;
        }

        public bool Unload()
        {
            if (Over || Busy > 0f || Arms.Count == 0 || !AtLadder) return false;
            foreach (int k in Arms) Saved.Add(House.Spots[k].Thing);
            Arms.Clear();
            Load = 0;
            Busy = LadderTime;
            return true;
        }

        public void Step(float dt, float ix, float iy)
        {
            if (Over) return;
            Clock += dt;
            float size = (float)Math.Sqrt(ix * ix + iy * iy);
            if (size > 1f) { ix /= size; iy /= size; }
            if (Busy > 0f) { Busy -= dt; ix = iy = 0f; }
            float top = Speed(Load, Depth(House, X, Y, Clock)), k = 1f - (float)Math.Exp(-dt * 16f);
            Vx += (ix * top - Vx) * k;
            Vy += (iy * top - Vy) * k;
            X += Vx * dt;
            Push(true);
            Y += Vy * dt;
            Push(false);
        }

        void Push(bool side)
        {
            int x0 = (int)((X - Radius) / House.Cell), x1 = (int)((X + Radius) / House.Cell), y0 = (int)((Y - Radius) / House.Cell), y1 = (int)((Y + Radius) / House.Cell);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    if (House[x, y] == House.Floor) continue;
                    float nx = Math.Max(x * House.Cell, Math.Min(X, (x + 1) * House.Cell)), ny = Math.Max(y * House.Cell, Math.Min(Y, (y + 1) * House.Cell));
                    float dx = X - nx, dy = Y - ny, d = dx * dx + dy * dy;
                    if (d >= Radius * Radius) continue;
                    // Round a corner it slides; against a face it stops
                    float far = (float)Math.Sqrt(d);
                    if (far > 1e-4f) { X = nx + dx / far * Radius; Y = ny + dy / far * Radius; }
                    else if (side) X = X > (x + 0.5f) * House.Cell ? (x + 1) * House.Cell + Radius : x * House.Cell - Radius;
                    else Y = Y > (y + 0.5f) * House.Cell ? (y + 1) * House.Cell + Radius : y * House.Cell - Radius;
                }
        }
    }
}
