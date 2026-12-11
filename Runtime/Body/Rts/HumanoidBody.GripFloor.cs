using Ancient.Core;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // The hand on the shield's bar and on the spear's shaft in every state (owner 2026-12-10: "Can we also fix shield grips?"; docs/plans/shield-grips.md).
    //
    // The shield: the fist is aligned so that its knuckles lie along the board's bar (the shield's own across axis) and the hand continues the forearm (HumanoidBody.AlignShieldHand). When a take's
    // forearm lies nearly along the bar (a hit's flinch, a blow's twist) the two cannot both hold: outside a blow the hand was left as the clip had it, knuckles 85 to 89 degrees off the bar, and in a blow
    // the wrist bent 12 degrees at most (medunits: the Voivode's guard's round target 71.6 in the attack, 72.4 and 89.3 in the hit, by the phase of the run). A round board held by a bar behind its boss
    // turns with the hand that holds it, and its outline does not change as it turns: so for a round board the board is rolled about its own face normal, by the least turn that puts the bar at least
    // ShieldRollBarMin degrees off the forearm, and the hand then closes round it as always. The handle lies on the roll's axis (behind the middle), so the fist's place, the arm and the board's
    // place are unchanged. A board that is not round (an oval, a scutum, a kite) would show the turn: it is rolled ShieldRollOval degrees at most (0, none, by default).
    //
    // The spear: the carry (HumanoidBody.SpearCarry) lays the shaft in the world through the fist while the hand is where the clip put it. Coming to a stop the carry's weight runs down and the shaft
    // swings from the upright back to the clip's hold through angles that run along the hand (medunits: the skutatos 75.9, the Moorish guard 71.1 in the stop). Before the shaft is laid the hand is turned,
    // by the least turn, until its knuckles are within SpearGripMaxAng degrees of the shaft's line; a hand already within it is not touched.
    //
    // ANCIENT_SHIELD_ROLL=0 / ANCIENT_SPEAR_GRIP_FLOOR=0: the hands as before. Both on in play and in the batch (the tests are what found them).
    public partial class HumanoidBody
    {
        public static bool ShieldRollOn = Switches.Bool("ANCIENT_SHIELD_ROLL", true, true);
        public static bool SpearGripFloorOn = Switches.Bool("ANCIENT_SPEAR_GRIP_FLOOR", true, true);
        public static float ShieldRollBarMin = 53f;          // the least angle between the forearm and the bar, degrees (cos 53 = 0.6: AlignShieldHand then closes the knuckles to within 37 degrees of the bar)
        public static float ShieldRollOval = 0f;             // the most a board that is not round is rolled, degrees
        public static float ShieldRoundAspect = 0.86f;       // a board whose face is at least this wide for its height (or high for its width) is round
        public static float ShieldRollFlipHold = 12f;        // degrees: the side the bar is turned to is kept until the forearm is this far over to the other side (no flip back and forth)
        public static float SpearGripMaxAng = 50f;           // the most the knuckles' line may be off the shaft's line, degrees (the checker's low limit is 55)

        Transform srBoard; int srChecked = -9999; bool srRound; float srSign = 1f;
        /// <summary>The roll the board was given on the last frame (degrees, signed): for the tests.</summary>
        public float ShieldRollLast { get; private set; }
        /// <summary>Times the spear hand was turned onto the shaft: for the tests.</summary>
        public static int SpearGripTurns;

        /// <summary>Whether the board in the hand counts as round (it is rolled to the hand): for the tests.</summary>
        public bool ShieldBoardRound => BoardIsRound();

        // Whether the board in the left hand is round: its face sheet's outline in the board's own frame (y up, z across), looked at again every couple of seconds (a squad's board may be made again).
        bool BoardIsRound()
        {
            if (guardShield == null) return false;
            if (srBoard == guardShield && Time.frameCount - srChecked < 120) return srRound;
            srBoard = guardShield; srChecked = Time.frameCount; srRound = false;
            Bounds b = default; bool any = false, faces = false;
            foreach (var r in guardShield.GetComponentsInChildren<Renderer>(false))
            {
                bool face = OnFootHost.IsShieldFace(r.name);
                if (faces && !face) continue;
                Mesh m = r is SkinnedMeshRenderer smr ? smr.sharedMesh : r.GetComponent<MeshFilter>() != null ? r.GetComponent<MeshFilter>().sharedMesh : null;
                if (m == null) continue;
                if (face && !faces) { faces = true; any = false; }          // (the face sheet alone, when there is one: the board's own outline)
                Bounds mb = m.bounds;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 c = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
                    Vector3 p = guardShield.InverseTransformPoint(r.transform.TransformPoint(c));
                    if (!any) { b = new Bounds(p, Vector3.zero); any = true; } else b.Encapsulate(p);
                }
            }
            if (!any) return false;
            float hi = Mathf.Max(b.extents.y, b.extents.z), lo = Mathf.Min(b.extents.y, b.extents.z);
            srRound = hi > 1e-4f && lo / hi >= ShieldRoundAspect;
            return srRound;
        }

        // From the shield arm's solve, after the arm is on the handle and before the hand is closed round it (HumanoidBody.Solvers.Board and HumanoidBody.Guard): the board rolled about its face normal
        // so that its bar is not along the forearm. `w`: the arm's weight in the solve.
        void RollBoardToForearm(Transform fore, Transform wrist, ref Quaternion pose, float w)
        {
            ShieldRollLast = 0f;
            if (!ShieldRollOn || w <= 0.01f || guardShield == null || fore == null || wrist == null) return;
            float cap = BoardIsRound() ? 180f : ShieldRollCapNotRound;          // (a kite or an oval a little: HumanoidBody.GripKite)
            if (cap <= 0f) return;
            Vector3 n = pose * Vector3.right, across = pose * Vector3.forward;
            Vector3 d = wrist.position - fore.position;
            if (d.sqrMagnitude < 1e-10f) return;
            d.Normalize();
            Vector3 fp = d - n * Vector3.Dot(d, n);                     // the forearm in the board's plane
            float m = fp.magnitude, c = Mathf.Cos(ShieldRollBarMin * Mathf.Deg2Rad);
            if (m <= c) return;                                         // (the forearm comes through the board from behind: any bar is far enough off it)
            fp /= m;
            float cosPhi = Vector3.Dot(fp, across);
            Vector3 a = cosPhi >= 0f ? across : -across;                // the end of the bar nearest the forearm
            float phi = Mathf.Acos(Mathf.Clamp01(Mathf.Abs(cosPhi))) * Mathf.Rad2Deg;
            float need = Mathf.Acos(Mathf.Clamp01(c / m)) * Mathf.Rad2Deg;
            if (phi >= need) return;
            // Turn the bar away from the forearm, on the side it already lies (kept while the forearm is near the bar's line, so a forearm sweeping across it does not flip the board).
            float side = Vector3.Dot(Vector3.Cross(fp, a), n);
            float signed = Mathf.Atan2(side, Vector3.Dot(fp, a)) * Mathf.Rad2Deg;
            if (Mathf.Abs(signed) > ShieldRollFlipHold || srSign == 0f) srSign = signed >= 0f ? 1f : -1f;
            float roll = Mathf.Min(need - phi, cap);
            if (Mathf.Sign(signed) != srSign) roll = Mathf.Min(need + Mathf.Abs(signed), cap);          // (held on the old side: the bar turned through the forearm's line to it)
            roll *= srSign * Mathf.Clamp01(w);
            pose = Quaternion.AngleAxis(roll, n) * pose;
            ShieldRollLast = roll;
        }

        // The board's last turn, at the end of the frame (from LateUpdate, after the forearm's twist is paid out: HumanoidBody.ForearmTwist): the solve above put the bar off the forearm and closed the hand
        // round it, but a later step may still turn the hand (the twist slew holds back a hit's sudden flinch: the Voivode's guard's hit stayed at 72 degrees with the roll alone, the ROG 2026-12-10).
        // So on a round board held in the hand the board itself is turned about its face normal, by the least turn that brings its bar within ShieldRollFinalMax of the knuckles' line (as the board
        // laid on the hand). The handle is on the axis: nothing else moves. The end of the bar it is brought to is kept while the knuckles are nearly square to it (no flip).
        public static float ShieldRollFinalMax = 30f;          // degrees
        float srEnd = 1f;
        /// <summary>The turn the board was given at the end of the last frame (degrees, signed): for the tests.</summary>
        public float ShieldRollFinalLast { get; private set; }
        void ShieldRollFinal()
        {
            ShieldRollFinalLast = 0f;
            if (!ShieldRollOn || guardShield == null || !shieldHeld || shieldDropped || shieldBackW > 0.001f) return;
            float capF = ShieldRollFinalCap(BoardIsRound());          // (a round board all the way; a kite or an oval only in a blow, a little: HumanoidBody.GripKite)
            if (capF <= 0f) return;
            Transform idx = Bone(HumanBodyBones.LeftIndexProximal), lit = Bone(HumanBodyBones.LeftLittleProximal);
            if (idx == null || lit == null) return;
            Vector3 n = guardShield.right, f = guardShield.forward;
            Vector3 k = idx.position - lit.position;
            if (k.sqrMagnitude < 1e-10f) return;
            k.Normalize();
            Vector3 kp = k - n * Vector3.Dot(k, n);
            if (kp.sqrMagnitude < 0.09f) return;                        // (the knuckles through the board: no turn in its plane brings the bar to them)
            kp.Normalize();
            float c = Vector3.Dot(kp, f);
            if (Mathf.Abs(c) > 0.2f) srEnd = c >= 0f ? 1f : -1f;
            float a = Vector3.SignedAngle(f, kp * srEnd, n);
            if (Mathf.Abs(a) <= ShieldRollFinalMax) return;
            float roll = Mathf.Clamp(a - Mathf.Sign(a) * ShieldRollFinalMax, -capF, capF);
            guardShield.rotation = Quaternion.AngleAxis(roll, n) * guardShield.rotation;
            ShieldRollFinalLast = roll;
            ShieldRollFinals++;
        }
        /// <summary>Frames the board was turned at the end of the frame: for the tests.</summary>
        public static int ShieldRollFinals;

        // From the spear's carry (HumanoidBody.SpearCarry), with the shaft's turn `rot` as it would be laid on the hand now: the hand turned by the least turn that brings the line of its knuckles within
        // SpearGripMaxAng of the shaft. True when it turned the hand (the shaft is then laid again on the hand as it now stands).
        bool SpearGripFloor(Quaternion rot)
        {
            if (!SpearGripFloorOn || spW <= 0.001f) return false;
            Transform hand = Bone(HumanBodyBones.RightHand), idx = Bone(HumanBodyBones.RightIndexProximal), lit = Bone(HumanBodyBones.RightLittleProximal);
            if (hand == null || idx == null || lit == null) return false;
            Vector3 k = idx.position - lit.position;
            if (k.sqrMagnitude < 1e-10f) return false;
            k.Normalize();
            Vector3 shaft = rot * Vector3.forward;
            Vector3 t = Vector3.Dot(k, shaft) >= 0f ? shaft : -shaft;
            float ang = Vector3.Angle(k, t);
            if (ang <= SpearGripMaxAng) return false;
            Quaternion q = Quaternion.RotateTowards(Quaternion.identity, Quaternion.FromToRotation(k, t), ang - SpearGripMaxAng + 1f);
            hand.rotation = q * hand.rotation;
            SpearGripTurns++;
            return true;
        }
    }
}
