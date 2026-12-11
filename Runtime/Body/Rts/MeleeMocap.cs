using System.Collections.Generic;
using Ancient.Core;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // Real motion capture in the fighting slots (feature/melee-mocap; the owner, 2026-11-25: "wire the new animation packs into the unified on-foot combat system", mocap clips first). Three packs:
    //   Kevin Iglesias, Human Melee Animations and Human Throwing Animations (the male clips, Assets/ThirdParty/KevinIglesias/Resources/KevinIglesiasMelee, imported Humanoid by their own metas), and
    //   YashMakesGames' Roman Legionary Animation Pack (Assets/ThirdParty/YashMakesGames/Resources/YashLegionary: the block and death takes of the solo legionary, both for the Roman soldier with a shield).
    // What each does, all through the existing hooks (BodyVisuals.MeleeMocap.cs):
    //   deaths          an armed man falls on one of Kevin Iglesias' death takes (CombatDeath01-06, Death02), a Roman with shield and sword also on the legionary pack's victim takes
    //   wounds          a stagger plays CombatDamage01/02 in place of the Mixamo/UAL hit
    //   parry and block a blow turned on the guard plays the take of the weapon in hand: ParryPolearm for a spear, Parry1H for one hand, Parry2H for two, BlockShield for a man with a shield on the arm (the Roman
    //                   shield-and-sword man: the legionary pack's Slash/Thrust blocks)
    //   the spear       a man thrusting on the polearm clip (CombatExtras) takes one of Kevin Iglesias' three polearm thrusts by his own count, each with its own measured contact (the windows below)
    //   the throw       a javelin or pilum thrown on ThrowSpear01/02 (right hand), released at the clip's own release (the windows below)
    // One switch, ANCIENT_MELEE_MOCAP: on in play, off in a batch run unless it is 1. Off: none of it is asked for and every place keeps the old motion; the clips are listed in the action layers whatever the
    // switch says and read the first time one is needed. Cosmetic and local (nothing here is read by the sim); a table lookup per blow, no allocation.
    public static class MeleeMocap
    {
        public static bool On = Switches.Bool("ANCIENT_MELEE_MOCAP", true, false);
        public const string Folder = "KevinIglesiasMelee", LegionFolder = "YashLegionary";

        public static readonly string[] Deaths = { "HumanM@CombatDeath01", "HumanM@CombatDeath02", "HumanM@CombatDeath03", "HumanM@CombatDeath04", "HumanM@CombatDeath05", "HumanM@CombatDeath06", "HumanM@Death02" };
        public static readonly string[] Damages = { "HumanM@CombatDamage01", "HumanM@CombatDamage02" };
        public const string Dodge = "HumanM@Dodge01", Stun = "HumanM@Stun01";
        public const string ParrySpear = "HumanM@ParryPolearm01 - Hit", Parry2H = "HumanM@Parry2H01 - Hit", ParryShield = "HumanM@BlockShield01 - Hit";
        public static readonly string[] Parry1H = { "HumanM@Parry1H01_R - Hit", "HumanM@Parry1H01_L - Hit" };
        public static readonly string[] Loops = { "HumanM@ParryPolearm01 - Loop", "HumanM@Parry2H01 - Loop", "HumanM@BlockShield01 - Loop", "HumanM@Parry1H01_R - Loop", "HumanM@Parry1H01_L - Loop", "HumanM@CombatEnterPolearm01", "HumanM@CombatExitPolearm01" };
        public static readonly string[] Throws = { "HumanM@ThrowSpear01_R", "HumanM@ThrowSpear02_R" };
        public static readonly string[] ThrowHolds = { "HumanM@ThrowSpear01_R - Hold", "HumanM@ThrowSpear02_R - Hold" };
        // The polearm attacks: the first is the combat extras' own (Rts/CombatExtras.cs, its folder), the other three are in this pack's.
        public static readonly string[] SpearAttacks = { CombatExtras.PolearmThrust, "HumanM@AttackPolearm02", "HumanM@AttackPolearm03" };          // (AttackPolearm04 is a back-hand swing, hands behind the hips at its contact: imported, not used as a thrust)
        // The Roman Legionary pack's solo take pairs: the one who blocks and the one who falls to the same blow.
        public static readonly string[] LegionBlocks = { "Slash_1_Block", "Slash_2_Block", "Slash_3_Block", "Slash_4_Block", "Thrust_1_Block", "Thrust_2_Block", "Thrust_3_Block" };
        public static readonly string[] LegionDeaths = { "Slash_1,2_Death", "Slash_3_Death", "Slash_4_Death", "Thrust_1_Death", "Thrust_2_Death", "Thrust_3_Death" };

        // Where in each clip the blow lands (from, contact, to; fractions of the clip), measured by the smoke section `mmaudit` (MMWIN lines) and kept here. A clip with no row plays whole.
        public static readonly Dictionary<string, Vector3> Windows = new Dictionary<string, Vector3>
        {
            // contact: the hands' furthest reach forward (MMWIN, smoke section mmaudit), from 0.22 of the clip before it to 0.5 after, as the first thrust's own window (CombatExtras.ThrustWindow) spans
            ["HumanM@AttackPolearm02"] = new Vector3(0.06f, 0.28f, 0.78f), ["HumanM@AttackPolearm03"] = new Vector3(0.17f, 0.39f, 0.89f),
            // contact: the right hand's fastest instant (the release); from 0.45 s before it to 0.65 s after
            ["HumanM@ThrowSpear01_R"] = new Vector3(0.28f, 0.47f, 0.75f), ["HumanM@ThrowSpear02_R"] = new Vector3(0.26f, 0.47f, 0.77f),
        };

        static HashSet<string> all;
        static HashSet<string> Names()
        {
            if (all != null) return all;
            all = new HashSet<string>();
            foreach (var l in new[] { Deaths, Damages, Parry1H, Loops, Throws, ThrowHolds, LegionBlocks, LegionDeaths }) foreach (var n in l) all.Add(n);
            all.Add(Dodge); all.Add(Stun); all.Add(ParrySpear); all.Add(Parry2H); all.Add(ParryShield);
            for (int i = 1; i < SpearAttacks.Length; i++) all.Add(SpearAttacks[i]);
            return all;
        }
        public static bool Has(string name) => name != null && Names().Contains(name);
        static bool IsLegion(string name) { foreach (var n in LegionBlocks) if (n == name) return true; foreach (var n in LegionDeaths) if (n == name) return true; return false; }

        static bool kiLoaded, legionLoaded;
        // The clips join the lookup the first time one is asked for (the folders are lazy: the library at start-up does not carry them).
        public static void Ensure(string name)
        {
            if (IsLegion(name)) { if (legionLoaded) return; legionLoaded = true; using (CoreWatch.Watch("load the legionary pack", 40)) HumanoidBody.AddClips(LegionFolder); return; }
            if (kiLoaded) return;
            kiLoaded = true;
            using (CoreWatch.Watch("load the melee mocap", 60)) HumanoidBody.AddClips(Folder);
        }

        // Listed in every body's action layers.
        public static void AddActions(List<string> all) { foreach (var n in Names()) all.Add(n); }

        // The whole-body takes: the falls, the dodge and the stun. The wounds, parries and blocks are over the legs (and over the whole body for a man standing: HumanoidBody.IsStandReactClip).
        public static bool WholeBody(string clip)
        {
            if (clip == Dodge || clip == Stun) return true;
            foreach (var n in Deaths) if (n == clip) return true;
            foreach (var n in LegionDeaths) if (n == clip) return true;
            return false;
        }
        public static bool IsReaction(string clip)
        {
            if (clip == null || !Has(clip)) return false;
            foreach (var n in Damages) if (n == clip) return true;
            foreach (var n in Parry1H) if (n == clip) return true;
            foreach (var n in LegionBlocks) if (n == clip) return true;
            return clip == ParrySpear || clip == Parry2H || clip == ParryShield;
        }

        public static Vector3 Window(string clip) => Windows.TryGetValue(clip, out var w) ? w : new Vector3(0f, 0.4f, 1f);
        public static T Pick<T>(T[] list, uint salt) => list[(int)(salt % (uint)list.Length)];
    }
}
