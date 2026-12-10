// Moves a MouthRig with the voice it hears: each frame, while Speaking, the samples the AudioSource is playing (GetOutputData) go
// through LipSignal into the mouth's three weights; quiet, the mouth closes smoothly and the component goes to sleep. The source may be
// shared (a game's one 2D voice) or the speaker's own. No audio device (a batch run): the samples are silent, the mouth stays shut;
// a test may Feed samples itself.
using UnityEngine;

namespace Saecula.Core.Voice
{
    public sealed class LipSync : MonoBehaviour
    {
        public MouthRig Rig;
        public AudioSource Source;
        public bool Speaking;
        public float Strength = 1f;              // scales the jaw (a whisper, a shout)
        public readonly LipSignal Signal = new LipSignal();
        public static int Frames;                // frames a mouth was driven (the tests read it)
        readonly float[] buf = new float[1024];
        float quiet;

        public static LipSync For(MouthRig rig)
        {
            if (rig == null) return null;
            var l = rig.GetComponent<LipSync>();
            if (l == null) l = rig.gameObject.AddComponent<LipSync>();
            l.Rig = rig;
            return l;
        }

        public void Begin(AudioSource source) { Source = source; Speaking = true; quiet = 0f; enabled = true; }
        public void End() { Speaking = false; }

        // Samples handed in by the caller (a test, or a game that reads its own stream). Interleaved when channels > 1.
        public void Feed(float[] samples, int count, int sampleRate, int channels, float dt)
        {
            Signal.Feed(samples, count, sampleRate, channels, dt);
            Apply();
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (Speaking && Source != null && Source.isPlaying)
            {
                Source.GetOutputData(buf, 0);
                Signal.Feed(buf, buf.Length, AudioSettings.outputSampleRate, 1, dt);
            }
            else Signal.Silence(dt);
            Apply();
            if (!Speaking && Signal.Open < 0.002f && Signal.Wide < 0.002f && Signal.Round < 0.002f)
            {
                quiet += dt;
                if (quiet > 0.5f) { if (Rig != null) Rig.Rest(); enabled = false; }
            }
            else quiet = 0f;
        }

        void Apply()
        {
            if (Rig == null) return;
            Rig.Drive(Signal.Open * Strength, Signal.Wide, Signal.Round);
            Frames++;
        }
    }
}
