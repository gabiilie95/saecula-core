using Ancient.Core;

using Saecula.Core.Settings;
namespace Ancient.Combat
{
    // The deliberate wind-up (feature/combat-windup; owner 2026-11-25: "combat is still too fast and not methodical, make the wind-up clearly visible"): a longer, readable tell and a slower recovery for every blow, the
    // leader's and the soldiers', on top of the blow-tempo preset (BlowTempo.cs applies these where it applies its own rows, so it works only while the combat tempo is Methodical; Brisk is exactly as before). The numbers
    // are AttackTable section 10. Engine-free (pure-logic area `combatwindup`). It changes when a blow lands, so it is a simulation switch: online the host's value is used (DebugSettings.Sync).
    // ANCIENT_COMBAT_WINDUP=0 (Dev row "Deliberate wind-up"): the preset alone, as before. On in play, off in a batch run (no other test section moves).
    public static class CombatWindup
    {
        public static bool On = Switches.Bool("ANCIENT_COMBAT_WINDUP", true, false);

        public static float LeaderTell => On ? AttackTable.WindupLeaderTell : 1f;
        public static float LeaderRecovery => On ? AttackTable.WindupLeaderRecovery : 1f;
        public static float SoldierTell => On ? AttackTable.WindupSoldierTell : 1f;
        public static float SoldierRecovery => On ? AttackTable.WindupSoldierRecovery : 1f;
    }
}
