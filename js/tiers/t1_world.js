// T1 COUNTRY - the world, part 2/4: terrain parameters, the map rules (land use, settlement sites) handed to the shared generator t12_map.js, and the helpers the placers use.
//
//   tierDef.world = { mode:'terrain', E, landR, terrain:{...}, palette:{...}, carve: function*(world), macroGen: function*(world, rng, S) }
//   carve(world) runs right after the height grid is built (also in node: tools/supply_check.js): it fills world.map / sites / rivers / lakes / roads / rails / plines / bridges and edits world.hg.
//   macroGen (t12_paint.js) paints the ground colour for the WHOLE terrain (canvas pixel (px,py) <-> x = (px/S*2-1)E, z = (1-py/S*2)E; canvas top = +z).
import { RNG, clamp, lerp, smoothstep, TAU } from './kit.js';
import { buildMap, sampleGrid, networkPoint, picker } from './t12_map.js';

export { networkPoint };

export const T1_WORLD = {
  mode: 'terrain', sea: true, E: 720, landR: 390, coastWob: 0.3, detScale: 0.55, detK: 1.9, bright: 0.86,
  terrain: {
    plain: 3, hill: 9, hillScale: 0.0042, mount: 42, mountScale: 0.0034,
    // the mountain range lies on one side of the country (direction ph1), plus scattered foothills
    mountMask: (x, z, w) => { const t = (x * Math.cos(w.ph1) + z * Math.sin(w.ph1)) / w.R0; return smoothstep(0.15, 0.8, t) * (0.45 + 0.55 * smoothstep(-0.25, 0.35, w.noise.fbm(x * 0.004 + 3, z * 0.004 - 9, 2))); },
  },
  palette: { deep: 0x1c4a70, shallow: 0x6aa6a8, sand: 0xd8c48e, low: 0x78a248, mid: 0x62903c, high: 0x46703a, rock: 0x7a7468, snow: 0xf2f6fa, snowH: 36, rockSlope: 0.55 },
  grain: 0.8,
};

// settlement radii in local metres (painted footprint = placement spread of the small kinds around the site)
export const SITE_R = { capital: 24, city: 13, town: 7, village: 3.6, harbour: 7, power: 5, airport: 11, nuclear: 8, refinery: 8, dam: 5, windfarm: 8, solar: 8, ski: 9, themepark: 9, stadium: 4, castle: 4, lighthouse: 2, milbase: 12, sam: 4 };
export const SITE_TYPES = Object.keys(SITE_R);
// design counts (the Katamari weights of the site-bound kinds are fitted to these in t1_country.js)
export const PLAN = { city: 6, town: 20, village: 54, harbour: 4, airport: 3, power: 3, dam: 1, nuclear: 1, refinery: 1, windfarm: 6, solar: 2, ski: 1, themepark: 1, stadium: 3, castle: 2, lighthouse: 3, milbase: 1, sam: 6 };

/** forest cover 0..1 (shared by the macro painter and the woodland / pine placers so the 3D trees sit on the painted forest) */
export function forestAt(w, x, z) {
  const m = w.map; if (!m) return 0; const g = sampleGrid(m, m.forest, x, z); if (g < 0.02) return 0;
  return clamp(g + (g < 0.97 ? 0.16 * w.noise.n2(x * 0.06, z * 0.06) : 0), 0, 1);
}

/** land use classes: 0 sea 1 farmland 2 pasture/meadow 3 forest 4 rock / moor 5 wet 6 snow 7 beach */
function* landuse(w, map) {   // generator: yields every 12 rows (the whole field used to be one 25-50 ms slice)
  const { n, C, E, H, slope, use, forest, land, dW } = map, nz = w.noise;
  for (let j = 0; j < n; j++) for (let i = 0, y0 = (j % 12 === 11 ? yield : 0); i < n; i++) {
    const c = j * n + i; if (!land[c]) { use[c] = 0; continue; }
    const x = -E + i * C, z = -E + j * C, h = H[c], sl = slope[c], f = nz.fbm(x * 0.0075 + 100, z * 0.0075 - 50, 3);
    let fo = smoothstep(0.04, 0.26, f) * smoothstep(2.0, 7, h) * (1 - smoothstep(30, 44, h));
    if (dW[c] < 2) fo = Math.max(fo, 0.5 * smoothstep(-0.1, 0.2, f + 0.12));   // riverside woods
    forest[c] = fo;
    use[c] = h > 40 ? 6 : h > 26 || sl > 0.55 ? 4 : h < 1.5 ? 7 : fo > 0.38 ? 3 : dW[c] < 1 && h < 2.4 ? 5 : h < 15 && sl < 0.17 ? 1 : 2;
  }
}

function* siteRules(w, S) {   // generator: one yield per picked site type (the whole thing used to be one 230 ms slice)
  const { rng, rivers, lakes, clear, tooClose, addSite, sites, nearRiver, all } = S, pick = picker(w, S), H = (x, z) => w.heightAt(x, z), inland = (x, z) => w.inlandDist(x, z);
  const flat = (x, z, hMax, sl, inl = 28) => { const h = H(x, z); return h > 1.0 && h < hMax && w.slopeAt(x, z) < sl && inland(x, z) > inl && !lakes.some((l) => Math.hypot(l.x - x, l.z - z) < l.r + 14); };
  const level = (x, z, r, v) => { let m = 0; for (let k = 0; k < 8; k++) m = Math.max(m, Math.abs(H(x + Math.cos(k * 0.785) * r, z + Math.sin(k * 0.785) * r) - H(x, z))); return m < v; };
  const dry = (x, z, r) => !nearRiver(x, z, r);
  const sideOf = (p, q, s) => ({ x: p.x - (q.z - p.z) / (Math.hypot(q.x - p.x, q.z - p.z) || 1) * s, z: p.z + (q.x - p.x) / (Math.hypot(q.x - p.x, q.z - p.z) || 1) * s });
  // ---- capital: on a bank of the biggest river, close to its mouth (a harbour city) ----
  let cap = null; const rs = rivers.slice().sort((a, b) => b.acc - a.acc);
  for (const rv of rs) {
    const p = rv.pts; let m = p.length - 1; while (m > 0 && w.rawHeight(p[m].x, p[m].z) < 0.6) m--;
    for (let k = m - 2; k > Math.max(3, m - 40) && !cap; k -= 2) for (const sg of [1, -1]) {
      const o = sideOf(p[k], p[k - 1], sg * (p[k].r + 27)); if (H(o.x, o.z) > 1.0 && H(o.x, o.z) < 8 && clear(o.x, o.z, 22) && !tooClose(o.x, o.z, 40) && inland(o.x, o.z) > 20 && level(o.x, o.z, 18, 2.2)) { cap = addSite('capital', o.x, o.z, { yaw: Math.atan2(p[k].x - p[k - 1].x, p[k].z - p[k - 1].z), river: rv, k, side: sg }); break; }
    }
    if (cap) { w.mouth = { x: p[m].x, z: p[m].z, i: m }; break; }
  }
  if (!cap) yield* pick('capital', 1, { tries: 400, ok: (x, z) => flat(x, z, 7, 0.07, 22) && clear(x, z, 22) && dry(x, z, 30), mdAll: 40, md: 100 }); yield;
  const C0 = sites.capital[0];
  // the capital's own quay: shore point between the capital and the sea
  if (C0) { const a = Math.atan2(C0.z, C0.x); for (let r = inland(C0.x, C0.z) + 5; r > -10; r -= 4) { const x = C0.x + Math.cos(a) * r, z = C0.z + Math.sin(a) * r; if (H(x, z) < 1.4 && H(x, z) > 0.35 && !nearRiver(x, z, 10)) { addSite('harbour', x, z, { yaw: Math.atan2(Math.cos(a), Math.sin(a)), ang: a, capital: true }); break; } } }
  // ---- cities: flat land, spread out, a bonus for rivers / the coast ----
  const near = (x, z) => { let d = 1e9; for (const r of rivers) for (let i = 0; i < r.pts.length; i += 3) d = Math.min(d, Math.hypot(r.pts[i].x - x, r.pts[i].z - z)); return d; };
  yield* pick('city', PLAN.city, { tries: 160, ok: (x, z) => flat(x, z, 8, 0.1) && clear(x, z, 17) && dry(x, z, 20), md: 120, mdAll: 40, cap: 220, spread: 0.03, score: (x, z) => (near(x, z) < 90 ? 0.8 : 0) + (inland(x, z) < 130 ? 0.5 : 0) }); yield;
  // ---- harbours on gentle shores (facing the sea) ----
  yield* pick('harbour', PLAN.harbour, { tries: 450, rad0: 0.9, rad1: 1.0, ok: (x, z) => { const a = Math.atan2(z, x), r = Math.hypot(x, z); return H(x, z) > 0.4 && H(x, z) < 2.6 && inland(x, z) < 18 && H(Math.cos(a) * (r + 34), Math.sin(a) * (r + 34)) < -0.9 && w.slopeAt(x, z) < 0.18 && dry(x, z, 18); }, md: 90, mdAll: 20, mk: (x, z) => ({ yaw: Math.atan2(x, z), ang: Math.atan2(z, x) }) }); yield;
  // ---- airports: large flat plots ----
  yield* pick('airport', PLAN.airport, { tries: 400, ok: (x, z) => flat(x, z, 7, 0.08, 40) && level(x, z, 16, 1.4) && clear(x, z, 16) && dry(x, z, 26), md: 150, mdAll: 30, spread: 0.02 }); yield;
  yield* pick('power', PLAN.power, { tries: 300, ok: (x, z) => { const i = inland(x, z); return i > 20 && i < 140 && flat(x, z, 7, 0.09) && clear(x, z, 9) && dry(x, z, 14); }, md: 110, mdAll: 22 }); yield;
  yield* pick('nuclear', PLAN.nuclear, { tries: 400, rad0: 0.55, ok: (x, z) => { const i = inland(x, z); return i > 24 && i < 90 && flat(x, z, 6, 0.08) && level(x, z, 10, 1.2) && clear(x, z, 12) && dry(x, z, 18); }, md: 100, mdAll: 60, score: (x, z) => { let d = 1e9; for (const s of all) if (s.type === 'city' || s.type === 'capital') d = Math.min(d, Math.hypot(s.x - x, s.z - z)); return Math.min(d, 200) * 0.02; } }); yield;
  yield* pick('refinery', PLAN.refinery, { tries: 300, ok: (x, z) => { const i = inland(x, z); return i > 22 && i < 100 && flat(x, z, 6, 0.08) && clear(x, z, 11) && dry(x, z, 18); }, md: 100, mdAll: 50 }); yield;
  // ---- towns / villages ----
  yield* pick('town', PLAN.town, { tries: 120, ok: (x, z) => flat(x, z, 11, 0.14, 24) && clear(x, z, 9) && dry(x, z, 14), md: 62, mdAll: 24, cap: 150, spread: 0.02 }); yield;
  yield* pick('village', PLAN.village, { tries: 90, ok: (x, z) => flat(x, z, 22, 0.22, 16) && clear(x, z, 5) && dry(x, z, 9), md: 36, mdAll: 14, cap: 90, spread: 0.02 }); yield;
  // ---- wind farms: hills and open coast ----
  yield* pick('windfarm', PLAN.windfarm, { tries: 200, ok: (x, z) => { const h = H(x, z); return h > 5 && h < 30 && w.slopeAt(x, z) < 0.3 && inland(x, z) > 24 && clear(x, z, 8); }, md: 130, mdAll: 24, score: (x, z) => H(x, z) * 0.04 }); yield;
  yield* pick('solar', PLAN.solar, { tries: 150, ok: (x, z) => flat(x, z, 8, 0.05) && clear(x, z, 10) && dry(x, z, 16), md: 150, mdAll: 26 }); yield;
  if (rivers.length) {   // dam: across a narrow river reach in the middle of its course
    let best = null, bs = -1e9; for (const rv of rivers) for (let k = Math.floor(rv.pts.length * 0.3); k < rv.pts.length * 0.75; k++) { const p = rv.pts[k]; if (H(p.x, p.z) < 2.5 || tooClose(p.x, p.z, 26)) continue; const sc = -p.r * 2 + rng.next() * 3 + rv.acc * 0.002; if (sc > bs) { bs = sc; best = { rv, k }; } }
    if (best) { const p = best.rv.pts[best.k], q = best.rv.pts[Math.min(best.rv.pts.length - 1, best.k + 1)]; addSite('dam', p.x, p.z, { yaw: Math.atan2(-(q.x - p.x), -(q.z - p.z)), fx: q.x - p.x, fz: q.z - p.z, wid: p.r * 2 }); }
  }
  // ---- ski resort, theme park, castles, stadiums, lighthouses ----
  yield* pick('ski', PLAN.ski, { tries: 250, ok: (x, z) => { const h = H(x, z); return h > 11 && h < 36 && w.slopeAt(x, z) < 0.55 && clear(x, z, 5); }, md: 100, mdAll: 20, score: (x, z) => H(x, z) * 0.1 }); yield;
  if (C0) yield* pick('themepark', PLAN.themepark, { tries: 300, ok: (x, z) => flat(x, z, 8, 0.07) && clear(x, z, 12) && dry(x, z, 20) && Math.hypot(x - C0.x, z - C0.z) > 75 && Math.hypot(x - C0.x, z - C0.z) < 190, md: 100, mdAll: 24 }); yield;
  yield* pick('castle', PLAN.castle, { tries: 250, ok: (x, z) => { const h = H(x, z); return h > 5 && h < 22 && w.slopeAt(x, z) > 0.04 && w.slopeAt(x, z) < 0.3 && clear(x, z, 5); }, md: 150, mdAll: 24 }); yield;
  let sn = 0; for (const c of [...sites.city].slice(0, PLAN.stadium)) for (let t = 0; t < 12; t++) { const a = rng.range(0, TAU), d = c.r * 1.5 + 6, x = c.x + Math.cos(a) * d, z = c.z + Math.sin(a) * d; if (H(x, z) > 1.0 && clear(x, z, 6) && dry(x, z, 12) && !tooClose(x, z, 8)) { addSite('stadium', x, z, { yaw: a }); sn++; break; } }
  // lighthouses: march in from the open sea along a few random bearings and stand on the first dry spot (points picked blindly near coastR() are mostly sea)
  for (let n = 0, got = 0; n < 60 && got < PLAN.lighthouse; n++) {
    const a = rng.range(0, TAU); let r = w.coastR(a) * 1.08, hit = null;
    for (let k = 0; k < 60 && !hit; k++, r -= 2.5) { const x = Math.cos(a) * r, z = Math.sin(a) * r; if (H(x, z) > 0.9) hit = { x, z }; }
    if (!hit || H(hit.x, hit.z) > 5 || w.slopeAt(hit.x, hit.z) > 0.5 || !dry(hit.x, hit.z, 12) || tooClose(hit.x, hit.z, 200, 'lighthouse') || tooClose(hit.x, hit.z, 14)) continue;
    addSite('lighthouse', hit.x, hit.z, { yaw: Math.atan2(hit.x, hit.z), ang: a }); got++;
  } yield;
  // ---- military: one base inland, a belt of SAM sites along the shore ----
  yield* pick('milbase', PLAN.milbase, { tries: 300, ok: (x, z) => flat(x, z, 8, 0.08, 70) && level(x, z, 14, 1.6) && clear(x, z, 14) && dry(x, z, 22) && (!C0 || Math.hypot(x - C0.x, z - C0.z) > 160), md: 100, mdAll: 40 }); yield;
  yield* pick('sam', PLAN.sam, { tries: 300, rad0: 0.85, rad1: 1.0, ok: (x, z) => { const i = inland(x, z); return i > 14 && i < 50 && flat(x, z, 8, 0.1, 12) && clear(x, z, 4) && dry(x, z, 14); }, md: 120, mdAll: 14, cap: 300, spread: 0.03 }); yield;
}

/** carve(world): generator. Everything the rest of the tier needs (map, sites, rivers, lakes, networks) is made by the shared map generator with this tier's rules. */
export function* carveT1(w) {
  yield* buildMap(w, { rivers: 5, riverCells: 190, minMouth: 110, mouthSep: 12, headH: 30, rw0: 0.8, rwK: 0.24, rwMax: 15, meander: 7, lakes: 3, lakeR0: 17, lakeR1: 30, lakeH0: 2.4, lakeH1: 14, landuse, siteRules, siteTypes: SITE_TYPES, siteR: SITE_R, pylonStep: 15, loopD: 330, lanes: true, laneOff: 125, laneSites: ['harbour'] });
}
