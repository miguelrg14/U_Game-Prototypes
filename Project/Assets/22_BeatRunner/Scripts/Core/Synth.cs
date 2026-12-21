// Miguel Rodríguez Gallego
using System;

namespace Prototypes.BeatRunner
{
    /// <summary>
    ///     A small drum machine and synth that writes a whole track into an array, so the demo has music with no files
    ///     and the tests have songs whose beats are known. Sections: an intro of hats and kicks, a full groove with bass
    ///     and an arpeggio, a break without kicks, and the groove again
    /// </summary>
    public static class Synth
    {
        public static float[] Track(float bpm, int bars, int seed, int rate = Analysis.Rate)
        {
            var random = new Random(seed);
            float beat = 60f / bpm;
            int length = (int)((bars * 4 + 1) * beat * rate);
            var o = new float[length];
            int[] scale = { 0, 3, 5, 7, 10, 12, 15 };
            int root = 45 + random.Next(5); // around A2
            var bassLine = new int[8];
            for (int i = 0; i < 8; i++) bassLine[i] = scale[random.Next(4)];
            var arp = new int[8];
            for (int i = 0; i < 8; i++) arp[i] = scale[random.Next(scale.Length)] + 24;
            for (int bar = 0; bar < bars; bar++)
            {
                // The arrangement by section
                bool intro = bar < 4, pause = bar >= bars / 2 && bar < bars / 2 + 2;
                bool kicks = !pause, bass = !intro && !pause, lead = bar >= 8 && !pause;
                for (int step = 0; step < 8; step++) // eighth notes
                {
                    float t = (bar * 4 + step / 2f) * beat;
                    int at = (int)(t * rate);
                    if (kicks && step % 2 == 0) Kick(o, at, rate);
                    if (!intro && (step == 2 || step == 6)) Snare(o, at, rate, random);
                    Hat(o, at, rate, random, step % 2 == 1 ? 0.18f : 0.1f);
                    if (bass && step % 2 == 0) Tone(o, at, rate, Midi(root + bassLine[(bar % 2) * 4 + step / 2]), beat * 0.9f, 0.22f, true);
                    if (lead) Tone(o, at, rate, Midi(root + arp[(step + bar) % 8]), beat * 0.4f, 0.07f, false);
                }
            }
            // Keep the peak below one
            float peak = 1e-6f;
            foreach (float s in o) peak = Math.Max(peak, Math.Abs(s));
            for (int i = 0; i < o.Length; i++) o[i] *= 0.9f / peak;
            return o;
        }

        static float Midi(int note) => 440f * (float)Math.Pow(2, (note - 69) / 12.0);

        static void Kick(float[] o, int at, int rate)
        {
            int n = (int)(0.3f * rate);
            double phase = 0;
            for (int i = 0; i < n && at + i < o.Length; i++)
            {
                float t = i / (float)rate;
                float f = 45f + 85f * (float)Math.Exp(-t * 30f); // a falling pitch makes the thump
                phase += 2 * Math.PI * f / rate;
                o[at + i] += (float)Math.Sin(phase) * (float)Math.Exp(-t * 9f) * 0.9f;
            }
        }

        static void Snare(float[] o, int at, int rate, Random random)
        {
            int n = (int)(0.18f * rate);
            for (int i = 0; i < n && at + i < o.Length; i++)
            {
                float t = i / (float)rate;
                float noise = (float)(random.NextDouble() * 2 - 1);
                o[at + i] += (noise * 0.5f + (float)Math.Sin(2 * Math.PI * 190 * t) * 0.3f) * (float)Math.Exp(-t * 22f);
            }
        }

        static void Hat(float[] o, int at, int rate, Random random, float gain)
        {
            int n = (int)(0.05f * rate);
            float last = 0f;
            for (int i = 0; i < n && at + i < o.Length; i++)
            {
                float t = i / (float)rate;
                float noise = (float)(random.NextDouble() * 2 - 1);
                o[at + i] += (noise - last) * gain * (float)Math.Exp(-t * 70f); // differencing noise keeps only its highs
                last = noise;
            }
        }

        static void Tone(float[] o, int at, int rate, float freq, float length, float gain, bool saw)
        {
            int n = (int)(length * rate);
            for (int i = 0; i < n && at + i < o.Length; i++)
            {
                float t = i / (float)rate;
                float ph = t * freq % 1f;
                float wave = saw ? 2f * ph - 1f : ph < 0.5f ? 1f : -1f;
                float env = Math.Min(1f, t * 200f) * (float)Math.Exp(-t * (saw ? 4f : 10f));
                o[at + i] += wave * env * gain;
            }
        }
    }
}
