// Miguel Rodríguez Gallego
using UnityEngine;
using Prototypes.Shared;

namespace Prototypes.NightShift
{
    /// <summary> Every sound of the night </summary>
    public static class Sounds
    {
        static float Fade(float t, float time) => Synth.Fade(t, time);

        public static Synth Create(GameObject host)
        {
            var s = new Synth(host);
            s.Make("step", 0.16f, (t, n) => n(420f) * Fade(t, 0.03f) + Mathf.Sin(t * 420f) * Fade(t, 0.02f) * 0.5f);
            s.Make("sneak", 0.2f, (t, n) => n(900f) * Mathf.Sin(t / 0.2f * Mathf.PI) * 0.25f);
            s.Make("run", 0.18f, (t, n) => n(700f) * Fade(t, 0.035f) * 1.3f + Mathf.Sin(t * 500f) * Fade(t, 0.03f) * 0.7f);
            s.Make("thud", 0.5f, (t, n) => Mathf.Sin(t * (330f - 280f * t)) * Fade(t, 0.09f) + n(160f) * Fade(t, 0.12f) * 1.4f);
            s.Make("can", 0.9f, (t, n) =>
            {
                float sum = 0f;
                foreach (float hit in new[] { 0f, 0.16f, 0.27f, 0.35f, 0.41f, 0.45f })
                    if (t >= hit) sum += (Mathf.Sin((t - hit) * 13200f) + Mathf.Sin((t - hit) * 20900f) * 0.7f + n(5000f)) * Fade(t - hit, 0.035f) * (1f - hit * 1.6f);
                return sum * 0.5f;
            });
            s.Make("door", 0.7f, (t, n) => (Mathf.Repeat(t * (190f + 90f * Mathf.Sin(t * 9f)), 1f) - 0.5f) * 0.35f * Mathf.Sin(Mathf.Min(1f, t / 0.5f) * Mathf.PI) + (t > 0.5f ? n(500f) * Fade(t - 0.5f, 0.04f) * 1.4f : 0f));
            s.Make("click", 0.05f, (t, n) => n(5000f) * Fade(t, 0.006f));
            s.Make("throw", 0.25f, (t, n) => n(1800f) * Mathf.Sin(t / 0.25f * Mathf.PI) * 0.4f);
            s.Make("flash", 0.5f, (t, n) => Mathf.Sin(t * (3000f + 9000f * t)) * Fade(t, 0.12f) * 0.3f + n(6000f) * Fade(t, 0.03f));
            s.Make("beat", 0.4f, (t, n) => Mathf.Sin(t * 300f) * Fade(t, 0.05f) + (t > 0.16f ? Mathf.Sin((t - 0.16f) * 260f) * Fade(t - 0.16f, 0.06f) * 0.7f : 0f));
            s.Make("heard", 1.1f, (t, n) => (Mathf.Repeat(t * (68f + 12f * Mathf.Sin(t * 31f)), 1f) - 0.5f) * Mathf.Sin(t / 1.1f * Mathf.PI) * (0.6f + 0.6f * n(60f)));
            s.Make("seen", 1.5f, (t, n) =>
            {
                float sum = 0f;
                foreach (float f in new[] { 311f, 330f, 622f, 659f, 988f }) sum += Mathf.Repeat(t * f * (1f + 0.01f * Mathf.Sin(t * 40f)), 1f) - 0.5f;
                return sum * 0.4f * Fade(t, 0.5f) * Mathf.Min(1f, t * 40f);
            });
            s.Make("caught", 1.6f, (t, n) => (n(900f) * 0.9f + Mathf.Sin(t * (900f - 420f * t)) * 0.5f) * Fade(t, 0.45f));
            s.Make("fuse", 0.35f, (t, n) => (Mathf.Sin(t * 3900f) + Mathf.Sin(t * 5800f)) * 0.3f * Fade(t, 0.09f));
            s.Loop(8f, t =>
            {
                float a = 2f * Mathf.PI * t;
                return (Mathf.Sin(a * 41f) * 0.5f + Mathf.Sin(a * 41.5f) * 0.4f + Mathf.Sin(a * 61.25f) * 0.2f * (1f + Mathf.Sin(a * 0.25f)) + Mathf.Sin(a * 123f) * 0.05f * (1f + Mathf.Sin(a * 0.375f))) * 0.35f;
            });
            return s;
        }
    }
}
