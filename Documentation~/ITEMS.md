# Items (Saecula.Core.Items)

Moved from Ancient Empires on 2026-12-12 with GUIDs, names and namespaces kept (`Ancient.Data`, `Ancient.Items`), so saves, assets and tests read as before.

| File | What |
|---|---|
| `Data/ItemDef.cs` | One item row: slot, era, quality, stats, look, kind, source, stack size, shop price, cooldown group, named-piece fields, effect rows. |
| `Data/CostBundle.cs` | A price in food, wood, stone and gold. |
| `Bag/Inventory.cs`, `Inventory.Bar.cs`, `ItemBag.cs` | The bag (cells of stacks), what is worn, the keepsake, moves and sorting, save keys, the four-place item bar. |
| `Bag/ItemGrant.cs` | Give a piece by key (a named piece only once). |
| `Bag/ItemCatalog.cs` | Where the shared code finds an item: `Find` (a game's table) or `Register` (rows the game hands over); `Unknown` makes the stand-in for a key this build has no row for. |
| `Effects/*` | Effect rows, the usable test, the hard caps, the book of running effects and cooldowns. |
| `Shop/ShopBarter.cs` | The haggled price in whole coins. |

## What a game does

- **Ancient Empires** points `ItemCatalog.Find` at `GameDatabase.TryItem` (in `GameDatabase.Init` and in `CoreHostRts.Wire`). `GameDatabase.Unknown` calls `ItemCatalog.Unknown`.
- **Subura** builds its items and calls `ItemCatalog.Register` for each.

## What stays in each game

- Ancient Empires: the item table (`GameDatabase.Items*`, `NamedItems`), what effects do to the leader's body (`LeaderEffects`), item text (`ItemText`), shop stock, places and tuning (`ShopStock`, `ShopTuning`, `ShopCatalog`, `Shops`), and the windows.
- Subura: its own rows, looting and the stolen-goods mark, which use these types.

## Carrying (0.10.0)

- `ItemKind.Container` items have a `carryPlace` (`Purse`, `Belt`, `Shoulder`, `Back`) and `carryCells`. A container does not stack.
- `CarryRule` decides which containers count: one purse, two belt pouches, one shoulder bag and one pack, taking the roomiest of each from the bag. A carried container takes no cell. A spare one takes a cell like anything else.
- `Inventory.Limited` (off by default, so behaviour is unchanged) turns the limit on. Then:
  - `Capacity` is `BaseCells` (default 12) plus the carried containers' cells.
  - `CanTake` / `TryAdd` refuse what doesn't fit. `Add` always adds, so a story reward is never lost; past the limit the bag is `Over`.
- Each game supplies its own containers, true to each people and age. Examples: the Roman crumena (purse) and loculus (the legionary's leather satchel); the sarcina on its furca from the Marian reforms onward; the Greek pera (shoulder bag); Celtic and Dacian belt pouches with bronze fittings; the medieval purse, scrip and knapsack.
