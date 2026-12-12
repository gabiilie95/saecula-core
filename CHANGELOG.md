# Changelog

## 0.30.0 (2026-12-12)

- Each Forum spot's looks by period (Gabriel 12-12: "build the forum in the way that you can swap pieces for different ages", "but still reuse it"): one shared layout, and on a spot the model of its time. `MapThing.Looks` (`"looks"`: `[{from, to, model}]`, the shared buildings package's model names), `LookAt(year)`; `Built` and `Gone` read from the file (`BuiltBy(year)`), so a game can ask for the real years while `from` is held for the other. Castor, Concord, Vesta, the Comitium and the Regia each have an older look (the archaic temples, Vesta's thatched hut, the Comitium's open floor, the Regia before 148 BC); the Curia, the Rostra and Saturn one. Saecula Buildings 0.7.0 holds the models. Pure area `forum` checks the looks run from built to gone with no gap.

## 0.29.0 (2026-12-12)

- The Forum Romanum of 58 BC on the shared Rome map (Gabriel 12-12: "can we add the forum part of the map too?"; `Documentation~/FORUM.md`): 22 dated monuments (Comitium, Curia Hostilia, Rostra, Carcer, Temples of Concord, Saturn, Castor and Vesta, Basilicas Aemilia, Sempronia, Porcia and Opimia, Tabularium, Janus Geminus, Cloacina's shrine, Regia, House of the Vestals, Domus Publica, Fornix Fabianus, Puteal Libonis, Lacus Curtius, Marsyas), the square, and the Forum's streets (the Argiletum down to the square, the Via Sacra past the Regia, the Vici Tuscus and Iugarius, the Clivus Capitolinus). Each carries `built` and `gone`; `from` is held at 200 BC or later until Ancient Empires' hub moves onto the dated Forum (its own stage), so the hub's 210 BC cut is unchanged (`hubroundtrip`).
- Regions made of parts: `MapRegion.Parts` (`"parts"` in the file, each `[minX, maxX, minZ, maxZ]`), `Contains` reads them, `InBox` is the bounding box. New region `subura-forum` (58 BC): the Forum and the Subura with the Esquiline fields as one walked place, joined where the Argiletum climbs out of the Forum. `RegionOutline.Edges`: the outer edge of a region as straight pieces with their outward normals, never the seam between parts (for walls that keep a player on built ground). Pure areas `forum`, `regionoutline`.

## 0.28.0 (2026-12-12)

- Combat feel, part one (Gabriel 12-12 "Combat feel first"; `Documentation~/CONTROLS.md`, "Fighting (0.28.0)"): `ComboChain`, `LeaderPunch` and `Grace` moved from Ancient Empires into `Runtime/Controls/Fight` and `BlowPhase` and the blow clips' windows (`BlowClips`, from its `BodyVisuals`) into `Runtime/Body/Combat` (names, namespaces and the moved files' GUIDs kept). New: `OnFootFighter` behind `IOnFootFighter`, a walker's fists, light chain, heavy blow, guard and roll on Ancient Empires' rules and numbers (Subura's walker uses it; Ancient Empires' leader keeps its own controller for now). Pure suite area `fight`.

## 0.27.0 (2026-12-12)

- `MapFrame` (`Runtime/UI`): the map's frame, box, picture and N, built as Ancient Empires' minimap built them (moved from its `MinimapView`, same names and styles); `MapPanel` now builds on it, so both games' maps share one frame.

## 0.26.0 (2026-12-12)

- The on-foot HUD and a map are shared (Gabriel 12-12: "Including UI such as inventory, compass, map"; `Documentation~/UI.md`, "On-foot HUD and map"): `FootHudView` and `HudCalmRules` moved from Ancient Empires (names, namespace `Ancient.Rts` and GUIDs kept; `FootHudView.AdvisorHead`, the advisor box's heading, defaults to Ancient Empires' words). New: `MapRaster` / `MapPicture` / `MapWindow` (`Runtime/Map/Pure`: the shared Rome map's region painted as a picture, the part a panel shows) and `MapPanel` (`Runtime/UI`: the small map in the upper right and the big map, in Ancient Empires' minimap frame, with the game's marks and the walker's wedge). Pure suite area `mapraster`.

## 0.25.0 (2026-12-12)

- Use and the on-foot prompt are shared (Gabriel 12-12: "share most of the on foot things between the games"; `Documentation~/CONTROLS.md`, "Use and the prompt"): `Interactable` moved from Ancient Empires (`Runtime/Interact`, assembly `Saecula.Core`; name, namespace `Ancient.Core` and GUID kept, so placed components survive) with a new `Interactable.Line(near, key)`; `UsePrompt` (`Runtime/UI`, game-free, element `use.prompt`): the one prompt line low in the middle of the screen for both games.

## 0.24.0 (2026-12-12)

- Jigsaw bag with drag and drop and weight (`Documentation~/ITEMS.md`, "The jigsaw bag"): `BagGrid` (UI Toolkit, `Runtime/UI`, game-free; hooks `OnClick`, `OnMoved`, `Label`, `Icon`, `Tip`; R/Space/wheel turns a piece, right button or Shift splits one off), `BagLayout` (regions for the body and each carried container, first-fit placement with turning, `Sync` over the unchanged cell list), `ItemShape` (`ItemDef.shapeW/shapeH/weight`, defaults by kind and slot), `BagWeight` (limit, load, walking-speed factor), `BagGridRules` (plain linear grid). `Saecula.Core.UI` now references `Saecula.Core.Items`. Pure areas `baggrid`, `jigsaw`; no save format change.

## 0.23.0 (2026-12-12)

- The rest of the on-foot locomotion is shared (Gabriel 12-12: "share full locomotion system between the 2"; `Documentation~/CONTROLS.md`, "Locomotion"): the crouch and the eight-way sneak, the vault, the short and long climb, the step up a kerb and the controlled drop, the jump's clips (the MoCap set's takeoff, air and landing, else the plain Mixamo jump), the landing weight by the drop and the hill underfoot. Moved from Ancient Empires with names, namespaces and GUIDs kept where a file moved whole: `Traverse/TraversalRules.cs` (`Ancient.Rts`), `Traverse/CrouchTap.cs` (`Ancient.Combat`); new from its partials, same casts and sums in the same order: `Rules/LandDrop.cs`, `World/LedgeProbe.cs`, `World/TraverseMove.cs`, `World/CrouchState.cs`, `World/JumpClips.cs`, `World/SlopeMeter.cs`, the world hooks `World/OnFootWorld.cs`, and `World/OnFootTraverser.cs`, the whole of it for a walker driven by `OnFootMotor` (Subura). `OnFootMotor.paceMult` (1 by default). `Saecula.Core.Controls` now references `Saecula.Core.Stealth` (the crouch's sight numbers). Pure suite area `traverse`; `Runtime/Controls/World` is engine code and left out of the pure suite.

## 0.22.0 (2026-12-12)

- Two threads' work merged (both had claimed 0.21.0): the compass bar below, plus the Esquiline fields on the shared Rome map (`Tools~/map/build_map.py`, region `subura-esquiline`): the slice's block, the Clivus Suburanus to the Porta Esquilina, and the playable ground outside the Servian wall in 58 BC: the Agger and its fossa, the Via Labicana and the Via Praenestina with their tombs (31, generated, deterministic), the puticuli (the paupers' common graves, shortened), the grove of Venus Libitina, the Campus Esquilinus, an inn at the gate, the aqueducts' arcade, market gardens, a farm, a lime kiln and a milestone at the end of each road. Nothing of Ancient Empires' hub changes. Pure suite area `esquiline`.
- `CompassKind.Gate` (new, value 3; Settlement is now 4 and Find 5): the way out of a region (a city gate, a road post), shown from 1.2 km, letter ">", own tint. Ancient Empires does not use it.

## 0.21.0 (2026-12-12)

- The compass bar (`Documentation~/COMPASS.md`), a new assembly `Saecula.Core.Compass` (`Runtime/Compass`): `CompassRules` (bearings, offsets, ranges, fade, which marks show, the reading) moved from Ancient Empires with names and namespace `Ancient.Rts` kept, and `CompassStrip` (its UI Toolkit view made game-free: the game fills the marks and says the heading). Pure suite area `compass`.

## 0.19.0 (2026-12-12)

- Clip lists (`Documentation~/CLIPS.md`): Saecula Anims 0.2.0 keeps its clips out of `Resources` (every pack went into every build of both games), and each game ships only the clips its own `SaeculaClips.txt` lists. `ClipLib.All` answers in the editor from the package through that list (`ClipLib.EditorFind`, set by the new editor assembly `Saecula.Core.Editor`), in a player from the game's `Resources/SaeculaAnims/ClipLibrary.asset` (`ClipLibrary`, written by `ClipLibraryWriter` before every build: clips only, so the files' meshes, avatars and materials stay out), and otherwise from `Resources` as before. A query the package could answer but the list leaves out is warned about once. `ClipLib.One` replaces a single `Resources.Load<AnimationClip>`.
- `ANCIENT_CLIP_LIBRARY=0` ignores the list (in the editor every clip of the package answers, to compare). The hit-side clips now load through `ClipLib` too. `MocapSet.Claims` (internal) for the clip-list report.
- Pure suite area `cliplist` (`ClipListRules`: keys, folders, leave-outs).

## 0.17.0 (2026-12-12)

- Dialogue checks (`Documentation~/DIALOGUE.md`), a new engine-free assembly `Saecula.Core.Dialogue` (`Runtime/Dialogue/Pure`), on New Vegas' mechanics with this package's own words and look (owner decided 2026-12-12): `TalkGate` on any answer (hidden needs on skills, items, coins, flags, quest stages and standing; a visible check that is a fixed threshold, `[Talk 6]` or `[Talk 4/6]` when short; a fail line; pass and fail effects; once-only; a failed check locked with that person, or open again once the stat has risen), `ITalkWorld` (what a game answers and applies), `TalkRules` (view, take, authoring problems), `TalkMemory` (failed, passed and taken answers per person, saved as plain lines) and `Standing` (regard and fear per faction, with labels).
- `TalkPlate.Show` takes an optional `enabled` list: a greyed answer (a failed or unmet check) is shown but never highlighted or taken; `TalkPlate.Enabled(k)`.
- Pure suite areas `dialogue` and `standing`.

## 0.16.0 (2026-12-12)

- The shared day (`Documentation~/DAY.md`), a new assembly `Saecula.Core.Day` (`Runtime/Day`): `ClockRules` (the day's pace, the sun's height, the uneven clock), `HoursLight` (dusk and dawn over a wide band, the moon's fill) and `LightBalance` (the high sun a little lower) moved from Ancient Empires with GUIDs and the `Ancient.Rts` namespace kept (their switches read through `Switches`).
- New `DayLight` (the sun's path, the light's colour and intensity and the ambient colours: the sums `ClimateDirector.Light` used, same expressions in the same order), `DayClock` (a game's own clock on those rules, for a game with no weather: `Tick`, `Hour`, `Night`, `Text`) and `DayRig.Apply` (a directional light plus trilight ambient from a clock).
- Pure suite areas `day` and `daylight`.

## 0.15.0 (2026-12-12)

- The shared survival rules (`Documentation~/SURVIVAL.md`), a new assembly `Saecula.Core.Survival` (`Runtime/Survival`), moved from Ancient Empires with GUIDs, names and the `Ancient.Survival` namespace kept: `SurvivalTuning` (every number), `LeaderNeeds` (fed, rested, wounds, and what they do to stamina, sprint and health) and `GearWear` (the condition of each worn piece, what it gives, saving it).
- `ISurvivalBinding`: what a game hooks the needs up to (Ancient Empires: its director's binding to the founder's body). The smith's sums moved too (`ToolsFor`, `ToolsNeeded`, `Mend`); who pays stays the game's. `GearWear` finds saved spare pieces through `ItemCatalog`.
- Pure suite areas `survival` and `gearwear`.

## 0.14.0 (2026-12-12)

- The city crowd's rules (`Documentation~/CROWDS.md`), a new assembly `Saecula.Core.Crowds` (`Runtime/Crowds`): `CityCrowdRules` moved from Ancient Empires with its GUID and `Ancient.Rts` namespace kept (how many idling townspeople a city shows by population, hour, weather, contentment and winter; places, slots, weights, animation levels, who stands in a place). The drawing (`CityCrowds*.cs`) stays in Ancient Empires: it is built on its structures, teams and baked figures. Pure suite area `crowds`.

## 0.13.0 (2026-12-12)

- Carrying (`Documentation~/ITEMS.md`, "Carrying"): container items (`ItemKind.Container`, `ItemDef.carryPlace` / `carryCells`) for purses, belt pouches, shoulder bags and packs. `CarryRule` counts one purse, two pouches, one shoulder bag and one pack, the roomiest of each. When a game sets `Inventory.Limited`, the bag gets a `Capacity` (base cells plus the containers), and `CanTake` / `TryAdd` refuse what doesn't fit. Off by default, so nothing changes until a game turns it on.
- Pure suite area `carry`. (Numbered after the input, sound and stealth modules, 0.10.0 to 0.12.0, which came in by merge.)

## 0.12.0 (2026-12-12)

- The shared stealth rules (`Documentation~/STEALTH.md`), a new assembly `Saecula.Core.Stealth` (`Runtime/Stealth`), moved from Ancient Empires with GUIDs and names kept (`Ancient.Rts`): the detection meter and levels (`Stealth`, `StealthTable`, `Sense`, `StealthOrder`, the enums) and the watcher's memory with the guard's moods (`WatcherBrain`). The crouch numbers join `StealthTable` (Ancient Empires' `TraversalRules` aliases them).
- `StealthDistract`: the stone's and the whistle's numbers and `Landing` (the keys stay in the game).
- `StealthEye` and `StealthHooks` (`Saecula.Core.Sight`): a `Sense` from positions, the game's wall test and hour asked through hooks; for Subura's guards.
- Pure suite areas `stealth` (the moved checks) and `stealtheye`.

## 0.11.0 (2026-12-12)

- The shared sound helpers (`Documentation~/AUDIO.md`), a new assembly `Saecula.Core.Audio` (`Runtime/Audio`), moved from Ancient Empires with GUIDs, names and the `Ancient.Core` namespace kept: `Shuffler`, `RateLimiter` and `MusicMath` (`AudioPackLogic`), `PackKind` / `PackKinds` (`AudioPackKinds`), `CameraSoundRules`, and the footsteps, `Footfalls`.
- `Footfalls` keeps Ancient Empires' sums in the same order; its rules with no engine are `FootfallRules` (`StepGround`, the heel test, the cone, the eight shared places, the ground choice). The game's side is `FootfallHooks`: `Voice` plays the heard heel, `Ground`, `OnIce`, `Heel` (the leader's nod, sound off) and `Load` (his weight). Unset, the footsteps are silent.
- Pure suite area `audio`.

## 0.10.0 (2026-12-12)

- The shared pad reader and action map (`Documentation~/INPUT.md`), a new assembly `Saecula.Core.Input` (`Runtime/Input`), moved from Ancient Empires with GUIDs and names kept (`Ancient.Combat.PadInput`, `GameInput`): the radial dead zone, the trigger rest calibration and the stuck-trigger guard, the d-pad edges, the face and shoulder buttons, the "last device used" rule, Options > Controller (Auto / On / Off), and the action map (attack, guard, jump, roll, sprint, interact, place and so on).
- `IPadSource`: where the raw state comes from. `LegacyPadSource` (the default, the classic Input Manager: each call is the `UnityEngine.Input` call it replaced, so Ancient Empires reads the same) or a game's own, for the new Input System package (Subura). `PadSource.Now` swaps it.
- `PadHooks`: what the reader asks its game (a menu steered by the pad, the army's ring holding the D-pad, the corrected pointer, the PlayerPrefs key of the controller option).

## 0.9.0 (2026-12-12)

- Shared buildings (`Documentation~/BUILDINGS.md`), a new assembly `Saecula.Core.Buildings` (`Runtime/Buildings`). The art itself lives in its own package, `com.saecula.buildings` (repo `saecula-buildings`, Gabriel's choice, like the clips): 22 Roman city models and 18 hand-made rooms moved from Ancient Empires with their GUIDs.
  - `BuildingManifest` and `InteriorSidecar` read a model's manifest and an interior's sidecar without the engine (bounds, door, solids; rooms, doorways, collision boxes, lights, the places people use).
  - `MeshCut` opens a doorway through a model's closed wall (the same sums as Ancient Empires' doorway cut, on plain arrays).
  - `BuildingLibrary` (the list in the art package's `Resources/SaeculaBuildings/Library.asset`) and `BuildingPiece.Build`: one call stands a building in a game's world with its atlas on the game's own lit material, colliders, and its room with lamps. Ancient Empires keeps its own loader; Subura uses this one.
- Pure suite area `buildings` (the tavern's manifest and room as fixtures).


## 0.8.0 (2026-12-12)

- The shared items (`Documentation~/ITEMS.md`), a new assembly `Saecula.Core.Items` (`Runtime/Items`), moved from Ancient Empires with GUIDs and names kept: the item row (`ItemDef`) and the price (`CostBundle`), the bag and what is worn (`Inventory`, its item bar, `ItemBag`), giving a piece by key (`ItemGrant`), the effect rows and their book (`ItemEffect`, `ItemUse`, `ItemTuning`, `EffectBook`) and the barter sum (`ShopBarter`).
- `ItemCatalog`: where the shared code finds an item by key. A game points `Find` at its own table (Ancient Empires: `GameDatabase.TryItem`) or registers rows (Subura); it also makes the stand-in for a key this build does not know.
- The shared skill machinery (`Documentation~/SKILLS.md`), a new assembly `Saecula.Core.Skills` (`Runtime/Skills`): `SkillCurve` (the leader's Round(30 x level^1.45)), `SkillTable` (a game's own list: names, pace, perks, top level, ledger sources) and `SkillSheet` (levels, experience, training, the ledger, export and import). Each game keeps its own skill list (owner decided 2026-12-12).
- Pure suite areas `items` and `skills`.

## 0.7.0 (2026-12-12)

- The shared UI Toolkit kit (`Documentation~/UI.md`), a new assembly `Saecula.Core.UI` (`Runtime/UI`), moved from Ancient Empires with GUIDs and names kept: the host (`UitkHost`: one panel scaled from 1280 x 720, chrome / windows / overlay layers, tooltip, pad driver), the people's look (`UitkTheme` and the style sheets in `Runtime/Resources/Uitk`), windows and their stack (`UitkWindow`, `UitkWindows`), the builders (`El`), changing pages (`UitkPage`), the test helper (`UitkTest`), the map pen (`MapPen`), the per-screen switches (`UitkSwitch`) and the second-monitor fixes (`UitkDisplaySync`, `UitkPointerBridge` with their engine-free rules).
- `UitkHooks`: what the kit asks of its game (interface size, a cinematic hiding the chrome, a dock the tooltip stays above, the pointer, the left button, the pad, the painted frames, the event system's input module). Unset, the kit works alone with plain defaults.
- `TalkPlate`: a conversation plate for either game (speaker, words, numbered answers or one button to go on, Skip), drawn like Ancient Empires' story talk; the game keeps the conversation and its keys.

## 0.6.1 (2026-12-11)

- `SpineLean.Step` takes the landing's stagger and sums its bow in one expression, as Ancient Empires' controller did: in Unity's Mono a bow rounded first differed in the last bit (the game's `onfootcontrols` check caught it; the pure suite cannot, plain dotnet keeps floats as floats).

## 0.6.0 (2026-12-11)

- The shared on-foot controls (`Documentation~/CONTROLS.md`), a new assembly `Saecula.Core.Controls` (`Runtime/Controls`), so both games walk alike:
  - the intent a body reads (`FounderButtons`, `FounderIntent`, moved from Ancient Empires with their names and bits unchanged) and `IOnFootInput`, the source contract with no game type in it (a game's keys, a script, a recording);
  - the leader's weight and quick-cancel rules (`LeaderInertia`, `CancelRules`, moved with their GUIDs);
  - the motor's small states, moved out of Ancient Empires' controller with the same sums in the same order: `LandStagger` (a landing's slowed pace and bow), `SkidState` (a sprint let go), `SpineLean` (the lean into a push or a turn), `LegsRule` (legs follow the way he moves), `CutRule` (a hard cut plants him), `SprintRamp` (the sprint's burst, or the MoCap set's build-up);
  - `OnFootMotor`, the whole walk for a game with no controller of its own yet (Subura): intent in, velocity, facing, legs and lean out, at Ancient Empires' paces and weight.
- The pure suite runs the controls (area `controls`) on a copy of Ancient Empires' engine stubs; the stubs gain Unity's `SmoothDamp`, `MoveTowardsAngle` and `Vector3.SignedAngle`.

## 0.5.2 (2026-12-11)

- `Prims.BaseLit`: a game can hand the body its own lit material to copy. In a URP player build a primitive's material is the Built-in default, which drew the body's skin, eyes, brows and hair with the error shader (magenta) in Subura; Subura now passes its URP Lit material. Unset (Ancient Empires) nothing changes. The body's smoothness is also written to URP's `_Smoothness`.

## 0.5.1 (2026-12-11)

- The body's skin, brows and hair no longer draw magenta under a scriptable pipeline (Subura, URP): the "people matte" step that moves a material onto the Built-in Standard (Specular setup) shader now only runs on the Built-in pipeline; under URP the material stays on the pipeline's own Lit shader. Ancient Empires (Built-in) is unchanged.

## 0.5.0 (2026-12-11)

- The on-foot body (extraction step 2, `Documentation~/BODY.md`): Ancient Empires' `HumanoidBody` with every rule, clip table, response table, body state machine, reaction spring and helper it needs (233 files, about 21,000 lines) in a new assembly `Saecula.Core.Body` (`Runtime/Body`). The files keep their GUIDs, so the game's prefabs and scenes still find the body. The body reaches its game only through `OnFootHost` (the land, the leader on foot, the first-person eyes, sounds, the online lock), which each game fills at start-up.
- `Runtime/Settings/Pure`: `Switches` (where shared code reads its switches; the game plugs in its own table), `CoreWatch` (slow steps to the game's start-up watcher) and `CoreMarks` (profiler scopes the game fills with its own markers). Engine-free.
- For now the moved files keep their `Ancient.*` namespaces, so Ancient Empires switches with no edit to its hundreds of callers; a later step renames them. The assembly lets the games' test assemblies (`Ancient.Game`, `Ancient.Dev`, `Subura.Game`) see its internal test hooks.

## 0.4.0 (2026-12-10)

- Voices and talking mouths (`Documentation~/VOICES.md`), for both games: `VoiceKey` (the clip name of a spoken line, the same as Ancient Empires' story clips), `VoiceBank` (finds a line's clip under Resources), `LipSignal` (mouth weights from the playing sound: loudness and crossing rate), `MouthShape` (finds the lips in a head with no face rig and makes Open, Wide and Round shapes, parting the lips where they touch, and the dark strip of the open mouth), `MouthRig` (puts those shapes on a skinned body as blend shapes on a shared copy of its mesh) and `LipSync` (drives a rig from an AudioSource). `MouthRig.SourceOf` gives the mesh a mouthed copy was made from, for a game that swaps body meshes itself.
- `Tools~/voices/voice_gen.py`: voices any game's lines file with Kokoro into clips named by the key.
- Pure areas `voicekey`, `lipsignal`, `mouthshape` (the male, female and child heads in `Tools~/purelogic/fixtures`).

## 0.3.0 (2026-12-10)

- Includes 0.2.1 (the road to the Porta Capena on the real valley, shortened).
- Characters, first piece (extraction step 3): `KitPack` reads the baked kit packs (EQK1) of Ancient Empires' Blender pipeline without Unity; `KitMeshes` builds their meshes and wears a skinned part on a body. Pure area `kitpack` against `rome_clothes2`. Ancient Empires keeps its own reader until it switches.

## 0.2.0 (2026-12-10)

- The shared Rome map (`Documentation~/ROME_MAP.md`): `rome_map.json` with Ancient Empires' Republican hub imported whole, the Subura (Argiletum, Clivus Suburanus, Vicus Patricius, the slice block with its crossroads and popina) and the route from the Forum to the Porta Capena; regions with years; engine-free `RomeMap`, `PlotFill`, `LayerExport`, `MiniJson`, `Geo`.
- Tools and docs moved to `Tools~` and `Documentation~` so Unity does not import them.

## 0.1.0 (2026-12-10)

- Package skeleton: `Saecula.Core` assembly, extraction order, licence table.
