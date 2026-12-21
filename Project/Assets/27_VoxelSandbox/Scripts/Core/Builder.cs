// Miguel Rodríguez Gallego
using System.Collections.Generic;
using UnityEngine;

namespace Prototypes.VoxelSandbox
{
    /// <summary> Finds a flat clearing and lists, block by block, how to build a lit cottage on it </summary>
    public static class Builder
    {
        public const int Wide = 9, Deep = 7;

        public static Vector3Int Site(World w)
        {
            var best = new Vector3Int(World.Width / 2, World.Sea + 1, World.Width / 2);
            float bestScore = float.MaxValue;
            for (int z = 14; z < World.Width - 14 - Deep; z += 2)
                for (int x = 14; x < World.Width - 14 - Wide; x += 2)
                {
                    int low = int.MaxValue, high = 0, sum = 0, n = 0;
                    for (int j = -1; j <= Deep; j += 2)
                        for (int i = -1; i <= Wide; i += 2)
                        {
                            int t = w.Top(x + i, z + j);
                            low = Mathf.Min(low, t);
                            high = Mathf.Max(high, t);
                            sum += t;
                            n++;
                        }
                    if (low <= World.Sea) continue;
                    float score = (high - low) * 3f + new Vector2(x - World.Width / 2f, z - World.Width / 2f).magnitude * 0.08f;
                    if (score >= bestScore) continue;
                    bestScore = score;
                    best = new Vector3Int(x, Mathf.RoundToInt(sum / (float)n), z);
                }
            return best;
        }

        /// <summary> A place to stand near the clearing, on the ground and with a long view, and which way to look from it </summary>
        public static Vector3Int Lookout(World w, Vector3Int site, out float yaw)
        {
            var best = site + new Vector3Int(Wide / 2, 1, -1);
            float far = 0f;
            yaw = 0f;
            for (int z = site.z - 14; z <= site.z + 20; z += 2)
                for (int x = site.x - 14; x <= site.x + 22; x += 2)
                {
                    int top = w.Top(x, z);
                    var b = w.Get(x, top, z);
                    if (b == Block.Leaves || b == Block.Log || top <= World.Sea) continue;
                    var eye = new Vector3(x + 0.5f, top + 1f + Walker.Eye, z + 0.5f);
                    // Towards the clearing, so that there is somewhere to build in front
                    float angle = Mathf.Atan2(site.x + Wide / 2f - eye.x, site.z + Deep / 2f - eye.z) * Mathf.Rad2Deg, open = float.MaxValue;
                    for (int k = -2; k <= 2; k++)
                    {
                        float length = 40f;
                        if (w.Raycast(eye, Quaternion.Euler(4f, angle + k * 16f, 0f) * Vector3.forward, 40f, out var hit, out _)) length = (hit - eye).magnitude;
                        open = Mathf.Min(open, length);
                    }
                    if (open <= far) continue;
                    far = open;
                    yaw = angle;
                    best = new Vector3Int(x, top + 1, z);
                }
            return best;
        }

        /// <summary> Blocks to change, in the order a builder would; what is already right is left out </summary>
        public static List<(Vector3Int at, Block block)> Cottage(World w, Vector3Int o)
        {
            var plan = new Dictionary<Vector3Int, Block>();
            var order = new List<Vector3Int>();
            void Put(int x, int y, int z, Block b)
            {
                var c = o + new Vector3Int(x, y, z);
                if (!plan.ContainsKey(c)) order.Add(c);
                plan[c] = b;
            }
            for (int z = 0; z < Deep; z++)
                for (int x = 0; x < Wide; x++)
                {
                    // Pillars down to the ground where it falls away
                    for (int y = -1; y > -5 && !Blocks.Solid(w.Get(o + new Vector3Int(x, y, z))); y--) Put(x, y, z, Block.Stone);
                    Put(x, 0, z, x == 0 || z == 0 || x == Wide - 1 || z == Deep - 1 ? Block.Stone : Block.Planks);
                }
            for (int y = 1; y <= 4; y++)
                for (int z = 0; z < Deep; z++)
                    for (int x = 0; x < Wide; x++)
                    {
                        bool ex = x == 0 || x == Wide - 1, ez = z == 0 || z == Deep - 1;
                        if (!ex && !ez) continue;
                        if (z == 0 && x == Wide / 2 && y <= 2) continue; // the door
                        bool window = (y == 2 || y == 3) && (ez && (x == 2 || x == Wide - 3) || ex && z == Deep / 2);
                        Put(x, y, z, ex && ez ? Block.Log : window ? Block.Glass : y == 1 ? Block.Brick : Block.Planks);
                    }
            // Two slopes that meet over the middle
            for (int k = 0; k <= Deep / 2; k++)
                for (int x = -1; x <= Wide; x++)
                {
                    Put(x, 5 + k, k, Block.Brick);
                    Put(x, 5 + k, Deep - 1 - k, Block.Brick);
                    if (x == 0 || x == Wide - 1)
                        for (int z = k + 1; z < Deep - 1 - k; z++) Put(x, 5 + k, z, Block.Planks);
                }
            Put(2, 4, 1, Block.Lamp);
            Put(Wide - 3, 4, Deep - 2, Block.Lamp);
            Put(Wide / 2 - 1, 3, -1, Block.Lamp);
            Put(Wide / 2 + 1, 3, -1, Block.Lamp);

            var jobs = new List<(Vector3Int, Block)>();
            // First the ground is cleared from the top down, then the rest goes up
            for (int y = 9; y >= 1; y--)
                for (int z = -1; z <= Deep; z++)
                    for (int x = -1; x <= Wide; x++)
                    {
                        var c = o + new Vector3Int(x, y, z);
                        if (w.Get(c) != Block.Air && !(plan.TryGetValue(c, out var b) && w.Get(c) == b)) jobs.Add((c, Block.Air));
                    }
            foreach (var c in order)
                if (w.Get(c) != plan[c]) jobs.Add((c, plan[c]));
            return jobs;
        }
    }
}
