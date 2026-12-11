using Ancient.Core;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // A rider who rides (leader animation pass, docs/plans/leader-anim-audit.md; measured by the shot set `leaderaudit`, 2026-12-07).
    // The seat is a fixed pose (the thighs and calves set by hand, HumanoidBody.LateUpdate) and the seat's height follows the horse's back (HumanoidBody.Ride), but nothing else of the rider moved:
    // at the trot and the gallop no bone of the leader turned more than 0.1 degree in four seconds, a statue carried up and down. Here, after the seat is set, the trunk goes with the horse:
    //   * forward into the gallop (RideLeanGallop degrees from RideLeanFrom to RideLeanFull m/s) and into a start, back into a stop (by how the pace changes);
    //   * a nod with every beat of the gait: as the back comes up under him the trunk tips forward a little and the elbows give (by the back bone's own speed up and down);
    //   * into a turn (by how fast the horse turns);
    //   * standing, he breathes and his weight drifts a little;
    // and the head is kept nearly level through all of it (RideHeadKeep), the upper arms hang back by most of the trunk's lean so the hands stay near the withers.
    // Every rider near enough to have his pose worked out this frame (the leader and the horsemen alike). Cosmetic and local; a dozen filtered numbers and at most nine bone turns for a rider.
    // Off with ANCIENT_RIDER_LIFE=0: the still seat, as before.
    public partial class HumanoidBody
    {
        public static bool RideLifeOn = Switches.Bool("ANCIENT_RIDER_LIFE", true, false);          // on in play, off in a batch run unless 1 (the riders' pictures and the attach checks were made on the still seat)
        public static float RideLeanGallop = 9f, RideLeanFrom = 4.2f, RideLeanFull = 7f, RideAccelLean = 1.1f, RideAccelMax = 5f, RideBobPitch = 12f, RideBobMax = 4.5f,
                            RideTurnRoll = 0.05f, RideRollMax = 7f, RideHeadKeep = 0.65f, RideArmKeep = 0.7f, RideElbowGive = 30f, RideElbowMax = 6f, RideBreath = 1.1f, RideSway = 1.2f;

        Vector3 rlPrevPos; float rlPrevYaw, rlPrevBack, rlSpeedRaw, rlSpeed, rlAccel, rlYawRate, rlVy, rlPhase; bool rlHave;
        /// <summary>The trunk's lean forward and to the side that the ride puts on this frame, in degrees (0 with the switch off or on foot): for the tests.</summary>
        public float RideLifePitch { get; private set; }
        public float RideLifeRoll { get; private set; }

        static void RlTurn(Transform b, Vector3 axis, float degrees) { if (b != null && degrees != 0f) b.rotation = Quaternion.AngleAxis(degrees, axis) * b.rotation; }

        // From LateUpdate, after the seat's legs are set (a mounted body only).
        void ApplyRideLife()
        {
            RideLifePitch = RideLifeRoll = 0f;
            float dt = Time.deltaTime;
            if (!RideLifeOn || dt < 1e-5f) { rlHave = false; return; }
            Transform root = transform.root;
            Vector3 p = root.position; float yaw = root.eulerAngles.y;
            float back = rideBack != null ? rideBack.position.y - p.y : 0f;
            Vector3 d = p - rlPrevPos; d.y = 0f;
            float sp = d.magnitude / dt;
            if (!rlHave || sp > 25f)          // (the first frame in the saddle, or he was put somewhere else: nothing to go by yet)
            {
                rlPrevPos = p; rlPrevYaw = yaw; rlPrevBack = back; rlSpeedRaw = rlSpeed = rlHave ? rlSpeed : 0f; rlAccel = rlYawRate = rlVy = 0f; rlHave = true;
                return;
            }
            rlAccel = Mathf.Lerp(rlAccel, (sp - rlSpeedRaw) / dt, 1f - Mathf.Exp(-dt / 0.3f));
            rlSpeedRaw = sp;
            rlSpeed = Mathf.Lerp(rlSpeed, sp, 1f - Mathf.Exp(-dt / 0.15f));
            rlYawRate = Mathf.Lerp(rlYawRate, Mathf.DeltaAngle(rlPrevYaw, yaw) / dt, 1f - Mathf.Exp(-dt / 0.15f));
            rlVy = Mathf.Lerp(rlVy, (back - rlPrevBack) / dt, 1f - Mathf.Exp(-dt / 0.05f));
            rlPrevPos = p; rlPrevYaw = yaw; rlPrevBack = back;
            rlPhase += dt;

            float still = 1f - Mathf.Clamp01(rlSpeed / 1.0f);
            float pitch = RideLeanGallop * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(RideLeanFrom, RideLeanFull, rlSpeed))
                        + Mathf.Clamp(rlAccel * RideAccelLean, -RideAccelMax, RideAccelMax)
                        + Mathf.Clamp(rlVy * RideBobPitch, -RideBobMax, RideBobMax)
                        + RideBreath * still * Mathf.Sin(rlPhase * 1.7f);
            float roll = Mathf.Clamp(rlYawRate * RideTurnRoll, -RideRollMax, RideRollMax) + RideSway * still * Mathf.Sin(rlPhase * 0.45f);
            RideLifePitch = pitch; RideLifeRoll = roll;

            Vector3 right = transform.right, fwd = transform.forward;
            Transform spine = Bone(HumanBodyBones.Spine), chest = Bone(HumanBodyBones.Chest), upper = Bone(HumanBodyBones.UpperChest), head = Bone(HumanBodyBones.Head) ?? Bone(HumanBodyBones.Neck);
            float onSpine = upper != null ? 0.4f : 0.5f, onChest = upper != null ? 0.35f : 0.5f;
            // (a turn about the body's right tips the trunk forward; a lean to the right, into a right-hand turn, is a turn about its forward the other way)
            RlTurn(spine, right, pitch * onSpine); RlTurn(spine, fwd, -roll * onSpine);
            RlTurn(chest, right, pitch * onChest); RlTurn(chest, fwd, -roll * onChest);
            if (upper != null) { RlTurn(upper, right, pitch * 0.25f); RlTurn(upper, fwd, -roll * 0.25f); }
            RlTurn(head, right, -pitch * RideHeadKeep); RlTurn(head, fwd, roll * RideHeadKeep);
            float give = Mathf.Clamp(rlVy * RideElbowGive, -RideElbowMax, RideElbowMax);
            RlTurn(Bone(HumanBodyBones.LeftUpperArm), right, -pitch * RideArmKeep); RlTurn(Bone(HumanBodyBones.RightUpperArm), right, -pitch * RideArmKeep);
            RlTurn(Bone(HumanBodyBones.LeftLowerArm), right, -give); RlTurn(Bone(HumanBodyBones.RightLowerArm), right, -give);
        }
    }
}
