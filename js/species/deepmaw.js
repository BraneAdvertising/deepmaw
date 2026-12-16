import * as THREE from 'three';
import { F } from '../monsterGeo.js';

// DEEPMAW - Spawn of the Trench. Abyssal anglerfish + axolotl.
// Mawlet: pastel teal axolotl baby, soft pink feathery gill-fronds, a tiny glowing lure, huge glossy eyes.
// Abyssal Titan: hulking dark-teal horror, a long burning lure arching over the snout, razor cyan frill-blades,
// swept horns, a heavy layered-fang underbite jaw, shoulder pauldrons and bioluminescent photophores.
const clamp = (v, a = 0, b = 1) => Math.max(a, Math.min(b, v));
const ramp = (v, a, b) => { const t = clamp((v - a) / (b - a)); return t * t * (3 - 2 * t); };
const lerp = (a, b, t) => a + (b - a) * t;

export default {
  id: 'deepmaw', name: 'DEEPMAW', title: 'Spawn of the Trench', ui: '#38f0ff',
  forms: ['Mawlet', 'Trenchling', 'Deepmaw', 'Abyssal Titan'],
  colors: {
    // belly: cream (cute) -> deep teal (titan); the in-between values are driven by a minty 3-stop ramp in C.updates (no grey-beige mud)
    skinCute: '#58b8c8', bellyCute: 0xf6ead0, skin: '#0b2a30', belly: 0x2c5a5e, glow: '#38f0ff', glowHex: 0x38f0ff, eyeCute: 0x0d3a4a, eye: 0x18e0ff, blush: 0xff86a8, rimCute: '#aef4ff',
    plate: ['#3a8796', '#d6f4ee'], horn: ['#2c4548', '#e4f6f2'], tongue: 0xd8566e, mouth: 0x701a26,
  },
  skin: { cells: 9, crack: 0.15, veins: 0.34, tile: 0.8, style: 'scale', pat: 0.6, patC: [0.42, 0.55, 0.72], gloss: 0.65, scute: 1, scuteF: 5 },   /* wet scales, darker blue blotches over the back */
  keys: [
    { // 0 Mawlet: round & cute, everything stays soft; bigger, lower eyes, tiny muzzle, a smile line instead of a gnash
      eye: { size: 2.05, dir: [0.52, 0.06, 0.86], hl: 1.2 },
      head: { snoutR: 0.215, jawD: 0.14 }, tooth: { show: 1.0 },
      lure: { L: 0.3, bulb: 0.085, r: 0.02, glow: 0.8 }, frill: { size: 1.0, sharp: 0.0 }, fin: { h: 0.07 },
    },
    { // 1 Trenchling: cheeky/defiant - tilted lids, first thorns + tusks, frills start to sharpen, hide shifts to teal sooner
      eye: { size: 1.5, dir: [0.54, 0.16, 0.82], lid: 0.2, tilt: 0.3, slit: 0.4 },
      head: { snoutL: 0.26, snoutR: 0.24, snoutH: 0.7, taper: 0.78, cheek: 0.18, jawD: 0.2, jawW: 0.92, skull: [0.48, 0.44, 0.5] },
      look: { mix: 0.55 },
      lure: { L: 0.55, bulb: 0.088, r: 0.028, glow: 0.9 }, frill: { size: 0.85, sharp: 0.45 }, fin: { h: 0.14 },
    },
    { // 2 Deepmaw: heavier body, smaller head, glaring forward eyes
      eye: { size: 1.15, dir: [0.53, 0.17, 0.83], lid: 0.64, tilt: 0.6, slit: 0.95, glow: 1.5 },
      head: { s: 1.12, snoutL: 0.42, snoutR: 0.275, snoutH: 0.62, taper: 0.82, cheek: 0.2, jawD: 0.24, jawW: 0.93, skull: [0.58, 0.45, 0.58] },
      torso: { h: 1.3, w: 0.8, waist: 0.76, d: 0.7, belly: 0.1, chest: 0.8, back: 0.7, hip: 0.7, sh: 0.3 },
      arms: { l1: 0.4, l2: 0.36, r: 0.17, x: 0.76, hand: 1.1 }, legs: { l1: 0.58, l2: 0.5, r1: 0.58, x: 0.56, foot: 1.4 }, neck: { l: 0.36, r: 0.46 }, tail: { l: 2.7, r0: 0.7 }, pose: { lean: 0.2, hunch: 0.45 },
      horn: { size: 1.25 }, look: { rim: 0.12 },
      lure: { L: 0.9, bulb: 0.108, r: 0.04, glow: 1.2 }, frill: { size: 1.1, sharp: 0.78 }, fin: { h: 0.3 },
    },
    { // 3 Abyssal Titan: hulking body, small hard head, huge blades / horns / lure
      eye: { size: 1.28, dir: [0.52, 0.13, 0.84], lid: 0.7, tilt: 0.75, slit: 1.0, glow: 1.9 },
      head: { s: 1.08, snoutL: 0.52, snoutR: 0.265, snoutH: 0.6, taper: 0.76, cheek: 0.23, jawD: 0.26, jawW: 0.94, skull: [0.62, 0.47, 0.62] },
      torso: { h: 1.5, w: 0.88, waist: 0.86, d: 0.8, belly: 0.12, chest: 0.86, back: 1.0, hip: 0.84, sh: 0.32 },
      arms: { l1: 0.44, l2: 0.4, r: 0.2, x: 0.82, hand: 1.15 }, legs: { l1: 0.64, l2: 0.52, r1: 0.68, x: 0.64, foot: 1.55 }, neck: { l: 0.52, r: 0.54 }, tail: { l: 3.5, r0: 0.86 }, pose: { lean: 0.22, hunch: 0.5 },
      horn: { size: 1.6 }, look: { rim: 0.1 },
      lure: { L: 1.3, bulb: 0.15, r: 0.06, glow: 2.1 }, frill: { size: 1.15, sharp: 1.0 }, fin: { h: 0.5 },
    },
  ],
  horns: [
    { dir: [0.42, 0.9, 0.05], out: [0.35, 0.8, -0.45], L: 0.62, r: 0.075, curve: 0.45, sweep: 0.15 },
    { dir: [0.5, 0.7, -0.2], out: [0.8, 0.35, -0.55], L: 0.65, r: 0.055, curve: 0.5, sweep: 0.1 },
  ],

  // extra head volume (identical topology across forms; strength follows h.brow so form 0 stays perfectly round)
  headExtra(h) {
    const s = clamp(h.brow, 0, 1.25);
    if (s < 0.05) return () => 9;
    const [sx, sy, sz] = h.skull, ym = h.ym;
    const parts = [
      // heavy swept brow ridge over the eye
      F.ell(sx * 0.58, h.cy + sy * 0.58, 0.34 + sz * 0.12, 0.17 + 0.07 * s, 0.05 + 0.05 * s, 0.28 + 0.07 * s),
      // cheek / jaw-hinge slab (lifted so its underside never reaches the y=ym clip plane = no flat shelf)
      F.ell(sx * 0.86, ym + 0.19, 0.06, 0.05 + 0.05 * s, 0.11 + 0.04 * s, 0.24 + 0.05 * s),
      // forehead pedestal the lure grows from
      F.ell(0, h.cy + sy * 0.78, h.cz + 0.1, 0.07 + 0.09 * s, 0.1 + 0.06 * s, 0.22 + 0.04 * s),
      // snout bridge: a ridge (not a bulb) filling the stop between skull dome and muzzle so the face reads as ONE wedge-shaped head
      F.ell(0, ym + 0.26, h.cz + sz * 0.42 + 0.2, 0.07 + 0.05 * s, 0.14 + 0.06 * s, 0.3 + 0.06 * s),
    ];
    return F.union(0.07, ...parts);
  },

  features(C) {
    const { THREE, Geo, mats, nodes, at } = C, { tube, horn, blade, xf, mergeGeos } = Geo;
    const V3 = THREE.Vector3, M4 = THREE.Matrix4, Col = THREE.Color;
    const hornCol = C.S.colors.horn || ['#2c4548', '#e4f6f2'];
    // species features are tagged (so the engine's own plates can be told apart) and may opt into `memo`: when the growth value moved less than
    // `memo` since the last build the previous meshes are simply re-attached instead of regenerated (evolution windows rebuild in ~5 ms instead of ~13)
    const addF0 = C.addFeature;
    C.addFeature = (f) => {
      f.__dm = true;
      if (f.memo) { const b = f.build, tol = f.memo; let last = -9, kids = null; f.build = function (Pm, m, g, C2) { if (kids && Math.abs(m - last) < tol) { for (let i = 0; i < kids.length; i++) g.add(kids[i]); return; } b.call(this, Pm, m, g, C2); last = m; kids = g.children.slice(); }; }
      return addF0(f);
    };
    const DEF = { lure: { L: 0.8, bulb: 0.1, r: 0.04, glow: 1.0 }, frill: { size: 1, sharp: 0.5 }, fin: { h: 0.25 } };

    // ---------- helpers ----------
    const _X = new V3(), _Y = new V3(), _Z = new V3(), _m4 = new M4();
    // geometry authored along +Y (width on +X) -> placed with an explicit basis: Y = d, X = w (re-orthogonalised), Z = X x Y
    const place = (g, pos, d, w, zWant) => {
      _Y.copy(d).normalize(); _X.copy(w).addScaledVector(_Y, -w.dot(_Y)).normalize(); _Z.crossVectors(_X, _Y);
      if (zWant && _Z.dot(zWant) < 0) { _X.negate(); _Z.negate(); }
      _m4.makeBasis(_X, _Y, _Z); _m4.setPosition(pos[0], pos[1], pos[2]); g.applyMatrix4(_m4); return g;
    };
    const gradFn = (a, b) => { const A = new Col(a), B = new Col(b); return (t) => { const f = clamp(t); return [A.r + (B.r - A.r) * f, A.g + (B.g - A.g) * f, A.b + (B.b - A.b) * f]; }; };
    const paint = (g, r, gg, b) => { g.deleteAttribute('uv'); const n = g.attributes.position.count, c = new Float32Array(n * 3); for (let i = 0; i < n; i++) { c[i * 3] = r; c[i * 3 + 1] = gg; c[i * 3 + 2] = b; } g.setAttribute('color', new THREE.BufferAttribute(c, 3)); return g; };
    const ellG = (cx, cy, cz, rx, ry, rz, seg = 14) => { const g = new THREE.SphereGeometry(1, seg, Math.round(seg * 0.75)); g.deleteAttribute('uv'); g.scale(rx, ry, rz); g.translate(cx, cy, cz); return g; };
    const _c1 = new Col(), _c2 = new Col(), _c3 = new Col();
    // 3-stop colour ramp in the pink -> blue -> teal family (avoids the muddy grey-mauve that a straight pink->teal lerp gives at form 1.5)
    const ramp3 = (out, a, b, c, t) => (t < 0.5 ? out.set(a).lerp(_c3.set(b), t * 2) : out.set(b).lerp(_c3.set(c), (t - 0.5) * 2));
    const frillRoot = (mix) => ramp3(_c1, '#ff6f9f', '#6a7ff0', '#0f4a52', ramp(mix, 0.3, 1.0));
    const frillTip = (mix) => ramp3(_c2, '#ffd3e5', '#b4c8ff', '#6ff4ff', ramp(mix, 0.2, 0.95));
    const hexOf = (c) => '#' + c.getHexString();

    // ---------- lure (anglerfish illicium) ----------
    const shellM = new THREE.MeshBasicMaterial({ color: new Col(0.05, 0.8, 1.0), transparent: true, opacity: 0.68 });
    const coreM = new THREE.MeshBasicMaterial({ color: new Col(0.3, 0.95, 1.0) });
    let haloTex = null;
    if (typeof document !== 'undefined') {
      const cv = document.createElement('canvas'); cv.width = cv.height = 128; const cx = cv.getContext('2d'), gr = cx.createRadialGradient(64, 64, 0, 64, 64, 64);
      gr.addColorStop(0, 'rgba(170,255,255,1)'); gr.addColorStop(0.18, 'rgba(120,250,255,0.75)'); gr.addColorStop(0.5, 'rgba(40,220,255,0.24)'); gr.addColorStop(1, 'rgba(0,200,255,0)');
      cx.fillStyle = gr; cx.fillRect(0, 0, 128, 128); haloTex = new THREE.CanvasTexture(cv); haloTex.colorSpace = THREE.SRGBColorSpace;
    }
    const haloM = new THREE.SpriteMaterial({ map: haloTex, color: new Col(0.3, 1.0, 1.0), transparent: true, opacity: 0.7, blending: THREE.AdditiveBlending, depthWrite: false });
    const ringM = new THREE.SpriteMaterial({ map: haloTex, color: new Col(0.2, 0.9, 1.0), transparent: true, opacity: 0.0, blending: THREE.AdditiveBlending, depthWrite: false });
    const lure = C.addFeature({ parent: nodes.head, build(Pm, m, g) {
      const a = at('head', m, [0, 1, 0.1]), Lp = Pm.lure || DEF.lure, L = Lp.L, hk = ramp(m, 1.5, 3);
      const H = 0.8 * L, Rr = 0.92 * L, grp = new THREE.Group(); grp.position.set(a.p[0], a.p[1] - 0.05, a.p[2]);
      const P = [[0, 0, 0], [0, 0.95 * H, -0.12 * Rr], [0, 1.14 * H, 0.5 * Rr], [0, 0.8 * H, Rr]];
      const bz = (t) => { const u = 1 - t, w0 = u * u * u, w1 = 3 * u * u * t, w2 = 3 * u * t * t, w3 = t * t * t; return [0, w0 * P[0][1] + w1 * P[1][1] + w2 * P[2][1] + w3 * P[3][1], w0 * P[0][2] + w1 * P[1][2] + w2 * P[2][2] + w3 * P[3][2]]; };
      const r0 = Lp.r, cg = gradFn('#2f8a96', '#5ef0ff');
      const stalk = tube(bz, (t) => r0 * (1 - 0.74 * t) + 0.006 + r0 * 1.3 * Math.exp(-t * 15), { rings: 22, sides: 8, capStart: true, capEnd: true, ref: [1, 0, 0], color: (t) => cg(Math.pow(t, 1.4)) });
      grp.add(new THREE.Mesh(stalk, mats.plate));
      const end = bz(1), b = Lp.bulb;
      const shell = new THREE.Mesh(new THREE.SphereGeometry(b, 20, 14), shellM); shell.position.set(...end); grp.add(shell);
      const core = new THREE.Mesh(new THREE.SphereGeometry(b * 0.55, 12, 8), coreM); core.position.set(...end); grp.add(core);
      const hs = b * (7 + 3 * hk), halo = new THREE.Sprite(haloM); halo.position.set(...end); halo.scale.setScalar(hs); grp.add(halo); lure.halo = halo; lure.haloBase = hs;
      const ring = new THREE.Sprite(ringM); ring.position.set(...end); ring.scale.setScalar(b * 12); grp.add(ring); lure.ring = ring; lure.ringBase = b * 12; lure.ringK = ramp(m, 2.2, 3);
      // esca tendrils drooping from the bulb (mature forms): 6 -> 8 at the titan
      const tk = ramp(m, 1.2, 2.2);
      if (tk > 0.05) {
        const tg = [], tc = gradFn('#1f6f7a', '#b8fbff'), nT = m > 2.4 ? 8 : 6;
        for (let k = 0; k < nT; k++) {
          const ang = k / nT * Math.PI * 2 + 0.4, sp = b * (1.9 + 0.9 * (k % 2)), dp = b * (1.8 + 1.0 * ((k + 1) % 3) / 2) * tk * (1 + 0.4 * hk);
          tg.push(tube((t) => [end[0] + Math.cos(ang) * sp * t * (1 - 0.3 * t), end[1] - dp * t * t * 0.9 - b * 0.4 * t, end[2] + Math.sin(ang) * sp * t * (1 - 0.3 * t)], (t) => (0.009 + 0.005 * hk) * tk * (1 - t * 0.8) + 0.002, { rings: 6, sides: 4, capEnd: true, color: (t) => tc(t) }));
        }
        grp.add(new THREE.Mesh(mergeGeos(tg), mats.plate));
      }
      g.add(grp); lure.node = grp;
    } });

    // ---------- gill fronds: 3 per side fanning back / up / out from the skull sides (+2 titan-only crown / sweep blades) ----------
    const FR = [
      { an: [0.94, 0.34, -0.26], d: [0.36, 0.82, -0.42], len: 1.0, ph: 0.0, k0: 0 },
      { an: [0.97, 0.1, -0.32], d: [0.78, 0.2, -0.62], len: 1.1, ph: 1.7, k0: 0 },
      { an: [0.9, -0.14, -0.28], d: [0.62, -0.5, -0.6], len: 0.8, ph: 3.1, k0: 0 },
      { an: [0.8, 0.55, -0.3], d: [0.15, 1.0, -0.25], len: 1.3, ph: 4.2, k0: 2.2 },     // tall upswept crown blade
      { an: [0.85, -0.3, -0.35], d: [0.5, -0.2, -0.85], len: 1.05, ph: 5.0, k0: 2.3 },    // low rear sweep
    ];
    // frond geometry depends only on (frond, sharp, colours) -> cached by quantised values and cloned (size / length gating is a pivot scale)
    const frondCache = new Map();
    const frondGeo = (fi, sharp, mixR, mixT) => {
      const key = fi + '|' + sharp.toFixed(2) + '|' + mixR.toFixed(2) + '|' + mixT.toFixed(2); let c = frondCache.get(key); if (c) return c.clone();
      const fd = FR[fi], cg = gradFn(hexOf(frillRoot(mixR)), hexOf(frillTip(mixT)));
      const L = (0.34 + 0.48 * sharp) * fd.len * (1 + 0.15 * (fi === 1)), curl = 0.16 + 0.34 * sharp, parts = [];
      const Wb = (0.1 + 0.22 * sharp) * (fi === 1 ? 1.1 : 1), r0 = 0.026;
      const stalkR = (t) => r0 * (1 - 0.65 * t) + 0.005, bladeR = (t) => Wb * 0.5 * Math.pow(1 - t, 0.8) * (0.55 + 0.45 * Math.min(1, t * 5)) + 1e-4, hw = (t) => lerp(stalkR(t), bladeR(t), sharp);
      const col = (t, ang) => { const c = cg(Math.pow(t, 0.8)), e = Math.pow(Math.abs(Math.cos(ang)), 8) * sharp * 0.5; return [Math.min(1, c[0] + e * 0.3), Math.min(1, c[1] + e), Math.min(1, c[2] + e)]; };
      parts.push(tube((t) => [curl * L * t * t, L * t, 0], hw, { rings: 12, sides: 8, aspect: lerp(1, 0.16, sharp), capStart: true, capEnd: true, ref: [1, 0, 0], color: col }));
      // feather barbs: soft + wide when cute, a finer feathered fringe on the razor blade (they leave from the blade EDGE, never through its faces)
      const nb = Math.round(lerp(8, 5, sharp)), bk = lerp(1, 0.4, sharp);
      for (let k = 0; k < nb; k++) {
        const tk = 0.16 + 0.7 * k / (nb - 1), px = curl * L * tk * tk, py = L * tk, e0 = hw(tk) * 0.85;
        const lf = L * 0.52 * bk * (0.55 + 0.45 * Math.sin(Math.PI * (0.18 + 0.7 * tk))) * (1 - 0.35 * tk), phi = lerp(0.95, 0.55, tk) * lerp(1, 0.8, sharp);
        for (const sg of [-1, 1]) {
          const sp = Math.sin(phi) * sg, cp = Math.cos(phi), rb = (0.011 + 0.002 * (1 - tk)) * lerp(1, 1.25, sharp);
          parts.push(tube((u) => [px + sg * e0 + sp * lf * u + curl * lf * 0.1 * u * u, py + cp * lf * u + 0.38 * lf * u * u * (1 - 0.4 * sharp), 0], (u) => rb * (1 - 0.8 * u) + 0.002, { rings: 3, sides: 4, capEnd: true, ref: [0, 0, 1], color: (u) => cg(clamp(tk * 0.7 + u * 0.4)) }));
        }
      }
      const geo = mergeGeos(parts); if (frondCache.size > 160) frondCache.clear(); frondCache.set(key, geo); return geo.clone();
    };
    const frills = C.addFeature({ parent: nodes.head, build(Pm, m, g) {
      const Fp = Pm.frill || DEF.frill, sharp = Math.round(Fp.sharp * 20) / 20, size = Fp.size, mixR = Math.round(Pm.look.mix * 20) / 20, mixT = mixR;
      frills.pivots = [];
      for (const s of [-1, 1]) {
        const dUp = new V3(s * FR[0].d[0], FR[0].d[1], FR[0].d[2]).normalize(), dLo = new V3(s * FR[2].d[0], FR[2].d[1], FR[2].d[2]).normalize();
        const nF = new V3().crossVectors(dUp, dLo).normalize(); if (nF.x * s + nF.z * 0.6 < 0) nF.negate();   // fan-plane normal faces out/forward
        FR.forEach((fd, i) => {
          const kx = fd.k0 ? ramp(m, fd.k0, fd.k0 + 0.8) : 1; if (kx < 0.02) return;
          const a = at('head', m, [s * fd.an[0], fd.an[1], fd.an[2]]), anchor = new V3(a.p[0] - a.n[0] * 0.03, a.p[1] - a.n[1] * 0.03, a.p[2] - a.n[2] * 0.03);
          const d = new V3(s * fd.d[0], fd.d[1], fd.d[2]).normalize(), w = new V3().crossVectors(nF, d).normalize();
          if (w.y * 0.3 - w.z * 0.7 < 0) w.negate();                    // curl direction: up / back
          const mesh = new THREE.Mesh(frondGeo(i, sharp, mixR, mixT), mats.plate);
          const piv = new THREE.Group(); piv.position.copy(anchor); _Y.copy(d); _X.copy(w).addScaledVector(_Y, -w.dot(_Y)).normalize(); _Z.crossVectors(_X, _Y);
          piv.quaternion.setFromRotationMatrix(_m4.makeBasis(_X, _Y, _Z)); piv.scale.setScalar(size * (0.1 + 0.9 * kx)); piv.add(mesh); g.add(piv);
          frills.pivots.push({ node: piv, base: piv.quaternion.clone(), ph: fd.ph + (s > 0 ? 0 : 0.9), side: s });
        });
      }
    } });
    frills.pivots = [];
    const _q = new THREE.Quaternion(), _e = new THREE.Euler();

    // ---------- menacing head hardware: brow thorns, cheek spikes, nostril slits, snout ridge, cranial crest ----------
    C.addFeature({ parent: nodes.head, memo: 0.02, build(Pm, m, g) {
      const gm = ramp(m, 0.3, 2.2); if (gm < 0.04) return;
      const gt = ramp(m, 1.2, 3.0), geos = [], hc = hornCol;
      for (const s of [-1, 1]) {
        // brow thorn above the eye
        { const a = at('head', m, [s * 0.5, 0.62, 0.7]), n = new V3(...a.n), d = new V3(0.25 * s, 0.55, -0.62).addScaledVector(n, 0.5).normalize(), w = new V3(s, 0, 0);
          geos.push(place(horn(0.1 + 0.24 * gm, 0.026 + 0.02 * gm, { curve: -0.25, rings: 8, sides: 6, col: hc }), [a.p[0] - n.x * 0.02, a.p[1] - n.y * 0.02, a.p[2] - n.z * 0.02], d, w)); }
        // cheek spikes
        [[0.98, -0.02, 0.0, 1.0], [0.9, -0.2, 0.06, 0.7]].forEach(([x, y, z, k]) => {
          const a = at('head', m, [s * x, y, z]), n = new V3(...a.n), d = new V3(0.5 * s, -0.12, -0.8).addScaledVector(n, 0.4).normalize(), w = new V3(0, 1, 0);
          geos.push(place(horn((0.08 + 0.26 * gm) * k, (0.03 + 0.025 * gm) * k, { curve: 0.3, rings: 8, sides: 6, col: hc }), [a.p[0] - n.x * 0.03, a.p[1] - n.y * 0.03, a.p[2] - n.z * 0.03], d, w));
        });
        // nostril slits at the muzzle tip (dark, stretched, sunk)
        { const a = at('head', m, [s * 0.1, 0.18, 1.0]), n = new V3(...a.n), nb = new THREE.SphereGeometry(0.022 + 0.02 * gm, 8, 6); nb.scale(0.6, 0.5, 1.5);
          paint(nb, 0.03, 0.1, 0.12); nb.rotateY(s * 0.25); nb.translate(a.p[0] - n.x * 0.006, a.p[1] - n.y * 0.006, a.p[2] - n.z * 0.006); geos.push(nb); }
      }
      // snout ridge: three small spikes marching up the muzzle bridge (mature forms)
      if (gt > 0.3) [[0, 0.5, 0.88], [0, 0.4, 0.96], [0, 0.3, 1.0]].forEach(([x, y, z], i) => {
        const a = at('head', m, [x, y, z]), n = new V3(...a.n);
        geos.push(place(horn((0.05 + 0.08 * gt) * (1 - 0.15 * i), 0.016 + 0.012 * gt, { curve: -0.2, rings: 5, sides: 5, col: hc }), [a.p[0] - n.x * 0.01, a.p[1] - n.y * 0.01, a.p[2] - n.z * 0.01], new V3(0, 1, -0.35).addScaledVector(n, 0.6), new V3(1, 0, 0)));
      });
      // cranial crest: razor plates running from the lure pedestal back over the skull
      { const cc = gradFn('#173f47', '#79f4ff'), nC = 5;
        for (let i = 0; i < nC; i++) {
          const u = i / (nC - 1), a = at('head', m, [0, 0.92 - 0.75 * u, -0.28 - 0.8 * u]), n = new V3(...a.n), h = (0.06 + 0.3 * gm) * (0.6 + 0.5 * Math.sin(Math.PI * (0.1 + 0.8 * u))), w = h * 0.55 + 0.02;
          const g1 = tube((t) => [0.3 * h * t * t, h * t, 0], (t) => w * 0.5 * Math.pow(1 - t, 0.85) * (0.6 + 0.4 * Math.min(1, t * 4)) + 1e-4, { rings: 6, sides: 6, aspect: 0.2, ref: [1, 0, 0], capStart: true, color: (t) => cc(t) });
          geos.push(place(g1, [a.p[0] - n.x * 0.03, a.p[1] - n.y * 0.03, a.p[2] - n.z * 0.03], new V3(0, 0.8, -0.55).addScaledVector(n, 0.4), new V3(0, 0, -1)));
        } }
      g.add(new THREE.Mesh(mergeGeos(geos), mats.feat));
    } });

    // ---------- head blending: nape cap + jowl pads roll the flat y=ym clip shelf of the skull into a rounded form ----------
    C.addFeature({ parent: nodes.head, build(Pm, m, g) {
      const gm = ramp(m, 0.3, 2.0); if (gm < 0.04) return;
      const [sx, , sz] = Pm.head.skull, ym = Pm.head.ym, cz = Pm.head.cz, gk = ramp(m, 1.5, 3);
      const geos = [ellG(0, ym + 0.03, cz - sz * 0.45, sx * 0.78, 0.11, sz * 0.5, 16)];
      for (const s of [-1, 1]) geos.push(ellG(s * sx * 0.74, ym + 0.04, 0.08, 0.17 + 0.05 * gk, 0.12, 0.3, 14));
      g.add(new THREE.Mesh(mergeGeos(geos), mats.skin));
    } });

    // ---------- eyes: dark socket rims + glowing halos (mature forms) so the face reads as a predator glare ----------
    C.addFeature({ parent: nodes.head, build(Pm, m, g) {
      const gk = ramp(m, 0.8, 1.9); if (gk < 0.05) return;
      const geos = [];
      for (const e of C.eyes) {
        const r = e.g.scale.x, sink = 0.4 + 0.25 * clamp(m - 1, 0, 1), tg = new THREE.TorusGeometry(0.98, 0.075 + 0.04 * gk, 6, 20);
        paint(tg, 0.035, 0.15, 0.18); tg.translate(0, 0, sink * 0.62);
        _m4.compose(e.g.position, e.g.quaternion, _Z.set(r, r, r)); tg.applyMatrix4(_m4); geos.push(tg);
      }
      g.add(new THREE.Mesh(mergeGeos(geos), mats.feat));
    } });
    const eyeHaloM = new THREE.SpriteMaterial({ map: haloTex, color: new Col(0.2, 1.0, 1.0), transparent: true, opacity: 0, blending: THREE.AdditiveBlending, depthWrite: false });
    const eyeHalos = (C.eyes || []).map((e) => { const sp = new THREE.Sprite(eyeHaloM); sp.position.set(0, 0, 1.15); sp.scale.setScalar(4.2); sp.visible = false; e.g.add(sp); return sp; });

    // ---------- layered fangs + tusks on the jaw (parented to the jaw bone, head-local coords) ----------
    const lipAt = (part, m, z) => { const i = Math.min(2, Math.floor(m)), f = m - i; return lerp(C.lip(part, i, z), C.lip(part, i + 1, z), f); };
    const frontAt = (part, m) => { const i = Math.min(2, Math.floor(m)), f = m - i; return lerp(C.frontZ(part, i), C.frontZ(part, i + 1), f); };
    const fangs = C.addFeature({ parent: nodes.jaw, part: 'jaw', memo: 0.02, build(Pm, m, g) {
      const gm = ramp(m, 0.5, 2.6); if (gm < 0.04) return;
      const ym = Pm.head.ym, zF = frontAt('jaw', m), geos = [], ivory = ['#b9c4b0', '#fffbea'];
      for (const s of [-1, 1]) {
        // big up-curving tusks at the jaw corners (underbite)
        const hw = lipAt('jaw', m, zF - 0.14);
        geos.push(place(horn(0.1 + 0.3 * gm, 0.026 + 0.03 * gm, { curve: -0.35, rings: 8, sides: 6, col: ivory }), [s * (hw - 0.03), ym - 0.01, zF - 0.14], new V3(s * 0.12, 1, 0.55), new V3(s, 0, 0)));
        // inner row of smaller fangs
        for (let j = 0; j < 5; j++) {
          const z = lerp(zF - 0.3, 0.18, j / 4), hh = lipAt('jaw', m, z) - 0.075; if (hh < 0.03) continue;
          geos.push(place(horn((0.08 + 0.14 * gm) * (1 - 0.1 * j), 0.014 + 0.012 * gm, { curve: -0.2, rings: 5, sides: 5, col: ivory }), [s * hh, ym, z], new V3(-s * 0.22, 1, 0.2), new V3(s, 0, 0)));
        }
      }
      // chin: a short forward-raked spur + three studs along the jaw front
      const c = at('jaw', m, [0, -0.35, 1]), n = new V3(...c.n);
      geos.push(place(horn(0.05 + 0.12 * gm, 0.028 + 0.026 * gm, { curve: 0.3, rings: 8, sides: 6, col: hornCol }), [c.p[0], c.p[1], c.p[2]], new V3(0, -0.08, 1).addScaledVector(n, 0.1), new V3(1, 0, 0)));
      if (m > 1.6) { const sk = ramp(m, 1.6, 2.8); for (const x of [-0.3, 0.3]) { const q = at('jaw', m, [x, -0.2, 1]), qn = new V3(...q.n);
        geos.push(place(horn(0.04 + 0.07 * sk, 0.016 + 0.012 * sk, { curve: 0.1, rings: 5, sides: 5, col: hornCol }), [q.p[0] - qn.x * 0.008, q.p[1] - qn.y * 0.008, q.p[2] - qn.z * 0.008], new V3(0, -0.2, 1).addScaledVector(qn, 0.9), new V3(1, 0, 0))); } }
      g.add(new THREE.Mesh(mergeGeos(geos), mats.tooth));
    } });
    const upperFangs = C.addFeature({ parent: nodes.head, memo: 0.02, build(Pm, m, g) {
      const gm = ramp(m, 0.5, 2.6); if (gm < 0.04) return;
      const ym = Pm.head.ym, zF = frontAt('head', m), geos = [], ivory = ['#b9c4b0', '#fffbea'];
      for (const s of [-1, 1]) {
        const hw = lipAt('head', m, zF - 0.2);
        geos.push(place(horn(0.1 + 0.26 * gm, 0.024 + 0.03 * gm, { curve: 0.3, rings: 8, sides: 6, col: ivory }), [s * (hw - 0.05), ym + 0.005, zF - 0.2], new V3(s * 0.05, -1, 0.15), new V3(s, 0, 0)));
        for (let j = 0; j < 5; j++) {
          const z = lerp(zF - 0.36, 0.2, j / 4), hh = lipAt('head', m, z) - 0.08; if (hh < 0.03) continue;
          geos.push(place(horn((0.05 + 0.1 * gm) * (1 - 0.1 * j), 0.014 + 0.012 * gm, { curve: 0.2, rings: 5, sides: 5, col: ivory }), [s * hh, ym, z], new V3(-s * 0.2, -1, 0.1), new V3(s, 0, 0)));
        }
      }
      g.add(new THREE.Mesh(mergeGeos(geos), mats.tooth));
    } });

    // ---------- bioluminescent photophores (flanks, back, head) ----------
    const spotM = new THREE.MeshBasicMaterial({ color: new Col(0.1, 0.85, 1.0) });
    const FLANK = [[1, 0.3, 0.55, 0.35], [1, 0.12, 0.2, 0.7], [1, -0.02, -0.18, 1.0], [1, -0.16, -0.5, 1.4], [1, -0.32, 0.3, 1.8], [1, 0.46, -0.1, 2.2], [1, 0.34, -0.7, 2.6], [1, -0.3, -0.35, 2.9]];
    const spots = C.addFeature({ parent: nodes.spine, memo: 0.02, build(Pm, m, g) {
      const geos = [], TY = C.TR[1][1];
      for (const s of [-1, 1]) FLANK.forEach(([_, y, z, thr], j) => {
        const k = ramp(m, thr - 0.35, thr + 0.5); if (k < 0.05) return;
        const a = at('torso', m, [s, y, z]), n = new V3(...a.n), r = (0.034 + 0.026 * (j % 3)) * k * (0.65 + 0.5 * ramp(m, 1, 3));
        const sg = new THREE.SphereGeometry(1, 8, 6); sg.scale(r, r, r * 0.5);
        const zx = n.clone(), xx = new V3(0, 1, 0).cross(zx).normalize(), yy = zx.clone().cross(xx); _m4.makeBasis(xx, yy, zx); _m4.setPosition(a.p[0] + n.x * 0.004, a.p[1] - TY + n.y * 0.004, a.p[2] + n.z * 0.004); sg.applyMatrix4(_m4); geos.push(sg);
      });
      if (geos.length) g.add(new THREE.Mesh(mergeGeos(geos), spotM));
    } });

    const jawSpots = C.addFeature({ parent: nodes.jaw, part: 'jaw', memo: 0.02, build(Pm, m, g) {
      const gm = ramp(m, 1.1, 2.4); if (gm < 0.05) return;
      const geos = [];
      for (const s of [-1, 1]) [[0.85, -0.2, 0.8], [0.95, -0.15, 0.25], [0.95, -0.1, -0.3]].forEach(([x, y, z], j) => {
        const a = at('jaw', m, [s * x, y, z]), n = new V3(...a.n), r = (0.02 + 0.014 * (2 - j) * 0.5) * gm * (0.7 + 0.3 * ramp(m, 2, 3)), sg = new THREE.SphereGeometry(1, 8, 6); sg.scale(r, r, r * 0.5);
        const zx = n.clone(), xx = new V3(0, 1, 0).cross(zx).normalize(), yy = zx.clone().cross(xx); _m4.makeBasis(xx, yy, zx); _m4.setPosition(a.p[0] + n.x * 0.004, a.p[1] + n.y * 0.004, a.p[2] + n.z * 0.004); sg.applyMatrix4(_m4); geos.push(sg);
      });
      g.add(new THREE.Mesh(mergeGeos(geos), spotM));
    } });

    // ---------- tail ----------
    const tailBones = C.parts.tail, TN = tailBones.length;
    // The engine's tail tube is wound / normal'd inside-out (near wall culled, belly shading upside down, anything inside shows through).
    // Render it double-sided on its own skin-material clone (own belly amount + glow so the dorsal side matches the body) and flip the
    // belly normal when needed; both are no-ops if the engine fixes the winding.
    let tailMesh = null; const flipU = { value: 1 }, tailBelly = { value: 0.18 }, tailGlow = { value: 1 }, tailTint = { value: new Col(1, 1, 1) };
    const fixTail = () => {
      if (!C.parts.tailRoot) return;
      if (!tailMesh) {
        let r = C.parts.tailRoot; while (r.parent) r = r.parent;
        r.traverse((o) => { if (!tailMesh && o.isSkinnedMesh && o.skeleton && o.skeleton.bones[0] === C.parts.tailRoot && o.material && !Array.isArray(o.material)) tailMesh = o; });
        if (!tailMesh) return;
        const sm = tailMesh.material, m2 = sm.clone(), obc = sm.onBeforeCompile;
        m2.onBeforeCompile = (sh) => { obc(sh); sh.uniforms.uTailFlip = flipU; sh.uniforms.uBelly = tailBelly; sh.uniforms.uGlowAmt = tailGlow; sh.uniforms.uTint = tailTint; sh.vertexShader = 'uniform float uTailFlip;\n' + sh.vertexShader.replace('vON = objectNormal;', 'vON = objectNormal * uTailFlip;'); };
        m2.customProgramCacheKey = () => 'dm-hide-v2-tail'; m2.side = THREE.DoubleSide; m2.envMapIntensity = 0.25; m2.roughness = 0.8; m2.metalness = 0.0; tailMesh.material = m2;
      }
      const P = tailMesh.geometry.attributes.position, N = tailMesh.geometry.attributes.normal; if (!P || !N) return;
      let sum = 0; for (let k = 0; k < P.count; k += 3) sum += N.getX(k) * P.getX(k) + N.getY(k) * P.getY(k);
      flipU.value = sum < 0 ? -1 : 1;
    };
    // root fairing: buries the open tube start (a hard vertical cut where the tail leaves the hips) inside a rounded skin cap
    C.addFeature({ parent: tailBones[0], build(Pm, m, g) {
      const rt = C.tailInfo(Pm).radius(0) * 1.0, e = ellG(0, 0, 0, rt * 1.0, rt * 0.92, rt * 0.62, 18);
      g.add(new THREE.Mesh(e, mats.skin));
    } });
    tailBones.forEach((bone, i) => {
      if (i < 3) return;
      C.addFeature({ parent: bone, memo: 0.02, build(Pm, m, g) {
        fixTail();
        const T = C.tailInfo(Pm), fh = (Pm.fin || DEF.fin).h, last = i === TN - 1, s0 = i / TN, s1 = last ? 1.2 : (i + 1.12) / TN;
        const pt = ramp(m, 0.4, 2.2);   // 0 round paddle -> 1 forked razor blade
        const Ac = (s) => Math.pow(ramp(s, 0.45, 0.96), 1.3), Am = (s) => Math.pow(ramp(s, 0.55, 1.2), 1.15), A = (s) => lerp(Ac(s), Am(s), pt);
        const t2 = (s) => (s <= 1 ? 1 : clamp(1 - (s - 1) / 0.2));
        // The fin is built as two strips (above / below the tail tube) so nothing sits inside the tube; they merge behind the tail tip.
        const y0 = (s) => T.radius(Math.min(s, 1)) * 0.89 * t2(s), ya = (s) => y0(s) * (s <= 1 ? 1 : clamp(1 - (s - 1) / 0.04));
        const hT = (s) => fh * A(s), hB = (s) => 0.7 * fh * A(s);
        const yTop = (s) => y0(s) + hT(s), yBot = (s) => -(y0(s) + hB(s));
        const eMaxT = y0(1) + fh, eMaxB = y0(1) + 0.7 * fh;
        const sEnd = (e) => lerp(1.0 + 0.2 * Math.sqrt(Math.max(0, 1 - e * e)), 1.0 + 0.2 * Math.pow(e, 1.2), pt);
        const nU = last ? 10 : 3, nV = last ? 6 : 5, mx = Pm.look.mix, cRoot = frillRoot(mx).clone().lerp(_c3.set('#0d2c32'), 0.35 * ramp(mx, 0.5, 1)), cEdge = frillTip(mx).clone();
        const pos = [], col = [], idx = [], th0 = 0.012 + 0.016 * clamp(m / 3), mixk = clamp(mx * 1.25);
        for (const sd of [1, -1]) for (const sg of [1, -1]) {
          const base = pos.length / 3;
          for (let u = 0; u <= nU; u++) for (let v = 0; v <= nV; v++) {
            const fv = v / nV, sl = lerp(s0, s1, u / nU);
            const yy = ya(sl) + fv * (y0(sl) - ya(sl) + (sg > 0 ? hT(sl) : hB(sl))), ee = Math.min(1, yy / (sg > 0 ? eMaxT : eMaxB));
            const s = last ? Math.min(sl, sEnd(ee)) : sl, ys = sg * (ya(s) + fv * (y0(s) - ya(s) + (sg > 0 ? hT(s) : hB(s)))), th = th0 * (1 - fv * fv * 0.9) * (s > 1 ? t2(s) : 1);
            pos.push(sd * th, ys, -(s - s0) * T.L);
            const k = Math.pow(fv, 2.2) * (0.55 + 0.45 * A(s)) + 0.1 * (0.5 + 0.5 * Math.cos(fv * 18)) * mixk; col.push(lerp(cRoot.r, cEdge.r, k), lerp(cRoot.g, cEdge.g, k), lerp(cRoot.b, cEdge.b, k));
          }
          const flip = (sd > 0) === (sg > 0);
          for (let u = 0; u < nU; u++) for (let v = 0; v < nV; v++) {
            const a = base + u * (nV + 1) + v, b = a + 1, c = a + nV + 1, d = c + 1;
            if (flip) idx.push(a, b, c, b, d, c); else idx.push(a, c, b, b, c, d);
          }
        }
        // glowing rim along the fin edges + photophore dots on the blade (mature forms)
        const gk = ramp(m, 0.8, 2.0);
        if (gk > 0.05 && s0 >= 0.45) {
          const rim = [], rs = (u) => lerp(Math.max(s0, 0.56), s1, u);
          for (const top of [true, false]) rim.push(tube((u) => { const s = rs(u); return [0, top ? yTop(s) : yBot(s), -(s - s0) * T.L]; }, (u) => 0.011 * gk * (1 - 0.5 * u) + 0.002, { rings: last ? 8 : 3, sides: 4, ref: [1, 0, 0] }));
          g.add(new THREE.Mesh(mergeGeos(rim), mats.glow));
          if (last) {
            const dr = 0.04 + 0.03 * gk, dots = [0.9, 0.97].map((s) => { const sg = new THREE.SphereGeometry(dr, 8, 6); sg.translate(0, y0(s) + 0.5 * hT(s), -(s - s0) * T.L); return sg; });
            { const sg = new THREE.SphereGeometry(dr * 0.9, 8, 6); sg.translate(0, 0.25 * hT(1.0), -(1.07 - s0) * T.L); dots.push(sg); }
            g.add(new THREE.Mesh(mergeGeos(dots), spotM));
          }
        }
        // swept lateral wing-blades at the tail tip (a flat paddle pair visible from above / behind): three pairs, bigger with form
        const wk = ramp(m, 0.6, 2.2);
        if (last && wk > 0.04) {
          const wg = [], Lw = (0.1 + 0.26 * wk) * T.L + 0.1, z0 = -(0.9 - s0) * T.L, wc = [hexOf(cRoot.clone().lerp(_c3.set('#0d2c32'), 0.3)), hexOf(cEdge)];
          for (const sg of [-1, 1]) for (const [ang, ls] of [[0.5, 0.7], [0.85, 1.0], [1.25, 0.72]]) {
            const dd = new V3(sg * Math.sin(ang), 0.1 * (1 - ls * 0.5), -Math.cos(ang)), ww = new V3(-Math.cos(ang) * sg, 0, -Math.sin(ang) * 1);
            wg.push(place(blade(Lw * 0.5 * ls, Lw * ls, 0.016, { curve: 0.3, rings: 8, sides: 6, col: wc }), [sg * 0.03, 0, z0], dd, ww, new V3(0, -1, 0)));
          }
          g.add(new THREE.Mesh(mergeGeos(wg), mats.plate));
        }
        const geo = new THREE.BufferGeometry(); geo.setAttribute('position', new THREE.Float32BufferAttribute(pos, 3)); geo.setAttribute('color', new THREE.Float32BufferAttribute(col, 3)); geo.setIndex(idx); geo.computeVertexNormals();
        g.add(new THREE.Mesh(geo, mats.plate));
      } });
    });

    // ---------- dorsal crest: soft pink ridge (juvenile) -> layered razor blades + a tall sail (titan), visible from the game camera ----------
    C.addFeature({ parent: nodes.spine, memo: 0.02, build(Pm, m, g) {
      const gm = clamp(m / 3); if (m < 0.3) return;
      const TY = C.TR[1][1], geos = [], dots = [], mx = Pm.look.mix, cg = gradFn(hexOf(frillRoot(mx)), hexOf(frillTip(mx))), sail = ramp(m, 2.0, 3.0), outer = ramp(m, 1.9, 2.6);
      const rows = [[0, 1.0, 0, 8], [0.4, 0.75, 0.45, 5], [-0.4, 0.75, 0.45, 5]];   // x offset, size, lean-out, count
      if (outer > 0.05) rows.push([0.78, 0.55 * outer, 0.7, 4], [-0.78, 0.55 * outer, 0.7, 4]);
      rows.forEach(([x, k, lean, cnt], ri) => {
        if (ri > 0 && m < 0.8) return;
        for (let i = 0; i < cnt; i++) {
          const u = cnt === 1 ? 0 : i / (cnt - 1), prof = 0.55 + 0.45 * Math.sin(Math.PI * (0.12 + 0.8 * u));
          const a = at('torso', m, [x * (1 + 0.3 * u), 0.95 - 1.4 * u, -0.35 - 0.65 * u]), n = new V3(...a.n);
          const h = 0.6 * Math.pow(gm, 1.15) * prof * k * (ri === 0 && i < 3 ? 1 + 0.9 * sail : 1), w = h * (0.62 - 0.12 * gm) + 0.004; if (h < 0.05) continue;
          const yaw = ri === 0 ? (gm < 0.3 ? 0 : (i % 2 ? 0.7 : -0.7) * ramp(gm, 0.3, 0.5)) : Math.sign(x) * 0.9;
          const d = new V3(Math.sign(x) * lean, 1.0, -0.4).addScaledVector(n, 0.35).normalize(), wv = new V3(Math.sin(yaw) * 0.9, 0, -Math.cos(yaw));
          const g1 = tube((t) => [0.38 * h * t * t, h * t, 0], (t) => w * 0.5 * Math.pow(1 - t, 0.85) * (0.6 + 0.4 * Math.min(1, t * 4)) + 1e-4, { rings: 6, sides: 6, aspect: 0.2, ref: [1, 0, 0], capStart: true, color: (t) => cg(t) });
          const bp = [a.p[0] - n.x * 0.03, a.p[1] - TY - n.y * 0.03, a.p[2] - n.z * 0.03];
          geos.push(place(g1, bp, d, wv));
          // photophore row along the crest base (mature forms)
          if (ri === 0 && m > 1.2) { const dk = ramp(m, 1.2, 2.4), rr = (0.03 + 0.02 * (1 - u)) * dk; const sg = new THREE.SphereGeometry(rr, 8, 6); sg.translate(bp[0] + n.x * 0.05, bp[1] + n.y * 0.05, bp[2] + n.z * 0.05); dots.push(sg); }
        }
      });
      if (geos.length) g.add(new THREE.Mesh(mergeGeos(geos), mats.plate));
      if (dots.length) g.add(new THREE.Mesh(mergeGeos(dots), spotM));
    } });

    // ---------- titan armour: shoulder pauldron blades (spine) + forearm blades (elbows), bone-white swept spikes ----------
    C.addFeature({ parent: nodes.spine, build(Pm, m, g) {
      const gs = ramp(m, 2.0, 3.0); if (gs < 0.05) return;
      const TY = C.TR[1][1], geos = [];
      for (const s of [-1, 1]) [[1.0, 0.42, -0.1, 1.0, 0.5], [0.9, 0.28, -0.55, 0.8, 0.8], [1.0, 0.5, 0.35, 0.65, 0.3]].forEach(([x, y, z, k, back]) => {
        const a = at('torso', m, [s * x, y, z]), n = new V3(...a.n), d = new V3(s * 1.0, 0.7, -back * 0.7).addScaledVector(n, 0.25).normalize();
        geos.push(place(horn(0.78 * k * gs, 0.095 * Math.sqrt(k) * (0.4 + 0.6 * gs), { curve: 0.3, rings: 10, sides: 7, col: hornCol }), [a.p[0] - n.x * 0.04, a.p[1] - TY - n.y * 0.04, a.p[2] - n.z * 0.04], d, new V3(s, 0, 0)));
      });
      g.add(new THREE.Mesh(mergeGeos(geos), mats.feat));
    } });
    [C.parts.armL.el, C.parts.armR.el].forEach((el, ai) => {
      C.addFeature({ parent: el, build(Pm, m, g) {
        const gs = ramp(m, 2.0, 3.0); if (gs < 0.05) return;
        const r = Pm.arms.r, geos = [];
        geos.push(place(horn(0.5 * gs, 0.055 * (0.4 + 0.6 * gs), { curve: 0.25, rings: 8, sides: 6, col: hornCol }), [0, -0.1, -r * 0.85], new V3(0, -0.3, -1), new V3(1, 0, 0)));
        g.add(new THREE.Mesh(mergeGeos(geos), mats.feat));
      } });
    });
    // hip fairings: skin-material domes bury the open tops of the leg tubes (the hard rear-thigh tabs)
    [C.parts.legL.thigh, C.parts.legR.thigh].forEach((th) => {
      C.addFeature({ parent: th, build(Pm, m, g) {
        const r = Pm.legs.r1; g.add(new THREE.Mesh(ellG(0, 0.02, 0, r * 1.0, r * 0.7, r * 1.0, 14), mats.skin));
      } });
    });

    // ---------- eye lids: flat colour-matched material so the brow reads as a hood, not a pale bump ----------
    const lidM = new THREE.MeshStandardMaterial({ color: 0x103038, roughness: 0.85, metalness: 0.0 });
    (C.eyes || []).forEach((e) => { e.lid.material = lidM; });

    // belly ramp: cream -> pale mint -> teal -> deep teal (one hue family so the in-between forms stay clean, never grey-beige)
    const BELLY = [[0, new Col(0xf6ead0)], [0.4, new Col(0xa9ddd0)], [0.8, new Col(0x3b8486)], [1, new Col(0x2c5a5e)]];
    const setBelly = (out, mx) => { let i = 0; while (i < BELLY.length - 2 && mx > BELLY[i + 1][0]) i++; const [a, ca] = BELLY[i], [b, cb] = BELLY[i + 1]; out.copy(ca).lerp(cb, clamp((mx - a) / (b - a))); };

    const SKIN = [[0, new Col('#58b8c8')], [0.55, new Col('#2c8fa0')], [0.8, new Col('#14535e')], [1, new Col('#0b2a30')]];
    const setSkin = (out, mx) => { let i = 0; while (i < SKIN.length - 2 && mx > SKIN[i + 1][0]) i++; const [a, ca] = SKIN[i], [b, cb] = SKIN[i + 1]; out.copy(ca).lerp(cb, clamp((mx - a) / (b - a))); };

    let enginePlates = null;

    // ---------- animation ----------
    C.updates.push((M, st, dt, Pm) => {
      const mx = Pm.look.mix, mm = M.m;
      setBelly(C.U.uSkinB.value, mx); setSkin(C.U.uSkinA.value, mx);
      lidM.color.copy(C.U.uSkinA.value).multiplyScalar(0.85);
      C.U.uRimI.value = Math.min(C.U.uRimI.value, lerp(1.2, 0.3, mx));    // the roar must not bleach the dark hide to ice-blue
      tailGlow.value = C.U.uGlowAmt.value * 1.6; tailTint.value.setScalar(lerp(1, 0.72, ramp(mx, 0.3, 1)));
      if (!enginePlates) enginePlates = M.features.filter((ft) => !ft.__dm && (ft.parent === nodes.spine || tailBones.includes(ft.parent)));
      { const pk = ramp(mm, 0.5, 2.0); for (let i = 0; i < enginePlates.length; i++) { const gp = enginePlates[i].group; gp.visible = pk > 0.03; gp.scale.setScalar(Math.max(pk, 0.001)); } }   // engine plates grow out of the hide (no 'zipper' ticks on the cute back / tail)
      const t = st.t, gl = 0.5 + 0.5 * Math.sin(t * 2.4), lg = (Pm.lure || DEF.lure).glow, k = 0.95 + 0.25 * gl + st.breath * 0.7 + st.roar * 0.5 + st.charge * 0.5;
      if (lure.node) { lure.node.rotation.x = Math.sin(t * 1.7) * 0.1 + st.roar * 0.35 - st.speedN * 0.05; lure.node.rotation.z = Math.sin(t * 1.1) * 0.08; }
      const kw = clamp((k - 1.3) / 0.9);   // channels only reach white at the roar / breath peak
      shellM.color.setRGB(0.05 + 0.5 * kw, (0.8 + 0.2 * kw) * Math.min(k, 1.25), 1.0 * Math.min(k, 1.25)); coreM.color.setRGB(0.3 + 0.7 * kw, 0.95 + 0.05 * gl, 1.0).multiplyScalar(0.85 + 0.2 * Math.min(k, 1.3));
      haloM.opacity = clamp((0.32 + 0.3 * gl) * (0.6 + 0.4 * lg) * (1 + 0.3 * ramp(mm, 1.5, 3)) + st.roar * 0.3, 0, 1);
      if (lure.halo) lure.halo.scale.setScalar(lure.haloBase * (0.9 + 0.18 * gl + st.roar * 0.4 + st.breath * 0.3));
      if (lure.ring) { const ph = (t * 0.9) % 1; ringM.opacity = (lure.ringK || 0) * 0.28 * (1 - ph) * (0.6 + st.roar); lure.ring.scale.setScalar(lure.ringBase * (0.5 + 1.1 * ph)); }
      spotM.color.setRGB(0.08 * (0.8 + 0.4 * gl + st.breath * 1.2), 0.85 * (0.8 + 0.3 * gl + st.breath + 0.25 * Math.sin(t * 9) * st.speedN), 1.0 * (0.8 + 0.3 * gl + st.breath));
      const eg = ramp(mm, 1.3, 2.7); eyeHaloM.opacity = eg * (0.5 + 0.2 * gl + st.roar * 0.4 + st.breath * 0.3); for (let i = 0; i < eyeHalos.length; i++) eyeHalos[i].visible = eg > 0.02;
      const sharp = (Pm.frill || DEF.frill).sharp, amp = 0.05 + 0.04 * (1 - sharp) + st.roar * 0.14 + st.speedN * 0.05;
      for (let i = 0, pv = frills.pivots; i < pv.length; i++) {
        const p = pv[i];
        _e.set(Math.cos(t * 1.9 + p.ph) * amp * 0.7, 0, Math.sin(t * 2.3 + p.ph) * amp - p.side * st.roar * 0.2);
        p.node.quaternion.copy(p.base).multiply(_q.setFromEuler(_e));
      }
    });
  },
};
