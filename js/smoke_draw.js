// SMOKE AND FIRE AS VOLUMES (round 31). What it draws: every puff of smoke, dust, steam, flame and fireball that js/fx.js keeps in its pools.
//   * a puff is a camera-facing disc carrying a small baked cloud (bake(): four clouds, ray-marched once in code when the first world is built). For every texel the bake stores how much light
//     reaches it from the right, left, above, below, front and back, so one sprite is lit correctly from ANY direction: a sunny side, a shaded side, thin edges that glow against the sun.
//   * all puffs and flames go through ONE draw call, sorted from back to front (premultiplied colours: smoke covers, fire adds).
//   * desktop: that draw goes into its own half-size buffer after the scene and the air (SmokePass, right behind js/ssao.js), where the depth of the frame can be read: a puff fades by how much of
//     its ball is free in front of the wall or the ground behind it, takes the haze of its own distance, and costs a quarter of the pixels. Phones, low quality and ?ao=0: the same draw inside the
//     scene, with a cheaper program (LITE), and only a fade by height over the ground.
//   * the filled screen area is capped (budget(), in screens): when many big puffs overlap, a stable random part of them fades out and the rest gets denser.
import * as THREE from 'three';
import { Pass, FullScreenQuad } from 'three/addons/postprocessing/Pass.js';
import { AIR_GLSL, airUniforms, setAir } from './air_glsl.js';
import { HEAT_GLSL, heatUniforms, heatSpots } from './heat.js';

const CELLN = 128;
/* ---------------- the baked clouds ---------------- */
let _bake = null;
export function bake() {
  if (_bake) return _bake; const t0 = performance.now(); let s = 90210; const rnd = () => { s = (s * 1664525 + 1013904223) >>> 0; return s / 4294967296; };
  const M = 16, V = new Float32Array(M * M * M); for (let i = 0; i < V.length; i++) V[i] = rnd();
  const n3 = (x, y, z) => { const i = Math.floor(x), j = Math.floor(y), k = Math.floor(z); let u = x - i, v = y - j, w = z - k; u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v); w = w * w * (3 - 2 * w); const a = i & 15, b = (i + 1) & 15, c = (j & 15) * 16, d = ((j + 1) & 15) * 16, e = (k & 15) * 256, f = ((k + 1) & 15) * 256;
    const p = (V[a + c + e] * (1 - u) + V[b + c + e] * u) * (1 - v) + (V[a + d + e] * (1 - u) + V[b + d + e] * u) * v, q = (V[a + c + f] * (1 - u) + V[b + c + f] * u) * (1 - v) + (V[a + d + f] * (1 - u) + V[b + d + f] * u) * v; return p * (1 - w) + q * w; };
  const N = 56, D = 36, T = 2 * CELLN, A = new Uint8Array(T * T * 4), B = new Uint8Array(T * T * 4), W = N * N * D, rho = new Float32Array(W), L = [0, 1, 2, 3, 4, 5].map(() => new Float32Array(W)), out = new Float32Array(N * N * 7), dx = 2 / N, dz = 2 / D;
  for (let c = 0; c < 4; c++) {
    const bl = [[0, -0.04, 0, 0.44 + 0.05 * rnd()]], nb = 8 + c; for (let i = 0; i < nb; i++) { const a = (i / nb) * 6.283 + rnd() * 0.7, r = 0.22 + 0.24 * rnd(), rr = 0.2 + 0.16 * rnd(); bl.push([Math.cos(a) * r * 1.12, Math.sin(a) * r, (rnd() - 0.5) * 0.6, rr]); }
    const ox = rnd() * 16, oy = rnd() * 16, oz = rnd() * 16;
    for (let k = 0, q = 0; k < D; k++) for (let j = 0; j < N; j++) for (let i = 0; i < N; i++, q++) {
      const x = (i + 0.5) * dx - 1, y = (j + 0.5) * dx - 1, z = (k + 0.5) * dz - 1; let f = -1; for (const b of bl) { const e = b[3] - Math.hypot(x - b[0], y - b[1], z - b[2]); if (e > f) f = e; }
      if (f < -0.16) { rho[q] = 0; continue; } if (f < 0.24) { const u = x * 3.2 + ox, v = y * 3.2 + oy, w = z * 3.2 + oz; const b1 = 1 - Math.abs(2 * n3(u, v, w) - 1), b2 = 1 - Math.abs(2 * n3(u * 2.1, v * 2.1, w * 2.1) - 1); f += 0.3 * (b1 * 0.66 + b2 * 0.34 - 0.56); }
      const e = 1 - Math.max(0, Math.hypot(x, y) - 0.82) / 0.14; rho[q] = f <= 0 ? 0 : Math.min(1, f / 0.13) * Math.max(0, Math.min(1, e));
    }
    /* light through the cloud along the six axes; the second, slower term stands for light that is scattered many times */
    const st = (o, step, n, len, dst) => { let tau = 0; for (let i = 0, q = o; i < n; i++, q += step) { tau += rho[q] * len * 0.5; dst[q] = 0.72 * Math.exp(-tau * 6.2) + 0.28 * Math.exp(-tau * 1.5); tau += rho[q] * len * 0.5; } };
    for (let k = 0; k < D; k++) for (let j = 0; j < N; j++) { const o = (k * N + j) * N; st(o + N - 1, -1, N, dx, L[0]); st(o, 1, N, dx, L[1]); }
    for (let k = 0; k < D; k++) for (let i = 0; i < N; i++) { const o = k * N * N + i; st(o + (N - 1) * N, -N, N, dx, L[2]); st(o, N, N, dx, L[3]); }
    for (let j = 0; j < N; j++) for (let i = 0; i < N; i++) { const o = j * N + i; st(o + (D - 1) * N * N, -N * N, D, dz, L[4]); st(o, N * N, D, dz, L[5]); }
    for (let j = 0; j < N; j++) for (let i = 0; i < N; i++) {
      let tr = 1, ws = 0; const o = (j * N + i) * 7; for (let m = 0; m < 7; m++) out[o + m] = 0;
      for (let k = D - 1; k >= 0; k--) { const q = (k * N + j) * N + i, a = 1 - Math.exp(-rho[q] * dz * 7), w = tr * a + 1e-5; ws += w; for (let m = 0; m < 6; m++) out[o + m] += w * L[m][q]; tr *= 1 - a; }
      for (let m = 0; m < 6; m++) out[o + m] /= ws; out[o + 6] = 1 - tr;
    }
    const X0 = (c & 1) * CELLN, Y0 = (c >> 1) * CELLN;
    for (let j = 0; j < CELLN; j++) for (let i = 0; i < CELLN; i++) {
      const u = Math.max(0, Math.min(N - 1.001, (i + 0.5) / CELLN * N - 0.5)), v = Math.max(0, Math.min(N - 1.001, (j + 0.5) / CELLN * N - 0.5)), a = u | 0, b = v | 0, fu = u - a, fv = v - b, o = (b * N + a) * 7, q = ((Y0 + j) * T + X0 + i) * 4;
      for (let m = 0; m < 7; m++) { const w = (out[o + m] * (1 - fu) + out[o + 7 + m] * fu) * (1 - fv) + (out[o + N * 7 + m] * (1 - fu) + out[o + N * 7 + 7 + m] * fu) * fv, t = Math.round(255 * Math.min(1, w)); if (m < 4) A[q + m] = t; else B[q + m - 4] = t; } B[q + 3] = 255;
    }
  }
  const mk = (d, S, wrap) => { const t = new THREE.DataTexture(d, S, S); t.wrapS = t.wrapT = wrap ? THREE.RepeatWrapping : THREE.ClampToEdgeWrapping; t.magFilter = THREE.LinearFilter; t.minFilter = THREE.LinearMipmapLinearFilter; t.generateMipmaps = true; t.needsUpdate = true; return t; };
  /* the detail texture (tiling): r billows, g soft noise for flames, b the same billows one step finer */
  const S = 128, d = new Uint8Array(S * S * 4), ch = [0, 1, 2].map(() => new Float32Array(S * S)); const lat = {}; for (const p of [4, 8, 16, 32]) { lat[p] = new Float32Array(p * p * 3); for (let i = 0; i < p * p * 3; i++) lat[p][i] = rnd(); }
  for (let y = 0; y < S; y++) for (let x = 0; x < S; x++) for (let c = 0; c < 3; c++) { let v = 0, a = 0.5; for (let p = c === 2 ? 8 : 4; p <= 32; p *= 2) { const u = x / S * p, w = y / S * p, i = u | 0, j = w | 0, fu = u - i, fw = w - j, su = fu * fu * (3 - 2 * fu), sw = fw * fw * (3 - 2 * fw), G = lat[p], i1 = (i + 1) % p, j1 = (j + 1) % p, k = c * p * p, n = (G[k + j * p + i] * (1 - su) + G[k + j * p + i1] * su) * (1 - sw) + (G[k + j1 * p + i] * (1 - su) + G[k + j1 * p + i1] * su) * sw; v += a * (c === 1 ? n : 1 - Math.abs(n * 2 - 1)); a *= 0.5; } ch[c][y * S + x] = v; }
  ch.forEach((f, c) => { let lo = 9, hi = -9; for (const v of f) { if (v < lo) lo = v; if (v > hi) hi = v; } for (let i = 0; i < S * S; i++) d[i * 4 + c] = Math.round(255 * (f[i] - lo) / (hi - lo)); }); for (let i = 3; i < d.length; i += 4) d[i] = 255;
  _bake = { a: mk(A, T), b: mk(B, T), n: mk(d, S, true), ms: performance.now() - t0 }; return _bake;
}

/* ---------------- shared uniforms ---------------- */
export const DU = {
  uLit: { value: new THREE.Color(1, 1, 1) }, uShade: { value: new THREE.Color(0.6, 0.6, 0.6) }, uSunV: { value: new THREE.Vector3(0, 0.7, 0.7) }, uUpV: { value: new THREE.Vector3(0, 1, 0) }, uTime: { value: 0 },
  uFogC: { value: new THREE.Color(0.7, 0.8, 0.9) }, uFogD: { value: 0 }, uAmb: { value: new THREE.Color(1, 1, 1) }, uShOn: { value: 0 }, uPx: { value: 600 },   /* pixels a unit covers at distance 1 */
};
const VVERT = AIR_GLSL.replace('uniform sampler2D tShadow, tShadowF;', '') + `
#ifndef LITE
#include <packing>
uniform sampler2D tShadow, tShadowF; uniform float uShOn;
float sunAt(vec3 p){ vec4 c = uAirM*vec4(p,1.); vec3 q = c.xyz/c.w; if (q.x > 0. && q.x < 1. && q.y > 0. && q.y < 1. && q.z < 1.) return step(q.z - 0.0012, unpackRGBAToDepth(textureLod(tShadow, q.xy, 0.)));
  if (uAirX.x > 0.) { c = uAirF*vec4(p,1.); q = c.xyz; if (q.x > 0. && q.x < 1. && q.y > 0. && q.y < 1. && q.z < 1.) return step(q.z - 0.0015, unpackRGBAToDepth(textureLod(tShadowF, q.xy, 0.))); } return 1.; }
#endif
attribute vec4 iA, iB, iC, iD;   /* A: place, diameter. B: colour, opacity. C: kind + shape (0..3)/8, angle, light that gets through the other puffs, ground height. D: age 0..1, heat, glow from a fire below, random */
uniform vec3 uSunV, uUpV, uFogC; uniform float uFogD, uTime;
varying vec2 vP, vR, vCell; varying vec4 vCol, vM, vS; varying vec3 vSd, vUd, vK, vAi; varying vec2 vH;
void main(){
  float kind = floor(iC.x), sh = floor(fract(iC.x)*8. + 0.5), rad = iA.w*0.5; vec2 p = position.xy; vP = p; vCol = iB;
  vec3 c = (viewMatrix*vec4(iA.xyz, 1.)).xyz; float cs = cos(iC.y), sn = sin(iC.y);
  vR = vec2(cs*p.x - sn*p.y, sn*p.x + cs*p.y); vCell = vec2(mod(sh, 2.), floor(sh*0.5)); vSd = vec3(cs*uSunV.x - sn*uSunV.y, sn*uSunV.x + cs*uSunV.y, uSunV.z); vUd = vec3(cs*uUpV.x - sn*uUpV.y, sn*uUpV.x + cs*uUpV.y, uUpV.z);
  vec3 v = c; if (kind > 1.5 && kind < 2.5) { v.xy += p*vec2(0.86, 1.05)*rad + uUpV.xy*rad*0.8; } else v.xy += p*rad;
  float lit = 1.;
#ifndef LITE
  if (uShOn > 0.5 && kind != 2. && kind < 3.5) { vec3 X = vec3(viewMatrix[0][0], viewMatrix[1][0], viewMatrix[2][0]), Y = vec3(viewMatrix[0][1], viewMatrix[1][1], viewMatrix[2][1]), w = iA.xyz + (X*p.x + Y*p.y)*rad*0.6; X *= rad*0.35; Y *= rad*0.35; lit = 0.25*(sunAt(w + X) + sunAt(w - X) + sunAt(w + Y) + sunAt(w - Y)); }
#endif
  float ph = max(dot(normalize(c), uSunV), 0.);
  vS = vec4(kind, lit*iC.z*(1. + 2.2*pow(ph, 7.)), 0.4 + 0.6*iC.z, iD.w); vM = vec4(-c.z, rad, iD.x, iD.y); vH = vec2(iA.y + p.y*rad*max(0., uUpV.y) - iC.w, iD.z);
  float fo = length(c)*uFogD, Tf = exp(-fo*fo); vK = vec3(Tf); vAi = uFogC*(1. - Tf);
#ifdef AIRY
  vec3 a0 = airMix(vec3(0.), c, false, 1.), a1 = airMix(vec3(1.), c, false, 1.) - a0; vK *= a1; vAi = vAi*a1 + a0;
#endif
  gl_Position = projectionMatrix*vec4(v, 1.);
}`;
const VFRAG = `
uniform sampler2D uLA, uLB, uN; uniform vec3 uLit, uShade; uniform float uTime, uPx;
#ifdef DEPTHY
uniform sampler2D tDepth; uniform vec2 uNF; uniform vec2 uRs;
float linZ(float d){ float e = 1.0 - d; return uNF.x*uNF.y/(uNF.y*e + uNF.x*d); }
#endif
varying vec2 vP, vR, vCell; varying vec4 vCol, vM, vS; varying vec3 vSd, vUd, vK, vAi; varying vec2 vH;
float six(vec4 a, vec4 b, vec3 d){ vec3 q = d*d; return (d.x > 0. ? a.r : a.g)*q.x + (d.y > 0. ? a.b : a.a)*q.y + (d.z > 0. ? b.r : b.g)*q.z; }
vec3 hot(float T){ vec3 c = mix(vec3(0.5, 0.03, 0.004), vec3(1., 0.24, 0.02), smoothstep(0.1, 0.42, T)); c = mix(c, vec3(1., 0.55, 0.12), smoothstep(0.4, 0.72, T)); c = mix(c, vec3(1., 0.86, 0.5), smoothstep(0.7, 1.05, T)); return c*(0.3*T + 5.2*T*T); }
void main(){
  float r2 = dot(vP, vP), al = vCol.a, kind = vS.x; if (r2 > 1.) discard;
#ifdef DEPTHY
  { float Zs = linZ(texelFetch(tDepth, ivec2(gl_FragCoord.xy*uRs), 0).r), h = vM.y*(kind > 1.5 && kind < 2.5 ? 0.3 : kind > 3.5 ? 0.5 : 0.85)*sqrt(1. - r2) + 0.02*vM.y, th = clamp((Zs - vM.x + h)/(2.*h), 0., 1.); if (th <= 0.) discard; al *= th*(2. - th); }   /* how much of the ball is free */
#endif
  if (kind > 3.5) { float k = 1. - r2, k2 = k*k, k8 = k2*k2*k2*k2; k = al*k2*(0.07 + 0.2*k2 + 0.73*k8*k2); gl_FragColor = vec4(vCol.rgb*vK*k, 0.); return; }   /* light in the air: flashes, halos */
  if (kind > 1.5 && kind < 2.5) {   /* a tongue of flame */
    float y = vP.y*0.5 + 0.5, t = uTime*0.9 + vS.w*13.; vec2 nq = vec2(vP.x*0.2 + vS.w*5.3, y*0.3 - t); float n = texture2D(uN, nq).g*0.62 + texture2D(uN, nq*vec2(2.3, 2.) + vec2(0.37, -t*0.7)).g*0.38 - 0.5, x = vP.x*1.05 + n*1.25*y + (texture2D(uN, vec2(vS.w*3.1, -t*0.35)).g - 0.5)*0.9*y;
    float w = (0.6 + 0.12*sin(vS.w*31.))*pow(max(1. - y, 0.), 0.8)*smoothstep(-0.02, 0.1, y), f = (w - abs(x))*2.2 + n*2.3*(0.3 + y) - vM.z*vM.z*1.1 + 0.05, k = smoothstep(0., 0.42, f)*al; if (k < 0.004) discard;
    float T = clamp(f*0.62 + 0.3 - 0.34*y + n*0.35, 0.1, 0.95)*vM.w; vec3 e = hot(T)*vCol.rgb*0.72; gl_FragColor = vec4((e*vK + vAi*0.4)*k, k*0.7); return; }
#ifdef DEPTHY
  al *= smoothstep(-0.5, 0.1, vH.x/vM.y);   /* the depth softens the foot */
#else
  al *= smoothstep(-0.05, 0.6, vH.x/vM.y);
#endif
  if (al < 0.004) discard;
  /* the detail: billows at three sizes eat the baked ball from outside in (wisps at the rim, folds inside) and lean toward the sun */
  vec2 nu = vR*0.42 + vS.w*vec2(3.7, 7.3) + vec2(0.05, 0.11)*vM.z; vec4 nn = texture2D(uN, nu);
#ifdef LITE
  float n = nn.r*0.7 + nn.b*0.3, rel = 0.; vec2 uv = (vCell + 0.5 + (vR + (nn.gb - 0.5)*0.16)*0.47)*0.5;
#else
  vec2 dl = vSd.xy*0.035; vec4 n1 = texture2D(uN, nu*2.9 - vec2(0.13, 0.07)*vM.z), m0 = texture2D(uN, nu + dl); float fine = clamp(vM.y*uPx/vM.x*0.006 - 0.2, 0., 1.), n2 = mix(0.5, texture2D(uN, nu*7.7 + 0.31).r, fine);   /* the finest one only where the puff is large on the screen */
  float n = nn.r*0.5 + n1.r*0.3 + n2*0.2, rel = (nn.r - m0.r)*0.8 + (n1.r - texture2D(uN, nu*2.9 - vec2(0.13, 0.07)*vM.z + dl*1.4).r)*0.5; vec2 uv = (vCell + 0.5 + (vR + (nn.gb - 0.5)*0.2 + (n1.gb - 0.5)*0.07)*0.46)*0.5;
#endif
  vec4 a = texture2D(uLA, uv), b = texture2D(uLB, uv); float d = b.b, rim = 1. - d, dn = smoothstep(0., mix(1.02, 1.12, vM.z), d*1.34 - (1. - n)*(0.35 + 1.25*rim + 0.5*vM.z)); dn *= smoothstep(1., 0.6, r2); al *= dn; if (al < 0.004) discard;
  float s = clamp(six(a, b, vSd)*1.18*(1. + rel*1.4) + rel*0.16, 0., 1.4), k = six(a, b, vUd)*0.92 + 0.1; s = mix(s, 1., (1. - dn)*0.35);
  vec3 L = uLit*s*vS.y + uShade*k*vS.z, col = vCol.rgb*L*(0.55 + 0.8*n);
  col += vec3(2.3, 0.72, 0.16)*vH.y*(0.12 + 0.88*(vUd.y > 0. ? a.a : a.b)*(0.4 + 0.6*b.r))*(vCol.rgb*0.7 + 0.1);   /* a fire under the smoke lights its belly */
  if (vM.w > 0.01) { float big = texture2D(uN, vR*0.17 + vS.w*vec2(5.1, 2.9) - vec2(0.03, 0.06)*vM.z).r, T = vM.w*(1.52 - 0.85*big - 0.75*(nn.r*0.5 + n*0.5) + 0.35*(1. - k) - 0.25*vP.y)*(0.5 + 0.55*d), q = smoothstep(0.08, 0.42, T); col = col*(1. - 0.85*q) + hot(clamp(T, 0., 1.2))*q; }   /* a fireball: hot in its folds, soot on its billows */
  gl_FragColor = vec4((col*vK + vAi)*al, al);
}`;
/* everything small and simple (sparks, embers, drops, leaves, flashes, halos): one draw inside the scene. iB.a the opacity, iD.x 1 = adds light, 0 = covers */
const SVERT = `attribute vec4 iA, iB; attribute float iE; varying vec2 vP; varying vec4 vCol; varying float vE; uniform vec3 uAmb;
void main(){ vP = position.xy; vE = iE; vCol = iB; if (iE < 0.5) vCol.rgb *= uAmb; vec4 c = viewMatrix*vec4(iA.xyz, 1.); c.xy += position.xy*iA.w*0.5; gl_Position = projectionMatrix*c; }`;
const SFRAG = `varying vec2 vP; varying vec4 vCol; varying float vE;
void main(){ float r2 = dot(vP, vP); if (r2 > 1.) discard; float k = 1. - r2; float a = vCol.a*(vE > 0.5 ? k*k*(0.35 + 0.65*k*k) : smoothstep(0., 1., k)); if (a < 0.003) discard; gl_FragColor = vec4(vCol.rgb*a, a*(1. - vE)); }`;

const VCAP = 1400, SCAP = 6000;
/* one geometry for each of the two draws, kept for the life of the page (a world that is torn down only frees its GPU copy) */
let _g = null;
function geos() {
  if (_g) return _g; const disc = () => { const g = new THREE.InstancedBufferGeometry(), k = 1 / Math.cos(Math.PI / 8), p = []; for (let i = 0; i < 8; i++) { const a = (i + 0.5) / 8 * Math.PI * 2; p.push(Math.cos(a) * k, Math.sin(a) * k, 0); } g.setAttribute('position', new THREE.Float32BufferAttribute(p, 3)); g.setIndex([0, 1, 2, 0, 2, 3, 0, 3, 4, 0, 4, 5, 0, 5, 6, 0, 6, 7]); g.instanceCount = 0; return g; };
  const at = (g, n, cap, s) => { const a = new THREE.InstancedBufferAttribute(new Float32Array(cap * s), s); a.setUsage(THREE.DynamicDrawUsage); g.setAttribute(n, a); return a; };
  const v = disc(), q = new THREE.InstancedBufferGeometry(); q.setAttribute('position', new THREE.Float32BufferAttribute([-1, -1, 0, 1, -1, 0, 1, 1, 0, -1, 1, 0], 3)); q.setIndex([0, 1, 2, 0, 2, 3]); q.instanceCount = 0;
  _g = { v, vA: ['iA', 'iB', 'iC', 'iD'].map((n) => at(v, n, VCAP, 4)), s: q, sA: [at(q, 'iA', SCAP, 4), at(q, 'iB', SCAP, 4), at(q, 'iE', SCAP, 1)] }; return _g;
}
const BL = { transparent: true, depthWrite: false, blending: THREE.CustomBlending, blendSrc: THREE.OneFactor, blendDst: THREE.OneMinusSrcAlphaFactor, blendEquation: THREE.AddEquation };
function volMat(post, lite) {
  const T = bake(), air = airUniforms(); const m = new THREE.ShaderMaterial({ defines: { ...(lite ? { LITE: 1 } : {}), ...(post ? { DEPTHY: 1, AIRY: 1 } : {}) }, uniforms: { ...DU, ...air, uLA: { value: T.a }, uLB: { value: T.b }, uN: { value: T.n }, ...(post ? { tDepth: { value: null }, uNF: { value: new THREE.Vector2(0.1, 1000) }, uRs: { value: new THREE.Vector2(2, 2) } } : {}) }, vertexShader: VVERT, fragmentShader: VFRAG, ...BL, depthTest: !post });
  m.air = air; return m;
}

/** the two draws of one FX: `small` always lives in the scene, `vol` only when there is no SmokePass */
export class PuffDraw {
  constructor(parent, mobile, lite) {
    const g = geos(); this.mobile = mobile; this.lite = lite; this.n = 0; this.ns = 0; this.area = 0; this.areaRaw = 0; this.keep = 1; this.fire = false; this.fr = 0; this.cap = mobile ? 500 : VCAP; this.scap = mobile ? 2500 : SCAP; this.budgetMul = 1;
    this.small = new THREE.Mesh(g.s, new THREE.ShaderMaterial({ uniforms: { uAmb: DU.uAmb }, vertexShader: SVERT, fragmentShader: SFRAG, ...BL })); this.vol = new THREE.Mesh(g.v, volMat(false, lite)); this.small.renderOrder = 5.1; this.vol.renderOrder = 5;
    for (const m of [this.small, this.vol]) { m.frustumCulled = false; m.castShadow = m.receiveShadow = false; m.visible = false; m.matrixAutoUpdate = false; parent.add(m); }
    const C = 9000; this.pi = new Int32Array(C); this.pp = new Uint8Array(C); this.key = new Uint16Array(C); this.al = new Float32Array(C); this.ar = new Float32Array(C); this.ord = new Int32Array(C); this.cnt = new Int32Array(1025); this.C = C; this.bb = new Float32Array(4);   /* the part of the view the puffs cover, 0..1 */
  }
  /** screens of overdraw the puffs may cost */
  budget(q) { return (this.lite ? (this.mobile ? 2 : 2.6) : q === 'high' ? 9 : 6) * this.budgetMul; }
  /** collect, fade, cap, sort and write. pools: [norm, sm, add]; o: { cam, hero, post, H (view height px), quality, sun } */
  frame(pools, o) {
    const g = geos(), cam = o.cam, e = cam.matrixWorldInverse.elements, pr = cam.projectionMatrix.elements, ty = 1 / pr[5], tx = 1 / pr[0], sa = g.sA[0].array, sb = g.sA[1].array, se = g.sA[2].array, hero = o.hero, near = cam.near; let n = 0, s = 0, fire = false; const pi = this.pi, pp = this.pp, key = this.key, al = this.al, ar = this.ar;
    let hx = 0, hy = 0, hz = -1, hR = 0.01; if (hero) { const x = hero.x, y = hero.y + hero.R, z = hero.z; hR = hero.R; hx = e[0] * x + e[4] * y + e[8] * z + e[12]; hy = e[1] * x + e[5] * y + e[9] * z + e[13]; hz = -(e[2] * x + e[6] * y + e[10] * z + e[14]); }
    const zn = Math.max(near, 0.02 * hR), lk = 1023 / Math.log(4e4 / zn), sst = (a, b, v) => { v = (v - a) / (b - a); return v <= 0 ? 0 : v >= 1 ? 1 : v * v * (3 - 2 * v); };
    let sum = 0; const bb = this.bb; bb[0] = bb[1] = 1; bb[2] = bb[3] = 0;
    for (let p = 0; p < 3; p++) {
      const P = pools[p], pos = P.pos, size = P.size, col = P.col, gd = P.gd, life = P.life, cap = P.cap;
      for (let i = 0; i < cap; i++) {
        if (life[i] <= 0) continue; const sz = size[i], a0 = col[i * 4 + 3]; if (!(sz > 0) || a0 < 0.004) continue; const x = pos[i * 3], y = pos[i * 3 + 1], z = pos[i * 3 + 2], dz = -(e[2] * x + e[6] * y + e[10] * z + e[14]), r = sz * 0.5; if (dz < near * 0.5 - (gd[i * 3 + 1] ? 0 : 0) || dz > 4e4) continue;
        const vx = e[0] * x + e[4] * y + e[8] * z + e[12], vy = e[1] * x + e[5] * y + e[9] * z + e[13], w = dz * tx, h = dz * ty, k = gd[i * 3 + 1]; if (Math.abs(vx) > w + r * 1.1 || Math.abs(vy) > h + r * 1.9) continue;
        if (k < 0.5) { if (s >= this.scap) continue; const q = s * 4; sa[q] = x; sa[q + 1] = y; sa[q + 2] = z; sa[q + 3] = Math.min(sz, dz * ty * 3); sb[q] = col[i * 4]; sb[q + 1] = col[i * 4 + 1]; sb[q + 2] = col[i * 4 + 2]; sb[q + 3] = a0; se[s++] = p === 2 ? 1 : 0; continue; }
        if (n >= this.C) continue; let a = Math.min(1, a0);
        if (k < 3.5) a *= sst(0.3, 1.15, dz / (r * (k > 1.5 && k < 2.5 ? 0.5 : 1) + 2.2 * hR));   /* never a wall of dust right at the lens: puffs melt away before the camera is inside them */
        if (k < 3.5 && hz > 0 && dz < hz + hR) { const f = hz / dz, d = Math.hypot(vx * f - hx, vy * f - hy), rr = hR * 1.5 + 0.35 * sz * f; a *= 0.12 + 0.88 * sst(rr * 0.55, rr * 1.25, d); }   /* ... and the hero is never lost behind one */
        if (a < 0.006) continue; const x0 = Math.max(-w, vx - r), x1 = Math.min(w, vx + r), y0 = Math.max(-h, vy - r), y1 = Math.min(h, vy + r); if (x1 <= x0 || y1 <= y0) continue; const A = (x1 - x0) * (y1 - y0) / (4 * w * h) * (k > 1.5 && k < 2.5 ? 0.6 : 0.8);
        pi[n] = i; pp[n] = p; al[n] = a; ar[n] = A; key[n] = Math.max(0, Math.min(1023, 1023 - Math.log(Math.max(dz, zn) / zn) * lk)); sum += A; n++; if (k > 1.5) fire = true;
        const l = (vx - r * 1.15) / w * 0.5 + 0.5, R = (vx + r * 1.15) / w * 0.5 + 0.5, lo = (vy - r * 1.3) / h * 0.5 + 0.5, up = (vy + r * 2.1) / h * 0.5 + 0.5; if (l < bb[0]) bb[0] = l; if (R > bb[2]) bb[2] = R; if (lo < bb[1]) bb[1] = lo; if (up > bb[3]) bb[3] = up;
      }
    }
    /* the cap: `keep` = the part of the puffs that stays, chosen by each puff's own random number, so no puff ever flickers in and out */
    const B = this.budget(o.quality); let want = sum > B ? B / sum : 1; if (n * want > this.cap) want = this.cap / n * 0.97; this.keep = want < this.keep ? Math.max(want, this.keep - 0.12) : this.keep + (want - this.keep) * 0.06; let kp = Math.min(this.keep, sum > B * 1.3 ? want * 1.15 : 1); this.areaRaw = sum;
    if (kp < 0.995) for (let t = 0; t < 2; t++) { let A = 0; for (let q = 0; q < n; q++) if (kp * 1.12 > pools[pp[q]].gd[pi[q] * 3 + 2]) A += ar[q]; if (A <= B * 1.08) break; kp *= B / A; }   /* a few huge ones may have drawn lucky numbers: count, and trim */
    const cnt = this.cnt, ord = this.ord; cnt.fill(0); let m = 0, area = 0; const dens = kp < 0.995 ? 1 / Math.max(0.25, kp) : 1;
    for (let q = 0; q < n; q++) { if (kp < 0.995) { const u = pools[pp[q]].gd[pi[q] * 3 + 2], w = (kp * 1.12 - u) * 9; if (w <= 0) { al[q] = 0; continue; } al[q] = (1 - Math.pow(1 - Math.min(0.97, al[q]), dens)) * Math.min(1, w); } cnt[key[q] + 1]++; area += ar[q]; m++; }
    for (let q = 1; q <= 1024; q++) cnt[q] += cnt[q - 1]; for (let q = 0; q < n; q++) if (al[q] > 0) ord[cnt[key[q]]++] = q;
    const over = Math.max(0, m - this.cap); this.area = area; const vA = g.vA[0].array, vB = g.vA[1].array, vC = g.vA[2].array, vD = g.vA[3].array; let c = 0;
    for (let j = over; j < m; j++, c++) { const q = ord[j], P = pools[pp[q]], i = pi[q], u = c * 4, b = i * 4, t = i * 3;
      vA[u] = P.pos[t]; vA[u + 1] = P.pos[t + 1]; vA[u + 2] = P.pos[t + 2]; vA[u + 3] = P.size[i]; vB[u] = P.col[b]; vB[u + 1] = P.col[b + 1]; vB[u + 2] = P.col[b + 2]; vB[u + 3] = al[q];
      const rn = P.gd[t + 2]; vC[u] = P.gd[t + 1] + ((rn * 4) | 0) / 8; vC[u + 1] = P.ang[i]; vC[u + 2] = Math.max(0.06, P.shade[i]); vC[u + 3] = P.gd[t]; vD[u] = 1 - P.life[i] / P.max[i]; vD[u + 1] = P.heat[i]; vD[u + 2] = P.glow[i]; vD[u + 3] = rn; }
    this.n = c; this.ns = s; this.fire = fire; this.nk = n; g.v.instanceCount = c; g.s.instanceCount = s; this.small.visible = s > 0; this.vol.visible = c > 0 && !o.post;
    if (c) for (const q of g.vA) { q.clearUpdateRanges(); q.addUpdateRange(0, c * 4); q.needsUpdate = true; } if (s) for (const q of g.sA) { q.clearUpdateRanges(); q.addUpdateRange(0, s * q.itemSize); q.needsUpdate = true; }
    if (o.sun && !this.lite) this.selfShade(pools, o.sun, n);
  }
  /** puffs shade each other: for a sixth of them a frame, how much smoke stands between each one and the sun */
  selfShade(pools, S, n) {
    const pi = this.pi, pp = this.pp, al = this.al, st = n > 480 ? Math.ceil(n / 480) : 1, off = this.fr++ % 6; if (this.fr > 6e5) this.fr = 0;
    for (let q = off; q < n; q += 6) { const P = pools[pp[q]], i = pi[q], t = i * 3; if (P.gd[t + 1] === 2 || P.gd[t + 1] === 4) continue; const x = P.pos[t], y = P.pos[t + 1], z = P.pos[t + 2], r0 = P.size[i] * 0.5; let o = 0;
      for (let j = off % st; j < n; j += st) { const Q = pools[pp[j]], k = pi[j], v = k * 3, dx = Q.pos[v] - x, dy = Q.pos[v + 1] - y, dz = Q.pos[v + 2] - z, tt = dx * S.x + dy * S.y + dz * S.z; if (tt <= 0 || Q.gd[v + 1] === 2 || Q.gd[v + 1] === 4) continue; const r = Q.size[k] * 0.42 + r0 * 0.35, p2 = dx * dx + dy * dy + dz * dz - tt * tt; if (p2 >= r * r) continue; o += Math.min(0.8, Q.col[k * 4 + 3]) * (1 - p2 / (r * r)) * Math.min(1, tt / (0.6 * r)); }
      const w = Math.exp(-0.62 * o * st); P.shade[i] += (w - P.shade[i]) * (P.shade[i] === 1 ? 1 : 0.4); }
  }
}

/* ---------------- the pass ---------------- */
const FV = 'varying vec2 vUv; void main(){ vUv = uv; gl_Position = vec4(position.xy, 0.0, 1.0); }';
const COMP = `uniform sampler2D tS; varying vec2 vUv;
#ifdef EDGES
uniform sampler2D tDepth; uniform vec2 uNF, uHalf, uRs;
float linZ(float d){ float e = 1.0 - d; return uNF.x*uNF.y/(uNF.y*e + uNF.x*d); }
${HEAT_GLSL}
#endif
void main(){ vec4 c = texture2D(tS, vUv);
#ifdef EDGES
  /* where the depth jumps (the hero in front of a cloud) take the half-size texels that lie on the same side of the edge */
  ivec2 fp = ivec2(gl_FragCoord.xy); vec2 hc = gl_FragCoord.xy/uRs - 0.5; ivec2 b = ivec2(floor(hc)); vec2 f = hc - vec2(b); ivec2 mx = ivec2(uHalf) - 1; float Z = linZ(texelFetch(tDepth, fp, 0).r), ws = 0., dm = 0., best = 1e9; vec4 s = vec4(0.), sb = c;
  vec3 ho = uHn > 0 ? heatOf(vUv, Z) : vec3(0.); bool hot2 = abs(ho.x) + abs(ho.y) > 1e-5; if (c.a + c.r + c.g < 0.002 && !hot2) discard;
  for (int j = 0; j < 4; j++) { ivec2 o = ivec2(j & 1, j >> 1), q = clamp(b + o, ivec2(0), mx); float z = linZ(texelFetch(tDepth, ivec2((vec2(q) + 0.5)*uRs), 0).r), t = abs(z - Z)/Z; float w = (o.x == 1 ? f.x : 1. - f.x)*(o.y == 1 ? f.y : 1. - f.y)*exp(-t*t*300.) + 1e-6; vec4 v = texelFetch(tS, q, 0); s += v*w; ws += w; dm = max(dm, t); if (t < best) { best = t; sb = v; } }
  if (dm > 0.03) c = ws > 0.02 ? s/ws : sb;
  if (hot2) { vec2 q = vUv + ho.xy; if (linZ(texture2D(tDepth, q).r) > ho.z) { c.rgb += (1. - c.a)*clamp(texture2D(tW, q).rgb - texture2D(tW, vUv).rgb, -1.5, 1.5); if (!any(isnan(c)) && !any(isinf(c))) { gl_FragColor = c; return; } } }   /* HEAT: what lies behind hot air is seen a little beside its place */
#endif
  if (any(isnan(c)) || any(isinf(c)) || c.a + c.r + c.g < 0.002) discard; gl_FragColor = c; }`;
const cut = (t, a, b, c, d, k, l) => { t.scissor.set(Math.floor(a * k), Math.floor(b * l), Math.ceil((c - a) * k), Math.ceil((d - b) * l)); t.scissorTest = true; }, whole = (t) => { t.scissorTest = false; t.scissor.set(0, 0, t.width, t.height); };
export class SmokePass extends Pass {
  constructor(game) {
    super(); this.G = game; this.needsSwap = false; this.failed = false; this.k = 0.5; const g = geos();
    this.rt = new THREE.WebGLRenderTarget(4, 4, { type: THREE.HalfFloatType, depthBuffer: false, stencilBuffer: false, generateMipmaps: false }); this.scene = new THREE.Scene(); this.mat = volMat(true, false); this.mesh = new THREE.Mesh(g.v, this.mat); this.mesh.frustumCulled = false; this.mesh.matrixAutoUpdate = false; this.scene.add(this.mesh); this.scene.matrixWorldAutoUpdate = false;
    const u = { tS: { value: this.rt.texture }, tDepth: { value: null }, uNF: this.mat.uniforms.uNF, uRs: this.mat.uniforms.uRs, uHalf: { value: new THREE.Vector2(4, 4) }, ...heatUniforms() }, mk = (E) => new THREE.ShaderMaterial({ vertexShader: FV, fragmentShader: COMP, defines: E ? { EDGES: 1 } : {}, uniforms: E ? u : { tS: u.tS }, ...BL, depthTest: false });
    this.c1 = mk(true); this.c2 = mk(false); this.u = u; this.quad = new FullScreenQuad(this.c1); this._cc = new THREE.Color();
    /* all three programs are made here, with the targets they are used with: nothing is compiled in play */
    try { const r = game.renderer, prev = r.getRenderTarget(), sc = new THREE.Scene(); for (const m of [this.c1, this.c2]) { const q = new THREE.Mesh(this.quad._mesh.geometry, m); q.frustumCulled = false; sc.add(q); } r.setRenderTarget(this.rt); try { r.compile(this.scene, game.camera); r.compile(sc, game.camera); } finally { r.setRenderTarget(prev); } } catch (e) { /* the first frame does it */ }
  }
  get ready() { const a = this.G.ao; return !this.failed && this.enabled && !!a && a.enabled && !a.failed; }
  render(r, write, read) {
    const fx = this.G.fx, D = fx && fx.draw, ao = this.G.ao; if (!D || !D.n || D.vol.visible || !ao || !ao.didSwap || !write.depthTexture) return;
    const W = read.width, H = read.height, w = Math.max(1, Math.ceil(W * this.k)), h = Math.max(1, Math.ceil(H * this.k)), rt = this.rt, m = this.mat.uniforms, cam = this.G.camera, ac = r.autoClear; if (rt.width !== w || rt.height !== h) rt.setSize(w, h);
    m.tDepth.value = write.depthTexture; m.uNF.value.set(cam.near, cam.far); m.uRs.value.set(W / w, H / h); setAir(this.mat.air, this.G.world, cam, this.G.player ? this.G.player.R : 1); m.uShOn.value = m.tShadow.value && m.uAir.value.x > 0 ? 1 : 0;
    const b = D.bb, x0 = Math.max(0, Math.floor(b[0] * w) - 4), y0 = Math.max(0, Math.floor(b[1] * h) - 4), x1 = Math.min(w, Math.ceil(b[2] * w) + 4), y1 = Math.min(h, Math.ceil(b[3] * h) + 4); if (x1 <= x0 || y1 <= y0) return;   /* only the part of the picture that has smoke in it is touched */
    cut(rt, x0, y0, x1, y1, 1, 1); r.getClearColor(this._cc); const ca = r.getClearAlpha(); r.autoClear = false; r.setRenderTarget(rt); r.setClearColor(0, 0); r.clear(true, false, false); r.render(this.scene, cam); r.setClearColor(this._cc, ca);
    const i0 = x0 > 0 ? x0 + 2 : 0, j0 = y0 > 0 ? y0 + 2 : 0, i1 = x1 < w ? x1 - 2 : w, j1 = y1 < h ? y1 - 2 : h; if (i1 <= i0 || j1 <= j0) { r.autoClear = ac; r.setRenderTarget(read); return; }   /* a little smaller than what was cleared: its filter never reads old texels */
    this.u.tDepth.value = write.depthTexture; this.u.uHalf.value.set(w, h); heatSpots(this.G, cam, this.u, b, write.texture); this.quad.material = this.c1; if (!this.renderToScreen) cut(read, i0, j0, i1, j1, W / w, H / h); r.setRenderTarget(this.renderToScreen ? null : read); this.quad.render(r); whole(read);
    if (D.fire && this.G.bloom) { this.quad.material = this.c2; cut(write, i0, j0, i1, j1, W / w, H / h); r.setRenderTarget(write); this.quad.render(r); whole(write); }   /* the bloom reads the picture before the AO: fire has to glow there too */
    r.autoClear = ac;
  }
  dispose() { this.rt.dispose(); this.mat.dispose(); this.c1.dispose(); this.c2.dispose(); this.quad.dispose(); }
}
