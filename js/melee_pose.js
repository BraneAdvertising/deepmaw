// MELEE POSES (owner: the melee lane): grapple, chomp and consume, on top of the base pose of js/kaijuAnim.js. The exact contact (mouth or hand onto the other body) follows in js/melee.js, on the final matrices.
import { SPEC, REACH, HOLD, RECOIL } from './melee.js';
import { tickMarks } from './bitemarks.js';
import { blowTorso, reactPose } from './blows.js';
import { leanPose } from './clinch.js';
import { holdTorso } from './holds.js';
import { clamp, lerp, smoothstep, TAU } from './util.js';
const D = Math.PI / 180;
/** once a frame, right after poseKaiju (which writes every bone absolutely) and before weightPose. S: the Slot (S.mon: the Monster), c: the creature (c.bones, c.setJaw ...), M: the procedural model, st: the animation state */
export function meleePose(S, c, M, st, dt) {
  const m = S.mon; if (!m || !m.game || !m.palKey) return; tickMarks(m, c); const B = c.bones, e = m.mel;
  // ---- the biter: jaws, snarl
  if (e && e.on && e.bl) blowTorso(c, m, e); else if (e && e.on && e.hold === 'throw') holdTorso(c, m, e); else if (e && e.on) { const s = SPEC[m.palKey] || SPEC.deepmaw, a = e.hold === 'grip' ? 8 + 10 * (e.hv || 0) : e.ph === RECOIL ? s.open * e.jaw : lerp(e.ph === HOLD ? s.shut * (e.quick ? 0.6 : 1) : 4, s.open, e.jaw); c.setJaw(a); const k = e.ph === RECOIL ? 1 - clamp(e.t / Math.max(0.01, e.T2), 0, 1) : clamp(e.w, 0, 1); if (c.morph) { c.morph('snarl_L', 0.9 * k); c.morph('snarl_R', 0.9 * k); c.morph('brow_angry', k); c.morph('squint', e.ph === HOLD ? 0.7 : 0.3 * k); } }
  leanPose(c, m, dt); reactPose(c, m, dt);
  { const f = m.melV && m.melV.on && !m.melV.quick ? m.melV : e && e.on && !e.quick && e.ph === HOLD ? e : null, W = m.wrth || (f && S.sw > 0.5 ? (m.wrth = { k: 0, t: 0 }) : null); if (W) { W.k += ((f && S.sw > 0.5 ? 1 : 0) - W.k) * (1 - Math.exp(-5 * dt)); if (W.k < 0.01 && !f) m.wrth = null; else { W.t += dt * (f ? f.hz2 || 1 : 1); const a = 0.2 * W.k * (S.sw || 0), q = W.t * TAU * 1.1, L = ['hips', 'spine_1', 'spine_2', 'chest', 'neck_1']; for (let i = 0; i < 5; i++) { const b = B[L[i]]; if (b) { b.rotation.y += a * Math.sin(q - i * 0.9); b.rotation.x += 0.5 * a * Math.sin(1.3 * q - i * 0.7 + 1); } } const T = c.tail; for (let i = 0; i < T.length; i++) T[i].rotation.y += 1.5 * a / Math.sqrt(T.length) * 2 * Math.sin(q - 4 - i * 0.6); } } }   /* FIGHT: in the water a hold is a writhing knot, not two logs */
  if (e && e.on && e.ph === RECOIL && e.torn && !e.quick) {   /* the piece is off: the head goes up and back with it, shakes it, and gulps */
    const u = clamp(e.t / Math.max(0.01, e.T2), 0, 1), up = Math.sin(Math.PI * Math.min(1, u * 1.15)) * (0.8 + 0.4 * (e.big || 0)), sh = Math.sin(e.t * TAU * 2.6 * (e.hz2 || 1)) * (1 - smoothstep(0.55, 0.95, u)) * smoothstep(0.05, 0.25, u); if (B.chest) B.chest.rotation.x -= 0.16 * up; if (B.neck_1) { B.neck_1.rotation.x -= 0.24 * up; B.neck_1.rotation.y += 0.3 * sh; } if (B.neck_2) { B.neck_2.rotation.x -= 0.16 * up; B.neck_2.rotation.y += 0.22 * sh; } if (B.head) { B.head.rotation.x -= 0.12 * up; B.head.rotation.z += 0.3 * sh; }
  }
  // ---- the bitten: it winces, curls towards the bite and looks at its attacker
  const v = m.melV, q = m.flin || (m.flin = { k: 0, s: 0, f: 0, p: 0 }); let kt = 0; if (v && v.on && v.ph === HOLD) { kt = clamp(0.3 + 0.6 * v.q, 0.25, 1) * (1 - 0.35 * smoothstep(0.7, 1, v.t / v.T1)); q.s = v.vs; q.f = v.vf; q.p += dt; }
  q.k += (kt - q.k) * (1 - Math.exp(-(kt > q.k ? 20 : 7) * Math.max(dt, 0.001))); if (q.k > 0.01 && !(m.downed > 0)) {
    const k = q.k, hz = v && v.hz2 || 1, hl = v && v.on && v.ph === HOLD ? (v.hv || 0) * clamp(0.35 + 0.65 * v.q, 0.3, 1.2) : 0;   /* hauled: the trunk is dragged down towards the jaws, the feet stay behind */ if (hl > 0.01) { const sd = v.hs || 1; if (B.hips) B.hips.rotation.z -= 0.1 * hl * q.s; if (B.spine_1) { B.spine_1.rotation.x += 0.2 * hl * clamp(q.f, -1, 1); B.spine_1.rotation.z -= 0.2 * hl * q.s; } if (B.chest) { B.chest.rotation.y += 0.22 * hl * sd; B.chest.rotation.z -= 0.14 * hl * q.s; } if (B.neck_1) { B.neck_1.rotation.x -= 0.3 * hl; B.neck_1.rotation.y -= 0.25 * hl * sd; } }
    const tr = (Math.sin(q.p * TAU * 6.5 * hz) * 0.05 + (v && v.on && !v.torn ? Math.sin(q.p * TAU * 1.7 * hz) * 0.14 * (1 - 0.5 * clamp(v.q - 1, 0, 1)) : 0)) * k, fr = clamp(q.f, -1, 1); if (B.spine_1) { B.spine_1.rotation.z -= 0.12 * k * q.s; B.spine_1.rotation.x += 0.07 * k * fr; } if (B.spine_2) B.spine_2.rotation.z -= 0.13 * k * q.s; if (B.chest) { B.chest.rotation.y += 0.16 * k * q.s + tr; B.chest.rotation.x += 0.08 * k * fr; }
    if (B.neck_1) { B.neck_1.rotation.y += 0.25 * k * q.s; B.neck_1.rotation.x -= 0.12 * k; } if (B.head) { B.head.rotation.y += 0.38 * k * q.s; B.head.rotation.x -= 0.18 * k; B.head.rotation.z += 0.12 * k * q.s + tr; }
    if (!(e && e.on)) c.setJaw(Math.max(m._jawV || 0, lerp(6, 40, k))); if (c.morph) { c.morph('squint', 0.8 * k); c.morph('brow_pain', k); }
  }
}
