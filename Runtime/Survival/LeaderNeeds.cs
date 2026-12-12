using Ancient.Data;
using UnityEngine;

namespace Ancient.Survival
{
    public enum RestKind { None, Hearth, Bed }

    // What a game hooks the needs up to (its body, its health, its gear knobs): applied while the needs are on, released when they go off.
    public interface ISurvivalBinding { void Apply(); void Release(); }

    // What the world says to the needs for one step: how fast hunger comes (1, or the winter's 1.8), whether he is standing still indoors (and where), whether a medic or a mending building has him.
    public struct NeedsInputs
    {
        public float upkeep;
        public float metres;              // how far he walked this step (on foot, on the ground): it wears his boots
        public RestKind rest;
        public bool treated;
        public bool atHome;               // the rest is in a home of his (a house, his own house), the barracks: the places a wound closes by rest
    }

    // The leader's needs and what they do (docs/SURVIVAL.md). The state is plain numbers and the steps are plain arithmetic: nothing here touches the world, so the director feeds it the world
    // (SurvivalDirector) and the tests drive it alone. Fed and Rested run 0 to 100; wounds are a short list of times to run; the gear's wear is a side table (GearWear).
    // Every modifier below is 1 for a leader who is fed, rested and unhurt with whole gear, and the director asks none of them when the switch is off.
    public sealed class LeaderNeeds
    {
        public float fed = 100f, rested = 100f;
        public int wounds;
        public readonly float[] woundLeft = new float[SurvivalTuning.MaxWounds];       // seconds each wound has still to run, the oldest first
        public float treatSeconds, restSeconds;                                        // toward the next wound's closing: by a medic or a mending building, and by rest at home
        public float lastWoundAt = -999f;
        public readonly GearWear wear = new GearWear();

        // The director's: when it last stepped, what it has bound and applied, and the toasts' throttle.
        public float tickedAt = -99f, lastToastAt = -999f, lastPosAt = -1f;
        public Vector3 lastPos;
        public bool applied;
        public ISurvivalBinding binding;          // (what the game hooked the needs up to: Ancient Empires' SurvivalDirector.Binding)
        public bool sawHungry, sawStarving, sawTired, sawWound, sawWorn, sawBedtime;
        public float autoMendAt = -999f;

        // The totals a test or a soak line reads.
        public int meals, mealsFromPack, woundsTaken, repairs, toolsSpent, restSpells;
        public float hungrySeconds, starvingSeconds, tiredSeconds, restedSeconds, woundedSeconds, onFootSeconds;
        public bool resting;

        // ---- what the needs are
        public bool Hungry => fed < SurvivalTuning.HungryBelow;
        public bool Starving => fed <= 0.001f;
        public bool WellFed => fed > SurvivalTuning.WellFedAbove;
        public bool Tired => rested < SurvivalTuning.TiredBelow;
        public bool WellRested => rested > SurvivalTuning.RestedAbove;

        // ---- what they do: the share of his stamina bar that is left, how fast it comes back, his sprint, his health
        public float StaminaMax => Starving ? SurvivalTuning.StarvingMax : Hungry ? SurvivalTuning.HungryMax : 1f;
        public float FedRegen => Starving ? SurvivalTuning.StarvingRegen : Hungry ? SurvivalTuning.HungryRegen : WellFed ? SurvivalTuning.WellFedRegen : 1f;
        public float RestRegen => Tired ? SurvivalTuning.TiredRegen : WellRested ? SurvivalTuning.RestedRegen : 1f;
        public float WoundRegen => 1f - SurvivalTuning.WoundRegen * wounds;
        public float StaminaRegen => FedRegen * RestRegen * WoundRegen;
        public float SprintMult => Tired ? SurvivalTuning.TiredSprint : 1f;
        public float HpMult => 1f - SurvivalTuning.WoundHp * wounds;

        // The pips: Fed, Rested and the worst piece of gear, each 0 to 1.
        public float FedShare => Mathf.Clamp01(fed / 100f);
        public float RestedShare => Mathf.Clamp01(rested / 100f);

        // A number that changes when his health or his gear's stats must be worked out again (a wound came or closed, a piece changed tier).
        public int StatsSignature => wounds * 1000 + wear.Signature;

        public static bool Shows(float share) => share < SurvivalTuning.ShowBelow;
        public static int Band(float share) => share < SurvivalTuning.RedBelow ? 2 : share < SurvivalTuning.AmberBelow ? 1 : 0;       // 0 plain, 1 amber, 2 red

        // ---- time

        // One step of `dt` seconds: hunger comes, he tires or rests, wounds run down and close.
        public void Step(float dt, in NeedsInputs inp)
        {
            if (dt <= 0f) return;
            onFootSeconds += dt;
            if (inp.metres > 0f) wear.Worn(EquipSlot.Boots, inp.metres * SurvivalTuning.BootsPerMetre);          // (the road wears the soles: Boots only; a charm is not worn down)
            fed = Mathf.Max(0f, fed - 100f / (SurvivalTuning.HungerMinutes * 60f) * Mathf.Max(0.01f, inp.upkeep) * dt);
            bool wasResting = resting;
            resting = inp.rest != RestKind.None;
            if (resting)
            {
                rested = Mathf.Min(100f, rested + (inp.rest == RestKind.Bed ? SurvivalTuning.BedPerSecond : SurvivalTuning.HearthPerSecond) * dt);
                if (!wasResting) restSpells++;
            }
            else rested = Mathf.Max(0f, rested - 100f / (SurvivalTuning.RestMinutes * 60f) * dt);

            if (Hungry) hungrySeconds += dt;
            if (Starving) starvingSeconds += dt;
            if (Tired) tiredSeconds += dt;
            if (WellRested) restedSeconds += dt;
            if (wounds > 0) woundedSeconds += dt;

            for (int i = 0; i < wounds; i++) woundLeft[i] -= dt;
            while (wounds > 0 && woundLeft[0] <= 0f) CloseOldest();

            if (wounds > 0 && inp.treated) treatSeconds += dt; else treatSeconds = 0f;
            if (wounds > 0 && inp.rest != RestKind.None && inp.atHome) restSeconds += dt; else restSeconds = 0f;
            if (wounds > 0 && treatSeconds >= SurvivalTuning.MedicSeconds) { CloseOldest(); treatSeconds = 0f; }
            if (wounds > 0 && restSeconds >= SurvivalTuning.HomeRestSeconds) { CloseOldest(); restSeconds = 0f; }
        }

        public void CloseOldest()
        {
            if (wounds <= 0) return;
            for (int i = 1; i < wounds; i++) woundLeft[i - 1] = woundLeft[i];
            woundLeft[--wounds] = 0f;
        }

        public void ClearWounds() { wounds = 0; for (int i = 0; i < woundLeft.Length; i++) woundLeft[i] = 0f; treatSeconds = restSeconds = 0f; }

        // He eats a ration.
        public void Eat(bool fromPack)
        {
            fed = Mathf.Min(100f, fed + SurvivalTuning.RationFed);
            meals++;
            if (fromPack) mealsFromPack++;
        }

        // ---- blows

        // A blow he took: `taken` health off (what the armour and the guard left of it), from `before` of a `max`. It may wound him, and it wears his armour, helmet and shield (the shield by the whole of
        // a blow it took, whatever the guard soaked: `guardMult` is the share that came through while the guard was up, 1 when it was not). True when a wound came.
        public bool Struck(float taken, float before, float max, bool guarding, float guardMult, float now)
        {
            if (taken <= 0f || max <= 0f) return false;
            float share = taken / max;
            wear.Worn(EquipSlot.Armor, share * SurvivalTuning.ArmourPerMaxHealth);
            wear.Worn(EquipSlot.Helmet, share * SurvivalTuning.ArmourPerMaxHealth);
            wear.Worn(EquipSlot.Shield, (guarding ? share / Mathf.Max(0.05f, guardMult) : share) * SurvivalTuning.ArmourPerMaxHealth);
            float after = before - taken;
            bool hard = taken >= SurvivalTuning.WoundBlowShare * max || (before >= SurvivalTuning.WoundLowShare * max && after < SurvivalTuning.WoundLowShare * max);
            if (!hard || now - lastWoundAt < SurvivalTuning.WoundGap) return false;
            Wound(now);
            return true;
        }

        public void Wound(float now)
        {
            lastWoundAt = now;
            woundsTaken++;
            if (wounds < SurvivalTuning.MaxWounds) woundLeft[wounds++] = SurvivalTuning.WoundSeconds;
            else woundLeft[0] = SurvivalTuning.WoundSeconds;
        }

        // A blow of his that landed wears the weapon: a light one a little, a heavy one 2.5 times as much.
        public void Landed(bool heavy) => wear.Worn(EquipSlot.Weapon, SurvivalTuning.WeaponPerBlow * (heavy ? SurvivalTuning.HeavyBlowMult : 1f));

        // A new game: fed, rested, unhurt, the gear whole (the totals too).
        public void Reset()
        {
            fed = rested = 100f; ClearWounds(); lastWoundAt = -999f; wear.Reset();
            meals = mealsFromPack = woundsTaken = repairs = toolsSpent = restSpells = 0;
            hungrySeconds = starvingSeconds = tiredSeconds = restedSeconds = woundedSeconds = onFootSeconds = 0f;
            resting = false; lastToastAt = -999f; autoMendAt = -999f;
            sawHungry = sawStarving = sawTired = sawWound = sawWorn = sawBedtime = false;
        }

        // A founder who fell and came back: whole of wounds, and not hungry or tired to start with.
        public void Returned()
        {
            ClearWounds();
            fed = Mathf.Max(fed, 50f);
            rested = Mathf.Max(rested, 50f);
        }
    }
}
