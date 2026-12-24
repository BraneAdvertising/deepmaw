// DEEPMAW sea life: the procedural models of the sea's creatures (edible entity kinds, category 'life') and of its scenery (corals, kelp, sponges, vents, bones),
// all built at their REAL size in metres with the kinds.js Model builder. js/sealife.js places them by depth zone from the sea floor and animates them.
// Every vertex carries aFx = (glow, amp, freq, mode): glow = self-lit strength of its colour (deep-sea light organs, lures), and one animation in the vertex shader
// (js/sealife.js SL_VERT): mode >= 0 a swimming wave along the body (mode = wave number, sideways), FLAP an up-down beat (rays, turtles, flukes), PULSE a radial
// pulse (jellyfish bells), SWAY a slow sway that grows with height (kelp, sea grass, sea fans, tentacles). amp is in model metres.
import * as THREE from 'three';
import { Model, def, KINDS } from './kinds.js';
import { LO } from './model_fx.js';
import { RNG } from './util.js';

export const FLAP = -1, PULSE = -2, SWAY = -3;
const SEG = LO ? 6 : 9, SEG2 = LO ? 5 : 7, Z0 = [0, 0, 0, 0], PI = Math.PI, H = PI / 2;
const _c = new THREE.Color();
const nv = (m) => m.p.length / 3;
const G = (k) => [k, 0, 0, 0];
const sm = (a, b, x) => { const t = Math.min(1, Math.max(0, (x - a) / (b - a))); return t * t * (3 - 2 * t); };
/** set the animation (amp, freq, mode) of the vertices added since i0 (the glow stays): f(x, y, z) -> [amp, freq, mode] or null */
function anim(m, i0, f) { for (let i = i0, n = nv(m); i < n; i++) { const r = f(m.p[i * 3], m.p[i * 3 + 1], m.p[i * 3 + 2]); if (!r) continue; m.f[i * 4 + 1] = r[0]; m.f[i * 4 + 2] = r[1]; m.f[i * 4 + 3] = r[2]; } }
/** repaint the vertices added since i0: f(x, y, z) -> hex colour, or null to keep */
function paint(m, i0, f) { for (let i = i0, n = nv(m); i < n; i++) { const h = f(m.p[i * 3], m.p[i * 3 + 1], m.p[i * 3 + 2]); if (h === null || h === undefined) continue; _c.set(h); m.c[i * 3] = _c.r; m.c[i * 3 + 1] = _c.g; m.c[i * 3 + 2] = _c.b; } }
/** push the vertices added since i0 about: f(x, y, z) -> [x, y, z], then smooth normals (vertices at one place share one) */
function rough(m, i0, f) {
  const n = nv(m), at = new Map(), key = (i) => Math.round(m.p[i * 3] * 5e3) + ',' + Math.round(m.p[i * 3 + 1] * 5e3) + ',' + Math.round(m.p[i * 3 + 2] * 5e3);
  for (let i = i0; i < n; i++) { const q = f(m.p[i * 3], m.p[i * 3 + 1], m.p[i * 3 + 2]); m.p[i * 3] = q[0]; m.p[i * 3 + 1] = q[1]; m.p[i * 3 + 2] = q[2]; }
  for (let i = i0; i < n; i += 3) { const a = i * 3, ux = m.p[a + 3] - m.p[a], uy = m.p[a + 4] - m.p[a + 1], uz = m.p[a + 5] - m.p[a + 2], vx = m.p[a + 6] - m.p[a], vy = m.p[a + 7] - m.p[a + 1], vz = m.p[a + 8] - m.p[a + 2], N = [uy * vz - uz * vy, uz * vx - ux * vz, ux * vy - uy * vx]; for (let k = 0; k < 3; k++) { const s = key(i + k); let o = at.get(s); if (!o) at.set(s, (o = [0, 0, 0])); for (let c = 0; c < 3; c++) o[c] += N[c]; } }
  for (let i = i0; i < n; i++) { const o = at.get(key(i)), l = Math.hypot(o[0], o[1], o[2]) || 1; for (let c = 0; c < 3; c++) m.n[i * 3 + c] = o[c] / l; }
}
/** uneven, about -1..1, smooth */
const lump = (x, y, z, k, s) => 0.55 * Math.sin(k * x + 1.7 * s + 1.3 * Math.sin(k * 0.8 * z + s)) * Math.sin(k * 1.1 * z - k * 0.7 * y + s) + 0.45 * Math.sin(k * 1.9 * y + 2.3 * s + Math.sin(k * 1.6 * x)) * Math.sin(k * 1.7 * x + k * 1.3 * z - s);
const mix = (a, b, t) => { const A = new THREE.Color(a), B = new THREE.Color(b); return A.lerp(B, Math.min(1, Math.max(0, t))).getHex(); };
const fin = (m, a, b, c, col, o) => m.tri(a, b, c, col, o).tri(a, c, b, col, o);
const B = (fn) => (m) => { m.fx = Z0; fn(m); };
/** append the vertices of model s to model d, turned by ry about y (and rx about x), scaled by k, moved to (x, y, z); tint multiplies the colours */
export function appendXf(d, s, x, y, z, ry, k, rx = 0, tint = null) {
  const cy = Math.cos(ry), sy = Math.sin(ry), cx = Math.cos(rx), sx = Math.sin(rx), tr = tint ? new THREE.Color(tint) : null;
  for (let i = 0, n = nv(s); i < n; i++) {
    let px = s.p[i * 3], py = s.p[i * 3 + 1], pz = s.p[i * 3 + 2], nx = s.n[i * 3], ny = s.n[i * 3 + 1], nz = s.n[i * 3 + 2];
    let t = py * cx - pz * sx; pz = py * sx + pz * cx; py = t; t = ny * cx - nz * sx; nz = ny * sx + nz * cx; ny = t;
    d.p.push(x + k * (px * cy + pz * sy), y + k * py, z + k * (-px * sy + pz * cy)); d.n.push(nx * cy + nz * sy, ny, -nx * sy + nz * cy);
    d.c.push(s.c[i * 3] * (tr ? tr.r : 1), s.c[i * 3 + 1] * (tr ? tr.g : 1), s.c[i * 3 + 2] * (tr ? tr.b : 1)); d.f.push(s.f[i * 4], s.f[i * 4 + 1] * k, s.f[i * 4 + 2], s.f[i * 4 + 3] >= 0 ? s.f[i * 4 + 3] / k : s.f[i * 4 + 3]);
  }
  return d;
}

// ------------------------------------------------------------------------------------------------ fish
let FEW = false;   /* building a whole school as one model: every fish of it with fewer faces */
const _hx = new Map(), rgb = (h) => { let c = _hx.get(h); if (!c) { const k = new THREE.Color(h); if (_hx.size > 6000) _hx.clear(); _hx.set(h, (c = [k.r, k.g, k.b])); } return c; };
/** a smooth surface P(u, v) -> [x, y, z], u and v 0..1 in nu x nv cells, smooth normals from its own slope; col(x, y, z, u, v) -> hex. o.flip: the other side is the outside; o.both: seen from both sides (fins); o.ring: u closes on itself */
function surf(m, nu, nv, P, col, o = {}) {
  const W = nu + 1, V = [], N = [], C = []; for (let j = 0; j <= nv; j++) for (let i = 0; i <= nu; i++) { const u = i / nu, v = j / nv, p = P(u, v); V.push(p); C.push(rgb(col(p[0], p[1], p[2], u, v))); const e = 0.004, a = P(o.ring ? (u + e) % 1 : Math.min(1, u + e), v), b = P(o.ring ? (u - e + 1) % 1 : Math.max(0, u - e), v), c = P(u, Math.min(1, v + e)), d = P(u, Math.max(0, v - e));
    let ux = a[0] - b[0], uy = a[1] - b[1], uz = a[2] - b[2]; const vx = c[0] - d[0], vy = c[1] - d[1], vz = c[2] - d[2]; let x = uy * vz - uz * vy, y = uz * vx - ux * vz, z = ux * vy - uy * vx, l = Math.hypot(x, y, z); if (l < 1e-14) { x = 0; y = 0; z = o.pole ? (v < 0.5 ? 1 : -1) : 1; l = 1; } N.push([x / l, y / l, z / l]); }
  const put = (k, s) => { const p = V[k], n = N[k], c = C[k], F = m.fx; m.p.push(p[0], p[1], p[2]); m.n.push(n[0] * s, n[1] * s, n[2] * s); m.c.push(c[0], c[1], c[2]); m.f.push(F[0], F[1], F[2], F[3]); }, face = (a, b, c, s) => { if (s > 0) { put(a, s); put(b, s); put(c, s); } else { put(a, s); put(c, s); put(b, s); } };
  for (let j = 0; j < nv; j++) for (let i = 0; i < nu; i++) { const a = j * W + i, b = a + 1, c = a + W, d = c + 1; for (const s of o.both ? [1, -1] : [o.flip ? -1 : 1]) { face(a, b, c, s); face(b, d, c, s); } }
}
/** a streamlined body from z0 (nose) back to z1: R(t) -> [half width, half height up, half height down, height of the middle], t 0..1 */
const body = (m, z0, z1, R, col, na, nz) => surf(m, na, nz, (u, v) => { const t = Math.min(1, v * v * (1.35 - 0.35 * v) * 0.45 + v * 0.55) /* closer together at the head */, r = R(t), a = 2 * PI * u, s = Math.sin(a), c = Math.cos(a); return [r[0] * s, r[3] + (c > 0 ? r[1] : r[2]) * c, z0 + (z1 - z0) * t]; }, col, { ring: true, pole: true, flip: true });
/** a fin between a root line A(t) and a tip line B(t), with rays: darker and lighter by turns, paler to the edge */
const finS = (m, n, A, B, col, o = {}) => { const base = new THREE.Color(col), e = o.edge !== undefined ? new THREE.Color(o.edge) : base.clone().lerp(new THREE.Color(0xffffff), 0.12), c = new THREE.Color(); surf(m, n, o.n2 || 1, (u, v) => { const a = A(u), b = B(u); return [a[0] + (b[0] - a[0]) * v, a[1] + (b[1] - a[1]) * v, a[2] + (b[2] - a[2]) * v]; }, (x, y, z, u, v) => c.copy(base).lerp(e, v).multiplyScalar(Math.round(u * n) % 2 ? 0.78 : 1).getHex(), { both: true }); };
/** the profile of a fish: 0 at the nose, 1 at the deepest place sm, pd at the root of the tail; k: how blunt the head is */
const prof = (t, sm, pd, k) => (t < sm ? Math.pow(Math.sin((H * t) / sm), k) : pd + (1 - pd) * Math.pow(Math.max(0, Math.cos((H * (t - sm)) / (1 - sm))), 1.35));
/** a fish of length L (forward +z): o = { h, w (height / width as fractions of L), back, belly, fin, pat(x, y, z, L, H) -> colour, tail 'fork'|'round'|'lyre'|'shark'|'none',
 *  dors (dorsal height, fraction of H), eye (size), beat (tail beats / s), flex, dots: [[x, y, z, r, colour, glow] in L units], extra(m, L, H, W) } */
function fishM(m, L, o) {
  const Hh = L * (o.h || 0.28), W = L * (o.w || 0.16), i0 = nv(m), back = o.back, belly = o.belly ?? 0xf2f6f8, fc = o.fin ?? back, lo = LO || FEW, sml = L < 0.36, na = lo ? 6 : sml ? 8 : 12, nz = lo ? 6 : sml ? 8 : 13, tl = o.tail || 'fork', deep = (o.h || 0.28) > 0.42, sharky = tl === 'shark';
  const sm0 = o.sm ?? (deep ? 0.42 : sharky ? 0.38 : 0.36), pd = Math.min(0.42, Math.max(0.1, 0.06 / (o.h || 0.28))), z0 = 0.46 * L, z1 = -0.385 * L, kk = o.blunt ?? (deep ? 0.9 : sharky ? 0.72 : 0.68), Pf = (t) => prof(Math.min(1, Math.max(0, t)), sm0, pd, kk), at = (z) => Pf((z0 - z) / (z0 - z1)), mid = (t) => (deep ? 0 : (sharky ? 0.05 : -0.03) * Hh * Math.sin(PI * t));
  const skin = (x, y, z) => { const t = y / Hh + 0.5, p = o.pat ? o.pat(x, y, z, L, Hh) : null; let c = p ?? mix(belly, back, sm(sharky ? 0.4 : 0.3, sharky ? 0.52 : 0.72, t)); if (Math.abs(z - (0.215 + 0.045 * Math.cos((4 * y) / Hh)) * L) < 0.016 * L && Math.abs(y) < 0.3 * Hh) c = mix(c, 0x000000, 0.3); /* the gill cover */ return c; };
  body(m, z0, z1, (t) => { const k = Pf(t); return [0.5 * W * Math.pow(k, 1.15) * (t > sm0 ? 1 - 0.55 * sm(sm0, 1, t) : 1), 0.5 * Hh * k, 0.5 * Hh * k, mid(t)]; }, skin, na, nz);
  const tz = z1 + 0.012 * L, nf = lo ? 4 : sml ? 6 : 10;
  if (tl !== 'none') { const F = { fork: [0.6, 0.6, 0.19, 0.075], lyre: [0.64, 0.64, 0.25, 0.09], round: [0.4, 0.4, 0.17, 0.17], shark: [1.0, 0.52, 0.24, 0.06] }[tl], pr = 0.42 * pd * Hh, up = F[0] * Hh, dn = F[1] * Hh, sw = F[2] * L, no = F[3] * L, round = tl === 'round';
    const y = (q) => (q > 0 ? pr + (up - pr) * q : -pr + (dn - pr) * q), lz = (q) => (q > 0 || !sharky ? 1 : 0.62);
    finS(m, nf, (u) => { const q = 2 * u - 1, a = Math.abs(q); return [0, q > 0 ? pr * Math.min(1, a * 3) + (y(q) - pr) * a : -pr * Math.min(1, a * 3) + (y(q) + pr) * a, tz - (round ? 0.45 : 0.93) * sw * Math.pow(a, sharky ? 1.25 : 1.55) * lz(q)]; }, (u) => { const q = 2 * u - 1, a = Math.abs(q); return [0, y(q), tz - (round ? sw * (1 - 0.22 * a * a) : no + (sw - no) * Math.pow(a, sharky ? 1.7 : 1.35) * lz(q))]; }, fc, { n2: lo ? 1 : 2, edge: o.tailC }); }
  const top = (z) => { const t = (z0 - z) / (z0 - z1); return mid(t) + 0.47 * Hh * Pf(t); }, bot = (z) => { const t = (z0 - z) / (z0 - z1); return mid(t) - 0.47 * Hh * Pf(t); };
  if (o.dors !== 0) { const one = sharky || o.fin1, dh = (o.dors ?? 0.45) * Hh * (sharky ? 0.85 : 0.72), a = one ? 0.12 : 0.17, b = one ? -0.03 : -0.27, sh = (t) => (one ? Math.pow(Math.sin(PI * Math.min(1, t * 0.5 + 0.02)), 1.1) * (t > 0.94 ? 0.72 : 1) : Math.pow(Math.sin(PI * Math.min(0.97, 0.1 + 0.88 * t)), 0.55) * (1 - 0.35 * t));
    finS(m, lo ? 3 : sml ? 5 : 9, (t) => { const z = (a + (b - a) * t) * L; return [0, top(z) - 0.02 * Hh, z]; }, (t) => { const z = (a + (b - a) * t) * L, h = dh * sh(t); return [0, top(z) + h, z - (one ? 0.75 : 0.3) * h]; }, fc);
    if ((!lo || sharky) && !o.fin1) for (const [f, a1, b1, k] of sharky ? [[top, -0.24, -0.29, 0.28], [bot, -0.22, -0.28, -0.26]] : [[bot, -0.1, -0.28, -0.62]]) finS(m, lo || sml ? 3 : 6, (t) => { const z = (a1 + (b1 - a1) * t) * L; return [0, f(z) * 0.97, z]; }, (t) => { const z = (a1 + (b1 - a1) * t) * L, h = dh * k * sh(t); return [0, f(z) + h, z - 0.45 * Math.abs(h)]; }, fc); }
  if (o.pect !== 0) for (const s of [-1, 1]) { const pl = (o.pect ?? 0.12) * L, x = s * 0.44 * W * at(0.17 * L), y = -0.17 * Hh; finS(m, lo ? 2 : sml ? 3 : 5, (t) => [x * (1 - 0.06 * t), y - 0.03 * Hh * t, (0.18 - 0.07 * t) * L], (t) => { const q = Math.pow(Math.sin(PI * (0.5 - 0.42 * t)), sharky ? 1.6 : 0.8); return [x + s * pl * q * (sharky ? 1 : 0.55), y - (sharky ? 0.32 : 0.5) * pl * q, (0.12 - 0.05 * t) * L - pl * (sharky ? 0.62 : 0.9) * (1 - 0.35 * t) * q]; }, fc);
    if (!lo && !sml && !o.fin1) finS(m, 3, (t) => [s * 0.12 * W, bot((0.06 - 0.05 * t) * L) * 0.95, (0.06 - 0.05 * t) * L], (t) => [s * 0.3 * W, bot(0.03 * L) - 0.5 * pl * (1 - 0.6 * t), (0.0 - 0.05 * t) * L - 0.3 * pl], fc); }
  const er = (o.eye ?? 0.05) * L * (o.glow ? 1 : 0.6), es = lo || sml ? 5 : 8, ez = 0.33 * L, ey = 0.1 * Hh;
  if (er > 0) for (const s of [-1, 1]) { const ex = s * (0.49 * W * Math.pow(at(ez), 1.15) * 0.93); m.sph(er, ex, ey, ez, o.eyeC ?? 0xc9bd8e, { sx: 0.42 }, es); m.sph(er * 0.68, ex + s * er * 0.2, ey, ez + er * 0.04, o.pupil ?? 0x060608, { sx: 0.42, fx: o.eyeGlow ? G(o.eyeGlow) : undefined }, es); }
  if (o.dots) for (const [x, y, z, r, c, g] of o.dots) m.sph(r * L, x * W, y * Hh, z * L, c, { fx: G(g ?? 2) }, 4);
  if (o.extra) o.extra(m, L, Hh, W);
  const fr = 2 * PI * (o.beat || 3), wv = (2 * PI * 0.8) / L, fl = (o.flex ?? 0.09) * L;
  anim(m, i0, (x, y, z) => [fl * Math.pow(sm(0.12 * L, -0.56 * L, z), 1.4), fr, wv]);
}
/** dots: n photophores in a row along the belly (lanternfish, hatchetfish, dragonfish) */
const row = (n, y, c, r = 0.022, g = 2.4, x = 0.42) => { const a = []; for (let i = 0; i < n; i++) { const z = 0.3 - (0.62 * i) / Math.max(1, n - 1); for (const s of [-1, 1]) a.push([s * x, y, z, r, c, g]); } return a; };
const band = (z0, z1, c) => (x, y, z, L) => (z > z0 * L && z < z1 * L ? c : null);

// ------------------------------------------------------------------------------------------------ the kinds (edible, category 'life')
/** every sea creature kind: name -> { zone data for js/sealife.js } */
export const SPECIES = {};
const sp = (key, name, build, o) => {
  def('sl_' + key, 'life', B(build), { name, sea: true, size: o.L, massMul: o.mass ?? 0.32, ai: 'static', yoff: 0, slMat: o.mat || 'o' });
  SPECIES[key] = { ...o, key, kind: 'sl_' + key, name };
};
// o: L real length (m) | d [min, max] depth it swims at (m) | floor: minimum floor depth (m) under it | hab: 'reef' | 'kelp' | 'open' | 'bottom' | 'any'
//    n [min, max] group size | spd body lengths / s | w abundance weight | glow | ball: the kind that stands for a whole school once the fish are specks
const pat = {
  chromis: (x, y, z, L, Hh) => (y > 0.25 * Hh ? 0x2c8ad8 : null),
  anthias: (x, y, z, L, Hh) => (Math.abs(y + 0.05 * Hh) < 0.06 * Hh && z > 0 ? 0xffe060 : null),
  butter: (x, y, z, L, Hh) => (z > 0.24 * L && z < 0.32 * L ? 0x141414 : z < -0.22 * L && y > 0 ? 0x141414 : null),
  clown: (x, y, z, L) => (Math.abs(z - 0.26 * L) < 0.04 * L || Math.abs(z) < 0.045 * L || Math.abs(z + 0.27 * L) < 0.03 * L ? 0xffffff : null),
  tang: (x, y, z, L, Hh) => (y > 0.05 * Hh && z < 0.2 * L && z > -0.25 * L && Math.abs(y - 0.25 * Hh) < 0.12 * Hh + 0.1 * Math.sin(z * 14 / L) * Hh ? 0x0a1230 : null),
  parrot: (x, y, z, L, Hh) => (Math.abs(y) < 0.1 * Hh && z > 0.1 * L ? 0xff7ab0 : (Math.sin(z * 24 / L) > 0.6 ? 0x3ac8a8 : null)),
  grouper: (x, y, z, L) => (Math.sin(x * 40 / L + 1.3) * Math.sin(z * 31 / L) > 0.45 ? 0x4a3420 : null),
  barra: (x, y, z, L, Hh) => (y > 0 && Math.sin(z * 30 / L) > 0.55 ? 0x3a4652 : null),
  sardine: (x, y, z, L, Hh) => (y > 0.02 * Hh && y < 0.12 * Hh && Math.sin(z * 40 / L) > 0.7 ? 0x101820 : null),
  tuna: (x, y, z, L, Hh) => (Math.abs(y) < 0.05 * Hh ? 0x8aa8c0 : null),
  wshark: (x, y, z, L, Hh) => (y > -0.1 * Hh && Math.sin(x * 70 / L) * Math.sin(z * 60 / L) > 0.72 ? 0xe8eef2 : null),
  garibaldi: null,
  rock: (x, y, z, L) => (Math.sin(z * 34 / L) * Math.sin(y * 30 / L + 1) > 0.4 ? 0xb83a28 : null),
};
sp('chromis', 'Chromis', (m) => fishM(m, 0.08, { h: 0.38, w: 0.16, back: 0x4fd6c8, belly: 0xc8fff4, fin: 0x6fe0e0, pat: pat.chromis, beat: 7, eye: 0.07 }), { L: 0.08, d: [1, 30], hab: 'reef', n: [14, 26], spd: 2.5, w: 4, ball: 'reefball' });
sp('anthias', 'Anthias', (m) => fishM(m, 0.1, { h: 0.34, w: 0.15, back: 0xff6a3c, belly: 0xffb0a0, fin: 0xff4fa0, pat: pat.anthias, tail: 'lyre', beat: 6, eye: 0.07 }), { L: 0.1, d: [3, 45], hab: 'reef', n: [12, 24], spd: 2.4, w: 4, ball: 'reefball' });
sp('butterfly', 'Butterflyfish', (m) => fishM(m, 0.15, { h: 0.72, w: 0.12, back: 0xffe02a, belly: 0xfff4c0, fin: 0xffd010, pat: pat.butter, tail: 'round', dors: 0.25, beat: 4, eye: 0.06 }), { L: 0.15, d: [1, 25], hab: 'reef', n: [2, 4], spd: 1.6, w: 2 });
sp('clown', 'Clownfish', (m) => fishM(m, 0.1, { h: 0.4, w: 0.18, back: 0xff7a10, belly: 0xffa040, fin: 0xff6a00, pat: pat.clown, tail: 'round', beat: 6, eye: 0.08 }), { L: 0.1, d: [1, 15], hab: 'reef', n: [2, 4], spd: 1.5, w: 2 });
sp('tang', 'Blue tang', (m) => fishM(m, 0.25, { h: 0.62, w: 0.12, back: 0x2a5cff, belly: 0x5a8cff, fin: 0x1a3ad0, pat: pat.tang, tail: 'fork', dors: 0.18, beat: 3.5, eye: 0.06, tailC: 0xf0c418 }), { L: 0.25, d: [2, 35], hab: 'reef', n: [4, 9], spd: 1.8, w: 2.5 });
sp('parrot', 'Parrotfish', (m) => fishM(m, 0.5, { h: 0.34, w: 0.17, back: 0x22b89a, belly: 0x8ae8d0, fin: 0xff6aa8, pat: pat.parrot, tail: 'lyre', beat: 2.5, eye: 0.04 }), { L: 0.5, d: [2, 30], hab: 'reef', n: [1, 4], spd: 1.2, w: 1.4, mass: 0.4 });
sp('grouper', 'Grouper', (m) => fishM(m, 1.1, { h: 0.3, w: 0.2, back: 0x7a5a38, belly: 0xc8a880, fin: 0x6a4a30, pat: pat.grouper, tail: 'round', beat: 1.5, eye: 0.035 }), { L: 1.1, d: [5, 80], hab: 'reef', n: [1, 1], spd: 0.6, w: 0.6, mass: 0.45 });
sp('barracuda', 'Barracuda', (m) => fishM(m, 1.3, { h: 0.13, w: 0.1, back: 0x8a9aa8, belly: 0xeef2f4, fin: 0x5a6a78, pat: pat.barra, tail: 'fork', dors: 0.6, beat: 2.5, eye: 0.03 }), { L: 1.3, d: [2, 70], hab: 'open', n: [5, 12], spd: 1.1, w: 0.8, mass: 0.25 });
sp('sardine', 'Sardines', (m) => fishM(m, 0.2, { h: 0.2, w: 0.12, back: 0x3a78b0, belly: 0xf4f8fc, fin: 0x9ab0c8, pat: pat.sardine, beat: 6, eye: 0.06, dors: 0.3 }), { L: 0.2, d: [1, 90], hab: 'open', n: [30, 55], spd: 2.6, w: 3, ball: 'baitball' });
sp('garibaldi', 'Garibaldi', (m) => fishM(m, 0.3, { h: 0.46, w: 0.16, back: 0xff6a10, belly: 0xff8a2a, fin: 0xff5a00, tail: 'round', beat: 3, eye: 0.06 }), { L: 0.3, d: [2, 30], hab: 'kelp', n: [1, 3], spd: 1.4, w: 2.5 });
sp('rockfish', 'Rockfish', (m) => fishM(m, 0.45, { h: 0.32, w: 0.18, back: 0xe05a38, belly: 0xffb08a, fin: 0xd04a28, pat: pat.rock, tail: 'round', dors: 0.55, beat: 2, eye: 0.06 }), { L: 0.45, d: [5, 60], hab: 'kelp', n: [2, 6], spd: 0.9, w: 2 });
sp('reefshark', 'Reef shark', (m) => fishM(m, 1.7, { h: 0.17, w: 0.15, back: 0x8a96a2, belly: 0xf2f4f6, fin: 0x7a8692, tail: 'shark', dors: 1.1, pect: 0.24, beat: 1.4, eye: 0.02, pat: (x, y, z, L, Hh) => (y > 0.55 * Hh && z < -0.05 * L ? 0x101418 : null) }), { L: 1.7, d: [3, 90], hab: 'any', n: [1, 2], spd: 0.7, w: 0.6, mass: 0.3 });
sp('tuna', 'Bluefin tuna', (m) => fishM(m, 2.2, { h: 0.27, w: 0.2, back: 0x1a2c58, belly: 0xdfe8ee, fin: 0xe8c040, pat: pat.tuna, tail: 'fork', dors: 0.5, beat: 2.6, eye: 0.03 }), { L: 2.2, d: [5, 250], hab: 'open', floor: 60, n: [4, 9], spd: 1.3, w: 0.5, mass: 0.4 });
{ // sea turtle: shell, head, flippers beating
  sp('turtle', 'Sea turtle', (m) => {
    const L = 1.1, i0 = nv(m); m.sph(0.5, 0, 0, 0, 0x5a6a3a, { sx: 0.78 * L, sy: 0.24 * L, sz: L }, SEG); paint(m, i0, (x, y, z) => (y < -0.02 ? 0xe8d8a0 : Math.sin(x * 14) * Math.sin(z * 12) > 0.35 ? 0x8a7a3a : 0x4e5c30));
    m.sph(0.11, 0, 0.02, 0.56, 0x7a8a5a, { sx: 0.9, sy: 0.8, sz: 1.2 }, SEG2); for (const s of [-1, 1]) m.sph(0.02, s * 0.07, 0.05, 0.63, 0x101010, {}, 4);
    const i1 = nv(m); for (const s of [-1, 1]) m.sph(0.5, s * 0.52, -0.02, 0.18, 0x6a7a4a, { sx: 0.55, sy: 0.04, sz: 0.2, ry: s * 0.5 }, SEG2);
    anim(m, i1, (x) => [0.22 * sm(0.3, 0.8, Math.abs(x)) * Math.abs(x), 2 * PI * 0.7, FLAP]);
    const i2 = nv(m); for (const s of [-1, 1]) m.sph(0.5, s * 0.3, -0.03, -0.48, 0x6a7a4a, { sx: 0.2, sy: 0.04, sz: 0.16 }, 5); anim(m, i2, (x) => [0.03, 2 * PI * 0.7, FLAP]);
  }, { L: 1.1, d: [1, 60], hab: 'any', n: [1, 2], spd: 0.5, w: 0.9, mass: 0.5 });
}
const ray = (span, back, belly, manta) => (m) => {   /* a wing with a body in it: thick in the middle, thin and swept to the tips, white below; spots, eyes, gills, horns, a whip of a tail */
  const Ln = span * 0.62, i0 = nv(m), lo = LO || FEW, nu = lo ? 10 : 26, nw = lo ? 4 : 10, h2 = 0.5 * span, bot = span < 1.5, rng = (x, z) => { const q = Math.sin(Math.round(x * 13 / span) * 12.9898 + Math.round(z * 13 / span) * 78.233) * 43758.5; return q - Math.floor(q); };
  const lead = (a) => (bot ? 0.46 * Ln * Math.pow(1 - Math.pow(a, 2.2), 0.55) - 0.02 * Ln : (0.40 - 0.10 * a - (manta ? 0.42 : 0.30) * Math.pow(a, 2.3)) * Ln), trail = (a) => (bot ? -0.46 * Ln * Math.pow(1 - Math.pow(a, 2.4), 0.6) - 0.02 * Ln : (-0.42 + 0.46 * Math.pow(a, 0.75) * (1 - 0.35 * a) - (manta ? 0.36 : 0.28) * Math.pow(a, 3)) * Ln);
  const wing = (sd) => (u, v) => { const q = 2 * u - 1, a = Math.min(0.995, Math.abs(q)), zl = lead(a), zt = Math.min(trail(a), zl - 0.004 * span), z = zl + (zt - zl) * v, pr = Math.pow(4 * v * (1 - v), 0.55) * (1 - 0.35 * v), th = span * (0.022 * Math.pow(1 - a, 0.8) + 0.043 * Math.exp(-Math.pow(a / 0.17, 2))) * pr; return [q * h2, sd > 0 ? th * 1.15 : -0.6 * th, z]; };
  const top = (x, y, z) => { const a = Math.abs(x) / h2; if (manta) { const sh = Math.abs(z - (0.25 - 0.5 * a) * Ln) < 0.055 * Ln && a > 0.12 && a < 0.62; return sh ? mix(back, 0xc8ccd0, 0.75) : mix(back, 0x000000, 0.25 * a); } const s = !bot && rng(x, z) > 0.74 && a < 0.92; return s ? mix(back, 0xf0f0ea, 0.42) : mix(back, bot && rng(x * 1.7, z) > 0.6 ? 0x5a4a30 : 0x000000, bot ? 0.3 : 0.2 * a); };
  surf(m, nu, nw, wing(1), top); surf(m, nu, nw, wing(-1), (x, y, z) => { const a = Math.abs(x) / h2; return Math.abs(a - 0.13) < 0.05 && z > 0 && z < 0.24 * Ln ? mix(belly, 0x6a6a70, 0.5) : mix(belly, back, sm(0.6, 1, a) * 0.75); }, { flip: true });
  if (!bot) for (const s of [-1, 1]) m.sph(0.045 * span, s * 0.055 * span, 0.022 * span, 0.38 * Ln, back, { sx: 0.8, sy: 0.7, sz: manta ? 0.9 : 1.9 }, SEG2);
  anim(m, i0, (x) => [0.22 * span * Math.pow(Math.min(1, Math.abs(x) / h2), 1.6), 2 * PI * (manta ? 0.35 : 0.6), FLAP]);
  const i1 = nv(m), t0 = -0.4 * Ln, tL = (manta ? 0.42 : 1.15) * span; body(m, t0, t0 - tL, (t) => { const r = span * (0.013 * (1 - t) + 0.0015); return [r, r, r, 0]; }, () => mix(back, 0x000000, 0.25), 5, lo ? 4 : 9); anim(m, i1, (x, y, z) => [0.05 * span * sm(t0, t0 - tL, z), 2 * PI * 0.5, 2 / span]);
  if (manta) for (const s of [-1, 1]) finS(m, 4, (t) => [s * (0.075 + 0.02 * t) * span, 0.012 * span - 0.03 * span * t, 0.36 * Ln], (t) => [s * (0.06 + 0.03 * t) * span, 0.004 * span - 0.04 * span * t, 0.62 * Ln - 0.05 * Ln * t], back);
  for (const s of [-1, 1]) m.sph(0.011 * span, s * (bot ? 0.07 : 0.088) * span, (bot ? 0.05 : 0.026) * span, (bot ? 0.26 : 0.4) * Ln, 0x08080a, {}, 5);
};
sp('eagleray', 'Eagle ray', ray(2, 0x2a2e38, 0xf4f4f4, false), { L: 2, d: [2, 60], hab: 'any', n: [1, 4], spd: 0.4, w: 0.8, mass: 0.12 });
sp('manta', 'Manta ray', ray(5.5, 0x1c2028, 0xeef0f2, true), { L: 5.5, d: [3, 120], hab: 'open', floor: 15, n: [1, 2], spd: 0.25, w: 0.4, mass: 0.1 });
sp('dolphin', 'Dolphin', (m) => {
  fishM(m, 2.6, { h: 0.2, w: 0.2, back: 0x6a7a8c, belly: 0xe8ecf0, fin: 0x5a6a7c, tail: 'none', fin1: 1, dors: 0.95, pect: 0.14, beat: 1.4, flex: 0.0, eye: 0.02, extra: (mm, L) => mm.cone(0.05 * L, 0.18 * L, 0, -0.03 * L, 0.5 * L, 0x6a7a8c, 5, { rx: H }) });
  const i1 = nv(m), L = 2.6; for (const s of [-1, 1]) finS(m, LO ? 3 : 7, (t) => [s * 0.17 * L * t, 0, -0.37 * L - 0.12 * L * Math.pow(t, 1.4)], (t) => [s * 0.17 * L * t, 0, -0.455 * L - 0.04 * L * t * t], 0x5a6a7c, { n2: 2 });
  anim(m, 0, (x, y, z) => (z < 0 ? [0.12 * L * Math.pow(sm(0, -0.5 * L, z), 1.6), 2 * PI * 1.4, FLAP] : null)); void i1;
}, { L: 2.6, d: [1, 60], hab: 'open', n: [3, 7], spd: 1.6, w: 0.8, mass: 0.35 });
sp('hammerhead', 'Hammerhead shark', (m) => fishM(m, 3, { h: 0.15, w: 0.12, back: 0x7a7468, belly: 0xf0eee6, fin: 0x6a645a, tail: 'shark', dors: 1.5, pect: 0.16, beat: 1.1, eye: 0.001, extra: (mm, L) => { mm.sph(0.5, 0, 0, 0.47 * L, 0x7a7468, { sx: 0.3 * L, sy: 0.035 * L, sz: 0.085 * L }, SEG2); for (const s of [-1, 1]) mm.sph(0.011 * L, s * 0.148 * L, 0, 0.475 * L, 0x101010, {}, 4); } }), { L: 3, d: [8, 200], hab: 'open', floor: 25, n: [4, 9], spd: 0.6, w: 0.7, mass: 0.28 });   /* schools over the slope: they mind their own business */
sp('seal', 'Harbour seal', (m) => {
  const L = 1.7, i0 = nv(m); m.sph(0.5, 0, 0, 0, 0x6a665e, { sx: 0.27 * L, sy: 0.25 * L, sz: 0.86 * L }, SEG); paint(m, i0, (x, y, z) => (y < -0.06 * L ? 0xb8b0a0 : Math.sin(x * 31 + z * 9) * Math.sin(z * 23 + y * 17) > 0.55 ? 0x38352f : null));
  m.sph(0.105 * L, 0, 0.03 * L, 0.43 * L, 0x726e66, { sx: 0.95, sy: 0.9, sz: 1.15 }, SEG2); m.sph(0.05 * L, 0, 0.005 * L, 0.535 * L, 0x8a857a, {}, 5); m.sph(0.014 * L, 0, 0.022 * L, 0.582 * L, 0x101010, {}, 4); for (const s of [-1, 1]) m.sph(0.017 * L, s * 0.062 * L, 0.065 * L, 0.51 * L, 0x08080a, {}, 4);
  for (const s of [-1, 1]) { fin(m, [s * 0.1 * L, -0.06 * L, 0.2 * L], [s * 0.11 * L, -0.07 * L, 0.08 * L], [s * 0.27 * L, -0.13 * L, 0.04 * L], 0x4a463f); fin(m, [s * 0.01 * L, 0, -0.4 * L], [s * 0.02 * L, 0, -0.44 * L], [s * 0.11 * L, 0, -0.62 * L], 0x4a463f); }
  anim(m, 0, (x, y, z) => (z < 0.05 * L ? [0.09 * L * Math.pow(sm(0.05 * L, -0.6 * L, z), 1.6), 2 * PI * 1.2, SWAY] : null));
}, { L: 1.7, d: [1, 45], hab: 'any', n: [1, 4], spd: 1.3, w: 0.8, mass: 0.6 });
sp('stingray', 'Stingray', ray(1.2, 0x9a8660, 0xf2ece0, false), { L: 1.2, d: [1, 60], hab: 'bottom', n: [1, 3], spd: 0.25, w: 0.8, mass: 0.12, hover: 0.25 });
const whaleM = (L, back, belly, o = {}) => (m) => {
  const i0 = nv(m), W = L * (o.w || 0.15), Hh = L * (o.h || 0.14), lo = LO, z0 = 0.5 * L, z1 = -0.47 * L, R = (t) => { const k = o.head ? (t < 0.05 ? Math.sqrt(t / 0.05) : t < 0.42 ? 1 : 0.13 + 0.87 * Math.pow(Math.max(0, Math.cos(H * (t - 0.42) / 0.58)), 1.3)) : prof(t, 0.36, 0.13, 0.62), n = o.head && t < 0.33 ? 0.72 : 1; return [0.5 * W * k * n * (t > 0.6 ? 1 - 0.45 * sm(0.6, 1, t) : 1), 0.5 * Hh * k * (o.head && t < 0.4 ? 1.08 : 1), 0.5 * Hh * k * (o.head && t < 0.3 ? 0.72 : 1), 0]; };
  body(m, z0, z1, R, (x, y, z) => { let c = (o.pat ? o.pat(x, y, z, L) : null) ?? mix(belly, back, sm(-0.3, 0.02, y / Hh)); if (!o.head && z > 0.1 * L && y < -0.12 * Hh) c = mix(c, 0x20262c, Math.sin(Math.atan2(x, -y) * 26) > 0.2 ? 0.35 : 0); /* the pleats of the throat */ if (Math.abs(y + (o.head ? 0.24 : 0.06) * Hh + (z - 0.3 * L) * 0.03) < 0.02 * Hh && z > 0.24 * L) c = mix(c, 0x000000, 0.45); return c; }, lo ? 9 : 20, lo ? 9 : 22);
  const n = lo ? 3 : 8; finS(m, lo ? 2 : 6, (t) => [0, 0.4 * Hh * (1 - 0.35 * t), (-0.22 - 0.07 * t) * L], (t) => [0, 0.4 * Hh + 0.028 * L * Math.sin(PI * (0.15 + 0.8 * t)), (-0.25 - 0.07 * t) * L], back);
  for (const s of [-1, 1]) { finS(m, n, (t) => [s * 0.42 * W, -0.22 * Hh, (0.2 - 0.07 * t) * L], (t) => { const q = Math.pow(Math.sin(PI * (0.5 - 0.44 * t)), 1.2); return [s * (0.42 * W + 0.13 * L * q), -0.22 * Hh - 0.045 * L * q, (0.15 - 0.03 * t) * L - 0.1 * L * q]; }, back, { edge: belly });
    finS(m, n, (t) => [s * 0.135 * L * Math.pow(t, 1), 0, -0.46 * L - 0.085 * L * Math.pow(t, 1.35)], (t) => [s * 0.135 * L * Math.pow(t, 0.95), 0, -0.525 * L - 0.02 * L * Math.pow(t, 2)], back, { n2: 2 }); m.sph(0.006 * L, s * R(0.2)[0] * 0.98, -0.1 * Hh, 0.3 * L, 0x08080a, {}, 5); }
  anim(m, i0, (x, y, z) => (z < 0.05 * L ? [0.07 * L * Math.pow(sm(0.05 * L, -0.56 * L, z), 1.8), 2 * PI * (o.beat || 0.25), FLAP] : null));
};
sp('bluewhale', 'Blue whale', whaleM(25, 0x4a6078, 0x8a9cae, { pat: (x, y, z, L) => (Math.sin(x * 9 / L * 20) * Math.sin(z * 7 / L * 20) > 0.7 ? 0x6a80a0 : null) }), { L: 25, d: [5, 150], hab: 'open', floor: 120, n: [1, 1], spd: 0.15, w: 0.15, mass: 0.2 });
sp('wshark', 'Whale shark', (m) => fishM(m, 10, { h: 0.2, w: 0.26, back: 0x34485e, belly: 0xe8ecf0, fin: 0x34485e, pat: pat.wshark, tail: 'shark', dors: 0.8, pect: 0.2, beat: 0.4, eye: 0.008, flex: 0.06 }), { L: 10, d: [2, 120], hab: 'open', floor: 40, n: [1, 1], spd: 0.12, w: 0.2, mass: 0.2 });
sp('sperm', 'Sperm whale', whaleM(15, 0x3a3a40, 0x5a5a60, { head: 1, w: 0.14, h: 0.15, beat: 0.3 }), { L: 15, d: [10, 1600], hab: 'open', floor: 400, n: [1, 2], spd: 0.15, w: 0.25, mass: 0.22 });
sp('beaked', "Cuvier's beaked whale", whaleM(6.5, 0x5a5048, 0x8a8070, { w: 0.13, h: 0.13, beat: 0.35, pat: (x, y, z, L) => (z > 0.3 * L ? 0xd8d0c0 : Math.sin(x * 40 + z * 13) > 0.93 ? 0xe8e0d0 : null) }), { L: 6.5, d: [10, 3000], hab: 'open', floor: 1000, n: [1, 3], spd: 0.2, w: 0.25, mass: 0.24 });   /* the deepest-diving mammal (2,992 m recorded) */
sp('sleeper', 'Sleeper shark', (m) => fishM(m, 4, { h: 0.15, w: 0.15, back: 0x3a3c40, belly: 0x55585c, fin: 0x34363a, tail: 'shark', dors: 0.35, pect: 0.14, beat: 0.4, eye: 0.012, eyeC: 0x80a0a0, flex: 0.05 }), { L: 4, d: [200, 2200], hab: 'open', floor: 300, n: [1, 1], spd: 0.12, w: 0.25, mass: 0.3 });
sp('oarfish', 'Oarfish', (m) => fishM(m, 8, { h: 0.06, w: 0.025, back: 0xc8d4e0, belly: 0xf4f8fc, fin: 0xe83a48, tail: 'none', dors: 1.4, pect: 0.02, beat: 0.5, eye: 0.008, flex: 0.035, pat: (x, y, z, L, Hh) => (Math.sin(z / L * 90) > 0.85 && y > 0 ? 0x5a6878 : null), extra: (mm, L, Hh) => { for (let i = 0; i < 12; i++) mm.box(0.002 * L, 0.04 * L, 0.012 * L, 0, 0.5 * Hh + 0.02 * L, 0.38 * L - i * 0.065 * L, 0xff3040); } }), { L: 8, d: [20, 1000], hab: 'open', floor: 200, n: [1, 1], spd: 0.06, w: 0.15, mass: 0.05 });
// ---- twilight zone (200-1000 m) ----
sp('lantern', 'Lanternfish', (m) => fishM(m, 0.08, { h: 0.24, w: 0.14, back: 0x1a2a48, belly: 0x8a9ab8, fin: 0x30405a, beat: 6, eye: 0.11, dots: [...row(5, -0.32, 0x7ad8ff, 0.03, 3), [0.3, 0.05, 0.42, 0.035, 0x9af0ff, 3.4]] }), { L: 0.08, d: [180, 950], hab: 'open', floor: 220, n: [24, 44], spd: 2.4, w: 5, glow: 1, ball: 'lanternball' });
sp('hatchet', 'Hatchetfish', (m) => fishM(m, 0.07, { h: 0.85, w: 0.12, back: 0x8a9aaa, belly: 0xe8f0f8, fin: 0x6a7a8a, beat: 5, eye: 0.14, dors: 0.15, tail: 'fork', dots: row(6, -0.44, 0x6ae0ff, 0.035, 3) }), { L: 0.07, d: [200, 1100], hab: 'open', floor: 220, n: [6, 14], spd: 1.6, w: 3, glow: 1 });
const squid = (L, body, o = {}) => (m) => {
  const ml = L * (o.mant || 0.45), r = ml * 0.18, i0 = nv(m);
  m.cone(r, ml, 0, 0, 0.2 * L + ml * 0.5 - 0.25 * L, body, SEG, { rx: H, sx: 1, sz: 1 });
  for (const s of [-1, 1]) fin(m, [0, 0, ml - 0.05 * L], [s * r * 2.4, 0, ml * 0.62 - 0.05 * L], [0, 0, ml * 0.45 - 0.05 * L], body);
  m.sph(r * 0.95, 0, 0, -0.05 * L, body, { sz: 1.2 }, SEG2);
  for (const s of [-1, 1]) { m.sph(r * (o.eye || 0.32), s * r * 0.8, r * 0.2, -0.06 * L, 0xf0f0e8, {}, SEG2); m.sph(r * (o.eye || 0.32) * 0.65, s * r * 1.02, r * 0.2, -0.06 * L, o.eyeC ?? 0x101010, { fx: o.eyeGlow ? G(o.eyeGlow) : undefined }, 5); }
  const i1 = nv(m), na = LO ? 6 : 8, al = (o.arms || 0.4) * L;
  for (let i = 0; i < na; i++) { const a = (i / na) * 2 * PI; m.cone(r * 0.22, al, Math.cos(a) * r * 0.45, Math.sin(a) * r * 0.45, -0.1 * L - al * 0.5, body, 4, { rx: -H }); }
  if (o.tent) for (const s of [-1, 1]) m.cyl(r * 0.07, r * 0.04, o.tent * L, s * r * 0.3, 0, -0.1 * L - o.tent * L * 0.5, body, 4, { rx: H }), m.sph(r * 0.18, s * r * 0.3, 0, -0.1 * L - o.tent * L, body, { sz: 3 }, 4);
  anim(m, i1, (x, y, z) => [0.06 * L * sm(-0.08 * L, -0.9 * L, z), 2 * PI * (o.beat || 0.8), 3 / L]);
  if (o.dots) { const rng = new RNG(o.seed || 5); for (let i = 0; i < o.dots; i++) { const t = rng.next(), a = rng.range(0, 2 * PI); m.sph(r * 0.09, Math.cos(a) * r * (1 - t) * 1.02, Math.sin(a) * r * (1 - t) * 1.02, -0.05 * L + t * ml, o.dotC, { fx: G(2.2) }, 3); } }
  anim(m, i0, () => null);
};
sp('squid', 'Squid', squid(1.2, 0xc85a4a, { dots: LO ? 8 : 18, dotC: 0x8ae8ff, eye: 0.36 }), { L: 1.2, d: [200, 900], hab: 'open', floor: 220, n: [4, 9], spd: 1.1, w: 1.2, glow: 1, mass: 0.2, ball: 'squidball' });
const jelly = (D, bell, o = {}) => (m) => {
  const i0 = nv(m); m.sph(0.5, 0, 0, 0, bell, { sx: D, sy: D * (o.tall || 0.55), sz: D }, SEG); anim(m, i0, (x, y) => [0.09 * D * sm(-0.3 * D, 0.1 * D, -y + 0.1 * D), 2 * PI * (o.beat || 0.6), PULSE]);
  if (o.rim) { const n = LO ? 8 : 14; for (let i = 0; i < n; i++) { const a = (i / n) * 2 * PI; m.sph(0.035 * D, Math.cos(a) * 0.48 * D, -0.04 * D, Math.sin(a) * 0.48 * D, o.rim, { fx: G(o.rimG || 2.6) }, 4); } }
  if (o.gon) for (let i = 0; i < 4; i++) { const a = (i / 4) * 2 * PI + 0.4; m.sph(0.09 * D, Math.cos(a) * 0.17 * D, 0.1 * D, Math.sin(a) * 0.17 * D, o.gon, { sy: 0.4, fx: o.gonG ? G(o.gonG) : undefined }, 5); }
  const i1 = nv(m), nt = LO ? 6 : 10, tl = (o.tent || 1.2) * D;
  for (let i = 0; i < nt; i++) { const a = (i / nt) * 2 * PI; m.cyl(0.008 * D, 0.004 * D, tl, Math.cos(a) * 0.42 * D, -tl * 0.5, Math.sin(a) * 0.42 * D, o.tc ?? bell, 3, { fx: o.tg ? G(o.tg) : undefined }); }
  for (let i = 0; i < 4; i++) { const a = (i / 4) * 2 * PI; m.cyl(0.04 * D, 0.015 * D, tl * 0.6, Math.cos(a) * 0.08 * D, -tl * 0.3, Math.sin(a) * 0.08 * D, o.arm ?? bell, 4); }
  anim(m, i1, (x, y) => [0.1 * D * sm(0, -tl, y), 2 * PI * 0.35, SWAY]);
};
sp('moonjelly', 'Moon jelly', jelly(0.3, 0xd8e8ff, { gon: 0xffa0d0, tent: 0.5, beat: 0.7 }), { L: 0.3, d: [1, 120], hab: 'open', n: [3, 10], spd: 0.15, w: 1.2, mat: 't', mass: 0.1, ball: 'jellyball' });
sp('atolla', 'Crown jellyfish', jelly(0.22, 0x8a1a2a, { rim: 0x40b8ff, rimG: 3, gon: 0xc02040, tall: 0.45, tent: 1.6, tc: 0x6a2030, beat: 0.9 }), { L: 0.22, d: [400, 2500], hab: 'open', floor: 450, n: [1, 4], spd: 0.2, w: 1.6, mat: 't', glow: 1, mass: 0.1 });
sp('combjelly', 'Comb jelly', (m) => { const i0 = nv(m); m.sph(0.5, 0, 0, 0, 0xc8f0ff, { sx: 0.09, sy: 0.14, sz: 0.09 }, SEG); anim(m, i0, () => [0.004, 2 * PI * 0.8, PULSE]); for (let i = 0; i < 8; i++) { const a = (i / 8) * 2 * PI; m.box(0.006, 0.12, 0.006, Math.cos(a) * 0.045, 0, Math.sin(a) * 0.045, [0xff50c0, 0x50ffb0, 0x50a0ff][i % 3], { fx: G(2.4) }); } }, { L: 0.14, d: [150, 1500], hab: 'open', floor: 200, n: [2, 6], spd: 0.25, w: 1.4, mat: 't', glow: 1, mass: 0.05 });
sp('siphon', 'Siphonophore', (m) => {
  const L = 14, n = LO ? 22 : 40, i0 = nv(m);
  for (let i = 0; i < n; i++) { const z = 0.5 * L - (i / (n - 1)) * L, x = 0.25 * Math.sin(i * 0.5); m.sph(0.07, x, 0, z, i < 3 ? 0xffd0a0 : 0xc8e8ff, { sx: 1, sy: 0.8, sz: 1.3 }, 5); if (i % 2 === 0) m.sph(0.022, x + 0.05, -0.05, z, 0x60c0ff, { fx: G(2.8) }, 3); if (i % 3 === 0) m.cyl(0.004, 0.002, 0.5, x, -0.28, z, 0xffb0d0, 3, { fx: G(1.2) }); }
  m.cyl(0.012, 0.012, L, 0, 0, 0, 0xe8f4ff, 4, { rx: H });
  anim(m, i0, (x, y, z) => [0.5, 2 * PI * 0.08, 2 * PI / L]);
}, { L: 14, d: [300, 1000], hab: 'open', floor: 350, n: [1, 1], spd: 0.02, w: 0.5, mat: 't', glow: 1, mass: 0.02 });
// ---- midnight zone (1000-4000 m) ----
sp('angler', 'Anglerfish', (m) => fishM(m, 0.25, {
  h: 0.66, w: 0.55, back: 0x1a1410, belly: 0x2a2018, fin: 0x241a14, tail: 'round', dors: 0.1, pect: 0.1, beat: 1.5, eye: 0.035, pupil: 0x8ab0ff,
  extra: (mm, L, Hh, W) => {
    mm.sph(0.5, 0, -0.12 * Hh, 0.33 * L, 0x3a0c0c, { sx: W * 0.7, sy: Hh * 0.35, sz: 0.2 * L }, SEG2);
    for (let i = 0; i < 7; i++) { const a = -0.9 + i * 0.3; mm.cone(0.012 * L, 0.08 * L, Math.sin(a) * W * 0.32, -0.02 * Hh, 0.38 * L + Math.cos(a) * 0.02 * L, 0xf0ece0, 3, { rx: PI }); mm.cone(0.01 * L, 0.06 * L, Math.sin(a) * W * 0.3, -0.24 * Hh, 0.38 * L, 0xf0ece0, 3); }
    mm.cyl(0.008 * L, 0.012 * L, 0.38 * L, 0, 0.62 * Hh, 0.32 * L, 0x2a2018, 4, { rx: 0.9 }); mm.sph(0.05 * L, 0, 0.74 * Hh, 0.5 * L, 0xbfeaff, { fx: G(4) }, 6);
  } }), { L: 0.25, d: [900, 3600], hab: 'open', floor: 950, n: [1, 1], spd: 0.3, w: 1.5, glow: 1, mass: 0.6 });
sp('gulper', 'Gulper eel', (m) => {
  const i0 = nv(m), L = 0.9; m.sph(0.5, 0, 0, 0.36 * L, 0x14100e, { sx: 0.13 * L, sy: 0.16 * L, sz: 0.24 * L }, SEG); m.sph(0.5, 0, -0.03 * L, 0.38 * L, 0x2a0a10, { sx: 0.12 * L, sy: 0.1 * L, sz: 0.2 * L }, SEG2);
  const n = LO ? 8 : 14; for (let i = 0; i < n; i++) { const t = i / n, z = 0.24 * L - t * 0.74 * L; m.sph(0.5, 0, 0, z, 0x18120e, { sx: 0.05 * L * (1 - t * 0.85), sy: 0.07 * L * (1 - t * 0.85), sz: 0.08 * L }, 5); }
  m.sph(0.016 * L, 0, 0, -0.5 * L, 0xff5aa0, { fx: G(3.6) }, 5); for (const s of [-1, 1]) m.sph(0.008 * L, s * 0.05 * L, 0.06 * L, 0.46 * L, 0x9ab0ff, { fx: G(1) }, 3);
  anim(m, i0, (x, y, z) => [0.09 * L * sm(0.25 * L, -0.5 * L, z), 2 * PI * 0.9, 2 * PI * 1.3 / L]);
}, { L: 0.9, d: [1000, 3000], hab: 'open', floor: 1050, n: [1, 1], spd: 0.3, w: 0.8, glow: 1, mass: 0.15 });
sp('viper', 'Viperfish', (m) => fishM(m, 0.3, {
  h: 0.17, w: 0.12, back: 0x101820, belly: 0x1a2830, fin: 0x101418, tail: 'fork', dors: 0.6, beat: 2, eye: 0.06, pupil: 0x6ab0ff, eyeGlow: 0.6, dots: row(LO ? 5 : 9, -0.36, 0x4ab0ff, 0.022, 2.8),
  extra: (mm, L, Hh) => { for (const s of [-1, 1]) { mm.cone(0.008 * L, 0.12 * L, s * 0.025 * L, 0.04 * Hh, 0.47 * L, 0xf0f0e8, 3, { rx: -2.5 }); mm.cone(0.008 * L, 0.1 * L, s * 0.025 * L, -0.1 * Hh, 0.45 * L, 0xf0f0e8, 3, { rx: 2.3 }); } mm.cyl(0.004 * L, 0.004 * L, 0.2 * L, 0, 0.62 * Hh, 0.18 * L, 0x101418, 3, { rx: -0.5 }); mm.sph(0.018 * L, 0, 0.66 * Hh, 0.27 * L, 0x9ad8ff, { fx: G(3.2) }, 4); },
}), { L: 0.3, d: [500, 2200], hab: 'open', floor: 550, n: [1, 2], spd: 0.6, w: 1.4, glow: 1, mass: 0.2 });
sp('vampire', 'Vampire squid', (m) => {
  const L = 0.28, i0 = nv(m); m.sph(0.5, 0, 0, 0.06 * L, 0x3a0a14, { sx: 0.34 * L, sy: 0.34 * L, sz: 0.5 * L }, SEG);
  for (const s of [-1, 1]) { m.sph(0.5, s * 0.2 * L, 0, 0.22 * L, 0x4a0e1a, { sx: 0.22 * L, sy: 0.03 * L, sz: 0.12 * L }, 5); m.sph(0.045 * L, s * 0.14 * L, 0.05 * L, -0.07 * L, 0x60b8ff, { fx: G(1.6) }, 5); m.sph(0.03 * L, s * 0.18 * L, 0.02 * L, 0.18 * L, 0x90e0ff, { fx: G(3) }, 4); }
  const i1 = nv(m); m.cone(0.36 * L, 0.32 * L, 0, 0, -0.32 * L, 0x2a0610, SEG, { rx: H, open: true }); for (let i = 0; i < 8; i++) { const a = (i / 8) * 2 * PI; m.sph(0.018 * L, Math.cos(a) * 0.34 * L, Math.sin(a) * 0.34 * L, -0.46 * L, 0x8ae0ff, { fx: G(3) }, 3); }
  anim(m, i1, (x, y, z) => [0.08 * L * sm(-0.15 * L, -0.48 * L, z), 2 * PI * 0.5, PULSE]); void i0;
}, { L: 0.28, d: [600, 1500], hab: 'open', floor: 650, n: [1, 1], spd: 0.4, w: 1, glow: 1, mass: 0.3 });
sp('giantsquid', 'Giant squid', squid(12, 0xa83a2a, { mant: 0.18, arms: 0.16, tent: 0.62, eye: 0.42, eyeC: 0x0a0a10, beat: 0.25 }), { L: 12, d: [400, 1500], hab: 'open', floor: 500, n: [1, 1], spd: 0.08, w: 0.35, mass: 0.04 });
sp('dumbo', 'Dumbo octopus', (m) => {
  const L = 0.3, i0 = nv(m); m.sph(0.5, 0, 0.05 * L, 0, 0xffb0b8, { sx: 0.42 * L, sy: 0.5 * L, sz: 0.42 * L }, SEG); m.cone(0.36 * L, 0.36 * L, 0, -0.26 * L, 0, 0xff98a8, SEG, { rx: PI, open: true });
  for (const s of [-1, 1]) m.sph(0.04 * L, s * 0.16 * L, 0.06 * L, 0.15 * L, 0x101010, {}, 4);
  const i1 = nv(m); for (const s of [-1, 1]) m.sph(0.5, s * 0.28 * L, 0.2 * L, 0, 0xffb8c0, { sx: 0.2 * L, sy: 0.04 * L, sz: 0.14 * L, rz: s * 0.3 }, 5);
  anim(m, i1, (x) => [0.06 * L, 2 * PI * 0.6, FLAP]); anim(m, i0, (x, y) => (y < -0.1 * L ? [0.05 * L, 2 * PI * 0.3, PULSE] : null));
}, { L: 0.3, d: [1000, 4500], hab: 'bottom', floor: 1000, n: [1, 1], spd: 0.25, w: 0.8, mass: 0.4, hover: 1.5 });
// ---- abyss and trenches (4000 m +) ----
sp('seapig', 'Sea pig', (m) => {
  const L = 0.16, i0 = nv(m); m.sph(0.5, 0, 0.05 * L, 0, 0xffc0c8, { sx: 0.4 * L, sy: 0.36 * L, sz: L }, SEG); paint(m, i0, (x, y) => (y < 0.0 ? 0xe89aa8 : null));
  for (let i = 0; i < 5; i++) for (const s of [-1, 1]) m.cone(0.03 * L, 0.12 * L, s * 0.14 * L, -0.12 * L, 0.35 * L - i * 0.17 * L, 0xffd0d8, 4, { rx: PI });
  for (const s of [-1, 1]) m.cone(0.025 * L, 0.18 * L, s * 0.06 * L, 0.26 * L, 0.3 * L, 0xffd8e0, 4, { rz: -s * 0.3 });
}, { L: 0.16, d: [1000, 6000], hab: 'bottom', floor: 1000, n: [3, 8], spd: 0.05, w: 2.2, mass: 0.6 });
sp('tripod', 'Tripod fish', (m) => fishM(m, 0.32, {
  h: 0.14, w: 0.12, back: 0x30302a, belly: 0x504a40, fin: 0x404038, beat: 1, eye: 0.02, dors: 0.5, flex: 0.02,
  extra: (mm, L, Hh) => { for (const s of [-1, 1]) mm.cyl(0.004 * L, 0.003 * L, 1.1 * L, s * 0.05 * L, -0.55 * L, 0.05 * L, 0x605a50, 3, { rx: 0.25 }); mm.cyl(0.004 * L, 0.003 * L, 1.1 * L, 0, -0.5 * L, -0.5 * L, 0x605a50, 3, { rx: -0.5 }); for (const s of [-1, 1]) mm.cyl(0.003 * L, 0.002 * L, 0.7 * L, s * 0.1 * L, 0.3 * L, 0.45 * L, 0x605a50, 3, { rx: 0.7, rz: -s * 0.4 }); },
}), { L: 0.32, d: [1000, 5500], hab: 'bottom', floor: 1000, n: [1, 3], spd: 0.0, w: 1.6, mass: 0.3, hover: 0.36 });
sp('rattail', 'Rattail', (m) => {
  const L = 0.6, i0 = nv(m); m.sph(0.5, 0, 0, 0.3 * L, 0x6a6458, { sx: 0.13 * L, sy: 0.15 * L, sz: 0.3 * L }, SEG); for (const s of [-1, 1]) m.sph(0.035 * L, s * 0.05 * L, 0.03 * L, 0.38 * L, 0x203040, {}, 5);
  const n = LO ? 6 : 10; for (let i = 0; i < n; i++) { const t = i / n; m.sph(0.5, 0, 0, 0.15 * L - t * 0.62 * L, 0x5a5448, { sx: 0.08 * L * (1 - t * 0.9), sy: 0.1 * L * (1 - t * 0.9), sz: 0.09 * L }, 5); }
  fin(m, [0, 0.07 * L, 0.24 * L], [0, 0.07 * L, 0.14 * L], [0, 0.17 * L, 0.18 * L], 0x5a5448);
  anim(m, i0, (x, y, z) => [0.06 * L * sm(0.2 * L, -0.5 * L, z), 2 * PI * 0.8, 2 * PI * 1.2 / L]);
}, { L: 0.6, d: [800, 6000], hab: 'bottom', floor: 800, n: [1, 3], spd: 0.25, w: 1.2, mass: 0.25, hover: 0.6 });
sp('snailfish', 'Snailfish', (m) => {
  const L = 0.25, i0 = nv(m); m.sph(0.5, 0, 0, 0.2 * L, 0xffd8e0, { sx: 0.24 * L, sy: 0.24 * L, sz: 0.38 * L }, SEG); for (const s of [-1, 1]) m.sph(0.025 * L, s * 0.08 * L, 0.05 * L, 0.36 * L, 0x303040, {}, 4);
  const n = LO ? 5 : 8; for (let i = 0; i < n; i++) { const t = i / n; m.sph(0.5, 0, 0, 0.02 * L - t * 0.5 * L, 0xffe4ea, { sx: 0.14 * L * (1 - t * 0.8), sy: 0.18 * L * (1 - t * 0.7), sz: 0.1 * L }, 5); }
  fin(m, [0, 0.08 * L, 0.05 * L], [0, 0.0, -0.45 * L], [0, 0.14 * L, -0.3 * L], 0xffe8ee); fin(m, [0, -0.08 * L, 0.05 * L], [0, -0.14 * L, -0.3 * L], [0, 0.0, -0.45 * L], 0xffe8ee);
  anim(m, i0, (x, y, z) => [0.07 * L * sm(0.1 * L, -0.5 * L, z), 2 * PI * 1.2, 2 * PI / L]);
}, { L: 0.25, d: [6000, 8300], hab: 'bottom', floor: 6000, n: [2, 6], spd: 0.4, w: 2, mat: 't', mass: 0.3, hover: 0.8 });
const amphi = (L, col) => (m) => {
  const i0 = nv(m), n = 7; for (let i = 0; i < n; i++) { const t = i / (n - 1), a = -0.9 + t * 1.8, z = Math.sin(a) * 0.42 * L, y = Math.cos(a) * 0.18 * L - 0.1 * L; m.sph(0.5, 0, y, z, col, { sx: 0.2 * L, sy: 0.22 * L * (1 - Math.abs(t - 0.4) * 0.6), sz: 0.17 * L, rx: a }, 5); if (i > 0 && i < 6) for (const s of [-1, 1]) m.cyl(0.008 * L, 0.006 * L, 0.18 * L, s * 0.09 * L, y - 0.15 * L, z, mix(col, 0xffffff, 0.3), 3, { rz: s * 0.5 }); }
  for (const s of [-1, 1]) { m.cyl(0.006 * L, 0.004 * L, 0.35 * L, s * 0.05 * L, 0.05 * L, 0.55 * L, col, 3, { rx: 1.0 }); m.sph(0.03 * L, s * 0.06 * L, 0.02 * L, 0.42 * L, 0x202020, {}, 3); }
  anim(m, i0, (x, y, z) => [0.03 * L * sm(0, -0.4 * L, z), 2 * PI * 2, FLAP]);
};
sp('amphipod', 'Amphipod', amphi(0.06, 0xf0e4d0), { L: 0.06, d: [5000, 11000], hab: 'bottom', floor: 5500, n: [10, 22], spd: 1.5, w: 3, mass: 0.5, hover: 0.3, ball: 'amphiball' });
sp('superamphi', 'Supergiant amphipod', amphi(0.3, 0xffe8dc), { L: 0.3, d: [6000, 11000], hab: 'bottom', floor: 6000, n: [1, 3], spd: 0.6, w: 0.9, mass: 0.5, hover: 0.3 });
sp('hadalcuke', 'Hadal sea cucumber', (m) => { const L = 0.22, i0 = nv(m); m.sph(0.5, 0, 0.06 * L, 0, 0xffe0e8, { sx: 0.34 * L, sy: 0.3 * L, sz: L }, SEG); m.sph(0.5, 0, 0.06 * L, 0.02 * L, 0xc04060, { sx: 0.1 * L, sy: 0.12 * L, sz: 0.6 * L }, 5); anim(m, i0, () => [0.008 * L, 2 * PI * 0.2, PULSE]); }, { L: 0.22, d: [6000, 10500], hab: 'bottom', floor: 6000, n: [2, 6], spd: 0.03, w: 1.4, mat: 't', mass: 0.6 });

// ---- schools seen from far above: one entity for a whole school (the fish themselves are specks to a monster that big) ----
const ball = (key, name, of, n, R, o) => {
  const S = SPECIES[of];
  sp(key, name, (m) => {
    const ones = [of, ...(o.mix || [])].map((k) => { const one = new Model(); FEW = true; try { KINDS[SPECIES[k].kind].build(one); } finally { FEW = false; } return one; }), rng = new RNG(n * 7 + 3), fs = o.fs || 1;
    for (let i = 0; i < n; i++) { const u = rng.next(), v = rng.next(), r = R * Math.cbrt(rng.next()), th = Math.acos(2 * u - 1), ph = 2 * PI * v; appendXf(m, ones[i % ones.length], r * Math.sin(th) * Math.cos(ph), S.hab === 'bottom' ? Math.abs(r * Math.cos(th)) * 0.06 : r * Math.cos(th) * 0.55, r * Math.sin(th) * Math.sin(ph), rng.range(-0.25, 0.25), rng.range(0.8, 1.2) * fs); }
  }, { ...S, ...o, mix: undefined, fs: undefined, L: 2 * R, hover: S.hab === 'bottom' ? 0.03 : S.hover, n: [1, 1], spd: Math.max(0.02, (S.spd * S.L) / (2 * R) * 0.8), ball: null, school: S.kind, mass: (S.mass ?? 0.32) * 0.12 });
};
ball('reefball', 'Reef fish school', 'anthias', LO ? 18 : 34, 1.8, {});
ball('reefshoal', 'Reef fish shoal', 'anthias', LO ? 30 : 64, 7, { mix: ['chromis', 'tang', 'butterfly'], fs: 2.5, w: 4 });   /* a whole reef's fish seen from far: drawn 2.5x so they still show as a shimmer to a hero hundreds of metres tall (tier 1) */
ball('baitball', 'Bait ball', 'sardine', LO ? 22 : 46, 5, {});
ball('lanternball', 'Lanternfish swarm', 'lantern', LO ? 20 : 40, 6, {});
ball('lanternlayer', 'Deep scattering layer', 'lantern', LO ? 40 : 96, 24, { mix: ['hatchet'], fs: 5, w: 3 });   /* the twilight zone's living layer seen by a hero hundreds of metres tall: drawn 5x so its lights still read as a swarm */
ball('atollaball', 'Crown jelly swarm', 'atolla', LO ? 12 : 28, 10, { fs: 4, mat: 't', w: 2 });
ball('squidball', 'Squid shoal', 'squid', LO ? 7 : 12, 5, {});
ball('jellyball', 'Jellyfish bloom', 'moonjelly', LO ? 10 : 20, 3, { mat: 't' });
ball('amphiball', 'Amphipod swarm', 'amphipod', LO ? 24 : 48, 2, {});   /* swarms of thousands gather on bait in the trenches */
ball('pigball', 'Sea pig herd', 'seapig', LO ? 18 : 36, 8, {});   /* sea pigs graze the abyssal plain in herds of hundreds */
ball('snailball', 'Snailfish shoal', 'snailfish', LO ? 10 : 20, 2.5, {});

// ------------------------------------------------------------------------------------------------ scenery (not entities): geometries for js/sealife.js InstancedMeshes
const cor = {
  branch(m, col) { const rng = new RNG(11); const tip = mix(col, 0xffffff, 0.45); const grow = (x, y, z, a, b, len, r, d) => { const ex = x + Math.sin(a) * Math.cos(b) * len, ey = y + Math.cos(a) * len, ez = z + Math.sin(a) * Math.sin(b) * len; m.cyl(r * 0.7, r, len, (x + ex) / 2, (y + ey) / 2, (z + ez) / 2, d > 0 ? col : tip, 4, { rz: -a, ry: -b, open: true }); if (d > 0) for (let i = 0; i < (LO ? 2 : 3); i++) grow(ex, ey, ez, a * 0.6 + rng.range(0.3, 0.8), b + rng.range(-1.2, 1.2) + i * 2.1, len * 0.72, r * 0.7, d - 1); }; for (let i = 0; i < 5; i++) grow(0, 0, 0, rng.range(0.1, 0.6), i * 1.26, 0.22, 0.035, LO ? 1 : 2); },
  table(m, col) { m.cyl(0.05, 0.08, 0.35, 0, 0.17, 0, mix(col, 0x806050, 0.3), 5); const i0 = nv(m); for (const [R, y0, cx, s] of LO ? [[0.55, 0.38, 0.05, 1]] : [[0.55, 0.38, 0.05, 1], [0.36, 0.25, -0.12, 4]]) { const j = nv(m); m.cyl(R, R * 0.86, 0.05, cx, y0, 0, col, LO ? 11 : 22); rough(m, j, (x, y, z) => { const a = Math.atan2(z, x - cx), r = Math.hypot(x - cx, z), k = 1 + (0.13 * Math.sin(3 * a + s) + 0.09 * Math.sin(5 * a + 2 * s) + 0.06 * Math.sin(11 * a)); return [cx + (x - cx) * k, y + (r / R) * (0.035 * Math.sin(4 * a + s) + 0.03), z * k]; }); } paint(m, i0, (x, y, z) => (y > 0.4 && Math.sin(x * 40) * Math.sin(z * 40) > 0.3 ? mix(col, 0xffffff, 0.35) : null)); },
  brain(m, col) { const i0 = nv(m); m.sph(0.42, 0, 0.0, 0, col, { sy: 0.62 }, LO ? 8 : 14); rough(m, i0, (x, y, z) => { const k = 1 + 0.13 * lump(x, y, z, 6, 2); return [x * k, y * k, z * k]; }); paint(m, i0, (x, y, z) => (Math.sin(x * 22 + Math.sin(z * 17) * 2) > 0.25 ? mix(col, 0x302010, 0.35) : null)); },
  fan(m, col) { const i0 = nv(m), rng = new RNG(5), n = LO ? 7 : 12, tips = []; m.cyl(0.02, 0.03, 0.15, 0, 0.07, 0, col, 4); for (let i = 0; i < n; i++) { const a = -1.15 + (i / (n - 1)) * 2.3, l = rng.range(0.62, 0.9) * (1 - 0.25 * Math.abs(a)); tips.push([Math.sin(a) * l, 0.12 + Math.cos(a) * l, rng.range(-0.03, 0.03)]); m.box(0.014, l, 0.014, Math.sin(a) * l * 0.5, 0.12 + Math.cos(a) * l * 0.5, 0, col, { rz: -a }); } for (let i = 0; i < n - 1; i++) { const a = tips[i], b = tips[i + 1], mid = [(a[0] + b[0]) * 0.3, 0.12 + (a[1] + b[1] - 0.24) * 0.3, 0]; fin(m, [0, 0.12, 0], a, b, mix(col, i % 2 ? 0x000000 : 0xffffff, 0.18)); fin(m, mid, a, b, mix(col, 0xffffff, 0.08)); } anim(m, i0, (x, y) => [0.06 * y, 2 * PI * 0.25, SWAY]); },
  soft(m, col) { const i0 = nv(m), rng = new RNG(9); m.cyl(0.12, 0.15, 0.12, 0, 0.06, 0, mix(col, 0xffffff, 0.2), 6); for (let i = 0; i < (LO ? 9 : 18); i++) { const a = rng.range(0, 2 * PI), r = rng.range(0, 0.1), l = rng.range(0.18, 0.3), t = rng.range(0, 0.5); m.cone(0.018, l, Math.cos(a) * r + Math.cos(a) * Math.sin(t) * l * 0.5, 0.12 + Math.cos(t) * l * 0.5, Math.sin(a) * r + Math.sin(a) * Math.sin(t) * l * 0.5, col, 3, { rz: -t, ry: -a }); } anim(m, i0, (x, y) => [0.05 * Math.max(0, y - 0.1), 2 * PI * 0.4, SWAY]); },
  sponge(m, col) { const rng = new RNG(3); for (let i = 0; i < 4; i++) { const a = i * 1.7, r = i ? 0.12 : 0, h = rng.range(0.35, 0.7); m.cyl(0.07, 0.06, h, Math.cos(a) * r, h / 2, Math.sin(a) * r, col, 6, { open: true }); m.cyl(0.055, 0.055, 0.02, Math.cos(a) * r, h - 0.02, Math.sin(a) * r, mix(col, 0x000000, 0.6), 6); } },
  barrel(m, col) { m.cyl(0.38, 0.28, 0.8, 0, 0.4, 0, col, LO ? 8 : 12, { open: true }); m.cyl(0.33, 0.33, 0.02, 0, 0.78, 0, mix(col, 0x000000, 0.65), 10); },
  cwc(m, col) { const rng = new RNG(21); const tip = mix(col, 0xffffff, 0.5); for (let i = 0; i < (LO ? 6 : 12); i++) { const a = rng.range(0, 2 * PI), t = rng.range(0.1, 0.9), l = rng.range(0.25, 0.5); m.cyl(0.012, 0.025, l, Math.cos(a) * Math.sin(t) * l * 0.5, Math.cos(t) * l * 0.5, Math.sin(a) * Math.sin(t) * l * 0.5, col, 4, { rz: -t, ry: -a }); m.sph(0.03, Math.cos(a) * Math.sin(t) * l, Math.cos(t) * l, Math.sin(a) * Math.sin(t) * l, tip, {}, 4); } },
};
function rock(m, s, col, seed) { const rng = new RNG(seed), i0 = nv(m); m._add(new THREE.IcosahedronGeometry(0.5 * s, LO ? 1 : 2), 0, 0.2 * s, 0, col, { sx: rng.range(0.8, 1.4), sy: rng.range(0.5, 0.8), sz: rng.range(0.8, 1.3) }); m._add(new THREE.IcosahedronGeometry(0.35 * s, 1), 0.3 * s, 0.15 * s, -0.1 * s, col, { sy: 0.6 }); rough(m, i0, (x, y, z) => { const q = lump(x / s, y / s, z / s, 5, seed) * 0.2 + lump(x / s, y / s, z / s, 11, seed + 3) * 0.09, k = 1 + q; return [x * k, y * k, z * k]; }); paint(m, i0, (x, y) => (y > 0.32 * s ? mix(col, 0x4a6a2a, 0.45) : null)); }
function kelp(m) {   /* giant kelp: a holdfast, a few stipes leaning up to the light, a long golden blade at every node, a canopy spread at the top */
  const i0 = nv(m), H0 = 12, ns = LO ? 2 : 3, n = LO ? 6 : 8, rng = new RNG(19); m.sph(0.25, 0, 0.05, 0, 0x4a3a18, { sy: 0.4 }, 4);
  for (let k = 0; k < ns; k++) { const lx = rng.range(-0.6, 0.6), lz = rng.range(-0.6, 0.6), hk = H0 * rng.range(0.85, 1.05);
    for (let i = 0; i < n; i++) { const t = i / n, y = t * hk, x = lx * t + Math.sin(i * 0.9 + k) * 0.12, z = lz * t + Math.cos(i * 0.7 + k) * 0.12; m.cyl(0.03, 0.035, hk / n + 0.05, x, y + hk / n / 2, z, 0x6a5420, 3);
      for (const s of [-1, 1]) { const a = k * 1.7 + i * 2.4 + (s > 0 ? 0 : PI), dx = Math.cos(a), dz = Math.sin(a), L = rng.range(0.9, 1.3), W = 0.2, c = i % 2 ? 0xd0a838 : 0xb8922c, b0 = [x + dx * 0.06, y + 0.2, z + dz * 0.06], mL = [x + dx * L * 0.45 - dz * W, y + 0.2 + L * 0.55, z + dz * L * 0.45 + dx * W], mR = [x + dx * L * 0.45 + dz * W, y + 0.2 + L * 0.5, z + dz * L * 0.45 - dx * W], tp = [x + dx * L * 0.8, y + 0.2 + L * 1.05, z + dz * L * 0.8]; fin(m, b0, mL, mR, c); fin(m, mL, tp, mR, c); } }
    for (let i = 0; i < 3; i++) { const a = k * 2.1 + i * 2.1, x = lx, z = lz; fin(m, [x, hk, z], [x + Math.cos(a) * 1.6, hk + 0.08, z + Math.sin(a) * 1.6], [x + Math.cos(a + 0.35) * 1.1, hk + 0.05, z + Math.sin(a + 0.35) * 1.1], 0xd0b048); } }
  anim(m, i0, (x, y) => [0.07 * y, 2 * PI * 0.12, SWAY]); }
function grass(m) { const i0 = nv(m), rng = new RNG(4); for (let i = 0; i < (LO ? 5 : 8); i++) { const a = rng.range(0, 2 * PI), r = rng.range(0, 0.08), h = rng.range(0.3, 0.5), x = Math.cos(a) * r, z = Math.sin(a) * r; fin(m, [x - 0.012, 0, z], [x + 0.012, 0, z], [x + rng.range(-0.06, 0.06), h, z + rng.range(-0.06, 0.06)], i % 2 ? 0x4a9a3a : 0x3a8a40); } anim(m, i0, (x, y) => [0.35 * y, 2 * PI * 0.3, SWAY]); }
function anemone(m, col) { const i0 = nv(m), rng = new RNG(8); m.cyl(0.14, 0.16, 0.14, 0, 0.07, 0, mix(col, 0x402020, 0.4), 8); for (let i = 0; i < (LO ? 14 : 28); i++) { const a = rng.range(0, 2 * PI), r = rng.range(0.02, 0.13), t = rng.range(0.2, 0.9), l = rng.range(0.12, 0.2); m.cone(0.012, l, Math.cos(a) * (r + Math.sin(t) * l * 0.5), 0.14 + Math.cos(t) * l * 0.5, Math.sin(a) * (r + Math.sin(t) * l * 0.5), mix(col, 0xffffff, 0.3), 3, { rz: -t, ry: -a }); } anim(m, i0, (x, y) => [0.08 * Math.max(0, y - 0.13), 2 * PI * 0.5, SWAY]); }
function glassSponge(m) { const i0 = nv(m); m.cyl(0.09, 0.03, 0.7, 0, 0.35, 0, 0xf0ece0, LO ? 6 : 10, { open: true }); m.cyl(0.095, 0.095, 0.02, 0, 0.7, 0, 0xfaf6ee, 10, { open: true }); for (let i = 0; i < (LO ? 3 : 6); i++) m.cyl(0.004, 0.004, 0.45, 0, 0.35, 0, 0xffffff, 3, { ry: i, rz: 0.15 }); paint(m, i0, (x, y, z) => (Math.sin(y * 60) * Math.sin(Math.atan2(z, x) * 8) > 0.5 ? 0xffffff : null)); }
function cloudSponge(m) { const rng = new RNG(31); for (let i = 0; i < 6; i++) m.sph(rng.range(0.3, 0.55), rng.range(-0.5, 0.5), rng.range(0.25, 0.6), rng.range(-0.5, 0.5), 0xece4d0, { sy: 0.8 }, LO ? 6 : 8); }
function seapen(m) { const i0 = nv(m); m.cyl(0.012, 0.016, 0.5, 0, 0.25, 0, 0xe8a060, 4); for (let i = 0; i < 9; i++) for (const s of [-1, 1]) fin(m, [0, 0.25 + i * 0.03, 0], [s * 0.12, 0.3 + i * 0.03, 0], [s * 0.1, 0.26 + i * 0.03, 0.01], 0xffb878, { fx: G(0.5) }); anim(m, i0, (x, y) => [0.08 * y, 2 * PI * 0.2, SWAY]); }
function crinoid(m) { const i0 = nv(m); m.cyl(0.012, 0.015, 0.8, 0, 0.4, 0, 0xd8c8a0, 4); for (let i = 0; i < (LO ? 5 : 10); i++) { const a = (i / 10) * 2 * PI; m.cyl(0.006, 0.004, 0.3, Math.cos(a) * 0.12, 0.88, Math.sin(a) * 0.12, 0xf0d890, 3, { rz: -1.0, ry: -a }); } anim(m, i0, (x, y) => [0.08 * Math.max(0, y - 0.5), 2 * PI * 0.3, SWAY]); }
function chimney(m) { const rng = new RNG(17); let y = 0, r = 0.9; for (let i = 0; i < 6; i++) { const h = rng.range(0.9, 1.6), i0 = nv(m); m.cyl(r * 0.82, r, h, rng.range(-0.08, 0.08), y + h / 2, rng.range(-0.08, 0.08), 0x2a2420, 7); paint(m, i0, (x, yy, z) => (Math.sin(yy * 9 + Math.atan2(z, x) * 3) > 0.6 ? 0xb87a2a : Math.sin(yy * 5) > 0.7 ? 0x6a4020 : null)); y += h * 0.95; r *= 0.8; } m.cyl(r * 0.6, r * 0.7, 0.1, 0, y, 0, 0xff8a2a, 6, { fx: G(2.2) }); m.sph(r * 0.5, 0, y + 0.05, 0, 0xffb050, { sy: 0.3, fx: G(3) }, 5); for (let i = 0; i < 3; i++) m.cyl(0.25, 0.4, 1.2, Math.cos(i * 2) * 0.9, 0.6, Math.sin(i * 2) * 0.9, 0x3a3028, 6); }
function tubeworms(m) { const i0 = nv(m), rng = new RNG(23); for (let i = 0; i < (LO ? 8 : 16); i++) { const a = rng.range(0, 2 * PI), r = rng.range(0, 0.35), h = rng.range(0.8, 1.6), x = Math.cos(a) * r, z = Math.sin(a) * r; m.cyl(0.03, 0.035, h, x, h / 2, z, 0xf2ece0, 5); m.sph(0.06, x, h + 0.05, z, 0xe8102a, { sy: 1.6 }, 5); } m.cyl(0.6, 0.7, 0.08, 0, 0.04, 0, 0xe8e0c8, 10); anim(m, i0, (x, y) => [0.04 * y, 2 * PI * 0.4, SWAY]); }
function whalebones(m) { const L = 22; m.sph(0.5, 0, 0.7, 0.42 * L, 0xe8e0c8, { sx: 2.4, sy: 1.3, sz: 5 }, LO ? 7 : 10); for (let i = 0; i < (LO ? 26 : 44); i++) { const z = 0.32 * L - (i / 44) * 0.82 * L; m.box(0.32, 0.36, 0.3, 0, 0.32, z, 0xece4cc, { ry: i * 0.07 }); if (i < 20 && i % 2 === 0) for (const s of [-1, 1]) m.cyl(0.07, 0.05, 2.6, s * 1.0, 0.95, z, 0xe4dcc0, 4, { rz: s * 0.9 }); } const rng = new RNG(41); for (let i = 0; i < 14; i++) m.cyl(rng.range(0.6, 1.4), rng.range(0.6, 1.4), 0.03, rng.range(-3, 3), 0.02, rng.range(-0.5, 0.5) * L, i % 3 ? 0xf2f0e8 : 0xe08a3a, 8); for (let i = 0; i < 30; i++) m.sph(0.08, rng.range(-1, 1), 0.4 + rng.range(0, 0.4), rng.range(-0.3, 0.4) * L, 0xff4060, { sy: 1.5 }, 4); }
function nodules(m) { const rng = new RNG(51); for (let i = 0; i < (LO ? 8 : 16); i++) m.ico(rng.range(0.04, 0.09), rng.range(-0.8, 0.8), 0.02, rng.range(-0.8, 0.8), 0x2a2620, { sy: 0.6 }); for (let i = 0; i < 3; i++) { const x = rng.range(-0.6, 0.6), z = rng.range(-0.6, 0.6); for (let k = 0; k < 5; k++) { const a = (k / 5) * 2 * PI; m.box(0.012, 0.006, 0.22, x + Math.cos(a) * 0.11, 0.01, z + Math.sin(a) * 0.11, 0xe8d0b0, { ry: -a + H }); } m.cyl(0.03, 0.03, 0.01, x, 0.01, z, 0xf0d8b8, 5); } for (let i = 0; i < 2; i++) m.sph(0.1, rng.range(-0.6, 0.6), 0.03, rng.range(-0.6, 0.6), 0xd8ccb0, { sy: 0.4 }, 6); }
function tract(m, pal, seed, flat, o = {}) { const rng = new RNG(seed), i0 = nv(m); if (o.base !== false) m.cyl(1, 1, 0.01, 0, 0.0, 0, pal[0], LO ? 12 : 18);   /* o.base false: no round base disc (a hard-edged circle reads as a sunken island from above) */ const n = o.n || (LO ? 12 : 26), sr = o.s || [0.08, 0.2], cl = o.cl || 0, cs = []; for (let c = 0; c < cl; c++) { const a = rng.range(0, 2 * PI), r = Math.sqrt(rng.next()) * 0.75; cs.push(Math.cos(a) * r, Math.sin(a) * r); }
  for (let i = 0; i < n; i++) { let x, z; if (cl) { const c = (i % cl) * 2, a = rng.range(0, 2 * PI), r = Math.sqrt(rng.next()) * 0.22; x = cs[c] + Math.cos(a) * r; z = cs[c + 1] + Math.sin(a) * r; } else { const a = rng.range(0, 2 * PI), r = Math.sqrt(rng.next()) * 0.92; x = Math.cos(a) * r; z = Math.sin(a) * r; } const s = rng.range(sr[0], sr[1]); m.sph(s, x, 0.005, z, pal[1 + (i % (pal.length - 1))], { sy: flat }, 5); } paint(m, i0, (x, y, z) => (Math.hypot(x, z) > 0.98 ? null : null)); }

/** the head of a patch reef: dead coral rock, steep at the rim and uneven on top, with a radius of 1. headY: its height at (x, z), so that js/sealife.js can set corals on it */
export function headY(x, z) { const r = x * x + z * z; return r >= 1 ? -0.42 : Math.pow(1 - r, 0.42) * (0.34 + 0.15 * lump(x, 0, z, 3.1, 4) + 0.05 * lump(x, 0, z, 8.3, 1)) - 0.42 * Math.pow(r, 7); }   /* the rim goes deep into the sand: the bed slopes */
function head(m) {
  const i0 = nv(m), g = new THREE.RingGeometry(0.02, 1, LO ? 14 : 30, LO ? 4 : 9); g.rotateX(-Math.PI / 2); m._add(g, 0, 0, 0, 0x9a9080, {});
  rough(m, i0, (x, y, z) => { const r = Math.hypot(x, z), a = Math.atan2(z, x), e = 1 + 0.12 * Math.sin(3 * a + 1) + 0.08 * Math.sin(5 * a) + 0.05 * Math.sin(9 * a + 2), q = Math.pow(r, 0.6) /* more rings at the steep rim */, k = r > 1e-4 ? q / r : 1; return [x * k * (1 + (e - 1) * r * r), headY(x * k, z * k), z * k * (1 + (e - 1) * r * r)]; });
  paint(m, i0, (x, y, z) => { if (Math.hypot(x, z) > 0.93) return 0xcfc4a2 /* sand lies against the foot */; const p = lump(x, y, z, 6.1, 2), q = lump(x, y, z, 9.7, 5); return p > 0.3 ? 0xa8707c /* pink crust */ : q > 0.35 ? 0x9a8a4c : p < -0.4 ? 0x5c6440 : q < -0.4 ? 0xb8b0a0 : null; });
}
const geo = (fn) => { const m = new Model(); m.fx = Z0; fn(m); return m; };
/** the scenery pieces: key -> { m (Model), cap, zone data } (sizes in m; js/sealife.js turns each family into an InstancedMesh) */
export function sceneryModels() {
  const C = {};
  const add = (key, m, o) => { C[key] = { key, m, ...o }; };
  // sunlit zone: reefs (warm), kelp (cool), sea grass, rocks; mesophotic sponges and fans
  add('branch', geo((m) => cor.branch(m, 0xffffff)), { tint: [0xff6aa0, 0xb070ff, 0x5ad0ff, 0xffa040, 0xa0e050, 0xff5050] });
  add('table', geo((m) => cor.table(m, 0xffffff)), { tint: [0xc8a070, 0x8ad0a0, 0xd890c0, 0xa0b0ff] });
  add('brain', geo((m) => cor.brain(m, 0xffffff)), { tint: [0xd8c070, 0x9ad070, 0xe0a0a0, 0x80c0c0] });
  add('fan', geo((m) => cor.fan(m, 0xffffff)), { tint: [0xc040c0, 0xff4060, 0xffc030, 0x8a50ff] });
  add('soft', geo((m) => { anemone(m, 0xffffff); }), { tint: [0x7affc0, 0xff80d0, 0xb0a0ff, 0xffe080, 0x80ffff] });
  add('sponge', geo((m) => { cor.sponge(m, 0xffffff); }), { tint: [0xff8040, 0xffd030, 0xa040ff, 0xff4080, 0x40a0ff] });
  add('barrel', geo((m) => cor.barrel(m, 0xffffff)), { tint: [0xa05a40, 0xc07040, 0x8a4a60] });
  add('kelp', geo(kelp), { tint: [0xffffff, 0xe8f0c8, 0xd0c8a0] });
  add('grass', geo(grass), { tint: [0xffffff, 0xd8f0b0, 0xc0e0a0] });
  add('rock', geo((m) => rock(m, 1, 0x8a8478, 7)), { tint: [0xffffff, 0xd8d0c0, 0xb0b8b8, 0xc8b8a0] });
  add('stone', geo((m) => { const i0 = nv(m); m._add(new THREE.IcosahedronGeometry(0.5, 1), 0, 0.12, 0, 0x968c7c, { sx: 1.2, sy: 0.6 }); rough(m, i0, (x, y, z) => { const k = 1 + 0.28 * lump(x, y, z, 5, 3); return [x * k, y * k, z * k]; }); }), { tint: [0xffffff, 0xd8c8c0, 0xc8d0b8] });   /* rubble */
  add('head', geo(head), { tint: [0xffffff, 0xe8dccc, 0xd8e0d0] });
  // twilight: cold-water coral mounds; midnight / abyss: glass sponges, sea pens, crinoids, nodules and brittle stars; vents and whale falls
  add('cwc', geo((m) => cor.cwc(m, 0xffffff)), { tint: [0xfff4e8, 0xffd8b8, 0xffb898] });
  add('glass', geo(glassSponge), { tint: [0xffffff, 0xf0f0e0] });
  add('cloud', geo(cloudSponge), { tint: [0xffffff, 0xf8eedd] });
  add('seapen', geo(seapen), { tint: [0xffffff, 0xffd0c0, 0xffe0a0] });
  add('crinoid', geo(crinoid), { tint: [0xffffff, 0xffe0e0, 0xe0e8ff] });
  add('nodules', geo(nodules), { tint: [0xffffff] });
  add('chimney', geo(chimney), { tint: [0xffffff, 0xe8d8c8] });
  add('tubeworm', geo(tubeworms), { tint: [0xffffff] });
  add('bones', geo(whalebones), { tint: [0xffffff] });
  // far above: whole reef tracts and kelp canopies as patches (a unit disc, scaled per instance)
  add('reeftract', geo((m) => tract(m, [0xecdcaa, 0xf08a78, 0xe8a860, 0xb88ad8, 0x6cc8b8, 0x98c868, 0xf4e6c8, 0xd86a8a], 3, 0.5, { n: LO ? 30 : 70, s: [0.025, 0.07], cl: 7, base: false })), { tint: [0xffffff, 0xfff0e8, 0xf0fff4] });   /* a shallow reef seen from far: bright sand with coral heads in clumps */
  add('cwctract', geo((m) => tract(m, [0x7a6e60, 0xf4ece0, 0xf0a070, 0xe8d8c8, 0xffc0a0], 7, 0.3, { n: LO ? 18 : 34, s: [0.06, 0.16], base: false })), { tint: [0xffffff, 0xf0e8e0] });   /* cold-water coral mounds: the reefs of the twilight zone, kilometres long */
  add('canopy', geo((m) => tract(m, [0x4a3a18, 0x5e4a1c, 0x6a5420, 0x54461a], 5, 0.1, { n: LO ? 18 : 40, s: [0.05, 0.14], cl: 6, base: false })), { tint: [0xffffff, 0xe8dcc0] });   /* kelp canopy: brown fronds in clumps, under the surface, seen from below */
  // clusters for a monster tens to hundreds of metres tall: a coral head, a kelp grove, a vent field as one instance each
  const P = (k) => C[k].m, rng = new RNG(77), pick = (a) => a[Math.floor(rng.next() * a.length)];
  const clu = (key, fn) => add(key, geo(fn), { tint: [0xffffff, 0xf4f0ff, 0xfff4ec] });
  const disc = (R) => { const a = rng.range(0, 2 * PI), r = R * Math.sqrt(rng.next()); return [Math.cos(a) * r, Math.sin(a) * r]; };
  clu('bommie', (m) => { appendXf(m, P('rock'), 0, -0.6, 0, 0, 4.2, 0, 0xc8c0b0); for (let i = 0; i < (LO ? 12 : 24); i++) { const [x, z] = disc(4.2), k = pick(['branch', 'branch', 'table', 'brain', 'brain', 'fan', 'soft', 'sponge']), h = 1.3 * (1 - (x * x + z * z) / 22); appendXf(m, P(k), x, Math.max(0, h), z, rng.range(0, 2 * PI), rng.range(0.8, 1.9), 0, pick(C[k].tint)); } });
  clu('grove', (m) => { for (let i = 0; i < (LO ? 6 : 11); i++) { const [x, z] = disc(4); appendXf(m, P('kelp'), x, 0, z, rng.range(0, 2 * PI), rng.range(0.85, 1.05)); } for (let i = 0; i < 3; i++) { const [x, z] = disc(4); appendXf(m, P('rock'), x, 0, z, rng.range(0, 6), rng.range(0.6, 1.4)); } });
  clu('meadow', (m) => { for (let i = 0; i < (LO ? 24 : 50); i++) { const [x, z] = disc(4.5); appendXf(m, P('grass'), x, 0, z, rng.range(0, 6), rng.range(1, 1.8), 0, pick(C.grass.tint)); } });
  clu('garden', (m) => { appendXf(m, P('rock'), 0, -0.3, 0, 0, 2.4); for (let i = 0; i < (LO ? 7 : 14); i++) { const [x, z] = disc(4.5), k = pick(['sponge', 'barrel', 'fan', 'fan', 'soft']); appendXf(m, P(k), x, 0, z, rng.range(0, 6), rng.range(0.8, 1.8), 0, pick(C[k].tint)); } });
  clu('mound', (m) => { appendXf(m, P('rock'), 0, -0.8, 0, 0, 5, 0, 0x8a8a88); for (let i = 0; i < (LO ? 10 : 22); i++) { const [x, z] = disc(4.6), h = 1.6 * (1 - (x * x + z * z) / 22); appendXf(m, P('cwc'), x, Math.max(0, h), z, rng.range(0, 6), rng.range(0.9, 2.2), 0, pick(C.cwc.tint)); } });
  clu('deepgarden', (m) => { for (let i = 0; i < (LO ? 6 : 11); i++) { const [x, z] = disc(6), k = pick(['glass', 'glass', 'cloud', 'crinoid', 'seapen', 'nodules']); appendXf(m, P(k), x, 0, z, rng.range(0, 6), rng.range(0.8, 1.6)); } });
  clu('ventfield', (m) => { for (let i = 0; i < 6; i++) { const [x, z] = disc(10); appendXf(m, P('chimney'), x, 0, z, rng.range(0, 6), rng.range(0.6, 1.7)); } for (let i = 0; i < (LO ? 6 : 12); i++) { const [x, z] = disc(12); appendXf(m, P('tubeworm'), x, 0, z, rng.range(0, 6), rng.range(0.8, 1.6)); } });
  return C;
}
