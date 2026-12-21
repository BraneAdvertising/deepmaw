// FERROX's swim form (driven by js/ferrox_jets.js FerroxJets.update). FERROX itself stays in sight: in the water its body slides into a swimming shape (js/kaijuAnim.js
// ferroxSwim: the head run out ahead and up, the arms swept back, the legs together) and armour plates unfold into the gaps between its parts, so that it becomes one
// streamlined machine: a collar from the head to the shoulders, a prow on each shoulder, a keel under the breast, plates down the spine and between the legs, fins on
// the forearms and calves, flukes behind the feet, two thrusters under the shins. The face is the foremost part: the mouth, the bite and the beam stay clear.
// All of it is built in code: loose, uneven plates with worn, bevelled edges and one painted atlas in the colours of FERROX's own GLB (a paint for each growth form).
//   COST    one skinned mesh for everything solid and one for everything that glows: two draw calls, one skeleton of rigid bones.
//   FRAME   x = side, u = up out of its back, f = ahead (over its head), in radii, measured from the chest bone. The model's own axes are (x, f, -u). The plates are
//           made for the widest form (f3); w narrows them for the smaller ones (they are narrower all over by about as much as their shoulders).
//   DEPLOY  pose(k): 0 folded away .. 1 out; each part has its own slice of k. Folded it is hidden and out of the frame's work.
// Materials, atlas and geometries are made once and never disposed; Game.warmup compiles both programs through warmHull().
import * as THREE from 'three';
import { LO } from './model_fx.js';

const clamp = (v, a, b) => (v < a ? a : v > b ? b : v), lerp = (a, b, t) => a + (b - a) * t;
const ease = (k, a, b) => { const t = clamp((k - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); };
const snap = (k, a, b) => { const t = clamp((k - a) / (b - a), 0, 1), s = t - 1; return 1 + 2.2 * s * s * s + 1.2 * s * s; };   /* runs a little past its stop and back: a machine part hitting its latch */

// ---------------------------------------------------------------------------------------------- the painted atlas: 4 x 4 cells of armour, each about one radius square
const NC = 4, C_ = { main: 0, two: 4, acc: 8, dark: 11, steel: 12, grille: 13, hazard: 14, bare: 15 }, ACC = [0, 1, 2, 2];   /* main, two: the form's paint (+ form 0..3), two layouts; acc + ACC[form] */
const BASE = [[150, 150, 138], [92, 108, 100], [84, 94, 106], [90, 97, 99]], RED = [[172, 104, 42], [156, 74, 40], [132, 52, 38]];
const PAINT = [...BASE, ...BASE, ...RED, [44, 49, 54], [104, 112, 114], [34, 37, 42], [160, 104, 36], [126, 134, 138]], RUST = [0.45, 0.5, 0.5, 0.7, 0.5, 0.5, 0.5, 0.7, 0.45, 0.5, 0.5, 0.6, 0.5, 0.5, 0.5, 0.55];
function noiseTile(n, cells, seed) {   /* periodic value noise, n x n */
  let s = seed; const rnd = () => ((s = (s * 16807) % 2147483647) / 2147483647), g = Array.from({ length: cells * cells }, rnd), o = new Float32Array(n * n);
  for (let y = 0; y < n; y++) for (let x = 0; x < n; x++) { const u = x / n * cells, v = y / n * cells, i = u | 0, j = v | 0, a = u - i, b = v - j, p = a * a * (3 - 2 * a), q = b * b * (3 - 2 * b), i1 = (i + 1) % cells, j1 = (j + 1) % cells; o[y * n + x] = lerp(lerp(g[j * cells + i], g[j * cells + i1], p), lerp(g[j1 * cells + i], g[j1 * cells + i1], p), q); }
  return o;
}
/** paint one cell: a dark groove frame, uneven panels (the cell cut by slanted lines), one panel in the accent colour, bolts, vents, stencils */
function paintCell(c, h, r, x0, y0, S, k, rnd) {
  const P = PAINT[r], rgb = (a, m = 1) => `rgb(${a.map((v) => clamp(Math.round(v * m), 0, 255)).join(',')})`, grey = (v) => `rgb(${v},${v},${v})`, poly = (q, p) => { q.beginPath(); p.forEach(([x, y], i) => (i ? q.lineTo(x0 + x * S, y0 + y * S) : q.moveTo(x0 + x * S, y0 + y * S))); q.closePath(); };
  c.fillStyle = rgb(P); c.fillRect(x0, y0, S, S); h.fillStyle = grey(170); h.fillRect(x0, y0, S, S);
  if (r === C_.grille) { for (let y = 0; y < 1; y += 0.125) { c.fillStyle = rgb(P, 2.1); c.fillRect(x0, y0 + y * S, S, 0.045 * S); c.fillStyle = 'rgb(8,9,11)'; c.fillRect(x0, y0 + (y + 0.055) * S, S, 0.06 * S); h.fillStyle = grey(215); h.fillRect(x0, y0 + y * S, S, 0.05 * S); h.fillStyle = grey(50); h.fillRect(x0, y0 + (y + 0.055) * S, S, 0.06 * S); } return; }
  if (r === C_.hazard) { c.fillStyle = 'rgb(28,28,30)'; for (let i = -4; i < 6; i++) { poly(c, [[i / 4, 1], [i / 4 + 0.125, 1], [i / 4 + 0.525, 0], [i / 4 + 0.4, 0]]); c.fill(); } return; }
  if (r === C_.bare) return;
  // panels: rows of uneven height, each cut once or twice by a slanted joint
  const rows = [0, 0.3 + 0.12 * rnd(), 0.66 + 0.1 * rnd(), 1], ac = r < 4 ? RED[ACC[r]] : r < 8 ? RED[ACC[r - 4]] : null, pick = (rnd() * 5) | 0; let n = 0;
  for (let i = 0; i < 3; i++) { const cuts = [0, ...(i === 1 ? [0.38 + 0.2 * rnd()] : [0.28 + 0.14 * rnd(), 0.62 + 0.14 * rnd()]), 1]; for (let j = 0; j < cuts.length - 1; j++, n++) { const sl = 0.05 * (i % 2 ? 1 : -1), g = 0.011, a = cuts[j] + (j ? sl : 0), b = cuts[j + 1] + (j < cuts.length - 2 ? sl : 0), a2 = cuts[j] - (j ? sl : 0), b2 = cuts[j + 1] - (j < cuts.length - 2 ? sl : 0), t = rows[i], u = rows[i + 1];
    const Q = (d) => [[a + d, t + d], [b - d, t + d], [b2 - d, u - d], [a2 + d, u - d]], red = ac && n === pick; for (const q of [c, h]) { q.fillStyle = q === c ? 'rgb(14,15,17)' : grey(40); poly(q, Q(0)); q.fill(); }
    c.fillStyle = rgb(P, 1.5); poly(c, Q(g)); c.fill(); c.fillStyle = red ? rgb(ac, 0.95) : rgb(P, 0.78 + 0.4 * rnd()); poly(c, Q(g * 1.9)); c.fill(); h.fillStyle = grey(red ? 150 : 185); poly(h, Q(g * 1.4)); h.fill();   /* a worn, bright rim round each panel, as on the GLB */
    const w = b - a, H = u - t, kind = (n + r) % 4; if (kind === 1) for (let v = 0; v < 4; v++) { const y = t + H * (0.28 + 0.13 * v); c.fillStyle = 'rgb(10,11,13)'; c.fillRect(x0 + (a + w * 0.3) * S, y0 + y * S, w * 0.4 * S, H * 0.055 * S); h.fillStyle = grey(50); h.fillRect(x0 + (a + w * 0.3) * S, y0 + y * S, w * 0.4 * S, H * 0.055 * S); }
    if (kind === 2) { c.lineWidth = h.lineWidth = Math.max(1, 2 * k); c.strokeStyle = 'rgba(12,13,15,.8)'; h.strokeStyle = grey(80); for (const q of [c, h]) { q.beginPath(); q.moveTo(x0 + (a + w * 0.2) * S, y0 + (t + H * 0.75) * S); q.lineTo(x0 + (a + w * 0.2) * S, y0 + (t + H * 0.4) * S); q.lineTo(x0 + (a + w * 0.45) * S, y0 + (t + H * 0.25) * S); q.lineTo(x0 + (a + w * 0.8) * S, y0 + (t + H * 0.25) * S); q.stroke(); } }
    for (const [p, q] of [[0, 0], [1, 0], [0, 1], [1, 1]]) { if (rnd() < 0.2) continue; const bx = x0 + (p ? lerp(b, b2, q) - 0.05 : lerp(a, a2, q) + 0.05) * S, by = y0 + (q ? u - 0.05 : t + 0.05) * S; const dot = (z, f, rad) => { z.fillStyle = f; z.beginPath(); z.arc(bx, by, rad * k, 0, 7); z.fill(); }; dot(c, 'rgb(12,13,15)', 5.4); dot(c, 'rgb(140,148,150)', 3.6); dot(h, grey(70), 5.4); dot(h, grey(235), 3.6); }   /* bolts */
  } }
}
function paintAtlas() {
  const S = LO ? 512 : 1024, cs = S / NC, k = S / 1024, mk = () => { const c = document.createElement('canvas'); c.width = c.height = S; return c; }, C = mk(), HC = mk(), c = C.getContext('2d', { willReadFrequently: true }), h = HC.getContext('2d', { willReadFrequently: true });
  let s = 7; const rnd = () => ((s = (s * 16807) % 2147483647) / 2147483647);
  for (let r = 0; r < NC * NC; r++) { const x = (r % NC) * cs, y = ((r / NC) | 0) * cs; for (const q of [c, h]) { q.save(); q.beginPath(); q.rect(x, y, cs, cs); q.clip(); } paintCell(c, h, r, x, y, cs, k, rnd); c.restore(); h.restore(); }
  c.lineWidth = Math.max(1, k); for (let i = 0; i < 320; i++) { const x = rnd() * S, y = rnd() * S, l = (10 + 40 * rnd()) * k; c.strokeStyle = `rgba(205,214,214,${0.12 + 0.28 * rnd()})`; c.beginPath(); c.moveTo(x, y); c.lineTo(x + l, y + (rnd() - 0.5) * l * 1.6); c.stroke(); }   /* scratches */
  // wear: rust in blotches, grime running down from the plate edges, grain; roughness and metalness follow it; the normal map comes from the height canvas
  const N = 256, n1 = noiseTile(N, 8, 11), n2 = noiseTile(N, 32, 23), n3 = noiseTile(N, 128, 31), I = c.getImageData(0, 0, S, S), D = I.data, HD = h.getImageData(0, 0, S, S).data, RM = c.createImageData(S, S), Rm = RM.data, Hh = new Float32Array(S * S), f = N / S;
  for (let y = 0; y < S; y++) { const cy = Math.min(NC - 1, (y / cs) | 0), vv = y / cs - cy; for (let x = 0; x < S; x++) { const rk = RUST[cy * NC + Math.min(NC - 1, (x / cs) | 0)];
    const p = y * S + x, j = p * 4, X = (x * f) | 0, Y = (y * f) | 0, X2 = (x * f * 2) & 255, Y2 = (y * f * 2) & 255, a = n1[Y2 * N + X2], b = n2[Y2 * N + X2], g = n3[(((y * f * 4) | 0) & 255) * N + (((x * f * 4) | 0) & 255)], st = n2[(((y * f * 0.25) | 0) & 255) * N + (((x * f * 3) | 0) & 255)];
    const ru = clamp((a * 0.55 + b * 0.45 + 0.16 * (g - 0.5) - (0.8 - 0.34 * rk)) * 4.5, 0, 1) * Math.min(1, rk + 0.2), gr = (0.8 + 0.35 * g) * (1 - 0.38 * clamp((st - 0.45) * 2.2, 0, 1) * (0.35 + 0.65 * vv)), ch = g * b > 0.62 ? 0.5 : 0;   /* chipped to bare metal */
    for (let q = 0; q < 3; q++) { let v = D[j + q] * gr; v = lerp(v, [88, 52, 36][q] * (0.7 + 0.6 * g), ru); v = lerp(v, 165, ch); D[j + q] = clamp(v, 0, 255); }
    Rm[j] = 255; Rm[j + 1] = clamp(255 * (0.4 + 0.42 * ru + 0.16 * (g - 0.5) - 0.12 * ch), 40, 255); Rm[j + 2] = clamp(255 * (0.5 - 0.4 * ru + 0.25 * ch), 0, 255); Rm[j + 3] = 255; Hh[p] = HD[j] / 255 + 0.06 * g - 0.05 * ru * b; } }
  c.putImageData(I, 0, 0); const tex = (cv, srgb) => { const t = new THREE.CanvasTexture(cv); t.anisotropy = 4; if (srgb) t.colorSpace = THREE.SRGBColorSpace; return t; }, out = { map: tex(C, true) };
  const RC = mk(); RC.getContext('2d').putImageData(RM, 0, 0); out.rm = tex(RC);
  if (!LO) { const NM = h.createImageData(S, S), nd = NM.data; for (let y = 0; y < S; y++) for (let x = 0; x < S; x++) { const p = y * S + x, dx = (Hh[y * S + ((x + 1) % S)] - Hh[y * S + ((x + S - 1) % S)]) * 2.4, dy = (Hh[Math.min(S - 1, y + 1) * S + x] - Hh[Math.max(0, y - 1) * S + x]) * 2.4, l = 1 / Math.hypot(dx, dy, 1), j = p * 4; nd[j] = 127.5 - 127.5 * dx * l; nd[j + 1] = 127.5 + 127.5 * dy * l; nd[j + 2] = 127.5 + 127.5 * l; nd[j + 3] = 255; } h.putImageData(NM, 0, 0); out.nm = tex(HC); }
  return out;
}
let M = null;
/** the shared material of everything solid; the glow material is a template (each FERROX clones it: its opacity is the thrust) */
export const hullMats = () => { if (!M) { const T = paintAtlas(); M = { hull: new THREE.MeshStandardMaterial({ map: T.map, roughnessMap: T.rm, metalnessMap: T.rm, roughness: 1, metalness: 1, vertexColors: true, ...(T.nm ? { normalMap: T.nm, normalScale: new THREE.Vector2(0.9, 0.9) } : {}) }), glow: new THREE.MeshBasicMaterial({ vertexColors: true, transparent: true, opacity: 0, blending: THREE.AdditiveBlending, depthWrite: false, forceSinglePass: true, toneMapped: false, side: THREE.DoubleSide }) }; } return M; };

// ---------------------------------------------------------------------------------------------- bones: [name, parent, pivot (x, u, f)]
const PODX = 0.3, PODU = -0.36, BONES = [['root', -1, 0, 0, 0], ['chin', 0, 0, -0.35, 0.45], ['breast', 0, 0, -0.4, 0], ['aft', 2, 0, -0.45, -0.7], ['skeg', 2, 0, -0.55, -0.6], ['tail1', 0, 0, 0.42, -0.3], ['tail2', 5, 0, 0.36, -0.85], ['tail3', 6, 0, 0.26, -1.35]], BI = {};
for (const [s, n] of [[1, 'L'], [-1, 'R']]) BONES.push(['collar' + n, 0, s * 0.42, 0.1, 0.45], ['brow' + n, 0, s * 0.38, 0.6, 0.72], ['prow' + n, 0, s * 1.0, 0.04, 0.6], ['scap' + n, 0, s * 0.52, 0.48, 0.2], ['blade' + n, 0, s * 1.02, 0.12, -0.6], ['rud' + n, 0, s * 0.5, 0.22, -1.5], ['fluke' + n, 0, s * 0.42, 0.02, -1.75], ['pod' + n, 0, s * PODX, PODU, -1.2], ['rotor' + n, BONES.length + 7, s * PODX, PODU, -1.26]);
BONES.forEach((b, i) => { BI[b[0]] = i; });

// ---------------------------------------------------------------------------------------------- geometry
const sub = (a, b) => [a[0] - b[0], a[1] - b[1], a[2] - b[2]], dot = (a, b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2], add = (a, b, k) => [a[0] + b[0] * k, a[1] + b[1] * k, a[2] + b[2] * k], cross = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]], norm = (a) => { const l = Math.hypot(...a) || 1; return a.map((v) => v / l); }, mean = (P) => P.reduce((a, p) => add(a, p, 1 / P.length), [0, 0, 0]);
/** flat-shaded polygons in hull coordinates (x, u, f), each with a bone, an atlas cell (uv 0..1 inside it) and a tone (vertex colour) */
class Build {
  constructor() { this.p = []; this.n = []; this.uv = []; this.c = []; this.b = []; this.row = []; this.seed = 3; }
  tri(a, b, c, uv, row, tone, bone) { const ax = b[0] - a[0], ay = b[1] - a[1], az = b[2] - a[2], bx = c[0] - a[0], by = c[1] - a[1], bz = c[2] - a[2]; let x = ay * bz - az * by, y = az * bx - ax * bz, z = ax * by - ay * bx; const l = Math.hypot(x, y, z); if (l < 1e-9) return; x /= l; y /= l; z /= l;
    [a, b, c].forEach((q, i) => { this.p.push(q[0], q[2], -q[1]); this.n.push(x, z, -y); this.uv.push(uv[i][0], uv[i][1]); const t = Array.isArray(tone) ? tone[i] : tone; this.c.push(t, t, t); this.b.push(bone); this.row.push(row); }); }
  /** a quad; o: a point inside the body: the face is turned away from it */
  quad(a, b, c, d, o, row, bone, tone = 1, uv = null) { this.face([a, b, c, d], o, row, bone, tone, uv); }
  /** a convex polygon, its paint laid flat on it (u along the body), shifted by a different amount for each plate */
  face(P, o, row, bone, tone = 1, uv = null) {
    const c = mean(P); let n = [0, 0, 0]; P.forEach((p, i) => { n = add(n, cross(sub(p, c), sub(P[(i + 1) % P.length], c)), 1); }); n = norm(n); const T = Array.isArray(tone) ? tone : P.map(() => tone);
    if (!uv) { const e1 = norm(add([0, 0.12, 1], n, -dot([0, 0.12, 1], n))), e2 = cross(n, e1), q = P.map((p) => [dot(sub(p, c), e1), dot(sub(p, c), e2)]), r = Math.max(...q.map((v) => Math.max(Math.abs(v[0]), Math.abs(v[1])))), k = Math.min(0.95, 0.47 / r), f = Math.max(0, 0.48 - r * k); const h = Math.sin((this.seed += 1.7) * 91.7) * 1.7, g = Math.sin(this.seed * 47.3) * 1.7; const a = clamp(h, -1, 1) * f, b = clamp(g, -1, 1) * f; uv = q.map((v) => [0.5 + a + v[0] * k, 0.5 + b + v[1] * k]); }
    const fl = dot(n, sub(c, o)) < 0; for (let i = 1; i < P.length - 1; i++) { const t = fl ? [0, i + 1, i] : [0, i, i + 1]; this.tri(P[t[0]], P[t[1]], P[t[2]], t.map((j) => uv[j]), row, t.map((j) => T[j]), bone); }
  }
  /** one armour plate: P its outline (convex), standing h proud with a worn bevel all round, its sides reaching t back into the body (or to the outline D); o: a point inside the body */
  plate(bone, P, o, row, { t = 0.12, h = 0.022, b = 0.034, D = null, edge = C_.bare, under = true } = {}) {
    const c = mean(P); let n = [0, 0, 0]; P.forEach((p, i) => { n = add(n, cross(sub(p, c), sub(P[(i + 1) % P.length], c)), 1); }); n = norm(n); if (dot(n, sub(c, o)) < 0) n = n.map((v) => -v);
    const T = P.map((p) => { const d = sub(c, p); return add(add(p, norm(d), Math.min(b, Math.hypot(...d) * 0.4)), n, h); }), Q = D || P.map((p) => add(p, n, -t)), m = mean([c, mean(Q)]); this.face(T, m, row, bone, 1);
    const E = P.length; for (let i = 0; i < E; i++) { const j = (i + 1) % E; this.quad(P[i], P[j], T[j], T[i], m, edge, bone, 0.9); this.quad(Q[i], Q[j], P[j], P[i], m, C_.dark, bone, [0.45, 0.45, 0.85, 0.85]); } if (under) this.face(Q, m, C_.dark, bone, 0.55);
  }
  /** a block from 4 bottom corners and 4 top corners */
  block(B, T, row, bone, top = row, tone = 1) { const o = mean([...B, ...T]); for (let i = 0; i < 4; i++) { const j = (i + 1) % 4; this.quad(B[i], B[j], T[j], T[i], o, row, bone, [tone * 0.7, tone * 0.7, tone, tone]); } this.quad(T[0], T[1], T[2], T[3], o, top, bone, tone); }
  geo(form, c = null) {
    const g = this.base || (this.base = { p: new THREE.Float32BufferAttribute(this.p, 3), n: new THREE.Float32BufferAttribute(this.n, 3), c: new THREE.Float32BufferAttribute(this.c, 3), i: new THREE.Uint8BufferAttribute(this.b.flatMap((v) => [v, 0, 0, 0]), 4), w: new THREE.Float32BufferAttribute(this.b.flatMap(() => [1, 0, 0, 0]), 4) }), G = new THREE.BufferGeometry(), uv = new Float32Array(this.uv.length);
    for (let i = 0; i < this.row.length; i++) { let r = this.row[i]; r = r === C_.main || r === C_.two ? r + form : r === C_.acc ? r + ACC[form] : r; uv[2 * i] = (r % NC + clamp(this.uv[2 * i], 0.02, 0.98)) / NC; uv[2 * i + 1] = 1 - (((r / NC) | 0) + clamp(this.uv[2 * i + 1], 0.02, 0.98)) / NC; }
    G.setAttribute('position', g.p); G.setAttribute('normal', g.n); G.setAttribute('uv', new THREE.BufferAttribute(uv, 2)); G.setAttribute('color', c || g.c); G.setAttribute('skinIndex', g.i); G.setAttribute('skinWeight', g.w); return G; }
}
/** a fin: root chord a-b, tip chord c-d (d over a), t thick at the root, along the normal nn */
function fin(B, bone, a, b, c, d, nn, t, row) {
  const mid = (p, q, k) => p.map((x, i) => lerp(x, q[i], k)), off = (p, k) => p.map((x, i) => x + nn[i] * k), m0 = mid(a, b, 0.45), m1 = mid(d, c, 0.45), o = mid(m0, m1, 0.5);
  for (const s of [1, -1]) { B.quad(a, off(m0, s * t), off(m1, s * t * 0.4), d, o, row, bone, 1); B.quad(off(m0, s * t), b, c, off(m1, s * t * 0.4), o, C_.steel, bone, 1); B.tri(...((p) => { const e = [p[1][0] - p[0][0], p[1][1] - p[0][1], p[1][2] - p[0][2]], f = [p[2][0] - p[0][0], p[2][1] - p[0][1], p[2][2] - p[0][2]], up = [d[0] - a[0], d[1] - a[1], d[2] - a[2]], n = (e[1] * f[2] - e[2] * f[1]) * up[0] + (e[2] * f[0] - e[0] * f[2]) * up[1] + (e[0] * f[1] - e[1] * f[0]) * up[2]; return n > 0 ? p : [p[0], p[2], p[1]]; })([d, off(m1, s * t * 0.4), c]), [[0, 0.4], [0.1, 0.5], [0.2, 0.4]], C_.steel, 1, bone); }
}
/** a ring of n sides about the f axis: from (r0, f0) to (r1, f1); inward faces when inn */
function tube(B, bone, cx, cu, r0, f0, r1, f1, n, row, inn = false, tone = 1) { for (let i = 0; i < n; i++) { const a = i / n * 6.28319, b = (i + 1) / n * 6.28319, P = (r, q, f) => [cx + r * Math.cos(q), cu + r * Math.sin(q), f], m = (a + b) / 2, o = inn ? [cx + 9 * Math.cos(m), cu + 9 * Math.sin(m), (f0 + f1) / 2] : r0 === r1 || f0 !== f1 ? [cx, cu, (f0 + f1) / 2 + (r1 - r0) * 0.0001] : [cx, cu, f0 - 1]; B.quad(P(r0, a, f0), P(r0, b, f0), P(r1, b, f1), P(r1, a, f1), o, row, bone, tone, [[i / n * 2, 0.2], [(i + 1) / n * 2, 0.2], [(i + 1) / n * 2, 0.8], [i / n * 2, 0.8]]); } }

let G = null;
function build() {
  const B = new Build(), L = new Build(), K = C_;
  for (const [s, n] of [[1, 'L'], [-1, 'R']]) {
    const id = (b) => BI[b + n] ?? BI[b], m = (P) => P.map(([x, u, f]) => [s * x, u, f]), q = ([x, u, f]) => [s * x, u, f], P = (bone, pts, o, row, opt = {}) => B.plate(id(bone), m(pts), q(o), row, opt.D ? { ...opt, D: m(opt.D) } : opt), glow = (bone, a, b, c, d, o, t = 1) => L.quad(q(a), q(b), q(c), q(d), q(o), 0, id(bone), t);
    // the keel: a gorget under the jaw (short of it: the jaw drops open), breastplates, a tail piece between the shins
    P('chin', [[0.02, -0.34, 0.86], [0.2, -0.22, 0.84], [0.34, -0.2, 0.6], [0.32, -0.36, 0.44], [0.02, -0.53, 0.44]], [0, 0.4, 0.6], K.steel);
    P('breast', [[0.02, -0.54, 0.4], [0.33, -0.4, 0.42], [0.54, -0.36, 0.24], [0.5, -0.4, -0.08], [0.36, -0.44, -0.2], [0.02, -0.57, -0.16]], [0, 0.4, 0.1], K.main);
    P('breast', [[0.02, -0.56, -0.21], [0.35, -0.44, -0.25], [0.42, -0.37, -0.42], [0.3, -0.33, -0.76], [0.02, -0.46, -0.72]], [0, 0.4, -0.5], K.dark);
    P('aft', [[0.02, -0.45, -0.7], [0.24, -0.33, -0.78], [0.12, -0.23, -1.15], [0.02, -0.27, -1.3]], [0, 0.4, -1], K.two);
    // the collar: from the side of the head out to the shoulder, a wedge with its edge ahead; brows before the exhaust stacks
    P('collar', [[0.37, 0.2, 1.02], [0.58, 0.1, 0.98], [0.76, 0.06, 0.76], [0.62, 0.24, 0.34], [0.34, 0.34, 0.46]].slice(), [0.5, -1, 0.6], K.two, { D: [[0.37, 0.0, 0.98], [0.58, 0.02, 0.96], [0.76, -0.12, 0.74], [0.62, -0.26, 0.34], [0.34, -0.26, 0.46]] });
    P('brow', [[0.25, 0.46, 0.94], [0.45, 0.42, 0.96], [0.54, 0.62, 0.72], [0.23, 0.67, 0.72]], [0.38, 0, 0.6], K.acc, { t: 0.1 });
    // a prow on each shoulder: an upper and a lower plate meeting in a raked edge
    P('prow', [[0.74, 0.06, 0.99], [1.1, 0.03, 0.93], [1.22, 0.16, 0.7], [1.12, 0.31, 0.7], [0.82, 0.33, 0.78], [0.7, 0.22, 0.82]], [1, -0.2, 0.3], K.acc, { t: 0.16 });
    P('prow', [[0.74, 0.01, 0.98], [0.7, -0.14, 0.78], [0.84, -0.27, 0.68], [1.1, -0.26, 0.61], [1.2, -0.1, 0.62], [1.1, -0.02, 0.92]], [1, 0.3, 0.3], K.main, { t: 0.16 });
    // over the shoulder joint
    P('scap', [[0.5, 0.48, 0.54], [0.68, 0.44, 0.56], [0.76, 0.45, 0.22], [0.64, 0.47, 0.0], [0.5, 0.52, 0.08]], [0.6, -1, 0.2], K.two);
    // the spine and tail: three pairs of plates, each reaching over the next, down between the legs
    P('tail1', [[0.012, 0.52, -0.24], [0.22, 0.46, -0.2], [0.42, 0.3, -0.44], [0.35, 0.24, -0.84], [0.012, 0.36, -0.98]], [0, -0.6, -0.5], K.main, { t: 0.1 });
    P('tail2', [[0.012, 0.35, -0.84], [0.28, 0.25, -0.76], [0.36, 0.18, -1.06], [0.25, 0.17, -1.4], [0.012, 0.29, -1.5]], [0, -0.6, -1.1], K.acc, { t: 0.12 });
    P('tail3', [[0.012, 0.28, -1.36], [0.23, 0.18, -1.3], [0.27, 0.1, -1.6], [0.13, 0.05, -1.98], [0.012, 0.12, -2.12]], [0, -0.6, -1.7], K.two, { t: 0.1 });
    // flukes behind the feet, a blade on each forearm, a rudder on each calf
    P('fluke', [[0.12, 0.05, -1.72], [0.6, 0.04, -1.68], [0.84, 0, -2.02], [0.78, -0.02, -2.32], [0.42, 0, -2.12], [0.16, 0.02, -2.16]], [0.5, -1, -2], K.steel, { t: 0.05 });
    fin(B, BI['blade' + n], q([1.02, 0.1, -1.02]), q([1.14, 0.12, -0.32]), q([1.52, 0.02, -0.98]), q([1.54, 0.01, -1.3]), [0, 1, 0], 0.05, K.main);
    fin(B, BI['rud' + n], q([0.52, 0.14, -1.9]), q([0.5, 0.2, -1.32]), q([0.76, 0.42, -1.86]), q([0.8, 0.42, -2.1]), [s, -0.9, 0], 0.06, K.two);
    // the thruster pod: duct, lip, hub, stator, strut up to the shin; the rotor
    { const pd = BI['pod' + n], rt = BI['rotor' + n], cx = s * PODX, cu = PODU, o = 0.1, N = LO ? 8 : 14; const T = (r0, f0, r1, f1, row, inn, tone, k = N) => tube(B, pd, cx, cu, r0, f0 + o, r1, f1 + o, k, row, inn, tone); T(0.17, -1.56, 0.205, -1.3, K.main); T(0.205, -1.3, 0.19, -1.02, K.dark); T(0.19, -1.02, 0.155, -0.99, K.bare); T(0.15, -1.56, 0.155, -0.99, K.dark, true, 0.5); T(0.15, -1.56, 0.17, -1.56, K.bare); T(0.03, -1.52, 0.055, -1.1, K.bare, false, 1, 6);
      { const X = (x) => cx + x; B.block([[X(-0.06), -0.08, -1.3], [X(0.06), -0.08, -1.3], [X(0.06), -0.08, -0.85], [X(-0.06), -0.08, -0.85]], [[X(-0.05), cu + 0.18, -1.36], [X(0.05), cu + 0.18, -1.36], [X(0.05), cu + 0.18, -1.0], [X(-0.05), cu + 0.18, -1.0]], K.steel, pd); }
      const nb = LO ? 3 : 5; for (let i = 0; i < nb; i++) { const a = i / nb * 6.28319, R = (r, g, f) => [cx + r * Math.cos(a + g), cu + r * Math.sin(a + g), f + o], Q = [R(0.04, -0.3, -1.4), R(0.145, -0.22, -1.41), R(0.145, 0.26, -1.31), R(0.04, 0.4, -1.32)]; B.quad(...Q, [cx, cu, 0], K.bare, rt, 1.1); B.quad(...Q, [cx, cu, -3], K.bare, rt, 0.8); }
      for (let i = 0; i < N; i++) { const a = i / N * 6.28319, b = (i + 1) / N * 6.28319; L.tri([cx, cu, -1.5 + o], [cx + 0.148 * Math.cos(a), cu + 0.148 * Math.sin(a), -1.545 + o], [cx + 0.148 * Math.cos(b), cu + 0.148 * Math.sin(b), -1.545 + o], [[0, 0], [0, 0], [0, 0]], 0, 1, pd); } }
    // light: a slot in the edge of each shoulder prow, a short bar on the breastplate, one on the last tail plate
    glow('prow', [0.78, 0.048, 0.993], [1.06, 0.026, 0.947], [1.06, 0.0, 0.947], [0.78, 0.022, 0.993], [1, 0.05, 0]); glow('breast', [0.45, -0.405, 0.24], [0.44, -0.45, -0.04], [0.41, -0.462, -0.04], [0.42, -0.417, 0.24], [0, 0.3, 0.1]); glow('tail3', [0.05, 0.225, -1.66], [0.16, 0.175, -1.62], [0.14, 0.15, -1.78], [0.05, 0.195, -1.84], [0, -1, -1.7]);
  }
  fin(B, BI.skeg, [0, -0.4, -0.95], [0, -0.5, -0.45], [0, -0.66, -0.86], [0, -0.64, -1.04], [1, 0, 0], 0.05, C_.two);
  return { B, L, solid: [], glow: L.geo(0, new THREE.Float32BufferAttribute(L.c.flatMap((t, i) => (i % 3 ? [] : [0.43 * t, 0.9 * t, t])), 3)) };
}
export const hullGeo = (form) => { G = G || build(); return { solid: G.solid[form] || (G.solid[form] = G.B.geo(form)), glow: G.glow }; };
export const hullTris = () => { G = G || build(); return [G.B.row.length / 3, G.L.row.length / 3]; };

const YA = new THREE.Vector3(0, 1, 0);
/** one FERROX's hull: two skinned meshes on one rigid skeleton, in the group `grp` (placed on the chest bone by the caller) */
export class Hull {
  constructor(glowMat) {
    const bones = this.bones = BONES.map(([n]) => { const b = new THREE.Bone(); b.name = 'hx_' + n; return b; }), inv = BONES.map(([, , x, u, f]) => new THREE.Matrix4().makeTranslation(-x, -f, u));
    BONES.forEach(([, p, x, u, f], i) => { const q = p >= 0 ? BONES[p] : [0, 0, 0, 0, 0], b = bones[i]; b.userData.p = [x - q[2], f - q[4], -(u - q[3])]; b.position.set(...b.userData.p); if (p >= 0) bones[p].add(b); });
    this.grp = new THREE.Group(); this.grp.name = 'ferroxHull'; this.grp.add(bones[0]); this.skel = new THREE.Skeleton(bones, inv); this.form = -1; const g = hullGeo(3);
    this.solid = new THREE.SkinnedMesh(g.solid, hullMats().hull); this.glow = new THREE.SkinnedMesh(g.glow, glowMat); for (const m of [this.solid, this.glow]) { m.bind(this.skel, new THREE.Matrix4()); m.frustumCulled = false; m.castShadow = m.receiveShadow = false; this.grp.add(m); } this.glow.renderOrder = 1; this.setForm(3, 1);
  }
  /** the growth form's paint, and its width w (1 = the widest) */
  setForm(form, w) { if (form !== this.form) { this.form = form; this.solid.geometry = hullGeo(form).solid; } this.w = w; }
  dispose() { this.skel.dispose(); }
  bone(n) { return this.bones[BI[n]]; }
  /** k: the plates 0 folded .. 1 out; j: the thruster pods the same; spin: rotor angle; t: trim (-1..1 roll into a turn), p: climb: the fins work */
  pose(k, j, spin, t = 0, p = 0) {
    const at = (n, x = 0, u = 0, f = 0, sc = 1, sx = 1) => { const b = this.bone(n), q = b.userData.p; b.position.set(q[0] + x, q[1] + f, q[2] - u); b.scale.setScalar(Math.max(1e-3, sc)); b.scale.x *= sx; return b; }, on = (a) => ease(k, a, a + 0.1); let b, e;
    this.bone('root').scale.set(this.w, 1, 0.45 + 0.55 * this.w);   /* the smaller forms are slimmer in depth as well */
    e = ease(k, 0, 0.34); at('breast', 0, 0.3 * (1 - e), 0, on(0), lerp(0.7, 1, e)); e = snap(k, 0.3, 0.58); at('chin', 0, 0.12 * (1 - e), -0.42 * (1 - e), on(0.28)); at('aft', 0, 0.1 * (1 - e), 0.5 * (1 - e), on(0.28)); e = snap(k, 0.6, 0.9); at('skeg', 0, 0.25 * (1 - e), 0, on(0.58)).rotation.set(0, 0, 0.1 * t);   /* the breastplates drop out of the belly, the gorget and the tail piece run out of them */
    [[0.05, 0.34], [0.3, 0.58], [0.5, 0.78]].forEach(([a, c], i) => { const q = snap(k, a, c); b = at('tail' + (i + 1), 0, -0.1 * (1 - q), 0.5 * (1 - q), on(a)); b.rotation.set(0.12 * p * (i ? 1 : 0), 0, 0.1 * t * (i ? 1 : 0)); });   /* plate by plate down the spine */
    for (const [s, n] of [[1, 'L'], [-1, 'R']]) {
      e = snap(k, 0.36, 0.68); at('collar' + n, -s * 0.12 * (1 - e), 0, -0.45 * (1 - e), on(0.34)); at('brow' + n, 0, -0.06 * (1 - e), -0.22 * (1 - e), on(0.34)); e = snap(k, 0.44, 0.78); at('prow' + n, 0, 0, -0.4 * (1 - e), on(0.42)); e = ease(k, 0.1, 0.42); at('scap' + n, 0, 0, 0, on(0.1)).rotation.set(0, s * 1.5 * (1 - e), 0);
      const v = snap(k, 0.66, 1), c = on(0.64); at('blade' + n, 0, 0, 0, c).rotation.set(-0.3 * p + 0.3 * t * s, 0, s * 1.2 * (1 - v)); at('rud' + n, 0, 0, 0, c).rotation.set(1.3 * (1 - v), 0, 0.14 * t); at('fluke' + n, 0, 0, 0.5 * (1 - v), c).rotation.set(-0.3 * p, 0, 0);
      const q = clamp(j, 0.02, 1); at('pod' + n, 0, 0.3 * (1 - j), 0.5 * (1 - j), q, 1 / this.w); this.bone('rotor' + n).quaternion.setFromAxisAngle(YA, spin * s);
    }
  }
}
/** Game.warmup: one hull (both programs, the atlas, the geometry), kept, never disposed */
let _warm = null;
export function warmHull() { if (!_warm) { const m = hullMats().glow.clone(); m.opacity = 0.01; const h = new Hull(m); h.pose(1, 1, 0); _warm = h.grp; _warm.scale.setScalar(0.01); } return _warm; }
