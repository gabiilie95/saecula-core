using Ancient.Core;
using UnityEngine;

namespace Ancient.Rts
{
    // The sword-and-shield pack in its own facing (the owner's Pro Sword and Shield pack re-imported, job sso 2026-11-12: Assets/ThirdParty/Mixamo/Resources/MixamoSwordSide, docs/plans/sword-sideon-findings.md).
    // The older import (Mixamo/Sword_*, MixamoShield) turned every clip to where its own first pose faces, so the pack's side-on clips (the idle 56 degrees, the block 66, the strafes 65 to 81, the left
    // shoulder to the foe) were all made square and its strafes and blocks could not be used. Here every clip keeps the pack's facing (Editor/ThirdPartyImport.AuthoredFacing): the foe is ahead (+z) in all of
    // them, a strafe to the left goes to the left. The pack is not side-on throughout: its walk forward, walk back and run forward are square marching loops (hips 0 to 2 degrees); the stance, the blocks,
    // the strafes, the in-place blows and the wounds are the side-on ones.
    //
    // THE STANCE ANGLE (RECONSTRUCTED). The pack's 56 to 81 degrees is a fencer's blade-on stance. A man behind a scutum or a Celtic oval board stood with the shield side forward but less bladed: the board
    // has to cover him from chin to knee and he strikes round its edge (docs/plans/combat-reference-findings.md; the feet are contested between the reenactors' schools). So the standing stance of the set
    // is turned back by ONE number, `SwordSideTurn` (degrees against the unit, here 20 to the left): the stance stands 36 degrees side-on, the guard 46, the crouch block 31. The turn is the standing
    // stance's alone (`turnMoving` 0): his steps are in the pack's own facing, where a walk ahead goes ahead and a strafe goes across (turned too, every step had to be made up with a share of another
    // loop, and a planted foot slid 0.39 to 0.49 m per m behind the guard against 0.09 to 0.29). The shield is put in the unit's frame, not the turned body's (HumanoidBody.SwordSide), the head is turned
    // back to the foe by the same number, and for a whole-body blow the turn is let go (the blow is struck ahead as the pack made it).
    //
    // HOW A SECOND SET PLUGS IN (the leader's two-handed style, job l2h): a `LocoSet` here or in a file of its own (idle, the ring of walks and of runs with their measured headings, paces and heels, `turn`,
    // `brace`), its names in a `Files` entry of CombatClips.cs under its family (a new CombatFamily value, a folder: `Folder`, the `loaded` array's length), the whole-body clips in a list
    // that `AddActions` and `WholeBody` read, the blows' windows in `Windows`; then one case in BodyVisuals.TickCombatSet says who takes it. Nothing else knows the sets by name.
    public static partial class CombatClips
    {
        public static float SwordSideTurn = -20f;                     // degrees: the whole set against its unit (see above); 0 is the pack's own stance
        public static float SwordSideReady = 8f;                      // seconds after his last blow or wound a soldier with sword and shield keeps the stance (as ReadySeconds)
        public static float SwordSideBraceAfter = 0.7f;               // seconds the leader stands still behind his guard before he sinks into the crouch block (0: never)
        // The leader's pace behind the side-on guard, as a share of the guard's own (CommanderController.blockSpeed, 2.5 m/s: 1.4 before his gear slows him, 1.1 to 1.2 in a kit). The owner, 2026-11-12:
        // "keep on, slow the guard pace". At 2.0 to 2.5 m/s he stepped between the pack's slow strafes (1.1 to 1.3 m/s) and its fast ones (3.3): the right step took the fast strafe, the left the slow
        // one, and they did not look alike. At this pace both are the pack's low shuffle. A rule of the kit (sword in hand, shield on the arm), not of the camera, so both ends of a wire agree.
        public static float SwordSideGuardSlow = 0.56f;
        public static bool SwordSideDevOff;                           // for the sections that measure the square guard of the pack's own loops (packloco, packpolish, movementfeel): while set nobody takes the side-on set. Not a game switch; the retired ANCIENT_ANIM_SWORDSIDE did this for them
        public static bool SwordSideKit(Data.WeaponKind held, bool shield) => !SwordSideDevOff && shield && FamilyFor(held) == CombatFamily.Shield;

        // Measured on the game's body in the pack's facing (Editor/CombatClipReport.cs, `ANCIENT_CCR_ONLY=SwordSide_`): heading of the planted feet's travel, pace, where the left heel comes down.
        static readonly Dir SsWalkFwd = new Dir("SwordSide_Walk1", 3f, 1.49f, 0.24f), SsWalkBack = new Dir("SwordSide_Walk2", 178f, 1.15f, 0.29f);
        static readonly Dir SsStrafeR = new Dir("SwordSide_Strafe1", 92f, 1.25f, 0.44f), SsStrafeL = new Dir("SwordSide_Strafe2", -90f, 1.09f, 0.03f);
        // (The paces are the whole loop's travel by its planted feet, the same measure the lurch rows are made against (CombatClips.Lurch.cs): 1.50, 1.15, 1.25, 1.09.)
        static readonly Dir SsStrafeRFast = new Dir("SwordSide_Strafe4", 90f, 3.29f, 0.36f);
        // (Until 2026-11-12 the leader stepped at 2.0 to 2.5 m/s behind his guard, between the pack's slow loops (1.1 to 1.5 m/s) and its fast ones (the fast strafes 3.3, the run 4.4, the run backwards
        // 4.0), and each direction had the ONE loop that held its feet best at that pace: the slow loop ahead, back and to the left, the fast strafe to the right (docs/plans/sword-sideon-findings.md,
        // section 5). With the guard's pace lowered (`SwordSideGuardSlow`) every step is the pack's slow loop near its own cadence; the fast strafe is no longer in the set.)

        // A soldier with sword and shield who has just fought: the pack's stance, its walks and slow strafes (above a walk his own run takes over), two idle variants in the same facing.
        public static readonly LocoSet SwordSide = new LocoSet
        {
            family = CombatFamily.SwordSide, idle = "SwordSide_Idle1", directional = true, walkPace = 1.2f, maxSpeed = 2.0f, turn = SwordSideTurn, turnMoving = 0f, lurch = true,
            walk = new[] { SsWalkFwd, SsStrafeR, SsWalkBack, SsStrafeL },
            variants = new[] { "SwordSide_Idle2", "SwordSide_Idle3" },
        };
        // The leader behind his guard: the block's own low stance, a loop for each way he steps turned over as fast as his pace asks (he steps at up to 2.5 m/s there), and the crouch block when he
        // has stood still a moment.
        public static readonly LocoSet SwordSideGuard = new LocoSet
        {
            family = CombatFamily.SwordSide, idle = "SwordSide_BlockIdle", brace = "SwordSide_CrouchBlockIdle", directional = true, walkPace = 1.2f, maxSpeed = 0f, maxCadence = 2.4f, turn = SwordSideTurn, turnMoving = 0f, lurch = true,
            walk = new[] { SsWalkFwd, SsStrafeR, SsWalkBack, SsStrafeL },
        };
#if UNITY_EDITOR
        internal static void SwordSideGuardRightForTests(bool fast) { SwordSideGuard.walk[1] = fast ? SsStrafeRFast : SsStrafeR; }          // (the tuning harness of the section swordside)
#endif
        public static bool IsSwordSide(LocoSet s) => s != null && s.family == CombatFamily.SwordSide;

        // The in-place blows of the pack, played on the whole body from the side-on stance (the pack's other attacks travel a metre and more with the root, which the game does not use), and its deaths.
        public static readonly string[] SwordSideAttacks = { "SwordSide_Slash1", "SwordSide_Slash3" };
        public static readonly string[] SwordSideDeaths = { "SwordSide_Death1", "SwordSide_Death2" };
        static Vector3 SwordSideSlash1 => new Vector3(0.12f, 0.41f, 0.66f);          // 1.50 s: down from the right shoulder (the tip 0.16 m from the chest at 0.41)
        static Vector3 SwordSideSlash3 => new Vector3(0.24f, 0.51f, 0.82f);          // 1.57 s: a backhand from the left (0.44 m at 0.51)

        // (properties, not fields: the tables of CombatClips.cs read them while the class is being set up, and the order of two files' fields is not fixed)
        static string[] SwordSideFiles => new[]
        {
            "SwordSide_Idle1", "SwordSide_Idle2", "SwordSide_Idle3", "SwordSide_BlockIdle", "SwordSide_CrouchBlockIdle",
            "SwordSide_Walk1", "SwordSide_Walk2", "SwordSide_Strafe1", "SwordSide_Strafe2", "SwordSide_Strafe4",
            "SwordSide_Slash1", "SwordSide_Slash3", "SwordSide_Death1", "SwordSide_Death2",
        };
        static readonly string[] SwordSideWhole = { "SwordSide_Idle2", "SwordSide_Idle3", "SwordSide_Slash1", "SwordSide_Slash3", "SwordSide_Death1", "SwordSide_Death2" };
    }
}
