using System.Collections.Generic;
using UnityEngine;

namespace Ancient.Rts
{
    // The foot IK's rest (HumanoidBody.FootIk) from a FIXED stance, not from the idle a body happens to stand in. The IK measures the swing foot's flexion, toe-out and roll against the foot's rest in the lower leg's frame and
    // turns back what is beyond runner's limits; the rest used to be taken from the standing pose, which was always Loco_Idle's (knees bent 18 degrees). The relaxed idles of the idle pass (Rts/IdleRoles.cs) stand with the knees
    // bent 26 to 30, which moves the rest and with it the limits (the footik section read a villager's run toe-out at 32 degrees against a limit of 22, it was 16). So, with the picks on, every body's rest is the one Loco_Idle
    // gives: measured once for each body mesh on a probe body held in Loco_Idle for one evaluation and kept (two bodies a process), then given to a body when its foot IK first asks (also before it has stood still). The rest is a
    // set of directions in the lower leg's frame, the same for every body of the mesh whatever the pose or the size. ANCIENT_IDLE_PICKS=0: the old way (the rest from the pose the body stands in), the foot IK switch as before.
    public partial class HumanoidBody
    {
        static readonly Dictionary<Mesh, IkNeutral[]> fixedRests = new Dictionary<Mesh, IkNeutral[]>();
        static bool restProbing;

        // The fixed rest of one foot, false when the probe could not be made (the old lazy calibration then goes on).
        bool FixedFootRest(bool left, out IkNeutral n)
        {
            n = default;
            if (otherRig) { n = left ? ikNL : ikNR; return n.set; }          // (the probe below is a body of OURS: its feet's rest is in our lower leg's frame and means nothing on another rig; a foreign figure's is taken as it is made, HumanoidBody.ForeignFootRest)
            if (!IdleRoles.On || bodyRenderer == null || bodyRenderer.sharedMesh == null) return false;
            var mesh = bodyRenderer.sharedMesh;
            if (!fixedRests.TryGetValue(mesh, out var pair))
            {
                if (restProbing) return false;
                restProbing = true;
                try { pair = MeasureFixedRest(); } finally { restProbing = false; }
                fixedRests[mesh] = pair;                                      // (null when it failed: not tried again)
            }
            if (pair == null) return false;
            n = pair[left ? 0 : 1];
            return n.set;
        }

        // A probe body of this build, held in its first idle (Loco_Idle, no role named) for one evaluation of its graph: the rest of both feet.
        IkNeutral[] MeasureFixedRest()
        {
            var root = new GameObject("FootRestProbe") { hideFlags = HideFlags.HideAndDontSave };
            root.transform.position = new Vector3(0f, -5000f, 0f);
            IkNeutral[] r = null;
            try
            {
                var probe = Create(root.transform, build, Color.gray, Color.black, HairStyle.None, false);
                if (probe != null && probe.animator != null && probe.graph.IsValid())
                {
                    probe.animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                    probe.graph.Evaluate(0.02f);
                    if (probe.FindLegs() && probe.Soles() != null)
                    {
                        var l = probe.Neutral(true); var rr = probe.Neutral(false);
                        if (l.set && rr.set) r = new[] { l, rr };
                    }
                }
            }
            finally { DestroyImmediate(root); }
            return r;
        }
    }
}
