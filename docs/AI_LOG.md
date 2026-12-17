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

## 2026-12-17: round 20 (owner's Claude session, 5 parallel helpers)
- Who: owner with Claude Code (cloud)
- Branch / commits: helper branches h20/audio, h20/nuke, h20/kanim, h20/kasset merged via h20/integ into `main`; h20/space (earth -> space seam) still in progress at the time of this entry.
- Goal (owner's words): continue the kaiju "not done" list; replace the old monster skins everywhere (menu) and make sure all animations are replaced; FERROX robot noise stays on forever; improve the cut-scene UI (overlays, subtitles); better atomic blast look and water/environment interaction, direct hits knocked down longer and lose much more mass, cooldown 4-5 min; earth assets glitch at the earth -> space transition.
- Changed:
  - Audio (js/audioloops.js new, audio.js, sndbank.js, main.js, evac.js): every looping sound is registered; per-frame loops hold a 2 s lease and stop when their driver stops; sfxReset and the return to the menu stop all non-music loops. Root cause: FERROX's `bot_idle` loop had no stop and was only re-levelled each frame.
  - Cut-scenes (js/cine.js, js/vo.js): film bars that slide, boxed subtitles with speaker tags, chapter card typography, one skip pill, voice subtitles stacked above scene captions.
  - Atomic blast (js/nuke.js rewrite, js/nuke_rules.js, js/nuke_sea.js, js/world.js, js/game.js, js/monster.js, js/story_fission.js): cooldown 270 s for everyone; direct hit = 75% mass loss and 3.9 s knock-down (was 30% / 38%, 2.6 s); new fireball/stem/cap, shock rings, water column and a real sea wave, scorch, buildings knocked outward; pool of 3 blasts (2 on mobile); fixed: no blast cloud in games starting past tier 0, water spray shader compiled mid-game.
  - Kaiju animation and faces (js/kaijuAnim.js new, kaijuModel.js, ui_menuart.js, ui_portrait.js, ui.js, game.js, fort.js, story_fission.js): every procedural pose on the GLB (gait locked to speed, quad/biped, grab-gulp-tongue, roar, knock-down roll, swim/wade, entrances); GLB set back so the visible jaws are the eat point; title hero, menu pickers, HUD portraits, fission newborns and fort prototype use the kaiju; a monster joining mid-game is hidden until its GLB loads (8 s fallback).
  - Kaiju assets (js/kaijuAssets.js, js/kaijuCosmic.js new, runtime.js, kaijuModel.js, game.json, story_cosmic.js, kaiju/*_lo.*): phone set (16 _lo.glb + 96 _lo webp; 1.2-3.5 MB per form instead of 4-10 MB; 14-56 MB GPU instead of 56-224 MB), shared textures/parses between monsters of a form, forms freed after growth, one skeleton per creature, the cosmic look on kaiju in chapters 12-13.
  - kaiju/assets.json: the artifact host URLs of the 16 phone models.
- Tests: `bash tools/test/run_all.sh` on the merged build -> PASS smoke, combat, mobile, titans, world, duel, audio_leak, nuke, kaiju, kaiju_assets (10/10).
- Not verified: real phones/GPUs; real audio output (the leak test counts nodes); online duel with the new blast rules; the "cute model flash" at chapter start (not reproducible headless; the likely cause was fixed); fort prototype and fission outro cut-scenes in play.
- Open problems: the sea "base surge" ring of the blast is quite opaque around 5 s; mushroom cap a bit blob-like; ferrox has no swim pose (stays upright); slight foot slide on sharp turns; a CPU direct hit can leave the player down 3.9 s at a quarter of their mass (may be harsh in Free Play / Survival, not play-tested); heavy wound textures on knocked-down kaiju at low hp.
