using UnityEngine;

namespace Ancient.Rts
{
    // The seat's legs by a share (ANCIENT_MOUNT_EASE, Combat/LeaderMountEase.cs): while the leader gets on or off his horse the thighs and calves go from the pose the animation gives to the seat's
    // (HumanoidBody.LateUpdate sets them at once otherwise). RideSeatEase is -1 for everybody else and at every other time: then nothing here runs.
    public partial class HumanoidBody
    {
        /// <summary>0 to 1: the legs' share of the seat while getting on or off (set every frame by the leader's side); under 0: not easing, the legs are the seat's when mounted.</summary>
        public float RideSeatEase = -1f;
        /// <summary>How far a thigh was turned toward the seat last frame it was eased, in degrees (for the tests).</summary>
        public float RideSeatTurned { get; private set; }

        // The legs as they stood when he began to climb (thighs against the body, calves against their thighs): the climb goes from these to the seat, so nothing the animation does to the legs
        // meanwhile (the stance giving way to the rider's idle) shows as a jump. Not held on the way down: that ends in the animation's own legs.
        Quaternion[] rideSeatFrom; bool rideSeatHeld;
        public void RideSeatHoldLegs()
        {
            rideSeatHeld = false;
            if (rideBones == null) return;
            if (rideSeatFrom == null) rideSeatFrom = new Quaternion[4];
            for (int i = 0; i < 4; i++) { if (rideBones[i] == null) return; rideSeatFrom[i] = i < 2 ? Quaternion.Inverse(transform.rotation) * rideBones[i].rotation : rideBones[i].localRotation; }
            rideSeatHeld = true;
        }
        public void RideSeatFreeLegs() { rideSeatHeld = false; }

        // The seat follows the horse's back by the same share (HumanoidBody.Ride does it in full): the back's bob comes in with the legs, not in the frame he is put on the horse.
        void RideSeatFollow(float w)
        {
            if (!RideFollowOn || rideBack == null) { rideBackKnown = rideBackKnown && rideBack != null; return; }
            float rel = rideBack.position.y - transform.root.position.y;
            if (!rideBackKnown) { rideBackRest = rel; rideBackKnown = true; return; }
            transform.position += Vector3.up * ((rel - rideBackRest) * w);
        }

        // The arms as they were when the look changed (on foot to the rider's, or back): the audit's twelfth run has the shield forearm turn 80 degrees and the upper arms 43 to 46 in the one frame
        // the stance's arms give way to the rider's idle (mount f73) or the reverse (dismount f76). The six arm bones go from the turn they had to the animation's over RideArmsSeconds.
        public static float RideArmsSeconds = 0.3f;
        static readonly HumanBodyBones[] RideArmBones = { HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand };
        Transform[] rideArms; Quaternion[] rideArmsFrom; float rideArmsT = -1f;
        public bool RideArmsEasing => rideArmsT >= 0f;
        public void RideArmsHold()
        {
            if (rideArms == null) { rideArms = new Transform[RideArmBones.Length]; rideArmsFrom = new Quaternion[RideArmBones.Length]; for (int i = 0; i < rideArms.Length; i++) rideArms[i] = Bone(RideArmBones[i]); }
            for (int i = 0; i < rideArms.Length; i++) { if (rideArms[i] == null) { rideArmsT = -1f; return; } rideArmsFrom[i] = rideArms[i].localRotation; }
            rideArmsT = 0f;
        }

        // From LateUpdate after the passes; nothing unless the leader's side asked for it (RideArmsHold).
        void RideArmsEase()
        {
            if (rideArmsT < 0f) return;
            rideArmsT += Time.deltaTime;
            float x = Mathf.Clamp01(rideArmsT / Mathf.Max(0.01f, RideArmsSeconds)), w = x * x * (3f - 2f * x);
            if (x >= 1f || rideArms == null) { rideArmsT = -1f; return; }
            for (int i = 0; i < rideArms.Length; i++) rideArms[i].localRotation = Quaternion.Slerp(rideArmsFrom[i], rideArms[i].localRotation, w);
        }

        void RideSeatEased()
        {
            if (rideBones == null) return;
            float w = Mathf.Clamp01(RideSeatEase);
            if (mounted) RideSeatFollow(w);
            if (w > 0f || rideSeatHeld)
            {
                var deltas = RideDeltas;
                float turned = 0f;
                for (int i = 0; i < 2; i++)
                {
                    if (rideBones[i] == null) return;
                    Quaternion seat = transform.rotation * deltas[i] * rideRest[i], was = rideBones[i].rotation;
                    rideBones[i].rotation = Quaternion.Slerp(rideSeatHeld ? transform.rotation * rideSeatFrom[i] : was, seat, w);
                    turned = Mathf.Max(turned, Quaternion.Angle(was, rideBones[i].rotation));
                }
                for (int i = 2; i < 4; i++)
                {
                    if (rideBones[i] == null) return;
                    // (the calf's bend in the thigh's own frame goes from the animation's to the seat's, so the knee does not swing as the thigh turns)
                    Quaternion seatLocal = Quaternion.Inverse(rideRest[i - 2]) * deltas[i] * rideRest[i];
                    rideBones[i].localRotation = Quaternion.Slerp(rideSeatHeld ? rideSeatFrom[i] : rideBones[i].localRotation, Quaternion.Inverse(rideBones[i].parent.rotation) * (rideBones[i - 2].rotation * seatLocal), w);
                }
                RideSeatTurned = turned;
            }
            if (mounted) ApplyRideLife();
        }
    }
}
