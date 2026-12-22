// BITE MARKS (owner: the melee lane): temporary bites and bruises in the skin of the GLB monsters, and the cut that lets prey vanish into a mouth piece by piece.
// Soft gore only: torn flesh in the species' own glowing colour, dents and bare wiring on the machine. Marks live on the Monster (m.marks) in the bind space of its model (radii),
// go to the shader as uniforms (uBm...) of the creature shown, and heal by themselves. One shader source for all species: nothing is compiled during play.
import * as THREE from 'three';
import { clamp, smoothstep } from './util.js';
import { LO } from './model_fx.js';
import { sitesOf } from './melee_rig.js';

/** the Gore setting: Soft (default) or Off (no marks, no ichor; the animations stay). Stored in dm_settings.gore by main.js */
export const GORE = { on: true };
try { const s = JSON.parse(localStorage.getItem('dm_settings') || '{}'); GORE.on = !(s && s.gore === 0); } catch (e) { /* no storage */ }
export function setGore(on) { GORE.on = !!on; }

const N = 8, V4 = THREE.Vector4;
/** teeth of the attacker: number of scallops around the bite + how deep they are (fraction), and how much longer than wide it is */
const TEETH = { deepmaw: 11.5, gormaul: 6.3, skritch: 2.2, ferrox: 14.75 }, LONG = { deepmaw: 1.12, gormaul: 1.05, skritch: 1.55, ferrox: 1 };
/** torn flesh, glow, bruise of the victim (linear-ish RGB) */
const FLESH = { deepmaw: [[0.10, 0.055, 0.14], [0.25, 0.85, 1.0], [0.16, 0.08, 0.22]], gormaul: [[0.16, 0.05, 0.045], [1.0, 0.45, 0.12], [0.18, 0.07, 0.13]], skritch: [[0.13, 0.07, 0.05], [0.55, 1.0, 0.25], [0.2, 0.08, 0.16]], ferrox: [[0.02, 0.022, 0.026], [1.0, 0.6, 0.2], [0.03, 0.03, 0.035]] };
const maxMarks = (G) => (LO || (G && (G.quality === 'low' || (G.Q && G.Q.mobile))) ? 3 : N);

/** the uniforms of a creature, shared by all its materials */
export function bmOf(c) {
  if (c.BM) return c.BM; const a = () => Array.from({ length: N }, () => new V4()); const U = (c.BM = { uBmN: { value: 0 }, uBmP: { value: a() }, uBmD: { value: a() }, uBmA: { value: a() }, uBmS: { value: a() }, uBmF: { value: new THREE.Color() }, uBmG: { value: new THREE.Color() }, uBmB: { value: new THREE.Color() }, uBmV: { value: 0 }, uBmT: { value: 0 }, uBmR: { value: 1 }, uBmK: { value: 1 },
    uBmC: { value: new V4(0, 1, 0, 99) }, uBmCc: { value: new V4(0, 0, 0, 0.3) }, uBmCb: { value: -1 }, uBmX: { value: 0 } });
  const f = FLESH[String(c.form.character || '').toLowerCase()] || FLESH.deepmaw; U.uBmF.value.setRGB(...f[0], THREE.LinearSRGBColorSpace); U.uBmG.value.setRGB(...f[1], THREE.LinearSRGBColorSpace); U.uBmB.value.setRGB(...f[2], THREE.LinearSRGBColorSpace); U.uBmV.value = c.form.character === 'FERROX' ? 1 : 0; return U;
}
/** a bite in the skin of v at bind point (x, y, z): radius r, outward normal n, jaw axis a (bind), teeth of species kind, strength 0..1 */
export function addMark(v, x, y, z, r, nx, ny, nz, a, kind, k) {
  if (!GORE.on) return null; const G = v.game, L = v.marks || (v.marks = []), t = G.t, cap = maxMarks(G);
  for (const q of L) { const d = Math.hypot(q.x - x, q.y - y, q.z - z); if (d < 0.55 * Math.max(r, q.r) && kind !== 'skritch') { q.r = Math.min(0.5, Math.max(q.r, r) * 1.08); q.k = Math.max(q.k, k); q.t = t; q.life = lifeOf(v, q.r); return q; } }   /* chewing on the same spot: it gets bigger */
  while (L.length >= cap) { let o = 0, b = 1e9; for (let i = 0; i < L.length; i++) { const w = (L[i].life - (t - L[i].t)) * (0.2 + L[i].r); if (w < b) { b = w; o = i; } } L.splice(o, 1); }
  const q = { x, y, z, r, nx, ny, nz, ax: a.x, ay: a.y, az: a.z, kind, k, t, life: lifeOf(v, r), seed: Math.random(), form: v.model.kz && v.model.kz.cur ? v.model.kz.cur.form : null }; L.push(q); return q;
}
const lifeOf = (v, r) => (20 + 45 * Math.min(0.45, r)) / (1 + 0.35 * ((v.lvl && v.lvl.regen) | 0));
export function clearMarks(m) { if (m.marks) m.marks.length = 0; }
/** every frame, from meleePose: the marks of monster m into the uniforms of the creature c on show */
export function tickMarks(m, c) {
  const U = bmOf(c), G = m.game, L = m.marks; U.uBmT.value = G.t; U.uBmR.value = m.R; if (!L || !L.length || !GORE.on) { U.uBmN.value = 0; if (L && L.length) L.length = 0; return; }
  U.uBmK.value = LO || G.quality === 'low' || (G.Q && G.Q.mobile) ? 0 : 1; let n = 0;
  for (let i = L.length - 1; i >= 0; i--) { const q = L[i], a = (G.t - q.t) / q.life; if (a >= 1 || a < -0.01) { L.splice(i, 1); } }
  for (const q of L) {
    if (n >= N) break; if (q.form !== c.form) reseat(q, c); const s = G.t - q.t, a = s / q.life, pop = Math.min(1, s / 0.12), open = pop * (1 - 0.85 * smoothstep(0.3, 0.92, a)) * smoothstep(1, 0.93, a), br = pop * (1 - smoothstep(0.55, 1, a)), gl = Math.exp(-s / 5) * 0.9 + 0.22 * (1 - smoothstep(0.2, 0.7, a));
    U.uBmP.value[n].set(q.x, q.y, q.z, q.r); U.uBmD.value[n].set(q.nx, q.ny, q.nz, q.k); U.uBmA.value[n].set(q.ax, q.ay, q.az, TEETH[q.kind] || 9.4); U.uBmS.value[n].set(open, br, gl, q.seed + (LONG[q.kind] || 1) * 10); n++;
  }
  U.uBmN.value = n;
}
/** the body changed its form: the mark moves to the nearest skin of the new one */
function reseat(q, c) { q.form = c.form; const S = sitesOf(c); let b = -1, bd = 1e9; for (let i = 0; i < S.n; i++) { const d = (S.P[i * 3] - q.x) ** 2 + (S.P[i * 3 + 1] - q.y) ** 2 + (S.P[i * 3 + 2] - q.z) ** 2; if (d < bd) { bd = d; b = i; } } if (b >= 0) { q.x = S.P[b * 3]; q.y = S.P[b * 3 + 1]; q.z = S.P[b * 3 + 2]; q.nx = S.N[b * 3]; q.ny = S.N[b * 3 + 1]; q.nz = S.N[b * 3 + 2]; } }
/** cut the body along the bind plane n.p = d (what lies beyond is gathered into a torn cap of radius r around (x, y, z), moving with bone b). Off: b < 0 */
export function setCut(c, nx, ny, nz, d, x, y, z, r, b) { const U = bmOf(c); U.uBmC.value.set(nx, ny, nz, d); U.uBmCc.value.set(x, y, z, r); U.uBmCb.value = b; }
export function clearCut(c) { if (c.BM) { c.BM.uBmCb.value = -1; c.BM.uBmX.value = 0; } }

const VDEF = `uniform int uBmN; uniform vec4 uBmP[${N}], uBmD[${N}], uBmA[${N}], uBmS[${N}]; uniform vec4 uBmC, uBmCc; uniform float uBmCb, uBmK; varying vec3 vBmP; varying float vBmQ;
float bmHv( vec3 p ) { return fract( sin( dot( floor( p * 23.0 ), vec3( 12.9898, 78.233, 37.719 ) ) ) * 43758.5453 ); }
`;
const VERT = `
  vBmP = position; vBmQ = 0.0;
  if ( uBmN > 0 && uBmK > 0.0 ) for ( int i = 0; i < ${N}; i ++ ) { if ( i >= uBmN ) break; vec3 bmd = position - uBmP[i].xyz; float bmr = uBmP[i].w, bmq = length( bmd ) / bmr; if ( bmq > 1.9 ) continue; float o = uBmS[i].x;
    transformed += uBmD[i].xyz * bmr * uBmD[i].w * uBmK * ( - 0.42 * o * ( 1.0 - smoothstep( 0.35, 1.0, bmq ) ) + 0.13 * uBmS[i].y * smoothstep( 0.8, 1.15, bmq ) * ( 1.0 - smoothstep( 1.2, 1.9, bmq ) ) ); }
  if ( uBmCb >= 0.0 ) { float bms = dot( transformed, uBmC.xyz ) - uBmC.w; if ( bms > 0.0 ) { vec3 bml = transformed - uBmC.xyz * bms - uBmCc.xyz; float bmn = length( bml ), bmc = uBmCc.w * ( 0.86 + 0.28 * bmHv( position ) ); bml *= min( 1.0, bmc / max( bmn, 1e-5 ) ); float bme = clamp( length( bml ) / max( uBmCc.w, 1e-5 ), 0.0, 1.0 ); transformed = uBmCc.xyz + bml + uBmC.xyz * uBmCc.w * ( 0.3 * ( 1.0 - bme * bme ) + 0.12 * ( bmHv( position.zxy + 3.1 ) - 0.5 ) ); vBmQ = 1.0; } else vBmQ = 1.0 - smoothstep( 0.0, 0.09, - bms ); }
`;
const FDEF = `uniform int uBmN; uniform vec4 uBmP[${N}], uBmD[${N}], uBmA[${N}], uBmS[${N}]; uniform vec3 uBmF, uBmG, uBmB; uniform float uBmV, uBmT, uBmR, uBmX, uBmCb; varying vec3 vBmP; varying float vBmQ; vec3 bmE = vec3( 0.0 );
float bmH1( vec3 p ) { p = fract( p * 0.3183099 + 0.1 ); p *= 17.0; return fract( p.x * p.y * p.z * ( p.x + p.y + p.z ) ); }
float bmN3( vec3 x ) { vec3 i = floor( x ), f = fract( x ); f = f * f * ( 3.0 - 2.0 * f ); return mix( mix( mix( bmH1( i ), bmH1( i + vec3( 1, 0, 0 ) ), f.x ), mix( bmH1( i + vec3( 0, 1, 0 ) ), bmH1( i + vec3( 1, 1, 0 ) ), f.x ), f.y ), mix( mix( bmH1( i + vec3( 0, 0, 1 ) ), bmH1( i + vec3( 1, 0, 1 ) ), f.x ), mix( bmH1( i + vec3( 0, 1, 1 ) ), bmH1( i + vec3( 1, 1, 1 ) ), f.x ), f.y ), f.z ); }
`;
/* colour, roughness and relief of the marks (after the normal map) */
const FRAG = `
  if ( uBmN > 0 ) { float bmH = 0.0; for ( int i = 0; i < ${N}; i ++ ) { if ( i >= uBmN ) break; vec3 bd = vBmP - uBmP[i].xyz; float br = uBmP[i].w; bd /= br; float bl = dot( bd, bd ); if ( bl > 7.5 ) continue;
    vec3 bn = uBmD[i].xyz, ba = normalize( uBmA[i].xyz - bn * dot( bn, uBmA[i].xyz ) ), bb = cross( bn, ba ); float lng = floor( uBmS[i].w ) * 0.1, sd = fract( uBmS[i].w ), o = uBmS[i].x, h = dot( bd, bn );
    vec2 uv = vec2( dot( bd, ba ) / lng, dot( bd, bb ) * lng ); float q = sqrt( dot( uv, uv ) + 0.35 * h * h ), an = atan( uv.y, uv.x ), nt = floor( uBmA[i].w ), am = fract( uBmA[i].w );
    float ns = bmN3( vBmP * ( 7.0 / br ) + sd * 9.0 ), sc = sqrt( abs( sin( an * nt * 0.5 + sd * 3.0 ) ) ), ed = o * ( 0.8 + 0.3 * am * ( sc - 0.35 ) + 0.16 * ( ns - 0.5 ) );
    float cut = o > 0.03 ? 1.0 - smoothstep( ed - 0.05, ed + 0.02, q ) : 0.0, dep = cut * smoothstep( ed, ed * 0.25, q ), rim = ( 1.0 - cut ) * ( 1.0 - smoothstep( ed + 0.02, ed + 0.2, q ) ) * min( 1.0, o * 3.0 );
    float bru = uBmS[i].y * uBmD[i].w * ( 1.0 - smoothstep( 0.7, 1.75 + 0.3 * ns, q ) );
    float pa = ( fract( an * nt / 6.2832 + sd ) - 0.5 ) * 6.2832 / nt * 1.22, pit = uBmS[i].y * ( 1.0 - smoothstep( 0.045, 0.1, length( vec2( ( q - 1.22 ) * 0.7, pa ) ) ) ) * smoothstep( 0.35, 0.55, abs( uv.y ) );
    vec3 dw = normalize( vec3( 0.0, - 1.0, 0.0 ) + bn * bn.y + vec3( 1e-4 ) ); float dy = dot( bd, dw ), dx = dot( bd, cross( bn, dw ) ), st = bmN3( vec3( dx * 5.0, sd * 31.0, dy * 0.5 ) ), drip = uBmS[i].z * ( 1.0 - cut ) * smoothstep( 0.62, 0.72, st ) * smoothstep( 0.3, 0.6, dy ) * ( 1.0 - smoothstep( 0.9 + 1.4 * st, 1.3 + 1.6 * st, dy ) ) * ( 1.0 - smoothstep( 0.55, 0.85, abs( dx ) ) );
    if ( uBmV < 0.5 ) {
      diffuseColor.rgb = mix( diffuseColor.rgb, diffuseColor.rgb * 0.35 + uBmB, 0.8 * bru ); float fb = bmN3( vec3( an * 5.0, q * 3.0, sd * 7.0 ) * vec3( 1.0, 1.0, 1.0 ) + vBmP * 3.0 / br );
      vec3 fl = mix( uBmF * ( 0.7 + 1.7 * fb ), uBmF * 0.25, dep ); diffuseColor.rgb = mix( diffuseColor.rgb, fl, cut ); diffuseColor.rgb = mix( diffuseColor.rgb, uBmF * 0.6, max( pit * 0.85, 0.0 ) ); diffuseColor.rgb = mix( diffuseColor.rgb, uBmG * 0.35 + uBmF, 0.75 * drip );
      roughnessFactor = mix( roughnessFactor, 0.26, max( cut, drip ) ); metalnessFactor *= 1.0 - max( cut, drip );
      bmE += uBmG * ( uBmS[i].z * ( cut * ( 0.10 + 0.55 * fb * fb * ( 1.0 - dep ) + 0.5 * smoothstep( 0.62, 0.8, fb ) ) + 0.5 * rim ) + 0.55 * drip * uBmS[i].z + cut * 0.03 );
    } else {
      float scr = smoothstep( 0.72, 0.9, bmN3( vec3( uv.x * 3.0 + uv.y * 14.0, uv.y * 2.0, sd * 5.0 ) ) ); diffuseColor.rgb *= 1.0 - 0.72 * bru; diffuseColor.rgb = mix( diffuseColor.rgb, vec3( 0.62, 0.6, 0.56 ), max( 0.85 * rim, 0.5 * scr * bru ) ); diffuseColor.rgb = mix( diffuseColor.rgb, uBmF, cut ); diffuseColor.rgb = mix( diffuseColor.rgb, vec3( 0.05 ), pit * 0.9 );
      roughnessFactor = mix( roughnessFactor, 0.3, rim ); float w1 = abs( fract( uv.x * 2.6 + 0.35 * sin( uv.y * 4.0 + sd * 20.0 ) ) - 0.5 ), w2 = abs( fract( uv.y * 2.1 + 0.4 * sin( uv.x * 5.0 + sd * 9.0 ) ) - 0.5 ), fk = 0.55 + 0.45 * step( 0.3, fract( sin( floor( uBmT * 13.0 ) * 12.9 + sd * 78.0 ) * 437.5 ) );
      float wire = cut * ( 1.0 - smoothstep( 0.05, 0.13, w1 ) ), wir2 = cut * ( 1.0 - smoothstep( 0.04, 0.1, w2 ) ); diffuseColor.rgb = mix( diffuseColor.rgb, vec3( 0.25, 0.05, 0.03 ), wire * 0.8 ); diffuseColor.rgb = mix( diffuseColor.rgb, vec3( 0.03, 0.12, 0.2 ), wir2 * 0.8 );
      bmE += uBmG * ( uBmS[i].z + 0.15 ) * o * ( 1.3 * wire * fk * smoothstep( 0.35, 0.8, ns ) + 0.35 * rim * uBmS[i].z + 0.25 * dep * fk ) + vec3( 0.15, 0.7, 1.0 ) * uBmS[i].z * ( 0.9 * wir2 * ( 1.4 - fk ) * smoothstep( 0.5, 0.2, ns ) + 0.4 * drip );
    }
    bmH += br * uBmD[i].w * ( - 0.34 * o * ( 1.0 - smoothstep( ed * 0.3, ed + 0.04, q ) ) + 0.12 * uBmS[i].y * smoothstep( ed, ed + 0.12, q ) * ( 1.0 - smoothstep( 1.0, 1.7, q ) ) - 0.05 * pit + 0.05 * cut * ns ); }
    if ( bmH != 0.0 ) { vec3 sx = dFdx( - vViewPosition ), sy = dFdy( - vViewPosition ), r1 = cross( sy, normal ), r2 = cross( normal, sx ); float dt = dot( sx, r1 ) * faceDirection, hx = dFdx( bmH ) * uBmR, hy = dFdy( bmH ) * uBmR; vec3 g = sign( dt ) * ( hx * r1 + hy * r2 ); normal = normalize( abs( dt ) * normal - clamp( length( g ) > 0.0 ? 1.6 * abs( dt ) / max( length( g ), 1e-9 ) : 1.0, 0.0, 1.0 ) * g ); } }
`;
/* the torn end of a body half eaten, and prey turning to energy (all materials) */
const FCUT = `
  if ( vBmQ > 0.01 && uBmCb >= 0.0 ) { float bf = bmN3( vBmP * 9.0 ); float bk = smoothstep( 0.25, 0.75, vBmQ + 0.35 * ( bf - 0.5 ) ); diffuseColor.rgb = mix( diffuseColor.rgb, uBmF * ( 0.5 + 1.6 * bf ), bk ); roughnessFactor = mix( roughnessFactor, 0.3, bk ); metalnessFactor *= 1.0 - 0.8 * bk; bmE += uBmG * bk * ( 0.12 + 0.75 * smoothstep( 0.55, 0.8, bf ) ); }
  if ( uBmX > 0.0 ) { float bf = bmN3( vBmP * 7.0 + vec3( 0.0, - uBmT * 2.0, 0.0 ) ); float bk = smoothstep( 1.0 - uBmX, 1.25 - uBmX, bf + 0.2 ); diffuseColor.rgb = mix( diffuseColor.rgb, uBmF, bk ); bmE += ( uBmG * 1.2 + 0.15 ) * bk * ( 0.6 + 0.8 * bf ); }
`;
/** Slot materials, at compile time: sh is three's shader object (fragment and vertex sources already carry the pack's and kaijuModel's patches), c the creature. The result must be the same source for every creature of a species: per-creature state goes in uniforms. */
export function bitePatch(sh, mat, c) {
  if (!sh.vertexShader.includes('#include <skinbase_vertex>')) return; Object.assign(sh.uniforms, bmOf(c)); const marks = mat.name === 'skin' || mat.name === 'armor';
  sh.vertexShader = VDEF + sh.vertexShader.replace('#include <begin_vertex>', '#include <begin_vertex>' + VERT).replace('#include <skinbase_vertex>', '#include <skinbase_vertex>\n#ifdef USE_SKINNING\n if ( uBmCb >= 0.0 && dot( position, uBmC.xyz ) > uBmC.w ) { boneMatX = getBoneMatrix( uBmCb ); boneMatY = boneMatX; boneMatZ = boneMatX; boneMatW = boneMatX; }\n#endif');
  sh.fragmentShader = FDEF + sh.fragmentShader.replace('#include <normal_fragment_maps>', '#include <normal_fragment_maps>').replace('#include <lights_physical_fragment>', (marks ? FRAG : '') + FCUT + '#include <lights_physical_fragment>').replace('#include <lights_fragment_begin>', 'totalEmissiveRadiance += bmE;\n#include <lights_fragment_begin>');
}
