// T2 CONTINENT - kind models. Every kind is def()'d with { tier: 2 } (joins KIND_LIST only while tier 2 is active, see kit.js activateTierKinds).
// Same conventions as t1_models.js (Geo low-poly builder, local metres at the kind's nominal size, y up, front = +z, ao gradient baked into the vertex colours).
// What is different here is the SCALE JOKE: a hero of radius 1.4 .. 30 m walks over a continent, so a "village" is a dot cluster 1.3 m wide, a "metropolis" a glittering mosaic of 90 towers,
// herds are a handful of beasts, forests are a clump of trees. Budget: common kinds <= ~150 triangles, towns / cities a few hundred, rare landmarks <= ~1.5k.
// Categories: life = herds / elephants / penguins / camels / whales, vehicle = traffic / freight / airliners / fishing fleets / cargo, structure = villages ... metropolis, mega-bridge, space-port,
// pyramids, nature = trees / jungle / dunes / mesas / ranges / volcano / glacier / storm, energy = wind / solar tower / oil / nuclear / mega dam, military = army / air wing / naval base / carrier group / silos.
import { def, TAU } from './kit.js';
import { Geo, hash } from './t12_geo.js';
import * as P from './t12_parts.js';

const { WALL, ROOF, GLASS, DARK, STEEL, WHITE, RED, YEL, BOX_COLS } = P;
export const KEYS = {};
const K = (id, label, cat, size, fn, o = {}) => { def('t2_' + id, cat, (m) => { const g = new Geo(m); g.ao = 0.28; fn(g, m); }, { tier: 2, name: label, size, ...o }); KEYS[id] = 't2_' + id; return KEYS[id]; };
const TINT_CARS = [0xd23a32, 0x2f5fb8, 0xeeeeee, 0x1b1b1e, 0xb7bcc4, 0xe8c030, 0x2d8a52, 0xe07a24];
const poly = (n, r, rot = 0, sx = 1, sz = 1) => { const o = []; for (let i = 0; i < n; i++) { const a = rot + (i / n) * TAU; o.push([Math.cos(a) * r * sx, Math.sin(a) * r * sz]); } return o; };
const GREENS = [0xffffff, 0xe8f4d8, 0xd8e8c0, 0xf0ffe0, 0xffe6b8];
const GLASS_COLS = [0x4f8aa8, 0x6aa6c8, 0x7e98b4, 0xc8b070, 0x9fb2c4, 0x5a7898, 0xe0c27a, 0xb4c4d2];

/** a four-legged animal pointing +z: legs block + body + head (28 triangles) */
const beast = (g, x, z, yaw, L, col, hcol = col, o = {}) => {
  g.push(x, 0, z, yaw);
  g.box(0, 0, 0, L * 0.26, L * (o.leg ?? 0.28), L * 0.78, hcol, { top: false, ao: 0.1 });
  g.box(0, L * (o.leg ?? 0.28), -L * 0.02, L * (o.wid ?? 0.4), L * (o.hgt ?? 0.34), L * 0.96, col, { ao: 0.3, taper: 0.92 });
  g.box(0, L * ((o.leg ?? 0.28) + (o.hy ?? 0.14)), L * 0.58, L * 0.24, L * 0.24, L * 0.3, hcol, { ao: 0.15 });
  g.pop();
};

// ================================================================ life (herds as dots, penguins, elephants, camels, whales)
K('herd', 'Wildebeest herd', 'life', 0.55, (g) => {
  [[-0.14, -0.12, 0.4, 0.2], [0.1, -0.1, 0.1, 0.22], [-0.02, 0.09, 0.9, 0.2], [0.17, 0.12, -0.3, 0.18], [-0.19, 0.12, 0.2, 0.17]].forEach(([x, z, a, L], i) => beast(g, x, z, a, L, i % 2 ? 0x6e675c : 0x5b564e, 0x3a3733));
}, { ai: 'drift', speed: 0.5, massMul: 1.0 });
K('eleph', 'Elephants', 'life', 1.7, (g) => {
  [[-0.35, -0.2, 0.3, 0.9], [0.4, 0.05, -0.2, 0.75], [0.0, 0.5, 0.6, 0.42]].forEach(([x, z, a, L]) => {
    g.push(x, 0, z, a); beast(g, 0, 0, 0, L, 0x8c8a84, 0x7c7a74, { leg: 0.34, wid: 0.5, hgt: 0.44, hy: 0.2 });
    g.bar([0, L * 0.62, L * 0.7], [0, L * 0.18, L * 0.86], L * 0.07, 0x7c7a74); for (const s of [-1, 1]) g.fin([s * L * 0.2, L * 0.7, L * 0.5], [s * L * 0.32, L * 0.55, L * 0.46], L * 0.28, 0x75736d, { roll: 1.0 });
    g.pop();
  });
}, { ai: 'drift', speed: 0.35, massMul: 1.0 });
K('penguins', 'Penguin colony', 'life', 0.8, (g) => {
  g.slab(0, 0, 0, 0.8, 0.8, 0xe3eef5);
  for (let i = 0; i < 7; i++) { const a = i * 2.4, r = 0.08 + 0.26 * hash(i * 3 + 1), x = Math.cos(a) * r, z = Math.sin(a) * r, h = i === 0 ? 0.17 : 0.1 + 0.03 * hash(i); g.push(x, 0.002, z, a + 3.2); g.box(0, 0, 0, h * 0.42, h, h * 0.36, 0x23262c, { ao: 0.1, taper: 0.7 }); g.box(0, h * 0.06, h * 0.17, h * 0.3, h * 0.6, h * 0.05, 0xf4f4f0, { top: false, ao: 0 }); g.pop(); }
  g.box(0.0, 0.17, 0.0, 0.05, 0.03, 0.05, 0xd8423a, { ao: 0 });   // humour: the big one wears a party hat
}, { ai: 'drift', speed: 0.1, massMul: 1.0 });
K('camels', 'Camel caravan', 'life', 1.3, (g) => {
  [[-0.3, -0.35, 0.1], [0.05, 0.0, 0.2], [0.4, 0.4, 0.05]].forEach(([x, z, a]) => { g.push(x, 0, z, a); beast(g, 0, 0, 0, 0.55, 0xc4a06a, 0xa88858, { leg: 0.34, hgt: 0.3, hy: 0.24 }); g.ball(0, 0.62 * 0.3 + 0.18, -0.05, 0.1, 0xb89460, { det: 'oct', ao: 0.1 }); g.bar([0, 0.25, 0.28], [0, 0.46, 0.4], 0.07, 0xa88858); g.pop(); });
}, { ai: 'drift', speed: 0.3, massMul: 1.0 });
K('whales', 'Whale pod', 'life', 6, (g) => {
  [[-1.2, 0.5, 0.3, 1], [1.4, -0.8, 0.0, 0.75], [0.2, 1.8, -0.4, 0.55]].forEach(([x, z, a, k]) => { g.push(x, 0, z, a, k); g.ball(0, -0.5, 0, 0.8, 0x4a6a8a, { det: 'ico', sx: 0.85, sz: 2.6, sy: 0.7, ao: 0.2 }); g.fin([0, 0.0, -1.9], [0, 0.4, -2.5], 1.2, 0x4a6a8a, { taper: 0.1 }); g.fin([0, 0.1, -1.6], [0, 0.35, -1.7], 0.35, 0x3a587a, { roll: 1.57 }); g.pop(); });
  g.cone(-1.2, 0.3, 1.1, 0.12, 0.6, 5, 0xe8f4fa, { ao: 0 });   // the obligatory spout
}, { ai: 'drift', speed: 0.9, massMul: 0.5 });

// ================================================================ vehicles (traffic dots, freight, air traffic, fishing fleets, cargo)
K('traffic', 'Traffic', 'vehicle', 0.4, (g) => { for (let i = 0; i < 3; i++) { g.push(0, 0, -0.26 + i * 0.26, 0); P.car(g, 0.2); g.pop(); } }, { ai: 'drift', speed: 2.8, massMul: 1.2, tint: TINT_CARS });
K('freight', 'Freight train', 'vehicle', 4.2, (g) => {
  g.box(0, 0.05, 1.9, 0.34, 0.3, 0.7, 0xc9473a, { ao: 0.3, taper: 0.92 }); g.box(0, 0.35, 1.78, 0.28, 0.1, 0.3, 0xe8e8e0, { ao: 0 });
  for (let i = 0; i < 9; i++) g.box(0, 0.05, 1.2 - i * 0.42, 0.33, 0.28, 0.38, BOX_COLS[(i * 3 + 1) % BOX_COLS.length], { ao: 0.3 });
  g.box(0, 0, 0, 0.3, 0.05, 4.2, DARK, { ao: 0 });
}, { ai: 'drift', speed: 3.6, massMul: 0.6 });
K('airliner', 'Airliners', 'vehicle', 3.4, (g) => { P.airliner(g, -0.8, 0, -0.3, 0.1, 2.0); P.airliner(g, 0.9, 0.25, 0.6, -0.05, 1.8, 0xdde6f4); }, { ai: 'drift', speed: 9, massMul: 0.5 });
K('fleet', 'Fishing fleet', 'vehicle', 2.6, (g) => {
  [[-0.8, -0.5, 0.4], [0.5, -0.6, 2.2], [0.9, 0.5, 0.9], [-0.3, 0.7, 3.6], [-1.0, 0.4, 1.4]].forEach(([x, z, a], i) => {
    g.push(x, 0, z, a); g.extrude(0, 0, 0, [[-0.14, -0.3], [0.14, -0.3], [0.1, 0.15], [0, 0.34], [-0.1, 0.15]], 0.1, i % 2 ? 0x2f5a9a : 0xc9473a, { tcol: 0xd6c8a8, ao: 0.3 }); g.box(0, 0.1, -0.12, 0.14, 0.12, 0.14, 0xf2f2ee, { ao: 0.2 }); g.pop();
  });
}, { ai: 'drift', speed: 0.8, massMul: 0.7 });
K('cargo', 'Container ship', 'vehicle', 8, (g) => {
  P.hull(g, 0, 0, 0, 8, 1.7, 0.8, 0x2f3a4a, 0xb83a32);
  for (let z = 0; z < 5; z++) for (let k = 0; k < 2; k++) for (let h = 0; h < 2 + ((z + k) & 1); h++) g.box((k - 0.5) * 0.7, 0.8 + h * 0.34, 1.9 - z * 1.0, 0.64, 0.33, 0.94, BOX_COLS[(z * 3 + k * 5 + h) % BOX_COLS.length], { ao: 0.2, bottom: false });
  g.box(0, 0.8, -3.3, 1.4, 1.2, 1.0, 0xf0f0ee, { ao: 0.25 }); g.cyl(0, 2.0, -3.5, 0.17, 0.17, 0.5, 6, 0x303030, { ao: 0 });
}, { ai: 'drift', speed: 1.2, massMul: 0.7 });

// ================================================================ settlements: villages are dot clusters, a metropolis is a glittering mosaic
K('hamlet', 'Village', 'structure', 1.3, (g) => {
  g.slab(0, 0, 0, 1.3, 1.3, 0x9aaa62);
  for (let i = 0; i < 6; i++) { const a = i / 6 * TAU + 0.4, r = 0.18 + 0.2 * hash(i + 3); P.house(g, Math.cos(a) * r, Math.sin(a) * r, 0.24 + 0.08 * hash(i), 0.3 + 0.08 * hash(i + 1), 0.12 + 0.04 * hash(i + 2), 0.08, i + 1, a + 1.57, false); }
  P.tree(g, 0.5, -0.45, 0.2, 1, false);
}, { massMul: 0.6, tint: [0xffffff, 0xf4e8d8, 0xe8f0e0, 0xf6e4d0] });
K('town', 'Town', 'structure', 4.6, (g) => {
  g.slab(0, 0, 0, 4.4, 4.4, 0xa0ae6c); const G = 4, c = 1.0;
  for (let j = 0; j < G; j++) for (let i = 0; i < G; i++) {
    const x = (i - 1.5) * c, z = (j - 1.5) * c, d = Math.hypot(x, z) / 2.4, n = hash(i * 7 + j * 13 + 5); if (n < 0.12) continue;
    const h = 0.25 + 0.75 * (1 - d * 0.7) * n * n + 0.1 * hash(i + j * 5);
    if (h > 0.5) g.box(x, 0, z, 0.78, h, 0.78, WALL[(i + j) % WALL.length], { ao: 0.3, tcol: ROOF[(i + j) % ROOF.length] }); else P.house(g, x, z, 0.78, 0.7, Math.max(0.22, h * 0.7), 0.24, i + 2 * j, (i + j) % 2 ? 0 : 1.57, false);
  }
  P.church(g, 0.1, 0.1, 3.2, 0.4);
}, { massMul: 0.6 });
K('city', 'City', 'structure', 11, (g) => { P.skyline(g, 10.5, 5, 0.8, 5.4, 4, { gap: 0.1, p: 2.0, crown: true, setback: 0.3, pal: GLASS_COLS, ground: 0x727880 }); g.cyl(3.4, 0, -3.8, 0.12, 0.18, 3.2, 6, 0xe8e8e4, { ao: 0.2 }); }, { massMul: 0.5 });
K('metro', 'Metropolis', 'structure', 32, (g) => {
  P.skyline(g, 30, 9, 1.6, 18, 13, { gap: 0.07, p: 1.55, crown: true, setback: 0.55, pal: GLASS_COLS, ground: 0x6a7078 });
  g.lathe(10, 0, -10, [[0.9, 0], [0.5, 18], [0.34, 27]], 6, 0xe8e8e4, { ao: 0.25 }); g.ball(10, 20, -10, 1.9, 0xcfe0e8, { det: 'hex', sy: 0.55, ao: 0.1 }); g.cone(10, 27, -10, 0.24, 6.5, 4, 0xe0504a, { ao: 0 });
  g.bar([-14.5, 0, 12], [-14.5, 11, 12], 1.1, 0xd0b45a); g.bar([-9.5, 0, 12], [-9.5, 11, 12], 1.1, 0xd0b45a); g.bar([-15, 11, 12], [-9, 11, 12], 1.3, 0xd0b45a);   // the arch
  g.cyl(13.5, 0, 12, 1.5, 1.4, 1.2, 9, 0xeae6da, { ao: 0.3 }); g.ball(13.5, 1.2, 12, 1.5, 0xd8e6ea, { det: 'hex', sy: 0.8, ao: 0.1 });   // parliament dome
}, { massMul: 0.25 });
K('megabridge', 'Mega-bridge', 'structure', 28, (g) => {   // axis along z; towers at z = +-8; International-Orange suspension bridge
  const OR = 0xd0482e, L = 28, H = 9.5;
  g.box(0, 2.7, 0, 1.9, 0.3, L, 0x6a6e76, { ao: 0.2, tcol: 0x4e5258 }); g.box(0, 2.0, 0, 1.0, 0.7, L - 0.5, 0xb4b6b4, { ao: 0.3, top: false });
  for (const z of [-8, 8]) { for (const s of [-1, 1]) g.bar([s * 1.2, 0, z], [s * 1.0, H, z], 0.5, OR); g.bar([-1.2, 4.6, z], [1.2, 4.6, z], 0.38, OR); g.bar([-1.1, 7.6, z], [1.1, 7.6, z], 0.38, OR); g.bar([-1.1, H, z], [1.1, H, z], 0.44, OR); }
  for (const s of [-1, 1]) {   // main cables (catenary between the towers) and the backstays to the shore
    let p = [s * 1.1, H, -8]; for (let i = 1; i <= 8; i++) { const t = i / 8, z = -8 + 16 * t, y = 3.4 + (H - 3.4) * Math.pow(Math.abs(t * 2 - 1), 2); g.fin(p, [s * 1.1, y, z], 0.1, 0x8a2a1c, { roll: 1.57 }); p = [s * 1.1, y, z]; }
    g.fin([s * 1.1, H, -8], [s * 1.1, 2.9, -L / 2], 0.1, 0x8a2a1c, { roll: 1.57 }); g.fin([s * 1.1, H, 8], [s * 1.1, 2.9, L / 2], 0.1, 0x8a2a1c, { roll: 1.57 });
  }
  g.box(0, 0, -L / 2 + 1, 2.2, 2.7, 2.6, 0xb4b6b4, { ao: 0.35, tcol: 0x6a6e76 }); g.box(0, 0, L / 2 - 1, 2.2, 2.7, 2.6, 0xb4b6b4, { ao: 0.35, tcol: 0x6a6e76 });
  for (const z of [-8, 8]) g.box(0, 0, z, 2.6, 2.4, 1.4, 0xa6a8a6, { ao: 0.4, tcol: 0x6a6e76 });
}, { massMul: 0.5 });
K('spaceport', 'Space port', 'structure', 24, (g) => {
  g.slab(0, 0, 0, 24, 20, 0x8e9684); g.disc(-3, 0.03, 0, 7, 12, 0x6c7076); g.disc(-3, 0.05, 0, 4.6, 10, 0x545a60);
  g.lathe(-3, 0.1, 0, [[1.3, 0], [1.45, 1.2], [1.45, 11], [0.95, 15.5], [0, 18.5]], 8, 0xf4f4f0, { ao: 0.2 }); g.lathe(-3, 0.1, 0, [[1.47, 3.0], [1.47, 4.4]], 8, 0xd8423a, { ao: 0 }); g.lathe(-3, 0.1, 0, [[0.97, 15.0], [0.0, 18.5]], 8, 0xd8423a, { ao: 0 });
  for (let i = 0; i < 4; i++) { const a = i * TAU / 4 + 0.78; g.fin([-3 + Math.cos(a) * 1.4, 1.2, Math.sin(a) * 1.4], [-3 + Math.cos(a) * 3.0, 0.2, Math.sin(a) * 3.0], 2.4, 0xd8423a, { roll: a, taper: 0.2 }); }
  for (const [x, z] of [[1.9, -1.2], [1.9, 1.2]]) g.bar([x, 0.1, z], [x, 16, z], 0.5, 0xd0b45a); for (let k = 1; k <= 5; k++) g.bar([1.9, k * 3, -1.2], [1.9, k * 3, 1.2], 0.3, 0xd0b45a); g.bar([1.9, 14, 0], [-1.6, 14, 0], 0.34, 0xd0b45a);
  g.gable(8.5, 0, -6, 7, 5, 3.2, 1.6, 0xe8eaec, 0x9aa2aa, { ao: 0.3 }); g.box(9, 0, 4.5, 4, 2.2, 2.6, 0xd0d4d8, { ao: 0.3, tcol: 0x7a8088 }); g.cyl(9, 2.2, 4.5, 0.15, 0.15, 1.6, 5, 0x9aa0a8, { ao: 0 }); g.ball(9, 3.6, 4.5, 0.9, 0xf0f0f0, { det: 'hex', sy: 0.5, ao: 0 });
  for (const x of [-9.5, -7.5]) g.ball(x, 0, 7.2, 1.0, 0xe8e6de, { det: 'hex', ao: 0.25 });
  g.box(-9, 0, -8, 2.4, 1.0, 1.4, 0xd8423a, { ao: 0.2 });   // humour: the gift shop (you must exit through it)
}, { massMul: 0.45 });
K('pyramids', 'Pyramids', 'structure', 14, (g) => {
  g.slab(0, 0, 0, 14, 12, 0xe6cc8a);
  [[-3.2, -1.5, 3.4, 4.6], [2.6, -2.6, 2.7, 3.6], [4.6, 2.2, 1.6, 2.1]].forEach(([x, z, r, h], i) => { g.cone(x, 0, z, r, h, 4, 0xe0b66a, { ry: 0.785, ao: 0.4 }); g.cone(x, h * 0.9, z, r * 0.1, h * 0.1, 4, 0xf0d890, { ry: 0.785, ao: 0 }); });
  g.box(-2.2, 0, 3.6, 1.0, 0.7, 2.4, 0xd8b068, { ao: 0.3 }); g.ball(-2.2, 0.7, 4.6, 0.5, 0xd8b068, { det: 'hex', ao: 0.2 }); g.box(-2.2, 0.55, 4.9, 0.5, 0.25, 0.25, 0xc9a058, { ao: 0.1 });   // the sphinx
  for (const [x, z] of [[1.0, 4.2], [0.2, 4.6], [-0.6, 5.1]]) { g.cyl(x, 0, z, 0.06, 0.04, 0.8, 4, 0x6b4a2c, { cap: false }); g.cone(x, 0.6, z, 0.4, 0.3, 5, 0x3a8a3a, { ao: 0 }); }
  g.box(5.6, 0, -0.4, 0.8, 0.5, 2.0, 0xe8c030, { ao: 0.25 });   // humour: a tourist coach, parked precisely in the shade
}, { massMul: 0.5, passable: true });

// ================================================================ nature
K('acacia', 'Savanna trees', 'nature', 0.8, (g) => {
  [[-0.2, -0.1, 0.34], [0.16, 0.12, 0.28], [0.0, -0.3, 0.22]].forEach(([x, z, H], i) => { g.cyl(x, 0, z, H * 0.07, H * 0.04, H * 0.62, 4, 0x6b5238, { cap: false }); g.ball(x, H * 0.5, z, H * 0.55, i % 2 ? 0x8a9a3c : 0x76883a, { det: 'hex', sy: 0.38, sz: 1.2, ao: 0.3 }); });
}, { massMul: 0.6, tint: [0xffffff, 0xfff0c8, 0xe8f0c0] });
K('forest', 'Forest', 'nature', 2.4, (g) => { P.grove(g, 0, 0, 1.0, 11, 0.9, 6); }, { massMul: 0.45, tint: GREENS });
K('taiga', 'Taiga', 'nature', 2.6, (g) => {
  for (let i = 0; i < 10; i++) { const a = hash(i * 3.3) * TAU, d = 1.1 * Math.sqrt(hash(i * 5.1 + 2)), x = Math.cos(a) * d, z = Math.sin(a) * d, H = 0.9 + 0.5 * hash(i + 7); g.cone(x, 0, z, H * 0.3, H * 0.62, 6, 0x24523a, { ao: 0.4 }); g.cone(x, H * 0.38, z, H * 0.22, H * 0.62, 6, 0x2c6444, { ao: 0.3 }); g.cone(x, H * 0.78, z, H * 0.08, H * 0.22, 6, 0xf0f6fa, { ao: 0 }); }
}, { massMul: 0.45, tint: [0xffffff, 0xe8f4f0, 0xf0f8f0] });
K('jungle', 'Jungle canopy', 'nature', 12, (g) => {
  const cols = [0x1d6a33, 0x2a8040, 0x3a9a48, 0x185a2e];
  for (let i = 0; i < 9; i++) { const a = i * 2.4, d = 3.6 * Math.sqrt(hash(i * 2.7 + 1)), r = 2.5 + 1.8 * hash(i * 5.3); g.ball(Math.cos(a) * d, 0, Math.sin(a) * d, r, cols[i & 3], { det: 'hex', sy: 0.85, ao: 0.45 }); }
  for (let i = 0; i < 4; i++) { const a = 1 + i * 1.7, d = 2.4 * Math.sqrt(hash(i + 20)); g.cyl(Math.cos(a) * d, 0, Math.sin(a) * d, 0.35, 0.22, 6.4, 4, 0x5a4a34, { cap: false }); g.ball(Math.cos(a) * d, 5.0, Math.sin(a) * d, 1.8, 0x3aa04a, { det: 'hex', sy: 0.6, ao: 0.1 }); }
  g.box(-0.3, 3.2, 1.6, 2.6, 0.5, 2.6, 0xb4b09c, { ao: 0.3, tcol: 0x8a8672 }); g.box(-0.3, 3.7, 1.6, 1.6, 0.5, 1.6, 0xb4b09c, { ao: 0.2, tcol: 0x8a8672 }); g.box(-0.3, 4.2, 1.6, 0.8, 0.4, 0.8, 0xa6a28e, { ao: 0.1, tcol: 0x8a8672 });   // the lost temple, peeking out
}, { massMul: 0.55, passable: true });
K('dunes', 'Dune field', 'nature', 16, (g) => {
  const S = [0xe6c78a, 0xd9b574, 0xedd29a, 0xdcbc7e];
  [[-4, -3, 6, 1.9, 0.2], [3.4, -2.2, 5, 1.6, 0.5], [-1.6, 3.4, 5.6, 2.1, -0.1], [5.6, 3.6, 4, 1.3, 0.4], [-6, 1.2, 3.6, 1.1, 0.7]].forEach(([x, z, L, h, a], i) => {
    g.extrude(x, 0, z, [[-L / 2, -1.7], [L / 2, -1.5], [L * 0.38, 1.7], [-L * 0.4, 1.9]], h, S[i % 4], { ry: a, hs: [0.0, 0.0, 0.12, 0.12], tcol: S[(i + 1) % 4], ao: 0.25 }); g.extrude(x, 0, z, [[-L / 2, -1.7], [L / 2, -1.5], [L * 0.3, 0.2], [-L * 0.34, 0.3]], h, S[(i + 2) % 4], { ry: a, hs: [0.12, 0.12, 1, 1], tcol: S[(i + 3) % 4], ao: 0.2 });
  });
  g.disc(7, 0.03, -5, 1.1, 8, 0x3a8ab4); for (let i = 0; i < 3; i++) { g.cyl(6.2 + i * 0.7, 0, -5.8 + (i % 2) * 1.2, 0.07, 0.05, 1.3, 4, 0x6b4a2c, { cap: false }); g.cone(6.2 + i * 0.7, 1.1, -5.8 + (i % 2) * 1.2, 0.55, 0.45, 5, 0x3a8a3a, { ao: 0 }); }   // an oasis (there is always one)
}, { massMul: 0.5, passable: true });
K('mesa', 'Mesa', 'nature', 8, (g) => {
  g.extrude(0, 0, 0, poly(8, 4, 0.2, 1, 0.8), 1.9, 0xb5653c, { tcol: 0xb5653c, ao: 0.4 }); g.extrude(0, 1.9, 0, poly(8, 3.5, 0.5, 1, 0.8), 1.6, 0xc98050, { tcol: 0xc98050, ao: 0.1 }); g.extrude(0, 3.5, 0, poly(8, 3.2, 0.1, 1, 0.8), 1.2, 0xd9a470, { tcol: 0xc4a05a, ao: 0.1 });
  g.cone(5, 0, 1.5, 1.7, 2.2, 6, 0xb5653c, { ao: 0.4 });
}, { massMul: 0.6, passable: true });
K('range', 'Mountain range', 'nature', 34, (g) => {   // ridge along z
  const P0 = [[0, -14, 5.5, 11], [1.4, -8, 7, 16], [-0.8, -1, 8, 19], [1.2, 6, 6.8, 15], [-0.4, 12, 5.2, 10], [3.5, 2, 4.6, 8], [-3.6, -6, 4.2, 7]];
  for (const [x, z, r, h] of P0) { g.cone(x, 0, z, r, h, 6, 0x7a6a58, { ao: 0.45 }); g.cone(x, h * 0.62, z, r * 0.4, h * 0.38, 6, 0xf4f6f8, { ao: 0.05 }); }
  g.ball(0, 0, 0, 7, 0x6c7254, { det: 'ico', sx: 1.2, sz: 2.8, sy: 0.3, ao: 0.4 });   // scree skirt (greenish-grey so it melts into the painted slopes)
}, { massMul: 0.6, passable: true });
K('volcano', 'Volcano', 'nature', 26, (g) => {
  g.lathe(0, 0, 0, [[14, 0], [11, 2.6], [7.6, 7.5], [4.4, 12.5], [3.2, 14.5], [2.4, 14.0], [0, 13.0]], 8, 0x5a4a42, { ao: 0.4 });
  g.lathe(0, 0, 0, [[15, 0], [12.5, 0.9]], 8, 0x5a7840, { ao: 0.4 }); g.disc(0, 13.2, 0, 2.3, 8, 0xff6a1a);
  for (let i = 0; i < 3; i++) { const a = i * 2.2 + 0.4; g.bar([Math.cos(a) * 2.6, 13.6, Math.sin(a) * 2.6], [Math.cos(a + 0.2) * 8, 5.5, Math.sin(a + 0.2) * 8], 0.55, 0xff5a1a); }
  [[0, 15.5, 0, 1.5, 0x5d5753], [0.7, 18.0, 0.3, 2.2, 0x726c68], [1.8, 21.4, 0.6, 3.0, 0x8c8682], [3.4, 25.4, 1.0, 3.7, 0xa8a4a0]].forEach(([x, y, z, r, c]) => g.ball(x, y, z, r, c, { det: 'hex', ao: 0.15 }));   // the lazy plume
}, { massMul: 0.5, passable: true });
K('glacier', 'Glacier', 'nature', 20, (g) => {
  g.extrude(0, 0, 0, [[-5.5, -9], [5.5, -9], [7.5, 0], [4, 9], [-4, 9], [-7, 0]], 2.4, 0xe6f2f8, { tcol: 0xf4fafd, hs: [0.25, 0.25, 0.6, 1, 1, 0.7], ao: 0.3 });
  g.extrude(0, 0, 0, [[-1.2, -9], [1.2, -9], [0.8, 2], [-0.8, 2]], 0.3, 0x9fd0e4, { tcol: 0x9fd0e4, hs: [1, 1, 1, 1], ao: 0 });
  for (let i = 0; i < 7; i++) { const x = (hash(i * 3 + 1) - 0.5) * 9, z = -5 + 12 * hash(i * 5 + 2), h = 1.4 + 1.7 * hash(i + 9); g.cone(x, 1.4, z, 0.9 + 0.5 * hash(i), h, 4, i % 2 ? 0xdff2fa : 0x9fd4e8, { ao: 0.15, ry: i }); }
  g.box(-5.8, 0, 3, 1.1, 0.7, 6.0, 0x6a655c, { ao: 0.2 }); g.box(5.6, 0, -2, 1.0, 0.7, 7.0, 0x6a655c, { ao: 0.2 });
}, { massMul: 0.5, passable: true });
K('storm', 'Storm system', 'nature', 14, (g) => {
  for (let i = 0; i < 4; i++) { const a = i * TAU / 4; g.push(0, 0.9, 0, a); g.extrude(0, 0, 0, [[0.6, 0], [6.8, -1.6], [7.4, 0.4], [3.4, 2.3]], 1.5, i % 2 ? 0xdfe6ee : 0xc6d0dc, { tcol: 0xf4f7fa, ao: 0.3 }); g.pop(); }
  g.ball(0, 0.4, 0, 2.6, 0x39404e, { det: 'hex', sy: 0.7, ao: 0.1 }); g.lathe(0, 0.2, 0, [[1.2, 0], [4.2, 0.5], [2.0, 1.4]], 8, 0x4a5262, { ao: 0.1 });
  g.fin([1.2, 1.3, 1.0], [1.8, 0.1, 1.4], 0.45, 0xffe14a, { roll: 1.2, taper: 0.2 }); g.fin([-2.2, 1.3, -1.0], [-1.7, 0.1, -1.5], 0.4, 0xffe14a, { roll: 0.3, taper: 0.2 });
  for (let i = 0; i < 6; i++) { const x = (i - 2.5) * 1.1, z = 2.0 * Math.sin(i * 2.1); g.bar([x, 0.9, z], [x - 0.1, 0.0, z], 0.07, 0x6a8ab0); }
}, { ai: 'drift', speed: 2.2, massMul: 0.35 });

// ================================================================ energy
K('windfarm', 'Wind farm', 'energy', 3.6, (g) => { [[-1.0, -0.8, 0], [1.0, -0.4, 1], [-0.2, 0.9, 2], [1.2, 1.3, 3]].forEach(([x, z, i]) => P.turbine(g, x, z, 1.4 + 0.2 * hash(i), 0.3 + i * 0.5, i * 0.9)); }, { massMul: 0.2 });
K('solar', 'Solar tower farm', 'energy', 9, (g) => {
  g.slab(0, 0, 0, 9, 9, 0xd6bf84); g.cyl(0, 0, 0, 0.5, 0.3, 4.6, 6, 0xd8dadc, { ao: 0.3, cap: false }); g.ball(0, 4.4, 0, 0.55, 0xfff0a0, { det: 'hex', ao: 0 });   // the tower glows
  for (let r = 1; r <= 3; r++) for (let i = 0; i < 4 + r * 2; i++) { const a = (i / (4 + r * 2)) * TAU + r * 0.4, d = r * 1.2 + 0.4; const x = Math.cos(a) * d, z = Math.sin(a) * d; g.fin([x - 0.3, 0.45, z - 0.1], [x + 0.3, 0.6, z + 0.1], 0.5, 0x88a8d8, { roll: 0.2 + a * 0 }); }
}, { massMul: 0.45 });
K('oil', 'Oil field', 'energy', 6, (g) => {
  g.slab(0, 0, 0, 6, 5, 0xb89a68);
  for (const [x, z, a] of [[-1.8, -1.2, 0.4], [0.2, -1.4, -0.2], [1.9, -0.6, 0.6], [-0.4, 1.2, 0.0]]) { g.push(x, 0, z, a); g.box(0, 0, 0, 0.4, 0.22, 0.9, 0x4a5260, { ao: 0.3 }); g.bar([0, 0.2, 0.05], [0, 1.0, 0.0], 0.1, 0xd8423a); g.bar([0, 1.0, -0.5], [0, 1.1, 0.6], 0.12, 0x2a3a5a); g.box(0, 0.5, -0.55, 0.3, 0.4, 0.2, 0x3a3e46, { ao: 0.2 }); g.pop(); }
  g.cyl(2.4, 0, 1.6, 0.75, 0.75, 1.0, 7, 0xb4b8bc, { ao: 0.3, tcol: 0x8e9296 }); g.cyl(1.3, 0, 1.8, 0.6, 0.6, 0.8, 7, 0xc8ccd0, { ao: 0.3, tcol: 0x8e9296 });
  g.cyl(-2.4, 0, 1.6, 0.06, 0.05, 2.6, 4, 0x4a4e54, { cap: false }); g.cone(-2.4, 2.6, 1.6, 0.18, 0.45, 5, 0xff8a1a, { ao: 0 });   // the flare
}, { massMul: 0.5 });
K('nuclear', 'Nuclear plant', 'energy', 10, (g) => {
  g.slab(0, 0, 0, 10, 8, 0x8a9484); P.coolingTower(g, -2.6, -1.0, 1.5, 5.2, 9, 0xe6e4dc); P.coolingTower(g, 0.5, -1.2, 1.5, 5.2, 9, 0xe6e4dc);
  g.cyl(3.6, 0, 0.6, 1.1, 1.1, 2.2, 9, 0xd8dadc, { ao: 0.3 }); g.ball(3.6, 2.2, 0.6, 1.1, 0xe4e6e8, { det: 'hex', sy: 0.7, ao: 0.08 }); g.box(-0.8, 0, 2.5, 3.8, 1.2, 1.6, 0xb4b8bc, { ao: 0.32, tcol: 0x7a7e84 }); g.cyl(4.3, 0, 2.8, 0.14, 0.2, 3.6, 6, 0xc9473a, { ao: 0.2 });
}, { massMul: 0.4 });
K('dam', 'Mega dam', 'energy', 24, (g) => {   // wall along local x at z = 0; the reservoir lies on +z
  g.extrude(0, 0, 0, [[-12, 0.4], [12, 0.4], [12, -2.2], [-12, -2.2]], 5.2, 0xc4c6c2, { tcol: 0x9a9ea2, hs: [0.7, 0.7, 1, 1], ao: 0.4 });
  for (let i = 0; i < 6; i++) { g.box(-9 + i * 3.6, 0, -2.2, 1.0, 4.0, 0.7, 0x6a6e76, { ao: 0.2 }); g.fin([-9 + i * 3.6, 3.9, -2.5], [-9 + i * 3.6, 0.1, -5.5], 0.7, 0xf0f8fc, { roll: 1.57, taper: 1.3 }); }
  g.box(10.4, 0, -4.4, 4.0, 2.6, 3.2, 0xd0d2d6, { ao: 0.3, tcol: 0x6a6e76 }); g.box(-10.4, 0, -4.4, 3.0, 2.0, 2.6, 0xd0d2d6, { ao: 0.3, tcol: 0x6a6e76 });
  g.slab(0, 4.6, 7, 23.6, 13, 0x3d86ae); g.slab(0, 0, -6, 23.6, 6.5, 0x82926e); P.pylon(g, 13.2, -4.4, 3.2, 0.4);
}, { massMul: 0.6 });

// ================================================================ military (the continent's armies finally notice you)
K('army', 'Army column', 'military', 3.6, (g) => {
  for (let i = 0; i < 4; i++) P.tank(g, (i % 2 - 0.5) * 0.9, -1.3 + i * 0.72, 0, 0.62);
  for (let i = 0; i < 2; i++) { g.push(0, 0, 1.35 + i * 0.7, 0); g.box(0, 0.03, 0.15, 0.4, 0.34, 0.26, 0x6a7a58, { ao: 0.3 }); g.box(0, 0.03, -0.1, 0.4, 0.3, 0.4, 0x5c6a4a, { ao: 0.3 }); g.pop(); }
}, { ai: 'drift', speed: 1.8, massMul: 0.8, solid: true });
K('airwing', 'Air wing', 'military', 8, (g) => { [[0, 0, 0], [-1.6, -0.5, -1.2], [1.6, -0.5, -1.2], [-3.2, -1, -2.4], [3.2, -1, -2.4]].forEach(([x, y, z]) => P.jet(g, x, y, z, 0, 2.6)); }, { ai: 'drift', speed: 15, massMul: 0.5 });
K('navalbase', 'Naval base', 'military', 12, (g) => {
  g.slab(0, 0, 0, 12, 10, 0x848c7a); g.box(0, 0, 3.4, 12, 0.35, 2.4, 0x9a9890, { ao: 0.3, tcol: 0xa8a69c });
  for (let i = 0; i < 3; i++) { const x = -3.6 + i * 3.6; P.hull(g, x, 0, 5.2, 4.2, 1.0, 0.4, 0x7a8590, 0x6a747e); g.box(x, 0.4, 4.4, 0.6, 0.5, 1.0, 0x8a959f, { ao: 0.3 }); g.bar([x, 0.9, 4.4], [x, 1.6, 4.4], 0.06, 0x9aa0a8); g.ball(x, 0.4, 6.0, 0.32, 0x7a8590, { det: 'oct', ao: 0.2 }); g.bar([x, 0.6, 6.0], [x, 0.65, 6.9], 0.08, 0x555a62); }
  g.gable(-3.6, 0, -2.4, 4.4, 3, 1.2, 1.0, 0x8e9684, 0x6a7058, { ao: 0.32 }); g.cyl(4.0, 0, -2.0, 0.16, 0.16, 2.6, 6, 0x8a8e92, { ao: 0.2 }); g.ball(4.0, 2.5, -2.0, 0.95, 0xe8ecef, { det: 'hex', sy: 0.8, ao: 0.1 });
  g.bar([-5.4, 0.35, 0.6], [-5.4, 2.8, 0.6], 0.08, 0xcfd2d6); g.box(-5.1, 2.3, 0.6, 0.7, 0.45, 0.02, RED, { ao: 0 });
}, { ai: 'drift', massMul: 0.5 });
K('carrier', 'Carrier group', 'military', 18, (g) => {
  P.hull(g, 0, 0, 0, 17, 3.4, 0.9, 0x6e7a86, 0x5a636c); g.box(0, 0.9, 0, 4.2, 0.2, 16.2, 0x4a4e54, { ao: 0.1, tcol: 0x464a50 }); g.box(0.4, 1.12, 0, 0.18, 0.02, 12, 0xe8e8e0, { ao: 0, top: true });
  g.box(1.8, 1.1, -1.4, 1.0, 1.4, 2.2, 0x8a959f, { ao: 0.3, tcol: 0x6a747e }); g.bar([1.8, 2.5, -1.4], [1.8, 4.0, -1.4], 0.12, 0x9aa0a8); g.fin([1.8, 3.8, -1.4], [1.8, 4.1, -0.8], 0.8, 0x7a8590, { roll: 0.4 });
  for (let i = 0; i < 6; i++) P.jet(g, -1.2 + (i % 2) * 1.3, 1.1, -5.5 + i * 2.1, 0.05, 1.4);
  for (const [x, z] of [[-6, 5], [6, 2]]) { P.hull(g, x, 0, z, 5, 0.9, 0.5, 0x7a8590, 0x6a747e); g.box(x, 0.5, z - 0.6, 0.55, 0.5, 1.0, 0x8a959f, { ao: 0.3 }); g.ball(x, 0.5, z + 1.4, 0.3, 0x7a8590, { det: 'oct', ao: 0.2 }); }
}, { ai: 'drift', speed: 1.4, massMul: 0.5 });
K('silo', 'Silo field', 'military', 14, (g) => {
  g.slab(0, 0, 0, 14, 11, 0x7f8a64); g.slab(0, 0.02, 4.4, 14, 1.2, 0x55575a);
  for (let r = 0; r < 2; r++) for (let c = 0; c < 3; c++) { const x = -4 + c * 3.8, z = -2.2 + r * 3.4; g.disc(x, 0.06, z, 1.15, 8, 0x4a5058); g.box(x - 0.55, 0.06, z, 1.1, 0.1, 1.9, 0x6a7078, { ao: 0.1, ry: 0.3 * (c - 1) }); }
  g.lathe(-0.2, 0.1, -2.2, [[0.55, 0], [0.62, 0.6], [0.62, 5], [0.38, 6.6], [0, 8.2]], 7, 0xe8e8e4, { ao: 0.2 }); g.lathe(-0.2, 0.1, -2.2, [[0.4, 6.5], [0, 8.2]], 7, 0xd8423a, { ao: 0 });   // one of them is open for the guests
  g.gable(5.2, 0, 3.6, 3.6, 2.4, 1.0, 0.8, 0x8a9078, 0x6a7058, { ao: 0.32 }); g.box(-5.6, 0, 3.4, 1.4, 0.8, 1.2, RED, { ao: 0.2, tcol: 0xff6a5a });   // humour: THE button, in a little shed of its own
}, { ai: 'drift', massMul: 0.5 });

K('port', 'Container port', 'structure', 9, (g) => {   // +z side = the sea (the placer turns it outward)
  g.box(0, 0, -0.6, 9, 0.35, 4.6, 0x9a9890, { ao: 0.3, tcol: 0xaaa89e });
  for (let r = 0; r < 2; r++) for (let c = 0; c < 4; c++) { const h = 1 + ((c + r * 3) % 3); for (let q = 0; q < h; q++) g.box(-3.0 + c * 1.55, 0.35 + q * 0.3, -2.0 + r * 1.0, 1.3, 0.3, 0.8, BOX_COLS[(c * 3 + r * 5 + q) % BOX_COLS.length], { ao: 0.2, bottom: false }); }
  for (const x of [-2.4, 1.8]) { for (const z of [0.9, 1.7]) g.bar([x, 0.35, z], [x, 3.0, z], 0.16, 0xe0a82a); g.bar([x, 3.0, -0.8], [x, 3.0, 3.6], 0.22, 0xe0a82a); }
  P.hull(g, -1.6, 0, 4.5, 4.6, 1.3, 0.4, 0x30343a, 0xb83a32); for (let k = 0; k < 5; k++) g.box(-1.6 + (k % 2 - 0.5) * 0.55, 0.4, 3.4 + (k >> 1) * 0.95, 0.5, 0.3, 0.8, BOX_COLS[(k * 2) % BOX_COLS.length], { ao: 0.2 });
  g.box(3.2, 0.35, -2.4, 2.0, 0.9, 1.2, 0xcfd3d8, { ao: 0.3, tcol: 0x7a3a2a });
}, { massMul: 0.7 });
K('airport', 'Airport', 'vehicle', 11, (g) => {
  g.slab(0, 0, 0, 11, 11, 0x8a9a6e); g.slab(0, 0.02, 3.2, 11, 1.2, 0x3a3c40); for (let i = 0; i < 9; i++) g.slab(-4.6 + i * 1.15, 0.04, 3.2, 0.5, 0.1, 0xf0f0f0); g.slab(-3.2, 0.02, 0.2, 0.8, 6.0, 0x4a4c50); g.slab(1.2, 0.02, -0.8, 4.2, 2.6, 0x6a6c70);
  g.box(1.2, 0, -1.7, 3.6, 0.7, 1.3, 0xe6e8ea, { ao: 0.3, tcol: 0x6a6e76 }); g.box(1.2, 0.28, -1.05, 3.4, 0.3, 0.05, GLASS, { ao: 0 }); g.cyl(3.6, 0, -2.0, 0.13, 0.17, 1.8, 6, 0xdfe2e4, { ao: 0.2 }); g.box(3.6, 1.8, -2.0, 0.7, 0.4, 0.7, GLASS, { ao: 0, tcol: 0x6a6e76 });
  P.airliner(g, -1.6, 0, -0.5, 0.3, 2.0); P.airliner(g, 3.6, 0, 0.5, 2.9, 2.0);
}, { massMul: 0.35 });

export const KIND_KEYS = Object.values(KEYS);
