import * as THREE from 'three';
import { RNG, clamp, lerp, smoothstep, hash3, TAU } from './util.js';
import { Building, CELL, FH, SEC, CELL_MASS, CELL_SIZE, STAIR_W, STAIR_D, SHELL } from './building.js';
import { PLAT } from './world.js';
import { KINDS, initKinds } from './kinds.js';
import { makeAtlas, makeDetailTexture } from './textures.js';
import { LO, addGrit } from './model_fx.js';   // ---- GFX ---- low detail tier: no ground bump
import { meadowFx } from './meadow.js'; import { facadeFx, streetFx } from './surfaces.js'; import { hotFx } from './scorch.js';   // ---- SURFACES ---- glass, rooms behind it, puddles
import './kindsCity.js';   // ---- CITY ---- registers the extra edible kinds before initKinds()
import './kindsStreet.js';   // ---- CITY LIFE ----
import { dressStreets } from './streetlife.js';
import { planCity, buildSuper, buildLandmark, buildHarbour, buildFactory, planExtras } from './cityPlan.js';

export const PITCH = 80, ROAD = 14, SIDE = 3, HALF = (PITCH - ROAD) / 2; // block half-extent 33
const WALL_PAL = {
  skyscraper: [0xdfe6ee, 0xcfd8e2, 0xb8c4d2, 0xe8e4da, 0xc0cad6],
  office: [0xd8d4cc, 0xc6ccd4, 0xe0dccf, 0xb9c0c8],
  apartment: [0xe6d9c4, 0xd9cdb8, 0xe0c9b0, 0xcdd6c4, 0xe9e0d0, 0xd2b8a4],
  shop: [0xe8dcc8, 0xd8e0d8, 0xe8d0c0, 0xc8d4e0],
  house: [0xf0ece2, 0xd8ccb4, 0xb8c8d2, 0xe4dccc, 0xb9c6b0, 0xd8b8a4],
  warehouse: [0xc4c8cc, 0xb0b8c0, 0xcfc8b8],
  industrial: [0xb8bcc0, 0xa8b0b8, 0xc8c4b8],
};
const LP = [0, 1, 2, 3].map(() => ({ x: 0.5, z: 0.5, yaw: 0.5 })); LP.i = 0;
const ROOF_PAL = { house: [0x8a3f32, 0x5a4a44, 0x3e4650, 0x6a4a30], other: [0x6a6c70, 0x5a5e62, 0x7a766e] };
const INT_PAL = [0xf0e8da, 0xd8e4ec, 0xeadcd0, 0xe0e8d8, 0xf0dcc8, 0xd8d8ec];

// ---- SMALL START ---- the starter shore: a hatchling (R 0.1) must find food of every size on its way to R ~ 1.1, so the spawn point of every monster gets a dense, size-ladder ecosystem
// ([kind, zone, count at density 1, s0, s1]; item size = kind.size * s). zones: sea = swimmers 7..54 m off the beach (densest at the 16 m spawn offset), float = flotsam on the surface 2..31 m off, wet = waterline sand / shallows
// (-8..+1.5 m), dry = beach (-28..-5 m; scuttlers wander +-3 m). One band = one ~1.5x step of R (good meals 0.3 R .. 1.25 R); ~40 items a band, tuned by tools in the notes of the task.
const STARTER = [
  ['krill', 'sea', 12, 0.7, 1.05], ['shrimp', 'sea', 6, 0.75, 1.05], ['hopper', 'dry', 8, 0.8, 1.1], ['cap', 'float', 5, 0.8, 1], ['cap', 'wet', 5, 0.8, 1], ['periwinkle', 'wet', 7, 0.75, 1.1], ['cockle', 'wet', 4, 0.8, 1.1], ['cockle', 'dry', 4, 0.8, 1.1],   // band 0: R 0.10 (things of 3-7 cm)
  ['minnow', 'sea', 6, 0.8, 1.15], ['shrimp', 'sea', 5, 1.1, 1.4], ['mussel', 'wet', 5, 0.85, 1.2], ['pebble', 'wet', 4, 0.6, 1], ['urchin', 'wet', 2, 0.85, 1.1], ['hermit', 'dry', 5, 0.8, 1.05], ['seastar', 'wet', 3, 0.8, 1], ['can', 'dry', 3, 0.85, 1], ['can', 'float', 2, 0.85, 1], ['cockle', 'wet', 3, 1.3, 1.7],   // band 1: R 0.15 (5-11 cm)
  ['sardine', 'sea', 8, 0.75, 1.05], ['kelp', 'wet', 3, 0.8, 1.1], ['straw', 'dry', 3, 0.9, 1.15], ['straw', 'float', 2, 0.9, 1.15], ['flipflop', 'dry', 2, 0.8, 1], ['flipflop', 'float', 1, 0.8, 1], ['bottle', 'dry', 2, 0.75, 0.95], ['bottle', 'float', 1, 0.75, 0.95], ['hermit', 'dry', 3, 1.15, 1.5], ['seastar', 'wet', 2, 1.2, 1.5], ['tang', 'sea', 4, 0.7, 0.9], ['minnow', 'sea', 4, 1.25, 1.5],   // band 2: R 0.225 (8-20 cm)
  ['tang', 'sea', 5, 0.9, 1.2], ['bucket', 'dry', 3, 0.8, 1], ['beachball', 'dry', 3, 0.8, 1], ['beachball', 'float', 2, 0.8, 1], ['fish', 'sea', 8, 0.4, 0.6], ['crab', 'dry', 6, 0.35, 0.55], ['bottle', 'dry', 2, 1.05, 1.3], ['flipflop', 'dry', 2, 1.1, 1.4], ['sardine', 'sea', 3, 1.3, 1.6], ['pebble', 'wet', 3, 1.8, 3],   // band 3: R 0.34 (14-30 cm)
  ['crab', 'dry', 8, 0.55, 0.85], ['fish', 'sea', 6, 0.65, 0.9], ['fish2', 'sea', 4, 0.4, 0.55], ['beachball', 'dry', 3, 1.1, 1.4], ['bucket', 'dry', 2, 1.1, 1.4], ['sandcastle', 'dry', 2, 0.4, 0.5], ['pebble', 'wet', 3, 3, 4], ['tang', 'sea', 2, 1.3, 1.7], ['dog', 'dry', 1, 0.7, 0.8],   // band 4: R 0.5 (22-45 cm)
  ['crab', 'dry', 8, 0.9, 1.3], ['fish2', 'sea', 8, 0.6, 0.85], ['sandcastle', 'dry', 3, 0.5, 0.65], ['beachball', 'dry', 2, 1.5, 2], ['fish', 'sea', 4, 1, 1.4], ['bucket', 'dry', 3, 1.5, 1.9], ['dog', 'dry', 2, 0.85, 1.05],   // band 5: R 0.76 (35-70 cm)
  ['crab', 'dry', 4, 1.4, 1.9], ['fish2', 'sea', 4, 1, 1.3], ['sandcastle', 'dry', 3, 0.7, 0.9], ['barrel', 'dry', 3, 1, 1.2], ['bin', 'dry', 3, 1, 1.2], ['cone', 'dry', 3, 1, 1.2], ['crate', 'dry', 2, 1, 1.1], ['beachball', 'dry', 2, 2, 2.5],   // band 6: R 1.14 (55-140 cm): hands over to the people / street furniture of the town
];
const FLOAT_DY = { cap: 0.004, straw: 0.004, flipflop: 0.004, bottle: 0.03, can: 0.03, beachball: 0.1 };   // surface flotsam: how deep the model origin sits below the water level (per s)
const SCUTTLE = { hopper: 1, hermit: 1, crab: 1, dog: 1 };
const TINTED = { cap: 7, periwinkle: 3, cockle: 4, pebble: 4, straw: 4, kelp: 3, bottle: 3, flipflop: 5, barrel: 3 };

const FAM_SIB = { concrete: ['punch', 'ribbon'], punch: ['concrete', 'ribbon'], ribbon: ['punch', 'concrete'], stone: ['deco', 'brick'], deco: ['stone'], brick: ['stone', 'concrete'], glassG: ['glassB'], glassB: ['glassG'] };   // ---- MODELS ----
export class City {
  constructor(world, seed, cfg = {}) {
    this.world = world; this.rng = new RNG(seed * 31 + 7); this.seed = seed;
    this.cfg = { density: 1, ...cfg };
    this.buildings = []; this.bgrid = new Map(); this.spawns = []; this.blocks = new Map(); this.roadNodes = new Map(); this.supers = [];
    this.totalMass = 0; this.groundMeshes = []; this.lampPoints = [];
    this.shadowMode = 'all';                     // 'all' | 'near' (only sections close to the shadow focus cast; see updateShadowCasters) | 'off'
  }
  bkey(ix, iz) { return (ix + 4000) * 10000 + (iz + 4000); }

  // ------------------------------------------------------------------
  generate() { for (const _ of this.generateGen()); return this; }
  *generateGen() {                               // generator form: yields between phases and after every block so the caller can slice the build
    const W = this.world, rng = this.rng;
    // ---- valid blocks
    const N = Math.ceil((W.R0 * 1.2) / PITCH); this.blockRange = N;
    let maxD = 1;
    for (let j = -N; j <= N; j++) for (let i = -N; i <= N; i++) {
      const cx = i * PITCH, cz = j * PITCH; let ok = true;
      for (const [ox, oz] of [[-HALF, -HALF], [HALF, -HALF], [-HALF, HALF], [HALF, HALF], [0, 0], [0, -HALF], [0, HALF], [-HALF, 0], [HALF, 0]]) { const h = W.heightAt(cx + ox, cz + oz); if (Math.abs(h - PLAT) > 0.35) { ok = false; break; } }
      if (ok && W.inlandDist(cx, cz) < (W.harbourW(Math.atan2(cz, cx)) > 0.5 ? 20 : 100)) ok = false;   // ---- CITY ---- the harbour valley may reach the shore
      if (ok) { this.blocks.set(this.bkey(i, j), { i, j, cx, cz, d: Math.hypot(cx, cz) }); maxD = Math.max(maxD, Math.hypot(cx, cz)); }
    }
    // keep only the connected component containing the center-most block
    this.maxD = maxD;
    if (!this.blocks.size) throw new Error('no city blocks');
    const start = [...this.blocks.values()].sort((a, b) => a.d - b.d)[0]; const comp = new Set([this.bkey(start.i, start.j)]); const stack = [start];
    while (stack.length) { const b = stack.pop(); for (const [di, dj] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) { const k = this.bkey(b.i + di, b.j + dj); if (this.blocks.has(k) && !comp.has(k)) { comp.add(k); stack.push(this.blocks.get(k)); } } }
    for (const k of [...this.blocks.keys()]) if (!comp.has(k)) this.blocks.delete(k);
    // drop a few blocks randomly for variety (keep connectivity loosely)
    const list = [...this.blocks.values()];
    this.center = { x: start.cx, z: start.cz };
    maxD = 1; for (const b of list) { b.d = Math.hypot(b.cx - this.center.x, b.cz - this.center.z); maxD = Math.max(maxD, b.d); }
    this.maxD = maxD;
    this.coastBlocks = [];
    for (const b of list) { b.z = b.d / maxD; b.coast = W.inlandDist(b.cx, b.cz) < 150; if (b.coast) this.coastBlocks.push(b); }
    planCity(this, list);   // ---- CITY ---- districts, superblocks, landmark towers (sets b.z / b.kind / b.fam / b.sp ...)
    // ---- roads graph
    this.buildRoads(list); yield;
    // ---- blocks
    this.ground = { P: [], N: [], C: [], U: [], I: [] };
    this.gv = 0;
    this.lot = []; this.parks = [];
    let bi = 0; for (const b of list) { this.buildBlock(b, rng); this.prog = ++bi / list.length; yield; }
    this.buildRoadMeshes(); yield;
    this.finishGround(); yield;
    this.scatterOutside(); yield;
    planExtras(this); yield;   // ---- CITY ----
    dressStreets(this); yield;   // ---- CITY LIFE ----
    this.starterShore(); yield;   // ---- SMALL START ----
    this.clearFootprints();   // ---- HOUSE ----
    this.computeTotals();
    return this;
  }

  // ---------- roads ----------
  nodeKey(u, v) { return (u + 500) * 1000 + (v + 500); }
  buildRoads(list) {
    // node (u,v) at ((u+.5)*PITCH, (v+.5)*PITCH). Block (i,j) touches nodes (i-1..i, j-1..j)
    const nodes = this.roadNodes;
    const addNode = (u, v) => { const k = this.nodeKey(u, v); let n = nodes.get(k); if (!n) { n = { u, v, x: (u + 0.5) * PITCH, z: (v + 0.5) * PITCH, adj: [] }; nodes.set(k, n); } return n; };
    this.edges = [];
    const hasBlock = (i, j) => this.blocks.has(this.bkey(i, j));
    for (const b of list) for (const [u, v] of [[b.i - 1, b.j - 1], [b.i, b.j - 1], [b.i - 1, b.j], [b.i, b.j]]) addNode(u, v);
    for (const n of nodes.values()) {
      // ---- CITY ---- a street between two blocks of the same superblock (lake park, stadium, station, airfield) is not built
      const same = (i0, j0, i1, j1) => { const a = this.blocks.get(this.bkey(i0, j0)), b = this.blocks.get(this.bkey(i1, j1)); return !!a && !!b && !!a.sp && a.sp === b.sp && a.sp.blocks.length > 1; };
      const r = nodes.get(this.nodeKey(n.u + 1, n.v)); if (r && (hasBlock(n.u + 1, n.v) || hasBlock(n.u + 1, n.v + 1)) && !same(n.u + 1, n.v, n.u + 1, n.v + 1)) { n.adj.push(r); r.adj.push(n); this.edges.push([n, r]); }
      const d = nodes.get(this.nodeKey(n.u, n.v + 1)); if (d && (hasBlock(n.u, n.v + 1) || hasBlock(n.u + 1, n.v + 1)) && !same(n.u, n.v + 1, n.u + 1, n.v + 1)) { n.adj.push(d); d.adj.push(n); this.edges.push([n, d]); }
    }
    this.nodeList = [...nodes.values()].filter((n) => n.adj.length);
  }

  // ---------- ground quads ----------
  gcol(col) { const m = this._gc || (this._gc = new Map()); let c = m.get(col); if (!c) { c = new THREE.Color(col); m.set(col, c); } return c; }
  gell(cx, cz, rx, rz, y, col, n = 24) { // filled ellipse (triangle fan) facing up
    const G = this.ground, c = this.gcol(col), v0 = this.gv;
    G.P.push(cx, y, cz); G.N.push(0, 1, 0); G.C.push(c.r, c.g, c.b); G.U.push(cx / 6, cz / 6);
    for (let i = 0; i < n; i++) { const a = i / n * TAU, x = cx + Math.cos(a) * rx, z = cz + Math.sin(a) * rz; G.P.push(x, y, z); G.N.push(0, 1, 0); G.C.push(c.r, c.g, c.b); G.U.push(x / 6, z / 6); }
    for (let i = 0; i < n; i++) G.I.push(v0, v0 + 1 + (i + 1) % n, v0 + 1 + i); this.gv += n + 1;
  }
  gquad(x0, z0, x1, z1, y, col, ny = 1) { // horizontal quad facing up
    const G = this.ground, c = this.gcol(col);
    G.P.push(x0, y, z1, x1, y, z1, x1, y, z0, x0, y, z0); for (let i = 0; i < 4; i++) { G.N.push(0, 1, 0); G.C.push(c.r, c.g, c.b); }
    G.U.push(x0 / 6, z1 / 6, x1 / 6, z1 / 6, x1 / 6, z0 / 6, x0 / 6, z0 / 6); G.I.push(this.gv, this.gv + 1, this.gv + 2, this.gv, this.gv + 2, this.gv + 3); this.gv += 4;
  }
  gwall(x0, z0, x1, z1, y0, y1, nx, nz, col) { // vertical quad
    if ((x1 - x0) * nz - (z1 - z0) * nx < 0) { let t = x0; x0 = x1; x1 = t; t = z0; z0 = z1; z1 = t; }   /* CITY LIFE: wound to face its normal: every kerb was turned away from the road and never drawn */
    const G = this.ground, c = this.gcol(col);
    G.P.push(x0, y0, z0, x1, y0, z1, x1, y1, z1, x0, y1, z0); for (let i = 0; i < 4; i++) { G.N.push(nx, 0, nz); G.C.push(c.r, c.g, c.b); }
    G.U.push(0, 0, 1, 0, 1, 1, 0, 1); G.I.push(this.gv, this.gv + 1, this.gv + 2, this.gv, this.gv + 2, this.gv + 3); this.gv += 4;
  }
  buildRoadMeshes() {
    const y = PLAT + 0.04, asph = 0x4b4b4d, line = 0xe8e4d0, yel = 0xe0b020;
    for (const n of this.nodeList) { // intersection
      this.gquad(n.x - ROAD / 2, n.z - ROAD / 2, n.x + ROAD / 2, n.z + ROAD / 2, y, asph);
      // crosswalks
      for (let s = -1; s <= 1; s += 2) for (let k = -5; k <= 5; k += 2) {
        if (n.adj.some((a) => a.z === n.z && Math.sign(a.x - n.x) === s)) this.gquad(n.x + s * (ROAD / 2 - 1.2) - 0.8, n.z + k - 0.5, n.x + s * (ROAD / 2 - 1.2) + 0.8, n.z + k + 0.5, y + 0.01, line);
        if (n.adj.some((a) => a.x === n.x && Math.sign(a.z - n.z) === s)) this.gquad(n.x + k - 0.5, n.z + s * (ROAD / 2 - 1.2) - 0.8, n.x + k + 0.5, n.z + s * (ROAD / 2 - 1.2) + 0.8, y + 0.01, line);
      }
    }
    /* CITY LIFE: what is painted on a street, seen from above: lines beside the parked cars with a tick per bay, arrows before the crossings, a bus lane on some avenues */
    const G = this.ground, poly = (P) => { const c = this.gcol(line), v = this.gv; for (const [x, z] of P) { G.P.push(x, y + 0.012, z); G.N.push(0, 1, 0); G.C.push(c.r, c.g, c.b); G.U.push(x / 6, z / 6); } G.I.push(v, v + 1, v + 2); this.gv += 3; };
    if (!LO) for (const [a, b] of this.edges) {
      const hz = a.z === b.z, L0 = (hz ? Math.min(a.x, b.x) : Math.min(a.z, b.z)) + ROAD / 2, L1 = (hz ? Math.max(a.x, b.x) : Math.max(a.z, b.z)) - ROAD / 2, c = hz ? a.z : a.x, row = Math.round(c / PITCH - 0.5), hs = hash3(row, hz ? 1 : 2, 91), h1 = hash3(row, Math.round((L0 + L1) / 2 / PITCH), hz ? 93 : 94), bus = hs < 0.24;
      const q = (s0, s1, l0, l1) => { const u0 = Math.min(l0, l1), u1 = Math.max(l0, l1); if (hz) this.gquad(s0, c + u0, s1, c + u1, y + 0.012, line); else this.gquad(c + u0, s0, c + u1, s1, y + 0.012, line); };
      for (const s of [-1, 1]) { const l = s * (ROAD / 2 - 3.3);
        if (bus) { q(L0 + 9, L1 - 9, l - 0.09, l + 0.09); for (let t = L0 + 16; t < L1 - 14; t += 18) { const m = s * (ROAD / 2 - 1.75); q(t, t + 2.4, m - 0.7, m - 0.55); q(t, t + 2.4, m + 0.55, m + 0.7); q(t, t + 0.18, m - 0.7, m + 0.7); q(t + 2.22, t + 2.4, m - 0.7, m + 0.7); } }
        else if (h1 < 0.72) { for (let t = L0 + 8; t <= L1 - 8; t += 6) q(t - 0.06, t + 0.06, s * (ROAD / 2 - 0.2), s * (ROAD / 2 - 2.9)); }
        /* right-hand traffic: the arrow points at the end it drives to */
        const dir = hz ? s : -s, e = dir > 0 ? L1 : L0, m = s * 2.75, k = hash3(row + s, Math.round(e / PITCH), hz ? 95 : 96); const at = (t, w) => (hz ? [e - dir * t, c + m + w] : [c + m + w, e - dir * t]), tri = (A, B, C) => { const cr = (B[0] - A[0]) * (C[1] - A[1]) - (B[1] - A[1]) * (C[0] - A[0]); poly(cr < 0 ? [A, B, C] : [A, C, B]); };
        for (const t of [8, 20]) { if (dir > 0) q(e - t - 2.6, e - t, m - 0.08, m + 0.08); else q(e + t, e + t + 2.6, m - 0.08, m + 0.08); if (k < 0.7) tri(at(t - 1.3, 0), at(t, -0.42), at(t, 0.42)); if (k > 0.45) { const o = s * 1; tri(at(t + 1, o * 1.15), at(t + 0.45, o * 0.45), at(t + 1.55, o * 0.45)); if (dir > 0) q(e - t - 1.08, e - t - 0.92, m, m + o * 0.5); else q(e + t + 0.92, e + t + 1.08, m, m + o * 0.5); } }
      }
    }
    for (const [a, b] of this.edges) {
      const hz = a.z === b.z; const x0 = Math.min(a.x, b.x), x1 = Math.max(a.x, b.x), z0 = Math.min(a.z, b.z), z1 = Math.max(a.z, b.z);
      if (hz) { this.gquad(x0 + ROAD / 2, a.z - ROAD / 2, x1 - ROAD / 2, a.z + ROAD / 2, y, asph); for (let x = x0 + ROAD / 2 + 3; x < x1 - ROAD / 2 - 3; x += 8) this.gquad(x, a.z - 0.12, x + 3.5, a.z + 0.12, y + 0.01, yel); }
      else { this.gquad(a.x - ROAD / 2, z0 + ROAD / 2, a.x + ROAD / 2, z1 - ROAD / 2, y, asph); for (let z = z0 + ROAD / 2 + 3; z < z1 - ROAD / 2 - 3; z += 8) this.gquad(a.x - 0.12, z, a.x + 0.12, z + 3.5, y + 0.01, yel); }
    }
  }
  finishGround() {
    const G = this.ground; const g = new THREE.BufferGeometry();
    g.setAttribute('position', new THREE.Float32BufferAttribute(G.P, 3)); g.setAttribute('normal', new THREE.Float32BufferAttribute(G.N, 3)); g.setAttribute('color', new THREE.Float32BufferAttribute(G.C, 3)); g.setAttribute('uv', new THREE.Float32BufferAttribute(G.U, 2));
    g.setIndex(new THREE.Uint32BufferAttribute(G.I, 1)); g.computeBoundingSphere(); this.groundGeo = g; this.ground = null;
  }

  // ---------- spawns ----------
  S(k, x, z, o = {}) {
    const y = o.y ?? this.world.heightAt(x, z);
    // ---- MODELS ---- people get their shirt colour from where they stand (a hash, no random draw: the generator's sequence stays as it was)
    if (o.tintI === undefined && k.charCodeAt(0) === 112 && k.startsWith('person')) o.tintI = ((Math.imul(Math.round(x * 8), 73856093) ^ Math.imul(Math.round(z * 8), 19349663)) >>> 0) % 16;
    // ---- MODELS ---- a share of the plain cars become hatchbacks, SUVs and pickups (position hash, no random draw). Only kinds the traffic code has a class for (k.drives) are handed out.
    if (k === 'car') { const h = (((Math.imul(Math.round(x * 4), 83492791) ^ Math.imul(Math.round(z * 4), 2971215073) ^ Math.imul((o.tintI | 0) + 1, 2654435761)) >>> 0) % 1000) / 1000, v = h < 0.24 ? 'carH' : h < 0.42 ? 'carS' : h < 0.54 ? 'pickup' : null; if (v && KINDS[v] && KINDS[v].drives) k = v; }
    this.spawns.push({ k, x, y, z, yaw: o.yaw ?? this.rng.range(0, TAU), ...o });
  }
  groundY(x, z) {
    const h = this.world.heightAt(x, z); if (h < PLAT - 0.6 || h > PLAT + 0.6) return h;
    for (const g of this.supers) if (x > g.ix0 && x < g.ix1 && z > g.iz0 && z < g.iz1) return PLAT + 0.19;   // ---- CITY ---- merged block (roads removed)
    const b = this.blocks.get(this.bkey(Math.round(x / PITCH), Math.round(z / PITCH)));
    if (b && Math.abs(x - b.cx) < HALF && Math.abs(z - b.cz) < HALF) return Math.abs(x - b.cx) < 30 && Math.abs(z - b.cz) < 30 ? PLAT + 0.19 : PLAT + 0.16;
    return b || this.blocks.size ? PLAT + 0.04 : h;
  }

  buildBlock(b, rng) {
    const { cx, cz } = b; const zone = b.z; const y0 = PLAT;
    if (b.sp && b.sp.blocks.length > 1) { if (b.sp.blocks[0] === b) buildSuper(this, b.sp, rng); return; }   // ---- CITY ---- merged block: the first sub-block builds the whole thing
    // sidewalk ring and lot ground
    const sw = 0xb4b2aa;
    this.gquad(cx - HALF, cz - HALF, cx + HALF, cz + HALF, y0 + 0.16, sw);
    for (const [nx, nz, ax, az, bx, bz] of [[0, -1, cx - HALF, cz - HALF, cx + HALF, cz - HALF], [0, 1, cx + HALF, cz + HALF, cx - HALF, cz + HALF], [-1, 0, cx - HALF, cz + HALF, cx - HALF, cz - HALF], [1, 0, cx + HALF, cz - HALF, cx + HALF, cz + HALF]]) this.gwall(ax, az, bx, bz, y0 + 0.02, y0 + 0.16, nx, nz, 0x8a8a86);
    for (const [ax, az, bx, bz] of [[-HALF, -HALF, HALF, 0.34 - HALF], [-HALF, HALF - 0.34, HALF, HALF], [-HALF, 0.34 - HALF, 0.34 - HALF, HALF - 0.34], [HALF - 0.34, 0.34 - HALF, HALF, HALF - 0.34]]) this.gquad(cx + ax, cz + az, cx + bx, cz + bz, y0 + 0.166, 0xcac7bd);   /* CITY LIFE: the kerb stones */
    // block kind
    let kind;
    const r = rng.next();
    if (b.kind) kind = b.kind;   // ---- CITY ---- chosen by planCity()
    else if (b.coast && r < 0.55) kind = 'industrial';
    else if (zone < 0.22) kind = r < 0.62 ? 'tower' : r < 0.82 ? 'quad-office' : r < 0.92 ? 'plaza' : 'park';
    else if (zone < 0.55) kind = r < 0.5 ? 'quad-mid' : r < 0.68 ? 'strip' : r < 0.8 ? 'park' : r < 0.9 ? 'apartments' : 'plaza';
    else kind = r < 0.7 ? 'houses' : r < 0.82 ? 'park' : r < 0.92 ? 'strip' : 'apartments';
    b.kind = kind;
    const lots = [];
    const L = SIDE === 3 ? 30 : 30; // inner lot extent half = 30
    const ix0 = cx - 30, iz0 = cz - 30;
    if (kind === 'tower' || kind === 'plaza' || kind === 'park' && false) lots.push({ x: ix0, z: iz0, w: 60, d: 60 });
    else if (kind === 'quad-office' || kind === 'quad-mid' || kind === 'strip' || kind === 'apartments') { for (let a = 0; a < 2; a++) for (let c = 0; c < 2; c++) lots.push({ x: ix0 + a * 30, z: iz0 + c * 30, w: 30, d: 30 }); }
    else if (kind === 'houses' || kind === 'oldtown') { for (let a = 0; a < 3; a++) for (let c = 0; c < 3; c++) lots.push({ x: ix0 + a * 20, z: iz0 + c * 20, w: 20, d: 20 }); }
    else if (kind === 'industrial') { lots.push({ x: ix0, z: iz0, w: 60, d: 60 }); }
    else if (kind === 'landmark' || kind === 'harbour' || kind === 'factory') { /* built by cityPlan */ }
    else if (kind === 'park') { lots.push({ x: ix0, z: iz0, w: 60, d: 60 }); }
    b.lots = lots;
    // lot ground color
    const groundCol = { tower: 0x9c9a94, plaza: 0xb0aca0, park: 0x53703a, houses: 0x5c7840, industrial: 0x777672, 'quad-office': 0x9c9a94, 'quad-mid': 0x9a9890, strip: 0x9a9890, apartments: 0x74805c, oldtown: 0x9a9488, landmark: 0xb0aca0, harbour: 0x7a7a76, factory: 0x777672 }[kind];
    this.gquad(cx - 30, cz - 30, cx + 30, cz + 30, y0 + 0.19, groundCol);
    if (kind === 'plaza') { // paving pattern
      for (let a = -4; a < 4; a++) for (let c = -4; c < 4; c++) if ((a + c) % 2 === 0) this.gquad(cx + a * 7.5 + 0.05, cz + c * 7.5 + 0.05, cx + a * 7.5 + 7.45, cz + c * 7.5 + 7.45, y0 + 0.2, 0xa8a49a);
    }
    if (kind === 'park') { this.gquad(cx - 2, cz - 30, cx + 2, cz + 30, y0 + 0.2, 0xbfb59a); this.gquad(cx - 30, cz - 2, cx + 30, cz + 2, y0 + 0.2, 0xbfb59a); }
    // buildings
    if (kind === 'landmark') buildLandmark(this, b, rng); else if (kind === 'harbour') buildHarbour(this, b, rng, this.world); else if (kind === 'factory') buildFactory(this, b, rng);
    if (kind === 'tower' && b.landmark) this.makeLandmarkTower(b, rng);
    else for (const lot of lots) {
      let style = null;
      if (kind === 'strip' && !b.gas && rng.chance(0.28)) { b.gas = true; const fr = lot.x + lot.w / 2 - cx, fz = lot.z + lot.d / 2 - cz; this.S('gasstation', lot.x + lot.w / 2, lot.z + lot.d / 2, { y: y0 + 0.2, yaw: Math.abs(fr) > Math.abs(fz) ? (fr > 0 ? Math.PI / 2 : -Math.PI / 2) : (fz > 0 ? Math.PI : 0) }); continue; }   // ---- CITY ---- one lot of a strip block may be a petrol station
      if (kind === 'tower') style = 'skyscraper';
      else if (kind === 'quad-office') style = rng.chance(0.6) ? 'skyscraper' : 'office';
      else if (kind === 'quad-mid') style = rng.pick(['office', 'apartment', 'apartment', 'shop', 'office']);
      else if (kind === 'strip') style = rng.chance(0.75) ? 'shop' : 'apartment';
      else if (kind === 'apartments') style = rng.chance(0.8) ? 'apartment' : 'shop';
      else if (kind === 'houses') style = rng.chance(0.88) ? 'house' : 'shop';
      else if (kind === 'oldtown') style = rng.pick(['shop', 'shop', 'apartment']);
      else if (kind === 'industrial') style = 'industrial';
      if (style) { const hb = this.makeBuilding(lot, style, b, rng, zone); if (style === 'house') this.houseYard(hb, lot, b); }   // ---- CITY ---- driveway, front walk and the odd pool (ground decals only)
    }
    this.decorateBlock(b, rng);
  }

  // opt (---- CITY ----): exact {x0,z0,nx,nz,ny} fixes the footprint; fam facade family; wallCol; lit night-light factor; front; profile; crown; noGear
  makeBuilding(lot, style, block, rng, zone, opt = {}) {
    const marginC = style === 'house' ? 1 : 0;
    let nx = Math.floor(lot.w / CELL) - marginC * 2 - rng.int(0, style === 'skyscraper' ? 2 : 1), nz = Math.floor(lot.d / CELL) - marginC * 2 - rng.int(0, style === 'skyscraper' ? 2 : 1);
    let ny;
    if (style === 'skyscraper') { ny = Math.round(lerp(34, 14, smoothstep(0, 0.5, zone)) + rng.range(-5, 11)); if (zone < 0.1) ny += 8; }
    else if (style === 'office') ny = rng.int(7, 15);
    else if (style === 'apartment') ny = rng.int(4, 9);
    else if (style === 'shop') ny = rng.int(1, 3);
    else if (style === 'house') { ny = rng.int(1, 2); nx = rng.int(5, 6); nz = rng.chance(0.5) ? 4 : 6; }
    else ny = 2;
    if (style === 'industrial') { nx = Math.floor(lot.w / CELL) - 4; nz = Math.floor(lot.d / CELL) - 10 - rng.int(0, 2); ny = 2; }
    if (style === 'shop') { nx = Math.max(4, nx - rng.int(0, 2)); nz = Math.max(4, nz - rng.int(0, 2)); }
    if (style === 'warehouse') { nx = Math.floor(lot.w / CELL) - 4; nz = Math.floor(lot.d / CELL) - 6 - rng.int(0, 2); ny = rng.int(2, 3); }
    if (opt.exact) { nx = opt.exact.nx; nz = opt.exact.nz; ny = opt.exact.ny; }
    nx = Math.max(3, nx); nz = Math.max(3, nz);
    const pitched = style === 'house';
    if (pitched) { if (nx >= nz) { if (nz % 2) nz--; } else if (nx % 2) nx--; nx = Math.max(4, nx); nz = Math.max(4, nz); }
    // placement inside lot
    const ox = lot.w - nx * CELL, oz = lot.d - nz * CELL; let px = lot.x + (style === 'house' ? ox * 0.5 : ox * rng.range(0.35, 0.65)), pz = lot.z + (style === 'house' ? oz * 0.62 : oz * rng.range(0.35, 0.65));
    if (opt.exact) { px = opt.exact.x0; pz = opt.exact.z0; }
    const relx = lot.x + lot.w / 2 - block.cx, relz = lot.z + lot.d / 2 - block.cz;
    let front; if (Math.abs(relx) < 1 && Math.abs(relz) < 1) front = rng.int(0, 3); else front = Math.abs(relx) > Math.abs(relz) ? (relx > 0 ? 1 : 3) : (relz > 0 ? 2 : 0);
    if (style === 'house') front = Math.abs(relz) >= Math.abs(relx) ? (relz > 0 ? 2 : 0) : (relx > 0 ? 1 : 3);
    if (opt.front !== undefined) front = opt.front;
    const fam = opt.fam || block.fam;   // district facade family (planCity); houses and sheds keep the original palette of facades
    let facade = style === 'house' ? rng.pick(['clap', 'brick', 'clap', 'clap']) : style === 'warehouse' || style === 'industrial' ? 'siding'
      : fam ? fam : style === 'apartment' ? rng.pick(['brick', 'brick', 'concrete']) : style === 'shop' ? rng.pick(['brick', 'concrete']) : 'concrete';
    // ---- MODELS ---- about a quarter of a district's buildings take a sibling of its facade family, so a block is not one facade repeated (hash of the building's index: no random draw)
    if (!opt.fam && FAM_SIB[facade] && style !== 'house') { const h = hash3(this.buildings.length * 17 + 3, 5, 11); if (h < 0.27) { const L = FAM_SIB[facade]; facade = L[Math.floor(h * 1000) % L.length]; } }
    const pal = WALL_PAL[style] || WALL_PAL.office;
    const b = new Building({
      id: this.buildings.length, x0: px, z0: pz, baseY: PLAT + 0.2, nx, nz, ny, style, seed: (this.seed * 131 + this.buildings.length * 7919) >>> 0, facade, front,
      wallCol: opt.wallCol ?? rng.pick(pal), roofCol: rng.pick(pitched ? ROOF_PAL.house : ROOF_PAL.other), pitched, ridgeH: pitched ? Math.min(nx, nz) * CELL * 0.28 : 0, palette: [rng.pick(INT_PAL), rng.pick(INT_PAL), rng.pick(INT_PAL)],
      litChance: 0.5, litMul: (block.lit ?? 1) * (opt.lit ?? 1), shopVar: rng.int(0, 2), profile: opt.profile, crown: opt.crown || 0,
    });
    b.generate(); b.block = block; b.zone = zone;
    this.buildings.push(b);
    for (let gx = Math.floor(b.x0 / 32); gx <= Math.floor(b.x1 / 32); gx++) for (let gz = Math.floor(b.z0 / 32); gz <= Math.floor(b.z1 / 32); gz++) { const k = this.bkey(gx, gz); let a = this.bgrid.get(k); if (!a) this.bgrid.set(k, (a = [])); a.push(b); }
    // rooftop gear
    if (!pitched && ny > 1 && !opt.noGear) {
      const sk = style === 'skyscraper' || ny > 12, n = sk ? rng.int(1, 4) : rng.int(0, 3); const f = b.foot[ny - 1]; const top = b.baseY + ny * FH + 0.3;
      for (let t = 0; t < n; t++) {
        const k = rng.pick(sk ? ['antenna', 'acunit', 'watertank', 'antenna', 'dish', 'penthouse', 'acunit'] : style === 'shop' || style === 'apartment' ? ['acunit', 'acunit', 'watertank', 'solar', 'antenna', 'dish', 'rsign'] : ['acunit', 'acunit', 'watertank', 'solar', 'antenna']);
        if ((k === 'penthouse' || k === 'rsign') && (f[2] - f[0] < 4 || f[3] - f[1] < 3)) continue;   // too small a roof for the big clutter
        const cxc = rng.int(f[0], f[2] - 1), czc = rng.int(f[1], f[3] - 1); const x = b.x0 + (cxc + 0.5) * CELL + rng.range(-0.6, 0.6), z = b.z0 + (czc + 0.5) * CELL + rng.range(-0.6, 0.6);
        if (b.stair && cxc >= b.stair.x && cxc < b.stair.x + STAIR_W && czc >= b.stair.z && czc < b.stair.z + STAIR_D) continue;
        (b.gearCells || (b.gearCells = new Set())).add(czc * b.nx + cxc); const lift = b.decoTop(cxc, czc);   // ---- MODELS ---- the mesh's own roof clutter keeps off this cell; a prop on a tower's plant room stands on its roof
        if (k === 'rsign') this.S(k, x, z, { y: top + lift, bld: b, cell: [cxc, ny - 1, czc], yaw: b.front % 2 ? Math.PI / 2 : 0 }); else this.S(k, x, z, { y: top + lift, bld: b, cell: [cxc, ny - 1, czc] });
      }
    }
    return b;
  }

  // ---- CITY ---- suburb yard decals on the merged ground mesh (no entities, no draw calls, own RNG so the layout stream of the city is untouched): a driveway beside the front door, a front walk, a backyard pool in ~1 of 4 lots
  houseYard(h, lot, blk) {
    const f = h.front, z = f === 0 || f === 2, sg = f === 2 || f === 1 ? 1 : -1;
    if ((z ? lot.z + lot.d / 2 - blk.cz : lot.x + lot.w / 2 - blk.cx) * sg < 15) return;   // only the outer lots, whose front looks at the street
    const r = new RNG(h.seed ^ 0x5bd1e995), y = PLAT + 0.2;
    const fa = z ? (sg > 0 ? h.z1 : h.z0) : (sg > 0 ? h.x1 : h.x0), la = z ? (sg > 0 ? lot.z + lot.d : lot.z) : (sg > 0 ? lot.x + lot.w : lot.x);   // front wall / lot edge on the front axis
    const ba = z ? (sg > 0 ? h.z0 : h.z1) : (sg > 0 ? h.x0 : h.x1), bl = z ? (sg > 0 ? lot.z : lot.z + lot.d) : (sg > 0 ? lot.x : lot.x + lot.w);   // back wall / back edge of the lot
    const mid = z ? (h.x0 + h.x1) / 2 : (h.z0 + h.z1) / 2, half = z ? (h.x1 - h.x0) / 2 : (h.z1 - h.z0) / 2, side = r.sign();
    const strip = (c, w, a0, a1, yy, col) => { const lo = Math.min(a0, a1), hi = Math.max(a0, a1); if (hi - lo < 0.2) return; (blk.paved || (blk.paved = [])).push(z ? [c - w / 2, lo, c + w / 2, hi] : [lo, c - w / 2, hi, c + w / 2]); if (z) this.gquad(c - w / 2, lo, c + w / 2, hi, yy, col); else this.gquad(lo, c - w / 2, hi, c + w / 2, yy, col); };
    strip(mid + side * Math.max(0, half - 2.2), 3, fa, la, y + 0.01, 0x8d8b86);   // driveway
    strip(mid - side * 0.4, 1.3, fa, la, y + 0.01, 0xc4bfb0);                       // front walk
    const gap = Math.abs(ba - bl);
    if (gap >= 4.2 && r.chance(0.26)) {                                              // backyard pool: coping + water
      const pw = Math.min(6, half * 1.6), pd = Math.min(3.2, gap - 1.4), a0 = ba - sg * 0.9, a1 = a0 - sg * pd;
      strip(mid, pw + 1, a0 + sg * 0.5, a1 - sg * 0.5, y + 0.01, 0xd2d4d0); strip(mid, pw, a0, a1, y + 0.02, 0x3fa9d8);
      const p0 = Math.min(a0 + sg * 0.5, a1 - sg * 0.5), p1 = Math.max(a0 + sg * 0.5, a1 - sg * 0.5); lot.pool = z ? [mid - pw / 2 - 1.5, p0 - 1.5, mid + pw / 2 + 1.5, p1 + 1.5] : [p0 - 1.5, mid - pw / 2 - 1.5, p1 + 1.5, mid + pw / 2 + 1.5];   // keep trees and the parked car out of it
    }
  }
  // ---- CITY ---- the block's single landmark tower: 10-14 cells square, 38-66 floors, with a silhouette profile + crown + spire/helipad/sign
  makeLandmarkTower(b, rng) {
    const prof = b.landmark, core = b.dc < PITCH * 1.6 || b.lmIndex === 0;
    const n = Math.max(prof === 'stepped' ? 12 : 10, rng.int(10, 14)), ny = Math.round((core ? 54 : 42) + rng.range(-4, 12));
    const ix0 = b.cx - 30, iz0 = b.cz - 30, o = Math.floor((20 - n) / 2);
    const fam = prof === 'crown' || prof === 'stepped' ? 'deco' : prof === 'twist' ? 'glassB' : prof === 'taper' ? 'glassG' : b.fam;
    const t = this.makeBuilding({ x: ix0, z: iz0, w: 60, d: 60 }, 'skyscraper', b, rng, b.z, { exact: { x0: ix0 + o * CELL, z0: iz0 + o * CELL, nx: n, nz: n, ny }, profile: prof, crown: prof === 'crown' || fam === 'deco' ? 3 : 0, fam, lit: 1.25, noGear: true, front: rng.int(0, 3) });
    const f = t.foot[ny - 1], top = t.baseY + ny * FH + 0.3;
    const ccx = (f[0] + f[2] - 1) >> 1, ccz = (f[1] + f[3] - 1) >> 1; const x = t.x0 + (ccx + 0.5) * CELL, z = t.z0 + (ccz + 0.5) * CELL;
    const spot = !(t.stair && ccx >= t.stair.x && ccx < t.stair.x + STAIR_W && ccz >= t.stair.z && ccz < t.stair.z + STAIR_D) && t.has(ccx, ny - 1, ccz);
    t.lmTop = prof === 'podium' || prof === 'twist' ? 'pad' : 'spire';   // ---- MODELS ---- the landmark's top prop stands on a raised roof tier of the mesh
    if (spot) this.S(prof === 'podium' || prof === 'twist' ? 'helipad' : 'spire', x, z, { y: top + t.decoTop(ccx, ccz), bld: t, cell: [ccx, ny - 1, ccz] });
    return t;
  }

  decorateBlock(b, rng) {
    const { cx, cz, kind } = b, W = this.world; const y0 = PLAT + 0.2; const dens = this.cfg.density;
    // sidewalk props along perimeter ring (offset from edge)
    const edge = HALF - 1.5; const per = [];
    for (let s = -edge; s <= edge; s += 6) { per.push([cx + s, cz - edge, 0], [cx + s, cz + edge, 2], [cx - edge, cz + s, 3], [cx + edge, cz + s, 1]); }
    for (let s = -edge + 9, k = 0; s < edge; s += 24, k++) for (const [x, z, ix, iz] of [[cx + s, cz - edge, 0, 1], [cx - s, cz + edge, 0, -1], [cx - edge, cz - s, 1, 0], [cx + edge, cz + s, -1, 0]]) { this.S('lamp', x, z, { y: y0 - 0.03, yaw: Math.atan2(-ix, -iz) }); this.lampPoints.push([x, y0 + 6.8, z]); }   /* one lamp every 24 m on each side, turned to the road */
    let li = 0;
    for (const [x, z, side] of per) {
      li++;
      const inward = [[0, 1], [-1, 0], [0, -1], [1, 0]][side]; const yaw = Math.atan2(-inward[0], -inward[1]) + Math.PI;
      if (li % 4 === 0) { /* the lamps stood here: every fourth entry of the list is always the same side of the block, so they were 6 m apart along one side of a street and the other had none */ }
      else if (li % 7 === 3 && (b.z > 0.3 || kind === 'strip')) this.S(rng.chance(0.5) ? 'tree' : 'treeS', x, z, { y: y0 - 0.03 });
      else if (li % 11 === 5) this.S(rng.pick(['hydrant', 'bin', 'mailbox', 'bench', 'bin']), x, z, { y: y0 - 0.03, yaw: Math.atan2(inward[0], inward[1]) });
      else if (li % 23 === 8) this.S('busstop', x, z, { y: y0 - 0.03, yaw: Math.atan2(inward[0], inward[1]) });
    }
    // corner traffic lights
    for (const [sx, sz] of [[-1, -1], [1, -1], [-1, 1], [1, 1]]) this.S('trafficlight', cx + sx * (HALF - 0.6), cz + sz * (HALF - 0.6), { y: y0 - 0.03, yaw: Math.atan2(-sx, -sz) });
    // parked cars along curbs
    if (b.z < 0.9) for (let k = 0; k < Math.round(7 * dens); k++) {
      const side = rng.int(0, 3), t = rng.range(-30, 30); const off = HALF + 2.2;
      const kk = rng.pick(['car', 'car', 'car', 'van', 'car']);
      const x = side === 0 ? cx + t : side === 2 ? cx + t : (side === 1 ? cx + off : cx - off), z = side === 1 || side === 3 ? cz + t : (side === 0 ? cz - off : cz + off);
      this.S(kk, x, z, { y: PLAT + 0.04, yaw: side % 2 === 0 ? (rng.chance(0.5) ? 0 : Math.PI) + Math.PI / 2 : (rng.chance(0.5) ? 0 : Math.PI), parked: true, tintI: rng.int(0, 7) });
    }
    // per-kind scenery
    if (kind === 'park') {
      for (let k = 0; k < Math.round(34 * dens); k++) { const x = cx + rng.range(-28, 28), z = cz + rng.range(-28, 28); if (Math.abs(x - cx) < 3.5 || Math.abs(z - cz) < 3.5) continue; this.S(rng.pick(['tree', 'tree', 'treeS', 'pine', 'bush', 'bush']), x, z, { y: y0, s: rng.range(0.85, 1.3) }); }
      this.S('fountain', cx + 12, cz + 12, { y: y0 }); this.S('statue', cx - 14, cz - 12, { y: y0 });
      for (let k = 0; k < 8; k++) this.S('bench', cx + (k < 4 ? -4.8 : 4.8), cz - 24 + (k % 4) * 15, { y: y0, yaw: k < 4 ? Math.PI / 2 : -Math.PI / 2 });
      for (let k = 0; k < Math.round(10 * dens); k++) this.people(cx + rng.range(-27, 27), cz + rng.range(-27, 27), { area: { x: cx, z: cz, hx: 28, hz: 28 } }, rng);
    } else if (kind === 'plaza') {
      this.S('fountain', cx, cz, { y: y0 }); for (let k = 0; k < 4; k++) this.S('statue', cx + (k % 2 ? 18 : -18), cz + (k < 2 ? 18 : -18), { y: y0 });
      for (let k = 0; k < 3; k++) this.S('billboard', cx + (k - 1) * 18, cz - 26, { y: y0, yaw: 0 });
      for (let k = 0; k < Math.round(16 * dens); k++) this.people(cx + rng.range(-28, 28), cz + rng.range(-28, 28), { area: { x: cx, z: cz, hx: 29, hz: 29 } }, rng);
      for (let k = 0; k < 8; k++) this.S(rng.pick(['bench', 'tree', 'kiosk']), cx + rng.range(-26, 26), cz + rng.range(-26, 26), { y: y0 });
    } else if (kind === 'industrial') {
      for (let a = 0; a < 3; a++) for (let c = 0; c < 4; c++) { const x = cx - 20 + a * 3.6, z = cz - 24 + c * 13; const stack = rng.int(1, 3); for (let h = 0; h < stack; h++) this.S('container' + rng.int(0, 4), x, z, { y: y0 + h * 2.6, yaw: 0, stack: h }); }
      for (let k = 0; k < 3; k++) this.S('fueltank', cx + 22, cz - 20 + k * 14, { y: y0 });
      this.S('crane', cx + 26, cz + 22, { y: y0 }); this.S('crane', cx - 26, cz + 22, { y: y0 }); this.S('radiotower', cx - 26, cz - 26, { y: y0 });
      for (let k = 0; k < Math.round(12 * dens); k++) this.S(rng.pick(['crate', 'barrel', 'barrel', 'dumpster', 'generator', 'transformer', 'crate']), cx + rng.range(-28, 28), cz + rng.range(-28, 28), { y: y0 });
      for (let k = 0; k < 3; k++) this.S('truck', cx + rng.range(-12, 12), cz + 28, { y: y0, yaw: rng.range(0, TAU), parked: true, tintI: k });
    } else if (kind === 'houses') {
      for (const lot of b.lots) {
        const pl = lot.pool, inPool = (x, z) => !!pl && x > pl[0] && x < pl[2] && z > pl[1] && z < pl[3];   // ---- CITY ---- backyard pool (houseYard): no tree or parked car on the water
        for (let k = 0; k < rng.int(2, 4); k++) { const x = lot.x + rng.range(1.5, 18.5), z = lot.z + rng.range(1.5, 18.5), kk = rng.pick(['tree', 'treeS', 'bush', 'bush', 'treeS']), sc = rng.range(0.8, 1.2); if (!inPool(x, z)) this.S(kk, x, z, { y: y0, s: sc }); }
        if (rng.chance(0.5)) { const x = lot.x + rng.range(3, 17), z = lot.z + (rng.chance(0.5) ? 2.5 : 17.5), yw = rng.range(0, TAU), ti = rng.int(0, 7); if (!inPool(x, z)) this.S('car', x, z, { y: y0, parked: true, yaw: yw, tintI: ti }); }
      }
      for (let k = 0; k < Math.round(4 * dens); k++) this.people(cx + rng.range(-28, 28), cz + rng.range(-28, 28), { area: { x: cx, z: cz, hx: 29, hz: 29 } }, rng);
      if (rng.chance(0.3)) this.S('powerpole', cx + rng.range(-25, 25), cz + (rng.chance(0.5) ? 30 : -30), { y: y0 });
    } else {
      for (let k = 0; k < Math.round(5 * dens); k++) this.S(rng.pick(['bin', 'bench', 'crate', 'dumpster', 'tree', 'bush']), cx + rng.range(-29, 29), cz + rng.range(-29, 29), { y: y0 });
    }
    // pedestrians on sidewalk loop
    const walkers = Math.round((kind === 'park' || kind === 'plaza' ? 3 : 6 - b.z * 4) * dens * rng.range(0.7, 1.3));
    for (let k = 0; k < walkers; k++) { const s = rng.range(0, 8 * edge); const p = this.loopPos(b, s, edge); this.S('person' + rng.int(0, 5), p.x, p.z, { y: y0, walk: { b, s, dir: rng.sign(), edge, lat: rng.range(-1, 1) } }); }
  }
  people(x, z, ctx, rng) { this.S('person' + rng.int(0, 5), x, z, { y: PLAT + 0.2, area: ctx.area }); }
  loopPos(b, s, edge) { // position along the sidewalk loop at parameter s (0..8*edge)
    const L = 2 * edge; s = ((s % (4 * L)) + 4 * L) % (4 * L); const side = Math.floor(s / L), t = s - side * L - edge;
    const p = LP[LP.i = (LP.i + 1) & 3];   /* SPEED: four objects in turn; nobody keeps one */
    if (side === 0) { p.x = b.cx + t; p.z = b.cz - edge; p.yaw = Math.PI / 2; } else if (side === 1) { p.x = b.cx + edge; p.z = b.cz + t; p.yaw = 0; } else if (side === 2) { p.x = b.cx - t; p.z = b.cz + edge; p.yaw = -Math.PI / 2; } else { p.x = b.cx - edge; p.z = b.cz - t; p.yaw = Math.PI; }
    return p;
  }

  scatterOutside() {
    const W = this.world, rng = this.rng, dens = this.cfg.density;
    const inCity = (x, z) => this.blocks.has(this.bkey(Math.round(x / PITCH), Math.round(z / PITCH))) && Math.abs(x - Math.round(x / PITCH) * PITCH) < 47 && Math.abs(z - Math.round(z / PITCH) * PITCH) < 47;
    const R0 = W.R0;
    // trees, rocks, beach, animals
    const tries = Math.round(5200 * dens * (W.R0 / 560) ** 2);
    for (let k = 0; k < tries; k++) {
      const th = rng.range(0, TAU), d = Math.sqrt(rng.next()) * R0 * 1.25; const x = Math.cos(th) * d, z = Math.sin(th) * d;
      const h = W.heightAt(x, z); if (h < 0.4) continue; if (inCity(x, z)) continue;
      const u = W.inlandDist(x, z);
      if (u < 70) { if (rng.chance(0.14)) this.S('palm', x, z, { s: rng.range(0.8, 1.2) }); else if (rng.chance(0.05)) this.S('bush', x, z); continue; }
      if (h < PLAT + 1.5 && this.nearCity(x, z, 12)) continue;
      const hill = h > PLAT + 6;
      if (hill) { const r = rng.next(); this.S(r < 0.5 ? 'pine' : r < 0.7 ? 'tree' : r < 0.8 ? 'rock' : r < 0.84 ? 'bigrock' : 'bush', x, z, { s: rng.range(0.8, 1.5) }); }
      else { const r = rng.next(); if (this.nearCity(x, z, 20)) continue; this.S(r < 0.4 ? 'tree' : r < 0.6 ? 'treeS' : r < 0.75 ? 'bush' : r < 0.8 ? 'rock' : 'pine', x, z, { s: rng.range(0.8, 1.3) }); }
    }
    // livestock on hills / meadows
    for (let k = 0; k < Math.round(70 * dens); k++) {
      const th = rng.range(0, TAU), d = rng.range(0.55, 1.0) * R0; const x = Math.cos(th) * d, z = Math.sin(th) * d; const h = W.heightAt(x, z); if (h < 2 || inCity(x, z) || W.inlandDist(x, z) < 90) continue;
      const kk = rng.pick(['cow', 'sheep', 'sheep', 'dog']); const cl = rng.int(1, 4); for (let c = 0; c < cl; c++) this.S(kk, x + rng.range(-8, 8), z + rng.range(-8, 8), { area: { x, z, hx: 14, hz: 14 } });
    }
    // beach life: umbrellas, loungers, surfboards, people, crabs
    for (let k = 0; k < Math.round(900 * dens * (W.R0 / 560)); k++) {
      const th = rng.range(0, TAU), cr = W.coastR(th); const d = cr - rng.range(2, 62); const x = Math.cos(th) * d, z = Math.sin(th) * d; const h = W.heightAt(x, z); if (h < 0.2 || h > 3.2) continue;
      const r = rng.next();
      if (r < 0.14) { this.S('umbrella', x, z); if (rng.chance(0.7)) this.S('lounger', x + 1.5, z + 0.5); if (rng.chance(0.6)) this.S('person' + rng.int(0, 5), x + rng.range(-3, 3), z + rng.range(-3, 3), { area: { x, z, hx: 7, hz: 7 } }); }
      else if (r < 0.2) this.S('surfboard', x, z);
      else if (r < 0.62) this.S('crab', x, z, { area: { x, z, hx: 5, hz: 5 } });
      else if (r < 0.78) { this.S('person' + rng.int(0, 5), x, z, { area: { x, z, hx: 12, hz: 12 } }); }
      else if (r < 0.88) this.S('palm', x, z, { s: rng.range(0.8, 1.2) });
      else this.S('bush', x, z);
    }
    // sea life + boats
    const sp = this.cfg.spawnAngles || [];
    const sea = (n, fn) => { for (let k = 0; k < n; k++) { const th = rng.range(0, TAU), d = W.coastR(th) + rng.range(20, 420); fn(Math.cos(th) * d, Math.sin(th) * d, th, d); } };
    sea(Math.round(520 * dens), (x, z) => { const r = rng.next(); this.S(r < 0.55 ? 'fish' : r < 0.85 ? 'fish2' : r < 0.93 ? 'tuna' : r < 0.97 ? 'dolphin' : r < 0.99 ? 'jelly' : 'shark', x, z, { y: -rng.range(0.3, 3), swim: true, school: Math.floor(rng.range(0, 1e6)) }); });
    for (const th of sp) for (let k = 0; k < 90; k++) { const d = W.coastR(th) + rng.range(25, 190), a = th + rng.range(-0.22, 0.22); this.S(rng.pick(['fish', 'fish', 'fish2', 'jelly', 'fish']), Math.cos(a) * d, Math.sin(a) * d, { y: -rng.range(0.2, 2), swim: true }); }
    sea(Math.round(26 * dens), (x, z, th, d) => this.S(rng.pick(['dinghy', 'dinghy', 'sailboat', 'sailboat', 'fishboat']), x, z, { y: 0, boat: { th, d: Math.hypot(x, z), sp: rng.range(0.4, 1) * rng.sign() } }));
    sea(Math.round(10 * dens), (x, z, th) => { const d = W.coastR(th) + rng.range(260, 560); this.S('whale', Math.cos(th) * d, Math.sin(th) * d, { y: -1, whale: true }); });
    for (let k = 0; k < Math.round(7 * dens); k++) { const th = rng.range(0, TAU), d = W.coastR(th) + rng.range(300, 700); this.S(rng.chance(0.6) ? 'cargoship' : 'tanker', Math.cos(th) * d, Math.sin(th) * d, { y: 0, boat: { th, d, sp: rng.range(0.12, 0.2) * rng.sign() } }); }
    // offshore wind farm
    const wth = rng.range(0, TAU); for (let k = 0; k < Math.round(9 * dens); k++) { const d = W.coastR(wth) + 200 + (k % 3) * 70, a = wth + (Math.floor(k / 3) - 1) * 0.05; const x = Math.cos(a) * d, z = Math.sin(a) * d; if (W.heightAt(x, z) < -45) continue; this.S('windturbine', x, z, { y: W.heightAt(x, z) + 0.5 }); }
    // moving cars on road graph
    // ---- CARS ---- traffic: own random stream (the rest of the generation is unaffected), edges visited in shuffled order, both directions, mixed fleet incl. taxis / police / ambulances / fire trucks
    {
      const crng = new RNG((this.seed * 977 + 31) >>> 0), edges = this.edges.slice(); crng.shuffle(edges); const cars = Math.round(Math.min(260, this.edges.length * 1.1) * dens); // integration: the bigger island (city builder) gets a bigger fleet (was min(150, 1.6 x edges))
      const MIX = [['car', 46], ['taxi', 9], ['van', 9], ['bus', 6], ['truck', 6], ['bike', 8], ['police', 5], ['ambulance', 3], ['firetruck', 2]]; let tot = 0; for (const m of MIX) tot += m[1];
      for (let k = 0; edges.length && k < cars; k++) {
        let [a, b] = edges[k % edges.length]; if (crng.chance(0.5)) { const q = a; a = b; b = q; }
        let r = crng.next() * tot, kk = 'car'; for (const m of MIX) { r -= m[1]; if (r <= 0) { kk = m[0]; break; } }
        this.S(kk, a.x, a.z, { y: PLAT + 0.04, drive: { a, b, t: crng.range(10, PITCH - ROAD - 8), lane: 1, v: 0 }, tintI: crng.int(0, 7) });
      }
      // extra bus stops (the block decoration places very few): right-hand side of the travel direction, 22.5 m behind the junction box, not next to an existing stop
      const old = this.spawns.filter((q) => q.k === 'busstop'); const eb = this.edges.slice(); crng.shuffle(eb); let nb = 0; const want = Math.round(20 * dens);
      for (const [a0, b0] of eb) {
        if (nb >= want) break; let a = a0, b = b0; if (crng.chance(0.5)) { a = b0; b = a0; }
        const dx = b.x - a.x, dz = b.z - a.z, d = Math.hypot(dx, dz); if (d < 1) continue; const ux = dx / d, uz = dz / d, rx = -uz, rz = ux;
        const x = a.x + ux * 29.5 + rx * 8.5, z = a.z + uz * 29.5 + rz * 8.5; let near = false; for (const q of old) if (Math.hypot(q.x - x, q.z - z) < 24) { near = true; break; } if (near) continue;
        const h = W.heightAt(x, z); if (Math.abs(h - PLAT) > 0.5) continue;
        old.push({ x, z }); nb++; this.S('busstop', x, z, { y: PLAT + 0.17, yaw: Math.atan2(rx, rz) });
      }
    }
    // sam launchers + a few military on the edge for later
  }
  // ---- SMALL START ---- dense size-ladder ecosystem around every monster spawn (hero and rivals: at the spawn angle: wet sand ~1 m inland of the waterline at startR 0.1, 60 m out from R≥1.1).
  // Own RNG stream seeded from the seed and no unseeded S() call (yaw / tint are always passed): every other stream and layout of the generation stays what it was.
  starterShore() {
    initKinds();   // idempotent: KINDS[k].size (bounding box) is needed for the swimmers' depth
    const W = this.world, dens = this.cfg.density, rng = new RNG((this.seed * 7919 + 0x51a47e) >>> 0), sp = this.cfg.spawnAngles || [];
    const inCity = (x, z) => this.blocks.has(this.bkey(Math.round(x / PITCH), Math.round(z / PITCH))) && Math.abs(x - Math.round(x / PITCH) * PITCH) < 47 && Math.abs(z - Math.round(z / PITCH) * PITCH) < 47;
    for (const th of sp) {
      const cr0 = W.coastR(th);
      for (const [k, zone, cnt, s0, s1] of STARTER) {
        for (let i = 0, n = Math.round(cnt * dens); i < n; i++) {
          for (let tr = 0; tr < 8; tr++) {
            const ta = th + (rng.next() + rng.next() - 1) * 46 / cr0, d = W.coastR(ta) + (zone === 'sea' ? rng.range(4, 48) : zone === 'float' ? rng.range(2, 30) : zone === 'wet' ? rng.range(-8, 1.5) : rng.range(-28, -5));
            const x = Math.cos(ta) * d, z = Math.sin(ta) * d, h = W.heightAt(x, z);
            if (zone === 'sea' ? h > -0.35 : zone === 'float' ? h > -0.1 : zone === 'wet' ? (h < -0.2 || h > 0.9) : (h < 0.1 || h > 3.2)) continue;
            if (zone !== 'sea' && zone !== 'float' && (inCity(x, z) || this.nearCity(x, z, 4))) continue;
            const s = rng.range(s0, s1), o = { yaw: rng.range(0, TAU), s };
            if (TINTED[k]) o.tintI = rng.int(0, TINTED[k] - 1);
            if (zone === 'sea') { o.y = -rng.range(0.04, 0.22) * Math.min(1, s * KINDS[k].size * 2); o.swim = true; }
            else if (zone === 'float') o.y = -(FLOAT_DY[k] || 0.005) * s;
            else o.y = h;
            if (SCUTTLE[k]) o.area = { x, z, hx: 3, hz: 3 };
            this.S(k, x, z, o); break;
          }
        }
      }
    }
  }
  // ---- HOUSE ---- nothing that stands on the ground outdoors may stand in, or lean into, a building: a yard tree, bush, parked car, bin or person scattered over a lot that a house
  // covers is moved just clear of its walls (canopy radius included) within the same block, or dropped when there is no room. Runs after the whole layout (no random draws).
  clearFootprints() {
    const near = [], hit = (x, z, r) => { for (const b of this.nearBuildings(x, z, r + 0.5, near)) if (x + r > b.x0 && x - r < b.x1 && z + r > b.z0 && z - r < b.z1) return b; return null; };
    let moved = 0, dropped = 0; const keep = [];
    for (const s of this.spawns) {
      const K = KINDS[s.k]; if (s.bld || s.swim || s.walk || s.stand || !K || !K.dims || s.y > PLAT + 1.5) { keep.push(s); continue; }
      const r = 0.5 * (K.cat === 'nature' ? Math.max(K.dims[0], K.dims[2]) : Math.min(K.dims[0], K.dims[2])) * (s.s || 1) + 0.15; let b = r < 4 ? hit(s.x, s.z, r) : null; if (!b) { keep.push(s); continue; }   /* trees and bushes keep their whole crown clear; a car, a bin or a person its width */
      const bcx = Math.round(s.x / PITCH) * PITCH, bcz = Math.round(s.z / PITCH) * PITCH, lim = HALF - 2 - r; let best = null, bd = 8 + 2 * r;
      for (let pass = 0; pass < 2 && !best; pass++) for (const [nx, nz] of [[b.x0 - r - 0.1, s.z], [b.x1 + r + 0.1, s.z], [s.x, b.z0 - r - 0.1], [s.x, b.z1 + r + 0.1]]) {
        const d = Math.hypot(nx - s.x, nz - s.z); if (d >= bd || Math.abs(nx - bcx) > lim || Math.abs(nz - bcz) > lim) continue; const b2 = hit(nx, nz, r); if (b2) { if (pass === 0) continue; } else { best = [nx, nz]; bd = d; } }
      if (!best) { dropped++; continue; } s.x = best[0]; s.z = best[1]; moved++; keep.push(s);
    }
    this.spawns = keep; this.footFix = { moved, dropped };
  }
  nearCity(x, z, m) { const i = Math.round(x / PITCH), j = Math.round(z / PITCH); for (let a = -1; a <= 1; a++) for (let c = -1; c <= 1; c++) { if (!this.blocks.has(this.bkey(i + a, j + c))) continue; const bx = (i + a) * PITCH, bz = (j + c) * PITCH; if (Math.abs(x - bx) < 47 + m && Math.abs(z - bz) < 47 + m) return true; } return false; }

  computeTotals() {
    let m = 0; for (const b of this.buildings) m += b.initialCount * CELL_MASS * 1.25;
    this.buildingMass = m; this.totalMass = m; // entities added by manager
  }

  // ------------------------------------------------------------------
  // meshes
  // ------------------------------------------------------------------
  attach(group, atlas) {
    this.group = group; const a = atlas || makeAtlas(); this.atlas = a;
    this.mat = new THREE.MeshStandardMaterial({ map: a.map, emissiveMap: a.emissive, emissive: 0xffffff, emissiveIntensity: 0, roughnessMap: a.orm, metalnessMap: a.orm, roughness: 1, metalness: 1, vertexColors: true, envMapIntensity: 0.9, side: THREE.FrontSide, normalMap: a.normal || null /* ---- MODELS ---- facade relief (full-size atlases only) */ });
    this.mat.onBeforeCompile = (sh) => { /* metalness from ORM.b is scaled below via uniform */ }; facadeFx(this.mat); hotFx(this.mat);   /* ---- GFX ---- sky in the glass, window reveals, weathered walls */
    this.glassMat = new THREE.MeshStandardMaterial({ color: 0xc8dce8, vertexColors: true, transparent: true, opacity: 0.2, roughness: 0.06, metalness: 0.1, envMapIntensity: 1.4, side: THREE.DoubleSide, depthWrite: false });   // ---- HOUSE ---- the panes of glazed buildings (Survival, near the survivor: Building.glass)
    const gdt = makeDetailTexture(23, 256, 160, 22); this.groundMat = new THREE.MeshStandardMaterial({ vertexColors: true, map: gdt, bumpMap: LO ? null : gdt, bumpScale: 1.1 /* ---- GFX ---- asphalt and paving with a grain */, roughness: 0.9, metalness: 0, polygonOffset: true, polygonOffsetFactor: -2, polygonOffsetUnits: -2, envMapIntensity: 0.4 }); addGrit(this.groundMat, { amp: 0.13, relief: 0.4, key: 'city' }); streetFx(this.groundMat); meadowFx(this.groundMat); /* NATURE: the lawns */
    this.groundMesh = new THREE.Mesh(this.groundGeo, this.groundMat); this.groundMesh.receiveShadow = true; group.add(this.groundMesh);
    this.queue = []; this.queued = new Set();
    for (const b of this.buildings) { for (let s = 0; s < b.sections; s++) if (b.full[s]) this.enqueue(b, s); if (b.nShell > 0) this.enqueue(b, SHELL); }   // ---- CITY ---- upper sections of a tower start as one merged shell mesh
    this.focus = { x: 0, z: 0 };
  }
  enqueue(b, s) { const k = b.id * 100 + s; if (this.queued.has(k)) return; this.queued.add(k); this.queue.push([b, s]); }
  setGlow(g, lit) { this.mat.emissiveIntensity = g; for (const b of this.buildings) b.litChance = lit; }
  buildNow(b, s) {
    this.meshV = (this.meshV | 0) + 1; b.rev = (b.rev | 0) + 1;   /* LIGHT AND AIR: the far shadow map is out of date */
    const sh = s === SHELL, si = sh ? b.sections : s;   // ---- CITY ---- meshes[sections] is the merged shell
    const d = sh ? b.buildShell() : b.buildSection(s); const geo = b.toGeometry(d); let m = b.meshes[si];
    if (sh) b.shellDirty = false;
    if (m) { m.geometry.dispose(); }
    if (!geo) { if (m) { m.visible = false; m.geometry = new THREE.BufferGeometry(); } return; }
    if (!m) { m = new THREE.Mesh(geo, this.mat); m.userData.bld = 1; m.castShadow = this.shadowMode === 'all'; m.receiveShadow = true; if (this.cutDepth) m.customDepthMaterial = this.cutDepth; /* ---- HOUSE ---- indoor.js */ b.meshes[si] = m; this.group.add(m); } else { m.geometry = geo; m.visible = true; }
    { const gd = d.glass ? b.toGeometry(d.glass) : null; let gm = m.userData.glass; if (gm) { gm.geometry.dispose(); if (gd) gm.geometry = gd; else { m.remove(gm); m.userData.glass = null; } } else if (gd) { gm = new THREE.Mesh(gd, this.glassMat); gm.castShadow = gm.receiveShadow = false; gm.renderOrder = 1; m.add(gm); m.userData.glass = gm; } }   // ---- HOUSE ---- glass panes ride on their section mesh
  }
  setShadowMode(mode) {
    this.shadowMode = mode; const on = mode === 'all';
    for (const b of this.buildings) for (const m of b.meshes) if (m) m.castShadow = on;   // 'near' is filled in by the next updateShadowCasters()
  }
  // mobile: only building sections within 0.6 x the shadow half-extent S of the shadow focus cast shadows (15 % hysteresis). Call ~4x per second.
  updateShadowCasters(px, pz, S, k = 0.6) {
    if (this.shadowMode !== 'near') return;
    const on = k * S, off = on * 1.15;
    for (const b of this.buildings) {
      const ms = b.meshes, bx = this.shadowBox && this.shadowBox.boxed(b);   /* SPEED: boxes cast for it (shadowproxy.js) */
      for (let s = 0; s < ms.length; s++) {
        const m = ms[s]; if (!m || !m.visible) continue; if (bx) { m.castShadow = false; continue; } const bb = m.geometry.boundingBox; if (!bb) continue;
        const d = Math.max(bb.min.x - px, 0, px - bb.max.x, bb.min.z - pz, pz - bb.max.z);   // Chebyshev distance from the focus to the section box
        m.castShadow = m.castShadow ? d < off : d < on;
      }
    }
  }
  processBuildQueue(budgetMs, fx, x, z) {
    const t0 = performance.now(); this.focus.x = x; this.focus.z = z;
    // dirty sections first (rebuilds from destruction); a building whose upper sections were opened then re-merges its shell (after the sections, so there is never a hole)   ---- CITY ----
    for (const b of this.buildings) if (b.dirty.size || b.shellDirty) {
      for (const s of b.dirty) { if (!b.full[s]) b.dirtySec(s * SEC); this.buildNow(b, s); b.dirty.delete(s); if (performance.now() - t0 > budgetMs) return; }   // a section queued by external code through b.dirty.add(s) (not dirtySec) is opened here, so the shell is re-merged without it
      if (b.shellDirty) this.buildNow(b, SHELL);
      if (performance.now() - t0 > budgetMs) return;
    }
    if (this.queue.length) {
      if (!this._sorted || this._sortFrame++ % 90 === 0) { this.queue.sort((p, q) => (Math.hypot(q[0].cx - x, q[0].cz - z) - Math.hypot(p[0].cx - x, p[0].cz - z))); this._sorted = true; this._sortFrame = 1; }
      while (this.queue.length && performance.now() - t0 < budgetMs) { const [b, s] = this.queue.pop(); this.buildNow(b, s); }
    }
  }
  buildAllNow() { while (this.queue.length) { const [b, s] = this.queue.pop(); this.buildNow(b, s); } }

  // ------------------------------------------------------------------
  // queries
  // ------------------------------------------------------------------
  nearBuildings(x, z, r, out = []) {
    out.length = 0; const x0 = Math.floor((x - r) / 32), x1 = Math.floor((x + r) / 32), z0 = Math.floor((z - r) / 32), z1 = Math.floor((z + r) / 32);
    const seen = this._seen || (this._seen = new Set()); seen.clear();
    for (let gx = x0; gx <= x1; gx++) for (let gz = z0; gz <= z1; gz++) { const a = this.bgrid.get(this.bkey(gx, gz)); if (!a) continue; for (const b of a) if (!seen.has(b) && b.count > 0) { seen.add(b); if (x + r > b.x0 && x - r < b.x1 && z + r > b.z0 && z - r < b.z1) out.push(b); } }
    return out;
  }
  surfaceAt(x, z, feetY, step) {
    let best = -Infinity; const a = this.bgrid.get(this.bkey(Math.floor(x / 32), Math.floor(z / 32))); if (!a) return best;
    for (const b of a) { if (b.count <= 0) continue; const h = b.surfaceAt(x, z, feetY, step); if (h > best) best = h; }
    return best;
  }
  collide(p, r, y0, y1) {
    let pushed = false; const list = this.nearBuildings(p.x, p.z, r + 1, this._tmp || (this._tmp = []));
    for (const b of list) pushed = b.collide(p, r, y0, y1) || pushed; return pushed;
  }
  // ---- HOUSE ---- exact line of sight (Building.rayBlocked): true when a wall, floor, roof or tall furniture of any building stands between the two points
  rayBlocked(ax, ay, az, bx, by, bz) {
    const g0x = Math.floor(Math.min(ax, bx) / 32), g1x = Math.floor(Math.max(ax, bx) / 32), g0z = Math.floor(Math.min(az, bz) / 32), g1z = Math.floor(Math.max(az, bz) / 32), seen = this._rbSeen || (this._rbSeen = new Set()); seen.clear();
    for (let gx = g0x; gx <= g1x; gx++) for (let gz = g0z; gz <= g1z; gz++) { const a = this.bgrid.get(this.bkey(gx, gz)); if (!a) continue; for (const b of a) { if (seen.has(b) || b.count <= 0) continue; seen.add(b); if (b.rayBlocked(ax, ay, az, bx, by, bz)) return true; } }
    return false;
  }
  // ---- HOUSE ---- the camera arm's test: what indoor.js has cut away from the survivor's building is not drawn, so it does not push the camera in
  camSolidAt(x, y, z) { const a = this.bgrid.get(this.bkey(Math.floor(x / 32), Math.floor(z / 32))); if (!a) return false; const cb = this.cutB, q = this.cutBox; for (const b of a) { if (b.count <= 0) continue; if (b === cb && q && y > this.cutY - 0.7 && x > q.x && x < q.z && z > q.y && z < q.w) continue; if (b.solidAt(x, y, z)) return true; } return false; }
  solidAt(x, y, z) { const a = this.bgrid.get(this.bkey(Math.floor(x / 32), Math.floor(z / 32))); if (!a) return false; for (const b of a) if (b.count > 0 && b.solidAt(x, y, z)) return true; return false; }
}
