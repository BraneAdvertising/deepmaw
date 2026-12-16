import * as THREE from 'three';
import { F } from '../monsterGeo.js';

// SKRITCH - Scourge of the Undercity. Giant mouse -> plague-rat titan.
// Squeaklet: soft grey baby mouse, huge round pink-lined ears, bead eyes, pink nose on a tiny pointed muzzle, whiskers, two buck teeth, long thin pink tail.
// Plague Titan: gaunt hunched near-black rat, ragged notched ears, exposed chisel incisors + fangs, toxic-green eyes, glowing pustules between bony
// spine spikes and matted fur, long ringed naked tail ending in a spiked bone club.
const clamp = (v, a = 0, b = 1) => Math.max(a, Math.min(b, v));
const ramp = (v, a, b) => { const t = clamp((v - a) / (b - a)); return t * t * (3 - 2 * t); };
const lerp = (a, b, t) => a + (b - a) * t;

export default {
  id: 'skritch', name: 'SKRITCH', title: 'Scourge of the Undercity', ui: '#b6ff3a',
  forms: ['Squeaklet', 'Gutter Runt', 'Skritch', 'Plague Titan'],
  colors: {
    // hide / belly in-betweens are driven by 4-stop ramps in C.updates (soft grey -> dirty grey-brown -> near black)
    skinCute: '#8e8ea2', bellyCute: 0xffd3d9, skin: '#17120f', belly: 0x3a2b28, glow: '#b6ff3a', glowHex: 0xb6ff3a, eyeCute: 0x1c0f0c, eye: 0x86d81a, blush: 0xff8fa8, rimCute: '#fff0f3',
    plate: ['#4a3c30', '#d9cfae'], horn: ['#5a4a38', '#efe6c4'], tongue: 0xd9627a, mouth: 0x5a1420,
  },
  skin: { cells: 11, crack: 0.1, veins: 0.2, tile: 0.9, style: 'hide', pat: 0.55, patC: [0.62, 0.55, 0.5], gloss: 0.05, bumpH: [0.014, 0.0045, 0.002] },   /* mangy hide */
  keys: [
    { // 0 Squeaklet: baby mouse - round head, tiny pointed muzzle, bead eyes, thin curly tail
      head: { s: 1.5, skull: [0.47, 0.45, 0.46], snoutL: 0.1, snoutR: 0.165, snoutH: 0.85, taper: 0.6, cheek: 0.19, nose: 0.0, jawD: 0.1, jawW: 0.8, tilt: -0.02 },
      torso: { belly: 0.3 },
      tail: { l: 1.55, r0: 0.085, r1: 0.03, curl: 0.5 },
      eye: { size: 2.0, dir: [0.56, 0.1, 0.83], hl: 1.25 },
      tooth: { size: -0.82, show: 7 }, claw: { size: 0.25 }, plate: { size: 0 },
      look: { glow: 0.0, bump: 0.15, rim: 0.12 },
      ear: { R: 0.31, tall: 1.0, torn: 0.0, ax: 0.7, ay: 0.72, az: -0.05, out: 0.55, back: 0.08 },
      inc: { L: 0.075, w: 0.03, tint: 0.0 }, whisk: { L: 0.36 }, tailPose: { droop: 0.0, lift: 0.1 },
    },
    { // 1 Gutter Runt: scrappy sewer rat - long pointed snout, torn ears, first chisel incisors, hunched, whip tail
      head: { s: 1.22, skull: [0.42, 0.40, 0.5], snoutL: 0.42, snoutR: 0.2, snoutH: 0.74, taper: 0.5, cheek: 0.12, brow: 0.3, fore: 0.1, jawM: 0.15, nose: 0.0, jawD: 0.14, jawW: 0.82, tilt: 0.1 },
      torso: { waist: 0.54, chest: 0.68, back: 1.0, belly: 0.08, sh: 0.3 },
      arms: { r: 0.14, x: 0.66, hand: 1.25 }, legs: { r1: 0.33 }, neck: { l: 0.12, r: 0.3 },
      tail: { l: 2.5, r0: 0.13, r1: 0.028, curl: 0.2 },
      pose: { lean: 0.28, hunch: 0.6 },
      eye: { size: 1.3, dir: [0.56, 0.2, 0.8], lid: 0.25, tilt: 0.25, slit: 0.4, hl: 0.5, glow: 0.8 },
      tooth: { size: -0.82, show: 7 }, claw: { size: 0.8 }, plate: { size: 0 },
      look: { mix: 0.45, glow: 0.1, bump: 0.6, rim: 0.1 }, cute: 0.25,
      ear: { R: 0.33, tall: 1.0, torn: 0.45, ax: 0.78, ay: 0.62, az: -0.2, out: 0.8, back: 0.25 },
      inc: { L: 0.2, w: 0.042, tint: 0.8 }, whisk: { L: 0.5 }, tailPose: { droop: 0.55, lift: 0.2 },
    },
    { // 2 Skritch: hulking mutant rat - heavy humped shoulders, fangs, fur spikes, first boils, bone barb on the tail
      head: { s: 1.34, skull: [0.46, 0.40, 0.56], snoutL: 0.62, snoutR: 0.225, snoutH: 0.7, taper: 0.48, cheek: 0.1, brow: 0.7, fore: 0.3, jawM: 0.45, nose: 0.0, jawD: 0.17, jawW: 0.84, tilt: 0.16 },
      torso: { waist: 0.68, chest: 1.02, back: 1.8, belly: 0.05, sh: 0.52, hip: 0.56 },
      arms: { r: 0.24, x: 0.99, hand: 1.6 }, legs: { r1: 0.48, x: 0.5 }, neck: { l: 0.18, r: 0.4 },
      tail: { l: 3.3, r0: 0.2, r1: 0.035, curl: 0.1 },
      pose: { lean: 0.42, hunch: 1.0 },
      eye: { size: 1.0, dir: [0.56, 0.24, 0.8], lid: 0.55, tilt: 0.5, slit: 0.8, glow: 1.4 },
      tooth: { size: -0.82, show: 7 }, claw: { size: 1.2 }, plate: { size: 0 },
      look: { mix: 0.8, glow: 0.3, bump: 0.9, rim: 0.09 },
      ear: { R: 0.35, tall: 1.02, torn: 0.8, ax: 0.8, ay: 0.58, az: -0.28, out: 0.95, back: 0.4 },
      inc: { L: 0.3, w: 0.046, tint: 1.0 }, whisk: { L: 0.5 }, tailPose: { droop: 0.7, lift: 0.28 },
    },
    { // 3 Plague Titan: gaunt, hunched, sinewy arms, bone spikes, glowing pustules, spiked bone club
      head: { s: 1.5, skull: [0.47, 0.39, 0.6], snoutL: 0.8, snoutR: 0.23, snoutH: 0.66, taper: 0.45, cheek: 0.07, brow: 1.05, fore: 0.45, jawM: 0.6, nose: 0.0, jawD: 0.19, jawW: 0.86, tilt: 0.2 },
      torso: { h: 1.26, waist: 0.46, chest: 0.94, back: 2.6, belly: 0.0, sh: 0.5, hip: 0.5 },
      arms: { l1: 0.86, l2: 0.84, r: 0.2, x: 0.92, hand: 2.2 }, legs: { l1: 0.7, l2: 0.62, r1: 0.42, r2: 0.22, x: 0.5, foot: 1.8 }, neck: { l: 0.16, r: 0.36 },
      tail: { l: 3.9, r0: 0.25, r1: 0.05, curl: 0.05 },
      pose: { lean: 0.62, hunch: 1.3 },
      eye: { size: 1.05, dir: [0.56, 0.26, 0.8], lid: 0.66, tilt: 0.65, slit: 1.0, glow: 2.0 },
      tooth: { size: -0.82, show: 7 }, claw: { size: 1.6 }, plate: { size: 0 },
      look: { mix: 1.0, glow: 0.6, bump: 1.0, rim: 0.09 },
      ear: { R: 0.37, tall: 1.05, torn: 1.0, ax: 0.8, ay: 0.55, az: -0.3, out: 1.0, back: 0.5 },
      inc: { L: 0.42, w: 0.052, tint: 1.0 }, whisk: { L: 0.46 }, tailPose: { droop: 0.8, lift: 0.36 },
    },
  ],
  horns: [],

  // extra head volume: a bridge that rolls the skull dome into the long muzzle (one wedge-shaped rat head) + gaunt cheekbones on the mature forms
  headExtra(h) {
    const s = clamp((h.snoutL - 0.14) / 0.4);
    if (s < 0.05) return () => 9;
    const [sx, , sz] = h.skull, R = h.snoutR, L = h.snoutL, z0 = h.cz + sz * 0.42, yS = h.ym + 0.05 + R * h.snoutH, b = clamp(h.brow, 0, 1.2);
    return F.union(0.08,
      F.ell(0, yS + R * h.snoutH * 0.55, z0 + 0.04 + L * 0.3, R * 0.62, 0.05 + R * h.snoutH * 0.45, 0.16 + L * 0.42),
      F.ell(sx * 0.8, h.ym + 0.2, 0.22, 0.04 + 0.03 * b, 0.045 + 0.02 * b, 0.2 + 0.08 * b));
  },

  features(C) {
    const { THREE, Geo, mats, nodes, at } = C, { tube, mergeGeos } = Geo;
    const V3 = THREE.Vector3, M4 = THREE.Matrix4, Col = THREE.Color, PI = Math.PI;
    // features may opt into `memo`: when m moved less than `memo` since the last build the previous meshes are re-attached instead of regenerated
    const addF0 = C.addFeature;
    C.addFeature = (f) => {
      if (f.memo) { const b = f.build, tol = f.memo; let last = -9, kids = null; f.build = function (Pm, m, g, C2) { if (kids && Math.abs(m - last) < tol) { for (let i = 0; i < kids.length; i++) g.add(kids[i]); return; } b.call(this, Pm, m, g, C2); last = m; kids = g.children.slice(); }; }
      return addF0(f);
    };
    const DEF = { ear: { R: 0.32, tall: 1, torn: 0.5, ax: 0.75, ay: 0.65, az: -0.15, out: 0.8, back: 0.25 }, inc: { L: 0.2, w: 0.045, tint: 1 }, whisk: { L: 0.45 }, tailPose: { droop: 0.4, lift: 0.12 } };

    // ---------- helpers ----------
    const _X = new V3(), _Y = new V3(), _Z = new V3(), _m4 = new M4(), _d = new V3(), _w = new V3(), _n = new V3();
    // geometry authored along +Y (width on +X) -> placed with an explicit basis: Y = d, X = w (re-orthogonalised), Z = X x Y
    const place = (g, pos, d, w) => {
      _Y.copy(d).normalize(); _X.copy(w).addScaledVector(_Y, -w.dot(_Y)).normalize(); _Z.crossVectors(_X, _Y);
      _m4.makeBasis(_X, _Y, _Z); _m4.setPosition(pos[0], pos[1], pos[2]); g.applyMatrix4(_m4); return g;
    };
    const gradFn = (a, b) => { const A = new Col(a), B = new Col(b); return (t) => { const f = clamp(t); return [A.r + (B.r - A.r) * f, A.g + (B.g - A.g) * f, A.b + (B.b - A.b) * f]; }; };
    const paint = (g, r, gg, b) => { g.deleteAttribute('uv'); const n = g.attributes.position.count, c = new Float32Array(n * 3); for (let i = 0; i < n; i++) { c[i * 3] = r; c[i * 3 + 1] = gg; c[i * 3 + 2] = b; } g.setAttribute('color', new THREE.BufferAttribute(c, 3)); return g; };
    const ellG = (cx, cy, cz, rx, ry, rz, seg = 12) => { const g = new THREE.SphereGeometry(1, seg, Math.round(seg * 0.75)); g.deleteAttribute('uv'); g.scale(rx, ry, rz); g.translate(cx, cy, cz); return g; };
    // rootless spike / matted fur lock (root is buried in the hide, so no start cap): +Y long, bends in local Z (`curve`) / X (`sweep`)
    const spike = (L, r, cf, o = {}) => { const cv = o.curve ?? -0.3, sw = o.sweep ?? 0, tp = o.taper ?? 1; return tube((t) => [sw * L * t * t, L * t, cv * L * t * t], (t) => r * Math.pow(1 - t, tp) + 1e-4, { rings: o.rings || 4, sides: o.sides || 5, aspect: o.aspect ?? 1, ref: [1, 0, 0], color: cf }); };
    const hexOf = (c) => '#' + c.getHexString();
    const mkStops = (arr) => arr.map(([t, c]) => [t, new Col(c)]);
    const stops = (S, out, mx) => { let i = 0; while (i < S.length - 2 && mx > S[i + 1][0]) i++; const [a, ca] = S[i], [b, cb] = S[i + 1]; return out.copy(ca).lerp(cb, clamp((mx - a) / (b - a))); };
    const SKIN = mkStops([[0, '#8e8ea2'], [0.45, '#4a4038'], [0.8, '#2b231e'], [1, '#191310']]);
    const BELLY = mkStops([[0, '#ffd3d9'], [0.45, '#8f7868'], [0.8, '#57443d'], [1, '#3a2a27']]);
    const NAKED = mkStops([[0, '#ffb1c1'], [0.45, '#d6a4a2'], [0.8, '#a98a86'], [1, '#927a76']]);     // tail / hands / feet
    const EARIN = mkStops([[0, '#ff9db4'], [0.45, '#b97a76'], [0.8, '#6d4743'], [1, '#4c2f2b']]);
    const NOSE = mkStops([[0, '#ff7f9f'], [0.45, '#d06a7c'], [0.8, '#7c3d46'], [1, '#4a2228']]);
    const _c1 = new Col(), _c2 = new Col(), _c3 = new Col();
    const furGrad = (mx) => gradFn(hexOf(stops(SKIN, _c1, mx).multiplyScalar(0.62)), hexOf(stops(SKIN, _c2, mx).lerp(_c3.set('#9c8c76'), 0.5)));
    const boneGrad = gradFn('#3c2f24', '#efe5c2');
    // per-form surface anchors whose direction depends on the form's own proportions (C.at needs one fixed direction for all forms)
    const perForm = (fn) => { const A = C.KEYS.map((K, k) => fn(K, k)); return (m) => { const i = Math.min(2, Math.floor(m)), f = m - i, a = A[i], b = A[i + 1]; return { p: [lerp(a.p[0], b.p[0], f), lerp(a.p[1], b.p[1], f), lerp(a.p[2], b.p[2], f)], n: [lerp(a.n[0], b.n[0], f), lerp(a.n[1], b.n[1], f), lerp(a.n[2], b.n[2], f)] }; }; };
    const sgeo = (h) => { const sz = h.skull[2], R = h.snoutR, z0 = h.cz + sz * 0.42, z1 = z0 + 0.14 + h.snoutL + R * 0.8, yS = h.ym + 0.05 + R * h.snoutH, rt = R * (h.taper ?? 0.8); return { z0, z1, yS, rt, R, H: h.snoutH }; };
    const hsurf = (k, P) => { const h = C.KEYS[k].head; return C.surf('head', k, [P[0], P[1] - (h.cy + 0.04), P[2] - (h.cz + 0.02)]); };
    const lipAt = (part, m, z) => { const i = Math.min(2, Math.floor(m)), f = m - i; return lerp(C.lip(part, i, z), C.lip(part, i + 1, z), f); };
    const frontAt = (part, m) => { const i = Math.min(2, Math.floor(m)), f = m - i; return lerp(C.frontZ(part, i), C.frontZ(part, i + 1), f); };

    // ---------- ears: big cupped discs, pink inside; the rim gets notched / torn with age ----------
    const NOTCH = [[[1.9, 0.56, 0.13], [0.85, 0.3, 0.24], [2.8, 0.22, 0.1]], [[1.22, 0.52, 0.13], [2.3, 0.32, 0.24], [0.38, 0.22, 0.1]]];   // [angle, depth, half-width] of the V-shaped tears
    const earGeo = (E, side, fur, inner) => {
      const g = new THREE.SphereGeometry(1, 64, 8); g.deleteAttribute('uv'); g.rotateX(PI / 2);
      const P = g.attributes.position, n = P.count, col = new Float32Array(n * 3), R = E.R, tall = E.tall, torn = E.torn, nt = NOTCH[side > 0 ? 0 : 1];
      for (let i = 0; i < n; i++) {
        const x = P.getX(i), y = P.getY(i), z = P.getZ(i), rr = Math.hypot(x, y), th = Math.atan2(y, x);
        let w = 1 - torn * 0.07 * Math.abs(Math.sin(th * 6.5 + side * 0.7)) * (0.5 + 0.5 * Math.sin(th * 3.1 + 1));
        for (let q = 0; q < nt.length; q++) w -= torn * nt[q][1] * Math.max(0, 1 - Math.abs(th - nt[q][0]) / nt[q][2]);
        const wk = Math.min(1, w / Math.max(rr, 1e-3)), nar = 0.5 + 0.5 * ramp(y, -1.0, -0.15), pt = 1 + 0.08 * torn * Math.max(0, y) * Math.max(0, y);
        P.setXYZ(i, x * R * wk * nar, (0.78 + y * wk * pt) * R * tall, z * 0.036 - 0.17 * R * (1 - rr * rr));
        const k = z > 0.05 ? ramp(rr, 1.0, 0.74) : 0;
        col[i * 3] = lerp(fur.r, inner.r, k); col[i * 3 + 1] = lerp(fur.g, inner.g, k); col[i * 3 + 2] = lerp(fur.b, inner.b, k);
      }
      g.setAttribute('color', new THREE.BufferAttribute(col, 3)); g.computeVertexNormals(); return g;
    };
    const earAt = perForm((K, k) => C.surf('head', k, [(K.ear || DEF.ear).ax, (K.ear || DEF.ear).ay, (K.ear || DEF.ear).az]));
    const ears = C.addFeature({ parent: nodes.head, build(Pm, m, g) {
      const E = Pm.ear || DEF.ear, mx = Pm.look.mix, a = earAt(m);
      const inner = stops(EARIN, _c2, mx), fur = stops(SKIN, _c1, mx).lerp(inner, 0.4);
      ears.pivots.length = 0;
      for (const s of [-1, 1]) {
        const piv = new THREE.Group(); piv.position.set(s * (a.p[0] - a.n[0] * 0.04), a.p[1] - a.n[1] * 0.04, a.p[2] - a.n[2] * 0.04);
        _Y.set(s * E.out, 1, -E.back).normalize(); _d.set(s * 0.35, 0.0, 1); _X.crossVectors(_Y, _d).normalize(); _Z.crossVectors(_X, _Y);
        piv.quaternion.setFromRotationMatrix(_m4.makeBasis(_X, _Y, _Z));
        piv.add(new THREE.Mesh(earGeo(E, s, fur, inner), mats.feat)); g.add(piv);
        ears.pivots.push({ node: piv, base: piv.quaternion.clone(), side: s, ph: s > 0 ? 0 : 2.1 });
      }
    } });
    ears.pivots = [];

    // ---------- muzzle: pink nose at the snout tip + whiskers (own pivot so it can sniff / twitch) ----------
    const noseAt = perForm((K, k) => { const s = sgeo(K.head); return hsurf(k, [0, s.yS - 0.02 + s.rt * s.H * 0.3, s.z1 + s.rt]); });
    const padAt = perForm((K, k) => { const s = sgeo(K.head); return hsurf(k, [s.rt * 0.95, s.yS - 0.02 - s.rt * s.H * 0.25, s.z1 - s.rt * 0.15]); });
    const muzzle = C.addFeature({ parent: nodes.head, build(Pm, m, g) {
      const a = noseAt(m), wp = padAt(m), mx = Pm.look.mix, grp = new THREE.Group(); grp.position.set(a.p[0], a.p[1], a.p[2]);
      const rn = 0.052 + 0.007 * m, nc = stops(NOSE, _c1, mx), ng = ellG(0, rn * 0.1, -rn * 0.3, rn * 1.2, rn * 0.85, rn, 12); paint(ng, nc.r, nc.g, nc.b);
      const geos = [ng], Lw = (Pm.whisk || DEF.whisk).L, wc = gradFn(mx < 0.3 ? '#8a8490' : '#3a302a', mx < 0.3 ? '#ffffff' : '#d8d0c0'), ragged = ramp(m, 1.5, 3);
      for (const s of [-1, 1]) for (let k = 0; k < 4; k++) {
        const ang = -0.42 + 0.3 * k, len = Lw * (1 - 0.1 * Math.abs(k - 1.5)) * (1 - ragged * 0.45 * ((k + (s > 0 ? 1 : 0)) % 2));
        const rx = s * wp.p[0] - a.p[0], ry = wp.p[1] - a.p[1] + (k - 1.5) * 0.02, rz = wp.p[2] - a.p[2] - 0.012 * k, ca = Math.cos(ang), sa = Math.sin(ang);
        geos.push(tube((t) => [rx + s * len * t * ca * (0.94 - 0.1 * t), ry + len * t * sa - 0.2 * len * t * t, rz + len * t * (0.12 - 0.5 * t)], (t) => 0.0085 * (1 - t) + 0.002, { rings: 6, sides: 4, capStart: true, color: wc }));
      }
      grp.add(new THREE.Mesh(mergeGeos(geos), mats.feat)); g.add(grp); muzzle.node = grp;
    } });

    // ---------- head fur: a cute cowlick (baby) -> ragged matted mane down the back of the skull ----------
    C.addFeature({ parent: nodes.head, memo: 0.02, build(Pm, m, g) {
      const mx = Pm.look.mix, geos = [], cf = furGrad(mx), ck = 1 - ramp(m, 0.5, 1.3), mk = ramp(m, 0.6, 2.4);
      if (ck > 0.05) { const a = at('head', m, [0, 1, 0.12]); for (const k of [-1, 0, 1]) geos.push(place(spike(0.13 * ck * (1 - 0.25 * Math.abs(k)), 0.022, cf, { curve: 0.55, rings: 5 }), [a.p[0] + k * 0.02, a.p[1] - 0.015, a.p[2]], _d.set(k * 0.4, 1, 0.05), _w.set(1, 0, 0))); }
      if (mk > 0.05) for (const x of [0, 0.34, -0.34]) for (let i = 0; i < 5; i++) {
        const u = i / 4, a = at('head', m, [x, 0.9 - 0.75 * u, -0.3 - 0.8 * u]), h = (0.07 + 0.2 * mk) * (0.7 + 0.5 * Math.sin(PI * (0.15 + 0.7 * u))) * (x ? 0.72 : 1);
        for (const k of [-1, 1]) geos.push(place(spike(h * (k > 0 ? 1 : 0.75), h * 0.2 + 0.012, cf, { curve: -0.35, aspect: 0.55 }), [a.p[0] - a.n[0] * 0.03, a.p[1] - a.n[1] * 0.03, a.p[2] - a.n[2] * 0.03], _d.set(Math.sign(x) * 0.35 + k * 0.28, 0.75, -0.7).addScaledVector(_n.set(a.n[0], a.n[1], a.n[2]), 0.5), _w.set(1, 0, 0)));
      }
      if (mk > 0.05) for (const s of [-1, 1]) for (const [y, z, k] of [[-0.02, -0.12, 1], [-0.22, 0.02, 0.8], [0.2, -0.3, 0.8]]) {
        const a = at('head', m, [s, y, z]), h = (0.06 + 0.2 * mk) * k;
        for (const q of [-1, 1]) geos.push(place(spike(h * (q > 0 ? 1 : 0.8), h * 0.2 + 0.012, cf, { curve: 0.3 * s, aspect: 0.55 }), [a.p[0] - a.n[0] * 0.03, a.p[1] - a.n[1] * 0.03, a.p[2] - a.n[2] * 0.03], _d.set(s * 0.6, q * 0.22 - 0.1, -0.75).addScaledVector(_n.set(a.n[0], a.n[1], a.n[2]), 0.4), _w.set(0, 1, 0)));
      }
      if (geos.length) g.add(new THREE.Mesh(mergeGeos(geos), mats.feat));
    } });

    // ---------- chisel incisors (+ fangs behind the gap on the mature forms) ----------
    const incAt = perForm((K, k) => { const s = sgeo(K.head), I = K.inc || DEF.inc; return hsurf(k, [I.w * 1.02, s.yS - 0.02 - s.rt * s.H * 0.8, s.z1 + s.rt * 0.5]); });
    // snout underside anchors for the upper fang row (5 samples from behind the incisors back to the cheek)
    const FANG_U = [0.7, 0.56, 0.44, 0.32];
    const fangAt = FANG_U.map((u) => perForm((K, k) => { const s = sgeo(K.head), z = lerp(s.z0, s.z1, u), r = lerp(s.R, s.rt, u); return hsurf(k, [r * 0.8, s.yS - 0.02 * u - r * s.H * 0.72, z]); }));
    const chisel = (L, w, cf, curve) => tube((t) => [0, -L * t, curve * L * t * t], (t) => w * (t < 0.8 ? 1 - 0.1 * t : 0.92 - 1.6 * (t - 0.8)), { rings: 8, sides: 8, aspect: 0.5, ref: [1, 0, 0], capStart: true, capEnd: true, capRings: 2, color: cf });
    C.addFeature({ parent: nodes.head, memo: 0.01, build(Pm, m, g) {
      const I = Pm.inc || DEF.inc, a = incAt(m), zJ = frontAt('jaw', m), geos = [], tint = I.tint;
      const cf = gradFn(hexOf(_c1.set('#ffffff').lerp(_c3.set('#b9681c'), tint)), hexOf(_c2.set('#ffffff').lerp(_c3.set('#fff0c4'), tint)));
      const th = I.w * 0.62, z = Math.max(a.p[2] - th * 0.3, zJ + th * 0.75), y0 = a.p[1] + 0.03;
      for (const s of [-1, 1]) { const gg = chisel(I.L + 0.03, I.w, cf, -0.16 * tint); gg.translate(s * I.w * 1.04, y0, z); geos.push(gg); }
      const gm = ramp(m, 1.1, 2.7);
      if (gm > 0.04) {
        const fc = gradFn('#a8935a', '#fff6d8'), sab = ramp(m, 1.8, 3);
        fangAt.forEach((fa, j) => { const q = fa(m), L = (0.05 + 0.13 * gm) * (j === 0 ? 1 + 1.2 * sab : 1 - 0.1 * j), r = (0.014 + 0.014 * gm) * (j === 0 ? 1 + 0.5 * sab : 1);
          for (const s of [-1, 1]) geos.push(place(spike(L + 0.03, r, fc, { curve: -0.2, rings: 5, sides: 5 }), [s * q.p[0], q.p[1] + 0.03, q.p[2]], _d.set(s * 0.1, -1, 0.06), _w.set(s, 0, 0))); });
      }
      g.add(new THREE.Mesh(mergeGeos(geos), mats.tooth));
    } });
    C.addFeature({ parent: nodes.jaw, part: 'jaw', memo: 0.01, build(Pm, m, g) {
      const gi = ramp(m, 0.5, 1.2); if (gi < 0.04) return;
      const I = Pm.inc || DEF.inc, ym = Pm.head.ym, zJ = frontAt('jaw', m), geos = [], cf = gradFn('#c9741a', '#fff0c4'), fc = gradFn('#a8935a', '#fff6d8');
      const Lj = Math.min(0.5 * I.L, 0.17) * gi, wj = I.w * 0.78;
      for (const s of [-1, 1]) { const gg = chisel(Lj + 0.03, wj, cf, 0.1); gg.rotateZ(PI); gg.translate(s * wj * 1.04, ym - 0.03, zJ - wj * 0.9); geos.push(gg); }
      const gm = ramp(m, 1.1, 2.7);
      if (gm > 0.04) for (const s of [-1, 1]) for (let j = 0; j < 4; j++) {
        const z = lerp(zJ - 0.42, 0.22, j / 3), hh = lipAt('jaw', m, z) - 0.05; if (hh < 0.03) continue;
        geos.push(place(spike((0.05 + 0.1 * gm) * (j === 0 ? 1.5 : 1 - 0.08 * j), 0.013 + 0.012 * gm, fc, { curve: -0.2, rings: 5, sides: 5 }), [s * hh, ym - 0.01, z], _d.set(-s * 0.15, 1, 0.12), _w.set(s, 0, 0)));
      }
      g.add(new THREE.Mesh(mergeGeos(geos), mats.tooth));
    } });

    // ---------- eyes: sunken dark sockets + toxic halos on the mature forms ----------
    C.addFeature({ parent: nodes.head, build(Pm, m, g) {
      const gk = ramp(m, 1.4, 2.2); if (gk < 0.05) return;
      const geos = [];
      for (const e of C.eyes) {
        const r = e.g.scale.x, sink = 0.4 + 0.25 * clamp(m - 1, 0, 1), tg = new THREE.TorusGeometry(0.98, 0.08 + 0.05 * gk, 6, 20);
        paint(tg, 0.05, 0.03, 0.03); tg.translate(0, 0, sink * 0.62);
        _m4.compose(e.g.position, e.g.quaternion, _Z.set(r, r, r)); tg.applyMatrix4(_m4); geos.push(tg);
      }
      g.add(new THREE.Mesh(mergeGeos(geos), mats.feat));
    } });
    let haloTex = null;
    if (typeof document !== 'undefined') {
      const cv = document.createElement('canvas'); cv.width = cv.height = 128; const cx = cv.getContext('2d'), gr = cx.createRadialGradient(64, 64, 0, 64, 64, 64);
      gr.addColorStop(0, 'rgba(235,255,170,1)'); gr.addColorStop(0.2, 'rgba(190,255,90,0.7)'); gr.addColorStop(0.5, 'rgba(140,230,30,0.22)'); gr.addColorStop(1, 'rgba(110,200,0,0)');
      cx.fillStyle = gr; cx.fillRect(0, 0, 128, 128); haloTex = new THREE.CanvasTexture(cv); haloTex.colorSpace = THREE.SRGBColorSpace;
    }
    const eyeHaloM = new THREE.SpriteMaterial({ map: haloTex, color: new Col(0.75, 1.0, 0.25), transparent: true, opacity: 0, blending: THREE.AdditiveBlending, depthWrite: false });
    const eyeHalos = (C.eyes || []).map((e) => { const sp = new THREE.Sprite(eyeHaloM); sp.position.set(0, 0, 1.15); sp.scale.setScalar(4.0); sp.visible = false; e.g.add(sp); return sp; });
    const lidM = new THREE.MeshStandardMaterial({ color: 0x302622, roughness: 0.85, metalness: 0.0 });
    (C.eyes || []).forEach((e) => { e.lid.material = lidM; });

    // ---------- back: matted fur locks -> bony spine spikes, with glowing pustules between them ----------
    // (upper-back items ride the chest bone, lower-back items the spine bone, so the hunch keeps them seated)
    const boilM = new THREE.MeshBasicMaterial({ color: new Col(1, 1, 1), vertexColors: true });
    const BOILS = [[0.5, 0.75, -0.55, 1.5, 1.0], [-0.42, 0.42, -0.85, 1.7, 0.85], [-0.8, 0.6, -0.35, 1.9, 1.1], [0.85, 0.45, -0.3, 2.0, 0.9], [-0.65, 0.05, -0.75, 2.1, 1.0], [0.35, 0.1, -1.0, 2.2, 0.9],
      [-0.3, 0.85, -0.45, 2.3, 0.75], [0.6, -0.1, -0.8, 2.4, 0.8], [0.95, 0.2, 0.15, 2.5, 0.7], [0.2, 0.6, -0.8, 2.5, 0.65], [-0.95, 0.3, 0.2, 2.6, 0.65], [-0.75, -0.25, -0.5, 2.6, 0.8]];
    const SPLIT = 0.86;
    const boilGeo = (r, px, py, pz, n, list, craters) => {
      _Z.copy(n).normalize(); _X.set(0, 1, 0).cross(_Z); if (_X.lengthSq() < 1e-4) _X.set(1, 0, 0); _X.normalize(); _Y.crossVectors(_Z, _X);
      const sg = new THREE.SphereGeometry(1, 8, 6); sg.deleteAttribute('uv'); sg.rotateX(PI / 2);
      const P = sg.attributes.position, c = new Float32Array(P.count * 3); for (let i = 0; i < P.count; i++) { const k = clamp(P.getZ(i)); c[i * 3] = lerp(0.2, 0.78, k * k); c[i * 3 + 1] = lerp(0.6, 1.0, k); c[i * 3 + 2] = lerp(0.02, 0.16, k * k); }
      sg.setAttribute('color', new THREE.BufferAttribute(c, 3)); sg.scale(r, r, r * 0.8);
      _m4.makeBasis(_X, _Y, _Z); _m4.setPosition(px + _Z.x * r * 0.1, py + _Z.y * r * 0.1, pz + _Z.z * r * 0.1); sg.applyMatrix4(_m4); list.push(sg);
      const tg = new THREE.TorusGeometry(r * 1.06, r * 0.3, 5, 10); paint(tg, 0.16, 0.05, 0.05); _m4.setPosition(px, py, pz); tg.applyMatrix4(_m4); craters.push(tg);
    };
    const buildBack = (sel) => function (Pm, m, g) {
      if (m < 0.35) return;
      const TY = C.TR[sel ? 2 : 1][1], mx = Pm.look.mix, geos = [], glows = [], cf = furGrad(mx);
      const fk = ramp(m, 0.3, 1.0), bk = ramp(m, 1.7, 2.9), hk = clamp(m / 3), sideK = ramp(m, 1.2, 2.0), outK = ramp(m, 2.0, 2.8);
      const mine = (a) => (a.p[1] >= SPLIT) === !!sel;
      const lock = (a, h, dx, lean, cnt) => {
        _n.set(a.n[0], a.n[1], a.n[2]);
        for (let k = 0; k < cnt; k++) { const kk = cnt === 1 ? 0 : k / (cnt - 1) * 2 - 1, hh = h * (1 - 0.28 * Math.abs(kk)) * (0.85 + 0.3 * ((k * 7 + Math.round(a.p[1] * 31)) % 3) / 2);
          geos.push(place(spike(hh, hh * 0.2 + 0.014, cf, { curve: -0.38, aspect: 0.55 }), [a.p[0] - _n.x * 0.03, a.p[1] - TY - _n.y * 0.03, a.p[2] - _n.z * 0.03], _d.set(dx * lean + kk * 0.32, 0.55, -0.8).addScaledVector(_n, 0.7), _w.set(1, 0, 0.15 * dx))); }
      };
      // centre row
      const nC = 9;
      for (let i = 0; i < nC; i++) {
        const u = i / (nC - 1), a = at('torso', m, [0, 0.95 - 1.4 * u, -0.3 - 0.7 * u]); if (!mine(a)) continue;
        const prof = 0.5 + 0.5 * Math.sin(PI * (0.12 + 0.78 * u));
        lock(a, (0.2 + 0.34 * hk) * prof * fk, 0, 0, m > 1.3 ? 3 : 2);
        if (bk > 0.04) { _n.set(a.n[0], a.n[1], a.n[2]); const h = (0.28 + 1.0 * bk) * (0.45 + 0.55 * Math.sin(PI * (0.08 + 0.75 * u))) * Math.sqrt(bk);
          geos.push(place(spike(h, 0.04 + 0.055 * bk, boneGrad, { curve: -0.22, rings: 7, sides: 6, taper: 0.9 }), [a.p[0] - _n.x * 0.05, a.p[1] - TY - _n.y * 0.05, a.p[2] - _n.z * 0.05], _d.set((i % 2 ? 0.12 : -0.12), 0.75, -0.5).addScaledVector(_n, 0.8), _w.set(1, 0, 0))); }
      }
      // flank rows (adult) and outer rows (titan)
      const rows = []; if (sideK > 0.05) rows.push([0.45, sideK, 7], [-0.45, sideK, 7]); if (outK > 0.05) rows.push([0.85, 0.8 * outK, 5], [-0.85, 0.8 * outK, 5]);
      for (const [x, k, cnt] of rows) for (let i = 0; i < cnt; i++) {
        const u = i / (cnt - 1), a = at('torso', m, [x * (1 + 0.3 * u), 0.95 - 1.4 * u, -0.35 - 0.65 * u]); if (!mine(a)) continue;
        lock(a, (0.16 + 0.34 * hk) * (0.55 + 0.45 * Math.sin(PI * (0.12 + 0.78 * u))) * k, Math.sign(x), 0.45, 2);
      }
      // shoulder ruffs
      if (sideK > 0.05) for (const s of [-1, 1]) for (const [y, z, k] of [[0.5, -0.12, 1], [0.34, -0.5, 0.8]]) { const a = at('torso', m, [s, y, z]); if (!mine(a)) continue; lock(a, (0.12 + 0.3 * hk) * k * sideK, s, 0.9, 3); }
      // bone spurs bursting out of the titan's shoulders
      if (bk > 0.3) for (const s of [-1, 1]) for (const [y, z, k] of [[0.56, -0.28, 1], [0.4, -0.62, 0.7]]) {
        const a = at('torso', m, [s, y, z]); if (!mine(a)) continue; _n.set(a.n[0], a.n[1], a.n[2]);
        geos.push(place(spike(0.62 * k * bk, 0.07 * Math.sqrt(k) * bk, boneGrad, { curve: -0.2, rings: 7, sides: 6, taper: 0.9 }), [a.p[0] - _n.x * 0.05, a.p[1] - TY - _n.y * 0.05, a.p[2] - _n.z * 0.05], _d.set(s * 0.8, 0.65, -0.45).addScaledVector(_n, 0.4), _w.set(1, 0, 0)));
      }
      // pustules
      for (const [x, y, z, thr, sz] of BOILS) {
        const k = ramp(m, thr - 0.3, thr + 0.4); if (k < 0.05) continue;
        const a = at('torso', m, [x, y, z]); if (!mine(a)) continue;
        const r = (0.07 + 0.075 * ramp(m, 2, 3)) * sz * k; _n.set(a.n[0], a.n[1], a.n[2]).normalize();
        const px = a.p[0], py = a.p[1] - TY, pz = a.p[2];
        boilGeo(r, px - _n.x * r * 0.2, py - _n.y * r * 0.2, pz - _n.z * r * 0.2, _n, glows, geos);
        if (sz >= 0.85) { _n.set(a.n[0], a.n[1], a.n[2]).normalize(); _w.set(0.3, 0.8, 0.5).cross(_n).normalize(); const r2 = r * 0.55, o = r * 1.7; boilGeo(r2, px + _w.x * o - _n.x * r2 * 0.4, py + _w.y * o - _n.y * r2 * 0.4, pz + _w.z * o - _n.z * r2 * 0.4, _n.set(a.n[0], a.n[1], a.n[2]).addScaledVector(_w, 0.25), glows, geos); }
      }
      if (geos.length) g.add(new THREE.Mesh(mergeGeos(geos), mats.feat));
      if (glows.length) g.add(new THREE.Mesh(mergeGeos(glows), boilM));
    };
    C.addFeature({ parent: nodes.spine, memo: 0.02, build: buildBack(0) });
    C.addFeature({ parent: nodes.chest, memo: 0.02, build: buildBack(1) });

    // elbow tufts (scrappy matted fur behind the forearms)
    [C.parts.armL.el, C.parts.armR.el].forEach((el) => {
      C.addFeature({ parent: el, memo: 0.02, build(Pm, m, g) {
        const gs = ramp(m, 0.6, 2.2); if (gs < 0.05) return;
        const r = Pm.arms.r, cf = furGrad(Pm.look.mix), geos = [];
        for (const k of [-1, 0, 1]) geos.push(place(spike((0.1 + 0.2 * gs) * (1 - 0.25 * Math.abs(k)), 0.02 + 0.03 * gs, cf, { curve: -0.3, aspect: 0.55 }), [k * r * 0.3, -0.04, -r * 0.7], _d.set(k * 0.3, 0.25, -1), _w.set(1, 0, 0)));
        g.add(new THREE.Mesh(mergeGeos(geos), mats.feat));
      } });
    });

    // ---------- naked skin (tail, hands, feet): pink clone of the hide material; the tail also gets scaly rings ----------
    const tailBones = C.parts.tail, TN = tailBones.length;
    const nkA = { value: new Col('#ffb1c1') }, nkB = { value: new Col('#ffc4cf') }, nkBelly = { value: 0.5 }, nkGlow = { value: 0 }, nkBump = { value: 0.3 }, flipU = { value: 1 };
    const mkNaked = (ring, flip) => {
      const sm = mats.skin, m2 = sm.clone(), obc = sm.onBeforeCompile, uR = { value: ring };
      m2.onBeforeCompile = (sh, r) => {
        obc.call(sm, sh, r); sh.uniforms.uSkinA = nkA; sh.uniforms.uSkinB = nkB; sh.uniforms.uBelly = nkBelly; sh.uniforms.uGlowAmt = nkGlow; sh.uniforms.uBump = nkBump; sh.uniforms.uSkFlip = flip; sh.uniforms.uSkRing = uR;
        sh.vertexShader = 'uniform float uSkFlip;\n' + sh.vertexShader.replace('vON = objectNormal;', 'vON = objectNormal * uSkFlip;');
        sh.fragmentShader = 'uniform float uSkRing;\n' + sh.fragmentShader.replace('diffuseColor.rgb = hideC;', 'diffuseColor.rgb = hideC * ( 1.0 - uSkRing * 0.34 * smoothstep( 0.3, 0.95, sin( vOP.z * 52.0 ) ) );');
      };
      m2.customProgramCacheKey = () => 'sk-naked-v1'; m2.roughness = 0.62; m2.metalness = 0.0; m2.envMapIntensity = 0.4; return m2;
    };
    let tailMesh = null, nakedDone = false; const tailMat = mkNaked(1, flipU), pawMat = mkNaked(0, { value: 1 }); tailMat.side = THREE.DoubleSide;
    const fixTail = () => {
      if (!C.parts.tailRoot) return;
      if (!tailMesh) {
        let r = C.parts.tailRoot; while (r.parent) r = r.parent;
        r.traverse((o) => { if (!tailMesh && o.isSkinnedMesh && o.skeleton && o.skeleton.bones[0] === C.parts.tailRoot && o.material && !Array.isArray(o.material)) tailMesh = o; });
        if (!tailMesh) return; tailMesh.material = tailMat;
      }
      // works whichever way the engine winds the tail tube: belly-mask normal is flipped only when the stored normals point inwards
      const P = tailMesh.geometry.attributes.position, N = tailMesh.geometry.attributes.normal; if (!P || !N) return;
      let sum = 0; for (let k = 0; k < P.count; k += 3) sum += N.getX(k) * P.getX(k) + N.getY(k) * P.getY(k);
      flipU.value = sum < 0 ? -1 : 1;
    };
    const fixPaws = () => {
      nakedDone = true;
      for (const b of [C.parts.armL && C.parts.armL.hand, C.parts.armR && C.parts.armR.hand, C.parts.legL && C.parts.legL.ankle, C.parts.legR && C.parts.legR.ankle]) {
        if (!b) continue; for (const o of b.children) if (o.isMesh && !o.isSkinnedMesh && o.userData.body && o.material === mats.skin) o.material = pawMat;
      }
    };

    // tail hardware: swept bone spurs along the top (adult+), a bone barb that grows into a spiked club at the tip
    tailBones.forEach((bone, i) => {
      C.addFeature({ parent: bone, memo: 0.02, build(Pm, m, g) {
        if (i === 0) fixTail();
        const T = C.tailInfo(Pm), s0 = i / TN, last = i === TN - 1, geos = [], bk = ramp(m, 1.5, 2.9), ck = ramp(m, 1.4, 3.0);
        if (bk > 0.05 && i >= 1) for (const f of [0.25, 0.75]) {
          const s = s0 + f / TN, r = T.radius(s), h = (0.05 + 0.22 * bk) * (1 - 0.5 * s) * Math.sqrt(bk);
          geos.push(place(spike(h, 0.02 + 0.03 * bk * (1 - 0.5 * s), boneGrad, { curve: -0.25, rings: 5, sides: 5 }), [0, r * 0.7, -f * T.seg], _d.set(0, 1, -0.5), _w.set(1, 0, 0)));
        }
        if (last && ck > 0.05) {
          const rc = 0.035 + 0.2 * ck, zc = -T.seg - rc * 0.25, Ls = rc * (1.1 + 0.7 * ck), rs = rc * 0.3;
          const kn = ellG(0, 0, zc, rc * 0.92, rc * 0.86, rc * 1.2, 12); paint(kn, 0.3, 0.24, 0.17); geos.push(kn);
          const k2 = ellG(0, 0, zc + rc * 1.25, rc * 0.52, rc * 0.5, rc * 0.6, 10); paint(k2, 0.24, 0.19, 0.14); geos.push(k2);
          const so = { curve: 0, rings: 6, sides: 6, taper: 0.9 };
          for (let k = 0; k < 6; k++) { const a = k / 6 * PI * 2 + 0.52, ca = Math.cos(a), sa = Math.sin(a); geos.push(place(spike(Ls, rs, boneGrad, so), [ca * rc * 0.55, sa * rc * 0.5, zc + rc * 0.15], _d.set(ca, sa, 0.12), _w.set(0, 0, 1))); }
          for (let k = 0; k < 4; k++) { const a = k / 4 * PI * 2 + 0.2, ca = Math.cos(a), sa = Math.sin(a); geos.push(place(spike(Ls * 0.85, rs * 0.9, boneGrad, so), [ca * rc * 0.4, sa * rc * 0.4, zc - rc * 0.6], _d.set(ca, sa, -0.9), _w.set(-sa, ca, 0))); }
          geos.push(place(spike(Ls * 1.15, rs, boneGrad, so), [0, 0, zc - rc * 0.8], _d.set(0, 0, -1), _w.set(1, 0, 0)));
        }
        if (geos.length) g.add(new THREE.Mesh(mergeGeos(geos), mats.feat));
      } });
    });

    // ---------- animation ----------
    const _q = new THREE.Quaternion(), _e = new THREE.Euler();
    C.updates.push((M, st, dt, Pm) => {
      const mx = Pm.look.mix, mm = M.m, t = st.t, cute = Pm.cute, roar = st.roar || 0, breath = st.breath || 0, spd = st.speedN || 0;
      if (!nakedDone) { fixPaws(); fixTail(); }
      // palette ramps (no muddy mid-tones): hide, belly, naked skin, lids
      stops(SKIN, C.U.uSkinA.value, mx); stops(BELLY, C.U.uSkinB.value, mx);
      stops(NAKED, nkA.value, mx); nkB.value.copy(nkA.value).multiplyScalar(1.1); nkBump.value = 0.25 + 0.5 * mx; nkGlow.value = C.U.uGlowAmt.value * 0.25 * ramp(mm, 2, 3);
      lidM.color.copy(C.U.uSkinA.value).multiplyScalar(0.8);
      C.U.uRimI.value = Math.min(C.U.uRimI.value, lerp(1.0, 0.2, mx)); C.U.uBelly.value = lerp(0.62, 1.0, clamp(mx * 2.2));     // the roar must not bleach the dark hide
      // ears: idle flicks, pinned back when running / roaring
      for (let i = 0, pv = ears.pivots; i < pv.length; i++) {
        const p = pv[i], fl = Math.pow(Math.max(0, Math.sin(t * 0.83 + p.ph)), 28);
        _e.set(-spd * 0.22 - roar * 0.45 + fl * 0.3 + Math.sin(t * 1.4 + p.ph) * 0.025, 0, -p.side * (fl * 0.22 + roar * 0.25 + cute * 0.05 * Math.sin(t * 2.1 + p.ph)));
        p.node.quaternion.copy(p.base).multiply(_q.setFromEuler(_e));
      }
      // nose + whiskers: sniffing twitch
      if (muzzle.node) { const sn = Math.sin(t * 9.5) * (0.5 + 0.5 * Math.sin(t * 0.9)); muzzle.node.rotation.z = sn * (0.03 + 0.05 * cute); muzzle.node.rotation.x = Math.sin(t * 7.3) * 0.02 - roar * 0.12; }
      // pustules + eye halos: sickly pulse, flaring on roar / breath
      const gl = 0.5 + 0.5 * Math.sin(t * 2.6), k = 0.78 + 0.3 * gl + breath * 0.6 + roar * 0.45 + 0.12 * Math.sin(t * 11) * spd; boilM.color.setRGB(k, k, k * 0.9);
      const eg = ramp(mm, 1.4, 2.8); eyeHaloM.opacity = eg * (0.42 + 0.18 * gl + roar * 0.35 + breath * 0.3); for (let i = 0; i < eyeHalos.length; i++) eyeHalos[i].visible = eg > 0.02;
      // tail: drags low then sweeps up (club raised), whips on a roar
      const TP = Pm.tailPose || DEF.tailPose, tl = tailBones;
      tl[0].rotation.x -= TP.droop;
      for (let i = 1; i < TN; i++) { tl[i].rotation.x += (i === 1 ? -0.3 : i <= 5 ? 0.3 : 0) * TP.droop + TP.lift * (i >= 5 ? 1 : 0.1) + cute * (i >= 5 ? 0.16 : 0); tl[i].rotation.y += Math.sin(t * 9 - i * 0.8) * 0.1 * roar * (i / TN); }
    });
  },
};
