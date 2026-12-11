using Ancient.Core;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Combat
{
    // "Impact effects" (the Options page, F7): how much of a blow is felt and seen. It replaces F7's all-in-one switch for shake, flashes and hit-stop with three levels.
    //   Full     everything: the camera shakes, kicks and narrows at a blow, the screen flashes red when the leader is hurt, the two bodies of a blow freeze for a moment, sparks, dust and BLOOD.
    //   Reduced  for anyone a lot of movement unsettles, or who would rather not see blood: half the shake, no field-of-view punch, no kick, no dolly, the freeze halved, half the red flash;
    //            sparks and dust but no blood.
    //   Off      none of it (as F7 off was): no shake, no flash, no freeze, no sparks, dust or blood of the blows. Off in automated runs.
    // It is the player's own screen only (nothing of it is in the simulation or the snapshots).
    public enum ImpactLevel { Off = 0, Reduced = 1, Full = 2 }

    public static class ImpactSetting
    {
        const string Key = "ancient.impact";
        static int level = -1;

        public static ImpactLevel Level
        {
            get
            {
                if (level < 0)
                {
                    // Read when first needed (Unity refuses PlayerPrefs inside a component's constructor). Batch runs are Off (the camera stays still for the tests); a player who had turned F7 off keeps it off.
                    if (Application.isBatchMode) level = (int)(Switches.PlayProfile ? ImpactLevel.Full : ImpactLevel.Off);          // (the play profile: a fresh install's Full)
                    else if (PlayerPrefs.HasKey(Key)) level = Mathf.Clamp(PlayerPrefs.GetInt(Key), 0, 2);
                    else level = PlayerPrefs.GetInt("ancient.shake", 1) == 1 ? (int)ImpactLevel.Full : (int)ImpactLevel.Off;
                }
                return (ImpactLevel)level;
            }
            set { level = (int)value; }
        }

        // Full to Reduced to Off and round again; remembered. Returns the new level.
        public static ImpactLevel Cycle()
        {
            Level = Level == ImpactLevel.Full ? ImpactLevel.Reduced : Level == ImpactLevel.Reduced ? ImpactLevel.Off : ImpactLevel.Full;
            if (Level == ImpactLevel.Off) CameraShake.Clear();
            PlayerPrefs.SetInt(Key, (int)Level);
            PlayerPrefs.SetInt("ancient.shake", Level == ImpactLevel.Off ? 0 : 1);          // (the old key, for a build that reads it)
            return Level;
        }

        public static bool Any => Level != ImpactLevel.Off;
        public static bool Full => Level == ImpactLevel.Full;
        public static bool Blood => Level == ImpactLevel.Full;
        public static float ShakeScale => Level == ImpactLevel.Full ? 1f : Level == ImpactLevel.Reduced ? 0.5f : 0f;
        public static float FreezeScale => Level == ImpactLevel.Full ? 1f : Level == ImpactLevel.Reduced ? 0.5f : 0f;
        public static float FlashScale => Level == ImpactLevel.Full ? 1f : Level == ImpactLevel.Reduced ? 0.5f : 0f;

        public static string Name => Level == ImpactLevel.Full ? "full" : Level == ImpactLevel.Reduced ? "reduced" : "off";
        // The state shown beside the Options row, and the line for the toast and the help.
        public static string Describe => Level == ImpactLevel.Full ? "full, with blood" : Level == ImpactLevel.Reduced ? "reduced, no blood" : "off";
        public const string Help = "Impact effects (F7 or Options): Full shakes the view, flashes the screen red when you are hurt, holds the two fighters for a moment at a blow and shows sparks, dust and blood; Reduced is gentler (half the shake and flash, a shorter hold, no blood); Off has none of it.";
    }
}
