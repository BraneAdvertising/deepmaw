// THE ARMY'S MACHINES (effects lane, round 33): tank, launcher lorry, attack helicopter, jet, and what is left of them when they have burnt. All are invented designs.
// Built nose along +x with y up, then turned so that the nose looks along +z, which is what the kinds and the army's code expect. Things that move on their own (turret, gun, launcher box) are
// models of their own with the origin in their hinge; js/army.js draws them where they belong (MOUNT). `lo`: the plain version for the distance, phones and Low.
import * as THREE from 'three';
import { fxc, LO } from './model_fx.js';
import { wheels } from './model_veh.js';

const N0 = fxc(0, 0), T1 = fxc(1, 0), GL = fxc(0, 2), CH = fxc(0, 3), LP = fxc(0, 4), PI2 = Math.PI / 2;
/* where the hinges sit, in the frame of the whole machine (nose +z): y height, z along; len: from the gun's hinge to the muzzle */
export const MOUNT = { turret: { y: 1.5, z: -0.15 }, gun: { y: 0.42, z: 1.35, len: 4.75 }, box: { y: 1.95, z: -2.3 }, boxLen: 4.7 };
const OLIVE = [0x6d6e5c, 0x464b3d, 0x8c8366], SOOT = [0x15130f, 0x241c16, 0x30241b, 0x1b1917, 0x2b2825];
const hs = (x, y, z) => { const s = Math.sin(x * 127.1 + y * 311.7 + z * 74.7) * 43758.5453; return s - Math.floor(s); };
const sn = (x, y, z) => { const i = Math.floor(x), j = Math.floor(y), k = Math.floor(z), u = x - i, v = y - j, w = z - k, l = (a, b, t) => a + (b - a) * t * t * (3 - 2 * t); let r = []; for (let c = 0; c < 2; c++) r.push(l(l(hs(i, j, k + c), hs(i + 1, j, k + c), u), l(hs(i, j + 1, k + c), hs(i + 1, j + 1, k + c), u), v)); return l(r[0], r[1], w); };
/* the paint of one patch: three quiet colours in big blotches; a burnt one is soot, rust and ash */
const paintAt = (x, y, z, burnt) => { const n = sn(x * 0.62 + 9, y * 0.8 + 4, z * 0.62 + 7) + 0.14 * (hs(x * 3, y * 3, z * 3) - 0.5); if (burnt) return n < 0.36 ? SOOT[0] : n < 0.5 ? SOOT[3] : n < 0.6 ? SOOT[1] : n < 0.72 ? SOOT[2] : SOOT[4]; return n < 0.4 ? OLIVE[1] : n < 0.62 ? OLIVE[0] : OLIVE[2]; };

/* a builder with the paint in it */
class B {
  constructor(m, lo, burnt) { this.m = m; this.lo = lo || LO; this.b = !!burnt; this.i0 = m.p.length; }
  col(c) { return this.b ? SOOT[(hs(c * 1e-5, 3, 1) * 5) | 0] : c; }
  /* a painted flat piece, cut into patches of about `s` metres */
  plate(a, b, c, d, sh = 1, s = 0.5) {
    const L = (p, q) => Math.hypot(p[0] - q[0], p[1] - q[1], p[2] - q[2]), nu = this.lo ? 1 : Math.max(1, Math.round(L(a, b) / s)), nv = this.lo ? 1 : Math.max(1, Math.round(L(a, d) / s)), P = (u, v) => [0, 1, 2].map((k) => (a[k] * (1 - u) + b[k] * u) * (1 - v) + (d[k] * (1 - u) + c[k] * u) * v);
    for (let i = 0; i < nu; i++) for (let j = 0; j < nv; j++) { const e = P((i + 0.5) / nu, (j + 0.5) / nv); this.m.quad(P(i / nu, j / nv), P((i + 1) / nu, j / nv), P((i + 1) / nu, (j + 1) / nv), P(i / nu, (j + 1) / nv), this.lo ? this.col(OLIVE[0]) : paintAt(e[0], e[1], e[2], this.b), { fx: N0, shade: sh }); } return this;
  }
  /* a painted box; open bottom */
  pbox(w, h, d, x, y, z, sh = 1, s = 0.5) { const X = w / 2, Y = h / 2, Z = d / 2, p = (i, j, k) => [x + i * X, y + j * Y, z + k * Z]; this.plate(p(-1, 1, 1), p(1, 1, 1), p(1, 1, -1), p(-1, 1, -1), sh, s); this.plate(p(-1, -1, 1), p(1, -1, 1), p(1, 1, 1), p(-1, 1, 1), sh, s); this.plate(p(1, -1, -1), p(-1, -1, -1), p(-1, 1, -1), p(1, 1, -1), sh, s); this.plate(p(1, -1, 1), p(1, -1, -1), p(1, 1, -1), p(1, 1, 1), sh, s); return this.plate(p(-1, -1, -1), p(-1, -1, 1), p(-1, 1, 1), p(-1, 1, -1), sh, s); }
  box(w, h, d, x, y, z, c, o) { this.m.box(w, h, d, x, y, z, this.col(c), { fx: N0, ...o }); return this; }
  /* a tube along x from x0 to x1 */
  tube(r0, r1, x0, x1, y, z, c, n = 10, fx = N0) { this.m.cyl(r1, r0, x1 - x0, (x0 + x1) / 2, y, z, this.col(c), this.lo ? Math.min(6, n) : n, { rz: -PI2, fx }); return this; }
  /* cross-sections along x: [x, bottom, top, half width, how far the shoulder leans in, height of the widest line 0..1] */
  body(S, sh, o = {}) { const secs = S.map(([x, y0, y1, w, k = 0.75, q = 0.45]) => { const ym = y0 + (y1 - y0) * q, R = [[y0, w * (o.keel ?? 0.8)], [ym, w], [y1 - (y1 - y0) * 0.1, w * (k + (1 - k) * 0.35)], [y1, w * k * 0.8]]; return { x, pts: [...R, ...R.slice().reverse().map((p) => [p[0], -p[1]])] }; });
    this.m.loft(secs, (i, j) => { const a = S[i], b = S[i + 1], x = (a[0] + b[0]) / 2, c = o.col ? o.col(i, j, x) : null; if (c) return c; const y = j === 3 ? 2 : j === 7 ? -1 : j % 7 / 3; return [this.lo ? this.col(o.base ?? OLIVE[0]) : o.base !== undefined && !this.b ? o.base : paintAt(x, y * 1.7, j > 3 ? 5 : 0, this.b), o.fx || N0, (sh || 1) * (j === 7 ? 0.6 : 1)]; }, () => [this.col(o.base ?? OLIVE[0]), o.fx || N0, 0.85]); return this; }
  /* a flat wing: root and tip chords [x front, x back], thick t */
  wing(y0, z0, r, y1, z1, t, th, c, fx = N0) { const m = this.m, col = this.col(c), q = (x, y, z) => [x, y, z], h = th / 2, up = z1 === z0 ? [0, 0, 1] : [0, 1, 0], P = (x, y, z, s) => q(x + 0, y + up[1] * h * s, z + up[2] * h * s), f = z1 > z0 || z1 === z0 ? 1 : -1, Q = (a, b, c1, d, sh) => (f > 0 ? m.quad(a, b, c1, d, col, { fx, shade: sh }) : m.quad(d, c1, b, a, col, { fx, shade: sh }));
    const A = (s) => [P(r[0], y0, z0, s), P(r[1], y0, z0, s), P(t[1], y1, z1, s), P(t[0], y1, z1, s)], u = A(1), d = A(-1); if (up[1]) { Q(u[0], u[3], u[2], u[1], 1.05); Q(d[0], d[1], d[2], d[3], 0.75); } else { Q(u[0], u[1], u[2], u[3], 1); Q(d[0], d[3], d[2], d[1], 1); }
    if (!this.lo) for (const [i, j] of [[0, 3], [3, 2], [2, 1]]) { m.quad(u[i], d[i], d[j], u[j], col, { fx, shade: 0.9 }); m.quad(u[j], d[j], d[i], u[i], col, { fx, shade: 0.9 }); } return this; }
  /* turn what was built: nose from +x to +z */
  done() { const { p, n } = this.m; for (const a of [p, n]) for (let i = this.i0; i < a.length; i += 3) { const x = a[i], z = a[i + 2]; a[i] = -z; a[i + 2] = x; } return this.m; }
}

/* ---------------- tank ---------------- */
function track(b, s, slack) {   /* the belt: an outline round the wheels, one plate a link, and its outer edge */
  const z0 = s * 1.1, z1 = s * 1.7, P = [], arc = (cx, cy, r, a0, a1, n) => { for (let i = 0; i <= n; i++) { const a = a0 + (a1 - a0) * i / n; P.push([cx + Math.cos(a) * r, cy + Math.sin(a) * r]); } }, line = (x0, y0, x1, y1, n) => { for (let i = 1; i < n; i++) P.push([x0 + (x1 - x0) * i / n, y0 + (y1 - y0) * i / n]); }, k = b.lo ? 2 : 5, l = b.lo ? 1 : 16;
  arc(2.95, 0.72, 0.38, PI2, -PI2 * 0.75, k); if (!b.lo) line(3.1, 0.37, 2.35, 0.02, 3); P.push([2.35, 0.02]); line(2.35, 0.02, -2.45, 0.02, l); P.push([-2.45, 0.02]); if (!b.lo) line(-2.45, 0.02, -3.12, 0.37, 3); arc(-2.98, 0.72, 0.38, -PI2 * 1.25, -PI2 * 3, k); line(-2.98, 1.1, 2.95, 1.1, l);
  for (let i = 0; i < P.length; i++) { const q = P[i], r = P[(i + 1) % P.length], c = b.col(i & 1 ? 0x232220 : 0x34312c), A = [q[0], q[1] - (q[1] > 1 ? slack * Math.sin(i * 1.7) : 0), z0], C = [r[0], r[1], z1]; b.m.quad([A[0], A[1], z1], A, [C[0], C[1], z0], C, c, { fx: N0 }); b.m.quad(C, [C[0], C[1], z0], A, [A[0], A[1], z1], c, { fx: N0 });
    if (!b.lo) { const e = [q[0] * 0.965, 0.56 + (q[1] - 0.56) * 0.8, z1 * 1], f = [r[0] * 0.965, 0.56 + (r[1] - 0.56) * 0.8, z1]; if (s > 0) b.m.quad([q[0], q[1], z1], C, f, e, c, { fx: N0, shade: 0.8 }); else b.m.quad(e, f, C, [q[0], q[1], z1], c, { fx: N0, shade: 0.8 }); } }
  const n = b.lo ? 5 : 7; for (let i = 0; i < n; i++) { const x = 2.15 - i * (4.4 / (n - 1)), z = s * 1.52; b.m.cyl(0.35, 0.35, 0.28, x, 0.4, z, b.col(0x2b2c28), b.lo ? 7 : 14, { rx: PI2, fx: N0 }); if (!b.lo) { b.m.cyl(0.2, 0.24, 0.32, x, 0.4, z, b.col(0x4d4e43), 10, { rx: PI2, fx: N0 }); b.m.cyl(0.08, 0.08, 0.36, x, 0.4, z, b.col(0x2b2c28), 6, { rx: PI2, fx: N0 }); } }
  if (!b.lo) for (const x of [2.95, -2.98]) b.m.cyl(0.3, 0.3, 0.3, x, 0.72, s * 1.5, b.col(0x47483e), 11, { rx: PI2, fx: N0 });
}
export function tankHull(m, lo, burnt) {
  const b = new B(m, lo, burnt), d = 0.75, W = 1.74;
  b.box(6.2, 0.62, 2.1, -0.1, 0.76, 0, 0x26271f); for (const s of [-1, 1]) track(b, s, burnt ? 0.12 : 0.03);
  /* upper hull: glacis, deck, sides, tail */
  b.plate([1.75, 1.5, W], [3.55, 1.0, W], [3.55, 1.0, -W], [1.75, 1.5, -W], 1.05); b.plate([-3.45, 1.5, W], [1.75, 1.5, W], [1.75, 1.5, -W], [-3.45, 1.5, -W]); b.plate([3.55, 1.0, 1.05], [3.05, 0.42, 1.05], [3.05, 0.42, -1.05], [3.55, 1.0, -1.05], 0.7);
  for (const s of [-1, 1]) { const q = [[-3.5, 1.1, s * W], [3.45, 1.02, s * W], [1.75, 1.5, s * W], [-3.45, 1.5, s * W]]; if (s > 0) b.plate(q[0], q[1], q[2], q[3], 0.9); else b.plate(q[1], q[0], q[3], q[2], 0.9); } b.plate([-3.5, 0.72, -W], [-3.5, 0.72, W], [-3.45, 1.5, W], [-3.45, 1.5, -W], 0.85);
  for (const s of [-1, 1]) { const n = b.lo ? 1 : 6, L = 6.3 / n; for (let i = 0; i < n; i++) { if (burnt && (i + (s > 0 ? 1 : 0)) % 3 === 0) continue; const x = -3.2 + L * (i + 0.5), h = b.lo ? 0.6 : 0.6 + 0.05 * (i & 1); b.pbox(L - (b.lo ? 0 : 0.05), h, 0.06, x, 1.36 - h / 2 - 0.02, s * 1.79, 0.95 - 0.08 * (i & 1), 0.55); if (!b.lo) b.box(L - 0.1, 0.14, 0.02, x, 1.3 - h, s * 1.8, 0x1c1b18); } }   /* side skirts with a rubber hem */
  if (b.lo) { b.box(2.2, 0.05, 2.6, -2.2, 1.52, 0, 0x23241d); return b.done(); }
  for (const s of [-1, 1]) { b.box(1.5, 0.05, 1.05, -2.35, 1.52, s * 0.62, 0x1d1e19); for (let i = 0; i < 7; i++) b.box(0.1, 0.07, 1.0, -3.0 + i * 0.21, 1.54, s * 0.62, 0x3b3c33, { rz: 0.5 }); b.box(0.06, 0.3, 0.75, -3.5, 1.18, s * 0.9, 0x191915); b.box(0.12, 0.12, 0.2, 3.2, 1.2, s * 1.35, burnt ? 0x111111 : 0xfff0c8, { fx: burnt ? N0 : LP }); b.box(0.22, 0.2, 0.05, 3.18, 1.22, s * 1.5, 0x3a3b32); b.box(0.04, 0.12, 0.16, -3.52, 1.34, s * 1.45, burnt ? 0x111111 : 0xb01810, { fx: burnt ? N0 : LP }); b.pbox(1.2, 0.26, 0.34, -0.9 + s * 0.5, 1.63, s * 1.52, 0.9); b.box(0.3, 0.1, 0.1, 3.42, 0.72, s * 0.7, 0x26251f); }
  b.m.cyl(0.26, 0.28, 0.09, 1.35, 1.54, 0.55, b.col(0x3f4136), 10, { fx: N0 }); b.box(0.14, 0.1, 0.36, 1.62, 1.56, 0.55, 0x1b2226, { fx: burnt ? N0 : GL }); b.m.cyl(1.06, 1.1, 0.07, -0.15, 1.52, 0, b.col(0x2b2c25), 18, { fx: N0 }); for (const s of [-1, 1]) b.tube(0.035, 0.035, -1.2, 1.5, 1.55, s * 1.3, 0x22221f, 5);
  if (burnt) for (let i = 0; i < 5; i++) b.box(0.5 + 0.3 * hs(i, 1, 2), 0.06, 0.4, -2.6 + i * 1.1, 1.56 + 0.05 * i % 0.1, 1.2 * (hs(i, 5, 1) - 0.5) * 2, 0x2a2019, { rx: hs(i, 2, 2) - 0.5, rz: hs(i, 3, 2) - 0.5 });
  return b.done();
}
export function tankTurret(m, lo, burnt) {   /* origin: the middle of the turret ring */
  const b = new B(m, lo, burnt); b.body([[-2.55, 0.26, 0.66, 1.02, 0.86], [-1.75, 0.14, 0.76, 1.24, 0.82], [-0.7, 0.04, 0.8, 1.5, 0.8], [0.5, 0.04, 0.77, 1.52, 0.76], [1.2, 0.06, 0.68, 1.16, 0.74], [1.72, 0.16, 0.54, 0.62, 0.8]], 1);
  if (b.lo) { b.m.cyl(0.34, 0.36, 0.24, -0.5, 0.9, -0.45, b.col(0x3f4136), 6, { fx: N0 }); return b.done(); }
  b.m.cyl(0.36, 0.4, 0.22, -0.45, 0.89, -0.5, b.col(0x474a3d), 12, { fx: N0 }); b.m.cyl(0.29, 0.31, 0.06, -0.45, 1.03, -0.5, b.col(0x2e3029), 12, { fx: N0 }); for (let i = 0; i < 6; i++) { const a = i / 6 * 6.28; b.box(0.05, 0.1, 0.16, -0.45 + Math.cos(a) * 0.39, 0.92, -0.5 + Math.sin(a) * 0.39, 0x14191c, { ry: -a, fx: burnt ? N0 : GL }); }
  b.m.cyl(0.3, 0.32, 0.08, -0.4, 0.83, 0.52, b.col(0x3f4136), 10, { fx: N0 }); b.box(0.42, 0.36, 0.34, 0.55, 0.92, 0.55, 0x3d4035); b.box(0.02, 0.22, 0.24, 0.77, 0.94, 0.55, 0x182228, { fx: burnt ? N0 : GL });   /* hatches, the gunner's sight */
  if (!burnt) { b.box(0.62, 0.12, 0.1, -0.05, 1.18, -0.5, 0x1d1e1c); b.tube(0.022, 0.022, 0.2, 1.15, 1.2, -0.5, 0x161614, 5); b.box(0.2, 0.18, 0.16, -0.05, 1.16, -0.66, 0x4a4c3c); for (const s of [-1, 1]) b.m.cyl(0.012, 0.02, 2.1, -1.9, 1.75, s * 0.8, 0x191a18, 4, { rz: 0.12, fx: N0 }); }
  for (const s of [-1, 1]) { for (let i = 0; i < 4; i++) b.tube(0.055, 0.055, 0.72 + i * 0.02, 1.0 + i * 0.02, 0.36 + (i & 1) * 0.13, s * (1.3 + (i >> 1) * 0.13), 0x25261f, 6); b.box(1.0, 0.03, 0.03, -2.75, 0.62, s * 0.5, 0x2c2d26); b.pbox(0.9, 0.3, 0.16, -1.25, 0.46, s * 1.42, 0.92); }
  b.box(0.5, 0.32, 1.7, -2.72, 0.44, 0, 0x5a5340); b.box(0.42, 0.14, 1.2, -2.72, 0.66, 0.1, 0x6b6350, { ry: 0.05 }); for (const z of [-0.85, 0, 0.85]) b.box(0.62, 0.04, 0.04, -2.74, 0.24, z, 0x2c2d26);   /* the basket at the back, full of kit */
  return b.done();
}
export function tankGun(m, lo, burnt) {   /* origin: the trunnion */
  const b = new B(m, lo, burnt); if (b.lo) { b.tube(0.13, 0.1, 0, 4.7, 0, 0, 0x3c3e35, 6); return b.done(); }
  b.body([[0.1, -0.24, 0.24, 0.44, 0.9], [0.62, -0.17, 0.17, 0.24, 0.9]], 0.95); b.tube(0.125, 0.115, 0.5, 2.0, 0, 0, 0x45473c, 10); b.tube(0.175, 0.165, 2.0, 2.75, 0, 0, 0x3b3d33, 12); b.tube(0.105, 0.095, 2.75, 4.4, 0, 0, 0x45473c, 10); b.tube(0.15, 0.15, 4.38, 4.75, 0, 0, 0x2a2b26, 10); for (const s of [-1, 1]) b.box(0.12, 0.14, 0.04, 4.55, 0, s * 0.145, 0x0a0a09); b.tube(0.085, 0.085, 4.7, 4.76, 0, 0, 0x050505, 8); return b.done();
}
/* ---------------- launcher lorry ---------------- */
export function samTruck(m, lo, burnt) {
  const b = new B(m, lo, burnt), W = 1.4; b.box(8.2, 0.34, 1.1, 0, 0.98, 0, 0x20211d); b.pbox(5.6, 0.24, 2.7, -1.4, 1.3, 0, 0.95);
  const G = burnt ? [0x080808, N0] : [0x16232b, GL];   /* cab: a flat face, a raked screen */
  b.plate([4.25, 0.75, W], [4.25, 0.75, -W], [4.3, 1.7, -W], [4.3, 1.7, W]); b.m.quad([4.3, 1.7, W * 0.96], [4.3, 1.7, -W * 0.96], [3.9, 2.52, -W * 0.92], [3.9, 2.52, W * 0.92], G[0], { fx: G[1] }); b.plate([2.1, 2.56, W * 0.94], [3.92, 2.56, W * 0.94], [3.92, 2.56, -W * 0.94], [2.1, 2.56, -W * 0.94]); b.plate([2.1, 0.9, -W], [2.1, 0.9, W], [2.1, 2.56, W * 0.94], [2.1, 2.56, -W * 0.94], 0.85);
  for (const s of [-1, 1]) { const Q = (p, f) => (s > 0 ? f(p[0], p[1], p[2], p[3]) : f(p[1], p[0], p[3], p[2])), z = s * W; Q([[2.1, 0.9, z], [4.25, 0.8, z], [4.3, 1.7, z], [2.1, 1.7, z]], (...a) => b.plate(...a, 0.95)); Q([[2.1, 1.7, z], [2.95, 1.7, z], [2.95, 2.56, z * 0.94], [2.1, 2.56, z * 0.94]], (...a) => b.plate(...a, 0.95)); Q([[2.95, 1.7, z], [4.3, 1.7, z], [3.9, 2.54, z * 0.94], [2.95, 2.54, z * 0.94]], (...a) => b.m.quad(...a, G[0], { fx: G[1] }));
    b.box(0.06, 0.16, 0.3, 4.3, 1.05, s * 1.05, burnt ? 0x0c0c0c : 0xfff0c8, { fx: burnt ? N0 : LP }); for (const x of [3.1, 1.75, -1.7, -3.05]) { b.m.cyl(0.56, 0.56, 0.42, x, 0.56, s * 1.18, b.col(0x191a19), b.lo ? 8 : 16, { rx: PI2, fx: N0 }); if (!b.lo) { b.m.cyl(0.27, 0.3, 0.46, x, 0.56, s * 1.18, b.col(0x4a4b3f), 10, { rx: PI2, fx: N0 }); b.box(1.24, 0.06, 0.5, x, 1.2, s * 1.18, 0x2c2d26); } } if (!b.lo) { b.pbox(1.6, 0.5, 0.5, 0.1, 0.92, s * 1.08, 0.85); b.box(0.12, 0.4, 0.2, 3.95, 2.0, s * 1.62, 0x1c1d1a); b.box(0.24, 0.5, 0.3, -3.9, 0.45, s * 1.5, 0x2c2d26); } }
  if (!b.lo) { b.box(0.14, 0.3, 2.7, 4.36, 0.78, 0, 0x2a2b26); b.box(1.0, 0.7, 2.3, 1.45, 1.75, 0, 0x4a4b3e); for (let i = 0; i < 5; i++) b.box(0.03, 0.5, 2.0, 0.93, 1.75, 0, 0x23241f); b.m.cyl(0.8, 0.9, 0.42, -2.3, 1.6, 0, b.col(0x33352c), 14, { fx: N0 }); b.m.cyl(0.05, 0.05, 1.3, 1.1, 2.7, 0.9, 0x1c1c1a, 5, { fx: N0 }); } return b.done();
}
export function samBox(m, lo, burnt) {   /* origin: the hinge at the back; four tubes lie forward */
  const b = new B(m, lo, burnt); for (const s of [-1, 1]) for (const y of [0.42, 1.24]) { if (burnt && s > 0 && y > 1) continue; b.pbox(4.9, 0.76, 0.8, 1.9, y, s * 0.43, y > 1 ? 1 : 0.85, 0.7); if (b.lo) continue; for (const x of [-0.3, 1.0, 2.4, 3.8]) b.box(0.09, 0.82, 0.86, x, y, s * 0.43, 0x33352c); b.m.cyl(0.3, 0.3, 0.05, 4.37, y, s * 0.43, b.col(0x8d2f22), 12, { rz: PI2, fx: N0 }); b.m.cyl(0.28, 0.28, 0.05, -0.57, y, s * 0.43, b.col(0x11110f), 10, { rz: PI2, fx: N0 }); }
  b.box(4.2, 0.12, 0.5, 1.8, -0.02, 0, 0x26271f); return b.done();
}
/* ---------------- attack helicopter: slim, two seats one behind the other, stub wings with rockets. Its paint takes the instance's colour (the police fly the same machine in blue) ---------------- */
export function heli(m, lo, burnt) {
  const b = new B(m, lo, burnt), C = 0x6d6f62, D = 0x33362f, sec = burnt ? [[-2.9, 1.9, 2.75, 0.4], [-1.9, 1.2, 3.1, 0.75], [-0.6, 0.95, 3.25, 0.86], [0.9, 0.85, 2.7, 0.8], [2.1, 0.85, 2.0, 0.6], [2.7, 1.0, 1.6, 0.35]] : [[-7.4, 2.45, 2.85, 0.13], [-5.0, 2.2, 2.85, 0.24], [-2.9, 1.75, 2.95, 0.46], [-1.9, 1.15, 3.3, 0.78], [-0.6, 0.95, 3.4, 0.86], [0.5, 0.86, 3.12, 0.82], [1.35, 0.82, 2.72, 0.74], [2.4, 0.84, 2.2, 0.62], [3.3, 0.96, 1.72, 0.42], [3.75, 1.12, 1.46, 0.2]];
  const glass = (x, j) => !burnt && ((x > -0.35 && x < 2.95) && (j === 2 || j === 3 || j === 4)); b.body(sec, 1, { base: C, fx: burnt ? N0 : T1, keel: 0.62, col: (i, j, x) => (glass(x, j) ? [0x10202a, GL, 1.1] : null) });
  if (!burnt) { for (const x of [0.5, 1.4]) for (const s of [-1, 1]) if (!b.lo) b.m.box(0.07, 0.75, 0.05, x, 2.5 - (x - 0.5) * 0.35, s * (0.72 - (x - 0.5) * 0.06), D, { rx: -s * 0.28, fx: N0 }); }
  /* engines, mast */
  for (const s of [-1, 1]) { b.tube(0.34, 0.36, -2.3, -0.35, 2.95, s * 0.72, C, 10, burnt ? N0 : T1); b.tube(0.3, 0.26, -0.36, -0.28, 2.95, s * 0.72, 0x0c0c0c, 10); b.tube(0.2, 0.32, -2.75, -2.28, 2.98, s * 0.78, 0x1d1c1a, 10); }
  b.m.cyl(0.13, 0.22, 0.62, -0.05, 3.5, 0, b.col(0x2a2b28), 8, { fx: N0 }); b.m.cyl(0.32, 0.32, 0.12, -0.05, 3.78, 0, b.col(0x232421), 8, { fx: N0 });
  /* stub wings with rocket pods and missiles */
  for (const s of [-1, 1]) { if (burnt && s > 0) continue; b.wing(1.75, s * 0.7, [0.2, -1.15], 1.62, s * 2.5, [-0.05, -1.0], 0.13, C, burnt ? N0 : T1); b.tube(0.27, 0.27, -1.35, 0.35, 1.28, s * 1.5, 0x3c3e36, b.lo ? 6 : 12); b.tube(0.25, 0.05, 0.35, 0.5, 1.28, s * 1.5, 0x1a1a18, 10); if (b.lo) { b.box(1.6, 0.4, 0.4, -0.45, 1.25, s * 2.2, 0x33352f); continue; } for (let i = 0; i < 6; i++) { const a = i / 6 * 6.28; b.tube(0.05, 0.05, 0.3, 0.4, 1.28 + Math.sin(a) * 0.15, s * 1.5 + Math.cos(a) * 0.15, 0x050505, 5); } for (const y of [1.1, 1.38]) for (const q of [-0.14, 0.14]) { b.tube(0.085, 0.085, -1.2, 0.3, y, s * 2.2 + q, 0x4c4e44, 7); b.tube(0.085, 0.01, 0.3, 0.45, y, s * 2.2 + q, 0x14161a, 7); } b.box(0.5, 0.25, 0.07, -0.45, 1.5, s * 1.5, 0x2a2b27); b.box(0.5, 0.25, 0.07, -0.45, 1.45, s * 2.2, 0x2a2b27); }
  /* chin gun and sensor ball */
  if (!b.lo && !burnt) { b.m.sph(0.27, 3.35, 0.95, 0, b.col(0x222420), { fx: N0 }, 10); if (!burnt) b.box(0.04, 0.16, 0.2, 3.6, 0.97, 0, 0x203a48, { fx: GL }); b.m.cyl(0.22, 0.26, 0.24, 2.2, 0.78, 0, b.col(0x2c2d28), 9, { fx: N0 }); } if (!burnt) b.tube(0.045, 0.04, 2.2, 3.5, 0.66, 0, 0x151513, 6);
  /* tail: fin, stabiliser, bar over the tail rotor; wheels on struts */
  if (!burnt) { b.wing(2.7, 0, [-6.7, -7.6], 4.25, 0, [-7.45, -8.0], 0.12, C, T1); for (const s of [-1, 1]) b.wing(2.55, s * 0.1, [-6.1, -6.9], 2.5, s * 1.35, [-6.35, -6.9], 0.07, C, T1); b.m.cyl(0.09, 0.09, 0.45, -7.45, 3.7, 0.2, 0x26272a, 6, { rx: PI2, fx: N0 }); if (!b.lo) for (let i = 0; i < 4; i++) b.m.box(0.14, 1.05, 0.03, -7.45 - Math.sin(i * PI2 + 0.5) * 0.5, 3.7 + Math.cos(i * PI2 + 0.5) * 0.5, 0.44, 0x1a1b1c, { rz: i * PI2 + 0.5, fx: N0 }); }
  for (const s of [-1, 1]) { b.m.cyl(0.2, 0.2, 0.16, 1.1, 0.2, s * 1.05, b.col(0x141414), 10, { rx: PI2, fx: N0 }); b.m.box(0.12, 0.95, 0.1, 0.95, 0.65, s * 0.9, b.col(D), { rx: -s * 0.3, fx: N0 }); } if (!burnt) { b.m.cyl(0.13, 0.13, 0.1, -6.3, 1.55, 0, 0x141414, 8, { rx: PI2, fx: N0 }); b.m.box(0.08, 0.8, 0.08, -6.2, 1.95, 0, D, { rz: -0.2, fx: N0 }); }
  return b.done();
}
/* ---------------- jet: one engine, delta wing, two small fins. 15 m long ---------------- */
export function jet(m, lo) {
  const b = new B(m, lo, false), C = 0x7d858c, D = 0x5d646b, F = fxc(0, 1); b.body([[-7.0, -0.55, 0.62, 0.62, 0.9], [-5.2, -0.6, 0.72, 0.86, 0.85], [-2.6, -0.62, 0.8, 1.12, 0.8], [0.4, -0.6, 0.88, 1.14, 0.72], [2.2, -0.52, 0.86, 0.86, 0.7], [3.9, -0.42, 0.62, 0.6, 0.72], [5.6, -0.3, 0.36, 0.36, 0.75], [7.1, -0.08, 0.1, 0.09, 0.8]], 1, { base: C, fx: F, keel: 0.7 });
  b.m.sph(0.5, 2.9, 0.72, 0, 0x0f1c26, { sx: 2.5, sy: 0.82, sz: 0.86, fx: GL }, b.lo ? 6 : 12); b.box(0.9, 0.35, 0.5, 1.4, 0.84, 0, C, { fx: F }); b.tube(0.56, 0.52, -7.45, -6.9, 0.03, 0, 0x2a2a2c, b.lo ? 8 : 14, CH); b.tube(0.42, 0.42, -7.47, -7.4, 0.03, 0, 0xffa050, 12, LP);
  for (const s of [-1, 1]) { b.wing(-0.12, s * 0.8, [1.9, -4.6], -0.18, s * 4.9, [-3.0, -4.7], 0.13, C, F); b.wing(0.0, s * 0.6, [-5.3, -7.1], 0.0, s * 2.3, [-6.5, -7.4], 0.09, D, F); b.wing(0.5, s * 0.72, [-4.6, -6.7], 2.35, s * 1.25, [-6.1, -7.1], 0.09, D, F); b.wing(0.5, s * 0.72 + 0.001, [-4.6, -6.7], 2.35, s * 1.25, [-6.1, -7.1], 0.09, D, F); if (b.lo) continue; b.box(1.7, 0.72, 0.34, 1.5, -0.02, s * 1.05, D, { fx: F }); b.box(0.04, 0.6, 0.26, 2.36, -0.02, s * 1.05, 0x0a0b0c); for (const z of [2.0, 3.4]) { b.tube(0.1, 0.1, -3.2, -0.4, -0.45, s * z, 0xc4c8ca, 7, F); b.tube(0.1, 0.01, -0.4, 0.0, -0.45, s * z, 0x3a3d40, 7, F); b.box(0.9, 0.22, 0.05, -1.9, -0.28, s * z, D); } b.tube(0.06, 0.06, -4.6, -2.2, -0.16, s * 4.92, 0xc4c8ca, 6, F); }
  return b.done();
}
/** a rocket in flight: 2.4 m, nose along +z */
export function rocket(m, lo) { const b = new B(m, lo, false); b.tube(0.13, 0.13, -1.1, 0.75, 0, 0, 0xc9ccc6, 8, fxc(0, 1)); b.tube(0.13, 0.01, 0.75, 1.2, 0, 0, 0x2c2f33, 8, fxc(0, 1)); b.box(0.3, 0.02, 0.62, -0.9, 0, 0, 0x4a4d50); b.box(0.3, 0.62, 0.02, -0.9, 0, 0, 0x4a4d50); b.tube(0.1, 0.1, -1.13, -1.1, 0, 0, 0xffd090, 7, LP); return b.done(); }

/* ---------------- patrol car of the army: armoured, high on its wheels, a gun on the roof. Nose along +x (the kind turns it, and its wheels roll). Its paint takes the instance's colour ---------------- */
export function patrol(m, lo) {
  const b = new B(m, lo, false), C = 0xd6d4c4, D = 0x23241f, P = fxc(1, 0), Z = { base: C, fx: P }; b.body([[-2.25, 0.72, 1.12, 0.92, 0.95], [-2.12, 0.56, 1.22, 1.0, 0.94], [1.0, 0.56, 1.22, 1.0, 0.94], [1.95, 0.58, 1.14, 0.98, 0.9], [2.24, 0.68, 0.98, 0.88, 0.9]], 1, { ...Z, keel: 0.86 });
  b.body([[-2.12, 1.18, 1.7, 0.94, 0.9, 0.05], [-1.85, 1.18, 1.93, 0.95, 0.86, 0.05], [0.42, 1.18, 1.95, 0.95, 0.86, 0.05], [1.02, 1.18, 1.27, 0.92, 0.86, 0.05]], 0.97, { ...Z, col: (i, j) => (i === 2 && j >= 2 && j <= 4 ? [0x18242b, GL, 1.1] : null) });
  for (const s of [-1, 1]) { for (const [x, w] of lo ? [[-0.75, 2.0]] : [[-1.5, 0.62], [-0.72, 0.66], [0.1, 0.6]]) m.box(w, 0.4, 0.03, x, 1.56, s * 0.915, 0x141f26, { rx: -s * 0.17, fx: GL }); m.box(0.06, 0.15, 0.24, 2.2, 0.92, s * 0.66, 0xfff0c8, { fx: LP }); m.box(0.05, 0.12, 0.14, -2.24, 1.0, s * 0.78, 0xb01810, { fx: LP }); if (lo) continue;
    for (const x of [-1.12, -0.31, 0.46]) m.box(0.025, 0.62, 0.02, x, 0.92, s * 1.0, D, { fx: N0 }); m.box(2.3, 0.05, 0.2, -0.35, 0.5, s * 0.98, D, { fx: N0 }); m.box(0.12, 0.2, 0.14, 0.86, 1.42, s * 1.06, D, { fx: N0 }); for (const x of [-1.4, 1.4]) m.box(1.06, 0.06, 0.2, x, 0.98, s * 0.99, C, { fx: P, shade: 0.8 }); for (const x of [-1.25, -0.45]) m.box(0.16, 0.035, 0.03, x, 1.1, s * 1.005, D, { fx: N0 }); }
  wheels(m, [[-1.4, 0.44], [1.4, 0.44]], 1.0, lo, { w: 0.3, big: true }); m.box(0.16, 0.2, 1.75, 2.28, 0.62, 0, D, { fx: N0 }); if (lo) return m;
  m.box(0.05, 0.2, 0.8, 2.2, 0.9, 0, 0x101110, { fx: N0 }); for (let i = 0; i < 5; i++) m.box(0.06, 0.2, 0.04, 2.23, 0.9, -0.32 + i * 0.16, C, { fx: P, shade: 0.7 }); m.box(0.7, 0.03, 0.6, 1.55, 1.19, 0, D, { rz: -0.07, fx: N0 }); b.tube(0.02, 0.02, 0.5, 1.0, 1.0, 0, D, 4);
  m.cyl(0.42, 0.42, 0.22, -2.32, 1.2, 0.25, 0x151515, 14, { rz: PI2, fx: N0 }); m.cyl(0.2, 0.2, 0.24, -2.33, 1.2, 0.25, 0x4a4b42, 10, { rz: PI2, fx: N0 }); m.box(0.16, 0.42, 0.3, -2.3, 1.1, -0.55, C, { fx: P, shade: 0.75 }); m.cyl(0.01, 0.018, 1.7, -1.9, 2.6, -0.7, 0x161715, 4, { fx: N0 });
  m.cyl(0.4, 0.42, 0.08, -0.6, 1.98, 0, D, 14, { fx: N0 }); for (const s of [-1, 1]) m.box(0.6, 0.32, 0.03, -0.5, 2.16, s * 0.36, C, { fx: P, shade: 0.9 }); m.box(0.03, 0.34, 0.66, -0.18, 2.16, 0, C, { fx: P, shade: 0.95 }); b.tube(0.03, 0.022, -0.5, 0.75, 2.25, 0, 0x141513, 6); m.box(0.5, 0.13, 0.12, -0.55, 2.24, 0, 0x1c1d1a, { fx: N0 }); m.box(0.2, 0.16, 0.14, -0.5, 2.18, 0.16, 0x4a4c3a, { fx: N0 }); return m;
}
