using Ancient.Core;
using System;
using System.Collections.Generic;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // The clip packs as ONE table (docs/plans/anim-pipeline-streamline.md, stage A1). A clip that is not in the base library belongs to a pack: a folder that is loaded the first time one of its clips is
    // asked for. Three places asked every pack the same questions in three hand-written chains: HumanoidBody.Clip (whose clip is this, load it), ActionClips (which names can be played as actions) and
    // BuildActions (does this clip stand on its own feet). A pack is now one row here, and the three walk the rows. The lookup rows are in the order the chain had (the first pack that claims a name loads
    // it); the rows without a lookup only list names or say which are whole-body. Adding a pack is one row.
    //   ANCIENT_CLIP_TABLE=0 is the three old chains, kept for one release. The smoke section `cliptable` checks that both give the same list, the same whole-body answer and the same clip for every name.
    // A pack lists its names WHATEVER its own switch says unless listing them is itself the feature (the lesson of 2026-12-08: a section that turns a pack on after the first body is made must still be able
    // to play it); the rows below keep each pack's rule as it was.
    public partial class HumanoidBody
    {
        public static bool ClipTableOn = Switches.Bool("ANCIENT_CLIP_TABLE", true, true);

        internal sealed class ClipPack
        {
            public string name;
            public Func<string, bool> has;                 // is this clip the pack's (null: the pack is found by the base lookup, it only lists or classifies)
            public Action<string> ensure;                  // load the pack (or the part of it that holds the clip)
            public Func<string, bool> wholeBody;           // does the clip play on the whole body (null: none of the pack's does)
            public Action<List<string>> list;              // add the names that can be played as actions (null: none)
        }

        static ClipPack[] clipPacks;
        internal static ClipPack[] ClipPacks => clipPacks ??= new[]
        {
            // ---- the lookup rows, in the order HumanoidBody.Clip asked them
            new ClipPack { name = "MeshyGap", has = MeshyGapClips.Has, ensure = _ => MeshyGapClips.Ensure(), list = MeshyGapClips.AddActions },
            new ClipPack { name = "Guns", has = GunClips.InGunFolder, ensure = _ => GunClips.Ensure() },
            new ClipPack { name = "Ual2", has = Ual2Clips.Has, ensure = _ => Ual2Clips.Ensure(), wholeBody = Ual2Stands, list = all => { if (Ual2Clips.On) all.AddRange(Ual2Clips.Wired); } },
            new ClipPack { name = "AnimSwaps", has = AnimSwaps.Has, ensure = _ => AnimSwaps.EnsureMoves(), wholeBody = AnimSwaps.WholeBody, list = AnimSwaps.AddActions },
            new ClipPack { name = "Townsfolk", has = TownsfolkClips.Has, ensure = _ => TownsfolkClips.Ensure(), wholeBody = TownsfolkClips.Has,
                           list = all => { if (TownsfolkClips.On) all.AddRange(TownsfolkClips.ClipNames()); if (TownsfolkClips.On && TownsfolkClips.WorkOn) all.AddRange(TownsfolkClips.WorkNames); } },
            new ClipPack { name = "Everyday", has = EverydayClips.Has, ensure = EverydayClips.Ensure, wholeBody = EverydayClips.WholeBody, list = EverydayClips.AddActions },
            new ClipPack { name = "VillageLife", has = VillageLifeClips.Has, ensure = VillageLifeClips.Ensure, wholeBody = VillageLifeClips.WholeBody, list = VillageLifeClips.AddActions },
            new ClipPack { name = "OwnMocap", has = OwnMocapClips.Has, ensure = _ => OwnMocapClips.Ensure(), list = all => all.AddRange(OwnMocapClips.All) },
            new ClipPack { name = "MeleeMocap", has = MeleeMocap.Has, ensure = MeleeMocap.Ensure, wholeBody = MeleeMocap.WholeBody, list = MeleeMocap.AddActions },
            new ClipPack { name = "CombatExtras", has = CombatExtras.IsPackClip, ensure = _ => CombatExtras.EnsurePack(), wholeBody = CombatExtras.WholeBody, list = CombatExtras.AddActions },
            new ClipPack { name = "Yummy", has = n => YummyPack.On && YummyPack.Has(n), ensure = _ => YummyPack.Ensure(), wholeBody = YummyPack.WholeBody, list = YummyPack.AddActions },
            new ClipPack { name = "Rider", has = Ancient.Combat.LeaderMountClip.Has, ensure = _ => RiderClips.Ensure(), wholeBody = Ancient.Combat.LeaderMountClip.Has, list = all => all.AddRange(Ancient.Combat.LeaderMountClip.All) },
            new ClipPack { name = "CombatClips", has = CombatClips.Has, ensure = CombatClips.Ensure, wholeBody = CombatClips.WholeBody, list = CombatClips.AddActions },
            // ---- the rows that only list or classify (their clips are in the base lookup or in a pack above)
            new ClipPack { name = "MocapSet", wholeBody = MocapSet.WholeBody, list = MocapSet.AddActions },
            new ClipPack { name = "SkillCast", list = SkillCastClip.AddActions },
            new ClipPack { name = "PackAttacks", list = Ancient.Combat.PackAttacks.AddActions },
            new ClipPack { name = "YummyEmotes", wholeBody = YummyEmotes.WholeBody, list = YummyEmotes.AddActions },
            new ClipPack { name = "Ual2Sword", list = all => { if (Ual2Clips.On && Ancient.Combat.Ual2Sword.On) all.AddRange(Ancient.Combat.Ual2Sword.AllClips()); } },
            new ClipPack { name = "ChildrenGames", wholeBody = ChildrenGamesRules.IsClip },
        };

        static bool Ual2Stands(string clipName) { if (ual2Whole == null) ual2Whole = new HashSet<string>(Ual2Clips.WholeBody); return ual2Whole.Contains(clipName); }

        /// <summary>The first pack that claims the clip loads it. False when no pack does (the clip is the base library's, or nobody's).</summary>
        static bool PackLoad(string clipName)
        {
            var packs = ClipPacks;
            for (int i = 0; i < packs.Length; i++)
            {
                var p = packs[i];
                if (p.has == null || !p.has(clipName)) continue;
                p.ensure(clipName);
                return true;
            }
            return false;
        }

        /// <summary>The name of the pack that claims the clip (null: none).</summary>
        internal static string PackOf(string clipName)
        {
            foreach (var p in ClipPacks) if (p.has != null && p.has(clipName)) return p.name;
            return null;
        }

        /// <summary>Does any pack say the clip plays on the whole body (the base library's own are HumanoidBody.FullBody).</summary>
        static bool PackWholeBody(string clipName)
        {
            var packs = ClipPacks;
            for (int i = 0; i < packs.Length; i++) if (packs[i].wholeBody != null && packs[i].wholeBody(clipName)) return true;
            return false;
        }

        /// <summary>Every pack's action names, added to the list.</summary>
        static void PackActions(List<string> all)
        {
            foreach (var p in ClipPacks) p.list?.Invoke(all);
        }

#if UNITY_EDITOR
        // For the section `cliptable`: the action list as the table or as the old chain makes it (the list in use is left as it was), and the two whole-body answers.
        internal static string[] ActionListFor(bool table)
        {
            bool was = ClipTableOn; var keep = actionClips;
            ClipTableOn = table; actionClips = null;
            var made = ActionClips;
            actionClips = keep; ClipTableOn = was;
            return made;
        }
        internal static bool WholeBodyFor(string clipName, bool table) => FullBody.Contains(clipName) || (table ? PackWholeBody(clipName) : WholeBodyChain(clipName));
#endif
    }
}
