using Ancient.Data;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Combat
{
    // Which pose a raised guard takes (owner, 2026-11-20: "melee only no shield block animation"). PURE: the choice per weapon and shield, and the numbers of the parry, no engine behaviour
    // (tools/purelogic, area `blockstyle`). The shield's own pose (Sword_Block, the board raised on the left arm) is only right with a board on that arm; without one the left arm hung up empty.
    //   Shield     a shield on the arm: the pack's block and the board raised (as it always was)
    //   Fist       the weapon away: both fists (CommanderController.LeaderFeel3)
    //   Parry      a one-handed blade: the blade held high across the body, the free hand back and low
    //   Shaft      a spear (or javelin) in both hands: the shaft held across the body
    //   Axe        an axe in the two-handed style: the pack's own Axe_BlockIdle (both fists on the haft)
    //   Haft       an axe in one hand with no shield: the haft held across the body in both hands, as the spear's shaft (the pack's block raised an open palm)
    //   Brace      the two-handed falx: the great sword pack's brace (set by the stance, nothing played here)
    //   Plain      a tool or a bow: nothing special (the old Sword_Block, as before)
    public enum BlockPose { Shield, Fist, Parry, Shaft, Axe, Brace, Plain, Haft }

    public static class BlockStyle
    {
        public static bool On = Switches.Raw("ANCIENT_NOSHIELD_BLOCK") != "0";

        // The clip slot for a take the owner may film ("sword block without shield"): when a clip of this name exists it plays for a Parry and the code layer stands down.
        public const string ClipSlot = "BlockNoShield";

        public static BlockPose Choose(WeaponKind weapon, bool shieldOnArm, bool sheathed, bool twoHandStyle)
        {
            if (sheathed) return BlockPose.Fist;
            if (shieldOnArm) return BlockPose.Shield;
            if (!On) return BlockPose.Plain;
            switch (weapon)
            {
                case WeaponKind.Gladius: case WeaponKind.LongSword: case WeaponKind.CelticSword: case WeaponKind.Falcata: return BlockPose.Parry;
                case WeaponKind.Falx: return twoHandStyle ? BlockPose.Brace : BlockPose.Parry;
                case WeaponKind.Axe: return twoHandStyle ? BlockPose.Axe : BlockPose.Haft;
                case WeaponKind.Spear: case WeaponKind.Javelin: return BlockPose.Shaft;
                default: return BlockPose.Plain;
            }
        }

        // Where the hands go, in the body's own frame at scale 1 (x right, y up, z forward), and the way the weapon points (its tip), per pose. Left: the free hand, back and low (a one-handed
        // blade) or on the shaft (a spear).
        // (owner, rc12: the blade must be IN FRONT, hilt at chest height 35 to 45 cm before the breastbone, edge to the foe, tip up and to his left; the free hand relaxed, the elbow bent about 90 degrees,
        // hand near the belly a little forward. The blade's tip is its local +Z: UnitArt.Gladius builds the blade along +Z with the pommel at -Z.)
        // (owner, 2026-12-07, shown the audit's pictures of the rc12 pose: "Both, as you propose": the blade raised to cover the head, the sword arm further out, the free hand back and low.
        // ANCIENT_PARRY_HIGH, on in play: the hilt at the collar bone half a metre before the body, the blade steeper so its point is over the helmet on his left, the free hand by the left hip a
        // little behind. Off: the rc12 numbers. A spear's and an axe's hold are not touched.)
        public static bool ParryHigh = Switches.Bool("ANCIENT_PARRY_HIGH", true, false);
        static bool High(BlockPose p) => ParryHigh && p == BlockPose.Parry;
        public static Vector3 RightHandAt(BlockPose p) => IsHold(p) ? new Vector3(0.17f, 1.30f, 0.36f) : High(p) ? new Vector3(0.10f, 1.44f, 0.50f) : new Vector3(0.08f, 1.32f, 0.42f);
        public static Vector3 LeftHandAt(BlockPose p) => IsHold(p) ? new Vector3(-0.30f, 1.42f, 0.40f) : High(p) ? new Vector3(-0.26f, 0.98f, -0.06f) : new Vector3(-0.20f, 1.12f, 0.24f);
        public static Vector3 BladeDir(BlockPose p) => IsHold(p) ? new Vector3(-0.90f, 0.30f, 0.30f).normalized : High(p) ? new Vector3(-0.62f, 0.74f, 0.25f).normalized : new Vector3(-0.70f, 0.55f, 0.45f).normalized;
        // (owner, 2026-12-07, after the raised parry: "single sword block should have both hands holding the handle I feel like". ANCIENT_PARRY_TWO_HANDS, on in play: the free hand comes onto the
        // hilt behind the sword hand, its fist on the pommel end (a gladius' grip is one hand long, so the second hand closes on the pommel, not beside the first), and the hilt is held nearer the
        // middle of the body so both arms stay bent. Off: the free hand back by the hip, the hilt where the raised parry has it. A spear's and an axe's hold are not touched.)
        public static bool ParryTwoHands = Switches.Bool("ANCIENT_PARRY_TWO_HANDS", true, false);
        public static bool SecondOnHilt(BlockPose p) => ParryTwoHands && p == BlockPose.Parry;
        public const float SecondHandBack = 0.09f;          // metres at full height from the sword hand's grip back along the hilt to the middle of the second fist
        public static Vector3 HiltAt(BlockPose p) => SecondOnHilt(p) ? new Vector3(0.02f, 1.40f, 0.42f) : RightHandAt(p);
        public const float ArmWeight = 0.85f;          // the arms are blended over the clip's, so the clip's shoulders keep moving (not a locked arm)
        public const float SwayMetres = 0.012f;       // a small breathing sway on the hands
        public static bool IsHold(BlockPose p) => p == BlockPose.Shaft || p == BlockPose.Haft;          // (both hands on the weapon)
    }
}
