// T5 COSMOS - the tierDef (see README.md): a star-dust plane painted with a nebula web, stars and dust in the voids, galaxies / clusters / black holes along the glowing filaments, THE UNIVERSE at the centre.
// R 1.4 -> 34 local (no rAsc: the finale is engine side, >= 90 % of the mass in Solo); displayed 3 million km -> the observable universe.
//   ladder (hero R -> what it eats): 1.4-5 stars, stardust, small craft / life | 5-12 clusters, nebulae, giants, binaries, nurseries | 12-20 pulsars, magnetars, remnants, black holes | 20-35 galaxies, quasars | 35+ clusters, superclusters, THE UNIVERSE (size 40, ~12 % of the tier's mass)
// Files: t5_models.js (kinds), t5_world.js (web layout / painter / visual config), spacekit.js (SpaceWorld: ground disc, sky, lights, decor), spaceplace.js (placers, hostile drift), spacegeo.js (geometry helpers).
import { KINDS, scatterByMass, TAU, clamp, lerp } from './kit.js';
import './t5_models.js';
import { SpaceWorld, spaceLv } from './spacekit.js';
import { lateTick } from './late_play.js';
import { spaceKit } from './spaceplace.js';
import { T5L, U5, sitesT5, macroT5, SPACE_T5, edgePoint } from './t5_world.js';
import './t4_models.js';
import { thin } from './space_models.js';
import { KS, mirrorKinds, mirrorGen, spaceSeam, followsSpace, homeTick } from './space.js';
mirrorKinds(4, 5);   // what is left of the solar system goes on existing in the cosmos, as crumbs
const DISC = 480 * KS + 1.2;   // the solar system's disc, in this world's numbers

const STEP = TAU / 12;
const OVERSPEND = 1.0;   // knob: the biggest things can lose 0-3 % of their mass to full ground (claims); >1 asks for a little more
const MID_SHARE = 0.09, MID_ALPHA = 2.2, MID_LO = 0.8;   // extra pass of small / mid things: share of the budget and the alpha of its size spectrum
const LIM = Math.round(430 * U5 * 0.94) - 4;   // things are kept inside the playable disc (hero limit = 0.94 E)
const { clear, zones, mixPlace, wander, hostile } = spaceKit(LIM);

// ---------------------------------------------------------------------------------------------------------------------------------------------
// placers (all return the shared ctx.tmpPt; the Universe's exclusion body is never overlapped)
// ---------------------------------------------------------------------------------------------------------------------------------------------
const _p = { x: 0, z: 0 };
/** big things (s > 2.4) keep away from the 12 spawn points so the first seconds never start next to a wall of a giant star */
const nearSpawn = (S, w, x, z, s) => {
  if (s < 2.4) return false;
  const P = S._sp || (S._sp = Array.from({ length: 12 }, (_, k) => w.spawnPoints(1, k * STEP, 24)[0])), r = 16 + s * 1.2;
  for (let i = 0; i < 12; i++) { const dx = x - P[i].x, dz = z - P[i].z; if (dx * dx + dz * dz < r * r) return true; }
  return false;
};
/** along the cosmic web: a filament (probability ~ its length x weight) or a node (probability pNode), scattered by `spread` m around it (the spread widens with every failed try, so a crowded web
 *  pushes big things outwards instead of dropping them); `claimK` (the group's claim factor) lets the placer find free ground by itself */
const web = (spread, pNode = 0.25, claimK = 0) => (rng, s, ctx) => {
  const S = ctx.world.sites, nn = S.nodes, E = S.edges; if (!S.cum) { let a = 0; S.cum = E.map((e) => (a += e.len * e.w)); }
  const tot = S.cum[S.cum.length - 1], rad = s * claimK;
  for (let t = 0; t < 60; t++) {
    const sp = spread * Math.pow(1.07, t); let x, z;
    if (rng.next() < pNode) { const nd = nn[1 + Math.floor(rng.next() * (nn.length - 1))]; x = nd.x + rng.gauss() * sp * 1.6; z = nd.z + rng.gauss() * sp * 1.6; }
    else { const u = rng.next() * tot; let i = 0; while (S.cum[i] < u) i++; edgePoint(E[i], rng.next(), _p); x = _p.x + rng.gauss() * sp; z = _p.z + rng.gauss() * sp; }
    if (Math.hypot(x, z) > LIM - 4 || !clear(S, x, z, s * 0.45) || nearSpawn(S, ctx.world, x, z, s) || (rad > 0 && !ctx.free(x, z, rad))) continue;
    const p = ctx.tmpPt; p.x = x; p.z = z; p.body = null; return p;
  }
  return null;
};
/** anywhere (uniform): same self-check of free ground for claimed groups */
const anywhere = (claimK = 0) => (rng, s, ctx) => {
  const S = ctx.world.sites, rad = s * claimK;
  for (let t = 0; t < 30; t++) {
    const r = Math.sqrt(lerp(14 * 14, LIM * LIM, rng.next())), a = rng.range(0, TAU), x = Math.cos(a) * r, z = Math.sin(a) * r;
    if (!clear(S, x, z, s * 0.5) || nearSpawn(S, ctx.world, x, z, s) || (rad > 0 && !ctx.free(x, z, rad))) continue;
    const p = ctx.tmpPt; p.x = x; p.z = z; p.body = null; return p;
  }
  return null;
};
const ZALL = zones([[1, 14, LIM]]);
const mixW = (spread, pNode, pWeb, ck = 0) => mixPlace(web(spread, pNode, ck), anywhere(ck), pWeb);

// ---------------------------------------------------------------------------------------------------------------------------------------------
// groups of the Katamari distribution: WHAT sits in each size bin. Sizes = entity sizes in m (a kind's size x scale). Weight = share of a bin's mass.
// ---------------------------------------------------------------------------------------------------------------------------------------------
const groups = (mil) => {
  const G = [
    // small things the first minute lives on (R 1.4 - 5)
    { kind: 't5_star', weight: 3.2, minSize: 0.14, maxSize: 6.6, place: mixW(34, 0.2, 0.45) },
    { kind: 't5_dust', weight: 1.4, minSize: 0.14, maxSize: 3.2, place: ZALL },
    { kind: 't5_beacon', weight: 0.35, minSize: 0.2, maxSize: 3.2, place: ZALL },
    { kind: 't5_sail', weight: 0.6, minSize: 0.2, maxSize: 3.5, place: ZALL, opts: wander(1.2, 80, { turn: 0.6 }) },
    { kind: 't5_swarm', weight: 0.5, minSize: 0.6, maxSize: 7, place: ZALL, opts: wander(1.8, 100, { turn: 0.8 }) },
    { kind: 't5_koi', weight: 0.55, minSize: 0.25, maxSize: 3.8, place: ZALL, opts: wander(2.4, 60, { turn: 1.2, bob: 0.15 }) },
    { kind: 't5_jelly', weight: 0.4, minSize: 0.8, maxSize: 10, place: ZALL, opts: wander(1.1, 70, { turn: 0.5, bob: 0.08 }) },
    // giants, gas, clusters (R 4 - 14)
    { kind: 't5_giant', weight: 1.0, minSize: 2.6, maxSize: 11, place: mixW(38, 0.25, 0.5, 0.4), claim: true, claimK: 0.4 },
    { kind: 't5_binary', weight: 0.7, minSize: 3, maxSize: 12, place: mixW(38, 0.25, 0.5, 0.4), claim: true, claimK: 0.4 },
    { kind: 't5_nebula', weight: 3.0, minSize: 1, maxSize: 15, place: mixW(30, 0.3, 0.75, 0.3), claim: true, claimK: 0.3 },
    { kind: 't5_dark', weight: 1.0, minSize: 1.5, maxSize: 12, place: mixW(40, 0.2, 0.5, 0.3), claim: true, claimK: 0.3 },
    { kind: 't5_cluster', weight: 1.0, minSize: 4, maxSize: 15, place: mixW(30, 0.3, 0.7, 0.4), claim: true, claimK: 0.4 },
    { kind: 't5_planetary', weight: 0.5, minSize: 5, maxSize: 14, place: mixW(40, 0.2, 0.5, 0.4), claim: true, claimK: 0.4 },
    { kind: 't5_nursery', weight: 0.6, minSize: 6, maxSize: 16, place: web(26, 0.4, 0.45), claim: true, claimK: 0.45 },
    { kind: 't5_ark', weight: 0.35, minSize: 3, maxSize: 14, place: anywhere(0.4), claim: true, claimK: 0.4, opts: wander(0.9, 120, { turn: 0.3 }) },
    { kind: 't5_clipper', weight: 0.3, minSize: 2.5, maxSize: 10, place: anywhere(0.4), claim: true, claimK: 0.4, opts: wander(1.6, 110, { turn: 0.4 }) },
    { kind: 't5_gate', weight: 0.3, minSize: 3, maxSize: 12, place: mixW(30, 0.3, 0.5, 0.45), claim: true, claimK: 0.45 },
    // compact objects (R 10 - 22)
    { kind: 't5_remnant', weight: 0.6, minSize: 5, maxSize: 17, place: mixW(28, 0.3, 0.7, 0.45), claim: true, claimK: 0.45 },
    { kind: 't5_pulsar', weight: 0.9, minSize: 4, maxSize: 18, place: mixW(34, 0.25, 0.55, 0.5), claim: true, claimK: 0.5 },
    { kind: 't5_magnetar', weight: 0.5, minSize: 10, maxSize: 22, place: web(28, 0.3, 0.5), claim: true, claimK: 0.5 },
    { kind: 't5_blackhole', weight: 1.5, minSize: 7, maxSize: 32, place: web(24, 0.35, 0.5), claim: true, claimK: 0.5 },
    { kind: 't5_quasar', weight: 0.6, minSize: 16, maxSize: 36, place: web(18, 0.5, 0.42), claim: true, claimK: 0.42 },
    { kind: 't5_dyson', weight: 0.15, minSize: 5, maxSize: 17, place: anywhere(0.45), claim: true, claimK: 0.45 },
    { kind: 't5_ringworld', weight: 0.12, minSize: 12, maxSize: 28, place: anywhere(0.45), claim: true, claimK: 0.45 },
    { kind: 't5_whale', weight: 0.2, minSize: 6, maxSize: 24, place: anywhere(0.4), claim: true, claimK: 0.4, opts: wander(1.8, 150, { turn: 0.25, bob: 0.05 }) },
    { kind: 't5_serpent', weight: 0.15, minSize: 8, maxSize: 30, place: anywhere(0.4), claim: true, claimK: 0.4, opts: wander(2.2, 160, { turn: 0.3 }) },
    // galaxies and what they belong to (R 16 - 34)
    { kind: 't5_dwarfgal', weight: 0.8, minSize: 8, maxSize: 24, place: web(30, 0.3, 0.34), claim: true, claimK: 0.34 },
    { kind: 't5_elliptical', weight: 1.0, minSize: 14, maxSize: 34, place: web(26, 0.4, 0.34), claim: true, claimK: 0.34 },
    { kind: 't5_spiral', weight: 1.8, minSize: 18, maxSize: 40, place: web(22, 0.35, 0.34), claim: true, claimK: 0.34 },
    { kind: 't5_barred', weight: 1.0, minSize: 18, maxSize: 38, place: web(22, 0.35, 0.34), claim: true, claimK: 0.34 },
    { kind: 't5_gcluster', weight: 1.0, minSize: 26, maxSize: 40, place: web(14, 0.6, 0.34), claim: true, claimK: 0.34 },
    { kind: 't5_supercluster', weight: 0.6, minSize: 28, maxSize: 40, place: web(10, 0.8, 0.34), claim: true, claimK: 0.34 },
  ];
  if (mil) G.push(
    { kind: 't5_drone', weight: 0.5, minSize: 0.25, maxSize: 3.2, place: ZALL, opts: hostile(2.6, 90, 4.0) },
    { kind: 't5_armada', weight: 0.35, minSize: 4, maxSize: 14, place: anywhere(0.4), claim: true, claimK: 0.4, opts: hostile(2.0, 100, 3.6) },
    { kind: 't5_dread', weight: 0.3, minSize: 8, maxSize: 26, place: anywhere(0.4), claim: true, claimK: 0.4, opts: hostile(1.3, 110, 3.4) },
    { kind: 't5_breaker', weight: 0.1, minSize: 16, maxSize: 34, place: anywhere(0.45), claim: true, claimK: 0.45, opts: hostile(0, 1, 3.6) },
  );
  return thin(G);
};

// ---------------------------------------------------------------------------------------------------------------------------------------------
// starter packs: at each of the 12 spawn angles ~12.5 mass of small things 4..30 m around the spawn (the Katamari distribution alone leaves 0.1-4 there)
// ---------------------------------------------------------------------------------------------------------------------------------------------
const STARTERS = [
  { key: 't5_star', lo: 0.15, hi: 1.5, w: 4 }, { key: 't5_dust', lo: 0.15, hi: 0.9, w: 2 }, { key: 't5_beacon', lo: 0.2, hi: 0.8, w: 0.8 },
  { key: 't5_sail', lo: 0.4, hi: 1.4, w: 0.8 }, { key: 't5_koi', lo: 0.3, hi: 1.5, w: 0.8 }, { key: 't5_swarm', lo: 0.8, hi: 1.8, w: 0.4 },
];
function starterPacks(ctx, target = 12.5, home = null) {
  const w = ctx.world, rng = ctx.rng, S = w.sites, tw = STARTERS.reduce((a, b) => a + b.w, 0);
  for (let k = 0; k < 12; k++) {
    const sp = w.spawnPoints(1, k * STEP, 24)[0], isHome = !!home && Math.hypot(sp.x - home.x, sp.z - home.z) < 1; let mass = 0, guard = 0;
    while (mass < target * (isHome ? 1.6 : 1) && guard++ < 1200) {
      let u = rng.next() * tw, st = STARTERS[0]; for (const q of STARTERS) { if ((u -= q.w) <= 0) { st = q; break; } }
      const kd = KINDS[st.key], s = st.lo * Math.pow(st.hi / st.lo, rng.next()), t = rng.range(0, TAU), r = isHome ? rng.range(DISC + 0.8, DISC + 20) : rng.range(4, 30), x = sp.x + Math.cos(t) * r, z = sp.z + Math.sin(t) * r;
      if (!clear(S, x, z, s * 0.5) || Math.hypot(x, z) > LIM - 2) continue;
      const o = { s: s / kd.size, yaw: rng.range(0, TAU) };
      if (kd.ai === 'drift') o.drift = { type: 'wander', home: { x, z }, rad: 14, spd: rng.range(0.3, 0.7), turn: 0.8, keep: 'land', bob: st.key === 't5_koi' ? 0.15 * s : 0 };
      ctx.add(st.key, x, z, o); mass += kd.mass * Math.pow(s / kd.size, 3);
    }
  }
}

// spinning things (rad/s; the sign is picked per entity): pulsar period 8 s (>= 7 s: slow, smooth sweeps, nothing flashes)
const SPIN = { t5_pulsar: 0.78, t5_magnetar: 0.35, t5_binary: 0.5, t5_gate: 0.28, t5_blackhole: 0.14, t5_dyson: 0.14, t5_cluster: 0.12, t5_quasar: 0.1, t5_ringworld: 0.1, t5_planetary: 0.1, t5_giant: 0.06, t5_remnant: 0.04, t5_spiral: 0.035, t5_barred: 0.035, t5_gcluster: 0.03, t5_supercluster: 0.03, t5_universe: 0.025 };

// ---------------------------------------------------------------------------------------------------------------------------------------------
export const T5 = {
  id: 5, key: 'cosmos', name: 'COSMOS', short: 'COSMOS', noun: 'universe', tagline: 'Stars are dust', rStart: 1.4, rAsc: null, rEnd: 34, dispH0: 3e12, dispH1: 1e26, govMul: 3.3, scoreMul: 243, music: 'cosmos',
  nowEdible: ['Stars', 'Nebulae', 'Black holes', 'Galaxies'],
  mood: { name: 'Cosmos', elev: 30, sunColor: 0xf0ece6, sunI: 3.6, hemiSky: 0x3c4466, hemiGround: 0x18161f, hemiI: 0.6, fog: 0x03030a, skyTop: 0x000002, skyHor: 0x030308, skyGround: 0x010108, glow: 2.0, exposure: 1.05, bloom: 0.45, cloud: 0, stars: 1, deep: 0x000000, shallow: 0x000000, env: 0.6, cloudCol: 0x000000 },
  world: { mode: 'space', sea: false, E: 430 * U5, landR: 335 * U5, detScale: 0.03, detK: 0.5, spawnInland: 24, sites: sitesT5, macroGen: macroT5, space: SPACE_T5 },
  createWorld(g, cfg) { return new SpaceWorld(cfg.seed, T5, { level: spaceLv(g), mood: cfg.mood, sunAz: undefined, waterSeg: g.Q.waterSeg, terrainLod: false, lowRes: !!g.Q.fpsCap, macroSize: g.Q.fpsCap ? 1024 : 2048 }); },
  *populateGen(game, ctx) {
    const w = ctx.world; let site = null;
    if (followsSpace(game, w) && game.tier === 4) { site = w.spawnPoints(1, Math.round((game.a0 ?? 0.4) / STEP) * STEP, 24)[0]; site = { x: site.x, z: site.z }; w.sites.bodies.push({ x: site.x, z: site.z, r: DISC, kind: 'home' }); }   // nothing of this world lies inside the solar system
    ctx.sLo = 0.14; ctx.sHi = 40; starterPacks(ctx, 20, site); yield;
    if (site) yield* mirrorGen(game, ctx, site, 5, game.Q && game.Q.fpsCap ? 0.035 : 0.02);
    ctx.add('t5_universe', 0, 0, { s: 1, yaw: 0 }); yield;                                                   // the finale: ~12 % of the tier's mass, edible from R = 32 on (size 40 <= 1.25 R)
    const mil = game && game.cfg ? game.cfg.military !== false : true;
    const G = groups(mil), rest = Math.max(1, ctx.budget - ctx.mass), P2 = rest * MID_SHARE;
    ctx.sLo = MID_LO; ctx.sHi = 13; yield* scatterByMass(ctx, G, P2, { alpha: MID_ALPHA });                        // pass 1: a flat-ish spectrum of small / mid things (stars, gas, craft, life): keeps food within reach at R 2 - 12
    ctx.sLo = 0.14; ctx.sHi = 40; yield* scatterByMass(ctx, G, Math.max(1, ctx.budget - ctx.mass) * OVERSPEND, { alpha: 1.5 });   // pass 2: the Katamari spectrum for the rest (the big end gets what is left of the budget)
  },
  /** spawn angles snap to the 12 starter-pack angles; two rivals start on opposite sides of the plane */
  spawns(game, world, n) { return world.spawnPoints(n, Math.round((game.a0 ?? 0.4) / STEP) * STEP, 24); },
  seam(game, prev, pack) { const w = pack.world; return w.site ? spaceSeam(game, prev, pack, w.site) : null; },
  tierTick(game, dt, pack) {
    homeTick(game, pack.world); lateTick(game, dt, pack);
    const ents = game.ents; if (!ents) return; let L = pack.spin; if (!L) { L = pack.spin = []; for (const k in SPIN) { const b = KINDS[k] && KINDS[k].batch; if (b) for (const e of b.list) L.push([e, SPIN[k] * (((e.id | 0) & 1) ? 1 : -1)]); } }
    for (let i = 0; i < L.length; i++) { const e = L[i][0]; if (e.alive && !e.abs && e.slot >= 0) { e.yaw += L[i][1] * dt; ents.write(e); } }
  },
};
T5.kinds = ['Stars', 'Nebulae', 'Black holes', 'Galaxies', 'Clusters', 'The Universe'];
