// SOCIAL layer: how civilians, animals, fish, boats and the military react to a monster of a given size.
// All thresholds come from social.js (awareness / fear / milAggro); nothing here hard-codes an R.
//   form 0   nobody cares (people walk on, animals graze, the military ignores you)
//   form 1   people NOTICE: they stop, turn, drift into a loose curious ring (3..7 R), a few raise a phone (camera-flash sprite), kids hop,
//            the ones you walk up to calmly step back. Nobody flees. The military still ignores you.
//   form 2/3 fear ramps up: people run (speed grows with fear), scream, some trip; once milAggro > MIL_ON the military answers:
//            a visible response phase (tanks roll in along the roads, helis lift off, jets arrive from afar) and only then fire.
// Cost model: far people run the old cheap path (no per-monster work); entities update through delegations in entities.js.
// Per-entity state lives in one lazily created object (e.rx / e.mr); the hot paths allocate nothing.
import { armyAim, armyMuzzle, armyFall } from './army.js';
import * as THREE from 'three';
import { CROWD, awareness, fear, milAggro, rNotice, rPanic, ringR, rBack, MIL_ON, FLEE_ON } from './social.js';
import { WX } from './wx.js';
import { clamp, damp, dampAngle, angDiff, skR, REF_R } from './util.js';
import { PLAT } from './world.js';
import { pvpOpen, EAT_MAX } from './monster.js';

// deterministic per-entity pseudo random in [0,1) (k = which trait)
const hz = (id, k) => { let h = Math.imul(id | 0, 374761393) ^ Math.imul((k | 0) + 1, 668265263); h = Math.imul(h ^ (h >>> 13), 1274126177); return ((h ^ (h >>> 16)) >>> 0) / 4294967296; };
const bob = (t, ph, f, a) => Math.abs(Math.sin(t * f + ph)) * a;

// ------------------------------------------------------------------
// shared per-Entities state + per-frame preparation
// ------------------------------------------------------------------
function newState() { return { max: 0, hostile: [null, null, null, null, null, null, null, null], nh: 0, flash: null, nNote: 0, tOoh: -99, tScream: -99, tSiren: -99, down: [], stats: { notice: 0, flee: 0, stare: 0 } }; }
// Called once per Entities.update: caches the three social curves on every monster (m.sAw / m.sFear / m.sMil) and the hostile list.
export function prepare(E, mons, dt) {
  const S = E.rxs || (E.rxs = newState()); let mx = 0, nh = 0;
  for (let i = 0; i < mons.length; i++) {
    const m = mons[i], on = m.alive && !(m.intro > 0), tier = (m.game && m.game.tier) | 0;
    const a = on ? awareness(m.R, tier) : 0, f = on ? fear(m.R, tier) : 0, g = on ? milAggro(m.R, tier) : 0;
    m.sAw = a; m.sFear = f; m.sMil = g;
    { const pf = on ? Math.min(1, Math.max(0, (m.R - 0.9) / 0.6)) * 0.6 : 0; if (pf > m.sFear) m.sFear = pf; if (pf > m.sAw) m.sAw = pf; } if (m.scareK > 0) { m.sFear = Math.max(m.sFear, m.scareK); m.sAw = Math.max(m.sAw, m.scareK); mx = Math.max(mx, 50); }   /* STORY: chapter 2, the beach runs (js/story_beats.js) */
    if (m.subm) { m.sAw = -1; m.sFear = 0; m.sMil = 0; }   /* STORY:water a swimmer with its head under the surface is seen by nobody (js/swim.js) */
    if (a > 0.004) mx = Math.max(mx, rNotice(m.R) * 1.25); if (f > 0.004) mx = Math.max(mx, rPanic(m.R, 1));
    if (g > MIL_ON && nh < 8 && !m.subm) S.hostile[nh++] = m;   /* SWIM: tanks, helicopters and jets do not shoot at what they cannot see */
  }
  for (let i = S.down.length - 1; i >= 0; i--) { const e = S.down[i]; if (!e.alive || !(e.rx && e.rx.trip > 0)) S.down.splice(i, 1); }   /* eaten where it lay, or calm again: its place is free (eight of them and nobody fell or was helped up any more) */
  S.nh = nh; S.max = mx > 0 ? mx + 8 : 0; S.nNote = Math.max(0, S.nNote - dt * 0.7);
  if (S.flash) S.flash.update(dt);
}
export function dispose(E) { const S = E.rxs; if (S && S.flash) { S.flash.dispose(); S.flash = null; } }
let warmF = null;
export function warmFlash() { if (!warmF) { const g = new THREE.Group(); const F = new Flashes(g); F.pts.visible = true; warmF = g; } return warmF; }   /* a stand-in phone-flash Points for the shader warmup: the real one is made on the first flash, and its program used to compile mid-game. Kept, never disposed, so the compiled program stays */

// ------------------------------------------------------------------
// phone-camera flash sprites: one additive Points object (round glow texture), a ring buffer of 40 flashes, 0 cost while idle
// ------------------------------------------------------------------
class Flashes {
  constructor(group) {
    const N = this.N = 40; this.life = new Float32Array(N); this.i = 0; this.group = group; this.n = 0;
    const g = (this.geo = new THREE.BufferGeometry()); this.pos = new Float32Array(N * 3); this.col = new Float32Array(N * 3);
    g.setAttribute('position', new THREE.BufferAttribute(this.pos, 3).setUsage(THREE.DynamicDrawUsage)); g.setAttribute('color', new THREE.BufferAttribute(this.col, 3).setUsage(THREE.DynamicDrawUsage));
    g.boundingSphere = new THREE.Sphere(new THREE.Vector3(), 1e6);
    let map = null; try { const c = document.createElement('canvas'); c.width = c.height = 32; const x = c.getContext('2d'), gr = x.createRadialGradient(16, 16, 0, 16, 16, 16); gr.addColorStop(0, 'rgba(255,255,255,1)'); gr.addColorStop(0.25, 'rgba(255,255,255,0.8)'); gr.addColorStop(1, 'rgba(255,255,255,0)'); x.fillStyle = gr; x.fillRect(0, 0, 32, 32); map = new THREE.CanvasTexture(c); } catch (e) { /* no DOM (node tests): square points */ }
    this.map = map; this.mat = new THREE.PointsMaterial({ size: 0.55, sizeAttenuation: true, vertexColors: true, map, transparent: true, depthWrite: false, blending: THREE.AdditiveBlending });
    this.pts = new THREE.Points(g, this.mat); this.pts.frustumCulled = false; this.pts.visible = false; this.pts.renderOrder = 6; group.add(this.pts);
  }
  add(x, y, z) { const k = this.i; this.i = (k + 1) % this.N; const p = this.pos; p[k * 3] = x; p[k * 3 + 1] = y; p[k * 3 + 2] = z; this.life[k] = 0.13; this.geo.attributes.position.needsUpdate = true; this.pts.visible = true; this.n++; }
  update(dt) {
    if (!this.pts.visible) return; let any = false; const L = this.life, c = this.col;
    for (let k = 0; k < this.N; k++) { const l = L[k]; if (l > 0) { const nl = l - dt; L[k] = nl; const u = nl > 0 ? nl / 0.13 : 0, b = 3.2 * u * u; c[k * 3] = b; c[k * 3 + 1] = b; c[k * 3 + 2] = b * 0.92; any = true; } else if (c[k * 3] !== 0) c[k * 3] = c[k * 3 + 1] = c[k * 3 + 2] = 0; }
    this.geo.attributes.color.needsUpdate = true; if (!any) this.pts.visible = false;
  }
  dispose() { this.group.remove(this.pts); this.geo.dispose(); this.mat.dispose(); if (this.map) this.map.dispose(); }
}

// ------------------------------------------------------------------
// sensing
// ------------------------------------------------------------------
let sP = 0, sMF = null, sA = 0, sMN = null, sDN = 0, sDF = 0;     // scratch results of sense(): panic / monster that scares, awareness / monster watched, distances
function newRx(e) { return { s: 0, t: 0, h: hz(e.id, 1), cu: 0.05 + 0.9 * hz(e.id, 2), ph: hz(e.id, 3) < 0.28, kid: hz(e.id, 4) < 0.22, m: null, p: 0, fl: 0.2 + 2 * hz(e.id, 5), sc: 0, trip: 0, rd: 0, lean: 0, go: 0, v: 0, vm: 0.82 + 0.36 * hz(e.id, 10) }; }
function sense(e, rx, mons) {
  sP = 0; sMF = null; sA = 0; sMN = null; sDN = 1e9; sDF = 1e9;
  for (let i = 0, n = mons.length; i < n; i++) {
    const m = mons[i], a = m.sAw; if (!(a > 0.004)) continue;          // fear > 0 implies awareness > 0
    const dx = m.x - e.x, dz = m.z - e.z, d = Math.sqrt(dx * dx + dz * dz), f = m.sFear;
    if (f > 0.004) { const p = f * (0.75 + 0.5 * rx.h); if (p > sP && d < (m.scareK > 0 ? 42 : rPanic(m.R, p))) { sP = p; sMF = m; sDF = d; } }
    if (a > rx.cu && d < rNotice(m.R) * (rx.s ? 1.25 : 1) && d < sDN) { sA = a; sMN = m; sDN = d; }
  }
}
// generic "who scares this animal / fish / boat" test: radius = (A sk + B R)(C + (1 - C) awareness) + fear (D sk + F R), sk = skR(R): the absolute-metre terms shrink with a small monster
function scare(e, mons, A, B, C, D, F) {
  let best = null, bd = 1e18;
  for (let i = 0, n = mons.length; i < n; i++) {
    const m = mons[i], a = m.sAw; if (!(a >= 0)) continue; const sk = skR(m.R), r = (A * sk + B * m.R) * (C + (1 - C) * a) + m.sFear * (D * sk + F * m.R), dx = m.x - e.x, dz = m.z - e.z, d2 = dx * dx + dz * dz;
    if (d2 < r * r && d2 < bd) { bd = d2; best = m; }
  }
  return best;
}
// ---- SMALL START ---- tiny prey (<= 0.5 m, edible by a monster below the reference size) startles at a few body lengths and bolts, but never faster than 0.8x the monster's own speed,
// so a hatchling can always run it down. Returns the monster to bolt from (or null); fleeSp() applies the speed cap to such a bolt.
const ST_SIZE = 0.5;
function startle(e, mons) {
  if (e.size > ST_SIZE) return null; let best = null, bd = 1e18;
  for (let i = 0, n = mons.length; i < n; i++) {
    const m = mons[i]; if (!m.alive || m.intro > 0 || m.R >= REF_R || e.size > EAT_MAX * m.R) continue;
    const r = 4 * (m.R + e.size), dx = m.x - e.x, dz = m.z - e.z, d2 = dx * dx + dz * dz; if (d2 < r * r && d2 < bd) { bd = d2; best = m; }
  }
  return best;
}
// a startled bolt darts and glides (speed pulses between 0.55x and 1x of the cap) so a chaser gains on it in the glides
const fleeSp = (E, e, m, mul, bolt) => { const sp = e.spd * mul; return bolt ? Math.min(sp, Math.max(0.8 * (m.speed ? m.speed() : 1), 0.6 * e.spd) * (0.55 + 0.45 * Math.abs(Math.sin(E.t * 4 + e.phase)))) : sp; };
const sfx = (m, name, x, z, v) => { const G = m && m.game; if (G && G.sfx) G.sfx(name, x, z, v, 1); };

// ------------------------------------------------------------------
// civilians
// ------------------------------------------------------------------
// the old everyday behaviour (walk the sidewalk loop / wander an area), used whenever nobody is reacting
function calm(E, e, dt) {
  const w = e.walk, a = e.area, sp = e.spd, t = E.t, rx = e.rx; const rainy = WX.rain > 0.15 && !e.indoor && !e.stand && hz(e.id, 21) < 0.62; if (rainy ? e.pose !== 5 : e.pose && !e.stand) E.pose(e, rainy ? 5 : 0);   /* CITY LIFE: umbrellas up */
  if (e.stand) {   /* CITY LIFE: sits, waits or talks where it was put; walks back there after a fright */
    const q = e.stand, dx = q.x - e.x, dz = q.z - e.z, d = Math.hypot(dx, dz);
    if (d > 0.12) { if (e.pose) E.pose(e, 0); const st = Math.min(d, sp * dt); e.x += dx / d * st; e.z += dz / d * st; e.yaw = dampAngle(e.yaw, Math.atan2(dx, dz), 8, dt); e.oy = 0; e.y = E.groundY(e.x, e.z); return; }
    if (q.y === undefined) q.y = e.y; e.y = q.y; E.pose(e, q.sit ? 6 : hz(e.id, 22) < 0.14 ? 1 : 0); e.oy = q.oy; e.yaw = dampAngle(e.yaw, q.yaw + 0.22 * Math.sin(t * 0.5 + e.phase) * Math.sin(t * 0.23 + e.phase * 2), 4, dt); e.pitch = q.sit ? 0 : 0.03 * Math.sin(t * 0.8 + e.phase); e.roll = 0; return;
  }
  if (rx && rx.hd) unhide(e, rx);
  if (rx && rx.xw) { e.yaw = dampAngle(e.yaw, crossing(E, e, rx, 2.2, dt), 10, dt); e.oy = bob(t, e.phase, 7, 0.04); e.pitch = damp(e.pitch, 0, 6, dt); return; }
  if (w && rx && rx.of) { rx.of = Math.abs(rx.of) < 0.03 ? 0 : damp(rx.of, 0, 1.2, dt); w.s += w.dir * sp * dt; const ty = onLoop(E, e, w, rx.of); e.yaw = dampAngle(e.yaw, ty, 14, dt); e.oy = bob(t, e.phase, 7, 0.04); e.pitch = damp(e.pitch, 0, 6, dt); e.roll = damp(e.roll, 0, 6, dt); return; }
  if (w) {
    if (!w.g && Math.random() < dt * 0.02) w.dir = -w.dir;
    w.s += w.dir * sp * dt; const p = E.city.loopPos(w.b, w.s, w.edge), L2 = 2 * w.edge, u = ((w.s % L2) + L2) % L2, k = Math.min(1, u, L2 - u), of = (w.lat || 0) * k; e.x = p.x + Math.cos(p.yaw) * of; e.z = p.z - Math.sin(p.yaw) * of;   /* CITY LIFE: not all on one line */ const ty = p.yaw + (w.dir < 0 ? Math.PI : 0); e.yaw = rx ? dampAngle(e.yaw, ty, 14, dt) : ty; e.y = PLAT + 0.2;
  } else if (a) {
    if (e.tx === undefined || Math.hypot(e.tx - e.x, e.tz - e.z) < 0.6 || Math.random() < dt * 0.05) { if (Math.random() < 0.55) { e.tx = e.x; e.tz = e.z; e.idle = 1 + Math.random() * 3; } else { e.tx = a.x + (Math.random() * 2 - 1) * a.hx; e.tz = a.z + (Math.random() * 2 - 1) * a.hz; if (wet(E, e, e.tx, e.tz)) { e.tx = e.x; e.tz = e.z; e.idle = 1 + Math.random() * 2; } } }
    if (e.idle > 0) e.idle -= dt;
    else { const dx = e.tx - e.x, dz = e.tz - e.z, d = Math.hypot(dx, dz); if (d > 0.1) { e.x += dx / d * sp * dt; e.z += dz / d * sp * dt; e.yaw = dampAngle(e.yaw, Math.atan2(dx, dz), 8, dt); } }
    e.x = clamp(e.x, a.x - a.hx - 0.2, a.x + a.hx + 0.2); e.z = clamp(e.z, a.z - a.hz - 0.2, a.z + a.hz + 0.2);
    if (e.indoor) e.y = e.fixedY; else e.y = E.groundY(e.x, e.z);
  }
  if (e.idle > 0) { e.oy = 0; if (rx) e.pitch = damp(e.pitch, 0, 6, dt); e.roll = 0.02 * Math.sin(t * 0.7 + e.phase); return; }   /* CITY LIFE: weight in the walk: the body sinks when the legs are apart and leans over the leg that carries it (the same stride as model_fx.js: 4.3 radians a metre) */
  { const q = Math.sin((e.x + e.z * 0.83) * 4.3 / Math.max(0.05, e.s)); e.oy = -0.052 * q * q * e.s; e.roll = 0.035 * Math.cos((e.x + e.z * 0.83) * 4.3 / Math.max(0.05, e.s)); e.pitch = 0.045; return; }
  if (rx) { e.pitch = damp(e.pitch, 0, 6, dt); e.roll = damp(e.roll, 0, 6, dt); }
}
// ---- SIEGE ---- people in the street of a city under attack: they spill over the kerb, cross to the next block away from the monster (so a street fills with a stream of runners),
// look back, press themselves into doorways and pull each other up. Only while CROWD.on; one small object per crossing, nothing per frame.
function onLoop(E, e, w, of) { const p = E.city.loopPos(w.b, w.s, w.edge), c = Math.cos(p.yaw), s = Math.sin(p.yaw); e.x = p.x + c * of; e.z = p.z - s * of; e.y = of > 2.4 ? E.groundY(e.x, e.z) : PLAT + 0.2; return p.yaw + (w.dir < 0 ? Math.PI : 0); }   /* of: metres from the walking line towards the road */
function crossing(E, e, rx, v, dt) {
  const q = rx.xw, dx = q.x - e.x, dz = q.z - e.z, d = Math.hypot(dx, dz), st = v * dt;
  if (d <= st + 0.05) { e.x = q.x; e.z = q.z; rx.xw = null; rx.of = 0; rx.rd = 0; e.walk = { b: q.b, s: q.s, dir: q.dir, edge: q.edge, lat: 0 }; e.y = PLAT + 0.2; return e.yaw; }
  e.x += dx / d * st; e.z += dz / d * st; e.y = E.groundY(e.x, e.z); return Math.atan2(dx, dz);
}
const loopS = (b, x, z, g) => { const t = (v) => clamp(v, -g, g) + g, L = 2 * g; const X = x - b.cx, Z = z - b.cz; return Math.abs(X) > Math.abs(Z) ? (X > 0 ? L + t(Z) : 3 * L + t(-Z)) : Z < 0 ? t(X) : 2 * L + t(-X); };
function tryCross(E, e, rx, w, sx, sz) {   /* at a corner: the neighbour block that lies best away from (sx, sz) */
  const b = w.b, g = w.edge, X = e.x - b.cx, Z = e.z - b.cz; if (!b.sp && b.i === undefined) return false; if (Math.abs(X) < g - 4 || Math.abs(Z) < g - 4 || !E.city.blocks) return false;
  const ax = e.x - sx, az = e.z - sz, d = Math.hypot(ax, az) || 1, ux = Math.sign(X), uz = Math.sign(Z), sX = ax * ux / d, sZ = az * uz / d, alongX = sX > sZ; if ((alongX ? sX : sZ) < 0.3) return false;
  const n = E.city.blocks.get(E.city.bkey(b.i + (alongX ? ux : 0), b.j + (alongX ? 0 : uz))); if (!n || (n.sp && n.sp.blocks && n.sp.blocks.length > 1)) return false;
  const x = n.cx + (alongX ? -ux : ux) * g, z = n.cz + (alongX ? uz : -uz) * g; if (Math.hypot(x - e.x, z - e.z) > 45) return false;
  /* on along the street: the side of the new block that leads further away */
  const s = loopS(n, x, z, g), p1 = E.city.loopPos(n, s + 2, g), p2 = E.city.loopPos(n, s - 2, g); rx.xw = { b: n, s, edge: g, x, z, dir: Math.hypot(p1.x - sx, p1.z - sz) > Math.hypot(p2.x - sx, p2.z - sz) ? 1 : -1 }; CROWD.stats.cross++; return true;
}
function doorway(E, e, rx, w) {   /* the wall beside the pavement; false when there is none */
  const p = E.city.loopPos(w.b, w.s, w.edge), c = Math.cos(p.yaw), s = Math.sin(p.yaw); for (let q = 0.8; q < 7; q += 0.6) if (E.city.solidAt(p.x - c * q, PLAT + 1.2, p.z + s * q)) { rx.hd = { of: -Math.max(0, q - 0.95), t: 7 + 9 * rx.h, yaw: Math.atan2(c, -s), sy: e.sy }; CROWD.stats.hide++; return true; } return false;
}
function unhide(e, rx) { e.sy = rx.hd.sy; rx.hd = null; }
// ---- LIFE ---- open water (sea / lake) at (x, z): area walkers and grazing animals do not walk into it (one height lookup, only when a target is picked or while fleeing)
const wet = (E, e, x, z) => !e.indoor && E.world.heightAt(x, z) < 0.05;
/** ---- LIFE ---- flee target inside a box area: straight away from (sx, sz), turned by `spread`; when the area edge (or water) leaves less than minRun metres that way,
 *  run along the edge instead, on a side kept per entity (e.fs) so a cornered crowd splits both ways instead of piling into the fence. Writes e.tx / e.tz. */
function fleeTarget(E, e, a, sx, sz, spread, dist, minRun, dry) {
  const dx = e.x - sx, dz = e.z - sz, d = Math.hypot(dx, dz) || 1, c = Math.cos(spread), s = Math.sin(spread), ux = (dx * c - dz * s) / d, uz = (dx * s + dz * c) / d, m2 = minRun * minRun;
  let tx = clamp(e.x + ux * dist, a.x - a.hx, a.x + a.hx), tz = clamp(e.z + uz * dist, a.z - a.hz, a.z + a.hz);
  if ((tx - e.x) * (tx - e.x) + (tz - e.z) * (tz - e.z) < m2 || (dry && wet(E, e, e.x + (tx - e.x) * 0.25, e.z + (tz - e.z) * 0.25))) {
    if (!e.fs) e.fs = hz(e.id, 12) < 0.5 ? -1 : 1;
    for (let k = 0; k < 2; k++) {
      const qx = clamp(e.x + (-uz * e.fs * 0.92 + ux * 0.38) * dist, a.x - a.hx, a.x + a.hx), qz = clamp(e.z + (ux * e.fs * 0.92 + uz * 0.38) * dist, a.z - a.hz, a.z + a.hz);
      if ((qx - e.x) * (qx - e.x) + (qz - e.z) * (qz - e.z) >= m2 && !(dry && wet(E, e, e.x + (qx - e.x) * 0.25, e.z + (qz - e.z) * 0.25))) { tx = qx; tz = qz; break; }
      e.fs = -e.fs;
    }
  }
  e.tx = tx; e.tz = tz;
}
// move away from (sx, sz) at speed v: loop walkers pick the sidewalk direction that increases the distance (re-evaluated 2.5x per second), area walkers run to a point 14 m out
function awayStep(E, e, rx, sx, sz, v, dt, spread) {
  const w = e.walk, a = e.area;
  if (w && rx.xw) return crossing(E, e, rx, v, dt);
  if (w) {
    rx.rd -= dt; if (rx.rd <= 0) { rx.rd = 0.4; if (CROWD.on && rx.s === 3 && tryCross(E, e, rx, w, sx, sz)) return crossing(E, e, rx, v, dt); const p1 = E.city.loopPos(w.b, w.s + 2 * w.dir, w.edge), p2 = E.city.loopPos(w.b, w.s - 2 * w.dir, w.edge); const da = Math.hypot(p1.x - sx, p1.z - sz), db = Math.hypot(p2.x - sx, p2.z - sz); if (db > da + 0.5) w.dir = -w.dir; }
    w.s += w.dir * v * dt; if (CROWD.on || rx.of) { rx.of = damp(rx.of || 0, CROWD.on && rx.s === 3 ? -0.5 + 4.6 * hz(e.id, 16) : 0, 1.1, dt); return onLoop(E, e, w, rx.of); } const p = E.city.loopPos(w.b, w.s, w.edge); e.x = p.x; e.z = p.z; e.y = PLAT + 0.2; return p.yaw + (w.dir < 0 ? Math.PI : 0);
  }
  if (a) {
    fleeTarget(E, e, a, sx, sz, spread, 14, 2.5, true);
    const mx = e.tx - e.x, mz = e.tz - e.z, md = Math.hypot(mx, mz); if (md > 0.1) { e.x += mx / md * v * dt; e.z += mz / md * v * dt; }
    e.x = clamp(e.x, a.x - a.hx - 0.2, a.x + a.hx + 0.2); e.z = clamp(e.z, a.z - a.hz - 0.2, a.z + a.hz + 0.2); e.y = e.indoor ? e.fixedY : E.groundY(e.x, e.z);
    return md > 0.1 ? Math.atan2(mx, mz) : e.yaw;
  }
  return e.yaw;
}
// drift toward (sx, sz) at speed v (the curious ring): loops pick the closer direction, areas just walk there
function towardStep(E, e, rx, sx, sz, v, dt) {
  const w = e.walk, a = e.area;
  if (w) {
    rx.rd -= dt; if (rx.rd <= 0) { rx.rd = 0.5; const p1 = E.city.loopPos(w.b, w.s + 2 * w.dir, w.edge), p2 = E.city.loopPos(w.b, w.s - 2 * w.dir, w.edge); const da = Math.hypot(p1.x - sx, p1.z - sz), db = Math.hypot(p2.x - sx, p2.z - sz); if (db < da - 0.3) w.dir = -w.dir; }
    w.s += w.dir * v * dt; const p = E.city.loopPos(w.b, w.s, w.edge); e.x = p.x; e.z = p.z; e.y = PLAT + 0.2; return;
  }
  if (a) { const dx = sx - e.x, dz = sz - e.z, d = Math.hypot(dx, dz) || 1; e.x = clamp(e.x + dx / d * v * dt, a.x - a.hx - 0.2, a.x + a.hx + 0.2); e.z = clamp(e.z + dz / d * v * dt, a.z - a.hz - 0.2, a.z + a.hz + 0.2); e.y = e.indoor ? e.fixedY : E.groundY(e.x, e.z); }
}

/* a fleeing person's own mind in the streets (true: it does something else than run this frame) */
function street(E, e, rx, S, m, dt) {
  const d = Math.hypot(m.x - e.x, m.z - e.z);
  if (rx.hd) { const q = rx.hd; q.t -= dt; if (q.t <= 0 || d < 7 + 1.5 * m.R || !e.walk) { unhide(e, rx); rx.nh = E.t + 25; return false; } rx.of = damp(rx.of || 0, q.of, 3.5, dt); onLoop(E, e, e.walk, rx.of); const in0 = Math.abs(rx.of - q.of) < 0.25; e.yaw = dampAngle(e.yaw, in0 ? q.yaw + 0.5 * Math.sin(E.t * 0.9 + e.phase) : q.yaw + Math.PI, 9, dt); e.sy = damp(e.sy, in0 ? 0.68 * q.sy : q.sy, 7, dt); e.pitch = damp(e.pitch, in0 ? 0.12 : 0.2, 7, dt); e.roll = 0; e.oy = in0 ? 0.02 * Math.sin(E.t * 9 + e.phase) + 0.02 : bob(E.t, e.phase, 9, 0.08); return true; }
  if (rx.hp) {   /* helping somebody up */
    const o = rx.hp, ro = o.rx; if (!o.alive || o.abs || !ro || !(ro.trip > 0) || d < 6 + 1.6 * m.R) { rx.hp = null; return false; }
    const dx = o.x - e.x, dz = o.z - e.z, q = Math.hypot(dx, dz); e.yaw = dampAngle(e.yaw, Math.atan2(dx, dz), 10, dt); if (q > 0.9) { const v = Math.min(q - 0.8, 4.5 * dt); e.x += dx / q * v; e.z += dz / q * v; e.y = E.groundY(e.x, e.z); e.oy = bob(E.t, e.phase, 9, 0.08); rx.ht = 0; } else { rx.ht = (rx.ht || 0) + dt; e.pitch = damp(e.pitch, 0.75, 6, dt); e.oy = 0; if (rx.ht > 1.1 && ro.trip > 0.25) ro.trip = 0.25; }
    if (e.walk) { e.walk.s = loopS(e.walk.b, e.x, e.z, e.walk.edge); rx.of = clamp((Math.max(Math.abs(e.x - e.walk.b.cx), Math.abs(e.z - e.walk.b.cz)) - e.walk.edge), -2, 6); } return true;
  }
  rx.mt = (rx.mt || 0.3 * rx.h) - dt; if (rx.lk > 0) rx.lk -= dt; if (rx.mt > 0) return false; rx.mt = 0.35;
  for (const o of S.down) if (o !== e && o.rx && !o.rx.hby && o.alive && !rx.xw && hz(e.id, 15) < 0.6 && Math.abs(o.x - e.x) < 7 && Math.abs(o.z - e.z) < 7 && d > 9 + 2 * m.R) { o.rx.hby = 1; rx.hp = o; rx.ht = 0; CROWD.stats.help++; return false; }
  if (e.walk && !rx.xw && hz(e.id, 14) < 0.24 && !(E.t < rx.nh) && d > 14 + 2.2 * m.R && Math.random() < 0.2 && doorway(E, e, rx, e.walk)) return false;
  if (!(rx.lk > 0) && d > 10 + 1.5 * m.R && Math.random() < 0.07) { rx.lk = 0.55 + 0.4 * rx.h; CROWD.stats.look++; } return false;
}
/** ---- P1:combat ---- a walker is bowled over: lies flat for `dur` seconds, then scrambles up and runs. (ux, uz, push): optional shove in metres */
export function knockFlat(E, e, dur, ux = 0, uz = 0, push = 0) {
  if (e.ai !== 'walker' || !e.alive || e.abs) return false; const rx = e.rx || (e.rx = newRx(e)); rx.s = 3; rx.t = dur + 2 + 2 * rx.h; rx.trip = dur; rx.p = Math.max(rx.p, 0.6); e.hzM = null;
  if (push > 0) { e.x += ux * push; e.z += uz * push; if (!e.indoor) e.y = E.groundY(e.x, e.z); } return true;
}
export function walker(E, e, dt, ctx) {
  if (e.hzM) return;   // ---- P1:combat ---- busy attacking a small monster (combat_world.js drives it)
  if (e.lure && e.lure.t > 0) { // Hypnotic Roar: pulls civilians toward the caster; overrides every reaction (unchanged behaviour)
    e.lure.t -= dt;
    if (e.lure.m && e.lure.m.alive) { const dx = e.lure.m.x - e.x, dz = e.lure.m.z - e.z, d = Math.hypot(dx, dz) || 1; e.x += dx / d * 5 * dt; e.z += dz / d * 5 * dt; e.yaw = Math.atan2(dx, dz); e.y = E.groundY(e.x, e.z); e.oy = Math.abs(Math.sin(E.t * 14 + e.phase)) * 0.15; return; }
  }
  const S = E.rxs; let rx = e.rx;
  if (!rx) { if (!S || !(e.dmin < S.max)) return calm(E, e, dt); rx = e.rx = newRx(e); }  // nobody can react to anything near me: the cheap everyday path
  else if (rx.s === 0 && !(S && e.dmin < S.max)) return calm(E, e, dt);                  // back to normal and the monster is gone / far: skip sensing
  const mons = ctx.monsters, t = E.t; sense(e, rx, mons);
  let s = rx.s;
  // ---- state transitions: 0 calm, 1 watching, 2 stepping back (still calm), 3 fleeing ----
  if (sP > FLEE_ON) {
    if (s !== 3) { S.stats.flee++; rx.go = 0.08 + 0.42 * hz(e.id, 8) * (1 - 0.5 * Math.min(1, sP)); rx.v = Math.min(rx.v || 0, e.spd || 1.5); if (sP > 0.3 && t - S.tScream > 0.5 + rx.h) { S.tScream = t; sfx(sMF, 'scream', e.x, e.z, 0.45 + 0.5 * sP); } rx.sc = 2 + 5 * rx.h; rx.rd = 0; }
    s = 3; rx.t = 3 + 3 * rx.h; rx.p = sP; rx.m = sMF;
  } else if (s === 3) { rx.t -= dt; if (rx.t <= 0) { s = 0; rx.trip = 0; } }
  if (s !== 3) {
    if (sA > 0) {
      if (s === 0) { S.stats.notice++; rx.fl = 0.3 + 2.5 * rx.h; if (++S.nNote >= 3 && t - S.tOoh > 7 && e.dmin < 260) { S.nNote = 0; S.tOoh = t; sfx(sMN, 'ooh', e.x, e.z, 0.9); } }
      rx.m = sMN; rx.t = 3 + 4 * rx.h; s = sDN < rBack(sMN.R) ? 2 : 1;
    } else if (s !== 0) { rx.t -= dt; if (rx.t <= 0) { s = 0; rx.m = null; } else if (s === 2) s = 1; }
  }
  if (rx.m && !rx.m.alive) rx.m = null; rx.s = s; if (rx.hd && s !== 3) unhide(e, rx);
  if (s === 0) return calm(E, e, dt);
  const m = rx.m, hasM = !!m;
  { let p = 0; if (s === 3) p = rx.trip > 0 || rx.hd ? 4 : rx.go > 0 ? (rx.h > 0.55 ? 2 : 4) : rx.lk > 0 && rx.h > 0.6 ? 3 : rx.h < 0.12 ? 2 : 7; else if (s === 1) p = rx.ph ? 1 : rx.h > 0.8 ? 3 : rx.h < 0.16 ? 2 : 4; else if (s === 2) p = rx.ph ? 1 : 4; if (s === 3 || e.stand) e.oy = Math.max(0, e.oy); E.pose(e, p); }   /* CITY LIFE: run, film, point, hands on the head */
  if (s === 3) { // ---- flee: speed grows with panic; crowds spread out; a few trip ----
    if (rx.trip > 0) { rx.trip -= dt; e.pitch = damp(e.pitch, 1.35, 14, dt); e.oy = 0.03; if (rx.trip <= 0) { e.pitch = 0.2; rx.hp = null; rx.hby = 0; const D = S.down, i = D.indexOf(e); if (i >= 0) D.splice(i, 1); } return; }
    const sx = hasM ? m.x : e.x, sz = hasM ? m.z : e.z;
    if (rx.go > 0) { // ---- LIFE ---- startle: a beat of turning to look, flinching back, then the bolt (each person has their own reaction time, so a crowd does not move as one)
      rx.go -= dt; e.yaw = dampAngle(e.yaw, Math.atan2(sx - e.x, sz - e.z), 10, dt); e.pitch = damp(e.pitch, -0.22, 14, dt); e.roll = damp(e.roll, 0, 8, dt); e.oy = rx.go > 0.06 ? 0.05 * Math.min(1, rx.go * 6) : 0; return;
    }
    if (CROWD.on && hasM && street(E, e, rx, S, m, dt)) return;
    const sp = (3.6 + 2.8 * Math.min(1, rx.p)) * rx.vm * (rx.kid ? 0.78 : 1); rx.v = Math.min(sp, (rx.v || 0) + 10 * dt);   // ---- LIFE ---- break into a run (~0.4 s to full speed), own top speed per person
    const ty = awayStep(E, e, rx, sx, sz, rx.v, dt, (rx.h - 0.5) * 1.1 + 0.32 * Math.sin(t * 0.8 + e.phase)); e.yaw = dampAngle(e.yaw, rx.lk > 0 ? ty + clamp(angDiff(ty, Math.atan2(sx - e.x, sz - e.z)), -1.9, 1.9) : ty, rx.lk > 0 ? 7 : 12, dt);
    const run = rx.v / sp, f = 9 + 1.6 * rx.v;   // stride rate grows with speed; lean, sway and bounce with it
    e.pitch = damp(e.pitch, 0.08 + 0.16 * run, 8, dt); e.roll = Math.sin(t * f * 0.5 + e.phase) * 0.07 * run; e.oy = bob(t, e.phase, f * 0.5, 0.03 + 0.1 * run);
    if (rx.p > 0.5 && Math.random() < dt * 0.02 * rx.p) { rx.trip = 1.3 + Math.random(); if (CROWD.on && S.down.length < 8) { rx.trip += 2.5; S.down.push(e); } }
    rx.sc -= dt; if (rx.sc <= 0) { rx.sc = 4 + 6 * rx.h; if (rx.p > 0.3 && t - S.tScream > 1.3) { S.tScream = t; sfx(m, 'scream', e.x, e.z, 0.4 + 0.4 * rx.p); } }
    return;
  }
  // ---- watching (1) / stepping back (2): stop what they were doing, face the monster ----
  e.idle = 1;                                                   // area walkers: their own wander timer is parked
  let d = 1e9, ring = 0;
  if (hasM) {
    const dx = m.x - e.x, dz = m.z - e.z; d = Math.sqrt(dx * dx + dz * dz); ring = ringR(m.R, rx.h);
    e.yaw = dampAngle(e.yaw, Math.atan2(dx, dz), 5 + 3 * rx.h, dt);
    if (s === 2) { const w = e.walk; if (w || e.area) { awayStep(E, e, rx, m.x, m.z, 1.7, dt, 0); } e.pitch = damp(e.pitch, -0.2, 8, dt); e.roll = damp(e.roll, 0, 6, dt); e.oy = bob(t, e.phase, 6, 0.06); return; } // calm step back, still facing it
    if (d > ring * 1.1 + 1) towardStep(E, e, rx, m.x, m.z, 1.1, dt);   // curious shuffle into the ring
  }
  // posture: lean back to look up at it; kids hop; every phone holder fires a flash now and then
  e.pitch = damp(e.pitch, -0.05 - 0.1 * (hasM ? m.sAw : 0), 6, dt);
  if (rx.kid) { e.oy = bob(t, e.phase, 5.5, 0.22); e.roll = damp(e.roll, 0, 6, dt); } else { e.oy = 0; e.roll = Math.sin(t * 1.3 + e.phase) * 0.045; }
  if (rx.ph && hasM) { rx.fl -= dt; if (rx.fl <= 0) { rx.fl = 0.8 + 2.4 * Math.random(); if (e.dmin < 140 + 12 * m.R) { const F = S.flash || (S.flash = new Flashes(E.group)); F.add(e.x + Math.sin(e.yaw) * 0.25, e.y + 1.55 * e.s, e.z + Math.cos(e.yaw) * 0.25); } } }
}

// ------------------------------------------------------------------
// animals / fish / boats: (A, B, C, D, F) of scare(): radius = (A + B R)(C + (1 - C) awareness) + fear (D + F R)
// ------------------------------------------------------------------
export function animal(E, e, dt, ctx) {
  if (e.hzM) return;   // ---- P1:combat ---- busy attacking a small monster (combat_world.js drives it)
  const a = e.area; if (!a) return; const mons = ctx.monsters, S = E.rxs, qs = e.s < 1 ? e.s : 1, k = e.k, t = E.t;   // qs: scaled-down instances (a 0.25 crab) use proportionally smaller step / arrival tolerances and flee distance
  let m = e.dmin < 8 ? startle(e, mons) : null; const bolt = !!m;                                        // ---- SMALL START ---- tiny prey bolts from a small monster that could eat it
  if (!m && S && !(e.dmin >= S.max)) m = scare(e, mons, 1.0, 1.3, 0, 14, 10);                            // hatchling: ignored; form 1: only when almost on top of it; form 2+: scared
  let look = null;
  if (!m && S && !(e.dmin >= S.max)) for (let i = 0; i < mons.length; i++) { const q = mons[i]; if (q.sAw > 0.25 && Math.hypot(q.x - e.x, q.z - e.z) < (6 + 5 * q.R) * q.sAw && q.sAw > hz(e.id, 6)) { look = q; break; } }   // aware animals stop and look
  if (m) { fleeTarget(E, e, a, m.x, m.z, (hz(e.id, 11) - 0.5) * 1.1, 15 * qs, 2 * qs, !k.side); e.idle = 0; }   // ---- LIFE ---- scatter (own angle per animal), slide along the area edge, keep out of the water (crabs may)
  else if (look) {
    e.idle = 1; e.tx = e.x; e.tz = e.z; e.y = E.world.heightAt(e.x, e.z); e.yaw = dampAngle(e.yaw, Math.atan2(look.x - e.x, look.z - e.z), k.side ? 8 : 4, dt);
    if (k.side) { e.pitch = damp(e.pitch, -0.3, 8, dt); e.oy = 0; }                                    // ---- LIFE ---- crab: rears up, claws towards the threat
    else if (k.gait && k.speed >= 2) { const y = Math.max(0, Math.sin(t * 10 + e.phase)), on = Math.sin(t * 1.4 + e.phase * 3) > 0; e.oy = on ? y * y * 0.035 * e.size : 0; e.pitch = damp(e.pitch, on ? -0.2 * y : 0, 20, dt); }   // dog: bursts of barking (yap = a little rear)
    else { e.pitch = damp(e.pitch, 0, 6, dt); e.oy = damp(e.oy, 0, 8, dt); }
    return;
  }
  else if (e.tx === undefined || Math.hypot(e.tx - e.x, e.tz - e.z) < 0.6 * qs) { if (Math.random() < 0.6) { e.tx = e.x; e.tz = e.z; e.idle = 1 + Math.random() * 4; } else { e.tx = a.x + (Math.random() * 2 - 1) * a.hx; e.tz = a.z + (Math.random() * 2 - 1) * a.hz; if (!k.side && wet(E, e, e.tx, e.tz)) { e.tx = e.x; e.tz = e.z; e.idle = 1 + Math.random() * 3; } } }
  let v = 0, hopU = 0;
  if (e.idle > 0) e.idle -= dt;
  else {
    const dx = e.tx - e.x, dz = e.tz - e.z, d = Math.hypot(dx, dz);
    if (d > 0.1 * qs) {
      let sp = m ? fleeSp(E, e, m, 3.2, bolt) : e.spd;
      if (k.side) sp *= 0.4 + 0.8 * Math.abs(Math.sin(t * 5.5 + e.phase));                              // ---- LIFE ---- scuttle: bursts and pauses
      else if (k.hop) { hopU = (t * (m ? 3 : 2) + e.phase) % 1; sp = hopU < 0.45 ? sp * 2.2 : 0; }        // hopper: covers ground only in the air
      const st = Math.min(d, sp * dt), dir = Math.atan2(dx, dz); e.x += dx / d * st; e.z += dz / d * st; v = sp;
      if (k.side) { const y1 = dir + Math.PI / 2, y2 = dir - Math.PI / 2; e.yaw = dampAngle(e.yaw, Math.abs(angDiff(e.yaw, y1)) < Math.abs(angDiff(e.yaw, y2)) ? y1 : y2, 10, dt); }   // crabs walk sideways
      else e.yaw = dampAngle(e.yaw, dir, m ? 10 : 6, dt);
      if (k.hop && hopU >= 0.45) v = -1;
    }
  }
  // ---- LIFE ---- body motion: trot / gallop bounce timed to the leg swing (model_fx.js swings legs 4.3 rad per metre), hops, grazing
  if (k.hop) e.oy = v !== 0 && hopU < 0.45 ? Math.sin(hopU / 0.45 * Math.PI) * 0.6 * e.size : damp(e.oy, 0, 12, dt);
  else if (k.gait) {
    if (v > 0) { const w = 4.3 * v / Math.max(0.2, e.s), gal = !!m; e.oy = bob(t, e.phase, w, (gal ? 0.05 : 0.02) * e.size); e.pitch = gal ? Math.sin(t * w * 0.5 + e.phase) * 0.08 : damp(e.pitch, 0, 6, dt); }
    else { e.oy = damp(e.oy, 0, 8, dt); e.pitch = damp(e.pitch, k.speed < 2 && e.idle > 0 ? 0.07 : 0, 2, dt); }   // idle cows / sheep put their heads down to graze
  } else if (k.side) { e.pitch = damp(e.pitch, 0, 6, dt); e.oy = 0; }
  e.y = E.world.heightAt(e.x, e.z);
}
export const fishScare = (e, mons) => (e.k.name === 'whale' ? null : scare(e, mons, 1.2, 1.2, 0.25, 6, 6));
export const boatScare = (e, mons) => scare(e, mons, 3, 1.5, 0.3, 12, 8);
export function fish(E, e, dt, ctx) {
  if (e.hzM) return;   // ---- P1:combat ---- busy attacking a small monster (combat_world.js drives it)
  const k = e.k, S = E.rxs; let m = e.dmin < 8 ? startle(e, ctx.monsters) : null; const bolt = !!m;     // ---- SMALL START ---- tiny fish bolt from a small monster that could eat them (slower than it)
  if (!m && !(e.dmin > (S ? S.max : 0) + 40)) m = fishScare(e, ctx.monsters);
  const flee = !!m, fs = e.size >= 0.38 ? 1 : Math.max(0.05, e.size / 0.38);                           // fs: scaled-down fish swim shallower, in shallower water, with a shorter look-ahead (fs = 1 for every legacy fish)
  if (flee) e.heading = dampAngle(e.heading, Math.atan2(e.x - m.x, e.z - m.z), 5, dt); else if (Math.random() < dt * 0.4) e.heading += (Math.random() - 0.5) * 1.6;
  const sp = (flee ? fleeSp(E, e, m, 2.4, bolt) : e.spd) * (k.ai === 'jelly' ? 0.4 : 1); const mind = (k.name === 'whale' ? 10 : k.size > 2 ? 4 : 1.2) * fs * Math.sqrt(fs);
  const nx = e.x + Math.sin(e.heading) * sp * dt, nz = e.z + Math.cos(e.heading) * sp * dt;
  const ahx = e.x + Math.sin(e.heading) * (sp * 2 + 4 * fs), ahz = e.z + Math.cos(e.heading) * (sp * 2 + 4 * fs);
  if (!E.seaOK(ahx, ahz, mind) || Math.hypot(ahx, ahz) > E.world.E) { e.heading += 2.2 * dt * (e.phase > 50 ? 1 : -1) + dt * 1.5; }
  if (E.seaOK(nx, nz, mind * 0.6)) { e.x = nx; e.z = nz; }
  e.yaw = e.heading + Math.sin(E.t * 6 + e.phase) * (k.ai === 'jelly' ? 0 : 0.12);
  const depthHere = -E.world.heightAt(e.x, e.z), sw = Math.sin(E.t * 0.4 + e.phase), target = fs < 1 ? -e.size * (0.45 + 0.15 * sw) : -(k.yoff || 0.3) - 0.2 - sw * 0.4;   // a scaled-down fish hangs 0.3..0.6 body sizes under the surface = inside the mouth window of the smallest monster that can eat it
  e.y = k.ai === 'jelly' ? (-1.2 + Math.sin(E.t * 0.8 + e.phase) * 0.6) * fs : Math.max(-depthHere + 0.3 * fs, target - (k.name === 'whale' ? 3 : 0));
  if (fs < 1 && e.y > -0.3 * e.size) e.y = -0.3 * e.size;                                             // a tiny fish in the shallows stays under the surface
  e.pitch = k.name === 'whale' ? Math.sin(E.t * 0.5 + e.phase) * 0.06 : 0; e.roll = Math.sin(E.t * 3 + e.phase) * 0.05;
}

// ------------------------------------------------------------------
// military: gated by milAggro. e.mr = { t0 (alert start, -1 idle), dl (response delay s), act (engaged: may fire), goal (monster to drive toward), boost }
// ------------------------------------------------------------------
let MD = 0; const _mz = { x: 0, y: 0, z: 0 };
function newMr(e) { return { t0: -1, dl: 2.2 + 3.2 * hz(e.id, 7), act: false, goal: null, boost: false, born: -1, ft: 0.6 + hz(e.id, 9) }; }
// the monster this unit answers to: the nearest (weighted by size) among those with milAggro > MIL_ON, else null. Distance left in MD.
export function milTarget(E, e) {
  const S = E.rxs; if (!S || !S.nh) return null; let best = null, bs = 1e18;
  for (let i = 0; i < S.nh; i++) { const m = S.hostile[i]; if (!m.alive) continue; const dx = m.x - e.x, dz = m.z - e.z, d = Math.sqrt(dx * dx + dz * dz), sc = d - 6 * m.R; if (sc < bs) { bs = sc; best = m; MD = d; } }
  return best;
}
// alert bookkeeping shared by every military kind; returns the target (or null) and whether the response delay has elapsed (mr.act)
function alert(E, e) {
  const mr = e.mr || (e.mr = newMr(e)), m = milTarget(E, e);
  if (mr.born < 0) mr.born = E.t;
  if (!m) { mr.t0 = -1; mr.act = false; mr.goal = null; return null; }
  if (mr.t0 < 0) mr.t0 = E.t; mr.goal = m; mr.act = E.t - mr.t0 >= mr.dl; return m;
}
// tanks (and SAM launchers, which reuse the tank AI): true = the unit holds position this tick (aiming / firing), false = carry on along the roads
export function tank(E, e, dt, ctx) {
  const m = alert(E, e); if (!m) return false; const mr = e.mr;
  if (MD < 110 + 8 * m.R && ctx.fire) {
    const on = armyAim(e, m, dt), sam = e.k._dk === 'sam';   /* FX: the turret turns, the hull stands; a launcher fires rockets, and less often */
    mr.ft -= dt; if (mr.act && mr.ft <= 0 && on) { mr.ft = (3 + Math.random() * 1.5) * (sam ? 1.65 : 1); ctx.fire(sam ? 'missile' : 'shell', armyMuzzle(e, _mz), m, e); }
    return true;
  }
  if (!mr.boost) { mr.boost = true; e.spd *= 1.6; }              // rolling in: faster than the idle patrol
  return false;
}
// junction choice for a responding vehicle: mostly greedy toward the monster, sometimes random (never stuck in a dead-end loop)
export function milPick(e, opts) {
  const m = e.mr && e.mr.goal; if (!m || !m.alive || Math.random() < 0.15) return opts[(Math.random() * opts.length) | 0];
  let best = opts[0], bd = 1e18; for (let i = 0; i < opts.length; i++) { const q = opts[i], dx = q.x - m.x, dz = q.z - m.z, d = dx * dx + dz * dz; if (d < bd) { bd = d; best = q; } }
  return best;
}
export function heli(E, e, dt, ctx) {
  if (e.down) return armyFall(E, e, dt);   /* FX: shot down */
  const m = alert(E, e), mr = e.mr; let tgt = m;
  if (!tgt) { tgt = e.target && e.target.alive ? e.target : null; if (!tgt || ((E.frame + e.id) & 63) === 0) tgt = E.nearestMon(e, ctx.monsters)[0]; }
  if (e.police && e.target && e.target.alive) tgt = e.target;
  if (!tgt) return; e.target = tgt;
  if (E.t - mr.born < 2.2 + 2 * hz(e.id, 8)) { e.y = damp(e.y, E.groundY(e.x, e.z) + 0.3, 3, dt); return; }   // rotors spooling up on the pad: the lift-off is visible
  if (!e.od) e.od = e.id & 1 ? 1 : -1; e.pb = (e.pb || 0) - dt; if (e.pb <= 0 && E.city.solidAt) {   /* SIEGE: it does not fly through houses: something ahead makes it climb, a tower makes it turn round */
    e.pb = 0.3; const vx = e.x - (e.ox ?? e.x), vz = e.z - (e.oz ?? e.z), v = Math.hypot(vx, vz) || 1; e.ox = e.x; e.oz = e.z; let b = 0; for (let s = 0; s <= 24; s += 8) if (E.city.solidAt(e.x + vx / v * s, e.y + 1.5, e.z + vz / v * s)) { b = s ? 1 : 2; break; }
    if (b) { if (!(e.cl > 0) && E.city.solidAt(e.x + vx / v * 16, e.y + 24, e.z + vz / v * 16)) e.od = -e.od; e.cl = 2.2; }
  }
  if (e.cl > 0) { e.cl -= dt; e.y += 11 * dt; }
  e.orb = (e.orb || Math.random() * 6) + dt * 0.35 * e.od; const rad = e.leave ? 700 : (e.police ? 30 : m ? 35 : 80) + tgt.R * (e.police ? 3.2 : 4), L = e.sl, alt = 12 + tgt.R * 2.0 + (e.police ? 7 + 0.6 * tgt.R : 0) + (L && !L.seen && L.lost > 0 ? 9 : 0);   /* SIEGE: the police keep closer and higher; a crew that has lost it climbs for a better view */
  const tx = tgt.x + Math.cos(e.orb) * rad, tz = tgt.z + Math.sin(e.orb) * rad; const dx = tx - e.x, dz = tz - e.z, d = Math.hypot(dx, dz) || 1; const sp = Math.min(e.spd, d * 0.8 + 2);
  e.x += dx / d * sp * dt; e.z += dz / d * sp * dt; if (!(e.cl > 0)) e.y = damp(e.y, E.groundY(e.x, e.z) + alt, 0.8, dt); e.yaw = dampAngle(e.yaw, Math.atan2(tgt.x - e.x, tgt.z - e.z), 2, dt); e.roll = Math.sin(E.t) * 0.06;
  mr.ft -= dt; if (m && mr.act && !e.police && mr.ft <= 0 && ctx.fire && MD < rad * 3 + 60) { mr.ft = 4 + Math.random() * 2; ctx.fire('missile', armyMuzzle(e, _mz), tgt, e); }
}
export function jet(E, e, dt, ctx) {
  if (e.down) return armyFall(E, e, dt);
  e.x += Math.sin(e.yaw) * e.spd * dt; e.z += Math.cos(e.yaw) * e.spd * dt;
  const m = alert(E, e), mr = e.mr; mr.ft -= dt;
  if (m && mr.act && ctx.fire && mr.ft <= 0 && MD < 500) { mr.ft = 5; ctx.fire('missile', armyMuzzle(e, _mz), m, e); }
  if (Math.hypot(e.x, e.z) > 2400) E.remove(e);
}

// ------------------------------------------------------------------
// combat pressure for the music (0..1): engaged military nearby, incoming shells, a rival that may hurt (after the showdown gate)
// ------------------------------------------------------------------
export function dangerLevel(G) {
  const P = G.player; if (!P || !P.alive) return 0; let d = 0; const R = P.R, ml = G.milList;
  for (let i = 0; i < ml.length; i++) { const e = ml[i]; if (!e.alive || !e.mr || !e.mr.act) continue; const dist = Math.hypot(e.x - P.x, e.z - P.z), rng = 140 + 14 * R; d = Math.max(d, 0.3 * (1 - clamp((dist - rng) / (1.5 * rng), 0, 1)) + 0.55 * (1 - clamp(dist / rng, 0, 1))); }  // floor 0.3 inside the unit's reach, fading to 0 by 2.5x of it: far-off tanks do not hold the tension up
  const pr = G.projectiles; for (let i = 0; i < pr.length; i++) { const p = pr[i]; if (p.target === P) d = Math.max(d, 0.55 + 0.45 * (1 - clamp(Math.hypot(p.x - P.x, p.z - P.z) / 220, 0, 1))); }
  if (G.monsters.length > 1 && pvpOpen(G)) for (let i = 0, ms = G.monsters; i < ms.length; i++) { const m = ms[i]; if (m === P || !m.alive || m.intro > 0) continue; const dist = Math.hypot(m.x - P.x, m.z - P.z), reach = 25 * skR(Math.max(R, m.R)) + 12 * Math.max(R, m.R); d = Math.max(d, 0.8 * (1 - clamp(dist / reach, 0, 1))); }
  return clamp(d, 0, 1);
}
