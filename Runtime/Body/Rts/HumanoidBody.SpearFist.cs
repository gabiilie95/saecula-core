using Ancient.Core;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // The fist on an upright spear (owner 2026-12-07: "Both slanting spear at rest plus hand grip"; docs/plans/spear-grip-findings.md). The carry (HumanoidBody.SpearCarry) lays the shaft in the world
    // through the palm's grip point, whatever way the hand is turned: with the arm hanging the fingers point down and an upright shaft runs ALONG the hand, not across it (and the old hold at rest
    // turned the shaft 38 degrees off the line of the knuckles to raise the tip, so it went in at the forefinger and out below the little finger). Nobody holds a spear so.
    // For a spear-and-shield soldier, before the shaft is laid:
    //   standing at ease   the right arm is bent (two-bone solve): the fist a hand's breadth ahead of the shoulder, at the height that puts the butt on the ground;
    //   always             the hand is turned so the line of the knuckles (little finger to forefinger) lies along the shaft, the fingers pointing the way the forearm does (the whole turn at rest,
    //                      SpearFistWristMarch degrees at most on the march, where the clip has the arm);
    //   the thumb          is brought round the far side of the shaft (through the hand's own thumb root, HumanoidBody.Hands).
    // On in play; ANCIENT_SPEAR_FIST=0: the hand as the clip has it, the shaft through it as before. Nothing runs for a body with no spear carried.
    public partial class HumanoidBody
    {
        public static bool SpearFistOn = Switches.Bool("ANCIENT_SPEAR_FIST", true, false);
        public static float SpearFistAhead = 0.22f, SpearFistOut = 0.05f;          // metres at full height: the fist ahead of the right shoulder and out from it, standing
        public static float SpearFistWristMarch = 45f, SpearThumbMax = 50f;       // degrees
        public static float SpearButtDefault = 0.245f;                            // the butt behind the weapon's origin when its mesh cannot be read (the hold table's `butt`)

        float sfRest, sfButt;
        Transform sfButtOf;
        Vector3 sfThumbWas; bool sfThumbSet;
        /// <summary>How far the right fist's knuckle line is off the shaft (degrees; -1 with no spear carried): for the tests.</summary>
        public float SpearFistAngle
        {
            get
            {
                Transform idx = Bone(HumanBodyBones.RightIndexProximal), lit = Bone(HumanBodyBones.RightLittleProximal);
                if (spBlade == null || idx == null || lit == null) return -1f;
                return Vector3.Angle(idx.position - lit.position, spBlade.rotation * Vector3.forward);
            }
        }
        /// <summary>The butt's end in the world (the weapon's origin with no spear): for the tests.</summary>
        public Vector3 SpearButtPoint => spBlade != null ? spBlade.TransformPoint(0f, 0f, -SpearButt()) : transform.position;

        // How far the butt is behind the weapon's origin, in the weapon's own units: read once off its meshes.
        float SpearButt()
        {
            if (sfButtOf == spBlade) return sfButt;
            sfButtOf = spBlade; sfButt = SpearButtDefault;
            if (spBlade == null) return sfButt;
            float min = float.MaxValue;
            foreach (var mf in spBlade.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null) continue;
                Bounds b = mf.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 c = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
                    min = Mathf.Min(min, spBlade.InverseTransformPoint(mf.transform.TransformPoint(c)).z);
                }
            }
            if (min < -0.05f && min > -0.8f) sfButt = -min;
            return sfButt;
        }

        // From ApplySpearCarry, first: the thumb is given back when no spear is carried upright.
        void SpearFistIdle()
        {
            if (sfThumbSet && (!SpearFistOn || spW <= 0.001f || spBlade == null || spearMode != 2)) { thumbRoot = sfThumbWas; sfThumbSet = false; }
            if (spW <= 0.001f) sfRest = 0f;
        }

        static void SpearFistAxes(Transform hand, Transform idx, Transform lit, out Vector3 across, out Vector3 point)
        {
            across = (idx.position - lit.position).normalized;
            point = Vector3.ProjectOnPlane((idx.position + lit.position) * 0.5f - hand.position, across).normalized;
        }

        // From ApplySpearCarry (mode 2), once the shaft's line `dir` is known and before the shaft is laid on the hand. `fwd`: the unit's front on the flat; `rest`: standing at ease.
        void ApplySpearFist(Vector3 dir, Vector3 fwd, bool rest)
        {
            if (!SpearFistOn) return;
            sfRest = Mathf.MoveTowards(sfRest, rest ? 1f : 0f, Time.deltaTime * 3f);
            Transform upper = Bone(HumanBodyBones.RightUpperArm), fore = Bone(HumanBodyBones.RightLowerArm), hand = Bone(HumanBodyBones.RightHand);
            Transform idx = Bone(HumanBodyBones.RightIndexProximal), lit = Bone(HumanBodyBones.RightLittleProximal);
            if (upper == null || fore == null || hand == null || idx == null || lit == null) return;
            float s = ScaleY, w = spW, r = Mathf.SmoothStep(0f, 1f, sfRest);
            Vector3 up = Vector3.up, right = Vector3.Cross(up, fwd);
            Vector3 across, point;

            // Standing: the arm bent, the fist where the butt comes to the ground.
            if (r * w > 0.001f)
            {
                SpearFistAxes(hand, idx, lit, out across, out point);
                Vector3 reach = fwd * SpearFistAhead + right * SpearFistOut;
                Vector3 wantPoint = Vector3.ProjectOnPlane(reach, dir).normalized;
                Quaternion q = Quaternion.LookRotation(dir, wantPoint) * Quaternion.Inverse(Quaternion.LookRotation(across, point));
                Vector3 off = spHold.TransformPoint(spGrip) - hand.position;
                float la = (fore.position - upper.position).magnitude, lb = (hand.position - fore.position).magnitude;
                Transform par = transform.parent != null ? transform.parent : transform;
                float len = (spSlide + SpearButt()) * spBlade.lossyScale.z * Mathf.Max(0.5f, Vector3.Dot(dir, up));
                float elbowY = upper.position.y - la;
                Vector3 gripAt = upper.position + reach * s;
                gripAt.y = Mathf.Clamp(par.position.y + len, elbowY - lb * 0.6f, elbowY + lb * 0.5f);
                Vector3 pole = upper.position - fwd * (0.5f * s) - up * (0.3f * s) + right * (0.15f * s);
                SolveTwoBone(upper, fore, hand, gripAt - q * off, pole, r * w);
            }

            // The hand to the shaft: the knuckles' line along it, the fingers the way the forearm points.
            SpearFistAxes(hand, idx, lit, out across, out point);
            Vector3 along = Vector3.ProjectOnPlane(hand.position - fore.position, dir);
            if (along.sqrMagnitude < 0.0004f * s * s) along = Vector3.ProjectOnPlane(fwd, dir);
            if (along.sqrMagnitude < 1e-8f) return;
            Quaternion turn = Quaternion.LookRotation(dir, along.normalized) * Quaternion.Inverse(Quaternion.LookRotation(across, point));
            turn = Quaternion.RotateTowards(Quaternion.identity, turn, Mathf.Lerp(SpearFistWristMarch, 180f, r));
            hand.rotation = Quaternion.Slerp(Quaternion.identity, turn, w) * hand.rotation;

            SpearThumb(hand, spHold.TransformPoint(spGrip), dir, s, w);
        }

        // The thumb round the far side of the shaft: its root aimed over the shaft, beside the forefinger. Given to the hands' own curl as the thumb root's turn (HumanoidBody.Hands.Curl), so the
        // fingers' bookkeeping there is untouched.
        void SpearThumb(Transform hand, Vector3 gripAt, Vector3 dir, float s, float w)
        {
            var list = DigitsOf(Hand.Right);
            Transform tp = list[0], ti = list[1];
            float g = grip[(int)Hand.Right];
            if (tp == null || ti == null || tp.parent == null || g < 0.3f || ti.localPosition.sqrMagnitude < 1e-10f) return;
            Quaternion start = gripping[0][0] && tp.localRotation == applied[0][0] ? basis[0][0] : tp.localRotation;
            Quaternion pr = tp.parent.rotation;
            Vector3 cur = pr * start * ti.localPosition.normalized;
            Vector3 palm = hand.TransformDirection(Vector3.right);                                  // (the palm faces +x of the right hand: HumanoidBody.Hands)
            Vector3 over = gripAt + palm * (0.026f * s) + dir * (0.03f * s);
            Vector3 want = over - tp.position;
            if (want.sqrMagnitude < 1e-8f) return;
            Quaternion aim = Quaternion.RotateTowards(Quaternion.identity, Quaternion.FromToRotation(cur, want.normalized), SpearThumbMax * w);
            Vector3 e = (Quaternion.Inverse(start) * (Quaternion.Inverse(pr) * aim * pr * start)).eulerAngles;
            e = new Vector3(Mathf.DeltaAngle(0f, e.x), Mathf.DeltaAngle(0f, e.y), Mathf.DeltaAngle(0f, e.z));
            if (!sfThumbSet) { sfThumbWas = thumbRoot; sfThumbSet = true; }
            thumbRoot = e / g;
        }
    }
}
