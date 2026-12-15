// T3 PLANET - the tierDef (part 4/4). The hero is a continent-sized thing walking on a 740 m window of an Earth-like planet seen from orbit.
//
//   t3_world.js   layout / height field / climate / biomes / carve (cities) / spawn islets (node-safe)     t3_paint.js   macro map, city lights, cloud tile painters
//   t3_sky.js     PlanetWorld: curved ocean cap, cloud decks, night veil, atmosphere rim, sky -> space blend  t3_models.js kinds + drift types (swim / storm / fire)
//   t3_homeland.js the continent you just ate as a glowing toy patch                                         t3_planet.js  this file
//
// Edible ladder (hero local radius 1.4 -> 30; the HUD shows 300 km -> 30 000 km):
//   R 1.4-4   container ships, fish shoals, whale pods, oil rigs, islands, LEO satellites, balloon fleets, airliner swarms, cloud puffs, coral atolls, tiny astronauts with a flag
//   R 4-12    archipelagos, thunderstorms, carrier fleets, space stations, megacities, harbours, rockets, GPS constellations, forests, wind / solar farms, volcanoes, icebergs, laser batteries
//   R 12-30   continents, mountain ranges, ice caps, hurricanes, orbital rings, defence satellites / battle stations, and the Moon (a 32 m dessert hovering over the sea)
//
// Everything that floats rides the engine's water swell (DRIFT.t3swim). Flyers hover at <= 2 m above the surface: the supply check (and the eat window of a small hero) only reach
// 2.3 R above the monster's feet, and a hero that is big enough to eat a thing is always tall enough to reach it. Military kinds (carriers, laser batteries, defence satellites,
// battle stations) shoot through the engine's projectile system, with a global 0.8 s throttle and only at a hero with R > ~3 (see DRIFT.t3fire).
import { scatterByMass, TAU, defaultBudget, KINDS } from './kit.js';
import { KEYS as K } from './t3_models.js';
import { T3_WORLD, E3, layoutOf, t3Spawns, biomeAt, forestAt, SPAWN_N } from './t3_world.js';
import { macroT3 } from './t3_paint.js';
import { PlanetWorld } from './t3_sky.js';
import { makeHomeland } from './t3_homeland.js';

const FORMAT = {
  id: 3, key: 'planet', name: 'PLANET', noun: 'planet', tagline: 'The ocean is a marble', rStart: 1.4, rAsc: 30, dispH0: 300000, dispH1: 30000000, govMul: 1.9, scoreMul: 27, music: 'planet',
  margin: 2.4,
};

// ------------------------------------------------------------------------------------------------------------------------------------------------
// moods: day = Earth from orbit (blue marble, terminator across the far side), sunset = the terminator through the middle, night = city lights on a dark planet
// ------------------------------------------------------------------------------------------------------------------------------------------------
const MOOD = {
  day: { skyTop: 0x04081c, skyHor: 0x5f98dc, skyGround: 0x2a4a80, fog: 0x76a4e0, hemiSky: 0x7aa4e8, hemiGround: 0x4a6a9a, hemiI: 1.05, sunColor: 0xfff4e0, sunI: 3.6, stars: 0.6, cloud: 1.0, cloudCol: 0xffffff, deep: 0x0a2c60, shallow: 0x2f86b0, exposure: 1.05, bloom: 0.3 },
  sunset: { skyTop: 0x060a24, skyHor: 0xdc8a64, skyGround: 0x3a3a68, fog: 0xc88a78, hemiSky: 0x7488c8, hemiGround: 0x4a4260, hemiI: 0.9, sunColor: 0xff9a58, sunI: 4.0, stars: 0.5, cloud: 0.9, cloudCol: 0xffc8a0, deep: 0x0e2a58, shallow: 0x4a86a0, exposure: 1.1, bloom: 0.5 },
  night: { skyTop: 0x01030a, skyHor: 0x0c1a3e, skyGround: 0x0a1226, fog: 0x0a1634, hemiSky: 0x2a3e78, hemiGround: 0x141a2c, hemiI: 1.0, sunColor: 0x9cb8ff, sunI: 1.1, stars: 1, cloud: 0.5, cloudCol: 0x5a6a98, deep: 0x020c22, shallow: 0x124068, exposure: 1.25, bloom: 0.85 },
};

// ------------------------------------------------------------------------------------------------------------------------------------------------
// placers: fn(rng, size, ctx) -> {x, z, ...} | null. They return ctx.tmpPt (reused; scatterByMass reads it at once). Only node-safe world calls (heightAt / biomeAt / layoutOf).
// ------------------------------------------------------------------------------------------------------------------------------------------------
const LIMF = 0.93;
/** random point of the playable disc that passes test(x, z, h) (rejection, `tries` attempts) */
function scan(ctx, test, tries = 60, f = LIMF) {
  const r = ctx.rng, w = ctx.world, E = w.E * f, pt = ctx.tmpPt;
  for (let i = 0; i < tries; i++) { const a = r.next() * TAU, d = E * Math.sqrt(r.next()), x = Math.cos(a) * d, z = Math.sin(a) * d; if (test(x, z, w.heightAt(x, z))) { pt.x = x; pt.z = z; pt.site = null; return pt; } }
  return null;
}
const anyP = (ctx) => () => scan(ctx, () => true, 1);
const seaP = (ctx, d0, d1 = 90) => () => scan(ctx, (x, z, h) => h < -d0 && h > -d1) || scan(ctx, (x, z, h) => h < -1.5, 80);
const polarSeaP = (ctx) => () => scan(ctx, (x, z, h) => h < -1.5 && Math.abs(z) > 0.5 * ctx.world.E, 100) || scan(ctx, (x, z, h) => h < -1.5, 80);
const landP = (ctx, test, tries = 80) => () => scan(ctx, (x, z, h) => h > 0.7 && test(x, z, h), tries) || scan(ctx, (x, z, h) => h > 0.7, 80);
const flatLandP = (ctx, hMax = 8, extra = null) => () => scan(ctx, (x, z, h) => h > 0.8 && h < hMax && ctx.world.slopeAt(x, z) < 0.25 && (!extra || extra(x, z, h)), 100) || scan(ctx, (x, z, h) => h > 0.8 && h < 12, 80);
const biomeP = (ctx, ids, tries = 120) => () => scan(ctx, (x, z, h) => h > 0.7 && ids.includes(biomeAt(ctx.world, x, z)), tries) || scan(ctx, (x, z, h) => h > 0.7, 80);
/** coast: dry land with open water within 12 m */
const coastP = (ctx) => () => scan(ctx, (x, z, h) => { if (h < 0.4 || h > 5) return false; const w = ctx.world; return w.heightAt(x + 12, z) < 0 || w.heightAt(x - 12, z) < 0 || w.heightAt(x, z + 12) < 0 || w.heightAt(x, z - 12) < 0; }, 160) || scan(ctx, (x, z, h) => h > 0.7 && h < 6, 80);
/** one object per city site, in a shuffled cycle; then more coastal / flat land */
function atCities(ctx, portOnly = false) {
  const L = layoutOf(ctx.world), rng = ctx.rng, list = L.cities.filter((c) => !portOnly || c.port); for (let i = list.length - 1; i > 0; i--) { const j = Math.floor(rng.next() * (i + 1)); [list[i], list[j]] = [list[j], list[i]]; }
  let n = 0; const fb = portOnly ? coastP(ctx) : flatLandP(ctx, 6);
  return () => { if (n < list.length) { const c = list[n++]; ctx.tmpPt.x = c.x; ctx.tmpPt.z = c.z; ctx.tmpPt.site = c; return ctx.tmpPt; } const p = fb(); if (p) p.site = null; return p; };
}

// ------------------------------------------------------------------------------------------------------------------------------------------------
// drift helpers: per-entity drift objects (plain data; the DRIFT types live in t3_models.js / drift.js)
// ------------------------------------------------------------------------------------------------------------------------------------------------
const swim = (pt, rad, spd, o = {}) => ({ type: 't3swim', home: { x: pt.x, z: pt.z }, rad, spd, turn: 0.45, roll: 0.05, h: 0, ...o });
const hh = (s, a, b, cap = 2) => Math.min(cap, a + b * s);   // hover height of a flyer (<= 2 m: see the header)
/** orbit around a centre such that the entity starts exactly at `pt` (angle a0) */
function orbitFrom(pt, rng, rMin, rMax, linSpd, h, o = {}) {
  const r0 = rMin + (rMax - rMin) * rng.next(), a0 = rng.range(0, TAU), sg = rng.next() < 0.5 ? 1 : -1;
  return { type: o.type || 'orbit', cx: pt.x - Math.cos(a0) * r0, cz: pt.z - Math.sin(a0) * r0, r: r0, w: (sg * linSpd) / r0, a0, h, ...o };
}

/** big claimed objects: keep drawing placer points until the claim circle is free (scatterByMass itself retries only once, which loses ~10 % of the mass in the crowded big bins) */
const roomy = (ctx, place, k) => (rng, s, c) => { let pt = null; for (let i = 0; i < 14; i++) { pt = place(rng, s, c); if (!pt || ctx.free(pt.x, pt.z, s * k)) return pt; } return pt; };

/** Katamari groups: WHAT sits in each size bin (entity sizes in m). Ranges overlap so that every bin 0.2 .. 36 m has several kinds; weights = share of a bin's mass among the covering kinds. */
/** the start islets stay uncluttered: anything bigger than ~3 m keeps 44 m + 0.9 x its size away from every spawn point (the view from the start is the ocean and the starter pack) */
const apart = (ctx, place) => { const sp = layoutOf(ctx.world).spawns; return (rng, s, c) => { let pt = null; if (s <= 3) return place(rng, s, c); const lim = 44 + 0.9 * s; for (let i = 0; i < 12; i++) { pt = place(rng, s, c); if (!pt) return pt; let ok = true; for (const q of sp) if (Math.hypot(pt.x - q.x, pt.z - q.z) < lim) { ok = false; break; } if (ok) return pt; } return null; }; };
function groups(ctx) { const G = groups0(ctx); for (const g of G) { if (g.claim) g.place = roomy(ctx, g.place, g.claimK ?? 0.5); g.place = apart(ctx, g.place); } return G; }
function groups0(ctx) {
  const w = ctx.world, rng = ctx.rng;
  const E = w.E, rnd = () => rng.next();
  const disc = (f = 0.85) => { const a = rnd() * TAU, d = E * f * Math.sqrt(rnd()); return { x: Math.cos(a) * d, z: Math.sin(a) * d }; };
  return [
    // ---- R 1.4 - 4: ships, shoals, pods, rigs, islands, satellites, balloons, airliners, clouds ----
    { kind: K.fish, weight: 0.9, minSize: 0.2, maxSize: 1.2, place: seaP(ctx, 1.5, 30), opts: (s, r, pt) => ({ drift: swim(pt, 14 + 6 * s, 0.5 + 1.1 * r.next(), { turn: 0.9, roll: 0.03 }) }) },
    { kind: K.boat, weight: 1.3, minSize: 0.22, maxSize: 4.2, place: seaP(ctx, 2.5), opts: (s, r, pt) => ({ drift: swim(pt, 40 + 30 * r.next() + 8 * s, 0.8 + 1.4 * r.next(), { turn: 0.35, roll: 0.04 }) }) },
    { kind: K.whale, weight: 0.8, minSize: 0.35, maxSize: 3.2, place: seaP(ctx, 8), opts: (s, r, pt) => ({ drift: swim(pt, 50 + 40 * r.next() + 8 * s, 0.4 + 0.6 * r.next(), { turn: 0.3, roll: 0.03 }) }) },
    { kind: K.reef, weight: 0.5, minSize: 0.25, maxSize: 2.4, place: seaP(ctx, 1.4, 7), opts: () => ({ drift: swim(ctx.tmpPt, 0, 0, { h: 0.02 }) }) },
    { kind: K.oilrig, weight: 0.6, minSize: 0.3, maxSize: 3.6, place: seaP(ctx, 2, 28), opts: (s, r, pt) => ({ drift: swim(pt, 0, 0, { roll: 0.015 }) }) },
    { kind: K.islet, weight: 1.0, minSize: 0.3, maxSize: 7, place: seaP(ctx, 2, 40), opts: (s, r, pt) => ({ drift: swim(pt, 0, 0, { h: 0.04 * s, roll: 0.01 }) }) },
    { kind: K.astro, weight: 0.3, minSize: 0.2, maxSize: 1.0, place: flatLandP(ctx, 6) },
    { kind: K.herd, weight: 0.7, minSize: 0.3, maxSize: 3.2, place: biomeP(ctx, [3, 4, 8]), opts: (s, r, pt) => ({ drift: { type: 'wander', home: { x: pt.x, z: pt.z }, rad: 10 + 4 * s, spd: 0.3 + 0.5 * r.next(), turn: 0.6, keep: 'land' } }) },
    { kind: K.sat, weight: 1.0, minSize: 0.2, maxSize: 6, place: anyP(ctx), opts: (s, r, pt) => ({ drift: orbitFrom(pt, r, 30, 150, 2 + 2.4 * r.next(), hh(s, 0.35, 0.3)) }) },
    { kind: K.balloons, weight: 0.7, minSize: 0.25, maxSize: 3.6, place: anyP(ctx), opts: (s, r, pt) => ({ drift: { type: 'wander', home: { x: pt.x, z: pt.z }, rad: 40, spd: 0.4 + 0.6 * r.next(), turn: 0.5, h: hh(s, 0.3, 0.35), bob: 0.04 + 0.03 * s } }) },
    { kind: K.planes, weight: 0.9, minSize: 0.3, maxSize: 5, place: anyP(ctx), opts: (s, r, pt) => ({ drift: { type: 'path', pts: [{ x: pt.x, z: pt.z }, disc(0.9), disc(0.9)], spd: 3 + 2 * r.next(), h: hh(s, 0.4, 0.3), loop: true } }) },
    { kind: K.puff, weight: 1.2, minSize: 0.5, maxSize: 16, place: anyP(ctx), opts: (s, r, pt) => ({ drift: { type: 'wander', home: { x: pt.x, z: pt.z }, rad: 60, spd: 0.3 + 0.5 * r.next(), turn: 0.3, h: hh(s, 0.2, 0.15), bob: 0.03 * s } }) },
    // ---- R 4 - 12: storms, fleets, stations, cities, farms, volcanoes ----
    { kind: K.hurricane, weight: 1.0, minSize: 1.4, maxSize: 30, place: seaP(ctx, 6), opts: (s, r, pt) => ({ drift: { type: 't3storm', home: { x: pt.x, z: pt.z }, rad: 90, spd: 0.8 + 1.4 * r.next(), rate: (r.next() < 0.5 ? 1 : -1) * (0.15 + 0.25 * r.next()), h: 0.1 } }) },
    { kind: K.storm, weight: 1.0, minSize: 1.2, maxSize: 14, place: anyP(ctx), opts: (s, r, pt) => ({ drift: { type: 't3storm', home: { x: pt.x, z: pt.z }, rad: 80, spd: 0.5 + 1.2 * r.next(), rate: (r.next() < 0.5 ? 1 : -1) * (0.1 + 0.2 * r.next()), h: hh(s, 0.4, 0.1) } }) },
    { kind: K.carrier, weight: 0.9, minSize: 1.0, maxSize: 14, place: seaP(ctx, 4), opts: (s, r, pt) => ({ drift: swim(pt, 60 + 40 * r.next() + 6 * s, 0.6 + 0.8 * r.next(), { type: 't3fire', move: 'swim', turn: 0.3, roll: 0.03, minR: 3.2, range: 50, rate: 5, shot: 'shell', gun: 0.25 }) }) },
    { kind: K.station, weight: 0.8, minSize: 1.4, maxSize: 18, place: anyP(ctx), opts: (s, r, pt) => ({ drift: orbitFrom(pt, r, 40, 160, 2 + 2 * r.next(), hh(s, 0.6, 0.1)) }) },
    { kind: K.city, weight: 1.3, minSize: 3, maxSize: 20, place: atCities(ctx), claim: true, claimK: 0.34 },
    { kind: K.port, weight: 0.9, minSize: 1.2, maxSize: 12, place: atCities(ctx, true), claim: true, claimK: 0.4, opts: (s, r, pt) => ({ yaw: Math.atan2(pt.x, pt.z) }) },
    { kind: K.rocket, weight: 0.7, minSize: 1.2, maxSize: 14, place: flatLandP(ctx, 5), claim: true, claimK: 0.4 },
    { kind: K.gps, weight: 0.6, minSize: 2, maxSize: 18, place: anyP(ctx), opts: (s, r, pt) => ({ drift: orbitFrom(pt, r, 60, 170, 1.6 + 1.2 * r.next(), hh(s, 0.5, 0.08)) }) },
    { kind: K.volcano, weight: 0.8, minSize: 3, maxSize: 24, place: landP(ctx, (x, z, h) => h > 4 || biomeAt(w, x, z) === 7), claim: true, claimK: 0.34 },
    { kind: K.berg, weight: 0.7, minSize: 1.8, maxSize: 18, place: polarSeaP(ctx), opts: (s, r, pt) => ({ drift: swim(pt, 30, 0.1 + 0.2 * r.next(), { turn: 0.2, roll: 0.02, h: 0.02 * s }) }) },
    { kind: K.forest, weight: 1.4, minSize: 1.5, maxSize: 22, place: landP(ctx, (x, z, h) => forestAt(w, x, z) > 0.35, 200), claim: true, claimK: 0.4 },
    { kind: K.wind, weight: 0.8, minSize: 1.2, maxSize: 12, place: flatLandP(ctx, 8, (x, z, h) => forestAt(w, x, z) < 0.3), claim: true, claimK: 0.4 },
    { kind: K.solar, weight: 0.8, minSize: 2, maxSize: 16, place: biomeP(ctx, [5, 8]), claim: true, claimK: 0.4 },
    { kind: K.laser, weight: 0.6, minSize: 1.5, maxSize: 14, place: flatLandP(ctx, 8), claim: true, claimK: 0.4, opts: () => ({ drift: { type: 't3fire', minR: 3.2, range: 55, rate: 4.5, shot: 'shell', gun: 0.25, col: 0xff4a3a } }) },
    { kind: K.defsat, weight: 0.7, minSize: 1.4, maxSize: 18, place: anyP(ctx), opts: (s, r, pt) => ({ drift: orbitFrom(pt, r, 40, 150, 2.4 + 1.6 * r.next(), hh(s, 0.6, 0.08), { type: 't3fire', move: 'orbit', minR: 3.4, range: 60, rate: 5, shot: 'shell', gun: 0.3, col: 0xff5a4a }) }) },
    { kind: K.archi, weight: 0.9, minSize: 3, maxSize: 26, place: seaP(ctx, 2, 30), opts: (s, r, pt) => ({ drift: swim(pt, 0, 0, { h: 0.03 * s, roll: 0.005 }) }) },
    // ---- R 12 - 30: continents, ranges, ice caps, rings, battle stations ----
    { kind: K.continent, weight: 1.3, minSize: 8, maxSize: 36, place: landP(ctx, (x, z, h) => h > 0.9 && h < 9, 160), claim: true, claimK: 0.34 },
    { kind: K.mountains, weight: 1.0, minSize: 6, maxSize: 36, place: landP(ctx, (x, z, h) => h > 6 || biomeAt(w, x, z) === 7, 200), claim: true, claimK: 0.34 },
    { kind: K.icecap, weight: 0.8, minSize: 8, maxSize: 36, place: () => scan(ctx, (x, z, h) => h > 0.4 && biomeAt(w, x, z) === 1, 200) || scan(ctx, (x, z, h) => h > 0.7, 80), claim: true, claimK: 0.34 },
    { kind: K.ring, weight: 0.8, minSize: 10, maxSize: 36, place: seaP(ctx, 5), claim: true, claimK: 0.3, opts: (s, r) => ({ y: 1.6, drift: { type: 'spin', rate: 0.07 + 0.08 * r.next(), h: 1.6, bob: 0.08 } }) },
    { kind: K.battlestation, weight: 0.7, minSize: 8, maxSize: 36, place: anyP(ctx), opts: (s, r, pt) => ({ drift: orbitFrom(pt, r, 80, 170, 1.4 + r.next(), hh(s, 1.0, 0.03), { type: 't3fire', move: 'orbit', minR: 4, range: 70, rate: 6, shot: 'missile', gun: 0.5, col: 0x8affc8 }) }) },
  ];
}

// ------------------------------------------------------------------------------------------------------------------------------------------------
// the Moon: one 32 m ball hovering over open sea on the day side (visible from the start as a ghost on the horizon; the dessert of the tier)
// ------------------------------------------------------------------------------------------------------------------------------------------------
function moonSpot(w, rng) {
  const L = layoutOf(w), E = w.E, ok = (x, z) => {
    if (Math.hypot(x, z) > 0.84 * E || Math.hypot(x, z) < 0.3 * E) return false; for (const s of L.spawns) if (Math.hypot(x - s.x, z - s.z) < 70) return false;
    for (let q = 0; q < 8; q++) { const a = (q / 8) * TAU; if (w.heightAt(x + Math.cos(a) * 20, z + Math.sin(a) * 20) > -3) return false; } return w.heightAt(x, z) < -8;
  };
  for (const d of [0.62, 0.7, 0.54, 0.78, 0.46, 0.38]) for (let i = 0; i < 36; i++) { const a = L.sunAz + ((i & 1 ? 1 : -1) * Math.ceil(i / 2) * 0.12), x = Math.cos(a) * d * E, z = Math.sin(a) * d * E; if (ok(x, z)) return { x, z }; }
  for (let i = 0; i < 400; i++) { const a = rng.range(0, TAU), d = rng.range(0.4, 0.8) * E, x = Math.cos(a) * d, z = Math.sin(a) * d; if (ok(x, z)) return { x, z }; }
  return { x: 0.6 * E * Math.cos(L.sunAz), z: 0.6 * E * Math.sin(L.sunAz) };
}

// ------------------------------------------------------------------------------------------------------------------------------------------------
// starter packs: every one of the 12 spawn islets gets ~15 mass of things a hero of radius rStart can eat, whichever islet the hero starts on
// ------------------------------------------------------------------------------------------------------------------------------------------------
function starterPacks(ctx, target = 15) {
  const w = ctx.world, rng = ctx.rng, L = layoutOf(w), E = w.E;
  // [kind, kind size, min, max, where, drift?]
  const T = [
    [K.boat, 1, 0.5, 1.2, 'sea', (s, p) => swim(p, 18 + 10 * rng.next(), 0.8 + 1.0 * rng.next(), { turn: 0.5 })],
    [K.fish, 0.8, 0.35, 0.9, 'sea', (s, p) => swim(p, 12, 0.5 + rng.next(), { turn: 0.9, roll: 0.03 })],
    [K.whale, 1.4, 0.6, 1.3, 'deep', (s, p) => swim(p, 24, 0.4 + 0.4 * rng.next(), { turn: 0.3 })],
    [K.oilrig, 1, 0.55, 1.2, 'sea', (s, p) => swim(p, 0, 0, { roll: 0.015 })],
    [K.islet, 1, 0.7, 1.5, 'sea', (s, p) => swim(p, 0, 0, { h: 0.04 * s, roll: 0.01 })],
    [K.reef, 1, 0.6, 1.2, 'sea', (s, p) => swim(p, 0, 0, { h: 0.02 })],
    [K.astro, 0.5, 0.3, 0.55, 'land', null],
    [K.herd, 1, 0.5, 1.1, 'land', (s, p) => ({ type: 'wander', home: { x: p.x, z: p.z }, rad: 8, spd: 0.4 + 0.3 * rng.next(), turn: 0.6, keep: 'land' })],
    [K.forest, 1, 0.7, 1.4, 'land', null],
    [K.wind, 1, 0.6, 1.2, 'land', null],
    [K.puff, 1, 0.8, 1.6, 'air', (s, p) => ({ type: 'wander', home: { x: p.x, z: p.z }, rad: 25, spd: 0.4, turn: 0.3, h: hh(s, 0.2, 0.15), bob: 0.03 * s })],
    [K.balloons, 1, 0.7, 1.3, 'air', (s, p) => ({ type: 'wander', home: { x: p.x, z: p.z }, rad: 20, spd: 0.5, turn: 0.5, h: hh(s, 0.3, 0.35), bob: 0.05 })],
    [K.sat, 1, 0.6, 1.2, 'air', (s, p) => orbitFrom(p, rng, 22, 40, 2.2, hh(s, 0.35, 0.3))],
    [K.planes, 1, 0.7, 1.3, 'air', (s, p) => ({ type: 'path', pts: [{ x: p.x, z: p.z }, { x: p.x + rng.range(-60, 60), z: p.z + rng.range(-60, 60) }], spd: 3.5, h: hh(s, 0.4, 0.3), loop: true })],
  ];
  const pick = [0, 0, 0, 1, 1, 2, 3, 4, 5, 6, 6, 7, 8, 9, 10, 10, 11, 11, 12, 13];   // weighted by repetition: ships / shoals / pods first, then land things, then the air
  for (let k = 0; k < SPAWN_N; k++) {
    const sp = L.spawns[k]; let mass = 0, guard = 0;
    while (mass < target && guard++ < 500) {
      const [key, ks, lo, hi, where, dfn] = T[pick[Math.floor(rng.next() * pick.length)]], kd = KINDS[key], s = lo * Math.pow(hi / lo, rng.next()), t = rng.range(0, TAU);
      const r = where === 'land' ? rng.range(4, 26) : where === 'air' ? rng.range(6, 42) : rng.range(35, 62), x = sp.x + Math.cos(t) * r, z = sp.z + Math.sin(t) * r;
      if (Math.hypot(x, z) > 0.93 * E) continue; const h = w.heightAt(x, z);
      if (where === 'land' && h < 1.2) continue; if (where === 'sea' && h > -2) continue; if (where === 'deep' && h > -5) continue;
      const pt = { x, z }, o = { s: s / kd.size, yaw: rng.range(0, TAU) }; if (dfn) o.drift = dfn(s, pt);
      ctx.add(key, x, z, o); mass += kd.mass * Math.pow(s / kd.size, 3);
    }
  }
}

export const T3 = {
  ...FORMAT,
  nowEdible: ['Ships', 'Satellites', 'Clouds', 'Whales'],
  mood: MOOD,
  world: { ...T3_WORLD, macroGen: macroT3 },
  createWorld: (game, cfg) => { const Q = game.Q || {}; return new PlanetWorld(cfg.seed, T3, { mood: cfg.mood, sunAz: layoutOf({ seed0: cfg.seed, E: E3 }).sunAz, terrainLod: Q.terrainLod, lowRes: !!Q.fpsCap, macroSize: Q.fpsCap ? 1024 : 2048 }); },
  massBudget: () => defaultBudget(T3, FORMAT.margin),
  *populateGen(game, ctx) {
    const mobile = !!(game && game.Q && game.Q.fpsCap);
    ctx.sLo = mobile ? 0.55 : 0.2;   // desktop: nothing under 20 cm (6 000 km displayed: specks are noise to the eye and to the entity budget); phones: 55 cm (keeps the mobile population ~3.2k)
    starterPacks(ctx); yield;
    // the Moon first: it claims its ground and is part of the mass budget
    const mk = KINDS[K.moon], mp = moonSpot(ctx.world, ctx.rng); ctx.claim(mp.x, mp.z, 20);
    ctx.add(K.moon, mp.x, mp.z, { s: 32 / mk.size, y: 2.0, yaw: ctx.rng.range(0, TAU) }); yield;
    yield* scatterByMass(ctx, groups(ctx), Math.max(1, ctx.budget - ctx.mass), { alpha: 1.9 });
  },
  /** the 12 islet spawns of the layout (30 degrees apart); n monsters are spread evenly from the snapped base angle */
  spawns(game, world, n) { return t3Spawns(world, n, game.a0 ?? 0.4); },
  homeland(game, oldWorld, oldCity, pack) { return makeHomeland(game, oldWorld, oldCity, pack, T3); },
};
T3.kinds = Object.values(K).map((k) => KINDS[k].name);
