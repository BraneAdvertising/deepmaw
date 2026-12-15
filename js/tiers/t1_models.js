// T1 COUNTRY - kind models (final quality). Every kind is def()'d with { tier: 1 }: it joins KIND_LIST only while tier 1 is active (kit.js activateTierKinds).
// Models are built with the Geo helper (t12_geo.js: no hidden faces / bottoms, per-vertex ambient-occlusion gradient, transform stack) so that a whole village costs ~200 triangles
// (the first reference tier spent 573k triangles on phones). Budget: common kinds <= ~100 triangles, rare landmarks <= ~1.5k.
// Conventions: local metres at the kind's nominal `size`, standing on y = 0, front = +z (drift AI turns e.yaw to the heading); `size` is what the eat test and supply maths use.
// Categories (ability counters): life = herds / whales / cow art, vehicle = cars / trains / ships / planes, structure = houses ... cities, nature = trees / woods / peaks,
// energy = wind / power / dams / pylons / refineries, military = tank columns / jets / SAM sites / bases / warships.
import { def, TAU } from './kit.js';
import { Geo, hash } from './t12_geo.js';
import * as P from './t12_parts.js';

const { WALL, ROOF, GLASS, DARK, STEEL, WHITE, RED, YEL, BOX_COLS } = P;
export const KEYS = {};
const K = (id, label, cat, size, fn, o = {}) => { def('t1_' + id, cat, (m) => { const g = new Geo(m); g.ao = 0.28; fn(g, m); }, { tier: 1, name: label, size, ...o }); KEYS[id] = 't1_' + id; return KEYS[id]; };
const TINT_CARS = [0xd23a32, 0x2f5fb8, 0xeeeeee, 0x1b1b1e, 0xb7bcc4, 0xe8c030, 0x2d8a52, 0xe07a24];
const GREENS = [0xffffff, 0xe8f4d8, 0xd8e8c0, 0xf0ffe0, 0xe0d8a0];
const ring = (n, r, f) => { for (let i = 0; i < n; i++) { const a = (i / n) * TAU; f(Math.cos(a) * r, Math.sin(a) * r, i, a); } };

// ================================================================ small stuff (0.1 .. 1.3 m): the first minutes
K('car', 'Car', 'vehicle', 0.2, (g) => P.car(g, 0.2), { ai: 'drift', speed: 2.4, massMul: 1.2, tint: TINT_CARS });
K('lorry', 'Lorry', 'vehicle', 0.34, (g) => {
  g.box(0, 0.02, 0.2, 0.15, 0.13, 0.13, 0xd8dde2, { ao: 0.3 }); g.box(0, 0.12, 0.2, 0.13, 0.05, 0.02, GLASS, { ao: 0 }); g.box(0, 0.02, -0.09, 0.16, 0.17, 0.38, 0xf4f4f2, { ao: 0.32 }); g.box(0, 0, 0, 0.14, 0.03, 0.62, DARK, { ao: 0 });
}, { ai: 'drift', speed: 2.0, massMul: 1.0, tint: [0xffffff, 0xe8c030, 0xd23a32, 0x2f5fb8, 0x4aa05a] });
K('tractor', 'Tractor', 'vehicle', 0.3, (g) => P.tractor(g, 0.3), { ai: 'drift', speed: 0.5, massMul: 1.0, tint: [0xffffff, 0xe85a3a, 0x4a9a4a, 0x3a6ac0] });
K('flock', 'Sheep', 'life', 0.22, (g) => {
  [[-0.05, -0.04, 0.4], [0.06, 0.02, 1.9], [-0.01, 0.07, 3.3]].forEach(([x, z, a], i) => { g.push(x, 0, z, a); g.ball(0, 0.015, 0, 0.034, 0xf3f1ea, { det: 'oct', sz: 1.35, ao: 0.3 }); g.box(0, 0.035, 0.05, 0.026, 0.028, 0.026, 0x2d2a28, { ao: 0 }); g.pop(); });
}, { ai: 'drift', speed: 0.35, massMul: 1.2 });
K('herd', 'Cattle', 'life', 0.45, (g) => {
  [[-0.1, -0.08, 0.5, 0xf0ede6], [0.1, 0.02, 2.0, 0x7a5a3a], [-0.02, 0.13, 3.6, 0x2f2d2c]].forEach(([x, z, a, c]) => { g.push(x, 0, z, a); g.box(0, 0.02, 0, 0.075, 0.07, 0.15, c, { ao: 0.3 }); g.box(0, 0.05, 0.1, 0.05, 0.05, 0.06, c, { ao: 0.1 }); g.box(0, 0.095, 0.0, 0.03, 0.012, 0.07, c === 0xf0ede6 ? 0x2c2a28 : 0xf0ede6, { ao: 0 }); g.pop(); });
}, { ai: 'drift', speed: 0.3, massMul: 0.6 });
K('tree', 'Tree', 'nature', 0.28, (g) => P.tree(g, 0, 0, 0.28, 0), { massMul: 1.0, tint: GREENS });
K('pine', 'Pine', 'nature', 0.4, (g) => P.pine(g, 0, 0, 0.4), { massMul: 1.0, tint: [0xffffff, 0xe8f4e8, 0xd8e8d0] });
K('hay', 'Hay bales', 'nature', 0.26, (g) => { [[-0.07, -0.05, 0.3], [0.07, -0.02, 1.2], [0, 0.08, 2.4]].forEach(([x, z, a]) => P.bale(g, x, z, 0.045, 0xd9b85a, a)); }, { massMul: 1.2, tint: [0xffffff, 0xf0d890, 0xd8c070] });
K('cottage', 'House', 'structure', 0.3, (g) => { P.house(g, 0, 0, 0.2, 0.28, 0.1, 0.06, 0); }, { massMul: 0.8, tint: [0xffffff, 0xf2dcc0, 0xdde6f0, 0xf0d0c0, 0xe8ecd8] });
K('boat', 'Fishing boat', 'vehicle', 0.55, (g) => {
  P.hull(g, 0, 0, 0, 0.5, 0.17, 0.06, 0x2f5f8a, 0xe8e2d0); g.box(0, 0.06, -0.08, 0.11, 0.09, 0.14, 0xf2f2f0, { ao: 0.2 }); g.box(0, 0.12, -0.08, 0.115, 0.03, 0.15, 0xc9473a, { ao: 0 }); g.bar([0, 0.06, 0.1], [0, 0.26, 0.1], 0.012, 0xb0b4b8); g.bar([-0.1, 0.2, 0.1], [0.1, 0.2, 0.1], 0.01, 0xb0b4b8);
}, { ai: 'drift', speed: 0.8, massMul: 0.8, tint: [0xffffff, 0xe8c8b0, 0xd0e0f0, 0xf0e0a0] });

// ================================================================ farms, woods, villages, small landmarks (0.5 .. 6 m)
K('farm', 'Farm', 'structure', 0.8, (g) => {
  g.slab(0, 0, 0, 0.8, 0.8, 0xc4ad58); g.slab(0, 0.003, 0.34, 0.8, 0.1, 0x6e9a3c);
  g.gable(-0.18, 0, -0.2, 0.2, 0.3, 0.1, 0.07, 0xb23a2c, 0x5a4a44, { ao: 0.3 }); P.silo(g, 0.12, -0.28, 0.035, 0.28); P.silo(g, 0.21, -0.28, 0.03, 0.22);
  g.gable(0.22, 0, 0.08, 0.14, 0.18, 0.07, 0.05, 0xf0e6d2, 0x8a4430, { ao: 0.3 }); P.bale(g, -0.2, 0.2, 0.035); P.bale(g, -0.1, 0.25, 0.035, 0xd9b85a, 0.6);
}, { massMul: 0.5 });
K('wood', 'Woodland', 'nature', 1.0, (g) => { P.grove(g, 0, 0, 0.44, 9, 0.34, 3); }, { massMul: 0.45, tint: [0xffffff, 0xe8f4d8, 0xd8e8c0, 0xc8d8b0] });
K('village', 'Village', 'structure', 2.0, (g) => {
  g.slab(0, 0, 0, 1.9, 1.9, 0x8aa65a);
  for (let i = 0; i < 8; i++) { const a = i / 8 * TAU + 0.3, r = 0.5 + 0.26 * hash(i + 3); P.house(g, Math.cos(a) * r, Math.sin(a) * r, 0.3 + 0.12 * hash(i), 0.4 + 0.12 * hash(i + 1), 0.15 + 0.06 * hash(i + 2), 0.1, i, a + 1.57, i % 3 === 0); }
  P.church(g, 0, 0, 1.55, 0.5); for (let i = 0; i < 3; i++) P.tree(g, Math.cos(i * 2.1 + 1) * 0.84, Math.sin(i * 2.1 + 1) * 0.84, 0.3, i, false);
}, { massMul: 0.55 });
K('church', 'Church', 'structure', 1.8, (g) => { g.slab(0, 0, 0, 1.2, 1.5, 0x8aa65a); P.church(g, 0, -0.05, 4.2, 0.1); for (let i = 0; i < 4; i++) P.tree(g, (i - 1.5) * 0.3, 0.66, 0.34, i, false); g.box(-0.4, 0, 0.3, 0.2, 0.01, 0.4, 0x9a9890, { ao: 0 }); }, { massMul: 0.5 });
K('windmill', 'Windmill', 'energy', 0.9, (g) => {
  g.lathe(0, 0, 0, [[0.2, 0], [0.13, 0.5], [0.11, 0.6]], 8, 0xe8dcc4, { ao: 0.32 }); g.cone(0, 0.6, 0, 0.145, 0.16, 8, 0x6a3a2a, { ao: 0.1 });
  for (let b = 0; b < 4; b++) { const a = b * 1.5708 + 0.5, L = 0.42; g.fin([0, 0.66, 0.15], [Math.sin(a) * L, 0.66 + Math.cos(a) * L, 0.15], 0.09, 0xf3ecd8, { roll: 1.5708 - a, taper: 0.9 }); }
}, { massMul: 0.5 });
K('duck', 'Duck water tower', 'energy', 3.0, (g) => {   // humour: the town water tower is a giant rubber duck
  for (const [x, z] of [[-0.5, -0.4], [0.5, -0.4], [-0.5, 0.4], [0.5, 0.4]]) g.bar([x, 0, z], [x * 0.7, 1.25, z * 0.7], 0.12, 0x777d85);
  g.box(0, 1.2, 0, 1.4, 0.1, 1.1, 0x666c74, { ao: 0 });
  g.ball(0, 1.3, 0, 0.95, 0xffd630, { det: 'ico', sy: 0.85, sz: 1.2, ao: 0.28 }); g.ball(0, 2.25, 0.55, 0.5, 0xffd630, { det: 'ico', ao: 0.1 });
  g.cone(0, 2.5, 1.0, 0.2, 0.42, 5, 0xff8a1a, { ao: 0 }); g.tube(0, 2.5, 0.95, 0.13, 0.11, 0.4, 5, 0xff8a1a, { ao: 0 }); for (const s of [-1, 1]) g.box(s * 0.28, 2.75, 0.85, 0.08, 0.08, 0.08, 0x111111, { ao: 0 });
  g.ball(0, 2.1, -0.95, 0.3, 0xffd630, { det: 'oct', sx: 0.5, sz: 1.2, ao: 0.1 });
}, { massMul: 0.3 });
K('lighthouse', 'Lighthouse', 'structure', 2.4, (g) => {
  g.disc(0, 0, 0, 0.55, 8, 0x8a8a84); for (let i = 0; i < 4; i++) g.cyl(0, 0.05 + i * 0.5, 0, 0.3 - i * 0.03, 0.27 - i * 0.03, 0.5, 8, i % 2 ? 0xf0efe8 : 0xc9473a, { ao: 0.22, cap: false });
  g.cyl(0, 2.05, 0, 0.34, 0.34, 0.06, 8, 0x30343a, { ao: 0 }); g.cyl(0, 2.1, 0, 0.19, 0.19, 0.22, 6, 0xfff2b0, { ao: 0 }); g.cone(0, 2.32, 0, 0.26, 0.2, 8, 0xc9473a, { ao: 0 });
  g.box(0.6, 0, -0.1, 0.35, 0.16, 0.3, 0xf0e6d2, { ao: 0.3 });
}, { massMul: 0.4 });
K('ferry', 'Ferry', 'vehicle', 2.6, (g) => {
  P.hull(g, 0, 0, 0, 2.4, 0.64, 0.28, 0xe8e8e0, 0xd0d0c8); g.box(0, 0.28, -0.1, 0.56, 0.22, 1.5, 0xf4f4f0, { ao: 0.25 }); g.box(0, 0.5, -0.2, 0.5, 0.2, 1.0, 0xf4f4f0, { ao: 0.2 }); g.box(0, 0.4, -0.1, 0.58, 0.04, 1.52, GLASS, { ao: 0 }); g.box(0, 0.6, -0.2, 0.52, 0.04, 1.02, GLASS, { ao: 0 });
  g.cyl(0, 0.7, -0.55, 0.08, 0.08, 0.3, 6, 0xc9473a, { ao: 0.1 });
}, { ai: 'drift', speed: 1.2, massMul: 0.5 });
K('train', 'Train', 'vehicle', 2.2, (g) => {
  g.box(0, 0.02, 0.95, 0.1, 0.08, 0.28, 0xc9473a, { ao: 0.3, taper: 0.92 }); g.box(0, 0.1, 0.92, 0.08, 0.03, 0.12, 0xe8e8e0, { ao: 0 });
  for (let i = 0; i < 6; i++) { g.box(0, 0.02, 0.55 - i * 0.34, 0.095, 0.085, 0.31, i % 2 ? 0xe8e8e0 : 0xd6d9d6, { ao: 0.3 }); g.box(0, 0.06, 0.55 - i * 0.34, 0.098, 0.02, 0.3, 0x2a4a8a, { ao: 0 }); }
  g.box(0, 0, 0, 0.09, 0.015, 2.2, DARK, { ao: 0 });
}, { ai: 'drift', speed: 3.2, massMul: 0.6 });
K('pylon', 'Pylon', 'energy', 1.4, (g) => P.pylon(g, 0, 0, 1.4, 0), { massMul: 0.6 });
K('whales', 'Whale pod', 'life', 5, (g) => {
  [[-0.9, 0.3, 0.3, 1], [1.0, -0.6, 0.0, 0.7]].forEach(([x, z, a, k]) => { g.push(x, 0, z, a, k); g.ball(0, -0.4, 0, 0.7, 0x4a5d73, { det: 'ico', sx: 0.85, sz: 2.5, sy: 0.7, ao: 0.2 }); g.fin([0, 0.0, -1.7], [0, 0.35, -2.2], 1.0, 0x4a5d73, { taper: 0.1 }); g.pop(); });
}, { ai: 'drift', speed: 0.9, massMul: 0.5 });
K('cowart', 'Cow art', 'life', 5, (g) => {   // humour: the herd stands in a field spelling MOO
  g.slab(0, 0, 0, 5, 2.2, 0x78a640);
  const L = { M: ['X...X', 'XX.XX', 'X.X.X', 'X...X', 'X...X'], O: ['.XXX.', 'X...X', 'X...X', 'X...X', '.XXX.'] }, word = 'MOO';
  for (let c = 0; c < 3; c++) for (let r = 0; r < 5; r++) for (let q = 0; q < 5; q++) if (L[word[c]][r][q] === 'X') { const x = (c - 1) * 1.65 + (q - 2) * 0.27, z = (r - 2) * 0.37; g.push(x, 0, z, 0.2 * hash(c * 9 + q + r)); g.box(0, 0.02, 0, 0.12, 0.12, 0.22, hash(q + r * 5 + c) < 0.5 ? 0xf0ede6 : 0x2f2d2c, { ao: 0.25, top: true }); g.pop(); }
}, { massMul: 0.5 });

// ================================================================ industry, towns, harbours, leisure (2 .. 18 m)
K('windfarm', 'Wind farm', 'energy', 3.5, (g) => { [[-1.0, -0.7, 0], [0.9, -0.2, 1], [-0.2, 1.0, 2]].forEach(([x, z, i]) => P.turbine(g, x, z, 1.5 + 0.25 * hash(i), 0.3 + i, i * 0.9)); }, { massMul: 0.2 });
K('solar', 'Solar farm', 'energy', 9, (g) => {
  g.slab(0, 0, 0, 9, 6.6, 0x8c9a62); for (let r = 0; r < 5; r++) { const z = (r - 2) * 1.2; g.fin([-4.2, 0.35, z - 0.3], [4.2, 0.75, z + 0.1], 0.9, 0x274a8a, { roll: 0.6, taper: 1 }); g.fin([-4.2, 0.3, z - 0.34], [4.2, 0.7, z + 0.06], 0.1, 0xcfd2d6, { roll: 0.6 }); }
  g.box(4.0, 0, -3.0, 0.9, 0.5, 0.7, 0xdcdedf, { ao: 0.3 });
}, { massMul: 0.5 });
K('power', 'Power station', 'energy', 6, (g) => {
  g.box(0, 0, -0.8, 3.4, 0.9, 1.8, 0x9a9ea4, { ao: 0.3, tcol: 0x6a6e76 }); for (const x of [-1.5, 0.2]) P.coolingTower(g, x, 1.2, 0.85, 2.3, 9, 0xd6d4cc); g.cyl(1.9, 0, -0.6, 0.14, 0.2, 3.4, 6, 0xc9473a, { ao: 0.2 }); g.cyl(1.9, 3.3, -0.6, 0.15, 0.15, 0.3, 6, 0xe8e8e0, { ao: 0 });
  g.ball(-0.9, 2.3, 1.2, 0.5, 0xf0f0f0, { det: 'hex', sy: 0.6, ao: 0 }); g.box(1.2, 0, 0.4, 1.4, 0.6, 1.0, 0xb4b8bc, { ao: 0.3 }); g.slab(0, 0.0, 0, 6, 5, 0x7f8a72);
}, { massMul: 0.6 });
K('refinery', 'Refinery', 'energy', 12, (g) => {
  g.slab(0, 0, 0, 12, 10, 0x8a8c84); for (let r = 0; r < 2; r++) for (let c = 0; c < 4; c++) g.cyl(-4.2 + c * 2.7, 0.0, -2.8 + r * 2.8, 1.15, 1.15, 1.9, 8, c % 2 ? 0xe8e6de : 0xd8d4c8, { ao: 0.3, tcol: 0xaaa89e });
  for (let i = 0; i < 4; i++) g.cyl(-3 + i * 2.0, 0, 3.2, 0.34, 0.26, 3.4 + (i % 2) * 1.2, 6, 0xb7bbbf, { ao: 0.3 }); g.cyl(4.6, 0, 2.9, 0.12, 0.12, 5.4, 5, 0x8a8e92, { ao: 0.2 }); g.cone(4.6, 5.3, 2.9, 0.22, 0.6, 5, 0xff8a2a, { ao: 0 });
  g.bar([-4.4, 1.0, 0.0], [4.0, 1.0, 0.0], 0.18, 0xc9473a); g.box(-4.8, 0, 3.6, 1.8, 1.0, 1.4, 0xcfd3d8, { ao: 0.3 });
}, { massMul: 0.45, glow: false });
K('nuclear', 'Nuclear plant', 'energy', 14, (g) => {
  g.slab(0, 0, 0, 14, 10, 0x80897a); P.coolingTower(g, -3.6, -1.0, 2.1, 7.2, 10, 0xe2e0d8); P.coolingTower(g, 0.6, -1.4, 2.1, 7.2, 10, 0xe2e0d8);
  g.cyl(5.0, 0, 0.8, 1.5, 1.5, 3.0, 9, 0xd8dadc, { ao: 0.3 }); g.ball(5.0, 3.0, 0.8, 1.5, 0xe4e6e8, { det: 'hex', sy: 0.7, ao: 0.08 }); g.box(-1.0, 0, 3.4, 5.2, 1.7, 2.2, 0xb4b8bc, { ao: 0.32, tcol: 0x7a7e84 }); g.cyl(6.0, 0, 3.8, 0.2, 0.28, 5.0, 6, 0xc9473a, { ao: 0.2 });
}, { massMul: 0.4 });
K('dam', 'Dam', 'energy', 14, (g) => {   // wall along local x at z = 0, reservoir on +z
  g.extrude(0, 0, 0, [[-7, 0.2], [7, 0.2], [7, -1.0], [-7, -1.0]], 3.0, 0xc4c6c2, { tcol: 0x8a8e92, hs: [0.8, 0.8, 1, 1], ao: 0.4 }); for (let i = 0; i < 5; i++) g.box(-5 + i * 2.5, 0.0, -1.0, 0.6, 2.4, 0.4, 0x6a6e76, { ao: 0.2 });
  g.box(6.0, 0, -2.2, 2.4, 1.5, 2.0, 0xd0d2d6, { ao: 0.3, tcol: 0x6a6e76 }); g.slab(0, 2.7, 3.6, 13.6, 6.5, 0x3d86ae); g.slab(0, 0, -3.5, 13.6, 4, 0x7a8a6a);
}, { massMul: 0.7 });
K('town', 'Town', 'structure', 8, (g) => {
  g.slab(0, 0, 0, 7.8, 7.8, 0x93a56e); const G = 5, c = 1.45;
  for (let j = 0; j < G; j++) for (let i = 0; i < G; i++) {
    const x = (i - 2) * c, z = (j - 2) * c, d = Math.hypot(x, z) / 4.2, n = hash(i * 7 + j * 13); if (d > 1.05 || n < 0.1) continue;
    const h = 0.35 + 1.05 * (1 - d) * n * n + 0.15 * hash(i + j * 5);
    if (h > 0.62) g.box(x, 0, z, 1.0, h, 1.0, WALL[(i + j) % WALL.length], { ao: 0.3, tcol: ROOF[(i + j) % ROOF.length] }); else P.house(g, x, z, 1.0 + 0.2 * hash(i + j), 0.95, Math.max(0.3, h * 0.75), 0.32, i + 2 * j, (i + j) % 2 ? 0 : 1.57);
  }
  P.church(g, 0.3, 0.3, 5.2, 0.4);
}, { massMul: 0.6 });
K('harbour', 'Harbour', 'structure', 10, (g) => {   // +z side = the sea (yaw is chosen outward by the placer)
  g.box(0, 0, -1, 10, 0.4, 6, 0x9a9890, { ao: 0.3, tcol: 0xa8a69c }); for (const x of [-2.6, 1.6]) { g.box(x, 0.4, 2.0, 0.25, 2.8, 0.25, 0xe0a82a, { ao: 0.2 }); g.box(x, 0.4, 0.4, 0.25, 2.8, 0.25, 0xe0a82a, { ao: 0.2 }); g.box(x, 3.2, 0.2, 0.4, 0.3, 3.8, 0xe0a82a, { ao: 0 }); }
  for (let z = 0; z < 3; z++) for (let x = 0; x < 7; x++) { const h = 1 + Math.floor(hash(x * 3 + z) * 3); for (let k = 0; k < h; k++) g.box(-3.3 + x * 1.05, 0.4 + k * 0.34, -2.7 + z * 0.75, 0.95, 0.34, 0.55, BOX_COLS[(x * 3 + z * 5 + k) % BOX_COLS.length], { ao: 0.2, bottom: false }); }
  g.box(3.3, 0.4, -3.4, 3.0, 1.0, 1.5, 0xcfd3d8, { ao: 0.3, tcol: 0x7a3a2a });
  P.hull(g, -2.2, 0, 4.6, 5.6, 1.5, 0.45, 0x30343a, 0xb83a32); g.box(-2.2, 0.45, 3.0, 0.9, 0.9, 0.9, 0xf0f0ee, { ao: 0.25 }); for (let k = 0; k < 6; k++) g.box(-2.2 + (k % 2 - 0.5) * 0.6, 0.45 + Math.floor(k / 4) * 0.3, 4.2 + (k % 3) * 0.9, 0.55, 0.3, 0.8, BOX_COLS[k % BOX_COLS.length], { ao: 0.2 });
}, { massMul: 0.7 });
K('freighter', 'Freighter', 'vehicle', 6, (g) => {
  P.hull(g, 0, 0, 0, 5.8, 1.4, 0.75, 0x30343a, 0xb83a32);
  for (let z = 0; z < 5; z++) for (let k = 0; k < 3; k++) for (let h = 0; h < 2 + (z + k) % 2; h++) g.box((k - 1) * 0.45, 0.75 + h * 0.27, 1.5 - z * 0.8, 0.42, 0.26, 0.76, BOX_COLS[(z * 3 + k * 5 + h) % BOX_COLS.length], { ao: 0.2, bottom: false });
  g.box(0, 0.75, -2.3, 1.1, 0.9, 0.8, 0xf0f0ee, { ao: 0.25 }); g.cyl(0, 1.65, -2.55, 0.14, 0.14, 0.4, 6, 0x303030, { ao: 0 });
}, { ai: 'drift', speed: 0.9, massMul: 0.7 });
K('stadium', 'Stadium', 'structure', 9, (g) => {
  g.slab(0, 0, 0, 9, 8, 0x8a8c84); g.lathe(0, 0, 0, [[3.4, 0], [3.5, 1.6], [2.6, 1.9], [2.1, 0.6]], 12, 0xd2d0c8, { ao: 0.3 }); g.disc(0, 0.05, 0, 2.0, 12, 0x4a9a44, { sz: 1.3 });
  for (const [x, z] of [[-3.6, -3.2], [3.6, -3.2], [-3.6, 3.2], [3.6, 3.2]]) { g.bar([x, 0, z], [x, 3.0, z], 0.12, 0x8a929a); g.box(x, 3.0, z, 0.6, 0.18, 0.3, 0xfff6c8, { ao: 0 }); }
}, { massMul: 0.45 });
K('themepark', 'Theme park', 'structure', 14, (g) => {
  g.slab(0, 0, 0, 14, 11, 0x92a864); const n = 14, R = 3.4;
  g.push(-2.8, 0, 0, 0); for (let i = 0; i < n; i++) { const a = i / n * TAU, b = (i + 1) / n * TAU; g.bar([Math.cos(a) * R, R + 0.5 + Math.sin(a) * R, 0], [Math.cos(b) * R, R + 0.5 + Math.sin(b) * R, 0], 0.14, i % 2 ? 0xe8e8e8 : 0xe0504a); g.bar([0, R + 0.5, 0], [Math.cos(a) * R, R + 0.5 + Math.sin(a) * R, 0], 0.06, 0xcfd2d6); if (i % 2 === 0) g.box(Math.cos(a) * R, R + 0.15 + Math.sin(a) * R, 0, 0.5, 0.45, 0.5, [0xf0c030, 0x3a8ad0, 0xe0504a][i % 3], { ao: 0.2 }); } g.bar([0, 0, 0], [-1.8, 0.6, 0], 0.12, 0xcfd2d6); g.bar([0, 0, 0], [1.8, 0.6, 0], 0.12, 0xcfd2d6); g.pop();
  for (let i = 0; i < 9; i++) { const x0 = 1.0 + i * 0.6, h = 1.1 + 1.9 * Math.abs(Math.sin(i * 0.8)), x1 = x0 + 0.6, h1 = 1.1 + 1.9 * Math.abs(Math.sin((i + 1) * 0.8)); g.bar([x0, h, 2.5], [x1, h1, 2.5], 0.12, 0xd8442a); g.bar([x0, 0, 2.5], [x0, h, 2.5], 0.07, 0x8a929a); }
  for (const [x, z, c] of [[3.0, -3.2, 0xe0504a], [4.6, -2.6, 0xf0c030], [5.4, -4.2, 0x3a8ad0]]) { g.cyl(x, 0, z, 0.6, 0.6, 0.5, 8, 0xf4f0e6, { ao: 0.2 }); g.cone(x, 0.5, z, 0.75, 0.8, 8, c, { ao: 0.1 }); }
}, { massMul: 0.4 });
K('castle', 'Castle', 'structure', 8, (g) => {
  g.cone(0, 0, 0, 5.0, 1.6, 9, 0x6f9a48, { ao: 0.3 }); g.box(0, 1.5, 0, 4.4, 1.4, 4.4, 0xcfc6b2, { ao: 0.38, tcol: 0xa8a090 });
  for (const [x, z] of [[-2.3, -2.3], [2.3, -2.3], [-2.3, 2.3], [2.3, 2.3]]) { g.cyl(x, 1.4, z, 0.7, 0.7, 2.2, 7, 0xd8cfba, { ao: 0.35, cap: false }); g.cone(x, 3.6, z, 0.9, 1.1, 7, 0xb0452e, { ao: 0.1 }); }
  g.box(0, 2.9, 0, 1.6, 1.8, 1.6, 0xe0d8c2, { ao: 0.3, tcol: 0xb0452e }); g.cone(0, 4.7, 0, 1.1, 1.4, 4, 0x3a62a8, { ao: 0, ry: 0.785 }); g.box(0, 1.5, 2.25, 0.8, 0.9, 0.1, 0x4a3a2a, { ao: 0 });
}, { massMul: 0.5 });
K('ski', 'Ski resort', 'structure', 10, (g) => {
  g.extrude(0, 0, 0, [[-4.6, -3], [4.6, -3], [3, 3.6], [-3, 3.6]], 0.9, 0xf2f6f8, { tcol: 0xf6f9fb, hs: [1, 1, 0.1, 0.1], ao: 0.3 });
  for (let i = 0; i < 4; i++) { const t = i / 3; g.bar([-1.2 + t * 0.2, 0.2 + (1 - t) * 0.85, -2.6 + t * 5.2], [-1.2 + t * 0.2, 0.9 + (1 - t) * 0.85, -2.6 + t * 5.2], 0.1, 0x6a6e76); }
  g.bar([-1.2, 1.05, -2.6], [-1.0, 0.45, 2.6], 0.05, 0x2a2c30); for (let i = 0; i < 5; i++) g.gable(2.2 + (i % 2) * 0.1, 0.1, -1.4 + i * 1.0, 0.8, 1.1, 0.5, 0.4, 0x8a5a38, 0xb04a34, { ridgeX: false });
  for (let i = 0; i < 6; i++) P.pine(g, -3.2 + hash(i) * 0.6, -2.2 + i * 0.9, 1.0 + 0.3 * hash(i + 2), i, false);
}, { massMul: 0.5 });
K('airport', 'Airport', 'vehicle', 16, (g) => {
  g.slab(0, 0, 0, 15, 15, 0x84946e); g.slab(0, 0.02, 4.2, 15, 1.5, 0x3a3c40); for (let i = 0; i < 12; i++) g.slab(-6.4 + i * 1.17, 0.04, 4.2, 0.5, 0.1, 0xf0f0f0); g.slab(-4, 0.02, 0.4, 1.0, 7.5, 0x4a4c50); g.slab(1.5, 0.02, -1.0, 5.2, 3.4, 0x6a6c70);
  g.box(1.5, 0, -2.1, 4.4, 0.9, 1.6, 0xe6e8ea, { ao: 0.3, tcol: 0x6a6e76 }); g.box(1.5, 0.35, -1.3, 4.2, 0.4, 0.06, GLASS, { ao: 0 }); g.cyl(4.4, 0, -2.6, 0.16, 0.2, 2.2, 6, 0xdfe2e4, { ao: 0.2 }); g.box(4.4, 2.2, -2.6, 0.9, 0.5, 0.9, GLASS, { ao: 0, tcol: 0x6a6e76 });
  P.airliner(g, -2, 0.0, -0.6, 0.3, 2.4); P.airliner(g, -0.4, 0, 0.5, 0.2, 2.4); P.airliner(g, 4.6, 0, 0.5, 2.9, 2.4); g.cyl(-6, 0, -5, 0.55, 0.55, 0.9, 6, 0xc9473a, { ao: 0.2 });
}, { massMul: 0.35 });
K('milbase', 'Military base', 'military', 14, (g) => {
  g.slab(0, 0, 0, 14, 11, 0x7f8a64); g.slab(0, 0.02, 3.6, 14, 1.4, 0x55575a);
  for (let i = 0; i < 3; i++) g.gable(-4.6 + i * 2.7, 0, -3.0, 2.2, 2.6, 0.9, 0.9, 0x8a9078, 0x6a7058, { ao: 0.32 });
  g.cyl(4.4, 0, -3.0, 0.2, 0.2, 2.2, 6, 0x8a8e92, { ao: 0.2 }); g.ball(4.4, 2.0, -3.0, 0.8, 0xe8ecef, { det: 'hex', ao: 0.1 });
  for (const x of [-2.6, 0.2, 3.0]) P.tank(g, x, 0.2, 0.4, 1.7); for (const s of [-1, 1]) { g.box(s * 5.4, 0, 0.5, 1.1, 0.35, 2.0, 0x4a5a35, { ao: 0.3 }); g.bar([s * 5.4 - 0.25, 0.4, 0.2], [s * 5.4 - 0.25, 1.9, 1.4], 0.22, 0xd8d8d0); g.bar([s * 5.4 + 0.25, 0.4, 0.2], [s * 5.4 + 0.25, 1.9, 1.4], 0.22, 0xd8d8d0); }
  g.bar([-6.8, 0, -5.0], [-6.8, 3.0, -5.0], 0.08, 0xcfd2d6); g.box(-6.5, 2.5, -5.0, 0.6, 0.4, 0.02, RED, { ao: 0 });
}, { massMul: 0.4, ai: 'drift' });
K('city', 'City', 'structure', 22, (g) => { P.skyline(g, 21, 7, 1.2, 11, 1, { gap: 0.1, p: 2.2, crown: true, setback: 0.3 }); }, { massMul: 0.45 });
K('capital', 'Capital', 'structure', 34, (g) => {
  P.skyline(g, 33, 9, 1.6, 17, 7, { gap: 0.09, p: 1.8, crown: true, setback: 0.4, ground: 0x777a80 });
  g.lathe(8.5, 0, -8, [[0.7, 0], [0.4, 14], [0.3, 22], [0.9, 24], [0.3, 25]], 6, 0xd8d8d4, { ao: 0.25 });
  g.ball(8.5, 24.5, -8, 1.0, 0xe0504a, { det: 'hex', ao: 0 });   // TV tower
  for (const s of [-1, 1]) g.bar([s * 2.4 - 12, 0, 9], [s * 2.4 - 12, 9, 9], 0.9, 0xd0b45a); g.bar([-14.4, 9, 9], [-9.6, 9, 9], 1.0, 0xd0b45a);   // the gate
  g.cyl(-11, 0, -9, 2.4, 2.2, 2.0, 10, 0xe8e4d8, { ao: 0.3 }); g.ball(-11, 2.0, -9, 2.2, 0xcfd8d8, { det: 'hex', sy: 0.8, ao: 0.1 });   // parliament dome
}, { massMul: 0.3 });
K('peak', 'Mountain', 'nature', 30, (g) => {
  g.cone(0, 0, 0, 14, 26, 8, 0x7d6e5c, { ao: 0.45 }); g.cone(0, 17, 0, 4.9, 9.2, 8, 0xf5f7f9, { ao: 0.1 }); g.cone(9, 0, 3, 8.5, 15, 7, 0x6f6252, { ao: 0.45 }); g.cone(9, 9.5, 3, 3.0, 5.6, 7, 0xf2f4f6, { ao: 0.1 });
  g.cone(-8, 0, -4, 6.6, 10, 7, 0x84725f, { ao: 0.45 }); g.cone(-3, 0, 8, 8, 12, 7, 0x77695a, { ao: 0.45 }); g.cone(0, 0, 0, 15, 2.6, 10, 0x4f8a3e, { ao: 0.4 });
}, { massMul: 0.6, passable: true });   // passable: the hero strolls over it (a range of peaks must never wall the hero in)
K('crag', 'Crag', 'nature', 11, (g) => {
  g.ball(0, 0, 0, 4.2, 0x7a7062, { det: 'ico', sy: 1.1, sx: 1.2, ao: 0.4 }); g.ball(3.4, 0, 1.4, 2.8, 0x6e6458, { det: 'ico', ao: 0.4 }); g.ball(-2.6, 0, -1.6, 2.2, 0x887c6c, { det: 'ico', ao: 0.4 }); g.cone(0, 3.6, 0, 1.8, 2.2, 6, 0xf2f4f6, { ao: 0 });
}, { massMul: 0.6, passable: true });

// ================================================================ military (the air-defence belt that finally takes an interest)
K('tanks', 'Tank column', 'military', 1.3, (g) => { for (let i = 0; i < 3; i++) P.tank(g, 0, -0.4 + i * 0.5, 0, 0.42); }, { ai: 'drift', speed: 1.5, massMul: 0.8, solid: true });
K('jets', 'Fighter jets', 'military', 3.2, (g) => { P.jet(g, -0.7, 0, -0.2, 0.05, 1.5); P.jet(g, 0.8, 0.0, 0.5, -0.05, 1.5); }, { ai: 'drift', speed: 14, massMul: 0.6 });
K('sam', 'SAM battery', 'military', 1.8, (g) => { g.slab(0, 0, 0, 1.8, 1.4, 0x7a8660); for (let i = 0; i < 2; i++) { g.box(-0.4 + i * 0.8, 0, -0.2, 0.55, 0.18, 0.9, 0x4a5a35, { ao: 0.3 }); g.bar([-0.55 + i * 0.8, 0.2, -0.4], [-0.55 + i * 0.8, 0.7, 0.35], 0.11, 0xd8d8d0); g.bar([-0.25 + i * 0.8, 0.2, -0.4], [-0.25 + i * 0.8, 0.7, 0.35], 0.11, 0xd8d8d0); } g.ball(0.0, 0.0, 0.55, 0.22, 0xe8ecef, { det: 'hex', ao: 0.1 }); }, { massMul: 0.8, ai: 'drift' });
K('warship', 'Warship', 'military', 8, (g) => {
  P.hull(g, 0, 0, 0, 7.6, 1.2, 0.5, 0x7a8590, 0x6a747e); g.box(0, 0.5, -1.2, 0.9, 0.7, 2.0, 0x8a959f, { ao: 0.3, taper: 0.85 }); g.box(0, 1.2, -1.2, 0.6, 0.5, 0.9, 0x6a747e, { ao: 0.2 }); g.bar([0, 1.7, -1.2], [0, 2.7, -1.2], 0.06, 0x9aa0a8);
  g.ball(0, 0.5, 2.0, 0.5, 0x7a8590, { det: 'oct', ao: 0.2 }); g.bar([0, 0.8, 2.0], [0, 0.85, 3.1], 0.1, 0x555a62); g.box(0, 0.5, -3.0, 0.8, 0.12, 1.2, 0x555a62, { ao: 0 });
}, { ai: 'drift', speed: 1.8, massMul: 0.5 });

/** kind keys in registration order (T1.kinds = their labels) */
export const KIND_KEYS = Object.values(KEYS);
export const ALL_NAMES = () => KIND_KEYS;
