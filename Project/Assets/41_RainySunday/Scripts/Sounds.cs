// Miguel Rodríguez Gallego
using UnityEngine;
using Prototypes.Shared;

namespace Prototypes.RainySunday
{
    public static class Sounds
    {
        public static Synth Create(GameObject host)
        {
            var s = new Synth(host); float Sin(float f, float t) => Mathf.Sin(t * Mathf.PI * 2f * f);
            var r = new System.Random(3); float held = 0f, drops = 0f;
            // Rain: a soft hiss with single drops on the sill
            s.Loop(4f, t => { float w = (float)r.NextDouble() * 2f - 1f; held += (w - held) * 0.18f; if (r.Next(900) == 0) drops = 0.5f + 0.5f * (float)r.NextDouble(); drops *= 0.992f; return (held * 0.32f + drops * Sin(1900f, t) * 0.12f) * Mathf.Min(1f, Mathf.Min(t, 4f - t) * 30f); });
            // A struck glass: the partials of a bowl
            s.Make("glass", 1.3f, (t, n) => (Sin(880f, t) * Synth.Fade(t, 0.4f) + 0.4f * Sin(880f * 2.32f, t) * Synth.Fade(t, 0.18f) + 0.18f * Sin(880f * 4.25f, t) * Synth.Fade(t, 0.07f)) * 0.45f * Mathf.Min(1f, t * 400f));
            s.Make("sing", 0.42f, (t, n) => (Sin(880f, t) + 0.25f * Sin(1760f, t)) * 0.28f * Mathf.Min(1f, t * 30f) * Mathf.Clamp01((0.4f - t) * 9f));
            s.Make("pour", 0.3f, (t, n) => (n(2600f) * 0.16f + Sin(500f + 900f * t + 90f * Sin(23f, t), t) * 0.08f) * Mathf.Sin(t / 0.3f * Mathf.PI));
            s.Make("knock", 0.14f, (t, n) => (Sin(230f, t) * 0.7f + Sin(520f, t) * 0.3f + n(1500f) * 0.3f) * Synth.Fade(t, 0.025f));
            s.Make("crash", 0.8f, (t, n) => { float k = t % 0.13f; return (n(2400f) * 0.45f + Sin(180f + 70f * Mathf.Floor(t / 0.13f), t) * 0.4f) * Synth.Fade(k, 0.03f) * (1f - t); });
            s.Make("step", 0.09f, (t, n) => (n(700f) * 0.35f + Sin(95f, t) * 0.4f) * Synth.Fade(t, 0.02f));
            s.Make("match", 0.5f, (t, n) => n(5000f) * 0.3f * Synth.Fade(t, 0.1f) + Sin(180f, t) * 0.1f * Synth.Fade(t, 0.2f));
            s.Make("blow", 0.4f, (t, n) => n(900f) * 0.5f * Mathf.Sin(t / 0.4f * Mathf.PI) * Synth.Fade(t, 0.2f));
            s.Make("gust", 1.6f, (t, n) => n(500f + 500f * t) * 0.55f * Mathf.Sin(t / 1.6f * Mathf.PI) + (t < 0.15f ? Sin(120f, t) * Synth.Fade(t, 0.04f) : 0f));
            s.Make("switch", 0.07f, (t, n) => (n(3000f) * 0.4f + Sin(900f, t) * 0.3f) * Synth.Fade(t, 0.01f));
            for (int i = 0; i < 3; i++)
            {
                float f = 620f + 130f * i;
                s.Make("giggle" + i, 0.6f, (t, n) => { int k = (int)(t / 0.12f); float u = t - k * 0.12f; return (Sin(f * (1f - 0.04f * k) + 500f * u, u) + 0.3f * Sin(f * 2.1f, u)) * 0.3f * Mathf.Sin(Mathf.Min(1f, u / 0.09f) * Mathf.PI); });
            }
            s.Make("call", 0.45f, (t, n) => { float u = t < 0.18f ? t : t - 0.2f; return u < 0f ? 0f : Sin(t < 0.18f ? 520f : 690f, u) * 0.3f * Mathf.Sin(Mathf.Clamp01(u / 0.18f) * Mathf.PI); });
            s.Make("yes", 0.25f, (t, n) => Sin(500f + 1100f * t, t) * 0.25f * Mathf.Sin(t / 0.25f * Mathf.PI));
            s.Make("cry", 1.1f, (t, n) => Sin(560f - 110f * (t % 0.37f) + 18f * Sin(9f, t), t) * 0.25f * Mathf.Abs(Mathf.Sin(t * Mathf.PI / 0.37f)));
            s.Make("done", 0.8f, (t, n) => { float o = 0f; for (int i = 0; i < 4; i++) { float u = t - i * 0.08f; if (u > 0f) o += Sin(523.25f * (i == 0 ? 1f : i == 1 ? 1.26f : i == 2 ? 1.5f : 2f), u) * 0.18f * Synth.Fade(u, 0.2f); } return o; });
            s.Make("thunder", 3f, (t, n) => n(150f) * (0.75f + 0.25f * Sin(6.3f, t)) * Mathf.Min(1f, t * 8f) * Synth.Fade(t, 0.8f));
            return s;
        }
    }
}
