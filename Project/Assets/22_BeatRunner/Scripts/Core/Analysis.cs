// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;

namespace Prototypes.BeatRunner
{
    public static class Fft
    {
        /// <summary> In-place radix-2 transform; the length must be a power of two </summary>
        public static void Transform(float[] re, float[] im)
        {
            int n = re.Length;
            for (int i = 1, j = 0; i < n; i++)
            {
                int bit = n >> 1;
                for (; (j & bit) != 0; bit >>= 1) j ^= bit;
                j ^= bit;
                if (i < j)
                {
                    (re[i], re[j]) = (re[j], re[i]);
                    (im[i], im[j]) = (im[j], im[i]);
                }
            }
            for (int len = 2; len <= n; len <<= 1)
            {
                double ang = -2 * Math.PI / len;
                float wr = (float)Math.Cos(ang), wi = (float)Math.Sin(ang);
                for (int i = 0; i < n; i += len)
                {
                    float cr = 1f, ci = 0f;
                    for (int k = 0; k < len / 2; k++)
                    {
                        int a = i + k, b = a + len / 2;
                        float tr = re[b] * cr - im[b] * ci, ti = re[b] * ci + im[b] * cr;
                        re[b] = re[a] - tr;
                        im[b] = im[a] - ti;
                        re[a] += tr;
                        im[a] += ti;
                        float nr = cr * wr - ci * wi;
                        ci = cr * wi + ci * wr;
                        cr = nr;
                    }
                }
            }
        }
    }

    public struct Onset
    {
        public float Time, Strength, Centroid; // centroid: where the sound's energy sits, 0 low to 1 high
        public int Band; // 0 whole spectrum, 1 low (kicks), 2 high (snares, hats)
    }

    /// <summary>
    ///     What a song does over time, from its samples alone. Short windows are turned into spectra; the spectral flux
    ///     (how much louder each frequency got since the last window) spikes where a sound starts. Peaks well above
    ///     their neighbourhood become onsets, for the whole spectrum and for low and high bands apart. The tempo is the
    ///     lag at which the flux best matches a shifted copy of itself
    /// </summary>
    public sealed class Analysis
    {
        public const int Rate = 22050, Window = 1024, HopSize = 512;
        public const float Hop = (float)HopSize / Rate;

        /// <summary>
        ///     A sound enters a window at its far end, where the taper is small, and its rise is steepest about three
        ///     quarters of the way in: that is where the flux peaks, so a frame's onset is placed that far after its start
        /// </summary>
        public const float Lead = Window * 0.75f / Rate;
        public float Duration, Bpm, Offset;
        public float[] Flux, Low, High, Centroid;
        public readonly List<Onset> Onsets = new List<Onset>();

        public float BeatLength => 60f / Bpm;

        /// <summary> Mono samples at any rate are first brought down to about 22 kHz, plenty for finding beats </summary>
        public static float[] Resample(float[] mono, int rate)
        {
            if (rate == Rate) return mono;
            double step = (double)rate / Rate;
            var outp = new float[(int)Math.Round(mono.Length / step)];
            for (int i = 0; i < outp.Length; i++)
            {
                // Averaging the source samples each output sample covers keeps high frequencies from folding back
                int a = Math.Min(mono.Length - 1, (int)(i * step)), b = Math.Min(mono.Length, Math.Max(a + 1, (int)((i + 1) * step)));
                float sum = 0f;
                for (int k = a; k < b; k++) sum += mono[k];
                outp[i] = sum / (b - a);
            }
            return outp;
        }

        public static Analysis Run(float[] samples, int rate)
        {
            var x = Resample(samples, rate);
            var a = new Analysis { Duration = x.Length / (float)Rate };
            int frames = Math.Max(1, (x.Length - Window) / HopSize + 1);
            a.Flux = new float[frames];
            a.Low = new float[frames];
            a.High = new float[frames];
            a.Centroid = new float[frames];
            var re = new float[Window];
            var im = new float[Window];
            var prev = new float[Window / 2];
            var mag = new float[Window / 2];
            var hann = new float[Window];
            for (int i = 0; i < Window; i++) hann[i] = 0.5f - 0.5f * (float)Math.Cos(2 * Math.PI * i / (Window - 1));
            int lowBin = (int)(150f / Rate * Window), highBin = (int)(2000f / Rate * Window);
            for (int f = 0; f < frames; f++)
            {
                int start = f * HopSize;
                for (int i = 0; i < Window; i++)
                {
                    re[i] = start + i < x.Length ? x[start + i] * hann[i] : 0f;
                    im[i] = 0f;
                }
                Fft.Transform(re, im);
                float flux = 0f, low = 0f, high = 0f, weighted = 0f, total = 0f;
                for (int k = 1; k < Window / 2; k++)
                {
                    // Log magnitude, so quiet and loud parts of a song count alike
                    float m = (float)Math.Log(1.0 + 100.0 * Math.Sqrt(re[k] * re[k] + im[k] * im[k]));
                    mag[k] = m;
                    float rise = Math.Max(0f, m - prev[k]);
                    flux += rise;
                    if (k <= lowBin) low += rise;
                    else if (k >= highBin) high += rise;
                    weighted += m * k;
                    total += m;
                }
                (prev, mag) = (mag, prev);
                a.Flux[f] = flux;
                a.Low[f] = low;
                a.High[f] = high;
                a.Centroid[f] = total > 0f ? weighted / total / (Window / 2f) : 0f;
            }
            Normalise(a.Flux);
            Normalise(a.Low);
            Normalise(a.High);
            a.Peaks(a.Flux, 0);
            a.Peaks(a.Low, 1);
            a.Peaks(a.High, 2);
            a.Onsets.Sort((p, q) => p.Time.CompareTo(q.Time));
            a.FindTempo();
            return a;
        }

        static void Normalise(float[] v)
        {
            float max = 1e-6f;
            foreach (float f in v) max = Math.Max(max, f);
            for (int i = 0; i < v.Length; i++) v[i] /= max;
        }

        /// <summary> A local maximum that stands clear of the average around it </summary>
        void Peaks(float[] v, int band)
        {
            const int near = 3, wide = 12;
            for (int i = 1; i < v.Length - 1; i++)
            {
                bool top = true;
                for (int k = Math.Max(0, i - near); k <= Math.Min(v.Length - 1, i + near) && top; k++)
                    if (v[k] > v[i] || v[k] == v[i] && k < i) top = false;
                if (!top) continue;
                float mean = 0f;
                int n = 0;
                for (int k = Math.Max(0, i - wide); k <= Math.Min(v.Length - 1, i + wide); k++, n++) mean += v[k];
                mean /= n;
                if (v[i] < mean * 1.5f + 0.06f) continue;
                Onsets.Add(new Onset { Time = i * Hop + Lead, Strength = v[i], Centroid = Centroid[i], Band = band });
            }
        }

        /// <summary>
        ///     Autocorrelation of the flux, read as a comb over tempos from 60 to 200 beats a minute and gently favouring 120 so a
        ///     song is not read at half or double its speed; then the phase whose beat grid lands on the most flux
        /// </summary>
        void FindTempo()
        {
            int n = Flux.Length;
            float mean = 0f;
            foreach (float f in Flux) mean += f;
            mean /= Math.Max(1, n);
            var c = new float[n];
            for (int i = 0; i < n; i++) c[i] = Flux[i] - mean;
            int maxLag = Math.Min(n - 1, (int)(4 * 60f / 60f / Hop) + 2);
            var ac = new float[maxLag + 1];
            for (int lag = 1; lag <= maxLag; lag++)
            {
                double s = 0;
                for (int i = 0; i + lag < n; i++) s += c[i] * c[i + lag];
                ac[lag] = (float)(s / (n - lag));
            }
            float At(float lag)
            {
                int i = (int)lag;
                if (i + 1 > maxLag) return 0f;
                float frac = lag - i;
                return ac[i] * (1 - frac) + ac[i + 1] * frac;
            }
            // A comb: the true beat lines up with itself at one, two, three and four beats, a wrong guess only at some of them
            float bestScore = float.MinValue, period = 60f / 120f / Hop;
            for (float bpm = 60f; bpm <= 200f; bpm += 0.25f)
            {
                float p = 60f / bpm / Hop, s = 0f;
                for (int m = 1; m <= 4; m++) s += At(m * p);
                double octaves = Math.Log(bpm / 120.0, 2);
                s *= (float)Math.Exp(-octaves * octaves / (2 * 0.8 * 0.8));
                if (s > bestScore)
                {
                    bestScore = s;
                    period = p;
                    Bpm = bpm;
                }
            }
            float bestSum = -1f;
            for (float off = 0f; off < period; off += 0.25f)
            {
                float sum = 0f;
                for (float t = off; t < n - 1; t += period)
                {
                    int i = (int)t;
                    float frac = t - i;
                    sum += (Flux[i] + Low[i]) * (1 - frac) + (Flux[i + 1] + Low[i + 1]) * frac;
                }
                if (sum > bestSum)
                {
                    bestSum = sum;
                    Offset = off * Hop + Lead;
                }
            }
        }

        /// <summary> Distance in seconds from a time to the nearest point of a grid of beats split into parts </summary>
        public float GridDistance(float time, int parts = 1)
        {
            float step = BeatLength / parts;
            float k = (float)Math.Round((time - Offset) / step);
            return Math.Abs(time - (Offset + k * step));
        }

        public float Snap(float time, int parts)
        {
            float step = BeatLength / parts;
            return Offset + (float)Math.Round((time - Offset) / step) * step;
        }
    }
}
