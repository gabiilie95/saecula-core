using System;

namespace Ancient.Items
{
    // One thing an item does, as a data row (docs/ITEMS_AND_SHOPS.md 2.3). Phase 1 only gives the rows a place to live: every item has none yet, and nothing reads them. The machinery that does (LeaderEffects) is
    // phase 2, and the numbers are tuned then; the names below are the plan's.
    public enum EffectWhen : byte { Use, Passive, Aura, OnHit, OnHurt, OnKill, LowHealth, OnDeath }

    public enum EffectWhat : byte
    {
        Heal, HealOver, Stamina, StaminaRegen, Damage, Resist, Speed, Armor, Regen, Evade, Glance, BlockCost, Parry,
        Poison, Stagger, Sunder, Reflect, LifeOnKill, Morale, Rounds, Cleanse, Revive, Burst,
    }

    [Serializable]
    public struct ItemEffect
    {
        public EffectWhen when;
        public EffectWhat what;
        public float a, b;                  // the magnitude and a second number (a share or points; damage a second; a radius)
        public float seconds;               // how long; 0 is at once (or "while worn" for a Passive)
        public float chance;                // 0 is always, else the roll
        public byte group;                  // effects of one group never stack: the strongest applies (0: its own)
    }
}
