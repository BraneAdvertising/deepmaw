import { RNG, TAU, clamp } from './util.js';
import { PITCH, HALF } from './city.js';
import { PLAT } from './world.js';
import { CELL } from './building.js';
import { KINDS } from './kinds.js';

// ------------------------------------------------------------------
// ---- CITY ---- district planning + special blocks for the tier-0 city.
// The lattice (PITCH 80, blocks on a regular grid, road graph on the block corners) is unchanged; on top of it
//  * planCity() gives every block a district (downtown core, finance, mid-rise, residential, suburb, old town, harbour, factory), a facade family
//    and a night-lighting factor, picks 3-5 landmark towers, and claims "superblocks" (merged lattice cells whose inner roads are removed):
//    lake park (2x2), stadium, station with rail yard, airfield (2x1) - plus single-block landmark plazas;
//  * buildSuper / buildLandmark / buildHarbour / buildFactory build those blocks;
//  * planExtras() adds lighthouse, farm sheds, giant trees, moored and moving boats.
// Everything is seeded from the city seed only (same seed -> same city).
// ------------------------------------------------------------------
const Y0 = PLAT + 0.2;                         // lot ground top (matches City.buildBlock)
const FAM = {
  core: ['glassG', 'glassB', 'ribbon', 'deco', 'glassG', 'stone'], finance: ['glassB', 'ribbon', 'punch', 'glassG', 'stone', 'concrete'],
  mid: ['punch', 'concrete', 'brick', 'ribbon', 'punch'], res: ['brick', 'punch', 'concrete', 'brick'], sub: ['clap', 'brick', 'clap', 'concrete'],
  old: ['brick', 'stone', 'deco', 'brick'], harbour: ['siding'], ind: ['siding'],
};
const LIT = { core: 1.2, finance: 1.05, mid: 0.9, res: 0.75, sub: 0.62, old: 0.8, harbour: 0.4, ind: 0.35 };
const LANDMARKS = ['clocktower', 'cathedral', 'ferris', 'obstower', 'castle'];
const PROFILES = ['taper', 'stepped', 'twist', 'podium', 'crown'];

export function planCity(C, list) {
  const rng = new RNG(C.seed * 977 + 13), big = list.length >= 80; C.big = big;
  C.supers = []; C.towerBlocks = [];
  // downtown anchor: a block near (not at) the island centre, so the skyline does not always sit in the middle
  const near = list.filter((b) => !b.coast && b.d < 0.32 * C.maxD); const cb = near.length ? rng.pick(near) : list[0];
  C.core = { x: cb.cx, z: cb.cz };
  // zone z in 0..1 = sqrt(rank of the distance to the core / N): proportional to radius for a round city, but independent of long arms (the harbour valley) so the district mix stays the same on any shape
  for (const b of list) b.dc = Math.hypot(b.cx - C.core.x, b.cz - C.core.z);
  list.slice().sort((a, b) => a.dc - b.dc).forEach((b, i, a) => { b.z = Math.sqrt(i / Math.max(1, a.length - 1)); });
  const at = (i, j) => C.blocks.get(C.bkey(i, j));
  const ok = (b, z0, z1) => !!b && !b.sp && !b.coast && b.z >= z0 && b.z <= z1;
  const shuf = () => rng.shuffle(list.slice());
  const claim = (kind, bl, o = {}) => {
    const g = { kind, blocks: bl, ...o }; for (const b of bl) b.sp = g;
    g.ix0 = Math.min(...bl.map((b) => b.cx)) - 30; g.ix1 = Math.max(...bl.map((b) => b.cx)) + 30; g.iz0 = Math.min(...bl.map((b) => b.cz)) - 30; g.iz1 = Math.max(...bl.map((b) => b.cz)) + 30;
    g.mx = (g.ix0 + g.ix1) / 2; g.mz = (g.iz0 + g.iz1) / 2; g.horiz = (g.ix1 - g.ix0) >= (g.iz1 - g.iz0); if (bl.length > 1) C.supers.push(g); return g;
  };
  const find2x2 = (z0, z1) => { for (const b of shuf()) { const g = [b, at(b.i + 1, b.j), at(b.i, b.j + 1), at(b.i + 1, b.j + 1)]; if (g.every((q) => ok(q, z0, z1))) return g; } return null; };
  const find2x1 = (z0, z1) => { for (const b of shuf()) { if (!ok(b, z0, z1)) continue; const r = at(b.i + 1, b.j), d = at(b.i, b.j + 1); if (ok(r, z0, z1)) return [b, r]; if (ok(d, z0, z1)) return [b, d]; } return null; };
  if (big) {
    let g = find2x2(0.28, 0.78); if (g) claim('lakepark', g);
    g = find2x1(0.3, 0.9); if (g) claim('stadium', g);
    g = find2x1(0.14, 0.5); if (g) claim('station', g);
    g = find2x1(0.72, 1.0); if (g) claim('airfield', g);
  }
  // landmark plazas (one block each): clock tower, cathedral, ferris wheel, observation tower, castle
  const lm = rng.shuffle(LANDMARKS.slice()), nLm = big ? 3 : 1;
  for (let k = 0; k < nLm; k++) { const c = shuf().find((b) => ok(b, 0.05, 0.5)); if (c) claim('landmark', [c], { type: lm[k] }); }
  // harbour: the coastal blocks within an angular sector
  const cbs = C.coastBlocks.filter((b) => !b.sp); const ang = (b) => Math.atan2(b.cz, b.cx);
  if (cbs.length) {          // the coast block nearest the harbour valley (World.hth) and its coastal neighbours
    const ad = (b) => { const d = Math.abs(ang(b) - C.world.hth) % TAU; return d > Math.PI ? TAU - d : d; };
    const h = cbs.reduce((m, b) => (ad(b) < ad(m) ? b : m), cbs[0]);
    for (const b of cbs) if (Math.hypot(b.cx - h.cx, b.cz - h.cz) < PITCH * (big ? 2.3 : 1.5)) b.pre = 'harbour';
  }
  // districts
  for (const b of list) {
    if (b.sp) { b.kind = b.sp.kind; b.district = b.sp.kind === 'landmark' ? 'finance' : 'mid'; b.fam = 'stone'; b.lit = 1; continue; }
    const r = rng.next(), z = b.z; let k, d;
    if (b.pre === 'harbour') { k = 'harbour'; d = 'harbour'; }
    else if (b.coast && r < 0.3) { k = 'industrial'; d = 'harbour'; }
    else if (z < 0.17) { d = 'core'; k = r < 0.55 ? 'tower' : r < 0.82 ? 'quad-office' : r < 0.92 ? 'plaza' : 'park'; }
    else if (z < 0.34) { d = 'finance'; k = r < 0.25 ? 'tower' : r < 0.62 ? 'quad-office' : r < 0.78 ? 'quad-mid' : r < 0.9 ? 'plaza' : 'park'; }
    else if (z < 0.58) { d = 'mid'; k = r < 0.4 ? 'quad-mid' : r < 0.62 ? 'apartments' : r < 0.8 ? 'strip' : r < 0.9 ? 'park' : 'plaza'; }
    else if (z < 0.8) { d = 'res'; k = r < 0.28 ? 'apartments' : r < 0.68 ? 'houses' : r < 0.82 ? 'strip' : r < 0.93 ? 'park' : 'quad-mid'; }
    else { d = 'sub'; k = r < 0.72 ? 'houses' : r < 0.86 ? 'park' : r < 0.94 ? 'strip' : 'apartments'; }
    b.kind = k; b.district = d;
  }
  // old town: a cluster of small brick/stone shops around one mid-ring block
  const mids = list.filter((b) => !b.sp && b.district === 'mid' && !b.coast);
  if (mids.length > 4) { const o = rng.pick(mids); for (const b of list) if (!b.sp && !b.coast && b.kind !== 'harbour' && b.z > 0.2 && Math.hypot(b.cx - o.cx, b.cz - o.cz) < PITCH * (big ? 1.7 : 1.1)) { b.kind = 'oldtown'; b.district = 'old'; } }
  // a factory block inland (smokestack, silos, cooling tower)
  if (big) { const f = shuf().find((b) => !b.sp && !b.coast && b.z > 0.7 && b.kind === 'houses'); if (f) { f.kind = 'factory'; f.district = 'ind'; } }
  // landmark towers: the tallest, most striking buildings, in the blocks closest to the downtown anchor
  const nT = big ? 5 : 3; const tb = list.filter((b) => b.kind === 'tower').sort((a, b) => a.dc - b.dc);
  if (tb.length < nT) for (const b of list.filter((q) => !q.sp && (q.kind === 'quad-office' || q.kind === 'plaza' || q.kind === 'park') && q.district !== 'harbour').sort((a, b) => a.dc - b.dc)) { if (tb.length >= nT) break; b.kind = 'tower'; tb.push(b); }
  const pf = rng.shuffle(PROFILES.slice()); tb.slice(0, nT).forEach((b, i) => { b.landmark = pf[i % pf.length]; b.lmIndex = i; });
  C.towerBlocks = tb.slice(0, nT);
  for (const b of list) if (!b.sp) { const fl = FAM[b.district] || FAM.mid; b.fam = rng.pick(fl); b.lit = LIT[b.district] || 1; }
}

// ---------- shared helpers ----------
const rectOf = (g) => {                     // local (u along the long axis, v across) -> world
  const h = g.horiz, mx = g.mx, mz = g.mz;
  return {
    p: (u, v) => (h ? [mx + u, mz + v] : [mx + v, mz + u]),
    rect: (u0, v0, w, d) => (h ? { x0: mx + u0, z0: mz + v0, wx: w, wz: d } : { x0: mx + v0, z0: mz + u0, wx: d, wz: w }),
    quad: (C, u0, v0, u1, v1, y, col) => (h ? C.gquad(mx + u0, mz + v0, mx + u1, mz + v1, y, col) : C.gquad(mx + v0, mz + u0, mx + v1, mz + u1, y, col)),
    yaw: (alongU) => (alongU ? (h ? Math.PI / 2 : 0) : (h ? 0 : Math.PI / 2)),
  };
};
const perimeter = (C, g, rng) => {          // sidewalk ring, outer curb walls and street furniture around a merged block
  const sw = 0xb4b2aa, { ix0, ix1, iz0, iz1 } = g;
  C.gquad(ix0 - 3, iz0 - 3, ix1 + 3, iz1 + 3, PLAT + 0.16, sw);
  for (const [nx, nz, ax, az, bx, bz] of [[0, -1, ix0 - 3, iz0 - 3, ix1 + 3, iz0 - 3], [0, 1, ix1 + 3, iz1 + 3, ix0 - 3, iz1 + 3], [-1, 0, ix0 - 3, iz1 + 3, ix0 - 3, iz0 - 3], [1, 0, ix1 + 3, iz0 - 3, ix1 + 3, iz1 + 3]]) C.gwall(ax, az, bx, bz, PLAT + 0.02, PLAT + 0.16, nx, nz, 0x8a8a86);
  { const e = 0.34, y = PLAT + 0.166, k = 0xcac7bd, a = ix0 - 3, b = ix1 + 3, c = iz0 - 3, d = iz1 + 3; C.gquad(a, c, b, c + e, y, k); C.gquad(a, d - e, b, d, y, k); C.gquad(a, c + e, a + e, d - e, y, k); C.gquad(b - e, c + e, b, d - e, y, k); }   /* CITY LIFE: the kerb stones */
  let li = 0;
  for (let x = ix0; x <= ix1; x += 12) for (const z of [iz0 - 1.5, iz1 + 1.5]) if ((li++ & 1) === 0) { C.S('lamp', x, z, { y: Y0 - 0.03, yaw: z < g.mz ? 0 : Math.PI }); C.lampPoints.push([x, Y0 + 6.8, z]); }
  for (let z = iz0; z <= iz1; z += 12) for (const x of [ix0 - 1.5, ix1 + 1.5]) if ((li++ & 1) === 0) { C.S('lamp', x, z, { y: Y0 - 0.03, yaw: x < g.mx ? Math.PI / 2 : -Math.PI / 2 }); C.lampPoints.push([x, Y0 + 6.8, z]); }
  for (const [x, z] of [[ix0 - 1, iz0 - 1], [ix1 + 1, iz0 - 1], [ix0 - 1, iz1 + 1], [ix1 + 1, iz1 + 1]]) C.S('trafficlight', x, z, { y: Y0 - 0.03, yaw: Math.atan2(g.mx - x, g.mz - z) });
};
const spread = (C, rng, n, x0, z0, x1, z1, kinds, ok = () => true, o = {}) => { for (let k = 0; k < n; k++) { const x = rng.range(x0, x1), z = rng.range(z0, z1); if (!ok(x, z)) continue; C.S(rng.pick(kinds), x, z, { y: Y0, s: o.s ? rng.range(o.s[0], o.s[1]) : 1 }); } };
const crowd = (C, rng, n, x0, z0, x1, z1) => { for (let k = 0; k < n; k++) C.people(rng.range(x0 + 1, x1 - 1), rng.range(z0 + 1, z1 - 1), { area: { x: (x0 + x1) / 2, z: (z0 + z1) / 2, hx: (x1 - x0) / 2 - 1, hz: (z1 - z0) / 2 - 1 } }, rng); };
const parked = (C, rng, n, x0, z0, x1, z1, yawBase) => { for (let k = 0; k < n; k++) C.S(rng.pick(['car', 'car', 'car', 'van', 'car', 'bus']), rng.range(x0, x1), rng.range(z0, z1), { y: PLAT + 0.06, yaw: yawBase + (rng.chance(0.5) ? 0 : Math.PI), parked: true, tintI: rng.int(0, 7) }); };

// ---------- superblocks ----------
export function buildSuper(C, g, rng) {
  const f = rectOf(g), W = C.world;
  perimeter(C, g, rng);
  const L = g.horiz ? g.ix1 - g.ix0 : g.iz1 - g.iz0, D = g.horiz ? g.iz1 - g.iz0 : g.ix1 - g.ix0, hu = L / 2, hv = D / 2;
  if (g.kind === 'lakepark') {
    C.gquad(g.ix0, g.iz0, g.ix1, g.iz1, Y0 - 0.01, 0x53703a);
    const lx = g.mx + rng.range(-10, 10), lz = g.mz + rng.range(-10, 10), rx = rng.range(34, 44), rz = rng.range(22, 30); g.lake = [lx, lz, rx, rz];
    f.quad(C, -3, -hv, 3, hv, Y0, 0xbfb59a); f.quad(C, -hu, -3, hu, 3, Y0, 0xbfb59a);
    C.gell(lx, lz, rx + 3, rz + 3, Y0 + 0.03, 0xd8c88e, 28); C.gell(lx, lz, rx, rz, Y0 + 0.06, 0x2c7fb0, 28); C.gell(lx - rx * 0.2, lz - rz * 0.2, rx * 0.55, rz * 0.5, Y0 + 0.09, 0x3a90c0, 20);
    const inLake = (x, z, m = 0) => ((x - lx) / (rx + 3 + m)) ** 2 + ((z - lz) / (rz + 3 + m)) ** 2 < 1, onPath = (x, z) => Math.abs(x - g.mx) < 4.5 || Math.abs(z - g.mz) < 4.5;
    spread(C, rng, 120, g.ix0 + 4, g.iz0 + 4, g.ix1 - 4, g.iz1 - 4, ['tree', 'tree', 'oak', 'oak', 'treeS', 'pine', 'bush', 'bush', 'bigtree'], (x, z) => !inLake(x, z, 4) && !onPath(x, z), { s: [0.85, 1.25] });
    C.S('gazebo', g.mx + hu * 0.42, g.mz - hv * 0.5, { y: Y0 }); C.S('playground', g.mx - hu * 0.55, g.mz + hv * 0.55, { y: Y0 }); C.S('fountain', g.mx + 12, g.mz + 12, { y: Y0 }); C.S('statue', g.mx - 14, g.mz - 12, { y: Y0 });
    for (let k = 0; k < 14; k++) { const px = g.mx + (k < 7 ? -4.6 : 4.6), pz = g.iz0 + 12 + (k % 7) * ((D - 24) / 6); C.S('bench', px, pz, { y: Y0, yaw: k < 7 ? Math.PI / 2 : -Math.PI / 2 }); }
    crowd(C, rng, 26, g.ix0, g.iz0, g.ix1, g.iz1);
    for (let k = 0; k < 3; k++) { const a = rng.range(0, TAU), d = 0.6, x = lx + Math.cos(a) * rx * d, z = lz + Math.sin(a) * rz * d; C.S('dinghy', x, z, { y: Y0 + 0.1, yaw: a, s: 0.6, boat: { moored: true, x, z, yaw: a, my: Y0 + 0.02, th: 0, d: 0, sp: 0 } }); }
  } else if (g.kind === 'stadium') {
    C.gquad(g.ix0, g.iz0, g.ix1, g.iz1, Y0 - 0.01, 0x56575b);                       // parking lot asphalt
    f.quad(C, -44, -24, 44, 24, Y0, 0x9c9a94);                                       // concourse
    f.quad(C, -30, -15, 30, 15, Y0 + 0.02, 0x3f9a3a);                                // pitch
    for (let k = -3; k <= 3; k++) f.quad(C, k * 8.5 - 3.5, -15, k * 8.5 + 3.5, 15, Y0 + 0.03, 0x48a642);   // mown stripes
    const wl = 0xf2f2ee; f.quad(C, -30, -15, 30, -14.6, Y0 + 0.05, wl); f.quad(C, -30, 14.6, 30, 15, Y0 + 0.05, wl); f.quad(C, -30, -15, -29.6, 15, Y0 + 0.05, wl); f.quad(C, 29.6, -15, 30, 15, Y0 + 0.05, wl); f.quad(C, -0.2, -15, 0.2, 15, Y0 + 0.05, wl);
    C.gell(...f.p(0, 0), 4.5, 4.5, Y0 + 0.05, wl, 20); C.gell(...f.p(0, 0), 4.1, 4.1, Y0 + 0.06, 0x3f9a3a, 20);
    const stands = [[-39, -25, 78, 9, 5], [-39, 16, 78, 9, 5], [-40, -15, 9, 30, 4], [31, -15, 9, 30, 4]];
    for (const [u, v, w, d, ny] of stands) { const r = f.rect(u, v, w, d); C.makeBuilding({ x: r.x0, z: r.z0, w: r.wx, d: r.wz }, 'stand', g.blocks[0], rng, 0.5, { exact: { x0: r.x0, z0: r.z0, nx: Math.round(r.wx / CELL), nz: Math.round(r.wz / CELL), ny }, fam: 'concrete', wallCol: 0xd8d4cc, noGear: true, lit: 0.3 }); }
    for (const [u, v] of [[-44, -22], [44, -22], [-44, 22], [44, 22]]) { const [x, z] = f.p(u, v); C.S('stadiumlight', x, z, { y: Y0, yaw: Math.atan2(g.mx - x, g.mz - z) }); }
    { const [x0, z0] = f.p(-28, -13), [x1, z1] = f.p(28, 13); crowd(C, rng, 12, Math.min(x0, x1), Math.min(z0, z1), Math.max(x0, x1), Math.max(z0, z1)); }
    for (const [ua, ub] of [[-68, -46], [46, 68]]) for (let k = 0; k < 10; k++) { const [x, z] = f.p(rng.range(ua, ub), rng.range(-27, 27)); C.S(rng.pick(['car', 'car', 'van', 'car', 'bus']), x, z, { y: PLAT + 0.06, yaw: f.yaw(rng.chance(0.5)) + (rng.chance(0.5) ? 0 : Math.PI), parked: true, tintI: rng.int(0, 7) }); }
    for (let k = 0; k < 3; k++) { const [x, z] = f.p(rng.range(-30, 30), rng.range(-29, -27)); C.S('kiosk', x, z, { y: Y0 }); }
  } else if (g.kind === 'station') {
    C.gquad(g.ix0, g.iz0, g.ix1, g.iz1, Y0 - 0.01, 0x8a8a86);
    f.quad(C, -hu, -15, hu, -8, Y0, 0xa8a49a); f.quad(C, -hu, -1, hu, 6, Y0, 0xa8a49a);   // platforms
    for (const v of [-4.5, 9.5]) { f.quad(C, -hu, v - 3.4, hu, v + 3.4, Y0 + 0.01, 0x5a564e); f.quad(C, -hu, v - 1.0, hu, v - 0.7, Y0 + 0.04, 0x9a9aa2); f.quad(C, -hu, v + 0.7, hu, v + 1.0, Y0 + 0.04, 0x9a9aa2); for (let u = -hu + 1; u < hu; u += 1.6) f.quad(C, u, v - 1.6, u + 0.5, v + 1.6, Y0 + 0.03, 0x4a3e30); }
    f.quad(C, -hu, 14, hu, 29, Y0, 0x6a6a68);                                                  // bus court
    const hall = f.rect(-30, -29, 60, 12); C.makeBuilding({ x: hall.x0, z: hall.z0, w: hall.wx, d: hall.wz }, 'station', g.blocks[0], rng, 0.4, { exact: { x0: hall.x0, z0: hall.z0, nx: Math.round(hall.wx / CELL), nz: Math.round(hall.wz / CELL), ny: 3 }, fam: 'stone', wallCol: 0xd8cdb4, front: g.horiz ? 2 : 3, noGear: true, lit: 0.9 });
    { const [x, z] = f.p(-62, -23); C.S('clocktower', x, z, { y: Y0 }); }
    { const [x, z] = f.p(-14, -4.5); C.S('train', x, z, { y: Y0 + 0.12, yaw: f.yaw(true) }); } { const [x, z] = f.p(30, 9.5); C.S('train', x, z, { y: Y0 + 0.12, yaw: f.yaw(true) + Math.PI }); }
    for (let k = 0; k < 8; k++) { const [x, z] = f.p(-50 + k * 14, -12); C.S(k % 2 ? 'bench' : 'lamp', x, z, { y: Y0 + 0.02, yaw: f.yaw(true) }); }
    for (let k = 0; k < 14; k++) { const [x, z] = f.p(rng.range(-60, 60), rng.chance(0.5) ? rng.range(-14, -9) : rng.range(0, 5)); C.people(x, z, { area: { x, z, hx: 10, hz: 2.5 } }, rng); }
    for (let k = 0; k < 3; k++) { const [x, z] = f.p(-40 + k * 40, 21); C.S('bus', x, z, { y: PLAT + 0.06, yaw: f.yaw(true), parked: true, tintI: k }); }
    for (let k = 0; k < 2; k++) { const [x, z] = f.p(34 + k * 12, 25); C.S('tram', x, z, { y: Y0, yaw: f.yaw(true) }); }
  } else if (g.kind === 'airfield') {
    C.gquad(g.ix0, g.iz0, g.ix1, g.iz1, Y0 - 0.01, 0x6f8a58);
    f.quad(C, -hu, -23, hu, -13, Y0, 0x3a3b3e); for (let u = -hu + 6; u < hu - 8; u += 14) f.quad(C, u, -18.3, u + 7, -17.7, Y0 + 0.02, 0xe8e4d0); for (let k = 0; k < 6; k++) { f.quad(C, -hu + 2, -22 + k * 1.7, -hu + 8, -21.5 + k * 1.7, Y0 + 0.02, 0xe8e4d0); f.quad(C, hu - 8, -22 + k * 1.7, hu - 2, -21.5 + k * 1.7, Y0 + 0.02, 0xe8e4d0); }
    f.quad(C, -hu, -8, hu, -4, Y0, 0x4a4b4e); f.quad(C, -hu, -2, hu, 29, Y0, 0x5a5b5e);
    for (let k = 0; k < 2; k++) { const [x, z] = f.p(-56 + k * 112, 17); C.S('hangar', x, z, { y: Y0, yaw: f.yaw(false) }); }
    for (let k = 0; k < 2; k++) { const [x, z] = f.p(-14 + k * 44, 13.5); C.S('airliner', x, z, { y: Y0 + 0.1, yaw: f.yaw(true) + (k ? Math.PI : 0), s: 0.6 }); }   // 56 m x 52 m wings at full size does not fit the 31 m apron
    { const tw = f.rect(3.5, 22, 9, 9); C.makeBuilding({ x: tw.x0, z: tw.z0, w: tw.wx, d: tw.wz }, 'office', g.blocks[0], rng, 0.5, { exact: { x0: tw.x0, z0: tw.z0, nx: 3, nz: 3, ny: 7 }, fam: 'glassB', noGear: true, lit: 1 }); }
    for (let k = 0; k < 6; k++) { const [x, z] = f.p(-60 + k * 24, 27); C.S(rng.pick(['truckS', 'van', 'car', 'jeep']), x, z, { y: PLAT + 0.06, yaw: f.yaw(true), parked: true }); }
    for (let k = 0; k < 4; k++) { const [x, z] = f.p(-50 + k * 33, 3); C.S('cone', x, z, { y: Y0 }); }
  }
}

// ---------- landmark plaza ----------
export function buildLandmark(C, b, rng) {
  const { cx, cz } = b, t = b.sp.type;
  for (let a = -4; a < 4; a++) for (let c = -4; c < 4; c++) if ((a + c) % 2 === 0) C.gquad(cx + a * 7.5 + 0.05, cz + c * 7.5 + 0.05, cx + a * 7.5 + 7.45, cz + c * 7.5 + 7.45, Y0 + 0.01, 0xa8a49a);
  if (t === 'cathedral') { C.S('cathedral', cx, cz - 4, { y: Y0, yaw: 0 }); C.S('fountain', cx, cz + 22, { y: Y0 }); }
  else if (t === 'clocktower') { C.S('clocktower', cx, cz, { y: Y0, yaw: rng.pick([0, Math.PI / 2]) }); for (const [x, z] of [[-18, -18], [18, -18], [-18, 18], [18, 18]]) C.S('fountain', cx + x, cz + z, { y: Y0, s: 0.6 }); }
  else if (t === 'ferris') { C.S('ferris', cx, cz, { y: Y0, yaw: rng.pick([0, Math.PI / 2]) }); for (let k = 0; k < 5; k++) C.S(rng.pick(['kiosk', 'bench', 'kiosk']), cx + rng.range(-27, 27), cz + rng.range(-27, 27), { y: Y0 }); }
  else if (t === 'obstower') { C.S('obstower', cx, cz, { y: Y0 }); for (let k = 0; k < 4; k++) C.S('statue', cx + (k % 2 ? 22 : -22), cz + (k < 2 ? 22 : -22), { y: Y0, s: 0.7 }); }
  else C.S('castle', cx, cz, { y: Y0, yaw: rng.pick([0, Math.PI / 2]), s: 0.85 });
  for (let k = 0; k < 8; k++) C.S(rng.pick(['bench', 'tree', 'oak', 'treeS']), cx + rng.range(-28, 28), cz + rng.range(-28, 28), { y: Y0, s: 0.9 });
  crowd(C, rng, 16, cx - 29, cz - 29, cx + 29, cz + 29);
}

// ---------- big static things and passability ----------
// A static entity bigger than a monster can eat collides with it as a circle (Monster.collideEntities: 0.5 R + min(0.85 r, 0.45 size)). A dense cluster of such things (a container yard, a tank farm)
// is a cage for a monster of R 2..7 - measured: the pace bot sat 260 s inside the first harbour layout. mkObs() keeps every pair of big things >= 2.5 m of free passage apart
// (reference monster R = 6, i.e. 3 m of its own radius) so a monster can always walk between them.
const rrOf = (id) => { const k = KINDS[id]; if (!k) return 6; return 3 + Math.min(0.85 * (k.radius || 0.4 * k.size), 0.45 * k.size); };
const mkObs = () => { const L = []; return { L, ok: (x, z, rr) => { for (const o of L) if (Math.hypot(o.x - x, o.z - z) < o.rr + rr + 2.5) return false; return true; }, add: (x, z, rr) => { L.push({ x, z, rr }); } }; };

// ---------- harbour block: quay, container yard, quay cranes, tank, moored ship ----------
export function buildHarbour(C, b, rng, W) {
  const { cx, cz } = b; let ox = 1, oz = 0, bu = 1e9; for (const [ax, az] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) { const u = W.inlandDist(cx + ax * 70, cz + az * 70); if (u < bu) { bu = u; ox = ax; oz = az; } }   // sea direction: the axis along which the coast is nearest
  const px = -oz, pz = ox;                                   // along the coast
  const at = (a, s) => [cx + ox * a + px * s, cz + oz * a + pz * s];
  const q = (a0, s0, a1, s1, y, col) => { const [x0, z0] = at(a0, s0), [x1, z1] = at(a1, s1); C.gquad(Math.min(x0, x1), Math.min(z0, z1), Math.max(x0, x1), Math.max(z0, z1), y, col); };
  let re = 30; while (re < 130 && W.inlandDist(cx + ox * (re + 2), cz + oz * (re + 2)) > 15) re += 2;   // quay front: out to where the shore ramp starts to fall away
  q(-30, -30, 30, 30, Y0 + 0.01, 0x8c8c88); q(20, -30, 30, 30, Y0 + 0.02, 0x6a6a68);   // concrete apron + quay strip
  if (re > 30) { { const [x0, z0] = at(30, -30), [x1, z1] = at(re, 30); C.supers.push({ kind: 'quay', ix0: Math.min(x0, x1), ix1: Math.max(x0, x1), iz0: Math.min(z0, z1), iz1: Math.max(z0, z1) }); }   // groundY() sees the quay as paved ground
    q(30, -30, re, 30, Y0 + 0.01, 0x7e7e7a); q(re - 3, -30, re, 30, Y0 + 0.02, 0x6a6a68); { const [x0, z0] = at(re, -30), [x1, z1] = at(re, 30); C.gwall(x0, z0, x1, z1, PLAT - 2.5, Y0 + 0.01, ox, oz, 0x6e6e6a); } }
  for (let a = 36; a < re - 6; a += 14) for (const s of [-27, 27]) { const [x, z] = at(a, s); C.S('lamp', x, z, { y: Y0 - 0.03, yaw: Math.atan2(-ox, -oz) }); C.lampPoints.push([x, Y0 + 6.8, z]); }
  for (let s = -26; s <= 26; s += 13) q(-6, s - 0.15, 22, s + 0.15, Y0 + 0.03, 0xe0b020);   // painted lanes
  const seaYaw = Math.atan2(ox, oz), obs = mkObs(); let nObs = 0;
  // warehouse on the landward strip (a -30..-8); its front faces the sea
  { const [xa, za] = at(-30, -28), [xb, zb] = at(-8, 28), x0 = Math.min(xa, xb), z0 = Math.min(za, zb), wx = Math.abs(xb - xa), wz = Math.abs(zb - za), nx = Math.max(3, Math.floor(wx / CELL)), nz = Math.max(3, Math.floor(wz / CELL));
    C.makeBuilding({ x: x0, z: z0, w: wx, d: wz }, 'warehouse', b, rng, b.z, { exact: { x0: x0 + (wx - nx * CELL) / 2, z0: z0 + (wz - nz * CELL) / 2, nx, nz, ny: rng.int(2, 3) }, fam: 'siding', front: ox > 0 ? 1 : ox < 0 ? 3 : oz > 0 ? 2 : 0 }); }
  // quay cranes at the water's edge (placed first: everything else keeps clear of them)
  for (const sg of [-16, 16]) { const a = Math.max(24, re - 9), [x, z] = at(a, sg); C.S('gantry', x, z, { y: Y0, yaw: seaYaw }); obs.add(x, z, 12); }
  // container yard: jittered 17 m grid, stacks 1-3 high, 1-3 containers wide (2.7 m apart across), long axis along the coast
  const yard = (a, s) => {
    const nc = rng.int(1, 3), rr = rrOf('container0') + 1.35 * (nc - 1), [x, z] = at(a, s);
    if (!obs.ok(x, z, rr)) return false; obs.add(x, z, rr); nObs++;
    const st = rng.int(1, 3); for (let c = 0; c < nc; c++) { const [xx, zz] = at(a + (c - (nc - 1) / 2) * 2.7, s); for (let h = 0; h < st; h++) C.S('container' + rng.int(0, 4), xx, zz, { y: Y0 + h * 2.6, yaw: Math.atan2(px, pz), stack: h }); }
    return true;
  };
  for (const a0 of [0, 17]) for (let s0 = -26; s0 <= 26; s0 += 17) if (rng.chance(0.85)) yard(a0 + rng.range(-2, 2), s0 + rng.range(-2, 2));
  if (re > 44) for (let a0 = 36; a0 < re - 16; a0 += 17) for (let s0 = -17; s0 <= 17; s0 += 17) if (rng.chance(0.6)) yard(a0 + rng.range(-1.5, 1.5), s0 + rng.range(-2, 2));
  // tank / silo, two big trucks (static ones keep their distance too), small clutter - all on the yard side of the warehouse
  for (const [k, n] of [[rng.pick(['silo', 'fueltank']), 1], ['truckS', 2]]) for (let t = 0; t < n; t++) for (let tr = 0; tr < 14; tr++) { const a = rng.range(-4, 26), s = rng.range(-26, 26), [x, z] = at(a, s), rr = rrOf(k); if (!obs.ok(x, z, rr)) continue; obs.add(x, z, rr); C.S(k, x, z, k === 'truckS' ? { y: Y0, yaw: rng.range(0, TAU), parked: true, tintI: t } : { y: Y0 }); break; }
  for (let k = 0; k < 2; k++) { const [x, z] = at(rng.range(-4, 26), rng.range(-26, 26)); C.S('truck', x, z, { y: Y0, yaw: rng.range(0, TAU), parked: true, tintI: k }); }
  for (let k = 0; k < Math.round(8 * C.cfg.density); k++) { const [x, z] = at(rng.range(-6, 28), rng.range(-28, 28)); C.S(rng.pick(['crate', 'barrel', 'barrel', 'dumpster', 'generator', 'transformer']), x, z, { y: Y0 }); }
  b.nBigObs = nObs;
  // moored ship + tug in the water off the quay (first deep-water point along the sea direction)
  let r = 40; for (; r < 460; r += 6) if (W.heightAt(cx + ox * r, cz + oz * r) < -6) break;
  if (r < 460) {
    const wx = cx + ox * (r + 44), wz = cz + oz * (r + 44), yaw = Math.atan2(px, pz);
    if (W.heightAt(wx, wz) < -6) C.S(rng.chance(0.6) ? 'cargoship' : 'tanker', wx, wz, { y: 0, yaw, boat: { moored: true, x: wx, z: wz, yaw, th: 0, d: 0, sp: 0 } });
    const tx = cx + ox * (r + 14) + px * 55, tz = cz + oz * (r + 14) + pz * 55; if (W.heightAt(tx, tz) < -3) C.S('tugboat', tx, tz, { y: 0, boat: { moored: true, x: tx, z: tz, yaw: yaw + 0.2, th: 0, d: 0, sp: 0 } });
  }
}

// ---------- factory block ----------
// Two sheds along the north and south-west, the cooling tower / smokestack / silos in the east third, tank row in the middle; the layout is rotated by a random quarter turn.
export function buildFactory(C, b, rng) {
  const { cx, cz } = b, k = rng.int(0, 3), cs = [1, 0, -1, 0][k], sn = [0, 1, 0, -1][k], yaw0 = -k * Math.PI / 2;
  const at = (u, v) => [cx + u * cs - v * sn, cz + u * sn + v * cs];
  const shed = (u0, v0, u1, v1) => { const [xa, za] = at(u0, v0), [xb, zb] = at(u1, v1), x0 = Math.min(xa, xb), z0 = Math.min(za, zb), wx = Math.abs(xb - xa), wz = Math.abs(zb - za); C.makeBuilding({ x: x0, z: z0, w: wx, d: wz }, 'industrial', b, rng, b.z, { exact: { x0, z0, nx: Math.round(wx / CELL), nz: Math.round(wz / CELL), ny: 2 }, fam: 'siding' }); };
  shed(-24, -26, 24, -14); shed(-27, 10, -3, 22);
  { const [x, z] = at(20, 0); C.S('cooltower', x, z, { y: Y0 }); } { const [x, z] = at(26, 19); C.S('smokestack', x, z, { y: Y0 }); } { const [x, z] = at(12.5, 26.5); C.S('silo', x, z, { y: Y0, yaw: yaw0 }); }
  for (let t = 0; t < 4; t++) { const [x, z] = at(rng.range(-28, 6), rng.range(-11, 7)); C.S(rng.pick(['truck', 'truck', 'dumpster', 'generator', 'transformer']), x, z, { y: Y0, yaw: rng.range(0, TAU), parked: true, tintI: t }); }
  for (let t = 0; t < 3; t++) { const [x, z] = at(-24 + t * 11, 3); C.S('fueltank', x, z, { y: Y0, s: 0.8 }); }
}

// ---------- scenery outside the city: lighthouse, farms, giant trees, ferries/yachts ----------
export function planExtras(C) {
  const W = C.world, rng = new RNG(C.seed * 733 + 41), dens = C.cfg.density, R0 = W.R0, big = C.big;
  // lighthouse on a headland: a coast point far from the harbour sector
  for (let k = 0; k < 40; k++) { const th = rng.range(0, TAU), d = W.coastR(th) - 18; const x = Math.cos(th) * d, z = Math.sin(th) * d; const h = W.heightAt(x, z); if (h > 0.8 && h < 3.4) { C.S('lighthouse', x, z, { y: h }); break; } }
  // farm sheds, silos, big trees and hay on the meadows (inland, outside the lattice)
  const n = Math.round((big ? 14 : 6) * dens);
  for (let k = 0; k < n; k++) {
    const th = rng.range(0, TAU), d = rng.range(0.62, 0.95) * R0; const x = Math.cos(th) * d, z = Math.sin(th) * d; const h = W.heightAt(x, z);
    if (h < 2 || W.inlandDist(x, z) < 110 || C.nearCity(x, z, 26)) continue;
    C.S(rng.pick(['shed', 'shed', 'silo', 'shed']), x, z, { y: h, yaw: rng.range(0, TAU) });
    for (let j = 0; j < rng.int(2, 5); j++) C.S(rng.pick(['bigtree', 'oak', 'oak', 'tree']), x + rng.range(-22, 22), z + rng.range(-22, 22), { s: rng.range(0.85, 1.2) });
    for (let j = 0; j < rng.int(2, 5); j++) C.S(rng.pick(['cow', 'sheep', 'sheep']), x + rng.range(-14, 14), z + rng.range(-14, 14), { area: { x, z, hx: 16, hz: 16 } });
  }
  for (let k = 0; k < Math.round((big ? 60 : 24) * dens); k++) { const th = rng.range(0, TAU), d = rng.range(0.5, 1) * R0; const x = Math.cos(th) * d, z = Math.sin(th) * d; const h = W.heightAt(x, z); if (h < 2.5 || W.inlandDist(x, z) < 70 || C.nearCity(x, z, 18)) continue; C.S(rng.pick(['bigtree', 'oak', 'oak', 'pine']), x, z, { y: h, s: rng.range(0.9, 1.3) }); }
  // ferries (orbit offshore like the cargo ships) and yachts / tugs (wander)
  const sea = (n2, fn) => { for (let k = 0; k < n2; k++) { const th = rng.range(0, TAU), d = W.coastR(th) + rng.range(60, 360); fn(Math.cos(th) * d, Math.sin(th) * d, th, d); } };
  sea(Math.round((big ? 3 : 1) * dens), (x, z, th, d) => C.S('ferry', x, z, { y: 0, boat: { th, d: Math.hypot(x, z), sp: rng.range(0.3, 0.6) * rng.sign() } }));
  sea(Math.round((big ? 9 : 4) * dens), (x, z, th) => C.S(rng.pick(['yacht', 'yacht', 'tugboat']), x, z, { y: 0, boat: { th, d: Math.hypot(x, z), sp: rng.range(0.4, 1) * rng.sign() } }));
}
