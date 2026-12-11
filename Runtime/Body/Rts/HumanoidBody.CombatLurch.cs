using UnityEngine;

namespace Ancient.Rts
{
    // The lurch of a stance's steps given back (Rts/CombatClips.Lurch.cs has the tables and the reason). A pack's guarded steps are shuffles: the body goes forward in two unequal pushes and all but
    // stops between them, and the clips were downloaded stepping in place, so that travel is gone and the game carries the body along at one even pace: the foot it stands on slides by the difference
    // (0.17 to 0.29 m for each metre behind the leader's shield, whatever his pace). The body's place against an even travel was measured through each loop off its planted feet
    // (Editor/CombatClipReport.cs, the CCRL lines); here the hips are put that far ahead of or behind the unit (a few centimetres), in the body's own frame, after the animator and before every other
    // fix of the pose, so the feet, the shield and the arms are solved on the body where it now is. The unit, the camera and the hit test do not move.
    // A sum of two table reads for each loop that plays (HumanoidBody.CombatLoco) and one vector added to one bone; nothing for a body without a set.
    public partial class HumanoidBody
    {
        float[][] cLurch;                 // by the set's loop: its table, or null
        Transform cLurchHips;
        Vector2 cLurchNow;                // metres in the body's frame (x to the right, y ahead), this frame

        public Vector2 CombatLurchNow => cLurchNow;

#if UNITY_EDITOR
        internal void RebuildCombatForTests() { if (cBuilt != null) BuildCombat(cBuilt); }          // (the set's loops read their rows again: the tuning harness of the section swordside)
#endif

        void ApplyCombatLurch()
        {
            if (cLurchNow.x == 0f && cLurchNow.y == 0f) return;
            if (cLurchHips == null) cLurchHips = Bone(HumanBodyBones.Hips);
            var hips = cLurchHips;
            if (hips != null) hips.position += transform.rotation * new Vector3(cLurchNow.x, 0f, cLurchNow.y);
        }
    }
}
