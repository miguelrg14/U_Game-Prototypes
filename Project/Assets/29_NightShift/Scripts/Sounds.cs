// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Prototypes.NightShift
{
    /// <summary> Every sound of the night, made from noise and sine waves when the scene starts </summary>
    public sealed class Sounds
    {
        const int Rate = 22050;
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        readonly AudioSource[] voices = new AudioSource[8];
        readonly AudioSource drone;
        int next;
        public float Volume = 0.8f;

        public Sounds(GameObject host)
        {
            for (int i = 0; i < voices.Length; i++) voices[i] = Voice(host);
            drone = Voice(host);
            Make("step", 0.16f, (t, n) => n(420f) * Fade(t, 0.03f) + Mathf.Sin(t * 420f) * Fade(t, 0.02f) * 0.5f);
            Make("sneak", 0.2f, (t, n) => n(900f) * Mathf.Sin(t / 0.2f * Mathf.PI) * 0.25f);
            Make("run", 0.18f, (t, n) => n(700f) * Fade(t, 0.035f) * 1.3f + Mathf.Sin(t * 500f) * Fade(t, 0.03f) * 0.7f);
            Make("thud", 0.5f, (t, n) => Mathf.Sin(t * (330f - 280f * t)) * Fade(t, 0.09f) + n(160f) * Fade(t, 0.12f) * 1.4f);
            Make("can", 0.9f, (t, n) =>
            {
                float sum = 0f;
                foreach (float hit in new[] { 0f, 0.16f, 0.27f, 0.35f, 0.41f, 0.45f })
                    if (t >= hit) sum += (Mathf.Sin((t - hit) * 13200f) + Mathf.Sin((t - hit) * 20900f) * 0.7f + n(5000f)) * Fade(t - hit, 0.035f) * (1f - hit * 1.6f);
                return sum * 0.5f;
            });
            Make("door", 0.7f, (t, n) => (Mathf.Repeat(t * (190f + 90f * Mathf.Sin(t * 9f)), 1f) - 0.5f) * 0.35f * Mathf.Sin(Mathf.Min(1f, t / 0.5f) * Mathf.PI) + (t > 0.5f ? n(500f) * Fade(t - 0.5f, 0.04f) * 1.4f : 0f));
            Make("click", 0.05f, (t, n) => n(5000f) * Fade(t, 0.006f));
            Make("throw", 0.25f, (t, n) => n(1800f) * Mathf.Sin(t / 0.25f * Mathf.PI) * 0.4f);
            Make("flash", 0.5f, (t, n) => Mathf.Sin(t * (3000f + 9000f * t)) * Fade(t, 0.12f) * 0.3f + n(6000f) * Fade(t, 0.03f));
            Make("beat", 0.4f, (t, n) => Mathf.Sin(t * 300f) * Fade(t, 0.05f) + (t > 0.16f ? Mathf.Sin((t - 0.16f) * 260f) * Fade(t - 0.16f, 0.06f) * 0.7f : 0f));
            Make("heard", 1.1f, (t, n) => (Mathf.Repeat(t * (68f + 12f * Mathf.Sin(t * 31f)), 1f) - 0.5f) * Mathf.Sin(t / 1.1f * Mathf.PI) * (0.6f + 0.6f * n(60f)));
            Make("seen", 1.5f, (t, n) =>
            {
                float sum = 0f;
                foreach (float f in new[] { 311f, 330f, 622f, 659f, 988f }) sum += Mathf.Repeat(t * f * (1f + 0.01f * Mathf.Sin(t * 40f)), 1f) - 0.5f;
                return sum * 0.4f * Fade(t, 0.5f) * Mathf.Min(1f, t * 40f);
            });
            Make("caught", 1.6f, (t, n) => (n(900f) * 0.9f + Mathf.Sin(t * (900f - 420f * t)) * 0.5f) * Fade(t, 0.45f));
            Make("fuse", 0.35f, (t, n) => (Mathf.Sin(t * 3900f) + Mathf.Sin(t * 5800f)) * 0.3f * Fade(t, 0.09f));

            // The hum repeats without a seam because every wave fits a whole number of times
            var hum = AudioClip.Create("drone", Rate * 8, 1, Rate, false);
            var data = new float[Rate * 8];
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)Rate, a = 2f * Mathf.PI * t;
                data[i] = (Mathf.Sin(a * 41f) * 0.5f + Mathf.Sin(a * 41.5f) * 0.4f + Mathf.Sin(a * 61.25f) * 0.2f * (1f + Mathf.Sin(a * 0.25f)) + Mathf.Sin(a * 123f) * 0.05f * (1f + Mathf.Sin(a * 0.375f))) * 0.35f;
            }
            hum.SetData(data, 0);
            clips["drone"] = hum;
            drone.clip = hum;
            drone.loop = true;
            drone.volume = 0f;
            drone.Play();
        }

        static AudioSource Voice(GameObject host)
        {
            var s = host.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            return s;
        }

        static float Fade(float t, float time) => Mathf.Exp(-t / time);

        void Make(string name, float seconds, Func<float, Func<float, float>, float> wave)
        {
            int length = Mathf.CeilToInt(seconds * Rate);
            var data = new float[length];
            var r = new System.Random(name.Length * 77 + name[0]);
            float held = 0f, dt = 1f / Rate;
            // Noise with the highs rounded off at the given frequency
            float Noise(float cut)
            {
                float k = 1f - Mathf.Exp(-2f * Mathf.PI * cut * dt);
                held += ((float)r.NextDouble() * 2f - 1f - held) * k;
                return held * Mathf.Sqrt(1f / Mathf.Max(0.02f, k));
            }
            for (int i = 0; i < length; i++)
            {
                float end = Mathf.Min(1f, (length - i) * dt / 0.01f);
                data[i] = Mathf.Clamp(wave(i * dt, Noise) * end, -1f, 1f);
            }
            var clip = AudioClip.Create(name, length, 1, Rate, false);
            clip.SetData(data, 0);
            clips[name] = clip;
        }

        public void Play(string name, float volume, float side = 0f, float pitch = 1f)
        {
            if (volume < 0.01f || !clips.TryGetValue(name, out var clip)) return;
            var v = voices[next = (next + 1) % voices.Length];
            v.clip = clip;
            v.volume = Mathf.Clamp01(volume * Volume);
            v.panStereo = Mathf.Clamp(side, -0.9f, 0.9f);
            v.pitch = pitch;
            v.Play();
        }

        public void Hum(float volume, float pitch)
        {
            drone.volume = volume * Volume;
            drone.pitch = pitch;
        }

        public void Dispose()
        {
            foreach (var c in clips.Values) UnityEngine.Object.Destroy(c);
        }
    }
}
