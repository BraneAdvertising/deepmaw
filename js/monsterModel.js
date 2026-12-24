import * as THREE from 'three';
import { F, sculpt, surfacePoint, march, tube, limbTube, skinByT, skinByY, horn, blade, xf, mergeGeos, disposeObj, smooth } from './monsterGeo.js';
import { makeHideTexture, makeSkinUniforms, skinMaterial, featureMaterial } from './monsterSkin.js';
import { clamp, lerp, TAU, RNG } from './util.js';
import SPECIES from './species/index.js';

// ------------------------------------------------------------------
// DEEPMAW monster engine.
//  * 4 forms (cute hatchling -> juvenile -> adult -> titan). `growthM(R)` maps size to a continuous form value m in [0,3]
//  * every body proportion lives in KEYS[form]; head / jaw / torso are SDF sculpts with one morph target per form,
//    limbs / tail / neck are skinned tubes regenerated from the interpolated params, features (horns, teeth, plates ...) are rebuilt.
//  * species files (js/species/*.js) override KEYS partially, set colours and add species features.
// ------------------------------------------------------------------
export const EVO_R = [2.2, 5.5, 13];
export function growthM(R) { let m = 0; for (const T of EVO_R) m += smooth(T / 1.3, T * 1.3, R); return m; }
export const PALETTES = Object.fromEntries(Object.entries(SPECIES).map(([k, s]) => [k, { key: k, name: s.name, title: s.title, ui: s.ui, glowHex: s.colors.glowHex, forms: s.forms, colors: s.colors }]));

// ---------------- parameter tables ----------------
const KEYS0 = [
  { // 0 hatchling: chibi, big head, tiny everything else
    head: { s: 1.55, skull: [0.47, 0.45, 0.47], cy: 0.34, cz: 0.10, ym: 0.07, snoutL: 0.05, snoutR: 0.23, snoutH: 0.78, taper: 0.95, cheek: 0.17, brow: 0, fore: 0.0, jawM: 0, nose: 0.05, jawD: 0.15, jawW: 0.88, tilt: -0.04 },
    torso: { h: 0.86, w: 0.60, waist: 0.58, d: 0.56, belly: 0.26, chest: 0.52, hip: 0.46, back: 0.0, sh: 0.30 },
    legs: { l1: 0.34, l2: 0.28, r1: 0.27, r2: 0.20, x: 0.34, foot: 1.1 },
    arms: { l1: 0.28, l2: 0.22, r: 0.125, x: 0.52, hand: 1.0 },
    neck: { l: 0.04, r: 0.36 },
    tail: { l: 0.85, r0: 0.28, r1: 0.06, curl: 0.25 },
    pose: { lean: 0.0, bob: 1.5, swing: 1.3, wag: 2.0, hunch: 0.0, stomp: 0.2 },
    eye: { size: 1.85, dir: [0.52, 0.12, 0.85], lid: 0.0, tilt: 0.0, slit: 0.0, hl: 1.0, glow: 0.3 },
    tooth: { size: 0.30, show: 1.6 }, claw: { size: 0.35 }, plate: { size: 0.28 }, horn: { size: 0.22 }, cute: 1.0,
    look: { mix: 0, glow: 0.35, bump: 0.5, rim: 0.10 },
  },
  { // 1 juvenile
    head: { s: 1.3, skull: [0.46, 0.44, 0.50], cy: 0.34, cz: 0.10, ym: 0.07, snoutL: 0.22, snoutR: 0.22, snoutH: 0.66, taper: 0.82, cheek: 0.15, brow: 0.5, fore: 0.3, jawM: 0.4, nose: 0.05, jawD: 0.17, jawW: 0.88, tilt: 0.02 },
    torso: { h: 1.0, w: 0.68, waist: 0.60, d: 0.58, belly: 0.14, chest: 0.74, hip: 0.50, back: 0.3, sh: 0.38 },
    legs: { l1: 0.46, l2: 0.42, r1: 0.35, r2: 0.22, x: 0.40, foot: 1.1 },
    arms: { l1: 0.42, l2: 0.36, r: 0.16, x: 0.68, hand: 1.2 },
    neck: { l: 0.14, r: 0.34 },
    tail: { l: 1.35, r0: 0.34, r1: 0.06, curl: 0.15 },
    pose: { lean: 0.12, bob: 1.1, swing: 1.1, wag: 1.3, hunch: 0.3, stomp: 0.6 },
    eye: { size: 1.45, dir: [0.53, 0.22, 0.82], lid: 0.2, tilt: 0.14, slit: 0.3, hl: 0.7, glow: 0.7 },
    tooth: { size: 0.55, show: 3.5 }, claw: { size: 0.6 }, plate: { size: 0.6 }, horn: { size: 0.55 }, cute: 0.45,
    look: { mix: 0.4, glow: 0.7, bump: 0.8, rim: 0.14 },
  },
  { // 2 adult
    head: { s: 1.45, skull: [0.54, 0.43, 0.58], cy: 0.34, cz: 0.10, ym: 0.07, snoutL: 0.46, snoutR: 0.24, snoutH: 0.56, taper: 0.7, cheek: 0.13, brow: 0.9, fore: 0.7, jawM: 0.8, nose: 0.05, jawD: 0.20, jawW: 0.9, tilt: 0.08 },
    torso: { h: 1.12, w: 0.80, waist: 0.66, d: 0.64, belly: 0.06, chest: 1.0, hip: 0.56, back: 0.6, sh: 0.46 },
    legs: { l1: 0.56, l2: 0.50, r1: 0.50, r2: 0.25, x: 0.52, foot: 1.45 },
    arms: { l1: 0.60, l2: 0.54, r: 0.23, x: 0.98, hand: 1.55 },
    neck: { l: 0.20, r: 0.42 },
    tail: { l: 2.0, r0: 0.54, r1: 0.07, curl: 0.05 },
    pose: { lean: 0.28, bob: 0.8, swing: 0.9, wag: 0.8, hunch: 0.7, stomp: 1.0 },
    eye: { size: 1.1, dir: [0.55, 0.30, 0.78], lid: 0.5, tilt: 0.34, slit: 0.8, hl: 0.0, glow: 1.0 },
    tooth: { size: 0.85, show: 6 }, claw: { size: 0.9 }, plate: { size: 0.95 }, horn: { size: 0.95 }, cute: 0.0,
    look: { mix: 0.8, glow: 1.0, bump: 0.95, rim: 0.16 },
  },
  { // 3 titan
    head: { s: 1.62, skull: [0.58, 0.44, 0.64], cy: 0.34, cz: 0.10, ym: 0.07, snoutL: 0.6, snoutR: 0.26, snoutH: 0.52, taper: 0.64, cheek: 0.12, brow: 1.2, fore: 1.0, jawM: 1.2, nose: 0.06, jawD: 0.22, jawW: 0.92, tilt: 0.12 },
    torso: { h: 1.18, w: 0.94, waist: 0.76, d: 0.72, belly: 0.04, chest: 1.2, hip: 0.64, back: 1.0, sh: 0.58 },
    legs: { l1: 0.60, l2: 0.54, r1: 0.62, r2: 0.28, x: 0.62, foot: 1.7 },
    arms: { l1: 0.76, l2: 0.70, r: 0.30, x: 1.14, hand: 1.9 },
    neck: { l: 0.28, r: 0.48 },
    tail: { l: 2.6, r0: 0.66, r1: 0.08, curl: 0.0 },
    pose: { lean: 0.36, bob: 0.65, swing: 0.8, wag: 0.55, hunch: 1.0, stomp: 1.4 },
    eye: { size: 1.15, dir: [0.55, 0.32, 0.78], lid: 0.62, tilt: 0.42, slit: 0.9, hl: 0.0, glow: 1.35 },
    tooth: { size: 1.1, show: 7 }, claw: { size: 1.15 }, plate: { size: 1.25 }, horn: { size: 1.3 }, cute: 0.0,
    look: { mix: 1.0, glow: 1.35, bump: 1.0, rim: 0.2 },
  },
];
function merge(a, b) { if (b === undefined) return a; if (Array.isArray(a)) return b.map((v, i) => (typeof v === 'object' && v ? merge(a[i], v) : v)); if (a && typeof a === 'object') { const o = { ...a }; for (const k in b) o[k] = merge(a[k], b[k]); return o; } return b; }
function mix(a, b, f) { if (Array.isArray(a)) return a.map((v, i) => mix(v, b[i], f)); if (a && typeof a === 'object') { const o = {}; for (const k in a) o[k] = mix(a[k], b[k], f); return o; } return typeof a === 'number' ? a + (b - a) * f : a; }

// ---------------- helpers ----------------
const grp = (parent, x = 0, y = 0, z = 0) => { const g = new THREE.Group(); g.position.set(x, y, z); if (parent) parent.add(g); return g; };
const V = (a) => new THREE.Vector3(a[0], a[1], a[2]);
function skinned(geo, mat, bones, rests, parent) {
  const m = new THREE.SkinnedMesh(geo, mat); m.frustumCulled = false; m.castShadow = true; m.userData.body = true;
  m.bind(new THREE.Skeleton(bones, rests.map((r) => new THREE.Matrix4().makeTranslation(-r[0], -r[1], -r[2]))), new THREE.Matrix4()); parent.add(m); return m;
}
function setRests(mesh, rests) { rests.forEach((r, i) => mesh.skeleton.boneInverses[i].makeTranslation(-r[0], -r[1], -r[2])); }
function swapGeo(mesh, g) { mesh.geometry.dispose(); mesh.geometry = g; }
const FRONT = new THREE.Vector3(0, 0, 1), UP = new THREE.Vector3(0, 1, 0), _lm = new THREE.Matrix4(), _ev = new THREE.Vector3(), _e0 = new THREE.Vector3();

// ---------------- SDF recipes per form ----------------
const squashY = (f, cy, k) => (x, y, z) => f(x, cy + (y - cy) / k, z) * Math.min(1, k);
function snoutGeo(h) { const [sx, sy, sz] = h.skull, R = h.snoutR, L = h.snoutL, z0 = h.cz + sz * 0.42, z1 = z0 + 0.14 + L + R * 0.8, yS = h.ym + 0.05 + R * h.snoutH; return { z0, z1, yS }; }
function headSDF(h, extra) {
  const [sx, sy, sz] = h.skull, ym = h.ym, R = h.snoutR, T = h.taper ?? 0.8, { z0, z1, yS } = snoutGeo(h);
  const skull = F.ell(0, h.cy, h.cz, sx, sy, sz);
  const snout = squashY(F.cap(0, yS, z0, 0, yS - 0.02, z1, R, R * T), yS, h.snoutH);
  const nose = F.sphere(0, yS + R * h.snoutH * 0.55, z1 - R * T * 0.9, 0.05 + h.nose * 0.4);
  const cheek = F.ell(sx * 0.8, ym + 0.14, 0.14, h.cheek, h.cheek * 0.8, h.cheek * 1.35);
  const parts = [skull, snout, nose, cheek];
  if (h.brow > 0.02) parts.push(F.ell(sx * 0.56, h.cy + sy * 0.52, 0.30 + sz * 0.12, 0.17 + 0.05 * h.brow, 0.045 + 0.055 * h.brow, 0.26 + 0.05 * h.brow));
  if (h.fore > 0.02) parts.push(F.ell(0, h.cy + sy * 0.86, h.cz + 0.02, 0.07 + 0.05 * h.fore, 0.1 + 0.05 * h.fore, 0.34));
  if (h.jawM > 0.02) parts.push(F.ell(sx * 0.78, ym + 0.02, 0.05, 0.16 + 0.09 * h.jawM, 0.2 + 0.05 * h.jawM, 0.3));
  if (extra) parts.push(extra(h));
  const d = F.mirror(F.union(0.12 + 0.05 * (1 - Math.min(1, h.brow)), ...parts));
  return (x, y, z) => Math.max(d(x, y, z), ym - y);
}
function jawSDF(h) {
  const ym = h.ym, R = h.snoutR, T = h.taper ?? 0.8, { z0, z1 } = snoutGeo(h), w = R * h.jawW, yc = ym - h.jawD * 0.5;
  const front = squashY(F.cap(0, yc, z0, 0, yc + 0.01, z1 - 0.03, w, w * T), yc, Math.min(1, h.jawD / w * 1.1));
  const back = F.ell(0, ym - h.jawD * 0.35, 0.16, w * 1.35 + 0.04 * (h.jawM || 0), h.jawD * 0.9, 0.3);
  const j = F.mirror(F.union(0.09, front, back));
  return (x, y, z) => Math.max(j(x, y, z), y - ym);
}
function torsoSDF(t) {
  const h = t.h, wst = t.waist ?? t.w;
  const pelvis = F.ell(0, -0.02, -0.04, t.hip + 0.12, 0.38, 0.44), belly = F.ell(0, h * 0.38, 0.06 + t.belly * 0.5, wst, h * 0.40, 0.33 + t.belly * 0.85);
  const chest = F.ell(0, h * 0.74, 0.04, t.chest, h * 0.36, 0.48 + t.back * 0.05), sh = F.ell(t.chest * 0.9, h * 0.86, -0.02, 0.24 + t.sh * 0.14, 0.2 + t.sh * 0.14, 0.30);
  const back = F.ell(0, h * 0.80, -0.16 - t.back * 0.12, t.chest * 0.72, h * 0.30, 0.30), neck = F.ell(0, h * 0.98, 0.14, 0.30, 0.2, 0.3);
  return F.mirror(F.union(0.24, pelvis, belly, chest, sh, back, neck));
}
const TORSO_C = (t) => [0, t.h * 0.5, 0.04];
function handSDF() { return F.mirror(F.union(0.035, F.ell(0, -0.075, 0.02, 0.105, 0.1, 0.07), F.cap(0.075, -0.14, 0.03, 0.115, -0.27, 0.115, 0.038, 0.026), F.cap(0, -0.15, 0.035, 0, -0.31, 0.13, 0.04, 0.027), F.cap(0.1, -0.05, 0.03, 0.2, -0.15, 0.1, 0.036, 0.025))); }
function footSDF() { return F.mirror(F.union(0.045, F.ell(0, -0.055, 0.08, 0.165, 0.1, 0.2), F.cap(0.11, -0.085, 0.2, 0.2, -0.105, 0.46, 0.066, 0.042), F.cap(0, -0.085, 0.24, 0, -0.105, 0.54, 0.07, 0.045), F.cap(0, -0.08, -0.04, 0, -0.105, -0.17, 0.055, 0.035))); }

// ------------------------------------------------------------------
// Build in time slices: buildMonsterGen yields between stages (the caller runs it with a ~12 ms budget); buildMonster() runs it to completion.
// primeMonsterGen() builds a model ahead of time and parks it; the Monster constructor's buildMonster(key, seed) then returns it immediately.
const PRIME = new Map();
export function* primeMonsterGen(key, seed) { const m = yield* buildMonsterGen(key, seed); PRIME.set(key + '|' + seed, m); }
export function clearPrimed() { for (const m of PRIME.values()) m.dispose(); PRIME.clear(); }
export const primeStats = { hit: 0, miss: 0 };    // how many Monster constructors found a pre-built model (diagnostics / tests)
export function buildMonster(key, seed = 1) {
  const ck = key + '|' + seed, p = PRIME.get(ck); if (p) { PRIME.delete(ck); primeStats.hit++; return p; }
  primeStats.miss++;
  const g = buildMonsterGen(key, seed); let r; while (!(r = g.next()).done); return r.value;
}
// Hide texture (384^2 voronoi, ~290 ms at x1 with Math.hypot): same algorithm as monsterSkin.makeHideTexture but sqrt instead of hypot, yields per 16
// rows, and cached per (seed, options) so a restart reuses it (the old code built a fresh never-disposed texture per monster per restart).
const HIDE = new Map();
function* hideTexGen({ cells = 12, size = 384, seed = 1, crack = 0.2, veins = 0.55, style = 'scale' } = {}) {
  const r = new RNG(seed * 131 + 7), n = cells, pts = new Float32Array(n * n * 3);
  for (let i = 0; i < n * n; i++) { pts[i * 3] = r.next(); pts[i * 3 + 1] = r.next(); pts[i * 3 + 2] = 0.82 + r.next() * 0.3; }
  const G = 6, grid = new Float32Array(G * G * 2); for (let i = 0; i < grid.length; i++) grid[i] = r.next();
  /* ---- GFX ---- alpha: fine grain (pores; brushed scratches on plating), a tileable value noise much finer than the scales */
  const G2 = 48, g2 = new Float32Array(G2 * G2); for (let i = 0; i < g2.length; i++) g2[i] = r.next();
  const fine = (u, v, ax, ay) => { const x = u * ax, y = v * ay, xi = Math.floor(x), yi = Math.floor(y), fx = x - xi, fy = y - yi, sx = fx * fx * (3 - 2 * fx), sy = fy * fy * (3 - 2 * fy); const q = (a, b) => g2[((b % ay) + ay) % ay % G2 * G2 + ((a % ax) + ax) % ax % G2]; return (q(xi, yi) * (1 - sx) + q(xi + 1, yi) * sx) * (1 - sy) + (q(xi, yi + 1) * (1 - sx) + q(xi + 1, yi + 1) * sx) * sy; };
  const vnoise = (u, v, o) => { const x = u * G, y = v * G, xi = Math.floor(x), yi = Math.floor(y), fx = x - xi, fy = y - yi, sx = fx * fx * (3 - 2 * fx), sy = fy * fy * (3 - 2 * fy); const g = (a, b) => grid[(((b % G) + G) % G * G + ((a % G) + G) % G) * 2 + o]; return (g(xi, yi) * (1 - sx) + g(xi + 1, yi) * sx) * (1 - sy) + (g(xi, yi + 1) * (1 - sx) + g(xi + 1, yi + 1) * sx) * sy; };
  const data = new Uint8Array(size * size * 4), cw = 1 / n;
  for (let py = 0; py < size; py++) {
    for (let px = 0; px < size; px++) {
      const u = px / size, v = py / size, cx = Math.floor(u * n), cy = Math.floor(v * n); let f1 = 9, f2 = 9, rb = 1;
      for (let dy = -1; dy <= 1; dy++) for (let dx = -1; dx <= 1; dx++) {
        const gx = cx + dx, gy = cy + dy, k = (((gy % n) + n) % n * n + ((gx % n) + n) % n) * 3; const fx = (gx + pts[k]) * cw, fy = (gy + pts[k + 1]) * cw; const ex = fx - u, ey = fy - v, d = Math.sqrt(ex * ex + ey * ey) * n;
        if (d < f1) { f2 = f1; f1 = d; rb = pts[k + 2]; } else if (d < f2) f2 = d;
      }
      const edge = f2 - f1; let h;
      if (style === 'panel') { const pl = Math.min(1, edge / 0.11); h = 0.16 + 0.84 * pl * pl * (3 - 2 * pl) * (0.9 + 0.1 * rb); }   /* flat plates with bevelled seams */
      else if (style === 'hide') { const pl = Math.min(1, edge / 0.55); h = Math.min(1, 0.14 + 0.86 * Math.pow(pl, 0.62) * rb * 0.92); }   /* pebbled leather: soft cells, deep grooves */
      else { const pl = Math.min(1, edge / 0.34), dome = Math.max(0, 1 - Math.pow(Math.min(1, f1 / 0.9), 2.2)); h = Math.min(1, 0.06 + Math.pow(pl, 0.55) * (0.6 + 0.4 * dome) * rb * 0.94); }   /* scales: a sharp groove all the way round each one, domed on top */
      const mask = vnoise(u, v, 0) * 0.65 + vnoise(u * 2 % 1, v * 2 % 1, 1) * 0.35;
      const cr = (1 - Math.min(1, edge / crack)) ** 1.6 * (mask > (1 - veins) ? 1 : mask / (1 - veins + 1e-3) * 0.35);
      const cellK = style === 'hide' ? 0.14 : 0.3, mot = (vnoise((u * 3) % 1, (v * 3) % 1, 1) * 0.6 + vnoise(u, v, 0) * 0.4) * (1 - cellK) + (rb - 0.82) / 0.3 * cellK; const o = (py * size + px) * 4;   /* each scale or plate a shade of its own */
      const gr = style === 'panel' ? fine(u, v, 6, 48) * 0.7 + fine(u, v, 48, 48) * 0.3 : fine(u, v, 48, 48) * 0.6 + fine(u, v, 24, 24) * 0.4;
      data[o] = h * 255; data[o + 1] = Math.max(0, Math.min(1, cr)) * 255; data[o + 2] = mot * 255; data[o + 3] = gr * 255;
    }
    if ((py & 15) === 15) yield;
  }
  const t = new THREE.DataTexture(data, size, size, THREE.RGBAFormat); t.wrapS = t.wrapT = THREE.RepeatWrapping; t.magFilter = THREE.LinearFilter; t.minFilter = THREE.LinearMipmapLinearFilter; t.generateMipmaps = true; t.anisotropy = 4; t.needsUpdate = true; return t;
}
export { hideTexGen };
function* hideTex(o) { const ck = [o.seed, o.cells, o.size, o.crack, o.veins, o.style, 'v4'].join('|'); let t = HIDE.get(ck); if (!t) { t = yield* hideTexGen(o); HIDE.set(ck, t); } return t; }
// attachment LOD: eyes, teeth, claws, plates, horns, mouth interior, species features (everything that is not body = skinned limbs / head / jaw / torso / hands / feet)
// move to layer 2, which no camera renders (layers are tested per object, also in the shadow pass; nothing else in the game uses layers).
function setAttachLayers(root, off) { root.traverse((c) => { if (c.geometry && !c.userData.body) c.layers.set(off ? 2 : 0); }); }

export function* buildMonsterGen(key, seed = 1) {
  const S = SPECIES[key], P = PALETTES[key];
  const KEYS = KEYS0.map((k, i) => merge(k, S.keys?.[i]));
  const tex = yield* hideTex({ seed: seed + 3, ...(S.skin || {}) }), U = makeSkinUniforms(S, tex);
  const skinM = skinMaterial(U), featM = featureMaterial(U), plateM = featureMaterial(U, { roughness: 0.35 });
  const glowCol = new THREE.Color(S.colors.glow);
  const glowM = new THREE.MeshStandardMaterial({ color: 0x050505, emissive: glowCol, emissiveIntensity: 3.0, roughness: 0.4 });
  const mouthM = new THREE.MeshStandardMaterial({ color: S.colors.mouth || 0x6a1620, roughness: 0.55, metalness: 0 });
  const toothM = featureMaterial(U, { roughness: 0.3 });
  const eyeBallM = new THREE.MeshStandardMaterial({ color: 0x07080c, roughness: 0.12, metalness: 0.0, envMapIntensity: 1.6 });
  const irisM = new THREE.MeshBasicMaterial({ color: new THREE.Color(S.colors.eye).multiplyScalar(1.9) });
  const pupilM = new THREE.MeshBasicMaterial({ color: 0x050205 }), hlM = new THREE.MeshBasicMaterial({ color: 0xffffff }), blushM = new THREE.MeshBasicMaterial({ color: S.colors.blush || 0xff7a90, transparent: true, opacity: 0.5, depthWrite: false });
  const mats = { skin: skinM, feat: featM, plate: plateM, glow: glowM, mouth: mouthM, tooth: toothM, eyeBall: eyeBallM, iris: irisM, pupil: pupilM, hl: hlM, blush: blushM };
  const holder = new THREE.Group(), root = new THREE.Group(); holder.add(root);

  // ---------- rig ----------
  const hips = grp(root), spine = grp(hips, 0, 0.30, 0), chest = grp(spine, 0, 0.55, 0);
  const TR = [[0, 0, 0], [0, 0.30, 0], [0, 0.85, 0]];
  const parts = { hips, spine, chest };
  // sculpts
  const tGeo = sculpt(KEYS.map((k) => torsoSDF(k.torso)), { center: KEYS.map((k) => TORSO_C(k.torso)), nu: 52, nv: 40 }); skinByY(tGeo, [0, 0.30, 0.85], 0.22);
  const torso = skinned(tGeo, skinM, [hips, spine, chest], TR, hips); torso.morphTargetInfluences = [0, 0, 0]; yield;
  const neck = grp(chest), head = grp(neck), jaw = grp(head);
  const hGeo = sculpt(KEYS.map((k) => headSDF(k.head, S.headExtra)), { center: KEYS.map((k) => [0, k.head.cy + 0.04, k.head.cz + 0.02]), nu: 60, nv: 44 });
  { const mk = (g) => g.setAttribute('aSk', new THREE.BufferAttribute(new Float32Array(g.attributes.position.count).fill(1), 1)); mk(hGeo); }   /* aSk 1: head and jaw, no belly plates across the face */
  const headMesh = new THREE.Mesh(hGeo, skinM); headMesh.castShadow = true; headMesh.userData.body = true; headMesh.frustumCulled = false; head.add(headMesh); yield;
  const jGeo = sculpt(KEYS.map((k) => jawSDF(k.head)), { center: KEYS.map((k) => [0, k.head.ym - k.head.jawD * 0.5, 0.45 + k.head.snoutL * 0.4]), nu: 40, nv: 28 });
  jGeo.setAttribute('aSk', new THREE.BufferAttribute(new Float32Array(jGeo.attributes.position.count).fill(1), 1));
  const jawMesh = new THREE.Mesh(jGeo, skinM); jawMesh.castShadow = true; jawMesh.userData.body = true; jawMesh.frustumCulled = false; jaw.add(jawMesh); jawMesh.morphTargetInfluences = [0, 0, 0]; headMesh.morphTargetInfluences = [0, 0, 0]; yield;
  const JAW_PIV = [0, KEYS[0].head.ym, 0.05]; jaw.position.set(...JAW_PIV); jawMesh.position.set(-JAW_PIV[0], -JAW_PIV[1], -JAW_PIV[2]);
  // limbs (skinned tubes)
  const mkLimb = (parent, rest, mat = skinM) => { const a = grp(parent), b = grp(a), c = grp(b); const mesh = skinned(limbTube([0.3, 0.3], () => 0.1), mat, [a, b, c], [[0, 0, 0], [0, -0.3, 0], [0, -0.6, 0]], a); return { a, b, c, mesh }; };
  const legs = [-1, 1].map(() => null), arms = [-1, 1].map(() => null);
  const legL = mkLimb(hips), legR = mkLimb(hips), armL = mkLimb(chest), armR = mkLimb(chest);
  // one sculpt each for hand and foot, shared by the left/right meshes (the old code sculpted the identical SDF twice)
  const handGeo = sculpt([handSDF()], { center: [0, -0.12, 0.05], nu: 44, nv: 30 }), footGeo = sculpt([footSDF()], { center: [0, -0.06, 0.18], nu: 26, nv: 18 });
  const hand = (side) => { const g = new THREE.Mesh(handGeo, skinM); g.castShadow = true; g.userData.body = true; g.frustumCulled = false; return g; };
  const foot = () => { const g = new THREE.Mesh(footGeo, skinM); g.castShadow = true; g.userData.body = true; g.frustumCulled = false; return g; };
  const handL = hand(), handR = hand(), footL = foot(), footR = foot(); armL.c.add(handL); armR.c.add(handR); legL.c.add(footL); legR.c.add(footR); yield;
  // neck tube + tail
  const neckBones = [neck, head], neckMesh = skinned(limbTube([0.2, 0.2], () => 0.2), skinM, neckBones, [[0, 0, 0], [0, 0.2, 0]], neck);
  const TAILN = 8, tailRoot = grp(hips, 0, 0.0, -0.3), tailBones = [tailRoot]; for (let i = 1; i < TAILN; i++) tailBones.push(grp(tailBones[i - 1], 0, 0, -0.2));
  const tailMesh = skinned(limbTube([0.2, 0.2], () => 0.1), skinM, tailBones, tailBones.map((_, i) => [0, 0, -0.2 * i]), tailRoot);
  Object.assign(parts, { neck, head, jaw, tail: tailBones, tailRoot, armL: { sh: armL.a, el: armL.b, hand: armL.c }, armR: { sh: armR.a, el: armR.b, hand: armR.c }, legL: { thigh: legL.a, knee: legL.b, ankle: legL.c }, legR: { thigh: legR.a, knee: legR.b, ankle: legR.c }, hipY: 1 });

  // ---------- per-form cached surfaces ----------
  const headF = KEYS.map((k) => headSDF(k.head, S.headExtra)), jawF = KEYS.map((k) => jawSDF(k.head)), torsoF = KEYS.map((k) => torsoSDF(k.torso));
  const hc = (k) => [0, KEYS[k].head.cy + 0.04, KEYS[k].head.cz + 0.02], tc = (k) => TORSO_C(KEYS[k].torso), surfCache = new Map();
  const surf = (part, k, dir) => { const id = part + k + dir.join(','); let r = surfCache.get(id); if (!r) { r = part === 'head' ? surfacePoint(headF[k], hc(k), dir) : part === 'jaw' ? surfacePoint(jawF[k], [0, KEYS[k].head.ym - KEYS[k].head.jawD * 0.5, 0.45 + KEYS[k].head.snoutL * 0.4], dir) : surfacePoint(torsoF[k], tc(k), dir); surfCache.set(id, r); } return r; };
  const at = (part, m, dir) => { const i = Math.min(2, Math.floor(m)), f = m - i, a = surf(part, i, dir), b = surf(part, i + 1, dir); return { p: a.p.map((v, j) => v + (b.p[j] - v) * f), n: a.n.map((v, j) => v + (b.n[j] - v) * f) }; };
  // mouth line: x half-width at the lip plane for z samples (upper = head, lower = jaw)
  const lipCache = new Map();
  const lip = (part, k, z) => { const id = part + k + z.toFixed(3); let r = lipCache.get(id); if (r === undefined) { const h = KEYS[k].head, f = part === 'head' ? headF[k] : jawF[k], y = h.ym + (part === 'head' ? 0.012 : -0.012); const t = march(f, [0, y, z], [1, 0, 0], 40, 1.2); r = t > 0 ? t : 0; lipCache.set(id, r); } return r; };
  const frontZ = (part, k) => { const h = KEYS[k].head, f = part === 'head' ? headF[k] : jawF[k], y = h.ym + (part === 'head' ? 0.02 : -0.02); const t = march(f, [0, y, 0.2], [0, 0, 1], 60, 3); return 0.2 + Math.max(0.1, t); };
  const mouthPt = KEYS.map((_, k) => [0, KEYS[k].head.ym, frontZ('head', k) - 0.04]);

  const C = { THREE, Geo: { F, tube, horn, blade, xf, mergeGeos, surfacePoint, march, smooth }, mats, U, KEYS, S, parts, nodes: { hips, spine, chest, neck, head, jaw, headMesh, jawMesh }, surf, at, lip, frontZ, TR, V, grp };
  C.tailInfo = (Pm) => { const n = TAILN, seg = Pm.tail.l / n; return { n, seg, L: Pm.tail.l, radius: (s) => tailRad(Pm, s), boneAt: (s) => { const i = Math.min(n - 1, Math.floor(s * n)); return { i, z: -(s * n - i) * seg }; } }; };
  const tailRad = (Pm, s) => { const T = Pm.tail, a = T.r0, b = T.r1; return (b + (a - b) * Math.pow(1 - s, 1.35)) * (s < 0.03 ? 1 : 1); };

  // ---------- features ----------
  const features = []; const eyes = []; C.updates = [];
  C.addFeature = (f) => { f.group = grp(f.parent); f.last = -9; features.push(f); return f; };
  // universal features -------------------------------------------------------
  // teeth (upper on head, lower on jaw): rebuilt per Pm, morph-free
  const teethFeat = (part, parent) => C.addFeature({
    parent, part, build(Pm, m, g) {
      const geos = [], T = Pm.tooth, i = Math.min(2, Math.floor(m)), fr = m - i; const N = 11;
      const zFront = lerp(frontZ(part, i), frontZ(part, i + 1), fr), zBack = part === 'head' ? 0.08 : 0.08 - 0.0;
      const base = part === 'head' ? 1 : 0.8;
      for (let j = 0; j < N; j++) {
        const u = j / (N - 1), z = lerp(zFront - 0.06, zBack + 0.16, Math.pow(u, 0.9)); const hw = lerp(lip(part, i, z), lip(part, i + 1, z), fr); if (hw < 0.02) continue;
        const canine = j === 1 ? 1.15 : j === 0 ? 0.8 : (j & 1 ? 0.62 : 0.46); const show = clamp(T.show - j * 0.65 + 0.2, 0, 1); if (show < 0.02) continue;
        const L = (0.05 + 0.14 * T.size) * canine * (j === 0 ? 1 : 0.9) * show * base, r = (0.014 + 0.017 * T.size) * (0.7 + 0.3 * canine) * Math.sqrt(show);
        for (const s of [-1, 1]) {
          const yy = (part === 'head' ? KEYS[i].head.ym : KEYS[i].head.ym) + 0.004, flip = part === 'head' ? Math.PI : 0;
          const gg = horn(L, r, { curve: 0.15, rings: 5, sides: 6, col: ['#c9c2a8', '#fff8e0'], ref: [1, 0, 0] });
          xf(gg, { pos: [s * (hw - 0.025), yy, z], rot: [flip === 0 ? 0 : 0, 0, flip === 0 ? -s * 0.12 : Math.PI + s * 0.12] }); geos.push(gg);
        }
      }
      g.add(new THREE.Mesh(mergeGeos(geos), toothM));
    },
  });
  teethFeat('head', head); const lowerTeeth = teethFeat('jaw', jaw); lowerTeeth.jawOffset = true;
  // claws on hands & feet
  const clawFeat = (parent, toes, tag) => C.addFeature({
    parent, build(Pm, m, g) {
      const s = Pm.claw.size, geos = [], sc = tag === 'hand' ? Pm.arms.hand * (0.7 + Pm.arms.r * 2.2) : Pm.legs.foot * (0.8 + Pm.legs.r1), cs = Math.pow(sc, 0.75);   /* the claws follow the scaled hand / foot */
      for (const t of toes) { const gg = horn((0.05 + 0.13 * s) * (t.k || 1) * cs, (0.012 + 0.024 * s) * (t.k || 1) * cs, { curve: -0.2, rings: 5, sides: 6, col: ['#b9b39a', '#f2ecd8'] }); xf(gg, { pos: [t.p[0] * sc, t.p[1] * sc - 0.02, t.p[2] * sc], rot: t.rot || [Math.PI / 2 - 0.25, 0, 0] }); geos.push(gg); }
      g.add(new THREE.Mesh(mergeGeos(geos), toothM));
    },
  });
  const handToes = [[0.115, -0.27, 0.115, 0], [0, -0.31, 0.13, 0], [-0.115, -0.27, 0.115, 0], [0.2, -0.15, 0.1, -0.5], [-0.2, -0.15, 0.1, 0.5]].map((q) => ({ p: [q[0] * 0.86, -0.12 + (q[1] + 0.12) * 0.86, 0.05 + (q[2] - 0.05) * 0.86], rot: [Math.PI - 0.75, 0, q[3]], k: q[3] ? 0.6 : 0.75 })), footToes = [[0.2, -0.105, 0.47], [0, -0.105, 0.55], [-0.2, -0.105, 0.47]].map((p) => ({ p })).concat([{ p: [0, -0.105, -0.17], rot: [-Math.PI / 2 + 0.25, 0, 0], k: 0.7 }]);
  clawFeat(armL.c, handToes, 'hand'); clawFeat(armR.c, handToes, 'hand'); clawFeat(legL.c, footToes, 'foot'); clawFeat(legR.c, footToes, 'foot');
  // mouth interior + smile + blush
  const palate = new THREE.Mesh(new THREE.CircleGeometry(1, 20), mouthM), floorM = new THREE.Mesh(new THREE.CircleGeometry(1, 20), mouthM); palate.rotation.x = Math.PI / 2; floorM.rotation.x = -Math.PI / 2; head.add(palate); jaw.add(floorM);
  const tongue = new THREE.Mesh(new THREE.SphereGeometry(1, 14, 8), new THREE.MeshStandardMaterial({ color: S.colors.tongue || 0xc2485a, roughness: 0.4 })); jaw.add(tongue);
  const smile = new THREE.Mesh(tube((t) => [(t - 0.5) * 0.5, -Math.sin(t * Math.PI) * 0.06, 0], () => 0.012, { rings: 12, sides: 5, capStart: true, capEnd: true }), new THREE.MeshBasicMaterial({ color: 0x1a0c10 })); head.add(smile);
  const blush = [-1, 1].map((s) => { const b = new THREE.Mesh(new THREE.SphereGeometry(1, 14, 10), blushM); b.scale.set(0.08, 0.06, 0.012); head.add(b); return b; });
  // eyes
  const mkEye = (side) => {
    const g = grp(head), gz = grp(g), ball = new THREE.Mesh(new THREE.SphereGeometry(1, 28, 20), eyeBallM); gz.add(ball);
    const irisG = new THREE.SphereGeometry(1.012, 28, 12, 0, TAU, 0, 0.8); irisG.rotateX(Math.PI / 2); const iris = new THREE.Mesh(irisG, irisM); gz.add(iris);
    const pupilG = new THREE.SphereGeometry(1.026, 20, 10, 0, TAU, 0, 0.46); pupilG.rotateX(Math.PI / 2); const pupil = new THREE.Mesh(pupilG, pupilM); gz.add(pupil);
    const hl1 = new THREE.Mesh(new THREE.SphereGeometry(0.17, 10, 8), hlM), hl2 = new THREE.Mesh(new THREE.SphereGeometry(0.085, 8, 6), hlM); hl1.position.set(0.3, 0.34, 0.9); hl2.position.set(-0.28, -0.3, 0.93); gz.add(hl1, hl2);
    const lidT = grp(gz), lid = new THREE.Mesh(new THREE.SphereGeometry(1.09, 24, 12, 0, TAU, 0, Math.PI / 2), skinM); lidT.add(lid); lid.castShadow = false;
    return { g, gz, ball, iris, pupil, hl1, hl2, lidT, lid, side };
  };
  eyes.push(mkEye(-1), mkEye(1)); C.eyes = eyes;
  // dorsal plates along the back + tail
  const plateFeat = (parent, fn) => C.addFeature({ parent, build: fn });
  const bonePlate = (L, w, col) => blade(w, L, w * 0.28, { curve: 0.35, rings: 6, sides: 6, col });
  const plateCol = S.colors.plate || ['#2b3a3a', '#cfe9e4'];
  const plateBack = [0.12, 0.3, 0.46, 0.62, 0.78, 0.9].map((u) => u);
  C.addFeature({ parent: spine, build(Pm, m, g) {
    const s = Pm.plate.size, geos = [];
    plateBack.forEach((u, i) => { const hy = lerp(0.12, 1.2, u) , dir = [0, 0.35 + u * 0.4, -1]; const a = at('torso', m, dir); const sz = s * (0.9 - Math.abs(u - 0.55) * 0.7) * 0.7; if (sz < 0.02) return; const gg = bonePlate(0.34 * sz + 0.02, 0.2 * sz + 0.02, plateCol); xf(gg, { pos: [a.p[0], a.p[1] - TR[1][1] - 0.02, a.p[2] - 0.02], rot: [-0.75 - u * 0.2, 0, 0] }); geos.push(gg); });
    if (geos.length) g.add(new THREE.Mesh(mergeGeos(geos), plateM));
  } });
  tailBones.forEach((b, i) => { if (i === TAILN - 1) return; C.addFeature({ parent: b, build(Pm, m, g) { const T = C.tailInfo(Pm), s0 = i / TAILN; const r = T.radius(s0 + 0.5 / TAILN), sz = Pm.plate.size * (1 - s0) * 0.62 + 0.02; if (sz < 0.04) return; const gg = bonePlate(0.34 * sz, 0.2 * sz + 0.02, plateCol); xf(gg, { pos: [0, r * 0.82, -T.seg * 0.5], rot: [-0.5, 0, 0] }); g.add(new THREE.Mesh(gg, plateM)); } }); });
  if (S.horns) C.addFeature({ parent: head, build(Pm, m, g) {
    const sz = Pm.horn.size, hc = S.colors.horn || ['#3c4846', '#e8f2ee'], geos = [];
    for (const h of S.horns) for (const side of [-1, 1]) {
      const a = at('head', m, [side * h.dir[0], h.dir[1], h.dir[2]]); const Y = new THREE.Vector3(side * h.out[0], h.out[1], h.out[2]).normalize(), Xo = new THREE.Vector3(side, 0, 0); Xo.addScaledVector(Y, -Xo.dot(Y)).normalize(); const Z = new THREE.Vector3().crossVectors(Xo, Y);
      const mat = new THREE.Matrix4().makeBasis(Xo, Y, Z); const bend = Z.z < 0 ? 1 : -1;
      const L = h.L * (0.25 + 0.75 * sz) * sz ** 0.35, gg = horn(L, h.r * (0.6 + 0.4 * sz), { curve: (h.curve ?? 0.3) * bend, sweep: (h.sweep ?? 0) , rings: 12, sides: 8, col: hc, ref: [1, 0, 0] });
      gg.applyMatrix4(new THREE.Matrix4().makeTranslation(a.p[0] - a.n[0] * 0.03, a.p[1] - a.n[1] * 0.03, a.p[2] - a.n[2] * 0.03).multiply(mat)); geos.push(gg);
    }
    if (geos.length) g.add(new THREE.Mesh(mergeGeos(geos), featM));
  } });
  yield; if (S.features) S.features(C); yield;

  // ---------- parameter application ----------
  let curM = -1, Pm = KEYS[0]; const ZERO = [0, 0, 0];
  /* SPEED: the meshes of the limbs, built anew at every bit of growth (12 MB a second at R 20). Under a GLB body nobody sees them: they wait until this body is shown */
  function skins(P) { const Lg = P.legs, A = P.arms, N = P.neck, TL = P.tail; M.stale = false;
    swapGeo(legL.mesh, limbTube([Lg.l1, Lg.l2], (s, L) => { const t = s / L, e = Lg.l1 / L, knee = Math.exp(-Math.pow((s - Lg.l1) / 0.12, 2)) * 0.03, calf = Math.exp(-Math.pow((t - e - 0.16) / 0.13, 2)) * 0.13 * Lg.r1; return Lg.r1 * (1 - 0.56 * t) * (t > 0.88 ? 0.72 + 0.28 * (1 - t) / 0.12 : 1) + knee + calf; }, { capStart: true, rings: 26 })); swapGeo(legR.mesh, legL.mesh.geometry.clone());
    swapGeo(armL.mesh, limbTube([A.l1, A.l2], (s, L) => { const t = s / L, e = A.l1 / L, g1 = (c, w) => Math.exp(-Math.pow((t - c) / w, 2)); return A.r * (1.04 - 0.4 * t + 0.3 * g1(0.06, 0.15) + 0.17 * g1(e + 0.15, 0.12) - 0.07 * g1(e, 0.06)) * (t > 0.92 ? 0.8 + 0.2 * (1 - t) / 0.08 : 1); }, { capStart: true, rings: 26 })); swapGeo(armR.mesh, armL.mesh.geometry.clone());
    { const tot = N.l + 0.27, g = tube((t) => [0, -0.12 + tot * t, -0.02 * t], () => N.r, { rings: 6, sides: 14, capStart: false, capEnd: false, ref: [1, 0, 0] }); skinByT(g, [(N.l + 0.12) / tot], 0.18); swapGeo(neckMesh, g); }
    swapGeo(tailMesh, (() => { const g = tube((t) => [0, 0.0, -TL.l * t], (t) => tailRad(P, t), { rings: 30, sides: 12, aspect: 0.92, capStart: false, capEnd: true, ref: [1, 0, 0] }); const joints = []; for (let q = 1; q < TAILN; q++) joints.push(q / TAILN); skinByT(g, joints, 0.5 / TAILN); return g; })());
  }
  function setRestsAll(P) { const Lg = P.legs, A = P.arms, N = P.neck, seg = P.tail.l / TAILN;
    for (const L of [legL, legR]) setRests(L.mesh, [[0, 0, 0], [0, -Lg.l1, 0], [0, -Lg.l1 - Lg.l2, 0]]); for (const L of [armL, armR]) setRests(L.mesh, [[0, 0, 0], [0, -A.l1, 0], [0, -A.l1 - A.l2, 0]]);
    setRests(neckMesh, [[0, 0, 0], [0, N.l, 0]]); setRests(tailMesh, tailBones.map((_, q) => [0, 0, -seg * q])); }
  function applyParams(P, m, force) {
    Pm = P; const i = Math.min(2, Math.floor(m)), f = m - i;
    // morph: base = form0; target k (index k-1) = form k.  weight(form i)=1-f, weight(form i+1)=f
    for (const mesh of [torso, headMesh, jawMesh]) { const a = mesh.morphTargetInfluences; a.fill(0); const w0 = 1 - f, w1 = f; if (i > 0) a[i - 1] = w0; a[i] = w1; }
    // sculpt-relative: morph targets are deltas from form 0, so influence = weight of that form; form0 weight implicit through base
    const H = P.head, T = P.torso, Lg = P.legs, A = P.arms, N = P.neck, TL = P.tail;
    // rig placement
    const hipOff = 0.05;
    legL.a.position.set(Lg.x, -hipOff, 0.0); legR.a.position.set(-Lg.x, -hipOff, 0.0);
    for (const L of [legL, legR]) { L.b.position.set(0, -Lg.l1, 0); L.c.position.set(0, -Lg.l2, 0); }
    const sy = T.h * 0.86 - TR[2][1], sz = 0.02;
    armL.a.position.set(A.x, sy, sz); armR.a.position.set(-A.x, sy, sz); for (const L of [armL, armR]) { L.b.position.set(0, -A.l1, 0); L.c.position.set(0, -A.l2, 0); }
    neck.position.set(0, T.h * 0.96 - TR[2][1], 0.12); head.position.set(0, N.l, 0.0); head.scale.setScalar(H.s);
    tailRoot.position.set(0, 0.04, -0.34); const seg = TL.l / TAILN; for (let q = 1; q < TAILN; q++) tailBones[q].position.set(0, 0, -seg);
    // limbs
    if (!force && !root.visible && M.kz && M.kz.cur) M.stale = true; else skins(P); setRestsAll(P);
    footL.scale.setScalar(Lg.foot * (0.8 + Lg.r1)); footR.scale.copy(footL.scale); handL.scale.setScalar(A.hand * (0.7 + A.r * 2.2)); handR.scale.copy(handL.scale);
    footL.position.set(0, -0.02, 0); footR.position.copy(footL.position); handL.position.set(0, -0.02, 0); handR.position.copy(handL.position);
    // hips height from leg reach (neutral pose)
    parts.hipY = hipOff + Lg.l1 * Math.cos(0.35) + Lg.l2 * Math.cos(0.2) + 0.11 * Lg.foot;
    // eyes
    for (const e of eyes) {
      const s = e.side, E = P.eye, dir = [s * E.dir[0], E.dir[1], E.dir[2]], a = at('head', m, dir), r = 0.068 * E.size;
      const sink = 0.4 + 0.25 * clamp(m - 1, 0, 1); e.g.position.set(a.p[0] - a.n[0] * r * sink, a.p[1] - a.n[1] * r * sink, a.p[2] - a.n[2] * r * sink); e.g.scale.setScalar(r);
      _lm.lookAt(_ev.set(a.n[0], a.n[1], a.n[2]), _e0, UP); e.g.quaternion.setFromRotationMatrix(_lm);
      e.lidT.rotation.z = s * E.tilt * 1.3; e.lid.rotation.x = -1.05 + E.lid * 1.35; e.pupil.scale.set(1 - E.slit * 0.82, 1, 1); e.hl1.scale.setScalar(E.hl); e.hl2.scale.setScalar(E.hl); e.iris.scale.setScalar(1); e.pupil.visible = true;
    }
    for (const b of blush.map((b, q) => [b, q])) { const s = b[1] ? 1 : -1, a = at('head', m, [s * 0.7, -0.05, 0.75]); b[0].position.set(a.p[0] + a.n[0] * 0.0, a.p[1] - 0.04, a.p[2]); b[0].lookAt(a.p[0] + a.n[0], a.p[1] + a.n[1] - 0.04, a.p[2] + a.n[2]); b[0].scale.setScalar(Math.max(0.0001, P.cute)); b[0].scale.set(0.1 * P.cute, 0.065 * P.cute, 0.012); b[0].visible = P.cute > 0.03; }
    // mouth interior sizing
    const i0 = i, mp = mouthPt[i0], mp2 = mouthPt[i0 + 1], zf = lerp(mp[2], mp2[2], f), ym = H.ym;
    const zc = (zf + 0.05) * 0.5, hw = lerp(lip('head', i0, 0.4), lip('head', i0 + 1, 0.4), f);
    palate.position.set(0, ym - 0.004, zc); palate.scale.set(hw * 0.95, (zf - 0.05) * 0.5, 1); floorM.position.set(0, 0.004 - 0.0, zc - 0.05); floorM.scale.copy(palate.scale); floorM.scale.x *= 0.9;
    tongue.position.set(0, 0.006, zc - 0.02); tongue.scale.set(hw * 0.55, 0.035, (zf - 0.05) * 0.42);
    smile.position.set(0, ym + 0.002, zf - 0.02); smile.scale.setScalar(0.25 + (zf - 0.5) * 0.9); smile.visible = P.cute > 0.5; smile.rotation.x = 0;
    // materials
    const mx = P.look.mix, cc = S.colors; U.uSkinA.value.set(cc.skinCute).lerp(new THREE.Color(cc.skin), mx); U.uSkinB.value.set(cc.bellyCute).lerp(new THREE.Color(cc.belly), mx); U.uBump.value = P.look.bump; U.uGlowAmt.value = P.look.glow; U.uRimI.value = P.look.rim;
    U.uRimC.value.set(cc.rimCute || cc.glow).lerp(glowCol, mx); irisM.color.set(cc.eyeCute).lerp(new THREE.Color(cc.eye), clamp(mx * 1.5, 0, 1)).multiplyScalar(1.0 + mx * 0.25);
    glowM.emissiveIntensity = 1.2 + P.look.glow * 1.2;
    // features
    for (const ft of features) { if (!force && Math.abs(ft.last - m) < 0.004) continue; ft.last = m; disposeObj(ft.group); ft.group.clear(); if (ft.build) ft.build(P, m, ft.group, C); if (M.attachOff) setAttachLayers(ft.group, true); if (ft.jawOffset) { /* lower teeth sit on the jaw whose origin is the hinge */ ft.group.position.set(-JAW_PIV[0] * 0, 0, 0); } }
    for (const ft of features) if (ft.part === 'jaw') ft.group.position.set(-JAW_PIV[0], -JAW_PIV[1], -JAW_PIV[2]);
  }

  // ---------- normalisation (height 2.3 at every form, feet on y=0) ----------
  const norms = [];
  const M = { group: holder, root, parts, mats, rim: U, U, pal: P, spec: S, norm: 1, KEYS, C, form: 0, m: 0, flash: 0, pulse: 0, blinkT: 2.5, blink: 0, mouth: { x: 0, y: 1.6, z: 1.0 }, eyes, features, dispose() { disposeObj(holder); } };
  function measure(k) {
    M.m = k; M.suppressEvolve = true; applyParams(KEYS[k], k, true); poseNeutral(); root.scale.setScalar(1); root.position.set(0, 0, 0); holder.updateMatrixWorld(true);
    const box = new THREE.Box3(); root.traverse((o) => { if (o.userData.body) box.expandByObject(o, true); });
    return { H: box.max.y - box.min.y, minY: box.min.y };
  }
  function poseNeutral() { animateMonster(M, { t: 0, phase: 0.4, stride: 0, speedN: 0, eat: 0, roar: 0, breath: 0, crouch: 0, hit: 0, air: 0, turn: 0, look: 0, tailSwing: 0, charge: 0, R: null }, 0.0001, true); }
  M.applyParams = applyParams; M.keyAt = (m) => { const i = Math.min(2, Math.floor(m)); return mix(KEYS[i], KEYS[i + 1], m - i); };
  M.skins = () => skins(Pm);
  M.setM = (m, force) => { if (!force && Math.abs(m - curM) < 0.0015) return; curM = m; M.m = m; applyParams(M.keyAt(m), m, !!force); const i = Math.min(2, Math.floor(m)), f = m - i, a = norms[i], b = norms[i + 1]; const H = a.H + (b.H - a.H) * f, mn = a.minY + (b.minY - a.minY) * f; M.norm = 2.3 / H; root.scale.setScalar(M.norm * (1 + 0.06 * M.pulse)); root.position.y = -mn * M.norm; };
  M.attachOff = false; M.setAttachLod = (off) => { off = !!off; if (off === M.attachOff) return; M.attachOff = off; setAttachLayers(root, off); };
  for (let k = 0; k < 4; k++) { norms.push(measure(k)); yield; }
  M.suppressEvolve = false; M.setM(0, true);
  return M;
}

// ------------------------------------------------------------------
// Animation. st = { t, phase, stride, speedN, eat, roar, breath, crouch, hit, air, turn, look, tailSwing, charge, R }
// ------------------------------------------------------------------
const _m = new THREE.Matrix4(), _inv = new THREE.Matrix4(), _p = new THREE.Vector3();
export function animateMonster(M, st, dt, silent) {
  if (!silent && st.R != null) {
    const m = growthM(st.R); M.setM(m); if (M.stale && M.root.visible) M.skins();
    const form = m < 0.5 ? 0 : m < 1.5 ? 1 : m < 2.5 ? 2 : 3;
    if (M.form === -1) M.form = form;
    if (form > M.form && !M.suppressEvolve) { M.form = form; M.flash = 1; M.pulse = 1; if (M.onEvolve) M.onEvolve(form); } else if (form < M.form) M.form = form;
  }
  const p = M.parts, t = st.t, Pm = M.keyAt ? M.keyAt(M.m) : M.KEYS[0], PO = Pm.pose, amp = clamp(st.speedN, 0, 1.2), cute = Pm.cute;
  st.phase += Math.min(2.6 * TAU, st.stride * (1 + 0.25 * cute)) * dt;
  const ph = st.phase, s = Math.sin(ph), c = Math.cos(ph);
  const eat = st.eat, roar = st.roar, breath = st.breath, crouch = st.crouch, hit = st.hit, air = st.air, idle = 1 - clamp(amp * 2, 0, 1);
  M.pulse = Math.max(0, M.pulse - dt * 1.6); M.flash = Math.max(0, M.flash - dt * 1.3); M.U.uFlash.value = M.flash * M.flash; M.U.uTime.value = t; if (!silent) M.root.scale.setScalar(M.norm * (1 + 0.06 * M.pulse * M.pulse));
  const hipY = p.hipY, lean = PO.lean, hvy = (st.heavy || 0) * (1 - cute), imp = Math.pow(Math.max(0, Math.cos(2 * ph)), 3) * amp * hvy;   // imp peaks as a foot lands: the whole body takes the weight
  // hips bob / crouch
  p.hips.position.y = hipY + Math.abs(s) * 0.07 * amp * PO.bob * (1 + 0.6 * hvy) - imp * 0.075 - crouch * 0.32 + Math.sin(t * 1.4) * 0.012 * idle - air * 0.05 + Math.sin(t * 5.5) * 0.012 * cute * idle;
  p.hips.rotation.z = s * 0.045 * amp * (1 + cute * 0.8 + 1.5 * hvy) + Math.sin(t * 2.1) * 0.02 * cute * idle; p.hips.rotation.x = 0.05 * amp + imp * 0.07 + breath * 0.1 + hit * -0.2 + crouch * 0.2;
  p.spine.rotation.y = c * 0.12 * amp * (1 + 0.7 * hvy) + st.turn * (0.15 + 0.12 * hvy); p.spine.rotation.x = lean * 0.55 + Math.sin(t * 1.5) * 0.015 + roar * -0.25 + breath * 0.12 - air * 0.05;
  p.chest.rotation.x = lean * 0.45; p.chest.scale.set(1 + roar * 0.06 + Math.sin(t * 1.5) * 0.01, 1 + roar * 0.04, 1);
  // legs
  const A = (0.62 * amp * (1 + 0.14 * hvy) + crouch * 0.25) * (1 + 0.15 * cute), B = 0.85 * amp * (1 + 0.4 * hvy) + crouch * 0.9;
  for (const [leg, off] of [[p.legL, 0], [p.legR, Math.PI]]) {
    const ps = Math.sin(ph + off), pc = Math.cos(ph + off);
    leg.thigh.rotation.x = 0.35 + A * ps * (1 - air) + air * 0.4 + crouch * 0.5; leg.knee.rotation.x = -0.55 - B * Math.max(0, pc) * (1 - air) - air * 0.6 - crouch * 0.9;
    leg.ankle.rotation.x = -(leg.thigh.rotation.x + leg.knee.rotation.x) + 0.05;
  }
  // arms
  for (const [arm, off, side] of [[p.armL, Math.PI, 1], [p.armR, 0, -1]]) {
    const ps = Math.sin(ph + off);
    arm.sh.rotation.x = ps * 0.45 * amp * PO.swing * (1 + 0.3 * hvy) - roar * 0.9 - air * 0.8 + breath * 0.2 - 0.12 + 0.18 * cute * Math.sin(t * 3 + side) * idle;
    arm.sh.rotation.z = side * (0.12 + roar * 0.55 + air * 0.4 + cute * 0.22 + 0.05 * Math.sin(t * 1.6));
    arm.el.rotation.x = -0.35 - roar * 0.5 - Math.max(0, ps) * 0.3 * amp - 0.2 * Pm.pose.hunch;
    if (st.swipe > 0.01 && st.swipeSide === side) { const e = st.swipe; arm.sh.rotation.z = lerp(arm.sh.rotation.z, side * 1.35, e); arm.sh.rotation.x = lerp(arm.sh.rotation.x, 0.5 - 1.3 * st.swipeU, e); arm.el.rotation.x = lerp(arm.el.rotation.x, -0.15, e); }
  }
  // neck/head/jaw
  p.neck.rotation.x = -lean * 0.55 + imp * 0.05 - roar * 0.35 + breath * 0.15 + eat * 0.2 + Math.sin(t * 1.4 + 1) * 0.01;
  p.head.rotation.x = Pm.head.tilt - (p.hips.rotation.x + p.spine.rotation.x + p.chest.rotation.x + p.neck.rotation.x) * 0.9 - roar * 0.55 + eat * 0.1 - breath * 0.05 + air * 0.1; p.head.rotation.y = st.look * 0.5; p.head.rotation.z = Math.sin(t * 0.8) * 0.13 * cute * idle + Math.sin(t * 7) * 0.02 * cute * amp;
  p.jaw.rotation.x = clamp(eat * 0.55 + roar * 0.95 + breath * 0.85, 0, 1.15) + Math.sin(t * 40) * 0.02 * roar + (0.17 + 0.05 * Math.sin(t * 2.0)) * (1 - cute) * (1 - roar) * 0.5;
  // tail
  const tl = p.tail, lag = st.turn, wag = PO.wag, tl0 = tl.length;
  for (let i = 0; i < tl0; i++) {
    tl[i].rotation.y = Math.sin(t * (1.9 + 1.2 * cute) - i * 0.6 + st.phase * 0.25) * (0.05 + amp * 0.1) * (1 + i * 0.12) * (0.6 + 0.5 * wag * 0.5) + lag * (0.18 + 0.14 * hvy) * (1 + i * 0.1) + Math.sin(ph - i * 0.55) * 0.07 * amp * hvy;
    tl[i].rotation.x = Math.sin(t * 1.3 - i * 0.5) * 0.03 + (i === 0 ? 0.05 + 0.4 * Pm.tail.curl : 0.06 * Pm.tail.curl * 3) - 0.035 * (i > 0) + (air ? 0.02 : 0) - crouch * 0.01;
  }
  p.tailRoot.rotation.y = st.tailSwing;
  // SWIM (js/swim.js Swimmer.animTick writes st.sw): legs trail and kick, arms paddle, the spine and the tail swing with the stroke and curve into turns
  { const SW = st.sw, sw = SW ? SW.w * (1 - SW.rear) * (1 - (st.down || 0)) : 0; if (sw > 0.01) { const q = SW.ph, k = 0.4 + 0.6 * clamp(SW.v, 0, 1.2) + 0.3 * (SW.burst || 0), L = (a, b) => a + (b - a) * sw, tn = SW.turn || 0, fish = SW.sp === 'deepmaw';
    for (const [leg, off] of [[p.legL, 0], [p.legR, Math.PI]]) { const s1 = Math.sin(q + off); leg.thigh.rotation.x = L(leg.thigh.rotation.x, (fish ? -0.35 : -0.1) + (fish ? 0.12 : 0.35) * k * s1); leg.knee.rotation.x = L(leg.knee.rotation.x, -0.35 - 0.45 * Math.max(0, Math.cos(q + off))); leg.ankle.rotation.x = L(leg.ankle.rotation.x, 0.7); }
    for (const [arm, off, side] of [[p.armL, Math.PI, 1], [p.armR, 0, -1]]) { const s1 = Math.sin(q + off); arm.sh.rotation.x = L(arm.sh.rotation.x, fish ? 0.5 + 0.12 * k * s1 : -0.5 + 0.75 * k * s1); arm.sh.rotation.z = L(arm.sh.rotation.z, side * (fish ? 0.15 : 0.3 + 0.25 * Math.max(0, s1))); arm.el.rotation.x = L(arm.el.rotation.x, fish ? -1.1 : -0.45 - 0.45 * Math.max(0, -s1)); }
    p.spine.rotation.y += sw * (Math.sin(q) * (fish ? 0.1 : 0.05) * k + tn * 0.15);
    for (let i = 0; i < tl0; i++) tl[i].rotation.y = L(tl[i].rotation.y, Math.sin(q - 1.6 - i * 0.6) * (0.06 + 0.04 * i) * k * (fish ? 1.3 : 0.6) + tn * 0.1 * (1 + 0.2 * i));
  } }
  // blink + eyes
  M.blinkT -= dt; if (M.blinkT < 0) { M.blink = 1; M.blinkT = (1.8 + Math.random() * 3.2) * (1 + (1 - cute) * 1.5); }
  M.blink = Math.max(0, M.blink - dt * 7); const bl = Math.sin(Math.min(1, M.blink) * Math.PI), eyeS = 1 - 0.85 * (M.blink > 0 ? bl : 0);
  const hurt = st.hurt || 0, down = st.down || 0, wnd = st.wind || 0, hv = clamp((hurt - 0.22) / 0.6, 0, 1), up = 1 - down;   // ---- P1:combat ---- hurt = 1 - hp, down = lying on the ground, wnd = attack wind-up
  for (const e of M.eyes) e.gz.scale.y = eyeS * (1 + 0.0 * roar) * (1 - 0.4 * hv) * (1 - 0.93 * down);
  // glow / emissive response
  const U = M.U, Pl = Pm.look; U.uGlowAmt.value = Pl.glow * (1 + breath * 2.4 + roar * 1.3 + st.charge * 1.8 + hit * 2.6) + Math.sin(t * 2.2) * 0.1 * Pl.glow; U.uRimI.value = Pl.rim + breath * 1.1 + roar * 0.7 + hit * 1.4;
  M.mats.glow.emissiveIntensity = 1.2 + Pl.glow * 1.1 + breath * 4 + roar * 2 + st.charge * 3 + Math.sin(t * 3) * 0.4;
  // ---- P1:combat ---- injury shows on the body: dimmer glow and eyes, limp, droop, flinch, wind-up, and the knocked-down pose (all inside the model so world bending / rigid placement still work)
  U.uHurt.value = Math.max(hurt * (1.35 - 0.35 * hurt), down * 0.9); { const dim = (1 - 0.5 * hurt) * (1 - 0.45 * down) * (hv > 0.5 ? 0.86 + 0.14 * Math.sin(t * 17) : 1); U.uGlowAmt.value *= dim; M.mats.glow.emissiveIntensity *= dim; U.uRimI.value += wnd * 0.9; U.uGlowAmt.value += wnd * 1.6 * Pl.glow; }
  if (hv > 0.004 || down > 0.001 || wnd > 0.01 || hit > 0.01) {
    const sL = Math.sin(ph), limp = hv * amp * up, pant = Math.sin(t * 6.5);
    p.legL.thigh.rotation.x -= limp * 0.3 * sL; p.legL.knee.rotation.x -= 0.22 * hv * up; p.legL.ankle.rotation.x = -(p.legL.thigh.rotation.x + p.legL.knee.rotation.x) + 0.05;   // limp: the left leg takes short, stiff steps
    p.hips.rotation.z += (limp * 0.17 * Math.max(0, sL) + 0.05 * hv) * up; p.hips.position.y -= (0.05 * hv + limp * 0.05 * Math.max(0, sL)) * up;
    p.spine.rotation.x += (0.2 * hv + 0.02 * hv * pant) * up - hit * 0.22 * up - wnd * 0.3; p.spine.rotation.z = hit * 0.12 * Math.sin(t * 38) * up;      // droop + laboured breathing; flinch; rearing back
    p.neck.rotation.x += 0.22 * hv * up - hit * 0.2 * up - wnd * 0.25; p.head.rotation.x += 0.12 * hv * up; p.head.rotation.z += 0.1 * hv * up; p.hips.rotation.x -= wnd * 0.12;
    p.armL.sh.rotation.x += 0.28 * hv * up; p.armR.sh.rotation.x += 0.12 * hv * up; p.armL.el.rotation.x += 0.2 * hv * up; p.jaw.rotation.x += 0.1 * hv * (0.6 + 0.4 * pant) * up + wnd * 0.6;
    for (let i = 0; i < tl0; i++) tl[i].rotation.x -= 0.05 * hv * up;
    if (down > 0.001) { // on the ground: rolled onto its side, legs curled, arms and tail limp, jaw hanging, eyes shut
      const sd = st.downSide || 1, e = down * down * (3 - 2 * down), tw = Math.sin(t * 9) * 0.03 * down;
      p.hips.rotation.z = lerp(p.hips.rotation.z, sd * 1.42, e); p.hips.rotation.x = lerp(p.hips.rotation.x, 0.1, e); p.hips.position.y = lerp(p.hips.position.y, hipY * 0.34 + 0.16, e);
      p.spine.rotation.x = lerp(p.spine.rotation.x, 0.3, e); p.spine.rotation.y = lerp(p.spine.rotation.y, -sd * 0.12, e); p.chest.rotation.x = lerp(p.chest.rotation.x, 0.12, e);
      p.neck.rotation.x = lerp(p.neck.rotation.x, 0.25, e); p.head.rotation.x = lerp(p.head.rotation.x, 0.1, e); p.head.rotation.z = lerp(p.head.rotation.z, -sd * 0.25, e); p.head.rotation.y = lerp(p.head.rotation.y, 0, e); p.jaw.rotation.x = lerp(p.jaw.rotation.x, 0.42 + tw, e);
      for (const leg of [p.legL, p.legR]) { leg.thigh.rotation.x = lerp(leg.thigh.rotation.x, 1.05 + (leg === p.legL ? 0.25 : 0) + tw, e); leg.knee.rotation.x = lerp(leg.knee.rotation.x, -1.5, e); leg.ankle.rotation.x = lerp(leg.ankle.rotation.x, 0.5, e); }
      for (const [arm, side] of [[p.armL, 1], [p.armR, -1]]) { arm.sh.rotation.x = lerp(arm.sh.rotation.x, 0.55, e); arm.sh.rotation.z = lerp(arm.sh.rotation.z, side * 0.25, e); arm.el.rotation.x = lerp(arm.el.rotation.x, -0.7, e); }
      for (let i = 0; i < tl0; i++) { tl[i].rotation.y = lerp(tl[i].rotation.y, sd * 0.16, e); tl[i].rotation.x = lerp(tl[i].rotation.x, 0.02, e); }
      p.tailRoot.rotation.y = lerp(p.tailRoot.rotation.y, 0, e);
    }
  } else if (p.spine.rotation.z !== 0) p.spine.rotation.z = 0;
  if (M.spec.update) M.spec.update(M, st, dt, Pm); for (const u of M.C.updates) u(M, st, dt, Pm);
  if (st.pose) st.pose(M, st, dt);   /* ---- EAT FX ---- grab / gulp head + jaw pose on top of everything (eatfx.js) */
  // mouth point (model space, R=1) for breath / swallow origin
  M.root.updateMatrixWorld(true); _inv.copy(M.root.matrixWorld).invert(); const i = Math.min(2, Math.floor(M.m)), f = M.m - i;
  const hz = lerp(M.C.frontZ('head', i), M.C.frontZ('head', i + 1), f);
  _p.set(0, Pm.head.ym - 0.02, hz - 0.05).applyMatrix4(p.head.matrixWorld).applyMatrix4(_inv); M.mouth.y = M.root.position.y + _p.y * M.norm; M.mouth.z = _p.z * M.norm; M.mouth.x = _p.x * M.norm; /* ---- EAT FX ---- sideways too: where the jaws really are when the head turns */
  if (M.kz) M.kz.tick(M, st, dt, silent);   /* KAIJU: the GLB model follows this pose (js/kaijuModel.js) */
}
