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

## Locomotion (0.23.0)

Gabriel, 2026-12-12: "I see crouching and vaulting are still not in, can we share full locomotion system between the 2?" The rest of the leader's movement on foot moved here, so both games crouch, climb, vault and jump alike by construction.

| File | What | Came from |
|---|---|---|
| `Traverse/TraversalRules.cs` | which ledge is vaulted, climbed (1 m / 2 m clip) or refused; the carried path; the crouch's pace, camera drop and sight numbers | Ancient Empires `Rts/TraversalRules.cs` (GUID kept) |
| `Traverse/CrouchTap.cs` | Ctrl as a tap (Ancient Empires' Ctrl is also a modifier) | Ancient Empires `Combat/CrouchTap.cs` (GUID kept) |
| `Rules/LandDrop.cs` | the landing by the drop's height: soft, hard (0.25 s), stumble (0.6 s) | `CommanderController.LandWeight` |
| `World/OnFootWorld.cs` | the game's world for the casts: terrain height, water, bridge decks, who is a person (all optional) | new |
| `World/LedgeProbe.cs` | the casts: a ledge or a wall ahead (vault, climb, refusal), a kerb to step up, an edge to drop off | `CommanderController.Traversal` + `.AnimSwaps` |
| `World/TraverseMove.cs` | the move under way: clip (the pack's vault where it has one), seconds, the body carried along the path | the same |
| `World/CrouchState.cs` | the crouch: down and up clips, the idle crouch, the creep, the eight sneak loops | the same |
| `World/JumpClips.cs` | the jump's clips: MoCap set's takeoff / air / landing by gait and foot, else the plain Mixamo jump | `CommanderController.MocapJump`, `BodyVisuals.PlayJump` |
| `World/SlopeMeter.cs` | the hill underfoot (lean, stride, pace) | `CommanderController.Slope` |
| `World/OnFootTraverser.cs` | all of the above for a walker on `OnFootMotor` and a CharacterController (Subura): `Tick` before the motor, `JumpBegin`/`JumpTick`, `NoteGround`/`Landed`, `Late` | new, from the parts |

- **Ancient Empires** keeps its partials (the key, the guard and blows folded away, the prompt, the sound, its camera) and calls the parts; nothing changed in its numbers. It sets `OnFootWorld`'s hooks in `Core/CoreHostRts.cs`.
- **Subura**'s walker (`Player/TempWalker.cs`) holds one `OnFootTraverser`; `SUBURA_SHARED_TRAVERSAL=0` turns it off.
- Still in Ancient Empires: ladders and swimming (stage 2 of `docs/plans/shared-onfoot.md` there), the roll, the mount.

## Not here yet

The blow machine (light, heavy, guard, roll, combo, hit pause) is still in `CommanderController`: it is tied to Ancient Empires' `Combatant`, `Health` and items. It moves when Subura gets fighting, behind a `IOnFootFighter` contract like `OnFootHost`.

## Checks

`Tools~/purelogic/run.sh controls` (paces, burst, walk key, skid, turn, cut, legs, landing, lean, cancel rules). `Saecula.Core.Controls` also compiles alone against Unity's DLLs with `Saecula.Core` and `Saecula.Core.Body`.

## Use and the prompt (0.25.0)

- `Ancient.Core.Interactable` (`Runtime/Interact`, assembly `Saecula.Core`): a spot the walker uses with his use key (a door, a ladder, a store, a man to talk to). Moved whole from Ancient Empires (GUID kept). `Nearest(from)` is the nearest within its own radius; `Create(parent, at, prompt, radius, onUse)` makes one; `Line(near, key)` is the prompt line ("E: talk to Opimia").
- `Ancient.Rts.UsePrompt` (`Runtime/UI`): the line low in the middle of the screen. The game calls `Show(text)` each frame with the use line, or the traversal hint (`OnFootTraverser.Prompt`, "Space: vault over") when nothing is near; null hides it.
- Ancient Empires: its controller still picks the line (F or X, the ladder's hint) and draws it in its own HUD until its foot HUD moves (stage 5). Subura: talkers are Interactables (`SUBURA_SHARED_USE`), the line goes to `UsePrompt`.

## Fighting (0.28.0)

- The rules both games' fighters share: `ComboChain` (the light chain by click timing: plain, ragged, on the cadence), `LeaderPunch` (the fists' numbers), `Grace` (a press kept a moment), `BlowPhase`, `BlowClips` (each attack clip's from, contact, to). Ancient Empires reads them where it kept its own copies before (bit for bit).
- `OnFootFighter` (`Runtime/Controls/Fight`): for a walker on `OnFootMotor`. The game answers `IOnFootFighter` (weapon, people, swing time, reach, damage, wind, the nearest foe, and the blow landing on its own foes). Each frame: `Tick(intent, transform, body, fighter, dt, now, busy, walk speed)` before the motor, then walk at `PaceMult` with `Push` added. Attack = fists (jab, cross) or the weapon's light chain; Heavy = the drawn-back blow; Guard held = the guard at block pace; Roll = 14 m/s for 0.25 s.
- Not here yet (Ancient Empires' controller only): hold-to-heavy wind-up, poise and finishers, feints, the impact freeze and camera kick, two-handed and axe styles, the shield bash. Ancient Empires' leader is not on `OnFootFighter` yet.
