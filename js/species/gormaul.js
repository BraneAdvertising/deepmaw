import * as THREE from 'three';
import { F } from '../monsterGeo.js';

// GORMAUL - Fist of the Ashen Peaks. A giant ape kaiju.
// Gormlet: a round-headed baby monkey - big dish ears, cream face, a little quiff, lanky arms.
// Knucklebrat / Gormaul: knuckle-walking gorilla - long thick arms planted on the ground (2-bone IK), bowed stubby legs,
// brow bar + sagittal crest, flat wide nose, canines, shaggy fur mantle (silver saddle on the adult).
// Ember Colossus: hunched titan ape - bone/rock dorsal slabs, pauldron and forearm spikes, ember vents, glowing scars, boar-like tusks.
const clamp = (v, a = 0, b = 1) => Math.max(a, Math.min(b, v));
const ramp = (v, a, b) => { const t = clamp((v - a) / (b - a)); return t * t * (3 - 2 * t); };
const lerp = (a, b, t) => a + (b - a) * t;
const hsh = (i) => { const x = Math.sin(i * 127.1 + 311.7) * 43758.5453; return x - Math.floor(x); };
const r3 = (v) => Math.round(v * 1000) / 1000;
const STUB = { l: 0.1, r0: 0.06, r1: 0.03, curl: 0 };   // apes have no tail: the engine tail is shrunk until it is buried in the pelvis

export default {
  id: 'gormaul', name: 'GORMAUL', title: 'Fist of the Ashen Peaks', ui: '#ffb13a',
  forms: ['Gormlet', 'Knucklebrat', 'Gormaul', 'Ember Colossus'],
  colors: {
    skinCute: '#8b5a38', bellyCute: 0xf4dfbc, skin: '#141211', belly: 0x5b5049, glow: '#ffb13a', glowHex: 0xffb13a, eyeCute: 0x2a1508, eye: 0xffa21e, blush: 0xff8f7a, rimCute: '#ffe2b8',
    plate: ['#2b2420', '#d8c8a6'], horn: ['#3a302a', '#e6d8ba'], tongue: 0xd0606a, mouth: 0x5a1418,
  },
  skin: { cells: 10, crack: 0.16, veins: 0.3, tile: 0.8, style: 'hide', pat: 0.5, patC: [0.62, 0.52, 0.46], gloss: 0.08, bumpH: [0.016, 0.005, 0.002] },   /* pebbled leather */
  keys: [
    { // 0 Gormlet: baby monkey - round head, lanky little arms, no fangs, no fur clumps
      head: { s: 1.5, skull: [0.47, 0.45, 0.46], snoutL: 0.03, snoutR: 0.2, snoutH: 0.74, taper: 0.95, cheek: 0.16, jawD: 0.09, jawW: 0.66, nose: 0.0, tilt: -0.04 },
      torso: { h: 0.84, w: 0.56, waist: 0.56, belly: 0.28, chest: 0.5, hip: 0.44, sh: 0.3 },
      legs: { l1: 0.28, l2: 0.24, r1: 0.25, x: 0.32, foot: 1.0 },
      arms: { l1: 0.36, l2: 0.32, r: 0.13, x: 0.5, hand: 1.15 },
      neck: { l: 0.03, r: 0.34 }, tail: STUB,
      eye: { size: 1.95, dir: [0.42, 0.08, 0.9], hl: 1.2 },
      tooth: { size: 0.2, show: -0.3 }, claw: { size: 0.1 }, plate: { size: 0 }, horn: { size: 0 },
      look: { glow: 0.0, bump: 0.12, rim: 0.1 },
      ape: { ik: 0, tilt: 0, bow: 0.08, fur: 0, silver: 0, armor: 0, fang: 0, ear: 0.2, scar: 0 },
    },
    { // 1 Knucklebrat: juvenile gorilla, already on its knuckles
      head: { s: 1.3, skull: [0.46, 0.46, 0.48], snoutL: 0.03, snoutR: 0.26, snoutH: 0.58, taper: 0.93, cheek: 0.16, brow: 0.55, fore: 0.15, jawM: 0.45, nose: 0.0, jawD: 0.17, jawW: 0.95, tilt: 0.0 },
      torso: { h: 1.0, w: 0.7, waist: 0.66, belly: 0.2, chest: 0.84, hip: 0.5, back: 0.5, sh: 0.5 },
      legs: { l1: 0.34, l2: 0.3, r1: 0.34, x: 0.42, foot: 1.0 },
      arms: { l1: 0.64, l2: 0.6, r: 0.2, x: 0.78, hand: 1.2 },
      neck: { l: 0.06, r: 0.36 }, tail: STUB,
      pose: { lean: 0.4, hunch: 0.3 },
      eye: { size: 1.3, dir: [0.29, 0.2, 0.94], lid: 0.25, tilt: 0.2, slit: 0.0, hl: 0.6 },
      tooth: { size: 0.4, show: 2.0 }, claw: { size: 0.18 }, plate: { size: 0 }, horn: { size: 0 },
      look: { mix: 0.45, glow: 0.1, bump: 0.25, rim: 0.12 },
      ape: { ik: 1, tilt: 0.35, bow: 0.2, fur: 0.66, silver: 0, armor: 0, fang: 0.4, ear: 0.1, scar: 0 },
    },
    { // 2 Gormaul: silverback - barrel chest, huge shoulders, crest
      head: { s: 1.22, skull: [0.48, 0.48, 0.52], snoutL: 0.05, snoutR: 0.3, snoutH: 0.5, taper: 0.95, cheek: 0.17, brow: 1.0, fore: 0.3, jawM: 0.9, nose: 0.0, jawD: 0.21, jawW: 0.98, tilt: 0.05 },
      torso: { h: 1.12, w: 0.86, waist: 0.76, belly: 0.2, chest: 1.16, hip: 0.56, back: 0.9, sh: 0.8 },
      legs: { l1: 0.36, l2: 0.3, r1: 0.44, x: 0.5, foot: 1.1 },
      arms: { l1: 0.68, l2: 0.64, r: 0.3, x: 1.08, hand: 1.2 },
      neck: { l: 0.02, r: 0.44 }, tail: STUB,
      pose: { lean: 0.5, hunch: 0.6 },
      eye: { size: 1.0, dir: [0.26, 0.22, 0.95], lid: 0.55, tilt: 0.45, slit: 0.2, hl: 0, glow: 1.2 },
      tooth: { size: 0.6, show: 2.6 }, claw: { size: 0.25 }, plate: { size: 0 }, horn: { size: 0 },
      look: { mix: 0.85, glow: 0.4, bump: 0.4, rim: 0.14 },
      ape: { ik: 1, tilt: 0.38, bow: 0.25, fur: 1.0, silver: 1, armor: 0.2, fang: 0.8, ear: 0.075, scar: 0.25 },
    },
    { // 3 Ember Colossus: hunched titan, head sunk between armoured shoulders
      head: { s: 1.1, skull: [0.5, 0.48, 0.55], snoutL: 0.07, snoutR: 0.32, snoutH: 0.48, taper: 0.96, cheek: 0.18, brow: 1.25, fore: 0.3, jawM: 1.25, nose: 0.0, jawD: 0.25, jawW: 1.0, tilt: 0.1 },
      torso: { h: 1.2, w: 1.0, waist: 0.86, belly: 0.14, chest: 1.45, hip: 0.64, back: 1.5, sh: 1.05 },
      legs: { l1: 0.4, l2: 0.32, r1: 0.54, x: 0.58, foot: 1.2 },
      arms: { l1: 0.7, l2: 0.66, r: 0.38, x: 1.36, hand: 1.3 },
      neck: { l: -0.12, r: 0.5 }, tail: STUB,
      pose: { lean: 0.66, hunch: 1.0 },
      eye: { size: 1.0, dir: [0.26, 0.22, 0.95], lid: 0.68, tilt: 0.62, slit: 0.55, hl: 0, glow: 2.0 },
      tooth: { size: 0.85, show: 3.2 }, claw: { size: 0.35 }, plate: { size: 0 }, horn: { size: 0 },
      look: { mix: 1, glow: 1.5, bump: 0.95, rim: 0.16 },
      ape: { ik: 1, tilt: 0.42, bow: 0.28, fur: 1.1, silver: 0.35, armor: 1, fang: 1.35, ear: 0.065, scar: 1 },
    },
  ],
  horns: [],

  // ape skull: one unbroken brow bar, a tall sagittal crest, flaring jaw muscles and a broad two-lobed muzzle pad (strength follows h.brow -> the baby stays round)
  headExtra(h) {
    const s = clamp(h.brow, 0, 1.3);
    if (s < 0.05) return () => 9;
    const [sx, sy, sz] = h.skull, ym = h.ym, R = h.snoutR, z1 = h.cz + sz * 0.42 + 0.14 + h.snoutL + R * 0.8;
    return F.union(0.07,
      F.ell(0, h.cy + sy * 0.62, h.cz + sz * 0.9, sx * 0.78, 0.042 + 0.03 * s, 0.07 + 0.045 * s),
      F.ell(0, h.cy + sy * 0.82, h.cz - sz * 0.28, 0.09 + 0.05 * s, 0.14 + 0.2 * s, sz * 0.62),
      F.ell(sx * 0.84, ym + 0.2, 0.02, 0.05 + 0.06 * s, 0.13 + 0.05 * s, 0.22 + 0.05 * s),
      F.ell(R * 0.42, ym + 0.1, z1 - R * 0.75, R * 0.5, 0.1, R * 0.45));
  },

  features(C) {
    const { THREE, Geo, mats, nodes, at } = C, { tube, horn, blade, mergeGeos } = Geo;
    const V3 = THREE.Vector3, M4 = THREE.Matrix4, Col = THREE.Color, P = C.parts;
    const plateCol = C.S.colors.plate, hornCol = C.S.colors.horn, ivory = ['#b9ad92', '#fff6de'];
    // `memo`: when the growth value moved less than the tolerance the previous meshes are re-attached instead of regenerated
    const addF0 = C.addFeature;
    C.addFeature = (f) => {
      if (f.memo) { const b = f.build, tol = f.memo; let last = -9, kids = null; f.build = function (Pm, m, g, C2) { if (kids && Math.abs(m - last) < tol) { for (let i = 0; i < kids.length; i++) g.add(kids[i]); return; } b.call(this, Pm, m, g, C2); last = m; kids = g.children.slice(); }; }
      return addF0(f);
    };
    const DEF = { ik: 0, tilt: 0, bow: 0, fur: 0, silver: 0, armor: 0, fang: 0, ear: 0.15, scar: 0 };
    const apeOf = (Pm) => Pm.ape || DEF;
    const q = (v) => Math.round(v * 20) / 20;

    // ---------- helpers ----------
    const _X = new V3(), _Y = new V3(), _Z = new V3(), _m4 = new M4(), _n = new V3(), _d = new V3(), _w = new V3(), _f = new V3(), _up = new V3(0, 1, 0), _fw = new V3(0, 0, 1), _xx = new V3(1, 0, 0);
    // geometry authored along +Y (width on +X, curl towards +Z) -> placed with an explicit basis: Y = d, X = w (re-orthogonalised), Z = X x Y
    const place = (g, pos, d, w, zWant) => {
      _Y.copy(d).normalize(); _X.copy(w).addScaledVector(_Y, -w.dot(_Y)); if (_X.lengthSq() < 1e-8) _X.set(1, 0, 0).addScaledVector(_Y, -_Y.x); _X.normalize(); _Z.crossVectors(_X, _Y);
      if (zWant && _Z.dot(zWant) < 0) { _X.negate(); _Z.negate(); }
      _m4.makeBasis(_X, _Y, _Z); _m4.setPosition(pos[0], pos[1], pos[2]); g.applyMatrix4(_m4); return g;
    };
    const gradFn = (a, b) => { const A = new Col(a), B = new Col(b); return (t) => { const f = clamp(t); return [A.r + (B.r - A.r) * f, A.g + (B.g - A.g) * f, A.b + (B.b - A.b) * f]; }; };
    const paint = (g, r, gg, b) => { if (g.attributes.uv) g.deleteAttribute('uv'); const n = g.attributes.position.count, c = new Float32Array(n * 3); for (let i = 0; i < n; i++) { c[i * 3] = r; c[i * 3 + 1] = gg; c[i * 3 + 2] = b; } g.setAttribute('color', new THREE.BufferAttribute(c, 3)); return g; };
    const paintC = (g, c) => paint(g, c.r, c.g, c.b);
    const ellG = (cx, cy, cz, rx, ry, rz, seg = 14) => { const g = new THREE.SphereGeometry(1, seg, Math.round(seg * 0.75)); g.deleteAttribute('uv'); g.scale(rx, ry, rz); g.translate(cx, cy, cz); return g; };
    const _c1 = new Col(), _c2 = new Col(), _c3 = new Col();
    const mkRamp = (stops) => stops.map(([t, c]) => [t, new Col(c)]);
    const rampCol = (R, out, mx) => { let i = 0; while (i < R.length - 2 && mx > R[i + 1][0]) i++; const [a, ca] = R[i], [b, cb] = R[i + 1]; return out.copy(ca).lerp(cb, clamp((mx - a) / (b - a))); };
    // warm brown baby -> chocolate -> charcoal; face / chest: cream -> tan -> grey-tan -> ash
    const SKIN = mkRamp([[0, '#8b5a38'], [0.45, '#3f2c21'], [0.85, '#1d1816'], [1, '#121110']]);
    const BELLY = mkRamp([[0, 0xf4dfbc], [0.45, 0xb08d6c], [0.85, 0x6e6158], [1, 0x48403a]]);
    const FTIP = mkRamp([[0, '#c0905c'], [0.45, '#7d5c40'], [0.85, '#4d4540'], [1, '#3c3531']]);
    const furCols = (mx) => gradFn(rampCol(SKIN, _c1, mx).multiplyScalar(0.8), rampCol(FTIP, _c2, mx));
    const silverCol = gradFn('#3d4043', '#8e9296');
    const furM = mats.feat.clone(); furM.onBeforeCompile = mats.feat.onBeforeCompile; furM.customProgramCacheKey = mats.feat.customProgramCacheKey; furM.roughness = 0.95; furM.metalness = 0; furM.envMapIntensity = 0.15; furM.side = THREE.DoubleSide;   // matte pelt
    // one chunky fur tuft: a flat tapered wedge along +Y, tip flicking towards +Z (open root, always sunk into the body)
    const tuft = (L, W, curl, cf, th = 0.32) => tube((t) => [0, L * t, curl * L * t * t], (t) => W * 0.5 * Math.pow(1 - t, 0.6) * (0.6 + 0.4 * Math.min(1, t * 3)) + 1e-4, { rings: 3, sides: 5, aspect: th, ref: [1, 0, 0], color: cf });
    // results shared by two features that are rebuilt with the same growth value (chest half + spine half of the torso dressing)
    const shared = (fn) => { let lm = -9, val = null; return (Pm, m) => { if (m !== lm || !val) { val = fn(Pm, m); lm = m; } return val; }; };
    const TS = C.TR[1][1], TC = C.TR[2][1];        // rest heights of the spine / chest bones: torso points above the chest joint ride the chest bone
    const SPLIT = TC + 0.1;

    // ---------- ears: big round dish ears on the baby, small flat ape ears later ----------
    const earPiv = [];
    C.addFeature({ parent: nodes.head, memo: 0.02, build(Pm, m, g) {
      const r = apeOf(Pm).ear, mx = q(Pm.look.mix); earPiv.length = 0;
      const fc = rampCol(SKIN, new Col(), mx).multiplyScalar(0.95), ic = new Col('#f0b196').lerp(_c3.set('#4a3c37'), ramp(mx, 0.3, 1));
      for (const s of [-1, 1]) {
        const a = at('head', m, [s, 0.1, -0.1]);
        const o = paintC(ellG(s * r * 0.8, r * 0.1, 0, r, r * 1.06, r * 0.3, 14), fc), i = paintC(ellG(s * r * 0.78, r * 0.1, r * 0.2, r * 0.62, r * 0.68, r * 0.18, 12), ic);
        const piv = new THREE.Group(); piv.position.set(a.p[0] - s * r * 0.2, a.p[1], a.p[2]); piv.rotation.y = s * 0.35;
        piv.add(new THREE.Mesh(mergeGeos([o, i]), mats.feat)); g.add(piv); earPiv.push({ node: piv, s });
      }
    } });

    // ---------- head hair: baby quiff -> crest mane + sideburns ----------
    const CREST = [[0, 1, 0.3], [0, 1, 0], [0, 1, -0.3], [0, 0.9, -0.6], [0, 0.6, -0.9], [0, 0.25, -1]];
    const CHEEK = [[0.95, -0.3, 0.3], [1, -0.15, 0.0], [0.95, -0.42, -0.1], [0.85, -0.1, -0.5], [0.8, 0.2, -0.6]];
    const KNOT = [[0, 1, 0.5, 0.22], [0.4, 1, 0.1, 0.16], [-0.4, 1, 0.1, 0.16], [0.16, 1, -0.3, 0.14], [-0.16, 1, -0.3, 0.14]];
    let knot = null;
    C.addFeature({ parent: nodes.head, memo: 0.02, build(Pm, m, g) {
      const A = apeOf(Pm), cf = furCols(q(Pm.look.mix)), k0 = 1 - ramp(m, 0.5, 1.3), k1 = ramp(m, 0.5, 1.4) * A.fur, geos = [];
      knot = null;
      if (k0 > 0.04) {   // the quiff: five soft curls on the crown
        const a = at('head', m, [0, 1, 0.08]), kg = [];
        for (const [x, y, z, L] of KNOT) kg.push(place(tuft(L * k0, 0.15 * k0 + 0.01, 0.55, cf, 0.8), [x * 0.05, -0.03, z * 0.05], _d.set(x, y, z), _xx, _fw));
        knot = new THREE.Group(); knot.position.set(a.p[0], a.p[1], a.p[2]); knot.add(new THREE.Mesh(mergeGeos(kg), furM)); g.add(knot);
      }
      if (k1 > 0.04) {
        CREST.forEach((dir, i) => { for (const x of [-0.3, 0, 0.3]) {
          const a = at('head', m, [x, dir[1], dir[2]]), n = _n.set(a.n[0], a.n[1], a.n[2]), L = (x ? 0.1 : 0.15) * k1 * (0.8 + 0.4 * hsh(i * 3 + x * 10));
          geos.push(place(tuft(L, L * 1.2 + 0.02, 0, cf, 0.5), [a.p[0] - n.x * 0.03, a.p[1] - n.y * 0.03, a.p[2] - n.z * 0.03], _d.set(x * 1.4, 0.25, -0.75).addScaledVector(n, 0.9), _w.set(0, 0.3, -1)));
        } });
      }
      const kc = k1;   // sideburns
      for (const s of [-1, 1]) CHEEK.forEach((dir, i) => {
        const a = at('head', m, [s * dir[0], dir[1], dir[2]]), n = _n.set(a.n[0], a.n[1], a.n[2]), L = (0.17 + 0.06 * hsh(i + 20)) * kc;
        _f.set(s * 0.25, -1, -0.3); _f.addScaledVector(n, -_f.dot(n)).normalize(); _d.copy(_f).addScaledVector(n, 0.4); _w.crossVectors(n, _d);
        geos.push(place(tuft(L, L * 0.9 + 0.02, 0.3, cf), [a.p[0] - n.x * 0.03, a.p[1] - n.y * 0.03, a.p[2] - n.z * 0.03], _d, _w, n));
      });
      if (geos.length) g.add(new THREE.Mesh(mergeGeos(geos), furM));
    } });

    // ---------- hair cap: fur-coloured scalp with a widow's peak -> the pale, heart-shaped ape face mask ----------
    const CAPU = 16, CAPV = 5, CAPD = [];
    for (let i = 0; i <= CAPU; i++) { const ph = lerp(-1.75, 1.75, i / CAPU), aph = Math.abs(ph) * 57.3, t0 = (aph < 60 ? 24 + 14 * Math.sin(Math.PI * aph / 60) : lerp(24, -8, (aph - 60) / 40)) / 57.3;
      for (let j = 0; j <= CAPV; j++) { const th = lerp(t0, 1.35, j / CAPV); CAPD.push([r3(Math.sin(ph) * Math.cos(th)), r3(Math.sin(th)), r3(Math.cos(ph) * Math.cos(th))]); } }
    C.addFeature({ parent: nodes.head, memo: 0.02, build(Pm, m, g) {
      const n = CAPD.length, pos = new Float32Array(n * 3), col = new Float32Array(n * 3), idx = [], c = rampCol(SKIN, _c1, q(Pm.look.mix));
      for (let i = 0; i < n; i++) { const a = at('head', m, CAPD[i]); pos[i * 3] = a.p[0] + a.n[0] * 0.008; pos[i * 3 + 1] = a.p[1] + a.n[1] * 0.008; pos[i * 3 + 2] = a.p[2] + a.n[2] * 0.008; col[i * 3] = c.r; col[i * 3 + 1] = c.g; col[i * 3 + 2] = c.b; }
      for (let i = 0; i < CAPU; i++) for (let j = 0; j < CAPV; j++) { const a = i * (CAPV + 1) + j, b = a + 1, c2 = a + CAPV + 1, d = c2 + 1; idx.push(a, c2, b, b, c2, d); }
      const geo = new THREE.BufferGeometry(); geo.setAttribute('position', new THREE.BufferAttribute(pos, 3)); geo.setAttribute('color', new THREE.BufferAttribute(col, 3)); geo.setIndex(idx); geo.computeVertexNormals();
      g.add(new THREE.Mesh(geo, furM));
    } });

    // ---------- nose: a wide, flat, dark nose pad with two flared nostrils ----------
    C.addFeature({ parent: nodes.head, memo: 0.02, build(Pm, m, g) {
      const a = at('head', m, [0, -0.02, 1]), n = _n.set(a.n[0], a.n[1], a.n[2]).normalize(), k = Pm.head.snoutR / 0.25 * lerp(0.5, 1, ramp(m, 0.2, 1.6));
      const geos = [paint(ellG(0, 0, 0, 0.085 * k, 0.05 * k, 0.034 * k, 12), 0.03, 0.02, 0.018)];
      for (const s of [-1, 1]) { geos.push(paint(ellG(s * 0.06 * k, -0.012 * k, -0.004, 0.05 * k, 0.04 * k, 0.03 * k, 10), 0.03, 0.02, 0.018)); geos.push(paint(ellG(s * 0.046 * k, -0.02 * k, 0.022 * k, 0.024 * k, 0.017 * k, 0.014 * k, 8), 0.004, 0.003, 0.003)); }
      const geo = mergeGeos(geos); _d.copy(_up).addScaledVector(n, -n.y);
      g.add(new THREE.Mesh(place(geo, [a.p[0] - n.x * 0.012 * k, a.p[1] - n.y * 0.012 * k, a.p[2] - n.z * 0.012 * k], _d, _xx, n), mats.feat));
    } });

    // ---------- head blending: nape cap + jowl pads roll the flat y=ym clip shelf of the skull into a rounded form ----------
    C.addFeature({ parent: nodes.head, build(Pm, m, g) {
      const gm = ramp(m, 0.3, 2.0); if (gm < 0.04) return;
      const [sx, , sz] = Pm.head.skull, ym = Pm.head.ym, cz = Pm.head.cz, gk = ramp(m, 1.5, 3);
      const geos = [ellG(0, ym + 0.03, cz - sz * 0.45, sx * 0.78, 0.11, sz * 0.5, 16)];
      for (const s of [-1, 1]) geos.push(ellG(s * sx * 0.74, ym + 0.04, 0.08, 0.17 + 0.05 * gk, 0.12, 0.3, 14));
      g.add(new THREE.Mesh(mergeGeos(geos), mats.skin));
    } });

    // ---------- eyes: dark socket rims + amber halos (mature forms) ----------
    C.addFeature({ parent: nodes.head, build(Pm, m, g) {
      const gk = ramp(m, 0.8, 1.9); if (gk < 0.05) return;
      const geos = [];
      for (const e of C.eyes) {
        const r = e.g.scale.x, sink = 0.4 + 0.25 * clamp(m - 1, 0, 1), tg = new THREE.TorusGeometry(0.98, 0.075 + 0.05 * gk, 6, 20);
        paint(tg, 0.03, 0.022, 0.02); tg.translate(0, 0, sink * 0.62);
        _m4.compose(e.g.position, e.g.quaternion, _Z.set(r, r, r)); tg.applyMatrix4(_m4); geos.push(tg);
      }
      g.add(new THREE.Mesh(mergeGeos(geos), mats.feat));
    } });
    let haloTex = null;
    if (typeof document !== 'undefined') {
      const cv = document.createElement('canvas'); cv.width = cv.height = 128; const cx = cv.getContext('2d'), gr = cx.createRadialGradient(64, 64, 0, 64, 64, 64);
      gr.addColorStop(0, 'rgba(255,236,170,1)'); gr.addColorStop(0.18, 'rgba(255,190,90,0.75)'); gr.addColorStop(0.5, 'rgba(255,130,30,0.24)'); gr.addColorStop(1, 'rgba(255,100,0,0)');
      cx.fillStyle = gr; cx.fillRect(0, 0, 128, 128); haloTex = new THREE.CanvasTexture(cv); haloTex.colorSpace = THREE.SRGBColorSpace;
    }
    const eyeHaloM = new THREE.SpriteMaterial({ map: haloTex, color: new Col(1.0, 0.7, 0.25), transparent: true, opacity: 0, blending: THREE.AdditiveBlending, depthWrite: false });
    const eyeHalos = (C.eyes || []).map((e) => { const sp = new THREE.Sprite(eyeHaloM); sp.position.set(0, 0, 1.15); sp.scale.setScalar(5.0); sp.visible = false; e.g.add(sp); return sp; });
    const lidM = new THREE.MeshStandardMaterial({ color: 0x241c18, roughness: 0.85, metalness: 0.0 });
    (C.eyes || []).forEach((e) => { e.lid.material = lidM; });

    // ---------- canines: lower tusks flaring up outside the lip + upper fangs ----------
    const lipAt = (part, m, z) => { const i = Math.min(2, Math.floor(m)), f = m - i; return lerp(C.lip(part, i, z), C.lip(part, i + 1, z), f); };
    const frontAt = (part, m) => { const i = Math.min(2, Math.floor(m)), f = m - i; return lerp(C.frontZ(part, i), C.frontZ(part, i + 1), f); };
    C.addFeature({ parent: nodes.jaw, part: 'jaw', memo: 0.02, build(Pm, m, g) {
      const fg = apeOf(Pm).fang; if (fg < 0.05) return;
      const ym = Pm.head.ym, zF = frontAt('jaw', m), z = zF - 0.11, hw = Math.max(lipAt('jaw', m, z), lipAt('head', m, z) - 0.01), geos = [];
      for (const s of [-1, 1]) {
        geos.push(place(horn(0.05 + 0.23 * fg, 0.02 + 0.03 * fg, { curve: -0.28, rings: 8, sides: 6, col: ivory }), [s * (hw - 0.015), ym - 0.03, z], _d.set(s * 0.2, 1, 0.12), _xx, _fw));
        if (fg > 0.6) geos.push(place(horn(0.03 + 0.07 * fg, 0.014 + 0.012 * fg, { curve: -0.2, rings: 5, sides: 5, col: ivory }), [s * (lipAt('jaw', m, z - 0.13) - 0.02), ym - 0.02, z - 0.13], _d.set(s * 0.15, 1, 0.05), _xx, _fw));
      }
      g.add(new THREE.Mesh(mergeGeos(geos), mats.tooth));
    } });
    C.addFeature({ parent: nodes.head, memo: 0.02, build(Pm, m, g) {
      const fg = apeOf(Pm).fang; if (fg < 0.05) return;
      const ym = Pm.head.ym, zF = frontAt('head', m), z = zF - 0.2, hw = lipAt('head', m, z), geos = [];
      for (const s of [-1, 1]) geos.push(place(horn(0.05 + 0.13 * fg, 0.02 + 0.024 * fg, { curve: -0.2, rings: 7, sides: 6, col: ivory }), [s * (hw - 0.04), ym + 0.01, z], _d.set(s * 0.06, -1, 0.1), _xx, _fw));
      g.add(new THREE.Mesh(mergeGeos(geos), mats.tooth));
    } });

    // ---------- torso fur: a shingled mantle over shoulders and back (silver saddle on the adult) ----------
    const sph = (ph, th) => [r3(Math.sin(ph) * Math.cos(th)), r3(Math.sin(th)), r3(-Math.cos(ph) * Math.cos(th))];
    const FURD = [];
    { let id = 0; const rows = 9; for (let r = 0; r < rows; r++) { const th0 = lerp(1.15, -0.4, r / (rows - 1)), nc = r === 0 ? 6 : (r % 2 ? 11 : 10), span = r === 0 ? 1.3 : 1.88;
      for (let c = 0; c < nc; c++) { const ph = lerp(-span, span, c / (nc - 1)) + (hsh(id) - 0.5) * 0.12, th = th0 + (hsh(id + 50) - 0.5) * 0.2; FURD.push({ dir: sph(ph, th), ph, th, id }); id++; } } }
    const split = (out, geo, y) => (y > SPLIT ? out.chest : out.spine).push(geo);
    const posT = (a, n, sink) => { const y = a.p[1]; return [a.p[0] - n.x * sink, y - (y > SPLIT ? TC : TS) - n.y * sink, a.p[2] - n.z * sink]; };
    const furGeo = shared((Pm, m) => {
      const A = apeOf(Pm), fur = A.fur, out = { chest: [], spine: [] }; if (fur < 0.05) return out;
      const dark = furCols(q(Pm.look.mix));
      for (const f of FURD) {
        const a = at('torso', m, f.dir), n = _n.set(a.n[0], a.n[1], a.n[2]).normalize(), aph = Math.abs(f.ph), sg = Math.sin(f.ph), cs = Math.cos(f.ph);
        const shl = ramp(aph, 1.0, 1.7) * ramp(f.th, -0.1, 0.4), mid = 1 - ramp(aph, 0.3, 0.75);
        const k = fur * (0.75 + 0.5 * hsh(f.id + 9)) * (1 + 0.35 * shl) * (1 - 0.6 * A.armor * mid), L = 0.36 * k, W = 0.3 * k + 0.03;
        _f.set(0.35 * sg, -1, -0.3 * Math.max(0, cs)); _f.addScaledVector(n, -_f.dot(n)).normalize(); _d.copy(_f).addScaledVector(n, 0.32); _w.crossVectors(n, _d);
        const sv = A.silver * (1 - ramp(aph, 0.9, 1.5)) * (1 - ramp(f.th, 0.4, 0.85));
        const cf = sv < 0.03 ? dark : (t) => { const c = dark(t), s2 = silverCol(t); return [lerp(c[0], s2[0], sv), lerp(c[1], s2[1], sv), lerp(c[2], s2[2], sv)]; };
        split(out, place(tuft(L, W, 0.35, cf), posT(a, n, 0.04), _d, _w, n), a.p[1]);
      }
      return out;
    });
    C.addFeature({ parent: nodes.spine, memo: 0.02, build(Pm, m, g) { const o = furGeo(Pm, m).spine; if (o.length) g.add(new THREE.Mesh(mergeGeos(o), furM)); } });
    C.addFeature({ parent: nodes.chest, memo: 0.02, build(Pm, m, g) { const o = furGeo(Pm, m).chest; if (o.length) g.add(new THREE.Mesh(mergeGeos(o), furM)); } });

    // ---------- titan armour: bone / rock slabs down the spine, flanking spikes, pauldron spikes, ember vents ----------
    const emberM = new THREE.MeshBasicMaterial({ color: new Col(1.5, 0.6, 0.08) });
    const ROW0 = [1.25, 1.0, 0.75, 0.5, 0.25, 0.0, -0.22], SIDE = [[0.5, 1.0], [0.5, 0.68], [0.5, 0.36], [0.5, 0.06], [1.0, 0.72], [1.0, 0.42], [1.0, 0.12]], PAUL = [[1.55, 0.55, 1.0], [1.22, 0.82, 0.8], [1.9, 0.42, 0.72]];
    const armGeo = shared((Pm, m) => {
      const ak = apeOf(Pm).armor, out = { chest: [], spine: [] }, glow = { chest: [], spine: [] }; if (ak < 0.05) return { out, glow };
      ROW0.forEach((th, i) => {
        const u = i / (ROW0.length - 1), a = at('torso', m, sph(0, th)), n = _n.set(a.n[0], a.n[1], a.n[2]).normalize(), h = ak * (0.2 + 0.74 * Math.sin(Math.PI * (0.16 + 0.72 * u))), w = h * 0.72;
        split(out, place(blade(w, h, w * 0.5, { curve: 0.32, rings: 5, sides: 6, col: plateCol }), posT(a, n, 0.05), _d.set(0, 0.25, -0.2).addScaledVector(n, 1), _xx, _w.set(0, 1, 0.3)), a.p[1]);
        if (i < ROW0.length - 1) { const b = at('torso', m, sph(0, (th + ROW0[i + 1]) * 0.5)), bn = _f.set(b.n[0], b.n[1], b.n[2]).normalize(), e = ellG(0, 0, 0, 0.16 * ak + 0.02, 0.1 * ak + 0.02, 0.035 * ak + 0.006, 8); _d.copy(_up).addScaledVector(bn, -bn.y); split(glow, place(e, posT(b, bn, -0.004), _d, _xx, bn), b.p[1]); }
      });
      for (const s of [-1, 1]) {
        SIDE.forEach(([ph, th], i) => {
          const a = at('torso', m, sph(s * ph, th)), n = _n.set(a.n[0], a.n[1], a.n[2]).normalize(), L = ak * (0.5 - 0.06 * (i % 4)) * (ph > 0.8 ? 0.8 : 1);
          split(out, place(horn(L, L * 0.2 + 0.01, { curve: 0.3, rings: 6, sides: 6, col: plateCol }), posT(a, n, 0.04), _d.set(s * 0.4, 0.3, -0.3).addScaledVector(n, 1), _xx, _w.set(0, -1, -0.3)), a.p[1]);
        });
        PAUL.forEach(([ph, th, k]) => {
          const a = at('torso', m, sph(s * ph, th)), n = _n.set(a.n[0], a.n[1], a.n[2]).normalize(), L = ak * 0.66 * k;
          split(out, place(horn(L, L * 0.23 + 0.012, { curve: 0.28, rings: 7, sides: 7, col: hornCol }), posT(a, n, 0.05), _d.set(s * 0.55, 0.6, -0.2).addScaledVector(n, 0.8), _xx, _w.set(0, -0.3, -1)), a.p[1]);
        });
      }
      return { out, glow };
    });
    for (const [node, key] of [[nodes.spine, 'spine'], [nodes.chest, 'chest']]) C.addFeature({ parent: node, memo: 0.02, build(Pm, m, g) {
      const r = armGeo(Pm, m); if (r.out[key].length) g.add(new THREE.Mesh(mergeGeos(r.out[key]), mats.plate)); if (r.glow[key].length) g.add(new THREE.Mesh(mergeGeos(r.glow[key]), emberM));
    } });
    // bone crown on the sagittal crest + brow-end nubs
    C.addFeature({ parent: nodes.head, memo: 0.02, build(Pm, m, g) {
      const ak = apeOf(Pm).armor; if (ak < 0.05) return; const geos = [];
      [[0, 1, -0.1, 0.8], [0, 0.85, -0.55, 1], [0, 0.5, -0.95, 0.8]].forEach(([x, y, z, k]) => {
        const a = at('head', m, [x, y, z]), n = _n.set(a.n[0], a.n[1], a.n[2]).normalize(), h = ak * 0.26 * k, w = h * 0.7;
        geos.push(place(blade(w, h, w * 0.5, { curve: 0.3, rings: 5, sides: 6, col: plateCol }), [a.p[0] - n.x * 0.04, a.p[1] - n.y * 0.04, a.p[2] - n.z * 0.04], _d.set(0, 0.2, -0.5).addScaledVector(n, 1), _xx, _w.set(0, 1, 0.3)));
      });
      for (const s of [-1, 1]) { const a = at('head', m, [s * 0.66, 0.5, 0.5]), n = _n.set(a.n[0], a.n[1], a.n[2]).normalize(), L = ak * 0.2;
        geos.push(place(horn(L, L * 0.26 + 0.008, { curve: 0.3, rings: 6, sides: 6, col: hornCol }), [a.p[0] - n.x * 0.03, a.p[1] - n.y * 0.03, a.p[2] - n.z * 0.03], _d.set(s * 0.6, 0.7, -0.5).addScaledVector(n, 0.4), _xx, _w.set(0, -0.2, -1))); }
      g.add(new THREE.Mesh(mergeGeos(geos), mats.plate));
    } });

    // ---------- arms: deltoid ball, shaggy upper-arm + forearm fur, titan bracers (slabs, spikes, ember slit) ----------
    const armRad = (Ar, s) => { const t = clamp(s / (Ar.l1 + Ar.l2)); return Ar.r * (1.15 - 0.45 * t) * (t > 0.9 ? 0.75 + 0.25 * (1 - t) / 0.1 : 1); };
    const armFeat = (bone, s, upper) => C.addFeature({ parent: bone, memo: 0.02, build(Pm, m, g) {
      const A = apeOf(Pm), fur = A.fur, ak = A.armor, Ar = Pm.arms, seg = upper ? Ar.l1 : Ar.l2, s0 = upper ? 0 : Ar.l1, geos = [], cf = furCols(q(Pm.look.mix));
      if (upper && A.ik > 0.05) g.add(new THREE.Mesh(ellG(0, -0.02, 0, Ar.r * 1.22 * A.ik, Ar.r * 1.2 * A.ik, Ar.r * 1.22 * A.ik, 14), mats.skin));
      const rad = (ang) => _n.set(s * Math.cos(ang), 0, -Math.sin(ang));
      if (fur > 0.05) {
        const rows = upper ? 3 : 4, nA = 6, fk = fur * Math.sqrt(Ar.r / 0.3);
        for (let r = 0; r < rows; r++) for (let c = 0; c < nA; c++) {
          const id = r * 7 + c + (upper ? 40 : 0), ang = lerp(-0.2, 2.4, c / (nA - 1)) + (hsh(id) - 0.5) * 0.3 + (r % 2) * 0.25, y = seg * (upper ? 0.08 + 0.27 * r : 0.04 + 0.21 * r), rr = armRad(Ar, s0 + y) * 0.86, n = rad(ang);
          const L = fk * (upper ? 0.3 : 0.34) * (0.8 + 0.4 * hsh(id + 5));
          _d.set(n.x * 0.24, -1, n.z * 0.24); _w.crossVectors(n, _d);
          geos.push(place(tuft(L, L * 0.85 + 0.02, 0.35, cf), [n.x * rr, -y, n.z * rr], _d, _w, n));
        }
      }
      if (geos.length) g.add(new THREE.Mesh(mergeGeos(geos), furM));
      if (!upper && ak > 0.05) {
        const pg = [], rock = _c1.set(plateCol[0]).lerp(_c3.set(plateCol[1]), 0.22).clone(), ang = 0.75;
        for (const yk of [0.3, 0.64]) { const y = seg * yk, rr = armRad(Ar, s0 + y), n = rad(ang), e = paintC(ellG(0, 0, 0, rr * 0.78, seg * 0.2, rr * 0.3 * (0.4 + 0.6 * ak), 10), rock);
          pg.push(place(e, [n.x * rr * 0.9, -y, n.z * rr * 0.9], _up, _w.set(-n.z, 0, n.x), n)); }
        [0.16, 0.46, 0.76].forEach((yk, i) => { const y = seg * yk, rr = armRad(Ar, s0 + y), n = rad(ang), L = ak * (0.36 - 0.06 * i);
          pg.push(place(horn(L, L * 0.22 + 0.01, { curve: 0.22, rings: 6, sides: 6, col: hornCol }), [n.x * rr * 0.8, -y, n.z * rr * 0.8], _d.set(n.x, 0.55, n.z), _xx, _up)); });
        { const L = ak * 0.42; pg.push(place(horn(L, L * 0.22 + 0.01, { curve: 0.25, rings: 6, sides: 6, col: hornCol }), [s * Ar.r * 0.2, 0.02, -Ar.r * 0.6], _d.set(s * 0.3, 0.55, -1), _xx, _up)); }
        g.add(new THREE.Mesh(mergeGeos(pg), mats.plate));
        if (ak > 0.5) { const y = seg * 0.47, rr = armRad(Ar, s0 + y), n = rad(ang), e = ellG(0, 0, 0, rr * 0.6, 0.03, rr * 0.2, 8); g.add(new THREE.Mesh(place(e, [n.x * rr * 0.93, -y, n.z * rr * 0.93], _up, _w.set(-n.z, 0, n.x), n), emberM)); }
      }
    } });
    armFeat(P.armL.sh, 1, true); armFeat(P.armR.sh, -1, true); armFeat(P.armL.el, 1, false); armFeat(P.armR.el, -1, false);

    // ---------- scars: glowing claw slashes across the chest and the back of one shoulder, one over the brow / cheek ----------
    const surfLine = (part, m, dA, dB, N, rad, lift, yOff) => {
      const pts = [];
      for (let i = 0; i <= N; i++) { const f = i / N, a = at(part, m, [r3(lerp(dA[0], dB[0], f)), r3(lerp(dA[1], dB[1], f)), r3(lerp(dA[2], dB[2], f))]); pts.push([a.p[0] + a.n[0] * lift, a.p[1] - yOff + a.n[1] * lift, a.p[2] + a.n[2] * lift]); }
      return tube((t) => { const x = Math.min(N - 1e-6, t * N), i = Math.floor(x), f = x - i, a = pts[i], b = pts[i + 1]; return [lerp(a[0], b[0], f), lerp(a[1], b[1], f), lerp(a[2], b[2], f)]; }, (t) => rad * Math.pow(Math.sin(Math.PI * clamp(t, 0.03, 0.97)), 0.6) + 5e-4, { rings: N * 2, sides: 5 });
    };
    const SLASH = [[[0.7, 0.75, 0.5], [0.0, 0.38, 1.0]], [[0.8, 0.6, 0.5], [0.12, 0.28, 1.0]], [[0.55, 0.9, 0.5], [-0.12, 0.5, 1.0]],
      [[-0.95, 0.62, -0.2], [-0.4, 0.34, -0.9]], [[-0.9, 0.78, -0.3], [-0.3, 0.5, -0.9]], [[-1.0, 0.46, -0.1], [-0.5, 0.2, -0.9]]];
    C.addFeature({ parent: nodes.chest, memo: 0.02, build(Pm, m, g) {
      const sc = apeOf(Pm).scar; if (sc < 0.05) return;
      g.add(new THREE.Mesh(mergeGeos(SLASH.map(([a, b], i) => surfLine('torso', m, a, b, 6, (0.03 - 0.004 * (i % 3)) * (0.4 + 0.6 * sc), 0.006, TC))), emberM));
    } });
    C.addFeature({ parent: nodes.head, memo: 0.02, build(Pm, m, g) {
      const sc = apeOf(Pm).scar; if (sc < 0.5) return;
      g.add(new THREE.Mesh(mergeGeos([surfLine('head', m, [0.16, 0.85, 0.6], [0.32, 0.42, 0.9], 4, 0.016 * sc, 0.004, 0), surfLine('head', m, [0.42, -0.04, 0.92], [0.52, -0.4, 0.75], 4, 0.014 * sc, 0.004, 0)]), emberM));
    } });

    // ---------- animation: colours, knuckle-walk posture (hip tilt, bowed legs, arm IK), chest-beat roar, embers ----------
    let handMesh = null;
    const ARMS = [[P.armL, Math.PI, 1], [P.armR, 0, -1]], LEGS = [[P.legL, 1], [P.legR, -1]];
    C.updates.push((M, st, dt, Pm) => {
      const A = apeOf(Pm), mx = Pm.look.mix, mm = M.m, t = st.t, p = P;
      rampCol(SKIN, C.U.uSkinA.value, mx); rampCol(BELLY, C.U.uSkinB.value, mx);
      lidM.color.copy(C.U.uSkinA.value).multiplyScalar(0.8);
      C.U.uBelly.value = lerp(1, 0.82, ramp(mx, 0.2, 0.9)); C.U.uRimI.value = Math.min(C.U.uRimI.value, lerp(0.8, 0.34, mx));   // dark pelt: the roar must not bleach it amber
      const roar = st.roar || 0, down = st.down || 0, air = st.air || 0, wnd = st.wind || 0, amp = clamp(st.speedN || 0, 0, 1.2), cute = Pm.cute, idle = 1 - clamp(amp * 2);
      // pelvis pitched forward (legs / feet / head compensate), bowed legs
      const tilt = A.tilt * (1 - down) * (1 - 0.6 * roar) * (1 - 0.5 * air), bow = A.bow * (1 - down);
      p.hips.rotation.x += tilt; p.neck.rotation.x -= tilt * 0.5; p.head.rotation.x -= tilt * 0.4;
      for (let i = 0; i < 2; i++) { const leg = LEGS[i][0], sd = LEGS[i][1]; leg.thigh.rotation.x -= tilt; leg.thigh.rotation.z = sd * bow; leg.knee.rotation.z = -sd * bow * 1.4; leg.ankle.rotation.z = sd * bow * 0.4; }
      // arms: fists planted on the ground under the shoulders, stepping with the stride
      const w = A.ik * (1 - roar) * (1 - air) * (1 - down) * (1 - wnd);
      if (!handMesh) handMesh = p.armL.hand.children.find((c) => c.isMesh && c.userData.body) || null;
      const hs = handMesh ? handMesh.scale.y : 1.5;
      if (w > 0.001) {
        const a0 = p.hips.rotation.x, a1 = a0 + p.spine.rotation.x, a2 = a1 + p.chest.rotation.x, sp = p.armL.sh.position;
        const sy = p.hips.position.y + 0.30 * Math.cos(a0) + 0.55 * Math.cos(a1) + sp.y * Math.cos(a2) - sp.z * Math.sin(a2);
        for (let i = 0; i < 2; i++) {
          const arm = ARMS[i][0], ps = Math.sin(st.phase + ARMS[i][1]), pc = Math.cos(st.phase + ARMS[i][1]), cz = Math.cos(arm.sh.rotation.z), L1 = Pm.arms.l1 * cz, L2 = Pm.arms.l2 * cz;
          const dy = hs * 0.2 + Math.max(0, -pc) * 0.22 * amp - sy, dz = 0.14 - ps * 0.32 * amp * Pm.pose.swing;
          const th = Math.atan2(-dz, -dy), d = clamp(Math.hypot(dy, dz), Math.abs(L1 - L2) + 0.02, L1 + L2 - 0.004);
          const al = Math.acos(clamp((L1 * L1 + d * d - L2 * L2) / (2 * L1 * d), -1, 1)), ga = Math.acos(clamp((L1 * L1 + L2 * L2 - d * d) / (2 * L1 * L2), -1, 1));
          const b1 = th + al, e = ga - Math.PI;
          arm.sh.rotation.x = lerp(arm.sh.rotation.x, b1 - a2, w); arm.el.rotation.x = lerp(arm.el.rotation.x, e, w); arm.hand.rotation.x = w * (0.12 - (b1 + e));
        }
      } else { p.armL.hand.rotation.x = 0; p.armR.hand.rotation.x = 0; }
      // roar = chest beat: fists folded onto the chest, drumming alternately
      const beat = roar * ramp(mm, 0.6, 1.4) * (1 - down);
      for (let i = 0; i < 2; i++) {
        const arm = ARMS[i][0], sd = ARMS[i][2]; arm.sh.rotation.y = -sd * beat * 1.0;
        if (beat > 0.001) { arm.sh.rotation.x += beat * 0.55; arm.sh.rotation.z -= sd * beat * 0.3; arm.el.rotation.x -= beat * (1.15 + 0.35 * Math.sin(t * 17 + sd * 1.6)); }
      }
      // embers / eyes
      const gl = 0.5 + 0.5 * Math.sin(t * 2.6), fl = Math.sin(t * 11.3) * Math.sin(t * 7.1), k = 0.8 + 0.3 * gl + 0.1 * fl + (st.breath || 0) * 1.0 + roar * 0.8 + (st.charge || 0) * 0.6;
      emberM.color.setRGB(1.5 * k, 0.6 * k, 0.08 * k);
      const eg = ramp(mm, 1.4, 2.8); eyeHaloM.opacity = eg * (0.58 + 0.2 * gl + roar * 0.4 + (st.breath || 0) * 0.3); for (let i = 0; i < eyeHalos.length; i++) eyeHalos[i].visible = eg > 0.02;
      // baby: ear flicks + bouncing quiff
      for (let i = 0; i < earPiv.length; i++) { const e = earPiv[i]; e.node.rotation.z = e.s * (Math.sin(t * 2.3 + e.s) * 0.07 * cute + Math.pow(Math.max(0, Math.sin(t * 0.9 + e.s * 1.3)), 24) * 0.3 * (0.3 + 0.7 * cute)); }
      if (knot) { knot.rotation.x = Math.sin(t * 5.5) * 0.1 * idle - amp * 0.25; knot.rotation.z = Math.sin(t * 3.1) * 0.08; }
    });
  },
};
