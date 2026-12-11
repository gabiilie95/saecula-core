using System.Collections.Generic;
using Ancient.Combat;
using Ancient.Core;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // A wound, a stagger, a block or a parry taken by a man STANDING plays on the whole body (ANCIENT_STAND_REACT; item 1 of docs/plans/combat-anim-audit-findings.md). Until now every one of them played in the
    // upper-body mask, so the legs kept the stance loop while the arms flinched and a hit had no weight below the belt. Now, for a one-shot reaction asked for while the body stands (not moving, not mounted, not at
    // work, not on a ladder, not in the leader's own first-person view, not held on its last frame as a raised guard is), the clip is put in the whole-body layer: the hips drop, the knees give and the legs
    // take the clip's own weight shift. Two things keep it from being a pop or a skate:
    //   * the foot IK stays on for it (HumanoidBody.FootIk reads `standReact`), so the soles stay on the floor;
    //   * each foot's ball is pinned at the place it stood when the reaction began (the foot IK's own two-bone solve, as the step into a blow does it, HumanoidBody.BlowStep), until the reaction fades.
    // A body that moves off while it plays gives the legs back (the layer fades in a tenth of a second); a body that is walking or running when it is hit keeps the upper mask, as before, since its legs belong
    // to the gait. All bodies take it (the leader, soldiers, townsfolk who fight): it lives in the body, not in who plays the clip.
    // Cost: nothing while no reaction plays; for a reaction near the camera at the Full level two two-bone solves a frame; no allocation (the clip table is built once).
    public partial class HumanoidBody
    {
        public static bool StandReactOn = Switches.Bool("ANCIENT_STAND_REACT", true, false);
        public static bool FpReactOn = Switches.Bool("ANCIENT_FP_REACT", true, false);          // in the leader's own eyes the whole-body reaction, the recoil and the flinch are put in at FpReactScale of their size (the view is the head: more would shake it)
        public static float FpReactScale = 0.4f;
        public static float StandReactMaxSpeed = 0.5f;          // metres a second: a body faster than this keeps the upper mask (and gives the legs back if it starts to move)
        public static float StandReactBreak = 0.35f;            // metres the root may go from where the reaction began before the feet stop being pinned (a shove, a stagger's step: HumanoidBody.StaggerSteps)

        static readonly Dictionary<string, bool> standReactNames = new Dictionary<string, bool>();

        // The clips this is for: the wounds (the Quaternius impact and hit clips, the axe's and the great sword's, the bow's), the blocks. NOT the held guard (Sword_BlockIdle, Axe_BlockIdle) and not the knockback, which is
        // a whole-body clip already.
        public static bool IsStandReactClip(string clip)
        {
            if (clip == null) return false;
            if (standReactNames.TryGetValue(clip, out bool v)) return v;
            v = clip == "Hit_Chest" || clip == "Hit_Head" || clip.StartsWith("Sword_Impact") || clip.StartsWith("GSword_Impact") || clip.StartsWith("Axe_React") || clip == "Axe_BlockReact"
             || clip.StartsWith("Bow_React") || clip == "Sword_Block" || clip == "Sword_Block2" || YummyPack.IsReaction(clip) || MeleeMocap.IsReaction(clip) || Ancient.Combat.HitSideRules.Is(clip);
            standReactNames[clip] = v;
            return v;
        }

        // The clips that are in the upper-body layer and can also be asked for on the whole body join the whole-body layer's list too.
        void AddStandReactClips()
        {
            var names = new List<string>(upperCh.index.Keys);
            foreach (var n in names) if ((IsStandReactClip(n) || PackAttacks.IsAttack(n) || IsBlowTake(n)) && !fullCh.index.ContainsKey(n)) fullCh.index[n] = 0;
        }

        // Does a reaction asked for now play on the whole body?
        bool StandReactNow(bool hold) => StandReactOn && StandWhole(hold);

        // The rules of standing, for any clip that may take the legs: not held on its last frame, not mounted, at work or on a ladder, not moving, not over a roll, a climb or a pose, not the leader's own eyes.
        bool StandWhole(bool hold)
        {
            if (hold || mounted || InWork || OnLadder || animator == null) return false;
            if (speedNow > StandReactMaxSpeed) return false;
            if (fullCh.Active && !fullCh.standReact && !idlePlaying && !(AnimLayersOn && fullCh.packAtk)) return false;          // (a roll, a climb, a work stance or a pose has the legs)
            if (!FpReactOn && EyesNow(out _, out _)) return false;                           // (the leader's own eyes: the spine's 40% bend, HumanoidBody.Eyes, and with ANCIENT_FP_REACT the legs' drive at 40% too)
            return true;
        }

        // The layer a reaction clip is played in; null for any other clip (Play's own choice).
        Channel StandReactChannel(string clipName, bool upper, bool hold)
        {
            bool atk = PackAttacks.IsAttack(clipName), take = AnimLayersOn && IsBlowTake(clipName) && !ShieldBlowUpper;
            if (!atk && !take && !IsStandReactClip(clipName)) return IsBlowTake(clipName) && upperCh.index.ContainsKey(clipName) ? upperCh : null;          // (a take with the layers off stays in the upper mask, though it is listed in both now)
            bool inUpper = upperCh.index.ContainsKey(clipName), inFull = fullCh.index.ContainsKey(clipName);
            if (!inUpper && !inFull) return null;
            if (atk) return inFull && (!inUpper || (!upper && PackAttacks.LegsOn && StandWhole(false) && !EyesNow(out _, out _))) ? fullCh : upperCh;          // (a pack attack: his legs while he stands, also when held raised; never in the leader's own eyes)
            if (take) return inFull && (!inUpper || (!upper && StandWhole(false) && !EyesNow(out _, out _))) ? fullCh : upperCh;          // (any other blow's take: his legs while he stands, as the pack's; the arms and head on the move: HumanoidBody.BlowLayer)
            if (inFull && (!inUpper || (!upper && StandReactNow(hold)))) return fullCh;
            return upperCh;
        }

        // ---- the feet

        bool srPinned;
        bool jabHips;                                           // the own jab's hips are being held to the height they stood at (the take was filmed on a person of another size: its hips went to the floor)
        public static float JabHipsDown = 0.10f, JabHipsUp = 0.04f;
        Vector3 srHipsRel;                                      // the hips in the body's own frame as they were shown (the clip's sway and step back is taken out again: StandReactHips)
        Vector3 srBallL, srBallR, srYawL, srYawR, srRoot;
        float srCapL, srCapR;
        Vector3 srHomeL, srHomeR;                               // where each foot stands in the body's own frame (the place a catch step brings it back to)
        Vector3 csPinL, csPinR, csFromL, csFromR;                // the world places the feet are held at now, and where a foot in flight set out from
        float csTL = -1f, csTR = -1f, csW, csStepGap;            // a foot's flight 0..1 (-1: on the ground), how much the shove holds the legs, the pause between steps
        Vector3 csPrevRoot, csVel; bool csHaveRoot;
        public bool StandReactActive => fullCh != null && fullCh.Active && fullCh.standReact;
        public static long StandReactsBegun;                   // what was done (the tests count)

        // A reaction begins in the whole-body layer: where the feet stand now (the last frame's pose, the foot IK's solve included).
        void StandReactBegin(string clipName)
        {
            if (WholeBlowClip(clipName))
            {
                fullCh.keepIk = true;
                if (hipsT == null) hipsT = Bone(HumanBodyBones.Hips);
                if (hipsT != null) { srHipsRel = transform.InverseTransformPoint(hipsT.position); jabHips = true; }
                return;
            }          // (his legs are the take's: the foot IK keeps the soles on the floor, no pin)
            if (!IsStandReactClip(clipName) || !StandReactOn) return;
            fullCh.standReact = true;
            StandReactsBegun++;
            PinFeet();
        }

        // Both balls of the feet held where they stand now (a stand reaction's, and a recoil's).
        void PinFeet()
        {
            srPinned = false;
            if (animator == null || mounted || !FindLegs() || toesL == null || toesR == null) return;
            float s = ScaleY;
            srBallL = toesL.position; srBallR = toesR.position;
            srYawL = FlatTo(toesL.position - ankleL.position); srYawR = FlatTo(toesR.position - ankleR.position);
            srCapL = Mathf.Clamp(srBallL.y - FloorAt(srBallL), 0f, 0.3f * s); srCapR = Mathf.Clamp(srBallR.y - FloorAt(srBallR), 0f, 0.3f * s);
            srRoot = transform.position;
            srHomeL = transform.InverseTransformPoint(srBallL); srHomeR = transform.InverseTransformPoint(srBallR);
            csPinL = srBallL; csPinR = srBallR; csTL = csTR = -1f; csW = 0f; csHaveRoot = false; csVel = Vector3.zero; csStepGap = 0f;
            if (hipsT == null) hipsT = Bone(HumanBodyBones.Hips);
            srHipsRel = hipsT != null ? transform.InverseTransformPoint(hipsT.position) : Vector3.zero;
            srPinned = true;
        }

        // Each frame: a body that moves off gives the legs back.
        void StandReactTick()
        {
            if (fullCh == null || !fullCh.Active || !fullCh.standReact) return;
            if (speedNow > StandReactMaxSpeed && fullCh.left > FadeOut * 0.5f) fullCh.left = FadeOut * 0.5f;
        }

        public static float StandReactHipsHold = 0.75f;           // the share of the clip's horizontal hip travel taken out again (the legs are pinned; the drive of HumanoidBody.Recoil gives the weight instead)

        // Before the foot IK: the whole-body clip's own sideways and back-and-forth travel of the hips is mostly taken out (the Quaternius impacts sway the pelvis 7 to 8 cm with the feet planted and one leg already at its
        // reach: the pinned foot was dragged in). Its height and the turn stay; the recoil's drive (a wound's too) puts the weight in.
        void ApplyStandReactHips(bool near)
        {
            if (fullCh != null && fullCh.Active && fullCh.keepIk && jabHips && fullCh.weight > 0.001f && near && hipsT != null && animBand == AnimLod.Full && !mounted)
            {
                Vector3 now = transform.InverseTransformPoint(hipsT.position), dd = srHipsRel - now;
                float y = Mathf.Clamp(now.y - srHipsRel.y, -(fullCh.packAtk && AttackPoseOn ? AttackHipsDown : JabHipsDown) * ScaleY, JabHipsUp * ScaleY);
                Vector3 fix = new Vector3(dd.x * StandReactHipsHold, srHipsRel.y + y - now.y, dd.z * StandReactHipsHold);
                hipsT.position += transform.TransformVector(fix) * fullCh.weight;
                return;
            }
            if (!srPinned || fullCh == null || !fullCh.Active || !fullCh.standReact || fullCh.weight <= 0.001f) return;
            if (!near || mounted || animator == null || animBand != AnimLod.Full || InWork || OnLadder || BlowStepHoldsFeet || hipsT == null) return;
            Vector3 d = srHipsRel - transform.InverseTransformPoint(hipsT.position);
            d.y = EyesNow(out _, out _) ? d.y * (1f - FpReactScale) : 0f;          // (in the eyes the clip's own dip is kept at 40%)
            hipsT.position += transform.TransformVector(d) * (StandReactHipsHold * fullCh.weight);
        }

        // ---- catch steps (ANCIENT_CATCH_STEPS; item 2): a body shoved along the ground (a stagger, a heavy blow) keeps its feet under it by stepping, not by skating
        public static bool CatchStepsOn = Switches.Bool("ANCIENT_CATCH_STEPS", true, false);
        public static float CatchTrigger = 0.26f, CatchLead = 0.12f, CatchTime = 0.22f, CatchArc = 0.09f, CatchMinSpeed = 0.35f;       // metres from its place a planted foot is let go at, how far ahead of it it lands, seconds in the air, metres up; the shove speed that holds the legs
        public static long CatchStepsTaken;                    // what was done (the tests count)
        public bool CatchStepping => srPinned && (csTL >= 0f || csTR >= 0f);

        // After the foot IK: both balls held where they stood, by the reaction's weight (and a recoil's: HumanoidBody.Recoil, which also steps one of them); a body that is shoved along steps to keep them under it; let go when the
        // body is not near the camera at the Full level (or, with the catch steps off, when the root has been taken away).
        void ApplyStandReactFeet(bool near)
        {
            bool stand = fullCh != null && fullCh.Active && fullCh.standReact, recoil = RecoilActive;
            float dt = Time.deltaTime * LocalTime;
            // the root's speed on the ground (the shove)
            Vector3 root = transform.position;
            if (srPinned && csHaveRoot && dt > 1e-5f) { Vector3 v = (root - csPrevRoot) / dt; v.y = 0f; csVel = Vector3.Lerp(csVel, v, 1f - Mathf.Exp(-dt / 0.05f)); }
            csPrevRoot = root; csHaveRoot = true;
            bool shoved = CatchStepsOn && srPinned && csVel.magnitude > CatchMinSpeed && (stand || recoil || csW > 0.01f) && speedNow <= StandReactMaxSpeed;
            csW = Mathf.MoveTowards(csW, shoved ? 1f : 0f, dt / (shoved ? 0.05f : 0.2f));
            if (!srPinned || !(stand || recoil || csW > 0.001f)) { srPinned = false; csW = 0f; csTL = csTR = -1f; return; }
            if (!near || mounted || animator == null || animBand != AnimLod.Full || InWork || OnLadder || BlowStepHoldsFeet || !FindLegs()) return;
            float w = Mathf.Max(stand ? fullCh.weight : 0f, recoil ? RecoilFeetWeight : 0f, csW);
            w = FallLegsKeep(w);          // (a knock-down has the legs: the feet a recoil or a catch step holds are let go, HumanoidBody.FallLegs)
            if (w <= 0.001f) return;
            if (!CatchStepsOn)
            {
                Vector3 d = root - srRoot; d.y = 0f;
                float away = d.magnitude;
                if (away > StandReactBreak) { srPinned = false; return; }
                w *= 1f - Mathf.SmoothStep(0.5f * StandReactBreak, StandReactBreak, away);
            }
            else
            {
                float s = ScaleY;
                if (csStepGap > 0f) csStepGap -= dt;
                CatchFoot(true, ref csPinL, ref csFromL, ref csTL, srHomeL, dt, s);
                CatchFoot(false, ref csPinR, ref csFromR, ref csTR, srHomeR, dt, s);
            }
            Vector3 l = csPinL, r = csPinR;
            float liftL = 0f, liftR = 0f;
            if (CatchStepsOn) { liftL = CatchLift(csTL); liftR = CatchLift(csTR); }
            if (recoil && csTL < 0f && csTR < 0f) RecoilFootOffsets(ref l, ref r, out liftL, out liftR);
            l.y = FloorAt(l) + srCapL + liftL * ScaleY; r.y = FloorAt(r) + srCapR + liftR * ScaleY;
            PlaceFoot(true, l, 0f, w, srYawL, out _);
            PlaceFoot(false, r, 0f, w, srYawR, out _);
        }

        float CatchLift(float t) => t < 0f ? 0f : CatchArc * Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI);

        // One foot: planted at its pin until the body has been carried further than the trigger from where the foot belongs (its home in the body's frame); then it flies to the home plus a lead along the shove, lands, and is planted there.
        void CatchFoot(bool left, ref Vector3 pin, ref Vector3 from, ref float t, Vector3 homeLocal, float dt, float s)
        {
            Vector3 home = transform.TransformPoint(homeLocal), lead = csVel.sqrMagnitude > 1e-4f ? csVel.normalized * (CatchLead * s) : Vector3.zero;
            Vector3 flat = pin - home; flat.y = 0f;
            bool other = left ? csTR >= 0f : csTL >= 0f;
            if (t < 0f)
            {
                if (csVel.magnitude > CatchMinSpeed && ((flat.magnitude > CatchTrigger * s && !other && csStepGap <= 0f) || flat.magnitude > 2f * CatchTrigger * s)) { t = 0f; from = pin; CatchStepsTaken++; }
                else return;
            }
            t += dt / CatchTime;
            Vector3 to = home + lead; to.y = 0f;
            float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
            Vector3 f = from; f.y = 0f;
            pin = Vector3.Lerp(f, to, u);
            if (t >= 1f) { t = -1f; csStepGap = 0.06f; }
        }
    }
}
