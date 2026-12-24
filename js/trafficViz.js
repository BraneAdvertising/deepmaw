// ---- CARS ---- Traffic visuals: signal heads (mast arms with 3 lenses per signalised approach), stop lines, vehicle lamps (head / tail / brake / indicators / sirens),
// night headlight cones. Everything is instanced (5-6 draw calls in total), procedural, written straight into the instance buffers (no per-frame allocation).
// Reads the simulation (lane signal state, vehicle state); never writes to it.
import { WX } from './wx.js';
import * as THREE from 'three';
import { segPoint, MODE_DEAD, MODE_WRECK } from './trafficNet.js';
import { KINDS } from './kinds.js';
import { PROP_FX, LO } from './model_fx.js';
import { standing } from './siege.js'; import { CROWD } from './social.js'; import { powerAt, GRID } from './power.js';   /* SIEGE: cruisers standing across the road; signals without power */
import { paintFx } from './surfaces.js'; import { nightFx } from './nightlight.js';   // ---- SURFACES ---- worn stop lines, lit by the street lamps

// ---- lamp table (heading frame: f forward, s to the right, h height; sizes: w across, g height, d depth). Positions follow the baked lamps of the kind models.
const mk = (hf, hs, hh, hw, hg, tf, ts, th, tw, tg, bs, bh, sirens) => ({ hf, hs, hh, hw, hg, tf, ts, th, tw, tg, bs, bh, sirens: sirens || null, hd: 1 });
// siren entries: [f, s, h, colour (0 red 1 blue 2 amber 3 white)]
const LAMP = {
  car: mk(2.17, 0.5, 0.68, 0.37, 0.13, -2.17, 0.5, 0.68, 0.37, 0.11, 0.8, 0.68),
  carH: mk(1.97, 0.5, 0.68, 0.34, 0.13, -1.97, 0.5, 0.8, 0.34, 0.11, 0.76, 0.68),   // ---- MODELS ---- car body variants
  carS: mk(2.32, 0.58, 0.82, 0.37, 0.14, -2.32, 0.58, 0.98, 0.37, 0.12, 0.86, 0.82),
  pickup: mk(2.62, 0.6, 0.82, 0.37, 0.14, -2.62, 0.6, 0.9, 0.37, 0.12, 0.88, 0.82),
  taxi: mk(2.17, 0.5, 0.68, 0.37, 0.13, -2.17, 0.5, 0.68, 0.37, 0.11, 0.8, 0.68),
  police: mk(2.27, 0.52, 0.7, 0.37, 0.13, -2.27, 0.52, 0.7, 0.37, 0.11, 0.84, 0.7, [[-0.225, 0.38, 1.7, 0], [-0.225, -0.38, 1.7, 1]]),
  ambulance: mk(2.82, 0.65, 0.85, 0.42, 0.15, -2.82, 0.75, 0.85, 0.42, 0.13, 0.94, 0.85, [[1.9, 0.37, 2.19, 0], [1.9, -0.37, 2.19, 1]]),
  firetruck: mk(4.32, 0.8, 0.95, 0.47, 0.17, -4.32, 0.9, 0.95, 0.47, 0.15, 1.12, 0.95, [[3.1, 0.45, 3.52, 0], [3.1, -0.45, 3.52, 2]]),
  van: mk(2.72, 0.55, 0.91, 0.37, 0.13, -2.72, 0.55, 0.91, 0.37, 0.11, 0.9, 0.91),
  bus: mk(5.78, 0.95, 0.8, 0.36, 0.2, -5.78, 1.0, 1.0, 0.36, 0.2, 1.12, 0.95),
  truck: mk(4.43, 0.85, 0.8, 0.4, 0.2, -5.13, 1.0, 0.78, 0.4, 0.18, 1.12, 0.8),
  jeep: mk(2.22, 0.55, 0.81, 0.37, 0.13, -2.22, 0.55, 0.81, 0.37, 0.11, 0.86, 0.81),
  bike: mk(0.64, 0, 0.88, 0.14, 0.14, -0.44, 0, 0.82, 0.14, 0.1, 0, 0),
};
LAMP.bike.hd = 0.6;     // single lamp, short beam
// lit colours are above 1 on purpose: the bloom pass turns them into a glow
const HEAD = [2.8, 2.6, 2.0], TAILD = [2.0, 0.08, 0.05], BRAKE = [5.0, 0.18, 0.1], AMBER = [3.6, 1.9, 0.06];
const SIR = [[3.4, 0.1, 0.07], [0.2, 0.55, 3.6], [3.6, 1.9, 0.06], [3.2, 3.2, 3.2]];
const LENS_ON = [[3.4, 0.18, 0.12], [3.6, 2.0, 0.08], [0.15, 3.2, 0.9]], LENS_OFF = [[0.17, 0.02, 0.02], [0.17, 0.11, 0.01], [0.01, 0.12, 0.05]];
const ARM = 4.66, LAMP_CAP = 2400, CONE_CAP = 72;

// minimal merged-box geometry builder (positions / normals / colours)
class GB {
  constructor() { this.p = []; this.n = []; this.c = []; this.i = []; this._col = new THREE.Color(); }
  box(cx, cy, cz, sx, sy, sz, col) {
    const c = this._col.set(col), hx = sx / 2, hy = sy / 2, hz = sz / 2, F = [
      [[1, 0, 0], [[hx, -hy, -hz], [hx, hy, -hz], [hx, hy, hz], [hx, -hy, hz]]], [[-1, 0, 0], [[-hx, -hy, hz], [-hx, hy, hz], [-hx, hy, -hz], [-hx, -hy, -hz]]],
      [[0, 1, 0], [[-hx, hy, -hz], [-hx, hy, hz], [hx, hy, hz], [hx, hy, -hz]]], [[0, -1, 0], [[-hx, -hy, hz], [-hx, -hy, -hz], [hx, -hy, -hz], [hx, -hy, hz]]],
      [[0, 0, 1], [[-hx, -hy, hz], [hx, -hy, hz], [hx, hy, hz], [-hx, hy, hz]]], [[0, 0, -1], [[hx, -hy, -hz], [-hx, -hy, -hz], [-hx, hy, -hz], [hx, hy, -hz]]]];
    for (const [nr, vs] of F) {
      const b = this.p.length / 3; for (const v of vs) { this.p.push(cx + v[0], cy + v[1], cz + v[2]); this.n.push(nr[0], nr[1], nr[2]); this.c.push(c.r, c.g, c.b); }
      this.i.push(b, b + 1, b + 2, b, b + 2, b + 3);
    }
  }
  build() {
    const g = new THREE.BufferGeometry();
    g.setAttribute('position', new THREE.Float32BufferAttribute(this.p, 3)); g.setAttribute('normal', new THREE.Float32BufferAttribute(this.n, 3)); g.setAttribute('color', new THREE.Float32BufferAttribute(this.c, 3));
    g.setIndex(this.i); g.computeBoundingSphere(); return g;
  }
}

const _m = new THREE.Matrix4(), _q = new THREE.Quaternion(), _p = new THREE.Vector3(), _s = new THREE.Vector3(), _up = new THREE.Vector3(0, 1, 0), _c = new THREE.Color();
const _o = { x: 0, z: 0, yaw: 0, y: 0 };

function instanced(geo, mat, cap, colour) {
  const m = new THREE.InstancedMesh(geo, mat, cap); m.count = 0; m.frustumCulled = false; m.castShadow = false; m.receiveShadow = false;
  m.instanceMatrix.setUsage(THREE.DynamicDrawUsage);
  if (colour) { m.setColorAt(0, _c.set(0xffffff)); m.instanceColor.setUsage(THREE.DynamicDrawUsage); }
  return m;
}

export class TrafficViz {
  constructor(tr) {
    this.tr = tr; this.group = tr.ents.group; this.t = 0; this.acc = 0; this.heads = []; this.meshes = []; this.geos = []; this.mats = []; this.tex = null;
    this.stats = { lamps: 0, cones: 0, heads: 0, stopLines: 0, vis: 0 };
    this.nl = 0; this.nc = 0; this.cam = null; this.on = { lamps: true, cones: false, signals: true };
    this.buildSignals(); this.buildStopLines(); this.buildLamps(); this.buildCones(); this.buildDoors();
  }
  add(m) { this.group.add(m); this.meshes.push(m); return m; }

  // ---------- signals ----------
  buildSignals() {
    const tr = this.tr, list = [], L = KINDS.trafficlight, props = L && L.batch ? L.batch.list : [];
    for (const n of tr.sigNodes) for (const l of n.ins) if (l.hasSig) list.push(l);
    const N = list.length; this.stats.heads = N; if (!N) return;
    // geometry of one head set in its local frame: +z towards the approaching traffic, +x to the right of the approach, mast arm runs to -x over the lane
    const mob = tr.mobile(), g = new GB(), HX = -ARM, HY = 4.38, DK = 0x1a1c20, HS = 0x2a2d33;
    g.box(0, 2.6, 0, 0.11, 5.2, 0.11, 0x3a3e45);                                           // pole (thin: it hides inside the real prop pole; stands alone where there is none)
    g.box(-ARM / 2, 5.1, 0, ARM, 0.14, 0.14, HS); g.box(HX, HY, -0.02, 0.64, 1.36, 0.04, DK); g.box(HX, HY, 0.14, 0.42, 1.28, 0.28, 0x24272c);
    if (!mob) { g.box(-0.05, 5.1, 0, 0.2, 0.22, 0.22, HS); g.box(HX, 5.05, 0, 0.1, 0.1, 0.1, HS); for (const dy of [0.4, 0, -0.4]) g.box(HX, HY + dy + 0.15, 0.27, 0.34, 0.04, 0.17, DK); }   // phones: fewer triangles
    const gh = g.build(); this.geos.push(gh);
    const gl = new THREE.CircleGeometry(0.125, mob ? 6 : 14); this.geos.push(gl);
    const lm = new THREE.MeshBasicMaterial({ color: 0xffffff, toneMapped: false }); this.mats.push(lm);
    this.hm = this.add(instanced(gh, tr.ents.propMat, N, false)); this.hm.visible = false;
    this.lm = this.add(instanced(gl, lm, N * 3, true));
    this.hm.count = N; this.lm.count = N * 3;
    this.headM = new Float32Array(N * 16); this.lensM = new Float32Array(N * 48);
    for (let i = 0; i < N; i++) {
      const l = list[i], n = l.node, dx = l.dx, dz = l.dz, rx = -dz, rz = dx, hw = l.hw || 7, rb = n.rb || 7;
      const fx = n.x + dx * (rb + 0.6) + rx * (hw + 0.6), fz = n.z + dz * (rb + 0.6) + rz * (hw + 0.6), fy = l.y1;
      const psi = Math.atan2(-dx, -dz); _q.setFromAxisAngle(_up, psi);
      _m.compose(_p.set(fx, fy, fz), _q, _s.set(1, 1, 1)); _m.toArray(this.headM, i * 16); this.hm.setMatrixAt(i, _m);
      for (let k = 0; k < 3; k++) { const dy = k === 0 ? 0.4 : k === 1 ? 0 : -0.4; _p.set(HX, HY + dy, 0.287).applyQuaternion(_q).add(_s.set(fx, fy, fz)); _m.compose(_p, _q, _s.set(1, 1, 1)); _m.toArray(this.lensM, (i * 3 + k) * 16); this.lm.setMatrixAt(i * 3 + k, _m); }
      let pe = null, bd = 2.6 * 2.6; for (let j = 0; j < props.length; j++) { const e = props[j]; if (!e.alive) continue; const q = (e.x - fx) * (e.x - fx) + (e.z - fz) * (e.z - fz); if (q < bd) { bd = q; pe = e; } }   // the real pole this head hangs on
      this.heads.push({ lane: l, pe, st: -1, vis: true });
    }
    this.hm.visible = true; this.hm.instanceMatrix.needsUpdate = true; this.lm.instanceMatrix.needsUpdate = true;
    this.paintSignals(true);
  }
  paintSignals(force) {
    if (!this.lm) return;
    const H = this.heads, sg = this.tr.cfg.signals, arr = this.lm.instanceColor.array; let dirty = false;
    for (let i = 0; i < H.length; i++) {
      const h = H[i]; const st = GRID.cut && powerAt(h.lane.node.x + (h.lane.ax < h.lane.node.x ? -9 : 9), h.lane.node.z + (h.lane.az < h.lane.node.z ? -9 : 9)) < 0.3 ? 3 /* dark */ : sg ? h.lane.sg : 2; if (st === h.st && !force) continue; h.st = st; dirty = true;
      for (let k = 0; k < 3; k++) { const lit = (k === 0 && st === 0) || (k === 1 && st === 1) || (k === 2 && st === 2), C = lit ? LENS_ON[k] : LENS_OFF[k], o = (i * 3 + k) * 3; arr[o] = C[0]; arr[o + 1] = C[1]; arr[o + 2] = C[2]; }
    }
    if (dirty) this.lm.instanceColor.needsUpdate = true;
  }
  // a head disappears when the real pole it hangs on was destroyed / thrown
  checkProps() {
    if (!this.lm) return;
    const H = this.heads; let hd = false;
    for (let i = 0; i < H.length; i++) {
      const h = H[i], pe = h.pe; if (!pe) continue; const ok = !!pe.alive && !pe.phys && !pe.abs && !pe.fallen; if (ok === h.vis) continue; h.vis = ok; hd = true;
      const hA = this.hm.instanceMatrix.array, lA = this.lm.instanceMatrix.array;
      if (ok) { hA.set(this.headM.subarray(i * 16, i * 16 + 16), i * 16); lA.set(this.lensM.subarray(i * 48, i * 48 + 48), i * 48); }
      else { hA.fill(0, i * 16, i * 16 + 16); lA.fill(0, i * 48, i * 48 + 48); hA[i * 16 + 15] = 1; for (let k = 0; k < 3; k++) lA[i * 48 + k * 16 + 15] = 1; }
    }
    if (hd) { this.hm.instanceMatrix.needsUpdate = true; this.lm.instanceMatrix.needsUpdate = true; }
  }

  // ---------- stop lines ----------
  buildStopLines() {
    const tr = this.tr, lanes = tr.net.lanes, list = []; for (const l of lanes) if (l.node && l.node.ins.length >= 3 && l.len > 20) list.push(l);
    this.stats.stopLines = list.length; if (!list.length) return;
    const g = new THREE.PlaneGeometry(1, 1); g.rotateX(-Math.PI / 2); this.geos.push(g);
    const m = new THREE.MeshStandardMaterial({ color: 0xe6e2d2, roughness: 0.9, metalness: 0, polygonOffset: true, polygonOffsetFactor: -2, polygonOffsetUnits: -2 }); this.mats.push(m); if (!LO) { paintFx(m); if (tr.ents.world && tr.ents.world.moodKey === 'night') nightFx(m, 'ground'); }
    const mesh = this.add(instanced(g, m, list.length, false)); mesh.count = list.length; mesh.receiveShadow = true;
    for (let i = 0; i < list.length; i++) {
      const l = list[i]; segPoint(l, l.len - 0.38, 0, _o);
      _q.setFromAxisAngle(_up, _o.yaw); _m.compose(_p.set(_o.x, _o.y + 0.022, _o.z), _q, _s.set(5.2, 1, 0.4)); mesh.setMatrixAt(i, _m);
    }
    mesh.instanceMatrix.needsUpdate = true; this.sl = mesh;
  }

  // ---------- vehicle lamps / cones ----------
  buildLamps() {
    const g = new THREE.BoxGeometry(1, 1, 1); this.geos.push(g);
    const m = new THREE.MeshBasicMaterial({ color: 0xffffff, toneMapped: false }); this.mats.push(m);
    this.lampM = this.add(instanced(g, m, LAMP_CAP, true)); this.lampM.visible = false;
  }
  buildCones() {
    // trapezoid light pool on the road ahead of a vehicle (unit length along +z, tapered); soft alpha texture generated here (no canvas needed)
    const W = 32, Hh = 64, d = new Uint8Array(W * Hh * 4);
    for (let y = 0; y < Hh; y++) for (let x = 0; x < W; x++) {
      const u = (x + 0.5) / W * 2 - 1, v = (y + 0.5) / Hh; const edge = 1 - Math.min(1, Math.abs(u)), se = Math.min(1, edge * 1.5); const a = Math.pow(1 - v, 2.0) * (se * se * (3 - 2 * se)) * Math.min(1, v * 10 + 0.3);
      const o = (y * W + x) * 4; d[o] = 255; d[o + 1] = 244; d[o + 2] = 205; d[o + 3] = Math.round(255 * Math.max(0, Math.min(1, a)));
    }
    const tex = new THREE.DataTexture(d, W, Hh, THREE.RGBAFormat); tex.magFilter = THREE.LinearFilter; tex.minFilter = THREE.LinearFilter; tex.needsUpdate = true; this.tex = tex;
    const g = new THREE.BufferGeometry(), n0 = 0.9, n1 = 3.1;
    g.setAttribute('position', new THREE.Float32BufferAttribute([-n0, 0, 0, n0, 0, 0, n1, 0, 1, -n1, 0, 1], 3)); g.setAttribute('uv', new THREE.Float32BufferAttribute([0, 0, 1, 0, 1, 1, 0, 1], 2));
    g.setAttribute('normal', new THREE.Float32BufferAttribute([0, 1, 0, 0, 1, 0, 0, 1, 0, 0, 1, 0], 3)); g.setIndex([0, 2, 1, 0, 3, 2]); g.computeBoundingSphere(); this.geos.push(g);
    const m = new THREE.MeshBasicMaterial({ map: tex, transparent: true, depthWrite: false, blending: THREE.AdditiveBlending, color: 0xffffff, opacity: 0.4, toneMapped: false, polygonOffset: true, polygonOffsetFactor: -3, polygonOffsetUnits: -3, side: THREE.DoubleSide }); this.mats.push(m); this.coneMat = m;
    this.coneM = this.add(instanced(g, m, CONE_CAP, false)); this.coneM.visible = false; this.coneM.renderOrder = 2;
  }

  // ---------- SIEGE: the open doors of the cars people ran away from ----------
  buildDoors() { const g = new GB(); g.box(0.44, 0.44, 0, 0.88, 0.62, 0.06, 0xffffff); g.box(0.4, 0.93, 0, 0.7, 0.36, 0.035, 0x202a34); const q = g.build(); this.geos.push(q); this.doorM = this.add(instanced(q, this.tr.ents.propMat, 32, true)); this.doorM.visible = false; this.nd = 0; }
  door(e, T) {
    if (this.nd > 30) return; const sc = e.s || 1, sn = Math.sin(e.yaw), cs = Math.cos(e.yaw), rx = -cs, rz = sn, big = T.bs > 0.92, w = (big ? 1.0 : 0.88) * sc, f = (big ? T.hf - 1.5 : 0.62) * sc;
    for (let q = -1; q <= 1; q += 2) { if (q > 0 && e.id % 3 === 0) continue; _q.setFromAxisAngle(_up, Math.atan2(-(rz * q * 0.94 - cs * 0.34), rx * q * 0.94 - sn * 0.34)); _m.compose(_p.set(e.x + sn * f + rx * q * w, e.y + 0.12, e.z + cs * f + rz * q * w), _q, _s.set(1, big ? 1.5 : 1.1, 1)); this.doorM.setMatrixAt(this.nd, _m); this.doorM.setColorAt(this.nd++, _c.set(e.tint === undefined ? 0x888888 : e.tint)); }
  }

  // ---------- per frame ----------
  update(dt, t) {
    const tr = this.tr, g = tr.game, Q = g && g.Q; this.t = t;
    const mood = tr.world && tr.world.moodKey || 'day', mobile = !!(Q && Q.fpsCap), low = !!(g && g.quality === 'low');
    PROP_FX.night.value = mood === 'night' ? 1 : mood === 'sunset' ? 0.55 : 0; PROP_FX.room.value = mood === 'night' ? 0.42 : 0;   /* ---- NIGHT ---- furniture in lit rooms */   // ---- MODELS ---- baked lamps on the models (street lamps, signs, parked cars) glow after dark
    this.on.lamps = tr.cfg.lamps !== false; this.on.cones = !mobile && !low && mood !== 'day' && this.on.lamps;
    this.cam = g && g.camera ? g.camera.position : null;
    this.paintSignals(false);
    this.acc += dt; if (this.acc > 0.6) { this.acc = 0; this.checkProps(); }
    if (this.on.lamps) this.lamps(dt, t, mood, mobile); else { this.lampM.visible = false; this.coneM.visible = false; if (this.doorM) this.doorM.visible = false; }
  }

  lamps(dt, t, mood, mobile) {
    const tr = this.tr, vs = tr.vs, cam = this.cam, cx = cam ? cam.x : 0, cz = cam ? cam.z : 0, range = cam ? (mobile ? 130 : CROWD.on && !(tr.game && tr.game.tier) ? 380 : 240) : 1e9, r2 = range * range;
    const cr = mobile ? 0 : 130, cr2 = cr * cr, cones = this.on.cones;
    const mA = this.lampM.instanceMatrix.array, cA = this.lampM.instanceColor.array, kA = this.coneM.instanceMatrix.array;
    this.nd = 0; const blinkOn = ((t * 2.7) | 0) & 1, ph = ((t * 4.6) | 0) & 1, night = mood === 'night', sunset = mood === 'sunset'; let n = 0, nk = 0;
    const k0 = Math.min(1, dt * 10);
    for (let i = 0, nv = vs.length, N = nv + (standing.ents === tr.ents ? standing.length : 0); i < N; i++) {
      const v = i < nv ? vs[i] : standing[i - nv]; if (v.mode === MODE_DEAD) continue; const T = LAMP[v.key]; if (!T) continue; const e = v.e;
      const ddx = e.x - cx, ddz = e.z - cz, d2 = ddx * ddx + ddz * ddz; if (d2 > r2) continue;
      if (n > LAMP_CAP - 12) break;
      const left = v.mode === MODE_WRECK && v.abandoned && !e.phys; if (left && CROWD.on && T.hs !== 0) this.door(e, T); const wreck = v.mode === MODE_WRECK && !(left && CROWD.on), sc = e.s || 1, sn = Math.sin(e.yaw), cs = Math.cos(e.yaw), rx = -cs, rz = sn, y0 = e.y + (e.oy || 0);
      const on = !wreck && (night || (sunset && (((v.id * 2654435761) >>> 0) % 100) < 60));
      // brake lamps: braking or standing still on the road
      const bt = !wreck && !left && (v.acc < -0.9 || v.spd < 0.35) ? 1 : 0; v.brake += (bt - v.brake) * k0; const brk = v.brake > 0.5;
      const hz = v.blink === 2, bl = (hz || v.blink !== 0) && blinkOn === 1, bL = hz || v.blink < 0, bR = hz || v.blink > 0;
      // head lamps (night / sunset)
      if (on) {
        const f = T.hf * sc, h = y0 + T.hh * sc;
        if (T.hs === 0) n = this.emit(mA, cA, n, e.x + sn * f, h, e.z + cs * f, cs, sn, T.hw, T.hg, 0.1, HEAD, 1);
        else for (let q = -1; q <= 1; q += 2) { const s = T.hs * sc * q; n = this.emit(mA, cA, n, e.x + sn * f + rx * s, h, e.z + cs * f + rz * s, cs, sn, T.hw, T.hg, 0.03, HEAD, 1); }
        if (cones && nk < CONE_CAP && d2 < cr2) { nk = this.cone(kA, nk, e.x + sn * (T.hf * sc - 0.3), y0 + 0.05, e.z + cs * (T.hf * sc - 0.3), sn, cs, T.hs === 0 ? 0.55 : (v.W > 2.2 ? 1.15 : 1), (v.key === 'bike' ? 8 : v.key === 'bus' || v.key === 'truck' || v.key === 'firetruck' ? 15 : 12)); }
      }
      // tail / brake lamps
      if (!wreck && (brk || on)) {
        const f = T.tf * sc, h = y0 + T.th * sc, C = brk ? BRAKE : TAILD;
        if (T.ts === 0) n = this.emit(mA, cA, n, e.x + sn * f, h, e.z + cs * f, cs, sn, T.tw, T.tg, 0.04, C, 1);
        else for (let q = -1; q <= 1; q += 2) { const s = T.ts * sc * q; n = this.emit(mA, cA, n, e.x + sn * f + rx * s, h, e.z + cs * f + rz * s, cs, sn, T.tw, T.tg, 0.03, C, 1); }
      }
      // indicators / hazards (front and rear outer corners)
      if (bl && T.bs > 0) {
        const hh = y0 + T.bh * sc, fs = T.hf * sc, rs = T.tf * sc;
        if (bL) { const s = -T.bs * sc; n = this.emit(mA, cA, n, e.x + sn * fs + rx * s, hh, e.z + cs * fs + rz * s, cs, sn, 0.16, 0.12, 0.03, AMBER, 1); n = this.emit(mA, cA, n, e.x + sn * rs + rx * s, hh, e.z + cs * rs + rz * s, cs, sn, 0.16, 0.12, 0.03, AMBER, 1); }
        if (bR) { const s = T.bs * sc; n = this.emit(mA, cA, n, e.x + sn * fs + rx * s, hh, e.z + cs * fs + rz * s, cs, sn, 0.16, 0.12, 0.03, AMBER, 1); n = this.emit(mA, cA, n, e.x + sn * rs + rx * s, hh, e.z + cs * rs + rz * s, cs, sn, 0.16, 0.12, 0.03, AMBER, 1); }
      }
      // sirens: responders that were dispatched (flash alternately left / right)
      if (v.em && T.sirens) {
        const S = T.sirens, far = CROWD.on ? 1 + Math.sqrt(d2) / 55 : 1;   /* SIEGE: the glare of a blue light carries further than its size */
        for (let q = 0; q < S.length; q++) { const a = S[q]; if (((ph + q + (v.id & 1)) & 1) !== 0) continue; n = this.emit(mA, cA, n, e.x + sn * a[0] * sc + rx * a[1] * sc, y0 + a[2] * sc + 0.02, e.z + cs * a[0] * sc + rz * a[1] * sc, cs, sn, 0.54 * far, 0.13 * far, 0.34 * far, SIR[a[3]], 1); }
      }
    }
    const D = this.doorM; D.count = this.nd; D.visible = this.nd > 0; if (this.nd) { D.instanceMatrix.needsUpdate = true; D.instanceColor.needsUpdate = true; }
    this.nl = n; this.nc = nk; this.stats.lamps = n; this.stats.cones = nk;
    const L = this.lampM; L.count = n; L.visible = n > 0; if (n) { L.instanceMatrix.clearUpdateRanges(); L.instanceMatrix.addUpdateRange(0, n * 16); L.instanceMatrix.needsUpdate = true; L.instanceColor.clearUpdateRanges(); L.instanceColor.addUpdateRange(0, n * 3); L.instanceColor.needsUpdate = true; }
    this.coneMat.opacity = 0.4 * (1 - 0.6 * Math.min(1, WX.rain)); /* CITY LIFE: wet asphalt throws a headlight on ahead, little of it comes back */ const K = this.coneM; K.count = nk; K.visible = nk > 0; if (nk) { K.instanceMatrix.clearUpdateRanges(); K.instanceMatrix.addUpdateRange(0, nk * 16); K.instanceMatrix.needsUpdate = true; this.coneMat.opacity = mood === 'night' ? 0.3 : 0.17; }
  }
  // one lamp box: centre (x,y,z), heading (c = cos yaw, s = sin yaw), size w across x g high x d deep, colour C
  emit(mA, cA, n, x, y, z, c, s, w, g, d, C, k) {
    const o = n * 16; mA[o] = c * w; mA[o + 1] = 0; mA[o + 2] = -s * w; mA[o + 3] = 0; mA[o + 4] = 0; mA[o + 5] = g; mA[o + 6] = 0; mA[o + 7] = 0; mA[o + 8] = s * d; mA[o + 9] = 0; mA[o + 10] = c * d; mA[o + 11] = 0; mA[o + 12] = x; mA[o + 13] = y; mA[o + 14] = z; mA[o + 15] = 1;
    const q = n * 3; cA[q] = C[0] * k; cA[q + 1] = C[1] * k; cA[q + 2] = C[2] * k; return n + 1;
  }
  cone(kA, n, x, y, z, s, c, wsc, len) {
    const o = n * 16; kA[o] = c * wsc; kA[o + 1] = 0; kA[o + 2] = -s * wsc; kA[o + 3] = 0; kA[o + 4] = 0; kA[o + 5] = 1; kA[o + 6] = 0; kA[o + 7] = 0; kA[o + 8] = s * len; kA[o + 9] = 0; kA[o + 10] = c * len; kA[o + 11] = 0; kA[o + 12] = x; kA[o + 13] = y; kA[o + 14] = z; kA[o + 15] = 1; return n + 1;
  }

  dispose() {
    for (const m of this.meshes) { this.group.remove(m); m.dispose(); }
    for (const g of this.geos) g.dispose(); for (const m of this.mats) m.dispose(); if (this.tex) this.tex.dispose();
    this.meshes.length = 0; this.geos.length = 0; this.mats.length = 0; this.heads.length = 0; this.tex = null;
  }
}
