// T2 CONTINENT - the ground painter. Bigger, more saturated than T1: climate bands blended from the continuous temperature / moisture fields (polar ice, tundra, taiga, temperate patchwork,
// steppe, desert with dune crescents, savanna with acacia dots, jungle canopy), Voronoi country tints + dashed borders, coarse patchwork parcels per country, rivers and great lakes, faint
// rail / air / shipping lines, and the settlements: villages as dots, cities as districts, metropolises as glittering mosaics. Also the emissive map (metropolis lights, lamps).
import { RNG, clamp, lerp, smoothstep, TAU, mkCanvas } from './kit.js';
import { baseLayer, fieldsLayer, forestLayer, waterLayer, roadsLayer, frame, mix3, rgb, pickW, lots, blob } from './t12_paint.js';
import { Z, forestAt, tempAt, wetAt, zoneOf, countryAt } from './t2_world.js';

const SHALLOW = [96, 188, 190], DEEP = [20, 72, 124], SAND = [234, 214, 158], WET = [182, 164, 116];
const C_ICE = [238, 245, 251], C_TUNDRA = [150, 146, 112], C_TUNDRA2 = [178, 174, 140], C_TAIGA = [66, 100, 72], C_FARM = [126, 172, 70], C_FARM2 = [168, 176, 80], C_STEPPE = [178, 166, 98], C_DESERT = [232, 196, 124], C_SAV = [200, 172, 82], C_JUNGLE = [34, 116, 54], C_ROCK = [132, 118, 104], C_SNOW = [246, 249, 252];
const PALS = [
  { col: [38, 80, 62], dark: [22, 52, 46], light: [74, 120, 82] },      // taiga
  { col: [52, 106, 52], dark: [30, 70, 40], light: [96, 150, 66] },     // temperate / savanna woods
  { col: [24, 92, 44], dark: [12, 62, 32], light: [56, 138, 58] },      // jungle
];
const forestPal = (map) => (x, z) => { const q = zoneOf(map, x, z); return q === Z.TAIGA || q === Z.TUNDRA ? 0 : q === Z.JUNGLE ? 2 : 1; };
// per-country parcel palettes: every country farms a different mix of colours (the patchwork of countries)
const CROPS = [
  [[[218, 196, 90], 3], [[132, 180, 62], 4], [[152, 114, 74], 2], [[228, 208, 112], 2], [[98, 162, 82], 2]],
  [[[200, 150, 70], 2], [[150, 190, 76], 4], [[110, 160, 62], 3], [[222, 200, 130], 2], [[170, 120, 80], 2]],
  [[[236, 226, 110], 3], [[120, 176, 90], 3], [[176, 196, 82], 3], [[206, 170, 98], 2], [[90, 150, 70], 2]],
  [[[196, 176, 100], 3], [[140, 184, 100], 3], [[220, 150, 82], 1], [[96, 140, 70], 3], [[180, 200, 110], 2]],
  [[[232, 186, 76], 2], [[120, 170, 60], 4], [[168, 146, 96], 2], [[210, 210, 120], 2], [[84, 136, 74], 2]],
  [[[214, 200, 86], 3], [[146, 178, 66], 3], [[190, 130, 90], 2], [[116, 164, 98], 3], [[236, 216, 130], 2]],
  [[[170, 186, 70], 3], [[218, 170, 84], 3], [[124, 168, 78], 3], [[200, 196, 126], 2], [[150, 110, 76], 1]],
];
const TINT = [[0, 0, 0], [8, -2, -6], [-6, 4, 6], [6, 6, -8], [-8, -2, 8], [10, 0, 2], [-4, 8, -4]];

export function* macroT2(w, rng, S) {
  const n = w.noise, map = w.map, E = w.E, nC = (w.countries || []).length;
  const shade = (x, z, h, sl) => {
    if (h < -0.3) return mix3(SHALLOW, DEEP, smoothstep(2, 34, -h));
    if (h < 0.3) return mix3(SHALLOW, WET, smoothstep(-0.3, 0.3, h));
    const T = tempAt(w, x, z), M = wetAt(w, x, z), nz = n.fbm(x * 0.012, z * 0.012, 3) * 0.5 + 0.5, nz2 = n.fbm(x * 0.03 + 5, z * 0.03 - 5, 2) * 0.5 + 0.5;
    const wSn = 1 - smoothstep(0.06, 0.12, T), wTu = (1 - wSn) * (1 - smoothstep(0.15, 0.21, T)), wTa = (1 - wSn - wTu) * (1 - smoothstep(0.29, 0.35, T)), wTe = (1 - wSn - wTu - wTa) * (1 - smoothstep(0.55, 0.62, T)), wTr = 1 - wSn - wTu - wTa - wTe;
    const dry = 1 - smoothstep(0.22, 0.3, M), wDe = wTr * (1 - smoothstep(0.40, 0.48, M)), wJu = wTr * smoothstep(0.58, 0.68, M), wSv = Math.max(0, wTr - wDe - wJu);
    const farm = mix3(C_FARM, C_FARM2, nz), st = mix3(farm, C_STEPPE, dry);
    let c = [0, 0, 0]; const add = (col, k) => { if (k > 0.001) { c[0] += col[0] * k; c[1] += col[1] * k; c[2] += col[2] * k; } };
    add(mix3(C_ICE, [204, 222, 240], nz2 * 0.9), wSn); add(mix3(C_TUNDRA, C_TUNDRA2, nz2), wTu); add(C_TAIGA, wTa); add(st, wTe); add(mix3(C_DESERT, [214, 168, 100], nz2 * 0.6), wDe); add(mix3(C_SAV, [176, 160, 70], nz), wSv); add(mix3(C_JUNGLE, [46, 134, 62], nz2), wJu);
    c = mix3(SAND, c, smoothstep(0.75, 1.6, h));
    const f = forestAt(w, x, z);
    if (f > 0.05) { const wp = wTa + wTu * 0.5, pj = wJu, base = pj > 0.5 ? C_JUNGLE : wp > 0.5 ? [40, 82, 62] : [58, 108, 54]; c = mix3(c, mix3(base, [20, 60, 36], 0.25), clamp(f * 1.1, 0, 0.86)); }
    const rk = Math.max(smoothstep(0.45, 0.9, sl), smoothstep(24, 36, h + nz * 5)); if (rk > 0) c = mix3(c, C_ROCK, rk * (1 - wSn));
    const sn = Math.max(smoothstep(37, 47, h + (nz - 0.5) * 10), wSn * 0.92); if (sn > 0) c = mix3(c, mix3(C_SNOW, [210, 224, 240], nz2 * 0.7), sn);
    if (nC) { const t = TINT[countryAt(w, x, z) % TINT.length], k = 0.5 * (1 - sn); c = [c[0] + t[0] * k, c[1] + t[1] * k, c[2] + t[2] * k]; }
    return c;
  };
  const c = yield* baseLayer(w, S, shade), F = frame(w, S, c), g = F.g, k = F.k, X = F.X, Zf = F.Z, R = new RNG(w.seed0 * 11 + 3);
  const use = (x, z) => zoneOf(map, x, z), mi = (v) => clamp(Math.round((v + E) / map.C), 0, map.n - 1), cellOf = (x, z) => mi(z) * map.n + mi(x);
  // ---- coarse patchwork parcels (temperate + a muted version in the steppe), a different crop palette per country ----
  const farm = (x, z) => { const c0 = cellOf(x, z), u = map.use[c0]; return (u === Z.FARM || (u === Z.FOREST && map.forest[c0] < 0.2)) && map.forest[c0] < 0.24 && map.dW[c0] > 0 && map.slope[c0] < 0.26; };
  yield* fieldsLayer(w, F, { ok: farm, pal: (x, z) => CROPS[countryAt(w, x, z) % CROPS.length], len: [22, 52], wid: [14, 32], regions: 5, corners: 3, seed: w.seed0 * 5 + 1, hedge: 'rgba(38,70,30,0.30)', rows: 0.45 });
  const steppe = (x, z) => { const c0 = cellOf(x, z); return map.use[c0] === Z.STEPPE && map.dW[c0] > 0 && map.slope[c0] < 0.2; };
  yield* fieldsLayer(w, F, { ok: steppe, cols: [[[186, 170, 96], 3], [[170, 164, 90], 3], [[196, 176, 104], 2], [[156, 160, 86], 2]], len: [30, 70], wid: [20, 44], regions: 3, corners: 3, seed: w.seed0 * 5 + 2, hedge: 'rgba(120,100,50,0.18)', rows: 0.2 });
  // ---- desert dunes (crescents), savanna acacia dots, tundra lichen patches, polar ice cracks ----
  { const st = S >= 2048 ? 7 : 9; let q = 0; g.save(); g.lineCap = 'round';
    for (let x = -E + 4; x < E; x += st) { for (let z = -E + 4; z < E; z += st) {
      const px = x + R.range(-st, st) * 0.5, pz = z + R.range(-st, st) * 0.5, u = use(px, pz); if (!u) continue;
      if (u === Z.DESERT && R.next() < 0.5) { const a = 0.6 + 0.5 * n.fbm(px * 0.004, pz * 0.004, 2), L = R.range(4, 9); g.strokeStyle = 'rgba(176,128,70,0.42)'; g.lineWidth = Math.max(0.8, 1.2 * k); g.beginPath(); g.arc(X(px), Zf(pz), L * k, a, a + 2.1); g.stroke(); g.strokeStyle = 'rgba(250,226,170,0.5)'; g.lineWidth = Math.max(0.7, 0.8 * k); g.beginPath(); g.arc(X(px) - 0.9 * k, Zf(pz) - 0.5 * k, L * k, a + 0.2, a + 1.9); g.stroke(); }
      else if (u === Z.SAVANNA && R.next() < 0.34) { const r = R.range(0.9, 1.9) * k; g.fillStyle = R.next() < 0.5 ? 'rgba(104,120,48,0.62)' : 'rgba(84,104,44,0.55)'; g.beginPath(); g.arc(X(px), Zf(pz), r, 0, TAU); g.fill(); }
      else if (u === Z.TUNDRA && R.next() < 0.3) { g.fillStyle = R.next() < 0.5 ? 'rgba(196,190,150,0.5)' : 'rgba(116,120,86,0.45)'; const r = R.range(1.4, 3.4) * k; g.beginPath(); g.ellipse(X(px), Zf(pz), r, r * 0.6, R.range(0, 3), 0, TAU); g.fill(); }
      else if (u === Z.SNOW && R.next() < 0.4) { g.strokeStyle = 'rgba(150,196,222,0.5)'; g.lineWidth = Math.max(0.6, 0.7 * k); g.beginPath(); g.moveTo(X(px), Zf(pz)); g.lineTo(X(px + R.range(-9, 9)), Zf(pz + R.range(-9, 9))); g.stroke(); }
      else if (u === Z.ROCK && R.next() < 0.1) { g.fillStyle = 'rgba(92,80,70,0.35)'; const r = R.range(1.5, 4) * k; g.beginPath(); g.arc(X(px), Zf(pz), r, 0, TAU); g.fill(); }
    } if ((++q & 15) === 0) yield; }
    g.restore(); }
  yield;
  // ---- forests / taiga / jungle canopy ----
  yield* forestLayer(w, F, { f: (x, z) => forestAt(w, x, z), pals: PALS, pal: forestPal(map), step: S >= 2048 ? 3.0 : 3.8, crown: S >= 2048 ? 2.3 : 2.9, seed: w.seed0 * 3 + 5, minF: 0.4 });
  // ---- country borders (dashed, wobbly) ----
  if (nC > 1) { g.save(); g.setLineDash([5 * k, 4 * k]); g.strokeStyle = 'rgba(96,40,46,0.55)'; g.lineWidth = Math.max(0.8, 1.0 * k); g.lineCap = 'butt';
    const C = w.countries, warp = (x, z) => [60 * n.fbm(x * 0.006 + 5, z * 0.006, 2), 60 * n.fbm(x * 0.006, z * 0.006 + 9, 2)];
    for (let i = 0; i < nC; i++) for (let j = i + 1; j < nC; j++) {
      const A = C[i], B = C[j], mx = (A.x + B.x) / 2, mz = (A.z + B.z) / 2, dx = B.x - A.x, dz = B.z - A.z, L = Math.hypot(dx, dz), ux = -dz / L, uz = dx / L; let pen = false; g.beginPath();
      for (let t = -1300; t <= 1300; t += 7) {
        let px = mx + ux * t, pz = mz + uz * t; const wp = warp(px, pz); px -= wp[0]; pz -= wp[1];
        let ok = false; if (Math.abs(px) < E && Math.abs(pz) < E && w.heightAt(px, pz) > 0.4) { const w2 = warp(px, pz), qx = px + w2[0], qz = pz + w2[1], di = Math.hypot(A.x - qx, A.z - qz), dj = Math.hypot(B.x - qx, B.z - qz); ok = Math.abs(di - dj) < 14; if (ok) for (let q = 0; q < nC; q++) if (q !== i && q !== j && Math.hypot(C[q].x - qx, C[q].z - qz) < Math.min(di, dj) - 2) { ok = false; break; } }
        if (ok) { if (!pen) { g.moveTo(X(px), Zf(pz)); pen = true; } else g.lineTo(X(px), Zf(pz)); } else pen = false;
      }
      g.stroke(); yield;
    }
    g.restore(); }
  yield;
  yield* waterLayer(w, F, { water: [34, 118, 176], hi: [112, 188, 226], bank: [150, 140, 100] });
  // ---- shipping lanes (sea) and air routes: faint dashed lines ----
  { g.save(); g.lineCap = 'butt'; g.setLineDash([7 * k, 9 * k]); g.lineWidth = Math.max(0.8, 1.3 * k);
    g.strokeStyle = 'rgba(214,240,248,0.34)'; if (w.lanes) { g.beginPath(); w.lanes.ring.forEach((p, i) => (i ? g.lineTo(X(p.x), Zf(p.z)) : g.moveTo(X(p.x), Zf(p.z)))); g.closePath(); g.stroke(); for (const sp of w.lanes.spurs) { g.beginPath(); sp.pts.slice(0, (sp.pts.length >> 1) + 1).forEach((p, i) => (i ? g.lineTo(X(p.x), Zf(p.z)) : g.moveTo(X(p.x), Zf(p.z)))); g.stroke(); } }
    g.strokeStyle = 'rgba(255,255,255,0.4)'; g.setLineDash([4 * k, 7 * k]); for (const a of w.airways || []) { g.beginPath(); a.pts.slice(0, (a.pts.length >> 1) + 2).forEach((p, i) => (i ? g.lineTo(X(p.x), Zf(p.z)) : g.moveTo(X(p.x), Zf(p.z)))); g.stroke(); }
    g.restore(); }
  yield* roadsLayer(w, F, { width: [1.6, 3.0, 5.0], slice: 8 });
  yield* urbanT2(w, F, { seed: w.seed0 * 7 + 3 });
  return c;
}

/** settlements: dots, districts and glittering mosaics */
function* urbanT2(w, F, o = {}) {
  const { g, k, X, Z: Zf } = F, R = new RNG(o.seed ?? 21), S = w.sites;
  const roofs = [[[190, 120, 84], 3], [[214, 206, 188], 3], [[172, 100, 76], 2], [[150, 160, 176], 2], [[226, 196, 120], 1]];
  const rect = (x, z, wd, hd, col, a = 1) => { g.fillStyle = rgb(col, 1, a); g.fillRect(X(x) - wd * k / 2, Zf(z) - hd * k / 2, wd * k, hd * k); };
  const ring = (s, r, col, wd, a) => { g.strokeStyle = rgb(col, 1, a); g.lineWidth = Math.max(0.7, wd * k); g.beginPath(); g.arc(X(s.x), Zf(s.z), r * k, 0, TAU); g.stroke(); };
  let vq = 0; for (const s of S.village || []) { blob(F, w, s, s.r * 1.3, 'rgba(168,152,112,0.5)'); lots(F, R, s, s.r * 1.1, 9, roofs, 1.25); if ((++vq & 31) === 0) yield; }
  yield;
  let tq = 0; for (const s of S.town || []) { if ((++tq & 3) === 0) yield; blob(F, w, s, s.r * 1.35, 'rgba(172,160,132,0.8)'); lots(F, R, s, s.r * 1.25, 38, roofs, 1.5); blob(F, w, { x: s.x + R.range(-1.5, 1.5), z: s.z + R.range(-1.5, 1.5) }, s.r * 0.22, 'rgba(104,150,76,0.9)'); }
  yield;
  for (const s of S.city || []) {
    const rr = s.r * 1.25; blob(F, w, s, rr * 1.18, 'rgba(142,134,116,0.55)'); blob(F, w, s, rr, 'rgba(126,128,136,0.95)'); ring(s, rr * 0.55, [70, 70, 78], 0.7, 0.7); ring(s, rr * 0.95, [70, 70, 78], 0.7, 0.6);
    lots(F, R, s, rr * 1.0, 150, [[[196, 198, 204], 3], [[110, 126, 150], 3], [[190, 150, 112], 2], [[222, 214, 190], 2]], 2.0); for (let i = 0; i < 3; i++) blob(F, w, { x: s.x + R.range(-rr, rr) * 0.7, z: s.z + R.range(-rr, rr) * 0.7 }, rr * R.range(0.07, 0.14), 'rgba(98,148,74,0.92)');
    lots(F, R, s, rr * 1.8, 40, roofs, 1.7); yield;
  }
  for (const s of S.metro || []) {   // the glittering mosaic
    const rr = s.r * 1.3; blob(F, w, s, rr * 1.25, 'rgba(120,112,100,0.55)'); blob(F, w, s, rr * 1.05, 'rgba(56,66,86,0.97)');
    for (let q = 1; q <= 4; q++) ring(s, rr * q * 0.22, [120, 134, 160], 0.8, 0.5); for (let a = 0; a < 12; a++) { g.strokeStyle = 'rgba(120,134,160,0.45)'; g.lineWidth = Math.max(0.6, 0.7 * k); g.beginPath(); g.moveTo(X(s.x), Zf(s.z)); g.lineTo(X(s.x + Math.cos(a * 0.5236 + s.yaw) * rr), Zf(s.z + Math.sin(a * 0.5236 + s.yaw) * rr)); g.stroke(); }
    const tile = [[[110, 170, 212], 4], [[196, 206, 218], 4], [[232, 196, 110], 3], [[84, 120, 168], 3], [[250, 240, 214], 2], [[148, 214, 224], 2]];
    for (let i = 0; i < 700; i++) { const t = R.next() * TAU, d = rr * Math.pow(R.next(), 0.85), sz = (1.5 + 2.4 * (1 - d / rr)) * (0.7 + 0.8 * R.next()); rect(s.x + Math.cos(t) * d, s.z + Math.sin(t) * d, sz, sz * (0.7 + 0.6 * R.next()), pickW(tile, R.next()), 0.95); }
    blob(F, w, { x: s.x + rr * 0.45, z: s.z - rr * 0.2 }, rr * 0.12, 'rgba(86,150,92,0.95)'); lots(F, R, s, rr * 2.0, 70, roofs, 1.8); yield;
  }
  for (const s of S.harbour || []) { blob(F, w, s, s.r * 1.15, 'rgba(126,124,116,0.92)'); g.save(); g.translate(X(s.x), Zf(s.z)); g.rotate(-s.yaw + Math.PI / 2); for (let i = 0; i < 16; i++) { g.fillStyle = rgb(pickW([[[200, 60, 50], 1], [[50, 100, 170], 1], [[210, 170, 60], 1], [[70, 140, 90], 1]], R.next()), 1, 0.9); g.fillRect(R.range(-0.9, 0.9) * s.r * k, R.range(-0.6, 0.2) * s.r * k, 2.2 * k, 1.1 * k); } g.fillStyle = 'rgba(100,98,92,0.95)'; g.fillRect(-s.r * 0.22 * k, 0, 0.44 * s.r * k, s.r * 1.0 * k); g.restore(); }
  for (const s of S.navalbase || []) { blob(F, w, s, s.r * 1.1, 'rgba(110,118,104,0.92)'); g.save(); g.translate(X(s.x), Zf(s.z)); g.rotate(-s.yaw + Math.PI / 2); g.fillStyle = 'rgba(96,98,100,0.95)'; g.fillRect(-s.r * 0.5 * k, 0, s.r * k, s.r * 0.9 * k); g.restore(); }
  for (const s of [...(S.nuclear || [])]) { blob(F, w, s, s.r * 1.25, 'rgba(112,116,118,0.92)'); for (const [dx, dz] of [[-2, -1], [1, -1.4]]) { g.fillStyle = 'rgba(232,230,222,0.96)'; g.beginPath(); g.arc(X(s.x + dx), Zf(s.z + dz), 1.5 * k, 0, TAU); g.fill(); } }
  for (const s of S.airport || []) { blob(F, w, s, s.r * 1.1, 'rgba(126,138,100,0.9)'); g.save(); g.translate(X(s.x), Zf(s.z)); g.rotate(-s.yaw + Math.PI / 2); g.fillStyle = 'rgba(54,56,60,0.97)'; g.fillRect(-s.r * 1.0 * k, -1.0 * k, s.r * 2.0 * k, 2.0 * k); g.fillRect(-1.0 * k, -s.r * 0.6 * k, 2.0 * k, s.r * 1.2 * k); g.fillStyle = 'rgba(236,236,230,0.9)'; for (let i = -7; i <= 7; i++) g.fillRect(i * s.r * 0.13 * k - 0.3 * k, -0.14 * k, 0.9 * k, 0.28 * k); g.fillStyle = 'rgba(90,92,96,0.95)'; g.fillRect(-s.r * 0.5 * k, 2.8 * k, s.r * 0.9 * k, 3.2 * k); g.restore(); }
  for (const s of S.milbase || []) { blob(F, w, s, s.r * 1.1, 'rgba(112,118,92,0.92)'); g.save(); g.translate(X(s.x), Zf(s.z)); g.rotate(-s.yaw + Math.PI / 2); g.fillStyle = 'rgba(60,62,60,0.97)'; g.fillRect(-s.r * 0.9 * k, -0.8 * k, s.r * 1.8 * k, 1.6 * k); g.restore(); lots(F, R, s, s.r * 0.8, 12, [[[96, 104, 84], 1], [[150, 150, 140], 1]], 1.8); }
  for (const s of S.silo || []) { blob(F, w, s, s.r * 1.15, 'rgba(112,120,96,0.92)'); for (let r = 0; r < 2; r++) for (let c = 0; c < 3; c++) { g.fillStyle = 'rgba(46,50,54,0.95)'; g.beginPath(); g.arc(X(s.x + (c - 1) * 3.8), Zf(s.z + (r - 0.5) * 3.4), 1.15 * k, 0, TAU); g.fill(); } }
  for (const s of S.solar || []) { g.save(); g.translate(X(s.x), Zf(s.z)); g.rotate(-s.yaw); g.fillStyle = 'rgba(214,190,132,0.9)'; g.fillRect(-s.r * 1.1 * k, -s.r * 1.1 * k, 2.2 * s.r * k, 2.2 * s.r * k); g.fillStyle = 'rgba(52,72,120,0.95)'; for (let r = 1; r <= 3; r++) { g.beginPath(); g.arc(0, 0, (r * 1.2 + 0.2) * k * 1.4, 0, TAU); g.lineWidth = 1.1 * k; g.strokeStyle = 'rgba(70,96,150,0.85)'; g.stroke(); } g.restore(); }
  for (const s of S.oil || []) { blob(F, w, s, s.r * 1.1, 'rgba(150,120,80,0.8)'); for (let i = 0; i < 7; i++) { g.fillStyle = 'rgba(40,36,34,0.85)'; g.beginPath(); g.arc(X(s.x + R.range(-1, 1) * s.r), Zf(s.z + R.range(-1, 1) * s.r), 0.7 * k, 0, TAU); g.fill(); } }
  for (const s of S.windfarm || []) { for (let i = 0; i < 6; i++) rect(s.x + R.range(-1, 1) * s.r, s.z + R.range(-1, 1) * s.r, 0.8, 0.8, [236, 236, 232], 0.9); }
  for (const s of S.spaceport || []) { blob(F, w, s, s.r * 1.1, 'rgba(142,150,134,0.95)'); g.fillStyle = 'rgba(84,90,96,0.96)'; g.beginPath(); g.arc(X(s.x - 3), Zf(s.z), 7 * k, 0, TAU); g.fill(); ring({ x: s.x - 3, z: s.z }, 4.6, [226, 226, 220], 0.5, 0.8); g.save(); g.translate(X(s.x), Zf(s.z)); g.rotate(-s.yaw); g.fillStyle = 'rgba(58,60,64,0.97)'; g.fillRect(-s.r * 1.0 * k, 7 * k, s.r * 2 * k, 1.6 * k); g.restore(); }
  for (const s of S.pyramids || []) { blob(F, w, s, s.r * 1.3, 'rgba(230,204,140,0.9)'); for (const [dx, dz, r] of [[-3.2, -1.5, 3.4], [2.6, -2.6, 2.7], [4.6, 2.2, 1.6]]) { g.fillStyle = 'rgba(222,178,98,0.96)'; g.beginPath(); g.moveTo(X(s.x + dx - r), Zf(s.z + dz - r)); g.lineTo(X(s.x + dx + r), Zf(s.z + dz - r)); g.lineTo(X(s.x + dx + r), Zf(s.z + dz + r)); g.lineTo(X(s.x + dx - r), Zf(s.z + dz + r)); g.closePath(); g.fill(); } }
  for (const s of S.volcano || []) { blob(F, w, s, s.r * 1.15, 'rgba(70,58,52,0.55)'); blob(F, w, s, s.r * 0.35, 'rgba(255,106,26,0.85)'); }
  for (const s of S.glacier || []) blob(F, w, s, s.r * 0.9, 'rgba(226,240,248,0.75)');
  for (const s of S.dam || []) { g.save(); g.translate(X(s.x), Zf(s.z)); g.rotate(-s.yaw); g.fillStyle = 'rgba(184,184,178,0.95)'; g.fillRect(-s.r * 1.3 * k, -1.2 * k, s.r * 2.6 * k, 2.4 * k); g.restore(); }
  yield;
}

/** emissive map: metropolis lights glitter, city / town dots, lamps along the highways, runway and pad lights, the volcano glows, silos pulse red */
export function* lightsT2(w, S) {
  const c = mkCanvas(S, S), g = c.getContext('2d'), E = w.E, k = S / (2 * E), X = (x) => (x + E) * k, Zf = (z) => (E - z) * k, R = new RNG((w.seed0 * 29 + 3) >>> 0), Sx = w.sites;
  g.fillStyle = '#000'; g.fillRect(0, 0, S, S);
  const dots = (s, rad, n, cols, sz, core = 0.5) => { for (let i = 0; i < n; i++) { const t = R.next() * TAU, r = rad * Math.pow(R.next(), core + 0.3), c2 = pickW(cols, R.next()); g.fillStyle = rgb(c2, 0.85, 0.4 + 0.4 * R.next()); const q = sz * (0.7 + 0.8 * R.next()); g.fillRect(X(s.x + Math.cos(t) * r) - q / 2, Zf(s.z + Math.sin(t) * r) - q / 2, q, q); } };
  const warm = [[[255, 200, 120], 4], [[255, 232, 180], 3], [[255, 150, 80], 2], [[200, 230, 255], 1]], cool = [[[190, 226, 255], 4], [[255, 236, 190], 3], [[150, 200, 255], 3], [[255, 190, 110], 2]], px = Math.max(1.3, 1.5 * k * 1.4);
  for (const s of Sx.metro || []) dots(s, s.r * 1.55, 850, cool, px * 1.1, 0.75);
  for (const s of Sx.city || []) dots(s, s.r * 1.6, 200, warm, px, 0.7);
  for (const s of Sx.town || []) dots(s, s.r * 1.4, 55, warm, px, 0.8);
  for (const s of Sx.village || []) dots(s, s.r * 1.3, 11, warm, px * 0.9, 0.8);
  for (const s of [...(Sx.harbour || []), ...(Sx.navalbase || []), ...(Sx.nuclear || []), ...(Sx.milbase || []), ...(Sx.oil || [])]) dots(s, s.r * 1.2, 36, [[[255, 190, 100], 2], [[255, 90, 70], 1], [[220, 240, 255], 1]], px, 0.6);
  for (const s of Sx.silo || []) dots(s, s.r * 0.9, 18, [[[255, 70, 50], 1]], px * 1.3, 0.5);
  for (const s of Sx.spaceport || []) { dots(s, s.r * 1.0, 80, [[[255, 255, 240], 3], [[255, 120, 90], 1]], px * 1.3, 0.5); g.fillStyle = 'rgba(255,240,200,0.9)'; g.beginPath(); g.arc(X(s.x - 3), Zf(s.z), 1.2 * k * 2, 0, TAU); g.fill(); }
  for (const s of Sx.volcano || []) { const gr = g.createRadialGradient(X(s.x), Zf(s.z), 0, X(s.x), Zf(s.z), s.r * 0.5 * k); gr.addColorStop(0, 'rgba(255,120,40,1)'); gr.addColorStop(1, 'rgba(255,60,0,0)'); g.fillStyle = gr; g.fillRect(X(s.x) - s.r * k, Zf(s.z) - s.r * k, 2 * s.r * k, 2 * s.r * k); }
  for (const s of Sx.airport || []) { g.save(); g.translate(X(s.x), Zf(s.z)); g.rotate(-s.yaw + Math.PI / 2); for (let i = -10; i <= 10; i++) { g.fillStyle = 'rgba(255,255,230,0.9)'; g.fillRect(i * s.r * 0.1 * k, -1.2 * k, px, px); g.fillRect(i * s.r * 0.1 * k, 1.1 * k, px, px); } g.restore(); }
  g.fillStyle = 'rgba(255,196,110,0.75)'; for (const r of w.roads) if (r.cls >= 3) for (let i = 0; i < r.pts.length; i += 1) { const p = r.pts[i]; g.fillRect(X(p.x) - px * 0.4, Zf(p.z) - px * 0.4, px * 0.8, px * 0.8); }
  yield; return c;
}
