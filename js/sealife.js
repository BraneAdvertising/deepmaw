// DEEPMAW sea life: an ecosystem by real depth zone in every sea world (the city, the isles, the archipelago, the continents), placed from the sea floor
// (World.heightAt: js/world.js seaDepth in the city, js/tiers/bathy.js in the ocean worlds). Models: js/sealife_models.js (real sizes in metres).
//   sunlit    0-200 m      coral reefs on warm shallow shelves, kelp forests and sea grass in cooler water, rocks, sponges and sea fans further down;
//                          reef fish schools, sardines, barracuda, sea turtles, rays and mantas, reef sharks, dolphins, tuna, whale sharks, blue whales
//   twilight  200-1000 m   cold-water coral mounds; lanternfish swarms, hatchetfish, squid, glowing jellyfish, comb jellies, siphonophores, sperm whales passing
//   midnight  1000-4000 m  glass sponges, sea pens, crinoids; anglerfish, gulper eels, viperfish, vampire squid, giant squid, dumbo octopus; sparks when disturbed
//   abyss     4000-6000 m  nodules and brittle stars, sea pigs, tripod fish, rattails; hydrothermal vent fields (chimneys, tube worms, shimmering plumes), whale falls
//   hadal     6000 m +     the trenches: snailfish, amphipods, hadal sea cucumbers
// * Creatures are entities (category 'life', kinds sl_*): any monster that reaches one eats it as usual, and a monster swimming with its head under the surface
//   (which eats nothing else, js/monster.js) still takes sea life. They live in schools that wander inside their depth band, keep off the floor and the surface,
//   and flee from (and scatter before) anything big enough to eat them. They are spawned and recycled in a disc round the camera whose size follows the
//   view distance under water and the hero's size: only species of a size that matters to the hero exist (a hatchling sees a reef full of fish, a kilometre-tall
//   monster a bait ball, nothing at all smaller than whales once it is taller than a mountain). Eating sea life grows a monster but is not world progress
//   (the sea refills; Game.worldPct counts the world's own things).
// * Scenery is drawn with one InstancedMesh per family, in tiles round the camera, at three levels of detail by the hero's real size: single corals, kelp and sponges
//   for a small monster, whole coral heads / kelp groves / vent fields for a big one, reef tracts and kelp canopies seen from kilometres up.
// * A local sea-floor patch round the camera (only while the camera is under water) gives all of it ground to stand on; the city's terrain mesh and the islands
//   stop at the shelf.
// * Light: the shaders lose red, then green, then blue with depth (real water: red is gone by ~15 m, little light is left below 200 m); below that only what
//   glows (emissive vertices) and what the hero's own light reaches is seen. Fog does the distance.
// Game.build makes one (before the shader warm-up, so every program is compiled behind the loading screen), Game.step ticks it, Game.teardown frees it with the
// scene. Per-world state (schools, tiles, floor) resets whenever the world or its Entities change (restart, tier swap, seam re-base).
import * as THREE from 'three';
import { uwPatch, UW } from './deepblue.js'; import { atlas } from './seatex.js';
import { KINDS } from './kinds.js';
import { SPECIES, sceneryModels, headY } from './sealife_models.js';
import { LO } from './model_fx.js';
import { Leviathans } from './leviathan.js';   /* the hunters: sharks, the old bull, the colossal squid, the nightgape */
import { bendable } from './bend.js';
import { SEA } from './world.js';
import { Noise, hash3, clamp, damp, smoothstep, TAU, skR } from './util.js';

export const ZONES = [['sunlit', 0, 200], ['twilight', 200, 1000], ['midnight', 1000, 4000], ['abyss', 4000, 6000], ['hadal', 6000, 1e5]];
export const zoneOf = (d) => (d < 200 ? 0 : d < 1000 ? 1 : d < 4000 ? 2 : d < 6000 ? 3 : 4);
/** creatures alive at once, per tier (desktop / phones) */
export const CAP = LO ? [170, 110, 30, 16] : [520, 320, 90, 40];
const FAM_CAP = LO ? 320 : 1100, PTS = LO ? 700 : 2200;
/** triangle budgets: per scenery family (its nearest instances are kept) and for all the creatures alive */
const FAM_TRI = LO ? 18000 : 160000, LIFE_TRI = LO ? 60000 : 420000, FAM_W = { kelp: 2.5, grove: 2, grass: 1.5, branch: 1.5, brain: 1.3, bommie: 1.5 };

// ------------------------------------------------------------------------------------------------ shaders
const U = { uT: { value: 0 }, uUnit: { value: 1 }, uLure: { value: new THREE.Vector4() }, uLureC: { value: new THREE.Color(0, 0, 0) }, uAmb: { value: new THREE.Color(0, 0, 0) }, uSunK: { value: 1 }, uAmbK: { value: 1 }, uDay: { value: 1 }, uWat: { value: new THREE.Color(0, 0, 0) }, uRim: { value: 0 } };
const VH = 'attribute vec4 aFx; uniform float uT; uniform float uUnit; varying float vSlG; varying vec3 vSlW;\n#ifdef SL_SKIN\nattribute vec3 aSk; varying vec3 vSk;\n#endif\n';
const VB = `
#ifdef SL_SKIN
vSk = aSk;
#endif
vSlG = aFx.x; {
  float ph = 0.0;
#ifdef USE_INSTANCING
  float sc = max( length( instanceMatrix[0].xyz ), 1e-6 ); ph = ( instanceMatrix[3].x * 0.37 + instanceMatrix[3].z * 0.61 ) / sc * 0.7;
#endif
#ifndef SL_LO
  vSlG *= 0.82 + 0.18 * sin( uT * 1.9 + ph * 2.3 );
#endif
  float a = aFx.y, f = aFx.z, w = aFx.w;
  if ( a != 0.0 ) {
    if ( w >= 0.0 ) transformed.x += a * sin( uT * f + ph - transformed.z * w );
    else if ( w > -1.5 ) transformed.y += a * sin( uT * f + ph );
    else if ( w > -2.5 ) { float l = length( transformed.xz ); if ( l > 1e-5 ) transformed.xz += transformed.xz / l * a * sin( uT * f + ph ); }
    else { transformed.x += a * sin( uT * f + ph + transformed.y * 0.6 ); transformed.z += a * 0.6 * sin( uT * f * 0.73 + ph * 1.3 + transformed.y * 0.5 ); }
  }
  vec4 slP = vec4( transformed, 1.0 );
#ifdef USE_INSTANCING
  slP = instanceMatrix * slP;
#endif
  vSlW = ( modelMatrix * slP ).xyz;
}
`;
const FH = 'uniform float uT; uniform float uUnit; uniform vec4 uLure; uniform vec3 uLureC; uniform vec3 uAmb; uniform float uSunK; uniform float uAmbK; uniform float uDay; uniform vec3 uWat; uniform float uRim; varying float vSlG; varying vec3 vSlW;\n#ifdef SL_SKIN\nuniform sampler2D uAtlas; varying vec3 vSk; float skA = 1.0, skG = 0.0;\n#endif\n';
/* corals, rocks, sponges and the sand they stand on: a grown, wet surface instead of flat paint. Patches of algae, knobs, polyps down to millimetres (each octave gone before a pixel holds a period of it),
   colours of living coral (dusty, half as saturated); in the sunlit zone only, below it the pieces keep their own colours and lights */
const FN = `
float slH( vec3 p ) { p = fract( mod( p, 289.0 ) * 0.3183099 + 0.1 ) * 17.0; return fract( p.x * p.y * p.z * ( p.x + p.y + p.z ) ); }
float slN( vec3 x ) { vec3 i = floor( x ), f = x - i; f = f * f * ( 3.0 - 2.0 * f );
  return mix( mix( mix( slH( i ), slH( i + vec3( 1., 0., 0. ) ), f.x ), mix( slH( i + vec3( 0., 1., 0. ) ), slH( i + vec3( 1., 1., 0. ) ), f.x ), f.y ), mix( mix( slH( i + vec3( 0., 0., 1. ) ), slH( i + vec3( 1., 0., 1. ) ), f.x ), mix( slH( i + vec3( 0., 1., 1. ) ), slH( i + vec3( 1. ) ), f.x ), f.y ), f.z ); }
float slHt = 0.0, slSun = 0.0;
`;
const FCOL = `
{ vec3 q = vSlW / uUnit; float px = length( fwidth( q ) ), n2 = 0.5, n3 = 0.5, n4 = 0.5; slSun = 1.0 - smoothstep( 140.0, 260.0, max( 0.0, ${SEA.toFixed(1)} - vSlW.y ) / uUnit );
  if ( slSun > 0.0 ) {
  float n1 = slN( q * 1.9 );
  if ( px < 0.09 ) n2 = mix( slN( q * 11.0 ), 0.5, smoothstep( 0.03, 0.09, px ) );
#ifndef SL_LO
  if ( px < 0.021 ) n3 = mix( slN( q * 47.0 ), 0.5, smoothstep( 0.007, 0.021, px ) );
  if ( px < 0.0046 ) n4 = mix( slN( q * 210.0 ), 0.5, smoothstep( 0.0016, 0.0046, px ) );
#endif
  vec3 c = diffuseColor.rgb;
#ifdef SL_FLOOR
  c *= ( 0.80 + 0.22 * n1 + 0.22 * n2 ) * ( 0.80 + 0.22 * n3 + 0.22 * n4 ); slHt = 0.012 * n2 + 0.0035 * n3 + 0.0011 * n4;
  { /* ripples the swell leaves in sand: long wandering crests, steeper on one side, flat patches between; coarse dark grains gather in the troughs */
    float rk = 1.0 - smoothstep( 0.05, 0.15, px ), w1 = slN( vec3( q.xz * 0.21, 4.0 ) ), w2 = slN( vec3( q.xz * 0.9, 9.0 ) ); rk *= smoothstep( 0.22, 0.5, slN( vec3( q.xz * 0.075, 2.0 ) ) ) * ( 1.0 - smoothstep( 25.0, 60.0, -vSlW.y / uUnit ) );
    if ( rk > 0.0 ) { float ph = dot( q.xz, vec2( 0.83, 0.56 ) ) * 13.5 + 9.0 * w1 + 1.9 * w2, s = 0.5 + 0.5 * sin( ph + 0.45 * sin( ph ) ), rh = s * sqrt( s ); c *= 1.0 + rk * ( 0.30 * rh - 0.16 ); slHt += 0.034 * rk * rh; } }
#else
  float l = dot( c, vec3( 0.3, 0.55, 0.15 ) ); c = mix( vec3( l ) * vec3( 1.06, 0.93, 0.72 ), c, 0.42 ) * 0.86;
  c = mix( c, vec3( 0.105, 0.11, 0.055 ), 0.75 * smoothstep( 0.50, 0.72, n1 + 0.25 * ( n2 - 0.5 ) ) ) * ( 0.45 + 1.1 * n2 ) * ( 0.62 + 0.76 * n3 ) * ( 0.75 + 0.5 * n4 ); c += 0.07 * smoothstep( 0.68, 0.92, n3 );
  slHt = 0.034 * n2 + 0.010 * n3 + 0.0022 * n4;
#endif
  diffuseColor.rgb = mix( diffuseColor.rgb, c, slSun ); } }
`;
const FNOR = `
#ifndef SL_LO
if ( slSun > 0.0 ) { vec3 sx = -dFdx( vViewPosition ) / uUnit, sy = -dFdy( vViewPosition ) / uUnit, r1 = cross( sy, normal ), r2 = cross( normal, sx ); float dt = dot( sx, r1 ) * faceDirection; vec3 gr = sign( dt ) * ( dFdx( slHt ) * r1 + dFdy( slHt ) * r2 ), nn = abs( dt ) * normal - gr * slSun; if ( dot( nn, nn ) > 1e-20 ) normal = normalize( nn ); }
#endif
`;
const FOUT = `
float slD = max( 0.0, ${SEA.toFixed(1)} - vSlW.y ) / uUnit;
vec3 slAtt = exp( -slD * vec3( 0.0714, 0.0182, 0.0083 ) );
vec3 slAdd = diffuseColor.rgb * ( vSlG * 1.5 + uAmb ), slLu = vec3( 0.0 );
#ifndef SL_LO
if ( uLure.w > 0.0 ) { float q = clamp( 1.0 - length( vSlW - uLure.xyz ) / uLure.w, 0.0, 1.0 ); slLu = diffuseColor.rgb * uLureC * q * q * 2.0; }
#endif
#ifndef SL_FLOOR
if ( uRim > 0.0 ) { float rk = 1.0 - abs( dot( normal, normalize( vViewPosition ) ) ); slAdd += ( vec3( 0.10, 0.34, 0.46 ) + diffuseColor.rgb * 0.35 ) * rk * rk * uRim * smoothstep( 200.0, 900.0, slD ); }
#endif
#ifndef SL_LO
#if defined( SL_SCN ) || defined( SL_FLOOR )
if ( slD < 30.0 ) { vec2 cp = vSlW.xz / uUnit + vSlW.y / uUnit * 0.35; float c = 1.0 - abs( 2.0 * slN( vec3( cp * 1.7, uT * 0.45 ) ) - 1.0 ), c2 = 1.0 - abs( 2.0 * slN( vec3( cp.yx * 2.3 + 7.0, uT * 0.38 + 3.0 ) ) - 1.0 ); c = min( c, c2 );
  slAdd += diffuseColor.rgb * slAtt * pow( c, 5.0 ) * 1.5 * uDay * exp( -slD * 0.09 ) * clamp( 0.3 + 0.8 * dot( normal, normalize( ( viewMatrix * vec4( 0., 1., 0., 0. ) ).xyz ) ), 0.0, 1.0 ); }
#else
if ( slD < 40.0 ) { vec2 cp = vSlW.xz / uUnit * 0.55; float c = sin( cp.x + sin( cp.y * 0.8 + uT * 0.9 ) ) * sin( cp.y * 1.1 + sin( cp.x * 0.7 - uT * 0.7 ) ); slAdd += diffuseColor.rgb * slAtt * pow( max( c, 0.0 ), 3.0 ) * 0.6 * uDay * exp( -slD * 0.08 ); }
#endif
#endif
vec3 outgoingLight = ( ( reflectedLight.directDiffuse / max( uSunK, 1e-3 ) + reflectedLight.indirectDiffuse / max( uAmbK, 0.02 ) ) * slAtt * ( 1.0 + 0.8 * exp( -slD * 0.04 ) ) + diffuseColor.rgb * slAtt * 0.5 * exp( -slD * 0.025 ) ) * mix( vec3( 0.15, 0.19, 0.26 ), vec3( 1.0 ), uDay ) + totalEmissiveRadiance + slAdd;
#ifdef SL_FLOOR
outgoingLight = mix( outgoingLight, uWat * ( 0.95 + 2.2 * dot( diffuseColor.rgb, vec3( 0.3, 0.5, 0.2 ) ) ), smoothstep( 40.0, 500.0, slD ) );
#endif
outgoingLight += slLu;
`;
/* SKINS: the painted picture (js/seatex.js) on the vertex colour. A shining skin mirrors the water round it (a fish's side is a mirror: that is how it hides), a fin lets the water behind it through and glows against the sun */
const SCOL = `
{ vec4 sk = texture2D( uAtlas, vSk.xy ); if ( vSk.z > 0.5 ) { diffuseColor.rgb *= sk.rgb; if ( vSk.z < 1.5 ) skG = sk.a; else { if ( sk.a < ( vSk.z < 2.5 ? 0.13 : 0.45 ) ) discard; if ( vSk.z < 2.5 ) skA = sk.a; else skG = 0.55; } } }
`;
const SOUT = `
#ifndef SL_LO
if ( uUw.x > 0.0 && vSk.z > 0.5 ) { vec3 sv = normalize( vSlW - cameraPosition ), sn = normalize( ( vec4( normal, 0.0 ) * viewMatrix ).xyz ); float nv = clamp( - dot( sv, sn ), 0.0, 1.0 ), nd = 1.0 - nv; nd *= nd * nd;
  if ( vSk.z > 1.5 && vSk.z < 2.5 ) { outgoingLight += diffuseColor.rgb * uUwC * uUw.y * pow( max( dot( sv, uUwS ), 0.0 ), 2.0 ) * 0.9; outgoingLight = mix( uwWater( sv, 0.0 ), outgoingLight, clamp( skA + 0.35 * nd, 0.0, 1.0 ) ); }
  else { vec3 rf = reflect( sv, sn ); outgoingLight = mix( outgoingLight, uwWater( rf, 0.0 ) * 1.25, skG * ( 0.30 + 0.45 * nd ) ); outgoingLight += ( uUwC + 0.15 ) * uUw.y * skG * ( 1.3 * pow( max( dot( rf, uUwS ), 0.0 ), 42.0 ) + 0.28 * pow( max( dot( rf, uUwS ), 0.0 ), 6.0 ) ); } }
#endif
`;
export function slCompile(sh) {
  for (const k in U) sh.uniforms[k] = U[k];
  sh.vertexShader = sh.vertexShader.replace('#include <common>', '#include <common>\n' + VH).replace('#include <begin_vertex>', '#include <begin_vertex>\n' + VB);
  sh.fragmentShader = sh.fragmentShader.replace('#include <common>', '#include <common>\n' + FH + ((sh.defines && (sh.defines.SL_SCN || sh.defines.SL_FLOOR)) ? FN : '')).replace('vec3 outgoingLight = reflectedLight.directDiffuse + reflectedLight.indirectDiffuse + totalEmissiveRadiance;', FOUT);
  uwPatch(sh, 'vSlW');   /* js/deepblue.js */
  if (sh.defines && sh.defines.SL_SKIN) { sh.uniforms.uAtlas = { value: atlas() }; sh.fragmentShader = sh.fragmentShader.replace('#include <color_fragment>', '#include <color_fragment>\n' + SCOL).replace('outgoingLight += slLu;', SOUT + 'outgoingLight += slLu;'); }
  if ((sh.defines && (sh.defines.SL_SCN || sh.defines.SL_FLOOR))) sh.fragmentShader = sh.fragmentShader.replace('#include <color_fragment>', '#include <color_fragment>\n' + FCOL).replace('#include <normal_fragment_maps>', '#include <normal_fragment_maps>\n' + FNOR);
}
function slMat(o = {}) {
  const { floor, scn, skin, ...mo } = o, m = new THREE.MeshLambertMaterial({ vertexColors: true, ...mo }); m.defines = { SL: 1 }; if (LO) m.defines.SL_LO = 1; if (floor) m.defines.SL_FLOOR = 1; if (scn) m.defines.SL_SCN = 1; if (skin) m.defines.SL_SKIN = 1;
  m.onBeforeCompile = slCompile; bendable(m); return m;
}
// glow particles: sparks of bioluminescence, vent plumes, the deep scattering layer seen from far above. One ring buffer, one draw call; the motion is in the shader.
const PV = `
attribute vec3 aV; attribute vec2 aT; attribute vec3 aC; attribute float aS; uniform float uT; uniform float uPx; varying vec3 vC; varying float vA;
#include <common>
#include <fog_pars_vertex>
void main() {
  float age = uT - aT.x, k = age / max( aT.y, 1e-3 );
  vA = ( age < 0.0 || k > 1.0 ) ? 0.0 : smoothstep( 0.0, 0.12, k ) * ( 1.0 - smoothstep( 0.55, 1.0, k ) );
  vC = aC;
  vec4 wp = modelMatrix * vec4( position + aV * age, 1.0 );
#ifdef DM_BEND
  wp.xyz = dmBendP( wp.xyz );
#endif
  vec4 mvPosition = viewMatrix * wp; gl_Position = projectionMatrix * mvPosition;
  gl_PointSize = vA > 0.0 ? clamp( aS * ( 1.0 + 0.6 * k ) * uPx / max( -mvPosition.z, 1e-3 ), 0.0, 64.0 ) : 0.0;
#include <fog_vertex>
}`;
const PF = `
varying vec3 vC; varying float vA;
#include <common>
#include <fog_pars_fragment>
void main() {
  float r = length( gl_PointCoord - 0.5 ) * 2.0; if ( r > 1.0 ) discard;
  float a = vA * ( pow( 1.0 - r, 2.4 ) * 0.7 + pow( 1.0 - r, 9.0 ) * 1.3 );   /* a small hard point with a little halo, not a soft disc */
#ifdef USE_FOG
#ifdef FOG_EXP2
  a *= exp( - fogDensity * fogDensity * vFogDepth * vFogDepth );
#else
  a *= 1.0 - smoothstep( fogNear, fogFar, vFogDepth );
#endif
#endif
  gl_FragColor = vec4( vC * a, 1.0 );
}`;

// ------------------------------------------------------------------------------------------------ placement rules (real metres)
// lv: level of detail (0 small hero, 1 big, 2 huge), sp: site spacing, p: chance of a site, d: floor depth range, hab: biome test, f: [[family, weight, size0, size1, opts]]
const RULES = [
  /* PATCH REEF: heads of dead coral rock, crowded with living corals, rubble round the foot, bare sand between them; only a few corals stand alone */
  { lv: 0, sp: 6.6, p: 0.86, d: [3.4, 38], hab: 'reef', head: 1, f: [['branch', 5, 0.45, 1.25], ['table', 2.2, 0.5, 1.5], ['brain', 3.2, 0.35, 1.2], ['fan', 1.3, 0.6, 1.2], ['soft', 2.6, 0.5, 1.2], ['sponge', 1.2, 0.5, 1.1], ['barrel', 0.4, 0.5, 1.1, { d0: 8 }]] },
  { lv: 0, sp: 2.1, p: 0.24, d: [0.8, 36], hab: 'reef', f: [['branch', 5, 0.5, 1.7], ['table', 2, 0.5, 1.6], ['brain', 3.5, 0.5, 1.8], ['fan', 1.6, 0.6, 1.4], ['soft', 2.6, 0.6, 1.5], ['sponge', 1.4, 0.6, 1.4], ['barrel', 0.6, 0.6, 1.3, { d0: 8 }], ['rock', 0.8, 0.6, 2]] },
  { lv: 0, sp: 2.4, p: 0.8, d: [3, 36], hab: 'kelp', f: [['kelp', 6, 0, 0, { kelp: 1 }], ['rock', 1, 0.6, 2.2]] },
  { lv: 0, sp: 1.2, p: 0.75, d: [0.5, 13], hab: 'grass', f: [['grass', 1, 0.8, 1.6]] },
  { lv: 0, sp: 9, p: 0.25, d: [0.6, 190], hab: 'any', f: [['rock', 1, 0.8, 3.2]] },
  { lv: 0, sp: 5, p: 0.4, d: [30, 200], hab: 'any', f: [['sponge', 2, 0.7, 1.6], ['barrel', 1.5, 0.8, 2], ['fan', 2.5, 0.8, 1.8], ['soft', 1, 0.7, 1.4], ['rock', 1, 1, 3]] },
  { lv: 0, sp: 3, p: 0.75, d: [200, 1000], hab: 'cwc', f: [['cwc', 6, 0.7, 2.2], ['rock', 1, 1, 2.5], ['seapen', 1.5, 0.8, 1.4]] },
  { lv: 0, sp: 9, p: 0.45, d: [1000, 6000], hab: 'any', f: [['glass', 2.5, 0.6, 1.6], ['cloud', 0.8, 0.8, 1.6, { d1: 3200 }], ['seapen', 2, 0.8, 1.6], ['crinoid', 2.5, 0.8, 1.6], ['nodules', 2.5, 1, 2, { d0: 3500 }]] },
  { lv: 0, sp: 10, p: 0.35, d: [6000, 12000], hab: 'any', f: [['nodules', 2, 1, 2], ['crinoid', 1, 0.7, 1.3], ['glass', 1, 0.6, 1.2]] },
  { lv: 0, sp: 900, p: 0.3, d: [1500, 8000], hab: 'any', vent: 1, f: [] },
  { lv: 0, sp: 1400, p: 0.3, d: [600, 8000], hab: 'any', f: [['bones', 1, 0.8, 1.2, { flat: 1 }]] },
  { lv: 1, sp: 17, p: 0.8, d: [0.8, 36], hab: 'reef', f: [['bommie', 1, 0.7, 1.5]] },
  { lv: 1, sp: 16, p: 0.75, d: [3, 36], hab: 'kelp', f: [['grove', 1, 0, 0, { kelp: 1 }]] },
  { lv: 1, sp: 20, p: 0.7, d: [0.5, 13], hab: 'grass', f: [['meadow', 1, 0.9, 1.5]] },
  { lv: 1, sp: 60, p: 0.4, d: [0.6, 190], hab: 'any', f: [['rock', 1, 6, 22]] },
  { lv: 1, sp: 40, p: 0.45, d: [30, 200], hab: 'any', f: [['garden', 1, 0.8, 1.6]] },
  { lv: 1, sp: 30, p: 0.7, d: [200, 1000], hab: 'cwc', f: [['mound', 1, 0.8, 2]] },
  { lv: 1, sp: 55, p: 0.45, d: [1000, 12000], hab: 'any', f: [['deepgarden', 1, 0.8, 1.6]] },
  { lv: 1, sp: 900, p: 0.3, d: [1500, 8000], hab: 'any', vent: 2, f: [['ventfield', 1, 0.8, 1.4]] },
  { lv: 1, sp: 1400, p: 0.3, d: [600, 8000], hab: 'any', f: [['bones', 1, 0.8, 1.2, { flat: 1 }]] },
  { lv: 2, sp: -0.6, p: 0.7, d: [0.5, 40], hab: 'reef', f: [['reeftract', 1, -0.18, -0.4]] },
  { lv: 2, sp: -0.7, p: 0.6, d: [3, 40], hab: 'kelp', f: [['canopy', 1, -0.15, -0.35, { surf: 1 }]] },
  { lv: 2, sp: -4, p: 0.3, d: [1500, 8000], hab: 'any', vent: 3, f: [['ventfield', 1, 3, 5]] },   /* the biggest chimneys stand 45-60 m */
  { lv: 2, sp: -1.0, p: 0.45, d: [220, 1000], hab: 'cwc', f: [['cwctract', 1, -0.2, -0.5]] },
];
// families that live in the sunlit zone stay drawn when the camera is above the water (seen through the shallows)
const SHALLOW = new Set(['branch', 'table', 'brain', 'fan', 'soft', 'sponge', 'barrel', 'kelp', 'grass', 'rock', 'head', 'stone', 'bommie', 'grove', 'meadow', 'reeftract']);   /* not the kelp canopy: it floats just under the surface and is seen from below (from above, the sea shader's own shallows show the bed) */
const FAM_ZONE = { branch: [0, 40], table: [0, 40], brain: [0, 40], fan: [0, 200], soft: [0, 200], sponge: [0, 200], barrel: [0, 200], kelp: [0, 40], grass: [0, 15], rock: [0, 1000], head: [0, 40], stone: [0, 40], cwc: [200, 1000], glass: [1000, 12000], cloud: [1000, 3300], seapen: [200, 6000], crinoid: [1000, 12000], nodules: [3500, 12000], chimney: [1500, 8000], tubeworm: [1500, 8000], bones: [600, 8000], bommie: [0, 40], grove: [0, 40], meadow: [0, 15], garden: [30, 200], mound: [200, 1000], deepgarden: [1000, 12000], ventfield: [1500, 8000], reeftract: [0, 40], canopy: [0, 40], cwctract: [200, 1000] };
export { FAM_ZONE, LIFE_TRI };

const PT_S = { position: 3, aV: 3, aT: 2, aC: 3, aS: 1 };
const _m4 = new THREE.Matrix4(), _q = new THREE.Quaternion(), _p = new THREE.Vector3(), _s = new THREE.Vector3(), _e = new THREE.Euler(), _c = new THREE.Color();

export class SeaLife {
  constructor(g) {
    this.g = g; this.grp = new THREE.Group(); this.grp.name = 'sealife'; g.scene.add(this.grp);
    this.matO = slMat({ skin: true }); this.matT = slMat({ skin: true, transparent: true, opacity: 0.55, depthWrite: false }); this.matF = slMat({ floor: true }); this.matS = slMat({ scn: true });
    for (const S of Object.values(SPECIES)) { const k = KINDS[S.kind]; if (k) k.mat = k.slMat === 't' ? this.matT : this.matO; }
    // scenery families
    const C = sceneryModels(); this.fam = {};
    for (const key in C) {
      const geo = C[key].m.geometry(), mesh = new THREE.InstancedMesh(geo, this.matS, FAM_CAP); mesh.count = 0; mesh.frustumCulled = false; mesh.receiveShadow = true; mesh.name = 'sl_' + key;
      mesh.instanceMatrix.setUsage(THREE.DynamicDrawUsage); mesh.setColorAt(0, _c.set(0xffffff)); mesh.instanceColor.setUsage(THREE.DynamicDrawUsage); this.grp.add(mesh);
      const tris = geo.index ? geo.index.count / 3 : geo.attributes.position.count / 3; geo.computeBoundingBox(); this.fam[key] = { key, top: Math.max(0, geo.boundingBox.max.y), mesh, tint: C[key].tint.map((h) => new THREE.Color(h)), n: 0, tris, cap: Math.max(12, Math.min(FAM_CAP, Math.floor((FAM_TRI * (FAM_W[key] || 1)) / Math.max(1, tris)))) };
    }
    // a transparent stand-in so the jellyfish program is compiled with the rest (its batch only exists once a jelly spawns)
    { const k = KINDS.sl_moonjelly, m = new THREE.InstancedMesh(k.geo, this.matT, 1); m.count = 0; m.frustumCulled = false; m.receiveShadow = true; m.setColorAt(0, _c.set(0xffffff)); this.grp.add(m); this.warmT = m; }
    { const k = KINDS[SPECIES.anthias.kind], m = new THREE.InstancedMesh(k.geo, this.matO, 1); m.count = 0; m.frustumCulled = false; m.receiveShadow = true; m.setColorAt(0, _c.set(0xffffff)); this.grp.add(m); this.warmO = m; }   /* and the fishes' (the scenery has a material of its own) */
    // the sea floor patch
    const N = (this.fN = LO ? 41 : 73), fg = new THREE.BufferGeometry(), nV = N * N, idx = [];
    for (let j = 0; j < N - 1; j++) for (let i = 0; i < N - 1; i++) { const a = j * N + i; idx.push(a, a + N, a + 1, a + 1, a + N, a + N + 1); }
    fg.setIndex(idx); fg.setAttribute('position', new THREE.BufferAttribute(new Float32Array(nV * 3), 3)); fg.setAttribute('normal', new THREE.BufferAttribute(new Float32Array(nV * 3), 3)); fg.setAttribute('color', new THREE.BufferAttribute(new Float32Array(nV * 3), 3)); fg.setAttribute('aFx', new THREE.BufferAttribute(new Float32Array(nV * 4), 4));
    for (const k of ['position', 'normal', 'color']) fg.attributes[k].setUsage(THREE.DynamicDrawUsage);
    this.floor = new THREE.Mesh(fg, this.matF); this.floor.frustumCulled = false; this.floor.receiveShadow = true; this.floor.name = 'sl_floor'; this.grp.add(this.floor);
    // glow particles
    const pg = new THREE.BufferGeometry(), P = PTS;
    pg.setAttribute('position', new THREE.BufferAttribute(new Float32Array(P * 3), 3)); pg.setAttribute('aV', new THREE.BufferAttribute(new Float32Array(P * 3), 3)); pg.setAttribute('aT', new THREE.BufferAttribute(new Float32Array(P * 2).fill(-1e4), 2)); pg.setAttribute('aC', new THREE.BufferAttribute(new Float32Array(P * 3), 3)); pg.setAttribute('aS', new THREE.BufferAttribute(new Float32Array(P), 1));
    for (const k in pg.attributes) pg.attributes[k].setUsage(THREE.DynamicDrawUsage);
    this.ptsMat = bendable(new THREE.ShaderMaterial({ uniforms: THREE.UniformsUtils.merge([THREE.UniformsLib.fog, { uPx: { value: 400 } }]), vertexShader: PV, fragmentShader: PF, transparent: true, depthWrite: false, blending: THREE.AdditiveBlending, fog: true }));
    this.ptsMat.uniforms.uT = U.uT;
    this.pts = new THREE.Points(pg, this.ptsMat); this.pts.frustumCulled = false; this.ptDrawn = true; this.ptFull = false; this.pts.onBeforeRender = () => { this.ptDrawn = true; this.ptFull = false; }; this.pts.name = 'sl_glow'; this.grp.add(this.pts); this.pI = 0; this.pLo = P; this.pHi = -1;
    this.world = null; this.ents = null; this.schools = []; this.tiles = new Map(); this.vents = []; this.rr = 0; this.spawnT = 0; this.tileT = 0; this.lv = -1; this.stat = { eaten: 0, spawned: 0, recycled: 0, subEat: 0, sparks: 0 };
    this.on = false; this.first = true; this.fwA = null; this.lev = new Leviathans(this);
  }
  /** a bite under water (js/swim.js snap) at (x, y, z) with reach `radius`: what it does to a hunter there (js/leviathan.js). null: nothing in reach */
  bitten(m, x, y, z, radius) { return this.on && this.lev ? this.lev.bitten(m, x, y, z, radius) : null; }
  dispose() {
    this.clearWorld(true); if (this.lev) { this.lev.dispose(); this.lev = null; }
    if (this.grp.parent) this.grp.parent.remove(this.grp);
    this.grp.traverse((o) => { if (o.isInstancedMesh) o.dispose(); if (o.geometry) o.geometry.dispose(); });
    for (const m of [this.matO, this.matT, this.matF, this.matS, this.ptsMat]) m.dispose();
    for (const S of Object.values(SPECIES)) { const k = KINDS[S.kind]; if (k && (k.mat === this.matO || k.mat === this.matT)) k.mat = null; }
  }
  // ---------------------------------------------------------------- world state
  seaWorld(w) { return !!w && (this.g.tier | 0) <= 3 && typeof w.heightAt === 'function'; }
  clearWorld(remove) {
    const g = this.g;
    if (remove && this.ents && this.ents === g.ents) for (const s of this.schools) for (const e of s.m) if (e.alive && !e.abs) g.ents.remove(e);
    this.schools.length = 0; this.tiles.clear(); this.vents.length = 0; this.lv = -1; this.tT = 0; this.floorAt = null;
    for (const k in this.fam) { const f = this.fam[k]; f.mesh.count = 0; f.mesh.visible = false; f.n = 0; }
    this.floor.visible = false; this.count = 0; this.tris = 0;
  }
  setWorld(w) {
    this.clearWorld(false); if (w && this.lev && this.seaWorld(w)) this.lev.setWorld(w, w.unit || 1); else if (this.lev) this.lev.clear(); this.world = w; this.ents = this.g.ents; this.on = this.seaWorld(w);
    this.u = (w && w.unit) || 1; U.uUnit.value = this.u; this.tier = this.g.tier | 0; this.isles = !!(w && w.isles);
    this.noise = new Noise((((w && w.seed) | 0) * 13 + 977) >>> 0); this.seed = (w && w.seed) | 0;
    this.cap = CAP[clamp(this.tier, 0, 3)] || 0; this.first = true; this.spawnT = 0; this.tileT = 0;
    if (this.ents) for (const S of Object.values(SPECIES)) { const k = KINDS[S.kind]; if (k && !this.ents.capHint[k.name]) this.ents.capHint[k.name] = Math.min(this.cap, 380); }
  }
  /** depth of the sea floor at local (x, z), in metres (<= 0 on land) */
  depthAt(x, z) { return (SEA - this.world.heightAt(x, z)) / this.u; }
  /** biome at real (xr, zr) metres with floor depth d: reef (warm shallows), kelp (cool shallows), grass, cwc (cold-water coral in the twilight) */
  biome(xr, zr, d, hab) {
    if (hab === 'any') return true; const n = this.noise, city = !this.isles;
    const warm = city ? 0.18 + n.fbm(xr / 520 + 3.1, zr / 520 - 7.3, 2) : 0.12 + n.fbm(xr / 60000 + 3.1, zr / 60000 - 7.3, 2) + 0.2 * n.fbm(xr / 4000, zr / 4000, 2);
    if (hab === 'reef') return warm > 0 && n.fbm(xr / 70 + 11, zr / 70 - 4, 3) + (city ? 0.12 : 0.22) > 0;
    if (hab === 'kelp') return warm < 0.05 && n.fbm(xr / 90 - 13, zr / 90 + 2, 3) + 0.15 > 0;
    if (hab === 'grass') return n.fbm(xr / 45 + 5, zr / 45 + 9, 3) > 0.12 && !this.biome(xr, zr, d, 'reef');
    if (hab === 'cwc') return n.fbm(xr / 260 - 2, zr / 260 + 6, 2) > -0.05;
    return true;
  }
  // ---------------------------------------------------------------- per frame
  tick(dt) {
    const g = this.g; if (g.state !== 'play' && g.state !== 'attract') return;
    if (this.world !== g.world || this.ents !== g.ents) this.setWorld(g.world);
    if (this.warmT.visible) this.warmT.visible = this.warmO.visible = false;
    U.uT.value = g.t || 0;
    if (!this.on) { this.pts.visible = false; return; }
    const P = g.player, cam = g.camera; if (!P || !cam) return;
    const fog = g.scene.fog, den = fog && fog.density > 0 ? fog.density : 0.001, vis = 2.0 / den;
    const R = Math.max(P.R, 0.02), u = this.u, hM = (g.dispH ? g.dispH(R) : 2.3 * R / u), under = cam.position.y < SEA - 0.01;
    this.R = R; this.hM = hM; this.vis = vis; this.under = under; this.camD = Math.max(0, (SEA - cam.position.y) / u);
    { const fc = fog && fog.color, k = under && fc ? 1.2 * smoothstep(150, 1000, this.camD) : 0; U.uAmb.value.setRGB(k && fc.r * k, k && fc.g * k, k && fc.b * k); if (fc) U.uWat.value.copy(fc); U.uRim.value = under ? (LO ? 0.8 : 1) : 0; }
    { const wu = this.world.waterMat && this.world.waterMat.uniforms, ga = this.world.shore ? this.world.shGale || 0 : (wu && wu.uGale && wu.uGale.value) || 0; U.uDay.value = (g.swim && g.swim.view && g.swim.view.night ? 0.12 : 1) * (1 - 0.6 * Math.min(1, ga)); }   /* moonlight, storm clouds */
    { const vw = g.swim && g.swim.view; U.uSunK.value = vw && vw.under && vw.sunK > 0 ? vw.sunK : 1; U.uAmbK.value = vw && vw.under && vw.ambK > 0 ? vw.ambK : 1; }   /* the dive view (js/swim.js) dims the scene's lights by the camera's depth; each shape here is lit by its own depth instead, so the dimming is undone, not doubled */   /* in the dark the shapes still read against the water: lit a little by the water's own colour (the dive view's fog, js/swim.js) */
    this.Rs = Math.min(vis * (under ? 1.0 : 0.6), 24 * R + 20 * u); this.lvNow = hM < 14 ? 0 : hM < 220 ? 1 : 2;
    this.lure(P, cam);
    this.tickCreatures(dt, P);
    this.tileT -= dt; if (this.tileT <= 0 || this.first) { this.tileT = 0.3; this.updateTiles(cam); }
    this.genTiles(this.first ? 400 : 3); this.seen(cam, dt);
    this.updateFloor(cam);
    this.tickVents(dt);
    this.disturb(dt, P); this.ambient(dt);
    if (this.lev) this.lev.tick(dt);
    this.flushPts(); this.pts.visible = under && (this.pHi >= 0 || !!this.pAny);   /* the glow of the deep is seen from under the water only */ this.ptsMat.uniforms.uPx.value = (g.H || 600) * 0.5 / Math.tan((cam.fov * Math.PI) / 360);
    this.first = false;
  }
  lure(P, cam) {
    const d = Math.max(0, (SEA - P.y) / this.u), k = this.under ? smoothstep(25, 400, d) : 0, L = U.uLure.value, mp = P.mouthPos;
    if (k <= 0 || !P.alive) { L.w = 0; return; }
    L.set(mp.x, mp.y + 0.9 * P.R, mp.z, 10 * P.R + 4 * this.u); U.uLureC.value.setRGB(0.25 * k, 0.75 * k, 0.9 * k);
  }
  // ---------------------------------------------------------------- creatures
  /** a species matters to a hero of this size: not a speck (a whole school stands in for specks), not so big it is scenery */
  sizeOk(S) {
    const u = this.u, R = this.R, L = S.L * u;
    if (L < 0.022 * R || L > 10 * R) return false;
    if (S.ball) { const B = SPECIES[S.ball]; if (B && B.L * u >= 0.022 * R && L < 0.035 * R) return false; }   /* the school as one entity takes over */
    if (S.school && SPECIES[S.school.slice(3)] && SPECIES[S.school.slice(3)].L * u >= 0.035 * R) return false;   /* the fish themselves are still big enough */
    return true;
  }
  eligible(S, d, F, xr, zr, lo, hi) {
    if (!this.sizeOk(S)) return null; const L = S.L * this.u;
    if (F < (S.floor || 0) || F < 0.6) return null;
    const cl = 0.4 + 0.6 * S.L; let a = S.d[0], b = Math.min(S.d[1], F - cl);
    if (S.hab === 'bottom') { if (F < S.d[0] || F > S.d[1]) return null; a = b = F - (S.hover || 0.1) * S.L; }
    a = Math.max(a, lo); b = Math.min(b, hi); if (b < a) return null;
    if (S.hab === 'reef' && (F > 45 || !this.biome(xr, zr, F, 'reef'))) return null;
    if (S.hab === 'kelp' && (F > 45 || !this.biome(xr, zr, F, 'kelp'))) return null;
    if (S.hab === 'open' && F < 8) return null;
    return [a, b];
  }
  spawnOne(cx, cz, rIn, rOut) {
    const g = this.g, u = this.u, cone = !this.first && this.fwA !== null && Math.random() < 0.7, a = cone ? this.fwA + (Math.random() - 0.5) * 1.5 : Math.random() * TAU;   /* most new life comes in where the camera looks, nearer: it is there to be seen */
    if (cone) { rIn = 0.25 * rOut; rOut *= 0.6; } const r = rIn + (rOut - rIn) * Math.sqrt(Math.random()), x = cx + Math.cos(a) * r, z = cz + Math.sin(a) * r;
    if (this.world.limit && Math.hypot(x, z) > this.world.limit * 0.98) return 0;
    const F = this.depthAt(x, z); if (F < 0.6) return 0;
    const xr = x / u, zr = z / u, V = (this.Rs / u) * (cone ? 0.3 : 0.6), lo = Math.max(0, this.camD - V), hi = this.camD + V;   /* near the camera's own depth: further up or down they would be out of sight, and soon out of range */
    let tw = 0; const el = this._el || (this._el = []); el.length = 0;
    const room = LIFE_TRI - this.tris; for (const key in SPECIES) { const S = SPECIES[key]; if ((KINDS[S.kind].tris || 0) * S.n[0] > room) continue; const w = this.eligible(S, 0, F, xr, zr, lo, hi); if (!w) continue; const sw = S.w * (S.glow && this.camD > 200 ? 2.5 : 1); el.push(S, w, sw); tw += sw; }   /* in the dark the glowing ones are what the eye finds */
    if (!el.length) return 0;
    let t = Math.random() * tw, S = el[0], W = el[1]; for (let i = 0; i < el.length; i += 3) { t -= el[i + 2]; if (t <= 0) { S = el[i]; W = el[i + 1]; break; } }
    const kt = KINDS[S.kind].tris || 0, n = Math.min(this.cap - this.count, Math.floor(room / Math.max(1, kt)), Math.round(S.n[0] + Math.random() * (S.n[1] - S.n[0]))); if (n <= 0) return 0;
    const dm = W[0] + Math.random() * (W[1] - W[0]), L = S.L * u, k = KINDS[S.kind];
    const sch = { S, k, kt, x, y: SEA - dm * u, z, hd: Math.random() * TAU, v: 0, vy: 0, m: [], o: [], sp: L * (1.1 + 1.3 * Math.cbrt(n)), fl: 0, ft: 0, fy: SEA - F * u, fyT: 0, ph: Math.random() * 100, lo: SEA - W[1] * u, hi: SEA - W[0] * u, L };
    if (S.hab === 'bottom') { sch.lo = sch.hi = sch.y; sch.sp = L * (2 + 2 * Math.cbrt(n)); }
    else if (S.floor && this.shallowRim(sch, 0.9, 1.3)) return 0;   /* a wide school needs deep enough water under all of it, not just its centre */
    for (let i = 0; i < n; i++) {
      const s = u * (0.82 + 0.36 * Math.random()), ox = (Math.random() - 0.5) * 2, oy = (Math.random() - 0.5) * (S.hab === 'bottom' ? 0 : 1.1), oz = (Math.random() - 0.5) * 2;
      const e = g.ents.add(S.kind, x + ox * sch.sp, sch.y + oy * sch.sp, z + oz * sch.sp, { s, yaw: sch.hd }); if (!e) break;
      e.slS = sch; sch.m.push(e); sch.o.push(ox, oy, oz, Math.random() * TAU);
    }
    if (!sch.m.length) return 0;
    this.schools.push(sch); this.count += sch.m.length; this.tris += kt * sch.m.length; this.stat.spawned += sch.m.length; return sch.m.length;
  }
  /** true when the water under the rim of a school (its spread, opened up when it scatters, times k) is shallower than f of what its kind needs */
  shallowRim(s, f, k = 1) { if (s.S.hab === 'bottom' || !s.S.floor) return false; const r = s.sp * (1 + 1.6 * s.fl) * k, a0 = Math.random() * TAU; for (let i = 0; i < 4; i++) { const a = a0 + i * TAU / 4; if (this.depthAt(s.x + Math.cos(a) * r, s.z + Math.sin(a) * r) < f * s.S.floor) return true; } return false; }
  dropSchool(i) { const s = this.schools[i], g = this.g; for (const e of s.m) { if (e.alive && !e.abs) { g.ents.remove(e); this.stat.recycled++; } else if (!e.slOut) { e.slOut = true; this.stat.eaten++; } }   /* one eaten or being swallowed since the last move: counted (sea life never adds to world progress: js/game.js, js/monster.js, js/destroy.js) */ this.count -= s.m.length; this.tris -= s.kt * s.m.length; this.schools[i] = this.schools[this.schools.length - 1]; this.schools.pop(); }
  tickCreatures(dt, P) {
    const g = this.g, cam = g.camera, cx = cam.position.x, cy = cam.position.y, cz = cam.position.z, Rs = this.Rs, u = this.u;
    // recycle: far from the camera, or of a size that no longer matters to the hero
    for (let n = 0; n < 6 && this.schools.length; n++) {
      this.rr = (this.rr + 1) % this.schools.length; const s = this.schools[this.rr], dx = s.x - cx, dy = (s.y - cy) * 1.0, dz = s.z - cz;
      const far = dx * dx + dz * dz + dy * dy > (1.45 * Rs + s.sp) ** 2, shoal = s.S.floor && (s.fy > SEA - 0.6 * s.S.floor * this.u || this.shallowRim(s, 0.8));   /* driven into water far too shallow for its kind, or spread out over it: gone (out of sight, it would have turned back) */
      if (far || shoal || !s.m.length || !this.sizeOk(s.S)) this.dropSchool(this.rr);
    }
    // spawn (the camera's heading: new life mostly comes in where it looks)
    { const f = this._fw2 || (this._fw2 = new THREE.Vector3()); cam.getWorldDirection(f); this.fwA = Math.hypot(f.x, f.z) > 0.15 ? Math.atan2(f.z, f.x) : null; }
    this.spawnT -= dt;
    if (this.cap > 0 && this.count < this.cap && this.spawnT <= 0) {
      const tries = this.first ? 160 : 4; let made = 0;
      for (let i = 0; i < tries && this.count < this.cap; i++) made += this.spawnOne(cx, cz, this.first ? 0 : 0.55 * Rs, Rs);
      this.spawnT = made ? 0.05 : 0.25;
    }
    // move
    const mons = g.monsters, under = this.under;
    for (let si = this.schools.length - 1; si >= 0; si--) {
      const s = this.schools[si], S = s.S, L = s.L;
      // the eaten: gone from the school; the world's progress does not count the sea's refill
      for (let i = s.m.length - 1; i >= 0; i--) { const e = s.m[i]; if (e.alive && !e.abs) continue; if (!e.slOut) { e.slOut = true; this.stat.eaten++; if ((SEA - e.y) / u > 150) this.burst(e.x, e.y, e.z, L * 2, 6); } s.m.splice(i, 1); s.o.splice(i * 4, 4); this.count--; this.tris -= s.kt; }
      if (!s.m.length) { this.schools[si] = this.schools[this.schools.length - 1]; this.schools.pop(); continue; }
      // the nearest threat
      let tx = 0, tz = 0, ty = 0, th = 0, tr = 0;
      for (const m of mons) { if (!m.alive || m.maxSize < 0.45 * L * (S.school ? 0.3 : 1)) continue; const my = m.y + 0.8 * m.R, dx = s.x - m.x, dy = s.y - my, dz = s.z - m.z, d = Math.hypot(dx, dy, dz), fr = 2.4 * m.R + 10 * L + s.sp; if (d < fr && d > 1e-6) { const k = 1 - d / fr; if (k > th) { th = k; tx = dx / d; ty = dy / d; tz = dz / d; tr = m.R; } } }
      s.fl = damp(s.fl, th > 0 ? 1 : 0, th > 0 ? 6 : 0.8, dt);
      if (th > 0 && S.spd > 0.001 && !(s.turn > 0)) { s.hd = Math.atan2(tx, tz) + Math.sin(s.ph) * 0.3; if (!s.fled) { s.fled = true; if ((SEA - s.y) / u > 200 && s.m.length) this.burst(s.x, s.y, s.z, s.sp * 2, LO ? 6 : 14); } } else { s.fled = false; s.hd += Math.sin(g.t * 0.3 + s.ph) * 0.35 * dt; }
      if (th > 0) s.thR = tr; const v = Math.max(S.spd * L * (1 + 3.2 * s.fl), s.fl * 0.25 * (s.thR || 0)); s.v = damp(s.v, v, 2, dt);   /* a slow swarm before a monster hundreds of times its size still bolts, as far as the eye can tell */
      // keep to the band, off the floor and clear of land ahead
      s.fyT -= dt; if (s.fyT <= 0) { s.fyT = 0.4 + Math.random() * 0.3; const pr = s.sp * (1 + 1.6 * s.fl) + 3 * L, ax = s.x + Math.sin(s.hd) * pr, az = s.z + Math.cos(s.hd) * pr, fa = this.world.heightAt(ax, az); s.fy = this.world.heightAt(s.x, s.z); if (fa > Math.min(s.y - 0.5 * L - 0.5 * s.sp, SEA - (S.floor || 0) * u) || (this.world.limit && Math.hypot(ax, az) > this.world.limit * 0.97)) s.turn = 1.6; }   /* turn from a slope ahead, or from water too shallow for its kind */
      if (s.turn > 0) { s.turn -= dt; s.hd += 2.2 * dt; }
      const bot = S.hab === 'bottom';
      if (bot) s.y = s.fy + (S.hover || 0.1) * L;
      else { const lo = Math.max(s.lo, s.fy + 0.6 * L + 0.4 * s.sp), hi = Math.min(s.hi, SEA - 0.3 * L - 0.3 * s.sp); let wy = Math.sin(g.t * 0.11 + s.ph) * 0.5 + 0.5; let tyy = hi >= lo ? lo + (hi - lo) * wy : hi; if (th > 0) tyy += ty * s.sp; s.vy = damp(s.vy, clamp((tyy - s.y) * 0.4, -v, v), 1.5, dt); s.y += s.vy * dt; if (s.y < s.fy + 0.3 * L) s.y = s.fy + 0.3 * L; if (s.y > SEA - 0.2 * L) s.y = SEA - 0.2 * L; }
      s.x += Math.sin(s.hd) * s.v * dt; s.z += Math.cos(s.hd) * s.v * dt;
      // the members: a loose ball round the centre that opens up when the school scatters
      const sp = s.sp * (1 + 1.6 * s.fl), spv = s.sp * (1 + 0.4 * s.fl), pt = clamp(-s.vy / Math.max(1e-6, s.v + 1e-6), -0.6, 0.6) * 0.6;
      const um = this.world.waterMat && this.world.waterMat.uniforms.uAmp, top = SEA - Math.max(0.3 * L, Math.min(0.72 * (um ? um.value : 0) + 0.15 * L, 0.5 * Math.max(0, SEA - s.fy)));   /* no member hangs in the air over a trough of the swell */
      for (let i = 0; i < s.m.length; i++) {
        const e = s.m[i], o = i * 4, w = s.o[o + 3], wb = Math.sin(g.t * 0.7 + w) * 0.25;
        const nx = s.x + (s.o[o] + wb) * sp, ny = bot ? (this.world.heightAt(e.x, e.z) + (S.hover || 0.1) * L * e.s / u) : s.y + (s.o[o + 1] + Math.cos(g.t * 0.5 + w) * 0.15) * spv, nz = s.z + (s.o[o + 2] - wb) * sp;
        const vx = nx - e.x, vz = nz - e.z; e.x = nx; e.y = ny > top ? top : ny; e.z = nz;
        if (under && L > 0.2 * this.R) { /* a big animal does not swim into the lens: it goes round it */ const lx = e.x - cx, ly = e.y - cy, lz = e.z - cz, ld = Math.hypot(lx, ly, lz), lk = 1.5 * L * e.s / u; if (ld < lk && ld > 1e-4) { const q = lk / ld; e.x = cx + lx * q; if (!bot) e.y = Math.min(top, cy + ly * q); e.z = cz + lz * q; } }
        if (S.spd > 0.001 || s.fl > 0.05) e.yaw = s.hd + Math.sin(g.t * 0.9 + w) * 0.25 * (1 - s.fl) + (vx * vx + vz * vz > 1e-12 && s.fl > 0.3 ? 0 : 0);
        e.pitch = bot ? 0 : pt;
        if (e.hk !== null) g.ents.hashMove(e); g.ents.write(e);
      }
    }
    // a monster swimming with its head under the surface eats no ordinary food (js/monster.js), but it takes what swims with it
    for (const m of mons) {
      if (!m.alive || !m.subm || m.human || m.swallowed) continue; const R = m.R, reach = 1.35 * R + 0.5 * skR(R), mp = m.mouthPos; let budget = 8;
      g.ents.query(mp.x, mp.z, reach + 2 * R, (e) => {
        if (budget <= 0 || !e.alive || e.abs || !e.k.sea) return; if (e.size > m.maxSize || e.size < m.minSize) return;
        const d = Math.hypot(e.x - mp.x, e.z - mp.z); if (d > reach + Math.min(e.r * 0.5, m.maxSize * 0.3) || Math.abs(e.y - mp.y) > reach) return;
        budget--; this.stat.subEat++; m.grab(e);
      });
    }
    // the glowing ones flash: a spark on a random member of a lit school near the camera (lanternfish, squid, jellies, anglers)
    this.gT = (this.gT || 0) + dt * (LO ? 6 : 20); const V2 = (this.vis * 0.7) ** 2;
    for (let n = 0; this.gT >= 1 && n < 8; n++) { this.gT -= 1; if (!this.schools.length) break; const s = this.schools[(Math.random() * this.schools.length) | 0]; if (!s.S.glow || (SEA - s.y) / u < 120) continue; const dx = s.x - cx, dy = s.y - cy, dz = s.z - cz; if (dx * dx + dy * dy + dz * dz > V2) continue; const e = s.m[(Math.random() * s.m.length) | 0]; if (!e) continue; const c = Math.random(), hi = Math.random() < 0.12, k = hi ? 1 : 0.45, sw = s.S.school ? 0.5 * s.L * e.s / u : 0, a = Math.random() * TAU, b = Math.random() - 0.5;   /* a swarm sparkles all through, a single animal at its body; mostly dim blue-green, a few bright */
      this.emit(e.x + Math.cos(a) * sw * Math.random(), e.y + b * sw * 0.55, e.z + Math.sin(a) * sw * Math.random(), 0, 0, 0, 0.5 + Math.random() * 0.9, (0.05 + 0.15 * c) * k, (0.6 + 0.3 * c) * k, (0.75 + 0.2 * c) * k, Math.max(0.4 * u, (s.S.school ? 0.05 : 0.5) * s.L * e.s / u) * (hi ? 1.5 : 1)); }
    this.flushEnts(); void under;
  }
  flushEnts() { if (this.g.ents.view) return; for (const key in SPECIES) { const k = KINDS[SPECIES[key].kind], b = k && k.batch; if (!b) continue; if (b.dirty) { b.mesh.instanceMatrix.needsUpdate = true; b.dirty = false; } if (b.cdirty) { b.mesh.instanceColor.needsUpdate = true; b.cdirty = false; } } }
  // ---------------------------------------------------------------- scenery tiles
  tileM(lv) { return lv === 0 ? 48 : lv === 1 ? 600 : 3000 * Math.pow(2, Math.round(Math.log2(Math.max(1, this.hM / 600)))); }
  updateTiles(cam) {
    const lv = this.lvNow, u = this.u, T = this.tileM(lv) * u; if (lv !== this.lv || T !== this.tT) { this.lv = lv; this.tT = T; this.hMq = Math.max(600, this.hM); this.tiles.clear(); this.vents.length = 0; this.dirty = true; }
    const cx = cam.position.x, cz = cam.position.z, rad = Math.min(this.vis * (this.under ? 1.05 : 0.7), lv === 0 ? 70 * u + 30 * this.R : lv === 1 ? 14 * this.hM * u : 1e9, 12 * T) + 0.75 * T;
    const i0 = Math.floor((cx - rad) / T), i1 = Math.floor((cx + rad) / T), j0 = Math.floor((cz - rad) / T), j1 = Math.floor((cz + rad) / T), want = this._want || (this._want = new Set()); want.clear();
    if ((i1 - i0 + 1) * (j1 - j0 + 1) < 900) for (let i = i0; i <= i1; i++) for (let j = j0; j <= j1; j++) { const x = (i + 0.5) * T, z = (j + 0.5) * T; if (Math.hypot(x - cx, z - cz) > rad) continue; const key = i * 100003 + j; want.add(key); if (!this.tiles.has(key)) this.tiles.set(key, { key, i, j, x, z, done: false, d: 0, list: null }); }
    for (const [key, t] of this.tiles) { if (!want.has(key)) { this.tiles.delete(key); if (t.done) this.dirty = true; } else t.d = Math.hypot(t.x - cx, t.z - cz); }
    this.tileRad = rad;
  }
  genTiles(budget) {
    let n = 0; const todo = []; for (const t of this.tiles.values()) if (!t.done) todo.push(t); todo.sort((a, b) => a.d - b.d);
    for (const t of todo) { if (n++ >= budget) break; this.genTile(t); this.dirty = true; }
    if (this.dirty) { this.dirty = false; this.rebuild(); }
  }
  genTile(t) {
    const u = this.u, lv = this.lv, T = this.tileM(lv), list = (t.list = []), x0 = t.i * T, z0 = t.j * T; t.done = true;
    for (let ri = 0; ri < RULES.length; ri++) {
      const r = RULES[ri]; if (r.lv !== lv) continue; const sp = r.sp > 0 ? r.sp : -r.sp * this.hMq;
      const a0 = Math.ceil(x0 / sp - 1e-9), a1 = Math.floor((x0 + T) / sp - 1e-9), b0 = Math.ceil(z0 / sp - 1e-9), b1 = Math.floor((z0 + T) / sp - 1e-9);
      if ((a1 - a0 + 1) * (b1 - b0 + 1) > 4000) continue;
      for (let a = a0; a <= a1; a++) for (let b = b0; b <= b1; b++) {
        if (hash3(a, b, ri * 31 + this.seed) > r.p) continue;
        const xr = (a + 0.15 + 0.7 * hash3(a, b, ri * 31 + 7)) * sp, zr = (b + 0.15 + 0.7 * hash3(a, b, ri * 31 + 9)) * sp, x = xr * u, z = zr * u;
        if (this.world.limit && Math.hypot(x, z) > this.world.limit * 1.02) continue;
        const d = this.depthAt(x, z); if (d < r.d[0] || d > r.d[1] || !this.biome(xr, zr, d, r.hab)) continue;
        if (r.vent) { this.vents.push({ x, y: SEA - d * u, z, lv: r.vent, t: 0, key: t.key, r: (r.vent === 3 ? 0.2 * this.hMq : 12) * u }); if (r.vent === 1) this.ventField(list, x, z, a, b, ri, t.key); if (r.vent === 1 || !r.f.length) continue; }
        if (!r.f.length) continue; if (r.head) { this.reefHead(list, r.f, xr, zr, d, a, b); continue; }
        let tw = 0; for (const f of r.f) tw += f[1]; let q = hash3(a, b, ri * 31 + 13) * tw, F = r.f[0]; for (const f of r.f) { q -= f[1]; if (q <= 0) { F = f; break; } }
        const o = F[4] || {}; if ((o.d0 && d < o.d0) || (o.d1 && d > o.d1)) continue; if (d < 3.4 && this.world.shore) continue;   /* SHORE: bare sand where the waves break */
        const h = hash3(a, b, ri * 31 + 17); let s = F[2] + (F[3] - F[2]) * h, sy = 1, y = SEA - d * u;
        if (o.kelp) { s = clamp((d * 0.92) / 12, 0.25, 3) * (0.85 + 0.2 * h); }
        if (F[2] < 0) s = -s * this.hMq;   /* far-above patches: a fraction of the hero's height */
        if (F[2] < 0) { let ok = false; for (let k = 0; k < 4 && !ok; k++) { ok = true; const rr = 0.75 * s * u; for (let q = 0; q < 4 && ok; q++) { const dq = this.depthAt(x + (q === 0 ? rr : q === 1 ? -rr : 0), z + (q === 2 ? rr : q === 3 ? -rr : 0)); if (dq < 0.3 || dq > r.d[1] * 1.6 + 15 || Math.abs(dq - d) > 0.05 * s + 4) ok = false; } if (!ok) s *= 0.6; } if (!ok) continue; }   /* a far-above patch is a flat piece laid on the bed: only where the bed is flat under it (shrunk until its rim sits on the bed, else none), never over land or the deep. A tilted floor left its rim hanging in open water, read as a sunken island */
        if (o.surf) { const fm = this.fam[F[0]]; y = SEA - (0.4 + 0.002 * s) * u - (fm ? fm.top * s * u * sy : 0); } else if (F[2] < 0) y = Math.min(y, SEA - 3 * u);   /* a far-above patch lies under the surface (the kelp canopy just under it) */
        { const fm = this.fam[F[0]]; if (fm && fm.top > 0 && !o.surf) { const room = SEA - 0.3 * u - y, top = fm.top * s * u * sy; if (top > room) { if (room < 0.35 * top) continue; s *= room / top; } } }   /* nothing grows through the surface: a coral head in shallow water is scaled to stay under it */
        list.push(F[0], x, y, z, hash3(a, b, ri * 31 + 19) * TAU, s * u, sy, Math.floor(hash3(a, b, ri * 31 + 23) * 8));
      }
    }
    if (lv <= 1 && this.world.far) this.landmarks(t, x0, z0, T, list);
  }
  /** the places js/farsea.js names (marks): a whale's skeleton picked clean, a field of hot vents. Always there, not left to the dice */
  landmarks(t, x0, z0, T, list) {
    const M = this.world.far.marks || [], u = this.u; for (let i = 0; i < M.length; i++) {
      const m = M[i], x = m.x, z = m.z; if ((m.type !== 'fall' && m.type !== 'vent') || x / u < x0 || x / u >= x0 + T || z / u < z0 || z / u >= z0 + T) continue; const d = this.depthAt(x, z);
      if (m.type === 'fall') { list.push('bones', x, SEA - d * u, z, i * 1.7, 1.35 * u, 1, i); for (let q = 0; q < 5; q++) { const a = hash3(i, q, 3) * TAU, r = (14 + 22 * hash3(i, q, 5)) * u, px = x + Math.cos(a) * r, pz = z + Math.sin(a) * r; list.push('rock', px, SEA - this.depthAt(px, pz) * u, pz, a, (1 + 2 * hash3(i, q, 7)) * u, 1, q); } }
      else for (let q = 0; q < 3; q++) { const a = q * 2.1 + i, r = q ? 34 * u : 0, px = x + Math.cos(a) * r, pz = z + Math.sin(a) * r; if (this.depthAt(px, pz) < 1450) continue; this.vents.push({ x: px, y: SEA - this.depthAt(px, pz) * u, z: pz, lv: 1, t: 0, key: t.key, r: 12 * u }); this.ventField(list, px, pz, 900 + i, q, 77, t.key); }
    }
  }
  ventField(list, x, z, a, b, ri, key) {
    for (let i = 0; i < 6; i++) { const an = hash3(a, b, ri * 37 + i) * TAU, r = 12 * Math.sqrt(hash3(a, b, ri * 41 + i)), px = x + Math.cos(an) * r * this.u, pz = z + Math.sin(an) * r * this.u, d = this.depthAt(px, pz), s = 0.6 + 1.1 * hash3(a, i, ri); list.push('chimney', px, SEA - d * this.u, pz, an * 3, s * this.u, 1, i); if (i < 4) this.vents.push({ x: px, y: SEA - d * this.u + 6.3 * s * this.u, z: pz, lv: 1, t: 0, r: 0.6 * s * this.u, key }); }
    for (let i = 0; i < (LO ? 7 : 14); i++) { const an = hash3(a, b, ri * 43 + i) * TAU, r = 3 + 14 * Math.sqrt(hash3(a, b, ri * 47 + i)), px = x + Math.cos(an) * r * this.u, pz = z + Math.sin(an) * r * this.u, d = this.depthAt(px, pz); list.push('tubeworm', px, SEA - d * this.u, pz, an * 5, (0.8 + 0.8 * hash3(i, a, b)) * this.u, 1, i); }
  }
  /** one head of a patch reef at real (xr, zr): the rock, the corals on it, smaller and closer together than those that stand alone, and rubble on the sand round it */
  reefHead(list, fs, xr, zr, d, a, b) {
    const u = this.u, R = Math.min(1.3 + 2.1 * hash3(a, b, 61) ** 1.5, (d - 1.2) / 1.1), th = hash3(a, b, 62) * TAU, sy = 0.75 + 0.6 * hash3(a, b, 63), y0 = SEA - d * u, c = Math.cos(th), s = Math.sin(th); if (R < 0.7) return;
    list.push('head', xr * u, y0, zr * u, th, R * u, sy, (hash3(a, b, 64) * 7) | 0); let tw = 0; for (const f of fs) tw += f[1];
    for (let i = 0, n = Math.round((LO ? 3 : 5) + (LO ? 2 : 4.5) * R * R * 0.6); i < n; i++) {   /* a spiral with some disorder: they crowd, but none stands in another */
      const r = 0.93 * Math.sqrt((i + 0.6) / n), an = i * 2.39996 + 0.5 * hash3(a + i, b, 65), x = Math.cos(an) * r, z = Math.sin(an) * r; let q = hash3(a + i, b, 66) * tw, F = fs[0]; for (const f of fs) { q -= f[1]; if (q <= 0) { F = f; break; } } if (F[4] && F[4].d0 && d < F[4].d0) F = fs[0];
      list.push(F[0], (xr + (x * c + z * s) * R) * u, y0 + (headY(x, z) * sy * R - 0.05) * u, (zr + (z * c - x * s) * R) * u, hash3(a, b + i, 67) * TAU, (F[2] + (F[3] - F[2]) * hash3(a + i, b, 68) ** 1.4) * u, 1, (hash3(a, b + i, 69) * 64) | 0); }
    for (let i = 0; i < (LO ? 2 : 6); i++) { const an = hash3(a + i, b, 71) * TAU, r = R * (0.95 + 0.55 * hash3(a, b + i, 72)), x = (xr + Math.cos(an) * r) * u, z = (zr + Math.sin(an) * r) * u; list.push('stone', x, this.world.heightAt(x, z) - 0.03 * u, z, an * 3, (0.12 + 0.4 * hash3(a + i, b, 73) ** 2) * u, 0.7, i); }
  }
  /* SPEED: from above the water only the tiles of bed that can be seen through the surface are drawn. At a glancing angle (under 5 degrees: from a street, from a beach far away) the sea is a mirror over
     metres of water and shows nothing of its bed; what lies outside the view is left out too, with a margin that covers a quick turn between two looks (ten a second). Under water nothing is left out */
  seen(cam, dt) {
    if (this.under) {   /* under water: what the view (with a margin for a quick turn) or the haze hides is left out piece by piece (hid), asked again when the lens has moved or turned a little */
      const e = cam.matrixWorld.elements, p = cam.position, q = this.uv || (this.uv = { x: 0, y: 0, z: 0, fx: 0, fy: 0, fz: 0, half: 0, vm: 0, k: 0 }), st = 2 * this.u + 0.5 * this.R, k = UW.uUw.value.w;
      if (this.sig === 0 && Math.hypot(p.x - q.x, p.y - q.y, p.z - q.z) < st && -(e[8] * q.fx + e[9] * q.fy + e[10] * q.fz) > 0.993 && Math.abs(k - q.k) <= 0.15 * q.k) return;
      q.x = p.x; q.y = p.y; q.z = p.z; q.fx = -e[8]; q.fy = -e[9]; q.fz = -e[10]; q.vm = 1.5 * st; q.k = k; q.half = Math.atan(Math.tan(cam.fov * Math.PI / 360) * Math.hypot(1, cam.aspect || 1.6)) + 0.42;
      this.sig = 0; for (const t of this.tiles.values()) t.off = false; this.rebuild(); return;
    }
    this.shoal = !!this.world.far && !this.world.def; this.seenT = (this.seenT || 0) - dt; if (this.seenT > 0 && this.sig) return; this.seenT = 0.1;
    const e = cam.matrixWorld.elements, cx = cam.position.x, cy = cam.position.y - SEA, cz = cam.position.z, fx = -e[8], fy = -e[9], fz = -e[10], tv = Math.tan(cam.fov * Math.PI / 360), half = Math.atan(tv * Math.hypot(1, cam.aspect || 1.6)) + 0.35, rT = 0.75 * (this.tT || this.tileM(this.lv));
    /* first island: how much of the bed comes through is worked out piece by piece (rebuild), again when the lens has moved by an eighth of its height, a little early: the limit is far below what the eye can see */
    const st = Math.max(3, 0.125 * cy); if (this.shoal) { this.vx = cx; this.vy = cy; this.vz = cz; this.vm = 1.3 * st; }
    let sig = this.shoal ? (Math.imul(Math.round(cx / st), 73856093) ^ Math.imul(Math.round(cz / st), 19349663) ^ Math.imul(Math.round(Math.log(Math.max(1, cy)) * 9), 83492791)) | 0 : 17; for (const t of this.tiles.values()) {
      const dx = t.x - cx, dz = t.z - cz, h = Math.hypot(dx, dz), near = Math.max(0, h - rT); let on = cy > near * 0.0875;
      if (on && near > 0) { const l = Math.hypot(h, cy) || 1, a = Math.acos(clamp((dx * fx - cy * fy + dz * fz) / l, -1, 1)); on = a < half + Math.asin(Math.min(1, rT / l)); }
      t.off = !on; if (on) sig = (Math.imul(sig, 31) + t.key) | 0;
    }
    sig = sig || 1; if (sig !== this.sig) { this.sig = sig; this.rebuild(); }
  }
  /** can a piece of the bed (radius r, y: the height that all but its tips stay under) be made out from above? What comes through the surface under a line of sight that rises by sin e: in the sea of js/shore.js
   *  exp(-d (1.05 + 9 (1 - sin e)^4) / 2), in the old one 0.03 + 0.71 exp(-0.62 d) (d in the sea's own unit); less what the surface mirrors. A piece that is faint and only a few pixels wide is not drawn.
   *  vm: how far the lens may move before this is asked again */
  through(x, y, z, r) {
    const d = SEA - y, W = this.world; if (d <= 0.2 || !W.shore) return true; /* the old sea (low levels) is clear enough to see them, and has few */ const h = Math.max(0.1, Math.hypot(x - this.vx, z - this.vz) - r - this.vm), cy = this.vy + this.vm, D = Math.hypot(h, cy), e = 1 - cy / D, e4 = e * e * e * e, F = 0.02 + 0.98 * e4 * e, w = W.shore ? W.shore.w : 0, U = W.waterMat.uniforms.uU.value || 1;
    const T = Math.max(w > 0 ? Math.exp(-0.5 * d * (1.05 + 9 * e4)) * (1 - F) : 0, w < 1 ? 0.71 * Math.exp(-0.62 * d / U) * (1 - 0.6 * F) * (U > 1.4 ? 0.25 : 1) /* from the height of a giant the patches have the colour of the water over them: measured, nothing is missed */ : 0); return T * Math.min(1, r / D / 0.01) > (this.faint ?? 0.03);
  }
  /** under water: is a piece (radius r) outside the view, or lost in the haze (the same law as uwFog in js/deepblue.js; a piece only a few pixels wide goes sooner)? */
  hid(x, y, z, r) {
    const q = this.uv, dx = x - q.x, dy = y - q.y, dz = z - q.z, l = Math.hypot(dx, dy, dz), D = l - r - q.vm; if (D <= 0) return false;
    if (Math.exp(-1.25 * Math.pow(D * q.k, 1.45)) * Math.min(1, r / D / 0.008) < (this.faintU ?? 0.04)) return true;
    return Math.acos(clamp((dx * q.fx + dy * q.fy + dz * q.fz) / l, -1, 1)) > q.half + Math.asin(Math.min(1, (r + q.vm) / l));
  }
  rebuild() {
    const tiles = [...this.tiles.values()].filter((t) => t.done).sort((a, b) => a.d - b.d), F = this.fam;
    for (const k in F) F[k].n = 0; const cut = !this.under && this.shoal && this.vx !== undefined, wet = this.under && !!this.uv;
    for (const t of tiles) {
      const L = t.list; if (!L || t.off) continue;
      for (let i = 0; i < L.length; i += 8) {
        const f = F[L[i]]; if (!f || f.n >= f.cap) continue; const s = L[i + 5]; if (cut || wet) { const r = s * (f.rad || (f.rad = (f.mesh.geometry.boundingSphere || (f.mesh.geometry.computeBoundingSphere(), f.mesh.geometry.boundingSphere)).radius)); if (cut ? !this.through(L[i + 1], L[i + 2] + 0.7 * (f.top > 0 ? f.top : 0) * s, L[i + 3], r) : this.hid(L[i + 1], L[i + 2] + 0.5 * (f.top > 0 ? f.top : 0) * s, L[i + 3], r)) continue; }
        _e.set(0, L[i + 4], 0, 'YXZ'); _q.setFromEuler(_e); _p.set(L[i + 1], L[i + 2], L[i + 3]); _s.set(s, s * L[i + 6], s); _m4.compose(_p, _q, _s);
        f.mesh.setMatrixAt(f.n, _m4); f.mesh.setColorAt(f.n, f.tint[L[i + 7] % f.tint.length]); f.n++;
      }
    }
    // the vents of the tiles that went away
    if (this.vents.length) { const keep = new Set(tiles.map((t) => t.key)); this.vents = this.vents.filter((v) => keep.has(v.key)); if (this.vents.length > 60) this.vents.length = 60; }
    for (const k in F) { const f = F[k], m = f.mesh; m.count = f.n; m.instanceMatrix.clearUpdateRanges(); m.instanceMatrix.addUpdateRange(0, f.n * 16); m.instanceMatrix.needsUpdate = true; m.instanceColor.clearUpdateRanges(); m.instanceColor.addUpdateRange(0, f.n * 3); m.instanceColor.needsUpdate = true; }
    this.showFams();
  }
  showFams() { for (const k in this.fam) { const f = this.fam[k]; f.mesh.visible = f.n > 0 && (this.under || SHALLOW.has(k)); f.mesh.count = LO && !this.under ? Math.min(f.n, Math.max(8, Math.ceil(f.n * 0.35))) : f.n; } }   /* on a phone, from above the water only the nearest third of the bed is drawn (the instances are in near-first order): the far ones are lost in the sea shader anyway */
  // ---------------------------------------------------------------- the floor patch
  updateFloor(cam) {
    const fl = this.floor, under = this.under; this.showFams();
    if (!under) { fl.visible = false; return; }
    const N = this.fN, E = Math.min(this.vis * 1.1, Math.max(60 * this.R, 400 * this.u)), cx = cam.position.x, cz = cam.position.z, A = this.floorAt;
    fl.visible = true;
    if (A && Math.hypot(cx - A.x, cz - A.z) < A.E * 0.18 && E < A.E * 1.25 && E > A.E * 0.8) return;
    const cs = (2 * E) / (N - 1), x0 = Math.round(cx / cs) * cs - E, z0 = Math.round(cz / cs) * cs - E, W = this.world, u = this.u, g = fl.geometry, P = g.attributes.position.array, Nn = g.attributes.normal.array, C = g.attributes.color.array, hs = this._hs || (this._hs = new Float32Array(N * N));
    for (let j = 0; j < N; j++) for (let i = 0; i < N; i++) hs[j * N + i] = W.heightAt(x0 + i * cs, z0 + j * cs);
    const off0 = 0.08 * cs + 0.05 * u, first = !W.def;
    for (let j = 0; j < N; j++) for (let i = 0; i < N; i++) {
      const k = j * N + i, h = hs[k], hx = hs[j * N + Math.min(N - 1, i + 1)] - hs[j * N + Math.max(0, i - 1)], hz = hs[Math.min(N - 1, j + 1) * N + i] - hs[Math.max(0, j - 1) * N + i], nx = -hx / (2 * cs), nz = -hz / (2 * cs), nl = Math.hypot(nx, 1, nz);
      const x = x0 + i * cs, z = z0 + j * cs; P[k * 3] = x; P[k * 3 + 1] = h - (first ? off0 * clamp(1 - (SEA - h - 1.2) / 0.8, 0.06, 1) /* where the ground of the first island is left out (js/beach.js) it lies at the true height, or everything on the bed would float */ : off0); P[k * 3 + 2] = z; Nn[k * 3] = nx / nl; Nn[k * 3 + 1] = 1 / nl; Nn[k * 3 + 2] = nz / nl;
      const d = (SEA - h) / u, st = 1 - 1 / nl, mo = hash3(Math.floor(x / u / 3), Math.floor(z / u / 3), 5) * 0.16 - 0.08;
      if (d < 0) _c.set(0xc8b890); else if (d < 60) _c.set(0xe2d4aa).lerp(_tmpC.set(0xb8aa88), d / 60); else if (d < 1000) _c.set(0xb8aa88).lerp(_tmpC.set(0x7a7064), (d - 60) / 940); else if (d < 5000) _c.set(0x7a7064).lerp(_tmpC.set(0x5a4e44), (d - 1000) / 4000); else _c.set(0x5a4e44).lerp(_tmpC.set(0x6a6460), Math.min(1, (d - 5000) / 4000));
      if (st > 0.25) _c.lerp(_tmpC.set(0x4a4642), Math.min(1, (st - 0.25) * 2.5));
      C[k * 3] = _c.r * (1 + mo); C[k * 3 + 1] = _c.g * (1 + mo); C[k * 3 + 2] = _c.b * (1 + mo);
    }
    for (const k of ['position', 'normal', 'color']) g.attributes[k].needsUpdate = true;
    this.floorAt = { x: cx, z: cz, E };
  }
  // ---------------------------------------------------------------- glow particles
  emit(x, y, z, vx, vy, vz, life, r, gc, b, size) {
    const g = this.pts.geometry, i = this.pI; this.pI = (i + 1) % PTS; const A = g.attributes;
    A.position.array[i * 3] = x; A.position.array[i * 3 + 1] = y; A.position.array[i * 3 + 2] = z; A.aV.array[i * 3] = vx; A.aV.array[i * 3 + 1] = vy; A.aV.array[i * 3 + 2] = vz;
    A.aT.array[i * 2] = U.uT.value; A.aT.array[i * 2 + 1] = life; A.aC.array[i * 3] = r; A.aC.array[i * 3 + 1] = gc; A.aC.array[i * 3 + 2] = b; A.aS.array[i] = size;
    if (i < this.pLo) this.pLo = i; if (i > this.pHi) this.pHi = i; this.stat.sparks++; this.pAny = U.uT.value + life;
  }
  flushPts() {
    if (this.pHi < 0) { if (this.pAny && U.uT.value > this.pAny) this.pAny = 0; return; }
    const A = this.pts.geometry.attributes, lo = this.pLo, n = this.pHi - lo + 1;
    const full = this.ptFull || !this.ptDrawn; for (const k in PT_S) { const a = A[k], s = PT_S[k]; if (full) a.clearUpdateRanges(); else a.addUpdateRange(lo * s, n * s); a.needsUpdate = true; } this.ptFull = full; this.ptDrawn = false;   /* two ticks before one frame: no ranges means one full upload (a range set by the first tick would be lost) */   /* ranges add up until the renderer uploads them (it clears them): several ticks can run between two frames */
    this.pLo = PTS; this.pHi = -1;
  }
  /** bioluminescent sparks round a disturbance: n points in a ball of radius r */
  burst(x, y, z, r, n) { for (let i = 0; i < n; i++) { const a = Math.random() * TAU, b = Math.random() * 2 - 1, q = Math.sqrt(1 - b * b), k = r * Math.cbrt(Math.random()); const c = Math.random(); this.emit(x + Math.cos(a) * q * k, y + b * k, z + Math.sin(a) * q * k, 0, r * 0.05, 0, 0.8 + Math.random() * 1.2, 0.08 + 0.15 * c, 0.5 + 0.3 * c, 0.65 + 0.2 * c, r * 0.035 + this.R * 0.006); } }
  /** the deep: a body pushing through the water lights up what drifts in it */
  disturb(dt, P) {
    const g = this.g, u = this.u; if (!this.under || !P.alive) return; const d = (SEA - P.y) / u; if (d < 180) return;
    const sp = Math.hypot(P.vx || 0, P.vz || 0), R = P.R; this.dT = (this.dT || 0) - dt * (0.4 + 3 * clamp(sp / (0.6 * R + 1e-6), 0, 2)); if (this.dT > 0) return; this.dT = LO ? 0.18 : 0.08;
    for (let i = 0; i < (LO ? 2 : 4); i++) { const a = Math.random() * TAU, b = Math.random() * 2 - 1, q = Math.sqrt(1 - b * b), k = R * (1.1 + 0.9 * Math.random()); this.emit(P.x + Math.cos(a) * q * k, P.y + R + b * k, P.z + Math.sin(a) * q * k, 0, 0, 0, 0.6 + Math.random(), 0.08, 0.55, 0.65, R * 0.018); }
    void g;
  }
  /** the deep's own light: below 150 m, faint blue sparks of drifting bioluminescent plankton round the camera (the deep scattering layer is densest at 300-700 m) */
  ambient(dt) {
    if (this.under && this.camD > 60) this.snow(dt);
    if (!this.under || this.camD < 150) return; const u = this.u, cam = this.g.camera, d = this.camD, rate = (LO ? 12 : 40) * (d < 1000 ? 1.4 : d < 4000 ? 0.8 : 0.4);
    this.aT = (this.aT || 0) + dt * rate; const rr = Math.min(this.vis * 0.6, 40 * this.R + 60 * u), sz = Math.max(0.6 * u, rr * 0.0045);
    const f = this._fw || (this._fw = new THREE.Vector3()); cam.getWorldDirection(f);
    while (this.aT >= 1) { this.aT -= 1; const a = Math.random() * TAU, sp = Math.random() * 0.8, k = rr * (0.12 + 0.88 * Math.pow(Math.random(), 0.7)), ca = Math.cos(a) * sp, sa = Math.sin(a) * sp;   /* mostly in front of the camera: a cone round the view direction */
      let dx = f.x + ca * f.z, dy = f.y + sa, dz = f.z - ca * f.x; const l = Math.hypot(dx, dy, dz) || 1; dx /= l; dy /= l; dz /= l; const x = cam.position.x + dx * k, z = cam.position.z + dz * k; let y = cam.position.y + dy * k;
      const fl = this.world.heightAt(x, z); if (y < fl + sz) y = fl + sz; if (y > SEA - 150 * u) continue; const c = Math.random(), hi = Math.random() < 0.1, kk = hi ? 0.9 : 0.4; this.emit(x, y, z, 0, sz * 0.05, 0, 2.5 + Math.random() * 3, (0.05 + 0.12 * c) * kk, (0.55 + 0.35 * c) * kk, (0.7 + 0.25 * c) * kk, sz * (hi ? 1.6 : 1)); }
  }
  /** marine snow settling on the sea bed ahead of the camera: pale flecks drifting down near the floor (the dive view's own snow is round the lens) */
  snow(dt) {
    const u = this.u, cam = this.g.camera, rate = LO ? 10 : 30; this.sT = (this.sT || 0) + dt * rate; const rr = Math.min(this.vis * 0.5, 30 * this.R + 60 * u), f = this._fw || (this._fw = new THREE.Vector3()); cam.getWorldDirection(f);
    const hz = Math.hypot(f.x, f.z) || 1, fx = f.x / hz, fz = f.z / hz;
    while (this.sT >= 1) { this.sT -= 1; const k = rr * (0.1 + 0.9 * Math.random()), sd = (Math.random() - 0.5) * 1.4 * k, x = cam.position.x + fx * k - fz * sd, z = cam.position.z + fz * k + fx * sd, fl = this.world.heightAt(x, z), sz = Math.max(0.5 * u, k * 0.008);
      if (fl > SEA - 30 * u) continue; const h = fl + sz * (1 + 25 * Math.random() * Math.random()); if (h > cam.position.y + rr * 0.3) continue; const c = 0.32 + 0.12 * Math.random(); this.emit(x, h, z, sz * 0.05 * (Math.random() - 0.5), -sz * 0.12, 0, 4 + 3 * Math.random(), c, c * 1.04, c * 1.06, sz); }
  }
  /** vent plumes: warm shimmering water rising off the chimneys; from far above, a column */
  tickVents(dt) {
    if (!this.vents.length || !this.under) return; const u = this.u, cam = this.g.camera;
    for (const v of this.vents) {
      v.t -= dt; if (v.t > 0) continue; const far = v.lv === 3, dd = Math.hypot(v.x - cam.position.x, v.y - cam.position.y, v.z - cam.position.z); if (dd > this.vis * 1.2 + v.r * 4) { v.t = 0.5; continue; }
      v.t = (far ? 0.12 : 0.09) * (LO ? 2 : 1);
      const r = v.r, rise = far ? r * 0.12 : 1.2 * u, life = far ? 9 : 7, n = far ? 2 : 1;
      for (let i = 0; i < n; i++) { const a = Math.random() * TAU, k = r * Math.random() * (far ? 1 : 0.4); this.emit(v.x + Math.cos(a) * k, v.y + (far ? r * 0.2 : 0), v.z + Math.sin(a) * k, (Math.random() - 0.5) * rise * 0.15, rise, (Math.random() - 0.5) * rise * 0.15, life, 0.22, 0.19, 0.16, far ? r * 0.18 : 0.9 * u + r * 0.3); }   /* warm shimmering water: faint, it only shows against the dark */
      if (far) { const a = Math.random() * TAU, k = r * 0.7 * Math.sqrt(Math.random()), q = Math.random(); this.emit(v.x + Math.cos(a) * k, v.y + r * 0.03, v.z + Math.sin(a) * k, 0, r * 0.02, 0, 1.6 + q, 0.9, 0.38 + 0.2 * q, 0.1, r * (0.05 + 0.05 * q)); }   /* seen from far, a field of hot mouths glows on the sea bed */
      else { const q = Math.random(); this.emit(v.x + (Math.random() - 0.5) * r * 0.5, v.y + r * 0.2 * q, v.z + (Math.random() - 0.5) * r * 0.5, 0, rise * 0.5, 0, 1.4 + q, 0.95, 0.42 + 0.2 * q, 0.12, 0.6 * u + r * (0.5 + 0.4 * q)); }   /* the hot mouth of the chimney glows */
    }
  }
  // ---------------------------------------------------------------- tests / diagnostics
  /** counts per zone (creatures + scenery instances), per family / species, and the depth range seen per family */
  stats() {
    const u = this.u, z = [0, 0, 0, 0, 0], zc = [0, 0, 0, 0, 0], zs = [0, 0, 0, 0, 0], fam = {}, sp = {}, famD = {}, spD = {};
    for (const s of this.schools) for (const e of s.m) { if (!e.alive) continue; const d = (SEA - e.y) / u, i = zoneOf(d); z[i]++; zc[i]++; sp[s.S.key] = (sp[s.S.key] || 0) + 1; const r = spD[s.S.key] || (spD[s.S.key] = [1e9, -1e9]); r[0] = Math.min(r[0], d); r[1] = Math.max(r[1], d); }
    for (const t of this.tiles.values()) { const L = t.list; if (!L) continue; for (let i = 0; i < L.length; i += 8) { const k = L[i], d = (SEA - L[i + 2]) / u, zi = zoneOf(Math.max(0, d)); fam[k] = (fam[k] || 0) + 1; z[zi]++; zs[zi]++; const r = famD[k] || (famD[k] = [1e9, -1e9]); r[0] = Math.min(r[0], d); r[1] = Math.max(r[1], d); } }
    let ft = 0; for (const k in this.fam) { const f = this.fam[k]; if (f.mesh.visible) ft += f.n * f.tris; }
    return { on: this.on, tier: this.tier, lv: this.lv, count: this.count, lifeTris: this.tris, famTris: ft, cap: this.cap, schools: this.schools.length, zones: z, zc, zs, fam, sp, famD, spD, vents: this.vents.length, tiles: this.tiles.size, Rs: this.Rs, vis: this.vis, hM: this.hM, camD: this.camD, under: this.under, ...this.stat, drawn: Object.keys(this.fam).filter((k) => this.fam[k].mesh.visible).length };
  }
}
const _tmpC = new THREE.Color();
