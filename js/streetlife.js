// ---- CITY LIFE ---- what fills the streets (desktop levels only):
//   dressStreets(city)   part of the city's generation: cafe tables and boards before the shops, bikes, signs, meters, planters, road works, scaffolds, litter, and a good deal more people: pairs, people
//                        who talk, sit, wait. Own random stream, so the layout of everything that was there before does not move. The weight of all people outdoors together stays what it was: the same
//                        food, shared among more of them (mk on a spawn); the street things weigh next to nothing (kindsStreet.js).
//   StreetLife           one per Entities: the soft dark under things that stand on the ground, grass on the lawns near the hero, pigeons, steam from the manholes. All instanced, no allocation in play.
import { placeCity } from './places.js';
import * as THREE from 'three';
import { RNG, TAU, hash3 } from './util.js';
import { LO, fxc, frondFx, PROP_FX } from './model_fx.js';
import { PLAT } from './world.js';
import { KINDS, Model } from './kinds.js';
import { WALL_T, CELL } from './building.js';
import { PROP_ORDER } from './shadowproxy.js';
import { WX } from './wx.js';

const H = 33, Y0 = PLAT + 0.2, YS = PLAT + 0.17, YR = PLAT + 0.04;

// ------------------------------------------------------------------ the dressing
export function dressStreets(C) {
  if (LO) return; try { placeCity(C); } catch (e) { console.error('places', e); } const rng = new RNG((C.seed * 6151 + 977) >>> 0), dens = C.cfg.density, rich = C.cfg.rich ? 1.7 : 1, grid = new Map(), K = (x, z) => ((Math.floor(x / 4) + 5000) * 20000) + Math.floor(z / 4) + 5000;
  const put = (x, z, r) => { const k = K(x, z); let a = grid.get(k); if (!a) grid.set(k, (a = [])); a.push(x, z, r); };
  for (const s of C.spawns) { const k = KINDS[s.k]; if (!k || s.bld || s.swim || s.boat || s.drive || s.walk || (s.area && !s.parked)) continue; put(s.x, s.z, Math.min(2.4, (k.size || 1) * 0.42 * (s.s || 1))); }
  const free = (x, z, r) => { for (let i = -1; i <= 1; i++) for (let j = -1; j <= 1; j++) { const a = grid.get(K(x + i * 4, z + j * 4)); if (a) for (let q = 0; q < a.length; q += 3) if (Math.hypot(a[q] - x, a[q + 1] - z) < a[q + 2] + r) return false; } return true; };
  const inB = (x, z, r) => { for (const b of C.nearBuildings(x, z, r + 0.2, near)) if (x + r > b.x0 && x - r < b.x1 && z + r > b.z0 && z - r < b.z1) return true; return false; }, near = [];
  const add = (k, x, z, yaw, r, y, o) => { if (!free(x, z, r) || inB(x, z, r * 0.8)) return false; put(x, z, r); C.S(k, x, z, { y: y ?? Y0, yaw, s: 1, tintI: rng.int(0, 15), ...o }); return true; };
  const outside = C.spawns.filter((s) => s.k.startsWith('person') && !s.mk /* the players of the match weigh next to nothing already (places.js) */), n0 = outside.length, folk = []; const PK = ['person0', 'person1', 'person2', 'person3', 'person4', 'person5', 'personB0', 'personB1', 'personB2', 'personB3', 'personB4', 'personB5'], who = () => { let i = rng.int(0, 11); if (i === 4 && rng.chance(0.7)) i = 6; if (i === 3 && rng.chance(0.5)) i = 9; return PK[i]; };
  const person = (x, z, o) => { const s = { k: who(), x, y: Y0, z, yaw: rng.range(0, TAU), tintI: rng.int(0, 15), s: rng.range(0.94, 1.05), ...o }; C.spawns.push(s); folk.push(s); };
  const stand = (x, z, yaw, sit = 0, oy = 0) => person(x, z, { yaw, area: { x, z, hx: 9, hz: 9 }, stand: { x, z, yaw, sit, oy } });
  const outN = [[0, -1], [1, 0], [0, 1], [-1, 0]];
  C.vents = []; C.flocks = [];

  /* the fronts of the shops */
  for (const b of C.buildings) {
    const f = b.front, B = b.block; if (!B || b.style === 'warehouse' || b.style === 'industrial' || b.style === 'house' || b.style === 'stand') continue; const [ox, oz] = outN[f], ax = f === 0 || f === 2, n = ax ? b.nx : b.nz, px = ax ? 1 : 0, pz = ax ? 0 : 1;
    const wall = ax ? (f === 2 ? b.z1 : b.z0) : (f === 1 ? b.x1 : b.x0), room = B.sp ? 0 : (ax ? HB(oz, wall - B.cz) : HB(ox, wall - B.cx)); if (room < 1.1) continue; const deep = Math.min(room, 5);
    const at = (i, d) => { const u = (i + 0.5) * CELL; return ax ? [b.x0 + u, wall + oz * d] : [wall + ox * d, b.z0 + u]; }, yaw = Math.atan2(ox, oz), code = (i) => (ax ? b.wz[b.wzi(i, 0, f === 2 ? b.nz : 0)] : b.wx[b.wxi(f === 1 ? b.nx : 0, 0, i)]) & 127;
    const theme = rng.next(), dn = Math.min(1, dens);
    for (let i = 0; i < n; i++) { if (code(i) !== WALL_T.SHOP) continue; const r = rng.next(); let q;
      if (theme < 0.45 && deep > 1.9 && r < 0.62 * dn) { q = at(i, 1.9 + rng.range(0, Math.max(0, deep - 2.6))); const y = rng.range(0, TAU), p = rng.chance(0.55); if (add(p ? 'cafeP' : 'cafeS', q[0], q[1], y, 1.2)) for (const [cx, cz, cy] of [[0.62, 0.05, -1.37], [-0.6, -0.12, 1.82]]) if (rng.chance(0.62)) { const c = Math.cos(y), s = Math.sin(y); stand(q[0] + cx * c + cz * s, q[1] - cx * s + cz * c, y + cy, 1, -0.37); } }
      else if (theme < 0.68 && r < 0.3 * dn) { q = at(i, 0.62); add('fruit', q[0], q[1], yaw, 1.0); }
      else if (r > 0.86) { q = at(i, 0.45); if (rng.chance(0.5)) add('bags', q[0], q[1], rng.range(0, TAU), 0.5); else add('bicycle', q[0], q[1], yaw + Math.PI, 0.7); }
      if (rng.chance(0.24 * dn)) { q = at(i, 1.75); add('aboard', q[0] + px * 1.1, q[1] + pz * 1.1, yaw + rng.range(-0.3, 0.3) + (rng.chance(0.3) ? Math.PI / 2 : 0), 0.45); }
      if (rng.chance(0.16 * dn)) { q = at(i, 1.4); const a = rng.range(0, TAU), m = rng.chance(0.4) ? 3 : 2; if (free(q[0], q[1], 0.8)) { put(q[0], q[1], 0.8); for (let k = 0; k < m; k++) { const t = a + k * TAU / m; stand(q[0] + Math.cos(t) * 0.52, q[1] + Math.sin(t) * 0.52, Math.atan2(-Math.cos(t), -Math.sin(t))); } } }
    }
    /* a scaffold in front of some older houses: it belongs to the building and goes with the wall it stands at */
    if ((b.facade === 'brick' || b.facade === 'stone' || b.facade === 'concrete') && b.ny >= 3 && b.ny < 12 && rng.chance(0.13 * dens)) { const i0 = rng.int(0, Math.max(0, n - 3)), w = rng.int(2, Math.min(4, n)); for (let i = i0; i < Math.min(n, i0 + w); i++) { const q = at(i, 0.02), c = ax ? [i, 0, f === 2 ? b.nz - 1 : 0] : [f === 1 ? b.nx - 1 : 0, 0, i]; if (!b.has(c[0], 0, c[2])) continue; C.spawns.push({ k: 'scaffold', x: q[0], y: Y0, z: q[1], yaw, s: 1, bld: b, cell: c }); put(q[0], q[1], 1.6); } }
  }
  /* the pavements: along the kerb of every block */
  const E = H - 0.75;
  for (const b of C.blocks.values()) { if (b.sp && b.sp.blocks.length > 1) continue; const busy = (1 - 0.65 * b.z) * (b.kind === 'houses' ? 0.45 : b.kind === 'factory' || b.kind === 'industrial' || b.kind === 'harbour' ? 0.3 : 1) * Math.min(1.2, dens);
    for (let sd = 0; sd < 4; sd++) { const [ox, oz] = outN[sd], ty = Math.atan2(ox, oz), P = (t, d) => (ox ? [b.cx + ox * d, b.cz + t] : [b.cx + t, b.cz + oz * d]);
      for (let t = -29; t < 29; t += 5.2) { const u = t + rng.range(-1, 1), r = rng.next(); if (r > 0.46 * busy + 0.12) continue; const k = rng.next(); let q = P(u, E);
        if (k < 0.2) add('roadsign', q[0], q[1], ty + (rng.chance(0.5) ? Math.PI / 2 : -Math.PI / 2), 0.4, YS); else if (k < 0.38) add('meter', q[0], q[1], ty, 0.3, YS); else if (k < 0.5) add('bikerack', q[0] - ox * 0.55, q[1] - oz * 0.55, ty + Math.PI / 2, 1.2, YS); else if (k < 0.6) add('planter', q[0], q[1], ty, 0.9, YS); else if (k < 0.68) add('cabinet2', q[0], q[1], ty + Math.PI, 0.6, YS); else if (k < 0.75) add('newsrack', q[0], q[1], ty + Math.PI, 0.8, YS); else if (k < 0.8 && b.z < 0.6) add('adcolumn', q[0] - ox * 0.5, q[1] - oz * 0.5, rng.range(0, TAU), 1.0, YS); else if (k < 0.93) add('bags', q[0], q[1], rng.range(0, TAU), 0.55, YS); else add('bicycle', q[0], q[1], ty + Math.PI / 2, 0.7, YS); }
      if (rng.chance(0.08 * busy)) { const u = rng.range(-22, 22), q = P(u, H + 2.4); add('works', q[0], q[1], ox ? Math.PI / 2 : 0, 3.1, YR); }
      for (let k = 0; k < 2; k++) if (rng.chance(0.6 * busy + 0.1)) { const q = P(rng.range(-30, 30), H + rng.range(0.25, 0.7)); C.S(rng.chance(0.4) ? 'leafpile' : 'litter', q[0], q[1], { y: YR, yaw: ox ? Math.PI / 2 : 0, s: rng.range(0.8, 1.3), tintI: 0 }); }
      if (rng.chance(0.5)) { const q = P(rng.range(-26, 26), H + rng.range(4.6, 6.4)); C.S('manhole', q[0], q[1], { y: YR, yaw: rng.range(0, TAU), s: 1, tintI: 0 }); if (rng.chance(0.3)) C.vents.push(q[0], q[1]); }
      if (rng.chance(0.3 * busy)) { const u = rng.range(-24, 24), q = P(u, H - rng.range(2, 3.4)); C.S('litter', q[0], q[1], { y: Y0, yaw: rng.range(0, TAU), s: rng.range(0.7, 1.1), tintI: 0 }); }
    }
    /* walkers: singles, pairs that keep step, all to one side or the other of the pavement's middle */
    const edge = H - 1.5, nw = Math.round((b.kind === 'park' || b.kind === 'plaza' ? 5 : 8.5) * busy * rich * rng.range(0.7, 1.3));
    for (let k = 0; k < nw;) { const s = rng.range(0, 8 * edge), dir = rng.sign(), v = rng.range(1.05, 1.6), m = rng.chance(0.36) ? 2 : 1, side = rng.range(-0.8, 0.8); for (let j = 0; j < m; j++) { const p = C.loopPos(b, s, edge); person(p.x, p.z, { walk: { b, s: s + j * 0.1, dir, edge, lat: m > 1 ? side * 0.5 + (j - 0.5) * 0.72 : side, v, g: m > 1 } }); } k += m; }
    if (b.kind === 'plaza' || b.kind === 'park' || b.kind === 'landmark') C.flocks.push([b.cx + rng.range(-16, 16), b.cz + rng.range(-16, 16), rng.int(6, 11)]); else if (rng.chance(0.35)) { const q = [b.cx + rng.sign() * (H - 1.6), b.cz + rng.range(-24, 24)]; C.flocks.push([q[0], q[1], rng.int(3, 7)]); }
  }
  /* somebody on every fourth bench */
  for (const s of C.spawns.slice()) if (s.k === 'bench' && rng.chance(0.3 * Math.min(1.4, dens))) { const c = Math.cos(s.yaw), q = Math.sin(s.yaw); for (const u of rng.chance(0.4) ? [-0.45, 0.4] : [rng.range(-0.5, 0.5)]) { stand(s.x + u * c + 0.02 * q, s.z - u * q + 0.02 * c, s.yaw, 1, -0.32); folk[folk.length - 1].y = s.y; } }
  { const w = (L) => L.reduce((q, p) => q + (p.s || 1) ** 3, 0), m0 = w(outside), mk = m0 / Math.max(1, m0 + w(folk)); for (const s of outside) s.mk = mk; for (const s of folk) s.mk = mk; C.folk = { before: n0, added: folk.length, mk }; }   /* the same weight of people, shared among more of them */
}
/** metres between a wall and the inner edge of the pavement's walking line */
const HB = (sg, rel) => H - 1.9 - sg * rel;

/** is there grass at (x, z)? 0 no, 1 a lawn of the city */
function lawnAt(C, x, z) {
  for (const g of C.supers || []) if (x > g.ix0 && x < g.ix1 && z > g.iz0 && z < g.iz1) { if (g.kind !== 'lakepark') return 0; const L = g.lake; return Math.abs(x - g.mx) < 3.1 || Math.abs(z - g.mz) < 3.1 || (L && ((x - L[0]) / (L[2] + 3.4)) ** 2 + ((z - L[1]) / (L[3] + 3.4)) ** 2 < 1) ? 0 : 1; }
  const b = C.blocks.get(C.bkey(Math.round(x / 80), Math.round(z / 80))); if (!b) return 0; const X = x - b.cx, Z = z - b.cz; if (Math.abs(X) > 29.9 || Math.abs(Z) > 29.9) return 0;
  if (b.kind === 'park') return Math.abs(X) < 2.1 || Math.abs(Z) < 2.1 ? 0 : 1; if (b.kind !== 'houses' && b.kind !== 'apartments') return 0;
  if (b.paved) for (const p of b.paved) if (x > p[0] && x < p[2] && z > p[1] && z < p[3]) return 0; for (const q of C.nearBuildings(x, z, 0.1, _nb)) if (x > q.x0 - 0.05 && x < q.x1 + 0.05 && z > q.z0 - 0.05 && z < q.z1 + 0.05) return 0; return 1;
}
/** height of the open meadow at (x, z), or -1: outside the blocks and their streets, above the beach, not on rock */
function meadowAt(C, x, z) { const i = Math.round(x / 80), j = Math.round(z / 80); for (let a = -1; a <= 1; a++) for (let c = -1; c <= 1; c++) { const b = C.blocks.get(C.bkey(i + a, j + c)); if (b && Math.abs(x - b.cx) < 48 && Math.abs(z - b.cz) < 48) return -1; } const W = C.world, h = W.heightAt(x, z); if (h < 2.5 || h > 36) return -1; const u = W.heightAt(x + 1.5, z) - h, v = W.heightAt(x, z + 1.5) - h; return u * u + v * v > 0.7 ? -1 : h; }
const _nb = [], _m = new THREE.Matrix4(), _q = new THREE.Quaternion(), _e = new THREE.Euler(), _p = new THREE.Vector3(), _s = new THREE.Vector3(), _c = new THREE.Color();

// ------------------------------------------------------------------ near the hero
const GN = 56, GC = 0.44, BLOBS = 420, BIRDS = 110;
/** soft dark under a thing: [half length along the model's x, half width along z, strength]; by kind */
const BLOB = {}; { const set = (ks, v) => { for (const k of ks.split(' ')) BLOB[k] = v; }; set('car carH taxi police carS pickup jeep', [2.35, 1.12, 0.8]); set('van ambulance', [2.9, 1.2, 0.8]); set('bus', [6.1, 1.5, 0.85]); set('truck', [5.1, 1.5, 0.85]); set('firetruck', [4.6, 1.5, 0.85]); set('bench', [1.05, 0.42, 0.55]); set('bin hydrant mailbox meter', [0.42, 0.42, 0.55]); set('kiosk', [2.0, 1.6, 0.6]); set('tree oak', [0.9, 0.9, 0.55]); set('treeS pine palm lamp trafficlight roadsign', [0.4, 0.4, 0.5]); set('planter cabinet2 newsrack fruit', [1.05, 0.6, 0.55]); set('bags cafeS cafeP', [0.8, 0.8, 0.4]); set('bikerack', [0.95, 1.2, 0.35]); set('adcolumn', [1.05, 1.05, 0.6]); set('dumpster', [1.5, 1.0, 0.65]); set('crate barrel', [0.8, 0.8, 0.55]); for (let i = 0; i < 6; i++) set(`person${i} personB${i}`, [0.36, 0.36, 0.5]); set('dog', [0.25, 0.4, 0.4]); }

export class StreetLife {
  constructor(ents, world, city) {
    this.E = ents; this.city = city; this.on = !LO && !!(city && city.flocks) && !(world && world.isles); this.nb = 0; this.t = 0; this.stats = { blobs: 0, grass: 0, birds: 0 }; if (!this.on) return;
    for (const k in BLOB) if (KINDS[k]) KINDS[k].blob = BLOB[k];
    const g = ents.group, S = 64, d = new Uint8Array(S * S * 4); for (let y = 0; y < S; y++) for (let x = 0; x < S; x++) { const u = Math.abs((x + 0.5) / S * 2 - 1), v = Math.abs((y + 0.5) / S * 2 - 1), q = Math.pow(Math.pow(u, 3) + Math.pow(v, 3), 1 / 3), t = Math.max(0, Math.min(1, (1 - q) / 0.5)); d[(y * S + x) * 4 + 3] = 255 * t * t * (3 - 2 * t); }
    this.tex = new THREE.DataTexture(d, S, S, THREE.RGBAFormat); this.tex.magFilter = this.tex.minFilter = THREE.LinearFilter; this.tex.needsUpdate = true;
    this.bmat = new THREE.MeshBasicMaterial({ color: 0x05070a, map: this.tex, transparent: true, opacity: 0.62, depthWrite: false, polygonOffset: true, polygonOffsetFactor: -4, polygonOffsetUnits: -4 }); this.bgeo = new THREE.PlaneGeometry(2, 2).rotateX(-Math.PI / 2);
    this.blobs = new THREE.InstancedMesh(this.bgeo, this.bmat, BLOBS); this.blobs.frustumCulled = false; this.blobs.count = 0; this.blobs.renderOrder = 1; this.blobs.instanceMatrix.setUsage(THREE.DynamicDrawUsage); g.add(this.blobs);
    /* grass: one tuft of six blades of one triangle, two sided; the plant wind moves it (surf 7) */
    { const m = new Model(); for (let i = 0; i < 6; i++) { const a = i * 2.4, r = 0.05 + (i % 3) * 0.07, x = Math.cos(a) * r, z = Math.sin(a) * r, h = 0.15 + (i * 7 % 5) * 0.022, b = a + 0.9, w = 0.015, c = Math.cos(b) * w, s = Math.sin(b) * w, A = [x - c, 0, z - s], B = [x + c, 0, z + s], T = [x + Math.cos(a) * h * 0.4, h, z + Math.sin(a) * h * 0.4], n0 = m.n.length, c0 = m.c.length;
        for (const F of [[A, B, T], [B, A, T]]) m.tri(F[0], F[1], F[2], 0x55663a, { fx: frondFx(0.3, 0.2) }); for (let q = 0; q < 6; q++) for (let e = 0; e < 3; e++) m.c[c0 + q * 3 + e] *= q % 3 === 2 ? 1.75 : 0.62; for (let j = n0; j < m.n.length; j += 3) { m.n[j] = 0; m.n[j + 1] = 1; m.n[j + 2] = 0; } } this.ggeo = m.geometry(); }
    this.grass = new THREE.InstancedMesh(this.ggeo, ents.propMat, GN * GN); this.grass.frustumCulled = false; this.grass.visible = false; this.grass.receiveShadow = true; this.grass.castShadow = false; this.grass.renderOrder = PROP_ORDER; this.grass.setColorAt(0, _c.set(0xffffff)); this.gi = new Int32Array(GN * GN * 2).fill(1 << 30); this.gm = new Float32Array(GN * GN * 16); this.gc = new Float32Array(GN * GN * 3); this.gx = this.gz = 1 << 29; this.grass.count = 0; g.add(this.grass); this.gk = 0; this.gy = this.gyDone = 0;
    /* pigeons: forward +x, so that the swing about the model's x axis beats the wings */
    const bird = (fly) => { const m = new Model(), C = 0xffffff, T = fxc(1, 0), N0 = fxc(0, 0); m.sph(0.075, 0, fly ? 0 : 0.13, 0, C, { sx: 1.75, sy: 0.85, sz: 0.82, rz: fly ? 0 : 0.25, fx: T }, 7); m.sph(0.036, fly ? 0.14 : 0.11, fly ? 0.03 : 0.235, 0, 0x6a7a80, { fx: N0 }, 6); m.cone(0.012, 0.04, fly ? 0.185 : 0.155, fly ? 0.025 : 0.23, 0, 0x3a3432, 4, { rz: -Math.PI / 2, fx: N0 }); m.box(0.12, 0.012, 0.07, -0.16, fly ? 0 : 0.1, 0, 0x4a4e54, { rz: fly ? 0 : 0.25, fx: N0 }); if (!fly) { limb2(m, 0.05, 0.1); for (const s of [-1, 1]) { m.box(0.006, 0.07, 0.006, 0.01, 0.035, s * 0.025, 0xb0584a, { fx: N0 }); m.sph(0.06, -0.02, 0.145, s * 0.052, 0xb8bcc0, { sx: 1.7, sy: 0.7, sz: 0.3, rz: 0.22, fx: T }, 6); } } else for (const s of [-1, 1]) { const F = fxc(1, 0, s * 0.95, 0.03, s * 0.04), a = [0.07, 0.03, s * 0.04], b = [-0.06, 0.03, s * 0.04], c = [-0.09, 0.035, s * 0.33], d = [0.02, 0.035, s * 0.3]; m.quad(a, b, c, d, 0xc8ccd0, { fx: F }); m.quad(d, c, b, a, 0x9aa0a6, { fx: F }); } return m.geometry(); };
    const limb2 = (m, r, y) => m.cyl(r * 0.6, r * 0.8, 0.1, 0.09, y + 0.09, 0, 0x5a7068, 6, { rz: -0.35, open: true, fx: fxc(0, 0) });
    this.birdG = [bird(false), bird(true)]; this.birdM = this.birdG.map((q) => { const b = new THREE.InstancedMesh(q, ents.propMat, BIRDS); b.frustumCulled = false; b.count = 0; b.setColorAt(0, _c.set(0xffffff)); b.renderOrder = PROP_ORDER; b.receiveShadow = true; g.add(b); return b; }); this.birds = []; this.flock = new Set(); this.ventT = 0; this.stT = 0;
  }
  dispose() { if (!this.on) return; const g = this.E.group; for (const m of [this.blobs, this.grass, ...this.birdM]) { g.remove(m); m.dispose(); } this.bgeo.dispose(); this.bmat.dispose(); this.tex.dispose(); this.ggeo.dispose(); for (const q of this.birdG) q.dispose(); this.on = false; }

  // ---- pigeons and steam: one step
  update(dt, ctx) {
    if (!this.on || !(dt > 0)) return; this.t += dt; const g = ctx.game, P = g && g.player; if (!P) return; const C = this.city, R = P.R, B = this.birds;
    if (R < 14) {
      const F = C.flocks; for (let i = 0; i < F.length; i++) { const f = F[i], d = Math.hypot(f[0] - P.x, f[1] - P.z); if (d < 85 && !this.flock.has(i) && B.length + f[2] <= BIRDS) { this.flock.add(i); for (let k = 0; k < f[2]; k++) { const h = hash3(i, k, 3), q = hash3(i, k, 7), y = C.groundY(f[0], f[1]); B.push({ f: i, x: f[0] + (h - 0.5) * 5, y, z: f[1] + (q - 0.5) * 5, y0: y, a: h * 6.28, s: 0.95 + 0.2 * q, st: 0, t: q * 3, vx: 0, vy: 0, vz: 0, c: h < 0.6 ? 0x8a9298 : h < 0.8 ? 0x5a5e64 : 0xd0ccc4 }); } } else if (d > 130 && this.flock.has(i)) { this.flock.delete(i); for (let j = B.length - 1; j >= 0; j--) if (B[j].f === i) { B[j] = B[B.length - 1]; B.pop(); } } }
    }
    const mons = ctx.monsters; for (let i = 0; i < B.length; i++) { const b = B[i]; b.t -= dt;
      if (!b.st) { let scare = null; for (const m of mons) { const r = 3.2 + 3.4 * m.R; if (m.alive && Math.abs(m.x - b.x) < r && Math.abs(m.z - b.z) < r) { scare = m; break; } } if (scare) { b.st = 1; const dx = b.x - scare.x, dz = b.z - scare.z, d = Math.hypot(dx, dz) || 1, j = (hash3(i, b.f, 11) - 0.5) * 1.5, c = Math.cos(j), s = Math.sin(j); b.vx = (dx * c - dz * s) / d * 7; b.vz = (dx * s + dz * c) / d * 7; b.vy = 3.4 + 2 * hash3(i, 5, b.f); b.t = 0; continue; }
        if (b.t <= 0) { b.t = 0.6 + 2.2 * Math.random(); b.w = Math.random() < 0.5 ? 1 : 0; b.a += (Math.random() - 0.5) * 2.4; } if (b.w) { b.x += Math.cos(b.a) * 0.35 * dt; b.z -= Math.sin(b.a) * 0.35 * dt; } }
      else { b.vy += ((b.y > b.y0 + 16 ? -0.3 : 2.2) - b.vy) * dt * 0.8; const k = 1 + dt * 0.12; if (b.y < b.y0 + 18) { b.vx *= k; b.vz *= k; } const t = 0.5 * dt, vx = b.vx * Math.cos(t) - b.vz * Math.sin(t); b.vz = b.vx * Math.sin(t) + b.vz * Math.cos(t); b.vx = vx; b.x += b.vx * dt; b.y += b.vy * dt; b.z += b.vz * dt; b.a = Math.atan2(-b.vz, b.vx); } }
    /* breath from the manholes when it is cold or dark, or the street is wet */
    if (R < 9 && C.vents.length && this.E.fx && (PROP_FX.night.value > 0.3 || WX.rain > 0.1)) { this.ventT -= dt; if (this.ventT <= 0) { this.ventT = 0.16; let bx = 0, bz = 0, bd = 4200; this.vi = (this.vi | 0) + 1; for (let i = 0; i < C.vents.length; i += 2) { const d = (C.vents[i] - P.x) ** 2 + (C.vents[i + 1] - P.z) ** 2; if (d < bd && (((i >> 1) + this.vi) & 1 || d < 900)) { bd = d; bx = C.vents[i]; bz = C.vents[i + 1]; } } if (bd < 4200) this.E.fx.smoke(bx, YR + 0.1, bz, 0.55, 1, 0xb8bcc0); } }
  }
  // ---- called by Entities.cull: begin, one call per near visible thing, end
  begin() { this.nb = 0; this.arr = this.blobs.instanceMatrix.array; }
  /** e: the entity, B: k.blob. The dark lies on the ground under it, turned with it */
  blob(e, B) {
    if (this.nb >= BLOBS || e.phys || e.top || e.abs || e.wreck && Math.abs(e.pitch) > 2 || e.oy > 0.6 || e.indoor) return; const y = e.yaw + (e.k.yawOff || 0), c = Math.cos(y) * e.s, s = Math.sin(y) * e.s, o = this.nb++ * 16, a = this.arr, l = B[0], w = B[1];
    a[o] = c * l; a[o + 1] = 0; a[o + 2] = -s * l; a[o + 3] = 0; a[o + 4] = 0; a[o + 5] = 1; a[o + 6] = 0; a[o + 7] = 0; a[o + 8] = s * w; a[o + 9] = 0; a[o + 10] = c * w; a[o + 11] = 0; a[o + 12] = e.x; a[o + 13] = e.y + 0.012; a[o + 14] = e.z; a[o + 15] = 1;
  }
  end(cam) {
    const M = this.blobs, n = this.nb; M.count = n; M.visible = n > 0; if (n) { const im = M.instanceMatrix; im.clearUpdateRanges(); im.addUpdateRange(0, n * 16); im.needsUpdate = true; } this.stats.blobs = n;
    /* birds */
    let n0 = 0, n1 = 0; for (const b of this.birds) { const f = b.st ? 1 : 0, D = this.birdM[f], i = f ? n1++ : n0++; _e.set(0, b.a, f ? 0.15 : b.w ? 0 : b.t % 0.9 < 0.4 ? -0.7 : 0); _q.setFromEuler(_e); _m.compose(_p.set(b.x, b.y, b.z), _q, _s.setScalar(b.s)); D.setMatrixAt(i, _m); D.setColorAt(i, _c.set(b.c)); }
    for (let f = 0; f < 2; f++) { const D = this.birdM[f], q = f ? n1 : n0; D.count = q; D.visible = q > 0; if (q) { D.instanceMatrix.needsUpdate = true; D.instanceColor.needsUpdate = true; } } this.stats.birds = n0 + n1;
    /* grass */
    const G = this.E.game, P = G && G.player, W = this.grass; if (!P) return; const want = P.R < 5 && !(G.lvlState && G.lvlState.surf === 0) ? 1 : 0; if (!want) { W.visible = false; return; }
    const cp = cam.position, dx = P.x - cp.x, dz = P.z - cp.z, d = Math.hypot(dx, dz) || 1, look = Math.min(9, 4 + d * 0.4), fx = cp.x + dx / d * look, fz = cp.z + dz / d * look, ix = Math.floor(fx / GC), iz = Math.floor(fz / GC);
    if (ix !== this.gx || iz !== this.gz) { this.gx = ix; this.gz = iz; this.todo = GN; this.row = 0; }
    if (this.todo > 0) { const A = this.gm, HN = GN >> 1; let ch = false; const t0 = performance.now();
      while (this.todo > 0) { const j = iz - HN + this.row, mj = ((j % GN) + GN) % GN; for (let i = ix - HN; i < ix + HN; i++) { const mi = ((i % GN) + GN) % GN, k = mj * GN + mi; if (this.gi[k * 2] === i && this.gi[k * 2 + 1] === j) continue; this.gi[k * 2] = i; this.gi[k * 2 + 1] = j; const h1 = hash3(i, j, 1), h2 = hash3(i, j, 2), h3 = hash3(i, j, 5), x = (i + h1) * GC, z = (j + h2) * GC, o = k * 16; const lawn = lawnAt(this.city, x, z), my = lawn ? -1 : meadowAt(this.city, x, z), s = lawn ? 0.65 + 0.75 * h3 : my > 0 ? 0.8 + 1.1 * h3 * h3 : 0; const a = h1 * 6.28, c = Math.cos(a) * s * 1.25, q = Math.sin(a) * s * 1.25; A[o] = c; A[o + 1] = 0; A[o + 2] = -q; A[o + 3] = 0; A[o + 4] = 0; A[o + 5] = s; A[o + 6] = 0; A[o + 7] = 0; A[o + 8] = q; A[o + 9] = 0; A[o + 10] = c; A[o + 11] = 0; A[o + 12] = x; A[o + 13] = my > 0 ? my - 0.03 : Y0 - 0.012; A[o + 14] = z; A[o + 15] = 1; const t = 0.72 + 0.4 * h3, u = 0.92 + 0.22 * h2, CA = this.gc; CA[k * 3] = t * u * (my > 0 ? 1.12 : 1); CA[k * 3 + 1] = t * (my > 0 ? 1.3 : 1); CA[k * 3 + 2] = t * 0.85; ch = true; }
        this.row++; this.todo--; if (this.todo > 0 && performance.now() - t0 > 1.2) break; }
      if (ch) { const DM = W.instanceMatrix.array, DC = W.instanceColor.array; let n = 0; for (let k = 0; k < GN * GN; k++) { if (!(A[k * 16 + 5] > 0)) continue; const o = n * 16, q = k * 16; for (let e = 0; e < 16; e++) DM[o + e] = A[q + e]; DC[n * 3] = this.gc[k * 3]; DC[n * 3 + 1] = this.gc[k * 3 + 1]; DC[n * 3 + 2] = this.gc[k * 3 + 2]; n++; }   /* only the tufts that stand on a lawn are drawn */
        W.count = this.stats.grass = n; if (n) { const im = W.instanceMatrix, ic = W.instanceColor; im.clearUpdateRanges(); im.addUpdateRange(0, n * 16); im.needsUpdate = true; ic.clearUpdateRanges(); ic.addUpdateRange(0, n * 3); ic.needsUpdate = true; } } }
    W.visible = this.stats.grass > 0;
  }
}
