# DEEPMAW helper conventions (read fully before editing)

DEEPMAW is a browser kaiju game: three.js r170 vendored in `lib/` (import map `three` -> `./lib/three.module.min.js`), vanilla ES modules, no build step.
Species: DEEPMAW (hero), FERROX (robot), GORMAUL (ape), SKRITCH (rat). Modes: Story (13 chapters), Duel, Solo, Free Play, Survival, Online.

## Your sandbox
- Work ONLY inside the git worktree named in your brief. Never edit /home/user/deepmaw itself (other helpers and the main session use it).
- Commit your work on your worktree's branch. Do NOT push, do NOT publish anything, do NOT open pull requests.
- Commit with: `git -c user.name="DEEPMAW" -c user.email="noreply@anthropic.com" commit` and end the message with exactly these two lines:
  ```
  Co-Authored-By: Claude Fable 5.2 <noreply@anthropic.com>
  Claude-Session: https://claude.ai/code/session_011f7t7QEo9LhESXWacVTVGU
  ```
- No model identifiers in code, comments or commit messages (other than that footer).
- Everything must stay free: no paid APIs, no network services. No recreations of existing games/characters (nothing Godzilla-like by name or look).
- Scratch files, test scripts, logs and screenshots go in your own scratch directory (named in your brief), never in the repo.
- Stop only processes you started. Other helpers run browsers on this machine at the same time: do not kill processes by name (no `pkill chrome`).

## Code conventions
- Many source files have VERY long lines (a whole method on one line). Mid-line comments must be `/* */`, never `//`.
- Edit with small Python scripts that assert the old text occurs exactly once (`assert s.count(old)==1`) then replace. Keep each edit as small as possible:
  other helpers edit the same files (especially js/game.js, js/story_cosmic.js, js/monster.js) and whole-line rewrites will cause merge conflicts. Prefer a new
  module plus a one-call hook over rewriting existing long lines.
- Syntax check every changed file: `node --input-type=module --check < file`.
- Never add dynamic THREE lights. New materials/shaders must be compiled at chapter/world start (see `warmup` in js/game.js and the `warm()` functions), never on first use mid-game.
- `MeshStandardMaterial.clone()` resets `defines`.
- `LO` (js/model_fx.js) is true on low/mobile tiers; `Q.fpsCap` marks mobile tiers. Keep phones in budget.
- The frame loop (js/game.js `frame()`) catches exceptions from `step` and `render`; js/blackbox.js records them. `window.__dmDiag()` returns the record as JSON
  (`.current.errors`). A clean test has no entries there and no console errors.
- `BETA` (js/channel.js): `?beta=1` forces the beta channel (all story chapters selectable).

## Test harness (headless Chromium, SOFTWARE rendering)
- `SP=/tmp/claude-0/s/187562438895/scratchpad`.
- Harness: `$SP/w4_scale/tools/h.js` -> `H.start({device:'desktop', viewport:{width:640,height:360}})` returns `t` with `t.load('?q=low')`, `t.manual()` (stops the
  game's own rAF so you drive frames), `t.page` (Playwright page), `t.errs` (console errors + page errors), `t.stop()`. It appends `beta=1`.
- Chapter helper: `$SP/mil/common.js` -> `C.startChapter(chapterId, doneList, q='low')`; after it, `window.__dm` is the Game, `window.__fr(n)` runs n frames
  (33 ms each) and returns a small state object. Chapter ids in order: spawn, beach, wanted, mercy, cordon, fort, deep, fission, titans, isles, world, solar, (last one: see js/story.js CHAPTERS).
  Read these two files before writing tests; copy patterns from `$SP/nk/n5.js` (chapter test) and `$SP/nk/n7.js` (Free Play test via `g.build({...})`).
- Env for every run: `H_ROOT=<your worktree> H_PORT=<a port unique to you, given in your brief> NODE_PATH=/opt/node22/lib/node_modules`.
- Headless Chromium here renders in software: a 1280x720 medium-quality frame costs over a second. Use 640x360 and `q=low` unless you need looks; absolute
  timings are meaningless (and other helpers load the machine). Trust counts, states and errors, not milliseconds.
- `g.step(1/30)` runs the simulation without rendering (fast). `g.hzProbe.done = true` is needed or 5 of 6 frames are skipped (startChapter already sets it).
- Shell commands cap at 10 minutes: run long tests in the background writing a log with a final `done` line, and poll.
- Screenshots: `page.screenshot({path, timeout: 300000})`. LOOK at your screenshots (Read tool) before claiming something looks right.
- Do not edit served files while one of your tests is running against them.
- Regression you must run before finishing (all must show `errs []` / no FAIL):
  `cd $SP/P1 && node smoke_m.js` ; `cd $SP/P1/t_combat && node t1.js` (23 PASS expected) ; `cd $SP/mob && node game_b.js` (ERRS []) ;
  `cd $SP/c67 && CH=<chapter id> END=0 node tm.js` for the chapters you touched (titans / isles / world).

## Report (your final message)
Plain text, no file dump: (1) what you found (root cause, with file:line), (2) what you changed, by file, (3) what you tested and the exact results, including
anything that FAILED or that you could not verify, (4) the commit hash on your branch, (5) open risks. Do not overstate: "not verified" is an acceptable entry.
