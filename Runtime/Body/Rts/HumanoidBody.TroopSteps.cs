using UnityEngine;

namespace Ancient.Rts
{
    // The body's half of the troops' feet (Combat/TroopSteps.cs, Rts/TroopStepRules.cs): the way a trooper steps against the way he faces, when his unit shuffles, and the squad's clock his step phase is drawn to
    // when it marches in step. Nothing here for a body whose unit says nothing (stepOn false, stepClock under 0).
    public partial class HumanoidBody
    {
        public bool stepOn;                         // the unit shuffles (steps a short way with its face to the foe): the loops that go the way it goes are picked by `stepHeading`
        public float stepHeading;                   // degrees, positive to the right: the way he goes against the way he faces
        public float stepClock = -1f;               // the squad's step phase now (0 to 1), or under 0 for none
        public float stepOffset;                    // his own offset from it, in cycles
        public float stepSlide;                     // the last combat set's slide: how far the feet skate for each metre of body (TroopStepRules.Slide), 0 at rest; read by the tests
        public float StepPhaseNow => phase;
        public float StepCadenceSpeedNow => cadenceSpeed;
        public float stepSlideAcc, stepMoveAcc;     // metres the feet skated and metres the body went, summed over the frames the legs stepped (a test reads the ratio over the span it looks at)
        public readonly float[] stepSlideBy = new float[6];          // metres skated by cause: 0 none of the clamps, 1 the stance's cadence floor, 2 its ceiling, 3 a set's floor, 4 a set's ceiling, 5 the blend of the two
        public const float ShuffleTallyMax = 1.6f;          // m/s: the shuffle's 0.85 with room for the body's smoothing of its speed
        int slideFrame = -1, slideWhy;

        // Once a frame, at the end of the legs' work: the slide of this frame's step, weighed by the distance gone (a moment of near-rest does not count for what it is not: it has no metre to count against).
        void StepSlideTally(float dt)
        {
            if (slideFrame == Time.frameCount) return;
            slideFrame = Time.frameCount;
            if (cadenceSpeed < StandSpeed || cadenceSpeed > ShuffleTallyMax) { stepSlide = 0f; return; }          // (a figure going faster than a shuffle was knocked or thrown that frame: not a step, and the knock has its own system)
            stepSlideAcc += stepSlide * cadenceSpeed * dt; stepMoveAcc += cadenceSpeed * dt;
            stepSlideBy[slideWhy] += stepSlide * cadenceSpeed * dt;
        }
    }
}
