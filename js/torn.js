// ---- CITY LIFE ---- what hangs out of a torn building: cables, pipes, ducts, lamps on one wire, curtains, a desk or a sofa on the edge (dress: quads of the building's own section mesh, called by
// js/rim.js for every broken slab edge, hash only, so the same damage always looks the same), and what still comes down for a few seconds after a blow: dust out of the cracks, late panes, sparks (shed, tornTick).
// Pictures only: no mass, no physics, no new material. Phones / low: none.
import { LO } from './model_fx.js';
import { TILE } from './textures.js';
import { SHARD } from './shards.js';

const PT = Array.from({ length: 6 }, () => [0, 0, 0]);
/** a three-sided tube through the first n points of PT */
function tube(R, n, r, tile, cr, cg, cb) { const T = (s) => (tile === TILE.CLOTH ? 0.96 - 0.92 * s / (n - 1) : 0.2 + 0.3 * (s & 1));
  for (let s = 0; s + 1 < n; s++) { const A = PT[s], B = PT[s + 1], dx = B[0] - A[0], dy = B[1] - A[1], dz = B[2] - A[2], l = Math.hypot(dx, dy, dz) || 1; let ux = -dz, uz = dx, q = Math.hypot(ux, uz); if (q < 0.05 * l) { ux = 1; uz = 0; q = 1; } ux /= q; uz /= q; const vx = dy * uz / l, vy = (dz * ux - dx * uz) / l, vz = -dy * ux / l;
    for (let k = 0; k < 3; k++) { const a = k * 2.0944, b = a + 2.0944, c0 = Math.cos(a) * r, s0 = Math.sin(a) * r, c1 = Math.cos(b) * r, s1 = Math.sin(b) * r; R.p(0, A[0] + ux * c0 + vx * s0, A[1] + vy * s0, A[2] + uz * c0 + vz * s0, 0.2, T(s), 1); R.p(1, B[0] + ux * c0 + vx * s0, B[1] + vy * s0, B[2] + uz * c0 + vz * s0, 0.2, T(s + 1), 1); R.p(2, B[0] + ux * c1 + vx * s1, B[1] + vy * s1, B[2] + uz * c1 + vz * s1, 0.4, T(s + 1), 0.82); R.p(3, A[0] + ux * c1 + vx * s1, A[1] + vy * s1, A[2] + uz * c1 + vz * s1, 0.4, T(s), 0.82); R.quad(ux * (c0 + c1) + vx * (s0 + s1), vy * (s0 + s1), uz * (c0 + c1) + vz * (s0 + s1), tile, cr, cg, cb); } }
}
/** a box with its own axes: centre c, half sizes along e1 (unit), e2 (unit), e3 = e1 x e2 */
const BX = [0, 0, 0, 0, 0, 0, 0, 0, 0];
function slab(R, x, y, z, h1, h2, h3, tile, cr, cg, cb) {
  const E = BX, F = [[0, 1, 2, h1, h2, h3], [1, 2, 0, h2, h3, h1], [2, 0, 1, h3, h1, h2]];
  for (const [a, b, c, ha, hb, hc] of F) for (let s = -1; s <= 1; s += 2) { const nx = E[c * 3] * s, ny = E[c * 3 + 1] * s, nz = E[c * 3 + 2] * s, k = 0.72 + 0.28 * Math.max(0, ny) - (ny < -0.5 ? 0.2 : 0);
    for (let q = 0; q < 4; q++) { const u = (q === 0 || q === 3 ? -1 : 1) * ha, v = (q < 2 ? -1 : 1) * hb; R.p(q, x + E[a * 3] * u + E[b * 3] * v + nx * hc, y + E[a * 3 + 1] * u + E[b * 3 + 1] * v + ny * hc, z + E[a * 3 + 2] * u + E[b * 3 + 2] * v + nz * hc, u > 0 ? 0.9 : 0.1, v > 0 ? 0.9 : 0.1, k); } R.quad(nx, ny, nz, tile, cr, cg, cb); }
}
const axes = (a, b, c, d, e, f) => { BX[0] = a; BX[1] = b; BX[2] = c; BX[3] = d; BX[4] = e; BX[5] = f; BX[6] = b * f - c * e; BX[7] = c * d - a * f; BX[8] = a * e - b * d; };
const CLOTH = [[0.62, 0.2, 0.16], [0.72, 0.68, 0.58], [0.2, 0.32, 0.42], [0.66, 0.5, 0.2], [0.3, 0.42, 0.28], [0.5, 0.36, 0.5]], SOFA = [[0.42, 0.16, 0.13], [0.2, 0.28, 0.36], [0.5, 0.42, 0.3]];

/** R: the Rim at work; the slab edge of cell (x, y, z) on side i starts at (bx, bz), runs along (ax, az) for 3 m and faces (ox, oz). yT / yB: its top and underside; ly: number of the slab */
export function dress(R, x, ly, z, i, bx, bz, ox, oz, ax, az, yT, yB, roof) {
  if (LO) return; const b = R.b, st = b.style, h = (k) => R.h(x * 13 + i * 5, ly * 7 + k * 3, z * 13 + k), off = st === 'office' || st === 'skyscraper', home = st === 'apartment' || st === 'house', at = (n, u, o, y) => { const p = PT[n]; p[0] = bx + ax * u + ox * o; p[1] = y; p[2] = bz + az * u + oz * o; };
  if (yB - 3 >= b.baseY - 0.3) {   /* under this slab there is (or was) a room */
    const a = h(1);
    if (a < 0.36) { const n = a < 0.12 ? 2 : 1; for (let q = 0; q < n; q++) { const u = 0.3 + 2.4 * h(2 + q), L = 0.5 + 1.7 * h(4 + q) * h(4 + q) + 0.3, sw = (h(6 + q) - 0.5) * 0.7, o = 0.12 + 0.3 * h(8 + q); at(0, u, -0.7, yB - 0.03); at(1, u + sw * 0.1, o * 0.4, yB - 0.14); at(2, u + sw * 0.35, o, yB - 0.3 - L * 0.4); at(3, u + sw * 0.5, o * 0.7, yB - 0.3 - L * 0.75); at(4, u + sw * 0.9, o * 0.9, yB - 0.3 - L); const c = h(10 + q); tube(R, 5, 0.017 + 0.012 * c, TILE.CLOTH, c < 0.6 ? 0.05 : 0.45, c < 0.6 ? 0.05 : c < 0.8 ? 0.12 : 0.34, c < 0.6 ? 0.055 : 0.06); } }
    else if (a < 0.47 && off) { const u = 0.8 + 1.4 * h(2), t = 0.5 + 0.7 * h(3), s = h(4) < 0.5 ? 1 : -1, cx = u + s * 0.5 * Math.cos(t), y0 = yB - 0.35; axes(ax * s * Math.cos(t), -Math.sin(t), az * s * Math.cos(t), ox, 0, oz); slab(R, bx + ax * cx - ox * 0.35, y0 - 0.5 * Math.sin(t), bz + az * cx - oz * 0.35, 0.62, 0.14, 0.045, TILE.CEIL, 1.7, 1.7, 1.6); at(0, u, -0.35, yB); at(1, u, -0.35, y0 + 0.02); tube(R, 2, 0.012, TILE.EDGE, 0.1, 0.1, 0.1); }   /* a strip light on one wire */
    else if (a < 0.6) { const u = 0.5 + 2 * h(2), o = 0.1 + 0.5 * h(3), dr = h(4) < 0.6 ? 0.5 + h(5) * 0.7 : 0, r = 0.045 + 0.05 * h(6), c = h(7); at(0, u, -1.3, yB - 0.22); at(1, u, o, yB - 0.24 - 0.1 * h(8)); if (dr) at(2, u + (h(9) - 0.5) * 0.3, o + 0.18, yB - 0.24 - dr); tube(R, dr ? 3 : 2, r, TILE.METAL, c < 0.4 ? 0.62 : 0.5, c < 0.4 ? 0.36 : 0.52, c < 0.4 ? 0.22 : 0.54); }
    else if (a < 0.68 && !home) { const u = 0.7 + 1.6 * h(2), t = 0.25 + 0.5 * h(3); axes(ox * Math.cos(t), -Math.sin(t), oz * Math.cos(t), ax, 0, az); slab(R, bx + ax * u - ox * 0.35, yB - 0.42 - 0.35 * Math.sin(t), bz + az * u - oz * 0.35, 0.85, 0.26, 0.19, TILE.METAL, 0.72, 0.74, 0.76); }   /* an air duct that has come down at one end */
    else if (a < 0.86 && home) { const C = CLOTH[(h(2) * 6) | 0], u0 = 0.15 + h(3) * 1.2, w = 0.34, L = 1.2 + 0.9 * h(4); for (let q = 0; q < 4; q++) { const l0 = L * (0.7 + 0.5 * h(11 + q)), l1 = L * (0.7 + 0.5 * h(12 + q)), o0 = q & 1 ? 0.1 : -0.04, o1 = q & 1 ? -0.04 : 0.1, f = 0.12 + 0.2 * h(5); for (let s = 0; s < 2; s++) { at(0, u0 + q * w, o0, yB - 0.05); at(1, u0 + q * w + w, o1, yB - 0.05); at(2, u0 + q * w + w + 0.08, o1 + f, yB - l1); at(3, u0 + q * w + 0.08, o0 + f, yB - l0); for (let k = 0; k < 4; k++) R.p(k, PT[k][0], PT[k][1], PT[k][2], k === 1 || k === 2 ? 0.8 : 0.3, k > 1 ? 0.05 : 0.95, (q & 1 ? 0.78 : 1) * (s ? 0.7 : 1)); R.quad(s ? -ox : ox, 0, s ? -oz : oz, TILE.CLOTH, C[0] * 1.15, C[1] * 1.15, C[2] * 1.15); } } }
  }
  if (!roof && ly > 1) { const a = h(20);   /* on this slab a room has lost its front: something stands on the brink */
    if (a < 0.1) { const u = 0.8 + 1.4 * h(21), t = 0.22 + 0.25 * h(22), tw = (h(23) - 0.5) * 0.9, c = Math.cos(tw), s = Math.sin(tw), wx = ax * c - ox * s, wz = az * c - oz * s, fx = ox * c + ax * s, fz = oz * c + az * s, X = bx + ax * u - ox * 0.05, Z = bz + az * u - oz * 0.05;
      if (off) { axes(wx, 0, wz, fx * Math.cos(t), -Math.sin(t), fz * Math.cos(t)); slab(R, X, yT + 0.72, Z, 0.7, 0.38, 0.025, TILE.WOOD, 0.9, 0.78, 0.62); for (const q of [-1, 1]) slab(R, X + wx * q * 0.64 + fx * 0.36 * Math.sin(t), yT + 0.36, Z + wz * q * 0.64 + fz * 0.36 * Math.sin(t), 0.025, 0.36, 0.35, TILE.EDGE, 0.5, 0.5, 0.52); }
      else { const C = SOFA[(h(24) * 3) | 0], m = home ? 1.6 : 1; axes(wx, 0, wz, fx * Math.cos(t), -Math.sin(t), fz * Math.cos(t)); if (home) { slab(R, X, yT + 0.3, Z, 0.85, 0.4, 0.2, TILE.CARPET, C[0] * m, C[1] * m, C[2] * m); slab(R, X - fx * 0.36, yT + 0.62, Z - fz * 0.36, 0.85, 0.1, 0.32, TILE.CARPET, C[0] * m * 0.9, C[1] * m * 0.9, C[2] * m * 0.9); } else slab(R, X, yT + 0.42, Z, 0.45, 0.45, 0.4, TILE.WOOD, 1, 0.82, 0.6); } } }
}

/* ---- after the blow ---- */
let _E = null; export const TORN = { slid: 0 };   /* slid: things that went over an edge (tests) */
const N = 24, Q = Array.from({ length: N }, () => ({ t: 0, x: 0, y: 0, z: 0, dark: false, g: 0, d: 0, w: 0, f: 0, s: 0, c: 0, b: null, i: 0, j: 0, k: 0 })); let qi = 0;
const L = Array.from({ length: 12 }, () => ({ e: null, t: 0, dx: 0, dz: 0, p0: 0 }));   /* things and people sliding toward the edge */
/** cells rb[0 .. nr) = [i, j, k]* of building b have just gone: remember a few places where the slab above still stands */
export function shed(G, b, rb, nr) {
  if (LO) return; const n = nr / 3, k = Math.max(1, Math.floor(n / 6)); let made = 0;
  for (let q = 0; q < n && made < 6; q += k) { const i = rb[q * 3], kz = rb[q * 3 + 2]; let j = rb[q * 3 + 1]; const j0 = j; while (j + 1 < b.ny && !b.has(i, j + 1, kz)) j++; const roof = j + 1 >= b.ny;
    const e = Q[qi = (qi + 1) % N]; e.b = b; e.i = i; e.j = j0; e.k = kz; e.t = 2.5 + Math.random() * 4; e.d = Math.random() * 0.2; e.g = roof ? 0 : 0.25 + Math.random() * 1.1; e.f = 0.35 + Math.random() * 1.6; e.s = !roof && Math.random() < 0.6 ? 0.8 + Math.random() * 2.2 : 0; e.c = !roof && Math.random() < 0.5 ? 1.4 : 0; e.w = Math.random(); e.roof = roof; e.x = b.x0 + (i + 0.5) * 3; e.y = b.baseY + (j + 1) * 3 - 0.1; e.z = b.z0 + (kz + 0.5) * 3; e.dark = !!b.dark; made++; }
}
/* what stood in the rooms beside the hole loses its hold: it slides to the edge (L) and falls. The same things with the same mass: they only lie in the street now, or are run away on foot */
function slip(G, q) {
  const b = q.b, E = G.ents; if (!b || b.count <= 0 || !b.entities || G.tier) return; let n = 0;
  for (const e of b.entities) { if (n >= 2) break; if (!e.alive || e.abs || e.phys || !e.indoor || !e.cell || e.mark) continue; const c = e.cell; if (Math.abs(c[0] - q.i) + Math.abs(c[2] - q.k) !== 1 || Math.abs(c[1] - q.j) > 1 || !b.has(c[0], c[1], c[2]) || b.has(q.i, c[1], q.k)) continue;
    const l = L.find((o) => !o.e); if (!l) return; const hx = q.x - (b.x0 + (c[0] + 0.5) * 3), hz = q.z - (b.z0 + (c[2] + 0.5) * 3), d = Math.hypot(hx, hz) || 1; l.e = e; l.t = 0; l.dx = hx / d; l.dz = hz / d; l.p0 = e.pitch; e.mark = 1; n++; }
}
function slide(G, l, dt) {
  const e = l.e, E = G.ents, b = e.bld; l.t += dt; if (!e.alive || e.abs || e.phys || !b) { l.e = null; return; }
  const v = Math.min(3.2, 0.6 + 4.5 * l.t * l.t), edge = l.dx ? (l.dx > 0 ? b.x0 + (e.cell[0] + 1) * 3 : b.x0 + e.cell[0] * 3) - e.x : 0, edgz = l.dz ? (l.dz > 0 ? b.z0 + (e.cell[2] + 1) * 3 : b.z0 + e.cell[2] * 3) - e.z : 0, left = edge * l.dx + edgz * l.dz;
  e.x += l.dx * v * dt; e.z += l.dz * v * dt; e.pitch = 0.05 * Math.sin(l.t * 21) + 0.22 * Math.min(1, l.t); E.write(e);
  if (left > 0.15 && l.t < 2.4) return; l.e = null; if (e.spec) b.eatenFurn.add(e.spec);   /* it does not come back when the floor is furnished again */
  TORN.slid++; e.cell = null; e.indoor = false; e.fixedY = null; if (e.ai === 'walker') e.area = { x: e.x + l.dx * 5, z: e.z + l.dz * 5, hx: 5, hz: 5 }; E.launch(e, l.dx * (1.2 + v * 0.5), 0.6, l.dz * (1.2 + v * 0.5), 2.2);
}
/** every step (js/wreckage.js wreckTick) */
export function tornTick(G, dt) {
  if (LO) return; const fx = G.fx, P = G.player; if (G.ents !== _E) { _E = G.ents; tornClear(); }   /* another world */
  for (const l of L) if (l.e) slide(G, l, dt);
  for (const e of Q) { if (e.t <= 0) { if (e.b) e.b = null; continue; } e.t -= dt; if (P && Math.abs(P.x - e.x) + Math.abs(P.z - e.z) > 110) { e.t = 0; continue; }
    if (e.f > 0 && (e.f -= dt) <= 0) slip(G, e); if (e.roof) continue;
    if ((e.d -= dt) <= 0) { const heavy = e.c > 0 && e.t < 5; e.d = heavy ? 0.045 : 0.07 + Math.random() * 0.12 * (1 + 4 / (e.t + 1)); if (heavy) { e.c -= 0.045; const a = e.i & 1; for (let q = 0; q < 3; q++) { const u = (Math.random() - 0.5) * 3, v = (Math.random() - 0.5) * 0.4; fx.dust(e.x + (a ? u : v), e.y, e.z + (a ? v : u), 0.85, 1, 0xd9d2c4, -6.5); } }   /* a crack runs full: a curtain of dust */ else fx.dust(e.x + (Math.random() - 0.5) * 2.4, e.y, e.z + (Math.random() - 0.5) * 2.4, 0.5, 1, 0xd6cebf, -9); }
    if (e.s > 0 && (e.s -= dt) <= 0) { const m = SL; m.vx = (Math.random() - 0.5) * 0.8; m.vz = (Math.random() - 0.5) * 0.8; m.vy = -0.5; fx.addDebris(e.x + (Math.random() - 0.5) * 1.6, e.y - 0.3, e.z + (Math.random() - 0.5) * 1.6, 0.9 + Math.random() * 0.9, 0x9a968c, m); fx.dust(e.x, e.y - 0.2, e.z, 0.9, 2, 0xb8ae9c, -2); }   /* a piece of ceiling lets go late */
    if (e.g > 0 && (e.g -= dt) <= 0) { if (e.w < 0.6) for (let q = 0; q < 3; q++) fx.glassShards(e.x + (q - 1) * 0.8, e.y + 0.6, e.z, 3, 0.45, 0, 0); else if (!e.dark) fx.sparks(e.x, e.y - 0.5, e.z, 0.7, 7, 0xbfe6ff); } }
}
const SL = { vx: 0, vy: 0, vz: 0, life: 7, kind: SHARD.masonry, gen: 1, stretch: [1, 0.22, 0.75] };
export const tornClear = () => { for (const e of Q) { e.t = 0; e.b = null; } for (const l of L) l.e = null; };
/* a falling tower pushes the air out before it: the windows of its neighbours go */
const WV = { x: 0, y: 0, z: 0, m: { R: 0 }, max: 0, L: 1, glass: 0, front: 0, v: 90 }, _nb = [];
export function blow(D, c, x, z) {
  const G = D.game, A = D.abil; if (LO || !A || !A.shatter || G.tier || !(c.n > 60)) return; WV.x = x; WV.z = z; WV.y = c.g0 + 6; WV.max = Math.min(70, 18 + Math.sqrt(c.n) * 1.6); WV.glass = 420; for (const b of G.city.nearBuildings(x, z, WV.max, _nb)) if (b !== c.b && b.count > 0) { const d = Math.hypot(b.cx - x, b.cz - z); A.shatter(WV, b, Math.max(0.15, 1 - d / (WV.max + b.rad))); }
}
