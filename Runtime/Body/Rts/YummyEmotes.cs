using System.Collections.Generic;
using Ancient.Core;
using UnityEngine;

namespace Ancient.Rts
{
    // Six clips of the bought Yummy Games sword-and-shield pack that no code played (docs/plans/unused-assets-2026-11-25.md, owned-animations survey 2026-11-29): the heal loop, the emote loop and four taunts, all in
    // place (IP_). They were moved out of Resources on 2026-11-24 and are back in Assets/ThirdParty/Yummy260/Resources/Yummy260 now that something plays them: a medic's heal loop while he mends (MedicTend) and a
    // cheer for the men of a team that wins or takes a place (VictoryCheer). They live in the pack's folder, so HumanoidBody.Clip finds them through YummyPack and they follow ANCIENT_COMBAT_PACK.
    // Whole-body actions: they play only on a body that stands still (Play), never over a walk. Local to a machine: nothing here is saved or sent.
    public static class YummyEmotes
    {
        public static readonly string[] All = { EmoteRules.HealLoop, EmoteRules.EmoteLoop, "IP_taunt_01", "IP_Taunt_02", "IP_taunt_03", "IP_taunt_04" };

        // Listed in every body's action layers (without loading) whatever the switches say, as the other packs' lists are.
        public static void AddActions(List<string> all) { all.AddRange(All); }
        public static bool WholeBody(string clip) => System.Array.IndexOf(All, clip) >= 0;

        // Plays `clip` on this body from `phase` (0 to 0.5 of the clip) to its end, if it stands still near the camera and is free. True when it began.
        // (A unit's: Rts/UnitEmotes.cs checks the man first.)
        public static bool PlayOn(HumanoidBody body, string clip, float phase = 0f)
        {
            if (body == null || !YummyPack.On) return false;
            if (body.IsMounted || !body.NearCamera || body.Speed > 0.4f || body.Acting) return false;
            var c = HumanoidBody.Clip(clip);
            if (c == null) return false;
            phase = Mathf.Clamp(phase, 0f, 0.5f);
            return body.Play(clip, c.length * (1f - phase), false, phase, 1f);
        }
    }
}
