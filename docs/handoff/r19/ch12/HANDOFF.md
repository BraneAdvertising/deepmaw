# r19-ch12 handoff (chapter 12 start stall + SFX fault) — stopped at a checkpoint, NOTHING is changed in the repo

Worktree /home/user/deepmaw/.claude/worktrees/r19-ch12, branch h19/ch12, still at 22b9642 (clean, no commit of mine).
Scratch: this directory. Tools written here: lib.js (harness: server on H_PORT, headless Chromium with
`--autoplay-policy=no-user-gesture-required` so the AudioContext is `running`, 640x360, GL counters, per-frame log, audio state),
m1.js (measure a chapter start), dbg.js. Results: m1_base.log, m1_solar_base.json.

## Measured: chapter 12 start (`CH=solar`, q=low, software GL, one run)
- build (behind the loader): 27 program links, 16 tex calls / 1.5 Mpx, 34 bufferData / 32 KB, 38 programs.
- `game.begin()` (synchronous, loader still shown at "Ready"): 600 ms, **30 linkProgram / 60 compileShader**, programs 38 -> 64.
- frame 0 after begin (loader starts fading in this frame): **6 links**, **56 tex calls / 5.1 Mpx**, **499 bufferData / 3.75 MB**, programs 70;
  10.2 s of JS here, a 19.4 s long task. Frame 1: 54 buffers / 566 KB.
- later: frame 29: 250 buffers / 1.27 MB, frames 31-35: 12/165, 24/158, 12/62, 6/39, 163/886 KB; small texture uploads in frames 13, 35, 163.
  Not identified which objects (no pregen was running: scale.log empty).
- total over 300 frames after begin: 6 links, 5.45 Mpx textures, 1048 bufferData / 8.07 MB. No blackbox errors, no console errors.
- the title card (`story-card`) was ABORTED at 0.05 s by the cut-scene watchdog (js/cine.js:99, idle > 8000 ms) because frame 0 took over 8 s.
  Here that is the software renderer; on a real GPU it happens only if the stall itself is over 8 s.
- console warning x7: `cosmic skin: shader hook missing diffuseColor.rgb *= 1.0 - 0.4` (js/story_cosmic.js:69, the feat/plate patch does not
  find its hook, so FEAT_COL is not applied). Not investigated.
- Comparison run for a tier-0 chapter (`CH=titans`) was started and stopped at the checkpoint: NOT measured. So I do not know whether the
  frame-0 texture/buffer uploads are specific to tier starts or common to every chapter.

## Stall: suspected cause (by reading + the counts above; NOT proven on a real GPU, not fixed)
1. js/story.js:153 `Story.begin` -> `new Cosmic` (js/story_cosmic.js:231-239): `applyCosmic` patches the monsters' skin/feat/plate materials
   (new program cache key `-cz2`) AFTER `Game.warmup()` (js/game.js:238-242, called at js/game.js:292) has compiled everything, so the cosmic
   programs are first linked in frame 0 = the 6 links.
2. `Cosmic.warm()` (js/story_cosmic.js:241-249) calls `g.renderer.compile(g.scene, g.camera)` without `setRenderTarget(composer.readBuffer)`:
   it recompiles the WHOLE scene for the default framebuffer state (tone mapping / output colour space differ from what the game draws with,
   see the comment at js/game.js:240) = the 30 links in begin(); none of those variants are used. It also disposes its warm materials at once
   (line 248), which releases their programs again, so the Sun scene's fx programs are probably compiled mid-scene too (not measured).
3. `scale.buildStart` (js/scale.js:454-461) builds the start tier with `warm: false`, and `Game.warmup` only compiles: no texture or geometry is
   uploaded before frame 0 = the 5.1 Mpx / 3.75 MB in frame 0.
Chapter 13 (`horizon`, startTier 5, cosmic) takes the same path. Not measured.

## Sound fault: what pause/unpause resets (read from code)
`Game.setPaused` (js/game.js:195-196) does only this to audio: `audio.sfxLevel(p)`, `audio.loop('breath', false)` on pause, `audio.resume()` on
unpause. `sfxLevel` (js/audio.js:228-231) sets `sfxPaused` and does `cancelScheduledValues` + `setTargetAtTime` on `sfxBus.gain` and
`subBus.gain` (rest values 0.36 / 0.52). So the stuck state has to be the gain automation of those two buses (synth cues and `sample()` go
through them; music loops, voice lines, `flat()` stings, `bigSmp` do not, which fits "a little broken").
Other writers of those gains: `cutStop` (js/audio.js:171-180, a skipped cut-scene) and `hush` (js/audio.js:181-188, charged breath).

Two paths found BY READING that leave the buses at 0; NEITHER is reproduced by a test, and BOTH involve a pause, so the brief's
"wrong state without pausing" is NOT met:
 (a) pause menu -> Restart or Quit (js/main.js:144-145 set `game.state = 'idle'`): `resetSession` / `begin` clear `game.paused`
     (js/game.js:301, 328) without `sfxLevel(false)`, and `setPaused(false)` is refused when state is not 'play' (js/game.js:196).
     `sfxPaused` stays true and both buses stay at 0 in the next game until a pause + unpause. Also reached by the auto-pause
     (blur / visibilitychange / pointer-lock loss, js/game.js:167-172) followed by Restart or Quit.
 (b) pause during a hush, unpause before `hushEnd`: `sfxLevel(true)` cancels the hush's scheduled restore, `sfxLevel(false)` returns early
     (js/audio.js:229 `if (!paused && t < hushEnd) return`), buses stay at 0 until the next pause + unpause.
In the one measured start (no input, card aborted, no pause) the audio state was at rest for all 300 frames: ctx running, sfx 0.36,
sub 0.52, trk 1, duck 1, voices 0-2, dropped 0, duckEnd 0, hushEnd 0. So a no-pause cause at the chapter-12 start is NOT found.
Ruled out by reading: the voice counter (`voices`, `nlive`: every ++ has its setTimeout -- registered before anything can throw,
js/audio.js:332, 451, 522); voice lines (go to master, js/vo.js:207; they duck only musBus, js/vo.js:230).
NOT tested: the card skipped by the player (`cutStop`), the 11 -> 12 "Next chapter" path (js/main.js:148), a 3 s stall during play.

## Not done
No fix, no commit, no regression run (smoke_m, t_combat, game_b, tm.js were NOT run).

## Next steps
1. Reproduce (a): start a chapter with lib.js, `g.setPaused(true)`, click `#p-restart`, wait for begin, read `window.__aud()`
   (expect sfx 0, sub 0, sp true), then `setPaused(true); setPaused(false)` and read again. Same for `#p-quit` + a new start.
2. Fix idea for (a)/(b), in js/audio.js only: a `sfxReset()` that clears `sfxPaused`, `hushEnd`, `duckEnd` handling as needed and restores
   both buses, called from `prep(g)` (js/sndbank.js:20, already called by `Game.begin`); in `sfxLevel` do not return early before
   re-scheduling the restore at `hushEnd`.
3. Stall: apply the cosmic patch before `Game.warmup` compiles (e.g. a static `Story.prewarm(g)` called at the top of `warmup`; `Story` is
   already imported in js/game.js:2), make `Cosmic.warm` compile only its own temp group with the composer's render target set
   (pattern: `syncOne` at js/scale.js:163) and keep the warm materials until `Cosmic.dispose`; then decide on an upload warm pass behind the
   loader (pattern: `warmGen`, js/scale.js:151-193) after measuring a tier-0 chapter for comparison.
4. Re-measure, then the regression list in CONVENTIONS.md plus `cd $SP/c67 && CH=world END=1 node tm.js`.

Commands (from this directory):
  H_ROOT=/home/user/deepmaw/.claude/worktrees/r19-ch12 H_PORT=8531 NODE_PATH=/opt/node22/lib/node_modules TAG=_x node m1.js > m1_x.log 2>&1
  (env CH=<chapter id>, N=<frames>, Q=<quality>; a solar run takes about 3 minutes; run in the background and poll the log for `done`)
