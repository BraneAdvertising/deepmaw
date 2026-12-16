import * as THREE from 'three';
import { F } from '../monsterGeo.js';

// FERROX - Engine of Ruin. A war machine built in the shape of a monster.
// Boltkin: white enamel toy robot - cyan lens eyes in blue bezels, a bobbing antenna light, ear dials, a wind-up key and a power-plug tail.
// Proto Mk-I / Ferrox: bare steel, then gunmetal; bolted armour panels, a visor with a segmented scanning eye strip, an excavator-bucket jaw,
// exhaust stacks, a caged chest reactor, heat-sink fins.
// Siege Titan: layered pauldrons with upswept blades, twin shoulder cannons, five rows of glowing heat-sink fins, a blazing reactor, a bladed tail.
const clamp = (v, a = 0, b = 1) => Math.max(a, Math.min(b, v));
const ramp = (v, a, b) => { const t = clamp((v - a) / (b - a)); return t * t * (3 - 2 * t); };
const lerp = (a, b, t) => a + (b - a) * t;

export default {
  id: 'ferrox', name: 'FERROX', title: 'Engine of Ruin', ui: '#ff3a4a',
  forms: ['Boltkin', 'Proto Mk-I', 'Ferrox', 'Siege Titan'],
  colors: {
    skinCute: '#f2f5f8', bellyCute: 0xc2e2f8, skin: '#343a43', belly: 0x444b55, glow: '#ff3a4a', glowHex: 0xff3a4a, eyeCute: 0x52d2ff, eye: 0xff2a3a, blush: 0x86d4ff, rimCute: '#c8f2ff',
    plate: ['#3a404a', '#c8d0d8'], horn: ['#2b3038', '#c8d0d8'], tongue: 0x2a2e36, mouth: 0x14161b,
  },
  // few, large cells + a low bump read as bolted hull panels; thin crack lines = glowing seams
  skin: { cells: 6, crack: 0.05, veins: 0.22, tile: 0.8, style: 'panel', pat: 0.3, patC: [0.7, 0.7, 0.74], gloss: 0.25, bumpH: [0.012, 0.003, 0.0012] },   /* flat plating, bevelled seams, brushed grain */
  keys: [
    { // 0 Boltkin: round toy robot
      head: { snoutL: 0.03, snoutR: 0.2, snoutH: 0.8, cheek: 0.14, jawD: 0.13, jawW: 0.9 },
      eye: { size: 2.0, dir: [0.5, 0.08, 0.86], hl: 1.15 },
      tail: { l: 0.7, r0: 0.2, r1: 0.07, curl: 0.3 },
      tooth: { size: 0, show: 0 }, claw: { size: 0.18 }, plate: { size: 0 }, horn: { size: 0 },
      look: { glow: 0.0, bump: 0.1, rim: 0.1 },
    },
    { // 1 Proto Mk-I: bare steel prototype, first armour + visor
      head: { s: 1.26, snoutL: 0.2, snoutR: 0.25, snoutH: 0.6, taper: 0.95, cheek: 0.15, brow: 0.5, jawD: 0.2, jawW: 1.05, skull: [0.48, 0.44, 0.5] },
      eye: { size: 0.9, lid: 0, tilt: 0, slit: 0 },
      torso: { w: 0.66, waist: 0.56, chest: 0.8, sh: 0.42 },
      tail: { l: 1.3, r0: 0.3, r1: 0.07 },
      tooth: { size: 0, show: 0 }, claw: { size: 0.55 }, plate: { size: 0 }, horn: { size: 0 }, cute: 0.2,
      look: { mix: 0.5, glow: 0.18, bump: 0.18, rim: 0.12 },
    },
    { // 2 Ferrox: battle unit
      head: { s: 1.24, snoutL: 0.34, snoutR: 0.27, snoutH: 0.55, taper: 0.97, cheek: 0.17, brow: 0.9, jawD: 0.24, jawW: 1.08, skull: [0.55, 0.44, 0.57] },
      eye: { size: 0.8, lid: 0, tilt: 0, slit: 0 },
      torso: { w: 0.84, waist: 0.62, sh: 0.56, chest: 1.1, back: 0.7, hip: 0.6 },
      arms: { r: 0.26, x: 1.05, hand: 1.7 }, legs: { r1: 0.52, x: 0.55 }, neck: { l: 0.22 },
      tooth: { size: 0, show: 0 }, claw: { size: 0.9 }, plate: { size: 0 }, horn: { size: 0 },
      look: { mix: 0.85, glow: 0.32, bump: 0.24, rim: 0.07 },
    },
    { // 3 Siege Titan
      head: { s: 1.28, snoutL: 0.44, snoutR: 0.28, snoutH: 0.52, taper: 0.98, cheek: 0.2, brow: 1.2, jawD: 0.27, jawW: 1.1, skull: [0.6, 0.45, 0.62] },
      eye: { size: 0.8, lid: 0, tilt: 0, slit: 0 },
      torso: { w: 1.0, waist: 0.68, sh: 0.76, chest: 1.36, back: 1.1, hip: 0.72 },
      arms: { r: 0.33, x: 1.26, hand: 2.05 }, legs: { r1: 0.6, x: 0.62 }, neck: { l: 0.32 },
      tooth: { size: 0, show: 0 }, claw: { size: 1.2 }, plate: { size: 0 }, horn: { size: 0 },
      look: { mix: 1.0, glow: 0.5, bump: 0.3, rim: 0.07 },
    },
  ],
  horns: [],   // no organic horns: sensor fins / antennae are built in features()

  // extra head volume (strength follows h.brow so the toy head stays a perfect ball): visor shelf, jaw-hinge block, rear housing
  headExtra(h) {
    const s = clamp(h.brow, 0, 1.25);
    if (s < 0.05) return () => 9;
    const [sx, sy, sz] = h.skull, ym = h.ym;
    return F.union(0.06,
      F.ell(0, h.cy + sy * 0.66, h.cz + sz * 0.46, sx * 0.74, 0.05 + 0.04 * s, 0.2 + 0.06 * s),
      F.ell(sx * 0.86, ym + 0.19, 0.04, 0.05 + 0.05 * s, 0.12 + 0.04 * s, 0.24 + 0.05 * s),
      F.ell(0, h.cy + sy * 0.15, h.cz - sz * 0.72, sx * 0.62, sy * 0.6, 0.12 + 0.08 * s));
  },

  features(C) {
    const { THREE, Geo, mats, nodes, at } = C, { tube, mergeGeos } = Geo;
    const V3 = THREE.Vector3, M4 = THREE.Matrix4, Col = THREE.Color, Quat = THREE.Quaternion;
    const v = (x, y, z) => new V3(x, y, z);
    const UP = v(0, 1, 0), DOWN = v(0, -1, 0), RIGHT = v(1, 0, 0), FWD = v(0, 0, 1), BACK = v(0, 0, -1), ZERO = v(0, 0, 0);
    const WHITE = new Col(1, 1, 1), GLASS = new Col('#05060a');
    const _X = new V3(), _Y = new V3(), _Z = new V3(), _m4 = new M4(), _q = new Quat(), _t = new V3();
    const TYs = C.TR[1][1], TYc = C.TR[2][1];

    // every feature is memoised: when the growth value moved < 0.02 since its last build the previous meshes are re-attached
    const addF0 = C.addFeature;
    const addF = (f) => {
      const b = f.build; let last = -9, kids = null;
      f.build = function (Pm, m, g, C2) { if (kids && Math.abs(m - last) < 0.02) { for (let i = 0; i < kids.length; i++) g.add(kids[i]); return; } b.call(this, Pm, m, g, C2); last = m; kids = g.children.slice(); };
      return addF0(f);
    };

    // ---------- materials (created once per monster) ----------
    // armour: the engine's vertex-colour feature material (keeps the evolve flash / rim / hurt response), made faceted + metallic
    const armM = mats.plate; armM.flatShading = true; armM.metalness = 0.75; armM.roughness = 0.38; armM.needsUpdate = true;
    const coreM = new THREE.MeshBasicMaterial({ color: 0xffffff }), eyeM = new THREE.MeshBasicMaterial({ color: 0xffffff }), scanM = new THREE.MeshBasicMaterial({ color: 0xffffff });
    const ventM = new THREE.MeshBasicMaterial({ color: 0xffffff }), lightM = new THREE.MeshBasicMaterial({ color: 0xffffff });

    // ---------- palette ramps over look.mix (0 toy -> 1 titan) ----------
    const mkRamp = (stops) => { const cs = stops.map(([t, h]) => [t, new Col(h)]); return (mx, out) => { let i = 0; while (i < cs.length - 2 && mx > cs[i + 1][0]) i++; const a = cs[i], b = cs[i + 1]; return out.copy(a[1]).lerp(b[1], clamp((mx - a[0]) / (b[0] - a[0]))); }; };
    const R_SKIN = mkRamp([[0, '#f2f5f8'], [0.5, '#6d7682'], [0.85, '#3f454f'], [1, '#343a43']]);
    const R_BELLY = mkRamp([[0, '#c2e2f8'], [0.5, '#5c6571'], [1, '#444b55']]);
    const R_ARM = mkRamp([[0, '#e4eaf1'], [0.5, '#aab3be'], [0.85, '#7c8591'], [1, '#727b87']]);
    const R_ARM2 = mkRamp([[0, '#cbd5e0'], [0.5, '#4d555f'], [0.85, '#2a2e36'], [1, '#23272e']]);
    const R_ACC = mkRamp([[0, '#3fb0f4'], [0.5, '#f0701c'], [0.85, '#e0282a'], [1, '#d4141f']]);
    const R_DARK = mkRamp([[0, '#7c8b9b'], [0.5, '#2c3038'], [1, '#0f1115']]);
    const R_STEEL = mkRamp([[0, '#f6f9fc'], [0.5, '#d0d6dd'], [1, '#b4bcc6']]);
    const R_GLOW = mkRamp([[0, '#86e4ff'], [0.25, '#ffc8a8'], [0.5, '#ff3a3a'], [1, '#ff2a3a']]);
    const pal = (mx) => { const acc = R_ACC(mx, new Col()), dark = R_DARK(mx, new Col()); return { arm: R_ARM(mx, new Col()), arm2: R_ARM2(mx, new Col()), acc, dark, steel: R_STEEL(mx, new Col()), jnt: acc.clone().lerp(dark, ramp(mx, 0.2, 0.65)) }; };

    // ---------- geometry helpers (every part: position + normal + color, so anything merges with anything) ----------
    const paint = (g, c) => { if (g.attributes.uv) g.deleteAttribute('uv'); const n = g.attributes.position.count, a = new Float32Array(n * 3); for (let i = 0; i < n; i++) { a[i * 3] = c.r; a[i * 3 + 1] = c.g; a[i * 3 + 2] = c.b; } g.setAttribute('color', new THREE.BufferAttribute(a, 3)); return g; };
    // box; o.tx / o.tz taper the +Y face, o.shx / o.shz shear it, o.base puts the -Y face on y = 0
    const box = (w, h, d, c, o) => {
      const g = new THREE.BoxGeometry(w, h, d);
      if (o) { const P = g.attributes.position, tx = o.tx ?? 1, tz = o.tz ?? 1, sx = o.shx || 0, sz = o.shz || 0; for (let i = 0; i < P.count; i++) if (P.getY(i) > 0) P.setXYZ(i, P.getX(i) * tx + sx, P.getY(i), P.getZ(i) * tz + sz); if (o.base) g.translate(0, h / 2, 0); }
      return paint(g, c);
    };
    const cyl = (rBot, rTop, h, c, sides = 10, base = false) => { const g = new THREE.CylinderGeometry(rTop, rBot, h, sides); if (base) g.translate(0, h / 2, 0); return paint(g, c); };
    const ring = (R, r, c, tub = 14, rad = 6) => paint(new THREE.TorusGeometry(R, r, rad, tub), c);          // axis +Z
    const kite = (W, L, t, c) => { const g = new THREE.ConeGeometry(1, 1, 4); g.translate(0, 0.5, 0); g.scale(W, L, t); return paint(g, c); };   // flat 4-sided spike along +Y, edges on +-X
    const tooth = (w, h, c) => box(w, h, w * 0.75, c, { tx: 0.22, tz: 0.35, base: true });
    const tr = (g, x, y, z) => { g.translate(x, y, z); return g; };
    // local Y = d, local X ~ w
    const place = (g, pos, d, w) => {
      _Y.copy(d).normalize(); _X.copy(w).addScaledVector(_Y, -w.dot(_Y)); if (_X.lengthSq() < 1e-8) _X.set(1, 0, 0).addScaledVector(_Y, -_Y.x); _X.normalize(); _Z.crossVectors(_X, _Y);
      _m4.makeBasis(_X, _Y, _Z); _m4.setPosition(pos.x, pos.y, pos.z); g.applyMatrix4(_m4); return g;
    };
    // local Z = n (outward), local Y ~ up
    const face = (g, pos, n, up) => {
      _Z.copy(n).normalize(); _Y.copy(up).addScaledVector(_Z, -up.dot(_Z)); if (_Y.lengthSq() < 1e-8) _Y.set(0, 0, -1).addScaledVector(_Z, _Z.z); _Y.normalize(); _X.crossVectors(_Y, _Z);
      _m4.makeBasis(_X, _Y, _Z); _m4.setPosition(pos.x, pos.y, pos.z); g.applyMatrix4(_m4); return g;
    };
    // local X = xDir, local Z ~ n
    const along = (g, pos, xDir, n) => {
      _X.copy(xDir).normalize(); _Z.copy(n).addScaledVector(_X, -n.dot(_X)).normalize(); _Y.crossVectors(_Z, _X);
      _m4.makeBasis(_X, _Y, _Z); _m4.setPosition(pos.x, pos.y, pos.z); g.applyMatrix4(_m4); return g;
    };
    const rod = (a, b, r, c, sides = 6) => { const d = b.clone().sub(a); return place(cyl(r, r, d.length(), c, sides), a.clone().add(b).multiplyScalar(0.5), d, Math.abs(d.x) > 0.9 * d.length() ? UP : RIGHT); };
    const sp = (part, m, x, y, z) => { const a = at(part, m, [x, y, z]); return { p: v(a.p[0], a.p[1], a.p[2]), n: v(a.n[0], a.n[1], a.n[2]).normalize() }; };
    const off = (a, d) => a.p.clone().addScaledVector(a.n, d);
    const addMesh = (g, list, mat) => { if (list.length) g.add(new THREE.Mesh(mergeGeos(list), mat)); };
    const lipAt = (part, m, z) => { const i = Math.min(2, Math.floor(m)), f = m - i; return lerp(C.lip(part, i, z), C.lip(part, i + 1, z), f); };
    const frontAt = (part, m) => { const i = Math.min(2, Math.floor(m)), f = m - i; return lerp(C.frontZ(part, i), C.frontZ(part, i + 1), f); };

    // =====================================================================================================
    // HEAD
    // =====================================================================================================
    // toy hardware: ear dials (later the sensor-fin mounts), temple bolts, lens bezels, antenna with a light
    const ant = { piv: null };
    addF({ parent: nodes.head, build(Pm, m, g) {
      const P = pal(Pm.look.mix), geos = [], gm = ramp(m, 0.4, 1.6);
      for (const s of [-1, 1]) {
        const a = sp('head', m, s, -0.02, 0.0), rE = 0.12 + 0.04 * gm;
        geos.push(place(cyl(rE, rE * 0.86, 0.07, P.jnt, 10), off(a, 0.015), a.n, UP));
        geos.push(place(cyl(rE * 0.45, rE * 0.38, 0.035, P.steel, 6), off(a, 0.06), a.n, UP));
        const b = sp('head', m, s * 0.5, 0.78, 0.42);
        geos.push(place(cyl(0.034, 0.03, 0.03, P.steel, 6), off(b, 0.008), b.n, UP));
      }
      const kb = 1 - ramp(m, 0.42, 0.62);
      if (kb > 0.05) for (const e of C.eyes) { const r = e.g.scale.x, tg = ring(0.97, 0.12, P.acc, 20, 6); tg.translate(0, 0, 0.32); _m4.compose(e.g.position, e.g.quaternion, _Z.set(r, r, r)); tg.applyMatrix4(_m4); geos.push(tg); }
      addMesh(g, geos, armM);
      const k0 = 1 - ramp(m, 0.45, 1.0); ant.piv = null;
      if (k0 > 0.04) {
        const a = sp('head', m, 0, 1, 0.04), piv = new THREE.Group(); piv.position.copy(a.p).addScaledVector(a.n, -0.012); piv.scale.setScalar(k0);
        piv.add(new THREE.Mesh(mergeGeos([cyl(0.055, 0.032, 0.045, P.acc, 8, true), tr(cyl(0.011, 0.011, 0.23, P.steel, 5, true), 0, 0.04, 0)]), armM));
        const bulb = new THREE.Mesh(new THREE.SphereGeometry(0.05, 10, 8), lightM); bulb.position.set(0, 0.3, 0); piv.add(bulb);
        g.add(piv); ant.piv = piv;
      }
    } });

    // visor + helm: glass band, segmented eye strip, brow hood, crest fins, cheek plates, sensor fins, muzzle plate + glowing grille, upper teeth, furnace throat
    const visor = { pts: [], qs: [], pip: null };
    addF({ parent: nodes.head, build(Pm, m, g) {
      const gm = ramp(m, 0.4, 1.0); visor.pip = null; if (gm < 0.04) return;
      const P = pal(Pm.look.mix), gt = ramp(m, 1.0, 3.0), g3 = ramp(m, 2.0, 2.9), arm = [], glow = [], vent = [];
      const H = Pm.head, ym = H.ym;
      // --- visor band (rays fanned across the face; low in the middle, high at the temples = a scowl) ---
      const N = 9, fMax = 1.04, pts = [], nrm = [];
      for (let i = 0; i < N; i++) { const u = i / (N - 1) * 2 - 1, f = u * fMax, a = sp('head', m, Math.sin(f), lerp(0.3, 0.5, Math.pow(Math.abs(u), 1.3)) + 0.03 * gt, Math.cos(f)); pts.push(a.p); nrm.push(a.n); }
      const hV = (0.085 + 0.02 * gt) * gm, hB = (0.06 + 0.045 * gt) * gm;
      visor.pts.length = 0; visor.qs.length = 0;
      for (let i = 0; i < N; i++) {
        const tx = _t.subVectors(pts[Math.min(N - 1, i + 1)], pts[Math.max(0, i - 1)]).clone(), w = tx.length() / (i === 0 || i === N - 1 ? 1 : 2), n = nrm[i];
        arm.push(along(box(w * 1.22, hV * 1.55, 0.05, GLASS), pts[i].clone().addScaledVector(n, -0.004), tx, n));
        glow.push(along(box(w * 0.72, hV * 0.5, 0.03, WHITE), pts[i].clone().addScaledVector(n, 0.014), tx, n));
        // brow hood segment above, lower rim below
        arm.push(along(box(w * 1.25, hB, 0.1 + 0.03 * gt, i === (N - 1) / 2 ? P.acc : P.arm), pts[i].clone().addScaledVector(n, 0.03).add(v(0, hV * 0.78 + hB * 0.5, 0)), tx, n));
        arm.push(along(box(w * 1.25, 0.03, 0.075, P.arm2), pts[i].clone().addScaledVector(n, 0.012).add(v(0, -hV * 0.78 - 0.012, 0)), tx, n));
        visor.pts.push(pts[i].clone().addScaledVector(n, 0.03)); visor.qs.push(new Quat().setFromRotationMatrix(_m4));
      }
      // --- crest fins over the skull ---
      for (let i = 0; i < 4; i++) {
        const u = i / 3, a = sp('head', m, 0, 0.95 - 0.85 * u, 0.4 - 1.3 * u), hh = (0.05 + 0.2 * gt) * (0.7 + 0.5 * Math.sin(Math.PI * (0.15 + 0.7 * u))) * gm * (i === 0 ? 1 + 0.9 * g3 : 1), w = 0.19 + 0.06 * gt;
        arm.push(place(box(w, hh, 0.035, i === 0 ? P.acc : P.arm2, { tx: 0.45, shx: w * 0.4, base: true }), off(a, -0.02), v(0, 1, -0.3).addScaledVector(a.n, 0.5), BACK));
      }
      for (const s of [-1, 1]) {
        // cheek plate
        const c = sp('head', m, s, -0.34, 0.3); arm.push(face(box(0.26 + 0.1 * gt, 0.2 + 0.06 * gt, 0.05, P.arm, { tx: 0.7 }), off(c, 0.0), c.n, UP));
        // swept sensor fins from the ear dials (+ a second pair on the titan, + one whip aerial)
        const e = sp('head', m, s, -0.02, 0.0), L = 0.2 * gm + 0.44 * gt, w = 0.13 + 0.05 * gt, base = off(e, 0.03);
        arm.push(place(box(w, L, 0.03, P.arm2, { tx: 0.28, shx: w * 0.45, base: true }), base, v(s * 0.42, 1, -0.5), BACK));
        arm.push(place(box(w * 0.5, L * 0.3, 0.036, P.acc, { tx: 0.8, shx: w * 0.13, base: true }), base, v(s * 0.42, 1, -0.5), BACK));
        if (g3 > 0.05) arm.push(place(box(0.11, 0.5 * g3, 0.03, P.arm2, { tx: 0.25, shx: 0.06, base: true }), base.clone().add(v(0, -0.04, -0.02)), v(s * 0.95, 0.22, -0.6), BACK));
        if (s > 0 && gt > 0.05) arm.push(place(cyl(0.011, 0.006, 0.3 + 0.35 * gt, P.steel, 5, true), base.clone().add(v(0, 0.02, 0.06)), v(s * 0.2, 1, -0.12), RIGHT));
      }
      // --- muzzle: bridge plate + radiator grille (glows with the vents) ---
      const R = H.snoutR, z0 = H.cz + H.skull[2] * 0.42, z1 = z0 + 0.14 + H.snoutL + R * 0.8, yS = ym + 0.05 + R * H.snoutH, top = yS + R * H.snoutH, Tp = H.taper;
      { const len = Math.max(0.08, (z1 - z0) * 0.72); arm.push(place(box(R * 1.25, len, 0.05, P.arm, { tx: 0.72 }), v(0, top + 0.004, lerp(z0, z1, 0.62)), v(0, -0.05, 1), RIGHT)); }
      for (const s of [-1, 1]) {
        const nS = 4, span = (z1 - z0) * 0.5;
        arm.push(place(box(span * 1.9, R * H.snoutH * 1.5, 0.036, P.arm2, { tx: 0.86 }), v(s * R * (1 - (1 - Tp) * 0.55) * 0.985, yS + 0.012, lerp(z0, z1, 0.55)), UP, FWD));
        for (let j = 0; j < nS; j++) { const tt = 0.3 + 0.5 * j / (nS - 1), z = lerp(z0, z1, tt), Rz = R * (1 - (1 - Tp) * tt); vent.push(place(box(0.036, R * H.snoutH * 0.9, 0.05, WHITE), v(s * Rz * 0.985, yS + 0.01, z), v(0, 1, -0.3), FWD)); }
      }
      // --- nose plate with two glowing nostril slots ---
      const zF = frontAt('head', m);
      arm.push(face(box(R * 1.35, R * H.snoutH * 1.15, 0.045, P.arm, { tx: 0.78 }), v(0, yS + 0.025, zF + 0.004), v(0, 0.3, 1), UP));
      for (const s of [-1, 1]) vent.push(face(box(0.03, R * H.snoutH * 0.42, 0.03, WHITE), v(s * R * 0.3, yS + 0.05, zF + 0.022), v(0, 0.3, 1), v(s * 0.3, 1, 0)));
      // --- upper teeth (inside the bucket when the jaw is shut) ---
      const tw = 0.045 + 0.025 * gt, tH = (0.04 + 0.07 * gt) * gm;
      for (const s of [-1, 1]) for (let j = 0; j < 4; j++) { const z = lerp(zF - 0.14, 0.3, j / 3), hw = lipAt('head', m, z) - 0.04; if (hw < 0.03) continue; arm.push(place(tooth(tw, tH * (1 - 0.1 * j), P.steel), v(s * hw, ym + 0.012, z), DOWN, FWD)); }
      { const hwF = lipAt('head', m, zF - 0.1); for (const q of [-0.6, -0.2, 0.2, 0.6]) arm.push(place(tooth(tw, tH, P.steel), v(q * hwF, ym + 0.012, zF - 0.06 - 0.04 * Math.abs(q)), DOWN, RIGHT)); }
      addMesh(g, arm, armM); addMesh(g, glow, eyeM); addMesh(g, vent, ventM);
      // scanner pip that sweeps the eye strip
      const pip = new THREE.Mesh(new THREE.BoxGeometry(0.07, hV * 0.86, 0.045), scanM); pip.position.copy(visor.pts[4]); pip.quaternion.copy(visor.qs[4]); g.add(pip); visor.pip = pip;
    } });

    // excavator-bucket jaw: edge rails, chisel teeth, front blade, chin plate, hinge discs + pistons
    addF({ parent: nodes.jaw, part: 'jaw', build(Pm, m, g) {
      const gm = ramp(m, 0.45, 1.1); if (gm < 0.04) return;
      const P = pal(Pm.look.mix), gt = ramp(m, 1.0, 3.0), H = Pm.head, ym = H.ym, zF = frontAt('jaw', m), arm = [];
      const NZ = 5, zs = []; for (let j = 0; j < NZ; j++) zs.push(lerp(zF - 0.1, 0.22, j / (NZ - 1)));
      for (const s of [-1, 1]) {
        for (let j = 0; j < NZ - 1; j++) {
          const xa = lipAt('jaw', m, zs[j]), xb = lipAt('jaw', m, zs[j + 1]); if (xa < 0.03 || xb < 0.03) continue;
          const pa = v(s * xa, ym - 0.045, zs[j]), pb = v(s * xb, ym - 0.045, zs[j + 1]), d = pb.clone().sub(pa);
          arm.push(place(box(d.length() * 1.1, 0.085 + 0.02 * gt, 0.045, j % 2 ? P.arm : P.arm2), pa.clone().add(pb).multiplyScalar(0.5), UP, d));
          arm.push(place(tooth(0.05 + 0.03 * gt, (0.045 + 0.1 * gt) * gm * (1 - 0.14 * j), P.steel), v(s * (xa + 0.012), ym - 0.012, zs[j] - 0.01), v(s * 0.14, 1, 0.08), d));
        }
        // hinge disc + piston
        const a = sp('jaw', m, s, 0.15, -0.9), hp = v(a.p.x + s * 0.012, ym - 0.03, a.p.z + 0.04), rH = 0.07 + 0.03 * gt;
        arm.push(place(cyl(rH, rH * 0.9, 0.06, P.jnt, 10), hp, v(s, 0, 0), UP)); arm.push(place(cyl(rH * 0.4, rH * 0.34, 0.03, P.steel, 6), hp.clone().add(v(s * 0.04, 0, 0)), v(s, 0, 0), UP));
        if (gt > 0.08) { const zm = lerp(hp.z, zF, 0.55), q = v(s * (lipAt('jaw', m, zm) + 0.03), ym - 0.085, zm), q0 = hp.clone().add(v(s * 0.03, -0.02, 0.03));
          arm.push(rod(q0, q, 0.018 + 0.006 * gt, P.steel)); arm.push(rod(q0, q0.clone().lerp(q, 0.5), 0.03 + 0.008 * gt, P.dark)); }
      }
      // front blade + teeth
      const xF = lipAt('jaw', m, zF - 0.1), hF = 0.1 + 0.03 * gt;
      arm.push(tr(box(xF * 2 + 0.05, hF, 0.07, P.acc), 0, ym - hF * 0.5 - 0.002, zF - 0.02));
      for (const q of [-0.78, -0.26, 0.26, 0.78]) arm.push(place(tooth(0.055 + 0.035 * gt, (0.055 + 0.13 * gt) * gm, P.steel), v(q * xF, ym - 0.014, zF + 0.012), v(0, 1, 0.22), RIGHT));
      // chin plate
      const c = sp('jaw', m, 0, -1, 0.25); arm.push(face(box(0.2 + 0.06 * gt, 0.2 + 0.1 * gt, 0.04, P.arm2, { tx: 0.7 }), off(c, 0.0), c.n, FWD));
      addMesh(g, arm, armM);
      // furnace grate on the mouth floor: sits above the lip plane, so it is inside the muzzle until the jaw drops
      const vent = [];
      { const sg = new THREE.SphereGeometry(1, 10, 8); sg.scale(0.13 + 0.03 * gt, 0.09, 0.15); sg.translate(0, ym + 0.025, 0.2); vent.push(paint(sg, WHITE)); }
      for (let j = 0; j < 3; j++) { const z = lerp(0.38, zF - 0.17, j / 2), hw = lipAt('jaw', m, z) - 0.06; if (hw > 0.04) vent.push(tr(box(hw * 1.5, 0.032, 0.05, WHITE), 0, ym + 0.036, z)); }
      addMesh(g, vent, ventM);
    } });

    // neck: hydraulic rams either side of the spine conduit
    addF({ parent: nodes.neck, build(Pm, m, g) {
      const g2 = ramp(m, 1.2, 2.2); if (g2 < 0.05) return;
      const P = pal(Pm.look.mix), N = Pm.neck, arm = [];
      for (const s of [-1, 1]) for (const [zz, k] of [[-0.5, 1], [0.35, 0.8]]) {
        const a = v(s * N.r * 0.86, -0.1, zz * N.r), b = v(s * N.r * 0.8, N.l + 0.06, zz * N.r * 0.9);
        arm.push(rod(a, b, 0.026 * k * g2 + 0.008, P.steel)); arm.push(rod(a, a.clone().lerp(b, 0.55), 0.042 * k * g2 + 0.01, P.dark));
      }
      addMesh(g, arm, armM);
    } });

    // =====================================================================================================
    // TORSO (one computation, split over the spine and chest bones)
    // =====================================================================================================
    const TOR = { m: -9, out: null };
    const torsoParts = (Pm, m) => {
      if (TOR.out && TOR.m === m) return TOR.out;
      const out = { spine: { arm: [], vent: [], core: [] }, chest: { arm: [], vent: [], core: [] } };
      const put = (kind, geo, y) => { const b = y > 0.82 ? 'chest' : 'spine'; geo.translate(0, -(b === 'chest' ? TYc : TYs), 0); out[b][kind].push(geo); };
      const mx = Pm.look.mix, P = pal(mx), T = Pm.torso, h = T.h;
      const g1 = ramp(m, 0.5, 1.2), g2 = ramp(m, 1.2, 2.2), g3 = ramp(m, 2.0, 3.0), gt = ramp(m, 1.0, 3.0);
      // --- chest light -> caged reactor ---
      {
        const ry = -0.12 + 0.42 * ramp(m, 0.2, 1.0), a = sp('torso', m, 0, ry, 1), rR = 0.085 + 0.02 * g1 + 0.045 * g2 + 0.06 * g3, y = a.p.y;
        put('arm', place(cyl(rR * 1.34, rR * 1.2, 0.08, P.jnt, 10), off(a, 0.0), a.n, UP), y);
        put('core', place(cyl(rR, rR * 0.88, 0.05, WHITE, 10), off(a, 0.036), a.n, UP), y);
        const kc = 1 - ramp(m, 0.3, 0.8);   // toy only: porthole ring + two push buttons
        if (kc > 0.05) {
          put('arm', face(ring(rR * 2.0, 0.02 * kc, P.acc, 18, 5), off(a, -0.016), a.n, UP), y);
          for (const [q, cc] of [[-1, P.acc], [1, P.steel]]) { const b = sp('torso', m, q * 0.17, ry - 0.36, 1); put('arm', place(cyl(0.036 * kc, 0.03 * kc, 0.03, cc, 8), off(b, 0.008), b.n, UP), b.p.y); }
        }
        if (g1 > 0.05) for (const q of [-0.4, 0.4]) put('arm', face(box(rR * 2.3, rR * 0.17, 0.03, P.dark), off(a, 0.066).add(v(0, q * rR, 0)), a.n, UP), y);
        if (g2 > 0.05) {
          const tu = UP.clone().addScaledVector(a.n, -a.n.y).normalize(), tr2 = tu.clone().cross(a.n);
          for (let q = 0; q < 4; q++) { const ang = Math.PI / 4 + q * Math.PI / 2, rad = tr2.clone().multiplyScalar(Math.cos(ang)).addScaledVector(tu, Math.sin(ang));
            put('arm', face(box(rR * 0.95, rR * 1.15 * g2, 0.075, q < 2 ? P.arm : P.arm2, { tx: 0.5 }), off(a, 0.02).addScaledVector(rad, rR * 1.8), a.n, rad), y); }
        }
      }
      if (g1 > 0.05) {
        // --- pectoral plates + hazard stripe ---
        for (const s of [-1, 1]) {
          const a = sp('torso', m, s * 0.78, 0.58, 0.8), w = T.chest * 0.52 * (0.6 + 0.4 * g1), hh = h * 0.27;
          put('arm', face(box(w, hh, 0.085, P.arm, { tx: 0.8 }), off(a, -0.012), a.n, UP), a.p.y);
          put('arm', face(box(w * 0.82, 0.045, 0.03, P.acc), off(a, 0.04).add(v(0, hh * 0.24, 0)), a.n, UP), a.p.y);
        }
        // --- segmented abdomen ---
        [[-0.12, 1.0], [-0.42, 0.86], [-0.72, 0.7]].forEach(([dy, k], j) => { const a = sp('torso', m, 0, dy, 1); put('arm', face(box(T.waist * 0.95 * k * (0.6 + 0.4 * g1), 0.14 + 0.035 * gt, 0.06, j % 2 ? P.arm : P.arm2, { tx: 1.14 }), off(a, -0.008), a.n, UP), a.p.y); });
        // --- back armour: scapula slabs + lumbar plates ---
        for (const s of [-1, 1]) {
          const a = sp('torso', m, s * 0.66, 0.34, -0.8), b = sp('torso', m, s * 0.5, -0.32, -0.9), kk = 0.6 + 0.4 * g1;
          put('arm', face(box(T.chest * 0.5 * kk, h * 0.3, 0.07, P.arm, { tx: 0.72 }), off(a, -0.012), a.n, UP), a.p.y);
          put('arm', face(box(T.chest * 0.36 * kk, 0.04, 0.03, P.acc), off(a, 0.03).add(v(0, h * 0.07, 0)), a.n, UP), a.p.y);
          put('arm', face(box(T.waist * 0.5 * kk, h * 0.2, 0.06, P.arm2, { tx: 1.18 }), off(b, -0.01), b.n, UP), b.p.y);
        }
        // --- exhaust stacks (2, then 4) ---
        for (const s of [-1, 1]) for (const [dx, dy, dz, k] of [[0.5, 0.5, -0.85, 1], [0.86, 0.3, -0.72, g3 * 0.8]]) {
          if (k < 0.05) continue;
          const a = sp('torso', m, s * dx, dy, dz), d = v(s * 0.22 * (1 + dx), 1, -0.6).normalize(), L = (0.14 + 0.1 * g1 + 0.34 * gt) * k, r = (0.045 + 0.04 * gt) * Math.sqrt(k), p0 = off(a, -0.04), y = a.p.y;
          put('arm', place(cyl(r * 1.45, r * 1.3, 0.07, P.dark, 8, true), p0, d, RIGHT), y);
          put('arm', place(cyl(r, r * 1.1, L, P.arm2, 8, true), p0, d, RIGHT), y);
          put('arm', place(cyl(r * 1.28, r * 1.28, 0.045, P.steel, 8, true), p0.clone().addScaledVector(d, L - 0.03), d, RIGHT), y);
          put('vent', place(cyl(r * 0.92, r * 0.92, 0.02, WHITE, 8, true), p0.clone().addScaledVector(d, L + 0.012), d, RIGHT), y);
        }
      }
      if (g2 > 0.05) for (const s of [-1, 1]) {
        // --- flank hoses ---
        const a = sp('torso', m, s * 0.95, 0.3, 0.42), b = sp('torso', m, s * 0.95, -0.6, 0.3), cd = [P.dark.r, P.dark.g, P.dark.b];
        put('arm', tube((t) => { const k = Math.sin(Math.PI * t) * 0.07 + 0.01; return [lerp(a.p.x, b.p.x, t) + lerp(a.n.x, b.n.x, t) * k, lerp(a.p.y, b.p.y, t), lerp(a.p.z, b.p.z, t) + lerp(a.n.z, b.n.z, t) * k]; }, () => 0.028 + 0.012 * g2, { rings: 6, sides: 5, color: () => cd }), 0);
        // --- hip skirts ---
        const c = sp('torso', m, s, -0.72, 0.12);
        put('arm', face(box(0.3 + 0.1 * g3, (0.26 + 0.12 * g3) * g2, 0.06, P.arm, { tx: 0.7 }), off(c, 0.02).add(v(0, -0.06, 0)), c.n, DOWN), 0);
        put('arm', face(box(0.24 + 0.08 * g3, 0.04, 0.03, P.acc), off(c, 0.06).add(v(0, 0.02, 0)), c.n, DOWN), 0);
      }
      // --- collar ring ---
      { const cr = ring(Pm.neck.r * 1.1, 0.045 + 0.022 * gt, P.acc.clone().lerp(P.arm2, ramp(mx, 0.2, 0.6)), 14, 6); cr.rotateX(Math.PI / 2); cr.translate(0, h * 0.96 - TYc + 0.01, 0.1); out.chest.arm.push(cr); }
      // --- heat-sink fins: centre row first, then flank rows, then the titan's outer rows ---
      const gf = ramp(m, 0.5, 3.0);
      if (gf > 0.05) {
        const rows = [[0, 1.0, 0, 6]];
        if (m > 1.3) { const k = 0.72 * ramp(m, 1.3, 2.0); rows.push([0.42, k, 0.4, 5], [-0.42, k, 0.4, 5]); }
        if (g3 > 0.05) rows.push([0.8, 0.52 * g3, 0.75, 4], [-0.8, 0.52 * g3, 0.75, 4]);
        const hot = ramp(m, 1.2, 1.8);
        rows.forEach(([x, k, lean, cnt], ri) => {
          for (let i = 0; i < cnt; i++) {
            const u = i / (cnt - 1), prof = 0.55 + 0.45 * Math.sin(Math.PI * (0.15 + 0.75 * u));
            const hh = (0.1 + 0.62 * Math.pow(gf, 1.2)) * prof * k, w = hh * 0.5 + 0.06, th = 0.03 + 0.012 * gt; if (hh < 0.05) continue;
            const a = sp('torso', m, x * (1 + 0.3 * u), 0.9 - 1.35 * u, -0.4 - 0.6 * u), sg = Math.sign(x), yaw = ri === 0 ? 0 : sg * 1.15;
            const d = v(sg * lean, 1, -0.45).addScaledVector(a.n, 0.4).normalize(), wv = v(Math.sin(yaw) * 0.9, 0, -Math.cos(yaw)), pos = off(a, -0.04);
            put('arm', place(box(w, hh, th, ri === 0 ? P.arm2 : P.arm, { tx: 0.42, shx: w * 0.35, base: true }), pos, d, wv), a.p.y);
            if (hot > 0.05) put('vent', place(box(w * 0.52, hh * 0.6 * hot, th + 0.018, WHITE, { tx: 0.55, shx: w * 0.2, base: true }), pos.clone().addScaledVector(d, hh * 0.13), d, wv), a.p.y);
          }
        });
      }
      // --- twin shoulder cannons (titan): artillery barrels raked up and out over the shoulders, well clear of the face ---
      if (g3 > 0.05) for (const s of [-1, 1]) {
        const a = sp('torso', m, s * 0.95, 1, -0.3), k = g3, pit = Pm.pose.lean * 0.9 + 0.6, ax = v(s * 0.26, Math.sin(pit), Math.cos(pit)).normalize(), up2 = v(0, Math.cos(pit), -Math.sin(pit));
        const c0 = v(a.p.x, a.p.y + 0.12 + 0.22 * k, a.p.z - 0.08), Lb = 1.25 * k, rb = 0.12 * (0.45 + 0.55 * k), ca = out.chest.arm, cv = out.chest.vent, sh = (gg) => { gg.translate(0, -TYc, 0); return gg; };
        const pt = (f, u) => c0.clone().addScaledVector(ax, f).addScaledVector(up2, u);
        ca.push(sh(tr(box(0.26 * k, c0.y - a.p.y + 0.2, 0.32 * k, P.dark), c0.x, (c0.y + a.p.y) * 0.5 - 0.1, c0.z)));
        ca.push(sh(place(box(0.42 * k, 0.62 * k, 0.48 * k, P.arm, { tx: 0.8, tz: 0.8 }), pt(-0.2 * k, 0), ax, RIGHT)));
        ca.push(sh(place(box(0.44 * k, 0.08 * k, 0.5 * k, P.acc), pt(-0.1 * k, 0), ax, RIGHT)));
        ca.push(sh(place(cyl(rb, rb, Lb, P.arm2, 10, true), pt(0.1 * k, -0.06 * k), ax, RIGHT)));
        ca.push(sh(place(cyl(rb * 1.3, rb * 1.3, 0.1 * k, P.steel, 10, true), pt(0.1 * k + Lb * 0.42, -0.06 * k), ax, RIGHT)));
        ca.push(sh(place(cyl(rb * 1.36, rb * 1.36, 0.05 * k, P.acc, 10, true), pt(0.1 * k + Lb - 0.28 * k, -0.06 * k), ax, RIGHT)));
        ca.push(sh(place(cyl(rb * 1.5, rb * 1.5, 0.19 * k, P.arm, 10, true), pt(0.1 * k + Lb - 0.2 * k, -0.06 * k), ax, RIGHT)));
        ca.push(sh(place(cyl(rb * 0.9, rb * 0.9, 0.02, GLASS, 10, true), pt(0.1 * k + Lb - 0.008, -0.06 * k), ax, RIGHT)));
        ca.push(sh(place(cyl(rb * 0.5, rb * 0.5, Lb * 0.68, P.steel, 8, true), pt(0.1 * k, 0.14 * k), ax, RIGHT)));
        cv.push(sh(place(box(0.3 * k, 0.02, 0.34 * k, WHITE), pt(-0.52 * k, 0), ax, RIGHT)));
      }
      TOR.m = m; TOR.out = out; return out;
    };
    addF({ parent: nodes.spine, build(Pm, m, g) { const o = torsoParts(Pm, m).spine; addMesh(g, o.arm, armM); addMesh(g, o.core, coreM); addMesh(g, o.vent, ventM); } });
    addF({ parent: nodes.chest, build(Pm, m, g) { const o = torsoParts(Pm, m).chest; addMesh(g, o.arm, armM); addMesh(g, o.core, coreM); addMesh(g, o.vent, ventM); } });

    // wind-up key on the toy's back (turns; faster when it runs)
    const key = { piv: null, q: new Quat(), ang: 0 };
    addF({ parent: nodes.spine, build(Pm, m, g) {
      const k0 = 1 - ramp(m, 0.4, 0.9); key.piv = null; if (k0 < 0.04) return;
      const P = pal(Pm.look.mix), a = sp('torso', m, 0, 0.42, -1), piv = new THREE.Group();
      piv.position.set(a.p.x, a.p.y - TYs, a.p.z).addScaledVector(a.n, -0.02); piv.scale.setScalar(k0 * 1.3);
      _Y.copy(a.n); _X.set(1, 0, 0).addScaledVector(_Y, -_Y.x).normalize(); _Z.crossVectors(_X, _Y); piv.quaternion.setFromRotationMatrix(_m4.makeBasis(_X, _Y, _Z)); key.q.copy(piv.quaternion);
      const geos = [cyl(0.07, 0.055, 0.05, P.acc, 8, true), tr(cyl(0.024, 0.024, 0.1, P.steel, 6, true), 0, 0.04, 0)];
      for (const sx of [-1, 1]) geos.push(tr(ring(0.1, 0.032, P.acc, 12, 6), sx * 0.115, 0.23, 0));
      piv.add(new THREE.Mesh(mergeGeos(geos), armM)); g.add(piv); key.piv = piv;
    } });

    // =====================================================================================================
    // LIMBS
    // =====================================================================================================
    // shoulders: joint disc (toy) -> roof + skirt pauldron -> upswept blade + spikes (titan)
    [[C.parts.armL.sh, 1], [C.parts.armR.sh, -1]].forEach(([bone, s]) => addF({ parent: bone, build(Pm, m, g) {
      const P = pal(Pm.look.mix), A = Pm.arms, r = A.r * 1.15, arm = [], g1 = ramp(m, 0.5, 1.3), g2 = ramp(m, 1.3, 2.2), g3 = ramp(m, 2.0, 3.0), out = v(s, 0, 0);
      arm.push(place(cyl(r * 0.62, r * 0.54, 0.07 + r * 0.12, P.jnt, 10), v(s * r * 0.96, -r * 0.3, 0), out, UP));
      arm.push(place(cyl(r * 0.26, r * 0.22, 0.04, P.steel, 6), v(s * (r * 1.02 + 0.035 + r * 0.06), -r * 0.3, 0), out, UP));
      if (g1 > 0.05) {
        const Rs = (Math.max(r, 0.27 + Pm.torso.sh * 0.14) + 0.03) * (0.72 + 0.28 * g1), wz = Rs * 1.95;
        arm.push(place(box(Rs * 1.85, 0.09, wz * 1.04, P.arm), v(s * Rs * 0.3, Rs * 0.9, 0), v(s * 0.62, 1, 0), out));
        const sk = v(s * 0.3, -1, 0).normalize(), top = v(s * Rs * 1.04, Rs * 0.56, 0), h1 = (0.22 + 0.1 * g2) * (0.6 + 0.4 * g1);
        arm.push(place(box(wz, h1, 0.08, P.arm, { tx: 0.82, base: true }), top, sk, FWD));
        arm.push(place(box(wz * 0.92, 0.05, 0.1, P.acc, { base: true }), top.clone().addScaledVector(sk, 0.05), sk, FWD));
        if (g2 > 0.05) arm.push(place(box(wz * 0.74, (0.12 + 0.2 * g2) * g2, 0.07, P.arm2, { tx: 0.5, base: true }), top.clone().addScaledVector(sk, h1 * 0.82).add(v(-s * 0.03, 0, 0)), v(s * 0.1, -1, 0), FWD));
        if (g3 > 0.05) {
          arm.push(place(box(wz * 0.9, 0.62 * g3, 0.075, P.arm, { tx: 0.42, shx: -wz * 0.12, base: true }), v(s * Rs * 0.78, Rs * 0.92, 0), v(s * 0.95, 0.62, 0), FWD));
          arm.push(place(box(wz * 0.5, 0.26 * g3, 0.09, P.acc, { tx: 0.6, shx: -wz * 0.05, base: true }), v(s * Rs * 0.8, Rs * 0.95, 0), v(s * 0.95, 0.62, 0), FWD));
          for (const zz of [-0.55, 0.55]) arm.push(place(kite(0.07, 0.34 * g3, 0.07, P.steel), v(s * Rs * 0.1, Rs * 1.0, zz * Rs), v(s * 0.1, 1, zz * 0.5), out));
        }
      }
      addMesh(g, arm, armM);
    } }));
    // forearms: elbow axle, wrist cuff (toy) -> box gauntlet, hazard band, elbow blade
    [[C.parts.armL.el, 1], [C.parts.armR.el, -1]].forEach(([bone, s]) => addF({ parent: bone, build(Pm, m, g) {
      const P = pal(Pm.look.mix), A = Pm.arms, l2 = A.l2, ra = A.r * 0.93, rw = A.r * 0.74, arm = [], g1 = ramp(m, 0.5, 1.3), g2 = ramp(m, 1.3, 2.2), g3 = ramp(m, 2.0, 3.0);
      arm.push(place(cyl(ra * 0.58, ra * 0.58, ra * 2 + 0.07, P.jnt, 8), ZERO, RIGHT, UP));
      const k0 = 1 - ramp(m, 0.5, 1.0); if (k0 > 0.05) { const c = ring(rw * 1.02, 0.032 * k0, P.acc, 12, 6); c.rotateX(Math.PI / 2); c.translate(0, -l2 * 0.72, 0); arm.push(c); }
      if (g1 > 0.05) {
        const kk = 0.75 + 0.25 * g1, wB = rw * 2.3 * kk, hh = l2 * 0.6, tT = (ra * 2.3) / (rw * 2.3);
        arm.push(tr(box(wB, hh, wB, P.arm, { tx: tT, tz: tT }), 0, -l2 * 0.5, 0));
        arm.push(tr(box(wB * 1.07, 0.05, wB * 1.07, P.acc), 0, -l2 * 0.73, 0));
        arm.push(tr(box(wB * 0.5, hh * 0.7, 0.05, P.arm2), 0, -l2 * 0.48, wB * 0.52));
        if (g2 > 0.05) arm.push(place(box(0.17 + 0.1 * g3, (0.26 + 0.42 * g3) * g2, 0.036, P.steel, { tx: 0.2, shx: 0.05, base: true }), v(0, -l2 * 0.6, -ra * 0.85), v(0, 0.8, -1), v(0, -1, -0.5)));
        if (g2 > 0.05) arm.push(rod(v(s * ra * 0.75, 0.12, -ra * 0.5), v(s * ra * 0.8, -l2 * 0.3, -ra * 0.7), 0.022 + 0.008 * g2, P.steel));
      }
      addMesh(g, arm, armM);
    } }));
    // thighs: hip joint disc -> side + front plates
    [[C.parts.legL.thigh, 1], [C.parts.legR.thigh, -1]].forEach(([bone, s]) => addF({ parent: bone, build(Pm, m, g) {
      const P = pal(Pm.look.mix), Lg = Pm.legs, r1 = Lg.r1, l1 = Lg.l1, arm = [], g2 = ramp(m, 1.1, 2.0), out = v(s, 0, 0);
      arm.push(place(cyl(r1 * 0.42, r1 * 0.36, 0.08, P.jnt, 10), v(s * r1 * 0.95, -l1 * 0.2, 0), out, UP));
      arm.push(place(cyl(r1 * 0.17, r1 * 0.14, 0.04, P.steel, 6), v(s * (r1 * 0.95 + 0.05), -l1 * 0.2, 0), out, UP));
      if (g2 > 0.05) {
        arm.push(place(box(r1 * 1.45, l1 * 0.68 * g2, 0.07, P.arm, { tx: 1.2 }), v(s * (r1 * 0.9 + 0.03), -l1 * 0.55, 0), v(s * 0.12, 1, 0), FWD));
        arm.push(place(box(r1 * 1.15, l1 * 0.6 * g2, 0.065, P.arm2, { tx: 1.18 }), v(0, -l1 * 0.52, r1 * 0.88), v(0, 1, 0.12), RIGHT));
      }
      addMesh(g, arm, armM);
    } }));
    // shins: knee axle, ankle cuff (toy) -> knee spike, shin plate, rear ram
    [[C.parts.legL.knee, 1], [C.parts.legR.knee, -1]].forEach(([bone, s]) => addF({ parent: bone, build(Pm, m, g) {
      const P = pal(Pm.look.mix), Lg = Pm.legs, l1 = Lg.l1, l2 = Lg.l2, arm = [], g1 = ramp(m, 0.5, 1.3), g2 = ramp(m, 1.3, 2.2), g3 = ramp(m, 2.0, 3.0);
      const rAt = (y) => { const t = (l1 + y) / (l1 + l2); return Lg.r1 * (1 - 0.5 * t) * (t > 0.88 ? 0.7 + 0.3 * (1 - t) / 0.12 : 1); }, rk = rAt(0) + 0.03;
      arm.push(place(cyl(rk * 0.5, rk * 0.5, rk * 2 + 0.07, P.jnt, 8), ZERO, RIGHT, UP));
      const k0 = 1 - ramp(m, 0.5, 1.0); if (k0 > 0.05) { const c = ring(rAt(l2 * 0.62) * 1.03, 0.034 * k0, P.acc, 12, 6); c.rotateX(Math.PI / 2); c.translate(0, -l2 * 0.62, 0); arm.push(c); }
      if (g1 > 0.05) {
        const kk = 0.7 + 0.3 * g1;
        arm.push(place(box(rk * 1.25 * kk, rk * (0.85 + 0.75 * g3) * kk, 0.085, P.arm, { tx: 0.42, base: true }), v(0, -rk * 0.4, rk * 0.93), v(0, 1, 0.32), RIGHT));
        const rm = rAt(l2 * 0.5), sl = (rAt(l2 * 0.2) - rAt(l2 * 0.8)) / (l2 * 0.6);
        arm.push(place(box(rm * 1.7 * kk, l2 * 0.6, 0.07, P.arm2, { tx: 1.25 }), v(0, -l2 * 0.52, rm * 0.96), v(0, 1, sl), RIGHT));
        arm.push(place(box(rm * 1.2 * kk, 0.045, 0.085, P.acc), v(0, -l2 * 0.36, rAt(l2 * 0.36) * 0.98), v(0, 1, sl), RIGHT));
        if (g2 > 0.05) { const a = v(0, 0.02, -rk * 0.82), b = v(0, -l2 * 0.74, -rAt(l2 * 0.74) * 0.95); arm.push(rod(a, b, 0.024 + 0.01 * g2, P.steel)); arm.push(rod(a, a.clone().lerp(b, 0.5), 0.04 + 0.012 * g2, P.dark)); }
      }
      addMesh(g, arm, armM);
    } }));

    // =====================================================================================================
    // TAIL: collar per segment, heat-sink fin per segment, power plug (toy) -> spear blade with a glowing inlay
    // =====================================================================================================
    const tailBones = C.parts.tail, TN = tailBones.length;
    tailBones.forEach((bone, i) => addF({ parent: bone, build(Pm, m, g) {
      const mx = Pm.look.mix, P = pal(mx), T = C.tailInfo(Pm), seg = T.seg, s0 = i / TN, arm = [], vent = [];
      const rF = T.radius(s0 + 0.22 / TN), rB = T.radius(s0 + 0.78 / TN);
      { const c = cyl(rB * 1.1 + 0.006, rF * 1.1 + 0.006, seg * 0.56, i % 2 ? P.arm2 : P.acc.clone().lerp(P.arm, ramp(mx, 0.2, 0.6)), 8); c.rotateX(Math.PI / 2); c.scale(1, 0.94, 1); c.translate(0, 0, -seg * 0.5); arm.push(c); }
      const gf = ramp(m, 0.8, 3.0);
      if (gf > 0.05 && i < TN - 1) {
        const hh = (0.07 + 0.42 * gf) * (1 - s0 * 0.7), w = seg * 0.66, th = 0.03 + 0.01 * gf, pos = v(0, rF * 0.9, -seg * 0.48), d = v(0, 1, -0.35), hot = ramp(m, 1.4, 2.0);
        arm.push(place(box(w, hh, th, P.arm2, { tx: 0.4, shx: w * 0.35, base: true }), pos, d, BACK));
        if (hot > 0.05 && i < 5) vent.push(place(box(w * 0.4, hh * 0.48 * hot, th + 0.016, WHITE, { tx: 0.6, shx: w * 0.15, base: true }), pos.clone().add(v(0, hh * 0.15, 0)), d, BACK));
      }
      if (i === TN - 1) {
        const zE = -seg, k0 = 1 - ramp(m, 0.45, 0.95), kb = ramp(m, 0.7, 2.6);
        if (k0 > 0.05) {
          const body = cyl(0.08 * k0, 0.062 * k0, 0.11 * k0, P.acc, 8); body.rotateX(Math.PI / 2); body.translate(0, 0, zE - 0.02); arm.push(body);
          for (const sx of [-1, 1]) arm.push(tr(box(0.022 * k0, 0.05 * k0, 0.1 * k0, P.steel), sx * 0.032 * k0, 0, zE - 0.02 - 0.1 * k0));
        }
        if (kb > 0.05) {
          const Lb = 0.22 + 0.8 * kb, Wb = 0.09 + 0.27 * kb, tb = 0.03 + 0.035 * kb, zc = zE - Lb * 0.22;
          const tip = kite(Wb, Lb, tb, P.steel); tip.rotateX(-Math.PI / 2); tip.translate(0, 0, zc); arm.push(tip);
          const heel = kite(Wb, Lb * 0.32, tb, P.arm2); heel.rotateX(Math.PI / 2); heel.translate(0, 0, zc); arm.push(heel);
          const k2 = ramp(m, 1.6, 2.8);
          if (k2 > 0.05) for (const sx of [-1, 1]) arm.push(place(kite(Wb * 0.42, Lb * 0.62 * k2, tb * 0.8, P.steel), v(sx * Wb * 0.55, 0, zc + 0.02), v(sx * 0.85, 0, 0.5), v(sx * 0.5, 0, -0.85)));
          const inl = kite(Wb * 0.3, Lb * 0.6, tb * 1.35, WHITE); inl.rotateX(-Math.PI / 2); inl.translate(0, 0, zc - Lb * 0.04); vent.push(inl);
        }
      }
      addMesh(g, arm, armM); addMesh(g, vent, ventM);
    } }));

    // =====================================================================================================
    // ANIMATION
    // =====================================================================================================
    const gc = new Col(), TOOTH_A = new Col('#d8e6f4'), TOOTH_B = new Col('#9aa2ad');
    C.updates.push((M, st, dt, Pm) => {
      const mx = Pm.look.mix, mm = M.m, t = st.t, roar = st.roar || 0, breath = st.breath || 0, charge = st.charge || 0, spd = st.speedN || 0;
      const dim = (1 - 0.5 * (st.hurt || 0)) * (1 - 0.6 * (st.down || 0)), mk = ramp(mx, 0.1, 0.8);
      // hull: white enamel -> bare steel -> gunmetal; seams glow in the light colour
      R_SKIN(mx, C.U.uSkinA.value); R_BELLY(mx, C.U.uSkinB.value); R_GLOW(mx, gc); C.U.uGlowCol.value.copy(gc);
      mats.skin.metalness = lerp(0.1, 0.45, mk); mats.skin.roughness = lerp(0.34, 0.46, mk);
      armM.metalness = lerp(0.25, 0.78, mk); armM.roughness = lerp(0.3, 0.4, mk);
      mats.tooth.color.copy(TOOTH_A).lerp(TOOTH_B, mk); mats.tooth.metalness = lerp(0.2, 0.8, mk);
      C.U.uRimI.value = Math.min(C.U.uRimI.value, lerp(1.0, 0.34, mx));   // a roar must not bleach the steel pink
      // lens eyes only on the toy; the visor takes over
      const eyesOn = mm < 0.62; for (let i = 0; i < C.eyes.length; i++) { const e = C.eyes[i]; e.g.visible = eyesOn; if (eyesOn) e.pupil.scale.set(0.62, 0.62, 1); }
      // lights: reactor heartbeat, eye-strip flicker + scan, vents flare on roar / breath
      const pulse = 0.5 + 0.5 * Math.sin(t * (2.2 + 1.6 * mk + 3 * roar)), beat = pulse * pulse * pulse, hot = roar * 0.6 + breath * 0.9 + charge * 0.8;
      coreM.color.copy(gc).multiplyScalar((0.82 + (0.15 + 0.4 * mk) * beat + hot) * dim);
      const flick = 1 + 0.09 * Math.sin(t * 37) * Math.sin(t * 5.3) - (Math.sin(t * 1.31) > 0.993 ? 0.55 : 0);
      eyeM.color.copy(gc).multiplyScalar((0.72 + 0.3 * ramp(mm, 2, 3) + 0.5 * roar + 0.3 * breath) * flick * dim);
      scanM.color.copy(gc).lerp(WHITE, 0.6).multiplyScalar(1.5 * dim);
      ventM.color.copy(gc).multiplyScalar((0.3 + 0.14 * pulse + 1.5 * roar + 1.9 * breath + charge) * dim);
      lightM.color.copy(gc).multiplyScalar((0.95 + 0.25 * pulse) * dim);
      if (visor.pip && visor.pts.length > 1) {
        const n = visor.pts.length - 1, u = (0.5 + 0.5 * Math.sin(t * (2.1 + 5 * roar))) * n * 0.999, i = Math.floor(u), f = u - i;
        visor.pip.position.lerpVectors(visor.pts[i], visor.pts[i + 1], f); visor.pip.quaternion.slerpQuaternions(visor.qs[i], visor.qs[i + 1], f);
      }
      if (ant.piv) { ant.piv.rotation.x = Math.sin(t * 2.6) * 0.12 - spd * 0.25; ant.piv.rotation.z = Math.sin(t * 1.9) * 0.1; }
      if (key.piv) { key.ang += dt * (1.4 + 7 * spd); key.piv.quaternion.copy(key.q).multiply(_q.setFromAxisAngle(UP, key.ang)); }
    });
  },
};
