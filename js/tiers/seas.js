// T2 / T3 - the same sea, seen from higher still. Each of these worlds is the previous one at the scale KS (every island that is left stays where it is, as itself:
// its meshes move over at the swap), and around it the next ring of the map, made from the same parts:
//   lands      islands tens of kilometres across (mini.js landData: the wild-island shape language as a scalable model), with plains, forests and mountain ranges
//   cities     the tier-0 city generator again: a few prototype cities per world, copied onto the lands (standing on levelled plains) and onto islands of their own
//   small fry  wild islands at their true size, the ships of the city at their true size (still just edible when this world begins), rocks and islets
// Nothing is modelled separately from the city the game starts in, so the map reads as ONE place at every size.
import * as THREE from 'three';
import { def, KINDS, scatterByMass, defaultBudget, TAU } from './kit.js';
import { Noise } from '../util.js';
import { IslesWorld } from './isles_world.js';
import { miniMatsGen, islandDataGen, islandMeshGen, placeIsland, grabIsland, grabTown, wildData, landData, landUV, cloneIsle, matsOf } from './mini.js';
import { K1, aboveSea, SEA_MOOD } from './t1_isles.js';
import { lateTick, STORM_KIND, stormDrift, hideStorm } from './late_play.js';

export const KS = 1.4 / 30;
const unitOf = (n) => K1 * Math.pow(KS, n - 1), RV = 2400, PLATE = 3.2, DUST = 0.45;
const T = (n, b) => `t${n}_${b}`;

for (const n of [2, 3]) {
  for (const b of ['isle', 'islet', 'rock']) { const s = KINDS['t1_' + b]; def(T(n, b), s.cat, s.build, { tier: n, name: b === 'isle' ? (n === 2 ? 'Island' : 'Land') : s.name, size: s.size, massMul: s.massMul, passable: s.passable, pxCap: 3 }); }
  def(T(n, 'city'), 'structure', KINDS.t1_isle.build, { tier: n, name: 'City', size: 1.9, massMul: 4, passable: true });
  // the small fry that is NEW at this height: seen from kilometres up a sea rock is a low dark skerry with a green cap and an islet a low wooded cay —
  // a boulder or a pine tree the size of a town would give the scale away (the boulders and islets inherited from below keep their own models)
  def(T(n, 'skerry'), 'nature', aboveSea((m) => { m.ico(0.42, 0, 0.0, 0, 0x5d5a52, { sy: 0.42 }); m.ico(0.25, 0.3, 0.0, 0.18, 0x4f4c46, { sy: 0.4 }); m.ico(0.2, -0.28, 0.0, -0.2, 0x66625a, { sy: 0.35 }); m.sph(0.24, 0.02, 0.1, 0.0, 0x55793a, { sy: 0.3 }, 8); }), { tier: n, name: 'Sea rock', size: 0.8, massMul: 1.6, pxCap: 3 });
  def(T(n, 'cay'), 'nature', aboveSea((m) => { m.cyl(0.5, 0.62, 0.03, 0, 0.0, 0, 0xd8c48e, 14); m.sph(0.47, 0, 0.0, 0, 0x5f8f3e, { sy: 0.2 }, 12); m.sph(0.26, 0.12, 0.03, -0.06, 0x2f5a2c, { sy: 0.3 }, 9); m.sph(0.17, -0.2, 0.03, 0.14, 0x2f5a2c, { sy: 0.28 }, 8); m.ico(0.1, 0.26, 0.04, 0.2, 0x5d5a52, { sy: 0.6 }); }), { tier: n, name: 'Islet', size: 1, massMul: 4, pxCap: 3 });   // massMul 4 like an island: an islet is worth what an island of its width is
  // what stands ON a land at this height (a monster that is still smaller than the land finds its food there): woods, mountain country, and from the third sea whole city regions
  def(T(n, 'woods'), 'nature', (m) => { const G = [0x2f5a2c, 0x38662f, 0x27502a, 0x3f6f33]; for (const [x, z, r, i] of [[0, 0, 0.3, 0], [0.26, 0.1, 0.22, 1], [-0.24, 0.14, 0.24, 2], [0.06, -0.27, 0.23, 3], [-0.2, -0.2, 0.2, 1], [0.3, -0.18, 0.17, 2], [0.02, 0.3, 0.2, 3], [-0.36, -0.02, 0.15, 0]]) m.sph(r, x, 0.01, z, G[i], { sy: 0.36 }, 7); }, { tier: n, name: 'Forest', size: 1, massMul: 2.4, passable: true, pxCap: 3 });
  def(T(n, 'massif'), 'nature', (m) => {
    m.ico(0.5, 0, -0.03, 0, 0x6f7a55, { sy: 0.2 });
    for (const [x, z, r, h, c] of [[0, 0, 0.27, 0.42, 0x7a7468], [0.2, 0.13, 0.2, 0.3, 0x6a655c], [-0.21, 0.08, 0.22, 0.34, 0x8a8478], [0.05, -0.22, 0.2, 0.28, 0x6a655c], [-0.15, -0.2, 0.16, 0.22, 0x7a7468], [0.31, -0.1, 0.14, 0.18, 0x8a8478]]) { m.cone(r, h, x, h / 2, z, c, 6); if (h > 0.25) m.cone(r * 0.46, h * 0.44, x, h * 0.8, z, 0xf2f5f8, 6); }
  }, { tier: n, name: 'Mountains', size: 1, massMul: 4, passable: true, pxCap: 3 });
  def(T(n, 'cyclone'), 'energy', (m) => { m.cyl(4, 5, 0.4, 0, 0.2, 0, 0xffffff, 12); }, { tier: n, name: 'Cyclone', ai: 'drift', speed: 1, passable: true, ...STORM_KIND });   // never drawn itself: the cloud deck winds up round it (late_play.js)
  if (n === 3) def(T(n, 'metro'), 'structure', (m) => {
    m.cyl(0.46, 0.5, 0.03, 0, 0.0, 0, 0x8c8a82, 12); m.cyl(0.24, 0.27, 0.03, 0.05, 0.02, -0.03, 0xa8a69c, 10);
    for (const [x, z, w, h] of [[0.04, -0.02, 0.07, 0.13], [-0.03, 0.06, 0.06, 0.1], [0.12, 0.04, 0.06, 0.09], [0.0, -0.12, 0.05, 0.08], [-0.1, -0.04, 0.06, 0.07], [0.1, -0.1, 0.05, 0.11], [0.22, 0.18, 0.05, 0.05], [-0.24, 0.16, 0.05, 0.05], [-0.2, -0.24, 0.05, 0.05], [0.28, -0.2, 0.04, 0.05]]) m.box(w, h, w, x, h / 2 + 0.03, z, h > 0.085 ? 0xcfd6dc : 0xb9b6aa);
    m.box(0.62, 0.012, 0.03, 0, 0.04, 0.3, 0x5a5a5e, { ry: 0.5 }); m.box(0.03, 0.012, 0.7, -0.3, 0.04, 0, 0x5a5a5e, { ry: 0.2 });
  }, { tier: n, name: 'Metropolis', size: 1, massMul: 3, passable: true, pxCap: 3 });
}
// the city's ships once more (the bigger ones are still a mouthful when the second sea begins)
for (const b of ['sail', 'fish', 'cargo', 'tanker', 'whale']) { const s = KINDS['t1_' + b]; def(T(2, b), s.cat, (m) => { s.build(m); for (let i = 0; i < m.p.length; i++) m.p[i] *= KS; }, { tier: 2, name: s.name, ai: 'drift', speed: 0.2 * KS, tint: s.tint, massMul: s.massMul }); }

/** the kind of level n that continues a kind of level n - 1 (same model, so the thing looks the same after the re-base) */
const keyOf = new Map();
const mirrorKey = (k, n) => { if (!keyOf.size) for (const key in KINDS) keyOf.set(KINDS[key], key); const key = keyOf.get(k); if (!key || key[0] !== 't') return null; const t = T(n, key.slice(key.indexOf('_') + 1)); return KINDS[t] ? t : null; };

function isleProx(isl, world) {
  const take = () => { if (!isl.dead) world.pendingKill.push(isl); world.takeIsle(isl); };
  return { fixed: true, grab: (e) => { take(); return grabIsland(world.group, isl, e, () => world.dropIsle(isl)); }, gone: () => { take(); world.dropIsle(isl); } };
}
const hide = (isl, world) => (e, ents) => { e.prox = isleProx(isl, world); e.sx = e.sy = e.sz = 0; ents.write(e); isl.e = e; };
// While this world is only the horizon of the smaller one, nothing in it may look like food: the monster cannot get there (it is held at the edge of its own sea), and what it
// saw as "small islands I cannot eat" was exactly that. Everything new that a monster could eat the moment it arrives (size <= HOLD) therefore lies under the sea until the
// re-base and rises in the first seconds after it (tierTick), all of it at a distance: nothing new is made inside the smaller sea.
const HOLD = 1.85, RISE = 2.4;
const lie = (world, also) => (e, ents) => { if (also) also(e, ents); e.sx = e.sy = e.sz = 0; ents.write(e); world.held.push(e); };

function seaTier(n, F) {
  const u = unitOf(n);
  const D = {
    ...F, id: n, rStart: 1.4, mood: SEA_MOOD, world: { mode: 'terrain', sea: true, E: 560 },
    massBudget: () => defaultBudget(D, 2.4),
    createWorld(game, cfg) {
      const Q = (game && game.Q) || {}, prev = game && game.world;
      return new IslesWorld(cfg.seed, D, { mood: cfg.mood, sunAz: prev ? prev.sunAz : undefined, waterSeg: Q.waterSeg, unit: u, depthN: Q.fpsCap ? 1024 : 2048 });
    },
    *populateGen(game, ctx) {
      const w = ctx.world, rng = ctx.rng, Q = (game && game.Q) || {}, mob = !!Q.fpsCap, seed = ((game.cfg.seed | 0) + n * 7717) >>> 0, isle = T(n, 'isle'), city = T(n, 'city');
      const pw = game.world && game.world.isles && game.world.level === n - 1 && game.world !== w ? game.world : null;
      const mats = (w.mats = pw ? pw.mats : yield* miniMatsGen(w.mood.glow || 0)); w.pendingKill = []; w.level = n; w.adopted = []; w.mirror = []; w.protos = []; w.towns = []; w.fromPrev = !!pw; ctx.sLo = 0.07 * 1.4; w.held = pw ? [] : null; w.heldIsles = [];
      const keep = pw ? 560 * KS + 4 : 10;   // the previous sea, at this scale (a direct start has none: only the start spots stay open water)
      const recOf = new Map(), held = (size, also) => (w.held && size <= HOLD ? lie(w, also) : also);
      // ---- 1. what is left of the smaller sea, where it is: a record per island (its meshes arrive at the swap) and a hidden twin per thing that is still worth a look
      if (pw) {
        for (const o of pw.isles) {
          if (o.dead || o.disposed) continue;
          const r = { seed: o.seed, world: o.world, E: o.E, wild: o.wild, big: o.big, blds: [], dead: false, group: null, depth: o.depth, src: o, vk: o.vk, wasFine: !!o.fine };
          placeIsland(r, o.cx * KS, o.cz * KS, o.rot, o.k * KS); w.addIsle(r); w.adopted.push(r); recOf.set(o, r);
          ctx.add(isle, r.cx, r.cz, { s: (o.e ? o.e.s : o.world.R0 * o.k) * KS, y: 0, yaw: o.rot, init: hide(r, w) });
        }
        const seen = new Set();
        for (const key in KINDS) {
          const k0 = KINDS[key]; if (k0.tier !== n - 1 || !k0.batch || seen.has(k0)) continue; seen.add(k0); const tk = mirrorKey(k0, n); if (!tk || tk.endsWith('cyclone')) continue;
          for (const e of k0.batch.list) {
            if (!e.alive || e.abs || e.prox || e.size * KS < 0.02) continue;
            const d = e.dr, dr = d ? { ...d, home: d.home ? { x: d.home.x * KS, z: d.home.z * KS } : undefined, rad: (d.rad ?? 60) * KS, spd: (d.spd ?? e.spd ?? 0) * KS, bob: (d.bob || 0) * KS, depth: (d.depth ?? 1) * KS } : undefined;
            ctx.add(tk, e.x * KS, e.z * KS, { s: e.s * KS, y: e.y * KS, yaw: e.yaw, tintI: k0.tint ? Math.max(0, k0.tint.indexOf(e.tint)) : 0, drift: dr, init: (e2, ents) => { e2.src = e; e2.tint = e.tint; e2.sx = e2.sy = e2.sz = 0; ents.write(e2); w.mirror.push(e2); const L = e.land && recOf.get(e.land); if (L) { e2.land = L; (L.feats || (L.feats = [])).push(e2); } } });
          }
        }
        yield;
      }
      // ---- 2. prototype cities of this world (never placed themselves: every city here is a copy of one of them)
      const protos = [];
      if (n === 2) {
        const muls = mob ? [0.42, 0.62] : [0.4, 0.55, 0.72], base = Q.cityK || 1;
        for (let i = 0; i < muls.length; i++) {
          const p = yield* islandDataGen((seed * 7919 + 577 * (i + 1)) >>> 0, { mood: w.moodKey, sizeMul: 1, scale: base * muls[i], terrainLod: false }, 1);
          yield* islandMeshGen(p, mats, { stride: mob ? 8 : 6, decor: false }); p.rad = p.world.R0 * 1.15 * u; p.group.visible = false; w.isleGroup.add(p.group); protos.push(p); yield;
        }
        protos.sort((a, b) => a.rad - b.rad); w.protos.push(...protos);
      }
      const padMax = protos.length ? protos[protos.length - 1].rad * 1.08 : 0;
      const free = (x, z, r) => !w.isles.some((o) => Math.hypot(o.cx - x, o.cz - z) < o.rad + r) && ctx.free(x, z, r);
      const B = ctx.budget - ctx.mass;
      // ---- 3. the lands, in chains with open sea between
      const hubs = []; for (let t = 0; t < 500 && hubs.length < 10; t++) { const a = rng.range(0, TAU), d = rng.range(keep + 30, w.limit * 0.86), x = Math.cos(a) * d, z = Math.sin(a) * d; if (!hubs.some((h) => Math.hypot(h.x - x, h.z - z) < 140)) hubs.push({ x, z, a: rng.range(0, TAU) }); }
      const sea = (near, pad) => (r, s) => { const E = w.limit * 0.98; for (let i = 0; i < 40; i++) { const x = r.range(-E, E), z = r.range(-E, E), d = Math.hypot(x, z); if (d > E || d < near + s * 0.6) continue; if (!free(x, z, s * pad + 0.5)) continue; ctx.tmpPt.x = x; ctx.tmpPt.z = z; return ctx.tmpPt; } return null; };
      const chain = (r, s) => { for (let i = 0; i < 60; i++) { const h = hubs[Math.floor(r.next() * hubs.length)], uu = (r.next() + r.next() + r.next() - 1.5) * 130, v = (r.next() + r.next() - 1) * 40, x = h.x + Math.cos(h.a) * uu - Math.sin(h.a) * v, z = h.z + Math.sin(h.a) * uu + Math.cos(h.a) * v, d = Math.hypot(x, z); if (d > w.limit * 0.97 || d < keep + 8 + s * 0.62 || !free(x, z, s * 0.62 + 1)) continue; ctx.tmpPt.x = x; ctx.tmpPt.z = z; return ctx.tmpPt; } return sea(keep + 8, 0.75)(r, s); };
      let i0 = ctx.plan.length;
      yield* scatterByMass(ctx, [{ kind: isle, weight: 1, minSize: 4, maxSize: 36, place: chain, claim: true, claimK: 0.66, opts: () => ({ land: true }) }], B, { alpha: 1.9 });
      const pads = [], lands = []; let li = 0;
      for (let i = i0; i < ctx.plan.length; i++) {
        const p = ctx.plan[i]; if (p.kind !== isle || !p.o.land) continue;
        const k = p.s / RV, N = Math.max(41, Math.min(mob ? 113 : 161, Math.round(34 + p.s * 7.5))) | 1, np = padMax ? Math.max(1, Math.min(mob ? 5 : 12, Math.round((p.s * p.s) / 16))) : 0;
        const isl = landData((seed * 31 + 977 * ++li) >>> 0, RV, Noise, { N, relief: n === 2 ? 0.055 : 0.03, pads: np, padR: padMax / k }); isl.vk = k / u; isl.kids = [];
        yield* islandMeshGen(isl, mats, { stride: 1 }); landUV(isl, k); placeIsland(isl, p.x, p.z, p.o.yaw ?? rng.range(0, TAU), k); w.addIsle(isl); p.o.y = 0; p.o.init = hide(isl, w);
        for (const s of isl.sites) pads.push({ isl, s }); lands.push(isl);
        yield;
      }
      // ---- 3b. the sea between the chains is never empty. Islands of every size between an islet and the smallest land, a fixed number per size class on a jittered grid
      // over the whole sea: from any point a monster of any size has a few mouthfuls of its own size within reach (the size distribution of scatterByMass is right for
      // the map as a whole, but a monster of 1.4 to 5 only ever reaches the 40 or so of its own radii around it). Plus a ring of them round the place it starts from.
      const E1 = w.limit * 0.97, taken = [], clear = (x, z, r) => free(x, z, r) && !taken.some((t) => Math.hypot(t[0] - x, t[1] - z) < t[2] + r);
      const grid = (cnt, r0, r1) => { const pts = [], c = Math.sqrt(Math.PI * (r1 * r1 - r0 * r0) / cnt), ox = rng.next() * c, oz = rng.next() * c; for (let gx = -r1 - c + ox; gx < r1; gx += c) for (let gz = -r1 - c + oz; gz < r1; gz += c) pts.push([gx, gz, c]); return pts; };
      const spot = (cell, r0, r1, pad) => { for (let t = 0; t < 6; t++) { const x = cell[0] + rng.next() * cell[2], z = cell[1] + rng.next() * cell[2], d = Math.hypot(x, z); if (d >= r0 && d <= r1 && clear(x, z, pad)) return [x, z]; } return null; };
      const polar = (r0, r1, pad) => { for (let t = 0; t < 14; t++) { const a = rng.range(0, TAU), d = Math.sqrt(r0 * r0 + rng.next() * (r1 * r1 - r0 * r0)), x = Math.cos(a) * d, z = Math.sin(a) * d; if (d <= E1 && clear(x, z, pad)) return [x, z]; } return null; };
      let wi = 0;
      const mkIsle = function* (q, s) {   // s: coast radius (the entity's size is 1.9 s)
        if (!q) return; let isl, k; const sd = (seed * 53 + 613 * ++wi) >>> 0;
        if (n === 2) { k = u; isl = wildData(sd, s / k, Noise, { N: Math.max(mob ? 33 : 37, Math.min(mob ? 45 : 61, Math.round(30 + s * 9))) | 1 }); isl.treeCap = 0; }
        else { k = s / RV; isl = landData(sd, RV, Noise, { N: Math.max(29, Math.min(mob ? 37 : 43, Math.round(24 + s * 5))) | 1, relief: 0.03 }); isl.vk = k / u; }
        yield* islandMeshGen(isl, mats, { stride: 1 }); placeIsland(isl, q[0], q[1], rng.range(0, TAU), k); w.addIsle(isl);
        ctx.add(isle, q[0], q[1], { s, y: 0, yaw: isl.rot, init: hide(isl, w) }); ctx.claim(q[0], q[1], isl.rad); yield;
      };
      const szOf = (s0, s1) => s0 * Math.pow(s1 / s0, rng.next());
      for (const [s0, s1, cnt] of [[1.9, 2.5, 40], [2.5, 3.5, 40], [3.5, 5, 26], [5, 7, 22]]) for (const cell of grid(cnt, keep, E1)) { const s = szOf(s0, s1) / 1.9; yield* mkIsle(spot(cell, keep + s * 1.3, E1 - s, s * 1.3 + 0.6), s); }
      for (let i = 0; i < 6; i++) { const s = szOf(1.9, 3.5) / 1.9; yield* mkIsle(polar(keep + 6 + s, keep + 50, s * 1.3 + 0.6), s); }
      for (let i = 0; i < 4; i++) { const s = szOf(3.5, 5) / 1.9; yield* mkIsle(polar(keep + 25 + s, keep + 90, s * 1.3 + 0.6), s); }
      // ---- 4. everything smaller by the same distribution: ships and rocks, cities (on the lands, and on islands of their own), wild islands
      const sail = (rad, spd) => (s, r, pt) => ({ drift: { type: 'wander', home: { x: pt.x, z: pt.z }, rad, keep: 'sea', depth: 0.15 * KS, turn: 0.4, bob: 0.004 * KS, spd: spd * (0.6 + 0.8 * r.next()) } });
      const around = (r, s) => { for (let i = 0; i < 40; i++) { const o = w.isles[Math.floor(r.next() * w.isles.length)], a = r.range(0, TAU), d = o.rad * r.range(1.1, 1.9) + s + 0.3, x = o.cx + Math.cos(a) * d, z = o.cz + Math.sin(a) * d, dd = Math.hypot(x, z); if (dd > w.limit * 0.97 || dd < keep + s || !free(x, z, s * 0.6)) continue; ctx.tmpPt.x = x; ctx.tmpPt.z = z; return ctx.tmpPt; } return null; };   /* dd < keep: nothing new stands inside the smaller sea (seen from there it was an island that could not be eaten) */
      const cap = { town: mob ? 40 : 110, sea: mob ? 16 : 44 }; let padI = 0;
      const pick = (s) => { let b = protos[0]; for (const p of protos) if (Math.abs(1.9 * p.world.R0 * u - s) < Math.abs(1.9 * b.world.R0 * u - s)) b = p; return b; };
      const town = (r, s) => { if (cap.town <= 0 || padI >= pads.length) return null; const pd = pads[padI++], q = pd.isl.to(pd.s.x, pd.s.z, ctx.tmpPt); ctx.tmpPad = pd; cap.town--; return q; };
      const seaCity = (r, s) => { if (cap.sea <= 0) return null; const q = r.next() < 0.6 ? around(r, s * 0.6) : sea(keep, 0.7)(r, s); if (q) cap.sea--; return q; };
      // the pads are handed out in a shuffled order so every land gets its share
      for (let i = pads.length - 1; i > 0; i--) { const j = Math.floor(rng.next() * (i + 1)), t = pads[i]; pads[i] = pads[j]; pads[j] = t; }
      const G = [
        { kind: T(n, 'skerry'), weight: n === 2 ? 0.2 : 0.12, minSize: 0.09, maxSize: 0.4, place: around },
        { kind: T(n, 'cay'), weight: n === 2 ? 0.5 : 0.9, minSize: 0.12, maxSize: 0.6, place: sea(keep, 0.7), claim: true, claimK: 0.7 },
      ], GC = [];   // G: the dust of this sea (specks to a monster that has just arrived; a fraction of the budget), GC: its cities
      if (n === 2) {
        const KZ = (id) => KINDS[id].size;
        G.push({ kind: 't2_cargo', weight: 0.8, minSize: 0.09, maxSize: Math.max(0.13, KZ('t2_cargo') * 2.2), place: sea(keep, 0.6), opts: sail(3.2, 0.014) });
        G.push({ kind: 't2_tanker', weight: 0.8, minSize: 0.09, maxSize: Math.max(0.16, KZ('t2_tanker') * 2.4), place: sea(keep, 0.6), opts: sail(3.6, 0.012) });
        if (protos.length) {
          const s0 = 1.9 * protos[0].world.R0 * u, s1 = 1.9 * protos[protos.length - 1].world.R0 * u;
          GC.push({ kind: city, weight: 3.2, minSize: s0 * 0.8, maxSize: s1 * 1.25, place: town, opts: () => ({ town: ctx.tmpPad }) });
          GC.push({ kind: isle, weight: 1.6, minSize: s0 * 0.8, maxSize: s1 * 1.25, place: seaCity, claim: true, claimK: 0.6, opts: () => ({ seaCity: true }) });
        }
      }
      i0 = ctx.plan.length; yield* scatterByMass(ctx, G, B * DUST, { alpha: 1.9 }); if (GC.length) yield* scatterByMass(ctx, GC, B, { alpha: 1.9 });
      let ci = 0;
      for (let i = i0; i < ctx.plan.length; i++) {
        const p = ctx.plan[i], o = p.o;
        if (p.kind === city && o.town) {
          // a city on a land: a copy of a prototype, standing on its levelled plain (a child of the land, so it leaves with it)
          const pd = o.town, L = pd.isl, pr = pick(1.9 * p.s), c = cloneIsle(pr, mats), kc = u / L.k, g = c.group;
          g.position.set(pd.s.x, pd.s.h - PLATE * kc, pd.s.z); g.rotation.y = rng.range(0, TAU); g.scale.setScalar(kc); L.group.add(g);
          const t = { group: g, land: L, bld: c.bld, bldLo: c.bldLo, ground: c.ground, wx: p.x, wz: p.z, rad: pr.rad, dead: false, e: null }; L.kids.push(t); w.towns.push(t);
          p.s = pr.world.R0 * u; o.s = p.s; o.y = pd.s.h * L.k; o.yaw = 0;
          o.init = (e, ents) => { e.prox = { fixed: true, grab: (en) => { t.dead = true; return grabTown(w.group, t, en); }, gone: () => { t.dead = true; if (g.parent) g.parent.remove(g); } }; e.sx = e.sy = e.sz = 0; ents.write(e); t.e = e; };
        } else if (p.kind === isle && o.seaCity) {
          const pr = pick(1.9 * p.s), c = cloneIsle(pr, mats); placeIsland(c, p.x, p.z, rng.range(0, TAU), u); w.addIsle(c); p.s = pr.world.R0 * u; o.s = p.s; o.y = 0; o.init = hide(c, w); ci++;
          if (w.held && 1.9 * p.s <= HOLD) { c.hold = true; w.heldIsles.push(c); }
        } else if (!o.init && w.held && KINDS[p.kind].size * p.s <= HOLD) o.init = lie(w);
        if ((i & 7) === 7) yield;
      }
      // ---- 4b. the smallest class of the fill as islets (one instance each): what a monster that has just arrived eats first, everywhere and in a ring round its start
      const cayK = T(n, 'cay'), addCay = (q, s) => { if (!q) return; taken.push([q[0], q[1], s * 0.62]); ctx.add(cayK, q[0], q[1], { s, yaw: rng.range(0, TAU), init: held(s) }); };
      for (const cell of grid(mob ? 380 : 540, keep, E1)) { const s = szOf(0.9, 1.75); addCay(spot(cell, keep + s, E1, s * 0.62 + 0.3), s); }
      for (let i = 0; i < 44; i++) { const s = szOf(0.7, 1.6); addCay(polar(keep + 2 + s, keep + 30, s * 0.62 + 0.3), s); }
      yield;
      // ---- 5. what stands on the lands: by area, a few sizes, clear of the cities' plains and of each other. They leave with their land (tierTick).
      {
        const KF = n === 3 ? [T(n, 'woods'), T(n, 'massif'), T(n, 'metro')] : [T(n, 'woods'), T(n, 'massif')]; let area = 0; for (const L of lands) area += Math.PI * (RV * L.k) ** 2;
        const fk = Math.min(1, (mob ? 800 : 1500) / (area / 14 + area / 30 + area / 100 + 1)); let nf = 0;
        for (const L of lands) {
          const R = RV * L.k, A = Math.PI * R * R, list = [], top = L.world.top || 6; L.feats = [];
          for (const [s0, s1, div] of [[2, 4, 100], [1, 2, 30], [0.5, 1, 14]]) {
            const hi = Math.min(s1, 0.42 * R); if (hi < s0 * 1.15) continue; const want = A / div * fk, cnt = Math.floor(want) + (rng.next() < want % 1 ? 1 : 0);
            for (let i = 0; i < cnt; i++) for (let t = 0; t < 10; t++) {
              const s = szOf(s0, hi), sm = s / L.k, a = rng.range(0, TAU), rr = Math.sqrt(rng.next()) * RV * 0.94, mx = Math.cos(a) * rr, mz = Math.sin(a) * rr, h = L.world.heightAt(mx, mz); if (h < 3.6) continue;
              if (L.sites.some((st) => Math.hypot(st.x - mx, st.z - mz) < st.r * 1.25 + sm * 0.5) || list.some((f) => Math.hypot(f[0] - mx, f[1] - mz) < (f[2] + sm) * 0.52)) continue;
              const hn = (h - 6) / Math.max(1, top - 6), v = rng.next(), kind = hn > 0.22 ? (v < 0.8 ? KF[1] : KF[0]) : KF.length > 2 && v < 0.3 && s <= 2.4 ? KF[2] : v < 0.8 ? KF[0] : KF[1], q = L.to(mx, mz);
              list.push([mx, mz, sm]); nf++; ctx.add(kind, q.x, q.z, { s, yaw: rng.range(0, TAU), init: held(s, (e) => { e.land = L; L.feats.push(e); }) }); break;
            }
          }
          if ((nf & 63) === 63) yield;
        }
        w.nFeat = nf;
      }
      for (const [s, d] of [[9, 80], [13, 170], [20, 280]]) { const a = rng.range(0, TAU), x = Math.cos(a) * d, z = Math.sin(a) * d; ctx.add(T(n, 'cyclone'), x, z, { s: s / STORM_KIND.size, y: 0, yaw: 0, drift: stormDrift(x, z), init: hideStorm }); }
      yield* w.buildBathy(mob); yield; yield* w.finishIsles(); w.nLand = li;   /* ---- DEEP SEA ---- */ w.nTown = w.towns.length; w.nSeaCity = ci; w.nSmall = wi;
    },
    /** islands eaten whole take what stands on them along (credited to the world %, not to the eater a second time) */
    tierTick(game, dt, pack) {
      const w = pack.world; w.mons = game.monsters; lateTick(game, dt, pack); if (w.deck && !w.deck.spray && game.waterfx && game.waterfx.sp && game.waterfx.sp.mat) w.deck.spray = game.waterfx.sp.mat.uniforms;
      while (w.pendingKill && w.pendingKill.length) {
        const isl = w.pendingKill.pop();
        for (const t of isl.kids || []) { const e = t.e; t.dead = true; t.e = null; if (e && e.alive && !e.abs) { e.prox = null; game.eatenMass += e.mass; game.ents.remove(e); } }
        if (isl.feats) { const mon = isl.e && isl.e.abs && isl.e.abs.mon; for (const e of isl.feats) if (e.alive && !e.abs) { game.eatenMass += e.mass; if (mon) game.ents.beginAbsorb(e, mon, 0.45); else game.ents.remove(e); } isl.feats = null; }   // what stood on a land goes down the same throat
      }
      // what lay under the sea until the monster arrived rises now (see HOLD)
      if (w.held) {   // tierTick only runs once this world is the live one
        if (w.riseT === undefined) {
          w.riseT = 0; for (const o of w.heldIsles) { o.hold = false; if (!o.dead) w.stampDepth(o, false); } if (w.heldIsles.length && w.depthTex) w.depthTex.needsUpdate = true;
          const P = game.player, F = w.fogFar > 0 ? w.fogFar * 1.1 : 1e9;   // what lies beyond the fog is simply there (one write each); only what can be seen rises
          if (P) w.held = w.held.filter((e) => { if (!e.alive || e.abs) return false; if (Math.hypot(e.x - P.x, e.z - P.z) < F) return true; e.sx = e.sy = e.sz = 1; game.ents.write(e); return false; });
        }
        w.riseT += dt; const a = Math.min(1, w.riseT / RISE), s = a * a * (3 - 2 * a), ents = game.ents;
        for (const e of w.held) if (e.alive && !e.abs) { e.sx = e.sy = e.sz = s; ents.write(e); }
        for (const o of w.heldIsles) if (!o.dead && o.group) { o.group.scale.setScalar(o.k * Math.max(s, 1e-3)); o.group.updateMatrixWorld(true); }
        if (a >= 1) { w.held = null; w.heldIsles = []; }
      }
    },
    /** only for a direct start in this world (?tier=N): open water near the middle */
    spawns(game, world, m) { { const b = KINDS[T(n, 'metro')] && KINDS[T(n, 'metro')].batch, X = []; if (b) for (const e of b.list) X.push({ x: e.x, z: e.z, y: e.y, r: e.size * 0.62, on: () => e.alive && !e.abs && e.sx > 0.5 }); world.townLights(X); }   /* the entities exist by now, and the pack's warm-up is still to come */
      const out = [], a0 = game.a0 ?? 0.4; for (let i = 0; i < m; i++) { const a = a0 + (i * TAU) / m; out.push({ x: Math.cos(a) * 9, z: Math.sin(a) * 9, yaw: a + Math.PI, ang: a }); } return out; },
    /** ---- ONE WORLD ---- the smaller sea becomes the middle of this one without a cut (TierRuntime.swapSeam) */
    seam(game, prev, pack) {
      const w = pack.world; if (!w.fromPrev || !prev.world || !prev.world.waterMat) return null;
      return {
        K: KS,
        show: (pk) => [pk.world.isleGroup, pk.grp],
        retain(g, pk, old) {
          const ow = old.world, drop = (e) => { if (e && e.alive) { e.prox = null; pk.progMass -= e.mass; pk.ents.remove(e); } };
          // every island that is still there moves over as it is (group, meshes, the cities that stand on it); the others lose their record
          for (const r of w.adopted) {
            const o = r.src; r.src = null;
            if (!o || o.dead || o.disposed || !o.group) { const e = r.e; r.e = null; drop(e); w.takeIsle(r); continue; }
            const g0 = o.group; if (g0.parent) g0.parent.remove(g0); w.isleGroup.add(g0); r.group = g0; g0.visible = true;
            for (const f of ['land', 'under', 'ground', 'bld', 'bldLo', 'bldSh', 'decor', 'detail', 'retained', 'clone']) if (o[f] !== undefined) r[f] = o[f];
            if (o.kids) { r.kids = o.kids.filter((t) => !t.dead); for (const t of r.kids) { t.e = null; t.wx *= KS; t.wz *= KS; t.rad *= KS; t.lod = undefined; t.land = r; } }
            placeIsland(r, r.cx, r.cz, r.rot, r.k); o.group = null; o.disposed = true; o.dead = true;
          }
          for (const e2 of w.mirror) {
            const e = e2.src; e2.src = null; if (!e2.alive) continue; if (!e || !e.alive || e.abs) { drop(e2); continue; }
            e2.x = e.x * KS; e2.z = e.z * KS; e2.y = e.y * KS; e2.oy = (e.oy || 0) * KS; e2.yaw = e.yaw; if (e.heading !== undefined) { e2.heading = e.heading; e2.phase = e.phase; }
            e2.sx = e2.sy = e2.sz = 1; if (e2.hk !== null) pk.ents.hashMove(e2); pk.ents.write(e2);
          }
          w.mirror.length = 0;
          // the smaller sea's own depth texture goes on drawing the shores of its islands
          w.adoptInner(ow, KS); for (const r of w.adopted) if (!r.dead && r.wasFine) w.stampDepth(r, false);
          // the prototypes of the cities that came along stay alive with them
          for (const p of ow.protos || []) if (p.group) { w.isleGroup.add(p.group); w.protos.push(p); }
          pk.progMass = Math.max(1, pk.progMass); pk.city.totalMass = pk.progMass;
          const m = matsOf(w.isleGroup); for (const k in w.mats) { const v = w.mats[k]; if (v && v.isMaterial) m.mats.add(v); } for (const t of w.textures()) m.texs.add(t);
          return { mats: [...m.mats], texs: [...m.texs] };
        },
        after(g, pk) { const P = g.player; w.updateLayers(P.x, P.z, true); w.cullIsles(P.x, P.z, w.fogFar || 1e9, P.R); },
      };
    },
    homeland(game, oldWorld, oldCity, pack) {
      const w = pack.world; if (!w.fromPrev) return null;
      return { group: new THREE.Group(), center: { x: 0, z: 0 }, toy: { K: KS, rot: 0, cx: 0, cz: 0, to: (x, z) => ({ x: x * KS, z: z * KS }), h: (x, z) => w.heightAt(x, z) } };
    },
  };
  return D;
}

export const T2 = seaTier(2, { key: 'continent', name: 'ARCHIPELAGO', noun: 'ocean', tagline: 'Islands are crumbs', rAsc: 30, dispH0: 5914, dispH1: 5914 * 30 / 1.4, govMul: 2.6, scoreMul: 9, music: 'continent', nowEdible: ['Ships', 'Cities', 'Islands'] });
export const T3 = seaTier(3, { key: 'planet', name: 'CONTINENTS', noun: 'world', tagline: 'Whole lands are a mouthful', rAsc: 30, dispH0: 5914 * 30 / 1.4, dispH1: 5914 * (30 / 1.4) ** 2, govMul: 1.9, scoreMul: 27, music: 'planet', nowEdible: ['Forests', 'Cities', 'Islands'] });
T2.kinds = ['Island', 'City', 'Islet', 'Sea rock', 'Forest', 'Mountains', 'Cargo ship', 'Tanker']; T3.kinds = ['Land', 'Islet', 'Sea rock', 'Forest', 'Mountains', 'Metropolis'];
