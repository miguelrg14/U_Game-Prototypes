// Miguel Rodríguez Gallego
using UnityEngine;
using Prototypes.Shared;

namespace Prototypes.BorrowedTime
{
    /// <summary> Clockwork: ticks, blows on brass and springs </summary>
    public static class Sounds
    {
        static float Fade(float t, float time) => Synth.Fade(t, time);

        public static Synth Create(GameObject host)
        {
            var s = new Synth(host);
            s.Make("tick", 0.05f, (t, n) => (Mathf.Sin(t * 15000f) * 0.5f + n(6000f)) * Fade(t, 0.006f));
            s.Make("card", 0.12f, (t, n) => n(3800f) * Mathf.Sin(t / 0.12f * Mathf.PI) * 0.4f);
            s.Make("wind", 0.6f, (t, n) => n(3000f) * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * 95f)), 6f) * 0.8f);
            s.Make("hit", 0.35f, (t, n) => (Mathf.Sin(t * 3100f) + 0.6f * Mathf.Sin(t * 5170f)) * Fade(t, 0.07f) * 0.5f + n(1200f) * Fade(t, 0.02f));
            s.Make("hurt", 0.35f, (t, n) => Mathf.Sin(t * (800f - 900f * t)) * Fade(t, 0.1f) + n(600f) * Fade(t, 0.05f));
            s.Make("held", 0.4f, (t, n) => (Mathf.Sin(t * 1870f) + 0.5f * Mathf.Sin(t * 4490f)) * Fade(t, 0.12f) * 0.5f);
            s.Make("guard", 0.25f, (t, n) => Mathf.Sin(t * (1200f + 1600f * t)) * Fade(t, 0.09f) * 0.5f);
            s.Make("delay", 0.5f, (t, n) => Mathf.Sin(t * 1700f + 30f * Mathf.Sin(t * 22f)) * Fade(t, 0.2f) * 0.4f);
            s.Make("burn", 0.4f, (t, n) => n(2200f) * Fade(t, 0.12f) * 0.6f);
            s.Make("junk", 0.4f, (t, n) => n(1000f) * Fade(t, 0.12f) * (0.5f + 0.5f * Mathf.Sin(t * 160f)));
            s.Make("might", 0.4f, (t, n) => (Mathf.Repeat(t * (90f + 160f * t), 1f) - 0.5f) * Fade(t, 0.2f) * 0.6f);
            s.Make("won", 1.2f, (t, n) => (Mathf.Sin(t * 3290f) + (t > 0.14f ? Mathf.Sin(t * 4145f) : 0f) + (t > 0.28f ? Mathf.Sin(t * 4930f) : 0f)) * 0.22f * Fade(t, 0.5f));
            s.Make("lost", 1.6f, (t, n) => Mathf.Sin(t * (900f - 420f * t)) * Fade(t, 0.6f) * 0.6f);
            return s;
        }
    }
}
