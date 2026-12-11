using System.Collections.Generic;
using Ancient.Combat;
using Ancient.Core;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // A wound by the side of the blow (Combat/HitSideRules.cs, ANCIENT_HIT_SIDE). BodyVisuals says which side the blow came from as it classifies it (HitSideAsk, BodyVisuals.Duel); the wound clip asked for
    // in the same frame is then swapped for its copy for that side in Play, after the bought pack's swap, so the duel rules, the tests and the pictures keep the names they knew (the same way
    // HumanoidBody.YummyActions swaps). The copies are made by Editor/HitSideBake.cs; until they are in Resources/HitSides nothing is swapped. The additive wound of a man in a blow or on the move
    // (HumanoidBody.Additive) is not touched: there the springs carry the side (HumanoidBody.SoldierSprings).
    public partial class HumanoidBody
    {
        public static bool HitSideOn = Switches.Bool("ANCIENT_HIT_SIDE", true, false);
        public static long HitSideSwaps;                    // for the tests: wounds swapped, all bodies
        public string LastHitSideClip;                      // this body's last swapped wound
        public const float HitSideAskLasts = 0.1f;          // seconds a side told stays good (the wound is asked for in the same frame)

        static bool hitSideLoaded;
        HitDir hitSideDir;
        float hitSideAt = -9f;

        public void HitSideAsk(HitDir d) { hitSideDir = d; hitSideAt = Time.time; }

        // The copies' names join the action list whatever the switch says and whether or not they are baked yet (a name with no clip is never played).
        static void HitSideList(List<string> all) { all.AddRange(HitSideRules.All); }

        static void HitSideEnsure()
        {
            if (hitSideLoaded) return;
            hitSideLoaded = true;
            LoadClips();
            foreach (var c in Resources.LoadAll<AnimationClip>(HitSideRules.Folder)) if (c != null && HitSideRules.Is(c.name)) clipsByName[c.name] = c;
        }

        public static bool HitSideBaked(string copy) { HitSideEnsure(); return copy != null && clipsByName.ContainsKey(copy); }

        string HitSideSwap(string clip, bool hold)
        {
            if (!HitSideOn || hold || mounted || Time.time - hitSideAt > HitSideAskLasts) return clip;
            string to = HitSideRules.For(clip, hitSideDir);
            if (to == null || !HitSideBaked(to) || !(fullCh.index.ContainsKey(to) || upperCh.index.ContainsKey(to))) return clip;
            hitSideAt = -9f;
            LastHitSideClip = to; HitSideSwaps++;
            return to;
        }
    }
}
