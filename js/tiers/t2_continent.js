// T2 CONTINENT - the tierDef, part 5/5 (same structure as t1_country.js; js/tiers/README.md walks through it).
//
//   t2_models.js  kinds    t2_world.js  terrain ranges, climate bands, countries, site rules (shared generator t12_map.js)    t2_paint.js  macro texture + emissive map
//   t2_homeland.js the whole T1 country as a toy (a miniature of THAT run's coast / cities)    t12_world.js GroundWorld    t12_place.js / t12_fit.js shared placers / weight fitting
//
// Ladder (hero local radius 1.4 -> 30; HUD 3 km -> 300 km): dot-cluster villages, herds, forests, wind farms and fishing fleets first; then cities, airports, nuclear plants, naval bases, long
// trains and storms; at the end metropolises, volcanoes, mountain ranges, the space port, carrier groups, silo fields, dunes, jungle canopy, glaciers, pyramids.
import { scatterByMass, TAU, defaultBudget, KINDS } from './kit.js';
import { KEYS } from './t2_models.js';
import { T2_WORLD, SITE_R, Z, carveT2, zoneOf, forestAt } from './t2_world.js';
import { macroT2, lightsT2 } from './t2_paint.js';
import { GroundWorld } from './t12_world.js';
import { fitWeights } from './t12_fit.js';
import * as PL from './t12_place.js';
import { makeHomeland2 } from './t2_homeland.js';

const FORMAT = {
  id: 2, key: 'continent', name: 'CONTINENT', noun: 'continent', tagline: 'Whole countries are patchwork',
  rStart: 1.4, rAsc: 30, dispH0: 5914, dispH1: 300000, govMul: 2.6, scoreMul: 9, music: 'continent',
  // a hazier, lower-sun, more saturated world than the country: warm light, cool haze
  mood: {
    day: { elev: 30, sunColor: 0xffdcae, sunI: 3.3, hemiSky: 0x9cbcf0, hemiGround: 0x8c7a58, hemiI: 1.0, fog: 0xc2d0e2, skyTop: 0x3c70c4, skyHor: 0xd8e0ea, deep: 0x0a4878, shallow: 0x38b6c8, bloom: 0.3, cloud: 1.0 },
    sunset: { elev: 8, sunColor: 0xff9658, sunI: 4.0, hemiSky: 0x7a8cd0, hemiGround: 0x5e4538, fog: 0xe4a284, skyTop: 0x34469a, skyHor: 0xffa468, deep: 0x123f6a, shallow: 0x5ca8b0, bloom: 0.55 },
    night: { sunI: 1.2, deep: 0x04182c, shallow: 0x184c68 },
  },
};

const { dryLand, atSites, cycleSites, roadsNear, onNetwork, seaNear, onLanes, onAirways, landWhere } = PL;
const aroundSites = (ctx, types, spread, pFree = 0.3, hMax = 24) => PL.aroundSites(ctx, types, spread, pFree, hMax, { forest: (x, z) => forestAt(ctx.world, x, z) });
const zset = (...z) => { const s = new Set(z); return (w, x, z2) => s.has(zoneOf(w.map, x, z2)); };
/** land point inside the climate zones `zs`; fMin / fMax bound the painted forest cover, hMax the altitude */
const inZone = (ctx, zs, o = {}) => { const w = ctx.world, f = zset(...zs); return landWhere(ctx, (x, z) => f(w, x, z) && w.heightAt(x, z) < (o.hMax ?? 30) && forestAt(w, x, z) >= (o.fMin ?? 0) && forestAt(w, x, z) <= (o.fMax ?? 1) && w.waterDist(x, z) > 2, o.inl ?? 10, o.sl ?? 0.35, o.tries ?? 80); };
/** points on the mountain-range spines (h > hMin), with the spine direction as pt.yaw */
const onRanges = (ctx, hMin = 6) => () => {
  const w = ctx.world, rl = w._ranges; if (!rl) return null; const rng = ctx.rng;
  for (let k = 0; k < 40; k++) { const rg = rl[Math.floor(rng.next() * rl.length)], i = Math.floor(rng.next() * (rg.pts.length - 1)), t = rng.next(), a = rg.pts[i], b = rg.pts[i + 1], x = a[0] + (b[0] - a[0]) * t + (rng.next() - 0.5) * rg.wid * 0.5, z = a[1] + (b[1] - a[1]) * t + (rng.next() - 0.5) * rg.wid * 0.5; if (w.heightAt(x, z) > hMin && Math.hypot(x, z) < w.limit * 0.9) { ctx.tmpPt.x = x; ctx.tmpPt.z = z; ctx.tmpPt.site = null; ctx.tmpPt.yaw = Math.atan2(b[0] - a[0], b[1] - a[1]); return ctx.tmpPt; } }
  return null;
};

/** Katamari groups (see t1_country.js): ranges overlap so that no bin 0.2 .. 37 m is empty; `want` = site-bound counts the weights are fitted to. */
export function groups(ctx) {
  const w = ctx.world, K = KEYS, S = w.sites, cnt = (t) => (S[t] || []).length;
  const lane = (pts, spd, h = 0) => ({ drift: { type: 'lane', pts, spd, h } });
  const wander = (pt, rad, o = {}) => ({ drift: { type: 'wander', home: { x: pt.x, z: pt.z }, rad, ...o } });
  const land = (rad, spd) => (s, r, pt) => wander(pt, rad + s * 6, { keep: 'land', turn: 0.6, spd });
  const MET = ['metro', 'city', 'town', 'village'];
  return [
    { kind: K.traffic, weight: 0.7, minSize: 0.22, maxSize: 0.9, place: onNetwork(ctx, w.roads, w.roadLen || 0), opts: (s, r, pt) => lane(pt.pts, 1.6 + 1.6 * r.next()) },
    { kind: K.acacia, weight: 0.6, minSize: 0.22, maxSize: 1.3, place: inZone(ctx, [Z.SAVANNA, Z.STEPPE], { fMax: 0.5 }) },
    { kind: K.herd, weight: 0.9, minSize: 0.3, maxSize: 1.2, place: inZone(ctx, [Z.SAVANNA, Z.STEPPE, Z.FARM], { fMax: 0.3 }), opts: land(9, 0.4) },
    { kind: K.camels, weight: 0.35, minSize: 0.5, maxSize: 1.6, place: inZone(ctx, [Z.DESERT, Z.STEPPE]), opts: land(14, 0.3) },
    { kind: K.penguins, weight: 0.3, minSize: 0.3, maxSize: 1.4, place: inZone(ctx, [Z.SNOW, Z.TUNDRA, Z.BEACH], { inl: 6 }), opts: land(6, 0.1) },
    { kind: K.hamlet, weight: 1.5, minSize: 0.4, maxSize: 2.4, place: aroundSites(ctx, MET.concat('harbour'), 2.4, 0.1, 30) },
    { kind: K.forest, weight: 1.3, minSize: 0.5, maxSize: 4.4, place: inZone(ctx, [Z.FOREST, Z.FARM, Z.JUNGLE, Z.SAVANNA], { fMin: 0.3, hMax: 40, sl: 0.55 }) },
    { kind: K.taiga, weight: 1.1, minSize: 0.5, maxSize: 4.8, place: inZone(ctx, [Z.TAIGA, Z.TUNDRA, Z.ROCK], { fMin: 0.3, hMax: 45, sl: 0.55 }) },
    { kind: K.fleet, weight: 0.8, minSize: 0.4, maxSize: 3.2, place: seaNear(ctx, 8, 220, 2), opts: (s, r, pt) => wander(pt, 40 + 30 * r.next(), { keep: 'sea', turn: 0.5, bob: 0.01 }) },
    { kind: K.eleph, weight: 0.5, minSize: 0.8, maxSize: 2.8, place: inZone(ctx, [Z.SAVANNA, Z.JUNGLE, Z.DESERT], { fMax: 0.7 }), opts: land(12, 0.3) },
    { kind: K.windfarm, weight: 1.0, minSize: 1.4, maxSize: 5.4, place: atSites(ctx, 'windfarm'), want: cnt('windfarm') },
    { kind: K.freight, weight: 0.9, minSize: 1.4, maxSize: 5.5, place: onNetwork(ctx, w.rails, w.railLen || 0), opts: (s, r, pt) => lane(pt.pts, 2.2 + 1.6 * r.next()) },
    { kind: K.town, weight: 2.0, minSize: 3.0, maxSize: 8, place: atSites(ctx, 'town'), want: cnt('town') },
    { kind: K.solar, weight: 0.5, minSize: 4, maxSize: 11, place: atSites(ctx, 'solar'), want: cnt('solar') },
    { kind: K.oil, weight: 0.5, minSize: 3.5, maxSize: 9, place: atSites(ctx, 'oil'), want: cnt('oil') },
    { kind: K.airliner, weight: 0.5, minSize: 1.8, maxSize: 7.5, place: onAirways(ctx), opts: (s, r, pt) => lane(pt.pts, 5 + 4 * r.next(), 0.5 + 0.55 * s) },
    { kind: K.whales, weight: 0.03, minSize: 3.5, maxSize: 9, place: seaNear(ctx, 90, 380, 8), want: 3, opts: (s, r, pt) => wander(pt, 120, { keep: 'sea', turn: 0.2, bob: 0.05 }) },
    { kind: K.cargo, weight: 0.4, minSize: 3.5, maxSize: 13, place: w.lanes ? onLanes(ctx, 0.2) : seaNear(ctx, 90, 520, 6), opts: (s, r, pt) => pt.pts ? lane(pt.pts, 1.0 + 0.6 * r.next()) : wander(pt, 140, { keep: 'sea', turn: 0.2 }) },
    { kind: K.port, weight: 0.9, minSize: 5.5, maxSize: 13, place: atSites(ctx, 'harbour'), want: cnt('harbour'), opts: (s, r, pt) => ({ yaw: pt.site.yaw }) },
    { kind: K.mesa, weight: 0.6, minSize: 3.5, maxSize: 14, place: inZone(ctx, [Z.DESERT, Z.STEPPE, Z.SAVANNA], { hMax: 40, sl: 0.4 }) },
    { kind: K.navalbase, weight: 0.5, minSize: 7, maxSize: 15, place: atSites(ctx, 'navalbase'), want: cnt('navalbase'), opts: (s, r, pt) => ({ yaw: pt.site.yaw, drift: { type: 'turret', shot: 'shell', rate: 3.8, range: 42, rangeK: 8, minR: 2.8, muzzle: 2.4 } }) },
    { kind: K.army, weight: 0.12, minSize: 1.8, maxSize: 5.5, place: roadsNear(ctx, 'milbase', 140), want: cnt('milbase') ? 6 : 0, opts: (s, r, pt) => ({ drift: { type: 'gunlane', pts: pt.pts, spd: 1.2 + 0.8 * r.next(), shot: 'shell', rate: 3.4, range: 28, rangeK: 6, minR: 2.2 } }) },
    { kind: K.airwing, weight: 0.1, minSize: 3.5, maxSize: 10, want: cnt('milbase') * 2 + cnt('airport'), place: cycleSites(ctx, ['milbase', 'airport']), opts: (s, r, pt) => ({ drift: { type: 'orbit', cx: pt.site.x, cz: pt.site.z, r: 50 + 40 * r.next(), w: (r.next() < 0.5 ? 1 : -1) * (0.2 + 0.08 * r.next()), h: 0.6 + 0.5 * s, a0: r.next() * TAU } }) },
    { kind: K.storm, weight: 0.14, minSize: 4, maxSize: 16, place: () => { const p = ctx.landPoint(0, 1); if (!p) return null; p.site = null; return p; }, opts: (s, r, pt) => ({ drift: { type: 'swirl', home: { x: pt.x, z: pt.z }, rad: 170 + 80 * r.next(), spd: 1.2 + 1.2 * r.next(), spin: (r.next() < 0.5 ? 1 : -1) * (0.3 + 0.3 * r.next()), turn: 0.4 } }) },
    { kind: K.megabridge, weight: 0.4, minSize: 12, maxSize: 30, place: atSites(ctx, 'megabridge'), want: cnt('megabridge'), opts: (s, r, pt) => ({ yaw: pt.site.yaw }) },
    { kind: K.city, weight: 2.2, minSize: 7, maxSize: 17, place: atSites(ctx, 'city'), want: cnt('city') },
    { kind: K.airport, weight: 0.5, minSize: 7.5, maxSize: 16, place: atSites(ctx, 'airport'), want: cnt('airport'), opts: (s, r, pt) => ({ yaw: pt.site.yaw }) },
    { kind: K.nuclear, weight: 0.5, minSize: 6, maxSize: 13, place: atSites(ctx, 'nuclear'), want: cnt('nuclear') },
    { kind: K.silo, weight: 0.5, minSize: 8, maxSize: 17, place: atSites(ctx, 'silo'), want: cnt('silo'), opts: () => ({ drift: { type: 'turret', shot: 'missile', rate: 4.2, range: 44, rangeK: 8, minR: 2.6, muzzle: 6 } }) },
    { kind: K.dam, weight: 0.45, minSize: 12, maxSize: 28, place: atSites(ctx, 'dam'), want: cnt('dam'), opts: (s, r, pt) => ({ yaw: pt.site.yaw }) },
    { kind: K.pyramids, weight: 0.4, minSize: 8, maxSize: 18, place: atSites(ctx, 'pyramids'), want: cnt('pyramids') },
    { kind: K.dunes, weight: 0.9, minSize: 8, maxSize: 28, place: inZone(ctx, [Z.DESERT], { hMax: 20, sl: 0.3 }) },
    { kind: K.jungle, weight: 0.9, minSize: 6, maxSize: 26, place: inZone(ctx, [Z.JUNGLE], { hMax: 30, sl: 0.45 }) },
    { kind: K.glacier, weight: 0.4, minSize: 10, maxSize: 26, place: atSites(ctx, 'glacier'), want: cnt('glacier'), opts: (s, r, pt) => ({ yaw: Math.atan2(-pt.site.x, -pt.site.z) }) },
    { kind: K.volcano, weight: 0.45, minSize: 14, maxSize: 32, place: atSites(ctx, 'volcano'), want: cnt('volcano') },
    { kind: K.volcano, weight: 0.3, minSize: 14, maxSize: 30, place: onRanges(ctx, 16), opts: (s, r, pt) => ({ yaw: r.next() * TAU }) },
    { kind: K.glacier, weight: 0.3, minSize: 10, maxSize: 26, place: inZone(ctx, [Z.SNOW, Z.ROCK], { hMax: 70, sl: 0.5 }), opts: (s, r, pt) => ({ yaw: r.next() * TAU }) },
    { kind: K.carrier, weight: 0.15, minSize: 10, maxSize: 22, place: seaNear(ctx, 70, 380, 8), want: 3, opts: (s, r, pt) => ({ drift: { type: 'wgun', home: { x: pt.x, z: pt.z }, rad: 100, keep: 'sea', turn: 0.2, bob: 0.02, shot: 'missile', rate: 4.6, range: 46, rangeK: 8, minR: 3, muzzle: 3 } }) },
    { kind: K.spaceport, weight: 0.4, minSize: 16, maxSize: 30, place: atSites(ctx, 'spaceport'), want: cnt('spaceport') },
    { kind: K.metro, weight: 3.0, minSize: 20, maxSize: 37, place: atSites(ctx, 'metro'), want: cnt('metro') },
    { kind: K.range, weight: 0.3, minSize: 22, maxSize: 38, place: onRanges(ctx, 10), opts: (s, r, pt) => ({ yaw: pt.yaw }) },
  ].filter((g) => g.want === undefined || g.want > 0);
}

/**
 * Starter packs (see t1_country.js): a neighbourhood the hero of radius rStart can eat around every coastal (spawn) village, climate-aware: savanna herds / acacias / elephants, desert camels,
 * penguins on the ice, taiga clumps, forests everywhere else; hamlets, traffic and fishing boats always. ~11 mass units each = the first doubling.
 */
function starterPacks(ctx) {
  const w = ctx.world, rng = ctx.rng, K = KEYS, S = w.sites.spawn || [];
  const put = (key, nominal, size, x, z, o = {}) => { if (!o.sea && !dryLand(w, x, z)) return; if (o.sea && w.heightAt(x, z) > -1.5) return; ctx.add(key, x, z, { s: size / nominal, yaw: rng.range(0, TAU), ...o.opts }); };
  for (const s of S) {
    if (!s) continue; const d0 = Math.hypot(s.x, s.z) || 1, out = { x: s.x / d0, z: s.z / d0 }, zn = zoneOf(w.map, s.x, s.z);
    const ring = (r0, r1) => { const t = rng.range(0, TAU), r = rng.range(r0, r1); return [s.x + Math.cos(t) * r, s.z + Math.sin(t) * r]; };
    const wanderAt = (x, z, rad, spd) => ({ drift: { type: 'wander', home: { x, z }, rad, keep: 'land', turn: 0.6, spd } });
    let mass = 0; const m3 = (key, nominal, size) => KINDS[key].mass * (size / nominal) ** 3;
    const add = (key, nominal, size, x, z, o) => { if (!o || !o.sea) { if (!dryLand(w, x, z)) return; } put(key, nominal, size, x, z, o); if (size <= 1.7) mass += m3(key, nominal, size); };   // only what the hero (R 1.4, eats up to ~1.75 m) can eat counts
    for (let i = 0; i < 8; i++) { const [x, z] = ring(3, 18); add(K.hamlet, 1.3, rng.range(0.6, 1.25), x, z); }
    const cold = zn === Z.TAIGA || zn === Z.TUNDRA || zn === Z.SNOW;
    for (let i = 0; i < 4; i++) { const [x, z] = ring(9, 28); add(cold ? K.taiga : K.forest, 2.4, rng.range(0.8, 1.65), x, z); }
    // climate fillers until the pack holds ~12 mass units (the first doubling needs ~10)
    const fill = zn === Z.DESERT ? [[K.camels, 1.3, 0.8, 1.4, 12, 0.3], [K.herd, 0.55, 0.5, 0.9, 12, 0.4], [K.forest, 2.4, 0.9, 1.5, 0, 0]] : cold || zn === Z.BEACH ? [[K.penguins, 0.8, 0.7, 1.2, 6, 0.1], [K.taiga, 2.4, 1.0, 1.8, 0, 0], [K.herd, 0.55, 0.5, 0.9, 12, 0.4]] : [[K.eleph, 1.7, 0.9, 1.5, 14, 0.3], [K.herd, 0.55, 0.5, 0.9, 12, 0.4], [K.acacia, 0.8, 0.5, 1.0, 0, 0]];
    for (let i = 0; i < 160 && mass < 13.5; i++) { const f = fill[i % fill.length], [x, z] = ring(5, 34); add(f[0], f[1], rng.range(f[2], f[3]), x, z, f[4] ? { opts: wanderAt(x, z, f[4], f[5]) } : undefined); }
    for (let i = 0; i < 3; i++) { const x = s.x + out.x * rng.range(38, 70) + out.z * rng.range(-20, 20), z = s.z + out.z * rng.range(38, 70) - out.x * rng.range(-20, 20); put(K.fleet, 2.6, rng.range(0.7, 1.3), x, z, { sea: true, opts: { drift: { type: 'wander', home: { x, z }, rad: 25, keep: 'sea', turn: 0.5, bob: 0.01 } } }); }
    let best = null, bd = 45; for (const r of w.roads) for (let q = 0; q < r.pts.length; q += 2) { const d = Math.hypot(r.pts[q].x - s.x, r.pts[q].z - s.z); if (d < bd) { bd = d; best = r; } }
    if (best) { if (!best.rev) best.rev = best.pts.slice().reverse(); for (let i = 0; i < 4; i++) { const p = best.pts[Math.floor(rng.next() * best.pts.length)]; put(K.traffic, 0.4, rng.range(0.4, 0.8), p.x, p.z, { opts: { drift: { type: 'lane', pts: i & 1 ? best.pts : best.rev, spd: 1.6 + 1.6 * rng.next() } } }); } }
  }
}

export const T2 = {
  ...FORMAT,
  nowEdible: ['Villages', 'Herds', 'Forests', 'Boats'],
  world: { ...T2_WORLD, carve: carveT2, macroGen: macroT2, ground: { lights: true, lightsFn: lightsT2, fogK: 1.4, glowK: 0.85, water: { deep: 0x1c6aa4, shallow: 0x5cb6cc, alpha: 0.92 } } },
  massBudget: (game) => defaultBudget(T2, 2.4),
  createWorld(game, cfg, rng) {
    const Q = (game && game.Q) || {};
    return new GroundWorld(cfg.seed, T2, { mood: cfg.mood, sunAz: undefined, waterSeg: Q.waterSeg, terrainLod: Q.terrainLod, lowRes: !!Q.fpsCap, macroSize: Q.fpsCap ? 1024 : 2048 });
  },
  *populateGen(game, ctx) {
    const w = ctx.world, mob = !!(game && game.Q && game.Q.fpsCap); ctx.sLo = mob ? 0.95 : 0.26;
    for (const t of Object.keys(w.sites)) for (const s of w.sites[t]) if (s && t !== 'spawn' && SITE_R[t]) ctx.claim(s.x, s.z, SITE_R[t] * 1.25);
    starterPacks(ctx); yield;
    const G = groups(ctx); fitWeights(G, ctx.budget - ctx.mass, ctx.sLo, ctx.sHi, 1.9);
    yield* scatterByMass(ctx, G.filter((g) => g.weight > 0), ctx.budget - ctx.mass, { alpha: 1.9 });
  },
  /** n start positions {x,z,yaw,ang}: the dry beach next to the coastal villages (they sit every 30 degrees; 1..4 monsters are spread evenly from the rounded base angle) */
  // integration (verifier t12-v1-D2): giant passable features (jungle canopy, dunes, storms) used to land on a start spot and hide the hero on a green wall
  keepOut(ctx, x, z, s) {
    const S = ctx.world.sites && ctx.world.sites.spawn; if (!S) return false; const r = 16 + s * 1.2;
    for (let i = 0; i < S.length; i++) { const q = S[i] && S[i].sp; if (!q) continue; const dx = x - q.x, dz = z - q.z; if (dx * dx + dz * dz < r * r) return true; }
    return false;
  },
  spawns(game, world, n) {
    const step = TAU / 12, a0 = Math.round((game.a0 ?? 0.4) / step) * step, out = [], used = new Set(), m = world.map;
    // a third of the coast lies in the polar band (snow / tundra shore): starts walk along the coast to the nearest temperate village instead (every monster gets its own)
    const cold = (s) => { if (!s || !s.sp || !m || !m.T) return false; const i = Math.min(m.n - 1, Math.max(0, Math.round((s.sp.x + m.E) / m.C))), j = Math.min(m.n - 1, Math.max(0, Math.round((s.sp.z + m.E) / m.C))); return m.T[j * m.n + i] < 0.17; };
    for (let i = 0; i < n; i++) {
      let a = a0 + (i * TAU) / n, k = ((Math.round(a / step) % 12) + 12) % 12;
      for (let d = 0, found = false; d < 7 && !found; d++) for (const sg of d ? [d, -d] : [0]) { const kk = (((k + sg) % 12) + 12) % 12; if (!used.has(kk) && !cold(world.sites.spawn[kk])) { k = kk; a = a + sg * step; found = true; break; } }
      used.add(k); const s = world.sites.spawn[k]; let x, z;
      if (s && s.sp) { x = s.sp.x; z = s.sp.z; } else { const p = world.findSpawn(a, world.coastR(a) - 30); x = p ? p.x : Math.cos(a) * (world.coastR(a) - 40); z = p ? p.z : Math.sin(a) * (world.coastR(a) - 40); }
      out.push({ x, z, yaw: Math.atan2(-x, -z), ang: a });
    }
    return out;
  },
  homeland(game, oldWorld, oldCity, pack) { return makeHomeland2(game, oldWorld, oldCity, pack, T2); },
};
T2.kinds = Object.values(KEYS).map((k) => KINDS[k].name);
