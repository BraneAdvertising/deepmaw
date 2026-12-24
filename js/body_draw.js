// BODY, the picture (owner: the body lane): what is missing from a rigged monster. Two kinds of loss, both in the bind space of the model (lengths in radii R):
//   * a LIMB (head, arm, leg, tail) is there up to a point s of its length (0 the joint .. 1 the tip); everything beyond is not drawn, and a ragged cap (meat and bone, or struts and cables) closes the stump;
//   * a WOUND is a bowl eaten out of the skin: the skin inside an ellipsoid is not drawn, a bowl of flesh (or bare frame) stands behind the hole. Bites and burns are the same thing, a burn has heat.
// The skin side is one patch in the materials of js/kaijuModel.js (uniforms only, a cheap branch when the body is whole); bowls and caps of one creature are ONE skinned mesh, hidden when there is nothing.
// Programs are made with the creature (warm / warmDraw), never in play. js/body.js decides what is missing; js/bitemarks.js must have patched the shader before (vBmP, bmE, bmN3).
import * as THREE from 'three';
import { clamp, lerp, smoothstep } from './util.js';
import { LO } from './model_fx.js';
import { skel, sitesOf, siteMat } from './melee_rig.js';
import { GORE, bmOf } from './bitemarks.js';
import { KZN } from '../kaiju/runtime.js';

export const NW = 8, NP = 6;            // wounds and limbs a shader knows
const ANG = 22, SC = 8;                 // points around a bowl or a stump; range of the packed axis points
const V3 = THREE.Vector3, V4 = THREE.Vector4, M4 = THREE.Matrix4;
/** a limb: the bones along it (bind pose), the root bone whose children all belong to it, where it tears when it goes as a whole (share of its length), size of the bone in the stump */
export const LIMB = [
  { id: 'head', root: ['neck_2', 'head'], chain: ['neck_2', 'head', '@anchor_mouth'], s0: 0.13, bone: 0.3 },
  { id: 'armL', root: ['upperarm_L'], chain: ['upperarm_L', 'forearm_L', 'hand_L', 'claws_L'], s0: 0.27, bone: 0.3 },
  { id: 'armR', root: ['upperarm_R'], chain: ['upperarm_R', 'forearm_R', 'hand_R', 'claws_R'], s0: 0.27, bone: 0.3 },
  { id: 'legL', root: ['thigh_L'], chain: ['thigh_L', 'shin_L', 'foot_L', 'toe_L'], s0: 0.3, bone: 0.28 },
  { id: 'legR', root: ['thigh_R'], chain: ['thigh_R', 'shin_R', 'foot_R', 'toe_R'], s0: 0.3, bone: 0.28 },
  { id: 'tail', root: ['tail_1'], chain: [], s0: 0.16, bone: 0.24 },
];
/** colours of the inside: meat dark / light, glow, bone, by species (linear) */
export const MEAT = { deepmaw: [[0.035, 0.006, 0.014], [0.19, 0.03, 0.045], [0.16, 0.75, 1.0], [0.62, 0.66, 0.6]], gormaul: [[0.035, 0.007, 0.004], [0.24, 0.042, 0.02], [1.0, 0.36, 0.06], [0.55, 0.46, 0.36]], skritch: [[0.035, 0.009, 0.008], [0.24, 0.05, 0.04], [0.45, 1.0, 0.16], [0.7, 0.64, 0.46]], ferrox: [[0.012, 0.013, 0.015], [0.16, 0.165, 0.17], [1.0, 0.5, 0.12], [0.42, 0.43, 0.45]], sea: [[0.06, 0.01, 0.012], [0.45, 0.09, 0.1], [0.3, 0.02, 0.02], [0.7, 0.68, 0.6]] };

// ------------------------------------------------------------------------------------------------ the limbs of a form (made once per form)
const _v = new V3(), _w = new V3(), _a = new V3(), _b = new V3(), _q = new THREE.Vector4();
function limbsOf(c) {
  const f = c.form; if (f._bl) return f._bl; const P = (n) => { if (n[0] === '@') { const o = c.scene.getObjectByName(n.slice(1)); if (!o) return null; /* anchors ride on the head: bind position from the posed offset */ const K = skel(c), i = K.bones.findIndex((b) => b.name === 'head'); c.scene.updateMatrixWorld(true); const m = new M4().multiplyMatrices(K.bones[i].matrixWorld, K.boneInverses[i]).invert(); return new V3().setFromMatrixPosition(o.matrixWorld).applyMatrix4(m); } const b = f.bones[n]; return b ? new V3().fromArray(b.position) : null; };
  const K = skel(c), out = []; for (const L of LIMB) {
    let ch = L.chain; if (L.id === 'tail') { ch = Object.keys(f.bones).filter((n) => /^(x_)?tail_\d+$/.test(n)).sort((a, b) => +a.match(/\d+/)[0] - +b.match(/\d+/)[0]); if (!ch.length) { out.push(null); continue; } }
    const root = L.root.find((n) => c.bones[n]); const pts = [], nm = []; for (const n of ch) { const p = P(n); if (p) { pts.push(p); nm.push(n); } } if (!root || pts.length < 2) { out.push(null); continue; }
    const e = pts[pts.length - 1].clone().multiplyScalar(2).sub(pts[pts.length - 2]).sub(pts[pts.length - 1]).normalize(); pts.push(pts[pts.length - 1].clone().addScaledVector(e, L.id === 'head' ? 0.05 : 0.18));   /* a little beyond the last joint: fingers, the tip */
    const len = [0]; for (let i = 1; i < pts.length; i++) len.push(len[i - 1] + pts[i].distanceTo(pts[i - 1])); const tot = len[len.length - 1];
    out.push({ id: L.id, k: out.length, root, pts, len, tot, s0: L.s0, bone: L.bone, bi: nm.map((n) => K.bones.findIndex((b) => b.name === n)).concat(-1).map(((q) => (v) => (v < 0 ? q : (q = v)))(0)) /* what has no bone rides on the last one that has (the head ends in two such points) */, prof: null });
  }
  const own = K.bones.map((b) => { for (let o = b; o; o = o.parent) for (const l of out) if (l && o.name === l.root) return l.k + 1; return 0; }); f._bl = out; out.own = own; return out;
}
/** share of the length (and the axis point) of limb l nearest to the bind point p */
function along(l, p, ax) { let bd = 1e9, s = 0; for (let i = 0; i + 1 < l.pts.length; i++) { const A = l.pts[i], B = l.pts[i + 1], L = l.len[i + 1] - l.len[i]; if (L < 1e-5) continue; _a.subVectors(B, A).divideScalar(L); let t = _b.subVectors(p, A).dot(_a); t = clamp(t, 0, L); _b.copy(A).addScaledVector(_a, t); const d = _b.distanceToSquared(p); if (d < bd) { bd = d; s = (l.len[i] + t) / l.tot; if (ax) ax.copy(_b); } } return s; }
/** the axis at s: point, direction, the segment it lies in */
export function axisAt(l, s, p, d) { const x = s * l.tot; let i = 0; while (i + 2 < l.pts.length && l.len[i + 1] < x) i++; const L = l.len[i + 1] - l.len[i]; p.lerpVectors(l.pts[i], l.pts[i + 1], L > 1e-6 ? (x - l.len[i]) / L : 0); if (d) { d.subVectors(l.pts[i + 1], l.pts[i]).normalize(); if (i > 0 && L > 0) { _a.subVectors(l.pts[i], l.pts[i - 1]).normalize(); const t = (x - l.len[i]) / L; if (t < 0.3) d.lerp(_a, 0.5 - t / 0.6).normalize(); } } return i; }
const PB = 14;
function basis(d, u, v) { u.set(Math.abs(d.y) > 0.8 ? 0 : 0, Math.abs(d.y) > 0.8 ? 0 : 1, Math.abs(d.y) > 0.8 ? 1 : 0); u.addScaledVector(d, -u.dot(d)).normalize(); v.crossVectors(d, u); }
const _u = new V3(), _vv = new V3(), _ax = new V3(), _d = new V3(), _p = new V3();
/** every vertex: the nearest point of its limb's axis and (limb number + place along it). Limb radii by length and angle for the caps */
function limbAttr(c) {
  const B = limbsOf(c), own = B.own, prof = B.map((l) => (l && !l.prof ? new Float32Array(PB * ANG) : null)); let any = false;
  c.scene.traverse((o) => { if (!o.isSkinnedMesh || o.userData.bdOwn) return; const g = o.geometry, a = g.attributes, have = !!a.bdA; const n = a.position.count, D = have ? a.bdA.array : new Int16Array(n * 4), surf = /^(skin|armor)$/.test(o.material.name) && !/ridge|spine|fin|filament|broken|hair|whisk/.test(o.name); if (have && !(surf && prof.some(Boolean))) return; any = true;
    for (let i = 0; i < n; i++) {
      let w = -1, j = 0; for (let q = 0; q < 4; q++) { const x = a.skinWeight.getComponent(i, q); if (x > w) { w = x; j = a.skinIndex.getComponent(i, q); } } const k = own[j] | 0; if (!k) continue; const l = B[k - 1]; _p.fromBufferAttribute(a.position, i); const s = along(l, _p, _ax);
      if (!have) { D[i * 4] = Math.round(_ax.x / SC * 32767); D[i * 4 + 1] = Math.round(_ax.y / SC * 32767); D[i * 4 + 2] = Math.round(_ax.z / SC * 32767); D[i * 4 + 3] = Math.round((k + 0.01 + 0.98 * Math.min(1, s)) / 8 * 32767); }
      if (surf && prof[k - 1]) { axisAt(l, s, _w, _d); basis(_d, _u, _vv); _p.sub(_ax); const r = _p.length(), an = Math.atan2(_p.dot(_vv), _p.dot(_u)), ai = ((Math.round(an / 6.283185 * ANG) % ANG) + ANG) % ANG, si = Math.min(PB - 1, Math.floor(s * PB)); const x = si * ANG + ai; if (r < 0.9 && r > prof[k - 1][x]) prof[k - 1][x] = r; }
    }
    if (!have) g.setAttribute('bdA', new THREE.BufferAttribute(D, 4, true));
  });
  if (any) B.forEach((l, k) => { const p = prof[k]; if (!l || !p) return; /* holes: the mean of the ring, then the neighbours */
    const mean = []; for (let s = 0; s < PB; s++) { let t = 0, n = 0; for (let a = 0; a < ANG; a++) if (p[s * ANG + a] > 0) { t += p[s * ANG + a]; n++; } mean.push(n ? t / n : 0); } for (let s = 1; s < PB; s++) if (!mean[s]) mean[s] = mean[s - 1]; for (let s = PB - 2; s >= 0; s--) if (!mean[s]) mean[s] = mean[s + 1];
    const q = new Float32Array(PB * ANG); for (let s = 0; s < PB; s++) for (let a = 0; a < ANG; a++) { let t = 0, w = 0; for (let e = -2; e <= 2; e++) { const v = p[s * ANG + ((a + e + ANG) % ANG)]; if (v > 0) { const k2 = 1 / (1 + Math.abs(e)); t += v * k2; w += k2; } } q[s * ANG + a] = w ? t / w : mean[s] * 0.95 || 0.1; } l.prof = q; l.mean = mean; });
}
/** radius of limb l at s towards angle index a */
export function limbR(l, s, a) { if (!l.prof) return 0.15; const x = clamp(s * PB - 0.5, 0, PB - 1.001), i = x | 0, t = x - i; return a < 0 ? lerp(l.mean[i], l.mean[i + 1], t) : lerp(l.prof[i * ANG + a], l.prof[(i + 1) * ANG + a], t); }
/** which limb (index, -1 the trunk) a bind point carried by bone `bone` belongs to, and its place along it */
export function limbAt(c, bone, x, y, z, out) { const B = limbsOf(c), K = skel(c), i = K.bones.findIndex((b) => b.name === bone), k = (B.own[i] | 0) - 1; out.k = k; out.s = k >= 0 ? along(B[k], _p.set(x, y, z), null) : 0; return out; }
export const limbs = limbsOf;

// ------------------------------------------------------------------------------------------------ the skin's side of the shader
const VDEF = `attribute vec4 bdA; uniform float uBdOn; uniform vec4 uBdL[${NP}]; varying vec2 vBdK;\n`;
const VERT = `
  vBdK = vec2( - 9.0, 0.0 ); if ( uBdOn > 0.5 && bdA.w > 0.02 ) { float bw = bdA.w * 8.0; int bp = int( floor( bw ) ) - 1; float bs = ( fract( bw ) - 0.01 ) / 0.98; vec4 bl = uBdL[ bp ]; if ( bl.x < 1.0 ) { transformed += ( bdA.xyz * ${SC.toFixed(1)} - position ) * bl.y * smoothstep( bl.w, bl.x, bs ); vBdK = vec2( ( bs - bl.x ) * bl.z, 1.0 ); } }
`;
/* the outline of a wound, the same in the shader and in bowl(): long and narrow along uBdA.xyz (a burn rounder), with a torn, uneven edge. w of uBdD: depth, of uBdA: how sore the skin round it is */
const SX = [0.98, 0.84], SY = [0.42, 0.6];
const SHAPE = `float bdSh( vec3 d, vec4 D, vec4 A, float h, float burn ) { vec3 b = cross( D.xyz, A.xyz ); float u = dot( d, A.xyz ) / mix( ${SX[0].toFixed(2)}, ${SX[1].toFixed(2)}, burn ), v = dot( d, b ) / mix( ${SY[0].toFixed(2)}, ${SY[1].toFixed(2)}, burn ), t = atan( v, u ), s = dot( A.xyz, vec3( 17.0, 29.0, 41.0 ) ), hh = min( h, 0.0 ) / D.w; return sqrt( u * u + v * v + hh * hh ) / ( 1.0 + 0.16 * sin( 2.0 * t + s ) + 0.13 * sin( 5.0 * t + 1.7 * s ) + 0.07 * sin( 8.0 * t + 2.9 * s ) ); }
`;
const shapeR = (w, t) => { const s = w.ax * 17 + w.ay * 29 + w.az * 41; return 1 + 0.16 * Math.sin(2 * t + s) + 0.13 * Math.sin(5 * t + 1.7 * s) + 0.07 * Math.sin(8 * t + 2.9 * s); };
/** the long axis of a wound: along a (any direction, bind space), in the skin */
const _wn = new V3(), _wa = new V3();
export function woundAxis(w, a) { _wn.set(w.nx, w.ny, w.nz).normalize(); _wa.copy(a).addScaledVector(_wn, -a.dot(_wn)); if (_wa.lengthSq() < 1e-4) basis(_wn, _wa, _u); _wa.normalize(); w.ax = _wa.x; w.ay = _wa.y; w.az = _wa.z; }
const FDEF = `uniform float uBdNear; uniform float uBdOn; uniform int uBdN; uniform vec4 uBdH[${NW}], uBdD[${NW}], uBdI[${NW}], uBdA[${NW}]; uniform vec3 uBdF, uBdG; uniform float uBdV, uBdC; varying vec2 vBdK; float bdE = 0.0, bdQ = 0.0; vec2 bdHt = vec2( 0.0 ); float bdB = 0.0;
${SHAPE}`;
/* before the textures: what is gone is gone. bdE: how near the torn edge is, bdHt: heat and char there */
const FCUT = `
  if ( uBdNear > 0.0 && fract( 52.9829189 * fract( dot( gl_FragCoord.xy, vec2( 0.06711056, 0.00583715 ) ) ) ) < uBdNear ) discard;   /* the camera sits in its back (js/camarm.js ownBack) */
  if ( uBdOn > 0.5 ) { float bn = bmN3( vBmP * 17.0 ) - 0.5;
    if ( vBdK.y > 0.001 ) { float k = vBdK.x + 0.05 * bn; if ( k > 0.0 && vBdK.y > 0.5 ) discard; bdE = vBdK.y * smoothstep( - 0.085, - 0.005, k ); }
    for ( int i = 0; i < ${NW}; i ++ ) { if ( i >= uBdN ) break; vec3 d = vBmP - uBdH[i].xyz; float r = uBdH[i].w, h = dot( d, uBdD[i].xyz ); if ( dot( d, d ) > 7.0 * r * r || h > 1.5 * r ) continue; float q = bdSh( d, uBdD[i], uBdA[i], h, uBdI[i].z ) / r; if ( q > 2.6 ) continue;
      float jg = 0.16 * uBdC * bn * ( 1.0 + uBdI[i].z ); if ( q + jg < 1.0 ) discard; float e = 1.0 - smoothstep( 0.0, 0.42, q + 2.2 * jg - 1.0 ); e *= e; bdB = max( bdB, ( 1.0 - smoothstep( 0.1, 1.5, q + 1.1 * bn - 1.0 ) ) * uBdA[i].w ); bdE = max( bdE, e * ( 1.0 - 0.7 * uBdI[i].y ) ); bdHt = max( bdHt, vec2( uBdI[i].x * ( 1.0 - smoothstep( 0.0, 0.5, q + jg - 1.0 ) ), uBdI[i].y * ( 1.0 - smoothstep( 0.15, 1.15, q + 0.5 * bn - 1.0 ) ) ) ); }
  }
`;
const FCOL = `
  if ( bdE > 0.0 || bdHt.x > 0.0 || bdHt.y > 0.0 || bdB > 0.0 ) { float n2 = bmN3( vBmP * 31.0 ); diffuseColor.rgb = mix( diffuseColor.rgb, diffuseColor.rgb * 0.45 + uBdF * 0.12, 0.6 * bdB * ( uBdV > 0.5 ? 0.5 : 1.0 ) );   /* sore skin round it: the edge fades */ diffuseColor.rgb = mix( diffuseColor.rgb, vec3( 0.012, 0.011, 0.012 ) * ( 0.6 + n2 ), 0.93 * bdHt.y ); if ( uBdV > 0.5 ) { diffuseColor.rgb = mix( diffuseColor.rgb, vec3( 0.5, 0.48, 0.45 ) * ( 0.5 + n2 ), 0.75 * bdE * ( 1.0 - bdHt.y ) ); } else diffuseColor.rgb = mix( diffuseColor.rgb, uBdF * ( 0.25 + 0.7 * n2 ), 0.8 * bdE );
    roughnessFactor = mix( mix( roughnessFactor, 0.9, bdHt.y ), 0.34, bdE * 0.8 * ( 1.0 - bdHt.y ) ); metalnessFactor *= 1.0 - 0.7 * max( bdE, bdHt.y ); bmE += vec3( 1.0, 0.24 + 0.4 * bdHt.x, 0.03 + 0.2 * bdHt.x * bdHt.x ) * bdHt.x * bdHt.x * ( 0.5 + 1.8 * smoothstep( 0.35, 0.75, n2 ) ) * 1.6; }
`;
/** js/kaijuModel.js, at compile time, after bitePatch */
export function bodyPatch(sh, mat, c) {
  const U = bodyOf(c); Object.assign(sh.uniforms, U.skin); if (!sh.vertexShader.includes('#include <skinning_vertex>') || !sh.vertexShader.includes('vBmP')) { console.warn('body: shader hook missing'); return; } if (!sh.fragmentShader.includes('vec4 diffuseColor = vec4( diffuse, opacity );')) console.warn('body: cut hook missing');
  sh.vertexShader = VDEF + sh.vertexShader.replace('#include <skinning_vertex>', VERT + '#include <skinning_vertex>');
  sh.fragmentShader = sh.fragmentShader.replace('void main() {', FDEF + 'void main() {').replace('vec4 diffuseColor = vec4( diffuse, opacity );', 'vec4 diffuseColor = vec4( diffuse, opacity );' + FCUT).replace('#include <lights_physical_fragment>', FCOL + '#include <lights_physical_fragment>');
}
/* the shadow of what is left: the same test in the depth pass */
function depthMat(U) {
  const m = new THREE.MeshDepthMaterial({ depthPacking: THREE.RGBADepthPacking }); m.name = 'bodyDepth';
  m.onBeforeCompile = (sh) => { Object.assign(sh.uniforms, U.skin); sh.vertexShader = 'varying vec3 vBmP;\n' + VDEF + sh.vertexShader.replace('#include <skinning_vertex>', 'vBmP = position;' + VERT + '#include <skinning_vertex>'); sh.fragmentShader = `uniform float uBdOn; uniform int uBdN; uniform vec4 uBdH[${NW}], uBdD[${NW}], uBdA[${NW}], uBdI[${NW}]; varying vec3 vBmP; varying vec2 vBdK;\n${SHAPE}` + sh.fragmentShader.replace('#include <map_fragment>', `if ( vBdK.y > 0.5 && vBdK.x > 0.0 ) discard; for ( int i = 0; i < ${NW}; i ++ ) { if ( i >= uBdN ) break; vec3 d = vBmP - uBdH[i].xyz; float h = dot( d, uBdD[i].xyz ); if ( h < 1.5 * uBdH[i].w && bdSh( d, uBdD[i], uBdA[i], h, uBdI[i].z ) < uBdH[i].w ) discard; }\n#include <map_fragment>`); };
  m.customProgramCacheKey = () => 'body-depth2'; return m;
}

// ------------------------------------------------------------------------------------------------ the inside: one material for every bowl, cap and torn piece
const later = (f) => (typeof requestIdleCallback === 'function' ? requestIdleCallback(f, { timeout: 2500 }) : setTimeout(f, 90));
/** aM: x kind (0 meat, 1 bone or strut, 2 torn skin, 3 cable), y depth 0 rim .. 1 bottom, z heat, w char; aB: bind position (noise that sticks to the flesh) */
export function meatMat(U) {
  const m = new THREE.MeshStandardMaterial({ color: 0xffffff, roughness: 0.4, metalness: 0, side: THREE.DoubleSide }); m.name = 'meat';
  m.onBeforeCompile = (sh) => { Object.assign(sh.uniforms, U.meat); sh.vertexShader = 'attribute vec4 aM; attribute vec3 aB; varying vec4 vM; varying vec3 vB;\n' + sh.vertexShader.replace('#include <begin_vertex>', '#include <begin_vertex>\n vM = aM; vB = aB;');
    sh.fragmentShader = `uniform vec3 uMd, uMl, uMg, uMb; uniform float uMv, uMt, uMc; varying vec4 vM; varying vec3 vB; vec3 mE = vec3( 0.0 );
float mh( vec3 p ) { p = fract( p * 0.3183099 + 0.1 ); p *= 17.0; return fract( p.x * p.y * p.z * ( p.x + p.y + p.z ) ); }
float mn( vec3 x ) { vec3 i = floor( x ), f = fract( x ); f = f * f * ( 3.0 - 2.0 * f ); return mix( mix( mix( mh( i ), mh( i + vec3( 1, 0, 0 ) ), f.x ), mix( mh( i + vec3( 0, 1, 0 ) ), mh( i + vec3( 1, 1, 0 ) ), f.x ), f.y ), mix( mix( mh( i + vec3( 0, 0, 1 ) ), mh( i + vec3( 1, 0, 1 ) ), f.x ), mix( mh( i + vec3( 0, 1, 1 ) ), mh( i + vec3( 1, 1, 1 ) ), f.x ), f.y ), f.z ); }
` + sh.fragmentShader.replace('#include <normal_fragment_maps>', `#include <normal_fragment_maps>
  float a1 = mn( vB * 13.0 ), a2 = mn( vB * vec3( 34.0, 21.0, 34.0 ) + a1 * 2.5 ), a3 = mn( vB * 70.0 ), kd = vM.x; float isB = smoothstep( 0.5, 0.95, kd ) * ( 1.0 - smoothstep( 1.05, 1.5, kd ) ), isS = smoothstep( 1.5, 1.95, kd ) * ( 1.0 - smoothstep( 2.05, 2.5, kd ) );
  float dk = 0.35 + 0.65 * ( 1.0 - smoothstep( 0.2, 1.0, vM.y ) ), hgt = 0.0, fd = length( fwidth( vB ) ), q2 = 1.0 - smoothstep( 0.01, 0.03, fd ), q3 = 1.0 - smoothstep( 0.004, 0.012, fd ); a3 = mix( 0.5, a3, q3 ); a2 = mix( 0.5, a2, 0.4 + 0.6 * q2 );   /* far away the fine grain goes: no sparkle */
  if ( uMc < 0.5 ) { diffuseColor.rgb = mix( uMd, uMg * 0.12, 0.5 ); mE += uMg * ( 0.03 + 0.05 * a1 + 0.3 * vM.y * vM.y + 0.35 * isS ); roughnessFactor = 0.55; }
  else if ( uMv < 0.5 ) { float fb = smoothstep( 0.1, 0.9, a2 ); vec3 mt = mix( uMd, uMl, ( 0.2 + 0.5 * fb ) * ( 0.35 + 0.6 * a1 ) ) * dk; mt = mix( mt, uMb * vec3( 0.9, 0.72, 0.5 ), 0.1 * smoothstep( 0.62, 0.8, a1 ) * ( 1.0 - smoothstep( 0.02, 0.3, vM.y ) ) ); vec3 bo = uMb * ( 0.3 + 0.4 * a3 ) * mix( vec3( 1.0 ), vec3( 0.75, 0.35, 0.3 ), 0.65 * smoothstep( 0.45, 0.7, a1 ) ); diffuseColor.rgb = mix( mt, bo, isB ); diffuseColor.rgb = mix( diffuseColor.rgb, uMd * 1.2 + uMl * 0.12 * a2, 0.85 * isS );
    roughnessFactor = mix( mix( 0.7, 0.5 + 0.2 * a3, q2 ), 0.75, max( isB, isS ) ); hgt = 0.02 * ( fb * q2 + 0.35 * a3 * q3 ) + 0.03 * a1 * q2; mE += uMg * smoothstep( 0.66, 0.84, mn( vB * 9.0 + 4.0 ) * 0.7 + 0.45 * fb * vM.y ) * ( 0.16 + 0.3 * vM.y ) * ( 0.8 + 0.2 * sin( uMt * 2.6 + vB.y * 5.0 ) ) * ( 1.0 - isB ); }
  else { float w1 = abs( fract( vB.x * 9.0 + 0.5 * sin( vB.y * 11.0 ) + vB.z * 3.0 ) - 0.5 ), w2 = abs( fract( vB.y * 8.0 + 0.6 * sin( vB.z * 9.0 ) ) - 0.5 ); float g1 = 1.0 - smoothstep( 0.1, 0.17, w1 ), g2 = 1.0 - smoothstep( 0.08, 0.14, w2 ); diffuseColor.rgb = mix( uMd, uMl, 0.25 + 0.6 * a2 ) * dk; diffuseColor.rgb = mix( diffuseColor.rgb, vec3( 0.34, 0.05, 0.03 ), g1 * ( 1.0 - isB ) * step( 0.45, a1 ) ); diffuseColor.rgb = mix( diffuseColor.rgb, vec3( 0.03, 0.12, 0.24 ), g2 * ( 1.0 - isB ) * step( a1, 0.5 ) ); diffuseColor.rgb = mix( diffuseColor.rgb, uMb * ( 0.5 + 0.7 * a3 ), max( isB, 0.8 * isS ) ); metalnessFactor = 0.45; roughnessFactor = mix( 0.7, 0.42 + 0.25 * a3, q2 ); hgt = ( 0.02 * max( g1, g2 ) + 0.012 * a2 ) * q2;
    float fk = step( 0.62, fract( sin( floor( uMt * 11.0 ) * 12.9 + floor( vB.x * 5.0 ) * 7.0 + floor( vB.y * 5.0 ) * 3.0 ) * 437.5 ) ); mE += uMg * ( 0.9 * g1 * step( 0.72, a1 ) * fk + 0.35 * smoothstep( 0.7, 0.9, vM.y ) * a2 ) + vec3( 0.12, 0.5, 1.0 ) * 0.7 * g2 * fk * step( a1, 0.3 ); }
  { float ch = vM.w * ( 0.75 + 0.25 * a2 ); diffuseColor.rgb = mix( diffuseColor.rgb, vec3( 0.013, 0.012, 0.012 ) * ( 0.5 + a3 ), 0.9 * ch ); roughnessFactor = mix( roughnessFactor, 0.92, ch ); mE *= ( 1.0 - 0.8 * ch ) * ( uMv > 0.5 ? max( 0.5, vM.z ) : smoothstep( 0.02, 0.3, vM.z ) );   /* flesh glows only while it is hot */ float ht = vM.z * ( 0.35 + 0.9 * smoothstep( 0.3, 0.75, a1 * 0.6 + a2 * 0.5 ) ); mE += vec3( 1.0, 0.2 + 0.45 * ht, 0.02 + 0.25 * ht * ht ) * ht * ht * 2.6; }
  if ( hgt > 0.0 ) { vec3 sx = dFdx( - vViewPosition ), sy = dFdy( - vViewPosition ); float sc = length( sx ) / max( length( dFdx( vB ) ), 1e-6 ); vec3 r1 = cross( sy, normal ), r2 = cross( normal, sx ); float dt = dot( sx, r1 ); vec3 g = sign( dt ) * ( dFdx( hgt ) * sc * r1 + dFdy( hgt ) * sc * r2 ); normal = normalize( abs( dt ) * normal - 0.6 * g ); }
`).replace('#include <lights_fragment_begin>', 'totalEmissiveRadiance += mE;\n#include <lights_fragment_begin>'); };
  m.customProgramCacheKey = () => 'body-meat5'; return m;
}
export function meatUniforms(sp) { const f = MEAT[sp] || MEAT.deepmaw, C = (a) => ({ value: new THREE.Color().setRGB(a[0], a[1], a[2], THREE.LinearSRGBColorSpace) }); return { uMd: C(f[0]), uMl: C(f[1]), uMg: C(f[2]), uMb: C(f[3]), uMv: { value: sp === 'ferrox' ? 1 : 0 }, uMt: { value: 0 }, uMc: { value: 1 } }; }

const DK = 0.62;   /* how deep a wound is drawn, of the depth the rules give it */
const RW = 7, RS = 8, VW = (RW * (ANG + 1)), VS = (RS * (ANG + 1)), NV = VW * NW + VS * NP;
/** everything the body engine keeps for one creature (made while it loads) */
export function bodyOf(c) {
  if (c.BD) return c.BD; limbAttr(c); const v4 = (n) => Array.from({ length: n }, () => new V4()), sp = c.sp || 'deepmaw', meat = meatUniforms(sp);
  const skin = { uBdNear: { value: 0 }, uBdOn: { value: 0 }, uBdN: { value: 0 }, uBdL: { value: v4(NP) }, uBdH: { value: v4(NW) }, uBdD: { value: v4(NW) }, uBdI: { value: v4(NW) }, uBdA: { value: v4(NW) }, uBdF: meat.uMl, uBdG: meat.uMg, uBdV: meat.uMv, uBdC: { value: 1 } }; for (const q of skin.uBdL.value) q.set(1, 0, 1, 1);
  const U = (c.BD = { skin, meat, on: false, ver: -1, shadow: false }); U.depth = depthMat(U); U.mat = meatMat(U);
  const g = new THREE.BufferGeometry(), F = (n, k) => new THREE.BufferAttribute(new Float32Array(n * k), k).setUsage(THREE.DynamicDrawUsage); g.setAttribute('position', F(NV, 3)); g.setAttribute('normal', F(NV, 3)); g.setAttribute('aB', F(NV, 3)); g.setAttribute('aM', F(NV, 4)); g.setAttribute('skinWeight', F(NV, 4)); g.setAttribute('skinIndex', new THREE.BufferAttribute(new Uint16Array(NV * 4), 4).setUsage(THREE.DynamicDrawUsage));
  g.setIndex(new THREE.BufferAttribute(new Uint16Array((NW * (RW - 1) + NP * (RS - 1)) * ANG * 6), 1).setUsage(THREE.DynamicDrawUsage)); g.setDrawRange(0, 3); g.boundingSphere = new THREE.Sphere(new V3(0, 1, 0), 8);
  let s0 = null; c.scene.traverse((o) => { if (!s0 && o.isSkinnedMesh) s0 = o; }); const me = (U.mesh = new THREE.SkinnedMesh(g, U.mat)); me.name = 'body_inside'; me.userData.bdOwn = true; me.frustumCulled = false; me.castShadow = false; me.receiveShadow = false; me.visible = false; me.bind(s0.skeleton, s0.bindMatrix); s0.parent.add(me); if (s0.parent !== c.scene) { me.position.copy(s0.position); me.quaternion.copy(s0.quaternion); me.scale.copy(s0.scale); }
  return U;
}
export function bodyFree(c) { const U = c.BD; if (!U) return; U.mesh.geometry.dispose(); U.mat.dispose(); U.depth.dispose(); if (U.pm) for (const k in U.pm) U.pm[k].dispose(); }
/* the shadow pass makes one program per number of morph targets (with or without their normals) and per kind of skin (map, side, alpha test): every kind the forms
 * have, on tiny stand-ins whose materials are never let go, so that a loss makes none in play. They are hidden from the main pass: the first one, always visible,
 * turns the others on when the shadow pass reaches it (the list of the main pass is made before that) */
let SW = null; const SIG = ['0n', '1n', '2n', '3n', '4n', '5n', '20n', '1', '4', '5', '11'];
function shadowWarm(c) {
  const z = (q) => new THREE.BufferAttribute(new Float32Array(3 * q), q), geo = (n, nor) => { const g = new THREE.BufferGeometry(); g.setAttribute('position', z(3)); g.setAttribute('normal', z(3)); g.setAttribute('uv', z(2)); g.setAttribute('skinWeight', z(4)); g.setAttribute('skinIndex', new THREE.BufferAttribute(new Uint16Array(12), 4)); if (n) { g.morphAttributes.position = Array.from({ length: n }, () => z(3)); if (nor) g.morphAttributes.normal = Array.from({ length: n }, () => z(3)); g.morphTargetsRelative = true; } g.boundingSphere = new THREE.Sphere(new V3(), 1); return g; };
  if (!SW) { SW = { g: new THREE.Group(), seen: new Set(), kinds: new Map(), sk: new THREE.Skeleton([new THREE.Bone()]), tex: new THREE.DataTexture(new Uint8Array([255, 255, 255, 255]), 1, 1) }; SW.tex.needsUpdate = true;
    const t = new THREE.Mesh(geo(0, false), new THREE.MeshBasicMaterial({ colorWrite: false, depthWrite: false })); t.castShadow = true; t.frustumCulled = false; t.onBeforeShadow = () => { for (const k of SW.kinds.values()) k.vis.visible = true; }; SW.g.add(t); }
  const kinds = new Set(), want = SIG.slice();
  c.scene.traverse((o) => { if (!o.isSkinnedMesh || o.userData.bdOwn || !o.castShadow) return; const a = o.geometry.morphAttributes, m = o.material; want.push((a.position ? a.position.length : 0) + (a.normal || !a.position ? 'n' : ''));
    const s = [m.map ? 1 : 0, m.side, m.shadowSide, m.alphaTest > 0 ? m.alphaTest : 0].join(); kinds.add(s); if (SW.kinds.has(s)) return; const v = () => ({ value: 0 }), v4 = (n) => ({ value: Array.from({ length: n }, () => new V4()) });
    SW.kinds.set(s, { vis: new THREE.MeshBasicMaterial({ map: m.map ? SW.tex : null, side: m.side, shadowSide: m.shadowSide, alphaTest: m.alphaTest }), dep: depthMat({ skin: { uBdOn: v(), uBdN: v(), uBdL: v4(NP), uBdH: v4(NW), uBdD: v4(NW), uBdI: v4(NW), uBdA: v4(NW) } }) }); });
  for (const s of kinds) for (const k of want) { if (SW.seen.has(s + '|' + k)) continue; SW.seen.add(s + '|' + k); const K = SW.kinds.get(s), o = new THREE.SkinnedMesh(geo(parseInt(k, 10), k.endsWith('n')), K.vis); o.customDepthMaterial = K.dep; o.castShadow = true; o.frustumCulled = false; o.userData.bdOwn = true; o.bind(SW.sk, new M4()); SW.g.add(o); }
  for (const k of SW.kinds.values()) k.vis.visible = false; c.scene.add(SW.g);
}
/** behind the loader: show everything once, so that the programs (inside, torn pieces, shadow) exist. Returns the undo */
export function bodyWarm(c) {
  const U = bodyOf(c); U.mesh.visible = true; shadowWarm(c); const g = new THREE.Group(), t = new THREE.BufferGeometry(), z = (n) => new THREE.BufferAttribute(new Float32Array(3 * n), n); t.setAttribute('position', z(3)); t.setAttribute('normal', z(3)); t.setAttribute('uv', z(2)); t.setAttribute('aB', z(3)); t.setAttribute('aM', z(4));
  for (const m of [propMat(c, 'skin'), propMat(c, 'hard'), U.mat]) { const o = new THREE.Mesh(t, m); o.frustumCulled = false; o.castShadow = true; if (m !== U.mat) o.customDepthMaterial = PDEP; o.receiveShadow = m === U.mat; g.add(o); } c.scene.add(g); return () => { U.mesh.visible = false; c.scene.remove(g); t.dispose(); if (SW && SW.g.parent) SW.g.parent.remove(SW.g); };
}

// ------------------------------------------------------------------------------------------------ bowls
const _n = new V3(), _t1 = new V3(), _t2 = new V3(), _e1 = new V3(), _e2 = new V3(), _h = new V3(), _tv = new V3(), _qv = new V3(), hsh = (a, b) => { const x = Math.sin(a * 127.1 + b * 311.7) * 43758.5453; return x - Math.floor(x); };
function frame(w) { if (w && w.ax !== undefined) { _t1.set(w.ax, w.ay, w.az); _t2.crossVectors(_n, _t1); } else basis(_n, _t1, _t2); }
/** height of the skin around a wound: ANG rays along -n at distance r from its middle, against the triangles near it. Once per wound */
export function rimOf(c, x, y, z, nx, ny, nz, r, w = null) {
  const T = [], R2 = (2.1 * r) ** 2; let lod = 9; c.scene.traverse((o) => { if (o.isSkinnedMesh && o.userData.lod !== undefined && o.userData.lod < lod) lod = o.userData.lod; }); if (LO) lod = Math.max(lod, 1);
  c.scene.traverse((o) => { if (!o.isSkinnedMesh || o.userData.bdOwn || o.userData.lod !== lod || !/^(skin|armor)$/.test(o.material.name) || /broken/.test(o.name)) return; const p = o.geometry.attributes.position, ix = o.geometry.index; if (!ix) return; const A = p.array, st = p.isInterleavedBufferAttribute ? 0 : 3, I = ix.array; for (let i = 0; i < I.length; i += 3) { let hit = false; for (let k = 0; k < 3 && !hit; k++) { const j = I[i + k], X = st ? A[j * 3] : p.getX(j), Y = st ? A[j * 3 + 1] : p.getY(j), Z = st ? A[j * 3 + 2] : p.getZ(j); if ((X - x) ** 2 + (Y - y) ** 2 + (Z - z) ** 2 < R2) hit = true; } if (hit) for (let k = 0; k < 3; k++) T.push(p.getX(I[i + k]) - x, p.getY(I[i + k]) - y, p.getZ(I[i + k]) - z); } });
  _n.set(nx, ny, nz); frame(w); const kx = w ? SX[w.kind === 'burn' ? 1 : 0] : 1, ky = w ? SY[w.kind === 'burn' ? 1 : 0] : 1; const out = new Float32Array(ANG).fill(-99);
  for (let a = 0; a < ANG; a++) { const th = a / ANG * 6.283185, sr = w ? r * shapeR(w, th) : r; _p.copy(_t1).multiplyScalar(Math.cos(th) * sr * kx).addScaledVector(_t2, Math.sin(th) * sr * ky).addScaledVector(_n, 1.4 * r); let best = -99;   /* Moeller-Trumbore, ray down -n */
    for (let i = 0; i < T.length; i += 9) { _e1.set(T[i + 3] - T[i], T[i + 4] - T[i + 1], T[i + 5] - T[i + 2]); _e2.set(T[i + 6] - T[i], T[i + 7] - T[i + 1], T[i + 8] - T[i + 2]); _h.crossVectors(_n, _e2).negate(); const det = _e1.dot(_h); if (Math.abs(det) < 1e-9) continue; const f = 1 / det; _tv.set(_p.x - T[i], _p.y - T[i + 1], _p.z - T[i + 2]); const u = f * _tv.dot(_h); if (u < 0 || u > 1) continue; _qv.crossVectors(_tv, _e1); const v = -f * _n.dot(_qv); if (v < 0 || u + v > 1) continue; const t = f * _e2.dot(_qv); if (t < 0) continue; const h = 1.4 * r - t; if (h > best) best = h; }
    out[a] = best; }
  let any = false; for (let a = 0; a < ANG; a++) if (out[a] > -1.2 * r) any = true; if (!any) out.fill(-0.1 * r); for (let k = 0; k < ANG; k++) for (let a = 0; a < ANG; a++) if (out[a] < -1.2 * r) { const l = out[(a + ANG - 1) % ANG], q = out[(a + 1) % ANG]; if (l > -1.2 * r || q > -1.2 * r) out[a] = l > -1.2 * r && q > -1.2 * r ? 0.5 * (l + q) : 0.9 * Math.max(l, q) - 0.06 * r; }
  const s = out.slice(); for (let a = 0; a < ANG; a++) out[a] = 0.5 * s[a] + 0.25 * (s[(a + 1) % ANG] + s[(a + ANG - 1) % ANG]); return out;
}
let vi = 0, ii = 0;
function put(g, x, y, z, nx, ny, nz, kind, dep, heat, char, I, W) { const A = g.attributes, i = vi++, j = i * 3, k = i * 4; const P = A.position.array, N = A.normal.array, B = A.aB.array, M = A.aM.array; P[j] = B[j] = x; P[j + 1] = B[j + 1] = y; P[j + 2] = B[j + 2] = z; const l = Math.hypot(nx, ny, nz) || 1; N[j] = nx / l; N[j + 1] = ny / l; N[j + 2] = nz / l; M[k] = kind; M[k + 1] = dep; M[k + 2] = heat; M[k + 3] = char; if (I) { const S = A.skinIndex.array, X = A.skinWeight.array; for (let q = 0; q < 4; q++) { S[k + q] = I[q]; X[k + q] = W[q]; } } }
function weave(g, v0, rings, flip) { const I = g.index.array, n = ANG + 1; for (let r = 0; r + 1 < rings; r++) for (let a = 0; a < ANG; a++) { const p = v0 + r * n + a, q = p + n; if (flip) { I[ii++] = p; I[ii++] = q; I[ii++] = p + 1; I[ii++] = p + 1; I[ii++] = q; I[ii++] = q + 1; } else { I[ii++] = p; I[ii++] = p + 1; I[ii++] = q; I[ii++] = p + 1; I[ii++] = q + 1; I[ii++] = q; } } }
/** the bowl of wound w: { x y z, nx ny nz, r (now), r0 (when rim was measured), dk (depth / r), rim, seed, heat, char, I, W } */
function bowl(g, w) {
  _n.set(w.nx, w.ny, w.nz); if (w.ax === undefined) woundAxis(w, _t1.set(0.3, 1, 0.2)); frame(w); const bu = w.kind === 'burn' ? 1 : 0, kx = SX[bu], ky = SY[bu]; const v0 = vi, r = w.r, D = DK * w.dk * r, k = r / w.r0, gore = GORE.on;
  for (let R = 0; R < RW; R++) for (let a = 0; a <= ANG; a++) {
    const A = a % ANG, th = A / ANG * 6.283185, rim = clamp(w.rim[A] * k, -0.8 * D, 1.1 * r), j = hsh(A + 1, w.seed), j2 = hsh(A * 3 + 7, w.seed + R); let h, q, kind = 0, dep;
    if (R === 0) { h = rim - 0.05 * r; q = 1.12; kind = 2; dep = 0; } else if (R === 1) { const f = gore && j > 0.6 ? j - 0.6 : 0; /* a shred of hide here and there, no lip all round */ h = rim + (0.35 * f - 0.015) * r; q = 1.02 - 0.5 * f; kind = 2; dep = 0.05; } else { const u = (R - 1.4) / (RW - 2.4); h = lerp(rim, -D, Math.pow(Math.max(0, u), 0.8)); q = h > 0 ? 1.03 : Math.sqrt(Math.max(0, 1 - (h / D) ** 2)) * 1.03; if (R === RW - 1) q = 0; else if (gore) { q *= 0.93 + 0.1 * j2; h += (j2 - 0.5) * 0.1 * r; } dep = (R - 1) / (RW - 2); }
    const sr = shapeR(w, th), c = Math.cos(th) * kx * sr, s = Math.sin(th) * ky * sr, rx = (_t1.x * c + _t2.x * s), ry = (_t1.y * c + _t2.y * s), rz = (_t1.z * c + _t2.z * s), nr = R < 1 ? 0.2 : R === 1 ? 0.6 : -q, nu = R < 2 ? 0.8 : clamp(0.25 + dep, 0.2, 1);
    put(g, w.x + rx * q * r + _n.x * h, w.y + ry * q * r + _n.y * h, w.z + rz * q * r + _n.z * h, rx * nr + _n.x * nu, ry * nr + _n.y * nu, rz * nr + _n.z * nu, kind, dep, R < 1 ? 0.3 * w.heat : w.heat * (0.6 + 0.4 * dep), w.char * (R < 1 ? 1 : 0.8 - 0.4 * dep), w.I, w.W);
  }
  weave(g, v0, RW, false);
}
const _I = [0, 0, 0, 0], _W = [1, 0, 0, 0];
/** the cap of limb l cut at s; k: how thick the new flesh is (1 full), heat: burned off, dir -1: the other half (the torn piece) */
function cap(g, l, s, k, heat, seed, dir = 1) {
  const v0 = vi, seg = axisAt(l, s, _ax, _d), gore = GORE.on, m = limbR(l, s, -1) * k; basis(_d, _u, _vv); const x = s * l.tot, L = Math.max(1e-4, l.len[seg + 1] - l.len[seg]), t = (x - l.len[seg]) / L; _I[0] = l.bi[seg]; _I[1] = l.bi[Math.max(0, seg - 1)]; _W[1] = seg > 0 ? 0.5 * (1 - smoothstep(0, 0.22, t)) : 0; _W[0] = 1 - _W[1]; _I[2] = l.bi[Math.min(l.bi.length - 1, seg + 1)]; _W[2] = l.bi[seg + 1] >= 0 && seg + 2 < l.pts.length ? 0.5 * smoothstep(0.82, 1, t) : 0; _W[0] = Math.max(0, _W[0] - _W[2]);
  const mach = g.mach, bn = l.bone * m * (mach ? 1 : 0.55), bl = gore ? (mach ? 0.35 + 0.75 * hsh(seed, 3) : 0.02 + 0.12 * hsh(seed, 3)) * m : 0.02, sl = gore ? (mach ? 0.12 : 0.34) * m : 0, sa = hsh(seed, 5) * 6.283;   /* flesh: no dowel of bone, a splinter deep in it; the tear runs askew and in lumps */
  for (let R = 0; R < RS; R++) for (let a = 0; a <= ANG; a++) {
    const A = a % ANG, th = A / ANG * 6.283185, r = limbR(l, s, A) * k, j = hsh(A + 1, seed), j2 = hsh(A * 5 + R * 11, seed); let q, h, kind = 0, dep = 0, nr = 0, nu = 1;
    if (R === 0) { q = r * 1.03 + 0.004; h = -0.055 - 0.05 * j; kind = 2; nr = 1; nu = 0.1; } else if (R === 1) { q = r * (1.05 + 0.05 * j); h = gore ? 0.02 + (mach ? 0.2 : 0.42) * j * j * m : 0; q -= mach ? 0 : 0.3 * j * j * r; /* rags of hide hang over it */ kind = 2; nr = 0.9; nu = 0.5; } else if (R === 2) { q = r * (mach ? 0.9 : 0.86); h = gore ? (0.05 + 0.1 * j2) * m : 0.02 * m; kind = 0; dep = 0.12; nr = -0.1; } else if (R === 3) { q = r * 0.62; h = gore ? (-0.12 + 0.3 * j2) * m : 0.06 * m; dep = 0.3; } else if (R === 4) { q = bn * 1.25; h = gore ? (-0.1 + 0.14 * j2) * m : 0.09 * m; dep = 0.55; nr = 0.4; } else if (R === 5) { q = bn; h = 0.02 * m; kind = gore ? 1 : 0; dep = 0.2; nr = 1; nu = 0.2; } else if (R === 6) { q = bn * 0.86; h = bl * (0.75 + 0.35 * j); kind = gore ? 1 : 0; dep = 0; nr = 0.8; nu = 0.6; } else { q = 0; h = bl * 0.6; kind = gore ? 1 : 0; dep = 0.5; }
    const c = Math.cos(th), sn = Math.sin(th), rx = _u.x * c + _vv.x * sn, ry = _u.y * c + _vv.y * sn, rz = _u.z * c + _vv.z * sn; if (R > 1 && sl) h += sl * Math.min(1, q / Math.max(1e-4, r)) * (0.62 * Math.sin(th + sa) + 0.38 * Math.sin(3 * th + 2.3 * sa) + 0.25 * Math.sin(5 * th + 4.1 * sa)) - (mach ? 0 : 0.16 * m * (1 - Math.min(1, q / Math.max(1e-4, r)))); h *= dir; const N = nu * dir;
    put(g, _ax.x + rx * q + _d.x * h, _ax.y + ry * q + _d.y * h, _ax.z + rz * q + _d.z * h, rx * nr + _d.x * N, ry * nr + _d.y * N, rz * nr + _d.z * N, kind, dep, heat, heat > 0.02 || seed < 0 ? 0.7 : 0, _I, _W);
  }
  weave(g, v0, RS, dir > 0);
}

// ------------------------------------------------------------------------------------------------ the state of the body into the creature on show
/** b: the record of js/body.js { L: [{ len, cut, k, heat, seed } x 6], W: wounds, ver }. Called every frame; nothing is written unless something changed */
export function drawBody(c, b, G) {
  const U = c.BD; if (!U) return; const S = U.skin, any = !!b && (b.n > 0 || b.W.length > 0); if (!any) { if (U.on) { U.on = false; S.uBdOn.value = 0; S.uBdN.value = 0; U.mesh.visible = false; for (const q of S.uBdL.value) q.set(1, 0, 1, 1); shadows(c, false); } return; }
  U.meat.uMt.value = G.t; if (U.on && U.ver === b.ver && U.b === b && U.go === GORE.on) return; U.on = true; U.b = b; U.ver = b.ver; U.go = GORE.on; U.meat.uMc.value = GORE.on ? 1 : 0; S.uBdC.value = GORE.on ? 1 : 0.15; S.uBdOn.value = 1; const B = limbsOf(c), g = U.mesh.geometry; g.mach = U.meat.uMv.value > 0.5; vi = ii = 0;
  for (let k = 0; k < NP; k++) { const l = B[k], p = b.L[k], q = S.uBdL.value[k]; if (!l || !p || p.len >= 1) { q.set(1, 0, 1, 1); continue; } const s = p.len, thin = p.len > p.cut + 0.02 ? p.thin : 0; q.set(s, thin, l.tot, Math.max(0, p.cut - 0.05)); cap(g, l, s, 1 - thin, p.heat || 0, p.seed); }
  const mx = LO ? 4 : NW; let n = 0; for (const w of b.W) { if (n >= mx || w.r < 0.012) continue; S.uBdH.value[n].set(w.x, w.y, w.z, w.r); if (w.ax === undefined) woundAxis(w, _t1.set(0.3, 1, 0.2)); S.uBdD.value[n].set(w.nx, w.ny, w.nz, DK * w.dk); S.uBdI.value[n].set(w.heat, w.char, w.kind === 'burn' ? 1 : 0, w.seed); S.uBdA.value[n].set(w.ax, w.ay, w.az, clamp(w.r / Math.max(0.02, w.r1 || w.r), 0, 1)); bowl(g, w); n++; }
  S.uBdN.value = n; for (const k of ['position', 'normal', 'aB', 'aM', 'skinIndex', 'skinWeight']) g.attributes[k].needsUpdate = true; g.index.needsUpdate = true; g.setDrawRange(0, ii); U.mesh.visible = ii > 0; shadows(c, true);
}
function shadows(c, on) { const U = c.BD; if (U.shadow === on) return; U.shadow = on; c.scene.traverse((o) => { if (o.isSkinnedMesh && !o.userData.bdOwn && o.castShadow) o.customDepthMaterial = on ? U.depth : o.userData.dep; }); }
/** weights and place of a wound on creature c at its skin point i */
export function woundAt(c, w, i) { const S = sitesOf(c); w.I = [0, 1, 2, 3].map((q) => S.I[i * 4 + q]); w.W = [0, 1, 2, 3].map((q) => S.W[i * 4 + q]); w.form = c.form; if (w.ax === undefined) woundAxis(w, _tv.set(0.3, 1, 0.2)); w.rim = rimOf(c, w.x, w.y, w.z, w.nx, w.ny, w.nz, w.r, w); w.r0 = w.r; w.bone = S.bone[i]; return w; }
export function nearSite(c, x, y, z) { const S = sitesOf(c); let b = -1, bd = 1e9; for (let i = 0; i < S.n; i++) { const d = (S.P[i * 3] - x) ** 2 + (S.P[i * 3 + 1] - y) ** 2 + (S.P[i * 3 + 2] - z) ** 2; if (d < bd) { bd = d; b = i; } } return b; }

// ------------------------------------------------------------------------------------------------ the torn piece: the real limb (or patch of hide), frozen in the pose it had
/* the shadow of a torn piece: a material of its own, compiled by bodyWarm. three.js shares one among all plain meshes and may link its two-sided variant only when the first piece flies */
const PDEP = new THREE.MeshDepthMaterial({ depthPacking: THREE.RGBADepthPacking, side: THREE.DoubleSide });
/** plain materials of the piece, with the creature's own textures */
export function propMat(c, name) {
  const U = bodyOf(c), P = U.pm || (U.pm = {}); if (P[name]) return P[name]; const s = c.mats.find((m) => m.name === name) || c.mats[0]; const m = (P[name] = new THREE.MeshStandardMaterial({ map: s.map, normalMap: s.normalMap, roughnessMap: s.roughnessMap, metalnessMap: s.metalnessMap, emissiveMap: s.emissiveMap, emissive: 0xffffff, emissiveIntensity: 0.35, roughness: s.roughness, metalness: s.metalness, side: THREE.DoubleSide })); m.name = 'piece_' + name;
  m.onBeforeCompile = (sh) => { sh.fragmentShader = KZN + sh.fragmentShader.replace('#include <normal_fragment_maps>', THREE.ShaderChunk.normal_fragment_maps.split('texture2D( normalMap, vNormalMapUv ).xyz').join('kzN( texture2D( normalMap, vNormalMapUv ).xyz )')); }; m.customProgramCacheKey = () => 'kz-piece'; return m;   /* SPEED: normal maps without blue (js/bc7.js) */
}
const _m = new M4(), _mb = new M4(), _mi = new M4();
/** limb k from s on (or, k < 0, the hide inside wound w) as a Group in a frame at the tear: +X along the limb (or out of the skin), 1 unit = the victim's R. Null when there is nothing */
export function tearOff(c, k, s, w, R) {
  const B = limbsOf(c), l = k >= 0 ? B[k] : null, K = skel(c); if (k >= 0 && !l) return null; let lod = 9; c.scene.traverse((o) => { if (o.isSkinnedMesh && o.visible && o.userData.lod !== undefined && o.userData.lod < lod) lod = o.userData.lod; }); if (lod > 2) lod = 1; const want = Math.max(1, lod); /* never the finest skin (js/flesh.js): a piece has 9000 triangles at most */ c.scene.updateMatrixWorld(true);
  /* the frame: where it tears, in the world */
  const mats = K.bones.map((b, i) => new M4().multiplyMatrices(b.matrixWorld, K.boneInverses[i])), org = new V3(), dir = new V3(); if (l) { const sg = axisAt(l, s, _ax, _d), mm = mats[l.bi[sg]]; org.copy(_ax).applyMatrix4(mm); axisAt(l, 1, _p, null); let n = l.bi.length - 1; dir.copy(_p).applyMatrix4(mats[l.bi[n]]).sub(org); if (dir.length() < 0.05 * R) dir.copy(_d).transformDirection(mm); dir.normalize(); } else { siteBlend(mats, w, _m); org.set(w.x, w.y, w.z).applyMatrix4(_m); dir.set(w.nx, w.ny, w.nz).transformDirection(_m); }
  const y = new V3(0, 1, 0); if (Math.abs(dir.y) > 0.9) y.set(1, 0, 0); const z = new V3().crossVectors(dir, y).normalize(); y.crossVectors(z, dir); _mi.makeBasis(dir, y, z).setPosition(org).scale(_v.set(R, R, R)); const X = _mi.clone(); _mi.invert();
  const out = { skin: [[], [], []], hard: [[], [], []] }, N = new V3(); let tris = 0;
  c.scene.traverse((o) => { if (!o.isSkinnedMesh || o.userData.bdOwn || o.userData.lod !== want || (want === lod && !o.visible) || /broken/.test(o.name)) return; const a = o.geometry.attributes, I = o.geometry.index && o.geometry.index.array; if (!I || !a.uv) return; const T = o.material.name === 'skin' || o.material.name === 'armor' || o.material.name === 'mouth' ? out.skin : out.hard;
    const inn = (i) => { if (l) { const q = a.bdA.getW(i) * 8; return Math.floor(q) === k + 1 && (q - Math.floor(q) - 0.01) / 0.98 > s; } _p.set(a.position.getX(i) - w.x, a.position.getY(i) - w.y, a.position.getZ(i) - w.z); const h = _p.x * w.nx + _p.y * w.ny + _p.z * w.nz; return h > -0.6 * w.r && h < 1.4 * w.r && _p.lengthSq() - h * h < 1.15 * w.r * w.r; };
    for (let i = 0; i < I.length; i += 3) { if (!inn(I[i]) || !inn(I[i + 1]) || !inn(I[i + 2])) continue; if (++tris > 9000) return; for (let q = 0; q < 3; q++) { const j = I[i + q]; const e = _m.elements; for (let r = 0; r < 16; r++) e[r] = 0; for (let b = 0; b < 4; b++) { const x = a.skinWeight.getComponent(j, b); if (x > 0) { const f = mats[a.skinIndex.getComponent(j, b)].elements; for (let r = 0; r < 16; r++) e[r] += f[r] * x; } } _p.fromBufferAttribute(a.position, j).applyMatrix4(_m).applyMatrix4(_mi); N.fromBufferAttribute(a.normal, j).transformDirection(_m).transformDirection(_mi); T[0].push(_p.x, _p.y, _p.z); T[1].push(N.x, N.y, N.z); T[2].push(a.uv.getX(j), a.uv.getY(j)); } }
  });
  const grp = new THREE.Group(); let mx = 0; for (const n of ['skin', 'hard']) { const T = out[n]; if (!T[0].length) continue; const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.Float32BufferAttribute(T[0], 3)); g.setAttribute('normal', new THREE.Float32BufferAttribute(T[1], 3)); g.setAttribute('uv', new THREE.Float32BufferAttribute(T[2], 2)); g.computeBoundingSphere(); for (let i = 0; i < T[0].length; i += 3) if (T[0][i] > mx) mx = T[0][i]; const o = new THREE.Mesh(g, propMat(c, n)); o.castShadow = true; o.customDepthMaterial = PDEP; grp.add(o); }
  /* the raw side */
  { const n = l ? VS : VW, g = new THREE.BufferGeometry(), F = (q) => new THREE.BufferAttribute(new Float32Array(n * q), q); g.setAttribute('position', F(3)); g.setAttribute('normal', F(3)); g.setAttribute('aB', F(3)); g.setAttribute('aM', F(4)); g.setIndex(new THREE.BufferAttribute(new Uint16Array(((l ? RS : RW) - 1) * ANG * 6), 1)); vi = ii = 0; const fake = { mach: bodyOf(c).meat.uMv.value > 0.5, attributes: { ...g.attributes, skinIndex: { array: new Uint16Array(n * 4) }, skinWeight: { array: new Float32Array(n * 4) } }, index: g.index }; if (l) cap(fake, l, s, 1, 0, Math.random() * 9 + 1, -1); else bowl(fake, w);
    const P = g.attributes.position, Q = g.attributes.normal, SI = fake.attributes.skinIndex.array, SW = fake.attributes.skinWeight.array; for (let i = 0; i < n; i++) { const e = _m.elements; for (let r = 0; r < 16; r++) e[r] = 0; for (let b = 0; b < 4; b++) { const x = SW[i * 4 + b]; if (x > 0) { const f = mats[SI[i * 4 + b]].elements; for (let r = 0; r < 16; r++) e[r] += f[r] * x; } } _p.fromBufferAttribute(P, i).applyMatrix4(_m).applyMatrix4(_mi); P.setXYZ(i, _p.x, _p.y, _p.z); _p.fromBufferAttribute(Q, i).transformDirection(_m).transformDirection(_mi); if (!l) _p.negate(); Q.setXYZ(i, _p.x, _p.y, _p.z); }
    g.computeBoundingSphere(); const o = new THREE.Mesh(g, bodyOf(c).mat); o.receiveShadow = true; grp.add(o); }
  if (!l) mx = 0.6 * w.r; grp.userData = { frame: X, len: mx, limb: k, dispose() { for (const o of grp.children) o.geometry.dispose(); } }; return grp;
}
function siteBlend(mats, w, out) { const e = out.elements; for (let r = 0; r < 16; r++) e[r] = 0; for (let b = 0; b < 4; b++) if (w.W[b] > 0) { const f = mats[w.I[b]].elements; for (let r = 0; r < 16; r++) e[r] += f[r] * w.W[b]; } return out; }
/** world point of a limb's cut (or any s) on the posed creature */
export function limbPoint(c, k, s, p, d) { const l = limbsOf(c)[k]; if (!l) return false; const i = axisAt(l, s, _ax, _d), K = skel(c), b = l.bi[i]; _mb.multiplyMatrices(K.bones[b].matrixWorld, K.boneInverses[b]); p.copy(_ax).applyMatrix4(_mb); if (d) d.copy(_d).transformDirection(_mb); return true; }
/** bind-space point of a world point next to skin point i */
export function toBind(c, i, p) { siteMat(c, i, _mb).invert(); return p.applyMatrix4(_mb); }
