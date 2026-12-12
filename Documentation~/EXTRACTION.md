# Extraction order (decided 2026-12-10)

Each step is one job: move the system here, switch Ancient Empires to it (its own branch, compile check, smoke sections, runner), then pin the new commit in both games.

| Step | System | From Ancient Empires | Notes |
| --- | --- | --- | --- |
| 1 | Switches and dev menu backbone (`Env`, `DebugSettings`, `DebugSetting`, `Log`) | `Scripts/Core` | `Env` reads `DebugSettings` (menu overrides, the online host's values): the online part stays in the game behind an interface. Switch prefixes stay per game (`ANCIENT_*`, `SUBURA_*`). |
| 2 | **Body moved 2026-12-11 (0.5.0, `Documentation~/BODY.md`); the on-foot controls' shared part 2026-12-11 (0.6.0, `Documentation~/CONTROLS.md`); the blow machine of `CommanderController` is next.** The on-foot stack, whole: `HumanoidBody` (102 partials, about 11,300 lines), the on-foot leader controller and melee feel, clip table and response table, reaction springs, cloth sway, elbow fix | `Rts/HumanoidBody*.cs`, `CommanderController*`, `Combat/MeleeFeel`, `Core/ClipLib.cs`, `Rts/Cloth*.cs` | Waits for Ancient Empires' animation rework (one clip table, one blend-time table, one body state machine) to land in `dev`. One direct reference to `Match` to cut. |
| 2c | **Pad reader and action map moved 2026-12-12 (0.10.0, `Documentation~/INPUT.md`).** | `Combat/PadInput.cs` | Over `IPadSource`: classic Input Manager or the new Input System. |
| 2e | **Survival rules moved 2026-12-12 (0.15.0, `Documentation~/SURVIVAL.md`).** | `Survival/LeaderNeeds.cs`, `GearWear.cs`, `SurvivalTuning.cs` | The director, HUD, save part and the smith's payment stay in the game. |
| 3 | Characters (started 0.3.0: `KitPack`, `KitMeshes`): bodies, hair, townsfolk variety, tunics, Roman kit, character creator | Quaternius bodies, townsfolk and kit code, UITK creator | |
| 3b | **Stealth rules moved 2026-12-12 (0.12.0, `Documentation~/STEALTH.md`)**: the meter, levels, noise and guard moods; the Spy class and the watcher world stay in each game | `Rts/Stealth.cs`, `Rts/Stealth.Distract.cs` (numbers) | |
| 4 | Crowds (**rules moved 2026-12-12, 0.14.0, `Documentation~/CROWDS.md`; the drawing waits for a structure/team seam**) | `Rts/CityCrowds*.cs`, `CityCrowdRules.cs` | |
| 5 | **Started 2026-12-12 (0.9.0, `Documentation~/BUILDINGS.md`): 22 Roman city models and 18 rooms are in the art package `com.saecula.buildings`, the reader and loader in `Runtime/Buildings`; the Blender scripts are still in Ancient Empires.** Roman city art and its Blender build scripts | `Art`, `tools/blender`, `MedKit` | Licences per piece in `THIRD_PARTY.md`. |
| 6 | Hours lighting, atmosphere, fire and smoke | lighting code, `PackFx` | URP versions of the shaders. |
| 7 | Saves with the save guard, accounts, launcher and release tools | `Saves`, `Accounts`, `tools/launcher`, `server` | |

Sound helpers and footsteps (audit step 2): moved 2026-12-12 as 0.11.0 (`Documentation~/AUDIO.md`): the pure parts and `Footfalls` through hooks; the pack, `Sfx` and music wait for a shared cue table.
