using System.Collections.Generic;
using Ancient.Combat;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // The leader's loops at his three paces (Combat/LeaderPaces.cs: jog 3.6, run 5.2, burst 7 m/s). The gait blends the walk into the run between their own paces and the run into the sprint between theirs, which for
    // a run loop of 4.5 m/s was a third walk at a jog and a bit of sprint at a run. At these paces the run slot is the jog, so it is the loop in full from `PaceJogFull` up (the loop played at 0.8 of its own
    // speed: the cadence follows the real speed, HumanoidBody.Gait), holds to `PaceRunTop` or a fifth over its own pace, then the sprint comes in to be the whole from `PaceBurstFull`. In real metres a second.
    // Only the leader's body (legsFollow) and only with the paces on: every other body, and the paces off, blend as they did.
    public partial class HumanoidBody
    {
        // ANCIENT_LOOPPACE=Sword_Run=4.2,Loco_Run=4.8: a loop's own pace (m/s at scale 1) set by hand, to measure which pace makes the carrying foot slide least (the pacefeet section). Nothing without it.
        static Dictionary<string, float> loopPaceSet;
        static float LoopPaceTweak(string clip, float pace)
        {
            if (loopPaceSet == null)
            {
                loopPaceSet = new Dictionary<string, float>();
                foreach (var kv in (Switches.Raw("ANCIENT_LOOPPACE") ?? "").Split(','))
                {
                    int eq = kv.LastIndexOf('=');
                    if (eq > 0 && float.TryParse(kv.Substring(eq + 1), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float v)) loopPaceSet[kv.Substring(0, eq)] = v;
                }
            }
            return loopPaceSet.TryGetValue(clip, out float set) ? set : pace;
        }

        // The pace of a loop for this body: the table's, except that the leader's sword jog (Sword_Run) is played against 4.2 m/s when the paces are on: at 3.6 m/s the table's 3.75 made the carrying foot slide 0.196 m a
        // metre, 4.2 slides 0.163 (3.3: 0.289, 4.7: 0.194, 5.3: 0.265; the pacefeet section, job dr19). Every other body and the paces off keep the table.
        public static float LeaderSwordRunPace = Switches.Float("ANCIENT_LEADER_SWORDRUN", 4.2f);          // (3.75 is the table: the before of the pictures)
        float PaceOf(Loop l) => l.pace > 0f && legsFollow && LeaderPaces.On && l.name == "Sword_Run" ? LeaderSwordRunPace : l.pace;

        public static float PaceJogFull = 3.0f, PaceRunTop = 5.6f, PaceBurstFull = 6.8f;
        public static float PaceWalkOut = Switches.Float("ANCIENT_PACE_WALKOUT", 2.1f);          // the walk loop is the whole of the stride to here, the jog comes in from here to PaceJogFull (the walk key's 1.6 m/s had 3 to 5 % of Run01 in it, which slid it)
        public static float PaceJogTop = 4.1f, PaceFastFull = 4.7f;          // the civil jog (Run01) is whole to the first, the run key's loop from the second (job jg2)

        // The civil stance's run slot with a run key loop beside it: the jog whole to PaceJogTop, across to the fast loop by PaceFastFull, which holds to PaceRunTop and gives way to the sprint by PaceBurstFull. False when the
        // body has no such loop (everything else: the usual blend). Weights are added to the loops.
        bool PacesFastBlend(Loop run, float v, float pr, float ps, float sw, Loop sprint)
        {
            if (jgFast < 0 || !(jgSwapped || MocapSet.Active) || !legsFollow || !LeaderPaces.On || GuardWanted) return false;
            Loop fast = loops[jgFast];
            if (v < pr) return false;
            bool mo = MocapSet.Active;          // (the MoCap set's run is the pack's own, at its own pace: the jog gives way to it later and it holds higher before the sprint)
            float jt = mo ? MocapSet.JogTop : PaceJogTop, ff = mo ? MocapSet.FastFull : PaceFastFull, rt = mo ? MocapSet.RunTop : PaceRunTop, ps2 = mo ? Mathf.Max(ps, rt + 1f) : ps;
            if (v < jt) run.weight += sw;
            else if (v < ff) { float t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(jt, ff, v)); run.weight += sw * (1f - t); fast.weight += sw * t; }
            else if (v < rt) fast.weight += sw;
            else if (v < ps2 && sprint.moving) { float t = Mathf.InverseLerp(rt, ps2, v); fast.weight += sw * (1f - t); sprint.weight += sw * t; }
            else (sprint.moving ? sprint : fast).weight += sw;
            return true;
        }
        float FastWeight => jgFast >= 0 ? loops[jgFast].weight : 0f;

        // pr: where the run is whole (in: the loop's pace; out: the pace the walk's share ends at), rTop: where the run's share starts to give way to the sprint's, ps: where the sprint is whole.
        static void PacesBlend(float pw, ref float pr, ref float rTop, ref float ps)
        {
            float own = pr;
            pr = Mathf.Max(pw + 0.3f, Mathf.Min(own, PaceJogFull));
            rTop = Mathf.Max(pr, Mathf.Min(own * 1.2f, PaceRunTop));
            ps = Mathf.Max(rTop + 0.3f, Mathf.Min(ps, PaceBurstFull));
        }
    }
}
