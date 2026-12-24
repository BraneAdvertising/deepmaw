// ---- NATURE ---- the open grass: the ground of the meadows and lawns, and the grass that stands on it near the hero (desktop levels only).
//   meadowFx(mat)  the ground: what is grass is told by its vertex colour (green over red). There the blurred detail map gives way to a painted turf at three sizes, tussocks, bare soil, clover and small
//                  flowers, and to patches of lush and dry grass. The turf runs into its mean before it gets finer than a pixel.
//   Grass          tufts: a fine carpet round the hero while it is small, tussocks further out. Two draw calls, seven triangles a tuft, no allocation in play; both squares are filled in slices.
//   patchAt        lush 0 .. dry 1 at a place, the same sum here and in the shader, so the tufts have the colour of the ground they stand on
import * as THREE from 'three';
import { LO, tuftFx } from './model_fx.js';
import { hash3 } from './util.js';
import { Model } from './kinds.js';
import { terrainColor } from './world.js';

export const patchAt = (x, z) => { const a = Math.sin(x * 0.043 + 2.1 * Math.sin(z * 0.019 + 0.7)) + Math.sin(z * 0.051 + 1.7 * Math.sin(x * 0.023 + 2.9)) + 0.6 * Math.sin((x + z) * 0.117 + 1.3 * Math.sin((x - z) * 0.071)), t = Math.min(1, Math.max(0, (a + 1.2) / 3)); return t * t * (3 - 2 * t); };
const PATCH = `float dmPatch( vec2 p ) { return smoothstep( - 1.2, 1.8, sin( p.x * 0.043 + 2.1 * sin( p.y * 0.019 + 0.7 ) ) + sin( p.y * 0.051 + 1.7 * sin( p.x * 0.023 + 2.9 ) ) + 0.6 * sin( ( p.x + p.y ) * 0.117 + 1.3 * sin( ( p.x - p.y ) * 0.071 ) ) ); }\n`;
/** the two ends the grass colour is multiplied towards: lush, dry */
const LUSH = [0.84, 1.0, 0.82], DRY = [1.5, 1.2, 1.02];

/** the turf from above, tiling. Red: the shade of the blades, green: how high the tussocks stand, blue: 0 nothing, 0.5 a clover leaf, 1 a flower */
let turfT = null; function turfTex() {
  if (turfT) return turfT; const N = 512, c = document.createElement('canvas'); c.width = c.height = N; const g = c.getContext('2d'); let s = 777; const rnd = () => { s = (s * 1664525 + 1013904223) >>> 0; return s / 4294967296; };
  g.fillStyle = 'rgb(58,60,0)'; g.fillRect(0, 0, N, N); const wrap = (x, y, r, f) => { for (const a of [0, -N, N]) for (const b of [0, -N, N]) if (x + a > -r && x + a < N + r && y + b > -r && y + b < N + r) f(x + a, y + b); };
  const T = []; for (let i = 0; i < 90; i++) T.push([rnd() * N, rnd() * N, 16 + rnd() * 30]); for (const [x, y, r] of T) wrap(x, y, r, (X, Y) => { const q = g.createRadialGradient(X, Y, 0, X, Y, r); q.addColorStop(0, 'rgba(92,190,0,0.75)'); q.addColorStop(1, 'rgba(70,90,0,0)'); g.fillStyle = q; g.fillRect(X - r, Y - r, 2 * r, 2 * r); });
  g.lineCap = 'round'; for (let i = 0; i < 5200; i++) { const k = i / 5200; let x, y, a; if (rnd() < 0.7) { const t = T[(rnd() * T.length) | 0], d = rnd() * t[2] * 1.05; a = rnd() * 6.283; x = t[0] + Math.cos(a) * d; y = t[1] + Math.sin(a) * d; a += (rnd() - 0.5) * 1.1; } else { x = rnd() * N; y = rnd() * N; a = rnd() * 6.283; } x = (x + N) % N; y = (y + N) % N; const L = 9 + rnd() * 15, sh = 40 + 95 * k + 85 * rnd(); g.strokeStyle = `rgba(${sh | 0},${70 + 130 * k | 0},0,0.92)`; g.lineWidth = 1.4 + rnd() * 1.2; wrap(x, y, 26, (X, Y) => { g.beginPath(); g.moveTo(X, Y); g.quadraticCurveTo(X + Math.cos(a) * L * 0.6, Y + Math.sin(a) * L * 0.6, X + Math.cos(a + 0.5) * L, Y + Math.sin(a + 0.5) * L); g.stroke(); }); }
  for (let i = 0; i < 260; i++) { const x = rnd() * N, y = rnd() * N; if (i < 200) { const v = 90 + rnd() * 70 | 0; g.fillStyle = `rgb(${v},150,128)`; wrap(x, y, 8, (X, Y) => { for (let k = 0; k < 3; k++) { g.beginPath(); g.arc(X + Math.cos(k * 2.09 + i) * 3, Y + Math.sin(k * 2.09 + i) * 3, 2.7, 0, 7); g.fill(); } }); } else { g.fillStyle = 'rgb(235,200,255)'; wrap(x, y, 5, (X, Y) => { g.beginPath(); g.arc(X, Y, 2.4, 0, 7); g.fill(); }); } }
  turfT = new THREE.CanvasTexture(c); turfT.wrapS = turfT.wrapT = THREE.RepeatWrapping; turfT.anisotropy = 2; turfT.userData = { shared: true }; return turfT;
}

const HEAD = '\nuniform sampler2D uDmTurf; float dmGk = 0.0;\n' + PATCH;
/* how much of this is grass */
const MASK = 'float dmGrassK( vec3 v ) { float q = v.g / max( v.r, 0.004 ); return smoothstep( 1.08, 1.24, q ) * ( 1.0 - smoothstep( 2.7, 3.3, q ) ); }\n';
const COL = `
dmGk = dmGrassK( vColor.rgb );
if ( dmGk > 0.002 ) { vec2 p = vDmGW.xz; float fw = length( fwidth( p ) ); vec4 a = texture2D( uDmTurf, p / 1.9 ), b = texture2D( uDmTurf, mat2( 0.82, 0.57, - 0.57, 0.82 ) * p / 6.7 + 0.3 ), e = texture2D( uDmTurf, mat2( 0.34, 0.94, - 0.94, 0.34 ) * p / 37.0 + 0.6 );
  float dry = clamp( dmPatch( p ) + 0.9 * ( e.g - 0.42 ), 0.0, 1.0 ), far = smoothstep( 0.02, 0.3, fw ), bl = mix( a.r * 1.25 + b.r * 0.95, 0.94, far * 0.75 );
  vec3 g = vColor.rgb * diffuse * 0.5 * mix( vec3( ${LUSH} ), vec3( ${DRY} ), dry ) * ( 0.32 + 0.72 * bl ) * ( 0.7 + 0.72 * b.g ) * ( 0.72 + 0.66 * e.g );
  float soil = smoothstep( 0.36, 0.27, 0.45 * a.g + 0.55 * b.g + 0.35 * ( e.r - 0.36 ) - 0.05 * dry ) * ( 1.0 - 0.6 * far ); g = mix( g, vec3( 0.082, 0.062, 0.041 ) * diffuse * ( 0.6 + a.r ), soil * 0.75 );
  float near = 1.0 - smoothstep( 0.004, 0.02, fw ); if ( a.b > 0.3 ) { float fl = step( 0.42, fract( floor( p.x / 1.9 + 0.13 ) * 0.37 + floor( p.y / 1.9 + 0.29 ) * 0.71 ) ); g = a.b > 0.8 ? mix( g, vec3( 0.62, 0.58, 0.46 ) * diffuse, near * fl * 0.9 ) : mix( g, g * vec3( 0.8, 1.15, 0.85 ), near ); }
  diffuseColor.rgb = mix( diffuseColor.rgb, g, dmGk ); }
`;
const NRM = '\nif ( dmGk > 0.002 ) normal = dmGk < 0.98 ? normalize( mix( normal, normalize( vNormal ), dmGk ) ) : normalize( vNormal );   /* turf is soft: its shade is painted, no relief */\n#include <emissivemap_fragment>';
/** the ground of a meadow or a lawn (needs addGrit before it: vDmGW) */
export function meadowFx(mat) {
  if (LO || !mat || !mat.userData.dmGrit || mat.userData.dmMeadow) return mat; mat.userData.dmMeadow = true; const prev = mat.onBeforeCompile;
  mat.onBeforeCompile = (sh, r) => { if (prev) prev.call(mat, sh, r); sh.uniforms.uDmTurf = { value: turfTex() };
    sh.fragmentShader = sh.fragmentShader.replace('#include <common>', '#include <common>\n' + MASK + HEAD).replace('uDetW.z > 0.001 ', 'uDetW.z > 0.001 && dmGrassK( vColor.rgb ) < 0.95 ').replace(sh.fragmentShader.includes('float roughnessFactor') ? 'float roughnessFactor' : '#include <roughnessmap_fragment>', (m) => COL + m).replace('#include <emissivemap_fragment>', NRM)
      .replace('float dmGc;', 'float dmGc = 0.0;').replace('dmGrit( vDmGW.xz, dmGc );', '( dmGrassK( vColor.rgb ) < 0.95 ? dmGrit( vDmGW.xz, dmGc ) : 0.0 );').replace('#include <normal_fragment_maps>', 'if ( dmGk < 0.98 ) {\n#include <normal_fragment_maps>\n}'); };   /* the old grain and its relief are not worked out where turf covers them: that pays for the turf */
  const pk = mat.customProgramCacheKey ? mat.customProgramCacheKey.bind(mat) : null; mat.customProgramCacheKey = () => (pk ? pk() : '') + '|dm-meadow-1'; mat.needsUpdate = true; return mat;
}

/** the standing grass. where(x, z, far, out) says what grows there: out[0] height of the ground, out[1] 1 a lawn, 2 a meadow; false: nothing */
const _c = new THREE.Color(), _o = [0, 0], NEAR = { n: 64, d: 0.36, far: 0 }, FAR = { n: 64, d: 1.3, far: 1 };
export class Grass {
  constructor(group, mat, order, where, world) {
    this.where = where; this.world = world; this.group = group; this.n = 0; this.L = [NEAR, FAR].map((q) => {
      /* a tuft: blades of one triangle that start together, lean apart and turn to the eye */
      const m = new Model(), nb = 7; for (let i = 0; i < nb; i++) { const a = i * 2.39996, r = (q.far ? 0.05 : 0.025) * Math.sqrt(i), h = (q.far ? 0.62 : 0.33) * (0.55 + 0.45 * ((i * 5) % nb) / (nb - 1)), w = q.far ? 0.034 : 0.0125, x = Math.cos(a) * r, z = Math.sin(a) * r, le = h * (0.18 + 0.34 * ((i * 3) % nb) / nb), f0 = m.f.length, n0 = m.n.length;
        m.tri([x - w, 0, z], [x + w, 0, z], [x + Math.cos(a) * le, h, z + Math.sin(a) * le], 0xffffff, { shade: 0.85 + 0.3 * ((i * 4) % nb) / nb }); m.f.length = f0; m.f.push(...tuftFx(-w, 0, h), ...tuftFx(w, 0, h), ...tuftFx(1e-5, 1, h)); for (let e = n0; e < m.n.length; e += 3) { m.n[e] = 0; m.n[e + 1] = 1; m.n[e + 2] = 0; } }
      const N = q.n * q.n, geo = m.geometry(), M = new THREE.InstancedMesh(geo, mat, N); M.frustumCulled = false; M.visible = false; M.receiveShadow = true; M.castShadow = false; M.renderOrder = order; M.setColorAt(0, _c.set(0xffffff)); M.count = 0; M.instanceMatrix.setUsage(THREE.DynamicDrawUsage); group.add(M);
      return { q, geo, M, id: new Int32Array(N * 2).fill(1 << 30), at: new Float32Array(N * 5), col: new Float32Array(N * 3), cx: 1 << 29, cz: 1 << 29, todo: 0, row: 0 }; });
  }
  dispose() { for (const l of this.L) { this.group.remove(l.M); l.M.dispose(); l.geo.dispose(); } }
  hide() { for (const l of this.L) l.M.visible = false; }
  /** R: the hero's radius, (fx, fz): the middle of the square, near: is the fine carpet wanted */
  update(R, fx, fz, near) { let n = 0; for (const l of this.L) { if (l.q.far ? R > 8 : !near) { l.M.visible = false; continue; } this.layer(l, fx, fz); l.M.visible = l.M.count > 0; n += l.M.count; } this.n = n; }
  layer(l, fx, fz) {
    const N = l.q.n, D = l.q.d, H = N >> 1, ix = Math.floor(fx / D), iz = Math.floor(fz / D), far = l.q.far; if (ix !== l.cx || iz !== l.cz) { if (Math.abs(ix - l.cx) + Math.abs(iz - l.cz) > H) l.full = false; l.cx = ix; l.cz = iz; l.todo = N; l.row = 0; l.ch = false; } if (!l.todo) return; const t0 = performance.now(), A = l.at, C = l.col, W = this.world;
    while (l.todo > 0) { const j = l.cz - H + l.row, mj = ((j % N) + N) % N; for (let i = l.cx - H; i < l.cx + H; i++) { const k = mj * N + (((i % N) + N) % N); if (l.id[k * 2] === i && l.id[k * 2 + 1] === j) continue; l.id[k * 2] = i; l.id[k * 2 + 1] = j; l.ch = true;
        const h1 = hash3(i, j, 1 + 7 * far), h2 = hash3(i, j, 2 + 7 * far), h3 = hash3(i, j, 5 + 7 * far), x = (i + h1) * D, z = (j + h2) * D, o = k * 5; A[o + 3] = 0; if (!this.where(x, z, far, _o)) continue; const lawn = _o[1] === 1, dry = patchAt(x, z); if (far && lawn) continue;
        const s = lawn ? 0.42 + 0.4 * h3 : far ? (h3 < 0.25 ? 0 : 0.5 + 0.75 * h3 * h3 + 0.25 * dry) : 0.6 + 0.8 * h3; if (!s) continue; A[o] = x; A[o + 1] = _o[0]; A[o + 2] = z; A[o + 3] = s; A[o + 4] = h1 * 6.2832;
        if (lawn) _c.setRGB(0.087, 0.162, 0.042); else terrainColor(W.noise, x, z, _o[0], 0, _c); const t = (0.8 + 0.4 * h2) * 0.72; C[k * 3] = _c.r * t * (0.84 + 0.66 * dry); C[k * 3 + 1] = _c.g * t * (1 + 0.2 * dry); C[k * 3 + 2] = _c.b * t * (0.82 + 0.2 * dry); }
      l.row++; l.todo--; if (l.todo > 0 && performance.now() - t0 > (l.full ? 0.8 : 25 /* the first time at once: behind the curtain */)) return; } l.full = true;
    if (!l.ch) return; l.ch = false; const M = l.M.instanceMatrix.array, K = l.M.instanceColor.array; let n = 0; for (let k = 0; k < N * N; k++) { const s = A[k * 5 + 3]; if (!(s > 0)) continue; const o = n * 16, q = k * 5, c = Math.cos(A[q + 4]) * s, d = Math.sin(A[q + 4]) * s; M[o] = c; M[o + 1] = 0; M[o + 2] = -d; M[o + 3] = 0; M[o + 4] = 0; M[o + 5] = s; M[o + 6] = 0; M[o + 7] = 0; M[o + 8] = d; M[o + 9] = 0; M[o + 10] = c; M[o + 11] = 0; M[o + 12] = A[q]; M[o + 13] = A[q + 1]; M[o + 14] = A[q + 2]; M[o + 15] = 1; K[n * 3] = C[k * 3]; K[n * 3 + 1] = C[k * 3 + 1]; K[n * 3 + 2] = C[k * 3 + 2]; n++; }
    l.M.count = n; if (n) { const a = l.M.instanceMatrix, b = l.M.instanceColor; a.clearUpdateRanges(); a.addUpdateRange(0, n * 16); a.needsUpdate = true; b.clearUpdateRanges(); b.addUpdateRange(0, n * 3); b.needsUpdate = true; }
  }
}
