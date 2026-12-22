// Miguel Rodríguez Gallego
using UnityEngine;
using Prototypes.Shared;

namespace Prototypes.YesSpeaker
{
    /// <summary> Paper, a slow step far below, and a few notes </summary>
    public static class Sounds
    {
        static float Fade(float t, float time) => Synth.Fade(t, time);

        public static Synth Create(GameObject host)
        {
            var s = new Synth(host);
            s.Make("card", 0.16f, (t, n) => n(3200f) * Mathf.Sin(t / 0.16f * Mathf.PI) * 0.5f);
            s.Make("lean", 0.05f, (t, n) => n(5200f) * Fade(t, 0.012f) * 0.5f);
            s.Make("step", 0.9f, (t, n) => (Mathf.Sin(t * (210f - 60f * t)) + 0.3f * n(180f)) * Fade(t, 0.22f));
            s.Make("up", 0.5f, (t, n) => (Mathf.Sin(t * 3290f) + 0.5f * Mathf.Sin(t * 4930f)) * Fade(t, 0.14f) * 0.35f);
            s.Make("down", 0.6f, (t, n) => (Mathf.Sin(t * 1470f) + 0.6f * Mathf.Sin(t * 1745f)) * Fade(t, 0.2f) * 0.35f);
            s.Make("end", 2.4f, (t, n) => (Mathf.Sin(t * 1230f) + (t > 0.35f ? Mathf.Sin(t * 1035f) : 0f) + (t > 0.7f ? Mathf.Sin(t * 820f) : 0f)) * Fade(t, 0.9f) * 0.25f);
            s.Make("home", 2.6f, (t, n) => (Mathf.Sin(t * 1645f) + (t > 0.25f ? Mathf.Sin(t * 2072f) : 0f) + (t > 0.5f ? Mathf.Sin(t * 2465f) : 0f) + (t > 0.75f ? Mathf.Sin(t * 3290f) : 0f)) * Fade(t, 1.1f) * 0.2f);
            return s;
        }
    }
}
