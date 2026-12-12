# The shared Rome map

Gabriel, 2026-12-10: build the Subura's city map and use a part of it as Ancient Empires' (Saecula's) hub.

## Decisions (owner decided, 2026-12-10)

- **Scale: compressed.** Streets, buildings and landmarks at true size and shape; the distances between districts about a third of the real ones.
- **The hub's cut: the Forum to the Porta Capena along the real route** (past the Velia, down the valley between the Palatine and the Caelian to the gate where the Via Appia begins).
- **The road to the Porta Capena lies on Rome's real ground, the valley shortened** (owner decided 2026-12-10, "Real valley, shortened"): Ancient Empires' hub stands on the real heights of Rome (its `Resources/Ground/rome`), on which the first compressed line ran 30 to 38 m up on the Palatine. The road now leaves the Forum's east end, crosses the Velia's northern shoulder on the line of least grade (at most about 21 %), drops into the valley of the later Colosseum and runs south between the Palatine and the Caelian; the gate stands about 330 m short of its real place, so the walk is about 700 m. That district is not compressed sideways (the hills stand where they are); the Subura still is.
- **Extent: core Rome first:** the Subura, the Argiletum, the Forum, the Palatine, the Velabrum and Forum Boarium, the Tiber docks, the Circus valley to the Porta Capena. The Aventine, the Campus Martius and Ostia later.

## How it is built

- **One file:** `Runtime/Resources/SaeculaMap/rome_map.json`, written by `Tools~/map/build_map.py` (edit the script, re-run it, commit both).
- **One frame: Ancient Empires' Republican hub frame.** x along the Forum's axis (the Capitoline west), z toward the Subura (the Palatine at -z), y up, metres. The hub's area needs no transform.
- **Years, not eras.** Every street and thing stands `from` to `to` (BC negative). A cut is a region at a year: the hub's 210 BC, the Subura's 58 BC. The Temple of Honos (234 BC) shows in the hub; Marcellus' Honos and Virtus (205 BC) does not yet.
- **Layers.** `plot` (houses, shops, the popina), `landmark` (temples, gates, fountains, squares, the Palatine's slope stand-in), and the hub's own `piece`, `post`, `prop`, `spot`, each with its original record under `src`.
- **Generated houses.** `PlotFill` lays houses along the streets marked `fill`: doors to the street, never on a street, a landmark, an authored plot or another house; the Subura's insulae 4 to 6 storeys. Deterministic per seed.
- **Pure code** (`Runtime/Map/Pure`: `MiniJson`, `RomeMap`, `Geo`, `PlotFill`, `LayerExport`): no engine, so both games and the plain-dotnet suite (`Tools~/purelogic/run.sh`) run the same code.
- **Pictures:** `SAECULA_MAP_DUMP=<dir> Tools~/purelogic/run.sh plotfill`, then `Tools~/map/plan.py <dir>/subura.json out.png`.

## Regions

| Region | Year | What |
| --- | --- | --- |
| `hub-republic` | 210 BC | Ancient Empires' hub exactly as today (`capital_slice_republic.json`) |
| `hub-capena` | 210 BC | The hub plus the road to the Porta Capena on the real valley (x to 600, z to -340) |
| `subura-slice` | 58 BC | Subura's vertical slice block (250 x 196 m on the Clivus Suburanus, the crossroads square, the popina) |
| `subura` | 58 BC | The whole Subura: Argiletum, Clivus Suburanus to the Porta Esquilina, Vicus Patricius to the Porta Viminalis |
| `subura-forum` | 58 BC | The Forum of 58 BC, the Argiletum, the Subura and the Esquiline fields as one walked place (two parts, 0.29.0; `Documentation~/FORUM.md`) |
| `palatine`, `velabrum`, `forum-boarium`, `docks`, `circus` | 58 BC | Planned only |

## Ancient Empires' side (an Ancient Empires job, through its runner)

1. Pin this package in Ancient Empires (after extraction step 1, or on its own: the map has no dependency).
2. `CapitalLayout.Load(Rome, "republic")` behind a new switch `ANCIENT_SHARED_HUB` (on in play once green): read `rome_map.json`, cut `hub-republic` at 210 BC, `LayerExport.Export` it, and parse that as the hub. The pure area `hubroundtrip` already proves the result equals today's file, so every hub smoke must stay green unchanged.
3. Then switch the cut to `hub-capena`: turn the map's own streets and landmarks (the road to the Porta Capena, the gate, the temples, the spring, the Palatine slope) into `CapitalPiece`/`CapitalRoad` records, move the hub's exit to the Porta Capena gateway, and widen the Servian wall ring (`CapitalLayout.Servian.cs`) and the hub's bounds. New hub smoke and shot set for the route.
4. Later, Ancient Empires' Forum edits are made in the map, not in `capital_slice_republic.json` (the fixture here is refreshed from the map).

## Still to do on the map

- Fill the Subura's block interiors (back insulae, courtyards, stairs) and the route's Caelian side.
- The Palatine as a hill, the Circus Maximus, the Velabrum, Forum Boarium and docks.
- A late-Republic (58 BC) Forum layer, so Subura can walk into the Forum of its own time.
