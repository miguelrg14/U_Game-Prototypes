// Miguel Rodríguez Gallego
using UnityEngine;
using Prototypes.Shared;

namespace Prototypes.LateCheckout
{
    /// <summary> Slippers on carpet, drawers, and a hotel bell </summary>
    public static class Sounds
    {
        static float Fade(float t, float time) => Synth.Fade(t, time);

        public static Synth Create(GameObject host)
        {
            var s = new Synth(host);
            s.Make("step", 0.08f, (t, n) => n(500f) * Fade(t, 0.02f) * 1.2f);
            s.Make("open", 0.3f, (t, n) => n(900f + 1800f * t) * Mathf.Sin(t / 0.3f * Mathf.PI) * 0.5f);
            s.Make("item", 0.3f, (t, n) => (Mathf.Sin(t * 3300f) + (t > 0.07f ? Mathf.Sin(t * 4400f) : 0f)) * Fade(t, 0.08f) * 0.35f);
            s.Make("no", 0.2f, (t, n) => Mathf.Sin(t * 520f) * Fade(t, 0.06f) * 0.6f);
            s.Make("scrape", 0.14f, (t, n) => n(2600f) * Mathf.Sin(t / 0.14f * Mathf.PI) * 0.45f);
            s.Make("bell", 1.4f, (t, n) => (Mathf.Sin(t * 5530f) + 0.6f * Mathf.Sin(t * 8310f) + 0.3f * Mathf.Sin(t * 2765f)) * Fade(t, 0.4f) * 0.2f);
            s.Make("seen", 0.6f, (t, n) => (Mathf.Repeat(t * 311f, 1f) - 0.5f + Mathf.Repeat(t * 440f, 1f) - 0.5f) * Fade(t, 0.22f) * 0.5f);
            s.Make("caught", 1.1f, (t, n) => Mathf.Sin(t * (760f - 380f * t)) * Fade(t, 0.4f) * 0.6f);
            s.Make("make", 0.5f, (t, n) => (Mathf.Sin(t * 1960f) + (t > 0.1f ? Mathf.Sin(t * 2470f) : 0f) + (t > 0.2f ? Mathf.Sin(t * 2940f) : 0f)) * Fade(t, 0.16f) * 0.3f);
            s.Make("out", 2.6f, (t, n) => (Mathf.Sin(t * 1310f) + (t > 0.25f ? Mathf.Sin(t * 1650f) : 0f) + (t > 0.5f ? Mathf.Sin(t * 1963f) : 0f) + (t > 0.75f ? Mathf.Sin(t * 2620f) : 0f)) * Fade(t, 1f) * 0.2f);
            return s;
        }
    }
}
