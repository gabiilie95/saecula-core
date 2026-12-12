using Ancient.Rts;
using UnityEngine;

namespace Ancient.Core
{
    // Footsteps (the audio pack's step cues; Ancient Empires' docs/AUDIO_PACK.md). The body's gait (HumanoidBody.Gait.cs) has one shared step phase and puts a heel down at phase 0 (left)
    // and 0.5 (right); each time it crosses one of them it calls Plant (OnFootHost.FootPlanted), which is cheap unless the game's sound is on:
    //   * only what is near the middle of the picture is heard: within a cone round the camera's line of sight, wider the further along it (a close view hears the feet in front of it, a far one the town it looks at);
    //   * at most Slots bodies sound at once (the ones nearest the line of sight; a slot is held while its body keeps stepping): a company of thirty marching in formation is eight feet, a rolling tread, not thirty;
    //   * a few steps a second in all (a rate limit), quieter and a touch lower when several bodies walk together;
    //   * the ground under the body picks the cue (FootfallRules.PickGround, the game's Ground hook): a bridge's deck is wood, a road stone, winter snow, grass in the rain mud, otherwise grass.
    // No allocation, no search of the bodies: a handful of arithmetic per heel, and the ground is looked at only for a step that is going to be heard.
    // Moved from Ancient Empires with the same sums in the same order; the game's side (the sound, the weight, the ground) is FootfallHooks.
    public static class Footfalls
    {
        public const int Slots = FootfallRules.Slots;
        public const float HoldSeconds = FootfallRules.HoldSeconds, ConeBase = FootfallRules.ConeBase, ConeGrow = FootfallRules.ConeGrow;

        static readonly RateLimiter limiter = new RateLimiter(0.09f, 1f, 6);
        static int frame = -1;
        static bool haveCamera;
        static Vector3 camPos, camFwd;

        // What happened, for the tests and the log.
        public static int Heels, Heard, TooFar, NoSlot, Limited;

        public static void ResetCounters() { Heels = Heard = TooFar = NoSlot = Limited = 0; FootfallRules.ResetSlots(); }

        public static bool Crossed(float before, float now) => FootfallRules.Crossed(before, now);

        // Called by the gait every frame a body walks: `speed` is the ground speed it is keeping.
        public static void Plant(HumanoidBody body, float before, float now, float speed)
        {
            if (!Crossed(before, now)) return;
            var heel = FootfallHooks.Heel;
            if (heel != null && !heel(body, speed)) return;          // (the leader's heel nods the camera; and nothing more when the game's sound is off)
            Heels++;
            float load = -1f, armour = -1f;
            FootfallHooks.Load?.Invoke(body, out load, out armour);
            Step((System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(body) & 0x7FFFFFFF) + 1, body.transform.position, speed, load, armour);          // (any number that stays with the body; 0 means a free slot)
        }

        // One heel of body `id` at `at`: heard or not.
        public static bool Step(int id, Vector3 at, float speed, float load = -1f, float armour = -1f)
        {
            var voice = FootfallHooks.Voice;
            if (voice == null) return false;
            if (frame != Time.frameCount)
            {
                frame = Time.frameCount;
                var cam = Camera.main;
                haveCamera = cam != null;
                if (haveCamera) { camPos = cam.transform.position; camFwd = cam.transform.forward; }
            }
            if (!haveCamera) return false;
            if (!Audible(camPos, camFwd, at, out float score)) { TooFar++; return false; }
            var ice = FootfallHooks.OnIce;
            if (ice != null && ice(at.x, at.z)) return false;          // (on a frozen lake the game's own tick of the ice is the sound)
            float now = Time.unscaledTime;
            int together = FootfallRules.Claim(id, score, now);
            if (together < 0) { NoSlot++; return false; }
            if (!limiter.Allow(now)) { Limited++; return false; }
            StepGround ground = GroundAt(at);
            float run = Mathf.Clamp01((speed - 1.4f) / 4f);
            float volume = (0.75f + 0.35f * run) * (1f - 0.55f * score) * (together >= 3 ? 0.75f : 1f);
            float pitch = together >= 3 ? 0.94f : 0f;
            voice(at, ground, volume, pitch, speed, load, armour);
            Heard++;
            return true;
        }

        // Is `at` near the middle of the picture: in front of the camera (at least a metre), and within a cone of its line of sight. `score` is how near the middle, 0 (dead centre) to 1 (the edge of the cone).
        public static bool Audible(Vector3 camPos, Vector3 fwd, Vector3 at, out float score)
        {
            var rel = at - camPos;
            float along = Vector3.Dot(fwd, rel);
            float perp = (rel - fwd * along).magnitude;
            return FootfallRules.Audible(along, perp, out score);
        }

        public static int Claim(int id, float score, float now) => FootfallRules.Claim(id, score, now);

        public static StepGround GroundAt(Vector3 at) => FootfallHooks.Ground != null ? FootfallHooks.Ground(at) : StepGround.Grass;

        public static StepGround PickGround(bool deck, bool snow, bool road, float rain) => FootfallRules.PickGround(deck, snow, road, rain);
    }
}
