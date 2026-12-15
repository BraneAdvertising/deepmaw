// T5 COSMOS - kind models. Every kind is def()'d with { tier: 5 } (joins KIND_LIST only while the cosmos is the active tier).
// Conventions (see t1_models.js): local metres at the kind's nominal `size`, standing on y = 0, front = +z; `size` is what the eat test / supply maths use.
// Almost everything glows (unlit shared glow material, HDR vertex colours > 1 bloom); the few "solid" kinds (dust, ships, drones, stations) are lit by the camera-following headlamp + coloured rim light.
// Category map (the six abilities of the hero count eaten things by category; all six are fed here):
//   energy   : stars, giants, binaries, pulsars, magnetars, supernova remnants, black holes (accretion disc), quasars
//   nature   : stardust, nebula puffs, dark clouds, star clusters, planetary nebulae, stellar nurseries
//   structure: beacons, warp gates, Dyson spheres, ringworlds; galaxies of every kind, galaxy clusters, supercluster nodes and THE UNIVERSE (the large-scale structure of the tier)
//   vehicle  : light sails, ship swarms, generation arks, solar clippers
//   life     : plasma koi, void jellies, star whales, cosmic serpents
//   military : sentinel drones, armadas, dreadnoughts, ring stations that shoot (DRIFT.hostile in spaceplace.js, only at a hero worth shooting at)
// Spinning things (pulsar beams, black-hole discs, galaxies ...) are turned by tierDef.tierTick (t5_cosmos.js SPIN table), nothing here animates by itself.
import { def, TAU, KINDS } from './kit.js';
import { lin, mixc, mul3, vnoise, fbm3, hash1, paintIco, annulus, torus, ribbon, tetra, dots, taper, galaxy, emit } from './spacegeo.js';

const K = (key, label, cat, size, build, o = {}) => def(key, cat, build, { tier: 5, name: label, size, ...o });
const clamp01 = (v) => (v < 0 ? 0 : v > 1 ? 1 : v);
const sm = (a, b, v) => { const t = clamp01((v - a) / (b - a)); return t * t * (3 - 2 * t); };
const PI = Math.PI, tmp = [0, 0, 0];
const STAR_TINT = [0xffffff, 0xfff0d0, 0xffc890, 0xff9a78, 0xb8d0ff, 0x98b8ff];
const blob = (m, r, x, y, z, c, o = {}) => paintIco(m, r, x, y, z, () => c, { detail: 0, ...o });   // flat-coloured lumpy ball (20 triangles)
const NEB_TINT = [0xffffff, 0xffb8e8, 0xa8d8ff, 0xffd898, 0xb8ffd8, 0xd0b0ff];

// ---------------------------------------------------------------------------------------------------------------------------------------------
// energy: stars and their corpses
// ---------------------------------------------------------------------------------------------------------------------------------------------
K('t5_star', 'Star', 'energy', 1.0, (m) => {
  const core = lin(0xffffff, 2.1), hot = lin(0xfff4dc, 1.1), cold = lin(0x90a8ff, 0.08), L = 0.7, cy = 0.8;
  paintIco(m, 0.26, 0, cy, 0, () => core, { detail: 1 });
  const sp = (pts, up) => ribbon(m, pts, (t) => 0.14 * (1 - Math.abs(2 * t - 1)) + 0.004, (t) => mixc(hot, cold, Math.pow(Math.abs(2 * t - 1), 0.8)), { up });   // four-point sparkle
  sp([[0, cy - L, 0], [0, cy, 0], [0, cy + L, 0]], [1, 0, 0]); sp([[0, cy - L, 0], [0, cy, 0], [0, cy + L, 0]], [0, 0, 1]);
  sp([[-L, cy, 0], [0, cy, 0], [L, cy, 0]], [0, 1, 0]); sp([[0, cy, -L], [0, cy, 0], [0, cy, L]], [0, 1, 0]);
}, { glow: true, tint: STAR_TINT, massMul: 1 });

K('t5_giant', 'Giant star', 'energy', 6, (m) => {
  const w = lin(0xffffff, 1.5), sp = lin(0xffe8c0, 2.3), dk = lin(0xb08060, 0.8), o = [0, 0, 0];
  paintIco(m, 3.0, 0, 3.05, 0, (nx, ny, nz) => { const f = fbm3(nx * 3 + 4, ny * 3, nz * 3 - 2, 3, 91), g = fbm3(nx * 7, ny * 7 + 5, nz * 7, 2, 93); mixc(dk, w, sm(0.3, 0.6, f), o); return mixc(o, sp, sm(0.6, 0.8, g) * 0.8, o); }, { detail: 2 });
  const L = 4.4; for (const a of [0, PI / 2]) ribbon(m, [[Math.cos(a) * -L, 3.05, Math.sin(a) * -L], [0, 3.05, 0], [Math.cos(a) * L, 3.05, Math.sin(a) * L]], (t) => 0.8 * (1 - Math.abs(2 * t - 1)) + 0.02, (t) => mul3(lin(0xffe0b0, 1.2), Math.pow(1 - Math.abs(2 * t - 1), 1.4) * 0.8 + 0.05, tmp), { up: [0, 1, 0] });
}, { glow: true, tint: [0xffa070, 0xff7a5a, 0xa8c4ff, 0xffe0a0, 0xffc890], massMul: 1 });

K('t5_binary', 'Binary star', 'energy', 5, (m) => {
  const a = lin(0xe8f0ff, 3.0), b = lin(0xff9a50, 2.4), gas = lin(0xffd890, 1.5), fade = lin(0xb04020, 0.15);
  paintIco(m, 1.3, -1.35, 1.45, 0, () => a, { detail: 1 }); paintIco(m, 0.85, 1.75, 1.45, 0, () => b, { detail: 1 });
  const pts = []; for (let i = 0; i <= 6; i++) { const t = i / 6; pts.push([1.75 - 3.1 * t, 1.45 + 0.55 * Math.sin(t * PI) * 0.9, 0.9 * Math.sin(t * PI)]); }
  ribbon(m, pts, (t) => 0.5 * Math.sin(t * PI) + 0.06, (t) => mixc(gas, fade, t), { up: [0, 1, 0] });                                                         // the gas stream from the small star onto the big one
  annulus(m, 1.6, 2.1, 1.45, (t) => mul3(lin(0xffc880, 1.1), 1 - t, tmp), { nr: 1, na: 16, cx: -1.35 });
}, { glow: true, tint: [0xffffff, 0xffe0c0, 0xc8d8ff], massMul: 1 });

K('t5_pulsar', 'Pulsar', 'energy', 9, (m) => {
  const cy = 4.5, A = 0.62, sA = Math.sin(A), cA = Math.cos(A), c0 = lin(0xd0ecff, 2.4), c1 = lin(0x3050ff, 0.12);
  paintIco(m, 0.55, 0, cy, 0, () => lin(0xf0f8ff, 3.4), { detail: 1 });
  annulus(m, 0.8, 2.3, cy, (t) => mul3(lin(0x58a8ff, 1.3), Math.pow(1 - t, 1.5), tmp), { nr: 2, na: 20 });                                                           // equatorial glow
  taper(m, [sA * 0.3, cy + cA * 0.3, 0], [sA * 4.3, cy + cA * 4.3, 0], 0.5, 0.04, c0, c1, 6); taper(m, [-sA * 0.3, cy - cA * 0.3, 0], [-sA * 4.3, cy - cA * 4.3, 0], 0.5, 0.04, c0, c1, 6);   // the two beams (the spin of the entity sweeps them round)
}, { glow: true, tint: [0xffffff, 0xc8f0ff, 0xe0d0ff], massMul: 1 });

K('t5_magnetar', 'Magnetar', 'energy', 16, (m) => {
  const cy = 8.4, f = lin(0xff60d8, 1.7);
  paintIco(m, 1.25, 0, cy, 0, () => lin(0xffe8ff, 3.2), { detail: 1 });
  for (let k = 0; k < 3; k++) torus(m, 5.4, 0.17, 0, cy, 0, f, { na: 20, nt: 4, rx: PI / 2, ry: k * PI / 3 });                                                           // dipole field loops
  taper(m, [0, cy + 1, 0], [0, cy + 5.2, 0], 0.4, 0.03, lin(0xffb0f0, 2), lin(0x802080, 0.1), 5); taper(m, [0, cy - 1, 0], [0, cy - 5.2, 0], 0.4, 0.03, lin(0xffb0f0, 2), lin(0x802080, 0.1), 5);
}, { glow: true, tint: [0xffffff, 0xc0e0ff, 0xffd0a0], massMul: 1 });

K('t5_remnant', 'Supernova remnant', 'energy', 12, (m) => {
  const cols = [lin(0xff7a3a, 1.5), lin(0x38e0d0, 1.3), lin(0xff4aa0, 1.4), lin(0xffd060, 1.5)];
  for (let i = 0; i < 9; i++) { const a = TAU * i / 9 + hash1(i) * 0.6, e = 0.35 + 0.65 * hash1(i * 3 + 1), r = 3.4 * e + 1.6, y = 4.6 + (hash1(i * 5 + 2) - 0.5) * 3.6; blob(m, 1.5 + 1.1 * hash1(i * 7), Math.cos(a) * r, y, Math.sin(a) * r, cols[i % 4], { rx: i, ry: i * 1.7, oy: 0.8 }); }
  paintIco(m, 1.8, 0, 4.6, 0, () => lin(0xfff0d0, 3.0), { detail: 1 });
}, { glow: true, tint: [0xffffff, 0xffd8c0, 0xc8e8ff], massMul: 0.8 });

K('t5_blackhole', 'Black hole', 'energy', 14, (m) => {
  const R0 = 2.4, cy = 5.2, hot = lin(0xfff0d0, 2.5), mid = lin(0xffa040, 1.4), cool = lin(0xc03a18, 0.6), dim = lin(0x300a20, 0.1), t2 = [0, 0, 0];
  paintIco(m, R0, 0, cy, 0, () => [0, 0, 0], { detail: 1 });                                                                                                   // the horizon: pure black
  torus(m, R0 * 1.1, 0.13, 0, cy, 0, lin(0xfff4e0, 2.8), { na: 16, nt: 3 });                                                                                   // photon ring
  annulus(m, R0 * 1.25, 7.0, cy, (t, th) => { const k = 0.45 + 0.55 * Math.cos(th - 1.0), c = t < 0.25 ? mixc(hot, mid, t / 0.25, t2) : t < 0.6 ? mixc(mid, cool, (t - 0.25) / 0.35, t2) : mixc(cool, dim, (t - 0.6) / 0.4, t2); return mul3(c, 0.4 + 0.6 * k, t2); }, { nr: 3, na: 20 });   // one side brighter (Doppler)
  taper(m, [0, cy + R0, 0], [0, cy + R0 + 5.2, 0], 0.3, 0.03, lin(0xb0d4ff, 2.0), lin(0x2040a0, 0.1), 5); taper(m, [0, cy - R0, 0], [0, cy - R0 - 2.4, 0], 0.3, 0.03, lin(0xb0d4ff, 2.0), lin(0x2040a0, 0.1), 5);
}, { glow: true, tint: [0xffffff, 0xffd8b8, 0xd0e0ff], massMul: 0.6 });

K('t5_quasar', 'Quasar', 'energy', 26, (m) => {
  const cy = 9.5, c0 = lin(0xd8ecff, 2.6), c1 = lin(0x2848d8, 0.1), t2 = [0, 0, 0];
  paintIco(m, 2.6, 0, cy, 0, () => lin(0xffffff, 2.8), { detail: 1 });
  annulus(m, 3.2, 12.0, cy, (t, th) => mul3(mixc(lin(0xe0f0ff, 2.0), lin(0x3a58e0, 0.15), Math.pow(t, 0.6), t2), 0.65 + 0.35 * Math.cos(th * 2 + 1), t2), { nr: 4, na: 30 });
  taper(m, [0, cy + 2, 0], [0, cy + 12.5, 0], 1.1, 0.06, c0, c1, 6); taper(m, [0, cy - 2, 0], [0, cy - 7.4, 0], 1.1, 0.06, c0, c1, 6);                              // the jets
}, { glow: true, tint: [0xffffff, 0xd8e0ff, 0xffe0e8], massMul: 0.5 });

// ---------------------------------------------------------------------------------------------------------------------------------------------
// nature: dust, gas, clusters
// ---------------------------------------------------------------------------------------------------------------------------------------------
K('t5_dust', 'Stardust', 'nature', 0.5, (m) => {
  [[0, 0.1, 0, 0.12], [0.15, 0.08, 0.06, 0.09], [-0.13, 0.07, 0.09, 0.09], [0.03, 0.14, -0.13, 0.07], [-0.1, 0.05, -0.1, 0.07]].forEach(([x, y, z, r], i) => m.ico(r, x, y + 0.04, z, [0x7a688c, 0x62507a, 0x9a84a4][i % 3], { rx: i, ry: i * 1.3, sy: 0.8, shade: 0.95 + 0.1 * (i % 3) }));
}, { tint: [0xffffff, 0xe8d0ff, 0xc8c8f0, 0xf0c8d8], massMul: 1.2 });

K('t5_nebula', 'Nebula', 'nature', 6, (m) => {
  const cols = [lin(0xe0409c, 1.15), lin(0x7a3ae8, 1.05), lin(0x28d0e0, 1.0), lin(0xff8a5c, 1.0), lin(0xb058f0, 1.2)], c = [0, 0, 0];
  for (let i = 0; i < 5; i++) {
    const a = TAU * i / 5 + hash1(i + 2), r = 0.3 + 1.7 * hash1(i * 3 + 1), c1 = cols[i % 5], c2 = cols[(i + 2) % 5], big = i < 1, ph = i * 1.7;
    paintIco(m, (big ? 1.5 : 0.95) + 0.5 * hash1(i * 7 + 3), Math.cos(a) * r, 1.1 + 1.3 * hash1(i * 5 + 4), Math.sin(a) * r, (nx, ny, nz) => mul3(mixc(c1, c2, 0.5 + 0.5 * Math.sin(nx * 3.1 + ny * 2.3 + nz * 1.7 + ph), c), 0.55 + 0.75 * (0.5 + 0.5 * Math.sin(nx * 2.2 - ny * 3.4 + nz * 2.6 + ph * 1.3)), c), { detail: big ? 1 : 0, rx: i * 0.9, ry: i * 1.3, oy: 0.72 });
  }
  paintIco(m, 0.45, 0.2, 1.5, 0.1, () => lin(0xffffff, 2.6), { detail: 0 });
}, { glow: true, tint: NEB_TINT, massMul: 1 });

K('t5_dark', 'Dark cloud', 'nature', 5, (m) => {
  [[0, 1.4, 0, 1.5], [1.5, 1.2, 0.5, 1.1], [-1.4, 1.1, 0.7, 1.15], [0.3, 1.8, -1.3, 1.0], [-0.6, 1.0, -1.2, 0.9], [1.0, 1.0, -1.2, 0.8]].forEach(([x, y, z, r], i) => m.ico(r, x, y, z, [0x4a3860, 0x3a2a50, 0x5a4470][i % 3], { rx: i, ry: i * 1.1, sy: 0.75, shade: 1 }));
}, { tint: [0xffffff, 0xd8b8e8, 0xb8c0e8, 0xe8c0b8], massMul: 1.1 });

K('t5_cluster', 'Star cluster', 'nature', 8, (m) => {
  const cols = [lin(0xffffff, 2.8), lin(0xaac8ff, 2.4), lin(0xffe0a0, 2.4), lin(0xffb890, 2.2)];
  dots(m, 34, 3.6, 0.2, cols, { cy: 4.1, pow: 0.6, seed: 3 }); paintIco(m, 0.55, 0, 4.1, 0, () => lin(0xfff4e0, 3.0), { detail: 0 });
}, { glow: true, tint: [0xffffff, 0xd8e4ff, 0xffe8d0], massMul: 1 });

K('t5_planetary', 'Planetary nebula', 'nature', 9, (m) => {
  const cy = 4.0, lobe = lin(0xff8c30, 1.5);
  torus(m, 2.9, 0.62, 0, cy, 0, lin(0x30d8c8, 1.3), { na: 16, nt: 4, sy: 0.9 });
  blob(m, 1.5, 0, cy + 2.2, 0, lobe, { sy: 1.5, sx: 0.8, sz: 0.8 }); blob(m, 1.5, 0, cy - 2.0, 0, lobe, { sy: 1.5, sx: 0.8, sz: 0.8 });
  paintIco(m, 0.55, 0, cy, 0, () => lin(0xd8f0ff, 3.4), { detail: 1 });
}, { glow: true, tint: [0xffffff, 0xffc8e0, 0xd0e8ff], massMul: 0.9 });

K('t5_nursery', 'Stellar nursery', 'nature', 12, (m) => {
  const pil = [[-2.8, 6.0, 1.9, 0xb0643e], [0.6, 4.4, 1.7, 0xc07848], [3.2, 3.2, 1.5, 0xa65c40]], tip = lin(0xfff0c8, 3.2), tmpc = [0, 0, 0];
  pil.forEach(([x, h, r, c], i) => {
    m.cyl(r * 0.62, r, h * 0.62, x, h * 0.31, i * 0.4 - 0.4, c, 7, { shade: 1.05 }); m.cone(r * 0.64, h * 0.5, x, h * 0.62 + h * 0.25 - 0.05, i * 0.4 - 0.4, 0xe49860, 7, { shade: 1.25 });
    paintIco(m, 0.42, x, h * 0.62 + h * 0.5 - 0.1, i * 0.4 - 0.4, () => tip, { detail: 0 });
  });
  annulus(m, 0.1, 5.8, 0.06, (t) => mul3(lin(0xc050a0, 1.0), Math.pow(1 - t, 1.3) * 0.8 + 0.02, tmpc), { nr: 2, na: 20, cy: 0.05 });                                // glowing gas at the foot
}, { glow: true, tint: [0xffffff, 0xd8e8ff, 0xffd0e0], massMul: 1 });

// ---------------------------------------------------------------------------------------------------------------------------------------------
// structure: small devices ... galaxies ... THE UNIVERSE
// ---------------------------------------------------------------------------------------------------------------------------------------------
K('t5_beacon', 'Beacon', 'structure', 0.8, (m) => {
  m.cone(0.15, 0.46, 0, 0.5, 0, 0xffd060, 5, { shade: 1.5 }); m.cone(0.15, 0.4, 0, 0.19, 0, 0xc8a040, 5, { rx: PI, shade: 1.1 }); paintIco(m, 0.1, 0, 0.78, 0, () => lin(0xffffff, 3.2), { detail: 0 });
}, { glow: true, tint: [0xffffff, 0xa8d8ff, 0xffa8c8], massMul: 1 });

K('t5_gate', 'Warp gate', 'structure', 6, (m) => {
  const cy = 3.2, sw = lin(0xff58d8, 1.5), cy2 = lin(0x40d8ff, 1.5), t2 = [0, 0, 0];
  torus(m, 2.6, 0.3, 0, cy, 0, lin(0xd8e4ff, 1.5), { na: 20, nt: 4, rx: PI / 2 });
  annulus(m, 0.15, 2.35, 0, (t, th) => mul3(mixc(sw, cy2, 0.5 + 0.5 * Math.sin(th * 3 + t * 7), t2), 0.45 + 0.8 * t, t2), { nr: 3, na: 18, cy, rx: PI / 2 });                // the swirl in the gate
  m.box(0.5, 0.9, 0.5, 2.9, 0.45, 0, 0x8a94a8, { shade: 1.0 }); m.box(0.5, 0.9, 0.5, -2.9, 0.45, 0, 0x8a94a8, { shade: 1.0 });
}, { glow: true, tint: [0xffffff, 0xffd0a0, 0xb0ffd8], massMul: 0.9 });

K('t5_dyson', 'Dyson sphere', 'structure', 9, (m) => {
  const g = lin(0xd8aa48, 1.0), cy = 4.5;
  paintIco(m, 1.5, 0, cy, 0, () => lin(0xfff0c8, 3.2), { detail: 1 });
  torus(m, 4.0, 0.2, 0, cy, 0, g, { na: 16, nt: 4 }); torus(m, 4.0, 0.2, 0, cy, 0, g, { na: 16, nt: 4, rx: PI / 2 }); torus(m, 4.0, 0.2, 0, cy, 0, g, { na: 16, nt: 4, rx: PI / 2, ry: PI / 2 });
  for (let k = 0; k < 6; k++) { const a = TAU * k / 6; m.box(1.3, 0.12, 1.0, Math.cos(a) * 3.1, cy + Math.sin(a * 2) * 1.6, Math.sin(a) * 3.1, 0x6a8ad0, { ry: -a, shade: 1.1 }); }
}, { glow: true, tint: [0xffffff, 0xd8e8ff, 0xffe0d0], massMul: 0.6 });

K('t5_ringworld', 'Ringworld', 'structure', 24, (m) => {
  const cy = 12.8, R = 10.6, hull = lin(0x6e86b8, 0.95), lit = lin(0x58e0a0, 1.5);
  torus(m, R, 0.8, 0, cy, 0, (th) => (Math.floor(th / TAU * 34) % 3 === 0 ? lit : hull), { na: 34, nt: 5, sy: 2.4, rx: 1.15 });                                 // a wide band, every third panel lit
  paintIco(m, 1.5, 0, cy, 0, () => lin(0xfff0c8, 3.2), { detail: 1 });
}, { glow: true, tint: [0xffffff, 0xd8ffe8, 0xffe0c0], massMul: 0.3 });

// ---- galaxies ----
K('t5_dwarfgal', 'Dwarf galaxy', 'structure', 12, (m) => {
  const cols = [lin(0x9ac0ff, 1.3), lin(0xff9ad0, 1.2), lin(0xc8d8ff, 1.4)];
  for (let i = 0; i < 7; i++) { const a = TAU * i / 7 + hash1(i), r = 0.5 + 3.0 * hash1(i * 3 + 1); blob(m, 0.9 + 1.0 * hash1(i * 5), Math.cos(a) * r, 2.5 + 1.2 * hash1(i * 7), Math.sin(a) * r, cols[i % 3], { rx: i, ry: i * 1.9, oy: 0.7 }); }
  dots(m, 16, 4.0, 0.2, [lin(0xffffff, 3)], { cy: 3.0, flat: 0.5, seed: 5 });
}, { glow: true, tint: [0xffffff, 0xd8e8ff, 0xffd8e8], massMul: 0.8 });

K('t5_elliptical', 'Elliptical galaxy', 'structure', 22, (m) => {
  const warm = lin(0xffc070, 1.5), hot = lin(0xfff0d0, 2.2), cool = lin(0x3a1408, 0.2), o = [0, 0, 0];
  paintIco(m, 11, 0, 6.6, 0, (nx, ny, nz) => {
    const g = fbm3(nx * 6 + 9, ny * 6, nz * 6 - 4, 3, 19), f = Math.pow(Math.max(0, ny), 3.0) + 0.2 * (fbm3(nx * 2.4, ny * 2.4, nz * 2.4, 2, 17) - 0.5);
    mixc(cool, warm, clamp01(f * 1.1), o); mixc(o, hot, clamp01((ny - 0.78) * 4) * 0.8, o);
    const lane = sm(0.16, 0.0, Math.abs(ny - 0.12)) * 0.55;                                                              // a faint dust lane around the equator
    return mul3(o, (0.55 + 0.9 * g) * (1 - lane), o);
  }, { detail: 3, oy: 0.6 });
  annulus(m, 0.1, 19, 0.15, (t) => mul3(lin(0xd08040, 0.8), Math.pow(1 - t, 2.0) * 0.5 + 0.02, o), { nr: 3, na: 24, cy: 0.15 });   // faint glow on the ground around the halo
  for (let i = 0; i < 26; i++) { const th = TAU * hash1(i * 3), ph = Math.acos(0.1 + 0.9 * hash1(i * 5 + 1)), x = Math.sin(ph) * Math.cos(th), z = Math.sin(ph) * Math.sin(th), y = Math.cos(ph); tetra(m, 0.11, x * 11.2, 6.6 + y * 6.8, z * 11.2, lin(0xfff0d8, 2.0), {}); }   // globular clusters on the halo
}, { glow: true, tint: [0xffffff, 0xffe0c0, 0xe8d8ff], massMul: 0.6 });

K('t5_spiral', 'Spiral galaxy', 'structure', 30, (m) => { galaxy(m, 30, { arms: 3, twist: 4.2, tilt: 0.5, seg: 12, clumps: 4 }); }, { glow: true, tint: [0xffffff, 0xffe0d0, 0xd0e0ff, 0xf0d0ff], massMul: 0.5 });

K('t5_barred', 'Barred spiral', 'structure', 28, (m) => { galaxy(m, 28, { arms: 2, twist: 3.0, tilt: 0.55, seg: 12, clumps: 6, rs: 0.3, bar: true, rot: 0.6, cIn: lin(0xffc880, 1.6), cOut: lin(0xff90c8, 1.1) }); }, { glow: true, tint: [0xffffff, 0xffe0d0, 0xd0e0ff], massMul: 0.5 });

K('t5_gcluster', 'Galaxy cluster', 'structure', 34, (m) => {
  const cy = 5.0, warm = lin(0xffc880, 1.6), cool = lin(0xa8c0ff, 1.4), tmpc = [0, 0, 0];
  annulus(m, 0.1, 16, 0.2, (t) => mul3(lin(0x6a40c0, 0.8), Math.pow(1 - t, 1.6) * 0.55 + 0.02, tmpc), { nr: 3, na: 24, cy: 0.2 });
  paintIco(m, 4.0, 0, cy, 0, () => lin(0xffe0b0, 2.2), { detail: 1, oy: 0.65 });
  for (let i = 0; i < 12; i++) { const a = TAU * i / 12 + hash1(i * 3) * 0.8, r = 5.5 + 9 * hash1(i * 5 + 1), c = hash1(i * 9) < 0.55 ? warm : cool; paintIco(m, 1.0 + 1.6 * hash1(i * 7 + 2), Math.cos(a) * r, 3 + 3.5 * hash1(i * 11), Math.sin(a) * r, () => c, { detail: 0, oy: 0.55, rx: i * 0.3 }); }
  for (let i = 0; i < 5; i++) { const a = TAU * i / 5 + 0.4, pts = []; for (let q = 0; q <= 4; q++) { const t = q / 4; pts.push([Math.cos(a + 0.5 * t) * (8 + 9 * t), 0.5 + 0.1 * q, Math.sin(a + 0.5 * t) * (8 + 9 * t)]); } ribbon(m, pts, (t) => 1.1 * (1 - 0.7 * t), (t) => mul3(lin(0x9a70ff, 1.0), 1 - 0.8 * t, tmpc), { up: [0, 1, 0] }); }
}, { glow: true, tint: [0xffffff, 0xe0e8ff, 0xffe8d8], massMul: 0.55 });

K('t5_supercluster', 'Supercluster', 'structure', 38, (m) => {
  const cy = 7.0, tmpc = [0, 0, 0];
  paintIco(m, 4.6, 0, cy, 0, (nx, ny, nz) => mul3(lin(0xffd8f0, 2.4), 0.7 + 0.3 * fbm3(nx * 4, ny * 4, nz * 4, 2, 5), tmpc), { detail: 2 });
  for (let i = 0; i < 8; i++) {
    const a = TAU * i / 8 + hash1(i) * 0.5, L = 14 + 4 * hash1(i * 3 + 1), tx = Math.cos(a) * L, tz = Math.sin(a) * L, ty = cy - 4.4 + 2.5 * hash1(i * 5);
    taper(m, [0, cy, 0], [tx, ty, tz], 1.7, 0.18, lin(0xffc0e8, 1.9), lin(0x5030b0, 0.35), 5);
    for (let q = 1; q <= 2; q++) { const t = q / 3.2, c = hash1(i * 7 + q) < 0.5 ? lin(0xffd890, 2.3) : lin(0x98c8ff, 2.2); paintIco(m, 1.3 - 0.35 * q * 0.5, tx * t, cy + (ty - cy) * t, tz * t, () => c, { detail: 0, oy: 0.8 }); }
  }
}, { glow: true, tint: [0xffffff, 0xd8e0ff, 0xffe0d0], massMul: 0.45 });

/** THE UNIVERSE: a dark sphere wrapped in a glowing cosmic web: ~24 bright nodes (superclusters) joined to their nearest neighbours by gold / magenta filaments (flat strips hugging the surface), ~1200 triangles */
function webSphere(m, R, cy) {
  const N = 24, S = [];
  for (let i = 0; i < N; i++) { const y = 1 - 2 * (i + 0.5) / N + (hash1(i * 3 + 1) - 0.5) * 0.16, ph = i * 2.399963 + (hash1(i * 3 + 2) - 0.5) * 0.7, r = Math.sqrt(Math.max(0, 1 - y * y)); const v = [Math.cos(ph) * r, y, Math.sin(ph) * r], il = 1 / Math.hypot(v[0], v[1], v[2]); S.push([v[0] * il, v[1] * il, v[2] * il]); }
  const dk = lin(0x0a0540, 0.9), d2 = lin(0x2a0e78, 0.9), o = [0, 0, 0];
  paintIco(m, R, 0, cy, 0, (nx, ny, nz) => mixc(dk, d2, Math.pow(vnoise(nx * 2.6 + 3, ny * 2.6, nz * 2.6 + 1, 77), 1.6), o), { detail: 3 });          // the voids: deep indigo with faint haze
  const edges = new Set(); for (let i = 0; i < N; i++) { const ds = []; for (let j = 0; j < N; j++) if (j !== i) ds.push([S[i][0] * S[j][0] + S[i][1] * S[j][1] + S[i][2] * S[j][2], j]); ds.sort((a, b) => b[0] - a[0]); const nq = hash1(i * 5 + 9) < 0.45 ? 4 : 3; for (let q = 0; q < nq; q++) { const j = ds[q][1]; edges.add(i < j ? i * 64 + j : j * 64 + i); } }
  const gold = lin(0xffc060, 1.9), mag = lin(0xff58b8, 1.8), cyan = lin(0x58d8ff, 1.7), P = [], Nn = [], C = [], seg = 5, W = R * 0.04, tmpc = [0, 0, 0];
  const at = (a, b, t, out) => { const d = Math.min(1, a[0] * b[0] + a[1] * b[1] + a[2] * b[2]), th = Math.acos(d), sn = Math.sin(th) || 1, wa = Math.sin((1 - t) * th) / sn, wb = Math.sin(t * th) / sn; out[0] = a[0] * wa + b[0] * wb; out[1] = a[1] * wa + b[1] * wb; out[2] = a[2] * wa + b[2] * wb; return out; };
  for (const key of edges) {
    const i = Math.floor(key / 64), j = key % 64, a = S[i], b = S[j], k = hash1(key * 0.37), base = k < 0.4 ? gold : k < 0.75 ? mag : cyan, pts = [];
    for (let q = 0; q <= seg; q++) { const p = at(a, b, q / seg, [0, 0, 0]); pts.push(p); }
    const L = [], Rr = [];
    for (let q = 0; q <= seg; q++) {
      const p = pts[q], p0 = pts[Math.max(0, q - 1)], p1 = pts[Math.min(seg, q + 1)]; let tx = p1[0] - p0[0], ty = p1[1] - p0[1], tz = p1[2] - p0[2]; const il = 1 / (Math.hypot(tx, ty, tz) || 1); tx *= il; ty *= il; tz *= il;
      let sx = ty * p[2] - tz * p[1], sy = tz * p[0] - tx * p[2], sz = tx * p[1] - ty * p[0]; const is = 1 / (Math.hypot(sx, sy, sz) || 1), w = W * (0.55 + 0.45 * Math.sin(Math.PI * q / seg)) * 0.5 / R * R; sx *= is; sy *= is; sz *= is;
      const rr = R * 1.012; L.push([p[0] * rr + sx * w, p[1] * rr + sy * w, p[2] * rr + sz * w, p[0], p[1], p[2]]); Rr.push([p[0] * rr - sx * w, p[1] * rr - sy * w, p[2] * rr - sz * w, p[0], p[1], p[2]]);
    }
    const tri = (A, B, Cc, c0, c1, c2) => { // wind CCW seen from outside (flip when the face normal points inwards)
      const ux = B[0] - A[0], uy = B[1] - A[1], uz = B[2] - A[2], vx = Cc[0] - A[0], vy = Cc[1] - A[1], vz = Cc[2] - A[2], nx = uy * vz - uz * vy, ny = uz * vx - ux * vz, nz = ux * vy - uy * vx;
      const flip = nx * A[3] + ny * A[4] + nz * A[5] < 0, T = flip ? [A, Cc, B] : [A, B, Cc], Cs = flip ? [c0, c2, c1] : [c0, c1, c2];
      for (let z = 0; z < 3; z++) { const v = T[z]; P.push(v[0], v[1], v[2]); Nn.push(v[3], v[4], v[5]); C.push(Cs[z][0], Cs[z][1], Cs[z][2]); }
    };
    for (let q = 0; q < seg; q++) {
      const t0 = q / seg, t1 = (q + 1) / seg, f0 = 0.75 + 0.45 * Math.sin(Math.PI * t0), f1 = 0.75 + 0.45 * Math.sin(Math.PI * t1), c0 = mul3(base, f0, [0, 0, 0]), c1 = mul3(base, f1, [0, 0, 0]);
      tri(L[q], Rr[q], L[q + 1], c0, c0, c1); tri(Rr[q], Rr[q + 1], L[q + 1], c0, c1, c1);
    }
  }
  for (let i = 0; i < N; i++) { const s = S[i]; paintIco(m, R * (0.034 + 0.02 * hash1(i * 7 + 1)), s[0] * R * 1.015, cy + s[1] * R * 1.015, s[2] * R * 1.015, () => lin(0xfff4e0, 3.4), { detail: 0 }); }
  for (let i = 0; i < 32; i++) { const u = hash1(i * 11 + 4) * 2 - 1, th = TAU * hash1(i * 13 + 6), r = Math.sqrt(1 - u * u); tetra(m, R * 0.018, Math.cos(th) * r * R * 1.01, cy + u * R * 1.01, Math.sin(th) * r * R * 1.01, lin(0xc8d0ff, 2.2), {}); }   // field galaxies in the voids
  return emit(m, P, Nn, C, null, 0, cy, 0, {});
}
K('t5_universe', 'The Universe', 'structure', 40, (m) => { webSphere(m, 20, 20); }, { glow: true, massMul: 2.5 });

// ---------------------------------------------------------------------------------------------------------------------------------------------
// vehicles
// ---------------------------------------------------------------------------------------------------------------------------------------------
K('t5_sail', 'Light sail', 'vehicle', 1.2, (m) => {
  for (const [x, z, c] of [[-0.3, -0.3, 0xdce8ff], [0.3, -0.3, 0x9ac0ff], [-0.3, 0.3, 0x9ac0ff], [0.3, 0.3, 0xdce8ff]]) m.box(0.58, 0.012, 0.58, x * 0.9, 0.62 + z * 0.4, z * 0.9, c, { rx: 0.45, shade: 1.1 });   // four mylar panels
  m.box(0.1, 0.1, 0.1, 0, 0.24, 0.05, 0xd8b050, { shade: 1.3 }); m.box(0.014, 0.5, 0.014, 0.0, 0.42, 0.05, 0x9aa4b8);
}, { tint: [0xffffff, 0xffe0c0, 0xd8d0ff], ai: 'drift', speed: 1, massMul: 1 });

K('t5_swarm', 'Ship swarm', 'vehicle', 3, (m) => {
  for (let i = 0; i < 14; i++) { const a = TAU * i / 14 + hash1(i) * 0.7, r = 0.2 + 0.9 * hash1(i * 3 + 1); m.cone(0.1, 0.42, Math.cos(a) * r, 0.6 + 1.0 * hash1(i * 5 + 2), Math.sin(a) * r, i % 3 === 0 ? 0xd8b050 : 0xa8b4c8, 4, { rx: PI / 2, ry: a + 1.2, shade: 1.1 }); }
}, { tint: [0xffffff, 0xffe8d0, 0xd8e8ff], ai: 'drift', speed: 1.6, massMul: 1 });

K('t5_ark', 'Generation ark', 'vehicle', 10, (m) => {
  const hull = 0xc4cad8, cy = 3.0;
  m.cyl(0.9, 0.9, 6.2, 0, cy, 0, hull, 10, { rx: PI / 2 }); m.cone(0.9, 1.6, 0, cy, 3.9, 0xe8ecf4, 10, { rx: PI / 2 });
  torus(m, 2.7, 0.3, 0, cy, -0.5, lin(0xb8c4e0), { na: 20, nt: 4, rx: PI / 2 });
  for (let k = 0; k < 4; k++) { const a = PI / 4 + k * PI / 2; m.box(0.12, 1.9, 0.12, -Math.sin(a) * 1.35, cy + Math.cos(a) * 1.35, -0.5, 0x6a7488, { rz: a }); }
  for (const [x, y] of [[0, 0.5], [-0.5, -0.3], [0.5, -0.3]]) m.cyl(0.28, 0.4, 0.8, x, cy + y, -3.4, 0x30343c, 8, { rx: PI / 2 });
  m.cyl(0.25, 0.3, 0.1, 0, cy + 0.5, -3.85, 0xff9a50, 8, { rx: PI / 2, shade: 1.8 });
}, { tint: [0xffffff, 0xffe0d0, 0xd0e0ff], ai: 'drift', speed: 1, massMul: 0.5 });

K('t5_clipper', 'Solar clipper', 'vehicle', 5, (m) => {
  m.sph(1, 0, 1.0, 0, 0x8a96b0, { sx: 0.4, sy: 0.32, sz: 1.5 }, 8); m.cyl(0.05, 0.05, 2.8, 0, 2.2, 0.2, 0x6a7488, 5);
  m.box(0.02, 2.4, 1.7, 0.0, 2.3, 1.1, 0xfff0c0, { rx: -0.2, shade: 1.6 }); m.box(0.02, 2.0, 1.4, 0.0, 2.1, -0.9, 0xffd8a0, { rx: 0.15, shade: 1.6 });
  m.box(1.9, 0.02, 0.5, 0, 1.0, -0.4, 0xf0c860, { shade: 1.3 }); m.ico(0.2, 0, 1.0, -1.7, 0xff9a50, { shade: 2 });
}, { tint: [0xffffff, 0xd8f0ff, 0xffd8e8], ai: 'drift', speed: 1.5, massMul: 0.8 });

// ---------------------------------------------------------------------------------------------------------------------------------------------
// life
// ---------------------------------------------------------------------------------------------------------------------------------------------
K('t5_koi', 'Plasma koi', 'life', 1.2, (m) => {
  const body = lin(0xff7a30, 1.5), belly = lin(0xfff0d8, 1.6), fin = lin(0xff9a58, 1.3), fade = lin(0x602010, 0.2);
  m.sph(0.28, 0, 0.5, 0, 0xff7a30, { sx: 0.55, sy: 0.7, sz: 1.7, shade: 1.5 }, 7); m.sph(0.2, 0, 0.42, 0.04, 0xfff0d8, { sx: 0.5, sy: 0.4, sz: 1.5, shade: 1.5 }, 6);
  ribbon(m, [[0, 0.5, -0.4], [0, 0.5, -0.7], [0, 0.5, -1.0]], (t) => 0.1 + 0.55 * t, (t) => mixc(fin, fade, t), { up: [0, 1, 0] }); ribbon(m, [[0, 0.5, -0.1], [0, 0.78, -0.25], [0, 0.95, -0.4]], (t) => 0.2 * (1 - t) + 0.02, (t) => mixc(fin, fade, t), { up: [1, 0, 0] });
  m.ico(0.035, 0.1, 0.55, 0.38, 0x101010, {}); m.ico(0.035, -0.1, 0.55, 0.38, 0x101010, {});
}, { glow: true, tint: [0xffffff, 0xffc0a0, 0xa0e0ff, 0xd0a0ff, 0xffe880], ai: 'drift', speed: 2, massMul: 1 });

K('t5_jelly', 'Void jelly', 'life', 4, (m) => {
  const bell = 0x9a6aff, cy = 2.6, t2 = [0, 0, 0];
  m.sph(1.35, 0, cy, 0, bell, { sy: 0.72, shade: 1.25 }, 8); torus(m, 1.25, 0.09, 0, cy - 0.45, 0, lin(0x50e8ff, 2.2), { na: 10, nt: 3 });
  for (let k = 0; k < 5; k++) { const a = TAU * k / 5, pts = []; for (let q = 0; q <= 4; q++) { const t = q / 4; pts.push([Math.cos(a + 0.7 * t) * (0.85 - 0.3 * t), cy - 0.5 - (cy - 0.55) * t, Math.sin(a + 0.7 * t) * (0.85 - 0.3 * t)]); } ribbon(m, pts, (t) => 0.2 * (1 - 0.8 * t) + 0.02, (t) => mul3(lin(0x58e0ff, 1.5), 1 - 0.85 * t, t2), { up: [Math.cos(a + 1.57), 0, Math.sin(a + 1.57)] }); }
}, { glow: true, tint: [0xffffff, 0xffb8e8, 0xb8ffd8, 0xffe0a0], ai: 'drift', speed: 1, massMul: 1 });

K('t5_whale', 'Star whale', 'life', 14, (m) => {
  m.sph(1, 0, 2.7, 0, 0x3a58d8, { sx: 2.2, sy: 2.0, sz: 6.2, shade: 1.0 }, 10); m.sph(1, 0, 1.9, 0.5, 0x9ad8ff, { sx: 1.75, sy: 1.1, sz: 5.2, shade: 1.5 }, 8);
  ribbon(m, [[-3.0, 2.7, -8.6], [0, 2.7, -6.8], [3.0, 2.7, -8.6]], (t) => 3.0 * (1 - Math.abs(2 * t - 1)) + 0.1, (t) => mixc(lin(0x6a88ff, 1.4), lin(0x2030a0, 0.5), Math.abs(2 * t - 1)), { up: [0, 1, 0] });
  m.cone(0.7, 3.0, 2.2, 1.4, 1.5, 0x4a68e8, 3, { rz: -1.4, shade: 1.0 }); m.cone(0.7, 3.0, -2.2, 1.4, 1.5, 0x4a68e8, 3, { rz: 1.4, shade: 1.0 });
  for (let i = 0; i < 9; i++) m.ico(0.1 + 0.07 * hash1(i), (hash1(i * 3) - 0.5) * 2.4, 4.0 + 0.15 * hash1(i * 5), 3.2 - 6.4 * i / 8, 0xffffff, { shade: 4 });
  m.ico(0.12, 1.5, 3.3, 5.2, 0xffffff, { shade: 4 }); m.ico(0.12, -1.5, 3.3, 5.2, 0xffffff, { shade: 4 });
}, { glow: true, tint: [0xffffff, 0xd8a8ff, 0xa8ffe0, 0xffc8a8], ai: 'drift', speed: 2, massMul: 0.4 });

K('t5_serpent', 'Cosmic serpent', 'life', 22, (m) => {
  const n = 13, c0 = lin(0x20e0c0, 1.5), c1 = lin(0xffc040, 1.5);
  for (let i = 0; i < n; i++) {
    const t = i / (n - 1), z = 9.8 - 19.6 * t, x = 2.4 * Math.sin(t * 6.2 + 0.4) * (0.4 + 0.6 * t), r = 1.55 - 1.1 * Math.pow(t, 0.8) + (i === 0 ? 0.35 : 0), y = 1.8 + 0.4 * Math.sin(t * 5);
    blob(m, r, x, y, z, mixc(c0, c1, 0.5 + 0.5 * Math.sin(t * 9)), { rx: i, ry: i * 1.3 });
  }
  m.ico(0.3, 0.8, 2.4, 10.7, 0xffffff, { shade: 4 }); m.ico(0.3, -0.8, 2.4, 10.7, 0xffffff, { shade: 4 }); m.cone(0.3, 1.5, 1.0, 3.2, 9.4, 0xffe080, 4, { rz: -0.4, shade: 2 }); m.cone(0.3, 1.5, -1.0, 3.2, 9.4, 0xffe080, 4, { rz: 0.4, shade: 2 });
}, { glow: true, tint: [0xffffff, 0xffa8d8, 0xa8c8ff], ai: 'drift', speed: 2, massMul: 0.3 });

// ---------------------------------------------------------------------------------------------------------------------------------------------
// military
// ---------------------------------------------------------------------------------------------------------------------------------------------
K('t5_drone', 'Sentinel drone', 'military', 1, (m) => {
  m.sph(0.26, 0, 0.55, 0, 0x586070, { shade: 1.1 }, 8); torus(m, 0.34, 0.04, 0, 0.55, 0, [0.1, 0.1, 0.12], { na: 12, nt: 3 }); m.sph(0.09, 0, 0.55, 0.24, 0xff3a30, { shade: 2.4 }, 5);
  m.box(0.05, 0.3, 0.05, 0.36, 0.55, 0, 0x7a8294); m.box(0.05, 0.3, 0.05, -0.36, 0.55, 0, 0x7a8294);
}, { tint: [0xffffff, 0xd8b8b8, 0xb8c8d8], ai: 'drift', speed: 2, massMul: 1 });

K('t5_armada', 'Armada', 'military', 7, (m) => {
  const ship = (x, z) => { m.cone(0.5, 1.8, x, 1.3, z + 0.2, 0x7a8698, 5, { rx: PI / 2, shade: 1.1 }); m.box(1.6, 0.1, 0.7, x, 1.3, z - 0.3, 0x58627a); m.ico(0.2, x, 1.3, z - 0.75, 0xff8a40, { shade: 2.2 }); };
  ship(0, 1.8); ship(-1.7, 0.2); ship(1.7, 0.2); ship(-3.2, -1.4); ship(3.2, -1.4);
}, { tint: [0xffffff, 0xe0c8c8, 0xc8d8e8], ai: 'drift', speed: 2, massMul: 0.7 });

K('t5_dread', 'Dreadnought', 'military', 18, (m) => {
  const h = 0x4a5568, hi = 0x6a7890;
  m.box(3.2, 1.6, 14, 0, 1.6, 0, h); m.box(2.4, 1.0, 8, 0, 2.9, -1, hi); m.box(1.4, 1.0, 3.5, 0, 3.9, -2.2, h); m.sph(0.8, 0, 4.9, -2.2, 0x8a98b0, { shade: 1.1 }, 7);
  m.box(1.0, 1.0, 5, 2.4, 1.3, -2, hi); m.box(1.0, 1.0, 5, -2.4, 1.3, -2, hi); m.cone(1.2, 5, 0, 1.6, 9.5, 0x5a6882, 6, { rx: PI / 2 });
  for (let k = 0; k < 4; k++) m.ico(0.5, -1.1 + k * 0.75, 1.6, -7.3, 0xff8a40, { shade: 2.4 });
  for (const z of [4, 1.5, -5]) { m.sph(0.55, 0.8, 3.7 + (z === 1.5 ? 0.3 : 0), z, 0x7a869c, { sy: 0.7 }, 6); m.cyl(0.07, 0.07, 1.6, 0.8, 3.8 + (z === 1.5 ? 0.3 : 0), z + 1.0, 0x2a303c, 5, { rx: PI / 2 }); }
}, { tint: [0xffffff, 0xe8c8c8, 0xc8d8e8], ai: 'drift', speed: 1, massMul: 0.5 });

K('t5_breaker', 'Ring station', 'military', 30, (m) => {
  const cy = 12.5, h = lin(0x56627a);
  torus(m, 11, 1.2, 0, cy, 0, h, { na: 26, nt: 5, rx: PI / 2 }); torus(m, 11, 0.4, 0, cy, 1.25, lin(0xff3a90, 1.6), { na: 26, nt: 3, rx: PI / 2 });
  paintIco(m, 3.2, 0, cy, 0, (nx, ny, nz) => mixc(lin(0x6a7890, 1), lin(0x38425a, 1), vnoise(nx * 4, ny * 4, nz * 4, 31), tmp), { detail: 1 });
  m.ico(1.2, 0, cy, 2.6, 0xff40a8, { shade: 3.4 });
  m.cyl(0.5, 0.5, 20, 0, cy, 0, 0x7a869c, 6, { rx: PI / 2 });
  for (let k = 0; k < 4; k++) { const a = PI / 4 + k * PI / 2; m.box(0.9, 8.4, 0.9, -Math.sin(a) * 6.2, cy + Math.cos(a) * 6.2, 0, 0x6a7890, { rz: a }); }
}, { tint: [0xffffff, 0xe8c8d8, 0xc8d0e8], ai: 'static', massMul: 0.2 });

export const T5_KEYS = ['t5_star', 't5_giant', 't5_binary', 't5_pulsar', 't5_magnetar', 't5_remnant', 't5_blackhole', 't5_quasar', 't5_dust', 't5_nebula', 't5_dark', 't5_cluster', 't5_planetary', 't5_nursery', 't5_beacon', 't5_gate', 't5_dyson', 't5_ringworld',
  't5_dwarfgal', 't5_elliptical', 't5_spiral', 't5_barred', 't5_gcluster', 't5_supercluster', 't5_universe', 't5_sail', 't5_swarm', 't5_ark', 't5_clipper', 't5_koi', 't5_jelly', 't5_whale', 't5_serpent', 't5_drone', 't5_armada', 't5_dread', 't5_breaker'];

// Giants that are scenery, not walls: the hero walks THROUGH galaxies, quasars and the big gas clouds (they are all far wider than their collision-free mass suggests, and a few of them side by side used to wall a
// R 7 hero in for a minute). Black holes, pulsars, magnetars, stations and ships stay solid.
export const PASSABLE_T5 = ['t5_dwarfgal', 't5_elliptical', 't5_spiral', 't5_barred', 't5_gcluster', 't5_supercluster', 't5_quasar', 't5_nebula', 't5_dark', 't5_nursery', 't5_planetary', 't5_remnant'];
for (const k of PASSABLE_T5) KINDS[k].passable = true;
