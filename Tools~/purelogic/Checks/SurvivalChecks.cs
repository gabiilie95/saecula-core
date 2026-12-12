using Ancient.Data;
using Ancient.Survival;
using UnityEngine;

namespace Saecula.PureChecks
{
    // Runtime/Survival: the leader's needs (fed, rested, wounds) and the gear's wear, plain arithmetic.
    static class SurvivalChecks
    {
        [Area("survival")]
        static void Needs()
        {
            var n = new LeaderNeeds();
            var inp = new NeedsInputs { upkeep = 1f };
            n.Step(60f, inp);
            Check.That(Mathf.Abs(n.fed - (100f - 100f / (SurvivalTuning.HungerMinutes * 60f) * 60f)) < 1e-4f, "hunger comes at its pace");
            Check.That(n.rested < 100f && n.resting == false, "he tires awake");
            n.fed = 20f; n.rested = 20f;
            Check.That(n.Hungry && n.Tired && n.StaminaMax == SurvivalTuning.HungryMax && n.SprintMult == SurvivalTuning.TiredSprint, "hungry and tired are felt");
            n.Step(10f, new NeedsInputs { upkeep = 1f, rest = RestKind.Bed });
            Check.That(n.rested > 55f && n.resting, "a bed rests him fast");
            n.Eat(true);
            Check.That(n.meals == 1 && n.mealsFromPack == 1 && n.fed > 55f, "a ration feeds");
            n.Reset();
            Check.That(!n.Struck(5f, 100f, 100f, false, 1f, 0f) && n.wounds == 0, "a light blow does not wound");
            Check.That(n.Struck(30f, 100f, 100f, false, 1f, 0f) && n.wounds == 1, "a hard blow wounds");
            Check.That(!n.Struck(30f, 70f, 100f, false, 1f, 5f), "a second wound needs the gap");
            n.Struck(30f, 70f, 100f, false, 1f, 20f);
            Check.That(n.wounds == 2 && Mathf.Abs(n.HpMult - (1f - 2f * SurvivalTuning.WoundHp)) < 1e-6f, "wounds cost health");
            n.Step(SurvivalTuning.WoundSeconds + 1f, new NeedsInputs { upkeep = 1f });
            Check.That(n.wounds == 0, "wounds close by themselves");
            n.Wound(0f); n.Step(SurvivalTuning.MedicSeconds + 0.5f, new NeedsInputs { upkeep = 1f, treated = true });
            Check.That(n.wounds == 0, "a medic closes one");
        }

        [Area("gearwear")]
        static void Wear()
        {
            Check.That(GearWear.FactorOf(1f) == 1f && GearWear.FactorOf(0.4f) == SurvivalTuning.WornFactor && GearWear.FactorOf(0f) == SurvivalTuning.BrokenFactor, "a worn piece gives less");
            var w = new GearWear();
            Check.That(w.ToolsFor(0f) == 0 && w.ToolsFor(0.4f) == 1 && w.ToolsFor(0.41f) == 2 && w.ToolsNeeded == 0, "tools by the missing wear");
            Check.That(w.Worst() == 1f && w.Signature == 0, "whole gear");
        }
    }
}
