using UnityEngine;

namespace Ancient.Rts
{
    // A small nod after the animator, for a figure that stands at a counter: the standing idle's head sits a little back (a trader seen from the front looked up over the customer's head). Degrees about the body's own
    // right axis, positive looking down, shared between the neck and the head; zero for everybody else (nothing is done then). Set by the room's people (BuildingInterior.ModelledLife: PutWorker).
    public partial class HumanoidBody
    {
        public float headNod;

        void ApplyHeadNod()
        {
            if (headNod == 0f || mounted) return;
            Vector3 right = transform.right;
            Rotate(HumanBodyBones.Neck, right, headNod * 0.35f);
            Rotate(HumanBodyBones.Head, right, headNod * 0.65f);
        }
    }
}
