// Miguel Rodríguez Gallego
using NUnit.Framework;
using UnityEngine;

namespace Prototypes.VoxelSandbox.Tests
{
    public class VoxelSandboxTests
    {
        const int G = World.Sea; // the top layer of the flat world

        [Test]
        public void LightFadesByOnePerStepAndStopsAtWalls()
        {
            var w = new World(1, true);
            // A sealed tunnel with a lamp at one end
            for (int x = 20; x <= 40; x++) w.Set(new Vector3Int(x, 5, 20), Block.Air);
            Assert.AreEqual(0, w.Sky(25, 5, 20));
            w.Set(new Vector3Int(20, 5, 20), Block.Lamp);
            for (int k = 1; k <= 14; k++) Assert.AreEqual(14 - k, w.Lamp(20 + k, 5, 20));
            Assert.AreEqual(15, w.Sky(50, G + 1, 50), "sunlight reaches the ground at full strength");
            w.Set(new Vector3Int(26, 5, 20), Block.Stone);
            Assert.AreEqual(0, w.Lamp(27, 5, 20));
            w.Set(new Vector3Int(20, 5, 20), Block.Air);
            Assert.AreEqual(0, w.Lamp(21, 5, 20), "no light is left behind when the lamp goes");
        }

        [Test]
        public void AThousandChangesKeepTheLightRight()
        {
            var w = new World(3);
            var r = new System.Random(5);
            var kinds = new[] { Block.Air, Block.Air, Block.Stone, Block.Lamp, Block.Glass, Block.Leaves, Block.Water };
            long visits = 0;
            for (int i = 0; i < 1000; i++)
            {
                // Close together, so that changes meet each other's light
                w.Set(new Vector3Int(40 + r.Next(14), 10 + r.Next(20), 40 + r.Next(14)), kinds[r.Next(kinds.Length)]);
                visits += w.LightVisits;
            }
            TestContext.WriteLine($"{visits / 1000} cells visited per change, of {World.Width * World.Width * World.Height}");
            Assert.IsTrue(w.LightIsRight());
        }

        [Test]
        public void JoinedFacesCoverTheSameAreaWithFarFewerQuads()
        {
            var w = new World(2);
            var joined = new Mesher();
            var single = new Mesher();
            int faces = 0, quads = 0;
            for (int x = 0; x < 6; x++)
                for (int y = 0; y < 3; y++)
                    for (int z = 0; z < 6; z++)
                    {
                        var s = new Vector3Int(x, y, z);
                        joined.Build(w, s);
                        single.Build(w, s, false);
                        Assert.AreEqual(single.Quads, single.Faces);
                        Assert.AreEqual(Area(single), Area(joined), 0.01f);
                        faces += single.Quads;
                        quads += joined.Quads;
                    }
            TestContext.WriteLine($"{faces} faces in {quads} quads");
            Assert.Less(quads, faces * 0.7f);
        }

        static float Area(Mesher m)
        {
            float sum = 0f;
            foreach (var t in new[] { m.Solid, m.Clear })
                for (int i = 0; i < t.Count; i += 3) sum += Vector3.Cross(m.Vertices[t[i + 1]] - m.Vertices[t[i]], m.Vertices[t[i + 2]] - m.Vertices[t[i]]).magnitude / 2f;
            return sum;
        }

        [Test]
        public void TrianglesFaceTheWayTheirNormalsSay()
        {
            var m = new Mesher();
            m.Build(new World(4), new Vector3Int(3, 1, 3));
            Assert.Greater(m.Quads, 20);
            for (int i = 0; i < m.Solid.Count; i += 3)
            {
                var n = Vector3.Cross(m.Vertices[m.Solid[i + 1]] - m.Vertices[m.Solid[i]], m.Vertices[m.Solid[i + 2]] - m.Vertices[m.Solid[i]]);
                Assert.Greater(Vector3.Dot(n.normalized, m.Normals[m.Solid[i]]), 0.99f);
            }
        }

        [Test]
        public void AFlatFloorIsOneQuad()
        {
            var m = new Mesher();
            m.Build(new World(1, true), new Vector3Int(2, 0, 2));
            Assert.AreEqual(256, m.Faces);
            Assert.AreEqual(1, m.Quads);
        }

        [Test]
        public void TheRayFindsTheBlockAndTheFaceItEntersBy()
        {
            var w = new World(1, true);
            Assert.IsTrue(w.Raycast(new Vector3(30.5f, G + 4f, 30.5f), Vector3.down, 6f, out var cell, out var normal));
            Assert.AreEqual(new Vector3Int(30, G, 30), cell);
            Assert.AreEqual(Vector3Int.up, normal);
            Assert.IsFalse(w.Raycast(new Vector3(30.5f, G + 4f, 30.5f), Vector3.down, 2f, out _, out _));
            w.Set(new Vector3Int(35, G + 2, 30), Block.Brick);
            Assert.IsTrue(w.Raycast(new Vector3(30.5f, G + 2.5f, 30.5f), Vector3.right, 8f, out cell, out normal));
            Assert.AreEqual(new Vector3Int(35, G + 2, 30), cell);
            Assert.AreEqual(Vector3Int.left, normal);
        }

        static void Walk(Walker p, float seconds, Vector3 wish, bool jump = false)
        {
            for (float t = 0f; t < seconds; t += 1f / 60f) p.Step(1f / 60f, wish, jump, false);
        }

        [Test]
        public void WalkersLandStopAtWallsAndClimbOneBlockByJumping()
        {
            var w = new World(1, true);
            var p = new Walker(w, new Vector3(30.5f, G + 12f, 30.5f));
            Walk(p, 2f, Vector3.zero);
            Assert.IsTrue(p.Grounded);
            Assert.AreEqual(G + 1f, p.Position.y, 0.01f);
            for (int z = 25; z < 36; z++)
            {
                w.Set(new Vector3Int(33, G + 1, z), Block.Stone);
                for (int y = 1; y <= 4; y++) w.Set(new Vector3Int(37, G + y, z), Block.Stone);
            }
            Walk(p, 1.5f, Vector3.right);
            Assert.AreEqual(33f - Walker.Half, p.Position.x, 0.01f);
            Walk(p, 2f, Vector3.right, true);
            Assert.AreEqual(37f - Walker.Half, p.Position.x, 0.01f, "over the low step, stopped by the wall behind");
        }

        [Test]
        public void FastFallsNeverGoThroughTheGround()
        {
            var w = new World(1, true);
            var p = new Walker(w, new Vector3(30.5f, G + 30f, 30.5f)) { Velocity = new Vector3(0f, -45f, 0f) };
            for (int i = 0; i < 20; i++)
            {
                p.Step(0.1f, Vector3.zero, false, false);
                Assert.GreaterOrEqual(p.Position.y, G + 0.99f);
            }
        }

        [Test]
        public void OnlyChangesAreSavedAndTheyComeBack()
        {
            var w = new World(6);
            Assert.AreEqual("6", w.Save());
            var plan = Builder.Cottage(w, Builder.Site(w));
            foreach (var (at, block) in plan) w.Set(at, block);
            var copy = World.Load(w.Save());
            Assert.AreEqual(w.Save(), copy.Save());
            foreach (var (at, _) in plan)
            {
                Assert.AreEqual(w.Get(at), copy.Get(at));
                Assert.AreEqual(w.Lamp(at.x, at.y, at.z), copy.Lamp(at.x, at.y, at.z));
            }
            Assert.IsNull(World.Load("nonsense"));
        }

        [Test]
        public void EveryIslandHasLandShoreTreesAndRoomForACottage()
        {
            for (int seed = 1; seed <= 6; seed++)
            {
                var w = new World(seed);
                var count = new int[16];
                for (int x = 0; x < World.Width; x++)
                    for (int y = 0; y < World.Height; y++)
                        for (int z = 0; z < World.Width; z++) count[(int)w.Get(x, y, z)]++;
                TestContext.WriteLine($"seed {seed}: grass {count[1]}, sand {count[4]}, logs {count[5]}");
                Assert.Greater(count[(int)Block.Grass], 700, $"seed {seed}");
                Assert.Greater(count[(int)Block.Sand], 300);
                Assert.Greater(count[(int)Block.Log], 40);
                Assert.AreEqual(Block.Water, w.Get(0, World.Sea, 0));
                var site = Builder.Site(w);
                var door = Builder.Lookout(w, site, out _);
                Assert.IsTrue(w.Get(door + Vector3Int.down) is Block.Grass or Block.Dirt or Block.Sand or Block.Stone or Block.Coal, "the player starts on the ground");
                Assert.AreEqual(Block.Air, w.Get(door));
                foreach (var (at, block) in Builder.Cottage(w, site)) w.Set(at, block);
                Assert.GreaterOrEqual(w.Lamp(site.x + 4, site.y + 1, site.z + 3), 7, "lit inside");
                Assert.AreEqual(Block.Glass, w.Get(site + new Vector3Int(2, 2, 0)));
                Assert.AreEqual(Block.Air, w.Get(site + new Vector3Int(Builder.Wide / 2, 1, 0)), "a way in");
            }
        }
    }
}
