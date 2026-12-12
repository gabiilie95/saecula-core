using UnityEngine;

namespace Ancient.Core
{
    // The parts of the audio layer that are plain arithmetic, kept apart so that the tests can run them without a sound device (Dev/SmokeTestRunner.AudioPack.cs).

    // A bag of the numbers 0..count-1 dealt in a random order; when it is empty it is shuffled again. The same number is never dealt twice in a row, also not across two bags.
    // Its own small random generator: a sound must never take numbers from the game's UnityEngine.Random.
    public sealed class Shuffler
    {
        readonly int[] bag;
        int pos, last = -1;
        uint state;

        public int Count => bag.Length;

        public Shuffler(int count, uint seed)
        {
            bag = new int[Mathf.Max(1, count)];
            for (int i = 0; i < bag.Length; i++) bag[i] = i;
            state = seed == 0 ? 2463534242u : seed;
            pos = bag.Length;
        }

        public uint Next32() { state ^= state << 13; state ^= state >> 17; state ^= state << 5; return state; }
        public float Next01() => (Next32() & 0xFFFFFF) / 16777216f;

        public int Next()
        {
            if (bag.Length == 1) return 0;
            if (pos >= bag.Length)
            {
                for (int i = bag.Length - 1; i > 0; i--) { int j = (int)(Next32() % (uint)(i + 1)); int t = bag[i]; bag[i] = bag[j]; bag[j] = t; }
                if (bag[0] == last) { int k = 1 + (int)(Next32() % (uint)(bag.Length - 1)); int t = bag[0]; bag[0] = bag[k]; bag[k] = t; }
                pos = 0;
            }
            last = bag[pos++];
            return last;
        }
    }

    // Keeps one cue from spamming: at least `cooldown` seconds between two starts, and no more than `windowMax` starts in any `window` seconds (0 = no such limit). Allocates once.
    public sealed class RateLimiter
    {
        readonly float cooldown, window;
        readonly float[] stamps;
        int head, count;
        float lastAt = -1e9f;

        public RateLimiter(float cooldown, float window, int windowMax)
        {
            this.cooldown = cooldown; this.window = window;
            stamps = new float[Mathf.Max(0, windowMax)];
        }

        public bool Allow(float now)
        {
            if (now < lastAt) { lastAt = -1e9f; head = count = 0; }          // the clock went back (a new match, a test): start again
            if (now - lastAt < cooldown) return false;
            if (stamps.Length > 0 && window > 0f)
            {
                while (count > 0 && now - stamps[head] > window) { head = (head + 1) % stamps.Length; count--; }
                if (count >= stamps.Length) return false;
                stamps[(head + count) % stamps.Length] = now; count++;
            }
            lastAt = now;
            return true;
        }
    }

    // The sums of the music: the cross-fade curve, when the next track must start, and how the two moods are mixed.
    public static class MusicMath
    {
        // Equal-power cross-fade: t from 0 (all the old track) to 1 (all the new one).
        public static void EqualPower(float t, out float fadeOut, out float fadeIn)
        {
            t = Mathf.Clamp01(t);
            fadeIn = Mathf.Sin(t * Mathf.PI * 0.5f);
            fadeOut = Mathf.Cos(t * Mathf.PI * 0.5f);
        }

        // The seconds a cross-fade takes: what was asked, but never more than a third of the shorter of the two tracks.
        public static float CrossfadeSeconds(float asked, float lengthA, float lengthB) => Mathf.Max(0.05f, Mathf.Min(asked, Mathf.Min(lengthA, lengthB) * 0.34f));

        // The next track starts when what is left of this one is as long as the cross-fade.
        public static bool NextDue(float length, float position, float crossfade) => length - position <= crossfade + 0.05f;

        // The calm layer ducks to a quarter as the tense one rises.
        public static void Mix(float volume, float tension, float fade, out float calm, out float tense)
        {
            float v = volume * fade;
            calm = v * (1f - 0.75f * Mathf.Clamp01(tension));
            tense = v * Mathf.Clamp01(tension);
        }

        // One step of a cross-fade clock: seconds elapsed over seconds asked, held at 1.
        public static float Advance(float t, float dt, float seconds) => seconds <= 0.001f ? 1f : Mathf.Min(1f, t + dt / seconds);
    }
}
