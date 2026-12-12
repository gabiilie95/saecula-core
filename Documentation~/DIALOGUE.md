# Dialogue checks (Saecula.Core.Dialogue)

Rules for conversations with skill checks, built on the mechanics of Fallout: New Vegas' dialogue (owner decided 2026-12-12) with this package's own words, labels and look: nothing of that game's text, names or art. Engine-free (`noEngineReferences`), so both games and their pure suites use it as is.

The conversation itself (lines, speakers, links between them) stays each game's own. A game puts one `TalkGate` on every answer that needs one.

## Pieces

- `TalkGate` (one per gated answer, `Id` unique within its conversation):
  - `Needs` (`TalkNeed`): hidden conditions, all must hold or the answer is not offered: skill or attribute at least N, items, coins, a flag set or not, a quest stage at least or below N, regard or fear of a faction at least or below N. `Shown()` offers it greyed instead, with its first unmet need as the tag (`[Needs Wax tablet]`).
  - `Check` (`TalkCheck`): the visible check. **A fixed threshold**: it passes whenever the stat is at least the number and never otherwise (owner decided: no dice, no luck band), so the player knows the outcome before choosing. The tag reads `[Talk 6]` when met and `[Talk 4/6]` when short; a short check is still offered and fails if taken.
  - `FailGoto`: the line a failed check goes to (the person's answer to a failed attempt; -1 ends the conversation).
  - `OnPass`, `OnFail` (`TalkEffect`): set or clear a flag, give or take items or coins, move regard or fear, raise a quest stage, train a skill. A passed check (or an answer without one) does its effects the first time only.
  - `Once`: gone after it has been taken. `LockOnFail` (default on): a failed check stays failed with that person, greyed as `[Talk 6, FAILED]`. `RetryOnGain`: opens again once the stat is higher than when it failed. `NoLock()`: may be tried again.
- `ITalkWorld`: what a game answers (stats and their names, items, coins, flags, quest stages, regard, fear) and `Apply(TalkEffect)`.
- `TalkRules.View(who, gate, world, memory)` gives a `ChoiceView` (`Open`, `WillPass`, `WillFail`, `Locked`, `Unmet`, `Hidden`; its `Tag` and `Label(text)`). `TalkRules.Take(who, gate, passGoto, world, memory)` makes the check, does the effects, remembers it and gives a `TalkResult` (passed, the next line, the note `Passed: Talk 6` or `FAILED: Talk 4/6`). `TalkRules.Problems(gate, lineCount, world)` lists authoring mistakes for a game's own checks.
- `TalkMemory`: per person and gate, taken, passed, or failed at stat N. `Save()` / `Load()` are plain lines for a save file.
- `Standing`: regard (-100..100) and fear (0..100) per faction, as in the Subura RPG plan (reputation is two numbers, not one). `StandingRules.Label` names the pair (Stranger, Liked, Respected, Friend, Feared, Master of the street, ...).

## In each game

- **Subura**: `Talk/TalkChecks.cs` is its `ITalkWorld` (street skills, the purse and bag, dialogue flags, quest stages, standing with the crossroads collegium and the Esquiline men); `Pure/Conversation.cs` answers carry a `Gate`; the slice's conversations have checks. Off: `SUBURA_TALK_CHECKS=0`.
- **Ancient Empires**: not used yet; its hub talk (`StoryTalkView`) can put gates on its answers the same way.
