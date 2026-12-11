using System.Collections.Generic;
using Ancient.Core;
using Ancient.Combat;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // The legs. Standing, walking, running and sprinting are loops blended by speed; what keeps the feet from sliding is that
    //   * every loop knows the ground speed its feet keep (its pace, measured on these bodies by AnimationLab and scaled with the body: the
    //     people are drawn at 0.94, the founder at 1.02),
    //   * the loops being blended walk in step: one step phase is shared by all of them, each loop placed so that its left heel comes down
    //     at the same moment (two loops out of step blend into a stumble, and the feet skate between them),
    //   * the steps come as fast as the real ground speed needs for the stride the blend is taking, so starting off, slowing down and
    //     stopping dead do not leave the feet skating (the blend between loops still eases in and out over a fifth of a second; the
    //     cadence follows the speed at once, and the legs stop where they are when the body stops).
    // Each stance (at rest, sword at the ready, bow) has its own idle, walk and run; the sprint is shared.
    public partial class HumanoidBody
    {
        public enum Stance { Civil = 0, Sword = 1, Bow = 2, Hurt = 3, Drunk = 4 }          // (the last two: a mood's own loops in place of the civil ones, HumanoidBody.Mood)
        const int Stances = 5;

        // The pace of each loop at body scale 1 (m/s) and where in it the left heel comes down (0..1). From AnimationLab's clips section, the
        // pace checked against the slide of the feet in the game (its slide section): see docs/ANIMATION_AUDIT.md.
        static readonly Dictionary<string, Vector2> Loops = new Dictionary<string, Vector2>
        {
            ["Loco_Walk"] = new Vector2(1.51f, 0.26f),
            ["Loco_Run"] = new Vector2(4.50f, 0.38f),
            ["Sword_Walk"] = new Vector2(0.90f, 0.24f),       // a guarded shuffle: one foot drags within the clip itself, so it is not used
            ["Sword_Run"] = new Vector2(3.75f, 0.29f),
            ["Walk_Loop"] = new Vector2(1.16f, 0.96f),
            ["Jog_Fwd_Loop"] = new Vector2(6.2f, 0.02f),
            ["Sprint_Loop"] = new Vector2(8.30f, 0.98f),
            // The owner's packs (Rts/EverydayClips.cs; AnimationLab `everyday`, the paces then set against the slide in the game by the section animeveryday): the women's walk and run, the injured and the drunk.
            ["LocoF_Walk"] = new Vector2(1.42f, 0.30f),
            ["LocoF_Run"] = new Vector2(3.61f, 0.33f),
            ["Injured_Walk"] = new Vector2(1.08f, 0.50f),
            ["Injured_Run"] = new Vector2(2.60f, 0.05f),
            ["Drunk_Walk"] = new Vector2(0.56f, 0.12f),
            // The MoCap Online samples (Rts/HumanoidBody.MocapSet.cs): the pace and heel are the set's table.
            [MocapSet.Walk] = MocapSet.Loops[MocapSet.Walk], [MocapSet.Jog] = MocapSet.Loops[MocapSet.Jog], [MocapSet.Run] = MocapSet.Loops[MocapSet.Run], [MocapSet.SwordWalk] = MocapSet.Loops[MocapSet.SwordWalk], [MocapSet.SwordRun] = MocapSet.Loops[MocapSet.SwordRun],
            ["Walk_Formal_Loop"] = new Vector2(1.15f, 0.96f),          // the walk of a man on duty (Rts/AnimSwaps.cs; AnimationLab clips: pace L 1.14 R 1.16, left heel down at 0.96)
        };
        public static float PaceOf(string clip) => Loops.TryGetValue(clip, out var p) ? p.x : 0f;

        // The leader's run clips made symmetric (Editor/RunClipSymmetry.cs, Resources/RunSym; docs/plans/leader-movement-feel-2-findings.md): Sprint_Loop, Sword_Run and Loco_Run are not the same on the left and the right
        // (the sprint's left heel kicks to a 131 degree knee bend against the right's 116, the right foot lands at 54% of the stride, the sword run's left foot hovers 7.6 cm through its stance), so a copy of each has the legs
        // matched half a loop apart. Used by every body made while RunSymOn (ANCIENT_RUN_LEGS) is true; `RunSymShift` is how much later (a share of the loop) the left heel lands in the copy, added to its `Loops` phase.
        public static bool RunSymOn = Switches.Raw("ANCIENT_RUN_LEGS") != "0";
        static readonly Dictionary<string, float> RunSymShift = new Dictionary<string, float> { ["Sprint_Loop"] = 0.0175f, ["Sword_Run"] = -0.0150f, ["Loco_Run"] = -0.0025f };
        static Dictionary<string, AnimationClip> symClips;
        static AnimationClip SymClip(string name)
        {
            if (symClips == null)
            {
                symClips = new Dictionary<string, AnimationClip>();
                foreach (var c in ClipLib.All("RunSym")) if (c.name.EndsWith("_Sym")) symClips[c.name.Substring(0, c.name.Length - 4)] = c;
            }
            return symClips.TryGetValue(name, out var clip) ? clip : null;
        }
        // The women's bodies take a slightly shorter stride on the same clips.
        public const float FemaleStride = 0.96f;

        // Below this the body counts as standing; the walk eases in up to `WalkFrom` of its pace.
        const float StandSpeed = 0.15f, WalkFrom = 0.55f;
        // How fast the blend between loops follows the speed (m/s per second), and the cadence's own smoothing (seconds).
        public static float BlendRate = Ancient.Combat.ResponseTable.LegsBlendRate, CadenceSmoothing = Ancient.Combat.ResponseTable.CadenceSmoothing;
        // The loops' own foot IK (Unity's retarget correction, which puts the feet where the clip had them). A switch for measuring.
        public static bool LoopFootIK = true;

        sealed class Loop
        {
            public string name;
            public AnimationClipPlayable p;
            public float length, pace, down;      // seconds; m/s at scale 1; phase of the left heel
            public bool moving;
            public float weight;
        }

        Loop[] loops;                               // one per clip, shared between stances
        int[,] stanceLoops;                         // [stance, slot]: slots are idle, walk, run, sprint
        readonly float[] stanceWeight = { 1f, 0f, 0f, 0f, 0f };
        Stance stance;
        bool bowStance, swordStance;
        float phase, cadenceSpeed;

        public Stance CurrentStance => stance;
        // Moving backwards (a missile trooper stepping back from a foe while facing it): the loops run backwards, so the feet step back too.
        public bool backward;
        public bool SwordStance => stance == Stance.Sword;
        public float StepPhase => phase;

        // Fighters with a sword at the ready stand and move in the sword-and-shield style; archers hold the bow at rest.
        public void SetStance(bool sword) { swordStance = sword; PickStance(); }
        public void SetBowStance(bool bow) { bowStance = bow; PickStance(); }
        void PickStance() { stance = swordStance && !EaseStanceWanted && Clip("Sword_Idle") != null ? Stance.Sword : bowStance && !EaseStanceWanted && Clip("Bow_Idle") != null ? Stance.Bow : mood != Mood.None ? MoodStance : Stance.Civil; }

        // The clips the people's code asks for that are not in the project (for the smoke test: none should be missing). Every loop of every
        // stance, every walking loop's pace, every action the fighting, working and the founder's moves play.
        public static List<string> MissingClips()
        {
            var missing = new List<string>();
            void Need(string n) { if (Clip(n) == null && !missing.Contains(n)) missing.Add(n); }
            foreach (var n in new[] { "Loco_Idle", "Loco_Walk", "Loco_Run", "Sprint_Loop", "Sword_Idle", "Sword_Run", "Bow_Idle" }) Need(n);
            foreach (var n in new[] { "Loco_Walk", "Loco_Run", "Sprint_Loop", "Sword_Run" }) if (PaceOf(n) <= 0f) missing.Add(n + " (no pace)");
            foreach (var set in new[] { SwordAttacks, SwordHits, SwordDeaths, CivilIdles, FighterIdles, BowIdles, BowShot, BowHits, BowDeaths, SpearThrusts, MeleeClips })
                foreach (var n in set) Need(n);
            foreach (var n in new[] { "Death01", "Hit_Chest", "Hit_Head", "Sword_Attack", "Roll", "Loco_Jump", "Sword_Block", "Work_Forage", "Spell_Simple_Shoot", "Sword_PowerUp" }) Need(n);
            foreach (var w in Works.Values) Need(w.clip);                       // the strokes of work (HumanoidBody.Work)
            return missing;
        }

        // A number from 0 to 1 that is this body's own (from the order the bodies were made in: the global random stream, which seeded tests and the simulation draw on, is not touched).
        static uint bodiesMade;
        public static void PinBodiesMade(uint n) { bodiesMade = n; }          // (a test that wants the same phases on every run: the next body made is number n + 1)
        uint ownSeed;
        public static bool OwnPhase = true;                      // (off for measuring what it was: every body in step)
        float OwnFraction(int salt)
        {
            if (!OwnPhase) return 0f;
            if (ownSeed == 0) ownSeed = ++bodiesMade;
            uint h = ownSeed * 2654435761u + (uint)salt * 40503u;
            h ^= h >> 15; h *= 2246822519u; h ^= h >> 13; h *= 3266489917u; h ^= h >> 16;
            return (h & 0xFFFFFF) / (float)0x1000000;
        }

        AnimationMixerPlayable BuildLoco()
        {
            string Pick(string mixamo, string fallback) => Clip(mixamo) != null ? mixamo : fallback;
            string idle = Pick("Loco_Idle", "Idle_Loop"), walk = Pick("Loco_Walk", "Walk_Loop"), run = Pick("Loco_Run", "Jog_Fwd_Loop"), sprint = "Sprint_Loop";
            string swIdle = Pick("Sword_Idle", idle), swWalk = walk, swRun = Pick("Sword_Run", run);
            if ((build != BodyBuild.Female || MocapSet.Women) && MocapSet.Ready()) { idle = MocapSet.Idle; walk = MocapSet.Walk; run = MocapSet.Jog; swIdle = MocapSet.SwordIdle; swWalk = MocapSet.SwordWalk; swRun = MocapSet.SwordRun; }          // (the MoCap Online set, ANCIENT_MOCAP_SET; a woman keeps her own: the pack has no woman's walk, and a man's gait on her is wrong)
            WomensLoops(ref walk, ref run);                         // (a woman's own walk and run, the owner's pack: HumanoidBody.Mood)
            if (build == BodyBuild.Female && (MocapSet.Active || walk == "LocoF_Walk")) { swWalk = walk; swRun = run; }
            var sets = new[,]
            {
                { idle, walk, run, sprint },
                { swIdle, swWalk, swRun, sprint },          // the sword walk shuffles (its feet slide): the plain walk (the set's own KBS walk with the MoCap Online set)
                { Pick("Bow_Idle", idle), walk, run, sprint },
            };
            var names = new List<string>();
            stanceLoops = new int[Stances, 4];
            for (int s = 0; s < 3; s++)
                for (int k = 0; k < 4; k++)
                {
                    int at = names.IndexOf(sets[s, k]);
                    if (at < 0) { at = names.Count; names.Add(sets[s, k]); }
                    stanceLoops[s, k] = at;
                }
            for (int s = 3; s < Stances; s++) for (int k = 0; k < 4; k++) stanceLoops[s, k] = stanceLoops[0, k];          // (a mood's loops are made when he first has one)

            var mixer = AnimationMixerPlayable.Create(graph, names.Count);
            loops = new Loop[names.Count];
            for (int i = 0; i < names.Count; i++)
            {
                var clip = Clip(names[i]);
                float symShift = 0f;
                if (RunSymOn && RunSymShift.TryGetValue(names[i], out symShift)) { var sym = SymClip(names[i]); if (sym != null) clip = sym; else symShift = 0f; }
                var l = new Loop { name = names[i], length = clip != null ? clip.length : 1f };
                l.moving = Loops.TryGetValue(names[i], out var info);
                l.pace = LoopPaceTweak(names[i], info.x); l.down = Mathf.Repeat(info.y + symShift, 1f);
                l.p = AnimationClipPlayable.Create(graph, clip);
                l.p.SetApplyFootIK(LoopIk);
                if (l.moving) l.p.SetSpeed(0);                     // placed by hand each frame (see Loco)
                else l.p.SetTime(OwnFraction(i + 1) * l.length);    // an idle breathes from a moment of its own: a crowd made in one frame must not sway as one
                graph.Connect(l.p, 0, mixer, i);
                mixer.SetInputWeight(i, 0f);
                loops[i] = l;
            }
            loops[stanceLoops[0, 0]].weight = 1f;
            mixer.SetInputWeight(stanceLoops[0, 0], 1f);
            phase = OwnFraction(0);                                 // and the step of a walk from its own: a mob does not march in step (a squad's marching order is its places, not its feet)
            return mixer;
        }

        // The legs for a ground speed of `metersPerSecond` (the real one, as measured from how far the unit moved).
        void Loco(float metersPerSecond, float dt)
        {
            float scale = StrideScale;
            smoothSpeed = Mathf.MoveTowards(smoothSpeed, metersPerSecond, BlendRate * dt);
            blendMulSm = Mathf.MoveTowards(blendMulSm, blendMul, 2f * dt);
            cadenceSpeed = Mathf.Lerp(cadenceSpeed, metersPerSecond, dt <= 0f ? 0f : 1f - Mathf.Exp(-dt / CadenceSmoothing));
            if (mounted) OnFootHost.Hoof?.Invoke(this, cadenceSpeed, dt);          // (a rider: the horse's hoofbeats, Audio/FreeAssets.cs)
            ArmCarryTick();
            DutyWalkTick(metersPerSecond);                        // (the formal walk of a man on duty, only at its own pace: HumanoidBody.AnimSwaps)
            RunGroundedTick();                                    // the leader's run slot: the grounded loop (HumanoidBody.RunFeel)
#if UNITY_EDITOR
            McoTrialTick();                                       // the motion-capture trial's loops, with ANCIENT_MCO_TRIAL (HumanoidBody.McoTrial)
#endif
            if (MocapSet.Active) MocapFastTick(); else          // (the MoCap Online set: the Shift run's loop beside the jog, HumanoidBody.MocapSet)
            JogUnarmedTick();                                     // and his unarmed jog's clip (HumanoidBody.LeaderJog)
            float v = smoothSpeed * blendMulSm, moveShare = 1f;          // (blendMul: the loops are picked by the pace without the skills' extra, HumanoidBody.PaceBlend)
            L2Gait(metersPerSecond, dt, scale, ref v, ref moveShare);          // the stance eased in and out over a start and a stop (HumanoidBody.Loco2; nothing with its switches off)

            // How much of each stance (a change of weapon blends over a fifth of a second).
            for (int s = 0; s < Stances; s++) stanceWeight[s] = Mathf.MoveTowards(stanceWeight[s], (int)stance >= 3 ? MoodGoal(s) : s == (int)stance ? 1f : 0f, dt * (s >= 3 || (int)stance >= 3 ? MoodBlend : StateLegRate()));

            foreach (var l in loops) l.weight = 0f;
            if (mounted) loops[stanceLoops[0, 0]].weight = 1f;          // in the saddle: the idle's upper body, the legs set astride (LateUpdate)
            else
                for (int s = 0; s < Stances; s++)
                {
                    float sw = stanceWeight[s];
                    if (sw <= 0f) continue;
                    Loop idle = loops[stanceLoops[s, 0]], walk = loops[stanceLoops[s, 1]], run = loops[stanceLoops[s, 2]], sprint = loops[stanceLoops[s, 3]];
                    float pw = PaceOf(walk) * scale, pr = PaceOf(run) * scale, ps = PaceOf(sprint) * scale, rTop = pr, pwRun = pw;
                    if (LeaderPaces.On && legsFollow && !GuardWanted) { PacesBlend(pw, ref pr, ref rTop, ref ps); if ((s == 0 || MocapSet.Active && s < 3) && jgFast >= 0) pwRun = Mathf.Max(pw, Mathf.Min(PaceWalkOut, pr - 0.3f)); }          // (the leader's jog is the run loop in full from 3 m/s: HumanoidBody.PacesGait; not behind his guard, whose walk stays as it was: the blade rocked 12.3 degrees against 8.6 with the run loop in it from 3 m/s)
                    if (!legsFollow && run.name == MocapSet.Jog) rTop = Mathf.Max(rTop, pr * MocapSet.JogStretch);          // (a crowd's run on the capture's jog: it is played faster before the sprint comes in)
                    if (v <= StandSpeed) { idle.weight += sw; continue; }
                    if (moveShare < 1f) { idle.weight += sw * (1f - moveShare); sw *= moveShare; }          // (a start or a stop: that share of the stance, the rest the stride)
                    if (v < pw * WalkFrom) { float t = Mathf.InverseLerp(StandSpeed, pw * WalkFrom, v); idle.weight += sw * (1f - t); walk.weight += sw * t; }
                    else if (v < pwRun) walk.weight += sw;
                    else if (v < pr) { float t = Mathf.InverseLerp(pwRun, pr, v); walk.weight += sw * (1f - t); run.weight += sw * t; }
                    else if ((s == 0 || MocapSet.Active && s < 3) && PacesFastBlend(run, v, pr, ps, sw, sprint)) { }          // (the civil stance's jog and run key: HumanoidBody.PacesGait; with the MoCap set every stance of the leader, the sword's and the bow's too: the run key is one run)
                    else if (v < rTop) run.weight += sw;
                    else if (v < ps && sprint.moving) { float t = Mathf.InverseLerp(rTop, ps, v); run.weight += sw * (1f - t); sprint.weight += sw * t; }
                    else (sprint.moving ? sprint : run).weight += sw;
                }

            // The step: the blended stride (metres a cycle) of the loops that are walking, and the cadence the real speed needs for it.
            float strideSum = 0f, freqSum = 0f, movingWeight = 0f;
            foreach (var l in loops)
            {
                if (!l.moving || l.weight <= 0f) continue;
                strideSum += l.weight * PaceOf(l) * scale * l.length;
                freqSum += l.weight / l.length;
                movingWeight += l.weight;
            }
            if (movingWeight <= 0.001f && stepK != 1f) stepK = Mathf.MoveTowards(stepK, 1f, 3f * dt);          // (standing: the stride is the clip's again)
            if (movingWeight > 0.001f)
            {
                float stride = strideSum / movingWeight, natural = freqSum / movingWeight;
                stride = StepsStride(stride, cadenceSpeed, dt);          // (a slope or a stair makes it shorter: HumanoidBody.FootSteps; nothing with the switch off)
                float freq = Mathf.Clamp(cadenceSpeed / Mathf.Max(0.05f, stride), natural * (stepOn ? TroopStepRules.CadenceFloor : 0.45f), natural * FootSteps.CadenceMax(stepK));
                if (!stepOn) freq = L2Pace(freq, dt);               // (his own pace for the first seconds after a start: HumanoidBody.Loco2; not for a trooper's shuffle: his feet keep to his speed)
                if (cadenceSpeed < StandSpeed) freq = 0f;           // stopped: the legs stay where they are while the blend takes them to rest
                stepSlide = freq > 0f ? TroopStepRules.Slide(cadenceSpeed, freq, stride) : 0f;          // (for the tests: HumanoidBody.TroopSteps)
                slideWhy = freq <= 0f ? 0 : freq <= natural * (stepOn ? TroopStepRules.CadenceFloor : 0.45f) + 1e-4f ? 1 : freq >= natural * FootSteps.CadenceMax(stepK) - 1e-4f ? 2 : 0;
                float stepBefore = phase;
                if (stepClock >= 0f && !backward && freq > 0f) freq += TroopStepRules.Pull(stepClock, stepOffset, phase);          // (a squad marching in step: HumanoidBody.TroopSteps)
                phase = Mathf.Repeat(phase + (backward ? -freq : freq) * dt, 1f);
                if (!backward && !mounted && freq > 0f) OnFootHost.FootPlanted?.Invoke(this, stepBefore, phase, cadenceSpeed);          // (a heel came down: its sound, if the pack is on and it is near the middle of the picture)
            }

            for (int i = 0; i < loops.Length; i++)
            {
                var l = loops[i];
                loco.SetInputWeight(i, l.weight);
                if (l.moving)
                {
                    if (l.weight > 0f) l.p.SetTime(Mathf.Repeat(phase + l.down, 1f) * l.length);
                }
                else
                {
                    double t = l.p.GetTime();
                    if (t >= l.length) l.p.SetTime(t % l.length);    // the idles loop on their own
                }
            }
            if (cWant != null || cBuilt != null) CombatLocoTick(scale, dt);          // a weapon's own loops (the combat packs): HumanoidBody.CombatLoco
            StepSlideTally(dt);                                                    // (what the feet skated this frame, for the tests: HumanoidBody.TroopSteps)
            if (packBuilt || (PackLocoOn && packWanted)) PackTick(metersPerSecond, scale, dt);          // the leader's directional run (ANCIENT_PACK_LOCO): HumanoidBody.PackLoco
        }
    }
}
