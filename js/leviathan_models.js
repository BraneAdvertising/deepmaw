// Bodies of the predators and giants of the open sea (js/leviathan.js), built here from code: no files. Every body is 1 long (its snout at z = +0.5, its tail at z = -0.5) and
// is scaled to its real length by the mesh. What moves is done in the vertex shader (js/leviathan.js LVB) from the attribute aLv:
//   x  jaw: 1 the lower jaw (turns down about the hinge), negative the snout (lifts a little); y, z, w  a squid's arm: 0..1 along it, its angle round the head, 1 arm / 2 tentacle
// aFx.x is the glow (js/sealife.js). shape(name) -> { geo, hinge: [y, z], half: Float32Array (half widths along the body, for the dark shape seen on the water) }
import * as THREE from 'three';
import { LO } from './model_fx.js';
import { hash3, clamp, smoothstep, TAU, lerp } from './util.js';

const PI = Math.PI, hex = (h) => { const c = new THREE.Color(h); return [c.r, c.g, c.b]; }, mix = (a, b, k) => [a[0] + (b[0] - a[0]) * k, a[1] + (b[1] - a[1]) * k, a[2] + (b[2] - a[2]) * k];
const NS = LO ? 22 : 46, NR = LO ? 16 : 30;

class Body {
  constructor() { this.P = []; this.C = []; this.F = []; this.L = []; this.I = []; this.lv = [0, 0, 0, 0]; }
  v(x, y, z, c, g = 0, lv = this.lv) { this.P.push(x, y, z); this.C.push(c[0], c[1], c[2]); this.F.push(g, 0, 0, 0); this.L.push(lv[0], lv[1], lv[2], lv[3]); return this.P.length / 3 - 1; }
  /** closed tube: n rows of m points around, pt(i, j) -> [x, y, z, colour, glow, lv] */
  tube(n, m, pt, flip) {
    const b = this.P.length / 3; for (let i = 0; i < n; i++) for (let j = 0; j < m; j++) { const q = pt(i, j); this.v(q[0], q[1], q[2], q[3], q[4] || 0, q[5]); }
    for (let i = 0; i < n - 1; i++) for (let j = 0; j < m; j++) { const a = b + i * m + j, c = b + i * m + ((j + 1) % m), d = a + m, e = c + m; if (flip) this.I.push(a, d, c, c, d, e); else this.I.push(a, c, d, c, e, d); }
  }
  /** a lofted body: K rows [z, cy, half width, half height up, half height down, power (2 round, 4 boxy)] from the snout to the tail. col(z, a, x, y) (a: 0 the back, PI the belly).
   *  Returns surf(z, a, k): a point on the skin (k: pushed out by that factor) */
  loft(K, col, o = {}) {
    const n = o.ns || NS, m = o.nr || NR, z0 = K[0][0], z1 = K[K.length - 1][0], at = (z) => { let i = 0; while (i < K.length - 2 && z < K[i + 1][0]) i++; const a = K[Math.max(0, i - 1)], b = K[i], c = K[i + 1], d = K[Math.min(K.length - 1, i + 2)], t = clamp((b[0] - z) / (b[0] - c[0]), 0, 1), out = [z]; for (let q = 1; q < 6; q++) { const A = a[q] ?? 2, B = b[q] ?? 2, C = c[q] ?? 2, D = d[q] ?? 2, s0 = (C - A) * (b[0] - c[0]) / Math.max(1e-6, a[0] - c[0]), s1 = (D - B) * (b[0] - c[0]) / Math.max(1e-6, b[0] - d[0]), t2 = t * t, t3 = t2 * t; let v = (2 * t3 - 3 * t2 + 1) * B + (t3 - 2 * t2 + t) * s0 + (3 * t2 - 2 * t3) * C + (t3 - t2) * s1; if (q > 1) v = Math.max(v, 0.25 * Math.min(B, C)); out.push(v); } return out; };
    const surf = (z, a, k = 1) => { const s = at(z), e = 2 / s[5], sa = Math.sin(a), ca = Math.cos(a); return [s[2] * k * Math.sign(sa) * Math.pow(Math.abs(sa), e), s[1] + (ca > 0 ? s[3] : s[4]) * k * Math.sign(ca) * Math.pow(Math.abs(ca), e), z]; };
    this.tube(n, m, (i, j) => { const u = i / (n - 1), z = z0 + (z1 - z0) * (0.35 * u + 0.65 * (0.5 - 0.5 * Math.cos(PI * u))), a = (j / m) * TAU, p = surf(z, a), c = col(z, a, p[0], p[1]); return [p[0], p[1], z, c, o.glow ? o.glow(z, a) : 0, o.lv ? o.lv(z, a) : undefined]; }, true);
    return surf;
  }
  /** a fin with a thick, rounded leading edge. A, B: leading / trailing root; C, D: the same at the tip; th thickness at the root; sw: how far the edges sweep back along the chord */
  fin(A, B, C, D, th, col, o = {}) {
    const n = o.n || (LO ? 5 : 8), h = o.h || (LO ? 4 : 7), m = 2 * h, sw = o.sw || 0, u = [B[0] - A[0], B[1] - A[1], B[2] - A[2]], w = [C[0] - A[0], C[1] - A[1], C[2] - A[2]]; let N = [u[1] * w[2] - u[2] * w[1], u[2] * w[0] - u[0] * w[2], u[0] * w[1] - u[1] * w[0]]; const l = Math.hypot(...N) || 1; N = N.map((x) => x / l);
    const c0 = typeof col === 'function' ? col : () => col;
    this.tube(n + 1, m, (i, j) => { const s = Math.min(1, i / n), end = i === n ? 0.02 : 1, side = j < h ? 1 : -1, c = side > 0 ? j / h : 1 - (j - h) / h, bow = sw * s * s, q = []; const rag = o.rag ? o.rag * (c > 0.55 ? hash3(i, 3, 7) : 0) * s : 0; const cr = o.rag ? c : c - 0.3 * c * Math.sin(PI * Math.min(1, s * 1.05)) * (o.hollow ?? 1), cc = clamp(lerp(cr, 1, 0.8 * Math.pow(s, 5)) + bow - rag, -0.4, 1.6), tk = th * (1 - 0.82 * s) * Math.pow(Math.max(0, Math.sin(PI * Math.pow(c, 0.62))), 0.8) * 0.5 * end; for (let k = 0; k < 3; k++) q.push(lerp(lerp(A[k], B[k], cc), lerp(C[k], D[k], cc), s) + N[k] * tk * side); return [q[0], q[1], q[2], c0(s, c), 0, o.lv]; }, o.flip);
  }
  /** mirrored pair of fins */
  fins(A, B, C, D, th, col, o = {}) { this.fin(A, B, C, D, th, col, o); const M = (p) => [-p[0], p[1], p[2]]; this.fin(M(A), M(B), M(C), M(D), th, col, { ...o, flip: !o.flip }); }
  cone(p, d, r, c, lv, n = LO ? 3 : 5, flat = 1, g = 0) {   /* a tooth, a spine: base centre p, tip p + d */
    const L = Math.hypot(...d) || 1, D = d.map((x) => x / L), U0 = Math.abs(D[1]) < 0.9 ? [0, 1, 0] : [1, 0, 0]; let s = [D[1] * U0[2] - D[2] * U0[1], D[2] * U0[0] - D[0] * U0[2], D[0] * U0[1] - D[1] * U0[0]]; const sl = Math.hypot(...s) || 1; s = s.map((x) => x / sl); const t = [D[1] * s[2] - D[2] * s[1], D[2] * s[0] - D[0] * s[2], D[0] * s[1] - D[1] * s[0]];
    const b = this.P.length / 3; for (let j = 0; j < n; j++) { const a = (j / n) * TAU, x = Math.cos(a) * r, y = Math.sin(a) * r * flat; this.v(p[0] + s[0] * x + t[0] * y, p[1] + s[1] * x + t[1] * y, p[2] + s[2] * x + t[2] * y, mix(c, [c[0] * 0.6, c[1] * 0.5, c[2] * 0.4], 0.5), g, lv); }
    const e = this.v(p[0] + d[0], p[1] + d[1], p[2] + d[2], c, g, lv); for (let j = 0; j < n; j++) this.I.push(b + j, b + ((j + 1) % n), e, b + ((j + 1) % n), b + j, e);
  }
  ball(p, r, c, g = 0, o = {}) { const n = o.n || (LO ? 5 : 9), m = o.m || (LO ? 7 : 12), sx = o.sx || 1, sy = o.sy || 1, sz = o.sz || 1; this.tube(n, m, (i, j) => { const b = (i / (n - 1)) * PI, a = (j / m) * TAU, x = Math.sin(b) * Math.cos(a), y = Math.cos(b), z = Math.sin(b) * Math.sin(a); return [p[0] + x * r * sx, p[1] + y * r * sy, p[2] + z * r * sz, typeof c === 'function' ? c(x, y, z) : c, typeof g === 'function' ? g(x, y, z) : g, o.lv]; }, true); }
  /** the lower jaw: a U from the hinge zh to the tip zt, half width w, its flat top at y (the mouth's floor) and d deep; fl: the colours. Returns rim(t): a point of the tooth line, t -1..1 round the U */
  jaw(zh, zt, y, w, d, skin, flesh, o = {}) {
    const n = LO ? 9 : 16, m = LO ? 10 : 16, lv = [1, 0, 0, 0], pw = o.pw || 2.4, W = (u) => w * Math.pow(Math.max(0, 1 - Math.pow(u, pw)), 1 / pw) * (o.taper ? 1 - o.taper * u : 1), rise = o.rise || 0;
    this.tube(n, m, (i, j) => { const u = Math.min(0.9995, Math.pow(i / (n - 1), 0.8)), z = zh + (zt - zh) * u, a = (j / m) * TAU, sa = Math.sin(a), ca = Math.cos(a), wx = W(u) * Math.sign(sa) * Math.pow(Math.abs(sa), 0.8), top = ca > 0.05, dd = d * (1 - 0.55 * u * u), yy = y + rise * u * u + (top ? -0.18 * d * (1 - Math.abs(sa)) : 0.9 * dd * ca); const c = top ? mix(flesh, [flesh[0] * 0.35, flesh[1] * 0.3, flesh[2] * 0.3], 1 - u) : skin; return [wx, yy, z, c, top && o.glow ? o.glow * (1 - u) : 0, lv]; });
    return (t) => { const a = Math.abs(t), u = 1 - Math.pow(a, 1.7); return [Math.sign(t) * W(Math.min(0.995, u)) * 0.93, y + rise * u * u, zh + (zt - zh) * Math.min(0.985, u)]; };
  }
  build(o) {
    const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.Float32BufferAttribute(this.P, 3)); g.setAttribute('color', new THREE.Float32BufferAttribute(this.C, 3)); g.setAttribute('aFx', new THREE.Float32BufferAttribute(this.F, 4)); g.setAttribute('aLv', new THREE.Float32BufferAttribute(this.L, 4)); g.setIndex(this.I); g.computeVertexNormals(); g.computeBoundingSphere(); g.boundingSphere.radius *= 1.5;
    const N = 40, half = new Float32Array(N + 1); for (let i = 0; i < this.P.length; i += 3) { if (this.L[(i / 3) * 4 + 3] > 0) continue; const k = clamp(Math.round((0.5 - this.P[i + 2]) * N), 0, N), x = Math.abs(this.P[i]); for (let q = -1; q <= 1; q++) { const j = k + q; if (j >= 0 && j <= N) half[j] = Math.max(half[j], x * (q ? 0.7 : 1)); } }
    if (o.arms) for (let k = 0; k <= N; k++) { const z = 0.5 - k / N; if (z > -0.05) half[k] = Math.max(half[k], 0.02 + 0.035 * (0.5 - z)); }
    for (let k = 1; k < N; k++) if (half[k] === 0) half[k] = half[k - 1]; return { geo: g, hinge: o.hinge || [0, 0], half, tris: this.I.length / 3 };
  }
}
/** two rows of teeth round a jaw line */
function teeth(b, rim, n, h, r, c, lv, up, o = {}) {
  for (let row = 0; row < (LO ? 1 : o.rows || 2); row++) for (let i = 0; i < n; i++) {
    const t = -1 + ((i + 0.5 + row * 0.5) / n) * 2, p = rim(t * (o.span || 0.97)), k = 1 - 0.09 * row, big = (o.big ? 0.55 + 0.45 * Math.pow(1 - Math.abs(t), 0.7) : 1) * (0.8 + 0.35 * hash3(i, row, 5)), hh = h * big * (row ? 0.8 : 1); if (o.gap && hash3(i, row, 9) < o.gap) continue;
    b.cone([p[0] * k, p[1] - (up ? 0.1 : -0.1) * hh, p[2] - 0.004 * row], [p[0] * (o.lean || 0) * hh * 20 * -0.15, (up ? 1 : -1) * hh, (o.hook ?? -0.12) * hh], r * big, c, lv, undefined, o.flat || 0.5);
  }
}

const MAW = hex(0x7a1f26), TOOTH = hex(0xf6f1e2), BLACK = hex(0x050608);
const noiseEdge = (z, a) => 0.35 * Math.sin(z * 31 + 1.3) + 0.25 * Math.sin(z * 67 + a) + 0.15 * Math.sin(z * 140);

/** the sharks: one body plan, three characters. o: back, belly, girth, snout (bluntness), stripes, fin sizes, scar (dorsal torn) */
function shark(o) {
  const b = new Body(), G = o.girth, back = hex(o.back), belly = hex(o.belly), fin = hex(o.fin), hz = 0.335, tz = 0.435, my = -0.036 * G, sn = o.snout;
  const col = (z, a, x, y) => { const e = (1 - Math.cos(a)) / 2, edge = 0.53 + 0.05 * noiseEdge(z, a); let c = mix(back, belly, smoothstep(edge - 0.05, edge + 0.05, e)); if (o.stripes && e < 0.62) { const s = Math.sin(z * 62 + 2.2 * Math.sin(a * 2 + z * 9)) > 0.25 ? 1 : 0; c = mix(c, hex(o.stripes), 0.6 * s * smoothstep(0.62, 0.3, e) * smoothstep(-0.5, -0.1, z)); } if (e < 0.2) c = mix(c, [c[0] * 0.75, c[1] * 0.75, c[2] * 0.78], 1 - e * 5); if (z > hz - 0.01 && z < tz && Math.cos(a) < -0.45) c = mix(MAW, [0.05, 0.01, 0.015], 0.55); return c; };
  const surf = b.loft([[0.5, 0.004, 0.006 * sn, 0.006, 0.006], [0.485, 0.003, 0.026 * sn, 0.022 * sn, 0.018], [0.45, 0.002, 0.046 * sn * G, 0.042 * G, 0.032 * G], [0.4, 0, 0.066 * G, 0.06 * G, 0.043 * G, 2.2], [0.33, 0, 0.083 * G, 0.078 * G, 0.066 * G, 2.3], [0.24, 0, 0.096 * G, 0.093 * G, 0.09 * G, 2.3], [0.12, 0, 0.104 * G, 0.106 * G, 0.104 * G], [-0.02, 0, 0.098 * G, 0.1 * G, 0.1 * G], [-0.16, 0.002, 0.074 * G, 0.076 * G, 0.076 * G], [-0.28, 0.006, 0.045 * G, 0.047 * G, 0.046 * G], [-0.37, 0.01, 0.025, 0.021, 0.02], [-0.42, 0.013, 0.012, 0.018, 0.016], [-0.45, 0.016, 0.003, 0.012, 0.01]], col, { lv: (z) => [-smoothstep(hz, hz + 0.09, z), 0, 0, 0] });
  const rim = b.jaw(hz, tz - 0.008, my, 0.061 * G, 0.03 * G, belly, MAW), nT = LO ? 12 : 22, h = o.tooth;
  teeth(b, rim, nT, h, h * 0.36, TOOTH, [1, 0, 0, 0], true, { big: 1, gap: 0.05 });
  teeth(b, (t) => { const p = rim(t); return [p[0] * 1.05, p[1] - 0.004, p[2] + 0.006]; }, nT + 1, h * 1.15, h * 0.46, TOOTH, [-0.55, 0, 0, 0], false, { big: 1, gap: 0.04 });
  for (const s of [1, -1]) { const a = 1.25 * s, p = surf(0.425, a, 0.99); b.ball(p, 0.0082 * (o.eye || 1), (x) => (x * s > 0.86 ? hex(0x9aa4a8) : BLACK), 0, { lv: [-0.6, 0, 0, 0] }); b.cone(surf(0.468, 1.9 * s, 0.97), [0.003 * s, -0.004, 0.004], 0.0035, BLACK, [-1, 0, 0, 0]); }
  if (!LO) for (let i = 0; i < 5; i++) for (const s of [1, -1]) { const z = 0.275 - i * 0.017, n = 7, P0 = []; for (let j = 0; j <= n; j++) P0.push([surf(z, s * lerp(1.0, 2.15, j / n), 1.006), surf(z - 0.0055 * Math.sin(PI * j / n) - 0.0006, s * lerp(1.0, 2.15, j / n), 1.006)]); for (let j = 0; j < n; j++) { const q = [P0[j][0], P0[j][1], P0[j + 1][0], P0[j + 1][1]].map((p) => b.v(p[0], p[1], p[2], mix(back, BLACK, 0.8))); b.I.push(q[0], q[1], q[2], q[1], q[3], q[2], q[0], q[2], q[1], q[1], q[2], q[3]); } }
  const D = o.dorsal, top = 0.1 * G, fc = (s, c) => mix(fin, [fin[0] * 0.55, fin[1] * 0.55, fin[2] * 0.6], s * 0.7 + (c > 0.8 ? 0.3 : 0));
  b.fin([0, top - 0.015, 0.13], [0, top - 0.03, -0.035], [0, top + 0.125 * D, -0.015], [0, top + 0.118 * D, -0.045], 0.02, fc, { sw: 0.3, rag: o.torn ? 0.55 : 0 });
  b.fins([0.075 * G, -0.045 * G, 0.215], [0.07 * G, -0.055 * G, 0.1], [0.235, -0.1, 0.045], [0.228, -0.1, 0.012], 0.02, (s, c) => mix(fin, belly, 0.25 * (1 - s)), { sw: 0.35 });
  b.fin([0, 0.045 * G + 0.014, -0.25], [0, 0.03 * G + 0.012, -0.3], [0, 0.078 * G, -0.292], [0, 0.074 * G, -0.306], 0.008, fc, { n: 4, h: 4 }); b.fin([0, -0.04 * G, -0.255], [0, -0.03 * G, -0.3], [0, -0.076 * G, -0.3], [0, -0.072 * G, -0.312], 0.008, fc, { n: 4, h: 4 });
  b.fins([0.03 * G, -0.075 * G, -0.13], [0.025 * G, -0.066 * G, -0.19], [0.066 * G, -0.11 * G, -0.19], [0.06 * G, -0.106 * G, -0.21], 0.009, fc, { n: 4, h: 4 });
  const T = o.tail; b.fin([0, 0.012, -0.385], [0, 0.0, -0.45], [0, 0.155 * T, -0.505], [0, 0.145 * T, -0.52], 0.02, fc, { sw: 0.35 }); b.fin([0, 0.014, -0.385], [0, 0.02, -0.45], [0, -0.115 * T * (o.even || 0.8), -0.485], [0, -0.105 * T * (o.even || 0.8), -0.497], 0.018, fc, { sw: 0.35 });
  if (!LO) b.fins([0.012, 0.012, -0.3], [0.01, 0.014, -0.43], [0.032, 0.012, -0.36], [0.03, 0.014, -0.41], 0.006, back, { n: 3, h: 4 });   /* keels */
  return b.build({ hinge: [my + 0.004, hz] });
}

/** the old bull: a sperm whale gone pale and rough with age, with broken harpoons in its back and its jaw a little crooked */
function whale() {
  const b = new Body(), skin = hex(0x5c5f66), pale = hex(0xaaaaa6), hz = 0.17, tz = 0.415, my = -0.083;
  const col = (z, a, x, y) => { const e = (1 - Math.cos(a)) / 2; let c = mix(skin, [skin[0] * 0.75, skin[1] * 0.75, skin[2] * 0.8], 1 - e); const p = Math.sin(z * 23 + 3 * Math.sin(a * 2)) * Math.sin(a * 3 + z * 9); if (z > 0.3) c = mix(c, pale, 0.5 * smoothstep(0.25, 0.9, p * smoothstep(0.499, 0.47, z) + (z - 0.3) * 2.2)); if (e > 0.75) c = mix(c, pale, 0.35 * smoothstep(0.75, 0.95, e) * (0.5 + 0.5 * p)); if (z > hz && z < tz + 0.01 && Math.cos(a) < -0.85) c = mix(pale, MAW, 0.55); return c; };
  const surf = b.loft([[0.5, 0.01, 0.012, 0.02, 0.02, 3], [0.494, 0.01, 0.05, 0.062, 0.05, 3.4], [0.47, 0.01, 0.068, 0.088, 0.075, 3.6], [0.38, 0.01, 0.078, 0.102, 0.088, 3.4], [0.26, 0.007, 0.088, 0.106, 0.093, 3], [0.14, 0.002, 0.096, 0.104, 0.1, 2.5], [0, 0, 0.098, 0.1, 0.1, 2.1], [-0.14, 0, 0.082, 0.086, 0.085], [-0.27, 0.002, 0.052, 0.06, 0.055], [-0.37, 0.003, 0.029, 0.04, 0.035], [-0.44, 0.003, 0.016, 0.022, 0.018], [-0.47, 0.003, 0.006, 0.006, 0.006]], col, { nr: LO ? 16 : 34 });
  const rim = b.jaw(hz, tz, my, 0.027, 0.03, pale, hex(0xb08a88), { pw: 3.2, taper: 0.5 }); teeth(b, rim, LO ? 14 : 30, 0.019, 0.0062, hex(0xe8dcc0), [1, 0, 0, 0], true, { rows: 1, span: 0.98, flat: 0.9, hook: -0.25 });
  for (const s of [1, -1]) { const p = surf(0.2, 1.95 * s, 0.985); b.ball(p, 0.0066, (x) => (x * s > 0.8 ? hex(0x6a4a30) : BLACK)); b.ball(surf(0.2, 1.88 * s, 0.965), 0.012, skin, 0, { sy: 0.55, sz: 1.5 }); }
  b.ball([0.02, 0.1, 0.475], 0.012, mix(skin, BLACK, 0.6), 0, { sy: 0.4, sz: 1.5, sx: 0.7 });   /* the blowhole: one, left of the middle */
  const fc = (s, c) => mix(skin, [skin[0] * 0.55, skin[1] * 0.55, skin[2] * 0.6], s);
  b.fins([0.085, -0.045, 0.14], [0.08, -0.05, 0.06], [0.165, -0.095, 0.055], [0.155, -0.095, 0.025], 0.022, fc, { sw: 0.2 });
  b.fin([0, 0.075, -0.14], [0, 0.06, -0.23], [0, 0.108, -0.185], [0, 0.1, -0.215], 0.035, fc, { sw: 0.15 }); for (let i = 0; i < 5; i++) b.ball([0, 0.052 - i * 0.0068, -0.25 - i * 0.03], 0.013 - i * 0.0014, fc(0.3, 0), 0, { sx: 0.6, sz: 1.3, sy: 0.9 });   /* the hump and the knuckles behind it */
  b.fins([0.0, 0.003, -0.41], [0.0, 0.003, -0.475], [0.15, 0.006, -0.478], [0.14, 0.006, -0.5], 0.02, fc, { sw: 0.4, rag: 0.12 });
  // broken harpoons, a stump of line, barnacles
  const wood = hex(0x6a4c30), iron = hex(0x3a3634); for (const [z, a, l, dz] of [[0.09, 0.35, 0.05, -0.02], [-0.03, -0.55, 0.034, 0.012], [0.05, 0.75, 0.042, -0.03], [-0.1, 0.2, 0.028, -0.014]]) { const p = surf(z, a, 0.96), d = [Math.sin(a) * l, Math.cos(a) * l, dz]; b.cone(p, d.map((q) => q * 1.02), 0.0032, iron); b.tube(2, 6, (i, j) => { const k = 0.3 + 0.7 * i, t = (j / 6) * TAU; return [p[0] + d[0] * k + Math.cos(t) * 0.0026, p[1] + d[1] * k, p[2] + d[2] * k + Math.sin(t) * 0.0026, wood]; }); }
  for (let i = 0; i < (LO ? 14 : 70); i++) { const cl = i % 4, z = [0.44, 0.15, 0.3, -0.05][cl] + 0.09 * (hash3(i, 1, 2) - 0.5), a = [0.6, 2.3, -1.3, -2.4][cl] + 0.7 * (hash3(i, 5, 6) - 0.5), p = surf(z, a, 1); b.cone(p, [Math.sin(a) * 0.0045, Math.cos(a) * 0.0045, 0], 0.0028 + 0.002 * hash3(i, 2, 1), hex(0xc8c2b0)); }
  return b.build({ hinge: [my + 0.01, hz] });
}

/** the colossal squid: a barrel of a mantle, eyes like cart wheels, eight arms and two long tentacles with hooked clubs */
function squid() {
  const b = new Body(), red = hex(0xa03426), dark = hex(0x5a1418), pale = hex(0xd89a88);
  const col = (z, a, x, y) => { const s = 0.5 + 0.5 * Math.sin(z * 90 + 4 * Math.sin(a * 3)) * Math.sin(a * 7 + z * 40), e = (1 - Math.cos(a)) / 2; return mix(mix(red, dark, 0.55 * s + 0.25 * (1 - e)), pale, 0.45 * smoothstep(0.7, 1, e)); };
  b.loft([[-0.03, 0, 0.036, 0.034, 0.034], [-0.06, 0, 0.046, 0.042, 0.042], [-0.1, 0, 0.05, 0.043, 0.043], [-0.118, 0, 0.044, 0.04, 0.04]], col, { ns: LO ? 8 : 14 });
  b.loft([[-0.112, 0, 0.052, 0.05, 0.05], [-0.108, 0, 0.066, 0.063, 0.063], [-0.13, 0, 0.074, 0.07, 0.07], [-0.2, 0, 0.081, 0.078, 0.078], [-0.3, 0, 0.074, 0.072, 0.072], [-0.4, 0, 0.05, 0.05, 0.05], [-0.47, 0, 0.022, 0.022, 0.022], [-0.5, 0, 0.004, 0.004, 0.004]].sort((p, q) => q[0] - p[0]), col);
  const fc = (s, c) => mix(red, dark, 0.3 + 0.5 * s); b.fins([0.05, 0.01, -0.27], [0.01, 0.01, -0.495], [0.21, 0.018, -0.37], [0.195, 0.018, -0.44], 0.018, fc, { sw: 0.1 });
  for (const s of [1, -1]) { b.ball([0.04 * s, 0.006, -0.075], 0.026, (x, y, z) => { const r = Math.hypot(y, z); return x * s < 0.2 ? dark : r < 0.36 ? BLACK : r < 0.44 ? hex(0xffe8a0) : r < 0.78 ? hex(0xc89a3a) : hex(0xe8e0d0); }, (x, y, z) => { const r = Math.hypot(y, z); return x * s > 0.2 && r > 0.36 && r < 0.8 ? 0.35 : 0; }, { n: LO ? 8 : 16, m: LO ? 10 : 20 }); }
  b.cone([0, 0.006, -0.03], [0, 0.004, 0.03], 0.012, BLACK, undefined, 6); b.cone([0, -0.008, -0.03], [0, 0.012, 0.024], 0.011, BLACK, undefined, 6);
  const nS = LO ? 12 : 22, nA = LO ? 5 : 8;
  for (let k = 0; k < 10; k++) {
    const tent = k >= 8, a = tent ? (k === 8 ? 0.25 : PI - 0.25) : ((k + 0.5) / 8) * TAU, len = tent ? 0.53 : 0.4 + 0.035 * Math.cos(k * 2.3), r0 = tent ? 0.0068 : 0.0135, R0 = tent ? 0.016 : 0.027, dx = Math.cos(a), dy = Math.sin(a);
    const rad = (s) => (tent ? r0 * (1 - 0.35 * s) * (s > 0.84 ? 1 + 2.1 * Math.sin(PI * clamp((s - 0.84) / 0.16, 0, 1)) : 1) : r0 * Math.pow(1 - s * 0.97, 0.85)), pt = (s, q, k2 = 1) => { const r = rad(s) * k2, c = Math.cos(q), t = Math.sin(q); return [dx * (R0 + r * c) - dy * r * t, dy * (R0 + r * c) + dx * r * t, -0.035 + len * s]; };
    b.tube(nS, nA, (i, j) => { const s = i / (nS - 1), q = (j / nA) * TAU, p = pt(s, q), inn = Math.cos(q) < -0.4; return [p[0], p[1], p[2], inn ? mix(pale, dark, 0.25 + 0.25 * Math.sin(s * 120)) : mix(red, dark, 0.25 + 0.5 * s + 0.2 * Math.sin(s * 60 + k)), 0, [0, s, a, tent ? 2 : 1]]; }, true);
    const n = LO ? 5 : tent ? 12 : 16; for (let i = 0; i < n; i++) { const s = tent ? 0.86 + 0.13 * (i / n) : 0.06 + 0.82 * (i / n), lv = [0, s, a, tent ? 2 : 1], side = i % 2 ? 0.45 : -0.45, p = pt(s, PI + side, 0.98), r = rad(s) * (tent ? 0.35 : 0.36); if (tent || i % 3 === 2) b.cone(p, [-dx * r * 2.4, -dy * r * 2.4, -r * 1.2], r * 0.55, hex(0xe8e0c8), lv, 4); else b.ball(p, r, (x, y, z) => (x * dx + y * dy < -0.55 ? BLACK : hex(0xf0d8c8)), 0, { n: 4, m: 6, lv }); }
  }
  return b.build({ hinge: [0, 0], arms: true });
}

/** the NIGHTGAPE: our own animal of the midnight zone. An armoured eel with a head that is mostly jaw: needle teeth too long to close over, bone brows, milky eyes, a ragged sail
 *  of spines, and two rows of cold lights along the flanks that go out before it strikes */
function gape() {
  const b = new Body(), hide = hex(0x24262f), plate = hex(0x4c515e), under = hex(0x4a2a34), hz = 0.29, tz = 0.5, my = -0.03;
  const col = (z, a, x, y) => { const e = (1 - Math.cos(a)) / 2, ring = Math.abs(((z * 36) % 1 + 1) % 1 - 0.5) * 2; let c = mix(hide, plate, e < 0.55 && z < 0.28 ? 0.75 * smoothstep(0.15, 0.6, ring) : 0.25 * smoothstep(0.2, 0.9, ring)); if (e > 0.6) c = mix(c, under, smoothstep(0.6, 0.9, e) * 0.8); if (z > hz && Math.cos(a) < -0.3) c = mix(MAW, hex(0x3a0a18), 0.2); return c; };
  const surf = b.loft([[0.492, 0.012, 0.01, 0.008, 0.01], [0.478, 0.012, 0.032, 0.02, 0.022, 2.4], [0.43, 0.01, 0.05, 0.036, 0.028, 2.6], [0.37, 0.008, 0.06, 0.052, 0.032, 2.6], [0.3, 0.004, 0.062, 0.062, 0.052, 2.4], [0.23, 0, 0.055, 0.06, 0.06], [0.12, 0, 0.045, 0.053, 0.052], [-0.03, 0, 0.038, 0.047, 0.045], [-0.2, 0, 0.027, 0.036, 0.034], [-0.35, 0, 0.015, 0.024, 0.022], [-0.46, 0, 0.006, 0.013, 0.012], [-0.5, 0, 0.0015, 0.004, 0.004]], col, { ns: LO ? 30 : 64, lv: (z) => [-0.8 * smoothstep(hz, hz + 0.1, z), 0, 0, 0] });
  const rim = b.jaw(hz, tz + 0.012, my, 0.056, 0.036, mix(hide, plate, 0.4), hex(0xa83a5a), { pw: 2.2, rise: 0.012, glow: 0.7 });
  teeth(b, rim, LO ? 12 : 22, 0.056, 0.0054, hex(0xd8e8e4), [1, 0, 0, 0], true, { big: 1, rows: 2, hook: -0.32, flat: 0.9, gap: 0.12 }); teeth(b, (t) => { const p = rim(t); return [p[0] * 0.95, 0.0, p[2] - 0.014]; }, LO ? 11 : 20, 0.05, 0.005, hex(0xd8e8e4), [-0.8, 0, 0, 0], false, { big: 1, rows: 2, hook: -0.3, flat: 0.9, gap: 0.15 });
  for (const s of [1, -1]) {
    b.ball(surf(0.385, 0.95 * s, 0.97), 0.0125, (x, y, z) => (Math.hypot(x - s * 0.75, y - 0.5) < 0.34 ? hex(0x20303a) : hex(0xc8dcd8)), (x) => (x * s > 0.1 ? 0.32 : 0), { lv: [-0.6, 0, 0, 0] });
    for (let i = 0; i < 4; i++) { const p = surf(0.43 - i * 0.033, (0.72 - 0.03 * i) * s, 0.98); b.cone(p, [0.012 * s, 0.026 + 0.006 * i, -0.03 - 0.006 * i], 0.0075, mix(plate, [0.5, 0.5, 0.48], 0.3), [-0.6, 0, 0, 0], LO ? 4 : 6); }   /* the brow: horns that sweep back */
    const nL = LO ? 16 : 34; for (let i = 0; i < nL; i++) { const z = 0.24 - i * (0.68 / nL), k = 1 - i / nL; for (const [a, g] of [[1.32, 1.6], [1.95, 1.1]]) { if (a > 1.5 && i % 2) continue; const c = hex(a > 1.5 ? 0x8a6aff : 0x48f0d8); b.ball(surf(z, a * s, 0.99), 0.0026 + 0.0034 * k, c, g, { n: 4, m: 6, sz: 1.6 }); } }
    b.fins([0.05 * 1, -0.02, 0.2], [0.045, -0.025, 0.15], [0.15, -0.075, 0.09], [0.14, -0.075, 0.05], 0.012, (q, c) => mix(plate, hide, q), { sw: 0.3, rag: 0.7 }); if (s > 0) b.fins([0.034, -0.03, -0.02], [0.03, -0.03, -0.06], [0.095, -0.075, -0.1], [0.09, -0.075, -0.13], 0.009, (q) => mix(plate, hide, q), { sw: 0.3, rag: 0.7 }); else break;
  }
  const nP = LO ? 12 : 26; for (let i = 0; i < nP; i++) { const z = 0.27 - i * (0.7 / nP), p = surf(z, 0, 0.97), h = 0.055 * Math.sin(PI * clamp(0.12 + i / nP, 0, 1)) * (0.75 + 0.5 * hash3(i, 2, 8)) + 0.012; b.cone(p, [0, h, -0.6 * h], 0.0045, mix(plate, [0.55, 0.55, 0.5], 0.35), undefined, LO ? 3 : 5); if (i < nP - 1) { const z2 = 0.27 - (i + 1) * (0.7 / nP), p2 = surf(z2, 0, 0.97); const q = [b.v(0, p[1], p[2], hide), b.v(0, p[1] + h * 0.8, p[2] - 0.5 * h, under), b.v(0, p2[1], p2[2], hide), b.v(0, p2[1] + h * 0.42, p2[2] - 0.2 * h, under)]; b.I.push(q[0], q[2], q[1], q[1], q[2], q[3], q[0], q[1], q[2], q[1], q[3], q[2]); } }
  b.fin([0, 0.02, -0.33], [0, 0.0, -0.5], [0, 0.066, -0.44], [0, 0.05, -0.52], 0.006, (s) => mix(hide, under, s), { rag: 0.6 }); b.fin([0, -0.02, -0.33], [0, 0.0, -0.5], [0, -0.06, -0.44], [0, -0.046, -0.52], 0.006, (s) => mix(hide, under, s), { rag: 0.6 });
  return b.build({ hinge: [my + 0.004, hz] });
}

const MAKE = {
  bull: () => shark({ girth: 1.1, snout: 1.35, back: 0x6e7680, belly: 0xe8e6de, fin: 0x5a626c, dorsal: 0.95, tail: 1, tooth: 0.015, eye: 0.7 }),
  tiger: () => shark({ girth: 0.98, snout: 1.55, back: 0x6a7468, belly: 0xe6e4d2, fin: 0x545e56, stripes: 0x2a3230, dorsal: 0.85, tail: 1.15, even: 0.6, tooth: 0.014, eye: 1 }),
  white: () => shark({ girth: 1.1, snout: 0.9, back: 0x4c5660, belly: 0xf2f0ea, fin: 0x444d56, dorsal: 1.0, tail: 1.05, even: 1.05, tooth: 0.019, eye: 1 }),
  mega: () => shark({ girth: 1.24, snout: 1.3, back: 0x3a424c, belly: 0xc8c4b8, fin: 0x30363e, dorsal: 1.0, tail: 1.1, even: 1.05, tooth: 0.022, eye: 0.62, torn: true }),
  whale, squid, gape,
};
const CACHE = {};
export function shape(k) { return CACHE[k] || (CACHE[k] = MAKE[k]()); }
/** the bodies are shared between worlds; a lost WebGL context only needs their arrays, which stay */
export const SHAPES = Object.keys(MAKE);
