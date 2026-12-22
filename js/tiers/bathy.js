// ---- DEEP SEA ---- the floor of the sea worlds (tiers 1-3, js/tiers/isles_world.js), in REAL metres so every tier samples the same ocean: what is a trench in the isles is
// the same trench, smaller, in the archipelago. Each tier turns it into its own units with `unit` (live units per real metre).
//   abyssal plain  4.2-5.6 km deep (Earth's mean ocean depth is 3.7 km, its abyssal plains 3-6 km)
//   trenches       arcs where one plate dives under another, to ~10.9 km at the deepest point (Challenger Deep: 10.9 km). The first runs ~32 km from the home island (an
//                  island arc next to its trench, as the Marianas are), the others are far out where the bigger worlds reach
//   islands        every island stands on its own volcanic cone: a shelf SHELF m deep reaching a little past its shore (rad), then a SLOPE steep flank down to the plain
// A monster hides under the surface where the water is ~1.5 times its radius deep (js/swim.js), i.e. ~0.66 times its displayed height. So in the isles any monster can
// hide out in the basin; in the archipelago (5.9 km tall and up) only the trenches are deep enough, and only at the start; on the continents nothing is.
import { Noise, TAU } from '../util.js';

export const SHELF = 130, SLOPE = 0.25, ABYSS = 4900, TRENCH_D = 10900;

/** the trenches of one seed (real metres): arc centre, radius, half width, depth, angular half span, axis direction */
export function trenches(seed) {
  let a = ((seed | 0) * 0.6180339887) % 1; if (a < 0) a += 1; const ph = a * TAU, out = [];
  // [distance of the axis from the home island, arc radius, half width of the floor, depth at the deepest point, angular half span]
  for (const [d0, ra, w, dep, span, off] of [[32e3, 140e3, 9e3, TRENCH_D, 0.9, 0], [420e3, 900e3, 25e3, 10500, 1.1, 2.3], [5000e3, 6000e3, 60e3, 10800, 1.0, 4.1]]) {
    const th = ph + off, dx = Math.cos(th), dz = Math.sin(th);
    out.push({ cx: dx * (d0 - ra), cz: dz * (d0 - ra), r: ra, w, d: dep, span, th });   // the home side is the concave side of the arc (the island arc rides above the diving plate)
  }
  return out;
}

/** depth of the abyssal plain at real (x, z): negative metres */
export function seaFloor(x, z, n) { return -(ABYSS + 700 * n.fbm(x / 260e3 + 3.3, z / 260e3 - 1.7, 3) + 160 * n.fbm(x / 31e3 + 9.1, z / 31e3 + 4.4, 2)); }
/** the trenches at real (x, z): out.w weight (0..1), out.d depth (positive metres) of the strongest; a flat floor between steep walls, shallower towards the ends */
export function trenchAt(x, z, T, out) {
  out.w = 0; out.d = 0;
  for (let i = 0; i < T.length; i++) {
    const t = T[i], dx = x - t.cx, dz = z - t.cz, r = Math.hypot(dx, dz), q = (r - t.r) / t.w; if (q > 3 || q < -3) continue;
    let da = Math.atan2(dz, dx) - t.th; da -= TAU * Math.round(da / TAU); const ea = Math.abs(da) / t.span; if (ea >= 1) continue;
    const along = 1 - ea * ea, g = Math.exp(-q * q * q * q) * along * along; if (g > out.w) { out.w = g; out.d = t.d - 1600 * ea; }
  }
  return out;
}

/**
 * Generator: the floor grid of a sea world (G x G over +-E local units): max(open sea, every island's cone). Runs after every island is placed (before finishIsles).
 * world: { isles, unit, limit, seed0 }. Returns { g: Float32Array, G, E, cs, deepest } (deepest: local units).
 */
export function* bathyGen(world, G) {
  const u = world.unit, E = world.limit * 1.08 + 4, cs = (2 * E) / (G - 1), g = new Float32Array(G * G), n = new Noise(((world.seed0 | 0) * 7 + 4049) >>> 0), T = trenches(world.seed0 | 0), ui = 1 / u;
  for (let j = 0; j < G; j++) { const z = (-E + j * cs) * ui; for (let i = 0; i < G; i++) g[j * G + i] = seaFloor((-E + i * cs) * ui, z, n) * u; if ((j & 7) === 7) yield; }
  const S = SHELF * u, reach = (TRENCH_D * u - S) / SLOPE;
  let c = 0;
  for (const o of world.isles) {
    if (o.dead) continue; const r0 = o.rad || 0, R = r0 + reach, i0 = Math.max(0, Math.floor((o.cx - R + E) / cs)), i1 = Math.min(G - 1, Math.ceil((o.cx + R + E) / cs)), j0 = Math.max(0, Math.floor((o.cz - R + E) / cs)), j1 = Math.min(G - 1, Math.ceil((o.cz + R + E) / cs));
    for (let j = j0; j <= j1; j++) { const dz = -E + j * cs - o.cz; for (let i = i0; i <= i1; i++) { const d = Math.hypot(-E + i * cs - o.cx, dz) - r0, v = -S - SLOPE * (d > 0 ? d : 0), k = j * G + i; if (v > g[k]) g[k] = v; } }
    if ((++c & 3) === 3) yield;
  }
  // the trenches cut through the islands' flanks (a cone 40 km off would fill a trench up): only below 1.5 km, fully below 4 km, so every shelf and upper flank stays
  const tw = { w: 0, d: 0 }, a0 = 1500 * u, a1 = 4000 * u;
  for (let j = 0; j < G; j++) { const z = (-E + j * cs) * ui; for (let i = 0; i < G; i++) { trenchAt((-E + i * cs) * ui, z, T, tw); if (tw.w < 0.01) continue; const k = j * G + i, v = g[k], dv = -tw.d * u; if (dv >= v) continue; let f = (-v - a0) / (a1 - a0); f = f < 0 ? 0 : f > 1 ? 1 : f; g[k] = v + (dv - v) * tw.w * f * f * (3 - 2 * f); } if ((j & 7) === 7) yield; }
  if (world.near) { const q = Math.ceil(7000 * u / cs) + 1, c0 = Math.round(E / cs); for (let j = Math.max(0, c0 - q); j <= Math.min(G - 1, c0 + q); j++) for (let i = Math.max(0, c0 - q); i <= Math.min(G - 1, c0 + q); i++) g[j * G + i] = world.nearMix(-E + i * cs, -E + j * cs, g[j * G + i]); yield; }   /* OPEN SEA: the home island's own waters (js/farsea.js) */
  let lo = 0; for (let k = 0; k < g.length; k++) if (g[k] < lo) lo = g[k];
  return { g, G, E, cs, deepest: -lo, n, T };
}

/**
 * Generator: island `dead` left the world (eaten whole): where its cone was the floor, the floor goes back to the open sea, the other islands' cones and the
 * trenches (the same rules as bathyGen). Only cells the cone could have raised are redone (it is under the abyssal plain beyond ~23 km of its shore). Yields per
 * row; returns the changed block { i0, i1, j0, j1 } (grid cells) or null.
 */
export function* bathyRedo(world, B, dead) {
  const u = world.unit, E = B.E, cs = B.cs, G = B.G, g = B.g, ui = 1 / u, S = SHELF * u, reach = (TRENCH_D * u - S) / SLOPE, r0 = dead.rad || 0, plain = -(ABYSS + 900) * u;
  const Rr = r0 + (-plain - S) / SLOPE, cl = (v) => (v < 0 ? 0 : v > G - 1 ? G - 1 : v);
  const i0 = cl(Math.floor((dead.cx - Rr + E) / cs)), i1 = cl(Math.ceil((dead.cx + Rr + E) / cs)), j0 = cl(Math.floor((dead.cz - Rr + E) / cs)), j1 = cl(Math.ceil((dead.cz + Rr + E) / cs)); if (i1 < i0 || j1 < j0) return null;
  const near = world.isles.filter((o) => !o.dead && o !== dead && Math.hypot(o.cx - dead.cx, o.cz - dead.cz) < Rr + (o.rad || 0) + reach), tw = { w: 0, d: 0 }, a0 = 1500 * u, a1 = 4000 * u, n = B.n || new Noise(((world.seed0 | 0) * 7 + 4049) >>> 0), T = B.T || trenches(world.seed0 | 0);
  let lo = -B.deepest;
  for (let j = j0; j <= j1; j++) {
    const z = -E + j * cs, dz = z - dead.cz;
    for (let i = i0; i <= i1; i++) {
      const x = -E + i * cs, d = Math.hypot(x - dead.cx, dz) - r0; if (-S - SLOPE * (d > 0 ? d : 0) < plain) continue;   /* the plain was higher than this cone here anyway */
      let v = seaFloor(x * ui, z * ui, n) * u;
      for (const o of near) { const e = Math.hypot(x - o.cx, z - o.cz) - (o.rad || 0), c = -S - SLOPE * (e > 0 ? e : 0); if (c > v) v = c; }
      trenchAt(x * ui, z * ui, T, tw); if (tw.w >= 0.01) { const dv = -tw.d * u; if (dv < v) { let f = (-v - a0) / (a1 - a0); f = f < 0 ? 0 : f > 1 ? 1 : f; v = v + (dv - v) * tw.w * f * f * (3 - 2 * f); } }
      if (world.near) v = world.nearMix(x, z, v); g[j * G + i] = v; if (v < lo) lo = v;
    }
    if ((j & 3) === 3) yield;
  }
  B.deepest = -lo; return { i0, i1, j0, j1 };
}

/** bilinear lookup in a floor grid (clamped at its edge) */
export function bathyAt(B, x, z) {
  const G = B.G, E = B.E; let fx = (x + E) / B.cs, fz = (z + E) / B.cs; if (fx < 0) fx = 0; else if (fx > G - 1.001) fx = G - 1.001; if (fz < 0) fz = 0; else if (fz > G - 1.001) fz = G - 1.001;
  const i = fx | 0, j = fz | 0, a = fx - i, b = fz - j, g = B.g, k = j * G + i;
  return (g[k] * (1 - a) + g[k + 1] * a) * (1 - b) + (g[k + G] * (1 - a) + g[k + G + 1] * a) * b;
}
