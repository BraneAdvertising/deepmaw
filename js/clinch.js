// THE CLINCH (owner: the fight lane): two that run into each other and both keep pushing lock up. Hands on the other one's shoulders, heads past each other, backs low, feet dug in: for a second or two they push with
// all their weight, the ground tears under the hind feet, one gives way, and the winner throws the other one off. It starts when two bodies stay pressed together, both walking, or out of a clash of jaws.
//   lockStart(G, a, b)   lockTick(G, dt) once per step (js/melee.js)      leanPose   js/melee_pose.js, before the feet are set      lockHands   the hands, on the final matrices
// The player pushes by walking at the other one (W / stick); a bite or any attack breaks out of it at once. Only on one PC: online play has no lock (two clocks would disagree about who won).
import * as THREE from 'three';
import { clamp, lerp, damp, smoothstep, angDiff, UNIT } from './util.js';
import { CT, moved } from './contact.js';
import { QUAD, aimHand, armReach, wpos } from './melee_rig.js';
import { lost, headless, gripK, moveK } from './body.js';
import { popBig } from './combat_core.js';
import { jolt } from './blows.js';
import { DECAL } from './envfx.js';
import { LO } from './model_fx.js';

export const LK = { need: 0.3, T: [1.3, 2.4], gap: 7, on: true, n: 0 };
const kzOf = (m) => { const k = m && m.model && m.model.kz; return k && k.cur && !k.dead ? k.cur : null; };
const _a = new THREE.Vector3(), _b = new THREE.Vector3(), _p = new THREE.Vector3();
const busy = (m) => !m.alive || m.stun > 0 || m.downed > 0 || m.air || m.caught || m.clutch || m.breathOn || m.whirlT > 0 || m.stompState || m.nukeT > 0 || m.nukeFire > 0 || m.dashT > 0 || (m.mel && m.mel.on) || (m.melV && m.melV.on) || (m.swim && m.swim.on) || m.isRemote || headless(m) || m.wind;
/** may these two lock up at all (size, one PC, not again at once)? */
export const canLock = (G, a, b) => !(!LK.on || G.net || G.coop || a.lock || b.lock || a.R > 1.7 * b.R || b.R > 1.7 * a.R || G.t < Math.max(a.lockCd || 0, b.lockCd || 0) || (a.swim && a.swim.on) || (b.swim && b.swim.on) || !kzOf(a) || !kzOf(b) || a.akGuard || b.akGuard);
export function lockStart(G, a, b) {
  if (!canLock(G, a, b) || busy(a) || busy(b)) return false; const big = clamp(Math.log2(1 + a.R / UNIT.u / 3) / 4.5, 0, 1);
  a.lock = b.lock = { a, b, t: 0, T: lerp(LK.T[0], LK.T[1], big), s: 0, v: 0, d: 0, n: Math.random() * 9, fx: 0, big }; LK.n++; const R = Math.min(a.R, b.R); G.sfx('thud', a.x, a.z, 0.9, R); G.sfx('hit', a.x, a.z, 0.6, R); if (a.isPlayer || b.isPlayer) { G.fx.addShake(0.35); popBig(G, 'PUSH!', 1); } return true;
}
export function lockEnd(G, r, how) {
  const { a, b } = r; if (a.lock === r) a.lock = null; if (b.lock === r) b.lock = null; a.lockCd = b.lockCd = G.t + LK.gap; if (how !== 'win') return;
  /* the winner throws the other one off */ const w = r.s >= 0 ? a : b, l = w === a ? b : a, dx = l.x - w.x, dz = l.z - w.z, d = Math.hypot(dx, dz) || 1, R = Math.min(a.R, b.R), k = 0.5 + 0.5 * Math.min(1, Math.abs(r.s)); l.kx += dx / d * 4.6 * R * k; l.kz += dz / d * 4.6 * R * k; l.stunFor(0.35 + 0.35 * k); _p.set(l.x, l.y + 1.4 * l.R, l.z); jolt(l, _p, dx / d, 0.15, dz / d, 1.1 * k); G.sfx('hit', l.x, l.z, 1, l.R); G.sfx('thud', l.x, l.z, 0.9, l.R); G.fx.dust(l.x, l.y + 0.1 * l.R, l.z, 0.6 * l.R, 5, 0xa89e8c); w.roarT = Math.max(w.roarT, 0.5); if (a.isPlayer || b.isPlayer) { G.fx.addShake(0.45); popBig(G, w.isPlayer ? 'THROWN BACK!' : 'PUSHED OFF!', w.isPlayer ? 2 : 1); }
}
/** how hard it pushes: its mass, its footing, its will */
function power(G, m, x, z, r) { const w = m.isPlayer && !m.brain ? 0.35 + 0.85 * clamp(m.in.x * x + m.in.z * z, 0, 1) : (0.75 + 0.3 * Math.sin(r.n + G.t * 2.1 + m.id * 2)) * (m.brain && m.brain.d ? 0.72 + 0.4 * (m.brain.d.dodge ?? 0.5) : 1); return Math.pow(m.mass, 0.9) * w * gripK(m) * (0.4 + 0.6 * moveK(m)) * (0.65 + 0.35 * m.hp); }
export function lockTick(G, dt) {
  if (G.net || G.coop) return; for (const c of CT.L) { const { a, b } = c; if (a.lock || b.lock) continue; const wa = a.in.x * c.x + a.in.z * c.z, wb = -(b.in.x * c.x + b.in.z * c.z), fa = Math.sin(a.yaw) * c.x + Math.cos(a.yaw) * c.z, fb = -(Math.sin(b.yaw) * c.x + Math.cos(b.yaw) * c.z); if (wa > 0.3 && wb > 0.3 && fa > 0.5 && fb > 0.5) { a._lkT = (a._lkT || 0) + dt; if (a._lkT > LK.need) { a._lkT = 0; lockStart(G, a, b); } } else a._lkT = 0; }
  for (const m of G.monsters) { const r = m.lock; if (!r || r.a !== m) continue; const { a, b } = r; r.t += dt; const dx = b.x - a.x, dz = b.z - a.z, d = Math.hypot(dx, dz) || 1, x = dx / d, z = dz / d, R = Math.min(a.R, b.R);
    if (!(dt > 0)) continue; if (busy(a) || busy(b) || !G.monsters.includes(b) || d > 1.6 * (a.R + b.R) || r.t > 0.4 && (a.isPlayer && !a.brain && a.in.x * x + a.in.z * z < -0.3)) { lockEnd(G, r, 'off'); continue; }
    const pa = power(G, a, x, z, r), pb = power(G, b, -x, -z, r), q = clamp(2.2 * (pa - pb) / (pa + pb), -1, 1); r.v = damp(r.v, q, 2.5, dt); r.s = clamp(r.s + r.v * 0.55 * dt, -1, 1); const sp = r.v * 1.2 * R * smoothstep(0.1, 0.6, r.t) * (0.75 + 0.25 * Math.sin(r.t * 5 + r.n)); a.x += x * sp * dt; a.z += z * sp * dt; b.x += x * sp * dt; b.z += z * sp * dt;
    /* chest to chest: they are drawn to the distance at which they touch */ let ct = false; for (const c of CT.L) if (c.a === a && c.b === b || c.a === b && c.b === a) ct = true; if (!ct) { const s = 0.7 * R * dt; a.x += x * s; a.z += z * s; b.x -= x * s; b.z -= z * s; }
    for (let i = 0; i < 2; i++) { const m2 = i ? b : a, sg = i ? -1 : 1; m2.vx *= 0.5; m2.vz *= 0.5; m2.yaw += angDiff(m2.yaw, Math.atan2(sg * x, sg * z)) * (1 - Math.exp(-6 * dt)); m2.melK = Math.min(m2.melK ?? 1, 0.05); m2._lkK = true; moved(m2); }
    if ((r.fx -= dt) <= 0) { r.fx = 0.24 + 0.14 * r.big; for (const m2 of [a, b]) { const c = kzOf(m2); if (!c || m2.inWater) continue; const f = Math.random() < 0.5 ? 'foot_L' : 'foot_R'; wpos(c.bones[f], _a); G.fx.dust(_a.x, m2.y + 0.06 * m2.R, _a.z, 0.28 * m2.R, 2, 0xa89e8c, 0.5); if (!LO && m2.R > 2 * UNIT.u) furrow(G, m2, _a.x, _a.z, x, z); } G.sfx('thud', a.x, a.z, 0.22, R); if (a.isPlayer || b.isPlayer) G.fx.addShake(0.1 + 0.1 * r.big); }
    if (r.t >= r.T || Math.abs(r.s) >= 0.95) lockEnd(G, r, 'win');
  }
  for (const m of G.monsters) if (m._lkK && !m.lock) { m._lkK = false; m.melK = 1; }
}
/** a short track a braced foot tears, along the way it slides */
export function furrow(G, m, x, z, dx, dz, k = 1) { const A = G.destroy && G.destroy.abil; if (!A || !A._gf || !A.nearPlayer(x, z) || (G.ents.world && G.ents.world.mode === 'space')) return; G.fx.decal(DECAL.scrape, x, z, 0.75 * m.R * k, A._gf, Math.atan2(-dz, dx), 0.5, 60); }

/** backs low, weight on the hind feet, heads past each other; also the lean of one that pushes against a body that does not push back */
export function leanPose(c, m, dt) {
  const r = m.lock, L = m.lkP || (r ? (m.lkP = { k: 0, d: 0 }) : null); if (!L) return; L.k = damp(L.k, r ? 1 : 0, r ? 7 : 5, dt); if (!r && L.k < 0.01) { m.lkP = null; return; } const B = c.bones, k = L.k, quad = QUAD[m.palKey], lead = r ? (r.a === m ? r.v : -r.v) : 0; L.d = damp(L.d, lead, 5, dt); const t = m.anim.t, tr = 0.012 * Math.sin(t * 43) * k, w = Math.sin(t * 5) * 0.05 * k, add = (n, x, y, z) => { const b = B[n]; if (b) { b.rotation.x += x; b.rotation.y += y; b.rotation.z += z; } };
  const ln = (0.2 + 0.14 * L.d) * k; if (quad) { const up = 0.5 * k; B.hips.rotation.x -= up - 0.5 * ln; B.thigh_L.rotation.x += up; B.thigh_R.rotation.x += up; } else B.hips.rotation.x += 0.7 * ln; B.hips.position.y -= 0.13 * k; B.hips.position.z += 0.1 * k * L.d; add('spine_1', 0.4 * ln + tr, w, 0); add('spine_2', 0.4 * ln, w, 0.05 * k); add('chest', 0.3 * ln - tr, w, 0.06 * k); add('neck_1', (quad ? 0.2 : -0.2) * k, 0.34 * k, 0.12 * k); add('head', (quad ? 0.16 : -0.1) * k, 0.3 * k + 2 * tr, 0.18 * k); if (B.thigh_L && !quad) { B.thigh_L.rotation.x += 0.3 * k; B.thigh_R.rotation.x -= 0.18 * k; } if (c.setJaw) c.setJaw(lerp(6, 30, k * (0.6 + 0.4 * Math.sin(t * 3)))); if (c.morph) { c.morph('snarl_L', k); c.morph('snarl_R', k); c.morph('brow_angry', k); }
}
export function lockHands(m) {
  const L = m.lkP, r = m.lock; if (!L || !r || L.k < 0.05) return; const o = r.a === m ? r.b : r.a, c = kzOf(m), v = kzOf(o); if (!c || !v) return; v.scene.updateMatrixWorld(true); const fx = Math.sin(m.yaw), fz = Math.cos(m.yaw);
  for (const s of ['L', 'R']) { if (lost(m, 'arm' + s) > 0.25) continue; const sg = s === 'L' ? 1 : -1, u = v.bones['upperarm_' + (s === 'L' ? 'R' : 'L')]; if (!u) continue; wpos(u, _a); _a.x += fz * sg * 0.2 * o.R - fx * 0.3 * o.R; _a.z += -fx * sg * 0.2 * o.R - fz * 0.3 * o.R; _a.y += 0.12 * o.R; wpos(c.bones['upperarm_' + s], _b); const A = armReach(c, s, m.R), d = _b.distanceTo(_a), k = clamp((1.7 * A - d) / (0.5 * A), 0, 1) * L.k; if (k > 0.02) aimHand(c, s, _a, k, 4); }
}
