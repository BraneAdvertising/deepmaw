// T1 COUNTRY - the tierDef, part 4/4. (Copy this file's structure for a new tier; js/tiers/README.md walks through it.)
//
//   t1_models.js   kinds (def(...,{tier:1}))     t1_world.js   terrain params, land use + site rules (shared generator t12_map.js), helpers
//   t1_paint.js    macro texture painter         t1_homeland.js the old city as a toy island       t12_world.js GroundWorld (water, bridges, wires, lights, drift types)
//
// Ladder numbers (see SPEC): hero local radius R runs 1.4 -> 30 inside the tier (it is "the same game replayed"); the HUD shows dispH(R) = 69 m -> 3 km; at R >= rAsc (or 85 % of the
// country eaten and R >= 0.7 rAsc) the engine ascends to tier 2 and this world becomes a toy (T2's homeland is built from THIS world's map: coast, cities, rivers).
import { scatterByMass, TAU, defaultBudget, KINDS } from './kit.js';
import { KEYS } from './t1_models.js';
import { T1_WORLD, carveT1, forestAt, SITE_R } from './t1_world.js';
import { macroT1 } from './t1_paint.js';
import { GroundWorld } from './t12_world.js';
import { fitWeights } from './t12_fit.js';
import * as PL from './t12_place.js';
import { makeHomeland } from './t1_homeland.js';

const FORMAT = {
  id: 1, key: 'country', name: 'COUNTRY', noun: 'country', tagline: 'The sea is a puddle',
  rStart: 1.4, rAsc: 30, dispH0: 276, dispH1: 3000, govMul: 2.0, scoreMul: 3, music: 'country',
  // bright, clear afternoon (day); the default sunset / night are kept but warmer / bluer water
  mood: {
    day: { elev: 40, sunColor: 0xffe9c4, sunI: 3.5, hemiSky: 0xb0d2ff, hemiGround: 0x84765a, hemiI: 1.05, fog: 0xc6deee, skyTop: 0x3584e0, skyHor: 0xd0e6f6, deep: 0x0a5278, shallow: 0x4ccdd0, bloom: 0.2, cloud: 0.7 },
    sunset: { elev: 11, sunColor: 0xffa062, sunI: 4.0, hemiSky: 0x7e92d0, hemiGround: 0x5e4538, fog: 0xe8b090, skyTop: 0x3a52a0, skyHor: 0xffb070, deep: 0x16456a, shallow: 0x6cb0b0, bloom: 0.5 },
    night: { sunI: 1.25, deep: 0x04182a, shallow: 0x1c5068 },
  },
};

// ------------------------------------------------------------------------------------------------------------------------------------------------
// placers: fn(rng, size, ctx) -> {x, z, ...} | null. They return ctx.tmpPt (reused; scatterByMass reads it immediately). pt.site / pt.pts carry extra data to the opts() callbacks.
// ------------------------------------------------------------------------------------------------------------------------------------------------
const { dryLand, atSites, cycleSites, roadsNear, onNetwork, seaNear, onLanes } = PL;
const aroundSites = (ctx, types, spread, pFree = 0.3, hMax = 24) => PL.aroundSites(ctx, types, spread, pFree, hMax, { forest: (x, z) => forestAt(ctx.world, x, z) });
/** open country: lowland, no forest */
const farmland = (ctx, hMax = 12, sl = 0.14) => () => { const w = ctx.world; for (let k = 0; k < 24; k++) { const p = ctx.landPoint(14, sl); if (p && w.heightAt(p.x, p.z) < hMax && forestAt(w, p.x, p.z) < 0.12 && w.waterDist(p.x, p.z) > 3) { p.site = null; return p; } } return null; };
/** forest / hills (rejection on the painted forest cover) */
const woods = (ctx, minF = 0.3) => () => { const w = ctx.world; for (let k = 0; k < 40; k++) { const p = ctx.landPoint(20, 0.55); if (p && forestAt(w, p.x, p.z) > minF && w.waterDist(p.x, p.z) > 2) { p.site = null; return p; } } return ctx.landPoint(20, 0.5); };
const uplands = (ctx, hMin, sl = 0.5) => () => { const w = ctx.world; for (let k = 0; k < 60; k++) { const p = ctx.landPoint(80, sl); if (p && w.heightAt(p.x, p.z) > hMin) { p.site = null; return p; } } return ctx.landPoint(60, sl); };

/** Katamari groups: WHAT sits in each size bin. Ranges overlap so that no bin 0.2 .. 37 m is empty. weight = share of a bin's MASS among the kinds covering it; `want` = object count the
 *  weight is fitted to (site-bound kinds: one object per map site). */
export function groups(ctx) {
  const w = ctx.world, rng = ctx.rng, K = KEYS, S = w.sites, cnt = (t) => (S[t] || []).length;
  const lane = (pts, spd) => ({ drift: { type: 'lane', pts, spd } });
  const wander = (pt, rad, o = {}) => ({ drift: { type: 'wander', home: { x: pt.x, z: pt.z }, rad, ...o } });
  const tmp = { x: 0, z: 0 };
  return [
    { kind: K.car, weight: 1.0, minSize: 0.10, maxSize: 0.55, place: onNetwork(ctx, w.roads, w.roadLen || 0), opts: (s, r, pt) => lane(pt.pts, 1.4 + 1.6 * r.next()) },
    { kind: K.lorry, weight: 0.45, minSize: 0.26, maxSize: 0.75, place: onNetwork(ctx, w.roads, w.roadLen || 0, 2), opts: (s, r, pt) => lane(pt.pts, 1.2 + 1.0 * r.next()) },
    { kind: K.tractor, weight: 0.4, minSize: 0.22, maxSize: 0.6, place: farmland(ctx, 10, 0.12), opts: (s, r, pt) => wander(pt, 8 + s * 6, { keep: 'land', turn: 0.4, spd: 0.25 + 0.25 * r.next() }) },
    { kind: K.flock, weight: 0.8, minSize: 0.10, maxSize: 0.65, place: farmland(ctx, 14, 0.2), opts: (s, r, pt) => wander(pt, 7 + s * 6, { keep: 'land', turn: 0.7 }) },
    { kind: K.tree, weight: 1.6, minSize: 0.10, maxSize: 0.85, place: aroundSites(ctx, ['village', 'town', 'city', 'capital'], 2.4, 0.25, 30) },
    { kind: K.hay, weight: 0.5, minSize: 0.16, maxSize: 0.7, place: farmland(ctx, 10, 0.12) },
    { kind: K.pine, weight: 1.2, minSize: 0.14, maxSize: 1.10, place: woods(ctx, 0.2) },
    { kind: K.cottage, weight: 2.0, minSize: 0.14, maxSize: 1.0, place: aroundSites(ctx, ['village', 'town', 'city', 'harbour'], 2.2, 0.12, 16) },
    { kind: K.herd, weight: 0.8, minSize: 0.24, maxSize: 1.2, place: farmland(ctx, 12, 0.18), opts: (s, r, pt) => wander(pt, 9 + s * 8, { keep: 'land', turn: 0.6 }) },
    { kind: K.boat, weight: 0.8, minSize: 0.30, maxSize: 1.5, place: seaNear(ctx, 8, 220, 2), opts: (s, r, pt) => wander(pt, 40 + 30 * r.next(), { keep: 'sea', turn: 0.5, bob: 0.01 }) },
    { kind: K.farm, weight: 1.2, minSize: 0.45, maxSize: 2.0, place: farmland(ctx, 10, 0.1), claim: true },
    { kind: K.windmill, weight: 0.4, minSize: 0.55, maxSize: 1.6, place: farmland(ctx, 14, 0.14), claim: true },
    { kind: K.wood, weight: 1.8, minSize: 0.55, maxSize: 3.0, place: woods(ctx, 0.35) },
    { kind: K.train, weight: 0.9, minSize: 0.9, maxSize: 3.4, place: onNetwork(ctx, w.rails, w.railLen || 0), opts: (s, r, pt) => lane(pt.pts, 2.2 + 2 * r.next()) },
    { kind: K.village, weight: 2.2, minSize: 1.2, maxSize: 4.6, place: atSites(ctx, 'village'), want: cnt('village') },
    { kind: K.church, weight: 0.5, minSize: 1.2, maxSize: 3.2, place: aroundSites(ctx, ['village', 'town'], 1.0, 0.0, 30), claim: true },
    { kind: K.duck, weight: 0.03, minSize: 2.2, maxSize: 4.4, place: aroundSites(ctx, ['town'], 1.2, 0.0, 30), claim: true, want: 3 },
    { kind: K.lighthouse, weight: 0.1, minSize: 1.8, maxSize: 3.4, place: atSites(ctx, 'lighthouse'), want: cnt('lighthouse') },
    { kind: K.ferry, weight: 1.0, minSize: 1.5, maxSize: 6, place: w.lanes ? onLanes(ctx, 0.7) : seaNear(ctx, 30, 360, 3), opts: (s, r, pt) => pt.pts ? lane(pt.pts, 1.1 + 0.5 * r.next()) : wander(pt, 90 + 60 * r.next(), { keep: 'sea', turn: 0.3, bob: 0.02 }) },
    { kind: K.sam, weight: 0.1, minSize: 1.3, maxSize: 3.0, place: atSites(ctx, 'sam'), want: cnt('sam'), opts: () => ({ drift: { type: 'turret', shot: 'missile', rate: 4.5, range: 38, rangeK: 8, minR: 2.2 } }) },
    { kind: K.tanks, weight: 0.12, minSize: 0.9, maxSize: 2.4, place: roadsNear(ctx, 'milbase', 110), want: cnt('milbase') ? 6 : 0, opts: (s, r, pt) => ({ drift: { type: 'gunlane', pts: pt.pts, spd: 1.2 + 0.8 * r.next(), shot: 'shell', rate: 3.2, range: 26, rangeK: 6, minR: 2.0 } }) },
    { kind: K.windfarm, weight: 1.2, minSize: 2.2, maxSize: 7, place: atSites(ctx, 'windfarm'), want: cnt('windfarm') },
    { kind: K.whales, weight: 0.02, minSize: 3.5, maxSize: 8, place: seaNear(ctx, 120, 420, 8), want: 2, opts: (s, r, pt) => wander(pt, 120, { keep: 'sea', turn: 0.2, bob: 0.05 }) },
    { kind: K.cowart, weight: 0.02, minSize: 4, maxSize: 8, place: farmland(ctx, 10, 0.06), want: 1, claim: true },
    { kind: K.jets, weight: 0.08, minSize: 2.2, maxSize: 5, want: cnt('milbase') * 3, place: cycleSites(ctx, 'milbase'), opts: (s, r, pt) => ({ drift: { type: 'orbit', cx: pt.site.x, cz: pt.site.z, r: 40 + 30 * r.next(), w: (r.next() < 0.5 ? 1 : -1) * (0.22 + 0.1 * r.next()), h: 3.2 + 1.5 * r.next(), a0: r.next() * TAU } }) },
    { kind: K.solar, weight: 0.5, minSize: 6, maxSize: 14, place: atSites(ctx, 'solar'), want: cnt('solar') },
    { kind: K.power, weight: 1.0, minSize: 4, maxSize: 10, place: atSites(ctx, 'power'), want: cnt('power') },
    { kind: K.town, weight: 2.4, minSize: 5, maxSize: 16, place: atSites(ctx, 'town'), want: cnt('town') },
    { kind: K.freighter, weight: 1.0, minSize: 3.5, maxSize: 12, place: w.lanes ? onLanes(ctx, 0.2) : seaNear(ctx, 90, 520, 6), opts: (s, r, pt) => pt.pts ? lane(pt.pts, 0.9 + 0.5 * r.next()) : wander(pt, 140 + 80 * r.next(), { keep: 'sea', turn: 0.2, bob: 0.03 }) },
    { kind: K.warship, weight: 0.15, minSize: 5, maxSize: 13, place: seaNear(ctx, 80, 420, 6), want: 3, opts: (s, r, pt) => ({ drift: { type: 'wgun', home: { x: pt.x, z: pt.z }, rad: 110, keep: 'sea', turn: 0.2, bob: 0.02, shot: 'shell', rate: 4, range: 40, rangeK: 8, minR: 3, muzzle: 2 } }) },
    { kind: K.harbour, weight: 0.9, minSize: 6.5, maxSize: 17, place: atSites(ctx, 'harbour'), want: cnt('harbour'), opts: (s, r, pt) => ({ yaw: pt.site.yaw }) },
    { kind: K.stadium, weight: 0.5, minSize: 6, maxSize: 14, place: atSites(ctx, 'stadium'), want: cnt('stadium') },
    { kind: K.castle, weight: 0.5, minSize: 5.5, maxSize: 13, place: atSites(ctx, 'castle'), want: cnt('castle') },
    { kind: K.ski, weight: 0.5, minSize: 7, maxSize: 16, place: atSites(ctx, 'ski'), want: cnt('ski') },
    { kind: K.dam, weight: 0.45, minSize: 9, maxSize: 24, place: atSites(ctx, 'dam'), want: cnt('dam'), opts: (s, r, pt) => ({ yaw: pt.site.yaw }) },
    { kind: K.refinery, weight: 0.5, minSize: 9, maxSize: 18, place: atSites(ctx, 'refinery'), want: cnt('refinery') },
    { kind: K.nuclear, weight: 0.5, minSize: 10, maxSize: 22, place: atSites(ctx, 'nuclear'), want: cnt('nuclear') },
    { kind: K.themepark, weight: 0.5, minSize: 10, maxSize: 22, place: atSites(ctx, 'themepark'), want: cnt('themepark') },
    { kind: K.milbase, weight: 0.5, minSize: 10, maxSize: 22, place: atSites(ctx, 'milbase'), want: cnt('milbase'), opts: (s, r, pt) => ({ drift: { type: 'turret', shot: 'shell', rate: 3.8, range: 44, rangeK: 8, minR: 2.6, muzzle: 4 } }) },
    { kind: K.airport, weight: 0.5, minSize: 11, maxSize: 26, place: atSites(ctx, 'airport'), want: cnt('airport') },
    { kind: K.city, weight: 2.5, minSize: 14, maxSize: 36, place: atSites(ctx, 'city'), want: cnt('city') },
    { kind: K.capital, weight: 0.5, minSize: 26, maxSize: 40, place: atSites(ctx, 'capital'), want: cnt('capital') },
    { kind: K.peak, weight: 1.8, minSize: 18, maxSize: 42, place: uplands(ctx, 12, 0.6) },
    { kind: K.crag, weight: 0.8, minSize: 6, maxSize: 20, place: uplands(ctx, 8, 0.7) },
  ].filter((g) => g.want === undefined || g.want > 0);
}

/**
 * Starter packs: every coastal (spawn) village gets a hand-placed neighbourhood of exactly the things a hero of radius rStart can eat, so that the first minute never starves
 * whichever village the hero starts at (the Katamari distribution alone leaves ~10 objects within 40 m). ~10 mass units each = the first doubling.
 */
function starterPacks(ctx) {
  const w = ctx.world, rng = ctx.rng, K = KEYS, S = w.sites.spawn || [];
  let mass = 0;   // edible mass (<= ~1.7 m: what the hero of R 1.4 can eat) placed around the current spawn village
  const put = (key, nominal, size, x, z, o = {}) => { if (!o.sea && !dryLand(w, x, z)) return; if (o.sea && w.heightAt(x, z) > -1.5) return; ctx.add(key, x, z, { s: size / nominal, yaw: rng.range(0, TAU), ...o.opts }); if (size <= 1.7) mass += KINDS[key].mass * (size / nominal) ** 3; };
  for (const s of S) {
    mass = 0;
    if (!s) continue; const d0 = Math.hypot(s.x, s.z) || 1, out = { x: s.x / d0, z: s.z / d0 };   // unit vector towards the sea
    const ring = (r0, r1) => { const t = rng.range(0, TAU), r = rng.range(r0, r1); return [s.x + Math.cos(t) * r, s.z + Math.sin(t) * r]; };
    for (let i = 0; i < 6; i++) { const [x, z] = ring(3, 15); put(K.cottage, 0.3, rng.range(0.35, 0.9), x, z); }
    for (let i = 0; i < 4; i++) { const [x, z] = ring(9, 26); put(K.farm, 0.8, rng.range(0.9, 1.65), x, z); }
    for (let i = 0; i < 3; i++) { const [x, z] = ring(10, 30); put(K.wood, 1.0, rng.range(0.9, 1.6), x, z); }
    for (let i = 0; i < 8; i++) { const [x, z] = ring(4, 22); put(i % 3 ? K.tree : K.pine, i % 3 ? 0.28 : 0.4, rng.range(0.3, 0.8), x, z); }
    for (let i = 0; i < 3; i++) { const [x, z] = ring(8, 28); put(K.hay, 0.26, rng.range(0.35, 0.6), x, z); }
    for (let i = 0; i < 2; i++) { const [x, z] = ring(10, 28); put(K.herd, 0.45, rng.range(0.6, 1.1), x, z, { opts: { drift: { type: 'wander', home: { x, z }, rad: 12, keep: 'land', turn: 0.6 } } }); }
    for (let i = 0; i < 2; i++) { const [x, z] = ring(8, 24); put(K.flock, 0.22, rng.range(0.35, 0.6), x, z, { opts: { drift: { type: 'wander', home: { x, z }, rad: 8, keep: 'land', turn: 0.7 } } }); }
    { const [x, z] = ring(12, 24); put(K.tractor, 0.3, rng.range(0.4, 0.55), x, z, { opts: { drift: { type: 'wander', home: { x, z }, rad: 8, keep: 'land', turn: 0.4, spd: 0.3 } } }); }
    for (let i = 0; i < 3; i++) { const x = s.x + out.x * rng.range(38, 70) + out.z * rng.range(-20, 20), z = s.z + out.z * rng.range(38, 70) - out.x * rng.range(-20, 20); put(K.boat, 0.55, rng.range(0.6, 1.2), x, z, { sea: true, opts: { drift: { type: 'wander', home: { x, z }, rad: 25, keep: 'sea', turn: 0.5, bob: 0.01 } } }); }
    // top-up (the first doubling needs ~10 mass units; dry land is scarce on thin beaches)
    for (let i = 0; i < 120 && mass < 13; i++) { const [x, z] = ring(5, 34), q = i % 3; if (q === 0) put(K.farm, 0.8, rng.range(0.9, 1.65), x, z); else if (q === 1) put(K.wood, 1.0, rng.range(0.9, 1.6), x, z); else put(K.cottage, 0.3, rng.range(0.5, 0.9), x, z); }
    // cars on the nearest road
    let best = null, bd = 45; for (const r of w.roads) for (let q = 0; q < r.pts.length; q += 2) { const d = Math.hypot(r.pts[q].x - s.x, r.pts[q].z - s.z); if (d < bd) { bd = d; best = r; } }
    if (best) { if (!best.rev) best.rev = best.pts.slice().reverse(); for (let i = 0; i < 4; i++) { const p = best.pts[Math.floor(rng.next() * best.pts.length)]; put(K.car, 0.2, rng.range(0.22, 0.5), p.x, p.z, { opts: { drift: { type: 'lane', pts: i & 1 ? best.pts : best.rev, spd: 1.4 + 1.6 * rng.next() } } }); } }
  }
}

/** one pylon per power-line node (the wires are drawn by GroundWorld.buildWires between them); light kinds (massMul 0.6) */
function pylons(ctx) {
  const w = ctx.world, S = w.pylonS ?? 1; for (const pl of w.plines || []) for (const p of pl.pts) if (w.heightAt(p.x, p.z) > 0.5) ctx.add(KEYS.pylon, p.x, p.z, { s: S, yaw: p.yaw });
}

export const T1 = {
  ...FORMAT,
  nowEdible: ['Houses', 'Trees', 'Cars', 'Boats'],
  world: { ...T1_WORLD, carve: carveT1, macroGen: macroT1, ground: { lights: true, fogK: 1, glowK: 1 } },
  massBudget: (game) => defaultBudget(T1, 2.4),
  createWorld(game, cfg, rng) {
    const Q = (game && game.Q) || {};
    return new GroundWorld(cfg.seed, T1, { mood: cfg.mood, sunAz: undefined, waterSeg: Q.waterSeg, terrainLod: Q.terrainLod, lowRes: !!Q.fpsCap, macroSize: Q.fpsCap ? 1024 : 2048 });
  },
  *populateGen(game, ctx) {
    const w = ctx.world, mob = !!(game && game.Q && game.Q.fpsCap); ctx.sLo = mob ? 1.05 : 0.26;   // nothing smaller than ~20 cm (displayed ~4 m): specks are noise to the eye and to the entity budget (phones: ~3.5k entities)
    for (const t of Object.keys(w.sites)) for (const s of w.sites[t]) if (s && t !== 'spawn' && SITE_R[t]) ctx.claim(s.x, s.z, SITE_R[t] * 1.25);   // keep the open-land placers off the site footprints
    starterPacks(ctx); pylons(ctx); yield;
    const G = groups(ctx); fitWeights(G, ctx.budget - ctx.mass, ctx.sLo, ctx.sHi, 1.9);
    yield* scatterByMass(ctx, G.filter((g) => g.weight > 0), ctx.budget - ctx.mass, { alpha: 1.9 });
  },
  /** n start positions {x,z,yaw,ang}: the dry beach next to the coastal villages (they sit every 30 degrees; 1..4 monsters are spread evenly from the rounded base angle) */
  spawns(game, world, n) {
    const step = TAU / 12, a0 = Math.round((game.a0 ?? 0.4) / step) * step, out = [];
    for (let i = 0; i < n; i++) {
      const a = a0 + (i * TAU) / n, k = ((Math.round(a / step) % 12) + 12) % 12, s = world.sites.spawn[k]; let x, z;
      if (s && s.sp) { x = s.sp.x; z = s.sp.z; } else { const p = world.findSpawn(a, world.coastR(a) - 30); x = p ? p.x : Math.cos(a) * (world.coastR(a) - 40); z = p ? p.z : Math.sin(a) * (world.coastR(a) - 40); }
      out.push({ x, z, yaw: Math.atan2(-x, -z), ang: a });
    }
    return out;
  },
  homeland(game, oldWorld, oldCity, pack) { return makeHomeland(game, oldWorld, oldCity, pack, T1); },
};
T1.kinds = Object.values(KEYS).map((k) => KINDS[k].name);
