using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // A spear carried on the march (Rts/CombatClips.cs). The plain walk and run swing the right hand and the spear with it; here the shaft is laid in the world instead of in the
    // swinging fist: the grip stays in the right palm (the hand still moves with the clip), the shaft keeps its own angle, and for a man with two hands free the left hand is brought onto it (the same
    // two-bone solve as the axe's second hand, HumanoidBody.Reach), so the carry is steady however the legs go.
    //   mode 1  two hands (no shield): the shaft ahead and a little across, the tip raised; the left hand on it. The rifle pack's walks and runs (CombatClips.SpearTwo) carry the arms for it.
    //   mode 2  one hand (a shield on the left arm): the spear upright by the right hip, leaning a little ahead, as the sword pack's guarded walk holds a blade.
    // Nothing runs for a body without a mode; a body at rest, acting (a thrust, a wound) or in the saddle gives the weapon back its own hold.
    public partial class HumanoidBody
    {
        public static float SpearTilt = 38f, SpearAcross = 12f, SpearLean = 10f, SpearReachMin = 0.35f, SpearReachMax = 0.95f;          // degrees; metres along the shaft from the right fist

        // A spear-and-shield man standing at ease holds his spear upright too (owner 2026-12-07: "the spear grip seems off", on the soldiers; the pictures of the shot set `speargrip`: all eleven
        // spear soldiers of the five peoples stood with the shaft 47 to 51 degrees from the upright, slanting across the body and in front of the shield's face, the butt out ahead on the ground,
        // because the upright carry below ran only on the march). On in play; ANCIENT_SPEAR_REST=0: the slanting hold at rest, as before.
        public static bool SpearRestOn = Switches.Bool("ANCIENT_SPEAR_REST", true, false);
        public static float SpearRestLean = 4f;          // degrees ahead of the upright, standing (SpearLean on the march)
        float spLean = 10f;
        /// <summary>The spear's angle from the upright now, in degrees (-1 with no spear carried): for the tests.</summary>
        public float SpearFromUpright => spBlade != null ? Vector3.Angle(spBlade.rotation * Vector3.forward, Vector3.up) : -1f;

        int spearMode;
        Transform spBlade, spHold;
        Vector3 spGrip;
        float spSlide, spW;
        bool spHeld;
        Quaternion spRot0, spRotNow;
        Vector3 spPos0, spPosNow;

        public float SpearWeight => spW;
        public Transform SpearBlade => spBlade;

        // From BodyVisuals each frame: how the spear is carried now (0 none) and where it is held. A comparison and a few assignments.
        public void SetSpearCarry(int mode, Transform blade, Transform hold, Vector3 gripLocal, float slide)
        {
            spearMode = blade != null && hold != null ? mode : 0;
            spBlade = blade; spHold = hold; spGrip = gripLocal; spSlide = slide;
        }

        void ApplySpearCarry()
        {
            SpearFistIdle();                                                                      // (the thumb given back when no spear is carried upright: HumanoidBody.SpearFist)
            bool moving = cadenceSpeed > StandSpeed * 2f;
            bool rest = SpearRestOn && spearMode == 2 && !moving && guardGoal <= 0f && !InWork && !OnLadder;          // (standing at ease with spear and shield: upright too, see SpearRestOn)
            float goal = spearMode != 0 && spBlade != null && !mounted && !Acting && (moving || rest) ? 1f : 0f;
            spLean = Mathf.MoveTowards(spLean, moving ? SpearLean : SpearRestLean, Time.deltaTime * 30f);
            if (spearMode == 1) goal *= cBuilt == CombatClips.SpearTwo ? cShare : 0f;
            spW = Mathf.MoveTowards(spW, goal, Time.deltaTime * 6f);
            if (spBlade == null) { spHeld = false; spW = 0f; return; }
            if (spHeld && (spBlade.localRotation != spRotNow || spBlade.localPosition != spPosNow)) spHeld = false;          // (somebody else gave it a new hold: that is the one to come back to)
            if (spW <= 0.001f)
            {
                if (spHeld) { spBlade.localRotation = spRot0; spBlade.localPosition = spPos0; spHeld = false; }
                return;
            }
            TrunkApply();                                                                         // (the shaft is put on the hand as the arms now stand: the trunk solver's ledger goes on first, HumanoidBody.Solvers)
            if (!spHeld) { spRot0 = spBlade.localRotation; spPos0 = spBlade.localPosition; spHeld = true; }
            else { spBlade.localRotation = spRot0; spBlade.localPosition = spPos0; }

            // Where the shaft points: the unit's facing, turned a little across the body and raised.
            Transform par = transform.parent != null ? transform.parent : transform;
            Vector3 up = Vector3.up, fwd = Vector3.ProjectOnPlane(par.forward, up).normalized;
            Vector3 dir;
            if (spearMode == 1)
            {
                dir = Quaternion.AngleAxis(-SpearAcross, up) * fwd;
                dir = Quaternion.AngleAxis(-SpearTilt, Vector3.Cross(up, dir)) * dir;
            }
            else dir = Quaternion.AngleAxis(SpearRestOn ? spLean : SpearLean, Vector3.Cross(up, fwd)) * up;
            if (spearMode == 2) ApplySpearFist(dir, fwd, rest);                                   // the arm and the fist to the upright shaft first (ANCIENT_SPEAR_FIST): see HumanoidBody.SpearFist

            Quaternion rot = SpearLayRot(dir);
            if (SpearGripFloor(rot)) rot = SpearLayRot(dir);                                      // (the fist turned onto a shaft that would run along the hand: HumanoidBody.GripFloor)
            Vector3 grip = spHold.TransformPoint(spGrip);
            Quaternion localRot = Quaternion.Inverse(spHold.rotation) * rot;
            Vector3 localPos = spHold.InverseTransformPoint(grip - rot * new Vector3(0f, 0f, spSlide));
            spBlade.localRotation = localRot; spBlade.localPosition = localPos;
            spRotNow = spBlade.localRotation; spPosNow = spBlade.localPosition;

            if (spearMode == 1) ReachOnShaft(spW);
        }

        // The shaft's turn in the world as it is laid on the hand as the hand now stands: the clip's hold turned onto `dir` by the carry's weight.
        Quaternion SpearLayRot(Vector3 dir)
        {
            Quaternion baseRot = spBlade.rotation;
            Vector3 cur = baseRot * Vector3.forward;
            Quaternion want = Quaternion.FromToRotation(cur, dir) * baseRot;
            return spW >= 0.999f ? want : Quaternion.Slerp(baseRot, want, spW);
        }

        // The left hand onto the shaft, at the spot along it nearest where the clip has it (kept between a hand's breadth and a metre ahead of the right fist).
        void ReachOnShaft(float weight)
        {
            Transform upper = Bone(HumanBodyBones.LeftUpperArm), fore = Bone(HumanBodyBones.LeftLowerArm), wrist = Bone(HumanBodyBones.LeftHand);
            if (upper == null || fore == null || wrist == null) return;
            float scale = transform.lossyScale.y;
            Vector3 origin = spBlade.position, axis = spBlade.rotation * Vector3.forward;
            float t = Mathf.Clamp(Vector3.Dot(wrist.position - origin, axis), spSlide * scale + SpearReachMin * scale, spSlide * scale + SpearReachMax * scale);
            Vector3 target = origin + axis * t;
            Vector3 aim = target - (wrist.position - fore.position).normalized * 0.07f * scale;
            Vector3 pole = upper.position - transform.up * 0.5f - transform.right * 0.35f + transform.forward * 0.1f;
            SolveTwoBone(upper, fore, wrist, aim, pole, weight);
            leftWorkGrip = Mathf.Max(leftWorkGrip, weight);
        }
    }
}
