using Ancient.Core;
using UnityEngine;

namespace Ancient.Rts
{
    // The leader's run: each foot reached down to the ground (docs/plans/leader-movement-feel-2-findings.md; the owner, 2026-11-02: "running still looks funny, look at the leader's left leg"). The run and sprint clips
    // were not symmetric (HumanoidBody.Gait: RunSymOn, the symmetric copies of Sprint_Loop, Sword_Run and Loco_Run), and neither sole came within 2 to 8 cm of the ground at the low point of the stride (the root rests 8 cm
    // above the ground, the controller's skin, and the clips' feet hover). A foot that did not reach the ground in the last stride is reached down to it at the lowest point of the stride (the ankle straight down by the sole's
    // lowest height of the stride before, fading over RunReachSpan as the sole rises above that, never further than the ground), for the leader at a run only (legsFollow, a pace over RunMinPace, the walking loops owning
    // the legs), after the ground lift. Cosmetic and local; nothing here touches the hit resolution, the wire or the saves. Off with ANCIENT_RUN_LEGS=0 (with the symmetric clips: the legs of 0.16.0).
    public partial class HumanoidBody
    {
        public static bool RunLegsOn => RunSymOn;                  // (the same switch as the symmetric clips)
        public static float RunMinPace = 3f;                       // m/s of cadence below which none of it is done (a walk, a step across, a stop)
        public static float RunLiftAttack = 2.5f;                  // how many times faster the ground lift takes a sole that dips into the ground at a run (the toe-off's dip is a frame or two long)
        public static float RunReachMax = 0.10f, RunReachSpan = 0.14f;  // the most a foot is reached down (metres at full size), and how far over its lowest the sole may rise before the reach is gone

        float runW;                                                // 0 to 1: how much of the run's correction is on (eased in and out with the pace)
        float runPhase = -1f;                                      // the step phase of the last frame (a stride ends where it wraps)
        float runLowL = 9f, runLowR = 9f, runReachL, runReachR;    // each sole's lowest height over the ground in this stride, and in the last one (what it is reached down by)
        int runStrides;
        public float RunLegsWeight => runW;

        // Before SteadyKnees: how much of the run's correction is on.
        void ApplyRunKnees(bool near)
        {
            bool want = RunLegsOn && near && legsFollow && (!backward || packShare > 0.5f) && !mounted && !InWork && cadenceSpeed > RunMinPace;          // (backing away at pace on the pack's own back loops is reached too)
            runW = Mathf.MoveTowards(runW, want ? LoopLegWeight() : 0f, Time.deltaTime * 4f);
        }


        // After the ground lift: each foot is reached down to the ground at the low point of its stride.
        void ApplyRunReach()
        {
            if (runW <= 0.01f)
            {
                if (runStrides > 0 || runPhase >= 0f) { runStrides = 0; runPhase = -1f; runLowL = runLowR = 9f; runReachL = runReachR = 0f; }
                return;
            }
            float overL = SoleOver(true), overR = SoleOver(false);
            if (overL == float.MaxValue || overR == float.MaxValue) return;
            float ph = packShare > 0.5f ? packPhase : phase;        // (the pack's loops have a step phase of their own)
            if (runPhase >= 0f && ph < runPhase - 0.5f)            // the stride is over: what its lowest sole came to is what the next one is reached down by
            {
                runReachL = runLowL < 5f ? Mathf.Clamp(runLowL, 0f, RunReachMax * ScaleY) : 0f; runReachR = runLowR < 5f ? Mathf.Clamp(runLowR, 0f, RunReachMax * ScaleY) : 0f;
                runLowL = runLowR = 9f; runStrides++;
            }
            runPhase = ph;
            runLowL = Mathf.Min(runLowL, overL); runLowR = Mathf.Min(runLowR, overR);
            if (runStrides < 1) return;
            Reach(true, hipL, kneeL, ankleL, overL, runReachL);
            Reach(false, hipR, kneeR, ankleR, overR, runReachR);
        }

        void Reach(bool left, Transform hip, Transform knee, Transform ankle, float over, float low)
        {
            if (low <= 0.002f) return;
            float w = 1f - Mathf.Clamp01((over - low) / (RunReachSpan * ScaleY));
            float pull = Mathf.Min(low * w * w * (3f - 2f * w) * runW, over);          // (never further than the ground: a stride that came up short is not reached through it)
            if (pull > 0.001f) RaiseLeg(hip, knee, ankle, -pull, 0.3f * ScaleY);
        }
    }
}
