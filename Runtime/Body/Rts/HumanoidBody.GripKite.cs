using Ancient.Core;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // The hand on the bar of a board that is not round: kites, ovals, scuta (owner 2026-12-10, "fix shield grips"; docs/plans/shield-grips.md, round 3). A round board is turned to the hand
    // (HumanoidBody.GripFloor); a kite or an oval would show that turn, so for them two smaller things together:
    //   the wrist   bends up to ShieldWristReach degrees toward square to the bar outside a blow too (a blow keeps its own 12: the bent wrist straightened the scutum's attack elbow) (AlignShieldHand's `bend`: before, 0 outside a blow and ShieldWristBend = 12 in one,
    //               so a hit's flinch left the knuckles 85 to 89 degrees off the bar), and
    //   the board   is turned about its face normal up to ShieldRollKite degrees toward the same (a board held a little canted, as a strapped kite is).
    // Together they take a forearm lying along the bar from 90 degrees off to about 45. A hand already near the bar is not touched by either (AlignShieldHand bends only past |dot| 0.6, the roll only
    // past ShieldRollBarMin). ANCIENT_SHIELD_KITE_GRIP=0: kites and ovals as before (the round boards keep ANCIENT_SHIELD_ROLL).
    public partial class HumanoidBody
    {
        public static bool ShieldKiteGripOn = Switches.Bool("ANCIENT_SHIELD_KITE_GRIP", true, true);
        public static float ShieldWristReach = 30f;          // degrees: the wrist's bend toward square to the bar on a board that is not round
        public static float ShieldRollKite = 12f;            // degrees: the most a board that is not round is turned toward the forearm

        // The wrist's bend for the hand's alignment: a blow's ShieldWristBend as before, or on a board that is not round the reach, outside a blow.
        float ShieldBendFor(bool blow)
        {
            sgBlow = KiteArmKept(blow); sgBlowFrame = Time.frameCount;
            float b = blow ? ShieldWristBend : 0f;
            if (ShieldKiteGripOn && !sgBlow && guardShield != null && !BoardIsRound()) b = Mathf.Max(b, ShieldWristReach);          // (a blow keeps its own bend: see below)          // (not in a blow: the bent wrist moved the fist and the arm went 3.4 degrees straighter in the scutum's attack, shieldgripskite on the ROG 2026-12-10; the blow keeps its 12 and the cant)
            return b;
        }

        // The most a board that is not round is turned in the solve (RollBoardToForearm): none in a blow, where the turned board turned the hand and the arm went straighter (the next step instead).
        float ShieldRollCapNotRound => ShieldKiteGripOn && !InBlowNow ? Mathf.Max(ShieldRollOval, ShieldRollKite) : ShieldRollOval;

        // In a blow the arm is left exactly as before (the elbow is the blow's: the scutum's sword attacks went 3.3 to 3.4 degrees straighter with the wrist bent or the board turned in the solve, ROG
        // 2026-12-10) and the board alone is turned at the end of the frame (ShieldRollFinal), about its handle's axis, by at most ShieldRollKiteBlow: no bone moves (the gladiator's attack 71.9 to 73.5 off).
        public static float ShieldRollKiteBlow = 15f;          // degrees
        // The arm kept as before: a blow, and any other action but a wound (an attack's wind-up and recovery are actions whose clip is not yet, or no longer, the blow's).
        bool KiteArmKept(bool blow)
        {
            if (blow) return true;
            if (!Acting) return false;
            string f = ActionClip(true, out _), u = ActionClip(false, out _);
            string c = f ?? u;
            return c == null || !c.StartsWith("Hit");
        }
        bool sgBlow; int sgBlowFrame = -9;
        bool InBlowNow => sgBlow && Time.frameCount - sgBlowFrame <= 1;
        float ShieldRollFinalCap(bool round) => round ? 180f : ShieldKiteGripOn ? ShieldRollKiteBlow : 0f;          // (in every state: no bone moves; a wound's flinch after the solve is caught too)
    }
}
