using System;
using System.Collections.Generic;
using Ancient.Data;

namespace Ancient.Items
{
    // The jigsaw bag (Documentation~/ITEMS.md, "The jigsaw bag"): where each cell of the bag lies in rectangular regions, as in Resident Evil's case. Plain C#, no engine beyond ItemDef.
    // The inventory itself stays the ordered list of cells (so saves, the gear window and every rule on it are as before); this is a LAYOUT over it, kept by the game next to it. The body has a region of
    // its own (BaseCells), and each CARRIED container (Items/Bag/CarryRule.cs) brings one of its own: purse, pouches, bag, pack. A cell occupies the item's shape (ItemShape.Of; a stack is one shape),
    // turned 90 degrees when `rot`. `Sync` keeps the layout in step with the bag after any change: a cell it knows keeps its place, a new cell goes to the first place it fits (turned if need be), a cell that
    // is gone frees its room, and a cell that fits nowhere has no place (`Placed` false: shown outside, and the bag is Over). A move never loses, makes or destroys a piece.
    public sealed class BagLayout
    {
        public sealed class Region
        {
            public ItemDef Carrier;            // null: the body
            public int W, H;
            public string Title;
        }

        public sealed class Entry
        {
            public ItemDef Item; public int Count;
            public int Region = -1, X, Y; public bool Rot;       // Region: index into Regions of the last sync; -1: no place
            public bool Placed, IsCarrier;                        // IsCarrier: a carried container (it is a region, not a thing lying in one)
            public ItemDef Carrier;                               // the container whose region it lies in (null: the body)
            public int W(bool rot) => rot ? ItemShape.Of(Item).h : ItemShape.Of(Item).w;
            public int Wide => W(Rot);
            public int Tall => Rot ? ItemShape.Of(Item).w : ItemShape.Of(Item).h;
        }

        public readonly List<Region> Regions = new List<Region>();
        public readonly List<Entry> Cells = new List<Entry>();     // in bag order; Cells[i] is bag cell i
        public static int MaxCols = 6;

        // The width and height of a region of `cells` cells: rows of up to MaxCols, as square as the number allows.
        public static void SizeOf(int cells, out int w, out int h)
        {
            cells = Math.Max(1, cells);
            w = cells <= 3 ? cells : cells <= 6 ? 3 : cells <= 12 ? 4 : MaxCols;
            h = (cells + w - 1) / w;
        }

        public void Sync(Inventory inv)
        {
            // regions
            Regions.Clear();
            SizeOf(inv.BaseCells, out int bw, out int bh);
            Regions.Add(new Region { Carrier = null, W = bw, H = bh, Title = "Body" });
            var carried = inv.CarriedCells();
            var isCarried = new HashSet<int>(carried);
            foreach (int c in carried) { var it = inv.bag[c]; SizeOf(it.carryCells, out int w, out int h); Regions.Add(new Region { Carrier = it, W = w, H = h, Title = it.displayName }); }

            // match the cells to the entries that were
            var old = new List<Entry>(Cells); Cells.Clear();
            for (int i = 0; i < inv.bag.Count; i++)
            {
                var it = inv.bag[i]; int n = inv.bag.CountAt(i);
                Entry e = null;
                for (int k = 0; k < old.Count; k++) if (old[k].Item == it && old[k].Count == n) { e = old[k]; old.RemoveAt(k); break; }
                if (e == null) for (int k = 0; k < old.Count; k++) if (old[k].Item == it) { e = old[k]; old.RemoveAt(k); break; }
                if (e == null) e = new Entry { Item = it };
                e.Count = n;
                e.IsCarrier = isCarried.Contains(i);
                if (e.IsCarrier) { e.Placed = false; e.Region = -1; }
                Cells.Add(e);
            }
            // keep what still lies in a region that exists, fits and does not overlap; the rest has no place yet
            var grids = new List<bool[,]>();
            foreach (var r in Regions) grids.Add(new bool[r.W, r.H]);
            foreach (var e in Cells)
            {
                if (e.IsCarrier || !e.Placed) continue;
                int r = -1;
                for (int k = 0; k < Regions.Count; k++) if (Regions[k].Carrier == e.Carrier) { r = k; break; }
                if (r < 0 || !Fits(grids[r], Regions[r], e.X, e.Y, e.Wide, e.Tall)) { e.Placed = false; e.Region = -1; continue; }
                e.Region = r; Fill(grids[r], e.X, e.Y, e.Wide, e.Tall, true);
            }
            foreach (var e in Cells) if (!e.IsCarrier && !e.Placed) AutoPlace(e, grids);
        }

        void AutoPlace(Entry e, List<bool[,]> grids)
        {
            for (int r = 0; r < Regions.Count; r++)
                for (int rot = 0; rot < 2; rot++)
                {
                    bool turned = rot == 1; int w = e.W(turned), h = turned ? ItemShape.Of(e.Item).w : ItemShape.Of(e.Item).h;
                    if (turned && w == h) continue;
                    for (int y = 0; y + h <= Regions[r].H; y++)
                        for (int x = 0; x + w <= Regions[r].W; x++)
                            if (Fits(grids[r], Regions[r], x, y, w, h)) { Put(e, r, x, y, turned); Fill(grids[r], x, y, w, h, true); return; }
                }
            e.Placed = false; e.Region = -1;
        }

        void Put(Entry e, int region, int x, int y, bool rot)
        {
            e.Region = region; e.X = x; e.Y = y; e.Rot = rot; e.Placed = true; e.Carrier = Regions[region].Carrier;
        }

        static bool Fits(bool[,] g, Region r, int x, int y, int w, int h)
        {
            if (x < 0 || y < 0 || x + w > r.W || y + h > r.H) return false;
            for (int j = y; j < y + h; j++) for (int i = x; i < x + w; i++) if (g[i, j]) return false;
            return true;
        }

        static void Fill(bool[,] g, int x, int y, int w, int h, bool v) { for (int j = y; j < y + h; j++) for (int i = x; i < x + w; i++) g[i, j] = v; }

        bool[,] Occupancy(int region, Entry except)
        {
            var g = new bool[Regions[region].W, Regions[region].H];
            foreach (var e in Cells) if (e != except && e.Placed && e.Region == region) Fill(g, e.X, e.Y, e.Wide, e.Tall, true);
            return g;
        }

        // Cells that have no place.
        public int Unplaced { get { int n = 0; foreach (var e in Cells) if (!e.IsCarrier && !e.Placed) n++; return n; } }

        // Whether `item` (one cell of it) would fit now in some region, turned or not. For the limit: a new cell needs room; a piece joining a stack needs none (Inventory.CanTake says that).
        public bool WouldFit(ItemDef item)
        {
            var grids = new List<bool[,]>();
            for (int r = 0; r < Regions.Count; r++) grids.Add(Occupancy(r, null));
            var s = ItemShape.Of(item);
            for (int r = 0; r < Regions.Count; r++)
                for (int rot = 0; rot < 2; rot++)
                {
                    int w = rot == 1 ? s.h : s.w, h = rot == 1 ? s.w : s.h;
                    for (int y = 0; y + h <= Regions[r].H; y++) for (int x = 0; x + w <= Regions[r].W; x++) if (Fits(grids[r], Regions[r], x, y, w, h)) return true;
                }
            return false;
        }

        // The jigsaw's CanTake: the weight stays under the limit (BagWeight), and `count` more pieces either join a stack with room or a new cell has a place somewhere. Sync first.
        public bool CanTake(Inventory inv, ItemDef item, int count = 1)
        {
            if (item == null || count <= 0) return true;
            if (!BagWeight.CanTake(inv, item, count)) return false;
            int limit = Inventory.StackLimit(item), left = count;
            for (int i = 0; i < inv.bag.Count && left > 0; i++) if (inv.bag[i] == item && inv.bag.CountAt(i) < limit) left -= Math.Min(left, limit - inv.bag.CountAt(i));
            return left <= 0 || WouldFit(item);
        }

        // Can the cell `cell` lie at (x, y) of `region`, turned or not? The cell's own place does not count against it.
        public bool CanPlace(int cell, int region, int x, int y, bool rot)
        {
            if (cell < 0 || cell >= Cells.Count || region < 0 || region >= Regions.Count || Cells[cell].IsCarrier) return false;
            var e = Cells[cell];
            var s = ItemShape.Of(e.Item); int w = rot ? s.h : s.w, h = rot ? s.w : s.h;
            return Fits(Occupancy(region, e), Regions[region], x, y, w, h);
        }

        // Moves the cell (the drop of a drag): False when it does not fit there.
        public bool Place(int cell, int region, int x, int y, bool rot)
        {
            if (!CanPlace(cell, region, x, y, rot)) return false;
            Put(Cells[cell], region, x, y, rot);
            return true;
        }

        // Turns the cell where it lies (when it still fits turned). Square shapes do nothing.
        public bool Rotate(int cell)
        {
            if (cell < 0 || cell >= Cells.Count) return false;
            var e = Cells[cell];
            if (!e.Placed) return false;
            var s = ItemShape.Of(e.Item);
            if (s.w == s.h) return false;
            return Place(cell, e.Region, e.X, e.Y, !e.Rot);
        }

        // The cell lying on (x, y) of `region`, or -1.
        public int At(int region, int x, int y)
        {
            for (int i = 0; i < Cells.Count; i++)
            {
                var e = Cells[i];
                if (e.Placed && e.Region == region && x >= e.X && x < e.X + e.Wide && y >= e.Y && y < e.Y + e.Tall) return i;
            }
            return -1;
        }
    }
}
