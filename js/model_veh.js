// ---- MODELS ---- road vehicles: lofted bodies (hood, screen, cabin with pillars, boot), wheels with hubs in dark arches, bumpers, lamps, mirrors.
// Forward is +x, up +y, width along z (the kinds use yawOff = -PI / 2 as before). Lamp positions follow the table in trafficViz.js (it draws the lit lenses over them).
import * as THREE from 'three';
import { fxc, LO } from './model_fx.js';
import { PR, SURF, printFx } from './print.js';   /* CITY LIFE */

const TC = new THREE.Color();

const PI2 = Math.PI / 2;
export const V = { GLASS: 0x2a3b4e, TIRE: 0x131315, DARK: 0x1a1b1f, HUB: 0xc3c8cf, HEAD: 0xfff4cf, TAIL: 0xd81f1f, AMBER: 0xf2a21a, PLATE: 0xeeeee6 };
const N0 = fxc(0, 0), GL = fxc(0, 2), CH = fxc(0, 3), LP = fxc(0, 4);

/** one wheel pair on an axle at x: tyres (axis along z), hub discs on the outer faces, dark arch behind them on the body side (zb = half width of the body there) */
export function axle(m, x, r, zb, lo, o = {}) { wheels(m, [[x, r]], zb, lo, { w: o.w || r * 0.62, inn: -(o.out ?? 0.03), big: r > 0.45, well: false });
  if (!lo && o.arch !== false) for (const s of [-1, 1]) { const za = s * (zb + 0.006), ar = r * 1.24, k = 8; for (let i = 0; i < k; i++) { const a = -0.12 + i / k * (Math.PI + 0.24), b = -0.12 + (i + 1) / k * (Math.PI + 0.24), A = [x + Math.cos(a) * ar, r + Math.sin(a) * ar, za], B = [x + Math.cos(b) * ar, r + Math.sin(b) * ar, za], C = [x, r * 0.9, za]; if (s > 0) m.tri(C, A, B, 0x0e0e10, { fx: N0 }); else m.tri(C, B, A, 0x0e0e10, { fx: N0 }); } }   /* wheel arch: a dark half disc on the body side */
}

/** lofted body. S = stations [{ x, yb, belt, roof (0 = no cabin here), w, wr, p (the segment starting here is a pillar), solid (no side glass in the segment starting here), deck (top of the segment is a dark load bed) }]
 *  o: { col, fx (paint), lo, roofCol, side: fn(x) -> colour or null (two-tone side panels) } */
export function hull(m, S, o = {}) {
  const col = o.col ?? 0xffffff, PF = o.fx || fxc(1, 1), lo = !!o.lo;
  const secs = S.map((s) => {
    const w = s.w, cab = s.roof > 0, R3 = cab ? [s.roof - 0.05, s.wr ?? w * 0.8] : [s.belt + 0.02, w * 0.9], R4 = cab ? [s.roof, (s.wr ?? w * 0.8) * 0.74] : [s.belt + 0.04, w * 0.55];
    const R = [[s.yb, w * 0.86], [s.yb + 0.11, w], [s.belt, w], R3, R4];
    return { x: s.x, pts: [...R, ...R.slice().reverse().map((p) => [p[0], -p[1]])] };
  });
  const paint = (i, j) => {
    const A = S[i], B = S[i + 1], cA = A.roof > 0, cB = B.roof > 0, screen = cA !== cB, mid = (A.x + B.x) / 2, sc = (o.side && o.side(mid)) || null;
    if (j === 9) return lo ? null : [V.DARK, N0];
    if (j === 0 || j === 8) return [sc ? sc[0] : col, sc ? sc[1] : PF, 0.7];
    if (j === 1 || j === 7) return sc ? [sc[0], sc[1]] : [col, PF];
    if (j === 2 || j === 6) return (cA && cB && !A.p && !A.solid) || (screen && !A.solid && !B.solidEnd) ? [V.GLASS, GL] : (cA || cB) ? [o.roofCol ?? col, o.roofCol != null ? fxc(0, 1) : PF] : [col, PF];
    if (j === 3 || j === 5) return cA || cB ? [o.roofCol ?? col, o.roofCol != null ? fxc(0, 1) : PF, 0.92] : [col, PF, 0.96];
    if (A.deck) return [0x25262a, N0];
    return screen ? [V.GLASS, GL, 1.25] : cA ? [o.roofCol ?? col, o.roofCol != null ? fxc(0, 1) : PF] : [col, PF];
  };
  m.loft(secs, paint, () => [col, PF, 0.9]);
}

const lamps = (m, xf, xr, y, zs, wz, o = {}) => {   // head (front) and tail (rear) lamps as thin lit boxes
  for (const s of [-1, 1]) {
    if (o.lo) {   // cheap variant: one lit quad each
      const h = (o.hh ?? 0.13) / 2, t = (o.th ?? 0.11) / 2, z = s * zs, tz = s * (o.tz ?? zs), ty = o.ty ?? y, a = xf + 0.03, b = xr - 0.03;
      m.quad([a, y - h, z + wz / 2], [a, y - h, z - wz / 2], [a, y + h, z - wz / 2], [a, y + h, z + wz / 2], V.HEAD, { fx: LP });
      m.quad([b, ty - t, tz - wz / 2], [b, ty - t, tz + wz / 2], [b, ty + t, tz + wz / 2], [b, ty + t, tz - wz / 2], V.TAIL, { fx: LP }); continue;
    }
    m.box(0.05, o.hh ?? 0.13, wz, xf, y, s * zs, V.HEAD, { fx: LP });
    m.box(0.05, o.th ?? 0.11, wz, xr, o.ty ?? y, s * (o.tz ?? zs), V.TAIL, { fx: LP });
  }
};
const trim = (m, L, W, y, lo, o = {}) => {   // bumpers, grille, plates, mirrors
  if (lo) return; const xf = L / 2, bw = W * 0.94;
  m.box(0.14, 0.17, bw, xf - 0.03, y, 0, o.bump ?? 0x2a2b30, { fx: N0 }); m.box(0.14, 0.17, bw, -xf + 0.03, y, 0, o.bump ?? 0x2a2b30, { fx: N0 });
  if (lo) return;
  m.box(0.04, 0.16, W * 0.38, xf + 0.012, y + 0.2, 0, 0x101114, { fx: N0 });                       // grille
  m.box(0.02, 0.11, 0.36, xf + 0.045, y, 0, V.PLATE, { fx: N0 }); m.box(0.02, 0.11, 0.36, -xf - 0.045, y + 0.03, 0, V.PLATE, { fx: N0 });
  if (o.mirror) for (const s of [-1, 1]) m.box(0.1, 0.09, 0.14, o.mirror[0], o.mirror[1], s * (W / 2 + 0.06), o.mirrorCol ?? 0x1a1b1f, { fx: N0 });
};

const st = (x, yb, belt, roof, w, wr, f) => ({ x, yb, belt, roof: roof || 0, w, wr, ...(f || {}) });
// ---- CITY LIFE ---- car bodies as curved shells. A car is five curves over its length (belt line, roof line, half width, sill, how far the cabin leans in), cut into stations; round each station runs a
// section of up to 19 points. The wheel arches are real cut-outs with a dark well behind them, the glass sits flush, normals are smooth except over hard edges, and the panel lines come from a printed
// sheet (print.js). The far model (used beyond some 40 m, and on phones) is the same curves with fewer cuts, so nothing jumps when one takes over from the other.
const curve = (P, x) => { if (x <= P[0][0]) return P[0][1]; for (let i = 1; i < P.length; i++) if (x <= P[i][0]) { const [a, ya] = P[i - 1], [b, yb] = P[i], t = (x - a) / (b - a || 1), k = P[i][2] ? t * t * (3 - 2 * t) : t; return ya + (yb - ya) * k; } return P[P.length - 1][1]; };
const PAINT = fxc(1, 1), WELL = 0x0b0b0d;
/** B: { L, wheels: [[x, r], ...], belt, roof (0 outside the cabin), wid, sill, lean, screen: [x0, x1] front glass, rear: [x0, x1] back glass, pillars: [[x0, x1]], solid: [[x0, x1]] no side glass there, art (region of print.js), col, fx, roofCol, side(x) } */
export function shell(m, B, lo) {
  const h = B.L / 2, plain = LO, XS = new Set(), add = (x) => { if (x > -h - 1e-6 && x < h + 1e-6) XS.add(Math.round(x * 1000) / 1000); };
  add(-h); add(h); if (!lo) { for (const d of [0.05, 0.16, 0.34]) { add(-h + d); add(h - d); } } else { add(-h + 0.12); add(h - 0.12); }
  for (const c of [B.roof, B.belt]) for (const q of c) if (!lo || q[3] !== 1) add(q[0]); for (const c of [B.pillars || [], B.solid || []]) for (const q of c) { add(q[0]); if (!lo || c === B.solid) add(q[1]); }
  if (!lo) for (const [x, r] of B.wheels) for (const k of [-1.2, -1.08, -0.72, 0, 0.72, 1.08, 1.2]) add(x + k * r);
  let xs = [...XS].sort((a, b) => a - b); xs = xs.filter((x, i) => !i || x - xs[i - 1] > 0.018);
  const arch = (x) => { let y = 0; if (!lo) for (const [c, r] of B.wheels) { const d = Math.abs(x - c), R = r * 1.2; if (d < R) y = Math.max(y, r * 0.98 + Math.sqrt(R * R - d * d) * 1.0); } return y; };
  const S = xs.map((x) => {
    const w = curve(B.wid, x), b = curve(B.belt, x), rf = x < B.roof[0][0] - 1e-6 || x > B.roof[B.roof.length - 1][0] + 1e-6 ? 0 : curve(B.roof, x), y0 = curve(B.sill, x), a = arch(x), cab = rf > b + 0.012, wr = w * curve(B.lean, x), y1 = Math.max(y0, a), mid = y0 + (b - y0) * 0.52;
    const P = lo ? [[y0, w * 0.9], [mid, w], [b, w * 0.965]] : [[y1, w * (a > y0 ? 0.985 : 0.93)], [Math.max(y0 + 0.07, y1 + 0.012), w * 0.985], [Math.max(mid, y1 + 0.03), w], [Math.max(b - 0.1, y1 + 0.05), w * 0.992], [b, w * 0.955]];
    const rh = cab ? rf : b + 0.03, dy = rh - b, q = cab ? wr : w * 0.93, q2 = cab ? wr : w * 0.93;
    if (lo) P.push([b + dy * 0.93, cab ? q : w * 0.9], [rh, (cab ? q : w) * 0.6]); else P.push([b + Math.min(0.015, dy * 0.2), cab ? w * 0.93 : w * 0.93], [b + dy * 0.9, q2], [b + dy * 0.985, q * 0.9], [rh + 0.012, q * 0.5], [rh + 0.02, 0]);
    return { x, cab, b, y0, P };
  });
  const np = S[0].P.length, ring = lo ? np * 2 : np * 2 - 1, pt = (s, k) => (k < np ? [s.x, s.P[k][0], s.P[k][1]] : (() => { const j = ring - 1 - k; return [s.x, s.P[j][0], -s.P[j][1]]; })());
  const within = (L, x) => (L || []).some((q) => x > q[0] - 1e-6 && x < q[1] + 1e-6), GB = lo ? 2 : 5, GT = lo ? 3 : 6, SH = GT + 1;   /* GB .. GB + 1: the side glass; GT ..: the screens and the roof */
  const F = [];   /* faces: [corner points, normal, paint] */
  for (let i = 0; i + 1 < S.length; i++) {
    const A = S[i], C = S[i + 1], mx = (A.x + C.x) / 2, cab = A.cab || C.cab, slope = A.cab !== C.cab || within([B.screen, B.rear], mx), roofC = B.roofCol, sc = B.side && B.side(mx);
    for (let k = 0; k < ring; k++) {
      const k2 = (k + 1) % ring, hk = k < np - (lo ? 0 : 1) ? k : ring - 2 - k; let col = B.col ?? 0xffffff, fx = B.fx || PAINT, sh = 1, art = 0; const under = k === ring - 1;
      if (under) { col = WELL; fx = N0; if (lo) continue; }
      else if (!cab) { if (k === np - 1 && lo) sh = 1; art = hk < (lo ? 2 : 4) ? 1 : 0; }
      else if (hk === GB || (!lo && hk === GB - 1)) { if (hk === GB - 1) { col = 0x18191c; fx = N0; } else if (within(B.solid, mx)) { sh = 0.97; if (roofC != null) { col = roofC; fx = fxc(0, 1); } } else if (within(B.pillars, mx)) { col = 0x101114; fx = fxc(0, 1); } else { col = V.GLASS; fx = GL; } }
      else if (hk >= GT || (lo && k === np - 1)) { if (slope && !within(B.solid, mx) && (lo || hk >= GT + 0)) { if (hk === GT && !lo) { if (roofC != null) { col = roofC; fx = fxc(0, 1); } } else { col = V.GLASS; fx = GL; sh = 1.15; } } else if (roofC != null) { col = roofC; fx = fxc(0, 1); } }
      else art = 1;
      if (art && sc) { col = sc[0]; fx = sc[1]; }
      const p = [pt(A, k), pt(C, k), pt(C, k2), pt(A, k2)]; F.push({ p, i, k, col, fx, sh, art: art && B.art && !plain && !sc ? 1 : 0, under });
    }
  }
  const nor = (p) => { const u = [p[2][0] - p[0][0], p[2][1] - p[0][1], p[2][2] - p[0][2]], v = [p[3][0] - p[1][0], p[3][1] - p[1][1], p[3][2] - p[1][2]]; const n = [u[1] * v[2] - u[2] * v[1], u[2] * v[0] - u[0] * v[2], u[0] * v[1] - u[1] * v[0]], l = Math.hypot(...n) || 1; return n.map((q) => q / l); };
  const key = (q) => `${Math.round(q[0] * 500)},${Math.round(q[1] * 500)},${Math.round(q[2] * 500)}`, V0 = new Map();
  for (const f of F) { f.n = nor(f.p); const c = [0, 1, 2].map((a) => (f.p[0][a] + f.p[1][a] + f.p[2][a] + f.p[3][a]) / 4), o = [c[0] * 0.05, c[1] - 0.7, c[2]]; if (f.under ? f.n[1] > 0 : f.n[0] * o[0] + f.n[1] * o[1] + f.n[2] * o[2] < 0) { f.p = [f.p[0], f.p[3], f.p[2], f.p[1]]; f.n = f.n.map((q) => -q); } for (const q of f.p) { const k = key(q); let L = V0.get(k); if (!L) V0.set(k, (L = [])); L.push(f.n); } }
  const col = (c, s) => { TC.set(c); return [TC.r * s, TC.g * s, TC.b * s]; }, R = B.art;
  for (const f of F) { const C = col(f.col, f.sh), v = f.p.map((q) => { let n = [0, 0, 0]; for (const g of V0.get(key(q))) if (g[0] * f.n[0] + g[1] * f.n[1] + g[2] * f.n[2] > 0.74) { n[0] += g[0]; n[1] += g[1]; n[2] += g[2]; } const l = Math.hypot(...n) || 1; const b = curve(B.belt, q[0]), fx = f.art ? printFx(R, q[0] / B.L + 0.5, Math.min(1, q[1] / b), SURF.printPaint, f.fx[0] % 4) : f.fx; return { q, n: n.map((a) => a / l), fx }; });
    for (const k of [0, 1, 2, 0, 2, 3]) { const { q, n, fx } = v[k]; m.p.push(q[0], q[1], q[2]); m.n.push(n[0], n[1], n[2]); m.c.push(C[0], C[1], C[2]); m.f.push(fx[0], fx[1], fx[2], fx[3]); } }
  for (const e of [0, S.length - 1]) { const s = S[e], sg = e ? 1 : -1, reg = !plain && B.art ? (e ? PR.face : PR.tailf) : null, y0 = s.P[0][0], y1 = s.b, W = curve(B.wid, s.x), C = col(B.col ?? 0xffffff, 0.98);   /* nose and tail */
    const P = []; for (let k = 0; k < ring; k++) P.push(pt(s, k)); const c0 = [s.x, (y0 + y1) / 2, 0]; for (let k = 0; k < ring; k++) { let a = P[k], b = P[(k + 1) % ring]; if (sg < 0) [a, b] = [b, a]; const T = sg > 0 ? [c0, b, a] : [c0, b, a]; const n = (T[1][1] - c0[1]) * (T[2][2] - c0[2]) - (T[1][2] - c0[2]) * (T[2][1] - c0[1]); if (n * sg < 0) { const t = T[1]; T[1] = T[2]; T[2] = t; }
      for (const q of T) { const fx = reg ? printFx(reg, 0.5 - sg * q[2] / (2 * W), (q[1] - y0) / (y1 - y0), SURF.printPaint, (B.fx || PAINT)[0] % 4) : B.fx || PAINT; m.p.push(q[0], q[1], q[2]); m.n.push(sg, 0, 0); m.c.push(C[0], C[1], C[2]); m.f.push(fx[0], fx[1], fx[2], fx[3]); } } }
}
/** four wheels: tread, a printed face that turns as the car rolls (surf 23), a dark well behind it. Far away: an eight-sided disc */
export function wheels(m, W, zb, lo, o = {}) {
  const n = lo ? 10 : 22, w = o.w || 0.21, inn = o.inn ?? 0.012, big = o.big ? -1 : 1;
  for (const [x, r] of W) for (const s of [-1, 1]) {
    const z1 = s * (zb - inn), z0 = z1 - s * w; for (let i = 0; i < n; i++) { const a = i / n * 6.2832, b = (i + 1) / n * 6.2832, ca = Math.cos(a), sa = Math.sin(a), cb = Math.cos(b), sb = Math.sin(b), A = [x + ca * r, r + sa * r, z1], C = [x + cb * r, r + sb * r, z1];
      if (!lo || i >= n / 2) { const D = [x + ca * r, r + sa * r, z0], E = [x + cb * r, r + sb * r, z0]; if (s > 0) m.quad(D, E, C, A, 0x1a1a1c, { fx: N0 }); else m.quad(A, C, E, D, 0x1a1a1c, { fx: N0 }); }
      const O = [x, r, z1], f0 = m.f.length; if (LO) { if (s > 0) m.tri(O, A, C, i & 1 ? 0x2a2a2d : 0x1c1c1f, { fx: N0 }); else m.tri(O, C, A, i & 1 ? 0x2a2a2d : 0x1c1c1f, { fx: N0 }); continue; }
      if (s > 0) m.tri(O, A, C, 0xffffff); else m.tri(O, C, A, 0xffffff); const q = s > 0 ? [[0, 0], [ca, sa], [cb, sb]] : [[0, 0], [cb, sb], [ca, sa]]; if (m.f.length - f0 === 12) for (let k = 0; k < 3; k++) { m.f[f0 + k * 4] = 4 * SURF.wheel; m.f[f0 + k * 4 + 1] = big * r; m.f[f0 + k * 4 + 2] = q[k][0]; m.f[f0 + k * 4 + 3] = q[k][1]; } }
    if (!lo && o.well !== false) { const R = r * 1.17, zw = z1 - s * 0.02; for (let i = 0; i < 6; i++) { const a = i / 6 * Math.PI, b = (i + 1) / 6 * Math.PI, A = [x + Math.cos(a) * R, r + Math.sin(a) * R, zw], C = [x + Math.cos(b) * R, r + Math.sin(b) * R, zw], D = [A[0], A[1], z0 - s * 0.1], E = [C[0], C[1], z0 - s * 0.1]; m.quad(A, D, E, C, WELL, { fx: N0 }); m.quad(A, C, E, D, WELL, { fx: N0 }); m.tri([x, r * 0.7, D[2]], D, E, WELL, { fx: N0 }); m.tri([x, r * 0.7, D[2]], E, D, WELL, { fx: N0 }); } }
  }
}
/** a printed panel: middle, half sizes a (across) and b (up), normal axis 'x' | 'z' and its sign */
export const panel = (m, R, cx, cy, cz, w, h, ax, sg, o = {}) => { const f0 = m.f.length, u = ax === 'z' ? [sg * w / 2, 0, 0] : [0, 0, -sg * w / 2], P = [[-1, -1], [1, -1], [1, 1], [-1, 1]].map(([a, b]) => [cx + u[0] * a, cy + b * h / 2, cz + u[2] * a]); m.quad(P[0], P[1], P[2], P[3], o.col ?? 0xffffff, { fx: N0 }); if (LO) return;
  [[0, 0], [1, 0], [1, 1], [0, 0], [1, 1], [0, 1]].forEach(([a, b], k) => { const q = printFx(R, a, b, o.surf ?? SURF.print, o.tint || 0); for (let e = 0; e < 4; e++) m.f[f0 + k * 4 + e] = q[e]; }); };
/** lamps, plates, mirrors, wipers, aerial. o: { y, ty, zs, w, h } */
const carKit = (m, L, W, lo, o) => {
  const xf = L / 2, w = W / 2; for (const s of [-1, 1]) {
    const z = s * o.zs, hw = o.w / 2, hh = o.h / 2, y = o.y, wrap = 0.16, zi = z - s * hw, zo = z + s * hw;   /* a lens that follows the corner round to the side */
    const lens = (x, sx, yy, h2, col, X) => { const a = [x, yy - h2, zi], b = [x - sx * 0.02, yy - h2, zo], c = [x - sx * 0.02, yy + h2, zo], d = [x - sx * 0.015, yy + h2, zi], e = [x - sx * X, yy - h2 * 0.7, s * (w - 0.012)], f = [x - sx * X, yy + h2, s * (w - 0.012)]; if (s * sx > 0) { m.quad(b, a, d, c, col, { fx: LP }); if (!lo) m.quad(e, b, c, f, col, { fx: LP, shade: 0.8 }); } else { m.quad(a, b, c, d, col, { fx: LP }); if (!lo) m.quad(b, e, f, c, col, { fx: LP, shade: 0.8 }); } };
    lens(xf + 0.022, 1, y, hh, V.HEAD, wrap); lens(-xf - 0.022, -1, o.ty ?? y, hh * 0.9, V.TAIL, wrap);
    if (!lo && o.mirror) { m.box(0.09, 0.1, 0.16, o.mirror[0], o.mirror[1], s * (w + 0.09), o.mCol ?? 0xffffff, { fx: o.mCol != null ? N0 : PAINT }); m.box(0.012, 0.08, 0.13, o.mirror[0] - 0.05, o.mirror[1], s * (w + 0.09), 0xaab4bc, { fx: CH }); m.box(0.05, 0.03, 0.08, o.mirror[0], o.mirror[1] - 0.05, s * (w + 0.0), 0x17181b, { fx: N0 }); }
  }
  if (lo) return; panel(m, PR.plate, xf + 0.03, o.py ?? 0.44, 0, 0.46, 0.115, 'x', 1); panel(m, PR.plate, -xf - 0.026, (o.py ?? 0.44) + 0.12, 0, 0.46, 0.115, 'x', -1);
  if (o.wipe) for (const z of [-0.36, 0.22]) m.box(0.42, 0.012, 0.02, o.wipe[0], o.wipe[1], z, 0x0c0c0e, { rz: o.wipe[2], ry: 0.25, fx: N0 }); if (o.aerial) m.cyl(0.006, 0.01, 0.4, o.aerial[0], o.aerial[1] + 0.18, 0.3, 0x111113, 3, { rz: 0.5, open: true, fx: N0 });
};
const SEDAN = (L, W, top) => { const h = L / 2, w = W / 2, k = L / 4.3; return { L, wheels: [[-1.36 * k, 0.325], [1.38 * k, 0.325]], art: PR.sedan,
  belt: [[-h, 0.8], [-h + 0.1, 0.93, 1], [-1.45 * k, 0.99, 0, 1], [-0.4 * k, 0.955, 0, 1], [0.6 * k, 0.93, 0, 1], [1.12 * k, 0.885], [1.75 * k, 0.79, 1, 1], [h - 0.1, 0.72, 0, 1], [h, 0.6]],
  roof: [[-1.62 * k, 0.9], [-0.98 * k, top - 0.09, 0], [-0.62 * k, top - 0.015, 1, 1], [-0.1 * k, top, 0], [0.3 * k, top - 0.05, 1], [1.12 * k, 0.86, 0]], screen: [0.3 * k, 1.12 * k], rear: [-1.62 * k, -0.98 * k],
  wid: [[-h, w * 0.8], [-h + 0.16, w * 0.93, 1], [-h + 0.6, w, 1], [h - 0.8, w], [h - 0.2, w * 0.92, 1], [h, w * 0.74, 1]], sill: [[-h, 0.36], [-h + 0.5, 0.2, 1], [h - 0.6, 0.18], [h, 0.27, 1]], lean: [[-h, 0.8], [0, 0.78], [h, 0.8]], pillars: [[-0.1 * k, 0.0], [-1.08 * k, -0.98 * k]] }; };
/** saloon, 4.3 m: also the taxi and the police car */
export function sedan(m, lo, o = {}) {
  const L = o.L || 4.3, W = o.W || 1.8, k = L / 4.3, B = { ...SEDAN(L, W, o.top || 1.45), col: o.col, fx: o.fx, roofCol: o.roofCol, side: o.side }; shell(m, B, lo); wheels(m, B.wheels, W / 2, lo);
  carKit(m, L, W, lo, { y: 0.62, ty: 0.76, zs: o.ls ?? 0.5, w: 0.36, h: 0.13, mirror: [0.92 * k, 0.99], mCol: o.col != null ? 0x17181b : null, wipe: [0.98 * k, 0.945, -0.62], aerial: [-0.75 * k, 1.42] });
}
/** hatchback, 3.9 m */
export function hatch(m, lo, o = {}) {
  const L = 3.9, W = 1.74, h = L / 2, w = W / 2, B = { L, wheels: [[-1.22, 0.31], [1.22, 0.31]], art: PR.hatch, col: o.col, fx: o.fx,
    belt: [[-h, 0.84], [-h + 0.06, 0.97, 1], [-1.0, 0.985, 0, 1], [0.5, 0.93, 0, 1], [1.0, 0.89], [1.55, 0.8, 1, 1], [h - 0.08, 0.7, 0, 1], [h, 0.58]], roof: [[-h + 0.03, 0.94], [-1.5, 1.4, 0], [-1.1, 1.47, 1, 1], [-0.2, 1.5, 0], [0.24, 1.45, 1], [1.02, 0.87, 0]], screen: [0.24, 1.02], rear: [-h, -1.5],
    wid: [[-h, w * 0.84], [-h + 0.2, w * 0.96, 1], [-h + 0.6, w, 1], [h - 0.75, w], [h - 0.2, w * 0.92, 1], [h, w * 0.72, 1]], sill: [[-h, 0.38], [-h + 0.4, 0.2, 1], [h - 0.5, 0.18], [h, 0.27, 1]], lean: [[-h, 0.76], [0, 0.79], [h, 0.8]], pillars: [[-0.24, -0.13], [-1.24, -1.02]] };
  shell(m, B, lo); wheels(m, B.wheels, w, lo); carKit(m, L, W, lo, { y: 0.63, ty: 0.84, zs: 0.52, w: 0.32, h: 0.15, mirror: [0.82, 0.99], wipe: [0.88, 0.955, -0.63], aerial: [-1.0, 1.46] });
}
/** SUV, 4.6 m */
export function suv(m, lo, o = {}) {
  const L = 4.6, W = 1.92, h = L / 2, w = W / 2, B = { L, wheels: [[-1.42, 0.375], [1.44, 0.375]], art: PR.suv, col: o.col, fx: o.fx,
    belt: [[-h, 0.96], [-h + 0.07, 1.1, 1], [-1.4, 1.12, 0, 1], [0.6, 1.08, 0, 1], [1.2, 1.05], [1.85, 0.99, 1, 1], [h - 0.08, 0.9, 0, 1], [h, 0.74]], roof: [[-h + 0.04, 1.06], [-1.98, 1.7, 0], [-1.6, 1.77, 1, 1], [-0.2, 1.8, 0], [0.4, 1.75, 1], [1.22, 1.03, 0]], screen: [0.4, 1.22], rear: [-h, -1.98],
    wid: [[-h, w * 0.86], [-h + 0.2, w * 0.97, 1], [-h + 0.6, w, 1], [h - 0.75, w], [h - 0.2, w * 0.94, 1], [h, w * 0.8, 1]], sill: [[-h, 0.46], [-h + 0.4, 0.28, 1], [h - 0.5, 0.27], [h, 0.38, 1]], lean: [[-h, 0.8], [0, 0.83], [h, 0.84]], pillars: [[-0.12, 0.0], [-1.28, -1.14]] };
  shell(m, B, lo); wheels(m, B.wheels, w, lo, { w: 0.24 }); carKit(m, L, W, lo, { y: 0.84, ty: 0.98, zs: 0.6, w: 0.34, h: 0.15, mirror: [0.98, 1.17], wipe: [1.05, 1.13, -0.7], py: 0.56 });
  if (!lo) for (const s of [-1, 1]) m.box(2.2, 0.035, 0.04, -0.75, 1.82, s * w * 0.7, 0x2a2b30, { fx: CH });   // roof rails
}
/** pickup, 5.2 m: cab + open load bed */
export function pickup(m, lo, o = {}) {
  const L = 5.2, W = 1.94, h = L / 2, w = W / 2, B = { L, wheels: [[-1.62, 0.39], [1.62, 0.39]], art: PR.pickup, col: o.col, fx: o.fx,
    belt: [[-h, 0.98], [-h + 0.05, 1.08, 1], [-0.6, 1.1, 0], [0.9, 1.08, 0, 1], [1.46, 1.05], [2.1, 0.99, 1, 1], [h - 0.08, 0.92, 0, 1], [h, 0.76]], roof: [[-0.62, 1.1], [-0.48, 1.68, 0], [-0.3, 1.74, 1], [0.4, 1.76, 0, 1], [0.78, 1.71, 1], [1.48, 1.03, 0]], screen: [0.78, 1.48], rear: [-0.62, -0.48],
    wid: [[-h, w * 0.93], [-h + 0.12, w, 1], [h - 0.75, w], [h - 0.2, w * 0.95, 1], [h, w * 0.82, 1]], sill: [[-h, 0.5], [-h + 0.3, 0.32, 1], [h - 0.5, 0.3], [h, 0.4, 1]], lean: [[-h, 0.8], [0, 0.83], [h, 0.84]], pillars: [[-0.48, -0.36], [0.3, 0.4]] };
  shell(m, B, lo); m.box(1.86, 0.02, W - 0.3, -1.6, 1.125, 0, 0x141517, { fx: N0 }); if (!lo) { for (const s of [-1, 1]) m.box(1.96, 0.07, 0.09, -1.58, 1.14, s * (w - 0.1), 0x1a1b1e, { fx: N0 }); m.box(0.5, 0.26, 0.42, -1.1, 1.25, 0.4, 0x9a7a4a, { ry: 0.3, fx: N0 }); m.box(0.9, 0.09, 0.4, -1.75, 1.17, -0.35, 0xb08a5a, { ry: -0.15, fx: N0 }); m.cyl(0.05, 0.05, 1.6, -1.6, 1.2, 0.05, 0x8a8f96, 6, { rz: PI2, fx: CH }); }
  wheels(m, B.wheels, w, lo, { w: 0.25 }); carKit(m, L, W, lo, { y: 0.84, ty: 0.92, zs: 0.62, w: 0.32, h: 0.16, mirror: [1.24, 1.16], wipe: [1.32, 1.13, -0.72], py: 0.58 });
}
/** panel van, 5.4 m */
export function van(m, lo, o = {}) {
  const L = 5.4, W = 2.0, h = L / 2, w = W / 2, B = { L, wheels: [[-1.72, 0.36], [1.74, 0.36]], art: PR.van && null, col: o.col, fx: o.fx,
    belt: [[-h, 1.05], [-h + 0.05, 1.12, 0], [1.0, 1.12, 0], [1.9, 1.1], [2.3, 1.02, 1], [h - 0.08, 0.9, 0, 1], [h, 0.7]], roof: [[-h + 0.001, 2.08], [-h + 0.12, 2.16, 1], [1.2, 2.18, 0], [1.42, 2.12, 1], [2.32, 1.02, 0]], screen: [1.42, 2.32], rear: [-9, -9],
    wid: [[-h, w * 0.95], [-h + 0.1, w, 1], [h - 0.75, w], [h - 0.2, w * 0.94, 1], [h, w * 0.78, 1]], sill: [[-h, 0.42], [-h + 0.2, 0.28, 1], [h - 0.5, 0.26], [h, 0.36, 1]], lean: [[-h, 0.9], [h, 0.88]], pillars: [[0.92, 1.02]], solid: [[-h, 0.92]] };
  shell(m, B, lo); for (const s of [-1, 1]) { const f0 = m.f.length; const yb = 0.52, y1 = 1.115, y2 = 1.96, z0 = w * 0.998 + 0.006, zt = w * 0.905 + 0.006, xa = -h + 0.14, xb = 0.86, pf = (x, y) => printFx(PR.van, s > 0 ? (x - xa) / (xb - xa) : (xb - x) / (xb - xa), (y - yb) / (y2 - yb), SURF.printPaint, 1);
    for (const [ya, za, yc, zc] of [[yb, z0, y1, w * 0.985 + 0.008], [y1, w * 0.985 + 0.008, y2, zt]]) { if (LO) break; const xm = [[xa, ya, s * za], [xb, ya, s * za], [xb, yc, s * zc], [xa, yc, s * zc]], ord = s > 0 ? [0, 1, 2, 0, 2, 3] : [0, 2, 1, 0, 3, 2], n0 = m.f.length; for (let t = 0; t < 2; t++) m.tri(xm[ord[t * 3]], xm[ord[t * 3 + 1]], xm[ord[t * 3 + 2]], 0xffffff, { fx: PAINT }); ord.forEach((q, k) => { const F = pf(xm[q][0], xm[q][1]); for (let e = 0; e < 4; e++) m.f[n0 + k * 4 + e] = F[e]; }); } }
  if (!lo) { for (const s of [-1, 1]) { m.box(0.02, 0.5, 0.6, -h - 0.008, 1.62, s * 0.4, V.GLASS, { fx: GL }); m.box(0.02, 1.3, 0.02, 0.9, 1.2, s * (w + 0.002), 0x15161a, { fx: N0 }); m.box(0.02, 0.86, 0.02, 1.86, 0.78, s * (w + 0.002), 0x15161a, { fx: N0 }); m.box(0.12, 0.03, 0.02, 1.05, 1.02, s * (w + 0.008), 0x1a1b1f, { fx: N0 }); } m.box(0.02, 1.5, 0.03, -h - 0.006, 1.3, 0, 0x15161a, { fx: N0 }); m.box(0.12, 0.14, W * 0.92, h - 0.02, 0.45, 0, 0x202125, { fx: N0 }); m.box(0.1, 0.14, W * 0.94, -h, 0.46, 0, 0x202125, { fx: N0 }); m.box(0.03, 0.14, 0.86, h + 0.002, 0.76, 0, 0x101114, { fx: N0 }); }
  wheels(m, B.wheels, w, lo, { w: 0.23 }); carKit(m, L, W, lo, { y: 0.86, ty: 1.0, zs: 0.66, w: 0.3, h: 0.2, mirror: [1.95, 1.28], mCol: 0x17181b, wipe: [2.12, 1.24, -0.88], py: 0.5 });
}
export function taxi(m, lo) {
  sedan(m, lo); m.box(0.2, 0.15, 0.56, -0.2, 1.54, 0, 0xfff2a8, { fx: LP }); m.box(0.24, 0.03, 0.62, -0.2, 1.47, 0, 0x17181b, { fx: N0 });
  if (!lo) for (let i = 0; i < 12; i++) for (const s of [-1, 1]) for (let j = 0; j < 2; j++) if ((i + j) & 1) m.box(0.1, 0.06, 0.006, -0.55 + i * 0.1, 0.6 + j * 0.06, s * 0.902, 0x141416, { fx: N0 });   // checker band on the doors
}
export function police(m, lo) {
  const L = 4.5, W = 1.9, WH = [0xf0f2f3, fxc(0, 1)]; sedan(m, lo, { L, W, col: 0x14161a, fx: fxc(0, 1), roofCol: 0xf0f2f3, ls: 0.52, side: (x) => (x > -1.1 && x < 1.02 ? WH : null) });
  m.box(0.3, 0.05, 1.24, -0.225, 1.49, 0, 0x22252a, { fx: N0 }); m.box(0.28, 0.1, 0.52, -0.225, 1.56, 0.34, 0xff3030, { fx: LP }); m.box(0.28, 0.1, 0.52, -0.225, 1.56, -0.34, 0x3a6aff, { fx: LP });
  if (!lo) { for (const z of [-0.34, 0.34]) m.box(0.06, 0.44, 0.05, L / 2 + 0.09, 0.55, z, 0x16181c, { fx: N0 }); for (const y of [0.5, 0.72]) m.box(0.05, 0.05, 1.05, L / 2 + 0.1, y, 0, 0x16181c, { fx: N0 }); for (const s of [-1, 1]) { m.box(2.1, 0.1, 0.006, -0.04, 0.7, s * (W / 2 + 0.003), 0x1b3f8f, { fx: N0 }); for (const x of [-0.045]) m.box(0.012, 0.6, 0.008, x, 0.62, s * (W / 2 + 0.003), 0x16181c, { fx: N0 }); } }   // push bar, stripe, door line
}
export function jeep(m, lo) {
  const L = 4.4, W = 2.0, w = W / 2, wr = w * 0.9, yb = 0.4, top = 1.9;
  const S = [st(-L / 2, 0.5, 1.15, 0, w * 0.97), st(-2.1, yb, 1.15, top - 0.02, w, wr, { solid: 1 }), st(-0.3, yb, 1.15, top, w, wr), st(0.5, yb, 1.15, top - 0.02, w, wr), st(0.85, yb, 1.13, 0, w), st(L / 2, 0.5, 1.02, 0, w * 0.97)];
  hull(m, S, { lo, roofCol: 0x3a4a2c });
  axle(m, -1.4, 0.42, w, lo, { hub: 0x5a6a3f }); axle(m, 1.4, 0.42, w, lo, { hub: 0x5a6a3f });
  lamps(m, L / 2, -L / 2, 0.81, 0.55, 0.37, { lo }); trim(m, L, W, 0.6, lo, { bump: 0x2a3322 });
  if (!lo) m.cyl(0.42, 0.42, 0.22, -L / 2 - 0.13, 1.0, 0, V.TIRE, 8, { rz: PI2, fx: N0 });   // spare wheel
}

// ---------- big vehicles ----------
export function bus(m, lo) {
  const L = 11.5, W = 2.55, w = W / 2, wr = w * 0.96, yb = 0.42, top = 3.28, belt = 1.55, S = [];
  S.push(st(-L / 2, 0.55, belt, top - 0.12, w * 0.97, wr * 0.97, { solid: 1 }), st(-L / 2 + 0.12, yb, belt, top, w, wr, { p: 1 }));
  const n = lo ? 3 : 7, x0 = -L / 2 + 0.5, x1 = L / 2 - 1.5, dx = (x1 - x0) / n;
  for (let i = 0; i < n; i++) { S.push(st(x0 + i * dx, yb, belt, top, w, wr)); S.push(st(x0 + (i + 1) * dx - 0.16, yb, belt, top, w, wr, { p: 1 })); }
  S.push(st(x1, yb, belt * 0.8, top, w, wr), st(L / 2 - 0.5, yb, belt * 0.72, top - 0.04, w, wr), st(L / 2 - 0.08, yb + 0.05, belt * 0.72, 0, w * 0.97), st(L / 2, 0.6, 1.0, 0, w * 0.9));
  hull(m, S, { lo, roofCol: 0xe9ebee });
  m.box(L * 0.9, 0.12, W + 0.012, -0.2, 1.06, 0, 0x2b2d33, { fx: N0 });   // waist band
  if (!lo) { m.box(1.9, 0.26, 1.2, L / 2 - 1.2, top + 0.1, 0, 0xd8dade, { fx: N0 }); m.box(0.04, 0.3, 1.5, L / 2 - 0.02, 2.95, 0, 0x101114, { fx: N0 }); m.box(0.03, 0.2, 1.2, L / 2, 2.95, 0, 0xffb52e, { fx: LP }); for (const s of [1]) for (const x of [L / 2 - 1.55, -0.9]) m.box(0.9, 1.9, 0.02, x, 1.5, s * (w + 0.008), 0x24262b, { fx: N0 }); }   // roof unit, route sign, doors
  axle(m, -3.6, 0.55, w, lo, { w: 0.36 }); axle(m, 3.4, 0.55, w, lo, { w: 0.36 });
  for (const s of [-1, 1]) { m.box(0.05, 0.2, 0.36, L / 2 + 0.005, 0.8, s * 0.95, V.HEAD, { fx: LP }); m.box(0.05, 0.2, 0.36, -L / 2 - 0.005, 1.0, s * 1.0, V.TAIL, { fx: LP }); }
  m.box(0.16, 0.24, W * 0.96, L / 2 - 0.03, 0.52, 0, 0x2a2b30, { fx: N0 }); m.box(0.16, 0.24, W * 0.96, -L / 2 + 0.03, 0.52, 0, 0x2a2b30, { fx: N0 });
  for (const s of [-1, 1]) panel(m, PR.adbus, -1.9, 1.0, s * (w + 0.014), 3.6, 0.86, 'z', s);
  if (!lo) for (const s of [-1, 1]) m.box(0.1, 0.3, 0.16, L / 2 - 0.25, 2.3, s * (w + 0.12), 0x1a1b1f, { fx: N0 });
}
/** cab of a truck / fire engine / ambulance: nose at x = xf, back at xb */
function cab(m, xb, xf, W, yb, belt, top, lo, o = {}) {
  if (!LO) { const L = xf - xb, h = L / 2, w = W / 2, p0 = m.p.length, hd = o.hood ? L * 0.3 : 0.1, sl = o.hood ? L * 0.3 : 0.34;   /* CITY LIFE: the same curved shell as the cars */
    shell(m, { L, wheels: o.wheel ? [[o.wheel[0] - (xf + xb) / 2, o.wheel[1]]] : [], col: o.col, fx: o.fx, roofCol: o.roofCol, belt: o.hood ? [[-h, belt], [h - hd, belt], [h - hd * 0.3, belt - 0.12, 1], [h - 0.08, belt - 0.24, 0], [h, belt - 0.42]] : [[-h, belt], [h - hd, belt], [h, belt - 0.12, 1]],
      roof: [[-h + 0.001, top - 0.05], [-h + 0.12, top, 1], [h - hd - sl - 0.2, top, 0], [h - hd - sl, top - 0.06, 1], [h - hd * (o.hood ? 1 : 0.35), belt - 0.02, 0]], screen: [h - hd - sl, h], rear: [-9, -9], wid: [[-h, w], [h - 0.35, w], [h, w * 0.93, 1]], sill: [[-h, yb], [h - 0.2, yb], [h, yb + 0.05]], lean: [[-h, 0.95], [h, 0.93]],
      pillars: [[-h, -h + L * 0.2], [h - hd - sl - L * 0.06, h - hd - sl]] }, lo); const mx = (xf + xb) / 2; for (let i = p0; i < m.p.length; i += 3) m.p[i] += mx;
    if (!lo) for (const s of [-1, 1]) { const xd = xf - hd - sl - 0.02, z = s * (w + 0.004); m.box(0.02, belt - yb - 0.1, 0.012, xd + 0.1, (belt + yb) / 2, z, 0x101113, { fx: N0 }); m.box(0.02, belt - yb - 0.1, 0.012, xb + L * 0.16, (belt + yb) / 2, z, 0x101113, { fx: N0 }); m.box(0.14, 0.035, 0.03, xb + L * 0.26, belt - 0.16, z, 0x1b1c20, { fx: CH }); m.box(0.4, 0.08, 0.2, xf - hd - sl * 0.6, yb - 0.02, s * (w - 0.08), 0x1c1d20, { fx: N0 }); }
    if (!lo) { m.box(0.05, 0.06, W * 0.7, xf + 0.012, belt - (o.hood ? 0.5 : 0.24), 0, 0x141518, { fx: N0 }); panel(m, PR.grille, xf + 0.012, (belt + yb) / 2 - (o.hood ? 0.12 : 0.05), 0, W * 0.52, (belt - yb) * 0.34, 'x', 1); panel(m, PR.plate, xf + 0.1, yb - 0.04, 0, 0.5, 0.12, 'x', 1); } return; }
  const w = W / 2, wr = w * 0.92, d = xf - xb;
  const S = [st(xb, yb, belt, top, w, wr, { p: 1 }), st(xb + d * 0.16, yb, belt, top, w, wr), st(xf - d * (o.hood ? 0.62 : 0.4), yb, belt, top, w, wr, { p: lo ? 0 : 1 }), st(xf - d * (o.hood ? 0.56 : 0.34), yb, belt, top - 0.03, w, wr)];
  if (o.hood) S.push(st(xf - d * 0.36, yb, belt - 0.02, 0, w), st(xf - 0.1, yb, belt - 0.12, 0, w), st(xf, yb + 0.12, belt - 0.3, 0, w * 0.94));
  else S.push(st(xf - 0.06, yb, belt - 0.04, 0, w), st(xf, yb + 0.1, belt - 0.32, 0, w * 0.96));
  hull(m, S, { lo, ...o });
}
export function truck(m, lo) {
  cab(m, 2.15, 4.4, 2.5, 0.55, 1.75, 3.0, lo);
  m.box(6.8, 3.0, 2.6, -1.7, 2.1, 0, 0xc9cdd1, { fx: N0 }); for (const s of [-1, 1]) panel(m, PR.lorry, -1.7, 2.12, s * 1.306, 6.74, 2.9, 'z', s); panel(m, PR.shutter, -5.112, 2.05, 0, 2.3, 2.6, 'x', -1); m.box(9.2, 0.35, 2.3, 0, 0.62, 0, 0x26272b, { fx: N0 });
  if (!lo) { for (const x of [-5.08, 1.68]) for (const s of [-1, 1]) m.box(0.08, 3.0, 0.05, x, 2.1, s * 1.31, 0x9aa0a6, { fx: CH }); m.box(6.9, 0.1, 2.66, -1.7, 3.6 - 0.05, 0, 0xb9bec6, { fx: N0 }); for (const s of [-1, 1]) m.box(1.4, 0.5, 0.5, 0.6, 0.72, s * 0.95, 0x3a3c42, { fx: CH }); }
  axle(m, -3.8, 0.5, 1.25, lo, { w: 0.34, arch: false }); axle(m, -2.5, 0.5, 1.25, lo, { w: 0.34, arch: false }); axle(m, 3.2, 0.5, 1.25, lo, { w: 0.34 });
  for (const s of [-1, 1]) { m.box(0.05, 0.2, 0.4, 4.41, 0.8, s * 0.85, V.HEAD, { fx: LP }); m.box(0.05, 0.18, 0.4, -5.13, 0.78, s * 1.0, V.TAIL, { fx: LP }); }
  m.box(0.16, 0.26, 2.4, 4.37, 0.5, 0, 0x2a2b30, { fx: N0 });
  if (!lo) for (const s of [-1, 1]) { m.box(0.1, 0.32, 0.16, 3.7, 2.2, s * 1.36, 0x1a1b1f, { fx: N0 }); m.cyl(0.07, 0.07, 1.5, 2.3, 3.0, s * 1.05, 0xb9bec6, 5, { fx: CH }); }
}
export function semi(m, lo) {
  cab(m, 5.2, 7.75, 2.6, 0.6, 1.9, 3.4, lo, { col: 0xe8e8e4, fx: fxc(0, 1) });
  m.box(13.2, 3.6, 2.6, -1.4, 2.3, 0, 0xcfd2d5, { fx: N0 }); for (const s of [-1, 1]) panel(m, PR.lorry, -1.4, 2.4, s * 1.306, 13.1, 3.36, 'z', s); panel(m, PR.shutter, -8.008, 2.3, 0, 2.4, 3.2, 'x', -1); m.box(16, 0.4, 2.3, 0, 0.7, 0, 0x26272b, { fx: N0 });
  if (!lo) { m.box(2.2, 0.9, 2.5, 6.3, 3.75, 0, 0xe8e8e4, { fx: fxc(0, 1) }); }
  for (const x of [-7, -5.7, 5.2, 6.8]) axle(m, x, 0.55, 1.28, lo, { w: 0.4, arch: false });
  for (const s of [-1, 1]) { m.box(0.05, 0.2, 0.4, 7.76, 0.95, s * 0.9, V.HEAD, { fx: LP }); m.box(0.05, 0.18, 0.4, -8.0, 0.9, s * 1.0, V.TAIL, { fx: LP }); }
}
export function ambulance(m, lo) {
  const W = 2.1, WH = 0xf2f4f6, F = fxc(0, 1);
  cab(m, 0.95, 2.8, W * 0.98, 0.42, 1.3, 2.0, lo, { col: WH, fx: F, hood: 1 });
  m.box(3.75, 2.15, W, -0.95, 1.52, 0, WH, { fx: F }); m.box(5.5, 0.26, W * 0.9, 0, 0.5, 0, 0x26272b, { fx: N0 });
  m.box(3.76, 0.28, W + 0.012, -0.95, 1.05, 0, 0xd02a2a, { fx: N0 }); m.box(0.9, 0.22, W + 0.03, -1.2, 1.95, 0, 0xd02a2a, { fx: N0 }); m.box(0.22, 0.9, W + 0.03, -1.2, 1.95, 0, 0xd02a2a, { fx: N0 });
  if (!lo) { for (const s of [-1, 1]) m.box(0.9, 0.5, 0.02, 0.2, 1.95, s * (W / 2 + 0.008), V.GLASS, { fx: GL }); for (const s of [-1, 1]) m.box(0.02, 0.6, 0.6, -2.83, 1.9, s * 0.42, V.GLASS, { fx: GL }); m.box(0.03, 1.9, 0.03, -2.835, 1.5, 0, 0x8a8f98, { fx: N0 }); }
  m.box(0.34, 0.14, 1.2, 1.9, 2.07, 0, 0x22252a, { fx: N0 }); m.box(0.3, 0.1, 0.45, 1.9, 2.17, 0.37, 0xff3030, { fx: LP }); m.box(0.3, 0.1, 0.45, 1.9, 2.17, -0.37, 0x3a6aff, { fx: LP });
  axle(m, -1.75, 0.4, W / 2, lo, { w: 0.28 }); axle(m, 1.8, 0.4, W / 2 * 0.98, lo, { w: 0.28 });
  for (const s of [-1, 1]) { m.box(0.05, 0.14, 0.4, 2.8, 0.85, s * 0.65, V.HEAD, { fx: LP }); m.box(0.05, 0.12, 0.4, -2.8, 0.85, s * 0.75, V.TAIL, { fx: LP }); }
  m.box(0.14, 0.2, W * 0.94, 2.76, 0.52, 0, 0x8a8f98, { fx: CH }); m.box(0.14, 0.2, W * 0.94, -2.76, 0.52, 0, 0x8a8f98, { fx: CH });
}
export function firetruck(m, lo) {
  const L = 8.6, W = 2.5, R = 0xc4261f, F = fxc(0, 1);
  cab(m, 1.95, 4.3, W * 0.98, 0.6, 1.95, 3.3, lo, { col: R, fx: F, roofCol: 0xf0f0f0 });
  m.box(6.3, 1.5, W, -1.15, 1.2 + 0.15, 0, R, { fx: F }); m.box(5.2, 0.9, W * 0.96, -1.5, 2.4, 0, R, { fx: F }); m.box(L + 0.02, 0.18, W + 0.02, 0, 1.52, 0, 0xf0f0f0, { fx: N0 }); m.box(L, 0.3, W * 0.9, 0, 0.55, 0, 0x26272b, { fx: N0 });
  for (const z of [-0.35, 0.35]) m.box(5.8, 0.1, 0.1, -1.3, 3.0, z, 0xcfd3d8, { fx: CH }); for (let k = 0; k < (lo ? 4 : 9); k++) m.box(0.08, 0.08, 0.7, -3.8 + k * (lo ? 1.4 : 0.62), 3.0, 0, 0xcfd3d8, { fx: CH });
  if (!lo) { for (const s of [-1, 1]) for (const x of [-3.4, -2.2, -1.0, 0.2]) m.box(1.0, 0.9, 0.02, x, 1.3, s * (W / 2 + 0.008), 0xb9bec6, { fx: CH }); for (const s of [-1, 1]) m.cyl(0.16, 0.16, 2.6, -1.5, 2.45, s * 1.0, 0xd8c890, 6, { rz: PI2, fx: N0 }); m.cyl(0.3, 0.3, 0.5, -4.1, 2.0, 0, 0xb9bec6, 8, { rz: PI2, fx: CH }); }   // lockers, hoses, pump
  axle(m, -3.0, 0.55, W / 2, lo, { w: 0.34 }); axle(m, -1.5, 0.55, W / 2, lo, { w: 0.34 }); axle(m, 3.0, 0.55, W / 2 * 0.98, lo, { w: 0.34 });
  m.box(0.3, 0.14, 1.4, 3.1, 3.4, 0, 0x22252a, { fx: N0 }); m.box(0.26, 0.1, 0.5, 3.1, 3.5, 0.45, 0xff3030, { fx: LP }); m.box(0.26, 0.1, 0.5, 3.1, 3.5, -0.45, 0xffa020, { fx: LP });
  for (const s of [-1, 1]) { m.box(0.05, 0.16, 0.45, L / 2, 0.95, s * 0.8, V.HEAD, { fx: LP }); m.box(0.05, 0.14, 0.45, -L / 2, 0.95, s * 0.9, V.TAIL, { fx: LP }); }
  m.box(0.16, 0.28, W * 0.96, L / 2 - 0.02, 0.62, 0, 0xcfd3d8, { fx: CH });
}
/** motorbike with rider (forward +z, like the old one) */
export function motorbike(m, lo) {
  const seg = lo ? 6 : 20, T = fxc(1, 1);
  for (const z of [0.55, -0.55]) { m.cyl(0.32, 0.32, 0.11, 0, 0.32, z, V.TIRE, seg, { rz: PI2, fx: N0 }); if (!lo) m.cyl(0.19, 0.19, 0.122, 0, 0.32, z, 0x2a2c30, 18, { rz: PI2, fx: CH }), m.cyl(0.07, 0.07, 0.14, 0, 0.32, z, V.HUB, 12, { rz: PI2, fx: CH }); }
  m.box(0.16, 0.24, 0.62, 0, 0.62, 0.02, 0x2a2b30, { fx: N0 });                                  // engine
  m.sph(0.2, 0, 0.84, 0.16, 0xffffff, { sx: 0.7, sy: 0.6, sz: 1.25, fx: T }, lo ? 5 : 7);        // tank
  m.box(0.2, 0.08, 0.5, 0, 0.84, -0.3, 0x18181b, { fx: N0 });                                    // seat
  m.box(0.07, 0.6, 0.07, 0, 0.62, 0.5, 0x8a8f98, { rx: -0.42, fx: CH });                         // fork
  m.box(0.52, 0.045, 0.05, 0, 0.99, 0.4, 0x222226, { fx: N0 });                                  // bars
  m.box(0.14, 0.14, 0.05, 0, 0.88, 0.62, V.HEAD, { fx: fxc(0, 4) }); m.box(0.12, 0.08, 0.04, 0, 0.82, -0.46, V.TAIL, { fx: fxc(0, 4) });
  if (!lo) { m.box(0.24, 0.3, 0.05, 0, 1.08, 0.56, 0x2a3a48, { rx: -0.6, fx: GL }); m.box(0.18, 0.05, 0.3, 0, 0.62, 0.58, 0xffffff, { fx: T }); m.box(0.12, 0.05, 0.34, 0, 0.67, -0.6, 0xffffff, { fx: T }); m.box(0.05, 0.05, 0.62, 0, 0.5, -0.28, 0x3a3c40, { fx: CH }); for (const s of [-1, 1]) m.box(0.12, 0.03, 0.05, s * 0.18, 0.36, -0.06, 0x3a3c40, { fx: CH });
    /* CITY LIFE: the rider, folded away when nobody rides (pose 1 while it drives) */
    const F = (t, sf = 0) => fxc(t, sf, 0.405, 1, 0), J = 0x24262b, JN = 0x2a3448, tube = (a, b, r0, r1, c) => { const d = [b[0] - a[0], b[1] - a[1], b[2] - a[2]], L = Math.hypot(...d); m.cyl(r1, r0, L, (a[0] + b[0]) / 2, (a[1] + b[1]) / 2, (a[2] + b[2]) / 2, c, 7, { open: true, rx: Math.acos(d[1] / L), ry: Math.atan2(d[0], d[2]), fx: F(0) }); };
    m.cyl(0.2, 0.16, 0.5, 0, 1.18, -0.12, J, 9, { rx: 0.32, sz: 0.68, fx: F(0) }); m.sph(0.2, 0, 1.41, -0.04, J, { sy: 0.4, sz: 0.7, fx: F(0) }, 7); m.sph(0.17, 0, 0.93, -0.22, JN, { sy: 0.6, fx: F(0) }, 7); m.sph(0.145, 0, 1.62, 0.04, 0xd8d8d4, { sz: 1.12, fx: F(1) }, 9); m.box(0.2, 0.1, 0.06, 0, 1.61, 0.165, 0x15181c, { fx: F(0) });
    for (const s of [-1, 1]) { tube([s * 0.09, 0.93, -0.2], [s * 0.17, 0.78, 0.2], 0.085, 0.07, JN); tube([s * 0.17, 0.8, 0.2], [s * 0.16, 0.36, -0.02], 0.068, 0.055, JN); m.box(0.09, 0.08, 0.25, s * 0.16, 0.36, 0.02, 0x141416, { fx: F(0) }); tube([s * 0.21, 1.38, -0.04], [s * 0.27, 1.14, 0.12], 0.06, 0.05, J); tube([s * 0.27, 1.15, 0.12], [s * 0.22, 1.02, 0.36], 0.05, 0.04, J); m.sph(0.045, s * 0.22, 1.01, 0.38, 0x1a1a1c, { fx: F(0) }, 5); } }
}
