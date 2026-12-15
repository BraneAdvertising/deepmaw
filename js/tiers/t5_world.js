// T5 COSMOS - the world: the cosmic-web layout (sites), the nebula-painted ground (macro texture painter) and the SpaceWorld visual configuration.
//   The plane ("the star-dust sheet") has E = 430 U5, playable limit 0.94 E, nominal land radius landR = 335 U5 (spawn ring = landR - 24); U5 below.
//   THE UNIVERSE sits at the centre; eight web nodes on a ring around it are joined to it and to each other by glowing filaments (spokes + ring arcs + a few dead-end branches).
//   Galaxies, clusters, black holes and nebulae are placed ALONG the filaments (placers in t5_cosmos.js use `edgePoint`), stars and dust fill the voids too.
//   Everything here is local metres; `sites` runs in node too (supply_check builds a plain TierWorld), the painter is browser-only.
import { clamp, lerp, smoothstep, TAU, mkCanvas } from './kit.js';

const STEP = TAU / 12;
/** plane scale: the pace of the tier scales ~linearly with the plane's radius, so the whole layout (E, landR, web radii, limit) hangs on this one number (1 = E 430 / landR 335) */
export const U5 = 1;
export const T5L = { uni: { size: 40, rad: 20, y: 21 } };

/** point on the quadratic Bezier of a filament */
export const edgePoint = (e, t, out) => { const u = 1 - t, a = u * u, b = 2 * u * t, c = t * t; out.x = a * e.a.x + b * e.cx + c * e.b.x; out.z = a * e.a.z + b * e.cz + c * e.b.z; return out; };

/** world.sites: web nodes + filaments (angles chosen per seed, never within 8 degrees of a spawn angle so no node sits on a starter ring) + the exclusion body of the Universe */
export function sitesT5(w, rng) {
  const N = 8, nodes = [{ x: 0, z: 0, hub: true, w: 2 }], a0 = rng.range(0, TAU);
  for (let k = 0; k < N; k++) {
    let ang = a0 + (k + rng.range(-0.22, 0.22)) * TAU / N, f = ((ang / STEP) % 1 + 1) % 1; const d = Math.min(f, 1 - f) * STEP; if (d < 0.14) ang += (f < 0.5 ? 1 : -1) * (0.14 - d + 0.02);
    const r = rng.range(140, 272) * U5; nodes.push({ x: Math.cos(ang) * r, z: Math.sin(ang) * r, w: rng.range(0.8, 1.3), ang, r });
  }
  const edges = [], add = (A, B, bulge, wt, outward) => {
    const mx = (A.x + B.x) / 2, mz = (A.z + B.z) / 2, dx = B.x - A.x, dz = B.z - A.z, L = Math.hypot(dx, dz) || 1; let nx = -dz / L, nz = dx / L;
    if (outward && nx * mx + nz * mz < 0) { nx = -nx; nz = -nz; }
    edges.push({ a: A, b: B, cx: mx + nx * bulge, cz: mz + nz * bulge, len: L * 1.04, w: wt });
  };
  for (let k = 1; k <= N; k++) add(nodes[0], nodes[k], rng.range(-45, 45) * U5, 1.0);                       // spokes: Universe -> node
  for (let k = 1; k <= N; k++) add(nodes[k], nodes[k % N + 1], rng.range(12, 50) * U5, 0.8, true);          // ring arcs between neighbouring nodes
  for (let i = 0; i < 10; i++) {                                                                           // dead-end branches into the voids
    const A = nodes[1 + (i % N)], a = A.ang + rng.range(-0.7, 0.7), L = rng.range(50, 95) * U5, r2 = Math.min(Math.hypot(A.x, A.z) + L * 0.6, 340 * U5), B = { x: Math.cos(a) * r2, z: Math.sin(a) * r2 };
    add(A, B, rng.range(-18, 18) * U5, 0.45);
  }
  return { nodes, edges, bodies: [{ x: 0, z: 0, r: T5L.uni.rad + 9, kind: 'universe' }], byKey: {} };
}

const rgba = (c, a) => `rgba(${c[0] | 0},${c[1] | 0},${c[2] | 0},${a})`;

/** ground colour of the whole plane: indigo dust with nebula clouds that follow the filaments, glowing threads + nodes, faint speed grid, star speckle, rim fade. (canvas px <-> x = (px/S*2-1)E, z = (1-py/S*2)E) */
export function* macroT5(w, rng, S) {
  const E = w.E, n = w.noise, c = mkCanvas(S, S), g = c.getContext('2d'), s = S >> 2, small = mkCanvas(s, s), sg = small.getContext('2d'), id = sg.createImageData(s, s), d = id.data;
  const SX = (x) => (x / E + 1) * 0.5 * S, SZ = (z) => (1 - z / E) * 0.5 * S, px = S / (2 * E), W = w.sites, tp = { x: 0, z: 0 };
  // wobbly polyline of a filament (deterministic: thread j of the edge gets its own wobble phase)
  const thread = (e, k, amp, scale) => { const pts = [], m = 22, ph = k * 7.3 + e.len * 0.13; for (let i = 0; i <= m; i++) { const t = i / m; edgePoint(e, t, tp); const o = amp * Math.sin(Math.PI * t) * (n.fbm(tp.x * 0.03 + ph, tp.z * 0.03 - ph, 2) + 0.3 * Math.sin(t * 17 + ph)); const dx = e.b.x - e.a.x, dz = e.b.z - e.a.z, L = Math.hypot(dx, dz) || 1; pts.push([tp.x - dz / L * o * scale, tp.z + dx / L * o * scale]); } return pts; };
  const stroke = (ctx, pts, sx, sz, lw, style) => { ctx.strokeStyle = style; ctx.lineWidth = lw; ctx.beginPath(); for (let i = 0; i < pts.length; i++) { const X = sx(pts[i][0]), Z = sz(pts[i][1]); if (i) ctx.lineTo(X, Z); else ctx.moveTo(X, Z); } ctx.stroke(); };
  // ---- 1. density of the web on the small canvas (grey strokes of several widths) ----
  const dc = mkCanvas(s, s), dg = dc.getContext('2d'), sPx = s / (2 * E), sx = (x) => (x / E + 1) * 0.5 * s, sz = (z) => (1 - z / E) * 0.5 * s;
  dg.fillStyle = '#000'; dg.fillRect(0, 0, s, s); dg.globalCompositeOperation = 'lighter'; dg.lineCap = 'round'; dg.lineJoin = 'round';
  for (const e of W.edges) { const th = thread(e, 0, 14, 1); for (const [lw, a] of [[34, 0.1], [16, 0.16], [6, 0.3]]) stroke(dg, th, sx, sz, lw * sPx * e.w, `rgba(255,255,255,${a})`); }
  for (const nd of W.nodes) { const R = (nd.hub ? 90 : 42) * nd.w * sPx, X = sx(nd.x), Z = sz(nd.z), gr = dg.createRadialGradient(X, Z, 0, X, Z, R); gr.addColorStop(0, 'rgba(255,255,255,0.8)'); gr.addColorStop(1, 'rgba(255,255,255,0)'); dg.fillStyle = gr; dg.fillRect(X - R, Z - R, 2 * R, 2 * R); }
  const dens = dg.getImageData(0, 0, s, s).data; yield;
  // ---- 2. per-pixel dust + nebula clouds (a quarter of the final resolution, upscaled with smoothing) ----
  const cBase0 = [5, 4, 20], cBase1 = [15, 9, 42], cMag = [150, 38, 128], cTeal = [26, 118, 168], cAmber = [210, 120, 56], cViolet = [86, 50, 190];
  for (let j = 0; j < s; j++) {
    for (let i = 0; i < s; i++) {
      const x = ((i + 0.5) / s * 2 - 1) * E, z = (1 - (j + 0.5) / s * 2) * E, r = Math.hypot(x, z), rr = r / E, k = (j * s + i) * 4, dn = Math.min(1, dens[k] / 255 * 1.15);
      const wx = x + 40 * n.fbm(x * 0.005 + 11, z * 0.005 - 3, 2), wz = z + 40 * n.fbm(x * 0.005 - 7, z * 0.005 + 5, 2);
      const f = n.fbm(x * 0.008, z * 0.008, 4) * 0.5 + 0.5, f2 = n.fbm(wx * 0.014 + 20, wz * 0.014 - 9, 4) * 0.5 + 0.5, hue = smoothstep(0.3, 0.7, n.fbm(x * 0.006 + 40, z * 0.006 + 17, 2) * 0.5 + 0.5), edge = 1 - smoothstep(0.8, 0.985, rr);
      const cl = smoothstep(0.38, 0.85, f2) * (0.22 + 1.15 * dn), core = dn * dn * smoothstep(0.45, 0.8, f);
      let R = lerp(cBase0[0], cBase1[0], f), G = lerp(cBase0[1], cBase1[1], f), B = lerp(cBase0[2], cBase1[2], f);
      const m = (1 - hue) * cl, t = hue * cl, v = (0.4 + 0.6 * f) * dn * 0.5;
      R += (cMag[0] * m + cTeal[0] * t + cViolet[0] * v) * 0.5 + cAmber[0] * core * 0.34; G += (cMag[1] * m + cTeal[1] * t + cViolet[1] * v) * 0.5 + cAmber[1] * core * 0.34; B += (cMag[2] * m + cTeal[2] * t + cViolet[2] * v) * 0.5 + cAmber[2] * core * 0.34;
      const voidK = 0.78 + 0.22 * dn; d[k] = R * edge * voidK; d[k + 1] = G * edge * voidK; d[k + 2] = B * edge * voidK; d[k + 3] = 255;
    }
    if ((j & 15) === 15) yield;
  }
  sg.putImageData(id, 0, 0); yield;
  g.imageSmoothingEnabled = true; g.imageSmoothingQuality = 'high'; g.fillStyle = '#04031a'; g.fillRect(0, 0, S, S); g.drawImage(small, 0, 0, S, S); yield;

  // ---- 3. faint grid (speed read): 16 m cells, a stronger line every 80 m ----
  g.save(); g.beginPath(); g.arc(S / 2, S / 2, S * 0.5 * 0.97, 0, TAU); g.clip(); const lw = Math.max(1, S / 1024);
  for (let m = -432; m <= 432; m += 16) { const major = m % 80 === 0, a = major ? 0.05 : 0.02; g.strokeStyle = `rgba(170,150,255,${a})`; g.lineWidth = major ? lw * 1.4 : lw; const p = (m / E + 1) * 0.5 * S; g.beginPath(); g.moveTo(p, 0); g.lineTo(p, S); g.stroke(); g.beginPath(); g.moveTo(0, p); g.lineTo(S, p); g.stroke(); }
  g.restore(); yield;

  // ---- 4. glowing threads (soft halo + thin hot core + fine side filaments) and node glows ----
  g.globalCompositeOperation = 'lighter'; g.lineCap = 'round'; g.lineJoin = 'round'; const sp = rng;
  for (const e of W.edges) {
    const th = thread(e, 0, 14, 1);
    stroke(g, th, SX, SZ, 9 * px * e.w, 'rgba(150,90,255,0.07)'); stroke(g, th, SX, SZ, 3.2 * px * e.w, 'rgba(255,150,220,0.16)'); stroke(g, th, SX, SZ, Math.max(1.4, 0.9 * px) * e.w, 'rgba(255,220,240,0.42)');
    for (let q = 1; q <= 3; q++) { const t2 = thread(e, q, 22 + 8 * q, 1.0 + 0.3 * q); stroke(g, t2, SX, SZ, Math.max(1, 0.5 * px), `rgba(${q === 2 ? '120,220,255' : '255,180,230'},${0.16 / q + 0.05})`); }
  }
  for (const nd of W.nodes) {
    const X = SX(nd.x), Z = SZ(nd.z), R = (nd.hub ? 80 : 34) * nd.w * px, gr = g.createRadialGradient(X, Z, 0, X, Z, R);
    gr.addColorStop(0, nd.hub ? 'rgba(255,240,255,0.55)' : 'rgba(255,230,210,0.5)'); gr.addColorStop(0.3, nd.hub ? 'rgba(200,140,255,0.22)' : 'rgba(255,170,200,0.2)'); gr.addColorStop(1, 'rgba(120,60,220,0)'); g.fillStyle = gr; g.fillRect(X - R, Z - R, 2 * R, 2 * R);
  }
  yield;

  // ---- 5. star speckle: round dim dots (a few bright ones), more of them near the filaments ----
  const dot = (x, z, rad, col, a) => { g.fillStyle = rgba(col, a); g.beginPath(); g.arc(SX(x), SZ(z), rad, 0, TAU); g.fill(); };
  const pal = [[255, 255, 255], [190, 210, 255], [255, 226, 190], [255, 190, 220]];
  for (let b = 0; b < 8; b++) {
    for (let i = 0; i < 700; i++) {
      const a = sp.range(0, TAU), r = Math.sqrt(sp.next()) * E * 0.95, x = Math.cos(a) * r, z = Math.sin(a) * r, di = dens[((((1 - z / E) * 0.5 * s) | 0) * s + (((x / E + 1) * 0.5 * s) | 0)) * 4] / 255;
      if (sp.next() > 0.35 + 0.65 * di) continue; const bright = sp.next() < 0.06; dot(x, z, Math.max(1.2, (bright ? 0.9 : 0.5) * px * (0.6 + sp.next())), pal[(sp.next() * 4) | 0], bright ? 0.75 : 0.1 + 0.3 * sp.next());
    }
    yield;
  }
  g.globalCompositeOperation = 'source-over';
  // ---- 6. rim: fade to black so the plane ends in a soft edge ----
  { const cx = S / 2, gr = g.createRadialGradient(cx, cx, S * 0.5 * 0.9, cx, cx, S * 0.5 * 0.995); gr.addColorStop(0, 'rgba(2,2,10,0)'); gr.addColorStop(1, 'rgba(2,2,10,1)'); g.fillStyle = gr; g.fillRect(0, 0, S, S); }
  yield;
  return c;
}

/** SpaceWorld configuration of the cosmos: lighting (headlamp + coloured rim), sky, four parallax star shells, dust motes, the Universe's aura, background galaxies */
export const SPACE_T5 = {
  fogMul: 0.2, key: { elev: 40, side: 0.5 }, rim: { color: 0xff6ec8, i: 1.4, elev: 14, side: -0.7 },
  sky: { band: [0.2, 0.78, 0.55], bandCol: 0x9a6ad0, bandAmt: 0.5, nebA: 0x6a1a8a, nebB: 0x0a5a8a, nebAmt: 0.5, stars: 1.2, sunAmt: 0 },
  shells: [{ n: 900, r: 640, size: 1.7, k: 1, bright: 0.9 }, { n: 360, r: 600, size: 2.4, k: 0.92, bright: 1 }, { n: 140, r: 560, size: 3.3, k: 0.8, bright: 1 }, { n: 50, r: 520, size: 4.4, k: 0.66, bright: 1, cols: [0xffffff, 0xffd0f0, 0xc0e0ff] }],
  dust: { n: 380, col: 0xc8b0ff, col2: 0xffd0e8, gain: 1 },
  galaxies: { n: 70, r: 700, size: 120 },
  halos: [{ kind: 't5_universe', x: 0, y: T5L.uni.y, z: 0, size: 190, color: 0xa88aff, i: 1.25, near: [12, 80], nearMin: 0.3, stops: [[0, 'rgba(230,214,255,1)'], [0.12, 'rgba(176,136,255,0.5)'], [0.4, 'rgba(112,72,230,0.16)'], [1, 'rgba(60,30,170,0)']] }],
};
