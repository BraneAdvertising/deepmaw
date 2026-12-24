import * as THREE from 'three';
import { LO } from './model_fx.js';
import { HEAPS } from './rubble.js';
import { person } from './model_life.js';
import * as LIFE from './model_life.js';
import * as VEH from './model_veh.js';
import * as PROP from './model_props.js';
import * as FLORA from './flora_models.js';   /* NATURE */

// ------------------------------------------------------------------
// Tiny procedural model builder: merges primitives into one vertex-colored geometry
// ------------------------------------------------------------------
const tM = new THREE.Matrix4(), tQ = new THREE.Quaternion(), tE = new THREE.Euler(), tV = new THREE.Vector3(), tS = new THREE.Vector3(), tN = new THREE.Matrix3(), tP = new THREE.Vector3(), tC = new THREE.Color();
const FX0 = [1, 0, 0, 0];   // ---- MODELS ---- default per-vertex code: tinted by the instance colour, matte, rigid (see model_fx.js)
export class Model {
  constructor() { this.p = []; this.n = []; this.c = []; this.f = []; this.fx = FX0; }
  _add(geo, cx, cy, cz, col, o) {
    const g = geo.index ? geo.toNonIndexed() : geo;
    tE.set(o.rx || 0, o.ry || 0, o.rz || 0, 'YXZ'); tQ.setFromEuler(tE); tS.set(o.sx ?? 1, o.sy ?? 1, o.sz ?? 1);
    tM.compose(tV.set(cx, cy, cz), tQ, tS); tN.getNormalMatrix(tM);
    const pa = g.attributes.position, na = g.attributes.normal; tC.set(col); const sh = o.shade ?? 1, F = o.fx || this.fx;
    for (let i = 0; i < pa.count; i++) {
      tP.fromBufferAttribute(pa, i).applyMatrix4(tM); this.p.push(tP.x, tP.y, tP.z);
      tP.fromBufferAttribute(na, i).applyMatrix3(tN).normalize(); this.n.push(tP.x, tP.y, tP.z);
      this.c.push(tC.r * sh, tC.g * sh, tC.b * sh); this.f.push(F[0], F[1], F[2], F[3]);
    }
    geo.dispose(); if (g !== geo) g.dispose();
    return this;
  }
  box(w, h, d, cx, cy, cz, col, o = {}) { return this._add(new THREE.BoxGeometry(w, h, d), cx, cy, cz, col, o); }
  cyl(rt, rb, h, cx, cy, cz, col, seg = 8, o = {}) { return this._add(new THREE.CylinderGeometry(rt, rb, h, seg, 1, !!o.open), cx, cy, cz, col, o); }   // o.open: no end caps
  cone(r, h, cx, cy, cz, col, seg = 6, o = {}) { return this._add(new THREE.CylinderGeometry(0, r, h, seg, 1, !!o.open), cx, cy, cz, col, o); }
  sph(r, cx, cy, cz, col, o = {}, seg = 8) { return this._add(new THREE.SphereGeometry(r, seg, Math.max(3, seg >> 1)), cx, cy, cz, col, o); }
  ico(r, cx, cy, cz, col, o = {}) { return this._add(new THREE.IcosahedronGeometry(r, 0), cx, cy, cz, col, o); }
  // ---- MODELS ---- raw faces (flat normal from the winding: counter-clockwise seen from outside) and lofted hulls
  tri(a, b, c, col, o = {}) {
    const ux = b[0] - a[0], uy = b[1] - a[1], uz = b[2] - a[2], vx = c[0] - a[0], vy = c[1] - a[1], vz = c[2] - a[2];
    let nx = uy * vz - uz * vy, ny = uz * vx - ux * vz, nz = ux * vy - uy * vx; const l = Math.hypot(nx, ny, nz); if (l < 1e-9) return this; nx /= l; ny /= l; nz /= l;
    tC.set(col); const sh = o.shade ?? 1, F = o.fx || this.fx;
    for (const q of [a, b, c]) { this.p.push(q[0], q[1], q[2]); this.n.push(nx, ny, nz); this.c.push(tC.r * sh, tC.g * sh, tC.b * sh); this.f.push(F[0], F[1], F[2], F[3]); }
    return this;
  }
  quad(a, b, c, d, col, o = {}) { return this.tri(a, b, c, col, o).tri(a, c, d, col, o); }
  /** hull through cross-sections secs[i] = { x, pts: [[y, z], ...] } (same point count, in order around the section) along the model's x axis; paint(i, j) -> [colour, fx, shade] or
   *  null (skip) for the face between sections i, i + 1 and points j, j + 1; the faces are wound so that they look away from the hull's axis. caps: paint for the two end faces. */
  loft(secs, paint, caps) {
    const n = secs[0].pts.length, cen = secs.map((s) => { let y = 0, z = 0; for (const p of s.pts) { y += p[0]; z += p[1]; } return [s.x, y / n, z / n]; });
    for (let i = 0; i + 1 < secs.length; i++) {
      const A = secs[i], B = secs[i + 1], mx = (A.x + B.x) / 2, my = (cen[i][1] + cen[i + 1][1]) / 2, mz = (cen[i][2] + cen[i + 1][2]) / 2;
      for (let j = 0; j < n; j++) {
        const k = (j + 1) % n, P = paint(i, j); if (!P) continue;
        const a = [A.x, A.pts[j][0], A.pts[j][1]], b = [B.x, B.pts[j][0], B.pts[j][1]], c = [B.x, B.pts[k][0], B.pts[k][1]], d = [A.x, A.pts[k][0], A.pts[k][1]];
        // outward test on the face centre
        const fx = (a[0] + b[0] + c[0] + d[0]) / 4 - mx, fy = (a[1] + b[1] + c[1] + d[1]) / 4 - my, fz = (a[2] + b[2] + c[2] + d[2]) / 4 - mz;
        const ux = c[0] - a[0], uy = c[1] - a[1], uz = c[2] - a[2], vx = d[0] - b[0], vy = d[1] - b[1], vz = d[2] - b[2];
        const nx = uy * vz - uz * vy, ny = uz * vx - ux * vz, nz = ux * vy - uy * vx, o = { fx: P[1] || this.fx, shade: P[2] ?? 1 };
        if (ny * fy + nz * fz + nx * fx * 0.2 >= 0) this.quad(a, b, c, d, P[0], o); else this.quad(a, d, c, b, P[0], o);
      }
    }
    if (caps) for (const e of [0, secs.length - 1]) {
      const S = secs[e], P = caps(e === 0 ? 0 : 1); if (!P) continue; const o = { fx: P[1] || this.fx, shade: P[2] ?? 1 }, C = cen[e], out = e === 0 ? -1 : 1;
      for (let j = 0; j < n; j++) {
        const k = (j + 1) % n, a = [S.x, S.pts[j][0], S.pts[j][1]], b = [S.x, S.pts[k][0], S.pts[k][1]];
        const nx = (a[1] - C[1]) * (b[2] - C[2]) - (a[2] - C[2]) * (b[1] - C[1]); if (nx * out >= 0) this.tri(C, a, b, P[0], o); else this.tri(C, b, a, P[0], o);
      }
    }
    return this;
  }
  /** multiply the colours of the vertices added since vertex i0 by a factor that runs from s0 at height y0 to s1 at y1 (cheap ambient shading of canopies) */
  shadeY(i0, y0, y1, s0, s1) { for (let i = i0; i < this.p.length / 3; i++) { const t = Math.min(1, Math.max(0, (this.p[i * 3 + 1] - y0) / (y1 - y0))), f = s0 + (s1 - s0) * t; this.c[i * 3] *= f; this.c[i * 3 + 1] *= f; this.c[i * 3 + 2] *= f; } return this; }
  get tris() { return this.p.length / 9; }
  geometry() {
    const g = new THREE.BufferGeometry();
    g.setAttribute('position', new THREE.Float32BufferAttribute(this.p, 3));
    g.setAttribute('normal', new THREE.Float32BufferAttribute(this.n, 3));
    g.setAttribute('color', new THREE.Float32BufferAttribute(this.c, 3));
    g.setAttribute('aFx', new THREE.Float32BufferAttribute(this.f, 4));
    for (let i = 0; i < this.f.length; i += 4) if (this.f[i] >= 20 && this.f[i] < 40 || this.f[i] >= 64 && this.f[i] < 68) { g.userData.leafy = true; break; }   /* ---- SURFACES ---- a plant (surf 5 and up): its shadow sways with it (model_fx.js plantDepth) */
    g.computeBoundingBox(); g.computeBoundingSphere(); return g;
  }
}

// ------------------------------------------------------------------
// Kind registry
// ------------------------------------------------------------------
export const CATS = ['life', 'vehicle', 'structure', 'nature', 'energy', 'military'];
export const KINDS = {};
export const def = (name, cat, build, o = {}) => { KINDS[name] = { name, cat, build, ai: 'static', massMul: 1, ...o }; };   // ---- SCALE ---- exported: tier kinds (js/tiers/*.js) register with def(..., { tier: N })

const WHITE = 0xffffff, BLACK = 0x15161a, GLASS = 0x1c2b3a, TIRE = 0x17171a, CHROME = 0xb5bac2;

// ---------- LIFE ----------
const PERSON_STYLES = [[0xd9453a, 0x2c3a5c, 0x3a2a1a], [0x3a7bd9, 0x35353a, 0x1a1a1a], [0xe8c43a, 0x4a4036, 0x6a4a2a], [0x4bb36c, 0x2a2f3c, 0x1a1210], [0xeeeeee, 0x5a4a3a, 0x8a6a3a], [0xb04bd0, 0x24262e, 0x2a1a10]];
// ---- MODELS ---- six archetypes (same kind ids as before); the old box figure stays as build0: it defines size / radius / mass (see buildKind), so nothing the game reads changes.
// The shirt takes the instance tint (PERSON_TINTS, picked per spawn from a position hash in city.js / an entity draw indoors), trousers a muted colour derived from it.
const personOld = ([shirt, pants, hair], i) => (m) => {
  const skin = [0xe0b08a, 0xc68a5e, 0x8d5a3a, 0xf0c8a0][i % 4];
  m.box(0.15, 0.8, 0.17, -0.09, 0.4, 0, pants); m.box(0.15, 0.8, 0.17, 0.09, 0.4, 0, pants);
  m.box(0.42, 0.62, 0.24, 0, 1.1, 0, shirt); m.box(0.1, 0.6, 0.12, -0.27, 1.08, 0, shirt, { rz: 0.08 }); m.box(0.1, 0.6, 0.12, 0.27, 1.08, 0, shirt, { rz: -0.08 });
  m.sph(0.115, 0, 1.56, 0, skin, {}, 6); m.sph(0.12, 0, 1.6, -0.015, hair, { sy: 0.7 }, 6);
};
export const PERSON_TINTS = [0x8a3a34, 0x4a6a8c, 0xb8963e, 0x5a7a5c, 0xdedcd4, 0x5c4a68, 0xa8643a, 0x3e6e70, 0xb8808c, 0x6a7078, 0x6e5440, 0x2c3650, 0xd8ccb0, 0x74804c, 0x702a38, 0x34363a];   /* CITY LIFE: what people really wear: washed, dark, a few bright ones */
const PERSON_LOOKS = [
  { type: 'man', skin: 0, hair: 0, build: 0.15 }, { type: 'woman', skin: 3, hair: 2, h: 0.95 }, { type: 'office', skin: 1, hair: 1, top: 0x5a606c, legs: 0x23262d, shoe: 0x121214 },
  { type: 'tourist', skin: 5, hair: 3, legs: 0xcdb891, h: 0.98, bag: 0x7a4a2a, build: 0.7 }, { type: 'worker', skin: 2, hair: 5, legs: 0x34455e, h: 1.02, shoe: 0x5a4022, build: 0.55 }, { type: 'tourist', skin: 0, hair: 2, h: 0.96, shoe: 0xf2f2f2 }];
PERSON_STYLES.forEach((st, i) => def('person' + i, 'life', (m) => person(m, PERSON_LOOKS[i], LO), { ai: 'walker', speed: 1.5, name: 'Civilian', group: 'person', build0: personOld(st, i), tint: PERSON_TINTS }));
/* CITY LIFE: six more people for the busy pavements (js/streetlife.js): coat, hoodie, trouser suit, cap, headscarf, runner */
const PERSON_MORE = [{ type: 'man', skin: 1, hair: 0, coat: 1, scarf: 0x7a3a30, shoe: 0x1a1614, legs: 0x22242a }, { type: 'man', skin: 2, hair: 1, hood: 1, build: -0.6, style: 'curly', legs: 0x2f3b50, shoe: 0xe4e2dc, umb: 0x7a2a28 }, { type: 'office', skin: 0, hair: 2, long: 1, h: 0.95, top: 0x7a7d84, legs: 0x2a2c33, purse: 0x5a2f22, build: -0.35, tie: 0xe8e4da, umb: 0x2a4a5a }, { type: 'man', skin: 1, hair: 4, cap: 0x3a4048, peak: 1, legs: 0x5c5040, h: 0.97, build: 0.95, face: 2 }, { type: 'man', skin: 0, hair: 4, long: 1, h: 0.9, build: 0.45, coat: 1, style: 'bun', purse: 0x2a2420, legs: 0x2c2c30, umb: 0xa88a3a }, { type: 'man', skin: 2, hair: 5, cap: 0x8a3f2c, bag: 0x3a4a3a, h: 1.05, build: -0.4, legs: 0x3a3f48 }];
if (!LO) PERSON_MORE.forEach((L, i) => def('personB' + i, 'life', (m) => person(m, L, false), { ai: 'walker', speed: 1.5, name: 'Civilian', group: 'person', build0: personOld(PERSON_STYLES[i], i), tint: PERSON_TINTS, buildFar: (m) => person(m, L, true), farPx: 58 }));
/* STORY people: the instanced stand-ins of the rigged figures in js/npc.js (the rig is drawn, the instance is hidden; eating, crushing and the hash work as for any person) */
for (const [nm, label, top, legs, shoe] of [['cop', 'Police Officer', 0x2b3a5c, 0x1b2131, 0x0e0e10], ['doctor', 'Doctor', 0xf3f3ef, 0x2f3b4b, 0x2a2a2a], ['nurse', 'Nurse', 0x4fb0a6, 0x4fb0a6, 0xf2f2f2], ['medic', 'Paramedic', 0x2b4a7a, 0x1e2a3c, 0x111111], ['trooper', 'Soldier', 0x58663c, 0x4c5833, 0x2a2418]])
  def(nm, 'life', (m) => person(m, { type: 'office', skin: 1, hair: 0, top, fixedTop: top, legs, shoe }, LO), { ai: 'static', speed: 1.5, name: label, group: 'person', story: true });
/* STORY:hospital stand-ins of the chapter 4 patients and security guards (js/story_hospital.js) */ for (const [nm, label, top, legs, shoe] of [['patient', 'Patient', 0xbfd9e6, 0xa9c7d6, 0xe6e6e6], ['guard', 'Security Guard', 0x3a3d44, 0x22242a, 0x0e0e10]]) def(nm, 'life', (m) => person(m, { type: 'office', skin: 1, hair: 0, top, fixedTop: top, legs, shoe }, LO), { ai: 'static', speed: 1.5, name: label, group: 'person', story: true });

def('crab', 'life', (m) => { m.sph(0.17, 0, 0.1, 0, 0xd8502e, { sy: 0.55, sx: 1.2 }, 6); m.sph(0.06, -0.12, 0.13, 0.12, 0xd8502e); m.sph(0.06, 0.12, 0.13, 0.12, 0xd8502e); m.box(0.05, 0.03, 0.1, -0.15, 0.1, 0.17, 0xc03a20); m.box(0.05, 0.03, 0.1, 0.15, 0.1, 0.17, 0xc03a20); }, { ai: 'crab', speed: 0.8, name: 'Crab', size: 0.4 });
const fishBuild = (len, col, belly) => (m) => {
  m.sph(len * 0.28, 0, 0, 0, col, { sx: 0.45, sy: 0.8, sz: 1.5 }, 6); m.sph(len * 0.2, 0, -len * 0.04, len * 0.02, belly, { sx: 0.3, sy: 0.5, sz: 1.2 }, 5);
  m.cone(len * 0.2, len * 0.3, 0, 0, -len * 0.5, col, 4, { rx: Math.PI / 2, sx: 0.25 }); m.cone(len * 0.1, len * 0.18, 0, len * 0.16, -len * 0.05, col, 3, { sx: 0.2 });
};
def('fish', 'life', (m) => { fishBuild(0.5, 0x7aa3c0, 0xd8e4ee)(m); m.sph(0.015, 0.06, 0.03, 0.14, 0x111111, {}, 4); m.sph(0.015, -0.06, 0.03, 0.14, 0x111111, {}, 4); }, { ai: 'fish', speed: 1.8, name: 'Fish', yoff: 0.2 });
def('fish2', 'life', fishBuild(0.8, 0xe0802a, 0xffd9a0), { ai: 'fish', speed: 2.2, name: 'Fish', yoff: 0.3 });
def('tuna', 'life', fishBuild(2.2, 0x38557a, 0xcdd7e0), { ai: 'fish', speed: 3.6, name: 'Tuna', yoff: 0.5 });
def('shark', 'life', (m) => { fishBuild(4.2, 0x6c7886, 0xe5eaee)(m); m.cone(0.25, 0.9, 0, 0.85, 0, 0x6c7886, 3, { sx: 0.3, rx: 0.2 }); }, { ai: 'fish', speed: 4.5, name: 'Shark', yoff: 0.5, massMul: 0.6 });
def('dolphin', 'life', (m) => { fishBuild(2.8, 0x7d8da0, 0xdfe6ec)(m); m.cone(0.16, 0.5, 0, 0.5, -0.1, 0x6d7d90, 3, { sx: 0.3, rx: 0.4 }); m.cone(0.07, 0.5, 0, -0.02, 1.5, 0x7d8da0, 5, { rx: Math.PI / 2 }); }, { ai: 'fish', speed: 5, name: 'Dolphin', yoff: 0.3, massMul: 0.6 });
def('whale', 'life', (m) => {
  m.sph(2.6, 0, 0, 0, 0x4a5d73, { sx: 1, sy: 0.95, sz: 2.7 }, 10); m.sph(2.2, 0, -0.9, 0.4, 0xc9d3dd, { sx: 0.9, sy: 0.7, sz: 2.2 }, 8);
  m.cone(1.6, 4.2, 0, 0.4, -8.4, 0x4a5d73, 4, { rx: -Math.PI / 2, sy: 1 }); m.box(6.4, 0.5, 2.4, 0, 0.3, -10.6, 0x4a5d73); m.cone(1, 2.5, 3.2, -1.2, 1.5, 0x4a5d73, 3, { rz: -1.2, rx: 0.5 }); m.cone(1, 2.5, -3.2, -1.2, 1.5, 0x4a5d73, 3, { rz: 1.2, rx: 0.5 });
}, { ai: 'whale', speed: 3, name: 'Whale', yoff: 0.5, massMul: 0.18 });
def('jelly', 'life', (m) => { m.sph(0.3, 0, 0.2, 0, 0xff9bd8, { sy: 0.7 }, 8); for (let i = 0; i < 5; i++) { const a = i * 1.256; m.cyl(0.015, 0.01, 0.6, Math.cos(a) * 0.14, -0.25, Math.sin(a) * 0.14, 0xffc4ea, 4); } }, { ai: 'jelly', speed: 0.5, name: 'Jellyfish', yoff: 0.4, glow: true });
def('cow', 'life', (m) => { m.box(0.8, 0.8, 1.7, 0, 1.0, 0, 0xf0ede6); m.box(0.5, 0.5, 0.5, 0, 1.15, 1.05, 0xf0ede6); for (const [x, z] of [[-.28, -.65], [.28, -.65], [-.28, .65], [.28, .65]]) m.box(0.16, 0.65, 0.16, x, 0.33, z, 0x30302e); m.box(0.4, 0.45, 0.6, 0.15, 1.25, -0.2, 0x2b2b2b); }, { ai: 'animal', speed: 0.7, name: 'Cow' });
def('sheep', 'life', (m) => { m.sph(0.45, 0, 0.62, 0, 0xf2f0ea, { sz: 1.3, sy: 0.85 }, 6); m.sph(0.16, 0, 0.7, 0.62, 0x2c2a28, {}, 5); for (const [x, z] of [[-.2, -.3], [.2, -.3], [-.2, .3], [.2, .3]]) m.box(0.08, 0.3, 0.08, x, 0.15, z, 0x2c2a28); }, { ai: 'animal', speed: 0.9, name: 'Sheep' });
def('dog', 'life', (m) => { m.box(0.25, 0.3, 0.6, 0, 0.42, 0, 0x9a6a3a); m.sph(0.15, 0, 0.55, 0.36, 0x9a6a3a, {}, 6); for (const [x, z] of [[-.08, -.2], [.08, -.2], [-.08, .2], [.08, .2]]) m.box(0.07, 0.28, 0.07, x, 0.14, z, 0x7a5028); }, { ai: 'animal', speed: 2.4, name: 'Dog' });

// ---------- VEHICLES ----------
const carBody = (m, L, W, H, wh) => {
  m.box(L, H * 0.42, W, 0, wh + H * 0.2, 0, WHITE); m.box(L * 0.5, H * 0.4, W * 0.9, -L * 0.05, wh + H * 0.6, 0, WHITE);
  m.box(L * 0.46, H * 0.3, W * 0.93, -L * 0.05, wh + H * 0.62, 0, GLASS, { shade: 1 });
  m.box(L * 1.001, H * 0.1, W * 1.001, 0, wh + H * 0.08, 0, 0x333338);
  for (const sx of [-1, 1]) for (const sz of [-1, 1]) m.cyl(wh, wh, W * 0.12, sx * L * 0.32, wh, sz * (W / 2 - 0.02), TIRE, 8, { rx: Math.PI / 2 });
  m.box(0.05, 0.12, 0.35, L / 2, wh + H * 0.24, 0.55 * W / 2 * 1.0, 0xfff2c4); m.box(0.05, 0.12, 0.35, L / 2, wh + H * 0.24, -0.55 * W / 2, 0xfff2c4);
  m.box(0.05, 0.1, 0.35, -L / 2, wh + H * 0.24, 0.55 * W / 2, 0xff2a2a); m.box(0.05, 0.1, 0.35, -L / 2, wh + H * 0.24, -0.55 * W / 2, 0xff2a2a);
};
def('car', 'vehicle', (m) => carBody(m, 4.3, 1.8, 1.45, 0.33), { yawOff: -Math.PI / 2, ai: 'car', speed: 11, name: 'Car', tint: [0x8e1f1b, 0x2a4668, 0xdcdcd8, 0x1c1d20, 0x9a9ea2, 0x4a4e52, 0x2f4a3c, 0x7a6a54], massMul: 0.9 });
def('van', 'vehicle', (m) => { carBody(m, 5.4, 2.0, 2.2, 0.38); m.box(2.8, 0.9, 1.95, -1, 1.7, 0, WHITE); }, { yawOff: -Math.PI / 2, ai: 'car', speed: 9, name: 'Van', tint: [0xe2e2de, 0xd8dadb, 0xe4dfcf, 0x74787c], massMul: 0.9 });
def('bus', 'vehicle', (m) => { m.box(11.5, 2.9, 2.55, 0, 1.85, 0, 0xe6b422); m.box(11.6, 0.9, 2.56, 0, 2.3, 0, GLASS); m.box(11.6, 0.2, 2.6, 0, 3.2, 0, 0xcfd2d6); for (const x of [-3.6, 3.4]) for (const z of [-1.2, 1.2]) m.cyl(0.55, 0.55, 0.3, x, 0.55, z, TIRE, 8, { rx: Math.PI / 2 }); }, { yawOff: -Math.PI / 2, ai: 'car', speed: 8, name: 'Bus', tint: [0xc8962a, 0x2f5a86, 0xa83a2e, 0x2f6b4a], massMul: 0.6 });
def('truck', 'vehicle', (m) => { m.box(2.2, 2.6, 2.5, 3.3, 1.7, 0, WHITE); m.box(0.2, 1.1, 2.3, 4.45, 2.3, 0, GLASS); m.box(6.8, 3.0, 2.6, -1.7, 2.1, 0, 0xcfd3d8); m.box(9.2, 0.35, 2.4, 0, 0.5, 0, 0x2a2a2e); for (const x of [-3.8, -2.4, 3.2]) for (const z of [-1.2, 1.2]) m.cyl(0.5, 0.5, 0.35, x, 0.5, z, TIRE, 8, { rx: Math.PI / 2 }); }, { yawOff: -Math.PI / 2, ai: 'car', speed: 8, name: 'Truck', tint: [0x9c2a22, 0x2c4c7c, 0xdadad6, 0x2c5a3c], massMul: 0.6 });
def('bike', 'vehicle', (m) => { m.cyl(0.32, 0.32, 0.12, 0, 0.32, 0.55, TIRE, 8, { rz: Math.PI / 2 }); m.cyl(0.32, 0.32, 0.12, 0, 0.32, -0.55, TIRE, 8, { rz: Math.PI / 2 }); m.box(0.2, 0.3, 1.0, 0, 0.7, 0, 0xd23a32); m.box(0.4, 0.06, 0.1, 0, 1.0, 0.45, 0x222222); m.box(0.18, 0.1, 0.4, 0, 0.92, -0.2, 0x222222); }, { ai: 'car', speed: 14, name: 'Motorbike', size: 1.9, tint: [0x9a2620, 0x2a4668, 0x1b1b1e] });
def('dinghy', 'vehicle', (m) => { m.box(1.6, 0.5, 4.2, 0, 0.3, 0, 0xe8e8e8); m.cone(0.8, 1.2, 0, 0.3, 2.6, 0xe8e8e8, 4, { rx: Math.PI / 2, sz: 0.5 }); m.box(1.3, 0.1, 0.6, 0, 0.55, 0.3, 0x8a5a2a); m.box(0.5, 0.5, 0.4, 0, 0.5, -1.9, 0x333333); }, { ai: 'boat', speed: 4, name: 'Boat', draft: 0.2 });
def('sailboat', 'vehicle', (m) => { m.box(2.2, 0.9, 7.4, 0, 0.5, 0, 0xf4f4f4); m.cone(1.1, 2.2, 0, 0.5, 4.4, 0xf4f4f4, 4, { rx: Math.PI / 2, sz: 0.4 }); m.cyl(0.07, 0.07, 9, 0, 5, 0, 0xb0b4b8, 5); m.box(0.05, 6.8, 3.4, 0, 5.1, -1.1, 0xfafafa); m.box(0.05, 5, 2.2, 0, 4.6, 2.2, 0xe2574c); }, { ai: 'boat', speed: 3.2, name: 'Sailboat', draft: 0.4, massMul: 0.5 });
def('fishboat', 'vehicle', (m) => { m.box(4, 2, 12.5, 0, 1.3, 0, 0x2f5f8a); m.cone(2, 3, 0, 1.3, 7.6, 0x2f5f8a, 4, { rx: Math.PI / 2, sz: 0.5 }); m.box(3.4, 0.4, 11, 0, 2.4, -0.3, 0xe8e2d0); m.box(3, 2.4, 3.2, 0, 3.7, -2.5, 0xf2f2f0); m.box(3.1, 0.7, 2.6, 0, 4.0, -2.5, GLASS); m.cyl(0.1, 0.1, 6, 0, 6, 1, 0x555555, 5); m.box(0.2, 0.2, 5, 0, 7.5, 3, 0x555555, { rx: 0.5 }); }, { ai: 'boat', speed: 3.6, name: 'Fishing boat', draft: 0.8, massMul: 0.5 });
const containerColors = [0x8a3a2c, 0x2c4c6a, 0xa8782c, 0x3c6450, 0x9c9c94, 0x5a4460, 0xa0542c];
def('cargoship', 'vehicle', (m) => {
  m.box(28, 9, 150, 0, 4.5, 0, 0x30343a); m.cone(14, 20, 0, 4.5, 85, 0x30343a, 4, { rx: Math.PI / 2, sz: 0.33 }); m.box(28.4, 3, 150, 0, 9.5, 0, 0xb83a32);
  for (let z = -62; z < 58; z += 12.4) for (let k = 0; k < 3; k++) for (let h = 0; h < 3 - (k === 1 ? 0 : 1) + (z > 20 ? -1 : 0); h++) m.box(8.6, 2.5, 12, (k - 1) * 8.9, 12.5 + h * 2.6, z, containerColors[(Math.abs(z * 7 | 0) + k * 3 + h * 5) % containerColors.length]);
  m.box(20, 14, 14, 0, 18, -64, 0xf0f0ee); m.box(20.4, 3, 14.4, 0, 21, -64, GLASS); m.cyl(2.2, 2.2, 8, 0, 29, -68, 0x303030, 8);
}, { ai: 'boat', speed: 3.4, name: 'Cargo ship', draft: 3, massMul: 0.06 });
def('tanker', 'vehicle', (m) => { m.box(30, 10, 190, 0, 5, 0, 0x2c3a50); m.cone(15, 22, 0, 5, 106, 0x2c3a50, 4, { rx: Math.PI / 2, sz: 0.33 }); m.box(30.2, 2.5, 190, 0, 10.5, 0, 0xa83a32); for (let z = -70; z < 80; z += 20) m.cyl(8, 8, 3, 0, 12.5, z, 0x777f88, 10); m.box(22, 20, 16, 0, 20, -80, 0xececea); m.box(22.4, 3, 16.4, 0, 24, -80, GLASS); }, { ai: 'boat', speed: 2.6, name: 'Tanker', draft: 3.5, massMul: 0.04 });

// ---------- NATURE ----------
const treeTints = [0xffffff, 0xf4e8c4, 0xd4dcc4, 0xe6d8b0, 0xc8d2c0, 0xfff0d4];
def('bush', 'nature', (m) => { m.sph(0.7, 0, 0.55, 0, 0x3f7a35, { sy: 0.8 }, 6); m.sph(0.5, 0.45, 0.4, 0.2, 0x4a8a3c, {}, 5); m.sph(0.45, -0.4, 0.4, -0.2, 0x377030, {}, 5); }, { name: 'Bush', tint: treeTints, massMul: 0.25 });
def('tree', 'nature', (m) => { m.cyl(0.25, 0.4, 3.2, 0, 1.6, 0, 0x6b4a2c, 6); m.sph(2.4, 0, 5, 0, 0x3f8a3a, { sy: 0.85 }, 7); m.sph(1.7, 1.4, 4.1, 0.6, 0x4a9a42, {}, 6); m.sph(1.6, -1.3, 4.4, -0.7, 0x377a32, {}, 6); }, { name: 'Tree', colR: 0.48, tint: treeTints, size: 6.2, massMul: 0.28 });
def('treeS', 'nature', (m) => { m.cyl(0.12, 0.2, 1.8, 0, 0.9, 0, 0x6b4a2c, 5); m.sph(1.3, 0, 2.8, 0, 0x5aa040, { sy: 0.9 }, 6); m.sph(0.9, 0.7, 2.3, 0.3, 0x70b050, {}, 5); }, { name: 'Tree', colR: 0.24, tint: treeTints, size: 3.4, massMul: 0.28 });
def('pine', 'nature', (m) => { m.cyl(0.2, 0.35, 2, 0, 1, 0, 0x5a3e28, 5); for (let i = 0; i < 4; i++) m.cone(2.3 - i * 0.5, 3.2, 0, 3 + i * 1.9, 0, i % 2 ? 0x2f6a3a : 0x275c32, 7); }, { name: 'Pine', colR: 0.42, tint: treeTints, size: 7.5, massMul: 0.25 });
def('palm', 'nature', (m) => { for (let i = 0; i < 5; i++) m.cyl(0.18 - i * 0.01, 0.22 - i * 0.01, 1.7, i * 0.12, 0.85 + i * 1.6, 0, 0x9a7a4e, 5, { rz: -0.07 }); for (let i = 0; i < 7; i++) { const a = i / 7 * Math.PI * 2; m.box(0.5, 0.06, 3.2, Math.sin(a) * 1.4 + 0.5, 8.3, Math.cos(a) * 1.4, 0x4a9a3a, { ry: a, rx: -0.4 }); } m.sph(0.3, 0.5, 8.2, 0, 0x6a4a2a, {}, 4); }, { name: 'Palm', colR: 0.3, tint: treeTints, size: 6.8, massMul: 0.25 });
def('rock', 'nature', (m) => { m.ico(1.3, 0, 0.9, 0, 0x7d7d78, { sy: 0.8, sx: 1.2 }); m.ico(0.8, 1.1, 0.5, 0.4, 0x6c6c68); }, { name: 'Boulder', massMul: 0.6, solid: true, tint: [0xffffff, 0xdddddd, 0xeeeeee] });
def('bigrock', 'nature', (m) => { m.ico(4, 0, 2.6, 0, 0x76766f, { sy: 0.85, sx: 1.2 }); m.ico(2.4, 3.2, 1.6, 1.4, 0x68686a); m.ico(1.8, -3, 1.2, -1.2, 0x7e7e76); }, { name: 'Rock', massMul: 0.6, solid: true });

// ---------- ENERGY ----------
def('lamp', 'energy', (m) => { m.cyl(0.07, 0.11, 7, 0, 3.5, 0, 0x4a4e55, 6); m.box(0.12, 0.12, 1.3, 0, 6.95, 0.6, 0x4a4e55); m.box(0.4, 0.14, 0.7, 0, 6.85, 1.2, 0xfff0c0); }, { name: 'Street lamp', colR: 0.22, size: 4, massMul: 0.5, glowAt: [0, 6.8, 1.2] });
def('trafficlight', 'energy', (m) => { m.cyl(0.08, 0.1, 5, 0, 2.5, 0, 0x3a3e45, 6); m.box(0.12, 0.12, 1.1, 0, 5.05, 0.5, 0x3a3e45); m.box(0.16, 0.16, 0.16, 0, 5.12, 0, 0x2a2d33); }, { name: 'Traffic light', colR: 0.2, size: 3, massMul: 0.5 });   // ---- CARS ---- signal heads are drawn by trafficViz.js
def('powerpole', 'energy', (m) => { m.cyl(0.14, 0.2, 11, 0, 5.5, 0, 0x6a5238, 6); m.box(3, 0.16, 0.16, 0, 10.2, 0, 0x5a4430); m.box(2.2, 0.14, 0.14, 0, 9.2, 0, 0x5a4430); for (const x of [-1.3, 0, 1.3]) m.cyl(0.07, 0.07, 0.3, x, 10.45, 0, 0xcfd2d4, 4); m.cyl(0.3, 0.3, 0.9, 0.6, 8.2, 0.3, 0x7a808a, 6); }, { name: 'Power pole', colR: 0.24, size: 6, massMul: 0.5 });
def('transformer', 'energy', (m) => { m.box(1.5, 1.6, 1.2, 0, 0.8, 0, 0x6e7a6a); m.box(1.2, 0.25, 0.9, 0, 1.7, 0, 0x555d54); for (const x of [-.4, 0, .4]) m.cyl(0.06, 0.06, 0.4, x, 2, 0, 0xcfd2d4, 4); }, { name: 'Transformer', size: 1.9, massMul: 0.9 });
def('generator', 'energy', (m) => { m.box(2.6, 1.7, 1.4, 0, 0.85, 0, 0xd09a2a); m.box(2.2, 0.3, 1.2, 0, 1.85, 0, 0x555555); m.cyl(0.12, 0.12, 0.8, 0.9, 2.3, 0, 0x444444, 5); }, { name: 'Generator', massMul: 1.1 });
def('pump', 'energy', (m) => { m.box(0.7, 1.6, 0.5, 0, 0.8, 0, 0xd23a32); m.box(0.5, 0.45, 0.06, 0, 1.3, 0.28, 0x223344); m.box(1.0, 0.1, 0.9, 0, 0.05, 0, 0x888888); }, { name: 'Fuel pump', size: 1.7, massMul: 1.1 });
def('fueltank', 'energy', (m) => { m.cyl(5, 5, 9, 0, 4.5, 0, 0xe8e6de, 14); m.cyl(5.1, 5.1, 0.5, 0, 9.1, 0, 0xb9b7ae, 14); m.cyl(0.2, 0.2, 9, 5.2, 4.5, 0, 0x777777, 5); m.box(2, 0.3, 0.3, 0, 9.5, 0, 0x777777); }, { name: 'Fuel tank', size: 10, massMul: 0.5, solid: true });
def('watertower', 'energy', (m) => { for (const [x, z] of [[-2.5, -2.5], [2.5, -2.5], [-2.5, 2.5], [2.5, 2.5]]) m.box(0.35, 13, 0.35, x, 6.5, z, 0x777d85); m.cyl(5, 5, 6, 0, 16, 0, 0xcfd6dc, 12); m.cone(5.3, 2.6, 0, 20.3, 0, 0xa9b3bb, 12); m.box(5.6, 0.3, 5.6, 0, 9, 0, 0x777d85); }, { name: 'Water tower', size: 14, massMul: 0.25, solid: true });
def('radiotower', 'energy', (m) => { for (const [x, z] of [[-1.6, -1.6], [1.6, -1.6], [-1.6, 1.6], [1.6, 1.6]]) m.cyl(0.1, 0.35, 48, x * 0.45, 24, z * 0.45, 0xc9473a, 4, { rz: x * 0.025, rx: -z * 0.025 }); for (let h = 4; h < 46; h += 6) m.box(2.2 - h * 0.035, 0.12, 2.2 - h * 0.035, 0, h, 0, 0xd8d8d8); m.cyl(0.08, 0.08, 7, 0, 50, 0, 0xcccccc, 4); m.sph(0.3, 0, 54, 0, 0xff3030, {}, 4); }, { name: 'Radio tower', colR: 1.15, size: 30, massMul: 0.08 });
def('windturbine', 'energy', (m) => { m.cyl(1.2, 2, 62, 0, 31, 0, 0xeeeeee, 8); m.box(2.6, 2.8, 6.5, 0, 63, 0.5, 0xe6e6e6); for (let i = 0; i < 3; i++) m.box(1.3, 30, 0.3, 0, 63, 4, 0xf5f5f5, { rz: i * 2.094, rx: 0 }); m.sph(1.1, 0, 63, 4, 0xdddddd, {}, 6); }, { name: 'Wind turbine', colR: 2.1, size: 50, massMul: 0.05, solid: true, offshore: true });
def('solar', 'energy', (m) => { m.box(2.4, 0.1, 1.6, 0, 0.6, 0, 0x203a6a, { rx: 0.5 }); m.box(0.1, 0.5, 0.1, 0, 0.25, 0, 0x888888); }, { name: 'Solar panel', size: 2.5 });
def('antenna', 'energy', (m) => { m.cyl(0.08, 0.2, 7, 0, 3.5, 0, 0xcccccc, 5); m.box(1.6, 0.06, 0.06, 0, 5.5, 0, 0xcccccc); m.box(1.2, 0.06, 0.06, 0, 6.2, 0, 0xcccccc); m.sph(0.15, 0, 7.1, 0, 0xff2020, {}, 4); }, { name: 'Antenna', colR: 0.24, size: 4.5, massMul: 0.5 });

// ---------- MILITARY ----------
def('tank', 'military', (m) => {
  const olive = 0x5a6a3f, dark = 0x3e4a2c;
  m.box(3.2, 1.1, 6.8, 0, 1.0, 0, olive); for (const s of [-1, 1]) { m.box(0.8, 1.0, 7.4, s * 1.75, 0.6, 0, 0x2a2b2c); for (let i = 0; i < 6; i++) m.cyl(0.4, 0.4, 0.2, s * 1.75, 0.5, -3 + i * 1.2, 0x44474a, 8, { rz: Math.PI / 2 }); }
  m.box(2.5, 0.9, 3.0, 0, 2.0, -0.3, dark); m.cyl(0.18, 0.18, 4.2, 0, 2.1, 3.2, 0x3a3f33, 6, { rx: Math.PI / 2 }); m.box(0.5, 0.4, 0.6, 0.7, 2.7, -0.8, olive);
}, { ai: 'tank', speed: 6, name: 'Tank', massMul: 0.8, solid: true });
def('jeep', 'military', (m) => { carBody(m, 4.4, 2, 1.7, 0.4); m.box(4.2, 0.1, 1.9, 0, 1.3, 0, 0x4a5a35); m.box(0.2, 0.9, 1.9, -0.5, 1.55, 0, 0x2a3a22); }, { yawOff: -Math.PI / 2, ai: 'car', speed: 14, name: 'Jeep', tint: [0x6a7a50, 0x5a6a3f], massMul: 0.8 });
def('heli', 'military', (m) => { m.sph(1.4, 0, 2, 0, 0x4a5a35, { sz: 1.9, sy: 0.9 }, 8); m.sph(1.0, 0, 2.2, 1.9, GLASS, { sz: 1.2 }, 6); m.box(0.5, 0.5, 6.5, 0, 2.3, -4.5, 0x4a5a35); m.box(0.1, 1.2, 0.8, 0, 3, -7.5, 0x4a5a35); m.cyl(0.3, 0.3, 0.8, 0, 3.4, 0, 0x333333, 5); /* SIEGE: the rotor turns: js/siege.js draws it */ m.box(0.12, 0.12, 3.2, -0.9, 0.8, 0.5, 0x333333); m.box(0.12, 0.12, 3.2, 0.9, 0.8, 0.5, 0x333333); }, { ai: 'heli', speed: 22, name: 'Helicopter', size: 11, massMul: 0.7, build0: (m) => m.box(12, 3.09, 13.9, 0, 2.285, -0.95, 0x555555) /* the box it had with its rotor: bite reach and mass stay */ });
def('jet', 'military', (m) => { m.sph(1, 0, 0, 0, 0x8a9098, { sz: 6, sy: 0.7 }, 8); m.box(10, 0.15, 3, 0, 0, -1.2, 0x7a8088, { sy: 1 }); m.box(0.2, 2, 1.8, 0, 1.1, -4.5, 0x7a8088); m.box(4, 0.12, 1.4, 0, 0.1, -5.2, 0x7a8088); m.sph(0.6, 0, 0.5, 1.8, 0x203040, { sz: 1.6 }, 6); }, { ai: 'jet', speed: 80, name: 'Jet', size: 14, massMul: 0.6 });
def('sam', 'military', (m) => { m.box(3, 1.2, 7, 0, 1.0, 0, 0x4a5a35); for (const x of [-0.7, 0.7]) m.cyl(0.35, 0.35, 6, x, 2.6, 0.5, 0xd8d8d0, 6, { rx: 1.0 }); for (const z of [-2.5, 0, 2.5]) for (const s of [-1, 1]) m.cyl(0.5, 0.5, 0.3, s * 1.6, 0.5, z, TIRE, 8, { rz: Math.PI / 2 }); }, { name: 'Missile launcher', massMul: 0.8, solid: true });

// ---------- STREET / PROPS ----------
def('bench', 'structure', (m) => { m.box(1.8, 0.1, 0.5, 0, 0.5, 0, 0x8a5a30); m.box(1.8, 0.45, 0.08, 0, 0.8, -0.22, 0x8a5a30); m.box(0.1, 0.5, 0.45, -0.8, 0.25, 0, 0x333333); m.box(0.1, 0.5, 0.45, 0.8, 0.25, 0, 0x333333); }, { name: 'Bench', size: 1.7 });
def('bin', 'structure', (m) => { m.cyl(0.35, 0.3, 0.95, 0, 0.48, 0, 0x3a6a4a, 8); m.cyl(0.38, 0.38, 0.06, 0, 1, 0, 0x2a2a2a, 8); }, { name: 'Bin', size: 0.9 });
def('hydrant', 'structure', (m) => { m.cyl(0.16, 0.2, 0.7, 0, 0.35, 0, 0xd23a2a, 6); m.sph(0.17, 0, 0.78, 0, 0xd23a2a, {}, 6); m.box(0.5, 0.12, 0.12, 0, 0.5, 0, 0xd23a2a); }, { name: 'Hydrant', size: 0.8 });
def('mailbox', 'structure', (m) => { m.box(0.5, 0.9, 0.45, 0, 0.9, 0, 0x2a5aaa); m.box(0.12, 0.5, 0.12, 0, 0.25, 0, 0x333333); }, { name: 'Mailbox', size: 1.2 });
def('cone', 'structure', (m) => { m.cone(0.2, 0.7, 0, 0.35, 0, 0xff6a1a, 6); m.box(0.5, 0.05, 0.5, 0, 0.03, 0, 0x333333); }, { name: 'Cone', size: 0.7 });
def('busstop', 'structure', (m) => { m.box(3.6, 0.15, 1.6, 0, 2.6, 0, 0x555a60); m.box(0.12, 2.6, 0.12, -1.7, 1.3, 0.6, 0x555a60); m.box(0.12, 2.6, 0.12, 1.7, 1.3, 0.6, 0x555a60); m.box(3.4, 1.8, 0.05, 0, 1.5, -0.7, 0x8fb4c8); m.box(2, 0.1, 0.5, 0, 0.55, -0.4, 0x6a4a2a); }, { name: 'Bus stop', colR: 1.0, size: 3.4, massMul: 0.5 });
def('kiosk', 'structure', (m) => { m.box(3, 2.4, 2.4, 0, 1.2, 0, 0xe8e0d0); m.box(3.4, 0.2, 2.8, 0, 2.5, 0, 0xc84a3a); m.box(2.4, 0.9, 0.05, 0, 1.4, 1.22, GLASS); }, { name: 'Kiosk', size: 3 });
def('billboard', 'structure', (m) => { m.cyl(0.4, 0.5, 8, 0, 4, 0, 0x666a70, 6); m.box(12, 5, 0.5, 0, 10, 0, 0xf0f0f0); m.box(11, 4, 0.55, 0, 10, 0, 0xe0503a); m.box(5, 2.2, 0.6, -2, 10, 0, 0xffe070); }, { name: 'Billboard', colR: 0.65, size: 11, massMul: 0.3, solid: true });
def('umbrella', 'structure', (m) => { m.cyl(0.04, 0.04, 2.4, 0, 1.2, 0, 0xdddddd, 4); m.cone(1.4, 0.55, 0, 2.5, 0, 0xe85a4a, 8); }, { name: 'Umbrella', colR: 0.15, size: 2.6, tint: [0xffffff, 0xffe0a0, 0xa0d0ff] });
def('lounger', 'structure', (m) => { m.box(0.7, 0.1, 1.2, 0, 0.35, -0.3, 0xf0f0f0); m.box(0.7, 0.1, 0.9, 0, 0.7, 0.5, 0xf0f0f0, { rx: -0.8 }); m.box(0.1, 0.35, 0.1, -0.3, 0.17, -0.6, 0x888888); m.box(0.1, 0.35, 0.1, 0.3, 0.17, -0.6, 0x888888); }, { name: 'Lounger', size: 2, tint: [0xffffff, 0xffc0a0, 0xa0d8ff] });
def('surfboard', 'structure', (m) => { m.sph(0.3, 0, 0.9, 0, 0xffd34a, { sx: 0.4, sy: 3.8, sz: 0.1 }, 6); m.box(0.5, 0.06, 0.4, 0, 0.1, 0, 0xcfa95a); }, { name: 'Surfboard', size: 2.2, tint: [0xffffff, 0xaaddff, 0xffaaaa], massMul: 0.5 });
containerColors.slice(0, 5).forEach((c, i) => def('container' + i, 'structure', (m) => { m.box(2.5, 2.6, 12, 0, 1.3, 0, c); for (let k = 0; k < 8; k++) m.box(0.06, 2.4, 0.15, 1.27, 1.3, -5 + k * 1.4, c, { shade: 0.8 }); }, { name: 'Container', size: 9, massMul: 0.45, group: 'container' }));
def('crate', 'structure', (m) => { m.box(1.2, 1.2, 1.2, 0, 0.6, 0, 0xb08a52); m.box(1.25, 0.1, 1.25, 0, 0.6, 0, 0x7a5a30); m.box(0.1, 1.25, 1.25, 0, 0.6, 0, 0x7a5a30); }, { name: 'Crate' });
def('barrel', 'structure', (m) => { m.cyl(0.4, 0.4, 0.95, 0, 0.48, 0, 0x2a5a9a, 8); m.cyl(0.42, 0.42, 0.06, 0, 0.3, 0, 0x1a3a6a, 8); m.cyl(0.42, 0.42, 0.06, 0, 0.7, 0, 0x1a3a6a, 8); }, { name: 'Barrel', tint: [0xffffff, 0xffb080, 0x90ffb0] });
def('dumpster', 'structure', (m) => { m.box(2.4, 1.3, 1.5, 0, 0.8, 0, 0x2f6a4a); m.box(2.5, 0.12, 1.6, 0, 1.5, 0, 0x1a1a1a); }, { name: 'Dumpster' });
def('fountain', 'structure', (m) => { m.cyl(3.6, 3.8, 0.9, 0, 0.45, 0, 0xcfcac0, 14); m.cyl(3, 3, 0.2, 0, 0.9, 0, 0x4a90b8, 14); m.cyl(0.5, 0.7, 2.6, 0, 1.5, 0, 0xcfcac0, 8); m.cyl(1.6, 1.4, 0.4, 0, 2.6, 0, 0xcfcac0, 10); m.sph(0.8, 0, 3.2, 0, 0xcfe8f5, { sy: 1.4 }, 6); }, { name: 'Fountain', size: 7, massMul: 0.5, solid: true });
def('statue', 'structure', (m) => { m.box(3, 2, 3, 0, 1, 0, 0x9a9890); m.box(1.4, 3.4, 1.0, 0, 3.7, 0, 0x6a8a7a); m.sph(0.6, 0, 5.8, 0, 0x6a8a7a, {}, 6); m.box(0.5, 2.4, 0.5, 1.1, 4.8, 0, 0x6a8a7a, { rz: -0.9 }); }, { name: 'Statue', size: 6, massMul: 0.6, solid: true });
def('crane', 'structure', (m) => { for (const [x, z] of [[-1.5, -1.5], [1.5, -1.5], [-1.5, 1.5], [1.5, 1.5]]) m.box(0.4, 30, 0.4, x, 15, z, 0xe8a82a); m.box(3.4, 3, 3.4, 0, 31, 0, 0xe8a82a); m.box(1.4, 1.4, 38, 0, 33, 11, 0xe8a82a); m.box(3, 3, 6, 0, 33, -10, 0x555555); m.box(0.2, 12, 0.2, 0, 27, 24, 0x444444); m.box(2.2, 1.2, 2, 0, 20.5, 24, 0xd24a2a); }, { name: 'Port crane', colR: 2.2, size: 28, massMul: 0.12, solid: true });
def('acunit', 'structure', (m) => { m.box(2, 1.3, 1.6, 0, 0.65, 0, 0xbfc3c8); m.cyl(0.6, 0.6, 0.1, 0, 1.35, 0, 0x555555, 8); }, { name: 'AC unit', size: 2 });
def('watertank', 'structure', (m) => { for (const [x, z] of [[-1, -1], [1, -1], [-1, 1], [1, 1]]) m.box(0.2, 1.4, 0.2, x, 0.7, z, 0x777777); m.cyl(1.7, 1.7, 3, 0, 2.9, 0, 0x8a5a3a, 10); m.cone(1.8, 0.8, 0, 4.8, 0, 0x6a4a2a, 10); }, { name: 'Water tank', colR: 1.55, size: 4.5, massMul: 0.6 });
/* ---- BREAK ---- a heap of broken concrete: knocked-about blocks, a tilted slab, bent bars (same outline as the three boxes it replaces) */
function brokenHeap(m) {
  const h = (a, b) => { const q = Math.sin(a * 127.1 + b * 311.7) * 43758.5453; return q - Math.floor(q); };
  const lump = (id, w, ht, d, cx, cy, cz, ry, rz, col) => {
    const P = [], cr = Math.cos(ry), sr = Math.sin(ry), cz_ = Math.cos(rz), sz_ = Math.sin(rz);
    for (let i = 0; i < 8; i++) { let x = ((i & 1) ? 1 : -1) * w / 2 * (0.7 + 0.45 * h(id, i)), y = ((i & 2) ? 1 : -1) * ht / 2 * (0.72 + 0.42 * h(id + 3, i)), z = ((i & 4) ? 1 : -1) * d / 2 * (0.7 + 0.45 * h(id + 7, i)); const x1 = x * cz_ - y * sz_, y1 = x * sz_ + y * cz_; P.push([cx + x1 * cr + z * sr, Math.max(0, cy + y1), cz - x1 * sr + z * cr]); }
    const F = [[0, 4, 6, 2], [1, 3, 7, 5], [0, 1, 5, 4], [2, 6, 7, 3], [0, 2, 3, 1], [4, 5, 7, 6]];
    F.forEach((f, k) => { const s = 0.74 + 0.3 * h(id, k + 20), a = P[f[0]], b = P[f[1]], c = P[f[2]], e = P[f[3]]; if (k === 2) return; const u = 0.16 * (h(id, k + 40) - 0.2) * Math.min(w, d), M = [0, 1, 2].map((q) => (a[q] + b[q] + c[q] + e[q]) / 4); const n = [M[0] - cx, M[1] - cy, M[2] - cz], l = Math.hypot(...n) || 1; for (let q = 0; q < 3; q++) M[q] += n[q] / l * u; [[a, b], [b, c], [c, e], [e, a]].forEach(([p, q], j) => { const nx = (q[1] - p[1]) * (M[2] - p[2]) - (q[2] - p[2]) * (M[1] - p[1]), ny = (q[2] - p[2]) * (M[0] - p[0]) - (q[0] - p[0]) * (M[2] - p[2]), nz = (q[0] - p[0]) * (M[1] - p[1]) - (q[1] - p[1]) * (M[0] - p[0]), o = { shade: s * (0.9 + 0.16 * h(id + k, j)) }; if (nx * n[0] + ny * n[1] + nz * n[2] >= 0) m.tri(p, q, M, col, o); else m.tri(q, p, M, col, o); }); });
  };
  lump(1, 0.86, 0.6, 0.78, 0, 0.29, 0, 0.3, 0.06, 0xffffff); lump(2, 0.52, 0.46, 0.6, 0.26, 0.62, 0.1, 0.9, 0.35, 0xe0dcd4); lump(3, 0.46, 0.4, 0.42, -0.34, 0.19, -0.32, 0.5, 0, 0xcfcac0); lump(4, 0.78, 0.13, 0.5, -0.22, 0.5, 0.24, 2.2, -0.55, 0xd8d4cc); lump(5, 0.3, 0.26, 0.34, 0.42, 0.12, -0.36, 1.4, 0.2, 0xbdb6aa); lump(6, 0.24, 0.2, 0.22, -0.46, 0.1, 0.3, 0.2, 0, 0xc6a893);
  m.box(0.016, 0.5, 0.016, 0.1, 0.7, -0.2, 0x5a3a2a, { rz: 0.5, rx: 0.2 }); m.box(0.016, 0.34, 0.016, -0.12, 0.8, 0.12, 0x5a3a2a, { rz: -0.7 });
}
/* RUBBLE: one heap per material (js/rubble.js); size, radius and mass are the old heap's (build0), and so are the four random tints, which the wall's own colour then replaces (js/destroy.js) */
for (const [k, f] of Object.entries(HEAPS)) def(k, 'structure', LO ? (m) => brokenHeap(m) : f, { build0: (m) => brokenHeap(m), name: 'Rubble', size: 1, massMul: 0.5, dynScale: true, tint: [0x9a968c, 0x8a8680, 0xb0aa9c, 0x7c7872] });

// ---------- FURNITURE (interiors) ----------
def('bed', 'structure', (m) => { m.box(1.5, 0.35, 2.1, 0, 0.3, 0, 0x6a4a30); m.box(1.4, 0.3, 1.95, 0, 0.6, 0, 0xe8e4dc); m.box(1.3, 0.28, 0.9, 0, 0.8, 0.5, 0x7a9acb); m.box(1.5, 0.9, 0.12, 0, 0.75, -1.04, 0x6a4a30); m.box(0.5, 0.15, 0.3, -0.35, 0.82, -0.8, 0xffffff); m.box(0.5, 0.15, 0.3, 0.35, 0.82, -0.8, 0xffffff); }, { name: 'Bed', size: 2.2, massMul: 0.6, tint: [0xffffff, 0xffe0e0, 0xe0e8ff] });
def('sofa', 'structure', (m) => { m.box(2.1, 0.45, 0.95, 0, 0.3, 0, 0x6a5a8a); m.box(2.1, 0.55, 0.25, 0, 0.75, -0.35, 0x6a5a8a); m.box(0.25, 0.65, 0.95, -0.95, 0.5, 0, 0x5a4a7a); m.box(0.25, 0.65, 0.95, 0.95, 0.5, 0, 0x5a4a7a); }, { name: 'Sofa', massMul: 0.6, tint: [0xffffff, 0xffc8b0, 0xb0d0ff, 0xc8e8b8] });
def('tv', 'structure', (m) => { m.box(1.3, 0.5, 0.45, 0, 0.25, 0, 0x6a4a30); m.box(1.1, 0.7, 0.08, 0, 0.85, 0, 0x111114); m.box(1.05, 0.62, 0.02, 0, 0.85, 0.05, 0x2a4a6a); }, { name: 'TV', size: 1.3 });
def('table', 'structure', (m) => { m.box(1.6, 0.08, 0.9, 0, 0.75, 0, 0x8a5a30); for (const [x, z] of [[-.7, -.35], [.7, -.35], [-.7, .35], [.7, .35]]) m.box(0.07, 0.72, 0.07, x, 0.36, z, 0x6a4a28); }, { name: 'Table', size: 1.6 });
def('chair', 'structure', (m) => { m.box(0.45, 0.06, 0.45, 0, 0.46, 0, 0x8a5a30); m.box(0.45, 0.5, 0.06, 0, 0.75, -0.2, 0x8a5a30); for (const [x, z] of [[-.2, -.2], [.2, -.2], [-.2, .2], [.2, .2]]) m.box(0.05, 0.44, 0.05, x, 0.22, z, 0x6a4a28); }, { name: 'Chair', size: 0.9 });
def('wardrobe', 'structure', (m) => { m.box(1.3, 2.0, 0.6, 0, 1.0, 0, 0xcdb594); m.box(0.03, 1.8, 0.02, 0, 1.0, 0.31, 0x6a5a40); }, { name: 'Wardrobe', size: 2.1 });
def('fridge', 'structure', (m) => { m.box(0.8, 1.8, 0.75, 0, 0.9, 0, 0xe8ecef); m.box(0.04, 0.5, 0.04, 0.3, 1.3, 0.4, 0x999999); m.box(0.8, 0.02, 0.76, 0, 1.25, 0, 0x888888); }, { name: 'Fridge', size: 1.8 });
def('counter', 'structure', (m) => { m.box(2.4, 0.9, 0.65, 0, 0.45, 0, 0xcfc8b8); m.box(2.45, 0.06, 0.7, 0, 0.93, 0, 0x4a4a4e); m.box(0.5, 0.02, 0.4, -0.6, 0.97, 0, 0x888e94); }, { name: 'Kitchen counter', size: 2.4 });
def('toilet', 'structure', (m) => { m.box(0.4, 0.4, 0.55, 0, 0.2, 0.05, 0xf4f4f4); m.box(0.4, 0.5, 0.18, 0, 0.6, -0.2, 0xf4f4f4); }, { name: 'Toilet', size: 0.8 });
def('bathtub', 'structure', (m) => { m.box(1.7, 0.55, 0.8, 0, 0.28, 0, 0xf6f6f6); m.box(1.5, 0.05, 0.6, 0, 0.55, 0, 0xb8d8e8); }, { name: 'Bathtub', size: 1.8 });
def('desk', 'structure', (m) => { m.box(1.7, 0.06, 0.8, 0, 0.74, 0, 0xb8a888); m.box(0.06, 0.72, 0.8, -0.8, 0.36, 0, 0x888070); m.box(0.06, 0.72, 0.8, 0.8, 0.36, 0, 0x888070); m.box(0.5, 0.35, 0.05, 0, 1.0, -0.15, 0x111114); m.box(0.5, 0.02, 0.2, 0, 0.78, 0.1, 0x222226); m.box(0.18, 0.04, 0.12, 0.4, 0.78, 0.2, 0xdddddd); }, { name: 'Desk', size: 1.7 });
def('ochair', 'structure', (m) => { m.box(0.5, 0.08, 0.5, 0, 0.5, 0, 0x222226); m.box(0.5, 0.5, 0.07, 0, 0.82, -0.22, 0x222226); m.cyl(0.04, 0.04, 0.4, 0, 0.26, 0, 0x555555, 4); m.cyl(0.28, 0.28, 0.04, 0, 0.04, 0, 0x333333, 5); }, { name: 'Office chair', size: 1.0 });
def('shelf', 'structure', (m) => { m.box(1.2, 2.0, 0.35, 0, 1.0, 0, 0x7a5a3a); for (let k = 0; k < 4; k++) m.box(1.1, 0.35, 0.3, 0, 0.35 + k * 0.5, 0.05, [0xc84a3a, 0x3a6aa8, 0xd8b840, 0x4a8a5a][k]); }, { name: 'Bookshelf', size: 2.0 });
def('plantpot', 'structure', (m) => { m.cyl(0.25, 0.2, 0.45, 0, 0.22, 0, 0x9a5a3a, 6); m.sph(0.45, 0, 0.9, 0, 0x3f8a3a, { sy: 1.2 }, 5); }, { name: 'Houseplant', size: 1.4 });
def('flamp', 'structure', (m) => { m.cyl(0.03, 0.03, 1.4, 0, 0.7, 0, 0x444444, 4); m.cyl(0.18, 0.3, 0.35, 0, 1.5, 0, 0xf0e0b0, 6); m.cyl(0.18, 0.18, 0.03, 0, 0.02, 0, 0x444444, 6); }, { name: 'Lamp', size: 1.6 });
def('piano', 'structure', (m) => { m.box(1.8, 1.1, 0.7, 0, 0.55, 0, 0x151518); m.box(1.7, 0.05, 0.35, 0, 0.95, 0.4, 0xf4f4f0); m.box(1.5, 0.5, 0.1, 0, 1.3, -0.3, 0x151518); }, { name: 'Piano', size: 1.9, massMul: 0.8 });
def('crateW', 'structure', (m) => { m.box(1.4, 1.4, 1.4, 0, 0.7, 0, 0xa88050); m.box(1.45, 0.1, 1.45, 0, 0.7, 0, 0x6a4a28); }, { name: 'Crate', size: 1.5 });
def('pallet', 'structure', (m) => { m.box(1.2, 0.15, 1.2, 0, 0.1, 0, 0x9a7a4a); m.box(1.0, 0.9, 1.0, 0, 0.65, 0, 0xcfb28a); m.box(1.05, 0.04, 1.05, 0, 0.9, 0, 0xffffff); }, { name: 'Pallet', size: 1.4 });
def('reception', 'structure', (m) => { m.box(3, 1.1, 0.9, 0, 0.55, 0, 0x6a5a48); m.box(3.1, 0.08, 1.0, 0, 1.12, 0, 0xd8d4cc); m.box(0.5, 0.35, 0.05, 0.6, 1.4, 0, 0x111114); }, { name: 'Reception desk', size: 3 });
def('cabinet', 'structure', (m) => { m.box(0.8, 1.4, 0.55, 0, 0.7, 0, 0x8a9096); for (let k = 0; k < 3; k++) m.box(0.7, 0.01, 0.02, 0, 0.3 + k * 0.4, 0.28, 0x444); }, { name: 'Cabinet', size: 1.5 });
def('shopshelf', 'structure', (m) => { m.box(2.2, 1.9, 0.6, 0, 0.95, 0, 0x8a9096); for (let k = 0; k < 4; k++) for (let j = 0; j < 4; j++) m.box(0.42, 0.3, 0.3, -0.8 + j * 0.53, 0.3 + k * 0.45, 0.1, [0xe0503a, 0x3a8ad0, 0xf0c030, 0x50b060][(j + k) % 4]); }, { name: 'Shelf', size: 2.3 });

// ---- CARS ---- emergency / service vehicle kinds (appended last: existing kind ids stay stable). Keys match VEH in traffic.js.
const wheels = (m, xs, z, r, w) => { for (const x of xs) for (const sz of [-1, 1]) m.cyl(r, r, w, x, r, sz * z, TIRE, 8, { rx: Math.PI / 2 }); };
def('taxi', 'vehicle', (m) => { carBody(m, 4.3, 1.8, 1.45, 0.33); m.box(0.5, 0.18, 0.3, -0.2, 1.62, 0, 0xfff2a8); m.box(2.6, 0.07, 1.806, -0.1, 0.72, 0, 0x15151a); }, { yawOff: -Math.PI / 2, ai: 'car', speed: 12, name: 'Taxi', tint: [0xdaa516, 0xd9a214, 0xd09a10], massMul: 0.9 });
def('police', 'vehicle', (m) => {
  const L = 4.5, W = 1.9, H = 1.5, wh = 0.34;
  m.box(L, H * 0.42, W, 0, wh + H * 0.2, 0, 0x15171b); m.box(L * 0.6, H * 0.22, W * 1.002, -L * 0.02, wh + H * 0.27, 0, 0xf2f4f6);
  m.box(L * 0.5, H * 0.4, W * 0.9, -L * 0.05, wh + H * 0.6, 0, 0xf2f4f6); m.box(L * 0.46, H * 0.3, W * 0.93, -L * 0.05, wh + H * 0.62, 0, GLASS); m.box(L * 1.001, H * 0.1, W * 1.001, 0, wh + H * 0.08, 0, 0x333338);
  wheels(m, [-L * 0.32, L * 0.32], W / 2 - 0.02, wh, W * 0.12);
  m.box(0.05, 0.12, 0.35, L / 2, wh + H * 0.24, 0.52, 0xfff2c4); m.box(0.05, 0.12, 0.35, L / 2, wh + H * 0.24, -0.52, 0xfff2c4); m.box(0.05, 0.1, 0.35, -L / 2, wh + H * 0.24, 0.52, 0xff2a2a); m.box(0.05, 0.1, 0.35, -L / 2, wh + H * 0.24, -0.52, 0xff2a2a);
  m.box(0.34, 0.1, 1.3, -L * 0.05, wh + H * 0.83, 0, 0x22252a); m.box(0.3, 0.09, 0.5, -L * 0.05, wh + H * 0.9, 0.38, 0xff3030); m.box(0.3, 0.09, 0.5, -L * 0.05, wh + H * 0.9, -0.38, 0x3a6aff);
}, { yawOff: -Math.PI / 2, ai: 'car', speed: 13, name: 'Police car', tint: [0xffffff], massMul: 0.9 });
def('ambulance', 'vehicle', (m) => {
  const L = 5.6, W = 2.1;
  m.box(3.7, 2.1, W, -0.95, 1.55, 0, 0xf2f4f6); m.box(1.8, 1.5, W * 0.98, 1.9, 1.2, 0, 0xf2f4f6); m.box(0.08, 0.7, W * 0.9, 2.79, 1.55, 0, GLASS); m.box(1.0, 0.5, W + 0.02, 1.8, 1.6, 0, GLASS);
  m.box(L * 0.99, 0.28, W * 1.004, 0, 1.05, 0, 0xd02a2a); m.box(0.9, 0.22, W + 0.03, -1.2, 1.95, 0, 0xd02a2a); m.box(0.22, 0.9, W + 0.03, -1.2, 1.95, 0, 0xd02a2a);
  m.box(L, 0.3, W, 0, 0.5, 0, 0x2a2a2e); wheels(m, [-1.75, 1.8], W / 2 - 0.04, 0.4, 0.26);
  m.box(0.34, 0.14, 1.2, 1.9, 2.07, 0, 0x22252a); m.box(0.3, 0.1, 0.45, 1.9, 2.17, 0.37, 0xff3030); m.box(0.3, 0.1, 0.45, 1.9, 2.17, -0.37, 0x3a6aff);
  m.box(0.05, 0.14, 0.4, L / 2, 0.85, 0.65, 0xfff2c4); m.box(0.05, 0.14, 0.4, L / 2, 0.85, -0.65, 0xfff2c4); m.box(0.05, 0.12, 0.4, -L / 2, 0.85, 0.75, 0xff2a2a); m.box(0.05, 0.12, 0.4, -L / 2, 0.85, -0.75, 0xff2a2a);
}, { yawOff: -Math.PI / 2, ai: 'car', speed: 13, name: 'Ambulance', tint: [0xffffff], massMul: 0.8 });
def('firetruck', 'vehicle', (m) => {
  const L = 8.6, W = 2.5, R = 0xc4261f;
  m.box(L, 1.5, W, 0, 1.2, 0, R); m.box(2.3, 1.55, W * 0.98, 3.1, 2.55, 0, R); m.box(0.08, 0.8, W * 0.88, 4.27, 2.7, 0, GLASS); m.box(0.9, 0.5, W + 0.02, 3.2, 2.8, 0, GLASS);
  m.box(5.2, 0.9, W * 0.96, -1.5, 2.4, 0, R); m.box(L + 0.02, 0.18, W + 0.02, 0, 1.52, 0, 0xf0f0f0); m.box(L, 0.3, W, 0, 0.45, 0, 0x2a2a2e);
  for (const z of [-0.35, 0.35]) m.box(5.8, 0.1, 0.1, -1.3, 3.0, z, 0xcfd3d8); for (let k = 0; k < 9; k++) m.box(0.08, 0.08, 0.7, -3.8 + k * 0.62, 3.0, 0, 0xcfd3d8);
  wheels(m, [-3.0, -1.5, 3.0], W / 2 - 0.05, 0.55, 0.32);
  m.box(0.3, 0.14, 1.4, 3.1, 3.4, 0, 0x22252a); m.box(0.26, 0.1, 0.5, 3.1, 3.5, 0.45, 0xff3030); m.box(0.26, 0.1, 0.5, 3.1, 3.5, -0.45, 0xffa020);
  m.box(0.05, 0.16, 0.45, L / 2, 0.95, 0.8, 0xfff2c4); m.box(0.05, 0.16, 0.45, L / 2, 0.95, -0.8, 0xfff2c4); m.box(0.05, 0.14, 0.45, -L / 2, 0.95, 0.9, 0xff2a2a); m.box(0.05, 0.14, 0.45, -L / 2, 0.95, -0.9, 0xff2a2a);
}, { yawOff: -Math.PI / 2, ai: 'car', speed: 11, name: 'Fire truck', tint: [0xffffff], massMul: 0.7 });
// ---- end CARS ----

// ---- SMALL START ---- the food chain of a 10 cm hatchling: a size ladder 0.03 .. 0.36 m (steps <= x1.6) from plankton to a beach ball, all modelled at real size
// (k.size comes from the bounding box, see buildKind). Swimmers / scuttlers move ~4-6 body lengths per second at s = 1 (a 5 cm shrimp is not a 1.8 m/s fish: the
// hero crawls at ~1.3 m/s at R = 0.1); city.js starterShore() places them, per-instance s scales size (mass s^3) and, in entities.js, speed. Bright accents on purpose.
const PI2 = Math.PI / 2, GOLD = 2.399963;
const fishS = (L, col, belly, fin, o = {}) => (m) => {   // forward +z; o: back (dark top), stripe (bright lateral line), tall (body height factor)
  const th = o.tall || 1;
  m.sph(L * 0.28, 0, 0, 0, col, { sx: 0.42, sy: 0.7 * th, sz: 1.5 }, 6); m.sph(L * 0.2, 0, -L * 0.04 * th, L * 0.03, belly, { sx: 0.34, sy: 0.45 * th, sz: 1.2 }, 5);
  if (o.back) m.sph(L * 0.2, 0, L * 0.05 * th, -L * 0.02, o.back, { sx: 0.3, sy: 0.4 * th, sz: 1.35 }, 5);
  if (o.stripe) for (const s of [-1, 1]) m.sph(L * 0.22, s * L * 0.112, L * 0.01, -L * 0.02, o.stripe, { sx: 0.06, sy: 0.1, sz: 1.25 }, 5);
  if (!o.noTail) m.cone(L * 0.2 * th, L * 0.3, 0, 0, -L * 0.47, fin, 4, { rx: PI2, sx: 0.25 }); m.cone(L * 0.1 * th, L * 0.2, 0, L * 0.17 * th, -L * 0.04, fin, 3, { sx: 0.2 });
  for (const s of [-1, 1]) { m.sph(L * 0.034, s * L * 0.1, L * 0.04 * th, L * 0.26, 0xffffff, {}, 4); m.sph(L * 0.02, s * L * 0.123, L * 0.04 * th, L * 0.272, 0x101418, {}, 4); }
};
const spike = (m, r0, len, w, cx, cy, cz, th, ph, col) => m.cone(w, len, cx + Math.sin(th) * Math.sin(ph) * (r0 + len / 2 - 0.003), cy + Math.cos(th) * (r0 + len / 2 - 0.003), cz + Math.sin(th) * Math.cos(ph) * (r0 + len / 2 - 0.003), col, 3, { rx: th, ry: ph });   // cone along direction (th from up, ph yaw)

def('cap', 'structure', (m) => { m.cyl(0.0165, 0.0145, 0.008, 0, 0.004, 0, 0xffffff, 10); m.cyl(0.0174, 0.0174, 0.0026, 0, 0.0014, 0, 0xdedede, 10); m.cyl(0.0112, 0.0112, 0.0012, 0, 0.0086, 0, 0xffffff, 10, { shade: 0.8 }); }, { name: 'Bottle cap', massMul: 0.6, tint: [0xe8302a, 0x2a86f0, 0xffc414, 0x28b84c, 0xf4f4f4, 0xf0509a, 0xff7a1a] });
def('krill', 'life', (m) => {
  [[0, 0, 0], [0.012, 0.004, 0.01], [-0.011, -0.003, 0.012], [0.006, 0.009, -0.012], [-0.008, 0.008, -0.009], [0.016, -0.004, -0.008], [-0.016, 0.002, -0.002]].forEach(([x, y, z], i) => {
    m.sph(0.005, x, y + 0.01, z, i % 2 ? 0xff5a5a : 0xff9a7a, { sx: 0.6, sy: 0.6, sz: 2.2, ry: i * 1.1 }, 4); m.sph(0.0019, x + Math.sin(i * 1.1) * 0.0105, y + 0.0115, z + Math.cos(i * 1.1) * 0.0105, 0x101010, {}, 3);
  });
}, { ai: 'fish', speed: 0.16, name: 'Krill swarm', yoff: 0.02, massMul: 0.7 });
def('hopper', 'life', (m) => {
  const T = 0xf2c474, L = 0xffe2a4;
  m.sph(0.0075, 0, 0.011, 0.0175, L, {}, 5); m.sph(0.011, 0, 0.0145, 0.005, T, { sy: 0.9, sz: 1.2 }, 5); m.sph(0.009, 0, 0.0135, -0.009, T, { sz: 1.1 }, 5); m.sph(0.006, 0, 0.0085, -0.0175, 0xe0a050, { sz: 1.3 }, 4);
  for (const s of [-1, 1]) { m.sph(0.0023, s * 0.0045, 0.0145, 0.0235, 0x101010, {}, 3); m.cyl(0.0009, 0.0009, 0.02, s * 0.004, 0.017, 0.032, 0xff8a2a, 3, { rx: 1.2, ry: s * 0.4 }); for (const z of [0.01, 0.0, -0.01]) m.box(0.0016, 0.012, 0.0016, s * 0.0105, 0.005, z, 0xff8a2a, { rz: s * 0.6 }); }
}, { ai: 'crab', speed: 0.25, name: 'Sand hopper', massMul: 0.8 });
def('periwinkle', 'nature', (m) => {
  m.sph(0.022, 0, 0.019, -0.004, 0x6a3aa8, { sy: 0.9 }, 7); m.sph(0.0225, 0, 0.0185, -0.004, 0xfff0ff, { sy: 0.13 }, 8); m.sph(0.0145, 0.007, 0.036, -0.012, 0x8a5ac8, {}, 6); m.cone(0.0095, 0.02, 0.011, 0.0495, -0.017, 0xb48af4, 6, { rx: -0.25, rz: -0.3 });
  m.sph(0.0125, 0, 0.0055, 0.019, 0xe8d2aa, { sx: 0.9, sy: 0.4, sz: 1.7 }, 5); for (const s of [-1, 1]) { m.cyl(0.0011, 0.0011, 0.011, s * 0.005, 0.0105, 0.031, 0xe8d2aa, 3, { rx: 0.4 }); m.sph(0.0018, s * 0.005, 0.016, 0.0335, 0x101010, {}, 3); }
}, { name: 'Periwinkle', massMul: 0.7, tint: [0xffffff, 0xffd2a0, 0xc8e0ff] });
def('shrimp', 'life', (m) => {
  const O = 0xff7a2e, B = 0xffb884, R = 0xff3e1a;
  m.sph(0.0155, 0, 0.0145, 0.02, O, { sx: 0.8, sy: 0.9, sz: 1.35 }, 5); m.sph(0.0128, 0, 0.0175, 0.0, O, { sx: 0.85 }, 5); m.sph(0.0112, 0, 0.0165, -0.0135, 0xff6a24, { sx: 0.85 }, 5); m.sph(0.0095, 0, 0.0115, -0.0255, O, { sx: 0.8, sz: 1.2 }, 5);
  m.box(0.012, 0.003, 0.034, 0, 0.0075, 0.004, B); m.box(0.004, 0.0025, 0.016, 0, 0.005, -0.04, R, { rx: -0.3 }); for (const s of [-1, 1]) m.box(0.004, 0.0025, 0.015, s * 0.0055, 0.005, -0.0385, R, { rx: -0.3, ry: s * 0.45 });
  m.cone(0.0035, 0.014, 0, 0.0215, 0.0425, 0xffe0c0, 4, { rx: PI2 });
  for (const s of [-1, 1]) { m.sph(0.0042, s * 0.0085, 0.0215, 0.0335, 0x101010, {}, 3); m.cyl(0.0011, 0.0011, 0.034, s * 0.011, 0.024, 0.052, 0xffd0c0, 3, { rx: 1.3, ry: s * 0.3 }); }
}, { ai: 'fish', speed: 0.3, name: 'Shrimp', yoff: 0.02, massMul: 0.8, size: 0.07 });
def('cockle', 'nature', (m) => {
  m.sph(0.034, 0, 0.004, 0, 0xffbccb, { sy: 0.5, sz: 0.92 }, 8); m.sph(0.009, 0, 0.0135, -0.018, 0xff7a9c, {}, 5);
  for (let i = 0; i < 7; i++) { const a = (i - 3) * 0.38; m.box(0.0045, 0.003, 0.034, Math.sin(a) * 0.0175, 0.0145, Math.cos(a) * 0.0175 + 0.002, i % 2 ? 0xfff4f6 : 0xff8aa8, { rx: 0.5, ry: a }); }
}, { name: 'Cockle', massMul: 0.8, tint: [0xffffff, 0xffe6bc, 0xd0e0ff, 0xffd0d0] });
def('minnow', 'life', fishS(0.11, 0x8ec8f0, 0xf4fbff, 0xff8a2a, { back: 0x2a78c8, stripe: 0xffffff }), { ai: 'fish', speed: 0.5, name: 'Minnow', yoff: 0.03, massMul: 0.8 });
def('pebble', 'nature', (m) => { m.ico(0.04, 0, 0.022, 0, 0x9a9a96, { sy: 0.55, sx: 1.2 }); m.ico(0.026, 0.04, 0.015, 0.018, 0xe6e0d2, { sy: 0.6 }); m.ico(0.02, -0.035, 0.012, 0.02, 0x6a6a68, { sy: 0.6 }); }, { name: 'Pebble', massMul: 0.7, tint: [0xffffff, 0xd8c4a8, 0xb8c4d0, 0xf4e4dc] });
def('urchin', 'life', (m) => {
  m.sph(0.026, 0, 0.026, 0, 0x4a1a78, { sy: 0.85 }, 6);
  for (let i = 0; i < 20; i++) spike(m, 0.026, 0.034, 0.0024, 0, 0.026, 0, Math.acos(1 - (i + 0.5) / 20 * 1.45), i * GOLD, i % 2 ? 0x6a2aa8 : 0xff3aa0);
}, { name: 'Sea urchin', massMul: 0.4 });
def('hermit', 'life', (m) => {
  const O = 0xff6a2a, S = 0xfff0e0;
  m.sph(0.03, 0, 0.0205, 0.006, O, { sy: 0.5, sx: 1.1 }, 6); for (const s of [-1, 1]) { m.sph(0.0135, s * 0.029, 0.02, 0.043, 0xff8a3a, { sz: 1.3 }, 5); m.box(0.006, 0.006, 0.02, s * 0.0275, 0.02, 0.06, 0xff5a1a); m.cyl(0.0014, 0.0014, 0.016, s * 0.0105, 0.0395, 0.034, O, 3); m.sph(0.0045, s * 0.0105, 0.049, 0.034, 0x101010, {}, 3); for (const z of [0.012, 0.0, -0.012]) m.box(0.026, 0.004, 0.004, s * 0.04, 0.012, z, 0xe84a1a, { rz: -s * 0.5 }); }
  m.sph(0.034, 0, 0.042, -0.014, S, { sy: 0.9 }, 6); m.sph(0.0345, 0, 0.0385, -0.014, 0xff5a7a, { sy: 0.14 }, 8); m.sph(0.026, 0, 0.064, -0.026, 0xffe4f0, {}, 6); m.sph(0.0265, 0, 0.0625, -0.026, 0xff5a7a, { sy: 0.14 }, 8); m.sph(0.017, 0, 0.079, -0.035, S, {}, 5);
}, { ai: 'crab', speed: 0.3, name: 'Hermit crab', massMul: 0.5 });
def('seastar', 'life', (m) => {
  for (let i = 0; i < 5; i++) { const a = i * 1.2566; m.cone(0.019, 0.07, Math.sin(a) * 0.033, 0.0095, Math.cos(a) * 0.033, 0xff6a8a, 5, { rx: PI2, ry: a, sz: 0.5 }); for (const d of [0.02, 0.04]) m.sph(0.0045, Math.sin(a) * d, 0.0095 * (2 - (d + 0.002) / 0.07), Math.cos(a) * d, 0xffc83a, {}, 4); }
  m.sph(0.022, 0, 0.012, 0, 0xff8aa8, { sy: 0.65 }, 6); m.sph(0.006, 0.006, 0.0245, 0.004, 0xffe070, {}, 4);
}, { name: 'Sea star', massMul: 0.4 });
def('mussel', 'nature', (m) => {
  [[0, 0.015, 0, 0.3, 1], [0.025, 0.013, -0.03, 2.4, 0.85], [-0.026, 0.012, -0.026, -2.2, 0.8]].forEach(([x, y, z, ry, s], i) => {
    m.sph(0.03 * s, x, y, z, 0x2a3a8a, { sx: 0.55, sy: 0.55, sz: 1.25, ry, rx: -0.15 }, 6); m.sph(0.027 * s, x, y + 0.005, z, 0x6a82f0, { sx: 0.34, sy: 0.5, sz: 1.1, ry, rx: -0.15 }, 5);
    m.cone(0.0045, 0.006, x + Math.sin(ry) * 0.012, y + 0.016, z + Math.cos(ry) * 0.012, 0xf4f0e0, 4);
  });
}, { name: 'Mussel', massMul: 0.6 });
def('straw', 'structure', (m) => {
  for (let i = 0; i < 5; i++) m.cyl(0.004, 0.004, 0.036, 0, 0.004, -0.09 + i * 0.036, i % 2 ? 0xff2e3a : 0xffffff, 5, { rx: PI2 });
  m.cyl(0.004, 0.004, 0.05, 0, 0.0175, 0.093, 0xff2e3a, 5, { rx: 1.0 });
}, { name: 'Straw', massMul: 0.3, tint: [0xffffff, 0xffe070, 0x80d8ff, 0xff90c8] });
def('can', 'structure', (m) => {
  m.cyl(0.033, 0.033, 0.115, 0, 0.033, 0, 0xe0242a, 10, { rz: PI2 }); m.cyl(0.0336, 0.0336, 0.03, 0, 0.033, 0, 0xffffff, 10, { rz: PI2 }); m.cyl(0.0338, 0.0338, 0.008, 0.012, 0.033, 0, 0x2a82f0, 10, { rz: PI2 });
  for (const s of [-1, 1]) { m.cyl(0.029, 0.033, 0.008, s * 0.0615, 0.033, 0, 0xcfd4da, 10, { rz: s * PI2 }); m.cyl(0.0255, 0.0255, 0.003, s * 0.0655, 0.033, 0, 0xe8ecf0, 10, { rz: s * PI2 }); }
  m.box(0.016, 0.003, 0.009, 0.0665, 0.0335, 0.0, 0xb8bec6, { rz: 0 }); m.cyl(0.0035, 0.0035, 0.004, 0.0665, 0.0355, 0, 0x8a9098, 6);
}, { name: 'Can', massMul: 0.35 });
def('sardine', 'life', fishS(0.22, 0xdfeaf4, 0xffffff, 0xff9a3a, { back: 0x2f86b8, stripe: 0xffe14a }), { ai: 'fish', speed: 0.9, name: 'Sardine', yoff: 0.04, massMul: 0.8 });
def('kelp', 'nature', (m) => {
  const C = [0x2f9a3a, 0x7ad040, 0xc88a2a, 0x8a3aa8, 0x3ab0a0, 0x2f9a3a];
  for (let i = 0; i < 6; i++) { const th = 0.28 + (i % 3) * 0.2, ph = i * GOLD, h = 0.13 + (i % 2) * 0.05; m.box(0.026, h, 0.005, Math.sin(th) * Math.sin(ph) * h / 2, 0.006 + Math.cos(th) * h / 2, Math.sin(th) * Math.cos(ph) * h / 2, C[i], { rx: th, ry: ph }); if (i % 2 === 0) m.sph(0.0115, Math.sin(th) * Math.sin(ph) * h * 0.45, 0.006 + Math.cos(th) * h * 0.45, Math.sin(th) * Math.cos(ph) * h * 0.45, 0xd8f04a, {}, 4); }
  m.sph(0.016, 0, 0.007, 0, 0x5a4a30, { sy: 0.5 }, 5);
}, { name: 'Kelp tuft', massMul: 0.25, tint: [0xffffff, 0xffd8a8, 0xd8ffd8] });
def('bottle', 'structure', (m) => {
  const G = 0x2fb05a;
  m.cyl(0.042, 0.042, 0.17, -0.04, 0.042, 0, G, 10, { rz: -PI2 }); m.cyl(0.02, 0.042, 0.05, 0.07, 0.042, 0, G, 10, { rz: -PI2 }); m.cyl(0.0165, 0.02, 0.06, 0.125, 0.042, 0, G, 8, { rz: -PI2 }); m.cyl(0.0215, 0.0215, 0.016, 0.16, 0.042, 0, 0xff7a1a, 8, { rz: -PI2 });
  m.cyl(0.0428, 0.0428, 0.08, -0.04, 0.042, 0, 0xf8f0d8, 10, { rz: -PI2 }); m.cyl(0.043, 0.043, 0.016, -0.04, 0.042, 0, 0xe02828, 10, { rz: -PI2 });
}, { name: 'Bottle', massMul: 0.3, tint: [0xffffff, 0xd8a85a, 0x90b8ff] });
def('tang', 'life', fishS(0.31, 0xffd21a, 0xffec80, 0x2a62ff, { tall: 1.45, back: 0xffe34a }), { ai: 'fish', speed: 1.1, name: 'Yellow tang', yoff: 0.05, massMul: 0.8 });
def('flipflop', 'structure', (m) => {
  m.sph(0.1, 0, 0.006, 0, 0xffffff, { sx: 0.5, sy: 0.08, sz: 1.2, shade: 0.62 }, 8); m.sph(0.093, 0, 0.0125, 0.002, 0xffffff, { sx: 0.5, sy: 0.06, sz: 1.14 }, 8);
  m.cyl(0.006, 0.006, 0.026, 0, 0.0225, 0.07, 0xffffff, 5, { shade: 0.85 }); for (const s of [-1, 1]) { m.box(0.014, 0.008, 0.1, s * 0.026, 0.0255, 0.03, 0xffffff, { ry: -s * 0.4, shade: 0.88 }); m.box(0.014, 0.012, 0.014, s * 0.052, 0.0175, -0.0, 0xffffff, { shade: 0.7 }); }
}, { name: 'Flip-flop', massMul: 0.4, tint: [0xff3a8a, 0x2ab0ff, 0xffc21a, 0x4acd5a, 0xff7a2a] });
def('bucket', 'structure', (m) => {
  m.cyl(0.098, 0.072, 0.16, 0, 0.08, 0, 0x2aa4ff, 12); m.cyl(0.103, 0.103, 0.014, 0, 0.158, 0, 0xffffff, 12); m.cyl(0.086, 0.086, 0.004, 0, 0.158, 0, 0xd8b878, 12);
  for (const s of [-1, 1]) m.box(0.008, 0.07, 0.008, s * 0.095, 0.195, 0, 0xffd21a, { rz: s * 0.2 }); m.box(0.178, 0.008, 0.008, 0, 0.232, 0, 0xffd21a);
  m.box(0.05, 0.004, 0.085, 0.16, 0.003, 0.05, 0xff3a3a, { ry: 0.5 }); m.box(0.014, 0.004, 0.09, 0.19, 0.003, 0.12, 0xff3a3a, { ry: 0.5 });
}, { name: 'Sand bucket', massMul: 0.3 });
def('beachball', 'structure', (m) => {
  const C = [0xff3a3a, 0xffffff, 0x2a8aff, 0xffd21a, 0xffffff, 0x2ab84a], r = 0.16;
  for (let i = 0; i < 6; i++) m._add(new THREE.SphereGeometry(r, 3, 8, i * Math.PI / 3, Math.PI / 3), 0, r, 0, C[i], {});
  for (const s of [-1, 1]) m.cyl(0.024, 0.024, 0.004, 0, r + s * (r - 0.0006), 0, 0xffffff, 8);
}, { name: 'Beach ball', massMul: 0.12 });
def('sandcastle', 'structure', (m) => {
  const S = 0xe6c07a, D = 0xcfa25a;
  m.cyl(0.34, 0.44, 0.12, 0, 0.06, 0, D, 14); m.cyl(0.18, 0.22, 0.26, 0, 0.25, 0, S, 12); for (let i = 0; i < 8; i++) { const a = i * Math.PI / 4; m.box(0.07, 0.07, 0.07, Math.sin(a) * 0.17, 0.415, Math.cos(a) * 0.17, S, { ry: a }); }
  for (const [x, z] of [[-0.3, -0.3], [0.3, -0.3], [-0.3, 0.3], [0.3, 0.3]]) { m.cyl(0.07, 0.085, 0.3, x, 0.27, z, S, 8); m.cone(0.09, 0.14, x, 0.49, z, D, 8); }
  m.box(0.09, 0.14, 0.04, 0, 0.19, 0.195, 0x6a4a20); m.cyl(0.003, 0.003, 0.3, 0, 0.62, 0, 0xdddddd, 3); m.box(0.12, 0.07, 0.004, 0.06, 0.7, 0, 0xff2a2a);
}, { name: 'Sandcastle', massMul: 0.5 });

// ---- MODELS ---- detailed builders for the things a hatchling stands next to. remodel() swaps the builder of an existing kind and keeps the old one as build0
// (same key, name, tints, AI and, through build0, the same size / radius / mass). Phones and the low tier keep the simple props (LO) and get the cheap vehicle variants.
const remodel = (key, build) => { const k = KINDS[key]; if (k && !k.tier) { k.build0 = k.build; k.build = build; } };
remodel('car', (m) => VEH.sedan(m, LO)); remodel('taxi', (m) => VEH.taxi(m, LO)); remodel('police', (m) => VEH.police(m, LO)); remodel('van', (m) => VEH.van(m, LO)); remodel('jeep', (m) => VEH.jeep(m, LO));
if (!LO) { remodel('bus', (m) => VEH.bus(m, false)); remodel('truck', (m) => VEH.truck(m, false)); remodel('ambulance', (m) => VEH.ambulance(m, false)); remodel('firetruck', (m) => VEH.firetruck(m, false)); remodel('bike', (m) => VEH.motorbike(m, false)); }
/* CITY LIFE: the same shapes with a third of the triangles, drawn where a thing is small on the screen. farPx: drawn from that many pixels of its size down */
if (!LO) { for (const [k, f] of [['car', VEH.sedan], ['taxi', VEH.taxi], ['police', VEH.police], ['van', VEH.van], ['bus', VEH.bus], ['truck', VEH.truck]]) { KINDS[k].buildFar = (m) => f(m, true); KINDS[k].farPx = 95; } PERSON_LOOKS.forEach((L, i) => { KINDS['person' + i].buildFar = (m) => person(m, L, true); KINDS['person' + i].farPx = 58; }); }
if (!LO) for (const key of ['lamp', 'trafficlight', 'bench', 'bin', 'hydrant', 'mailbox', 'busstop', 'kiosk', 'billboard', 'palm']) remodel(key, (m) => PROP[key](m));
if (!LO) for (const [key, f, px] of [['tree', FLORA.tree, 130], ['treeS', FLORA.birch, 110], ['bush', FLORA.bush, 80], ['pine', FLORA.fir, 190]]) { remodel(key, (m) => f(m)); KINDS[key].buildFar = (m) => f(m, true); KINDS[key].farPx = px; } if (!LO) { remodel('rock', FLORA.rock); remodel('bigrock', FLORA.bigrock); } /* rocks have one shape for near and far: a second one would cost draw calls */ if (!LO) KINDS.pine.tint = [0xffffff, 0xe2ece4, 0xd2dcd8, 0xeef0dc, 0xc4d2c8, 0xe4e8d4];   /* NATURE */
// ---- MODELS ---- animals with limbs, faces and coats (both detail levels; LIFE.* take LO). The coat / shell takes the instance tint, so herds and beaches are not clones.
// side: crabs scuttle sideways (reactions.js animal()); gait: walk / trot / gallop bob for the four-legged ones.
remodel('crab', (m) => LIFE.crab(m, LO)); remodel('hermit', (m) => LIFE.hermit(m, LO)); remodel('hopper', (m) => LIFE.hopper(m, LO)); remodel('dog', (m) => LIFE.dog(m, LO)); remodel('cow', (m) => LIFE.cow(m, LO)); remodel('sheep', (m) => LIFE.sheep(m, LO));
if (KINDS.crab) Object.assign(KINDS.crab, { tint: [0xd8502e, 0xe0662a, 0xc23c2c, 0xd87a3a, 0xb84a40], side: true });
if (KINDS.hopper) KINDS.hopper.hop = true;
// ---- MODELS ---- sea life: the ball-and-cone fish get the hatchling-sea look (eyes, dark back, belly, fins); shark and dolphin get proper fins (two-sided flat fins). Low tier keeps the old ones.
const fin = (m, a, b, c, col) => m.tri(a, b, c, col).tri(a, c, b, col);
if (!LO) {
  remodel('fish', fishS(0.5, 0x7aa3c0, 0xd8e4ee, 0x5a86a8, { back: 0x4a7090 })); remodel('fish2', fishS(0.8, 0xe0802a, 0xffd9a0, 0xd8602a, { back: 0xc86020, stripe: 0xfff0d0 })); remodel('tuna', fishS(2.2, 0x38557a, 0xcdd7e0, 0xe8c040, { back: 0x22344e, stripe: 0x8aa0b8 }));
  remodel('shark', (m) => {
    const L = 4.2, C = 0x6c7886; fishS(L, C, 0xe5eaee, 0x5c6876, { back: 0x56626e })(m);
    fin(m, [0, 0.16 * L, 0.06 * L], [0, 0.16 * L, -0.1 * L], [0, 0.37 * L, -0.12 * L], C);                                   // dorsal
    for (const s of [-1, 1]) fin(m, [s * 0.1 * L, -0.07 * L, 0.12 * L], [s * 0.1 * L, -0.07 * L, 0.0], [s * 0.34 * L, -0.17 * L, -0.07 * L], C);   // pectorals
    fin(m, [0, 0.0, -0.55 * L], [0, 0.03 * L, -0.46 * L], [0, 0.3 * L, -0.68 * L], 0x5c6876); fin(m, [0, 0.08 * L, -0.28 * L], [0, 0.06 * L, -0.37 * L], [0, 0.14 * L, -0.39 * L], C);   // tail lobe, second dorsal
  });
  remodel('dolphin', (m) => {
    const L = 2.8, C = 0x7d8da0; fishS(L, C, 0xdfe6ec, 0x6d7d90, { back: 0x5d6d80, noTail: 1 })(m); m.cone(0.1, 0.5, 0, -0.06, 1.06, C, 5, { rx: Math.PI / 2 }); m.cone(0.24, 0.66, 0, 0.02, -1.12, C, 5, { rx: -Math.PI / 2, sx: 0.75 });   // beak
    fin(m, [0, 0.16 * L, 0.02 * L], [0, 0.16 * L, -0.13 * L], [0, 0.31 * L, -0.15 * L], C);                                  // dorsal
    for (const s of [-1, 1]) { fin(m, [s * 0.09 * L, -0.07 * L, 0.14 * L], [s * 0.09 * L, -0.07 * L, 0.05 * L], [s * 0.22 * L, -0.15 * L, 0.0], C); fin(m, [0, 0, -0.47 * L], [s * 0.2 * L, 0, -0.62 * L], [s * 0.05 * L, 0, -0.57 * L], C); }   // flippers, flukes
  });
}
if (KINDS.dog) Object.assign(KINDS.dog, { tint: [0xb07a44, 0xd9a860, 0x3a3230, 0xece4d8, 0x8a7a6c, 0xc06a34], gait: 1 });
if (KINDS.cow) Object.assign(KINDS.cow, { tint: [0xffffff, 0xffffff, 0xc08a60, 0xeadcc4], gait: 1 });
if (KINDS.sheep) Object.assign(KINDS.sheep, { tint: [0xffffff, 0xf2ead8, 0xe6dccc], gait: 1 });

// ------------------------------------------------------------------
// Build all geometries & compute sizes/masses (once)
// ------------------------------------------------------------------
export const KIND_LIST = [];
// ---- SCALE ---- per-kind geometry build split out so tier kinds (opts.tier = N) can be built lazily by js/tiers/kit.js
/** NATURE: the same triangles with shared corners: a leaf card costs four corners instead of six, in the picture and in the shadow */
function shareCorners(g) { const N = g.attributes.position.count, names = ['position', 'normal', 'color', 'aFx'], A = names.map((n) => g.attributes[n]), at = new Map(), ix = new Uint16Array(N), keep = []; if (N > 65535) return g; for (let i = 0; i < N; i++) { let q = ''; for (const a of A) for (let e = 0; e < a.itemSize; e++) q += a.array[i * a.itemSize + e] + ','; let j = at.get(q); if (j === undefined) { j = keep.length; at.set(q, j); keep.push(i); } ix[i] = j; }
  A.forEach((a, n) => { const s = a.itemSize, B = new Float32Array(keep.length * s); keep.forEach((i, j) => { for (let e = 0; e < s; e++) B[j * s + e] = a.array[i * s + e]; }); g.setAttribute(names[n], new THREE.BufferAttribute(B, s)); }); g.setIndex(new THREE.BufferAttribute(ix, 1)); return g; }
export function buildKind(k) {
  const m = new Model(); k.build(m); const g = m.geometry(); k.geo = g; k.tris = m.tris; if (k.buildFar && !LO) { const f = new Model(); k.buildFar(f); k.geoFar = f.geometry(); } if (!LO && k.cat === 'nature' && !k.tier) { shareCorners(g); if (k.geoFar) shareCorners(k.geoFar); }   /* CITY LIFE: the plain model for the distance (Entities.cull) */
  // ---- MODELS ---- a remodelled kind keeps the simple model it replaces as build0: its bounding box still defines dims / size / radius / mass, so gameplay numbers are unchanged
  let bb = g.boundingBox; if (k.build0) { const m0 = new Model(); k.build0(m0); const g0 = m0.geometry(); bb = g0.boundingBox; g0.dispose(); }
  const bx = bb.max.x - bb.min.x, by = bb.max.y - bb.min.y, bz = bb.max.z - bb.min.z;
  const mx = Math.max(bx, by, bz);
  k.dims = [bx, by, bz];
  if (!k.size) k.size = 0.6 * mx + 0.4 * Math.cbrt(Math.max(0.0001, bx * by * bz));
  k.radius = 0.5 * Math.hypot(bx, bz) * 0.8;
  k.mass = 0.5 * k.size ** 3 * k.massMul;
}
export function initKinds() {
  if (KIND_LIST.length) return;
  for (const k of Object.values(KINDS)) {
    if (k.tier) continue;   // ---- SCALE ---- tier kinds join KIND_LIST only while their tier is active
    buildKind(k);
    k.id = KIND_LIST.length; KIND_LIST.push(k);
  }
}
