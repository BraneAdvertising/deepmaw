/* THE MONSTERS' SKIN AND THE LIGHT ON IT (round 33). One patch in the materials of the four rigged species (js/kaijuModel.js), hooked in by js/bounce.js, which already gives them the light of their street.
   No textures (their shaders have no unit left), no lights, no geometry. Everything sits in the body's own bind space (vBmP, vWtN: js/bitemarks.js, js/weight.js), in shares of its height, so it neither swims on a
   moving limb nor changes its size on the body when the monster grows; each size of detail fades before it gets finer than a pixel.
     hide      scales (DEEPMAW), basalt with pores and fine cracks (GORMAUL), oily strands (SKRITCH), brushed and scratched steel with run-down grime (FERROX): relief, uneven gloss, tone per scale
     colour    darker back, pale belly, large patches of another hue, brighter than before: a body must read against a street in the shade
     light     Ultra: the sun's real shadows on the body itself (the head shades the chest). All: the sky from above on ridges, a rim from the sky behind it, light through thin edges against the sun
     eye       a wet film with the sky's window in it, dark at the lids, the iris lit from the far side; mouth: wet flesh, darker towards the throat
     size      from R 12 on: haze about the feet; dust that settles on what looks up while it wrecks houses, washed off by rain and the sea */
import * as THREE from 'three';
import { LO } from './model_fx.js';
import { UNIT } from './util.js';
import { lightHold } from './locallight.js';

export const SP = { deepmaw: 0, ferrox: 1, gormaul: 2, skritch: 3 };
export const NIGHT = { city: 1, sky: 1 };
export const SKIN = { on: { value: 1 } /* 0: as before (tests, pictures) */ };
/* belly, back (factors on the painted colour), the other hue of the patches, light through thin parts */
const TONE = {
  deepmaw: { belly: [1.75, 1.6, 1.42], back: [0.78, 0.86, 0.95], hue: [1.5, 1.2, 0.72], thru: [0.05, 0.24, 0.21] },
  ferrox: { belly: [1.15, 1.13, 1.1], back: [1.3, 1.3, 1.32], hue: [1.12, 1.0, 0.86], thru: [0, 0, 0] },
  gormaul: { belly: [1.18, 1.08, 1.0], back: [1.05, 1.05, 1.1], hue: [0.86, 0.97, 1.16], thru: [0.12, 0.05, 0.02] },
  skritch: { belly: [1.12, 1.08, 1.04], back: [0.86, 0.95, 0.92], hue: [1.12, 1.08, 0.82], thru: [0.6, 0.14, 0.09] },
};
const V4 = () => ({ value: new THREE.Vector4() }), V3 = () => ({ value: new THREE.Vector3() });
/** per creature; js/bounce.js shadeK() adds them to the kaiju uniforms */
export const skinK = () => ({ uSkA: { value: new THREE.Vector4(0, 1, 0, 0) } /* species, radius in city metres, dust 0..1, height of the feet */, uSkB: V3(), uSkC: V3(), uSkH: V3(), uSkT: V3(), uSkF: V4() /* haze about the feet: colour, strength */, uSkR: V3() /* the sky behind it, for the rim */, uSkN: V3() /* the lit city round it at night */, uSkM: V3() /* the night sky above it */ });

const HEAD = `
varying vec4 vFl; uniform vec4 uSkA, uSkF; uniform vec3 uSkB, uSkC, uSkH, uSkT, uSkR, uSkN, uSkM; uniform float uSkOn; float skThin = 0.0, skLid = 1.0;
vec3 skH3( vec3 p ) { p = fract( p * vec3( 0.1031, 0.1030, 0.0973 ) ); p += dot( p, p.yxz + 33.33 ); return fract( ( p.xxy + p.yxx ) * p.zyx ); }
/* no skin is whiter than old bone: strong sun must not wash its colour out */
vec3 skKnee( vec3 c ) { float l = max( dot( c, vec3( 0.3, 0.59, 0.11 ) ), 1e-4 ), k = l < 0.09 ? l : 0.09 + 0.12 * ( 1.0 - exp( ( 0.09 - l ) / 0.12 ) ); return max( mix( vec3( k ), c * ( k / l ), 1.0 + 0.1 * smoothstep( 0.08, 0.4, l ) ), 0.0 ); }
/* the nearest two of the scattered points round p: distance, distance of the second, a number of its own */
vec3 skCell( vec3 p ) { vec3 i = floor( p - 0.5 ), f = p - i; float a = 8.0, b = 8.0, id = 0.0; for ( int k = 0; k < 8; k ++ ) { vec3 o = vec3( float( k & 1 ), float( ( k >> 1 ) & 1 ), float( k >> 2 ) ), h = skH3( i + o ), r = o + 0.18 + 0.64 * h - f; float d = dot( r, r ); if ( d < a ) { b = a; a = d; id = h.x; } else if ( d < b ) b = d; } return vec3( sqrt( a ), sqrt( b ), fract( id * 7.31 ) ); }
`;
const COL = `
if ( uSkOn > 0.0 && uWtM.x > 0.3 ) {
  vec3 p = vBmP, bn = normalize( vWtN ); float fw = length( fwidth( p ) ), hide = step( 0.75, uWtM.x ), horn = hide * step( 0.25, uWtM.y ) * step( uWtM.y, 0.75 ), skin = hide * ( 1.0 - horn ), nv = abs( dot( normalize( vNormal ), normalize( vViewPosition ) ) ), dry = 1.0 - 0.8 * uWtA.x;
  #ifndef SHADOWMAP_TYPE_PCF
  fw *= 1.9;   /* without Ultra's temporal filter fine detail has to go sooner, or it shimmers */
  #endif
  float w0 = 1.0 - smoothstep( 0.05, 0.2, fw ), w1 = 1.0 - smoothstep( 0.012, 0.04, fw ), w2 = 1.0 - smoothstep( 0.004, 0.014, fw ), w3 = 1.0 - smoothstep( 0.0015, 0.005, fw ), big = mix( 0.5, bmN3( p * 2.6 + 4.0 ), w0 ), mid = mix( 0.5, bmN3( p * 9.0 ), w1 ), hg = 0.0, gl = 0.0, tone = 1.0;
  if ( vFl.w > 0.0 ) { float pw = 2.0 * vFl.w - 1.0; diffuseColor.rgb *= pw > 0.0 ? mix( vec3( 1.0 ), vec3( 0.3, 0.3, 0.34 ), pw ) : mix( vec3( 1.0 ), vec3( 2.1, 1.95, 1.7 ), - pw ); }   /* js/flesh.js: dark spine, paler flanks, plates of another paint */
  if ( skin > 0.0 ) {
    float up = smoothstep( - 0.55, 0.6, bn.y ); vec3 col = diffuseColor.rgb; float lm = dot( col, vec3( 0.3, 0.59, 0.11 ) );
    if ( uSkA.x < 0.5 ) { /* scales: plates the size of a hand on a man, and small ones between them */
      vec3 c = w1 > 0.0 ? skCell( p * vec3( 32.0, 28.0, 32.0 ) ) : vec3( 0.4, 0.7, 0.5 ), d = w2 > 0.0 ? skCell( p * 118.0 + 3.0 ) : vec3( 0.4, 0.7, 0.5 ); float g1 = smoothstep( 0.02, 0.2, c.y - c.x ), g2 = smoothstep( 0.02, 0.24, d.y - d.x );
      hg = w1 * ( g1 * 0.0012 - 0.002 * c.x ) + w2 * g2 * 0.0008; tone = mix( 1.0, ( 0.74 + 0.28 * g1 ) * ( 0.88 + 0.24 * c.z ), w1 ) * mix( 1.0, 0.8 + 0.24 * g2, w2 ); gl = w1 * ( 0.24 * ( c.z - 0.5 ) - 0.12 * g1 + 0.4 * ( 1.0 - g1 ) ) + 0.17; }
    else if ( uSkA.x < 1.5 ) { /* steel: brushed along the plates, scratched to the bare metal at random, grime running down */
      float br = mix( 0.5, bmN3( p * vec3( 160.0, 9.0, 160.0 ) ), w2 ), sc = mix( 0.0, smoothstep( 0.74, 0.8, bmN3( vec3( p.x * 11.0 + p.y * 37.0, p.y * 9.0 - p.x * 41.0, p.z * 34.0 ) ) ) * step( 0.5, bmN3( p * 5.0 + 9.0 ) ), w2 ), run = smoothstep( 0.52, 0.85, mix( 0.5, bmN3( vec3( p.x * 26.0, p.y * 2.2, p.z * 26.0 ) ), w1 ) ) * ( 1.0 - abs( bn.y ) );
      /* panels: sheets of every size with a dark gap between them, each a little different, a rivet in some corners. In the bind pose, so they turn with their part */
      vec3 an = abs( bn ); vec2 q = an.x > an.y && an.x > an.z ? p.zy : an.y > an.z ? p.xz : p.xy; vec2 cs = vec2( 0.2, 0.13 ), id = floor( q / cs + vec2( 0.5 * mod( floor( q.y / cs.y ), 2.0 ), 0.0 ) ), pf = fract( q / cs + vec2( 0.5 * mod( floor( q.y / cs.y ), 2.0 ), 0.0 ) ); vec3 ph = skH3( vec3( id, floor( dot( an, vec3( 1.0, 2.0, 3.0 ) ) ) ) ); if ( ph.x > 0.55 ) { float sx = step( 0.5, pf.x ); pf.x = fract( pf.x * 2.0 ); cs.x *= 0.5; ph = fract( ph + 0.37 * sx ); } vec2 ed = min( pf, 1.0 - pf ) * cs; float e = min( ed.x, ed.y ), gap = ( 1.0 - smoothstep( 0.0018, 0.0018 + max( 0.0016, 1.2 * fw ), e ) ) * w1 * step( uWtM.y, 1.5 ), rv = ( 1.0 - smoothstep( 0.0042, 0.0058, length( ed - 0.014 ) ) ) * w2 * step( 0.4, ph.y );
      tone = ( 0.9 + 0.2 * br ) * ( 1.0 - 0.45 * run ); diffuseColor.rgb = mix( diffuseColor.rgb, vec3( 0.42, 0.42, 0.43 ), 0.7 * sc ); metalnessFactor = mix( metalnessFactor, 0.9, sc ); gl = 0.34 * run + 0.2 * ( mid - 0.5 ) + 0.14 * ( br - 0.5 ) - 0.22 * sc; hg = - 0.0016 * sc + 0.0006 * br - 0.005 * gap + 0.0022 * rv; tone *= ( 1.0 - 0.8 * gap ) * ( 0.84 + 0.32 * ph.z ); gl += 0.12 * ( ph.y - 0.5 ) + 0.3 * gap; metalnessFactor *= 1.0 - 0.6 * gap; }
    else if ( uSkA.x < 2.5 ) { /* basalt: pores, a net of fine cracks, flakes that catch the light */
      vec3 c = w1 > 0.0 ? skCell( p * 15.0 ) : vec3( 0.4, 0.7, 0.5 ); float cr = 1.0 - smoothstep( 0.0, 0.09, c.y - c.x ), po = mix( 0.5, bmN3( p * 58.0 ), w2 ), fl = mix( 0.5, bmN3( p * vec3( 34.0, 90.0, 34.0 ) ), w2 ), gr = mix( 0.5, bmN3( p * 150.0 ), w3 );
      hg = w1 * ( - 0.0022 * cr + 0.012 * ( mid - 0.5 ) + 0.002 * c.z ) + 0.008 * ( po - 0.5 ) * w2 + 0.002 * gr * w3; tone = ( 1.0 - 0.62 * cr * w1 ) * ( 0.8 + 0.4 * po ) * ( 0.86 + 0.28 * c.z ) * ( 0.9 + 0.2 * gr ); gl = 0.24 * ( po - 0.5 ) - 0.22 * smoothstep( 0.62, 0.8, fl ) * w2 + 0.12 + 0.5 * cr * w1; }
    else { /* fur: strands that run back along the body, clumped with grease */
      float q = p.z * 5.0 + 1.6 * big; vec3 s = vec3( p.x * 1.0 + 0.12 * sin( q ), p.y + 0.35 * abs( p.x ), p.z * 0.11 ); float cl = mix( 0.5, bmN3( s * 21.0 ), w1 ), st = mix( 0.5, bmN3( s * 90.0 ), w2 ), fi = mix( 0.5, bmN3( s * 230.0 ), w3 ), bare = smoothstep( 0.12, 0.3, col.r - col.g );   /* pink skin has no fur */
      float k = 1.0 - 0.8 * bare; hg = k * ( 0.013 * cl * w1 + 0.007 * st * w2 + 0.0022 * fi * w3 ) + bare * 0.004 * ( mid - 0.5 ) * w1; tone = mix( 1.0, ( 0.6 + 0.8 * cl ) * ( 0.66 + 0.68 * st ) * ( 0.8 + 0.4 * fi ), k ) * mix( 1.0, 0.86 + 0.28 * mid, bare ); gl = k * ( 0.2 - 0.5 * smoothstep( 0.45, 0.8, cl ) ) - 0.12 * bare; }
    tone *= ( 1.0 - 0.72 * vFl.x ) * ( vFl.y > 0.0 ? 0.74 + 0.52 * vFl.y : 1.0 ); gl += 0.25 * vFl.x - 0.06 * vFl.z;   /* js/flesh.js: creases are dark and dull, each plate has its own tone */
    vec3 t = mix( uSkB, uSkC, up ) * mix( vec3( 1.0 ), uSkH, 0.55 * smoothstep( 0.45, 0.72, big ) ) * tone; diffuseColor.rgb = mix( diffuseColor.rgb, skKnee( diffuseColor.rgb * t + 0.006 * uSkB ), uSkOn );
    if ( vFl.z > 0.0 && uSkA.x < 0.5 ) { float hz = smoothstep( 0.12, 0.95, vFl.z ); diffuseColor.rgb = mix( diffuseColor.rgb, mix( vec3( 0.018, 0.024, 0.03 ), vec3( 0.3, 0.26, 0.19 ), hz * hz ) * ( 0.7 + 0.5 * mid ) * ( 1.0 - 0.7 * vFl.x ), min( 1.0, 2.2 * vFl.z ) * uSkOn ); gl -= 0.14 * vFl.z; }
    skThin = smoothstep( 0.55, 0.05, nv ); }
  else if ( horn > 0.0 ) { float g = mix( 0.5, bmN3( p * vec3( 44.0, 7.0, 44.0 ) ), w2 ); diffuseColor.rgb *= 0.82 + 0.4 * g; hg = 0.0016 * g * w2; gl = 0.22 * ( g - 0.5 ) - 0.12; }
  else { /* mouth: wet flesh; the glow parts keep their paint */ float m = step( 0.45, uWtM.x ), v = mix( 0.5, bmN3( p * 38.0 ), w1 ); diffuseColor.rgb *= mix( 1.0, ( 0.7 + 0.55 * v ), m ); hg = 0.0035 * v * m * w1; gl = - 0.45 * m + 0.2 * m * ( v - 0.5 ); }
  /* dust on what looks up, soot in the folds */
  if ( uSkA.z > 0.01 ) { float d = uSkA.z * hide * smoothstep( 0.05, 0.8, bn.y + 0.5 * ( mid - 0.5 ) + 0.4 * ( big - 0.5 ) ) * dry; diffuseColor.rgb = mix( diffuseColor.rgb, vec3( 0.3, 0.275, 0.24 ), 0.72 * d ); gl += 0.4 * d; metalnessFactor *= 1.0 - 0.7 * d; hg *= 1.0 - 0.5 * d; }
  roughnessFactor = clamp( mix( roughnessFactor, roughnessFactor + gl, uSkOn * dry ), 0.14, 1.0 );
  { /* dry hide has a broad sheen, not a varnish; rock is rough and only its fresh edges glint; relief finer than a pixel becomes roughness instead of sparks */
    float ro = uSkA.x < 0.5 ? 0.54 : uSkA.x < 1.5 ? 0.3 : uSkA.x < 2.5 ? 0.8 - 0.36 * smoothstep( 0.8, 0.9, bmN3( p * vec3( 31.0, 57.0, 31.0 ) ) ) * w2 : 0.56; vec3 vn = max( abs( dFdx( normal ) ), abs( dFdy( normal ) ) ); ro += 0.35 * min( 1.0, dot( vn, vec3( 1.0 ) ) ); roughnessFactor = max( roughnessFactor, min( 1.0, ro + 0.12 * w2 * ( mid - 0.5 ) ) * hide * mix( 1.0, 0.72, uWtA.x ) * uSkOn ); }
  if ( hg != 0.0 ) { vec3 sx = dFdx( - vViewPosition ), sy = dFdy( - vViewPosition ), r1 = cross( sy, normal ), r2 = cross( normal, sx ); float dt = dot( sx, r1 ) * faceDirection, s = length( sx ) / max( length( dFdx( p ) ), 1e-7 ) * uSkOn; vec3 g = sign( dt ) * ( dFdx( hg ) * s * r1 + dFdy( hg ) * s * r2 ), n = abs( dt ) * normal - g; float l = length( n ); if ( l > 1e-12 ) normal = normalize( mix( normal, n / l, 0.85 ) ); }
}
else if ( uSkOn > 0.0 && uWtM.y < 0.5 ) { /* the eye: a clear film over the painted ball */ float nv = abs( dot( normal, normalize( vViewPosition ) ) ); skLid = smoothstep( 0.0, 0.55, nv ); diffuseColor.rgb *= 0.35 + 0.95 * skLid; roughnessFactor = 0.06; metalnessFactor = 0.0; }
#include <clearcoat_normal_fragment_begin>`;
const LIGHT = `
if ( uSkOn > 0.0 ) { vec3 V = normalize( vViewPosition ), U = normalize( ( viewMatrix * vec4( 0.0, 1.0, 0.0, 0.0 ) ).xyz ); float nv = clamp( dot( normal, V ), 0.0, 1.0 ), up = 0.5 + 0.5 * dot( normal, U );
  if ( uSkA.x != 1.0 && uWtM.x > 0.75 ) reflectedLight.directSpecular *= mix( uSkA.x > 1.5 && uSkA.x < 2.5 ? 0.3 : 0.42, 1.0, uWtA.x );   /* the sun's sheen on dry hide would bleach its colour */
  if ( uWtM.x > 0.75 ) { vec3 sn = normalize( mix( normalize( vNormal ) * faceDirection, normal, 0.2 ) ); float fr = pow( 1.0 - clamp( dot( sn, V ), 0.0, 1.0 ), 3.5 ); reflectedLight.indirectSpecular += uSkR * fr * ( 0.25 + 0.75 * up ) * uSkOn;
  #if NUM_DIR_LIGHTS > 0
    { vec3 L = directionalLights[ 0 ].direction; float bk = pow( clamp( - dot( V, L ), 0.0, 1.0 ), 3.0 ), wr = clamp( ( dot( normal, L ) + 0.45 ) / 1.45, 0.0, 1.0 ) - clamp( dot( normal, L ), 0.0, 1.0 ); reflectedLight.directDiffuse += directionalLights[ 0 ].color * uSkT * ( skThin * skThin * bk * 0.35 + 0.012 * wr * ( 1.0 - uWtM.y ) * step( 0.01, uSkT.x ) ) * ( 1.0 - uKzS.z ) * uSkOn * 0.32; }
  #endif
  }
  if ( uWtM.x > 0.3 && uSkN.x + uSkM.z > 0.0 ) { /* night: windows, lamps and fires light it from the sides and from below, most at the feet, a little more from one side; the sky from above. A little of it does not ask how dark the hide is */
    vec3 nw = inverseTransformDirection( normal, viewMatrix ); float hy = clamp( ( ( cameraPosition - ( vec4( vViewPosition, 0.0 ) * viewMatrix ).xyz ).y - uSkA.w ) / ( 2.4 * uSkA.y ), 0.0, 1.0 );
    vec3 li = uSkN * ( 0.05 + 0.95 * pow( max( 0.0, 0.42 + 0.58 * dot( nw, vec3( 0.76, - 0.2, 0.62 ) ) ), 2.2 ) + 0.2 * pow( max( 0.0, 0.3 - 0.7 * dot( nw, vec3( 0.76, 0.1, 0.62 ) ) ), 2.0 ) ) * ( 1.0 - 0.6 * hy ) * ( 1.0 - 0.7 * vFl.x ) + uSkM * pow( 0.5 + 0.5 * nw.y, 1.6 ); reflectedLight.indirectDiffuse += li * ( diffuseColor.rgb * ( 1.0 - 0.4 * metalnessFactor ) + 0.014 ) * uSkOn; reflectedLight.indirectSpecular += li * ( 1.0 - roughnessFactor * 0.7 ) * ( 0.012 + 0.05 * pow( 1.0 - nv, 2.0 ) ) * ( 1.0 + 1.5 * uWtA.x ) * uSkOn; }
  else if ( uWtM.x < 0.1 && uWtM.y < 0.5 ) { /* the window of the sky in the wet film, and a small sharp light beside it */ vec3 r = reflect( - V, normal ), R = normalize( cross( U, V ) ); float w = smoothstep( 0.86, 0.95, dot( r, normalize( U * 0.8 + V * 0.62 - R * 0.35 ) ) ), s = smoothstep( 0.985, 0.995, dot( r, normalize( U * 0.55 + V * 0.85 + R * 0.3 ) ) ); reflectedLight.indirectSpecular += ( uSkR * 1.3 + 0.12 ) * w + ( uSkR + 0.25 ) * 2.2 * s; totalEmissiveRadiance *= 0.55 + 0.75 * skLid; }
}
#include <lights_fragment_end>`;
const OUT = `
if ( uSkF.w > 0.0 ) { float wy = ( cameraPosition - ( vec4( vViewPosition, 0.0 ) * viewMatrix ).xyz ).y - uSkA.w; outgoingLight = mix( outgoingLight, uSkF.rgb, uSkF.w * exp( - max( wy, 0.0 ) / ( 0.42 * uSkA.y ) ) ); }   /* a giant stands with its feet in the haze of the streets */
#include <opaque_fragment>`;
/** js/bounce.js shadePatch, at compile time, after the other patches */
export function skinPatch(sh) {
  if (LO || !sh.uniforms.uWtM || !sh.fragmentShader.includes('vBmP') || !sh.fragmentShader.includes('vWtN')) return; sh.uniforms.uSkOn = SKIN.on; const f = sh.fragmentShader; if (!f.includes('#include <clearcoat_normal_fragment_begin>') || !f.includes('#include <lights_fragment_end>')) { console.warn('skin: shader hook missing'); return; }
  sh.vertexShader = sh.vertexShader.replace('void main() {', 'attribute vec4 flK; varying vec4 vFl;\nvoid main() {\n vFl = flK;');
  sh.fragmentShader = f.replace('void main() {', () => HEAD + 'void main() {').replace('#include <clearcoat_normal_fragment_begin>', () => COL).replace('#include <lights_fragment_end>', () => LIGHT).replace('#include <opaque_fragment>', () => OUT);
}

const _v = new THREE.Vector3(), lum = (c) => 0.2126 * c.r + 0.7152 * c.g + 0.0722 * c.b;
/** once per monster and frame, with the light of its street already in K (js/bounce.js). g: the Game */
export function skinTick(g, m, c, K, dt) {
  if (LO || !K.uSkA) return; const T = TONE[m.palKey] || TONE.deepmaw, A = K.uSkA.value, w = g.world, u = UNIT.u, R = m.R; if (c._sk !== m.palKey) { c._sk = m.palKey; K.uSkB.value.fromArray(T.belly); K.uSkC.value.fromArray(T.back); K.uSkH.value.fromArray(T.hue); K.uSkT.value.fromArray(T.thru); A.x = SP[m.palKey] ?? 0; }
  /* dust: houses that come down near by, blasts and bites put it on; water and time take it off */
  const d = g.destroy && g.destroy.dbg, n = d ? d.collapses * 3 + d.explosions * 1.5 + d.carved * 0.01 : 0, last = m._skN ?? n; m._skN = n; const wet = (m.swim && m.swim.on) || (c.wtU && c.wtU.uWtA && c.wtU.uWtA.value.x > 0.35); let z = m._skD || 0; if (n > last && R > 1.5 * u) z += Math.min(0.3, 0.05 * (n - last)); z -= dt * (wet ? 0.5 : 0.006); m._skD = z = z < 0 ? 0 : z > 0.85 ? 0.85 : z;
  A.y = R; A.z = z; A.w = m.y; const h = w && w.hemi, S = w && w.skyMat && w.skyMat.uniforms, F = K.uSkF.value, night = w && w.moodKey === 'night', r = R / u;
  if (h) { const e = K.uSkR.value, k = (night ? 0.4 : 0.2) * h.intensity; e.set(h.color.r * k, h.color.g * k, h.color.b * k); if (night && S && !g.tier) { e.x += 0.045; e.y += 0.034; e.z += 0.024; } const du = w.moodKey === 'sunset' ? 0.22 : night ? 1 : 0, sp = w.mode === 'space' ? 0 : 1; K.uSkN.value.set(1.0, 0.64, 0.36).multiplyScalar(0.62 * (m.palKey === 'ferrox' ? 0.7 : 1) * du * sp * (g.tier ? 0.25 : 1) * NIGHT.city); K.uSkM.value.set(0.3, 0.46, 0.9).multiplyScalar(0.42 * du * sp * NIGHT.sky); }   /* at night the lit city behind it draws its edge */
  if (S && w.mode !== 'space' && !g.tier && g.camera.position.y > 0 && r > 12) { const q = Math.min(1, (r - 12) / 40), H = S.uHor.value, dk = night ? 0.7 : 0.62; F.set(H.r * dk, H.g * dk, H.b * dk, 0.2 * q); } else F.w = 0;
  /* DEEPMAW's lure lights what is around it: faint by day, a lamp at night */
  if (m.palKey === 'deepmaw' && c.bones && c.bones.x_lure_3 && w && w.mode !== 'space') { c.bones.x_lure_3.getWorldPosition(_v); if (_v.x === _v.x) lightHold(m._lureI || (m._lureI = {}), _v.x, _v.y, _v.z, (night ? 3.2 : 1.8) * R, m.pal ? m.pal.glowHex : 0x38f0ff, night ? 0.3 : 0.025); }
  /* Ultra: the sun's own shadow maps lie on the body, instead of one height for all of it */
  const rs = !!g.ultra; if (c._rs !== rs) { c._rs = rs; c.scene.traverse((o) => { if (o.isMesh) o.receiveShadow = rs; }); } if (rs) K.uKzS.value.z = 0;
}
