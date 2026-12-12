# Crowds (Saecula.Core.Crowds)

Moved from Ancient Empires on 2026-12-12 with GUID and namespace kept (`Ancient.Rts.CityCrowdRules`).

`CityCrowdRules` is engine-free arithmetic for a city's idling townspeople (cosmetic figures, not citizens): the whole count `Visible(pop, hour, rain, mist, overcast, prosperity, winter)` (capped at 240, 120 drawn a frame), a place's `Slots`, `PlaceWeight`, `PlaceWant`, the animation `Level` by distance, and the `Pattern` of who stands in a place (chat, stand, sit, browse, walk, children).

Not moved: `CityCrowds*.cs` (the drawing: instanced figures over Ancient Empires' structures, teams, baked frames and perf marks). A game with its own places (Subura's streets) uses the rules and draws its own figures.
