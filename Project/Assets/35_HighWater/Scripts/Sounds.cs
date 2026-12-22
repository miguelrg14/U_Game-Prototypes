// Miguel Rodríguez Gallego
using UnityEngine;
using Prototypes.Shared;

namespace Prototypes.HighWater
{
    /// <summary> Wet boots, jars, a bell and rain </summary>
    public static class Sounds
    {
        static float Fade(float t, float time) => Synth.Fade(t, time);

        public static Synth Create(GameObject host)
        {
            var s = new Synth(host);
            s.Make("step", 0.09f, (t, n) => (Mathf.Sin(t * 620f) * 0.6f + n(900f)) * Fade(t, 0.018f));
            s.Make("splash", 0.22f, (t, n) => n(1500f + 3000f * t) * Fade(t, 0.06f) * 0.7f);
            s.Make("grab", 0.16f, (t, n) => (Mathf.Sin(t * 2900f) * 0.5f + n(3000f) * 0.4f) * Fade(t, 0.03f));
            s.Make("full", 0.2f, (t, n) => Mathf.Sin(t * 560f) * Fade(t, 0.06f) * 0.7f);
            s.Make("save", 0.5f, (t, n) => (Mathf.Sin(t * 1480f) + (t > 0.09f ? Mathf.Sin(t * 2217f) : 0f)) * Fade(t, 0.14f) * 0.35f);
            s.Make("bell", 0.7f, (t, n) => (Mathf.Sin(t * 5200f) + 0.6f * Mathf.Sin(t * 7430f)) * Fade(t, 0.18f) * 0.25f);
            s.Make("tick", 0.05f, (t, n) => Mathf.Sin(t * 9000f) * Fade(t, 0.008f) * 0.6f);
            s.Make("page", 0.3f, (t, n) => n(3500f) * Mathf.Sin(t / 0.3f * Mathf.PI) * 0.35f);
            s.Make("choose", 0.08f, (t, n) => Mathf.Sin(t * 3000f) * Fade(t, 0.02f) * 0.4f);
            s.Make("grief", 1.6f, (t, n) => (Mathf.Sin(t * 980f) + 0.7f * Mathf.Sin(t * 1165f)) * Fade(t, 0.6f) * 0.3f);
            s.Make("rescue", 2.4f, (t, n) => (Mathf.Sin(t * 1310f) + (t > 0.3f ? Mathf.Sin(t * 1650f) : 0f) + (t > 0.6f ? Mathf.Sin(t * 1963f) : 0f)) * Fade(t, 1f) * 0.25f);
            s.Loop(2f, t => 0.5f * Mathf.Sin(t * Mathf.PI * 2f * 41f) + 0.3f * Mathf.Sin(t * Mathf.PI * 2f * 63.5f + 2f * Mathf.Sin(t * Mathf.PI)));
            return s;
        }
    }
}
