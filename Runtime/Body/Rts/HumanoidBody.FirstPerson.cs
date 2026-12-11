using UnityEngine;

namespace Ancient.Rts
{
    // The leader's body as the eyes see it (Combat/FirstPersonPose.cs). The shield hangs from the left forearm, and the fist guard with the weapon away lifts that forearm: the board came up with the fist, into the lower
    // left of the view and in front of the fist itself. Seen from the eyes the board is put back where the carried shield stands while the fists are up. Visual only (the guard's arc and share are the rules'), and only
    // for the leader's own eyes: the third person has the board go with the fist as it did.
    public partial class HumanoidBody
    {
        // From ApplyFistGuard once the fists are placed: `w` is how far the guard is up (0 to 1).
        void ParkShieldForFists(float w)
        {
            if (guardShield == null || shieldDropped || mounted || w < 0.001f || !Ancient.Combat.FirstPersonPose.For(this)) return;
            guardShield.GetPositionAndRotation(out var p, out var r);
            Vector3 at = transform.TransformPoint(Ancient.Combat.FirstPersonPose.CarryAt + shieldAtBias);
            Quaternion pose = ShieldPose(Ancient.Combat.FirstPersonPose.CarryYaw + shieldYawBias, Ancient.Combat.FirstPersonPose.CarryLean);
            guardShield.SetPositionAndRotation(Vector3.Lerp(p, at, w), Quaternion.Slerp(r, pose, w));
        }

        // The board is not glued to the left fist while the eyes see the fists up (ShieldWork's glue puts the handle in that fist).
        bool EyesFistsUp => fistW > 0.01f && Ancient.Combat.FirstPersonPose.For(this);
    }
}
