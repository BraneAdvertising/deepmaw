// ---- MODELS ---- street furniture and plants with more to look at from ankle height. Same footprints as the simple models they replace (kinds.js keeps the old sizes).
import * as THREE from 'three';
import { fxc } from './model_fx.js';

const N0 = fxc(0, 0), GL = fxc(0, 2), CH = fxc(0, 3), LP = fxc(0, 4), T1 = fxc(1, 0);
const IRON = 0x33373d, WOOD = 0x8a5a30;
/** smooth blob (canopy, bush): darker underneath, lighter on top */
const blob = (m, r, x, y, z, col, o = {}, ws = 7, hs = 5) => { const i0 = m.p.length / 3; m._add(new THREE.SphereGeometry(r, ws, hs), x, y, z, col, o); const sy = r * (o.sy ?? 1); m.shadeY(i0, y - sy, y + sy, o.lo ?? 0.62, o.hi ?? 1.12); };

export function lamp(m) {
  m.cyl(0.16, 0.2, 0.5, 0, 0.25, 0, IRON, 6, { fx: N0 });
  m.cyl(0.055, 0.085, 6.3, 0, 3.65, 0, 0x4a4e55, 6, { open: true, fx: N0 });
  m.cyl(0.05, 0.055, 0.5, 0, 6.72, 0.17, 0x4a4e55, 4, { open: true, rx: 0.75, fx: N0 }); m.cyl(0.045, 0.05, 0.75, 0, 6.93, 0.68, 0x4a4e55, 4, { open: true, rx: 1.45, fx: N0 });   // swept arm
  m.box(0.34, 0.1, 0.74, 0, 6.93, 1.2, 0x3a3e45, { fx: N0 }); m.box(0.4, 0.05, 0.86, 0, 6.985, 1.2, 0x3a3e45, { fx: N0 });   // head + hood
  m.box(0.28, 0.06, 0.62, 0, 6.85, 1.2, 0xfff0c0, { fx: LP });                                                             // lens
  m.box(0.02, 0.5, 0.34, 0.075, 2.5, 0, 0x2f6fb0, { fx: N0 });                                                              // banner plate
}
export function trafficlight(m) {
  m.cyl(0.13, 0.17, 0.45, 0, 0.225, 0, 0x2a2d33, 8, { fx: N0 }); m.cyl(0.07, 0.09, 4.7, 0, 2.8, 0, 0x3a3e45, 8, { open: true, fx: N0 });
  m.box(0.12, 0.12, 1.1, 0, 5.05, 0.5, 0x3a3e45, { fx: N0 }); m.box(0.16, 0.16, 0.16, 0, 5.12, 0, 0x2a2d33, { fx: N0 });
  m.box(0.17, 0.26, 0.1, 0, 1.25, 0.1, 0xe8c62a, { fx: N0 }); m.box(0.08, 0.08, 0.03, 0, 1.25, 0.16, 0x22252a, { fx: N0 });   // push-button box
}
export function bench(m) {
  for (const z of [-0.14, 0.02, 0.18]) m.box(1.8, 0.045, 0.13, 0, 0.5, z, WOOD, { fx: N0 });
  for (const y of [0.72, 0.92]) m.box(1.8, 0.14, 0.04, 0, y, -0.225, WOOD, { rx: -0.12, fx: N0, shade: y > 0.8 ? 1.06 : 0.94 });
  for (const s of [-1, 1]) { m.box(0.07, 0.48, 0.07, s * 0.8, 0.24, 0.17, IRON, { fx: N0 }); m.box(0.07, 1.0, 0.07, s * 0.8, 0.5, -0.215, IRON, { rx: -0.06, fx: N0 }); m.box(0.07, 0.06, 0.46, s * 0.8, 0.46, -0.02, IRON, { fx: N0 }); m.box(0.08, 0.05, 0.44, s * 0.8, 0.72, -0.01, IRON, { fx: N0 }); m.box(0.06, 0.22, 0.06, s * 0.8, 0.6, 0.18, IRON, { fx: N0 }); }
}
export function bin(m) {
  m.cyl(0.35, 0.29, 0.9, 0, 0.46, 0, 0x33684a, 10, { fx: N0 }); m.cyl(0.365, 0.365, 0.07, 0, 0.3, 0, 0x244a35, 10, { open: true, fx: N0 }); m.cyl(0.375, 0.375, 0.07, 0, 0.82, 0, 0x244a35, 10, { open: true, fx: N0 });
  m.cyl(0.38, 0.38, 0.05, 0, 0.93, 0, 0x26282c, 10, { fx: N0 }); m.cyl(0.2, 0.36, 0.07, 0, 0.99, 0, 0x2e3035, 10, { fx: N0 }); m.cyl(0.13, 0.13, 0.012, 0, 1.019, 0, 0x08080a, 8, { fx: N0 });
  m.box(0.2, 0.2, 0.012, 0, 0.56, 0.325, 0xe8e8e0, { rx: -0.066, fx: N0 });
}
export function hydrant(m) {
  m.cyl(0.21, 0.21, 0.05, 0, 0.025, 0, 0x8a1f18, 8, { fx: N0 }); m.cyl(0.15, 0.17, 0.56, 0, 0.33, 0, 0xd23a2a, 8, { open: true, fx: N0 }); m.cyl(0.18, 0.18, 0.05, 0, 0.62, 0, 0xb02c20, 8, { fx: N0 });
  m.sph(0.155, 0, 0.66, 0, 0xd23a2a, { sy: 1.25, fx: N0 }, 8); m.cyl(0.045, 0.045, 0.09, 0, 0.9, 0, 0xc9ccd2, 5, { fx: CH });
  for (const s of [-1, 1]) { m.cyl(0.075, 0.075, 0.12, s * 0.19, 0.46, 0, 0xd23a2a, 6, { rz: Math.PI / 2, fx: N0 }); m.cyl(0.055, 0.055, 0.03, s * 0.235, 0.46, 0, 0xc9ccd2, 5, { rz: Math.PI / 2, fx: CH }); }
  m.cyl(0.095, 0.095, 0.11, 0, 0.42, 0.145, 0xd23a2a, 6, { rx: Math.PI / 2, fx: N0 }); m.cyl(0.07, 0.07, 0.03, 0, 0.42, 0.185, 0xc9ccd2, 6, { rx: Math.PI / 2, fx: CH });
}
export function mailbox(m) {
  for (const [x, z] of [[-0.19, -0.17], [0.19, -0.17], [-0.19, 0.17], [0.19, 0.17]]) m.box(0.05, 0.42, 0.05, x, 0.21, z, 0x1d2f5c, { fx: N0 });
  m.box(0.5, 0.7, 0.45, 0, 0.77, 0, 0x2a5aaa, { fx: fxc(0, 1) }); m.cyl(0.225, 0.225, 0.5, 0, 1.12, 0, 0x2a5aaa, 10, { rz: Math.PI / 2, fx: fxc(0, 1) });
  m.box(0.34, 0.035, 0.02, 0, 1.12, 0.226, 0x0c1424, { fx: N0 }); m.box(0.36, 0.09, 0.03, 0, 1.17, 0.228, 0x1d3f7c, { rx: 0.3, fx: N0 }); m.box(0.3, 0.2, 0.012, 0, 0.8, 0.228, 0xf2f2ec, { fx: N0 }); m.box(0.2, 0.05, 0.014, 0, 0.84, 0.229, 0xc0392b, { fx: N0 });
}
export function busstop(m) {
  m.box(3.6, 0.1, 1.6, 0, 2.62, 0, 0x4a4f56, { fx: N0 }); m.box(3.5, 0.05, 1.5, 0, 2.55, 0, 0xcfd6dc, { fx: N0 });
  for (const s of [-1, 1]) { m.box(0.09, 2.6, 0.09, s * 1.7, 1.3, 0.6, 0x4a4f56, { fx: N0 }); m.box(0.09, 2.6, 0.09, s * 1.7, 1.3, -0.7, 0x4a4f56, { fx: N0 }); }
  m.box(3.3, 1.75, 0.03, 0, 1.5, -0.7, 0x8fb4c8, { fx: GL }); m.box(3.4, 0.07, 0.07, 0, 0.6, -0.7, 0x4a4f56, { fx: N0 }); m.box(3.4, 0.07, 0.07, 0, 2.4, -0.7, 0x4a4f56, { fx: N0 });
  m.box(0.03, 1.75, 1.15, -1.7, 1.5, -0.08, 0x8fb4c8, { fx: GL });
  m.box(0.08, 1.7, 1.1, 1.7, 1.45, -0.08, 0x22252a, { fx: N0 }); m.box(0.02, 1.5, 0.94, 1.652, 1.45, -0.08, 0xf2e6c8, { fx: LP }); m.box(0.022, 0.5, 0.7, 1.648, 1.6, -0.08, 0xd9513a, { fx: LP });   // lit poster
  m.box(2.0, 0.07, 0.42, -0.3, 0.52, -0.4, 0x6a4a2a, { fx: N0 }); for (const x of [-1.15, 0.55]) m.box(0.07, 0.5, 0.36, x, 0.25, -0.4, 0x4a4f56, { fx: N0 });
  m.box(0.5, 0.3, 0.04, -1.2, 2.82, 0.7, 0x2f6fb0, { fx: N0 }); m.box(0.2, 0.14, 0.045, -1.2, 2.82, 0.702, 0xf4f4f0, { fx: N0 });
}
export function kiosk(m) {
  m.box(3, 2.4, 2.4, 0, 1.2, 0, 0xe8e0d0, { fx: N0 }); m.box(3.02, 0.5, 2.42, 0, 0.25, 0, 0x7d8a8f, { fx: N0 }); m.box(3.4, 0.14, 2.8, 0, 2.53, 0, 0xb5403a, { fx: N0 });
  m.box(2.4, 0.95, 0.04, 0, 1.45, 1.205, 0x1c2b3a, { fx: GL }); m.box(2.6, 0.08, 0.3, 0, 0.95, 1.3, 0x8a5a30, { fx: N0 });
  for (let i = 0; i < 6; i++) m.box(0.5, 0.05, 0.75, -1.25 + i * 0.5, 2.3, 1.5, i % 2 ? 0xf4f0e6 : 0xc84a3a, { rx: 0.42, fx: N0 });   // striped awning
  m.box(1.6, 0.34, 0.05, 0, 2.2, 1.22, 0x2a3138, { fx: N0 }); m.box(1.3, 0.2, 0.055, 0, 2.2, 1.223, 0xffd76a, { fx: LP });
  m.box(0.8, 1.9, 0.04, 0.9, 1.0, -1.205, 0x6a5a48, { fx: N0 }); for (const x of [-1.0, -0.3, 0.4]) m.box(0.5, 0.36, 0.02, x, 1.3 + (x > -0.5 ? 0.2 : 0), 1.23, [0xe0503a, 0x3a8ad0, 0xf0c030][Math.round(x + 1.2) % 3], { fx: N0 });
}
export function billboard(m) {
  m.cyl(0.36, 0.5, 8, 0, 4, 0, 0x666a70, 8, { open: true, fx: N0 }); m.cyl(0.7, 0.7, 0.2, 0, 0.1, 0, 0x55585e, 8, { fx: N0 });
  m.box(12, 5, 0.3, 0, 10, -0.1, 0x3b3f46, { fx: N0 }); m.box(11.6, 4.6, 0.12, 0, 10, 0.1, 0xf4efe2, { fx: N0 });
  m.box(11.6, 2.0, 0.13, 0, 8.7, 0.102, 0xe0503a, { fx: N0 }); m.box(4.6, 2.2, 0.14, -3.1, 10.9, 0.104, 0xffd35a, { fx: N0 }); m.box(5.2, 0.5, 0.14, 2.4, 11.2, 0.104, 0x2a3a5c, { fx: N0 }); m.box(3.6, 0.36, 0.14, 1.6, 10.4, 0.104, 0x2a3a5c, { fx: N0 }); m.box(2.2, 0.5, 0.15, 3.8, 8.7, 0.106, 0xfff4d6, { fx: N0 });
  m.box(12, 0.08, 0.9, 0, 7.42, 0.2, 0x55585e, { fx: N0 }); m.box(12, 0.05, 0.05, 0, 7.95, 0.62, 0x55585e, { fx: N0 });   // catwalk
  for (const x of [-4, 0, 4]) { m.box(0.06, 0.06, 0.9, x, 12.7, 0.2, 0x55585e, { fx: N0 }); m.box(0.5, 0.1, 0.22, x, 12.66, 0.62, 0xfff2c4, { fx: LP }); }
  for (const x of [-5, 5]) m.box(0.2, 5.3, 0.2, x, 9.9, -0.25, 0x55585e, { fx: N0 });
}
// ---------- plants (whole model takes the instance tint, like the simple ones) ----------
export function tree(m) {
  m.cyl(0.22, 0.34, 3.4, 0, 1.7, 0, 0x6b4a2c, 6, { open: true }); m.cyl(0.34, 0.52, 0.4, 0, 0.2, 0, 0x5d4026, 6, { open: true });
  m.cyl(0.09, 0.15, 1.7, 0.55, 3.5, 0.2, 0x6b4a2c, 4, { open: true, rz: -0.75 }); m.cyl(0.08, 0.13, 1.6, -0.5, 3.7, -0.25, 0x6b4a2c, 4, { open: true, rz: 0.7, rx: -0.3 });
  blob(m, 2.3, 0, 5.0, 0, 0x3f8a3a, { sy: 0.86 }, 8, 5); blob(m, 1.6, 1.45, 4.15, 0.6, 0x4a9a42, { sy: 0.9 }, 6, 4); blob(m, 1.5, -1.38, 4.4, -0.7, 0x377a32, { sy: 0.9 }, 6, 4);
  blob(m, 1.3, 0.2, 5.75, -1.1, 0x44923e, { sy: 0.85 }, 5, 3); blob(m, 1.25, -0.5, 4.3, 1.3, 0x4c9c46, { sy: 0.85 }, 5, 3);
}
export function treeS(m) {
  m.cyl(0.1, 0.19, 1.9, 0, 0.95, 0, 0x6b4a2c, 6, { open: true });
  blob(m, 1.22, 0, 2.8, 0, 0x5aa040, { sy: 0.94 }, 7, 4); blob(m, 0.85, 0.72, 2.35, 0.3, 0x70b050, {}, 5, 3); blob(m, 0.7, -0.5, 3.1, -0.3, 0x64a848, {}, 5, 3);
}
export function bush(m) {
  blob(m, 0.7, 0, 0.55, 0, 0x3f7a35, { sy: 0.8 }, 7, 4); blob(m, 0.5, 0.45, 0.4, 0.2, 0x4a8a3c, {}, 5, 3); blob(m, 0.45, -0.4, 0.4, -0.2, 0x377030, {}, 5, 3); blob(m, 0.36, 0.05, 0.8, 0.3, 0x55963f, {}, 4, 3);
}
export function pine(m) {
  m.cyl(0.16, 0.34, 3.0, 0, 1.5, 0, 0x5a3e28, 6, { open: true });
  for (let i = 0; i < 5; i++) { const i0 = m.p.length / 3, r = 2.24 - i * 0.42, y = 3.0 + i * 1.55, h = 2.9 - i * 0.12; m.cone(r, h, 0, y, 0, i % 2 ? 0x2f6a3a : 0x275c32, 9, { open: true, ry: i * 0.5 }); m.shadeY(i0, y - h / 2, y + h / 2, 0.66, 1.16); }
}
export function palm(m) {
  for (let i = 0; i < 6; i++) m.cyl(0.165 - i * 0.012, 0.2 - i * 0.012, 1.42, i * i * 0.02, 0.7 + i * 1.37, 0, i % 2 ? 0x9a7a4e : 0x8a6c44, 6, { open: true, rz: -0.03 - i * 0.02 });
  const cx = 0.5, cy = 8.2;
  for (let i = 0; i < 9; i++) {   // fronds: two-segment arcs with a leaflet V
    const a = i / 9 * Math.PI * 2 + 0.2, ca = Math.cos(a), sa = Math.sin(a), L1 = 1.6, L2 = 1.55, w = 0.42, px = -sa, pz = ca, g = i % 2 ? 0x4a9a3a : 0x3f8a34;
    const A = [cx, cy, 0], B = [cx + sa * L1, cy + 0.45, ca * L1], C = [cx + sa * (L1 + L2), cy - 0.3, ca * (L1 + L2)], q = (P, s, d) => [P[0] + px * s * w, P[1] - d, P[2] + pz * s * w];
    for (const s of [-1, 1]) { const b1 = q(B, s, 0.22), c1 = q(C, s * 0.25, 0.1); if (s > 0) { m.tri(A, B, b1, g); m.tri(B, C, c1, g, { shade: 0.9 }); m.tri(B, c1, b1, g, { shade: 0.9 }); m.tri(A, b1, B, g, { shade: 0.7 }); m.tri(B, c1, C, g, { shade: 0.65 }); m.tri(B, b1, c1, g, { shade: 0.65 }); } else { m.tri(A, b1, B, g); m.tri(B, c1, C, g, { shade: 0.9 }); m.tri(B, b1, c1, g, { shade: 0.9 }); m.tri(A, B, b1, g, { shade: 0.7 }); m.tri(B, C, c1, g, { shade: 0.65 }); m.tri(B, c1, b1, g, { shade: 0.65 }); } }
  }
  for (const [x, z] of [[0.3, 0.15], [0.7, -0.1], [0.5, 0.25]]) m.sph(0.17, x, 7.95, z, 0x6a4a2a, {}, 5);
}
