// Low-poly geometry builder for the T1 / T2 kind models (shared helper, no GL objects: only pushes triangles into a Model's p / n / c arrays).
//
// Why not Model.box / cyl / sph: those emit closed primitives (bottoms, hidden faces, 6-segment spheres ~ 36 tris), which is what made the first T1 cost ~570k triangles on phones.
// Here every primitive is "what the camera can see" (no bottoms by default), flat shaded, and carries a per-vertex ambient-occlusion gradient so a 60-triangle house still reads as a
// solid little building. Coordinates are LOCAL metres at the kind's nominal size, y up, front = +z. API is position first, size second, BASE-based (y = bottom of the part).
//
//   const b = new Geo(m);                      b.box(x, y, z, w, h, d, col, { ry, ao, bottom, top });   b.gable(x, y, z, w, d, hWall, hRoof, wallCol, roofCol, { ry, ridgeX });
//   b.push(x, y, z, yaw, scale) ... b.pop()    transform stack: everything between is placed in that frame (houses in a village, turbines in a farm ...)
import * as THREE from 'three';

const _c = new THREE.Color(), CC = new Map();
/** 0xrrggbb (sRGB) -> [r, g, b] in the linear working space, exactly what Model._add stores */
export const lin = (hex) => { let v = CC.get(hex); if (!v) { _c.set(hex); v = [_c.r, _c.g, _c.b]; CC.set(hex, v); } return v; };
export const hash = (i) => { const x = Math.sin(i * 127.1 + 311.7) * 43758.5453; return x - Math.floor(x); };
const TAU = Math.PI * 2;

export class Geo {
  constructor(m) { this.m = m; this.f = { x: 0, y: 0, z: 0, c: 1, s: 0, k: 1 }; this.st = []; this.tris = 0; this.ao = 0.0; }
  // ---- transform stack ----
  push(x = 0, y = 0, z = 0, yaw = 0, k = 1) {
    const f = this.f, a = Math.atan2(f.s, f.c); this.st.push(f);
    // child frame composed with parent: parent applies  X = ox + k (x cos + z sin),  Z = oz + k (-x sin + z cos)
    const px = f.x + f.k * (x * f.c + z * f.s), pz = f.z + f.k * (-x * f.s + z * f.c), ny = a + yaw;
    this.f = { x: px, y: f.y + f.k * y, z: pz, c: Math.cos(ny), s: Math.sin(ny), k: f.k * k };
    return this;
  }
  pop() { this.f = this.st.pop(); return this; }
  /** local point -> world (frame) point */
  P(x, y, z) { const f = this.f; return [f.x + f.k * (x * f.c + z * f.s), f.y + f.k * y, f.z + f.k * (-x * f.s + z * f.c)]; }
  // ---- raw triangle with automatic outward orientation: `h` = a point inside the solid (local); the normal is flipped when it points to h ----
  tri(a, b, c, h, ca, cb, cc) {
    const m = this.m; let u0 = b[0] - a[0], u1 = b[1] - a[1], u2 = b[2] - a[2], v0 = c[0] - a[0], v1 = c[1] - a[1], v2 = c[2] - a[2];
    let n0 = u1 * v2 - u2 * v1, n1 = u2 * v0 - u0 * v2, n2 = u0 * v1 - u1 * v0; const L = Math.hypot(n0, n1, n2); if (L < 1e-12) return; n0 /= L; n1 /= L; n2 /= L;
    if (h) { const cx = (a[0] + b[0] + c[0]) / 3 - h[0], cy = (a[1] + b[1] + c[1]) / 3 - h[1], cz = (a[2] + b[2] + c[2]) / 3 - h[2]; if (n0 * cx + n1 * cy + n2 * cz < 0) { const t = b; b = c; c = t; const t2 = cb; cb = cc; cc = t2; n0 = -n0; n1 = -n1; n2 = -n2; } }
    m.p.push(a[0], a[1], a[2], b[0], b[1], b[2], c[0], c[1], c[2]); m.n.push(n0, n1, n2, n0, n1, n2, n0, n1, n2);
    m.c.push(ca[0], ca[1], ca[2], cb[0], cb[1], cb[2], cc[0], cc[1], cc[2]); this.tris++;
  }
  /** planar convex polygon (world points) as a fan; per-vertex colours cs[] (arrays) */
  poly(pts, cs, h) { for (let i = 1; i + 1 < pts.length; i++) this.tri(pts[0], pts[i], pts[i + 1], h, cs[0], cs[i], cs[i + 1]); }
  /** colour with ambient-occlusion factor f (1 = full) and optional per-instance jitter */
  col(hex, f = 1) { const l = lin(hex); return f === 1 ? l : [l[0] * f, l[1] * f, l[2] * f]; }
  // ---- primitives ----
  /** box standing on y; o: { ry (about its own centre), ao (0..1 darkening at the base), bottom, top (default true), tcol (roof colour), sy (taper: top scale 0..1) } */
  box(x, y, z, w, h, d, col, o = {}) {
    const ry = o.ry || 0, cr = Math.cos(ry), sr = Math.sin(ry), hw = w / 2, hd = d / 2, ao = o.ao ?? this.ao, tp = o.taper ?? 1;
    const lo = this.col(col, 1 - ao), hi = this.col(col, 1), tcol = this.col(o.tcol ?? col, 1);
    const q = (px, pz, yy, k) => { const sx = px * k, sz = pz * k; return this.P(x + sx * cr + sz * sr, y + yy, z - sx * sr + sz * cr); };
    const B = [q(-hw, -hd, 0, 1), q(hw, -hd, 0, 1), q(hw, hd, 0, 1), q(-hw, hd, 0, 1)], T = [q(-hw, -hd, h, tp), q(hw, -hd, h, tp), q(hw, hd, h, tp), q(-hw, hd, h, tp)];
    const hint = this.P(x, y + h / 2, z);
    for (let i = 0; i < 4; i++) { const j = (i + 1) & 3; this.poly([B[i], B[j], T[j], T[i]], [lo, lo, hi, hi], hint); }
    if (o.top !== false) this.poly([T[0], T[1], T[2], T[3]], [tcol, tcol, tcol, tcol], hint);
    if (o.bottom) this.poly([B[0], B[1], B[2], B[3]], [lo, lo, lo, lo], hint);
    return this;
  }
  /** triangular prism (gable roof): base w x d on y, ridge height h along local z (or x with ridgeX). Gable ends are triangles. */
  prism(x, y, z, w, h, d, col, o = {}) {
    const ry = o.ry || 0, cr = Math.cos(ry), sr = Math.sin(ry), a = o.ridgeX ? d : w, L = o.ridgeX ? w : d, hl = L / 2, ha = a / 2, ao = o.ao ?? 0, lo = this.col(col, 1 - ao), hi = this.col(col, 1), c2 = this.col(o.col2 ?? col, 1);
    const q = (u, v, yy) => { const px = o.ridgeX ? v : u, pz = o.ridgeX ? u : v; return this.P(x + px * cr + pz * sr, y + yy, z - px * sr + pz * cr); };   // u: across the ridge, v: along it
    const A0 = q(-ha, -hl, 0), A1 = q(ha, -hl, 0), A2 = q(ha, hl, 0), A3 = q(-ha, hl, 0), R0 = q(0, -hl, h), R1 = q(0, hl, h), hint = this.P(x, y + h * 0.3, z);
    this.poly([A0, R0, R1, A3], [lo, hi, hi, lo], hint); this.poly([A1, A2, R1, R0], [lo, lo, hi, hi], hint);
    this.tri(A0, A1, R0, hint, c2, c2, c2); this.tri(A2, A3, R1, hint, c2, c2, c2);
    if (o.bottom) this.poly([A0, A1, A2, A3], [lo, lo, lo, lo], hint);
    return this;
  }
  /** house = walls + gable roof (the workhorse: 16 triangles) */
  gable(x, y, z, w, d, hw, hr, wall, roof, o = {}) {
    const ry = o.ry || 0, ov = o.over ?? 1.1;
    this.box(x, y, z, w, hw, d, wall, { ry, ao: o.ao ?? 0.28, top: false });
    this.prism(x, y + hw, z, w * ov, hr, d * ov, roof, { ry, ridgeX: !!o.ridgeX, col2: o.gable ?? wall, ao: 0.1 });
    return this;
  }
  /** vertical (tapered) cylinder; o: { cap (top disc, default true), ao, ry, tcol } */
  cyl(x, y, z, r0, r1, h, seg, col, o = {}) {
    const ao = o.ao ?? this.ao, lo = this.col(col, 1 - ao), hi = this.col(col, 1), tcol = this.col(o.tcol ?? col, 1), ry = o.ry || 0, hint = this.P(x, y + h / 2, z); const top = [], bot = [];
    for (let i = 0; i < seg; i++) { const a = ry + (i / seg) * TAU, cs = Math.cos(a), sn = Math.sin(a); bot.push(this.P(x + cs * r0, y, z + sn * r0)); top.push(this.P(x + cs * r1, y + h, z + sn * r1)); }
    for (let i = 0; i < seg; i++) { const j = (i + 1) % seg; if (r1 < 1e-6) this.tri(bot[i], bot[j], top[i], hint, lo, lo, hi); else this.poly([bot[i], bot[j], top[j], top[i]], [lo, lo, hi, hi], hint); }
    if (o.cap !== false && r1 > 1e-6) this.poly(top, top.map(() => tcol), hint);
    if (o.bottom) this.poly(bot, bot.map(() => lo), hint);
    return this;
  }
  cone(x, y, z, r, h, seg, col, o = {}) { return this.cyl(x, y, z, r, 0, h, seg, col, o); }
  /** horizontal cylinder / beam along local z (hull, fuselage, pipe), tapered: radius r0 at z0 and r1 at z1 */
  tube(x, y, z, r0, r1, len, seg, col, o = {}) {
    const ao = o.ao ?? 0.25, hi = this.col(col, 1), lo = this.col(col, 1 - ao), hint = this.P(x, y, z + len / 2), A = [], B = [], rot = o.rot || 0, sx = o.sx ?? 1, sy = o.sy ?? 1;
    for (let i = 0; i < seg; i++) { const a = (i / seg) * TAU + rot, cs = Math.cos(a), sn = Math.sin(a); A.push(this.P(x + cs * r0 * sx, y + sn * r0 * sy, z)); B.push(this.P(x + cs * r1 * sx, y + sn * r1 * sy, z + len)); }
    for (let i = 0; i < seg; i++) { const j = (i + 1) % seg, up = (Math.sin(((i + 0.5) / seg) * TAU + rot) + 1) / 2, ca = this.col(col, 1 - ao * (1 - up)); this.poly([A[i], A[j], B[j], B[i]], [ca, ca, ca, ca], hint); }
    if (o.capEnd !== false && r1 > 1e-6) this.poly(B, B.map(() => hi), hint);
    if (o.capStart) this.poly(A, A.map(() => lo), hint);
    return this;
  }
  /** low-poly rounded blob: 'oct' 8 tris, 'hex' 12 tris (hexagonal bipyramid), 'ico' 20 tris; sy squashes / stretches. Bottom half is flattened to `flat` (0 = full ball, 1 = flat bottom) */
  ball(x, y, z, r, col, o = {}) {
    const det = o.det || 'hex', sy = o.sy ?? 1, sx = o.sx ?? 1, sz = o.sz ?? 1, rot = o.rot || 0, cy0 = y + r * sy, lo = this.col(col, 1 - (o.ao ?? 0.3)), hi = this.col(col, 1), mid = this.col(col, 1 - (o.ao ?? 0.3) * 0.4);
    const Q = (u, v, w2) => this.P(x + (u * Math.cos(rot) + w2 * Math.sin(rot)) * r * sx, cy0 + v * r * sy, z + (-u * Math.sin(rot) + w2 * Math.cos(rot)) * r * sz), hint = this.P(x, cy0, z);
    if (det === 'oct') { const t = Q(0, 1, 0), bt = Q(0, o.flat ? -0.4 : -1, 0), e = [Q(1, 0, 0), Q(0, 0, 1), Q(-1, 0, 0), Q(0, 0, -1)]; for (let i = 0; i < 4; i++) { const j = (i + 1) & 3; this.tri(e[i], e[j], t, hint, mid, mid, hi); this.tri(e[j], e[i], bt, hint, mid, mid, lo); } }
    else if (det === 'hex') { const t = Q(0, 1, 0), bt = Q(0, o.flat ? -0.35 : -1, 0), e = []; for (let i = 0; i < 6; i++) { const a = (i / 6) * TAU; e.push(Q(Math.cos(a), 0.0, Math.sin(a))); } for (let i = 0; i < 6; i++) { const j = (i + 1) % 6; this.tri(e[i], e[j], t, hint, mid, mid, hi); this.tri(e[j], e[i], bt, hint, mid, mid, lo); } }
    else { // icosahedron
      const p = (1 + Math.sqrt(5)) / 2, n = Math.hypot(1, p), a = 1 / n, b = p / n, V = [[-a, b, 0], [a, b, 0], [-a, -b, 0], [a, -b, 0], [0, -a, b], [0, a, b], [0, -a, -b], [0, a, -b], [b, 0, -a], [b, 0, a], [-b, 0, -a], [-b, 0, a]].map(([u, v, w2]) => Q(u, v, w2));
      const F = [[0, 11, 5], [0, 5, 1], [0, 1, 7], [0, 7, 10], [0, 10, 11], [1, 5, 9], [5, 11, 4], [11, 10, 2], [10, 7, 6], [7, 1, 8], [3, 9, 4], [3, 4, 2], [3, 2, 6], [3, 6, 8], [3, 8, 9], [4, 9, 5], [2, 4, 11], [6, 2, 10], [8, 6, 7], [9, 8, 1]];
      for (const f of F) { const cy = (V[f[0]][1] + V[f[1]][1] + V[f[2]][1]) / 3, k = cy > cy0 + y * 0 ? hi : (cy > cy0 - r * 0.3 * sy ? mid : lo); this.tri(V[f[0]], V[f[1]], V[f[2]], hint, k, k, k); }
    }
    return this;
  }
  /** surface of revolution about the local y axis: prof = [[radius, y], ...] bottom to top; seg sides. cap closes the top ring. */
  lathe(x, y, z, prof, seg, col, o = {}) {
    const rings = [], ao = o.ao ?? this.ao, ry = o.ry || 0, ymax = prof[prof.length - 1][1] || 1, hint = this.P(x, y + ymax * 0.5, z);
    for (const [r, h] of prof) { const row = []; for (let i = 0; i < seg; i++) { const a = ry + (i / seg) * TAU; row.push(this.P(x + Math.cos(a) * r, y + h, z + Math.sin(a) * r)); } rings.push(row); }
    for (let k = 0; k + 1 < rings.length; k++) {
      const c0 = this.col(col, 1 - ao * (1 - prof[k][1] / ymax)), c1 = this.col(col, 1 - ao * (1 - prof[k + 1][1] / ymax));
      for (let i = 0; i < seg; i++) { const j = (i + 1) % seg, a = rings[k], b = rings[k + 1]; if (prof[k + 1][0] < 1e-6) this.tri(a[i], a[j], b[i], hint, c0, c0, c1); else if (prof[k][0] < 1e-6) this.tri(a[i], b[j], b[i], hint, c0, c1, c1); else this.poly([a[i], a[j], b[j], b[i]], [c0, c0, c1, c1], hint); }
    }
    if (o.cap) { const t = rings[rings.length - 1], c = this.col(o.tcol ?? col, 1); this.poly(t, t.map(() => c), hint); }
    return this;
  }
  /** convex polygon prism: outline pts [[x,z],...] (local), from y to y + h, no bottom; hs = height scale per point optional (for wedge hulls) */
  extrude(x, y, z, pts, h, col, o = {}) {
    const ry = o.ry || 0, cr = Math.cos(ry), sr = Math.sin(ry), ao = o.ao ?? this.ao, lo = this.col(col, 1 - ao), hi = this.col(col, 1), tcol = this.col(o.tcol ?? col, 1), hint = this.P(x, y + h / 2, z);
    const B = pts.map(([u, v]) => this.P(x + u * cr + v * sr, y, z - u * sr + v * cr)), T = pts.map(([u, v], i) => this.P(x + u * cr + v * sr, y + h * (o.hs ? o.hs[i] : 1), z - u * sr + v * cr)), n = pts.length;
    for (let i = 0; i < n; i++) { const j = (i + 1) % n; this.poly([B[i], B[j], T[j], T[i]], [lo, lo, hi, hi], hint); }
    if (o.top !== false) this.poly(T, T.map(() => tcol), hint);
    return this;
  }
  /** flat horizontal polygon (ground patch, runway, quay): pts [[x,z]..] at height y, facing up */
  plate(x, y, z, pts, col, o = {}) {
    const ry = o.ry || 0, cr = Math.cos(ry), sr = Math.sin(ry), c = this.col(col, 1), P = pts.map(([u, v]) => this.P(x + u * cr + v * sr, y, z - u * sr + v * cr)), hint = this.P(x, y - 1, z);
    this.poly(P, P.map(() => c), hint); return this;
  }
  /** flat rectangle on the ground (w x d) */
  slab(x, y, z, w, d, col, o = {}) { return this.plate(x, y, z, [[-w / 2, -d / 2], [w / 2, -d / 2], [w / 2, d / 2], [-w / 2, d / 2]], col, o); }
  /** regular polygon disc */
  disc(x, y, z, r, seg, col, o = {}) { const p = []; for (let i = 0; i < seg; i++) { const a = (i / seg) * TAU; p.push([Math.cos(a) * r, Math.sin(a) * r * (o.sz ?? 1)]); } return this.plate(x, y, z, p, col, o); }
  /** thin two-sided flat quad (wing, blade, sail, wire): a -> b is the long axis, `w` the width in the plane's local x (rotated by `roll` about the long axis) */
  fin(a, b, w, col, o = {}) {
    const dx = b[0] - a[0], dy = b[1] - a[1], dz = b[2] - a[2], L = Math.hypot(dx, dy, dz) || 1; let ux = dx / L, uy = dy / L, uz = dz / L;
    // side vector: perpendicular to the axis, in the plane chosen by roll (0: horizontal-ish, pi/2: vertical-ish)
    let sx = -uz, sy = 0, sz = ux; if (Math.hypot(sx, sz) < 1e-4) { sx = 1; sy = 0; sz = 0; } const sl = Math.hypot(sx, sy, sz); sx /= sl; sy /= sl; sz /= sl;
    const tx = uy * sz - uz * sy, ty = uz * sx - ux * sz, tz = ux * sy - uy * sx, rr = o.roll || 0, cr = Math.cos(rr), sr = Math.sin(rr), wx = sx * cr + tx * sr, wy = sy * cr + ty * sr, wz = sz * cr + tz * sr, h2 = w / 2, t2 = (o.taper ?? 1) * h2;
    const A0 = this.P(a[0] - wx * h2, a[1] - wy * h2, a[2] - wz * h2), A1 = this.P(a[0] + wx * h2, a[1] + wy * h2, a[2] + wz * h2), B0 = this.P(b[0] - wx * t2, b[1] - wy * t2, b[2] - wz * t2), B1 = this.P(b[0] + wx * t2, b[1] + wy * t2, b[2] + wz * t2), c = this.col(col, 1);
    this.tri(A0, A1, B1, null, c, c, c); this.tri(A0, B1, B0, null, c, c, c); if (!o.one) { this.tri(A0, B1, A1, null, c, c, c); this.tri(A0, B0, B1, null, c, c, c); }
    return this;
  }
  /** square-section bar from a to b (8 triangles, open ends); thick in metres */
  bar(a, b, thick, col, o = {}) {
    const dx = b[0] - a[0], dy = b[1] - a[1], dz = b[2] - a[2], L = Math.hypot(dx, dy, dz) || 1, ux = dx / L, uy = dy / L, uz = dz / L; let sx = -uz, sy = 0, sz = ux; const sl = Math.hypot(sx, sz); if (sl < 1e-4) { sx = 1; sz = 0; } else { sx /= sl; sz /= sl; }
    const tx = uy * sz - uz * sy, ty = uz * sx - ux * sz, tz = ux * sy - uy * sx, h = thick / 2, hint = this.P((a[0] + b[0]) / 2, (a[1] + b[1]) / 2, (a[2] + b[2]) / 2), c = this.col(col, 1), c2 = this.col(col, 1 - (o.ao ?? 0.2));
    const cs = [[-1, -1], [1, -1], [1, 1], [-1, 1]], A = cs.map(([p, q]) => this.P(a[0] + (sx * p + tx * q) * h, a[1] + (sy * p + ty * q) * h, a[2] + (sz * p + tz * q) * h)), B = cs.map(([p, q]) => this.P(b[0] + (sx * p + tx * q) * h, b[1] + (sy * p + ty * q) * h, b[2] + (sz * p + tz * q) * h));
    for (let i = 0; i < 4; i++) { const j = (i + 1) & 3; this.poly([A[i], A[j], B[j], B[i]], [c2, c2, c, c], hint); }
    return this;
  }
}

/** build a kind: build(g, m) with a Geo bound to the Model m */
export const geo = (fn) => (m) => { const g = new Geo(m); fn(g, m); };

/** classic towers / buildings shared by city, town, capital kinds. Facade = body colour; roof = darker slab; optional crown. */
export function building(g, x, z, w, d, h, col, o = {}) {
  g.box(x, 0, z, w, h, d, col, { ao: o.ao ?? 0.3, tcol: o.roof ?? 0x5a5e66, ry: o.ry || 0 });
  if (o.setback) { const w2 = w * 0.62, d2 = d * 0.62, h2 = h * o.setback; g.box(x, h, z, w2, h2, d2, o.col2 ?? col, { ao: 0.12, tcol: o.roof ?? 0x5a5e66, ry: o.ry || 0 }); if (o.spire) g.cone(x, h + h2, z, w2 * 0.12, o.spire, 4, 0xcfd2d6); }
  else if (o.spire) g.cone(x, h, z, Math.min(w, d) * 0.14, o.spire, 4, 0xcfd2d6);
}
