// Miguel Rodríguez Gallego
using UnityEngine;
using Prototypes.Shared;

namespace Prototypes.HomeMade
{
    public static class Sounds
    {
        public static Synth Create(GameObject host)
        {
            var s = new Synth(host); float Sin(float f, float t) => Mathf.Sin(t * Mathf.PI * 2f * f);
            s.Make("put", 0.22f, (t, n) => (Sin(150f - 180f * t, t) * 0.7f + n(900f) * 0.25f) * Synth.Fade(t, 0.045f));
            s.Make("wall", 0.35f, (t, n) => { float k = t % 0.11f; return (n(1800f) * 0.4f + Sin(320f, t) * 0.35f) * Synth.Fade(k, 0.018f); });
            s.Make("take", 0.12f, (t, n) => Sin(420f + 900f * t, t) * 0.35f * Synth.Fade(t, 0.05f));
            s.Make("sell", 0.4f, (t, n) => (Sin(1320f, t) + Sin(t > 0.09f ? 1760f : 1320f, t)) * 0.22f * Synth.Fade(t, 0.12f));
            s.Make("no", 0.2f, (t, n) => (Sin(130f, t) + 0.5f * Sin(195f, t)) * 0.4f * Synth.Fade(t, 0.09f));
            s.Make("better", 0.7f, (t, n) => { float o = 0f; for (int i = 0; i < 3; i++) { float u = t - i * 0.09f; if (u > 0f) o += Sin(523.25f * (i == 0 ? 1f : i == 1 ? 1.26f : 1.5f), u) * 0.24f * Synth.Fade(u, 0.18f); } return o; });
            return s;
        }
    }
}
