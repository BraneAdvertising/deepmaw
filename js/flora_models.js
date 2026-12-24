// ---- NATURE ---- the shapes of the plants and rocks of the open country (desktop levels; js/kinds.js keeps the simple ones for phones, and for size and mass). The look is in js/flora.js.
import * as THREE from 'three';
import { barkFx, leafFx, boughFx, rockFx } from './model_fx.js';

const dice = (s) => () => { s = (Math.imul(s, 1664525) + 1013904223) >>> 0; return s / 4294967296; };
const BARK = barkFx(0);

/** one bough: grows from the trunk at height y in the direction az, length L; s0 its slope at the trunk, k how much it lifts towards the tip; segs pieces. Corners lie flat, the shader turns them to the eye */
export function bough(m, az, y, L, s0, k, w, col, sh, segs = 2, r0 = 0.06, ny = 0.5) {
  const dx = Math.sin(az), dz = Math.cos(az), nl = Math.hypot(1, ny), n = [dx / nl, ny / nl, dz / nl], P = [];
  for (let i = 0; i <= segs; i++) { const v = i / segs, r = r0 + L * v, h = y + L * (s0 * v + k * v * v), sl = s0 + 2 * k * v; for (const e of [-1, 1]) P.push([[dx * r - dz * w * e, h, dz * r + dx * w * e], boughFx(w * e, v, sl), sh * (0.5 + 0.62 * v)]); }
  const c0 = m.f.length, C = []; for (let i = 0; i < segs; i++) { const a = i * 2; C.push(a, a + 1, a + 3, a, a + 3, a + 2); }
  const v0 = m.n.length; for (let i = 0; i < C.length; i += 3) m.tri(P[C[i]][0], P[C[i + 1]][0], P[C[i + 2]][0], col);
  C.forEach((q, i) => { const p = P[q]; for (let e = 0; e < 3; e++) { m.n[v0 + i * 3 + e] = n[e]; m.c[v0 + i * 3 + e] *= p[2]; } for (let e = 0; e < 4; e++) m.f[c0 + i * 4 + e] = p[1][e]; });
}

/** a fir: whorls of boughs that hang below and rise above, some long, some short, a dark heart, a leader on top. 10.4 m */
export function fir(m, far) {
  const rnd = dice(911), H = 10.3, y0 = 1.15, G = [0x3c5236, 0x334a34, 0x465c38], NEEDLE = leafFx(0.3, 1.7);
  m.cyl(0.025, 0.27, H - 0.4, 0, (H - 0.4) / 2, 0, 0x54483d, far ? 4 : 6, { open: true, fx: BARK }); m.shadeY(0, 2, H * 0.7, 1, 0.4); if (!far) m.cyl(0.27, 0.42, 0.5, 0, 0.2, 0, 0x463b32, 6, { open: true, fx: BARK });
  { const i0 = m.p.length / 3; m.cone(far ? 1.15 : 0.8, H - y0 - 1.9, 0, (H - 1.4 + y0) / 2 + 0.3, 0, 0x1f2c20, far ? 5 : 6, { open: true, fx: NEEDLE }); m.shadeY(i0, y0, H, 0.5, 0.95); }
  const lv = far ? 8 : 15; for (let i = 0; i < lv; i++) { const t = (i + (far ? 0.2 : 0)) / (lv - 0.6), y = y0 + (H - y0 - 0.5) * Math.pow(t, 0.84), R = 2.6 * Math.pow(1 - t * 0.93, 0.86) * (i ? 1 : 0.8), n = far ? (i < 5 ? 5 : 3) : i < 5 ? 6 : i < 11 ? 5 : 3, a0 = i * 2.39996 + rnd();
    for (let k = 0; k < n; k++) { const L = R * (0.74 + 0.46 * rnd()), q = rnd(); bough(m, a0 + (k + 0.45 * (rnd() - 0.5)) / n * 6.2832, y + (rnd() - 0.5) * 0.45, L, -0.62 + 1.05 * t + 0.2 * (q - 0.5), 0.3 - 0.12 * t, Math.min(L * (far ? 0.6 : 0.46), 1.0) + 0.06, G[(i + k) % 3], (0.72 + 0.42 * t) * (0.86 + 0.3 * rnd()), far || i > 9 ? 1 : 2, 0.05, 0.35 + 0.3 * rnd()); } }
  bough(m, 0.4, H - 1.0, 0.13, 8.4, 0, 0.17, G[2], 1.1, 1, 0.01, 1.2);   /* the leader */
}

const _v = new THREE.Vector3();
/** a boulder: a ball gone lumpy, then broken along a few planes; the worn edges between the breaks stay round. Its foot is in the ground. seed: which one */
export function boulder(m, r, x, y, z, sx, sy, sz, seed, detail, col, cuts = 9) {
  const rnd = dice(seed * 7919 + 13), g = new THREE.IcosahedronGeometry(1, detail), P = g.attributes.position, n = P.count, N = [], Q = new Float32Array(n * 3); for (let i = 0; i < cuts; i++) { const u = 1.5 * rnd() - 0.45, a = rnd() * 6.2832, h = Math.sqrt(Math.max(0, 1 - u * u)); N.push([Math.cos(a) * h, u, Math.sin(a) * h, 0.6 + 0.3 * rnd()]); }
  const f = [rnd() * 9, rnd() * 9, rnd() * 9];
  for (let i = 0; i < n; i++) { _v.fromBufferAttribute(P, i).normalize(); const { x: a, y: b, z: c } = _v; let l = 1 + 0.13 * Math.sin(2.1 * a + f[0] + 1.3 * b) + 0.1 * Math.sin(2.9 * c + f[1] - 1.7 * a) + 0.06 * Math.sin(5.3 * b + f[2] + 3.1 * c); let px = a * l, py = b * l, pz = c * l;
    for (const q of N) { const d = px * q[0] + py * q[1] + pz * q[2] - q[3]; if (d > 0) { const k = d * 0.93; px -= q[0] * k; py -= q[1] * k; pz -= q[2] * k; } }   /* not quite flat: a break is never a mirror */
    const w = 0.022 * Math.sin(9 * a + f[1]) * Math.sin(8 * b + f[2]) * Math.sin(9 * c + f[0]) * 3; Q[i * 3] = x + (px + a * w) * r * sx; Q[i * 3 + 1] = y + (py + b * w) * r * sy; Q[i * 3 + 2] = z + (pz + c * w) * r * sz; }
  g.dispose();
  /* normals: a corner shares the light of its neighbours unless the edge between them is sharp */
  const F = [], at = new Map(), key = (i) => `${Math.round(Q[i * 3] * 500)},${Math.round(Q[i * 3 + 1] * 500)},${Math.round(Q[i * 3 + 2] * 500)}`; for (let i = 0; i < n; i += 3) { const u = [0, 1, 2].map((e) => Q[(i + 1) * 3 + e] - Q[i * 3 + e]), v = [0, 1, 2].map((e) => Q[(i + 2) * 3 + e] - Q[i * 3 + e]); F.push([u[1] * v[2] - u[2] * v[1], u[2] * v[0] - u[0] * v[2], u[0] * v[1] - u[1] * v[0]]); for (let e = 0; e < 3; e++) { const k = key(i + e); if (!at.has(k)) at.set(k, []); at.get(k).push(i / 3); } }
  const un = F.map((q) => { const l = Math.hypot(...q) || 1; return q.map((v) => v / l); }), fx = rockFx(), K = (i) => [Q[i * 3], Q[i * 3 + 1], Q[i * 3 + 2]];
  for (let i = 0; i < n; i += 3) { if (Q[i * 3 + 1] < -0.12 && Q[i * 3 + 4] < -0.12 && Q[i * 3 + 7] < -0.12) continue; const v0 = m.n.length, me = un[i / 3]; m.tri(K(i), K(i + 1), K(i + 2), col, { fx }); if (m.n.length === v0) continue;
    for (let e = 0; e < 3; e++) { let a = 0, b = 0, c = 0; for (const o of at.get(key(i + e))) { const q = un[o]; if (q[0] * me[0] + q[1] * me[1] + q[2] * me[2] > 0.8) { a += F[o][0]; b += F[o][1]; c += F[o][2]; } } const l = Math.hypot(a, b, c) || 1, j = v0 + e * 3; m.n[j] = a / l; m.n[j + 1] = b / l; m.n[j + 2] = c / l; const s = 0.62 + 0.38 * Math.min(1, Math.max(0, Q[(i + e) * 3 + 1] / (r * 0.6))); for (let w = 0; w < 3; w++) m.c[j + w] *= s; } }
}
const STONE = [0x696762, 0x5f5e5b, 0x716e67];
export function rock(m, far) { boulder(m, 1.42, 0, 0.72, 0, 1.14, 0.86, 1.0, 3, far ? 1 : 3, STONE[0]); boulder(m, 0.62, 1.42, 0.2, 0.62, 1.1, 0.8, 1, 8, far ? 0 : 1, STONE[1], 6); if (!far) boulder(m, 0.3, -1.25, 0.08, 1.05, 1.2, 0.8, 1, 5, 0, STONE[2], 5); }
export function bigrock(m, far) { boulder(m, 4.3, 0, 1.7, 0, 1.2, 0.88, 0.95, 26, far ? 2 : 4, STONE[1], 15); boulder(m, 2.3, 3.7, 0.9, 1.5, 1.1, 0.95, 1, 34, far ? 1 : 2, STONE[0], 8); boulder(m, 1.7, -3.7, 0.6, -1.5, 1.1, 0.85, 1.1, 40, far ? 0 : 2, STONE[2], 7); if (!far) { boulder(m, 0.7, 1.6, 0.2, 3.9, 1.2, 0.8, 1, 9, 1, STONE[0], 6); boulder(m, 0.5, -2.4, 0.15, 3.4, 1, 0.8, 1.2, 12, 0, STONE[1], 5); } }
