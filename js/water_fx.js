// ---- WATER TOUCH ---- the sea reacts to what stands and moves in it.
//  * wadeFloor(): how deep a monster stands in water. A big monster never walks ON the sea: where the bed is shallow for its size its feet still go under.
//  * WaterFX: every frame tells the sea shader (world.js: uMon / uMonV / uRip) which bodies are in the water, how fast they move and where rings start, and
//    throws the spray: droplets and mist from legs pushing through water, rooster tails, landings, whirls. All sizes are in units of the body that made them,
//    so a hatchling's splash and a titan's look alike at their own scale. Pools are fixed; nothing is allocated per frame.
import * as THREE from 'three';
import { SEA, WMON, WRIP, WMON_LITE, WRIP_LITE } from './world.js';
import { BEND, BEND_GLSL } from './bend.js';

const sm = (a, b, x) => { const t = Math.min(1, Math.max(0, (x - a) / (b - a || 1e-9))); return t * t * (3 - 2 * t); };

/** y of the feet of a monster of radius R over ground height g. Dry land: the ground. Water: shin-deep as soon as the bed is under the surface, hip-deep (0.72 R,
 *  the old open-water depth) where the sea is deep for its size.
 *  A sea world (world.sea0: islands on a nominal bed that is centimetres deep at a titan's scale) has no meaningful depth, so there the rule is by FOOTPRINT: the share of
 *  the body's footprint that is over open sea decides how deep it stands. Open sea = hip-deep at any size; an island smaller than the monster does not lift it out
 *  (it wades through); an island bigger than it is climbed, rising gradually across the shore. */
export function wadeFloor(world, g, R, x, z) {
  if (world && world.sea0 !== undefined && x !== undefined) {
    const D = SEA - world.sea0, o = 0.6 * R; if (!(D > 0)) return g;
    let u = 0; for (let i = 0; i < 5; i++) { const h = i === 0 ? world.heightAt(x, z) : world.heightAt(x + (i === 1 ? o : i === 2 ? -o : 0), z + (i === 3 ? o : i === 4 ? -o : 0)); u += h >= SEA ? 0 : Math.min(1, (SEA - h) / D); }
    u *= 0.2; if (u <= 0) return g;
    return Math.max(g, SEA) * (1 - u) + SEA * u - R * (0.30 * sm(0, 0.25, u) + 0.42 * sm(0.25, 0.9, u));
  }
  if (g >= SEA) return g;
  const d = SEA - g;
  return SEA - R * (0.30 * sm(0, 0.06 * R, d) + 0.42 * sm(0.06 * R, 0.6 * R, d));
}

const VERT = `attribute float aSize; attribute vec4 aCol; varying vec4 vCol; uniform float uPx;
${BEND_GLSL}
void main(){ vCol = aCol; vec4 mv = viewMatrix*vec4(dmBendP(position),1.); gl_Position = projectionMatrix*mv; gl_PointSize = clamp(aSize*uPx/max(-mv.z,1e-4), 0., 220.); }`;
const FRAG = `varying vec4 vCol; void main(){ vec2 q = gl_PointCoord*2.-1.; float d = dot(q,q); if (d > 1.) discard; float a = vCol.a*(1.-d)*(1.-d*0.6); gl_FragColor = vec4(vCol.rgb*(0.94+0.06*(1.-d)), a); }`;

export class WaterFX {
  constructor(game) {
    this.g = game; const lite = (game.Q && game.Q.waterSeg < 200) || game.quality === 'low'; this.lite = !!lite;
    const N = (this.N = lite ? 220 : 640);
    this.p = new Float32Array(N * 3); this.v = new Float32Array(N * 3); this.c = new Float32Array(N * 4); this.s = new Float32Array(N);
    this.life = new Float32Array(N); this.life0 = new Float32Array(N); this.grav = new Float32Array(N); this.grow = new Float32Array(N); this.a0 = new Float32Array(N); this.head = 0; this.live = 0;
    const geo = (this.geo = new THREE.BufferGeometry());
    geo.setAttribute('position', new THREE.BufferAttribute(this.p, 3).setUsage(THREE.DynamicDrawUsage)); geo.setAttribute('aSize', new THREE.BufferAttribute(this.s, 1).setUsage(THREE.DynamicDrawUsage)); geo.setAttribute('aCol', new THREE.BufferAttribute(this.c, 4).setUsage(THREE.DynamicDrawUsage));
    this.mat = new THREE.ShaderMaterial({ uniforms: { uPx: { value: 600 }, dmBend: { value: BEND.v }, dmBendM: { value: BEND.m } }, vertexShader: VERT, fragmentShader: FRAG, transparent: true, depthWrite: false });
    this.pts = new THREE.Points(geo, this.mat); this.pts.frustumCulled = false; this.pts.renderOrder = 4; this.pts.visible = false;
    for (let i = 0; i < N; i++) this.p[i * 3 + 1] = -1e6;
    this.nMon = lite ? WMON_LITE : WMON; this.nRip = lite ? WRIP_LITE : WRIP; this.rip = 0; this.ripUsed = 0; this.mem = new Map(); this.worldRef = null; this.tint = new THREE.Color(0xeaf6ff); this._sort = [];
  }
  /** a ring spreading from (x, z); size = radius of what touched the water */
  ripple(x, z, size) { const U = this.U; if (!U || !(size > 0)) return; const a = U.uRip.value, i = this.rip * 4; a[i] = x; a[i + 1] = z; a[i + 2] = U.uTime.value; a[i + 3] = size; this.rip = (this.rip + 1) % this.nRip; this.ripUsed = Math.min(this.nRip, this.ripUsed + 1); U.uRipN.value = this.ripUsed; }
  spawn(x, y, z, vx, vy, vz, size, life, grav, grow, alpha) {
    const i = this.head; this.head = (i + 1) % this.N; const j = i * 3;
    this.p[j] = x; this.p[j + 1] = y; this.p[j + 2] = z; this.v[j] = vx; this.v[j + 1] = vy; this.v[j + 2] = vz; this.s[i] = size; this.life[i] = this.life0[i] = life; this.grav[i] = grav; this.grow[i] = grow; this.a0[i] = alpha;
    const k = i * 4, c = this.tint; this.c[k] = c.r; this.c[k + 1] = c.g; this.c[k + 2] = c.b; this.c[k + 3] = alpha;
  }
  /** droplets thrown up and out from (x, z): size = scale of the source, power 0..1.5, (dx, dz) optional heading the spray leans to */
  spray(x, z, size, n, power = 1, dx = 0, dz = 0, spread = 1) {
    if (!this.U) return; n = this.lite ? Math.ceil(n * 0.45) : n;
    for (let i = 0; i < n; i++) { const a = Math.random() * 6.2832, r = Math.random(), h = (0.5 + Math.random()) * power, o = size * 0.35 * r;
      this.spawn(x + Math.cos(a) * o, SEA + size * 0.03, z + Math.sin(a) * o, (Math.cos(a) * spread * (0.4 + r) + dx * 1.6) * size * 1.5 * power, size * 3.4 * h, (Math.sin(a) * spread * (0.4 + r) + dz * 1.6) * size * 1.5 * power, size * (0.10 + 0.13 * Math.random()), 0.6 + 0.6 * Math.random(), size * 8, 0, 0.92); }
  }
  /** soft white puffs that hang and spread (the body of a splash, steam where a beam meets the sea) */
  mist(x, z, size, n, rise = 1) {
    if (!this.U) return; n = this.lite ? Math.ceil(n * 0.4) : n;
    for (let i = 0; i < n; i++) { const a = Math.random() * 6.2832, r = Math.random() * size * 0.6;
      this.spawn(x + Math.cos(a) * r, SEA + size * (0.1 + 0.3 * Math.random()), z + Math.sin(a) * r, Math.cos(a) * size * 0.5, size * (0.5 + 0.9 * Math.random()) * rise, Math.sin(a) * size * 0.5, size * (0.35 + 0.3 * Math.random()), 0.8 + 0.7 * Math.random(), size * 0.6, size * 0.7, 0.34); }
  }
  /** something hits the water: column of spray, mist, a strong ring. size = radius of the thing, power 0..1.5 */
  splash(x, z, size, power = 1) { if (!this.U) return; this.ripple(x, z, size * (0.9 + 0.5 * power)); this.spray(x, z, size, Math.round(10 + 22 * power), 0.7 + 0.6 * power); this.mist(x, z, size * (0.8 + 0.4 * power), Math.round(3 + 6 * power)); const g = this.g; if (g.audio && g.audio.has && g.audio.has('bigsplash')) g.sfx('bigsplash', x, z, Math.min(1, 0.5 + 0.5 * power), size); else if (power > 0.6) g.sfx('splash', x, z, Math.min(1, 0.6 * power)); }
  /** a beam or something hot on the water */
  steam(x, z, size) { if (!this.U) return; this.mist(x, z, size, 2, 1.8); if (Math.random() < 0.25) this.ripple(x, z, size * 0.6); }
  clear() { const U = this.U; this.ripUsed = this.rip = 0; if (U) { U.uRipN.value = 0; U.uMonN.value = 0; U.uRip.value.fill(0); } for (let i = 0; i < this.N; i++) { this.life[i] = 0; this.p[i * 3 + 1] = -1e6; this.c[i * 4 + 3] = 0; } this.live = 0; this.mem.clear(); this.geo.attributes.position.needsUpdate = this.geo.attributes.aCol.needsUpdate = true; }

  update(dt) {
    const g = this.g, w = g.world, mat = w && w.waterMat;
    if (!mat || !mat.uniforms.uMon) { if (this.U) { this.U.uMonN.value = 0; this.U.uRipN.value = 0; this.U = null; this.worldRef = null; this.pts.visible = false; } return; }
    if (this.worldRef !== w) { if (this.U) { this.U.uMonN.value = 0; this.U.uRipN.value = 0; } this.U = mat.uniforms; this.worldRef = w; this.clear(); }   // a new world (new stage, restart): its coordinates are not the old ones
    if (this.pts.parent !== g.scene && g.scene) g.scene.add(this.pts);
    const U = this.U, cam = g.camera; if (cam && g.renderer) this.mat.uniforms.uPx.value = g.renderer.domElement.height / (2 * Math.tan(cam.fov * Math.PI / 360));
    if (w.mood && w.moodKey === 'night') this.tint.setHex(0x6c7f96); else this.tint.setHex(0xeaf6ff);
    // ---- bodies in the water ----
    const L = this._sort; L.length = 0; const P = g.player;
    for (const m of g.monsters) { if (!m.alive || !m.model || (m.model.group && m.model.group.visible === false)) continue; const R = m.R, sub = SEA - m.y; if (!(sub > 0.02 * R) || m.y > SEA || (m.subm && m.swim && m.swim.free && sub > 2.2 * R) /* SWIM: a body all under the surface leaves no collar or wake */) { const o = this.mem.get(m); if (o) { o.in = false; o.x = m.x; o.z = m.z; } continue; } L.push(m); }
    if (L.length > this.nMon) { const px = P ? P.x : 0, pz = P ? P.z : 0; L.sort((a, b) => (a === P ? -1 : b === P ? 1 : Math.hypot(a.x - px, a.z - pz) - Math.hypot(b.x - px, b.z - pz))); L.length = this.nMon; }
    const A = U.uMon.value, V = U.uMonV.value; let n = 0;
    for (const m of L) {
      const R = m.R, sub = SEA - m.y; let o = this.mem.get(m); if (!o) { o = { x: m.x, z: m.z, hx: 0, hz: 1, sp: 0, stepT: 0, side: 1, in: false, air: false, idleT: Math.random(), y: m.y }; this.mem.set(m, o); }
      const k = sm(0.02 * R, 0.22 * R, sub), r = R * (0.5 + 0.42 * Math.min(1, sub / (0.72 * R)));
      const dx = m.x - o.x, dz = m.z - o.z, d = Math.hypot(dx, dz), spd = dt > 0 ? d / dt : 0, spN = Math.min(1.3, spd / (1.7 * R + 0.25)); o.x = m.x; o.z = m.z;
      o.sp += (spN - o.sp) * Math.min(1, dt * 6); if (d > 1e-5 && spN > 0.03) { const t = Math.min(1, dt * 10); o.hx += (dx / d - o.hx) * t; o.hz += (dz / d - o.hz) * t; const l = Math.hypot(o.hx, o.hz) || 1; o.hx /= l; o.hz /= l; }
      const i = n * 4; A[i] = m.x; A[i + 1] = m.z; A[i + 2] = r; A[i + 3] = k; V[i] = o.hx; V[i + 1] = o.hz; V[i + 2] = o.sp * k; V[i + 3] = 0; n++;
      if (m.intro > 0) { o.in = true; o.y = m.y; continue; }   // the emergence has its own show
      // entering the water / landing in it
      const fell = (o.y - m.y) / Math.max(dt, 1e-3);
      if (!o.in) { o.in = true; if (fell > 2.5 * R || o.air) this.splash(m.x, m.z, R * 0.9, Math.min(1.4, 0.5 + fell / (9 * R))); else this.ripple(m.x, m.z, R * 0.7); }
      else if (o.air && !m.air) this.splash(m.x, m.z, R * 1.1, 1.2);
      o.air = !!m.air; o.y = m.y;
      if (m.air) continue;
      // legs pushing through
      if (o.sp > 0.07) {
        o.stepT -= dt; if (o.stepT <= 0) { o.stepT = Math.min(0.85, Math.max(0.24, 0.42 / (0.35 + o.sp))); o.side = -o.side; const sx = m.x - o.hz * o.side * R * 0.3 + o.hx * R * 0.35, sz = m.z + o.hx * o.side * R * 0.3 + o.hz * R * 0.35;
          this.ripple(sx, sz, R * 0.5); this.spray(sx, sz, R * 0.7 * (0.6 + 0.5 * k), 9, 0.5 + 0.5 * o.sp, o.hx * 0.35, o.hz * 0.35); if (o.sp > 0.45) this.mist(sx, sz, R * 0.45, 2); }
        if (m.dashT > 0 && Math.random() < dt * 40) this.spray(m.x - o.hx * R * 0.7, m.z - o.hz * R * 0.7, R * 0.6, 3, 1.1, -o.hx * 0.6, -o.hz * 0.6, 0.6);   // rooster tail
      } else { o.idleT -= dt; if (o.idleT <= 0) { o.idleT = 1.4 + Math.random() * 1.2; this.ripple(m.x, m.z, R * 0.55); } }
      if (m.whirlT > 0 && Math.random() < dt * 30) { const a = Math.random() * 6.2832; this.spray(m.x + Math.cos(a) * R * 1.15, m.z + Math.sin(a) * R * 1.15, R * 0.5, 2, 1, Math.cos(a) * 0.7, Math.sin(a) * 0.7, 0.5); if (Math.random() < 0.3) this.ripple(m.x, m.z, R * 1.1); }
    }
    for (let i = n * 4; i < A.length; i++) { A[i] = 0; V[i] = 0; } U.uMonN.value = n;
    if (this.mem.size > 12) for (const m of this.mem.keys()) if (!m.alive) this.mem.delete(m);
    // ---- particles ----
    let live = 0; const p = this.p, v = this.v, c = this.c;
    for (let i = 0; i < this.N; i++) { let l = this.life[i]; if (l <= 0) continue; l -= dt; this.life[i] = l; const j = i * 3;
      if (l <= 0 || (p[j + 1] < SEA - this.s[i] && v[j + 1] < 0)) { if (l > 0 && this.grav[i] > this.s[i] * 20 && Math.random() < 0.06) this.ripple(p[j], p[j + 2], this.s[i] * 1.6); this.life[i] = 0; p[j + 1] = -1e6; c[i * 4 + 3] = 0; continue; }
      v[j + 1] -= this.grav[i] * dt; const drag = this.grow[i] > 0 ? Math.exp(-1.6 * dt) : 1; v[j] *= drag; v[j + 2] *= drag; if (this.grow[i] > 0) v[j + 1] *= drag;
      p[j] += v[j] * dt; p[j + 1] += v[j + 1] * dt; p[j + 2] += v[j + 2] * dt; this.s[i] += this.grow[i] * dt; const u = l / this.life0[i]; c[i * 4 + 3] = this.a0[i] * Math.min(1, u * 2.2) * Math.min(1, (1 - u) * 12); live++; }
    this.live = live; this.pts.visible = live > 0;
    if (live > 0 || this._dirty) { const at = this.geo.attributes; at.position.needsUpdate = at.aSize.needsUpdate = at.aCol.needsUpdate = true; this._dirty = live > 0; }
  }
  dispose() { if (this.pts.parent) this.pts.parent.remove(this.pts); this.geo.dispose(); this.mat.dispose(); }
}
