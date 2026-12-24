// ---- NATURE ---- the shapes of the plants and rocks of the open country (desktop levels; js/kinds.js keeps the simple ones for phones, and for size and mass). The look is in js/flora.js.
import * as THREE from 'three';
import { barkFx, leafFx, boughFx, rockFx, cardFx, cardBasis } from './model_fx.js';

const dice = (s) => () => { s = (Math.imul(s, 1664525) + 1013904223) >>> 0; return s / 4294967296; };
const BARK = barkFx(0);

/** one bough: grows from the trunk at height y in the direction az, length L; s0 its slope at the trunk, k how much it lifts towards the tip; segs pieces. Corners lie flat, the shader turns them to the eye. segs 1: one triangle, 2: three */
export function bough(m, az, y, L, s0, k, w, col, sh, segs = 2, r0 = 0.06, ny = 0.5) {
  const dx = Math.sin(az), dz = Math.cos(az), nl = Math.hypot(1, ny), n = [dx / nl, ny / nl, dz / nl], P = [];
  const pt = (v, e, q) => { const r = r0 + L * v, h = y + L * (s0 * v + k * v * v), hw = w * q; P.push([[dx * r - dz * hw * e, h, dz * r + dx * hw * e], boughFx(hw * e, v, s0 + 2 * k * v), sh * (0.5 + 0.62 * v)]); };   /* it ends in a point: half the area of a card, most of which would be holes */
  const c0 = m.f.length, C = []; if (segs === 1) { pt(0, -1, 1.12); pt(0, 1, 1.12); pt(1.08, 1, 1e-4); C.push(0, 1, 2); } else { pt(0, -1, 1); pt(0, 1, 1); pt(0.5, 1, 1); pt(0.5, -1, 1); pt(1.08, 1, 1e-4); C.push(0, 1, 2, 0, 2, 3, 3, 2, 4); }
  const v0 = m.n.length; for (let i = 0; i < C.length; i += 3) m.tri(P[C[i]][0], P[C[i + 1]][0], P[C[i + 2]][0], col);
  C.forEach((q, i) => { const p = P[q]; for (let e = 0; e < 3; e++) { m.n[v0 + i * 3 + e] = n[e]; m.c[v0 + i * 3 + e] *= p[2]; } for (let e = 0; e < 4; e++) m.f[c0 + i * 4 + e] = p[1][e]; });
}

/** a fir: whorls of boughs that hang below and rise above, some long, some short, a dark heart, a leader on top. 10.4 m */
export function fir(m, far) {
  const rnd = dice(911), H = 10.3, y0 = 1.15, G = [0x3c5236, 0x334a34, 0x465c38], HEART = leafFx(1, 0);
  m.cyl(0.025, 0.27, H - 0.4, 0, (H - 0.4) / 2, 0, 0x54483d, far ? 4 : 6, { open: true, fx: BARK }); m.shadeY(0, 2, H * 0.7, 1, 0.4); if (!far) m.cyl(0.27, 0.42, 0.5, 0, 0.2, 0, 0x463b32, 6, { open: true, fx: BARK });
  { const i0 = m.p.length / 3; m.cone(far ? 0.72 : 0.55, H - y0 - 1.9, 0, (H - 1.4 + y0) / 2 + 0.3, 0, 0x223024, far ? 4 : 5, { open: true, fx: HEART }); m.shadeY(i0, y0, H, 0.5, 0.95); }
  const lv = far ? 9 : 14; for (let i = 0; i < lv; i++) { const t = (i + (far ? 0.2 : 0)) / (lv - 0.6), y = y0 + (H - y0 - 0.5) * Math.pow(t, 0.84), R = 2.6 * Math.pow(1 - t * 0.93, 0.86) * (i ? 1 : 0.8), n = far ? (i < 7 ? 5 : 4) : i < 5 ? 6 : i < 11 ? 5 : 3, a0 = i * 2.39996 + rnd();
    for (let k = 0; k < n; k++) { const L = R * (0.74 + 0.46 * rnd()), q = rnd(); bough(m, a0 + (k + 0.45 * (rnd() - 0.5)) / n * 6.2832, y + (rnd() - 0.5) * 0.45, L, -0.62 + 1.05 * t + 0.2 * (q - 0.5), 0.3 - 0.12 * t, Math.min(L * (far ? 0.58 : 0.48), 1.0) + 0.06, G[(i + k) % 3], (0.72 + 0.42 * t) * (0.86 + 0.3 * rnd()), far || i > 9 ? 1 : 2, 0.05, 0.35 + 0.3 * rnd()); } }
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
export function rock(m) { boulder(m, 1.42, 0, 0.72, 0, 1.14, 0.86, 1.0, 3, 2, STONE[0]); boulder(m, 0.62, 1.42, 0.2, 0.62, 1.1, 0.8, 1, 8, 1, STONE[1], 6); }
export function bigrock(m) { boulder(m, 4.3, 0, 1.7, 0, 1.2, 0.88, 0.95, 26, 3, STONE[1], 15); boulder(m, 2.3, 3.7, 0.9, 1.5, 1.1, 0.95, 1, 34, 2, STONE[0], 8); boulder(m, 1.7, -3.7, 0.6, -1.5, 1.1, 0.85, 1.1, 40, 1, STONE[2], 7); boulder(m, 0.7, 1.6, 0.2, 3.9, 1.2, 0.8, 1, 9, 0, STONE[0], 6); }

// ---------- broadleaf trees and bushes ----------
/** a leaf card: middle c, outward direction d, half size h */
const card = (m, c, d, h, col, sh, small) => { const [A, B] = cardBasis(d), v0 = m.n.length, f0 = m.f.length, K = [[-1, -1], [1, -1], [1, 1], [-1, 1]], q = K.map(([u, v]) => [c[0] + h * (A[0] * u + B[0] * v), c[1] + h * (A[1] * u + B[1] * v), c[2] + h * (A[2] * u + B[2] * v)]);
  m.quad(q[0], q[1], q[2], q[3], col, { shade: sh }); for (let j = v0; j < m.n.length; j += 3) { m.n[j] = d[0]; m.n[j + 1] = d[1]; m.n[j + 2] = d[2]; } [0, 1, 2, 0, 2, 3].forEach((k, i) => { const F = cardFx(small, h, K[k][0], K[k][1]); for (let e = 0; e < 4; e++) m.f[f0 + i * 4 + e] = F[e]; }); };
/** a limb from a to b, bent a little, r0 to r1 thick */
const limb = (m, a, b, r0, r1, col, seg, fx = BARK) => { const d = [b[0] - a[0], b[1] - a[1], b[2] - a[2]], L = Math.hypot(...d); m.cyl(r1, r0, L, (a[0] + b[0]) / 2, (a[1] + b[1]) / 2, (a[2] + b[2]) / 2, col, seg, { open: true, rx: Math.acos(d[1] / L), ry: Math.atan2(d[0], d[2]), fx }); };
/**
 * a crown. o: R its radius, y the height of its middle, ry its half height, k clumps, r their size (share of R), n cards, big: how large a card is, small: which leaves, cols, seed, flat: how much of the underside is missing.
 * The clumps sit on a dome, unevenly, with gaps where the sky and the limbs show; a card belongs to the outside of its clump but is lit half by the whole crown, so the tree has a light and a dark side.
 */
export function crownOf(m, o, far) {
  const rnd = dice(o.seed * 6007 + 11), B = [], { R, y, ry } = o, x0 = o.x || 0, z0 = o.z || 0; for (let i = 0; i < o.k; i++) { const u = 0.92 - (1.92 - (o.flat ?? 0.45)) * (i + 0.5) / o.k, a = i * 2.39996 + rnd() * 0.9, h = Math.sqrt(Math.max(0, 1 - u * u)), q = 0.5 + 0.24 * rnd(); B.push([x0 + Math.cos(a) * h * R * q, y + u * ry * (0.56 + 0.16 * rnd()), z0 + Math.sin(a) * h * R * q, R * o.r * (0.78 + 0.5 * rnd()), i % o.cols.length]); }
  { const i0 = m.p.length / 3; m.sph(R * (o.heart ?? 0.4), x0, y - ry * 0.02, z0, o.core || 0x2c3a22, { sy: 0.92 * ry / R, fx: leafFx(1, 0) }, far ? 5 : 7); m.shadeY(i0, y - ry * 0.6, y + ry * 0.6, 0.7, 1.1); }
  const S = []; for (const b of B) { const k = 46; for (let i = 0; i < k; i++) { const uy = 1 - 2 * (i + 0.5) / k, a = i * 2.39996 + b[0], h = Math.sqrt(1 - uy * uy), d = [Math.cos(a) * h, uy, Math.sin(a) * h], q = b[3] * (0.72 + 0.34 * rnd()), c = [b[0] + d[0] * q, b[1] + d[1] * q * 0.86, b[2] + d[2] * q];
    let hid = false; for (const e of B) if (e !== b && Math.hypot(c[0] - e[0], (c[1] - e[1]) / 0.86, c[2] - e[2]) < e[3] * 0.7) { hid = true; break; } const g = [(c[0] - x0) / R, (c[1] - y) / ry, (c[2] - z0) / R], gl = Math.hypot(...g); if (hid || gl < 0.42) continue; S.push([c, d, g, gl, b[4]]); } }
  for (let i = S.length - 1; i > 0; i--) { const j = Math.floor(rnd() * (i + 1)); [S[i], S[j]] = [S[j], S[i]]; }
  const n = Math.min(S.length, far ? o.nf : o.n), h0 = (o.big || 1) * R * 2.1 / Math.sqrt(n); for (let i = 0; i < n; i++) { const [c, d, g, gl, cl] = S[i], w = 0.55, e = [d[0] * (1 - w) + w * g[0] / gl, d[1] * (1 - w) + w * g[1] / gl + 0.12, d[2] * (1 - w) + w * g[2] / gl], l = Math.hypot(...e) || 1; for (let q = 0; q < 3; q++) e[q] /= l;
    card(m, c, e, h0 * (0.74 + 0.5 * rnd()), o.cols[cl], (0.36 + 0.4 * Math.min(1, gl) + 0.3 * Math.max(0, 0.5 + 0.5 * g[1])) * (0.82 + 0.34 * rnd()), o.small); }
  return B;
}
const OAKS = [0x5a7038, 0x4d6632, 0x667a3e, 0x465c30], BIRCH = [0x7a8c48, 0x6c8242, 0x88964e], HEDGE = [0x4c6236, 0x587040, 0x425731], WOODC = 0x4d4a44;
/** trunk, its foot, limbs to the biggest clumps */
const stem = (m, H, r0, r1, B, n, far, col = WOODC, fx = BARK) => { m.cyl(r1, r0, H, 0, H / 2, 0, col, far ? 4 : 7, { open: true, fx }); if (!far && n) m.cyl(r0 * 0.98, r0 * 1.65, r0 * 1.7, 0, r0 * 0.8, 0, col, 7, { open: true, fx }); [...B].sort((a, b) => b[3] - a[3]).slice(0, far ? 0 : n).forEach((b, i) => limb(m, [0, H * (0.74 + 0.22 * i / n), 0], [b[0] * 0.86, b[1] - b[3] * 0.1, b[2] * 0.86], r1 * 0.8, r1 * 0.3, col, 4, fx)); };
export function tree(m, far) { const B = crownOf(m, { R: 2.75, y: 4.95, ry: 2.35, k: 9, r: 0.42, n: 106, nf: 38, cols: OAKS, seed: 5 }, far); stem(m, 4.3, 0.29, 0.17, B, 4, far); }
export function oak(m, far) { const B = crownOf(m, { R: 4.6, y: 6.9, ry: 3.5, k: 12, r: 0.38, n: 151, nf: 48, cols: OAKS, seed: 9, flat: 0.6 }, far); stem(m, 5.6, 0.56, 0.32, B, 5, far); }
export function bigtree(m, far) { const B = crownOf(m, { R: 8.0, y: 12.6, ry: 6.6, k: 15, r: 0.36, n: 212, nf: 62, cols: OAKS, seed: 14, flat: 0.55 }, far); stem(m, 10.4, 1.15, 0.6, B, 6, far); }
/** a young birch: white bark with dark rings, a light, airy crown of hanging twigs */
export function birch(m, far) { const B = crownOf(m, { R: 1.25, y: 2.95, ry: 1.35, k: 8, r: 0.4, n: 54, nf: 20, cols: BIRCH, seed: 3, small: 1, big: 0.95, core: 0x4a5a2c, heart: 0.3 }, far); stem(m, 2.9, 0.085, 0.045, B, 0, far, 0xa9a69c, barkFx(1)); }
export function bush(m, far) { crownOf(m, { R: 0.86, y: 0.5, ry: 0.62, k: 6, r: 0.5, n: 52, nf: 18, cols: HEDGE, seed: 7, small: 1, big: 0.95, flat: 0.8, core: 0x35472a, heart: 0.34 }, far); }
