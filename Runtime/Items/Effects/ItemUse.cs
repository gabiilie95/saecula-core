using Ancient.Data;

namespace Ancient.Items
{
    // Why an item cannot be used just now (None: it can). LeaderEffects.BlockOf works it out; the bar colours a slot by it and the sentence for it is made only when it is asked for (a click, a hover).
    public enum UseBlock : byte { None, Disabled, Nothing, NotUsable, Dead, Empty, Cooling, Pointless }

    public static class ItemUse
    {
        // Has a row that does something when it is used (a consumable's, or the active of a worn piece).
        public static bool Usable(ItemDef item)
        {
            if (item == null || item.IsUnknown || item.effects == null) return false;
            for (int i = 0; i < item.effects.Length; i++) if (item.effects[i].when == EffectWhen.Use) return true;
            return false;
        }
    }
}
