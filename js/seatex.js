// PICTURES FOR THE LIFE UNDER WATER (round 33, deep lane): one atlas for every skin, fin, eye, fan and leaf of the sea (js/sealife_models.js), and one tile of noise for its rocks, corals
// and sand (js/sealife.js). Both are painted here by code, once per page, behind the loading screen: no files.
//  * bake(key, w, h, f): paints a rectangle: f(s, t, out) with s, t 0..1 -> out = [r, g, b, a] (0..255, sRGB). What a means depends on the kind of surface (aSk in the shader of js/sealife.js):
//    skin: how much it shines; fin and leaf: how solid it is (0: a hole); eye: 0 outside the eye. Returns { u0, v0, du, dv }: where it lies. The same key is painted once.
//  * the corner (0, 0) is white: a vertex without uv keeps its own colour.
// Low levels and phones: half the size each way.
import * as THREE from 'three';
import { LO } from './model_fx.js';

const S = LO ? 0.5 : 1, W = 2048 * S, HT = 1024 * S, G = 2;
let D = null, X = 0, Y = 0, ROW = 0, TEX = null; const REG = new Map();
function start() { D = new Uint8Array(W * HT * 4); const n = 16; for (let j = 0; j < n; j++) for (let i = 0; i < n; i++) D.set([255, 255, 255, 255], (j * W + i) * 4); X = n + G; Y = 0; ROW = n; }
export function bake(key, w, h, f) {
  const had = REG.get(key); if (had) return had; if (!D) start(); w = Math.max(8, Math.round(w * S)); h = Math.max(8, Math.round(h * S));
  if (X + w + G > W) { X = G; Y += ROW + 2 * G; ROW = 0; } if (Y + h + G > HT) { console.warn('seatex: full', key); const r = { u0: 0, v0: 0, du: 0, dv: 0 }; REG.set(key, r); return r; }
  const o = [0, 0, 0, 0], y0 = Y + G; for (let j = -G; j < h + G; j++) { const yy = y0 + j; if (yy < 0 || yy >= HT) continue; const t = Math.min(1, Math.max(0, j / (h - 1))); for (let i = -G; i < w + G; i++) { const xx = X + i; if (xx < 0 || xx >= W) continue; const k = (yy * W + xx) * 4; if (i < 0 || i >= w || j < 0 || j >= h) { if (D[k + 3]) continue; } f(Math.min(1, Math.max(0, i / (w - 1))), t, o); D[k] = o[0] < 0 ? 0 : o[0] > 255 ? 255 : o[0]; D[k + 1] = o[1] < 0 ? 0 : o[1] > 255 ? 255 : o[1]; D[k + 2] = o[2] < 0 ? 0 : o[2] > 255 ? 255 : o[2]; D[k + 3] = o[3] < 0 ? 0 : o[3] > 255 ? 255 : o[3]; } }
  const r = { u0: (X + 0.5) / W, v0: (y0 + 0.5) / HT, du: (w - 1) / W, dv: (h - 1) / HT }; X += w + 2 * G; ROW = Math.max(ROW, h); REG.set(key, r); if (TEX) TEX.needsUpdate = true; return r;
}
/** the atlas as a texture (made when the first material asks; later paintings go in too) */
export function atlas() {
  if (TEX) return TEX; if (!D) start(); TEX = new THREE.DataTexture(D, W, HT, THREE.RGBAFormat); TEX.colorSpace = THREE.SRGBColorSpace; TEX.magFilter = THREE.LinearFilter; TEX.minFilter = THREE.LinearMipmapLinearFilter; TEX.generateMipmaps = true; TEX.anisotropy = LO ? 1 : 4; TEX.needsUpdate = true; TEX.name = 'sea_atlas'; return TEX;
}
export const atlasUse = () => ({ rows: Y + ROW, of: HT, n: REG.size, data: D, W, H: HT });

// ------------------------------------------------------------------------------------------------ noise
const hsh = (x, y, s) => { let h = Math.imul(x | 0, 374761393) ^ Math.imul(y | 0, 668265263) ^ Math.imul(s | 0, 1274126177); h = Math.imul(h ^ (h >>> 13), 1103515245); h ^= h >>> 16; return (h >>> 0) / 4294967296; };
export const rnd = hsh;
/** smooth noise 0..1; p: it repeats after p cells (0: never) */
export function vn(x, y, s = 1, p = 0) { let i = Math.floor(x), j = Math.floor(y); const f = x - i, g = y - j, u = f * f * (3 - 2 * f), v = g * g * (3 - 2 * g); let i1 = i + 1, j1 = j + 1; if (p) { i = ((i % p) + p) % p; j = ((j % p) + p) % p; i1 = (i + 1) % p; j1 = (j + 1) % p; } const a = hsh(i, j, s), b = hsh(i1, j, s), c = hsh(i, j1, s), d = hsh(i1, j1, s); return a + (b - a) * u + (c - a) * v + (a - b - c + d) * u * v; }
export const fb = (x, y, s = 1, o = 3, p = 0) => { let a = 0.5, v = 0, n = 0; for (let k = 0; k < o; k++) { v += a * vn(x, y, s + k * 17, p); n += a; a *= 0.5; x *= 2; y *= 2; p *= 2; } return v / n; };
/** cells: [distance to the nearest point, to the second nearest], in cells; repeats after p */
const _w = [0, 0]; function cell(x, y, s, p) { const i = Math.floor(x), j = Math.floor(y); let a = 9, b = 9; for (let q = -1; q <= 1; q++) for (let r = -1; r <= 1; r++) { const ii = (((i + r) % p) + p) % p, jj = (((j + q) % p) + p) % p, dx = i + r + hsh(ii, jj, s) - x, dy = j + q + hsh(ii, jj, s + 5) - y, d = dx * dx + dy * dy; if (d < a) { b = a; a = d; } else if (d < b) b = d; } _w[0] = Math.sqrt(a); _w[1] = Math.sqrt(b); return _w; }

let NT = null;
/** one tile of noise for rock, coral and sand: r fine grain, g broad patches, b the walls between cells (polyps, cracks), a the net of light under waves */
export function noiseTile() {
  if (NT) return NT; const n = LO ? 128 : 256, d = new Uint8Array(n * n * 4), sm = (a, b, x) => { const t = Math.min(1, Math.max(0, (x - a) / (b - a))); return t * t * (3 - 2 * t); };
  for (let j = 0; j < n; j++) for (let i = 0; i < n; i++) {
    const x = i / n, y = j / n, k = (j * n + i) * 4, wx = fb(x * 4, y * 4, 71, 2, 4) - 0.5, wy = fb(x * 4, y * 4, 91, 2, 4) - 0.5;
    d[k] = 255 * sm(0.18, 0.82, fb(x * 32, y * 32, 3, 3, 32)); d[k + 1] = 255 * sm(0.2, 0.8, fb(x * 4, y * 4, 11, 5, 4));
    let c = cell(x * 24 + wx * 1.2, y * 24 + wy * 1.2, 21, 24); d[k + 2] = 255 * sm(0.02, 0.42, c[1] - c[0]);
    c = cell(x * 7 + wx * 1.6, y * 7 + wy * 1.6, 41, 7); d[k + 3] = 255 * Math.pow(1 - sm(0.0, 0.34, c[1] - c[0]), 2.2);
  }
  NT = new THREE.DataTexture(d, n, n, THREE.RGBAFormat); NT.wrapS = NT.wrapT = THREE.RepeatWrapping; NT.magFilter = THREE.LinearFilter; NT.minFilter = THREE.LinearMipmapLinearFilter; NT.generateMipmaps = true; NT.anisotropy = LO ? 1 : 4; NT.needsUpdate = true; NT.name = 'sea_noise'; return NT;
}

// ------------------------------------------------------------------------------------------------ painting helpers (sRGB bytes)
export const C3 = (h) => [(h >> 16) & 255, (h >> 8) & 255, h & 255];
export const mx = (a, b, t) => { t = t < 0 ? 0 : t > 1 ? 1 : t; return [a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t, a[2] + (b[2] - a[2]) * t]; };
export const ss = (a, b, x) => { let t = (x - a) / (b - a); t = t < 0 ? 0 : t > 1 ? 1 : t; return t * t * (3 - 2 * t); };
const GA = 0.0;
/** a membrane with n rays from root (t 0) to edge (t 1). o: spines (stiff, the web cut in between them), ray (how dark the rays are), web (how solid the web is), tip: a colour of the edge, dots */
export const finTex = (key, n, o = {}) => bake('fin_' + key, o.w || 128, o.h || 64, (s, t, out) => {
  const q = s * n, f = q - Math.floor(q), i = Math.floor(q), mid = Math.abs(f - 0.5) * 2; /* 1 on a ray, 0 between two */ const split = t > 0.55 && !o.spines ? Math.abs(((q * 2) % 1) - 0.5) * 2 : 0; const r = Math.max(ss(o.spines ? 0.72 : 0.6, 0.98, mid), 0.6 * ss(0.6, 0.98, split) * ss(0.55, 0.7, t));
  const edge = o.spines ? 1 - 0.26 * Math.pow(1 - mid, 1.3) : 1 - 0.07 * (1 - mid) - 0.09 * hsh(i, 3, 5) * ss(0.2, 0.8, 1 - mid), web = (o.web ?? 0.42) * (1 - 0.35 * t) + 0.35 * ss(0.22, 0, t);
  const L = 255 * (0.96 - (o.ray ?? 0.42) * r * (1 - 0.35 * t) + 0.12 * (fb(s * 9, t * 5, 7, 2) - 0.5) - 0.16 * ss(0.12, 0, t)), d = o.dots && hsh(Math.floor(s * 14), Math.floor(t * 8), 9) > 0.6 ? 0.72 : 1; out[0] = out[1] = out[2] = L * d; out[3] = t > edge ? GA : 255 * Math.min(1, web + (o.spines ? 0.75 : 0.5) * r);
});
/** an eye seen from the side: iris colour, pupil; slit: a cat's pupil lying (rays, octopus) */
export const eyeTex = (key, iris, pupil = 0x050508, o = {}) => bake('eye_' + key, 40, 40, (s, t, out) => {
  const x = s * 2 - 1, y = t * 2 - 1, r = Math.hypot(x, y), I = C3(iris), P = C3(pupil), pr = o.pr ?? 0.5, rp = o.slit ? Math.hypot(x * 0.55, y * 1.7) : r; let c = mx(I, [255, 255, 255], 0.35 * ss(0.3, -0.6, y) + 0.12 * vn(Math.atan2(y, x) * 5, r * 4, 3)); c = mx(c, [20, 18, 16], ss(0.74, 0.92, r) * 0.85); c = mx(P, c, ss(pr - 0.05, pr + 0.05, rp)); if (Math.hypot(x + 0.22, y + 0.3) < 0.13) c = [255, 255, 255]; out[0] = c[0]; out[1] = c[1]; out[2] = c[2]; out[3] = r > 0.97 ? 0 : 255;
});
