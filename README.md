# Saecula Core (`com.saecula.core`)

The Unity package shared by **Ancient Empires** and **Subura**, so the two games improve each other: on-foot movement and melee, characters, crowds, Roman city art, lighting, saves and tools. Unity 6 (same editor version as both games: 6000.6.5f1).

**Private.** Some content is licensed for Gabriel's own games only and must never be published raw: see `THIRD_PARTY.md`.

## How the games use it

Each game pins one commit (or, later, a tag) in `Packages/manifest.json`:

```json
"com.saecula.core": "git+https://github.com/gabiilie95/saecula-core.git#<commit or tag>"
```

The machine that opens the project needs git access to this private repository (the same GitHub login as the games).

While a system is being moved, a project on the ROG can point at a local checkout instead (`"file:../../saecula-core"`), so the change is tested in both games before the pin moves. Never commit a `file:` pin.

## Rules

- **Extract on demand.** A system moves here when Subura needs it, and Ancient Empires switches to this copy in the same job (behind its usual off switch, through its runner). No copy-paste forks.
- **No reference back to either game.** Nothing here uses either game's code (the package compiles alone: `Documentation~/BODY.md` says how to check). The on-foot body still sits in its old `Ancient.*` namespaces until a rename step; new code uses `Saecula.Core.*`.
- **Bumping a game's pin is a normal job in that game** (Ancient Empires: feature branch, compile, smoke sections, runner lands it).
- **Render pipelines:** Ancient Empires is on the Built-in pipeline, Subura on URP. Shared shaders carry both until Ancient Empires moves.
- Never push to `main`; no force pushes; no deleted remote branches.

## What moves, in order

See `Documentation~/EXTRACTION.md`.

## Inside

- `Runtime/Body` (assembly `Saecula.Core.Body`): the on-foot body, its rules and clip tables, and `OnFootHost`, the hooks a game fills (`Documentation~/BODY.md`).
- `Runtime/Controls` (assembly `Saecula.Core.Controls`): the on-foot controls: the intent, the input contract, the motor's weight, skid, landing, lean and legs, and a whole motor for a game without its own controller (`Documentation~/CONTROLS.md`).
- `Runtime/UI` (assembly `Saecula.Core.UI`) and `Runtime/Resources/Uitk`: the UI Toolkit kit (host, theme and style sheets, windows, builders, conversation plate) and `UitkHooks`, what a game answers (`Documentation~/UI.md`).
- `Runtime/Items` (assembly `Saecula.Core.Items`): the bag, what is worn, the item bar, item effects, barter, and `ItemCatalog`, where a game hands over its items (`Documentation~/ITEMS.md`).
- `Runtime/Skills` (assembly `Saecula.Core.Skills`): skills learned by doing over a per-game table: curve, perks, training, ledger (`Documentation~/SKILLS.md`).
- `Runtime/Buildings` (assembly `Saecula.Core.Buildings`): reads and stands the shared building models and their hand-made rooms; the art is the package `com.saecula.buildings` (`Documentation~/BUILDINGS.md`).
- `Runtime/Input` (assembly `Saecula.Core.Input`): the pad reader and the action map over `IPadSource` (classic Input Manager by default, the new Input System through a game's own source) (`Documentation~/INPUT.md`).
- `Runtime/Audio` (assembly `Saecula.Core.Audio`): the sound helpers (shuffler, rate limiter, music sums, camera sound sums) and the footsteps with their hooks (`Documentation~/AUDIO.md`).
- `Runtime/Stealth` (assembly `Saecula.Core.Stealth`): the Spy's rules of being seen: detection meter, levels, noise, the guard's moods, the eye helper (`Documentation~/STEALTH.md`).
- `Runtime/Crowds` (assembly `Saecula.Core.Crowds`): the city crowd's counts and places (`Documentation~/CROWDS.md`).
- `Runtime/Survival` (assembly `Saecula.Core.Survival`): the leader's needs (fed, rested, wounds) and the gear's wear (`Documentation~/SURVIVAL.md`).
- `Runtime/Day` (assembly `Saecula.Core.Day`): the day's clock rules, the sun's path and the light by hour, and a clock and light rig for a game with no weather (`Documentation~/DAY.md`).
- `Runtime/Dialogue` (assembly `Saecula.Core.Dialogue`, no engine): gated answers and visible skill checks in conversations, failed-check locks, regard and fear per faction (`Documentation~/DIALOGUE.md`).
- `Runtime/Settings/Pure`: `Switches`, `CoreWatch`, `CoreMarks`, the services shared code asks its game for.

- `Runtime/Voice`: spoken lines' clips by key, and talking mouths on bodies with no face rig (`Documentation~/VOICES.md`).
- `Tools~/voices/voice_gen.py`: Kokoro placeholder voices for any game's lines.
- `Runtime/Map`: the shared Rome map and its engine-free code (`Documentation~/ROME_MAP.md`).
- `Tools~/purelogic/run.sh`: the pure-logic suite (plain dotnet, no Unity); put its `PURELOGIC:` line in every report.
- `Tools~/map`: the map's build script, the hub fixture and the plan picture tool.
