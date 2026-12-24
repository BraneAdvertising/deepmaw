// BEAM (owner: the moves lane, round 33): the body of a heat ray or an atomic breath: one tube of fire from the mouth to what it hits. A white core, a coloured sheath of turbulent
// filaments that stream along it, a ragged edge, a thin throat at the mouth. A few pooled meshes (js/fx.js makes them with the world, so the program is compiled behind the loading screen).
//   rays.draw(id, o, d, len, w, col, on, hit, t)   every step while the beam burns: id = its owner; o mouth, d unit direction, len, w radius (world), col hex, on 0..1 strength, hit: it ends on something
import * as THREE from 'three';
import { LO } from './model_fx.js';

const N = LO ? 2 : 5, SEG = LO ? 14 : 34, SIDE = LO ? 9 : 18;
const VERT = `
uniform vec3 uO, uD, uB1, uB2; uniform float uL, uW, uT, uHit, uOn, uK; attribute float aL; varying vec3 vN, vV; varying vec2 vQ; varying float vZ, vE; varying float vL; varying float vF; uniform float uFog;
void main() {
  float s = position.z, z = pow( s, 1.6 ) * uL, zw = z / uW, a = atan( position.y, position.x );
  float r = mix( min( 0.34 + 0.2 * ( uK - 1.0 ), 0.62 ), 1.0, smoothstep( 0.0, 4.5 / ( uK * uK ), zw ) ) /* a thick beam opens at once */ * ( 1.0 + 0.10 * sin( zw * 1.3 - uT * 31.0 + a * 2.0 ) + 0.07 * sin( zw * 2.9 - uT * 47.0 - a * 3.0 ) );
  float e = uHit > 0.5 ? 1.0 + 0.35 * smoothstep( 0.0, 1.0, 1.0 - ( uL - z ) / ( 1.6 * uW ) ) : 1.0 - 0.6 * smoothstep( 0.76, 1.0, s ); r *= e * mix( 0.42, 1.0, aL ) * ( 0.35 + 0.65 * uOn );
  float k = smoothstep( 1.0, 9.0, zw ) * ( uHit > 0.5 ? smoothstep( 0.0, 5.0, ( uL - z ) / uW ) : 1.0 ); vec3 sn = uB1 * sin( zw * 0.55 - uT * 19.0 ) + uB2 * sin( zw * 0.43 - uT * 23.0 + 1.0 );
  vec3 nr = uB1 * position.x + uB2 * position.y, p = uO + uD * z; r *= max( 1.0, 0.009 * distance( cameraPosition, p ) / uW );   /* far away it stays a few pixels wide */ p += ( nr * r + sn * 0.09 * k ) * uW; vN = nr; vV = cameraPosition - p; vQ = position.xy; vZ = zw; vL = aL; vE = uHit > 0.5 ? 1.0 : 1.0 - smoothstep( 0.8, 1.0, s );
  float ds = length( vV ) * uFog; vF = exp( - ds * ds * 0.5 ); gl_Position = projectionMatrix * viewMatrix * vec4( p, 1.0 );
}`;
const FRAG = `
uniform vec3 uC; uniform float uT, uOn; varying vec3 vN, vV; varying vec2 vQ; varying float vZ, vE, vL, vF;
float h3( vec3 p ) { p = fract( p * vec3( 0.1031, 0.1030, 0.0973 ) ); p += dot( p, p.yxz + 33.33 ); return fract( ( p.x + p.y ) * p.z ); }
float n3( vec3 p ) { vec3 i = floor( p ), f = fract( p ); f = f * f * ( 3.0 - 2.0 * f ); return mix( mix( mix( h3( i ), h3( i + vec3( 1, 0, 0 ) ), f.x ), mix( h3( i + vec3( 0, 1, 0 ) ), h3( i + vec3( 1, 1, 0 ) ), f.x ), f.y ), mix( mix( h3( i + vec3( 0, 0, 1 ) ), h3( i + vec3( 1, 0, 1 ) ), f.x ), mix( h3( i + vec3( 0, 1, 1 ) ), h3( i + vec3( 1, 1, 1 ) ), f.x ), f.y ), f.z ); }
void main() {
  float f = abs( dot( normalize( vN ), normalize( vV ) ) ); vec3 q = vec3( vQ * 1.6 + 7.0, vZ * 0.42 - uT * 13.0 + 400.0 ); float n = n3( q );${LO ? '' : ' n = 0.62 * n + 0.38 * n3( q * vec3( 2.3, 2.3, 2.9 ) + 11.0 );'}
  float th = smoothstep( 0.0, 1.2, vZ ), a; vec3 c;
  if ( vL < 0.5 ) { a = smoothstep( 0.02, 0.5, f ) * ( 0.88 + 0.12 * n ); c = mix( uC * 1.6 + 0.9, vec3( 3.4 ), smoothstep( 0.1, 0.65, f ) ); }
  else { float rg = 1.0 - abs( 2.0 * n - 1.0 ); rg *= rg; rg *= rg; float ed = smoothstep( 0.02 + 0.4 * n, 0.62 + 0.25 * n, f ); a = ed * ( 0.30 + 0.45 * n + 0.45 * rg ) * ( 1.0 - 0.45 * f ); c = uC * ( 0.95 + 1.5 * n ) + ( uC * 0.8 + 0.7 ) * rg * 1.3; }
  a *= vE * th * vF * min( 1.0, uOn * 1.5 ); if ( a < 0.003 ) discard; gl_FragColor = vec4( c * a * ( 0.55 + 0.45 * uOn ), a * 0.86 );
}`;
let geo = null; const mats = [];
/** one tube with two skins (aL 0 the core, 1 the sheath), open at both ends, along z 0..1, radius 1 */
function tube() {
  if (geo) return geo; const p = [], l = [], ix = []; for (let k = 0; k < 2; k++) { const b = p.length / 3; for (let j = 0; j <= SEG; j++) for (let i = 0; i <= SIDE; i++) { const a = i / SIDE * Math.PI * 2; p.push(Math.cos(a), Math.sin(a), j / SEG); l.push(k); } for (let j = 0; j < SEG; j++) for (let i = 0; i < SIDE; i++) { const q = b + j * (SIDE + 1) + i, r = q + SIDE + 1; ix.push(q, q + 1, r, q + 1, r + 1, r); } }
  geo = new THREE.BufferGeometry(); geo.setAttribute('position', new THREE.Float32BufferAttribute(p, 3)); geo.setAttribute('aL', new THREE.Float32BufferAttribute(l, 1)); geo.setIndex(ix); return geo;
}
const mat = (i) => mats[i] || (mats[i] = new THREE.ShaderMaterial({ uniforms: { uO: { value: new THREE.Vector3() }, uD: { value: new THREE.Vector3(0, 0, 1) }, uB1: { value: new THREE.Vector3(1, 0, 0) }, uB2: { value: new THREE.Vector3(0, 1, 0) }, uL: { value: 1 }, uW: { value: 1 }, uT: { value: 0 }, uHit: { value: 0 }, uOn: { value: 0 }, uK: { value: 1 }, uFog: { value: 0 }, uC: { value: new THREE.Color() } }, vertexShader: VERT, fragmentShader: FRAG, transparent: true, depthWrite: false, side: THREE.FrontSide, blending: THREE.CustomBlending, blendSrc: THREE.OneFactor, blendDst: THREE.OneMinusSrcAlphaFactor, blendEquation: THREE.AddEquation }));
const _hsl = {};
export class Rays {
  constructor(group) { this.r = []; for (let i = 0; i < N; i++) { const m = new THREE.Mesh(tube(), mat(i)); m.material.userData.keep = true; /* a change of world keeps the program (js/scale.js) */ m.frustumCulled = false; m.visible = false; m.renderOrder = 6; group.add(m); this.r.push({ m, U: m.material.uniforms, id: null, k: 0, at: -9 }); } this.t = 0; }
  draw(id, o, d, len, w, col, on, hit, thick = 1) {   /* thick: 1 .. 2.4, how thick a beam for its owner (js/moves.js beamK): the throat at the mouth is wider and shorter */
    let r = null; for (const q of this.r) if (q.id === id) { r = q; break; } if (!r) for (const q of this.r) if (q.id === null) { r = q; break; } if (!r) return;
    if (r.id !== id) { r.id = id; r.U.uC.value.setHex(col).getHSL(_hsl); r.U.uC.value.setHSL(_hsl.h, Math.min(1, Math.max(0.75, _hsl.s * 1.2)), Math.min(0.56, Math.max(0.42, _hsl.l))).multiplyScalar(1.5); }
    const U = r.U, D = U.uD.value; U.uO.value.set(o.x, o.y, o.z); D.set(d.x, d.y, d.z); const b = U.uB1.value; if (Math.abs(d.y) < 0.9) b.set(0, 1, 0); else b.set(1, 0, 0); b.cross(D).normalize(); U.uB2.value.crossVectors(D, b); U.uL.value = Math.max(len, 0.5 * w); U.uW.value = w; U.uK.value = thick; U.uHit.value = hit ? 1 : 0; r.k = on; r.at = this.t; U.uOn.value = on; r.m.visible = on > 0.01;
  }
  update(dt) { this.t += dt; for (const r of this.r) { if (r.id === null) continue; if (this.t - r.at > 0.001) { r.k -= dt * 7; r.U.uOn.value = Math.max(0, r.k); if (r.k <= 0) { r.id = null; r.m.visible = false; } } r.U.uT.value = this.t % 100; } }
  frame(G) { const f = G && G.scene && G.scene.fog; for (const r of this.r) if (r.id !== null) r.U.uFog.value = f && f.density && !(G.world && G.world.mode === 'space') ? f.density : 0; }
}
