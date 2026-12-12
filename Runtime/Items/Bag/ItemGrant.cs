using Ancient.Data;
using UnityEngine;

namespace Ancient.Items
{
    // The one way to give the leader a named piece by its key, for the campaign's story rewards, a quest and a test (docs/plans/grounded-items.md):
    //
    //     ItemGrant.Give(team.inventory, "torc_gaulish_single_combat");           // the id, or the full key with ":named"
    //     ItemGrant.Give(inv, "gladius_spanish_steel", wear: true);               // and put it on if the slot is free
    //
    // A named piece is ONE object: giving it when the leader already has it (in the bag or worn) does nothing and says so. Returns what happened so the story can answer. Works with any item key too ("short_sword:fine").
    public static class ItemGrant
    {
        public enum Result { Given, Worn, AlreadyHas, Unknown }

        public static Result Give(Inventory inv, string key, bool wear = false)
        {
            if (inv == null || string.IsNullOrEmpty(key)) return Result.Unknown;
            var item = ItemCatalog.Get(key) ?? ItemCatalog.Get(key + ItemCatalog.NamedSuffix);
            if (item == null) { Debug.LogWarning("ItemGrant: no item '" + key + "'"); return Result.Unknown; }
            if (item.named && Has(inv, item)) return Result.AlreadyHas;
            inv.Add(item);
            if (wear && item.IsGear && !inv.Has(item.slot)) { inv.Equip(item); return Result.Worn; }
            return Result.Given;
        }

        // The leader has the piece: in the bag or on him.
        public static bool Has(Inventory inv, ItemDef item)
        {
            if (inv == null || item == null) return false;
            if (inv.Count(item) > 0) return true;
            return inv.equipped.TryGetValue(item.slot, out var worn) && worn == item;
        }
    }
}
