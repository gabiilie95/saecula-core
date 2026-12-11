using UnityEngine;
using Ancient.Core;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // A crossbow held to the shoulder (docs/MEDIEVAL_UNITS.md). It was carried flat at hip height like a bar, across the body with the prod hanging down. Now the stock's butt is in the pocket of the
    // right shoulder, the stock along the line the man faces and a little up, the right hand on the grip under the stock and the left on the fore-end: the arms are solved onto the weapon after the
    // animator and the fists, and the weapon is put where the right fist closes on it (so a hand that cannot quite reach never leaves it behind). The shot's own clip still plays under it (the body's
    // trunk and legs keep its recoil); the arms are the rig's. It comes in and out over a quarter of a second, and a dead man's arms are let go (BodyVisuals.onDied calls SetAim(null)).
    // Only for the weapon the look tells (OutfitAim: UnitLook weapon Crossbow); the same pose serves the procedural crossbow (the weapon's frame: the butt at the origin, +z along the stock, y up).
    public partial class HumanoidBody
    {
        public static bool AimOn = Switches.Raw("ANCIENT_AIM") != "0";
        // Where the butt rests, from the right shoulder joint, in the body's own axes (right, up, forward; metres at body scale 1), how far the stock is lifted above level (degrees), the grips on
        // the weapon (right and left fist, in the weapon's frame, metres at body scale 1) and the pole the elbows bend toward.
        public static Vector3 AimButt = new Vector3(-0.045f, 0.045f, 0.075f), AimRightGrip = new Vector3(0f, -0.012f, 0.20f), AimLeftGrip = new Vector3(0f, -0.012f, 0.44f);
        public static float AimLift = 4f, AimBlend = 4f;

        Transform aimTool; float aimW; bool aimGripSaved; float aimLeftGrip;
        Transform aShoulderR, aElbowR, aWristR, aShoulderL, aElbowL, aWristL;

        public bool Aiming => aimTool != null && aimW > 0f;

        // The tool to hold at the shoulder (the weapon's root), or null to let go.
        public void SetAim(Transform tool)
        {
            if (tool == null && aimTool != null) { aimTool = null; if (aimGripSaved) { SetGrip(Hand.Left, aimLeftGrip); aimGripSaved = false; } return; }
            if (tool == null) return;
            aimTool = tool;
            if (!aimGripSaved) { aimLeftGrip = gripTarget[(int)Hand.Left]; aimGripSaved = true; }
            SetGrip(Hand.Left, 0.8f);
        }

        void ApplyAim()
        {
            bool want = aimTool != null && AimOn && aimTool.gameObject.activeInHierarchy && !mounted && !InWork && !holding && workLen <= 0f;
            aimW = Mathf.MoveTowards(aimW, want ? 1f : 0f, Time.deltaTime * AimBlend);
            if (aimTool == null || aimW <= 0f) return;
            if (aShoulderR == null)
            {
                aShoulderR = Bone(HumanBodyBones.RightUpperArm); aElbowR = Bone(HumanBodyBones.RightLowerArm); aWristR = Bone(HumanBodyBones.RightHand);
                aShoulderL = Bone(HumanBodyBones.LeftUpperArm); aElbowL = Bone(HumanBodyBones.LeftLowerArm); aWristL = Bone(HumanBodyBones.LeftHand);
            }
            if (aShoulderR == null || aElbowR == null || aWristR == null || aShoulderL == null) return;
            float s = ScaleY;
            var bodyRot = transform.rotation;
            Vector3 right = bodyRot * Vector3.right, up = bodyRot * Vector3.up, fwd = bodyRot * Vector3.forward;
            // the stock's pose: forward and a little up, the way the man faces
            Quaternion rot = Quaternion.LookRotation(Quaternion.AngleAxis(-AimLift, right) * fwd, up);
            Vector3 butt = aShoulderR.position + (right * AimButt.x + up * AimButt.y + fwd * AimButt.z) * s;
            Vector3 gripR = butt + rot * (AimRightGrip * s);
            // the right arm onto the grip
            Vector3 toFist = FistMiddle(false) - aWristR.position;
            Vector3 pole = aElbowR.position + (right * 0.5f - up * 0.6f - fwd * 0.2f) * s;
            SolveTwoBone(aShoulderR, aElbowR, aWristR, gripR - toFist, pole, aimW);
            // the weapon where the fist is
            Vector3 fist = FistMiddle(false);
            Quaternion pose = Quaternion.Slerp(aimTool.rotation, rot, aimW);
            aimTool.rotation = pose;
            aimTool.position = fist - pose * (AimRightGrip * s);
            // the left hand on the fore-end
            if (aShoulderL != null && aElbowL != null && aWristL != null)
            {
                Vector3 target = aimTool.TransformPoint(AimLeftGrip);
                Vector3 aim = target - (aWristL.position - aElbowL.position).normalized * 0.07f * s;
                Vector3 poleL = aShoulderL.position - up * 0.5f - right * 0.35f + fwd * 0.1f;
                SolveTwoBone(aShoulderL, aElbowL, aWristL, aim, poleL, aimW);
            }
        }
    }
}
