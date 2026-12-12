using System;
using System.Collections;
using System.Collections.Generic;
using Ancient.Data;

namespace Ancient.Items
{
    // The leader's bag: an ordered list of cells, each holding a stack of one item (a count of 1 or more). It keeps the face of the List<ItemDef> it replaced (Count, the indexer, Contains, Remove, Clear, foreach), where
    // an entry is a cell and the item in it, so the window, the drag and the tests that walk the bag by cell read as they did. What a cell holds beyond one piece is asked for with CountAt. The rules of stacking
    // (what merges, how many to a cell) are Inventory's; this class only keeps the two lists in step and the running total.
    public sealed class ItemBag : IEnumerable<ItemDef>
    {
        readonly List<ItemDef> items = new List<ItemDef>();
        readonly List<int> counts = new List<int>();
        int pieces;

        public int Count => items.Count;                        // cells
        public int Pieces => pieces;                            // pieces in all the cells together

        public ItemDef this[int i]
        {
            get => items[i];
            set { pieces += 1 - counts[i]; items[i] = value; counts[i] = 1; }          // (a new item in a cell is one piece)
        }

        public int CountAt(int i) => counts[i];
        public void SetCountAt(int i, int n) { n = Math.Max(1, n); pieces += n - counts[i]; counts[i] = n; }

        public bool Contains(ItemDef item) => items.Contains(item);
        public int IndexOf(ItemDef item) => items.IndexOf(item);
        public int FindIndex(Predicate<ItemDef> match) => items.FindIndex(match);
        public List<T> ConvertAll<T>(Converter<ItemDef, T> convert) => items.ConvertAll(convert);

        // How many pieces of `item` the bag holds, over every cell.
        public int CountOf(ItemDef item)
        {
            int n = 0;
            for (int i = 0; i < items.Count; i++) if (items[i] == item) n += counts[i];
            return n;
        }

        // A cell of its own, at the end or at `index` (what is there and after it moves up). No merging: that is Inventory's.
        public void AddCell(ItemDef item, int count = 1) { items.Add(item); counts.Add(Math.Max(1, count)); pieces += Math.Max(1, count); }
        public void InsertCell(int index, ItemDef item, int count = 1)
        {
            index = Math.Max(0, Math.Min(index, items.Count));
            items.Insert(index, item); counts.Insert(index, Math.Max(1, count)); pieces += Math.Max(1, count);
        }

        // The way a List removes: one piece of `item` (the first cell that has it); the cell goes when it was the last piece.
        public bool Remove(ItemDef item)
        {
            int i = items.IndexOf(item);
            if (i < 0) return false;
            if (counts[i] > 1) { counts[i]--; pieces--; } else RemoveAt(i);
            return true;
        }

        // The whole cell.
        public void RemoveAt(int i) { pieces -= counts[i]; items.RemoveAt(i); counts.RemoveAt(i); }

        public void Clear() { items.Clear(); counts.Clear(); pieces = 0; }

        public List<ItemDef>.Enumerator GetEnumerator() => items.GetEnumerator();          // (a struct: a foreach over the bag allocates nothing)
        IEnumerator<ItemDef> IEnumerable<ItemDef>.GetEnumerator() => items.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => items.GetEnumerator();
    }
}
