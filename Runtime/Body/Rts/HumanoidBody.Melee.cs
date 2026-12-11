using UnityEngine;

namespace Ancient.Rts
{
    // The weapon of the leader's own melee clips (tools/blender/make_melee_clips.py, docs/MELEE_FEEL.md): those clips are keyed with the weapon held as a tool is held for work, the shaft across the
    // fist from the little finger to the forefinger and the edge (the knuckles) the way the back of the fist points, so while one plays the weapon leaves its carried hold (a sword pitched down a
    // little, an axe hanging head down) for the keyed one and comes back to it afterwards. The weapon is held in the right fist as the fingers' bones lie (WorkGrip) turned by MeleeGripFix, the
    // difference between that and the way the clips were keyed (measured); a two-handed weapon has the left fist brought onto the shaft where the clip put it. No fitting of the clip to a target, no
    // learning: the grip is read off the bones, a few vector operations a frame while a melee clip is in the hands.
    public partial class HumanoidBody
    {
        public static float MeleeGripFade = 0.07f;          // seconds the weapon takes to come from its carried hold to the keyed one and back (nothing pops)
        // The turn from the grip the fingers' bones give (a Quaternius hand's) to the one the melee clips are keyed to (the X Bot's: the shaft along the hand's x, the knuckles up its y): the blade of the stab came
        // out 21 degrees up and a little turned about its length, measured in the picture run (ANCIENT_SHOTS_ONLY=leaderclips, the LBCLIP2 lines).
        public static Quaternion MeleeGripFix = Quaternion.LookRotation(new Vector3(-0.179f, 0.355f, 0.918f), new Vector3(-0.139f, 0.914f, -0.381f));

        Transform meleeTool;
        Vector3 meleeFist, meleeCarryPos;
        Quaternion meleeFingers, meleeCarryRot;
        float meleeSlide, meleeW, meleeGoal, meleeLeftAt, meleeLeftSlack;
        bool meleeTwo;
        // Where on the weapon the left fist is held this frame (a world point; the grip point, or with a slack the nearest point of the haft the arm reaches).
        public Vector3 MeleeLeftPoint { get; private set; }

        public bool MeleeGripOn => meleeTool != null && meleeGoal > 0f;

        // The weapon `tool` (hanging from the right fist's anchor, the fist's middle at `fist` in that anchor's frame, closing `slide` metres along the weapon from its origin) held for the clip
        // that plays now. `twoHands`: the left fist is on the shaft too. A second call with the weapon already held changes only that.
        // `leftSlack` (the leader's two-handed style, Combat/BodyVisuals.TwoHand.cs: its clips are a pack's, not keyed to this grip): the left fist may slide that far along the weapon either way when
        // the arm would not reach `leftAt`, and is then solved exactly onto the point. 0: the keyed clips' solve, as it was.
        public void HoldMeleeTool(Transform tool, Vector3 fist, float slide, bool twoHands, float leftAt = 0f, float leftSlack = 0f)
        {
            meleeLeftSlack = leftSlack; handsGrip = false;
            if (tool == null || tool.parent == null) return;
            if (meleeTool != tool || meleeGoal <= 0f)
            {
                if (meleeTool != tool || meleeW <= 0f) { meleeCarryPos = tool.localPosition; meleeCarryRot = tool.localRotation; }
                meleeFingers = WorkGrip(tool.parent);
            }
            meleeTool = tool; meleeFist = fist; meleeSlide = slide; meleeTwo = twoHands; meleeLeftAt = leftAt; meleeGoal = 1f;
        }

        // The clip is over: the weapon eases back to its carried hold.
        public void ReleaseMeleeTool() { meleeGoal = 0f; }

        // The weapon changed or the body was reset: back to the carried hold at once (the hold is set again by whoever changed it).
        public void DropMeleeTool()
        {
            if (meleeTool != null && meleeW > 0f) { meleeTool.localPosition = meleeCarryPos; meleeTool.localRotation = meleeCarryRot; }
            meleeTool = null; meleeW = 0f; meleeGoal = 0f; handsGrip = false;
        }

        // After the animator: the weapon where the clip's fist holds it.
        void ApplyMeleeGrip()
        {
            if (meleeTool == null) return;
            meleeW = Mathf.MoveTowards(meleeW, meleeGoal, Time.deltaTime / Mathf.Max(0.01f, MeleeGripFade));
            if (meleeW <= 0f && meleeGoal <= 0f) { meleeTool.localPosition = meleeCarryPos; meleeTool.localRotation = meleeCarryRot; meleeTool = null; return; }
            var parent = meleeTool.parent;
            if (handsGrip) { ApplyHandsGrip(parent); return; }          // (the clip's own two hands decide where the shaft lies: HumanoidBody.HandsGrip)
            Quaternion held = parent.rotation * meleeFingers * MeleeGripFix;
            Quaternion local = Quaternion.Inverse(parent.rotation) * held;
            Vector3 at = meleeFist - local * new Vector3(0f, 0f, meleeSlide);
            float k = Mathf.SmoothStep(0f, 1f, meleeW);
            meleeTool.localRotation = Quaternion.Slerp(meleeCarryRot, local, k);
            meleeTool.localPosition = Vector3.Lerp(meleeCarryPos, at, k);
            if (meleeTwo && k > 0.01f) ReachLeftOnTool(k);
        }

        // The left fist onto the shaft where the clip closed it (a few centimetres off, retargeted), closed on it; as the second hand of a work swing is (Reach).
        void ReachLeftOnTool(float weight)
        {
            Transform upper = Bone(HumanBodyBones.LeftUpperArm), fore = Bone(HumanBodyBones.LeftLowerArm), wrist = Bone(HumanBodyBones.LeftHand);
            if (upper == null || fore == null || wrist == null) return;
            Vector3 target = meleeTool.TransformPoint(0f, 0f, meleeLeftAt);
            if (meleeLeftSlack > 0f)
            {
                // Out of the arm's reach: the point of the haft, within the slack, nearest the shoulder (the fist slides on the haft, it does not leave it).
                float reach = ((fore.position - upper.position).magnitude + (wrist.position - fore.position).magnitude) * 0.985f + 0.07f * ScaleY;
                if ((target - upper.position).sqrMagnitude > reach * reach)
                {
                    Vector3 a = meleeTool.TransformPoint(0f, 0f, meleeLeftAt - meleeLeftSlack), b = meleeTool.TransformPoint(0f, 0f, meleeLeftAt + meleeLeftSlack), ab = b - a;
                    target = a + ab * Mathf.Clamp01(Vector3.Dot(upper.position - a, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude));
                }
            }
            MeleeLeftPoint = target;
            Vector3 aim = target - (wrist.position - fore.position).normalized * 0.07f * ScaleY;
            Vector3 pole = upper.position - transform.up * 0.5f - transform.right * 0.35f + transform.forward * 0.1f;
            SolveTwoBone(upper, fore, wrist, aim, pole, weight);
            if (meleeLeftSlack > 0f)
                for (int pass = 0; pass < 2; pass++)          // (the forearm has turned: the fist's middle is 7 cm along it from the wrist, so the wrist's place is taken again from where it now points)
                    SolveTwoBone(upper, fore, wrist, target - (wrist.position - fore.position).normalized * 0.07f * ScaleY, pole, weight);
            leftWorkGrip = Mathf.Max(leftWorkGrip, weight);
        }
    }
}
