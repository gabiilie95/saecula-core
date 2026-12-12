# The shared UI Toolkit kit (`Runtime/UI`, assembly `Saecula.Core.UI`)

Gabriel, 2026-12-12: "Let's share whatever we can from UI as well". Ancient Empires' interface is moving to UI Toolkit (its `docs/plans/ui-toolkit-migration.md`); the foundation every screen stands on is here now, so Subura's screens are built the same way and look the same.

## What is here (moved with GUIDs, names and namespace `Ancient.Rts` kept)

| File | What |
|---|---|
| `UitkHost.cs` | the one panel (PanelSettings in code, 1280 x 720 reference, Expand), layers `ae.chrome` / `ae.windows` / `ae.overlay`, the tooltip, the hit test (`Over`, `PickName`), the pad driver, the event system |
| `UitkTheme.cs` + `Runtime/Resources/Uitk/*.uss, *.tss` | the people's colours (`theme-<people>.uss` variables `--ae-*`) over `ancient-base.uss`, and painted frames (`ArtKind`) from the game |
| `UitkWindow.cs` | a framed window with title and X, and the stack Esc and the pad's B walk (`UitkWindows`) |
| `El.cs`, `UitkPage.cs` | the builders (Box, Row, Panel, Text, Title, Btn, Chip, Slot, Bar, Scroll, Tip) and a page that is rebuilt only when it changed |
| `UitkTest.cs` | find, click, submit, read text and classes by element name (tests and picture runs) |
| `MapPen.cs` | drawing helpers for map views (Painter2D) |
| `UitkSwitch.cs` | `ANCIENT_UITK` and `ANCIENT_UITK_<SCREEN>` switches (through `Switches`, so Subura reads `SUBURA_UITK...` first) |
| `UitkDisplaySync.cs`, `UitkPointerBridge.cs`, `UitkDisplayPick.cs`, `UitkPointerWatch.cs` | the second-monitor click fixes (the last two engine-free, checked in Ancient Empires' pure areas `uitkdisplay`, `uitkpointer`) |
| `TalkPlate.cs` (new) | a conversation plate: speaker, words, numbered answers or one "go on" button, Skip; the game drives it (`Show`, `Move`, `Take`, `Hide`) |
| `UitkHooks.cs` (new) | what a game answers (below) |

## UitkHooks

`UserScale`, `HideChrome`, `TipFloor` (a dock's top edge, or NaN), `Mouse`, `MouseLeftHeld`, `PadActive`, `PadBusy`, `PadMove` (D-pad edge 1-4), `Art` (a people's frame texture for an `ArtKind`, or null for colours only), `InputModuleType` (the event system's input module by type name: the legacy `StandaloneInputModule` by default; Subura uses the Input System's `InputSystemUIInputModule`). Ancient Empires fills them in `Rts/Uitk/UitkHooksRts.cs`, Subura in `People/SuburaHost.cs`.

## Not here

The screens themselves (gear, tech tree, market, journal, key help, minimap...) read Ancient Empires' data, and the glyph icons need its icon atlas: they stay in the game. A screen moves here when it stands on its own (as `TalkPlate` does).

## On-foot HUD and map (0.26.0)

- `FootHudView` (moved from Ancient Empires with `HudCalmRules`, `Runtime/UI/Pure`): the calm on-foot HUD's plates (status, pack, sheathe, keys, the army chip) and the advisor box (NEXT). The game fills `FootHudData` each frame; `calm` false shows every group at full strength. `AdvisorHead` is the box's heading.
- `MapRaster.Paint(cut, region, px, extra)` paints a region of the shared Rome map (streets, buildings, open ground, a game's laid plots) into a `MapPicture`; `MapPanel.ToTexture` makes its texture once. `MapPanel(false)` is the small map (a square of `Span` metres around the walker, upper right, under the compass), `MapPanel(true)` the big one (the whole region, a scrim, a title). `Tick(picture, texture, at, yaw)` each frame, `Hide()` when not wanted; `Marks` paints the game's own marks with `MapPen`.
- `MapFrame` (0.27.0) builds the frame, box, picture and N for `MapPanel` and for Ancient Empires' own minimap (`Rts/Uitk/MinimapView`, whose fog, layers, bells and overview clicks stay its own).
