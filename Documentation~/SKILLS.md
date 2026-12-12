# Skills (Saecula.Core.Skills)

The machinery of skills learned by doing, without any game's list of skills (owner decided 2026-12-12: each game has its own list on the shared machinery).

- `SkillCurve`: experience from one level to the next, `Round(Base x level^Power)`. `SkillCurve.Leader` is Ancient Empires' 30 and 1.45, written in the same expression shape so the numbers agree to the bit under Mono.
- `SkillTable`: a game's list: names, pace (a multiplier on what is trained), perks (`SkillPerk`: skill, level, name, text), the top level, the curve, and how many sources the ledger tells apart.
- `SkillSheet`: one character's levels, experience, `xpMult`, `Train(skill, amount, source)`, `LeveledUp`, the ledger (`Earned`), export and import (clamped, shorter arrays are filled).

## In each game

- **Ancient Empires**: `SkillBook` (the leader's Woodcutting ... Stewardship) keeps its public face and stores its levels, experience and ledger in a `SkillSheet` over its table (`Rts/SkillTableRts.cs`). The role skills (`RoleSkillBook`) can move onto it later.
- **Subura**: `StreetSkills` (stealth, pickpocket, haggling, brawling, talk) on its own table.
