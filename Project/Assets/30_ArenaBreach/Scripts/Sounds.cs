// Miguel Rodríguez Gallego
using UnityEngine;
using Prototypes.Shared;

namespace Prototypes.ArenaBreach
{
    /// <summary> Every sound of the fight </summary>
    public static class Sounds
    {
        static float Fade(float t, float time) => Synth.Fade(t, time);

        public static Synth Create(GameObject host)
        {
            var s = new Synth(host);
            s.Make("gun0", 0.22f, (t, n) => n(2600f) * Fade(t, 0.022f) + Mathf.Sin(t * (900f - 2200f * t)) * Fade(t, 0.035f) * 0.7f);
            s.Make("gun1", 0.5f, (t, n) => n(1300f) * Fade(t, 0.07f) * 1.4f + Mathf.Sin(t * (520f - 500f * t)) * Fade(t, 0.09f));
            s.Make("gun2", 0.7f, (t, n) => Mathf.Sin(t * (5200f - 5600f * t)) * Fade(t, 0.12f) * 0.6f + n(3500f) * Fade(t, 0.05f) + Mathf.Sin(t * 260f) * Fade(t, 0.14f) * 0.7f);
            s.Make("robot", 0.2f, (t, n) => (Mathf.Repeat(t * (640f - 1900f * t), 1f) - 0.5f) * Fade(t, 0.05f) + n(1500f) * Fade(t, 0.02f) * 0.5f);
            s.Make("hit", 0.07f, (t, n) => Mathf.Sin(t * 9400f) * Fade(t, 0.016f) * 0.8f);
            s.Make("head", 0.16f, (t, n) => (Mathf.Sin(t * 12600f) + Mathf.Sin(t * 16800f) * 0.6f) * Fade(t, 0.035f) * 0.6f);
            s.Make("kill", 0.4f, (t, n) => n(700f) * Fade(t, 0.09f) + (Mathf.Sin(t * 5000f) + Mathf.Sin(t * 7500f)) * Fade(t, 0.06f) * 0.4f);
            s.Make("hurt", 0.25f, (t, n) => n(350f) * Fade(t, 0.05f) * 1.4f + Mathf.Sin(t * 380f) * Fade(t, 0.06f));
            s.Make("whiz", 0.18f, (t, n) => n(3000f) * Mathf.Sin(t / 0.18f * Mathf.PI) * 0.6f);
            s.Make("reload", 0.6f, (t, n) => n(4000f) * (Fade(t, 0.012f) + (t > 0.25f ? Fade(t - 0.25f, 0.01f) : 0f) + (t > 0.5f ? Fade(t - 0.5f, 0.016f) * 1.3f : 0f)));
            s.Make("step", 0.12f, (t, n) => n(500f) * Fade(t, 0.025f));
            s.Make("slide", 0.5f, (t, n) => n(1100f) * Mathf.Sin(t / 0.5f * Mathf.PI) * 0.4f);
            s.Make("wave", 1.2f, (t, n) => (Mathf.Repeat(t * 220f, 1f) - 0.5f) * (Mathf.Repeat(t, 0.4f) < 0.25f ? 0.5f : 0f));
            s.Make("repair", 0.4f, (t, n) => Mathf.Sin(t * (t > 0.12f ? 5600f : 3700f)) * Fade(t, 0.14f) * 0.4f);
            return s;
        }
    }
}
