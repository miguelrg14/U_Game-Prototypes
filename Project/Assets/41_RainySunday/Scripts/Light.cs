// Miguel Rodríguez Gallego
// The light of the flat: a small map of the floor says how much of the sky and of each room's lamp gets to every place,
// and another how far the nearest wall is, for the shadows of the candles.
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

namespace Prototypes.RainySunday
{
    public class LightMaps
    {
        const int Wide = 110, Deep = 90;
        const float Cell = 0.1f;
        public readonly Texture2D Sky, Near;
        readonly Flat flat; readonly float[] near = new float[Wide * Deep]; readonly Color[] light = new Color[Wide * Deep], far = new Color[Wide * Deep];
        readonly Stopwatch watch = new Stopwatch(); IEnumerator<bool> work; int version = -1;

        public LightMaps(Flat flat)
        {
            this.flat = flat;
            Texture2D Map(TextureFormat f) => new Texture2D(Wide, Deep, f, false, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
            Sky = Map(TextureFormat.RGBAHalf); Near = Map(TextureFormat.RHalf);
        }

        /// <summary> At most a few milliseconds a frame; the maps are swapped when ready </summary>
        public void Update(float budget = 8f)
        {
            if (flat.Version != version) { version = flat.Version; work = Bake(); }
            if (work == null) return;
            watch.Restart();
            while (watch.Elapsed.TotalMilliseconds < budget) if (!work.MoveNext()) { work = null; return; }
        }

        float Distance(Vector2 p)
        {
            int x = Mathf.Clamp((int)(p.x / Cell), 0, Wide - 1), z = Mathf.Clamp((int)(p.y / Cell), 0, Deep - 1);
            return near[z * Wide + x];
        }

        /// <summary> 1 with a clear way between the two, less when it grazes a wall </summary>
        float Clear(Vector2 from, Vector2 to)
        {
            var d = to - from; float l = d.magnitude; if (l < 0.05f) return 1f;
            d /= l; float seen = 1f;
            for (float t = 0.08f; t < l - 0.05f;)
            {
                float n = Distance(from + d * t);
                seen = Mathf.Min(seen, Mathf.Clamp01((n - 0.02f) * 12f));
                if (seen <= 0f) return 0f;
                t += Mathf.Max(0.07f, n);
            }
            return seen;
        }

        IEnumerator<bool> Bake()
        {
            var walls = new List<Slab>(flat.Walls);
            foreach (var o in flat.Openings) if (!o.Window && !o.Open) walls.Add(o.Shut);
            walls.Add(new Slab(0f, -0.06f, Flat.Wide, 0.06f, 3f)); walls.Add(new Slab(0f, Flat.Deep - 0.06f, Flat.Wide, Flat.Deep + 0.06f, 3f));
            var colors = new Color[Wide * Deep];
            for (int i = 0; i < near.Length; i++)
            {
                var p = new Vector2((i % Wide + 0.5f) * Cell, (i / Wide + 0.5f) * Cell); float best = 2f;
                foreach (var s in walls) best = Mathf.Min(best, (s.Closest(p) - p).magnitude);
                near[i] = best; colors[i] = new Color(best, 0f, 0f, 1f);
                if (i % 200 == 199) yield return true;
            }
            for (int i = 0; i < near.Length; i++)
            {
                var p = new Vector2((i % Wide + 0.5f) * Cell, (i / Wide + 0.5f) * Cell);
                float sky = 0f, lamp = 0f; var way = Vector2.zero;
                foreach (var o in flat.Openings)
                {
                    if (!o.Window) continue;
                    var along = new Vector2(o.Width / 3f, 0f);
                    for (int k = -1; k <= 1; k++)
                    {
                        var w = o.Mid + along * k + o.Normal * 0.16f; var d = p - w; float l = d.magnitude;
                        float cos = l > 0.05f ? Mathf.Max(0f, Vector2.Dot(d / l, o.Normal)) : 1f;
                        float v = o.Width * (o.High - o.Low) / 3f * (0.3f + 0.7f * cos) / (l * l + 0.8f);
                        if (v < 0.004f) continue;
                        v *= Clear(p, w); sky += v; way -= d.normalized * v;
                    }
                }
                var room = Models.Lamps[(int)flat.At(p)];
                for (int r = 0; r < Models.Lamps.Length; r++)
                {
                    var at = Models.Lamps[r]; float d = Vector2.Distance(p, at); if (d > 4.5f) continue;
                    lamp = Mathf.Max(lamp, Clear(p, at) / (1f + d * d * 0.16f));
                }
                way = sky > 0.001f ? way / sky : Vector2.zero;
                light[i] = new Color(Mathf.Min(1.5f, sky), lamp, way.x, way.y);
                if (i % 40 == 39) yield return true;
            }
            // Soften what the marching leaves
            for (int i = 0; i < light.Length; i++)
            {
                int x = i % Wide, z = i / Wide; var sum = light[i] * 2f; float n = 2f;
                void Add(int a, int b) { if (a >= 0 && b >= 0 && a < Wide && b < Deep && near[b * Wide + a] > 0.04f) { sum += light[b * Wide + a]; n++; } }
                Add(x - 1, z); Add(x + 1, z); Add(x, z - 1); Add(x, z + 1); Add(x - 2, z); Add(x + 2, z); Add(x, z - 2); Add(x, z + 2);
                far[i] = sum / n;
            }
            Near.SetPixels(colors); Near.Apply(false);
            Sky.SetPixels(far); Sky.Apply(false);
        }

        public void Dispose() { Object.Destroy(Sky); Object.Destroy(Near); }
    }
}
