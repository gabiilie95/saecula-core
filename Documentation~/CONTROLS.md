# The shared on-foot controls (`Runtime/Controls`, assembly `Saecula.Core.Controls`)

Gabriel, 2026-12-11: "have a shared control module, so that we can share on foot controls between games". Both games read the same intent and walk with the same motor parts, so the player on foot feels the same in Ancient Empires and in Subura.

## What is here

| File | What | Came from |
|---|---|---|
| `Intent/FounderIntent.cs` | `FounderButtons` (bits unchanged: Ancient Empires' wire packs them) and `FounderIntent`: one frame of what the player is told to do | Ancient Empires `Combat/FounderInput.cs` |
| `Intent/IOnFootInput.cs` | `IOnFootInput` (Read, Took, Local) with no game type in it; `FixedOnFootInput` for tests and picture runs | new |
| `Rules/LeaderInertia.cs` | the weight: load table, acceleration, braking, grip, turn rate, skid, landing, lean, cut, legs numbers (`ANCIENT_INERTIA*` switches, through `Switches`) | Ancient Empires `Combat/LeaderInertia.cs` (GUID kept) |
| `Rules/CancelRules.cs` | the quick cancels out of a light blow | Ancient Empires `Combat/CancelRules.cs` (GUID kept) |
| `Motor/OnFootParts.cs` | `LandStagger`, `SkidState`, `SpineLean`, `LegsRule`, `CutRule`, `SprintRamp`: the motor's small states | Ancient Empires `CommanderController.Inertia/.Movement/.LeaderFeel3`, same sums in the same order |
| `Motor/OnFootMotor.cs` | a whole walk (paces, walk key, sprint burst, weight, skid, cut, turn, legs, lean, landing) for a game with no controller of its own | new, built from the parts |

The paces (`LeaderPaces`), the melee timing (`MeleeFeel`, `SprintEase`, `BlowTempo`, the response table) were already in `Runtime/Body`.

## How each game uses it

- **Ancient Empires**: `CommanderController` keeps its `Update` (blows, guard, mount, ladders, swimming, the wire) and holds one of each part; its keyboard source (`LocalFounderInput`) still reads its own `GameInput`. Moving the parts changed no number: its pure area `onfootcontrols` runs the old sums against the shared ones on random inputs.
- **Subura**: the player is an `OnFootMotor` fed by an `IOnFootInput` that reads the Input System; the motor's legs and lean go to the shared body (`HumanoidBody.legsFollow`, `leanForward`, `leanSide`).

## Not here yet

The blow machine (light, heavy, guard, roll, combo, hit pause) is still in `CommanderController`: it is tied to Ancient Empires' `Combatant`, `Health` and items. It moves when Subura gets fighting, behind a `IOnFootFighter` contract like `OnFootHost`.

## Checks

`Tools~/purelogic/run.sh controls` (paces, burst, walk key, skid, turn, cut, legs, landing, lean, cancel rules). `Saecula.Core.Controls` also compiles alone against Unity's DLLs with `Saecula.Core` and `Saecula.Core.Body`.
