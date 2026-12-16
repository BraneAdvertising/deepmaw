// Geometry helpers for the two space tiers (T4 solar system, T5 cosmos): everything that the stock Model primitives cannot do -
// per-vertex colours (banded planets, galaxies), flat annuli (rings, accretion discs), lumpy rocks, tori, spirals.
// A kind's build(m) receives a kinds.js Model; these helpers write straight into its p / n / c / f arrays (positions, normals, linear colours, effects), so the result is merged exactly like
// m.box() & co. Colours are LINEAR rgb triples (use lin(hex, mult)); mult > 1 = HDR (blooms on the shared glow material).
// Pure geometry (THREE maths only, no DOM): runs in node for tools/supply_check.js.
import * as THREE from 'three';
import { TAU, hash3, clamp, smoothstep } from '../util.js';

const _c = new THREE.Color(), _m = new THREE.Matrix4(), _q = new THREE.Quaternion(), _e = new THREE.Euler(), _p = new THREE.Vector3(), _s = new THREE.Vector3(), _n3 = new THREE.Matrix3(), _v = new THREE.Vector3();

/** sRGB hex -> linear [r,g,b] (x mult) */
export const lin = (hex, mult = 1) => { _c.set(hex); return [_c.r * mult, _c.g * mult, _c.b * mult]; };
/** linear mix of two [r,g,b] triples into `out` */
export const mixc = (a, b, t, out) => { out = out || [0, 0, 0]; out[0] = a[0] + (b[0] - a[0]) * t; out[1] = a[1] + (b[1] - a[1]) * t; out[2] = a[2] + (b[2] - a[2]) * t; return out; };
export const mul3 = (a, k, out) => { out = out || [0, 0, 0]; out[0] = a[0] * k; out[1] = a[1] * k; out[2] = a[2] * k; return out; };

// deterministic 3D value noise (seeded by an integer): models are built once, so they must not use Math.random
const lat = (x, y, z, s) => hash3(x + s * 131, y, z);
export function vnoise(x, y, z, s = 0) {
  const X = Math.floor(x), Y = Math.floor(y), Z = Math.floor(z), fx = x - X, fy = y - Y, fz = z - Z, u = fx * fx * (3 - 2 * fx), v = fy * fy * (3 - 2 * fy), w = fz * fz * (3 - 2 * fz);
  const a = lat(X, Y, Z, s), b = lat(X + 1, Y, Z, s), c = lat(X, Y + 1, Z, s), d = lat(X + 1, Y + 1, Z, s), e = lat(X, Y, Z + 1, s), f = lat(X + 1, Y, Z + 1, s), g = lat(X, Y + 1, Z + 1, s), h = lat(X + 1, Y + 1, Z + 1, s);
  return (a + (b - a) * u) * (1 - v) * (1 - w) + (c + (d - c) * u) * v * (1 - w) + (e + (f - e) * u) * (1 - v) * w + (g + (h - g) * u) * v * w;
}
export function fbm3(x, y, z, o = 3, s = 0) { let a = 0.5, f = 1, t = 0, n = 0; for (let i = 0; i < o; i++) { t += a * vnoise(x * f, y * f, z * f, s + i * 7); n += a; a *= 0.5; f *= 2.03; } return t / n; }
export const hash1 = (i) => { const x = Math.sin(i * 127.1 + 311.7) * 43758.5453; return x - Math.floor(x); };

// ---------------------------------------------------------------------------------------------------------------------------------------------
// emit: transform a raw triangle soup (P/N/C flat arrays [+ optional index]) like Model._add does and append it to the model
//   o = { rx, ry, rz, sx, sy, sz, shade } (Euler 'YXZ' like Model), (cx,cy,cz) = translation
// ---------------------------------------------------------------------------------------------------------------------------------------------
export function emit(m, P, N, C, idx, cx = 0, cy = 0, cz = 0, o = {}) {
  _e.set(o.rx || 0, o.ry || 0, o.rz || 0, 'YXZ'); _q.setFromEuler(_e); _s.set(o.sx ?? 1, o.sy ?? 1, o.sz ?? 1); _m.compose(_p.set(cx, cy, cz), _q, _s); _n3.getNormalMatrix(_m);
  const sh = o.shade ?? 1, F = o.fx || m.fx, n = idx ? idx.length : P.length / 3, e = _m.elements, nm = _n3.elements;
  for (let t = 0; t < n; t++) {
    const i = idx ? idx[t] : t, x = P[i * 3], y = P[i * 3 + 1], z = P[i * 3 + 2];
    m.p.push(e[0] * x + e[4] * y + e[8] * z + e[12], e[1] * x + e[5] * y + e[9] * z + e[13], e[2] * x + e[6] * y + e[10] * z + e[14]);
    const nx = N[i * 3], ny = N[i * 3 + 1], nz = N[i * 3 + 2]; let ax = nm[0] * nx + nm[3] * ny + nm[6] * nz, ay = nm[1] * nx + nm[4] * ny + nm[7] * nz, az = nm[2] * nx + nm[5] * ny + nm[8] * nz; const il = 1 / (Math.hypot(ax, ay, az) || 1);
    m.n.push(ax * il, ay * il, az * il); m.c.push(C[i * 3] * sh, C[i * 3 + 1] * sh, C[i * 3 + 2] * sh);
    m.f.push(F[0], F[1], F[2], F[3]);   // propFx reads aFx for every vertex, including these raw triangles
  }
  return m;
}

/**
 * UV sphere with a colour function: fn(nx, ny, nz, lat, lon) -> [r,g,b] linear (lat 0 = north pole .. PI; the same colour object may be returned each call).
 * Smooth normals (oblate via o.oy). o.w / o.h = segments (default 22 x 14 = 616 tris). Colours are evaluated per vertex, so bands blend smoothly.
 */
export function paintSphere(m, r, cx, cy, cz, fn, o = {}) {
  const W = o.w ?? 22, H = o.h ?? 14, oy = o.oy ?? 1, P = [], N = [], C = [], idx = [];
  for (let j = 0; j <= H; j++) {
    const la = Math.PI * j / H, ny = Math.cos(la), sr = Math.sin(la);
    for (let i = 0; i <= W; i++) {
      const lo = TAU * i / W, nx = sr * Math.cos(lo), nz = sr * Math.sin(lo), col = fn(nx, ny, nz, la, lo);
      P.push(nx * r, ny * r * oy, nz * r); const il = 1 / Math.hypot(nx, ny / oy, nz); N.push(nx * il, ny / oy * il, nz * il); C.push(col[0], col[1], col[2]);
    }
  }
  for (let j = 0; j < H; j++) for (let i = 0; i < W; i++) { const a = j * (W + 1) + i, b = a + 1, c = a + W + 1, d = c + 1; if (j > 0) idx.push(a, b, c); if (j < H - 1) idx.push(b, d, c); }
  return emit(m, P, N, C, idx, cx, cy, cz, o);
}

/**
 * Flat annulus (rings, accretion discs, galaxy disc): fn(t, theta) -> [r,g,b], t = 0 inner edge .. 1 outer edge. Double sided (two layers 0.002 apart, opposite winding).
 * o.nr / o.na = radial / angular segments. Rotate with o.rx / o.rz.
 */
export function annulus(m, rIn, rOut, y, fn, o = {}) {
  const nr = o.nr ?? 6, na = o.na ?? 36, P = [], N = [], C = [], idx = [];
  for (let j = 0; j <= nr; j++) for (let i = 0; i <= na; i++) { const t = j / nr, th = TAU * i / na, r = rIn + (rOut - rIn) * t, col = fn(t, th); P.push(Math.cos(th) * r, y, Math.sin(th) * r); N.push(0, 1, 0); C.push(col[0], col[1], col[2]); }
  for (let j = 0; j < nr; j++) for (let i = 0; i < na; i++) { const a = j * (na + 1) + i, b = a + 1, c = a + na + 1, d = c + 1; idx.push(a, b, c, b, d, c); }
  const nP = P.length / 3; for (let i = 0; i < nP; i++) { P.push(P[i * 3], P[i * 3 + 1] - 0.0015 * (o.thick ?? 1) * (rOut), P[i * 3 + 2]); N.push(0, -1, 0); C.push(C[i * 3], C[i * 3 + 1], C[i * 3 + 2]); }
  const n0 = idx.length; for (let t = 0; t < n0; t += 3) idx.push(nP + idx[t], nP + idx[t + 2], nP + idx[t + 1]);
  return emit(m, P, N, C, idx, o.cx ?? 0, o.cy ?? 0, o.cz ?? 0, o);
}

/** torus (ring / tube) lying in the xz plane: radius R, tube radius r; fn(theta) -> colour (or a [r,g,b] constant) */
export function torus(m, R, r, cx, cy, cz, col, o = {}) {
  const na = o.na ?? 24, nt = o.nt ?? 6, P = [], N = [], C = [], idx = [];
  for (let i = 0; i <= na; i++) {
    const th = TAU * i / na, ct = Math.cos(th), st = Math.sin(th), cc = typeof col === 'function' ? col(th) : col;
    for (let j = 0; j <= nt; j++) { const ph = TAU * j / nt, cp = Math.cos(ph), sp = Math.sin(ph); P.push(ct * (R + r * cp), r * sp, st * (R + r * cp)); N.push(ct * cp, sp, st * cp); C.push(cc[0], cc[1], cc[2]); }
  }
  for (let i = 0; i < na; i++) for (let j = 0; j < nt; j++) { const a = i * (nt + 1) + j, b = a + nt + 1; idx.push(a, a + 1, b, a + 1, b + 1, b); }
  return emit(m, P, N, C, idx, cx, cy, cz, o);
}

/** lumpy rock: icosphere of radius r with direction-hashed radial jitter (duplicated vertices move together), flat shading, per-face colour variation by fn(nx,ny,nz) or `col` x noise */
export function potato(m, r, cx, cy, cz, col, o = {}) {
  const geo = new THREE.IcosahedronGeometry(1, o.detail ?? 1), pa = geo.attributes.position, seed = o.seed ?? 1, jit = o.jit ?? 0.28, f = o.freq ?? 1.7, cr = o.craters ?? 0;
  for (let i = 0; i < pa.count; i++) {
    _v.fromBufferAttribute(pa, i).normalize(); let k = 1 + jit * (vnoise(_v.x * f + 5, _v.y * f + 5, _v.z * f + 5, seed) * 2 - 1);
    if (cr > 0) k -= cr * smoothstep(0.62, 0.78, vnoise(_v.x * 2.6, _v.y * 2.6, _v.z * 2.6, seed + 9));   // shallow craters
    pa.setXYZ(i, _v.x * k, _v.y * k, _v.z * k);
  }
  geo.computeVertexNormals(); const na = geo.attributes.normal, P = [], N = [], C = [], base = Array.isArray(col) ? col : lin(col), cv = o.var ?? 0.28;
  for (let i = 0; i < pa.count; i++) {
    P.push(pa.getX(i) * r, pa.getY(i) * r, pa.getZ(i) * r); N.push(na.getX(i), na.getY(i), na.getZ(i));
    const t = i - (i % 3), mx = (pa.getX(t) + pa.getX(t + 1) + pa.getX(t + 2)) / 3, my = (pa.getY(t) + pa.getY(t + 1) + pa.getY(t + 2)) / 3, mz = (pa.getZ(t) + pa.getZ(t + 1) + pa.getZ(t + 2)) / 3;
    const cc = o.fn ? o.fn(mx, my, mz) : null, v = 1 + cv * (vnoise(mx * 3 + 11, my * 3 + 11, mz * 3 + 11, seed + 3) * 2 - 1);
    if (cc) C.push(cc[0], cc[1], cc[2]); else C.push(base[0] * v, base[1] * v, base[2] * v);
  }
  geo.dispose(); return emit(m, P, N, C, null, cx, cy, cz, o);
}

/** flat-coloured tetrahedron (4 triangles): cheap star dot / spark for clusters */
export function tetra(m, s, cx, cy, cz, col, o = {}) {
  const a = s, V = [[a, a, a], [-a, -a, a], [-a, a, -a], [a, -a, -a]], F = [[0, 1, 2], [0, 3, 1], [0, 2, 3], [1, 3, 2]], P = [], N = [], C = [];
  for (const f of F) {
    let A = V[f[0]], B = V[f[1]], D = V[f[2]]; const gx = (A[0] + B[0] + D[0]) / 3, gy = (A[1] + B[1] + D[1]) / 3, gz = (A[2] + B[2] + D[2]) / 3;
    let ux = B[0] - A[0], uy = B[1] - A[1], uz = B[2] - A[2], vx = D[0] - A[0], vy = D[1] - A[1], vz = D[2] - A[2], nx = uy * vz - uz * vy, ny = uz * vx - ux * vz, nz = ux * vy - uy * vx;
    if (nx * gx + ny * gy + nz * gz < 0) { const t = B; B = D; D = t; nx = -nx; ny = -ny; nz = -nz; }   // wind CCW seen from outside
    const il = 1 / Math.hypot(nx, ny, nz); nx *= il; ny *= il; nz *= il; for (const q of [A, B, D]) { P.push(q[0], q[1], q[2]); N.push(nx, ny, nz); C.push(col[0], col[1], col[2]); }
  }
  return emit(m, P, N, C, null, cx, cy, cz, o);
}

/** a ribbon along a polyline of [x,y,z] points: width w(t) tapers, colour fn(t) -> [r,g,b]; double sided, faces +y (o.up = [x,y,z] axis for the width direction) */
export function ribbon(m, pts, wfn, cfn, o = {}) {
  const n = pts.length, P = [], N = [], C = [], idx = [], up = o.up || [0, 1, 0];
  for (let i = 0; i < n; i++) {
    const a = pts[Math.max(0, i - 1)], b = pts[Math.min(n - 1, i + 1)]; let tx = b[0] - a[0], ty = b[1] - a[1], tz = b[2] - a[2]; const il = 1 / (Math.hypot(tx, ty, tz) || 1); tx *= il; ty *= il; tz *= il;
    let sx = ty * up[2] - tz * up[1], sy = tz * up[0] - tx * up[2], sz = tx * up[1] - ty * up[0]; const is = 1 / (Math.hypot(sx, sy, sz) || 1); sx *= is; sy *= is; sz *= is;
    const t = i / (n - 1), w = wfn(t) * 0.5, col = cfn(t), p = pts[i];
    P.push(p[0] - sx * w, p[1] - sy * w, p[2] - sz * w, p[0] + sx * w, p[1] + sy * w, p[2] + sz * w); for (let k = 0; k < 2; k++) { N.push(up[0], up[1], up[2]); C.push(col[0], col[1], col[2]); }
  }
  for (let i = 0; i < n - 1; i++) { const a = i * 2; idx.push(a, a + 1, a + 2, a + 1, a + 3, a + 2); }
  const nP = P.length / 3; for (let i = 0; i < nP; i++) { P.push(P[i * 3], P[i * 3 + 1], P[i * 3 + 2]); N.push(-up[0], -up[1], -up[2]); C.push(C[i * 3], C[i * 3 + 1], C[i * 3 + 2]); }
  const n0 = idx.length; for (let t = 0; t < n0; t += 3) idx.push(nP + idx[t], nP + idx[t + 2], nP + idx[t + 1]);
  return emit(m, P, N, C, idx, o.cx ?? 0, o.cy ?? 0, o.cz ?? 0, o);
}

/** a spiral galaxy: `arms` ribbons (logarithmic spirals) + a bright bulge; colours inner -> outer; in the xz plane (tilt with o.rx), radius S/2 */
export function spiral(m, S, arms, cIn, cOut, cCore, o = {}) {
  const R = S / 2, seg = o.seg ?? 14, tw = o.twist ?? 3.4, w0 = o.width ?? 0.2;
  for (let a = 0; a < arms; a++) {
    const a0 = TAU * a / arms, pts = [];
    for (let i = 0; i <= seg; i++) { const t = i / seg, r = R * (0.08 + 0.92 * t), th = a0 + tw * Math.log(1 + 3 * t) / Math.log(4) * 1.0; pts.push([Math.cos(th) * r, 0.002 * R * (a + 1), Math.sin(th) * r]); }
    ribbon(m, pts, (t) => R * w0 * (0.35 + 1.5 * t) * (1 - 0.65 * t * t), (t) => mixc(cIn, cOut, Math.pow(t, 0.8)), { up: [0, 1, 0], ...o });
  }
  return m;
}

/** many small glowing dots (stars of a cluster / galaxy halo): count points of size s in a sphere (or flattened) of radius R, colour list cols (linear) */
export function dots(m, n, R, s, cols, o = {}) {
  const sy = o.flat ?? 1;
  for (let i = 0; i < n; i++) {
    const u = hash1(i * 3 + 1 + (o.seed ?? 0) * 17), v = hash1(i * 3 + 2 + (o.seed ?? 0) * 17), w = hash1(i * 3 + 3 + (o.seed ?? 0) * 17), th = TAU * u, ph = Math.acos(2 * v - 1), r = R * Math.pow(w, o.pow ?? 0.55);
    tetra(m, s * (0.6 + 0.8 * hash1(i * 7 + 5)), Math.sin(ph) * Math.cos(th) * r + (o.cx ?? 0), Math.cos(ph) * r * sy + (o.cy ?? 0), Math.sin(ph) * Math.sin(th) * r + (o.cz ?? 0), cols[i % cols.length], { shade: o.shade ?? 1 });
  }
  return m;
}


/** icosphere with a colour function fn(nx, ny, nz) -> [r,g,b] (linear); detail d -> 20 (d+1)^2 triangles; o.oy oblate; o.rfn(nx,ny,nz) -> radial factor (lumpy bodies) */
export function paintIco(m, r, cx, cy, cz, fn, o = {}) {
  const geo = new THREE.IcosahedronGeometry(1, o.detail ?? 2), pa = geo.attributes.position, P = [], N = [], C = [], oy = o.oy ?? 1, rf = o.rfn;
  for (let i = 0; i < pa.count; i++) {
    _v.fromBufferAttribute(pa, i).normalize(); const nx = _v.x, ny = _v.y, nz = _v.z, col = fn(nx, ny, nz), k = rf ? rf(nx, ny, nz) : 1;
    P.push(nx * r * k, ny * r * k * oy, nz * r * k); const il = 1 / Math.hypot(nx, ny / oy, nz); N.push(nx * il, ny / oy * il, nz * il); C.push(col[0], col[1], col[2]);
  }
  geo.dispose(); return emit(m, P, N, C, null, cx, cy, cz, o);
}

/** tapered tube (cone frustum, no caps) from point a to point b: radius r0 -> r1, vertex colour c0 -> c1 (beams, jets, filaments); seg sides */
export function taper(m, a, b, r0, r1, c0, c1, seg = 6, o = {}) {
  let dx = b[0] - a[0], dy = b[1] - a[1], dz = b[2] - a[2]; const L = Math.hypot(dx, dy, dz) || 1; dx /= L; dy /= L; dz /= L;
  let hx = Math.abs(dy) < 0.9 ? 0 : 1, hy = Math.abs(dy) < 0.9 ? 1 : 0, hz = 0;                                    // helper axis not parallel to d
  let ux = dy * hz - dz * hy, uy = dz * hx - dx * hz, uz = dx * hy - dy * hx; const iu = 1 / (Math.hypot(ux, uy, uz) || 1); ux *= iu; uy *= iu; uz *= iu;
  const vx = dy * uz - dz * uy, vy = dz * ux - dx * uz, vz = dx * uy - dy * ux;                                    // v = d x u  (u x v = d)
  const P = [], N = [], C = [], pt = (t, th) => { const c = Math.cos(th), s = Math.sin(th), r = t ? r1 : r0, base = t ? b : a; return [base[0] + (c * ux + s * vx) * r, base[1] + (c * uy + s * vy) * r, base[2] + (c * uz + s * vz) * r, c * ux + s * vx, c * uy + s * vy, c * uz + s * vz]; };
  const put = (q, col) => { P.push(q[0], q[1], q[2]); N.push(q[3], q[4], q[5]); C.push(col[0], col[1], col[2]); };
  for (let i = 0; i < seg; i++) {
    const t0 = TAU * i / seg, t1 = TAU * (i + 1) / seg, p00 = pt(0, t0), p01 = pt(0, t1), p10 = pt(1, t0), p11 = pt(1, t1);
    put(p00, c0); put(p01, c0); put(p10, c1); put(p01, c0); put(p11, c1); put(p10, c1);
  }
  return emit(m, P, N, C, null, o.cx ?? 0, o.cy ?? 0, o.cz ?? 0, o);
}

/** a spiral galaxy standing tilted by o.tilt (rotation about x, centre lifted so the rim clears the ground): `arms` log-spiral ribbons (cIn -> cOut, fading to the rim), a faint haze disc, bright clumps, a bulge.
 *  o: { arms, twist, tilt, rs (arm start radius, 0..1 of R: 0.34 for a barred one), bar, cIn, cOut, haze, core, clumps, seg } ; S = diameter */
export function galaxy(m, S, o = {}) {
  const R = S / 2, arms = o.arms ?? 3, tw = o.twist ?? 4, tilt = o.tilt ?? 0.5, ct = Math.cos(tilt), st = Math.sin(tilt), cy = o.cy ?? (R * Math.sin(tilt) + 0.3), rs = o.rs ?? 0.1, seg = o.seg ?? 12;
  const cIn = o.cIn || lin(0xffd890, 1.5), cOut = o.cOut || lin(0x78a8ff, 1.1), haze = o.haze || lin(0x4a64d0, 0.4), core = o.core || lin(0xfff0cc, 2.6), tmp = [0, 0, 0], T = { rx: tilt, cy };
  annulus(m, 0.02, R * 0.97, 0, (t) => mul3(haze, (1 - t) * (1 - t) * 0.9 + 0.05, tmp), { nr: 3, na: 24, ...T });
  const pos = (x, y, z) => [x, cy + y * ct - z * st, y * st + z * ct];                                      // tilt a disc-plane point about x, then lift
  for (let a = 0; a < arms; a++) {
    const a0 = TAU * a / arms + (o.rot ?? 0), pts = [];
    for (let i = 0; i <= seg; i++) { const t = i / seg, r = R * (rs + (0.97 - rs) * t), th = a0 + tw * Math.log(1 + 3 * t) / Math.log(4); pts.push([Math.cos(th) * r, 0.004 * R * (a + 1), Math.sin(th) * r]); }
    ribbon(m, pts, (t) => R * 0.19 * (0.4 + 1.3 * t) * (1 - 0.55 * t * t), (t) => mul3(mixc(cIn, cOut, Math.pow(t, 0.8)), 1 - 0.8 * t * t * t, tmp), { up: [0, 1, 0], ...T });
    const nc = o.clumps ?? 5; for (let i = 0; i < nc; i++) {
      const t = 0.3 + 0.65 * (i + 0.5 * hash1(a * 13 + i)) / nc, r = R * (rs + (0.97 - rs) * t), th = a0 + tw * Math.log(1 + 3 * t) / Math.log(4) + (hash1(i * 5 + a) - 0.5) * 0.25, p = pos(Math.cos(th) * r, 0.01 * R, Math.sin(th) * r);
      tetra(m, R * (0.035 + 0.03 * hash1(i * 3 + a * 7)), p[0], p[1], p[2], mixc(lin(0xffc0e0, 3), lin(0xa0e0ff, 3), hash1(i + a * 11), []), {});
    }
  }
  if (o.bar) { const L = R * (rs + 0.04); const bc = Math.cos(o.rot ?? 0), bs = Math.sin(o.rot ?? 0); ribbon(m, [[-L * bc, 0.02 * R, -L * bs], [0, 0.02 * R, 0], [L * bc, 0.02 * R, L * bs]], (t) => R * 0.12 * (1 - 0.5 * Math.abs(2 * t - 1)), () => mul3(cIn, 1.0, tmp), { up: [0, 1, 0], ...T }); }
  paintIco(m, R * (o.bar ? 0.22 : 0.17), 0, cy, 0, (nx, ny, nz) => mul3(core, 0.55 + 0.45 * Math.abs(ny), tmp), { detail: 1, oy: 0.62, rx: tilt });
  return m;
}

export { TAU, clamp, smoothstep };
