# Survival (Saecula.Core.Survival)

Moved from Ancient Empires on 2026-12-12 with GUIDs, names and the `Ancient.Survival` namespace kept.

| Type | What |
|---|---|
| `SurvivalTuning` | Every number: hunger and rest pace, wounds, gear wear, what the pips show. |
| `LeaderNeeds` | Fed and Rested (0 to 100), wounds, their effects (`StaminaMax`, `StaminaRegen`, `SprintMult`, `HpMult`), `Step(dt, NeedsInputs)`, `Struck`, `Landed`, `Eat`. Plain numbers: the game feeds it the world. |
| `GearWear` | The condition of each worn piece (a side table on the slot), `FactorOf`, `Sync(Inventory)`, `Capture`/`Restore` for saves, the smith's sums (`ToolsFor`, `ToolsNeeded`, `Mend`). |
| `ISurvivalBinding` | What the game hooks the needs up to; `LeaderNeeds.binding`. |

## What a game does

- Step `LeaderNeeds` on a timer with a `NeedsInputs` (upkeep, metres walked, rest kind, treated, at home), call `Struck` when the leader takes damage and `Landed` when he lands a blow, apply `HpMult`, `StaminaRegen`, `SprintMult` and `wear.Factor(item)` to the body, `wear.Sync(inventory)` when the gear changes.
- Ancient Empires keeps: `SurvivalDirector` (binding, toasts, the smith's counter), `SurvivalHud`, `SurvivalSave`, `SurvivalMode`, `Team.survival`, and `GearWearSmith` (the smith pays in tools and gold).
