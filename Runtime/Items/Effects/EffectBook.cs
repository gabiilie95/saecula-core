using System;
using System.Collections.Generic;
using Ancient.Data;

namespace Ancient.Items
{
    // What is running on the leader from his items, and when each cooldown group is ready (docs/ITEMS_AND_SHOPS.md 3.2). Plain data with no Unity objects in it, and every call takes the time it is asked at, so
    // the rules (how effects meet, expire and are capped) can be tested without a match and without waiting. It lives on the leader's Inventory (the Campaign's, like the bag), so a fall and a return do not give
    // back a spent cooldown. LeaderEffects (the behaviour on his body) feeds it the clock and puts its sums on his body.
    //
    // Fixed arrays, nothing is allocated while it runs. The rules:
    //   * a row that runs for a time is an entry; two entries of the same group and kind never add up (the stronger stands, a second use refreshes the time);
    //   * different entries meet BEST-OF, not as a product: of the damage, speed and stamina rows the best applies, of the resist rows the lowest; armour points add;
    //   * then the hard caps of ItemTuning;
    //   * worn gear can hold rows that always run (a Passive row): they meet the potions the same way.
    public sealed class EffectBook
    {
        public struct Running
        {
            public EffectWhat what;
            public float a, b, seconds;         // the row's numbers (for a HealOver: the share of health and, in `seconds`, the time it is spread over)
            public float until;                 // the time it ends
            public float lastAt;                // the time a HealOver was last paid out to
            public byte group;
            public string itemKey;              // where it came from (the save keeps this and the row, and makes the entry again)
            public int row;
        }

        public ItemEffect[] bonusRows;          // Passive rows that come from no worn piece (the capital's tomes and boons: Rts/Capital/CapitalBonus.cs); folded like a worn piece's, inside the same caps. Null: none.

        public readonly Running[] running = new Running[ItemTuning.MaxRunning];
        public int count;
        readonly float[] readyAt = new float[ItemTuning.Groups];

        // The sums of what runs and what is worn (Resum): 1 for no change. Capped.
        public float damage = 1f, resist = 1f, speed = 1f, staminaRegen = 1f, armor;
        public float nextChange = float.PositiveInfinity;          // when the soonest entry ends

        public bool Any => count > 0;

        // ---- starting and ending entries

        public static Running Make(ItemDef item, int row, float now)
        {
            var fx = item.effects[row];
            return new Running { what = fx.what, a = fx.a, b = fx.b, seconds = fx.seconds, until = now + fx.seconds, lastAt = now, group = fx.group, itemKey = item.key, row = row };
        }

        static bool Stronger(EffectWhat what, float a, float than) => what == EffectWhat.Resist ? a < than : a > than;

        // Starts an entry. The same group and kind already running: the stronger of the two stands and the time is the later of the two. A full book drops the entry that ends first. Returns the place it took.
        public int Start(Running e)
        {
            if (e.group != 0)
                for (int i = 0; i < count; i++)
                {
                    if (running[i].group != e.group || running[i].what != e.what) continue;
                    float until = Math.Max(running[i].until, e.until);
                    if (Stronger(e.what, e.a, running[i].a)) running[i] = e;
                    running[i].until = until;
                    return i;
                }
            if (count == running.Length)
            {
                int soon = 0;
                for (int i = 1; i < count; i++) if (running[i].until < running[soon].until) soon = i;
                running[soon] = e;
                return soon;
            }
            running[count] = e;
            return count++;
        }

        // Takes away every entry whose time is up. True when any went (the sums are worked out again then).
        public bool Expire(float now)
        {
            int kept = 0;
            for (int i = 0; i < count; i++)
                if (running[i].until > now) { if (kept != i) running[kept] = running[i]; kept++; }
            bool any = kept != count;
            for (int i = kept; i < count; i++) running[i] = default;          // (no string held by an entry that is gone)
            count = kept;
            return any;
        }

        public void ClearRunning() { for (int i = 0; i < count; i++) running[i] = default; count = 0; nextChange = float.PositiveInfinity; }

        public void ClearAll() { ClearRunning(); Array.Clear(readyAt, 0, readyAt.Length); damage = resist = speed = staminaRegen = 1f; armor = 0f; }

        // ---- cooldowns

        public float CooldownLeft(byte group, float now) => group == 0 || group >= readyAt.Length ? 0f : Math.Max(0f, readyAt[group] - now);

        public void StartCooldown(byte group, float seconds, float now)
        {
            if (group == 0 || group >= readyAt.Length || seconds <= 0f) return;
            readyAt[group] = now + seconds;
        }

        // ---- the sums

        // Works the sums out again from what runs and from the Passive rows of what is worn. True when any of them changed.
        public bool Resum(float now, Dictionary<EquipSlot, ItemDef> worn)
        {
            float d = 1f, r = 1f, s = 1f, sr = 1f, ar = 0f, soon = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                Fold(running[i].what, running[i].a, ref d, ref r, ref s, ref sr, ref ar);
                if (running[i].until < soon) soon = running[i].until;
            }
            if (worn != null)
                foreach (var item in worn.Values)
                {
                    if (item == null || item.effects == null) continue;
                    for (int k = 0; k < item.effects.Length; k++)
                        if (item.effects[k].when == EffectWhen.Passive) Fold(item.effects[k].what, item.effects[k].a, ref d, ref r, ref s, ref sr, ref ar);
                }
            if (bonusRows != null)
                for (int k = 0; k < bonusRows.Length; k++)
                    if (bonusRows[k].when == EffectWhen.Passive) Fold(bonusRows[k].what, bonusRows[k].a, ref d, ref r, ref s, ref sr, ref ar);
            d = ItemTuning.CapDamage(d); r = ItemTuning.CapResist(r); s = ItemTuning.CapSpeed(s); sr = ItemTuning.CapStaminaRegen(sr); ar = ItemTuning.CapArmor(ar);
            bool changed = !Near(d, damage) || !Near(r, resist) || !Near(s, speed) || !Near(sr, staminaRegen) || !Near(ar, armor);
            damage = d; resist = r; speed = s; staminaRegen = sr; armor = ar; nextChange = soon;
            return changed;
        }

        static bool Near(float x, float y) => Math.Abs(x - y) < 0.0001f;

        static void Fold(EffectWhat what, float a, ref float d, ref float r, ref float s, ref float sr, ref float ar)
        {
            switch (what)
            {
                case EffectWhat.Damage: d = Math.Max(d, ItemTuning.Mul(a)); break;
                case EffectWhat.Resist: r = Math.Min(r, ItemTuning.Mul(a)); break;
                case EffectWhat.Speed: s = Math.Max(s, ItemTuning.Mul(a)); break;
                case EffectWhat.StaminaRegen: sr = Math.Max(sr, ItemTuning.Mul(a)); break;
                case EffectWhat.Armor: ar += ItemTuning.Add(a); break;
            }
        }

        // ---- the save (Rts/Leader.Save.cs): seconds still to run, so that a new process's clock makes no difference

        // What a save keeps: the entries that can be made again from an item and a row (and still have time), and the cooldown groups not yet ready.
        public void Export(float now, List<string> keys, List<int> rows, List<float> left, List<int> cdGroup, List<float> cdLeft)
        {
            for (int i = 0; i < count; i++)
            {
                if (string.IsNullOrEmpty(running[i].itemKey) || running[i].row < 0 || running[i].until <= now) continue;
                keys.Add(running[i].itemKey); rows.Add(running[i].row); left.Add(running[i].until - now);
            }
            for (int g = 1; g < readyAt.Length; g++)
                if (readyAt[g] > now) { cdGroup.Add(g); cdLeft.Add(readyAt[g] - now); }
        }

        // Puts back what Export wrote. An item this build does not know, or a row it no longer has, is left out without a word. The sums are not worked out here (the leader's body does it when it takes them up).
        public void Import(float now, string[] keys, int[] rows, float[] left, int[] cdGroup, float[] cdLeft)
        {
            ClearAll();
            if (keys != null && rows != null && left != null)
                for (int i = 0; i < keys.Length && i < rows.Length && i < left.Length; i++)
                {
                    var item = ItemCatalog.Get(keys[i]);
                    if (item == null || item.effects == null || rows[i] < 0 || rows[i] >= item.effects.Length || left[i] <= 0f) continue;
                    var e = Make(item, rows[i], now);
                    e.until = now + left[i];
                    Start(e);
                }
            if (cdGroup != null && cdLeft != null)
                for (int i = 0; i < cdGroup.Length && i < cdLeft.Length; i++)
                    if (cdGroup[i] > 0 && cdGroup[i] < readyAt.Length && cdLeft[i] > 0f) readyAt[cdGroup[i]] = now + cdLeft[i];
        }
    }
}
