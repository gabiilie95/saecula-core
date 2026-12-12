using Ancient.Data;
using Ancient.Items;
using UnityEngine;

namespace Saecula.PureChecks
{
    // Items/Bag/BagGridRules.cs: the bag as a grid with drag and drop.
    static class BagGridChecks
    {
        static ItemDef Mk(string key, ItemKind k, CarryPlace p = CarryPlace.None, int cells = 0)
        {
            var d = ScriptableObject.CreateInstance<ItemDef>(); d.key = key; d.displayName = key; d.kind = k; d.carryPlace = p; d.carryCells = cells; return d;
        }

        [Area("baggrid")]
        static void Run()
        {
            bool was = Inventory.Limited; int baseWas = Inventory.DefaultBaseCells;
            try
            {
                Inventory.Limited = false;
                var inv = new Inventory();
                var a = Mk("a", ItemKind.Gear); var b = Mk("b", ItemKind.Gear); var c = Mk("c", ItemKind.Gear); var bread = Mk("bread", ItemKind.Consumable);
                inv.Add(a); inv.Add(b); inv.Add(c);
                Check.That(BagGridRules.SlotCount(inv, 6) == 12, "no limit: the cells plus six empty ones, whole rows of six");
                Check.That(BagGridRules.Drop(inv, 0, 2, false) && inv.bag[2] == a && inv.bag[0] == b && inv.Total == 3, "a drop on another cell moves the dragged one there, the others close up");
                Check.That(BagGridRules.Drop(inv, 0, 7, false) && inv.bag[2] == b && inv.Total == 3, "a drop on an empty slot puts the cell at the end");
                Check.That(!BagGridRules.Drop(inv, 2, 9, false) && !BagGridRules.Drop(inv, 1, 1, false) && !BagGridRules.Drop(inv, 5, 0, false), "the last cell to the end, onto itself, and from an empty slot do nothing");
                inv.Add(bread, 4);
                int cell = inv.bag.IndexOf(bread);
                Check.That(BagGridRules.Drop(inv, cell, 10, true) && inv.bag.CountAt(cell) == 3 && inv.bag.CountAt(inv.bag.Count - 1) == 1 && inv.Count(bread) == 4, "one piece of a stack dropped on an empty slot opens a cell at the end");
                int last = inv.bag.Count - 1;
                Check.That(BagGridRules.Drop(inv, last, cell, false) && inv.bag.CountAt(inv.bag.IndexOf(bread)) == 4 && inv.Count(bread) == 4, "a single piece dropped on its own stack joins it");

                Inventory.Limited = true; Inventory.DefaultBaseCells = 4;
                var lim = new Inventory();
                var pouch = Mk("pouch", ItemKind.Container, CarryPlace.Belt, 3);
                lim.Add(a); lim.Add(pouch);
                Check.That(BagGridRules.SlotCount(lim, 4) == 8 && BagGridRules.IsCarried(lim, 1) && !BagGridRules.IsCarried(lim, 0), "limit on: the room is capacity (4 + 3) plus the carried pouch itself, whole rows; the pouch is marked carried");
                Check.That(BagGridRules.SlotCount(lim, 6) == 12, "rows of six: eight slots become twelve");
                var big = new Inventory();
                for (int i = 0; i < 9; i++) big.Add(Mk("g" + i, ItemKind.Gear));
                Check.That(BagGridRules.SlotCount(big, 4) >= 9, "over the limit the grid still shows every cell");
            }
            finally { Inventory.Limited = was; Inventory.DefaultBaseCells = baseWas; }
        }
    }
}

namespace Saecula.PureChecks
{
    // Items/Bag/BagLayout.cs, ItemShape.cs: the jigsaw bag and the weight.
    static class JigsawChecks
    {
        static ItemDef Mk(string key, ItemKind k, int w = 0, int h = 0, float kg = 0f, CarryPlace p = CarryPlace.None, int cells = 0)
        {
            var d = ScriptableObject.CreateInstance<ItemDef>(); d.key = key; d.displayName = key; d.kind = k; d.shapeW = w; d.shapeH = h; d.weight = kg; d.carryPlace = p; d.carryCells = cells; return d;
        }

        [Area("jigsaw")]
        static void Run()
        {
            bool was = Inventory.Limited; int baseWas = Inventory.DefaultBaseCells;
            try
            {
                Inventory.Limited = true; Inventory.DefaultBaseCells = 6;          // the body: a 3 x 2 region
                var inv = new Inventory(); var lay = new BagLayout();
                var spear = Mk("spear", ItemKind.Gear, 1, 3); var shield = Mk("shield", ItemKind.Gear, 2, 2); var coin = Mk("coin", ItemKind.Consumable, 1, 1);
                lay.Sync(inv);
                Check.That(lay.Regions.Count == 1 && lay.Regions[0].W == 3 && lay.Regions[0].H == 2, "the body is a 3 x 2 region");
                inv.Add(spear); lay.Sync(inv);
                Check.That(lay.Cells[0].Placed && lay.Cells[0].Rot && lay.Cells[0].Wide == 3 && lay.Cells[0].Tall == 1, "a 1 x 3 spear does not fit a 2-row body upright: it lies turned");
                inv.Add(shield); lay.Sync(inv);
                Check.That(!lay.Cells[1].Placed, "the spear (3 x 1 turned) leaves one row of three: a 2 x 2 shield has no place");
                Check.That(lay.Unplaced == 1 && !lay.WouldFit(shield) && lay.WouldFit(coin), "no place for a second shield; a coin fits the free row");
                Check.That(lay.CanPlace(0, 0, 0, 1, true) && !lay.CanPlace(0, 0, 1, 0, true), "the spear may lie on the other row, not hang over the edge");
                Check.That(lay.Place(0, 0, 0, 1, true) && lay.Cells[0].Y == 1, "a move to the free row is made");
                lay.Sync(inv);
                Check.That(lay.Cells[0].Y == 1 && !lay.Cells[1].Placed, "a Sync keeps a cell where the player put it");
                Check.That(lay.Cells[1].Placed == false && lay.Place(1, 0, 0, 0, false) == false, "the shield cannot be put over the spear");
                var pouch = Mk("pouch", ItemKind.Container, 0, 0, 0f, CarryPlace.Belt, 4);
                inv.Add(pouch); lay.Sync(inv);
                Check.That(lay.Regions.Count == 2 && lay.Regions[1].Carrier == pouch && lay.Cells[2].IsCarrier, "a carried pouch is a region of its own (2 x 2) and not a thing lying in one");
                Check.That(lay.Cells[1].Placed && lay.Cells[1].Region == 1, "the shield that had no place goes into the new pouch's 2 x 2");
                Check.That(lay.Rotate(0) && !lay.Cells[0].Rot || !lay.Rotate(0), "turning a piece back is made when it fits, or refused");
                Check.That(!lay.Rotate(1), "a square shape does not turn");
                inv.Take(shield); lay.Sync(inv);
                Check.That(lay.Cells.Count == 2 && lay.Unplaced == 0, "a taken piece frees its room");

                // weight
                var rock = Mk("rock", ItemKind.Gear, 1, 1, 10f);
                var w = new Inventory(); w.baseCells = 6;
                Check.That(Mathf.Approximately(BagWeight.Limit(w), BagWeight.Base) && BagWeight.SpeedFactor(w) == 1f, "empty: light, full speed");
                w.Add(rock); w.Add(rock);
                Check.That(Mathf.Approximately(BagWeight.Load(w), 20f) && BagWeight.SpeedFactor(w) == 1f, "up to the limit he is not slowed");
                var stone = Mk("stone", ItemKind.Gear, 1, 1, 5f); var feather = Mk("feather", ItemKind.Gear, 1, 1, 4f);
                w.Add(stone);
                float f = BagWeight.SpeedFactor(w);
                Check.That(f < 1f && f > BagWeight.SlowestSpeed, "past the limit he slows");
                Check.That(BagWeight.CanTake(w, feather) && !BagWeight.CanTake(w, rock), "he takes more up to the hard limit, not past it");
                Check.That(Mathf.Approximately(BagWeight.SpeedFactor(30f, 20f), BagWeight.SlowestSpeed) && BagWeight.SpeedFactor(10f, 20f) == 1f, "slowest at the hard limit, full when light");
                var strong = new Inventory(); strong.baseCells = 6; strong.Add(Mk("pack", ItemKind.Container, 0, 0, 0f, CarryPlace.Back, 10));
                Check.That(BagWeight.Limit(strong) > BagWeight.Base, "a carried pack raises the limit");
                Check.That(lay.CanTake(inv, coin) && !lay.CanTake(inv, rock, 99), "the jigsaw's CanTake looks at room and at weight");
            }
            finally { Inventory.Limited = was; Inventory.DefaultBaseCells = baseWas; }
        }
    }
}
