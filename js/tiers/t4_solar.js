// T4 SOLAR SYSTEM - the tierDef (see README.md): a glowing ecliptic dust disc with the Sun at the centre, eight planets on painted orbit rings (hand placed, with their moons), a rocky belt,
// an icy Kuiper belt (the hero starts inside it) and ~40 kinds of space things from dust to the Sun itself. R 1.4 -> 30 local; displayed 30,000 km -> 3 million km.
// Files: t4_models.js (kinds), t4_world.js (layout / painter / visual config), spacekit.js (SpaceWorld: ground disc, sky, lights, decor), spacegeo.js (geometry helpers).
import { KINDS, scatterByMass, TAU, clamp, lerp } from './kit.js';
import { DRIFT } from './drift.js';
import './t4_models.js';
import { SpaceWorld } from './spacekit.js';
import { spaceKit } from './spaceplace.js';
import { T4L, sitesT4, macroT4, SPACE_T4 } from './t4_world.js';
import { homeSeam, homeProxy, homeTick, followsSea } from './space.js';
const Y_TOP = 1 + 0.7 + 11.5;   // the top of the Earth (kind t4_earth: yoff 0.7, diameter 11.5)

const STEP = TAU / 12;
const LIM = 446;   // things are kept inside the playable disc (hero limit 451)

// ---------------------------------------------------------------------------------------------------------------------------------------------
// drift types of the tier
// ---------------------------------------------------------------------------------------------------------------------------------------------
/** comet: a Kepler-ish ellipse with the Sun at a focus (constant angular momentum: slow far out, brisk at perihelion), tail kept pointing away from the Sun. d = {p, ecc, th, rot, dir, k} */
DRIFT.comet = (e, dt, ctx, ents) => {
  const d = e.dr, r0 = d.p / (1 + d.ecc * Math.cos(d.th)); d.th += d.dir * (d.k / (r0 * r0)) * dt; if (d.th > TAU) d.th -= TAU; else if (d.th < -TAU) d.th += TAU;
  const r = d.p / (1 + d.ecc * Math.cos(d.th)), a = d.th + d.rot, x = Math.cos(a) * r, z = Math.sin(a) * r; e.x = x; e.z = z; e.yaw = Math.atan2(-x, -z); e.y = 1 + (d.h ?? 0.4);
};
// ---------------------------------------------------------------------------------------------------------------------------------------------
// placers (all return the shared ctx.tmpPt; bodies = Sun + planets are never overlapped)
// ---------------------------------------------------------------------------------------------------------------------------------------------
const { clear, zones, mixPlace, wander, hostile, spinOpt } = spaceKit(LIM);
const BELT = [158, 204], KUI = [350, LIM];
/** around the planets (weights per planet key): ring between rIn and rOut beyond the planet's clearance radius; sets pt.body for the orbit drift */
const aroundPlanets = (keys, rIn, rOut) => (rng, s, ctx) => {
  const S = ctx.world.sites, key = keys[Math.floor(rng.next() * keys.length)], B = S.byKey[key]; if (!B) return null;
  for (let t = 0; t < 10; t++) {
    const r = B.rad + s * 0.5 + rng.range(rIn, rOut), a = rng.range(0, TAU), x = B.x + Math.cos(a) * r, z = B.z + Math.sin(a) * r;
    if (Math.hypot(x, z) > LIM - 4 || !clear(S, x, z, s * 0.4)) continue; const p = ctx.tmpPt; p.x = x; p.z = z; p.body = B; p.r = r; return p;
  }
  return null;
};
const cometPlacer = (rng, s, ctx) => {
  const peri = rng.range(55, 210), aph = Math.min(LIM - 6, peri + rng.range(90, 260)), ecc = (aph - peri) / (aph + peri), p = peri * (1 + ecc), th = rng.range(0, TAU), rot = rng.range(0, TAU);
  const r = p / (1 + ecc * Math.cos(th)), a = th + rot, pt = ctx.tmpPt; pt.x = Math.cos(a) * r; pt.z = Math.sin(a) * r; pt.body = null; pt.cm = { p, ecc, th, rot, dir: rng.next() < 0.5 ? 1 : -1, k: 360 + 140 * rng.next(), h: 0.4 + 0.1 * s }; return pt;
};

// drift option builders: (size, rng, pt) -> ctx.add opts
const none = () => undefined;
const orbitOrWander = (pOrbit, spd, vOrb) => (s, rng, pt) => {
  if (pt.body && rng.next() < pOrbit) { const B = pt.body, r = pt.r, dir = rng.next() < 0.5 ? 1 : -1, v = vOrb * rng.range(0.7, 1.3); return { drift: { type: 'orbit', cx: B.x, cz: B.z, r, w: dir * v / r, a0: Math.atan2(pt.z - B.z, pt.x - B.x), h: Math.min(3, 0.3 * s) } }; }
  return wander(spd, 40)(s, rng, pt);
};
const cometOpt = (s, rng, pt) => ({ drift: { type: 'comet', ...pt.cm } });

// ---------------------------------------------------------------------------------------------------------------------------------------------
// groups of the Katamari distribution: WHAT sits in each size bin. Sizes = entity sizes in m (a kind's size x scale). Weight = share of a bin's mass.
// ---------------------------------------------------------------------------------------------------------------------------------------------
const ZALL = zones([[1, 18, LIM]]), ZROCK = zones([[0.4, BELT[0], BELT[1]], [0.2, KUI[0], KUI[1]], [0.4, 22, LIM]]), ZICE = zones([[0.5, KUI[0], KUI[1]], [0.25, 210, KUI[0]], [0.25, 22, 210]]);
const ZSUN = zones([[1, 26, 150]]), ZINNER = zones([[1, 22, 215]]), ZBELT = zones([[0.8, BELT[0], BELT[1]], [0.2, 100, 260]]), ZKUI = zones([[0.7, KUI[0], KUI[1]], [0.3, 200, KUI[0]]]);
const GAS = ['mercury', 'venus', 'earth', 'mars', 'jupiter', 'saturn', 'uranus', 'neptune'], OUT = ['jupiter', 'saturn', 'uranus', 'neptune'], ANY8 = GAS;
const aroundAny = aroundPlanets(ANY8, 3, 30), aroundOut = aroundPlanets(OUT, 4, 36);

const groups = (mil) => {
  const G = [
    // nature
    { kind: 't4_dust', weight: 1.6, minSize: 0.1, maxSize: 1.0, place: mixPlace(ZALL, ZROCK, 0.5) },
    { kind: 't4_rock', weight: 3.2, minSize: 0.1, maxSize: 12, place: ZROCK },
    { kind: 't4_iceball', weight: 2.0, minSize: 0.12, maxSize: 10, place: ZICE },
    { kind: 't4_comet', weight: 0.8, minSize: 0.5, maxSize: 8, place: cometPlacer, opts: cometOpt },
    { kind: 't4_moonlet', weight: 0.8, minSize: 3, maxSize: 15, place: mixPlace(aroundAny, ZROCK, 0.5), claim: true, claimK: 0.5, opts: (s, rng, pt) => (pt.body ? orbitOrWander(1, 0, 3.6)(s, rng, pt) : spinOpt(0.08)(s, rng)) },
    { kind: 't4_moon', weight: 0.5, minSize: 2, maxSize: 8, place: mixPlace(aroundAny, ZKUI, 0.6), claim: true, claimK: 0.5, opts: (s, rng, pt) => ({ ...(pt.body ? orbitOrWander(1, 0, 3.4)(s, rng, pt) : spinOpt(0.1)(s, rng)), tintI: Math.floor(rng.next() * 5) }) },
    { kind: 't4_icemoon', weight: 0.5, minSize: 7, maxSize: 15, place: mixPlace(aroundOut, ZKUI, 0.6), claim: true, claimK: 0.5, opts: (s, rng, pt) => ({ ...(pt.body ? orbitOrWander(1, 0, 3.0)(s, rng, pt) : spinOpt(0.06)(s, rng)), tintI: Math.floor(rng.next() * 3) }) },
    { kind: 't4_dwarf', weight: 0.7, minSize: 5, maxSize: 14, place: ZKUI, claim: true, claimK: 0.5 },
    { kind: 't4_slab', weight: 0.9, minSize: 9, maxSize: 24, place: ZBELT, claim: true, claimK: 0.45 },
    // energy
    { kind: 't4_wisp', weight: 0.9, minSize: 0.2, maxSize: 1.6, place: ZSUN, opts: wander(2.4, 40, { turn: 1.2 }) },
    { kind: 't4_flare', weight: 0.5, minSize: 1.5, maxSize: 9, place: zones([[1, 24, 95]]), claim: true, claimK: 0.4, opts: spinOpt(0.18) },
    { kind: 't4_storm', weight: 0.35, minSize: 4, maxSize: 13, place: ZSUN, claim: true, claimK: 0.4, opts: spinOpt(0.2) },
    { kind: 't4_solarsat', weight: 0.4, minSize: 1.6, maxSize: 8, place: mixPlace(zones([[1, 24, 150]]), aroundAny, 0.5), opts: orbitOrWander(0.5, 0.5, 2.6) },
    // structure
    { kind: 't4_cubesat', weight: 1.0, minSize: 0.12, maxSize: 0.9, place: mixPlace(aroundAny, ZALL, 0.6), opts: orbitOrWander(0.6, 0.5, 2.2) },
    { kind: 't4_sat', weight: 1.0, minSize: 0.6, maxSize: 3.4, place: mixPlace(aroundAny, ZALL, 0.6), opts: orbitOrWander(0.6, 0.6, 2.6) },
    { kind: 't4_telescope', weight: 0.45, minSize: 1.8, maxSize: 7.5, place: mixPlace(aroundAny, ZINNER, 0.5), opts: orbitOrWander(0.5, 0.4, 2.6) },
    { kind: 't4_station', weight: 0.4, minSize: 4, maxSize: 15, place: mixPlace(aroundAny, ZINNER, 0.6), claim: true, claimK: 0.4, opts: orbitOrWander(0.7, 0.3, 2.4) },
    { kind: 't4_habring', weight: 0.06, minSize: 9, maxSize: 22, place: mixPlace(aroundAny, ZINNER, 0.5), claim: true, claimK: 0.5, opts: spinOpt(0.22) },
    { kind: 't4_dyson', weight: 0.1, minSize: 5, maxSize: 18, place: ZINNER, claim: true, claimK: 0.45, opts: spinOpt(0.05) },
    { kind: 't4_outpost', weight: 0.3, minSize: 3, maxSize: 10, place: ZBELT, claim: true, claimK: 0.4 },
    // vehicles
    { kind: 't4_probe', weight: 1.0, minSize: 0.3, maxSize: 2.6, place: ZALL, opts: wander(0.9, 70) },
    { kind: 't4_lander', weight: 0.5, minSize: 1.0, maxSize: 5.5, place: mixPlace(ZBELT, ZKUI, 0.5), opts: wander(0.6, 40) },
    { kind: 't4_rocket', weight: 0.5, minSize: 1.8, maxSize: 8, place: ZALL, opts: wander(2.8, 90, { turn: 0.5 }) },
    { kind: 't4_shuttle', weight: 0.35, minSize: 3, maxSize: 13, place: zones([[1, 22, 300]]), claim: true, claimK: 0.4, opts: wander(2.2, 100, { turn: 0.4 }) },
    { kind: 't4_freighter', weight: 0.15, minSize: 8, maxSize: 24, place: ZALL, claim: true, claimK: 0.4, opts: wander(1.6, 120, { turn: 0.3 }) },
    // life
    { kind: 't4_astro', weight: 0.8, minSize: 0.15, maxSize: 1.3, place: mixPlace(aroundAny, ZALL, 0.4), opts: wander(0.5, 30, { bob: 0.2 }) },
    { kind: 't4_ufo', weight: 0.45, minSize: 0.8, maxSize: 9.5, place: ZALL, opts: wander(3.2, 80, { turn: 1.6, bob: 0.12 }) },
    { kind: 't4_whale', weight: 0.1, minSize: 6, maxSize: 22, place: zones([[1, 120, LIM]]), claim: true, claimK: 0.4, opts: wander(1.9, 120, { turn: 0.25, bob: 0.05 }) },
    { kind: 't4_cow', weight: 0.3, minSize: 0.7, maxSize: 3.8, place: ZALL, opts: wander(0.7, 40, { bob: 0.1 }) },
  ];
  if (mil) G.push(
    { kind: 't4_drone', weight: 0.7, minSize: 0.25, maxSize: 2.2, place: ZALL, opts: hostile(2.8, 90, 4.0) },
    { kind: 't4_gunboat', weight: 0.45, minSize: 2, maxSize: 8.5, place: ZALL, opts: hostile(2.2, 100, 3.6) },
    { kind: 't4_cruiser', weight: 0.18, minSize: 6, maxSize: 19, place: ZALL, claim: true, claimK: 0.4, opts: hostile(1.5, 110, 3.4) },
    { kind: 't4_missile', weight: 0.3, minSize: 3, maxSize: 11, place: mixPlace(ZINNER, ZKUI, 0.5), claim: true, claimK: 0.4, opts: hostile(0, 1, 4.2) },
    { kind: 't4_fortress', weight: 0.07, minSize: 12, maxSize: 26, place: ZALL, claim: true, claimK: 0.45, opts: hostile(0, 1, 3.6) },
  );
  return G;
};

// ---------------------------------------------------------------------------------------------------------------------------------------------
// starter packs: at each of the 12 spawn angles ~12.5 mass of small things 4..30 m around the spawn (the Katamari distribution alone leaves 0.1-4 there)
// ---------------------------------------------------------------------------------------------------------------------------------------------
const STARTERS = [
  { key: 't4_dust', lo: 0.15, hi: 0.9, w: 3 }, { key: 't4_rock', lo: 0.12, hi: 1.6, w: 3 }, { key: 't4_iceball', lo: 0.14, hi: 1.6, w: 3 }, { key: 't4_cubesat', lo: 0.15, hi: 0.5, w: 1 },
  { key: 't4_probe', lo: 0.5, hi: 1.4, w: 1 }, { key: 't4_astro', lo: 0.2, hi: 0.9, w: 1 }, { key: 't4_sat', lo: 0.8, hi: 1.6, w: 0.7 }
];
function starterPacks(ctx, target = 12.5, at = null) {
  const w = ctx.world, rng = ctx.rng, S = w.sites, tw = STARTERS.reduce((a, b) => a + b.w, 0);
  for (let k = 0; k < (at ? 1 : 12); k++) {
    const sp = at || w.spawnPoints(1, k * STEP, 24)[0]; let mass = 0, guard = 0;
    while (mass < target && guard++ < 800) {
      let u = rng.next() * tw, st = STARTERS[0]; for (const q of STARTERS) { if ((u -= q.w) <= 0) { st = q; break; } }
      const kd = KINDS[st.key], s = st.lo * Math.pow(st.hi / st.lo, rng.next()), t = rng.range(0, TAU), r = at ? rng.range(at.r0, at.r1) : rng.range(4, 30), x = sp.x + Math.cos(t) * r, z = sp.z + Math.sin(t) * r;
      if ((!at && !clear(S, x, z, s * 0.5)) || Math.hypot(x, z) > LIM - 2) continue;
      const o = { s: s / kd.size, yaw: rng.range(0, TAU) };
      if (st.key === 't4_astro' || st.key === 't4_sat' || st.key === 't4_probe') o.drift = { type: 'wander', home: { x, z }, rad: 14, spd: rng.range(0.25, 0.6), turn: 0.7, keep: 'land', bob: st.key === 't4_astro' ? 0.2 * s : 0 };
      ctx.add(st.key, x, z, o); mass += kd.mass * Math.pow(s / kd.size, 3);
    }
  }
}

// ---------------------------------------------------------------------------------------------------------------------------------------------
// landmarks
// ---------------------------------------------------------------------------------------------------------------------------------------------
function landmarks(ctx) {
  const S = ctx.world.sites, rng = ctx.rng, P = S.byKey;
  ctx.add('t4_sun', 0, 0, { s: 1, yaw: 0 });
  for (const p of S.planets) { const yaw = rng.range(0, TAU); if (p.key === 'earth' && ctx.world.homeMode) ctx.add('t4_earth', p.x, p.z, { s: 1, yaw: 0, init: homeProxy(ctx.world) }); else ctx.add('t4_' + p.key, p.x, p.z, { s: 1, yaw }); }   // after the last sea the Earth is the world the hero grew up on, not a model
  const orb = (kind, B, s, r, v, tintI, h) => { const a = rng.range(0, TAU), dir = rng.next() < 0.5 ? 1 : -1; ctx.add(kind, B.x + Math.cos(a) * r, B.z + Math.sin(a) * r, { s, tintI, yaw: a, drift: { type: 'orbit', cx: B.x, cz: B.z, r, w: dir * v / r, a0: a, h: h ?? Math.min(3, 0.3 * s * KINDS[kind].size) } }); };
  orb('t4_moon', P.earth, 0.9, 14, 3.4, 0);                                   // the Moon
  orb('t4_moonlet', P.mars, 0.2, 7.5, 2.4, 0); orb('t4_moonlet', P.mars, 0.14, 10.5, 2.0, 1);
  orb('t4_moon', P.jupiter, 1.05, 22, 4.2, 1); orb('t4_moon', P.jupiter, 0.9, 28, 3.8, 2); orb('t4_moon', P.jupiter, 1.4, 35, 3.5, 3); orb('t4_moon', P.jupiter, 1.3, 44, 3.2, 4);   // Io Europa Ganymede Callisto
  orb('t4_moon', P.saturn, 1.3, 27, 3.6, 3); orb('t4_icemoon', P.saturn, 0.4, 20, 3.0, 0); orb('t4_icemoon', P.saturn, 0.5, 34, 2.8, 1);       // Titan + two icy ones
  orb('t4_icemoon', P.uranus, 0.42, 16, 2.8, 0); orb('t4_icemoon', P.uranus, 0.36, 22, 2.6, 1); orb('t4_moon', P.uranus, 0.7, 28, 2.4, 4);
  orb('t4_icemoon', P.neptune, 0.8, 18, 3.0, 2);                              // Triton
}

// ---------------------------------------------------------------------------------------------------------------------------------------------
export const T4 = {
  id: 4, key: 'solar', name: 'SOLAR SYSTEM', short: 'SOLAR', noun: 'solar system', tagline: 'Planets are marbles', rStart: 1.4, rAsc: 30, dispH0: 5914 * (30 / 1.4) ** 2, dispH1: 3e12, govMul: 3.8, scoreMul: 81, music: 'solar',
  nowEdible: ['Dust', 'Asteroids', 'Satellites', 'Comets'],
  mood: { name: 'Space', elev: 25, sunColor: 0xfff0d8, sunI: 3.4, hemiSky: 0x3a4a9a, hemiGround: 0x14122c, hemiI: 0.8, fog: 0x04050e, skyTop: 0x000004, skyHor: 0x070a1c, skyGround: 0x02030a, glow: 1.4, exposure: 1.1, bloom: 0.7, cloud: 0, stars: 1, deep: 0x000000, shallow: 0x000000, env: 0.55, cloudCol: 0x000000 },
  world: { mode: 'space', sea: false, E: 480, landR: 380, detScale: 0.04, detK: 0.6, spawnInland: 24, sites: sitesT4, macroGen: macroT4, space: SPACE_T4 },
  createWorld(g, cfg) { return new SpaceWorld(cfg.seed, T4, { mood: cfg.mood, sunAz: undefined, waterSeg: g.Q.waterSeg, terrainLod: false, lowRes: !!g.Q.fpsCap, macroSize: g.Q.fpsCap ? 1024 : 2048 }); },
  *populateGen(game, ctx) {
    const mob = !!(game && game.Q && game.Q.fpsCap);   // phone: no specks below ~0.55 m (they are ~1/3 of the entities and cost the most to draw / cull); the starter packs still hand out small food
    ctx.sLo = mob ? 0.55 : 0.14; ctx.sHi = 20; const w = ctx.world, E = w.sites.byKey.earth; w.homeMode = followsSea(game, w);
    starterPacks(ctx); if (w.homeMode) starterPacks(ctx, 16, { x: E.x, z: E.z, r0: E.rad + 1.2, r1: 30 }); yield; landmarks(ctx); yield;
    const mil = game && game.cfg ? game.cfg.military !== false : true;
    yield* scatterByMass(ctx, groups(mil), Math.max(1, ctx.budget - ctx.mass), { alpha: 1.5 });
  },
  /** spawn angles snap to the 12 starter-pack angles; the hero faces the Sun */
  spawns(game, world, n) { return world.spawnPoints(n, Math.round((game.a0 ?? 0.4) / STEP) * STEP, 24); },
  // integration (verifier t45-v1-V2): big things keep off the 12 start spots (11.7 % of slots had a >= 2.2 m object on the start circle)
  keepOut(ctx, x, z, s) {
    const w = ctx.world, P = ctx._sp || (ctx._sp = Array.from({ length: 12 }, (_, k) => w.spawnPoints(1, k * STEP, 24)[0]).concat(w.homeMode ? [w.sites.byKey.earth] : [])), r = 14 + s * 1.2;
    for (let i = 0; i < P.length; i++) { const dx = x - P[i].x, dz = z - P[i].z; if (dx * dx + dz * dz < r * r) return true; }
    return false;
  },
  // slow rotation of the planets that show it (Earth's continents, Jupiter's red spot ...): static kinds (they block the hero while they are bigger than 2R), so the tier turns their instances itself
  seam(game, prev, pack) { const w = pack.world; return w.homeMode ? homeSeam(game, prev, pack, w.sites.byKey.earth, Y_TOP) : null; },
  tierTick(game, dt, pack) {
    homeTick(game, pack.world);
    const ents = game.ents; if (!ents) return; let L = pack.spin; if (!L) { L = pack.spin = []; for (const [k, r] of [['t4_earth', 0.06], ['t4_jupiter', 0.09], ['t4_mars', 0.05], ['t4_venus', 0.03], ['t4_mercury', 0.03], ['t4_neptune', 0.06], ['t4_sun', 0.012]]) { const b = KINDS[k] && KINDS[k].batch; if (b) for (const e of b.list) L.push([e, r]); } }
    for (let i = 0; i < L.length; i++) { const e = L[i][0]; if (e.alive && !e.abs && e.slot >= 0) { e.yaw += L[i][1] * dt; ents.write(e); } }
  },
};
T4.kinds = ['Asteroids', 'Comets', 'Satellites', 'Moons', 'Planets', 'The Sun'];
