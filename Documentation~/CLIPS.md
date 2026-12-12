# Clip lists: each game ships only the clips it plays (0.19.0)

Owner's choice, 2026-12-12 ("Ship only used clips"). Saecula Anims (`com.saecula.anims`) held about 1 GB of clips under `Resources` folders, and Unity puts everything under `Resources` into every build: Subura's zip reached 321 MB (the publish cap is 300 MB) carrying firearm, horse and two-hand-sword clips it never plays, and both games shipped each FBX whole (its mesh, avatar and materials, not only the clips).

## How it works

- **Saecula Anims 0.2.0** keeps the clip packs under `ThirdParty/<vendor>/Clips/<key>` (not `Resources`). Only the base bodies, hair and their textures stay in `ThirdParty/Quaternius/Resources/Quaternius/{Characters,Hair,Textures}`: they are loaded by name. Clips that nothing in either game can play sit in `ThirdParty/<vendor>/Unwired~/` (a `~` folder is not imported at all; wiring one means moving it back under `Clips`).
- A clip's **key** is its path under `Clips/` without the extension, which is exactly the path the code asked `Resources` for before (`Mixamo`, `VillageLife/Bath`, `Quaternius/Animations/AnimationLibrary_Unity_Standard`). No call site changes: the body still asks `ClipLib.All("MixamoGuns")`.
- **Each game's list** `Assets/<game folder>/SaeculaClips.txt` (never under `Resources`): one key per line (a folder or one file), `*` for everything, `-key` to leave a folder or file out (wins over any include), `#` comments. `ClipListRules` reads it (pure, suite area `cliplist`). No list ships everything.
- **In the editor** `ClipLib` asks `Saecula.Core.Editor.ClipLibraryWriter` (`ClipLib.EditorFind`), which answers from the package's `Clips` folders through the list. Play mode and every batch test therefore see exactly the clips a player build will have; a query the package could answer but the list leaves out logs `ASSETS missing animation clips (not in this game's SaeculaClips.txt)` once.
- **Before every player build** (`IPreprocessBuildWithReport`, order -100; the games' build methods also call `ClipLibraryWriter.Write` first) the listed clips are written into `<list folder>/Resources/SaeculaAnims/ClipLibrary.asset` (`ClipLibrary`: key + clip). It references the clips, not their files, so the meshes, avatars and materials of the FBX files stay out of the build. The build fails if the list ships no clip at all. The asset is generated: games ignore it in git. Menu `Saecula > Write clip library`; batch `-executeMethod Saecula.Core.EditorTools.ClipLibraryWriter.WriteBatch`.
- **In a player** `ClipLib` reads that library; a folder it does not have falls back to `Resources.LoadAll` (a game's own clips, such as Ancient Empires' `RunSym`).
- `ANCIENT_CLIP_LIBRARY=0`: the list is ignored (in the editor every clip of the package answers; in a player only `Resources` does). For comparing what the list leaves out.

## Adding or wiring a clip

1. Put the file under `ThirdParty/<vendor>/Clips/<folder>` in a saecula-anims branch (with its `.meta`), or move it out of `Unwired~`.
2. If the folder is new, add it to the list of each game that plays it.
3. Bump the anims pin in the games.

## The lists today (2026-12-12)

- **Ancient Empires** `Assets/_Project/SaeculaClips.txt`: `*` (it plays every pack).
- **Subura** `Assets/_Subura/SaeculaClips.txt`: everything except firearms, the horse rider, the two-hand sword, axe and bow fighting, the legion drill, swimming and the field work (Mixamo farm, Village Life rake, scythe and pillory). Its own reasons are in the file.
- **Both**: the 92 Village Life clips that no table names (`VillageLifeClips.All` lists the 222 wired ones; the whole `PeePoo` set and the unwired takes of 13 others) are in `ThirdParty/MoCapCentral/Unwired~`.

## Finding more to leave out

Clip names are built in code (`"MOB1_Jog_" + dir`), so a text search cannot tell which clips are dead. Ancient Empires' smoke section `cliplibrary` asks the clip table instead: every shipped clip that no pack claims (`HumanoidBody.PackOf`, `MocapSet.Claims`) and that the base lookup never loaded is printed as a `CLIPLIB unclaimed` line, for a person to judge before a key goes into a list as `-key`.
