using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Ancient.Rts
{
    // The walk of a man on duty (Rts/AnimSwaps.cs): a guard, an officer, a priest walks with the formal walk of the Quaternius library in place of the plain one. It is the walk loop's slot that changes (as an idle's does,
    // HumanoidBody.IdleRoles): the pace and the heel's phase are the clip's own (the `Loops` table), so the step phase, the cadence and the feet's grip on the ground work as for the plain walk.
    public partial class HumanoidBody
    {
        public uint SwapSeed => IdleSeed;          // (a number of the body's own for the swaps' picks: the same on a joiner)
        string plainWalk;
        bool dutyWalk, dutyWanted;
        public bool DutyWalk => dutyWanted;
        // The formal walk keeps its feet only near its own pace (measured: as the plain walk's up to 1.4 m/s, 0.49 against 0.13 at 1.8): above FormalUntil he walks the plain walk, back again below FormalBack.
        public const float FormalUntil = 1.6f, FormalBack = 1.4f;
        void DutyWalkTick(float mps)
        {
            if (!dutyWanted || loops == null) return;
            if (dutyWalk && mps > FormalUntil) SwapDuty(false);
            else if (!dutyWalk && mps < FormalBack) SwapDuty(true);
        }

        // Takes the formal walk (or the plain one back). False when the body cannot (the loops are not made, the clip is missing or has no pace).
        public bool SetDutyWalk(bool on)
        {
            if (loops == null || stanceLoops == null || !graph.IsValid()) return false;
            if (on == dutyWanted) return true;
            if (on && (Clip(AnimSwaps.FormalWalk) == null || PaceOf(AnimSwaps.FormalWalk) <= 0f)) return false;
            dutyWanted = on;
            SwapDuty(on);
            return true;
        }

        void SwapDuty(bool on)
        {
            int slot = stanceLoops[0, 1];
            if (on) { if (!dutyWalk) plainWalk = loops[slot].name; SwapWalkLoop(slot, AnimSwaps.FormalWalk); }
            else if (plainWalk != null) SwapWalkLoop(slot, plainWalk);
            dutyWalk = on;
        }

        void SwapWalkLoop(int slot, string clipName)
        {
            var l = loops[slot];
            if (l.name == clipName || !l.moving) return;
            var clip = Clip(clipName);
            if (clip == null || !Loops.TryGetValue(clipName, out var info)) return;
            graph.Disconnect(loco, slot);
            l.p.Destroy();
            l.p = AnimationClipPlayable.Create(graph, clip);
            l.p.SetApplyFootIK(LoopIk);
            l.p.SetSpeed(0);                                             // (placed by hand each frame: HumanoidBody.Loco)
            graph.Connect(l.p, 0, loco, slot);
            loco.SetInputWeight(slot, l.weight);
            l.name = clipName; l.length = clip.length;
            l.pace = LoopPaceTweak(clipName, info.x); l.down = Mathf.Repeat(info.y, 1f);
        }
    }
}
