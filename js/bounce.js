/* BOUNCE LIGHT (round 31). What the sunlit walls and streets of a city give back to its shade, without a light in the scene.
   A coarse volume over the city (cells of about five metres, five heights from the pavement to the towers) holds for every spot how much light comes back from the surfaces around it, its
   colour, the direction it comes from, how much sky is seen and how high the shade of the sun reaches there. It is worked out on the CPU from what stands: footprints, heights, wall colours, the
   direction of the sun; at night the lit windows are the source instead. When a building comes down the cells around it are worked out again, a few per frame.
   The ground, the walls, the terrain and the props read it by their world position (two reads of one 3D texture); monsters get it as four numbers from the CPU (their shaders have no texture unit left).
   A flat, open surface is lit as before: nothing around it stands higher than it does. Off on low and phones (LO), in later tiers and in space. */
import * as THREE from 'three';
import { LO } from './model_fx.js';
import { PLAT } from './world.js';
import { skinK, skinPatch } from './skinlight.js';   /* the monsters' skin */

const NL = 5, A0 = 0.26, A1 = 0.76, HS = [];                       /* the heights: 1.5, 9, 25, 58, 131 m above the pavement; layer = (ln(1 + h / 5) - A0) / A1 */
for (let i = 0; i < NL; i++) HS.push(5 * (Math.exp(A0 + A1 * i) - 1));
const JMAX = 1.6, SMAX = 256;                                       /* full scale of the stored light (as a share of the sun) and of the shade height (m) */
const NA = 12, STEP = [1, 2, 3.2, 5, 8, 12.5, 19];           /* directions, and how far the look goes along each (cells) */
const GAIN = { day: 4, sunset: 6, night: 1.6 }, WARM = [1.0, 0.72, 0.42];   /* the colour of window light */
const SKYMIN = { day: 0.8, sunset: 0.75, night: 0.85 };             /* what is left of the sky's light where no sky is seen */
/* mean colour of a facade tile, times the building's own colour (linear) */
const FACC = { brick: [0.5, 0.25, 0.17], siding: [0.62, 0.6, 0.55], clap: [0.7, 0.68, 0.62], concrete: [0.55, 0.52, 0.47], punch: [0.5, 0.48, 0.45], ribbon: [0.42, 0.44, 0.46], deco: [0.55, 0.48, 0.38], stone: [0.55, 0.49, 0.4], glassG: [0.22, 0.36, 0.34], glassB: [0.2, 0.3, 0.42] };
const GROUND = [0.24, 0.23, 0.21], PARK = [0.1, 0.18, 0.06], ROOF = [0.2, 0.2, 0.2];

export const BU = {   /* shared uniforms */
  uBncT: { value: null }, uBncR: { value: new THREE.Vector4(0, 0, 1, 1) },   /* x0, z0, 1 / width, 1 / depth */
  uBncC: { value: new THREE.Vector4(0, 0, 0, 0) },                          /* colour of the source, w: on */
  uBncK: { value: new THREE.Vector4(1, 5, 0, 0) },                          /* sky floor, step in front of a wall (m), -, - */
};
const S = { city: null, world: null, gen: null, tex: null, data: null, n: 0, m: 0, c: 5, x0: 0, z0: 0, H: null, Si: null, col: null, em: null, cnt: null, night: false, ready: false, q: [], qi: 0, up: 0, t: 0, mood: 'day', sx: 0, sy: 1, sz: 0 };
export const bounceState = S;

/* ---------- the shader ---------- */
const HEAD = `
uniform highp sampler3D uBncT; uniform vec4 uBncR, uBncC, uBncK;
vec3 dmBnc( vec3 w, vec3 n, out float sky ) {   /* irradiance from the lit surfaces around w on a surface facing n */
  vec2 q = ( w.xz + n.xz * uBncK.y - uBncR.xy ) * uBncR.zw, e = smoothstep( vec2( 0.0 ), vec2( 0.03 ), q ) * smoothstep( vec2( 0.0 ), vec2( 0.03 ), 1.0 - q );
  float l = clamp( ( log( 1.0 + max( w.y + n.y * 1.5 - ${PLAT.toFixed(1)}, 0.0 ) * 0.2 ) - ${A0} ) / ${A1}, 0.0, ${(NL - 1).toFixed(1)} ), g = e.x * e.y;
  vec4 a = textureLod( uBncT, vec3( q, ( l + 0.5 ) * ${(0.5 / NL).toFixed(5)} ), 0.0 ), b = textureLod( uBncT, vec3( q, ( l + ${(NL + 0.5).toFixed(1)} ) * ${(0.5 / NL).toFixed(5)} ), 0.0 );
  sky = mix( 1.0, a.a, g ); vec3 d = b.xyz * 2.0 - 1.0;
  return a.rgb * a.rgb * uBncC.rgb * ( ${JMAX.toFixed(2)} * g * max( 0.25 + 0.5 * dot( d, n ), 0.0 ) );
}
vec3 dmBncE;
`;
const BODY = `
dmBncE = vec3( 0.0 );
if ( uBncC.w > 0.0 ) { float sk; vec3 bw = cameraPosition - ( vec4( vViewPosition, 0.0 ) * viewMatrix ).xyz, bn = inverseTransformDirection( geometryNormal, viewMatrix );
  dmBncE = dmBnc( bw, bn, sk ) * uBncC.w; sk = mix( uBncK.x, 1.0, sk ); irradiance = irradiance * sk + dmBncE;
  #if defined( USE_ENVMAP ) && defined( STANDARD )
  iblIrradiance *= sk;
  #endif
}
`;
/** the city's ground, walls, terrain and props read the volume (called before their programs exist). kind 'wall': its panes are drawn by surfaces.js, which leaves the shaded glass to us */
export function bounceFx(mat, kind = '') {
  const wall = kind === 'wall', ground = kind === 'ground';
  if (LO || !mat || !mat.isMeshStandardMaterial || mat.userData.dmBnc) return; mat.userData.dmBnc = true;
  const prev = mat.onBeforeCompile, pk = mat.customProgramCacheKey ? mat.customProgramCacheKey.bind(mat) : null;
  mat.onBeforeCompile = (sh, r) => {
    if (prev) prev.call(mat, sh, r); Object.assign(sh.uniforms, BU);
    sh.fragmentShader = sh.fragmentShader.replace('#include <common>', '#include <common>' + HEAD).replace('#include <lights_fragment_end>', BODY + (ground ? 'if ( uBncC.w > 0.0 ) material.diffuseColor += vec3( 0.032, 0.028, 0.022 ) * ( 1.0 - min( dot( reflectedLight.directDiffuse, vec3( 1.5 ) ) / max( dot( diffuseColor.rgb, vec3( 1.0 ) ), 1e-3 ), 1.0 ) );   /* even black asphalt gives a little of the light around it back: the street in the shade stays readable */\n' : '') + '#include <lights_fragment_end>');
    if (wall) sh.fragmentShader = sh.fragmentShader.replace('#include <opaque_fragment>', '#ifdef USE_ROUGHNESSMAP\noutgoingLight += ( dmBncE * 0.05 + dmLLs ) * dmGl;\n#endif\n#include <opaque_fragment>');
  };
  mat.customProgramCacheKey = () => (pk ? pk() : '') + '|dm-bnc' + kind; mat.needsUpdate = true;
}

/* ---------- monsters: the same light, sampled on the CPU ---------- */
const KHEAD = 'uniform vec4 uKzS, uKzE, uKzD;\n';
/** uKzS: height (world) up to which it stands in shade, softness, strength, sky seen; uKzE: bounced light; uKzD: the direction it comes from (length 0..1) */
export function shadePatch(sh, K) {
  if (LO) return; Object.assign(sh.uniforms, K);
  sh.fragmentShader = KHEAD + sh.fragmentShader.replace('#include <lights_fragment_begin>', `#include <lights_fragment_begin>
if ( uKzE.w > 0.0 ) { vec3 kw = cameraPosition - ( vec4( vViewPosition, 0.0 ) * viewMatrix ).xyz; float ks = uKzS.z * ( 1.0 - smoothstep( uKzS.x - uKzS.y, uKzS.x + uKzS.y, kw.y ) );
  reflectedLight.directDiffuse *= 1.0 - ks; reflectedLight.directSpecular *= 1.0 - ks; irradiance = irradiance * uKzS.w + uKzE.rgb * max( 0.25 + 0.5 * dot( uKzD.xyz, inverseTransformDirection( geometryNormal, viewMatrix ) ), 0.0 ); }`);
  skinPatch(sh);
}
export const shadeK = () => ({ uKzS: { value: new THREE.Vector4(-1e6, 1, 0, 1) }, uKzE: { value: new THREE.Vector4(0, 0, 0, 0) }, uKzD: { value: new THREE.Vector4(0, 0, 0, 0) }, ...skinK() });
const _o = { r: 0, g: 0, b: 0, dx: 0, dy: 0, dz: 0, sky: 1, sh: 0 };
/** the volume at a point (trilinear): r g b bounced light as a share of the source, its direction, sky seen, height of the shade above sea level */
export function bounceAt(x, y, z, o = _o) {
  o.r = o.g = o.b = o.dx = o.dy = o.dz = 0; o.sky = 1; o.sh = -1e6; if (!S.ready) return o;
  const n = S.n, m = S.m, fx = (x - S.x0) / S.c - 0.5, fz = (z - S.z0) / S.c - 0.5; if (!(fx > 0 && fz > 0 && fx < n - 1 && fz < m - 1)) return o;
  const l = Math.min(NL - 1.001, Math.max(0, (Math.log(1 + Math.max(0, y - PLAT) / 5) - A0) / A1)), i = fx | 0, j = fz | 0, k = l | 0, u = fx - i, v = fz - j, w = l - k, D = S.data, P = n * m * 4; let sk = 0, sh = 0;
  for (let c = 0; c < 8; c++) { const f = (c & 1 ? u : 1 - u) * (c & 2 ? v : 1 - v) * (c & 4 ? w : 1 - w), q = ((j + (c >> 1 & 1)) * n + i + (c & 1)) * 4 + (k + (c >> 2)) * P, e = q + NL * P;
    o.r += f * D[q]; o.g += f * D[q + 1]; o.b += f * D[q + 2]; sk += f * D[q + 3]; o.dx += f * D[e]; o.dy += f * D[e + 1]; o.dz += f * D[e + 2]; sh += f * D[e + 3]; }
  o.r = (o.r / 255) ** 2 * JMAX; o.g = (o.g / 255) ** 2 * JMAX; o.b = (o.b / 255) ** 2 * JMAX; o.dx = o.dx / 127.5 - 1; o.dy = o.dy / 127.5 - 1; o.dz = o.dz / 127.5 - 1; o.sky = sk / 255; o.sh = PLAT + sh / 255 * SMAX; return o;
}

/* ---------- the volume ---------- */
const SH = 0.07;                                                   /* what a surface in the shade gives back all the same (it is lit by the sky), as a share of the sun */
const _c = new THREE.Color();
/* height, colour and window light of the cells under one building, from the floors that still stand */
function raster(b, clear) {
  const c = S.c, n = S.n, i0 = Math.max(0, Math.floor((b.x0 - S.x0) / c)), i1 = Math.min(n - 1, Math.floor((b.x1 - S.x0) / c)), j0 = Math.max(0, Math.floor((b.z0 - S.z0) / c)), j1 = Math.min(S.m - 1, Math.floor((b.z1 - S.z0) / c));
  const f = FACC[b.facade] || FACC.concrete; _c.setHex(b.wallCol ?? 0xc8c8c8); const wr = f[0] * _c.r * 1.25, wg = f[1] * _c.g * 1.25, wb = f[2] * _c.b * 1.25, lit = b.dark || !(b.count > 0) ? 0 : Math.min(1.2, (b.litChance ?? 0.5) * (b.litMul ?? 1) / 0.5);
  const cs = b.cells, bx = b.nx, by = b.ny, bz = b.nz, L = bx * bz, whole = b.count >= b.initialCount;
  for (let j = j0; j <= j1; j++) for (let i = i0; i <= i1; i++) {
    const x = S.x0 + i * c, z = S.z0 + j * c, p = j * n + i; if (clear) { S.H[p] = 0; S.em[p] = 0; } if (!(b.count > 0)) continue;
    const a0 = Math.max(0, Math.floor((x - b.x0) / 3 + 0.5)), a1 = Math.min(bx, Math.floor((x + c - b.x0) / 3 + 0.5)), d0 = Math.max(0, Math.floor((z - b.z0) / 3 + 0.5)), d1 = Math.min(bz, Math.floor((z + c - b.z0) / 3 + 0.5)); let sum = 0, k = 0;
    for (let d = d0; d < d1; d++) for (let a = a0; a < a1; a++) { let y = by - 1; for (; y >= 0; y--) if (cs[y * L + d * bx + a]) break; if (y >= 0) { sum += (y + 1) * 3; k++; } }
    if (k * 9 < c * c * 0.45) continue; const h = sum / k + (b.pitched && whole ? b.ridgeH * 0.5 : 0) + b.baseY - PLAT; if (h <= S.H[p]) continue;
    S.H[p] = h; S.col[p * 3] = wr; S.col[p * 3 + 1] = wg; S.col[p * 3 + 2] = wb; S.em[p] = lit;
  }
}
/* the height up to which each cell lies in the shade of what stands toward the sun: one sweep over the grid, away from the sun */
function sweep(out) {
  const n = S.n, m = S.m, H = S.H, hl = Math.hypot(S.sx, S.sz) || 1e-6, ux = S.sx / hl, uz = S.sz / hl, tan = S.sy / hl, ax = Math.abs(ux) >= Math.abs(uz), d = ax ? ux : uz, o = (ax ? uz : ux) / Math.abs(d), sg = d > 0 ? 1 : -1, N = ax ? n : m, M = ax ? m : n, drop = tan * S.c / Math.abs(d);
  for (let a = 0; a < N; a++) { const i = sg > 0 ? N - 1 - a : a, pi = i + sg; for (let j = 0; j < M; j++) { const p = ax ? j * n + i : i * n + j; if (pi < 0 || pi >= N) { out[p] = 0; continue; }
    const f = j + o, j0 = Math.floor(f), w = f - j0; let s = 0; for (let k = 0; k < 2; k++) { const jj = j0 + k; if (jj < 0 || jj >= M) continue; const q = ax ? jj * n + pi : pi * n + jj; s += (k ? w : 1 - w) * Math.max(H[q], out[q]); } out[p] = Math.max(0, s - drop); } }
}
const DX = [], DZ = []; for (let a = 0; a < NA; a++) { const t = (a + 0.5) / NA * Math.PI * 2; DX.push(Math.cos(t)); DZ.push(Math.sin(t)); }
const _tan = new Float64Array(NL), _s = new Float64Array(NL), _th = new Float64Array(NL), _J = new Float64Array(NL * 7);
/* add a strip of surface seen from layer k between the horizon it has now and the tangent t1, giving back r g b (times what falls on it) */
function strip(k, t1, r, g, b, dx, dz) {
  const q = Math.sqrt(1 + t1 * t1), s1 = t1 / q, th1 = Math.atan(t1), s0 = _s[k], th0 = _th[k], dw = (s1 - s0) * W1, o = k * 7, l = r + g + b;
  if (l > 0) { const hz = 0.5 * (th1 - th0 + s1 / q - s0 * Math.sqrt(1 - s0 * s0)) * W1; _J[o] += r * dw; _J[o + 1] += g * dw; _J[o + 2] += b * dw; _J[o + 3] += l * hz * dx; _J[o + 4] += l * 0.5 * (s1 * s1 - s0 * s0) * W1; _J[o + 5] += l * hz * dz; }
  _tan[k] = t1; _s[k] = s1; _th[k] = th1;
}
const W1 = Math.PI * 2 / NA / Math.PI;
function cell(i, j) {
  const n = S.n, m = S.m, c = S.c, H = S.H, Si = S.Si, col = S.col, p = j * n + i, own = H[p], D = S.raw, P = n * m, ng = S.night, sunY = ng ? 0 : S.sy; _J.fill(0);
  let kmin = 0; while (kmin < NL && HS[kmin] < own) kmin++;       /* layers inside the building are filled from its outside (finish) */
  const top = S.top[((j / 10) | 0) * S.bn + ((i / 10) | 0)]; let kn = kmin; while (kn < NL && (kn === kmin || HS[kn - 1] < top)) kn++;   /* layers above everything around are a copy of the one below */
  for (let a = 0; a < NA; a++) {
    const dx = DX[a], dz = DZ[a], nx2 = dx * dx, face = ng ? 0 : SH + nx2 * Math.max(0, dx > 0 ? -S.sx : S.sx) + (1 - nx2) * Math.max(0, dz > 0 ? -S.sz : S.sz); for (let k = kmin; k < kn; k++) { _tan[k] = -1e6; _s[k] = -1; _th[k] = -Math.PI / 2; }
    let ph = own, ps = Si[p], pp = p, done = 0;
    for (let st = 0; st <= STEP.length && !done; st++) {
      const near = st ? (STEP[st - 1] - 0.5) * c : 0.01; let h = 0, s = 0, q = -1, far = 1e5;
      if (st < STEP.length) { const ii = Math.round(i + dx * STEP[st]), jj = Math.round(j + dz * STEP[st]); if (ii >= 0 && jj >= 0 && ii < n && jj < m) { q = jj * n + ii; h = H[q]; s = Si[q]; } far = (STEP[st] - 0.5) * c; }
      /* the top of the last cell (street, or a roof below us), out to this one */
      const roof = ph > 0.5, lit = ng ? 0 : SH + sunY * (ps <= ph + 0.5 ? 1 : ps < ph + 4 ? 1 - (ps - ph - 0.5) / 3.5 : 0), gr = roof ? ROOF : S.park[pp] ? PARK : GROUND;
      let any = false;
      for (let k = kmin; k < kn; k++) { const y = HS[k];
        if (y > ph) { const t = (ph - y) / far; if (t > _tan[k]) strip(k, t, gr[0] * lit, gr[1] * lit, gr[2] * lit, dx, dz); }
        if (h > ph) { const r = Math.max(far, 0.5 * c), t = (h - y) / r; if (t > _tan[k]) {   /* a wall: its shaded foot, then the part the sun reaches */
          const e = ng ? S.em[q] * 0.16 : 0, x = q * 3, lo = (Math.min(h, ps) - y) / r;
          if (e > 0) strip(k, t, WARM[0] * e, WARM[1] * e, WARM[2] * e, dx, dz);
          else { if (lo > _tan[k]) strip(k, lo, col[x] * SH, col[x + 1] * SH, col[x + 2] * SH, dx, dz); if (t > _tan[k]) strip(k, t, col[x] * face, col[x + 1] * face, col[x + 2] * face, dx, dz); } } }
        if (_tan[k] < 3) any = true; }
      if (!any) done = 1; ph = h; ps = s; if (q >= 0) pp = q; if (q < 0) done = 1;
    }
    for (let k = kmin; k < kn; k++) _J[k * 7 + 6] += (1 - Math.max(0, _s[k])) / NA;
  }
  const sh = Math.min(255, Si[p] / SMAX * 255);
  for (let k = 0; k < NL; k++) { const e = (k * P + p) * 4, f = ((k + NL) * P + p) * 4, o = Math.min(k, kn - 1) * 7, l = _J[o] + _J[o + 1] + _J[o + 2];
    if (k < kmin) { D[e + 3] = 0; D[f + 3] = 0; continue; }         /* inside: finish() fills it */
    for (let x = 0; x < 3; x++) D[e + x] = Math.min(255, Math.sqrt(_J[o + x] / JMAX) * 255 + 0.5); D[e + 3] = Math.max(1, Math.min(255, _J[o + 6] * 255));
    for (let x = 0; x < 3; x++) D[f + x] = 127.5 + 127.5 * (l > 1e-5 ? _J[o + 3 + x] / l : 0); D[f + 3] = Math.max(1, sh); }
}
/* from the raw volume to the one the shaders read, for the cells of row j from i0 to i1. In the open: the light goes on from surface to surface, so it spreads a little into the shade around a lit place
   (a share of the mean of the cells about). Inside a building: the mean of the outside neighbours, so a wall read through the linear filter is not darkened by its own inside */
const SQ = new Float32Array(256); for (let i = 0; i < 256; i++) SQ[i] = (i / 255) * (i / 255);
const RA = [-1, 0, 1, -1, 1, -1, 0, 1, -3, 3, 0, 0, -3, 3, 3, -3, -6, 6, 0, 0], RB = [-1, -1, -1, 0, 0, 1, 1, 1, 0, 0, -3, 3, -3, 3, -3, 3, 0, 0, -6, 6];
function finish(j, i0, i1) {
  const n = S.n, m = S.m, D = S.raw, O = S.data, P = n * m, H = S.H;
  for (let k = 0; k < NL; k++) for (let i = i0; i <= i1; i++) { const p = j * n + i, h0 = HS[k], inn = h0 < H[p], e = (k * P + p) * 4, f = e + NL * P * 4, N = inn ? 8 : 20; let w = 0, t0 = 0, t1 = 0, t2 = 0, t3 = 0, u0 = 0, u1 = 0, u2 = 0, u3 = 0;
    for (let a = 0; a < N; a++) { const x = i + RA[a], z = j + RB[a]; if (x < 0 || z < 0 || x >= n || z >= m) continue; const q = z * n + x; if (h0 < H[q]) continue; const g = (k * P + q) * 4; w++; t0 += SQ[D[g]]; t1 += SQ[D[g + 1]]; t2 += SQ[D[g + 2]];
      const h = g + NL * P * 4; u0 += D[h]; u1 += D[h + 1]; u2 += D[h + 2]; if (inn) { t3 += D[g + 3]; u3 += D[h + 3]; } }
    if (inn) { if (!w) { O[e] = O[e + 1] = O[e + 2] = 0; O[e + 3] = 255; O[f] = O[f + 1] = O[f + 2] = 127; O[f + 3] = 0; continue; }
      O[e] = Math.sqrt(t0 / w) * 255; O[e + 1] = Math.sqrt(t1 / w) * 255; O[e + 2] = Math.sqrt(t2 / w) * 255; O[e + 3] = t3 / w; O[f] = u0 / w; O[f + 1] = u1 / w; O[f + 2] = u2 / w; O[f + 3] = u3 / w; continue; }
    const c = w ? 0.5 / w : 0, a0 = SQ[D[e]], a1 = SQ[D[e + 1]], a2 = SQ[D[e + 2]], r0 = a0 * 0.75 + t0 * c, r1 = a1 * 0.75 + t1 * c, r2 = a2 * 0.75 + t2 * c, d = 0.75 * (a0 + a1 + a2) / Math.max(1e-6, r0 + r1 + r2);
    O[e] = Math.min(255, Math.sqrt(r0) * 255 + 0.5); O[e + 1] = Math.min(255, Math.sqrt(r1) * 255 + 0.5); O[e + 2] = Math.min(255, Math.sqrt(r2) * 255 + 0.5); O[e + 3] = D[e + 3]; const v = w ? 0.8 * (1 - d) / w : 0, v0 = w * 127.5; O[f] = 127.5 + (D[f] - 127.5) * d + (u0 - v0) * v; O[f + 1] = 127.5 + (D[f + 1] - 127.5) * d + (u1 - v0) * v; O[f + 2] = 127.5 + (D[f + 2] - 127.5) * d + (u2 - v0) * v; O[f + 3] = D[f + 3]; }
}
/* the tallest thing within reach of each block of ten cells: layers above it see nothing but what the layer below sees */
function blocks() {
  const n = S.n, m = S.m, bn = (S.bn = Math.ceil(n / 10)), bm = Math.ceil(m / 10), a = new Float32Array(bn * bm); S.top = new Float32Array(bn * bm); for (let j = 0; j < m; j++) for (let i = 0; i < n; i++) { const q = ((j / 10) | 0) * bn + ((i / 10) | 0); a[q] = Math.max(a[q], S.H[j * n + i]); }
  for (let j = 0; j < bm; j++) for (let i = 0; i < bn; i++) { let t = 0; for (let b = Math.max(0, j - 2); b <= Math.min(bm - 1, j + 2); b++) for (let c = Math.max(0, i - 2); c <= Math.min(bn - 1, i + 2); c++) t = Math.max(t, a[b * bn + c]); S.top[j * bn + i] = t; }
}

/** work out the volume of a new city (a generator: Game.build runs it in slices behind the loading screen) */
export function* bounceGen(G) {
  bounceOff(); const C = G.city, W = G.world; if (LO || !C || !W || (G.cfg && G.cfg.attract) || C.isTierCity || !C.buildings || !C.buildings.length || !C.groundMat) return;
  bounceFx(C.mat, 'wall'); bounceFx(C.groundMat, 'ground'); bounceFx(W.terrainMat); if (G.ents) bounceFx(G.ents.propMat); if (G.fx && G.fx.debrisMesh) { bounceFx(G.fx.debrisMesh.material); if (G.fx.env && G.fx.env.blocks) bounceFx(G.fx.env.blocks.material); }   /* loose pieces stand in the same shade as the street: they were bright blue in it */
  let x0 = 1e9, z0 = 1e9, x1 = -1e9, z1 = -1e9; for (const b of C.buildings) { x0 = Math.min(x0, b.x0); z0 = Math.min(z0, b.z0); x1 = Math.max(x1, b.x1); z1 = Math.max(z1, b.z1); }
  x0 -= 60; z0 -= 60; x1 += 60; z1 += 60; const c = (S.c = Math.max(5, (x1 - x0) / 288, (z1 - z0) / 288)), n = (S.n = Math.ceil((x1 - x0) / c)), m = (S.m = Math.ceil((z1 - z0) / c)), N = n * m;
  S.city = C; S.world = W; S.x0 = x0; S.z0 = z0; S.night = W.moodKey === 'night'; S.mood = W.moodKey; S.sx = W.sunDir.x; S.sy = Math.max(0.05, W.sunDir.y); S.sz = W.sunDir.z;
  S.H = new Float32Array(N); S.Si = new Float32Array(N); S.col = new Float32Array(N * 3); S.em = new Float32Array(N); S.park = new Uint8Array(N); S.data = new Uint8Array(N * 4 * NL * 2); S.raw = new Uint8Array(N * 4 * NL * 2); S.cnt = new Int32Array(C.buildings.length); S.q = []; S.qi = 0; S.up = S.st = 0; S.b = [1e9, 1e9, -1, -1];
  if (C.blocks) for (const b of C.blocks.values()) if (b && b.kind === 'park') for (let j = Math.max(0, Math.floor((b.cz - 30 - z0) / c)); j < Math.min(m, (b.cz + 30 - z0) / c); j++) for (let i = Math.max(0, Math.floor((b.cx - 30 - x0) / c)); i < Math.min(n, (b.cx + 30 - x0) / c); i++) S.park[j * n + i] = 1;
  for (let i = 0; i < C.buildings.length; i++) { raster(C.buildings[i]); S.cnt[i] = key(C.buildings[i]); } yield;
  sweep(S.Si); blocks(); yield;
  for (let j = 0; j < m; j++) { for (let i = 0; i < n; i++) cell(i, j); yield; } for (let j = 0; j < m; j++) { finish(j, 0, n - 1); if ((j & 7) === 7) yield; }
  const t = (S.tex = new THREE.Data3DTexture(S.data, n, m, NL * 2)); t.format = THREE.RGBAFormat; t.type = THREE.UnsignedByteType; t.minFilter = t.magFilter = THREE.LinearFilter; t.wrapS = t.wrapT = t.wrapR = THREE.ClampToEdgeWrapping; t.generateMipmaps = false; t.unpackAlignment = 1; t.needsUpdate = true;
  BU.uBncT.value = t; BU.uBncR.value.set(x0, z0, 1 / (n * c), 1 / (m * c)); BU.uBncK.value.set(SKYMIN[S.mood] ?? 0.8, c * 0.9, 0, 0); S.ready = true; bounceLight(G);
}
/* the state of a building that matters here: how much of it stands, and whether its lights are on */
const key = (b) => (b.count > 0 ? Math.ceil(b.count / Math.max(1, b.initialCount) * 24) * 2 + (S.night && !b.dark ? 1 : 0) : 0);
/* the colour of the source now: the sun as it shines this moment (weather, diving), or the windows */
function bounceLight(G) {
  const V = BU.uBncC.value, W = S.world, ok = S.ready && G.city === S.city && G.quality !== 'low' && !(G.Q && G.Q.mobile); if (!ok) { V.set(0, 0, 0, 0); return; }
  if (S.night) { const k = GAIN.night; V.set(k, k, k, 1); } else { const s = W.sun, k = s.intensity * (GAIN[S.mood] || 1); V.set(s.color.r * k, s.color.g * k, s.color.b * k, 1); }
}
const _ns = { a: null };
/** per frame: follows the sun's strength, and works out again what a fallen building changed (about a millisecond at most) */
export function bounceTick(G, dt) {
  bounceLight(G); if (!S.ready || G.city !== S.city) return;
  S.t -= dt; const B = S.city.buildings, c = S.c, n = S.n, m = S.m;
  if (S.t <= 0 && !S.up && !S.q.length && !S.st) { S.t = 0.7; let x0 = 1e9, z0 = 1e9, x1 = -1e9, z1 = -1e9;
    for (let i = 0; i < B.length && i < S.cnt.length; i++) { const k = key(B[i]); if (k !== S.cnt[i]) { S.cnt[i] = k; const b = B[i]; raster(b, true); for (const o of B) if (o !== b && o.x0 < b.x1 + c && o.x1 > b.x0 - c && o.z0 < b.z1 + c && o.z1 > b.z0 - c) raster(o); x0 = Math.min(x0, b.x0); z0 = Math.min(z0, b.z0); x1 = Math.max(x1, b.x1); z1 = Math.max(z1, b.z1); } }
    if (x1 > x0) { S.box = [x0, z0, x1, z1]; S.st = 1; } }
  else if (S.st === 1) { S.st = 2; const o = _ns.a && _ns.a.length === n * m ? _ns.a : (_ns.a = new Float32Array(n * m)); sweep(o); }
  else if (S.st === 2) { S.st = 3; blocks(); if (!S.mark) S.mark = new Uint8Array(n * m); }
  else if (S.st === 3) { S.st = 0; const r = 9, o = _ns.a, [x0, z0, x1, z1] = S.box, i0 = Math.max(0, Math.floor((x0 - S.x0) / c) - r), i1 = Math.min(n - 1, Math.floor((x1 - S.x0) / c) + r), j0 = Math.max(0, Math.floor((z0 - S.z0) / c) - r), j1 = Math.min(m - 1, Math.floor((z1 - S.z0) / c) + r);
    for (let j = 0; j < m; j++) for (let i = 0; i < n; i++) { const p = j * n + i; if (((i >= i0 && i <= i1 && j >= j0 && j <= j1) || Math.abs(o[p] - S.Si[p]) > 1.5) && !S.mark[p]) { S.mark[p] = 1; S.q.push(p); } }
    _ns.a = S.Si; S.Si = o; }
  else if (S.qi < S.q.length) { const t0 = performance.now(); let k = 0; do { const p = S.q[S.qi++]; const i = p % n, j = (p / n) | 0; S.mark[p] = 0; cell(i, j); if (i < S.b[0]) S.b[0] = i; if (i > S.b[2]) S.b[2] = i; if (j < S.b[1]) S.b[1] = j; if (j > S.b[3]) S.b[3] = j; } while (S.qi < S.q.length && (++k & 15 || performance.now() - t0 < 1)); if (S.qi >= S.q.length) { S.q.length = 0; S.qi = 0; S.up = 1; S.j = Math.max(0, S.b[1] - 6); } }
  else if (S.up) { const b = S.b, i0 = Math.max(0, b[0] - 6), i1 = Math.min(n - 1, b[2] + 6), j1 = Math.min(m - 1, b[3] + 6), t0 = performance.now(); while (S.j <= j1 && performance.now() - t0 < 1) finish(S.j++, i0, i1); if (S.j > j1) { S.up = 0; b[0] = b[1] = 1e9; b[2] = b[3] = -1; S.tex.needsUpdate = true; } }
}
export function bounceOff() {
  if (S.tex) S.tex.dispose(); S.tex = null; S.data = S.raw = S.top = null; S.city = null; S.world = null; S.ready = false; S.H = S.Si = S.col = S.em = S.park = S.mark = null; S.q = []; S.qi = 0; S.up = 0; _ns.a = null; BU.uBncT.value = null; BU.uBncC.value.set(0, 0, 0, 0);
}

/** each monster stands in the light of its street: the shade of the houses around it, what they give back and how much sky it sees (eased, so it does not flicker while it runs) */
export function shadeMonster(m, dt) {
  const kz = m.model && m.model.kz, c = kz && kz.cur, K = c && c.K; if (!K || !K.uKzS) return; const A = K.uKzS.value, E = K.uKzE.value, D = K.uKzD.value, V = BU.uBncC.value;
  if (!(V.w > 0)) { E.w = 0; return; }
  const R = m.R, y = m.y + Math.min(R, 40), o = bounceAt(m.x, y, m.z), first = !(E.w > 0), f = first ? 1 : 1 - Math.exp(-dt * 5); let sh = o.sh, r = o.r, g = o.g, b = o.b, dx = o.dx, dy = o.dy, dz = o.dz, sky = o.sky;
  const q = 0.9 * R; for (let i = 0; i < 4; i++) { bounceAt(m.x + (i & 1 ? q : -q), y, m.z + (i & 2 ? q : -q), o); if (o.sh < -1e5) continue; sh += o.sh; r += o.r; g += o.g; b += o.b; dx += o.dx; dy += o.dy; dz += o.dz; sky += o.sky; }
  r /= 5; g /= 5; b /= 5; dx /= 5; dy /= 5; dz /= 5; sky = Math.min(1, sky / 5); sh = sh < -1e5 ? -1e4 : sh / 5;
  if (sh < PLAT + 1.2) sh = -1e4;                                  /* the open: no shade at all */
  const to = sh > -1e3 ? (S.night ? 0.4 : 0.82) : 0; if (to > 0) A.x = A.x < -1e3 ? sh : A.x + (sh - A.x) * f; A.y = 1.5 + 0.35 * R; A.z += (to - A.z) * f; A.w += (BU.uBncK.value.x + (1 - BU.uBncK.value.x) * sky - A.w) * f;
  E.x += (r * V.x - E.x) * f; E.y += (g * V.y - E.y) * f; E.z += (b * V.z - E.z) * f; E.w = 1; D.x += (dx - D.x) * f; D.y += (dy - D.y) * f; D.z += (dz - D.z) * f;
}
