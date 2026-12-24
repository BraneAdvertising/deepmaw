// ---- EAT FX ---- grab -> into the mouth -> gulp. Presentation only: what is eaten, the mass gained and every game event happen exactly where they did
// (Monster.grab for entities, Game.swallow for monsters); this module only animates the prey and the eater's head on the way down.
//   * a LIVING entity (people, animals, fish, crabs, herds ...) big enough on screen is snatched along an arc into the jaws, held there for a beat while it
//     struggles (limbs flail, a fish flaps), then the jaws close, the head tosses and the throat swallows. Capped per monster and in total; the rest keeps
//     the plain shrink-into-the-mouth path in Entities.update.
//   * a swallowed MONSTER (or the survivor) is clamped in the jaws, lifted, shaken and gulped down into the throat (Game.swallowAnims, ~1.45 s).
// All distances are in units of the eater's R (or the prey's own size), so it reads the same at every scale. No allocation per frame: records are pooled.
import { eatStart, eatTick } from './melee_eat.js';   /* MELEE */
import { GORE } from './bitemarks.js';
import * as THREE from 'three';
import { clamp, lerp, smoothstep, angDiff, TAU } from './util.js';
import { animateMonster } from './monsterModel.js';

const MAX_PER = 5, MAX_PER_AI = 3, MAX_ALL = 14;   /* concurrent grab animations: per player, per CPU monster, in total */
const NO_GRAB = new Set(['Coral atoll', 'Cow art']);   /* 'life' kinds that are scenery, not a creature to snatch */
const FISHY = new Set(['fish', 'whale', 'jelly']);
const _h = new THREE.Vector3(), _c = new THREE.Vector3(), _v = new THREE.Vector3(), _eu = new THREE.Euler(0, 0, 0, 'YXZ');
const pool = []; let active = 0;

/** per-kind cache: centre of the rendered geometry (model units) and how it is held */
function kindInfo(k) {
  let q = k._eatfx; if (q) return q;
  let cx = 0, cy = (k.dims ? k.dims[1] * 0.5 : 0.5), cz = 0; const g = k.geo;
  if (g) { if (!g.boundingBox) g.computeBoundingBox(); const b = g.boundingBox; if (b && isFinite(b.min.y)) { cx = 0.5 * (b.min.x + b.max.x); cy = 0.5 * (b.min.y + b.max.y); cz = 0.5 * (b.min.z + b.max.z); } }
  const person = k.group === 'person' || k.ai === 'walker' || /astronaut/i.test(k.name || '');
  q = k._eatfx = { cx, cy, cz, mode: person ? 0 : FISHY.has(k.ai) ? 2 : 1 };   /* 0 person (held lying across the jaws), 1 beast (held across, upright), 2 fish (held across, flapping) */
  return q;
}
function egOf(m) { const a = m.anim; let g = a.eg; if (!g) { g = a.eg = { n: 0, L: [null, null, null, null, null, null], sw: null, open: 0, hold: 0, turn: 0, lunge: 0, dip: 0, yaw: 0, lift: 0, toss: 0, shake: 0, thr: 0, shY: 0 }; } a.pose = eatPose; return g; }
/** the point between the jaws in world space (the prey's centre is held there). lat: sideways offset, down: below the lip line, both in metres */
function holdPt(m, lat, down, out) {
  const R = m.R, Y = m.yaw + (m.spinOff || 0), fx = Math.sin(Y), fz = Math.cos(Y), mo = m.model.mouth, d = ((mo ? mo.z : 0.93) + 0.07) * R;
  lat += (mo && mo.x || 0) * R; return out.set(m.x + fx * d + fz * lat, m.y + (mo ? mo.y : 1.62) * R - down, m.z + fz * d - fx * lat);
}
/** debug / tests: live grab animations and pooled records */
export const eatFxStats = () => ({ active, pool: pool.length });
const bump = (x, a, b) => (x <= a || x >= b ? 0 : Math.sin(Math.PI * (x - a) / (b - a)));

// ------------------------------------------------------------------------------------------------
// entities
// ------------------------------------------------------------------------------------------------
/** called by Monster.grab right after Entities.beginAbsorb: decide whether this bite deserves the full grab animation (cheap; most do not) */
export function grabFx(m, e) {
  const ab = e.abs; if (!ab || ab.fx || e.cg || e.chunk) return false;
  const k = e.k; if (k.cat !== 'life' || NO_GRAB.has(k.name) || m.human || !m.model || !m.model.parts || !m.model.parts.jaw) return false;
  const G = m.game, R = m.R, P = m.isPlayer; if (!(R > 0) || m.intro > 0 || m.downed > 0) return false;
  if (active >= MAX_ALL) { let n = 0; for (const o of G.monsters) if (o.anim && o.anim.eg) n += o.anim.eg.n; active = n; if (active >= MAX_ALL) return false; }   /* recount: records of a finished game must not hold the budget */
  const ratio = e.size / R; if (ratio < (P ? 0.075 : 0.12) || ratio > 1.3) return false;
  const g0 = m.anim.eg; if (g0 && g0.n >= (P ? MAX_PER : MAX_PER_AI)) return false;
  const cam = G.camera; if (cam) {   /* worth it only if it shows: big enough on screen and not behind the camera */
    const me = cam.matrixWorld.elements, dx = e.x - me[12], dy = e.y - me[13], dz = e.z - me[14], d = Math.sqrt(dx * dx + dy * dy + dz * dz) + 1e-6;
    if (e.size / d < (P ? 0.006 : 0.012)) return false; if (dx * me[8] + dy * me[9] + dz * me[10] > 0.35 * d) return false;
  }
  const g = egOf(m), q = kindInfo(k), r = pool.pop() || {}; const rt = clamp(ratio, 0, 1);
  r.e = e; r.mon = m; r.g = g; r.t = 0; r.at = m.anim.t; r.mode = (e.ai === 'fish' || e.ai === 'whale' || e.ai === 'jelly') ? 2 : q.mode; r.q = q; r.ph = Math.random() * TAU;
  r.tA = 0.2 + 0.1 * rt; r.tB = r.tA + 0.34 + 0.16 * rt; r.dur = r.tB + 0.26 + 0.08 * rt; r.ev = 0; r.w = clamp(ratio / 0.35, 0.3, 1);   /* how hard the head works: a morsel gets a flick, a big catch the full lunge and toss */
  r.cl = clamp(0.07 + 0.45 * rt, 0.08, 0.5); r.kH = Math.min(1, 0.8 / Math.max(0.01, ratio)); r.side = Math.random() < 0.5 ? -1 : 1;
  const i = g.n; r.lat = (i === 0 ? 0 : (i & 1 ? 1 : -1) * Math.ceil(i / 2)) * Math.min(0.22 * R, 0.6 * e.size);
  const s = e.s, cs = Math.cos(e.yaw), sn = Math.sin(e.yaw);   /* the prey's centre where it stood (yaw only: a knocked-over thing is close enough) */
  r.x0 = e.x + (q.cx * cs + q.cz * sn) * s; r.y0 = e.y + e.oy + q.cy * s; r.z0 = e.z + (-q.cx * sn + q.cz * cs) * s;
  r.p0 = e.pitch; r.yw0 = e.yaw; r.r0 = e.roll; e.top = null; e.oy = 0;
  const Y = m.yaw + (m.spinOff || 0), dx = r.x0 - m.x, dz = r.z0 - m.z; holdPt(m, 0, 0, _h);
  r.yawT = clamp(angDiff(Y, Math.atan2(dx, dz)), -0.45, 0.45) * clamp(Math.hypot(dx, dz) / R, 0, 1); r.dip = clamp((_h.y - r.y0) / R, -0.5, 1.3); r.arc = 0.18 * Math.hypot(r.x0 - _h.x, r.y0 - _h.y, r.z0 - _h.z) + 0.1 * e.size;
  g.L[g.n++] = r; ab.fx = r; active++;
  G.sfx('grab', e.x, e.z, 0.8, m.R, m); if (r.mode === 0 && Math.random() < 0.6) G.sfx('scream', e.x, e.z, 0.8, 1);
  return true;
}
function drop(r) { const g = r.g; for (let i = 0; i < g.n; i++) if (g.L[i] === r) { g.L[i] = g.L[--g.n]; g.L[g.n] = null; break; } if (!r.pruned) active = Math.max(0, active - 1); r.e = r.mon = r.g = r.q = null; r.pruned = false; pool.push(r); }

/** Entities.update: advance one grabbed entity; returns true when it is gone (swallowed) */
export function grabTick(r, e, dt) {
  const m = r.mon; r.t += dt; r.at = m.anim.t; const T = r.t;
  if (T >= r.dur || !m.alive || !(m.R > 0)) { drop(r); return true; }
  const G = m.game, R = m.R, q = r.q, g = r.g, Y = m.yaw + (m.spinOff || 0), mode = r.mode;
  holdPt(m, r.lat, (0.02 + 0.27 * r.cl) * R, _h);
  let pitch = 0, yaw = mode === 0 ? Y + r.side * 0.45 : Y + r.side * (Math.PI / 2 - 0.45), roll = mode === 0 ? r.side * Math.PI / 2 : 0, k = r.kH, wob = 0, flail = 0;   /* held across the jaws (a person lying on its side), a little askew so it shows past the snout */
  if (T < r.tA) {   /* snatch: along an arc into the jaws */
    const u = T / r.tA, ee = u * u * (3 - 2 * u); _c.set(lerp(r.x0, _h.x, ee), lerp(r.y0, _h.y, ee) + Math.sin(Math.PI * u) * r.arc, lerp(r.z0, _h.z, ee));
    pitch = lerp(r.p0, pitch, ee); yaw = r.yw0 + angDiff(r.yw0, yaw) * ee; roll = lerp(r.r0, roll, ee); k = lerp(1, r.kH, ee); wob = 0.5 * u; flail = u;
  } else if (T < r.tB) {   /* held in the jaws, struggling */
    if (!(r.ev & 1)) { r.ev |= 1; G.sfx('bite', _h.x, _h.z, 0.55, R); G.sfx('bones', _h.x, _h.z, 0.7, R); }
    _c.copy(_h); wob = 1; flail = 1;
  } else {   /* gulp: into the mouth and down */
    const u = (T - r.tB) / (r.dur - r.tB), Fx = Math.sin(Y), Fz = Math.cos(Y), dz = 0.3 * R + 0.25 * r.e.size * r.kH, ee = smoothstep(0.1, 0.75, u);
    if (!(r.ev & 2)) { r.ev |= 2; G.sfx('gulp', _h.x, _h.z, 0.75, R); }
    _c.set(_h.x - Fx * dz * ee, _h.y - 0.04 * R * ee, _h.z - Fz * dz * ee); k = r.kH * (1 - 0.94 * smoothstep(0.12, 0.8, u)); wob = 1 - u; flail = 1 - u;
    if (u > 0.55 && !(r.ev & 4)) { r.ev |= 4; const sz = Math.max(0.05 * R, 0.35 * r.e.size * r.kH); if (mode === 2) G.fx.spray(_h.x, _h.y, _h.z, sz, 6, 0.6); else G.fx.glow(_h.x, _h.y, _h.z, sz * 1.6, 0.22, 0xffd8b0, 1.1); }
  }
  const ph = r.ph;
  if (mode === 0) { roll += Math.sin(T * 19 + ph) * 0.32 * wob; pitch += Math.sin(T * 27 + ph) * 0.26 * wob; }
  else if (mode === 1) { roll += Math.sin(T * 21 + ph) * 0.36 * wob; pitch += Math.sin(T * 15 + ph) * 0.32 * wob; yaw += Math.sin(T * 11 + ph) * 0.15 * wob; }
  else { yaw += Math.sin(T * 31 + ph) * 0.6 * wob; roll += Math.sin(T * 17 + ph) * 0.22 * wob; pitch += Math.sin(T * 13 + ph) * 0.12 * wob; }
  /* flailing limbs: the limb swing of the instanced people / animals is phased by the instance position (model_fx.js), so a fast little shake makes them kick */
  const j = Math.sin(T * 36 + ph) * (mode === 2 ? 0.06 : 0.2) * r.e.size * k * flail; _c.x += 0.77 * j; _c.z += 0.64 * j;
  e.pitch = pitch; e.yaw = yaw; e.roll = roll; e.sx = e.sy = e.sz = k;
  _v.set(q.cx, q.cy, q.cz).multiplyScalar(e.s * k).applyEuler(_eu.set(pitch, yaw + (e.k.yawOff || 0), roll, 'YXZ'));
  e.x = _c.x - _v.x; e.y = _c.y - _v.y; e.z = _c.z - _v.z;
  return false;
}

// ------------------------------------------------------------------------------------------------
// monsters swallowing monsters (and the survivor)
// ------------------------------------------------------------------------------------------------
const SW_A = 0.3, SW_B = 0.95, SW_D = 1.45;   /* clamp | lift + shake | gulp (seconds) */
/** Game.swallow: the record Game.swallowAnims keeps (fields m / by are read elsewhere) */
export function swallowAnim(G, a, o) {
  if (o.eatRec && o.eatRec.by === a) { const s = o.eatRec; o.eatRec = null; return s; }   /* MELEE: it was held first (js/melee_grab.js): the consume goes on from there */
  const g = egOf(a), grp = o.model.group, hum = !!(o.model && o.model.human), s0 = o.R;
  const mid = hum ? 0.95 / Math.max(1e-6, s0) : 1.05, Y = a.yaw + (a.spinOff || 0);
  const s = { m: o, by: a, t: 0, sx: o.x, sy: o.y, sz: o.z, s0, mid, hum, yaw0: o.yaw + (o.spinOff || 0), side: Math.random() < 0.5 ? -1 : 1, ev: 0, at: a.anim.t, done: false, kH: Math.min(1, 0.45 * a.R / Math.max(1e-6, s0)), yawT: 0, dip: 0 };
  holdPt(a, 0, 0, _h); const dx = o.x - a.x, dz = o.z - a.z; s.yawT = clamp(angDiff(Y, Math.atan2(dx, dz)), -0.4, 0.4); s.dip = clamp((_h.y - (o.y + 1.1 * s0)) / a.R, -0.4, 1.2);
  grp.rotation.order = 'YXZ'; eatStart(G, s); if (!s.gl) g.sw = s; return s;   /* MELEE: two GLB monsters: js/melee_eat.js. A person, or the procedural models: the clamp, lift, shake, gulp below */
}
/** Game.step: advance one swallow; returns true when the victim is gone */
export function swallowTick(G, s, dt) {
  if (s.gl) return eatTick(G, s, dt);
  const a = s.by, o = s.m, grp = o.model.group, R = a.R; s.t += dt; s.at = a.anim.t; const T = s.t;
  if (T >= SW_D || !(R > 0)) { grp.visible = false; s.done = true; if (a.alive && a.anim.eg && a.anim.eg.sw === s) { a.roarT = 0.9; G.sfx('roar', a.x, a.z, 1, R, a); } return true; }
  const g = a.anim.eg || egOf(a), Y = a.yaw + (a.spinOff || 0), hy = Y, hr = s.side * Math.PI / 2;
  holdPt(a, 0, (0.08 + 0.06 * s.kH) * R, _h);
  let k = s.kH, rx = 0, ry = hy, rz = hr; const ph = T * 17;
  if (T < SW_A) {   /* the jaws clamp on and pull it in */
    const u = T / SW_A, ee = u * u * (3 - 2 * u), my = s.sy + s.mid * s.s0;
    _c.set(lerp(s.sx, _h.x, ee), lerp(my, _h.y, ee) + Math.sin(Math.PI * u) * 0.15 * R, lerp(s.sz, _h.z, ee));
    k = lerp(1, s.kH, ee); ry = s.yaw0 + angDiff(s.yaw0, hy) * ee; rz = hr * ee; rx = 0;
  } else if (T < SW_B) {   /* lifted and shaken */
    if (!(s.ev & 1)) { s.ev |= 1; G.sfx('bite', _h.x, _h.z, 1, R); G.sfx('bones', _h.x, _h.z, 1, R); if (GORE.on && G.fx.ichor) G.fx.ichor(_h.x, _h.y, _h.z, Math.max(0.2, 0.5 * s.s0), o.pal && o.pal.glowHex || 0xff6040, Math.sin(Y), Math.cos(Y), 10); if (a.isPlayer || o.isPlayer) G.fx.addShake(0.7); }
    _c.copy(_h); rz += Math.sin(ph) * 0.3; rx = Math.sin(T * 11) * 0.25;
  } else {   /* gulped down into the throat */
    const u = (T - SW_B) / (SW_D - SW_B), Fx = Math.sin(Y), Fz = Math.cos(Y), ee = smoothstep(0.08, 0.8, u), dz = 0.4 * R;
    if (!(s.ev & 2)) { s.ev |= 2; G.sfx('swallow', a.x, a.z, 1, R); if (a.isPlayer || o.isPlayer) G.fx.addShake(0.9); }
    _c.set(_h.x - Fx * dz * ee, _h.y - 0.1 * R * ee, _h.z - Fz * dz * ee); k = s.kH * (1 - 0.97 * smoothstep(0.1, 0.85, u)); rz += Math.sin(ph) * 0.3 * (1 - u);
  }
  /* the victim struggles: legs kick, arms flail, mouth open */
  if (s.hum) { const B = o.model.B; if (B) { B.rig.rotation.set(0, 0, 0); B.rig.position.set(0, 0, 0); for (let i = 0; i < 2; i++) { const sd = i ? 1 : -1; B.arms[i].a.rotation.x = -2.3 + Math.sin(T * 21 + i * 2) * 0.8; B.arms[i].a.rotation.z = sd * (0.4 + 0.3 * Math.sin(T * 17 + i)); B.arms[i].b.rotation.x = -0.4 - 0.4 * Math.sin(T * 23 + i); B.legs[i].a.rotation.x = Math.sin(T * 19 + i * Math.PI) * 0.9; B.legs[i].b.rotation.x = 0.4 + 0.5 * Math.sin(T * 19 + i * Math.PI + 1); } B.head.rotation.x = -0.4; } }
  else if (o.anim && o.model.parts && o.model.parts.jaw) { const st = o.anim; st.t += dt; st.speedN = 1.2; st.stride = 11; st.air = 1; st.hit = 0.45 + 0.4 * Math.sin(T * 13); st.roar = 0.7; st.down = 0; st.wind = 0; st.crouch = 0; st.breath = 0; st.charge = 0; st.swipe = 0; st.look = Math.sin(T * 9); st.turn = Math.sin(T * 7) * 0.8; st.tailSwing = Math.sin(T * 12) * 0.6; st.pose = null; animateMonster(o.model, st, dt); }
  const sc = Math.max(0.001, s.s0 * k); grp.rotation.set(rx, ry, rz, 'YXZ'); grp.scale.setScalar(sc);
  _v.set(0, s.mid * sc, 0).applyEuler(grp.rotation); grp.position.set(_c.x - _v.x, _c.y - _v.y, _c.z - _v.z);
  return false;
}

// ------------------------------------------------------------------------------------------------
// the eater's head: called from animateMonster (st.pose) after the base pose, before the mouth point is measured
// ------------------------------------------------------------------------------------------------
export function eatPose(M, st, dt) {
  const g = st.eg, p = M.parts; if (!g || !p || !p.jaw || !p.neck) return;
  const now = st.t; let open = 0, hold = 0, turn = 0, lunge = 0, dip = 0, yaw = 0, lift = 0, toss = 0, shake = 0, thr = 0;
  for (let i = g.n - 1; i >= 0; i--) {
    const r = g.L[i]; if (now - r.at > 0.25) { g.L[i] = g.L[--g.n]; g.L[g.n] = null; if (!r.pruned) { r.pruned = true; active = Math.max(0, active - 1); } continue; }   /* stale (its entity list was rebuilt): forget it */
    const T = r.t; let o = 0, l = 0, li = 0, to = 0, sh = 0, th = 0, ho = 0, tu = 0;
    if (T < r.tA) { const u = T / r.tA; o = smoothstep(0, 0.6, u) * (0.4 + 0.6 * r.w); l = smoothstep(0, 1, u); }
    else if (T < r.tB) { const u = (T - r.tA) / (r.tB - r.tA); o = lerp(0.4 + 0.6 * r.w, r.cl, smoothstep(0, 0.22, u)); l = 1 - smoothstep(0, 0.55, u); li = smoothstep(0, 0.5, u); sh = Math.sin(Math.PI * u) * (0.35 + 0.65 * r.cl); ho = 1; tu = r.side * 0.3 * smoothstep(0, 0.35, u); }
    else { const u = (T - r.tB) / (r.dur - r.tB); o = u < 0.3 ? lerp(r.cl, 0.55, u / 0.3) : 0.55 * (1 - smoothstep(0.3, 0.75, u)); li = 1 - u; to = bump(u, 0, 1); th = bump(u, 0.45, 1); ho = 1 - smoothstep(0, 0.3, u); tu = r.side * 0.3 * (1 - smoothstep(0, 0.6, u)); }
    const w = r.w; l *= w; li *= w; to *= w; sh *= w; tu *= w; th *= w;
    if (Math.abs(tu) > Math.abs(turn)) turn = tu; if (ho > hold) hold = ho; if (o > open) open = o; if (l > lunge) { lunge = l; dip = r.dip; yaw = r.yawT; } if (li > lift) lift = li; if (to > toss) toss = to; if (sh > shake) shake = sh; if (th > thr) thr = th;
  }
  let big = 0; const s = g.sw;
  if (s) {
    if (s.done || now - s.at > 0.25) g.sw = null;
    else {
      const T = s.t; big = 1; let o = 0, l = 0, li = 0, to = 0, sh = 0, th = 0, ho = 0;
      if (T < SW_A) { const u = T / SW_A; o = 1.15 * smoothstep(0, 0.55, u) * (1 - smoothstep(0.82, 1, u)) + 0.55 * smoothstep(0.82, 1, u); l = smoothstep(0, 1, u); }
      else if (T < SW_B) { const u = (T - SW_A) / (SW_B - SW_A); o = 0.55; ho = 1; l = 1 - smoothstep(0, 0.4, u); li = 1.6 * smoothstep(0, 0.35, u); sh = 2.6 * smoothstep(0, 0.15, u) * (1 - smoothstep(0.8, 1, u)); }
      else { const u = (T - SW_B) / (SW_D - SW_B); o = u < 0.3 ? lerp(0.55, 1.05, u / 0.3) : 1.05 * (1 - smoothstep(0.3, 0.8, u)); li = 1.6 * (1 - u); to = 1.5 * bump(u, 0, 1); th = 1.6 * bump(u, 0.35, 1); ho = 1 - smoothstep(0, 0.25, u); }
      if (ho > hold) hold = ho; if (o > open) open = o; if (l > lunge) { lunge = l; dip = s.dip; yaw = s.yawT; } if (li > lift) lift = li; if (to > toss) toss = to; if (sh > shake) shake = sh; if (th > thr) thr = th;
    }
  }
  const k = 1 - Math.exp(-24 * Math.max(dt, 0.001));
  g.open += (open - g.open) * k; g.hold += (hold - g.hold) * k; g.turn += (turn - g.turn) * k; g.lunge += (lunge - g.lunge) * k; g.dip += (dip - g.dip) * k; g.yaw += (yaw - g.yaw) * k; g.lift += (lift - g.lift) * k; g.toss += (toss - g.toss) * k; g.shake += (shake - g.shake) * k; g.thr += (thr - g.thr) * k;
  if (g.open + g.lunge + g.lift + g.toss + g.shake + g.thr + Math.abs(g.turn) < 0.003) { g.shY = 0; if (!g.n && !g.sw) st.pose = null; return; }
  const f = big ? 3.3 : 5.2, shY = Math.sin(now * TAU * f) * 0.07 * g.shake; g.shY = shY;
  const pitch = g.lunge * g.dip * 0.5 - (big ? 0.2 : 0.3) * g.lift - 0.45 * g.toss;   /* + = head down */
  p.neck.rotation.x += 0.45 * pitch; p.head.rotation.x += 0.55 * pitch; if (p.spine) p.spine.rotation.x += 0.12 * g.lunge * Math.max(0, g.dip) - 0.05 * g.toss;
  p.head.rotation.y += g.yaw * g.lunge * 0.6 + g.turn + shY; p.head.rotation.z += shY * 1.4;
  p.jaw.rotation.x = lerp(Math.max(p.jaw.rotation.x, g.open * 0.95), g.open * 0.95, g.hold);   /* while it holds the prey the jaws clamp on it, whatever else the base pose wants */
  if (p.chest && g.thr > 0.001) { const b = 1 + 0.07 * g.thr; p.chest.scale.x *= b; p.chest.scale.z *= b; }
}
