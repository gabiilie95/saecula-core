using Ancient.Data;

namespace Ancient.Items
{
    // The shape and the weight of a piece in the jigsaw bag (Documentation~/ITEMS.md, "The jigsaw bag"): what its row says, or a default of its kind and slot. Plain C#. A stack is one shape however many pieces it holds.
    public static class ItemShape
    {
        public struct Size { public int w, h; public Size(int w, int h) { this.w = w; this.h = h; } }

        public static Size Of(ItemDef it)
        {
            if (it == null) return new Size(1, 1);
            if (it.shapeW > 0 && it.shapeH > 0) return new Size(it.shapeW, it.shapeH);
            if (it.kind == ItemKind.Container)
            {
                switch (it.carryPlace) { case CarryPlace.Back: return new Size(3, 3); case CarryPlace.Shoulder: return new Size(2, 2); case CarryPlace.Belt: return new Size(2, 1); default: return new Size(1, 1); }
            }
            if (it.kind != ItemKind.Gear) return new Size(1, 1);
            switch (it.slot)
            {
                case EquipSlot.Weapon: return new Size(1, 3);
                case EquipSlot.Shield: return new Size(2, 2);
                case EquipSlot.Helmet: return new Size(2, 2);
                case EquipSlot.Armor: return new Size(2, 3);
                case EquipSlot.Boots: return new Size(2, 1);
                default: return new Size(1, 1);
            }
        }

        // Kilograms of one piece.
        public static float WeightOf(ItemDef it)
        {
            if (it == null) return 0f;
            if (it.weight > 0f) return it.weight;
            if (it.kind == ItemKind.Container) return it.carryPlace == CarryPlace.Back ? 1.5f : it.carryPlace == CarryPlace.Shoulder ? 0.8f : 0.3f;
            if (it.kind != ItemKind.Gear) return 0.3f;
            switch (it.slot)
            {
                case EquipSlot.Weapon: return 1.8f;
                case EquipSlot.Shield: return 4.0f;
                case EquipSlot.Helmet: return 1.5f;
                case EquipSlot.Armor: return 6.0f;
                case EquipSlot.Boots: return 1.0f;
                default: return 0.2f;
            }
        }
    }

    // How much he can carry and how the load tells on him (Documentation~/ITEMS.md). Light up to the limit, then slower and slower, and past MaxOver he cannot take more. Plain C#.
    public static class BagWeight
    {
        public static float Base = 20f;                // kilograms the body carries easily
        public static float PerCarrierCell = 1.2f;     // each cell a carried container gives lets him carry a little more
        public const float SlowAt = 1f;                // load / limit where he slows
        public const float MaxOver = 1.5f;             // load / limit past which nothing more is taken
        public const float SlowestSpeed = 0.55f;       // walking speed at MaxOver

        public static float Load(Inventory inv)
        {
            float w = 0f;
            for (int i = 0; i < inv.bag.Count; i++) w += ItemShape.WeightOf(inv.bag[i]) * inv.bag.CountAt(i);
            foreach (var kv in inv.equipped) w += ItemShape.WeightOf(kv.Value);
            return w;
        }

        public static float Limit(Inventory inv)
        {
            int carried = 0;
            foreach (int i in inv.CarriedCells()) carried += inv.bag[i].carryCells;
            return Base + carried * PerCarrierCell;
        }

        // 1 when light, falling to SlowestSpeed at MaxOver.
        public static float SpeedFactor(float load, float limit)
        {
            if (limit <= 0f) return 1f;
            float r = load / limit;
            if (r <= SlowAt) return 1f;
            float t = System.Math.Min(1f, (r - SlowAt) / (MaxOver - SlowAt));
            return 1f + (SlowestSpeed - 1f) * t;
        }

        public static float SpeedFactor(Inventory inv) => SpeedFactor(Load(inv), Limit(inv));

        // May `count` more pieces of `item` be taken without passing MaxOver?
        public static bool CanTake(Inventory inv, ItemDef item, int count = 1) => Load(inv) + ItemShape.WeightOf(item) * count <= Limit(inv) * MaxOver;
    }
}
