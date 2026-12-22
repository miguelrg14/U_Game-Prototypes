// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;

namespace Prototypes.HighWater
{
    /// <summary>
    ///     Plans the minute: which things, in which order, with a trip to the ladder every time the arms are full. Too many orders to try them
    ///     all, so it keeps the best few hundred at each step (a beam), or only the best one, which is grabbing whatever looks best now.
    ///     With no beam at all it takes the nearest thing that fits, like somebody in a panic
    /// </summary>
    public sealed class Runner
    {
        sealed class Node
        {
            public Node From;
            public int Did; // a thing, or -1 for the ladder
            public uint Taken;
            public int At, Load, Water, Food; // At: a thing, or the last index for the ladder
            public float Time, Worth, Carried;
        }

        /// <summary> What each thing is worth in the attic, measured by the lab (in tenths of a person rescued) </summary>
        public static readonly float[] Worth = { 2.2f, 1.2f, 2f, 3f, 2f, 3f, 2f, 0.8f, 2f, 1.5f, 2.8f, 2f, 7f, 2.5f, 4.2f, 3f, 3f, 3f, 3f };

        readonly Dash dash;
        readonly House house;
        readonly float[][] fields;
        readonly float[,] far;
        public readonly int Beam;
        public readonly List<int> Plan = new List<int>();
        public int Looked;
        readonly int home;
        const float Margin = 1.2f;

        public Runner(Dash dash, int beam)
        {
            this.dash = dash;
            house = dash.House;
            Beam = beam;
            home = house.Spots.Count;
            fields = new float[home + 1][];
            for (int k = 0; k < home; k++) fields[k] = house.Distances(house.Spots[k].X, house.Spots[k].Y);
            fields[home] = house.Distances(house.LadderX, house.LadderY);
            far = new float[home + 1, home + 1];
            for (int a = 0; a <= home; a++)
                for (int b = 0; b <= home; b++)
                {
                    // From where one stands when reaching a, to b
                    float best = float.MaxValue;
                    for (int c = 0; c < fields[a].Length; c++) if (fields[a][c] < Dash.Reach && fields[b][c] < best) best = fields[b][c];
                    far[a, b] = best;
                }
            Think();
        }

        static float Gain(Thing t, int water, int food) => t == Thing.Water ? Worth[0] * (float)Math.Pow(0.87, water) : t == Thing.Food ? Worth[1] * (float)Math.Pow(0.87, food) : Worth[(int)t];

        float Walk(float metres, int load, float time, int to)
        {
            float x = to == home ? house.LadderX : house.Spots[to].X, y = to == home ? house.LadderY : house.Spots[to].Y;
            return Math.Max(0f, metres - 0.85f * Dash.Reach) / Dash.Speed(load, Dash.Depth(house, x, y, time + metres / 3f)) + 0.25f;
        }

        public void Think()
        {
            var root = new Node { At = -1, Time = dash.Clock, Load = dash.Load };
            for (int k = 0; k < home; k++) if (dash.Gone[k]) root.Taken |= 1u << k;
            foreach (var t in dash.Saved) { if (t == Thing.Water) root.Water++; if (t == Thing.Food) root.Food++; }
            foreach (int k in dash.Arms) Hold(root, house.Spots[k].Thing);
            int here = Cell(dash.X, dash.Y);
            var line = new List<Node> { root };
            Node best = null;
            while (line.Count > 0)
            {
                var next = new List<Node>();
                foreach (var n in line)
                {
                    float Far(int to) => n.At < 0 ? fields[to][here] : far[n.At, to];
                    if (n.Load > 0)
                    {
                        float at = n.Time + Walk(Far(home), n.Load, n.Time, home);
                        if (at < Dash.Length - 0.8f)
                        {
                            var done = new Node { From = n, Did = -1, Taken = n.Taken, At = home, Time = at + Dash.LadderTime, Worth = n.Worth + n.Carried, Water = n.Water, Food = n.Food };
                            if (best == null || done.Worth > best.Worth || done.Worth == best.Worth && done.Time < best.Time) best = done;
                            next.Add(done);
                        }
                    }
                    for (int k = 0; k < home; k++)
                    {
                        if ((n.Taken & 1u << k) != 0) continue;
                        var t = house.Spots[k].Thing;
                        if (n.Load + Things.Slots(t) > Things.Hands) continue;
                        float at = n.Time + Walk(Far(k), n.Load, n.Time, k) + Dash.GrabTime;
                        if (at + Walk(far[k, home], n.Load + Things.Slots(t), at, home) + Margin > Dash.Length) continue;
                        var to = new Node { From = n, Did = k, Taken = n.Taken | 1u << k, At = k, Load = n.Load, Time = at, Worth = n.Worth, Carried = n.Carried, Water = n.Water, Food = n.Food };
                        Hold(to, t);
                        next.Add(to);
                    }
                }
                Looked += next.Count;
                // Best by what it brings per second so far; the same things in the same place are one plan, the quickest
                if (Beam > 0) next.Sort((a, b) => Rate(b).CompareTo(Rate(a)));
                else next.Sort((a, b) => a.Did < 0 != b.Did < 0 ? a.Did < 0 ? 1 : -1 : a.Time.CompareTo(b.Time));
                line.Clear();
                var seen = new HashSet<(uint, int)>();
                foreach (var n in next)
                {
                    if (!seen.Add((n.Taken, n.At))) continue;
                    line.Add(n);
                    if (line.Count >= Math.Max(1, Beam)) break;
                }
            }
            Plan.Clear();
            for (var n = best; n != null && n.From != null; n = n.From) Plan.Insert(0, n.Did);
        }

        void Hold(Node n, Thing t)
        {
            n.Load += Things.Slots(t);
            n.Carried += Gain(t, n.Water, n.Food);
            if (t == Thing.Water) n.Water++;
            if (t == Thing.Food) n.Food++;
        }

        float Rate(Node n)
        {
            float back = n.Load > 0 ? Walk(far[n.At, home], n.Load, n.Time, home) + Dash.LadderTime : 0f;
            return (n.Worth + n.Carried) / Math.Max(1f, n.Time + back - dash.Clock);
        }

        static int Cell(float x, float y) => (int)(x / House.Cell) + House.Wide * (int)(y / House.Cell);

        /// <summary> Runs: downhill on the distances to the next thing, and hands on it as soon as it is within reach </summary>
        public (float x, float y) Act()
        {
            if (dash.Over || dash.Busy > 0f || Plan.Count == 0) return (0f, 0f);
            int to = Plan[0];
            if (to < 0 ? dash.Unload() : Close(to) && dash.Grab(to))
            {
                Plan.RemoveAt(0);
                if (to < 0) Think();
                return (0f, 0f);
            }
            var d = fields[to < 0 ? home : to];
            int cx = (int)(dash.X / House.Cell), cy = (int)(dash.Y / House.Cell);
            // Two squares on, so that it does not zigzag
            for (int step = 0; step < 2; step++)
            {
                int bx = cx, by = cy;
                float least = d[cx + House.Wide * cy];
                for (int j = -1; j <= 1; j++)
                    for (int i = -1; i <= 1; i++)
                    {
                        if (house[cx + i, cy + j] != House.Floor || i != 0 && j != 0 && (house[cx + i, cy] != House.Floor || house[cx, cy + j] != House.Floor)) continue;
                        float v = d[cx + i + House.Wide * (cy + j)];
                        if (v < least) { least = v; bx = cx + i; by = cy + j; }
                    }
                if (bx == cx && by == cy) break;
                if (step == 1 && bx != cx && by != cy && (house[bx, cy] != House.Floor || house[cx, by] != House.Floor)) break;
                cx = bx;
                cy = by;
            }
            float gx = (cx + 0.5f) * House.Cell - dash.X, gy = (cy + 0.5f) * House.Cell - dash.Y, size = (float)Math.Sqrt(gx * gx + gy * gy);
            if (size < 0.05f)
            {
                gx = (to < 0 ? house.LadderX : house.Spots[to].X) - dash.X;
                gy = (to < 0 ? house.LadderY : house.Spots[to].Y) - dash.Y;
                size = (float)Math.Sqrt(gx * gx + gy * gy);
            }
            return (gx / size, gy / size);
        }

        bool Close(int k)
        {
            var s = house.Spots[k];
            float dx = s.X - dash.X, dy = s.Y - dash.Y;
            return dx * dx + dy * dy < Dash.Reach * Dash.Reach && house.Sees(dash.X, dash.Y, s.X, s.Y);
        }
    }
}
