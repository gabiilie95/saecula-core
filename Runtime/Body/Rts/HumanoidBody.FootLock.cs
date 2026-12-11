using Ancient.Core;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // OFF BY DEFAULT (ANCIENT_FOOT_LOCK=1 turns it on): the measured gain was not steady enough to ship (a walking corner 0.50 m a metre off, 0.20 to 0.30 on; a jog's corner no better, and the foot IK's swing-pose test failed with it in one run). The planted foot stays planted (plan docs/plans/combat-feel-formations-plan.md 5.1 and 5.2, stage G1; ANCIENT_FOOT_LOCK). The clips play in place and the cadence follows the speed, so on a straight line the
    // foot on the ground holds within 9 cm a metre. A body that TURNS while it moves carries the planted foot round with it: the foot sits a hip's width and a half stride from the root, so a quarter turn
    // swings it over 0.3 to 0.5 m of ground for each metre walked (the corner slide the plan measured). Here a foot that is down (the foot IK's planted weight, HumanoidBody.FootIk) is pinned in the world at the
    // spot and the angle where it came down, by a two-bone solve on its leg, until the clip lifts it (toe-off), or until it is more than a long step from where the clip has it (then it is let go). For the
    // bodies near the camera at the Full level, after the stop step and before the foot IK puts the sole on the ground; the leader's body included. A body that stands still is not touched (the stop step and the
    // turn on the spot own that). Cosmetic and local; no cast, no allocation: two sole reads and a solve for each foot that is down.
    public partial class HumanoidBody
    {
        public static bool FootLockOn = Switches.Bool("ANCIENT_FOOT_LOCK", false, false);
        public static float FlTurnOn = 60f, FlRelease = 0.3f, FlFade = 0.1f, FlYawMax = 90f, FlMinSpeed = 0.4f, FlMaxSpeed = 3.0f, FlPlant = 0.5f;     // degrees a second of turn that takes hold; planted weight to let go, and to count as down; seconds to fade out; degrees of foot yaw held; the paces between which a turn is held (a jog's corner was measured worse with it: 0.31 against 0.25)
        public static int FlMode = Switches.Int("ANCIENT_FOOT_LOCK_MODE", 2);          // (a test switch: 1 plants a foot by the foot IK's own height test over the root, which a swing foot a hand's breadth up passes; 2, the default, by its sole against the lowest the soles have come lately)
        struct FlFoot { public bool held, track; public float x, z, yaw, w; }
        FlFoot flL, flR;
        float flYawPrev, flRate, flBase = float.NaN;
        public float FootLockWeight(bool left) => left ? flL.w : flR.w;
        public static long FootLockSolves;

        // How planted the foot is. The clips stand the planted foot at the height of the body's own ground (the leader rests 8 to 10 cm over the land), so a foot is down when its sole is within a few centimetres of the lowest either foot has been lately.
        float FlPlanted(ref IkLeg f)
        {
            if (FlMode == 1) return f.wLow * f.fade * ikK;
            return (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.015f * ScaleY, 0.045f * ScaleY, f.c0 - flBase))) * f.fade * ikK;
        }

        void FootLockEnd()
        {
            if (!ikOn || !FootLockOn || speedNow < FlMinSpeed || speedNow > FlMaxSpeed || backward) { flL.held = flR.held = false; flL.w = flR.w = 0f; flYawPrev = float.NaN; flBase = float.NaN; return; }
            float s = ScaleY, dt = Time.deltaTime, yaw = transform.eulerAngles.y;
            if (float.IsNaN(flYawPrev) || dt <= 0f) { flYawPrev = yaw; flRate = 0f; }
            flRate = Mathf.Lerp(flRate, Mathf.Abs(Mathf.DeltaAngle(flYawPrev, yaw)) / Mathf.Max(dt, 1e-4f), 1f - Mathf.Exp(-dt / 0.04f)); flYawPrev = yaw;
            float low = Mathf.Min(ikL.c0, ikR.c0);
            flBase = float.IsNaN(flBase) ? low : Mathf.Min(flBase + 0.1f * dt, low);          // (it drifts up a little a second, so a body that has stood on a step does not keep the old floor)
            bool turning = flRate > FlTurnOn;
            FootLockLeg(true, hipL, kneeL, ankleL, ref flL, FlPlanted(ref ikL), turning, s, dt);
            FootLockLeg(false, hipR, kneeR, ankleR, ref flR, FlPlanted(ref ikR), turning, s, dt);
        }

        // A foot that is down follows where the clip has it (a straight gait is the pace gait's own, untouched) until the body begins to turn; from then on, until the clip lifts it, it stays at the spot and the angle
        // it was in the frame before: the leg is solved to it, so a turning body does not carry its planted foot round with it.
        void FootLockLeg(bool left, Transform hip, Transform knee, Transform ankle, ref FlFoot f, float planted, bool turning, float s, float dt)
        {
            if (!SolePoints(left, out Vector3 heel, out Vector3 ball)) return;
            float yawNow = Mathf.Atan2(ball.x - heel.x, ball.z - heel.z) * Mathf.Rad2Deg;
            if (planted < FlRelease)
            {
                if (f.held) { f.w = Mathf.MoveTowards(f.w, 0f, dt / FlFade); if (f.w <= 0f) f.held = false; }
                f.track = false;
                if (!f.held) return;
            }
            else if (!f.held)
            {
                if (planted < FlPlant) { f.track = false; return; }
                if (turning && f.track) { f.held = true; f.w = 1f; }          // (the lock is the position of the frame before)
                else { f.x = ball.x; f.z = ball.z; f.yaw = yawNow; f.track = true; return; }
            }
            if (f.w <= 0f) return;
            float twist = Mathf.Clamp(Mathf.DeltaAngle(yawNow, f.yaw), -FlYawMax, FlYawMax) * f.w;
            Quaternion turn = Quaternion.AngleAxis(twist, Vector3.up);
            Vector3 anim = ankle.position, off = turn * (ball - anim);          // (the ball of the foot is what stays: the ankle goes where it must for that)
            Vector3 goal = new Vector3(Mathf.Lerp(ball.x, f.x, f.w), 0f, Mathf.Lerp(ball.z, f.z, f.w));
            var keep = ankle.rotation;
            SolveTwoBone(hip, knee, ankle, new Vector3(goal.x - off.x, anim.y, goal.z - off.z), knee.position + LegsForward * (0.3f * s), 1f);
            ankle.rotation = Mathf.Abs(twist) > 0.05f ? turn * keep : keep;
            FootLockSolves++;
        }
    }
}
