import * as THREE from 'three';
import { makeSpriteTexture } from './textures.js';
import { clamp, lerp, TAU } from './util.js';
import { PLAT, SEA } from './world.js';
import { EnvFX } from './envfx.js';
import { Marks } from './fx_marks.js';

const PVERT = `
attribute float aSize; attribute vec4 aColor; varying vec4 vColor; uniform float uScale;
void main(){ vColor = aColor; vec4 mv = modelViewMatrix*vec4(position,1.); gl_Position = projectionMatrix*mv; gl_PointSize = clamp(aSize*uScale/max(-mv.z,0.1), 0., 400.); }`;
const PFRAG = `
uniform sampler2D uMap; uniform float uFogDen; uniform vec3 uFogCol; uniform float uAdd; varying vec4 vColor;
void main(){ vec4 t = texture2D(uMap, gl_PointCoord); vec4 c = vColor*t; if(c.a<0.004) discard; gl_FragColor = c; }`;

class Pool {
  constructor(parent, cap, additive, tex) {
    this.cap = cap; this.n = 0; this.head = 0;
    this.pos = new Float32Array(cap * 3); this.col = new Float32Array(cap * 4); this.size = new Float32Array(cap);
    this.vel = new Float32Array(cap * 3); this.life = new Float32Array(cap); this.max = new Float32Array(cap); this.g = new Float32Array(cap); this.drag = new Float32Array(cap);
    this.s0 = new Float32Array(cap); this.s1 = new Float32Array(cap); this.c0 = new Float32Array(cap * 4); this.c1 = new Float32Array(cap * 4);
    const geo = new THREE.BufferGeometry();
    this.pa = new THREE.BufferAttribute(this.pos, 3).setUsage(THREE.DynamicDrawUsage); this.ca = new THREE.BufferAttribute(this.col, 4).setUsage(THREE.DynamicDrawUsage); this.sa = new THREE.BufferAttribute(this.size, 1).setUsage(THREE.DynamicDrawUsage);
    geo.setAttribute('position', this.pa); geo.setAttribute('aColor', this.ca); geo.setAttribute('aSize', this.sa);
    this.mat = new THREE.ShaderMaterial({ uniforms: { uMap: { value: tex }, uScale: { value: 600 }, uAdd: { value: additive ? 1 : 0 } }, vertexShader: PVERT, fragmentShader: PFRAG, transparent: true, depthWrite: false, blending: additive ? THREE.AdditiveBlending : THREE.NormalBlending });
    this.points = new THREE.Points(geo, this.mat); this.points.frustumCulled = false; this.points.renderOrder = 5; parent.add(this.points);
    for (let i = 0; i < cap; i++) { this.life[i] = 0; this.size[i] = 0; this.pos[i * 3 + 1] = -9999; }
  }
  spawn(x, y, z, vx, vy, vz, life, s0, s1, c0, c1, g, drag) {
    const i = this.head; this.head = (this.head + 1) % this.cap;
    this.pos[i * 3] = x; this.pos[i * 3 + 1] = y; this.pos[i * 3 + 2] = z; this.vel[i * 3] = vx; this.vel[i * 3 + 1] = vy; this.vel[i * 3 + 2] = vz;
    this.life[i] = life; this.max[i] = life; this.s0[i] = s0; this.s1[i] = s1; this.g[i] = g; this.drag[i] = drag;
    for (let k = 0; k < 4; k++) { this.c0[i * 4 + k] = c0[k]; this.c1[i * 4 + k] = c1[k]; }
  }
  update(dt) {
    const { pos, vel, life, max, col, size, c0, c1, s0, s1, g, drag } = this;
    for (let i = 0; i < this.cap; i++) {
      if (life[i] <= 0) { if (size[i] !== 0) size[i] = 0; continue; }
      life[i] -= dt; if (life[i] <= 0) { size[i] = 0; continue; }
      const u = 1 - life[i] / max[i]; const dr = Math.exp(-drag[i] * dt);
      vel[i * 3] *= dr; vel[i * 3 + 1] = vel[i * 3 + 1] * dr - g[i] * dt; vel[i * 3 + 2] *= dr;
      pos[i * 3] += vel[i * 3] * dt; pos[i * 3 + 1] += vel[i * 3 + 1] * dt; pos[i * 3 + 2] += vel[i * 3 + 2] * dt;
      size[i] = s0[i] + (s1[i] - s0[i]) * u;
      for (let k = 0; k < 4; k++) col[i * 4 + k] = c0[i * 4 + k] + (c1[i * 4 + k] - c0[i * 4 + k]) * u;
    }
    this.pa.needsUpdate = true; this.ca.needsUpdate = true; this.sa.needsUpdate = true;
  }
}
// ---- SMALL START ---- similarity factor for effect sizes below 0.4 m (1 at and above it, so every effect the old game made is untouched): the absolute-metre terms of an effect (gravity, drift speed,
// the fixed 0.1 m spark core, debris spread) scale with it, so the pop of a 10 cm creature eating a 10 cm crab is a small pop on the same timeline, not a spray that falls through the floor or a cloud that climbs 10 m
const sm = (size) => (size >= 0.4 ? 1 : Math.max(0.04, size / 0.4));
const rgba = (hex, a = 1, m = 1) => { const c = new THREE.Color(hex); return [c.r * m, c.g * m, c.b * m, a]; };
// shared scratch colours for the hot paths below (the existing helpers allocate small arrays per particle; the new ones reuse these)
const _c0 = [0, 0, 0, 0], _c1 = [0, 0, 0, 0], _tc = new THREE.Color();
const setC = (a, hex, al, m = 1) => { _tc.set(hex); a[0] = _tc.r * m; a[1] = _tc.g * m; a[2] = _tc.b * m; a[3] = al; return a; };

// debris record layout (Float32 stride DS): position, velocity, euler, spin, size, life, homing t / dur, start pos, impact radius
const DS = 20, X = 0, Y = 1, Z = 2, VX = 3, VY = 4, VZ = 5, RX = 6, RY = 7, RZ = 8, WX = 9, WY = 10, WZ = 11, SZ = 12, LF = 13, HT = 14, HD = 15, SX0 = 16, SY0 = 17, SZ0 = 18, IMP = 19;

export class FX {
  // Q (optional): the quality record of the Game (Q.fpsCap -> phone tier: half the particle / debris / decal budget)
  constructor(scene, Q) {
    this.mobile = !!(Q && Q.fpsCap); this.k = this.mobile ? 0.5 : 1;
    this.group = new THREE.Group(); scene.add(this.group);
    const soft = makeSpriteTexture('soft'), puff = makeSpriteTexture('puff');
    this.norm = new Pool(this.group, this.mobile ? 4200 : 7000, false, puff); this.add = new Pool(this.group, this.mobile ? 3000 : 5000, true, soft);
    this.sm = new Pool(this.group, this.mobile ? 600 : 1400, false, puff);     // long-lived smoke columns (kept apart so dust bursts never evict them)
    // debris boxes (pooled structure-of-arrays: no per-chunk objects)
    this.dcap = this.mobile ? 1300 : 2600; const g = new THREE.BoxGeometry(1, 1, 1);
    this.debrisMesh = new THREE.InstancedMesh(g, new THREE.MeshStandardMaterial({ roughness: 0.85, metalness: 0.05 }), this.dcap); this.debrisMesh.count = 0; this.debrisMesh.frustumCulled = false; this.debrisMesh.castShadow = !this.mobile;
    this.debrisMesh.setColorAt(0, new THREE.Color(1, 1, 1)); this.group.add(this.debrisMesh);
    this.dn = 0; this.dd = new Float32Array(this.dcap * DS); this.dcol = new Float32Array(this.dcap * 3); this.dstr = new Float32Array(this.dcap * 3); this.dg = new Float32Array(this.dcap).fill(24); /* gravity of each piece, units/s^2 */ this.dto = new Array(this.dcap).fill(null); this.dby = new Array(this.dcap).fill(null);
    this.onImpact = null; // (x, y, z, radius, culprit) -> void, set by Destruction: thrown chunks that land
    this.shake = 0; this.shakeT = 0; this.world = null; this.city = null;
    this.env = new EnvFX(this.group, { mobile: this.mobile, k: this.k }); this.marks = new Marks(this.group, { mobile: this.mobile });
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
    const B = this.env.blocks, bm = B.instanceMatrix.array, bc = B.instanceColor.array;
    for (let i = 0; i < B.count; i++) { const o = i * 16, sx = Math.hypot(bm[o], bm[o + 1], bm[o + 2]); if (!(sx > 0)) continue; const n = this.dn; this.addDebris(bm[o + 12], bm[o + 13], bm[o + 14], sx, 0xffffff, { vx: this.rnd() * 2, vy: 0, vz: this.rnd() * 2, life: 3 + Math.random() * 2, stretch: [1, Math.hypot(bm[o + 4], bm[o + 5], bm[o + 6]) / sx, Math.hypot(bm[o + 8], bm[o + 9], bm[o + 10]) / sx] }); if (this.dn === n) break; this.dcol.set(bc.subarray(i * 3, i * 3 + 3), n * 3); }
    this.env.clearBlocks();
    for (const p of [this.norm, this.add, this.sm]) { for (const a of [p.pos, p.vel, p.size, p.s0, p.s1, p.g]) if (a) for (let i = 0; i < a.length; i++) a[i] *= K; if (O) { const a = p.pos; for (let i = 0; i + 2 < a.length; i += 3) { a[i] += ox; a[i + 1] += oy; a[i + 2] += oz; } } for (const a of [p.pa, p.sa]) if (a) a.needsUpdate = true; }
    const d = this.dd; for (let i = 0; i < this.dn; i++) { const b = i * DS; for (const j of [X, SX0]) { d[b + j] = d[b + j] * K + ox; d[b + j + 1] = d[b + j + 1] * K + oy; d[b + j + 2] = d[b + j + 2] * K + oz; } d[b + VX] *= K; d[b + VY] *= K; d[b + VZ] *= K; d[b + SZ] *= K; if (d[b + IMP] > 0) d[b + IMP] *= K; this.dg[i] *= K; }
    for (const s of this.marks.arcs) { s.mesh.position.multiplyScalar(K); if (O) s.mesh.position.add(O); s.mesh.scale.multiplyScalar(K); }
    this.env.rescale(K, O);
  }
  setScale(h, fov) { const s = (h * 0.5) / Math.tan((fov * Math.PI) / 360); this.norm.mat.uniforms.uScale.value = s; this.add.mat.uniforms.uScale.value = s; this.sm.mat.uniforms.uScale.value = s; }
  setBudget(k) { this.k = k; this.env.setBudget(k); }
  addShake(a) { this.shake = Math.min(1.6, Math.max(this.shake, a)); }
  rnd() { return Math.random() * 2 - 1; }
  nn(n) { return this.k >= 1 ? n : Math.max(1, Math.round(n * this.k)); }
  dust(x, y, z, size = 2, n = 6, col = 0xb8ae9c, up = 1) {
    n = this.nn(n);
    for (let i = 0; i < n; i++) { const a = Math.random() * TAU, sp = Math.random() * size * 1.2; this.norm.spawn(x + this.rnd() * size * 0.4, y + Math.random() * size * 0.3, z + this.rnd() * size * 0.4, Math.cos(a) * sp, (0.3 + Math.random()) * size * 0.6 * up, Math.sin(a) * sp, 1.2 + Math.random() * 1.4, size * 0.6, size * 2.0, rgba(col, 0.55), rgba(col, 0), 0.2, 1.4); }
  }
  smoke(x, y, z, size = 2, n = 3, col = 0x333333) { n = this.nn(n); const f = Math.min(1, size / 0.7); for (let i = 0; i < n; i++) this.norm.spawn(x + this.rnd() * size * 0.3, y, z + this.rnd() * size * 0.3, this.rnd() * 0.6 * f, (2 + Math.random() * 2) * f, this.rnd() * 0.6 * f, 2.2 + Math.random() * 1.5, size * 0.5, size * 2.2, rgba(col, 0.6), rgba(col, 0), -0.3 * f, 0.5); }
  spray(x, y, z, size = 1, n = 10, up = 1) { n = this.nn(n); const f = sm(size); for (let i = 0; i < n; i++) { const a = Math.random() * TAU, sp = Math.random() * size * 2.5; this.norm.spawn(x + this.rnd() * size * 0.3, y, z + this.rnd() * size * 0.3, Math.cos(a) * sp, (2 + Math.random() * 3) * size * up, Math.sin(a) * sp, 0.9 + Math.random() * 0.7, size * 0.35, size * 0.9, rgba(0xeaf6ff, 0.8), rgba(0xeaf6ff, 0), 9.8 * f, 0.6); } }
  sparks(x, y, z, size = 1, n = 8, col = 0xffc060) { n = this.nn(n); const f = sm(size); for (let i = 0; i < n; i++) this.add.spawn(x, y, z, this.rnd() * 6 * size, (1 + Math.random() * 5) * size, this.rnd() * 6 * size, 0.5 + Math.random() * 0.7, 0.25 * size + 0.1 * f, 0.05 * f, rgba(col, 1, 1.6), rgba(0xff4010, 0), 9 * f, 0.4); }
  fire(x, y, z, size = 1, n = 2) { n = this.nn(n); const f = sm(size); for (let i = 0; i < n; i++) this.add.spawn(x + this.rnd() * size * 0.4, y, z + this.rnd() * size * 0.4, this.rnd() * 0.8 * f, (1.5 + Math.random() * 2.5) * size, this.rnd() * 0.8 * f, 0.5 + Math.random() * 0.5, size * 1.0, size * 0.3, rgba(0xffb040, 0.9, 1.5), rgba(0xff3010, 0), -0.5, 0.3); }
  glow(x, y, z, size, life, col, m = 1.5) { this.add.spawn(x, y, z, 0, 0, 0, life, size, size * 1.6, rgba(col, 0.9, m), rgba(col, 0, m), 0, 0); }
  flash(x, y, z, size = 4, col = 0xfff0c0) { this.add.spawn(x, y, z, 0, 0, 0, 0.25, size, size * 2.5, rgba(col, 1, 2), rgba(col, 0, 1), 0, 0); }
  ring(x, y, z, size, col = 0xffffff, life = 0.7) { const n = this.nn(28), r0 = Math.min(0.3, size * 0.1); for (let i = 0; i < n; i++) { const a = (i / n) * TAU; this.add.spawn(x + Math.cos(a) * r0, y, z + Math.sin(a) * r0, Math.cos(a) * size * 1.6, 0.1, Math.sin(a) * size * 1.6, life, size * 0.14 * (28 / n) ** 0.5, size * 0.08, rgba(col, 0.85, 1.3), rgba(col, 0, 1), 0, 1.5); } }
  beam(x, y, z, dx, dy, dz, size, col) { this.add.spawn(x, y, z, dx, dy, dz, 0.45, size * 0.55, size * 1.5, rgba(col, 0.85, 1.6), rgba(0x2060ff, 0, 1), 0, 0.2); }

  // ---------- environment effects (new) ----------
  // size scale of an effect for a monster of radius R (1 at R <= 4, 12 at R >= 48)
  sc(R) { return clamp(R / 4, 1, 12); }
  // long-lived dark smoke column puffs (the Fires system calls this a few times a second per fire)
  smokeCol(x, y, z, size = 2, n = 1, col = 0x2a2826, life = 6) {
    n = this.nn(n); for (let i = 0; i < n; i++) this.sm.spawn(x + this.rnd() * size * 0.3, y, z + this.rnd() * size * 0.3, this.rnd() * 0.5 + 0.4, (2.2 + Math.random() * 2.2) * Math.min(3, 0.5 + size * 0.25), this.rnd() * 0.5, life * (0.8 + Math.random() * 0.5), size * 0.5, size * 3.4, setC(_c0, col, 0.62), setC(_c1, col, 0), -0.12, 0.38);
  }
  // settling dust haze after a collapse / blast: huge, faint, very long-lived puffs that drift and sink (shares the long-life pool, cheap: 2-6 sprites per event)
  haze(x, y, z, size = 8, n = 3, col = 0xb4aa98) {
    n = this.nn(n); for (let i = 0; i < n; i++) this.sm.spawn(x + this.rnd() * size * 0.6, y + Math.random() * size * 0.25, z + this.rnd() * size * 0.6, this.rnd() * 0.9, 0.3 + Math.random() * 0.9, this.rnd() * 0.9, 9 + Math.random() * 6, size * 0.8, size * 2.1, setC(_c0, col, 0.2), setC(_c1, col, 0), 0.05, 0.5);
  }
  // big flames (burning building, wreck)
  flame(x, y, z, size = 1.5, n = 2) {
    n = this.nn(n); for (let i = 0; i < n; i++) this.add.spawn(x + this.rnd() * size * 0.5, y, z + this.rnd() * size * 0.5, this.rnd() * 0.6, (1.8 + Math.random() * 2.6) * Math.min(2.2, 0.6 + size * 0.3), this.rnd() * 0.6, 0.6 + Math.random() * 0.6, size * 1.1, size * 0.25, setC(_c0, 0xffa030, 0.85, 1.5), setC(_c1, 0xff2a08, 0, 1), -0.4, 0.3);
  }
  // expanding fireball: bright core + radial embers + a smoke head
  fireball(x, y, z, R) {
    this.flash(x, y + R * 0.2, z, R * 2.4, 0xfff0c0); this.add.spawn(x, y + R * 0.4, z, 0, R * 0.4, 0, 0.9, R * 1.4, R * 3.2, setC(_c0, 0xffb050, 0.95, 1.8), setC(_c1, 0xff3010, 0, 1), -0.6, 0.5);
    const n = this.nn(14); for (let i = 0; i < n; i++) { const a = Math.random() * TAU, e = Math.random() * 1.1 - 0.1, sp = R * (2 + Math.random() * 3), ch = Math.cos(e); this.add.spawn(x, y + R * 0.3, z, Math.cos(a) * ch * sp, Math.sin(e) * sp * 1.2, Math.sin(a) * ch * sp, 0.55 + Math.random() * 0.6, R * 0.9, R * 0.3, setC(_c0, 0xffc060, 0.9, 1.6), setC(_c1, 0xff3a10, 0, 1), -0.2, 1.8); }
    this.smokeCol(x, y + R * 0.7, z, R * 1.1, 3, 0x2c2a28, 5);
  }
  // wind streak (tail whirl, dash): a short bright additive smear moving with the given velocity
  streak(x, y, z, vx, vy, vz, size = 0.6, life = 0.35, col = 0xffffff) { this.add.spawn(x, y, z, vx, vy, vz, life, size, size * 0.35, setC(_c0, col, 0.5, 1.2), setC(_c1, col, 0, 1), 0, 0.6); }
  // leaves / green motes rising (Verdant Skin)
  leaf(x, y, z, size = 0.5, n = 3, up = 1) {
    n = this.nn(n); for (let i = 0; i < n; i++) this.norm.spawn(x + this.rnd() * size, y + Math.random() * size * 0.5, z + this.rnd() * size, this.rnd() * 1.2, (1.2 + Math.random() * 2) * up, this.rnd() * 1.2, 1.3 + Math.random() * 1.1, size * 0.28, size * 0.14, setC(_c0, Math.random() < 0.5 ? 0x7ad85a : 0xa6e870, 0.95), setC(_c1, 0x3f9a2a, 0), 0.3, 0.9);
  }
  glassShards(x, y, z, n = 3, size = 0.3, dx = 0, dz = 0) {
    n = this.nn(n); for (let i = 0; i < n; i++) {
      const a = Math.random() * TAU, sp = 1.5 + Math.random() * 4, c = Math.random() < 0.5 ? 0xbfe3f5 : 0x8ec6e8;
      this.addDebris(x + this.rnd() * size, y + this.rnd() * size, z + this.rnd() * size, size * (0.25 + Math.random() * 0.5), c, { vx: Math.cos(a) * sp + dx, vy: 1 + Math.random() * 3, vz: Math.sin(a) * sp + dz, life: 1.3 + Math.random() * 1.4, stretch: [1, 0.12, 1.6] });
    }
    if (Math.random() < 0.7) this.add.spawn(x, y, z, 0, 0, 0, 0.35, size * 1.8, size * 0.3, setC(_c0, 0xffffff, 0.9, 1.8), setC(_c1, 0xaee0ff, 0, 1), 0, 0);
  }
  shock(x, y, z, R, life = 0.8, col = 0xffe0b0, alpha = 0.6, thick = 0.13) { this.env.ring(x, y, z, R, life, col, alpha, thick, Math.max(0.2, R * 0.04)); }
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
    for (let i = 0; i < n; i++) { const a = a0 + (i / n) * TAU + this.rnd() * 0.25, c = Math.cos(a), s = Math.sin(a), v = R * sp * (0.7 + Math.random() * 0.6); this.norm.spawn(x + c * R * r0, y + R * 0.04 + Math.random() * R * 0.05, z + s * R * r0, c * v, R * 0.06 * Math.random(), s * v, 1.8 + Math.random() * 1.6, R * 0.22, R * 0.62, setC(_c0, col, alpha), setC(_c1, col, 0), -0.02 * R, 1.5); }
  }
  // slow glowing cinders that drift up and wink out (after a burn)
  embers(x, y, z, size = 1, n = 6, col = 0xff9a3c) {
    n = this.nn(n); const f = sm(size); for (let i = 0; i < n; i++) this.add.spawn(x + this.rnd() * size, y + Math.random() * size * 0.3, z + this.rnd() * size, this.rnd() * 0.7 * f, (0.6 + Math.random() * 1.6) * Math.min(2.5, 0.5 + size * 0.3) * f, this.rnd() * 0.7 * f, 1.4 + Math.random() * 1.8, (0.12 + 0.05 * size) * (0.6 + Math.random() * 0.8), 0.03 * f, setC(_c0, col, 1, 1.9), setC(_c1, 0xff3008, 0, 1), -0.25 * f, 0.25);
  }
  // white steam burst (beam on water, quenched fire): fast rising, quickly thinning puffs
  steam(x, y, z, size = 2, n = 4) {
    n = this.nn(n); for (let i = 0; i < n; i++) this.norm.spawn(x + this.rnd() * size * 0.5, y + Math.random() * size * 0.2, z + this.rnd() * size * 0.5, this.rnd() * size * 0.5, (1.6 + Math.random() * 2.2) * Math.min(4, 0.6 + size * 0.35), this.rnd() * size * 0.5, 1.1 + Math.random() * 1.1, size * 0.5, size * 2.4, setC(_c0, 0xf2f8fb, 0.5), setC(_c1, 0xffffff, 0), -0.6, 0.9);
  }
  // directional spray of small chips (a facade being struck, a claw raking the ground)
  chips(x, y, z, size = 1, n = 5, col = 0x9a968c, dx = 0, dz = 0, sp = 6) {
    n = this.nn(n); for (let i = 0; i < n; i++) this.addDebris(x + this.rnd() * size * 0.5, y + Math.random() * size * 0.4, z + this.rnd() * size * 0.5, size * (0.1 + Math.random() * 0.2), col, { vx: dx * sp * (0.5 + Math.random()) + this.rnd() * sp * 0.35, vy: (1.5 + Math.random() * 4) * Math.min(2.5, 0.6 + size * 0.2), vz: dz * sp * (0.5 + Math.random()) + this.rnd() * sp * 0.35, life: 1.6 + Math.random() * 1.6 });
  }
  // a thing that stays where it is put (charred trunk, burnt-out wreck): no physics, shrinks away at the end of its life. stretch = [x, y, z] in units of size, yaw about Y, lean about Z
  husk(x, y, z, size, col, stretch, life = 40, yaw = 0, lean = 0) {
    if (this.dn >= this.dcap * this.k * 0.92) return false; const i = this.dn; this.addDebris(x, y, z, size, col, { vx: 0, vy: 0, vz: 0, life: this.mobile ? life * 0.6 : life, stretch }); if (this.dn === i) return false;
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
    if (this.dn >= this.dcap * this.k - 1) return;
    const i = this.dn++, d = this.dd, b = i * DS; _tc.set(col);
    d[b + X] = x; d[b + Y] = y; d[b + Z] = z; d[b + VX] = o.vx ?? this.rnd() * 6; d[b + VY] = o.vy ?? Math.random() * 6; d[b + VZ] = o.vz ?? this.rnd() * 6;
    d[b + RX] = Math.random() * 6; d[b + RY] = Math.random() * 6; d[b + RZ] = Math.random() * 6; d[b + WX] = this.rnd() * 4; d[b + WY] = this.rnd() * 4; d[b + WZ] = this.rnd() * 4;
    d[b + SZ] = size; d[b + LF] = o.life ?? 5 + Math.random() * 4; d[b + HT] = 0; d[b + HD] = o.dur || 0.5; d[b + SX0] = x; d[b + SY0] = y; d[b + SZ0] = z; d[b + IMP] = o.imp || 0;
    this.dcol[i * 3] = _tc.r; this.dcol[i * 3 + 1] = _tc.g; this.dcol[i * 3 + 2] = _tc.b; const st = o.stretch; this.dstr[i * 3] = st ? st[0] : 1; this.dstr[i * 3 + 1] = st ? st[1] : 1; this.dstr[i * 3 + 2] = st ? st[2] : 1;
    this.dto[i] = o.to || null; this.dby[i] = o.by || null; this.dg[i] = 24;
  }
  killDebris(i) {
    const l = --this.dn; if (i !== l) { const d = this.dd; d.copyWithin(i * DS, l * DS, l * DS + DS); this.dcol[i * 3] = this.dcol[l * 3]; this.dcol[i * 3 + 1] = this.dcol[l * 3 + 1]; this.dcol[i * 3 + 2] = this.dcol[l * 3 + 2]; this.dstr[i * 3] = this.dstr[l * 3]; this.dstr[i * 3 + 1] = this.dstr[l * 3 + 1]; this.dstr[i * 3 + 2] = this.dstr[l * 3 + 2]; this.dto[i] = this.dto[l]; this.dby[i] = this.dby[l]; this.dg[i] = this.dg[l]; }
    this.dto[l] = null; this.dby[l] = null;
  }
  update(dt, world, city, groundFn) {
    this.norm.update(dt); this.add.update(dt); this.sm.update(dt); this.env.update(dt); this.marks.update(dt);
    const M = this.debrisMesh, d = this.dd, col = this.dcol, str = this.dstr, me = M.instanceMatrix.array, ce = M.instanceColor ? M.instanceColor.array : null;
    for (let i = this.dn - 1; i >= 0; i--) {
      const b = i * DS; d[b + LF] -= dt; const to = this.dto[i];
      if (to) {
        const t = d[b + HT] += dt / d[b + HD], u = t < 1 ? t : 1, eu = u * u, mp = to.mouthPos;
        d[b + X] = d[b + SX0] + (mp.x - d[b + SX0]) * eu; d[b + Y] = d[b + SY0] + (mp.y - d[b + SY0]) * eu + Math.sin(u * Math.PI) * d[b + SZ]; d[b + Z] = d[b + SZ0] + (mp.z - d[b + SZ0]) * eu;
        d[b + RX] += d[b + WX] * dt * 3; d[b + RY] += d[b + WY] * dt * 3; if (u >= 1) { this.killDebris(i); continue; }
      } else {
        if (d[b + IMP] < 0) { if (d[b + LF] <= 0) this.killDebris(i); continue; }   // a husk: stays put
        const G = this.dg[i]; d[b + VY] -= G * dt; d[b + X] += d[b + VX] * dt; d[b + Y] += d[b + VY] * dt; d[b + Z] += d[b + VZ] * dt; d[b + RX] += d[b + WX] * dt; d[b + RY] += d[b + WY] * dt; d[b + RZ] += d[b + WZ] * dt;
        const g = groundFn(d[b + X], d[b + Z]) + d[b + SZ] * 0.4;
        if (d[b + Y] < g) {
          if (d[b + IMP] > 0) { if (this.onImpact) this.onImpact(d[b + X], g, d[b + Z], d[b + IMP], this.dby[i]); this.killDebris(i); continue; }
          d[b + Y] = g; if (d[b + VY] < -0.125 * G) { d[b + VY] *= -0.3; d[b + VX] *= 0.6; d[b + VZ] *= 0.6; d[b + WX] *= 0.5; d[b + WY] *= 0.5; d[b + WZ] *= 0.5; } else { d[b + VY] = 0; d[b + VX] *= 0.8; d[b + VZ] *= 0.8; d[b + WX] *= 0.7; d[b + WY] *= 0.7; d[b + WZ] *= 0.7; }
        }
        if (d[b + LF] <= 0) { this.killDebris(i); continue; }
      }
    }
    const n = this.dn; let o = 0;
    for (let i = 0; i < n; i++) {
      const b = i * DS, a = Math.cos(d[b + RX]), s = Math.sin(d[b + RX]), c = Math.cos(d[b + RY]), dd = Math.sin(d[b + RY]), e = Math.cos(d[b + RZ]), f = Math.sin(d[b + RZ]), ae = a * e, af = a * f, be = s * e, bf = s * f;
      const to = this.dto[i]; let sc = d[b + SZ]; if (to) { const u = d[b + HT] < 1 ? d[b + HT] : 1; sc *= 1 - u * u * 0.9; } else sc *= Math.min(1, d[b + LF] * 0.8);
      const sx = sc * str[i * 3], sy = sc * str[i * 3 + 1], sz = sc * str[i * 3 + 2];
      me[o] = c * e * sx; me[o + 1] = (af + be * dd) * sx; me[o + 2] = (bf - ae * dd) * sx; me[o + 3] = 0;
      me[o + 4] = -c * f * sy; me[o + 5] = (ae - bf * dd) * sy; me[o + 6] = (be + af * dd) * sy; me[o + 7] = 0;
      me[o + 8] = dd * sz; me[o + 9] = -s * c * sz; me[o + 10] = a * c * sz; me[o + 11] = 0;
      me[o + 12] = d[b + X]; me[o + 13] = d[b + Y]; me[o + 14] = d[b + Z]; me[o + 15] = 1; o += 16;
      if (ce) { ce[i * 3] = col[i * 3]; ce[i * 3 + 1] = col[i * 3 + 1]; ce[i * 3 + 2] = col[i * 3 + 2]; }
    }
    M.count = n; M.instanceMatrix.needsUpdate = true; if (M.instanceColor) M.instanceColor.needsUpdate = true;
    this.shake = Math.max(0, this.shake - dt * 1.6);
  }
  burstDebris(x, y, z, size, count, cols, spread = 6, to = null) {
    count = this.nn(count); const f = sm(size);
    for (let i = 0; i < count; i++) {
      const c = cols[(Math.random() * cols.length) | 0]; const a = Math.random() * TAU, sp = Math.random() * spread * f;
      this.addDebris(x + this.rnd() * size, y + this.rnd() * size * 0.6, z + this.rnd() * size, size * (0.12 + Math.random() * 0.25), c, { vx: Math.cos(a) * sp, vy: (2 + Math.random() * spread) * f, vz: Math.sin(a) * sp, to, dur: 0.3 + Math.random() * 0.35 });
    }
  }
}
