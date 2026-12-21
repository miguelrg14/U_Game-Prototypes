// Miguel Rodríguez Gallego
using NUnit.Framework;
using UnityEngine;

namespace Prototypes.Shared.Tests
{
    public class ColumnsTests
    {
        static Columns Random(int seed, float walls)
        {
            var r = new System.Random(seed);
            var w = new Columns(24, 24);
            for (int z = 0; z < 24; z++)
                for (int x = 0; x < 24; x++)
                    if (r.NextDouble() < walls) w[x, z] = 0.5f + (float)r.NextDouble() * 3f;
            return w;
        }

        [Test]
        public void RaysAgreeWithSmallSteps()
        {
            var w = Random(1, 0.3f);
            var r = new System.Random(2);
            int hits = 0;
            for (int i = 0; i < 2000; i++)
            {
                var from = new Vector3(2f + (float)r.NextDouble() * 20f, 0.2f + (float)r.NextDouble() * 4f, 2f + (float)r.NextDouble() * 20f);
                if (w.At(from) >= from.y) continue;
                var dir = UnitVector(r);
                bool hit = w.Raycast(from, dir, 12f, out float d, out _);
                float slow = 12f;
                for (float t = 0f; t < 12f; t += 0.004f)
                {
                    var p = from + dir * t;
                    if (p.y >= w.At(p)) continue;
                    slow = t;
                    break;
                }
                if (hit) hits++;
                // Grazing a corner for less than a step can escape the slow way, never the other way round
                Assert.LessOrEqual(d, slow + 0.01f);
                if (d < slow - 0.01f) Assert.Less(w.At(from + dir * (d + 0.002f)) - (from + dir * (d + 0.002f)).y, 4f);
            }
            Assert.Greater(hits, 500);
        }

        static Vector3 UnitVector(System.Random r)
        {
            float y = (float)r.NextDouble() * 2f - 1f, a = (float)r.NextDouble() * Mathf.PI * 2f, s = Mathf.Sqrt(1f - y * y);
            return new Vector3(Mathf.Cos(a) * s, y, Mathf.Sin(a) * s);
        }

        [Test]
        public void BodiesSlideButNeverEnterAWall()
        {
            var w = Random(3, 0.25f);
            var r = new System.Random(4);
            w[12, 12] = 0f;
            var p = new Vector3(12.5f, 0f, 12.5f);
            var dir = Vector3.right;
            float travelled = 0f;
            for (int i = 0; i < 20000; i++)
            {
                if (i % 40 == 0) dir = Quaternion.Euler(0f, (float)r.NextDouble() * 360f, 0f) * Vector3.forward;
                var next = w.Slide(p, dir * 0.12f, 0.35f, 0.3f);
                travelled += (next - p).magnitude;
                p = next;
                for (int z = -1; z <= 1; z++)
                    for (int x = -1; x <= 1; x++)
                    {
                        var c = Columns.CellOf(p) + new Vector2Int(x, z);
                        if (w[c] <= 0.3f) continue;
                        var gap = new Vector2(p.x - Mathf.Clamp(p.x, c.x, c.x + 1f), p.z - Mathf.Clamp(p.z, c.y, c.y + 1f));
                        Assert.Greater(gap.magnitude, 0.33f, $"step {i}");
                    }
            }
            Assert.Greater(travelled, 300f);
        }

        [Test]
        public void PathsAreShortestAndRespectWhatIsForbidden()
        {
            var w = new Columns(20, 20);
            for (int z = 0; z < 19; z++) w[10, z] = 3f;
            float Walk(Vector2Int a, Vector2Int b) => w[b] - w[a] > 0.4f ? float.PositiveInfinity : 0f;
            var path = w.Path(new Vector2Int(8, 0), new Vector2Int(12, 0), Walk);
            Assert.IsTrue(path.Contains(new Vector2Int(10, 19)), "round the end of the wall");
            Assert.AreEqual(new Vector2Int(12, 0), path[path.Count - 1]);
            w[10, 19] = 3f;
            Assert.IsNull(w.Path(new Vector2Int(8, 0), new Vector2Int(12, 0), Walk));
            var straight = w.Path(new Vector2Int(1, 1), new Vector2Int(7, 7), Walk);
            Assert.AreEqual(7, straight.Count, "diagonals over open ground");
        }

        [Test]
        public void GroundIsTheHighestColumnTheFootTouches()
        {
            var w = new Columns(8, 8);
            w[4, 4] = 1f;
            Assert.AreEqual(1f, w.Ground(new Vector3(3.8f, 1.1f, 4.5f), 0.3f, 0.3f));
            Assert.AreEqual(0f, w.Ground(new Vector3(3.5f, 1.1f, 4.5f), 0.3f, 0.3f));
            Assert.AreEqual(0f, w.Ground(new Vector3(3.8f, 0f, 4.5f), 0.3f, 0.3f), "a block too high to step on is not ground");
        }
    }
}
