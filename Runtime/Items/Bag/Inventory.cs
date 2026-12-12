using System;
using System.Collections.Generic;
using Ancient.Data;

namespace Ancient.Items
{
    // Plain data object (not a MonoBehaviour) so it persists across scene rebuilds:
    // the Campaign owns it, and each battle's commander just reads it.
    //
    // The bag is a list of cells and each cell a stack (Items/ItemBag.cs). The stack key is the item itself: two pieces are the same stack when they are the same ItemDef. Only what is not gear stacks: a
    // consumable holds the number its row says (5 if it says nothing), a stand-in for an item this build does not know 99. EVERY piece of gear is a cell of its own (the owner, 2026-10-25: forged and worn pieces
    // have a wear and a quality of their own, and three swords are three swords in the bag), so StackLimit of gear is 1 whatever its row says. The bag itself has no limit. Adding merges into the first cell of
    // the item that has room; a drag or a click puts pieces where the player says (Rts/GearDrag.cs) and merges only into a cell of the same item that has room.
    public partial class Inventory
    {
        public const int GearStack = 1, ConsumableStack = 5, UnknownStack = 99;

        public readonly ItemBag bag = new ItemBag();
        public readonly Dictionary<EquipSlot, ItemDef> equipped = new Dictionary<EquipSlot, ItemDef>();

        public event Action Changed;

        // Most pieces of `item` that fit in one cell: gear never stacks (1 whatever its row says), a consumable its row's maxStack, a stand-in for an unknown item a good many.
        public static int StackLimit(ItemDef item)
        {
            if (item == null || item.IsGear || item.kind == ItemKind.Container) return GearStack;          // (a container is one object, like gear)
            if (item.maxStack > 0) return item.maxStack;
            return item.kind == ItemKind.Consumable ? ConsumableStack : UnknownStack;
        }

        public void Clear() { bag.Clear(); equipped.Clear(); Changed?.Invoke(); }          // (the keepsake is a choice, not a piece: it stays)

        // The keepsake (N4, docs/RPG_FEATURES.md): the key of the ONE piece of gear a lost campaign leaves the leader. Chosen on a worn piece in the gear window; he may take it off later and it is still the
        // keepsake. The leader file keeps it as heirloomKey (LeaderProfile.CaptureGear / ApplyGear).
        public string keepsake = "";
        public bool IsKeepsake(ItemDef item) => item != null && item.IsGear && !string.IsNullOrEmpty(keepsake) && item.key == keepsake;

        // Marks the piece worn in `slot` as the keepsake (one at a time: it replaces any other), or, if it already is, lets it go. False: nothing is worn there.
        public bool ToggleKeepsake(EquipSlot slot)
        {
            if (!equipped.TryGetValue(slot, out var worn) || worn == null || !worn.IsGear) return false;
            keepsake = keepsake == worn.key ? "" : worn.key;
            Changed?.Invoke();
            return true;
        }

        // Defeat: everything goes but one piece of the keepsake's key (the worn one if it is worn, else the first in the bag). No keepsake, or none of that key left: everything goes, and the keepsake is
        // cleared. Nothing else of the bag survives, consumables and stand-ins for unknown items included.
        public void LoseAllButKeepsake()
        {
            ItemDef keep = null; bool worn = false; EquipSlot slot = EquipSlot.Weapon;
            if (!string.IsNullOrEmpty(keepsake))
            {
                foreach (var kv in equipped) if (kv.Value != null && kv.Value.key == keepsake) { keep = kv.Value; worn = true; slot = kv.Key; break; }
                if (keep == null) for (int i = 0; i < bag.Count; i++) if (bag[i] != null && (bag[i].IsGear || bag[i].IsUnknown) && bag[i].key == keepsake) { keep = bag[i]; break; }          // (a stand-in for a piece a newer build made is kept too)
            }
            bag.Clear(); equipped.Clear();
            if (keep == null) keepsake = "";
            else if (worn) equipped[slot] = keep;
            else Put(keep, 1);
            Changed?.Invoke();
        }

        public void Add(ItemDef item) => Add(item, 1);

        // Puts `count` pieces in the bag: each into the first cell of that item with room, the rest in new cells at the end.
        public void Add(ItemDef item, int count)
        {
            if (item == null || count <= 0) return;
            Put(item, count);
            AutoBind(item);          // (a usable piece takes the first free place on the item bar: Items/Inventory.Bar.cs)
            Changed?.Invoke();
        }

        // Pieces of `item` in the bag, over every cell (a worn piece is not in the bag).
        public int Count(ItemDef item) => bag.CountOf(item);

        // Pieces in the bag and worn together: what a move of any kind must never change.
        public int Total => bag.Pieces + equipped.Count;

        // Takes one piece of `item` out of the bag (a consumable that is used). False when there is none.
        public bool Take(ItemDef item)
        {
            if (!bag.Remove(item)) return false;
            Changed?.Invoke();
            return true;
        }

        // Uses up one piece of `item` (a consumable that was used). Unlike Take it does not tell Changed: nothing a spent potion leaves behind changes the leader's numbers, and Changed re-dresses his figure.
        public bool Spend(ItemDef item) => bag.Remove(item);

        // Wears a piece from the bag (one piece of a stack); what was worn in its slot goes into the bag. Gear only.
        public void Equip(ItemDef item)
        {
            if (item == null || !item.IsGear || !bag.Remove(item)) return;
            if (equipped.TryGetValue(item.slot, out var old)) Put(old, 1);
            equipped[item.slot] = item;
            Changed?.Invoke();
        }

        public void Unequip(EquipSlot slot)
        {
            if (!equipped.TryGetValue(slot, out var item)) return;
            equipped.Remove(slot);
            Put(item, 1);
            Changed?.Invoke();
        }

        // The gear window's moves (Rts/GearDrag.cs): the bag is an ordered list of cells, and a piece keeps the place it is put in. Nothing is ever dropped or destroyed here: a move that cannot be made does nothing.

        // Wears one piece of the cell at bag position `index`. What was worn in its slot goes into the bag in the place the new piece left, so a swap trades places (when the cell still has pieces left, the old
        // piece is put beside it, or joins the stack there). Gear only; the very piece already worn there is no swap at all.
        public bool EquipAt(int index)
        {
            if (index < 0 || index >= bag.Count) return false;
            var item = bag[index];
            if (item == null || !item.IsGear) return false;
            bool had = equipped.TryGetValue(item.slot, out var old);
            if (had && old == item) return false;
            if (bag.CountAt(index) > 1)
            {
                bag.SetCountAt(index, bag.CountAt(index) - 1);
                if (had && !JoinFirst(old)) bag.InsertCell(index + 1, old, 1);
            }
            else if (had) bag[index] = old;
            else bag.RemoveAt(index);
            equipped[item.slot] = item;
            Changed?.Invoke();
            return true;
        }

        // Takes off the piece in `slot` and puts it into the bag at `index` (past the end, or -1: at the end). Onto a cell of the same item that has room it joins the stack.
        public bool UnequipTo(EquipSlot slot, int index)
        {
            if (!equipped.TryGetValue(slot, out var item)) return false;
            equipped.Remove(slot);
            if (index < 0 || index >= bag.Count) Put(item, 1); else PutAt(item, index);
            Changed?.Invoke();
            return true;
        }

        // Moves the whole cell at bag position `from` so that it stands at `to` afterwards (the others close up round it). Order only: what is worn does not change. Onto a cell of the same item that has room the
        // pieces join that stack as far as it will take them (what does not fit stays where it was).
        public bool MoveInBag(int from, int to)
        {
            if (from < 0 || from >= bag.Count) return false;
            to = Math.Max(0, Math.Min(to, bag.Count - 1));
            if (to == from) return false;
            var item = bag[from];
            int limit = StackLimit(item);
            if (bag[to] == item && bag.CountAt(to) < limit)
            {
                int n = Math.Min(bag.CountAt(from), limit - bag.CountAt(to));
                bag.SetCountAt(to, bag.CountAt(to) + n);
                if (n == bag.CountAt(from)) bag.RemoveAt(from); else bag.SetCountAt(from, bag.CountAt(from) - n);
                return true;
            }
            int count = bag.CountAt(from);
            bag.RemoveAt(from);
            bag.InsertCell(to, item, count);
            return true;
        }

        // Takes ONE piece of the cell at `from` and puts it at `to`: onto a cell of the same item that has room it joins it, onto an empty slot (past the last cell) it opens a new cell at the end, onto a cell of
        // another item it opens a new cell in that place. A cell of one piece moves whole, as MoveInBag does. The split-off piece never goes back into its own cell.
        public bool MoveOneInBag(int from, int to)
        {
            if (from < 0 || from >= bag.Count) return false;
            if (bag.CountAt(from) <= 1) return MoveInBag(from, to);
            if (to == from) return false;
            var item = bag[from];
            bool inBag = to >= 0 && to < bag.Count;
            if (inBag && bag[to] == item && bag.CountAt(to) < StackLimit(item)) bag.SetCountAt(to, bag.CountAt(to) + 1);
            else if (!inBag) bag.AddCell(item, 1);
            else { bag.InsertCell(to, item, 1); if (to < from) from++; }
            bag.SetCountAt(from, bag.CountAt(from) - 1);
            return true;
        }

        // The bag in the window's order: gear first, by slot (weapon, shield, helmet, armour, boots, charm), the best quality first, the later era first, then by name; then consumables, then what this build does
        // not know. Pieces of an item that sit in several cells are gathered into full stacks. Stable.
        public void SortBag()
        {
            var its = new List<ItemDef>(bag.Count);
            var cnt = new List<int>(bag.Count);
            for (int i = 0; i < bag.Count; i++)
            {
                var it = bag[i]; int left = bag.CountAt(i), limit = StackLimit(it);
                for (int k = 0; k < its.Count && left > 0; k++)
                    if (its[k] == it && cnt[k] < limit) { int n = Math.Min(left, limit - cnt[k]); cnt[k] += n; left -= n; }
                if (left > 0) { its.Add(it); cnt.Add(left); }
            }
            var order = new List<int>(its.Count);
            for (int i = 0; i < its.Count; i++) order.Add(i);
            order.Sort((a, b) =>
            {
                var x = its[a]; var y = its[b];
                int c = ((int)x.kind).CompareTo((int)y.kind);
                if (c == 0 && x.IsGear) c = ((int)x.slot).CompareTo((int)y.slot);
                if (c == 0) c = ((int)y.quality).CompareTo((int)x.quality);
                if (c == 0) c = ((int)y.era).CompareTo((int)x.era);
                if (c == 0) c = string.CompareOrdinal(x.displayName, y.displayName);
                if (c == 0) c = string.CompareOrdinal(x.key, y.key);
                return c != 0 ? c : a.CompareTo(b);
            });
            bag.Clear();
            foreach (int i in order) bag.AddCell(its[i], cnt[i]);
        }

        public bool Has(EquipSlot slot) => equipped.ContainsKey(slot);

        public float Sum(Func<ItemDef, float> selector)
        {
            float total = 0f;
            foreach (var item in equipped.Values) total += selector(item);
            return total;
        }

        // ---- how a piece is put in the bag

        // `count` pieces: into the first cell of the item with room, the rest in new cells at the end.
        void Put(ItemDef item, int count)
        {
            int limit = StackLimit(item);
            for (int i = 0; i < bag.Count && count > 0; i++)
            {
                if (bag[i] != item || bag.CountAt(i) >= limit) continue;
                int n = Math.Min(count, limit - bag.CountAt(i));
                bag.SetCountAt(i, bag.CountAt(i) + n); count -= n;
            }
            while (count > 0) { int n = Math.Min(count, limit); bag.AddCell(item, n); count -= n; }
        }

        // One piece into the first cell of the same item that has room. False when there is none.
        bool JoinFirst(ItemDef item)
        {
            int limit = StackLimit(item);
            for (int i = 0; i < bag.Count; i++)
                if (bag[i] == item && bag.CountAt(i) < limit) { bag.SetCountAt(i, bag.CountAt(i) + 1); return true; }
            return false;
        }

        // One piece at bag position `index`: onto a cell of the same item that has room it joins it, else it opens a cell there.
        void PutAt(ItemDef item, int index)
        {
            if (index >= 0 && index < bag.Count && bag[index] == item && bag.CountAt(index) < StackLimit(item)) bag.SetCountAt(index, bag.CountAt(index) + 1);
            else bag.InsertCell(index, item, 1);
        }

        // ---- the keys a save or a leader file holds (a stack is its key as many times as it has pieces)

        // The keys of what the leader carries, bag and worn apart. `consumables` false leaves the consumables out (the leader file keeps the gear only). A stand-in for a key this build did not know goes back
        // where the file had it (worn or in the bag), as the key it was read as.
        public void Keys(List<string> bagKeys, List<string> wornKeys, bool consumables)
        {
            for (int i = 0; i < bag.Count; i++)
            {
                var item = bag[i];
                if (item == null || (item.IsUnknown && item.unknownWorn) || (item.kind == ItemKind.Consumable && !consumables)) continue;
                for (int n = bag.CountAt(i); n > 0; n--) bagKeys.Add(item.key);
            }
            for (int s = 0; s < AllSlots.Length; s++) if (equipped.TryGetValue(AllSlots[s], out var worn) && worn != null) wornKeys.Add(worn.key);          // (in the slots' order, so a save is the same every time)
            for (int i = 0; i < bag.Count; i++)
                if (bag[i] != null && bag[i].IsUnknown && bag[i].unknownWorn)
                    for (int n = bag.CountAt(i); n > 0; n--) wornKeys.Add(bag[i].key);
        }
        static readonly EquipSlot[] AllSlots = (EquipSlot[])Enum.GetValues(typeof(EquipSlot));

        // One key from a save or a leader file: the item, worn if it was worn; a key this build does not know becomes a stand-in that is kept and written back. A consumable is left out when `consumables` is false.
        // True when the key was a known item.
        public bool AddKey(string key, bool worn, bool consumables)
        {
            var item = ItemCatalog.Get(key);
            if (item == null)
            {
                if (!string.IsNullOrEmpty(key)) Add(ItemCatalog.Unknown(key, worn));
                return false;
            }
            if (item.kind == ItemKind.Consumable && !consumables) return true;
            Add(item);
            if (worn) Equip(item);
            return true;
        }
    }
}
