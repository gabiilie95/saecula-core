using System.Collections.Generic;
using Ancient.Data;

namespace Ancient.Items
{
    // The leader's item bar and the effects that run from his items (docs/ITEMS_AND_SHOPS.md 5.1): four places that each hold the KEY of a usable item (keys 7, 8, 9, 0), and the book of what is running and what
    // cools (EffectBook). Both are plain data that belong to the leader, not to his body, so a fall and a return keep them. The bar shows how many are left by asking the bag, so a place whose item has run out
    // stays bound (empty and dim) and lights up again when another piece arrives.
    public partial class Inventory
    {
        public readonly EffectBook fx = new EffectBook();
        readonly string[] barKeys = { "", "", "", "" };

        public string BarKeyAt(int slot) => slot >= 0 && slot < barKeys.Length ? barKeys[slot] : "";
        public ItemDef BarItem(int slot) { string k = BarKeyAt(slot); return string.IsNullOrEmpty(k) ? null : ItemCatalog.Get(k); }

        public int BarSlotOf(string key)
        {
            if (string.IsNullOrEmpty(key)) return -1;
            for (int i = 0; i < barKeys.Length; i++) if (barKeys[i] == key) return i;
            return -1;
        }

        // Puts a usable item in a place (it leaves any other place it was in: an item has one).
        public bool Bind(int slot, ItemDef item)
        {
            if (slot < 0 || slot >= barKeys.Length || !ItemUse.Usable(item)) return false;
            int other = BarSlotOf(item.key);
            if (other >= 0 && other != slot) barKeys[other] = "";
            barKeys[slot] = item.key;
            return true;
        }

        public void Unbind(int slot) { if (slot >= 0 && slot < barKeys.Length) barKeys[slot] = ""; }

        // A consumable that comes into the bag and is on no place yet takes the first free one (when all four are bound it waits for the player to change one: CycleBar).
        void AutoBind(ItemDef item)
        {
            if (item == null || item.kind != ItemKind.Consumable || !ItemUse.Usable(item) || BarSlotOf(item.key) >= 0) return;
            for (int i = 0; i < barKeys.Length; i++) if (barKeys[i].Length == 0) { barKeys[i] = item.key; return; }
        }

        // The right button on a place: the next usable consumable in the bag that is on no other place, and after the last of them an empty place.
        public void CycleBar(int slot)
        {
            if (slot < 0 || slot >= barKeys.Length) return;
            var cand = new List<ItemDef>();
            for (int i = 0; i < bag.Count; i++)
            {
                var it = bag[i];
                if (it == null || it.kind != ItemKind.Consumable || !ItemUse.Usable(it) || cand.Contains(it)) continue;
                int at = BarSlotOf(it.key);
                if (at >= 0 && at != slot) continue;
                cand.Add(it);
            }
            int cur = -1;
            for (int i = 0; i < cand.Count; i++) if (cand[i].key == barKeys[slot]) { cur = i; break; }
            int next = cur + 1;
            barKeys[slot] = next < cand.Count ? cand[next].key : "";
        }

        public void ClearBar() { for (int i = 0; i < barKeys.Length; i++) barKeys[i] = ""; }

        public string[] BarKeysCopy() => (string[])barKeys.Clone();

        // The places as a leader file or a save has them (a key this build does not know stays as it was, and is written back).
        public void SetBar(string[] keys)
        {
            ClearBar();
            if (keys == null) return;
            for (int i = 0; i < barKeys.Length && i < keys.Length; i++) barKeys[i] = keys[i] ?? "";
        }
    }
}
