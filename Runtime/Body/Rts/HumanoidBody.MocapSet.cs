using System.Collections.Generic;
using Ancient.Core;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // Real motion capture in the everyday slots (job rn1; the owner, 2026-11-20: "replace with mocap ... first replace everything with the sample pack"; the run was 'really bad and very arcadey', the head went
    // from side to side). The MoCap Online free samples (Assets/ThirdParty/MocapOnline, imported Humanoid by Editor/MocapOnlineImport.cs; trial findings docs/plans/mco-trial-findings.md) take the slots they cover,
    // for every body (the women keep their own LocoF set):
    //   civil idle, walk and jog   MOB1_Stand_Relaxed_Idle, Walk_F_Loop, Jog_F_Loop (Mobility Pro, bought 2026-11-20; the jog's 3.23 m/s: the leader's 3.6 jog at scale 1.08 plays it at 1.03 of its pace, not stretched)
    //   sword drawn                KBS_Ready_Idle, KBS_Walk_F_IP, KBS_Run_F_IP (soldiers too)
    //   by name (Clip)             the crouch walk and idle, the townsfolk's talk (Conv_v1-4), and with ANCIENT_MOCAP_ROLL the dodge roll
    //   eight-way rings            walks and jogs F FL FR L R B BL BR (RingSet): the troops' shuffles and giving ground, the leader's strafes in Alert (BodyVisuals.CombatClips)
    //   townsfolk                  Idle and Idle_v2 as the men's base idles, Fgt_v1-4 as their fidgets, Conv_v1-4 for the talkers (IdleRoles), Death_F/B/L/R for an unarmed death
    // The leader's Shift run has the pack's own run: the loop beside the jog (whole from 5.2 m/s) is `RunClip` (MOB1_Run_F_Loop at its own pace, 6.0 m/s at the leader's scale; ANCIENT_MOCAP_RUN=<clip>[@pace] to compare). No 7 m/s burst and the key builds up to the run (Combat/CommanderController.LeaderFeel3), the head is held through a
    // run (ApplyRunMocapHead), and the old run treatments (RunFix, the arms' damp) are eased where the capture's own trunk and arms are kept. ANCIENT_MOCAP_SET=0: the loops of 0.30.1.
    // Cosmetic and local. Cost: one dictionary lookup a Clip() call, a dozen vector sums a frame for the leader's head, nothing for anyone else.
    public static class MocapSet
    {
        public static bool On = Switches.Bool("ANCIENT_MOCAP_SET", true, false);
        public static bool Active => On;
        public static bool Relaxed => On;          // (the owner-accepted limits of 2026-11-21 hold with the set on, the IK layer on or off; the IK is checked to be no worse than off in the section mocapik)
        public static bool Women = Switches.Bool("ANCIENT_MOCAP_WOMEN", false, false);          // (the women on the men's loops too: what it was before job wm1, for the pictures)
        public static bool Roll = Switches.Bool("ANCIENT_MOCAP_ROLL", false, false);          // (the dodge roll: off until the pictures say it reads better)

        // Mobility Pro (the owner bought it on the Unity Asset Store, 2026-11-20): the in-place (_IPC) versions of the clips that are wired. The sword stance's three are from the free TC Sword pack, the roll from the free demo pack.
        const string P = "MOB1_";
        public const string Idle = P + "Stand_Relaxed_Idle_IPC", Idle2 = P + "Stand_Relaxed_Idle_v2_IPC", Walk = P + "Walk_F_Loop_IPC", Jog = P + "Jog_F_Loop_IPC", Run = P + "Run_F_Loop_IPC";
        public const string Crouch = P + "CrouchWalk_F_Loop_IPC", CrouchIdle = P + "Crouch_Idle_IPC";
        public const string SwordIdle = "KBS_Ready_Idle_001", SwordWalk = "KBS_Walk_F_001_IP", SwordRun = "KBS_Run_F_001_IP";
        public const string RollClip = "Ninja1_Combat_Forward_Roll_v1";
        public static readonly string[] Fidgets = { P + "Stand_Relaxed_Fgt_v1_IPC", P + "Stand_Relaxed_Fgt_v2_IPC", P + "Stand_Relaxed_Fgt_v3_IPC", P + "Stand_Relaxed_Fgt_v4_IPC" };
        public static readonly string[] Talks = { P + "Stand_Relaxed_Conv_v1_IPC", P + "Stand_Relaxed_Conv_v2_IPC", P + "Stand_Relaxed_Conv_v3_IPC", P + "Stand_Relaxed_Conv_v4_IPC" };
        public static readonly string[] Deaths = { P + "Stand_Relaxed_Death_F_IPC", P + "Stand_Relaxed_Death_B_IPC", P + "Stand_Relaxed_Death_L_IPC", P + "Stand_Relaxed_Death_R_IPC" };
        public static string RunClip = Switches.Get("ANCIENT_MOCAP_RUN", Run);          // the Shift run's loop: `clip` or `clip@pace` (m/s at scale 1)

        // Pace (m/s at body scale 1: the planted feet's travel) and where the left heel comes down (0..1) of the stance slots' loops: measured on the game's figure, 2026-11-21 (smoke section mocapmeasure).  The walk is 1.27, not the measured 1.20: the slide section swept 1.10 to 1.30 (0.268, 0.163, 0.192 at 1.23, 0.149 at 1.27, 0.195) and 1.27 is the one under the 0.15 limit.
        public static readonly Dictionary<string, Vector2> Loops = new Dictionary<string, Vector2>
        {
            [Walk] = new Vector2(LocoContract.Pace(Walk), 0.69f), [Jog] = new Vector2(LocoContract.Pace(Jog), 0.69f), [Run] = new Vector2(LocoContract.Pace(Run), 0.76f), [SwordWalk] = new Vector2(LocoContract.Pace(SwordWalk), 0.67f), [SwordRun] = new Vector2(LocoContract.Pace(SwordRun), 0.74f),          // (the paces are the contract table's: Rts/LocoContract.cs)
        };
        static readonly HashSet<string> Files = new HashSet<string>();
        static readonly HashSet<string> Whole = new HashSet<string>();
        // Is this one of the MoCap set's files (the clip lists of Saecula Core 0.19.0 ask which shipped clips anything can play: Documentation~/CLIPS.md).
        internal static bool Claims(string name) { Fill(); return name != null && Files.Contains(name); }
        public static bool IsLoop(string clip)
        {
            if (clip == RollClip || System.Array.IndexOf(Deaths, clip) >= 0 || AnimSwaps.IsTransition(clip)) return false;
            if (clip.Contains("_To_")) return false;          // (a start or a stop: played once, MocapStarts)
            return !clip.Contains("_Jump_") || clip.EndsWith("_Air_IPC");          // (a jump's takeoff and landing are played once, its air loop goes round)
        }
        public static bool WholeBody(string clip) => Whole.Contains(clip);
        public static float JogStretch = 1.45f;          // a crowd's run on the jog loop: played up to this many times its pace before the sprint comes in (a soldier's run is faster than the jog)
        public static float BuildUp = 2.0f;              // m/s a second the Shift pace builds up at from the jog to the run
        public static float RunSpeed = Switches.Float("ANCIENT_MOCAP_RUNSPEED", Ancient.Combat.SprintEase.On ? Ancient.Combat.SprintEase.Run : Ancient.Combat.SprintEase.OldRun);          // the Shift run's pace: the clip's own at the leader's scale (its pace 5.6 x 1.08; set from the measure tonight)
        public static float JogTop = 4.0f, FastFull = 5.2f, RunTop = 7.2f;          // the jog is whole to JogTop, the run's loop from FastFull, held to RunTop (the sprint comes in over it)
        public static float JogTrunk = 0.4f, RunTrunk = 1.0f;          // the share of the run fix (HumanoidBody.RunFix) kept over the capture's jog and its run
        public static float SteadyTau = Switches.Float("ANCIENT_MOCAP_STEADYTAU", 0.35f);          // the seconds the weapon arm's mean is taken over in the sword run
        public static float SteadyShare = 1.0f;          // the share of the weapon arm's swing taken out in the sword run (the capture's KBS run swung the blade 32 degrees in pitch against the limit of 14); the old jog's was 0.4
        public static float ArmCalm = 0.1f, RollDamp = 0.5f;          // the jog's free arm toward its own mean, and the shoulders' roll damp (the old jog's 0.85 and 1.3)
        public static float HeadYaw = 0.9f, HeadRoll = 0.9f, HeadTau = 1.0f;          // the share of the head's swing about its mean taken out, and the seconds the mean is taken over

        // The eight-way rings (Rts/HumanoidBody.CombatLoco: a set of loops picked by the way the body goes against the way it faces): the walks and the jogs, forward, the two forward diagonals, the sides, the
        // two back-pedals and back. Every heading, pace and left heel is measured on the game's figure (mocapmeasure, 2026-11-21): the pack's "strafes" travel 50 degrees off forward, not 90, its diagonals 25 to 29,
        // and its back loops come down on the other foot (heel 0.23 to 0.28).
        static CombatClips.Dir[] Ring(string gait, float[] heading, float[] pace, float[] heel)
        {
            string[] dirs = { "F", "FR", "R", "BR", "B", "BL", "L", "FL" };
            var r = new CombatClips.Dir[8];
            for (int i = 0; i < 8; i++) r[i] = new CombatClips.Dir(P + gait + "_" + dirs[i] + (dirs[i] == "BR" || dirs[i] == "BL" ? "_BkPd" : "") + "_Loop_IPC", heading[i], pace[i], heel[i]);
            return r;
        }
        // The jumps (Combat/CommanderController.MocapJump.cs): the jogging jump in three parts (takeoff, air loop, landing) for the foot he leaves on, forward and to each side, and the standing hop with its four directions.
        public static string JumpClip(string gait, string foot, string part) => P + "Jog_" + gait + "_Jump_" + foot + "_" + part + "_IPC";          // gait F, L or R; foot LU or RU; part Start, Air or Land
        public static string StandJump(string part) => P + "Stand_Relaxed_Jump_" + part + "_IPC";          // the standing jump in three parts (measured: the hop clips run 2 to 2.8 s with a 0.1 to 0.3 s flight, so they cannot be held to a jump of any height)
        public static float LandLead = 0.29f;          // the landing clips start in the air: both feet leave the floor for the first 0.61 of 0.47 s; the landing is played this many seconds before touchdown (predicted)
        public static bool LuWhenLeftPlanted = false;          // measured: a LU clip starts with the RIGHT foot planted and the left swinging, and leaves from the left (the foot about to land): so LU when the right foot is planted
        static IEnumerable<string> JumpNames()
        {
            foreach (var g in new[] { "F", "L", "R" }) foreach (var f in new[] { "LU", "RU" }) foreach (var ph in new[] { "Start", "Air", "Land" }) yield return JumpClip(g, f, ph);
            foreach (var ph in new[] { "Start", "Air", "Land" }) yield return StandJump(ph);
        }
        static CombatClips.LocoSet ring;
        public static CombatClips.LocoSet RingSet => ring ?? (ring = new CombatClips.LocoSet
        {
            family = CombatFamily.Shield, directional = true, walkPace = 1.9f, runPace = 2.7f, maxSpeed = 4.2f,
            walk = Ring("Walk", new[] { -1f, 27f, 51f, 156f, 180f, -155f, -49f, -25f }, LocoContract.RingWalkPace, new[] { 0.69f, 0.71f, 0.71f, 0.26f, 0.28f, 0.26f, 0.69f, 0.71f }),
            run = Ring("Jog", new[] { 3f, 29f, 55f, 158f, 185f, -150f, -49f, -24f }, LocoContract.RingJogPace, new[] { 0.69f, 0.73f, 0.73f, 0.23f, 0.25f, 0.25f, 0.77f, 0.75f }),
        });

        static bool loaded;
        // The file name a clip name stands for, or the name: the slots the set covers by name.
        public static string Alias(string name)
        {
            switch (name)
            {
                case "Crouch_Fwd_Loop": return Crouch;
                case "Crouch_Idle_Loop": return CrouchIdle;
                case "Idle_Talking_Loop": return Talks[0];
                case "Roll": return Roll ? RollClip : name;
            }
            return name;
        }
        static void Fill()
        {
            if (Files.Count > 0) return;
            foreach (var n in new[] { Idle, Idle2, Walk, Jog, Run, Crouch, CrouchIdle, SwordIdle, SwordWalk, SwordRun, RollClip }) Files.Add(n);
            foreach (var n in Fidgets) { Files.Add(n); Whole.Add(n); }
            foreach (var n in Talks) { Files.Add(n); Whole.Add(n); }
            foreach (var n in Deaths) { Files.Add(n); Whole.Add(n); }
            foreach (var r in new[] { RingSet.walk, RingSet.run }) foreach (var d in r) Files.Add(d.name);
            Whole.Add(CrouchIdle); Whole.Add(Crouch); Whole.Add(RollClip);
            foreach (var n in JumpNames()) { Files.Add(n); Whole.Add(n); }
            foreach (var n in MocapStarts.Names()) { Files.Add(n); Whole.Add(n); }
            AnimSwaps.AddMocapFiles(Files, Whole);          // (the eight-way sneak and the crouch's ends: Rts/AnimSwaps.cs)
        }
        // The names the action layers list (without loading the folder).
        public static void AddActions(List<string> all) { if (!Active) return; Fill(); foreach (var n in Fidgets) all.Add(n); foreach (var n in Talks) all.Add(n); foreach (var n in Deaths) all.Add(n); foreach (var n in JumpNames()) all.Add(n); foreach (var n in MocapStarts.Names()) all.Add(n); }
        // From HumanoidBody.Clip: the name to look up, with the folder read the first time one of its clips is asked for.
        public static string Resolve(string name)
        {
            if (!On) return name;
            name = Alias(name);
            if (!loaded) { Fill(); if (Files.Contains(name)) { loaded = true; HumanoidBody.AddClips("MocapOnline"); } }
            return name;
        }
        public static bool Ready()
        {
            if (!On) return false;
            foreach (var n in new[] { Idle, Walk, Jog, SwordIdle, SwordWalk, SwordRun }) if (HumanoidBody.Clip(n) == null) return false;
            return true;
        }
    }

    public partial class HumanoidBody
    {
        // The leader's body with the set on: the jog and the run's own trunk and arms are mostly kept.
        bool JogOnMocap => MocapSet.Active && legsFollow && loops != null && stanceLoops != null;

        // The run fix's share over the loops that are playing: the capture's jog keeps most of its own trunk, the run a little less.
        float MocapTrunkMult()
        {
            float jog = loops[stanceLoops[0, 2]].weight, fast = jgFast >= 0 ? loops[jgFast].weight : 0f, sum = jog + fast;
            if (sum < 0.001f) return 1f;
            return Mathf.Lerp(MocapSet.RunTrunk, MocapSet.JogTrunk, jog / sum);
        }

        // The jump's three parts on the whole-body layer (the controller carries the body up and down; the hips are kept from rising, as for the old jump). The takeoff holds its last frame, so that the
        // running legs underneath never show before the air loop takes over (the first version ended the takeoff and eased the air loop in as an idle variant, over 0.45 s: the run was seen in the air).
        public bool PlayJumpStart(string clipName, float seconds)
        {
            if (!Play(clipName, seconds, true, 0f, 1f)) return false;
            fullCh.inPlace = true;
            return true;
        }
        // The air loop: goes round until the next action or JumpRelease, comes in at the quick rate of an action (not an idle's).
        public bool PlayAirLoop(string clipName)
        {
            if (!Play(clipName, 0f, false, 0f, 1f)) return false;
            fullCh.loop = true; fullCh.inPlace = true;
            return true;
        }
        // A jump cut short (a climb, a swim, a death): the held takeoff or the air loop lets go.
        public void JumpRelease(float seconds)
        {
            if (fullCh == null || !fullCh.Active) return;
            fullCh.hold = false; fullCh.loop = false; fullCh.left = Mathf.Min(fullCh.left, seconds);
        }

        // The clips the leader's slots are for the stance he is in now (one line for Player.log: LOCOSET).
        public string LocoSetLine(string mode)
        {
            if (loops == null || stanceLoops == null) return null;
            int st = (int)stance; if (st >= 3) st = 0;
            string run = jgFast >= 0 ? loops[jgFast].name : loops[stanceLoops[st, 2]].name;
            string jump = MocapSet.Active ? MocapSet.JumpClip("F", "LU", "Start").Replace("_LU_Start", "_*_*") : "Loco_Jump";
            return $"LOCOSET: {mode} {stance} idle {loops[stanceLoops[st, 0]].name} walk {loops[stanceLoops[st, 1]].name} jog {loops[stanceLoops[st, 2]].name} run {run} sprint {loops[stanceLoops[st, 3]].name} strafe {(MocapSet.Active ? "mocap ring" : "legs turned / pack")} jump {jump}";
        }

        // From Loco (the leader's body): the loop beside the jog for the Shift run, made once (a loop of the set's own, or a same-clip loop at another pace).
        void MocapFastTick()
        {
            if (jgFast >= 0 || jgFastAsked || !legsFollow || loops == null || !graph.IsValid()) return;
            string name = JogClipOf(MocapSet.RunClip, out float pace);
            if (string.IsNullOrEmpty(name) || Clip(name) == null) { if (++jgFastTries >= 120) jgFastAsked = true; return; }          // (asked again for two seconds: a clip folder that was not read yet on the frame he first had legs left him without the run for good, a different run in a mode that loaded it earlier)
            jgFastAsked = true;
            if (!Loops.ContainsKey(name)) Loops[name] = new Vector2(pace > 0f ? pace : 4.5f, 0.7f);
            jgFast = pace > 0f ? AddOwnLoop(name, pace, ref jgFastOwn, ref jgFastOwnSpec) : AddLoop(name);
        }
        int jgFastTries; int jgFastOwn = -1; string jgFastOwnSpec;

        // The head through a run (the owner, 2026-11-20: "the head goes from side to side"). Candidate causes, measured tonight: the weight shift's trunk roll with the steps (HumanoidBody.Weight: the head is only
        // levelled against the lean), the run fix's spine twist (the leader's head is not counter-turned there), the clip's own, and the run feel's old head yaw (0.3 of the swing against a mean taken over 0.3 s, a
        // stride is 0.6). After all of those: the way the head looks (yaw) and its tilt (roll) are held about their own mean over a second (a real turn passes through it), and the swing is taken out of the neck and head.
        float rmYaw, rmRoll, rmAge; bool rmInit; Vector3 rmUpLocal; bool rmUpKnown;
        void ApplyRunMocapHead()
        {
            if (!MocapSet.Active || !legsFollow || rfHead == null || !rfLookKnown || runFeelW <= 0.01f) { rmInit = false; return; }
            Vector3 up = transform.up, fwd = transform.forward, right = transform.right;
            if (!rmUpKnown) { rmUpKnown = true; rmUpLocal = Quaternion.Inverse(rfHead.rotation) * up; }
            Vector3 look = rfHead.rotation * rfLookLocal, hup = rfHead.rotation * rmUpLocal;
            float yaw = Mathf.Atan2(Vector3.Dot(look, right), Vector3.Dot(look, fwd)) * Mathf.Rad2Deg;
            float roll = Mathf.Atan2(Vector3.Dot(hup, right), Vector3.Dot(hup, up)) * Mathf.Rad2Deg;
            float dt = Time.deltaTime;
            if (!rmInit) { rmInit = true; rmYaw = yaw; rmRoll = roll; rmAge = 0f; return; }
            rmAge += dt;
            float k = 1f - Mathf.Exp(-dt / Mathf.Lerp(0.25f, MocapSet.HeadTau, Mathf.Clamp01(rmAge)));          // (the mean is quick to find the first moments of a run, slow after)
            float dy = Mathf.DeltaAngle(rmYaw, yaw), dr = Mathf.DeltaAngle(rmRoll, roll);
            rmYaw += dy * k; rmRoll += dr * k;
            float w = Mathf.Clamp01(runFeelW);
            float ty = -dy * MocapSet.HeadYaw * w, tr = dr * MocapSet.HeadRoll * w;          // (a turn about the forward axis by plus the angle takes the head's top to the left)
            if (rfNeck != rfHead) { Turn(rfNeck, up, ty * 0.4f); Turn(rfNeck, fwd, tr * 0.4f); Turn(rfHead, up, ty * 0.6f); Turn(rfHead, fwd, tr * 0.6f); }
            else { Turn(rfHead, up, ty); Turn(rfHead, fwd, tr); }
        }

#if UNITY_EDITOR
        // The inventory of the set on the game's own figure (ANCIENT_MOCAP_MEASURE=1 from a picture or smoke run logs it; the numbers for MocapSet.Loops and the rings): for each moving clip the pace (m/s at
        // scale 1, the planted feet's travel), the heading it travels (degrees, positive to the right), where the left heel comes down, the pelvis bounce (cm), the hands' sideways swing (cm), and the head's
        // yaw and roll swing in a cycle (degrees peak to peak). The Mixamo and Quaternius loops it replaces are measured the same way, for the table.
        public static string MocapMeasure()
        {
            var sb = new System.Text.StringBuilder();
            var prefab = Resources.Load<GameObject>("Quaternius/Characters/Superhero_Male_FullBody");
            if (prefab == null) return "MOCAP measure: no figure";
            var go = Object.Instantiate(prefab, new Vector3(0f, 900f, 0f), Quaternion.identity);
            var names = new List<string> { MocapSet.Walk, MocapSet.Jog, MocapSet.Run, MocapSet.SwordWalk, MocapSet.SwordRun, MocapSet.Crouch, "Loco_Walk", "Loco_Run", "Sword_Run", "LocoF_Run", "Jog_Fwd_Loop" };
            foreach (var d in MocapSet.RingSet.walk) names.Add(d.name);
            foreach (var d in MocapSet.RingSet.run) names.Add(d.name);
            foreach (var n in names)
            {
                var clip = Clip(n);
                if (clip == null) { sb.AppendLine("MOCAP " + n + ": missing"); continue; }
                MocapMeasureClip(clip, go.GetComponent<Animator>(), out float pace, out float heading, out float heel, out float bounce, out float hands, out float hyaw, out float hroll);
                sb.AppendLine($"MOCAP {n}: {clip.length:0.00} s, pace {pace:0.00} m/s, heading {heading:0}, left heel {heel:0.00}, bounce {bounce:0.0} cm, hand sideways {hands:0.0} cm, head yaw {hyaw:0.0} roll {hroll:0.0} deg, trunk {HumanoidBody.MeasureTilt(go.GetComponent<Animator>(), clip)}, {(clip.isHumanMotion ? "humanoid" : "NOT humanoid")}");
            }
            foreach (var n in new[] { MocapSet.StandJump("Start"), MocapSet.StandJump("Air"), MocapSet.StandJump("Land"), MocapSet.JumpClip("F", "LU", "Start"), MocapSet.JumpClip("F", "RU", "Start"), MocapSet.JumpClip("F", "LU", "Land"), MocapSet.JumpClip("F", "RU", "Land"), MocapSet.JumpClip("F", "LU", "Air"), MocapSet.JumpClip("L", "LU", "Start"), MocapSet.JumpClip("R", "RU", "Start") })
            {
                var clip = Clip(n);
                if (clip == null) { sb.AppendLine("MOCAP " + n + ": missing"); continue; }
                sb.AppendLine(MocapJumpClipLine(clip, go.GetComponent<Animator>()));
            }
            Object.DestroyImmediate(go);
            return sb.ToString();
        }

        // A jump clip: when both feet are off the ground (the takeoff and the landing as fractions of the clip), and which foot is last down at the first frame / first down at the end (LU or RU meaning).
        static string MocapJumpClipLine(AnimationClip clip, Animator anim)
        {
            var root = anim.transform;
            anim.applyRootMotion = false; anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            Transform lt = anim.GetBoneTransform(HumanBodyBones.LeftToes), rt = anim.GetBoneTransform(HumanBodyBones.RightToes), hips = anim.GetBoneTransform(HumanBodyBones.Hips);
            int n = Mathf.Clamp(Mathf.RoundToInt(clip.length * 60f), 12, 600);
            var ly = new float[n + 1]; var ry = new float[n + 1]; var hy = new float[n + 1];
            var graph = PlayableGraph.Create("mocap jump measure");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var play = AnimationClipPlayable.Create(graph, clip);
            AnimationPlayableOutput.Create(graph, "out", anim).SetSourcePlayable(play);
            graph.Play();
            for (int i = 0; i <= n; i++) { play.SetTime(clip.length * i / n); graph.Evaluate(0f); ly[i] = root.InverseTransformPoint(lt.position).y; ry[i] = root.InverseTransformPoint(rt.position).y; hy[i] = root.InverseTransformPoint(hips.position).y; }
            graph.Destroy();
            float min = 9f, hMax = -9f; for (int i = 0; i <= n; i++) { min = Mathf.Min(min, ly[i], ry[i]); hMax = Mathf.Max(hMax, hy[i]); }
            int off0 = -1, off1 = -1;
            for (int i = 0; i <= n; i++) if (ly[i] > min + 0.04f && ry[i] > min + 0.04f) { if (off0 < 0) off0 = i; off1 = i; }
            int lastLeftUp = 0, lastRightUp = 0; for (int i = 0; i <= n; i++) { if (ly[i] > min + 0.04f) lastLeftUp = i; if (ry[i] > min + 0.04f) lastRightUp = i; }
            return $"MOCAPJUMPCLIP {clip.name}: {clip.length:0.00} s, feet both off from {(off0 < 0 ? -1f : (float)off0 / n):0.00} to {(off1 < 0 ? -1f : (float)off1 / n):0.00}, start toes L {ly[0] - min:0.00} R {ry[0] - min:0.00} m, end toes L {ly[n] - min:0.00} R {ry[n] - min:0.00} m, hips rise {(hMax - Mathf.Min(hy[0], hy[n])) * 100f:0} cm";
        }

        static void MocapMeasureClip(AnimationClip clip, Animator anim, out float pace, out float heading, out float heel, out float bounce, out float hands, out float hyaw, out float hroll)
        {
            var root = anim.transform;
            anim.applyRootMotion = false; anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            Transform lt = anim.GetBoneTransform(HumanBodyBones.LeftToes), rt = anim.GetBoneTransform(HumanBodyBones.RightToes), hips = anim.GetBoneTransform(HumanBodyBones.Hips), head = anim.GetBoneTransform(HumanBodyBones.Head);
            Transform hl = anim.GetBoneTransform(HumanBodyBones.LeftHand), hr = anim.GetBoneTransform(HumanBodyBones.RightHand);
            int n = Mathf.Clamp(Mathf.RoundToInt(clip.length * 60f), 12, 600);
            var l = new Vector3[n + 1]; var r = new Vector3[n + 1];
            float hMin = 9f, hMax = -9f, hxMin = 9f, hxMax = -9f, yMin = 999f, yMax = -999f, rMin = 999f, rMax = -999f;
            var graph = PlayableGraph.Create("mocap measure");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var play = AnimationClipPlayable.Create(graph, clip);
            play.SetApplyFootIK(true);
            AnimationPlayableOutput.Create(graph, "out", anim).SetSourcePlayable(play);
            graph.Play();
            for (int i = 0; i <= n; i++)
            {
                play.SetTime(clip.length * i / n); graph.Evaluate(0f);
                l[i] = root.InverseTransformPoint(lt.position); r[i] = root.InverseTransformPoint(rt.position);
                float hy = root.InverseTransformPoint(hips.position).y; hMin = Mathf.Min(hMin, hy); hMax = Mathf.Max(hMax, hy);
                float hx = 0.5f * (root.InverseTransformPoint(hl.position).x + root.InverseTransformPoint(hr.position).x); hxMin = Mathf.Min(hxMin, hx); hxMax = Mathf.Max(hxMax, hx);
                Vector3 look = root.InverseTransformDirection(head.forward), hup = root.InverseTransformDirection(head.up);
                float yaw = Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg, roll = Mathf.Atan2(hup.x, hup.y) * Mathf.Rad2Deg;
                yMin = Mathf.Min(yMin, yaw); yMax = Mathf.Max(yMax, yaw); rMin = Mathf.Min(rMin, roll); rMax = Mathf.Max(rMax, roll);
            }
            graph.Destroy();
            float dt = clip.length / n;
            Vector2 Travel(Vector3[] toe)
            {
                float min = float.MaxValue;
                foreach (var p in toe) min = Mathf.Min(min, p.y);
                var vx = new List<float>(); var vz = new List<float>();
                for (int i = 0; i < n; i++) if (toe[i].y < min + 0.035f && toe[i + 1].y < min + 0.035f) { vx.Add(-(toe[i + 1].x - toe[i].x) / dt); vz.Add(-(toe[i + 1].z - toe[i].z) / dt); }
                if (vx.Count == 0) return Vector2.zero;
                vx.Sort(); vz.Sort(); return new Vector2(vx[vx.Count / 2], vz[vz.Count / 2]);
            }
            Vector2 v = 0.5f * (Travel(l) + Travel(r));          // (the body's velocity: the planted foot goes back as the body goes forward)
            pace = v.magnitude; heading = Mathf.Atan2(v.x, v.y) * Mathf.Rad2Deg;
            int best = 0; for (int i = 1; i < n; i++) if (l[i].z > l[best].z) best = i;
            heel = (float)best / n;
            bounce = (hMax - hMin) * 100f; hands = (hxMax - hxMin) * 100f; hyaw = yMax - yMin; hroll = rMax - rMin;
        }
#endif
    }
}
