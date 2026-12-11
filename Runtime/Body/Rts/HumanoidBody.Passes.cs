using Ancient.Core;
using UnityEngine;

namespace Ancient.Rts
{
    // Step 4 of the animation refactor (docs/plans/anim-diagnosis-2026-11-23.md, 4.2 and section 5): the fix-ups after the animator run as FOUR passes, each once, in this order, in place of one flat list of 55 calls:
    //   P1 Trunk and pelvis: the hips' base (lurch, the legs' turn, the capture's thigh line), the reaction's bend, lean, weight, run feel, idle life, the blow's step and the recoil of the pelvis, and the ONE limit on
    //      how far the trunk may lean (TrunkLimit; it was after the ground work and the foot IK, and is now the last word on the trunk: it turns the spine about its own place, so the hips' lift by the ground work, a
    //      translation, does not change it).
    //   P2 Legs and feet: the ground under them, the body up out of the floor, knees, stops, locks, the capture's feet, the foot IK, run feet, the wound's and the blow's feet.
    //   P3 Arms and props: the board and the guard, fists, the parry, hands, the weapon's grip, the lock at a contact, work, carry, aim, the climb, the board on the back. They are posed on the body where it now
    //      stands (the legs have done with the hips), which before was true for the hips only.
    //   P4 Own eyes: the leader's body cleared out of his own view.
    // Behaviour is the same by design (the same functions, the same order inside each pass; only the legs' steps no longer sit between the trunk's and the arms'); every number the combat and body sections check holds.
    // The old flat list (HumanoidBody.LateSteps, ANCIENT_ANIM_PASSES=0) was deleted on 2026-12-10 (stage A3 of docs/plans/anim-pipeline-streamline.md): the passes had been on in play and in a batch run since November.
    // Two steps are the pelvis's and the legs' at once (the thighs' line, the feet's width at ease) and stay in P1 where they stood, so the order they had against the trunk's steps is kept.
    public partial class HumanoidBody
    {
        /// <summary>The number of top-level steps LateUpdate runs (the old list: 57 calls; the passes: 4, with the stray ones before them).</summary>
        public const int LateStepsOld = 57, LateStepsPasses = 6;

        void LatePasses()
        {
            KeepInPlace();                                      // see HumanoidBody.Actions
            RagdollFallBlend();                                 // a man getting up from a fall in physics: the ragdoll's pose into the clip's (ANCIENT_RAGDOLL_FALL), see HumanoidBody.RagdollFall
            bool seen = FixAlways || (workDetail && (bodyRenderer == null || (UseLabSeen ? seenByLab : bodyRenderer.isVisible)));     // the cosmetic fixes below are for bodies somebody sees, and near (BodyVisuals' level of detail)
            bool nearFeet = FixAlways || (fixDetail && seen);
            PassTrunk(nearFeet);
            PassLegs(nearFeet);
            PassArms(seen);
            PassEyes();
        }

        // P1: everything that turns or shifts the trunk and the pelvis, ending with the limit.
        void PassTrunk(bool nearFeet)
        {
            const bool sol = true;                              // the trunk solver (HumanoidBody.Solvers): steps that only turn the trunk's bones gather their turns, one apply before the next reader
            trunkDefer = false;
            ApplyEyesReaction();                                // the leader's own eyes: a reaction's bend above the hips at 40%, see HumanoidBody.Eyes
            ApplyCombatLurch();                                 // a stance's shuffle goes forward unevenly: see HumanoidBody.CombatLurch
            trunkDefer = sol;
            ApplyLegsTurn();                                    // see HumanoidBody.Strafe
            ApplyMocapIkHips();                                 // the thighs' line turned to the way he moves, the chest kept (ANCIENT_MOCAP_IK): see HumanoidBody.MocapIk
            ApplyLean();                                        // the leader's additive lean, see HumanoidBody.Lean
            ApplyHeadNod();                                     // a counter's trader looks a little down, see HumanoidBody.HeadNod
            ApplyRunFix();                                      // the leader's civil run: the trunk held, see HumanoidBody.RunFix (its measure is read off the ledger's result: HumanoidBody.Solvers)
            ApplyWeight();                                      // the leader's weight shift: trunk, arms, head held level, see HumanoidBody.Weight
            ApplyRunFeel();                                     // the run as a whole figure: the back's lean, the arms, see HumanoidBody.RunFeel
            TrunkEnd();                                         // (solve 1: everything above, one turn for each bone)
            ApplyRunMocapHead();                                // the leader's head held through a run (ANCIENT_MOCAP_SET), see HumanoidBody.MocapSet
            ApplyFolkBearing();                                 // a townsperson's own bearing: the old bent forward (ANCIENT_TOWNSFOLK_VARIETY), see HumanoidBody.Folk
            ApplyIdleLife();                                    // people standing about: breath, the weight on one leg then the other, a drifting head, elbows that give (near the camera only), see HumanoidBody.IdleLife
            ApplyNotice();                                      // people notice the leader on foot: the head to him, a wary lean, a look toward a blow (ANCIENT_NOTICE), see HumanoidBody.Notice
            ApplyL2Ease();                                      // the leader sheathed, a soldier at ease: the feet no wider than the hips (near the camera), see HumanoidBody.Loco2
            ApplyGownStance();                                  // a woman in a long gown stands with her feet together (ANCIENT_SKIRT_HANG): see HumanoidBody.GownStance
            trunkDefer = sol;
            ApplyL2Lean();                                      // a lean into a start, a stop, a curve and under a load; the head first into a turn (near the camera), see HumanoidBody.Loco2
            ApplySpearCarry();                                  // a marching spearman's spear held steady, the left hand on the shaft: see HumanoidBody.SpearCarry
            ApplyBlowStepPelvis(nearFeet);                      // the pelvis into the blow, before the feet are worked on it (ANCIENT_BLOW_STEP): see HumanoidBody.BlowStep
            ApplyRecoilPelvis(nearFeet);                        // a blow turned on a guard: the hips down and back (ANCIENT_RECOIL): see HumanoidBody.Recoil
            ApplyAttackPose(nearFeet);                          // the limit on the trunk's lean, after every writer of the trunk: see HumanoidBody.TrunkLimit
            TrunkEnd();                                         // (solve 2: the locomotion lean, the 20 degree limit on what it and the steps above left; the hips' steps above only move the pelvis, a turn of it puts the ledger on first)
        }

        void TrunkEnd() { TrunkApply(); trunkDefer = false; }

        // P2: the ground under the feet, the body up out of it, then the legs' steps from the knees to the feet, the foot IK last of the solves.
        void PassLegs(bool nearFeet)
        {
            FootTrace(1); FootIkBegin(nearFeet);                              // the ground under the feet and the pelvis down to it: see HumanoidBody.FootIk
            bool feet = nearFeet && GroundFeetOn && (FeetBusy() || liftHeldL > 0.008f || liftHeldR > 0.008f);       // and the feet of those who walk, work or fight, or have just stopped, or are still held up: not of a crowd standing about (see HumanoidBody.Ground)
            if (nearFeet && (speedNow <= GroundBodyMaxSpeed || bodyLiftHeld > 0.001f) && !BlowStepHoldsFeet) ApplyGroundBody(); else { groundLifted = 0f; bodyLiftHeld = 0f; }                // the body up out of the floor: see HumanoidBody.Ground
            ApplyRunKnees(nearFeet);                            // the leader's run: the heel kick capped, see HumanoidBody.RunLegs
            SteadyKnees(); FootTrace(2);                        // see HumanoidBody.Legs
            ApplyFeet(); FootTrace(3);
            ApplyL2Feet(nearFeet);                              // a start's planted foot held, the feet stepping round in a turn on the spot: see HumanoidBody.Loco2Feet
            if (feet) { if (!ikOn) { ApplyGround(); ApplyRunReach(); } ApplyStopStep(); }       // see HumanoidBody.Ground, .RunLegs and .Stop (the foot IK stands in for the lift and the reach while it works)
            else if (nearFeet && (stopL.held || stopR.held)) ApplyStopStep();
            FootLockEnd();                                      // a foot that is down stays where it came down, through a corner: see HumanoidBody.FootLock
            MocapIkFeet();                                      // the capture's feet locked to the world and its stride warped to the real pace (ANCIENT_MOCAP_IK): see HumanoidBody.MocapIk
            FootTrace(4); ForeignLegs(); FootTrace(5);                                      // a foreign figure's shorter legs: see HumanoidBody.Foreign
            FootIkEnd(); FootTrace(6);                                        // each foot turned to the slope and put on the ground: see HumanoidBody.FootIk
            ApplyRunFeet(); FootTrace(7);                                     // the leader's feet along the way he runs, after the foot IK: see HumanoidBody.RunFeet
            ApplyStandReactFeet(nearFeet);                      // a wound on the whole body: the feet kept where they stood (ANCIENT_STAND_REACT): see HumanoidBody.StandReact
            ApplyBlowStepFeet();                                // the rear foot pinned, the lead foot stepping into the blow, after the foot IK and the run's feet: see HumanoidBody.BlowStep
        }

        // P3: the arms, the board and what is held, on the body the first two passes made.
        void PassArms(bool seen)
        {
            if (BoardSolverOn) { PassArmsSolved(seen); return; }          // the board and the arms as one solve (ANCIENT_SOLVER_BOARD): see HumanoidBody.Solvers.Board
            ApplyGuard(seen);                                   // see HumanoidBody.Guard
            ApplyFistGuard();                                   // the leader's guard with his weapon away: see HumanoidBody.FistGuard
            ApplyParry();                                       // the leader's guard with a weapon and no shield: see HumanoidBody.NoShieldBlock
            ApplyWallBrace();                                   // the leader's empty hand to a wall he stands or walks beside (ANCIENT_BRACE): see HumanoidBody.Brace
            ApplyHands();
            ApplyEyesHand();                                    // the leader's own eyes: the weapon hand on the table's arc, the arm behind a turn of the view, see HumanoidBody.Eyes
            ApplyClimb();                                       // see HumanoidBody.Climb
            ApplyWorkRig();                                     // see HumanoidBody.Work
            ApplyMeleeGrip();                                   // the weapon of the leader's own melee clips: see HumanoidBody.Melee
            ApplyImpactLockHand();                              // the weapon hand pinned at a blow's contact, then dragged on or rebounded (ANCIENT_IMPACT_LOCK): see HumanoidBody.ImpactLock
            if (raisedTool != null) ApplyRaisedOut();
            if (workLen > 0f) ApplyWork();
            else if (holding || holdEnv > 0.001f) ApplyHold();
            if (seen) ApplyCarry();                             // an axe or pick on the shoulder: see HumanoidBody.Carry
            if (aimTool != null && seen) ApplyAim();            // a crossbow to the shoulder: see HumanoidBody.Aim
            ApplyShieldFinal();                                 // the board on the back, after the arms have done: see HumanoidBody.ShieldWork
        }

        // P4: the leader's own eyes.
        void PassEyes()
        {
            ApplyEyesClear();                                   // the body leaned out of the clear space round them, see HumanoidBody.Eyes
        }
    }
}
