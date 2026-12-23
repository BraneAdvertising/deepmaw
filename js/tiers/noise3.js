// Two small tileable 3D textures shared by everything the later stages draw per pixel (planets, rocks, nebulae, the sky of space, cloud decks). One fetch replaces the eight hashes
// of a value noise, which is what makes per-pixel surfaces affordable. Made once per page in a few milliseconds, never downloaded.
//   n3    32^3 RGBA   four independent white-noise lattices (read with smoothed coordinates: value noise)
//   cr3   64^3 R      a field of overlapping bowls with raised rims: cut by a sphere it is a cratered surface
import * as THREE from 'three';

const mk = (d, N, fmt) => { const t = new THREE.Data3DTexture(d, N, N, N); t.format = fmt; t.type = THREE.UnsignedByteType; t.minFilter = t.magFilter = THREE.LinearFilter; t.wrapS = t.wrapT = t.wrapR = THREE.RepeatWrapping; t.unpackAlignment = 1; t.needsUpdate = true; t.userData.shared = true; return t; };
let N3 = null, C3 = null, ND = null;
export function noise3() {
  if (N3) return N3; const n = 32 * 32 * 32 * 4, d = new Uint8Array(n); let s = 0x2545f491; for (let i = 0; i < n; i++) { s ^= s << 13; s ^= s >>> 17; s ^= s << 5; d[i] = s & 255; } ND = d; return (N3 = mk(d, 32, THREE.RGBAFormat));
}
export function crater3() {
  if (C3) return C3; const N = 64, f = new Float32Array(N * N * N); let s = 88172645; const rnd = () => { s ^= s << 13; s ^= s >>> 17; s ^= s << 5; return (s >>> 0) / 4294967296; };
  for (let c = 0; c < 210; c++) {
    const r = 2.6 + 8.5 * Math.pow(rnd(), 3.2), x = rnd() * N, y = rnd() * N, z = rnd() * N, e = r * 1.55, a = 0.35 + 0.65 * rnd();
    for (let k = Math.ceil(z - e); k <= z + e; k++) for (let j = Math.ceil(y - e); j <= y + e; j++) for (let i = Math.ceil(x - e); i <= x + e; i++) {
      const q = Math.hypot(i - x, j - y, k - z) / r; if (q > 1.55) continue; const bowl = q < 1 ? q * q - 1 : 0, rim = Math.exp(-((q - 1.05) ** 2) / 0.022) * 0.42, o = ((k & 63) * N + (j & 63)) * N + (i & 63), h = (bowl * 0.8 + rim) * a * Math.min(1, r / 7 + 0.25);
      f[o] = bowl < 0 ? Math.min(f[o] * 0.35 + h, h + 0.12) : f[o] + h;
    }
  }
  const d = new Uint8Array(N * N * N); for (let i = 0; i < d.length; i++) d[i] = Math.max(0, Math.min(255, Math.round(170 + f[i] * 170))); return (C3 = mk(d, N, THREE.RedFormat));
}
/** GLSL: vec4 n4(p) four value noises at once; float fb(p) four octaves; float cr(p) the crater field (0 = level ground) */
export const N3_GLSL = `
precision highp sampler3D; uniform sampler3D uN3;
vec4 n4(vec3 p){ vec3 i=floor(p), f=p-i; f=f*f*(3.-2.*f); return texture(uN3,(i+f+.5)*.03125); }
float fb(vec3 p){ return .5*n4(p).r + .26*n4(p*2.03+vec3(1.7,9.2,3.1)).g + .14*n4(p*4.09+vec3(8.3,2.8,5.4)).b + .08*n4(p*8.2+vec3(3.3,1.1,7.7)).a; }
float fb2(vec3 p){ return .66*n4(p).g + .34*n4(p*2.31+vec3(4.1,7.2,1.3)).r; }
`;
export const CR3_GLSL = `uniform sampler3D uC3;\nfloat cr(vec3 p){ return texture(uC3,p).r*1.5-1.; }\n`;

/** the same noise on the CPU (for what is baked once): channel c of n4(p) */
export function n4c(x, y, z, c) {
  if (!ND) noise3(); const X = Math.floor(x), Y = Math.floor(y), Z = Math.floor(z); let u = x - X, v = y - Y, w = z - Z; u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v); w = w * w * (3 - 2 * w);
  const x0 = X & 31, x1 = (X + 1) & 31, y0 = (Y & 31) << 5, y1 = ((Y + 1) & 31) << 5, z0 = (Z & 31) << 10, z1 = ((Z + 1) & 31) << 10, D = ND, g = (i) => D[(i << 2) + c];
  const a = g(z0 + y0 + x0), b = g(z0 + y0 + x1), d = g(z0 + y1 + x0), e = g(z0 + y1 + x1), f = g(z1 + y0 + x0), h = g(z1 + y0 + x1), k = g(z1 + y1 + x0), l = g(z1 + y1 + x1);
  const p = a + (b - a) * u, q = d + (e - d) * u, r = f + (h - f) * u, t = k + (l - k) * u, m = p + (q - p) * v, n = r + (t - r) * v; return (m + (n - m) * w) / 255;
}
export const fbc = (x, y, z) => 0.5 * n4c(x, y, z, 0) + 0.26 * n4c(x * 2.03 + 1.7, y * 2.03 + 9.2, z * 2.03 + 3.1, 1) + 0.14 * n4c(x * 4.09 + 8.3, y * 4.09 + 2.8, z * 4.09 + 5.4, 2) + 0.08 * n4c(x * 8.2 + 3.3, y * 8.2 + 1.1, z * 8.2 + 7.7, 3);
