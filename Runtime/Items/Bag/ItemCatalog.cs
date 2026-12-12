using System;
using System.Collections.Generic;
using Ancient.Data;
using UnityEngine;

namespace Ancient.Items
{
    // Where the shared item code finds an item by its key (Documentation~/ITEMS.md). Each game owns its own catalogue: Ancient Empires points Find at
    // GameDatabase.TryItem (it wires it before any item is looked up), Subura registers its own rows with Register. With no Find set, the rows given to
    // Register are the catalogue. Unknown makes the stand-in for a key this build has no row for (a piece a newer build wrote): one object for each key
    // and form, never registered, so a lookup still says "unknown", and written back under its own key, so nothing is lost.
    public static class ItemCatalog
    {
        public const string NamedSuffix = ":named";          // a named piece's key is its id and this (Ancient Empires' NamedItems.KeySuffix)

        public static Func<string, ItemDef> Find;

        static readonly Dictionary<string, ItemDef> own = new Dictionary<string, ItemDef>();
        static readonly Dictionary<string, ItemDef> unknownInBag = new Dictionary<string, ItemDef>(), unknownWorn = new Dictionary<string, ItemDef>();

        // The item of `key`, or null.
        public static ItemDef Get(string key)
        {
            if (key == null) return null;
            if (Find != null) return Find(key);
            return own.TryGetValue(key, out var it) ? it : null;
        }

        // A row of the game's own catalogue (used when no Find is set). The same key again replaces it.
        public static void Register(ItemDef item) { if (item != null && !string.IsNullOrEmpty(item.key)) own[item.key] = item; }
        public static void ClearOwn() => own.Clear();
        public static IEnumerable<ItemDef> Own => own.Values;

        public static ItemDef Unknown(string key, bool worn)
        {
            var table = worn ? unknownWorn : unknownInBag;
            if (table.TryGetValue(key, out var item) && item != null) return item;
            item = ScriptableObject.CreateInstance<ItemDef>();
            item.hideFlags = HideFlags.HideAndDontSave;
            item.key = key;
            item.name = item.displayName = "Unknown item";
            item.description = "This version of the game has no such piece. It is kept, and written back to your leader as it is, for the version that knows it.";
            item.kind = ItemKind.Unknown;
            item.source = 0;
            item.unknownWorn = worn;
            return table[key] = item;
        }
    }
}
