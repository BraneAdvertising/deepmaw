// T3 PLANET - kinds (part 4/4): ~35 low-poly "icons" of things you see on / above a planet from orbit, plus the drift types that move them.
//   Scale joke: the hero is a continent-sized thing, so a "ship" is a fleet, a "satellite" salutes, an "island" is a toy; sizes are local metres (the entity's s scales the nominal size).
//   Models stand on y = 0 (sea-surface things have their waterline at y = 0), forward = +z. Tri budgets: tiny/common kinds <= ~150 tris, rare landmarks (continent, moon, ring, battle station) <= ~500.
import { def } from './kit.js';
import { DRIFT } from './drift.js';
import { TAU, clamp } from '../util.js';

export const KEYS = {};
const K = (id, name, cat, size, build, o = {}) => { const key = 't3_' + id; def(key, cat, build, { tier: 3, name, size, ...o }); KEYS[id] = key; return key; };
const PI = Math.PI, H = PI / 2;
const h01 = (i) => { const x = Math.sin(i * 127.1 + 311.7) * 43758.5453; return x - Math.floor(x); };
const WHITE = 0xf2f5f8, GREY = 0x8d97a2, DARK = 0x2a3140, RED = 0xd8503a, GOLD = 0xd8b25a, PANEL = 0x2a4ea0, SAND = 0xe6d6a2, GREEN = 0x4f8f48, ROCK = 0x7f766c, SNOW = 0xf6f9fd, ICE = 0xcfe6f6;
/** the same Model API with every part lifted by dy (models of flyers / balls are drawn around their centre; the drift y is the BASE of the model) */
const up = (m, dy) => ({
  box: (w, h, d, cx, cy, cz, c, o) => m.box(w, h, d, cx, cy + dy, cz, c, o), cyl: (a, b, h, cx, cy, cz, c, sg, o) => m.cyl(a, b, h, cx, cy + dy, cz, c, sg, o),
  cone: (r, h, cx, cy, cz, c, sg, o) => m.cone(r, h, cx, cy + dy, cz, c, sg, o), sph: (r, cx, cy, cz, c, o, sg) => m.sph(r, cx, cy + dy, cz, c, o, sg), ico: (r, cx, cy, cz, c, o) => m.ico(r, cx, cy + dy, cz, c, o),
});
/** put a part on the surface of a sphere (centre c, radius R) at latitude/longitude, its local +y along the surface normal: calls fn(cx, cy, cz, {rx, ry}) */
const onSphere = (c, R, lat, lon, fn) => { const nx = Math.cos(lat) * Math.sin(lon), ny = Math.sin(lat), nz = Math.cos(lat) * Math.cos(lon); fn(c[0] + nx * R, c[1] + ny * R, c[2] + nz * R, { rx: Math.acos(clamp(ny, -1, 1)), ry: Math.atan2(nx, nz) }); };

// ------------------------------------------------------------------------------------------------------------------------------------------------
// LIFE
// ------------------------------------------------------------------------------------------------------------------------------------------------
K('fish', 'Fish shoal', 'life', 0.8, (m) => { for (let i = 0; i < 4; i++) { const a = i * 1.7 + 0.4, x = Math.cos(a) * 0.22, z = Math.sin(a) * 0.22, c = i & 1 ? 0x8fb0cc : 0x5f84a8; m.sph(0.06, x, 0.02, z, c, { sx: 0.5, sz: 1.7 }, 5); m.cone(0.045, 0.1, x, 0.02, z - 0.12, c, 3, { rx: -H, sx: 0.3 }); } }, { ai: 'drift', speed: 2 });
K('whale', 'Whale pod', 'life', 1.4, (m) => {
  m.sph(0.2, 0, 0, 0, 0x4e6177, { sx: 0.8, sy: 0.75, sz: 2.4 }, 8); m.sph(0.15, 0, -0.04, 0.08, 0xc9d3dd, { sx: 0.7, sy: 0.5, sz: 1.7 }, 6); m.box(0.4, 0.02, 0.1, 0, 0.0, -0.56, 0x4e6177, { rx: 0.1 });
  m.sph(0.11, 0.38, 0, -0.2, 0x5a6e85, { sx: 0.8, sy: 0.75, sz: 2.2 }, 6); m.cone(0.025, 0.12, 0.0, 0.2, 0.2, 0xdce8f4, 4);   // a calf + the spout
}, { ai: 'drift', speed: 1, tint: [0xffffff, 0xd8e4ff, 0xe8d8d0] });
K('astro', 'Astronaut', 'life', 0.5, (m) => {
  m.box(0.1, 0.16, 0.06, -0.06, 0.08, 0, WHITE); m.box(0.1, 0.16, 0.06, 0.06, 0.08, 0, WHITE); m.box(0.26, 0.22, 0.14, 0, 0.27, 0, WHITE); m.box(0.07, 0.2, 0.07, -0.17, 0.27, 0, WHITE, { rz: 0.2 });
  m.sph(0.1, 0, 0.45, 0, 0xf6f6f8, {}, 6); m.sph(0.07, 0, 0.45, 0.06, 0xe6a63a, { sx: 1, sy: 0.8, sz: 0.6 }, 5); m.box(0.07, 0.07, 0.07, 0, 0.28, -0.1, GREY);   // helmet + gold visor + backpack
  m.box(0.015, 0.5, 0.015, 0.2, 0.25, 0.04, 0xcfcfcf); m.box(0.18, 0.11, 0.01, 0.29, 0.43, 0.04, RED);   // the flag (the arm is raised in triumph)
  m.box(0.07, 0.22, 0.07, 0.17, 0.34, 0, WHITE, { rz: -0.5 });
}, { size: 0.5, tint: [0xffffff, 0xffe8d8, 0xe0f0ff] });
K('reef', 'Coral atoll', 'life', 1, (m) => { m.cyl(0.46, 0.48, 0.05, 0, -0.01, 0, 0x4fd0c8, 8); for (let i = 0; i < 8; i++) { const a = (i / 8) * TAU, c = [0xe8604a, 0xe8a03a, 0xd860b0, 0x6ac86a][i & 3]; m.cone(0.07 + 0.03 * h01(i), 0.14 + 0.08 * h01(i + 3), Math.cos(a) * 0.38, 0.08, Math.sin(a) * 0.38, c, 5); } }, { size: 1 });
K('herd', 'Migrating herd', 'life', 1, (m) => { for (let i = 0; i < 7; i++) { const a = h01(i) * TAU, r = 0.36 * Math.sqrt(h01(i + 9)); m.box(0.1, 0.07, 0.18, Math.cos(a) * r, 0.05, Math.sin(a) * r, i & 1 ? 0x6a4a32 : 0x8a6a48, { ry: h01(i + 4) * 3 }); } }, { ai: 'drift', speed: 0.6 });

// ------------------------------------------------------------------------------------------------------------------------------------------------
// VEHICLES
// ------------------------------------------------------------------------------------------------------------------------------------------------
K('boat', 'Container ship', 'vehicle', 1, (m) => {
  m.box(0.26, 0.12, 0.7, 0, 0, -0.1, 0x2f3d52); m.cone(0.13, 0.3, 0, 0, 0.4, 0x2f3d52, 4, { rx: H, sz: 0.46 });
  m.box(0.2, 0.08, 0.14, 0, 0.1, -0.28, RED); m.box(0.2, 0.08, 0.14, 0, 0.1, -0.08, 0x3a7bd9); m.box(0.2, 0.08, 0.14, 0, 0.1, 0.12, 0xe8c43a); m.box(0.2, 0.14, 0.1, 0, 0.13, -0.42, WHITE); m.cyl(0.03, 0.035, 0.12, 0, 0.26, -0.42, 0xd8503a, 5);
}, { ai: 'drift', speed: 1, tint: [0xffffff, 0xffd8b0, 0xb8d0ff, 0xc8ffd8] });
K('sat', 'Satellite', 'vehicle', 1, (m0) => {
  const m = up(m0, 0.15);
  m.box(0.3, 0.3, 0.4, 0, 0, 0, GOLD); m.box(0.9, 0.02, 0.3, -0.62, 0, 0, PANEL); m.box(0.9, 0.02, 0.3, 0.62, 0, 0, PANEL); m.cone(0.18, 0.12, 0, 0.2, 0.18, 0xd8dde4, 6, { rx: 0.3 }); m.cyl(0.012, 0.012, 0.2, 0, 0.3, -0.12, GREY, 4);
  m.box(0.07, 0.2, 0.07, 0.2, 0.18, 0.2, WHITE, { rz: -0.6 });   // it is saluting
}, { ai: 'drift', speed: 3, tint: [0xffffff, 0xe8e8ff, 0xfff0d0] });
K('balloons', 'Balloon fleet', 'vehicle', 1, (m) => { for (let i = 0; i < 3; i++) { const x = (i - 1) * 0.3, z = (i === 1 ? 0.12 : -0.05), c = [0xe0503a, 0xe8c43a, 0x3a7bd9][i]; m.sph(0.17, x, 0.35, z, c, { sy: 1.15 }, 6); m.box(0.07, 0.06, 0.07, x, 0.1, z, 0x7a5a3a); } }, { ai: 'drift', speed: 0.6 });
K('planes', 'Airliner swarm', 'vehicle', 1, (m) => { for (let i = 0; i < 3; i++) { const x = (i - 1) * 0.3, z = -Math.abs(i - 1) * 0.28; m.box(0.07, 0.07, 0.5, x, 0.04, z, WHITE); m.box(0.55, 0.012, 0.12, x, 0.04, z + 0.02, 0xdde4ec); m.box(0.014, 0.1, 0.09, x, 0.1, z - 0.2, 0x3a7bd9); } }, { ai: 'drift', speed: 4 });
K('station', 'Space station', 'vehicle', 1, (m0) => {
  const m = up(m0, 0.1);
  m.box(0.05, 0.05, 1.0, 0, 0, 0, GREY); for (const [x, z] of [[-0.3, 0.3], [0.3, 0.3], [-0.3, -0.3], [0.3, -0.3]]) m.box(0.5, 0.01, 0.2, x * 1.1, 0, z * 0.9, PANEL);
  for (let i = 0; i < 3; i++) m.cyl(0.07, 0.07, 0.3, 0, 0, (i - 1) * 0.27, i === 1 ? WHITE : 0xd8dde4, 6, { rz: H });
}, { ai: 'drift', speed: 4 });
K('rocket', 'Rocket', 'vehicle', 1, (m) => {
  m.box(0.34, 0.04, 0.34, 0, 0.02, 0, 0x6a707a); m.cyl(0.07, 0.07, 0.55, 0, 0.32, 0, WHITE, 6); m.cone(0.07, 0.2, 0, 0.7, 0, RED, 6); m.cone(0.09, 0.1, 0, 0.07, 0, GREY, 6, { rx: PI });
  for (let i = 0; i < 3; i++) { const a = (i / 3) * TAU; m.box(0.012, 0.16, 0.1, Math.sin(a) * 0.1, 0.12, Math.cos(a) * 0.1, DARK, { ry: a }); } m.box(0.05, 0.9, 0.05, 0.2, 0.45, 0, 0xc8603a); m.cone(0.05, 0.13, 0, -0.04, 0, 0xffa030, 5, { rx: PI });
}, { size: 1 });
K('gps', 'Navigation constellation', 'vehicle', 1, (m0) => { const m = up(m0, 0.06); for (let i = 0; i < 5; i++) { const a = (i / 5) * TAU, x = Math.cos(a) * 0.4, z = Math.sin(a) * 0.4; m.box(0.09, 0.09, 0.11, x, 0, z, GOLD, { ry: -a }); m.box(0.22, 0.01, 0.07, x, 0, z, PANEL, { ry: -a + H }); } }, { ai: 'drift', speed: 0.3 });
K('ring', 'Orbital ring', 'vehicle', 1, (m) => {
  for (let i = 0; i < 18; i++) { const a = (i / 18) * TAU; m.box(0.2, 0.05, 0.075, Math.cos(a) * 0.46, 0, Math.sin(a) * 0.46, i & 1 ? 0xaab4c0 : 0xdfe6ee, { ry: -a + H }); m.box(0.04, 0.02, 0.04, Math.cos(a) * 0.46, 0.04, Math.sin(a) * 0.46, 0xffe49a); }
  for (let i = 0; i < 3; i++) { const a = (i / 3) * TAU; m.box(0.03, 0.04, 0.4, Math.cos(a) * 0.23, 0, Math.sin(a) * 0.23, GREY, { ry: -a + H }); } m.cyl(0.07, 0.07, 0.07, 0, 0, 0, 0xd8dde4, 8);
}, { size: 1, passable: true });

// ------------------------------------------------------------------------------------------------------------------------------------------------
// STRUCTURES
// ------------------------------------------------------------------------------------------------------------------------------------------------
K('oilrig', 'Oil rig', 'structure', 1, (m) => {
  for (const [x, z] of [[-0.2, -0.2], [0.2, -0.2], [-0.2, 0.2], [0.2, 0.2]]) m.box(0.05, 0.6, 0.05, x, 0.05, z, 0x5a6270); m.box(0.56, 0.07, 0.56, 0, 0.36, 0, 0xc8603a); m.box(0.2, 0.12, 0.16, -0.12, 0.45, -0.1, WHITE);
  m.cyl(0.03, 0.09, 0.5, 0.12, 0.65, 0.1, 0x8a4a2a, 4); m.cone(0.045, 0.13, 0.3, 0.52, -0.2, 0xff9a30, 5); m.box(0.02, 0.2, 0.02, 0.3, 0.42, -0.2, 0x5a6270); m.box(0.14, 0.01, 0.14, 0.2, 0.41, 0.2, 0x4a8a50);
}, { ai: 'drift', speed: 0 });
K('city', 'Megacity', 'structure', 1, (m) => { m.cyl(0.5, 0.5, 0.04, 0, 0.02, 0, 0x56606e, 8); for (let i = 0; i < 8; i++) { const a = h01(i + 2) * TAU, r = 0.32 * Math.sqrt(h01(i + 7)), hh = 0.12 + 0.5 * h01(i + 11) * (1 - r * 1.3); m.box(0.12, hh, 0.12, Math.cos(a) * r, 0.04 + hh / 2, Math.sin(a) * r, [0x9aa8be, 0x7e8ea8, 0xb4bfce][i % 3]); m.box(0.08, 0.02, 0.08, Math.cos(a) * r, 0.04 + hh, Math.sin(a) * r, 0xffe49a); } }, { size: 1 });
K('port', 'Harbour', 'structure', 1, (m) => {
  m.box(0.9, 0.05, 0.4, 0, 0.0, -0.3, 0x7a8088); m.box(0.2, 0.14, 0.14, -0.25, 0.1, -0.4, 0xc8603a); m.box(0.2, 0.14, 0.14, 0.05, 0.1, -0.4, 0x3a7bd9);
  m.box(0.03, 0.3, 0.03, 0.3, 0.2, -0.26, 0xe8c43a); m.box(0.03, 0.03, 0.3, 0.3, 0.34, -0.14, 0xe8c43a); m.box(0.26, 0.07, 0.5, 0.2, 0.0, 0.1, 0x2f3d52); m.cone(0.13, 0.22, 0.2, 0, 0.45, 0x2f3d52, 4, { rx: H, sz: 0.5 });
}, { size: 1 });

// ------------------------------------------------------------------------------------------------------------------------------------------------
// NATURE
// ------------------------------------------------------------------------------------------------------------------------------------------------
K('islet', 'Island', 'nature', 1, (m) => { m.cyl(0.46, 0.52, 0.14, 0, 0.0, 0, SAND, 7); m.sph(0.3, 0, 0.06, 0, GREEN, { sy: 0.5 }, 6); m.cone(0.025, 0.4, 0.1, 0.3, 0.05, 0x7a5a3a, 4); for (let i = 0; i < 3; i++) m.cone(0.13, 0.04, 0.1 + Math.cos(i * 2.1) * 0.09, 0.5, 0.05 + Math.sin(i * 2.1) * 0.09, 0x2f8a3a, 4, { rz: Math.cos(i * 2.1) * 0.5, rx: Math.sin(i * 2.1) * 0.5 }); }, { size: 1, yoff: 0.25, tint: [0xffffff, 0xf0ffe0, 0xe8f4ff] });
K('archi', 'Archipelago', 'nature', 1, (m) => { const P = [[-0.28, -0.1, 0.2], [0.22, 0.12, 0.24], [0.0, -0.3, 0.15]]; for (const [x, z, r] of P) { m.cyl(r, r * 1.12, 0.1, x, 0, z, SAND, 6); m.cone(r * 0.8, 0.22, x, 0.15, z, GREEN, 6); } }, { size: 1, yoff: 0.22 });
K('puff', 'Cloud', 'nature', 1, (m) => { m.sph(0.3, 0, 0.12, 0, 0xf4f8ff, { sy: 0.6 }, 6); m.sph(0.22, 0.26, 0.1, 0.08, 0xe9eff7, { sy: 0.6 }, 6); m.sph(0.24, -0.26, 0.1, -0.05, 0xeef3fa, { sy: 0.6 }, 6); m.sph(0.2, 0.02, 0.22, 0.1, 0xffffff, { sy: 0.7 }, 6); }, { ai: 'drift', speed: 0.3, tint: [0xffffff, 0xf0f4ff, 0xfff6ec] });
K('volcano', 'Volcano', 'nature', 1, (m) => { m.cone(0.5, 0.55, 0, 0.28, 0, 0x6e5a4c, 7); m.cone(0.13, 0.1, 0, 0.58, 0, 0xff7a2a, 7); m.sph(0.1, 0.02, 0.72, 0, 0x6a6a72, { sy: 0.8 }, 6); m.sph(0.13, -0.04, 0.88, 0.02, 0x8a8a92, { sy: 0.8 }, 6); m.box(0.04, 0.3, 0.02, 0.08, 0.38, 0.1, 0xff7a2a, { rz: 0.25 }); }, { size: 1 });
K('berg', 'Iceberg', 'nature', 1, (m) => { m.ico(0.3, 0, 0.12, 0, ICE, { sy: 0.9 }); m.ico(0.2, 0.26, 0.06, 0.1, 0xe8f4fc, { sy: 0.7 }); m.ico(0.16, -0.24, 0.05, -0.1, 0xb8d8ee, { sy: 0.6 }); }, { ai: 'drift', speed: 0.2, size: 1, yoff: 0.05 });
K('forest', 'Forest', 'nature', 1, (m) => { m.cyl(0.5, 0.5, 0.03, 0, 0.015, 0, 0x2f5a30, 8); for (let i = 0; i < 9; i++) { const a = h01(i) * TAU, r = 0.38 * Math.sqrt(h01(i + 9)), hh = 0.22 + 0.2 * h01(i + 5); m.cone(0.1, hh, Math.cos(a) * r, 0.03 + hh / 2, Math.sin(a) * r, i & 1 ? 0x2c6a34 : 0x3a8040, 5); } }, { size: 1, tint: [0xffffff, 0xd8f0d0, 0xf0ffe0, 0xc8d8c8] });
K('continent', 'Continent', 'nature', 1, (m) => {
  m.cyl(0.55, 0.56, 0.04, 0, 0.0, 0, SAND, 12); m.cyl(0.5, 0.52, 0.06, 0, 0.03, 0, 0x6a9a48, 12); m.cyl(0.26, 0.3, 0.05, -0.12, 0.08, 0.05, 0x8a9a52, 9); m.cyl(0.18, 0.2, 0.04, 0.22, 0.08, -0.14, 0xb8a46a, 8);
  for (const [x, z, r, hh] of [[-0.15, 0.05, 0.16, 0.3], [0.05, 0.12, 0.12, 0.22], [-0.3, -0.1, 0.1, 0.18]]) { m.cone(r, hh, x, 0.1 + hh / 2, z, ROCK, 7); m.cone(r * 0.45, hh * 0.38, x, 0.1 + hh * 0.84, z, SNOW, 6); }
  for (let i = 0; i < 5; i++) { const a = i * 1.3 + 0.5; m.box(0.05, 0.05 + 0.06 * h01(i), 0.05, 0.26 + Math.cos(a) * 0.12, 0.13, -0.12 + Math.sin(a) * 0.1, 0xa8b2c0); } for (let i = 0; i < 6; i++) m.cone(0.045, 0.1, -0.05 + h01(i) * 0.3, 0.14, -0.3 + h01(i + 5) * 0.25, 0x2c6a34, 5);
}, { size: 1, passable: true });
K('mountains', 'Mountain range', 'nature', 1, (m) => { for (let i = 0; i < 5; i++) { const x = (i - 2) * 0.2, z = (h01(i) - 0.5) * 0.25, hh = 0.5 + 0.4 * h01(i + 3), r = 0.22 + 0.06 * h01(i + 6); m.cone(r, hh, x, hh / 2, z, i & 1 ? ROCK : 0x6a625a, 6); if (hh > 0.62) m.cone(r * 0.45, hh * 0.35, x, hh * 0.83, z, SNOW, 6); } }, { size: 1, passable: true });
K('icecap', 'Ice cap', 'nature', 1, (m) => { m.cyl(0.5, 0.5, 0.08, 0, 0.0, 0, 0xe6f2fa, 10); for (let i = 0; i < 6; i++) { const a = i * 1.1, r = 0.14 + 0.18 * h01(i), c = i & 1 ? ICE : 0xf6fbff; m.ico(0.1 + 0.07 * h01(i + 4), Math.cos(a) * r, 0.1, Math.sin(a) * r, c, { sy: 0.7 }); } }, { size: 1, passable: true });
K('moon', 'The Moon', 'nature', 1, (m) => {
  const R = 0.5, c = [0, 0.5, 0]; m.sph(R, 0, 0.5, 0, 0xb9b6b0, {}, 14);
  [[0.9, 0.3, 0.12], [0.2, 2.2, 0.1], [-0.4, 1.0, 0.14], [0.5, -1.2, 0.09], [-0.8, -0.5, 0.11], [0.0, -2.4, 0.13], [-0.2, 3.0, 0.08]].forEach(([la, lo, r]) => onSphere(c, R * 0.985, la, lo, (x, y, z, e) => m.cyl(r, r, 0.03, x, y, z, 0x8a8782, 7, e)));
  onSphere(c, R, 1.15, 0.2, (x, y, z, e) => { m.box(0.01, 0.2, 0.01, x, y + 0.1, z, 0xdddddd, e); m.box(0.12, 0.07, 0.008, x + 0.06, y + 0.17, z, RED, e); m.box(0.06, 0.04, 0.06, x - 0.07, y + 0.02, z + 0.03, GOLD, e); });   // the first flag, still there
  onSphere(c, R, 0.3, 0.0, (x, y, z, e) => { m.box(0.07, 0.04, 0.05, x, y + 0.02, z, 0xd8dde4, e); m.cyl(0.012, 0.012, 0.06, x + 0.02, y + 0.06, z, GREY, 4, e); });   // a rover that has been parked for a while
}, { size: 1, massMul: 1, passable: true, glow: true });   // built at unit size like the rest: the placement scale s = 32 makes it a 32 m ball   // unlit: the Moon is a bright ball whichever side of it the camera sees (it hovers on the day side, often back-lit)

// ------------------------------------------------------------------------------------------------------------------------------------------------
// ENERGY
// ------------------------------------------------------------------------------------------------------------------------------------------------
K('hurricane', 'Hurricane', 'energy', 1, (m) => {
  m.cyl(0.5, 0.5, 0.05, 0, 0.03, 0, 0xe4ecf4, 7); m.cyl(0.07, 0.07, 0.07, 0, 0.05, 0, 0x1d2c4a, 5);
  for (let i = 0; i < 7; i++) { const a = 0.3 + i * 0.5, r = 0.12 + i * 0.05; m.box(0.2 + 0.03 * i, 0.04, 0.09, Math.cos(a * 1.0) * r, 0.07 + (i & 1) * 0.015, Math.sin(a * 1.0) * r, i & 1 ? 0xffffff : 0xd8e2ee, { ry: -a - 0.8 }); }
}, { ai: 'drift', speed: 0.5, size: 1, tint: [0xffffff, 0xf0f4fa, 0xe8eef6] });
K('storm', 'Thunderstorm', 'energy', 1, (m) => {
  m.sph(0.32, 0, 0.3, 0, 0x5a6376, { sy: 0.55 }, 6); m.sph(0.26, 0.18, 0.42, 0.04, 0x6e7890, { sy: 0.6 }, 6); m.sph(0.22, -0.2, 0.38, -0.06, 0x4a5266, { sy: 0.6 }, 6);
  m.box(0.04, 0.2, 0.02, 0.05, 0.14, 0.1, 0xffe65a, { rz: 0.4 }); m.box(0.035, 0.18, 0.02, 0.0, -0.02, 0.1, 0xfff2a0, { rz: -0.35 }); m.box(0.01, 0.3, 0.01, -0.2, 0.05, 0.05, 0x9ab4d8); m.box(0.01, 0.3, 0.01, 0.2, 0.05, -0.1, 0x9ab4d8);
}, { ai: 'drift', speed: 0.8, size: 1 });
K('wind', 'Wind farm', 'energy', 1, (m) => { for (let i = 0; i < 4; i++) { const x = ((i & 1) - 0.5) * 0.5, z = ((i >> 1) - 0.5) * 0.5; m.cone(0.03, 0.55, x, 0.28, z, WHITE, 4); m.box(0.02, 0.4, 0.012, x, 0.58, z + 0.04, 0xf4f4f4, { rz: i * 0.6 }); m.box(0.4, 0.02, 0.012, x, 0.58, z + 0.04, 0xf4f4f4, { rz: i * 0.6 }); } }, { size: 1 });
K('solar', 'Solar farm', 'energy', 1, (m) => { m.box(0.9, 0.02, 0.9, 0, 0.01, 0, 0xc8b88a); for (let i = 0; i < 6; i++) m.box(0.8, 0.012, 0.1, 0, 0.1, -0.4 + i * 0.16, 0x2a4a90, { rx: -0.4 }); }, { size: 1 });

// ------------------------------------------------------------------------------------------------------------------------------------------------
// MILITARY
// ------------------------------------------------------------------------------------------------------------------------------------------------
K('carrier', 'Carrier fleet', 'military', 1, (m) => {
  m.box(0.28, 0.1, 0.84, 0, 0, 0, 0x6a7684); m.cone(0.14, 0.2, 0, 0, 0.5, 0x6a7684, 4, { rx: H, sz: 0.4 }); m.box(0.4, 0.02, 0.8, 0.05, 0.06, -0.02, 0x3a4048); m.box(0.02, 0.012, 0.6, 0.05, 0.075, 0, WHITE); m.box(0.08, 0.14, 0.14, 0.24, 0.12, -0.08, GREY); m.cyl(0.015, 0.015, 0.14, 0.24, 0.26, -0.08, GREY, 4);
  m.box(0.1, 0.07, 0.34, -0.34, 0, -0.1, 0x7c8896); m.box(0.05, 0.05, 0.08, -0.34, 0.06, -0.14, WHITE); m.box(0.1, 0.07, 0.3, 0.38, 0, 0.3, 0x7c8896); m.box(0.05, 0.05, 0.08, 0.38, 0.06, 0.26, WHITE);
}, { ai: 'drift', speed: 1, size: 1 });
K('laser', 'Laser battery', 'military', 1, (m) => { m.cyl(0.3, 0.38, 0.12, 0, 0.06, 0, 0x4a525c, 6); m.sph(0.24, 0, 0.14, 0, 0x7a8490, { sy: 0.7 }, 6); m.box(0.07, 0.07, 0.5, 0.07, 0.24, 0.3, DARK); m.box(0.07, 0.07, 0.5, -0.07, 0.24, 0.3, DARK); m.sph(0.045, 0, 0.24, 0.57, 0xff5a4a, {}, 5); m.box(0.03, 0.22, 0.03, 0, 0.42, -0.06, GREY); }, { ai: 'drift', speed: 0, size: 1 });
K('defsat', 'Defence satellite', 'military', 1, (m0) => { const m = up(m0, 0.17); m.box(0.3, 0.3, 0.3, 0, 0, 0, 0x5a6270); m.cone(0.3, 0.14, 0, 0, 0.18, 0xaab2bc, 8, { rx: H }); m.sph(0.07, 0, 0, 0.3, 0xff4a3a, {}, 5); m.box(0.8, 0.02, 0.26, -0.58, 0, -0.04, 0x32408a); m.box(0.8, 0.02, 0.26, 0.58, 0, -0.04, 0x32408a); m.cyl(0.03, 0.03, 0.22, 0, 0.2, -0.1, GREY, 4); }, { ai: 'drift', speed: 3, size: 1 });
K('battlestation', 'Orbital battle station', 'military', 1, (m) => {
  const c = [0, 0.5, 0];
  m.sph(0.5, 0, 0.5, 0, 0xc4ccd6, {}, 10); m.cyl(0.506, 0.506, 0.05, 0, 0.5, 0, 0x4a5566, 12); m.cyl(0.5, 0.5, 0.012, 0, 0.62, 0, 0x6a7686, 12); m.cyl(0.5, 0.5, 0.012, 0, 0.38, 0, 0x6a7686, 12);
  onSphere(c, 0.5, 0.62, 0.0, (x, y, z, e) => { m.cyl(0.18, 0.12, 0.07, x, y, z, 0x5a6678, 10, e); m.cyl(0.11, 0.11, 0.075, x, y + 0.005, z, 0x1c2430, 8, e); m.sph(0.055, x, y + 0.03, z, 0xa8ffd8, {}, 5); });   // the dish
  [[0.3, 1.6], [0.3, -1.6], [-0.35, 1.4], [-0.35, -1.4], [0.1, 2.6], [-0.1, -2.7]].forEach(([la, lo], i) => onSphere(c, 0.5, la, lo, (x, y, z, e) => m.box(0.08, 0.055, 0.08, x, y, z, i & 1 ? 0xffd070 : 0x7ac8ff, e)));
  m.box(0.02, 0.22, 0.02, 0, 1.1, 0, 0x9aa4b2); m.sph(0.03, 0, 1.22, 0, 0xff5a4a, {}, 5);
}, { ai: 'drift', speed: 0, size: 1 });

// ------------------------------------------------------------------------------------------------------------------------------------------------
// drift types
// ------------------------------------------------------------------------------------------------------------------------------------------------
/** the engine water's vertex wave (world.js WATER_VERT) so floating things ride it */
export const waveY = (x, z, t) => Math.sin(x * 0.011 + t * 0.6) * 0.32 + Math.sin(z * 0.017 - t * 0.5 + x * 0.004) * 0.26 + Math.sin((x + z) * 0.031 + t * 0.9) * 0.11;
const dampAng = (a, b, k, dt) => { let d = ((b - a + PI) % TAU + TAU) % TAU - PI; return a + d * (1 - Math.exp(-k * dt)); };
/** swim: wander on the sea, riding the swell; d: { home, rad, spd, turn, h, roll } (spd 0 = a floating platform) */
DRIFT.t3swim = (e, dt, ctx, ents) => {
  const d = e.dr, t = ents.t, hx = d.home ? d.home.x : 0, hz = d.home ? d.home.z : 0, rad = d.rad ?? 60, sp = d.spd ?? e.spd;
  if (sp > 0) {
    e.heading += Math.sin(t * 0.31 + e.phase) * (d.turn ?? 0.5) * dt; const dx = e.x - hx, dz = e.z - hz; if (dx * dx + dz * dz > rad * rad) e.heading = dampAng(e.heading, Math.atan2(-dx, -dz), 2, dt);
    const nx = e.x + Math.sin(e.heading) * sp * dt, nz = e.z + Math.cos(e.heading) * sp * dt, nh = ents.world.heightAt(nx, nz), lim = ents.world.limit ?? 340;
    if (nh < -1.2 && nx * nx + nz * nz < lim * lim) { e.x = nx; e.z = nz; } else e.heading += 2.4 * dt + 0.3;
    e.yaw = e.heading;
  }
  e.y = waveY(e.x, e.z, t) + (d.h ?? 0); e.roll = Math.sin(t * 0.9 + e.phase) * (d.roll ?? 0.05); e.pitch = Math.sin(t * 0.7 + e.phase * 1.3) * 0.03;
};
/** storm: a cloud system: random walk + spin (the whole icon turns), floating just above the surface */
DRIFT.t3storm = (e, dt, ctx, ents) => {
  const d = e.dr, t = ents.t, hx = d.home ? d.home.x : 0, hz = d.home ? d.home.z : 0, rad = d.rad ?? 80, sp = d.spd ?? e.spd, w = ents.world, lim = w.limit ?? 340;
  e.heading += Math.sin(t * 0.17 + e.phase) * 0.4 * dt; const dx = e.x - hx, dz = e.z - hz; if (dx * dx + dz * dz > rad * rad) e.heading = dampAng(e.heading, Math.atan2(-dx, -dz), 1.5, dt);
  const nx = e.x + Math.sin(e.heading) * sp * dt, nz = e.z + Math.cos(e.heading) * sp * dt; if (nx * nx + nz * nz < lim * lim) { e.x = nx; e.z = nz; } else e.heading += 2 * dt + 0.2;
  e.yaw += (d.rate ?? 0.4) * dt; if (e.yaw > TAU) e.yaw -= TAU; const g = w.heightAt(e.x, e.z); e.y = (g > 0 ? g : 0) + (d.h ?? 0.1) + Math.sin(t * 0.5 + e.phase) * 0.05;
};
// military: global fire throttle so a crowded sky never stacks shells (every shell is 0.5-0.8 % of the hero's mass); cooldowns per shooter
const FIRE = { last: -9 };
/** move (d.move: 'swim' | 'orbit' | none) and shoot at the nearest monster that is big enough to matter: d { minR, range, rate, shot: 'shell'|'missile', gun: height of the muzzle in sizes } */
DRIFT.t3fire = (e, dt, ctx, ents) => {
  const d = e.dr; if (d.move === 'swim') DRIFT.t3swim(e, dt, ctx, ents); else if (d.move === 'orbit') DRIFT.orbit(e, dt, ctx, ents);
  if (e.fireT === undefined) e.fireT = 1.5 + (e.phase % 3); e.fireT -= dt; if (e.fireT > 0 || !ctx.fire || !ctx.monsters) return;
  const [m, md] = ents.nearestMon(e, ctx.monsters); if (!m || m.R < (d.minR ?? 3.2)) { e.fireT = 0.6; return; }
  if (md > (d.range ?? 50) + 12 * m.R) { e.fireT = 0.4; return; }
  if (ents.t < FIRE.last) FIRE.last = ents.t - 1;   // a new game restarts the clock
  if (ents.t - FIRE.last < 0.8) { e.fireT = 0.2 + 0.2 * ((e.phase * 7) % 1); return; }
  FIRE.last = ents.t; e.fireT = (d.rate ?? 4.5) * (0.8 + 0.4 * ((e.phase * 13) % 1));
  const yaw = Math.atan2(m.x - e.x, m.z - e.z), sz = e.size; if (d.move !== 'orbit') e.yaw = yaw;
  const mx = e.x + Math.sin(yaw) * sz * 0.5, my = e.y + e.oy + sz * (d.gun ?? 0.3), mz = e.z + Math.cos(yaw) * sz * 0.5;
  ctx.fire(d.shot || 'shell', { x: mx, y: my, z: mz }, m, e);
  const fx = ents.fx; if (fx) { fx.flash(mx, my, mz, Math.min(30, 2 + sz * 0.8), d.col ?? 0xff6a4a); fx.beam(mx, my, mz, (m.x - mx) * 0.7, (m.chest ? m.chest.y : m.y) - my, (m.z - mz) * 0.7, Math.min(20, 1.5 + sz * 0.5), d.col ?? 0xff6a4a); }
};
