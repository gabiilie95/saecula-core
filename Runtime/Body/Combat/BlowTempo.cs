using Ancient.Core;
using Ancient.Rts;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Combat
{
    // The blow-tempo preset in play (Combat/BlowTempoTable.cs has the numbers; owner 2026-11-23: quick jab and attacks "a bit slower, more impactful"). One rule for every body: the leader's blows, the soldiers' and the
    // beasts', in every mode. It works only while CombatTempo is Methodical (Brisk is exactly as before) and has the pace of the rest of the tempo: online (and a versus or mirror match) the default applies to everyone.
    //   Methodical  today's pace, exactly           Weighty  a longer readable wind-up, a heavier contact, a settle, a longer recovery (the play default)           Heavy  more of the same
    // ANCIENT_BLOW_TEMPO=methodical|weighty|heavy (0 or off: Methodical); the Dev menu row "Blow tempo". In a batch run the default is Methodical, so no other test section moves; the perfect-block window stays in seconds.
    public static class BlowTempo
    {
        public const string PrefKey = "ancient.blowtempo";
        static int forced = -1, level = -1, env = -2;

        static bool Locked => OnFootHost.OnlineLocked();          // (online, versus or a mirror: Rts/OnFootHost.cs)
        static int Default => Application.isBatchMode && !Switches.PlayProfile ? 0 : (int)BlowTempoTable.PlayDefault;

        static int FromEnv() => BlowTempoTable.Parse(Switches.Raw("ANCIENT_BLOW_TEMPO"));

        // The preset in force (0 Methodical, 1 Weighty, 2 Heavy). Neutral numbers when CombatTempo is Brisk.
        public static int Index
        {
            get
            {
                if (forced >= 0) return forced;
                if (Locked) return Default;
                if (env == -2) env = FromEnv();                                            // (read once: the row is a Restart one)
                if (env >= 0) return env;
                if (level < 0)
                {
                    level = Default;
                    if (!Application.isBatchMode) { try { level = Mathf.Clamp(PlayerPrefs.GetInt(PrefKey, level), 0, BlowTempoTable.Rows.Length - 1); } catch { } }
                }
                return level;
            }
        }

        public static bool Active => CombatTempo.Methodical;
        static ref readonly BlowTempoTable.Row Row => ref BlowTempoTable.Rows[Index];

        public static string Name => Active ? Row.name : "Brisk";
        public static void Force(int preset) { forced = preset; }                       // for tests: -1 puts back what the setting says
        public static void Set(int preset, bool remember = true)
        {
            level = Mathf.Clamp(preset, 0, BlowTempoTable.Rows.Length - 1); forced = -1;
            if (remember && !Application.isBatchMode) { try { PlayerPrefs.SetInt(PrefKey, level); PlayerPrefs.Save(); } catch { } }
        }

        public static float Tell => Active ? Row.tell * CombatWindup.LeaderTell : 1f;                                      // x on a leader's tell (after CombatTempo; the deliberate wind-up on top: CombatWindup.cs)
        public static float SoldierTell => Active ? Row.soldierTell * CombatWindup.SoldierTell : 1f;
        public static float SoldierRecovery => Active ? Row.soldierRecovery * CombatWindup.SoldierRecovery : 1f;
        public static float Lock => Active ? Row.lock_ : 1f;                                      // x on the impact lock of the leader's landed blows
        public static float EaseIn => Active && Index != 0 ? Row.easeIn : MeleeFeel.EaseIn;
        public static float EaseOut => Active && Index != 0 ? Row.easeOut : MeleeFeel.EaseOut;
        public static float JabTell(float pace) => pace <= 1.001f ? 0f : (Active ? Row.jabTell : OwnJabTable.MethodicalTell);
        public static float JabRecovery => Active ? Row.jabRecovery : OwnJabTable.MethodicalRecovery;

        public static float Rec(float recovery) => Active ? BlowTempoTable.Recovery(Row, recovery) * CombatWindup.LeaderRecovery : recovery;

        // A leader's tell and recovery (seconds, already scaled by CombatTempo) as the preset has them; the settle is added to blows that connect with a body (every blow of the leader).
        public static void Dress(ref float tell, ref float recovery)
        {
            if (!Active) return;
            tell *= Row.tell * CombatWindup.LeaderTell; recovery = BlowTempoTable.Recovery(Row, recovery) * CombatWindup.LeaderRecovery;
        }

        public const string Help = "Blow tempo: how heavy the blows feel. Weighty gives a longer wind-up, a firmer contact and a pause after it; Methodical is the earlier pace; Heavy is slower still.";
    }
}
