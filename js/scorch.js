/* ---- SCORCH ---- soot and glowing edges where a ray, a blast or a fire has eaten into a house. The heat of a house is kept per room (Destruction.charRec: 0..255); this file turns it into
   colours of the rebuilt section meshes: soot is worked out at every corner from the eight rooms round it, so it thins out over the wall in soft tongues (before, whole 3 m panels turned dark), and
   the broken edges of rooms that have just been burnt away glow and cool down over a few seconds (colours above 3 are drawn as light by hotFx).
   No light, no program of its own: hotFx is part of the city's wall material from the start. Nothing runs while nothing glows. */
import * as THREE from 'three';
import { CELL, FH, SEC, unpack } from './building.js';
import { hash3 } from './util.js';
import { LO } from './model_fx.js';

export const SCORCH = { hot: 0 };
const TAU_H = 1.7, LIFE = 6;   /* s: cooling time, and when a section stops being followed */
const V = new Float32Array(8);
/* rooms that surround the corner (x, y, z), in rooms from the corner of the house: a smooth blend of A (rooms outside the house count as the nearest room inside) */
function field(b, A, x, y, z) {
  x -= 0.5; y -= 0.5; z -= 0.5; let i = Math.floor(x), j = Math.floor(y), k = Math.floor(z); const fx = x - i, fy = y - j, fz = z - k, nx = b.nx, ny = b.ny, nz = b.nz, c = (v, n) => (v < 0 ? 0 : v >= n ? n - 1 : v);
  const i0 = c(i, nx), i1 = c(i + 1, nx), j0 = c(j, ny) * nz, j1 = c(j + 1, ny) * nz, k0 = c(k, nz), k1 = c(k + 1, nz), a = (j0 + k0) * nx, d = (j0 + k1) * nx, e = (j1 + k0) * nx, f = (j1 + k1) * nx;
  V[0] = A[a + i0]; V[1] = A[a + i1]; V[2] = A[d + i0]; V[3] = A[d + i1]; V[4] = A[e + i0]; V[5] = A[e + i1]; V[6] = A[f + i0]; V[7] = A[f + i1];
  const p = V[0] + (V[1] - V[0]) * fx, q = V[2] + (V[3] - V[2]) * fx, r = V[4] + (V[5] - V[4]) * fx, s = V[6] + (V[7] - V[6]) * fx, u = p + (q - p) * fz, w = r + (s - r) * fz; return u + (w - u) * fy;
}
const H = [];   /* glowing sections: { geo, t, n, I: vertices, K: how hot, B: their colours when cold } */
/** colours of section s of house b (freshly built mesh geo). r: { a: soot per room, h: moment (s) at which a room was burnt away, or 0 }, now: game time */
export function scorch(b, r, s, geo, now) {
  const pa = geo.attributes.position; let ca = geo.attributes.color; if (!pa || !ca || ca.itemSize < 3) return; if (ca.isInterleavedBufferAttribute) { ca = new THREE.BufferAttribute(unpack(ca), 3); geo.dispose(); geo.setAttribute('color', ca); }   /* packed colours (building.js packC) are 4 numbers a corner and end at 1: soot needs plain ones, heat goes to 8 */ const p = pa.array, c = ca.array, A = r.a, nx = b.nx, nz = b.nz, n = pa.count; let ch = false, hot = null, T = 0;
  if (r.h && !LO) { const L = nx * nz, y0 = Math.max(0, s * SEC - 1) * L, y1 = Math.min(b.ny, (s + 1) * SEC + 1) * L; let any = false; const W = _w.length < A.length ? (_w = new Float32Array(A.length)) : _w; for (let k = y0; k < y1; k++) { const t = r.h[k]; const v = t > 0 && !b.cells[k] && now - t < LIFE - 1 ? 1 : 0; W[k] = v; if (v) { any = true; if (t > T) T = t; } } if (any) hot = W; }
  const hi = []; for (let i = 0; i < n; i++) {
    const o = i * 3, x = (p[o] - b.x0) / CELL, y = (p[o + 1] - b.baseY) / FH, z = (p[o + 2] - b.z0) / CELL, v = field(b, A, x, y, z); if (v < 3 && !hot) continue;
    const h = hash3(Math.round(p[o] * 2.3) + 91, Math.round(p[o + 1] * 2.3), Math.round(p[o + 2] * 2.3) + 17); let u = v / 255 * 1.55 - 0.1 + (h - 0.5) * 0.3 * Math.min(1, v / 60); u = u < 0 ? 0 : u > 1 ? 1 : u; if (u > 0) { const f = 1 - 0.86 * u * u * (3 - 2 * u); c[o] *= f; c[o + 1] *= f * (1 - 0.05 * u); c[o + 2] *= f * (1 - 0.1 * u); ch = true; }
    if (hot && hi.length < 9000) { let g = field(b, hot, x, y, z); g = (g - 0.36 - 0.24 * h) * 4; if (g > 0.05) hi.push(i, g > 1 ? 1 : g); }
  }
  if (hi.length) { const m = hi.length / 2, q = { geo, r, s, t: T, n: m, d: 0, I: new Uint32Array(m), K: new Float32Array(m), B: new Float32Array(m * 3) }; for (let i = 0; i < m; i++) { const k = hi[i * 2]; q.I[i] = k; q.K[i] = hi[i * 2 + 1]; q.B[i * 3] = c[k * 3]; q.B[i * 3 + 1] = c[k * 3 + 1]; q.B[i * 3 + 2] = c[k * 3 + 2]; } for (let i = H.length - 1; i >= 0; i--) if (H[i].r === r && H[i].s === s) H.splice(i, 1); if (H.length > 11) H.shift(); H.push(q); paint(q, now); ch = true; }
  if (ch) ca.needsUpdate = true;
}
let _w = new Float32Array(1024);
/* one glowing section at time now: 8 down to 3 while it glows, then the cold colour comes back */
function paint(q, now) {
  const c = q.geo.attributes.color.array, k = Math.exp(-(now - q.t) / TAU_H); for (let i = 0; i < q.n; i++) { const o = q.I[i] * 3, j = i * 3, g = k * q.K[i] * 1.25; if (g > 0.05) { const e = g > 1 ? 1 : g; c[o] = 3 + 5 * e; c[o + 1] = q.B[j + 1] * (1 - e) + 0.9 * e * e; c[o + 2] = q.B[j + 2] * (1 - e); } else { c[o] = q.B[j]; c[o + 1] = q.B[j + 1]; c[o + 2] = q.B[j + 2]; } }
}
/** every frame (Destruction.afterBuild): cooling, about nine times a second */
export function scorchTick(now, dt = 0.033) {
  SCORCH.hot = H.length; if (!H.length) return; for (let i = H.length - 1; i >= 0; i--) { const q = H[i]; if (now < q.t - 1 || q.r.gone || q.r.geo.get(q.s) !== q.geo) { H.splice(i, 1); continue; } if ((q.d -= dt) > 0) continue; q.d = 0.11; const end = now - q.t > LIFE; paint(q, end ? q.t + 99 : now); q.geo.attributes.color.needsUpdate = true; if (end) H.splice(i, 1); }
}
export const scorchClear = () => { H.length = 0; };
/** the city's wall material: a colour above 3 in red is heat, not paint */
export function hotFx(mat) {
  if (LO || !mat || mat.userData.dmHot) return mat; mat.userData.dmHot = true; const prev = mat.onBeforeCompile, pk = mat.customProgramCacheKey ? mat.customProgramCacheKey.bind(mat) : null;
  mat.onBeforeCompile = (sh, r) => { if (prev) prev.call(mat, sh, r);
    sh.fragmentShader = sh.fragmentShader.replace('#include <color_fragment>', '#include <color_fragment>\nfloat dmHot = clamp( ( vColor.r - 3.0 ) / 5.0, 0.0, 1.0 ); float dmSoot = smoothstep( 1.0, 1.35, vColor.r ) * smoothstep( 0.25, 0.8, vColor.r - 1.6 * vColor.g ); /* between a hot corner and a cold one the colour runs through a false bright red: that is soot */ diffuseColor.rgb = mix( diffuseColor.rgb, vec3( 0.06, 0.05, 0.045 ), dmSoot );')
      .replace('mc *= vColor.rgb;', 'mc *= mix( vColor.rgb, vec3( 0.12 ), dmSoot );').replace('jt *= vColor.rgb;', 'jt *= mix( vColor.rgb, vec3( 0.12 ), dmSoot );')   /* js/surfaces.js: far walls and window reveals */
      .replace('#include <emissivemap_fragment>', '#include <emissivemap_fragment>\nif ( dmHot > 0.0 ) totalEmissiveRadiance += vec3( 3.0, 0.75, 0.09 ) * pow( dmHot, 2.6 ) + vec3( 1.8, 1.7, 0.8 ) * pow( dmHot, 7.0 );'); };
  mat.customProgramCacheKey = () => (pk ? pk() : '') + '|dm-hot-1'; mat.needsUpdate = true; return mat;
}
