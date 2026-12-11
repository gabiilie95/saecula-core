using Ancient.Core;
using Ancient.Rts;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Combat
{
    // The pace of every blow (owner, 2026-11-21: combat should feel "methodical"). ONE factor on the tells and recoveries of every body's blows, read in four places only: MoveSet.Timing (the leader's
    // light and medium blows), the leader's heavy and crushing blows (CommanderController.Moves), a soldier's or beast's swing and its tell (Combatant.StartSwing, FinishWindup, CombatantWindup.For).
    //   Methodical  x1.35 on tells and recoveries, +15% stamina a blow for the leader (the default in play)
    //   Brisk       x1.00, the pace before 2026-11-21
    // ANCIENT_COMBAT_TEMPO=brisk|methodical|<a number, 0.7 to 2> (a number is the factor; the cost rises with it), "Fighting" in the game menu (Tempo). In a batch run Brisk unless the variable says
    // otherwise (the timing checks of the older sections stay as they were). Online the host's rules are the only rules: the default (Methodical) applies to everyone. The perfect-block window stays in
    // seconds: it is not scaled.
    public static class CombatTempo
    {
        public const string PrefKey = "ancient.combattempo";
        public const float MethodicalFactor = 1.35f, MethodicalCost = 1.15f;
        static float forced = -1f;                                  // a test's or the variable's factor
        static int level = -1;                                      // 0 Brisk, 1 Methodical

        static float FromEnv()
        {
            string v = (Switches.Raw("ANCIENT_COMBAT_TEMPO") ?? "").Trim().ToLowerInvariant();
            if (v == "brisk" || v == "0") return 1f;
            if (v == "methodical" || v == "1") return MethodicalFactor;
            if (v.Length > 0 && float.TryParse(v, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float f)) return Mathf.Clamp(f, 0.7f, 2f);
            return -1f;
        }

        static int Default
        {
            get
            {
                if (Application.isBatchMode) return 0;
                try { return Mathf.Clamp(PlayerPrefs.GetInt(PrefKey, 1), 0, 1); } catch { return 1; }
            }
        }

        static bool Locked => OnFootHost.OnlineLocked();          // (online, versus or a mirror: Rts/OnFootHost.cs)

        public static bool Methodical { get => Factor > 1.001f; }

        public static float Factor
        {
            get
            {
                if (forced > 0f) return forced;
                if (!Locked) { float e = FromEnv(); if (e > 0f) { forced = e; return e; } }
                else return MethodicalFactor;
                if (level < 0) level = Default;
                return level == 1 ? MethodicalFactor : 1f;
            }
        }

        // The leader's stamina per blow: +15% at Methodical (a custom factor scales between).
        public static float CostMult => 1f + (MethodicalCost - 1f) * Mathf.Max(0f, (Factor - 1f) / (MethodicalFactor - 1f));

        public static void Set(bool methodical, bool remember = true)
        {
            level = methodical ? 1 : 0; forced = -1f;
            if (remember && !Application.isBatchMode) { try { PlayerPrefs.SetInt(PrefKey, level); PlayerPrefs.Save(); } catch { } }
        }

        // For tests: a factor now (0 or less puts back what the setting says).
        public static void Force(float factor) { forced = factor > 0f ? factor : -1f; }

        public static string Name => Methodical ? "Methodical" : "Brisk";
        public const string Help = "Tempo: Methodical slows every blow, yours and theirs, by a third and costs a little more breath; Brisk is the quicker pace of before.";
    }
}
