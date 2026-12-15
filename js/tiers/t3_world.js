// T3 PLANET - world data (part 1/4): the map layout, height field, climate / biomes, carve() (city sites), spawn islets, the day/night terminator and the spherical-cap helper.
//   t3_world.js  this file: pure data + maths, runs in node too (tools/supply_check.js)      t3_paint.js   canvas painters (macro map, city lights, night veil, cloud tile)
//   t3_sky.js    PlanetWorld (TierWorld subclass): curved ocean, cloud decks, night veil, atmosphere     t3_models.js kinds + drift types     t3_planet.js the tierDef
//
// Idea: the hero walks on a flat 740 m window of an Earth-like planet seen from orbit. The window is a WORLD MAP: four real-looking continents (a wide northern one, a tall central one, a long
// north-south one on the far side with a pinched isthmus, a southern island continent; every seed jitters, warps and may mirror the template) with rainforest / desert / temperate / boreal belts
// by "latitude" = z, island chains hugging the coasts, polar ice rims at +-z and 12 start islets, each one standing just off a coast (or alone in the ocean where the sea is open).
// Latitude = |z| / E. Everything is derived from the tier seed.
import { RNG, clamp, lerp, smoothstep, TAU } from '../util.js';

export const E3 = 370, RING = 244, SPAWN_N = 12;
/** the spherical cap of the planet: flat for r < Rf (the playable map), then y = -(r - Rf)^2 / (2 Rp); static geometry bakes this in (no shader involved) */
export const CAP = { Rf: 330, Rp: 2300 };
export const capY = (r) => { const u = r - CAP.Rf; if (u <= 0) return 0; if (u < CAP.Rp) return -(u * u) / (2 * CAP.Rp); return -CAP.Rp * 0.5 - (u - CAP.Rp); };

const lay = (w) => w._pl || (w._pl = layout(w));
export const layoutOf = lay;

// ---- CONTINENTS ---- the continent template of the world map (metres for E = 370; z < 0 north). Each continent is a chain of tapered capsules through [x, z, r] control points: the signed distance of
// the chain, warped and roughened with noise (contF), gives real coastlines (bays, peninsulas, capes) instead of blobs.
const TEMPLATE = [
  { k: 'north', big: true, d: [[-70, -170, 52], [-12, -152, 62], [58, -142, 68], [128, -150, 64], [198, -130, 56], [248, -96, 42], [264, -54, 28], [152, -78, 34], [160, -42, 22]] },
  { k: 'central', d: [[-12, -54, 50], [0, -4, 56], [14, 48, 50], [28, 96, 36], [34, 136, 22]] },
  { k: 'long', d: [[-262, -150, 40], [-240, -100, 48], [-206, -62, 40], [-192, -24, 17], [-186, 4, 16], [-172, 44, 40], [-160, 98, 50], [-176, 150, 38], [-186, 192, 22]] },
  { k: 'south', d: [[206, 118, 46], [236, 104, 32], [172, 130, 30]] },
];
const segF = (s, x, z) => { const dx = s[3] - s[0], dz = s[4] - s[1], l2 = dx * dx + dz * dz || 1; let t = ((x - s[0]) * dx + (z - s[1]) * dz) / l2; t = t < 0 ? 0 : t > 1 ? 1 : t; return s[2] + (s[5] - s[2]) * t - Math.hypot(x - (s[0] + dx * t), z - (s[1] + dz * t)); };
/** continent field in metres (> 0 land): the union of the template continents (no islands, no islets, no ice). Needs w.noise. */
export function contF(w, x, z) {
  const L = lay(w), nz = w.noise, wx = x + 36 * nz.fbm(x * 0.0075 + 11, z * 0.0075 - 4, 2), wz = z + 36 * nz.fbm(x * 0.0075 - 9, z * 0.0075 + 13, 2); let best = -1e3;
  for (const c of L.conts) {
    if (c.Rb - Math.hypot(wx - c.cx, wz - c.cz) + 40 < best) continue;   // bounding circle: the wobble below is < 40 m
    let f = -1e3; for (const s of c.segs) { const v = segF(s, wx, wz); if (v > f) f = v; }
    f += 20 * nz.fbm(x * 0.016 + c.s, z * 0.016 - c.s, 3) + 6 * nz.fbm(x * 0.07 - c.s, z * 0.07 + c.s, 2); if (f > best) best = f;
  }
  return best;
}

function layout(w) {
  const r = new RNG((w.seed0 * 977 + 31) >>> 0), E = w.E, K = E / 370, mx = r.next() < 0.5 ? -1 : 1, mz = r.next() < 0.5 ? -1 : 1, conts = [], spawns = [];
  for (const T of TEMPLATE) {
    const ox = r.range(-16, 16), oz = r.range(-14, 14), sz = r.range(0.92, 1.1);
    const pts = T.d.map(([x, z, rad]) => [(x + ox + r.range(-12, 12)) * mx * K, (z + oz + r.range(-10, 10)) * mz * K, rad * 0.8 * sz * r.range(0.88, 1.12) * K]), segs = [];
    for (let i = 0; i + 1 < pts.length; i++) segs.push([pts[i][0], pts[i][1], pts[i][2], pts[i + 1][0], pts[i + 1][1], pts[i + 1][2]]);
    let cx = 0, cz = 0; for (const p of pts) { cx += p[0]; cz += p[1]; } cx /= pts.length; cz /= pts.length; let Rb = 0; for (const p of pts) Rb = Math.max(Rb, Math.hypot(p[0] - cx, p[1] - cz) + p[2]);
    conts.push({ k: T.k, big: !!T.big, pts, segs, cx, cz, Rb, s: r.range(0, 90), x: cx, z: cz, r: Rb });
  }
  // the sun sits over the biggest continent's side: its coast faces the light, the far side of the map falls into the night (see nightK)
  const c0 = conts[0], sunAz = Math.atan2(c0.z * 0.4 + 0.1, c0.x * 0.4 + 0.1) + r.range(-0.7, 0.7), L = { conts, spawns, cities: [], sunAz };
  if (w.noise) {   // (layoutOf() of a bare {seed0, E} only needs sunAz)
    w._pl = L;
    // 12 start islets, one per 30-degree slot (1..4 monsters are spread evenly over the slots): on the slot's ray, the sea ~60 m off the first coast near the map's middle ring; open sea = a lone islet
    for (let k = 0; k < SPAWN_N; k++) {
      const a = (k * TAU) / SPAWN_N, ca = Math.cos(a), sa = Math.sin(a), rMin = 0.45 * E, rMax = Math.min(0.74 * E, (0.66 * E) / Math.max(0.2, Math.abs(sa))), cand = [];
      for (let rr = rMin; rr <= rMax; rr += 3) { const f = contF(w, ca * rr, sa * rr); if (f < -42 && f > -78) cand.push(rr); }
      let rr = cand.length ? cand[Math.floor(r.next() * cand.length)] : rMin + (rMax - rMin) * r.range(0.15, 0.85);   // a random sea spot ~60 m off a coast on this ray; an open-ocean ray gets a lone islet
      for (let g = 0; g < 8 && rr + 12 <= rMax; g++) { let ok = true; for (const q of spawns) if (Math.hypot(ca * rr - q.x, sa * rr - q.z) < 105) { ok = false; break; } if (ok) break; rr += 12; }
      const x = ca * rr, z = sa * rr, blobs = [{ x, z, r: r.range(33, 38) }], nb = 2 + ((r.next() * 2) | 0);
      for (let q = 0; q < nb; q++) { const t = r.range(0, TAU), d = r.range(30, 46); blobs.push({ x: x + Math.cos(t) * d, z: z + Math.sin(t) * d, r: r.range(9, 19) }); }
      spawns.push({ x, z, ang: a, blobs });
    }
  }
  return L;
}

// ------------------------------------------------------------------------------------------------------------------------------------------------
// land field f (metres inside the coast, > 0 land) and heights
// ------------------------------------------------------------------------------------------------------------------------------------------------
let _fi = 0;   // scratch: ice field of the last landF call (> 0 = polar ice sheet is the surface there)
/** signed distance-ish field in metres: > 0 land. Continents (noisy discs) | island chains hugging the coasts + a few free islands | polar ice rims | the 12 spawn islets; sinks to deep ocean at the map rim */
export function landF(w, x, z) {
  const L = lay(w), nz = w.noise, fc = contF(w, x, z);
  let f = fc;
  const a = nz.fbm(x * 0.017 + 71, z * 0.017 - 33, 3), halo = Math.exp(-(fc * fc) / 4200), isl = 46 * (a + 0.3 * halo - 0.4); if (isl > f) f = isl > 0 ? isl : f > -40 ? f : Math.max(f, isl * 4);   // island chains: bumps hugging the coasts and a few free ones; their outskirts fall away steeply (no shallow shelf floor)
  for (const s of L.spawns) {
    const dx0 = x - s.x, dz0 = z - s.z; if (dx0 > 100 || dx0 < -100 || dz0 > 100 || dz0 < -100) continue;
    const wob = clamp(1.1 * nz.fbm(x * 0.03 + s.x * 0.1, z * 0.03 + s.z * 0.1, 3), -0.22, 0.45);
    for (const b of s.blobs) { const v = b.r * (1 + wob) - Math.hypot(x - b.x, z - b.z); if (v > f) f = v; }
  }
  const ice = Math.abs(z) - (0.77 * w.E + 34 * nz.fbm(x * 0.017 + 9, z * 0.017, 3)); _fi = ice > f && ice > 0 ? ice : 0; if (ice > f) f = ice;
  return f - 140 * smoothstep(0.9 * w.E, 0.99 * w.E, Math.hypot(x, z));
}
/** the height field (local metres): flat low continents with ridged mountain belts, shelves that fall away to -70 m, ice sheets just above sea level, flattened spawn plateaus */
export function heightFn(x, z, w) {
  const f = landF(w, x, z), ice = _fi, nz = w.noise; let h;
  if (f > 0) {
    if (ice > 0) h = 0.55 + 0.7 * smoothstep(0, 14, ice) + 0.4 * nz.fbm(x * 0.03, z * 0.03, 2);
    else {
      h = 0.45 + 2.7 * smoothstep(0, 14, f) + 1.5 * (0.5 + 0.5 * nz.fbm(x * 0.03 + 5, z * 0.03 - 4, 2)) * smoothstep(6, 40, f);
      if (f > 18) { const rid = 1 - Math.abs(nz.fbm(x * 0.010 + 5, z * 0.010 + 8, 4)) * 2.3, m = smoothstep(0.42, 0.8, rid) * smoothstep(18, 52, f) * (0.55 + 0.45 * (0.5 + 0.5 * nz.n2(x * 0.02, z * 0.02))); h += 22 * m; }
    }
  } else { const s = -f; h = -Math.min(70, 0.4 + 0.5 * s + 0.012 * s * s); }   // steep shelves: foam / pale shallows stay a thin coastal line, most of the sea reads as deep blue from orbit
  const L = lay(w); for (const s of L.spawns) { const dx = x - s.x, dz = z - s.z; if (dx > 44 || dx < -44 || dz > 44 || dz < -44) continue; const t = smoothstep(40, 20, Math.hypot(dx, dz)); if (t > 0) h += (3.2 - h) * t; }
  return h;
}

// ------------------------------------------------------------------------------------------------------------------------------------------------
// climate: a Whittaker diagram over (temperature, wetness); latitude = |z| / E
// ------------------------------------------------------------------------------------------------------------------------------------------------
export const PAL = {
  sand: [228, 210, 162], snow: [246, 249, 253], ice: [226, 239, 250], rock: [126, 116, 106], shelf: [66, 182, 200], deep: [10, 52, 112],
};
// rows = temperature (cold, mild, hot), columns = wetness (dry, mid, wet)
const WH = [
  [[168, 170, 152], [140, 152, 136], [48, 88, 64]],      // cold: barren tundra, tundra, boreal forest
  [[176, 168, 112], [104, 156, 74], [48, 108, 56]],      // mild: steppe, grassland, temperate forest
  [[216, 180, 116], [168, 160, 84], [16, 88, 42]],       // hot: desert, savanna, rainforest
];
let _T = 0, _W = 0;   // scratch outputs of climate()
export function climate(w, x, z, h) {
  const nz = w.noise, lat = Math.min(1.4, Math.abs(z) / (0.81 * w.E));   // tropics at z ~ 0..80 m, temperate ~ 100..150 m, boreal / tundra beyond ~170 m, ice from ~270 m (the polar caps themselves come from the height field)
  _T = 1 - Math.pow(lat, 0.75) - 0.014 * Math.max(0, h - 3) + 0.16 * nz.fbm(x * 0.006 + 2, z * 0.006 + 8, 2);
  _W = clamp(0.5 + 1.5 * nz.fbm(x * 0.008 + 3, z * 0.008 - 5, 3) + 0.14 * Math.cos(lat * Math.PI * 2), 0, 1);
  // the start islets are always mild grassland (whatever the latitude): green to start on, and the view from the start does not depend on the seed's climate
  const rr = Math.hypot(x, z); if (rr > 150 && rr < 320) for (const s of lay(w).spawns) { const d = Math.hypot(x - s.x, z - s.z); if (d < 56) { const k = smoothstep(56, 30, d); _T += (0.45 - _T) * k; _W += (0.5 - _W) * k; } }
}
/** temperature / wetness (0..1) at a point: the Whittaker axes the painter and the placers share */
export function climT(w, x, z, h) { climate(w, x, z, h); return _T; }
export function climW(w, x, z, h) { climate(w, x, z, h); return _W; }
/** biome class for placers (rejection sampling): 0 sea, 1 ice, 2 boreal/tundra, 3 grass/steppe, 4 temperate forest, 5 desert, 6 rainforest, 7 mountain, 8 savanna */
export function biomeAt(w, x, z) {
  const h = w.heightAt(x, z); if (h < 0.3) return 0; if (Math.abs(z) > 0.74 * w.E && h < 2.5) return 1;
  if (h > 11) return 7; climate(w, x, z, h); if (_T < 0.05) return 1;
  const row = _T < 0.34 ? 0 : _T < 0.6 ? 1 : 2, col = _W < 0.36 ? 0 : _W < (row === 1 ? 0.52 : 0.62) ? 1 : 2;
  return row === 0 ? 2 : row === 1 ? (col === 2 ? 4 : 3) : col === 0 ? 5 : col === 1 ? 8 : 6;
}
/** forest-ness 0..1 (painter and placers agree on where trees are) */
export function forestAt(w, x, z) { const h = w.heightAt(x, z); if (h < 0.6 || h > 12) return 0; climate(w, x, z, h); if (_T < 0.2) return 0; return clamp((_W - 0.5) * 3.2, 0, 1) * smoothstep(0.2, 0.4, _T); }
/** sRGB bytes of the ground colour at (x,z) with height h and shade (hill-shading factor) into out[0..2] */
export function groundRGB(w, x, z, h, shade, out) {
  const nz = w.noise;
  if (h < 0.3) {   // under water (seen through the shallows): shelf turquoise -> deep blue
    const t = smoothstep(0.4, 15, -h); out[0] = PAL.shelf[0] + (PAL.deep[0] - PAL.shelf[0]) * t; out[1] = PAL.shelf[1] + (PAL.deep[1] - PAL.shelf[1]) * t; out[2] = PAL.shelf[2] + (PAL.deep[2] - PAL.shelf[2]) * t; return;
  }
  let r, g, b; const v = 0.92 + 0.16 * nz.n2(x * 0.12, z * 0.12);
  if (Math.abs(z) > 0.74 * w.E && h < 2.6) {   // polar sea ice: white plates with blue cracks
    const cr = Math.abs(nz.n2(x * 0.05 + 3, z * 0.05)); const k = smoothstep(0.03, 0.0, cr) * 0.6; r = PAL.ice[0] + (150 - PAL.ice[0]) * k; g = PAL.ice[1] + (196 - PAL.ice[1]) * k; b = PAL.ice[2] + (232 - PAL.ice[2]) * k; r *= v; g *= v; b *= v;
  } else {
    climate(w, x, z, h); const ti = clamp((_T - 0.15) / 0.3, 0, 1.999), wi = clamp((_W - 0.15) / 0.35, 0, 1.999), i0 = ti | 0, j0 = wi | 0, tf = ti - i0, wf = wi - j0;
    const a00 = WH[i0][j0], a01 = WH[i0][Math.min(2, j0 + 1)], a10 = WH[Math.min(2, i0 + 1)][j0], a11 = WH[Math.min(2, i0 + 1)][Math.min(2, j0 + 1)];
    r = (a00[0] * (1 - wf) + a01[0] * wf) * (1 - tf) + (a10[0] * (1 - wf) + a11[0] * wf) * tf; g = (a00[1] * (1 - wf) + a01[1] * wf) * (1 - tf) + (a10[1] * (1 - wf) + a11[1] * wf) * tf; b = (a00[2] * (1 - wf) + a01[2] * wf) * (1 - tf) + (a10[2] * (1 - wf) + a11[2] * wf) * tf;
    r *= v; g *= v; b *= v;
    const ck = smoothstep(0.1, 0.0, _T); if (ck > 0) { r += (PAL.snow[0] - r) * ck; g += (PAL.snow[1] - g) * ck; b += (PAL.snow[2] - b) * ck; }   // permanent ice at the poles
    const rk = smoothstep(7, 15, h + 4 * nz.n2(x * 0.08, z * 0.08)); if (rk > 0) { r += (PAL.rock[0] - r) * rk; g += (PAL.rock[1] - g) * rk; b += (PAL.rock[2] - b) * rk; }   // bare rock on the mountains
    const sk = smoothstep(19, 26, h + 4 * nz.n2(x * 0.1 + 7, z * 0.1)); if (sk > 0) { r += (PAL.snow[0] - r) * sk; g += (PAL.snow[1] - g) * sk; b += (PAL.snow[2] - b) * sk; }   // snow caps
    const sd = smoothstep(1.7, 0.5, h) * (h > 0.3 ? 1 : 0); if (sd > 0) { r += (PAL.sand[0] - r) * sd * 0.85; g += (PAL.sand[1] - g) * sd * 0.85; b += (PAL.sand[2] - b) * sd * 0.85; }   // beaches
  }
  out[0] = r * shade; out[1] = g * shade; out[2] = b * shade;
}

// ------------------------------------------------------------------------------------------------------------------------------------------------
// the terminator: day side faces the sun azimuth; k = 0 full day .. 1 deep night (smooth), u0 = where the line crosses (units of E along the sun axis)
// ------------------------------------------------------------------------------------------------------------------------------------------------
const TERM = { day: { u0: -0.5, tw: 0.3 }, sunset: { u0: 0.12, tw: 0.4 }, night: { u0: 9, tw: 0.3 } };
export function terminator(w) {
  if (w._term) return w._term; const t = TERM[w.moodKey] || TERM.day, az = w.sunDir ? Math.atan2(w.sunDir.z, w.sunDir.x) : lay(w).sunAz;
  return (w._term = { sx: Math.cos(az), sz: Math.sin(az), u0: t.u0, tw: t.tw, E: w.E });
}
/** night factor at (x,z): 0 day .. 1 night */
export function nightK(T, x, z) { const u = (x * T.sx + z * T.sz) / T.E; return smoothstep(T.u0 + T.tw, T.u0 - T.tw, u); }

// ------------------------------------------------------------------------------------------------------------------------------------------------
// carve (generator after the height grid exists): urban sites. Stored in world._pl.cities (x, z, r, pop) for the painter (lights, footprints) and the placers.
// ------------------------------------------------------------------------------------------------------------------------------------------------
export function* carveT3(w) {
  const L = lay(w), r = new RNG((w.seed0 * 613 + 5) >>> 0), cities = (L.cities = []), E = w.E; let guard = 0;
  const want = 15 + (L.conts.length > 3 ? 4 : 0);
  while (cities.length < want && guard++ < 4000) {
    let tot = 0; for (const q of L.conts) tot += q.Rb * q.Rb; let pk = r.next() * tot, c = L.conts[0]; for (const q of L.conts) { pk -= q.Rb * q.Rb; if (pk <= 0) { c = q; break; } }
    const sg = c.segs[Math.floor(r.next() * c.segs.length)], t = r.next(), rad = sg[2] + (sg[5] - sg[2]) * t, a = r.range(0, TAU), d = rad * Math.sqrt(r.next()) * 0.9, x = sg[0] + (sg[3] - sg[0]) * t + Math.cos(a) * d, z = sg[1] + (sg[4] - sg[1]) * t + Math.sin(a) * d;   // ---- CONTINENTS ---- a point inside a random capsule of a random continent (weighted by size)
    if (Math.hypot(x, z) > 0.88 * E) continue; const h = w.heightAt(x, z); if (h < 0.9 || h > 6 || w.slopeAt(x, z) > 0.12 || Math.abs(z) > 0.7 * E) continue;
    climate(w, x, z, h); if (_T < 0.22) continue;
    let ok = true; for (const q of cities) if (Math.hypot(q.x - x, q.z - z) < 24) { ok = false; break; } if (!ok) continue;
    const coast = w.heightAt(x + 14, z) < 0.3 || w.heightAt(x - 14, z) < 0.3 || w.heightAt(x, z + 14) < 0.3 || w.heightAt(x, z - 14) < 0.3;
    if (!coast && r.next() < 0.45) continue;   // most cities are ports
    cities.push({ x, z, r: r.range(3.5, 9), pop: r.range(0.4, 1), port: coast });
    if ((guard & 31) === 0) yield;
  }
  yield;
}

/** n start points (evenly spaced from the snapped angle a0; 1..4 monsters are all multiples of 30 degrees): the 12 islet spawns of the layout, dry plateaus by construction */
export function t3Spawns(w, n, a0 = 0.4) {
  const L = lay(w), base = Math.round(a0 / (TAU / SPAWN_N)), out = [];
  for (let i = 0; i < n; i++) { const k = (((base + Math.round((i * SPAWN_N) / n)) % SPAWN_N) + SPAWN_N) % SPAWN_N, s = L.spawns[k]; out.push({ x: s.x, z: s.z, yaw: Math.atan2(-s.x, -s.z), ang: s.ang }); }
  return out;
}
/** road network: every city is linked to its two nearest neighbours when the straight segment is dry land (cached; [{a, b}] with city objects) */
export function roadsOf(w) {
  const L = lay(w); if (L.roads) return L.roads; const C = L.cities, out = (L.roads = []), seen = new Set();
  for (let i = 0; i < C.length; i++) {
    const order = []; for (let j = 0; j < C.length; j++) if (j !== i) order.push([Math.hypot(C[i].x - C[j].x, C[i].z - C[j].z), j]); order.sort((p, q) => p[0] - q[0]);
    for (let n = 0; n < 2 && n < order.length; n++) {
      const d = order[n][0], j = order[n][1], key = i < j ? i * 64 + j : j * 64 + i; if (d > 110 || seen.has(key)) continue; seen.add(key); const a = C[i], b = C[j]; let ok = true;
      for (let q = 1; q < 12; q++) { const t = q / 12; if (w.heightAt(a.x + (b.x - a.x) * t, a.z + (b.z - a.z) * t) < 0.5) { ok = false; break; } }
      if (ok) out.push({ a, b });
    }
  }
  return out;
}

/** world params of the tier (def.world) */
export const T3_WORLD = {
  mode: 'terrain', sea: true, E: E3, landR: 265, heightFn, carve: carveT3, detScale: 0.95, detK: 1.15, bright: 0.9, waveScale: 0.03, spawnInland: 24,
  palette: { deep: 0x0a3470, shallow: 0x42b6c8, sand: 0xe4d2a2, low: 0x4a8a44, mid: 0x6aa04a, high: 0x3a6a38, rock: 0x7e7468, snow: 0xf6f9fd, snowH: 20, rockSlope: 0.5 },
};
