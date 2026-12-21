// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Prototypes.Shared
{
    /// <summary>
    ///     Draws a world of columns and the boxes that move in it. The shader gets the heights as a texture and walks through
    ///     them towards each light, so shadows are exact, follow doors and crates as they move, and need no shadow maps
    /// </summary>
    public sealed class ColumnsView : IDisposable
    {
        public const int MaxLamps = 8, MaxBodies = 12;
        public enum Pattern { None, Bricks, Slabs, Planks }

        public readonly Material Material;
        /// <summary> Position and reach; colour. Filled by the demo each frame, nearest lamps first if there are many </summary>
        public readonly Vector4[] LampPlace = new Vector4[MaxLamps], LampColor = new Vector4[MaxLamps];
        readonly Vector4[] bodies = new Vector4[MaxBodies];
        public int Lamps;
        int bodyCount;

        readonly Mesh still = New(), moving = New();
        readonly List<Vector3> vertices = new List<Vector3>(), normals = new List<Vector3>();
        readonly List<Color32> colors = new List<Color32>();
        readonly List<Vector4> extra = new List<Vector4>(); // open to the sky, glow, pattern
        readonly List<int> triangles = new List<int>();
        Texture2D heights;
        float[] texels;
        int version = -1;

        static Mesh New() => new Mesh { hideFlags = HideFlags.HideAndDontSave, indexFormat = IndexFormat.UInt32 };

        public ColumnsView()
        {
            Material = new Material(Resources.Load<Shader>("Prototypes-Columns")) { hideFlags = HideFlags.HideAndDontSave };
            Sun(new Vector3(0.5f, 0.75f, -0.35f), new Color(1f, 0.94f, 0.82f), new Color(0.42f, 0.5f, 0.62f));
            Fog(new Color(0.5f, 0.6f, 0.75f), 40f, 120f);
            Torch(Vector3.zero, Vector3.forward, Color.black, 1f, 20f);
        }

        /// <summary> <paramref name="towards"/> points at the sun; black light and any ambient make a night </summary>
        public void Sun(Vector3 towards, Color light, Color ambient)
        {
            Material.SetVector("_SunDirection", towards.normalized);
            Material.SetColor("_SunColor", light);
            Material.SetColor("_Ambient", ambient);
        }

        public void Fog(Color color, float from, float to)
        {
            Material.SetColor("_Fog", color);
            Material.SetVector("_FogRange", new Vector4(from, to));
        }

        /// <summary> A cone of light with its own shadows; black turns it off </summary>
        public void Torch(Vector3 at, Vector3 dir, Color color, float halfAngle, float reach)
        {
            Material.SetVector("_TorchPlace", new Vector4(at.x, at.y, at.z, reach));
            Material.SetVector("_TorchDirection", new Vector4(dir.x, dir.y, dir.z, Mathf.Cos(halfAngle * Mathf.Deg2Rad)));
            Material.SetColor("_TorchColor", color);
        }

        public void AddLamp(Vector3 at, float reach, Color color)
        {
            if (Lamps >= MaxLamps) return;
            LampPlace[Lamps] = new Vector4(at.x, at.y, at.z, reach);
            LampColor[Lamps++] = color;
        }

        /// <summary> Darkens the ground under someone's feet </summary>
        public void AddBody(Vector3 feet, float radius)
        {
            if (bodyCount < MaxBodies) bodies[bodyCount++] = new Vector4(feet.x, feet.y, feet.z, radius);
        }

        // ───────────────────────────── The columns ─────────────────────────────

        /// <summary> Builds the still part. <paramref name="look"/> gives a cell's colour and pattern on top (true) or at the sides </summary>
        public void Build(int width, int depth, Func<int, int, float> height, Func<int, int, bool, (Color32 color, Pattern pattern)> look)
        {
            Begin();
            float H(int x, int z) => x < 0 || z < 0 || x >= width || z >= depth ? 0f : height(x, z);
            for (int z = 0; z < depth; z++)
                for (int x = 0; x < width; x++)
                {
                    float h = H(x, z);
                    var (top, topPattern) = look(x, z, true);
                    // Corners go dark next to higher ground
                    float Open(int dx, int dz)
                    {
                        float a = Mathf.Clamp01(H(x + dx, z) - h), b = Mathf.Clamp01(H(x, z + dz) - h), c = Mathf.Clamp01(H(x + dx, z + dz) - h);
                        return 1f - 0.2f * (a + b + Mathf.Max(c, a * b));
                    }
                    Quad(new Vector3(x, h, z), new Vector3(x, h, z + 1), new Vector3(x + 1, h, z + 1), new Vector3(x + 1, h, z), Vector3.up, top, topPattern,
                         Open(-1, -1), Open(-1, 1), Open(1, 1), Open(1, -1));
                    var (side, sidePattern) = look(x, z, false);
                    void Side(int dx, int dz, Vector3 a, Vector3 b)
                    {
                        float low = H(x + dx, z + dz);
                        if (low >= h) return;
                        var n = new Vector3(dx, 0f, dz);
                        // A dark strip along the foot, then the rest
                        float bend = Mathf.Min(h, low + 0.8f);
                        Vector3 At(Vector3 p, float y) => new Vector3(p.x, y, p.z);
                        Quad(At(a, low), At(a, bend), At(b, bend), At(b, low), n, side, sidePattern, 0.55f, 0.95f, 0.95f, 0.55f);
                        if (bend < h) Quad(At(a, bend), At(a, h), At(b, h), At(b, bend), n, side, sidePattern, 0.95f, 1f, 1f, 0.95f);
                    }
                    Side(1, 0, new Vector3(x + 1, 0, z), new Vector3(x + 1, 0, z + 1));
                    Side(-1, 0, new Vector3(x, 0, z + 1), new Vector3(x, 0, z));
                    Side(0, 1, new Vector3(x + 1, 0, z + 1), new Vector3(x, 0, z + 1));
                    Side(0, -1, new Vector3(x, 0, z), new Vector3(x + 1, 0, z));
                }
            End(still);
        }

        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n, Color32 color, Pattern pattern, float oa, float ob, float oc, float od, float glow = 0f)
        {
            int i = vertices.Count;
            vertices.Add(a);
            vertices.Add(b);
            vertices.Add(c);
            vertices.Add(d);
            extra.Add(new Vector4(oa, glow, (int)pattern));
            extra.Add(new Vector4(ob, glow, (int)pattern));
            extra.Add(new Vector4(oc, glow, (int)pattern));
            extra.Add(new Vector4(od, glow, (int)pattern));
            for (int k = 0; k < 4; k++)
            {
                normals.Add(n);
                colors.Add(color);
            }
            int turn = oa + oc >= ob + od ? 0 : 1;
            triangles.Add(i + turn);
            triangles.Add(i + 1 + turn);
            triangles.Add(i + (2 + turn) % 4);
            triangles.Add(i + turn);
            triangles.Add(i + (2 + turn) % 4);
            triangles.Add(i + (3 + turn) % 4);
        }

        // ───────────────────────────── Boxes ─────────────────────────────

        /// <summary> Starts the boxes of this frame </summary>
        public void Begin()
        {
            vertices.Clear();
            normals.Clear();
            colors.Clear();
            extra.Clear();
            triangles.Clear();
        }

        void End(Mesh m)
        {
            m.Clear();
            m.SetVertices(vertices);
            m.SetNormals(normals);
            m.SetColors(colors);
            m.SetUVs(0, extra);
            m.SetTriangles(triangles, 0);
        }

        static readonly Vector3[] Faces = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };

        /// <summary> A box centred at the origin of <paramref name="frame"/>; the matrix may turn and move but not scale </summary>
        public void Box(Matrix4x4 frame, Vector3 centre, Vector3 size, Color32 color, float glow = 0f, Pattern pattern = Pattern.None)
        {
            for (int f = 0; f < 6; f++)
            {
                var n = Faces[f];
                Vector3 u = f < 2 ? Vector3.up : Vector3.right, v = Vector3.Cross(u, n);
                Vector3 P(float a, float b) => frame.MultiplyPoint3x4(centre + Vector3.Scale(size * 0.5f, n + u * a + v * b));
                Quad(P(-1, -1), P(-1, 1), P(1, 1), P(1, -1), frame.MultiplyVector(n), color, pattern, 1f, 1f, 1f, 1f, glow);
            }
        }

        public void Box(Vector3 centre, Vector3 size, Color32 color, float glow = 0f, Pattern pattern = Pattern.None) => Box(Matrix4x4.identity, centre, size, color, glow, pattern);

        /// <summary> Sends this frame's lamps, heights and meshes to be drawn </summary>
        public void Render(Columns world)
        {
            if (heights == null || heights.width != world.Width || heights.height != world.Depth)
            {
                if (heights != null) UnityEngine.Object.Destroy(heights);
                heights = new Texture2D(world.Width, world.Depth, TextureFormat.RFloat, false, true) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
                texels = new float[world.Width * world.Depth];
                version = -1;
            }
            if (version != world.Version)
            {
                version = world.Version;
                float top = 0f;
                for (int z = 0; z < world.Depth; z++)
                    for (int x = 0; x < world.Width; x++) top = Mathf.Max(top, texels[z * world.Width + x] = world[x, z]);
                heights.SetPixelData(texels, 0);
                heights.Apply(false);
                Material.SetTexture("_Heights", heights);
                Material.SetVector("_World", new Vector4(world.Width, world.Depth, top));
            }
            End(moving);
            Material.SetInt("_Lamps", Lamps);
            Material.SetInt("_Bodies", bodyCount);
            Material.SetVectorArray("_Body", bodies);
            Material.SetVectorArray("_LampPlace", LampPlace);
            Material.SetVectorArray("_LampColor", LampColor);
            var everywhere = new RenderParams(Material) { worldBounds = new Bounds(new Vector3(world.Width / 2f, 0f, world.Depth / 2f), new Vector3(world.Width * 2f, 100f, world.Depth * 2f)) };
            Graphics.RenderMesh(everywhere, still, 0, Matrix4x4.identity);
            if (triangles.Count > 0) Graphics.RenderMesh(everywhere, moving, 0, Matrix4x4.identity);
            Lamps = bodyCount = 0;
        }

        public void Dispose()
        {
            UnityEngine.Object.Destroy(still);
            UnityEngine.Object.Destroy(moving);
            UnityEngine.Object.Destroy(Material);
            if (heights != null) UnityEngine.Object.Destroy(heights);
        }
    }
}
