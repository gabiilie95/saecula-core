# Stealth (Saecula.Core.Stealth)

Moved from Ancient Empires on 2026-12-12 with GUIDs, names and namespaces kept (`Ancient.Rts`), so the Spy class, its tests and saves read as before. Plain C#: nothing here is saved or sent; the meter is transient state.

| File | What |
|---|---|
| `Stealth.cs` | The enums (`StealthLevel`, `GuardMood`, `WatcherKind`, `Disguise`, `SpyPose`, `StealthOrderKind`), `StealthTable` (every number with its reason), `Sense` (what one watcher can make of the spy), `StealthOrder`, `Stealth` (rates, falloff, disguise, noise, meter, levels, flat geometry, wall rectangles) and `WatcherBrain` (the meter and the guard's Patrol / Suspicious / Chase / Search machine, one transition a step). |
| `StealthDistract.cs` | The stone and the whistle as numbers and `Landing`. The keys, the throw and the noise stay in the game. |
| `StealthEye.cs` (`Saecula.Core.Sight`) | `StealthHooks` (`Sight`: the wall test, `Night`: 0 day to 1 night; unset = open view, day) and `StealthEye.Observe` / `PoseOf`, which build a `Sense` from positions for a game with no watcher world of its own (Subura). |

## What a game does

- **Ancient Empires** keeps the engine side: who the watchers are, the wall test against its buildings, the HUD bar, the cones and marks, the Spy class (`Rts/Stealth.World.cs`, `Stealth.Marks.cs`, `Stealth.Cones.cs`, `Stealth.Distract.cs`'s `SpyStealth`, `Combatant.Stealth.cs`). Its `TraversalRules.CrouchFillMult` and `CrouchSightMult` are aliases of the numbers in `StealthTable`. The distraction keys are `StealthKeys`.
- **Subura** calls `StealthEye.Observe` for each guard and steps a `WatcherBrain` four times a second (`StealthTable.TickEvery`), then carries out the order it returns.

## Tuning

Every number is in `StealthTable`; Ancient Empires and Subura share them, so a change is felt in both. A game that wants other numbers must say so here first.
