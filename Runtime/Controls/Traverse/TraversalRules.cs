using System;

namespace Ancient.Rts
{
    // Moved from Ancient Empires (Rts/TraversalRules.cs) into Saecula Core 0.23.0 with names and namespace kept, so Subura climbs, vaults and crouches by the same rules.
    // The leader's traversal on foot with no engine in it (docs/plans/onfoot-quests-town-plan.md, S12): which ledge is climbed, which wall is vaulted, which is refused, the path the body is carried along while a clip
    // plays over it, and how much harder a crouching man is to see. Numbers and shapes only, so tools/purelogic checks them; the world side (the casts, the body, the clips) is Runtime/Controls/World (LedgeProbe, TraverseMove, CrouchState), which Ancient Empires' CommanderController.Traversal and Subura's walker both call.
    public enum TravKind : byte { None = 0, Vault = 1, Climb1 = 2, Climb2 = 3, Step = 4, Drop = 5 }          // (Step and Drop: the leader's small step up and controlled drop, Combat/CommanderController.AnimSwaps.cs, ANCIENT_PACK_SWAPS)
    public enum TravRefusal : byte { None = 0, TooLow = 1, TooHigh = 2, Steep = 3, Water = 4, NoRoom = 5, NoTop = 6 }

    public static class TraversalRules
    {
        public const float StepMax = 0.55f;             // up to here a step is walked (the controller's step offset is 0.45); anything below is not a ledge
        public const float VaultMax = 1.2f;             // a thin wall or fence up to here is vaulted
        public const float Climb1Max = 1.5f;            // up to here the one-metre clip is used, above it (to ClimbMax) the two-metre clip
        public const float ClimbMax = 2.2f;             // a wall taller than this is refused
        public const float TopMinNormalY = 0.75f;       // the top must be flat enough to stand on: a steep roof (a normal tilted more than about 41 degrees) is refused
        public const float FaceMaxNormalY = 0.35f;      // and what is climbed is a face, not a slope (a ramp or a wall-walk's stair is walked)
        public const float ThinDepth = 1.4f;            // a wall no deeper than this (from its face to open ground) is a thing to vault; a deeper block is climbed
        public const float ReachAhead = 1.0f;           // the face is looked for this far in front of him
        public const float WaterMax = 0.3f;             // the top of a ledge over water deeper than this is refused

        // The clips' lengths in seconds as they play (ClimbUp_1m is 0.67, ClimbUp_2m 1.30; the vault is the one-metre clip run faster).
        public const float StepSeconds = 0.55f, DropSeconds = 1.1f;          // (the small step up and the drop of a ledge of two metres: library 2's StepUp and GetOffWall_2m)
        public const float Climb1Seconds = 0.8f, Climb2Seconds = 1.4f, VaultSeconds = 0.5f;
        // The clips have no root motion: measured on the body, the hips of ClimbUp_1m make a bump (0.83 to 1.07 and back) and those of ClimbUp_2m sink to 0.36, climb to 1.47 and come back to 0.83, so the clip is played as it is
        // and the body is carried the whole height by the code (ScreenshotRunner.Traversal.cs logs the hips: TRHIPS).
        public const float VaultClearance = 0.1f;       // the body goes over the top this far above it (the clip's own hump of the hips, 0.24 m, comes on top)

        // What a ledge `h` metres above his feet is: nothing to do (a step), a vault (thin, low), the short or the long climb, or too high. `thin`: open ground on the far side within ThinDepth.
        public static TravKind Classify(float h, bool thin, out TravRefusal why)
        {
            why = TravRefusal.None;
            if (h < StepMax) { why = TravRefusal.TooLow; return TravKind.None; }
            if (h > ClimbMax) { why = TravRefusal.TooHigh; return TravKind.None; }
            if (h <= VaultMax && thin) return TravKind.Vault;
            return h <= Climb1Max ? TravKind.Climb1 : TravKind.Climb2;
        }

        public static float Seconds(TravKind k) => k == TravKind.Drop ? DropSeconds : k == TravKind.Step ? StepSeconds : k == TravKind.Climb2 ? Climb2Seconds : k == TravKind.Climb1 ? Climb1Seconds : k == TravKind.Vault ? VaultSeconds : 0f;
        public static string Clip(TravKind k) => k == TravKind.Drop ? "GetOffWall_2m" : k == TravKind.Step ? "StepUp" : k == TravKind.Climb2 ? "ClimbUp_2m" : "ClimbUp_1m";
        public static string Hint(TravKind k) => k == TravKind.Vault ? "Space: vault over" : k == TravKind.Climb2 ? "Space: climb up (2 m)" : k == TravKind.Climb1 ? "Space: climb up" : null;

        static float Smooth(float a, float b, float x) { if (b <= a) return x >= b ? 1f : 0f; x = (x - a) / (b - a); x = x < 0f ? 0f : x > 1f ? 1f : x; return x * x * (3f - 2f * x); }

        // How far through the rise (0 on the ground, 1 on the top) and the forward travel (0 where he stood, 1 at the landing) the body is at `s` (0 to 1 through the move). A climb first pulls up (the rise from 0.1 to 0.75 of the
        // time), then goes forward over the edge (0.45 to 0.95); a vault carries him forward all the way and lifts him in an arc (see VaultY).
        public static float Rise(TravKind k, float s) => k == TravKind.Vault ? 0f : k == TravKind.Drop ? Smooth(0.4f, 1f, s) : k == TravKind.Step ? Smooth(0.1f, 0.7f, s) : k == TravKind.Climb2 ? Smooth(0.18f, 0.8f, s) : Smooth(0.1f, 0.7f, s);          // (the long climb crouches for its first fifth: the clip's hips sink to 0.36 m before the pull)
        public static float Forward(TravKind k, float s) => k == TravKind.Vault ? Smooth(0.0f, 1f, s) : k == TravKind.Drop ? Smooth(0.25f, 0.9f, s) : k == TravKind.Step ? Smooth(0.3f, 0.9f, s) : k == TravKind.Climb2 ? Smooth(0.5f, 0.95f, s) : Smooth(0.4f, 0.92f, s);

        // The vault's height above the line between the start and the landing: a hump that clears the top by VaultClearance at the middle.
        public static float VaultY(float s, float top) => (float)Math.Sin(Math.PI * Clamp01(s)) * (top + VaultClearance);

        static float Clamp01(float x) => x < 0f ? 0f : x > 1f ? 1f : x;

        // ---- crouch
        public const float CrouchSpeedMult = 0.55f;     // a crouching man walks at about half pace
        public const float CameraDrop = 0.45f;          // metres: the third-person camera's focus sinks this much (the eyes of the first person follow the head by themselves)
        public const float CrouchFillMult = StealthTable.CrouchFillMult;       // the spy's meter fills at this share of a walk's while he crouches (Stealth.Rate)
        public const float CrouchSightMult = StealthTable.CrouchSightMult;      // and a watcher's sight reaches this share as far
        public const float TailRangeMult = 0.6f;        // the man followed unseen sees a crouching follower from this share of his sight range ...
        public const float TailAngleMult = 0.85f;       // ... and within this share of his half angle

        // The follow-unseen cone for a crouching follower: the range and the half angle the watcher sees with.
        public static float TailRange(float range, bool crouching) => crouching ? range * TailRangeMult : range;
        public static float TailAngle(float halfAngle, bool crouching) => crouching ? halfAngle * TailAngleMult : halfAngle;

        // The camera's drop eased toward where it should be (called every frame with the frame's time).
        public static float EaseDrop(float drop, bool crouching, float dt) { float want = crouching ? CameraDrop : 0f; float k = 1f - (float)Math.Exp(-9f * dt); return drop + (want - drop) * k; }
    }
}
