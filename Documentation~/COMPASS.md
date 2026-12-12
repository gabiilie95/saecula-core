# The compass strip (`Saecula.Core.Compass`, `Runtime/Compass`)

Gabriel, 2026-12-12: "we also need the compass system" for Subura. Ancient Empires' compass bar (owner, 2026-11-30: "third person should always have a compass top center of screen with POIs") moved here in a form both games can drive. Namespace `Saecula.Core.Compass` (Ancient Empires keeps its own `Ancient.Rts` copy until it moves onto this one, so there is no clash).

- `CompassRules` (engine-free, `Runtime/Compass/Pure`): bearings (0 = north = +z, clockwise), where a bearing stands on the 180 degree strip, which marks are drawn (range by kind, fade, the quest on top, no two on one spot, at most 12), the mark in the middle read out ("Porta Esquilina, 380 m"), cardinals. Kinds: `Quest` `Giver` `Place` `Gate` `Settlement` `Find`. `Gate` is new: the way out of a region (a city gate, a road post), shown from 1.2 km.
- `CompassRules.Add(list, kind, name, id, fromX, fromZ, toX, toZ)` makes a mark from where the viewer stands (dropped in range or on top of the viewer).
- `CompassView.Shared.Tick(marks, heading, top)` draws the strip in the UI Toolkit host's chrome layer (element names `compass.*`); `Hide()` otherwise. `Reading` and `FocusId` say what is read out.
- A game's switch: Ancient Empires `ANCIENT_COMPASS`, Subura `SUBURA_COMPASS`.
- Pure suite area `compass`.
