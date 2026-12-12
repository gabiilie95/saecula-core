# The compass bar (Saecula.Core.Compass)

Gabriel, 2026-11-30 (Ancient Empires) and 2026-12-12 (Subura): the third-person view always has a compass at the top centre with points of interest, for RPG-style navigation. Ancient Empires built it first; the rules moved here with names and namespace (`Ancient.Rts`) kept, and the strip's drawing was made game-free so Subura uses the same bar.

| File | What |
|---|---|
| `Pure/CompassRules.cs` | `CompassKind` (Quest, Giver, Place, Settlement, Find), `CompassMark`, and the rules: bearings (0 north = +z, clockwise), the strip's offsets (180 degrees in view), range and fade per kind, which marks show (at most 12, no two within 5 degrees, the quest on top), the mark in the middle read out, `Add` (a mark from a spot to a place, dropped out of range or under the feet). |
| `CompassStrip.cs` | The UI Toolkit strip in the host's chrome layer: cardinals, ticks every 15 degrees, diamonds with "!" or "?", the reading under the strip. `CompassStrip.Shared.Tick(marks, top)` each frame it is wanted, `Hide()` otherwise. |

## What a game does

- Fills a `List<CompassMark>` from its own systems (the followed quest, givers, places, finds) about ten times a second (`CompassRules.Add` does the bearing and the range), and calls `Tick` each frame the strip should show.
- `CompassStrip.Heading` (optional): the view's yaw in degrees; unset = the main camera's yaw. `CompassStrip.Look` (optional): the people's colours of the host.
- Names for tests: `compass.root`, `compass.strip`, `compass.tick.<i>`, `compass.mark.<i>`, `compass.read`.
- **Ancient Empires** still has its own copy (`Rts/CompassRules.cs`, `Uitk/CompassView.cs`, same names): when it pins this version it deletes the rules file and keeps `CompassSources` and `RtsHud.Compass`. **Subura** uses it from the start (`Compass/SuburaCompass.cs`).

- `CompassKind.Gate` (0.22.0): the way out of a region (a city gate, a road post); Subura uses it for its gates and milestones.
