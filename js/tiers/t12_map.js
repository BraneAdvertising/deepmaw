// Map generator shared by T1 COUNTRY and T2 CONTINENT (pure JS, no DOM / GL: runs in node for tools/supply_check.js).
//   buildMap(w, P) is a generator (yield every few ms) called from the tier's world.carve(). It reads the raw height function on a coarse grid, then
//     1. hydrology: priority-flood depression filling + D8 flow accumulation -> river basins -> polylines with water levels, valley carving of w.hg
//     2. lakes (carved basins with a flat water level)
//     3. land use / forest cover (tier callback P.landuse)
//     4. settlement sites (capital, cities, towns, villages, harbours ... by best-candidate sampling, tier callback P.siteRules)
//     5. road / rail networks (A* over a cost grid, shared trunks, smoothing, bridges over rivers) and power lines (straight spans with pylon positions)
//   Output on the world: w.map {n, C, E, H, F, acc, rv, use, forest, ...}, w.sites, w.rivers, w.lakes, w.roads, w.rails, w.plines, w.bridges + sampling helpers.
import { RNG, clamp, lerp, smoothstep, TAU } from './kit.js';

const D8 = [[1, 0, 1], [-1, 0, 1], [0, 1, 1], [0, -1, 1], [1, 1, 1.4142], [1, -1, 1.4142], [-1, 1, 1.4142], [-1, -1, 1.4142]];
const SEA_H = 0.35;

/** binary min-heap over (key, id) pairs in typed arrays */
class Heap {
  constructor(cap) { this.k = new Float64Array(cap); this.v = new Int32Array(cap); this.n = 0; this.cap = cap; }
  push(key, v) { if (this.n >= this.cap) return; let i = this.n++; const K = this.k, V = this.v; while (i > 0) { const p = (i - 1) >> 1; if (K[p] <= key) break; K[i] = K[p]; V[i] = V[p]; i = p; } K[i] = key; V[i] = v; }
  pop() {
    const K = this.k, V = this.v, top = V[0], kk = K[--this.n], vv = V[this.n]; let i = 0; const n = this.n;
    while (true) { let c = 2 * i + 1; if (c >= n) break; if (c + 1 < n && K[c + 1] < K[c]) c++; if (K[c] >= kk) break; K[i] = K[c]; V[i] = V[c]; i = c; }
    K[i] = kk; V[i] = vv; return top;
  }
}

/** bilinear sample of a coarse Float32 grid (clamped) */
export function sampleGrid(m, arr, x, z) {
  let fx = (x + m.E) / m.C, fz = (z + m.E) / m.C; const n = m.n; fx = clamp(fx, 0, n - 1.001); fz = clamp(fz, 0, n - 1.001);
  const i = fx | 0, j = fz | 0, tx = fx - i, tz = fz - j, k = j * n + i;
  return (arr[k] * (1 - tx) + arr[k + 1] * tx) * (1 - tz) + (arr[k + n] * (1 - tx) + arr[k + n + 1] * tx) * tz;
}

export function* buildMap(w, P) {
  const rng = new RNG((w.seed0 * 977 + 13 + (P.seedMix || 0)) >>> 0), E = w.E, C = P.cell || 8, n = Math.floor((2 * E) / C) + 1, N = n * n, hg = w.hg, N0 = w.N, cs = w.cs, noise = w.noise;
  const X = (i) => -E + i * C, ci = (x) => clamp(Math.round((x + E) / C), 0, n - 1), cell = (x, z) => ci(z) * n + ci(x);
  const map = (w.map = { n, C, E, N });
  // ---- 0. coarse height grid (from the pure height function, so mobile (cs 6) and desktop (cs 4) agree) ----
  const H = (map.H = new Float32Array(N)); for (let j = 0; j < n; j++) { for (let i = 0; i < n; i++) H[j * n + i] = w.rawHeight(X(i), X(j)); if ((j & 15) === 15) yield; }
  const land = (map.land = new Uint8Array(N)); for (let c = 0; c < N; c++) land[c] = H[c] > SEA_H ? 1 : 0;
  const slopeG = (map.slope = new Float32Array(N)); for (let j = 1; j < n - 1; j++) for (let i = 1; i < n - 1; i++) { const k = j * n + i; slopeG[k] = Math.hypot(H[k + 1] - H[k - 1], H[k + n] - H[k - n]) / (2 * C); }
  yield;
  // ---- 1. hydrology: priority flood (Barnes) + flow accumulation ----
  const F = (map.F = new Float32Array(N)), dir = new Int32Array(N).fill(-1), closed = new Uint8Array(N), order = new Int32Array(N), heap = new Heap(N + 8); let oc = 0;
  for (let c = 0; c < N; c++) { const i = c % n, j = (c / n) | 0; if (!land[c] || i === 0 || j === 0 || i === n - 1 || j === n - 1) { closed[c] = 1; F[c] = H[c]; heap.push(F[c], c); } }
  while (heap.n) {
    const c = heap.pop(); if ((oc & 8191) === 8191) yield; order[oc++] = c; const i = c % n, j = (c / n) | 0, fc = F[c];
    for (let q = 0; q < 8; q++) { const a = i + D8[q][0], b = j + D8[q][1]; if (a < 0 || b < 0 || a >= n || b >= n) continue; const k = b * n + a; if (closed[k]) continue; closed[k] = 1; F[k] = Math.max(H[k], fc + 0.0025 * D8[q][2]); dir[k] = c; heap.push(F[k], k); }
  }
  yield;
  const acc = (map.acc = new Float32Array(N)); for (let c = 0; c < N; c++) acc[c] = land[c] ? 1 : 0;
  for (let k = oc - 1; k >= 0; k--) { const c = order[k], d = dir[c]; if (d >= 0 && land[c] && land[d]) acc[d] += acc[c]; }
  yield;
  // basins: mouth cells = land cells whose downstream cell is sea
  const mouths = []; for (let c = 0; c < N; c++) if (land[c] && dir[c] >= 0 && !land[dir[c]] && acc[c] > (P.minMouth ?? 250)) mouths.push(c);
  mouths.sort((a, b) => acc[b] - acc[a]); const chosen = [], minSep = P.mouthSep ?? 14;
  for (const c of mouths) { if (chosen.length >= P.rivers) break; const i = c % n, j = (c / n) | 0; if (chosen.some((o) => Math.hypot((o % n) - i, ((o / n) | 0) - j) < minSep)) continue; chosen.push(c); }
  const basin = new Int16Array(N); chosen.forEach((c, idx) => (basin[c] = idx + 1)); for (let k = 0; k < oc; k++) { const c = order[k]; if (basin[c] === 0 && dir[c] >= 0 && land[dir[c]]) basin[c] = basin[dir[c]]; }
  yield;
  // river threshold by bisection on the total river length (cells that belong to a chosen basin, drain >= Tb cells and lie below the head height limit)
  const hHead = P.headH ?? 28, count = (Tb) => { let s = 0; for (let c = 0; c < N; c++) if (basin[c] && acc[c] >= Tb && H[c] < hHead) s++; return s; };
  let lo = 6, hiT = 4000; for (let it = 0; it < 14; it++) { const mid = Math.sqrt(lo * hiT); if (count(mid) > (P.riverCells ?? 700)) lo = mid; else hiT = mid; if ((it & 3) === 3) yield; } const Tb = hiT;
  const rv = (map.rv = new Uint8Array(N)), rvW = (map.rvW = new Float32Array(N)); const wdOf = (a) => clamp((P.rw0 ?? 2.6) + (P.rwK ?? 0.2) * Math.sqrt(a), 3, P.rwMax ?? 26);
  for (let c = 0; c < N; c++) if (basin[c] && acc[c] >= Tb && H[c] < hHead) { rv[c] = 1; rvW[c] = wdOf(acc[c]); }
  const hasUp = new Uint8Array(N); for (let c = 0; c < N; c++) if (rv[c] && dir[c] >= 0 && rv[dir[c]]) hasUp[dir[c]] = 1;
  const seen = new Uint8Array(N), rivers = (w.rivers = []);
  const chaikin = (pts, it = 2) => { for (let t = 0; t < it; t++) { const o = [pts[0]]; for (let i = 0; i + 1 < pts.length; i++) { const a = pts[i], b = pts[i + 1]; o.push({ x: a.x * 0.75 + b.x * 0.25, z: a.z * 0.75 + b.z * 0.25, a: a.a * 0.75 + b.a * 0.25 }, { x: a.x * 0.25 + b.x * 0.75, z: a.z * 0.25 + b.z * 0.75, a: a.a * 0.25 + b.a * 0.75 }); } o.push(pts[pts.length - 1]); pts = o; } return pts; };
  const heads = []; for (let c = 0; c < N; c++) if (rv[c] && !hasUp[c]) heads.push(c); heads.sort((a, b) => acc[b] - acc[a]);
  let hq = 0; for (const h0 of heads) {
    if ((++hq & 3) === 0) yield;
    let c = h0, pts = []; const own = [];
    while (c >= 0) {
      const i = c % n, j = (c / n) | 0; pts.push({ x: X(i), z: X(j), a: acc[c] }); own.push(c); if (seen[c]) break; seen[c] = 1;
      const d = dir[c]; if (d < 0) break; if (!land[d]) { const di = d % n, dj = (d / n) | 0; pts.push({ x: X(di), z: X(dj), a: acc[c] * 1.02 }); break; } c = d;
    }
    if (pts.length < 4) continue;
    pts = chaikin(pts, 2); const ph = rng.range(0, 100); let run = 1e9, prev = null; const out = [];
    for (let k = 0; k < pts.length; k++) {   // meander + level (running minimum of the terrain along the course, so water never runs uphill)
      const p = pts[k], t = k / (pts.length - 1), wob = (noise.fbm(p.x * 0.011 + ph, p.z * 0.011 - ph, 2)) * (P.meander ?? 6) * (k > 3 && k < pts.length - 4 ? 1 : 0), nx = k + 1 < pts.length ? pts[k + 1].x - p.x : p.x - pts[k - 1].x, nz = k + 1 < pts.length ? pts[k + 1].z - p.z : p.z - pts[k - 1].z, il = 1 / (Math.hypot(nx, nz) || 1);
      const x = p.x - nz * il * wob, z = p.z + nx * il * wob, hh = w.rawHeight(x, z); run = Math.min(run, hh); out.push({ x, z, r: wdOf(p.a) * 0.5, lv: Math.max(0.1, run - 0.02), a: p.a });
    }
    // the last points sit in the sea: level 0.08, widen the mouth
    for (let k = out.length - 1; k >= 0 && w.rawHeight(out[k].x, out[k].z) <= SEA_H; k--) { out[k].lv = 0.08; out[k].r *= 1.4; }
    rivers.push({ pts: out, acc: pts[pts.length - 1].a, w: out[out.length - 1].r * 2 });
  }
  yield;
  // water distance (signed: < 0 inside the water) from a spatial hash of the river points; lakes are added below
  const rh = new Map(), RH = 16, rhKey = (x, z) => (Math.floor(x / RH) + 100) * 1000 + Math.floor(z / RH) + 100;
  for (const rv0 of rivers) for (const p of rv0.pts) { const k = rhKey(p.x, p.z); let a = rh.get(k); if (!a) rh.set(k, (a = [])); a.push(p); }
  w.waterDist = (x, z) => {
    let d = 1e9; const gx = Math.floor(x / RH), gz = Math.floor(z / RH);
    for (let i = -1; i <= 1; i++) for (let j = -1; j <= 1; j++) { const a = rh.get((gx + i + 100) * 1000 + gz + j + 100); if (a) for (const p of a) { const e = Math.hypot(p.x - x, p.z - z) - p.r; if (e < d) d = e; } }
    for (const l of w.lakes || []) { const e = Math.hypot(l.x - x, l.z - z) - l.r * 0.95; if (e < d) d = e; }
    return d;
  };
  // ---- carve the valleys into hg ----
  const carve = (x, z, r, bed, bank) => {   // flat channel (half-width r) with water 0.9 m deep; banks are raised to >= water level + 0.45 next to the water and blend into the terrain over `bank` + 4 m
    const R = r + bank + 4, lev = bed + 1.35, i0 = Math.max(0, Math.floor((x - R + E) / cs)), i1 = Math.min(N0 - 1, Math.ceil((x + R + E) / cs)), j0 = Math.max(0, Math.floor((z - R + E) / cs)), j1 = Math.min(N0 - 1, Math.ceil((z + R + E) / cs));
    for (let j = j0; j <= j1; j++) for (let i = i0; i <= i1; i++) {
      const d = Math.hypot(-E + i * cs - x, -E + j * cs - z); if (d >= R) continue; const k = j * N0 + i, h0 = hg[k], hb = h0 < lev && h0 > 0.15 ? lev + (h0 - lev) * smoothstep(r + 4, R, d) : h0, hn = bed + (hb - bed) * smoothstep(r * 0.85, r + 4, d);
      if (hn < h0 || (h0 < lev && h0 > 0.15 && d > r)) hg[k] = hn;
    }
  };
  let st = 0; for (const rv0 of rivers) {
    const p = rv0.pts; for (let k = 0; k < p.length; k++) { const q = p[k], nx = p[Math.min(k + 1, p.length - 1)], pr = p[Math.max(k - 1, 0)]; const seg = Math.hypot(nx.x - pr.x, nx.z - pr.z) || 1; const m = Math.max(1, Math.round(seg / 2 / 3)); for (let s = 0; s < m; s++) { const t = s / m; carve(lerp(q.x, nx.x, t * 0.5), lerp(q.z, nx.z, t * 0.5), lerp(q.r, nx.r, t * 0.5), lerp(q.lv, nx.lv, t * 0.5) - 0.9, clamp(q.r * 1.1 + 3, 4.5, 16)); } if ((++st & 31) === 0) yield; }
  }
  // ---- 2. lakes: flat water in carved bowls ----
  const lakes = (w.lakes = []), nearRiver = (x, z, d) => { for (const r of rivers) for (let i = 0; i < r.pts.length; i += 2) if (Math.hypot(r.pts[i].x - x, r.pts[i].z - z) < d) return true; return false; };
  for (let t = 0, got = 0; t < 400 && got < P.lakes; t++) {
    const a = rng.range(0, TAU), d0 = rng.range(P.lakeIn0 ?? 0.12, P.lakeIn1 ?? 0.7) * w.coastR(a), x = Math.cos(a) * d0, z = Math.sin(a) * d0, r = rng.range(P.lakeR0 ?? 18, P.lakeR1 ?? 34), h = w.rawHeight(x, z);
    if (h < (P.lakeH0 ?? 2.4) || h > (P.lakeH1 ?? 16) || w.inlandDist(x, z) < 90 + r) continue;
    let rel = 0; for (let q = 0; q < 8; q++) rel = Math.max(rel, Math.abs(w.rawHeight(x + Math.cos(q * 0.785) * r * 1.5, z + Math.sin(q * 0.785) * r * 1.5) - h)); if (rel > (P.lakeRel ?? 2.6) || nearRiver(x, z, r * 1.6 + 30) || lakes.some((l) => Math.hypot(l.x - x, l.z - z) < l.r + r + 50)) continue;
    const lv = h - 0.25, R = r * 1.7, pa = rng.range(0, 50), shape = (th) => 1 + 0.28 * noise.fbm(Math.cos(th) * 1.4 + pa, Math.sin(th) * 1.4 - pa, 2);
    const i0 = Math.max(0, Math.floor((x - R * 1.4 + E) / cs)), i1 = Math.min(N0 - 1, Math.ceil((x + R * 1.4 + E) / cs)), j0 = Math.max(0, Math.floor((z - R * 1.4 + E) / cs)), j1 = Math.min(N0 - 1, Math.ceil((z + R * 1.4 + E) / cs));
    for (let j = j0; j <= j1; j++) for (let i = i0; i <= i1; i++) {
      const px = -E + i * cs - x, pz = -E + j * cs - z, d = Math.hypot(px, pz), rr = r * shape(Math.atan2(pz, px)), k = j * N0 + i, h0 = hg[k];
      const bowl = lv - 2.4 * (1 - Math.pow(Math.min(1, d / rr), 2)), rim = Math.max(h0, lv + 0.4), tgt = lerp(bowl, rim, smoothstep(rr * 0.95, rr + 9, d)); if (d < rr + 14) hg[k] = d < rr * 0.95 ? Math.min(h0, bowl) : (tgt < h0 || h0 < lv + 0.4 ? tgt : h0);
    }
    lakes.push({ x, z, r, lv, shape: pa }); got++; yield;
  }
  // distance-to-water field (cells, up to 6) for fertility / riparian cover
  const dW = (map.dW = new Uint8Array(N).fill(9)), q = []; for (let c = 0; c < N; c++) if (rv[c]) { dW[c] = 0; q.push(c); }
  for (const l of lakes) { const i0 = ci(l.x - l.r), i1 = ci(l.x + l.r), j0 = ci(l.z - l.r), j1 = ci(l.z + l.r); for (let j = j0; j <= j1; j++) for (let i = i0; i <= i1; i++) if (Math.hypot(X(i) - l.x, X(j) - l.z) < l.r * 1.2) { const c = j * n + i; dW[c] = 0; q.push(c); } }
  for (let qi = 0; qi < q.length; qi++) { const c = q[qi], d = dW[c]; if (d >= 6) continue; const i = c % n, j = (c / n) | 0; for (let s = 0; s < 4; s++) { const a = i + D8[s][0], b = j + D8[s][1]; if (a < 0 || b < 0 || a >= n || b >= n) continue; const k = b * n + a; if (dW[k] > d + 1) { dW[k] = d + 1; q.push(k); } } }
  yield;
  // ---- 3. land use ----
  const use = (map.use = new Uint8Array(N)), forest = (map.forest = new Float32Array(N)); { const lu = P.landuse(w, map, rng); if (lu && typeof lu.next === 'function') yield* lu; }
  yield;
  // ---- 4. sites ----
  const sites = (w.sites = {}); for (const t of P.siteTypes) sites[t] = []; const all = []; sites.spawn = [];
  const clear = (x, z, r) => { for (let k = 0; k < 8; k++) { const t = (k / 8) * TAU; if (w.rawHeight(x + Math.cos(t) * r, z + Math.sin(t) * r) < 0.7) return false; } return w.rawHeight(x, z) > 0.9; };
  const tooClose = (x, z, md, type) => { for (const s of all) if ((!type || s.type === type) && Math.hypot(s.x - x, s.z - z) < md + (type ? 0 : s.r * 0.4)) return true; return false; };
  const addSite = (type, x, z, o = {}) => { const s = { type, x, z, r: (P.siteR && P.siteR[type]) ?? 3, yaw: 0, ...o }; (sites[type] || (sites[type] = [])).push(s); all.push(s); return s; };
  // plateau(x, z, r, blend, h): flatten the terrain to height h inside radius r, blended to the old surface over `blend` metres (guaranteed landmark sites)
  const plateau = (x, z, r, blend, h) => {
    const R = r + blend, i0 = Math.max(0, Math.floor((x - R + E) / cs)), i1 = Math.min(N0 - 1, Math.ceil((x + R + E) / cs)), j0 = Math.max(0, Math.floor((z - R + E) / cs)), j1 = Math.min(N0 - 1, Math.ceil((z + R + E) / cs));
    for (let j = j0; j <= j1; j++) for (let i = i0; i <= i1; i++) { const d = Math.hypot(-E + i * cs - x, -E + j * cs - z); if (d >= R) continue; const k = j * N0 + i; hg[k] = lerp(h, hg[k], smoothstep(r, R, d)); }
  };
  const R0 = (w.R0 || 400), ctxS = { w, map, rng, plateau, H, rv, rvW, dW, use, forest, slopeG, X, ci, cell, clear, tooClose, addSite, sites, all, nearRiver, rivers, lakes, E, C, n, SEA_H };
  // spawn sites: 12 coastal spots (every 30 degrees); dry land is guaranteed (a spawn beach is raised when the shore is not usable)
  for (let k = 0; k < 12; k++) {
    const a = (k * TAU) / 12; let done = false;
    for (let t = 0; t < 14 && !done; t++) {
      const r = w.coastR(a) - 30 - t * 5, x = Math.cos(a) * r, z = Math.sin(a) * r, h = w.rawHeight(x, z);
      if (h > 0.9 && h < 9 && clear(x, z, 9) && Math.abs(w.rawHeight(x + 12, z) - h) + Math.abs(w.rawHeight(x, z + 12) - h) < 5 && !nearRiver(x, z, 30) && !lakes.some((l) => Math.hypot(l.x - x, l.z - z) < l.r + 25) && !tooClose(x, z, 26)) { sites.spawn[k] = addSite('village', x, z, { spawn: true, ang: a }); done = true; }
    }
    if (!done) {   // raise a beach platform: land 1.8 m high, blended over 30 m (never inside a river: the rivers are already carved, so only shift along the coast)
      for (const off of [0, 0.06, -0.06, 0.12, -0.12]) {
        const aa = a + off, r = w.coastR(aa) - 32, x = Math.cos(aa) * r, z = Math.sin(aa) * r; if (nearRiver(x, z, 34) || tooClose(x, z, 26)) continue;
        const i0 = Math.max(0, Math.floor((x - 40 + E) / cs)), i1 = Math.min(N0 - 1, Math.ceil((x + 40 + E) / cs)), j0 = Math.max(0, Math.floor((z - 40 + E) / cs)), j1 = Math.min(N0 - 1, Math.ceil((z + 40 + E) / cs));
        for (let j = j0; j <= j1; j++) for (let i = i0; i <= i1; i++) { const d = Math.hypot(-E + i * cs - x, -E + j * cs - z); if (d > 40) continue; const kk = j * N0 + i, t = 1 - smoothstep(18, 40, d); hg[kk] = lerp(hg[kk], Math.max(hg[kk], 1.8 + 0.05 * (30 - d)), t); }
        sites.spawn[k] = addSite('village', x, z, { spawn: true, ang: a }); break;
      }
    }
  }
  yield; { const sr = P.siteRules(w, ctxS); if (sr && typeof sr.next === 'function') yield* sr; } yield;
  // the hero's start point of every spawn village: ~12 m seaward of the village centre, dry (> 0.85 m), not in water (guaranteed: falls back to the village centre, which was checked dry)
  for (const s of sites.spawn) if (s) { const d = Math.hypot(s.x, s.z) || 1, ux = s.x / d, uz = s.z / d; let sp = null; for (let t = 13; t >= 0; t -= 1.5) { const x = s.x + ux * t, z = s.z + uz * t; if (w.heightAt(x, z) > 0.85 && w.waterDist(x, z) > 4) { sp = { x, z }; break; } } s.sp = sp || { x: s.x, z: s.z }; }
  // ---- 5. networks ----
  const nets = buildNetworks(w, P, ctxS); yield* nets; yield;
  w.roadLen = w.roads.reduce((a, r) => a + r.len, 0); w.railLen = w.rails.reduce((a, r) => a + r.len, 0);
  yield; if (P.lanes) yield* buildLanes(w, P, sites); yield;
  w.deckAt = (x, z) => { const b = w._bgrid && w._bgrid.get(((Math.floor(x / 24) + 200) * 1000) + Math.floor(z / 24) + 200); if (!b) return -1e9; let best = -1e9; for (const q of b) { const dx = x - q.x, dz = z - q.z, u = dx * q.ux + dz * q.uz, v = -dx * q.uz + dz * q.ux; if (Math.abs(u) < q.len / 2 && Math.abs(v) < 2.4 && q.y > best) best = q.y; } return best; };
  return map;
}

/**
 * Shipping lanes: a closed ring of deep water around the whole coast (offset P.laneOff metres from the shore, smoothed) plus a spur out of every harbour (out and back as one closed loop).
 * w.lanes = { ring, ringRev, spurs:[{pts, site}] }; ships use drift type 'lane' on them (t12_world.js).
 */
function* buildLanes(w, P, sites) {
  const off = P.laneOff ?? 120, M = 240, rad = new Float32Array(M), tmp = new Float32Array(M), lim = w.limit * 0.95;
  for (let i = 0; i < M; i++) { const a = (i / M) * TAU, c = Math.cos(a), s = Math.sin(a); let r = w.coastR(a) + off; for (let t = 0; t < 14 && w.heightAt(c * r, s * r) > -4; t++) r += 12; rad[i] = Math.min(r, lim); if ((i & 31) === 31) yield; }
  for (let pass = 0; pass < 6; pass++) { for (let i = 0; i < M; i++) tmp[i] = (rad[(i + M - 2) % M] + 2 * rad[(i + M - 1) % M] + 3 * rad[i] + 2 * rad[(i + 1) % M] + rad[(i + 2) % M]) / 9; rad.set(tmp); }
  const ring = []; for (let i = 0; i < M; i++) { const a = (i / M) * TAU; ring.push({ x: Math.cos(a) * rad[i], z: Math.sin(a) * rad[i] }); }
  const spurs = [];
  for (const type of P.laneSites || ['harbour']) for (const s of sites[type] || []) {
    const a = Math.atan2(s.z, s.x), ri = ((Math.round((a < 0 ? a + TAU : a) / TAU * M)) % M + M) % M, goal = ring[ri], dx = goal.x - s.x, dz = goal.z - s.z, L = Math.hypot(dx, dz), m = Math.max(2, Math.round(L / 10)), pts = [];
    for (let i = 0; i <= m; i++) { const t = i / m, x = s.x + dx * t, z = s.z + dz * t; if (w.heightAt(x, z) < -1.2) pts.push({ x, z }); }
    if (pts.length > 3) spurs.push({ pts: pts.concat(pts.slice().reverse()), site: s });
  }
  w.lanes = { ring, ringRev: ring.slice().reverse(), spurs };
}

/** road / rail / power-line networks over the sites (generator) */
function* buildNetworks(w, P, S) {
  const { map, rng, H, rv, rvW, slopeG, X, ci, cell, sites, all, E, C, n, lakes } = S, N = n * n;
  w.roads = []; w.rails = []; w.plines = []; w.bridges = [];
  const base = new Float32Array(N), rail = new Float32Array(N);
  const USNOW = P.useSnow ?? 6, UWET = P.useWet ?? 5;   // land-use classes that are impassable / marshy (T1: 6 / 5)
  for (let c = 0; c < N; c++) {
    const sl = slopeG[c], h = H[c], f = map.forest[c];
    if (h < 0.55 || map.use[c] === USNOW) { base[c] = rail[c] = 1e9; continue; }   // sea / snow
    const rb = rv[c] ? 22 + rvW[c] : 0, ex = P.extraCost ? P.extraCost(map.use[c]) : 0; base[c] = 1 + Math.min(40, 9 * sl * sl / (0.04 + sl)) + 0.6 * f + rb + (h > 24 ? 4 : 0) + (map.use[c] === UWET ? 6 : 0) + ex;
    rail[c] = 1 + Math.min(80, 26 * sl * sl / (0.03 + sl)) + 0.8 * f + (rv[c] ? 60 + rvW[c] * 2 : 0) + (map.use[c] === UWET ? 12 : 0) + ex * 1.5;
  }
  yield;
  for (const l of lakes) { const i0 = ci(l.x - l.r * 1.5), i1 = ci(l.x + l.r * 1.5), j0 = ci(l.z - l.r * 1.5), j1 = ci(l.z + l.r * 1.5); for (let j = j0; j <= j1; j++) for (let i = i0; i <= i1; i++) if (Math.hypot(X(i) - l.x, X(j) - l.z) < l.r * 1.45) base[j * n + i] = rail[j * n + i] = 1e9; }
  const used = new Uint8Array(N), usedRail = new Uint8Array(N), gS = new Float32Array(N), came = new Int32Array(N), stamp = new Uint32Array(N), heap = new Heap(N * 8 + 16); let sq = 0;
  // connected components of the passable cells (base and rail share the same impassable mask): an A* towards an unreachable site (island, snow-locked valley) used to burn its whole
  // 90k-expansion budget (220-350 ms in ONE slice on T2 seed 27); with the labels it is refused up front.
  const comp = new Int32Array(N).fill(-1), stk = new Int32Array(N); let nComp = 0;
  for (let s0 = 0; s0 < N; s0++) {
    if (comp[s0] >= 0 || base[s0] >= 1e8) continue; let sp = 0; stk[sp++] = s0; comp[s0] = nComp;
    while (sp) { const c = stk[--sp], i = c % n, j = (c / n) | 0; for (let q = 0; q < 8; q++) { const x = i + D8[q][0], y = j + D8[q][1]; if (x < 0 || y < 0 || x >= n || y >= n) continue; const k = y * n + x; if (comp[k] < 0 && base[k] < 1e8) { comp[k] = nComp; stk[sp++] = k; } } }
    nComp++;
  }
  yield;
  const compsOf = (c) => { if (comp[c] >= 0) return [comp[c]]; const o = [], i = c % n, j = (c / n) | 0; for (let q = 0; q < 8; q++) { const x = i + D8[q][0], y = j + D8[q][1]; if (x < 0 || y < 0 || x >= n || y >= n) continue; const l = comp[y * n + x]; if (l >= 0 && o.indexOf(l) < 0) o.push(l); } return o; };
  const reach = (a, b) => { if (a === b) return true; const A = compsOf(a), B = compsOf(b); for (const x of A) if (B.indexOf(x) >= 0) return true; return false; };
  const astar = (a, b, cost, cls, reuse, used) => {
    sq++; const ai = a % n, aj = (a / n) | 0, bi = b % n, bj = (b / n) | 0; heap.n = 0; gS[a] = 0; came[a] = -1; stamp[a] = sq; heap.push(Math.hypot(ai - bi, aj - bj), a); let exp = 0;
    while (heap.n) {
      const c = heap.pop(); if (c === b) break; if (++exp > 90000) return null; const i = c % n, j = (c / n) | 0, gc = gS[c];
      for (let q = 0; q < 8; q++) {
        const x = i + D8[q][0], y = j + D8[q][1]; if (x < 0 || y < 0 || x >= n || y >= n) continue; const k = y * n + x; let cc = cost[k]; if (cc >= 1e8) { if (k !== b) continue; cc = 6; }
        const g2 = gc + D8[q][2] * cc * (used[k] >= cls ? reuse : 1); if (stamp[k] === sq && gS[k] <= g2) continue; stamp[k] = sq; gS[k] = g2; came[k] = c; heap.push(g2 + Math.hypot(x - bi, y - bj), k);
      }
    }
    if (stamp[b] !== sq) return null; const path = []; for (let c = b; c >= 0; c = came[c]) path.push(c); path.reverse(); return path;
  };
  const smooth = (cells, spacing = 9) => {
    let pts = cells.map((c) => ({ x: X(c % n), z: X((c / n) | 0) })); if (pts.length < 3) return pts;
    for (let t = 0; t < 2; t++) { const o = [pts[0]]; for (let i = 0; i + 1 < pts.length; i++) { const a = pts[i], b = pts[i + 1]; o.push({ x: a.x * 0.75 + b.x * 0.25, z: a.z * 0.75 + b.z * 0.25 }, { x: a.x * 0.25 + b.x * 0.75, z: a.z * 0.25 + b.z * 0.75 }); } o.push(pts[pts.length - 1]); pts = o; }
    const out = [pts[0]]; let acc = 0; for (let i = 1; i < pts.length; i++) { const d = Math.hypot(pts[i].x - pts[i - 1].x, pts[i].z - pts[i - 1].z); acc += d; if (acc >= spacing) { out.push(pts[i]); acc = 0; } } out.push(pts[pts.length - 1]); return out;
  };
  const edges = new Set(), key = (A, B) => (A.id < B.id ? A.id + '-' + B.id : B.id + '-' + A.id);
  all.forEach((s, i) => (s.id = i));
  const link = (A, B, kind, cls) => {
    const k = kind + key(A, B); if (edges.has(k) || A === B) return false; edges.add(k);
    if (!reach(cell(A.x, A.z), cell(B.x, B.z))) return false;
    const U = kind === 'rail' ? usedRail : used, path = astar(cell(A.x, A.z), cell(B.x, B.z), kind === 'rail' ? rail : base, cls, kind === 'rail' ? 0.45 : 0.3, U); if (!path || path.length < 2) return false;
    for (const c of path) if (U[c] < cls) U[c] = cls;
    const pts = smooth(path, kind === 'rail' ? 10 : 9); let len = 0; for (let i = 1; i < pts.length; i++) len += Math.hypot(pts[i].x - pts[i - 1].x, pts[i].z - pts[i - 1].z);
    const r = { a: A, b: B, pts, len, cls, kind }; (kind === 'rail' ? w.rails : w.roads).push(r);
    // bridges: stretches of the (densely sampled) path that run over water
    let inW = false, p0 = null, last = null; const wd = w.waterDist, mkB = (p0, p1) => { const d = Math.hypot(p1.x - p0.x, p1.z - p0.z); if (d < 1.5 || d > 70) return; const ux = (p1.x - p0.x) / d, uz = (p1.z - p0.z) / d, mx = (p0.x + p1.x) / 2, mz = (p0.z + p1.z) / 2; for (const o of w.bridges) if (o.rail === (kind === 'rail') && Math.hypot(o.x - mx, o.z - mz) < 10) { if (cls > o.cls) o.cls = cls; return; } w.bridges.push({ x: (p0.x + p1.x) / 2, z: (p0.z + p1.z) / 2, ux, uz, len: d + 8, cls: kind === 'rail' ? 0 : cls, rail: kind === 'rail' }); };
    for (let i = 0; i + 1 < pts.length; i++) {
      const a = pts[i], b = pts[i + 1], d = Math.hypot(b.x - a.x, b.z - a.z), m = Math.max(1, Math.ceil(d / 2));
      for (let t = 0; t <= m; t++) { const q = { x: a.x + (b.x - a.x) * t / m, z: a.z + (b.z - a.z) * t / m }, on = wd(q.x, q.z) < 1.2 && w.rawHeight(q.x, q.z) > 0.2; if (on && !inW) { inW = true; p0 = q; } else if (!on && inW) { inW = false; mkB(p0, last || q); } last = q; }
    }
    if (inW) mkB(p0, last);
    return true;
  };
  const near = (A, list, k, maxD) => list.filter((B) => B !== A).map((B) => [Math.hypot(A.x - B.x, A.z - B.z), B]).filter((p) => p[0] < maxD).sort((p, q) => p[0] - q[0]).slice(0, k).map((p) => p[1]);
  const mst = function* (list, kind, cls, extra = 0) {   // generator: one yield per routed link (each A* is a few ms; the whole MST used to be a single 300+ ms slice)
    if (list.length < 2) return; const cand = []; for (let i = 0; i < list.length; i++) for (let j = i + 1; j < list.length; j++) cand.push([Math.hypot(list[i].x - list[j].x, list[i].z - list[j].z), list[i], list[j]]); cand.sort((a, b) => a[0] - b[0]);
    const uf = new Map(list.map((s) => [s, s])), find = (s) => { while (uf.get(s) !== s) { uf.set(s, uf.get(uf.get(s))); s = uf.get(s); } return s; }; let ex = 0;
    for (const [d, A, B] of cand) { if (find(A) !== find(B)) { if (link(A, B, kind, cls)) { uf.set(find(A), find(B)); yield; } } else if (ex < extra && d < (P.loopD ?? 420) && rng.next() < 0.5) { if (link(A, B, kind, cls)) { ex++; yield; } } }
  };
  const big = [...(sites.capital || []), ...(sites.metro || []), ...(sites.city || [])], towns = sites.town || [], vill = sites.village || [], rest = (P.linkTypes || ['harbour', 'power', 'airport', 'milbase', 'nuclear', 'refinery', 'ski', 'themepark', 'dam']).flatMap((t) => sites[t] || []);
  yield* mst(big, 'road', 3, 2); yield;
  yield* mst(big.concat(towns), 'rail', 1, 1); yield;
  let q = 0; for (const T of towns) { for (const B of near(T, big.concat(towns), 2, 300)) link(T, B, 'road', 2); if ((++q & 1) === 0) yield; }
  for (const R of rest) { for (const B of near(R, big.concat(towns), 1, 360)) link(R, B, 'road', 2); yield; }
  q = 0; for (const V of vill) { const tgt = near(V, big.concat(towns).concat(vill), 2, 190); if (tgt[0]) link(V, tgt[0], 'road', 1); if (V.spawn && tgt[1]) link(V, tgt[1], 'road', 1); if ((++q & 3) === 0) yield; }
  // bridges: spatial hash for deckAt(), deck height = river level + 0.7
  const bg = (w._bgrid = new Map()), cb = [];
  for (const b of w.bridges) {
    let lv = 0.3, bw = 8; for (const r of w.rivers) for (let i = 0; i < r.pts.length; i += 2) if (Math.hypot(r.pts[i].x - b.x, r.pts[i].z - b.z) < 14) { lv = r.pts[i].lv; bw = r.pts[i].r * 2; }
    b.len = Math.max(b.len, bw + 8); b.yaw = Math.atan2(b.ux, b.uz); b.lv = lv; { const hu = (t) => w.heightAt(b.x + b.ux * t, b.z + b.uz * t); b.y = Math.max(lv + 0.7, hu(b.len / 2 - 1), hu(-b.len / 2 + 1)) + 0.1; }
    cb.push(b); for (let gx = Math.floor((b.x - b.len) / 24); gx <= Math.floor((b.x + b.len) / 24); gx++) for (let gz = Math.floor((b.z - b.len) / 24); gz <= Math.floor((b.z + b.len) / 24); gz++) { const k = (gx + 200) * 1000 + gz + 200; let a = bg.get(k); if (!a) bg.set(k, (a = [])); a.push(b); }
  }
  yield;
  // power lines: plants / dams / nuclear -> nearest city, city MST: straight spans with pylon positions every ~ P.pylonStep metres
  if (P.noPlines) { yield; return; }
  const grid = [...big, ...towns.filter((_, i) => i % 3 === 0)], src = [...(sites.power || []), ...(sites.nuclear || []), ...(sites.dam || []), ...(sites.windfarm || []), ...(sites.solar || [])];
  const span = (A, B) => { const dx = B.x - A.x, dz = B.z - A.z, L = Math.hypot(dx, dz), m = Math.max(1, Math.round(L / (P.pylonStep || 17))), pts = []; for (let i = 0; i <= m; i++) { const t = i / m, x = A.x + dx * t, z = A.z + dz * t; if (w.rawHeight(x, z) > 0.6) pts.push({ x, z, yaw: Math.atan2(dx, dz) }); } if (pts.length > 1) w.plines.push({ pts, a: A, b: B }); };
  for (const s of src) { const t = near(s, grid, 1, 600)[0]; if (t) span(s, t); } yield;
  const gl = big.slice(); for (let i = 0; i < gl.length; i++) { const t = near(gl[i], gl, 2, 520); for (const B of t) if (!edges.has('pl' + key(gl[i], B))) { edges.add('pl' + key(gl[i], B)); span(gl[i], B); } }
  yield;
}

/** point on a polyline network (road / rail list), weighted by length; `pts` = the (possibly reversed) polyline for the path drift */
export function networkPoint(list, total, rng, out, minCls = 0) {
  if (!list.length) return null; let t = rng.next() * total, r = list[0]; for (const q of list) { if ((t -= q.len) <= 0) { r = q; break; } }
  const i = Math.min(r.pts.length - 1, Math.floor(rng.next() * r.pts.length)), p = r.pts[i]; out.x = p.x; out.z = p.z; out.cls = r.cls;
  if (!r.rev) r.rev = r.pts.slice().reverse(); out.pts = rng.next() < 0.5 ? r.pts : r.rev; out.road = r; return out;
}

/**
 * Best-candidate site placement. pick(type, count, o): o = { tries, ok(x,z)->bool, score(x,z)->number, md (min distance to the same type), mdAll (to any site, plus the other site's r*0.4), a0, a1 (angle window), rad0, rad1 (fraction of the local coast radius), cap (spread bonus cap, m), mk(x,z)->extra props }
 * returns the sites added. Candidates are area-uniform in the disc; the winner maximises score + a spread bonus (distance to the nearest site of the same type, capped).
 */
export function picker(w, S) {
  const { rng, tooClose, addSite, all } = S;
  return function* (type, count, o = {}) {   // generator (yield* pick(...)): yields after every placement (and every 32 tries) so one site type never blocks for tens of ms
    const out = [];
    for (let g = 0; g < count; g++) {
      let best = null, bs = -1e9;
      for (let t = 0; t < (o.tries || 90); t++) {
        if ((t & 31) === 31) yield;
        const a = o.a0 === undefined ? rng.range(0, TAU) : rng.range(o.a0, o.a1), q = Math.sqrt(rng.range((o.rad0 ?? 0.06) ** 2, (o.rad1 ?? 0.94) ** 2)) * w.coastR(a), x = Math.cos(a) * q, z = Math.sin(a) * q;
        if (!o.ok(x, z) || tooClose(x, z, o.md ?? 30, type) || tooClose(x, z, o.mdAll ?? 12)) continue;
        let nd = 1e9; for (const s of all) if (s.type === type) nd = Math.min(nd, Math.hypot(s.x - x, s.z - z)); const sc = (o.score ? o.score(x, z) : 0) + Math.min(nd, o.cap ?? 200) * (o.spread ?? 0.02) + rng.next() * (o.jit ?? 0.3);
        if (sc > bs) { bs = sc; best = { x, z }; }
      }
      if (best) out.push(addSite(type, best.x, best.z, { yaw: rng.range(0, TAU), ...(o.mk ? o.mk(best.x, best.z) : null) }));
      yield;
    }
    return out;
  };
}

/** radius of lake `l` in direction th (the same shape function the valley carver used) */
export function lakeR(w, l, th) { return l.r * (1 + 0.28 * w.noise.fbm(Math.cos(th) * 1.4 + l.shape, Math.sin(th) * 1.4 - l.shape, 2)); }
