using System.Collections.Generic;
using Ancient.Data;

namespace Ancient.Items
{
    // How much the bag holds (Documentation~/ITEMS.md, "Carrying"): the body's cells and those of the purse, pouches, satchel and pack he carries (Items/Bag/CarryRule.cs).
    // Limited is the game's choice (off: the bag has no limit, as before). Add always adds (a story reward is never lost; past the limit the bag is Over);
    // a source that may refuse (a shop, the forge, a find on the ground) asks CanTake, or calls TryAdd.
    public partial class Inventory
    {
        public static bool Limited;                     // set by the game (Subura: on; Ancient Empires: its switch)
        public static int DefaultBaseCells = 12;        // the body alone; a game may change it
        public int baseCells = -1;                      // this bag's own (-1: DefaultBaseCells)

        public int BaseCells => baseCells >= 0 ? baseCells : DefaultBaseCells;

        public int Capacity { get { Describe(null, out var place, out var room); return CarryRule.Capacity(BaseCells, place, room); } }
        public int UsedCells { get { Describe(null, out var place, out var room); return CarryRule.Used(place, room); } }
        public int FreeCells => Capacity - UsedCells;
        public bool Over => Limited && UsedCells > Capacity;

        // The bag's cells that are carried containers (purse, pouches, satchel, pack), in bag order.
        public List<int> CarriedCells() { Describe(null, out var place, out var room); return CarryRule.Carried(place, room); }

        // Whether `count` of `item` fit: what joins a stack with room needs no cell; a container that would be carried brings its own room.
        public bool CanTake(ItemDef item, int count = 1)
        {
            if (!Limited || item == null || count <= 0) return true;
            int limit = StackLimit(item), left = count;
            for (int i = 0; i < bag.Count && left > 0; i++) if (bag[i] == item && bag.CountAt(i) < limit) left -= System.Math.Min(left, limit - bag.CountAt(i));
            int newCells = left <= 0 ? 0 : (left + limit - 1) / limit;
            if (newCells == 0) return true;
            Describe(item, out var place, out var room, newCells);
            return CarryRule.Used(place, room) <= CarryRule.Capacity(BaseCells, place, room);
        }

        // Adds only when it fits. False: nothing was added.
        public bool TryAdd(ItemDef item, int count = 1)
        {
            if (!CanTake(item, count)) return false;
            Add(item, count);
            return true;
        }

        // The bag's cells as places and rooms, with `extra` new cells of `item` at the end.
        void Describe(ItemDef item, out List<CarryPlace> place, out List<int> room, int extra = 0)
        {
            place = new List<CarryPlace>(bag.Count + extra); room = new List<int>(bag.Count + extra);
            for (int i = 0; i < bag.Count; i++) Cell(bag[i], place, room);
            for (int i = 0; i < extra; i++) Cell(item, place, room);
        }

        static void Cell(ItemDef it, List<CarryPlace> place, List<int> room)
        {
            bool c = it != null && it.IsContainer;
            place.Add(c ? it.carryPlace : CarryPlace.None); room.Add(c ? it.carryCells : 0);
        }
    }
}
