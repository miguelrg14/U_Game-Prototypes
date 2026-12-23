// Miguel Rodríguez Gallego
using UnityEngine;
using Prototypes.Shared;

namespace Prototypes.LightCargo
{
    /// <summary> Wood on wood, coins, the ship's bell and thunder </summary>
    public static class Sounds
    {
        static float Fade(float t, float time) => Synth.Fade(t, time);

        public static Synth Create(GameObject host)
        {
            var s = new Synth(host);
            s.Make("take", 0.09f, (t, n) => (n(900f) * 0.5f + Mathf.Sin(t * 1500f) * 0.5f) * Fade(t, 0.025f) * 0.6f);
            s.Make("put", 0.16f, (t, n) => (n(420f) * 0.7f + Mathf.Sin(t * 620f) * 0.6f) * Fade(t, 0.04f) * 0.8f);
            s.Make("no", 0.22f, (t, n) => Mathf.Sign(Mathf.Sin(t * 800f)) * Fade(t, 0.08f) * 0.15f);
            s.Make("coins", 0.6f, (t, n) => (Mathf.Sin(t * 8300f) + (t > 0.07f ? Mathf.Sin(t * 9900f) : 0f) + (t > 0.13f ? Mathf.Sin(t * 11200f) : 0f)) * Fade(t, 0.16f) * 0.16f);
            s.Make("leave", 1.6f, (t, n) => (Mathf.Sin(t * 3290f) + 0.5f * Mathf.Sin(t * 6580f) + 0.3f * Mathf.Sin(t * 9100f)) * Fade(t, 0.5f) * 0.2f);
            s.Make("thunder", 2.4f, (t, n) => n(160f + 200f * Fade(t, 0.2f)) * Mathf.Min(1f, t * 14f) * Fade(t, 0.8f) * 1.1f);
            s.Make("end", 2.4f, (t, n) => (Mathf.Sin(t * 2093f) + (t > 0.18f ? Mathf.Sin(t * 2637f) : 0f) + (t > 0.36f ? Mathf.Sin(t * 3136f) : 0f) + (t > 0.6f ? Mathf.Sin(t * 4186f) : 0f)) * Fade(t, 0.9f) * 0.15f);
            return s;
        }
    }
}
