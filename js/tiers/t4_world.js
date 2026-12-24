// T4 SOLAR SYSTEM - the world: layout of the system (sites), the dust-disc macro texture painter and the SpaceWorld visual configuration.
//   The disc ("ecliptic") has E = 480, playable limit 451, the nominal land radius landR = 380 (spawn ring = landR - 24 = 356).
//   The Sun sits at the centre, eight planets on painted orbit rings, a rocky belt between Mars and Jupiter, an icy Kuiper belt outside Neptune (the hero starts INSIDE it).
//   Everything here is local metres; `sites` runs in node too (supply_check builds a plain TierWorld), the painter is browser-only.
import { RNG, clamp, lerp, smoothstep, TAU, mkCanvas } from './kit.js';

const STEP = TAU / 12;
// size = nominal diameter of the kind (local m); rad = clearance radius (incl. rings) used by the placers / painter
export const T4L = {
  sun: { size: 33, rad: 16.5, y: 17.5 },
  planets: [
    { key: 'mercury', orbit: 52, size: 4.4, rad: 2.2, col: [150, 140, 130] },
    { key: 'venus', orbit: 78, size: 10.5, rad: 5.3, col: [230, 190, 120] },
    { key: 'earth', orbit: 104, size: 11.5, rad: 5.8, col: [80, 150, 240] },
    { key: 'mars', orbit: 132, size: 6.2, rad: 3.1, col: [220, 110, 70] },
    { key: 'jupiter', orbit: 232, size: 27, rad: 13.5, col: [220, 170, 120] },
    { key: 'saturn', orbit: 270, size: 29, rad: 14.5, col: [230, 205, 150] },
    { key: 'uranus', orbit: 302, size: 19, rad: 9.5, col: [140, 220, 230] },
    { key: 'neptune', orbit: 330, size: 18, rad: 9, col: [70, 110, 240] },
  ],
  belt: [160, 202], kuiper: [350, 470],
};

/** world.sites: the angle of every planet (chosen per seed, never within 7 degrees of a spawn angle so a planet cannot sit on the starter ring) + exclusion bodies for the placers */
export function sitesT4(w, rng) {
  const planets = [], bodies = [{ x: 0, z: 0, r: T4L.sun.rad + 7, kind: 'sun' }];
  let a = rng.range(0, TAU);
  for (const P of T4L.planets) {
    a += rng.range(1.3, 2.3);
    let ang = a % TAU, f = ((ang / STEP) % 1 + 1) % 1;   // distance to the nearest spawn angle (multiples of STEP)
    const d = Math.min(f, 1 - f) * STEP; if (d < 0.14) ang += (f < 0.5 ? 1 : -1) * (0.14 - d + 0.02);
    ang = (ang % TAU + TAU) % TAU;
    const x = Math.cos(ang) * P.orbit, z = Math.sin(ang) * P.orbit;
    planets.push({ ...P, ang, x, z }); bodies.push({ x, z, r: P.rad + 4, kind: P.key });
  }
  return { planets, bodies, byKey: Object.fromEntries(planets.map((p) => [p.key, p])), belt: T4L.belt, kuiper: T4L.kuiper };
}

const C = (hex) => [(hex >> 16) & 255, (hex >> 8) & 255, hex & 255];
const rgba = (c, a) => `rgba(${c[0] | 0},${c[1] | 0},${c[2] | 0},${a})`;

/** ground colour of the whole disc: dust field, dust lanes, orbit rings, belt / Kuiper speckle, faint grid, planet pools, sun glow, rim fade. (canvas px <-> x = (px/S*2-1)E, z = (1-py/S*2)E) */
export function* macroT4(w, rng, S) {
  const E = w.E, n = w.noise, c = mkCanvas(S, S), g = c.getContext('2d'), s = S >> 2, small = mkCanvas(s, s), sg = small.getContext('2d'), id = sg.createImageData(s, s), d = id.data;
  const cDeep = C(0x000001), cMid = C(0x0a0b12), cBlue = C(0x141a28), cWarm = C(0x8a5a34), cBelt = C(0x50443a), cIce = C(0x2c3a48), cLane = C(0x000001), SX = (x) => (x / E + 1) * 0.5 * S, SZ = (z) => (1 - z / E) * 0.5 * S;
  for (let j = 0; j < s; j++) {
    for (let i = 0; i < s; i++) {
      const x = ((i + 0.5) / s * 2 - 1) * E, z = (1 - (j + 0.5) / s * 2) * E, r = Math.hypot(x, z), rr = r / E, k = (j * s + i) * 4;
      const f = n.fbm(x * 0.009, z * 0.009, 4) * 0.5 + 0.5, wx = x + 45 * n.fbm(x * 0.004 + 11, z * 0.004 - 3, 2), wz = z + 45 * n.fbm(x * 0.004 - 7, z * 0.004 + 5, 2);
      const lane = smoothstep(0.62, 1, 1 - Math.abs(n.fbm(wx * 0.012, wz * 0.012, 3) * 2)), cl = smoothstep(0.35, 0.8, f);
      const edge = 1 - smoothstep(0.8, 0.985, rr), sun = Math.exp(-(r * r) / (95 * 95)), belt = Math.exp(-Math.pow((r - 181) / 24, 2)) * (0.45 + 0.8 * f), kb = smoothstep(340, 362, r) * (1 - smoothstep(452, 476, r)) * (0.4 + 0.9 * (n.fbm(x * 0.02 + 40, z * 0.02, 3) * 0.5 + 0.5));
      let t = clamp(0.1 + 0.8 * cl + 0.18 * (1 - rr), 0, 1);
      let R = lerp(cDeep[0], cMid[0], t), G = lerp(cDeep[1], cMid[1], t), B = lerp(cDeep[2], cMid[2], t);
      const bl = clamp(0.5 * (1 - rr) * cl + 0.25 * f * f, 0, 1); R += (cBlue[0] - R) * bl * 0.4; G += (cBlue[1] - G) * bl * 0.4; B += (cBlue[2] - B) * bl * 0.4;
      const ln = lane * 0.55 * (1 - sun); R += (cLane[0] - R) * ln; G += (cLane[1] - G) * ln; B += (cLane[2] - B) * ln;
      R += cWarm[0] * sun * 0.75 * (0.6 + 0.6 * f); G += cWarm[1] * sun * 0.75 * (0.6 + 0.6 * f); B += cWarm[2] * sun * 0.75 * (0.6 + 0.6 * f);
      R += cBelt[0] * belt * 0.5; G += cBelt[1] * belt * 0.5; B += cBelt[2] * belt * 0.45; R += cIce[0] * kb * 0.14; G += cIce[1] * kb * 0.14; B += cIce[2] * kb * 0.22;
      d[k] = R * edge; d[k + 1] = G * edge; d[k + 2] = B * edge; d[k + 3] = 255;
    }
    if ((j & 15) === 15) yield;
  }
  sg.putImageData(id, 0, 0); yield;
  g.imageSmoothingEnabled = true; g.imageSmoothingQuality = 'high'; g.fillStyle = '#000001'; g.fillRect(0, 0, S, S); g.drawImage(small, 0, 0, S, S); yield;

  // ---- faint grid (speed read): 12 m cells, a stronger line every 60 m; fades toward the rim ----
  g.save(); g.beginPath(); g.arc(S / 2, S / 2, S * 0.5 * 0.97, 0, TAU); g.clip(); const px = S / (2 * E), lw = Math.max(1, S / 1024);
  for (let m = -480; m <= 480; m += 12) {
    const major = m % 60 === 0, a = 0; if (!a) continue; g.strokeStyle = `rgba(150,170,255,${a})`; g.lineWidth = major ? lw * 1.4 : lw; const p = (m / E + 1) * 0.5 * S;
    g.beginPath(); g.moveTo(p, 0); g.lineTo(p, S); g.stroke(); g.beginPath(); g.moveTo(0, p); g.lineTo(S, p); g.stroke();
  }
  g.restore(); yield;

  // ---- orbit rings: soft glow + thin core in the planet's colour; belt edges dashed ----
  g.globalCompositeOperation = 'lighter';
  const P = w.sites.planets, cx = S / 2, cy = S / 2;
  for (const p of P) {
    const col = p.col, rr = p.orbit * px;
    g.strokeStyle = rgba(col, 0.022); g.lineWidth = Math.max(2, 7 * px); g.beginPath(); g.arc(cx, cy, rr, 0, TAU); g.stroke();
    g.strokeStyle = rgba([150, 160, 180], 0.085); g.lineWidth = Math.max(1, 0.35 * px); g.beginPath(); g.arc(cx, cy, rr, 0, TAU); g.stroke();
  }
  g.setLineDash([6 * px, 5 * px]); g.strokeStyle = 'rgba(190,150,110,0)'; g.lineWidth = Math.max(1, 0.8 * px);
  for (const r0 of w.sites.belt) { g.beginPath(); g.arc(cx, cy, r0 * px, 0, TAU); g.stroke(); }
  g.strokeStyle = 'rgba(120,170,235,0)'; for (const r0 of [w.sites.kuiper[0]]) { g.beginPath(); g.arc(cx, cy, r0 * px, 0, TAU); g.stroke(); }
  g.setLineDash([]); yield;

  // ---- planet pools: a soft coloured glow on the dust under every planet ----
  for (const p of P) {
    const X = SX(p.x), Z = SZ(p.z), R2 = p.rad * 2.6 * px, gr = g.createRadialGradient(X, Z, p.rad * 0.4 * px, X, Z, R2);
    gr.addColorStop(0, rgba(p.col, 0.07)); gr.addColorStop(0.45, rgba(p.col, 0.025)); gr.addColorStop(1, rgba(p.col, 0)); g.fillStyle = gr; g.fillRect(X - R2, Z - R2, 2 * R2, 2 * R2);
  }
  { const R2 = 60 * px, gr = g.createRadialGradient(cx, cy, 10 * px, cx, cy, R2); gr.addColorStop(0, 'rgba(255,170,90,0.5)'); gr.addColorStop(0.5, 'rgba(255,130,60,0.16)'); gr.addColorStop(1, 'rgba(255,100,40,0)'); g.fillStyle = gr; g.fillRect(cx - R2, cy - R2, 2 * R2, 2 * R2); }
  yield;

  // ---- speckle: belt rocks (warm), Kuiper ice (blue), field stars of dust (white), tiny squares ----
  const dot = (x, z, sz, col, a) => { g.fillStyle = rgba(col, a); g.beginPath(); g.arc(SX(x), SZ(z), sz * 0.6, 0, TAU); g.fill(); };
  const sp = new RNG((w.seed0 * 31 + 4) >>> 0);
  for (let b = 0; b < 6; b++) { for (let i = 0; i < 1100; i++) { const t = sp.range(0, TAU), r = sp.range(w.sites.belt[0] - 6, w.sites.belt[1] + 6), a = 0.1 + 0.28 * sp.next(), zz = (0.4 + 1.0 * sp.next()) * px; dot(Math.cos(t) * r, Math.sin(t) * r, Math.max(1.2, zz), sp.next() < 0.5 ? [200, 160, 120] : [150, 130, 110], a); } yield; }
  for (let b = 0; b < 6; b++) { for (let i = 0; i < 1500; i++) { const t = sp.range(0, TAU), r = sp.range(w.sites.kuiper[0] - 4, w.sites.kuiper[1] - 6), a = 0.07 + 0.2 * sp.next(), zz = (0.4 + 1.0 * sp.next()) * px; dot(Math.cos(t) * r, Math.sin(t) * r, Math.max(1.2, zz), sp.next() < 0.6 ? [150, 200, 255] : [220, 235, 255], a); } yield; }
  g.globalCompositeOperation = 'source-over';

  // ---- rim: fade to black so the disc ends in a soft edge ----
  { const gr = g.createRadialGradient(cx, cy, S * 0.5 * 0.9, cx, cy, S * 0.5 * 0.995); gr.addColorStop(0, 'rgba(2,3,10,0)'); gr.addColorStop(1, 'rgba(2,3,10,1)'); g.fillStyle = gr; g.fillRect(0, 0, S, S); }
  yield;
  return c;
}

/** SpaceWorld configuration of the solar system: lighting, sky, star shells, dust, the Sun's corona */
export const SPACE_T4 = {
  fogMul: 0.28, key: { elev: 34, side: 1.5 }, rim: { color: 0xfff1dc, i: 4.2, at: { x: 0, y: 17.5, z: 0 } },
  sky: { band: [0.25, 0.8, 0.5], bandCol: 0xb4bcd8, bandAmt: 0.13, nebA: 0x301420, nebB: 0x0c1c30, nebAmt: 0.10, stars: 1, sunAmt: 0.55, sunCol: 0xffc480 },
  sunAt: { x: 0, y: 17.5, z: 0, kind: 't4_sun' },
  shells: [{ n: 700, r: 640, size: 1.7, k: 1, bright: 0.85 }, { n: 260, r: 600, size: 2.3, k: 0.9, bright: 1 }, { n: 90, r: 560, size: 3.0, k: 0.78, bright: 1 }],
  dust: { n: 360, col: 0xaac4ff, col2: 0xffe2b8, gain: 1 },
  halos: [{ kind: 't4_sun', x: 0, y: 17.5, z: 0, size: 150, corona: 16.5, near: [10, 60], nearMin: 0.35 }],
};
