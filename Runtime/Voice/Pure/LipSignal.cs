// Mouth shapes from the sound itself (the cheap lip sync: no phonemes, no package). Each frame a game hands in the samples the
// speaking voice is playing (AudioSource.GetOutputData); this turns their loudness and their zero-crossing rate into three weights,
// smoothed so the jaw does not chatter:
//   Open   how far the jaw drops: the loudness, less on a hiss ("s", "f": the teeth stay close);
//   Wide   lips drawn back ("ee", "s"): loud with a high crossing rate;
//   Round  lips pushed forward ("oo", "o"): loud with a low crossing rate.
// The crossing rate is counted in crossings a second, so the output rate of the machine does not matter. Engine-free.
using System;

namespace Saecula.Core.Voice
{
    public sealed class LipSignal
    {
        // Loudness: below QuietDb the mouth is shut, at LoudDb fully open.
        public const float QuietDb = -42f, LoudDb = -14f;
        // Crossing frequency (Hz) bands: under RoundHz the vowel is a dark one, over WideHz a bright one, over HissHz a fricative.
        public const float RoundLoHz = 500f, RoundHiHz = 1100f, WideLoHz = 1500f, WideHiHz = 3000f, HissLoHz = 3200f, HissHiHz = 5500f;
        public const float Attack = 0.045f, Release = 0.09f;          // seconds to cover about two thirds of the way to the target

        public float Open, Wide, Round;          // the smoothed weights, 0..1
        public float Level, CrossHz;             // the last window's loudness (0..1) and crossing frequency

        public static float Smooth01(float a, float b, float x)
        {
            if (b == a) return x < a ? 0f : 1f;
            float t = (x - a) / (b - a); t = t < 0f ? 0f : t > 1f ? 1f : t;
            return t * t * (3f - 2f * t);
        }

        public static float LevelOf(float rms)
        {
            float db = 20f * (float)Math.Log10(rms + 1e-7f);
            float t = (db - QuietDb) / (LoudDb - QuietDb);
            return t < 0f ? 0f : t > 1f ? 1f : t;
        }

        // The weights a window of sound asks for (before smoothing).
        public static void Targets(float level, float crossHz, out float open, out float wide, out float round)
        {
            if (level <= 0f) { open = wide = round = 0f; return; }
            float hiss = Smooth01(HissLoHz, HissHiHz, crossHz);
            open = (0.15f + 0.85f * level) * (1f - 0.65f * hiss);
            wide = level * Smooth01(WideLoHz, WideHiHz, crossHz);
            round = level * 0.8f * (1f - Smooth01(RoundLoHz, RoundHiHz, crossHz));
        }

        // RMS and crossings a second of `count` samples of one channel (or interleaved samples of `channels`: the first is read).
        public static void Measure(float[] s, int count, int sampleRate, int channels, out float rms, out float crossHz)
        {
            rms = 0f; crossHz = 0f;
            if (s == null || count <= 1 || sampleRate <= 0) return;
            if (channels < 1) channels = 1;
            double sum = 0; int n = 0, cross = 0; float prev = 0f; bool first = true;
            for (int i = 0; i < count; i += channels)
            {
                float x = s[i]; sum += x * x; n++;
                if (!first && ((prev < 0f && x >= 0f) || (prev >= 0f && x < 0f))) cross++;
                prev = x; first = false;
            }
            if (n < 2) return;
            rms = (float)Math.Sqrt(sum / n);
            crossHz = cross * 0.5f * sampleRate / (n - 1);
        }

        public void Feed(float[] s, int count, int sampleRate, int channels, float dt)
        {
            Measure(s, count, sampleRate, channels, out float rms, out float hz);
            Level = LevelOf(rms); CrossHz = hz;
            Targets(Level, hz, out float o, out float w, out float r);
            Step(o, w, r, dt);
        }

        public void Silence(float dt) { Level = 0f; CrossHz = 0f; Step(0f, 0f, 0f, dt); }

        public void Step(float open, float wide, float round, float dt)
        {
            Open = Toward(Open, open, dt); Wide = Toward(Wide, wide, dt); Round = Toward(Round, round, dt);
        }

        static float Toward(float x, float t, float dt)
        {
            if (dt <= 0f) return x;
            float tau = t > x ? Attack : Release;
            return x + (t - x) * (1f - (float)Math.Exp(-dt / tau));
        }
    }
}
