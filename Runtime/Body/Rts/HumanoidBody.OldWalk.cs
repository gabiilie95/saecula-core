using Ancient.Data;
using UnityEngine;

namespace Ancient.Rts
{
    // The old walk stooped (ANCIENT_OLD_WALK; the rule and the numbers: Rts/OldWalkRules.cs; docs/plans/npc-lean-old-walk.md). The bearing layer (HumanoidBody.Folk) asks here how many degrees an old
    // townsperson is bent now, and up to what pace the layer runs at all; for everybody else, and with the switch off, both answers are the layer's own (his stoop, the cut at 2.2 m/s). Only townsfolk
    // have traits, so a soldier is never old here, and the layer's other rules stand (the civil stance, no tool's stroke, no load's clip, near the camera at the Full level).
    public partial class HumanoidBody
    {
        float owDeg;
        int owFrame = -1000;

        bool OldWalkTakes => OldWalkRules.On && folkOld && folkStoop > 0f && TownsfolkTraits.On;

        // His standing loop is a stooped one (the Village Life idle).
        bool OldClipStands()
        {
            string n = LoopNameOf(Stance.Civil, 0);
            return n != null && n.IndexOf("Stoop", System.StringComparison.Ordinal) >= 0;
        }

        // m/s of cadence above which the bearing is off.
        float FolkRunCut => OldWalkTakes ? OldWalkRules.RunAt : OldWalkRules.OldCut;

        // Degrees the bearing bends him at full weight, this frame.
        float FolkBendDeg(float dt)
        {
            if (!OldWalkTakes) return folkStoop;
            float want = OldWalkRules.Bend(folkStoop, OldClipStands(), cadenceSpeed);
            int frame = Time.frameCount;
            owDeg = frame - owFrame > 1 || dt <= 0f ? want : Mathf.Lerp(owDeg, want, 1f - Mathf.Exp(-dt / OldWalkRules.Ease));          // (the layer was off: at once)
            owFrame = frame;
            return owDeg;
        }

        // For the tests: how much of his standing stoop shows now (1: the stooped idle itself, or the bearing's whole bend; 0.7: the walk's share).
        public float FolkStoopShare
        {
            get
            {
                if (!TownsfolkTraits.On || folkStoop <= 0f) return 0f;
                bool clip = OldClipStands();
                if (clip && cadenceSpeed < 0.25f && ClipStoops()) return stance == Stance.Civil ? stanceWeight[(int)Stance.Civil] : 0f;
                float r = OldWalkRules.StandRef(folkStoop, OldWalkTakes && clip);
                return r > 0f ? FolkBentLast / r : 0f;
            }
        }
        public bool FolkClipStands => OldClipStands();
    }
}
