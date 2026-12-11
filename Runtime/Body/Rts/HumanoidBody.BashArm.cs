using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // The shield arm let go of the guard for a bash that plays the pack's shield strike (IP_attack_08, Combat/BodyVisuals.BashKick.cs): the guard and the carry normally hold the left arm on the board by IK
    // (HumanoidBody.Guard), which hid the clip's own left-arm drive. For the length of the bash the board rides on the forearm the clip moves; it comes back to the guard's hold over `fall` seconds after the
    // follow-through. One comparison a frame while no bash is on. ANCIENT_COMBAT_BASH_ARM=0 keeps the guard's hold (the board driven by HumanoidBody.ShieldPush alone).
    public partial class HumanoidBody
    {
        public static bool BashArmOn = Switches.Bool("ANCIENT_COMBAT_BASH_ARM", true, false);
        float bashArmAt = -1f, bashArmRise, bashArmHold, bashArmFall;

        // `rise` seconds to let go, free until `hold` seconds after the start, `fall` seconds to take the board back.
        public void BashArm(float rise, float hold, float fall)
        {
            if (!BashArmOn) return;
            bashArmAt = Time.time; bashArmRise = Mathf.Max(0.04f, rise); bashArmHold = Mathf.Max(bashArmRise, hold); bashArmFall = Mathf.Max(0.05f, fall);
        }

        // The clip's wind-up draws the board back to the chest, and on the move the trunk under it is the gait's, not the lunge the clip was filmed with: the board's middle went 5 cm behind the chest bone mid wind-up
        // while he jogged (playprofile_moveblows, jog_bash). While the clip's arm carries the board it is kept at least BashClearChest ahead of the chest bone (the fist goes with it: the same two-bone solve the guard uses,
        // the elbow where it is). Nothing is done while the board is clear of it. Called by ApplyGuard when the board is seen.
        public static float BashClearChest = 0.10f;
        Transform bcChest;
        void BashArmClear(float free)
        {
            if (free <= 0f || shieldDropped || guardShield == null || gUpper == null || gFore == null || gWrist == null) return;
            if (bcChest == null) bcChest = Bone(HumanBodyBones.Chest) ?? gNeck;
            if (bcChest == null) return;
            float scale = Mathf.Max(0.1f, transform.lossyScale.y);
            float z = Vector3.Dot(guardShield.position - bcChest.position, transform.forward) / scale;
            if (z >= BashClearChest) return;
            Vector3 push = transform.forward * ((BashClearChest - z) * scale * free);
            SolveTwoBone(gUpper, gFore, gWrist, gWrist.position + push, gFore.position, 1f);
        }

        // 0: the guard holds the arm; 1: the clip's arm carries the board.
        public float BashArmFree
        {
            get
            {
                if (bashArmAt < 0f) return 0f;
                float t = Time.time - bashArmAt;
                if (t >= bashArmHold + bashArmFall) { bashArmAt = -1f; return 0f; }
                if (t < bashArmRise) return Mathf.SmoothStep(0f, 1f, t / bashArmRise);
                if (t <= bashArmHold) return 1f;
                return 1f - Mathf.SmoothStep(0f, 1f, (t - bashArmHold) / bashArmFall);
            }
        }
    }
}
