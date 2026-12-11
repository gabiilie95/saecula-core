using UnityEngine;

namespace Ancient.Rts
{
    // The rules of the troops' feet (stage G4 of docs/plans/combat-feel-formations-plan.md 5.8; ANCIENT_TROOP_STEPS and ANCIENT_FAR_POSES) with no engine in them, so the pure-logic suite checks them (Dev/TroopStepPureChecks.cs):
    //   * the shuffle: the correction of a man to his slot of 0.3 to 1 m is a step in that direction with his face to the foe; the way he goes against the way he faces, in degrees, picks the clip's ring;
    //   * the wheel: a line sent through a large angle turns in stages about its anchor at a rate set by drill, the outer files stepping longer;
    //   * the step: a drilled row marches on one shared phase, the others with a small offset a man;
    //   * the far figure's three poses (stand, stride, strike) swapped by state.
    public static class TroopStepRules
    {
        // ---- the shuffle
        public const float ShuffleMin = 0.3f, ShuffleMax = 1.0f;          // metres off the slot: under it he stands (LineFrame.DressWithin is 0.9 for a front man's own rule), over it he walks
        public const float ShuffleSpeed = 0.85f;                          // metres a second at body scale 1: a step of the pack's strafes (1.1 to 1.3) or back walks (0.95 to 1.1) at 0.7 to 0.9 of their cadence
        public const float CadenceFloor = 0.12f;                          // the slowest a shuffle turns its loop over, as a share of the loop's own cadence (a walk's floor is 0.45: a step that starts from rest would skate at the first moments)
        public const float BackFrom = 100f;                               // degrees: a way more than this off the facing is a step back (the legs run backwards)

        public static bool InShuffleBand(float d) => d >= ShuffleMin && d <= ShuffleMax;

        // The way he goes against the way he faces, degrees, positive to the right (the world's vertical axis up, x to the right, z forward); 0 when either is too small to say.
        public static float Heading(Vector3 moved, Vector3 facing)
        {
            moved.y = 0f; facing.y = 0f;
            if (moved.sqrMagnitude < 1e-8f || facing.sqrMagnitude < 1e-8f) return 0f;
            // (x to the right, z forward: the angle from the face to the step, clockwise from above)
            return Mathf.DeltaAngle(Mathf.Atan2(facing.x, facing.z) * Mathf.Rad2Deg, Mathf.Atan2(moved.x, moved.z) * Mathf.Rad2Deg);
        }

        public static bool IsBack(float heading) => Mathf.Abs(heading) > BackFrom;

        // For a body without a set of loops that step the way he goes: the legs are turned by hand toward the step (HumanoidBody.Strafe), at most a right angle, the legs running backwards past BackFrom (then the turn is
        // the remainder to the back: 180 degrees away is none).
        public static float LegsYaw(float heading)
        {
            float a = Mathf.Abs(heading);
            float yaw = a <= 90f ? heading : Mathf.Sign(heading) * (a - 180f);
            return a > BackFrom ? Mathf.Clamp(yaw, -80f, 80f) : Mathf.Clamp(yaw, -90f, 90f);
        }

        // How far a pair of feet skates for a metre of body: the stride the cadence makes against the speed the body goes at (the clip is turned over at `rate` cycles a second for a stride of `stride` metres).
        public static float Slide(float speed, float rate, float stride)
        {
            if (speed < 0.05f) return 0f;
            return Mathf.Abs(speed - rate * stride) / speed;
        }

        // ---- the wheel
        public const float WheelFrom = 50f;                    // degrees: a line sent through more than this wheels first (under it the march's own turn does)
        public const int WheelMin = 6;                         // a body of fewer than this is not a line to wheel
        public const float WheelEndAbout = 100f;               // up to this the line wheels about its end; over it about the middle (an about-face: the men turn on the spot and file past)
        public static float WheelPace(float drill) => Mathf.Lerp(0.7f, 1f, Mathf.Clamp01(drill));          // the share of the walking pace the outer file keeps: a drilled line wheels briskly, a rabble slowly
        public static float StageAngle(float drill) => Mathf.Lerp(24f, 40f, Mathf.Clamp01(drill));          // degrees a stage turns: the chord of a stage falls short of its arc by 1 - cos(half of it), under 5% at 40

        public static bool WheelWanted(float angleDeg, int men) => men >= WheelMin && Mathf.Abs(angleDeg) >= WheelFrom;

        // The stages a wheel through `angle` degrees takes, the angle of each (the same for all).
        public static int Stages(float angleDeg, float drill) => Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(angleDeg) / StageAngle(drill)));

        // A man's place after the line has turned `angle` degrees about `pivot` (positive: to the right, clockwise from above).
        public static Vector3 Rotated(Vector3 at, Vector3 pivot, float angleDeg)
        {
            float dx = at.x - pivot.x, dz = at.z - pivot.z, a = angleDeg * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
            return new Vector3(pivot.x + dx * c + dz * s, at.y, pivot.z - dx * s + dz * c);          // (clockwise from above: x to the right, z forward)
        }

        // The width of a body across the line's way at the middle of a stage that turns it `stage` degrees, as a share of its width: the chord, never under cos(stage / 2).
        public static float ChordShare(float stageDeg) => Mathf.Cos(Mathf.Abs(stageDeg) * 0.5f * Mathf.Deg2Rad);

        // ---- the step
        public const float InStepDrill = 0.75f;                // a row with this drill or more marches in step (the legion's)
        public const float OffsetSpread = 0.12f;               // cycles: the largest offset of a man out of step from the squad's phase
        public const float StepServo = 1.6f;                   // per second: how hard a man's phase is drawn to the squad's

        public static bool InStep(float drill) => drill >= InStepDrill;

        // A man's own offset from the squad's phase, in cycles: none in step, else a fixed hash of him (-OffsetSpread to +OffsetSpread). `salt` is his body's seed.
        public static float Offset(bool inStep, uint salt)
        {
            if (inStep) return 0f;
            uint h = salt * 2654435761u; h ^= h >> 15; h *= 2246822519u; h ^= h >> 13;
            return ((h & 0xFFFF) / 65535f * 2f - 1f) * OffsetSpread;
        }

        // The squad's clock: where in the step the squad is at `now`, for a walk of `hz` cycles a second; one clock for every man of the squad (the same from any machine).
        public static float Clock(float now, float hz, int squadId) => Mathf.Repeat(now * hz + (squadId & 255) * 0.0039f, 1f);

        // The pull on a man's phase (cycles a second) toward the clock plus his offset: the shortest way round.
        public static float Pull(float clock, float offset, float phase)
        {
            float d = Mathf.Repeat(clock + offset - phase + 0.5f, 1f) - 0.5f;
            return d * StepServo;
        }

        // The spread of a set of phases (the circular range: 0 all together, 0.5 the most), for the test of "in step".
        public static float Spread(System.Collections.Generic.IList<float> phases)
        {
            int n = phases.Count; if (n < 2) return 0f;
            float sx = 0f, sy = 0f;
            for (int i = 0; i < n; i++) { float a = phases[i] * 2f * Mathf.PI; sx += Mathf.Cos(a); sy += Mathf.Sin(a); }
            float mean = Mathf.Atan2(sy, sx), worst = 0f;
            for (int i = 0; i < n; i++) { float d = Mathf.Abs(Mathf.DeltaAngle(phases[i] * 360f, mean * Mathf.Rad2Deg)) / 360f; if (d > worst) worst = d; }
            return worst;
        }

        // ---- the far figure's poses
        public const int PoseStand = 0, PoseStride = 1, PoseStrike = 2;
        public const float FarStepHz = 1.6f;                   // the swap between stand and stride: a step a moment (a far man's whole stride is a few pixels)
        public const float FarStrikeHz = 0.9f;                 // and the blow: a bout of the blows a man strikes, a little under a second

        // The pose a far figure shows at `now`: the stand when he stands, the stride and the stand by turns when he walks, the strike and the stand by turns while he is at blows. `salt` puts the men out of phase.
        public static int FarPose(bool moving, bool striking, float now, uint salt)
        {
            float off = Mathf.Repeat((salt & 1023) * 0.618f, 1f);          // (a golden-ratio step apart, so neighbours are not alike)
            if (striking) return Mathf.Repeat(now * FarStrikeHz + off, 1f) < 0.4f ? PoseStrike : PoseStand;
            if (moving) return Mathf.Repeat(now * FarStepHz + off, 1f) < 0.5f ? PoseStride : PoseStand;
            return PoseStand;
        }

        // The bend of a figure's limbs for a pose, in degrees about the sideways axis (the stride's hips, the strike's shoulder): used to turn the stand mesh's vertices (BodyVisuals.FarPoses).
        public const float StrideDegrees = 24f, StrikeDegrees = 85f;
    }
}
