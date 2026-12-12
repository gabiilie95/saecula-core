using System.Collections.Generic;
using Saecula.Core.Dialogue;

namespace Saecula.PureChecks
{
    // Runtime/Dialogue: gated answers (hidden needs, fixed-threshold visible checks, fail links, locks, retry, once), effects, memory, standing.
    static class DialogueChecks
    {
        sealed class World : ITalkWorld
        {
            public readonly Dictionary<string, int> Skills = new Dictionary<string, int> { { "talk", 3 }, { "brawling", 2 } };
            public readonly Dictionary<string, int> Bag = new Dictionary<string, int>();
            public readonly HashSet<string> Flags = new HashSet<string>();
            public readonly Dictionary<string, int> Quests = new Dictionary<string, int>();
            public readonly Standing Standing = new Standing();
            public int Purse;
            public readonly List<string> Trained = new List<string>();

            public int Stat(CheckStat s, string key) => s == CheckStat.Skill && key != null && Skills.TryGetValue(key, out int v) ? v : -1;
            public string StatName(CheckStat s, string key) => key == null ? null : char.ToUpperInvariant(key[0]) + key.Substring(1);
            public string ItemName(string key) => key == "tablet" ? "Wax tablet" : key;
            public int Items(string key) => Bag.TryGetValue(key, out int n) ? n : 0;
            public int Coins => Purse;
            public bool Flag(string key) => Flags.Contains(key);
            public int Quest(string key) => Quests.TryGetValue(key, out int v) ? v : 0;
            public string FactionName(string f) => f == "crossroads" ? "the crossroads" : null;
            public int Regard(string f) => Standing.Regard(f);
            public int Fear(string f) => Standing.Fear(f);
            public void Apply(TalkEffect e)
            {
                switch (e.Kind)
                {
                    case EffectKind.SetFlag: Flags.Add(e.Key); break;
                    case EffectKind.ClearFlag: Flags.Remove(e.Key); break;
                    case EffectKind.GiveItem: Bag[e.Key] = Items(e.Key) + e.Value; break;
                    case EffectKind.TakeItem: Bag[e.Key] = System.Math.Max(0, Items(e.Key) - e.Value); break;
                    case EffectKind.GiveCoins: Purse += e.Value; break;
                    case EffectKind.TakeCoins: Purse = System.Math.Max(0, Purse - e.Value); break;
                    case EffectKind.Regard: Standing.AddRegard(e.Key, e.Value); break;
                    case EffectKind.Fear: Standing.AddFear(e.Key, e.Value); break;
                    case EffectKind.QuestStage: if (e.Value > Quest(e.Key)) Quests[e.Key] = e.Value; break;
                    case EffectKind.Train: Trained.Add(e.Key + "+" + e.Value); break;
                }
            }
        }

        [Area("dialogue")]
        static void Gates()
        {
            var w = new World(); var m = new TalkMemory();
            const string who = "Calvenus";

            // ---- visible checks: a fixed threshold, shown before choosing
            var fifth = new TalkGate("fifth").Skill("talk", 3, 7).Pass(TalkEffect.Set("fifth"), TalkEffect.Regard("crossroads", 5)).Fail(TalkEffect.Regard("crossroads", -3));
            var view = TalkRules.View(who, fifth, w, m);
            Check.That(view.State == ChoiceState.WillPass && view.Tag == "[Talk 3]" && view.Selectable && view.HasCheck, "a met check shows [Talk 3] and will pass");
            Check.That(view.Label("Make it a fifth.") == "[Talk 3] Make it a fifth.", "the tag goes before the answer's words");
            var threat = new TalkGate("threat").Skill("brawling", 5, 9).Fail(TalkEffect.Fear("crossroads", -2));
            view = TalkRules.View(who, threat, w, m);
            Check.That(view.State == ChoiceState.WillFail && view.Tag == "[Brawling 2/5]" && view.Selectable, "a short check shows have/need and is still offered");
            w.Skills["brawling"] = 4; Check.That(TalkRules.View(who, threat, w, m).State == ChoiceState.WillFail, "one short is still a sure fail (no luck)");
            w.Skills["brawling"] = 5; Check.That(TalkRules.View(who, threat, w, m).State == ChoiceState.WillPass, "exactly the number passes");
            w.Skills["brawling"] = 2;

            // ---- taking: pass
            var r = TalkRules.Take(who, fifth, 3, w, m);
            Check.That(r.Passed && r.Checked && r.Goto == 3 && r.Note == "Passed: Talk 3" && r.Effects == 2, "a pass goes to the answer's own line with a note and its effects");
            Check.That(w.Flags.Contains("fifth") && w.Standing.Regard("crossroads") == 5, "pass effects reach the world");
            r = TalkRules.Take(who, fifth, 3, w, m);
            Check.That(r.Passed && r.Effects == 0 && w.Standing.Regard("crossroads") == 5, "a passed check's effects happen once only");
            Check.That(TalkRules.View(who, fifth, w, m).State == ChoiceState.WillPass, "a passed answer stays offered");

            // ---- taking: fail, lock, retry
            r = TalkRules.Take(who, threat, 4, w, m);
            Check.That(!r.Passed && r.Checked && r.Goto == 9 && r.Note == "FAILED: Brawling 2/5" && w.Standing.Fear("crossroads") == 0, "a fail goes to the fail line, notes FAILED and does fail effects (fear stays clamped at 0)");
            view = TalkRules.View(who, threat, w, m);
            Check.That(view.State == ChoiceState.Locked && !view.Selectable && view.Tag == "[Brawling 5, FAILED]", "a failed check is locked with that person");
            Check.That(TalkRules.View("Opimia", threat, w, m).State == ChoiceState.WillFail, "the lock is per person");
            var refused = TalkRules.Take(who, threat, 4, w, m);
            Check.That(!refused.Checked && refused.Effects == 0, "a locked answer cannot be taken");
            w.Skills["brawling"] = 5;
            Check.That(TalkRules.View(who, threat, w, m).State == ChoiceState.Locked, "a lock without RetryOnGain holds even after learning");
            threat.Retry();
            Check.That(TalkRules.View(who, threat, w, m).State == ChoiceState.WillPass, "RetryOnGain opens it once the stat has risen since the failure");
            w.Skills["brawling"] = 2;
            Check.That(TalkRules.View(who, threat, w, m).State == ChoiceState.Locked, "...and not while it is where it was");
            var soft = new TalkGate("soft").Skill("talk", 9, -1).NoLock();
            TalkRules.Take(who, soft, 1, w, m);
            Check.That(TalkRules.View(who, soft, w, m).State == ChoiceState.WillFail, "NoLock: a failed check can be tried again");

            // ---- hidden needs: items, coins, flags, quest stages, standing
            var tablet = new TalkGate("tablet").Need(TalkNeed.Item("tablet")).Shown();
            view = TalkRules.View(who, tablet, w, m);
            Check.That(view.State == ChoiceState.Unmet && view.Tag == "[Needs Wax tablet]" && !view.Selectable, "an item need shown greyed names the item");
            w.Bag["tablet"] = 1; Check.That(TalkRules.View(who, tablet, w, m).State == ChoiceState.Open && TalkRules.View(who, tablet, w, m).Tag == "", "holding it opens the answer with no tag");
            var bribe = new TalkGate("bribe").Need(TalkNeed.Coins(4)).Pass(TalkEffect.Pay(4));
            Check.That(TalkRules.View(who, bribe, w, m).State == ChoiceState.Hidden, "an unmet coin need hides the answer by default");
            w.Purse = 6; r = TalkRules.Take(who, bribe, 2, w, m);
            Check.That(r.Passed && !r.Checked && w.Purse == 2, "a bribe pays its coins");
            Check.That(TalkRules.Take(who, bribe, 2, w, m).Effects == 0 && w.Purse == 2, "an answer without a check does its effects the first time only");
            var job = new TalkGate("job").Need(TalkNeed.Quest("dues", 1)).Need(TalkNeed.QuestBefore("dues", 3)).Need(TalkNeed.NoFlag("paid"));
            Check.That(TalkRules.View(who, job, w, m).State == ChoiceState.Hidden, "a quest not yet started hides its answer");
            w.Quests["dues"] = 1; Check.That(TalkRules.View(who, job, w, m).State == ChoiceState.Open, "a quest at its stage opens it");
            w.Quests["dues"] = 3; Check.That(TalkRules.View(who, job, w, m).State == ChoiceState.Hidden, "a quest past it hides it again");
            w.Quests["dues"] = 1; w.Flags.Add("paid"); Check.That(TalkRules.View(who, job, w, m).State == ChoiceState.Hidden, "NoFlag hides it once the flag is set");
            Check.That(TalkRules.View(who, new TalkGate("liked").Need(TalkNeed.Regard("crossroads", 99)).Shown(), w, m).Tag == "[Liked by the crossroads]", "a standing need names the faction");
            var friend = new TalkGate("friend").Need(TalkNeed.Regard("crossroads", 5)).Need(TalkNeed.FearUnder("crossroads", 40));
            Check.That(TalkRules.View(who, friend, w, m).State == ChoiceState.Open, "regard 5 and no fear meets a friendly answer");
            w.Standing.AddFear("crossroads", 50); Check.That(TalkRules.View(who, friend, w, m).State == ChoiceState.Hidden, "too much fear hides it");
            var unmetCheck = new TalkGate("u").Need(TalkNeed.Flag("met")).Skill("talk", 1, -1);
            Check.That(TalkRules.View(who, unmetCheck, w, m).State == ChoiceState.Hidden, "needs are looked at before the check");

            // ---- once
            var once = new TalkGate("once").OnlyOnce().Pass(TalkEffect.Give("key"));
            TalkRules.Take(who, once, 1, w, m);
            Check.That(TalkRules.View(who, once, w, m).State == ChoiceState.Hidden && w.Items("key") == 1, "a once answer is gone after it is taken");
            var onceCheck = new TalkGate("oncecheck").OnlyOnce().Skill("talk", 9, 2);
            TalkRules.Take(who, onceCheck, 1, w, m);
            Check.That(TalkRules.View(who, onceCheck, w, m).State == ChoiceState.Hidden, "a once check is gone after failing too");

            // ---- quest stages never go back
            w.Apply(TalkEffect.Quest("dues", 5)); w.Apply(TalkEffect.Quest("dues", 2));
            Check.That(w.Quest("dues") == 5, "(the test world) a quest stage only rises");

            // ---- memory round trip
            var back = TalkMemory.Load(m.Save());
            Check.That(back.Passed(who, "fifth") && back.Failed(who, "threat") && back.FailedAt(who, "threat") == 2 && back.Taken(who, "once") && !back.Passed(who, "threat") && back.Count == m.Count,
                "memory saves and loads passes, failures (with the stat then) and taken answers");
            Check.That(back.Save() == m.Save(), "a loaded memory saves the same text");
            Check.That(TalkMemory.Load("junk\nfail x y\n").Count == 0, "unknown lines are skipped");

            // ---- authoring problems
            var good = new TalkGate("good").Skill("talk", 2, 1).Pass(TalkEffect.Set("x"));
            Check.That(TalkRules.Problems(good, 3, w).Count == 0, "a sound gate has no problems");
            Check.That(TalkRules.Problems(new TalkGate("a").Skill("talk", 2, 5), 3, w).Count == 1, "a fail link out of the conversation is caught");
            Check.That(TalkRules.Problems(new TalkGate("b").Skill("juggling", 2, 1), 3, w).Count == 1, "an unknown skill is caught");
            Check.That(TalkRules.Problems(new TalkGate("c").Skill("talk", 0, 1), 3, w).Count == 1, "a check of 0 is caught");
            Check.That(TalkRules.Problems(new TalkGate("d").Fail(TalkEffect.Set("y")), 3, w).Count == 1, "fail effects without a check are caught");
            Check.That(TalkRules.Problems(new TalkGate("").Pass(new TalkEffect(EffectKind.SetFlag, null, 0)), 3, w).Count == 2, "a missing id and a keyless effect are caught");
        }

        [Area("standing")]
        static void Standings()
        {
            var s = new Standing();
            Check.That(s.Label("x") == "Stranger" && s.Regard("x") == 0 && s.Fear("x") == 0, "an unknown faction is a stranger");
            s.AddRegard("x", 500); s.AddFear("x", -9);
            Check.That(s.Regard("x") == 100 && s.Fear("x") == 0 && s.Label("x") == "Friend", "regard clamps at 100, fear at 0");
            s.AddFear("x", 45); Check.That(s.Label("x") == "Master of the street", "loved and dreaded");
            s.AddRegard("x", -300); Check.That(s.Regard("x") == -100 && s.Label("x") == "Hated and feared", "hated and dreaded");
            Check.That(StandingRules.Label(4, 0) == "Stranger" && StandingRules.Label(5, 0) == "Liked" && StandingRules.Label(-5, 0) == "Distrusted" && StandingRules.Label(-4, 0) == "Stranger", "regard bands at -5 and 5");
            Check.That(StandingRules.Label(29, 10) == "Respected" && StandingRules.Label(30, 39) == "Trusted muscle" && StandingRules.Label(-30, 9) == "Enemy", "the band edges");
            s.AddRegard("a", 1);
            Check.That(string.Join(",", s.Factions()) == "a,x", "factions are listed in order");
        }
    }
}
