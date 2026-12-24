// T1 ISLES - the world after the city: the same sea, seen from higher up. The island the hero grew up on sits at the origin at its true scale K (it is the
// real island: its meshes are moved over at the swap, see mini.js retainCity), around it more city islands made by the same generator from other seeds, wild
// islands of every size, and the tier-0 ships at scale K. Nothing here is modelled separately from the city.
//
// What can be eaten:  buildings (one hidden entity per building of every city island: when it is grabbed the building's real mesh goes and a box of its size and
// colour flies into the mouth), ships, rocks, islets, and finally whole islands (one hidden entity per island).
import * as THREE from 'three';
import { def, KINDS, scatterByMass, defaultBudget, TAU, RNG } from './kit.js';
import { Noise } from '../util.js';
import { IslesWorld } from './isles_world.js';
import { FAR_E, MOODS } from '../world.js';
import { lateTick } from './late_play.js';
import './spaceplace.js';   /* DRIFT.hostile */
import { miniMatsGen, islandDataGen, islandMeshGen, placeIsland, homeIslandGen, retainCity, eatBuilding, eatHomeBuilding, grabBuilding, grabHomeBuilding, grabIsland, wildData, addBoxLod } from './mini.js';

export const K1 = 1.4 / 120;
/** the light of the city's evening and night goes on in every sea: with the plain moods the picture dropped to half its brightness at the first re-base and a monster at night was a black shape */
export const SEA_MOOD = { day: {}, sunset: { ...MOODS.sunset.street }, night: { ...MOODS.night.street } };
const SAND = 0xd8c48e, GRASS = 0x5f8f3e, FOREST = 0x2f5a2c, ROCK = 0x77736a, _c = new THREE.Color();

def('t1_bld', 'structure', (m) => { m.box(1, 1, 1, 0, 0.5, 0, 0xffffff); }, { tier: 1, name: 'Building', size: 1, massMul: 0.5, passable: true });
/** ---- DEEP SEA ---- a model that sits in the sea with nothing under the waterline: every vertex below it is lifted onto it (the lower halves of the islets' domes and
 *  beach rings were seen from under the water as floating lenses, tens of metres deep at the archipelago's scale; the surface seen from below now hides the rest) */
export const aboveSea = (fn) => (m) => { fn(m); const p = m.p; for (let i = 1; i < p.length; i += 3) if (p[i] < 0) p[i] = 0; };
def('t1_isle', 'nature', aboveSea((m) => { m.cyl(0.86, 1.0, 0.05, 0, 0.0, 0, SAND, 18); m.sph(0.8, 0, 0.0, 0, GRASS, { sy: 0.22 }, 14); m.sph(0.42, 0.1, 0.1, -0.08, FOREST, { sy: 0.3 }, 10); }), { tier: 1, name: 'Island', size: 1.9, massMul: 4, passable: true });
def('t1_islet', 'nature', aboveSea((m) => {
  m.cyl(0.5, 0.62, 0.06, 0, 0.0, 0, SAND, 12); m.sph(0.46, 0, 0.03, 0, GRASS, { sy: 0.35 }, 10); m.ico(0.16, 0.2, 0.14, 0.1, ROCK, { sy: 0.8 }); m.ico(0.11, -0.24, 0.1, -0.16, ROCK);
  for (const [x, z, s] of [[0.05, -0.1, 1], [-0.15, 0.12, 0.8], [0.22, -0.2, 0.7], [-0.05, 0.28, 0.9], [-0.28, -0.05, 0.75], [0.12, 0.2, 0.85]]) { m.cyl(0.012 * s, 0.016 * s, 0.07 * s, x, 0.17, z, 0x5a4630, 5); m.cone(0.075 * s, 0.2 * s, x, 0.17 + 0.13 * s, z, FOREST, 6); }
}), { tier: 1, name: 'Islet', size: 1, massMul: 1.6, pxCap: 3 });
def('t1_rock', 'nature', aboveSea((m) => { m.ico(0.42, 0, 0.1, 0, ROCK, { sy: 1.15 }); m.ico(0.25, 0.3, 0.03, 0.18, 0x6a665e, { sy: 0.9 }); m.ico(0.2, -0.28, 0.0, -0.2, 0x827e74); }), { tier: 1, name: 'Sea rock', size: 0.8, massMul: 1.6, pxCap: 3 });
// the city's own ships and sea life, at the scale of this world
const mini = (id, src, label, o = {}) => def(id, KINDS[src] ? KINDS[src].cat : 'vehicle', (m) => { KINDS[src].build(m); for (let i = 0; i < m.p.length; i++) m.p[i] *= K1; }, { tier: 1, name: label, ai: 'drift', speed: 0.2, tint: KINDS[src] && KINDS[src].tint, ...o });
mini('t1_sail', 'sailboat', 'Sailboat'); mini('t1_fish', 'fishboat', 'Fishing boat'); mini('t1_cargo', 'cargoship', 'Cargo ship'); mini('t1_tanker', 'tanker', 'Tanker'); mini('t1_whale', 'whale', 'Whale', { massMul: 1.2 });

// the navy: hull with a raked bow, a stepped island, masts, guns / a flight deck with parked jets. 155 m and 330 m long (K1 = units per metre), front = +z
const hull = (m, L, B, H, col, flare = 1) => { const st = [[-0.5, 0.86, 1], [-0.2, 1, 1], [0.2, 0.96, 1.02], [0.38, 0.6, 1.1], [0.5, 0.04, 1.25]]; for (let i = 0; i + 1 < st.length; i++) { const [z0, w0, h0] = st[i], [z1, w1, h1] = st[i + 1], a = w0 * B / 2, b = w1 * B / 2, za = z0 * L, zb = z1 * L, k = 0.72; for (const s of [-1, 1]) { const A = [s * a * k, 0, za], C = [s * b * k, 0, zb], D = [s * b * flare, H * h1, zb], E = [s * a * flare, H * h0, za]; if (s > 0) m.quad(A, E, D, C, col); else m.quad(A, C, D, E, col); } m.quad([-a * flare, H * h0, za], [-b * flare, H * h1, zb], [b * flare, H * h1, zb], [a * flare, H * h0, za], 0x4c5054); } const a = 0.86 * B / 2; m.quad([-a * 0.72, 0, -L / 2], [-a * flare, H, -L / 2], [a * flare, H, -L / 2], [a * 0.72, 0, -L / 2], col); };
def('t1_destroyer', 'military', (m) => { const u = K1, G = 0x7d868e, D = 0x656d74; hull(m, 155 * u, 20 * u, 9 * u, G); const b = (w, h, d, y, z, c = G, x = 0) => m.box(w * u, h * u, d * u, x * u, (y + h / 2) * u, z * u, c); b(15, 7, 34, 9, 14); b(13, 6, 18, 16, 18, 0x8b949c); b(9, 4, 9, 22, 20, D); b(2, 14, 2, 24, 15, D); b(12, 6, 26, 9, -26); b(6, 9, 8, 15, -8, 0x54595e); b(6, 9, 8, 15, -26, 0x54595e); b(5, 4, 6, 10, 48, 0x8b949c); m.cyl(0.5 * u, 0.5 * u, 11 * u, 0, 12.5 * u, 55 * u, D, 5, { rx: Math.PI / 2 }); b(14, 0.4, 20, 9.2, -62, 0x3c4144); }, { tier: 1, name: 'Destroyer', size: 1.1, ai: 'drift', speed: 0.35, massMul: 1.2 });
def('t1_carrier', 'military', (m) => { const u = K1, G = 0x747c83; hull(m, 330 * u, 42 * u, 18 * u, G, 1.5); const b = (w, h, d, x, y, z, c = G) => m.box(w * u, h * u, d * u, x * u, (y + h / 2) * u, z * u, c); b(74, 1.6, 300, -3, 18.5, -8, 0x3e4246); b(1, 0.3, 190, -14, 20.2, 10, 0xc8c8b8); b(12, 16, 34, 28, 20, -30, 0x88919a); b(9, 8, 16, 28, 36, -26, 0x7a838b); b(1.6, 18, 1.6, 28, 44, -28, 0x5c6369); for (let i = 0; i < 9; i++) { b(4, 3, 16, i % 2 ? 22 : 15, 20, 70 - i * 13, 0x9aa3ab); b(13, 0.8, 6, i % 2 ? 22 : 15, 21, 68 - i * 13, 0x8d969e); } }, { tier: 1, name: 'Aircraft carrier', size: 2.4, ai: 'drift', speed: 0.3, massMul: 1.2 });

const FORMAT = { id: 1, key: 'country', name: 'ISLES', noun: 'sea', tagline: 'The sea is a puddle', rStart: 1.4, rAsc: 30, dispH0: 276, dispH1: 5914, govMul: 2.0, scoreMul: 3, music: 'country' };

/** one hidden entity per building of a city island: grabbed, the building itself flies into the mouth */
function addBuildings(ctx, isl, world) {
  const k = isl.k;
  isl.blds.forEach((b, i) => {
    const wv = b.w * k, hv = b.h * k, dv = b.d * k, size = 0.6 * Math.max(wv, hv, dv) + 0.4 * Math.cbrt(wv * hv * dv), p = isl.to(b.cx, b.cz);
    ctx.add('t1_bld', p.x, p.z, { s: size, y: b.y * k, yaw: isl.rot, init: (e, ents) => {
      e.prox = { fixed: true, grab: (en) => (isl.home ? grabHomeBuilding(world.group, isl, i, en) : grabBuilding(world.group, isl, i, en)), gone: () => (isl.home ? eatHomeBuilding(isl, i) : eatBuilding(isl, i)) };
      e.sx = e.sy = e.sz = 0; ents.write(e); b.e = e;
    } });
  });
}
/** the hidden entity of an island: grabbed, the island leaves the world at once (heights, shore, its buildings' entities) and its meshes follow the entity into the mouth */
function isleProx(isl, world) {
  const take = () => { if (!isl.dead) world.pendingKill.push(isl); world.takeIsle(isl); };
  return { fixed: true, grab: (e) => { take(); return grabIsland(world.group, isl, e, () => world.dropIsle(isl)); }, gone: () => { take(); world.dropIsle(isl); } };
}
function addIsleEntity(ctx, isl, world) {
  ctx.add('t1_isle', isl.cx, isl.cz, { s: isl.world.R0 * isl.k, y: 0, yaw: isl.rot, init: (e, ents) => { e.prox = isleProx(isl, world); e.sx = e.sy = e.sz = 0; ents.write(e); isl.e = e; } });
  ctx.claim(isl.cx, isl.cz, isl.rad + 5);
}

export const T1 = {
  ...FORMAT,
  nowEdible: ['Buildings', 'Ships', 'Islets'],
  mood: SEA_MOOD, world: { mode: 'terrain', sea: true, E: 560 },
  massBudget: () => defaultBudget(T1, 2.4),
  createWorld(game, cfg) {
    const Q = (game && game.Q) || {}, prev = game && game.world && !game.world.tierId ? game.world : null;
    return new IslesWorld(cfg.seed, T1, { mood: cfg.mood, sunAz: prev ? prev.sunAz : undefined, waterSeg: Q.waterSeg, unit: K1, depthN: Q.fpsCap ? 1024 : 2048 });
  },
  *populateGen(game, ctx) {
    const w = ctx.world, rng = ctx.rng, Q = (game && game.Q) || {}, mob = !!Q.fpsCap, k = w.unit, seed = (game.cfg.seed | 0) >>> 0;
    const prev = game.world && !game.world.tierId && game.city && game.city.buildings ? { world: game.world, city: game.city } : null;
    const mats = (w.mats = yield* miniMatsGen(w.mood.glow || 0)); if (mats.scars && prev) mats.scars.amt.value = 0; w.pendingKill = []; w.level = 1; ctx.sLo = mob ? 0.2 : 0.12;
    const wopts = prev ? { ...prev.world.opts, terrainLod: false } : { mood: w.moodKey, sizeMul: 1, scale: Q.cityK || 1 }, base = wopts.scale ?? 1, stride = mob ? 5 : 3;
    // ---- the home island at the origin
    let home;
    if (prev) { home = yield* homeIslandGen(prev.world, prev.city); home.fine = true; yield; addBoxLod(home, mats); yield; }
    else { home = yield* islandDataGen(seed, wopts, 1); yield* islandMeshGen(home, mats, { stride }); home.homeMade = true; }
    placeIsland(home, 0, 0, 0, k); w.addIsle(home); w.home = home; addBuildings(ctx, home, w); addIsleEntity(ctx, home, w); yield;
    // ---- sister cities: the same generator, other seeds, other sizes (distance from home, size relative to home)
    const plan = mob ? [[36, 0.5], [70, 1.0], [120, 0.45], [190, 0.8], [270, 0.55]] : [[34, 0.5], [58, 0.8], [84, 1.0], [112, 0.4], [146, 0.75], [176, 0.5], [214, 1.0], [250, 0.6], [292, 0.85], [338, 0.45], [386, 0.7]];
    const a0 = rng.range(0, TAU); let n = 0;
    for (const [dist, mul] of plan) {
      const isl = yield* islandDataGen((seed * 7919 + 101 * ++n) >>> 0, { ...wopts, scale: base * mul, isle: true }, 1); yield* islandMeshGen(isl, mats, { stride });
      const rad = isl.world.R0 * 1.15 * k; let d = dist, a = a0 + n * 2.39996, x = 0, z = 0;
      for (let t = 0; t < 12; t++) { x = Math.cos(a) * d; z = Math.sin(a) * d; if (!w.isles.some((o) => Math.hypot(o.cx - x, o.cz - z) < o.rad + rad + 14)) break; d += 16; a += 0.35; }
      placeIsland(isl, x, z, rng.range(0, TAU), k); w.addIsle(isl); addBuildings(ctx, isl, w); addIsleEntity(ctx, isl, w); yield;
    }
    // ---- everything else by the engine's Katamari distribution: ships and rocks at the small end, islets, then wild islands of every size
    const free = (x, z, r) => !w.isles.some((o) => Math.hypot(o.cx - x, o.cz - z) < o.rad + r) && ctx.free(x, z, r);
    const sea = (keep, pad) => (r, s) => { const E = w.limit * 0.98; for (let i = 0; i < 40; i++) { const x = r.range(-E, E), z = r.range(-E, E), d = Math.hypot(x, z); if (d > E || d < keep + s * 0.6) continue; if (!free(x, z, s * pad + 1)) continue; ctx.tmpPt.x = x; ctx.tmpPt.z = z; return ctx.tmpPt; } return null; };
    const near = (r, s) => { for (let i = 0; i < 40; i++) { const o = w.isles[Math.floor(r.next() * w.isles.length)], a = r.range(0, TAU), d = o.rad * r.range(1.15, 2.4) + s, x = o.cx + Math.cos(a) * d, z = o.cz + Math.sin(a) * d; if (Math.hypot(x, z) < 30 || Math.hypot(x, z) > w.limit * 0.97 || w.heightAt(x, z) > -0.2 * k * 60) continue; ctx.tmpPt.x = x; ctx.tmpPt.z = z; return ctx.tmpPt; } return null; };
    const held = (w.held = prev ? [] : null), lie = held ? (e, ents) => { e._s0 = [e.sx, e.sy, e.sz]; e.sx = e.sy = e.sz = 0; ents.write(e); held.push(e); } : undefined;
    // wild islands come in chains (archipelagos with open sea between), not as an even sprinkle
    const hubs = []; for (let t = 0; t < 400 && hubs.length < 9; t++) { const a = rng.range(0, TAU), d = rng.range(110, w.limit * 0.86), x = Math.cos(a) * d, z = Math.sin(a) * d; if (!hubs.some((h) => Math.hypot(h.x - x, h.z - z) < 150)) hubs.push({ x, z, a: rng.range(0, TAU) }); }
    const chain = (r, s) => { for (let i = 0; i < 60; i++) { const h = hubs[Math.floor(r.next() * hubs.length)], u = (r.next() + r.next() + r.next() - 1.5) * 120, v = (r.next() + r.next() - 1) * 34, x = h.x + Math.cos(h.a) * u - Math.sin(h.a) * v, z = h.z + Math.sin(h.a) * u + Math.cos(h.a) * v, d = Math.hypot(x, z); if (d > w.limit * 0.97 || d < 44 + s * 0.6 || !free(x, z, s * 0.62 + 1)) continue; ctx.tmpPt.x = x; ctx.tmpPt.z = z; return ctx.tmpPt; } return sea(44, 0.75)(r, s); };
    const sail = (rad, spd) => (s, r, pt) => ({ drift: { type: 'wander', home: { x: pt.x, z: pt.z }, rad, keep: 'sea', depth: 0.15, turn: 0.4, bob: 0.004 + 0.004 * s, spd: spd * (0.6 + 0.8 * r.next()) } });
    const KS = (id) => KINDS[id].size;
    const G = [
      { kind: 't1_sail', weight: 0.35, minSize: 0.12, maxSize: Math.max(0.5, KS('t1_sail') * 2.2), place: near, opts: sail(14, 0.22) },
      { kind: 't1_fish', weight: 0.45, minSize: 0.14, maxSize: Math.max(0.7, KS('t1_fish') * 2.4), place: near, opts: sail(18, 0.25) },
      { kind: 't1_whale', weight: 0.2, minSize: 0.14, maxSize: 0.9, place: sea(34, 0.6), opts: sail(40, 0.3) },
      { kind: 't1_cargo', weight: 1.4, minSize: 0.45, maxSize: Math.max(2.6, KS('t1_cargo') * 2.2), place: sea(34, 0.6), opts: sail(70, 0.3) },
      { kind: 't1_tanker', weight: 1.2, minSize: 0.55, maxSize: Math.max(3.2, KS('t1_tanker') * 2.4), place: sea(38, 0.6), opts: sail(80, 0.26) },
      { kind: 't1_rock', weight: 0.2, minSize: 0.14, maxSize: 1.5, place: near },
      { kind: 't1_islet', weight: 3.2, minSize: 0.5, maxSize: 6.5, place: sea(30, 0.7), claim: true, claimK: 0.7, opts: (s, r, pt) => (prev && Math.hypot(pt.x, pt.z) < 56 ? { init: lie } : {}) },   /* OPEN SEA: the ones a city monster can swim to also wait under the sea */
      { kind: 't1_isle', weight: 3.0, minSize: 5.5, maxSize: 36, place: chain, claim: true, claimK: 0.66, opts: () => ({ wild: true }) },
    ];
    const i0 = ctx.plan.length; yield* scatterByMass(ctx, G, ctx.budget - ctx.mass, { alpha: 1.9 });
    // ---- carrier groups on patrol: from here on somebody answers (js/tiers/late_play.js, DRIFT.hostile). One shot a second at most for the whole sea
    if (!game.cfg || game.cfg.military !== false) for (const d of [48, 95, 150, 215, 290, 380]) {
      let c = null; for (let t = 0; t < 30 && !c; t++) { const a = rng.range(0, TAU), x = Math.cos(a) * d, z = Math.sin(a) * d; if (free(x, z, 9)) c = { x, z }; } if (!c) continue; const nd = mob ? 3 : 5, face = rng.range(0, TAU);
      const ship = (k, x, z, rg) => ctx.add(k, x, z, { s: 1, yaw: face, drift: { type: 'hostile', home: { x, z }, rad: 26, spd: 0.34, turn: 0.18, keep: 'sea', depth: 0.1, minR: 1.7, gap: 2.4, rg, cd: rng.range(2, 9), every: k === 't1_carrier' ? 5 : 7 } });
      ship('t1_carrier', c.x, c.z, 34); for (let i = 0; i < nd; i++) { const a = face + (i / nd) * TAU, x = c.x + Math.sin(a) * 5.5, z = c.z + Math.cos(a) * 5.5; if (free(x, z, 1)) ship('t1_destroyer', x, z, 30); }
    }
    // ---- the wild islands the distribution asked for
    const cap = mob ? 250 : 900; let wi = 0;
    for (let i = i0; i < ctx.plan.length; i++) {
      const p = ctx.plan[i]; if (p.kind !== 't1_isle' || !p.o.wild) continue;
      const isl = wildData((seed * 31 + 977 * ++wi) >>> 0, p.s / k, Noise); isl.treeCap = cap; yield* islandMeshGen(isl, mats, { stride: 1 });
      placeIsland(isl, p.x, p.z, p.o.yaw ?? 0, k); w.addIsle(isl); p.o.y = 0;
      p.o.init = (e, ents) => { e.prox = isleProx(isl, w); e.sx = e.sy = e.sz = 0; ents.write(e); isl.e = e; };
      yield;
    }
    // ---- the sea between the chains is never empty (as in seas.js 3b): islets of the sizes a small monster eats, a fixed number per size class on a jittered grid, so a monster
    // that heads away from home finds mouthfuls of its own size wherever it goes. Coming from the city they lie under the sea until the re-base (seen from the city they were
    // islets it could not reach) and rise in the first seconds after it (tierTick).
    {
      const E1 = w.limit * 0.97, r0 = 30, taken = [];
      for (const [s0, s1, cnt] of mob ? [[1, 1.75, 480], [1.75, 3, 150], [3, 5, 100]] : [[1, 1.75, 800], [1.75, 3, 260], [3, 5, 150]] /* about 0.6 of the distances from islet to islet it had: between two meals lay twenty to forty seconds of water */) {
        const c = Math.sqrt((Math.PI * (E1 * E1 - r0 * r0)) / cnt), ox = rng.next() * c, oz = rng.next() * c;
        for (let gx = -E1 - c + ox; gx < E1; gx += c) for (let gz = -E1 - c + oz; gz < E1; gz += c) {
          const s = s0 * Math.pow(s1 / s0, rng.next());
          for (let t = 0; t < 6; t++) {
            const x = gx + rng.next() * c, z = gz + rng.next() * c, d = Math.hypot(x, z); if (d < r0 + s || d > E1 - s || !free(x, z, s * 0.7 + 0.5) || taken.some((q) => Math.hypot(q[0] - x, q[1] - z) < q[2] + s * 0.7)) continue;
            taken.push([x, z, s * 0.7]); ctx.add('t1_islet', x, z, { s, yaw: rng.range(0, TAU), init: lie }); break;
          }
        }
        yield;
      }
    }
    if (home.world.far) w.near = { far: home.world.far, K: k, isl: home };   /* OPEN SEA */
    yield* w.buildBathy(mob); yield; yield* w.finishIsles(); w.nWild = wi;   /* ---- DEEP SEA ---- */
  },
  /** islands eaten whole: their buildings go with them (credited to the world %, not to the eater a second time) */
  tierTick(game, dt, pack) {
    const w = pack.world; w.mons = game.monsters; lateTick(game, dt, pack); if (w.deck && !w.deck.spray && game.waterfx && game.waterfx.sp && game.waterfx.sp.mat) w.deck.spray = game.waterfx.sp.mat.uniforms; if (pack.homeland && pack.homeland.tick) pack.homeland.tick(game, dt);
    while (w.pendingKill && w.pendingKill.length) {
      const isl = w.pendingKill.pop();
      for (const b of isl.blds || []) { const e = b.e; if (e && e.alive && !e.abs) { e.prox = null; game.eatenMass += e.mass; game.ents.remove(e); } b.alive = false; b.e = null; }
    }
    if (w.held) { w.riseT = (w.riseT || 0) + dt; const a = Math.min(1, w.riseT / 2.4), s = a * a * (3 - 2 * a); for (const e of w.held) { if (!e.alive || e.abs) { e._up = 1; continue; } if (!e._up) { e._up = 0; for (const m of game.monsters) if (m.alive && Math.hypot(m.x - e.x, m.z - e.z) < 0.62 * e.size + 1.3 * m.R) e._up = -1; if (e._up < 0) { e._up = 0; continue; } e._u0 = w.riseT; }
        const b = Math.min(1, (w.riseT - (e._u0 > dt * 1.5 ? e._u0 : 0)) / 2.4), v = b * b * (3 - 2 * b), S0 = e._s0 || [1, 1, 1]; e._up = Math.max(1e-6, b); e.sx = S0[0] * v; e.sy = S0[1] * v; e.sz = S0[2] * v; game.ents.write(e); }
      if (a >= 1) { w.held = w.held.filter((e) => e._up < 1); if (!w.held.length) w.held = null; } }   // the islets that lay under the sea (populateGen) rise; one with a swimmer over it waits until it has left
  },
  /** start positions on the home island (only used by a direct ?tier=1 start: after growing out of the city every monster stays where it stands) */
  spawns(game, world, n) {
    world.townLights();
    const out = [], h = world.home, a0 = game.a0 ?? 0.4, r = h.world.R0 * 0.3;
    for (let i = 0; i < n; i++) { const a = a0 + (i * TAU) / n, p = h.to(Math.cos(a) * r, Math.sin(a) * r); out.push({ x: p.x, z: p.z, yaw: Math.atan2(-p.x, -p.z), ang: a }); }
    return out;
  },
  /** ---- ONE WORLD ---- how the city becomes this world's home island without a cut (TierRuntime.swapSeam): K, what stands on the city's horizon beforehand, what is handed over */
  seam(game, prev, pack) {
    const w = pack.world, isl = w.home; if (!isl || !isl.home || !prev.world.waterMat) return null;
    return {
      K: isl.k,
      show: (pk) => [pk.world.isleGroup, pk.grp],
      retain(g, pk, old) {
        const kept = retainCity(g, isl, old.world, old.city, old.ents), U = old.world.waterMat.uniforms, tex = U.uDepthTex.value;
        kept.texs.push(tex); w.adoptFine(isl, tex, U.uExt.value); if (old.world.farTex) { kept.texs.push(old.world.farTex); w.setSea(old.world.farTex, FAR_E, isl.k, 3); }   /* OPEN SEA: its reef banks go on showing pale */
        // buildings eaten since the island record was made have no entity here
        isl.blds.forEach((b, i) => { if (!(b.b && b.b.count > 0)) eatHomeBuilding(isl, i); });
        for (const b of isl.blds) { if (b.b && b.b.count > 0) continue; const e = b.e; if (e && e.alive) { e.prox = null; pk.progMass -= e.mass; pk.ents.remove(e); } b.alive = false; b.e = null; b.b = null; }
        pk.progMass = Math.max(1, pk.progMass); pk.city.totalMass = pk.progMass;
        return kept;
      },
    };
  },
  /** the old world as this world's home island: scale + map (rot 0: every direction, the sun included, stays where it was) */
  homeland(game, oldWorld, oldCity, pack) {
    const isl = pack.world.home; if (!isl || !isl.home) return null;
    return { group: new THREE.Group(), isl, center: { x: 0, z: 0 }, toy: { K: isl.k, rot: 0, cx: 0, cz: 0, to: (x, z) => isl.to(x, z), h: (x, z) => isl.h(x, z) } };
  },
};
T1.kinds = ['Building', 'Island', 'Islet', 'Sea rock', 'Sailboat', 'Fishing boat', 'Cargo ship', 'Tanker', 'Whale'];
