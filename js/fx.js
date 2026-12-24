import * as THREE from 'three';
import { PuffDraw, DU } from './smoke_draw.js';   /* the look of every puff and flame */
import { WX as WEATHER } from './wx.js';
import { lightPulse } from './locallight.js';
import { clamp, lerp, TAU, UNIT } from './util.js';
import { PLAT, SEA } from './world.js';
import { EnvFX } from './envfx.js';
import { Marks } from './fx_marks.js';
import { shardGeometry, shardMaterial, SHARD } from './shards.js';   /* ---- BREAK ---- */
import { Breakup } from './breakup.js';
import { Rays } from './beam.js';   /* BEAM: the heat ray and the atomic breath */

const _ringC = new THREE.Color(), _ringL = new THREE.Color();
/* kinds of particle (gd[i * 3 + 1]): small and simple; a puff of smoke, dust or steam; a tongue of flame; a ball of fire that cools to smoke; light in the air (a flash, a halo) */
const K_SMALL = 0, K_PUFF = 1, K_FLAME = 2, K_FIRE = 3, K_GLOW = 4;

class Pool {
  constructor(cap) {
    this.cap = cap; this.n = 0; this.head = 0; const F = (k) => new Float32Array(cap * k);
    this.pos = F(3); this.col = F(4); this.size = F(1); this.vel = F(3); this.life = F(1); this.max = F(1); this.g = F(1); this.drag = F(1); this.s0 = F(1); this.s1 = F(1); this.c0 = F(4); this.c1 = F(4);
    this.gd = F(3);   /* ground height, kind, random */ this.ang = F(1); this.spin = F(1); this.shade = F(1); this.heat = F(1); this.h0 = F(1); this.hk = F(1); this.glow = F(1); this.g0 = F(1); this.hug = new Uint8Array(cap);
    for (let i = 0; i < cap; i++) this.pos[i * 3 + 1] = -9999;
  }
  spawn(x, y, z, vx, vy, vz, life, s0, s1, c0, c1, g, drag) {
    const i = this.head; this.head = (this.head + 1) % this.cap;
    this.pos[i * 3] = x; this.pos[i * 3 + 1] = y; this.pos[i * 3 + 2] = z; this.vel[i * 3] = vx; this.vel[i * 3 + 1] = vy; this.vel[i * 3 + 2] = vz;
    this.gd[i * 3 + 1] = 0; this.size[i] = s0; this.hug[i] = 0; for (let k = 0; k < 4; k++) this.col[i * 4 + k] = c0[k];
    this.life[i] = life; this.max[i] = life; this.s0[i] = s0; this.s1[i] = s1; this.g[i] = g; this.drag[i] = drag;
    for (let k = 0; k < 4; k++) { this.c0[i * 4 + k] = c0[k]; this.c1[i * 4 + k] = c1[k]; }
    return i;
  }
  /* the particle just spawned is a volume: kind, height of the ground under it (-1e5: none near), heat (fireball: 1 = white hot, it cools by hk a second), glow (lit from below by a fire, dies away) */
  as(i, kind, gy = -1e5, heat = 0, hk = 1, glow = 0) { const o = i * 3, g = this.gd; g[o] = gy; g[o + 1] = kind; g[o + 2] = Math.random(); this.ang[i] = kind === K_FLAME ? 0 : Math.random() * TAU; this.spin[i] = (Math.random() - 0.5) * 1.1; this.shade[i] = 1; this.h0[i] = this.heat[i] = heat; this.hk[i] = hk; this.g0[i] = this.glow[i] = glow; if (kind === K_PUFF || kind === K_FIRE) this.col[i * 4 + 3] = 0; return i; }
  lit(i, gy) { return this.as(i, K_PUFF, gy); }
  /* wx, wz: the wind (units a second): volumes are carried by it, drops and sparks hardly */
  update(dt, wx, wz, t) {
    const { pos, vel, life, max, col, size, c0, c1, s0, s1, g, drag, gd } = this;
    for (let i = 0; i < this.cap; i++) {
      if (life[i] <= 0) { if (size[i] !== 0) size[i] = 0; continue; }
      life[i] -= dt; if (life[i] <= 0) { size[i] = 0; continue; }
      const u = 1 - life[i] / max[i], dr = Math.exp(-drag[i] * dt), o = i * 3, q = i * 4, k = gd[o + 1], w = k > 0 ? 1 : 0.25, ax = wx * w, az = wz * w;
      vel[o] = ax + (vel[o] - ax) * dr; vel[o + 1] = vel[o + 1] * dr - g[i] * dt; vel[o + 2] = az + (vel[o + 2] - az) * dr;
      pos[o] += vel[o] * dt; pos[o + 1] += vel[o + 1] * dt; pos[o + 2] += vel[o + 2] * dt;
      if (k < 0.5 || k === K_GLOW) { if (g[i] < 0) { const s = -g[i] * 5 * dt, h = i * 2.4 + t * 2.6; vel[o] += Math.sin(h + pos[o + 1] * 0.6) * s; vel[o + 2] += Math.cos(h * 1.21) * s; }   /* embers and motes that rise dance in the hot air */ size[i] = s0[i] + (s1[i] - s0[i]) * u; for (let j = 0; j < 4; j++) col[q + j] = c0[q + j] + (c1[q + j] - c0[q + j]) * u; continue; }
      const age = u * max[i], f = 1 - u; this.ang[i] += this.spin[i] * dt * (k === K_FLAME ? 0 : 0.25 + f);
      if (k === K_FLAME) { size[i] = s0[i] + (s1[i] - s0[i]) * Math.min(1, u * 2.5) * (1 - 0.35 * u); const a = c0[q + 3] * Math.min(1, age / 0.09) * Math.min(1, f * 3); for (let j = 0; j < 3; j++) col[q + j] = c0[q + j]; col[q + 3] = a; this.heat[i] = this.h0[i] * (1 - 0.35 * u); continue; }
      /* billows: they swell fast and then slower and slower, wander a little, and thin out late */
      size[i] = s0[i] + (s1[i] - s0[i]) * (1 - f * f * Math.sqrt(f)); const sw = size[i] * 0.05, ph = this.ang[i] * 3 + t * 0.9; pos[o] += Math.sin(ph) * sw * dt; pos[o + 2] += Math.cos(ph * 1.13) * sw * dt;
      for (let j = 0; j < 3; j++) col[q + j] = c0[q + j]; col[q + 3] = Math.min(0.96, c0[q + 3] * (1 - u * u * (3 - 2 * u))) * Math.min(1, age / 0.14 + 0.15); if (this.h0[i] > 0) this.heat[i] = this.h0[i] * Math.exp(-age * this.hk[i]); if (this.g0[i] > 0) this.glow[i] = this.g0[i] * Math.exp(-age * 1.6);
    }
  }
}
// ---- SMALL START ---- similarity factor for effect sizes below 0.4 m (1 at and above it, so every effect the old game made is untouched): the absolute-metre terms of an effect (gravity, drift speed,
// the fixed 0.1 m spark core, debris spread) scale with it, so the pop of a 10 cm creature eating a 10 cm crab is a small pop on the same timeline, not a spray that falls through the floor or a cloud that climbs 10 m
const sm = (size) => (size >= 0.4 ? 1 : Math.max(0.04, size / 0.4));
const rgba = (hex, a = 1, m = 1) => { const c = new THREE.Color(hex); return [c.r * m, c.g * m, c.b * m, a]; };
// shared scratch colours for the hot paths below (the existing helpers allocate small arrays per particle; the new ones reuse these)
const _gst = [1, 0.07, 1.5];   /* proportions of a pane splinter */
const _c0 = [0, 0, 0, 0], _c1 = [0, 0, 0, 0], _tc = new THREE.Color();
const setC = (a, hex, al, m = 1) => { _tc.set(hex); a[0] = _tc.r * m; a[1] = _tc.g * m; a[2] = _tc.b * m; a[3] = al; return a; };

// debris record layout (Float32 stride DS): position, velocity, euler, spin, size, life, homing t / dur, start pos, impact radius
const _shS = [1, 0.6, 1], _shO = { vx: 0, vy: 0, vz: 0, life: 4, stretch: _shS, kind: SHARD.masonry, gen: 0 }, _glO = { vx: 0, vy: 0, vz: 0, life: 4, stretch: _gst, kind: SHARD.glass };   /* reused option records */
const DS = 20, X = 0, Y = 1, Z = 2, VX = 3, VY = 4, VZ = 5, RX = 6, RY = 7, RZ = 8, WX = 9, WY = 10, WZ = 11, SZ = 12, LF = 13, HT = 14, HD = 15, SX0 = 16, SY0 = 17, SZ0 = 18, IMP = 19;

export class FX {
  // Q (optional): the quality record of the Game (Q.fpsCap -> phone tier: half the particle / debris / decal budget)
  constructor(scene, Q) {
    this.mobile = !!(Q && Q.fpsCap); this.k = this.mobile ? 0.5 : 1;
    this.group = new THREE.Group(); scene.add(this.group);
    this.lite = this.mobile || !!(Q && !Q.ao); this.norm = new Pool(this.mobile ? 3000 : 6000); this.add = new Pool(this.mobile ? 3000 : 5000);
    this.sm = new Pool(this.mobile ? 600 : 1400);     // long-lived smoke columns (kept apart so dust bursts never evict them)
    this.draw = new PuffDraw(this.group, this.mobile, this.lite); this.game = null; this.t = 0; this.H = 720;
    this.plumes = []; this.trails = []; for (let i = 0; i < 8; i++) this.plumes.push({ t: -1 }); for (let i = 0; i < (this.mobile ? 6 : 18); i++) this.trails.push({ t: -1 });   /* what a blast leaves working: smoking craters, burning pieces that draw a trail (fixed pools) */
    // debris boxes (pooled structure-of-arrays: no per-chunk objects)
    this.dcap = this.mobile ? 1300 : 2600; const g = shardGeometry(this.dcap, 1);   /* ---- BREAK ---- broken shapes, see shards.js */ this.dvar = g.attributes.aVar; this.dgen = new Uint8Array(this.dcap); this.drest = new Uint8Array(this.dcap); this.onThud = null; this.gfn = null; this.fronts = []; this.thudT = 0;
    this.debrisMesh = new THREE.InstancedMesh(g, shardMaterial(), this.dcap); this.debrisMesh.count = 0; this.debrisMesh.frustumCulled = false; this.debrisMesh.castShadow = !this.mobile;
    this.debrisMesh.setColorAt(0, new THREE.Color(1, 1, 1)); this.group.add(this.debrisMesh);
    this.dn = 0; this.dd = new Float32Array(this.dcap * DS); this.dcol = new Float32Array(this.dcap * 3); this.dstr = new Float32Array(this.dcap * 3); this.dg = new Float32Array(this.dcap).fill(24); /* gravity of each piece, units/s^2 */ this.dto = new Array(this.dcap).fill(null); this.dby = new Array(this.dcap).fill(null);
    this.onImpact = null; // (x, y, z, radius, culprit) -> void, set by Destruction: thrown chunks that land
    this.shake = 0; this.shakeT = 0; this.world = null; this.city = null;
    this.heroOf = null;   /* () -> the monster the camera follows (set by Destruction): dust thins out in front of it */
    this.env = new EnvFX(this.group, { mobile: this.mobile, k: this.k }); this.marks = new Marks(this.group, { mobile: this.mobile });
    this.breakup = new Breakup(this); this.rays = new Rays(this.group);   /* BEAM */
    this._m = new THREE.Matrix4(); this._q = new THREE.Quaternion(); this._e = new THREE.Euler(); this._p = new THREE.Vector3(); this._s = new THREE.Vector3(); this._c = new THREE.Color();
    this.stats = { debris: 0, particles: 0 };
  }
  // compatibility with the old array: callers read the count, and a tier swap clears it (`fx.debris.length = 0`)
  get debris() { if (!this._dbgView) { const f = this; this._dbgView = { get length() { return f.dn; }, set length(v) { if (v < f.dn) f.clearDebris(v | 0); } }; } return this._dbgView; }
  clearDebris(keep = 0) { for (let i = keep; i < this.dn; i++) { this.dto[i] = null; this.dby[i] = null; } this.dn = Math.max(0, keep); this.debrisMesh.count = this.dn; }
  /** ---- ONE WORLD ---- the live world is re-based (TierRuntime.swapSeam): every length becomes K times what it was, then moves by O. Nothing in the air or on the ground may vanish.
   *  The big chunks that were toppling belong to the old world's Destruction, which is gone: what is left of them falls as loose pieces from where it was. */
  rescale(K, O) {
    const ox = O ? O.x : 0, oy = O ? O.y : 0, oz = O ? O.z : 0;
    const B = this.env.blocks, bm = B.instanceMatrix.array, bc = B.instanceColor.array; this.breakup.burst();   /* ---- BREAK ---- the falling facades go to pieces here: their wall material belongs to the old world */
    for (let i = 0; i < B.count; i++) { const o = i * 16, sx = Math.hypot(bm[o], bm[o + 1], bm[o + 2]); if (!(sx > 0)) continue; const n = this.dn; this.addDebris(bm[o + 12], bm[o + 13], bm[o + 14], sx, 0xffffff, { vx: this.rnd() * 2, vy: 0, vz: this.rnd() * 2, life: 3 + Math.random() * 2, stretch: [1, Math.hypot(bm[o + 4], bm[o + 5], bm[o + 6]) / sx, Math.hypot(bm[o + 8], bm[o + 9], bm[o + 10]) / sx] }); if (this.dn === n) break; this.dcol.set(bc.subarray(i * 3, i * 3 + 3), n * 3); }
    this.env.clearBlocks();
    for (const p of [this.norm, this.add, this.sm]) { for (const a of [p.pos, p.vel, p.size, p.s0, p.s1, p.g]) if (a) for (let i = 0; i < a.length; i++) a[i] *= K; if (O) { const a = p.pos; for (let i = 0; i + 2 < a.length; i += 3) { a[i] += ox; a[i + 1] += oy; a[i + 2] += oz; } } }
    const d = this.dd; for (let i = 0; i < this.dn; i++) { const b = i * DS; for (const j of [X, SX0]) { d[b + j] = d[b + j] * K + ox; d[b + j + 1] = d[b + j + 1] * K + oy; d[b + j + 2] = d[b + j + 2] * K + oz; } d[b + VX] *= K; d[b + VY] *= K; d[b + VZ] *= K; d[b + SZ] *= K; if (d[b + IMP] > 0) d[b + IMP] *= K; this.dg[i] *= K; }
    for (const f of this.fronts) { f.x = f.x * K + ox; f.y = f.y * K + oy; f.z = f.z * K + oz; f.R *= K; for (let i = 0; i < f.d.length; i++) f.d[i] *= K; }
    for (const p of [this.norm, this.sm]) { const a = p.gd; for (let i = 0; i < a.length; i += 3) a[i] = a[i] * K + oy; }
    for (const e of this.plumes) if (e.t >= 0) { e.x = e.x * K + ox; e.y = e.y * K + oy; e.z = e.z * K + oz; e.R *= K; } for (const e of this.trails) if (e.t >= 0) { e.x = e.x * K + ox; e.y = e.y * K + oy; e.z = e.z * K + oz; e.vx *= K; e.vy *= K; e.vz *= K; e.g *= K; e.s *= K; }
    for (const s of this.marks.arcs) { s.mesh.position.multiplyScalar(K); if (O) s.mesh.position.add(O); s.mesh.scale.multiplyScalar(K); }
    this.env.rescale(K, O);
  }
  setScale(h, fov) { this.H = h; }
  setBudget(k) { this.k = k; this.env.setBudget(k); }
  addShake(a) { this.shake = Math.min(1.6, Math.max(this.shake, a)); }
  rnd() { return Math.random() * 2 - 1; }
  nn(n) { return this.k >= 1 ? n : Math.max(1, Math.round(n * this.k)); }
  /* height of the ground for a puff at (x, y, z); far above it no fade is needed */
  gyAt(x, z) { return this.gfn ? this.gfn(x, z) : -1e5; }
  dust(x, y, z, size = 2, n = 6, col = 0xb8ae9c, up = 1) {
    n = this.nn(n); const gy = Math.min(this.gyAt(x, z), y);
    for (let i = 0; i < n; i++) { const a = Math.random() * TAU, sp = Math.random() * size * 1.2, id = this.norm.spawn(x + this.rnd() * size * 0.4, y + Math.random() * size * 0.3, z + this.rnd() * size * 0.4, Math.cos(a) * sp, (0.3 + Math.random()) * size * 0.6 * up, Math.sin(a) * sp, 1.2 + Math.random() * 1.4, size * 0.6, size * 2.0, setC(_c0, col, 0.6), setC(_c1, col, 0), 0.2, 1.4); this.norm.lit(id, gy); }
  }
  smoke(x, y, z, size = 2, n = 3, col = 0x333333) { n = this.nn(n); const f = Math.min(1, size / 0.7), P = this.norm; for (let i = 0; i < n; i++) P.as(P.spawn(x + this.rnd() * size * 0.3, y, z + this.rnd() * size * 0.3, this.rnd() * 0.6 * f, (2 + Math.random() * 2) * f, this.rnd() * 0.6 * f, 2.2 + Math.random() * 1.5, size * 0.6, size * 2.4, setC(_c0, col, 0.7), _c0, -0.3 * f, 0.5), K_PUFF); }
  spray(x, y, z, size = 1, n = 10, up = 1) { n = this.nn(n); const f = sm(size), P = this.norm; for (let i = 0; i < n; i++) { const a = Math.random() * TAU, sp = Math.random() * size * 2.5, m = i % 3 === 0, id = P.spawn(x + this.rnd() * size * 0.3, y, z + this.rnd() * size * 0.3, Math.cos(a) * sp, (2 + Math.random() * 3) * size * up, Math.sin(a) * sp, 0.9 + Math.random() * 0.7, size * (m ? 0.5 : 0.12), size * (m ? 1.5 : 0.06), setC(_c0, 0xeaf6ff, m ? 0.55 : 0.8), setC(_c1, 0xeaf6ff, 0), 9.8 * f, 0.6); if (m) P.lit(id, -1e5); } }   /* a third is mist, the rest drops */
  sparks(x, y, z, size = 1, n = 8, col = 0xffc060) { n = this.nn(n); const f = sm(size); for (let i = 0; i < n; i++) this.add.spawn(x, y, z, this.rnd() * 6 * size, (1 + Math.random() * 5) * size, this.rnd() * 6 * size, 0.5 + Math.random() * 0.7, 0.25 * size + 0.1 * f, 0.05 * f, rgba(col, 1, 1.6), rgba(0xff4010, 0), 9 * f, 0.4); }
  fire(x, y, z, size = 1, n = 2) { n = this.nn(n); const f = sm(size), P = this.norm; for (let i = 0; i < n; i++) P.as(P.spawn(x + this.rnd() * size * 0.4, y, z + this.rnd() * size * 0.4, this.rnd() * 0.5 * f, (0.5 + Math.random() * 0.9) * size, this.rnd() * 0.5 * f, 0.45 + Math.random() * 0.45, size * 1.1, size * 1.9, setC(_c0, 0xffffff, 0.95), _c0, -0.5 * f, 0.6), K_FLAME, y, 1); }
  glow(x, y, z, size, life, col, m = 1.5) { this.halo(x, y, z, 0, 0, 0, life, size, size * 1.6, rgba(col, 0.9, m), rgba(col, 0, m), 0, 0); }
  flash(x, y, z, size = 4, col = 0xfff0c0) { this.halo(x, y, z, 0, 0, 0, 0.22, size, size * 2.3, setC(_c0, col, 1, 2), setC(_c1, col, 0, 1), 0, 0); }
  /* a halo is drawn with the puffs (soft where it meets the ground and the walls), a spark in the scene */
  halo(x, y, z, vx, vy, vz, life, s0, s1, c0, c1, g, drag) { this.add.as(this.add.spawn(x, y, z, vx, vy, vz, life, s0, s1, c0, c1, g, drag), K_GLOW); }
  ring(x, y, z, size, col = 0xffffff, life = 0.7) { this.shock(x, y, z, size * 1.3, life, col, col === 0xcfc6b4 ? 0.28 : 0.55, 0.1); }   /* one broken front (EnvFX.ring), not a string of dots */
  beam(x, y, z, dx, dy, dz, size, col) { this.add.spawn(x, y, z, dx, dy, dz, 0.45, size * 0.55, size * 1.5, rgba(col, 0.85, 1.6), rgba(0x2060ff, 0, 1), 0, 0.2); }

  // ---------- environment effects (new) ----------
  // size scale of an effect for a monster of radius R (1 at R <= 4, 12 at R >= 48)
  sc(R) { return clamp(R / 4, 1, 12); }
  // long-lived dark smoke column puffs (the Fires system calls this a few times a second per fire); glow: how strongly the fire below lights them
  smokeCol(x, y, z, size = 2, n = 1, col = 0x2a2826, life = 6, glow = 0) {
    n = this.nn(n); const P = this.sm; for (let i = 0; i < n; i++) P.as(P.spawn(x + this.rnd() * size * 0.3, y, z + this.rnd() * size * 0.3, this.rnd() * 0.5 + 0.4, (2.2 + Math.random() * 2.2) * Math.min(3, 0.5 + size * 0.25), this.rnd() * 0.5, life * (0.8 + Math.random() * 0.5), size * 0.7, size * 3.6, setC(_c0, col, 0.85), _c0, -0.12, 0.38), K_PUFF, -1e5, 0, 1, glow);
  }
  // settling dust haze after a collapse / blast: huge, faint, very long-lived puffs that drift and sink (shares the long-life pool, cheap: 2-6 sprites per event)
  haze(x, y, z, size = 8, n = 3, col = 0xb4aa98) {
    n = this.nn(n); const gy = Math.min(this.gyAt(x, z), y); for (let i = 0; i < n; i++) this.sm.lit(this.sm.spawn(x + this.rnd() * size * 0.6, y + Math.random() * size * 0.25, z + this.rnd() * size * 0.6, this.rnd() * 0.9, 0.3 + Math.random() * 0.9, this.rnd() * 0.9, 9 + Math.random() * 6, size * 0.8, size * 2.1, setC(_c0, col, 0.24), _c0, 0.05, 0.5), gy);
  }
  // big flames (burning building, wreck): tall tongues that lick up from a base
  flame(x, y, z, size = 1.5, n = 2) {
    n = this.nn(n); const P = this.norm; for (let i = 0; i < n; i++) { const q = Math.random(), s = size * (0.45 + 0.95 * q * q); P.as(P.spawn(x + this.rnd() * size * 0.8 * (1.2 - q), y + this.rnd() * size * 0.25, z + this.rnd() * size * 0.8 * (1.2 - q), this.rnd() * 0.3, (0.5 + Math.random() * 0.8) * Math.min(3, 0.5 + size * 0.4), this.rnd() * 0.3, 0.55 + Math.random() * 0.6, s * 1.5, s * 2.5, setC(_c0, 0xffffff, 0.95), _c0, -0.4, 0.5), K_FLAME, y, 1); }
  }
  /* A BLAST, from a barrel to a fuel depot, in stages, all sizes in R (the radius of the ball of fire): a flash; a ball of fire that rolls up, folds over and goes out as black smoke (one set of
     puffs: they cool from white through orange to soot); burning pieces thrown out on smoking trails; a ring of dust along the ground; and a crater that smokes on for a while (tickBlast). */
  fireball(x, y, z, R) {
    const f = sm(R), N = this.norm, S = this.sm, big = Math.min(1, R / 6), gy = Math.min(this.gyAt(x, z), y), sp = Math.sqrt(R) * 1.9 * (f < 1 ? Math.sqrt(f) : 1); lightPulse(x, y + R * 0.6, z, R * 8, 0xffa850, 2.4, 0.45 + 0.05 * Math.min(12, R));
    this.flash(x, y + R * 0.3, z, R * 2.6, 0xffe2b0); this.halo(x, y + R * 0.3, z, 0, 0, 0, 0.12, R * 1.6, R * 2.2, setC(_c0, 0xffffff, 1, 3.4), setC(_c1, 0xffd090, 0, 2), 0, 0);
    let n = this.nn(9 + Math.round(9 * big)); for (let i = 0; i < n; i++) { const a = i * 2.4 + this.rnd() * 0.4, e = 0.1 + 1.35 * ((i + 0.5) / n), c = Math.cos(e), v = sp * (0.75 + 0.5 * Math.random()), up = Math.sin(e), r = R * 0.3; S.as(S.spawn(x + Math.cos(a) * c * r, y + up * r + R * 0.15, z + Math.sin(a) * c * r, Math.cos(a) * c * v * 1.5, (up * 1.1 + 0.55) * v * 1.5, Math.sin(a) * c * v * 1.5, 2.6 + 1.6 * big + 1.4 * Math.random(), R * 0.75, R * (1.5 + 0.7 * Math.random()), setC(_c0, 0x332e2a, 1.25), _c0, -0.55 * sp * 0.35, 1.7), K_FIRE, gy, 1.1 + 0.25 * Math.random(), (1.15 + 0.7 * Math.random()) / (0.8 + 0.35 * big), 0.5); }
    if (R >= 1.2) this.roll(x, gy + 0.05 * R, z, R * 2.3, 9 + Math.round(5 * big), 0xa89c88, 0.22, 1.35, 0.55);
    if (R >= 1.4) { let k = this.nn(3 + Math.round(5 * big)); for (const t of this.trails) { if (k <= 0) break; if (t.t >= 0) continue; k--; const a = Math.random() * TAU, v = sp * (1.7 + 1.5 * Math.random()), e = 0.55 + 0.7 * Math.random(); t.t = 0; t.x = x; t.y = y + R * 0.4; t.z = z; t.vx = Math.cos(a) * Math.cos(e) * v; t.vz = Math.sin(a) * Math.cos(e) * v; t.vy = Math.sin(e) * v * 1.15; t.g = sp * sp / R * 0.75; t.s = R * (0.13 + 0.1 * Math.random()); t.d = 0; t.L = 1.1 + 0.7 * Math.random(); } }
    if (R >= 1.6) { let b = this.plumes[0]; for (const p of this.plumes) { if (p.t < 0) { b = p; break; } if (p.t / p.L > b.t / b.L) b = p; } b.t = 0; b.L = 2.2 + 3.4 * big; b.x = x; b.y = gy + R * 0.3; b.z = z; b.R = R; b.d = 0.5; }
  }
  clearBlast() { for (const p of this.plumes) p.t = -1; for (const e of this.trails) e.t = -1; }
  tickBlast(dt) {
    for (const p of this.plumes) { if (p.t < 0) continue; p.t += dt; if (p.t > p.L) { p.t = -1; continue; } if ((p.d -= dt) > 0) continue; p.d = 0.26 + 0.12 * Math.random(); const q = 1 - p.t / p.L; this.smokeCol(p.x, p.y, p.z, p.R * (0.4 + 0.35 * q), 1, 0x2b2724, 3 + 0.4 * Math.min(8, p.R), 1.3 * q); }
    const P = this.norm; for (const e of this.trails) { if (e.t < 0) continue; e.t += dt; e.vy -= e.g * dt; e.x += e.vx * dt; e.y += e.vy * dt; e.z += e.vz * dt; const u = e.t / e.L; if (u >= 1 || (e.vy < 0 && e.y < this.gyAt(e.x, e.z))) { e.t = -1; continue; }
      if ((e.d -= dt) <= 0) { e.d = 0.045; const s = e.s * (1 - 0.45 * u); P.as(P.spawn(e.x, e.y, e.z, e.vx * 0.12, e.vy * 0.12, e.vz * 0.12, 0.9 + 0.7 * Math.random(), s * 1.1, s * 3.4, setC(_c0, 0x3a3530, 0.75), _c0, -0.05 * e.g * 0.2, 1.2), K_FIRE, -1e5, 0.95 * (1 - 0.7 * u), 4.5, 0.3); this.add.spawn(e.x, e.y, e.z, 0, 0, 0, 0.07, s * 0.9, s * 0.6, setC(_c0, 0xffa050, 1, 2), setC(_c1, 0xff6020, 0, 1), 0, 0); } }
  }
  /* one big billow of a great cloud (js/nuke.js) */
  billow(x, y, z, vx, vy, vz, s0, s1, life, col, alpha, gy, heat) { const S = this.sm; S.as(S.spawn(x, y, z, vx, vy, vz, life * (0.8 + 0.4 * Math.random()), s0, s1, setC(_c0, col, alpha), _c0, 0, 0.5), heat > 0.12 ? K_FIRE : K_PUFF, gy, heat, 0.8, 0.3 * heat); }
  // wind streak (tail whirl, dash): a short bright additive smear moving with the given velocity
  streak(x, y, z, vx, vy, vz, size = 0.6, life = 0.35, col = 0xffffff) { this.add.spawn(x, y, z, vx, vy, vz, life, size, size * 0.35, setC(_c0, col, 0.5, 1.2), setC(_c1, col, 0, 1), 0, 0.6); }
  // leaves / green motes rising (Verdant Skin)
  leaf(x, y, z, size = 0.5, n = 3, up = 1) {
    n = this.nn(n); for (let i = 0; i < n; i++) this.norm.spawn(x + this.rnd() * size, y + Math.random() * size * 0.5, z + this.rnd() * size, this.rnd() * 1.2, (1.2 + Math.random() * 2) * up, this.rnd() * 1.2, 1.3 + Math.random() * 1.1, size * 0.28, size * 0.14, setC(_c0, Math.random() < 0.5 ? 0x7ad85a : 0xa6e870, 0.95), setC(_c1, 0x3f9a2a, 0), 0.3, 0.9);
  }
  glassShards(x, y, z, n = 3, size = 0.3, dx = 0, dz = 0) {
    n = this.nn(n); for (let i = 0; i < n; i++) {
      const a = Math.random() * TAU, sp = 1.5 + Math.random() * 4, c = Math.random() < 0.5 ? 0xbfe3f5 : 0x8ec6e8;
      this.addDebris(x + this.rnd() * size, y + this.rnd() * size, z + this.rnd() * size, size * (0.25 + Math.random() * 0.5), c, { vx: Math.cos(a) * sp + dx, vy: 1 + Math.random() * 3, vz: Math.sin(a) * sp + dz, life: 3 + Math.random() * 3, stretch: _gst, kind: SHARD.glass });
    }
    if (Math.random() < 0.7) this.add.spawn(x, y, z, 0, 0, 0, 0.35, size * 1.8, size * 0.3, setC(_c0, 0xffffff, 0.9, 1.8), setC(_c1, 0xaee0ff, 0, 1), 0, 0);
  }
  shock(x, y, z, R, life = 0.8, col = 0xffe0b0, alpha = 0.6, thick = 0.13) { if (col === 0xcfc6b4) col = _ringC.setHex(col).multiply(_ringL.copy(DU.uShade.value).lerp(DU.uLit.value, 0.5)).getHex(); /* a ring of dust takes the light of the scene, a ring of energy keeps its own */ this.env.ring(x, y, z, R, life, col, alpha, thick, Math.max(0.2, R * 0.04)); }
  // heat / cool / asp: see EnvFX.decal (a glowing core that cools to char; elongated marks)
  decal(kind, x, z, size, groundFn, yaw = Math.random() * TAU, alpha = 0.9, life = 120, shade = 1, heat = 0, cool = 0.25, asp = 1) {
    const h = groundFn(x, z), hs = size * 0.45 * Math.min(1, asp + 0.3); if (h < SEA - 0.02) return;   // the sea bed keeps no marks
    let y = Math.max(h, groundFn(x + hs, z), groundFn(x - hs, z), groundFn(x, z + hs), groundFn(x, z - hs)); // flat quad: ride on the highest of five samples
    this.env.decal(kind, x, y + 0.045 + 0.0008 * size, z, size, yaw, alpha, this.mobile ? life * 0.6 : life, shade, heat, cool, asp);
  }

  // ---------- marks & juice (P1) ----------
  // ground-hugging dust front that rolls outwards and lingers (stomp skirt, collapses): n puffs leave a ring of radius r0 at `sp` m/s and coast to a stop
  roll(x, y, z, R, n = 10, col = 0xb4aa98, r0 = 0.25, sp = 1.1, alpha = 0.5) {
    n = this.nn(n); const a0 = Math.random() * TAU;
    for (let i = 0; i < n; i++) { const a = a0 + (i / n) * TAU + this.rnd() * 0.25, c = Math.cos(a), s = Math.sin(a), v = R * sp * (0.7 + Math.random() * 0.6); this.norm.lit(this.norm.spawn(x + c * R * r0, y + R * 0.04 + Math.random() * R * 0.05, z + s * R * r0, c * v, R * 0.06 * Math.random(), s * v, 1.8 + Math.random() * 1.6, R * 0.22, R * 0.62, setC(_c0, col, alpha), setC(_c1, col, 0), -0.02 * R, 1.5), y - 0.02 * R); }
  }
  // A short gust escaping a planted foot, with grit carried in the same direction.
  pawGust(x, y, z, R, dx, dz, force) {
    const n = this.nn(5), speed = R * force;
    for (let i = 0; i < n; i++) {
      const v = speed * (.85 + Math.random()), lateral = this.rnd() * .6 * speed;
      this.norm.spawn(x + this.rnd()*.15*R, y + R*.04, z + this.rnd()*.15*R,
        dx*v - dz*lateral, R*(.05 + Math.random()*.14), dz*v + dx*lateral,
        .62 + Math.random()*.37, .16*R, .78*R, setC(_c0, 0xc4b7a2, .44), setC(_c1, 0xa49b91, 0), 0, 1.7);
    }
    this.chips(x, y + R*.03, z, Math.min(1.4, R*.105), 3, 0x84796c, dx, dz, speed*1.1);
  }

  // Thin steam stays close to a cooling plate at every growth tier.
  ventSteam(x, y, z, R) {
    const n = this.nn(3);
    for (let i=0; i<n; i++) {
      this.norm.spawn(x,y,z, this.rnd()*.13*R, (.33+Math.random()*.35)*R, this.rnd()*.13*R,
        .81 + Math.random()*.51, .105*R, .58*R, setC(_c0,0xc4ecf6,.26), setC(_c1,0xdfe7ea,0), -.09*R, .48);
    }
  }

  // Narrow fans of incandescent fragments. A spread of launch speeds stretches
  // each trail, then drag and gravity pull the tips down through the dust.
  blastSpray(x, y, z, R) {
    const rays = this.mobile ? 12 : 24, steps = this.mobile ? 7 : 12;
    for (let i = 0; i < rays; i++) {
      const a = i * 2.4, speed = R * (1.33 + .48*Math.cos(i*4.1));
      const vx = speed*Math.sin(a), vz = speed*Math.cos(a), vy = R * (1.13 + .72*Math.sin(i*1.7));
      for (let j = 0; j < steps; j++) {
        const f = j / (steps - 1), k = .76 + .24*f;
        this.add.spawn(x, y, z, vx*k, vy*k, vz*k, .61 + .78*f, R*(.026 + .016*f), .004*R,
          setC(_c0, 0xffd780, .28 + .72*f, 3.6), setC(_c1, 0xff400c, 0), R*1.24, .94);
      }
    }
  }

  // slow glowing cinders that drift up and wink out (after a burn)
  embers(x, y, z, size = 1, n = 6, col = 0xff9a3c) {
    n = this.nn(n); const f = sm(size); for (let i = 0; i < n; i++) this.add.spawn(x + this.rnd() * size, y + Math.random() * size * 0.3, z + this.rnd() * size, this.rnd() * 0.7 * f, (0.6 + Math.random() * 1.6) * Math.min(2.5, 0.5 + size * 0.3) * f, this.rnd() * 0.7 * f, 1.4 + Math.random() * 1.8, (0.12 + 0.05 * size) * (0.6 + Math.random() * 0.8), 0.03 * f, setC(_c0, col, 1, 1.9), setC(_c1, 0xff3008, 0, 1), -0.25 * f, 0.25);
  }
  // white steam burst (beam on water, quenched fire): fast rising, quickly thinning puffs
  steam(x, y, z, size = 2, n = 4) {
    n = this.nn(n); for (let i = 0; i < n; i++) this.norm.lit(this.norm.spawn(x + this.rnd() * size * 0.5, y + Math.random() * size * 0.2, z + this.rnd() * size * 0.5, this.rnd() * size * 0.5, (1.6 + Math.random() * 2.2) * Math.min(4, 0.6 + size * 0.35), this.rnd() * size * 0.5, 1.1 + Math.random() * 1.1, size * 0.5, size * 2.4, setC(_c0, 0xf2f8fb, 0.6), _c0, -0.6, 0.9), -1e5);
  }
  // directional spray of small chips (a facade being struck, a claw raking the ground)
  chips(x, y, z, size = 1, n = 5, col = 0x9a968c, dx = 0, dz = 0, sp = 6) {
    n = this.nn(n); for (let i = 0; i < n; i++) this.addDebris(x + this.rnd() * size * 0.5, y + Math.random() * size * 0.4, z + this.rnd() * size * 0.5, size * (0.1 + Math.random() * 0.2), col, { vx: dx * sp * (0.5 + Math.random()) + this.rnd() * sp * 0.35, vy: (1.5 + Math.random() * 4) * Math.min(2.5, 0.6 + size * 0.2), vz: dz * sp * (0.5 + Math.random()) + this.rnd() * sp * 0.35, life: 1.6 + Math.random() * 1.6, kind: SHARD.masonry });
  }
  // a thing that stays where it is put (charred trunk, burnt-out wreck): no physics, shrinks away at the end of its life. stretch = [x, y, z] in units of size, yaw about Y, lean about Z
  husk(x, y, z, size, col, stretch, life = 40, yaw = 0, lean = 0) {
    if (this.dn >= this.dcap * this.k * 0.92) return false; const i = this.dn; this.addDebris(x, y, z, size, col, { vx: 0, vy: 0, vz: 0, life: this.mobile ? life * 0.6 : life, stretch, kind: SHARD.exact }); if (this.dn === i) return false;
    const d = this.dd, b = i * DS; d[b + RX] = 0; d[b + RY] = yaw; d[b + RZ] = lean; d[b + WX] = d[b + WY] = d[b + WZ] = 0; d[b + IMP] = -1; return true;
  }
  // ---- entry points for the combat layer (monster hits; all cheap, all capped by the pools) ----
  // a blow landing on a monster: bright star of streaks + flash at the contact point (dir = unit vector of the blow, optional)
  hitStar(x, y, z, R = 1, col = 0xfff0c8, dx = 0, dz = 0) {
    const f = sm(R), n = this.nn(7), s = Math.max(0.25 * f, R * 0.22); this.flash(x, y, z, R * 1.1, col);
    for (let i = 0; i < n; i++) { const a = (i / n) * TAU + this.rnd() * 0.3, e = this.rnd() * 0.9, v = R * (7 + Math.random() * 5), c = Math.cos(e); this.add.spawn(x, y, z, Math.cos(a) * c * v + dx * v * 0.6, Math.sin(e) * v, Math.sin(a) * c * v + dz * v * 0.6, 0.16 + Math.random() * 0.12, s * 1.6, s * 0.3, setC(_c0, col, 1, 2), setC(_c1, col, 0, 1), 0, 3.5); }
  }
  // glowing ichor thrown from a wound (no gore): droplets in the monster's glow colour that arc and fall, plus a short glow
  ichor(x, y, z, R = 1, col = 0x7af0ff, dx = 0, dz = 0, n = 8) {
    n = this.nn(n); const f = sm(R), s = Math.max(0.1 * f, R * 0.12); this.glow(x, y, z, R * 0.9, 0.3, col, 1.6);
    for (let i = 0; i < n; i++) { const a = Math.random() * TAU, v = R * (1.5 + Math.random() * 3); this.add.spawn(x, y, z, Math.cos(a) * v + dx * R * 4, R * (1.5 + Math.random() * 3.5), Math.sin(a) * v + dz * R * 4, 0.55 + Math.random() * 0.5, s * (0.8 + Math.random()), s * 0.25, setC(_c0, col, 1, 1.9), setC(_c1, col, 0, 1), 9.8 * Math.max(f, Math.min(3, R * 0.5)), 0.3); }
  }
  // healing: soft rising motes in a colour + a faint ground ring
  heal(x, y, z, R = 1, col = 0x8dffb0) {
    const n = this.nn(6), f = sm(R); for (let i = 0; i < n; i++) { const a = Math.random() * TAU, d = R * (0.3 + Math.random() * 0.8); this.add.spawn(x + Math.cos(a) * d, y + Math.random() * R, z + Math.sin(a) * d, 0, R * (0.5 + Math.random() * 0.9), 0, 0.8 + Math.random() * 0.7, Math.max(0.08 * f, R * 0.14), 0.02 * f, setC(_c0, col, 0.9, 1.6), setC(_c1, col, 0, 1), 0, 0.4); }
    this.shock(x, y + 0.1 * f, z, R * 1.6, 0.7, col, 0.25, 0.1);
  }
  // a monster crashing to the ground (knock-down): dust front, ring, shake. groundFn optional: leaves a crack star
  knockdown(x, y, z, R = 1, groundFn = null) {
    const f = sm(R); this.roll(x, y, z, Math.max(0.6 * f, R * 1.6), 12, 0xb8ae9c, 0.3, 1.2, 0.45); this.dust(x, y + 0.2 * f, z, Math.max(0.5 * f, R * 0.9), 6, 0xb8ae9c, 0.5); this.shock(x, y + 0.15 * f, z, R * 3.2, 0.6, 0xffe6c0, 0.5, 0.14);
    if (groundFn && R >= 0.6) this.decal(8, x, z, R * 3.4, groundFn, Math.random() * TAU, 0.85, 160);
  }
  // an object toppling / landing with a thud
  thud(x, y, z, size = 1) { const f = sm(size); this.dust(x, y + 0.1 * f, z, Math.max(0.3 * f, size * 0.6), 4, 0xb8ae9c, 0.4); if (size > 1.5) this.shock(x, y + 0.1, z, size * 1.4, 0.4, 0xd8cfbc, 0.25, 0.14); }
  // live counts for the perf report (not used by the game loop)
  stat() { const cnt = (p) => { let n = 0; for (let i = 0; i < p.cap; i++) if (p.life[i] > 0) n++; return n; }; return { norm: cnt(this.norm), add: cnt(this.add), sm: cnt(this.sm), debris: this.dn, decals: this.env.dn, blocks: this.env.bused }; }

  // ---------- debris (pooled boxes) ----------
  // o: vx vy vz life to (monster: fly into its mouth) dur stretch [sx,sy,sz] imp (impact radius: calls onImpact where it lands) by (culprit)
  addDebris(x, y, z, size, col, o = {}) {
    const kd = o.kind || 0; if (this.dn >= this.dcap * this.k - 1) { if (o.to || !this.recycle()) return; }   /* ---- BREAK ---- a full pool gives up a piece that already lies still */
    const i = this.dn++, d = this.dd, b = i * DS; _tc.set(col);
    d[b + X] = x; d[b + Y] = y; d[b + Z] = z; d[b + VX] = o.vx ?? this.rnd() * 6; d[b + VY] = o.vy ?? Math.random() * 6; d[b + VZ] = o.vz ?? this.rnd() * 6;
    d[b + RX] = Math.random() * 6; d[b + RY] = Math.random() * 6; d[b + RZ] = Math.random() * 6; d[b + WX] = this.rnd() * 4; d[b + WY] = this.rnd() * 4; d[b + WZ] = this.rnd() * 4;
    d[b + SZ] = size; d[b + LF] = o.life ?? 5 + Math.random() * 4; d[b + HT] = 0; d[b + HD] = o.dur || 0.5; d[b + SX0] = x; d[b + SY0] = y; d[b + SZ0] = z; d[b + IMP] = o.imp || 0;
    this.dcol[i * 3] = _tc.r; this.dcol[i * 3 + 1] = _tc.g; this.dcol[i * 3 + 2] = _tc.b; const st = o.stretch; this.dstr[i * 3] = st ? st[0] : 1; this.dstr[i * 3 + 1] = st ? st[1] : 1; this.dstr[i * 3 + 2] = st ? st[2] : 1;
    this.dto[i] = o.to || null; this.dby[i] = o.by || null; this.dg[i] = 24;
    { const v = this.dvar.array; v[i * 2] = Math.random(); v[i * 2 + 1] = kd; this.drest[i] = 0; this.dgen[i] = o.gen || 0; if (kd === SHARD.masonry && !o.to && size > 0.35 && this.dn < this.dcap * this.k * 0.6) d[b + LF] += (this.mobile ? 2 : 6) + Math.random() * 6; }   /* rubble lies about for a while when there is room */
  }
  killDebris(i) {
    const l = --this.dn; if (i !== l) { const d = this.dd; d.copyWithin(i * DS, l * DS, l * DS + DS); this.dcol[i * 3] = this.dcol[l * 3]; this.dcol[i * 3 + 1] = this.dcol[l * 3 + 1]; this.dcol[i * 3 + 2] = this.dcol[l * 3 + 2]; this.dstr[i * 3] = this.dstr[l * 3]; this.dstr[i * 3 + 1] = this.dstr[l * 3 + 1]; this.dstr[i * 3 + 2] = this.dstr[l * 3 + 2]; this.dto[i] = this.dto[l]; this.dby[i] = this.dby[l]; this.dg[i] = this.dg[l]; const v = this.dvar.array; v[i * 2] = v[l * 2]; v[i * 2 + 1] = v[l * 2 + 1]; this.drest[i] = this.drest[l]; this.dgen[i] = this.dgen[l]; }
    this.dto[l] = null; this.dby[l] = null;
  }
  /* ---- BREAK ---- drop a piece that lies still (a few random tries: no search through the pool) */
  recycle() { for (let t = 0; t < 8; t++) { const i = (Math.random() * this.dn) | 0; if (this.drest[i]) { this.killDebris(i); return true; } } return false; }
  /* half the height of a turned piece: how far its centre is from the ground it lies on */
  halfH(i) { const d = this.dd, b = i * DS, a = Math.cos(d[b + RX]), s = Math.sin(d[b + RX]), c = Math.cos(d[b + RY]), dd = Math.sin(d[b + RY]), e = Math.cos(d[b + RZ]), f = Math.sin(d[b + RZ]), t = this.dstr; return d[b + SZ] * 0.46 * (Math.abs(a * f + s * e * dd) * t[i * 3] + Math.abs(a * e - s * f * dd) * t[i * 3 + 1] + Math.abs(s * c) * t[i * 3 + 2]); }
  /* one step of a loose piece: falls and tumbles, hits with weight (big ones bounce less), breaks on the first hard impact, rolls, lies down on a face and stays until its time is up; then it sinks away */
  fall(i, dt, groundFn) {
    const d = this.dd, b = i * DS, sz = d[b + SZ], G = this.dg[i];
    if (this.drest[i]) { if (d[b + LF] < 1.2) d[b + Y] -= sz * Math.max(0.3, this.dstr[i * 3 + 1]) * dt; return; }
    d[b + VY] -= G * dt; d[b + X] += d[b + VX] * dt; d[b + Y] += d[b + VY] * dt; d[b + Z] += d[b + VZ] * dt; d[b + RX] += d[b + WX] * dt; d[b + RY] += d[b + WY] * dt; d[b + RZ] += d[b + WZ] * dt;
    const gr = groundFn(d[b + X], d[b + Z]); if (d[b + Y] - sz * 0.8 > gr) return; const he = this.halfH(i), g = gr + he; if (d[b + Y] > g) return;
    if (d[b + IMP] > 0) { if (this.onImpact) this.onImpact(d[b + X], g, d[b + Z], d[b + IMP], this.dby[i]); d[b + LF] = -1; return; }
    d[b + Y] = g; const v = -d[b + VY], heavy = Math.min(1, sz / (4 * (G / 24)));
    if (v > 0.125 * G) {
      d[b + VY] = v * (0.36 - 0.2 * heavy); const fr = 0.62 - 0.12 * heavy; d[b + VX] = d[b + VX] * fr + this.rnd() * v * 0.06; d[b + VZ] = d[b + VZ] * fr + this.rnd() * v * 0.06; const r = Math.max(he, 0.05 * sz) * 1.6; d[b + WX] = d[b + VZ] / r * 0.7 + this.rnd(); d[b + WZ] = -d[b + VX] / r * 0.7 + this.rnd(); d[b + WY] *= 0.5;
      const kd = this.dvar.array[i * 2 + 1]; if (kd === SHARD.masonry && v > 0.3 * G) { if (this.dgen[i] > 0) this.shatter(i, v); if (sz > 1.1 && this.thudT <= 0) { this.thudT = 0.05; if (this.onThud) this.onThud(d[b + X], gr, d[b + Z], sz, v); } }
    } else {
      const k = Math.exp(-7 * dt), q = 1 - Math.exp(-9 * dt), H = Math.PI / 2; d[b + VY] = 0; d[b + VX] *= k; d[b + VZ] *= k; d[b + WX] *= k; d[b + WY] *= k; d[b + WZ] *= k; const tx = Math.round(d[b + RX] / Math.PI) * Math.PI, tz = this.dstr[i * 3 + 1] < 0.8 ? Math.round(d[b + RZ] / Math.PI) * Math.PI : Math.round(d[b + RZ] / H) * H;
      d[b + RX] += (tx - d[b + RX]) * q; d[b + RZ] += (tz - d[b + RZ]) * q; d[b + Y] = gr + this.halfH(i); if (Math.abs(tx - d[b + RX]) + Math.abs(tz - d[b + RZ]) < 0.12 && Math.hypot(d[b + VX], d[b + VZ]) < 0.02 * G) this.drest[i] = 1;
    }
  }
  /* a block that hits hard goes to pieces: it loses a third of its size and throws two or three parts */
  shatter(i, v) {
    const d = this.dd, b = i * DS, sz = d[b + SZ], gen = --this.dgen[i], c = this.dcol, n = sz > 2 ? 3 : 2; d[b + SZ] = sz * 0.68; const col = (Math.round(255 * Math.min(1, c[i * 3] ** 0.4545)) << 16) | (Math.round(255 * Math.min(1, c[i * 3 + 1] ** 0.4545)) << 8) | Math.round(255 * Math.min(1, c[i * 3 + 2] ** 0.4545));
    for (let q = 0; q < n; q++) { const a = Math.random() * TAU, sp = v * (0.12 + 0.22 * Math.random()); _shO.vx = d[b + VX] + Math.cos(a) * sp; _shO.vy = v * (0.14 + 0.2 * Math.random()); _shO.vz = d[b + VZ] + Math.sin(a) * sp; _shO.life = Math.max(2, d[b + LF] * (0.7 + 0.3 * Math.random())); _shO.gen = gen > 0 && sz > 2.2 ? gen : 0; _shS[1] = 0.45 + 0.5 * Math.random(); _shS[2] = 0.7 + 0.6 * Math.random(); this.addDebris(d[b + X] + Math.cos(a) * sz * 0.3, d[b + Y] + sz * 0.1, d[b + Z] + Math.sin(a) * sz * 0.3, sz * (0.32 + 0.26 * Math.random()), col, _shO); }
    if (sz > 0.8) this.dust(d[b + X], d[b + Y], d[b + Z], sz * 0.75, 1, 0xb4aa98, 0.4);
  }
  /* ---- BREAK ---- the dust front of a collapse: it runs along the open ground (the way is measured in 24 directions, a wall stops it and sends it up), rolls on for `R` metres, billows,
     and thins out over several seconds. One light call: the puffs are let go a few at a time (tickFronts). */
  front(x, y, z, R, power = 1, col = 0xb2aca0) {
    if (this.fronts.length >= 5) return; const N = 24, f = { x, y, z, R, col, t: 0, e: 0, n: Math.round((44 + 76 * power) * (this.mobile ? 0.55 : 1)), k: 0, dur: 0.7 + 0.5 * power, d: new Float32Array(N) }, C = this.city, st = Math.max(1.5, R / 26);
    for (let i = 0; i < N; i++) { const a = (i / N) * TAU, c = Math.cos(a), s = Math.sin(a); let q = R * 0.3; if (C && C.solidAt) { for (; q < R; q += st) if (C.solidAt(x + c * q, y + 2, z + s * q)) break; } else q = R; f.d[i] = Math.min(R, q); }
    this.fronts.push(f);
  }
  tickFronts(dt) {
    for (let j = this.fronts.length - 1; j >= 0; j--) {
      const f = this.fronts[j]; f.t += dt; const want = Math.min(f.n, Math.ceil(f.n * Math.min(1, f.t / f.dur) ** 0.7));
      for (; f.k < want; f.k++) {
        if (this.k < 1 && Math.random() > this.k) continue; const q = f.k * 7 % 24, a = ((q + this.rnd() * 0.45) / 24) * TAU, c = Math.cos(a), s = Math.sin(a), D = f.d[q], open = D > f.R * 0.75, r0 = f.R * (0.1 + 0.12 * Math.random()), far = Math.max(0.1 * f.R, D * (0.45 + 0.55 * Math.random()) - r0), dr = 0.75, life = 4.5 + 3.5 * Math.random(), s1 = Math.min(34, f.R * (open ? 0.42 : 0.36)) * (0.75 + 0.5 * Math.random()), px = f.x + c * r0, pz = f.z + s * r0, gy = this.gyAt(px, pz);
        this.sm.hug[this.sm.lit(this.sm.spawn(px, Math.max(gy, f.y) + s1 * 0.12, pz, c * far * dr * 1.15, (open ? 0.012 : 0.05) * f.R * (0.5 + Math.random()), s * far * dr * 1.15, life, s1 * 0.34, s1 * 1.2, setC(_c0, f.col, 1.2), setC(_c1, f.col, 0), 0, dr), Math.max(gy, f.y - 0.3 * f.R))] = 1;
      }
      if (f.k >= f.n) { this.fronts[j] = this.fronts[this.fronts.length - 1]; this.fronts.pop(); }
    }
  }
  /* the column that climbs out of a collapse */
  column(x, y, z, size, H, n = 12, col = 0xada699) { n = this.nn(n); for (let i = 0; i < n; i++) this.sm.lit(this.sm.spawn(x + this.rnd() * size * 0.45, y + Math.random() * H * 0.6, z + this.rnd() * size * 0.45, this.rnd() * size * 0.08, H * (0.14 + 0.3 * Math.random()), this.rnd() * size * 0.08, 5 + 4 * Math.random(), size * 0.5, size * (1.25 + 0.6 * Math.random()), setC(_c0, col, 1.2), setC(_c1, col, 0), 0.02, 0.55), y); }
  /* ---- BREAK ---- panes that burst: splinters let go over a stretch of facade (half width hw along the wall, half height hh, outward direction nx, nz), they flash as they turn, some lie on the street for a while */
  glassFall(x, y, z, nx, nz, hw, hh, n = 10, size = 0.35) {
    n = this.nn(n); for (let i = 0; i < n; i++) {
      const u = this.rnd() * hw, v = this.rnd() * hh, sp = 1 + Math.random() * 5, c = Math.random() < 0.5 ? 0x5d7f8c : 0x3d5f70; _glO.vx = nx * sp + this.rnd() * 1.6; _glO.vy = Math.random() * 2.5; _glO.vz = nz * sp + this.rnd() * 1.6; _glO.life = 3.5 + Math.random() * 4;
      this.addDebris(x - nz * u + nx * 0.3, y + v, z + nx * u + nz * 0.3, size * (0.45 + Math.random() * 0.9), c, _glO);
      if (i % 3 === 0) this.add.spawn(x - nz * u + nx * 0.4, y + v, z + nx * u + nz * 0.4, _glO.vx, _glO.vy, _glO.vz, 0.5 + Math.random() * 0.9, size * 0.8, size * 0.15, setC(_c0, 0xe8f6ff, 0.6, 0.4 + 0.8 * DU.uLit.value.r), setC(_c1, 0xbfe0f4, 0, 1), 24, 0.1);
    }
  }
  /* the light on dust, from the world's own sun and sky (four times a second), and where the hero is on screen */
  dustLight(world) {
    const W = world, L = DU.uLit.value, S = DU.uShade.value; if (!W || !W.sun || !W.hemi || W.mode === 'space') { L.setRGB(1, 1, 1); S.setRGB(0.62, 0.62, 0.64); DU.uAmb.value.setRGB(1, 1, 1); return; }
    const h = W.hemi.color, hi = W.hemi.intensity, s = W.sun.color, si = W.sun.intensity, m = (h.r + h.g + h.b) / 3, nt = clamp((si - 1) / 2, 0.19, 1) /* by night there is little light to catch */, k = 0.62 * Math.min(hi, 0.8) * nt; S.setRGB((h.r * 0.55 + m * 0.45) * k * 1.15, (h.g * 0.55 + m * 0.45) * k * 1.05, (h.b * 0.55 + m * 0.45) * k); const a = si * nt; S.r += s.r * a * 0.07; S.g += s.g * a * 0.07; S.b += s.b * a * 0.07; const q = (s.r + s.g + s.b) / 3, w = 0.3 * a, d = 0.25; /* the haze of the street takes some colour out of a low sun */ L.setRGB(S.r + (s.r * (1 - d) + q * d) * w, S.g + (s.g * (1 - d) + q * d) * w, S.b + (s.b * (1 - d) + q * d) * w); if (W.sunDir) this._sd = W.sunDir;
    const A = DU.uAmb.value, f = WEATHER.flash; A.setRGB(Math.min(1, S.r + L.r * 0.4), Math.min(1, S.g + L.g * 0.4), Math.min(1, S.b + L.b * 0.4)); if (f > 0.01) { S.r += f; S.g += f; S.b += f * 1.1; }
  }
  /** called by the game right before a frame is drawn: sorts, caps and writes the puffs (js/smoke_draw.js). post: the frame has a pass behind the scene that can read its depth */
  frame(cam, G) {
    this.game = G; this.rays.frame(G); cam.updateMatrixWorld(); const e = cam.matrixWorldInverse.elements, D = this._sd, V = DU.uSunV.value, F = G.scene && G.scene.fog, sp = G.world && G.world.mode === 'space', post = !!(G.smokePass && G.smokePass.ready);
    DU.uUpV.value.set(e[4], e[5], e[6]); if (D) V.set(e[0] * D.x + e[4] * D.y + e[8] * D.z, e[1] * D.x + e[5] * D.y + e[9] * D.z, e[2] * D.x + e[6] * D.y + e[10] * D.z); DU.uTime.value = this.t; DU.uPx.value = cam.projectionMatrix.elements[5] * this.H * 0.5; if (!post) DU.uShOn.value = 0;
    if (F && F.density && !sp) { DU.uFogC.value.copy(F.color); DU.uFogD.value = F.density; } else DU.uFogD.value = 0;
    this.pools || (this.pools = [this.norm, this.sm, this.add]); const o = this._fo || (this._fo = {}); o.cam = cam; o.hero = this.heroOf ? this.heroOf() : null; o.post = post; o.quality = G.quality; o.sun = D && !sp ? D : null; this.draw.frame(this.pools, o);
  }
  /* what moves the puffs besides the wind: bodies that pass through them drag them along and push them apart; a front of dust that meets a wall climbs it and spreads along it */
  stir(dt) {
    const G = this.game, ms = G && G.monsters, C = this.city; if (!ms) return; this._st = ((this._st || 0) + 1) & 3; const q = this._st;
    for (let pi = 0; pi < 2; pi++) { const P = pi ? this.sm : this.norm, { life, gd, pos, vel, size } = P;
      for (let i = 0; i < P.cap; i++) { if (life[i] <= 0 || gd[i * 3 + 1] < 0.5) continue; const o = i * 3;
        for (let m = 0; m < ms.length; m++) { const b = ms[m]; if (!b.alive) continue; const R = b.R, dx = pos[o] - b.x, dy = pos[o + 1] - b.y - R, dz = pos[o + 2] - b.z, rr = 1.5 * R + size[i] * 0.3, d2 = dx * dx + dz * dz; if (d2 > rr * rr || dy > 1.6 * R || dy < -1.4 * R) continue; const v = Math.hypot(b.vx || 0, b.vz || 0); if (v < 0.15 * R) continue; const d = Math.sqrt(d2) + 1e-4, w = (1 - d / rr) * Math.min(1, dt * 5), p = v * 0.45 / d; vel[o] += ((b.vx || 0) * 0.65 + dx * p - vel[o]) * w; vel[o + 2] += ((b.vz || 0) * 0.65 + dz * p - vel[o + 2]) * w; vel[o + 1] += v * 0.12 * w; }
        if (P.hug[i] && (i & 3) === q && C && C.solidAt) { const vx = vel[o], vz = vel[o + 2], v = Math.hypot(vx, vz); if (v > 0.4) { const L = size[i] * 0.22 + v * 0.12, y = Math.max(pos[o + 1], gd[o] + 1.5), X = vx / v * L, Z = vz / v * L; if (C.solidAt(pos[o] + X, y, pos[o + 2] + Z)) { const a = C.solidAt(pos[o] + X, y, pos[o + 2]), c = C.solidAt(pos[o], y, pos[o + 2] + Z); if (a) vel[o] *= -0.12; if (c) vel[o + 2] *= -0.12; if (!a && !c) { vel[o] *= 0.4; vel[o + 2] *= 0.4; } vel[o + 1] += v * 0.42; } } } }
    }
  }
  update(dt, world, city, groundFn) {
    this.rays.update(dt); this.gfn = groundFn; this.city = city; this.thudT -= dt; if ((this._dlT = (this._dlT || 0) - dt) <= 0) { this._dlT = 0.25; this.dustLight(world); } if (this.fronts.length) this.tickFronts(dt); this.breakup.update(dt);
    this.t += dt; { const w = WEATHER.wind, k = 9 * UNIT.u, wx = w.x * k, wz = w.y * k; this.norm.update(dt, wx, wz, this.t); this.add.update(dt, wx, wz, this.t); this.sm.update(dt, wx, wz, this.t); } this.stir(dt); this.tickBlast(dt); this.env.update(dt); this.marks.update(dt);
    const M = this.debrisMesh, d = this.dd, col = this.dcol, str = this.dstr, me = M.instanceMatrix.array, ce = M.instanceColor ? M.instanceColor.array : null;
    for (let i = this.dn - 1; i >= 0; i--) {
      const b = i * DS; d[b + LF] -= dt; const to = this.dto[i];
      if (to) {
        const t = d[b + HT] += dt / d[b + HD], u = t < 1 ? t : 1, eu = u * u, mp = to.mouthPos;
        d[b + X] = d[b + SX0] + (mp.x - d[b + SX0]) * eu; d[b + Y] = d[b + SY0] + (mp.y - d[b + SY0]) * eu + Math.sin(u * Math.PI) * d[b + SZ]; d[b + Z] = d[b + SZ0] + (mp.z - d[b + SZ0]) * eu;
        d[b + RX] += d[b + WX] * dt * 3; d[b + RY] += d[b + WY] * dt * 3; if (u >= 1) { this.killDebris(i); continue; }
      } else {
        if (d[b + IMP] < 0) { if (d[b + LF] <= 0) this.killDebris(i); continue; }   // a husk: stays put
        this.fall(i, dt, groundFn);   /* ---- BREAK ---- */
        if (d[b + LF] <= 0) { this.killDebris(i); continue; }
      }
    }
    const n = this.dn; let o = 0;
    for (let i = 0; i < n; i++) {
      const b = i * DS, a = Math.cos(d[b + RX]), s = Math.sin(d[b + RX]), c = Math.cos(d[b + RY]), dd = Math.sin(d[b + RY]), e = Math.cos(d[b + RZ]), f = Math.sin(d[b + RZ]), ae = a * e, af = a * f, be = s * e, bf = s * f;
      const to = this.dto[i]; let sc = d[b + SZ]; if (to) { const u = d[b + HT] < 1 ? d[b + HT] : 1; sc *= 1 - u * u * 0.9; } else if (!this.drest[i] || this.dvar.array[i * 2 + 1] > 1.5) sc *= Math.min(1, d[b + LF] * 0.8);   /* rubble that lies still sinks instead of shrinking */
      const sx = sc * str[i * 3], sy = sc * str[i * 3 + 1], sz = sc * str[i * 3 + 2];
      me[o] = c * e * sx; me[o + 1] = (af + be * dd) * sx; me[o + 2] = (bf - ae * dd) * sx; me[o + 3] = 0;
      me[o + 4] = -c * f * sy; me[o + 5] = (ae - bf * dd) * sy; me[o + 6] = (be + af * dd) * sy; me[o + 7] = 0;
      me[o + 8] = dd * sz; me[o + 9] = -s * c * sz; me[o + 10] = a * c * sz; me[o + 11] = 0;
      me[o + 12] = d[b + X]; me[o + 13] = d[b + Y]; me[o + 14] = d[b + Z]; me[o + 15] = 1; o += 16;
      if (ce) { ce[i * 3] = col[i * 3]; ce[i * 3 + 1] = col[i * 3 + 1]; ce[i * 3 + 2] = col[i * 3 + 2]; }
    }
    M.count = n; M.instanceMatrix.needsUpdate = true; if (M.instanceColor) M.instanceColor.needsUpdate = true; if (n) this.dvar.needsUpdate = true;
    this.shake = Math.max(0, this.shake - dt * 1.6);
  }
  burstDebris(x, y, z, size, count, cols, spread = 6, to = null, kind = 0) {
    count = this.nn(count); const f = sm(size);
    for (let i = 0; i < count; i++) {
      const c = cols[(Math.random() * cols.length) | 0]; const a = Math.random() * TAU, sp = Math.random() * spread * f;
      this.addDebris(x + this.rnd() * size, y + this.rnd() * size * 0.6, z + this.rnd() * size, size * (0.12 + Math.random() * 0.25), c, { vx: Math.cos(a) * sp, vy: (2 + Math.random() * spread) * f, vz: Math.sin(a) * sp, to, dur: 0.3 + Math.random() * 0.35, kind });
    }
  }
}
