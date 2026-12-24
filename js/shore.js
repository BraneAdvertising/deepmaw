// THE SEA SEEN FROM THE BEACH (first island only, while the hero is small: weight uSh, 1 up to R 26, 0 from R 52; the bigger sea worlds never use this file).
//  * SURF: one description of the breaking waves, written twice, in GLSL (SURF_GLSL) and in JS (Shore.at / Shore.eta), from the same table of numbers, so the drawn surface, the light on it and a
//    floating body agree. Waves are counted: wave j reaches the point s metres off the shore when t + tau(s) + psi(l) = j * T, where tau is the time a wave needs from there to the
//    beach over this sea floor (slower and closer together as it gets shallow), and psi moves its arrival a little along the shore (l), so fronts follow the coast and are never ruler lines.
//    Every wave has its own height, higher and lower in places, in sets. It steepens, leans over, breaks where it is about 0.8 of the depth, runs in as a bore, climbs the sand as a thin sheet with
//    a lobed front and drains back. All of it is a function of time: nothing is stored, a restart leaves nothing behind.
//  * PATCH: a fan of fine vertices in front of the camera (rings close together near the lens) that carries the shape. Inside its outline the coarse sheets of js/world.js draw nothing. It is as low as
//    they are at its rim, so there is no seam. It lies on the sand as well and draws the wet, mirroring sand, the thin sheet of water and the foam lines there.
//  * LIGHT (SEA_GLSL): ripples come from one tile of random waves (slopes in it, with their squares, so that what a pixel cannot resolve becomes roughness instead of shimmer), the sky from a small cube
//    picture of the game's own sky, the sun from the slopes that throw it at the lens. Foam is a tile of webs and bubbles cut at a level: less foam means bigger holes, thinner threads, then flecks.
// No THREE lights, no passes except the small sky cube (now and then), no allocation per frame. Everything is compiled with the world.
import * as THREE from 'three';
import { RNG, TAU, clamp, smoothstep } from './util.js';

const G = 9.81, FA = 0.0009, FB = 0.05;                  // the floor of js/world.js seaDepth: FB * s + FA * s * s
const D0 = 0.09, NT = 2048;                                // depth a wave still feels at the edge of the sand (m); width of the table
const K0 = 1 / Math.sqrt(G * FA), Q0 = 2 * Math.sqrt(FA * D0) + FB;
export const SHORE = { on: true, R0: 62, R1: 104, T: 5.6 };

// ------------------------------------------------------------------------------------------------ the two tiles (made once per session, small)
let TILES = null;
/** height in the ripple tile at (u, v), as the graphics card filters it (texel centres) */
function tileH(u, v) { const h = TILES && TILES.hh; if (!h) return 0; const N = 256, x = (u - Math.floor(u)) * N - 0.5, y = (v - Math.floor(v)) * N - 0.5, i = Math.floor(x), j = Math.floor(y), f = x - i, g = y - j, a = (i + N) % N, b = (i + 1) % N, c = ((j + N) % N) * N, d = ((j + 1) % N) * N; return (h[c + a] * (1 - f) + h[c + b] * f) * (1 - g) + (h[d + a] * (1 - f) + h[d + b] * f) * g; }
export function* tilesGen(lite) {
  if (TILES) return TILES;
  const rng = new RNG(90210), half = THREE.DataUtils.toHalfFloat;
  /* RIPPLES: a sum of random waves that fits the tile. r, g: slope; b: height (tile lengths, for slope 1); a: slope squared. Root mean square slope 1 */
  const N = 256, W = []; for (let i = 0; i < 64; i++) { const k = 2 + 30 * Math.pow(rng.next(), 1.6), a = (rng.next() + rng.next() + rng.next() - 1.5) * 1.5, kx = Math.round(Math.cos(a) * k), ky = Math.round(Math.sin(a) * k), m = Math.hypot(kx, ky); if (m < 1.5) continue; W.push([kx, ky, m, Math.pow(m, -0.35) * (0.6 + 0.8 * rng.next()), rng.range(0, TAU)]); }
  const sx = new Float32Array(N * N), sy = new Float32Array(N * N), hh = new Float32Array(N * N); let sum = 0;
  for (const [kx, ky, m, s, ph] of W) {
    const ax = s * kx / m, ay = s * ky / m, ah = s / (TAU * m), cd = Math.cos(TAU * kx / N), sd = Math.sin(TAU * kx / N);
    for (let j = 0; j < N; j++) { const p = ph + TAU * ky * j / N; let c = Math.cos(p), q = Math.sin(p); for (let i = 0; i < N; i++) { const o = j * N + i; hh[o] += ah * q; sx[o] += ax * c; sy[o] += ay * c; const c2 = c * cd - q * sd; q = q * cd + c * sd; c = c2; } }
    yield;
  }
  for (let o = 0; o < N * N; o++) sum += sx[o] * sx[o] + sy[o] * sy[o];
  const inv = 1 / Math.sqrt(sum / (N * N)), rd = new Uint16Array(N * N * 4); for (let o = 0; o < N * N; o++) { const x = sx[o] * inv, y = sy[o] * inv; rd[o * 4] = half(x); rd[o * 4 + 1] = half(y); rd[o * 4 + 2] = half(hh[o] * inv); rd[o * 4 + 3] = half(x * x + y * y); hh[o] *= inv; }
  yield;
  /* FOAM: r: web of bubble rafts (0..1, every value equally often: cut at 1 - c it covers the share c); g: single bubbles; b: patches; a: threads drawn out along y */
  const M = lite ? 256 : 512, raw = [new Float32Array(M * M), new Float32Array(M * M), new Float32Array(M * M), new Float32Array(M * M)];
  const cellsOf = (n) => { const p = new Float32Array(n * n * 2); for (let i = 0; i < p.length; i++) p[i] = rng.next(); return p; };
  const val = (n) => { const p = new Float32Array(n * n); for (let i = 0; i < p.length; i++) p[i] = rng.next(); return p; };
  const vn = (p, n, x, y) => { x = ((x % 1) + 1) % 1 * n; y = ((y % 1) + 1) % 1 * n; const i = x | 0, j = y | 0; let f = x - i, g = y - j; f = f * f * (3 - 2 * f); g = g * g * (3 - 2 * g); const i1 = (i + 1) % n, j1 = (j + 1) % n, a = p[(j % n) * n + (i % n)], b = p[(j % n) * n + i1], c = p[j1 * n + (i % n)], d = p[j1 * n + i1]; return (a + (b - a) * f) * (1 - g) + (c + (d - c) * f) * g; };
  const F = [0, 0]; const wor = (p, n, x, y) => { x = ((x % 1) + 1) % 1 * n; y = ((y % 1) + 1) % 1 * n; const i = x | 0, j = y | 0; let a = 9, b = 9; for (let v = -1; v <= 1; v++) for (let u = -1; u <= 1; u++) { const q = (((j + v + n) % n) * n + ((i + u + n) % n)) * 2, dx = i + u + p[q] - x, dy = j + v + p[q + 1] - y, d = dx * dx + dy * dy; if (d < a) { b = a; a = d; } else if (d < b) b = d; } F[0] = Math.sqrt(a); F[1] = Math.sqrt(b); };
  const c1 = cellsOf(9), c2 = cellsOf(23), c3 = cellsOf(58), c4 = cellsOf(100), v1 = val(4), v2 = val(9), v3 = val(21), v4 = val(47);
  for (let j = 0; j < M; j++) { for (let i = 0; i < M; i++) {
    const x = i / M, y = j / M, o = j * M + i, n1 = vn(v1, 4, x, y), n2 = vn(v2, 9, x + 0.3, y), n3 = vn(v3, 21, x, y + 0.1), wx = x + 0.05 * (n2 - 0.5) + 0.018 * (n3 - 0.5), wy = y + 0.05 * (vn(v2, 9, y + 0.7, x) - 0.5) + 0.018 * (vn(v3, 21, y + 0.4, x + 0.2) - 0.5);
    wor(c1, 9, wx, wy); const e1 = 1 - Math.min(1, (F[1] - F[0]) * 1.5); wor(c2, 23, wx, wy); const e2 = 1 - Math.min(1, (F[1] - F[0]) * 1.35); wor(c3, 58, wx, wy); const e3 = 1 - Math.min(1, (F[1] - F[0]) * 1.2);
    const blob = 0.55 * n1 + 0.3 * n2 + 0.15 * n3;
    raw[0][o] = e1 * e1 * 0.9 + e2 * (0.55 + 0.5 * (n2 - 0.5)) + 0.28 * e3 + 0.75 * (blob - 0.5);
    wor(c4, 100, x + 0.004 * n3, y); raw[1][o] = clamp(1.25 - 1.7 * F[0], 0, 1) * 0.75 + 0.25 * e3; raw[2][o] = blob + 0.1 * vn(v4, 47, x, y);
    const r1 = 1 - Math.abs(2 * vn(v3, 21, wx + 0.05 * n1, wy * 0.1905 /* 4 rows */) - 1), r2 = 1 - Math.abs(2 * vn(v4, 47, wx, wy * 0.2128 /* 10 rows */) - 1); raw[3][o] = r1 * r1 * 0.7 + r2 * r2 * 0.5 + 0.35 * e3 + 0.35 * n2; }
    if ((j & 7) === 7) yield; }
  const fd = new Uint8Array(M * M * 4), rank = (r, ch) => { let lo = 1e9, hi = -1e9; for (const v of r) { if (v < lo) lo = v; if (v > hi) hi = v; } const B = 4096, h = new Float64Array(B + 1), k = (B - 1) / (hi - lo || 1); for (const v of r) h[((v - lo) * k | 0) + 1]++; for (let i = 1; i <= B; i++) h[i] += h[i - 1]; for (let o = 0; o < r.length; o++) fd[o * 4 + ch] = Math.min(255, Math.round(255 * h[(r[o] - lo) * k | 0] / r.length)); };
  rank(raw[0], 0); yield; for (let o = 0; o < M * M; o++) fd[o * 4 + 1] = Math.round(255 * clamp(raw[1][o], 0, 1)); rank(raw[2], 2); yield; rank(raw[3], 3);
  const tex = (d, n, type) => { const t = new THREE.DataTexture(d, n, n, THREE.RGBAFormat, type); t.wrapS = t.wrapT = THREE.RepeatWrapping; t.magFilter = THREE.LinearFilter; t.minFilter = THREE.LinearMipmapLinearFilter; t.generateMipmaps = true; t.anisotropy = 1; t.colorSpace = THREE.NoColorSpace; t.needsUpdate = true; return t; };
  TILES = { hh, rip: tex(rd, N, THREE.HalfFloatType), foam: tex(fd, M, THREE.UnsignedByteType) }; return TILES;
}

// ------------------------------------------------------------------------------------------------ the waves, GLSL
/** THE SWELL OUT AT SEA: four trains of long waves a little apart in length and heading, so they beat against each other: groups of higher waves with calm water between. [length m, heading x, z, share].
 *  Small in fair weather, a real sea in a gale (swK). In front of the beach it hands over to the surf */
const SW2 = [[93, 0.92, 0.39, 0.40], [71, 0.62, 0.785, 0.30], [55, 0.995, -0.10, 0.22], [43, 0.31, 0.951, 0.15]].map(([l, x, z, a], i) => { const k = TAU / l, m = Math.hypot(x, z); return { x: x / m * k, z: z / m * k, a, w: 0.82 * Math.sqrt(9.81 * k), p: 1.7 * i }; });
const f6 = (v) => v.toFixed(6);
export const swK = (gale) => 0.13 + 1.55 * gale;
const SW_IN = 35, SW_OUT = 170;
export const SURF_GLSL = `
/* the light on foam: white throws back light of every colour, so it takes only part of the cast of a red sky; under storm clouds it is the brightest thing there is */
vec3 sfWhite(vec3 c, float gale){ return mix(vec3(dot(c, vec3(0.3, 0.55, 0.15))), c, 0.5 + 0.4*min(gale, 1.))*(1. + 0.5*min(gale, 1.)); }
/* height and slope of the long swell, for a height of 1 */
vec3 swell2(vec2 p){ vec3 o = vec3(0.); float f, s;
${SW2.map((w) => ` f = dot(p, vec2(${f6(w.x)}, ${f6(w.z)})) - uTime*${f6(w.w)} + ${f6(w.p)}; s = sin(f); o += ${f6(w.a)}*vec3(s + 0.32*s*s - 0.16, (1. + 0.64*s)*cos(f)*vec2(${f6(w.x)}, ${f6(w.z)}));`).join('\n')} return o; }
float swIn(float s){ return smoothstep(${SW_IN}., ${SW_OUT}., s); }
uniform highp sampler2D uSfT; uniform sampler2D uSfW; uniform vec4 uSfA, uSfB; uniform float uSfC;   // table; A: height of the surf (m), period (s), noise cells round the island (60 m), weight of the shore look; B: noise cells (17 m), (7 m), (1.9 m), gale
vec4 sfTb(int i){ return texelFetch(uSfT, ivec2(i & ${NT - 1}, 1), 0); }
float sfN(float l, float n, int o){ float x = fract(l)*n, i = floor(x), f = x - i; f = f*f*(3.-2.*f); int a = int(i), m = int(n); return mix(sfTb(a + o).x, sfTb((a + 1 >= m ? 0 : a + 1) + o).x, f); }
struct Coast { float s, l, w; vec2 n; };   // metres off the shore (inland: negative), place along it (0..1), share of surf (0 at quays), direction out to sea
Coast coastAt(vec2 p){ float r = length(p), f = (atan(p.y, p.x)*${(1 / TAU).toFixed(12)} + 0.5)*${(NT - 1).toFixed(1)}, k = floor(f); int i = int(k); f -= k;
  vec4 a = texelFetch(uSfT, ivec2(i, 0), 0), b = texelFetch(uSfT, ivec2(min(i + 1, ${NT - 1}), 0), 0), c = mix(a, b, f); vec2 e = p/max(r, 1e-3); float g = c.y/max(r, 1.), q = 1./sqrt(1. + g*g);
  Coast C; C.s = (r - c.x)*q; C.l = c.z; C.w = c.w; C.n = (e - g*vec2(-e.y, e.x))*q; return C; }
float sfTau(float s){ return s <= 0. ? s*${(1 / Math.sqrt(G * D0)).toFixed(6)} : ${K0.toFixed(6)}*log((2.*sqrt(${FA}*(${FA}*s*s + ${FB}*s + ${D0})) + ${(2 * FA).toFixed(6)}*s + ${FB})/${Q0.toFixed(8)}); }
float sfPsi(float l){ return 3.2*(sfN(l, uSfA.z, 11) - 0.5) + 1.1*(sfN(l, uSfB.x, 503) - 0.5); }
float sfWarp(float q){ return q + 0.9*sin(q*0.231) + 0.55*sin(q*0.377 + 1.3); }
float sfWarpD(float q){ return 1. + 0.2079*cos(q*0.231) + 0.20735*cos(q*0.377 + 1.3); }
/* what belongs to wave j at place l, from the table Shore.fill keeps: x: its height (1: average), y: how much it plunges (0: it spills), z: how far it runs up, w: how much lace it leaves. One look instead of a dozen */
vec4 sfWv(float j, float l){ return textureLod(uSfW, vec2(l*uSfC, (mod(j, 16.) + 0.5)/16.), 0.); }
struct Surf { float u, j, x, H, k, br, P, eta, dEta, pl, Ps; };   // phase, nearest crest, distance from it in periods (behind: +), height, height over depth limit, broken share, profile, surface, its slope out to sea
Surf surfQ(float s, float l, float w, float q){
  Surf S; S.u = sfWarp(q)/uSfA.y; S.j = floor(S.u + 0.5); S.x = S.u - S.j;
  float d = max(${FA}*s*s + ${FB}*s, 0.) + ${D0}; if (s > 190. || w <= 0.) { S.H = S.k = S.br = S.P = S.eta = S.dEta = S.pl = S.Ps = 0.; return S; }
  vec4 wv = sfWv(S.j, l); float dp = pow(2./d, 0.22), H = uSfA.x*wv.x*w*dp*(1. - smoothstep(80., 185., s));
  float lim = 0.8*d + 0.1*H; S.k = H/lim; float pf = wv.y; S.br = smoothstep(0.82 + 0.24*pf, 1.12 + 0.22*pf, S.k)*smoothstep(-0.4, 0.5, s); S.H = H*lim/pow(H*H*H + lim*lim*lim + 1e-9, 0.3333) * smoothstep(-0.7, 0.5, s);
  float wf = mix(mix(0.44, 0.17, smoothstep(0.15, 0.85, S.k)), 0.075, S.br), wb = 0.48, a = S.x < 0. ? clamp(-S.x/wf, 0., 1.) : clamp(S.x/wb, 0., 1.);
  float c = 0.5 + 0.5*cos(3.14159265*a), sn = -1.57079633*sin(3.14159265*a), e = S.x < 0. ? 1.15 : mix(1.9, 1.25, S.br);
  float pc = pow(max(c, 1e-5), e - 1.); S.P = c*pc; float dP = e*pc*sn*(S.x < 0. ? -1./wf : 1./wb);
  float Hb = 0.85*uSfA.x*w*dp*(1. - smoothstep(80., 185., s)), lb = 0.8*d;   /* the trough is as deep as the sets are high on average: no step where one wave ends and the next begins */
  S.eta = S.H*S.P - 0.26*Hb*lb/sqrt(Hb*Hb + lb*lb)*smoothstep(-0.7, 0.5, s); S.Ps = dP*sfWarpD(q)/(uSfA.y*sqrt(${G}*d)); S.dEta = S.H*S.Ps;
  S.pl = pf*smoothstep(0.80, 0.98, S.k)*(1. - smoothstep(1.16, 1.34, S.k))*smoothstep(0.2, 1.5, s);
#ifdef DM_MID
  S.pl = 0.;
#endif
  return S; }
Surf surfAt(float s, float l, float w){ return surfQ(s, l, w, uTime + sfTau(s) + sfPsi(l)); }
/* THE LIP: where a wave plunges, the top of its profile is thrown forward (x: towards the shore, m) and comes down (y); zw: how both change with the profile. Elsewhere the crest only leans */
vec4 lipAt(Surf S){ float a = 0.95*smoothstep(0.5, 1., S.k)*(1. - 0.55*S.br)*S.H, q = clamp((S.P - 0.55)/0.45, 0., 1.), f = smoothstep(0.84, 1.24, S.k), b = 1.15*S.pl*(0.35 + 0.65*f)*S.H, c = 0.82*S.pl*f*f*S.H;
  return vec4(a*S.P*S.P + b*q*q, -c*q*q*q, 2.*a*S.P + 2.*b*q/0.45, -3.*c*q*q/0.45); }
// THE WASH on the sand: how far the last waves have run up. x: where the water ends now (s, inland negative), y: how fresh (1 running up, 0 draining), z: depth of the sheet there, w: the wave
const float SF_UP = 2.0, SF_DN = 4.4;
float sfReach(vec4 wv, float w){ float X = 5.4*(0.35 + 0.65*smoothstep(0.3, 1., w))*pow(uSfA.x*wv.x*w + 1e-4, 0.8)*wv.z; return X/(1. + X/13.); }
float sfRun(float a){ return a < SF_UP ? 1. - (1. - a/SF_UP)*(1. - a/SF_UP) : 1. - 1.3*pow(max((a - SF_UP)/SF_DN, 0.), 1.6); }
float sfU0(float l){ return sfWarp(uTime + sfPsi(l))/uSfA.y; }
vec4 washAt(float l, float w, float u){ float j = floor(u); vec4 o = vec4(1e3, 0., 0., j);
  for (int i = 0; i < 2; i++) { float jj = j - float(i), a = (u - jj)*uSfA.y; if (a < 0. || a > 9.) continue; float X = sfReach(sfWv(jj, l), w), p = max(sfRun(a), -0.45), sf = -X*p; if (sf < o.x) { float up = 1. - smoothstep(0.4, SF_UP + 1.2, a); o = vec4(sf, up, uSfA.x*(0.025 + 0.1*up), jj); } }
  return o; }
`;

// ------------------------------------------------------------------------------------------------ the fan in front of the camera, vertex side
export const SHORE_VERT = `
uniform vec4 uPc, uPd; uniform highp sampler2D uHg; uniform vec4 uHgA; uniform sampler2D uRipT, uFoam; uniform float uTime, uAmp, uVA, uVB, uMix, uU; uniform vec3 uSunDir;
varying vec3 vWorld, vView, vSun; varying vec2 vP; varying float vGr; varying vec4 vC, vD, vE, vF; varying float vU;
#ifdef DM_MID
varying vec4 vG; varying vec3 vB, vL; uniform vec3 uShallow, uDeep, uSunCol, uSkyHor, uSkyTop; uniform float uNight, uFogDen, uGale;   /* vG: what comes through the water, haze, haze of the horizon, how far waves run up; vB: light of the water; vL: colour of foam */
#endif
   /* vC: metres off the shore, place along it, share of surf, phase; vD: phase at the shore, gusts, slope of the swell; vE: out to sea, height of the swell */
${SURF_GLSL}
float swell(vec2 p){ return sin(p.x*0.011+uTime*0.6)*0.32 + sin(p.y*0.017-uTime*0.5+p.x*0.004)*0.26 + sin((p.x+p.y)*0.031+uTime*0.9)*0.11; }
uniform float uPc2;
float sfGust(vec2 p){ return textureLod(uFoam, p/431. + vec2(uTime*0.0021, -uTime*0.0013), 2.).b*0.65 + 0.35*textureLod(uFoam, p.yx/149. - vec2(uTime*0.0052, 0.), 2.).b; }   /* gusts: patches of ruffled and of smoother water that wander over the sea */
float gr(vec2 p){ vec2 q = (p + uHgA.x)*uHgA.y; if (q.x < 0. || q.y < 0. || q.x >= uHgA.z - 1.001 || q.y >= uHgA.z - 1.001) return -60.; vec2 k = floor(q), f = q - k; ivec2 i = ivec2(k);   /* the drawn ground: the same two triangles per cell as World.buildTerrainGen */
  float b = texelFetch(uHg, i + ivec2(1, 0), 0).r, c = texelFetch(uHg, i + ivec2(0, 1), 0).r; if (f.x + f.y < 1.) { float a = texelFetch(uHg, i, 0).r; return a + (b - a)*f.x + (c - a)*f.y; } float d = texelFetch(uHg, i + ivec2(1), 0).r; return d + (c - d)*(1. - f.x) + (b - d)*(1. - f.y); }
void main(){
  float a = uPc.z + position.x*uPc.w, r = uPd.x*(exp(position.z*uPd.z) - 1.); vec2 p = uPc.xy + vec2(sin(a), cos(a))*r, sh = vec2(0.); vP = p; float g = gr(p), cell = (r + uPd.x)*uPd.w; vGr = g;
  Coast C = coastAt(p); float ef = 1. - smoothstep(0.72, 0.95, r/uPd.y), h = swell(p/uVA); if (uMix > 0.002) h = mix(h, swell(p/uVB), uMix); h *= uAmp*mix(1., smoothstep(0., 40., C.s), ef*uSfA.w); float psi = uTime + sfPsi(C.l), q0 = psi + sfTau(C.s); vec3 s2 = vec3(0.); { float si = swIn(C.s); if (si > 0.) { s2 = swell2(p); h += s2.x*si*uSfA.w*(0.13*ef + 1.55*uSfB.w)*(1. - smoothstep(600., 1800., r)); } }
  vC = vec4(C.s, C.l - floor(C.l - uPc2 + 0.5), C.w, q0); vD = vec4(psi, sfGust(p), s2.yz); vE = vec4(C.n, s2.x, 0.); float y = h;   /* the long swell is spent before it reaches the sand: there the surf is the sea */
  vF = vec4(0.); vU = sfWarp(q0)/uSfA.y;
  if (ef > 0. && C.s < 260.) {
    Surf S = surfQ(C.s, C.l, C.w, q0); vF = vec4(S.P, S.br, S.k, S.dEta); float e = ef*uSfA.w, dk = smoothstep(0., 3., -g);
    /* the wind's waves: the three longest layers of the ripple tile (sea.glsl uses the same), as far as this grid can carry them */
    vec2 q; float w = 0.;
    q = mat2(0.94, 0.34, -0.34, 0.94)*p/29. + vec2(-0.075, 0.02)*uTime; w += 29.*0.055*textureLod(uRipT, q, log2(cell*8.8)).b*smoothstep(0.2, 4., -g);
    q = mat2(0.7, -0.71, 0.71, 0.7)*p/8.7 + vec2(-0.13, -0.045)*uTime; w += 8.7*0.06*textureLod(uRipT, q, log2(cell*29.4)).b*smoothstep(0.1, 1.2, -g);
    q = mat2(0.5, 0.866, -0.866, 0.5)*p/2.3 + vec2(-0.24, 0.07)*uTime; w += 2.3*0.055*textureLod(uRipT, q, log2(cell*111.)).b*smoothstep(0.03, 0.3, -g);
    if (S.br > 0.01) { vec2 bq = vec2(C.l*uSfB.z*1.9, C.s) + S.j*7.3; w += S.br*S.H*S.P*(0.55*(textureLod(uFoam, bq/5.3 + vec2(0., uTime*0.03), log2(cell*97.)).b - 0.5) + 0.35*(textureLod(uFoam, bq.yx/1.7 + vec2(uTime*0.05, 0.), log2(cell*301.)).b - 0.5)); }   /* white water is lumpy */
    w *= 1. - smoothstep(200., 260., C.s); y += e*(S.eta + w*(1. + uSfB.w));
    vec4 lp = lipAt(S); sh = -C.n*lp.x*e; y += e*lp.y;
    float X = 1.3*uSfA.x + 1., film = 0.;
    if (C.s < 5. + 3.*X && C.w > 0.) { vec4 o = washAt(C.l, C.w, sfWarp(psi)/uSfA.y); float t = C.s - o.x; film = t > 0. ? o.z*(1. - exp(-t/(0.35*o.z + 0.12*uSfA.x + 0.02))) : 0.; }
    y = max(y, g + e*max(film, 0.6*S.H*S.P*step(0., C.s)));
  }
  if (g > y - 0.02 - 0.0025*r) y = g + 0.0025 + 0.0022*r;                                       // on the sand: just over the ground
  if (C.s < -(10. + 9.*uSfA.x)) y = g - 1.;                                                       // far inland: under it
#ifdef DM_MID
  { vec3 V = cameraPosition - vec3(p.x, y, p.y); float D = length(V), h0 = uSfA.x, day = 1. - uNight; V /= D; float dep = max(y - g, 0.), z = 1. - max(V.y, 0.), tb = vF.y*0.9 + 0.5*smoothstep(6., 0., C.s)*h0; z *= z;
    vec3 L = normalize(uSunDir), sE = uSunCol*(uNight > 0.5 ? 0.9 : 3.), am = mix(uSkyHor, uSkyTop, 0.45), lit = am*0.62 + sE*0.30*max(L.y, 0.12); const vec3 W = vec3(0.3, 0.55, 0.15);
    vec3 a1 = mix(uShallow, vec3(dot(uShallow, W)), 0.42)*0.55, a2 = mix(uDeep, vec3(dot(uDeep, W)), 0.28)*vec3(0.95, 1.05, 0.85), a3 = mix(uShallow, uDeep, 0.78); a3 = mix(a3, vec3(dot(a3, W)), 0.3)*vec3(0.75, 0.82, 0.68);
    vB = mix(mix(a1, a3, smoothstep(0.4, 5., dep)), a2, smoothstep(3., 20., dep)) + vec3(0.05, 0.035, 0.012)*tb*lit; float bk = max(dot(-V.xz, L.xz)/max(length(V.xz)*length(L.xz), 1e-3), 0.), th = smoothstep(0.25, 0.95, vF.x)*smoothstep(0.02, 0.35, abs(vF.w))*(1. - 0.75*vF.y);
    vB += mix(uShallow, vec3(0.25, 0.75, 0.55), 0.4)*(th*(0.14 + 0.6*bk*bk) + (0.13 + 1.55*uSfB.w)*swIn(C.s)*0.10*smoothstep(0.1, 1., s2.x)*(0.3 + 1.6*bk*bk))*day*dot(lit, vec3(0.4));
    vG = vec4(exp(-dep*(1.05 + 9.*z*z)*(0.5 + 1.1*tb)), 1. - exp(-pow(D*uFogDen, 2.)), 1. - exp(-pow(D/(4600. - 3300.*min(uGale, 1.)), 1.7)), 6.44*pow(h0*1.25 + 1e-4, 0.8)); vL = sfWhite(max((am*0.82 + sE*0.30*smoothstep(-0.2, 0.9, L.y)), mix(uSkyHor, uSkyTop, 0.9 - 0.75*min(uSfB.w, 1.)) /* clouds are as bright overhead as at the horizon */), uSfB.w)*(1. + 2.2*uNight*min(uSfB.w, 1.)); vE.w = sfWarp(psi)/uSfA.y;
    /* slopes that are smooth over a cell of the fan: the long swell and the longest ripple */
    vec4 q = textureLod(uRipT, mat2(0.94, 0.34, -0.34, 0.94)*p/29. + vec2(-0.075, 0.02)*uTime, max(log2(cell*8.8), 0.)); vD.zw = s2.yz*(0.13 + 1.55*uSfB.w)*swIn(C.s) + vec2(0.94*q.x + 0.34*q.y, -0.34*q.x + 0.94*q.y)*0.06*(1. + 0.55*uSfB.w)*smoothstep(0.05, 1.6, dep); }
#endif
  p += sh; vWorld = vec3(p.x, y, p.y); vView = cameraPosition - vWorld; vSun = uSunDir;
  gl_Position = projectionMatrix*viewMatrix*vec4(vWorld, 1.); }
`;

// ------------------------------------------------------------------------------------------------ light, foam and wet sand, fragment side (js/world.js puts it into the sea's shader)
export const SEA_GLSL = `
uniform sampler2D uFoam; uniform samplerCube uSkyC; uniform vec4 uPc, uPd; varying vec2 vP; varying float vGr;
#ifdef DM_FAN
varying vec4 vC, vD, vE, vF; varying float vU;
#endif
${SURF_GLSL}
float gL, fL;   // fL: the same for the foam tile (half as fine on phones); log2 of the size of a pixel on the water (m; the mean of its long and its short side). No anisotropic filter: it took two thirds of the time of the whole picture
/* e: 1 for the fan itself; the sheet round it begins a little inside (e < 1), or slivers of sky shine through the seam at a low lens */
bool inFan(vec2 p, float e){ vec2 d = p - uPc.xy; float r = length(d); if (r > uPd.y*0.985*e || uPd.y <= 0.) return false; float a = atan(d.x, d.y) - uPc.z; a -= 6.2831853*floor(a/6.2831853 + 0.5); return abs(a) < uPc.w*(0.98 + 0.015*e); }
vec2 gX, gY;
vec4 ripl(vec2 p, float tile, float lt, vec2 cs, vec2 v, float a){ float lod = gL + lt; if (lod > 7.) return vec4(0., 0., 0., a*a);   /* lt: log2(256 / tile). Too fine for this pixel: only roughness is left of it */
  vec4 t = textureLod(uRipT, vec2(cs.x*p.x + cs.y*p.y, -cs.y*p.x + cs.x*p.y)/tile + v*uTime, lod); vec2 s = t.xy; return vec4(vec2(cs.x*s.x - cs.y*s.y, cs.y*s.x + cs.x*s.y)*a, t.z*a*tile, max(t.w - dot(s, s), 0.)*a*a); }
/* foam cut at a level: c = share of the surface covered; q in metres, tile size k; returns cover, z: relief */
vec2 foamCut(vec2 q, float k, float c, float thr, vec4 mixv){ if (c <= 0.004) return vec2(0.); float lo = fL + 9. - log2(k); vec4 f = textureLod(uFoam, q/k, lo);
#ifdef DM_MID
  vec4 f2 = f.argb;
#else
  vec4 f2 = textureLod(uFoam, q.yx/(k*0.237) + 0.31, lo + 2.08);
#endif
  float px = exp2(gL)/k;
  float v = mix(f.r, f.a, thr)*0.72 + 0.28*f2.r + (f.b - 0.5)*0.22, w = 0.08 + 0.3*c*c + 0.9*smoothstep(0.004, 0.05, px); float cv = smoothstep(1. - c - w, 1. - c + w, v*(1. - w*0.5) + 0.02); return vec2(cv, mix(0.5, 0.55*f2.g + 0.45*f.r, 1. - smoothstep(0.003, 0.03, px))); }
vec3 skyAt(vec3 R, float sg){
#ifdef DM_MID
  return mix(uSkyHor, uSkyTop, sqrt(clamp(R.y, 0., 1.)));
#endif
  R.y = max(R.y, 0.015); return min(textureLod(uSkyC, R, clamp(log2(sg*150.), 0., 6.)).rgb, vec3(3.)); }
/* single facets: cells about 2.5 pixels wide lie on the water (the size goes in steps of two, two steps blended), each holds one facet with a slope of its own drawn from the unresolved roughness s2 and turning slowly;
   it flashes while that slope is the one that is needed. Far off many facets share a pixel: there the flash is weaker and wider, so the path stays a grain of light and does not boil */
float glLayer(vec2 p, float cell, vec2 zs, float s2, float px){ vec2 q = p/cell, id = floor(q), f = q - id - 0.5; vec3 h = fract(vec3(id.xyx)*vec3(0.1031, 0.1030, 0.0973)); h += dot(h, h.yzx + 33.33); h = fract((h.xxy + h.yzz)*h.zyx);
  float a = 6.2832*(h.x + uTime*(0.23 + 0.5*h.z)), r = sqrt(-2.*log(1. - 0.985*h.y))*sqrt(s2); vec2 g = r*vec2(cos(a), sin(a)) - zs; vec2 o = (h.xz - 0.5)*0.5; float d = length(f - o)*cell/px;
  return exp(-dot(g, g)/(0.10*s2 + 0.00008))*smoothstep(1.35, 0.35, d); }
float glints(vec2 p, vec2 zs, float s2, float fk){ float px = max(sqrt(length(gX)*length(gY)), 1e-4), lv = log2(px*2.4/0.004), l0 = floor(lv), f = lv - l0, c = 0.004*exp2(l0);
  float g = mix(glLayer(p, c, zs, s2, px), glLayer(p + 7.3, c*2., zs, s2, px), f); return g*min(26.*fk, 5.); }
/* th: height of the ground at this point (or -depth); tN, tF, tD: what bodies in the water do (slopes, foam, shade). Premultiplied result: rgb over what lies behind, a = how much of that is hidden */
vec4 shoreSea(vec3 V, float dist, float th, vec2 tN, float tF, float tD, vec2 bN, float bF){
  vec2 p = vP; float ar = max(abs(gX.x*gY.y - gX.y*gY.x), 1e-12); vec2 px = vec2(sqrt(ar)*1.5); gL = 0.5*log2(ar) + 0.25; fL = gL;
#ifdef DM_LITE
  fL -= 1.;
#endif
  float t = uTime, day = 1. - uNight;
#ifdef DM_FAN
  Coast C; C.s = vC.x; C.l = vC.y; C.w = vC.z; C.n = normalize(vE.xy); if (C.s < -(6. + 6.*uSfA.x)) discard; float ph0 = vD.x, phq = vC.w, gu = vD.y; vec3 s2w = vec3(vE.z, vD.zw);
#else
  Coast C = coastAt(p); float ph0 = uTime + sfPsi(C.l), phq = ph0 + sfTau(C.s), gu = 0.5; vec3 s2w = C.s > ${SW_IN}. ? swell2(p) : vec3(0.);
#endif
  vec3 L = normalize(vSun); float dep = max(vWorld.y - th, 0.); Surf S; bool near = C.s < 190. && C.w > 0.; 
#if defined(DM_FAN) && defined(DM_MID)
  S.eta = S.pl = S.Ps = S.H = 0.; S.u = vU; S.j = floor(vU + 0.5); S.x = vU - S.j; S.P = near ? vF.x : 0.; S.br = near ? vF.y : 0.; S.k = near ? vF.z : 0.; S.dEta = near ? vF.w : 0.; if (!near) S.x = 0.5;   /* the plain version: the shape comes from the vertices */
#else
  if (near) S = surfQ(C.s, C.l, C.w, phq); else { S.eta = S.dEta = S.H = S.P = S.br = S.k = 0.; S.x = 0.5; S.u = 0.; S.j = 0.; }
#endif

  float gale = uSfB.w, h0 = uSfA.x;
  // ---- the wash on the sand ----
  float X = 4.6*pow(h0*1.25 + 1e-4, 0.8)*1.4, film = 0., wetS = 0., fresh = 0., lineF = 0., edgeF = 0.; vec4 o = vec4(1e3, 0., 0., 0.); bool beach = near && C.s < X + 1.5; float dry = 0.;
  if (beach) {
    if (C.s < -X*1.35) discard;
    float u = sfWarp(ph0)/uSfA.y, j = floor(u); vec4 fz = textureLod(uFoam, p/0.83, fL + 9.27); float rag = (fz.b - 0.5)*0.10*(0.4 + h0);
    for (int i = 0; i < 4; i++) { float jj = j - float(i), a = (u - jj)*uSfA.y; vec4 wv = sfWv(jj, C.l); float Xr = sfReach(wv, C.w), run = a < SF_UP ? 1. - (1. - a/SF_UP)*(1. - a/SF_UP) : 1.; if (i < 2 && a < 9.) { float sf = -Xr*max(a < SF_UP ? run : 1. - 1.3*pow(max((a - SF_UP)/SF_DN, 0.), 1.6), -0.45); if (sf < o.x) { float up = 1. - smoothstep(0.4, SF_UP + 1.2, a); o = vec4(sf, up, wv.w, jj); } }
      float z = C.s + Xr + rag, cov = smoothstep(-0.03 - 0.25*px.x, 0.05 + px.x, C.s + Xr*run + rag); if (cov <= 0.) continue;
      float fall = a - SF_UP, left = SF_UP + SF_DN*pow(clamp((1. + C.s/max(Xr, 0.05))/1.3, 0., 1.), 0.625), ago = max(a - left, 0.); wetS = max(wetS, cov*exp(-ago/26.)); fresh = max(fresh, cov*exp(-ago/3.4));
      if (fall > 0.) { float wd = 0.03 + 0.09*h0, ln = exp(-(z - wd)*(z - wd)/(wd*wd*(0.35 + 1.2*fz.r))); lineF = max(lineF, ln*exp(-fall/7.)*(0.35 + 0.65*fz.b)); } }
    film = C.s > o.x ? 1. : 0.;
    /* near the edge of the still water the sand is never dry */
    wetS = max(wetS, 0.9*smoothstep(-0.75*X, 0.05*X, C.s)); fresh = max(fresh, 0.6*smoothstep(-0.12*X, 0.1*X, C.s));
    if (C.s > 0.) film = max(film, smoothstep(0.004, 0.02, dep)); float nb = S.x < 0. ? S.P*step(0., C.s) : 0.; film = max(film, step(0.05, nb));
    if (film < 0.5 && th > -0.6*h0 && C.s < 0.5*X) dry = 1.;
  }
  // ---- ripples ----
  float sh1 = smoothstep(0.05, 1.6, dep), sh2 = smoothstep(0.01, 0.35, dep), gk = 1. + 0.55*gale, gs = mix(0.45, 1.5, gu); vec4 R1 = vec4(0.);
#ifndef DM_MID
  R1 = ripl(p, 97., 1.4001, vec2(0.99, 0.12), vec2(-0.03, 0.006), 0.045*sh1*gk);
#endif
  vec4 R2 = ripl(p, 29., 3.1420, vec2(0.94, -0.34), vec2(-0.075, 0.02), 0.055*sh1*gk);
  vec4 R3 = ripl(p, 8.7, 4.8790, vec2(0.7, 0.71), vec2(-0.13, -0.045), 0.065*gs*mix(0.15, 1., sh2)*gk), R4 = ripl(p, 2.3, 6.7984, vec2(0.5, -0.866), vec2(-0.24, 0.07), 0.062*gs*mix(0.18, 1., sh2));
#ifndef DM_MID
  vec4 R5 = ripl(p, 0.61, 8.7131, vec2(0.86, 0.51), vec2(-0.33, -0.21), 0.066*gs*mix(0.25, 1., sh2)); if (px.x < 0.006) R5 += ripl(p, 0.173, 10.5312, vec2(0.21, 0.978), vec2(-0.52, 0.4), 0.05*gs*mix(0.4, 1., sh2)*smoothstep(0.006, 0.002, px.x));
#else
  vec4 R5 = vec4(0.);
#endif
  vec4 R = R1 + R2 + R3 + R4 + R5; float rough = 1. + 0.8*S.br*smoothstep(0.6, 0., abs(S.x));
  vec2 sl = R.xy*rough + tN*0.55 + bN; float vr = R.w*rough*rough + 0.0009;
  float si = swIn(C.s), swk = (0.13 + 1.55*gale)*si; sl += s2w.yz*swk*uSfA.w;
  
#ifdef DM_MID
  float dN = 0., dY = S.dEta;
#else
  vec4 lp = near ? lipAt(S) : vec4(0.); float dN = lp.z*S.Ps, dY = S.dEta + lp.w*S.Ps;
#endif
    /* the surface along the way out: (1 - dN, dY) */
  sl += C.n*dY*uSfA.w;
  if (dry > 0.) { vec4 g1 = textureLod(uFoam, p/0.31, fL + 10.69); sl = (g1.rb - 0.5)*0.05 + R4.xy*0.1 + tN*0.2; vr = 0.0008 + 0.02*(1. - fresh); }
  vec3 N = normalize(vec3(-sl.x, 1. - dN*uSfA.w, -sl.y)); if (dN > 1. && dot(N, V) < 0.) N = -N; /* the underside of a lip */ float nv = dot(N, V); if (nv < 0.04) { N = normalize(N + V*(0.04 - nv)); nv = 0.04; }
  float sg = sqrt(vr), F = 0.02 + 0.98*pow(max(1. - nv, 0.), 5.*exp(-2.69*sg))/(1. + 22.7*pow(sg, 1.5));
  vec3 Rf = reflect(-V, N); Rf.y = abs(Rf.y) + 0.6*vr/max(nv, 0.12); vec3 sky = skyAt(normalize(Rf), 2.*sg + 0.004);
  // ---- sun ----
  /* the slope that throws the sun at the lens (zs, measured from the slope this pixel has). What the ripple tiles resolve draws thin bright loops; what they do not is a crowd of small facets: one in a
     few of them is right at any moment, so most of the light comes as single glints (glints) and only a little as a soft sheen */
  vec3 sunE = uSunCol*(uNight > 0.5 ? 0.9 : 3.); vec3 Hv = normalize(V + L); vec2 zs = -Hv.xz/max(Hv.y, 0.05) - sl; float s2 = vr*0.5 + 0.00016, pd = exp(-dot(zs, zs)/(2.*s2))/(6.2832*s2), vh = max(dot(V, Hv), 0.);
  float fk = (0.02 + 0.98*pow(max(1. - vh, 0.), 5.))/(4.*Hv.y*Hv.y*Hv.y*Hv.y*max(nv, 0.12)), gm = dry > 0. ? 0. : smoothstep(0.0006, 0.004, vr); vec3 sun = uSunCol*(1. - exp(-(sunE.g/max(uSunCol.g, 1e-3))*pd*fk*0.30))*mix(2.6, 0.55, gm);
#ifdef DM_MID
  gm = 0.;
#endif
  if (gm > 0. && pd*fk > 0.004) sun += uSunCol*glints(p, zs, s2, fk)*gm;
  vec3 amb = mix(uSkyHor, uSkyTop, 0.45), lit = amb*0.62 + sunE*0.30*max(L.y, 0.12)*(0.65 + 0.35*clamp(dot(N, L)/max(L.y, 0.15), 0., 1.6));
  if (dry > 0.) {   // ---- wet sand: darker, a mirror while the film lasts, foam left at the high-water mark ----
    if (wetS < 0.01 && lineF < 0.01) discard;
    float gl = wetS*mix(0.12, 1., fresh), sf = F*gl; vec2 fl = foamCut(p, 0.9, clamp(lineF*0.85, 0., 0.9), 0., vec4(0.)); float fa = fl.x*(0.55 + 0.45*fl.y);
    float dk = 0.30*wetS; vec3 c = sky*sf + sun*gl*0.8; float a = 1. - (1. - dk)*(1. - sf); c = mix(c, lit*0.82*(0.7 + 0.45*fl.y), fa); a = mix(a, 1., fa); return vec4(c, a); }
  // ---- the water's own light ----
  float turb = near ? S.br*0.9 + 0.5*smoothstep(6., 0., C.s)*h0 : 0., gz = 1. - nv, ph = dep*(1.05 + 9.*gz*gz*gz*gz), T = exp(-ph*(0.5 + 1.1*turb));
  vec3 shal = mix(uShallow, vec3(dot(uShallow, vec3(0.3, 0.55, 0.15))), 0.42)*0.55, deepC = mix(uDeep, vec3(dot(uDeep, vec3(0.3, 0.55, 0.15))), 0.28)*vec3(0.95, 1.05, 0.85), midC = mix(uShallow, uDeep, 0.78); midC = mix(midC, vec3(dot(midC, vec3(0.3, 0.55, 0.15))), 0.3)*vec3(0.75, 0.82, 0.68); float dd = dep;
  vec3 body = mix(shal, midC, smoothstep(0.4, 5., dd)); body = mix(body, deepC, smoothstep(3., 20., dd)); body += vec3(0.05, 0.035, 0.012)*turb*lit; body *= 1. - 0.25*tD;
  float thin = smoothstep(0.25, 0.95, S.P)*smoothstep(0.02, 0.35, abs(S.dEta))*(1. - 0.75*S.br) + 0.9*S.pl*smoothstep(0.35, 0.8, S.P), back = pow(max(dot(-V.xz, L.xz)/max(length(V.xz)*length(L.xz), 1e-3), 0.), 2.);
  body += mix(uShallow, vec3(0.25, 0.75, 0.55), 0.4)*(thin*(0.14 + 0.6*back) + 0.05*clamp((R2.z + R3.z)*6., 0., 1.) + swk*0.10*smoothstep(0.1, 1., s2w.x)*(0.3 + 1.6*back))*day*dot(lit, vec3(0.4));
  // ---- light on the sand under the shallows ----
  vec3 add = vec3(0.);
#ifndef DM_MID
  if (day > 0.5 && dep < 3. && T > 0.05) { vec2 cq = p + sl*dep*1.2; float c1 = textureLod(uFoam, cq/3.1 + vec2(t*0.013, -t*0.009), fL + 7.37).r, c2 = textureLod(uFoam, cq.yx/2.7 + vec2(-t*0.012, t*0.015), fL + 7.57).r; float cs = min(c1, c2); cs = smoothstep(0.62, 0.95, cs); add = uSunCol*vec3(0.95, 0.9, 0.7)*cs*0.30*smoothstep(0.02, 0.25, dep)*exp(-dep*0.9); }
#endif
  // ---- foam ----
  float cF = 0., thr = 0., rel = 0.5, ed = beach && C.s < 0.3 ? smoothstep(0., 0.012 + 1.2*px.x, max(C.s - o.x, S.x < 0. ? S.P*step(0., C.s) - 0.05 : -1.)) : 1.;
  if (near && C.s > -X) {
    float lm = C.l*uSfB.z*1.9;   /* metres along the shore */
    float w0 = max(o.x, -X), drift = beach ? 0.75*w0 : 0.;
    for (int i = 0; i < 2; i++) {   /* the wave that is breaking here now, and what the one before it left */
      float jj = floor(S.u + 0.5 - float(i)), x = S.u - jj; if (x < -0.12) continue; vec4 wv = sfWv(jj, C.l); float d = max(-th, 0.) + ${D0}, H = h0*wv.x*C.w*pow(2./d, 0.22), k = H/(0.8*d + 0.1*H), pf = wv.y, br = smoothstep(0.84 + 0.22*pf, 1.1 + 0.2*pf, k)*smoothstep(-0.5, 0.6, C.s)*(1. - smoothstep(80., 185., C.s)); if (br <= 0.) continue;
      float age = max(x, 0.)*uSfA.y, c = x < 0. ? smoothstep(-0.085, -0.02, x) : mix(exp(-age/1.1), exp(-age/5.5)*0.62, smoothstep(0., 1.6, age)); vec4 r = sfTb(int(jj)*19 + 5); vec2 q = vec2(lm, C.s + 0.5*age*exp(-age*0.3) - drift) + r.xy*37.; float st = smoothstep(1., 5., age);
      vec2 f = foamCut(vec2(q.x, q.y*mix(1., 0.7, st)), 3.4, clamp(br*c*(1.08 + 0.45*gale), 0., 1.), st*0.3, vec4(0.)); if (f.x > cF) { cF = f.x; rel = f.y; } }
    if (beach) {   /* the sheet on the sand: a white lip, lace behind it, threads as it drains */
      float e = C.s - o.x, lip = exp(-max(e, 0.)/(0.05 + 0.32*h0))*(0.3 + 0.7*o.y), lace = (0.16 + 0.5*o.y)*exp(-max(e, 0.)/(0.5 + 2.4*X))*smoothstep(4. + X, 0.5, C.s)*(0.55 + 0.9*o.z); vec2 r = sfTb(int(o.w)*19 + 5).xy*37.; float st = 1. - o.y;
      vec2 f = foamCut(vec2(lm, (C.s - o.x)*mix(1., 0.6, st)) + r, 1.7, clamp(max(lip*1.05, lace), 0., 1.), st*0.4, vec4(0.)); if (f.x > cF) { cF = f.x; rel = f.y; } }
  }
#ifndef DM_MID
  if (S.pl > 0.01) { float lq = smoothstep(0.80, 1., S.P); vec2 f = foamCut(vec2(C.l*uSfB.z*1.9, C.s*2.)*0.8 + S.j*3.1, 2.1, clamp(S.pl*lq*(0.25 + 0.75*smoothstep(0.92, 1.16, S.k)), 0., 0.95), 0.6, vec4(0.)); if (f.x > cF) { cF = f.x; rel = 0.4 + 0.6*f.y; } }   /* the torn edge of the lip */
#endif
  float wc = (R1.z + R2.z)*2.1 + R3.z*3.5 + s2w.x*gale*si*0.75; wc = smoothstep(0.62 - 0.34*gale, 1.25 - 0.45*gale, wc)*smoothstep(2., 9., dep)*(0.55 + 0.45*gale); if (wc > 0.01) { vec2 f = foamCut(p, 9.3, wc*0.9, 0.2, vec4(0.)); if (f.x > cF) { cF = f.x; rel = f.y; } }
  if (tF > 0.01) { vec2 f = foamCut(p + vec2(t*0.05, 0.), clamp(uTB.w*0.9, 0.5, 30.), clamp(tF*0.9 - 0.06, 0., 0.97), 0., vec4(0.)); if (f.x > cF) { cF = f.x; rel = f.y; } }
  if (bF > 0.01) { vec2 f = foamCut(p, 21., clamp(bF, 0., 1.), 0., vec4(0.)); cF = max(cF, f.x); }
  float fs = clamp(dot(normalize(N + vec3(0., 0.35, 0.)), L), 0., 1.); vec3 foamC = (amb*(0.5 + 0.35*abs(N.y)) + sunE*0.30*fs)*(0.42 + 0.62*rel + 0.22*gale*(1. - rel))*vec3(0.97, 1., 1.0); if (cF > 0.02) foamC = max(foamC, skyAt(normalize(N + vec3(0., 0.6, 0.)), 0.8)*(0.62 + 0.42*rel)); /* never darker than the light of the whole sky on something white */ foamC = sfWhite(foamC, gale); float fa = cF*(0.8 + 0.2*rel)*ed;
  vec3 c = (1. - F)*(body*(1. - T) + add*T) + F*sky + sun*(1. - 0.8*fa); float a = 1. - (1. - F)*T;
  if (near) a = 1. - (1. - a)*(1. - mix(0.30, 0.2, smoothstep(0.02, 1.2, dep)));   /* sand under water is as dark as wet sand */
  c = mix(c, foamC, fa); a = mix(a, 1., fa*0.96);
  if (beach && C.s < 0.4*X && S.P < 0.05) { float ge = abs(dot(gX, C.n)) + abs(dot(gY, C.n)), fd = clamp((C.s - o.x)/max(ge, 1e-4), 0., 1.); c = mix(sky*F, c, fd); a = mix(1. - 0.70*(1. - F), a, fd); }   /* the edge of the sheet, one pixel soft */
  return vec4(c, a); }
#if defined(DM_FAN) && defined(DM_MID)
varying vec4 vG; varying vec3 vB, vL;
/* THE PLAIN SEA of the Medium level, near the lens: the same waves, wash and wet sand. Light, depth and haze come from the vertices; a pixel looks up three ripples, the waves that touch it and the foam once. Premultiplied, like shoreSea */
vec4 plainSea(vec3 V, vec2 tN, float tF, float tD, vec2 bN, float bF){
  float s = vC.x, X = vG.w, h0 = uSfA.x, w = vC.z; if (s < -X*1.35) discard; vec2 p = vP; float ar = max(abs(gX.x*gY.y - gX.y*gY.x), 1e-12), px = sqrt(ar)*1.5; gL = 0.5*log2(ar) + 0.25; fL = gL;
#ifdef DM_LITE
  fL -= 1.;
#endif
  float dep = max(vWorld.y - vGr, 0.), film = 1., wet = 0., fresh = 0., cv = 0., fr = 1e3, up = 0.; bool beach = s < X + 1.5 && w > 0.;
  if (beach) { float u = vE.w, j = floor(u);
    for (int i = 0; i < 2; i++) { float jj = j - float(i), a = (u - jj)*uSfA.y; vec4 wv = sfWv(jj, vC.y); float Xr = sfReach(wv, w), q = 1. - min(a/SF_UP, 1.), run = 1. - q*q, f = -Xr*max(a < SF_UP ? run : 1. - 1.3*pow(max((a - SF_UP)/SF_DN, 0.), 1.6), -0.45); if (f < fr) { fr = f; up = 1. - smoothstep(0.4, SF_UP + 1.2, a); }
      float c = smoothstep(-0.03 - 0.25*px, 0.05 + px, s + Xr*run); wet = max(wet, c); fresh = max(fresh, c*smoothstep(9., 2., a)); }
    wet = max(wet, 0.9*smoothstep(-0.75*X, 0.05*X, s)); fresh = max(fresh, 0.6*smoothstep(-0.12*X, 0.1*X, s)); float e = s - fr; film = max(smoothstep(0., 0.03 + px, e), s > 0. ? smoothstep(0.004, 0.02, dep) : 0.);
    cv = film*max(exp(-max(e, 0.)/(0.05 + 0.32*h0))*(0.3 + 0.7*up), (0.16 + 0.5*up)*exp(-max(e, 0.)/(0.5 + 2.4*X))*smoothstep(4. + X, 0.5, s)); }
  float gale = uSfB.w, sh = smoothstep(0.01, 0.35, dep), gs = mix(0.45, 1.5, vD.y)*(1. + 0.55*gale); vec4 R3 = ripl(p, 8.7, 4.879, vec2(0.7, 0.71), vec2(-0.13, -0.045), 0.068*gs*sh), R = R3 + ripl(p, 2.3, 6.798, vec2(0.5, -0.866), vec2(-0.24, 0.07), 0.066*gs*mix(0.18, 1., sh));
  vec2 sl = (R.xy*(1. + 0.8*vF.y) + tN*0.55 + bN + vD.zw + vE.xy*vF.w)*mix(0.15, 1., film)*uSfA.w; vec3 N = normalize(vec3(-sl.x, 1., -sl.y)); float nv = max(dot(N, V), 0.04), vr = R.w + 0.0015, m = 1. - nv, m2 = m*m, F = 0.02 + 0.98*m2*m2*m/(1. + 9.*sqrt(vr));
  vec3 sky = mix(uSkyHor, uSkyTop, sqrt(clamp(2.*nv*N.y - V.y + 0.3*sqrt(vr), 0., 1.))), H = normalize(V + normalize(vSun)); vec2 zs = -H.xz/max(H.y, 0.05) - sl; float sp = exp(-dot(zs, zs)/(vr + 0.0004))*(0.02 + 0.3*pow(1. - max(dot(V, H), 0.), 4.))/((vr + 0.0004)*nv); vec3 sun = uSunCol*min(sp*(uNight > 0.5 ? 0.05 : 0.16), 2.2);
  /* foam: the wave that breaks here, what the one before it left, the sheet on the sand, white caps, wakes: one cover, one look */
  if (s < 110. && s > -0.5 && w > 0.) { float x = vU - floor(vU + 0.5), age = max(x, 0.)*uSfA.y; if (vF.y > 0.01) cv = max(cv, film*(1.05 + 0.45*gale)*vF.y*(x < 0. ? smoothstep(-0.085, -0.02, x) : mix(exp(-age/1.1), 0.62*exp(-age/5.5), min(age/1.6, 1.))));
    if (s < 60.) { float d = max(-vGr, 0.) + ${D0}, H1 = h0*sfWv(floor(vU + 0.5) - 1., vC.y).x*w*pow(2./d, 0.22), g2 = x*uSfA.y + uSfA.y; cv = max(cv, film*smoothstep(-0.5, 0.6, s)*smoothstep(0.84, 1.1, H1/(0.8*d + 0.1*H1))*0.62*exp(-g2/5.5)); } }
  if (gale > 0.05) cv = max(cv, 0.9*smoothstep(0.62 - 0.34*gale, 1.25 - 0.45*gale, R3.z*4.5 + vE.z*gale*0.9)*smoothstep(2., 9., dep)*(0.55 + 0.45*gale));
  vec2 fm = vec2(0.); float tc = film*max(tF*0.9 - 0.06 /* a trace of it would only be a grid of specks */, bF);   /* nothing of it on sand the water has left */ if (tc > cv) fm = foamCut(p, clamp(uTB.w*0.9, 0.5, 30.), min(tc, 0.97), 0.1, vec4(0.)); /* a giant's wake has a giant's foam */ else if (cv > 0.01) fm = foamCut(vec2(vC.y*uSfB.z*1.9 + uTime*0.06, s - (beach ? 0.75*max(fr, -X) : 0.)), 3.0, min(cv, 0.97), 0.12, vec4(0.)); float fa = fm.x*(0.8 + 0.2*fm.y);
  float T = vG.x; vec3 cw = (1. - F)*vB*(1. - 0.25*tD)*(1. - T) + F*sky + sun; float aw = 1. - (1. - F)*T*mix(0.70, 0.8, min(dep*0.83, 1.));
  if (film < 0.999) { float g = wet*mix(0.12, 1., fresh); if (wet < 0.01) discard; cw = mix((sky*F + sun*0.6)*g, cw, film); aw = mix(1. - (1. - 0.30*wet)*(1. - F*g), aw, film); }
  cw = mix(cw, vL*(0.42 + 0.62*fm.y + 0.22*gale*(1. - fm.y)), fa); aw = mix(aw, 1., fa*0.96); cw = mix(cw, uFogCol*aw, vG.y); return vec4(mix(cw, uSkyHor*aw, vG.z), aw); }
#endif
`;

// ------------------------------------------------------------------------------------------------ JS side
const WC = 1024;   // columns of the table of waves
export class Shore {
  /** W: the World. lite: phones and low quality (a coarser fan, fewer ripples, no light net on the sand) */
  constructor(W, lite) {
    this.W = W; this.lite = lite; this.H = 0; this.w = 0; const T = (this.tab = new Float32Array(NT * 2 * 4)), cr = new Float64Array(NT), n = NT - 1; let L = 0;
    for (let k = 0; k < NT; k++) cr[k] = W.coastR((k / n) * TAU - Math.PI);
    for (let k = 0; k < NT; k++) { const a = cr[k === 0 ? n - 1 : k - 1], b = cr[k === n ? 1 : k + 1], d = (b - a) / (2 * TAU / n), o = k * 4; if (k) L += Math.hypot(cr[k] - cr[k - 1], 0.5 * (cr[k] + cr[k - 1]) * TAU / n); T[o] = cr[k]; T[o + 1] = d; T[o + 2] = L; T[o + 3] = 1 - 0.42 * W.harbourW((k / n) * TAU - Math.PI); }
    for (let k = 0; k < NT; k++) T[k * 4 + 2] /= L; this.L = L;
    const r = new RNG((W.seed * 31337) ^ 0x5a17 >>> 0); for (let k = 0; k < NT * 4; k++) T[NT * 4 + k] = r.next();
    this.tex = new THREE.DataTexture(T, NT, 2, THREE.RGBAFormat, THREE.FloatType); this.tex.needsUpdate = true;
    this.hg = new THREE.DataTexture(W.hg, W.N, W.N, THREE.RedFormat, THREE.FloatType); this.hg.needsUpdate = true;
    this.cells = [60, 17, 7, 1.9].map((m) => Math.max(3, Math.round(L / m)));
    this.U = { uSfT: { value: this.tex }, uSfA: { value: new THREE.Vector4(0, SHORE.T, this.cells[0], 0) }, uSfB: { value: new THREE.Vector4(this.cells[1], this.cells[2], this.cells[3], 0) }, uPc: { value: new THREE.Vector4() }, uPd: { value: new THREE.Vector4(1, 0, 1, 1) }, uHg: { value: this.hg }, uHgA: { value: new THREE.Vector4(W.E, 1 / W.cs, W.N, 0) } };
    this.nc = WC * Math.max(1, Math.round(L / (WC * 0.6))); this.wv = new Uint16Array(WC * 16 * 4); this.wTex = new THREE.DataTexture(this.wv, WC, 16, THREE.RGBAFormat, THREE.HalfFloatType); this.wTex.wrapS = THREE.RepeatWrapping; this.wTex.magFilter = this.wTex.minFilter = THREE.LinearFilter; this.wCol = new Int32Array(WC).fill(-1); this.wRow = new Int32Array(16).fill(-99999);
    Object.assign(this.U, { uSfW: { value: this.wTex }, uSfC: { value: this.nc / WC }, uPc2: { value: 0 } }); this.at = { s: 0, l: 0, w: 0, nx: 0, nz: 0 }; this.sandK = { value: 1 }; this.sandT = { value: 0 }; this.skyT = 0; this.skyK = -1; this._v = new THREE.Vector3(); this._f = new THREE.Vector3();
  }
  /** list: { ix0, ix1, iz0, iz1 } of the quays (City.supers): only a lapping there */
  quays(list) { const T = this.tab, n = NT - 1; let any = 0; for (const q of list || []) { if (q.kind !== 'quay') continue; const cx = 0.5 * (q.ix0 + q.ix1), cz = 0.5 * (q.iz0 + q.iz1), rad = 0.5 * Math.hypot(q.ix1 - q.ix0, q.iz1 - q.iz0), th = Math.atan2(cz, cx); any = 1;
    for (let k = 0; k < NT; k++) { let a = (k / n) * TAU - Math.PI - th; a -= TAU * Math.round(a / TAU); const d = Math.abs(a) * T[k * 4]; T[k * 4 + 3] = Math.min(T[k * 4 + 3], 0.12 + 0.88 * smoothstep(rad + 10, rad + 75, d)); } } if (any) this.tex.needsUpdate = true; }
  static *make(W, lite) { const s = new Shore(W, lite), t = yield* tilesGen(lite); s.U.uRipT = { value: t.rip }; s.U.uFoam = { value: t.foam }; return s; }
  // ---- the waves, JS (the same numbers as SURF_GLSL) ----
  tb(i, c = 0) { return this.tab[(NT + (i & (NT - 1))) * 4 + c]; }
  n1(l, n, o) { const x = l * n, i = Math.floor(x); let f = x - i; f = f * f * (3 - 2 * f); const a = this.tb(i + o), b = this.tb((i + 1 >= n ? 0 : i + 1) + o); return a + (b - a) * f; }
  coast(x, z) { const T = this.tab, r = Math.hypot(x, z); let f = (Math.atan2(z, x) / TAU + 0.5) * (NT - 1); const i = Math.floor(f); f -= i; const a = i * 4, b = Math.min(i + 1, NT - 1) * 4, L = (c) => T[a + c] + (T[b + c] - T[a + c]) * f, g = L(1) / Math.max(r, 1), q = 1 / Math.sqrt(1 + g * g), ex = x / Math.max(r, 1e-3), ez = z / Math.max(r, 1e-3), o = this.at; o.s = (r - L(0)) * q; o.l = L(2); o.w = L(3); o.nx = (ex + g * ez) * q; o.nz = (ez - g * ex) * q; return o; }
  tau(s) { return s <= 0 ? s / Math.sqrt(G * D0) : K0 * Math.log((2 * Math.sqrt(FA * (FA * s * s + FB * s + D0)) + 2 * FA * s + FB) / Q0); }
  psi(l) { return 3.2 * (this.n1(l, this.cells[0], 11) - 0.5) + 1.1 * (this.n1(l, this.cells[1], 503) - 0.5); }
  warp(q) { return q + 0.9 * Math.sin(q * 0.231) + 0.55 * Math.sin(q * 0.377 + 1.3); }
  amp(j, l) { const k = j | 0; return (0.76 + 0.24 * Math.sin(j * 1.047 + 2 * this.tb(k * 7 + 3, 1))) * (0.72 + 0.45 * this.tb(k * 7 + 3)) * (0.45 + 0.6 * this.n1(l, this.cells[0], k * 131 + 77) + 0.38 * this.n1(l, this.cells[1], k * 57 + 901)); }
  plunge(j, l) { return smoothstep(0.34, 0.74, this.n1(l, this.cells[0], (j | 0) * 37 + 211) + 0.25 * this.U.uSfB.value.w); }
  /** height of the surf over the sea's swell at s metres off the shore (s, l, w: see coast) at time t */
  eta(s, l, w, t) {
    if (!(this.H > 0) || s > 190 || w <= 0) return 0; const u = this.warp(t + this.tau(s) + this.psi(l)) / SHORE.T, j = Math.floor(u + 0.5), x = u - j, d = Math.max(FA * s * s + FB * s, 0) + D0;
    const H = this.H * this.amp(j, l) * w * Math.pow(2 / d, 0.22) * (1 - smoothstep(80, 185, s)), lim = 0.8 * d + 0.1 * H, k = H / lim, pf = this.plunge(j, l), br = smoothstep(0.82 + 0.24 * pf, 1.12 + 0.22 * pf, k) * smoothstep(-0.4, 0.5, s), Hs = H * lim / Math.pow(H * H * H + lim * lim * lim + 1e-9, 0.3333) * smoothstep(-0.7, 0.5, s);
    let wf = 0.44 + (0.17 - 0.44) * smoothstep(0.15, 0.85, k); wf += (0.075 - wf) * br; const a = x < 0 ? clamp(-x / wf, 0, 1) : clamp(x / 0.48, 0, 1), c = 0.5 + 0.5 * Math.cos(Math.PI * a), e = x < 0 ? 1.15 : 1.9 + (1.25 - 1.9) * br, Hb = 0.85 * this.H * w * Math.pow(2 / d, 0.22) * (1 - smoothstep(80, 185, s)), lb = 0.8 * d; return Hs * Math.pow(Math.max(c, 1e-5), e) - 0.26 * Hb * lb / Math.sqrt(Hb * Hb + lb * lb) * smoothstep(-0.7, 0.5, s);
  }
  runN(j, l) { const k = j | 0; return 0.36 + 0.72 * this.n1(l, this.cells[2], k * 83 + 311) + 0.42 * this.n1(l, this.cells[3], k * 29 + 1207) + 0.17 * this.n1(l, this.cells[3] * 4, k * 61 + 1601); }
  reach(j, l, w) { const X = 5.4 * (0.35 + 0.65 * smoothstep(0.3, 1, w)) * Math.pow(this.H * this.amp(j, l) * w + 1e-4, 0.8) * this.runN(j, l); return X / (1 + X / 13); }
  /** the table of waves (sfWv): WC columns of about 0.6 m along the shore round the camera (they wrap: walking fills only the new ones), 16 waves. A wave's numbers never change, so a row is written once when the wave is
   *  born (every SHORE.T seconds). t: now, l: the camera's place along the shore */
  fill(t, l) {
    const j0 = Math.floor(this.warp(t + this.psi(l)) / SHORE.T) - 4, n = this.nc, c0 = Math.floor(l * n) - (WC >> 1), W = this.wv, half = THREE.DataUtils.toHalfFloat, put = (c, j) => { const ll = (((c % n) + n) % n + 0.5) / n, o = (((j & 15)) * WC + (((c % WC) + WC) % WC)) * 4; W[o] = half(this.amp(j, ll)); W[o + 1] = half(this.plunge(j, ll)); W[o + 2] = half(this.runN(j, ll)); W[o + 3] = half(this.n1(ll, this.cells[3] * 2, (j | 0) * 17 + 40)); };
    let ch = false, g = this.U.uSfB.value.w; if (Math.abs(g - (this.wG ?? -9)) > 0.04) { this.wG = g; this.wRow.fill(-99999); }
    for (let k = 0; k < WC; k++) { const c = c0 + k, m = ((c % WC) + WC) % WC; if (this.wCol[m] === c) continue; this.wCol[m] = c; ch = true; for (let i = 0; i < 16; i++) { const j = j0 + i; if (this.wRow[j & 15] === j) put(c, j); } }
    for (let i = 0; i < 16; i++) { const j = j0 + i; if (this.wRow[j & 15] === j) continue; this.wRow[j & 15] = j; ch = true; for (let k = 0; k < WC; k++) put(c0 + k, j); }
    if (ch) this.wTex.needsUpdate = true;
  }
  /** where the water ends on the sand at place l: metres off the still shore (inland negative) */
  front(l, w, t) { const u = this.warp(t + this.psi(l)) / SHORE.T, j = Math.floor(u); let o = 1e3; for (let i = 0; i < 2; i++) { const a = (u - j + i) * SHORE.T; if (a > 9) continue; const r = a < 2 ? 1 - (1 - a / 2) * (1 - a / 2) : 1 - 1.3 * Math.pow((a - 2) / 4.4, 1.6); o = Math.min(o, -this.reach(j - i, l, w) * Math.max(r, -0.45)); } return o; }
  /** the long swell there (the same as in the sea's shader) */
  sw(x, z, t) { const U = this.W.waterMat.uniforms, a = U.uVA.value || 1, x1 = x / a, z1 = z / a; return (Math.sin(x1 * 0.011 + t * 0.6) * 0.32 + Math.sin(z1 * 0.017 - t * 0.5 + x1 * 0.004) * 0.26 + Math.sin((x1 + z1) * 0.031 + t * 0.9) * 0.11) * (this.W.swA ?? U.uAmp.value); }
  /** the long swell out at sea (swell2) for a height of 1 */
  sw2(x, z, t) { let h = 0; for (let i = 0; i < 4; i++) { const w = SW2[i], s = Math.sin(x * w.x + z * w.z - t * w.w + w.p); h += w.a * (s + 0.32 * s * s - 0.16); } return h; }
  swellAt(x, z, s, t) { const k = smoothstep(SW_IN, SW_OUT, s); return k > 0 ? k * swK(this.U.uSfB.value.w) * this.sw2(x, z, t) : 0; }
  /** the wind's waves there, s metres off the shore: the three layers the fan's vertices carry (SHORE_VERT), from the same tile */
  wind(x, z, s, t) { const d = s > 0 ? FA * s * s + FB * s : 0; if (d <= 0.03) return 0; return (29 * 0.055 * tileH((0.94 * x - 0.34 * z) / 29 - 0.075 * t, (0.34 * x + 0.94 * z) / 29 + 0.02 * t) * smoothstep(0.2, 4, d) + 8.7 * 0.06 * tileH((0.7 * x + 0.71 * z) / 8.7 - 0.13 * t, (0.7 * z - 0.71 * x) / 8.7 - 0.045 * t) * smoothstep(0.1, 1.2, d) + 2.3 * 0.055 * tileH((0.5 * x - 0.866 * z) / 2.3 - 0.24 * t, (0.866 * x + 0.5 * z) / 2.3 + 0.07 * t) * smoothstep(0.03, 0.3, d)) * (1 + this.U.uSfB.value.w) * (1 - smoothstep(200, 260, s)); }
  /** height of the surf at a point of the sea: what lifts a floating body there (js/swim.js seaH adds it to the swell) */
  h(x, z, t) { if (!(this.w > 0)) return 0; const o = this.coast(x, z), s2 = this.swellAt(x, z, o.s, t); if (o.s > 260) return this.w * s2; return this.w * (s2 + this.wind(x, z, o.s, t) + smoothstep(-0.2, 0.8, o.s) * this.eta(Math.max(o.s, 0), o.l, o.w, t) - this.sw(x, z, t) * (1 - smoothstep(0, 40, o.s))); }
  /** a breaking crest on the line from the island's centre at angle th: fills o { x, z, s, H, vx, vz } and says how hard it breaks (0: none). pick 0..1: which one, when there are several */
  crest(th, t, pick, o) {
    const n = NT - 1, k = (((th / TAU + 0.5) % 1 + 1) % 1 * n) | 0, T = this.tab, cr = T[k * 4], q = 1 / Math.hypot(1, T[k * 4 + 1] / cr), l = T[k * 4 + 2], w = T[k * 4 + 3]; if (w < 0.2) return 0; const ps = this.psi(l); let u0 = 0, s0 = 0.4, best = 0, seen = 0;
    for (let i = 0; i <= 26; i++) { const s = 0.4 * Math.pow(1.21, i), u = this.warp(t + this.tau(s) + ps) / SHORE.T; if (i && Math.floor(u) > Math.floor(u0)) { const j = Math.floor(u), f = (j - u0) / (u - u0), sc = s0 + (s - s0) * f, d = FA * sc * sc + FB * sc + D0, H = this.H * this.amp(j, l) * w * Math.pow(2 / d, 0.22), pf = this.plunge(j, l), br = smoothstep(0.84 + 0.22 * pf, 1.1 + 0.2 * pf, H / (0.8 * d + 0.1 * H)); if (br > 0.15 && (seen++ === 0 || pick < 0.5)) { best = br; const r = cr + sc / q, c = Math.sqrt(G * d), cx = Math.cos(th), cz = Math.sin(th); o.x = cx * r; o.z = cz * r; o.s = sc; o.H = Math.min(H, 0.8 * d + 0.1 * H); o.vx = -cx * c; o.vz = -cz * c; } } u0 = u; s0 = s; }
    return best * this.w;
  }
  /** the highest the water comes near a point: the lens stays over it */
  top(x, z, t) { if (!(this.w > 0)) return 0; const o = this.coast(x, z), far = this.w * Math.max(0, this.swellAt(x, z, o.s, t)) + Math.max(0, this.sw(x, z, t)) * smoothstep(0, 40, o.s); if (o.s > 190 || o.s < -1 || o.w <= 0) return o.s > 0 ? far : 0; let m = 0; for (let i = -1; i <= 1; i++) m = Math.max(m, this.eta(Math.max(o.s + i * 0.5, 0), o.l, o.w, t)); return this.w * m + far; }

  // ---- the fan ----
  mesh(mat) {
    const nr = this.lite ? 84 : this.mid ? 150 : 230, na = this.lite ? 64 : this.mid ? 76 : 112, P = new Float32Array((nr + 1) * (na + 1) * 3), I = new Uint32Array(nr * na * 6); let o = 0;
    for (let i = 0; i <= nr; i++) for (let k = 0; k <= na; k++) { P[o++] = -1 + 2 * k / na; P[o++] = 0; P[o++] = i / nr; }
    o = 0; for (let i = nr - 1; i >= 0; i--) for (let k = 0; k < na; k++) { const a = i * (na + 1) + k, b = a + 1, c = a + na + 1, d = c + 1; I[o++] = a; I[o++] = c; I[o++] = b; I[o++] = b; I[o++] = c; I[o++] = d; }   /* far rings first: nearer waves cover those behind them */
    const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.BufferAttribute(P, 3)); g.setIndex(new THREE.BufferAttribute(I, 1)); g.boundingSphere = new THREE.Sphere(new THREE.Vector3(), 1e6);
    const m = (this.fan = new THREE.Mesh(g, mat)); m.frustumCulled = false; m.renderOrder = 2.1; /* over the sheet it overlaps at its rim */ m.name = 'shoreFan'; this.nr = nr; return m;
  }
  /** the small cube picture of the sky the water mirrors */
  cube(renderer, skyMat) {
    this.rd = renderer; this.skyMat = skyMat; const n = this.lite ? 64 : 128; this.rt = new THREE.WebGLCubeRenderTarget(n, { type: THREE.HalfFloatType, generateMipmaps: true, minFilter: THREE.LinearMipmapLinearFilter, magFilter: THREE.LinearFilter }); this.cam = new THREE.CubeCamera(0.1, 100, this.rt);
    this.sc = new THREE.Scene(); this.sg = new THREE.SphereGeometry(50, 32, 16); this.sc.add(new THREE.Mesh(this.sg, skyMat)); this.U.uSkyC = { value: this.rt.texture }; this.shootSky();
  }
  shootSky() { const m = this.skyMat, dt = m.depthTest, U = m.uniforms, b = U.uBelow.value, r = this.rd; m.depthTest = false; if (U.uDisc) U.uDisc.value = 0; const ar = r.info.autoReset; try { this.cam.update(r, this.sc); } finally { m.depthTest = dt; U.uBelow.value = b; if (U.uDisc) U.uDisc.value = 1; r.info.autoReset = ar; } this.shots = (this.shots || 0) + 1; }
  /** once a frame, after the camera (World.update). R: the hero's size in metres */
  update(dt, t, cam, R, gale) {
    const U = this.U, w = (this.w = SHORE.on ? 1 - smoothstep(SHORE.R0, SHORE.R1, R) : 0), want = Math.min(1.8, 0.74 * Math.pow(R / 1.1, 0.36)) * (1 + 2.1 * gale); this.H = this.H > 0 && Math.abs(want - this.H) < 0.35 * this.H ? this.H + (want - this.H) * (1 - Math.exp(-0.5 * dt)) : want;
    U.uSfA.value.set(this.H, SHORE.T, this.cells[0], w); U.uSfB.value.w = gale; this.sandK.value = w; this.sandT.value = t; const f = this.fan; if (!f) return; f.visible = false; const D = U.uPd.value; D.y = 0; if (w <= 0) return;
    const c = cam.position, C = this.coast(c.x, c.z); this.fill(t, C.l); U.uPc2.value = C.l; { const y = this.top(c.x, c.z, t) + 0.04 + 0.12 * Math.min(1, R); if (c.y > -0.01 && c.y < y) { c.y = y; cam.updateMatrixWorld(); } }   /* a crest does not wash over the lens */
    if (c.y <= -0.01) return;
    if (this.rt) { this.skyT -= dt; const S = this.skyMat.uniforms, k = S.uCloud.value * 3 + S.uHor.value.r + S.uTop.value.b * 2; if (this.skyT <= 0 || (Math.abs(k - this.skyK) > 0.08 && this.skyT < 3.5)) { this.skyT = 4; this.skyK = k; this.shootSky(); } }
    const far = 90 + 60 * Math.min(4, this.H) + 2.5 * c.y; if (C.s > 190 + far || C.s < -(far + 20)) return;   /* no shore in reach: the sheets alone */
    /* the outline: every point of the sea plane inside the picture, seen from a point a little behind the lens */
    const e = cam.matrixWorld.elements, h = Math.max(c.y, 0.05), v = this._v, d = this._f.set(-e[8], -e[9], -e[10]), hl = Math.hypot(d.x, d.z), yaw = hl > 0.02 ? Math.atan2(d.x, d.z) : Math.atan2(e[4], e[6]), bk = 1.4 * h * smoothstep(-0.15, 0.6, -d.y) + 0.05 * h, ax = c.x - Math.sin(yaw) * bk, az = c.z - Math.cos(yaw) * bk, ty = Math.tan(cam.fov * Math.PI / 360) / (cam.zoom || 1), tx = ty * cam.aspect; let half = 0.2;
    for (let i = 0; i < 6; i++) { const sx = (i & 1 ? 1 : -1) * tx, sy = (i < 2 ? -1 : i < 4 ? 0 : 1) * ty; v.set(e[0] * sx + e[4] * sy - e[8], e[1] * sx + e[5] * sy - e[9], e[2] * sx + e[6] * sy - e[10]); const k = v.y < -1e-4 ? Math.min(h / -v.y, far) : far; if (v.y > 0.35) continue; let a = Math.atan2(c.x + v.x * k - ax, c.z + v.z * k - az) - yaw; a -= TAU * Math.round(a / TAU); half = Math.max(half, Math.abs(a)); }
    half = Math.min(Math.PI, half + 0.05); if (d.y < -0.95) half = Math.PI; const r0 = clamp(0.8 * h, 0.12, 12), K = Math.log(1 + far / r0);
    U.uPc.value.set(ax, az, yaw, half); D.set(r0, far, K, K / this.nr); f.visible = true;
  }
  dispose() { if (this.beach) this.beach.dispose(); if (this.rt) this.rt.dispose(); if (this.sg) this.sg.dispose(); this.tex.dispose(); this.wTex.dispose(); this.hg.dispose(); this.rt = null; }
}
