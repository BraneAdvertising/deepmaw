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
import { miniMats, islandDataGen, islandMeshGen, placeIsland, grabIsland, grabTown, wildData, landData, landUV, cloneIsle, matsOf } from './mini.js';
import { K1 } from './t1_isles.js';

export const KS = 1.4 / 30;
const unitOf = (n) => K1 * Math.pow(KS, n - 1), RV = 2400, PLATE = 3.2;
const T = (n, b) => `t${n}_${b}`;

for (const n of [2, 3]) {
  for (const b of ['isle', 'islet', 'rock']) { const s = KINDS['t1_' + b]; def(T(n, b), s.cat, s.build, { tier: n, name: b === 'isle' ? (n === 2 ? 'Island' : 'Land') : s.name, size: s.size, massMul: s.massMul, passable: s.passable }); }
  def(T(n, 'city'), 'structure', KINDS.t1_isle.build, { tier: n, name: 'City', size: 1.9, massMul: 4, passable: true });
  // the small fry that is NEW at this height: seen from kilometres up a sea rock is a low dark skerry with a green cap and an islet a low wooded cay —
  // a boulder or a pine tree the size of a town would give the scale away (the boulders and islets inherited from below keep their own models)
  def(T(n, 'skerry'), 'nature', (m) => { m.ico(0.42, 0, 0.0, 0, 0x5d5a52, { sy: 0.42 }); m.ico(0.25, 0.3, 0.0, 0.18, 0x4f4c46, { sy: 0.4 }); m.ico(0.2, -0.28, 0.0, -0.2, 0x66625a, { sy: 0.35 }); m.sph(0.24, 0.02, 0.1, 0.0, 0x55793a, { sy: 0.3 }, 8); }, { tier: n, name: 'Sea rock', size: 0.8, massMul: 1.6 });
  def(T(n, 'cay'), 'nature', (m) => { m.cyl(0.5, 0.62, 0.03, 0, 0.0, 0, 0xd8c48e, 14); m.sph(0.47, 0, 0.0, 0, 0x5f8f3e, { sy: 0.2 }, 12); m.sph(0.26, 0.12, 0.03, -0.06, 0x2f5a2c, { sy: 0.3 }, 9); m.sph(0.17, -0.2, 0.03, 0.14, 0x2f5a2c, { sy: 0.28 }, 8); m.ico(0.1, 0.26, 0.04, 0.2, 0x5d5a52, { sy: 0.6 }); }, { tier: n, name: 'Islet', size: 1, massMul: 1.6 });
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

function seaTier(n, F) {
  const u = unitOf(n);
  const D = {
    ...F, id: n, rStart: 1.4, world: { mode: 'terrain', sea: true, E: 560 },
    massBudget: () => defaultBudget(D, 2.4),
    createWorld(game, cfg) {
      const Q = (game && game.Q) || {}, prev = game && game.world;
      return new IslesWorld(cfg.seed, D, { mood: cfg.mood, sunAz: prev ? prev.sunAz : undefined, waterSeg: Q.waterSeg, unit: u, depthN: Q.fpsCap ? 1024 : 2048 });
    },
    *populateGen(game, ctx) {
      const w = ctx.world, rng = ctx.rng, Q = (game && game.Q) || {}, mob = !!Q.fpsCap, seed = ((game.cfg.seed | 0) + n * 7717) >>> 0, isle = T(n, 'isle'), city = T(n, 'city');
      const pw = game.world && game.world.isles && game.world.level === n - 1 && game.world !== w ? game.world : null;
      const mats = (w.mats = pw ? pw.mats : miniMats(w.mood.glow || 0)); w.pendingKill = []; w.level = n; w.adopted = []; w.mirror = []; w.protos = []; w.towns = []; w.fromPrev = !!pw; ctx.sLo = 0.07 * 1.4;
      const keep = 560 * KS + 4;   // the previous sea, at this scale
      // ---- 1. what is left of the smaller sea, where it is: a record per island (its meshes arrive at the swap) and a hidden twin per thing that is still worth a look
      if (pw) {
        for (const o of pw.isles) {
          if (o.dead || o.disposed) continue;
          const r = { seed: o.seed, world: o.world, E: o.E, wild: o.wild, big: o.big, blds: [], dead: false, group: null, depth: o.depth, src: o, vk: o.vk, wasFine: !!o.fine };
          placeIsland(r, o.cx * KS, o.cz * KS, o.rot, o.k * KS); w.addIsle(r); w.adopted.push(r);
          ctx.add(isle, r.cx, r.cz, { s: (o.e ? o.e.s : o.world.R0 * o.k) * KS, y: 0, yaw: o.rot, init: hide(r, w) });
        }
        const seen = new Set();
        for (const key in KINDS) {
          const k0 = KINDS[key]; if (k0.tier !== n - 1 || !k0.batch || seen.has(k0)) continue; seen.add(k0); const tk = mirrorKey(k0, n); if (!tk) continue;
          for (const e of k0.batch.list) {
            if (!e.alive || e.abs || e.prox || e.size * KS < 0.02) continue;
            const d = e.dr, dr = d ? { ...d, home: d.home ? { x: d.home.x * KS, z: d.home.z * KS } : undefined, rad: (d.rad ?? 60) * KS, spd: (d.spd ?? e.spd ?? 0) * KS, bob: (d.bob || 0) * KS, depth: (d.depth ?? 1) * KS } : undefined;
            ctx.add(tk, e.x * KS, e.z * KS, { s: e.s * KS, y: e.y * KS, yaw: e.yaw, tintI: k0.tint ? Math.max(0, k0.tint.indexOf(e.tint)) : 0, drift: dr, init: (e2, ents) => { e2.src = e; e2.tint = e.tint; e2.sx = e2.sy = e2.sz = 0; ents.write(e2); w.mirror.push(e2); } });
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
      const hubs = []; for (let t = 0; t < 500 && hubs.length < 10; t++) { const a = rng.range(0, TAU), d = rng.range(keep + 60, w.limit * 0.86), x = Math.cos(a) * d, z = Math.sin(a) * d; if (!hubs.some((h) => Math.hypot(h.x - x, h.z - z) < 140)) hubs.push({ x, z, a: rng.range(0, TAU) }); }
      const sea = (near, pad) => (r, s) => { const E = w.limit * 0.98; for (let i = 0; i < 40; i++) { const x = r.range(-E, E), z = r.range(-E, E), d = Math.hypot(x, z); if (d > E || d < near + s * 0.6) continue; if (!free(x, z, s * pad + 0.5)) continue; ctx.tmpPt.x = x; ctx.tmpPt.z = z; return ctx.tmpPt; } return null; };
      const chain = (r, s) => { for (let i = 0; i < 60; i++) { const h = hubs[Math.floor(r.next() * hubs.length)], uu = (r.next() + r.next() + r.next() - 1.5) * 130, v = (r.next() + r.next() - 1) * 40, x = h.x + Math.cos(h.a) * uu - Math.sin(h.a) * v, z = h.z + Math.sin(h.a) * uu + Math.cos(h.a) * v, d = Math.hypot(x, z); if (d > w.limit * 0.97 || d < keep + 8 + s * 0.62 || !free(x, z, s * 0.62 + 1)) continue; ctx.tmpPt.x = x; ctx.tmpPt.z = z; return ctx.tmpPt; } return sea(keep + 8, 0.75)(r, s); };
      let i0 = ctx.plan.length;
      yield* scatterByMass(ctx, [{ kind: isle, weight: 1, minSize: 4, maxSize: 36, place: chain, claim: true, claimK: 0.66, opts: () => ({ land: true }) }], B, { alpha: 1.9 });
      const pads = []; let li = 0;
      for (let i = i0; i < ctx.plan.length; i++) {
        const p = ctx.plan[i]; if (p.kind !== isle || !p.o.land) continue;
        const k = p.s / RV, N = Math.max(41, Math.min(mob ? 113 : 161, Math.round(34 + p.s * 7.5))) | 1, np = padMax ? Math.max(1, Math.min(mob ? 5 : 12, Math.round((p.s * p.s) / 16))) : 0;
        const isl = landData((seed * 31 + 977 * ++li) >>> 0, RV, Noise, { N, relief: n === 2 ? 0.055 : 0.03, pads: np, padR: padMax / k }); isl.vk = k / u; isl.kids = [];
        yield* islandMeshGen(isl, mats, { stride: 1 }); landUV(isl, k); placeIsland(isl, p.x, p.z, p.o.yaw ?? rng.range(0, TAU), k); w.addIsle(isl); p.o.y = 0; p.o.init = hide(isl, w);
        for (const s of isl.sites) pads.push({ isl, s });
        yield;
      }
      // ---- 4. everything smaller by the same distribution: ships and rocks, cities (on the lands, and on islands of their own), wild islands
      const sail = (rad, spd) => (s, r, pt) => ({ drift: { type: 'wander', home: { x: pt.x, z: pt.z }, rad, keep: 'sea', depth: 0.15 * KS, turn: 0.4, bob: 0.004 * KS, spd: spd * (0.6 + 0.8 * r.next()) } });
      const around = (r, s) => { for (let i = 0; i < 40; i++) { const o = w.isles[Math.floor(r.next() * w.isles.length)], a = r.range(0, TAU), d = o.rad * r.range(1.1, 1.9) + s + 0.3, x = o.cx + Math.cos(a) * d, z = o.cz + Math.sin(a) * d; if (Math.hypot(x, z) > w.limit * 0.97 || !free(x, z, s * 0.6)) continue; ctx.tmpPt.x = x; ctx.tmpPt.z = z; return ctx.tmpPt; } return null; };
      const cap = { town: mob ? 40 : 110, sea: mob ? 16 : 44, small: mob ? 50 : 130 }; let padI = 0;
      const pick = (s) => { let b = protos[0]; for (const p of protos) if (Math.abs(1.9 * p.world.R0 * u - s) < Math.abs(1.9 * b.world.R0 * u - s)) b = p; return b; };
      const town = (r, s) => { if (cap.town <= 0 || padI >= pads.length) return null; const pd = pads[padI++], q = pd.isl.to(pd.s.x, pd.s.z, ctx.tmpPt); ctx.tmpPad = pd; cap.town--; return q; };
      const seaCity = (r, s) => { if (cap.sea <= 0) return null; const q = r.next() < 0.6 ? around(r, s * 0.6) : sea(keep, 0.7)(r, s); if (q) cap.sea--; return q; };
      const small = (r, s) => { if (cap.small <= 0) return null; const q = r.next() < 0.5 ? around(r, s * 0.6) : sea(keep, 0.7)(r, s); if (q) cap.small--; return q; };
      // the pads are handed out in a shuffled order so every land gets its share
      for (let i = pads.length - 1; i > 0; i--) { const j = Math.floor(rng.next() * (i + 1)), t = pads[i]; pads[i] = pads[j]; pads[j] = t; }
      const G = [
        { kind: T(n, 'skerry'), weight: n === 2 ? 0.2 : 0.12, minSize: 0.09, maxSize: 0.4, place: around },
        { kind: T(n, 'cay'), weight: n === 2 ? 0.5 : 0.9, minSize: 0.12, maxSize: 0.6, place: sea(keep, 0.7), claim: true, claimK: 0.7 },
        { kind: isle, weight: 3.0, minSize: 0.5, maxSize: 4, place: small, claim: true, claimK: 0.66, opts: () => ({ small: true }) },
      ];
      if (n === 2) {
        const KZ = (id) => KINDS[id].size;
        G.push({ kind: 't2_cargo', weight: 0.8, minSize: 0.09, maxSize: Math.max(0.13, KZ('t2_cargo') * 2.2), place: sea(4, 0.6), opts: sail(3.2, 0.014) });
        G.push({ kind: 't2_tanker', weight: 0.8, minSize: 0.09, maxSize: Math.max(0.16, KZ('t2_tanker') * 2.4), place: sea(4, 0.6), opts: sail(3.6, 0.012) });
        if (protos.length) {
          const s0 = 1.9 * protos[0].world.R0 * u, s1 = 1.9 * protos[protos.length - 1].world.R0 * u;
          G.push({ kind: city, weight: 3.2, minSize: s0 * 0.8, maxSize: s1 * 1.25, place: town, opts: () => ({ town: ctx.tmpPad }) });
          G.push({ kind: isle, weight: 1.6, minSize: s0 * 0.8, maxSize: s1 * 1.25, place: seaCity, claim: true, claimK: 0.6, opts: () => ({ seaCity: true }) });
        }
      }
      i0 = ctx.plan.length; yield* scatterByMass(ctx, G, B, { alpha: 1.9 });
      let wi = 0, ci = 0;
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
        } else if (p.kind === isle && o.small) {
          let isl, k;
          if (n === 2) { k = u; isl = wildData((seed * 53 + 613 * ++wi) >>> 0, p.s / k, Noise); isl.treeCap = 0; }
          else { k = p.s / RV; isl = landData((seed * 53 + 613 * ++wi) >>> 0, RV, Noise, { N: Math.max(33, Math.min(57, Math.round(30 + p.s * 12))) | 1, relief: 0.03 }); isl.vk = k / u; }
          yield* islandMeshGen(isl, mats, { stride: 1 }); placeIsland(isl, p.x, p.z, o.yaw ?? rng.range(0, TAU), k); w.addIsle(isl); o.y = 0; o.init = hide(isl, w);
        }
        if ((i & 7) === 7) yield;
      }
      w.finishIsles(); w.nLand = li; w.nTown = w.towns.length; w.nSeaCity = ci; w.nSmall = wi;
    },
    /** islands eaten whole take what stands on them along (credited to the world %, not to the eater a second time) */
    tierTick(game, dt, pack) {
      const w = pack.world;
      while (w.pendingKill && w.pendingKill.length) {
        const isl = w.pendingKill.pop();
        for (const t of isl.kids || []) { const e = t.e; t.dead = true; t.e = null; if (e && e.alive && !e.abs) { e.prox = null; game.eatenMass += e.mass; game.ents.remove(e); } }
      }
    },
    /** only for a direct start in this world (?tier=N): open water near the middle */
    spawns(game, world, m) { const out = [], a0 = game.a0 ?? 0.4; for (let i = 0; i < m; i++) { const a = a0 + (i * TAU) / m; out.push({ x: Math.cos(a) * 9, z: Math.sin(a) * 9, yaw: a + Math.PI, ang: a }); } return out; },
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
            for (const f of ['land', 'under', 'ground', 'bld', 'bldLo', 'decor', 'detail', 'retained', 'clone']) if (o[f] !== undefined) r[f] = o[f];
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
export const T3 = seaTier(3, { key: 'planet', name: 'CONTINENTS', noun: 'world', tagline: 'Whole lands are a mouthful', rAsc: 30, dispH0: 5914 * 30 / 1.4, dispH1: 5914 * (30 / 1.4) ** 2, govMul: 1.9, scoreMul: 27, music: 'planet', nowEdible: ['Islands', 'Lands'] });
T2.kinds = ['Island', 'City', 'Islet', 'Sea rock', 'Cargo ship', 'Tanker']; T3.kinds = ['Land', 'Islet', 'Sea rock'];
