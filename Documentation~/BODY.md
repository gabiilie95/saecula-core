# The on-foot body (`Runtime/Body`, assembly `Saecula.Core.Body`)

Moved from Ancient Empires on 2026-12-11 (Gabriel: Subura's on-foot play must feel the same; "have a shared control module, so that we can share on foot controls between games"). Ancient Empires' branches: `feature/body-seams` (the body stopped naming the strategy game) and `feature/body-to-core` (the game deletes its copy and reads this one).

## What is here

`HumanoidBody` (all its partials) and everything it needs: the clip libraries and packs (`CombatClips`, `EverydayClips`, `TownsfolkClips`, `VillageLifeClips`, `Ual2Clips`, `MeleeMocap`, ...), the clip table (`HumanoidBody.ClipPacks`), `ResponseTable`, `BodyState`, `BodyPosture`, `SpringRules`, `MeleeFeel`, `BlowTempo`, `AttackTable`, the cloth, foot IK, gait, ragdoll blend, first-person pose, and the small core helpers they use (`ClipLib`, `Log`, `ShaderLib`, `ProcTex`, `Prims`, `CameraShake`, ...). 233 files. Namespaces are still `Ancient.Rts`, `Ancient.Combat`, `Ancient.Core`, `Ancient.Data` (a later rename step; the game's callers did not have to change).

The animation clips, body prefabs and textures the body loads by `Resources` path are NOT here yet: they stay in Ancient Empires' `Resources`. A game without them gets a body with no clips (each loader logs what is missing once: `AssetLookup.Missing`). Moving the assets (licences per pack in `THIRD_PARTY.md`) is the next step for Subura.

## What a game fills (at start-up, before the first body: `RuntimeInitializeOnLoadMethod(SubsystemRegistration)` and, in the editor, `InitializeOnLoadMethod`)

- `OnFootHost` (`Runtime/Body/Rts/OnFootHost.cs`): `LandActive`/`LandHeight` (the ground), `FeetIgnore`, `IsCreature`, `CollectPeople` (for animation LOD), `Leader` (an `IOnFootLeader`: the player's on-foot controller), `PlayerHero`, `Eyes` (an `IBodyEyes`: the first-person camera), `BlowWindow`, `IsShieldFace`, `GripAlong`/`GripDepth`, `ArmourOwner`/`ArmourStepSet`, `Hoof`, `FootPlanted` (step sounds), `OnlineLocked`. Every hook has a safe default (a flat world at height 0, no leader, no first person, silence).
- `Saecula.Core.Settings.Switches`: `Resolve` (the game's switch table), `BatchDefaultsNow`, `PlayProfileNow`. The body's keys keep the names Ancient Empires gave them (`ANCIENT_TAP_AT_PRESS`, ...); a game may translate keys in `Resolve`.
- `CoreWatch.Active`/`Slow` and `CoreMarks.BodyUpdate`/`BodyLateUpdate`/`SpawnGraph` (`.Mark`): optional.

Ancient Empires: `Rts/OnFootHostRts.cs` and `Core/CoreHostRts.cs`.

## Checking that the package stands alone (no Unity)

Compile `Runtime/**/*.cs` with dotnet against Unity's managed DLLs and nothing of either game (the same csproj as Ancient Empires' `tools/compile-check`, without the game's folder). On 2026-12-11 the only errors were the stub gap `AssetDatabase` (UnityEditor is not in the stub set; the code is inside `#if UNITY_EDITOR`).

## Next

1. Subura: copy the needed clip packs and a body into its own `Resources` (or move them here), fill `OnFootHost` and `Switches`, and replace `People/StandInBody.cs`.
2. Shared on-foot controls: `CommanderController`'s on-foot part, the input mapping, melee timing (wind-up, tap at press) as `Runtime/Controls`.
3. Rename the namespaces to `Saecula.Core.Body`.
