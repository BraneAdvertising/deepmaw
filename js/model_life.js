// ---- MODELS ---- people and animals: readable silhouettes with limbs that swing as they walk (vertex stage, see model_fx.js).
// Forward is +z, up +y. Colours: shirt faces are white-ish and take the instance colour (tint 1), trousers the muted second colour (tint 2), skin / hair / shoes are fixed.
// Every builder takes `lo` (phones / low tier): the cheap variant keeps the silhouette with a fraction of the triangles.
import * as THREE from 'three';
import { fxc } from './model_fx.js';

const SKIN = [0xe9b98f, 0xc98d62, 0x8a583a, 0xeec29c, 0x6b432b, 0xd9a273];
const HAIR = [0x2a1c12, 0x15110e, 0x6b4a2a, 0xc9a24e, 0x8c8c88, 0x3b2416];
const N0 = fxc(0, 0), TAU = Math.PI * 2;

// ---------- shared shape helpers ----------
/** upper cap of a sphere (polar angle 0 .. frac * PI): hair, hats, shells */
const dome = (m, r, x, y, z, col, o, ws, frac) => m._add(new THREE.SphereGeometry(r, ws, Math.max(3, ws >> 1), 0, TAU, 0, Math.PI * frac), x, y, z, col, o);
/** open cylinder segment (theta measured from +z towards +x): hair hanging down the back */
const shell = (m, rt, rb, h, x, y, z, col, seg, t0, tl, o) => m._add(new THREE.CylinderGeometry(rt, rb, h, seg, 1, true, t0, tl), x, y, z, col, o);
/** tapered cylinder from point a to point b (radius r0 at a, r1 at b) */
export function limb(m, a, b, r0, r1, col, seg, o = {}) {
  const dx = b[0] - a[0], dy = b[1] - a[1], dz = b[2] - a[2], L = Math.hypot(dx, dy, dz) || 1e-6;
  return m.cyl(r1, r0, L, (a[0] + b[0]) / 2, (a[1] + b[1]) / 2, (a[2] + b[2]) / 2, col, seg, { ...o, rx: Math.acos(Math.max(-1, Math.min(1, dy / L))), ry: Math.atan2(dx, dz) });
}
/** z of the front surface of a union of ellipsoids [cx, cy, cz, ax, ay, az] at (x, y): where face details (eyes, nose, mouth) sit */
/** flat w x h quad facing +z (turned by ry about y, rz about z) centred at (x, y, z): two triangles for eyes, mouths, badges */
export function plate(m, w, h, x, y, z, col, o = {}) {
  const ry = o.ry || 0, rz = o.rz || 0, cy = Math.cos(ry), sy = Math.sin(ry), cz = Math.cos(rz), sz = Math.sin(rz);
  const P = (u, v) => { const a = u * cz - v * sz, b = u * sz + v * cz; return [x + a * cy, y + b, z - a * sy]; };
  return m.quad(P(-w / 2, -h / 2), P(w / 2, -h / 2), P(w / 2, h / 2), P(-w / 2, h / 2), col, o);
}
const frontZ = (E, x, y) => { let z = -1e9; for (const [cx, cy, cz, ax, ay, az] of E) { const u = (x - cx) / ax, v = (y - cy) / ay, w = 1 - u * u - v * v; if (w > 0) z = Math.max(z, cz + az * Math.sqrt(w)); } return z; };

// ------------------------------------------------------------------
// people
// ------------------------------------------------------------------
/** st: { type: 'man' | 'woman' | 'office' | 'tourist' | 'worker' | 'child', skin, hair, top (vertex colour of the tinted top, default white), fixedTop (hex: untinted top), legs (hex or null = second colour), h } */
export function person(m, st, lo) {
  if (lo) return personLo(m, st);
  const k = st.h || 1, type = st.type, child = type === 'child', skirt = type === 'woman', shorts = type === 'tourist' || child, long = skirt || !!st.long;   /* long: long hair without the dress */
  const skin = SKIN[[0, 3, 5][st.skin % 3]], hair = HAIR[st.hair % HAIR.length], shoe = st.shoe ?? 0x24201e;
  const hipY = 0.84 * k, kneeY = 0.47 * k, ankY = 0.09 * k, shY = 1.36 * k, hx = 0.092 * k, shX = 0.235 * k * (skirt ? 0.88 : 1), sxF = shX / (0.235 * k);
  const r = (child ? 0.132 : 0.124 * k), headY = shY + 0.075 * k + r * 1.05;
  const topC = st.fixedTop ?? (st.top ?? 0xffffff), topT = st.fixedTop != null ? 0 : 1, legC = st.legs ?? 0xffffff, legT = st.legs != null ? 0 : 2;
  const LSW = 0.52, ASW = 0.42, SK = fxc(3, 0), tf = fxc(topT, 0), lf = fxc(legT, 0), short = shorts || skirt || type === 'worker';
  // ---- legs + shoes: swing about the hip ----
  for (const s of [-1, 1]) {
    const f = fxc(legT, 0, s * LSW, hipY, 0), fs = fxc(0, 0, s * LSW, hipY, 0), fsk = fxc(3, 0, s * LSW, hipY, 0), x = s * hx;
    if (skirt) m.cyl(0.068 * k, 0.05 * k, hipY - 0.12 * k - ankY, x, (hipY - 0.12 * k + ankY) / 2, 0, skin, 7, { open: true, fx: fsk });
    else {
      const tb = shorts ? kneeY + 0.08 * k : kneeY;
      m.cyl(0.106 * k, 0.083 * k, hipY + 0.02 * k - tb, x, (hipY + 0.02 * k + tb) / 2, 0, legC, 8, { open: true, fx: f });                       // thigh
      if (shorts) m.cyl(0.062 * k, 0.047 * k, tb - ankY + 0.02 * k, x, (tb + ankY) / 2, 0.004, skin, 7, { open: true, fx: fsk });             // bare shin
      else m.cyl(0.083 * k, 0.071 * k, kneeY - ankY + 0.02 * k, x, (kneeY + ankY) / 2, 0, legC, 8, { open: true, fx: f });                   // shin
    }
    m.box(0.104 * k, 0.03 * k, 0.27 * k, x, 0.015 * k, 0.042 * k, 0x1a181a, { fx: fs });                                                       // sole
    m.sph(0.058 * k, x, 0.058 * k, 0.05 * k, shoe, { sx: 0.92, sy: 0.74, sz: 2.05, fx: fs }, 7);                                               // shoe
  }
  // ---- hips, belt, waist, chest, shoulders (elliptical) ----
  const hipC = skirt ? topC : legC, hf = skirt ? tf : lf;
  m.cyl(0.17 * k, 0.163 * k, 0.21 * k, 0, hipY + 0.045 * k, 0, hipC, 9, { open: true, sz: 0.68, fx: hf });
  m.sph(0.163 * k, 0, hipY - 0.055 * k, 0, hipC, { sy: 0.4, sz: 0.68, fx: hf }, 7);                                                                // crotch
  if (!skirt) { m.cyl(0.175 * k, 0.175 * k, 0.036 * k, 0, hipY + 0.135 * k, 0, 0x2a2220, 9, { open: true, sz: 0.69, fx: N0 }); plate(m, 0.045 * k, 0.03 * k, 0, hipY + 0.135 * k, 0.123 * k, 0xc8a84a, { fx: fxc(0, 3) }); }
  const wT = skirt ? 0.168 : 0.184, wB = skirt ? 0.152 : 0.17;
  m.cyl(wT * k, wB * k, 0.2 * k, 0, hipY + 0.235 * k, 0, topC, 10, { open: true, sz: 0.64, sx: skirt ? 1 : sxF * 0.97, fx: tf });                // waist
  m.cyl(0.214 * k, wT * k, shY - hipY - 0.33 * k, 0, (shY + hipY + 0.33 * k) / 2, 0, topC, 10, { open: true, sz: 0.62, sx: sxF, fx: tf });      // chest
  m.sph(0.214 * k, 0, shY - 0.004 * k, 0, topC, { sx: sxF, sy: 0.34, sz: 0.62, fx: tf }, 8);                                                    // shoulder line
  if (skirt) { m.cyl(0.166 * k, 0.275 * k, 0.44 * k, 0, hipY - 0.13 * k, 0, topC, 12, { open: true, sz: 0.82, fx: tf }); m.cyl(0.168 * k, 0.168 * k, 0.03 * k, 0, hipY + 0.085 * k, 0, 0x3a2a2a, 10, { open: true, sz: 0.7, fx: N0 }); }   // dress + sash
  if (type === 'worker') {   // hi-vis vest with reflective bands
    m.cyl(0.222 * k, 0.19 * k, 0.36 * k, 0, shY - 0.2 * k, 0, 0xf2a61a, 10, { open: true, sz: 0.66, fx: N0 });
    for (const y of [shY - 0.26 * k, shY - 0.33 * k]) m.cyl(0.214 * k, 0.21 * k, 0.025 * k, 0, y, 0, 0xd8dade, 10, { open: true, sz: 0.67, fx: fxc(0, 3) });
  }
  if (type === 'office') {   // shirt front, collar, tie
    m.box(0.085 * k, 0.24 * k, 0.02, 0, shY - 0.12 * k, 0.122 * k, 0xf4f4f2, { rx: -0.1, fx: N0 }); m.box(0.032 * k, 0.24 * k, 0.024, 0, shY - 0.14 * k, 0.128 * k, st.tie ?? 0xa02a2a, { rx: -0.1, fx: N0 });
    for (const s of [-1, 1]) m.box(0.036 * k, 0.04 * k, 0.012, s * 0.026 * k, shY + 0.05 * k, 0.062 * k, 0xf4f4f2, { rz: s * 0.6, rx: -0.5, fx: N0 });
  }
  if (type === 'tourist') { m.box(0.11 * k, 0.075 * k, 0.065 * k, 0.03, shY - 0.31 * k, 0.15 * k, 0x1c1c20, { fx: N0 }); m.cyl(0.024 * k, 0.024 * k, 0.03 * k, 0.03, shY - 0.31 * k, 0.19 * k, 0x2a3a4a, 6, { rx: Math.PI / 2, fx: fxc(0, 2) }); }   // camera
  // ---- arms: swing about the shoulder, opposite to the legs ----
  for (const s of [-1, 1]) {
    const f = fxc(topT, 0, -s * ASW, shY, 0), fk = fxc(3, 0, -s * ASW, shY, 0), ax = s * (shX + 0.03 * k), elY = shY - 0.29 * k;
    m.sph(0.068 * k, ax - s * 0.014 * k, shY - 0.035 * k, 0, topC, { sz: 0.95, fx: f }, 6);                                                     // deltoid
    if (short) { m.cyl(0.071 * k, 0.065 * k, 0.13 * k, ax, shY - 0.085 * k, 0, topC, 7, { open: true, rz: s * 0.05, fx: f }); m.cyl(0.055 * k, 0.05 * k, 0.17 * k, ax + s * 0.008 * k, shY - 0.215 * k, 0, skin, 6, { open: true, rz: s * 0.05, fx: fk }); }
    else m.cyl(0.067 * k, 0.057 * k, 0.3 * k, ax + s * 0.004 * k, shY - 0.15 * k, 0, topC, 7, { open: true, rz: s * 0.05, fx: f });
    const fc = short ? skin : topC, ff = short ? fk : f;
    m.sph(0.054 * k, ax + s * 0.012 * k, elY, 0.004 * k, fc, { fx: ff }, 4);                                                                    // elbow
    m.cyl(0.053 * k, 0.041 * k, 0.26 * k, ax + s * 0.017 * k, elY - 0.125 * k, 0.019 * k, fc, 6, { open: true, rx: -0.15, rz: s * 0.04, fx: ff });   // forearm
    m.sph(0.046 * k, ax + s * 0.022 * k, elY - 0.29 * k, 0.04 * k, skin, { sx: 0.62, sy: 1.3, sz: 0.95, fx: fk }, 6);                           // hand
  }
  // ---- neck, head (cranium + jaw), ears, nose, eyes, brows, mouth ----
  m.cyl(0.048 * k, 0.056 * k, 0.13 * k, 0, shY + 0.085 * k, 0.004, skin, 7, { open: true, fx: SK });
  const cy = headY + 0.1 * r, cz = -0.02 * r, fy = headY - 0.32 * r, fzc = 0.15 * r;
  m.sph(r, 0, cy, cz, skin, { sy: 1.02, sz: 1.06, fx: SK }, 9);
  m.sph(0.8 * r, 0, fy, fzc, skin, { sx: 0.86, sz: 0.94, fx: SK }, 8);
  const E = [[0, cy, cz, r, 1.02 * r, 1.06 * r], [0, fy, fzc, 0.688 * r, 0.8 * r, 0.752 * r]], zf = (x, y) => frontZ(E, x, y);
  if (!skirt) for (const s of [-1, 1]) m.sph(0.21 * r, s * 0.96 * r, headY - 0.04 * r, -0.04 * r, skin, { sx: 0.42, sz: 0.72, shade: 0.9, fx: SK }, 5);   // ears
  const ny = headY - 0.17 * r; m.sph(0.15 * r, 0, ny, zf(0, ny) - 0.03 * r, skin, { sx: 0.7, sy: 1.25, shade: 0.93, fx: SK }, 5);          // nose
  const ey = headY + 0.06 * r, my = headY - 0.52 * r;
  for (const s of [-1, 1]) {
    const ex = s * 0.36 * r, ez = zf(ex, ey) - 0.012 * r;
    plate(m, 0.28 * r, 0.17 * r, ex, ey, ez + 0.03 * r, 0xf2efe8, { ry: s * 0.32, fx: N0 });                                                  // eye white
    plate(m, 0.15 * r, 0.18 * r, ex + s * 0.012 * r, ey, ez + 0.036 * r, 0x2a2018, { ry: s * 0.32, fx: N0 });                                 // iris
    const bx = s * 0.37 * r, by = ey + 0.25 * r; plate(m, 0.34 * r, 0.075 * r, bx, by, zf(bx, by) + 0.012 * r, hair, { ry: s * 0.32, rz: s * 0.06, fx: N0 });   // brow
  }
  plate(m, 0.36 * r, 0.075 * r, 0, my, zf(0, my) + 0.012 * r, 0x8e4640, { fx: N0 });                                                            // mouth
  // ---- hair / hats ----
  const cap = (tilt, frac, sc = 1.07) => dome(m, r * sc, 0, cy, cz, hair, { rx: tilt, sy: 1.04, sz: 1.04, fx: N0 }, 9, frac);
  if (type === 'worker') {   // hard hat
    dome(m, r * 1.17, 0, cy + 0.14 * r, cz, 0xf2c81a, { sy: 0.86, fx: N0 }, 10, 0.5); m.cyl(r * 1.2, r * 1.2, 0.02 * k, 0, cy + 0.15 * r, cz + 0.1 * r, 0xf2c81a, 10, { sz: 1.2, fx: N0 });
    m.cyl(r * 0.18, r * 0.18, r * 0.95, 0, cy + 0.95 * r, cz, 0xe0b414, 6, { rx: Math.PI / 2, sx: 1.4, fx: N0 }); dome(m, r * 1.04, 0, cy, cz, hair, { rx: -1.2, fx: N0 }, 8, 0.4);
  } else if (type === 'tourist') {   // sun hat + sunglasses
    m.cyl(r * 0.86, r * 1.02, r * 0.62, 0, cy + 0.72 * r, cz, 0xe9dcb8, 10, { fx: N0 }); m.cyl(r * 1.04, r * 1.04, r * 0.14, 0, cy + 0.5 * r, cz, 0x7a5a3a, 10, { open: true, fx: N0 });
    m.cyl(r * 1.8, r * 1.8, 0.016, 0, cy + 0.44 * r, cz, 0xe9dcb8, 14, { fx: N0 });
    for (const s of [-1, 1]) { const ex = s * 0.36 * r; m.box(0.36 * r, 0.24 * r, 0.04 * r, ex, ey + 0.02 * r, zf(ex, ey) + 0.035 * r, 0x101418, { ry: s * 0.32, fx: fxc(0, 2) }); }
    m.box(0.2 * r, 0.05 * r, 0.03 * r, 0, ey + 0.08 * r, zf(0, ey) + 0.03 * r, 0x101418, { fx: N0 });
  } else if (long && !st.cap) {        // long hair: fringe cap + hair down the back (outer and inner face, so the open shell reads from any side)
    cap(-0.36, 0.56);
    for (const sc of [1, -0.96]) shell(m, r * 1.0, r * 1.12, r * 2.25, 0, headY - 0.62 * r, cz - 0.12 * r, hair, 10, Math.PI * 0.4, Math.PI * 1.2, { sx: sc, sz: 0.86 * Math.abs(sc), fx: N0 });
  } else if (child) {        // short cap + two bunches + bow
    cap(-0.42, 0.56); for (const s of [-1, 1]) m.sph(r * 0.32, s * 0.98 * r, cy + 0.05 * r, cz - 0.35 * r, hair, { fx: N0 }, 6);
    m.sph(r * 0.24, r * 0.5, cy + 0.9 * r, cz - 0.1 * r, st.bow ?? 0xe0405a, { sx: 1.6, sz: 0.7, fx: N0 }, 5);
  } else if (st.cap) {      // a peaked cap or a knitted one
    dome(m, r * 1.13, 0, cy + 0.08 * r, cz, st.cap, { sy: 0.95, rx: -0.12, fx: N0 }, 9, 0.5); if (st.peak) m.box(r * 1.3, r * 0.08, r * 0.9, 0, cy + 0.28 * r, cz + r * 1.25, st.cap, { rx: 0.18, shade: 0.8, fx: N0 }); else m.cyl(r * 1.14, r * 1.12, r * 0.3, 0, cy + 0.12 * r, cz, st.cap, 9, { open: true, shade: 0.8, fx: N0 }); dome(m, r * 1.04, 0, cy, cz, hair, { rx: -1.25, fx: N0 }, 8, 0.4);
  } else cap(type === 'office' ? -0.52 : -0.45, 0.55, type === 'office' ? 1.06 : 1.08);
  /* CITY LIFE: a coat's skirts, a hood, a handbag, a scarf; the phone and the umbrella everybody carries folded away (model_fx.js: poses) */
  if (st.coat) { m.cyl(0.176 * k, 0.215 * k, 0.42 * k, 0, hipY - 0.06 * k, 0, topC, 11, { open: true, sz: 0.76, fx: tf }); m.box(0.012 * k, 0.8 * k, 0.012, 0.012 * k, hipY + 0.16 * k, 0.142 * k, 0x1a1816, { rx: -0.03, fx: N0 }); for (const s of [-1, 1]) m.box(0.07 * k, 0.17 * k, 0.014, s * 0.05 * k, shY - 0.05 * k, 0.118 * k, topC, { rz: -s * 0.35, rx: -0.2, shade: 0.8, fx: tf }); }
  if (st.hood) { m.sph(0.115 * k, 0, shY + 0.05 * k, -0.09 * k, topC, { sx: 1.25, sy: 0.6, sz: 0.8, shade: 0.8, fx: tf }, 7); m.box(0.2 * k, 0.1 * k, 0.02, 0, hipY + 0.2 * k, 0.122 * k, topC, { shade: 0.82, fx: tf }); for (const s of [-1, 1]) m.box(0.008, 0.14 * k, 0.008, s * 0.03 * k, shY - 0.08 * k, 0.13 * k, 0xe8e6e0, { fx: N0 }); }
  if (st.scarf) m.cyl(0.078 * k, 0.096 * k, 0.1 * k, 0, shY + 0.075 * k, 0.012 * k, st.scarf, 8, { fx: N0 });
  if (st.purse) { m.box(0.09 * k, 0.2 * k, 0.26 * k, 0.29 * k, hipY - 0.0 * k, 0.0, st.purse, { fx: N0 }); m.box(0.012, 0.56 * k, 0.03, 0.24 * k, shY - 0.27 * k, 0, st.purse, { rz: -0.2, shade: 0.7, fx: N0 }); }
  if (!child) { const pf = fxc(0, 0, 0.405, shY, 0), uf = fxc(0, 0, 0.415, shY, 0), px = 0.0, py = 1.45 * k, pz = 0.6 * k; m.box(0.155, 0.078, 0.009, px, py, pz, 0x0f1012, { fx: pf }); m.box(0.14, 0.066, 0.002, px, py, pz - 0.006, 0x7a9ab0, { fx: fxc(0, 4, 0.405, shY, 0) });
    const ux = -0.12 * k, uy = 2.02 * k, uz = 0.12 * k, H = [-0.27 * k, 1.2 * k, 0.45 * k], R = 0.56, C = st.umb ?? 0x1c1e24, n = 8; limb(m, H, [ux, uy + 0.06, uz], 0.008, 0.008, 0x2a2a2c, 4, { open: true, fx: uf }); for (let i = 0; i < n; i++) { const a = i / n * 6.2832, b = (i + 1) / n * 6.2832, A = [ux + Math.cos(a) * R, uy - 0.12, uz + Math.sin(a) * R], B = [ux + Math.cos(b) * R, uy - 0.12, uz + Math.sin(b) * R], T = [ux, uy + 0.1, uz]; m.tri(T, B, A, C, { shade: i & 1 ? 1 : 0.86, fx: uf }); m.tri(T, A, B, C, { shade: 0.5, fx: uf }); } }
  if (st.bag) {             // backpack + straps
    m.box(0.27 * k, 0.33 * k, 0.13 * k, 0, shY - 0.2 * k, -0.17 * k, st.bag, { fx: N0 }); m.box(0.24 * k, 0.12 * k, 0.05 * k, 0, shY - 0.28 * k, -0.25 * k, st.bag, { shade: 0.85, fx: N0 });
    for (const s of [-1, 1]) m.box(0.035 * k, 0.3 * k, 0.24 * k, s * 0.1 * k, shY - 0.06 * k, -0.02 * k, 0x3a2a1a, { rx: 0.15, fx: N0 });
  }
}
/** the cheap figure (phones / low tier): same proportions and colours, about a third of the triangles */
function personLo(m, st) {
  const k = st.h || 1, type = st.type, child = type === 'child', skirt = type === 'woman';
  const skin = SKIN[[0, 3, 5][st.skin % 3]], hair = HAIR[st.hair % HAIR.length];
  const hipY = 0.84 * k, shY = 1.36 * k, legR = 0.094 * k, hx = 0.092 * k, shX = 0.235 * k * (skirt ? 0.9 : 1), r = child ? 0.132 : 0.124 * k, headY = shY + 0.075 * k + r * 1.05;
  const topC = st.fixedTop ?? (st.top ?? 0xffffff), topT = st.fixedTop != null ? 0 : 1, legC = st.legs ?? 0xffffff, legT = st.legs != null ? 0 : 2, ry = Math.PI / 4;
  for (const s of [-1, 1]) {
    const f = (t) => fxc(t, 0, s * 0.52, hipY, 0);
    if (skirt) m.cyl(legR * 0.72, legR * 0.55, hipY, s * hx, hipY / 2, 0, skin, 4, { open: true, ry, fx: f(3) });
    else m.cyl(legR, legR * 0.72, hipY, s * hx, hipY / 2, 0, legC, 4, { open: true, ry, fx: f(legT) });
    m.box(0.095 * k, 0.07 * k, 0.22 * k, s * hx, 0.035 * k, 0.04 * k, st.shoe ?? 0x24201e, { fx: f(0) });
  }
  const tf = fxc(topT, 0);
  m.cyl(0.21 * k, 0.17 * k, shY + 0.1 * k - hipY, 0, (shY + hipY + 0.1 * k) / 2, 0, topC, 6, { sz: 0.62, sx: shX / (0.235 * k), fx: tf });
  if (skirt) m.cyl(0.17 * k, 0.27 * k, 0.42 * k, 0, hipY - 0.15 * k, 0, topC, 6, { open: true, sz: 0.8, fx: tf });
  else m.cyl(0.17 * k, 0.165 * k, 0.16 * k, 0, hipY + 0.04 * k, 0, legC, 6, { open: true, sz: 0.68, fx: fxc(legT, 0) });
  if (type === 'worker') m.cyl(0.22 * k, 0.19 * k, 0.34 * k, 0, shY - 0.2 * k, 0, 0xf2a61a, 6, { open: true, sz: 0.66, fx: N0 });
  const short = type === 'tourist' || child || skirt || type === 'worker';
  for (const s of [-1, 1]) { const aL = 0.58 * k; m.cyl(0.062 * k, 0.046 * k, aL, s * (shX + 0.035 * k), shY - aL / 2 + 0.02 * k, 0.01, short ? skin : topC, 4, { open: true, rz: s * 0.06, fx: fxc(short ? 3 : topT, 0, -s * 0.42, shY, 0) }); }
  m.sph(r, 0, headY, 0, skin, { sy: 1.12, fx: fxc(3, 0) }, 6); if (st.coat) m.cyl(0.176 * k, 0.215 * k, 0.4 * k, 0, hipY - 0.05 * k, 0, topC, 6, { open: true, sz: 0.76, fx: tf });
  if (type === 'worker') m.sph(r * 1.14, 0, headY + r * 0.42, 0, 0xf2c81a, { sy: 0.6, fx: N0 }, 6);
  else if (type === 'tourist') m.cyl(r * 0.8, r * 1.5, r * 0.7, 0, headY + r * 0.8, 0, 0xe9dcb8, 6, { fx: N0 });
  else if (st.cap) m.sph(r * 1.12, 0, headY + r * 0.3, 0, st.cap, { sy: 0.85, fx: N0 }, 6);
  else { m.sph(r * 1.07, 0, headY + r * 0.26, -r * 0.16, hair, { sy: 0.92, fx: N0 }, 6); if (skirt || st.long) m.box(r * 1.7, r * 1.8, r * 0.6, 0, headY - r * 0.6, -r * 0.7, hair, { fx: N0 }); }
}

// ------------------------------------------------------------------
// four-legged animals. Legs swing about the shoulder / hip in a trot (diagonal pairs together).
// ------------------------------------------------------------------
/** leg with a paw / hoof: a: top (inside the body), knee: middle joint, foot: ground point. sw: swing amplitude (sign = which diagonal), pivot at the top */
function leg(m, a, knee, foot, r0, r1, r2, col, footCol, footR, sw, seg, lo, tint) {
  const f = fxc(tint, 0, sw, a[1], a[2]), f0 = fxc(0, 0, sw, a[1], a[2]);
  if (lo) limb(m, a, foot, r0, r2, col, seg, { open: true, fx: f });
  else { limb(m, a, knee, r0, r1, col, seg, { open: true, fx: f }); limb(m, knee, foot, r1, r2, col, seg, { open: true, fx: f }); }
  if (footR > 0) m.sph(footR, foot[0], footR * 0.55, foot[2] + footR * 0.35, footCol, { sy: 0.6, sz: 1.35, fx: f0 }, lo ? 4 : 5);
}

/** dog (about 0.6 m long, back 0.45 m): the coat (white-ish) takes the instance tint, nose / eyes / collar / tongue / paws are fixed */
export function dog(m, lo) {
  const C = 0xf4ece0, B = 0xfffaf2, T = fxc(1, 0), D = 0x1a1412;
  const sw = 0.5, seg = lo ? 3 : 4;
  if (lo) m.sph(0.15, 0, 0.42, 0.04, C, { sx: 0.8, sy: 0.85, sz: 1.9, fx: T }, 6);
  else {
    m.sph(0.15, 0, 0.41, 0.12, C, { sx: 0.84, sy: 1.0, sz: 1.15, fx: T }, 7);                // chest
    m.sph(0.125, 0, 0.405, -0.02, C, { sx: 0.84, sy: 0.86, sz: 1.4, fx: T }, 6);             // waist
    m.sph(0.13, 0, 0.42, -0.15, C, { sx: 0.88, sy: 0.95, sz: 1.1, fx: T }, 6);               // haunch
    m.sph(0.11, 0, 0.35, 0.14, B, { sx: 0.7, sy: 0.75, sz: 1.0, fx: T }, 5);                 // pale chest
  }
  // neck + head
  limb(m, [0, 0.45, 0.2], [0, 0.58, 0.3], 0.09, 0.07, C, lo ? 4 : 6, { open: true, fx: T });
  m.sph(0.092, 0, 0.62, 0.32, C, { sx: 0.95, sy: 0.88, sz: 1.08, fx: T }, lo ? 5 : 7);         // skull
  m.sph(0.058, 0, 0.585, 0.415, B, { sx: 0.82, sy: 0.72, sz: 1.35, fx: T }, lo ? 4 : 6);       // muzzle
  m.sph(0.022, 0, 0.6, 0.49, D, { sx: 1.2, sy: 0.85, fx: N0 }, 4);                              // nose
  if (!lo) {
    plate(m, 0.045, 0.05, 0, 0.545, 0.455, 0xd85a6a, { rz: 0, fx: N0 });                        // tongue
    for (const s of [-1, 1]) plate(m, 0.026, 0.026, s * 0.048, 0.645, 0.398, D, { ry: s * 0.5, fx: N0 });   // eyes
    m.cyl(0.072, 0.082, 0.026, 0, 0.5, 0.24, 0xc8302a, 8, { open: true, rx: 0.75, fx: N0 });     // collar
  }
  for (const s of [-1, 1]) m.sph(0.055, s * 0.08, 0.63, 0.3, C, { sx: 0.32, sy: 1.15, sz: 0.75, rz: s * 0.45, shade: 0.72, fx: T }, 4);   // floppy ears
  // legs: front straight, hind with a hock; diagonal pairs swing together
  for (const s of [-1, 1]) {
    leg(m, [s * 0.075, 0.4, 0.15], [s * 0.075, 0.2, 0.16], [s * 0.072, 0.03, 0.17], 0.04, 0.03, 0.026, C, C, lo ? 0 : 0.032, s * sw, seg, lo, 1);
    leg(m, [s * 0.075, 0.42, -0.15], [s * 0.077, 0.2, -0.2], [s * 0.074, 0.03, -0.17], 0.05, 0.03, 0.026, C, C, lo ? 0 : 0.032, -s * sw, seg, lo, 1);
  }
  // tail: up and back, bobbing with the stride
  limb(m, [0, 0.46, -0.24], [0, 0.6, -0.37], 0.026, 0.012, C, lo ? 3 : 4, { open: true, fx: fxc(1, 0, 0.25, 0.46, -0.24) });
}

/** cow (back ~1.4 m): white with black patches (the coat takes the instance tint: white / brown / cream), pink muzzle and udder, horns, a tail with a tuft */
export function cow(m, lo) {
  const W = 0xf2efe8, K = 0x22201e, T = fxc(1, 0), P = 0xe0a8a0, H = 0x2a2420, sw = 0.36, seg = lo ? 4 : 5;
  m.sph(0.5, 0, 1.0, 0, W, { sx: 0.8, sy: 0.74, sz: 1.72, fx: T }, lo ? 7 : 10);                                 // barrel
  if (!lo) {
    m.sph(0.37, 0, 1.08, 0.48, W, { sx: 0.95, sy: 0.95, sz: 1.05, fx: T }, 7);                                     // shoulders
    m.sph(0.37, 0, 1.1, -0.55, W, { sx: 0.98, sy: 0.95, sz: 1.0, fx: T }, 7);                                      // hips
    // patches: shifted copies of the barrel poke through as irregular black spots
    for (const [dx, dy, dz, sc] of [[0.1, 0.08, 0.35, 0.97], [-0.12, 0.1, -0.45, 0.96], [0.08, 0.15, -0.2, 0.95]]) m.sph(0.5 * sc, dx, 1.0 + dy, dz, K, { sx: 0.8, sy: 0.74, sz: 1.72, fx: T }, 8);
    m.sph(0.14, 0, 0.66, -0.42, P, { sx: 1.1, sy: 0.7, sz: 1.1, fx: N0 }, 5);                                     // udder
  } else m.box(0.62, 0.3, 0.55, 0.1, 1.25, -0.2, K, { fx: T });
  limb(m, [0, 1.15, 0.62], [0, 0.98, 1.0], 0.29, 0.2, W, lo ? 5 : 7, { open: true, fx: T });                        // neck
  m.sph(0.2, 0, 0.98, 1.1, W, { sx: 0.82, sy: 1.0, sz: 1.2, fx: T }, lo ? 5 : 7);                                  // head
  m.sph(0.155, 0, 0.84, 1.3, P, { sx: 1.0, sy: 0.78, sz: 0.85, fx: N0 }, lo ? 4 : 6);                              // muzzle
  if (!lo) {
    m.sph(0.12, 0, 1.06, 1.18, K, { sx: 0.9, sy: 0.9, sz: 0.8, fx: T }, 5);                                        // face patch
    for (const s of [-1, 1]) {
      plate(m, 0.04, 0.04, s * 0.15, 1.02, 1.17, 0x0e0c0c, { ry: s * 0.9, fx: N0 });                                // eyes
      plate(m, 0.035, 0.03, s * 0.05, 0.85, 1.432, 0x5a3030, { fx: N0 });                                           // nostrils
      limb(m, [s * 0.1, 1.13, 1.05], [s * 0.2, 1.22, 1.03], 0.03, 0.012, 0xe8e0c8, 4, { open: true, fx: N0 });     // horns
    }
  }
  for (const s of [-1, 1]) m.sph(0.1, s * 0.22, 1.03, 1.03, W, { sx: 1.3, sy: 0.4, sz: 0.75, rz: -s * 0.25, shade: 0.85, fx: T }, 4);   // ears
  for (const s of [-1, 1]) for (const z of [-1, 1]) {
    const x = s * 0.24, zz = z * 0.56, sg = s * z * sw;
    leg(m, [x, 0.85, zz], [x, 0.4, zz + (z < 0 ? -0.06 : 0.02)], [x, 0.08, zz], 0.1, 0.07, 0.065, W, H, 0, sg, seg, lo, 1);
    m.cyl(0.075, 0.082, 0.1, x, 0.05, zz, H, lo ? 4 : 5, { open: true, fx: fxc(0, 0, sg, 0.85, zz) });               // hoof
  }
  limb(m, [0, 1.3, -0.84], [0, 0.6, -0.95], 0.03, 0.02, W, 3, { open: true, fx: T }); if (!lo) m.sph(0.06, 0, 0.56, -0.96, K, { sy: 1.6, fx: N0 }, 4);   // tail
}

/** sheep (back ~1 m): a lumpy fleece, dark face and legs */
export function sheep(m, lo) {
  const W = 0xf4f1ea, D = 0x2c2a28, T = fxc(1, 0), sw = 0.42, seg = lo ? 3 : 4;
  m.sph(0.42, 0, 0.66, 0, W, { sx: 0.95, sy: 0.82, sz: 1.28, fx: T }, lo ? 6 : 9);
  const puffs = lo ? [[0, 0.93, 0.12, 0.24], [0, 0.9, -0.28, 0.24]] : [[0, 0.95, 0.2, 0.25], [0.2, 0.84, -0.05, 0.23], [-0.2, 0.84, -0.05, 0.23], [0, 0.93, -0.3, 0.25], [0.27, 0.64, 0.25, 0.2], [-0.27, 0.64, 0.25, 0.2], [0, 0.72, -0.5, 0.22]];
  for (const [x, y, z, r] of puffs) m.sph(r, x, y, z, W, { shade: 0.95 + (y - 0.6) * 0.25, fx: T }, lo ? 5 : 7);
  m.sph(0.115, 0, 0.84, 0.55, D, { sx: 0.78, sy: 0.95, sz: 1.35, rx: 0.5, fx: N0 }, lo ? 5 : 6);                  // face
  m.sph(0.12, 0, 0.92, 0.47, W, { sx: 1.0, sy: 0.75, fx: T }, lo ? 4 : 5);                                          // topknot
  for (const s of [-1, 1]) {
    m.sph(0.07, s * 0.11, 0.86, 0.47, D, { sx: 1.4, sy: 0.38, sz: 0.65, rz: -s * 0.3, fx: N0 }, 4);                // ears
    if (!lo) plate(m, 0.028, 0.022, s * 0.066, 0.875, 0.61, 0xe8c87a, { ry: s * 0.7, fx: N0 });                    // eyes
  }
  for (const s of [-1, 1]) for (const z of [-1, 1]) leg(m, [s * 0.17, 0.42, z * 0.3], [s * 0.17, 0.22, z * 0.3], [s * 0.17, 0.03, z * 0.31], 0.045, 0.035, 0.032, D, D, 0, s * z * sw, seg, lo, 0);
  m.sph(0.09, 0, 0.7, -0.56, W, { sy: 1.1, fx: T }, 4);                                                               // tail
}

/** crab (0.4 m across, forward +z = claws): flat carapace, eyes, two pincers, four walking legs a side (two segments, swinging alternately). Hundreds live on a
 *  beach, so it stays cheap: ~1.8x the old blob on the high variant, the same on the low one. */
export function crab(m, lo) {
  const R = 0xffffff, L = 0xfff0e0, K = 0x161010, T = fxc(1, 0), cy = 0.11;
  m.sph(0.15, 0, cy, 0, R, { sx: 1.32, sy: 0.48, sz: 1.0, fx: T }, lo ? 6 : 8);                                     // carapace
  for (const s of [-1, 1]) {   // eyes
    if (lo) m.box(0.026, 0.05, 0.026, s * 0.05, cy + 0.07, 0.13, K, { fx: N0 });
    else { limb(m, [s * 0.04, cy + 0.03, 0.12], [s * 0.05, cy + 0.075, 0.135], 0.009, 0.008, L, 3, { open: true, fx: T }); m.sph(0.017, s * 0.05, cy + 0.085, 0.138, K, { fx: N0 }, 4); }
  }
  // walking legs: hip at the carapace rim, knee up and out, tip on the ground
  for (const s of [-1, 1]) for (let i = 0; i < 4; i++) {
    const z = 0.075 - i * 0.055, sp = 1 + i * 0.08, f = fxc(1, 0, (i % 2 ? 1 : -1) * s * 0.55, cy, z);
    const a = [s * 0.16, cy, z], kn = [s * 0.26 * sp, cy + 0.07, z * 1.25 - 0.01], tp = [s * 0.33 * sp, 0.005, z * 1.55 - 0.03];
    if (lo) limb(m, [s * 0.15, cy + 0.02, z], [s * 0.31 * sp, 0.005, z * 1.4 - 0.02], 0.016, 0.006, L, 3, { open: true, fx: f });
    else { limb(m, a, kn, 0.017, 0.014, L, 3, { open: true, fx: f }); limb(m, kn, tp, 0.014, 0.003, L, 3, { open: true, fx: f }); }
  }
  // claws: arm and a pincer hand with an upper and a lower finger, slightly open
  for (const s of [-1, 1]) {
    const f = fxc(1, 0, s * 0.12, cy, 0.12), a = [s * 0.12, cy, 0.1], e = [s * 0.21, cy + 0.035, 0.15], w = [s * 0.16, cy + 0.045, 0.22];
    if (lo) limb(m, a, w, 0.025, 0.025, R, 3, { open: true, fx: f });
    else { limb(m, a, e, 0.025, 0.022, R, 4, { open: true, fx: f }); limb(m, e, w, 0.022, 0.026, R, 4, { open: true, fx: f }); }
    m.sph(0.055, s * 0.145, cy + 0.05, 0.26, R, { sx: 0.75, sy: 0.65, sz: 1.25, ry: -s * 0.3, fx: f }, lo ? 4 : 5);  // palm
    if (!lo) {
      limb(m, [s * 0.135, cy + 0.065, 0.3], [s * 0.11, cy + 0.075, 0.37], 0.022, 0.004, R, 3, { open: true, fx: f });   // upper finger
      limb(m, [s * 0.135, cy + 0.03, 0.3], [s * 0.12, cy + 0.02, 0.36], 0.017, 0.004, K, 3, { open: true, fx: f });    // lower finger (dark tip)
    }
  }
}

/** hermit crab (~6 cm, forward +z): jointed walking legs and a big right claw sticking out of a borrowed spiral shell */
export function hermit(m, lo) {
  const O = 0xff6a2a, O2 = 0xff8a3a, Lg = 0xe8521e, S = 0xfff0e0, P = 0xff5a7a, K = 0x101010, seg = 3;
  m.sph(0.03, 0, 0.0205, 0.006, O, { sy: 0.5, sx: 1.1 }, lo ? 5 : 6);
  for (const s of [-1, 1]) {
    limb(m, [s * 0.008, 0.026, 0.03], [s * 0.011, 0.045, 0.036], 0.0018, 0.0014, O, seg, { open: true }); m.sph(0.0048, s * 0.011, 0.048, 0.037, K, {}, 4);   // eye stalks
    if (!lo) limb(m, [s * 0.005, 0.027, 0.036], [s * 0.022, 0.05, 0.078], 0.0009, 0.0006, O2, seg, { open: true });                                       // antennae
    const sc = s > 0 ? 1.3 : 0.85, f = fxc(1, 0, s * 0.15, 0.02, 0.03);                                                                                      // claws: the right one is big
    limb(m, [s * 0.02, 0.017, 0.026], [s * 0.032, 0.022, 0.046], 0.006, 0.0055, O2, 4, { open: true, fx: f });
    m.sph(0.012 * sc, s * 0.03, 0.024, 0.056 + 0.004 * sc, O2, { sx: 0.8, sy: 0.72, sz: 1.3, fx: f }, lo ? 4 : 5);
    if (!lo) { limb(m, [s * 0.03, 0.029, 0.066 * (0.9 + 0.1 * sc)], [s * 0.026, 0.031, 0.083 * (0.88 + 0.12 * sc)], 0.0045 * sc, 0.001, O2, seg, { open: true, fx: f }); limb(m, [s * 0.03, 0.019, 0.066 * (0.9 + 0.1 * sc)], [s * 0.028, 0.016, 0.079 * (0.88 + 0.12 * sc)], 0.0035 * sc, 0.001, 0x7a2a10, seg, { open: true, fx: f }); }
    for (let i = 0; i < 3; i++) {   // walking legs: hip, knee up and out, tip on the sand
      const z = 0.02 - i * 0.014, f2 = fxc(1, 0, (i % 2 ? 1 : -1) * s * 0.5, 0.018, z), kn = [s * 0.043, 0.032, z + 0.004], tp = [s * 0.057, 0.001, z + 0.01 - i * 0.004];
      if (lo) limb(m, [s * 0.022, 0.018, z], tp, 0.0035, 0.0012, Lg, seg, { open: true, fx: f2 }); else { limb(m, [s * 0.022, 0.018, z], kn, 0.0036, 0.003, Lg, seg, { open: true, fx: f2 }); limb(m, kn, tp, 0.003, 0.0008, Lg, seg, { open: true, fx: f2 }); }
    }
  }
  // the shell: a three-whorl spiral with pink bands
  m.sph(0.034, 0, 0.042, -0.014, S, { sy: 0.9 }, 6); m.sph(0.0345, 0, 0.0385, -0.014, P, { sy: 0.14 }, lo ? 6 : 8); m.sph(0.026, 0, 0.064, -0.026, 0xffe4f0, {}, 6);
  if (!lo) m.sph(0.0265, 0, 0.0625, -0.026, P, { sy: 0.14 }, 8); m.sph(0.017, 0, 0.079, -0.035, S, {}, 5);
}

/** sand hopper (~4 cm amphipod, forward +z): curled segmented body, long antennae, jointed legs; it moves in hops (reactions.js animal(), kind flag hop) */
export function hopper(m, lo) {
  const T = 0xf2c474, L = 0xffe2a4, A = 0xff8a2a, seg = 3;
  m.sph(0.0075, 0, 0.011, 0.0175, L, {}, 5); m.sph(0.011, 0, 0.0145, 0.005, T, { sy: 0.9, sz: 1.2 }, 5); m.sph(0.009, 0, 0.0135, -0.009, T, { sz: 1.1 }, 5); m.sph(0.006, 0, 0.0085, -0.0175, 0xe0a050, { sz: 1.3 }, 4);
  if (!lo) m.sph(0.0045, 0, 0.0055, -0.0255, 0xe0a050, { sz: 1.4, rx: 0.5 }, 4);   // tail fan
  for (const s of [-1, 1]) {
    m.sph(0.0023, s * 0.0045, 0.0145, 0.0235, 0x101010, {}, 3);
    limb(m, [s * 0.003, 0.016, 0.022], [s * 0.009, 0.026, 0.04], 0.0009, 0.0006, A, seg, { open: true }); if (!lo) limb(m, [s * 0.009, 0.026, 0.04], [s * 0.014, 0.022, 0.05], 0.0006, 0.0004, A, seg, { open: true });   // antennae
    for (let i = 0; i < 3; i++) {
      const z = 0.012 - i * 0.011, f = fxc(1, 0, (i % 2 ? 1 : -1) * s * 0.5, 0.01, z), kn = [s * 0.012, 0.014, z + 0.002], tp = [s * 0.015, 0.0005, z + 0.004];
      if (lo) limb(m, [s * 0.006, 0.01, z], tp, 0.0012, 0.0006, A, seg, { open: true, fx: f }); else { limb(m, [s * 0.006, 0.01, z], kn, 0.0012, 0.001, A, seg, { open: true, fx: f }); limb(m, kn, tp, 0.001, 0.0004, A, seg, { open: true, fx: f }); }
    }
  }
}

/** generic small four-legged body with swinging legs (kept for callers that want a quick critter). o: { L, W, H (back height), legH, body, legs, head: fn(m) } */
export function quadruped(m, o, lo) {
  const { L, W, H, legH, body, legs } = o, seg = lo ? 4 : 6, r = o.legR || W * 0.16;
  m.sph(1, 0, H, 0, body, { sx: W * 0.5, sy: (H - legH) * 0.62 + W * 0.2, sz: L * 0.5, fx: fxc(o.tint ? 1 : 0) }, lo ? 6 : 8);
  let i = 0; for (const z of [-L * 0.33, L * 0.33]) for (const s of [-1, 1]) { m.cyl(r, r * 0.7, legH, s * W * 0.3, legH / 2, z, legs, seg, { open: true, fx: fxc(0, 0, (i % 3 === 0 ? 1 : -1) * 0.45, legH, z) }); i++; }
  if (o.head) o.head(m);
}
