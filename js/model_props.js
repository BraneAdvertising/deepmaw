// ---- MODELS ---- street furniture and plants with more to look at from ankle height. Same footprints as the simple models they replace (kinds.js keeps the old sizes).
import * as THREE from 'three';
import { fxc, leafFx, barkFx, frondFx, cardFx, cardBasis } from './model_fx.js';

const N0 = fxc(0, 0), GL = fxc(0, 2), CH = fxc(0, 3), LP = fxc(0, 4), T1 = fxc(1, 0);
const IRON = 0x33373d, WOOD = 0x8a5a30;
const LEAF = leafFx(1.2, 1), SPRAY = leafFx(1.2, 1, true), BARK = barkFx(0);
/** push the vertices added since i0 in and out along their direction from (x, y, z): a smooth function of that direction, so shared corners stay together and a ball becomes a lumpy crown */
const lump = (m, i0, x, y, z, amp) => { const s = x * 1.7 + y * 2.3 + z * 3.1, P = m.p; for (let i = i0 * 3; i < P.length; i += 3) { const dx = P[i] - x, dy = P[i + 1] - y, dz = P[i + 2] - z, l = Math.hypot(dx, dy, dz) || 1, ux = dx / l, uy = dy / l, uz = dz / l,
  f = 1 + amp * (Math.sin(3.3 * ux + s) * Math.cos(2.6 * uz - s * 1.7) + 0.7 * Math.sin(4.4 * uy + 2.1 * s + 2.0 * ux) + 0.5 * Math.sin(5.9 * uz + 3.3 * uy + s)); P[i] = x + dx * f; P[i + 1] = y + dy * f; P[i + 2] = z + dz * f; } };
/** n leaf sprays standing out of a ball of radius r: small two-sided blades (leaf code in its spray form: holes between the leaves) that break the ball's outline. They take the ball's own
 *  outward direction as their normal on both faces, so they are lit like the crown they grow from. */
const sprays = (m, n, r, x, y, z, col, sy = 1, fx = SPRAY) => { let s = (Math.abs(x * 911 + y * 577 + z * 313 + r * 131) * 1000 + 7) >>> 0; const rnd = () => { s = (s * 1664525 + 1013904223) >>> 0; return s / 4294967296; };
  for (let i = 0; i < n; i++) { const uy = 0.95 - 1.25 * (i + 0.5) / n, a = i * 2.39996 + rnd() * 0.8, h = Math.sqrt(Math.max(0, 1 - uy * uy)), d = [Math.cos(a) * h, uy, Math.sin(a) * h];
    let t = [d[1] * 0.3 - d[2], d[2] * 0.2 - d[0] * 0.3, d[0] - d[1] * 0.2]; const tl = Math.hypot(t[0], t[1], t[2]) || 1, sp = rnd() * 6.28, b = [d[1] * t[2] - d[2] * t[1], d[2] * t[0] - d[0] * t[2], d[0] * t[1] - d[1] * t[0]];
    t = t.map((v, k) => (v / tl) * Math.cos(sp) + (b[k] / tl) * Math.sin(sp));   /* across the blade: any direction square to d */
    const L = r * (0.4 + 0.22 * rnd()), w = L * (0.5 + 0.2 * rnd()), at = (k, q) => [x + d[0] * r * k + t[0] * q, y + (d[1] * r * k + t[1] * q) * sy, z + d[2] * r * k + t[2] * q], k0 = 0.74, k1 = k0 + L / r;
    const A = at(k0, 0), T = at(k1, 0), Lf = at(k0 + (k1 - k0) * 0.45, w), Rt = at(k0 + (k1 - k0) * 0.45, -w), sh = 0.95 + 0.25 * rnd();
    for (const [p, q, c] of [[A, T, Lf], [A, Lf, T], [A, Rt, T], [A, T, Rt]]) { const v0 = m.n.length; m.tri(p, q, c, col, { shade: sh, fx }); for (let j = v0; j < m.n.length; j += 3) { m.n[j] = d[0]; m.n[j + 1] = d[1]; m.n[j + 2] = d[2]; } } } };
/** leafy blob (canopy, bush): lumpy, darker underneath, lighter on top, with a few leaf sprays standing out of it. o.fx: its leaf code, o.lump: how lumpy, o.sprays: how many */
const blob = (m, r, x, y, z, col, o = {}, ws = 7, hs = 5) => { const i0 = m.p.length / 3; m._add(new THREE.SphereGeometry(r, ws, hs), x, y, z, col, { fx: LEAF, ...o }); lump(m, i0, x, y, z, o.lump ?? 0.13); sprays(m, o.sprays ?? (ws >= 7 ? 6 : 3), r, x, y, z, col, o.sy ?? 1); const sy = r * (o.sy ?? 1); m.shadeY(i0, y - sy, y + sy, o.lo ?? 0.58, o.hi ?? 1.12); };

/** ---- SURFACES ---- one leaf card (2 triangles): middle c, outward direction d, half size h */
const card = (m, c, d, h, col, shade, needle) => { const [A, B] = cardBasis(d), v0 = m.n.length, f0 = m.f.length, K = [[-1, -1], [1, -1], [1, 1], [-1, 1]], q = K.map(([u, v]) => [c[0] + h * (A[0] * u + B[0] * v), c[1] + h * (A[1] * u + B[1] * v), c[2] + h * (A[2] * u + B[2] * v)]);
  m.quad(q[0], q[1], q[2], q[3], col, { shade }); for (let j = v0; j < m.n.length; j += 3) { m.n[j] = d[0]; m.n[j + 1] = d[1]; m.n[j + 2] = d[2]; } [0, 1, 2, 0, 2, 3].forEach((k, i) => { const F = cardFx(needle, h, K[k][0], K[k][1]); for (let e = 0; e < 4; e++) m.f[f0 + i * 4 + e] = F[e]; }); };
/** a crown: balls = [r, x, y, z, colour, squeeze]; the first `core` of them get a dark core (so no sky shows through the middle), and n leaf cards are spread over the outside of them all */
const crown = (m, balls, n, core, seg = [6, 4], big = 0.6) => {
  let y0 = 1e9, y1 = -1e9, area = 0, sd = (balls[0][0] * 7919 + n * 31) >>> 0; const rnd = () => { sd = (sd * 1664525 + 1013904223) >>> 0; return sd / 4294967296; };
  balls.forEach(([r, x, y, z, col, sy], i) => { y0 = Math.min(y0, y - r * sy); y1 = Math.max(y1, y + r * sy); area += r * r; if (i < core) blob(m, r * 0.76, x, y, z, col, { sy, sprays: 0, lo: 0.3, hi: 0.72 }, i ? 5 : seg[0], i ? 3 : seg[1]); });
  const S = []; for (const [r, x, y, z, col, sy] of balls) { const k = Math.round(260 * r * r / area); for (let i = 0; i < k; i++) { const uy = 1 - 2 * (i + 0.5) / k, a = i * 2.39996, h = Math.sqrt(1 - uy * uy), d = [Math.cos(a) * h, uy, Math.sin(a) * h], q = 0.8 + 0.12 * rnd(), c = [x + d[0] * r * q, y + d[1] * r * q * sy, z + d[2] * r * q];
    if (balls.some((b) => b[1] !== x && Math.hypot(c[0] - b[1], (c[1] - b[2]) / b[5], c[2] - b[3]) < b[0] * 0.72)) continue; S.push([c, d, col]); } }   /* hidden inside another ball */
  const h0 = big * Math.sqrt(area * 12.566 * S.length / 260 / n); for (let i = 0; i < n; i++) { const [c, d, col] = S[Math.min(S.length - 1, Math.floor((i + 0.5) * S.length / n))], t = (c[1] - y0) / (y1 - y0); card(m, c, d, h0 * (0.85 + 0.3 * rnd()), col, (0.55 + 0.62 * t) * (0.86 + 0.28 * rnd())); } };

export function lamp(m) {
  m.cyl(0.16, 0.2, 0.5, 0, 0.25, 0, IRON, 6, { fx: N0 });
  m.cyl(0.055, 0.085, 6.3, 0, 3.65, 0, 0x4a4e55, 6, { open: true, fx: N0 });
  m.cyl(0.05, 0.055, 0.5, 0, 6.72, 0.17, 0x4a4e55, 4, { open: true, rx: 0.75, fx: N0 }); m.cyl(0.045, 0.05, 0.75, 0, 6.93, 0.68, 0x4a4e55, 4, { open: true, rx: 1.45, fx: N0 });   // swept arm
  m.box(0.34, 0.1, 0.74, 0, 6.93, 1.2, 0x3a3e45, { fx: N0 }); m.box(0.4, 0.05, 0.86, 0, 6.985, 1.2, 0x3a3e45, { fx: N0 });   // head + hood
  m.box(0.28, 0.06, 0.62, 0, 6.85, 1.2, 0xfff0c0, { fx: LP });                                                             // lens
  m.box(0.1, 0.32, 0.012, 0, 0.72, 0.112, 0x3c4046, { fx: N0 });                                                            // access door
}
export function trafficlight(m) {
  m.cyl(0.13, 0.17, 0.45, 0, 0.225, 0, 0x2a2d33, 8, { fx: N0 }); m.cyl(0.07, 0.09, 4.7, 0, 2.8, 0, 0x3a3e45, 8, { open: true, fx: N0 });
  m.box(0.12, 0.12, 1.1, 0, 5.05, 0.5, 0x3a3e45, { fx: N0 }); m.box(0.16, 0.16, 0.16, 0, 5.12, 0, 0x2a2d33, { fx: N0 });
  m.box(0.17, 0.26, 0.1, 0, 1.25, 0.1, 0xe8c62a, { fx: N0 }); m.box(0.08, 0.08, 0.03, 0, 1.25, 0.16, 0x22252a, { fx: N0 });   // push-button box
}
export function bench(m) {
  for (const z of [-0.14, 0.02, 0.18]) m.box(1.8, 0.045, 0.13, 0, 0.5, z, WOOD, { fx: N0 });
  for (const y of [0.72, 0.92]) m.box(1.8, 0.14, 0.04, 0, y, -0.225, WOOD, { rx: -0.12, fx: N0, shade: y > 0.8 ? 1.06 : 0.94 });
  for (const s of [-1, 1]) { m.box(0.07, 0.48, 0.07, s * 0.8, 0.24, 0.17, IRON, { fx: N0 }); m.box(0.07, 1.0, 0.07, s * 0.8, 0.5, -0.215, IRON, { rx: -0.06, fx: N0 }); m.box(0.07, 0.06, 0.46, s * 0.8, 0.46, -0.02, IRON, { fx: N0 }); m.box(0.08, 0.05, 0.44, s * 0.8, 0.72, -0.01, IRON, { fx: N0 }); m.box(0.06, 0.22, 0.06, s * 0.8, 0.6, 0.18, IRON, { fx: N0 }); }
}
export function bin(m) {
  m.cyl(0.35, 0.29, 0.9, 0, 0.46, 0, 0x33684a, 10, { fx: N0 }); m.cyl(0.365, 0.365, 0.07, 0, 0.3, 0, 0x244a35, 10, { open: true, fx: N0 }); m.cyl(0.375, 0.375, 0.07, 0, 0.82, 0, 0x244a35, 10, { open: true, fx: N0 });
  m.cyl(0.38, 0.38, 0.05, 0, 0.93, 0, 0x26282c, 10, { fx: N0 }); m.cyl(0.2, 0.36, 0.07, 0, 0.99, 0, 0x2e3035, 10, { fx: N0 }); m.cyl(0.13, 0.13, 0.012, 0, 1.019, 0, 0x08080a, 8, { fx: N0 });
  m.box(0.2, 0.2, 0.012, 0, 0.56, 0.325, 0xe8e8e0, { rx: -0.066, fx: N0 });
}
export function hydrant(m) {
  m.cyl(0.21, 0.21, 0.05, 0, 0.025, 0, 0x8a1f18, 8, { fx: N0 }); m.cyl(0.15, 0.17, 0.56, 0, 0.33, 0, 0xd23a2a, 8, { open: true, fx: N0 }); m.cyl(0.18, 0.18, 0.05, 0, 0.62, 0, 0xb02c20, 8, { fx: N0 });
  m.sph(0.155, 0, 0.66, 0, 0xd23a2a, { sy: 1.25, fx: N0 }, 8); m.cyl(0.045, 0.045, 0.09, 0, 0.9, 0, 0xc9ccd2, 5, { fx: CH });
  for (const s of [-1, 1]) { m.cyl(0.075, 0.075, 0.12, s * 0.19, 0.46, 0, 0xd23a2a, 6, { rz: Math.PI / 2, fx: N0 }); m.cyl(0.055, 0.055, 0.03, s * 0.235, 0.46, 0, 0xc9ccd2, 5, { rz: Math.PI / 2, fx: CH }); }
  m.cyl(0.095, 0.095, 0.11, 0, 0.42, 0.145, 0xd23a2a, 6, { rx: Math.PI / 2, fx: N0 }); m.cyl(0.07, 0.07, 0.03, 0, 0.42, 0.185, 0xc9ccd2, 6, { rx: Math.PI / 2, fx: CH });
}
export function mailbox(m) {
  for (const [x, z] of [[-0.19, -0.17], [0.19, -0.17], [-0.19, 0.17], [0.19, 0.17]]) m.box(0.05, 0.42, 0.05, x, 0.21, z, 0x1d2f5c, { fx: N0 });
  m.box(0.5, 0.7, 0.45, 0, 0.77, 0, 0x2a5aaa, { fx: fxc(0, 1) }); m.cyl(0.225, 0.225, 0.5, 0, 1.12, 0, 0x2a5aaa, 10, { rz: Math.PI / 2, fx: fxc(0, 1) });
  m.box(0.34, 0.035, 0.02, 0, 1.12, 0.226, 0x0c1424, { fx: N0 }); m.box(0.36, 0.09, 0.03, 0, 1.17, 0.228, 0x1d3f7c, { rx: 0.3, fx: N0 }); m.box(0.3, 0.2, 0.012, 0, 0.8, 0.228, 0xf2f2ec, { fx: N0 }); m.box(0.2, 0.05, 0.014, 0, 0.84, 0.229, 0xc0392b, { fx: N0 });
}
export function busstop(m) {
  m.box(3.6, 0.1, 1.6, 0, 2.62, 0, 0x4a4f56, { fx: N0 }); m.box(3.5, 0.05, 1.5, 0, 2.55, 0, 0xcfd6dc, { fx: N0 });
  for (const s of [-1, 1]) { m.box(0.09, 2.6, 0.09, s * 1.7, 1.3, 0.6, 0x4a4f56, { fx: N0 }); m.box(0.09, 2.6, 0.09, s * 1.7, 1.3, -0.7, 0x4a4f56, { fx: N0 }); }
  m.box(3.3, 1.75, 0.03, 0, 1.5, -0.7, 0x8fb4c8, { fx: GL }); m.box(3.4, 0.07, 0.07, 0, 0.6, -0.7, 0x4a4f56, { fx: N0 }); m.box(3.4, 0.07, 0.07, 0, 2.4, -0.7, 0x4a4f56, { fx: N0 });
  m.box(0.03, 1.75, 1.15, -1.7, 1.5, -0.08, 0x8fb4c8, { fx: GL });
  m.box(0.08, 1.7, 1.1, 1.7, 1.45, -0.08, 0x22252a, { fx: N0 }); m.box(0.02, 1.5, 0.94, 1.652, 1.45, -0.08, 0xf2e6c8, { fx: LP }); m.box(0.022, 0.5, 0.7, 1.648, 1.6, -0.08, 0xd9513a, { fx: LP });   // lit poster
  m.box(2.0, 0.07, 0.42, -0.3, 0.52, -0.4, 0x6a4a2a, { fx: N0 }); for (const x of [-1.15, 0.55]) m.box(0.07, 0.5, 0.36, x, 0.25, -0.4, 0x4a4f56, { fx: N0 });
  m.box(0.5, 0.3, 0.04, -1.2, 2.82, 0.7, 0x2f6fb0, { fx: N0 }); m.box(0.2, 0.14, 0.045, -1.2, 2.82, 0.702, 0xf4f4f0, { fx: N0 });
}
export function kiosk(m) {
  m.box(3, 2.4, 2.4, 0, 1.2, 0, 0xe8e0d0, { fx: N0 }); m.box(3.02, 0.5, 2.42, 0, 0.25, 0, 0x7d8a8f, { fx: N0 }); m.box(3.4, 0.14, 2.8, 0, 2.53, 0, 0xb5403a, { fx: N0 });
  m.box(2.4, 0.95, 0.04, 0, 1.45, 1.205, 0x1c2b3a, { fx: GL }); m.box(2.6, 0.08, 0.3, 0, 0.95, 1.3, 0x8a5a30, { fx: N0 });
  for (let i = 0; i < 6; i++) m.box(0.5, 0.05, 0.75, -1.25 + i * 0.5, 2.3, 1.5, i % 2 ? 0xf4f0e6 : 0xc84a3a, { rx: 0.42, fx: N0 });   // striped awning
  m.box(1.6, 0.34, 0.05, 0, 2.2, 1.22, 0x2a3138, { fx: N0 }); m.box(1.3, 0.2, 0.055, 0, 2.2, 1.223, 0xffd76a, { fx: LP });
  m.box(0.8, 1.9, 0.04, 0.9, 1.0, -1.205, 0x6a5a48, { fx: N0 }); for (const x of [-1.0, -0.3, 0.4]) m.box(0.5, 0.36, 0.02, x, 1.3 + (x > -0.5 ? 0.2 : 0), 1.23, [0xe0503a, 0x3a8ad0, 0xf0c030][Math.round(x + 1.2) % 3], { fx: N0 });
}
export function billboard(m) {
  m.cyl(0.36, 0.5, 8, 0, 4, 0, 0x666a70, 8, { open: true, fx: N0 }); m.cyl(0.7, 0.7, 0.2, 0, 0.1, 0, 0x55585e, 8, { fx: N0 });
  m.box(12, 5, 0.3, 0, 10, -0.1, 0x3b3f46, { fx: N0 }); m.box(11.6, 4.6, 0.12, 0, 10, 0.1, 0xf4efe2, { fx: N0 });
  m.box(11.6, 2.0, 0.13, 0, 8.7, 0.102, 0xe0503a, { fx: N0 }); m.box(4.6, 2.2, 0.14, -3.1, 10.9, 0.104, 0xffd35a, { fx: N0 }); m.box(5.2, 0.5, 0.14, 2.4, 11.2, 0.104, 0x2a3a5c, { fx: N0 }); m.box(3.6, 0.36, 0.14, 1.6, 10.4, 0.104, 0x2a3a5c, { fx: N0 }); m.box(2.2, 0.5, 0.15, 3.8, 8.7, 0.106, 0xfff4d6, { fx: N0 });
  m.box(12, 0.08, 0.9, 0, 7.42, 0.2, 0x55585e, { fx: N0 }); m.box(12, 0.05, 0.05, 0, 7.95, 0.62, 0x55585e, { fx: N0 });   // catwalk
  for (const x of [-4, 0, 4]) { m.box(0.06, 0.06, 0.9, x, 12.7, 0.2, 0x55585e, { fx: N0 }); m.box(0.5, 0.1, 0.22, x, 12.66, 0.62, 0xfff2c4, { fx: LP }); }
  for (const x of [-5, 5]) m.box(0.2, 5.3, 0.2, x, 9.9, -0.25, 0x55585e, { fx: N0 });
}
// ---------- plants (whole model takes the instance tint, like the simple ones) ----------
export function tree(m, far) {
  m.cyl(0.22, 0.34, 3.4, 0, 1.7, 0, 0x5b4a3b, 6, { open: true, fx: BARK }); m.cyl(0.34, 0.52, 0.4, 0, 0.2, 0, 0x4d3f33, 6, { open: true, fx: BARK });
  m.cyl(0.09, 0.15, 1.7, 0.55, 3.5, 0.2, 0x5b4a3b, 4, { open: true, rz: -0.75, fx: BARK }); m.cyl(0.08, 0.13, 1.6, -0.5, 3.7, -0.25, 0x5b4a3b, 4, { open: true, rz: 0.7, rx: -0.3, fx: BARK });
  crown(m, [[2.2, 0, 5.0, 0, 0x4a6a33, 0.86], [1.6, 1.45, 4.15, 0.6, 0x587739, 0.9], [1.5, -1.38, 4.4, -0.7, 0x3f5b2c, 0.9], [1.3, 0.2, 5.75, -1.1, 0x4f7035, 0.85], [1.25, -0.5, 4.3, 1.3, 0x5c7b3e, 0.85]], far ? 34 : 92, far ? 2 : 3, far ? [5, 3] : [6, 4]);
}
export function treeS(m, far) {
  m.cyl(0.1, 0.19, 1.9, 0, 0.95, 0, 0x5b4a3b, 6, { open: true, fx: BARK });
  crown(m, [[1.16, 0, 2.8, 0, 0x6b8240, 0.94], [0.85, 0.72, 2.35, 0.3, 0x7c914e, 1], [0.7, -0.5, 3.1, -0.3, 0x738a45, 1]], far ? 18 : 49, far ? 1 : 2, [5, 3]);
}
export function bush(m, far) {
  crown(m, [[0.66, 0, 0.5, 0, 0x445e2f, 0.8], [0.48, 0.45, 0.4, 0.2, 0x506b35, 0.9], [0.43, -0.4, 0.38, -0.2, 0x3a522a, 0.9], [0.34, 0.05, 0.8, 0.3, 0x5b763b, 1]], far ? 16 : 54, far ? 1 : 2, far ? [5, 3] : [6, 4]);
}
export function pine(m, far) {
  m.cyl(0.16, 0.34, 3.0, 0, 1.5, 0, 0x4c3d31, 6, { open: true, fx: BARK }); const NEEDLE = leafFx(0.24, 2.2);
  for (let i = 0; i < 5; i++) { const i0 = m.p.length / 3, r = (2.24 - i * 0.42) * (far ? 1 : 0.74), y = 3.0 + i * 1.55, h = 2.9 - i * 0.12; m.cone(r, h, 0, y, 0, i % 2 ? 0x344e39 : 0x2b422f, 8, { open: true, ry: i * 0.5, fx: NEEDLE });
    for (let j = i0 * 3, P = m.p; j < P.length; j += 3) if (P[j + 1] < y - h / 2 + 0.01) { const k = Math.round((Math.atan2(P[j], P[j + 2]) - i * 0.5) / (Math.PI / 4)); if (k & 1) { P[j] *= 0.7; P[j + 2] *= 0.7; P[j + 1] += h * 0.1; } }   /* every other corner of the skirt pulled in: boughs, not a lampshade */
    m.shadeY(i0, y - h / 2, y + h / 2, far ? 0.5 : 0.35, far ? 1 : 0.8);
    if (i < 4) for (let k = 0, n = far ? 4 : 10 - i * 2 + (i > 1 ? 1 : 0); k < n; k++) { const a = k / n * 6.283 + i * 0.7, d = [Math.sin(a) * 0.94, -0.34, Math.cos(a) * 0.94], R = (2.24 - i * 0.42) * (0.5 + 0.18 * (k % 2)); card(m, [d[0] * R, y - h * (0.36 - 0.24 * (k % 3) / 2), d[2] * R], d, 1.12 - i * 0.13, i % 2 ? 0x3a573f : 0x314c36, 0.9 + 0.25 * (k % 3) / 2, true); } }   /* boughs of needles round each tier */
}
export function palm(m) {
  const RING = barkFx(1); for (let i = 0; i < 6; i++) m.cyl(0.165 - i * 0.012, 0.2 - i * 0.012, 1.42, i * i * 0.02, 0.7 + i * 1.37, 0, i % 2 ? 0x9a7a4e : 0x8a6c44, 6, { open: true, rz: -0.03 - i * 0.02, fx: RING });
  /* a frond face: corners as [point, u across the blade, v along it] (frondFx) */
  const T = (a, b, c, col, shade) => { const n0 = m.f.length; m.tri(a[0], b[0], c[0], col, { shade }); if (m.f.length > n0) [a, b, c].forEach((q, j) => { const F = frondFx(q[1], q[2]); for (let e = 0; e < 4; e++) m.f[n0 + j * 4 + e] = F[e]; }); };
  const cx = 0.5, cy = 8.2;
  for (let i = 0; i < 9; i++) {   // fronds: two-segment arcs with a leaflet V
    const an = i / 9 * Math.PI * 2 + 0.2, ca = Math.cos(an), sa = Math.sin(an), L1 = 1.6, L2 = 1.55, w = 0.42, px = -sa, pz = ca, g = i % 2 ? 0x5c7838 : 0x4e6931;
    const A = [cx, cy, 0], B = [cx + sa * L1, cy + 0.45, ca * L1], C = [cx + sa * (L1 + L2), cy - 0.3, ca * (L1 + L2)], q = (P, s, d) => [P[0] + px * s * w, P[1] - d, P[2] + pz * s * w];
    const a = [A, 0, 0], b = [B, 0, 0.5], c = [C, 0, 1];
    for (const s of [-1, 1]) { const b1 = [q(B, s, 0.22), 1, 0.5], c1 = [q(C, s * 0.25, 0.1), 1, 1]; if (s > 0) { T(a, b, b1, g, 1); T(b, c, c1, g, 0.9); T(b, c1, b1, g, 0.9); T(a, b1, b, g, 0.7); T(b, c1, c, g, 0.65); T(b, b1, c1, g, 0.65); } else { T(a, b1, b, g, 1); T(b, c1, c, g, 0.9); T(b, b1, c1, g, 0.9); T(a, b, b1, g, 0.7); T(b, c, c1, g, 0.65); T(b, c1, b1, g, 0.65); } }
  }
  for (const [x, z] of [[0.3, 0.15], [0.7, -0.1], [0.5, 0.25]]) m.sph(0.17, x, 7.95, z, 0x6a4a2a, {}, 5);
}
// the two big trees of the city tier (kindsCity.js keeps their simple shapes for size and mass)
export function oak(m, far) {
  m.cyl(0.42, 0.62, 5.2, 0, 2.6, 0, 0x4f4135, 7, { open: true, fx: BARK }); m.cyl(0.62, 0.95, 0.7, 0, 0.35, 0, 0x43372d, 7, { open: true, fx: BARK });
  m.cyl(0.16, 0.26, 2.8, 1.0, 5.2, 0.3, 0x4f4135, 5, { open: true, rz: -0.8, fx: BARK }); m.cyl(0.15, 0.24, 2.6, -0.9, 5.4, -0.4, 0x4f4135, 5, { open: true, rz: 0.75, rx: -0.3, fx: BARK });
  crown(m, [[3.55, 0, 7.1, 0, 0x4e6a33, 0.85], [2.6, 2.4, 5.8, 0.6, 0x5c783b, 0.9], [2.4, -2.2, 6.0, -0.8, 0x415a2b, 0.9], [2.0, 0.3, 8.4, -1.8, 0x536f36, 0.85], [1.9, -0.7, 6.2, 2.1, 0x587338, 0.85]], far ? 44 : 135, far ? 2 : 3, far ? [5, 3] : [7, 4]);
}
export function bigtree(m, far) {
  m.cyl(0.8, 1.25, 9.4, 0, 4.7, 0, 0x4f4135, 8, { open: true, fx: BARK }); m.cyl(1.25, 1.9, 1.2, 0, 0.6, 0, 0x43372d, 8, { open: true, fx: BARK });
  m.cyl(0.3, 0.5, 5, 1.9, 9.2, 0.6, 0x4f4135, 5, { open: true, rz: -0.8, fx: BARK }); m.cyl(0.28, 0.46, 4.8, -1.8, 9.6, -0.8, 0x4f4135, 5, { open: true, rz: 0.75, rx: -0.3, fx: BARK });
  crown(m, [[6.0, 0, 12.5, 0, 0x425b2e, 0.85], [4.6, 4.4, 10, 1.4, 0x4f6c35, 0.9], [4.4, -4.2, 10.5, -1.8, 0x374f28, 0.9], [3.6, 0.6, 16, 1, 0x5c783d, 0.9], [3.4, 0.8, 11, -4.4, 0x486331, 0.85], [3.2, -1.2, 10.2, 4.6, 0x526f37, 0.85]], far ? 54 : 176, far ? 3 : 4, far ? [6, 4] : [8, 5]);
}
