// HOLDS (owner: the fight lane): the long attacks that are not a bite. They run on the clock of the chomp (js/melee.js: reach, hold with its heaves, tear, recoil), take the same piece of the other body, and look different:
//   grip    FERROX: a machine does not bite. Both claws close on the place, the arms haul in jerks like rams, the piece comes away in the claw and is thrown aside.
//   throw   GORMAUL: gets its arms round the other one, heaves it over its head, stands there for a moment and hurls it. It flies, lands on its side, and has to get up.
// Poses on the final matrices, lengths in radii, no allocation per frame.
import * as THREE from 'three';
import { clamp, smoothstep, UNIT } from './util.js';
import { sitePos, aimHand, armReach, shift, stoop, wpos, handPt } from './melee_rig.js';
import { lost } from './body.js';
import { jolt, stamp, wetHit } from './blows.js';

const V3 = THREE.Vector3, _p = new V3(), _n = new V3(), _s = new V3(), _a = new V3(), _b = new V3(), _t = new V3(), _d = new V3(), kzOf = (m) => { const k = m && m.model && m.model.kz; return k && k.cur && !k.dead ? k.cur : null; };
const arms = (m) => lost(m, 'armL') < 0.25 && lost(m, 'armR') < 0.25, dry = (m) => !(m.swim && (m.swim.on || m.swim.lunging)) && !m.subm;
/** which hold this attack becomes ('' : jaws). want: tests */
export function pickHold(m, v, e, want) {
  e.hold = ''; if (e.quick || e.bl || !kzOf(m) || !kzOf(v) || e.site < 0 || !dry(m) || !dry(v) || !arms(m)) return '';
  if (m.palKey === 'ferrox' && e.q > 0.55 && e.q < 2.1) return (e.hold = 'grip');
  if (m.palKey === 'gormaul' && !m.game.net && !m.game.coop /* two PCs would not agree where it lands */ && e.q > 0.8 && e.q < 2.4 && !v.akGuard && lost(m, 'legL') + lost(m, 'legR') < 0.3) { const n = (m._thr = (m._thr || 0) + 1); if (want === 'throw' || !want && (m.brain ? Math.random() < 0.34 : m.isPlayer && n % 3 === 0)) return (e.hold = 'throw'); }
  return '';
}
/** distance along the line of attack from the monster's point to the place it holds */
export function holdZ(m, e) {
  const c = kzOf(m); wpos(c.bones.upperarm_L, _s).lerp(wpos(c.bones.upperarm_R, _a), 0.5); sitePos(kzOf(e.v), e.site, _p, _n); const A = armReach(c, 'L', m.R), dy = _p.y - _s.y, r = Math.sqrt(Math.max((0.3 * A) ** 2, (0.8 * A) ** 2 - dy * dy)); return Math.max(0.2 * m.R, (_s.x - m.x) * e.fx + (_s.z - m.z) * e.fz + r);
}
/** the claws on the flesh. Returns the gap */
export function gripPose(m, e, T, D) {
  const c = kzOf(m), v = e.v, R = m.R, u = e.ph === 2 ? e.t / e.T1 : 0, w = e.w, lx = e.fz, lz = -e.fx, open = e.ph === 1 ? 0.42 - 0.24 * e.w : 0.2 - 0.05 * smoothstep(0, 0.1, u), wr = e.ph === 2 ? 0.1 * Math.sin(e.t * 26) * e.pull : 0; let gap = 0;
  if (e.ph === 3) { const k = 1 - smoothstep(0, 0.7, e.t / e.T2); if (k < 0.02) return 0; const up = Math.sin(Math.PI * Math.min(1, 1.3 * e.t / e.T2)); for (const s of ['L', 'R']) { const sg = s === 'L' ? 1 : -1; _t.set(m.x + e.hx + lx * sg * 0.3 * R - e.fx * 0.35 * R * up, m.y + e.hy + 0.6 * R * up, m.z + e.hz + lz * sg * 0.3 * R - e.fz * 0.35 * R * up); aimHand(c, s, _t, k, 4); } return 0; }
  if (T.y < m.y + 0.8 * R) stoop(c, T, R, w, false);
  for (const s of ['L', 'R']) { const sg = s === 'L' ? 1 : -1; _t.copy(T).addScaledVector(D, -0.05 * R); _t.x += lx * sg * open * Math.min(R, v.R); _t.z += lz * sg * open * Math.min(R, v.R); _t.y += (sg * 0.06 + wr * sg) * R; gap = Math.max(gap, aimHand(c, s, _t, w, 5)); }
  if (gap > 0.05 * R && e.ph === 2) { handPt(c, 'L', _a).lerp(handPt(c, 'R', _b), 0.5); _d.subVectors(T, _a); const l = _d.length(), mx = 0.6 * R; if (l > mx) _d.multiplyScalar(mx / l); shift(c, _d); gap = Math.max(0, l - mx); } return gap;
}
/** over its head: phases of the hold 0..1: arms round it, up, there it is */
export function throwPose(m, e) {
  const c = kzOf(m), v = e.v, vc = kzOf(v), R = m.R, u = e.ph === 2 ? e.t / e.T1 : 0, k = e.ph === 2 ? smoothstep(0.14, 0.5, u) : 0, w = e.ph === 1 ? e.w : e.ph === 2 ? 1 : 1 - smoothstep(0.1, 0.8, e.t / e.T2); vc.scene.updateMatrixWorld(true);
  const mid = () => wpos(vc.bones.hips, _a).lerp(wpos(vc.bones.chest, _b), 0.55); if (e.ph === 3) { /* the arms follow the throw */ const f = smoothstep(0, 0.3, e.t / e.T2); for (const s of ['L', 'R']) { const sg = s === 'L' ? 1 : -1; wpos(c.bones['upperarm_' + s], _s); const A = armReach(c, s, R); _t.set(_s.x + (e.fx * 0.8 + e.fz * sg * 0.25) * A, _s.y + (0.75 - 0.7 * f) * A, _s.z + (e.fz * 0.8 - e.fx * sg * 0.25) * A); aimHand(c, s, _t, w, 4); } return 0; }
  mid(); if (k > 0) { _d.set(m.x - e.fx * 0.05 * R, m.y + (2.05 + 0.35 * clamp(1 / e.q, 0.6, 1.2)) * R + 0.04 * R * Math.sin(e.t * 17), m.z - e.fz * 0.05 * R).sub(_a); _d.multiplyScalar(k); _d.y += 0.1 * R * Math.sin(Math.PI * k); _d.addScaledVector(_t.set(e.fx, 0, e.fz), 0.35 * R * Math.sin(Math.PI * k)); shift(vc, _d); mid(); e.lx = _a.x; e.ly = _a.y; e.lz = _a.z; }
  _t.copy(_a); let gap = 0; for (const s of ['L', 'R']) { const sg = s === 'L' ? 1 : -1; wpos(vc.bones[sg > 0 === (Math.cos(v.yaw - m.yaw) > 0) ? 'hips' : 'chest'], _b); _p.copy(_t).lerp(_b, 0.75); _p.y -= 0.32 * v.R * (0.4 + 0.6 * k); _p.x -= e.fx * 0.2 * v.R * (1 - k); _p.z -= e.fz * 0.2 * v.R * (1 - k); gap = Math.max(gap, aimHand(c, s, _p, w, 5)); } return Math.min(gap, 0.1 * R);
}
/** hips, back: before the feet are set (js/melee_pose.js) */
export function holdTorso(c, m, e) {
  if (e.hold !== 'throw') return; const B = c.bones, u = e.ph === 2 ? e.t / e.T1 : 0, up = e.ph === 1 ? 0.3 * e.w : e.ph === 2 ? 0.3 + 0.35 * smoothstep(0.1, 0.5, u) : 0.65 * (1 - smoothstep(0, 0.6, e.t / e.T2)), sq = e.ph === 2 ? Math.sin(Math.PI * clamp(u / 0.42, 0, 1)) : 0, th = e.ph === 3 ? Math.sin(Math.PI * Math.min(1, 1.4 * e.t / e.T2)) : 0;
  B.hips.rotation.x -= up - 0.45 * th; B.thigh_L.rotation.x += up; B.thigh_R.rotation.x += up; B.hips.position.y -= 0.16 * sq + 0.12 * th; B.spine_1.rotation.x += 0.25 * sq - 0.12 * up + 0.4 * th; B.chest.rotation.x += -0.2 * up + 0.35 * th; if (B.neck_1) B.neck_1.rotation.x += 0.35 * up; B.head.rotation.x += 0.2 * up; c.setJaw(8 + 34 * smoothstep(0.45, 0.6, u)); if (c.morph) { c.morph('snarl_L', 1); c.morph('snarl_R', 1); }
  if (e.ph === 2 && u > 0.12) e.v.prone = Math.max(e.v.prone || 0, 0.4);   /* it kicks on its side in the air */
}
/** let go of: it flies */
export function hurl(G, m, e) {
  const v = e.v, mn = Math.min(m.R, v.R), q = clamp(e.q, 0.6, 1.6); if (e.lx === undefined || v.isRemote) return; const c = kzOf(v); v.x = e.lx; v.z = e.lz; v.y = Math.max(v.y, e.ly - 0.5 * v.R); v.vy = 0.5 * Math.sqrt(2 * 34 * UNIT.u * Math.max(1, v.R / UNIT.u / 20) * v.R); v.air = true; v.vx = v.vz = 0; v.kx = e.fx * 9 * mn * q; v.kz = e.fz * 9 * mn * q; v.prone = 1.25 + 0.5 * (e.big || 0); v.thrown = m; v.melGuard = G.t + 2.5; e.lx = undefined;
  G.sfx('whirl', m.x, m.z, 0.8, m.R); G.sfx('roar', m.x, m.z, 0.8, m.R, m); if (c) { _p.set(v.x, v.y + v.R, v.z); jolt(v, _p, e.fx, 0.2, e.fz, 0.6); }
}
/** Monster.update: it comes down from a throw */
export function crash(G, v) { const m = v.thrown; v.thrown = null; v.kx *= 0.55; v.kz *= 0.55; v.stunFor(0.7); v.prone = Math.max(v.prone, 0.8); if (v.inWater) wetHit(G, v, 0, 1, 1.6); else stamp(G, v, 1); if (!v.inWater) G.fx.dust(v.x, v.y + 0.1 * v.R, v.z, 0.9 * v.R, 9, 0xa89e8c); G.fx.shock(v.x, v.y + 0.1 * v.R, v.z, 2.4 * v.R, 0.6, 0xcfc6b4, 0.35, 0.12); G.sfx('down', v.x, v.z, 0.9, v.R); if (v.R > 2 * UNIT.u && G.destroy && G.destroy.breakSphere) G.destroy.breakSphere(v.x, v.y + 0.4 * v.R, v.z, 1.2 * v.R, m || v, 0.4, 400, v.y + 1.4 * v.R); if (v.isPlayer || m && m.isPlayer) G.fx.addShake(0.8); }
