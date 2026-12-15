import { RNG } from './util.js';
import { CELL, FH, SLAB, WT, STAIR_W, STAIR_D, WALL_T } from './building.js';
import { KINDS } from './kinds.js';

// ---- HOUSE ---- Furniture plan for one floor of a building (deterministic from the building seed).
// The floor is rasterised on a 0.25 m grid: walls and voids, keep-clear zones (every doorway, the stair approach, the front of a sofa / bed / counter)
// and placed furniture. Pieces stand with their backs to a wall (no wall poke-through), nothing is placed in a doorway, and after each room is
// furnished a flood fill checks that a person can still walk between all its doors and reach most of the floor; the last pieces placed are
// dropped until that holds. The result is the same spec list as before ({ k, x, y, z, yaw, cx, cy, cz, id, person?, area? }) plus sp.sb, the
// sight box of furniture tall enough to hide behind (Building.rayBlocked tests monster sight lines against it).
const GS = 0.25, SUB = Math.round(CELL / GS), SCR = { n: 0 }, BLK = new Uint8Array([0, 1, 0, 1]); let GRID = new Uint8Array(4096);   /* scratch buffers of the walk check, reused */
const { OPEN, DOOR, OWN_LOW, WIN, CURT, SHOP } = WALL_T;
/** height (m) of the solid body of furniture that blocks a monster's line of sight; tables on legs, chairs, lamps and plants do not */
export const SIGHT_H = { wardrobe: 2.0, fridge: 1.8, shelf: 2.0, shopshelf: 1.9, cabinet: 1.4, crateW: 1.45, pallet: 0.92, counter: 0.96, reception: 1.15, sofa: 0.85, bed: 0.75, piano: 1.2, bathtub: 0.56, barrel: 0.95, bin: 1.0 };
/** round pieces collide as a small circle (the pot, the lamp foot), not as their leafy / shaded bounding box */
export const COL_R = { plantpot: 0.3, flamp: 0.22, barrel: 0.42, bin: 0.38 };
/** the survivor brushes past these */
export const NO_BLOCK = { chair: 1, ochair: 1 };
/** walk: run the walkability check (drop pieces that block a room). On only while a person is played (indoor.js syncIndoor): it costs ~0.3-0.6 ms a floor, which monster modes, where nobody walks indoors, do not pay */
export const PLAN = { walk: false };
const bbC = {};
/** footprint of a kind in its own frame: centre offset, half extents, height (from the geometry the instances draw) */
export function kindBox(k) {
  let b = bbC[k]; if (b) return b; const K = KINDS[k], g = K && K.geo;
  if (!g) return { lx: 0, lz: 0, hx: 0.5, hz: 0.5, h: 1 };
  if (!g.boundingBox) g.computeBoundingBox(); const bb = g.boundingBox;
  b = bbC[k] = { lx: (bb.min.x + bb.max.x) / 2, lz: (bb.min.z + bb.max.z) / 2, hx: (bb.max.x - bb.min.x) / 2, hz: (bb.max.z - bb.min.z) / 2, h: bb.max.y }; return b;
}

// can a person walk from the first seed to every other seed, over at least 55% of the free floor of the room box (i0, j0, W x H grid cells)?
// walkable = free cell whose 3x3 neighbourhood is free (0.75 m clear), computed with a separable dilation in reused scratch buffers
function walkOK(g, GX, GZ, i0, j0, W, H, sd) {
  const N = W * H, BW = W + 2, need = (W + 2) * (H + 2); if (SCR.n < need) { SCR.n = need * 2; SCR.bl = new Uint8Array(SCR.n); SCR.hr = new Uint8Array(SCR.n); SCR.wk = new Uint8Array(SCR.n); SCR.seen = new Uint8Array(SCR.n); SCR.q = new Int32Array(SCR.n); }
  const bl = SCR.bl, hr = SCR.hr, wk = SCR.wk, seen = SCR.seen, q = SCR.q; let free = 0;
  for (let c = -1; c <= H; c++) { const j = c + j0, o = (c + 1) * BW + 1; if (j < 0 || j >= GZ) { bl.fill(1, o - 1, o - 1 + BW); continue; } const base = j * GX + i0; for (let a = -1; a <= W; a++) { const i = a + i0; bl[o + a] = i < 0 || i >= GX ? 1 : BLK[g[base + a]]; } }
  for (let c = 0; c < H + 2; c++) { const o = c * BW; for (let a = 0; a < W; a++) hr[o + a] = bl[o + a] | bl[o + a + 1] | bl[o + a + 2]; }
  for (let c = 0; c < H; c++) { const o = (c + 1) * BW + 1, o0 = c * BW, o1 = o0 + BW, o2 = o1 + BW, w = c * W; for (let a = 0; a < W; a++) { free += 1 - bl[o + a]; wk[w + a] = hr[o0 + a] | hr[o1 + a] | hr[o2 + a] ? 0 : 1; } }
  const s0 = [];
  for (const [i, j] of sd) { let best = -1, bd = 99; for (let dj = -3; dj <= 3; dj++) for (let di = -3; di <= 3; di++) { const a = i + di, c = j + dj; if (a < 0 || c < 0 || a >= W || c >= H || !wk[c * W + a]) continue; const dd = di * di + dj * dj; if (dd < bd) { bd = dd; best = c * W + a; } } if (best < 0) return false; s0.push(best); }
  seen.fill(0, 0, N); let qn = 0, cnt = 0; seen[s0[0]] = 1; q[qn++] = s0[0];
  while (qn) { const v = q[--qn]; cnt++; const a = v % W;
    if (a + 1 < W && !seen[v + 1] && wk[v + 1]) { seen[v + 1] = 1; q[qn++] = v + 1; } if (a > 0 && !seen[v - 1] && wk[v - 1]) { seen[v - 1] = 1; q[qn++] = v - 1; }
    if (v + W < N && !seen[v + W] && wk[v + W]) { seen[v + W] = 1; q[qn++] = v + W; } if (v >= W && !seen[v - W] && wk[v - W]) { seen[v - W] = 1; q[qn++] = v - W; } }
  for (const v of s0) if (!seen[v]) return false;
  return cnt >= 0.55 * free;
}

// the grid cells covered by a box (local metres). v < 0: are all of them of a value in `mask` (bit 1 << value)? v = 0: furniture -> free; v = 1: wall / void;
// v = 2: free -> keep clear; v = 3: free / keep clear -> furniture
function gBox(g, GX, GZ, x0, z0, x1, z1, mask, v) {
  const i0 = Math.max(0, Math.floor(x0 / GS + 1e-4)), i1 = Math.min(GX, Math.ceil(x1 / GS - 1e-4)), j0 = Math.max(0, Math.floor(z0 / GS + 1e-4)), j1 = Math.min(GZ, Math.ceil(z1 / GS - 1e-4));
  for (let j = j0; j < j1; j++) { const r = j * GX; for (let i = i0; i < i1; i++) { const k = r + i, w = g[k];
    if (v < 0) { if (!((1 << w) & mask)) return false; } else if (v === 0) { if (w === 3) g[k] = 0; } else if (v === 1 || w === 0 || (v === 3 && w === 2)) g[k] = v; } }
  return true;
}
export function furnishFloor(b, y) {
  const rng = new RNG(b.seed * 13 + y * 997 + 5); const out = []; const rooms = b.rooms[y] || [];
  const fy = b.baseY + y * FH + SLAB; let n = 0;
  const GX = b.nx * SUB, GZ = b.nz * SUB, g = GX * GZ <= GRID.length ? GRID.subarray(0, GX * GZ).fill(0) : (GRID = new Uint8Array(GX * GZ * 2)).subarray(0, GX * GZ);   // 0 free, 1 wall / void, 2 keep clear (walkable, no furniture), 3 furniture
  const box = (x0, z0, x1, z1, mask) => gBox(g, GX, GZ, x0, z0, x1, z1, mask, -1), mark = (x0, z0, x1, z1, v) => { gBox(g, GX, GZ, x0, z0, x1, z1, 0, v); };
  // voids: missing cells, holes in the slab, the stairwell
  for (let cz = 0; cz < b.nz; cz++) for (let cx = 0; cx < b.nx; cx++) { const k = b.ci(cx, y, cz); if (!b.cells[k] || !(b.slab[k] & 1) || b.stairCell(cx, y, cz)) mark(cx * CELL, cz * CELL, (cx + 1) * CELL, (cz + 1) * CELL, 1); }
  // walls and doorways (a doorway keeps 1.2 m clear on both sides)
  const doors = [];
  for (let k = 0; k < b.nz; k++) for (let i = 0; i <= b.nx; i++) { const t = b.wx[b.wxi(i, y, k)], ty = t & 127; if (!t || ty === OPEN) continue; const own = t & OWN_LOW ? i - 1 : i; if (own < 0 || own >= b.nx || !b.cells[b.ci(own, y, k)]) continue;
    if (ty === DOOR) { doors.push([i * CELL, (k + 0.5) * CELL, 1]); continue; } const x = t & OWN_LOW ? i * CELL - WT : i * CELL; mark(x + 0.01, k * CELL, x + WT - 0.01, (k + 1) * CELL, 1); }
  for (let j = 0; j <= b.nz; j++) for (let k = 0; k < b.nx; k++) { const t = b.wz[b.wzi(k, y, j)], ty = t & 127; if (!t || ty === OPEN) continue; const own = t & OWN_LOW ? j - 1 : j; if (own < 0 || own >= b.nz || !b.cells[b.ci(k, y, own)]) continue;
    if (ty === DOOR) { doors.push([(k + 0.5) * CELL, j * CELL, 0]); continue; } const z = t & OWN_LOW ? j * CELL - WT : j * CELL; mark(k * CELL, z + 0.01, (k + 1) * CELL, z + WT - 0.01, 1); }
  for (const [x, z, ax] of doors) { if (ax) mark(x - 1.2, z - CELL / 2 + 0.1, x + 1.2, z + CELL / 2 - 0.1, 2); else mark(x - CELL / 2 + 0.1, z - 1.2, x + CELL / 2 - 0.1, z + 1.2, 2); }
  const seeds = doors.map(([x, z, ax]) => [[x + (ax ? 0.75 : 0), z + (ax ? 0 : 0.75)], [x - (ax ? 0.75 : 0), z - (ax ? 0 : 0.75)]]).flat();
  if (b.stair && y < b.stairNy) { const s = b.stair, z0 = (s.z + STAIR_D) * CELL; if (b.has(s.x, y, s.z + STAIR_D)) { mark(s.x * CELL, z0, (s.x + 2) * CELL, z0 + 1.8, 2); seeds.push([(s.x + 1) * CELL, z0 + 0.8]); } }

  const walkable = (k) => { if (g[k] === 1 || g[k] === 3) return false; const i = k % GX, j = (k / GX) | 0; for (let dj = -1; dj <= 1; dj++) for (let di = -1; di <= 1; di++) { const a = i + di, c = j + dj; if (a < 0 || c < 0 || a >= GX || c >= GZ) return false; const v = g[c * GX + a]; if (v === 1 || v === 3) return false; } return true; };
  const placedIn = [];   // pieces of the room being furnished (removable when they block it)
  const put = (k, x, z, yaw = 0, o = {}) => {   // x, z local metres (entity origin)
    const kb = kindBox(k), c = Math.cos(yaw), s = Math.sin(yaw), ccx = x + kb.lx * c + kb.lz * s, ccz = z - kb.lx * s + kb.lz * c;
    const ex = Math.abs(c) * kb.hx + Math.abs(s) * kb.hz, ez = Math.abs(s) * kb.hx + Math.abs(c) * kb.hz, gap = o.gap ?? 0.04;
    const R = o.room; if (R && (ccx - ex < R.X0 - 0.01 || ccx + ex > R.X1 + 0.01 || ccz - ez < R.Z0 - 0.01 || ccz + ez > R.Z1 + 0.01)) return null;
    if (!box(ccx - ex - gap, ccz - ez - gap, ccx + ex + gap, ccz + ez + gap, 1)) return null;
    const cx = Math.floor(x / CELL), cz = Math.floor(z / CELL); if (cx < 0 || cz < 0 || cx >= b.nx || cz >= b.nz || !b.cells[b.ci(cx, y, cz)]) return null;
    mark(ccx - ex, ccz - ez, ccx + ex, ccz + ez, 3);
    if (o.front) { const fx = s, fz = c, d0 = kb.hz, d1 = kb.hz + o.front, w = kb.hx; const px = (u, v) => ccx + fx * v + fz * u, pz = (u, v) => ccz + fz * v - fx * u; const xs = [px(-w, d0), px(w, d0), px(-w, d1), px(w, d1)], zs = [pz(-w, d0), pz(w, d0), pz(-w, d1), pz(w, d1)]; mark(Math.min(...xs), Math.min(...zs), Math.max(...xs), Math.max(...zs), 2); }
    const sp = { k, x: b.x0 + x, y: fy, z: b.z0 + z, yaw, cx, cy: y, cz, id: y * 100000 + n++ };
    if (SIGHT_H[k]) sp.sb = { x: b.x0 + ccx, z: b.z0 + ccz, hx: kb.hx, hz: kb.hz, c, s, h: SIGHT_H[k] };
    out.push(sp); placedIn.push({ sp, x0: ccx - ex, z0: ccz - ez, x1: ccx + ex, z1: ccz + ez, keep: !!o.keep }); return sp;
  };
  const unput = (p) => { const i = out.indexOf(p.sp); if (i >= 0) out.splice(i, 1); gBox(g, GX, GZ, p.x0, p.z0, p.x1, p.z1, 0, 0); };

  for (const r of rooms) {
    const R = { X0: r.x0 * CELL, Z0: r.z0 * CELL, X1: r.x1 * CELL, Z1: r.z1 * CELL }; const w = R.X1 - R.X0, d = R.Z1 - R.Z0, cxm = (R.X0 + R.X1) / 2, czm = (R.Z0 + R.Z1) / 2, t = r.type, area = w * d;
    placedIn.length = 0;
    const len = (side) => (side % 2 === 0 ? w : d);
    // inner wall thickness on a side at a position along it (an inner wall belongs to the cell on its +x / +z side)
    const inT = (side, u) => { const cx = Math.min(r.x1 - 1, Math.floor((R.X0 + u) / CELL)), cz = Math.min(r.z1 - 1, Math.floor((R.Z0 + u) / CELL)); let t2;
      if (side === 0) t2 = b.wz[b.wzi(cx, y, r.z0)]; else if (side === 2) t2 = b.wz[b.wzi(cx, y, r.z1)]; else if (side === 3) t2 = b.wx[b.wxi(r.x0, y, cz)]; else t2 = b.wx[b.wxi(r.x1, y, cz)];
      if (!t2) return 0; const own = !!(t2 & OWN_LOW); return side === 0 || side === 3 ? (own ? 0 : WT) : (own ? WT : 0); };
    // a piece with its back to wall `side`, `u` metres along it
    // ---- HOUSE ---- the wall type on a side at a position along it; a person player sees out through real glass, so tall pieces keep off window walls (PLAN.walk: only while a person is played)
    const wallT = (side, u) => { const cx = Math.min(r.x1 - 1, Math.max(r.x0, Math.floor((R.X0 + u) / CELL))), cz = Math.min(r.z1 - 1, Math.max(r.z0, Math.floor((R.Z0 + u) / CELL))); return (side === 0 ? b.wz[b.wzi(cx, y, r.z0)] : side === 2 ? b.wz[b.wzi(cx, y, r.z1)] : side === 3 ? b.wx[b.wxi(r.x0, y, cz)] : b.wx[b.wxi(r.x1, y, cz)]) & 127; };
    const glazed = (side, u0, u1) => { for (let u = u0; u <= u1 + 1e-6; u += Math.max(0.1, (u1 - u0) / 4)) { const t2 = wallT(side, u); if (t2 === WIN || t2 === CURT || t2 === SHOP) return true; } return false; };
    const atWall = (k, side, u, o = {}) => { if (PLAN.walk && (SIGHT_H[k] || 0) >= 1.2) { const hx = kindBox(k).hx; if (glazed(side, u - hx, u + hx)) return null; }
      const kb = kindBox(k), yaw = [0, -Math.PI / 2, Math.PI, Math.PI / 2][side], d0 = inT(side, u) + 0.06 + kb.hz - kb.lz + (o.off || 0); let x, z;
      if (side === 0) { x = R.X0 + u; z = R.Z0 + d0; } else if (side === 2) { x = R.X0 + u; z = R.Z1 - d0; } else if (side === 3) { x = R.X0 + d0; z = R.Z0 + u; } else { x = R.X1 - d0; z = R.Z0 + u; }
      return put(k, x, z, yaw, { ...o, room: R }); };
    // try positions along the given sides (shuffled start, 0.25 m steps); corner: try the two ends first
    const wall = (k, sides, o = {}) => { const kb = kindBox(k), m = kb.hx + 0.05;
      for (const side of sides) { const L = len(side); if (L < 2 * m) continue; const steps = Math.floor((L - 2 * m) / GS) + 1, st = o.corner ? 0 : rng.int(0, steps - 1);
        for (let q = 0; q < steps; q++) { let i = (st + q) % steps; if (o.corner) i = q % 2 ? steps - 1 - (q >> 1) : q >> 1; const sp = atWall(k, side, m + i * GS, o); if (sp) return sp; } }
      return null; };
    const sides = () => { const a = [0, 1, 2, 3]; for (let i = 3; i > 0; i--) { const j = rng.int(0, i); const t2 = a[i]; a[i] = a[j]; a[j] = t2; } return a; };
    const longSides = () => sides().sort((p, q) => len(q) - len(p));
    // a table (or two) in open floor with chairs round it; needs a walkable ring of 0.9 m
    const tableSet = (nT, nC) => { const tw = 1.6 * nT, td = 0.9, rx = tw / 2 + 0.75 + 0.9, rz = td / 2 + 0.75 + 0.9; if (w < 2 * rx + 0.6 || d < 2 * rz + 0.6) return false;
      for (let a = 0; a < 6; a++) { const x = cxm + (a ? rng.range(-1, 1) * Math.max(0, w / 2 - rx - 0.3) : 0), z = czm + (a ? rng.range(-1, 1) * Math.max(0, d / 2 - rz - 0.3) : 0);
        if (!box(x - rx, z - rz, x + rx, z + rz, 5)) continue; if (!box(x - tw / 2 - 0.8, z - td / 2 - 0.8, x + tw / 2 + 0.8, z + td / 2 + 0.8, 1)) continue;
        for (let i = 0; i < nT; i++) put('table', x - tw / 2 + 0.8 + i * 1.6, z, 0, { room: R, gap: 0 });
        const pts = []; for (let i = 0; i < nT; i++) { pts.push([x - tw / 2 + 0.8 + i * 1.6, z - td / 2 - 0.36, 0]); pts.push([x - tw / 2 + 0.8 + i * 1.6, z + td / 2 + 0.36, Math.PI]); } pts.push([x - tw / 2 - 0.36, z, Math.PI / 2]); pts.push([x + tw / 2 + 0.36, z, -Math.PI / 2]);
        for (let i = 0; i < Math.min(nC, pts.length); i++) put('chair', pts[i][0], pts[i][1], pts[i][2], { room: R, gap: -0.08 });
        mark(x - tw / 2 - 0.85, z - td / 2 - 0.85, x + tw / 2 + 0.85, z + td / 2 + 0.85, 2); return true; }
      return false; };

    if (t === 'living') {
      const ls = longSides(); const so = wall('sofa', ls, { front: 1.1 }); const s0 = so ? [0, -Math.PI / 2, Math.PI, Math.PI / 2].findIndex((a) => Math.abs(a - so.yaw) < 1e-6) : ls[0];
      wall('tv', [(s0 + 2) % 4, ...sides()], { front: 1.4 }); if (so) wall('flamp', [s0], { corner: true }); wall('plantpot', sides(), { corner: true });
      if (area > 30) wall('shelf', sides(), { front: 0.8 }); if (area > 45 && rng.chance(0.5)) wall('piano', sides(), { front: 0.9 }); if (area > 40) tableSet(1, 2);
    } else if (t === 'bedroom') {
      wall('bed', longSides(), { front: 0.8 }); wall('wardrobe', sides(), { front: 0.8 }); if (rng.chance(0.6)) wall('chair', sides(), {}); if (rng.chance(0.5)) wall('plantpot', sides(), { corner: true }); if (area > 40) wall('shelf', sides(), { front: 0.7 });
    } else if (t === 'kitchen') {
      const ls = longSides(); const c1 = wall('counter', ls, { front: 1.0 }); if (c1) { const s1 = [0, -Math.PI / 2, Math.PI, Math.PI / 2].findIndex((a) => Math.abs(a - c1.yaw) < 1e-6); wall('counter', [s1], { front: 1.0 }); wall('fridge', [s1, (s1 + 1) % 4, (s1 + 3) % 4], { front: 0.9, corner: true }); if (area > 30) wall('counter', [(s1 + 1) % 4, (s1 + 3) % 4], { front: 1.0 }); }
      if (!tableSet(1, 4)) wall('cabinet', sides(), { front: 0.7 });
    } else if (t === 'dining') {
      tableSet(area > 54 ? 2 : 1, area > 54 ? 6 : 4); wall('shelf', sides(), { front: 0.8 }); wall('plantpot', sides(), { corner: true });
    } else if (t === 'bath') {
      wall('bathtub', longSides(), { front: 0.7 }); wall('toilet', sides(), { front: 0.6 }); if (area > 30) wall('cabinet', sides(), { front: 0.6 });
    } else if (t === 'office') {
      for (let ox = R.X0 + 1.8; ox < R.X1 - 1.0; ox += 3.2) for (let oz = R.Z0 + 1.6; oz < R.Z1 - 1.4; oz += 3.6) { if (rng.chance(0.16)) continue; if (put('desk', ox, oz, 0, { room: R })) put('ochair', ox + rng.range(-0.1, 0.1), oz + 0.95, Math.PI, { room: R, gap: -0.08 }); }
      wall('cabinet', sides(), { front: 0.7 }); if (rng.chance(0.6)) wall('plantpot', sides(), { corner: true });
    } else if (t === 'meeting') {
      if (!tableSet(2, 6)) tableSet(1, 4); wall('tv', sides(), { front: 1.2 }); wall('plantpot', sides(), { corner: true });
    } else if (t === 'lobby') {
      wall('reception', sides(), { front: 1.6, keep: true }); for (let i = 0; i < Math.min(4, Math.ceil(area / 54)); i++) wall(i % 2 ? 'sofa' : 'plantpot', sides(), i % 2 ? { front: 1.0 } : { corner: true });
    } else if (t === 'shop') {
      wall('reception', sides(), { front: 1.4, keep: true });
      for (let oz = R.Z0 + 2.0; oz < R.Z1 - 1.2; oz += 2.75) for (let ox = R.X0 + 1.9; ox < R.X1 - 1.4; ox += 2.6) if (rng.chance(0.8)) put('shopshelf', ox, oz, rng.chance(0.5) ? 0 : Math.PI, { room: R });
      wall('shopshelf', sides(), { front: 1.0 });
    } else if (t === 'warehouse') {   // rows of crates and pallets with aisles: cover to hide behind
      for (let oz = R.Z0 + 1.3; oz < R.Z1 - 1.0; oz += 3.6) for (let ox = R.X0 + 1.2; ox < R.X1 - 1.0; ox += 1.6) if (rng.chance(0.7)) put(rng.pick(['crateW', 'pallet', 'crateW', 'barrel']), ox, oz, rng.range(-0.12, 0.12), { room: R });
      for (let k = 0; k < 3; k++) wall('shelf', sides(), { front: 0.6 });
    } else { // storage
      for (let k = 0; k < Math.min(6, Math.round(area / 9)); k++) wall(rng.pick(['crateW', 'cabinet', 'shelf', 'crateW', 'bin']), sides(), {});
    }
    // can a person still walk between this room's doors and reach most of its floor? if not, drop the last pieces placed until they can
    const seedsIn = seeds.filter(([x, z]) => x > R.X0 && x < R.X1 && z > R.Z0 && z < R.Z1);
    if (seedsIn.length && PLAN.walk) { const i0 = Math.max(0, Math.floor(R.X0 / GS)), i1 = Math.min(GX, Math.ceil(R.X1 / GS)), j0 = Math.max(0, Math.floor(R.Z0 / GS)), j1 = Math.min(GZ, Math.ceil(R.Z1 / GS)), sd = seedsIn.map(([x, z]) => [Math.floor(x / GS) - i0, Math.floor(z / GS) - j0]);
     for (let guard = 0; guard < 24; guard++) {
      if (walkOK(g, GX, GZ, i0, j0, i1 - i0, j1 - j0, sd)) break;
      let p = null; for (let i = placedIn.length - 1; i >= 0; i--) if (!placedIn[i].keep && !NO_BLOCK[placedIn[i].sp.k]) { p = placedIn[i]; placedIn.splice(i, 1); break; } if (!p) break;
      unput(p); for (let i = placedIn.length - 1; i >= 0; i--) { const c = placedIn[i]; if (NO_BLOCK[c.sp.k] && Math.abs(c.x0 - p.x0) + Math.abs(c.z0 - p.z0) < 3) { unput(c); placedIn.splice(i, 1); } }   // chairs of a dropped table go with it
    } }
    // occupants: on free floor
    const ppl = t === 'bath' ? 0 : b.style === 'house' || b.style === 'apartment' ? (rng.chance(0.38) ? 1 : 0) : b.style === 'shop' ? (rng.chance(0.5) ? 1 : 0) : t === 'office' ? (rng.chance(0.5) ? rng.int(1, 2) : 0) : t === 'lobby' ? 2 : (rng.chance(0.15) ? 1 : 0);
    for (let k = 0; k < ppl; k++) for (let a = 0; a < 8; a++) { const x = rng.range(R.X0 + 0.9, R.X1 - 0.9), z = rng.range(R.Z0 + 0.9, R.Z1 - 0.9); const i = Math.floor(x / GS), j = Math.floor(z / GS); if (i < 0 || j < 0 || i >= GX || j >= GZ || !walkable(j * GX + i)) continue;
      out.push({ k: 'person' + rng.int(0, 5), x: b.x0 + x, y: fy, z: b.z0 + z, yaw: rng.range(0, 6.28), cx: Math.floor(x / CELL), cy: y, cz: Math.floor(z / CELL), id: y * 100000 + n++, person: true, area: { x: b.x0 + cxm, z: b.z0 + czm, hx: Math.max(0.2, w / 2 - 0.9), hz: Math.max(0.2, d / 2 - 0.9) } }); break; }
  }
  return out;
}
