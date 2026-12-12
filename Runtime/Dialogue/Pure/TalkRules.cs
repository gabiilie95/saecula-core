// The rules of a gated answer (owner decided 2026-12-12: New Vegas' mechanics with this package's own words): how it is offered (hidden,
// greyed with what it needs, open, or with a visible check that will pass or fail), what its tag reads ([Talk 6] when the stat reaches it,
// [Talk 4/6] when short, the greyed need, or FAILED), and what taking it does. A check is a fixed threshold: it passes whenever the stat is
// at least the number and never otherwise, so the player knows the outcome before choosing. A failed check goes to its fail line, does its
// fail effects and (LockOnFail) stays failed with that person, unless RetryOnGain and the stat has risen since. A passed check keeps its
// tag but does its pass effects only the first time. Engine-free.
using System.Collections.Generic;

namespace Saecula.Core.Dialogue
{
    public enum ChoiceState
    {
        Open,          // no visible check: take it freely
        WillPass,      // visible check the player meets now
        WillFail,      // visible check the player falls short of: offered, and fails if taken
        Locked,        // failed before with this person: greyed, not selectable
        Unmet,         // a hidden need is not met but the answer is shown greyed (ShowUnmet)
        Hidden,        // not offered
    }

    public readonly struct ChoiceView
    {
        public readonly ChoiceState State;
        public readonly string Tag;              // "[Talk 6]", "[Talk 4/6]", "[Talk 6, failed]", "[Needs Wax tablet]", or "" with no tag
        public ChoiceView(ChoiceState s, string tag) { State = s; Tag = tag ?? ""; }
        public bool Visible => State != ChoiceState.Hidden;
        public bool Selectable => State == ChoiceState.Open || State == ChoiceState.WillPass || State == ChoiceState.WillFail;
        public bool HasCheck => State == ChoiceState.WillPass || State == ChoiceState.WillFail || State == ChoiceState.Locked;
        public string Label(string text) => Tag.Length > 0 ? Tag + " " + text : text;
    }

    public readonly struct TalkResult
    {
        public readonly bool Passed;             // true for an answer without a check
        public readonly bool Checked;            // a visible check was made
        public readonly int Goto;                // the next line (-1 ends)
        public readonly string Note;             // "Passed: Talk 6", "FAILED: Talk 4/6", or "" without a check
        public readonly int Effects;             // how many effects were done
        public TalkResult(bool passed, bool check, int go, string note, int effects) { Passed = passed; Checked = check; Goto = go; Note = note ?? ""; Effects = effects; }
    }

    public static class TalkRules
    {
        public const string FailedWord = "FAILED", PassedWord = "Passed";

        public static bool Meets(TalkNeed n, ITalkWorld w)
        {
            if (n == null) return true;
            switch (n.Kind)
            {
                case NeedKind.Skill: return w.Stat(CheckStat.Skill, n.Key) >= n.Value;
                case NeedKind.Attribute: return w.Stat(CheckStat.Attribute, n.Key) >= n.Value;
                case NeedKind.Items: return w.Items(n.Key) >= n.Value;
                case NeedKind.Coins: return w.Coins >= n.Value;
                case NeedKind.Flag: return w.Flag(n.Key);
                case NeedKind.NoFlag: return !w.Flag(n.Key);
                case NeedKind.QuestAtLeast: return w.Quest(n.Key) >= n.Value;
                case NeedKind.QuestBelow: return w.Quest(n.Key) < n.Value;
                case NeedKind.RegardAtLeast: return w.Regard(n.Key) >= n.Value;
                case NeedKind.RegardBelow: return w.Regard(n.Key) < n.Value;
                case NeedKind.FearAtLeast: return w.Fear(n.Key) >= n.Value;
                case NeedKind.FearBelow: return w.Fear(n.Key) < n.Value;
            }
            return false;
        }

        // The first need that does not hold (null when all do).
        public static TalkNeed FirstUnmet(TalkGate g, ITalkWorld w)
        {
            if (g == null) return null;
            foreach (var n in g.Needs) if (!Meets(n, w)) return n;
            return null;
        }

        public static bool Passes(TalkCheck c, ITalkWorld w) => c == null || w.Stat(c.Stat, c.Key) >= c.Need;

        // [Talk 6] when met, [Talk 4/6] when short (the stat now, then the threshold).
        public static string CheckTag(TalkCheck c, ITalkWorld w)
        {
            int have = w.Stat(c.Stat, c.Key);
            string name = w.StatName(c.Stat, c.Key) ?? c.Key;
            return have >= c.Need ? $"[{name} {c.Need}]" : $"[{name} {(have < 0 ? 0 : have)}/{c.Need}]";
        }

        // What a greyed answer shows it needs. Flags and quest stages are story state, so they show no number.
        public static string NeedTag(TalkNeed n, ITalkWorld w)
        {
            switch (n.Kind)
            {
                case NeedKind.Skill: return $"[{w.StatName(CheckStat.Skill, n.Key) ?? n.Key} {n.Value}]";
                case NeedKind.Attribute: return $"[{w.StatName(CheckStat.Attribute, n.Key) ?? n.Key} {n.Value}]";
                case NeedKind.Items: return n.Value > 1 ? $"[Needs {n.Value} {w.ItemName(n.Key) ?? n.Key}]" : $"[Needs {w.ItemName(n.Key) ?? n.Key}]";
                case NeedKind.Coins: return $"[Needs {n.Value} coins]";
                case NeedKind.RegardAtLeast: return $"[Liked by {w.FactionName(n.Key) ?? n.Key}]";
                case NeedKind.FearAtLeast: return $"[Feared by {w.FactionName(n.Key) ?? n.Key}]";
                default: return "[Not yet]";
            }
        }

        public static ChoiceView View(string who, TalkGate g, ITalkWorld w, TalkMemory m)
        {
            if (g == null) return new ChoiceView(ChoiceState.Open, "");
            if (g.Once && m != null && m.Taken(who, g.Id)) return new ChoiceView(ChoiceState.Hidden, "");
            var unmet = FirstUnmet(g, w);
            if (unmet != null) return g.ShowUnmet ? new ChoiceView(ChoiceState.Unmet, NeedTag(unmet, w)) : new ChoiceView(ChoiceState.Hidden, "");
            if (g.Check == null) return new ChoiceView(ChoiceState.Open, "");
            if (IsLocked(who, g, w, m))
            {
                string name = w.StatName(g.Check.Stat, g.Check.Key) ?? g.Check.Key;
                return new ChoiceView(ChoiceState.Locked, $"[{name} {g.Check.Need}, {FailedWord}]");
            }
            return new ChoiceView(Passes(g.Check, w) ? ChoiceState.WillPass : ChoiceState.WillFail, CheckTag(g.Check, w));
        }

        public static bool IsLocked(string who, TalkGate g, ITalkWorld w, TalkMemory m)
        {
            if (g?.Check == null || m == null || !g.LockOnFail || !m.Failed(who, g.Id)) return false;
            if (g.RetryOnGain && w.Stat(g.Check.Stat, g.Check.Key) > m.FailedAt(who, g.Id)) return false;
            return true;
        }

        // Take the answer: make its check (if any), do the effects, remember it. passGoto is where the answer leads when it passes (the
        // game's own link). Refuses (returns Goto = passGoto, Checked false, nothing done) only when the answer is not selectable: callers
        // offer only selectable answers.
        public static TalkResult Take(string who, TalkGate g, int passGoto, ITalkWorld w, TalkMemory m)
        {
            if (g == null) return new TalkResult(true, false, passGoto, "", 0);
            var view = View(who, g, w, m);
            if (!view.Selectable) return new TalkResult(false, false, passGoto, "", 0);
            if (g.Check == null)
            {
                bool first = m == null || !m.Taken(who, g.Id);
                int n0 = first ? Apply(g.OnPass, w) : 0;
                m?.RecordTaken(who, g.Id);
                return new TalkResult(true, false, passGoto, "", n0);
            }
            int have = w.Stat(g.Check.Stat, g.Check.Key);
            string name = w.StatName(g.Check.Stat, g.Check.Key) ?? g.Check.Key;
            if (have >= g.Check.Need)
            {
                bool first = m == null || !m.Passed(who, g.Id);
                int n1 = first ? Apply(g.OnPass, w) : 0;
                m?.RecordPass(who, g.Id);
                return new TalkResult(true, true, passGoto, $"{PassedWord}: {name} {g.Check.Need}", n1);
            }
            int n2 = Apply(g.OnFail, w);
            m?.RecordFail(who, g.Id, have);
            return new TalkResult(false, true, g.FailGoto, $"{FailedWord}: {name} {(have < 0 ? 0 : have)}/{g.Check.Need}", n2);
        }

        public static int Apply(List<TalkEffect> effects, ITalkWorld w)
        {
            int n = 0;
            if (effects == null) return 0;
            foreach (var e in effects) { w.Apply(e); n++; }
            return n;
        }

        // Authoring mistakes in one gate, for a game's checks over its conversations: lineCount is the conversation's length (fail links
        // must land inside it), the world says which stats exist (-1 = unknown).
        public static List<string> Problems(TalkGate g, int lineCount, ITalkWorld w)
        {
            var p = new List<string>();
            if (g == null) return p;
            string id = string.IsNullOrEmpty(g.Id) ? "(no id)" : g.Id;
            if (string.IsNullOrEmpty(g.Id)) p.Add("a gate has no id");
            if (g.Check != null)
            {
                if (g.Check.Need < 1) p.Add($"{id}: a check needs at least 1");
                if (string.IsNullOrEmpty(g.Check.Key) || (w != null && w.Stat(g.Check.Stat, g.Check.Key) < 0)) p.Add($"{id}: checks an unknown {g.Check.Stat} '{g.Check.Key}'");
                if (g.FailGoto < -1 || g.FailGoto >= lineCount) p.Add($"{id}: a failed check goes to missing line {g.FailGoto}");
            }
            else if (g.OnFail.Count > 0) p.Add($"{id}: fail effects without a check never happen");
            foreach (var n in g.Needs)
            {
                if (n == null) { p.Add($"{id}: an empty need"); continue; }
                if (n.Kind != NeedKind.Coins && string.IsNullOrEmpty(n.Key)) p.Add($"{id}: a {n.Kind} need without a key");
                if ((n.Kind == NeedKind.Skill || n.Kind == NeedKind.Attribute) && w != null && w.Stat(n.Kind == NeedKind.Skill ? CheckStat.Skill : CheckStat.Attribute, n.Key) < 0)
                    p.Add($"{id}: needs an unknown {n.Kind} '{n.Key}'");
            }
            foreach (var e in Both(g))
                if (e == null) p.Add($"{id}: an empty effect");
                else if (e.Kind != EffectKind.GiveCoins && e.Kind != EffectKind.TakeCoins && string.IsNullOrEmpty(e.Key)) p.Add($"{id}: a {e.Kind} effect without a key");
            return p;
        }

        static IEnumerable<TalkEffect> Both(TalkGate g) { foreach (var e in g.OnPass) yield return e; foreach (var e in g.OnFail) yield return e; }
    }
}
