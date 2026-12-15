// T4 SOLAR SYSTEM - kind models. Every kind is def()'d with { tier: 4 } (joins KIND_LIST only while the solar system is the active tier).
// Conventions (see t1_models.js): local metres at the kind's nominal `size`, standing on y = 0, front = +z; `size` is what the eat test / supply maths use.
// Category map (the six abilities of the hero count eaten things by category; all six are fed here):
//   nature   : dust, asteroids, ice, comets, moons, dwarf planets, the eight planets (the biggest bites of the tier)
//   energy   : solar wisps, flare arcs, plasma storms, solar-power array, THE SUN (finale)
//   structure: cubesats, satellites, telescopes, stations, habitat rings, Dyson panels, mining outposts
//   vehicle  : probes, landers, rockets, shuttles, freighters
//   life     : astronauts, UFOs, space whales, cosmic cows
//   military : combat drones, gunboats, cruisers, missile platforms, orbital fortresses (they shoot when the hero is big enough to be worth it: see DRIFT.hostile in t4_solar.js)
// Planets are recognisable by silhouette + colour (banded / continent per-vertex colours, rings, a red spot), <= ~1250 triangles; common kinds <= ~150.
import { def, TAU } from './kit.js';
import { lin, mixc, fbm3, vnoise, paintSphere, annulus, torus, potato, ribbon, spiral, emit } from './spacegeo.js';

const K = (key, label, cat, size, build, o = {}) => def(key, cat, build, { tier: 4, name: label, size, ...o });
const clamp01 = (v) => (v < 0 ? 0 : v > 1 ? 1 : v);
const sm = (a, b, v) => { const t = clamp01((v - a) / (b - a)); return t * t * (3 - 2 * t); };
const GOLD = 0xc8a040, FOIL = 0xd8b050, SILVER = 0xc4cad2, WHITE = 0xe8ecf0, DARK = 0x2a2e38, PANEL = 0x2a4aa0, PANEL2 = 0x3a60c8, GREY = 0x8a929a;

// ---------------------------------------------------------------------------------------------------------------------------------------------
// planets: per-vertex colour functions (linear colours; `out` arrays are reused)
// ---------------------------------------------------------------------------------------------------------------------------------------------
const mk3 = () => [0, 0, 0];
const mix3 = (a, b, t, o) => mixc(a, b, clamp01(t), o);

function earthFn() {
  const ocean = lin(0x1a4fa0), shallow = lin(0x2f86c8), grass = lin(0x3f8a3c), dry = lin(0x9a8a50), ice = lin(0xf2f6fa), cloud = lin(0xffffff), o = mk3(), t = mk3();
  return (nx, ny, nz) => {
    const f = fbm3(nx * 2.1 + 3, ny * 2.1 + 1, nz * 2.1 - 2, 4, 5), land = sm(0.5, 0.56, f), lat = Math.abs(ny);
    mix3(ocean, shallow, sm(0.42, 0.5, f), o);
    mix3(grass, dry, sm(0.5, 0.72, f) * 0.8 + sm(0.55, 0.9, lat) * 0.2, t); mix3(o, t, land, o);
    mix3(o, ice, sm(0.83, 0.9, lat + 0.05 * (f - 0.5)), o);
    const cl = sm(0.5, 0.8, fbm3(nx * 2.6 + 9, ny * 2.2, nz * 2.6 + 4, 3, 11)); mix3(o, cloud, cl * 0.42, o); return o;
  };
}
function jupiterFn() {
  const cream = lin(0xeedcc0), tan = lin(0xd0a070), brown = lin(0xa86a48), rust = lin(0xc2603a), red = lin(0xc0452e), o = mk3(), t = mk3();
  return (nx, ny, nz, la, lo) => {
    const w = 0.07 * (vnoise(lo * 2.2, ny * 6, 3, 2) - 0.5), b = Math.sin((ny + w) * 15.5) * 0.5 + 0.5, b2 = Math.sin((ny + w) * 6.3 + 1) * 0.5 + 0.5;
    mix3(cream, tan, b, o); mix3(o, brown, sm(0.55, 1, b2) * 0.7, o); mix3(o, rust, sm(0.78, 0.98, b) * 0.35, o);
    // the great red spot: an ellipse at lat -22 deg, lon 2.2
    const dl = Math.atan2(Math.sin(lo - 2.2), Math.cos(lo - 2.2)), dy = ny + 0.37, e = (dl * dl) / (0.3 * 0.3) + (dy * dy) / (0.12 * 0.12);
    if (e < 1.6) { mix3(o, red, sm(1.5, 0.5, e), o); if (e < 0.55) mix3(o, lin(0xe0805a), 0.5, o); }
    return o;
  };
}
function saturnFn() {
  const a = lin(0xf0dcaa), b = lin(0xd8b878), c = lin(0xb89458), o = mk3();
  return (nx, ny, nz, la, lo) => { const w = 0.03 * (vnoise(lo * 2, ny * 5, 7, 4) - 0.5), s = Math.sin((ny + w) * 21) * 0.5 + 0.5; mix3(a, b, s, o); mix3(o, c, sm(0.7, 1, Math.sin((ny + w) * 7.7) * 0.5 + 0.5) * 0.6, o); return o; };
}
function venusFn() {
  const a = lin(0xf2e0b0), b = lin(0xd8a860), c = lin(0xf8f0d0), o = mk3();
  return (nx, ny, nz, la, lo) => { const f = fbm3(nx * 2 + 1, ny * 3.2 + 4 * Math.sin(lo * 2), nz * 2, 3, 21); mix3(a, b, sm(0.35, 0.7, f), o); mix3(o, c, sm(0.6, 0.85, f) * 0.5, o); return o; };
}
function marsFn() {
  const a = lin(0xd8683a), b = lin(0xa04426), d = lin(0x5a3626), ice = lin(0xf6f6f6), o = mk3();
  return (nx, ny, nz) => { const f = fbm3(nx * 2.4 + 8, ny * 2.4, nz * 2.4, 4, 31); mix3(a, b, sm(0.4, 0.62, f), o); mix3(o, d, sm(0.58, 0.72, f) * 0.7, o); mix3(o, ice, sm(0.88, 0.94, Math.abs(ny)), o); return o; };
}
function mercuryFn() {
  const a = lin(0x9a948c), b = lin(0x6a6660), c = lin(0xc2bcb0), o = mk3();
  return (nx, ny, nz) => { const f = fbm3(nx * 3.2, ny * 3.2, nz * 3.2, 3, 41), g = fbm3(nx * 7, ny * 7, nz * 7, 2, 43); mix3(a, b, sm(0.4, 0.7, f), o); mix3(o, c, sm(0.7, 0.9, g) * 0.6, o); return o; };
}
function iceGiantFn(hex1, hex2, band, seed) {
  const a = lin(hex1), b = lin(hex2), o = mk3();
  return (nx, ny, nz, la, lo) => { const w = 0.05 * (vnoise(lo * 1.6, ny * 5, seed, seed) - 0.5); mix3(a, b, sm(0.2, 0.9, Math.sin((ny + w) * band) * 0.5 + 0.5), o); return o; };
}
function neptuneFn() {
  const a = lin(0x2a46c8), b = lin(0x1a2c90), w = lin(0xe8f0ff), d = lin(0x101c60), o = mk3();
  return (nx, ny, nz, la, lo) => {
    const s = Math.sin((ny + 0.05 * (vnoise(lo * 1.5, ny * 4, 5, 6) - 0.5)) * 11) * 0.5 + 0.5; mix3(a, b, s, o);
    const dl = Math.atan2(Math.sin(lo - 1.2), Math.cos(lo - 1.2)), dy = ny + 0.3, e = (dl * dl) / 0.1 + (dy * dy) / 0.02; if (e < 1) mix3(o, d, 0.8 * (1 - e), o);   // the dark spot
    const st = sm(0.66, 0.85, fbm3(nx * 3 + 2, ny * 9, nz * 3, 2, 51)) * sm(0.2, 0.0, Math.abs(ny + 0.55)); mix3(o, w, st * 0.8, o); return o;
  };
}
function moonFn(base = 0xb4b0aa, dark = 0x6e6a68, seed = 61) {
  const a = lin(base), b = lin(dark), c = lin(0xe0dcd4), o = mk3();
  return (nx, ny, nz) => { const f = fbm3(nx * 1.8 + seed, ny * 1.8, nz * 1.8, 3, seed), g = fbm3(nx * 6, ny * 6, nz * 6, 2, seed + 3); mix3(a, b, sm(0.5, 0.62, f), o); mix3(o, c, sm(0.7, 0.85, g) * 0.5, o); return o; };
}
function iceMoonFn() {
  const a = lin(0xe8f2f8), b = lin(0xb0c8d8), c = lin(0xa87858), o = mk3();
  return (nx, ny, nz) => { const f = fbm3(nx * 2.2, ny * 2.2, nz * 2.2, 3, 71), r = 1 - Math.abs(fbm3(nx * 4 + 3, ny * 4, nz * 4, 2, 73) * 2 - 1); mix3(a, b, sm(0.4, 0.7, f), o); mix3(o, c, sm(0.85, 0.97, r) * 0.7, o); return o; };
}
function dwarfFn() {
  const a = lin(0xc8a888), b = lin(0x8a6a50), h = lin(0xf2e8dc), o = mk3();
  return (nx, ny, nz) => { const f = fbm3(nx * 2.4, ny * 2.4, nz * 2.4, 3, 81); mix3(a, b, sm(0.45, 0.65, f), o); const d = Math.hypot(nx - 0.62, ny - 0.1, nz - 0.77); mix3(o, h, sm(0.55, 0.3, d) * 0.9, o); return o; };   // a pale heart-shaped plain
}

const planetBody = (m, r, fn, cy, o = {}) => paintSphere(m, r, 0, cy, 0, fn, o);

// ---------------------------------------------------------------------------------------------------------------------------------------------
// nature
// ---------------------------------------------------------------------------------------------------------------------------------------------
K('t4_dust', 'Dust cloud', 'nature', 0.45, (m) => {
  const P = [[0, 0.1, 0, 0.1], [0.14, 0.07, 0.08, 0.07], [-0.12, 0.08, 0.1, 0.075], [0.04, 0.16, -0.12, 0.06], [-0.08, 0.05, -0.1, 0.06], [0.16, 0.1, -0.06, 0.05]];
  P.forEach(([x, y, z, r], i) => m.ico(r, x, y + 0.05, z, [0x8a8274, 0x6a665e, 0xa09484][i % 3], { rx: i, ry: i * 1.3, sy: 0.8, shade: 0.9 + 0.08 * (i % 3) }));
}, { tint: [0xffffff, 0xd8c8b4, 0xb8bcc8], massMul: 1.2 });

K('t4_rock', 'Asteroid', 'nature', 1.0, (m) => { potato(m, 0.5, 0, 0.42, 0, 0x7e7468, { seed: 3, jit: 0.3, craters: 0.1 }); }, { tint: [0xffffff, 0xd8c6b4, 0xb4aeb4, 0xc8a88e, 0x9a928c], massMul: 1.0 });

K('t4_iceball', 'Ice chunk', 'nature', 1.0, (m) => { potato(m, 0.5, 0, 0.45, 0, 0xcfe6f4, { seed: 9, jit: 0.22, craters: 0.06, var: 0.16 }); }, { tint: [0xffffff, 0xd8f0ff, 0xe8e4ff, 0xc8e0ec], massMul: 1.0 });

K('t4_comet', 'Comet', 'nature', 2.0, (m) => {
  // head: a bright dirty-snow nucleus; tail: two crossed ribbons fading to nothing (the Sun is behind: DRIFT.comet keeps the tail pointing away from it) + a curved yellow dust tail
  const head = lin(0xe8f6ff, 1.5), ion = lin(0x7ab8ff, 1.2), dust = lin(0xffe0a0, 0.95), tail = lin(0x0a1840, 0.2), dtail = lin(0x30200c, 0.25);
  m.ico(0.26, 0, 0.5, 0, 0xffffff, { shade: 1.6 }); m.ico(0.2, 0.1, 0.46, 0.14, 0xe8e0d0, { shade: 1.2 });
  const L = 3.4, pts = []; for (let i = 0; i <= 6; i++) { const t = i / 6; pts.push([0, 0.5, -L * t - 0.1]); }
  ribbon(m, pts, (t) => 0.8 * (1 - t) + 0.02, (t) => mixc(ion, tail, Math.pow(t, 0.7)), { up: [0, 1, 0] }); ribbon(m, pts, (t) => 0.62 * (1 - t) + 0.02, (t) => mixc(ion, tail, Math.pow(t, 0.7)), { up: [1, 0, 0] });
  const d = []; for (let i = 0; i <= 6; i++) { const t = i / 6; d.push([0.7 * t * t, 0.5, -1.9 * t - 0.08]); }
  ribbon(m, d, (t) => 0.9 * (1 - t) + 0.02, (t) => mixc(dust, dtail, Math.pow(t, 0.7)), { up: [0, 1, 0] });
}, { glow: true, ai: 'drift', speed: 3, massMul: 0.6 });

K('t4_moonlet', 'Moonlet', 'nature', 6, (m) => { potato(m, 3, 0, 2.6, 0, 0x8a8478, { seed: 14, jit: 0.2, craters: 0.16, freq: 1.3, var: 0.22 }); }, { tint: [0xffffff, 0xd0c4b4, 0xb8b4bc], ai: 'drift', massMul: 1.0 });

K('t4_moon', 'Moon', 'nature', 3.4, (m) => { planetBody(m, 1.7, moonFn(), 1.7, { w: 16, h: 10 }); }, { tint: [0xffffff, 0xe8d8a0, 0xf6f0e0, 0xb09c88, 0x8a8078], ai: 'drift', massMul: 1.0, yoff: 0.5 });

K('t4_icemoon', 'Ice moon', 'nature', 11, (m) => { planetBody(m, 5.5, iceMoonFn(), 5.5, { w: 16, h: 10 }); }, { tint: [0xffffff, 0xd8e8ff, 0xffe8d0], ai: 'drift', massMul: 1.0, yoff: 1.2 });

K('t4_dwarf', 'Dwarf planet', 'nature', 9, (m) => { planetBody(m, 4.5, dwarfFn(), 4.5, { w: 16, h: 10 }); }, { tint: [0xffffff, 0xe8d0c0, 0xc8d0e0], massMul: 1.0, yoff: 1 });

K('t4_slab', 'Belt slab', 'nature', 16, (m) => {
  potato(m, 8, 0, 3.2, 0, 0x756c62, { seed: 22, jit: 0.26, craters: 0.14, sx: 1.25, sy: 0.42, sz: 0.95, var: 0.24 });
  potato(m, 2.4, 5.5, 1.3, 3.5, 0x8a8074, { seed: 5, jit: 0.3, var: 0.2 }); potato(m, 1.6, -5.2, 1.0, -3.8, 0x6a6258, { seed: 6, jit: 0.3, var: 0.2 });
}, { tint: [0xffffff, 0xd2c0ac, 0xb8b0b4], massMul: 1.0 });

// ---- the planets (hand-placed, one each) ----
K('t4_mercury', 'Mercury', 'nature', 4.4, (m) => { planetBody(m, 2.2, mercuryFn(), 2.2, { w: 16, h: 10 }); }, { massMul: 8, yoff: 0.3 });
K('t4_venus', 'Venus', 'nature', 10.5, (m) => { planetBody(m, 5.25, venusFn(), 5.25, { w: 18, h: 12 }); }, { massMul: 8, yoff: 0.6 });
K('t4_earth', 'Earth', 'nature', 11.5, (m) => { planetBody(m, 5.75, earthFn(), 5.75, { w: 32, h: 22 }); }, { massMul: 8, yoff: 0.7, name: 'Earth' });
K('t4_mars', 'Mars', 'nature', 6.2, (m) => { planetBody(m, 3.1, marsFn(), 3.1, { w: 18, h: 12 }); }, { massMul: 8, yoff: 0.4 });
K('t4_jupiter', 'Jupiter', 'nature', 27, (m) => { planetBody(m, 13.5, jupiterFn(), 13.5, { w: 28, h: 18 }); }, { massMul: 4, yoff: 1.6 });
K('t4_saturn', 'Saturn', 'nature', 29, (m) => {
  const cy = 14.8, a = lin(0xe8d4a0), b = lin(0xb89c64), c = lin(0x8a7650), d = lin(0xd8c490);
  planetBody(m, 8.2, saturnFn(), cy, { w: 20, h: 14, oy: 0.92 });
  const ring = (t) => (t < 0.28 ? mixc(c, b, t / 0.28) : t < 0.34 ? [0.01, 0.01, 0.01] : t < 0.7 ? mixc(a, d, (t - 0.34) / 0.36) : t < 0.76 ? mixc(b, c, 0.5) : mixc(d, b, (t - 0.76) / 0.24));
  annulus(m, 10.2, 14.6, 0, (t, th) => { const q = ring(t), k = 0.88 + 0.12 * Math.sin(th * 7 + t * 40); return [q[0] * k, q[1] * k, q[2] * k]; }, { nr: 5, na: 36, cy, rx: 0.46, rz: 0.12 });
}, { massMul: 4, yoff: 1.7 });
K('t4_uranus', 'Uranus', 'nature', 19, (m) => {
  const cy = 10.8; planetBody(m, 7.6, iceGiantFn(0x9ee6ea, 0x7fcad4, 8, 7), cy, { w: 22, h: 14 });
  annulus(m, 9.4, 10.6, 0, (t) => (t < 0.5 ? lin(0xb0c0c8, 0.9) : lin(0xe0ecf0, 1.0)), { nr: 2, na: 40, cy, rx: 0, rz: 1.5 });   // rings stand almost upright (the planet lies on its side)
}, { massMul: 5, yoff: 1.1 });
K('t4_neptune', 'Neptune', 'nature', 18, (m) => { planetBody(m, 9, neptuneFn(), 9, { w: 24, h: 16 }); }, { massMul: 5, yoff: 1.1 });

// ---------------------------------------------------------------------------------------------------------------------------------------------
// energy (unlit glow kinds blink nothing: slow spins only)
// ---------------------------------------------------------------------------------------------------------------------------------------------
K('t4_wisp', 'Solar wisp', 'energy', 0.6, (m) => {
  m.ico(0.16, 0, 0.3, 0, 0xfff4c0, { shade: 2.0 }); m.cone(0.14, 0.7, 0, 0.3, -0.38, 0xff9a30, 5, { rx: -Math.PI / 2, shade: 1.3 }); m.ico(0.09, 0.12, 0.34, -0.1, 0xffc860, { shade: 1.6 });
}, { glow: true, ai: 'drift', speed: 2.5, massMul: 0.5 });

K('t4_flare', 'Flare arc', 'energy', 5, (m) => {
  const col = (t) => mixc(lin(0xffe8a0, 1.7), lin(0xff5a10, 1.3), Math.abs(t - 0.5) * 2), pts = []; for (let i = 0; i <= 12; i++) { const a = Math.PI * i / 12; pts.push([Math.cos(a) * 2.2, Math.sin(a) * 2.6 + 0.05, 0]); }
  ribbon(m, pts, (t) => 0.8 * Math.sin(Math.PI * t) + 0.16, col, { up: [0, 0, 1] }); ribbon(m, pts, (t) => 0.62 * Math.sin(Math.PI * t) + 0.14, col, { up: [1, 0, 0] });
}, { glow: true, ai: 'drift', massMul: 0.5 });

K('t4_storm', 'Plasma storm', 'energy', 9, (m) => {
  spiral(m, 8.6, 3, lin(0xffd060, 1.7), lin(0xff4a10, 1.2), lin(0xffffff, 2), { seg: 8, twist: 3.0, width: 0.2 }); m.ico(0.7, 0, 0.3, 0, 0xfff4c0, { shade: 2.2, sy: 0.6 });
}, { glow: true, ai: 'drift', massMul: 0.6, yoff: 0.3 });

K('t4_solarsat', 'Solar-power array', 'energy', 4.2, (m) => {
  m.box(0.7, 0.5, 0.7, 0, 0.9, 0, FOIL); m.cyl(0.18, 0.28, 0.5, 0, 1.4, 0, SILVER, 6); m.sph(0.3, 0, 1.75, 0, 0xe8e4d8, {}, 6);
  for (const sg of [-1, 1]) { m.box(1.6, 0.05, 2.6, sg * 1.5, 0.9, 0, PANEL, {}); m.box(1.5, 0.06, 0.12, sg * 1.5, 0.9, 0, 0x8aa8ff, { shade: 1.1 }); m.box(0.08, 0.5, 0.08, sg * 0.72, 0.9, 0, GREY); }
  m.cone(0.4, 0.4, 0, 0.3, 0, 0xc0c4cc, 6, { rx: Math.PI });
}, { massMul: 0.25, yoff: 0.6 });

// the finale: unlit HDR star. Granulation + a few dark spots; bloom does the rest. (corona / rays are camera-facing halos of the SpaceWorld)
K('t4_sun', 'The Sun', 'energy', 33, (m) => {
  const a = lin(0xff9020, 1.9), b = lin(0xffd860, 2.4), c = lin(0xffffff, 2.8), spot = lin(0x8a2a08, 1.0), o = mk3();
  paintSphere(m, 16.5, 0, 16.5, 0, (nx, ny, nz) => {
    const g = fbm3(nx * 5.5 + 3, ny * 5.5, nz * 5.5, 3, 91), s = fbm3(nx * 2.2 + 9, ny * 2.2, nz * 2.2, 2, 93);
    mix3(a, b, sm(0.35, 0.75, g), o); mix3(o, c, sm(0.8, 0.95, g) * 0.6, o); mix3(o, spot, sm(0.7, 0.8, s) * 0.8, o); return o;
  }, { w: 24, h: 16 });
}, { glow: true, massMul: 5.5, yoff: 0 });

// ---------------------------------------------------------------------------------------------------------------------------------------------
// structure
// ---------------------------------------------------------------------------------------------------------------------------------------------
K('t4_cubesat', 'Cubesat', 'structure', 0.3, (m) => {
  m.box(0.14, 0.14, 0.2, 0, 0.12, 0, 0xc8ccd4); m.box(0.17, 0.05, 0.1, 0, 0.12, 0.02, GOLD);
  for (const sg of [-1, 1]) m.box(0.16, 0.01, 0.2, sg * 0.15, 0.12, 0, PANEL2);
  m.cyl(0.005, 0.005, 0.12, 0.05, 0.25, -0.06, SILVER, 4);
}, { ai: 'drift', massMul: 0.5, yoff: 0.1 });

K('t4_sat', 'Satellite', 'structure', 1.6, (m) => {
  m.box(0.5, 0.45, 0.6, 0, 0.5, 0, FOIL); m.box(0.52, 0.06, 0.62, 0, 0.77, 0, 0xe8e4d8); m.cyl(0.04, 0.04, 0.35, 0, 0.78, -0.4, SILVER, 5, { rx: Math.PI / 2 });
  for (const sg of [-1, 1]) { m.box(0.7, 0.03, 0.7, sg * 0.82, 0.5, 0, PANEL); m.box(0.66, 0.035, 0.05, sg * 0.82, 0.5, 0, 0x90b0ff); m.cyl(0.02, 0.02, 0.3, sg * 0.4, 0.5, 0, SILVER, 4, { rz: Math.PI / 2 }); }
  m.cone(0.2, 0.24, 0, 0.5, 0.45, 0xdadde2, 8, { rx: Math.PI / 2 }); m.cyl(0.02, 0.02, 0.2, 0, 0.5, 0.58, DARK, 4, { rx: Math.PI / 2 });
}, { ai: 'drift', massMul: 0.35, yoff: 0.3 });

K('t4_telescope', 'Space telescope', 'structure', 4.2, (m) => {
  m.cyl(0.6, 0.6, 2.4, 0, 1.8, 0, 0xd6dae0, 10, { rx: Math.PI / 2 }); m.cyl(0.72, 0.72, 0.5, 0, 1.8, 1.3, 0x3a3f4a, 10, { rx: Math.PI / 2 });
  m.cyl(0.55, 0.3, 0.3, 0, 1.8, -1.3, GOLD, 10, { rx: Math.PI / 2 }); m.cyl(0.5, 0.5, 0.05, 0, 1.8, 1.55, 0xf0d070, 10, { rx: Math.PI / 2, shade: 1.1 });
  for (const sg of [-1, 1]) { m.box(1.3, 0.04, 1.2, sg * 1.45, 1.8, -0.2, PANEL); m.cyl(0.03, 0.03, 0.8, sg * 0.75, 1.8, -0.2, SILVER, 4, { rz: Math.PI / 2 }); }
  m.box(0.8, 0.9, 0.7, 0, 0.7, -0.5, 0xa8aeb8); m.cyl(0.03, 0.03, 0.8, 0, 0.35, -0.5, GREY, 4);
}, { ai: 'drift', massMul: 0.25, yoff: 0.8 });

K('t4_station', 'Space station', 'structure', 9, (m) => {
  m.cyl(0.5, 0.5, 5.6, 0, 1.8, 0, 0xe0e2e6, 8, { rx: Math.PI / 2 }); m.cyl(0.45, 0.45, 1.5, 0, 1.8, 2.8, 0xc8ccd4, 8, { rx: Math.PI / 2 }); m.cyl(0.62, 0.62, 1.2, 0, 1.8, -2.4, 0xd8d2c0, 8, { rx: Math.PI / 2 });
  m.box(8.4, 0.18, 0.28, 0, 1.8, 0.6, 0xaab0b8);
  for (const sx of [-1, 1]) for (const sz of [0.6, 1.6]) { m.box(2.2, 0.05, 1.3, sx * 3.4, 1.8, sz - 0.6, PANEL2); m.box(2.1, 0.06, 0.05, sx * 3.4, 1.8, sz - 0.6, 0xa8c4ff); }
  m.cyl(0.4, 0.4, 1.4, 0, 2.6, 0.4, 0xdfe3e8, 6); m.cyl(0.4, 0.4, 1.4, 0, 1.0, 0.4, 0xdfe3e8, 6); m.cyl(0.07, 0.07, 0.8, 0, 2.5, -1.6, SILVER, 4);
}, { ai: 'drift', massMul: 0.3, yoff: 0.7 });

K('t4_habring', 'Habitat ring', 'structure', 16, (m) => {
  torus(m, 7.2, 0.95, 0, 4.0, 0, (th) => (Math.floor(th * 16 / TAU) & 1 ? lin(0xd6dae0) : lin(0xb8c0cc)), { na: 20, nt: 5 });
  torus(m, 7.2, 0.5, 0, 4.0, 0, lin(0xffe8a0, 1.3), { na: 20, nt: 4, sy: 1.0, shade: 1.0 });
  m.cyl(1.3, 1.3, 2.8, 0, 4.0, 0, 0xe4e6ea, 8, { rx: Math.PI / 2 }); m.cyl(0.9, 0.9, 1, 0, 4.0, 2.2, 0xaab0b8, 8, { rx: Math.PI / 2 });
  for (let i = 0; i < 4; i++) { const a = i * Math.PI / 2 + 0.4; m.box(0.22, 0.22, 6.2, Math.cos(a) * 3.6, 4.0, Math.sin(a) * 3.6, 0x9aa2ac, { ry: -a + Math.PI / 2 }); }
}, { ai: 'drift', massMul: 0.5, yoff: 0.8 });

K('t4_dyson', 'Dyson panel', 'structure', 12, (m) => {
  const col = [0xd8c070, 0xe8d490, 0xc8a850], P = [[0, 0], [3.4, 0], [-3.4, 0], [1.7, 3], [-1.7, 3], [1.7, -3], [-1.7, -3]];
  P.forEach(([x, z], i) => { m.cyl(2.1, 2.1, 0.16, x, 1.2 + 0.4 * Math.sin(i), z, col[i % 3], 6, { shade: 1.05 }); m.cyl(1.2, 1.2, 0.2, x, 1.2 + 0.4 * Math.sin(i), z, 0xfff2c0, 6, { shade: 1.25 }); });
}, { ai: 'drift', massMul: 0.5, yoff: 0.8 });

K('t4_outpost', 'Mining outpost', 'structure', 6, (m) => {
  potato(m, 2.6, 0, 1.6, 0, 0x6e665c, { seed: 31, jit: 0.22, var: 0.2 });
  m.sph(0.9, 0.3, 3.5, 0.2, 0xe8eaee, {}, 8); m.cyl(0.35, 0.35, 0.9, -1.3, 3.2, 0.8, GOLD, 6); m.box(0.2, 2.6, 0.2, 1.4, 3.7, -0.7, 0xd2a040); m.box(1.4, 0.2, 0.2, 1.0, 5.0, -0.7, 0xd2a040); m.cone(0.4, 0.8, 1.4, 2.0, -0.7, 0x8a8e96, 5, { rx: Math.PI });
  m.box(0.5, 0.12, 0.9, -2.0, 2.0, -1.0, PANEL2, { rz: 0.5 });
}, { massMul: 0.5 });

// ---------------------------------------------------------------------------------------------------------------------------------------------
// vehicle (front = +z)
// ---------------------------------------------------------------------------------------------------------------------------------------------
K('t4_probe', 'Space probe', 'vehicle', 1.2, (m) => {
  m.cyl(0.5, 0.05, 0.28, 0, 0.5, 0.35, 0xf0f2f4, 12, { rx: Math.PI / 2 }); m.box(0.34, 0.3, 0.34, 0, 0.5, -0.05, GOLD); m.cyl(0.015, 0.015, 0.9, 0.1, 0.5, -0.55, SILVER, 4, { rx: Math.PI / 2 });
  m.box(0.1, 0.1, 0.5, -0.45, 0.5, -0.1, 0x9aa0a8, { rz: 0 }); m.sph(0.07, -0.45, 0.5, -0.38, 0xffd060, {}, 5); m.cyl(0.02, 0.02, 0.4, 0.3, 0.5, -0.3, SILVER, 4, { rz: Math.PI / 2 }); m.sph(0.05, 0.5, 0.5, -0.3, 0x707880, {}, 5);
}, { ai: 'drift', massMul: 0.3, yoff: 0.3 });

K('t4_lander', 'Lunar lander', 'vehicle', 2.4, (m) => {
  m.ico(0.9, 0, 1.25, 0, 0xd6c070, { sy: 0.8, shade: 1.0 }); m.box(0.8, 0.5, 0.8, 0, 0.55, 0, 0xe8e0c0); m.cyl(0.35, 0.5, 0.25, 0, 0.2, 0, 0x6a6e76, 6);
  for (let i = 0; i < 4; i++) { const a = i * Math.PI / 2 + Math.PI / 4, x = Math.cos(a), z = Math.sin(a); m.cyl(0.04, 0.04, 1.3, x * 0.8, 0.55, z * 0.8, 0xc0c4c8, 4, { rz: -x * 0.5, rx: z * 0.5 }); m.cyl(0.22, 0.22, 0.05, x * 1.12, 0.03, z * 1.12, 0x9aa0a8, 6); }
  m.box(0.3, 0.3, 0.1, 0, 1.65, 0.7, 0x3a3e46); m.cyl(0.02, 0.02, 0.5, 0.4, 2.0, 0, SILVER, 4);
}, { ai: 'drift', massMul: 0.25, yoff: 0.2 });

K('t4_rocket', 'Rocket', 'vehicle', 4.2, (m) => {
  m.cyl(0.38, 0.4, 2.6, 0, 0.6, -0.2, 0xf0f0f2, 8, { rx: Math.PI / 2 }); m.cone(0.38, 1.1, 0, 0.6, 1.65, 0xd83a30, 8, { rx: Math.PI / 2 }); m.cyl(0.4, 0.4, 0.4, 0, 0.6, 0.9, 0xd83a30, 8, { rx: Math.PI / 2 });
  for (let i = 0; i < 4; i++) { const a = i * Math.PI / 2; m.box(0.06, 0.7, 0.7, Math.cos(a) * 0.5, 0.6 + Math.sin(a) * 0.5, -1.2, 0xd83a30, { rz: a }); }
  m.cyl(0.3, 0.2, 0.35, 0, 0.6, -1.65, 0x4a4e56, 8, { rx: Math.PI / 2 }); m.sph(0.14, 0, 0.7, 0.55, 0x3a6ab0, {}, 6);
}, { ai: 'drift', massMul: 0.25, yoff: 0.7 });

K('t4_shuttle', 'Shuttle', 'vehicle', 8, (m) => {
  m.cyl(0.8, 0.95, 5.6, 0, 1.4, 0, 0xf0f0f0, 8, { rx: Math.PI / 2 }); m.cone(0.8, 1.6, 0, 1.4, 3.6, 0x2a2e36, 8, { rx: Math.PI / 2 }); m.cyl(0.85, 0.85, 1.7, 0, 1.52, -0.4, 0xe6e6e6, 8, { rx: Math.PI / 2, sy: 0.82 });
  for (const sg of [-1, 1]) { m.box(2.8, 0.14, 2.8, sg * 1.9, 1.15, -1.3, 0xe4e4e4, { ry: sg * 0.5 }); m.box(2.2, 0.16, 1.2, sg * 1.7, 1.18, -2.1, 0x2a2e36, { ry: sg * 0.4 }); }
  m.box(0.14, 1.6, 1.4, 0, 2.4, -2.2, 0xe8e8e8, { rx: -0.3 }); for (const sx of [-0.4, 0, 0.4]) m.cyl(0.2, 0.28, 0.5, sx, 1.1 + (sx ? 0.0 : 0.3), -3.0, 0x4a4e56, 6, { rx: Math.PI / 2 });
}, { ai: 'drift', massMul: 0.3, yoff: 0.8 });

K('t4_freighter', 'Freighter', 'vehicle', 16, (m) => {
  m.box(2.6, 1.5, 12, 0, 1.2, 0, 0x586272); m.box(2.8, 2.2, 2.2, 0, 2.7, -4.6, 0xd8dce2); m.box(2.9, 0.4, 1.2, 0, 3.6, -4.6, 0x2a4a6a); m.cone(1.3, 2.4, 0, 1.2, 7.2, 0x586272, 4, { rx: Math.PI / 2, ry: Math.PI / 4 });
  const C = [0xc83a2a, 0x2a6ac8, 0xe0a82a, 0x3a9a58, 0xe8e8e8, 0xc86a2a];
  for (let i = 0; i < 6; i++) for (const sx of [-0.65, 0.65]) m.box(1.1, 1.2, 1.5, sx, 2.55, 0.6 + (i - 2.5) * 1.55 - 0.7, C[(i * 2 + (sx > 0 ? 1 : 0)) % 6]);
  for (const sx of [-0.8, 0, 0.8]) m.cyl(0.42, 0.55, 0.9, sx, 1.2, -6.4, 0x3a3e46, 6, { rx: Math.PI / 2 }); m.box(3.4, 0.15, 0.6, 0, 1.2, -1.6, GREY);
}, { ai: 'drift', massMul: 0.4, yoff: 1.0 });

// ---------------------------------------------------------------------------------------------------------------------------------------------
// life
// ---------------------------------------------------------------------------------------------------------------------------------------------
K('t4_astro', 'Astronaut', 'life', 0.5, (m) => {
  m.box(0.17, 0.22, 0.11, 0, 0.38, 0, 0xf0f0f2); m.box(0.19, 0.2, 0.09, 0, 0.38, -0.09, 0xd2d6dc); m.sph(0.085, 0, 0.58, 0.01, 0xf2f2f4, {}, 7); m.sph(0.065, 0, 0.58, 0.07, 0xe0a830, { sz: 0.6, shade: 1.1 }, 6);
  for (const sg of [-1, 1]) { m.box(0.06, 0.2, 0.07, sg * 0.14, 0.38, 0.05, 0xe8e8ea, { rx: -0.9 }); m.box(0.07, 0.2, 0.08, sg * 0.05, 0.16, 0.06, 0xe8e8ea, { rx: -0.3 }); }
  m.box(0.04, 0.04, 0.12, 0, 0.1, 0.1, 0xc84a3a);
}, { ai: 'drift', massMul: 0.5, yoff: 0.3 });

K('t4_ufo', 'Flying saucer', 'life', 3, (m) => {
  m.sph(1.5, 0, 0.7, 0, 0x9aa4b0, { sy: 0.28 }, 10); m.sph(0.7, 0, 1.0, 0, 0x7ad8e8, { sy: 0.95, shade: 1.3 }, 8); m.cyl(1.5, 1.5, 0.08, 0, 0.72, 0, 0x586070, 10);
  for (let i = 0; i < 6; i++) { const a = i * Math.PI / 3; m.sph(0.1, Math.cos(a) * 1.25, 0.52, Math.sin(a) * 1.25, 0xffe070, { shade: 1.5 }, 4); }
  m.cyl(0.4, 0.25, 0.25, 0, 0.38, 0, 0x6a7280, 8);
}, { ai: 'drift', massMul: 0.3, yoff: 0.6 });

K('t4_whale', 'Space whale', 'life', 14, (m) => {
  const B = 0x4a58b8, B2 = 0x6a78d8, BELLY = 0xd8d8f4;
  m.sph(2.4, 0, 3.4, 1.8, B, { sz: 1.9, sy: 0.95 }, 8); m.sph(2.2, 0, 3.3, -2.4, B2, { sz: 1.5, sy: 0.9 }, 8); m.sph(1.4, 0, 3.0, -5.2, B, { sz: 1.5, sy: 0.8 }, 7); m.sph(0.8, 0, 3.0, -6.8, B2, { sz: 1.6, sy: 0.7 }, 6);
  m.sph(1.9, 0, 2.5, 2.2, BELLY, { sz: 1.7, sy: 0.55, shade: 1.0 }, 7); m.box(3.8, 0.25, 1.4, 0, 3.4, -7.8, B2, { ry: 0 }); m.box(1.6, 0.25, 1.1, 1.9, 3.4, -7.6, B2, { ry: -0.5 }); m.box(1.6, 0.25, 1.1, -1.9, 3.4, -7.6, B2, { ry: 0.5 });
  for (const sg of [-1, 1]) { m.box(0.2, 0.8, 2.0, sg * 2.3, 2.4, 0.6, B2, { rz: sg * 0.9 }); m.sph(0.16, sg * 1.3, 4.1, 3.6, 0xffe8a0, { shade: 1.4 }, 4); }
  for (let i = 0; i < 5; i++) m.sph(0.14, (i % 2 ? 0.7 : -0.7), 4.5, 0.8 - i * 1.1, 0x9ad0ff, { shade: 1.5 }, 4);
}, { ai: 'drift', massMul: 0.5, yoff: 0.5 });

K('t4_cow', 'Cosmic cow', 'life', 1.8, (m) => {
  m.box(0.7, 0.62, 1.2, 0, 0.7, 0, 0xf4f2ee); m.box(0.72, 0.4, 0.5, 0, 0.78, -0.2, 0x2a2a2e); m.box(0.4, 0.42, 0.5, 0.2, 0.7, 0.4, 0x2a2a2e);
  m.box(0.4, 0.4, 0.46, 0, 0.9, 0.8, 0xf4f2ee); m.box(0.3, 0.2, 0.2, 0, 0.8, 1.1, 0xe8b0b0); for (const sg of [-1, 1]) { m.cone(0.05, 0.2, sg * 0.15, 1.18, 0.78, 0xe8e0c0, 4, { rz: -sg * 0.3 }); m.sph(0.07, sg * 0.18, 0.95, 0.9, 0x1a1a1a, {}, 4); }
  for (const [x, z] of [[-0.22, 0.4], [0.22, 0.4], [-0.22, -0.4], [0.22, -0.4]]) m.box(0.12, 0.5, 0.12, x, 0.32, z, 0xf0eeea, { rz: x * 0.4, rx: z * 0.2 });
  m.box(0.3, 0.34, 0.18, 0, 0.95, -0.38, 0x8a94a2); m.cyl(0.07, 0.07, 0.22, -0.1, 0.65, -0.45, 0x586070, 5); m.cyl(0.07, 0.07, 0.22, 0.1, 0.65, -0.45, 0x586070, 5); m.sph(0.05, 0, 0.52, -0.46, 0xff9a40, { shade: 1.8 }, 4);   // a jetpack
}, { ai: 'drift', massMul: 0.35, yoff: 0.5 });

// ---------------------------------------------------------------------------------------------------------------------------------------------
// military (their DRIFT.hostile shoots the hero once it is big enough to matter)
// ---------------------------------------------------------------------------------------------------------------------------------------------
K('t4_drone', 'Combat drone', 'military', 0.9, (m) => {
  m.box(0.36, 0.14, 0.7, 0, 0.3, 0, 0x8a94a6); m.cone(0.14, 0.34, 0, 0.3, 0.5, 0xaab4c4, 4, { rx: Math.PI / 2, ry: Math.PI / 4 });
  for (const sg of [-1, 1]) { m.box(0.5, 0.04, 0.34, sg * 0.4, 0.3, -0.12, 0x9aa4b6, { ry: sg * 0.4 }); m.cyl(0.03, 0.03, 0.34, sg * 0.15, 0.32, 0.3, 0x4a505c, 4, { rx: Math.PI / 2 }); m.sph(0.05, sg * 0.15, 0.4, -0.3, 0xff5a4a, { shade: 1.5 }, 4); }
}, { ai: 'drift', massMul: 0.3, yoff: 0.25 });

K('t4_gunboat', 'Gunboat', 'military', 4, (m) => {
  m.box(0.9, 0.55, 3.2, 0, 0.7, 0, 0x98a2b4); m.cone(0.45, 1.3, 0, 0.7, 2.2, 0xb0bace, 4, { rx: Math.PI / 2, ry: Math.PI / 4 }); m.box(0.5, 0.45, 0.9, 0, 1.2, -0.4, 0xc0cadc);
  for (const sg of [-1, 1]) { m.box(1.1, 0.07, 1.0, sg * 0.95, 0.7, -1.0, 0x8a94a6, { ry: sg * 0.3 }); m.cyl(0.07, 0.07, 1.4, sg * 0.3, 0.95, 1.3, 0x4a505c, 5, { rx: Math.PI / 2 }); m.cyl(0.22, 0.3, 0.4, sg * 0.3, 0.6, -1.7, 0x5a6070, 6, { rx: Math.PI / 2 }); m.sph(0.1, sg * 0.3, 0.6, -1.95, 0xff8a40, { shade: 1.6 }, 4); }
  m.box(0.06, 0.5, 0.6, 0, 1.25, -1.2, 0xc4cedc);
}, { ai: 'drift', massMul: 0.3, yoff: 0.5 });

K('t4_cruiser', 'Cruiser', 'military', 11, (m) => {
  m.box(2.4, 1.1, 9, 0, 1.2, 0, 0x92a0b4); m.cone(1.2, 3.2, 0, 1.2, 5.9, 0xaab6cc, 4, { rx: Math.PI / 2, ry: Math.PI / 4 }); m.box(1.2, 1.5, 2.4, 0, 2.4, -1.6, 0x7a8494); m.box(1.5, 0.35, 1.0, 0, 3.3, -1.6, 0x3a5a8a);
  for (const sg of [-1, 1]) { m.box(2.6, 0.14, 2.8, sg * 2.0, 1.1, -1.4, 0x8290a6, { ry: sg * 0.35 }); m.cyl(0.14, 0.14, 2.4, sg * 0.5, 2.0, 2.6, 0x3a404c, 5, { rx: Math.PI / 2 }); m.cyl(0.5, 0.65, 0.7, sg * 0.8, 1.1, -4.8, 0x4a505c, 6, { rx: Math.PI / 2 }); m.sph(0.3, sg * 0.8, 1.1, -5.2, 0xff8a40, { shade: 1.7 }, 5); }
  m.cyl(0.5, 0.6, 0.45, 0, 1.9, 1.6, 0x6a7486, 6); m.cyl(0.12, 0.12, 1.4, 0, 2.2, 2.3, 0x3a404c, 5, { rx: Math.PI / 2 });
}, { ai: 'drift', massMul: 0.4, yoff: 1.0 });

K('t4_missile', 'Missile platform', 'military', 6, (m) => {
  m.cyl(2.2, 2.4, 0.7, 0, 0.55, 0, 0x8a94a6, 8); m.cyl(1.2, 1.4, 0.5, 0, 1.1, 0, 0xaab6cc, 8);
  for (let i = 0; i < 4; i++) { const a = i * Math.PI / 2 + Math.PI / 4, x = Math.cos(a) * 0.9, z = Math.sin(a) * 0.9; m.cyl(0.26, 0.26, 2.4, x, 2.4, z, 0xd8dce2, 6, { rx: -z * 0.25, rz: x * 0.25 }); m.cone(0.26, 0.7, x * 1.12, 3.95, z * 1.12, 0xd8402e, 6, { rx: -z * 0.25, rz: x * 0.25 }); }
  m.cyl(0.05, 0.05, 1.4, 0, 2.2, 0, GREY, 4); m.cyl(0.6, 0.1, 0.18, 0, 3.2, 0.5, 0xc4cedc, 8, { rx: 0.5 }); m.box(0.25, 0.18, 0.25, 1.9, 0.85, 0.6, 0xff5a4a, { shade: 1.3 });
}, { ai: 'drift', massMul: 0.3 });

K('t4_fortress', 'Orbital fortress', 'military', 22, (m) => {
  m.cyl(7.5, 8.2, 4.5, 0, 3.4, 0, 0x8a94a6, 6); m.cyl(5.5, 7.4, 2.2, 0, 6.8, 0, 0xaab6cc, 6); m.cyl(3.4, 3.4, 3, 0, 9.2, 0, 0x7a8494, 6);
  m.cone(1.6, 3.4, 0, 12.4, 0, 0xc4cedc, 6);
  for (let i = 0; i < 6; i++) { const a = i * Math.PI / 3 + Math.PI / 6, x = Math.cos(a), z = Math.sin(a); m.box(1.1, 3.4, 1.1, x * 8.4, 3.4, z * 8.4, 0x6a7486, { ry: -a }); m.cyl(0.35, 0.35, 3.0, x * 8.6, 5.9, z * 8.6, 0x3a404c, 5, { rx: z * 0.9, rz: -x * 0.9 }); m.sph(0.35, x * 7.8, 1.6, z * 7.8, 0xff7a40, { shade: 1.6 }, 4); }
  m.cyl(8.9, 8.9, 0.3, 0, 2.2, 0, 0x4a505c, 6);
}, { ai: 'drift', massMul: 0.5, yoff: 0.5 });

export const T4_KEYS = { planets: ['t4_mercury', 't4_venus', 't4_earth', 't4_mars', 't4_jupiter', 't4_saturn', 't4_uranus', 't4_neptune'] };
