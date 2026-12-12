namespace Ancient.Data
{
    public enum FactionId { Rome, Celts, Carthage, Dacians, Greeks, Franks, Norse, Lombards, Magyars }

    // The three kinds of troop a city can field, each with its own progression line.
    public enum Role { Infantry, Ranged, Cavalry, Siege }

    public enum ResType { Food, Wood, Gold, Stone }

    // The leader's worn slots. The order is the doll's order and the order of wear tables (Survival/GearWear.cs); new slots are only ever added at the end (Boots and Charm, 2026-10-25).
    public enum EquipSlot { Weapon, Shield, Helmet, Armor, Boots, Charm }

    // What an item is. Gear is worn in its slot; a Consumable is used up (a stack in the bag, docs/ITEMS_AND_SHOPS.md); Unknown stands in the bag for a key this build does not have (it is kept, shown as a grey '?', and written back
    // as it was, so a leader file that passes between two machines on two builds loses nothing). A Container (a purse, a pouch, a satchel, a pack) gives the bag more cells while it is carried (Items/Bag/Inventory.Carry.cs).
    public enum ItemKind : byte { Gear = 0, Consumable = 1, Unknown = 2, Container = 3 }

    // Where a container is carried, and so how many of its kind count at once (Items/Bag/CarryRule.cs): one purse, two belt pouches, one bag on the shoulder, one pack on the back.
    public enum CarryPlace : byte { None = 0, Purse = 1, Belt = 2, Shoulder = 3, Back = 4 }

    // Where an item can come from. The forge (the armoury tab) and the ruins' caches draw only from the pieces that say so; a Shop piece is bought and never leaks into either.
    [System.Flags] public enum ItemSource : byte { Forge = 1, Cache = 2, Shop = 4, Named = 8 }

    // How well a piece of gear was made. Fine and masterwork pieces are stronger and cost more to forge.
    public enum Quality { Common, Fine, Masterwork }

    // Ordered. The int values are saved and sent as they are (Ancient 0 and Medieval 1 are what every old save holds), so they never change; Founding is -1 so that it can stand in
    // front of them (docs/AGES.md). Nothing may index an array or fill a byte with the raw value: Eras.Slot, Eras.Clamp and Eras.FromSlot are the ways in (Data/Eras.cs).
    // Gunpowder (2) and Musket (3, the Age of the Musket) are reserved: they are encoded, saved and sent like any era but have no content and cannot be played (Eras.Playable, docs/GUNPOWDER_AGES.md P0).
    public enum Era { Founding = -1, Ancient = 0, Medieval = 1, Gunpowder = 2, Musket = 3 }
}
