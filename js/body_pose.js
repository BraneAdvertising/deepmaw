// BODY, the posture (owner: the body lane): what a loss does to the way a rigged monster stands and moves. Last of all poses (after js/weight.js), added on top: nothing here is kept in the bones, the base pose
// writes them all again next frame. One leg: it leans over the good one, tucks the stump up and falls onto it at every step. Both legs: it drags itself on its arms. An arm: the shoulder is drawn back and the other
// hand holds the stump at first; one that walks on its arms dips at that corner. No head: it stands rooted and sways, knees giving way. Slow in proportion to the size. Costs nothing for a whole body.
import * as THREE from 'three';
import { clamp, lerp, smoothstep, damp, TAU, UNIT } from './util.js';
import { lost } from './body.js';
import { QUAD, wpos, aimHand } from './melee_rig.js';
import { limbPoint } from './body_draw.js';

const _a = new THREE.Vector3(), _b = new THREE.Vector3(), _c = new THREE.Vector3(), _t = new THREE.Vector3(), _m = new THREE.Matrix4();
const bent = (c, s, a) => { const B = c.bones, ri = c.ri; if (!ri || Math.abs(a) < 1e-3) return; B['thigh_' + s].rotation.x -= a; B['shin_' + s].rotation[ri.knee.ax] += ri.knee.k * 1.9 * a; B['foot_' + s].rotation.x -= 0.9 * a; };
/** move the hips so that bone n stands again where it stood (world point p) */
function pin(c, n, p, side = 1) { c.scene.updateMatrixWorld(true); wpos(c.bones[n], _b); _c.subVectors(p, _b); const P = c.bones.hips.parent; _m.copy(P.matrixWorld).invert(); const e = _m.elements, x = _c.x * side, y = _c.y, z = _c.z * side, H = c.bones.hips.position; H.x += e[0] * x + e[4] * y + e[8] * z; H.y += e[1] * x + e[5] * y + e[9] * z; H.z += e[2] * x + e[6] * y + e[10] * z; }
export function bodyPose(S, c, M, st, dt) {
  const m = S.mon, b = m && m.body; let P = S.bp; if (!b || !b.n) { if (!P || !P.on) return; if (!b || P.k < 0.01) { S.bp = null; return; } } if (!m.game || !m.alive || m.swallowed || m.caught) return; if (!P) P = S.bp = { on: true, k: 0, l: 0, r: 0, al: 0, ar: 0, h: 0, tl: 0, sag: 0, fs: 0, cr: 0, t: 0, y0: 0, hold: 0 }; P.t += dt;
  const B = c.bones, R = Math.max(1e-6, m.R), sf = Math.sqrt(1.4 / Math.max(1.4, clamp(R / UNIT.u, 0.7, 40))), up = 1 - clamp((st.down || 0) * 1.6, 0, 1), dry = (1 - (S.sw || 0)) * up, G = m.game, g = (id) => (b ? smoothstep(0.08, 0.7, lost(m, id)) : 0), ez = (k, id, r = 5) => (P[k] = damp(P[k], g(id), r * Math.max(0.5, sf * 2), dt)), quad = !!QUAD[m.palKey];
  const l = ez('l', 'legL'), r = ez('r', 'legR'), al = ez('al', 'armL'), ar = ez('ar', 'armR'), h = ez('h', 'head', 7), tl = ez('tl', 'tail'); P.k = Math.max(l, r, al, ar, h, tl); if (P.k < 0.004 && !b.n) { S.bp = null; return; } const mv = clamp(st.speedN || 0, 0, 1), t = P.t;
  let shock = 0; if (b) for (const p of b.L) if (p.len < 1 && p.t0 !== undefined) shock = Math.max(shock, Math.exp(-(G.t - p.t0) / 0.7));
  // ---- the moment it happens: thrown back, a shudder
  if (shock > 0.03 && up > 0.3) { const k = shock * up, w = Math.sin(t * TAU * 5 * Math.max(0.35, sf)) * 0.05 * k; B.chest.rotation.x -= 0.16 * k; B.chest.rotation.y += w; if (B.neck_1) { B.neck_1.rotation.x -= 0.3 * k; B.neck_1.rotation.y += 2 * w; } B.head.rotation.x -= 0.2 * k; if (h < 0.3 && c.setJaw && !(m.mel && m.mel.on)) c.setJaw(lerp(8, 48, k)); }
  const cr = (P.cr = damp(P.cr, l > 0.5 && r > 0.5 ? 1 : 0, 3, dt)) * dry;
  // ---- one leg
  const one = Math.max(0, Math.abs(l - r) - cr) * dry; if (one > 0.02) {
    const bad = l > r ? 'L' : 'R', good = l > r ? 'R' : 'L', s = l > r ? 1 : -1; c.scene.updateMatrixWorld(true); wpos(B['foot_' + good], _a); const base = m.y + 0.13 * R, lift = clamp((_a.y - base) / (0.16 * R) - 0.35, 0, 1) * mv; P.sag = damp(P.sag, lift, 9 * Math.max(0.4, sf), dt); const sg = P.sag, tp = _t.copy(_a);
    B['thigh_' + bad].rotation.x -= one * (0.42 + 0.12 * Math.sin(t * 2.2 * sf + 1)); B.hips.rotation.z += s * one * (0.1 - 0.26 * sg); B.hips.rotation.x += one * (0.05 + 0.1 * sg); B.spine_1.rotation.z -= s * one * (0.05 - 0.13 * sg); if (B.spine_2) B.spine_2.rotation.x -= 0.05 * one * sg; if (B.neck_1) { B.neck_1.rotation.z -= s * one * (0.05 - 0.1 * sg); B.neck_1.rotation.x -= one * 0.1 * sg; } bent(c, good, one * (0.1 + 0.2 * sg)); tp.y = Math.max(base - 0.02 * R, tp.y - 0.1 * R * sg); pin(c, 'foot_' + good, tp, 1);
    const a0 = quad ? 0 : one * (1 - (s > 0 ? al : ar)) * (0.35 + 0.65 * sg); if (a0 > 0.1) { /* the arm on that side reaches for support, out and down */ const A = B['upperarm_' + bad]; A.rotation.z += s * 0.3 * a0; A.rotation.x += 0.2 * a0; }
  }
  // ---- none: on its belly, pulled along by the arms
  if (cr > 0.02) {
    const upr = c.sp === 'ferrox' ? 1 : 0, hy = c.form.bones.hips.position[1], ph = S.ph || 0; B.hips.rotation.x += cr * (upr ? 1.02 : quad ? -0.05 : 0.12); B.hips.position.y -= cr * (hy - (upr ? 0.42 : 0.44)); B.thigh_L.rotation.x += 0.55 * cr; B.thigh_R.rotation.x += 0.55 * cr; B.chest.rotation.x -= cr * (upr ? 0.55 : 0.12); if (B.neck_1) B.neck_1.rotation.x -= cr * (upr ? 0.3 : 0.12); const hv = Math.sin(ph) * 0.12 * mv * cr; B.hips.rotation.z += hv; B.chest.rotation.y -= 1.2 * hv; c.scene.updateMatrixWorld(true);
    const fx = Math.sin(m.yaw), fz = Math.cos(m.yaw); for (const s of ['L', 'R']) { const sg = s === 'L' ? 1 : -1; if ((s === 'L' ? al : ar) > 0.3) continue; const q = Math.sin(ph + (sg > 0 ? 0 : Math.PI)), up2 = Math.max(0, Math.cos(ph + (sg > 0 ? 0 : Math.PI))) * mv; wpos(B['upperarm_' + s], _a); _a.x += (fx * (0.42 + 0.3 * q * mv) + fz * sg * 0.22) * R; _a.z += (fz * (0.42 + 0.3 * q * mv) - fx * sg * 0.22) * R; _a.y = m.y + (0.06 + 0.22 * up2) * R; aimHand(c, s, _a, cr, 3); }
  }
  // ---- an arm
  const arm = Math.max(al, ar) * up; if (arm > 0.02 && h < 0.6) {
    const s = al >= ar ? 1 : -1, bad = s > 0 ? 'L' : 'R', good = s > 0 ? 'R' : 'L', both = Math.min(al, ar);
    if (quad && dry > 0.3) { c.scene.updateMatrixWorld(true); wpos(B['hand_' + good], _a); const lift = clamp((_a.y - m.y - 0.1 * R) / (0.16 * R) - 0.3, 0, 1) * mv; P.fs = damp(P.fs, Math.max(lift, both), 9 * Math.max(0.4, sf), dt); const k = arm * dry; B.spine_1.rotation.x += k * (0.05 + 0.13 * P.fs); B.chest.rotation.z -= s * k * (0.05 + 0.13 * P.fs) * (1 - both); if (B.neck_1) B.neck_1.rotation.x -= k * (0.06 + 0.14 * P.fs); const A = B['upperarm_' + bad]; A.rotation.x -= 0.35 * k; }
    else if (!quad) { B.chest.rotation.y -= s * 0.16 * arm * (1 - both); if (B.neck_1) B.neck_1.rotation.y += s * 0.12 * arm * (1 - both); const p = b && b.L[s > 0 ? 1 : 2], age = p && p.t0 !== undefined && p.len < 1 ? G.t - p.t0 : 99; P.hold = damp(P.hold, age > 0.4 && age < 7 && both < 0.2 && !(m.mel && m.mel.on) && !m.breathOn && !(m.whirlT > 0) && !(st.eat > 0.05) ? 1 : 0, 3 * Math.max(0.5, sf), dt); if (P.hold > 0.03 && p) { c.scene.updateMatrixWorld(true); if (limbPoint(c, s > 0 ? 1 : 2, p.len, _t, null)) aimHand(c, good, _t, 0.9 * P.hold, 3); } }
  }
  if (tl > 0.02 && B.tail_1) { const k = tl * up; B.tail_1.rotation.y += k * 0.28 * Math.sin(t * 5.2 * Math.max(0.35, sf)) * (0.35 + shock); B.tail_1.rotation.x -= 0.16 * k; }
  // ---- no head: rooted, swaying, groping
  if (h > 0.01) {
    const k = h * up, w = 1.15 * Math.max(0.3, sf), bk = Math.max(0, Math.sin(t * w * 0.63) * Math.sin(t * w * 1.7 + 1)) ** 2; c.scene.updateMatrixWorld(true); wpos(B.foot_L, _t); const s1 = Math.sin(t * w), s2 = Math.sin(t * w * 0.71 + 1.3), s3 = Math.sin(t * w * 1.9 + 0.4);
    if (k * dry > 0.05) { const d = k * dry; B.hips.rotation.z += 0.07 * s1 * d; B.hips.rotation.x += (0.03 + 0.07 * s2) * d; bent(c, 'L', d * (0.12 + 0.3 * bk)); bent(c, 'R', d * (0.12 + 0.3 * bk)); pin(c, 'foot_L', _t, 0.85); }
    B.spine_1.rotation.z += 0.08 * s2 * k; B.chest.rotation.x += (0.1 + 0.07 * s1) * k; B.chest.rotation.y += 0.16 * s2 * k; if (B.neck_1) { B.neck_1.rotation.x += (0.16 * s3 + 0.12 * Math.sin(t * 9) * Math.exp(-shock * 0 - ((t * w) % 5))) * k; B.neck_1.rotation.y += 0.2 * s1 * k; }
    if (!quad || dry < 0.5) for (const [s, sg] of [['L', 1], ['R', -1]]) { const A = B['upperarm_' + s], F = B['forearm_' + s]; A.rotation.x += (0.12 + 0.24 * Math.sin(t * w * 1.3 + sg)) * k; A.rotation.z += sg * (0.1 + 0.12 * s1 * sg) * k; F.rotation.x -= 0.2 * (1 + Math.sin(t * w * 1.6 + 2 * sg)) * k; }
  }
}
