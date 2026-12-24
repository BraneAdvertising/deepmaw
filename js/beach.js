// THE SAND OF THE FIRST ISLAND (round 33, sea lane): what the beach is made of and what is left on it.
//  * a tile of trodden sand (soft hollows, small ridges, grains, bits of shell) with its own slopes, so a low sun models it; laid three times, turned and at three sizes, down to millimetres;
//  * the tide: a damp band above the wash with a lobed, drying edge, two lines of weed and broken shell where the last high waters turned;
//  * TRACKS: what a monster's feet and its tail press into the sand. A map of 256 or 512 cells lies round the hero (it wraps, so nothing is moved when he walks); a step writes one small patch of it. A print goes when
//    the wash runs over it. Read by the ground's shader: three samples, only on sand near the hero.
// Only while js/shore.js is on (tier 0, hero under R 104). No passes, no lights, no meshes; nothing is compiled in play (it is part of the terrain's program).
import * as THREE from 'three';
import { uwPatch } from './deepblue.js';
import { RNG, TAU, clamp, smoothstep } from './util.js';

let TILE = null;   // once per session
export function* sandTile(lite) {
  if (TILE) return TILE; const N = lite ? 256 : 512, rng = new RNG(5150), h = new Float32Array(N * N), sh = new Uint8Array(N * N), L = 2.6, px = L / N;
  const vn = (n, amp) => { const p = new Float32Array(n * n); for (let i = 0; i < p.length; i++) p[i] = rng.next() - 0.5; for (let j = 0; j < N; j++) { const y = j / N * n, b = y | 0; let g = y - b; g = g * g * (3 - 2 * g); const r0 = b * n, r1 = ((b + 1) % n) * n; for (let i = 0; i < N; i++) { const x = i / N * n, a = x | 0; let f = x - a; f = f * f * (3 - 2 * f); const a1 = (a + 1) % n, u = p[r0 + a] + (p[r0 + a1] - p[r0 + a]) * f, v = p[r1 + a] + (p[r1 + a1] - p[r1 + a]) * f; h[j * N + i] += amp * (u + (v - u) * g); } } };
  vn(5, 0.034); vn(11, 0.02); yield; vn(23, 0.010); vn(53, 0.0048); yield; vn(128, 0.0019); vn(N / 2, 0.0008); yield;
  /* old, half filled hollows: heels, paws, hands */
  for (let k = 0; k < 150; k++) { const cx = rng.next() * N, cy = rng.next() * N, r = (0.035 + 0.075 * rng.next()) / px, e = 0.6 + 0.4 * rng.next(), a = rng.range(0, TAU), c = Math.cos(a), s = Math.sin(a), d = 0.10 * r * px * (0.5 + 0.8 * rng.next()), R = Math.ceil(r * 1.7);
    for (let j = -R; j <= R; j++) for (let i = -R; i <= R; i++) { const u = (i * c + j * s) / r, v = (-i * s + j * c) / (r * e), q = Math.hypot(u, v); if (q > 1.6) continue; h[(((cy | 0) + j + N) % N) * N + (((cx | 0) + i + N) % N)] += q < 1 ? -d * (1 - q * q) : 0.24 * d * Math.sin(Math.PI * (q - 1) / 0.6); }
    if (k % 50 === 49) yield; }
  /* bits of shell and small stones: sh = how pale (0: none) */
  for (let k = 0; k < 95; k++) { const cx = rng.next() * N, cy = rng.next() * N, r = Math.max(1.1, (0.003 + 0.011 * Math.pow(rng.next(), 3)) / px), e = 0.45 + 0.5 * rng.next(), a = rng.range(0, TAU), c = Math.cos(a), s = Math.sin(a), v0 = 70 + rng.next() * 185, R = Math.ceil(r + 1);
    for (let j = -R; j <= R; j++) for (let i = -R; i <= R; i++) { const q = Math.hypot((i * c + j * s) / r, (-i * s + j * c) / (r * e)); if (q > 1) continue; const o = (((cy | 0) + j + N) % N) * N + (((cx | 0) + i + N) % N); sh[o] = v0 * (0.8 + 0.2 * Math.sin(q * 9)); h[o] += 0.004 * (1 - q * q); } }
  yield; const d = new Uint8Array(N * N * 4); let lo = 1e9, hi = -1e9; for (const v of h) { lo = Math.min(lo, v); hi = Math.max(hi, v); }
  for (let j = 0; j < N; j++) for (let i = 0; i < N; i++) { const o = j * N + i, sx = (h[j * N + (i + 1) % N] - h[j * N + (i + N - 1) % N]) / (2 * px), sy = (h[((j + 1) % N) * N + i] - h[((j + N - 1) % N) * N + i]) / (2 * px); d[o * 4] = clamp(127.5 + 127.5 * sx / 0.9, 0, 255); d[o * 4 + 1] = clamp(127.5 + 127.5 * sy / 0.9, 0, 255); d[o * 4 + 2] = 255 * (h[o] - lo) / (hi - lo); d[o * 4 + 3] = sh[o]; }
  const t = new THREE.DataTexture(d, N, N, THREE.RGBAFormat, THREE.UnsignedByteType); t.wrapS = t.wrapT = THREE.RepeatWrapping; t.magFilter = THREE.LinearFilter; t.minFilter = THREE.LinearMipmapLinearFilter; t.generateMipmaps = true; t.anisotropy = lite ? 2 : 6; t.needsUpdate = true; return (TILE = t);
}

/** on the beach the ground's own grit is not worked out: the sand has its own (js/world.js, after addGrit) */
export const sandGrit = (sh) => { sh.fragmentShader = sh.fragmentShader.replace('float dmGr = dmGrit( vDmGW.xz, dmGc );', 'float dmGr = 0.0; dmGc = 0.0; if ( uSandK < 0.5 || vSandW.y > 1.1 || vSandW.y < -7.0 ) dmGr = dmGrit( vDmGW.xz, dmGc );'); };
/** the ground's shader (terrain material, js/world.js buildTerrainGen): S the Shore, S.beach made by Beach.make */
export function sandShader(sh, S) {
  const B = S.beach; Object.assign(sh.uniforms, { uFoam: S.U.uFoam, uSfT: S.U.uSfT, uSandN: B.tile, uTrk: B.map, uTrkA: B.A, uTrkB: B.B, uSandK: S.sandK, uSandT: S.sandT, uSandD: B.dim });
  sh.vertexShader = sh.vertexShader.replace('#include <common>', '#include <common>\nvarying vec3 vSandW;').replace('#include <project_vertex>', '#include <project_vertex>\n vSandW = ( modelMatrix * vec4( transformed, 1.0 ) ).xyz;');
  uwPatch(sh, 'vSandW'); const NT = S.tab.length / 8;
  sh.fragmentShader = sh.fragmentShader.replace('#include <common>', `#include <common>
varying vec3 vSandW; uniform sampler2D uFoam, uSandN, uTrk; uniform highp sampler2D uSfT; uniform vec4 uTrkA, uTrkB; uniform float uSandK, uSandT, uSandD; float sandM = 0., sandWet = 0.; vec2 sandS = vec2( 0. );
float sandC( vec2 p ) { float r = length( p ), f = ( atan( p.y, p.x ) * ${(1 / TAU).toFixed(12)} + 0.5 ) * ${(NT - 1).toFixed(1)}, k = floor( f ); int i = int( k ); vec4 a = texelFetch( uSfT, ivec2( i, 0 ), 0 ), b = texelFetch( uSfT, ivec2( min( i + 1, ${NT - 1} ), 0 ), 0 ); vec2 c = mix( a.xy, b.xy, f - k ); float g = c.y / max( r, 1. ); return ( r - c.x ) / sqrt( 1. + g * g ); }`)
    .replace('#include <color_fragment>', `#include <color_fragment>
if ( uUw.x > 0. && vSandW.y < -5. && fract( 52.9829189 * fract( dot( gl_FragCoord.xy, vec2( 0.06711056, 0.00583715 ) ) ) ) < smoothstep( -5., -12., vSandW.y ) ) discard;   /* seen from under water the sea life's own floor (just below) takes over: this mesh ends in steps at 18 m */
{ vec2 p = vSandW.xz; vec2 p2 = mat2( 0.829, 0.559, -0.559, 0.829 ) * p, p3 = mat2( 0.292, 0.956, -0.956, 0.292 ) * p; 
#ifdef DM_LITE
 vec3 a = texture2D( uFoam, p2 / 13.7 ).rgb;
#else
 vec3 a = 0.5 * ( texture2D( uFoam, p2 / 9.7 ).rgb + texture2D( uFoam, p3 / 23.1 ).rgb );
#endif
 float y = vSandW.y + ( a.b - 0.5 ) * 0.7; sandM = uSandK * smoothstep( 2.0, 1.45, y ) * ( uUw.x > 0. ? smoothstep( -7.0, -1.0, y ) : smoothstep( -2.6, -0.9, y ) /* from above, deeper sand is not to be told from the rest */ );
  if ( sandM > 0.002 ) {
  vec4 s1 = texture2D( uSandN, p2 / 2.6 ), s2 = texture2D( uSandN, p3 / 0.43 + 0.3 ); vec2 n1 = ( s1.rg - 0.5 ) * 1.8, n2 = ( s2.rg - 0.5 ) * 1.8; float ht = s1.b, g = s2.b, sp = s1.a, spv = s1.a;
#ifndef DM_LITE
  vec4 s3 = texture2D( uSandN, p.yx / 0.091 ), s4 = texture2D( uSandN, p2.yx / 7.9 + 0.17 ); n2 += ( s3.rg - 0.5 ).yx * 1.1; g = 0.6 * g + 0.4 * s3.b; ht = 0.6 * ht + 0.4 * s4.b; sandS = ( s4.rg - 0.5 ).yx * 1.1;
#endif
  /* back into the world's axes (transposed turns) */
  sandS += vec2( 0.829 * n1.x + 0.559 * n1.y, -0.559 * n1.x + 0.829 * n1.y ) + 0.55 * vec2( 0.292 * n2.x + 0.956 * n2.y, -0.956 * n2.x + 0.292 * n2.y );
  float s = y > 1.2 || y < -0.4 ? -30. : sandC( p );
  /* tide: damp sand above the wash with a lobed edge, drier spots first where it lies high */
  float lob = ( a.b - 0.5 ) * 5.5 + ( ht - 0.5 ) * 1.6; float damp = smoothstep( -8.6, -5.4, s + lob ) * 0.75; sandWet = max( damp, smoothstep( 0.1, -0.2, vSandW.y ) );
  vec3 q = mix( vec3( 0.40, 0.305, 0.195 ), vec3( 0.60, 0.485, 0.335 ), clamp( 0.45 * a.b + 0.55 * ht, 0., 1. ) ) * ( 0.80 + 0.36 * g ) * ( 0.82 + 0.36 * ht );
  /* the lines of the last two high waters: weed, and shell broken small */
  vec2 wq = p3, wx = dFdx( p3 ), wy = dFdy( p3 ); float ln = 0., weed = 0.; vec3 wcol = vec3( 0. ); vec4 wg = vec4( 0.5 );
  if ( s > -17. && s < -1.5 ) { vec4 wf = 0.55 * textureGrad( uFoam, wq / 1.37, wx / 1.37, wy / 1.37 ) + 0.45 * textureGrad( uFoam, wq.yx / 0.31, wx.yx / 0.31, wy.yx / 0.31 ); wg = textureGrad( uFoam, wq.yx / 3.9 + 0.4, wx.yx / 3.9, wy.yx / 3.9 ); vec2 lq = vec2( ( s + 6.6 + lob * 0.55 + ( wg.b - 0.5 ) * 2.2 ) / 0.42, ( s + 11.6 + lob * 0.7 + ( wg.b - 0.5 ) * 3. ) / 0.6 ); lq *= lq; /* not pow(): of a negative number it is undefined, black on some cards */ ln = exp( -lq.x ) + 0.55 * exp( -lq.y );
    weed = smoothstep( 0.62, 0.72, wf.a * 0.55 + wf.r * 0.45 + 0.42 * ( ln - 1. ) + 0.25 * ( wg.b - 0.5 ) ) * step( 0.02, ln ); wcol = vec3( 0.055, 0.045, 0.022 ) * ( 0.6 + 1.2 * wf.g ); }
  float near = smoothstep( 1.4, 0.2, abs( s + 6.6 + lob * 0.55 ) );
  if ( spv > 0.1 && s1.b > 0. ) sp = smoothstep( 0.12, 0.3, spv ) * ( 0.35 + 0.65 * near ); else sp = 0.;
#ifndef DM_LITE
  if ( s2.a > 0.15 ) sp = max( sp, smoothstep( 0.15, 0.3, s2.a ) * ( 0.25 + 0.75 * near ) * smoothstep( 0.35, 0.75, wg.b + 0.35 * near ) );
#endif
  q = mix( q, mix( vec3( 0.30, 0.25, 0.22 ), vec3( 0.80, 0.74, 0.65 ), max( s1.a, s2.a ) ), sp );
  q = mix( q, wcol, weed * 0.92 );
  q *= mix( 1., 0.72, sandWet );   /* with the film of water over it (js/shore.js) wet sand is half as bright as dry; darker, it stood as a black border between beach and sea */
  /* tracks */
  vec2 td = abs( p - uTrkB.xy ); float te = max( td.x, td.y ) * uTrkA.x * 2.; if ( uTrkB.z > 0. && te < 0.97 ) { vec2 tu = p * uTrkA.x; float e = uTrkA.y, v = texture2D( uTrk, tu ).r - 0.5, vx = texture2D( uTrk, tu + vec2( e, 0. ) ).r - 0.5, vz = texture2D( uTrk, tu + vec2( 0., e ) ).r - 0.5; float k = uTrkB.z * smoothstep( 0.97, 0.85, te ); sandS = sandS * ( 1. - 0.6 * k * smoothstep( 0., 0.2, abs( v ) ) ) + clamp( vec2( vx - v, vz - v ) * uTrkA.z, -1.1, 1.1 ) * k; q *= 1. + k * min( v * 1.15, 0.25 ); }
  diffuseColor.rgb = mix( diffuseColor.rgb, q * diffuse * uSandD, sandM );
#ifndef DM_LITE
  if ( vSandW.y < -0.1 && uSandK > 0. ) { float c1 = texture2D( uFoam, p2 / 4.3 + vec2( uSandT * 0.011, uSandT * -0.008 ) ).r, c2 = texture2D( uFoam, p3 / 3.7 + vec2( uSandT * -0.010, uSandT * 0.012 ) ).r; float cm = min( c1, c2 ); diffuseColor.rgb *= 0.85 + 2.0 * uSandK * cm * cm * cm * smoothstep( -0.1, -0.7, vSandW.y ) * exp( vSandW.y * 0.09 ); }   /* light gathered by the waves, on the bed */
#endif
  }
  if ( vSandW.y < 0. ) diffuseColor.rgb *= mix( vec3( 1. ), exp( vSandW.y * vec3( 0.13, 0.026, 0.02 ) ), uSandK );   /* red is lost first */
}`)
    .replace('#include <roughnessmap_fragment>', '#include <roughnessmap_fragment>\n roughnessFactor = mix( roughnessFactor, mix( 0.97, 0.62, sandWet ), sandM );')
    .replace('#include <normal_fragment_maps>', `if ( sandM < 0.98 ) {
#include <normal_fragment_maps>
}
if ( sandM > 0.01 ) normal = normalize( mix( normal, normalize( normalize( vNormal ) - ( viewMatrix * vec4( sandS.x, 0., sandS.y, 0. ) ).xyz * 0.62 ), sandM ) );`);
  if (S.mid && !S.lite) sh.fragmentShader = '#define DM_LITE\n' + sh.fragmentShader;   /* two layers of sand instead of four */
  if (S.lite) sh.fragmentShader = '#define DM_LITE\n#define SL_LO\n' + sh.fragmentShader;
}

const MAXP = 120;
export class Beach {
  constructor(W, S, tile, lite) {
    this.W = W; this.S = S; this.lite = lite; const n = (this.n = lite ? 256 : 512); this.data = new Uint8Array(n * n).fill(128); const t = (this.tex = new THREE.DataTexture(this.data, n, n, THREE.RedFormat, THREE.UnsignedByteType)); t.wrapS = t.wrapT = THREE.RepeatWrapping; t.magFilter = t.minFilter = THREE.LinearFilter; t.needsUpdate = true;
    this.tile = { value: tile }; this.map = { value: t }; this.A = { value: new THREE.Vector4(1, 1 / n, 1, 0) }; this.B = { value: new THREE.Vector4(0, 0, 0, 0) }; this.dim = { value: W.moodKey === 'night' ? 0.62 : 1 }; this.tx = 0; this.P = Array.from({ length: MAXP }, () => ({ x: 0, z: 0, r: 0, on: false, wet: 0 })); this.head = 0; this.scan = 0; this.count = 0; this.tail = { x: 0, z: 0, on: false };
  }
  static *make(W, S, lite) { return new Beach(W, S, yield* sandTile(lite), lite); }
  /** size of a cell (m) for a hero of size R, in steps of two, so that it seldom changes; a change wipes the map */
  size(R) { const w = 0.055 * R * 512 / this.n, q = Math.pow(2, Math.round(Math.log2(w))); if (!this.tx || w > this.tx * 1.7 || w < this.tx * 0.55) { this.tx = q; this.data.fill(128); this.tex.needsUpdate = true; for (const p of this.P) p.on = false; this.tail.on = false; } return this.tx; }
  /** f(u, v) -> -1..1 (how deep: -, or raised: +) over a square of half size r (m) turned by yaw */
  stamp(x, z, r, yaw, f) { const n = this.n, tx = this.tx, c = Math.cos(yaw), s = Math.sin(yaw), i0 = Math.floor((x - r) / tx), i1 = Math.ceil((x + r) / tx), j0 = Math.floor((z - r) / tx), j1 = Math.ceil((z + r) / tx), D = this.data; if (i1 - i0 > n / 3) return;
    for (let j = j0; j <= j1; j++) for (let i = i0; i <= i1; i++) { const dx = (i + 0.5) * tx - x, dz = (j + 0.5) * tx - z, h = f((dx * c - dz * s) / r, (dx * s + dz * c) / r); if (h === 0) continue; const o = (((j % n) + n) % n) * n + (((i % n) + n) % n), v = 128 + 127 * h; D[o] = h < 0 ? Math.min(D[o], v) : D[o] < 118 ? D[o] : Math.max(D[o], v); } this.tex.needsUpdate = true; }
  wipe(p) { const n = this.n, tx = this.tx, D = this.data, k = Math.ceil(p.r / tx), a = Math.floor(p.x / tx), b = Math.floor(p.z / tx); for (let j = -k; j <= k; j++) for (let i = -k; i <= k; i++) D[(((b + j) % n + n) % n) * n + (((a + i) % n + n) % n)] = 128; p.on = false; this.tex.needsUpdate = true; }
  /** a foot comes down at (x, z) (js/abilfx.js footstep) */
  print(m, x, z) {
    const S = this.S, G = m.game; if (!(S.w > 0) || !m.isPlayer && G && G.player && Math.hypot(x - G.player.x, z - G.player.z) > 0.4 * this.n * this.tx) return; const y = this.W.heightAt(x, z), c = S.coast(x, z); if (y > 1.9 || c.s > 0.5 || c.s < -60) { this.tail.on = false; return; } if (c.s > S.front(c.l, c.w, this.W.waterMat.uniforms.uTime.value)) return;
    const R = m.R; if (m.isPlayer || !this.tx) this.size(R); const r = 0.42 * R, big = r / this.tx; if (big < 3) return;
    /* a pad, three toes with their claws, the sand pushed up round it */
    this.stamp(x, z, r, m.yaw, (u, v) => { let d = Math.hypot(u / 0.42, (v + 0.32) / 0.5); for (let k = -1; k <= 1; k++) { const a = 0.42 * k, tu = u * Math.cos(a) - (v + 0.25) * Math.sin(a), tv = u * Math.sin(a) + (v + 0.25) * Math.cos(a); d = Math.min(d, Math.hypot(tu / 0.15, (tv - 0.45) / 0.42), Math.hypot(tu / 0.06, (tv - 0.92) / 0.16)); } return d < 1 ? -0.92 * (1 - Math.pow(d, 6)) : d < 1.55 ? 0.42 * Math.sin(Math.PI * (d - 1) / 0.55) : 0; });
    this.note(x, z, r); this.count++;
    if (m.isPlayer) { const T = this.tail, bx = m.x - Math.sin(m.yaw) * 2.3 * R, bz = m.z - Math.cos(m.yaw) * 2.3 * R, d = Math.hypot(bx - T.x, bz - T.z); if (T.on && d < 3 * R && d > 0.1 * R) { const K = Math.ceil(d / (0.12 * R)); for (let k = 0; k <= K; k++) { const f = k / K, tx = T.x + (bx - T.x) * f, tz = T.z + (bz - T.z) * f; if (this.W.heightAt(tx, tz) > 1.9) continue; this.stamp(tx, tz, 0.17 * R, 0, (u, v) => { const q = Math.hypot(u, v); return q < 0.55 ? -0.4 * (1 - (q / 0.55) ** 2) : q < 1 ? 0.16 * Math.sin(Math.PI * (q - 0.55) / 0.45) : 0; }); if (k % 3 === 0) this.note(tx, tz, 0.22 * R); } } T.x = bx; T.z = bz; T.on = true; }
  }
  note(x, z, r) { const p = this.P[this.head]; if (p.on && p.r) this.wipe(p); this.head = (this.head + 1) % MAXP; p.x = x; p.z = z; p.r = r * 1.05; p.on = true; p.wet = 0; }
  update(focus) {
    const t = this.W.waterMat.uniforms.uTime.value, L = this.n * (this.tx || 1), B = this.B.value; this.A.value.set(1 / L, 1 / this.n, 0.5 * 11 /* a print is about 0.1 R deep: half a step of the map over one cell */, 0); B.set(focus.x, focus.z, this.tx ? this.S.w : 0, 0);
    for (let k = 0; k < 3; k++) { const p = this.P[(this.scan = (this.scan + 1) % MAXP)]; if (!p.on) continue; if (Math.max(Math.abs(p.x - focus.x), Math.abs(p.z - focus.z)) > 0.49 * L) { this.wipe(p); continue; } const c = this.S.coast(p.x, p.z); if (c.s > -14 && c.s > this.S.front(c.l, c.w, t) + 0.1) this.wipe(p); }
  }
  dispose() { this.tex.dispose(); }
}
