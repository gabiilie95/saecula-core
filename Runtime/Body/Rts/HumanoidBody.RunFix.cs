using Ancient.Core;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // The leader's run with his weapon away or none: the trunk held (docs/plans/leader-feel-3-findings.md; the owner, 2026-11-08: "normal running still looks funny"). The civil run (Loco_Run, what he runs with when the
    // sword is sheathed, for work, or none is carried, the shield slung on his back) is a jog whose own pose twists the shoulders by about 70 degrees from one stride to the next (the sword run's 55), rolls them 20 and
    // stands the back upright, so a board and a cloak on the back rock and wag like a waddle seen from behind. After the animator, for the leader at a run in the civil stance only, the spine chain is turned back by a share
    // of what it is doing (the shoulder line's turn and roll, measured from the bones every frame), and the back leans forward with the pace, shared over the spine, chest and upper chest as the lean is
    // (HumanoidBody.Lean). The hips' roll (26 degrees from one side to the other in that clip, 6 in the sword run) is turned back too, with the chest left where it was and each ankle put back where it was by a two-bone
    // solve (HumanoidBody.Reach), so the feet stay where the clips and the solves put them. Cosmetic and local; nothing here touches the hit resolution, the stamina, the wire or the saves. ANCIENT_RUN_FIX=0: as before.
    public partial class HumanoidBody
    {
        public static bool RunFixOn = Switches.Raw("ANCIENT_RUN_FIX") != "0";
        public static float RunFixTwist = 0.6f, RunFixRoll = 0.6f, RunFixPelvis = 0.55f;       // the share of the shoulders' turn and roll, and of the hips' roll, taken out
        public static float RunFixLean = 6f, RunFixLeanSprint = 3f;       // degrees the back leans at a run, and the more at a sprint (4.5 and 8 m/s of cadence)

        float runFixW;
        public float RunFixWeight => runFixW;

        void ApplyRunFix()
        {
            bool others = !L2Leader && L2Near();          // (locomotion pass 2: everybody near the camera who runs with the jog clip, at a share of the leader's hold; HumanoidBody.Loco2)
            bool want = RunFixOn && (legsFollow || others) && !mounted && !backward && !InWork && cadenceSpeed > RunMinPace && animator != null;
            float goal = want ? LoopLegWeight() * (others ? L2TrunkShare * Mathf.Clamp01(1f - stanceWeight[(int)Stance.Sword]) : Mathf.Clamp01(stanceWeight[(int)Stance.Civil])) * (1f - ActionWeight) : 0f;
            if (rfSwapped && rfLoop >= 0) goal *= 1f - Mathf.Clamp01(loops[rfLoop].weight);          // (the leader's grounded run is not the jog this was made for: the fix is the sprint's share alone there, HumanoidBody.RunFeel)
            if (JogOnMocap) goal *= MocapTrunkMult();          // (the capture keeps most of its own trunk: HumanoidBody.MocapSet)
            runFixW = Mathf.MoveTowards(runFixW, goal, Time.deltaTime * 4f);
            if (runFixW <= 0.01f) return;
#if UNITY_EDITOR
            if (others && L2Timed) { long t0 = System.Diagnostics.Stopwatch.GetTimestamp(); RunFixPose(); L2Ticks += System.Diagnostics.Stopwatch.GetTimestamp() - t0; L2TimedCalls++; return; }
#endif
            RunFixPose();
        }

        void RunFixPose()
        {
            Transform l = Bone(HumanBodyBones.LeftUpperArm), r = Bone(HumanBodyBones.RightUpperArm);
            if (l == null || r == null) return;
            Vector3 line = TrunkPoint(r.position, 8) - TrunkPoint(l.position, 7);          // (as the ledger will leave them: HumanoidBody.Solvers)
            if (line.sqrMagnitude < 0.0025f) return;
            Vector3 up = transform.up, fwd = transform.forward, right = transform.right;
            LevelHips(fwd);
            float turn = Vector3.SignedAngle(right, Vector3.ProjectOnPlane(line, up), up);          // the shoulders' turn off square (positive: the right one back)
            float roll = Mathf.Asin(Mathf.Clamp(line.y / line.magnitude, -1f, 1f)) * Mathf.Rad2Deg;      // positive: the right one higher
            float lean = (RunFixLean * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(RunMinPace, 4.5f, cadenceSpeed)) + RunFixLeanSprint * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(4.5f, 8f, cadenceSpeed))) * runFixW;
            bool upper = Bone(HumanBodyBones.UpperChest) != null;
            float s = upper ? LeanSpine : LeanSpine + LeanUpper * 0.5f, c = upper ? LeanChest : LeanChest + LeanUpper * 0.5f, u = upper ? LeanUpper : 0f;
            float yaw = -turn * RunFixTwist * runFixW, tilt = -roll * RunFixRoll * runFixW;
            Rotate(HumanBodyBones.Spine, up, yaw * s); Rotate(HumanBodyBones.Spine, fwd, tilt * s); Rotate(HumanBodyBones.Spine, right, lean * s);
            Rotate(HumanBodyBones.Chest, up, yaw * c); Rotate(HumanBodyBones.Chest, fwd, tilt * c); Rotate(HumanBodyBones.Chest, right, lean * c);
            if (upper) { Rotate(HumanBodyBones.UpperChest, up, yaw * u); Rotate(HumanBodyBones.UpperChest, fwd, tilt * u); Rotate(HumanBodyBones.UpperChest, right, lean * u); }
            if (!L2Leader)
            {
                // (locomotion pass 2, everybody but the leader: the head keeps the way it looked. The clip turns it against the shoulders, so with the shoulders held it swung 30 degrees a stride.)
                Rotate(HumanBodyBones.Neck, up, -yaw * 0.5f); Rotate(HumanBodyBones.Head, up, -yaw * 0.5f);
                Rotate(HumanBodyBones.Neck, fwd, -tilt * 0.5f); Rotate(HumanBodyBones.Head, fwd, -tilt * 0.5f);
            }
        }

        // The hips' roll (the line between the thighs' roots against the level) turned back by RunFixPelvis of itself, the spine kept where it was and the ankles kept where they were.
        void LevelHips(Vector3 fwd)
        {
            if (RunFixPelvis <= 0f) return;
            Transform hips = Bone(HumanBodyBones.Hips), spine = Bone(HumanBodyBones.Spine);
            Transform tl = Bone(HumanBodyBones.LeftUpperLeg), kl = Bone(HumanBodyBones.LeftLowerLeg), al = Bone(HumanBodyBones.LeftFoot);
            Transform tr = Bone(HumanBodyBones.RightUpperLeg), kr = Bone(HumanBodyBones.RightLowerLeg), ar = Bone(HumanBodyBones.RightFoot);
            if (hips == null || spine == null || tl == null || kl == null || al == null || tr == null || kr == null || ar == null) return;
            Vector3 line = tr.position - tl.position;
            if (line.sqrMagnitude < 0.0025f) return;
            float turn = -Mathf.Asin(Mathf.Clamp(line.y / line.magnitude, -1f, 1f)) * Mathf.Rad2Deg * RunFixPelvis * runFixW;          // (positive roll: the right hip is up)
            if (Mathf.Abs(turn) < 0.1f) return;
            Vector3 pl = al.position, pr = ar.position;
            Quaternion fl = al.rotation, fr = ar.rotation, sp = spine.rotation;
            Rotate(HumanBodyBones.Hips, fwd, turn);
            spine.rotation = sp;                                                           // (the back stays as the clip held it)
            SolveTwoBone(tl, kl, al, pl, tl.position + fwd, 1f);
            SolveTwoBone(tr, kr, ar, pr, tr.position + fwd, 1f);
            al.rotation = fl; ar.rotation = fr;
        }
    }
}
