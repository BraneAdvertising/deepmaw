// THE CONSUME (owner: the melee lane): a monster eats another one. How depends on the size ratio q = eater R / prey R and on who eats:
//   q <= 1.8  'two'    too big for one mouthful: head first down to the waist, torn off, chewed, then the rest       (SKRITCH gnaws it down in many small bites)
//   q <= 3.5  'clamp'  clamped across the jaws, lifted, shaken, two gulps, the legs last                             (GORMAUL holds it in both hands and bites it like a fruit)
//   q <= 8    'grab'   a hand takes it, lifts it to the mouth, swallowed whole                                      (DEEPMAW's arms are too short: it stoops, hooks it with both hands, throws the head back)
//   q > 8     'snap'   scooped up, tossed, caught
// FERROX eats no flesh: it lifts the prey to its chest furnace, where it turns to light and is drawn in. Only the picture is made here: mass, score and messages happen in Game.swallow, as ever.
// The prey vanishes by a cut through its bind pose that travels from head to feet (bitemarks.js setCut), always sitting on the mouth: it slides in, it does not shrink.
import * as THREE from 'three';
import { clamp, lerp, smoothstep, TAU } from './util.js';
import { animateMonster } from './monsterModel.js';
import { SPEC, kzOf } from './melee.js';
import { sitesOf, skel, aimMouth, aimHand, mouthPt, handPt, wpos, armReach, QUAD, stoop, REG } from './melee_rig.js';
import { hitStop } from './melee_feel.js';
import { triumph } from './finish.js';
import { setCut, clearCut, bmOf, GORE } from './bitemarks.js';
const V3 = THREE.Vector3, Q4 = THREE.Quaternion, M4 = THREE.Matrix4;
export const STYLE_Q = [1.8, 3.5, 8];
export const styleOf = (q) => (q <= STYLE_Q[0] ? 'two' : q <= STYLE_Q[1] ? 'clamp' : q <= STYLE_Q[2] ? 'grab' : 'snap');
const DUR = { engulf: 2.5, clamp: 2.1, heron: 2.08, fruit: 2.2, snap: 1.1, harvest: 2.2 };
const _p = new V3(), _q = new V3(), _r = new V3(), _s = new V3(), _u = new V3(), _v = new V3(), _w = new V3(), _I = new V3(), _F = new V3(), _S = new V3(), _D = new V3(), _T = new V3(), _H = new V3(), _q0 = new Q4(), _q1 = new Q4(), _m = new M4(), UP = new V3(0, 1, 0), _o = { k: 0, R: 1, max: 1, wet: false, quad: false, roll: 0, hands: true };

/** the long axis of a body, head to feet, in its bind pose: where a cut at height d goes through, and which bone carries it */
function axisOf(c) {
  const f = c.form; if (f._ax) return f._ax; const b = f.bones, P = (n) => b[n].position, hp = P('hips'), hd = P('head'), U = new V3(hd[0] - hp[0], hd[1] - hp[1], hd[2] - hp[2]).normalize(), L = []; const K = skel(c);
  for (const n of ['hips', 'spine_1', 'spine_2', 'chest', 'neck_1', 'neck_2', 'head']) if (b[n]) { const p = P(n); L.push({ n, i: K.bones.findIndex((x) => x.name === n), p: new V3(p[0], p[1], p[2]), d: p[0] * U.x + p[1] * U.y + p[2] * U.z }); }
  for (const n in b) if (/^(x_)?tail_\d+$/.test(n)) { const p = P(n), d = p[0] * U.x + p[1] * U.y + p[2] * U.z; if (d < L[0].d - 0.1 && L.every((x) => Math.abs(x.d - d) > 0.05)) L.push({ n, i: K.bones.findIndex((x) => x.name === n), p: new V3(p[0], p[1], p[2]), d }); }   /* the tail goes last */
  L.sort((x, y) => x.d - y.d); const S = sitesOf(c); let hi = -1e9, lo = 1e9; for (let i = 0; i < S.n; i++) { const d = S.P[i * 3] * U.x + S.P[i * 3 + 1] * U.y + S.P[i * 3 + 2] * U.z; if (d > hi && S.reg[i] <= REG.neck) hi = d; if (d < lo) lo = d; } if (hi < -1e8) hi = L[L.length - 1].d + 0.3; hi = Math.max(hi, L[L.length - 1].d + 0.15);
  const g = (n) => (L.find((x) => x.n === n) || L[0]).d; return (f._ax = { U, L, hi: hi + 0.1, lo: lo - 0.05, hip: g('hips'), chest: g('chest'), neck: g('neck_1') });
}
/** the cut's way from section d0 to the feet and the end of the tail (k 0..1): a long tail takes only the last quarter */
function sweep(A, d0, k) { const m = Math.min(d0, Math.max(A.lo, A.hip - 0.55)); return k < 0.75 ? lerp(d0, m, k / 0.75) : lerp(m, A.lo, (k - 0.75) * 4); }
/** centre of the section at height d (bind space); returns the bone index carrying it */
function section(A, d, out) {
  const L = A.L, n = L.length; if (d <= L[0].d) { out.copy(L[0].p).addScaledVector(A.U, d - L[0].d); return L[0].i; } if (d >= L[n - 1].d) { out.copy(L[n - 1].p).addScaledVector(A.U, d - L[n - 1].d); return L[n - 1].i; }
  for (let i = 1; i < n; i++) if (d <= L[i].d) { const k = (d - L[i - 1].d) / Math.max(1e-5, L[i].d - L[i - 1].d); out.copy(L[i - 1].p).lerp(L[i].p, k); return k > 0.5 ? L[i].i : L[i - 1].i; } return L[0].i;
}
/** that point in the world, on the posed body */
function secWorld(c, d, out) { const A = axisOf(c), K = skel(c), i = section(A, d, out); _m.multiplyMatrices(K.bones[i].matrixWorld, K.boneInverses[i]); return out.applyMatrix4(_m); }

/** the record of a consume before it is decided (js/melee_grab.js): null when it cannot be shown with the GLB bodies */
export function eatPlan(G, a, o) { const s = { m: o, by: a, t: 0, sx: o.x, sy: o.y, sz: o.z, s0: o.R, mid: 1.05, hum: false, yaw0: o.yaw + (o.spinOff || 0), side: Math.random() < 0.5 ? -1 : 1, ev: 0, at: a.anim.t, done: false, kH: 1, yawT: 0, dip: 0 }; eatStart(G, s); return s.gl ? s : null; }
/** the prey is let go: whole again */
export function eatDrop(s) { const c = kzOf(s.m); if (c) clearCut(c); const e = kzOf(s.by); if (e && e.K && s.how === 'harvest') e.K.uKzB.value.setRGB(0, 0, 0); s.m.model.group.visible = true; s.done = true; }
export function eatStart(G, s) {
  const a = s.by, o = s.m, c = kzOf(a), p = kzOf(o); s.gl = false; if (!c || !p || s.hum || !skel(p)) return; const q = a.R / Math.max(1e-9, o.R), sp = a.palKey, wet = !!(a.subm || (a.swim && a.swim.on)); s.q = q; s.style = styleOf(q); s.wet = wet; s.gl = true;
  s.how = sp === 'ferrox' ? 'harvest' : s.style === 'snap' ? 'snap' : sp === 'skritch' && !wet ? 'fruit' : s.style === 'two' ? 'engulf' : sp === 'gormaul' && !wet ? 'fruit' : s.style === 'clamp' || wet ? 'clamp' : 'heron';
  s.nb = sp === 'skritch' ? (q <= 1.8 ? 7 : q <= 3.5 ? 5 : 4) : q <= 3.5 ? 3 : 1; s.two = sp === 'skritch' || (sp === 'ferrox' ? q < 2.4 : q < 3.5); s.dur = DUR[s.how] * (s.how === 'harvest' ? (q > 8 ? 0.65 : 1) : s.how === 'fruit' ? (sp === 'skritch' ? 0.95 : s.nb === 1 ? 0.8 : 1.1) : 1);
  const g = o.model.group; s.p0 = g.position.clone(); s.quat = g.quaternion.clone(); s.y0 = a.y; s.d = 1e9; s.ch = 0; s.lost = 0; s.hand = a.palKey === 'gormaul' || Math.sin(a.yaw) * (o.z - a.z) - Math.cos(a.yaw) * (o.x - a.x) > 0 ? 'R' : 'L'; s.xf = new V3(); s.flop = 0; s.dirt = false; clearCut(p);
}
/** put the prey so that its section d lies at the world point T, its head direction along V (unit): kq how fast it turns there, kp how much of the way it moves */
function place(s, p, d, T, V, dt, kq, kp = 1) {
  const g = s.m.model.group, A = axisOf(p); if (s.grab) { const w = (0.07 + 0.22 * (s.kick || 0)) * Math.sin(s.wob * 21); V.addScaledVector(_S, w).normalize(); }   /* it struggles in the grip */ _q0.setFromAxisAngle(UP, s.yaw0); _s.copy(A.U).applyQuaternion(_q0); const dt2 = clamp(_s.dot(V), -1, 1); _u.crossVectors(_s, V); if (_u.lengthSq() < 1e-9) _u.set(1, 0, 0); _q1.setFromAxisAngle(_u.normalize(), Math.acos(dt2)).multiply(_q0); s.quat.slerp(_q1, 1 - Math.exp(-kq * dt));
  g.quaternion.copy(s.quat); g.scale.setScalar(s.s0); g.updateMatrixWorld(true); secWorld(p, d, _s); _s.subVectors(T, _s).multiplyScalar(kp); g.position.add(_s); g.updateMatrixWorld(true);
}
/** the cut follows the lips: everything of the prey beyond section d is gone; r: how wide the torn end is (prey R) */
function cutAt(s, p, d, r) { const A = axisOf(p); if (d >= A.hi - 0.02) return; const i = section(A, d, _s); s.d = d; setCut(p, A.U.x, A.U.y, A.U.z, d, _s.x, _s.y, _s.z, r * smoothstep(A.lo - 0.05, A.lo + 0.35, d) * (1 - 0.7 * smoothstep(A.hip - 0.2, A.hip - 0.8, d)) + 0.02, i); }
const ease = (a, b, x) => smoothstep(a, b, x);
/** chewing: jaw angle */
const chew = (T, f, lo, hi) => lo + (hi - lo) * (0.5 - 0.5 * Math.cos(T * TAU * f));
function splash(G, a, o, p, k, n) { const col = o.pal && o.pal.glowHex || 0xff6040; if (o.palKey === 'ferrox') G.fx.sparks(p.x, p.y, p.z, Math.min(3, 0.4 * o.R), n, 0xffc060); if (GORE.on && G.fx.ichor && o.palKey !== 'ferrox') G.fx.ichor(p.x, p.y, p.z, Math.max(0.05, k * o.R), col, Math.sin(a.yaw), Math.cos(a.yaw), n); else G.fx.glow(p.x, p.y, p.z, 0.6 * k * o.R, 0.25, 0xffe0b0, 1); }
function once(s, bit) { if (s.ev & (1 << bit)) return false; s.ev |= 1 << bit; return true; }
function mouthOpts(a, k, max, roll, wet) { _o.k = k; _o.R = a.R; _o.max = max; _o.roll = roll; _o.wet = wet; _o.quad = !!QUAD[a.palKey]; return _o; }

/** advance and pose one consume; true when it is over */
export function eatTick(G, s, dt) {
  const a = s.by, o = s.m, c = kzOf(a), p = kzOf(o), g = o.model.group; if (!c || !p || !(a.R > 0)) { if (p) clearCut(p); g.visible = false; s.done = true; a.melK = 1; return true; }
  const cine = G.cine && G.cine.active || G.endings && G.endings.active; if (s.t1 === undefined) s.t1 = s.t; s.t += dt * (cine ? Math.max(1, (s.dur - s.t1) / 1.45) : 1);   /* a cut-scene that shows it is cut for the old length */ s.at = a.anim.t; const T = s.t, R = a.R;
  if (T >= s.dur || !a.alive || a.downed > 0) { const ok = T >= s.dur; if (!ok) { G.fx.glow(g.position.x, g.position.y + o.R, g.position.z, o.R * 2, 0.4, o.pal.glowHex, 1.4); } g.visible = false; clearCut(p); s.done = true; a.melK = 1; if (ok && a.alive && !triumph(a, o)) { a.roarT = 0.9; G.sfx('roar', a.x, a.z, 1, R, a); } return true; }
  eatFrame(G, s, dt); return false;
}
/** pose both bodies at the record's time s.t */
export function eatFrame(G, s, dt) {
  const a = s.by, o = s.m, c = kzOf(a), p = kzOf(o), g = o.model.group, T = s.t, R = a.R; if (!c || !p) return; a.melK = s.grab ? 0.3 : 0.45; a.eatN = G.t; s.s0 = o.R;
  // ---- the prey struggles for as long as there is most of it left
  const A = axisOf(p), alive = clamp((Math.min(s.d, A.hi) - A.hip) / Math.max(0.05, A.chest - A.hip), 0, 1), st = o.anim; st.t += dt; st.speedN = 1.2 * alive; st.stride = 11; st.air = 1; st.hit = 0.4 * alive * (0.6 + 0.4 * Math.sin(T * 13)); st.roar = 0.8 * alive; st.down = 0; st.wind = 0; st.crouch = 0; st.breath = 0; st.charge = 0; st.swipe = 0; st.look = Math.sin(T * 9) * alive; st.turn = Math.sin(T * 7) * 0.8 * alive; st.tailSwing = Math.sin(T * 12) * 0.6 * alive; st.pose = null; g.scale.setScalar(s.s0); g.visible = true; animateMonster(o.model, st, dt);
  a.model.group.updateMatrixWorld(true); _F.set(Math.sin(a.yaw), 0, Math.cos(a.yaw)); _S.set(_F.z, 0, -_F.x);   /* forward, left */
  HOW[s.how](G, s, a, o, c, p, T, dt, R, A);
}
/** the mouth holds the prey: lips at section d, the body hanging out along -I */
function inMouth(s, p, c, d, dt, k, kq, V) { mouthPt(c, k, _T); place(s, p, d, _T, V, dt, kq); }
function inward(c, out) { mouthPt(c, 0, out); mouthPt(c, 1, _w); return out.subVectors(_w, out).normalize(); }
/** the head goes up, jaws to the sky: h 0..1 */
function headUp(a, c, R, h, k, wet, sway = 0, roll = 0) { mouthPt(c, 0, _p); wpos(c.bones.chest, _q); _T.copy(_q).addScaledVector(_F, (0.75 - 0.3 * h) * R).addScaledVector(UP, (0.55 + 0.5 * h) * R).addScaledVector(_S, sway * R); _T.lerp(_p, 0.25); _D.copy(_F).multiplyScalar(1 - 0.75 * h).addScaledVector(UP, 0.15 + 1.2 * h).normalize(); aimMouth(c, _T, _D, 1, mouthOpts(a, 0, 0.12, roll, wet)); }
const HOW = {
  engulf(G, s, a, o, c, p, T, dt, R, A) {
    const w = SPEC[a.palKey].wid * s.q, d1 = lerp(A.hip, A.chest, 0.45), quadP = QUAD[o.palKey], mz = Math.max(0.6, a.model.mouth.z);
    /* it is dragged in front of the eater, bent back */ const lean = T < 0.95 ? 0.3 : 0.3 + 1.0 * ease(0.95, 1.35, T) - 0.2 * ease(1.6, 1.8, T); _v.copy(UP).multiplyScalar(quadP ? 0.75 : 1).addScaledVector(_F, lean).addScaledVector(_S, quadP ? 0.35 * s.side : 0.12 * s.side).normalize(); const V = _I.copy(_v);
    if (T < 1.72) {
      _T.set(a.x, a.y, a.z).addScaledVector(_F, (mz + 0.05) * R + 0.12 * o.R).addScaledVector(UP, (A.hip * 0.92) * o.R * (1 - 0.45 * ease(0.95, 1.4, T))); place(s, p, A.hip, _T, V, dt, 9, 1 - Math.exp(-dt * (6 + 30 * ease(0, 0.3, T))));
      const adv = 0.5 * ease(0.32, 0.45, T) + 0.5 * ease(0.55, 0.72, T), d = lerp(A.hi, d1, adv), wr = ease(0.72, 0.8, T) * (1 - ease(0.93, 1.02, T)), sw = Math.sin((T - 0.72) * TAU * 5) * wr;
      if (T < 0.97) { secWorld(p, d, _H); _D.copy(V).multiplyScalar(-0.75).addScaledVector(_F, 0.75).normalize(); const pull = 0.35 * R * ease(0.86, 0.97, T); _H.addScaledVector(_S, (a.palKey === 'gormaul' ? 0.3 : 0.12) * sw * R - (a.palKey === 'gormaul' ? s.side * pull : 0)).addScaledVector(UP, 0.5 * pull); aimMouth(c, _H, _D, ease(0.02, 0.28, T), mouthOpts(a, 0.3, 1.2, SPEC[a.palKey].roll * sw, s.wet)); c.setJaw(T < 0.3 ? lerp(5, 72, ease(0, 0.2, T)) : lerp(56, 30, ease(0.7, 0.8, T))); if (adv > 0.01) cutAt(s, p, d, Math.min(0.36, w)); }
      else { cutAt(s, p, d1, 0.33); const h = ease(0.97, 1.15, T) * (1 - ease(1.55, 1.72, T)); headUp(a, c, R, 0.35 * h, 0, s.wet); c.setJaw(T < 1.5 ? chew(T - 0.97, 3.4, 5, 26) : lerp(5, 66, ease(1.5, 1.68, T))); if (T > 1.55) { secWorld(p, d1, _H); _D.copy(V).multiplyScalar(-0.6).addScaledVector(_F, 0.5).addScaledVector(UP, -0.4).normalize(); aimMouth(c, _H, _D, ease(1.55, 1.72, T), mouthOpts(a, 0.25, 1.2, 0, s.wet)); } }
      if (T > 0.3 && once(s, 0)) { mouthPt(c, 0, _H); G.sfx('bite', _H.x, _H.z, 1, R); G.sfx('bones', _H.x, _H.z, 1, R); splash(G, a, o, _H, 0.6, 8); if (a.isPlayer || o.isPlayer) G.fx.addShake(0.6); }
      if (T > 0.95 && once(s, 1)) { hitStop(G, 0.9, true, a, o); secWorld(p, d1, _H); splash(G, a, o, _H, 0.9, 14); G.sfx(o.palKey === 'ferrox' ? 'plate' : 'tear', _H.x, _H.z, 1, R); G.sfx('chomp', _H.x, _H.z, 1, R); if (a.isPlayer || o.isPlayer) G.fx.addShake(0.8); }
      if (T > 1.35 && once(s, 2)) G.sfx('gulp', a.x, a.z, 1, R);
      if (!s.wet && !QUAD[a.palKey] || a.palKey === 'gormaul') grip(s, a, c, p, lerp(A.hip, d1, 0.6), R, ease(0.05, 0.3, T) * (1 - ease(1.62, 1.72, T)), 0.24);
    } else {
      const h = ease(1.72, 1.95, T) * (1 - 0.5 * ease(2.3, 2.5, T)); headUp(a, c, R, h, 0, s.wet); const d = sweep(A, d1, 0.45 * ease(1.85, 1.98, T) + 0.55 * ease(2.08, 2.25, T)); c.setJaw(T < 2.25 ? lerp(40, 30, ease(1.72, 1.8, T)) + 16 * Math.sin(T * 26) * ease(1.85, 1.9, T) : 30 * (1 - ease(2.25, 2.35, T))); inward(c, _I); inMouth(s, p, c, d, dt, 0.35, 16, _I); cutAt(s, p, d, Math.min(0.34, w)); throat(c, T, 1.95, 2.45);
      if (once(s, 3)) { mouthPt(c, 0, _H); G.sfx('chomp', _H.x, _H.z, 1, R); splash(G, a, o, _H, 0.5, 6); } if (T > 2.08 && once(s, 4)) { G.sfx('swallow', a.x, a.z, 1, R); if (a.isPlayer || o.isPlayer) G.fx.addShake(0.7); } if (T > 2.26) o.model.group.visible = false;
    }
  },
  clamp(G, s, a, o, c, p, T, dt, R, A) {   /* across the jaws, lifted, shaken; then head first in two gulps */
    const w = SPEC[a.palKey].wid * s.q * 0.9, sh = ease(0.6, 0.7, T) * (1 - ease(1.0, 1.1, T)), sw = Math.sin((T - 0.6) * TAU * 4.2) * sh;
    if (T < 0.3) { s.m.model.group.updateMatrixWorld(true); secWorld(p, A.chest, _H); pullIn(s, a, p, A.chest, R, dt, T); secWorld(p, A.chest, _H); _D.subVectors(_H, mouthPt(c, 0, _q)).normalize(); _D.addScaledVector(_F, 0.4).normalize(); aimMouth(c, _H, _D, ease(0, 0.27, T), mouthOpts(a, 0.35, 1.0, 0, s.wet)); c.setJaw(lerp(5, 72, ease(0, 0.18, T))); hook(s, a, c, p, A, R, ease(0.05, 0.27, T)); return; }
    if (once(s, 0)) { mouthPt(c, 0, _H); G.sfx('chomp', _H.x, _H.z, 1, R); G.sfx('bones', _H.x, _H.z, 1, R); splash(G, a, o, _H, 0.8, 10); if (a.isPlayer || o.isPlayer) G.fx.addShake(0.7); }
    const up = 0.3 * ease(0.3, 0.6, T) + 0.65 * ease(1.05, 1.25, T) - 0.4 * ease(1.9, 2.1, T); headUp(a, c, R, up, 0, s.wet, 0.2 * sw, 0.4 * sw); inward(c, _I); const tn = ease(1.05, 1.25, T); _v.copy(_S).multiplyScalar(s.side).addScaledVector(UP, 0.25 + 0.3 * sw).normalize(); _v.lerp(_I, tn).normalize();
    const g1 = ease(1.22, 1.36, T), g2 = ease(1.58, 1.78, T), d = T < 1.22 ? lerp(A.chest, A.hi, tn) : sweep(A, lerp(A.hi, lerp(A.hip, A.chest, 0.4), g1), g2); inMouth(s, p, c, d, dt, 0.4, T < 0.6 ? 12 : 24, _I.copy(_v)); if (T > 1.22) cutAt(s, p, d, Math.min(0.34, w));
    c.setJaw(T < 1.05 ? lerp(60, 26, ease(0.3, 0.36, T)) : T < 1.8 ? lerp(26, 48, ease(1.05, 1.2, T)) - 18 * ease(1.36, 1.42, T) * (1 - ease(1.5, 1.58, T)) : 40 * (1 - ease(1.8, 1.92, T))); throat(c, T, 1.3, 1.95);
    if (sh > 0.4 && (s.dr = (s.dr || 0) - dt) < 0) { s.dr = 0.12; mouthPt(c, 0, _H); splash(G, a, o, _H, 0.35, 3); } if (T > 1.25 && once(s, 1)) G.sfx('gulp', a.x, a.z, 1, R); if (T > 1.6 && once(s, 2)) { hitStop(G, 0.6, true, a, o); G.sfx('swallow', a.x, a.z, 1, R); if (a.isPlayer || o.isPlayer) G.fx.addShake(0.6); } if (T > 1.8) o.model.group.visible = false;
  },
  heron(G, s, a, o, c, p, T1, dt, R, A) {   /* arms too short to reach its own mouth: one hand grabs the prey and lifts it to the chest, the head bows to it, a flip into the jaws, head back, two gulps */
    const dh = lerp(A.hip, A.chest, 0.4), T = T1 - 0.6;
    if (T1 < 0.36) { pullIn(s, a, p, dh, R, dt, T1 * 0.9, 0.6); secWorld(p, dh, _H); stoop(c, _H, R, ease(0, 0.3, T1), false); aimHand(c, s.hand, _H, ease(0.02, 0.32, T1), 5); c.setJaw(6 + 20 * ease(0.1, 0.3, T1)); s.xf.copy(_H); return; }
    if (T1 < 1.02) {
      if (once(s, 5)) { G.sfx('grab', s.xf.x, s.xf.z, 1, R, a); if (a.isPlayer || o.isPlayer) G.fx.addShake(0.35); }
      const sg = s.hand === 'L' ? 1 : -1, u = ease(0.36, 0.72, T1), w = ease(0.62, 0.86, T1), f = ease(0.86, 1.02, T1); stoop(c, s.xf, R, 1 - u, false); wpos(c.bones['upperarm_' + s.hand], _H).addScaledVector(_F, 0.86 * armReach(c, s.hand, R)).addScaledVector(_S, -0.12 * sg * R).addScaledVector(UP, 0.12 * R); _H.lerpVectors(s.xf, _H, u); s.hy = (s.hy || new V3()).copy(_H);
      if (w > 0) { _T.copy(_H).addScaledVector(UP, (A.hi - dh) * o.R); _D.copy(_F).multiplyScalar(-0.25).addScaledVector(UP, -1).normalize(); aimMouth(c, _T, _D, w * (1 - 0.35 * f), mouthOpts(a, 0.1, 0.3, 0, s.wet)); }
      aimHand(c, s.hand, _H, 1, 6); handPt(c, s.hand, _T); if (f <= 0) s.hy.copy(_T); _H.copy(f <= 0 ? _T : s.hy); mouthPt(c, 0.35, _p); _H.lerp(_p, f); _H.y += 0.3 * R * Math.sin(Math.PI * f); _v.copy(UP).addScaledVector(_F, -0.2).normalize(); place(s, p, lerp(dh, A.chest, f), _H, _I.copy(_v), dt, 12); c.setJaw(lerp(14, 72, ease(0.6, 0.84, T1)) * (1 - 0.55 * ease(0.97, 1.02, T1))); return;
    }
    if (once(s, 0)) { mouthPt(c, 0, _H); G.sfx('grab', _H.x, _H.z, 1, R, a); G.sfx('bite', _H.x, _H.z, 1, R); splash(G, a, o, _H, 0.6, 6); if (a.isPlayer || o.isPlayer) G.fx.addShake(0.45); }
    const up = ease(0.42, 0.85, T) - 0.4 * ease(1.33, 1.5, T); headUp(a, c, R, up, 0, s.wet, 0.05 * Math.sin(T * 22) * (1 - ease(0.8, 1, T))); inward(c, _I); const tn = ease(0.5, 0.85, T); _v.copy(_S).multiplyScalar(s.side).addScaledVector(UP, 0.3).normalize().lerp(_I, tn).normalize(); const hop = 0.28 * R * Math.sin(Math.PI * clamp((T - 0.82) / 0.18, 0, 1)), d = T < 0.95 ? lerp(A.chest, A.hi, tn) : sweep(A, A.hi, 0.5 * ease(0.95, 1.08, T) + 0.5 * ease(1.18, 1.32, T));   /* tossed a little, caught, two swallows */
    mouthPt(c, 0.35, _T).addScaledVector(UP, hop); _s.copy(_v); place(s, p, d, _T, _I.copy(_s), dt, 20); if (T > 0.95) cutAt(s, p, d, Math.min(0.4, SPEC[a.palKey].wid * s.q)); c.setJaw(T < 0.8 ? 30 : T < 1.0 ? lerp(30, 72, ease(0.8, 0.88, T)) : T < 1.35 ? 34 - 14 * Math.sin((T - 1) * 18) : 26 * (1 - ease(1.35, 1.45, T))); throat(c, T, 1.0, 1.45);
    if (T > 1.0 && once(s, 1)) G.sfx('gulp', a.x, a.z, 1, R); if (T > 1.2 && once(s, 2)) { hitStop(G, 0.5, true, a, o); G.sfx('swallow', a.x, a.z, 1, R); if (a.isPlayer || o.isPlayer) G.fx.addShake(0.5); } if (T > 1.33) o.model.group.visible = false;
  },
  fruit(G, s, a, o, c, p, T, dt, R, A) {   /* held in one hand or both, bitten off from the head down */
    const rat = a.palKey === 'skritch', K = s.dur / 2.2, tg = 0.32 * K, tl = 0.72 * K, te = 2.0 * K, n = s.nb, per = (te - tl) / n, hs = s.two ? ['L', 'R'] : [s.hand], big = s.q <= 1.8, dh = lerp(A.hip, A.chest, big ? 0.1 : 0.3);
    const rr = (rat ? 0.52 : 0.26) * ease(tg, tl, T) * (1 - 0.6 * ease(te, s.dur, T)); c.bones.hips.rotation.x -= rr; c.bones.thigh_L.rotation.x += rr; c.bones.thigh_R.rotation.x += rr; if (rr > 0) c.scene.updateMatrixWorld(true);   /* it sits up */
    const bi = clamp(Math.floor((T - tl) / per), -1, n), bu = clamp((T - tl) / per - bi, 0, 1); let k = T < tl ? 0 : Math.min(1, (bi + ease(rat ? 0.15 : 0.12, rat ? 0.5 : 0.38, bu)) / n); const d = sweep(A, A.hi, k), nod = T < tl ? 0 : Math.sin(Math.PI * clamp(bu / (rat ? 0.7 : 0.55), 0, 1)), tear = !rat && T > tl ? ease(0.4, 0.52, bu) * (1 - ease(0.7, 0.95, bu)) : 0;
    _v.copy(UP).addScaledVector(_F, -0.45).addScaledVector(_S, 0.12 * s.side + 0.12 * Math.sin(T * 15) * (1 - ease(tl, tl + per, T))).normalize(); const V = _I.copy(_v);
    if (T < tg) { pullIn(s, a, p, dh, R, dt, T * 0.7 / K, 0.75); secWorld(p, dh, _H); stoop(c, _H, R, ease(0, tg * 0.8, T), !!QUAD[a.palKey]); for (const h of hs) { _T.copy(_H).addScaledVector(_S, (h === 'L' ? 1 : -1) * (s.two ? 0.3 : 0.05) * o.R); aimHand(c, h, _T, ease(0, tg * 0.85, T), 5); } c.setJaw(8 + 20 * ease(0, tg, T)); s.xf.copy(_H); return; }
    if (once(s, 0)) { G.sfx('grab', s.xf.x, s.xf.z, 1, R, a); if (a.isPlayer || o.isPlayer) G.fx.addShake(0.35); }
    /* the hand carries the hold point so that the section being bitten is at the mouth */ mouthPt(c, 0, _p); const u = ease(tg, tl, T); if (rat) { wpos(c.bones.upperarm_L, _p).lerp(wpos(c.bones.upperarm_R, _q), 0.5).addScaledVector(_F, 0.8 * armReach(c, 'L', R)).addScaledVector(UP, 0.05 * R).addScaledVector(V, (Math.min(d, A.hi) - dh) * o.R * 0.75); }   /* its snout is longer than its arms: it holds the food at its chest and bends the head to it */ _H.copy(_p).addScaledVector(_F, (rat ? 0 : 0.1) * R).addScaledVector(V, -(Math.min(d, A.hi) - dh) * o.R).addScaledVector(_S, tear * 0.22 * R * s.side).addScaledVector(UP, -0.1 * tear * R); if (big) _H.y = Math.max(_H.y, a.y + (dh - A.lo) * 0.55 * o.R);
    _H.lerpVectors(s.xf, _H, u); _H.addScaledVector(_F, 0.25 * R * Math.sin(Math.PI * u)); if (!s.two) { aimHand(c, s.hand, _H, 1, 6); handPt(c, s.hand, _T); _H.lerp(_T, 0.85); } if (k >= 0.999) o.model.group.visible = false; place(s, p, Math.min(dh, Math.max(d - 0.05, A.lo)), _H, V, dt, 14); if (k > 0) cutAt(s, p, d, 0.33);
    if (k < 0.999) { secWorld(p, d, _T); _D.copy(_F).multiplyScalar(rat ? 0.55 : 0.9).addScaledVector(V, rat ? -0.8 : -0.6).addScaledVector(_S, -0.5 * tear * s.side).normalize(); _T.addScaledVector(_S, -tear * 0.25 * R * s.side); aimMouth(c, _T, _D, ease(tl - 0.12, tl, T) * (rat ? 0.75 + 0.25 * nod : 0.4 + 0.6 * nod), mouthOpts(a, 0.3, rat ? 0.9 : 0.45, rat ? 0 : 0.12 * tear, true)); }
    for (const h of hs) { _T.copy(_H).addScaledVector(_S, (h === 'L' ? 1 : -1) * (s.two ? 0.3 : 0) * o.R * (1 - 0.6 * k)); aimHand(c, h, _T, 1 - ease(te, s.dur, T), 5); }
    c.setJaw(T < tl ? lerp(20, 62, ease(tl - 0.2, tl, T)) : bu < 0.15 ? 62 : bu < 0.4 ? lerp(62, 14, ease(0.15, 0.4, bu)) : k >= 0.999 ? chew(T, 4, 4, 20) : bu < 0.8 ? chew(T, rat ? 9 : 3.6, 6, 24) : lerp(10, 62, ease(0.8, 1, bu))); if (rat && c.morph) c.morph('cheek_puff', ease(tl, tl + per, T));
    if (bi > s.lost - 1 && bu > 0.25 && bi < n) { s.lost = bi + 1; mouthPt(c, 0, _q); G.sfx(rat ? 'nibble' : 'bite', _q.x, _q.z, 1, R); if (!rat || (bi & 1)) G.sfx('bones', _q.x, _q.z, 0.8, R); splash(G, a, o, _q, rat ? 0.4 : 0.75, rat ? 4 : 9); if (!rat && k > 0.05) G.sfx(o.palKey === 'ferrox' ? 'plate' : 'tear', _q.x, _q.z, 0.8, R); if (a.isPlayer || o.isPlayer) G.fx.addShake(rat ? 0.15 : 0.4); }
    throat(c, T, te - 0.2 * K, s.dur); if (T > te - 0.12 && once(s, 2)) { hitStop(G, 0.6, true, a, o); G.sfx('swallow', a.x, a.z, 1, R); if (a.isPlayer || o.isPlayer) G.fx.addShake(0.5); }
  },
  snap(G, s, a, o, c, p, T, dt, R, A) {   /* a morsel: picked up, flicked into the air, caught */
    const ape = a.palKey === 'gormaul' && !s.wet, dm = lerp(A.hip, A.chest, 0.6);
    if (T < 0.24) { pullIn(s, a, p, dm, R, dt, T, 0.8); secWorld(p, dm, _H); if (ape) { stoop(c, _H, R, ease(0, 0.2, T), true); aimHand(c, s.hand, _H, ease(0, 0.2, T), 5); } else { _D.copy(_F).addScaledVector(UP, -1).normalize(); aimMouth(c, _H, _D, ease(0, 0.22, T), mouthOpts(a, 0.1, 0.9, 0, s.wet)); } c.setJaw(ape ? 6 : lerp(4, 40, ease(0, 0.14, T)) * (1 - 0.7 * ease(0.2, 0.24, T))); s.xf.copy(_H); return; }
    if (once(s, 0)) { G.sfx('grab', s.xf.x, s.xf.z, 0.8, R, a); }
    headUp(a, c, R, 0.9 * ease(0.24, 0.5, T) * (1 - 0.6 * ease(0.85, 1.1, T)), 0, s.wet); mouthPt(c, 0.3, _p); inward(c, _r); const u = clamp((T - 0.3) / 0.42, 0, 1); if (ape && T < 0.42) { _T.copy(_p).addScaledVector(_F, 0.5 * R).addScaledVector(UP, -0.1 * R); _T.lerpVectors(s.xf, _T, ease(0.24, 0.4, T)); aimHand(c, s.hand, _T, 1, 5); handPt(c, s.hand, _q); s.xq = (s.xq || new V3()).copy(_q); _H.copy(_q); }
    else { const f0 = ape && s.xq ? s.xq : s.xf; _H.lerpVectors(f0, _p, u); _H.y += Math.sin(Math.PI * u) * 0.95 * R; }
    const V = _I; if (u < 0.55) V.set(Math.sin(T * 14), Math.cos(T * 14), 0.3).normalize(); else V.copy(_r); const d = T < 0.7 ? dm : sweep(A, A.hi, ease(0.7, 0.8, T)); place(s, p, d, _H, V, dt, 18); if (T > 0.7) cutAt(s, p, d, 0.4); c.setJaw(T < 0.4 ? 20 : T < 0.74 ? lerp(20, 72, ease(0.4, 0.55, T)) : 72 * (1 - ease(0.74, 0.8, T))); throat(c, T, 0.8, 1.1);
    if (T > 0.76 && once(s, 1)) { G.sfx('chomp', a.x, a.z, 0.8, R); G.sfx('gulp', a.x, a.z, 1, R); } if (T > 0.8) o.model.group.visible = false;
  },
  harvest(G, s, a, o, c, p, T0, dt, R, A) {   /* the machine: claws lift the prey to the open chest, it glows, comes apart and is drawn in as light */
    const T = T0 * 2.2 / s.dur, big = s.q <= 1.8, hs = s.two ? ['L', 'R'] : [s.hand], dh = lerp(A.hip, A.chest, 0.55), ch = c.side.anchor_chest || c.bones.chest, U = bmOf(p); bmOf(c);
    if (T < 0.35) { pullIn(s, a, p, dh, R, dt, T * 0.7, 0.9); secWorld(p, dh, _H); if (!big) stoop(c, _H, R, ease(0, 0.3, T), false); for (const h of hs) { _T.copy(_H).addScaledVector(_S, (h === 'L' ? 1 : -1) * (s.two ? 0.42 : 0.1) * o.R); aimHand(c, h, _T, ease(0, 0.3, T), 5); } c.setJaw(6); s.xf.copy(_H); if (once(s, 5)) G.sfx('servo', a.x, a.z, 1, R); return; }
    if (once(s, 0)) { G.sfx('clunk', s.xf.x, s.xf.z, 1, R); G.sfx('grab', s.xf.x, s.xf.z, 0.7, R, a); G.fx.sparks(s.xf.x, s.xf.y, s.xf.z, Math.min(3, 0.4 * R), 8, 0xffc060); if (a.isPlayer || o.isPlayer) G.fx.addShake(0.4); }
    wpos(ch, _p); const out = 0.34 * R + (big ? 0.55 : 0.42) * o.R, u = ease(0.35, 0.8, T), k = ease(0.95, 1.8, T); _H.copy(_p).addScaledVector(_F, out).addScaledVector(UP, (big ? 0.02 : 0.1) * R); if (big) _H.y = Math.max(_H.y, a.y + 0.62 * (dh - A.lo) * o.R); _H.lerpVectors(s.xf, _H, u).addScaledVector(_F, 0.2 * R * Math.sin(Math.PI * u)); const tr = 0.03 * o.R * ease(0.8, 1, T); _H.addScaledVector(_S, Math.sin(T * 71) * tr);
    _I.copy(UP).addScaledVector(_F, -0.25 - 0.35 * k).normalize(); place(s, p, Math.min(dh, Math.max(sweep(A, A.hi, k) - 0.1, A.lo)), _H, _I, dt, 10); U.uBmX.value = clamp(ease(0.7, 1.25, T), 0, 1) * 1.05; const d = sweep(A, A.hi, k); if (k > 0) cutAt(s, p, d, 0.3); if (k >= 0.999) o.model.group.visible = false;
    for (const h of hs) { _T.copy(_H).addScaledVector(_S, (h === 'L' ? 1 : -1) * (s.two ? 0.42 : 0.08) * o.R * (1 - 0.5 * k)).addScaledVector(UP, s.two ? 0 : -0.1 * o.R); aimHand(c, h, _T, 1 - ease(1.8, 2.1, T), 5); } c.setJaw(6 + 50 * ease(0.7, 0.9, T) * (1 - ease(1.8, 1.95, T)));
    /* what is left of it streams into the furnace */ if (T > 0.8 && T < 1.9 && (s.dr = (s.dr || 0) - dt) < 0) { s.dr = 0.035; const col = o.pal && o.pal.glowHex || 0xffa040; if (k < 0.999) secWorld(p, Math.min(d, A.hi), _q); else _q.copy(_H); for (let i = 0; i < 2; i++) { const f = Math.random(), j = 0.35 * o.R * (1 - f); _T.lerpVectors(_q, _p, f); G.fx.glow(_T.x + (Math.random() - 0.5) * j, _T.y + (Math.random() - 0.5) * j + 0.15 * R * Math.sin(Math.PI * f), _T.z + (Math.random() - 0.5) * j, (0.22 - 0.1 * f) * Math.min(R, 1.4 * o.R), 0.2, i ? col : 0xffc070, 1.4); } G.fx.glow(_p.x + _F.x * 0.1 * R, _p.y, _p.z + _F.z * 0.1 * R, 0.55 * R * (0.7 + 0.3 * Math.random()), 0.1, 0xff9040, 1.5); }
    if (T > 0.75 && once(s, 1)) G.sfx('harvest', a.x, a.z, 1, R); if (T > 1.78 && once(s, 2)) { hitStop(G, 0.6, true, a, o); G.sfx('steam', a.x, a.z, 1, R); for (const n of ['anchor_vent_1', 'anchor_vent_2']) { const v = c.side[n] || (c.side[n] = c.scene.getObjectByName(n)); if (v) { wpos(v, _q); if (G.fx.steam) G.fx.steam(_q.x, _q.y, _q.z, 0.35 * R, 4); else G.fx.smoke(_q.x, _q.y, _q.z, 0.3 * R, 3, 0xdddddd); } } G.fx.glow(_p.x, _p.y, _p.z, 1.3 * R, 0.4, 0xffa050, 2); if (a.isPlayer || o.isPlayer) G.fx.addShake(0.5); }
    const vf = ease(1.0, 1.7, T) * (1 - ease(1.95, 2.2, T)); if (c.K) c.K.uKzB.value.setRGB(0.045 * vf, 0.016 * vf, 0.004 * vf);   /* visor and vents flare */
  },
};
/** the prey is dragged from where it stood into reach (a share of the gap that grows to 1) */
function pullIn(s, a, p, d, R, dt, T, kz = 1) { const g = s.m.model.group; g.quaternion.copy(s.quat); g.position.y += (lerp(s.p0.y, a.y, 0.5) - g.position.y) * 0.2; g.updateMatrixWorld(true); secWorld(p, d, _q); const mz = Math.max(0.6, a.model.mouth.z) * 0.95 * kz; _r.set(a.x, 0, a.z).addScaledVector(_F, mz * R + 0.1 * s.m.R); const k = 1 - Math.exp(-dt * (3 + 40 * T)); g.position.x += (_r.x - _q.x) * k; g.position.z += (_r.z - _q.z) * k; g.updateMatrixWorld(true); }
/** both hands on the prey's sides */
function grip(s, a, c, p, d, R, w, wd) { if (w < 0.01) return; secWorld(p, d, _H); for (const h of ['L', 'R']) { _T.copy(_H).addScaledVector(_S, (h === 'L' ? 1 : -1) * wd * s.m.R).addScaledVector(_F, -0.08 * s.m.R); const A = armReach(c, h, R), D = wpos(c.bones['upperarm_' + h], _q).distanceTo(_T); aimHand(c, h, _T, w * clamp((1.5 * A - D) / (0.4 * A), 0, 1), 4); } }
/** short arms: the hands press it against the jaw */
function hook(s, a, c, p, A, R, w) { if (s.wet && s.q < 2) return; grip(s, a, c, p, lerp(A.hip, A.chest, 0.5), R, w, 0.3); }
function throat(c, T, t0, t1) { if (!c.morph) return; const u = clamp((T - t0) / (t1 - t0), 0, 1); for (let i = 1; i <= 3; i++) c.morph('gulp_' + i, Math.max(0, 1 - Math.abs(u * 4 - i) * 1.1)); }
