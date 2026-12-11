using Ancient.Core;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // The Roman leader's guard stance (the melee reference pass, docs/MELEE_FEEL.md, docs/plans/melee-reference-findings.md): with the sword out and the shield up he stands as the legionary reconstructions
    // teach it (Contubernium 4:16, Legio V Macedonica): side-on to the foe, the shield shoulder to the front, the head still toward him, the sword hand drawn back to the hip behind the shield. RECONSTRUCTED
    // (the feet are contested by another expert, so the legs are left to the walk and the feet). An additive pose after the animator and the lean, a turn of the back and one solve of the sword arm,
    // blended in and out with the guard; nothing but the leader (BodyVisuals.Guard sets `romanStance`) and nothing without the shield. ANCIENT_ROMAN_STANCE=0 puts it away.
    public partial class HumanoidBody
    {
        public static bool RomanStanceOn = Switches.Raw("ANCIENT_ROMAN_STANCE") != "0";
        public static float StanceTurn = 22f;                        // degrees the back turns to the right of the foe (the shield shoulder comes forward), shared over the spine, the chest and the upper chest
        public static float StanceHead = 0.85f;                      // how much of it the neck and head turn back, so that he still looks at the foe
        public static Vector3 StanceHand = new Vector3(0.27f, 1.0f, 0.10f);       // the sword fist, in the body's own frame (x right, y up, z forward; metres at body scale 1): at the hip, a little forward of it
        public static float StanceHandWeight = 0.75f, StanceBlend = 0.22f;
        public bool romanStance;                                     // set by BodyVisuals.Guard for a Roman leader with a gladius and a shield
        float stanceW;

        void ApplyStance()
        {
            if (!romanStance && stanceW <= 0f) return;
            bool want = RomanStanceOn && romanStance && guardGoal > 0f && !mounted && !shieldDropped && !SideOnWanted;          // (the side-on sword set stands side-on by its own clips: HumanoidBody.SwordSide)
            stanceW = Mathf.MoveTowards(stanceW, want ? 1f : 0f, Time.deltaTime / Mathf.Max(0.01f, StanceBlend));
            if (stanceW <= 0.001f) return;
            float t = StanceTurn * stanceW;
            bool upper = Bone(HumanBodyBones.UpperChest) != null;
            Vector3 up = transform.up;
            Rotate(HumanBodyBones.Spine, up, t * (upper ? 0.4f : 0.5f));
            Rotate(HumanBodyBones.Chest, up, t * (upper ? 0.35f : 0.5f));
            if (upper) Rotate(HumanBodyBones.UpperChest, up, t * 0.25f);
            Rotate(HumanBodyBones.Neck, up, -t * StanceHead * 0.5f);
            Rotate(HumanBodyBones.Head, up, -t * StanceHead * 0.5f);
            Transform ua = Bone(HumanBodyBones.RightUpperArm), fa = Bone(HumanBodyBones.RightLowerArm), hand = Bone(HumanBodyBones.RightHand);
            if (ua == null || fa == null || hand == null) return;
            float scale = Mathf.Max(0.1f, transform.lossyScale.y);
            Vector3 fist = transform.TransformPoint(StanceHand);
            Vector3 aim = fist - (hand.position - fa.position).normalized * 0.07f * scale;               // (the wrist a little short of the middle of the fist, as the shield arm's solve has it)
            Vector3 pole = ua.position + transform.TransformDirection(new Vector3(0.5f, -0.4f, -0.5f));
            SolveTwoBone(ua, fa, hand, aim, pole, StanceHandWeight * stanceW);
        }
    }
}
