// What stands on one answer of a conversation (owner decided 2026-12-12: dialogue checks on New Vegas' mechanics, original words and look):
// hidden needs (a skill, an item, coins, a flag, a quest stage, standing with a faction: the answer is not offered unless all hold), a
// visible check ([Talk 6]: a fixed threshold, passes whenever the stat is at least the number, never otherwise; no dice), where a failed
// check goes, what passing or failing does (flags, items, coins, regard and fear, quest stages, training), whether the answer can be
// taken once only, and whether a failure locks it. The conversation itself (lines, speakers, links) is each game's own: a game puts one
// TalkGate on each answer that needs one. Engine-free; TalkRules reads it, TalkMemory remembers what was failed or taken.
using System.Collections.Generic;

namespace Saecula.Core.Dialogue
{
    // A hidden condition. Skill/Attribute/Items/Coins/QuestAtLeast/RegardAtLeast/FearAtLeast hold at Value or more; the *Below kinds
    // hold under Value; Flag/NoFlag ignore Value.
    public enum NeedKind { Skill, Attribute, Items, Coins, Flag, NoFlag, QuestAtLeast, QuestBelow, RegardAtLeast, RegardBelow, FearAtLeast, FearBelow }

    public sealed class TalkNeed
    {
        public readonly NeedKind Kind; public readonly string Key; public readonly int Value;
        public TalkNeed(NeedKind kind, string key, int value) { Kind = kind; Key = key; Value = value; }

        public static TalkNeed Skill(string key, int min) => new TalkNeed(NeedKind.Skill, key, min);
        public static TalkNeed Attribute(string key, int min) => new TalkNeed(NeedKind.Attribute, key, min);
        public static TalkNeed Item(string key, int count = 1) => new TalkNeed(NeedKind.Items, key, count);
        public static TalkNeed Coins(int min) => new TalkNeed(NeedKind.Coins, null, min);
        public static TalkNeed Flag(string key) => new TalkNeed(NeedKind.Flag, key, 0);
        public static TalkNeed NoFlag(string key) => new TalkNeed(NeedKind.NoFlag, key, 0);
        public static TalkNeed Quest(string key, int stage) => new TalkNeed(NeedKind.QuestAtLeast, key, stage);
        public static TalkNeed QuestBefore(string key, int stage) => new TalkNeed(NeedKind.QuestBelow, key, stage);
        public static TalkNeed Regard(string faction, int min) => new TalkNeed(NeedKind.RegardAtLeast, faction, min);
        public static TalkNeed RegardUnder(string faction, int below) => new TalkNeed(NeedKind.RegardBelow, faction, below);
        public static TalkNeed Fear(string faction, int min) => new TalkNeed(NeedKind.FearAtLeast, faction, min);
        public static TalkNeed FearUnder(string faction, int below) => new TalkNeed(NeedKind.FearBelow, faction, below);

        public override string ToString() => $"{Kind} {Key} {Value}";
    }

    // The stat a visible check reads. Subura's checks read skills; attributes are ready for a game that has them.
    public enum CheckStat { Skill, Attribute }

    // A visible check: shown before choosing as [Talk 6] (or [Talk 4/6] when short), and after as passed or [FAILED].
    public sealed class TalkCheck
    {
        public readonly CheckStat Stat; public readonly string Key; public readonly int Need;
        public TalkCheck(CheckStat stat, string key, int need) { Stat = stat; Key = key; Need = need; }
    }

    public enum EffectKind { SetFlag, ClearFlag, GiveItem, TakeItem, GiveCoins, TakeCoins, Regard, Fear, QuestStage, Train }

    // Something an answer does. Regard and Fear add Value (may be negative) to Key's standing; QuestStage sets quest Key to Value
    // (never lowers it: TalkRules.Apply asks the world); Train gives Value experience to skill Key.
    public sealed class TalkEffect
    {
        public readonly EffectKind Kind; public readonly string Key; public readonly int Value;
        public TalkEffect(EffectKind kind, string key, int value) { Kind = kind; Key = key; Value = value; }

        public static TalkEffect Set(string flag) => new TalkEffect(EffectKind.SetFlag, flag, 0);
        public static TalkEffect Clear(string flag) => new TalkEffect(EffectKind.ClearFlag, flag, 0);
        public static TalkEffect Give(string item, int n = 1) => new TalkEffect(EffectKind.GiveItem, item, n);
        public static TalkEffect Take(string item, int n = 1) => new TalkEffect(EffectKind.TakeItem, item, n);
        public static TalkEffect Pay(int coins) => new TalkEffect(EffectKind.TakeCoins, null, coins);
        public static TalkEffect Paid(int coins) => new TalkEffect(EffectKind.GiveCoins, null, coins);
        public static TalkEffect Regard(string faction, int delta) => new TalkEffect(EffectKind.Regard, faction, delta);
        public static TalkEffect Fear(string faction, int delta) => new TalkEffect(EffectKind.Fear, faction, delta);
        public static TalkEffect Quest(string quest, int stage) => new TalkEffect(EffectKind.QuestStage, quest, stage);
        public static TalkEffect Train(string skill, int xp) => new TalkEffect(EffectKind.Train, skill, xp);

        public override string ToString() => $"{Kind} {Key} {Value}";
    }

    public sealed class TalkGate
    {
        public string Id;                                          // unique within its conversation ("head.fifth"): TalkMemory keys on it
        public readonly List<TalkNeed> Needs = new List<TalkNeed>();
        public bool ShowUnmet;                                     // offer it greyed (with its first unmet need as the tag) instead of hiding it
        public TalkCheck Check;                                    // null: no visible check, the answer always "passes"
        public int FailGoto = -1;                                  // the line a failed check goes to (-1 ends the conversation)
        public readonly List<TalkEffect> OnPass = new List<TalkEffect>();
        public readonly List<TalkEffect> OnFail = new List<TalkEffect>();
        public bool Once;                                          // gone after it has been taken (passed or not)
        public bool LockOnFail = true;                             // a failed check stays failed with this person (shown greyed as [FAILED])
        public bool RetryOnGain;                                   // ...unless the stat has risen since: then it opens again

        public TalkGate(string id) { Id = id; }

        public TalkGate Need(TalkNeed n) { Needs.Add(n); return this; }
        public TalkGate Shown() { ShowUnmet = true; return this; }
        public TalkGate Skill(string key, int need, int failGoto) { Check = new TalkCheck(CheckStat.Skill, key, need); FailGoto = failGoto; return this; }
        public TalkGate Attribute(string key, int need, int failGoto) { Check = new TalkCheck(CheckStat.Attribute, key, need); FailGoto = failGoto; return this; }
        public TalkGate Pass(params TalkEffect[] e) { OnPass.AddRange(e); return this; }
        public TalkGate Fail(params TalkEffect[] e) { OnFail.AddRange(e); return this; }
        public TalkGate OnlyOnce() { Once = true; return this; }
        public TalkGate Retry() { RetryOnGain = true; return this; }
        public TalkGate NoLock() { LockOnFail = false; return this; }
    }
}
