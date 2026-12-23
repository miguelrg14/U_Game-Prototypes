// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;

namespace Prototypes.QuarterTurn
{
    /// <summary> What the machine knows by heart: how far each part of the cube is from home. Worked out once when the game starts </summary>
    public sealed class Atlas
    {
        public const int Twists = 2187, Flips = 2048, Slices = 495, Orders = 40320, Fours = 24;
        /// <summary> The moves that never leave the second half: halves of the sides, anything up and down </summary>
        public static readonly int[] Tame = { 1, 4, 6, 7, 8, 9, 10, 11, 13, 16 };
        public readonly ushort[] Twist = new ushort[Twists * 18], Flip = new ushort[Flips * 18], Slice = new ushort[Slices * 18], Corner = new ushort[Orders * 18], Edge = new ushort[Orders * 18], Four = new ushort[Fours * 18];
        /// <summary> Moves still needed, at least: twist and slice, flip and slice; then corners and slice, edges and slice </summary>
        public readonly sbyte[] TwistSlice = new sbyte[Twists * Slices], FlipSlice = new sbyte[Flips * Slices], CornerFour = new sbyte[Orders * Fours], EdgeFour = new sbyte[Orders * Fours];
        static readonly short[] SliceOf = new short[4096]; static readonly short[] MaskOf = new short[Slices];
        public bool Done { get; private set; }
        public float Progress { get; private set; }

        static Atlas() { int n = 0; for (int m = 0; m < 4096; m++) { int bits = 0; for (int i = 0; i < 12; i++) bits += m >> i & 1; if (bits == 4) { MaskOf[n] = (short)m; SliceOf[m] = (short)n++; } } Home = SliceOf[0xF00]; }
        public static readonly int Home;

        static int Rank(byte[] p, int from, int n, int less) { int r = 0; for (int i = 0; i < n; i++) { int k = 0; for (int j = i + 1; j < n; j++) if (p[from + j] < p[from + i]) k++; r = r * (n - i) + k; } return r; }
        static void Unrank(int r, byte[] p, int from, int n, int add) { var k = new int[n]; for (int i = n - 1; i >= 0; i--) { k[i] = r % (n - i); r /= n - i; } var left = new List<byte>(); for (int i = 0; i < n; i++) left.Add((byte)(i + add)); for (int i = 0; i < n; i++) { p[from + i] = left[k[i]]; left.RemoveAt(k[i]); } }

        public static int TwistOf(Pieces p) { int r = 0; for (int i = 0; i < 7; i++) r = r * 3 + p.Twist[i]; return r; }
        public static int FlipOf(Pieces p) { int r = 0; for (int i = 0; i < 11; i++) r = r * 2 + p.Flip[i]; return r; }
        public static int SliceAt(Pieces p) { int m = 0; for (int i = 0; i < 12; i++) if (p.Edge[i] >= 8) m |= 1 << i; return SliceOf[m]; }
        public static int CornerAt(Pieces p) => Rank(p.Corner, 0, 8, 0);
        public static int EdgeAt(Pieces p) => Rank(p.Edge, 0, 8, 0);
        public static int FourAt(Pieces p) => Rank(p.Edge, 8, 4, 0);

        public void Build() { foreach (var _ in Work()) { } }

        /// <summary> Little by little, for a browser with one thread </summary>
        public IEnumerable<int> Work()
        {
            var tame = new HashSet<int>(Tame);
            for (int m = 0; m < 18; m++)
            {
                var move = Pieces.Moves[m];
                for (int i = 0; i < Twists; i++) { var p = new Pieces(); int r = i, sum = 0; for (int k = 6; k >= 0; k--) { p.Twist[k] = (byte)(r % 3); sum += r % 3; r /= 3; } p.Twist[7] = (byte)((21 - sum) % 3); Twist[i * 18 + m] = (ushort)TwistOf(p * move); }
                for (int i = 0; i < Flips; i++) { var p = new Pieces(); int sum = 0; for (int k = 0; k < 11; k++) { p.Flip[k] = (byte)(i >> (10 - k) & 1); sum ^= p.Flip[k]; } p.Flip[11] = (byte)sum; Flip[i * 18 + m] = (ushort)FlipOf(p * move); }
                for (int i = 0; i < Slices; i++) { var p = new Pieces(); int a = 0, b = 8; for (int k = 0; k < 12; k++) p.Edge[k] = (byte)((MaskOf[i] >> k & 1) == 1 ? b++ : a++); Slice[i * 18 + m] = (ushort)SliceAt(p * move); }
                yield return 0;
                if (tame.Contains(m))
                {
                    for (int i = 0; i < Orders; i++) { var p = new Pieces(); Unrank(i, p.Corner, 0, 8, 0); Unrank(i, p.Edge, 0, 8, 0); var q = p * move; Corner[i * 18 + m] = (ushort)CornerAt(q); Edge[i * 18 + m] = (ushort)EdgeAt(q); if (i % 1500 == 0) yield return 0; }
                    for (int i = 0; i < Fours; i++) { var p = new Pieces(); Unrank(i, p.Edge, 8, 4, 8); Four[i * 18 + m] = (ushort)FourAt(p * move); }
                }
                Progress = (m + 1) / 36f;
            }
            var all = new int[18]; for (int i = 0; i < 18; i++) all[i] = i;
            foreach (int _ in Fill(TwistSlice, Twist, Slice, Slices, Home, all)) yield return 0; Progress = 0.62f;
            foreach (int _ in Fill(FlipSlice, Flip, Slice, Slices, Home, all)) yield return 0; Progress = 0.75f;
            foreach (int _ in Fill(CornerFour, Corner, Four, Fours, 0, Tame)) yield return 0; Progress = 0.87f;
            foreach (int _ in Fill(EdgeFour, Edge, Four, Fours, 0, Tame)) yield return 0; Progress = 1f; Done = true;
        }

        /// <summary> A wave from home over every pair </summary>
        static IEnumerable<int> Fill(sbyte[] far, ushort[] a, ushort[] b, int wide, int start, int[] moves)
        {
            for (int i = 0; i < far.Length; i++) far[i] = -1; var queue = new int[far.Length]; int head = 0, tail = 1; queue[0] = start; far[start] = 0;
            while (head < tail)
            {
                int stop = Math.Min(tail, head + 12000);
                for (; head < stop; head++) { int at = queue[head], x = at / wide * 18, y = at % wide * 18; sbyte d = (sbyte)(far[at] + 1); foreach (int m in moves) { int to = a[x + m] * wide + b[y + m]; if (far[to] < 0) { far[to] = d; queue[tail++] = to; } } }
                yield return 0;
            }
        }
    }

    /// <summary>
    /// Kociemba's two halves. First bring the cube to a state where halves of the sides are enough, then finish. Longer first
    /// halves are tried on and on, so the way found gets shorter and in the end is proved to be the shortest
    /// </summary>
    public sealed class Machine
    {
        readonly Atlas atlas; readonly Pieces start; readonly int[] path = new int[40], next = new int[32], twist = new int[32], flip = new int[32], slice = new int[32];
        readonly int second; int depth, level, budget;
        /// <summary> The shortest way so far </summary>
        public int[] Best { get; private set; }
        /// <summary> There is no way shorter than this </summary>
        public int AtLeast { get; private set; }
        public bool Finished { get; private set; }
        public long Looked { get; private set; }

        /// <summary> Ways of more than <paramref name="most"/> moves do not count. A long second half costs a lot: it is cut at <paramref name="second"/> </summary>
        public Machine(Atlas atlas, Pieces start, int most = 30, int second = 10)
        {
            this.atlas = atlas; this.start = start; this.second = second; bound = most + 1; if (start.Solved) { Best = new int[0]; Finished = true; return; }
            twist[0] = Atlas.TwistOf(start); flip[0] = Atlas.FlipOf(start); slice[0] = Atlas.SliceAt(start); depth = Far(0); next[0] = 0; AtLeast = Math.Max(1, depth);
        }

        int bound;
        int Far(int l) => Math.Max(atlas.TwistSlice[twist[l] * Atlas.Slices + slice[l]], atlas.FlipSlice[flip[l] * Atlas.Slices + slice[l]]);
        /// <summary> Not the same face twice, and opposite faces in one order only </summary>
        static bool Silly(int before, int move) { int a = before / 3, b = move / 3; return a == b || a == b + 1 && (a & 1) == 1; }

        /// <summary> Looks at some more places. True when there is nothing left to look for </summary>
        public bool Run(int places)
        {
            budget = places; Looked += places;
            while (!Finished && budget > 0)
            {
                if (level == depth) { if (Far(level) == 0 && (depth == 0 || Array.IndexOf(Atlas.Tame, path[depth - 1]) < 0)) Finish(); level--; if (level < 0) Deeper(); continue; }
                if (next[level] == 18) { level--; if (level < 0) Deeper(); continue; }
                int m = next[level]++; if (level > 0 && Silly(path[level - 1], m)) continue; budget--;
                twist[level + 1] = atlas.Twist[twist[level] * 18 + m]; flip[level + 1] = atlas.Flip[flip[level] * 18 + m]; slice[level + 1] = atlas.Slice[slice[level] * 18 + m];
                if (Far(level + 1) > depth - level - 1) continue; path[level] = m; level++; next[level] = 0;
            }
            return Finished;
        }

        void Deeper() { depth++; level = 0; next[0] = 0; if (depth - 1 < bound) AtLeast = Math.Max(AtLeast, Math.Min(Math.Min(depth, second + 1), bound)); if (depth >= bound) Finished = true; }

        void Finish()
        {
            var p = start; for (int i = 0; i < depth; i++) p *= Pieces.Moves[path[i]]; int c = Atlas.CornerAt(p), e = Atlas.EdgeAt(p), f = Atlas.FourAt(p), min = Math.Max(atlas.CornerFour[c * 24 + f], atlas.EdgeFour[e * 24 + f]);
            int most = Math.Min(second, bound - 1 - depth); for (int n = min; n <= most; n++) if (Tame(c, e, f, n, 0)) { var way = new int[depth + n]; Array.Copy(path, way, way.Length); Best = way; bound = way.Length; if (AtLeast >= bound) Finished = true; return; }
        }

        bool Tame(int c, int e, int f, int left, int done)
        {
            if (left == 0) return c == 0 && e == 0 && f == 0;
            foreach (int m in Atlas.Tame)
            {
                if (depth + done > 0 && Silly(path[depth + done - 1], m)) continue; budget--; int c2 = atlas.Corner[c * 18 + m], e2 = atlas.Edge[e * 18 + m], f2 = atlas.Four[f * 18 + m];
                if (Math.Max(atlas.CornerFour[c2 * 24 + f2], atlas.EdgeFour[e2 * 24 + f2]) >= left) continue; path[depth + done] = m; if (Tame(c2, e2, f2, left - 1, done + 1)) return true;
            }
            return false;
        }

        /// <summary> A shortest way and the proof that there is none shorter. Only for cubes near home </summary>
        public static int[] Shortest(Atlas atlas, Pieces start) { var m = new Machine(atlas, start, 11, 11); while (!m.Run(1 << 20)) { } return m.Best; }
    }
}
