import { RNG } from './util.js';
import { CELL, FH, SLAB, STAIR_W, STAIR_D } from './building.js';

// Generates furniture specs for one floor of a building (deterministic from building seed).
export function furnishFloor(b, y) {
  const rng = new RNG(b.seed * 13 + y * 997 + 5); const out = []; const rooms = b.rooms[y] || [];
  const fy = b.baseY + y * FH + SLAB; let n = 0;
  const inStair = (cx, cz) => b.stair && y < b.stairNy - 1 && cx >= b.stair.x - 0 && cx < b.stair.x + STAIR_W && cz >= b.stair.z && cz < b.stair.z + STAIR_D;
  const put = (k, x, z, yaw = 0, extra) => {
    const cx = Math.floor((x - b.x0) / CELL), cz = Math.floor((z - b.z0) / CELL);
    if (cx < 0 || cz < 0 || cx >= b.nx || cz >= b.nz || inStair(cx, cz) || !b.cells[b.ci(cx, y, cz)]) return null;
    const sp = { k, x, y: fy, z, yaw, cx, cy: y, cz, id: y * 100000 + n++, ...extra }; out.push(sp); return sp;
  };
  for (const r of rooms) {
    const x0 = b.x0 + r.x0 * CELL, z0 = b.z0 + r.z0 * CELL, x1 = b.x0 + r.x1 * CELL, z1 = b.z0 + r.z1 * CELL; const w = x1 - x0, d = z1 - z0, m = 0.62;
    const cxm = (x0 + x1) / 2, czm = (z0 + z1) / 2;
    const wall = (k, side, off, depth, extra) => { // along wall; depth = distance from wall to item center
      const yawL = [0, -Math.PI / 2, Math.PI, Math.PI / 2][side];
      let x, z;
      if (side === 0) { x = x0 + off; z = z0 + depth; } else if (side === 2) { x = x0 + off; z = z1 - depth; } else if (side === 3) { x = x0 + depth; z = z0 + off; } else { x = x1 - depth; z = z0 + off; }
      return put(k, x, z, yawL, extra);
    };
    const wlen = (side) => (side % 2 === 0 ? w : d);
    const rw = (side, margin = 1.2) => margin + rng.next() * Math.max(0.01, wlen(side) - 2 * margin);
    const side = () => rng.int(0, 3);
    const t = r.type, area = (w * d) / 9;
    const chairsAround = (cx, cz, tw, td, n2) => { const pts = [[0, -1], [0, 1], [-1, 0], [1, 0], [-1, -1], [1, 1]]; for (let i = 0; i < n2; i++) { const [px, pz] = pts[i % 6]; put('chair', cx + px * (tw / 2 + 0.35), cz + pz * (td / 2 + 0.35), Math.atan2(-px, -pz)); } };
    if (t === 'living') {
      const s = side(); wall('sofa', s, rw(s, 1.6), 0.7); wall('tv', (s + 2) % 4, rw((s + 2) % 4, 1.2), 0.5); if (area > 3) put('table', cxm, czm, rng.chance(0.5) ? 0 : Math.PI / 2); wall('plantpot', side(), rw(0, 0.8), 0.5); if (rng.chance(0.6)) wall('flamp', side(), rw(0, 0.8), 0.45); if (area > 5 && rng.chance(0.5)) wall('piano', side(), rw(0, 1.5), 0.55);
    } else if (t === 'bedroom') {
      const s = side(); wall('bed', s, rw(s, 1.3), 1.1); const s2 = (s + 1 + rng.int(0, 2)) % 4; wall('wardrobe', s2, rw(s2, 1.1), 0.4); if (area > 3) wall('chair', side(), rw(0, 0.8), 0.5); if (rng.chance(0.4)) wall('plantpot', side(), rw(0, 0.8), 0.45);
    } else if (t === 'kitchen') {
      const s = side(); wall('counter', s, rw(s, 1.4), 0.4); if (area > 3) wall('counter', (s + 1) % 4, rw((s + 1) % 4, 1.4), 0.4); wall('fridge', side(), rw(0, 0.7), 0.5); if (area > 3) { put('table', cxm, czm); chairsAround(cxm, czm, 1.6, 0.9, 4); }
    } else if (t === 'dining') {
      put('table', cxm, czm); chairsAround(cxm, czm, 1.6, 0.9, 4); wall('shelf', side(), rw(0, 1), 0.3);
    } else if (t === 'bath') {
      const s = side(); wall('toilet', s, rw(s, 0.8), 0.4); wall('bathtub', (s + 1) % 4, rw((s + 1) % 4, 1.2), 0.5);
    } else if (t === 'office') {
      for (let ox = x0 + 1.8; ox < x1 - 1.0; ox += 3.2) for (let oz = z0 + 1.6; oz < z1 - 1.4; oz += 3.6) { if (rng.chance(0.16)) continue; put('desk', ox, oz, 0); put('ochair', ox + rng.range(-0.1, 0.1), oz + 0.95, Math.PI + rng.range(-0.5, 0.5)); }
      wall('cabinet', side(), rw(0, 0.9), 0.4); if (rng.chance(0.6)) wall('plantpot', side(), rw(0, 0.8), 0.45);
    } else if (t === 'meeting') {
      put('table', cxm - 0.8, czm); put('table', cxm + 0.8, czm); chairsAround(cxm, czm, 3.2, 0.9, 6); wall('tv', side(), rw(0, 1.2), 0.4);
    } else if (t === 'lobby') {
      wall('reception', 0, rw(0, 2.5), 1.1); for (let i = 0; i < Math.min(4, Math.ceil(area / 6)); i++) { const s = side(); wall(i % 2 ? 'sofa' : 'plantpot', s, rw(s, 1.2), 0.8); }
      put('table', cxm, czm + 1.5, 0);
    } else if (t === 'shop') {
      for (let oz = z0 + 2.2; oz < z1 - 2; oz += 4.2) for (let ox = x0 + 1.6; ox < x1 - 1.4; ox += 3.0) if (rng.chance(0.78)) put('shopshelf', ox, oz, rng.chance(0.5) ? 0 : Math.PI);
      wall('reception', 2, rw(2, 2), 0.9);
    } else if (t === 'warehouse') {
      for (let k = 0; k < Math.min(26, Math.round(area * 0.7)); k++) { const px = rng.range(x0 + 1, x1 - 1), pz = rng.range(z0 + 1, z1 - 1); put(rng.pick(['crateW', 'pallet', 'crateW', 'barrel', 'shelf']), px, pz, rng.range(0, 6.28)); }
    } else { // storage
      for (let k = 0; k < Math.min(8, Math.round(area * 0.8)); k++) put(rng.pick(['crateW', 'cabinet', 'shelf', 'crateW', 'bin']), rng.range(x0 + 0.9, x1 - 0.9), rng.range(z0 + 0.9, z1 - 0.9), rng.range(0, 6.28));
    }
    // occupants
    const ppl = t === 'bath' ? 0 : b.style === 'house' || b.style === 'apartment' ? (rng.chance(0.38) ? 1 : 0) : b.style === 'shop' ? (rng.chance(0.5) ? 1 : 0) : t === 'office' ? (rng.chance(0.5) ? rng.int(1, 2) : 0) : t === 'lobby' ? 2 : (rng.chance(0.15) ? 1 : 0);
    for (let k = 0; k < ppl; k++) put('person' + rng.int(0, 5), rng.range(x0 + 0.9, x1 - 0.9), rng.range(z0 + 0.9, z1 - 0.9), rng.range(0, 6.28), { person: true, area: { x: (x0 + x1) / 2, z: (z0 + z1) / 2, hx: Math.max(0.2, w / 2 - 0.9), hz: Math.max(0.2, d / 2 - 0.9) } });
  }
  return out;
}
