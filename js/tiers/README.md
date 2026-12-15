# The scale ladder: how a tier works and how to build one

DEEPMAW is "the same game replayed at six scales". A **tier** is one complete replay: its own world, its own edible things, its own HUD units.
The hero's *local* radius `R` always runs from `rStart` (1.4; tier 0, the classic city, starts at 1.1 = 2.5 m) to `rAsc` (30), exactly like the classic city game; only the **displayed** size keeps growing
(`dispH(R)`: 2.5 m -> 69 m -> 3 km -> 300 km -> 30,000 km -> 3 million km -> the observable universe). When the hero reaches `rAsc`
(or has eaten 85 % of the world and is at least 0.7 `rAsc`), the engine plays a ~2.4 s cinematic, **swaps the world for the next tier's**, drops the hero back to
`rStart`, and the old world becomes a tiny toy island ("homeland") next to the start.

```
tier  key        name          what it is                          dispH (R=rStart -> rAsc)         built by
0     city       CITY          the classic island city (BASE3)     2.5 m   -> 69 m                  city.js / kinds.js (untouched)
1     country    COUNTRY       coast, farms, towns, ports, peaks   69 m    -> 3 km                  t1_*.js   (REFERENCE / worked example)
2     continent  CONTINENT     countries as patchwork              3 km    -> 300 km                t2_continent.js  (placeholder, simple.js)
3     planet     PLANET       islands, hurricanes, moons          300 km  -> 30,000 km             t3_planet.js     (placeholder)
4     solar      SOLAR SYSTEM planets, asteroids, comets          30,000 km -> 3 million km        t4_solar.js      (placeholder)
5     cosmos     COSMOS      stars, nebulae, galaxies            3 million km -> 1e26 m (R 34)    t5_cosmos.js     (placeholder, no rAsc: finale)
```

`cfg.reach` ('city' | 'planet' | 'cosmos', menu "World scale") decides how far the ladder goes: city -> tier 0 only (classic game, byte-identical),
planet -> 3, cosmos -> 5 (default). `?tier=N` starts in tier N directly. Everything is procedural (no assets, no network).

Contents: 1 Build a tier in 10 steps - 2 TierDef reference - 3 `def.world` - 4 Kinds - 5 Populating (kit/ctx, `scatterByMass`, supply invariant) - 6 The worked example (T1)
- 7 `simpleTier` + drift AI - 8 Homeland - 9 Engine lifecycle (pregen, cinematic, swap, rebasing, HUD, rules) - 10 Performance budgets - 11 Pace targets - 12 Tools & URL/QA hooks - 13 Gotchas.

---

## 1. Build or replace a tier in 10 steps

1. **Copy the T1 files** (`t1_models.js`, `t1_world.js`, `t1_homeland.js`, `t1_country.js`) as `tN_models.js` ... and register the def in `tiers/index.js` (`TIERS = [T0 ... T5]`). Or start from the placeholder
   `tN_*.js` (a `simpleTier(...)` call, 15-25 lines) and replace spec by spec with dedicated kinds.
2. **Kinds**: `def('key', 'cat', (m) => { ...Model calls... }, { tier: N, name: 'Display name', size: 2.0, massMul: 1, ai: 'static'|'drift' })`. `size` is the nominal height/length in
   local metres; the entity's `s` scale multiplies it. Keep it low-poly (section 10).
3. **World**: `world: { mode, sea, E, landR, terrain / heightFn, palette, carve, macroGen, sites ... }` (section 3). Look at it with `node tools/t_look.js N ...` and `tools/t_models.js N` (contact sheet of the kinds).
4. **populateGen(game, ctx)**: a generator; call `scatterByMass(ctx, groups, ctx.budget, {alpha:1.9})` with *groups* that say WHAT sits in which size range and WHERE (section 5).
5. **Starter packs** around every spawn so the first minute never starves (`starterPacks`, see t1_country.js / simple.js).
6. **spawns(game, world, n)** -> `[{x, z, yaw, ang}]` with the spawn angles snapped to 30 degrees (`TAU/12`) so the starter packs line up.
7. **Check supply**: `node --import ./tools/node_hooks.mjs tools/supply_check.js N 7` (min ratio >= 1.5, no gaps, local supply at every spawn). Tune `massMul` / `margin` / `claimK`, not the engine.
8. **Check pace**: `NODE_PATH=/opt/node22/lib/node_modules node tools/pace.js --tier N --bot human2 --seeds 7,11,23,31` against the targets in section 11 (+/-25 %).
9. **Check budgets + HUD**: `tools/t_budget.js mobile N`, `tools/t_tris.js mobile N`, `tools/t_hud.js iphone N`, `tools/t_pregen.js N mobile`, `tools/t_realswap.js mobile N-1`.
10. **Run the rules suite** `tools/t_rules.js all` and `tools/t_boot.js` (console must stay clean; no `NaN`).

## 2. TierDef reference (`TIERS[id]`)

Normalised in `tiers/index.js` (adds `rTop`, `gamma`, `last`, `noun`, defaults). **Required** fields in bold.

| field | meaning |
|---|---|
| **id, key, name** | `id` = ladder index; `name` is the HUD chip / banner text ("COUNTRY"); `short` (optional) is a <= 8 char phone version ("SOLAR") |
| **tagline** | one line shown in the "ASCENDED - X SCALE" banner |
| noun / pctNoun | `noun` "country" ("The country has been devoured." on the Solo win screen); `pctNoun` text after "% of the" in the HUD (default `noun`) |
| **rStart, rAsc** | local hero radius at the start (1.4) and at which the tier ends (30). The last tier has `rAsc: null` and `rEnd` (34): the finale triggers there |
| **dispH0, dispH1** | displayed height (m) at R = rStart / rTop. `dispH(R) = dispH0 (R/rStart)^gamma`, `gamma` derived. Consecutive tiers must chain: `dispH1(t) == dispH0(t+1)` |
| govMul | multiplier of the "governor" growth cap (not binding at the current balance, placeholder 2..4.4) |
| scoreMul | score weight of this tier (1, 3, 9, 27, 81, 243): eaten-score is multiplied, the ascension bonus is `2500 * tier * scoreMul` |
| margin | slack factor of the edible-mass budget (`defaultBudget(def, margin)`, default 1.6). Raise it when `supply_check` reports a LOW ratio (T1 2.4, T3 1.9) |
| massBudget(game) | edible mass the tier provides (`ctx.budget`); default `defaultBudget(def, margin)` = mass needed to grow rStart -> rTop through the early-game gain curve x margin |
| mood | overrides of the `MOODS` entry (`{fogColor, ...}`) for every cfg mood, or `{day:{}, sunset:{}, night:{}}` per mood. Mode 'space' forces the night look |
| **world** | the world description (section 3) |
| createWorld(game, cfg, rng, TierWorld) | escape hatch: return your own `TierWorld` subclass instance (default: `new TierWorld(seed, def, opts)`) |
| **populateGen(game, ctx)** | generator that queues entities with `ctx.add` (section 5). Pure data - no GL - so `supply_check.js` can run it in node |
| **spawns(game, world, n)** | `n` start positions `[{x, z, yaw, ang}]` (default `world.spawnPoints(n, a0)`) |
| homeland(game, oldWorld, oldCity, pack) | the previous world as a toy (section 8). May be a generator (sliced) or return `null` |
| tierTick(game, dt, pack) | per-frame hook of the tier (default: the homeland's `tick`) - rain, a spinning sun, whatever the tier needs. Real dt, allocation-free |
| nowEdible: [names] / kinds: [names] | banner subtitle "now edible: A, B, C" (first 3 are shown) |
| winMsg | Solo victory text (default derived from `noun`) |
| music | id for the music builder (the engine only sets `game.tier` / `game.tierDef`; it never calls the audio music functions) |

## 3. `def.world` (TierWorld)

`TierWorld extends World` (same grid, `heightAt`, water, sky, sun, fog, shadow, environment code as tier 0) but built from `def.world` and into a *detached* scene (pregen).

| key | meaning |
|---|---|
| mode | `'terrain'` (land + optional sea) or `'space'` (no sea; unlit glowing dust disc + star sky; the ground is `heightAt = 0`) |
| sea | water plane on/off (default: terrain -> true) |
| E, cs | half extent (local m) and cell size (4; 6 on mobile). Grid = `(2E/cs+1)^2` samples: **E 700-900 is the budget**, 430 for space tiers |
| landR, coastWob | mean land radius and its noise wobble (`coastR(theta)`). **Pace scales ~linearly with `landR`** - the single biggest pace lever (section 11) |
| terrain | `{plain, hill, hillScale, mount, mountScale, mountMask(x, z, world)}` heights in local m, or `heightFn(x, z, world)` for anything else |
| palette | `{deep, shallow, sand, low, mid, high, rock, snow, snowH, rockSlope}` colours for the default macro painter |
| carve(world) | **generator** that runs after the height grid exists and may edit `world.hg` (rivers, lakes, reservoir), create `world.sites`, roads, rails ... (yield every few ms) |
| macroGen(world, rng, S) / macroTex | generator that paints the ground colour for the whole terrain onto a `S x S` canvas (pixel <-> world: `x = (px/S*2-1)E`, `z = (1-py/S*2)E`; canvas top = +z) after `defaultMacro()`; or a ready texture |
| sites(world, rng) | settlement / spawn sites (`world.sites`), seen by the macro painter, `populateGen`, `spawns`, `homeland` |
| detScale, detK, bright, grain, waveScale, dust, spawnInland | detail-texture scale / strength, brightness, grain, wave size, dust of a space tier, spawn distance from the coast |

API of a built `world` for tier code: `heightAt(x,z)`, `isLand(x,z)`, `inlandDist(x,z)`, `slopeAt(x,z)`, `coastR(a)`, `limit` (playable radius 0.94 E), `spawnPoints(n, a0, inland)`, `E`, `R0` (= landR), `noise.fbm`, `ph1/ph2` (per-seed phases).

## 4. Kinds

```js
def('cottage', 'structure', (m) => { m.box(...); m.cone(...); }, { tier: 1, name: 'Cottage', size: 0.3, massMul: 1 });
```
* **`tier: N` is mandatory** for tier kinds: they stay out of `KIND_LIST` until their tier is active (`activateTierKinds(id)` at the swap), so the old tier's `Entities`
  never iterates them and `k.batch` (global per kind) never collides between tiers. Geometry is built lazily in the pregen (`ensureTierKinds`).
* Model API (`Model` in kinds.js; every part = one vertex colour, `col` = 0xrrggbb, last argument `o` = `{rx, ry, rz, sx, sy, sz, shade}` rotation / scale per part):
  `box(w, h, d, cx, cy, cz, col, o)`, `cyl(rTop, rBottom, h, cx, cy, cz, col, seg = 8, o)`, `cone(r, h, cx, cy, cz, col, seg = 6, o)`, `sph(r, cx, cy, cz, col, o, seg = 8)`, `ico(r, cx, cy, cz, col, o)`.
  (`cx, cy, cz` is the part's CENTRE.) Stand on `y = 0`, centred on `x/z = 0`.
* opts: `size` (nominal, local m; **the supply maths and the eat window use `k.size * s`**), `massMul` (the count lever: mass = `k.mass * s^3`, `k.mass` = volume-based x `massMul`), `ai` (`'static'` or `'drift'`),
  `speed`, `yoff` (lift above ground), `glow`, `tint`, **`passable: true`** (the hero walks over it; skipped in `Monster.collideEntities`; used for mountain ranges so they can never wall the hero in),
  `name` (HUD / "now edible" list).
* Anything with `size > 1.6 x R` of the hero acts as a blocker on tiers >= 1 (`blockS` factor): fine for towns, **not** for terrain-scale things -> `passable`.

## 5. Populating: ctx, `scatterByMass`, the supply invariant

`populateGen(game, ctx)` gets a context (`kit.js makeCtx`):

```
ctx.add(kind, x, z, {s, yaw, y, tintI, drift, area})   queue an entity (s = scale of the kind's nominal size)
ctx.rng ctx.world ctx.def ctx.budget ctx.mass ctx.count ctx.byKind ctx.progMass   state; progMass = mass the hero can ever eat (<= 1.25 rTop)
ctx.sLo ctx.sHi                                        smallest / largest entity size of the tier (default 0.07 rStart .. 1.2 rTop); T1 sets sLo = 0.2
ctx.landPoint(minInland, maxSlope) ctx.seaPoint(minDepth)   random land / sea point -> shared {x,z} (reused object: read it at once)
ctx.free(x,z,r) ctx.claim(x,z,r)                       coarse occupancy grid: big things reserve ground so towns / dams do not overlap
ctx.decor(object3d)                                    attach a non-edible mesh (mountains, planets...) to the tier group
```

**Where things stand (`kit.entityY`).** `opts.y` if given, else `max(ground, sea level 0) + kind.yoff`. The sea-level floor is deliberate: a monster floats at `max(ground, -0.72 R)` and only
reaches things whose top is above its mouth (`y - 0.6 .. y + 2.3 R`), so a *static* ship / satellite / station that is dropped on the seabed of a sea world (`heightAt` down to -60 m) can never be eaten
(and its rival-AI forager would park next to it for ever). Anything meant to be under water or high above the ground needs an explicit `opts.y`. Drift kinds (`ai:'drift'`) rewrite `y` every update
(`DRIFT.*` use `max(ground, 0) + h`). `tools/supply_check.js` prints the share of mass that is not vertically reachable per hero radius (must be 0 %); `Brain.unreach` also keeps rivals off such targets.

**Spawns on custom terrain.** `world.spawnPoints()` places the hero on the coast ring `coastR(a) - inland`, which only describes the *default* terrain. With a custom `heightFn` the engine moves a spawn that is not
dry, gentle land (`spawnOk`: 0.6 m < h < 10 m, slope < 0.5) to the nearest one that is (`findSpawn`), but you should still guarantee land at the 12 starter-pack angles yourself (T3 adds a spawn islet per angle in its `heightFn`).
`inlandDist` / `landPoint(minInland)` also use `coastR`: with a `heightFn` they only mean "inside the nominal radius `landR`".

**`scatterByMass(ctx, groups, budget, {alpha})`** is how almost all content is placed. The *global* size distribution is fixed by the engine: log-spaced size bins (ratio 1.3) between
`ctx.sLo` and `ctx.sHi`, bin mass proportional to `s^(3-alpha)`, `alpha = 1.9` -> 8-20 k objects per tier and roughly equal mass per e-fold of size at the top. That is what keeps the
**supply-vs-ladder invariant**: at every hero radius R, the mass lying in the eat window `[0.045 R, 1.25 R]` is >= 1.5x what is needed to grow (`supplyTable`).
The groups only choose *what* sits in each bin:

```js
{ kind, weight, minSize, maxSize,           // entity size range in m (default 0.6x..1.7x of kind.size); overlapping ranges, no bin may be empty (ctx.gaps)
  place: 'land'|'inland'|'coast'|'sea'|'any'| fn(rng, size, ctx) -> {x,z,...}|null,
  minInland, maxSlope,
  claim: true, claimK: 0.5,                 // big objects reserve radius claimK * size (default 0.5; peaks/cities/airports use 0.34-0.4 to keep the world from filling up)
  opts: {...} | fn(size, rng, pt) -> {drift:{...}, yaw:...} }   // per-object options (drift paths, orientation)
```
Rules of thumb: weights = share of a bin's *mass*; `massMul` on the kind changes object *counts* (not mass); a size bin no group covers loses its budget (reported by `supply_check`, fail at > 5 %).
`yield` happens inside (every 64 objects) - always `yield*` it.

`starterPacks(ctx, specs, target = 12.5)` (simple.js; T1 has a hand-made one): at each of the 12 snapped spawn angles queue ~12 mass units of things the starting hero can eat within 4..30 m.
Without it the Katamari distribution leaves 0.1-4 mass near a spawn and the first minute stalls.
**It takes the `simpleTier` SPEC shape, not the `scatterByMass` group shape**: `{ key, size, minSize?, maxSize?, place?: 'sea'|'any'|(land), drift?: (size, rng, pt, ctx) => drift }` (a group's `kind` field is `key` here;
passing groups throws `Cannot read properties of undefined (reading 'size')`). Land kinds are only placed on `world.isLand`, so the spawn needs land around it.

## 6. The worked example: T1 COUNTRY (four files)

| file | what it shows |
|---|---|
| `t1_models.js` | 18 kinds in four size classes: cars / trees / cottages / boats (0.1-1 m), farms / woods / trains / villages / ferries (1-6 m), wind farms / power plants / towns / harbours / dams / airports (3-28 m), cities / peaks (13-40 m). Model code is deliberately cheap (wind farm 204 tris, town 728, cities ~1.6 k). `peak` is `passable`. Exports `KEYS`. |
| `t1_world.js` | `T1_WORLD`: terrain params (a lowland with a mountain mask on one side), palette, `carve()` generator (rivers, lakes, a reservoir, settlement `sites` of 6 types, 12 coastal spawn villages, a road + rail network), `macroT1` painter (fields, forests, towns, roads, harbours; ~2048 canvas, 1024 on mobile), `forestAt()` shared by painter and placers so trees stand on painted forest. `E 720, landR 390`. |
| `t1_homeland.js` | `makeHomeland` (generator): the old island as a terrain mesh + 5 sectors of box buildings (heights follow what was left of the city); a `tick` that lets the hero eat the sectors (mass + score + debris), `dispose`, `center`. |
| `t1_country.js` | the `tierDef`: `FORMAT` constants, **placers** (`aroundSites`, `atSites`, `farmland`, `woods`, `uplands`, `seaNear`, `onNetwork`, `onRiver`), `groups(ctx)` (19 groups with overlapping ranges), `starterPacks`, `populateGen`, `spawns`, `homeland`. |

Numbers (seed 7): ~10 k entities, supply min ratio 1.68 (OK), no gaps, local supply 48-91 objects (mass 7-13) around every spawn; bot pace 270-296 s per tier (target 300).

## 7. `simpleTier` + drift AI (placeholders / prototypes)

`simple.js` builds a whole tierDef from a `base` (id, key, name, tagline, rStart, rAsc, dispH0, dispH1, mood, world, margin, short ...) plus **specs**:
`{ key, label, cat, shape, size, colors:[hex...], weight, minSize?, maxSize?, place?, massMul?, glow?, tint?, ai?, speed?, drift?: (size, rng, pt, ctx) => drift, claim?, claimK?, maxSlope?, yoff? }`.
Shapes (`SHAPES`): town, skyline, peak, forest, blob, planet, ringed, star, galaxy, ship, swirl, crystal, rock, plane, herd, tower, dam, turbine, smoke. It also provides `starterPacks`, snapped `spawns` and `massBudget` from `margin`.

`ai: 'drift'` kinds run `DRIFT[e.dr.type]` from `drift.js` (allocation-free; far entities are updated every 4th frame with the accumulated dt):
`wander {home, rad, spd, turn, h, keep:'land'|'sea', bob}`, `path {pts, spd, h, loop}`, `orbit {cx, cz, r, w, a0, h}`, `spin {rate, h, bob}`. Add your own: `DRIFT.myType = (e, dt, ctx, ents) => {...}`.

## 8. Homeland

`tierDef.homeland(game, oldWorld, oldCity, pack)` runs at the **end** of the pregen (the old world is still intact): build a small `THREE.Group` that mimics it (`return {group, tick?(g, dt), dispose?(), center?}`; may be `function*` and `yield`).
It is placed near the hero's start in the new world, has no collision, and is freed with the world. Keep it < 2 ms per slice and < ~100 draw calls.

## 9. Engine lifecycle (`scale.js` TierRuntime, `tierworld.js`, `tierui.js`)

**Pregen** - from `R >= 0.55 rAsc` the next tier is built into a detached `THREE.Scene` by the generator `buildGen`: kinds -> world -> heights (+`carve`) -> visuals (macro texture, environment map)
-> populate -> commit (entities, time-sliced) -> spawns -> homeland -> warm (texture upload + a piecewise render of every drawable into an 8x8 target so GL buffers / programs exist before the swap).
The runtime spends <= 2 ms/frame (mobile 1 ms) on it, never in a spike frame (`dt > 45 ms`; a device below ~22 fps still gets one ~0.3 ms slice per frame once `R >= 0.8 rAsc`, frames slower than 120 ms get none); mobile does not start it while the governor is on its low rungs. Generators must **yield often** (every ~1-2 ms of work).

**Trigger** - `R >= rAsc`, or `worldPct >= 0.85 && R >= 0.7 rAsc`. If the pregen is not done the HUD shows "the world is stretching..." (the chip pulses "STRETCH..." on phones; on desktop the versus bar steps down 22 px while the line is shown) and the game waits up to 10 s, then starts the cinematic anyway;
at the swap point the cinematic holds at the flash peak and steps the build with 10 ms slices until it is ready (gives up after 90 s rather than freezing). `__dm.ascend(true)` builds synchronously (QA only).

**Cinematic** (2.4 s of real time, game clock x0.35, input locked, hero invulnerable for its duration + 0.5 s): zoom x5, FOV +10 degrees, rings, white flash; the swap happens at t = 1.7 s at the flash peak.

**Swap** - (1) dispose the old tier (entities, world group, env map, shadow map), (2) `activateTierKinds`, attach the new world + group, (3) clear FX pools, (4) rebase monsters, (5) camera arm continuity,
`applyQuality`, `hud.tierChanged`, (6) score bonus, banner. Measured swap function: 1.3-4 ms; the first `Entities.update` of the new world 45-55 ms and the first render after the swap +140 ms GPU time on mobile quality (all software GL).

**Rebasing** (`rebaseAll`): hero `R_new = rStart_new * clamp(R_old / rAsc_old, 1, 1.3)`; every mass-valued field (`massTarget, wound, wasted, healed, startMass`) is scaled by `(R_new/R_old)^3`, state/cooldowns reset;
the hero gets back half of the open wound + a quarter of the loss vs. its peak. Rivals: `R = max(rStart * clamp(R/rAsc, 0.3, 1.3), floor * hero.R, 0.8 rStart)` with floors easy 0.30, normal 0.55, hard 0.75, brutal 0.90 (`FLOOR_RATIO`). The absolute minimum is 0.8 rStart because `Monster` clamps its
mass to >= 0.5 `startMass` (R >= 0.794 rStart); the hero floors only bind once the hero is bigger than that, so in practice easy / normal rivals often start at 0.6-0.8 of the hero's radius, not at the nominal floor.
Rivals get the next spawn slots and a fresh `Brain` goal state.

**HUD** (`tierui.js` + ui.js hunks): a chip (tier name) with 6 progress dots, displayed height `g.dispH(R)` through `fmtDispLen` (m, km, million km, AU, ly, ..., "the observable universe"),
"Eats up to X" (eat window x `dispScale`), comparisons (`compareBig`: Burj Khalifa ... the Moon, Earth, the Sun, the Milky Way ...), the % bar shows `max(world %, growthProgress)`.
Phone: chip text `short`/name, 9 px, dots under the chip, long heights get `l1/l2` font classes. All text goes through `SIZE.h` hooks in util.js, so tier 0 output is byte-identical to BASE3.

**Rules** - Solo victory = >= 90 % mass at the *final reachable* tier (`g.tier >= scale.last`); free/duel never end by victory on a tier below the last; timers: Solo 15/20/30*/45/60 (20 when reach = city and the timer is untouched), Free adds None/5/8, Duel 5/8*/12/20/None.
End screen lists per-tier stats (`scale.summary()`: tier, name, time, items, score, % eaten) and "Scale reached".

**Public hooks**: `g.tier`, `g.tierDef`, `g.scale` (TierRuntime: `tier, last, pre, cin, stats, swapMs, lastSwap, log`), `g.dispH(R)`, `g.zoomK`, `window.__dm.ascend(force = false, {instant = false})`
(force skips the trigger conditions; `instant` skips the cinematic and swaps at once - tests only).

### Hooks in shared files (all tagged `// ---- SCALE ----`)
`game.js` (state, `build`: configure + `buildStart`, `step`: cinematic clock / input lock / zoom, camera arm + FOV, `worldPct` / victory / `end`: tierInfo, `dispH`, `ascend`),
`monster.js` (`collideEntities`: `passable`, `blockS`, the anti-softlock ghost: if the hero makes no headway for 1.5 s against blockers on a tier >= 1 it walks through them for 1.6 s),
`entities.js` (`tierDyn` fall-through for `ai:'drift'`), `kinds.js` (`def` export, lazy per-kind build, tier kinds not in `KIND_LIST`), `util.js` (`SIZE` formatting hooks), `ui.js` (menu "World scale", timers, HUD size strings, end screen), `feel.js` (banner/chip/rebase), `main.js` (`?tier=`, `?reach=`).

## 10. Performance budgets (mobile = `?q=mobile`, phone class)

* Draw calls <= ~250, <= 300 k triangles in the main pass in a 4-monster scene (entity batches are per kind; the mobile visible-set cull `ents.view` limits instances).
  Measured (software GL, `tools/t_budget.js`): T1 248 calls / 573 k tris (over the goal; City 82 k, Town 63 k, Village 52 k, Boat 36 k are the spenders), T2-T5 240-250 calls / 240-270 k tris, T0 classic 176 / 211 k at the start, 563 / 829 k at R = 22 (unchanged code path).
* Pregen slices: <= ~12 ms target. Measured mobile (software GL): world/heights/populate/commit <= 12 ms, visuals (env map) 22-26 ms, warm <= 36 ms (shader compile + texture upload are synchronous without `KHR_parallel_shader_compile`).
* No per-frame allocations in hot loops (placers return a shared `ctx.tmpPt`; drift is allocation-free), no GPU leaks (the swap frees geometry, textures, render targets, shadow map; `t_rules leak` shows the same geometry/texture count after 4 start -> ascend -> restart -> quit cycles).
* Gate expensive visuals behind `this.Q` (`g.Q.fpsCap` = mobile, `Q.entCull`, `Q.shadow`, `Q.waterSeg`, `Q.terrainLod`).

## 11. Pace targets (human2 bot, time to R = rAsc; casual ~1.4x)

| tier | target | human2 measured (mean of 4 seeds; software sim) | casual (size-blind) / casual2 (size-aware) | main lever |
|---|---|---|---|---|
| T0 | 11-13 min | 454 s to R=30; BASE3 465 s on the same harness (ratio 0.98) | 659 s (1.41x) / erratic (bot gets stuck on big buildings; existing T0 behaviour) | untouched |
| T1 | 5 min | 284 s (250-303) | 590 s (2.1x) / 248 s (0.9x) | `landR`, `massMul` |
| T2 | 4.5 min | 283 s (240-326) | 855 s (3.2x) / 381 s (1.3x) | `landR` |
| T3 | 4 min | 235 s (194-269) | 551 s (2.4x) / 269 s (1.1x) | `landR`, `margin` |
| T4 | 3.5 min | 227 s (216-254) | 569 s (2.5x) / 225 s (1.0x) | `landR` |
| T5 | 3 min (to R = 34) | 196 s (185-219) | 421 s (2.1x) / 150 s (0.8x) | `landR` |

The two casual proxies bracket the casual-human target (~1.4x): `casual` (nearest-first, size blind, 45-140 m search radius) is far too dumb for tier worlds - their supply is size-distributed, so it eats mostly tiny things -
and `casual2` (nearest-first but prefers the bigger edible things) is a bit too clever. A real casual player lies in between; use both when retuning. (`--bot casual2` in `pace.js`.)

Pace is *supply / travel limited*, not governor-limited: it scales ~linearly with the world radius for uniform placement. To retune: change `landR` (and `E` with it), then `margin` / `massMul`, then re-run `supply_check` + `pace`.

## 12. Tools (all under `tools/`, ONE Chromium at a time, port 8609, `NODE_PATH=/opt/node22/lib/node_modules`)

| tool | what |
|---|---|
| `supply_check.js [tier / all] [seed] [--kinds] [--rows N]` | node-only: entity counts, mass per kind, size-bin gaps, supply table, local supply at spawns (`--import ./tools/node_hooks.mjs`); exit 1 on ratio < 1.2 or gaps > 5 % |
| `pace.js --tier N --bot human2 / casual / casual2 --seeds 7,11 [--chain] [--rivals n --skill ..] [--stopR]` | bot pace per tier, `out/pace_*.json` (`mk=` marks R = 3/5/10/20/30) |
| `t_boot.js [tiers]` | boot every tier through `cfg.startTier`, NaN scan, console errors |
| `t_urltier.js` | real URL params `?tier=` / `?reach=` through the menu Start button |
| `t_chain.js [cin]` | chain 0 -> 5 with `__dm.ascend(true)`; memory baseline, swap ms |
| `t_rules.js chain / ends / timers / leak / all` | ascension chain with duel + free rivals (rebasing vs floors), end conditions (reach, victory, 85 %/0.7 rule), menu timers, restart/quit leak check |
| `t_hud.js [desktop / iphone / iphone-land] [tiers]` | screenshots A (play) / B (mid-cinematic) / C (post-swap) + rect overlap / clipping / coverage checks |
| `t_budget.js [medium / mobile]`, `t_tris.js`, `t_pregen.js [tiers] [mobile]`, `t_hitch.js`, `t_firstframe.js`, `t_realswap.js [q] [tier]` | draw calls / triangles per tier; per-stage pregen slices; swap-frame cost; **real (non-sync) pregen -> cinematic -> swap with the GPU drained by a readPixels** so backlog does not pollute CPU slice times |
| `t_look.js`, `t_models.js`, `t_swap.js`, `t_homeland.js`, `t_dbg.js` | look-around shots in a tier, kind contact sheet, post-swap look, homeland eating, state dump at time T |

URL / cfg: `?tier=N` (0-5, start there; implies reach cosmos unless `?reach` is given), `?reach=city|planet|cosmos`, cfg `{reach, startTier}`, QA `window.__dm.ascend(force, {instant})`.

## 13. Gotchas

* Software-GL timings (swiftshader) are relative only; `gl.finish()` does not block in Chrome - drain with `readPixels` when you time CPU slices after real renders (`t_realswap.js`).
* A kind without `{tier: N}` joins every tier and breaks batching; a kind built before its tier is active must not be iterated by `Entities` (the engine handles it, keep `def` calls at module level).
* Placers return a shared point object: copy `x, z` before calling another placer.
* Big kinds need `claim: true`; size ~ 40 m things at `claimK 0.34` keep the world from filling up with touching collision circles (a seed once got the hero walled in by peaks -> `passable`).
* `scatterByMass` never reduces counts below the minimum needed to spend the budget: lowering `landR` without lowering `massBudget` makes the world denser (and pace faster); keep both in step and re-run `supply_check`.
* Rival `cfg` shape is `{ pal: 'gormaul'|'skritch'|'ferrox', diff: 'easy'|'normal'|'hard'|'brutal' }`.
* Everything a tier builds must be disposed by `freeObject` traversal (`world.group`, `pack.grp`): do not keep GL objects outside those groups (the homeland's `dispose()` frees its own).
