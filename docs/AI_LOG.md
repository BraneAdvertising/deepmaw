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

## 2026-12-16: Chapter 12 and 13 first-frame stalls
- Who: Caleb Telander with Codex
- Branch / commits: `friend`, `23c92c9` browser measurements, `fa34b99` space vertex data, `72d2bd0` warm-up and regression checks. Started at `b8d51bf`. This log follows the implementation commits.
- Goal: Investigate reported three-second startup stalls in Solar Feast and Event Horizon, trace compilation and first-frame work, fix reproducible delays and verify transitions.
- Findings: Starting a chapter goes through Game.build → TierRuntime.buildStart (skips the detached tier's warmGen) → resetSession / prepKaiju → Game.warmup. The existing Story.prewarm → Cosmic.prewarm already patched the hides and retained five hidden effect materials. The projectile and composer target were correct. Cosmic.warm reused that group in begin. No new shader links occurred in the first frames even before this change. In r170 compileAsync submits compile synchronously and polls for link completion when KHR_parallel_shader_compile is available. Without it the promise resolves after a timer tick. The entrance still rebuilt the procedural titan geometry after compilation. Vendored Three r170 defers uniform and attribute queries until first use. I measured blocking getProgramInfoLog calls (up to 84.9 ms) interleaved with the first draws, plus hundreds of buffer allocations and texture setup. A first Metal run took 1342.9 ms in solar render and 163.9 ms in horizon render. The exact old three-second hardware stall was not reproduced.
- Changed:
  - `tools/test/h.js` adds opt-in Metal for headless Chromium on this Mac. SwiftShader remains the default.
  - `tools/test/cosmic.js` measures prewarm, compile submission and elapsed time, warm draw, begin, step, render and real frame gaps, starting before Continue. It counts links, lazy uniform scans, bufferData and texStorage2D calls. It checks the card, tiers, hidden group lifetime, target and viewport, first frame and transition to controls. It bypasses goals with Story.complete, lets the outro finish and uses Next Chapter and Quit. Timing is informational.
  - `js/tiers/spacegeo.js` emits the four aFx values for each raw vertex, like Model._add. This fixed GL_INVALID_OPERATION on instanced draws and lets the warm pass exercise the space geometry. The test checks every kind in both tiers.
  - `js/game.js` restores the previous target after compileAsync and awaits the chapter's draw behind the loader. `js/story.js` returns that callback only when Cosmic.prewarm made a group.
  - `js/story_cosmic.js` builds the entrance form before linking, resolves the new programs' uniforms in slices, then draws a 64 × 64 viewport on the actual composer buffer. It temporarily includes empty entity views, dust and off-camera geometry and restores state in finally. WebGL2 fences poll with zero blocking timeout after the draw and also before reflection when parallel shader compilation is unavailable (8 s cap per fence).
  - `tools/test/run_all.sh` includes the new check. `docs/AI_LOG.md` appends this record.
- Tests:
  - `node --input-type=module --check < FILE` on js/game.js, js/story.js, js/story_cosmic.js, js/tiers/spacegeo.js, tools/test/h.js and tools/test/cosmic.js, `bash -n tools/test/run_all.sh` and `git diff --check b8d51bf` all exited 0.
  - `METAL=1 node tools/test/cosmic.js` on Chromium 151.0.7922.34, ANGLE Metal Apple M2 Max, 800 × 450 low, main channel, procedural models. Before the geometry fix 21 solar and 51 horizon kinds had short aFx buffers, glError 1282 in each chapter. After that fix both counts and errors were 0. Final run passed, no errors, warnings or recorded stalls. Solar/horizon warm-up 121/87.4 ms, compile 65.7/34.8 ms, begin 10.9/3 ms, first step 12/2.4 ms, first render 2.1/1.3 ms, max gap 75/16.4 ms. Warm-up linked and reflected 31/34 programs. No new links or reflection from begin through three frames of control, no first-frame bufferData or texStorage2D, two later bufferData calls per entrance.
  - `bash tools/test/out/compare/run.sh` ran three alternating pairs of the same Metal test with the geometry fix held constant (`fa34b99` runtime vs final runtime, separate launches, local Playwright route overrides). All six completed with zero GL errors, browser errors or recorded stalls. First render ms for solar [439.2, 56, 63.5] → [2.4, 2.3, 2.3] and horizon [174.3, 19.4, 20.2] → [1.2, 1.2, 0.9]. Median build ms increased 453.4 → 503.7 and 438.6 → 460.6. First-frame scans/buffers/2D allocations were 25/683/26 and 21/306/22 before, 0/0/0 afterward. Driver caches were not cleared.
  - `METAL=1 CH=world Q=high node tools/test/cosmic.js` passed 11 → 12 → 13 → menu, first renders 2.6/1.1 ms, one Canvas2D readback advisory. `METAL=1 CH=horizon Q=mobile node tools/test/cosmic.js` passed direct 13 → menu, 2.8 ms. `METAL=1 KAIJU=1 Q=medium node tools/test/cosmic.js` passed with two GLBs in each chapter, 2.3/1.4 ms. All three had zero browser/GL errors and zero recorded stalls.
  - `H_PORT=8655 node tools/test/out/route.js` ran an additional 1280 × 720 medium Metal route with accelerated progress (set size, rival kill, planet count, position by Sun and 81% eaten). The tier 3 → 4 swap, late-stepoff, 12, story-sun, 13 with SKRITCH retained, pause/restart with fresh warm group and sfxPaused false, story-finale, credits skip and title all completed twice. Checked gameplay screenshots for both. First run had one unlocalized recorder stall and GL 1281 (glGetProgramiv warning) in chapter 11 before the swap. Both cosmic chapters checked GL 0. The repeat logged no errors or stalls and GL 0 at all checkpoints. `H_PORT=8656 node tools/test/out/validate.js` ran separate stage checks for world, solar and horizon and returned GL 0 before/after teardown, resetSession, warmup, begin and in play.
  - `bash tools/test/run_all.sh` exited 0 twice. Before `fa34b99` was pushed, 6 PASS (smoke, combat 23/23, mobile, titans, world, duel). Before `72d2bd0` was pushed, 7 PASS (smoke, combat 23/23, mobile, titans, world, cosmic, duel). The world test ended in late-stepoff. The extra route above checked the rest. Final cosmic on SwiftShader without parallel shader compile had zero GL or browser errors, zero late links or reflection and no first-frame bufferData or texStorage2D. Solar/horizon build took 11921.8/7832.3 ms including 7620.6/5752.1 ms in warm-up. The largest build steps were world at 3553.6/1311.1 ms. First renders took 2.3/1 ms. The recorder still flagged gaps of 2625 and 1608 ms in solar and 1783 ms in horizon. Peak measured step/render was 9.5/2.3 ms in solar and 2.4/1.6 ms in horizon. Software timings do not predict hardware performance.
  - Local probes under ignored `tools/test/out/` included debug, probe and preview scripts for GL calls and draw/fence experiments, route.js and validate.js for the extra transitions and GL checkpoints, compare/ for the paired tests, logs and screenshots. A draw-only prototype still spent 232.9/196.3 ms in the warm draw on high. Resolving program inputs first reduced those calls to 8.3/7.9 ms in the high prototype. Initial sandboxed Chromium launch and remote lookup failed on permissions/DNS, both succeeded outside the sandbox.
- Not verified: the original player's device/build, a cold OS shader cache, live artifacts, physical phones, Safari or Windows drivers. Mobile quality ran on the Mac. No full unassisted playthrough or audible sound check.
- Open problems / next steps: Software rasterization still showed long gaps outside the measured JS frame work. Retest on the reporting device with the recorder and compare JS times against gaps. The intermittent earlier GL 1281 warning and single long-route stall could not be localized on repeat. Three's program interface is version-specific, so rerun the browser check after renderer changes.

## 2026-12-16: Review of cosmic startup changes
- Who: Caleb Telander with Codex
- Branch / commits: `friend` at `feaf9ac`, reviewed from the `origin/main` merge base `b8d51bf` through `23c92c9`, `fa34b99`, `72d2bd0` and `feaf9ac`. This entry follows the review.
- Goal: Run the review-bugbot branch review and report findings without applying fixes.
- Changed: `docs/AI_LOG.md` only, to record the review. The dedicated Bugbot agent type was unavailable. One local review agent used the skill's branch prompt.
- Tests: The reviewer simulated a readiness timeout and observed a call to getUniforms on an unready program. Review returned one medium and one low finding. No game or test code changed. Regression suite not rerun for this review.
- Not verified: how long a driver stalls after the timeout on real hardware, or whether an earlier WebGL error has caused a false test failure.
- Open problems / next steps: `js/story_cosmic.js:277` can synchronously query unfinished programs after a timeout. `tools/test/cosmic.js:149` can attribute a pending WebGL error from a prior scene to the current chapter. Both findings remain open.
