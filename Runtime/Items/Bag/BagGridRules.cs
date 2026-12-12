using System;

namespace Ancient.Items
{
    // The rules of the bag as a grid with drag and drop (UI/BagGrid.cs draws it; Documentation~/ITEMS.md, "The grid"). Plain C#, no engine. Slot i of the grid is bag cell i; the slots after the last cell
    // are empty places. The grid shows the bag's room: Capacity (the body's cells and those of the carried containers) plus the carried containers themselves (which take no cell, shown dimmed), or when
    // the carry limit is off the cells in use plus a few empty ones. Never fewer than the cells the bag has, and always a whole number of rows. A move never loses, makes or destroys a piece.
    public static class BagGridRules
    {
        public const int Spare = 6;          // empty slots shown past the last cell when there is no limit

        public static int SlotCount(Inventory inv, int columns)
        {
            columns = Math.Max(1, columns);
            int n = Inventory.Limited ? inv.Capacity + inv.CarriedCells().Count : inv.bag.Count + Spare;
            n = Math.Max(n, inv.bag.Count);
            return (n + columns - 1) / columns * columns;
        }

        // Whether a drop of slot `from` on slot `to` would do something (the grid colours the target by it).
        public static bool CanDrop(Inventory inv, int from, int to, bool one)
        {
            if (from < 0 || from >= inv.bag.Count || to < 0 || to == from) return false;
            if (to >= inv.bag.Count) return !(inv.bag.CountAt(from) <= 1 && from == inv.bag.Count - 1) ;          // (to the end: no change when it already is the last cell)
            return true;
        }

        // Carries a drop out: `to` past the last cell puts the cell (or one piece of it, with `one`) at the end; onto a cell of the same item the pieces join as far as there is room, onto another cell the
        // dragged one takes its place. False: nothing changed.
        public static bool Drop(Inventory inv, int from, int to, bool one)
        {
            if (!CanDrop(inv, from, to, one)) return false;
            int before = inv.Total;
            bool done;
            if (to >= inv.bag.Count) done = one ? inv.MoveOneInBag(from, inv.bag.Count) : inv.MoveInBag(from, inv.bag.Count - 1);
            else done = one ? inv.MoveOneInBag(from, to) : inv.MoveInBag(from, to);
            if (inv.Total != before) throw new InvalidOperationException("a bag move changed the number of pieces");
            return done;
        }

        // Is the cell a carried container (it gives cells and takes none)?
        public static bool IsCarried(Inventory inv, int cell)
        {
            if (!Inventory.Limited || cell < 0 || cell >= inv.bag.Count) return false;
            return inv.CarriedCells().Contains(cell);
        }
    }
}
