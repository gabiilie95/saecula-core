using UnityEngine;

namespace Ancient.Rts
{
    // The testudo's roof (BattleExtras, Rts/Squad.Testudo.cs): the shield held over the head by the raised left arm, flat, its outer face up, tilted a little to shed what falls on it. The arm is the guard's own (the same
    // solve to the grip, so the fist is on the handle and the board rests about a hand above the helmet); only the place and the turn of the board are asked for here, blended in and out.
    public partial class HumanoidBody
    {
        public static Vector3 RoofAt = new Vector3(-0.04f, 1.9f, 0.1f);          // the middle of the board, in the body's own frame
        public static float RoofTilt = 6f, RoofBlend = 0.3f;
        float roofGoal, roofW;
        public bool RoofUp => roofW > 0.01f;
        public bool RoofWanted => roofGoal > 0f;
        public float RoofWeight => roofW;
        public float GuardWeightNow => guardW;

        public void SetRoof(bool on) { roofGoal = on ? 1f : 0f; if (on) guardGoal = 1f; }

        // Called from ApplyGuard with the place and turn the guard has made; returns them moved toward the roof by how far it is raised.
        void RoofShield(ref Vector3 middle, ref Quaternion pose)
        {
            if (roofGoal <= 0f && roofW <= 0f) return;
            roofW = Mathf.MoveTowards(roofW, roofGoal, Time.deltaTime / Mathf.Max(0.05f, RoofBlend));
            if (roofW <= 0f) return;
            Vector3 up = transform.up, fwd = transform.forward;
            Vector3 face = Quaternion.AngleAxis(-RoofTilt, Vector3.Cross(up, fwd)) * up;          // (outer face up, leaning a little toward the front)
            Vector3 along = Vector3.ProjectOnPlane(fwd, face).normalized;          // (the board's length runs along the way he faces)
            Vector3 across = Vector3.Cross(-face, along);
            var roof = Quaternion.LookRotation(across, along);
            middle = Vector3.Lerp(middle, transform.TransformPoint(RoofAt), roofW);
            pose = Quaternion.Slerp(pose, roof, roofW);
        }
    }
}
