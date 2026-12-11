using UnityEngine;

namespace Ancient.Rts
{
    // The bought pack's wounds and block impacts in the places of the sword stance's (Rts/YummyPack.cs): a man with a drawn sword in Combat who takes a blow plays the pack's get-hit by the direction it came from, one who
    // turns a blow on his shield the pack's blocking get-hit. They are asked for under the old names (Sword_Impact1..3, Hit_Chest, Hit_Head, Sword_Block) and swapped here, so BodyVisuals, the duel rules, the stand
    // reactions (whole body while he stands, HumanoidBody.StandReact: the pack's names are reactions too) and the pictures all see what they saw. The clips are time-warped to the length the old one was played for.
    public partial class HumanoidBody
    {
        int yummyVar, yummyDown = 1;

        string YummySwap(string clip, bool hold, ref float from, ref float to)
        {
            if (!YummyPack.On || mounted) return clip;
            if (YummyPack.DeathsOn && stance == Stance.Sword)
            {
                string d = null;
                if (hold && clip.StartsWith("Sword_Death")) d = YummyPack.Deaths[yummyVar++ & 3];                       // (falls on the pack's deaths, held on the last frame)
                else if (hold && clip == "Hit_Knockback") { yummyDown = yummyVar++ & 3; d = YummyPack.Deaths[yummyDown]; }          // (thrown down: the same fall, and the get-up of the same take)
                else if (!hold && clip == "LayToIdle") d = YummyPack.GetUps[yummyDown];
                if (d != null && Clip(d) != null && (fullCh.index.ContainsKey(d) || upperCh.index.ContainsKey(d))) return d;
            }
            if (hold || stance != Stance.Sword || ready != Readiness.Combat) return clip;
            string to2 = PackHitFor(clip);          // (the table is in HumanoidBody.Additive)
            if (to2 == null && clip == "Sword_Block") to2 = "IP_blocking_get_hit_0" + (1 + (yummyVar++ & 3));
            if (to2 == null || Clip(to2) == null || !(fullCh.index.ContainsKey(to2) || upperCh.index.ContainsKey(to2))) return clip;
            from = 0f; to = 1f;
            return to2;
        }
    }
}
