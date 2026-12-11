using Ancient.Core;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // Variety in the sword attack rotation from the Meshy gap clips (MeshyGapClips.cs): of every six swings one is the overhead cut and one the low thrust (each fighter's count is his own). Only when the clip is imported.
    // Switch ANCIENT_MESHY_ATTACK_VARIETY (on in play, off in a batch run so recorded counts do not move); also needs ANCIENT_MESHY_GAP_ANIMS.
    public static class MeshyAttackVariety
    {
        public static bool On = Switches.Bool("ANCIENT_MESHY_ATTACK_VARIETY", true, false);
        // The two Meshy blows are blow takes like the mocap's: a whole-body clip with no shield-guard override of the left arm, and the shield hand's blow rules apply (HumanoidBody.BlowLayer, BlowClipPlaying). Before this they played in the upper layer as a plain action: the sword arm went up and held, the shield arm was shoved forward by the guard.
        public static bool IsBlow(string clip) => clip == "Meshy_OverheadCut" || clip == "Meshy_LowThrust";
        public static string ClipFor(uint swing) => (swing % 6u) == 2u ? "Meshy_OverheadCut" : (swing % 6u) == 5u ? "Meshy_LowThrust" : null;
        public static string Pick(uint swing)
        {
            if (!On || !MeshyGapClips.On) return null;
            string pick = ClipFor(swing);
            if (pick == null) return null;
            MeshyGapClips.Ensure();
            return HumanoidBody.Clip(pick) != null ? pick : null;
        }
    }
}
