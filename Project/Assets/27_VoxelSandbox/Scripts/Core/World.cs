// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Prototypes.VoxelSandbox
{
    public enum Block : byte { Air, Grass, Dirt, Stone, Sand, Log, Leaves, Planks, Brick, Glass, Lamp, Coal, Water }

    public static class Blocks
    {
        /// <summary> Stops the player and the ray that points at blocks </summary>
        public static bool Solid(Block b) => b != Block.Air && b != Block.Water;
        /// <summary> Covers the face of the block next to it </summary>
        public static bool Hides(Block b) => b != Block.Air && b != Block.Water && b != Block.Glass;
        public static bool StopsLight(Block b) => Hides(b) && b != Block.Leaves;
        /// <summary> Light lost on entering, on top of the one lost at every step </summary>
        public static int Dims(Block b) => b == Block.Leaves || b == Block.Water ? 1 : 0;
        public static int Emits(Block b) => b == Block.Lamp ? 14 : 0;
        public static bool SeeThrough(Block b) => b == Block.Water || b == Block.Glass;
    }

    /// <summary>
    ///     An island of blocks with two lights, the sky's and the lamps', each from 0 to 15 per cell. Changing a block only
    ///     recomputes the light it touches: what depended on it is put out, then the light around flows back in
    /// </summary>
    public sealed class World
    {
        public const int Width = 96, Height = 48, Sea = 14, Section = 16;
        const int Area = Width * Width;

        public readonly int Seed;
        readonly Block[] blocks = new Block[Area * Height], original;
        readonly byte[] sky = new byte[Area * Height], lamp = new byte[Area * Height];
        readonly Queue<int> spread = new Queue<int>();
        readonly Queue<(int cell, int level)> dark = new Queue<(int, int)>();
        public readonly HashSet<Vector3Int> Dirty = new HashSet<Vector3Int>(); // sections whose mesh is out of date
        public int LightVisits { get; private set; } // cells the last change went through

        static readonly Vector3Int[] Around = { Vector3Int.right, Vector3Int.left, Vector3Int.up, Vector3Int.down, new Vector3Int(0, 0, 1), new Vector3Int(0, 0, -1) };

        public World(int seed, bool flat = false)
        {
            Seed = seed;
            if (flat) Flat();
            else Generate();
            original = (Block[])blocks.Clone();
            LightEverything();
            MarkAll();
        }

        static int Index(int x, int y, int z) => (y * Width + z) * Width + x;
        static Vector3Int Cell(int i) => new Vector3Int(i % Width, i / Area, i / Width % Width);
        public static bool Inside(int x, int y, int z) => (uint)x < Width && (uint)y < Height && (uint)z < Width;

        public Block Get(int x, int y, int z) => Inside(x, y, z) ? blocks[Index(x, y, z)] : Block.Air;
        public Block Get(Vector3Int c) => Get(c.x, c.y, c.z);
        public int Sky(int x, int y, int z) => Inside(x, y, z) ? sky[Index(x, y, z)] : y < 0 ? 0 : 15;
        public int Lamp(int x, int y, int z) => Inside(x, y, z) ? lamp[Index(x, y, z)] : 0;

        public bool Set(Vector3Int c, Block b)
        {
            if (!Inside(c.x, c.y, c.z)) return false;
            int i = Index(c.x, c.y, c.z);
            if (blocks[i] == b) return false;
            blocks[i] = b;
            LightVisits = 0;
            Relight(i, true);
            Relight(i, false);
            Touch(i);
            return true;
        }

        void MarkAll()
        {
            for (int x = 0; x < Width / Section; x++)
                for (int y = 0; y < Height / Section; y++)
                    for (int z = 0; z < Width / Section; z++) Dirty.Add(new Vector3Int(x, y, z));
        }

        /// <summary> A cell is seen from its own section and, on a border, from the ones beside it: corners read diagonally </summary>
        void Touch(int i)
        {
            var c = Cell(i);
            for (int x = Mathf.Max(0, c.x - 1) / Section; x <= Mathf.Min(Width - 1, c.x + 1) / Section; x++)
                for (int y = Mathf.Max(0, c.y - 1) / Section; y <= Mathf.Min(Height - 1, c.y + 1) / Section; y++)
                    for (int z = Mathf.Max(0, c.z - 1) / Section; z <= Mathf.Min(Width - 1, c.z + 1) / Section; z++) Dirty.Add(new Vector3Int(x, y, z));
        }

        // ───────────────────────────── Light ─────────────────────────────

        int Source(int i, bool fromSky) => fromSky ? (i >= Area * (Height - 1) && !Blocks.StopsLight(blocks[i]) ? 15 : 0) : Blocks.Emits(blocks[i]);

        /// <summary> What reaches a cell from a neighbour; full sunlight falls straight down without fading </summary>
        int Passes(int level, int to, bool down, bool fromSky)
        {
            var b = blocks[to];
            if (Blocks.StopsLight(b)) return 0;
            if (fromSky && down && level == 15 && Blocks.Dims(b) == 0) return 15;
            return Mathf.Max(0, level - 1 - Blocks.Dims(b));
        }

        void LightEverything()
        {
            Array.Clear(sky, 0, sky.Length);
            Array.Clear(lamp, 0, lamp.Length);
            foreach (bool fromSky in new[] { true, false })
            {
                var light = fromSky ? sky : lamp;
                for (int i = 0; i < blocks.Length; i++)
                {
                    int s = Source(i, fromSky);
                    if (s == 0) continue;
                    light[i] = (byte)s;
                    spread.Enqueue(i);
                }
                Spread(light, fromSky, false);
            }
        }

        void Spread(byte[] light, bool fromSky, bool touch)
        {
            while (spread.Count > 0)
            {
                int i = spread.Dequeue();
                LightVisits++;
                var c = Cell(i);
                int level = light[i];
                for (int d = 0; d < 6; d++)
                {
                    var n = c + Around[d];
                    if (!Inside(n.x, n.y, n.z)) continue;
                    int j = Index(n.x, n.y, n.z), to = Passes(level, j, d == 3, fromSky);
                    if (to <= light[j]) continue;
                    light[j] = (byte)to;
                    if (touch) Touch(j);
                    spread.Enqueue(j);
                }
            }
        }

        void Relight(int changed, bool fromSky)
        {
            var light = fromSky ? sky : lamp;
            dark.Enqueue((changed, light[changed]));
            light[changed] = 0;
            // Everything this cell lit goes out, and so on; brighter cells met on the way are where the light comes back from
            while (dark.Count > 0)
            {
                var (i, level) = dark.Dequeue();
                LightVisits++;
                int own = Source(i, fromSky);
                if (own > 0)
                {
                    light[i] = (byte)own;
                    spread.Enqueue(i);
                }
                var c = Cell(i);
                for (int d = 0; d < 6; d++)
                {
                    var n = c + Around[d];
                    if (!Inside(n.x, n.y, n.z)) continue;
                    int j = Index(n.x, n.y, n.z), has = light[j];
                    if (has == 0) continue;
                    if (has < level || fromSky && d == 3 && level == 15 && has == 15)
                    {
                        light[j] = 0;
                        Touch(j);
                        dark.Enqueue((j, has));
                    }
                    else spread.Enqueue(j);
                }
            }
            Spread(light, fromSky, true);
        }

        /// <summary> Whether the light kept up to date change by change is the one computed from nothing </summary>
        public bool LightIsRight()
        {
            var a = (byte[])sky.Clone();
            var b = (byte[])lamp.Clone();
            LightEverything();
            bool same = true;
            for (int i = 0; i < a.Length && same; i++) same = a[i] == sky[i] && b[i] == lamp[i];
            return same;
        }

        // ───────────────────────────── The island ─────────────────────────────

        static float Hash(int x, int y, int z, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + z * 1274126177 + seed * 974634777);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xffffff) / (float)0x1000000;
            }
        }

        static float Noise(float x, float y, float z, int seed)
        {
            int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y), iz = Mathf.FloorToInt(z);
            float fx = x - ix, fy = y - iy, fz = z - iz;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            fz = fz * fz * (3f - 2f * fz);
            float Row(int dy, int dz) => Mathf.Lerp(Hash(ix, iy + dy, iz + dz, seed), Hash(ix + 1, iy + dy, iz + dz, seed), fx);
            return Mathf.Lerp(Mathf.Lerp(Row(0, 0), Row(1, 0), fy), Mathf.Lerp(Row(0, 1), Row(1, 1), fy), fz);
        }

        float Ground(int x, int z)
        {
            float sum = 0f, weight = 0f;
            for (int o = 0; o < 4; o++)
            {
                float f = (1 << o) / 34f, w = 1f / (1 << o);
                sum += w * Noise(x * f, 0f, z * f, Seed + o * 17);
                weight += w;
            }
            float hills = sum / weight;
            float r = new Vector2(x - Width / 2f, z - Width / 2f).magnitude / (Width / 2f);
            // Sinks under the sea before the edge, so the world has a shore and not a cliff
            float shore = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.5f, 0.95f, r));
            return 4f + shore * (8f + 39f * hills * hills);
        }

        void Flat()
        {
            for (int y = 0; y <= Sea; y++)
                for (int z = 0; z < Width; z++)
                    for (int x = 0; x < Width; x++) blocks[Index(x, y, z)] = y == Sea ? Block.Grass : Block.Stone;
        }

        void Generate()
        {
            var trees = new List<Vector3Int>();
            for (int z = 0; z < Width; z++)
                for (int x = 0; x < Width; x++)
                {
                    int top = Mathf.Clamp(Mathf.RoundToInt(Ground(x, z)), 2, Height - 12);
                    for (int y = 0; y <= Mathf.Max(top, Sea); y++)
                    {
                        Block b;
                        if (y > top) b = Block.Water;
                        else if (y == top) b = top <= Sea + 1 ? Block.Sand : Block.Grass;
                        else if (y > top - 3) b = top <= Sea + 1 ? Block.Sand : Block.Dirt;
                        else b = Hash(x / 2, y / 2, z / 2, Seed + 5) < 0.05f ? Block.Coal : Block.Stone;
                        // Tunnels where two noises cross their middle at once; never near the sea, or it would hang over them
                        if (y > 1 && y <= top && top > Sea + 2 && Mathf.Abs(Noise(x / 11f, y / 8f, z / 11f, Seed + 90) - 0.5f) < 0.075f
                            && Mathf.Abs(Noise(x / 11f, y / 8f, z / 11f, Seed + 91) - 0.5f) < 0.1f) b = Block.Air;
                        blocks[Index(x, y, z)] = b;
                    }
                    if (blocks[Index(x, top, z)] == Block.Grass && Hash(x, 7, z, Seed) < 0.03f && x > 3 && z > 3 && x < Width - 4 && z < Width - 4) trees.Add(new Vector3Int(x, top, z));
                }
            var planted = new List<Vector3Int>();
            foreach (var t in trees)
            {
                if (planted.Exists(p => Mathf.Abs(p.x - t.x) < 4 && Mathf.Abs(p.z - t.z) < 4)) continue;
                planted.Add(t);
                int tall = 4 + (int)(Hash(t.x, 9, t.z, Seed) * 3f);
                for (int y = -2; y <= 1; y++)
                    for (int z = -2; z <= 2; z++)
                        for (int x = -2; x <= 2; x++)
                        {
                            int reach = y < 0 ? 2 : 1;
                            if (Mathf.Abs(x) > reach || Mathf.Abs(z) > reach) continue;
                            if (Mathf.Abs(x) == reach && Mathf.Abs(z) == reach && Hash(t.x + x, y, t.z + z, Seed) < 0.6f) continue;
                            int i = Index(t.x + x, t.y + tall + y, t.z + z);
                            if (blocks[i] == Block.Air) blocks[i] = Block.Leaves;
                        }
                for (int y = 1; y <= tall; y++) blocks[Index(t.x, t.y + y, t.z)] = Block.Log;
                blocks[Index(t.x, t.y, t.z)] = Block.Dirt;
            }
        }

        /// <summary> The highest solid block of a column </summary>
        public int Top(int x, int z)
        {
            for (int y = Height - 1; y >= 0; y--)
                if (Blocks.Solid(Get(x, y, z))) return y;
            return 0;
        }

        // ───────────────────────────── Pointing ─────────────────────────────

        /// <summary> Walks the ray from cell to cell, never skipping one, to the first solid block and the face it came in by </summary>
        public bool Raycast(Vector3 from, Vector3 dir, float reach, out Vector3Int cell, out Vector3Int normal)
        {
            dir.Normalize();
            cell = Vector3Int.FloorToInt(from);
            normal = Vector3Int.zero;
            var step = new Vector3Int(dir.x > 0f ? 1 : -1, dir.y > 0f ? 1 : -1, dir.z > 0f ? 1 : -1);
            Vector3 next = default, each = default;
            for (int a = 0; a < 3; a++)
            {
                each[a] = Mathf.Abs(dir[a]) < 1e-6f ? float.PositiveInfinity : 1f / Mathf.Abs(dir[a]);
                next[a] = float.IsInfinity(each[a]) ? float.PositiveInfinity : (dir[a] > 0f ? cell[a] + 1f - from[a] : from[a] - cell[a]) * each[a];
            }
            float t = 0f;
            while (t <= reach)
            {
                if (Blocks.Solid(Get(cell))) return true;
                int a = next.x < next.y ? next.x < next.z ? 0 : 2 : next.y < next.z ? 1 : 2;
                t = next[a];
                next[a] += each[a];
                cell[a] += step[a];
                normal = Vector3Int.zero;
                normal[a] = -step[a];
            }
            return false;
        }

        // ───────────────────────────── Saving ─────────────────────────────

        /// <summary> Only what differs from the generated island: the seed brings back the rest </summary>
        public string Save()
        {
            var s = new StringBuilder().Append(Seed);
            for (int i = 0; i < blocks.Length; i++)
                if (blocks[i] != original[i]) s.Append(';').Append(i).Append(':').Append((int)blocks[i]);
            return s.ToString();
        }

        public static World Load(string text)
        {
            var parts = text.Split(';');
            if (!int.TryParse(parts[0], out int seed)) return null;
            var w = new World(seed);
            for (int k = 1; k < parts.Length; k++)
            {
                var p = parts[k].Split(':');
                if (p.Length != 2 || !int.TryParse(p[0], out int i) || !byte.TryParse(p[1], out byte b)) continue;
                if (i >= 0 && i < w.blocks.Length && b <= (byte)Block.Water) w.blocks[i] = (Block)b;
            }
            w.LightEverything();
            return w;
        }
    }
}
