using System;
using System.Collections.Generic;
using Ancient.Data;
using Ancient.Items;
using Saecula.Core.Skills;
using UnityEngine;

namespace Saecula.PureChecks
{
    // Runtime/Items (the bag, the catalogue hook, the effects book, barter) and Runtime/Skills (curve, table, sheet, ledger).
    static class ItemsSkillsChecks
    {
        static ItemDef Def(string key, ItemKind kind = ItemKind.Gear, EquipSlot slot = EquipSlot.Weapon, int maxStack = 0)
        {
            var d = ScriptableObject.CreateInstance<ItemDef>();
            d.key = key; d.displayName = key; d.kind = kind; d.slot = slot; d.maxStack = maxStack;
            return d;
        }

        [Area("items")]
        static void Items()
        {
            var was = ItemCatalog.Find;
            try
            {
                ItemCatalog.Find = null;
                ItemCatalog.ClearOwn();
                var sword = Def("sword"); var helm = Def("helm", slot: EquipSlot.Helmet); var bread = Def("bread", ItemKind.Consumable);
                bread.effects = new[] { new ItemEffect { when = EffectWhen.Use, what = EffectWhat.Heal, a = 10f } };
                ItemCatalog.Register(sword); ItemCatalog.Register(helm); ItemCatalog.Register(bread);
                Check.That(ItemCatalog.Get("sword") == sword && ItemCatalog.Get("nope") == null && ItemCatalog.Get(null) == null, "the game's own rows are the catalogue when no Find is set");
                ItemCatalog.Find = k => k == "sword" ? helm : null;
                Check.That(ItemCatalog.Get("sword") == helm, "a game's Find wins over the own rows");
                ItemCatalog.Find = null;

                var inv = new Inventory();
                inv.Add(sword); inv.Add(sword); inv.Add(bread, 7);
                Check.That(inv.bag.Count == 4 && inv.Count(sword) == 2 && inv.Count(bread) == 7, "gear never stacks; a consumable stacks five to a cell (2 + 5 + 2 cells)");
                Check.That(inv.BarKeyAt(0) == "bread", "a usable consumable takes the first free place on the bar");
                inv.Equip(sword);
                Check.That(inv.Has(EquipSlot.Weapon) && inv.Count(sword) == 1 && inv.Total == 9, "wearing takes one piece out of the bag; nothing is lost");
                var bk = new List<string>(); var wk = new List<string>();
                inv.Keys(bk, wk, true);
                Check.That(wk.Count == 1 && wk[0] == "sword" && bk.Count == 8 && inv.Total == 9, "the keys a save holds: worn apart, a stack is its key as many times as its pieces");
                var back = new Inventory();
                foreach (var k in bk) back.AddKey(k, false, true);
                foreach (var k in wk) back.AddKey(k, true, true);
                back.AddKey("from_a_newer_build", false, true);
                Check.That(back.Total == 10 && back.Has(EquipSlot.Weapon) && back.bag[back.bag.Count - 1].IsUnknown, "keys read back; an unknown key is kept as a stand-in");
                Check.That(ItemCatalog.Unknown("x", false) == ItemCatalog.Unknown("x", false) && ItemCatalog.Unknown("x", true) != ItemCatalog.Unknown("x", false), "one stand-in for each key and form");
                inv.keepsake = "sword";
                inv.LoseAllButKeepsake();
                Check.That(inv.Total == 1 && inv.Has(EquipSlot.Weapon), "a lost campaign keeps the keepsake alone");

                Check.That(ItemGrant.Give(inv, "helm") == ItemGrant.Result.Given && ItemGrant.Give(inv, "nothing") == ItemGrant.Result.Unknown, "a grant by key goes through the catalogue");
                Check.That(ShopBarter.Total(10, 9, 0.35f) == 59 && ShopBarter.Total(1, 1, 0.99f) == 1 && ShopBarter.Total(7, 3, 0f) == 21, "barter: halves go up, never below a coin");

                var book = new EffectBook();
                book.Import(0f, new[] { "bread", "nope" }, new[] { 0, 0 }, new[] { 5f, 5f }, null, null);
                Check.That(book.count == 1, "the effects book reads its items through the catalogue (an unknown one is left out)");
            }
            finally { ItemCatalog.Find = was; ItemCatalog.ClearOwn(); }
        }

        [Area("skills")]
        static void Skills()
        {
            var c = SkillCurve.Leader;
            Check.That(c.XpToNext(1) == 30f && c.XpToNext(2) == Mathf.Round(30f * Mathf.Pow(2, 1.45f)) && c.XpToReach(3) == c.XpToNext(1) + c.XpToNext(2), "the leader's curve is Round(30 x level^1.45)");
            var t = new SkillTable(new[] { "stealth", "pickpocket" }, new[] { 1f, 2f }, new[] { new SkillPerk(0, 5, "Soft Step", ""), new SkillPerk(0, 10, "Shadow", "") }, 12, c, 3);
            Check.That(t.Count == 2 && t.IndexOf("pickpocket") == 1 && t.rates[1] == 2f, "a table names its skills and paces");
            var s = new SkillSheet(t);
            var ups = new List<int>();
            s.LeveledUp += (k, l) => ups.Add(k * 100 + l);
            s.Train(1, 15f, 2);
            Check.That(s.Level(1) == 2 && s.Xp(1) == 0f && ups.Count == 1 && ups[0] == 102 && s.Earned(1, 2) == 30f, "the pace doubles what is trained; a level is gained and told; the ledger keeps the awarded points");
            s.Train(0, 100000f, 9);
            Check.That(s.Level(0) == 12 && s.Xp(0) == 0f && s.Progress(0) == 1f && s.Earned(0, 2) == 100000f, "training climbs to the top and stops; a source past the last counts as the last");
            Check.That(s.NextPerk(1)?.name == null && s.NextPerk(0) == null && new SkillSheet(t).NextPerk(0)?.name == "Soft Step", "the next perk is the first above the level");
            s.Export(out var lv, out var xs);
            var r = new SkillSheet(t);
            r.Import(lv, xs); r.ImportLedger(s.ExportLedger());
            Check.That(r.Level(0) == 12 && r.Level(1) == 2 && r.EarnedTotal() == s.EarnedTotal(), "a sheet reads back what it wrote");
            r.Import(new[] { 0, 99 }, new[] { -5f, 3f });
            Check.That(r.Level(0) == 1 && r.Xp(0) == 0f && r.Level(1) == 12 && r.Xp(1) == 0f, "an import is clamped (level 1..top, no negative experience, none at the top)");
            r.Train(0, -1f, 0);
            Check.That(r.Xp(0) == 0f, "nothing is trained by a negative amount");
        }
    }
}
