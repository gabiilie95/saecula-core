using System.Collections.Generic;
using Ancient.Data;

namespace Ancient.Items
{
    // Which carried containers count, and how many cells the bag has (Documentation~/ITEMS.md, "Carrying"). Plain C#, no engine.
    //   * The body alone carries BaseCells (what fits in the hands, the tunic's fold and the belt).
    //   * Each place holds so many containers at once: one purse, two belt pouches, one bag on the shoulder, one pack on the back. Of the containers in the bag, the
    //     roomiest of each place are carried (ties: the first in the bag); they give their cells and take no cell themselves. A spare container is just a thing in the bag.
    public static class CarryRule
    {
        public static int Holds(CarryPlace p) => p == CarryPlace.Belt ? 2 : p == CarryPlace.None ? 0 : 1;

        // The positions (in `cells`) of the carried containers. `place` and `room` describe each cell (None / 0 for a cell that is not a container).
        public static List<int> Carried(IList<CarryPlace> place, IList<int> room)
        {
            var picked = new List<int>();
            for (var p = CarryPlace.Purse; p <= CarryPlace.Back; p++)
            {
                var mine = new List<int>();
                for (int i = 0; i < place.Count; i++) if (place[i] == p && room[i] > 0) mine.Add(i);
                mine.Sort((a, b) => room[b] != room[a] ? room[b].CompareTo(room[a]) : a.CompareTo(b));
                for (int k = 0; k < mine.Count && k < Holds(p); k++) picked.Add(mine[k]);
            }
            picked.Sort();
            return picked;
        }

        // Cells the bag has: the body's and the carried containers'.
        public static int Capacity(int baseCells, IList<CarryPlace> place, IList<int> room)
        {
            int n = baseCells;
            foreach (int i in Carried(place, room)) n += room[i];
            return n;
        }

        // Cells in use: every cell but the carried containers.
        public static int Used(IList<CarryPlace> place, IList<int> room) => place.Count - Carried(place, room).Count;
    }
}
