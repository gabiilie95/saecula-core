using UnityEngine;

namespace Ancient.Rts
{
    // Soldiers and townsfolk lean into a start, back out of a stop and into a turn (ANCIENT_NPC_LEAN; the rules and the numbers: Rts/NpcLeanRules.cs; docs/plans/npc-lean-old-walk.md). Worked out where the
    // body learns its pace (HumanoidBody.Advance, so with the summed time of a body the animation levels work out every second frame), from its smoothed ground speed and the drawn figure's own yaw (the
    // figure turns behind its unit: HumanoidBody.Loco2), and written into the lean the leader's controller writes for him (HumanoidBody.Lean shows it on the spine, the chest and the upper chest).
    // Who: every body but the leader's (his controller keeps writing his own: Combat/CommanderController.Inertia) and the dev tools' exempt ones, on foot, near the camera and seen, at the Full animation
    // level (HumanoidBody.L2Near, the rule of locomotion pass 2). At work, in an action or dying the lean eases out. With the switch on this takes the place of locomotion pass 2's own start, stop and
    // curve lean (HumanoidBody.ApplyL2Lean keeps the stoop under a load and the head's turn): that one had no dead zone and no cap on its rate, and bowed forward at a stop.
    // Cosmetic and local: bones only, after the animator; nothing of the unit's place or facing, the hits, the wire or a save.
    public partial class HumanoidBody
    {
        NpcLeanRules.State nl;
        float nlPrevYaw;
        bool nlOwned;                                           // the lean fields hold this layer's numbers (so it is this layer that clears them)

        public float NpcLeanForwardNow => nl.f;
        public float NpcLeanSideNow => nl.s;
        public bool NpcLeanOwned => nlOwned;

        void NpcLeanDrop(bool clear)
        {
            if (nlOwned && clear) { leanForward = 0f; leanSide = 0f; }
            nlOwned = false; nl = default;
        }

        // From Advance, after the legs (the smoothed speed and the figure's turn are this frame's).
        void NpcLeanTick(float dt)
        {
            if (L2Leader) { if (nlOwned) NpcLeanDrop(!legsFollow && idleRole != IdleRole.Leader); return; }          // (the leader's lean is his controller's: not touched)
            if (!NpcLeanRules.On || mounted || !L2Near() || climbWeight > 0.01f) { if (nlOwned) NpcLeanDrop(true); return; }
            if (dt <= 0f) return;
            float yaw = transform.eulerAngles.y;
            float rate = nl.init ? Mathf.DeltaAngle(nlPrevYaw, yaw) / dt : 0f;
            nlPrevYaw = yaw;
            NpcLeanRules.Step(ref nl, smoothSpeed, rate, dt, !Acting && !InWork);
            leanForward = nl.f; leanSide = nl.s; nlOwned = true;
        }
    }
}
