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

## 2026-12-16: Cosmic warm-up timeouts and WebGL error attribution
- Who: Caleb Telander with Codex
- Branch / commits: `friend`, `047785f` test attribution, `c2b8ba2` shader readiness checks and timeout coverage. Started at `0983015`. This entry follows both changes.
- Goal: Fix both review findings, add regression tests, repeat chapter measurements and run the full suite.
- Changed:
  - `tools/test/cosmic.js` drains and reports pending WebGL flags immediately before Continue and each Next Chapter click. The test checks only errors raised since that boundary and retains the chapter name on failure.
  - `js/game.js` distinguishes compileAsync completion from the eight-second timeout, clears the timer, restores the target and detaches the temporary group for reuse on both paths. Only completed compiles run the chapter callback.
  - `js/story_cosmic.js` checks the pre-draw fence when parallel shader compilation is unavailable. A timeout, failed or missing fence, lost context or replaced warm group skips synchronous reflection and the offscreen draw. Polls still use zero blocking timeout and created fences are deleted.
  - `tools/test/cosmic_guards.js` exercises the measurement boundaries with real WebGL errors. It also drives Game.warmup → Story.prewarm → Cosmic.warmDraw with a controlled renderer and clock. `tools/test/run_all.sh` includes this test. `docs/AI_LOG.md` appends this record.
- Tests:
  - Reproduced the original false positive in Metal Chromium by queuing menu errors with lineWidth(-1) and enable(-1). The previous test failed Chapter 12 with GL 1280. After the fix, `METAL=1 node -r ./tools/test/out/menu_errors.js tools/test/cosmic.js` reported [1280, 1281] before solar, no startup errors in either chapter and no recorded stalls. The two intentional warnings were expected. The injection script and the measure-*.log files remain in ignored `tools/test/out/`.
  - `node tools/test/cosmic_guards.js` reproduced reflection and drawing on both timeouts and the failed, lost and missing fence paths before the runtime fix. Afterward both regression groups passed. Two pending menu flags and one outro flag were separated from an intentional Chapter 13 error, which the test caught. All five unavailable paths performed zero uniform queries and draws, including after late compile completion. Both ready paths queried and drew once. Target, group and fence cleanup checks passed.
  - `H_PORT=8659 METAL=1 node tools/test/cosmic.js` passed three times on headless Chromium 151.0.7922.34, ANGLE Metal Apple M2 Max, main channel, 800 × 450 low, procedural models. First render ms for solar [2.4, 2, 2.1] and horizon [1, 1.2, 1], medians 2.1/1. Median compile 45.3/45.6 ms, warm-up 89.3/98.9 ms and whole build 459.8/446.3 ms.
  - The same command with `CH=world Q=high` passed 11 → 12 → 13 → menu with first renders 2.1/1.4 ms and one Canvas2D readback advisory. `CH=horizon Q=mobile` passed direct 13 → menu at 1.8 ms. `KAIJU=1 Q=medium` passed with two GLBs per chapter at 1.6/1.7 ms. Horizon GLB compilation took 478.9 ms within 533.2 ms of warm-up. Across all six Metal runs there were zero pending or startup GL errors, browser errors, recorded stalls, late links or uniform scans and zero first-frame bufferData or texStorage2D calls.
  - `node --input-type=module --check < FILE` for js/game.js, js/story_cosmic.js, tools/test/cosmic.js and tools/test/cosmic_guards.js, `bash -n tools/test/run_all.sh` and `git diff --check 0983015` all exited 0.
  - `bash tools/test/run_all.sh` exited 0 with 8 PASS (smoke, combat 23/23, mobile, titans, world, cosmic_guards, cosmic, duel). World stopped at late-stepoff with no errors. The high Metal run above checked Next Chapter. In the suite, SwiftShader without parallel compilation took 8085.6/5663.4 ms for the full warm-up and 2.8/1 ms for the first render. Both chapters reached play with no pending or startup GL errors, browser errors, late links or uniform scans, or first-frame bufferData or texStorage2D calls. The recorder flagged gaps of 2658 and 1658 ms in solar and 1692 ms in horizon. Peak measured step/render times were 9.2/2.8 ms and 3.4/1.6 ms. Software frame gaps remain outside those measurements.
- Not verified: actual GPU or driver hangs, the original reporting device, physical phones, cold driver caches, Safari, Windows or live artifacts. Timeout and context loss were simulated. Mobile quality used the Mac. Chapter tests bypassed goals with Story.complete.
- Open problems / next steps: Both review findings are addressed. Skipping optional warm-up on timeout can leave work for the first visible draw. The underlying cause of the intermittent Chapter 11 GL error remains unknown.

## 2026-12-17: Armored quadruped Blender study
- Who: Caleb Telander with Codex
- Branch / commits: `friend`, `daea22b` (scene and two renders, pushed to origin). This log entry follows the art commit.
- Goal: Create a Blender model from Caleb’s clay and colored images of the same creature.
- Changed:
  - `art/Abyssal.blend` contains the editable static model, shared color and clay scenes, procedural materials, studio lights and four cameras. The creature has one parent for placement. Abyssal is a working title.
  - `art/Abyssal.png` shows the dark armor, fangs and luminous markings. `art/Clay.png` shows the same model with the clay override.
  - `docs/AI_LOG.md` appends this record. Creation, inspection and render scripts ran from /private/tmp outside the repository.
- Tests:
  - Sandboxed Blender crashed on startup. Blender 4.5.17 LTS ran outside the sandbox. The final generation process saved the file then reported Cycles ViewLayer and deleted-engine exceptions during shutdown. Neither exception recurred in two fresh background loads.
  - Blender `--background --factory-startup --disable-autoexec --python-exit-code 1 art/Abyssal.blend --python /private/tmp/inspect.py` reported 2 scenes, 4 cameras, Portrait active, all objects shared, no external paths and 0 meshes requiring validation fixes.
  - Reopened with `--python /private/tmp/check.py --python /private/tmp/render.py`. Creature only, 360 meshes, 837508 vertices, 823828 polygons. All coordinates finite, 0 meshes with non-manifold edges, 0 nonpositive signed volumes, 0 parts disconnected from the body by mesh intersection tests. Visually checked the elevated, head detail and side previews and both final Cycles renders. `sips -g pixelWidth -g pixelHeight art/*.png` returned 2400 × 1280 for both. `git diff --cached --check` passed.
- Not verified: The references show one angle. Opposite and hidden surfaces are inferred. Interactive editing and game performance not verified. No JS changed and no game tests run.
- Open problems / next steps: The model uses overlapping separate meshes. It has no rig, animation, game export or runtime integration. No changes to the existing kaiju pack.

## 2026-12-17: Rebuild the hind legs on the Blender study
- Who: Caleb Telander with Codex
- Branch / commits: `friend`, `f0cd719` (hind legs and both previews). This log entry follows the art commit.
- Goal: “fix the back legs”
- Changed:
  - `art/Abyssal.blend` replaces the five overlapping sections of each rear leg with a continuous mesh from hip through heel. The new hind feet have their own toe spacing and orientation, giving the far claws clearance from the forearm in the portrait view.
  - `art/Abyssal.png` and `art/Clay.png` show the updated stance in color and clay. `docs/AI_LOG.md` appends this record.
- Tests:
  - Used Blender 4.5.17 LTS in background mode with temporary scripts in /private/tmp. Reviewed close side, rear and three-quarter renders from legviews.py and the whole silhouette against the supplied references.
  - Reopened art/Abyssal.blend with hindcheck.py, check.py and inspect.py. Vertex coordinates and transforms matched on all 335 retained meshes including the stage. Replaced 26 hind meshes with 18. All 18 have a minimum height of 0.001 units, with no faces of area at or below 1e-10. The creature has 352 meshes, 833072 vertices and 820028 polygons. Zero non-manifold, inward or disconnected meshes reported. Mesh validation required zero corrections. Both scenes share geometry and have four cameras and no external dependencies.
  - portraits.py rendered both final portraits. Reviewed both and checked dimensions with sips. Each is 2400 × 1280. `git diff --cached --check` passed.
- Not verified: Animated movement, game performance and interactive editing. No JS changed or game tests run.
- Open problems / next steps: The pose is static. Foot angles and the rear view are inferred from the supplied view. Toes and claws remain separately editable.

## 2026-12-17: Match the open-jawed head reference
- Who: Caleb Telander with Codex
- Branch / commits: `friend`, `0579981` (head and renders). This log entry follows the art commit.
- Goal: “can you fix the head?” using the new open-mouthed gray reference.
- Changed:
  - `art/Abyssal.blend` replaces the skull and jaw meshes. Added swept forehead and cheek plates, narrow eyes, recessed nostrils, staggered fangs, paired tusks, palate, tongue and a pointed lower jaw with a manual pivot. Reframed the Detail camera. The color scene retains the cyan accents from the earlier reference.
  - `art/Abyssal.png` and `art/Clay.png` show the revised pose. `art/Abyssal-Head.png` provides a closer color view. `docs/AI_LOG.md` appends this record.
- Tests:
  - Blender 4.5.17 LTS in background mode, with temporary scripts in /private/tmp. The first two generation attempts stopped on NumPy axis comparison and integer casting errors. Corrected both in skull.py. The first contact check found overlap between the two central upper fangs. Corrected the spacing and checked again.
  - Reopened the saved file with headcompare.py, teethcheck.py and inspect.py. All 240 meshes outside the head collection including the stage matched the prior vertices and world transforms. The creature contains 452 meshes, 1008152 vertices and 990948 polygons. No non-manifold, inward or disconnected meshes reported. All 38 teeth including tusks intersect supporting geometry and have zero tooth-to-tooth contacts in the saved pose. Validation required 0 mesh corrections. Two scenes share the objects, with 4 cameras and no external dependencies.
  - pivotcheck.py found 64 children of Jaw pivot. A temporary 3° Y rotation moved a lower tusk by (-0.0486, 0, -0.0949), left the upper fang fixed and returned the tusk to the original location with zero measured error.
  - Reviewed the front, profile and both three-quarter previews from skullviews.py. Rendered and checked the final two 2400 × 1280 portraits and the 1472 × 1152 head detail using portraits.py and headportrait.py. `git diff --cached --check` passed.
- Not verified: Full jaw travel, animation, in-game use and hidden anatomy beyond the supplied views. No JS changes or game tests.
- Open problems / next steps: The static model has a manual jaw pivot only. Larger pose changes may need fitting around the hinge or teeth.

## 2026-12-17: Match the axe silhouette in the head close-up
- Who: Caleb Telander with Codex
- Branch / commits: `friend`, `cbe5098` (revised crown and jaw and four renders). This log entry follows the art commit.
- Goal: Caleb pointed out the axe-like outline in a close-up of the reference. Interpreted this as a request to emphasize the continuous curve of the forehead, the notch behind the crest and the pointed lower jaw.
- Changed:
  - `art/Abyssal.blend` replaces the separate tall horns with overlapping plates and a hooked crest, revises the brow, muzzle, cheek armor, chin and tongue, retains the jaw pivot and points the Detail camera at the reference side.
  - `art/Abyssal-Head.png` and the new `art/Clay-Head.png` show the same left-facing angle. `art/Abyssal.png` and `art/Clay.png` are the updated full-body views. `docs/AI_LOG.md` appends this record.
- Tests:
  - Blender 4.5.17 LTS with temporary scripts under /private/tmp. Reviewed front, side, both three-quarter and full-body renders from axeviews.py. Fixed inverted winding on the first 14 shield meshes and smoothed the ridges that appeared in the front and clay views.
  - Reopened the saved file with inspect.py, teethcheck.py and headcompare.py. 2 scenes, 4 cameras, no external paths, all objects shared, 0 validation corrections. 445 creature meshes, 1013272 vertices, 996806 polygons. No non-manifold edges, inward shells or disconnected parts reported. All 38 teeth including tusks touch supporting geometry and there were 0 tooth-to-tooth contacts. Vertex and transform hashes matched for all 240 meshes outside the head including the stage.
  - pivotcheck.py on the candidate copied into art found 66 children. A 3° Y rotation moved the lower tusk by (-0.0486, 0, -0.0949) while the upper fang stayed fixed. Measured return error 0.
  - portraits.py and edgeview.py rendered two 2400 × 1280 full views and two 1220 × 1260 details. Checked dimensions with sips and visually reviewed all four. `git diff --cached --check` passed.
- Not verified: Full jaw travel, animation or in-game behavior. No JavaScript changed or game tests run.
- Open problems / next steps: The model is still static. The front and hidden surfaces are interpretations of the supplied views.

## 2026-12-17: Evenly spaced eyes
- Who: Caleb Telander with Codex
- Branch / commits: `friend`, `e8c7447` (model and previews). This log entry follows the art commit.
- Goal: “can you give it 3 evenly spaced eyes?” Interpreted as a row of three on each side, keeping the paired layout and cyan emission.
- Changed:
  - `art/Abyssal.blend` has three matched eyes with individual sockets and irises under each brow.
  - `art/Abyssal.png`, `art/Abyssal-Head.png`, `art/Clay.png` and `art/Clay-Head.png` show the new arrangement. `docs/AI_LOG.md` appends this record.
- Tests:
  - Blender 4.5.17 LTS with temporary scripts in /private/tmp. Reviewed eyeviews.py renders of both sides, the profile and the whole creature. Reopened the saved model with eyecheck.py. Three irises, three eyes and three recesses on each side. Mirrored iris centers matched. Distances between neighboring iris centers measured 0.38317722 and 0.38317799 Blender units on both sides. All 434 other meshes matched the prior vertex coordinates and transforms.
  - inspect.py and teethcheck.py reported 2 scenes with shared objects, 4 cameras, 0 external paths and 0 mesh corrections. The creature has 451 meshes, 1016728 vertices and 1000082 polygons. No non-manifold, inward or disconnected meshes reported. All 38 teeth remain attached with no tooth-to-tooth contacts.
  - Reviewed both final color and clay renders from portraits.py and edgeview.py. sips reported 2400 × 1280 for both full views and 1220 × 1260 for both details. `git diff --cached --check` passed.
- Not verified: Animated movement and gameplay. No changes to JavaScript or game tests.
- Open problems / next steps: None identified for this static eye layout.

## 2026-12-17: 360° turntable of the three-eyed model
- Who: Caleb Telander with Codex
- Branch / commits: `friend`, `8a5618e` (video). This log follows the video commit.
- Goal: “360 video of the model”
- Changed:
  - `art/Abyssal-360.mp4` shows one 12-second, 30 fps camera orbit of the current colored model. The camera moves slightly higher around the back and the lighting follows it. Chose a silent, looping H.264 turntable. Kept `art/Abyssal.blend` unchanged.
  - `docs/AI_LOG.md` appends this entry. Temporary scripts and render intermediates were generated outside the repository in /private/tmp/aby-orbit.
- Tests:
  - Blender 4.5.17 LTS background renders. The initial engine ID BLENDER_EEVEE was rejected. Switched to BLENDER_EEVEE_NEXT. Tested framing, corrected the direction of smoothing, checked the projected silhouette at every angle and rendered 1920 × 1080 RGB frames. The first run stopped during frame 180. Resumed from 180 through 299 and rendered 300 through 360 separately. No repeated 361st pose. Encoded with FFmpeg 9.0.2, libx264, CRF 16, yuv420p, BT.709 and faststart.
  - verify.py decoded 360 frames without error, all 360 distinct at 320 × 180 luma. Minimum projected left/right/bottom/top margins were 80.64/80.64/80.43/79.02 pixels. Mean absolute luma change at the wrap was 5.5985, compared with 5.1853 just before and 5.5062 just after. The maximum change relative to the local 21-frame median was 1.116×. File size 38,397,661 bytes.
  - Video Understanding reported 12.0 s, 1920 × 1080, 30 fps, no audio. Reviewed the whole rotation at 1 fps, then 30 fps around 0.5–0.667 s, 5.9–6.066 s, 9.9–10.066 s and the last and first 0.1 s. No visible framing cuts, slipping feet, missing frames or motion jumps at the batch boundaries or wrap. FFmpeg confirmed H.264 High, yuv420p. git diff --cached --check passed.
- Not verified: Playback on physical phones or other players. No game code changed or game tests run.
- Open problems / next steps: No known issues with the exported orbit. Playback repeat depends on the player. The model stays in its original pose throughout.

## 2026-12-18: Abyssal in a braced roar
- Who: Caleb Telander with Codex
- Branch / commits: `friend`, `c05fda5` (pose and render). This log follows the art commit.
- Goal: “can you pose him like this” using the supplied low, wide roaring stance with a raised head and double-curved tail.
- Changed:
  - `art/Abyssal-Roar.blend` is an independent static pose derived from the three-eyed model. Lowered the haunches, spread the paws, lifted the chest and head and opened the jaw. Lengthened the tail into a raised S, added scutes and lights around the return bend, curled the tongue and filled in the throat. Kept the jaw pivot, shared color and clay geometry and adjusted the studio lights and cameras.
  - `art/Abyssal-Roar.png` is the 2400 × 1280 color portrait from the saved file, rendered with 32 Cycles samples.
  - `docs/AI_LOG.md` appends this entry. Temporary Blender scripts and test views were kept in /private/tmp.
- Tests:
  - Blender 4.5.17 LTS, background with auto-execution disabled. Reviewed portrait, mouth, reverse and overhead proofs. An early blade generation pass failed on a NumPy axis comparison and was fixed by passing a tuple. Refined the framing, tail bends, jaw webbing and toe contact. An initial projection assertion found the Carapace camera cropped 45.52 px from the bottom. Reframed it and checked again.
  - Reopened the saved file with inspect.py, measureR.py, over.py, teethcheck.py, pivotcheck.py and beautyR.py. Two scenes, four cameras, no external dependencies, 0 mesh validation repairs. Minimum full-body margins in pixels were 66.80 (Portrait), 85.96 (Carapace), 90.61 (Elevation). The fourth view is a deliberate head detail. Three irises per side spaced 0.38317710 and 0.38317779 units apart.
  - 554 creature meshes, 1,113,560 vertices, 1,093,360 polygons. 0 nonmanifold, inward or disconnected parts, 0 within-mesh BVH overlaps between faces without shared vertices. Lowest vertex 0.0, individual toe and claw minima from 0.0 to 0.0009. 38 teeth with 0 tooth-to-tooth contacts. The 3° jaw test moved the lower tusk by (-0.0207, 0, -0.1057), upper movement 0.0, return error 0.0. 66 jaw children.
  - Final render reviewed at full composition. git diff --cached --check passed.
- Not verified: Animation, extreme jaw angles, printing and game integration. Separate sculpted parts intentionally intersect at attachments. No game code changed or game tests run.
- Open problems / next steps: Static sculpt with a movable jaw and no full-body armature. The original Blender file is unchanged. An unrelated local deletion of art/Abyssal-360.mp4 appeared during work and was left unstaged. That video remains tracked in Git.

## 2026-12-18: Second portrait with the tail across the foreground
- Who: Caleb Telander with Codex
- Branch / commits: `friend`, `ccbd22b` (second pose and render). Both entries follow the two art commits.
- Goal: “can you also pose it like this? for a separate image” using the left-facing reference.
- Changed:
  - `art/Abyssal-Stalk.blend` starts from the original model. Turned the head back toward the camera, angled the snout down and shifted the feet into a staggered stance. Swept a longer, tapered tail around the rear leg and up in front of the feet. Turned the jaw pivot with the head. Kept the color and clay scenes, reframed the cameras and adjusted the lighting.
  - `art/Abyssal-Stalk.png` is a separate 2400 × 1500 Cycles render at 32 samples.
  - `docs/AI_LOG.md` appends this record. Scripts and proof images were temporary in /private/tmp.
- Tests:
  - Reviewed the portrait, head close-up, opposite side and overhead views in Blender 4.5.17 LTS. The first proof cropped the far foot by 27.67 px and the near knee touched the upper arm. Adjusted the pose and framing. Corrected a test script scope error by running the contact test in the same script as its mesh data. Replaced the eye test's original world Y split with the rotated skull's center plane after the former failed on the turned head.
  - Reopened the saved file with inspect.py, measureS.py, over.py, verifyS.py, pivotcheck.py and beautyS.py. Two scenes, four cameras, 0 external dependencies, 0 mesh validation repairs. Minimum full-body frame margins 92.95 px (Portrait), 184.73 px (Carapace), 172.84 px (Elevation). Three eyes per side, spacings from 0.38317724 to 0.38317809.
  - 451 creature meshes, 1,016,728 vertices, 1,000,082 polygons. 0 nonmanifold, inward or disconnected parts, 0 within-mesh BVH overlaps between faces without shared vertices, 0 foreleg to hind leg contacts, 0 distal tail surface contacts with the tested leg meshes. Lowest vertex 0.0, individual toe and claw minima from 0.0 to 0.0007. 38 teeth with 0 tooth-to-tooth contacts. The 3° jaw test moved the lower tusk by (-0.0475, -0.085, -0.0461), upper movement 0.0 and return error 0.0. 66 jaw children.
  - Reviewed the full final image. git diff --cached --check passed.
- Not verified: Animation, printing or game integration. No game code changes or game tests.
- Open problems / next steps: Static pose with an adjustable jaw. The tail partly hides the paws in the main camera as in the reference. The earlier local video deletion remains unstaged.

## 2026-12-18: Playable beta Abyssal and atomic breath
- Who: Caleb Telander with Codex
- Branch / commits: `friend`, `042c19b` (playable species, mesh, animation and tests). This entry follows in a log-only commit.
- Goal: Make the three-eyed Blender creature playable in the beta city and pose him like the braced atomic breath reference.
- Changed:
  - `tools/art/abyssal.py` converts the original Blender scene into a weighted 29-joint GLB with anchors, vertex colors, pulse masks and three mesh resolutions. No edits to the source sculpt.
  - `kaiju/abyssal/abyssal.glb` contains the playable rig and `kaiju/abyssal/portrait.png` is a separate sculpt portrait for the picker and HUD.
  - `js/species/abyssal.js` defines the palette, names and fallback. `js/species/index.js` includes it only on beta. `js/ui.js` derives choices from the roster and paints the HUD. `js/ui_menuart.js` loads the portrait. `index.html` fits the six-choice rival grid. `js/main.js` adds the lobby display name.
  - `js/kaijuModel.js` mounts a single scaling rig through growth and warms all LODs and beam geometry. The original four species retain the pack pose path. `js/abyssalRig.js` animates opposing diagonal paws by distance, jaw, ten-part tail, crouch, staggered brace, recoil, glow wave and tapered beam. `js/monster.js` reduces the throat flash and skips duplicate beam particles on rigs with a custom beam. Existing attack timing, ray, damage and explosion logic remain in use.
  - `tools/test/abyssal.js` exercises the picker, W input, four legs and tail, mouth placement, interrupted and completed casts, foot height, aim, recovery, growth and main-channel exclusion. `tools/test/run_all.sh` includes it. `tools/test/h.js` and `tools/test/h2.js` support opt-in H_METAL=1 on Mac, with default software rendering unchanged.
  - `docs/AI_LOG.md` appends this record. The local preview server and capture scripts were temporary files under /private/tmp. Two 6-second, silent 1280×720 30 fps game captures are in git-ignored tools/test/out/Abyssal-City.mp4 and Abyssal-Breath.mp4.
- Tests:
  - Blender 4.5.17 LTS background export from art/Abyssal.blend exited 0. GLB 1,965,636 bytes, triangle counts 52,092 / 16,534 / 3,714 across two materials per level.
  - Initial software run failed smoke and combat after extracting the pack pose method without its monster reference. Stopped, restored the binding and reran. `H_PORT=8922 bash tools/test/run_all.sh` passed all 9 groups during development. Final `H_METAL=1 H_PORT=8925 bash tools/test/run_all.sh` exited 0, PASS smoke, combat (23 PASS), mobile, titans, world, cosmic_guards, cosmic, duel, abyssal. Final city walk moved from z -40 to -30.329328591732487 in 90 steps. Firing paw joint heights 0.28938–0.29132 radii, beam vs ray dot 0.9999999999999999, recovered spread below 0.000003 radians.
  - `node --input-type=module --check` via stdin passed on all 8 changed game modules. `node --check` passed for abyssal.js, h.js and h2.js under tools/test. `bash -n tools/test/run_all.sh`, git diff --check and git diff --cached --check passed.
  - Python preview on 8000 dropped requests. Stopped that server and tested a loopback Node preview on 8012. Playwright /private/tmp/liveA.cjs confirmed two independent skins and fallback. Extra /private/tmp/liveQ.cjs trials forcing Q on a 0.1 radius hatchling were inconclusive (charge 0 on one run, fire 0 on another). Retested at valid unlock thresholds using /private/tmp/freeQ.cjs and /private/tmp/duelQ.cjs. Both exited 0 after setting R=28.01, adding 120 life via addCount and pressing Q. Desktop, iPhone 13 emulation and ?kaiju=0 all showed charge 3.4 and fire 0.9833333333333337 after 214 steps, WebGL error 0. Custom beam active on both GLB runs and absent on fallback as expected. Duel loaded two independent rigs and material sets with zero load failures.
  - Reviewed in-engine walk and attack with Video Understanding at 2 fps over each clip and 30 fps around footfalls, release and recovery. Reduced initial washout, slowed tail release and damped head lift. Rechecked the final breath at 2 fps and at 30 fps around 3.31–3.57 and 4.48–4.96 s. No browser errors during either final capture.
- Not verified: Real phones, live online matches, the full food grind, every late-game appearance, and publication on the artifact host. Tests used accelerated progression. The close side-view videos use a custom camera and local test setup.
- Open problems / next steps: This first beta uses one scaling adult body and existing abilities. The artifact host needs an uploaded GLB and an abyssal/abyssal.glb URL in kaiju/assets.json when publishing. Localhost serves the file directly. Left the pre-existing local deletion of art/Abyssal-360.mp4 unstaged.

## 2026-12-18: Scaled skin for beta Abyssal
- Who: Caleb Telander with Codex
- Branch / commits: `friend`, `8692eaa` (export, assets, shader and test), followed by this log-only commit.
- Goal: Give Abyssal visible reptilian scales, shadowed gaps, a weathered sheen and cyan highlights when charging, with minimal rendering cost.
- Changed:
  - `tools/art/abyssal.py` bakes a seamless tile of staggered scales, uses the original sculpt's rings to carry coordinates through mesh reduction and adds shallower planar wear to the armor. The distant mesh skips UVs. The Blender source remains unchanged.
  - `kaiju/abyssal/abyssal.glb` now includes normalized 16-bit UVs on the two closer skin meshes. `kaiju/abyssal/scales-256.png` and `kaiju/abyssal/scales-128.png` pack normal slopes, crevice shade and roughness for regular and low/mobile quality. A client loads only one.
  - `js/abyssalRig.js` shares the texture across instances and samples once per mapped fragment. The light from the atomic charge picks out scale seams. Missing textures fall back to the original shader. `js/kaijuModel.js` awaits binding before the existing warm-up draw.
  - `tools/test/abyssal.js` checks shared mipmapped low-quality texture size, UVs, the untextured far mesh, two draws and triangle budgets at all levels. `docs/AI_LOG.md` adds this entry. In-game comparison stills and the 8.5 s walk/charge clip are local in git-ignored tools/test/out. Temporary captures, scripts and benchmark data are in /private/tmp.
- Tests:
  - Sandboxed Blender startup crashed. Ran Blender 4.5.17 LTS in background outside the sandbox with factory startup and auto-execution disabled. Final export exited 0. Compared the original and new GLBs in Node. Node and skin definitions matched, as did every original indexed vertex attribute for all 6 primitives. Triangle counts stayed at 52,092 / 16,534 / 3,714. UV seam splits added 966 / 606 / 0 vertices. GLB grew from 1,965,636 to 2,171,644 bytes. PNG sizes are 166,779 and 48,507 bytes.
  - `node --input-type=module --check` via stdin on both changed js/ modules, `node --check tools/test/abyssal.js`, `git diff --check` and `git diff --cached --check` passed. `H_PORT=8954 H_METAL=1 bash tools/test/run_all.sh` returned 0, PASS smoke, combat (23 PASS), mobile, titans, world, cosmic_guards, cosmic, duel, abyssal.
  - Playwright `/private/tmp/scaleBench.cjs` alternated old and new rigs in a static seed 7 sunset city, 1280 × 720 viewport, Chromium ANGLE Metal on Apple M2 Max, 13 batches of 10 renders per version per tier with readback. High median 2.55 to 2.55 ms per render, 406 draws, 1,614,700 triangles. Low median 1.59 to 1.59 ms, 380 draws, 1,007,642 triangles. No WebGL or page errors. This measures rendering only.
  - `/private/tmp/scaleLoading.cjs` on the 8012 preview returned 0. Two rigs shared a single request on desktop (256) and emulated iPhone 13 (128). Blocking the texture produced the expected base-skin warning and a 29-bone model. WebGL error 0 in all three cases. In-game high and low stills and walk/charge capture reported no browser errors.
  - Video Understanding timed out on the full-size upload. Inspected a 768 × 432 copy at 1.35 fps across 8.5 seconds and at 30 fps from 1.25–1.55 s and 5.80–6.12 s. Also inspected the original with FFmpeg at 1.5 fps and 30 fps around the same actions. No visible sliding of the scales during the stride or blast. Rechecked the local server on port 8012 after resuming, HTTP 200 for the 166,779-byte regular texture.
- Not verified: Physical phone performance, sustained frame rates over a full match, the hosted beta and non-Chromium graphics drivers. Emulation only verified the mobile resource choice.
- Open problems / next steps: Include the updated GLB and both PNG files when the owner publishes the beta. No change to the source Blender sculpt or the pre-existing local deletion of art/Abyssal-360.mp4.

## 2026-12-18: Abyssal charges atomic breath through his body
- Who: Caleb Telander with Codex
- Branch / commits: `friend`, `a1a9898` (effects and regression test), followed by this log-only commit.
- Goal: Replace the unnatural ground lights with energy running along the tail, arcs across the dorsal plates, bright seams and throat, a quiet dimming beat, release, cooldown steam and dust blown away from the paws.
- Changed:
  - `js/monster.js` skips the initial ring, repeated rings and surrounding sparks for Abyssal, including the fallback. The rig drives the throat glow. Shake subsides during the existing audio hush. Targeting, timing and damage are unchanged.
  - `js/abyssalRig.js` uses the existing masks and charge timers for the traveling light, glow in the mouth and between scales, dimming, firing pulse and 1.65 s cooldown. One reusable two-triangle ribbon jumps between blade tips. The loader warms it with the beam. Distant rigs skip arcs and particle bursts. A cancelled charge resets without venting.
  - `js/fx.js` adds directional dust and grit from grounded paws in the city and short wisps from the cooling spine using existing particle pools.
  - `tools/test/abyssal.js` checks stage timing, arc visibility, no rings, paw gusts, interruption, steam and recovery. `docs/AI_LOG.md` appends this entry. Capture and Playwright helpers are temporary in /private/tmp. The silent 6.8 s, 1280 × 720, 30 fps side-view preview is local at git-ignored tools/test/out/Abyssal-Charge.mp4.
- Tests:
  - `node --input-type=module --check` via stdin on all 3 changed modules, `node --check tools/test/abyssal.js`, `git diff --check` and `git diff --cached --check` passed. `H_PORT=8965 H_METAL=1 node tools/test/abyssal.js` returned 0. An interrupted and a full charge together yielded 0 charge rings, 12 paw gusts, 0 interrupted steam emissions and 5 cooldown emissions on low quality. Hush intensity reached 0.035, firing intensity returned to 1 and recovery to 0.
  - `H_PORT=8968 H_METAL=1 bash tools/test/run_all.sh` exited 0. PASS smoke, combat (23 PASS), mobile, titans, world, cosmic_guards, cosmic, duel, abyssal.
  - Local Playwright Q test accelerated growth to R 28.01 with 120 life. First trial failed the ring count because growth and the attack ran on the same frame. Traced both calls to Game.onEvolve and repeated after 120 settling steps. `node /private/tmp/chargeQ3.cjs` exited 0. Desktop and emulated iPhone 13 had arcs and 0 rings. Abyssal with ?kaiju=0 had no arcs and 0 rings. The Deepmaw control retained rings (22 this run). WebGL error 0 in all four cases.
  - Captured twice in Chromium Metal with no browser errors. Adjusted dust, throat light and steam after inspecting the first capture. Reviewed the second capture using Video Understanding on a 768 × 432 copy at 1.5 fps over 7.3 s and 30 fps during 2.69–2.98 and 3.93–4.28 s. Verified the arc, dimming and beam release. Trimmed the opening half-second to avoid an overhead obstruction and rechecked the final preview with FFmpeg at 2 fps.
- Not verified: Sound playback, physical phones, online games, hosted beta, and all late-game environments. The preview uses an accelerated unlock and a custom camera.
- Open problems / next steps: Evolution and blast impact retain their own effects. The procedural fallback has a throat glow only during charge. The earlier local deletion of art/Abyssal-360.mp4 remains unstaged.

## 2026-12-18: Keep the atomic charge beneath Abyssal's scales
- Who: Caleb Telander with Codex
- Branch / commits: `friend`, `b63d676` (shader), followed by this log-only commit.
- Goal: Remove the light covering the tail during atomic breath. Show the cyan charge through gaps in the armor and keep the dorsal spikes bright.
- Changed:
  - `js/abyssalRig.js` removes the broad white and cyan tail pulse. It uses the existing scale texture's shadow channel for the moving glow and adjusts the threshold along the narrowing tail to keep the grooves visible after filtering. It reduces the boost on the tail markings, fades full blade emission toward the tail, and retains thin procedural cracks on the untextured fallback. Updated shader cache keys. No additional draws, texture samples or lights.
  - `docs/AI_LOG.md` appends this record. The silent preview at `tools/test/out/Abyssal-Under-Scales.mp4` is local and git-ignored. Temporary capture files stayed in /private/tmp.
- Tests:
  - `node --input-type=module --check < js/abyssalRig.js`, `git diff --check` and `git diff --cached --check` passed. `H_PORT=8968 H_METAL=1 bash tools/test/run_all.sh` exited 0. PASS smoke, combat (23 PASS), mobile, titans, world, cosmic_guards, cosmic, duel, abyssal. Abyssal had 0 charge rings, 12 paw gusts, 5 steam emissions and recovered to [0,0,0,0].
  - `H_PORT=8962 TAKE=seams2 SHOTS=219 R=1.8 X=40 Z=32.36 MOOD=sunset node /private/tmp/chargeClip.cjs` in Chromium returned errs []. The first pass (TAKE=seams1) also returned errs [] but the tail seams were hard to see. Adjusted the threshold and inspected the second capture. In the same 80 × 60 patch at (388,376) in frame 45, an FFmpeg RGB24 and Node count found 2314 of 4800 pixels with R >= 135, G >= 190, B >= 210 before (crest2) and 3 after (seams2).
  - Reviewed the full 6.8 s preview with Video Understanding on a 768 × 432 copy at 1.65 fps and at 30 fps over 0.84–1.23 and 3.45–3.74 s. Saw the curling tail retain detail and the dorsal blades light up on release. Checked full-size stills and tail crops. Local server on port 8012 returned the v2 shader.
- Not verified: Physical phone appearance, performance benchmarks, hosted beta and all environments. The clip uses an accelerated unlock and side camera.
- Open problems / next steps: The separate blast impact wave still crosses the view after firing. The pre-existing local deletion of art/Abyssal-360.mp4 remains unstaged.

## 2026-12-18: Keep blast-hit streetlights grounded
- Who: Caleb Telander with Codex
- Branch / commits: `friend`, `0bf4c2d` (physics and checks), followed by this log-only commit.
- Goal: Improve the streetlights flipping and standing back up behind Abyssal during atomic breath. Keep the other agent's blast redesign separate.
- Changed:
  - `js/combat_world.js` shares the gravity and contact step with the existing combat knockdowns. It calculates a prop's fall direction and stop angle, including the pole base and projecting arm of a lamp or traffic signal.
  - `js/destroy.js` uses that tilt around the base instead of overshooting through the road. Checks nearby walls once for poles, adds one small rebound, moves dust and sparks to contact, dims the lamp and releases interrupted falls. Strides now respect their actual radius.
  - `js/nuke.js` restricts the prop query to the newly swept distances, includes the final strip of the blast radius and skips fallen objects. Only this hunk was staged from the shared file.
  - `js/model_props.js` lets the lamp lens respond to the instance tint. `js/trafficViz.js` hides the separate signal head when its supporting pole has fallen.
  - `tools/test/topple.js` covers reach, single impact, ground clearance, diagonal direction, dimming, wall contact and removal during a delayed fall. `tools/test/run_all.sh` includes this test. `docs/AI_LOG.md` appends this entry.
- Tests:
  - `node --input-type=module --check` via stdin for all five changed modules, `node --check tools/test/topple.js`, `bash -n tools/test/run_all.sh`, `git diff --check` and `git diff --cached --check` passed. Compared all seven staged files byte for byte with the isolated test copy.
  - `H_PORT=8967 H_METAL=1 node tools/test/topple.js` initially passed 5 checks with errs []. Added the wall and removal case. `H_PORT=8975 H_METAL=1 Q=low DEV=iphone node tools/test/topple.js` in the shared workspace passed 6 checks with errs [], 3 spark bursts and minimum vertex Y relative to pavement -2.2831003754220092e-7.
  - Ran `H_PORT=8974 H_METAL=1 bash tools/test/run_all.sh` on an isolated copy of f2022d1 plus these changes. First run failed all 10 groups because the copy could not resolve Playwright. Linked the existing node_modules and repeated. Exit 0, PASS smoke, combat (23 PASS), mobile, titans, world, cosmic_guards, cosmic, duel, abyssal, topple (6 PASS, errs [], 3 spark bursts, minimum relative Y -2.2956128020723554e-7).
  - Replayed the original seeded sunset street with temporary Playwright scripts. First location trace tried to cast too early and found no blast. Restored the 42 approach steps. All 10 lamps within the 22.958 radius settled, including the lamps at 19.24 and 20.58. The ones at 23.36 and 24.77 stayed up. Inspected different angles, added a facade stop after seeing the lamps near a wall. Final isolated Chromium capture streetD returned errs []. Silent local preview at git-ignored tools/test/out/Streetlight-Physics.mp4. Video Understanding metadata failed once with RPC UNAVAILABLE, then succeeded on retry. Reviewed the 5.37 s preview at 2 fps and 30 fps over 2.26–2.45 and 2.58–2.88 s. Verified contact, sparks, dark lenses and no second launch.
- Not verified: Physical phones, sound, hosted beta, performance numbers or final blast styling. The preview uses a fixed close camera and the earlier blast visuals.
- Open problems / next steps: Contact uses a local ground plane and checks walls at the start of the fall. A later collapse of a supporting wall will not restart a settled pole. The other agent's in-progress blast files and the earlier deletion of art/Abyssal-360.mp4 were left untouched.

## 2026-12-18: Atomic Breath blooms into fire and rolling smoke
- Who: Caleb Telander with Codex
- Branch / commits: `friend`, `b3cd261` (effects and regression checks), followed by this log-only commit.
- Goal: Improve the explosion of Atomic Breath.
- Changed:
  - `js/game.js` passes the charged beam's contact height, scales back the flash and glow, and removes the three extra shock rings. Damage, range, charge timing and sound unchanged.
  - `js/nuke.js` builds shared clouds from overlapping lobes, shades hot folds beneath cooling smoke, shortens the screen flash, and puts one thin front and trailing dust on the existing wave curve. Scripted blasts and clashes share the new cloud. Only the charged hit starts cyan. Phones and low quality skip fragment noise. Warmup and live blasts use the same shader variant.
  - `js/fx.js` sprays incandescent fragments from the beam contact using the existing particle pool, with 84 particles on mobile and 288 on desktop.
  - `tools/test/abyssal.js` checks a single spray through interruption and successful firing, early color, wave position, plume growth, cooling and retirement of the flash stage. `docs/AI_LOG.md` appends this record.
- Tests:
  - `node --input-type=module --check` via stdin on all four files, `node --check tools/test/abyssal.js`, `git diff --check` and `git diff --cached --check` passed.
  - `H_PORT=8973 H_METAL=1 bash tools/test/run_all.sh` isolated on f2022d1 plus the visual changes exited 0, PASS smoke, combat (23 PASS), mobile, titans, world, cosmic_guards, cosmic, duel, abyssal. Repeated on the combined branch after the streetlight changes, reusing the computed front radius for the scenery query.
  - `H_PORT=8973 H_METAL=1 bash tools/test/run_all.sh` on the final combined workspace exited 0, PASS smoke, combat (23 PASS), mobile, titans, world, cosmic_guards, cosmic, duel, abyssal, topple (6 PASS). One spray, initial wave gap 0.080747 radii, ion 0.931 to 0 and plume height 1.252 to 6.648.
  - `H_PORT=8974 node /private/tmp/impactCheck.cjs` initially failed on an underwater test point 4 units above the seabed at -5.320485, clamped to sea level. Retested 4 units above water using Chromium iPhone 13 emulation. Exit 0, hit Y 4, gap 0, mobile and lite true, scripted cloud ion 0, both clouds removed, WebGL 0, errs [].
  - Compared city stills in the gameplay and side cameras. The first capture helper advanced extra steps and was corrected. Reduced white clipping and shrank the inner ball into the plume after reviewing the first pass. Final `H_PORT=8943 TAKE=blastFinal AZ=-14 X=120 Z=-235 SHOTS=204 MOOD=sunset node /private/tmp/blastClip.cjs` exited 0 with errs []. Local ignored preview `tools/test/out/Atomic-Impact.mp4` is silent, 1280 × 720 at 30 fps, accelerated unlock and custom side camera. Reviewed full-size stills and a 768 × 432 copy with Video Understanding at 1.65 fps across 6.8 s, then 30 fps over 0.933–1.122, 1.333–1.608 (RPC unavailable once, succeeded on retry) and 2.30–2.59 s. Beam landed with the flash, spray spread through the color change, and the rising cloud stayed continuous as the beam ended.
- Not verified: Physical phones, performance benchmarks, sound playback, online games, hosted beta, and every chapter or camera angle. The canvas capture excludes the CSS flash.
- Open problems / next steps: No known blocker. Left the existing local deletion of art/Abyssal-360.mp4 unstaged.

## 2026-12-18: Smooth Abyssal's tail and brace against atomic breath
- Who: Caleb Telander with Codex
- Branch / commits: `friend`, `e693f48` (motion and regression checks), followed by this log-only commit.
- Goal: Give the beam recoil more weight and reduce the abrupt changes in tail speed before and after launch.
- Changed:
  - `js/monster.js` skips the caster's backward impulse for grounded Abyssal. The airborne and water cases and the other species retain their push. Beam targeting, damage, timing and the separate blast work are unchanged.
  - `js/abyssalRig.js` solves the leg angles at a fixed paw width, staggers compression through the neck, shoulders and hips, and eases pressure out with the beam. A delayed curl passes down the ten joints. The hips rise gradually and the tail filters its side swing and uncoils more slowly.
  - `tools/test/abyssal.js` measures paw motion in model coordinates, launch impulse, time of peak recoil at each joint, early tail curl and maximum displacement and acceleration of the last tail bone during discharge and recovery. `docs/AI_LOG.md` appends this record. The silent 6.8 s side view is local at git-ignored tools/test/out/Abyssal-Recoil.mp4.
- Tests:
  - `node --input-type=module --check` via stdin for all three changed JS files, `node --check tools/test/abyssal.js`, `git diff --check` and `git diff --cached --check` passed.
  - `H_PORT=8966 H_METAL=1 node tools/test/abyssal.js` passed before and after the smoothing pass. Final run exited 0, [] errors, paw drift 2.25e-14 model units, grounded push 0, peak neck/chest/hips displacement at 0.067/0.133/0.200 s. Maximum last-bone step 0.04787 and acceleration 13.61 model units/s² at 60 Hz.
  - `H_PORT=8984 H_METAL=1 DEV=iphone Q=low node /private/tmp/recoilControl.cjs` exited 0. 4 PASS, errs []. Simulated flags in an emulated iPhone with blast creation stubbed. Horizontal impulse divided by radius was 0 on land, 1.59608 in air, in water and with the Deepmaw species flag.
  - Temporary Chromium traces with /private/tmp/kickTrace.cjs and /private/tmp/coilTrace.cjs, seed 7, R 1.8, sunset, x 40, z 32.36. Initial permission check timed out, retry succeeded. Compared c3f5cec to the final rig at 60 Hz. Peak acceleration of the rearmost mesh vertex relative to the body fell from 115.90 to 23.38 in the first 0.6 s and from 99.61 to 10.03 in the 4.5–6.75 s release window, in model units/s². Final 30/60/120 Hz traces returned errs [], minimum local Y across 1,807 tail vertices 0.3196 in each. Peak uncoiling speeds 2.72/2.73/2.73 model units/s.
  - Three in-game takes with /private/tmp/chargeClip.cjs returned errs []. An early FFmpeg contact sheet read raced the encoder, repeated successfully on the completed clip. Reviewed the intermediate and final footage with Video Understanding, sampling the full sequence at 1.7 fps then the final walk-to-brace at 16 fps (0.25–0.96 s), release of the beam at 30 fps (3.54–3.85 s) and tail recovery at 20 fps (4.94–5.48 s). Local port 8012 served the new rig.
  - `H_PORT=8968 H_METAL=1 bash tools/test/run_all.sh` exited 0 twice, including after the final smoothing changes. PASS smoke, combat (23 PASS), mobile, titans, world, cosmic_guards, cosmic, duel, abyssal, topple.
- Not verified: Physical phones, sound, online play, every terrain or size, or the hosted beta. The video uses a custom side camera, accelerated unlock and canvas capture. The CSS flash is outside that capture.
- Open problems / next steps: No known blocker. Paw measurements exclude overall growth or external pushes. The earlier deletion of art/Abyssal-360.mp4 remains unstaged.

## 2026-12-18: Abyssal steps back into stance after firing
- Who: Caleb with Codex
- Branch / commits: `friend`, `b102406` (animation and test), followed by this log-only commit.
- Goal: Fix all four feet sliding back together after atomic breath.
- Changed:
  - `js/abyssalRig.js` gives each paw a timed lift, toe roll, move and plant after grounded discharge. The torso shifts weight and rises in stages. Moving blends into a matching stride without waiting for recovery.
  - `tools/test/abyssal.js` counts lifts, tracks maximum simultaneous airborne paws and measures horizontal drift near ground level in model coordinates.
  - `docs/AI_LOG.md` appends this entry. Local silent previews are git-ignored in tools/test/out/Abyssal-Footwork.mp4 (6.8 s) and tools/test/out/Abyssal-Steps.mp4 (4.23 s, opposite side at half speed).
- Tests:
  - `node --input-type=module --check` via stdin for both JS files, `node --check tools/test/abyssal.js`, `git diff --check` and `git diff --cached --check` passed.
  - `H_PORT=8966 H_METAL=1 node tools/test/abyssal.js` passed, errors []. At 60 Hz each paw lifted once, peak heights 0.14959, 0.14886, 0.12996 and 0.12964 in hand L/R and foot L/R order. At most one paw above 0.015 and maximum planted horizontal displacement 0.00005943 model units per frame.
  - Temporary Chromium traces via /private/tmp/pawTrace.cjs at R 1.8, seed 7, sunset, x 40, z 32.36 returned errs []. At 30/60/120 Hz maximum per-frame planted movement was 0.0001063/0.0000640/0.0000361 model units, with at most one paw raised. At 60 Hz walking input 0 and 0.43 s into recovery produced movement by 0.033 and 0.450 s respectively.
  - /private/tmp/chargeClip.cjs, pawWalk.cjs and pawSlow.cjs captured the beta with errs []. Reviewed the old slide and revised in-game takes with Video Understanding. Sampled the final full clip at 1.7 fps then 24 fps from 4.74–5.87 s, the half-speed reverse view at 3 fps then 12 fps at 0.92–1.80 and 2.05–2.98 s, and the walking transition at 4 fps then 24 fps from 0.84–1.29 s. Widened the reverse angle to keep the claws in frame. Port 8012 served the new rig.
  - `H_PORT=8968 H_METAL=1 bash tools/test/run_all.sh` exited 0. PASS smoke, combat (23 PASS), mobile, titans, world, cosmic_guards, cosmic, duel, abyssal, topple (6 PASS).
- Not verified: Physical phones, online play, hosted beta, uneven ground or every size. Videos use custom cameras on a flat street. Measurements exclude growth and external pushes.
- Open problems / next steps: Lowest resting claw vertex about 0.005 model units below the ground plane. Normal walking is not foot-locked. A foreground traffic light obscures part of the separate walking test after the transition. No known blocker. Left the pre-existing deletion of art/Abyssal-360.mp4 unstaged.

## 2026-12-18: Check friend against main
- Who: Caleb with Codex
- Branch / commits: `friend` at `5dbb271`, compared with `origin/main` at `28e7a2a` before this log entry.
- Goal: Check whether friend includes Josh's latest changes on main.
- Changed:
  - docs/AI_LOG.md: record this comparison. No merge or game changes.
- Tests: `git fetch origin main friend` updated origin/main from b8d51bf to 28e7a2a. `git rev-list --left-right --count HEAD...origin/main` returned 39 and 43. Adding --cherry-pick returned 39 and 43. `git rev-list --left-right --count HEAD...origin/friend` returned 0 and 0.
- Not verified: Merge conflicts and gameplay. No game tests run for this log entry.
- Open problems / next steps: Main changed js/game.js and js/nuke.js, both with local edits. Left these, the local tools/test/abyssal.js edits and the art/Abyssal-360.mp4 deletion untouched.

## 2026-12-18: Rolling Atomic Breath plume and lower rendering cost
- Who: Caleb Telander with Codex
- Branch / commits: `friend`, `a2b63e5` (rendering and regression checks), followed by this log-only commit.
- Goal: Continue improving the explosion and make sure the code is performant.
- Changed:
  - `js/nuke.js` uses indexed geometry with lower detail on mobile/low, normal shading on the stretched stem and a shared 32 KiB R8 noise volume uploaded during warmup. Hot gas moves up through the center and rolls around the underside. The crown broadens and drifts, smoke thins and the mobile visual tail ends by 7.6 s. The same cloud renderer serves clashes and story blasts. No changes to destruction, damage or simulation lifetime. Reuses the warmed render objects up to the existing two/three cloud limit, culls offscreen meshes, skips detail on cold smoke and avoids a forced layout for the flash. Draws after water, keeping cloud depth writes consistent through the fade.
  - `js/game.js` disposes pooled materials and detaches clouds before generic scene teardown reaches the shared geometry and texture.
  - `tools/test/abyssal.js` checks the low tier geometry budget, reuse, independent concurrent clouds, reset of wave/target/ion state, elevated hit and cleanup. `docs/AI_LOG.md` appends this record.
- Tests:
  - `node --input-type=module --check` via stdin on all three changed files, `node --check tools/test/abyssal.js`, `git diff --check` and `git diff --cached --check` passed.
  - `H_PORT=8973 H_METAL=1 bash tools/test/run_all.sh` exited 0 twice, including after fixing the smoke transition. PASS smoke, combat (23 PASS), mobile, titans, world, cosmic_guards, cosmic, duel, abyssal, topple (6 PASS). Low cloud 3513 vertices, 6 meshes, all six reuse/cleanup flags true.
  - `H_PORT=8972 node /private/tmp/cloudBench.cjs` original vs final js/nuke.js on Chromium ANGLE Metal, Apple M2 Max. Alternated 15 batches each of 40 isolated renders with readback, cloud ages 0.50–1.67 s, no gameplay or postprocessing. First approval timed out, retry succeeded. Final exit 0, WebGL 0, errs []. High 1280 × 720 median ms/render near 0.1875 to 0.0875, wide 0.115 to 0.0575. Mobile 864 × 486 near 0.0575 to 0.0575, wide 0.060 to 0.0575. Mobile wide 90th percentile batch mean rose from 0.0675 to 0.1025 ms. At 0.75 s, 6 draws throughout, 44007 position vertices and 15440 triangles before, 6988/9356 high and 3513/4128 mobile after.
  - `H_PORT=8972 node /private/tmp/cloudLate.cjs` same test at 6–10.29 s. First mobile near median regressed from 0.035 to 0.0425 ms. Skipped cold detail and shortened mobile visual fade. Final exit 0, WebGL 0, errs []. High median near 0.170 to 0.065, wide 0.1175 to 0.065 ms. Mobile near and wide 0.0325 to 0.0225 ms, includes cleared frames.
  - `H_PORT=8972 node /private/tmp/plumeRepeat.cjs` exited 0, WebGL 0, errs []. 60 isolated blasts per tier. Renderer program/geometry/texture counts at shots 6 and 60 stayed 55/1021/67 on mobile and 55/971/64 on high. Reused 2 and 3 groups respectively, disposed 12 and 18 materials, 0 scene children left.
  - Reviewed sunset side and mobile gameplay stills. Adjusted banded column shading and restored one detail sample for mobile. `H_PORT=8943 TAKE=plumeDepth AZ=-14 X=120 Z=-235 SHOTS=432 MOOD=sunset node /private/tmp/blastClip.cjs` exited 0, errs []. Video Understanding sampled 768 × 432 copies of plumeFinal, plumeSea and plumeDepth at 0.8 fps over 14.4 s and 30 fps near 6.4 s. First caught distant water cutting through the smoke, then a depth-write change exposing the far side abruptly. Neither was visible in the final 6.30–6.59 s check. Also reviewed beam contact at 30 fps, 0.935–1.14 s. Silent local 1280 × 720 preview in ignored `tools/test/out/Atomic-Plume.mp4`, custom camera and accelerated growth.
- Not verified: Physical phones, whole-match frame rates, other graphics drivers, audio, hosted beta and all story environments. Benchmark timings are specific to this Mac, and canvas video omits the CSS flash.
- Open problems / next steps: No known blocker. Watch mobile frame pacing on device. Earlier deletion of art/Abyssal-360.mp4 remains unstaged.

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

## 2026-12-17: round 20b, earth -> space seam, step cadence, units (owner's Claude session)
- Who: owner with Claude Code (cloud), helpers on h20/space and h20/gait merged into `main`.
- Goal (owner's words): "earth assets glitch a bit when you are transitioning from earth only to show some space"; "still having issue when I'm around 300+ M size"; "the steps the monsters take are too frequent. How slow they were last time was perfect ... footsteps when they got larger had increasing bass"; "There should be a toggle for measurements to be in imperial or metric".
- Changed:
  - js/tiers/space.js: sea batches of the home planet kept at the tier 3 -> 4 swap (lands vanished); jagged horizon ring geometry; solar props fade in by opacity 0.55-0.85 (were ghost-like); bed and air ring made early; floor fade 0.45-1; env intensity handover.
  - js/scale.js `warmGen`: geometry signature in the dedupe key (morph-target LODs) and carried/preview objects compiled against the right lights: 0 program links at the swap.
  - js/kaijuAnim.js: cadence back to the procedural `st.stride` (old rate); light bodies may step up to 2x faster; hip swing up to 46 deg (42 quad). Steps/s at R 8: 1.2 (was 2.7-5.0 after round 20, 1.17 before); R 30: 0.9.
  - js/footfall.js (new), js/audio.js: footstep pitch/low-pass/sub thump/rumble scale with tier-aware bigness, so steps keep getting deeper on every tier (the old pitch went UP after each tier re-base).
  - js/units.js (new), index.html, main.js, scale.js, util.js, feel.js, story*.js, evac.js, coop.js, fort.js, military.js, police.js: Metric/Imperial setting (main menu next to Picture, pause menu in the Sound row), saved as dm_settings.units; every displayed length follows it. Recorded voice lines still say metres.
  - js/reactions.js, js/game.js: the phone-flash Points shader is compiled in warmup (was compiled on the first flash mid-game; caused an intermittent nuke-test FAIL "no shader program compiled by the blasts" 84 -> 85).
  - tools/test/seam.js, tools/test/units.js (new), kaiju.js (cadence limits), run_all.sh.
- Tests: h20/space branch: run_all 10/10 PASS + seam PASS; CH=world END=1 and CH=solar END=0 errs []. h20/gait branch: run_all 10 PASS, 1 FAIL (nuke shader check; reran PASS, also PASS on unmodified HEAD -> flaky). After the warmup fix: nuke.js PASS (85,85) once. Merged main full suite (`run_all.sh`): 12/12 PASS (smoke, combat, mobile, titans, world, duel, audio_leak, nuke, kaiju, kaiju_assets, seam, units). Published to the beta artifact as version 1797487450-cc2b (21 files); then promoted to the main artifact on the owner's approval as version 1797487661-3ab6 (159 code files incl. the chapter 9 chunk-crash fix; js/channel.js kept as main, so main still uses the procedural monsters; no GLB/WebP on main). Main-mode check before that (H_BETA=0): smoke, mobile, nuke, units PASS, errs [].
- Not verified: footstep sound by ear; real GPU/phone; the owner's "300+ M" issue could NOT be reproduced (chapter 12 from 2,765 km to 4.9 AU: no seams or spikes in software GL) -> need the HUD text, quality setting or a __dmDiag() dump; tier 4 -> 5 pregen links ~50 programs (pre-existing, possible stutter on real GPUs).
- Open problems: feet slip more with the slow cadence (quadrupeds ~0.5-0.6 slip ratio at R 8); hatchling at R 1.4 steps ~2/s (old 1.2); imperial lines vs metric voice recordings.

## 2026-12-17: kaiju models on in the main game (owner's Claude session)
- Goal (owner): "Enable models on main".
- Changed:
  - js/kaijuModel.js: `KAIJU_ON` is now on in every build (was `BETA`); `?kaiju=0` still gives the procedural monsters.
  - kaiju/assets.main.json (new): the 32 GLBs copied server-side from the beta artifact to the main artifact (copy_asset; every sha256 matched the local file); published on main as kaiju/assets.json.
  - Main artifact: assets capability declared; 192 WebP textures, kaijuModel.js and the map published -> version 1797488045-7104. Beta got the same kaijuModel.js -> 1797488047-3449.
  - AGENTS.md: notes on the two asset maps and the new default.
- Tests (main mode, H_BETA=0, models now on by default): smoke, mobile, kaiju, kaiju_assets PASS, errs []; kaiju_assets loaded and freed real GLBs in main mode.
- Not verified: the live main artifact loading the GLBs from its own /_blob/ URLs in a real browser (localhost skips the map); load time and memory on real phones.

## 2026-12-17: beta cheat panel (owner's Claude session)
- Goal (owner): "add a cheat menu to the in game menu on the beta so it's easier for me to playtest".
- Changed: js/cheats.js (new): a "Cheats · beta only" box in the pause menu, under Resume/Restart/Quit, shown only when BETA is true: Grow x2, Shrink 1/2 (mass), Heal, God (invuln on/off, kept across restarts), Max powers (every ability to level 3 via game.onAbility), Recharge (all cooldowns incl. Atomic Breath), Win chapter (story goal met, same hook as tools/test/chapter.js END=1). js/main.js: installCheats(game). tools/test/cheats.js (new, in run_all.sh): each button + no panel with beta=0.
- Tests: cheats.js 10/10 PASS errs []; smoke PASS errs []. Screenshots desktop and iPhone landscape checked: on the phone "Win chapter" needs a scroll of the pause card.
- Published: beta only (js/cheats.js, js/main.js). NOTE for the next main promotion: main.js now imports cheats.js, so publish cheats.js with it (it does nothing on main).
- Not verified: Max powers announcements while paused (several unlock banners may queue); Win chapter in every chapter (uses the same hook the chapter tests use).

## 2026-12-17: frozen gameplay after a restart (owner's Claude session)
- Report (owner): "major explosions and lots of stuff happening is completely freezing my game. the UI moves around just fine, but the gameplay itself becomes completely frozen". Their __dmDiag() (beta, story:fission, GTX 1660 SUPER, 59-60 fps, no stalls) showed errors, not slowness: "Cannot set properties of undefined (setting 'slot')" in Entities.removeInstance from tickChunks every second, "(setting 'hi')" in hashRemove, then "reading 'size'" in Entities.cull every frame. The breadcrumb times reset (64 s -> 7.9 s): the chapter had restarted.
- Root cause: G._chunks (monster chunks), G._tops (knocked-over props) and G._hz (hazard creatures) lived on the Game and were never emptied when a new world was built. 45 s after a restart the old run's landed chunks expired and were removed from the NEW world's mchunk batch (k.batch is per world): pop/replace at a stale slot left holes in the instance list, so step() threw every frame (gameplay frozen, HUD alive) and cull() threw every frame. Same family as the chapter 9 crash fixed at the handoff.
- Changed: js/combat_core.js `worldList(G, key)` (a per-world list, emptied when G.ents changes), used for _chunks; js/combat_world.js the same for _tops and _hz; js/entities.js removeInstance does nothing unless b.list[e.slot] === e, hashRemove only removes e from its cell if it is there. A first perf-investigation helper was stopped once the diagnostics showed it was not a performance problem (no changes kept).
- Tests: tools/test/restart_chunks.js (new, in run_all.sh): OLD code -> FAIL with the exact player errors ('slot' in step, 'size' in view), 6 holes; FIXED -> PASS, errs []. combat 23 PASS errs []; smoke, nuke, CH=world END=1 PASS errs [].
- Published: beta, then main on the owner's approval (same 3 files).
- Not verified: the full run_all on this commit; the owner's exact session.

## 2026-12-17: audio crackle and dropouts under heavy load (helper on h22/audio)
- Who: owner's Claude session, audio helper working in a worktree on branch `h22/audio` (from `main`).
- Branch / commits: `h22/audio`, 757319f (mix bus + voice budget), 303384f (audio_stress test), plus this log commit. Not pushed, not merged, not published.
- Goal (player report): "having lots of audio, especially bass-heavy audio, going simultaneously seems to overwhelm something, causing all game audio to crackle and eventually go out entirely until things calm down" (Windows, Chrome/Electron, GTX 1660 SUPER).
- Root causes (measured headless, 40 s in-game chaos: Free Play, 3 rivals, army, a nuke every 4 s):
  - Many buses bypassed the limiter: the big-blast bus (nuke layers, laser, charge), the recorded score, stingers, voice lines, menu music all went straight to `master` after the limiter/soft clip. Master peak 2.17, 69,342 samples above 1.0 (hard digital clipping = crackle). Even normal walking drove the old limiter ~4 dB and the soft clip all the time (offline normal play: peak 1.17, 446 clipped samples).
  - No global voice/source budget: up to 197 live sources, each footstep made its own brown-noise rumble + sub tone, filters automated per sample. The audio clock fell 1.29 s behind real time (render thread missing deadlines; Chrome then outputs silence = "goes out entirely" until load drops).
- Changed:
  - js/audio.js: all categories (sfx, sub, big blasts, music, voice) meet in one mix bus -> transparent brickwall limiter (-3.5 dB, 1 ms) -> soft safety clip (knee 0.9) -> output. Lower bus gains for headroom (big bus 0.62 -> 0.42, sfx 0.62, sub 0.5). Global voice manager: every sound is a voice with priority x level; when over the cap (28, phones 18) or the live-source cap (96, phones 56) the weakest voice fades out in 30 ms (far monsters' steps first, UI/win/lose never). At most 4 sub-bass layers (2 from steps). Nodes are disconnected on end with a fallback timer. Ducking: SFX/music dip under big blasts (nukeBoom) and under voice lines. Clamps on filter frequency (below Nyquist), Q, gains, NaN positions; filter/osc frequency automation at control rate (cheaper). Fixed `cue()` passing an undefined variable to `play('siren', ...)`.
  - js/footfall.js: one shared looping rumble bed for all footsteps (lease-based loop) instead of a new rumble + 16-19 Hz tone per step; step sub thumps share the sub pool.
  - js/sndbank.js, js/vo.js: voice lines, radio hiss, svSting go to the voice bus (ducks SFX); menu music to the music bus.
  - js/blackbox.js: `__dmDiag()` snapshots now include audio state (voices, live sources, steals, drops, limiter reduction, clock lag).
  - tools/test/audio_stress.js (new, in run_all.sh): seeded 26 s offline chaos render + 25 s in-game chaos with a master tap; asserts no sample >= 1.0, no NaN, voices/sources in budget, nothing left alive after the calm, clock lag < 0.6 s.
  - Nuke files (js/nuke.js, js/nuke_sea.js) not touched; nothing needed there (game calls audio.nukeBoom, which now ducks).
- Before -> after (same scenarios):
  - In-game 40 s chaos: peak 2.170 -> 0.757; samples > 1.0: 69,342 -> 0; RMS -9 dB -> -12.8 dB; clock lag 1.29 s -> -0.03 s; max live sources 197 -> 139; max voices 36 -> 28; NaN 0 -> 0; main-thread audio ~13.6 -> ~14.6 ms/s.
  - Offline chaos 20 s: peak 1.414 (3,539 clipped) -> ~0.77 (0); render load 0.345 -> ~0.20; max live sources 114 -> 95.
  - Offline normal play: peak 1.173 (446 clipped) -> 0.757 (0); RMS -9.6 -> -11.6 dB; limiter reduction p50 0.5 dB / p95 2.3 dB.
  - audio_stress.js on OLD code: 7 FAIL (offline peak 1.414 clip 3539; in-game peak 1.916 clip 39,842). On new code: all PASS.
- Tests (all with H_ROOT = the worktree): smoke errs []; combat 23 PASS errs []; mobile ERRS []; audio_leak 13 PASS "RESULT all passed" errs []; audio_stress 14 PASS "RESULT all passed" errs []. Full `bash tools/test/run_all.sh` (H_PORT=8914): PASS smoke, combat, mobile, titans, world, duel, audio_leak, audio_stress, nuke, kaiju, kaiju_assets, seam, units, cheats, restart (15/15, exit 0, 11 min).
- Not verified: listening by ear (headless has no speakers); the player's Windows machine; real-time dropouts directly (headless Chromium has no AudioContext.renderCapacity or playoutStats, so overload was inferred from audio-clock lag); phones.
- Open problems / next steps: normal play is ~2 dB quieter in RMS (no more distortion; raise MIX_LV a little if it feels small); in extreme chaos the limiter works 4-6 dB (no clipping, check by ear for pumping); the sub limiter and glue compressor inside the sfx path still reduce ~5-6 dB (old character, left alone); the nuke charge "hush" silences sfx/sub/music ~3 s on purpose and may also read as "audio went out".

## 2026-12-17: atomic blast polish: cloud surfaces and timeline (owner's Claude session, helper)
- Who: owner with Claude Code (cloud), helper session
- Branch / commits: `h22/nuke` (from main 516b2ed): 7e54366, fbf7059 (+ this log entry). Not merged, not published.
- Goal (owner): "We need to get things closer to being AAA title. I think the atomic bomb is what to focus on next. shape-wise, it's pretty good. it just needs improved texture and behavior."
- Changed (js/nuke.js only; damage / knock-down / cooldown rules untouched):
  - One cloud shader for fireball, cap, roll collar, stem, skirt / base surge and the sea's column and dome: cauliflower billows (cellular + value noise on the vertices, desktop), carried by a flow field per part with the two-phase flow-map trick (cap and collar turn over as a vortex ring, dust is drawn up the stem, the base surge rolls outward); noise scaled to be isotropic in world space (no stretched streaks on the tall stem).
  - Colour by temperature (white-hot, yellow, orange, deep red, soot; the creases glow longest); smoke lit by the world's sun / sky / ground (shared uniforms copied each frame in Nukes.light()), the cloud's own shadow on its far side and in its creases, sunlight scattered through it, and a fake fire light under the cap (uFire: no THREE light). Desktop: per-pixel bump billows (screen-space derivatives). Soft ragged rims (none on the collar's top, which is tucked into the cap), soft foot on the ground / sea, the scene's FogExp2 applied by hand (no fog program variants).
  - Behaviour: the fireball balloons before the cap forms (cap fades in at 0.1-0.8 s), the stem fills from the ground up (uFill, 0.25-2.6 s), a land condensation ring (puff torus) flashes out round the column at 0.3 s and evaporates by ~4 s, the cap keeps spreading and flattening, cools and darkens, drifts with a per-blast wind (the stem leans after it, uShear), embers keep raining from the drifting cloud to 8 s (phones 6 s); from 40% of its life the cloud thins softly, rims and thin billows first, and is clear when the rig is freed: life 15 s desktop (was 14), 12 s phones (was 10).
  - Sea: base surge is a thin mist (max alpha 0.6, gone by 8.5 s; was a near-opaque white ring at ~5 s), Wilson dome subtler and soft at its limb, spray wall and shock ring dimmer, water dome no longer glows white.
  - Core flash and ground glows are soft-edged additive shaders (were hard-edged discs / spheres). ring2 (additive ring at the stem) dropped.
  - Meshes finer (desktop cap 5.8k tris, stem resampled into a smooth 64-row curve); phones about a third of that, cloud shader without FINE: vertex fbm, one noise octave per pixel, no bump.
- Cost: still a pool of 3 rigs (phones 2), every material in the rigs and compiled in warmGroup(); programs: cloud (FINE on desktop / plain on phones), shell, wall, soft glow (new), the additive basic. No per-frame allocations. Desktop rig ~33k tris when everything is visible (3 rigs ~100k); phone rig ~10k.
- Screenshots (contact sheets, near + far camera, t = 0.15, 0.5, 1, 2, 4, 7, 12, 20 s, land + sea, q=high + q=low): tools/test/out/nuke_sheets/ (git-ignored) before_*.png / after_*.png.
- Tests: nuke.js 18 PASS errs [] ("no shader program compiled by the blasts" [86,86]); Q=mobile nuke.js 18 PASS errs [] ([82,82], pool 2); smoke PASS errs []; mobile ERRS []; combat 23 PASS errs []. Full `bash tools/test/run_all.sh` on fbf7059: smoke, combat, mobile, titans, world, duel, audio_leak, nuke, kaiju, kaiju_assets, seam, units, cheats, restart: all PASS, exit 0.
- Not verified: real GPUs / phones (software GL only; the desktop pixel shader is heavier than before: ~64 noise hashes per cloud pixel); the flow motion only judged from stills and a 0.5 s frame sequence; space-tier blasts (sphere path) not shot; sunset mood not shot (night checked once); online duel look.
- Open problems: when more blasts overlap than the pool holds (beam clashes, story FISSION volleys) the oldest still vanishes at once (pre-existing); small sky-coloured notches can show between cap and collar from below; the land condensation ring is a stylised torus.

## 2026-12-18 — Round 22 merge: atomic blast polish + audio overload fix (owner's session)

- Goal: merge h22/audio and h22/nuke, test, publish to the beta.
- Merged h22/audio (0e99e71) and h22/nuke (9dbbd85) into main. Only conflict: docs/AI_LOG.md (kept both entries).
- Reviewed the blast before/after contact sheets (land/sea, high/low) by eye: clear improvement. Seen flaws: small sky-coloured gaps between cap and collar from below, angular shards in the stem while fading, the 0.15 s flash is still a hard white disc.
- Full `run_all.sh` on 9dbbd85: exit 0, 15/15 PASS (smoke, combat, mobile, titans, world, duel, audio_leak, audio_stress, nuke, kaiju, kaiju_assets, seam, units, cheats, restart).
- Beta: js/audio.js, footfall.js, sndbank.js, vo.js, blackbox.js (version 1797551389-ee01), then js/nuke.js (1797551457-f2a2). Main not yet promoted.
- Not verified: sound by ear, blast speed on real GPUs and phones (about 33k triangles per desktop rig, was about 4k), space-tier blasts, the motion as video.
- 2026-12-18 follow-up: promoted to main on the owner's approval. Published js/audio.js, footfall.js, sndbank.js, vo.js, blackbox.js, nuke.js to the main artifact (version 1797552062-1231, over 1797521789-fc17). Main-mode checks (H_BETA=0): smoke PASS errs [], nuke PASS errs [], audio_stress RESULT all passed errs [].

## 2026-12-18: Merge main into friend and preserve Abyssal
- Who: Caleb with Codex
- Branch / commits: `friend` merge `ce9571f` (parents `fe1cc67` and `28e7a2a`). Saved local branch `codex/friend-before-main-fe1cc67`. The smoke edits were already in `a2b63e5`. The existing local deletion of art/Abyssal-360.mp4 stayed unstaged.
- Goal: Merge main into friend and resolve conflicts without losing Caleb's changes.
- Changed (paths relative to the indicated directory, full 174-file list via `git diff --name-only fe1cc67 ce9571f`):
  - docs/AI_LOG.md retains both histories and records the merge. tools/test/run_all.sh runs both sets of tests.
  - js/game.js keeps the cosmic warm draw and render target cleanup, adds flash warmup, later-tier blasts and direct hits, and retains charged spray. js/kaijuModel.js integrates Abyssal's single rig, LOD, charge, recoil and cleanup with the shared model cache, default GLBs and new poses for the other species.
  - js/nuke.js and js/nuke_cloud.js share a bounded prewarmed pool and destruction budgets. Kept friend's six-mesh smoke on land for Abyssal and low quality, main's full effects for other land blasts and all sea/space blasts. Kept exact wave bounds and track already-hit entities per blast. tools/test/abyssal.js checks the new pool layout and terrain-relative height. tools/test/topple.js steps the shared budget via update().
  - Imported main's changes in AGENTS.md and index.html for project notes and controls. Under js/ (all .js), audio, audioloops, blackbox, coop, evac, feel, footfall, military, police, sndbank, util, vo include audio and session changes. combat_core, combat_world, entities, scale retain restart and tier cleanup. cheats, main, units, ui, story, story_deep, story_fission, story_late, story_marks include settings and story updates. cine, fort, kaijuAnim, kaijuAssets, kaijuCosmic, monster, story_cosmic, ui_menuart and ui_portrait bring in model, pose and presentation changes. nuke_rules, nuke_sea, reactions, tiers/space and world bring in atomic damage, flash and world effects.
  - kaiju/{assets.json,assets.main.json,game.json,runtime.js} and all 112 *_lo.glb and *_lo_*.webp files in kaiju/{deepmaw,ferrox,gormaul,skritch}/ bring in main's mobile assets and loading support. tools/test/{audio_leak,audio_stress,cheats,kaiju,kaiju_assets,nuke,restart_chunks,seam,units}.js bring in main's regression coverage.
- Tests:
  - `H_PORT=8989 H_METAL=1 node tools/test/abyssal.js` initially failed reuse.independent. Diagnostic run measured 3.999999999999999 for (4.04 + 4) - 4.04. Changed exact equality to a 1e-9 tolerance. Suite reran the test successfully (3513 vertices, 6 draws, all reuse and cleanup checks true).
  - `H_PORT=8976 H_METAL=1 bash tools/test/run_all.sh` exited 0, 19/19 PASS: smoke, combat (23 PASS), mobile, titans, world, cosmic_guards, cosmic, duel, abyssal, topple (6 PASS), audio_leak, audio_stress, nuke (18 PASS), kaiju, kaiju_assets, seam, units, cheats, restart.
  - `H_METAL=1 H_PORT=8989 KAIJU=1 node tools/test/cosmic.js` exited 0, solar and horizon each had 2 models, 0 first-frame shader links, diagnostics errors [] and stalls []. `H_PORT=8989 H_METAL=1 Q=low node tools/test/nuke.js` 18 PASS, errs [], programs 76 to 76.
  - Temporary headless checks under ignored tools/test/out/ with H_METAL=1 H_PORT=8989: merge-mixed.cjs exited 0 (8 true, errs [] for two rigs, both land effects, water, prewarm, simultaneous effects, reuse and cleanup). merge-space.cjs exited 0 (7 true each for tiers 4 and 5, errs [] for both, Abyssal with space shell and no land cloud).
  - `node --input-type=module --check` for all 55 changed JS files, `bash -n tools/test/run_all.sh` and `git diff --cached --check` all exited 0. Both parent logs preserved verbatim. No unmerged entries. Both parents passed `git merge-base --is-ancestor`. Pushed ce9571f to origin/friend.
- Not verified: Live artifacts, physical phones, audio by ear and visual parity of the two blast styles. Existing animation routines were retained, no new animation authored.
- Open problems / next steps: None blocking the merge. The existing beta upload map still lacks the Abyssal GLB URL for hosts that cannot serve local GLBs.

## 2026-12-18: Abyssal raises his head at peak charge
- Who: Caleb with Codex
- Branch / commits: `friend`, `e8787a6` (pose and test), followed by this log-only commit.
- Goal: Use IMG_1694.png as the peak charge pose before atomic breath.
- Changed:
  - `js/abyssalRig.js` sinks the hips, tilts the chest, lifts the neck, opens the jaw earlier and blends the tail into an S. The arms compensate for the shoulder arc to keep claws planted. The spine charge follows the tilt, with the glow held deeper in the mouth. Uses remaining charge time for the downswing to leave the aim, recoil and step recovery intact.
  - `tools/test/abyssal.js` checks chest, hips, mouth, jaw, both bends of the tail and paw drift through the arch, plus release after interruption. `docs/AI_LOG.md` appends this entry. Local previews under ignored tools/test/out/ are Abyssal-Peak-Charge.mp4 and Abyssal-Peak.png.
- Tests:
  - `node --input-type=module --check` via stdin on both JS files, `node --check tools/test/abyssal.js`, `git diff --check` and `git diff --cached --check` passed.
  - `H_PORT=8979 H_METAL=1 node tools/test/abyssal.js` first failed the new peak check (jaw 0.70877 rad). Advanced opening to coincide with neck lift. Rerun exited 0, PASS, errors []. Jaw 0.90902 rad, chest -0.32 rad, hips 0.76360, mouth height 1.78798 at peak and 1.19611 before discharge. Maximum paw drift 1.402e-9 model units, alignment 1, one recovery step per paw.
  - Temporary Chromium checks in /private/tmp/peakTrace.cjs on port 8978 at 30/60/120 Hz (level 1, 3.4 s) and 90 Hz (level 3, 2.8 s), seed 7, R 1.8. All four final runs errs []. All passed hip height, mouth drop and S curve assertions at 81% charge. Maximum paw drift over the final 44% of the charge below 0.000005 model units. Minimum sampled tail mesh Y 0.31959. An earlier analysis raced the 120 Hz output, repeated successfully.
  - Temporary /private/tmp/peak.cjs and peakClip.cjs pose and motion captures returned errs []. Reviewed with Video Understanding and replaced a take with a pole crossing the foreground. Final side view at 1.7 fps over 6.6 s, 13 fps at 2.06–2.85 s, 24 fps at 2.85–3.51 s, 30 fps at 3.31–3.61 s and 10 fps at 4.5–5.69 s. Local port 8012 served the revised rig.
  - `H_PORT=8968 H_METAL=1 bash tools/test/run_all.sh` exited 0, 19/19 PASS: smoke, combat (23 PASS), mobile, titans, world, cosmic_guards, cosmic, duel, abyssal, topple (6 PASS), audio_leak, audio_stress, nuke (18 PASS), kaiju, kaiju_assets, seam, units, cheats, restart. The jaw timing changed while the early groups were running, before abyssal. Reran smoke through duel on the final code: in tools/test, `(head -n 14 run_all.sh; echo 'exit "$fail"') | H_PORT=8975 H_METAL=1 bash -s` exited 0, 8/8 PASS. Two earlier attempts to run this subset failed in the shell (unset exit status, then wrong directory with seven module lookup failures). Moved those scratch logs to /private/tmp.
- Not verified: Hosted beta, physical phones, audio by ear, every terrain or online play. Silent preview uses a custom side camera, accelerated ability unlock and a flat street. The fixed-length rig gives a more compact tail loop than the illustration.
- Open problems / next steps: No known blocker for this pose. Existing deletion of art/Abyssal-360.mp4 left unstaged.

## 2026-12-18: Neck leads the head during both halves of atomic breath
- Who: Caleb with Codex
- Branch / commits: `friend`, `1e8a221` (rig and regression test), followed by this log-only commit.
- Goal: Make the neck appear to pull the head around on both the charge and the release.
- Changed:
  - `js/abyssalRig.js` separates neck and head timing, counters inherited chest and neck pitch at the skull and carries the jaw and throat glow with it. The delayed rotation settles by the peak and before the beam. Cancelled attacks ease out independently.
  - `tools/test/abyssal.js` measures world pitch in both directions and checks for convergence at peak, before discharge and on interruption. `docs/AI_LOG.md` appends this record.
- Tests:
  - `node --input-type=module --check` via stdin on both JS files, `node --check tools/test/abyssal.js`, `git diff --check` and `git diff --cached --check` passed.
  - `H_PORT=8979 H_METAL=1 node tools/test/abyssal.js` exited 0, PASS, errors []. Neck minus head pitch at the two samples was +0.39584 and -0.33841 rad. Alignment 1, planted paw drift 1.402e-9 model units, lifts [1,1,1,1]. Negative control `H_PORT=8979 H_METAL=1 node /private/tmp/neckOldTest.cjs` served the 518fb49 rig via Playwright. Exited 1 as expected at “neck leads the skull up and then pulls it down into aim” with differences -0.00365 and -0.01100 rad.
  - `H_PORT=8978 FPS=<rate> R=1.8 X=40 Z=32.36 MOOD=sunset node /private/tmp/neckLead.cjs` exited 0 with errors [] at 30/60/90/120 Hz (levels 3/1/3/2). Skull crossed 30 degrees 233/283/233/258 ms after neck on ascent and 133/117/111/108 ms later on descent. Final pitch difference 0.63 degrees before discharge in each case. Port 8012 served the new rig.
  - /private/tmp/peakClip.cjs and neckSweep.cjs captures returned errs []. Reframed the close-up to keep the snout and crest visible and avoid a traffic signal behind the jaws. Reviewed with Video Understanding. Normal speed at 1.7 fps over 6.6 s, 12 fps at 1.36–2.75 s and 30 fps at 2.86–3.47 s. Matched 60 Hz side views of the old and new rigs at half speed, 2 fps over 5.33 s then 10 fps at 1.07–2.33 s and 18 fps at 3.52–4.48 s. Silent local previews under ignored tools/test/out/ are Abyssal-Neck-Lead.mp4 and Abyssal-Neck-Comparison.mp4.
  - `H_PORT=8968 H_METAL=1 bash tools/test/run_all.sh` exited 0. 19/19 PASS: smoke, combat (23 PASS), mobile, titans, world, cosmic_guards, cosmic, duel, abyssal, topple (6 PASS), audio_leak, audio_stress, nuke (18 PASS), kaiju, kaiju_assets, seam, units, cheats, restart.
- Not verified: Hosted beta, physical phones, audio by ear or online play. Videos use a custom camera and a flat street.
- Open problems / next steps: No known blocker for this change. The earlier deletion of art/Abyssal-360.mp4 remains unstaged.

## 2026-12-18: Abyssal's snout lags the neck in both directions
- Who: Caleb with Codex
- Branch / commits: `friend`, `c280a86` (rig, model and tests), followed by this log-only commit.
- Goal: Continue the interrupted Blender chat. Attach the side spikes to a bending neck. Let the muzzle droop as the back of the head rises and tip up as the neck pulls down before the blast.
- Changed:
  - `tools/art/abyssal.py` adds the upper neck joint and positions the side spikes and scutes behind the eyes. Uses the original bounds for consistent weights and corrects normals after narrowing the plates. Rebuilt `kaiju/abyssal/abyssal.glb` from the unchanged sculpt.
  - `js/abyssalRig.js` splits the neck rotation over two joints, adds opposite skull tilts during charge and release, and eases the tilt out on interruption.
  - `tools/test/abyssal.js` measures skull height and world pitch for both neck joints and the head. Checks the dip, lift, bend, reverse tilt and convergence at the upper joint. `docs/AI_LOG.md` appends this entry.
- Tests:
  - Blender 4.5.17 crashed during sandbox startup. Outside the sandbox, `/Applications/Blender.app/Contents/MacOS/Blender --background --factory-startup --disable-autoexec art/Abyssal.blend --python-exit-code 1 --python tools/art/abyssal.py` exited 0. Temporary /private/tmp/verifyNeckWeights.py initially failed equal LOD weights because bounds reflected decimation. Cached bounds before adding modifiers. Re-export and verification exited 0, GLB matched byte for byte, 22/22/0 side pieces with rigid neck-only weights matching across the two detailed meshes. Triangle counts 52092/16534/3714.
  - Both changed JS files passed `node --input-type=module --check` via stdin. `node --check tools/test/abyssal.js`, Python ast.parse on the exporter, `git diff --check` and `git diff --cached --check` exited 0.
  - Local test listen blocked in sandbox (EPERM). `H_PORT=8979 H_METAL=1 node tools/test/abyssal.js` initially failed peak alignment against the neck base. Updated to the joint at the skull and separately tested the bend. Final exit 0, PASS, errors [], beam alignment 1, paw drift 1.402e-9 model units, lifts [1,1,1,1]. Negative controls `OMIT=dip` and `OMIT=reverse` with H_PORT=8978 H_METAL=1 node /private/tmp/omitTilt.cjs each exited 1 as expected on the corresponding new assertion.
  - Temporary headless checks with H_PORT=8978 R=1.8 X=40 Z=32.36 MOOD=sunset. /private/tmp/droopTrace.cjs (first pass) and /private/tmp/twoWayTrace.cjs (final) each exited 0, errors [] at FPS=30/60/90/120 (levels 3/1/3/2). Final dip 8.59 degrees, skull reached 64.13–64.22 degrees while neck fell to 43.69–45.35. Neck crossed 30 degrees 233–283 ms before the skull going up and 108–133 ms before it coming down. Pre-fire difference 0.63 degrees. /private/tmp/dipCancel.cjs at 60 Hz exited 0, errors [], no beam on either interrupt, head settled to -0.56 and -0.67 degrees. Local port 8012 served byte-identical final JS and GLB (curl and cmp outside sandbox).
  - /private/tmp/droopTight.cjs and peakClip.cjs captures had errs []. Reframed to avoid a foreground pole. Reviewed initial and final in-game clips with Video Understanding. Final half-speed close-up sampled at 1.8 fps over 6.2 s, 8 fps at 1.38–2.80 s and 24 fps at 4.35–5.79 s. Normal speed sampled at 1.65 fps over 6.9 s, 9 fps on lift, 24–30 fps on release and 8 fps in recovery. Silent previews in ignored tools/test/out/ are Abyssal-Head-Dip-Close.mp4 and Abyssal-Head-Dip.mp4.
  - `H_PORT=8968 H_METAL=1 bash tools/test/run_all.sh` exited 0 twice, once for the initial dip (before the final edits during the later groups), then again from the start for the final rig and GLB. Both 19/19 PASS: smoke, combat (23 PASS), mobile, titans, world, cosmic_guards, cosmic, duel, abyssal, topple, audio_leak, audio_stress, nuke, kaiju, kaiju_assets, seam, units, cheats, restart. Pushed c280a86 to origin/friend.
- Not verified: Hosted artifacts, physical phones, online play or audio by ear. Replays used custom cameras on a flat city street.
- Open problems / next steps: No known blocker. Existing deletion of art/Abyssal-360.mp4 left unstaged.

## 2026-12-18: Fire on alignment and fade before the neck drops
- Who: Caleb with Codex
- Branch / commits: `friend`, `b8a68e3` (release timing and test), followed by this log-only commit.
- Goal: Fire Abyssal’s laser the instant the body lines up. Dim the lights just before the neck starts down.
- Changed:
  - `js/abyssalRig.js` times the plates, throat and luminous material to the downswing, independent of the audio hush. The throat reaches full glow earlier. The fade runs from 690 to 570 ms before firing. The neck starts down at 550 ms, with the chest and head completing their arcs on the beam frame.
  - `js/monster.js` ignores timer residue up to 1e-9 seconds for the shared charge countdown. The rig with its own beam starts recoil on the tick after launch so the aligned pose is visible at discharge.
  - `tools/test/abyssal.js` samples the peak, fade, neck lead, last pre-fire frame and first beam frame. `docs/AI_LOG.md` appends this record.
- Tests:
  - `node --input-type=module --check` via stdin on all three JS files, `node --check tools/test/abyssal.js`, `git diff --check` and `git diff --cached --check` exited 0.
  - `H_PORT=8979 H_METAL=1 node tools/test/abyssal.js` exited 0, PASS, errors []. Tightened the launch check to measure neck pitch before recoil and reran in the suite. Pulse power 1 then 0.035 before descent, 1.5 on launch. Launch chest 0, neck 0.144 rad, beam alignment 1, paw drift 1.402e-9, lifts [1,1,1,1].
  - Negative controls via `OLD=clock` and `OLD=rig` with H_PORT=8978 H_METAL=1 node /private/tmp/laserControl.cjs each exited 1 as expected at the launch and peak glow checks respectively. OLD=rig with laserFadeControl.cjs isolated a late fade and exited 1 at “plates dim while the neck is still raised”.
  - `H_PORT=8978 FPS=<rate> R=1.8 X=40 Z=32.36 MOOD=sunset node /private/tmp/laserTrace.cjs` exited 0 with errors [] at 30/60/90/120/47 Hz, levels 3/1/3/2/1. First beam, sound trigger and aligned pose on steps 84/204/252/372/160, recoil on next step, beam dot product >=0.9999999999999999. Local beta on 8012 served byte-identical monster.js and abyssalRig.js (curl and cmp).
  - /private/tmp/laserTight.cjs and peakClip.cjs headless captures had errs []. Reviewed with Video Understanding at 2 fps over the whole 5.4 s third-speed close-up and 20 fps at 1.45–2.05 and 3.22–3.82 s. Full-body 6.9 s replay at 1.65 fps then 30 fps at 3.29–4.38 s and 7 fps at 5.2–6.65 s. Silent previews under ignored tools/test/out/ are Abyssal-Laser-Release.mp4 and Abyssal-Laser-Release-Close.mp4.
  - `H_PORT=8968 H_METAL=1 bash tools/test/run_all.sh` exited 0, 19/19 PASS: smoke, combat (23 PASS), mobile, titans, world, cosmic_guards, cosmic, duel, abyssal, topple, audio_leak, audio_stress, nuke, kaiju, kaiju_assets, seam, units, cheats, restart. Pushed b8a68e3 to origin/friend.
- Not verified: Audio by ear, physical phones, hosted artifacts, online play or every target angle. Previews used a custom camera on a flat street.
- Open problems / next steps: No known blocker. Existing deletion of art/Abyssal-360.mp4 left unstaged.

## 2026-12-19: Compare new Abyssal sculpts and prepare a separate textured quad body
- Who: Caleb Telander with Codex
- Branch / commits: friend, d10b36d 2e87acb 5210f57 404b766 b2ced4a ab273d8 1293d4a f45f9a8 c99f3cf fae8d83 3fc1125 60aeed4 39ade54, followed by this log commit.
- Goal: Try a fresh reconstruction and a coarse-to-fine workflow on the two supplied illustrations. Compare the anatomy against the existing Blender baseline, try multiple views, texture the strongest result and test retopology and baking. Preserve existing assets and use only free resources.
- Changed:
  - `tools/art/study/measure.py` measures connectivity, separated feet and symmetry. `shell.cpp` makes a separate narrow-band repair of the first decode.
  - `tools/art/study/render.py` reuses the original Blender studio, saves separate scenes and renders fixed clay and material views. `compare.py`, `gallery.html` and `capture.cjs` score silhouettes, build offline comparisons and verify navigation and responsive layout.
  - `tools/art/study/weights.py` verifies the local downloads. `generate.py`, `guidance.py` and `check_guidance.py` run the local geometry stages, save fields and test six-view and frequency guidance.
  - `tools/art/study/fit.py` fits four bounded proportions and transfers them between resolutions. `eyes.py` places three editable eye inserts per side from the two face cameras.
  - `tools/art/study/quads.py` makes a working proxy and bakes high-resolution normals. `transfer.py` and `accents.py` transfer the learned textures and add the reference lights. `check_bake.py` checks and extracts the GLB maps.
  - `art/Abyssal-study/.gitignore` keeps the private local bundle out of Git. `art/Abyssal-study/README.md` gives the findings, file links, limitations, prices and sources. `art/Abyssal-study/REPRODUCE.md` records revisions, environment and commands. `docs/AI_LOG.md` appends this record.
  - Local only under `art/Abyssal-study/local/` are inputs and nine studio angles, cache, config, manifest.json, download-options.json, requirements.txt, runtime and licenses, logs, verify.py, HTML/JSON comparisons and JPEG sheets. The results folder holds base512, shell, baseRefined, clay512, coarse, cascade/512 and /1024, multi, detail, fitted variants, sculpt1024 and sculpt1536, rigStudy, rigSoft, rigMid, quad1536, paint and paintHQ, intermediate transfer tests, display, finish and presentation. Use `presentation/studio.blend` and `finish/model.glb` for the colored version, `sculpt1536/studio.blend` for clay and `fitted1536/model.glb` for the bare sculpt. The older folder named final is a rejected bake.
  - Ignored `tools/test/out/abyssal-lab/` holds scratch outputs and failures. Temporary source, native builds, probes and isolated dependencies under `/private/tmp/dm-*`. No game, source art or baseline scene changes. Existing deletion of `art/Abyssal-360.mp4` left untouched.
- Tests: Exact production commands and flags in `art/Abyssal-study/REPRODUCE.md`. Measured outcomes below. Open / over counts refer to edges with one / more than two faces after merging exact duplicate positions.
  - Local M2 Max, 32 GB shared. The initial downloads stalled. Resumed the public files in parts. `weights.py` in the final location printed “PASS 17 weight files and matching configuration”, 32,174,925,589 bytes. Offline imports passed. No paid resources, keys or browser login used.
  - Approved hosted tests sent only the supplied PNGs. The authors’ geometry demo returned 361,832 triangles. The townbox seed 7 job reported 998,390 but the download disconnected and returned HTTP 403 on retry. Excluded it. Microsoft rejected the 360 s GPU reservation and suvadityamuk reported 135 s requested with 116 s left. An initial community upload was blocked by approval review, then approved by Caleb for the named files and services. No mesh was uploaded. All selected stages ran locally.
  - Native Metal CLI, seed 2026, 512 resolution, 12 steps, color -> 282,951 vertices and 580,724 triangles in 216.8 s, 17,021 / 28,881. The repaired shell gave 1,055,896 triangles, 0 / 302. Clay refinement of the raw input at 512 -> 542,316 triangles in 70.5 s, 0 / 0.
  - `generate.py`, same seed, 50 steps, CFG 5, 4,096 latents -> 377,768 triangles in 690.0 s, 0 / 4. Unsmoothed coarse input plus clay, 15 steps, CFG 4, 512→1024 -> 420,558 and 1,744,130 triangles in 53.5 and 290.0 s, 0 / 0 and 0 / 89. Six-image 512 -> 393,098 triangles in 175.0 s, 0 / 0. Both 512 trials used 3,112 patches. Mirrored p95 distance fell from 0.0373% to 0.0286% of length but the teeth and toes softened. Single-stage 1536 at 16 steps, frequency scales 4 and 9, 29,825 of 150,000 patches -> 3,606,810 triangles in 845.3 s, 0 / 92. All primary runs had four separate foot clusters at both height thresholds.
  - `check_guidance.py` exited 0 with 4 PASS covering six frames and 512 voxel round trips per frame, normalized weights, frequency split and border error 3.8146973e-06, five auxiliary images plus primary RGBA and constant-residual sampling. `fit.py` preserved face index arrays on the 377,768 and 420,558 triangle checks. The 1536 outline score rose from 53.6% to 73.4% after fitting. The repaired baseline scored 75.1% with much less facial detail. Six eye inserts brought the selected sculpt to 3,610,698 triangles. Visually checked both brows, hind legs, crest, claws, tail and torso in the studio renders.
  - Blender 4.5.17 LTS background startup initially exited 139 in the sandbox. Reran outside it. Three initial QuadriFlow attempts returned CANCELLED. Using a scaled disposable proxy resolved the short-edge check. The 1024 trials yielded 15,954, 35,660 and 25,849 quads with 0 / 0, 25 / 3 and 0 / 0. Stopped the sharp trial after ten minutes without output, exit 143. `quads.py --voxel 384 --faces 26000 --tight` on fitted 1536 -> 19,547 quads, 1,184 poles, one UV set, 0 / 0, 2K tangent bake FINISHED.
  - Two texture trials, 512 and 1024 on 4K atlases -> 109,944 triangles each in 113.3 and 190.6 s. Selected the 1024 source, deeper transfer cage and separate cyan accents. `check_bake.py --color` and `measure.py` on finish -> 42,982 triangles, 7 components, 0 / 0, length ratio 0.99955, 4096² color and metallic/roughness plus 2048² normal and emission. Blender `verify.py` printed “PASS all three studio files” on presentation, sculpt1536 and display. Each reopened with six eyes, camera and five lights. Presentation retained all 19,547 body quads and four packed images.
  - `compare.py` passed matched camera and full-frame checks. Headless Chromium required an outside-sandbox retry. `node tools/art/study/capture.cjs` exited 0 for 16 geometry, 8 highlight, 6 material and 6 topology subjects, each with 9 views, pair selector and 390px width. Final checks passed for 13 Python scripts (ast.parse), node --check, 14 local document links, 7 zsh blocks (syntax), 25 distinct model links, all four sets of nine render files per subject and git diff --check.
- Not verified: Independent photos of the hidden sides, exact parity with Windows/CUDA, fresh-machine install, hosted data retention, mesh self-intersections, rig deformation, mouth motion, phone or in-game performance. No changes under js/ and no game suite run.
- Open problems / next steps: The 1536 sculpt has four tiny fragments and 92 over-connected edges. The axe crest is split, tail curvature differs, the mouth is shut and the tooth recesses are dark. The extra views came from the existing open-jaw sculpt. The silhouette fit used the evaluation view. Keep the editable quad export separate until joint loops, jaw separation, weights and bend tests are complete. The local assets and 32.17 GB cache are outside Git.

## 2026-12-19: Abyssal surface detail, open jaw and two portraits
- Who: Caleb with Codex
- Branch / commits: `friend`, `f7fccc1`, `ed7f2fc`, `5726103`, `7c1acbf`, `38d7599`. This log entry follows the work.
- Goal: Bring the chosen textured study closer to Caleb's detailed Blender sculpt. Recreate Stalk and Roar without enlarging the head, legs or torso. Extend the tail as needed. Seat the teeth inside the mouth and keep the jaw open.
- Changed:
  - `tools/art/study/surface.py` projects sculpt relief, uses scale contrast and mineral shaders, and builds the alternate narrow bite. `tools/art/study/pose.py` splits and caps the original jaw, fits the earlier sculpt's mouth parts and solves the poses with fixed segment lengths.
  - `tools/art/study/dusk.py` renders an alternate transparent Stalk scene with quieter lights. `tools/art/study/portraits.html` provides local comparison, zoom controls, images and Blender links.
  - `tools/test/abyssal_portraits.py` renders the matched baseline and checks saved geometry, attachment, texture packing, eye fit, skeleton lengths and silhouettes. `tools/test/abyssal_viewer.cjs` tests the viewer. `art/Abyssal-study/POSES.md` and `art/Abyssal-study/README.md` link the results, explain limitations and give the commands. `docs/AI_LOG.md` records the session.
  - Ignored `art/Abyssal-study/local/portraits/` contains `index.html`, `before.png`, `Final/Open/{Study.blend,Study.png,face.png,transparent.png}`, `Final/Stalk/{Stalk.blend,Stalk.png,joints.json,Dusk.blend,Dusk.png}`, `Final/Roar/{Roar.blend,Roar.png,joints.json}` and `Detail/{Study.blend,Study.png,face.png,transparent.png}`. The earlier `Neutral`, `Stalk` and `Roar` folders predate the tooth adjustment. Ignored `tools/test/out/abyssal-poses/` holds inspection scripts, mesh samples, drafts, multi-angle proofs and logs. `tools/test/out/portraits/` holds browser screenshots. The original scenes and game assets were left alone. The pre-existing deleted `art/Abyssal-360.mp4` was left unstaged.
- Tests:
  - Blender 4.5.17 background runs used factory startup and disabled auto-execution outside the sandbox after a sandboxed Metal exit 139. Early portrait proofs changed skull width by up to 12%, had a stretched toe and allowed limb scaling. Discarded those transforms. The unposed input had 58 non-neighbor face intersections. An initial projection failed the residual-fold check. A level-one jaw proof failed the bounds check by 0.006294 units. Added localized relaxation, projection attenuation and fixed extrema. Two tail lamp assemblies initially floated. Seated sockets by casting against the tail. One scratch tooth update failed with an undefined helper. Corrected its import and reran. The first recessed bite had 4 intersections. The next front and side proofs had 0 and no upper/lower tooth collisions.
  - Blender `surface.py` with levels 3, 2880 width and 24 samples exited 0. `pose.py Open` with levels 3, 120 percent and 24 samples exited 0. Stalk and Roar at levels 3, 100 percent and 24 samples exited 0. Reused their high bodies for the final inward tooth and collar translation, also in the consolidated pose builder. Both adjusted renders exited 0. `dusk.py` at 2048 wide and 20 samples exited 0. Inspected the head, feet, lighting, tail and alternate angles. No paid services or uploads.
  - Blender `--python tools/test/abyssal_portraits.py -- art/Abyssal-study/local/portraits --baseline` exited 0. Same command without `--baseline` printed PASS, exit 0. Open, Stalk and Roar each had 1,224,832 body polygons and 39,680 chin polygons. The narrow bite had 1,251,008 body quads and 42 seated crowns. Each tested body and chin had 0 edge defects and 0 non-neighbor face intersections. All four primary scenes had six eyes and four packed maps. Connected inserts were 102/102 Open, 10/10 narrow, 113/113 Stalk and 210/210 Roar. Both standing bodies measured [21.311998, 7.784455, 8.391711]. Rigid eye fit max error was 0.00000054 or less. Each pose had four floor minima [0,0,0,0]. Max length error over 11 links was 1.3e-7 Stalk and 8e-8 Roar. Dusk and Stalk body coordinates matched exactly. Mask intersection over union was 0.989079 narrow, 0.967002 open, 0.989367 open in the left 75% of frame.
  - Chromium startup failed with Mach port permission denied inside the sandbox. Outside it, `node tools/test/abyssal_viewer.cjs --screenshots` printed “7 views, 5 regions, arrow key, file and image links PASS” for both 1440x940 and 390x844. Ruff reported “4 files already formatted” and “All checks passed!”. Node syntax checks on the viewer script and its test, `zsh -n` on the rebuild example, 17/17 local guide links and `git diff --check b860205..HEAD` passed.
- Not verified: Full rebuild from a clean checkout, animation, skinning, export, phone hardware and gameplay performance. No changes under `js/`, so the game suite was not run. Joint lengths do not imply a rigid skin at bends. Interlocking components intentionally meet inside the mouth. The individual shell checks do not test every assembled part for penetration during motion.
- Open problems / next steps: These are static high-density portraits. Keep the low-density original for retopology and rigging, then test jaw motion, throat weights, tail twist and planted feet before using it in the game.

## 2026-12-19: Abyssal stands, braces and roars
- Who: Caleb with Codex
- Branch / commits: `friend`, `bd3d1dd`, `374e150`. This log entry follows the work.
- Goal: Rig the detailed character and show him transition from standing into the roar without changing proportions.
- Changed:
  - `tools/art/study/motion.py` creates the 45-bone armature, weights the existing high-resolution standing portrait and keys the legs, body, jaw, tongue, 28-link tail, camera and lights. It uses the saved roar joint positions with the standing tail length. `tools/art/study/abyssal_bones.py` draws the animated links in a separate fixed-camera render. `tools/test/abyssal_motion.py` checks the evaluated Blender file.
  - `tools/art/study/motion.html` and `tools/test/abyssal_player.cjs` add and check the offline player. `art/Abyssal-study/MOTION.md` describes editing, timing, rebuilds, tests and limits. `art/Abyssal-study/README.md` links to the animation. `docs/AI_LOG.md` appends this record.
  - Ignored `art/Abyssal-study/local/motion/` holds `Abyssal.blend`, `Stand-to-roar.mp4`, `Rig.mp4` and `index.html`. Ignored `tools/test/out/abyssal-motion/` holds benchmarks, scratch scripts, logs, proof poses, v2 and v3 rigs, the 12 fps draft, measurement probes, rebuilt scene, two PNG sequences and local player tests. The preliminary player fixture used a padded preview. Original portraits, game code and game assets untouched. Left the unrelated pre-existing deletion of `art/Abyssal-360.mp4` unstaged.
- Tests:
  - Blender 4.5.17 LTS, factory startup, scripts disabled, headless Metal outside the sandbox. Initial render benchmark needed the BLENDER_EEVEE_NEXT enum. The first step schedule failed the support check with two briefly airborne feet. Retimed the four contact intervals, revised tail curl and camera, made Skull the parent of Jaw and added floor occlusion. Saved the v3 scene and verified the local copy with cmp. Rebuilt from `motion.py` using the open standing portrait, roar joint file and tongue reference. Exit 0.
  - `tools/test/abyssal_motion.py` on the delivered and rebuilt files both exited 0, “PASS 128 frames / 45 bones / 8 planted intervals / 6 eyes / 38 teeth and tusks / skin”. Both reported zero scale error and zero non-root pose translations. Max link length error 1.430511474609375e-06, summed tail length error 5.751848220825195e-06, planted displacement 4.396246822579997e-06, skull surface error 4.979556097264069e-06, leg target error 9.340654513520903e-07, axial target error 1.2810288217578742e-06. Max one foot in swing. Peak movement 12.770167083063601 degrees per frame. Gape 37.91357944792099° to 80.48778779001127°, final 78.99999158876949°. No opposing tooth intersections. Four packed image maps.
  - `abyssal_bones.py` also re-rendered frames 1, 65 and 128 on the fresh build, exit 0.
  - Blender background animation and fixed-camera overlay render both exited 0. Verified 128 consecutively numbered PNGs per sequence, 1600×900 textured and 1280×720 rig. FFmpeg H.264 encoding and full error-checked decoding both exited 0. Video Understanding confirmed each final clip is 5.333333333333333 seconds, 24 fps, silent. Reviewed the 12 fps draft and both final videos over their full duration with denser checks of the footfalls, hind step and jaw lift. The textured 3.46–3.99 s window was sampled at 24 fps. No visible foot slide, pop in the head lift or framing cutoffs in the inspected views.
  - Headless Chrome `node tools/test/abyssal_player.cjs --screenshots` exited 0 on both the preview fixture and final files. “both clips, 7 markers, frame stepping, view switch, half speed and links PASS” at 1440x940 and 390x844. Node syntax checks for the player and test, zsh syntax on the rebuild block, 7/7 local guide links, player copy comparison and `git diff --check d3994e5..374e150` passed. Ruff reported “All checks passed!” and “3 files already formatted”.
- Not verified: Full self-intersection sweep of the skin and soft tissue, motion outside this action, game integration, physical phones and clean-machine setup. No changes under `js/`, so the game suite was not run.
- Open problems / next steps: The studio floor cuts into the lowest claw tips by up to 0.0261 units, as in the source. The shorter standing tail keeps its narrow section and curls more tightly than the extended portrait tail. This is an editable, baked rotation rig on the high-density sculpt. New choreography can be keyed by hand or rebuilt from landmarks. Live IK handles and a low-poly game export remain separate work. Local binary assets stay outside Git.

## 2026-12-19: Compare the earlier Blender sculpt and the new rig
- Who: Caleb with Codex
- Branch / commits: `friend`, `240427d`. This record follows the comparison commit.
- Goal: Show how the Blender model Caleb made in the other chat differs from the new one.
- Changed:
  - `tools/art/study/versions.py` renders six matching views in color and neutral clay. Uses the earlier `art/Abyssal.blend` and `art/Abyssal-Roar.blend` with frames 1 and 128 of the rigged scene. It keeps native scale, uses a common set of five area lights, excludes the separate mouth lights and records measured bounds, jaw reach, camera and lighting. No scene files saved.
  - `tools/art/study/versions.html` supplies the local comparison and slider. `tools/test/abyssal_versions.cjs` checks paired renders and controls and captures labeled comparison sheets. `art/Abyssal-study/README.md` links them and gives the rebuild commands. `docs/AI_LOG.md` appends this record.
  - Ignored `art/Abyssal-study/local/comparison/` contains index.html, measurements.json, 24 PNG views and Abyssal.png, Heads.png and Clay.png. Ignored `tools/test/out/abyssal-comparison/` holds inspection scripts, logs, preview renders, first pass and viewer screenshots. Left the unrelated pre-existing deletion of `art/Abyssal-360.mp4` unstaged.
- Tests:
  - Blender 4.5.17 background, factory startup, auto-execution disabled. Four-sample preview reported “PASS 12 matched pairs”. First full pass flagged shadow buffer limits for the front views. Raised the pool to 1024 MB and reran `tools/art/study/versions.py -- art/Abyssal-study/local/comparison` at 36 samples. Exit 0, “PASS 12 matched pairs”, 24 renders and zero errors or warnings. Verified matching cameras across color and clay. Reviewed the labeled sheets, desktop and mobile preview and the different angles.
  - Original and rig standing lengths 21.3117244 and 21.3119993. Foot spans below Z 0.30 were 9.1964315 and 7.7844543. Forward X distance from each jaw pivot to its foremost point was 2.3207245 and 1.9700003. These are projected distances in the standing poses, not total skull lengths.
  - `node tools/test/abyssal_versions.cjs --screenshots --sheets` exited 0. “PASS 12 matched pairs, 24 image sizes, views, divider, width and links” at 1440x960 and 390x844. Saved three comparison sheets. Node syntax for the viewer and test, local viewer copy comparison, zsh syntax on the new commands, Ruff check and format check (1 file), and `git diff --check 179f467..240427d` passed.
- Not verified: Identical articulation across the different sculpts, full skull volume, physical phone hardware or a clean machine. No changes under `js/` and no game suite run.
- Open problems / next steps: None for the requested comparison. The earlier roar uses an extended tail and wider stance, so differences in that view include pose choices.

## 2026-12-21: Mac Unity update through Round 27
- Who: Caleb Telander with Codex
- Branch / commits: `friend` at `c01258c` plus this log-only commit. Compared `origin/main` from `3ad2e26` through `541a229` and then `3c5dfbe` (127 commits total). The separate local Unity folder has no Git history.
- Goal: Bring the Unity version up to date with Josh’s recent features.
- Changed:
  - Only `docs/AI_LOG.md` in this repository. No browser code or assets changed. Left the existing deletion of `art/Abyssal-360.mp4` unstaged. All files below refer to the private local Unity project and stay out of this repository.
  - In `Project/Assets/Scripts`, Title.cs, Interface.cs, MatchMenu.cs, Rooms.cs and Deepmaw.cs handle the underwater title, menus, controls and resets. Frenzy.cs, Feast.cs, MatchRules.cs, Abilities.cs and AtomicRules.cs handle timed feeding, local records and offline beta tools.
  - Diving.cs, CoastWorld.cs, CoastTerrain.cs, HomeIsland.cs, Habitat.cs, Seascape.cs, WaterMotion.cs, Locomotion.cs, CreatureRig.cs, FerroxSwim.cs and TideFX.cs cover depth, concealment, rivals, sea life, underwater terrain, camera, species motion, FERROX armor and jets, breach and landing. SeaMix.cs, MawSound.cs, OriginalSound.cs, TideLink.cs and AtomicBlast.cs cover combat and rescue audio, mix limiting, remote state and blast effects.
  - In `Project/Assets/Resources`, Lure.png and AirRaid.mp3 use supplied artwork and sound. Updated Atmosphere.shader, Pacific.shader, AtomicCloud.shader, Coast/CoastSurface.shader and Creatures/CreatureSurface.shader for water, depth and blast lighting. Unity generated metadata for seven new scripts and two resources. The build regenerated Suncrest.unity and Builds/DEEPMAW.app. Logs/BeforeRound26 preserves the prior player, sources, settings, tools and docs.
  - Film.cs, Round26QA.cs, TideQA.cs, Tools/round26.sh, round26.route, round27-wide.route and ambush-sea.route add regression coverage and repeatable input. README.md and Docs/{Round27,Abilities,LocalDuel,Matches,Regression,SourceComparison,Status,Development}.md cover controls, differences and results. Local Logs, References and Captures retain evidence for Exports/DEEPMAW-Swim-27.mp4.
- Tests:
  - First export reported 6,392 errors. Moved five duplicate Unity type cache files to the local backup. Subsequent exports reported zero errors. Initial QA results were 37/1 (swimming outside the home island), 42/1 (spray changed gameplay randomness), 43/0 (runner rejected deliberate fixture defeats), and 43/0 with 13 chapter wins and dive PASS after fixes. First Round 27 QA gave 42/1 (FERROX form replacement). Attached armor to the current model and trails to the actual nozzles.
  - Unity 6000.7.0f1, `bash Tools/build.sh` exited 0, “EXPORT Succeeded errors 0 duration 00:00:08.6812820”. `bash -n Tools/round26.sh` exited 0. `bash Tools/round26.sh maw27Final` exited 0, “QA SUMMARY 43 passed, 0 failed”, 11 panels and 1.170 radii forward bite reach on each FERROX form, “Dive, breach and landing PASS”. Chapters 1 through 13 each ended Won at 25.10, 14.67, 11.07, 3.83, 6.50, 13.93, 2.57, 12.23, 10.13, 29.60, 13.33, 16.27 and 34.13 seconds.
  - `bash Tools/check_rooms.sh` and `RELAY=1 bash Tools/check_rooms.sh` each passed duel 480/480, atomic 480/480, coop 360/360 and reject 180/75 host/guest frames. `python3 -B Tools/check_relay.py` ran 10 tests in 1.371s, OK. 37 final player logs had zero matches for checked exceptions, shader errors, missing assets, failed assertions or data mismatches.
  - Video Understanding sampled whole edits, then crossings, posture, jets and victory at 4–30 fps. Widened the SKRITCH view and moved the Chapter 7 replay camera offshore. Rechecked both. The final silent 1280×720 preview decoded 1,356 frames at 30 fps over 45.20 s. Compared 49 edited files byte for byte, checked 3 routes and found zero missing local links in the 9 edited guides. No browser JS changes or browser suite run.
- Not verified: A continuous saved campaign, local bests across app launches, physical controller or speakers, two separate machines, performance on other hardware or complete browser parity.
- Open problems / next steps: Native models, marine silhouettes, reef detail, balance and effects differ. Phone and WebGL changes do not apply to this build. Close camera settings and boats can briefly obscure breaches. Unity still warns about the old camera culling property and all 37 logs contained the previous thread finalization warnings on exit. Cause not verified.

## 2026-12-21: Review the two Abyssal rigs and growth options
- Who: Caleb Telander with Codex
- Branch / commits: `friend` at `111ea10` plus this log-only commit. Checked `origin/main` at `b241d31`.
- Goal: Determine which models are playable, whether to add another monster and how to build age variants using concept images, 3D reconstruction and Blender.
- Changed: `docs/AI_LOG.md` records the review. No game, art, Unity or test source changes. The test refreshed ignored picker and walk captures and pids.txt in `tools/test/out/`. Left the existing deletion of `art/Abyssal-360.mp4` unstaged.
- Tests:
  - `H_PORT=8979 H_METAL=1 node tools/test/abyssal.js` initially exited 1 with listen EPERM in the sandbox. Retried outside it, exit 0, “PASS beta picker, city movement, four legs, tail, anchors, atomic stance, interruption, aim, recoil, tail recovery, growth, main roster” and []. The test requires the same mesh at R 0.1, 5 and 18. The picker shows five choices on beta. The HUD labels the early body Hatchling.
  - Read both GLB headers and mesh counts with Python. The game GLB has 1 skin, 30 joints and 52,092 / 16,534 / 3,714 triangles. The local study's finish/model.glb has 0 skins and 42,982 triangles. The separate high-density 45-bone roar scene is local and ignored. Reviewed the matched body and head sheets, the study notes and the game captures.
  - Compared the two browser species lists, both asset maps on friend and the local Unity Names and creature resources. Only friend beta lists Abyssal. Main and Unity have four species. Deepmaw's own final form is named Abyssal Titan.
- Not verified: Published artifacts, Unity runtime, new age meshes, swimming or device performance. No full game suite run for a review.
- Open problems / next steps: Recommendation only. Keep one species. Prototype Hatchling against the playable adult in the chase camera, then Reef Stalker and Trench Titan. Use the detailed sculpt for the Titan's armor and surface detail. Share the gameplay bone hierarchy, fit mouth, foot and crest points by form, then test growth swaps, swimming and atomic breath. Both artifact maps currently lack the Abyssal GLB.

## 2026-12-21: Growth references and four Abyssal prompts
- Who: Caleb Telander with Codex
- Branch / commits: `friend`, `2894cc7` plus this log-only commit.
- Goal: Count the needed models, give an image prompt for each and show the four existing species at each age.
- Changed:
  - `art/Abyssal-study/GROWTH.md` explains the two new designs, existing adult and proposed Titan conversion. It links the reference images and has one standalone prompt per stage. `art/Abyssal-study/Growth.jpg`, `Growth-profile.jpg` and `Growth-rear.jpg` show the 16 current game forms at three angles. Each frame fits the full body independently.
  - Ignored `art/Abyssal-study/local/growth/index.html` includes all 48 views, enlarged models, four copy buttons and links to the existing local standing references. Temporary files under `/private/tmp/maw-growth-1221` include render.cjs, build.cjs, guide.html, 48 WebPs, three sheets and two viewer screenshots. No changes to gameplay, models or the unrelated pre-existing deletion of `art/Abyssal-360.mp4`.
- Tests:
  - Node syntax checks passed for both scripts. Sandbox launch of headless Chromium failed with Mach port permission denied. Outside the sandbox, `node /private/tmp/maw-growth-1221/render.cjs` exited 0, “48 renders, errors []”. Loaded the standard GLBs and side maps with the project's adapter at LOD0 with no damage or charge, a slightly parted jaw and fixed studio lighting.
  - `node /private/tmp/maw-growth-1221/build.cjs` exited 0. At 1500×980 and 390×844, “16 forms x 3 angles, 2 references, fit, zoom, arrow key, next, four prompts copied to mock clipboard, errors []”. All 48 encoded views were distinct. Visually reviewed the three sheets and narrow viewer. Node check reported “PASS 7 links, 4 matching prompts, viewer syntax and 16 labels matched to game files”. `git diff --cached --check` passed.
- Not verified: System clipboard access, a physical phone and image generation with the prompts. No game JS changes or full game suite run.
- Open problems / next steps: The offline viewer and detailed sculpt references stay local. New Abyssal concepts and game meshes remain future work.
