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
