// BODIES OF FISH (round 33, deep lane): the builders js/sealife_models.js makes its swimmers from. A body is a smooth hull between a back line and a belly line that are given point by point,
// its skin a painted picture (js/seatex.js): scales in rows with their own shine, gill cover, mouth, side line, markings, dark above and pale below. Fins are thin sheets with rays whose web
// lets the water shine through; eyes are round, with a ring and a pupil. Beside aFx every vertex carries uv (into the atlas) and aSk: 0 plain, 1 skin, 2 fin or leaf, 3 eye.
import * as THREE from 'three';
import { Model } from './kinds.js';
import { LO } from './model_fx.js';
import { bake, C3, mx, ss, vn, fb, rnd, finTex, eyeTex } from './seatex.js';

const PI = Math.PI, H = PI / 2;
const _c = new THREE.Color(), _hx = new Map();
export const rgb = (h) => { let c = _hx.get(h); if (!c) { _c.set(h); if (_hx.size > 6000) _hx.clear(); _hx.set(h, (c = [_c.r, _c.g, _c.b])); } return c; };
export const FEW = { on: false };   /* building a whole school as one model: every fish of it with fewer faces */
const cnt = (m) => m.p.length / 3;
export const sm = (a, b, x) => { const t = Math.min(1, Math.max(0, (x - a) / (b - a))); return t * t * (3 - 2 * t); };
/** uv and kind of surface of every vertex so far (what was made by the plain builders has none) */
export function pad(m) { if (!m.q) { m.q = []; m.geometry = geom; } while (m.q.length < m.p.length) m.q.push(0); return m.q; }
function geom() { const g = Model.prototype.geometry.call(this), n = cnt(this), q = pad(this), uv = new Float32Array(n * 2), k = new Float32Array(n); for (let i = 0; i < n; i++) { uv[i * 2] = q[i * 3]; uv[i * 2 + 1] = q[i * 3 + 1]; k[i] = q[i * 3 + 2]; } g.setAttribute('uv', new THREE.BufferAttribute(uv, 2)); g.setAttribute('aSk', new THREE.BufferAttribute(k, 1)); return g; }

/** a smooth surface P(u, v) -> [x, y, z], u and v 0..1 in nu x nv cells, smooth normals from its own slope; col(x, y, z, u, v) -> hex. o.flip: the other side is the outside; o.both: seen from both sides (fins);
 *  o.ring: u closes on itself; o.tex: { r (region of the atlas), k (aSk), uv(u, v) -> [s, t] } */
export function surf(m, nu, nv, P, col, o = {}) {
  const W = nu + 1, V = [], N = [], C = [], T = [], X = o.tex, R = X && X.r, Q = pad(m); for (let j = 0; j <= nv; j++) for (let i = 0; i <= nu; i++) { const u = i / nu, v = j / nv, p = P(u, v); V.push(p); C.push(rgb(typeof col === 'function' ? col(p[0], p[1], p[2], u, v) : col)); if (X) { const t = X.uv ? X.uv(u, v) : [u, v]; T.push([R.u0 + R.du * t[0], R.v0 + R.dv * t[1]]); } const e = 0.004, a = P(o.ring ? (u + e) % 1 : Math.min(1, u + e), v), b = P(o.ring ? (u - e + 1) % 1 : Math.max(0, u - e), v), c = P(u, Math.min(1, v + e)), d = P(u, Math.max(0, v - e));
    const ux = a[0] - b[0], uy = a[1] - b[1], uz = a[2] - b[2], vx = c[0] - d[0], vy = c[1] - d[1], vz = c[2] - d[2]; let x = uy * vz - uz * vy, y = uz * vx - ux * vz, z = ux * vy - uy * vx, l = Math.hypot(x, y, z); if (l < 1e-14) { x = 0; y = 0; z = o.pole ? (v < 0.5 ? 1 : -1) : 1; l = 1; } N.push([x / l, y / l, z / l]); }
  const F = m.fx, k = X ? X.k ?? 1 : 0, put = (i, s) => { const p = V[i], n = N[i], c = C[i], t = X ? T[i] : null; m.p.push(p[0], p[1], p[2]); m.n.push(n[0] * s, n[1] * s, n[2] * s); m.c.push(c[0], c[1], c[2]); m.f.push(F[0], F[1], F[2], F[3]); if (t) Q.push(t[0], t[1], k); else Q.push(0, 0, 0); }, face = (a, b, c, s) => { if (s > 0) { put(a, s); put(b, s); put(c, s); } else { put(a, s); put(c, s); put(b, s); } };
  for (let j = 0; j < nv; j++) for (let i = 0; i < nu; i++) { const a = j * W + i, b = a + 1, c = a + W, d = c + 1; for (const s of o.both ? [1, -1] : [o.flip ? -1 : 1]) { face(a, b, c, s); face(b, d, c, s); } }
}
/** a streamlined body from z0 (nose) back to z1: R(t) -> [half width, half height up, half height down, height of the middle], t 0..1. r: its skin in the atlas (s along, t from the back to the belly) */
export const body = (m, z0, z1, R, col, na, nz, r = null, pw = 1) => { const T = (v) => Math.min(1, v * v * (1.35 - 0.35 * v) * 0.45 + v * 0.55) /* closer together at the head */; surf(m, na, nz, (u, v) => { const t = T(v), q = R(t), a = 2 * PI * u, s = Math.sin(a), c = Math.cos(a); return [q[0] * Math.sign(s) * Math.pow(Math.abs(s), pw), q[3] + (c > 0 ? q[1] : q[2]) * c, z0 + (z1 - z0) * t]; }, col, { ring: true, pole: true, flip: true, tex: r ? { r, k: 1, uv: (u, v) => [T(v), u <= 0.5 ? 2 * u : 2 - 2 * u] } : null }); };
/** a fin between a root line A(t) and a tip line B(t). o.r: its web and rays in the atlas (finTex), o.edge: the colour of its edge */
export const finS = (m, n, A, B, col, o = {}) => {
  const base = new THREE.Color(col), e = o.edge !== undefined ? new THREE.Color(o.edge) : base.clone().lerp(new THREE.Color(0xffffff), o.r ? 0.1 : 0.12), c = new THREE.Color();
  surf(m, n, o.n2 || 1, (u, v) => { const a = A(u), b = B(u), w = o.bow ? o.bow * Math.sin(PI * v) : 0; return [a[0] + (b[0] - a[0]) * v + w, a[1] + (b[1] - a[1]) * v, a[2] + (b[2] - a[2]) * v]; }, (x, y, z, u, v) => { c.copy(base).lerp(e, v); return (o.r ? c : c.multiplyScalar(Math.round(u * n) % 2 ? 0.78 : 1)).getHex(); }, { both: true, tex: o.r ? { r: o.r, k: 2 } : null });
};
/** an eye on the side s of the head: a shallow dome with a picture on it */
export function eyeS(m, s, x, y, z, r, tex, o = {}) { const n = LO || FEW.on || o.few ? 6 : 10, i0 = cnt(m); surf(m, n, 2, (u, v) => { const a = 2 * PI * u, q = v, b = 0.5 * r * Math.sqrt(Math.max(0, 1 - q * q * 0.96)); return [x + s * b, y - Math.cos(a) * r * q * 1.04, z + Math.sin(a) * s * r * q * 1.04]; }, 0xffffff, { ring: true, tex: { r: tex, k: 3, uv: (u, v) => { const a = 2 * PI * u; return [0.5 + 0.5 * Math.sin(a) * v, 0.5 + 0.5 * Math.cos(a) * v]; } } });
  for (let i = i0; i < cnt(m); i++) { const X = m.p[i * 3] - (x - 0.35 * s * r), Y = m.p[i * 3 + 1] - y, Z = m.p[i * 3 + 2] - z, l = Math.hypot(X, Y, Z) || 1; m.n[i * 3] = X / l; m.n[i * 3 + 1] = Y / l; m.n[i * 3 + 2] = Z / l; }   /* a round ball to the light */ if (o.glow) for (let i = i0; i < cnt(m); i++) m.f[i * 4] = o.glow; }

/** height and width lines: rows [t, up, down, width] (parts of the greatest), t 0 the nose .. 1 the root of the tail */
export const LINES = {
  oval: [[0, 0.07, 0.07, 0.1], [0.05, 0.3, 0.26, 0.4], [0.14, 0.62, 0.55, 0.78], [0.27, 0.9, 0.84, 1], [0.42, 1, 1, 0.96], [0.6, 0.9, 0.88, 0.74], [0.78, 0.6, 0.55, 0.44], [0.91, 0.32, 0.3, 0.22], [1, 0.27, 0.26, 0.13]],
  disc: [[0, 0.05, 0.05, 0.12], [0.07, 0.13, 0.12, 0.3], [0.14, 0.33, 0.28, 0.55], [0.26, 0.76, 0.66, 0.9], [0.42, 1, 0.95, 1], [0.58, 0.97, 1, 0.84], [0.74, 0.72, 0.76, 0.56], [0.88, 0.32, 0.33, 0.3], [1, 0.17, 0.17, 0.14]],
  tang: [[0, 0.07, 0.07, 0.16], [0.05, 0.3, 0.2, 0.4], [0.13, 0.66, 0.5, 0.74], [0.26, 0.95, 0.86, 1], [0.44, 1, 1, 0.95], [0.64, 0.86, 0.88, 0.72], [0.82, 0.45, 0.46, 0.38], [0.93, 0.19, 0.19, 0.2], [1, 0.15, 0.15, 0.13]],
  parrot: [[0, 0.24, 0.24, 0.3], [0.04, 0.45, 0.4, 0.52], [0.13, 0.8, 0.68, 0.85], [0.26, 1, 0.94, 1], [0.45, 0.98, 1, 0.92], [0.65, 0.78, 0.82, 0.68], [0.83, 0.48, 0.5, 0.4], [1, 0.36, 0.36, 0.18]],
  bass: [[0, 0.1, 0.16, 0.25], [0.06, 0.3, 0.4, 0.5], [0.16, 0.62, 0.7, 0.86], [0.3, 0.97, 0.93, 1], [0.44, 1, 1, 0.94], [0.62, 0.8, 0.78, 0.68], [0.8, 0.5, 0.44, 0.4], [0.92, 0.33, 0.31, 0.24], [1, 0.31, 0.3, 0.15]],
  pike: [[0, 0.12, 0.2, 0.2], [0.08, 0.32, 0.45, 0.42], [0.2, 0.68, 0.76, 0.8], [0.36, 0.94, 0.94, 1], [0.55, 1, 1, 1], [0.75, 0.84, 0.8, 0.76], [0.9, 0.52, 0.48, 0.4], [1, 0.42, 0.4, 0.2]],
  herring: [[0, 0.1, 0.14, 0.16], [0.07, 0.38, 0.42, 0.5], [0.18, 0.7, 0.76, 0.85], [0.34, 0.96, 1, 1], [0.5, 0.96, 0.98, 0.92], [0.7, 0.68, 0.64, 0.62], [0.87, 0.36, 0.32, 0.32], [1, 0.27, 0.25, 0.14]],
  tuna: [[0, 0.06, 0.08, 0.1], [0.06, 0.32, 0.34, 0.4], [0.18, 0.74, 0.74, 0.82], [0.34, 1, 0.98, 1], [0.5, 0.96, 0.96, 0.96], [0.68, 0.66, 0.66, 0.68], [0.85, 0.28, 0.28, 0.34], [0.95, 0.1, 0.1, 0.24], [1, 0.09, 0.09, 0.14]],
  shark: [[0, 0.1, 0.05, 0.14], [0.03, 0.26, 0.16, 0.4], [0.1, 0.5, 0.44, 0.74], [0.22, 0.82, 0.84, 1], [0.36, 1, 1, 1], [0.52, 0.86, 0.9, 0.86], [0.7, 0.56, 0.56, 0.55], [0.87, 0.3, 0.3, 0.3], [1, 0.22, 0.22, 0.14]],
  eel: [[0, 0.3, 0.35, 0.4], [0.03, 0.7, 0.7, 0.8], [0.08, 1, 1, 1], [0.4, 0.95, 0.95, 0.9], [0.75, 0.7, 0.7, 0.6], [1, 0.12, 0.12, 0.2]],
};
const _r = [0, 0, 0];
/** the line at t: [up, down, width], smooth through its points */
export function lineAt(K, t) { let i = 0; while (i < K.length - 2 && t > K[i + 1][0]) i++; const a = K[Math.max(0, i - 1)], b = K[i], c = K[i + 1], d = K[Math.min(K.length - 1, i + 2)], w = c[0] - b[0], x = Math.min(1, Math.max(0, (t - b[0]) / w)), x2 = x * x, x3 = x2 * x; for (let q = 1; q < 4; q++) { const s0 = i ? (c[q] - a[q]) * w / (c[0] - a[0]) : (c[q] - b[q]) * 1.4, s1 = d !== c ? (d[q] - b[q]) * w / (d[0] - b[0]) : c[q] - b[q]; _r[q - 1] = Math.max(0.01, (2 * x3 - 3 * x2 + 1) * b[q] + (x3 - 2 * x2 + x) * s0 + (3 * x2 - 2 * x3) * c[q] + (x3 - x2) * s1); } return _r; }

/** the skin of a fish. o: { back, side, belly (hex), nS scales along the body (0: none), gl shine 0..1, gill (t of the edge of the gill cover, 0 none), slits (sharks), mouth [t, y, droop], line (y of the side line),
 *  mark(c, z, y, t, q) -> colour (z along: 0.46 the nose .. -0.385, y -1..1 the height), mot (cloudiness) } */
export function skinTex(key, o, w = 160, h = 64) {
  const K = LINES[o.line0] || o.line0 || LINES.oval, back = C3(o.back), belly = C3(o.belly ?? 0xf2f6f8), side = o.side !== undefined ? C3(o.side) : mx(back, belly, 0.45), hh = o.h || 0.28, nS = o.nS ?? 30, nR = Math.max(4, Math.round(nS * (1.25 * hh + 0.35 * (o.w || 0.14)) / 0.845)), gl = o.gl ?? 0.35, gt = o.gill ?? 0.27, M = o.mouth || [0.06, -0.12, 0.25], b0 = o.b0 ?? -0.55, b1 = o.b1 ?? -0.02, k0 = o.k0 ?? 0.12, k1 = o.k1 ?? 0.7;
  return bake('skin_' + key, w, h, (t, q, out) => {
    const l = lineAt(K, t), yr = Math.cos(PI * q), y = yr * (yr > 0 ? l[0] : l[1]), z = 0.46 - 0.845 * t, n = fb(t * 14, q * 7, 5, 3) - 0.5, yy = y + 0.12 * n; let c = mx(belly, side, ss(b0, b1, yy)); c = mx(c, back, ss(k0, k1, yy)); let g = gl * (0.55 + 0.45 * ss(-0.95, -0.2, yr)) * (1 - 0.5 * ss(0.55, 0.95, yr));
    if (o.mark) c = o.mark(c, z, y, t, q) || c; let k = 1 + (o.mot ?? 0.16) * n * 2;
    const tg = gt ? gt - 0.05 * yr * yr - 0.01 * yr : -1, head = gt ? ss(tg + 0.03, tg - 0.01, t) : 0;
    if (nS && head < 1) { const a = t * nS, b = q * nR, r = Math.floor(b), aa = a + 0.5 * (r & 1), i = Math.floor(aa), fa = aa - i, fb0 = b - r - 0.5, e = fa + 1.5 * fb0 * fb0, ed = ss(0.72, 0.98, e) * (1 - 0.0), s = (1 - head) * (o.sc ?? 1); k *= 1 + s * (0.1 - 0.3 * ed + 0.1 * (rnd(i, r, 3) - 0.5)); g *= 1 + s * (0.7 * (rnd(i, r, 7) - 0.45) - 0.35 * ed); }
    if (gt && !o.slits) { const d = (t - tg) * 40; k *= 1 - 0.42 * Math.exp(-d * d * 2.5) + 0.1 * Math.exp(-(d + 1.4) * (d + 1.4) * 1.5); const d2 = (t - tg * 0.66 - 0.02 * yr) * 46; if (yr < 0.35) k *= 1 - 0.16 * Math.exp(-d2 * d2 * 2); }
    if (o.slits && Math.abs(yr + 0.05) < 0.62) for (let i = 0; i < 5; i++) { const d = (t - 0.205 - i * 0.017 - 0.012 * yr) * 260; k *= 1 - 0.6 * Math.exp(-d * d) * ss(0.62, 0.45, Math.abs(yr + 0.05)); }
    if (o.lat !== 0 && t > 0.2 && !o.slits) { const d = (y - (o.lat ?? 0.12) - 0.18 * ss(0.55, 0.15, t)) * 16; k *= 1 - 0.2 * Math.exp(-d * d) * (0.6 + 0.4 * Math.sin(t * nS * 6.28)); }
    if (M && t < M[0]) { const d = (y - M[1] * (0.4 + 0.6 * t / M[0]) + M[2] * t) * 13; k *= 1 - 0.75 * Math.exp(-d * d); }
    if (o.nos !== 0) { const dx = (t - 0.045) * 90, dy = (y - 0.2) * 12; k *= 1 - 0.6 * Math.exp(-dx * dx - dy * dy); }
    out[0] = c[0] * k; out[1] = c[1] * k; out[2] = c[2] * k; out[3] = 255 * Math.min(1, Math.max(0.02, g));
  });
}
const FT = {}; /** the web of a fin by name */
export const web = (k) => FT[k] || (FT[k] = k === 'tail' ? finTex('tail', 18, { web: 0.4, ray: 0.45 }) : k === 'soft' ? finTex('soft', 12, { web: 0.34 }) : k === 'spine' ? finTex('spine', 10, { spines: 1, web: 0.5, ray: 0.5 }) : k === 'pect' ? finTex('pect', 9, { web: 0.24, ray: 0.4, w: 64 }) : k === 'dot' ? finTex('dot', 14, { web: 0.62, ray: 0.4, dots: 1 }) : k === 'solid' ? finTex('solid', 26, { web: 1, ray: 0.12 }) : finTex('soft2', 14, { web: 0.6, ray: 0.35 }));
const EY = {}; export const eyeOf = (iris, pupil, o) => { const k = iris + '_' + (pupil ?? 0) + '_' + (o ? JSON.stringify(o) : ''); return EY[k] || (EY[k] = eyeTex(k, iris, pupil ?? 0x050508, o)); };

const SHAPE = {   /* the height of a fin along its root, 0 front .. 1 back */
  arch: (t) => Math.pow(Math.sin(PI * Math.min(0.96, 0.14 + 0.82 * t)), 0.6) * (1 - 0.3 * t), sail: (t) => Math.pow(sm(-0.05, 0.22, t), 0.7) * (1 - 0.72 * Math.pow(t, 0.8)), low: (t) => Math.pow(Math.sin(PI * Math.min(0.97, 0.1 + 0.87 * t)), 0.5), tri: (t) => Math.pow(Math.sin(PI * Math.min(1, t * 0.5 + 0.03)), 1.1) * (t > 0.94 ? 0.72 : 1), back: (t) => 0.45 + 0.55 * Math.pow(Math.sin(PI * Math.min(0.94, 0.2 + 0.74 * t)), 0.8) + 0.25 * t };
/** a fish of length L (nose +z). o: line (LINES), h, w (greatest height and width, parts of L), skin (skinTex region), fin, tailC (hex), tail: fork | lune | round | trunc | lyre | none, tk its size,
 *  dors, anal: [[z0, z1, height (of H), sweep, shape, web], ...], pect: length (of L), pelv, eye: [size, z, y, iris, pupil, options], beat, flex, extra(m, L, H, W) } */
export function fishT(m, L, o) {
  const few = LO || FEW.on, far = FEW.on, K = LINES[o.line] || o.line, Hh = L * o.h, W = L * o.w, i0 = cnt(m), z0 = 0.46 * L, z1 = -0.385 * L, big = L > 0.9, na = far ? 4 : few ? 6 : big ? 14 : 10, nz = far ? 4 : few ? 6 : big ? 16 : 10, P = (t) => lineAt(K, Math.min(1, Math.max(0, t))), tz = (z) => (z0 - z) / (z0 - z1), fc = o.fin, md = (t) => (o.mid || 0) * Hh * Math.sin(PI * t);
  body(m, z0, z1, (t) => { const l = P(t); return [0.5 * W * l[2], 0.5 * Hh * l[0], 0.5 * Hh * l[1], md(t)]; }, 0xffffff, na, nz, o.skin, o.pw || 1);
  const top = (z) => { const t = tz(z), l = P(t); return md(t) + 0.5 * Hh * l[0]; }, bot = (z) => { const t = tz(z), l = P(t); return md(t) - 0.5 * Hh * l[1]; }, wid = (z, y) => { const t = tz(z), l = P(t), q = Math.min(0.97, Math.abs((y - md(t)) / (0.5 * Hh * (y > md(t) ? l[0] : l[1])))); return 0.5 * W * l[2] * Math.sqrt(1 - q * q); };
  const tl = o.tail || 'fork';
  if (tl !== 'none') { const e = P(1), pr = 0.5 * Hh * Math.max(e[0], e[1]) * 0.92, k = o.tk || 1, F = { fork: [0.2, 0.2, 0.17, 0.06], lune: [0.25, 0.25, 0.15, 0.028], round: [0.115, 0.115, 0.145, 0.16], trunc: [0.15, 0.15, 0.145, 0.125], lyre: [0.18, 0.18, 0.24, 0.085], shark: [0.21, 0.11, 0.2, 0.05] }[tl], up = F[0] * L * k, dn = F[1] * L * k, sw = F[2] * L * k, no = F[3] * L * k, shk = tl === 'shark', rnd1 = tl === 'round', n = far ? 2 : few ? 4 : big ? 10 : 8, zr = z1 + 0.015 * L;
    const sg = (q, a, b) => (q > 0 ? a : b);
    finS(m, n, (u) => { const q = 2 * u - 1, a = Math.abs(q); return [0, Math.sign(q) * pr * Math.min(1, a * 1.0 + 0.0) , zr - 0.02 * L * a]; }, (u) => { const q = 2 * u - 1, a = Math.abs(q), hgt = sg(q, up, dn), lk = shk && q < 0 ? 0.6 : 1; return [0, Math.sign(q) * hgt * Math.pow(a, rnd1 ? 0.8 : 0.92), zr - (rnd1 ? sw * (1 - 0.35 * a * a * a) : no + (sw - no) * Math.pow(a, tl === 'lyre' ? 2.6 : tl === 'trunc' ? 2 : 1.5) * lk)]; }, o.tailC ?? fc, { n2: far ? 1 : few ? 1 : 2, r: o.solid ? null : web('tail'), edge: o.tailE });
  }
  const run = (LST, f, s) => { for (const [a, b, h, sweep, sh, wb] of LST) { const S = SHAPE[sh || 'arch'], len = Math.abs(a - b); finS(m, far ? 1 : few ? 2 : Math.max(2, Math.min(9, Math.round(len * (big ? 28 : 22)))), (t) => { const z = (a + (b - a) * t) * L; return [0, f(z) - s * 0.03 * Hh, z]; }, (t) => { const z = (a + (b - a) * t) * L, hh = h * Hh * S(t); return [0, f(z) + s * hh, z - sweep * hh]; }, fc, { r: o.solid ? null : web(wb || 'soft'), edge: o.finE, n2: o.solid ? 2 : 1 }); } };
  if (o.dors) run(o.dors, top, 1); if (o.anal && !far) run(o.anal, bot, -1);
  if (o.pect && !far) for (const s of [-1, 1]) { const pl = o.pect * L, py = (o.py ?? -0.16) * Hh, zz = (o.pz ?? 0.19) * L, x = s * wid(zz - 0.02 * L, py) * 0.96, hz = o.stiff ? 1 : 0; finS(m, few ? 2 : 4, (t) => [x * (1 - 0.05 * t), py + (0.035 * L) * (hz ? 0.1 : 1) * (0.5 - t) * (1 - hz), zz - (hz ? 0.085 : 0.01) * L * t], (t) => { const q = hz ? Math.pow(Math.sin(PI * (0.5 - 0.44 * t)), 1.5) : 0.8 + 0.2 * Math.sin(PI * t); return hz ? [x + s * pl * q, py - 0.34 * pl * q, zz - 0.03 * L * t - pl * 0.6 * (1 - 0.3 * t) * q] : [x + s * pl * 0.45 * q, py + pl * (0.34 - 0.95 * t) * q, zz - pl * 0.9 * q]; }, o.pectC ?? fc, { r: o.solid ? null : web('pect'), n2: hz && !few ? 3 : 1, edge: o.finE });
    if (o.pelv !== 0 && !few && !o.stiff) { const pv = (o.pelv ?? 0.6) * pl; finS(m, 2, (t) => [s * 0.1 * W, bot((0.09 - 0.04 * t) * L) * 0.94, (0.09 - 0.04 * t) * L], (t) => [s * (0.1 * W + 0.3 * pv), bot(0.05 * L) - pv * (0.8 - 0.5 * t), (0.06 - 0.03 * t) * L - 0.6 * pv], fc, { r: web('soft') }); }
    if (o.stiff && !few) finS(m, 3, (t) => [s * 0.2 * W, bot((-0.1 - 0.06 * t) * L) * 0.9, (-0.1 - 0.06 * t) * L], (t) => [s * (0.2 * W + 0.05 * L * (1 - t)), bot(-0.12 * L) - 0.035 * L * (1 - 0.6 * t), (-0.13 - 0.06 * t) * L - 0.02 * L], fc, {}); }
  if (o.eye) { const [er, ez, ey, ic, pc, eo] = o.eye, r = er * L, z = ez * L, y = ey * Hh; if (!far) for (const s of [-1, 1]) eyeS(m, s, s * (wid(z, y) - 0.22 * r), y, z, r, eyeOf(ic, pc, eo), { few: !big, glow: o.eyeGlow }); }
  if (o.extra) o.extra(m, L, Hh, W, { top, bot, wid });
  const fr = 2 * PI * (o.beat || 3), wv = (2 * PI * (o.waves ?? 0.8)) / L, fl = (o.flex ?? 0.09) * L; pad(m);
  for (let i = i0, n = cnt(m); i < n; i++) { const z = m.p[i * 3 + 2]; m.f[i * 4 + 1] = fl * (0.06 + Math.pow(sm(0.2 * L, -0.56 * L, z), 1.4)); m.f[i * 4 + 2] = fr; m.f[i * 4 + 3] = wv; }
}
void vn; void H;
