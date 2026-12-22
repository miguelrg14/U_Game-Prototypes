// Miguel Rodríguez Gallego
using UnityEngine;
using Prototypes.Shared;

namespace Prototypes.FiveFirsts
{
    /// <summary> Bites, steps, and a phrase for each first </summary>
    public static class Sounds
    {
        static float Fade(float t, float time) => Synth.Fade(t, time);

        public static Synth Create(GameObject host)
        {
            var s = new Synth(host);
            s.Make("step", 0.07f, (t, n) => n(380f) * Fade(t, 0.02f));
            s.Make("eat", 0.16f, (t, n) => n(1500f + 900f * Mathf.Sin(t * 90f)) * Fade(t, 0.05f) * 0.7f);
            s.Make("bite", 0.2f, (t, n) => (n(700f) + Mathf.Sin(t * 420f)) * Fade(t, 0.06f) * 0.6f);
            s.Make("splash", 0.4f, (t, n) => n(1200f - 1500f * t) * Fade(t, 0.14f) * 0.5f);
            s.Make("fall", 0.7f, (t, n) => Mathf.Sin(t * (1100f - 900f * t)) * Fade(t, 0.3f) * 0.5f);
            s.Make("change", 0.35f, (t, n) => Mathf.Sin(t * (900f + 2600f * t)) * Fade(t, 0.14f) * 0.35f);
            s.Make("first", 2.2f, (t, n) => (Mathf.Sin(t * 1319f) + (t > 0.16f ? Mathf.Sin(t * 1661f) : 0f) + (t > 0.32f ? Mathf.Sin(t * 1976f) : 0f) + (t > 0.55f ? Mathf.Sin(t * 2637f) : 0f)) * Fade(t, 0.8f) * 0.2f);
            return s;
        }
    }
}
