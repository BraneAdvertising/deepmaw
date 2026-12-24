import { KINDS } from './kinds.js';
import { LO, fxc } from './model_fx.js';
import { semi, hatch, suv, pickup, panel } from './model_veh.js';
import { oak, bigtree } from './flora_models.js';
import { PR, SURF } from './print.js';

// ------------------------------------------------------------------
// ---- CITY ---- extra edible kinds for the bigger tier-0 island: mid and large things that keep a steady supply
// in the window [0.045 R, 1.25 R] for R = 4 .. 30 (sheds, stations, trams/trains, landmarks, port gear, giant trees, planes, boats).
// Registered at import time (city.js imports this module); kinds.js builds the geometries in initKinds().
// ------------------------------------------------------------------
const def = (name, cat, build, o = {}) => { KINDS[name] = { name, cat, build, ai: 'static', massMul: 1, ...o }; };
const GLASS = 0x1c2b3a, TIRE = 0x17171a;
const STONE = 0xcfc6b0, BRICK = 0xa8845a, WHITE = 0xf2f2ee, STEEL = 0x7a8088, RED = 0xc9473a;

// ---------- small / mid structures ----------
def('shed', 'structure', (m) => { m.box(3.4, 2.4, 4.2, 0, 1.2, 0, 0x9a7a52); m.cone(3.2, 1.3, 0, 3.0, 0, 0x5a4a44, 4, { ry: Math.PI / 4, sz: 1.2 }); m.box(0.9, 1.7, 0.08, 0, 0.9, 2.12, 0x5a3e28); }, { name: 'Shed', size: 4.6, massMul: 0.5 });
def('gazebo', 'structure', (m) => { for (let i = 0; i < 6; i++) { const a = i * Math.PI / 3; m.cyl(0.12, 0.12, 3, Math.cos(a) * 2.6, 1.5, Math.sin(a) * 2.6, 0xe8e4dc, 5); } m.cyl(3.2, 3.2, 0.2, 0, 0.1, 0, 0xcfc8b8, 6); m.cone(3.6, 1.8, 0, 3.9, 0, 0x4a8a6a, 6); }, { name: 'Gazebo', size: 7, massMul: 0.4 });
def('playground', 'structure', (m) => { for (const x of [-2.4, 2.4]) { m.box(0.15, 3, 0.15, x, 1.5, -1.2, 0xd23a32, { rx: 0.25 }); m.box(0.15, 3, 0.15, x, 1.5, 1.2, 0xd23a32, { rx: -0.25 }); } m.box(5.2, 0.15, 0.15, 0, 3, 0, 0xd23a32); for (const x of [-1, 1]) { m.box(0.05, 2.4, 0.05, x, 1.8, 0, 0x333333); m.box(0.7, 0.08, 0.35, x, 0.55, 0, 0xe8c030); } m.box(2.2, 0.15, 1.6, 4.6, 1.5, 0, 0x3a7ad0); m.box(1.2, 0.1, 3, 5.6, 0.8, 0, 0xe8c030, { rz: -0.55 }); }, { name: 'Playground', size: 9, massMul: 0.35 });
def('gasstation', 'structure', (m) => {
  for (const [x, z] of [[-5, -3], [5, -3], [-5, 3], [5, 3]]) m.cyl(0.25, 0.25, 5.2, x, 2.6, z, 0xdddddd, 6);
  m.box(14, 0.7, 9, 0, 5.5, 0, 0xd8d8d4); m.box(14.1, 0.25, 9.1, 0, 5.1, 0, 0xc83a2a);
  for (const x of [-2.8, 2.8]) { m.box(1.2, 0.3, 6, x, 0.15, 0, 0x888888); for (const z of [-1.6, 1.6]) m.box(0.7, 1.7, 0.5, x, 1.0, z, 0xd23a32); }
  m.box(6, 3.2, 4.6, 0, 1.6, -8, 0xe8e2d2); m.box(5.6, 1.4, 0.1, 0, 1.7, -5.65, GLASS); m.box(6.4, 0.3, 5, 0, 3.4, -8, 0x555a60);
  m.cyl(0.18, 0.18, 9, 9.5, 4.5, -7, 0x666a70, 6); m.box(2.8, 2, 0.4, 9.5, 8.6, -7, 0xd23a2a); m.box(2.4, 0.5, 0.45, 9.5, 8.9, -7, 0xffe070);
}, { name: 'Gas station', size: 15, massMul: 0.3, solid: true });
def('truckS', 'vehicle', (m) => { m.box(2.4, 3.1, 2.6, 6.4, 1.9, 0, 0xe8e8e4); m.box(0.2, 1.2, 2.4, 7.65, 2.5, 0, GLASS); m.box(13.2, 3.6, 2.6, -1.4, 2.3, 0, 0xdfe2e6); m.box(16, 0.4, 2.4, 0, 0.55, 0, 0x2a2a2e); for (const x of [-7, -5.7, 5.2, 6.8]) for (const z of [-1.2, 1.2]) m.cyl(0.55, 0.55, 0.4, x, 0.55, z, TIRE, 8, { rz: Math.PI / 2 }); }, { name: 'Semi truck', size: 15, massMul: 0.5, yawOff: -Math.PI / 2 });
// ---- MODELS ---- the articulated lorry gets the lofted cab of the other road vehicles on full detail (the box model above still defines its size, see buildKind)
if (!LO && KINDS.truckS) { KINDS.truckS.build0 = KINDS.truckS.build; KINDS.truckS.build = (m) => semi(m, false); }
def('tram', 'vehicle', (m) => { m.box(14, 3.2, 2.5, 0, 2.1, 0, 0xe8e6de); m.box(14.1, 0.9, 2.55, 0, 2.5, 0, GLASS); m.box(14.2, 0.5, 2.6, 0, 1.0, 0, 0x3a8a5a); m.box(14.2, 0.3, 2.6, 0, 3.8, 0, 0x3a8a5a); m.box(2.4, 0.1, 1.6, 0, 4.1, 0, 0x555a60); m.box(0.1, 0.8, 1.2, 0, 4.4, 0, 0x555a60, { rx: 0.2 }); for (const x of [-4.5, 4.5]) m.box(2.2, 0.6, 2.0, x, 0.5, 0, 0x2a2a2e); }, { name: 'Tram', size: 14, massMul: 0.4, yawOff: -Math.PI / 2 });
def('train', 'vehicle', (m) => {
  m.box(16, 4.2, 3.4, 0, 2.6, 0, 0x2f5a9a); m.box(4, 1.2, 3.1, 6.6, 4.6, 0, 0x2f5a9a); m.box(0.2, 1.4, 3.2, 8.05, 3.6, 0, GLASS); m.box(16.1, 0.8, 3.45, 0, 1.2, 0, 0x444a52);
  m.box(18.6, 4.2, 3.4, -19, 2.6, 0, 0xdfe3e8); m.box(18.6, 4.2, 3.4, -38, 2.6, 0, 0xdfe3e8);
  for (const x of [0, -19, -38]) { m.box(15, 0.9, 3.45, x, 3.1, 0, GLASS); m.box(18.7, 0.5, 3.5, x, 1.6, 0, 0xc83a2a); }
  for (const x of [-4.5, 4.5, -14, -24, -33, -43]) for (const z of [-1.5, 1.5]) m.cyl(0.55, 0.55, 0.3, x, 0.55, z, TIRE, 8, { rz: Math.PI / 2 });
}, { name: 'Train', size: 38, massMul: 0.12, yawOff: -Math.PI / 2 });

// ---------- landmarks ----------
def('clocktower', 'structure', (m) => {
  m.box(9, 26, 9, 0, 13, 0, BRICK); m.box(9.6, 1.2, 9.6, 0, 26.4, 0, STONE); m.box(7.6, 6, 7.6, 0, 30, 0, STONE); m.cone(6.6, 11, 0, 38.5, 0, 0x4a6a5a, 4, { ry: Math.PI / 4 });
  for (const [x, z, r] of [[0, 4.6, 0], [0, -4.6, 0], [4.6, 0, 1], [-4.6, 0, 1]]) { m.cyl(2.5, 2.5, 0.3, x, 20, z, WHITE, 14, { rx: Math.PI / 2, rz: r ? Math.PI / 2 : 0 }); }
  for (let k = 0; k < 4; k++) { m.box(1.6, 3.4, 1.4, (k % 2 ? 1 : -1) * 2.2, 8, (k < 2 ? 1 : -1) * 4.55, 0x2a2e36); }
}, { name: 'Clock tower', size: 40, massMul: 0.08, solid: true });
def('cathedral', 'structure', (m) => {
  m.box(14, 16, 34, 0, 8, 0, STONE); m.box(14.4, 2, 34.4, 0, 16.4, 0, 0x7a7a74); m.cone(11, 9, 0, 21, 0, 0x6a7a78, 4, { ry: Math.PI / 4, sz: 2.6, sx: 1.15 });
  m.box(30, 14, 9, 0, 7, -2, STONE); for (const x of [-5, 5]) { m.box(6, 34, 6, x, 17, 16.5, STONE); m.cone(4.8, 15, x, 41.5, 16.5, 0x6a7a78, 4, { ry: Math.PI / 4 }); }
  m.cyl(4.5, 4.5, 0.4, 0, 12, 17.1, 0xc8a8d8, 12, { rx: Math.PI / 2 });
}, { name: 'Cathedral', size: 46, massMul: 0.06, solid: true });
def('ferris', 'structure', (m) => {
  const R = 21, cy = 25;
  for (const s of [-1, 1]) for (const z of [-4, 4]) m.box(0.8, 27, 0.8, s * 3.6, 12.5, z, 0x7a8088, { rz: -s * 0.14 });
  m.cyl(1.2, 1.2, 9, 0, cy, 0, 0x555a60, 8, { rx: Math.PI / 2 });
  for (const z of [-3.6, 3.6]) {
    for (let i = 0; i < 6; i++) m.box(0.3, R * 2, 0.3, 0, cy, z, 0xdcdcd8, { rz: i * Math.PI / 6 });
    for (let i = 0; i < 24; i++) { const a = i / 24 * Math.PI * 2, b = (i + 1) / 24 * Math.PI * 2, x0 = Math.cos(a) * R, y0 = Math.sin(a) * R, x1 = Math.cos(b) * R, y1 = Math.sin(b) * R; m.box(Math.hypot(x1 - x0, y1 - y0) + 0.2, 0.45, 0.45, (x0 + x1) / 2, cy + (y0 + y1) / 2, z, 0xdcdcd8, { rz: Math.atan2(y1 - y0, x1 - x0) }); }
  }
  const gc = [0xe0503a, 0x3a8ad0, 0xf0c030, 0x50b060];
  for (let i = 0; i < 12; i++) { const a = i / 12 * Math.PI * 2; m.box(2.6, 2.2, 5.6, Math.cos(a) * R, cy + Math.sin(a) * R - 1.2, 0, gc[i % 4]); }
}, { name: 'Ferris wheel', size: 50, massMul: 0.05, solid: true });
/* CITY LIFE: the wheel itself is a thing of its own (js/places.js: it turns, and it can roll away). The stand keeps the size and the mass of the whole */
if (!LO) {
  const k = KINDS.ferris, CAB = [0xb8402f, 0x2f6fa8, 0xd8a830, 0x4a8a50]; k.build0 = k.build;
  k.build = (m) => { for (const z of [-4.6, 4.6]) { for (const s of [-1, 1]) { m.box(1.0, 27.5, 0.8, s * 6.2, 12.4, z, 0x8d949b, { rz: s * 0.49 }); m.box(0.5, 13, 0.4, s * 3.4, 9, z, 0x7a8088, { rz: -s * 0.9 }); } m.box(15, 0.7, 0.5, 0, 8, z, 0x7a8088); m.cyl(1.3, 1.3, 1.6, 0, 25, z, 0x3a3e44, 14, { rx: Math.PI / 2 }); } m.box(24, 0.7, 12, 0, 0.35, 0, 0x8a5a3a); m.box(5, 2.8, 2.4, -8, 2, 7, 0xb8402f); m.box(5.4, 0.3, 2.9, -8, 3.5, 7, 0xe8e0cc); };
  const R = 21, wheel = (m, n) => { for (const z of [-3.4, 3.4]) { for (let i = 0; i < 8; i++) m.box(0.22, R * 2, 0.22, 0, 0, z, 0xd8d8d2, { rz: i * Math.PI / 8 }); for (const q of [R, R * 0.62]) for (let i = 0; i < n; i++) { const a = i / n * Math.PI * 2, b = (i + 1) / n * Math.PI * 2, x0 = Math.cos(a) * q, y0 = Math.sin(a) * q, x1 = Math.cos(b) * q, y1 = Math.sin(b) * q, w = q === R ? 0.42 : 0.24; m.box(Math.hypot(x1 - x0, y1 - y0) + 0.1, w, w, (x0 + x1) / 2, (y0 + y1) / 2, z, 0xe4e2da, { rz: Math.atan2(y1 - y0, x1 - x0) }); } }
    m.cyl(1.0, 1.0, 9.6, 0, 0, 0, 0x4a4e55, 14, { rx: Math.PI / 2 }); for (let i = 0; i < 16; i++) { const a = i / 16 * Math.PI * 2, x = Math.cos(a) * R, y = Math.sin(a) * R; m.box(0.24, 0.24, 6.8, x, y, 0, 0xc8c8c2); m.box(2.3, 1.1, 4.4, x, y - 1.7, 0, CAB[i % 4], { fx: fxc(0, 1) }); m.box(2.5, 0.2, 4.6, x, y - 0.1, 0, 0xf0ece0); for (const [u, v] of [[-1, -2], [1, -2], [-1, 2], [1, 2]]) m.box(0.1, 1.2, 0.1, x + u, y - 0.7, v, 0xd8d8d2); if (n > 20) for (const z of [-3.7, 3.7]) m.sph(0.24, Math.cos(a + 0.2) * R, Math.sin(a + 0.2) * R, z, 0xffe6a0, { fx: fxc(0, 4) }, 5); } };
  def('ferrisWheel', 'structure', (m) => wheel(m, 32), { name: 'Big wheel', size: 44, massMul: 1e-7, deco: true, buildFar: (m) => wheel(m, 16), farPx: 260 });
  const FAN = [0xb83a30, 0x2f5f9a, 0xe8e2d0, 0xd8a830, 0x3a3e48, 0x6a8a5a], SK = [0xe0b08a, 0xb88058, 0x8d5a3a];
  def('fans', 'structure', (m) => { m.box(3.3, 0.7, 1.9, 0, -0.35, 0, 0x9a988f); for (let i = 0; i < 6; i++) { const x = -1.35 + i * 0.54, c = FAN[(i * 5 + 2) % 6]; m.box(0.4, 0.62, 0.3, x, 0.75, 0, c); m.box(0.34, 0.2, 0.55, x, 0.42, 0.22, 0x2f3440); m.sph(0.13, x, 1.22, 0.02, SK[(i * 2) % 3], {}, 6); m.box(0.24, 0.12, 0.25, x, 1.32, -0.01, i % 3 ? 0x2a2018 : c); if (i % 3 === 1) for (const s of [-1, 1]) m.box(0.09, 0.62, 0.09, x + s * 0.25, 1.3, 0, c, { rz: s * -0.2 }); } }, { name: 'Fans', size: 3.3, massMul: 1e-7, deco: true });
  def('scoreboard', 'structure', (m) => { for (const x of [-4, 4]) m.box(0.4, 5, 0.4, x, 2.5, 0, 0x4a4e55); m.box(11.4, 5.9, 0.6, 0, 7, 0, 0x1c1e22); panel(m, PR.score, 0, 7, 0.33, 10.8, 5.4, 'z', 1, { surf: SURF.printLit }); m.box(11.8, 0.2, 1.2, 0, 10.1, 0.2, 0x3a3e44); }, { name: 'Scoreboard', size: 12, massMul: 1e-7, deco: true });
  def('towercrane', 'structure', (m) => { const Y = 0xd8a020, lat = (x0, y0, z0, x1, y1, z1, w) => { const dx = x1 - x0, dy = y1 - y0, dz = z1 - z0, L = Math.hypot(dx, dy, dz), n = Math.max(3, Math.round(L / 2.4)), v = Math.abs(dy) > Math.abs(dz); for (const [a, b] of [[-w, -w], [w, -w], [-w, w], [w, w]]) v ? m.box(0.16, L, 0.16, x0 + a, (y0 + y1) / 2, z0 + b, Y) : m.box(0.14, 0.14, L, x0 + a, y0 + b, (z0 + z1) / 2, Y); for (let i = 0; i < n; i++) { const t = (i + 0.5) / n, s = i & 1 ? 1 : -1; if (v) for (const q of [-w, w]) { m.box(w * 2.6, 0.09, 0.09, x0, y0 + dy * t, z0 + q, Y, { rz: s * 0.8 }); m.box(0.09, 0.09, w * 2.6, x0 + q, y0 + dy * t, z0, Y, { rx: s * 0.8 }); } else for (const q of [-w, w]) m.box(0.08, 0.08, w * 2.8, x0 + q, y0, z0 + dz * t, Y, { rx: s * 0.8 }); } };
    lat(0, 0, 0, 0, 20, 0, 0.8); lat(0, 20.8, 1, 0, 20.8, 32, 0.6); lat(0, 20.8, -1, 0, 20.8, -11, 0.6); m.box(2.4, 2.2, 3, 0, 19.6, -10, 0x7a7c80); m.box(1.5, 1.9, 1.7, 1.5, 19.4, 0.8, 0xe8e6de); m.box(1.55, 0.9, 1.2, 1.55, 19.7, 1.2, 0x1c2b3a); m.box(0.5, 6, 0.5, 0, 24, 0, Y); for (const [z, L] of [[12, 24.6], [-5, 11]]) m.box(0.07, 0.07, L, 0, 24, z > 0 ? 11 : -5, 0x3a3e44, { rx: z > 0 ? 0.25 : -0.55 }); m.box(0.07, 11, 0.07, 0, 14.6, 23, 0x2a2c30); for (let i = 0; i < 3; i++) m.box(0.3, 0.3, 6, (i - 1) * 0.5, 9, 23, 0x8a5a48); }, { name: 'Tower crane', size: 33, massMul: 1e-7, deco: true });
}
def('castle', 'structure', (m) => {
  m.box(16, 22, 16, 0, 11, 0, 0x9a968c); m.box(17, 1.4, 17, 0, 22.5, 0, 0x7a766c); m.cone(10, 9, 0, 27.5, 0, 0x7a3a3a, 4, { ry: Math.PI / 4 });
  for (const [x, z] of [[-17, -17], [17, -17], [-17, 17], [17, 17]]) { m.cyl(4, 4.4, 20, x, 10, z, 0xa8a498, 10); m.cone(5, 8, x, 24, z, 0x7a3a3a, 10); }
  for (const [x, z, w, d] of [[0, -17, 30, 2.4], [0, 17, 30, 2.4], [-17, 0, 2.4, 30], [17, 0, 2.4, 30]]) { m.box(w, 8, d, x, 4, z, 0xa8a498); for (let k = -6; k <= 6; k++) m.box(w > d ? 1.4 : 2.4, 1.2, w > d ? 2.4 : 1.4, w > d ? x + k * 2.2 : x, 8.6, w > d ? z : z + k * 2.2, 0xa8a498); }
  m.box(6, 7, 2.6, 0, 3.5, 17, 0x4a3a2a);
}, { name: 'Castle', size: 44, massMul: 0.06, solid: true });
def('obstower', 'structure', (m) => { for (const [x, z] of [[-4, -4], [4, -4], [-4, 4], [4, 4]]) m.cyl(0.6, 1.0, 40, x * 0.55, 20, z * 0.55, 0x9aa0a8, 5, { rz: x * 0.012, rx: -z * 0.012 }); m.cyl(2.4, 3.2, 70, 0, 38, 0, 0xcdd2d8, 12); m.cyl(9, 7, 3.5, 0, 74, 0, 0xcdd2d8, 16); m.cyl(8.6, 9.4, 4, 0, 78, 0, GLASS, 16); m.cyl(9.2, 9.2, 0.6, 0, 80.3, 0, 0x9aa0a8, 16); m.cone(2.4, 14, 0, 88, 0, 0xcdd2d8, 8); m.cyl(0.18, 0.18, 12, 0, 100, 0, RED, 5); }, { name: 'Observation tower', colR: 4.2, size: 100, massMul: 0.02, solid: true });
def('lighthouse', 'structure', (m) => { m.cyl(3.4, 4.8, 26, 0, 13, 0, WHITE, 12); for (const y of [7, 15]) m.cyl(3.6 + (26 - y) * -0.04 + 0.4, 4.0, 3, 0, y, 0, RED, 12); m.cyl(4.6, 4.2, 1, 0, 26.5, 0, 0x333333, 12); m.cyl(2.6, 2.6, 3.6, 0, 28.8, 0, 0xfff0b0, 10); m.cone(3.2, 3, 0, 32.1, 0, RED, 10); }, { name: 'Lighthouse', size: 30, massMul: 0.2, solid: true });
def('spire', 'structure', (m) => { m.cyl(0.9, 1.8, 6, 0, 3, 0, 0xcfd6dc, 8); m.cone(1.2, 26, 0, 19, 0, 0xcfd6dc, 8); m.cyl(0.12, 0.12, 8, 0, 36, 0, 0xcc3a2a, 4); }, { name: 'Spire', size: 30, massMul: 0.2 });
def('helipad', 'structure', (m) => { m.cyl(6, 6, 0.35, 0, 0.18, 0, 0x4a4e54, 16); m.cyl(5.2, 5.2, 0.38, 0, 0.2, 0, 0xe6e6e2, 16); m.cyl(4.8, 4.8, 0.4, 0, 0.22, 0, 0x4a4e54, 16); m.box(0.7, 0.42, 4.6, -1.5, 0.24, 0, 0xf2f2ee); m.box(0.7, 0.42, 4.6, 1.5, 0.24, 0, 0xf2f2ee); m.box(3.4, 0.42, 0.7, 0, 0.24, 0, 0xf2f2ee); }, { name: 'Helipad', size: 12, massMul: 0.4 });
def('rsign', 'structure', (m) => { for (const x of [-3.6, 3.6]) m.box(0.25, 2.6, 0.25, x, 1.3, 0, 0x555a60); m.box(10.4, 4.2, 0.5, 0, 4.4, 0, 0x2a2c34); m.box(9.6, 3.4, 0.55, 0, 4.4, 0, 0xe0503a); m.box(5, 1.6, 0.6, -1.5, 4.4, 0, 0xffe070); }, { name: 'Roof sign', colR: 0.4, size: 11, massMul: 0.25 });
def('dish', 'structure', (m) => { m.cyl(0.25, 0.4, 1.2, 0, 0.6, 0, 0x888e94, 5); m.cone(1.6, 0.9, 0, 1.8, 0.4, 0xe8e8e4, 10, { rx: Math.PI * 0.75 }); m.box(0.08, 0.9, 0.08, 0, 2.2, 0.7, 0x444444, { rx: 0.5 }); }, { name: 'Satellite dish', size: 3.4, massMul: 0.5 });
def('penthouse', 'structure', (m) => { m.box(5.2, 3, 4, 0, 1.5, 0, 0xd8d4cc); m.box(5.4, 0.3, 4.2, 0, 3.1, 0, 0x6a6c70); m.box(1.2, 1.2, 0.1, 1.4, 1.2, 2.02, GLASS); m.box(1.6, 1.0, 1.4, -1.2, 3.8, 0, 0xbfc3c8); }, { name: 'Rooftop house', size: 6, massMul: 0.5 });

// ---------- port / industry / airfield ----------
def('stadiumlight', 'energy', (m) => { m.cyl(0.35, 0.6, 34, 0, 17, 0, 0x888e96, 6); m.box(7, 4.4, 0.8, 0, 35, 0, 0x3a3e46); for (let i = 0; i < 3; i++) for (let j = 0; j < 4; j++) m.box(1.4, 0.9, 0.2, -2.4 + j * 1.6, 33.6 + i * 1.3, 0.55, 0xfff6d0); }, { name: 'Stadium light', colR: 0.7, size: 30, massMul: 0.2, solid: true });
def('silo', 'structure', (m) => { for (let i = 0; i < 3; i++) { m.cyl(3.3, 3.5, 20, (i - 1) * 7.2, 10, 0, 0xd8dadc, 12); m.cone(3.4, 3, (i - 1) * 7.2, 21.5, 0, 0x9a9ea4, 12); } m.box(22, 0.8, 1.2, 0, 17, 0, 0x777a80); }, { name: 'Grain silos', size: 24, massMul: 0.18, solid: true });
def('cooltower', 'energy', (m) => { m.cyl(7.5, 11, 14, 0, 7, 0, 0xd8d6d0, 16); m.cyl(7, 7.5, 14, 0, 21, 0, 0xd8d6d0, 16); m.sph(5, 0, 29, 0, 0xf2f4f6, { sy: 0.6 }, 8); }, { name: 'Cooling tower', size: 30, massMul: 0.12, solid: true });
def('smokestack', 'energy', (m) => { m.cyl(2.4, 3.4, 46, 0, 23, 0, 0xb85a42, 12); for (const y of [30, 38, 44]) m.cyl(2.3 + (46 - y) * -0.02 + 0.3, 2.4, 3, 0, y, 0, WHITE, 12); m.cyl(2.6, 2.4, 0.6, 0, 46.3, 0, 0x333333, 12); }, { name: 'Smokestack', size: 46, massMul: 0.1, solid: true });
def('gantry', 'structure', (m) => { for (const [x, z] of [[-4.5, -5], [4.5, -5], [-4.5, 5], [4.5, 5]]) m.box(0.9, 34, 0.9, x, 17, z, 0x2f6aa8); m.box(11, 1.4, 14, 0, 34.6, 0, 0x2f6aa8); m.box(5, 2, 50, 0, 36, 18, 0x3a78b8); m.box(3.4, 2.6, 6, 0, 33, 28, 0xd8d8d4); m.box(0.2, 14, 0.2, 0, 27, 28, 0x444444); m.box(2.6, 1.2, 2.4, 0, 19.8, 28, RED); }, { name: 'Container crane', colR: 7, size: 52, massMul: 0.05, solid: true });
def('tugboat', 'vehicle', (m) => { m.box(5, 2, 13, 0, 1.2, 0, 0x2a2e36); m.cone(2.5, 3, 0, 1.2, 7.4, 0x2a2e36, 4, { rx: Math.PI / 2, sz: 0.5 }); m.box(4.6, 0.4, 12.6, 0, 2.4, 0, RED); m.box(3.6, 2.6, 4.2, 0, 3.8, -1.5, 0xf2f2ee); m.box(3.7, 0.8, 3.4, 0, 4.1, -1.5, GLASS); m.cyl(0.7, 0.7, 2.4, 0, 6, -2.8, 0x333333, 6); }, { name: 'Tugboat', size: 14, massMul: 0.5, speed: 3, draft: 0.8 });
def('yacht', 'vehicle', (m) => { m.box(4.2, 1.6, 17, 0, 1.0, 0, WHITE); m.cone(2.1, 4, 0, 1.0, 10.5, WHITE, 4, { rx: Math.PI / 2, sz: 0.45 }); m.box(3.6, 1.6, 9, 0, 2.6, -1.5, 0xe8e8e4); m.box(3.7, 0.7, 8, 0, 2.8, -1.5, GLASS); m.box(2.6, 1.4, 4, 0, 4.2, -2.5, 0xe8e8e4); m.cyl(0.08, 0.08, 4, 0, 6.5, -2.5, 0xaaaaaa, 4); }, { name: 'Yacht', size: 18, massMul: 0.4, speed: 5, draft: 0.5 });
def('ferry', 'vehicle', (m) => { m.box(11, 4, 42, 0, 2.4, 0, 0x2f5f8a); m.cone(5.5, 8, 0, 2.4, 25, 0x2f5f8a, 4, { rx: Math.PI / 2, sz: 0.45 }); m.box(11.4, 0.6, 42.4, 0, 4.6, 0, RED); m.box(10, 2.8, 36, 0, 6.4, -1, WHITE); m.box(10.1, 0.9, 34, 0, 6.8, -1, GLASS); m.box(8, 2.6, 22, 0, 9, -3, WHITE); m.box(8.1, 0.8, 20, 0, 9.3, -3, GLASS); m.box(5, 3, 5, 0, 12, 4, WHITE); m.cyl(1.2, 1.2, 4, 0, 12.8, -10, 0xd8a82a, 8); }, { name: 'Ferry', size: 44, massMul: 0.08, speed: 3.4, draft: 1.6 });
def('airliner', 'vehicle', (m) => { m.cyl(3.1, 3.1, 52, 0, 4.6, 0, 0xf4f4f2, 12, { rx: Math.PI / 2 }); m.sph(3.1, 0, 4.6, 26, 0xf4f4f2, { sz: 1.4 }, 10); m.cone(3.1, 8, 0, 4.9, -29, 0xf4f4f2, 10, { rx: -Math.PI / 2 }); m.box(52, 0.5, 8, 0, 3.4, 4, 0xdfe2e6, { sy: 1 }); m.box(0.5, 9, 7, 0, 10, -26, 0x2f5f8a); m.box(16, 0.4, 4.4, 0, 5.4, -26, 0xdfe2e6); for (const x of [-10, 10]) m.cyl(1.4, 1.4, 5, x, 2.2, 6, 0x888e96, 8, { rx: Math.PI / 2 }); m.box(3, 0.6, 52, 0, 4.4, 0, 0x2f5f8a); }, { name: 'Airliner', size: 56, massMul: 0.03, solid: true });
def('hangar', 'structure', (m) => { m.box(26, 9, 22, 0, 4.5, 0, 0xc4c8cc); m.cyl(13, 13, 22, 0, 9, 0, 0xb4b8bc, 12, { rx: Math.PI / 2, sy: 0.38 }); m.box(16, 8, 0.4, 0, 4, 11.1, 0x6a7078); }, { name: 'Hangar', size: 26, massMul: 0.2, solid: true });
def('bigtree', 'nature', (m) => { m.cyl(0.8, 1.3, 9, 0, 4.5, 0, 0x5b3e24, 7); m.sph(6.5, 0, 12.5, 0, 0x3a7a34, { sy: 0.85 }, 8); m.sph(4.6, 4.4, 10, 1.4, 0x46903e, {}, 6); m.sph(4.4, -4.2, 10.5, -1.8, 0x2f6a2c, {}, 6); m.sph(3.6, 0.6, 16, 1, 0x56a04a, {}, 6); }, { name: 'Giant tree', colR: 1.4, tint: [0xffffff, 0xf4e8c4, 0xd4dcc4], size: 18, massMul: 0.2 });
def('oak', 'nature', (m) => { m.cyl(0.45, 0.7, 5, 0, 2.5, 0, 0x5b3e24, 6); m.sph(3.8, 0, 7, 0, 0x4a8a3a, { sy: 0.85 }, 7); m.sph(2.6, 2.4, 5.8, 0.6, 0x56a046, {}, 6); m.sph(2.4, -2.2, 6, -0.8, 0x3a7a30, {}, 6); }, { name: 'Oak', colR: 0.78, tint: [0xffffff, 0xf4e8c4, 0xe6d8b0], size: 10.5, massMul: 0.25 });
/* ---- GFX ---- the two big trees get leafy crowns and bark like the street trees; the simple shapes above stay as build0, so their size, radius and mass are unchanged. Not on phones / low. */
if (!LO) for (const [key, build] of [['oak', oak], ['bigtree', bigtree]]) { const k = KINDS[key]; if (k && !k.tier) { k.build0 = k.build; k.build = (m) => build(m); k.buildFar = (m) => build(m, true); k.farPx = 150; } }

// ---- MODELS ---- body variants of the plain car (hatchback, SUV, pickup). Registered last so every earlier kind keeps its id. They take the car's footprint, mass and
// options (build0 = the car's measuring shape), so the game treats them as cars; `boom` carries the car's blast size for destroy.js, which has no entry for them.
// City.S() only hands one out once traffic.js has a class for it (it sets `drives`): until then every car stays the plain sedan. Phones and the low tier keep the single car kind (no extra batches).
if (!LO && KINDS.car && !KINDS.car.tier) {
  const c = KINDS.car, o = { yawOff: c.yawOff, ai: c.ai, speed: c.speed, name: c.name, tint: c.tint, massMul: c.massMul, build0: c.build0 || c.build, boom: 2.2, carVar: true };
  for (const [k, f] of [['carH', hatch], ['carS', suv], ['pickup', pickup]]) def(k, 'vehicle', (m) => f(m, false), { ...o, buildFar: (m) => f(m, true), farPx: 95 });
}
/* CITY LIFE: tall things of the works, the harbour and the stadium can be knocked over (js/places.js: they crush what they fall on) */
if (!LO) for (const [n, t] of [['gantry', 0.35], ['smokestack', 0.4], ['stadiumlight', 0.6], ['crane', 0.4]]) if (KINDS[n]) KINDS[n].topple = t;
