using Ancient.Core;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // The run as a whole figure (job rnf; the owner, 2026-11-13: "normal running looks a bit goofy and rigid"; docs/plans/run-feel-findings.md). The legs' loops are the right ones for the pace (the civil
    // run and the sword run take a stride of 3.1 to 3.3 m, 180 to 195 steps a minute at 5 m/s; every other run in the project is a 2.4 m jog or a 5.8 m bound: Editor/RunClipReport.cs), but above the hips
    // the two are a different man: the civil run (weapon away, an axe, a spear, a falx, a bow) stands bolt upright (the back 1 to 4 degrees forward with the run fix's lean in it) with both forearms held
    // level at a right angle, the fists before the chest and never behind the hip; the sword run is hunched 30 degrees with the weapon arm all but still; and the sprint leans 33 to 38. After the animator,
    // the lean and the weight shift, at a run:
    //   the back   is brought to one lean for the pace (RunFeelLean, RunFeelLeanSword at a run; the sprint keeps its clip's own), from the hips up, by the difference from what the pose has (read from the
    //              bones every frame, eased over a stride), and most of the change is taken out of the neck and head, which also keep the way they look through the shoulders' twist;
    //   the arms   an empty arm swings from the hip to the chest: the upper arm a little further back and the elbow opening as it goes back; the sword run's weapon arm is swung against the legs; a weapon
    //              in the hand in the civil run (an axe, a spear, a falx) is carried lower and swung less, so that it does not flail;
    //   the shield on the arm is tucked to his side, turned out and rides with the stride (HumanoidBody.Guard asks RunFeelShield for the carried pose).
    // The arms come before every pose that owns them (the shield's solve, the fists, work, a load held, a tool on the shoulder, the grip of a two-handed weapon are all applied after this and fade it), so
    // a carry pose still has the last word. The leader, and everybody near the camera who runs (as the run fix); a dozen bone reads and turns a frame for such a body, nothing for anyone else, no
    // allocation. Cosmetic and local: nothing here touches the feet, the hit resolution, the wire or a save. ANCIENT_RUN_FEEL=0: as before.
    public partial class HumanoidBody
    {
        public static bool RunFeelOn = Switches.Raw("ANCIENT_RUN_FEEL") != "0";
        public static float RunFeelLean = 12f, RunFeelLeanSword = 12f;        // degrees the line from the hips to the neck leans at a run: weapon away or carried, and in the sword stance
        public static float RunFeelLeanMax = 28f;                             // the most the back is turned either way to get there
        public const float RunFeelLeanGain = 1.6f;                            // degrees of turn shared up the back for one degree of the line from the hips to the neck (the spine's bones are above the hips: measured 0.61 to 0.66 of a degree for one)
        public static float RunFeelHead = 0.7f, RunFeelHeadYaw = 0.6f;        // the share of the back's change taken out of the neck and head, and of the head's turn from side to side
        public static float RunFeelArmMean = -28f;                            // degrees: the middle of an empty arm's swing (0 hangs straight down, negative behind: the fist comes back to the hip; the civil run has the right arm at -5 and the left at -30)
        public static float RunFeelElbow = 16f, RunFeelElbowSwing = 20f;      // degrees an empty arm's elbow opens, and the more as the arm goes back
        public static float RunFeelSwordLeft = 0.3f;                          // the share of the swing taken out of the sword run's left arm when it carries no shield
        public static float RunFeelSwordSwing = 13f;                          // degrees each way the sword run's weapon arm is swung against the legs
        public static float RunFeelCarryDamp = 0.7f, RunFeelCarryDrop = 8f; // a weapon in the hand at the civil run: the share of the arm's swing taken out, and how far the elbow opens to carry it low
        public static Vector3 RunFeelShieldAt = new Vector3(-0.07f, -0.03f, -0.07f);       // the carried shield at a run, against its place at a walk (body units: further out, lower, drawn back)
        public static float RunFeelShieldYaw = -20f, RunFeelShieldLean = 4f, RunFeelShieldRide = 0.035f, RunFeelShieldRock = 4f;       // turned out, leant, and how far it rides fore and aft and turns with the stride
        public static float RunFeelCrowdLean = 0f;                          // the share of the back's correction a villager or soldier gets (the leader's is 1): at 1 their shoulders rolled 20 degrees at a run against 8, at 0.5 14; 0 is the clips' own back, as in 0.28.0
        public static bool RunFeelCrowdArms = false;                          // the arms' run feel for villagers and soldiers (off: the clips' own swing, as in 0.28.0)
        public static float RunFeelFrom = 2.8f, RunFeelFull = 3.8f;           // m/s of cadence between which it comes in

        // The leader's run on the free pack's forward run (the owner, 2026-11-13: "Slower, grounded run"): `HumanM@Run01_Forward` in the run slot of his stances in place of the civil and the sword run, and
        // his run pace down to RunGroundedPace (CommanderController.Awake), where that loop steps at its own cadence (3.97 m/s at body scale 1, a stride of 2.38 m, 27% of flight, 4.8 cm of bob against
        // 47% and 7.8). The sprint, the walk and everybody else's run are as they were. ANCIENT_RUN_GROUNDED=0: the old loops and the old 5 m/s.
        public static bool RunGroundedOn = Switches.Raw("ANCIENT_RUN_GROUNDED") != "0";
        public const float RunGroundedPace = 4.2f;
        public const string RunGroundedClip = "HumanM@Run01_Forward";
        public static float RunGroundedArmShare = 0.3f, RunGroundedArmMean = -24f, RunGroundedElbow = 10f;   // job owc (owner, 2026-11-14: its empty arms swing too wide), then lrs (2026-11-15: still flailing, hands 75 cm against the civil run's 53): the share of the loop's arm swing kept (about 38 of its 128 degrees: hands 52 cm), and the degrees more the elbows are bent
        public static float RunFeelLeanGrounded = 16f;                        // the grounded run's lean (its clip leans 20)
        int rfLoop = -1; bool rfSwapped, rfClipsAsked; readonly int[] rfWas = new int[3];
        public bool RunGrounded => rfSwapped;

        // From Loco, before the weights: the leader's run slot is the grounded loop while the switch is on (a comparison a frame; the loop is made the first time).
        void RunGroundedTick()
        {
            bool want = RunGroundedOn && RunFeelOn && !LeaderJogOn && legsFollow && loops != null;
            if (want == rfSwapped) return;
            if (want)
            {
                if (rfLoop < 0)
                {
                    if (!rfClipsAsked) { rfClipsAsked = true; if (Clip(RunGroundedClip) == null) AddClips("KevinIglesias"); }
                    if (Clip(RunGroundedClip) == null || !graph.IsValid()) return;
                    Loops[RunGroundedClip] = new Vector2(3.97f, 0f);          // (pace and the left heel: Editor/RunClipReport, the pack's audit)
                    rfLoop = AddLoop(RunGroundedClip);
                }
                for (int s = 0; s < 3; s++) { rfWas[s] = stanceLoops[s, 2]; stanceLoops[s, 2] = rfLoop; }
            }
            else for (int s = 0; s < 3; s++) stanceLoops[s, 2] = rfWas[s];
            rfSwapped = want;
        }

        float runFeelW, rfLean, rfHeadYaw, rfArmR, rfArmL;
        bool rfInit;
        bool rfLookKnown; Vector3 rfLookLocal;
        Transform rfHips, rfNeck, rfHead, rfSpine, rfChest, rfUpper, rfArmRT, rfArmLT, rfForeR, rfForeL, rfHandR, rfHandL;
        public float RunFeelWeight => runFeelW;

        void ApplyRunFeel()
        {
            if (!RunFeelOn && runFeelW <= 0f) return;
            bool leader = legsFollow;
            bool want = RunFeelOn && !mounted && !backward && !InWork && animator != null && cadenceSpeed > RunFeelFrom && climbWeight < 0.01f && (leader || (!L2Leader && L2Near()));
            float goal = 0f;
            if (want)
            {
                // how much of the pose is a run or a sprint loop (the stances' shares are in the loops' weights)
                float run = 0f;
                for (int s = 0; s < Stances; s++) if (stanceWeight[s] > 0f) run += loops[stanceLoops[s, 2]].weight * (s == (int)Stance.Bow && stanceLoops[s, 2] == stanceLoops[0, 2] && stanceWeight[0] > 0f ? 0f : 1f);
                float sprint = loops[stanceLoops[0, 3]].weight;
                if (jgFast >= 0) run += loops[jgFast].weight;          // (the civil run key's loop is a run too: HumanoidBody.PacesGait)
                rfJogG = JogOnGrounded ? Mathf.Clamp01(loops[stanceLoops[0, 2]].weight / Mathf.Max(0.001f, run)) : 0f;
                goal = Mathf.Clamp01(run + sprint) * LoopLegWeight() * (1f - cShare) * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(RunFeelFrom, RunFeelFull, cadenceSpeed));
                rfRun = Mathf.Clamp01(run / Mathf.Max(0.001f, run + sprint));
            }
            runFeelW = Mathf.MoveTowards(runFeelW, goal, Time.deltaTime * 4f);
            if (runFeelW <= 0.01f) { rfInit = false; rsInit = false; rsRollInit = false; return; }
            if (rfHips == null)
            {
                rfHips = Bone(HumanBodyBones.Hips); rfNeck = Bone(HumanBodyBones.Neck) ?? Bone(HumanBodyBones.Head); rfHead = Bone(HumanBodyBones.Head);
                rfSpine = Bone(HumanBodyBones.Spine); rfChest = Bone(HumanBodyBones.Chest); rfUpper = Bone(HumanBodyBones.UpperChest);
                rfArmRT = Bone(HumanBodyBones.RightUpperArm); rfArmLT = Bone(HumanBodyBones.LeftUpperArm); rfForeR = Bone(HumanBodyBones.RightLowerArm); rfForeL = Bone(HumanBodyBones.LeftLowerArm);
                rfHandR = Bone(HumanBodyBones.RightHand); rfHandL = Bone(HumanBodyBones.LeftHand);
            }
            if (rfHips == null || rfNeck == null || rfSpine == null || rfHead == null || rfArmRT == null || rfArmLT == null || rfForeR == null || rfForeL == null || rfHandR == null || rfHandL == null) return;
            Vector3 up = transform.up, fwd = transform.forward, right = transform.right;
            float k = 1f - Mathf.Exp(-Time.deltaTime / 0.3f);          // (the pose's own numbers eased over about a stride: the stride's rocking stays, the mean is what is corrected)
            float w = runFeelW;

            // ---- the back
            Vector3 back = TrunkPoint(rfNeck.position, rfNeck == rfHead ? 4 : 3) - rfHips.position;          // (the bones as the ledger will leave them: HumanoidBody.Solvers)
            float lean = Mathf.Atan2(Vector3.Dot(back, fwd), Vector3.Dot(back, up)) * Mathf.Rad2Deg;
            Quaternion headRot = TrunkRotation(rfHead.rotation, 4);
            if (!rfLookKnown) { rfLookKnown = true; rfLookLocal = Quaternion.Inverse(headRot) * fwd; }          // (the way the face looks, in the head bone's frame: taken once, the first time he runs; only its change is used)
            Vector3 look = headRot * rfLookLocal;
            float headYaw = Mathf.Atan2(Vector3.Dot(look, right), Vector3.Dot(look, fwd)) * Mathf.Rad2Deg;
            float armR = ArmSwing(TrunkPoint(rfArmRT.position, 8), TrunkPoint(rfForeR.position, 10), fwd, up), armL = ArmSwing(TrunkPoint(rfArmLT.position, 7), TrunkPoint(rfForeL.position, 9), fwd, up);
            if (!rfInit) { rfInit = true; rfLean = lean; rfHeadYaw = headYaw; rfArmR = armR; rfArmL = armL; }
            else { rfLean = Mathf.Lerp(rfLean, lean, k); rfHeadYaw = Mathf.Lerp(rfHeadYaw, headYaw, k); rfArmR = Mathf.Lerp(rfArmR, armR, k); rfArmL = Mathf.Lerp(rfArmL, armL, k); }
            float sword = Mathf.Clamp01(stanceWeight[(int)Stance.Sword]);
            bool jog = leader && LeaderJogOn;          // (the leader's jog is 0.28.0's run: HumanoidBody.LeaderJog)
            rfJog = jog;
            float target = rfSwapped ? RunFeelLeanGrounded : Mathf.Lerp(RunFeelLean, RunFeelLeanSword, sword);
            float turn = Mathf.Clamp((target - rfLean) * RunFeelLeanGain, -RunFeelLeanMax, RunFeelLeanMax) * w * rfRun * (jog ? 0f : leader ? 1f : RunFeelCrowdLean);          // (a sprint keeps its own lean: the correction goes out as the sprint's loop comes in)
            if (Mathf.Abs(turn) > 0.05f)
            {
                bool upper = rfUpper != null;
                Rotate(HumanBodyBones.Spine, right, turn * (upper ? 0.5f : 0.6f));
                if (rfChest != null) Rotate(HumanBodyBones.Chest, right, turn * (upper ? 0.3f : 0.4f));
                if (upper) Rotate(HumanBodyBones.UpperChest, right, turn * 0.2f);
                float h = -turn * RunFeelHead * 0.5f;
                if (rfNeck != rfHead) Rotate(HumanBodyBones.Neck, right, h);
                Rotate(HumanBodyBones.Head, right, h);
            }
            if (leader && rfSwapped) RunGroundedRoll(w * rfRun, fwd, up, RunGroundedRollDamp);
            else if (jog) RunGroundedRoll(w * rfRun, fwd, up, JogOnMocap ? MocapSet.RollDamp : RunJogRollDamp, gripTarget[(int)Hand.Right] > 0.5f && sword > 0.5f ? RunJogTwistDamp : 0f);          // (the grounded loop's shoulders rocked 10.5 degrees: the civil run's 13 less a third, the owner's 'flailing': HumanoidBody.RunFeelSteady)
            if (leader && RunFeelHeadYaw > 0f && !MocapSet.Active)          // (the MoCap Online set holds the head by its own stabiliser: HumanoidBody.MocapSet)
            {
                float y = -Mathf.DeltaAngle(rfHeadYaw, headYaw) * RunFeelHeadYaw * w * 0.5f;
                if (rfNeck != rfHead) Rotate(HumanBodyBones.Neck, up, y);
                Rotate(HumanBodyBones.Head, up, y);
            }

            // ---- the arms (not while an action, a held load or work has them; the shield's arm is the shield's)
            float free = w * (1f - ActionWeight) * (1f - holdEnv);
            if (free <= 0.02f || (!leader && !RunFeelCrowdArms)) { rsInit = false; return; }          // (townsfolk and soldiers keep the clips' own arms: the owner's flail, 2026-11-14)
            TrunkEnd();                                                                            // (the arms below read and turn the bones themselves: the ledger goes on first)
            float f = Mathf.Sin(phase * Mathf.PI * 2f + SwayArmPhase * Mathf.Deg2Rad);          // the right arm is forward at +1 (the clips' own swing: HumanoidBody.Weight)
            bool armed = gripTarget[(int)Hand.Right] > 0.5f && carryW < 0.5f, steadied = false;
            if (carryW < 0.5f && spW < 0.5f)
            {
                if (jog)
                {
                    if (armed && sword > 0.5f && (JogOnMocap ? MocapSet.SteadyShare : RunJogSteadyShare) > 0f) { RunSteadyArm(rfArmRT, rfForeR, rfHandR, free * rfRun, JogOnMocap ? MocapSet.SteadyShare : RunJogSteadyShare); steadied = true; }          // (the MoCap set's KBS run swings the weapon arm like the grounded loop did: held as steadily, MocapSet.SteadyShare)
                    else if (rfJogG > 0.01f && !armed) GroundedArm(rfArmRT, rfForeR, rfHandR, armR, free * rfJogG);          // (the jog on the grounded loop: its empty arms as the grounded run's, job jg2)
                }          // (the jog's weapon arm is the clip's own, the sword run's, held a little more steadily)
                else if (sword > 0.5f && !rfSwapped) { Turn(rfArmRT, right, -RunFeelSwordSwing * f * free * rfRun); }
                else if (armed && rfSwapped && RunSteadyOn && sword > 0.5f) { RunSteadyArm(rfArmRT, rfForeR, rfHandR, free); steadied = true; }          // (the grounded loop's arm swing would draw the blade through 100 degrees: held where the loop has it on average, HumanoidBody.RunFeelSteady)
                else if (armed)
                {
                    Turn(rfArmRT, right, Mathf.DeltaAngle(rfArmR, armR) * RunFeelCarryDamp * free);          // (toward its own mean: a turn about the right axis by plus the angle is back)
                    OpenElbow(rfArmRT, rfForeR, rfHandR, RunFeelCarryDrop * free);
                }
                else if (rfSwapped) GroundedArm(rfArmRT, rfForeR, rfHandR, armR, free);          // (the grounded run's empty arms: 128 degrees about -27 and the elbows at 66, calmed to about two-thirds of the swing)
                else
                {
                    Turn(rfArmRT, right, Mathf.Clamp(rfArmR - turn - RunFeelArmMean, -25f, 25f) * free * rfRun);          // (the back's turn has already taken the arm with it)
                    OpenElbow(rfArmRT, rfForeR, rfHandR, (RunFeelElbow - RunFeelElbowSwing * f) * free * rfRun);
                }
            }
            if (!steadied) rsInit = false;
            bool shieldArm = shieldCarried && guardShield != null && shieldBackW < 0.5f && !shieldDropped;
            if (rfSwapped) { if (!shieldArm && leftWorkGrip < 0.05f) GroundedArm(rfArmLT, rfForeL, rfHandL, armL, free); }
            else if (jog)
            {
                if (!shieldArm && leftWorkGrip < 0.05f)
                {
                    Turn(rfArmLT, right, Mathf.DeltaAngle(rfArmL, armL) * (JogOnMocap ? MocapSet.ArmCalm : RunJogArmCalm) * free * rfRun * (1f - rfJogG));
                    if (rfJogG > 0.01f) GroundedArm(rfArmLT, rfForeL, rfHandL, armL, free * rfJogG);
                }
            }          // (the free arm's swing toward its own mean: the sword run's flailed 84 cm)
            else if (!shieldArm && leftWorkGrip < 0.05f && sword > 0.5f) Turn(rfArmLT, right, Mathf.DeltaAngle(rfArmL, armL) * RunFeelSwordLeft * free * rfRun);          // (the sword run's free left arm flails: 114 degrees, the fist a metre fore and aft)
            else if (!shieldArm && leftWorkGrip < 0.05f)
            {
                Turn(rfArmLT, right, Mathf.Clamp(rfArmL - turn - RunFeelArmMean, -25f, 25f) * free * rfRun);
                OpenElbow(rfArmLT, rfForeL, rfHandL, (RunFeelElbow + RunFeelElbowSwing * f) * free * rfRun);
            }
        }
        float rfRun = 1f, rfJogG; bool rfJog;

        // An empty arm on the grounded run loop: the swing about its mean (-24, measured) cut to RunGroundedArmShare, the elbow a little more bent (only the arm's own rotation: no allocation).
        void GroundedArm(Transform arm, Transform fore, Transform hand, float now, float free)
        {
            float g = free * rfRun;
            Turn(arm, transform.right, Mathf.DeltaAngle(RunGroundedArmMean, now) * (1f - RunGroundedArmShare) * g);          // (toward its own mean: a turn about the right axis by plus the angle is back)
            OpenElbow(arm, fore, hand, -RunGroundedElbow * g);
        }

        static void Turn(Transform b, Vector3 axis, float degrees) { b.rotation = Quaternion.AngleAxis(degrees, axis) * b.rotation; }

        // The upper arm's swing in the plane of the way he goes: 0 hangs straight down, positive forward (degrees).
        static float ArmSwing(Vector3 shoulder, Vector3 elbow, Vector3 fwd, Vector3 up)
        {
            Vector3 a = elbow - shoulder;
            return Mathf.Atan2(Vector3.Dot(a, fwd), -Vector3.Dot(a, up)) * Mathf.Rad2Deg;
        }

        // The elbow straightened by so many degrees (never to less than 25 of bend; a negative number bends it).
        static void OpenElbow(Transform shoulder, Transform elbow, Transform hand, float degrees)
        {
            Vector3 u = elbow.position - shoulder.position, f = hand.position - elbow.position;
            Vector3 axis = Vector3.Cross(f, u);
            if (axis.sqrMagnitude < 1e-8f) return;
            float bend = Vector3.Angle(u, f);
            degrees = Mathf.Min(degrees, Mathf.Max(0f, bend - 25f));
            if (Mathf.Abs(degrees) < 0.05f) return;
            elbow.rotation = Quaternion.AngleAxis(degrees, axis.normalized) * elbow.rotation;
        }

        // From ApplyGuard with the carried pose of the shield (the body's own frame): at a run it is tucked to his side, turned out, and rides with the stride.
        void RunFeelShield(ref Vector3 carryAt, ref float carryYaw, ref float carryLean)
        {
            float w = runFeelW * (1f - SideOnWeight);
            if (w <= 0.01f || mounted || (rfJog && rfRun > 0.5f)) return;          // (the jog's shield is as 0.28.0 carried it)
            float f = Mathf.Sin(phase * Mathf.PI * 2f + SwayArmPhase * Mathf.Deg2Rad);
            carryAt += (RunFeelShieldAt + new Vector3(0f, 0f, -RunFeelShieldRide * f)) * w;          // (forward as the left arm would go: against the right arm)
            carryYaw += (RunFeelShieldYaw + RunFeelShieldRock * f) * w;
            carryLean += RunFeelShieldLean * w;
        }

#if UNITY_EDITOR
        // The way the head looks (for the section's measure: the head bone's own axes are not the face's on every rig).
        public Vector3 RunFeelLook()
        {
            var h = Bone(HumanBodyBones.Head); if (h == null) return transform.forward;
            if (!rfLookKnown) { rfLookKnown = true; rfLookLocal = Quaternion.Inverse(h.rotation) * transform.forward; }
            return h.rotation * rfLookLocal;
        }
        // What the legs are playing now, for the logs of the section runfeel: every loop with a weight, the stances' shares, the run fix.
        public string RunFeelState()
        {
            var sb = new System.Text.StringBuilder();
            if (loops != null) foreach (var l in loops) if (l.weight > 0.01f) sb.Append($"{l.name} {l.weight:0.00} ");
            sb.Append($"| stance {stance} civil {stanceWeight[0]:0.00} sword {stanceWeight[1]:0.00} bow {stanceWeight[2]:0.00} | combat set {(cBuilt != null ? cBuilt.family.ToString() : "-")} {cShare:0.00} pack {packShare:0.00} | run fix {runFixW:0.00} run feel {runFeelW:0.00} (run share {rfRun:0.00}, grounded {rfSwapped}) | carry {shieldCarryW:0.00} back {shieldBackW:0.00} guard {guardW:0.00} tool {carryW:0.00} spear {spW:0.00} grip {gripTarget[0]:0.0} | cadence {cadenceSpeed:0.00} action {ActionWeight:0.00} lean {leanForward:0.0}");
            return sb.ToString();
        }
#endif
    }
}
