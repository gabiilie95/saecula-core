using Ancient.Combat;
using UnityEngine;

namespace Ancient.Rts
{
    // The body's half of the blow-weight reaction (Combat/BlowWeight.cs, Combat/BlowWeightRules.cs; ANCIENT_BLOW_WEIGHT). Two channels, each a damped swing along the blow's travel after the animator, with the other
    // reactions (flinch, contact shove, recoil), before the foot IK so the feet are worked on the body where it now is:
    //   struck   the chest and spine tilt along the blow, the head trails them and turns away from a side blow, the hips drop (the knees give) and go along the blow
    //   commit   the one who struck leans into it, a third of the size, no head snap
    // Starts when the held clock runs again (the impact lock holds both bodies first), on the body's own time. Not in the leader's own eyes beyond FpReactScale (the view has its own kick). Cost: five bone writes a
    // frame for about half a second, near the camera only; nothing allocated.
    public partial class HumanoidBody
    {
        struct BlowChannel { public float t, dur, bend, head, yaw, drop, shove, start; public Vector3 dir; public bool on; }
        BlowChannel bwStruck, bwCommit;
        public const float BlowWeightExpiry = 1.0f;          // real seconds: a body whose clock does not run is not left leaning
        public static long BlowWeightsBegun;                 // what was done (the tests count)
        public bool BlowWeightActive => (bwStruck.on && Time.unscaledTime - bwStruck.start < BlowWeightExpiry) || (bwCommit.on && Time.unscaledTime - bwCommit.start < BlowWeightExpiry);
        public bool BlowWeightStruckActive => bwStruck.on && Time.unscaledTime - bwStruck.start < BlowWeightExpiry;
        public bool BlowWeightCommitActive => bwCommit.on && Time.unscaledTime - bwCommit.start < BlowWeightExpiry;
        public float BlowWeightPeakNow => bwStruck.on ? BlowWeightRules.Curve(bwStruck.t / bwStruck.dur) : 0f;
        public float BlowWeightHipsDropNow => bwStruck.on ? bwStruck.drop * Mathf.Max(0f, BlowWeightRules.Curve(bwStruck.t / bwStruck.dur)) : 0f;

        public bool BlowWeightBegin(Vector3 dir, in BlowReaction r, bool commit)
        {
            if (animator == null || mounted || animBand != AnimLod.Full || r.Peak <= 0.01f) return false;
            bool eyes = EyesNow(out _, out _);
            if (eyes && !FpReactOn) return false;
            float k = eyes ? FpReactScale : 1f;
            dir.y = 0f;
            var ch = new BlowChannel
            {
                dir = dir.sqrMagnitude > 1e-4f ? dir.normalized : BlowHeading() * (commit ? 1f : -1f),
                dur = r.Duration, bend = r.ChestBend * k, head = commit ? 0f : r.HeadSnap * k, yaw = commit ? 0f : r.Yaw * k,
                drop = r.HipsDrop * k * (commit ? 0.5f : 1f), shove = commit ? r.HipsShove * 0.25f * k : r.HipsShove * k,
                t = 0f, start = Time.unscaledTime, on = true,
            };
            if (commit) bwCommit = ch; else bwStruck = ch;
            BlowWeightsBegun++;
            SpringKick(dir, r.Peak, commit);          // (the leader's springs, over this: HumanoidBody.ReactionSprings)
            return true;
        }

        void ApplyBlowWeight(bool near)
        {
            ApplyBlowChannel(ref bwStruck, near);
            ApplyBlowChannel(ref bwCommit, near);
        }

        void ApplyBlowChannel(ref BlowChannel c, bool near)
        {
            if (!c.on) return;
            c.t += Time.deltaTime * LocalTime;          // (the body's own clock: still while the impact lock holds it)
            if (c.t >= c.dur || Time.unscaledTime - c.start >= BlowWeightExpiry) { c.on = false; return; }
            if (!near || mounted || animator == null || animBand != AnimLod.Full) return;
            if (hipsT == null) hipsT = Bone(HumanBodyBones.Hips);
            if (hipsT == null) return;
            float u = c.t / c.dur, f = BlowWeightRules.Curve(u), fh = BlowWeightRules.Curve(u, 0.12f), s = ScaleY;
            hipsT.position += c.dir * (c.shove * Mathf.Max(0f, f) * s) + Vector3.down * (c.drop * Mathf.Max(0f, f) * s);
            Vector3 axis = Vector3.Cross(Vector3.up, c.dir);          // (positive degrees tilt the top of the body along the blow, as the flinch does)
            Rotate(HumanBodyBones.Spine, axis, c.bend * f * 0.4f);
            Rotate(HumanBodyBones.Chest, axis, c.bend * f * 0.6f);
            if (c.head > 0f) Rotate(HumanBodyBones.Head, axis, c.head * fh);
            if (Mathf.Abs(c.yaw) > 0.01f) Rotate(HumanBodyBones.Head, Vector3.up, c.yaw * fh);
        }
    }
}
