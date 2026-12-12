using UnityEngine;

namespace Ancient.Items
{
    // Every number of the item effects in one place (docs/ITEMS_AND_SHOPS.md 3 and 7), as CombatTuning and AmmoTuning do for theirs. The rows of the consumables (Data/GameDatabase.Items.Consumables.cs) hold the
    // strength of each thing; this holds how many may run at once, how they meet, and the hard caps that no pile of potions and worn charms can pass (the owner, 2026-10-25: buffs are best-of, never a product).
    public static class ItemTuning
    {
        public const int BarSlots = 4;                  // the item bar: keys 7, 8, 9 and 0
        public const int Groups = 8;                    // cooldown groups 0 to 7 (0: none)
        public const int MaxRunning = 8;                // effects running on the leader at once
        public const int MaxHots = 32;                  // allies mending over time at once (an area dressing)
        public const int MaxNear = 48;                  // allies one area effect reaches (the rest are left out)
        public const float TickSeconds = 0.25f;         // mending over time is worked out this often

        // The cooldown groups: a use starts the group's timer for every item in it (a potion shares one with the other potions, as in Warcraft 3).
        public const byte CdNone = 0, CdHeal = 1, CdTonic = 2, CdBuff = 3, CdArmy = 4, CdAmmo = 5;

        // The stack groups of the timed rows: two rows of the same group and kind never add up; the stronger stands and a second use only refreshes the time.
        public const byte GroupHeal = 1, GroupStamina = 2, GroupDamage = 3, GroupResist = 4, GroupSpeed = 5, GroupArmor = 6;

        // One knob for every row's strength at once (1: as the rows say). A multiplier row's gain over 1 is scaled, a row of points or a share is scaled whole.
        public static float EffectScale = 1f;
        public static float Mul(float a) => 1f + (a - 1f) * EffectScale;
        public static float Add(float a) => a * EffectScale;

        // The hard caps. Whatever runs, the leader's blows are never more than this much stronger, a blow on him never this much weaker, and so on.
        public static float DamageCap = 1.5f, ResistFloor = 0.6f, SpeedCap = 1.35f, StaminaRegenCap = 2f, ArmorCap = 30f;

        public static float CapDamage(float m) => Mathf.Min(m, DamageCap);
        public static float CapResist(float m) => Mathf.Max(m, ResistFloor);
        public static float CapSpeed(float m) => Mathf.Min(m, SpeedCap);
        public static float CapStaminaRegen(float m) => Mathf.Min(m, StaminaRegenCap);
        public static float CapArmor(float m) => Mathf.Min(m, ArmorCap);
    }
}
