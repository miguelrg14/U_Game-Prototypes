// Miguel Rodríguez Gallego
using UnityEngine;
using Prototypes.Shared;

namespace Prototypes.KeepTheLight
{
    /// <summary> Waves on the shore and everything that is fired at what comes out of them </summary>
    public static class Sounds
    {
        static float Fade(float t, float time) => Synth.Fade(t, time);

        public static Synth Create(GameObject host)
        {
            var s = new Synth(host);
            s.Make("harpoon", 0.12f, (t, n) => n(2600f) * Fade(t, 0.02f) * 0.7f + Mathf.Sin(t * (1500f - 5000f * t)) * Fade(t, 0.03f) * 0.4f);
            s.Make("mortar", 0.35f, (t, n) => Mathf.Sin(t * (700f - 900f * t)) * Fade(t, 0.09f) + n(500f) * Fade(t, 0.05f));
            s.Make("burst", 0.7f, (t, n) => n(900f) * Fade(t, 0.14f) * 1.3f + Mathf.Sin(t * (330f - 200f * t)) * Fade(t, 0.16f));
            s.Make("coil", 0.25f, (t, n) => n(6000f) * Fade(t, 0.05f) * (0.5f + 0.5f * Mathf.Sin(t * 700f)) + (Mathf.Repeat(t * 120f, 1f) - 0.5f) * Fade(t, 0.07f) * 0.6f);
            s.Make("dies", 0.22f, (t, n) => Mathf.Sin(t * (900f - 2200f * t)) * Fade(t, 0.07f) * 0.6f + n(1400f) * Fade(t, 0.04f) * 0.5f);
            s.Make("build", 0.3f, (t, n) => n(1100f) * Fade(t, 0.03f) + Mathf.Sin(t * 620f) * Fade(t, 0.07f) * 0.7f);
            s.Make("upgrade", 0.6f, (t, n) => (Mathf.Sin(t * 2765f) * Fade(t, 0.12f) + (t > 0.12f ? Mathf.Sin(t * 4144f) * Fade(t - 0.12f, 0.2f) : 0f)) * 0.5f);
            s.Make("sell", 0.35f, (t, n) => Mathf.Sin(t * (1900f - 2200f * t)) * Fade(t, 0.12f) * 0.5f);
            s.Make("wave", 1.6f, (t, n) => (Mathf.Sin(t * 586f) + 0.6f * Mathf.Sin(t * 879f) + 0.3f * Mathf.Sin(t * 1172f)) * 0.4f * Mathf.Clamp01(t * 12f) * Fade(t, 0.6f));
            s.Make("bite", 0.6f, (t, n) => Mathf.Sin(t * (420f - 260f * t)) * Fade(t, 0.16f) + n(700f) * Fade(t, 0.06f));
            s.Make("clear", 0.9f, (t, n) => (Mathf.Sin(t * 2073f) + (t > 0.15f ? Mathf.Sin(t * 2611f) : 0f) + (t > 0.3f ? Mathf.Sin(t * 3106f) : 0f)) * 0.25f * Fade(t, 0.4f));
            s.Make("dark", 2f, (t, n) => Mathf.Sin(t * (700f - 260f * t)) * Fade(t, 0.8f) * 0.7f);
            s.Make("dawn", 3f, (t, n) => (Mathf.Sin(t * 1382f) + Mathf.Sin(t * 1741f) + Mathf.Sin(t * 2073f) + Mathf.Sin(t * 2765f)) * 0.18f * Mathf.Sin(t / 3f * Mathf.PI));
            s.Loop(8f, t =>
            {
                // The swell: many close tones that come and go together are heard as noise
                float a = 2f * Mathf.PI * t, sum = 0f;
                for (int k = 0; k < 9; k++) sum += Mathf.Sin(a * (90 + 37 * k) + 5f * Mathf.Sin(a * (0.5f + 0.125f * k)) + k * k);
                return sum * 0.025f * (0.55f + 0.45f * Mathf.Sin(a * 0.25f));
            });
            return s;
        }
    }
}
