# Working rules for agents

- Never commit, merge or push to `main`; no force pushes; never delete remote branches. Work on a branch and push it; do not open pull requests unless Gabriel asks.
- This package is consumed by two games: Ancient Empires (`gabiilie95/Ancient-Empires`, Built-in pipeline, its own strict workflow in its `CLAUDE.md`) and Subura (`gabiilie95/subura`, URP). A change here is not done until both still compile against it.
- Follow `README.md` (rules) and `Documentation~/EXTRACTION.md` (order). Nothing here may reference either game's code.
- List every third-party file in `THIRD_PARTY.md` before committing it; keep private-only content private.
- Every new `.cs` and `.asmdef` gets a `.meta` with a fresh GUID.
