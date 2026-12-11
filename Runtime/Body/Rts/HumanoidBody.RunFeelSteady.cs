using Ancient.Core;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // The leader's weapon arm on the grounded run (job lrs; the owner, 2026-11-15: "one handed sword keeps swerving"; changelog.d/leader-run-sword.md). The grounded loop (`HumanM@Run01_Forward`, 0.29.0) is a
    // civil run: its right arm swings 128 degrees with the elbow bending and the wrist turning, so a sword in that fist drew an arc of 100 degrees up and down and 56 sideways, turning 7 degrees every
    // frame (0.28.0's sword run, whose weapon arm was all but still: 25 and 35 degrees, 2.3 a frame). The run feel only took 70% of the swing out of the upper arm. Here the whole arm (upper arm, forearm
    // and hand, each as it points in the BODY's frame, so that the chest's twist and rock do not carry it) is held where the loop has it on average over a stride, so the blade keeps the way it points.
    // Only the leader's right arm with a sword in the fist (the sword stance), only while the grounded run plays: every other gait and weapon is as it was. ANCIENT_RUN_STEADY=0: the 70% damp as before.
    // Cosmetic, local, no allocation.
    public partial class HumanoidBody
    {
        public static bool RunSteadyOn = Switches.Raw("ANCIENT_RUN_STEADY") != "0";
        public static float RunSteadyShare = 0.9f, RunSteadyTau = 0.35f;          // the share of the swing taken out, and the seconds the mean is taken over (a stride is 0.6)
        Quaternion rsU, rsF, rsH; bool rsInit;

        // From ApplyRunFeel with `free` the weight of the run's arms; the transforms are the right arm's. Top down, each bone as the bones above it have left it: a comparison and three slerps.
        void RunSteadyArm(Transform upper, Transform fore, Transform hand, float free, float share = -1f)
        {
            float k = 1f - Mathf.Exp(-Time.deltaTime / (JogOnMocap ? MocapSet.SteadyTau : RunSteadyTau));          // (the capture's run strides 0.57 s: the mean is taken over longer than the old 0.35 so it does not follow the swing)
            float g = Mathf.Clamp01(free * (share < 0f ? RunSteadyShare : share));
            Quaternion root = transform.rotation, inv = Quaternion.Inverse(root);
            RunSteadyBone(upper, ref rsU, root, inv, k, g, !rsInit);
            RunSteadyBone(fore, ref rsF, root, inv, k, g, !rsInit);
            RunSteadyBone(hand, ref rsH, root, inv, k, g, !rsInit);
            rsInit = true;
        }

        static void RunSteadyBone(Transform bone, ref Quaternion mean, Quaternion root, Quaternion inv, float k, float g, bool first)
        {
            Quaternion now = inv * bone.rotation;
            mean = first ? now : Quaternion.Slerp(mean, now, k);
            bone.rotation = root * Quaternion.Slerp(now, mean, g);
        }

        // The shoulders' roll about their own mean, damped on the grounded run (the loop rocks them 10.5 degrees peak to peak; the civil run of 0.28.0 13): the back is turned about the way he faces by
        // the share of the roll's difference from its mean (eased over a stride), shared up the back as the lean is.
        public static float RunGroundedRollDamp = 0.4f;
        float rsRollMean; bool rsRollInit;
        void RunGroundedRoll(float w, Vector3 fwd, Vector3 up, float damp, float twistDamp = 0f)
        {
            if (twistDamp > 0f) RunJogTwist(w, fwd, up, twistDamp);
            if (damp <= 0f || rfArmRT == null || rfArmLT == null || rfSpine == null) return;
            Vector3 line = TrunkPoint(rfArmRT.position, 8) - TrunkPoint(rfArmLT.position, 7);
            float roll = Mathf.Asin(Mathf.Clamp(Vector3.Dot(line, up) / Mathf.Max(1e-4f, line.magnitude), -1f, 1f)) * Mathf.Rad2Deg;
            if (!rsRollInit) { rsRollInit = true; rsRollMean = roll; }
            else rsRollMean = Mathf.Lerp(rsRollMean, roll, 1f - Mathf.Exp(-Time.deltaTime / 0.6f));
            float turn = -(roll - rsRollMean) * damp * Mathf.Clamp01(w);          // (a turn about the forward axis by plus the angle lifts the right side)
            if (Mathf.Abs(turn) < 0.02f) return;
            bool upper = rfUpper != null;
            Rotate(HumanBodyBones.Spine, fwd, turn * (upper ? 0.5f : 0.6f));
            if (rfChest != null) Rotate(HumanBodyBones.Chest, fwd, turn * (upper ? 0.3f : 0.4f));
            if (upper) Rotate(HumanBodyBones.UpperChest, fwd, turn * 0.2f);
        }

        // Job fsj (the owner, 2026-11-16: the sword jog's shoulders 'moving a lot'): the shoulder line's yaw about its own mean, damped as the roll is, on the armed jog (the unarmed jog's own twist is half that of the sword run's loop).
        public static float RunJogTwistDamp = 0.5f;
        float rsTwistMean; bool rsTwistInit;
        void RunJogTwist(float w, Vector3 fwd, Vector3 up, float damp)
        {
            if (rfArmRT == null || rfArmLT == null || rfSpine == null) return;
            Vector3 line = TrunkPoint(rfArmRT.position, 8) - TrunkPoint(rfArmLT.position, 7), right = Vector3.Cross(up, fwd);
            float yaw = Mathf.Atan2(Vector3.Dot(line, fwd), Vector3.Dot(line, right)) * Mathf.Rad2Deg;
            if (!rsTwistInit) { rsTwistInit = true; rsTwistMean = yaw; }
            else rsTwistMean += Mathf.DeltaAngle(rsTwistMean, yaw) * (1f - Mathf.Exp(-Time.deltaTime / 0.6f));
            float turn = Mathf.DeltaAngle(rsTwistMean, yaw) * damp * Mathf.Clamp01(w);
            if (Mathf.Abs(turn) < 0.02f) return;
            bool upper = rfUpper != null;
            Rotate(HumanBodyBones.Spine, up, turn * (upper ? 0.5f : 0.6f));
            if (rfChest != null) Rotate(HumanBodyBones.Chest, up, turn * (upper ? 0.3f : 0.4f));
            if (upper) Rotate(HumanBodyBones.UpperChest, up, turn * 0.2f);
        }
    }
}
