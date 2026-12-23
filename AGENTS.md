# DEEPMAW: instructions for any AI working in this repo

Read this whole file before you change anything. Claude Code loads it through CLAUDE.md; other agents (Codex, Cursor, Copilot, Gemini...) should be pointed at it.

## The one hard rule: log everything you do

The owner's own Claude sessions pick this project back up later. They can only do that if every session leaves a clean record. So:

1. **Before you finish a session, append an entry to `docs/AI_LOG.md`** (newest at the bottom, use the template at the top of that file). Never rewrite or delete earlier entries.
2. **Commit and push after each change** (small commits, one topic each). Commit messages say *what changed and why*, in plain words, e.g. `Chapter 10: spawn more islets ahead of the player so food stays visible`.
3. In the log entry, list: the goal you were given, every file you changed and why, the tests you ran with their **exact** results, anything you could **not** verify, open problems, and the commit hashes.
4. Write "not verified" when you did not check something. Never claim a fix works because the code looks right.
5. If you start something and do not finish it, say so in the log, with what remains.

## Where to work

- Branch: **`friend`** (long-lived). Commit and push there: `git push origin friend`. Do **not** push to `main`; the owner merges `friend` into `main` after review.
- No pull requests unless the human asks.
- The live game is published by the owner from `main` to claude.ai artifacts. You cannot publish; that is expected.

## Project in one paragraph

Browser kaiju game. three.js r170 vendored in `lib/` (import map in `index.html`: `three` -> `./lib/three.module.min.js`, `three/addons/` -> `./lib/addons/`), plain ES modules, **no build step**. Species: DEEPMAW (hero, anglerfish), FERROX (robot), GORMAUL (ape), SKRITCH (rat). Modes: Story (13 chapters), Duel, Solo, Free Play, Survival, Online. You grow from 1.4 m up through five size tiers (city -> isles -> archipelago -> continents -> solar system -> cosmos); at 80% of the universe eaten you become a star, go supernova, collapse into a black hole and swallow everything.

## Run it

```bash
python3 -m http.server 8000
```
Open http://localhost:8000/ . Useful URL flags: `?beta=1` (beta channel: every story chapter selectable), `?kaiju=0` (use the old procedural monsters instead of the GLB models, which are on by default), `?q=low|medium|high` (quality), `?seed=7`.

## Map of the code (js/)

- `main.js` boot, `game.js` the Game (build a world, frame loop `frame()` -> `step()` + `render()`, warmup / shader pre-compile), `ui.js` menus + HUD.
- `monster.js` monster logic (growth, eating, abilities), `monsterModel.js` procedural model, `kaijuModel.js` adapter for the GLB models in `kaiju/`, `ai.js` CPU monsters.
- `entities.js` every instanced thing (people, cars, buildings, islands), `city.js` / `kinds*.js` the starting city, `combat_core.js` / `combat_world.js` health, knock-downs, chunks.
- `scale.js` + `tiers/*` the size ladder and the worlds of each tier (`tiers/seas.js` sea worlds, `tiers/mini.js` miniature city islands, `tiers/space*.js` solar system and cosmos).
- `story.js` (chapters 1-8 config), `story_late.js` (9-11), `story_cosmic.js` (12-13), `entrance.js` how monsters appear, `starform.js` the star ending, `endings.js`.
- `audio.js` / `music.js` procedural sound (no files), `sndbank.js` recorded sounds in `snd/`, `vo.js` voice lines.
- `blackbox.js` flight recorder: catches errors and stalls; `window.__dmDiag()` in the browser console returns the record. Players paste this JSON as bug reports.
- `kaiju/assets.json` maps each GLB to its upload on the **beta** artifact; `kaiju/assets.main.json` is the same map for the **main** artifact and is published there as `kaiju/assets.json` (the artifact host cannot serve .glb, so they are uploaded assets). Local servers ignore both.
- `platform.js` what differs in the desktop app (`desktop/`, Electron, guide in `docs/DESKTOP.md`): save file, display settings, Quit. It does nothing on the web, except the beta's "Copy my save" link. New `localStorage` keys must start with `dm_`, or the app does not save them.
- `channel.js` (BETA false) is what the main game ships; `channel.beta.js` (BETA true) is published as `channel.js` on the beta. Never swap them in the repo.
- Docs: `docs/STORY.md` (story outline), `kaiju/NOTES.md` (the GLB model pack).

## Code conventions (these prevent real bugs)

- Many files have **very long lines** (a whole method per line). A mid-line comment must be `/* */`, never `//` (a `//` comments out the rest of the line).
- Prefer small, exact edits; replace text that occurs exactly once. Syntax-check every changed file: `node --input-type=module --check < js/file.js`.
- **No dynamic THREE lights.** New materials/shaders must be compiled at world start (see `warmup` in `js/game.js` and the `warm()` / `prewarm()` functions), never on first use mid-game, or the game stalls for seconds.
- Phones: `LO` (js/model_fx.js) is true on low/mobile tiers; keep them within budget.
- Everything must stay **free**: no paid APIs or services, no API keys.
- No recreations of existing games or characters (nothing Godzilla-like by name or look).
- No AI model names in code, comments or commit messages.

## Tests (run before every push that touches js/)

Needs Node 18+ and Playwright with Chromium (`npm i -g playwright && npx playwright install chromium`).
```bash
bash tools/test/run_all.sh
```
Each line prints PASS or FAIL; logs land in `tools/test/out/` (git-ignored). Rendering is software, so timings mean nothing: trust error lists and counts. Single tests: `node tools/test/smoke.js`, `node tools/test/combat.js` (expects 23 PASS), `CH=<chapter id> END=0 node tools/test/chapter.js` (chapter ids: spawn, beach, wanted, mercy, cordon, fort, deep, fission, titans, isles, world, solar, horizon). Set `H_PORT` to a free port if 8890 is taken.

If you add a feature, add or extend a test in `tools/test/` and say in the log what it checks.

## Known open issues (as of the handoff; see docs/AI_LOG.md for the latest)

- Kaiju GLB models (main and beta since round 20): not yet hooked to the space look of chapters 12-13; no phone-sized textures; no swim/tongue/gulp animations; gait not tuned; SKRITCH sits low in water; the mouth anchor moved forward (shifts bite zone and beam origin); about 224 MB GPU per large form.
- Rivals are stronger in the sea worlds since the food fix. Free Play can still end "Last monster standing" if every rival is eaten before 80%.
- Possible 3 s stalls at the start of chapters 12 and 13 were reported from an older build; the shader pre-warm fix should cover them but this is not confirmed on real hardware.
