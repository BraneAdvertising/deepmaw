// T2 CONTINENT - the world, part 2/5: terrain (mountain RANGES along seeded spines), CLIMATE BANDS (temperature = latitude axis + altitude, moisture = noise + distance from the sea), the countries
// (Voronoi patchwork), the map rules (land use, settlement sites) handed to the shared generator t12_map.js, and the helpers the placers use.
//
//   def.world.carve = carveT2 (runs in node as well: tools/supply_check.js): fills w.map (zone, T, M, forest), sites, rivers, lakes, roads, rails, bridges, lanes, airways, countries.
//   zone classes (map.use): see Z. The painter (t2_paint.js) blends colours from the continuous fields map.T / map.M, the placers read the class.
import { RNG, clamp, lerp, smoothstep, TAU } from './kit.js';
import { buildMap, sampleGrid, networkPoint, picker } from './t12_map.js';

export { networkPoint };
export const Z = { SEA: 0, TUNDRA: 1, TAIGA: 2, FARM: 3, FOREST: 4, STEPPE: 5, DESERT: 6, SAVANNA: 7, JUNGLE: 8, ROCK: 9, SNOW: 10, BEACH: 11 };

export const T2_WORLD = {
  mode: 'terrain', sea: true, E: 860, landR: 560, coastWob: 0.34, detScale: 0.45, detK: 1.7, bright: 0.9, waveScale: 0.22, grain: 0.8,
  terrain: {
    plain: 4, hill: 15, hillScale: 0.0034, mount: 74, mountScale: 0.0032,
    mountMask: (x, z, w) => rangeMask(w, x, z),
  },
  palette: { deep: 0x1c4a70, shallow: 0x6aa6a8, sand: 0xd2bd86, low: 0x8a9a4a, mid: 0xa0a45a, high: 0x5a6a3a, rock: 0x84705c, snow: 0xf4f6f8, snowH: 70, rockSlope: 0.42 },
};

// settlement radii in local metres (painted footprint = placement spread of the small kinds around the site)
export const SITE_R = { metro: 22, city: 11, town: 6, village: 3, harbour: 8, airport: 10, nuclear: 7, dam: 9, windfarm: 8, solar: 7, oil: 6, megabridge: 14, spaceport: 14, pyramids: 8, volcano: 14, glacier: 12, silo: 8, navalbase: 8, milbase: 11 };
export const SITE_TYPES = Object.keys(SITE_R);
export const PLAN = { metro: 7, city: 12, town: 24, village: 44, harbour: 5, airport: 4, nuclear: 3, dam: 2, windfarm: 9, solar: 3, oil: 3, megabridge: 2, spaceport: 1, pyramids: 1, volcano: 3, glacier: 3, silo: 3, navalbase: 3, milbase: 2 };
const NCOUNTRY = 7;

// ------------------------------------------------------------------ ranges
function rangeList(w) {
  if (w._ranges) return w._ranges; const r = new RNG(((w.seed0 || 1) * 131 + 7) >>> 0), out = [];
  for (let i = 0; i < 3; i++) {
    const a = r.range(0, TAU), d = r.range(0.1, 0.5) * w.R0, cx = Math.cos(a) * d, cz = Math.sin(a) * d, dir = r.range(0, TAU), L = r.range(0.8, 1.25) * w.R0, bend = r.range(-0.22, 0.22) * L, ph = r.range(0, TAU), pts = [];
    for (let k = 0; k <= 12; k++) { const t = k / 12 - 0.5, off = bend * Math.sin((t + 0.5) * 3.0 + ph) * 0.5; pts.push([cx + Math.cos(dir) * t * L - Math.sin(dir) * off, cz + Math.sin(dir) * t * L + Math.cos(dir) * off]); }
    out.push({ pts, wid: r.range(48, 80) });
  }
  return (w._ranges = out);
}
function rangeMask(w, x, z) {
  let best = 0;
  for (const rg of rangeList(w)) {
    let d = 1e9; const p = rg.pts; for (let k = 0; k + 1 < p.length; k++) { const ax = p[k][0], az = p[k][1], bx = p[k + 1][0] - ax, bz = p[k + 1][1] - az, t = clamp(((x - ax) * bx + (z - az) * bz) / (bx * bx + bz * bz || 1), 0, 1), dx = x - ax - bx * t, dz = z - az - bz * t, q = dx * dx + dz * dz; if (q < d) d = q; }
    const m = 1 - smoothstep(rg.wid * 0.3, rg.wid * 1.25, Math.sqrt(d)); if (m > best) best = m;
  }
  return best * (0.55 + 0.45 * smoothstep(-0.2, 0.3, w.noise.fbm(x * 0.006 + 3, z * 0.006 - 9, 2)));
}

// ------------------------------------------------------------------ countries (Voronoi tiles with wobbly borders)
export function makeCountries(w) {
  const r = new RNG(((w.seed0 || 1) * 71 + 11) >>> 0), pts = []; let tries = 0;
  while (pts.length < NCOUNTRY && tries++ < 400) { const a = r.range(0, TAU), q = Math.sqrt(r.range(0.02, 0.8)) * w.R0, x = Math.cos(a) * q, z = Math.sin(a) * q; if (pts.every((p) => Math.hypot(p.x - x, p.z - z) > w.R0 * 0.42)) pts.push({ x, z, id: pts.length }); }
  while (pts.length < 3) pts.push({ x: r.range(-200, 200), z: r.range(-200, 200), id: pts.length });
  return pts;
}
/** id of the country at (x,z): nearest seed after a noise warp (borders wobble) */
export function countryAt(w, x, z) {
  const C = w.countries; if (!C) return 0; const n = w.noise, wx = x + 60 * n.fbm(x * 0.006 + 5, z * 0.006, 2), wz = z + 60 * n.fbm(x * 0.006, z * 0.006 + 9, 2); let bi = 0, bd = 1e18;
  for (let i = 0; i < C.length; i++) { const d = (C[i].x - wx) ** 2 + (C[i].z - wz) ** 2; if (d < bd) { bd = d; bi = i; } } return bi;
}

// ------------------------------------------------------------------ climate / land use
/** climate class at a map cell (shared by the land use and by the placers' rejection tests) */
export function zoneOf(map, x, z) { const m = map, i = clamp(Math.round((x + m.E) / m.C), 0, m.n - 1), j = clamp(Math.round((z + m.E) / m.C), 0, m.n - 1); return m.use[j * m.n + i]; }
export const forestAt = (w, x, z) => { const m = w.map; if (!m) return 0; const g = sampleGrid(m, m.forest, x, z); return g < 0.02 ? 0 : clamp(g + (g < 0.97 ? 0.14 * w.noise.n2(x * 0.06, z * 0.06) : 0), 0, 1); };
/** continuous fields: temperature 0 (pole) .. 1 (equator band), moisture 0..1 */
export const tempAt = (w, x, z) => sampleGrid(w.map, w.map.T, x, z);
export const wetAt = (w, x, z) => sampleGrid(w.map, w.map.M, x, z);

function* landuse(w, map) {   // generator: yields every 12 rows (the whole field used to be one 30-50 ms slice)
  const { n, C, E, H, slope, use, forest, land, dW } = map, nz = w.noise, T = (map.T = new Float32Array(n * n)), M = (map.M = new Float32Array(n * n)), c2 = Math.cos(w.ph2), s2 = Math.sin(w.ph2), R0 = w.R0;
  for (let j = 0; j < n; j++) for (let i = 0, y0 = (j % 12 === 11 ? yield : 0); i < n; i++) {
    const c = j * n + i, x = -E + i * C, z = -E + j * C, h = H[c], inl = w.inlandDist(x, z), t = (x * c2 + z * s2) / (R0 * 0.92);
    T[c] = clamp(0.5 + 0.5 * t + 0.11 * nz.fbm(x * 0.0035 + 7, z * 0.0035 - 3, 3) - 0.0032 * Math.max(0, h), -0.2, 1.2);
    M[c] = clamp(0.6 + 0.7 * nz.fbm(x * 0.003 + 11, z * 0.003 - 17, 3) - 0.3 * smoothstep(60, 380, inl) + (dW[c] < 2 ? 0.2 : 0), 0, 1);
  }
  for (let j = 0; j < n; j++) for (let i = 0, y0 = (j % 12 === 11 ? yield : 0); i < n; i++) {
    const c = j * n + i; if (!land[c]) { use[c] = Z.SEA; continue; }
    const x = -E + i * C, z = -E + j * C, h = H[c], sl = slope[c], Tt = T[c], Mm = M[c], f = nz.fbm(x * 0.0075 + 100, z * 0.0075 - 50, 3); let u, fo = 0;
    if (h < 1.3) u = Z.BEACH; else if (h > 56) u = Z.SNOW; else if (h > 38 || sl > 0.62) u = Z.ROCK;
    else if (Tt < 0.08) u = Z.SNOW; else if (Tt < 0.17) { u = Z.TUNDRA; fo = 0.05 * (f > 0.1 ? 1 : 0); }
    else if (Tt < 0.31) { u = Z.TAIGA; fo = clamp(0.62 + 0.9 * f, 0, 1); }
    else if (Tt < 0.57) { if (Mm < 0.25) u = Z.STEPPE; else if (f > 0.07) { u = Z.FOREST; fo = clamp(0.42 + 1.2 * f, 0, 1); } else u = Z.FARM; }
    else if (Mm < 0.44) u = Z.DESERT; else if (Mm < 0.62) { u = Z.SAVANNA; fo = 0.04; } else { u = Z.JUNGLE; fo = 0.95; }
    if (dW[c] < 2 && (u === Z.FARM || u === Z.STEPPE || u === Z.SAVANNA || u === Z.TAIGA)) fo = Math.max(fo, 0.45 * smoothstep(-0.1, 0.2, f + 0.12));   // riverside woods
    use[c] = u; forest[c] = fo;
  }
}

// ------------------------------------------------------------------ site rules
function* siteRules(w, S) {   // generator: one yield per picked site type (the whole thing used to be one 230 ms slice)
  const { rng, rivers, lakes, clear, tooClose, addSite, sites, nearRiver, all, map, plateau } = S, pick = picker(w, S), H = (x, z) => w.heightAt(x, z), inland = (x, z) => w.inlandDist(x, z), Zn = (x, z) => zoneOf(map, x, z);
  const habit = (x, z) => { const q = Zn(x, z); return q === Z.FARM || q === Z.FOREST || q === Z.STEPPE || q === Z.SAVANNA || q === Z.JUNGLE || q === Z.TAIGA; };
  const flat = (x, z, hMax, sl, inl = 24) => { const h = H(x, z); return h > 1.0 && h < hMax && w.slopeAt(x, z) < sl && inland(x, z) > inl && !lakes.some((l) => Math.hypot(l.x - x, l.z - z) < l.r + 16); };
  const level = (x, z, r, v) => { let m = 0; for (let k = 0; k < 8; k++) m = Math.max(m, Math.abs(H(x + Math.cos(k * 0.785) * r, z + Math.sin(k * 0.785) * r) - H(x, z))); return m < v; };
  const dry = (x, z, r) => !nearRiver(x, z, r);
  const dRiver = (x, z) => { let d = 1e9; for (const r of rivers) for (let i = 0; i < r.pts.length; i += 3) d = Math.min(d, Math.hypot(r.pts[i].x - x, r.pts[i].z - z) - r.pts[i].r); return d; };
  // metropolises: flat, near a river / the coast, spread over the continent
  yield* pick('metro', PLAN.metro, { tries: 300, ok: (x, z) => flat(x, z, 8, 0.08, 18) && habit(x, z) && clear(x, z, 26) && dry(x, z, 34), md: 170, mdAll: 50, cap: 320, spread: 0.02, score: (x, z) => (dRiver(x, z) < 120 ? 1.1 : 0) + (inland(x, z) < 160 ? 0.9 : 0) }); yield;
  yield* pick('city', PLAN.city, { tries: 200, ok: (x, z) => flat(x, z, 10, 0.11, 18) && habit(x, z) && clear(x, z, 14) && dry(x, z, 22), md: 85, mdAll: 34, cap: 220, spread: 0.025, score: (x, z) => (dRiver(x, z) < 90 ? 0.7 : 0) + (inland(x, z) < 130 ? 0.4 : 0) }); yield;
  yield* pick('harbour', PLAN.harbour, { tries: 400, rad0: 0.8, rad1: 1.0, ok: (x, z) => { const a = Math.atan2(z, x), r = Math.hypot(x, z); return H(x, z) > 0.4 && H(x, z) < 2.2 && inland(x, z) < 14 && H(Math.cos(a) * (r + 40), Math.sin(a) * (r + 40)) < -1.5 && w.slopeAt(x, z) < 0.15 && dry(x, z, 20) && Zn(x, z) !== Z.SNOW; }, md: 110, mdAll: 22, mk: (x, z) => ({ yaw: Math.atan2(x, z), ang: Math.atan2(z, x) }) }); yield;
  yield* pick('navalbase', PLAN.navalbase, { tries: 400, rad0: 0.8, rad1: 1.0, ok: (x, z) => { const a = Math.atan2(z, x), r = Math.hypot(x, z); return H(x, z) > 0.4 && H(x, z) < 2.4 && inland(x, z) < 16 && H(Math.cos(a) * (r + 40), Math.sin(a) * (r + 40)) < -1.5 && w.slopeAt(x, z) < 0.15 && dry(x, z, 20) && Zn(x, z) !== Z.SNOW; }, md: 150, mdAll: 40, mk: (x, z) => ({ yaw: Math.atan2(x, z), ang: Math.atan2(z, x) }) }); yield;
  yield* pick('airport', PLAN.airport, { tries: 400, ok: (x, z) => flat(x, z, 8, 0.08, 36) && Zn(x, z) !== Z.SNOW && level(x, z, 14, 1.4) && clear(x, z, 14) && dry(x, z, 26), md: 160, mdAll: 34, spread: 0.02 }); yield;
  yield* pick('nuclear', PLAN.nuclear, { tries: 400, rad0: 0.5, ok: (x, z) => { const i = inland(x, z); return i > 26 && i < 160 && flat(x, z, 7, 0.08) && Zn(x, z) !== Z.SNOW && level(x, z, 10, 1.2) && clear(x, z, 12) && dry(x, z, 18); }, md: 160, mdAll: 60, score: (x, z) => { let d = 1e9; for (const s of all) if (s.type === 'city' || s.type === 'metro') d = Math.min(d, Math.hypot(s.x - x, s.z - z)); return Math.min(d, 200) * 0.015; } }); yield;
  yield* pick('town', PLAN.town, { tries: 140, ok: (x, z) => flat(x, z, 12, 0.14, 20) && habit(x, z) && clear(x, z, 9) && dry(x, z, 14), md: 56, mdAll: 24, cap: 150, spread: 0.02 }); yield;
  yield* pick('village', PLAN.village, { tries: 90, ok: (x, z) => flat(x, z, 24, 0.22, 14) && Zn(x, z) !== Z.SNOW && clear(x, z, 5) && dry(x, z, 9), md: 34, mdAll: 14, cap: 90, spread: 0.02 }); yield;
  yield* pick('windfarm', PLAN.windfarm, { tries: 220, ok: (x, z) => { const h = H(x, z); return h > 4 && h < 40 && w.slopeAt(x, z) < 0.3 && inland(x, z) > 24 && clear(x, z, 8) && Zn(x, z) !== Z.SNOW && Zn(x, z) !== Z.ROCK; }, md: 100, mdAll: 24, score: (x, z) => H(x, z) * 0.03 }); yield;
  yield* pick('solar', PLAN.solar, { tries: 400, ok: (x, z) => { const q = Zn(x, z); return (q === Z.DESERT || q === Z.SAVANNA || q === Z.STEPPE) && flat(x, z, 8, 0.07) && clear(x, z, 10) && dry(x, z, 16); }, md: 120, mdAll: 26, score: (x, z) => (Zn(x, z) === Z.DESERT ? 1 : 0) }); yield;
  yield* pick('oil', PLAN.oil, { tries: 300, ok: (x, z) => { const q = Zn(x, z); return (q === Z.DESERT || q === Z.STEPPE || q === Z.TUNDRA) && flat(x, z, 8, 0.07, 20) && clear(x, z, 8) && dry(x, z, 14); }, md: 150, mdAll: 26, score: (x, z) => (Zn(x, z) === Z.DESERT ? 1 : 0) }); yield;
  yield* pick('pyramids', PLAN.pyramids, { tries: 600, ok: (x, z) => { const q = Zn(x, z); return (q === Z.DESERT || q === Z.SAVANNA || q === Z.STEPPE) && flat(x, z, 8, 0.08, 20) && clear(x, z, 10) && dry(x, z, 12); }, md: 100, mdAll: 30, score: (x, z) => (dRiver(x, z) < 70 ? 2 : 0) + (Zn(x, z) === Z.DESERT ? 2 : 0) });   // the Nile effect
  yield* pick('spaceport', PLAN.spaceport, { tries: 500, rad0: 0.4, ok: (x, z) => { const q = Zn(x, z); return q !== Z.SNOW && q !== Z.TAIGA && q !== Z.TUNDRA && q !== Z.JUNGLE && flat(x, z, 7, 0.08, 20) && inland(x, z) < 230 && level(x, z, 14, 1.8) && clear(x, z, 14) && dry(x, z, 24); }, md: 100, mdAll: 70, score: (x, z) => { let d = 1e9; for (const s of all) if (s.type === 'city' || s.type === 'metro') d = Math.min(d, Math.hypot(s.x - x, s.z - z)); return Math.min(d, 260) * 0.01 + (tempAt(w, x, z) > 0.55 ? 1 : 0); } }); yield;
  if (!sites.spaceport.length) {   // guaranteed: the best flat-ish spot near the warm coast gets a levelled pad
    let best = null, bs = -1e9; for (let t = 0; t < 500; t++) { const a = rng.range(0, TAU), r = rng.range(0.5, 0.88) * w.coastR(a), x = Math.cos(a) * r, z = Math.sin(a) * r, q = Zn(x, z); if (q === Z.SNOW || q === Z.ROCK || q === Z.JUNGLE || q === Z.TAIGA || q === Z.TUNDRA || !dry(x, z, 30) || H(x, z) < 1.5 || H(x, z) > 12 || !clear(x, z, 16) || tooClose(x, z, 60)) continue; const sc = -w.slopeAt(x, z) * 10 - Math.abs(inland(x, z) - 90) * 0.01; if (sc > bs) { bs = sc; best = { x, z }; } }
    if (best) { plateau(best.x, best.z, 15, 14, Math.max(1.6, H(best.x, best.z))); addSite('spaceport', best.x, best.z, { yaw: rng.range(0, TAU) }); }
  }
  yield* pick('silo', PLAN.silo, { tries: 400, ok: (x, z) => flat(x, z, 9, 0.09, 40) && Zn(x, z) !== Z.SNOW && level(x, z, 11, 1.8) && clear(x, z, 11) && dry(x, z, 18), md: 150, mdAll: 50, spread: 0.03 }); yield;
  yield* pick('milbase', PLAN.milbase, { tries: 300, ok: (x, z) => flat(x, z, 8, 0.08, 60) && Zn(x, z) !== Z.SNOW && level(x, z, 14, 1.6) && clear(x, z, 14) && dry(x, z, 22), md: 220, mdAll: 50 }); yield;
  // volcanoes and glaciers sit in the mountain ranges (glaciers also at the polar end)
  yield* pick('volcano', PLAN.volcano, { tries: 400, ok: (x, z) => { const h = H(x, z); return h > 14 && h < 52 && w.slopeAt(x, z) < 0.45 && clear(x, z, 8) && inland(x, z) > 40; }, md: 200, mdAll: 40, score: (x, z) => rangeMask(w, x, z) * 2 }); yield;
  yield* pick('glacier', PLAN.glacier, { tries: 400, ok: (x, z) => { const h = H(x, z); return h > 8 && h < 56 && w.slopeAt(x, z) < 0.5 && clear(x, z, 8) && (Zn(x, z) === Z.SNOW || Zn(x, z) === Z.ROCK || tempAt(w, x, z) < 0.22); }, md: 130, mdAll: 40, score: (x, z) => (0.4 - tempAt(w, x, z)) * 3 }); yield;
  // dams (narrow reaches of the longest rivers) and mega-bridges (wide reaches)
  const reach = [];
  for (const rv of rivers) for (let k = Math.floor(rv.pts.length * 0.25); k < rv.pts.length - 6; k++) { const p = rv.pts[k]; if (H(p.x, p.z) < 2.5 || p.lv < 1.5) continue; reach.push({ rv, k, p, narrow: -p.r * 2 + rv.acc * 0.002 + rng.next() * 3, wide: p.r + rng.next() * 1.5 }); }
  const dir = (rv, k) => { const a = rv.pts[Math.max(0, k - 1)], b = rv.pts[Math.min(rv.pts.length - 1, k + 1)]; return [b.x - a.x, b.z - a.z]; };
  reach.sort((a, b) => b.narrow - a.narrow); let nd = 0;
  for (const c of reach) { if (nd >= PLAN.dam) break; if (tooClose(c.p.x, c.p.z, 120, 'dam') || tooClose(c.p.x, c.p.z, 30)) continue; const [fx, fz] = dir(c.rv, c.k); addSite('dam', c.p.x, c.p.z, { yaw: Math.atan2(-fx, -fz), fx, fz, wid: c.p.r * 2 }); nd++; }
  reach.sort((a, b) => b.wide - a.wide); let nb = 0;
  for (const c of reach) { if (nb >= PLAN.megabridge) break; if (c.p.r < 3.5 || tooClose(c.p.x, c.p.z, 150, 'megabridge') || tooClose(c.p.x, c.p.z, 34)) continue; const [fx, fz] = dir(c.rv, c.k); addSite('megabridge', c.p.x, c.p.z, { yaw: Math.atan2(-fz, fx), fx, fz }); nb++; }
}

/** air routes: straight lines between airports / metropolises / big cities (planes ride them) */
function airways(w) {
  const S = w.sites, nodes = [...(S.airport || []), ...(S.metro || []), ...(S.city || []).filter((_, i) => i % 2 === 0)], out = [], seen = new Set();
  nodes.forEach((a, i) => { nodes.slice().sort((p, q) => Math.hypot(p.x - a.x, p.z - a.z) - Math.hypot(q.x - a.x, q.z - a.z)).slice(1, 3).forEach((b) => { const k = a.x < b.x ? `${a.x | 0},${a.z | 0}-${b.x | 0},${b.z | 0}` : `${b.x | 0},${b.z | 0}-${a.x | 0},${a.z | 0}`; if (seen.has(k)) return; seen.add(k); const L = Math.hypot(b.x - a.x, b.z - a.z), m = Math.max(2, Math.round(L / 16)), pts = []; for (let q = 0; q <= m; q++) pts.push({ x: a.x + ((b.x - a.x) * q) / m, z: a.z + ((b.z - a.z) * q) / m }); const back = pts.slice(1, -1).reverse(); out.push({ pts: pts.concat(back), a, b, len: 2 * L }); }); });
  w.airways = out; w.airLen = out.reduce((s, r) => s + r.len, 0);
}

/** carve(world): generator. The shared map generator with this tier's rules, then the continent extras (countries, air routes). */
export function* carveT2(w) {
  w.countries = makeCountries(w);
  yield* buildMap(w, { rivers: 7, riverCells: 300, minMouth: 130, mouthSep: 14, headH: 48, rw0: 1.6, rwK: 0.4, rwMax: 26, meander: 10, lakes: 4, lakeR0: 46, lakeR1: 88, lakeH0: 3, lakeH1: 38, lakeRel: 9, lakeIn0: 0.1, lakeIn1: 0.72, landuse, siteRules, siteTypes: SITE_TYPES, siteR: SITE_R, loopD: 380, noPlines: true,
    useSnow: Z.SNOW, useWet: -1, extraCost: (u) => (u === Z.DESERT ? 5 : u === Z.JUNGLE ? 7 : u === Z.TAIGA ? 3 : u === Z.TUNDRA ? 4 : u === Z.ROCK ? 8 : 0),
    linkTypes: ['harbour', 'airport', 'milbase', 'nuclear', 'dam', 'spaceport', 'navalbase', 'silo', 'oil'], lanes: true, laneOff: 150, laneSites: ['harbour', 'navalbase'] });
  airways(w); yield;
}
