// Miguel Rodríguez Gallego
using UnityEngine;
using Prototypes.Shared;

namespace Prototypes.PolarWatch
{
    /// <summary> The wind, the generator and whatever scratches at the hatches </summary>
    public static class Sounds
    {
        static float Fade(float t, float time) => Synth.Fade(t, time);

        public static Synth Create(GameObject host)
        {
            var s = new Synth(host);
            s.Make("shut", 0.8f, (t, n) => Mathf.Sin(t * (420f - 300f * t)) * Fade(t, 0.12f) + n(700f) * Fade(t, 0.05f) * 1.5f + Mathf.Sin(t * 1900f) * Fade(t, 0.2f) * 0.15f);
            s.Make("open", 0.5f, (t, n) => n(1500f) * Mathf.Sin(t / 0.5f * Mathf.PI) * 0.35f);
            s.Make("scratch", 1.5f, (t, n) =>
            {
                float sum = 0f;
                foreach (float at in new[] { 0f, 0.28f, 0.5f, 0.95f, 1.12f })
                    if (t >= at && t < at + 0.24f) sum += n(3200f) * Mathf.Sin((t - at) / 0.24f * Mathf.PI) * (0.6f + 0.4f * Mathf.Sin(t * 900f));
                return sum * 0.8f;
            });
            s.Make("click", 0.05f, (t, n) => n(4000f) * Fade(t, 0.008f));
            s.Make("static", 0.3f, (t, n) => n(7000f) * 0.35f * Fade(t, 0.12f));
            s.Make("speaker", 1.2f, (t, n) => (Mathf.Repeat(t * (170f + 40f * Mathf.Sin(t * 17f)), 1f) - 0.5f) * 0.6f * Mathf.Max(0f, Mathf.Sin(t * 14f)) + n(2600f) * 0.08f);
            s.Make("smash", 0.8f, (t, n) => (n(6500f) + Mathf.Sin(t * 16500f) * 0.4f + Mathf.Sin(t * 23100f) * 0.3f) * Fade(t, 0.13f));
            s.Make("trip", 1.4f, (t, n) => Mathf.Sin(t * (520f - 340f * t)) * Fade(t, 0.5f) * 0.7f + n(900f) * Fade(t, 0.06f));
            s.Make("back", 1.1f, (t, n) => Mathf.Sin(t * (200f + 260f * Mathf.Min(1f, t))) * 0.4f * Mathf.Sin(t / 1.1f * Mathf.PI));
            s.Make("leaves", 0.9f, (t, n) => n(240f) * Mathf.Sin(t / 0.9f * Mathf.PI) * (0.5f + 0.5f * Mathf.Sin(t * 26f)));
            s.Make("taken", 1.7f, (t, n) => (n(1200f) + (Mathf.Repeat(t * (260f - 90f * t), 1f) - 0.5f) + Mathf.Sin(t * 5200f) * 0.3f) * Fade(t, 0.5f));
            s.Make("dawn", 3f, (t, n) =>
            {
                float sum = 0f;
                foreach (float f in new[] { 220f, 277.2f, 329.6f, 440f }) sum += Mathf.Sin(t * f * 6.2832f);
                return sum * 0.18f * Mathf.Sin(t / 3f * Mathf.PI);
            });
            // Wind over the roof, with the generator under it
            s.Loop(8f, t =>
            {
                float a = 2f * Mathf.PI * t;
                float wind = Mathf.Sin(a * 211f + 3f * Mathf.Sin(a * 0.25f)) * (1f + Mathf.Sin(a * 0.375f)) + Mathf.Sin(a * 263f + 4f * Mathf.Sin(a * 0.5f)) * (1f - Mathf.Sin(a * 0.25f));
                return wind * 0.05f + (Mathf.Sin(a * 50f) + 0.5f * Mathf.Sin(a * 100f) + 0.25f * Mathf.Sin(a * 150f)) * 0.16f;
            });
            return s;
        }
    }
}
