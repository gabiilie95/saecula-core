# Shared buildings (0.9.0, 2026-12-12)

Gabriel asked (2026-12-12) to move the Ancient Empires buildings Subura can use into the shared code, and for the buildings and interiors Subura still needs. Two parts:

- **The art** is its own package, `com.saecula.buildings` (repo `gabiilie95/saecula-buildings`; Gabriel chose a separate art repo, like the clips). Its README has the layout.
- **The code** is here: `Runtime/Buildings`, assembly `Saecula.Core.Buildings`.

## What a building is

| File (art package) | What |
|---|---|
| `Art/<Set>/<Model>.fbx` | the outside: parts `Body`, `Roof`, `Details` on one atlas; the door side arrives on -z |
| `<Model>_atlas.png` | baked colour |
| `Resources/ModelledArt/Ao/<Model>.png` | broad occlusion on the same UVs |
| `<Model>.manifest.json` | bounds, plot, door, room box, `Solid_*` boxes (frame: x across, y up, +z the street) |
| `Interiors/<id>_interior.fbx`, `_atlas.png`, `.json` | the hand-made room in the outside's frame, and its sidecar: rooms, doorways, wall and furniture boxes, stairs, lights, `Work_*` / `Seat_*` / `Bed_*` places |

The formats are Ancient Empires' (its `docs/MODELLED_ART.md` and `docs/MODELLED_INTERIORS.md`).

## Using one (Subura)

```csharp
var b = BuildingPiece.Build("RomanTavern", parent, plotMiddleOnGround, yaw, new BuildOptions { BaseLit = myUrpLitMaterial });
if (b.Spawn("Work_Bar", out var at, out var facing)) PlaceKeeper(at, facing);
```

- `BaseLit`: the game's lit material to copy. **A URP player build must pass one** (a material made in the editor and shipped: never `Shader.Find`). For the occlusion map the shipped material needs URP Lit's occlusion variant, so the base material should have an occlusion map assigned (any small white texture) or the keyword is stripped from the build; `Occlusion = false` skips it.
- The model is turned half a turn so +z is the street, as the manifest says.
- With a room: the doorways the sidecar flags `exterior` (and its `cut_doors`) are cut through the model's wall (`MeshCut`), unless the manifest says the doorway is real (`game.room.real`). The room's walls, furniture, floors and stairs collide; a manifest solid that holds a room is left out.
- Lamps and hearths become point lights (four at most by default); daylight hints are left to the game.
- A model whose meshes are not readable keeps its painted door and gets no room (a warning says so).

## What is shared (2026-12-12)

Roman, Ancient age (Republic): Insula tiers 1 to 3 and the street insula, Tavern (a popina with a lodging room), Shrine, Domus tiers 1 to 3, Bakery, Well, Dyeworks, Toolsmith, Weaver, Armourer, Horrea, Storehouse, Market (macellum), Thermae, Basilica, Temple of Saturn and its cella. Rooms: all but the Shrine, the Well, the Dyeworks and the street insula.

Not moved: the hub's taberna rows (they draw with Ancient Empires' environment atlas), Founding and Medieval sets, camps and walls, the other peoples.

## Ancient Empires

Its own loader, table and room code are unchanged; the moved files keep their GUIDs, so its art libraries still point at them. What changed there (`feature/buildings-to-core`): the folders its importer, manifest reader and tools look in include the package's.

## Next

- New Roman city models for Subura (popina with its counter, the crossroads shrine, the collegium's hall, late-Republic tenements) are generated in Ancient Empires' Blender pipeline and committed to the art package.
- Windows cut through for daylight (`windows` in the sidecar), people at the room's places, door leaves.
- The Blender pipeline itself moves last (extraction step 5).

## 0.18.0: rooms in the light, windows cut

- `BuildOptions.LampScale` / `LampReach`: the sidecars' lamp numbers suit the Built-in pipeline (its falloff is capped at the lamp's own brightness). Under URP a lamp a hand from a wall burns it white: a URP game passes about 0.3.
- `BuildOptions.ShellShadows` (on): where a room stands, the shell's faces cast shadows from both sides and the room's own meshes cast none, so the sun (when the game's sun casts shadows) reaches the room only through its real openings.
- `BuildOptions.Windows` (on): the room's `windows` rows are cut through the shell like its doorways (`InteriorSidecar.WindowCuts`, the wall's thickness only), unless the manifest says the model's openings are real (`game.room.real`). `BuiltBuilding.WindowsCut` counts them.

## 0.20.0: windows lit at night

The bake writes a model's windows into its manifest (`windows`: Ancient Empires `tools/blender/buildings/bld_fid5.py` records every window it sets in; `BuildingManifest.Windows`). With `BuildOptions.Glow` (an unlit material the game ships: never `Shader.Find` in a player) `BuildingPiece.Build` makes one mesh of panes at the back of the reveals for `GlowShare` of a hundred open windows, off by default; the game calls `BuiltBuilding.SetGlow(k, colour)` with its night (0 day, 1 night).
