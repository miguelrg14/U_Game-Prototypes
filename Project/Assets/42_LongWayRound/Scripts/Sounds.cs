// Miguel Rodríguez Gallego
using UnityEngine;
using Prototypes.Shared;

namespace Prototypes.LongWayRound
{
    public static class Sounds
    {
        static float Tone(float t, float f) => Mathf.Sin(t * f * 2f * Mathf.PI);

        static float Tune(float t, float each, float ring, params float[] notes)
        {
            float s = 0f;
            for (int i = 0; i < notes.Length; i++) { float u = t - i * each; if (u > 0f) s += (Tone(u, notes[i]) + 0.3f * Tone(u, notes[i] * 2f)) * Synth.Fade(u, ring); }
            return s * 0.14f;
        }

        public static Synth Make(GameObject host)
        {
            var s = new Synth(host);
            s.Make("throw", 0.25f, (t, n) => n(700f + 5000f * t) * Synth.Fade(t, 0.09f) * Mathf.Min(1f, t * 60f) * 0.5f);
            s.Make("draw", 0.08f, (t, n) => Tone(t, 190f) * Synth.Fade(t, 0.02f) * 0.4f);
            s.Make("stick", 0.15f, (t, n) => (Tone(t, 130f) + n(900f)) * Synth.Fade(t, 0.025f) * 0.4f);
            s.Make("hit", 0.2f, (t, n) => (n(1400f) * 0.7f + Tone(t, 210f - 400f * t)) * Synth.Fade(t, 0.05f) * 0.5f);
            s.Make("clink", 0.4f, (t, n) => (Tone(t, 2150f) + Tone(t, 3310f) * 0.6f) * Synth.Fade(t, 0.09f) * 0.25f);
            s.Make("kill", 0.4f, (t, n) => (n(900f - 1500f * t) * Synth.Fade(t, 0.11f) + Tone(t, 320f - 500f * t) * Synth.Fade(t, 0.08f)) * 0.45f);
            s.Make("stitch", 0.7f, (t, n) => Tune(t, 0.05f, 0.18f, 523f, 784f));
            s.Make("gold", 0.8f, (t, n) => Tune(t, 0.04f, 0.2f, 1047f, 1319f, 1568f, 2093f) * 0.8f);
            s.Make("sewn", 1.4f, (t, n) => Tune(t, 0.09f, 0.35f, 523f, 659f, 784f, 1047f, 1319f));
            s.Make("catch", 0.3f, (t, n) => Tune(t, 0.05f, 0.08f, 880f, 1175f));
            s.Make("prick", 0.3f, (t, n) => Tone(t, 700f - 1200f * t) * Synth.Fade(t, 0.09f) * 0.4f);
            s.Make("hurt", 0.45f, (t, n) => (Tone(t, 190f - 160f * t) + n(500f) * 0.6f) * Synth.Fade(t, 0.14f) * 0.5f);
            s.Make("lint", 0.35f, (t, n) => n(300f) * Mathf.Sin(t * 9f) * 0.5f);
            s.Make("open", 0.9f, (t, n) => (n(2500f - 1800f * t) * (0.5f + 0.5f * Tone(t, 34f)) * 0.5f + Tone(t, 82f) * 0.4f) * Synth.Fade(t, 0.35f));
            s.Make("stolen", 0.9f, (t, n) => Tune(t, 0.18f, 0.2f, 392f, 330f, 262f));
            s.Make("back", 0.9f, (t, n) => Tune(t, 0.08f, 0.22f, 659f, 988f, 1319f));
            s.Make("wave", 1.3f, (t, n) => Tune(t, 0.14f, 0.3f, 392f, 523f, 659f, 784f));
            s.Make("won", 2.6f, (t, n) => Tune(t, 0.16f, 0.6f, 523f, 659f, 784f, 659f, 784f, 1047f, 1319f, 1568f));
            s.Make("lost", 2f, (t, n) => Tune(t, 0.28f, 0.5f, 392f, 370f, 311f, 196f));
            return s;
        }
    }
}
