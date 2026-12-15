// ---- MODELS ---- road vehicles: lofted bodies (hood, screen, cabin with pillars, boot), wheels with hubs in dark arches, bumpers, lamps, mirrors.
// Forward is +x, up +y, width along z (the kinds use yawOff = -PI / 2 as before). Lamp positions follow the table in trafficViz.js (it draws the lit lenses over them).
import { fxc } from './model_fx.js';

const PI2 = Math.PI / 2;
export const V = { GLASS: 0x2a3b4e, TIRE: 0x131315, DARK: 0x1a1b1f, HUB: 0xc3c8cf, HEAD: 0xfff4cf, TAIL: 0xd81f1f, AMBER: 0xf2a21a, PLATE: 0xeeeee6 };
const N0 = fxc(0, 0), GL = fxc(0, 2), CH = fxc(0, 3), LP = fxc(0, 4);

/** one wheel pair on an axle at x: tyres (axis along z), hub discs on the outer faces, dark arch behind them on the body side (zb = half width of the body there) */
export function axle(m, x, r, zb, lo, o = {}) {
  const w = o.w || r * 0.62, zc = zb - w * 0.5 + (o.out ?? 0.035), seg = lo ? 5 : 10;
  for (const s of [-1, 1]) {
    m.cyl(r, r, w, x, r, s * zc, V.TIRE, seg, { rx: PI2, fx: N0 });
    if (lo) continue;
    const zf = s * (zc + w * 0.5 + 0.004), hr = r * 0.6, n = 8;   // hub disc
    for (let i = 0; i < n; i++) { const a = i / n * Math.PI * 2, b = (i + 1) / n * Math.PI * 2, A = [x + Math.cos(a) * hr, r + Math.sin(a) * hr, zf], B = [x + Math.cos(b) * hr, r + Math.sin(b) * hr, zf], C = [x, r, zf]; if (s > 0) m.tri(C, A, B, o.hub ?? V.HUB, { fx: CH }); else m.tri(C, B, A, o.hub ?? V.HUB, { fx: CH }); }
    if (o.arch === false) continue;
    const za = s * (zb + 0.006), ar = r * 1.24, k = 5;   // wheel arch: dark half disc on the body side
    for (let i = 0; i < k; i++) { const a = -0.12 + i / k * (Math.PI + 0.24), b = -0.12 + (i + 1) / k * (Math.PI + 0.24), A = [x + Math.cos(a) * ar, r + Math.sin(a) * ar, za], B = [x + Math.cos(b) * ar, r + Math.sin(b) * ar, za], C = [x, r * 0.9, za]; if (s > 0) m.tri(C, A, B, 0x0e0e10, { fx: N0 }); else m.tri(C, B, A, 0x0e0e10, { fx: N0 }); }
  }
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

// ---------- cars ----------
const st = (x, yb, belt, roof, w, wr, f) => ({ x, yb, belt, roof: roof || 0, w, wr, ...(f || {}) });
/** saloon, 4.3 m: also the taxi and (longer, two-tone) the police car */
export function sedan(m, lo, o = {}) {
  const L = o.L || 4.3, W = o.W || 1.8, w = W / 2, k = L / 4.3, wr = w * 0.79, yb = 0.24, top = o.top || 1.45;
  const S = lo ? [st(-L / 2, 0.3, 0.84, 0, w * 0.95), st(-1.3 * k, yb, 0.95, 0, w), st(-0.78 * k, yb, 0.94, top - 0.02, w, wr), st(0.5 * k, yb, 0.92, top - 0.03, w, wr), st(1.12 * k, yb, 0.9, 0, w), st(L / 2, 0.32, 0.78, 0, w * 0.94)]
    : [st(-L / 2, 0.32, 0.84, 0, w * 0.93), st(-L / 2 + 0.1, yb, 0.93, 0, w), st(-1.3 * k, yb, 0.95, 0, w), st(-0.78 * k, yb, 0.94, top - 0.02, w, wr), st(-0.13 * k, yb, 0.93, top, w, wr, { p: 1 }), st(-0.01 * k, yb, 0.93, top, w, wr),
      st(0.5 * k, yb, 0.92, top - 0.03, w, wr), st(1.12 * k, yb, 0.9, 0, w), st(L / 2 - 0.14, yb, 0.84, 0, w), st(L / 2, 0.34, 0.77, 0, w * 0.93)];
  hull(m, S, { lo, ...o });
  axle(m, -L * 0.32, 0.33, w, lo); axle(m, L * 0.32, 0.33, w, lo);
  lamps(m, L / 2, -L / 2, 0.68, o.ls ?? 0.5, 0.37, { lo }); trim(m, L, W, 0.42, lo, { mirror: [1.0 * k, 0.99] });
}
/** hatchback, 3.9 m */
export function hatch(m, lo, o = {}) {
  const L = 3.9, W = 1.74, w = W / 2, wr = w * 0.8, yb = 0.24;
  const S = lo ? [st(-L / 2, 0.3, 0.95, 0, w * 0.95), st(-1.3, yb, 0.96, 1.45, w, wr), st(0.42, yb, 0.92, 1.42, w, wr), st(1.0, yb, 0.9, 0, w), st(L / 2, 0.32, 0.76, 0, w * 0.94)]
    : [st(-L / 2, 0.32, 0.9, 0, w * 0.93), st(-L / 2 + 0.08, yb, 0.98, 0, w), st(-1.32, yb, 0.96, 1.46, w, wr, { p: 1 }), st(-1.2, yb, 0.96, 1.47, w, wr), st(-0.26, yb, 0.93, 1.47, w, wr, { p: 1 }), st(-0.15, yb, 0.93, 1.47, w, wr),
      st(0.42, yb, 0.92, 1.43, w, wr), st(1.0, yb, 0.9, 0, w), st(L / 2 - 0.13, yb, 0.83, 0, w), st(L / 2, 0.34, 0.75, 0, w * 0.93)];
  hull(m, S, { lo, ...o });
  axle(m, -1.22, 0.32, w, lo); axle(m, 1.2, 0.32, w, lo);
  lamps(m, L / 2, -L / 2, 0.68, 0.5, 0.34, { ty: 0.8 }); trim(m, L, W, 0.42, lo, { mirror: [0.9, 0.99] });
}
/** SUV, 4.6 m */
export function suv(m, lo, o = {}) {
  const L = 4.6, W = 1.92, w = W / 2, wr = w * 0.86, yb = 0.33, top = 1.78;
  const S = lo ? [st(-L / 2, 0.42, 1.08, 0, w * 0.96), st(-2.1, yb, 1.1, top - 0.03, w, wr), st(0.6, yb, 1.08, top - 0.04, w, wr), st(1.18, yb, 1.06, 0, w), st(L / 2, 0.42, 0.9, 0, w * 0.95)]
    : [st(-L / 2, 0.44, 1.06, 0, w * 0.95), st(-L / 2 + 0.07, yb, 1.1, 0, w), st(-2.08, yb, 1.1, top - 0.03, w, wr, { p: 1 }), st(-1.98, yb, 1.1, top, w, wr), st(-1.15, yb, 1.09, top, w, wr, { p: 1 }), st(-1.04, yb, 1.09, top, w, wr),
      st(-0.1, yb, 1.08, top, w, wr, { p: 1 }), st(0.0, yb, 1.08, top, w, wr), st(0.62, yb, 1.08, top - 0.04, w, wr), st(1.18, yb, 1.06, 0, w), st(L / 2 - 0.12, yb, 1.0, 0, w), st(L / 2, 0.44, 0.9, 0, w * 0.95)];
  hull(m, S, { lo, ...o });
  axle(m, -1.42, 0.39, w, lo); axle(m, 1.42, 0.39, w, lo);
  lamps(m, L / 2, -L / 2, 0.82, 0.58, 0.36, { ty: 0.98 }); trim(m, L, W, 0.52, lo, { mirror: [1.05, 1.16] });
  if (!lo) for (const s of [-1, 1]) m.box(2.3, 0.05, 0.05, -0.7, top + 0.05, s * wr * 0.66, 0x2a2b30, { fx: N0 });   // roof rails
}
/** pickup, 5.2 m: cab + open load bed */
export function pickup(m, lo, o = {}) {
  const L = 5.2, W = 1.94, w = W / 2, wr = w * 0.86, yb = 0.34, top = 1.74;
  const S = lo ? [st(-L / 2, 0.44, 1.06, 0, w * 0.97, 0, { deck: 1 }), st(-0.5, yb, 1.06, 0, w), st(-0.4, yb, 1.06, top - 0.02, w, wr), st(0.9, yb, 1.05, top - 0.04, w, wr), st(1.45, yb, 1.03, 0, w), st(L / 2, 0.44, 0.9, 0, w * 0.95)]
    : [st(-L / 2, 0.46, 1.06, 0, w * 0.96, 0, { deck: 1 }), st(-L / 2 + 0.07, yb, 1.07, 0, w, 0, { deck: 1 }), st(-0.52, yb, 1.07, 0, w), st(-0.42, yb, 1.07, top - 0.02, w, wr, { p: 1 }), st(-0.32, yb, 1.07, top, w, wr), st(0.3, yb, 1.06, top, w, wr, { p: 1 }), st(0.4, yb, 1.06, top, w, wr),
      st(0.92, yb, 1.06, top - 0.04, w, wr), st(1.46, yb, 1.03, 0, w), st(L / 2 - 0.12, yb, 0.98, 0, w), st(L / 2, 0.46, 0.9, 0, w * 0.95)];
  hull(m, S, { lo, ...o });
  if (!lo) { for (const s of [-1, 1]) m.box(2.0, 0.16, 0.07, -1.52, 1.17, s * (w - 0.04), 0xffffff, { fx: fxc(1, 1) }); m.box(0.07, 0.16, W - 0.08, -L / 2 + 0.05, 1.17, 0, 0xffffff, { fx: fxc(1, 1) }); }   // bed walls
  axle(m, -1.62, 0.4, w, lo); axle(m, 1.6, 0.4, w, lo);
  lamps(m, L / 2, -L / 2, 0.82, 0.6, 0.34, { ty: 0.9 }); trim(m, L, W, 0.54, lo, { mirror: [1.3, 1.14] });
}
/** panel van, 5.4 m */
export function van(m, lo, o = {}) {
  const L = 5.4, W = 2.0, w = W / 2, wr = w * 0.9, yb = 0.3, top = 2.14;
  const S = lo ? [st(-L / 2, 0.4, 1.1, top - 0.06, w * 0.97, wr, { solid: 1 }), st(1.0, yb, 1.1, top, w, wr), st(1.75, yb, 1.1, top - 0.08, w, wr), st(2.32, yb, 1.08, 0, w), st(L / 2, 0.42, 0.95, 0, w * 0.95)]
    : [st(-L / 2, 0.42, 1.1, top - 0.08, w * 0.96, wr, { solid: 1 }), st(-L / 2 + 0.08, yb, 1.1, top, w, wr, { solid: 1 }), st(0.92, yb, 1.1, top, w, wr, { p: 1 }), st(1.02, yb, 1.1, top, w, wr), st(1.76, yb, 1.1, top - 0.08, w, wr),
      st(2.3, yb, 1.08, 0, w), st(L / 2 - 0.1, yb, 1.0, 0, w), st(L / 2, 0.44, 0.9, 0, w * 0.95)];
  hull(m, S, { lo, ...o });
  if (!lo) { for (const s of [-1, 1]) m.box(0.02, 0.5, 0.62, -L / 2 - 0.012, 1.55, s * 0.4, V.GLASS, { fx: GL }); m.box(0.03, 1.5, 0.03, -L / 2 - 0.01, 1.2, 0, 0x2a2b30, { fx: N0 }); for (const s of [-1, 1]) m.box(0.025, 1.5, 0.02, -0.6, 1.2, s * (w + 0.008), 0x2a2b30, { fx: N0 }); }   // rear door glass, door seams
  axle(m, -1.7, 0.38, w, lo); axle(m, 1.72, 0.38, w, lo);
  lamps(m, L / 2, -L / 2, 0.91, 0.55, 0.37, { th: 0.3, lo }); trim(m, L, W, 0.5, lo, { mirror: [1.75, 1.25] });
}
export function taxi(m, lo) {
  sedan(m, lo);
  m.box(0.5, 0.18, 0.32, -0.2, 1.57, 0, 0xfff2a8, { fx: LP }); m.box(2.7, 0.08, 1.812, -0.1, 0.72, 0, 0x15151a, { fx: N0 });
  if (!lo) for (let i = 0; i < 6; i++) for (const s of [-1, 1]) m.box(0.2, 0.04, 0.01, -1.1 + i * 0.4, 0.72, s * 0.909, 0xf4f4f0, { fx: N0 });   // checker band
}
export function police(m, lo) {
  const L = 4.5, W = 1.9, WH = [0xf2f4f6, fxc(0, 1)];
  sedan(m, lo, { L, W, col: 0x16181c, fx: fxc(0, 1), roofCol: 0xf2f4f6, ls: 0.52, side: (x) => (x > -1.3 && x < 1.05 ? WH : null) });
  m.box(0.34, 0.1, 1.3, -0.225, 1.52, 0, 0x22252a, { fx: N0 }); m.box(0.3, 0.1, 0.5, -0.225, 1.6, 0.38, 0xff3030, { fx: LP }); m.box(0.3, 0.1, 0.5, -0.225, 1.6, -0.38, 0x3a6aff, { fx: LP });
  if (!lo) { m.box(0.5, 0.3, 0.2, L / 2 + 0.06, 0.5, 0, 0x16181c, { fx: N0 }); for (const s of [-1, 1]) m.box(0.9, 0.16, 0.01, -0.1, 0.68, s * (W / 2 + 0.006), 0x1b3f8f, { fx: N0 }); }   // push bar, door stripe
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
  if (!lo) for (const s of [-1, 1]) m.box(0.1, 0.3, 0.16, L / 2 - 0.25, 2.3, s * (w + 0.12), 0x1a1b1f, { fx: N0 });
}
/** cab of a truck / fire engine / ambulance: nose at x = xf, back at xb */
function cab(m, xb, xf, W, yb, belt, top, lo, o = {}) {
  const w = W / 2, wr = w * 0.92, d = xf - xb;
  const S = [st(xb, yb, belt, top, w, wr, { p: 1 }), st(xb + d * 0.16, yb, belt, top, w, wr), st(xf - d * (o.hood ? 0.62 : 0.4), yb, belt, top, w, wr, { p: lo ? 0 : 1 }), st(xf - d * (o.hood ? 0.56 : 0.34), yb, belt, top - 0.03, w, wr)];
  if (o.hood) S.push(st(xf - d * 0.36, yb, belt - 0.02, 0, w), st(xf - 0.1, yb, belt - 0.12, 0, w), st(xf, yb + 0.12, belt - 0.3, 0, w * 0.94));
  else S.push(st(xf - 0.06, yb, belt - 0.04, 0, w), st(xf, yb + 0.1, belt - 0.32, 0, w * 0.96));
  hull(m, S, { lo, ...o });
}
export function truck(m, lo) {
  cab(m, 2.15, 4.4, 2.5, 0.55, 1.75, 3.0, lo);
  m.box(6.8, 3.0, 2.6, -1.7, 2.1, 0, 0xd9dde2, { fx: N0 }); m.box(9.2, 0.35, 2.3, 0, 0.62, 0, 0x26272b, { fx: N0 });
  if (!lo) { for (let i = 0; i < 6; i++) for (const s of [-1, 1]) m.box(0.06, 2.8, 0.03, -4.6 + i * 1.16, 2.1, s * 1.31, 0xb9bec6, { fx: N0 }); m.box(0.05, 2.7, 2.3, -5.11, 2.1, 0, 0xc6cbd2, { fx: N0 }); m.box(6.9, 0.1, 2.66, -1.7, 3.6 - 0.05, 0, 0xb9bec6, { fx: N0 }); for (const s of [-1, 1]) m.box(1.4, 0.5, 0.5, 0.6, 0.72, s * 0.95, 0x3a3c42, { fx: CH }); }
  axle(m, -3.8, 0.5, 1.25, lo, { w: 0.34, arch: false }); axle(m, -2.5, 0.5, 1.25, lo, { w: 0.34, arch: false }); axle(m, 3.2, 0.5, 1.25, lo, { w: 0.34 });
  for (const s of [-1, 1]) { m.box(0.05, 0.2, 0.4, 4.41, 0.8, s * 0.85, V.HEAD, { fx: LP }); m.box(0.05, 0.18, 0.4, -5.13, 0.78, s * 1.0, V.TAIL, { fx: LP }); }
  m.box(0.16, 0.26, 2.4, 4.37, 0.5, 0, 0x2a2b30, { fx: N0 });
  if (!lo) for (const s of [-1, 1]) { m.box(0.1, 0.32, 0.16, 3.7, 2.2, s * 1.36, 0x1a1b1f, { fx: N0 }); m.cyl(0.07, 0.07, 1.5, 2.3, 3.0, s * 1.05, 0xb9bec6, 5, { fx: CH }); }
}
export function semi(m, lo) {
  cab(m, 5.2, 7.75, 2.6, 0.6, 1.9, 3.4, lo, { col: 0xe8e8e4, fx: fxc(0, 1) });
  m.box(13.2, 3.6, 2.6, -1.4, 2.3, 0, 0xdfe2e6, { fx: N0 }); m.box(16, 0.4, 2.3, 0, 0.7, 0, 0x26272b, { fx: N0 });
  if (!lo) { for (let i = 0; i < 11; i++) for (const s of [-1, 1]) m.box(0.06, 3.4, 0.03, -7.4 + i * 1.2, 2.3, s * 1.31, 0xc3c8cf, { fx: N0 }); m.box(2.2, 0.9, 2.5, 6.3, 3.75, 0, 0xe8e8e4, { fx: fxc(0, 1) }); }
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
  const seg = lo ? 6 : 10, T = fxc(1, 1);
  for (const z of [0.55, -0.55]) { m.cyl(0.32, 0.32, 0.11, 0, 0.32, z, V.TIRE, seg, { rz: PI2, fx: N0 }); if (!lo) m.cyl(0.17, 0.17, 0.125, 0, 0.32, z, V.HUB, 6, { rz: PI2, fx: CH }); }
  m.box(0.16, 0.24, 0.62, 0, 0.62, 0.02, 0x2a2b30, { fx: N0 });                                  // engine
  m.sph(0.2, 0, 0.84, 0.16, 0xffffff, { sx: 0.7, sy: 0.6, sz: 1.25, fx: T }, lo ? 5 : 7);        // tank
  m.box(0.2, 0.08, 0.5, 0, 0.84, -0.3, 0x18181b, { fx: N0 });                                    // seat
  m.box(0.07, 0.6, 0.07, 0, 0.62, 0.5, 0x8a8f98, { rx: -0.42, fx: CH });                         // fork
  m.box(0.52, 0.045, 0.05, 0, 0.99, 0.4, 0x222226, { fx: N0 });                                  // bars
  m.box(0.14, 0.14, 0.05, 0, 0.88, 0.62, V.HEAD, { fx: fxc(0, 4) }); m.box(0.12, 0.08, 0.04, 0, 0.82, -0.46, V.TAIL, { fx: fxc(0, 4) });
  if (!lo) { m.box(0.22, 0.05, 0.3, 0, 0.66, -0.52, 0xffffff, { fx: T }); m.cyl(0.035, 0.03, 0.5, 0.1, 0.42, -0.25, 0xb9bec6, 5, { rx: PI2, fx: CH }); }
}
