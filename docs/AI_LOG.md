# AI work log

Every AI session appends one entry at the bottom. Never edit or delete earlier entries. Copy this template:

```
## YYYY-MM-DD: <short title>
- Who: <human name/handle> with <tool, e.g. Claude Code, Cursor>
- Branch / commits: <branch>, <hash> <hash> ...
- Goal: <what the human asked for, in their words if possible>
- Changed:
  - <file>: <what and why>
- Tests: <command> -> <exact result, e.g. "6 PASS", "combat 23 PASS", "FAIL titans: errs [...]">
- Not verified: <what you did not or could not check>
- Open problems / next steps: <anything unfinished, risks, ideas>
```

---

## 2026-12-16: handoff state (owner's Claude session)
- Who: owner with Claude Code (cloud)
- Branch / commits: `main` at the handoff commit; `friend` branched from it.
- State of the game:
  - **Main artifact** (public): story, duel, solo, free play, survival, online; fixes for Chapter 10/11 food, per-chapter entrances, eating small land at large sizes, the Chapter 12 stall and broken sound after it, and the star / supernova / black hole ending at 80% in chapter 13 and Free Play.
  - **Beta artifact**: the same plus the new rigged kaiju models (`kaiju/`, `js/kaijuModel.js`), on by default only in the beta (`?beta=1` locally).
- Last changes in this session:
  - `js/entities.js`: `removeInstance` ignores an entity whose instance batch was already freed by a world swap. Fixes "Cannot read properties of null (reading 'list')" at the end of Chapter 9 (player diagnostics, tickChunks -> Entities.remove).
  - `lib/addons/loaders/GLTFLoader.js`: the stock three.js loader with its embedded AVIF test image removed (the artifact host refused to serve the file with it). AVIF support is reported as absent; the pack is WebP only.
  - `js/kaijuModel.js`: GLTFLoader is imported lazily (a host without it keeps the procedural monsters); GLB URLs come from `kaiju/assets.json` on the artifact host (it cannot serve `.glb`), relative paths everywhere else (localhost, file://).
  - `tools/test/`: the regression suite moved into the repo (`run_all.sh`), so it can run anywhere.
  - `AGENTS.md`, `CLAUDE.md`, this log: instructions for collaborators' AIs.
- Tests: `bash tools/test/run_all.sh` from the repo -> PASS smoke, PASS combat (23/23), PASS mobile, PASS titans, PASS world (END=1), PASS duel.
- Not verified: the kaiju models on the live beta on real hardware; whether the 3 s stalls at the start of chapters 12 and 13 (reported from an older build) still happen.
- Open problems: see "Known open issues" in AGENTS.md.
