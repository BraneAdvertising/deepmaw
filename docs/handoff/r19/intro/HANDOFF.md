# HANDOFF: monster entrances (branch h19/intro, worktree /home/user/deepmaw/.claude/worktrees/r19-intro)

Stopped early at the coordinator's request. Commit `63c956a` (WIP) holds everything below. All changed files pass the syntax check.
No test processes of mine are still running (ports 8521-8529 free).

## A. Root cause of the wrong-model flash (found, fixed, partly verified)
- `js/monster.js` `updateIntro()` (was line 301): `this.anim.R = this.R; animateMonster(...)` fed the RAW size to the model while entering.
  Normal play (`update()`, line 286) feeds `Math.max(R, FORM_R[maxForm], G.tier > 0 ? 17 : 0)` (form latch, full titan form in every tier world).
  In a tier world R restarts at about 1.4, so during the whole rise (1.4 s + 0.3 s per id) every monster was drawn as the hatchling (model m = 0)
  and switched to the titan (m = 3) the frame the rise ended. Affects chapters 10-13 (`isles`, `world`, `solar`, `horizon`), any `startTier` > 0 start,
  hero and rivals.
- Measured before the fix (per-render log of `model.m`): `isles` 312 wrong monster-frames from render 0 (hero m 0, want 3), same in `solar` and a direct
  tier 2 start. `titans` and `fission` (tier 0, R 30) were already right from the first render (m 3): tier 0 chapters never had the flash.
- Fix: new `Monster.formR()` (one rule), used by `updateIntro` and by the entrance module. `beginEntrances()` also poses every model once at the end
  of `Game.begin()`, so the first frame is right even if something renders before the first step.
- Verified after the fix: direct tier 2 and tier 4 starts, chapters 3 and 5: 0 wrong frames, model right in frame 1 (screenshots looked at).
  NOT yet re-measured after the fix: `isles`, `world`, `solar`, `horizon` through the story path (same code path as tier 2 / tier 4, but not run).

## B. Entrance system (written, partly tested)
- New `js/entrance.js`: `beginEntrances(game)`, `entranceOf(game, monster)`. Types `rise | stand | stride | wade | drift`.
  `cfg.entrance` = type name (hero) or `{ hero, rivals, hold }`; each a name or `{ type, dur, dist, at: 'shore', roar }`. Default when not set:
  already placed (intro 0) -> stand; tier 4-5 -> drift; tier 1-3 -> wade; tier 0 -> rise.
- Hooks: `js/monster.js` (formR method; first line of updateIntro `if (this.ent && this.ent.run(this, dt)) return;`; anim.R fix);
  `js/game.js` (import, `beginEntrances(this)` at the end of `begin()`, one camera hook before the `if (P.intro > 0)` branch of updateCamera).
  `js/story_cosmic.js` is NOT touched (chapters 12-13 get `drift` from the tier default).
- `intro` is still the "entering" flag. Durations: stride 2.4 s, wade 3.0 s, drift 2.9 s, rivals up to +0.5 s, hard cap 3.2 s. Online: no rival lag,
  type derived from cfg / tier / id only, nothing new is sent.
- Chapter 1: the rise is held until the newsreel's last line (`hold: 'story-prologue'`, released by an `fn` event added to the prologue's E sequence
  in `js/story.js`, or when the scene ends / is skipped). NOT TESTED played through.

## Per-chapter choices (in the commit)
1 spawn: rise, held to the end of the newsreel (it really comes out of the sea).
2 beach: wade (chapter 1 ended in the shallows).
3 wanted: stride (chapter 2 closed walking into town). Tested, screenshot looked at.
4 mercy: stand (lurking across the street; the card shows the hospital first).
5 cordon: wade out of the surf (chapter 4 closed heading for the shore). Tested, screenshot looked at.
6 fort: stand (chapter 5 ended on land).
7 deep: rise (chapter 6 ended with the retreat into the sea); the hunter stands (already placed).
8 fission: hero stand on the quay; FERROX keeps its scripted 6 s rise.
9 titans: hero stand on the shore (added `startIn: 'shore'`); rivals `{ type: 'stand', at: 'shore' }` (born in the zoo / sewers, introduced by `late-intro`). NOT TESTED.
10 isles: wade, rivals wade a little later. NOT TESTED via story.
11 world: wade, rivals wade a little later, then `late-intro`. NOT TESTED.
12 solar, 13 horizon: drift by tier default. NOT TESTED via story (direct tier 4 start tested, screenshot looked at).
Free Play / Solo / Duel / Survival tier 0: rise, unchanged stagger. First 25 frames of Free Play ran clean; not run to the end.

## NOT done
- Full sweep of all 13 chapters + free, freebig, solo, duel, survival, tier2, tier4 (it was running when stopped; no case finished after the last edits).
- `late-intro` (titans, world) and the chapter 1 prologue played through without skipping.
- HUD rival tag still says `RISING` for wade / drift (`js/ui.js:199`); intended `m.ent && m.ent.fn ? 'ARRIVING' : 'RISING'`.
- The classic rise in a tier world (only if someone sets `entrance: 'rise'` there) lacks the tier glow multiplier; not fixed.
- Regression list of the conventions: none run.

## Next steps (commands)
```
cd /tmp/claude-0/s/187562438895/scratchpad/r19/intro
export H_ROOT=/home/user/deepmaw/.claude/worktrees/r19-intro NODE_PATH=/opt/node22/lib/node_modules
H_PORT=8521 TAG=b CINE=keep ONLY=ch_spawn,ch_beach,ch_wanted,ch_mercy,ch_cordon,ch_fort,ch_deep SHOTS=all node sweep.js > b_1.log 2>&1 &
H_PORT=8522 TAG=b CINE=keep ONLY=ch_fission,ch_titans,ch_isles,ch_world,ch_solar,ch_horizon SHOTS=all node sweep.js > b_2.log 2>&1 &
H_PORT=8523 TAG=b CINE=keep ONLY=free,freebig,solo,duel,survival,tier2,tier4 SHOTS=all node sweep.js > b_3.log 2>&1 &
```
Each case prints one JSON line: want `mismatch:0`, `bb:[]`, `errs:[]`, `prot:"protected"`, `end.intro:0`, `end.y == end.floor`, `end.offSpot:0`.
Expected exception: chapter 7's hunter is capped at m 1.12 on purpose (story_deep.js), so `ch_deep` reports mismatches for `ferrox` only.
Each case takes 2-5 minutes in software rendering. Screenshots `b_<case>_f<N>.png` (HUD hidden); `CINE=skip` shows the entrance tripod camera.
```
H_PORT=8524 CH=titans FROM=late-intro EVERY=30 node cine.js > c_titans.log 2>&1     # also CH=world
H_PORT=8525 CH=spawn FROM=story-prologue:5 EVERY=40 MAXF=1800 node cine.js > c_spawn.log 2>&1
```
Then the regression list: `cd $SP/P1 && node smoke_m.js`; `cd $SP/P1/t_combat && node t1.js` (23 PASS); `cd $SP/mob && node game_b.js`;
`cd $SP/c67 && CH=titans END=0 node tm.js` (also isles, world), all with `H_ROOT` set to the worktree and an `H_PORT` in 8521-8529.
Pre-fix evidence: `pre_sweep.log`, `pre_titans.log`; post-fix: `a1_tiers.log`, `a1_ch.log`, `sheet_a1_*.png`.
