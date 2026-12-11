using UnityEngine;

namespace Ancient.Combat
{
    // The blow-tempo presets (owner 2026-11-23: "quick jab/attacks a bit slower, more impactful"). PURE: the exact timings of each preset in one table, no engine (tools/purelogic, area `blowtempo`).
    // They sit ON TOP of CombatTempo (Methodical x1.35 on tells and recoveries) and only while that is Methodical; Brisk is exactly as before.
    //   tell       the wind-up multiplier on every blow's tell after CombatTempo (the first light blow's 0.16 s cap is applied before it, so the online rule of MeleeFeel.LightAnticipationMax is untouched)
    //   recovery   the multiplier on every recovery, and `settle` seconds more added after a leader's blow: the weight stays forward for a beat
    //   lock       the multiplier on the impact lock of the leader's own landed blows (ImpactLockRules.Hold keeps its 40 to 100 ms caps)
    //   easeIn/Out the clip's curve (MeleeFeel.EaseIn 1.5 / EaseOut 1.6 today): a higher easeIn is a slower raise and a faster strike into the contact; an easeOut under 1 holds the pose a beat after contact
    //   jab        the owner's own jab: tell and recovery in seconds at Methodical's pace
    //   soldier    the multipliers on a soldier's or beast's tell (CombatantWindup.For) and swing cooldown (Combatant.SwingPace)
    public enum BlowPreset { Methodical, Weighty, Heavy }

    public static class BlowTempoTable
    {
        public struct Row
        {
            public string name;
            public float tell, recovery, settle, lock_, easeIn, easeOut, jabTell, jabRecovery, soldierTell, soldierRecovery;
        }

        public static readonly Row[] Rows = AttackTable.Tempo;          // the numbers are Combat/AttackTable.cs section 1

        public const BlowPreset PlayDefault = AttackTable.PlayDefault;

        // The word of a preset ("methodical", "weighty", "heavy", "0" or "off" for Methodical, the old pace); -1 when it is not one.
        public static int Parse(string v)
        {
            v = (v ?? "").Trim().ToLowerInvariant();
            if (v == "0" || v == "off") return 0;
            for (int i = 0; i < Rows.Length; i++) if (Rows[i].name.ToLowerInvariant() == v) return i;
            return -1;
        }

        // A recovery of `r` seconds (already scaled by CombatTempo) as the preset has it.
        public static float Recovery(in Row p, float r) => r * p.recovery + p.settle;

        // The whole of a blow's contact to the next at a preset, for the table in the docs: tell + recovery from a base tell/recovery before any tempo (Methodical x1.35, the first light blow's cap applied).
        public static void Blow(in Row p, float baseTell, float baseRecovery, bool light, float tempo, out float tell, out float recovery)
        {
            float a = light ? Mathf.Min(baseTell, 0.16f) : baseTell;
            tell = a * tempo * p.tell;
            recovery = Recovery(p, baseRecovery * tempo);
        }
    }
}
