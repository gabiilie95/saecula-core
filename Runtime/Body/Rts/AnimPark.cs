using Ancient.Core;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // Performance pass 8, lever 1 (docs/plans/perf-pass-4-findings.md): parked animators. A body at the Off level (drawn as one far mesh) or one nobody sees has no graph running (AnimLod), but its Animator
    // component is still in the engine's update list: pass 7 measured about 10 ms of main thread for 1,312 people's animators, most of it for the 800 whose graphs were already stopped, so a stopped
    // animator still costs a few microseconds a frame. Here such a body's Animator is switched off (enabled = false) and back on when the body is seen again, is Full, is woken, dies or the levels go.
    // Nothing reads a pose from a parked body: its bones keep the pose they had (a disabled Animator does not write or reset them), a load or weapon on a hand bone stays on the hand, and the first worked-out
    // frame after the unpark writes the pose as the culled animator did. ANCIENT_ANIMPARK=0 is the pass 7 way exactly (animators stay enabled); in a batch test run it is off unless asked.
    public static partial class AnimLod
    {
        public static bool Park = Switches.Bool("ANCIENT_ANIMPARK", true, false);
        public static int Parked, Unparked;          // running totals (the census and the tests)
        public static int ParkedNow;                 // animators parked at this moment (people and beasts)

        // Lever 1b: a body the rules keep Full (nearest to the camera, a fight, selected, the leader's retinue) is Full only within CapM of the camera; beyond it Mid. A body at the Far level 60 m or more
        // from the camera is worked out every FarEvery + FarExtra frames. The leader and riders stay Full whatever the distance. ANCIENT_ANIMCAP=0: the pass 7 levels exactly.
        public static bool Cap = Switches.Bool("ANCIENT_ANIMCAP", true, false);
        public static float CapM = Switches.Float("ANCIENT_ANIMCAP_M", 36f);
        public static float FarThinM = 60f;
        public static int FarExtra = 2;
        // Performance pass 9, lever 1: a budget on running graphs. A seen Mid or Far body whose turn comes (frame % every) is worked out only while fewer than Budget such graphs have run this frame; the rest wait one
        // frame (a body is never kept longer than MaxGap). Between worked-out frames a seen Far body (a gap of four frames or more) has its Animator switched off, on again on the frame before it is due, so it is
        // not in the engine's update list for the three frames between. ANCIENT_ANIMBUDGET=0: the pass 8 way exactly (no budget, no gap parking).
        public static bool BudgetOn = Switches.Bool("ANCIENT_ANIMBUDGET", false, false);
        public static int Budget = Switches.Int("ANCIENT_ANIMBUDGET_N", 120);
        public static int BudgetUsed, BudgetFrame = -1, Deferred, GapParked;          // graphs run in this frame; bodies that waited, and gap parkings (running totals, the census and the tests)
        public static bool BudgetOpen()
        {
            int f = Time.frameCount;
            if (BudgetFrame != f) { BudgetFrame = f; BudgetUsed = 0; }
            return BudgetUsed < Mathf.Max(1, Budget);
        }
        public static int CappedFull;                // bodies the cap took from Full at the last level tick (a census number)
    }

    public partial class HumanoidBody
    {
        bool animParked;
        public bool AnimParked => animParked;

        // Called by LodGate once it knows whether the body is at a level that works no pose out this frame.
        void ParkTick(bool want)
        {
            if (want)
            {
                if (animParked || !AnimLod.Park || animator == null || !animator.enabled) return;
                animator.enabled = false; animParked = true; AnimLod.Parked++; AnimLod.ParkedNow++;
            }
            else if (animParked) Unpark();
        }

        void Unpark()
        {
            if (!animParked) return;
            animParked = false; AnimLod.Unparked++; AnimLod.ParkedNow--;
            if (animator != null) animator.enabled = true;
        }

        void ParkGone() { if (animParked) { animParked = false; AnimLod.ParkedNow--; } }
    }
}
