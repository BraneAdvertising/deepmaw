# r19 star ending: handoff

State: diagnosis finished, design finished, NO code written. Worktree `/home/user/deepmaw/.claude/worktrees/r19-star`
(branch `h19/star`) is clean at 22b9642; nothing is committed. No test process is running.

## 1. Chapter 13 facts (measured, seed 1954, q=low, bot = walk to nearest/most valuable edible thing, no breath)
Scripts: `bot.js` (page-side bot), `diag.js` (runner), `fmt.py` (log formatter). Logs: `diag1.log` .. `diagC.log` in this directory.
- Universe mass (`g.progMass`) 657,088. R 32 needs `rToMass(32)` = 137,258 = 20.9 % of the universe inside the hero. The hero's mass is roughly what it swallowed.
- Mass by entity size: <8: 3.7 %, 8-16: 9.9 %, 16-24: 14.5 %, 24-32: 22.1 %, 32-40: 37.6 %, THE UNIVERSE (size 40): 12.2 %.
- No rival (`RIVAL=none`): R 32 is reachable. Greedy bot: R 32 at about 30 % consumed (t 333 s), THE UNIVERSE swallowed at 44 % (t 340 s).
  Nearest-first bot: eats everything, R 51.6, 99.8 % at t 827 s. So the supply itself has no gap.
- With the normal rival (3 runs, `diag2`, `diagB`, `diagC`): the truce ends at about t 240-300 s, then the rival's atomic breath / blasts erase the big things.
  World % jumps from 3-4 % to 36-57 % within 20-40 s and reaches 87-92 % by t 380-400 s. The hero then has R 16-25 and only 3-10 % of the
  universe in its belly, so R 32 (21 %) is impossible: this is "I ate everything but I am not big enough".
- THE UNIVERSE itself was destroyed by a blast in 2 of the 3 runs (t 299 s and t 333 s). Blast paths: `js/game.js:407 blast()` (called from the beam,
  `js/monster.js:568`, for anything up to 2.5 x maxSize, i.e. from R 12.8 for size 40, and from `js/nuke.js:114 wreck()` for everything in the core).
  They add 100 % of the mass to `g.eatenMass`, give the culprit 40 %, and do NOT call `g.onEat`, so the goal `uni` (js/story.js:100, counts `onEat`)
  can never complete afterwards: a soft lock. Same if the rival swallows it.
- The bot hero was swallowed by the rival in all 3 rival runs (t 323-400 s): the rival outgrows it through blast credit. Setting `P.invuln` does not stop a swallow.
- `worldPct` = `eatenMass / progMass` (js/game.js:664) counts everything: hero meals, rival meals (js/monster.js:375), blasts, crushing. So an 80 % trigger is
  reached in every rival run (about t 370-380 s) no matter who did it. Deadlock (all monsters too small for all remaining food below 80 %) was not observed, not excluded.

## 2. Design (decided, not implemented)
- New module `js/starform.js`: `STAR_AT = 0.8`, `starStage(g)` (= endings.js `universeStage`), `starOf(g)`, class `StarForm` (one per Game, `g.star`,
  created in the `Endings` constructor, `reset()` from `Endings.reset`, `tick(g, dt)` from `Endings.tick` before its early returns).
- Radiance, no new shader: after the monsters update each step, add to the per-monster uniforms that `animateMonster` reassigns every step
  (`m.model.U.uFlash`, `uRimI`, `uGlowAmt`, `mats.glow.emissiveIntensity`; js/monsterSkin.js:92, js/monsterModel.js:384/423). Guard against double adding when a
  monster did not animate (remember the value written). k = clamp(worldPct / 0.8, 0, 1), smoothed. Start values to tune by screenshot: uFlash += 0.9 k^1.5,
  uRimI += 1.6 k, uGlowAmt *= 1 + 1.5 k, rim colour lerped to warm white. Works on the plain hide (Free Play / Solo) and the cosmic hide (story).
  Plus three persistent additive objects on the star candidate: corona sprite (depth-tested, 3-5 R), wide faint spill sprite (depthTest off, lights what is near
  on screen), flat ground glow disc. Bloom (medium and up) does the rest; low has no bloom, so the sprites carry it there.
  Star candidate at full strength, other kaiju at 35 %. Candidate = the player in Story / Solo / Free Play, the largest monster in Duel.
- No mid-game compile: build every finale object once in `StarForm.reset()` when `TIERS[g.scale.last].last`, add them hidden to `g.scene`, never dispose before the
  next reset. `Game.warmup` (js/game.js:238) and the scale pack warm (js/scale.js:148-160, "persList") then compile them for each world.
  `renderer.initTexture(dotTex())` at reset. Note: the existing `Cosmic.warm()` (js/story_cosmic.js:243) disposes its materials right after compiling, which
  releases the programs again, so today's finale very likely links programs mid-scene (not measured).
- Reuse: append ONE export line to js/story_cosmic.js (`export { Stream, Nova, Hole, Void, dotTex, shellMat, spriteMat, droneSfx, novaSfx }`) and import them in
  starform.js. Do not touch the Cosmic constructor (another helper edits the chapter 12 start) or js/story.js:98 (cfg line, another helper adds `entrance`).
- Trigger: `worldDone(g)` in js/endings.js returns `null` or `{ kind, msg, star }`. Universe stage + mode solo / free / duel: real `worldPct >= 0.8`.
  Solo on a shorter ladder keeps the old 90 % rule and the `feast` scene. js/game.js:662 becomes
  `{ const wd = worldDone(this); if (wd) return this.end(wd.kind, wd.msg || this.scale.winMsg()); }`.
  Duel: the largest monster becomes the star; victory if it is the player, else defeat. Online needs a `'star'` reason code in js/net.js:131 and :165.
- HUD: drop the "90 % shown as 100 %" rescale in the universe stage; show the real number with `Math.floor`, bar full at 80 %, text
  "NN% of the universe devoured · star at 80%" (one-line edit at js/ui.js:156-158 through a helper `pctHud(g, pct)` exported from endings.js).
- Chapter 13 (js/story.js:99-101 only): goals become `{ id: 'pct', text: 'Devour 80% of the universe', fn: st.cosmic.goal('pct') }` (txt = live floor %) and
  "Eat the last kaiju" marked `optional`; remove the `size` and `uni` goals and the tip's "Universe at the centre" wording. `Cosmic.goal('pct')`,
  a one-time toast "You are starting to burn" when k passes about 0.15, and `Cosmic.outro` delegating to `g.star.finale({ story: true })` then `rollCredits`.
  Swallowing THE UNIVERSE whole (detect `uni.abs.mon` in `StarForm.tick`) silently raises `g.eatenMass` to 80 %: optional early trigger, nothing depends on it.
- Finale shots (one builder in starform.js, used by `Endings.pick` and `Cosmic.outro`): 1 ignite (radiance boost, star ball grows over the monster),
  2 star (monster hidden, card), 3 supernova (existing Nova), 4 collapse (existing Hole), 5 event horizon (every entity `ents.beginAbsorb(e, { mouthPos: C }, dur)`
  with dur by distance, rivals spiralled in and marked swallowed, Stream particles, sky `uStars` / `uBandAmt` / `uNebAmt` to 0 on `g.world.skyMat`),
  6 the hole grows to about 0.8 x camera distance so it fills the screen, fade to black. `onEnd` must finish the consumption when skipped.
  Sounds already stop on skip (`audio.cutMark` / `cutStop`, js/cine.js:81 and :126). Remove `universe()`, `Streaks`, `NewLight`, `Void` from endings.js.
- Scoring decision: black-hole meals add no score and no kills; end screen shows 100 % devoured. No star ending on tiers 0-4 (they end by ascending).

## 3. Not done
Everything in the brief after the diagnosis: starform.js, endings.js, story edits, HUD, net code, all tests, screenshots, link/upload counts, low / phone runs,
regression list. The Free Play cosmos run and the supply check with the new trigger were not run.

## 4. Next steps and commands
Env for every run: `export H_ROOT=/home/user/deepmaw/.claude/worktrees/r19-star H_PORT=8541 NODE_PATH=/opt/node22/lib/node_modules` (ports 8541-8549; one port per parallel run).
1. Implement in the order: story_cosmic export line, starform.js, endings.js, game.js:662, ui.js, story.js:99-101, Cosmic.goal / outro, net.js.
   `node --input-type=module --check < file` for each.
2. Chapter 13 bot: `cd /tmp/claude-0/s/187562438895/scratchpad/r19/star && MODE=mass node diag.js > run.log; python3 fmt.py < run.log`
   (`RIVAL=none|safe|inv`, `MODE=near|mass`). The bot must be kept alive for reachability runs: wrap `g.swallow` in bot.js to ignore swallows of the player.
   Seeds: story cfg is fixed to 1954 (js/story.js:121); override `g.cfg.seed` before the build for a second seed.
3. Free Play: copy `$SP/nk/n7.js` (`g.build({ mode: 'free', startTier: 5, reach: 'cosmos', rivals: [...] })`), install bot.js, run to the trigger and the end screen.
4. Link / upload counter: the `gl.linkProgram` / `texImage2D` wrapper in `$SP/nk/n4.js`; reset the counters after world start, read after the finale.
5. Screenshots 1280x720 `q=medium` at 0 / 25 / 50 / 75 % (set `g.eatenMass = f * 0.8 * g.progMass`) and five finale moments; `?q=low`; `H.start({ device: 'iphone' })`.
6. Regression: `cd $SP/P1 && node smoke_m.js`; `cd $SP/P1/t_combat && node t1.js` (23 PASS); `cd $SP/mob && node game_b.js`; `cd $SP/c67 && CH=world END=1 node tm.js`.
