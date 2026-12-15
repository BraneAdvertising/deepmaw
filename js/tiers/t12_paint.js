// Ground painter layers shared by T1 COUNTRY and T2 CONTINENT (browser: canvas 2D). Every layer is a generator that yields between chunks (the pregen slices it).
//   canvas pixel (px,py) <-> world x = (px/S*2-1)E, z = (1-py/S*2)E (canvas top = +z): X(x) = (x+E)k, Z(z) = (E-z)k with k = S/(2E).
//   baseLayer      colour field at S/4 (height, slope, forest cover, climate) smoothed up to S
//   fieldsLayer    patchwork of farm parcels on a few rotated lattices (hedge lines, crop rows)
//   forestLayer    forest cover mask + crown speckle
//   waterLayer     rivers (bank + water + highlight) and lakes
//   roadsLayer     roads (3 classes), rails, bridge decks
//   urbanLayer     settlement footprints (cities: blocks and streets, towns, villages, ports, airfields, plants ...)
//   lightsLayer    emissive map (window / street lights) for sunset and night
import { RNG, clamp, lerp, smoothstep, TAU, mkCanvas } from './kit.js';
import { lakeR } from './t12_map.js';

export const rgb = (c, m = 1, a = 1) => `rgba(${Math.min(255, c[0] * m) | 0},${Math.min(255, c[1] * m) | 0},${Math.min(255, c[2] * m) | 0},${a})`;
export const hex3 = (h) => [(h >> 16) & 255, (h >> 8) & 255, h & 255];
export const mix3 = (a, b, t) => [a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t, a[2] + (b[2] - a[2]) * t];
export const pickW = (list, r) => { let t = r * list.reduce((a, x) => a + x[1], 0); for (const x of list) { if ((t -= x[1]) <= 0) return x[0]; } return list[0][0]; };

/** frame helper: { k, X, Z, g } for a canvas of size S over the world of half-size E */
export const frame = (w, S, c) => { const E = w.E, k = S / (2 * E), g = c.getContext('2d'); w._paintCtx = g; return { E, S, k, X: (x) => (x + E) * k, Z: (z) => (E - z) * k, g, c }; };   // registers the context so GroundWorld.paintMacro can flush it between slices

/** colour field at S/4: shade(x, z, h, slope, i, j) -> [r,g,b]; then drawn smoothed to the whole canvas. Returns the canvas. */
export function* baseLayer(w, S, shade) {
  const E = w.E, c = mkCanvas(S, S), g = c.getContext('2d', { willReadFrequently: true }), s = S >> 2, small = mkCanvas(s, s), sg = small.getContext('2d'), id = sg.createImageData(s, s), d = id.data;
  for (let j = 0; j < s; j++) {
    for (let i = 0; i < s; i++) {
      const x = ((i + 0.5) / s * 2 - 1) * E, z = (1 - (j + 0.5) / s * 2) * E, h = w.heightAt(x, z), sl = Math.hypot(w.heightAt(x + 4, z) - w.heightAt(x - 4, z), w.heightAt(x, z + 4) - w.heightAt(x, z - 4)) / 8, q = shade(x, z, h, sl), k = (j * s + i) * 4;
      d[k] = q[0]; d[k + 1] = q[1]; d[k + 2] = q[2]; d[k + 3] = 255;
    }
    if ((j & 7) === 7) yield;
  }
  sg.putImageData(id, 0, 0); g.imageSmoothingEnabled = true; g.imageSmoothingQuality = 'high'; g.drawImage(small, 0, 0, S, S); yield; return c;
}

/**
 * patchwork parcels: o = { ok(x,z)->bool, cols:[[rgbArray, weight]], len:[min,max], wid:[min,max], angles:n regions, rows:0..1 chance of crop rows, seed }
 * Regional lattices keep neighbouring parcels aligned (like real country), bricked rows, hedge outlines.
 */
export function* fieldsLayer(w, F, o) {
  const { g, k, X, Z, E } = F, R = new RNG(o.seed ?? 5), nreg = o.regions ?? 4, n = w.noise, ang = (r) => 0.15 + r * (Math.PI / nreg) + 0.35 * Math.sin(r * 2.7);
  const region = (x, z) => Math.min(nreg - 1, Math.floor((n.fbm(x * 0.0021 + 7, z * 0.0021 - 3, 2) * 0.9 + 0.5) * nreg));
  let cnt = 0; g.save();
  for (let r = 0; r < nreg; r++) {
    const a = ang(r), ca = Math.cos(a), sa = Math.sin(a); let v = -E * 1.45;
    while (v < E * 1.45) {
      const wd = R.range(o.wid[0], o.wid[1]); let u = -E * 1.45 - R.range(0, 30);
      while (u < E * 1.45) {
        const L = R.range(o.len[0], o.len[1]), cu = u + L / 2, cv = v + wd / 2, x = cu * ca - cv * sa, z = cu * sa + cv * ca; u += L;
        if (Math.abs(x) > E || Math.abs(z) > E || region(x, z) !== r || !o.ok(x, z)) continue;
        let bad = 0; for (const [p, q] of [[1, 1], [-1, 1], [1, -1], [-1, -1]]) { const uu = cu + p * L * 0.5, vv = cv + q * wd * 0.5, px = uu * ca - vv * sa, pz = uu * sa + vv * ca; if (!o.ok(px, pz)) bad++; } if (bad > (4 - (o.corners ?? 4))) continue;   // o.corners: how many of the 4 corners must be inside the mask (default all)
        const col = pickW(o.pal ? o.pal(x, z) : o.cols, R.next()), m = 0.9 + 0.2 * R.next();
        g.save(); g.translate(X(x), Z(z)); g.rotate(-a); g.fillStyle = rgb(col, m, 0.96); g.fillRect(-L * k / 2, -wd * k / 2, L * k, wd * k);
        if (R.next() < (o.rows ?? 0.55)) { g.strokeStyle = rgb(col, m * 0.8, 0.4); g.lineWidth = Math.max(0.6, 0.45 * k); const st = Math.max(1.8, 2.3 * k); g.beginPath(); if (R.next() < 0.5) for (let y = -wd * k / 2 + st; y < wd * k / 2; y += st) { g.moveTo(-L * k / 2, y); g.lineTo(L * k / 2, y); } else for (let xx = -L * k / 2 + st; xx < L * k / 2; xx += st) { g.moveTo(xx, -wd * k / 2); g.lineTo(xx, wd * k / 2); } g.stroke(); }
        g.strokeStyle = o.hedge || 'rgba(38,74,32,0.34)'; g.lineWidth = Math.max(0.8, 0.9 * k); g.strokeRect(-L * k / 2, -wd * k / 2, L * k, wd * k); g.restore();
        if ((++cnt & 127) === 0) yield;
      }
      v += wd;
    }
  }
  g.restore(); yield;
}

/** forest: cover f(x,z) in 0..1 -> soft mask + crown speckle. o = { f, col:[r,g,b], light:[r,g,b], dark:[r,g,b], step, minF } */
export function* forestLayer(w, F, o) {
  const { g, k, X, Z, E, S } = F, R = new RNG(o.seed ?? 9), FS = Math.min(512, S >> 1), mk = mkCanvas(FS, FS), mg = mk.getContext('2d'), im = mg.createImageData(FS, FS), d = im.data, n = w.noise;
  for (let j = 0; j < FS; j++) {
    for (let i = 0; i < FS; i++) { const x = ((i + 0.5) / FS * 2 - 1) * E, z = (1 - (j + 0.5) / FS * 2) * E, f = o.f(x, z), q = (j * FS + i) * 4, a = clamp((f - 0.12) * 2.4, 0, 0.94); const pc = o.pals ? o.pals[o.pal(x, z)].col : o.col; d[q] = pc[0] + 12 * n.n2(x * 0.2, z * 0.2); d[q + 1] = pc[1] + 16 * n.n2(x * 0.17, z * 0.17 + 9); d[q + 2] = pc[2]; d[q + 3] = a * 255; }
    if ((j & 7) === 7) yield;
  }
  mg.putImageData(im, 0, 0); g.imageSmoothingEnabled = true; g.drawImage(mk, 0, 0, S, S); yield;
  const st = o.step ?? 2.7, rad = Math.max(0.8, (o.crown ?? 1.9) * k); let q = 0;
  for (let x = -E; x < E; x += st) {
    for (let z = -E; z < E; z += st) {
      const px = x + R.range(-st, st) * 0.5, pz = z + R.range(-st, st) * 0.5, f = o.f(px, pz); if (f < (o.minF ?? 0.42) || R.next() > f) continue;
      const r = rad * (0.75 + 0.5 * R.next()), t = R.next(), pp = o.pals ? o.pals[o.pal(px, pz)] : o; g.fillStyle = t < 0.4 ? rgb(pp.dark, 1, 0.55) : t < 0.8 ? rgb(pp.col, 1.15, 0.5) : rgb(pp.light, 1, 0.45); g.beginPath(); g.arc(X(px), Z(pz), r, 0, TAU); g.fill();
    }
    if ((++q % 6) === 0) yield;
  }
  yield;
}

/** rivers and lakes (the water meshes sit on top of this; the painted version carries the banks and reads from afar). o = { water, deep, bank, shore } */
export function* waterLayer(w, F, o) {
  const { g, k, X, Z } = F; g.lineCap = 'round'; g.lineJoin = 'round';
  const bank = o.bank || [132, 118, 84], wat = o.water || [60, 134, 170], hi = o.hi || [128, 190, 212];
  for (const l of w.lakes || []) {
    const poly = []; for (let i = 0; i < 48; i++) { const th = (i / 48) * TAU, r = lakeR(w, l, th); poly.push([l.x + Math.cos(th) * r, l.z + Math.sin(th) * r]); }
    for (const [grow, c, a] of [[3.4, bank, 0.85], [1.0, mix3(wat, hi, 0.25), 1], [-1.0, wat, 1], [-4, mix3(wat, [20, 60, 100], 0.5), 0.55]]) {
      g.fillStyle = rgb(c, 1, a); g.beginPath(); poly.forEach(([x, z], i) => { const dx = x - l.x, dz = z - l.z, d = Math.hypot(dx, dz) || 1, px = X(x + dx / d * grow), pz = Z(z + dz / d * grow); if (i) g.lineTo(px, pz); else g.moveTo(px, pz); }); g.closePath(); g.fill();
    }
  }
  yield;
  const seg = (p, q, wd, col) => { g.strokeStyle = col; g.lineWidth = Math.max(0.9, wd * k); g.beginPath(); g.moveTo(X(p.x), Z(p.z)); g.lineTo(X(q.x), Z(q.z)); g.stroke(); };
  for (const rv of w.rivers) { for (let i = 0; i + 1 < rv.pts.length; i++) { const p = rv.pts[i], q = rv.pts[i + 1], r = (p.r + q.r) / 2; seg(p, q, 2 * r + 4.6, rgb(bank, 1, 0.8)); } if (rv.pts.length) yield; }
  for (const rv of w.rivers) { for (let i = 0; i + 1 < rv.pts.length; i++) { const p = rv.pts[i], q = rv.pts[i + 1], r = (p.r + q.r) / 2; seg(p, q, 2 * r * 1.04, rgb(wat)); } }
  for (const rv of w.rivers) { for (let i = 0; i + 1 < rv.pts.length; i++) { const p = rv.pts[i], q = rv.pts[i + 1], r = (p.r + q.r) / 2; if (r > 2.4) seg(p, q, r * 0.7, rgb(hi, 1, 0.45)); } yield; }
}

/** roads, rails and bridge decks. o = { road:[c1,c2,c3] ... } uses the classes of w.roads[].cls (1 lane / 2 road / 3 highway) */
export function* roadsLayer(w, F, o = {}) {
  const { g, k, X, Z } = F; g.lineCap = 'round'; g.lineJoin = 'round';
  const path = (list, f) => { g.beginPath(); for (const r of list) { if (f && !f(r)) continue; r.pts.forEach((p, i) => (i ? g.lineTo(X(p.x), Z(p.z)) : g.moveTo(X(p.x), Z(p.z)))); } };
  const SL = o.slice || 0;   // o.slice: strokes in chunks of that many roads with a yield in between (software rasteriser: one dashed stroke of a long network is 100+ ms); overlaps of translucent strokes darken a little at the chunk seams
  const stroke = function* (list, f, wd, col, dash) { g.strokeStyle = col; g.lineWidth = Math.max(0.7, wd * k); g.setLineDash(dash ? dash.map((v) => v * k) : []); if (!SL) { path(list, f); g.stroke(); return; } for (let i = 0; i < list.length; i += SL) { path(list.slice(i, i + SL), f); g.stroke(); yield; } };
  const W = o.width || [1.7, 2.5, 3.5], roads = w.roads, rails = w.rails;
  yield* stroke(rails, null, 2.4, 'rgba(120,108,92,0.9)'); yield* stroke(rails, null, 1.5, 'rgba(176,164,142,0.95)'); yield* stroke(rails, null, 1.1, 'rgba(60,56,54,0.8)', [0.35, 1.0]); yield* stroke(rails, null, 0.5, 'rgba(34,34,38,0.9)'); yield;
  for (const cls of [1, 2, 3]) {
    const f = (r) => r.cls === cls;
    yield* stroke(roads, f, W[cls - 1] + 1.1, 'rgba(70,64,56,0.55)');
    yield* stroke(roads, f, W[cls - 1], cls === 1 ? 'rgb(186,166,122)' : cls === 2 ? 'rgb(104,104,108)' : 'rgb(84,86,92)');
    if (cls === 3) yield* stroke(roads, f, 0.42, 'rgba(236,230,200,0.9)', [2.2, 2.2]);
    if (cls === 2) yield* stroke(roads, f, 0.28, 'rgba(226,222,206,0.75)', [1.6, 2.6]);
    yield;
  }
  g.setLineDash([]);
  for (const b of w.bridges) { const wd = b.rail ? 2.6 : [0, 2.4, 3.4, 4.6][b.cls] || 3; g.save(); g.translate(X(b.x), Z(b.z)); g.rotate(Math.atan2(-b.uz, b.ux)); g.fillStyle = 'rgba(212,208,196,0.95)'; g.fillRect(-b.len * k / 2, -(wd + 1.2) * k / 2, b.len * k, (wd + 1.2) * k); g.fillStyle = b.rail ? 'rgba(80,74,70,0.9)' : 'rgba(92,92,98,0.95)'; g.fillRect(-b.len * k / 2, -wd * k / 2, b.len * k, wd * k); g.restore(); }
  yield;
}

/** one little town: random lots in a disc: o = { rad, n, col list ... } */
export const lots = (F, R, s, rad, n, cols, size = 1.3) => { const { g, X, Z, k } = F; for (let i = 0; i < n; i++) { const t = R.next() * TAU, r = rad * Math.sqrt(R.next()), c = pickW(cols, R.next()); g.fillStyle = rgb(c, 0.9 + 0.2 * R.next()); const sz = size * (0.7 + 0.8 * R.next()) * k; g.fillRect(X(s.x + Math.cos(t) * r) - sz / 2, Z(s.z + Math.sin(t) * r) - sz / 2, sz, sz * (0.7 + 0.6 * R.next())); } };
const irreg = (w, s, ang, base) => base * (1 + 0.25 * w.noise.fbm(Math.cos(ang) * 1.3 + s.x * 0.01, Math.sin(ang) * 1.3 + s.z * 0.01, 2));
export const blob = (F, w, s, rad, col, grow = 1) => { const { g, X, Z, k } = F; g.fillStyle = col; g.beginPath(); for (let i = 0; i <= 24; i++) { const a = (i / 24) * TAU, r = irreg(w, s, a, rad * grow); const px = X(s.x + Math.cos(a) * r), pz = Z(s.z + Math.sin(a) * r); if (i) g.lineTo(px, pz); else g.moveTo(px, pz); } g.closePath(); g.fill(); };

/** settlement footprints (T1 style; T2 draws its own metropolis mosaics) */
export function* urbanLayer(w, F, o = {}) {
  const { g, k, X, Z } = F, R = new RNG(o.seed ?? 21), S = w.sites, T = o.tone || {};
  const roofs = [[[168, 92, 70], 3], [[196, 120, 82], 2], [[150, 96, 84], 2], [[214, 206, 188], 3], [[186, 184, 176], 2], [[110, 120, 138], 1]];
  const grid = (s, ext, n, rot, col, wd) => { g.strokeStyle = col; g.lineWidth = Math.max(0.6, wd * k); g.beginPath(); for (let q = -n; q <= n; q++) { const o2 = (q / n) * ext, ca = Math.cos(rot), sa = Math.sin(rot); g.moveTo(X(s.x + (-ext) * ca - o2 * sa), Z(s.z + (-ext) * sa + o2 * ca)); g.lineTo(X(s.x + ext * ca - o2 * sa), Z(s.z + ext * sa + o2 * ca)); g.moveTo(X(s.x + o2 * ca - (-ext) * sa), Z(s.z + o2 * sa + (-ext) * ca)); g.lineTo(X(s.x + o2 * ca - ext * sa), Z(s.z + o2 * sa + ext * ca)); } g.stroke(); };
  for (const s of S.village || []) { blob(F, w, s, s.r * 1.25, 'rgba(158,146,112,0.55)'); lots(F, R, s, s.r * 1.15, 12, roofs, 1.2); }
  yield;
  for (const s of S.town || []) { blob(F, w, s, s.r * 1.3, 'rgba(166,156,132,0.85)'); grid(s, s.r * 1.1, 2, s.yaw, 'rgba(96,92,88,0.7)', 0.5); lots(F, R, s, s.r * 1.2, 46, roofs, 1.35); blob(F, w, { x: s.x + R.range(-2, 2), z: s.z + R.range(-2, 2) }, s.r * 0.25, 'rgba(104,150,76,0.9)'); }
  yield;
  for (const s of [...(S.city || []), ...(S.capital || [])]) {
    const big = s.type === 'capital', rr = s.r * (big ? 1.2 : 1.25);
    blob(F, w, s, rr * 1.12, 'rgba(140,132,114,0.55)'); blob(F, w, s, rr, 'rgba(122,124,130,0.95)');
    grid(s, rr * 1.0, big ? 6 : 4, s.yaw, 'rgba(60,60,66,0.8)', 0.55); grid(s, rr * 0.9, big ? 3 : 2, s.yaw + 0.5, 'rgba(60,60,66,0.6)', 0.7);
    lots(F, R, s, rr * 1.0, big ? 260 : 130, [[[188,190,196], 3], [[96,100,112], 3], [[172,128,104], 2], [[214,206,188], 2]], 1.5);
    for (let i = 0; i < (big ? 7 : 3); i++) blob(F, w, { x: s.x + R.range(-rr, rr) * 0.7, z: s.z + R.range(-rr, rr) * 0.7 }, rr * R.range(0.07, 0.15), 'rgba(98,148,74,0.92)');
    lots(F, R, s, rr * 1.7, big ? 60 : 36, roofs, 1.2); yield;
  }
  for (const s of S.harbour || []) { blob(F, w, s, s.r * 1.1, 'rgba(126,124,116,0.9)'); g.save(); g.translate(X(s.x), Z(s.z)); g.rotate(-s.yaw + Math.PI / 2); for (let i = 0; i < 18; i++) { g.fillStyle = rgb(pickW([[[200, 60, 50], 1], [[50, 100, 170], 1], [[210, 170, 60], 1], [[70, 140, 90], 1]], R.next()), 1, 0.9); g.fillRect((R.range(-0.9, 0.9) * s.r) * k, (R.range(-0.6, 0.2) * s.r) * k, 1.8 * k, 0.9 * k); } g.fillStyle = 'rgba(100,98,92,0.95)'; g.fillRect(-s.r * 0.2 * k, 0, 0.4 * s.r * k, s.r * 0.9 * k); g.restore(); }
  for (const s of [...(S.power || []), ...(S.nuclear || []), ...(S.refinery || [])]) { blob(F, w, s, s.r * 1.25, 'rgba(112,114,118,0.92)'); lots(F, R, s, s.r * 0.9, 12, [[[205, 205, 200], 1], [[150, 150, 156], 1]], 1.8); }
  for (const s of S.airport || []) { blob(F, w, s, s.r * 1.1, 'rgba(126,138,100,0.9)'); g.save(); g.translate(X(s.x), Z(s.z)); g.rotate(-s.yaw + Math.PI / 2); g.fillStyle = 'rgba(54,56,60,0.97)'; g.fillRect(-s.r * 1.0 * k, -0.9 * k, s.r * 2.0 * k, 1.8 * k); g.fillStyle = 'rgba(236,236,230,0.9)'; for (let i = -7; i <= 7; i++) g.fillRect(i * s.r * 0.13 * k - 0.3 * k, -0.12 * k, 0.8 * k, 0.24 * k); g.fillStyle = 'rgba(90,92,96,0.95)'; g.fillRect(-s.r * 0.5 * k, 2.6 * k, s.r * 0.9 * k, 3.0 * k); g.restore(); }
  for (const s of S.milbase || []) { blob(F, w, s, s.r * 1.1, 'rgba(112,118,92,0.92)'); g.save(); g.translate(X(s.x), Z(s.z)); g.rotate(-s.yaw + Math.PI / 2); g.fillStyle = 'rgba(60,62,60,0.97)'; g.fillRect(-s.r * 0.9 * k, -0.7 * k, s.r * 1.8 * k, 1.4 * k); g.restore(); lots(F, R, s, s.r * 0.8, 12, [[[96, 104, 84], 1], [[150, 150, 140], 1]], 1.6); }
  for (const s of S.solar || []) { g.save(); g.translate(X(s.x), Z(s.z)); g.rotate(-s.yaw); g.fillStyle = 'rgba(38,52,84,0.96)'; g.fillRect(-s.r * k, -s.r * 0.6 * k, 2 * s.r * k, 1.2 * s.r * k); g.strokeStyle = 'rgba(150,170,210,0.5)'; g.lineWidth = 0.5; g.beginPath(); for (let q = -3; q <= 3; q++) { g.moveTo(-s.r * k, q * 0.17 * s.r * k); g.lineTo(s.r * k, q * 0.17 * s.r * k); } g.stroke(); g.restore(); }
  for (const s of S.themepark || []) { blob(F, w, s, s.r * 1.2, 'rgba(200,190,150,0.95)'); lots(F, R, s, s.r, 24, [[[220, 70, 90], 1], [[70, 170, 220], 1], [[240, 200, 60], 1], [[90, 190, 100], 1]], 1.8); }
  for (const s of S.stadium || []) { blob(F, w, s, s.r * 1.3, 'rgba(150,150,150,0.95)'); blob(F, w, s, s.r * 0.75, 'rgba(90,150,70,0.95)'); }
  for (const s of S.castle || []) blob(F, w, s, s.r * 1.2, 'rgba(120,112,96,0.8)');
  for (const s of S.sam || []) blob(F, w, s, s.r, 'rgba(92,96,86,0.9)');
  for (const s of S.dam || []) { g.save(); g.translate(X(s.x), Z(s.z)); g.rotate(-s.yaw); g.fillStyle = 'rgba(176,176,170,0.95)'; g.fillRect(-s.r * 1.6 * k, -0.9 * k, s.r * 3.2 * k, 1.8 * k); g.restore(); }
  for (const s of S.ski || []) { g.strokeStyle = 'rgba(250,252,255,0.9)'; g.lineWidth = Math.max(1, 1.8 * k); const d = Math.hypot(s.x, s.z) || 1; for (let q = -2; q <= 2; q++) { g.beginPath(); g.moveTo(X(s.x + q * 2.6), Z(s.z + 11)); g.lineTo(X(s.x + q * 2.6 + (s.x / d) * 9), Z(s.z - 12)); g.stroke(); } }
  yield;
}

/** emissive map at S (the caller passes the smaller canvas size): lit windows, street lamps along roads, runway lights, funfair. Returns the canvas. */
export function* lightsLayer(w, S) {
  const c = mkCanvas(S, S), g = c.getContext('2d'), E = w.E, k = S / (2 * E), X = (x) => (x + E) * k, Z = (z) => (E - z) * k, R = new RNG((w.seed0 * 29 + 3) >>> 0), Sx = w.sites;
  g.fillStyle = '#000'; g.fillRect(0, 0, S, S);
  const dots = (s, rad, n, cols, sz, core = 0.5) => { for (let i = 0; i < n; i++) { const t = R.next() * TAU, r = rad * Math.pow(R.next(), core + 0.3), c2 = pickW(cols, R.next()); g.fillStyle = rgb(c2, 1, 0.55 + 0.45 * R.next()); const q = sz * (0.7 + 0.8 * R.next()); g.fillRect(X(s.x + Math.cos(t) * r) - q / 2, Z(s.z + Math.sin(t) * r) - q / 2, q, q); } };
  const warm = [[[255, 200, 120], 4], [[255, 232, 180], 3], [[255, 150, 80], 2], [[200, 230, 255], 1]], px = Math.max(1.2, 1.3 * k * 1.4);
  for (const s of Sx.capital || []) dots(s, s.r * 1.7, 1500, warm, px * 1.15, 0.7);
  for (const s of Sx.city || []) dots(s, s.r * 1.7, 700, warm, px, 0.7);
  for (const s of Sx.town || []) dots(s, s.r * 1.4, 150, warm, px, 0.8);
  for (const s of Sx.village || []) dots(s, s.r * 1.3, 14, warm, px * 0.9, 0.8);
  for (const s of [...(Sx.harbour || []), ...(Sx.power || []), ...(Sx.refinery || []), ...(Sx.nuclear || []), ...(Sx.milbase || [])]) dots(s, s.r * 1.2, 40, [[[255, 190, 100], 2], [[255, 90, 70], 1], [[220, 240, 255], 1]], px, 0.6);
  for (const s of Sx.themepark || []) dots(s, s.r * 1.2, 120, [[[255, 80, 140], 1], [[80, 220, 255], 1], [[255, 230, 80], 1], [[120, 255, 120], 1]], px * 1.2, 0.6);
  for (const s of Sx.stadium || []) dots(s, s.r * 1.1, 40, [[[255, 255, 240], 1]], px * 1.2, 0.6);
  for (const s of Sx.airport || []) { g.save(); g.translate(X(s.x), Z(s.z)); g.rotate(-s.yaw + Math.PI / 2); for (let i = -10; i <= 10; i++) { g.fillStyle = 'rgba(255,255,230,0.9)'; g.fillRect(i * s.r * 0.1 * k, -1.1 * k, px, px); g.fillRect(i * s.r * 0.1 * k, 1.0 * k, px, px); } g.restore(); }
  g.fillStyle = 'rgba(255,196,110,0.8)';
  for (const r of w.roads) if (r.cls >= 2) for (let i = 0; i < r.pts.length; i += r.cls >= 3 ? 1 : 2) { const p = r.pts[i]; g.fillRect(X(p.x) - px * 0.4, Z(p.z) - px * 0.4, px * 0.8, px * 0.8); }
  yield; return c;
}
