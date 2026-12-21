// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Prototypes.VoxelSandbox
{
    /// <summary>
    ///     Turns a section of the world into quads. Only faces that can be seen are drawn, and neighbours that look the same
    ///     are joined into one. Each corner takes its shade and light from the four cells around it
    /// </summary>
    public sealed class Mesher
    {
        public readonly List<Vector3> Vertices = new List<Vector3>();
        public readonly List<Vector3> Normals = new List<Vector3>();
        public readonly List<Color32> Colors = new List<Color32>();
        public readonly List<Vector4> Lights = new List<Vector4>(); // shade, sky, lamp, glows by itself
        public readonly List<int> Solid = new List<int>(), Clear = new List<int>();
        public int Faces, Quads;

        /// <summary> A visible face: its block and its corners in the order (0,0), (1,0), (1,1), (0,1) of the slice's axes </summary>
        struct Face : IEquatable<Face>
        {
            public Block Block;
            public int A, B, C, D;
            public bool Equals(Face o) => Block == o.Block && A == o.A && B == o.B && C == o.C && D == o.D;
        }

        readonly Face[] slice = new Face[World.Section * World.Section];

        public void Build(World w, Vector3Int section, bool join = true)
        {
            Vertices.Clear();
            Normals.Clear();
            Colors.Clear();
            Lights.Clear();
            Solid.Clear();
            Clear.Clear();
            Faces = Quads = 0;
            const int S = World.Section;
            var origin = section * S;
            for (int axis = 0; axis < 3; axis++)
            {
                int u = (axis + 1) % 3, v = (axis + 2) % 3;
                for (int side = -1; side <= 1; side += 2)
                    for (int layer = 0; layer < S; layer++)
                    {
                        bool any = false;
                        for (int j = 0; j < S; j++)
                            for (int i = 0; i < S; i++)
                            {
                                var c = origin;
                                c[axis] += layer;
                                c[u] += i;
                                c[v] += j;
                                slice[j * S + i] = default;
                                var b = w.Get(c);
                                if (b == Block.Air) continue;
                                var front = c;
                                front[axis] += side;
                                if (front.y < 0) continue; // nobody sees the island from below
                                var f = w.Get(front);
                                if (Blocks.Hides(f) || f == b) continue;
                                slice[j * S + i] = new Face
                                {
                                    Block = b,
                                    A = Corner(w, front, u, v, -1, -1), B = Corner(w, front, u, v, 1, -1),
                                    C = Corner(w, front, u, v, 1, 1), D = Corner(w, front, u, v, -1, 1)
                                };
                                Faces++;
                                any = true;
                            }
                        if (any) Join(origin, axis, u, v, side, layer, join);
                    }
            }
        }

        /// <summary> Shade 0 to 3 from the blocks that crowd a corner, and the mean light of the open cells that meet there </summary>
        static int Corner(World w, Vector3Int front, int u, int v, int du, int dv)
        {
            Vector3Int a = front, b = front, c = front;
            a[u] += du;
            b[v] += dv;
            c[u] += du;
            c[v] += dv;
            bool wa = Blocks.Hides(w.Get(a)), wb = Blocks.Hides(w.Get(b)), wc = Blocks.Hides(w.Get(c));
            int shade = wa && wb ? 0 : 3 - (wa ? 1 : 0) - (wb ? 1 : 0) - (wc ? 1 : 0);
            int n = 1, sky = w.Sky(front.x, front.y, front.z), lamp = w.Lamp(front.x, front.y, front.z);
            void Add(Vector3Int p)
            {
                n++;
                sky += w.Sky(p.x, p.y, p.z);
                lamp += w.Lamp(p.x, p.y, p.z);
            }
            if (!wa) Add(a);
            if (!wb) Add(b);
            if (!wc && !(wa && wb)) Add(c);
            return shade | sky * 4 / n << 2 | lamp * 4 / n << 8; // light in quarters
        }

        void Join(Vector3Int origin, int axis, int u, int v, int side, int layer, bool join)
        {
            const int S = World.Section;
            for (int j = 0; j < S; j++)
                for (int i = 0; i < S;)
                {
                    var f = slice[j * S + i];
                    if (f.Block == Block.Air)
                    {
                        i++;
                        continue;
                    }
                    int wide = 1, tall = 1;
                    // A face can only stretch along an axis on which its light does not change
                    if (join && f.A == f.B && f.D == f.C)
                        while (i + wide < S && slice[j * S + i + wide].Equals(f)) wide++;
                    if (join && f.A == f.D && f.B == f.C)
                        for (; j + tall < S; tall++)
                        {
                            bool same = true;
                            for (int k = 0; k < wide && same; k++) same = slice[(j + tall) * S + i + k].Equals(f);
                            if (!same) break;
                        }
                    for (int y = 0; y < tall; y++)
                        for (int x = 0; x < wide; x++) slice[(j + y) * S + i + x] = default;
                    Quad(origin, axis, u, v, side, layer, i, j, wide, tall, f);
                    i += wide;
                }
        }

        void Quad(Vector3Int origin, int axis, int u, int v, int side, int layer, int i, int j, int wide, int tall, Face f)
        {
            Quads++;
            int first = Vertices.Count;
            var normal = Vector3.zero;
            normal[axis] = side;
            var color = Tint(f.Block, axis == 1 ? side : 0);
            for (int k = 0; k < 4; k++)
            {
                Vector3 p = origin;
                p[axis] += layer + (side > 0 ? 1 : 0);
                p[u] += i + (k == 1 || k == 2 ? wide : 0);
                p[v] += j + (k >= 2 ? tall : 0);
                // The sea sits a little below the shore
                if (f.Block == Block.Water && axis == 1 && side > 0) p.y -= 0.14f;
                int light = k == 0 ? f.A : k == 1 ? f.B : k == 2 ? f.C : f.D;
                Vertices.Add(p);
                Normals.Add(normal);
                Colors.Add(color);
                Lights.Add(new Vector4((light & 3) / 3f, (light >> 2 & 63) / 60f, (light >> 8 & 63) / 60f, f.Block == Block.Lamp ? 1f : 0f));
            }
            var to = Blocks.SeeThrough(f.Block) ? Clear : Solid;
            // Cut along the diagonal that keeps the shade of the corners even
            int turn = (f.A & 3) + (f.C & 3) >= (f.B & 3) + (f.D & 3) ? 0 : 1;
            int a = first + turn, b = first + 1 + turn, c = first + (2 + turn) % 4, d = first + (3 + turn) % 4;
            if (side < 0) (b, d) = (d, b);
            to.Add(a);
            to.Add(b);
            to.Add(c);
            to.Add(a);
            to.Add(c);
            to.Add(d);
        }

        /// <summary> The colour of a block seen from above (1), the side (0) or below (-1) </summary>
        public static Color32 Tint(Block b, int up)
        {
            switch (b)
            {
                case Block.Grass: return up > 0 ? new Color32(106, 170, 74, 255) : up < 0 ? new Color32(134, 96, 67, 255) : new Color32(122, 128, 70, 255);
                case Block.Dirt: return new Color32(134, 96, 67, 255);
                case Block.Stone: return new Color32(136, 138, 145, 255);
                case Block.Sand: return new Color32(222, 208, 154, 255);
                case Block.Log: return up != 0 ? new Color32(176, 140, 88, 255) : new Color32(98, 74, 46, 255);
                case Block.Leaves: return new Color32(62, 126, 54, 255);
                case Block.Planks: return new Color32(184, 142, 86, 255);
                case Block.Brick: return new Color32(168, 82, 66, 255);
                case Block.Glass: return new Color32(190, 225, 240, 70);
                case Block.Lamp: return new Color32(255, 226, 150, 255);
                case Block.Coal: return new Color32(82, 84, 92, 255);
                case Block.Water: return new Color32(52, 118, 200, 165);
                default: return new Color32(255, 0, 255, 255);
            }
        }
    }
}
