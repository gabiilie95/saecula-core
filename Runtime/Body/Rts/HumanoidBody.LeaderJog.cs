using Ancient.Core;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // The leader's jog is 0.28.0's again (job ljg; the owner, 2026-11-15, playing 0.30.1-rc1: "regular jog (not sprint) looks like slowed down sprinting, before the overhaul it looked better").
    // Since 0.29.0 the leader's normal run was the grounded loop (HumanoidBody.RunFeel: `HumanM@Run01_Forward` at 4.2 m/s), a full run loop played slower, which reads as a sprint in slow motion. With
    // this on the leader's run slot is the civil and the sword run of 0.28.0 at 5 m/s again (CommanderController.Awake leaves walkSpeed alone), and the run feel's back and arm treatment keeps out of the
    // jog (it still acts on the sprint as before). The sword in the fist is as steady as 0.28.0's sword run holds it (the leaderrun section). Only the leader has a grounded run to give up: villagers and
    // soldiers never had it and keep their run as it is. ANCIENT_LEADER_JOG=0: the grounded run of 0.29.0 to 0.30.1.
    public partial class HumanoidBody
    {
        public static bool LeaderJogOn = Switches.Raw("ANCIENT_LEADER_JOG") != "0";
        // The unarmed jog (job jg1, the owner, 2026-11-15 night: "jogging with weapon is ok, without is goofy a bit still"): the civil stance's run slot of the leader (weapon sheathed or none) is `JogUnarmedClip`. The default is the
        // Quaternius jog `Jog_Fwd_Loop` (the owner's pick from the strips, 2026-11-15; played at its table pace 6.2 m/s, stride-matched: 0.8 of its own speed at 5 m/s, the foot that carries him slides 0.065 m a metre against 0.142 on `Loco_Run`, which is what 0.28.0 had; the candidates (docs/plans/jog-unarmed-findings.md) are set by name for measuring. ANCIENT_JOG_UNARMED=<clip>. The sword and the sprint keep their loops.
        public static string JogUnarmedClip = Switches.Get("ANCIENT_JOG_UNARMED", Ancient.Combat.LeaderPaces.On ? RunGroundedClip : "Jog_Fwd_Loop");          // (with the paces on, the jog at 3.6 m/s is the grounded run loop at 0.9 of its pace: slide 0.04, short flight; the owner's pick from the strips, 2026-11-19. Before that, job dr19, a jog at 3.6 m/s, job dr19: pictures and the pacefeet section; Loco_Run at 0.8 of its pace slid 0.216 m a metre against 0.142 (and no pace made it better, 0.21 at the least: the clip's own stance), this loop at 0.58 of its table pace slides 0.078, and it is the owner's pick of 2026-11-15)
        // A spec is `clip` or `clip@pace`: with a pace (m/s at body scale 1) the civil stance gets a loop of its own on that clip, so that the same clip in the sword stance keeps the pace the sword run is tuned for.
        // The run key's loop of the civil stance (job jg2, the owner, 2026-11-19): with the paces on the jog is Run01 at its own pace (whole from 3 to 4.1 m/s) and from 4.1 to 4.7 m/s it gives way to this loop, which suits 5.2 to 5.6 m/s
        // with little slide (the grounded run's feet at 1.4 times its pace slid 0.21). ANCIENT_JOG_FAST=<clip> sets it by name, "" none.
        public static string JogFastClip = Switches.Get("ANCIENT_JOG_FAST", "Jog_Fwd_Loop");
        int jgFast = -1; bool jgFastAsked;
        bool jgSwapped, jgAsked; int jgWas = -1, jgOwn = -1; string jgNow, jgOwnSpec;
        // The share of the civil run slot that is the grounded jog loop (the arms' treatment: HumanoidBody.RunFeel) and the run key's loop, when there is one.
        bool JogOnGrounded => jgSwapped && jgNow != null && JogClipName(jgNow) == RunGroundedClip;
        public string CivilRunClip => loops != null && stanceLoops != null ? loops[stanceLoops[0, 2]].name : null;          // (the loop the civil stance runs on: the unarmed jog)
        public float CivilRunPace => loops != null && stanceLoops != null ? loops[stanceLoops[0, 2]].pace : 0f;

        public static string JogClipName(string spec) => JogClipOf(spec, out _);
        static string JogClipOf(string spec, out float pace)
        {
            pace = 0f; int at = spec.IndexOf('@', 1);          // (the grounded pack's clips have an @ in the name: HumanM@Run01_Forward; a pace comes after a second one)
            if (spec.StartsWith("HumanM@")) at = spec.IndexOf('@', 7);
            if (at < 0) return spec;
            float.TryParse(spec.Substring(at + 1), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out pace);
            return spec.Substring(0, at);
        }

        // From Loco, before the weights: the civil run slot of the leader's body is the chosen clip (a comparison a frame; the loop is made the first time it is asked for).
        void JogUnarmedTick()
        {
            if (!legsFollow || loops == null || !graph.IsValid()) return;
            string want = LeaderJogOn && !McoTrialOn && !string.IsNullOrEmpty(JogUnarmedClip) && !rfSwapped ? JogUnarmedClip : null, have = jgSwapped ? jgNow : null;
            if (want != have)
            {
                if (jgSwapped) { stanceLoops[0, 2] = jgWas; jgSwapped = false; jgNow = null; jgFast = -1; }
                if (want == null) return;
                string name = JogClipOf(want, out float pace);
                if (pace <= 0f && loops[stanceLoops[0, 2]].name == name) return;
                if (Clip(name) == null && !jgAsked) { jgAsked = true; AddClips("KevinIglesias"); }
                if (Clip(name) == null) return;
                if (!Loops.ContainsKey(name)) Loops[name] = name == RunGroundedClip ? new Vector2(3.97f, 0f) : new Vector2(4.5f, 0f);          // (a loop measured by Editor/RunClipReport: the grounded loop's pace and heel)
                int at = pace > 0f ? AddOwnLoop(name, pace, ref jgOwn, ref jgOwnSpec) : AddLoop(name);
                jgWas = stanceLoops[0, 2]; stanceLoops[0, 2] = at; jgSwapped = true; jgNow = want;
                jgFast = Ancient.Combat.LeaderPaces.On && name == RunGroundedClip && !string.IsNullOrEmpty(JogFastClip) && Clip(JogFastClip) != null ? AddLoop(JogFastClip) : -1;          // (a loop is made once and shared)
            }
        }

        // A loop on a clip the stances already share, with a pace of its own (the same clip, the same symmetric copy and heel, a different stride).
        int AddOwnLoop(string name, float pace, ref int own, ref string ownSpec)
        {
            if (own >= 0 && ownSpec == name) { loops[own].pace = pace; return own; }
            var shared = loops[AddLoop(name)];
            var clip = Clip(name); float shift = 0f;
            if (RunSymOn && RunSymShift.TryGetValue(name, out shift)) { var sym = SymClip(name); if (sym != null) clip = sym; else shift = 0f; }
            int at = loops.Length;
            var l = new Loop { name = name, length = clip.length, moving = true, pace = pace, down = Mathf.Repeat(Loops[name].y + shift, 1f) };
            l.p = AnimationClipPlayable.Create(graph, clip);
            l.p.SetApplyFootIK(LoopIk);
            l.p.SetSpeed(0);
            if (loco.GetInputCount() < at + 1) loco.SetInputCount(at + 1);
            graph.Connect(l.p, 0, loco, at);
            loco.SetInputWeight(at, 0f);
            System.Array.Resize(ref loops, at + 1);
            loops[at] = l; own = at; ownSpec = name;
            return at;
        }

        public static float RunJogRollDamp = 1.3f, RunJogArmCalm = 0.85f, RunJogSteadyShare = 0.4f;          // on the jog: the share of the shoulders' roll taken out, of the free arm's swing, and of the weapon arm's (the sword run's own is a third of that of the loop)
    }
}
