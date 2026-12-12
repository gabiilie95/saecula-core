using UnityEngine;

namespace Ancient.Rts
{
    // The Spy's two distractions as numbers (moved from Ancient Empires' Rts/Stealth.Distract.cs; the keys, the throw and the noise stay in the game): a stone thrown ahead of him and a whistle. Both are noise events
    // for the watchers' meters (Stealth.Noise), nothing else: the guards turn and look, and walk to the place if the noise is loud enough.
    public static class StealthDistract
    {
        public const float ThrowRange = 14f;                         // a stone cast the length of a street
        public const float StoneLoudness = 0.35f;                    // a clack on cobbles: a guard within earshot turns, he is not yet alarmed
        public const float StoneNoiseRange = 22f;
        public const float StoneCooldown = 1.5f;                     // about one a throw and a recovery of the arm
        public const float WhistleLoudness = 0.45f;                  // a clear two-finger whistle carries a long way
        public const float WhistleNoiseRange = 34f;
        public const float WhistleCooldown = 6f;                     // and a guard who heard it twice in a breath would know the man

        // Where a stone thrown from (x, z) facing (fx, fz) lands: ThrowRange ahead along the flat facing (zero facing: straight ahead, +z).
        public static Vector2 Landing(float x, float z, float fx, float fz, float range = ThrowRange)
        {
            float m = Mathf.Sqrt(fx * fx + fz * fz);
            if (m < 0.001f) { fx = 0f; fz = 1f; m = 1f; }
            return new Vector2(x + fx / m * range, z + fz / m * range);
        }
    }
}
