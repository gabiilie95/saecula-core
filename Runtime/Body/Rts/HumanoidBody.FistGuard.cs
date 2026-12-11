using Ancient.Combat;
using UnityEngine;

namespace Ancient.Rts
{
    // The leader's guard with his weapon away (docs/plans/leader-feel-3-findings.md; CommanderController.LeaderFeel3): both fists up in front of the chin, the elbows tucked in, a boxer's guard. There is no clip for it in the
    // libraries that keeps the legs free, so the arms are placed after the animator by the same two-bone solve the axe's second hand uses (HumanoidBody.Reach), blended in and out over FistGuardBlend, the fingers closed.
    // Cosmetic and local; the share of a blow it stops is CombatTuning.FistGuardStops. Cost: two solves a frame while it is up (nothing otherwise).
    public partial class HumanoidBody
    {
        public static float FistGuardBlend = Ancient.Combat.ResponseTable.FistGuard;                                                   // seconds up and down
        public static Vector3 FistLeftAt = new Vector3(-0.14f, 1.47f, 0.36f), FistRightAt = new Vector3(0.14f, 1.43f, 0.34f);       // the fists' middles in the body's own frame at scale 1 (x right, y up, z forward)
        public static float PunchChestTurn = 24f, PunchSpineShare = 0.4f, PunchSoftArm = 0.93f;          // degrees the chest turns into a punch (the cross: the rear shoulder forward, the jab less: JabTurnShare), how much of it is the lower spine's, the share of the arm's length a punch reaches (not locked straight)
        public static float JabTurnShare = 0.5f;
        float fistGoal, fistW, punchTurnNow;
        Transform fistSpine, fistChest;
        readonly float[] fistSaved = new float[2];
        Transform fistUpperL, fistForeL, fistHandL, fistUpperR, fistForeR, fistHandR;

        public void SetFistGuard(bool on) { fistGoal = on ? 1f : 0f; }

        // The punch (Combat/PunchChain.cs): a fist goes out of the guard to its full reach at the contact and back, the guard stays up a while after. `hand` 0 left (jab), 1 right (cross); `codeLayer` false when a clip
        // of the punch's own plays (PunchJab, PunchCross) and the arms are left to it (the guard still comes up after it).
        float punchStart = -99f, punchA = 0.12f, punchR = 0.3f, punchGuardUntil = -99f; int punchHand = -1; bool punchCode, punchClip;
        public static float PunchGuardBlend = Ancient.Combat.ResponseTable.PunchGuard;                                                  // the guard comes up this fast for a punch (the contact is 0.12 s from the click)
        public void PunchBegin(int hand, float anticipation, float recovery, bool codeLayer, bool clipArms = false)
        {
            punchHand = hand; punchStart = Time.time; punchA = anticipation; punchR = recovery; punchCode = codeLayer; punchClip = clipArms;
            punchGuardUntil = PunchChain.GuardUntil(Time.time, anticipation, recovery);
        }
        public float PunchReachNow => punchHand >= 0 && punchCode ? PunchChain.Reach(Time.time - punchStart, punchA, punchR) : 0f;
        public int PunchHandNow => punchHand;
        public float FistGuardWeight => fistW;

        void ApplyFistGuard()
        {
            bool punching = Time.time < punchGuardUntil;
            bool clipNow = punchClip && Time.time < punchStart + punchA + punchR;          // (a clip punch has the arms and the chest for its length)
            float goal = clipNow ? 0f : punching ? 1f : fistGoal;
            if (goal <= 0f && fistW <= 0f) return;
            if (fistW <= 0f) { fistSaved[0] = gripTarget[0]; fistSaved[1] = gripTarget[1]; }
            fistW = Mathf.MoveTowards(fistW, goal, Time.deltaTime / Mathf.Max(0.02f, clipNow || (punching && fistGoal <= 0f) ? PunchGuardBlend : StatePosture(Ancient.Combat.PostureKind.Fists, fistW, goal, FistGuardBlend)));
            if (fistUpperL == null)
            {
                fistUpperL = Bone(HumanBodyBones.LeftUpperArm); fistForeL = Bone(HumanBodyBones.LeftLowerArm); fistHandL = Bone(HumanBodyBones.LeftHand);
                fistUpperR = Bone(HumanBodyBones.RightUpperArm); fistForeR = Bone(HumanBodyBones.RightLowerArm); fistHandR = Bone(HumanBodyBones.RightHand);
            }
            float w = Mathf.SmoothStep(0f, 1f, fistW);
            if (mounted || fistUpperL == null || fistUpperR == null || fistHandL == null || fistHandR == null) w = 0f;
            if (w > 0.001f)
            {
                TurnIntoPunch(w);                                                                         // (the chest into the blow first, so the arms are solved on the turned shoulders)
                Vector3 back = transform.forward * (0.05f * ScaleY);                                  // (the wrist sits a little short of the fist's middle)
                Vector3 atL = transform.TransformPoint(FistLeftAt), atR = transform.TransformPoint(FistRightAt);
                bool fp = Ancient.Combat.FirstPersonPose.Fists(this, out Vector3 eyesL, out Vector3 eyesR);
                if (fp) { atL = eyesL; atR = eyesR; }          // (seen from the eyes the fists are raised into the lower part of the view: Combat/FirstPersonPose.cs)
                float reach = PunchReachNow;
                if (reach > 0.001f)          // (the punching fist out to its full reach at the contact, the other stays at the chin)
                {
                    if (fp) { if (punchHand == 0) atL += transform.forward * (0.32f * reach * ScaleY); else atR += transform.forward * (0.32f * reach * ScaleY); }
                    else if (punchHand == 0) atL = Vector3.Lerp(atL, transform.TransformPoint(PunchChain.JabAt), reach);
                    else atR = Vector3.Lerp(atR, transform.TransformPoint(PunchChain.CrossAt), reach);
                }
                if (reach > 0.001f && !fp) { if (punchHand == 0) atL = SoftReach(fistUpperL, fistForeL, fistHandL, atL, reach); else atR = SoftReach(fistUpperR, fistForeR, fistHandR, atR, reach); }
                // (the elbows tucked in and down: a boxer's guard, not wings)
                SolveTwoBone(fistUpperL, fistForeL, fistHandL, atL - back, fistUpperL.position - transform.up * 0.9f - transform.right * 0.12f - transform.forward * 0.05f, w);
                SolveTwoBone(fistUpperR, fistForeR, fistHandR, atR - back, fistUpperR.position - transform.up * 0.9f + transform.right * 0.12f - transform.forward * 0.05f, w);
                if (boardSolving) bFistsW = w; else ParkShieldForFists(w);                                // (and the board that hangs from the left forearm is put back where the eyes carry it: Rts/HumanoidBody.FirstPerson.cs)
            }
            gripTarget[0] = Mathf.Max(fistSaved[0], w); gripTarget[1] = Mathf.Max(fistSaved[1], w);          // (the fingers close; back to what they were when the guard is down)
        }

        // The chest turns into the blow: the cross brings the right shoulder forward (the chest turns to his left), the jab a little of the left; eased with the fist's reach, back with it. Spine and chest only
        // (the legs and feet are not turned); the step into the blow is the controller's (CommanderController.PunchStep).
        void TurnIntoPunch(float w)
        {
            float reach = PunchReachNow, want = punchHand < 0 || reach <= 0f ? 0f : (punchHand == 1 ? -PunchChestTurn : PunchChestTurn * JabTurnShare) * reach;
            punchTurnNow = Mathf.MoveTowards(punchTurnNow, want, 600f * Time.deltaTime);
            if (Mathf.Abs(punchTurnNow) < 0.05f) return;
            if (fistSpine == null) { fistSpine = Bone(HumanBodyBones.Spine); fistChest = Bone(HumanBodyBones.Chest); }
            float a = punchTurnNow * w;
            if (fistSpine != null) fistSpine.rotation = Quaternion.AngleAxis(a * PunchSpineShare, transform.up) * fistSpine.rotation;
            if (fistChest != null) fistChest.rotation = Quaternion.AngleAxis(a * (1f - PunchSpineShare), transform.up) * fistChest.rotation;
        }

        // The punching fist's target kept inside the arm's length (PunchSoftArm of it at full reach), so the elbow stays bent a little instead of locking.
        Vector3 SoftReach(Transform upper, Transform fore, Transform hand, Vector3 at, float reach)
        {
            float len = (fore.position - upper.position).magnitude + (hand.position - fore.position).magnitude, max = len * PunchSoftArm;
            Vector3 d = at - upper.position;
            return d.magnitude > max ? upper.position + d.normalized * max : at;
        }
    }
}
