# r19-food handoff (sea-world food supply, edibility, pop-in)

State at checkpoint: measurement and diagnosis done, NO code changed, nothing committed. Worktree
/home/user/deepmaw/.claude/worktrees/r19-food (branch h19/food) is clean at 22b9642. No test processes left running.

Live code for tiers 1-3 is only: js/tiers/t1_isles.js, seas.js (`seaTier`, T2 and T3), isles_world.js, mini.js, kit.js, drift.js.
The t12_*, t1_country/world/models/paint, t2_*, t3_* files are NOT imported by js/tiers/index.js (legacy, dead).

## Tools written (all in this directory)
Env for every run: `H_ROOT=/home/user/deepmaw/.claude/worktrees/r19-food H_PORT=8511..8519 NODE_PATH=/opt/node22/lib/node_modules`
- lib.js       Free Play start in a tier + in-page helpers: `__census(Rs, pts)`, `__bot({...})` (nearest-edible bot on g.step), `__counts()`, `__setR(R)`.
- census.js    `TIER=1|2|3 node census.js`: per size band, edible mass / mass needed, in total, within 40 R of spawn, and within 40 R of 24 points away from spawn.
- bot.js       `TIER=1 END=2 MAXT=1200 node bot.js` (chapter-10 flow, through the swap), `TIER=3 RIV=2 SPREAD=25 MAXT=1200 node bot.js` (chapter-11-like), `TIER=2 node bot.js` (direct).
- shots.js     `TIER=2 R0=3 OUT=base/t2r3 node shots.js` (through tier 1, then walk away from spawn; 1280x720 medium; 7 screenshots + a pop-in detector),
               `TIER=3 R0=2 OUT=base/t3r2 node shots.js`. `PRE=1` also builds and previews the next world. Slow (several minutes). Run in background, poll the log.
- base/        baseline logs and screenshots (before any change).

## Measured (seed 7, low quality, before any change)
Ratio = edible mass (size in [0.045 R, 1.25 R]) / mass needed to grow through the band. "spawn" = within 40 R of the hero's start, "away" = within 40 R of 24 other points.

Tier 1 (direct start): OK. spawn x2.6-8.3 in every band; away min x0.55 (R 1.4-2), x0.96, x1.25, x1.45, x1.08, then >= x2.2; no empty point. 13,093 entities, 74 islands.
Tier 2 (direct start): STARVED from R 1.4 to 4, thin to 5.6.
  R 1.4-2: spawn x0.02, away min x0.03 / median x0.12, 5 of 24 points empty
  R 2-2.8: spawn x0.04, away median x0.10, 3 of 24 empty
  R 2.8-4: spawn x0.04, away median x0.06, 8 of 24 empty; whole-world total only x1.14
  R 4-5.6: spawn x1.37, away min x0.01, 6 of 24 empty;  R 5.6-8: away min x0.19;  from R 8: >= x1.1 everywhere
  7,732 entities (2,069 cargo ships + 3,034 tankers + 1,471 cays + 755 skerries, all 0.09-0.6 in size = no food value), 293 islands (119 lands, 130 small, 44 sea cities), 110 towns.
  Through tier 1 (chapter-10 flow, tier 1 left 84 % uneaten by the bot): 9,800 entities, 331 islands.
Tier 3 (direct start = chapter 11): STARVED from R 1.4 to 5.6.
  R 1.4-2: spawn x0.05, away median x0.16;  R 2-2.8: spawn x0.04, median x0.11;  R 2.8-4: spawn x0.04, median x0.06, total x1.25
  R 4-5.6: spawn x0.48, away min x0.02, 4 of 24 empty;  R 5.6-8: spawn x1.57, away min x0.59;  from R 8: >= x1.5
  6,876 entities (4,343 cays + 2,284 skerries, dust), 249 islands (119 lands, 130 small), 0 towns, 0 cities.
Bot (walk to nearest edible, eat, repeat):
  tier 1 -> R 30 in 473 s (fine).  Tier 2 after that swap: 326 s, but only because the bot had left 84 % of tier 1 as a starter pack.
  Tier 2 direct: R 1.71 after 900 s.  Tier 3 direct with two rivals: hero R 1.84 after 1200 s, rivals 1.80 and 1.69. That is report item 3 as a number.
Pregen (in-game, sliced, software GL, low): tier 2 14.9 s, tier 3 4.5 s (use the `pregen-done:<t>:<id>:<ms>` entry of g.scale.log for before/after).
Pop-in detector at default quality, tier 2 R 3 and tier 3 R 2, 120 R walk: 0 pops (nothing with >= 5 px and >= 10 % fog transmittance appeared in view).
Screenshots base/t2r3_1.png and base/t3r2_3.png: open empty sea, nothing in sight. base/t2r3_3.png: a few flat islands in haze at 180 units.

## Root causes found (file:line in the worktree)
1. Empty middle on a direct start: js/tiers/seas.js:66 `keep = 560 * KS + 4` (30 units) is reserved for the previous sea even when there is none (`pw` null, chapter 11);
   every placer starts beyond it (lines 96-98, 117) and the lands start at keep + 60 (line 96). The hero spawns at radius 9 (line 162) with nothing inside 15 R.
2. No mid sizes: seas.js:118 `cap.small = 130` is spent by the smallest size bins first (scatterByMass fills bins in ascending order, kit.js:118-), so all 130 "small" islands
   are <= 1.75 in size and nothing exists between 1.75 and 4 (the smallest land, line 100 `minSize: 4`). Edible things for R 2-4 are missing from the whole map.
3. Uniform placement over the whole sea (870,000 units^2) with a size distribution tuned for the world total: the supply invariant in kit.js `supplyTable` counts the whole
   map, but a hero of R 1.4-4 only reaches 40 R. Cays/skerries/ships are 0.09-0.6 in size (seas.js:125-132): mass 0.0005-0.17 each against 9.4-95 needed per band.
4. Tier 3 lands carry nothing: seas.js:88 builds city prototypes only `if (n === 2)`, so `protos` is empty, `padMax` 0, no pads, no towns, no sea cities in tier 3.
   (A true-scale city would be 0.008 units there anyway: tier 3 needs its own land features at 0.5-5 units.)
5. Rival AI picks far targets by KIND base size, not instance size, in tier worlds: js/ai.js:30 (`small = skR(R) < 1` is always false for R >= 1.1) and line 52.
   Every sea kind is scaled per instance (island kind size 1.9, cay 1, skerry 0.8), so at R > 8.9 cays, and at R > 16.9 islands/lands, drop out of the far list, and below
   that random dust-sized cays are chosen. Near search (line 45-46, radius 60 + 9 R) is by instance and fine.
6. "Smaller land chunks that cannot be eaten at 120 km" - two causes, NOT yet confirmed on screen (the base/t2r28 screenshot run was stopped at the checkpoint):
   a. the next world's preview: js/scale.js:343-368 (`startPreview`/`tickPreview`) hangs the whole tier-3 pack in the tier-2 scene at 1/K from about R 6.6 on
      (pregen starts at 0.1 rAsc, scale.js:254). Tier-3 cays (2.6-13 tier-2 units), skerries and small islands (11-86 units) stand beyond the tier-2 edge
      (they start at 643 units, the hero is held at `world.limit` 526, monster.js:255): smaller than islands the hero eats, visible, unreachable, not entities of the live world.
   b. things below the eat minimum: monster.js:365 only crushes (no reward) what is smaller than 0.045 R, and only within 0.8 R of the hero's centre. At R 28 that is
      everything under 1.26 units: all 130 small islands, sea cities, towns, cays.
7. Pop-in: none reproduced at full quality. Candidates: the desktop governor ladder raises the entity pixel cull to 3 / 5 / 8 px (js/game.js:78, applied at 698 and 754),
   so instanced things appear at up to 8-12 px; flat lands (relief 0.03-0.055, seas.js:104) only read through the fog at about 50 R (fog js/game.js:582, cull isles_world.js:82).

## Planned fix (not started)
- seas.js: for `!pw` set keep to ~6 and add a starter pack round the spawns; a starter ring just outside `keep` in every case.
- seas.js: replace the capped "small" group by a stratified (jittered grid over the disc) fill with fixed counts per size class, so every point has >= 2-3x the band need
  within 40 R: about 390 items of 1.2-1.75, 50 of 1.75-2.5, 50 of 2.5-3.5, 33 of 3.5-5, 28 of 5-7 (lands cover the rest). Smallest class as instanced cays
  (raise cay `massMul` 1.6 -> 4 so an islet is worth what an island of its width is), the rest as real islands with a coarser grid (wildData N is 101-121 for a 1-unit island today).
  Cut the dust (ships, 0.1-0.6 cays/skerries) to keep the entity count at or below today's.
- seas.js: land features for tiers 2 and 3 (new instanced kinds in the cay/skerry style: forest, mountains, tier-3 metropolis), 0.5-5 units, placed on the lands by area,
  listed per land so `tierTick` (seas.js:153) removes them with the land.
- ai.js:30 and :52: judge by instance when `G.tier > 0`.
- scale.js tickPreview / isles_world.js cullIsles / entities.js cull: do not draw preview things that are smaller than about 2 x the hero's R until just before the swap,
  and let them rise in at a distance; check the frame before/after the swap still match.
- isles_world.js: override `setFog` (less haze in sea worlds, ramped in tier 1 so the city -> tier 1 seam does not jump); game.js:698 cap `entPx` in tier worlds.

## Next steps
1. `TIER=2 R0=28 PRE=1 DIST=14 NS=2 OUT=base/t2r28 node shots.js` and LOOK at the pictures to confirm cause 6a/6b before changing the preview.
2. Implement the seas.js supply changes, re-run `TIER=2 node census.js`, `TIER=3 node census.js` (target: no band under x1.5 at spawn or at any away point, 0 empty points),
   then the three bot runs above (targets from js/tiers/README.md section 11: tier 2 about 4.5 min, tier 3 about 4 min).
3. Re-run shots.js for tier 2 R 3 and tier 3 R 2, compare with base/*.png.
4. Swap check: bot.js `TIER=1 END=2` crosses both seams; also a Free Play run from tier 0 as in $SP/nk/n7.js. Compare entity/island counts and pregen ms with the numbers above.
5. Regression list from CONVENTIONS.md, including `CH=isles` and `CH=world`.
