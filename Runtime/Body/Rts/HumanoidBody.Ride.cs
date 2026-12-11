using UnityEngine;

namespace Ancient.Rts
{
    // A rider that moves with his horse. The horse's own animation moves its back up and down with the gait (the walk dips it 13 cm under a seat that stayed where it
    // was, so the rider hung over the horse at the bottom of every step: AnimationLab's attach section, "seat"). After the animators, the body is moved by how far the
    // horse's back bone is from where it stood when the rider mounted. Set by BodyVisuals (BodyVisuals.Mount).
    public partial class HumanoidBody
    {
        public static bool RideFollowOn = true;
        public Transform rideBack;                 // the horse's back bone, or null
        float rideBackRest;
        bool rideBackKnown;

        void ApplyRideFollow()
        {
            if (!RideFollowOn || !mounted || rideBack == null) { rideBackKnown = rideBackKnown && rideBack != null; return; }
            float rel = rideBack.position.y - transform.root.position.y;
            if (!rideBackKnown) { rideBackRest = rel; rideBackKnown = true; return; }
            transform.position += Vector3.up * (rel - rideBackRest);
        }
    }
}
