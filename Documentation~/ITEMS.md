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

## Carrying (0.13.0)

- `ItemKind.Container` items have a `carryPlace` (`Purse`, `Belt`, `Shoulder`, `Back`) and `carryCells`. A container does not stack.
- `CarryRule` decides which containers count: one purse, two belt pouches, one shoulder bag and one pack, taking the roomiest of each from the bag. A carried container takes no cell. A spare one takes a cell like anything else.
- `Inventory.Limited` (off by default, so behaviour is unchanged) turns the limit on. Then:
  - `Capacity` is `BaseCells` (default 12) plus the carried containers' cells.
  - `CanTake` / `TryAdd` refuse what doesn't fit. `Add` always adds, so a story reward is never lost; past the limit the bag is `Over`.
- Each game supplies its own containers, true to each people and age. Examples: the Roman crumena (purse) and loculus (the legionary's leather satchel); the sarcina on its furca from the Marian reforms onward; the Greek pera (shoulder bag); Celtic and Dacian belt pouches with bronze fittings; the medieval purse, scrip and knapsack.

## The jigsaw bag (0.23.0)

Pieces have a shape and a weight, and the bag is rectangular regions you fit them into (as in Resident Evil's case). `Runtime/UI/BagGrid.cs` draws and moves it on the UI Toolkit kit (both games); the rules are plain C# with pure areas `baggrid` and `jigsaw`.

- **Shape and weight** (`Items/Bag/ItemShape.cs`): `ItemDef.shapeW`, `shapeH` (squares) and `weight` (kg); 0 = the default of the kind and slot (spear 1x3, shield 2x2, helmet 2x2, armour 2x3, boots 2x1, charm and consumables 1x1; containers by where they hang). A stack is one shape however many pieces it holds.
- **Regions** (`Items/Bag/BagLayout.cs`): the body (`BaseCells` squares: 3x2 for 6) and one region per CARRIED container (`CarryRule`: purse, two belt pouches, shoulder bag, pack), sized from its cells. The inventory stays the ordered list of cells (saves and the gear window are as before); `BagLayout` is a layout over it, kept next to it, and `Sync(inv)` after any change keeps placed cells where they are, puts new ones in the first place they fit (turned if need be) and leaves a cell that fits nowhere unplaced (the "No room" strip; the bag is Over). `Place`, `CanPlace`, `Rotate`, `At`, `WouldFit`, `CanTake(inv, item, count)` (room and weight).
- **Weight** (`BagWeight`): limit = 20 kg + 1.2 kg per cell of carried containers; light up to it, then the walking speed falls to 0.55 at 1.5x the limit, and nothing more is taken past that. `BagWeight.SpeedFactor(inv)` is what a game multiplies its speed by. `Base` and `PerCarrierCell` are the game's to set.
- **Drag** (`BagGrid`): press a piece and move to drag; R, Space or the mouse wheel turns it; squares go green where it fits and red where not; dropped on a stack of the same item the pieces join; right button or Shift splits ONE piece off. A click (no move) calls `OnClick(cell)`. Hooks: `OnClick`, `OnMoved`, `Label`, `Icon`, `Tip`; `TryDrop` makes the same drop from code.
- The older linear helper `BagGridRules` (slots in bag order) stays for a game that wants the plain grid. Ancient Empires' gear window keeps its own doll-slot drag (`Rts/GearDrag.cs`) until its stage 5 UI moves onto this; its bag has no layout until it creates a `BagLayout`.
