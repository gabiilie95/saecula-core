using Ancient.Data;
using Ancient.Items;
using UnityEngine;

namespace Saecula.PureChecks
{
    // Items/Bag/CarryRule.cs and Inventory.Carry.cs: purses, pouches, satchels and packs that give the bag more cells.
    static class CarryChecks
    {
        static ItemDef Box(string key, CarryPlace p, int cells)
        {
            var d = ScriptableObject.CreateInstance<ItemDef>();
            d.key = key; d.displayName = key; d.kind = ItemKind.Container; d.carryPlace = p; d.carryCells = cells;
            return d;
        }
        static ItemDef Thing(string key, ItemKind k = ItemKind.Gear)
        {
            var d = ScriptableObject.CreateInstance<ItemDef>(); d.key = key; d.displayName = key; d.kind = k; return d;
        }

        [Area("carry")]
        static void Run()
        {
            bool was = Inventory.Limited; int baseWas = Inventory.DefaultBaseCells;
            try
            {
                Inventory.Limited = false;
                var free = new Inventory();
                for (int i = 0; i < 40; i++) free.Add(Thing("s" + i));
                Check.That(free.CanTake(Thing("x")) && !free.Over, "with no limit the bag takes everything, as before");

                Inventory.Limited = true; Inventory.DefaultBaseCells = 4;
                var inv = new Inventory();
                var a = Thing("a"); var b = Thing("b"); var c = Thing("c"); var d = Thing("d"); var e = Thing("e");
                Check.That(inv.TryAdd(a) && inv.TryAdd(b) && inv.TryAdd(c) && inv.TryAdd(d) && !inv.TryAdd(e) && inv.Total == 4 && inv.FreeCells == 0, "the body alone holds its base cells; a fifth piece is refused");
                var potion = Thing("potion", ItemKind.Consumable);
                inv.Add(potion, 1);
                Check.That(inv.Over && inv.CanTake(potion, 4) && !inv.CanTake(potion, 5), "Add always adds (over the limit); a stack with room still takes pieces without a cell");

                var pouch = Box("pouch", CarryPlace.Belt, 3);
                Check.That(inv.CanTake(pouch) && inv.TryAdd(pouch) && inv.Capacity == 7 && inv.UsedCells == 5 && !inv.Over, "a belt pouch takes no cell and gives three");
                var pouch2 = Box("pouch2", CarryPlace.Belt, 2); var pouch3 = Box("pouch3", CarryPlace.Belt, 4);
                inv.Add(pouch2); inv.Add(pouch3);
                Check.That(inv.Capacity == 4 + 4 + 3 && inv.UsedCells == 6 && inv.CarriedCells().Count == 2, "two belt pouches count, the roomiest; the third is a spare that takes a cell");
                var pack = Box("pack", CarryPlace.Back, 10); var pack2 = Box("pack2", CarryPlace.Back, 8);
                inv.Add(pack2); inv.Add(pack);
                Check.That(inv.Capacity == 4 + 7 + 10 && inv.UsedCells == 7, "one pack on the back: the bigger is carried, the smaller is a spare");
                Check.That(Inventory.StackLimit(pouch) == 1, "a container never stacks");
                var purse = Box("purse", CarryPlace.Purse, 2);
                int cap = inv.Capacity; inv.Add(purse);
                Check.That(inv.Capacity == cap + 2, "a purse adds its cells");
                inv.Take(pack);
                Check.That(inv.Capacity == 4 + 7 + 8 + 2, "taking the pack out leaves the spare one carried");
                Check.That(CarryRule.Holds(CarryPlace.Belt) == 2 && CarryRule.Holds(CarryPlace.Back) == 1 && CarryRule.Holds(CarryPlace.None) == 0, "one purse, two pouches, one shoulder bag, one pack");
                var full = new Inventory { baseCells = 1 };
                full.Add(a);
                Check.That(!full.CanTake(b) && full.CanTake(Box("sack", CarryPlace.Shoulder, 2)), "a full bag still takes a container that makes its own room");
            }
            finally { Inventory.Limited = was; Inventory.DefaultBaseCells = baseWas; }
        }
    }
}
