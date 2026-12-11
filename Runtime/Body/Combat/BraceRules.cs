using UnityEngine;

namespace Ancient.Combat
{
    // The world is solid for the leader's body (the owner, 2026-12-10: "animations ... which react to you, so if you bump into something"; stage P5 of docs/plans/anim-behaviour-audit.md, finding L2; ANCIENT_BRACE;
    // docs/plans/leader-brace.md). The decisions with no engine in them, so the pure-logic suite checks them (area `brace`):
    //   the IMPACT   he runs into a wall, a cart or a fence and loses his pace: how fast he met it (his flat velocity along the wall's inward normal), whether that is a hit (he was going into it at MinSpeed or
    //                more and the move took most of that away), the reaction springs' kick by that pace, the camera's shake, the gap between two hits, and whether it was a sprint (the stumble of his pace);
    //   the HAND     he stands or walks beside a wall: whether the wall point is in the comfortable band for a hand (beside the shoulder, not behind it, not too high or low, inside the arm's reach short of a
    //                locked elbow), which one hand goes out when both sides have a wall, and the weight's ease in and out.
    // Metres at full size, metres a second, seconds. Cosmetic and local apart from the stumble, which uses the landing's own stagger of his pace (CommanderController.Inertia). Every number here is a first guess
    // made without the engine (docs/plans/leader-brace.md, "Numbers to tune").
    public static class BraceRules
    {
        // ---------------------------------------------------------------- the impact

        public const float MinSpeed = 2.2f;                      // into the wall: under this nothing shows (a walk is 1.6)
        public const float JogSpeed = 3.6f, SprintSpeed = 7f;    // the leader's jog and the burst of his sprint (Combat/LeaderPaces.cs)
        public const float PeakMin = 0.12f, PeakJog = 0.2f, PeakSprint = 0.65f;      // the kick as a share of a blow's peak (SpringRules.Kick): at MinSpeed, at a jog, at a full sprint
        public const float LostShare = 0.6f;                     // the move must have taken this share of his pace into the wall (a glancing slide along it is no hit)
        public const float Gap = 0.6f;                           // seconds between two hits
        public const float WallMaxNormalY = 0.5f;                // a face whose normal is nearer the vertical than this is ground or a ceiling (the controller climbs 50 degrees: 0.64)
        public const float StumbleSpeed = 6f;                    // into the wall at this or more: his pace is lost for a moment
        public const float StumbleSeconds = 0.35f, StumbleSlow = 0.7f, StumbleKeep = 0.4f;      // the stagger (the landing's: its seconds, the share of his pace it takes at its start) and the share of his motion kept

        /// <summary>A wall, a cart's side, a fence: not the ground, a slope he climbs or a ceiling.</summary>
        public static bool Wall(Vector3 normal) => normal.sqrMagnitude > 1e-6f && Mathf.Abs(normal.y) < WallMaxNormalY * normal.magnitude;

        /// <summary>The flat pace of `velocity` into a wall whose outward normal is `normal` (0 when he moves along it or away).</summary>
        public static float Into(Vector3 velocity, Vector3 normal)
        {
            normal.y = 0f; velocity.y = 0f;
            float m = normal.magnitude;
            return m < 1e-4f ? 0f : Mathf.Max(0f, -Vector3.Dot(velocity, normal) / m);
        }

        /// <summary>He was going into it at `before` and the move left him `after`: a hit when he was fast enough and lost most of it.</summary>
        public static bool Hit(float before, float after) => before >= MinSpeed && before - Mathf.Max(0f, after) >= before * LostShare;

        /// <summary>The springs' kick (a share of a blow's peak) for a meeting at `into` metres a second: 0 under MinSpeed, PeakJog at a jog, PeakSprint at a full sprint and no more.</summary>
        public static float Peak(float into)
        {
            if (into < MinSpeed) return 0f;
            if (into <= JogSpeed) return Mathf.Lerp(PeakMin, PeakJog, Mathf.InverseLerp(MinSpeed, JogSpeed, into));
            return Mathf.Lerp(PeakJog, PeakSprint, Mathf.InverseLerp(JogSpeed, SprintSpeed, into));
        }

        /// <summary>The camera's shake: the shoulder-bump's own sum (CommanderController.Bodies).</summary>
        public static float Shake(float into) => into < MinSpeed ? 0f : Mathf.Min(0.03f + 0.01f * into, 0.1f);

        public static bool Due(float now, float last) => now - last >= Gap;

        public static bool Stumbles(float into) => into >= StumbleSpeed;

        // ---------------------------------------------------------------- the hand to the wall

        public const float HandMaxSpeed = 2.4f;                  // he stands or walks (1.6): at a jog the arms are the run's
        public const float HandRange = 0.5f, HandNear = 0.12f;   // the wall's face is this far beside the shoulder at most, and no nearer than this (the elbow would have nowhere to go)
        public const float HandBehind = -0.06f, HandAhead = 0.4f;     // the wall point against the shoulder along his front: behind this the hand lets go; further ahead than this it is a wall in front, not beside
        public const float HandLow = -0.42f, HandHigh = 0.1f;    // and against the shoulder's height
        public const float MaxReach = 0.92f;                     // of the arm's length: the elbow never locks
        public const float HeldSlack = 1.1f;                     // a hand already on the wall stays to a little past the range (no flutter at the edge)
        public const float EaseIn = 0.3f, EaseOut = 0.25f;       // seconds for the weight to come and to go
        public const float ShoulderHeight = 1.42f, ShoulderHalf = 0.19f;     // where the shoulder is taken to be over his feet and beside his middle (the cast is the same with and without a posed rig)
        public const float CastDrop = 0.15f, CastForward = 0.3f, CastRadius = 0.05f;     // the cast leaves his middle this far under the shoulder, goes to the side and this much forward (a hand on a wall is a little ahead of the shoulder), and is this wide
        public const float PalmOff = 0.03f;                      // the wrist stays this far off the face (the palm's thickness)
        public const float DefaultArm = 0.56f;                   // the arm's length when the rig cannot say
        public const float Follow = 14f;                         // 1/seconds: how fast the hand's place follows the wall as he walks along it

        /// <summary>The length of the cast from his middle line.</summary>
        public static float CastLength => (ShoulderHalf + HandRange * HeldSlack) * Mathf.Sqrt(1f + CastForward * CastForward) + 0.05f;

        /// <summary>The wall point against the shoulder (`side` metres beside it, `ahead` along his front, `up` over it, `dist` from it in a straight line; `arm` the arm's length): a place a hand rests on.</summary>
        public static bool Comfortable(float side, float ahead, float up, float dist, float arm, bool held)
        {
            float k = held ? HeldSlack : 1f;
            if (side < HandNear / k || side > HandRange * k) return false;
            if (ahead < HandBehind * k || ahead > HandAhead * k) return false;
            if (up < HandLow * k || up > HandHigh * k) return false;
            return dist <= arm * MaxReach * (held ? 1.04f : 1f);
        }

        /// <summary>Which ONE hand goes out: -1 the left, 1 the right, 0 none. The hand already out stays while its wall is good; otherwise the nearer wall.</summary>
        public static int Side(bool leftOk, float leftGap, bool rightOk, float rightGap, int held)
        {
            if (held < 0 && leftOk) return -1;
            if (held > 0 && rightOk) return 1;
            if (leftOk && rightOk) return leftGap <= rightGap ? -1 : 1;
            return leftOk ? -1 : rightOk ? 1 : 0;
        }

        /// <summary>The weight a frame later.</summary>
        public static float Weight(float w, bool want, float dt) => Mathf.MoveTowards(w, want ? 1f : 0f, dt / (want ? EaseIn : EaseOut));

        /// <summary>The weight as it is shown: eased at both ends.</summary>
        public static float Ease(float w) { w = Mathf.Clamp01(w); return w * w * (3f - 2f * w); }

        /// <summary>The wrist's distance from the shoulder: the wall point's, never past the share of the arm that keeps the elbow bent.</summary>
        public static float Reach(float dist, float arm) => Mathf.Min(dist, arm * MaxReach);
    }
}
