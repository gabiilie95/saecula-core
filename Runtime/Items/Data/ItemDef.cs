using Ancient.Items;
using UnityEngine;

namespace Ancient.Data
{
    // A piece of gear for the settlement's leader. Stats change how the hero fights and moves; the look fields
    // change what the hero is seen wearing.
    [CreateAssetMenu(menuName = "Ancient/Item")]
    public class ItemDef : ScriptableObject
    {
        public string key;
        public string displayName;
        public string description;
        public EquipSlot slot;
        public Era era;
        public Quality quality;

        public float damageBonus;
        public float armorBonus;
        public float healthBonus;
        public float cooldownMult = 1f;     // < 1 attacks faster, > 1 slower
        public float rangeBonus;            // metres of reach added to the weapon
        public float speedMult = 1f;        // heavy armour slows the wearer a little

        // What the hero looks like wearing it.
        public WeaponKind weaponKind;
        public ArmorKind armorKind;
        public HelmetKind helmetKind;
        public ShieldKind shieldKind;
        public bool crest;

        // Gear of one people only (the Dacian falx, the Gaulish sword, the Iberian falcata): empty = anyone can forge it.
        public FactionId[] onlyFor = new FactionId[0];
        public bool foundingOnly;            // a piece of the Founding age alone (Rome's Latin kit): not forged and not found once the team has stepped into a later age; one already worn or in the bag stays
        public bool AvailableTo(FactionId faction) => onlyFor == null || onlyFor.Length == 0 || System.Array.IndexOf(onlyFor, faction) >= 0;

        // What it costs to forge, and where.
        public string requiresBuilding;
        public float costGold, costWood, costStone;
        public int costPlanks, costTools;
        public CostBundle Cost => new CostBundle(0f, costWood, costStone, costGold);          // (the stores' part of the price; planks and tools are goods)

        // What kind of thing it is and where it comes from (docs/ITEMS_AND_SHOPS.md 2.2). Every piece forged or found in the ruins is a Forge | Cache piece of gear that stacks; a shop piece says Shop and keeps costGold at 0
        // (that is the FORGE price), so the armoury and the caches, which both pick from what has a forge price, never offer it (GameDatabase.Forgeable and RollCache look at `source` as well).
        public ItemKind kind = ItemKind.Gear;
        public ItemSource source = ItemSource.Forge | ItemSource.Cache;
        public int maxStack;                // most of it in one cell of the bag; 0: the default for its kind (Inventory.StackLimit)
        public int shopPrice;               // gold at a merchant; 0: not sold
        public byte cooldownGroup;          // 0 none; a use starts the group's cooldown for everything in it (phase 2)
        public float cooldown;              // seconds the group is shut after a use of this item
        // A named piece (Data/NamedItems.cs): one particular object a people could have owned. Plain gear leaves these empty.
        public bool named;
        public string grade = "", origin = "", maker = "", history = "";
        public string piece = "";            // the key of the PieceDef (Resources/Equipment/pieces.json, docs/MODULAR_CHARACTERS_SPEC.md) this item is when worn: any figure that wears it shows it (Rts/CharacterLoadout.cs); empty: drawn by the people's own kit as before. An item with a piece names no `models`.
        public string models = "";          // the baked pieces drawn on the leader while it is worn (kit/part, comma between): a charm's or boots' look (Rts/EquipRome.Charms.cs)
        public ItemEffect[] effects = NoEffects;          // what it does, as rows (Items/LeaderEffects reads them); gear that is only worn has none yet
        static readonly ItemEffect[] NoEffects = new ItemEffect[0];

        // The jigsaw bag (Items/Bag/BagLayout.cs): the shape the piece takes in the grid (cells wide x tall; 0: the default of its kind and slot, ItemShape.Of) and what it weighs in kilograms (0: the default, ItemShape.WeightOf).
        public int shapeW, shapeH;
        public float weight;

        // A container (kind Container): where it is carried and how many cells of the bag it gives (Items/Bag/CarryRule.cs).
        public CarryPlace carryPlace;
        public int carryCells;

        public bool IsGear => kind == ItemKind.Gear;
        public bool IsContainer => kind == ItemKind.Container && carryPlace != CarryPlace.None && carryCells > 0;
        public bool IsUnknown => kind == ItemKind.Unknown;
        public bool unknownWorn;            // Unknown only: the file had it worn (it is written back among the worn pieces, not the bag's)

        // What the piece does, one line for each thing it changes ("+8 dmg", "+3 armor", "20% faster"); the gear window lists them and Summary() runs them together.
        public void StatLines(System.Collections.Generic.List<string> into)
        {
            if (damageBonus != 0) into.Add($"+{damageBonus:0} dmg");
            if (armorBonus != 0) into.Add($"+{armorBonus:0} armor");
            if (healthBonus != 0) into.Add($"+{healthBonus:0} hp");
            if (!Mathf.Approximately(cooldownMult, 1f)) into.Add(cooldownMult < 1f ? $"{(1f - cooldownMult) * 100f:0}% faster" : $"{(cooldownMult - 1f) * 100f:0}% slower");
            if (rangeBonus != 0) into.Add($"+{rangeBonus:0.0} m reach");
            if (!Mathf.Approximately(speedMult, 1f)) into.Add($"{(speedMult - 1f) * 100f:+0;-0}% speed");
        }

        static readonly System.Collections.Generic.List<string> statScratch = new System.Collections.Generic.List<string>(6);
        public string Summary()
        {
            var s = $"{displayName}";
            statScratch.Clear();
            StatLines(statScratch);
            foreach (var line in statScratch) s += "  " + line;
            return s;
        }

        public string CostText()
        {
            string s = "";
            void Add(float n, string what) { if (n > 0f) s += (s.Length > 0 ? ", " : "") + $"{n:0} {what}"; }
            Add(costGold, "gold"); Add(costWood, "wood"); Add(costStone, "stone"); Add(costPlanks, "planks"); Add(costTools, "tools");
            return s.Length == 0 ? "free" : s;
        }
    }
}
