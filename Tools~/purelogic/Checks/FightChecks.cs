using Ancient.Combat;
using Ancient.Rts;

namespace Saecula.PureChecks
{
    // Runtime/Controls/Fight: the blow rules both games' fighters share (the combo's clock, the punch's numbers, the press grace).
    static class FightChecks
    {
        [Area("fight")]
        static void Run()
        {
            var c = new ComboChain();
            Check.That(c.Judge(0f) == ComboChain.Verdict.Start, "the first click starts a chain");
            c.Struck(ComboChain.Verdict.Start, 0f, 1f);
            Check.That(c.Step == 1 && !c.Done, "one blow in");
            Check.That(c.Judge(0.3f) == ComboChain.Verdict.Ignore, "a click early in the recovery is ignored");
            Check.That(c.Judge(0.6f) == ComboChain.Verdict.Chain, "a click past half the recovery chains");
            Check.That(c.Judge(0.9f) == ComboChain.Verdict.Perfect, "a click in the last fifth is on the cadence");
            Check.That(c.FeelOf(ComboChain.Verdict.Chain, 0.6f) == ComboChain.Feel.Ragged, "chaining before the cadence is ragged");
            Check.That(c.Judge(1f + ComboChain.Grace + 0.1f) == ComboChain.Verdict.Start, "too late starts again");
            c.Struck(ComboChain.Verdict.Perfect, 0.9f, 0.85f);
            c.Struck(ComboChain.Verdict.Chain, 1.5f, 1.3f);
            Check.That(c.Done && c.Perfects == 1 && c.NextIndex(ComboChain.Verdict.Chain) == ComboChain.Count - 1, "the finisher ends the chain");
            Check.That(ComboChain.DamageMult(ComboChain.Feel.Cadence) > 1f && ComboChain.DamageMult(ComboChain.Feel.Ragged) < 1f, "cadence hits harder, mashing softer");
            Check.That(ComboChain.CostMult(ComboChain.Feel.Ragged) > ComboChain.CostMult(ComboChain.Feel.Plain), "mashing costs more wind");
            c.Limit = 2; c.Reset();
            c.Struck(ComboChain.Verdict.Start, 0f, 1f); c.Struck(ComboChain.Verdict.Chain, 0.6f, 1f);
            Check.That(c.Done, "a stance's shorter chain ends sooner");

            Check.That(System.Math.Abs(LeaderPunch.DamageOf(10f, 1f) - 3f) < 1e-5f, "a punch is 0.3 of his base damage");
            Check.That(LeaderPunch.DamageOf(-5f, 1f) == 0f, "no negative punch");

            var g = Grace.New();
            Check.That(!g.Pressed(0f, 0.2f), "no press yet");
            g.Press(1f);
            Check.That(g.Pressed(1.15f, 0.2f) && !g.Pressed(1.3f, 0.2f), "a press is kept for its window");
            g.Consume();
            Check.That(!g.Pressed(1.05f, 0.2f), "a used press is gone");
            Check.That(BlowPhase.None == default(BlowPhase), "a blow's phase starts at none");
        }
    }
}
