// Story NPCs: rigged people (police, doctors, nurses, soldiers) and vehicles with working doors (police cruiser, ambulance).
// Each figure is a small hierarchy of merged, vertex-coloured meshes (one shared material, so one shader program for all of them):
// hips -> legs (thigh, knee, shin), torso -> head, arms (shoulder, elbow, hand). poseHuman() blends the joints toward the pose of a mode
// (idle, walk, run, aim, search, radio, crouch, sit, down) so a figure can walk to a car, open its door, get in, get out, aim and fire.
// Figures stand at their feet, facing +z (forward = (sin yaw, cos yaw)), 1.78 m tall at scale 1.
import * as THREE from 'three';

const _m = new THREE.Matrix4(), _q = new THREE.Quaternion(), _e = new THREE.Euler(), _v = new THREE.Vector3(), _s = new THREE.Vector3(), _c = new THREE.Color();
let STD = null, GLOW = null;
export function npcMat() { return STD || (STD = new THREE.MeshStandardMaterial({ vertexColors: true, roughness: 0.72, metalness: 0.06 })); }
/** additive light cone material (flashlight beams, headlights at night) */
export function beamMat() { return GLOW || (GLOW = new THREE.MeshBasicMaterial({ color: 0xfff2c8, transparent: true, opacity: 0.16, blending: THREE.AdditiveBlending, depthWrite: false, side: THREE.DoubleSide, fog: true })); }

/** merges coloured primitives into one BufferGeometry */
class Geo {
  constructor() { this.p = []; this.n = []; this.c = []; }
  add(g, col, x, y, z, o = {}) {
    _e.set(o.rx || 0, o.ry || 0, o.rz || 0); _q.setFromEuler(_e); _m.compose(_v.set(x, y, z), _q, _s.set(o.sx || 1, o.sy || 1, o.sz || 1));
    const ng = g.index ? g.toNonIndexed() : g; ng.applyMatrix4(_m); const p = ng.attributes.position.array, n = ng.attributes.normal.array; _c.set(col);
    for (let i = 0; i < p.length; i++) { this.p.push(p[i]); this.n.push(n[i]); }
    for (let i = 0; i < p.length / 3; i++) this.c.push(_c.r, _c.g, _c.b);
    if (ng !== g) ng.dispose(); g.dispose(); return this;
  }
  box(w, h, d, col, x, y, z, o) { return this.add(new THREE.BoxGeometry(w, h, d), col, x, y, z, o); }
  sph(r, col, x, y, z, o, seg = 8) { return this.add(new THREE.SphereGeometry(r, seg, Math.max(4, (seg * 0.75) | 0)), col, x, y, z, o); }
  cyl(rt, rb, h, col, x, y, z, o, seg = 8) { return this.add(new THREE.CylinderGeometry(rt, rb, h, seg), col, x, y, z, o); }
  geo() {
    const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.Float32BufferAttribute(this.p, 3)); g.setAttribute('normal', new THREE.Float32BufferAttribute(this.n, 3)); g.setAttribute('color', new THREE.Float32BufferAttribute(this.c, 3)); g.computeBoundingSphere(); return g;
  }
}
const mesh = (geo, mat) => { const m = new THREE.Mesh(geo, mat || npcMat()); m.castShadow = true; m.receiveShadow = true; return m; };
const grp = (x = 0, y = 0, z = 0) => { const g = new THREE.Group(); g.position.set(x, y, z); return g; };

// ------------------------------------------------------------------ people
const SKINS = [0xf1c8a4, 0xe0ac82, 0xc68a5e, 0x9a6440, 0x6e4528, 0xf6d6bc];
const HAIRS = [0x2a1d14, 0x4a2f1c, 0x111111, 0x8a6a3a, 0xc9a86a, 0x6a6a6a];
export const OUTFITS = {
  police: { shirt: 0x2b3a5c, sleeve: 0x2b3a5c, pants: 0x1b2131, shoe: 0x0e0e10, belt: 0x141414, hat: 'cap', hatCol: 0x1d2740, badge: 0xd9b443, gun: 'pistol', radio: true },
  doctor: { shirt: 0xa9c9e6, sleeve: 0xf3f3ef, pants: 0x2f3b4b, shoe: 0x2a2a2a, belt: 0x2f3b4b, coat: 0xf3f3ef, steth: true },
  nurse: { shirt: 0x4fb0a6, sleeve: 0x4fb0a6, pants: 0x4fb0a6, shoe: 0xf2f2f2, belt: 0x4fb0a6, hat: 'bun', badge: 0xffffff },
  medic: { shirt: 0x2b4a7a, sleeve: 0x2b4a7a, pants: 0x1e2a3c, shoe: 0x111111, belt: 0x111111, vest: 0xe8c020 },
  soldier: { shirt: 0x58663c, sleeve: 0x58663c, pants: 0x4c5833, shoe: 0x2a2418, belt: 0x2e331f, hat: 'helmet', hatCol: 0x4a5532, vest: 0x434d2c, gun: 'rifle' },
};
const GEO = new Map();
function partsOf(kind, skin, hair) {
  const key = kind + ':' + skin + ':' + hair; if (GEO.has(key)) return GEO.get(key);
  const O = OUTFITS[kind] || OUTFITS.police, S = SKINS[skin % SKINS.length], H = HAIRS[hair % HAIRS.length], P = {};
  P.pelvis = new Geo().box(0.34, 0.2, 0.22, O.pants, 0, 0, 0).geo();
  const thigh = new Geo().box(0.15, 0.46, 0.17, O.pants, 0, -0.23, 0); if (O.coat) thigh.box(0.2, 0.3, 0.2, O.coat, 0, -0.12, 0); P.thigh = thigh.geo();
  P.shin = new Geo().box(0.13, 0.44, 0.15, O.pants, 0, -0.22, 0).box(0.13, 0.09, 0.27, O.shoe, 0, -0.47, 0.05).geo();
  const ch = new Geo().box(0.4, 0.5, 0.24, O.shirt, 0, 0.27, 0).box(0.41, 0.07, 0.25, O.belt, 0, 0.03, 0).box(0.36, 0.12, 0.22, O.shirt, 0, 0.5, 0);
  if (O.coat) { ch.box(0.44, 0.52, 0.27, O.coat, 0, 0.27, -0.005).box(0.14, 0.42, 0.02, O.shirt, 0, 0.3, 0.13).box(0.44, 0.26, 0.27, O.coat, 0, -0.1, 0); }
  if (O.vest) ch.box(0.43, 0.4, 0.28, O.vest, 0, 0.27, 0);
  if (O.badge) ch.box(0.06, 0.07, 0.02, O.badge, 0.1, 0.4, 0.125);
  if (O.radio) ch.box(0.06, 0.1, 0.05, 0x101010, -0.12, 0.42, 0.13).box(0.12, 0.09, 0.08, 0x101010, 0.18, 0.02, 0.06).box(0.08, 0.1, 0.06, 0x2a2a2a, -0.2, 0.02, 0.05);
  if (O.steth) ch.cyl(0.13, 0.13, 0.02, 0x222222, 0, 0.5, 0.04, { rx: 1.2 }, 10).sph(0.025, 0xaaaaaa, 0.05, 0.34, 0.14);
  P.chest = ch.geo();
  const hd = new Geo().cyl(0.05, 0.055, 0.1, S, 0, 0.03, 0).sph(0.112, S, 0, 0.15, 0.005, { sy: 1.12 }).sph(0.016, 0x1a1a1a, -0.04, 0.17, 0.1, {}, 5).sph(0.016, 0x1a1a1a, 0.04, 0.17, 0.1, {}, 5).box(0.03, 0.04, 0.03, S, 0, 0.13, 0.115);
  if (O.hat === 'cap') hd.cyl(0.125, 0.12, 0.09, O.hatCol, 0, 0.27, 0, {}, 10).box(0.2, 0.02, 0.1, 0x111111, 0, 0.23, 0.12).box(0.05, 0.05, 0.02, O.badge || 0xd9b443, 0, 0.28, 0.125).sph(0.115, H, 0, 0.19, -0.03, { sy: 0.55 });
  else if (O.hat === 'helmet') hd.sph(0.135, O.hatCol, 0, 0.21, 0, { sy: 0.8 }, 10).box(0.27, 0.03, 0.27, O.hatCol, 0, 0.17, 0);
  else if (O.hat === 'bun') hd.sph(0.12, H, 0, 0.19, -0.01, { sy: 0.7 }).sph(0.06, H, 0, 0.22, -0.11);
  else hd.sph(0.12, H, 0, 0.2, -0.01, { sy: 0.68 });
  P.head = hd.geo();
  P.upper = new Geo().box(0.11, 0.3, 0.12, O.sleeve, 0, -0.14, 0).geo();
  P.fore = new Geo().box(0.1, 0.26, 0.11, O.sleeve, 0, -0.12, 0).sph(0.052, S, 0, -0.29, 0).geo();
  P.pistol = new Geo().box(0.035, 0.17, 0.05, 0x1a1a1c, 0, -0.36, 0.03).box(0.03, 0.05, 0.1, 0x1a1a1c, 0, -0.31, -0.02).geo();
  P.rifle = new Geo().box(0.05, 0.72, 0.07, 0x1d1f18, 0, -0.42, 0.03).box(0.04, 0.12, 0.14, 0x1d1f18, 0, -0.3, -0.05).box(0.05, 0.2, 0.06, 0x3a2f20, 0, -0.08, 0.02).geo();
  P.torch = new Geo().cyl(0.025, 0.03, 0.18, 0x222222, 0, -0.34, 0.02).cyl(0.032, 0.032, 0.02, 0xfff6d8, 0, -0.43, 0.02).geo();
  P.clip = new Geo().box(0.18, 0.24, 0.02, 0x8a6a3a, 0, -0.32, 0.06).box(0.16, 0.2, 0.01, 0xf8f8f0, 0, -0.32, 0.072).geo();
  GEO.set(key, P); return P;
}

/** a rigged person. o: { kind: 'police'|'doctor'|'nurse'|'medic'|'soldier', seed, beam: true for a flashlight cone } */
export function buildHuman(o = {}) {
  const kind = o.kind || 'police', seed = (o.seed | 0) >>> 0, P = partsOf(kind, seed % 6, (seed >> 3) % 6), O = OUTFITS[kind] || OUTFITS.police;
  const root = grp(), hips = grp(0, 0.98, 0); root.add(hips); hips.add(mesh(P.pelvis));
  const leg = (sx) => { const L = grp(sx * 0.095, -0.03, 0); L.add(mesh(P.thigh)); const K = grp(0, -0.46, 0); K.add(mesh(P.shin)); L.add(K); hips.add(L); return [L, K]; };
  const [legL, kneeL] = leg(-1), [legR, kneeR] = leg(1);
  const torso = grp(0, 0.06, 0); hips.add(torso); torso.add(mesh(P.chest));
  const head = grp(0, 0.56, 0); torso.add(head); head.add(mesh(P.head));
  const arm = (sx) => { const A = grp(sx * 0.255, 0.5, 0); A.add(mesh(P.upper)); const E = grp(0, -0.29, 0); E.add(mesh(P.fore)); A.add(E); torso.add(A); return [A, E]; };
  const [armL, elbowL] = arm(-1), [armR, elbowR] = arm(1);
  const gun = O.gun ? mesh(O.gun === 'rifle' ? P.rifle : P.pistol) : null; if (gun) { elbowR.add(gun); gun.visible = O.gun === 'rifle'; }
  const torch = mesh(P.torch); elbowL.add(torch); torch.visible = false;
  const clip = kind === 'doctor' ? mesh(P.clip) : null; if (clip) elbowL.add(clip);
  let beam = null;
  if (o.beam) { const bg = new THREE.ConeGeometry(1.5, 9, 14, 1, true); bg.translate(0, -4.5, 0); beam = new THREE.Mesh(bg, beamMat()); beam.position.set(0, -0.44, 0.02); beam.visible = false; beam.renderOrder = 5; elbowL.add(beam); }
  const h = { kind, root, hips, legL, legR, kneeL, kneeR, torso, head, armL, armR, elbowL, elbowR, gun, torch, beam, clip, ph: seed % 7, mode: 'idle', spd: 0, look: 0, recoil: 0, t: 0, j: {} };
  return h;
}

const J = ['legL', 'legR', 'kneeL', 'kneeR', 'armL', 'armR', 'elbowL', 'elbowR'];
const lerp = (a, b, k) => a + (b - a) * k;
/** blends the figure toward its mode's pose. h.mode, h.spd (m/s), h.look (head yaw, rad), h.recoil (0..1, set to 1 on a shot) */
export function poseHuman(h, dt) {
  h.t += dt; const m = h.mode, k = 1 - Math.exp(-14 * dt), sp = h.spd || 0;
  if (m === 'walk' || m === 'run' || m === 'search' && sp > 0.2) h.ph += dt * sp * 4.3;
  const ph = h.ph, s = Math.sin(ph), c = Math.cos(ph);
  const T = { legL: 0, legR: 0, kneeL: 0.05, kneeR: 0.05, armL: 0.05, armR: 0.05, elbowL: -0.15, elbowR: -0.15, armLz: 0, armRz: 0, torso: 0, torsoY: 0, hipY: 0.98, rootX: 0, head: h.look || 0 };
  let gunOut = h.kind === 'soldier';
  if (m === 'walk' || m === 'search' && sp > 0.2) { const a = Math.min(0.55, 0.2 + sp * 0.22); T.legL = -s * a; T.legR = s * a; T.kneeL = 0.05 + Math.max(0, c) * a * 1.3; T.kneeR = 0.05 + Math.max(0, -c) * a * 1.3; T.armL = s * a * 0.8; T.armR = -s * a * 0.8; T.elbowL = T.elbowR = -0.3; T.hipY = 0.98 + Math.abs(c) * 0.025; }
  else if (m === 'run') { const a = 0.85; T.legL = -s * a; T.legR = s * a; T.kneeL = 0.2 + Math.max(0, c) * 1.4; T.kneeR = 0.2 + Math.max(0, -c) * 1.4; T.armL = s * 0.9; T.armR = -s * 0.9; T.elbowL = T.elbowR = -1.35; T.torso = 0.2; T.hipY = 0.95 + Math.abs(c) * 0.06; }
  else if (m === 'aim') { gunOut = true; T.armR = -1.5; T.armRz = 0.08; T.elbowR = 0; T.armL = -1.35; T.armLz = -0.55; T.elbowL = -0.25; T.legL = -0.25; T.legR = 0.2; T.kneeL = 0.15; T.kneeR = 0.12; T.hipY = 0.95; T.torso = 0.06; T.head = 0; if (h.kind === 'soldier') { T.armR = -1.35; T.elbowR = -0.35; T.armL = -1.2; T.armLz = -0.35; T.elbowL = -0.6; } }
  else if (m === 'radio') { T.armL = -0.35; T.armLz = 0.35; T.elbowL = -2.3; T.head = -0.35; }
  else if (m === 'crouch') { T.legL = -1.2; T.legR = -0.3; T.kneeL = 1.5; T.kneeR = 2.0; T.hipY = 0.55; T.torso = 0.35; T.armL = -0.6; T.armR = -0.6; T.elbowL = T.elbowR = -0.9; }
  else if (m === 'sit') { T.legL = T.legR = -1.5; T.kneeL = T.kneeR = 1.5; T.hipY = 0.55; T.armL = T.armR = -0.5; T.elbowL = T.elbowR = -0.6; }
  else if (m === 'cower') { T.armL = T.armR = -2.6; T.armLz = -0.5; T.armRz = 0.5; T.elbowL = T.elbowR = -1.8; T.torso = 0.35; T.kneeL = T.kneeR = 0.4; T.legL = T.legR = -0.3; T.hipY = 0.88; }
  else if (m === 'down') { T.rootX = -1.5; T.hipY = 0.2; T.armL = -2.8; T.armR = -0.3; T.legL = -0.2; T.kneeL = 0.6; }
  else { T.armL = 0.05 + Math.sin(h.t * 1.3) * 0.02; T.armR = 0.05 - Math.sin(h.t * 1.3) * 0.02; T.hipY = 0.98 + Math.sin(h.t * 1.7) * 0.004; }
  if (m === 'search') { T.armL = -1.25; T.elbowL = -0.15; T.armLz = -0.1; T.torsoY = Math.sin(h.t * 0.9) * 0.45; T.head = T.torsoY * 0.6; }
  if (h.recoil > 0) { h.recoil = Math.max(0, h.recoil - dt * 6); T.armR -= 0.35 * h.recoil; T.elbowR -= 0.2 * h.recoil; }
  for (const n of J) h[n].rotation.x = lerp(h[n].rotation.x, T[n], k);
  h.armL.rotation.z = lerp(h.armL.rotation.z, T.armLz, k); h.armR.rotation.z = lerp(h.armR.rotation.z, T.armRz, k);
  h.torso.rotation.x = lerp(h.torso.rotation.x, T.torso, k); h.torso.rotation.y = lerp(h.torso.rotation.y, T.torsoY, k * 0.6);
  h.head.rotation.y = lerp(h.head.rotation.y, Math.max(-1.1, Math.min(1.1, T.head)), k * 0.7);
  h.hips.position.y = lerp(h.hips.position.y, T.hipY, k); h.root.children[0].rotation.x = lerp(h.root.children[0].rotation.x, T.rootX, k * 0.5);
  if (h.gun && h.kind !== 'soldier') h.gun.visible = gunOut; const torchOn = m === 'search' || h.torchOn && m !== 'aim' && m !== 'run'; h.torch.visible = torchOn; if (h.beam) h.beam.visible = torchOn && !!h.night;
  if (h.clip) h.clip.visible = m === 'idle' || m === 'walk';
}
/** world position of the muzzle of the figure's gun (after the root's matrix is current) */
export function muzzle(h, out) { const g = h.gun || h.elbowR; g.updateWorldMatrix(true, false); return out.set(0, h.kind === 'soldier' ? -0.8 : -0.46, 0.03).applyMatrix4(g.matrixWorld); }

// ------------------------------------------------------------------ vehicles
/** a police cruiser or an ambulance with front doors that open (and rear doors on the ambulance). Origin at the ground, facing +z. */
export function buildCar(type = 'police') {
  const amb = type === 'ambulance', L = amb ? 5.8 : 4.9, W = amb ? 2.1 : 1.9, root = grp(), body = new Geo();
  const BODY = amb ? 0xf4f4f0 : 0x15171c, DOOR = amb ? 0xf4f4f0 : 0xf2f2f0, GL = 0x16202a, TRIM = 0x0c0c0e;
  body.box(W, 0.5, L, BODY, 0, 0.56, 0).box(W - 0.04, 0.12, L - 0.1, TRIM, 0, 0.3, 0);
  if (amb) { body.box(W, 1.5, 3.4, 0xf4f4f0, 0, 1.55, -1.1).box(W + 0.01, 0.22, 3.4, 0xd8262a, 0, 1.0, -1.1).box(W - 0.1, 0.5, 1.2, GL, 0, 1.2, 1.25, { sz: 1 }).box(W - 0.06, 0.12, 1.3, 0xf4f4f0, 0, 1.5, 1.2); for (const sx of [-1, 1]) body.box(0.02, 0.4, 0.4, 0xd8262a, sx * (W / 2 + 0.01), 1.75, -1.0).box(0.02, 0.12, 0.4, 0xffffff, sx * (W / 2 + 0.015), 1.75, -1.0).box(0.02, 0.4, 0.12, 0xffffff, sx * (W / 2 + 0.015), 1.75, -1.0); body.box(W - 0.1, 0.06, 0.6, TRIM, 0, 2.31, -0.2); }
  else { body.box(W - 0.18, 0.46, 2.3, GL, 0, 1.03, -0.25).box(W - 0.26, 0.08, 1.95, 0xf2f2f0, 0, 1.3, -0.3).box(W - 0.1, 0.06, 0.9, BODY, 0, 0.84, 1.75).box(W - 0.1, 0.06, 0.7, BODY, 0, 0.84, -1.95).box(W - 0.2, 0.18, 0.18, TRIM, 0, 0.5, L / 2 + 0.06).box(W - 0.5, 0.36, 0.1, TRIM, 0, 0.62, L / 2 + 0.12); for (const sx of [-1, 1]) body.box(0.06, 0.5, 1.0, DOOR, sx * (W / 2), 0.62, -0.9).box(0.05, 0.3, 0.86, GL, sx * (W / 2 - 0.05), 1.03, -0.9); }
  body.box(0.34, 0.12, 0.04, 0xfff8e0, -W / 2 + 0.3, 0.68, L / 2 + 0.005).box(0.34, 0.12, 0.04, 0xfff8e0, W / 2 - 0.3, 0.68, L / 2 + 0.005).box(0.3, 0.12, 0.04, 0xb01010, -W / 2 + 0.28, 0.7, -L / 2 - 0.005).box(0.3, 0.12, 0.04, 0xb01010, W / 2 - 0.28, 0.7, -L / 2 - 0.005);
  root.add(mesh(body.geo()));
  // front doors: hinge at the front edge, the door extends backward; open = rotate outward
  const doors = []; const dz = amb ? 1.8 : 0.62, dl = amb ? 0.95 : 1.05;
  for (const sx of [-1, 1]) {
    const d = grp(sx * (W / 2), 0, dz), g = new Geo().box(0.06, 0.52, dl, DOOR, 0, 0.62, -dl / 2).box(0.05, amb ? 0.42 : 0.32, dl - 0.12, GL, 0, amb ? 1.15 : 1.05, -dl / 2);
    if (!amb) g.box(0.07, 0.08, 0.4, 0xd9b443, 0, 0.75, -dl / 2).box(0.07, 0.04, 0.8, 0x2b3a5c, 0, 0.62, -dl / 2); else g.box(0.07, 0.16, dl, 0xd8262a, 0, 1.0 - 0.0, -dl / 2);
    d.add(mesh(g.geo())); d.userData.open = sx < 0 ? 1.15 : -1.15; root.add(d); doors.push(d);
  }
  const rear = [];
  if (amb) for (const sx of [-1, 1]) { const d = grp(sx * (W / 2 - 0.02), 0, -L / 2); d.add(mesh(new Geo().box(W / 2 - 0.04, 1.4, 0.06, 0xf4f4f0, -sx * (W / 4 - 0.02), 1.5, 0).box(W / 2 - 0.3, 0.4, 0.05, GL, -sx * (W / 4 - 0.02), 1.85, -0.01).box(W / 2 - 0.04, 0.18, 0.07, 0xd8262a, -sx * (W / 4 - 0.02), 1.0, 0).geo())); d.userData.open = sx < 0 ? -1.7 : 1.7; root.add(d); rear.push(d); }
  // wheels
  const wheels = [], wg = new Geo().cyl(0.36, 0.36, 0.26, 0x111111, 0, 0, 0, { rz: Math.PI / 2 }, 12).cyl(0.2, 0.2, 0.27, 0x8a8f96, 0, 0, 0, { rz: Math.PI / 2 }, 8).box(0.28, 0.06, 0.3, 0x8a8f96, 0, 0, 0).geo();
  for (const [sx, sz] of [[-1, 1], [1, 1], [-1, -1], [1, -1]]) { const s = grp(sx * (W / 2 - 0.12), 0.36, sz * (L / 2 - (amb ? 1.0 : 0.85))), w = mesh(wg); s.add(w); root.add(s); wheels.push({ s, w, front: sz > 0 }); }
  // light bar: two lamp materials (colour changed per frame, no shader change)
  const red = new THREE.MeshBasicMaterial({ color: 0x400000 }), blue = new THREE.MeshBasicMaterial({ color: 0x000040 }), by = amb ? 2.36 : 1.4, bz = amb ? 0.55 : -0.3;
  root.add(mesh(new Geo().box(1.3, 0.1, 0.3, 0x1a1a1a, 0, by - 0.06, bz).geo()));
  const lr = new THREE.Mesh(new THREE.BoxGeometry(0.56, 0.12, 0.26), red), lb = new THREE.Mesh(new THREE.BoxGeometry(0.56, 0.12, 0.26), amb ? red : blue); lr.position.set(-0.33, by + 0.04, bz); lb.position.set(0.33, by + 0.04, bz); root.add(lr, lb);
  let lr2 = null; if (amb) { lr2 = new THREE.Mesh(new THREE.BoxGeometry(0.3, 0.1, 0.1), red); lr2.position.set(0, 2.2, -L / 2 - 0.02); root.add(lr2); }
  return { type, root, doors, rear, wheels, red, blue, L, W, seatX: W / 2 - 0.55, seatZ: dz - 0.75, roll: 0, steer: 0, lamp: 0 };
}
/** per frame: door angles (0 closed .. 1 open), wheel spin for the speed, steering, flashing lights (on: siren lights) */
export function poseCar(c, dt, spd, steer, lights, t) {
  for (const w of c.wheels) { w.w.rotation.x += spd * dt / 0.36; if (w.front) w.s.rotation.y = steer * 0.5; }
  for (const d of c.doors) { const want = (d.userData.want || 0) * d.userData.open; d.rotation.y += (want - d.rotation.y) * (1 - Math.exp(-9 * dt)); }
  for (const d of c.rear) { const want = (d.userData.want || 0) * d.userData.open; d.rotation.y += (want - d.rotation.y) * (1 - Math.exp(-6 * dt)); }
  const ph = (t * 3.2) % 1, on = !!lights, a = on && ph < 0.5 ? (ph % 0.25 < 0.14 ? 1 : 0.15) : 0, b = on && ph >= 0.5 ? (ph % 0.25 < 0.14 ? 1 : 0.15) : 0;
  c.red.color.setRGB(on ? 0.25 + 5 * a : 0.25, on ? 0.02 + 0.3 * a : 0.02, on ? 0.02 + 0.2 * a : 0.02);
  if (c.type === 'ambulance') c.red.color.setRGB(on ? 0.25 + 5 * Math.max(a, b) : 0.25, 0.03, 0.03); else c.blue.color.setRGB(on ? 0.02 + 0.3 * b : 0.02, on ? 0.05 + 0.6 * b : 0.04, on ? 0.25 + 5 * b : 0.25);
  c.lamp = Math.max(a, b);
}
