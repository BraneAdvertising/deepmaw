// MELEE RIG (owner: the melee lane): the geometry behind the chomp and the consume. Where a body can be bitten (points of the real skin, skinned on the CPU),
// and how a creature brings its mouth or a hand exactly onto such a point: the head turns to it, neck and back follow, the hips stoop or rear, and what is left
// is closed by moving the whole model. Works in world space on the posed bones, after every pose of the frame; poseKaiju rewrites all bones the next frame, so
// nothing accumulates. Lengths are in radii R (one unit of the GLB). No allocation per frame.
import * as THREE from 'three';
const V3 = THREE.Vector3, Q4 = THREE.Quaternion, M4 = THREE.Matrix4, clamp = (v, a, b) => (v < a ? a : v > b ? b : v), D2R = Math.PI / 180;
// Only the pack rigs have the bind data and skin regions used by melee.
// Custom rigs use the same contact and hit logic as procedural monsters.
export function kzOf(m) {
  const k = m?.model?.kz;
  return k && !k.dead && k.cur?.form.bones ? k.cur : null;
}
export const QUAD = { gormaul: 1, skritch: 1 };
/** region of a skin point, from the bone that carries it */
export const REG = { head: 0, neck: 1, trunk: 2, arm: 3, hand: 4, leg: 5, foot: 6, tail: 7 };
const regOf = (n) => (/^(head|jaw|eye|x_ear|x_lure|x_tongue|tongue|x_whisk)/.test(n) ? 0 : /^neck/.test(n) ? 1 : /^(upperarm|forearm)/.test(n) ? 3 : /^(hand|claws|x_finger|x_thumb)/.test(n) ? 4 : /^(thigh|shin)/.test(n) ? 5 : /^(foot|toe)/.test(n) ? 6 : /tail/.test(n) ? 7 : 2);
const SKIP = /broken|brk_|hair|hackle|ears|sacs|whisk|quill|rift|ribs|mantle_in|lens|aerial|chimney|reactor|slewing|harness|intakes|carriage|backplane|axle|grate|nose|abscess|spine|fin|gill/;
const N = 110;
/** the points of the skin of creature c a mouth can close on: bind position, normal, bones and weights, region (made once per form, shared) */
export function sitesOf(c) {
  const f = c.form; if (f._ms) return f._ms; const V = []; let lod = 9;
  c.scene.traverse((o) => { if (o.isSkinnedMesh) { const l = o.userData.lod ?? (o.parent && o.parent.userData.lod); if (l !== undefined && l < lod) lod = l; } });
  const use = (o) => o.isSkinnedMesh && (o.userData.lod ?? o.parent.userData.lod) === lod && /^(skin|armor)$/.test(o.material.name) && !SKIP.test(o.name); let tot = 0; c.scene.traverse((o) => { if (use(o)) tot += o.geometry.attributes.position.count; });
  c.scene.traverse((o) => { if (!use(o)) return; const a = o.geometry.attributes, n = a.position.count, st = Math.max(1, Math.floor(Math.max(n / 420, Math.min(n / 40, tot / 2200)))); for (let i = 0; i < n; i += st) V.push([a, i]); });
  const m = V.length, P = new Float32Array(m * 3), Nn = new Float32Array(m * 3); for (let k = 0; k < m; k++) { const [a, i] = V[k]; P[k * 3] = a.position.getX(i); P[k * 3 + 1] = a.position.getY(i); P[k * 3 + 2] = a.position.getZ(i); Nn[k * 3] = a.normal.getX(i); Nn[k * 3 + 1] = a.normal.getY(i); Nn[k * 3 + 2] = a.normal.getZ(i); }
  /* spread: each next point is the one farthest from those taken; points under another layer of the body (inside the shell) are left out */
  const dist = new Float32Array(m).fill(1e9), out = { n: 0, P: new Float32Array(N * 3), N: new Float32Array(N * 3), I: new Uint16Array(N * 4), W: new Float32Array(N * 4), reg: new Uint8Array(N), bone: [] }; const sk = skel(c); if (!m || !sk) return (f._ms = out);
  const cov = (k) => { for (let j = 0; j < m; j++) { const x = P[j * 3] - P[k * 3], y = P[j * 3 + 1] - P[k * 3 + 1], z = P[j * 3 + 2] - P[k * 3 + 2], h = x * Nn[k * 3] + y * Nn[k * 3 + 1] + z * Nn[k * 3 + 2]; if (h > 0.035 && h < 0.3 && x * x + y * y + z * z - h * h < 0.0036) return true; } return false; };
  let cur = 0; for (let g = 0; g < 420 && out.n < N; g++) {
    let bi = -1, bd = -1; for (let k = 0; k < m; k++) { if (g) { const d = (P[k * 3] - P[cur * 3]) ** 2 + (P[k * 3 + 1] - P[cur * 3 + 1]) ** 2 + (P[k * 3 + 2] - P[cur * 3 + 2]) ** 2; if (d < dist[k]) dist[k] = d; } if (dist[k] > bd) { bd = dist[k]; bi = k; } }
    if (bi < 0 || bd < 1e-5) break; cur = bi; dist[bi] = 0; if (cov(bi)) continue;
    const j = out.n, [a, i] = V[bi]; let bw = -1, bn = 0; for (let q = 0; q < 4; q++) { const ix = a.skinIndex.getComponent(i, q), w = a.skinWeight.getComponent(i, q); out.I[j * 4 + q] = ix; out.W[j * 4 + q] = w; if (w > bw) { bw = w; bn = ix; } }
    for (let q = 0; q < 3; q++) { out.P[j * 3 + q] = P[bi * 3 + q]; out.N[j * 3 + q] = Nn[bi * 3 + q]; } const nm = sk.bones[bn] ? sk.bones[bn].name : ''; out.bone[j] = nm; out.reg[j] = regOf(nm); out.n++;
  }
  return (f._ms = out);
}
/** the creature's skeleton (one for all its meshes) */
export function skel(c) { if (c._skel === undefined) { c._skel = null; c.scene.traverse((o) => { if (!c._skel && o.isSkinnedMesh) c._skel = o.skeleton; }); } return c._skel; }
const _m = new M4(), _b = new M4(), _s = new M4();
/** the blended skin matrix of site i (world from bind) */
export function siteMat(c, i, out) {
  const S = sitesOf(c), K = skel(c), e = out.elements; for (let q = 0; q < 16; q++) e[q] = 0;
  for (let q = 0; q < 4; q++) { const w = S.W[i * 4 + q]; if (w <= 0) continue; const ix = S.I[i * 4 + q]; _b.multiplyMatrices(K.bones[ix].matrixWorld, K.boneInverses[ix]); const g = _b.elements; for (let r = 0; r < 16; r++) e[r] += w * g[r]; } return out;
}
/** site i in the world: its point (and the outward normal) */
export function sitePos(c, i, p, n) { const S = sitesOf(c); siteMat(c, i, _s); p.set(S.P[i * 3], S.P[i * 3 + 1], S.P[i * 3 + 2]).applyMatrix4(_s); if (n) n.set(S.N[i * 3], S.N[i * 3 + 1], S.N[i * 3 + 2]).transformDirection(_s); return p; }

const W = { x: new Float32Array(N), y: new Float32Array(N), z: new Float32Array(N), nx: new Float32Array(N), ny: new Float32Array(N), nz: new Float32Array(N) }, _p = new V3(), _n = new V3(), _q = new V3(), _r = new V3();
/** choose where attacker (mouth at mp, body radius Ra, feet height ya, facing fx fz) bites creature c of radius Rv: the nearest skin that faces it, not behind another part of the body,
 *  at a height it can reach. Returns the site or -1 */
export function pickSite(c, mp, Ra, Rv, ya, fx, fz, down, jit = 0, bias = null) {
  const S = sitesOf(c), q = Ra / Rv; if (!S.n) return -1;
  for (let i = 0; i < S.n; i++) { sitePos(c, i, _p, _n); W.x[i] = _p.x; W.y[i] = _p.y; W.z[i] = _p.z; W.nx[i] = _n.x; W.ny[i] = _n.y; W.nz[i] = _n.z; }
  const topOk = ya + (q < 0.55 ? 1.15 : 1.9) * Ra, clr = 0.26 * Ra; let best = -1, bs = 1e9;
  for (let i = 0; i < S.n; i++) {
    const dx = W.x[i] - mp.x, dy = W.y[i] - mp.y, dz = W.z[i] - mp.z, d = Math.sqrt(dx * dx + dy * dy + dz * dz) + 1e-6, g = S.reg[i];
    const nh = Math.hypot(W.nx[i], W.nz[i]) + 1e-6, ds = Math.hypot(dx, dz) + 1e-6, face = -(W.nx[i] * (0.5 * fx + 0.5 * dx / ds) + W.nz[i] * (0.5 * fz + 0.5 * dz / ds));   /* 1: looks straight at the attacker */
    let s = d / Ra + 0.9 * (1 - face) + (down ? 0 : 0.5 * Math.max(0, -W.ny[i])) + jit * (((i * 7919) % 101) / 101); if (face < 0.05 && !(down && W.ny[i] > 0.3)) s += 1.2;
    if (g === 0) s += 1.3; else if (g === 4) s += q < 0.7 ? 0.5 : 0.9; else if (g === 6) s += q < 0.55 ? 0.1 : 1; else if (g === 5) s += q < 0.7 ? -0.35 : 0.25; else if (g === 7) s += q < 0.7 ? -0.2 : 0.2; else if (g === 3) s -= 0.1; else if (g === 1) s -= 0.15;
    if (bias) s += bias(i); if (W.y[i] > topOk) s += 2.2 * (W.y[i] - topOk) / Ra; if (W.y[i] < ya + 0.12 * Ra) s += 0.5; if (s >= bs) continue;
    /* is another part of the body in the way? */
    let bl = 0; if (d > 0.35 * Ra) for (let j = 0; j < S.n; j++) { if (j === i) continue; const ex = W.x[j] - mp.x, ey = W.y[j] - mp.y, ez = W.z[j] - mp.z, t = (ex * dx + ey * dy + ez * dz) / d; if (t < 0.1 * Ra || t > d - 0.3 * Math.max(Ra, 0.5 * Rv)) continue; if (ex * ex + ey * ey + ez * ez - t * t < clr * clr) bl++; }
    s += Math.min(2.5, 0.5 * bl); if (s < bs) { bs = s; best = i; }
  }
  return best;
}

// ------------------------------------------------------------------------------------------------ inverse kinematics on the posed bones
const _pq = new Q4(), _dq = new Q4(), _iq = new Q4(), _w = new Q4(), _x = new V3(), _y = new V3(), _z = new V3(), _j = new V3(), _u = new V3(), _v = new V3(), _ax = new V3();
/** turn bone b by the world rotation dq, at most lim radians away from the pose it had (b.userData.mq, set by keep()) */
function turnW(b, dq, lim) {
  _m.extractRotation(b.parent.matrixWorld); _pq.setFromRotationMatrix(_m); _iq.copy(_pq).invert(); _w.copy(_iq).multiply(dq).multiply(_pq); b.quaternion.premultiply(_w);
  const q0 = b.userData.mq; if (q0 && lim < 3) { const a = q0.angleTo(b.quaternion); if (a > lim) { _w.copy(q0).slerp(b.quaternion, lim / a); b.quaternion.copy(_w); } } b.updateMatrixWorld(true);
}
function keep(b) { const u = b.userData; if (!u.mq) u.mq = new Q4(); u.mq.copy(b.quaternion); }
/** rotation taking direction a to b, scaled by k */
function arc(a, b, k, out) { const d = clamp(a.dot(b), -1, 1), an = Math.acos(d) * k; _ax.crossVectors(a, b); if (_ax.lengthSq() < 1e-12) return out.identity(); return out.setFromAxisAngle(_ax.normalize(), an); }
export const wpos = (o, out) => out.setFromMatrixPosition(o.matrixWorld);
const CH = [['neck_2', 38, 0.8], ['neck_1', 38, 0.7], ['chest', 20, 0.5], ['spine_2', 16, 0.4], ['spine_1', 14, 0.35]];
/** the point between the jaws that closes on the flesh: k 0 the lips .. 1 the throat */
export function mouthPt(c, k, out) { const a = c.side.anchor_mouth, t = c.side.anchor_throat || (c.side.anchor_throat = c.scene.getObjectByName('anchor_throat')); wpos(a, out); if (t && k > 0) out.lerp(wpos(t, _z), k); return out; }
const _E = new V3(), _T = new V3(), _D = new V3(), _h = new V3(), _hl = new V3(), _hr = new V3(), _F = new V3(), _e0 = new V3(), _qq = new Q4();
/** knees: bend both legs by a (radians), feet staying at their height (the hips go down) */
function kneel(c, a) {
  const B = c.bones, ri = c.ri; if (!ri || a <= 0.001) return; const fy0 = Math.min(wpos(B.foot_L, _u).y, wpos(B.foot_R, _v).y);
  for (const s of ['L', 'R']) { B['thigh_' + s].rotation.x -= a; const sh = B['shin_' + s]; sh.rotation[ri.knee.ax] += ri.knee.k * 1.9 * a; B['foot_' + s].rotation.x -= 0.9 * a; }
  c.scene.updateMatrixWorld(true); const fy = Math.min(wpos(B.foot_L, _u).y, wpos(B.foot_R, _v).y), R = c.scene.getWorldScale(_z).x; B.hips.position.y += (fy0 - fy) / R; c.scene.updateMatrixWorld(true);
}
/** Bring the mouth of creature c onto the world point T, biting along the world direction D (into the body). w 0..1: how far of the way; o: { k: how deep between the jaws the point sits (0 lips .. 1 throat),
 *  R, lift: may leave the ground, max: how far the whole model may be moved (R), wet: swimming (no stoop), quad }. Returns the gap left (world units) */
export function aimMouth(c, T, D, w, o) {
  const B = c.bones, R = o.R; if (w < 0.002) return mouthPt(c, o.k, _E).distanceTo(T); c.scene.updateMatrixWorld(true);
  mouthPt(c, o.k, _e0); _T.copy(_e0).lerp(T, w); const quad = o.quad;
  // ---- stoop or rear: the hips pitch about the feet, the legs stay under the body
  if (!o.wet) {
    if (quad) { wpos(B.hand_L, _hl); wpos(B.hand_R, _hr); }
    wpos(B.hips, _h); const lev = Math.max(0.5 * R, Math.hypot(_e0.x - _h.x, _e0.z - _h.z)), dy = _T.y - _e0.y; let al = clamp(-dy / lev, -0.38, quad ? 0.42 : 0.85); if (al > 0) al *= 0.72; else al *= 0.8;
    if (Math.abs(al) > 0.01) { B.hips.rotation.x += al; B.thigh_L.rotation.x -= al; B.thigh_R.rotation.x -= al; c.scene.updateMatrixWorld(true); }
    if (dy < -0.25 * R) { kneel(c, clamp((-dy / R - 0.25) * 0.55, 0, 0.75)); }
  }
  for (const [n] of CH) if (B[n]) keep(B[n]); keep(B.head);
  // ---- the head aims, neck and back carry it there
  for (let it = 0; it < 4; it++) {
    mouthPt(c, 1, _F); mouthPt(c, 0, _E); _x.subVectors(_E, _F).normalize(); arc(_x, D, 0.75 * w, _dq); turnW(B.head, _dq, 52 * D2R);
    for (const [n, lim, g] of CH) { const b = B[n]; if (!b) continue; mouthPt(c, o.k, _E); wpos(b, _j); _x.subVectors(_E, _j); _y.subVectors(_T, _j); const lx = _x.length(), ly = _y.length(); if (lx < 1e-6 || ly < 1e-6) continue; _x.divideScalar(lx); _y.divideScalar(ly); arc(_x, _y, g, _dq); turnW(b, _dq, lim * D2R); }
  }
  if (o.roll) { mouthPt(c, 1, _F); mouthPt(c, 0, _E); _x.subVectors(_E, _F).normalize(); _dq.setFromAxisAngle(_x, o.roll * w); turnW(B.head, _dq, 9); }
  // ---- the rest: the whole model
  mouthPt(c, o.k, _E); _x.subVectors(_T, _E); const mx = o.max * R, l = _x.length(); if (l > mx) _x.multiplyScalar(mx / l); shift(c, _x);
  if (quad && !o.wet && !o.hands) { const up = Math.max(0, _x.y); for (const [s, p] of [['L', _hl], ['R', _hr]]) { p.x += _x.x * 0.9; p.z += _x.z * 0.9; p.y += up; aimHand(c, s, p, 1, 2); } }   /* the fore paws stay on the ground */
  return mouthPt(c, o.k, _E).distanceTo(T);
}
/** move the whole model by the world vector d (this frame) */
export function shift(c, d) { const P = c.scene.parent; if (P) { _m.copy(P.matrixWorld).invert(); const e = _m.elements, x = d.x, y = d.y, z = d.z; c.scene.position.x += e[0] * x + e[4] * y + e[8] * z; c.scene.position.y += e[1] * x + e[5] * y + e[9] * z; c.scene.position.z += e[2] * x + e[6] * y + e[10] * z; } else c.scene.position.add(d); c.scene.updateMatrixWorld(true); }
export function handPt(c, s, out) { const n = 'anchor_hand_' + s; const a = c.side[n] || (c.side[n] = c.scene.getObjectByName(n)) || c.bones['hand_' + s]; return wpos(a, out); }
/** bring hand s ('L' | 'R') to the world point T (w 0..1). Returns the distance left */
export function aimHand(c, s, T, w, its = 4, lims = null) {
  const B = c.bones, U = B['upperarm_' + s], F = B['forearm_' + s], H = B['hand_' + s]; if (!U || !F || !H || w < 0.002) return 0; keep(U); keep(F); keep(H);
  handPt(c, s, _u); _hl2.copy(_u).lerp(T, w);
  for (let it = 0; it < its; it++) for (const [b, lim, g] of [[H, 40, 0.35], [F, 95, 0.8], [U, 120, 0.95]]) { handPt(c, s, _u); wpos(b, _j); _x.subVectors(_u, _j).normalize(); _y.subVectors(_hl2, _j).normalize(); arc(_x, _y, g, _dq); turnW(b, _dq, lim * D2R); }
  return handPt(c, s, _u).distanceTo(_hl2);
}
const _hl2 = new V3();
/** reach of an arm: shoulder to hand anchor, stretched (world units) */
export function armReach(c, s, R) { const f = c.form.bones, p = (n) => f[n].position, d = (a, b) => Math.hypot(a[0] - b[0], a[1] - b[1], a[2] - b[2]); if (c._arm === undefined) c._arm = d(p('upperarm_L'), p('forearm_L')) + d(p('forearm_L'), p('hand_L')) + 0.12; return c._arm * R; }
/** bend down (hips and knees) until a hand can reach the world point T; what is still missing is leaned forward. w 0..1 */
export function stoop(c, T, R, w, quad) {
  if (w < 0.01) return; const B = c.bones, A = armReach(c, 'L', R); c.scene.updateMatrixWorld(true); wpos(B.upperarm_L, _h).lerp(wpos(B.upperarm_R, _E), 0.5); const need = clamp((_h.y - T.y - 0.55 * A) / R, 0, 1.6);
  const al = clamp(need * 0.75, 0, quad ? 0.4 : 0.8) * w; if (al > 0.01) { B.hips.rotation.x += al; B.thigh_L.rotation.x -= al; B.thigh_R.rotation.x -= al; c.scene.updateMatrixWorld(true); } if (need > 0.2) kneel(c, clamp((need - 0.2) * 0.7, 0, 0.8) * w);
  wpos(B.upperarm_L, _h).lerp(wpos(B.upperarm_R, _E), 0.5); const d = _h.distanceTo(T), ex = d - 0.92 * A; if (ex > 0) { _x.subVectors(T, _h).multiplyScalar(Math.min(ex, 0.7 * R) * w / d); _x.y = Math.max(_x.y, -0.35 * R) * 0.5; shift(c, _x); }
}
