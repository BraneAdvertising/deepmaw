// Shared model parts for the T1 / T2 kinds (built on t12_geo.js). Everything is a few dozen triangles: houses 24, trees 20-30, turbines 34, vehicles 20-50.
import { hash } from './t12_geo.js';

export const WALL = [0xf3ead8, 0xeadbb8, 0xdcc9a4, 0xf6f1e7, 0xd5dce2, 0xe4bd98, 0xecd0a6, 0xc9d7c0];
export const ROOF = [0xb04a34, 0x93402e, 0x56606e, 0xc0583a, 0x7a5040, 0x9a4e36, 0x6d6a66];
export const TREEC = [0x3f8a3a, 0x4f9a40, 0x377a34, 0x62a640], PINEC = [0x2a6a3a, 0x24603a, 0x317545];
export const GLASS = 0x2c4258, DARK = 0x2a2c30, CONC = 0xb9bab5, STEEL = 0x8f979f, WHITE = 0xf2f2ee, RED = 0xc9473a, YEL = 0xe0a82a, SAND = 0xd8c48e, GRASS = 0x7ea450;
export const BOX_COLS = [0xc94a3a, 0x2f6aa8, 0xe0a82a, 0x3a8a5a, 0xd8d8d0, 0x7a3a8a, 0xe06a2a];

/** gabled house of footprint w x d, wall height hw, roof rise hr at (x,z) turned by yaw; i picks the palette */
export function house(g, x, z, w, d, hw, hr, i = 0, yaw = 0, chim = true) {
  g.push(x, 0, z, yaw); g.gable(0, 0, 0, w, d, hw, hr, WALL[i % WALL.length], ROOF[(i * 3 + 1) % ROOF.length]);
  if (chim) g.box(w * 0.22, hw + hr * 0.35, -d * 0.12, w * 0.12, hr * 0.7, w * 0.12, 0x8a7f76, { ao: 0.15 });
  g.pop();
}
/** broadleaf tree of height H: tapered trunk (8 tris) + hex blob (12) [+ oct blob (8)] */
export function tree(g, x, z, H, i = 0, two = true) {
  g.cyl(x, 0, z, H * 0.055, H * 0.035, H * 0.42, 4, 0x6b4a2c, { cap: false });
  g.ball(x, H * 0.24, z, H * 0.32, TREEC[i & 3], { det: 'hex', sy: 1.15, ao: 0.4 });
  if (two) g.ball(x + H * 0.15, H * 0.2, z + H * 0.05, H * 0.2, TREEC[(i + 1) & 3], { det: 'oct', ao: 0.35 });
}
/** conifer of height H: three stacked 5-sided cones (15 tris) + stub (8) */
export function pine(g, x, z, H, i = 0, stub = true) {
  if (stub) g.cyl(x, 0, z, H * 0.045, H * 0.035, H * 0.2, 4, 0x5a3e28, { cap: false });
  for (let k = 0; k < 3; k++) g.cone(x, H * (0.12 + k * 0.25), z, H * (0.3 - k * 0.07), H * (0.42 - k * 0.04), 5, PINEC[(i + k) % 3], { ao: 0.35 });
}
/** a patch of woodland: n trees inside radius r (no trunks, cheaper) */
export function grove(g, x, z, r, n, H, seed = 0) {
  for (let i = 0; i < n; i++) {
    const a = hash(seed + i * 3.1) * 6.283, d = r * Math.sqrt(hash(seed + i * 5.7 + 1)), hh = H * (0.8 + 0.5 * hash(seed + i * 7.3 + 2)), px = x + Math.cos(a) * d, pz = z + Math.sin(a) * d;
    if (i % 3 === 2) g.cone(px, 0, pz, hh * 0.3, hh, 6, PINEC[i % 3], { ao: 0.4 }); else g.ball(px, 0, pz, hh * 0.34, TREEC[i & 3], { det: 'hex', sy: 1.2, ao: 0.42 });
  }
}
/** wind turbine of tower height H at (x,z), rotor facing yaw: tapered tower (12), nacelle (10), three blades (12) */
export function turbine(g, x, z, H, yaw = 0, rot = 0) {
  g.push(x, 0, z, yaw);
  g.cyl(0, 0, 0, H * 0.035, H * 0.018, H, 6, 0xf1f1ee, { cap: false, ao: 0.25 });
  g.box(0, H, -H * 0.03, H * 0.055, H * 0.05, H * 0.16, 0xe8e8e4, { ao: 0.2 });
  for (let b = 0; b < 3; b++) { const a = rot + b * 2.094, L = H * 0.52; g.fin([0, H + H * 0.025, H * 0.075], [Math.sin(a) * L, H + H * 0.025 + Math.cos(a) * L, H * 0.075], H * 0.03, 0xf6f6f4, { roll: 1.5708 - a, taper: 0.35 }); }
  g.pop();
}
/** hyperboloid cooling tower (lathe, n sides) */
export function coolingTower(g, x, z, r, h, seg = 8, col = 0xd8d6cf) {
  g.lathe(x, 0, z, [[r, 0], [r * 0.78, h * 0.55], [r * 0.82, h]], seg, col, { ao: 0.3 });
}
/** truss-like transmission pylon of height H (36 tris) with three wire spans along +z of length L (24 tris) */
export function pylon(g, x, z, H, yaw, L = 0) {
  g.push(x, 0, z, yaw);
  g.box(0, 0, 0, H * 0.2, H * 0.78, H * 0.2, 0x8a929a, { top: false, taper: 0.3, ao: 0.3 });
  g.box(0, H * 0.58, 0, H * 0.7, H * 0.04, H * 0.05, 0x7a828a, { ao: 0.1 }); g.box(0, H * 0.78, 0, H * 0.46, H * 0.04, H * 0.05, 0x7a828a, { ao: 0.1 });
  g.box(0, H * 0.78, 0, H * 0.06, H * 0.22, H * 0.06, 0x7a828a, { ao: 0.1 });
  if (L > 0) for (const [wx, wy] of [[-H * 0.33, H * 0.6], [H * 0.33, H * 0.6], [0, H * 0.78]]) {
    g.fin([wx, wy, 0], [wx, wy - H * 0.1, L * 0.5], H * 0.015, 0x2a2c30, { roll: 1.1 }); g.fin([wx, wy - H * 0.1, L * 0.5], [wx, wy, L], H * 0.015, 0x2a2c30, { roll: 1.1 });
  }
  g.pop();
}
/** road car of length L (20 tris) pointing +z; the colour comes from the instance tint */
export function car(g, L = 0.2) {
  g.box(0, L * 0.06, 0, L * 0.46, L * 0.17, L, 0xffffff, { ao: 0.35 });
  g.box(0, L * 0.23, -L * 0.06, L * 0.4, L * 0.15, L * 0.5, GLASS, { taper: 0.78, ao: 0.1, tcol: 0xe9e9e9 });
}
/** farm tractor / lorry style small vehicle */
export function tractor(g, L = 0.28) {
  g.box(0, L * 0.12, L * 0.18, L * 0.3, L * 0.22, L * 0.5, 0x2e8a3c, { ao: 0.3 }); g.box(0, L * 0.3, -L * 0.1, L * 0.26, L * 0.28, L * 0.3, 0x35a048, { taper: 0.85, ao: 0.2 });
  g.box(-L * 0.19, 0, -L * 0.1, L * 0.1, L * 0.34, L * 0.34, 0x222224, { ao: 0.2 }); g.box(L * 0.19, 0, -L * 0.1, L * 0.1, L * 0.34, L * 0.34, 0x222224, { ao: 0.2 });
  g.box(0, 0, L * 0.34, L * 0.38, L * 0.14, L * 0.12, 0x222224, { ao: 0.2 });
}
/** simple military tank (28 tris) pointing +z */
export function tank(g, x, z, yaw, L = 1, col = 0x5a6a48) {
  g.push(x, 0, z, yaw);
  g.box(0, L * 0.06, 0, L * 0.5, L * 0.18, L, col, { taper: 0.88, ao: 0.35 }); g.box(0, L * 0.24, -L * 0.04, L * 0.34, L * 0.14, L * 0.42, col, { taper: 0.8, ao: 0.2 });
  g.bar([0, L * 0.31, L * 0.12], [0, L * 0.31, L * 0.78], L * 0.05, 0x3a4234);
  g.box(-L * 0.28, 0, 0, L * 0.08, L * 0.12, L * 0.95, 0x2a2c28, { ao: 0.2 }); g.box(L * 0.28, 0, 0, L * 0.08, L * 0.12, L * 0.95, 0x2a2c28, { ao: 0.2 });
  g.pop();
}
/** fighter jet of length L pointing +z (about 28 tris) */
export function jet(g, x, y, z, yaw, L = 1, col = 0x8d98a4) {
  g.push(x, y, z, yaw);
  g.tube(0, L * 0.06, -L * 0.5, L * 0.07, L * 0.025, L, 5, col, { ao: 0.2 });
  g.fin([0, L * 0.06, -L * 0.05], [0, L * 0.06, -L * 0.3], L * 0.78, 0x7a8590, { taper: 0.1 });
  g.fin([0, L * 0.06, -L * 0.42], [0, L * 0.06, -L * 0.5], L * 0.34, 0x7a8590, { taper: 0.4 });
  g.fin([0, L * 0.07, -L * 0.36], [0, L * 0.25, -L * 0.5], L * 0.08, 0x6a747e, { roll: 1.5708, taper: 0.1 });
  g.pop();
}
/** airliner of length L pointing +z (about 50 tris) */
export function airliner(g, x, y, z, yaw, L = 1, col = 0xf0f0ee) {
  g.push(x, y, z, yaw);
  g.tube(0, L * 0.07, -L * 0.5, L * 0.07, L * 0.05, L * 0.97, 6, col, { ao: 0.25 });
  g.cone(0, L * 0.07 - 0.0, L * 0.47, L * 0.05, L * 0.12, 6, col, { ao: 0.1, ry: 0 });
  g.fin([0, L * 0.06, -L * 0.04], [0, L * 0.06, -L * 0.26], L * 0.92, 0xdcdedf, { taper: 0.2 });
  g.fin([0, L * 0.07, -L * 0.44], [0, L * 0.07, -L * 0.5], L * 0.34, 0xdcdedf, { taper: 0.3 });
  g.fin([0, L * 0.09, -L * 0.4], [0, L * 0.26, -L * 0.5], L * 0.1, 0xc9473a, { roll: 1.5708, taper: 0.1 });
  for (const sx of [-1, 1]) g.tube(sx * L * 0.19, L * 0.035, -L * 0.14, L * 0.03, L * 0.024, L * 0.12, 5, 0xb7bcc2, { capEnd: true });
  g.pop();
}
/** ship hull as a convex outline (stern flat, pointed bow): length along z, beam b, freeboard h */
export function hull(g, x, y, z, L, b, h, col, deckCol = 0xcdbfa4, o = {}) {
  const hb = b / 2, pts = [[-hb, -L / 2], [hb, -L / 2], [hb * 1.02, L * 0.18], [hb * 0.62, L * 0.4], [0, L / 2], [-hb * 0.62, L * 0.4], [-hb * 1.02, L * 0.18]];
  g.extrude(x, y, z, pts, h, col, { tcol: deckCol, ao: o.ao ?? 0.35 });
}

// ---------------------------------------------------------------------------------------------------------------------------------
// added by the T1/T2 builder: skylines, churches, silos ... (shared by both tiers)
// ---------------------------------------------------------------------------------------------------------------------------------
export const TOWER_COLS = [0x6f7f92, 0x8c98a6, 0x7a8696, 0xa3abb4, 0x5f6c80, 0xb7bbbe, 0x8f8a82, 0xc2b8a4];
/**
 * City block on a square plate of side S: G x G cells, tower heights fall off from the centre (profile exponent p), some cells are parks.
 * `h0` = lowest roof, `hMax` = highest. o: { gap (park share), ground, pal, p, crown (spires on the tallest), setback (share of towers with a setback) }  ~10-14 triangles per tower.
 */
export function skyline(g, S, G, h0, hMax, seed = 0, o = {}) {
  const cell = S / G, pal = o.pal || TOWER_COLS, gap = o.gap ?? 0.12, p = o.p ?? 2.2;
  g.slab(0, 0, 0, S * 1.0, S * 1.0, o.ground ?? 0x6c7078);
  for (let j = 0; j < G; j++) for (let i = 0; i < G; i++) {
    const x = (i - (G - 1) / 2) * cell, z = (j - (G - 1) / 2) * cell, d = Math.hypot(x, z) / (S * 0.5), n = hash(seed + i * 7.3 + j * 13.7);
    if (d > 1.04) continue;
    if (n < gap) { g.slab(x, S * 0.004, z, cell * 0.78, cell * 0.78, 0x62904a); continue; }
    const hh = (h0 + (hMax - h0) * Math.pow(Math.max(0, 1 - d * 0.88), p) * (0.25 + 0.75 * n * n)) * (0.88 + 0.24 * hash(seed + i + j * 3.1)), w = cell * (0.5 + 0.3 * hash(seed + j * 5.1 + i)), dd = cell * (0.5 + 0.3 * hash(seed + i * 2.3 + j));
    const col = pal[(i * 3 + j * 5 + (seed | 0)) % pal.length], tall = hh > h0 + (hMax - h0) * 0.55;
    if (o.setback && tall && hash(seed + i * 9 + j) < o.setback) { g.box(x, 0, z, w, hh * 0.62, dd, col, { ao: 0.32, tcol: 0x5a5e66 }); g.box(x, hh * 0.62, z, w * 0.62, hh * 0.38, dd * 0.62, col, { ao: 0.1, tcol: 0x5a5e66 }); }
    else g.box(x, 0, z, w, hh, dd, col, { ao: 0.32, tcol: 0x5a5e66, taper: tall && hash(seed + i * 3 + j * 11) < 0.35 ? 0.78 : 1 });
    if (o.crown && tall && hash(seed + i * 17 + j * 3) < 0.5) g.cone(x, hh, z, Math.min(w, dd) * 0.1, hh * 0.18, 4, 0xcfd2d6, { ao: 0 });
  }
}
/** village church: nave + square tower + pyramid spire */
export function church(g, x, z, k = 1, yaw = 0, i = 0) {
  g.push(x, 0, z, yaw, k);
  g.gable(0, 0, 0.12, 0.2, 0.36, 0.14, 0.09, 0xece4d0, 0x7a4a3a, { ao: 0.25 });
  g.box(0, 0, -0.15, 0.14, 0.38, 0.14, 0xece4d0, { ao: 0.3, top: false }); g.cone(0, 0.38, -0.15, 0.115, 0.26, 4, 0x4a5058, { ry: 0.785, ao: 0.1 });
  g.pop();
}
/** grain silo + farm shed pair */
export function silo(g, x, z, r, h, col = 0xcfd2d6) { g.cyl(x, 0, z, r, r, h, 7, col, { ao: 0.3, cap: false }); g.cone(x, h, z, r * 1.05, r * 0.55, 7, 0xa9adb2, { ao: 0.1 }); }
/** a field of round hay bales / sheep / cows laid out on a plate: used by the farm kinds */
export function bale(g, x, z, r, col = 0xd9b85a, yaw = 0) { g.push(x, 0, z, yaw); g.tube(0, r, -r * 0.9, r, r, r * 1.8, 6, col, { ao: 0.3, capEnd: true, capStart: true }); g.pop(); }
