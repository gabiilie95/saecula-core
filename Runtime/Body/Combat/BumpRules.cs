using UnityEngine;

namespace Ancient.Combat
{
    // The rules of a bump that shows on the bodies (stage P1 of docs/plans/anim-behaviour-audit.md; ANCIENT_BUMP_REACT), with no engine in them so the pure-logic suite checks them (area `bump`). The leader on foot
    // meets a body (RtsUnit.LeaderBodies, HubCrowd.LeaderBody): the pace he met it at, in metres a second INTO the body, gives the reaction springs (Rts/SpringRules.cs) a kick. His own upper body is thrown on along
    // his way while his feet are held; the man he walked into is shoved away from him, more the lighter he is. A walk is a nudge, a sprint a real shove; never as much as a blow. Cosmetic and local: no host number moves.
    public static class BumpRules
    {
        public const float MinSpeed = 1.2f;                  // metres a second into the body under which a meeting is a brush and shows nothing
        public const float FullSpeed = 6.5f;                 // and at which the bump is as hard as it gets
        public const float MinPeak = 0.15f, MaxPeak = 0.6f;  // of a full blow's kick (SpringRules.TrunkKick): the leader's own trunk and head
        public const float OtherGain = 1.5f, OtherMaxPeak = 0.7f;      // the man walked into: the leader's share of the two masses times this, and never more than this
        public const float Gap = 0.5f;                       // seconds between two bumps shown on one body (a man leant on is not shaken every frame)

        // The leader's own kick for a meeting at `into` metres a second: 0 under MinSpeed.
        public static float Peak(float into)
            => into < MinSpeed ? 0f : Mathf.Lerp(MinPeak, MaxPeak, Mathf.InverseLerp(MinSpeed, FullSpeed, into));

        // The kick of the man he walked into: by the leader's share of the two masses (a villager of 0.6 takes three quarters, a braced man a third, a horse less).
        public static float OtherPeak(float into, float leaderMass, float otherMass)
        {
            float p = Peak(into);
            if (p <= 0f) return 0f;
            float share = leaderMass / (leaderMass + Mathf.Max(0.1f, otherMass));
            return Mathf.Min(OtherMaxPeak, p * OtherGain * share);
        }

        public static bool Due(float now, float last) => now - last >= Gap;

        // Degrees the trunk first reaches for a kick of `peak` (the springs' own first peak, under their cap).
        public static float TrunkDegrees(float peak)
            => Mathf.Min(SpringRules.TrunkMaxDeg, SpringRules.FirstPeak(SpringRules.TrunkKick * Mathf.Clamp01(peak), SpringRules.TrunkOmega, SpringRules.TrunkZeta));
    }
}
