import { UNITS, fmtImpLen } from './units.js';   /* the Units setting: fmtSize in Imperial */
// ---------- small math + RNG + noise helpers ----------
export const TAU = Math.PI * 2;
export const clamp = (v, a, b) => (v < a ? a : v > b ? b : v);
export const lerp = (a, b, t) => a + (b - a) * t;
export const inv = (a, b, v) => clamp((v - a) / (b - a), 0, 1);
export const smoothstep = (a, b, x) => { const t = clamp((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); };
export const damp = (a, b, lambda, dt) => lerp(a, b, 1 - Math.exp(-lambda * dt));
export function angDiff(a, b) { let d = (b - a) % TAU; if (d > Math.PI) d -= TAU; if (d < -Math.PI) d += TAU; return d; }
export function dampAngle(a, b, lambda, dt) { return a + angDiff(a, b) * (1 - Math.exp(-lambda * dt)); }

export function mulberry32(a) {
  return function () {
    a |= 0; a = (a + 0x6D2B79F5) | 0;
    let t = Math.imul(a ^ (a >>> 15), 1 | a);
    t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t;
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
  };
}
export class RNG {
  constructor(seed) { this.seed = seed >>> 0; this.f = mulberry32(this.seed); }
  next() { return this.f(); }
  range(a, b) { return a + (b - a) * this.f(); }
  int(a, b) { return Math.floor(a + (b - a + 1) * this.f()); }
  pick(arr) { return arr[Math.floor(this.f() * arr.length)]; }
  chance(p) { return this.f() < p; }
  sign() { return this.f() < 0.5 ? -1 : 1; }
  gauss() { return (this.f() + this.f() + this.f() + this.f() - 2) * 0.8; }
  shuffle(a) { for (let i = a.length - 1; i > 0; i--) { const j = Math.floor(this.f() * (i + 1)); [a[i], a[j]] = [a[j], a[i]]; } return a; }
}
export function hash3(a, b, c) {
  let h = Math.imul(a | 0, 374761393) ^ Math.imul(b | 0, 668265263) ^ Math.imul(c | 0, 2147483647);
  h = Math.imul(h ^ (h >>> 13), 1274126177); h ^= h >>> 16;
  return (h >>> 0) / 4294967296;
}

function grad(h, x, y) {
  switch (h & 7) {
    case 0: return x + y; case 1: return -x + y; case 2: return x - y; case 3: return -x - y;
    case 4: return x; case 5: return -x; case 6: return y; default: return -y;
  }
}
export class Noise {
  constructor(seed = 1) {
    const r = mulberry32(seed); const p = new Uint8Array(256);
    for (let i = 0; i < 256; i++) p[i] = i;
    for (let i = 255; i > 0; i--) { const j = (r() * (i + 1)) | 0; const t = p[i]; p[i] = p[j]; p[j] = t; }
    this.p = new Uint8Array(512); for (let i = 0; i < 512; i++) this.p[i] = p[i & 255];
  }
  n2(x, y) {
    const X = Math.floor(x), Y = Math.floor(y); const xf = x - X, yf = y - Y; const xi = X & 255, yi = Y & 255; const p = this.p;
    const u = xf * xf * xf * (xf * (xf * 6 - 15) + 10), v = yf * yf * yf * (yf * (yf * 6 - 15) + 10);
    const aa = p[p[xi] + yi], ab = p[p[xi] + yi + 1], ba = p[p[xi + 1] + yi], bb = p[p[xi + 1] + yi + 1];
    return lerp(lerp(grad(aa, xf, yf), grad(ba, xf - 1, yf), u), lerp(grad(ab, xf, yf - 1), grad(bb, xf - 1, yf - 1), u), v);
  }
  fbm(x, y, o = 4, l = 2, g = 0.5) {
    let a = 1, f = 1, s = 0, n = 0;
    for (let i = 0; i < o; i++) { s += a * this.n2(x * f, y * f); n += a; a *= g; f *= l; }
    return s / n;
  }
}

// mass <-> radius. Mass is "volume units": a sphere of radius R has mass (4/3)pi R^3
export const massToR = (m) => Math.cbrt((3 * m) / (4 * Math.PI));
export const rToMass = (r) => (4 / 3) * Math.PI * r * r * r;

export function fmtTime(s) {
  s = Math.max(0, Math.ceil(s)); const m = Math.floor(s / 60), r = s % 60;
  return m + ':' + (r < 10 ? '0' : '') + r;
}
// ---- SCALE ---- tier games show displayed (logical) sizes: scale.js sets SIZE.h (local radius -> metres) and SIZE.fmt while tier>0; tier 0 output is unchanged
export const SIZE = { h: null, fmt: null, cmp: null, mult: null };   // h(R) displayed height in m, fmt(m) text, cmp(m) comparison line above 800 m, mult(x) big multiple text
export function fmtSize(r) {
  if (SIZE.h) return SIZE.fmt(SIZE.h(r));
  const h = r * 2.3; if (UNITS.imperial) return fmtImpLen(h);   /* js/units.js */
  if (h < 0.01) return Math.max(1, Math.round(h * 1000)) + ' mm';
  if (h < 1) return Math.round(h * 100) + ' cm';
  if (h < 10) return h.toFixed(1) + ' m';
  if (h < 1000) return Math.round(h) + ' m';
  return (h / 1000).toFixed(2) + ' km';
}
export function fmtNum(n) {
  n = Math.round(n);
  if (n >= 1e6) return (n / 1e6).toFixed(2) + 'M';
  if (n >= 1e4) return (n / 1e3).toFixed(1) + 'K';
  return String(n);
}

// ---- SMALL START ---- similarity scale for creatures smaller than the reference monster (R 1.1 = the old start size).
// skR(R) is 1 for R >= REF_R and R/REF_R below it; every absolute-metre constant that was tuned for a 1.1 monster (camera arm, reach, step height, near plane, flee radii...)
// is multiplied by it so a 10 cm hatchling plays like a scaled-down version of the same game instead of a speck inside metre-sized constants.
export const REF_R = 1.1;
export const skR = (R) => (R >= REF_R ? 1 : R <= 0 ? 0 : R / REF_R);
// ---- ONE WORLD ---- the worlds after the city are the same world in smaller numbers: UNIT.u is the length of one city metre in the live world's units (1 in the city,
// 1.4 / 120 after the first growth, ...). Everything that must look and feel the same on both sides of a re-base (camera arm, fog, shadow range, speed, weight) is
// written in city metres and multiplied by it. skU(R) is skR for such constants; metres(R) is a monster's size in city metres.
export const UNIT = { u: 1 };
export const skU = (R) => UNIT.u * skR(R / UNIT.u);
export const metres = (R) => R / UNIT.u;

