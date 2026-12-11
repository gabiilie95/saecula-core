using Ancient.Core;
using Ancient.Rts;
using UnityEngine;

namespace Ancient.Combat
{
    // The leader's own poses for the eyes (docs/CAMERA.md "Poses"; owner's play of 2026-11-08). The figure's poses were made to be seen from outside: from the eyes the shield held up in a guard was half the
    // picture, the drawn bow's limbs and the nocked arrow covered the aim, and the fists of the guard with the weapon away stood 37 degrees under the line of sight, out of the view. These are the poses as the
    // eyes want them, used only while the first person is on and the body is the leader's (For): the shield held lower and out to the left, the drawn bow turned to the left of the aim, the
    // fists raised into the lower part of the view. Everything here is where a bone or the shield is put; nothing of it is read back by the rules: the block is a state and an arc of the body's facing (Combatant.GuardCovers),
    // the arrow leaves from where the unturned pose would have loosed it (BowRig.LaunchPoint takes the turn off), the hit areas are the capsules, so the hit resolution, the guard's arc, the saves and the wire are as
    // they were. Cost: a few vector sums a frame while the eyes are in use; the bow's turn is one angle.
    public static class FirstPersonPose
    {
        // The shield, in the body's frame at scale 1 (x right, y up, z forward; as HumanoidBody.GuardAt): the middle of the board, the turn of its face to the right and the lean of its top back.
        public static Vector3 GuardAt = new Vector3(-0.22f, 1.1f, 0.42f), CarryAt = new Vector3(-0.36f, 0.84f, 0.26f);
        public static float GuardYaw = 35f, GuardLean = 8f, CarryYaw = 14f, CarryLean = 12f;

        // The drawn bow: the body is turned this many degrees left of the mark while a draw is held.
        public static float BowTurn = 30f;

        // The fists of the guard with the weapon away, from the middle of the eyes (x right, y up, z forward), in the body's frame at scale 1.
        public static Vector3 FistLeft = new Vector3(-0.18f, -0.10f, 0.32f), FistRight = new Vector3(0.18f, -0.12f, 0.30f);

        // The pose is the eyes' now: the first person is in use and it is this body's eyes.
        public static bool For(HumanoidBody b)
        {
            var e = OnFootHost.Eyes;          // (the first-person camera as the body sees it: Rts/OnFootHost.cs)
            return b != null && e != null && e.Active && e.IsEyesOf(b);
        }

        // From HumanoidBody.ApplyGuard: the pose numbers of the carry and of the guard, for the eyes.
        public static void Shield(HumanoidBody b, ref Vector3 carryAt, ref float carryYaw, ref float carryLean, ref Vector3 guardAt, ref float guardYaw, ref float guardLean)
        {
            if (!For(b)) return;
            carryAt = CarryAt; carryYaw = CarryYaw; carryLean = CarryLean;
            guardAt = GuardAt; guardYaw = GuardYaw; guardLean = GuardLean;
        }

        // From HumanoidBody.ApplyFistGuard: where the two fists go, in the world (false: the body's own places).
        public static bool Fists(HumanoidBody b, out Vector3 left, out Vector3 right)
        {
            left = right = Vector3.zero;
            if (!For(b)) return false;
            var eyes = OnFootHost.Eyes;
            Vector3 eye = eyes.EyeRaw();
            var frame = Quaternion.Euler(0f, eyes.Yaw, 0f);
            float s = Mathf.Max(0.1f, b.transform.lossyScale.y);
            left = eye + frame * (FistLeft * s); right = eye + frame * (FistRight * s);
            return true;
        }

        // From BowRig.LateUpdate with the draw `aim` (0 to 1): how many degrees further to the left of the aim the body is turned, by that share. The drawn bow is held on the line from the nock to the grip, and
        // the body is turned so that this line points at the mark: from the eyes the grip and the limbs then stand on the view's middle, 0.5 m off. Turned a little left of the mark the bow, the arm and the
        // nocked arrow stand in the left of the view, the eye over the arrow. The arrow still leaves for the sight's point (BowRig.LaunchPoint takes the turn off the place it leaves from).
        public static float BowYaw(HumanoidBody b, float aim)
        {
            if (!For(b)) return 0f;
            return -BowTurn * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(aim * 1.2f));
        }
    }
}
