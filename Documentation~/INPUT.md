# Input (Saecula.Core.Input)

Moved from Ancient Empires on 2026-12-12 with GUIDs, names and namespaces kept (`Ancient.Combat.PadInput`, `Ancient.Combat.GameInput`).

| Type | What |
|---|---|
| `PadInput` | The controller reader: sticks with a radial dead zone, triggers (rest calibration, a trigger that never rests is ignored), d-pad edges, face and shoulder buttons (Xbox naming), the device last used (`Active`), Options > Controller (`Setting`: Auto / On / Off). |
| `GameInput` | What an action means on every device: attack, guard, jump, roll, sprint, interact, missile and weapon keys, placing and line laying, `Move()`. |
| `IPadSource`, `LegacyPadSource`, `PadSource.Now` | Where the raw state comes from. |
| `PadHooks` | What the reader asks its game. |

## A game on the classic Input Manager (Ancient Empires)

Nothing to do: `LegacyPadSource` is the default and calls `UnityEngine.Input` exactly as before. The Input Manager needs the axes `PadLX PadLY PadRX PadRY PadLT PadRT PadDX PadDY` (see Ancient Empires' `docs/CONTROLLER.md`).

## A game on the new Input System (Subura)

`UnityEngine.Input` throws there, so the game sets `PadSource.Now` to a source over `Gamepad.current`, `Keyboard.current` and `Mouse.current` (Subura: `Input/NewPadSource.cs`): pad buttons answer `KeyCode.JoystickButton0..19`, the axes answer the `Pad*` names (and `Horizontal`, `Vertical`, `Mouse X`, `Mouse Y`).

## Hooks

`NavigatingNow` (a window or menu is steered by the pad), `OwnsDpadNow` (the army's ring), `MouseNow` (the pointer; Ancient Empires gives the second-monitor corrected one), `PrefKey` (PlayerPrefs key of the controller option, default `ancient.pad`).
