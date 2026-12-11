using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // The Townsfolk strokes on the body (Rts/TownsfolkClips.cs): which clip a stroke plays, and the little that differs from the keyed strokes of HumanoidBody.Work (the strike is a measured seed per clip, not learnt,
    // the first stroke of a fresh start has the aim shift at once, a one-handed tool takes the clip's turn in the fist).
    public partial class HumanoidBody
    {
        bool workTown;                                          // the stroke now is one of the Townsfolk clips
        TownsfolkClips.Take townNow;
        float shiftEaseUntil;                                   // until then the aim shift follows at once (a fresh start: the stroke's own fade is the ease)
        public bool WorkIsTownsfolk => workTown && InWork;
        public string TownsfolkClipNow => workTown && InWork ? townNow.clip : null;
        public uint townsfolkWho;                               // the villager's number (set by BodyVisuals), which of a trade's clips he works with

        // Is this stroke one of the Townsfolk clips? (not the founder's quick blow or his rhythm; `trade` is Ancient.Combat.TownTrade)
        bool TownsfolkStroke(Work w, bool quick, float windup, int trade, out WorkInfo info, out TownsfolkClips.Take take)
        {
            info = default; take = null;
            if ((quick || windup >= 0f) && !LeaderRhythmClips) return false;
            take = TownsfolkClips.Pick(w, trade, townsfolkWho);
            if (take == null || Clip(take.clip) == null) { take = null; return false; }
            info = take.Info(Works[w]);
            if (quick || windup >= 0f) info.quick = take.blow * RaiseOfBlow;          // (the founder's rhythm and quick blows play the same clip: it starts from its raise, Stroke warps its time so the contact lands on the beat)
            return true;
        }

        public static bool LeaderRhythmClips = Switches.Raw("ANCIENT_LEADER_NPC_STROKES") != "0";          // the founder's rhythm and quick blows play the villagers' clips
        public const float RaiseOfBlow = 0.7f;          // where the top of a Townsfolk clip's wind-up is, as a share of the way to its contact (the keyed clips: 15/21, 13/24, 9/14)

        // The info of the clip the founder's rhythm raises his arm with (RaiseKeyed): the trade's Townsfolk clip when a villager of that trade would play it, else the keyed one.
        WorkInfo RhythmInfo(Work w)
        {
            if (TownsfolkClips.Pick(w, 0, townsfolkWho) is TownsfolkClips.Take t && Clip(t.clip) != null) { var i = t.Info(Works[w]); i.quick = t.blow * RaiseOfBlow; return i; }
            return Works[w];
        }

        static Ancient.Combat.WorkKind KindOf(Work w) => w == Work.Chop ? Ancient.Combat.WorkKind.Chop : w == Work.Mine ? Ancient.Combat.WorkKind.Mine : Ancient.Combat.WorkKind.Hammer;

        long LearntKeyNow => workTown ? (long)workNow * 4 + (long)build + 128 * townNow.variant : LearntKey(workNow, build, workFree);
        Vector3 SeedNow => workTown ? (build == BodyBuild.Female ? townNow.seedFemale : townNow.seed) : (workFree ? FreeLoops[workNow] : Works[workNow]).seed;
    }
}
