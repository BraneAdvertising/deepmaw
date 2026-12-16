// ---- MODELS ---- shared look of the instanced props (people, cars, street furniture): one shader hook on the entity material + the detail level.
// Every kind geometry (kinds.js Model) carries a per-vertex attribute aFx = (code, swing, pivotY, pivotZ):
//   code  = tint + 4 * surf
//           tint 0: the instance colour does not touch this vertex   1: multiplied by it (car paint, shirts)   2: multiplied by a trouser colour picked by it (navy .. charcoal .. khaki)
//           surf 0: matte   1: paint (glossy)   2: glass   3: chrome / bare metal   4: lamp (self-lit, stronger at night)
//   swing = limb swing amplitude in radians (sign = which leg / arm leads); the limb turns about the model's x axis through (pivotY, pivotZ).
//           The phase comes from the instance position, so a figure swings its limbs as fast as it actually covers ground and holds a pose when it stands.
// Materials without the hook simply multiply everything by the instance colour, as before.
import { isTouchDevice, defaultQuality } from './device.js';

/** low detail (phone / low quality tier): kinds are built with the cheaper geometry variants. Decided once at start-up, like main.js decides the quality tier. */
export const LO = (() => {
  try {
    const p = new URLSearchParams(location.search); let q = 'medium', qSet = false;
    try { const s = JSON.parse(localStorage.getItem('dm_settings')); if (s && s.q) { q = s.q; qSet = !!s.qSet; } } catch (e) { /* storage blocked */ }
    const touch = p.get('touch') === '1' ? true : p.get('touch') === '0' ? false : isTouchDevice();
    if (touch && !qSet) q = defaultQuality();
    if (p.get('q')) q = p.get('q');
    return q === 'mobile' || q === 'low';
  } catch (e) { return false; }
})();

/** per-vertex code for Model.fx: tint 0 none / 1 instance colour / 2 second colour; surf 0 matte / 1 paint / 2 glass / 3 chrome / 4 lamp; sw, py, pz = limb swing */
export const fxc = (tint = 1, surf = 0, sw = 0, py = 0, pz = 0) => [tint + 4 * surf, sw, py, pz];

/** shared uniforms: night 0 (day) .. 1 (night); set by trafficViz.js every frame from the mood */
export const PROP_FX = { night: { value: 0 }, room: { value: 0 } /* ---- NIGHT ---- how strongly room-lit instances (furniture: Entities.add o.lit) emit their own colour; 0 by day and at sunset */ };

const VERT_HEAD = `
attribute vec4 aFx; varying float vDmSurf; varying vec3 vDmOP; varying float vDmRoom;
`;
const COLOR_VERT = `
#if defined( USE_COLOR ) || defined( USE_INSTANCING_COLOR )
  vColor = vec3( 1.0 );
#endif
#ifdef USE_COLOR
  vColor *= color;
#endif
float dmSurf = floor( aFx.x * 0.25 + 0.01 ), dmTint = aFx.x - 4.0 * dmSurf, dmAng = 0.0;
vDmSurf = dmSurf; vDmRoom = 0.0;
#ifdef USE_INSTANCING_COLOR
  { vec3 ic = instanceColor.xyz; /* red >= 2: a room-lit instance (2 + r warm lamp light, 4 + r cool tube light) */ float dmRm = floor( ic.r * 0.5 + 0.001 ); ic.r -= 2.0 * dmRm; vDmRoom = dmRm; if ( dmTint > 1.5 ) { float t = fract( dot( ic, vec3( 3.71, 5.33, 7.17 ) ) ); ic = t < 0.5 ? mix( vec3( 0.03, 0.05, 0.13 ), vec3( 0.045, 0.045, 0.055 ), t * 2.0 ) : mix( vec3( 0.045, 0.045, 0.055 ), vec3( 0.36, 0.29, 0.18 ), t * 2.0 - 1.0 ); } vColor.xyz *= mix( vec3( 1.0 ), ic, min( dmTint, 1.0 ) ); }
#endif
#ifdef USE_INSTANCING
  if ( aFx.y != 0.0 ) { float sc = max( length( instanceMatrix[0].xyz ), 0.02 ); dmAng = aFx.y * sin( ( instanceMatrix[3].x + instanceMatrix[3].z * 0.83 ) * 4.3 / sc ); }
#endif
`;
const NORMAL_VERT = `
vec3 objectNormal = vec3( normal );
if ( dmAng != 0.0 ) { float c = cos( dmAng ), s = sin( dmAng ); objectNormal.yz = vec2( objectNormal.y * c - objectNormal.z * s, objectNormal.y * s + objectNormal.z * c ); }
#ifdef USE_TANGENT
  vec3 objectTangent = vec3( tangent.xyz );
#endif
`;
const BEGIN_VERT = `
vec3 transformed = vec3( position );
if ( dmAng != 0.0 ) { float c = cos( dmAng ), s = sin( dmAng ); vec2 q = transformed.yz - aFx.zw; transformed.yz = aFx.zw + vec2( q.x * c - q.y * s, q.x * s + q.y * c ); }
#ifdef USE_ALPHAHASH
  vPosition = vec3( position );
#endif
vDmOP = position;
`;
/* ---- GFX ---- matte surfaces (leaves, bark, cloth, stone, concrete, crates) get a grain: three sizes of 3-D noise in the model's own space (it stays put on
   things that move), each fading out before it gets finer than a pixel. It mottles the colour and gives the light something to catch. Not on phones / low. */
const GRAIN = LO ? '' : `
float dmH3( vec3 p ) { p = fract( p * 0.3183099 + 0.1 ); p *= 17.0; return fract( p.x * p.y * p.z * ( p.x + p.y + p.z ) ); }
float dmN3( vec3 x ) { vec3 i = floor( x ), f = fract( x ); f = f * f * ( 3.0 - 2.0 * f );
  return mix( mix( mix( dmH3( i ), dmH3( i + vec3( 1, 0, 0 ) ), f.x ), mix( dmH3( i + vec3( 0, 1, 0 ) ), dmH3( i + vec3( 1, 1, 0 ) ), f.x ), f.y ),
              mix( mix( dmH3( i + vec3( 0, 0, 1 ) ), dmH3( i + vec3( 1, 0, 1 ) ), f.x ), mix( dmH3( i + vec3( 0, 1, 1 ) ), dmH3( i + vec3( 1, 1, 1 ) ), f.x ), f.y ), f.z ); }
float dmGrain( vec3 p ) { float fw = length( fwidth( p ) ), s = 0.0;
  float w1 = 1.0 - smoothstep( 0.25, 0.7, fw * 1.6 ), w2 = 1.0 - smoothstep( 0.25, 0.7, fw * 6.1 ), w3 = 1.0 - smoothstep( 0.25, 0.7, fw * 23.0 );
  if ( w1 > 0.0 ) s += ( dmN3( p * 1.6 ) - 0.5 ) * 0.5 * w1; if ( w2 > 0.0 ) s += ( dmN3( p * 6.1 + 7.3 ) - 0.5 ) * 0.32 * w2; if ( w3 > 0.0 ) s += ( dmN3( p * 23.0 + 3.1 ) - 0.5 ) * 0.2 * w3; return s; }
vec3 dmGrainN( vec3 sp, vec3 N, vec3 op, float h, float fd ) {
  vec3 sx = dFdx( sp ), sy = dFdy( sp ), ox = dFdx( op ), oy = dFdy( op );
  float sc = sqrt( ( dot( sx, sx ) + dot( sy, sy ) ) / max( dot( ox, ox ) + dot( oy, oy ), 1e-12 ) ), dhx = dFdx( h ) * sc, dhy = dFdy( h ) * sc;
  vec3 R1 = cross( sy, N ), R2 = cross( N, sx ); float fDet = dot( sx, R1 ) * fd; vec3 n = abs( fDet ) * N - sign( fDet ) * ( dhx * R1 + dhy * R2 ); float l = length( n ); return l > 1e-12 ? n / l : N; }
`;
const FRAG_HEAD = `
varying float vDmSurf; varying vec3 vDmOP; uniform float dmNight; varying float vDmRoom; uniform float dmRoom;
` + GRAIN;
const GRAIN_COL = LO ? '#include <color_fragment>' : `#include <color_fragment>
float dmG = vDmSurf < 0.5 ? dmGrain( vDmOP ) : 0.0; diffuseColor.rgb *= 1.0 + 0.62 * dmG;`;
const GRAIN_NRM = LO ? '#include <normal_fragment_maps>' : `#include <normal_fragment_maps>
if ( vDmSurf < 0.5 ) normal = dmGrainN( - vViewPosition, normal, vDmOP, dmG * 0.05, faceDirection );`;
const ROUGH_FRAG = `
float roughnessFactor = roughness;
if ( vDmSurf > 0.5 ) roughnessFactor = vDmSurf < 1.5 ? 0.34 : vDmSurf < 2.5 ? 0.07 : vDmSurf < 3.5 ? 0.28 : 0.6;
`;
const METAL_FRAG = `
float metalnessFactor = metalness;
if ( vDmSurf > 0.5 ) metalnessFactor = vDmSurf < 1.5 ? 0.28 : vDmSurf < 2.5 ? 0.6 : vDmSurf < 3.5 ? 0.95 : 0.0;
`;
const EMIS_FRAG = `
#include <emissivemap_fragment>
if ( vDmSurf > 3.5 ) totalEmissiveRadiance += diffuseColor.rgb * ( 0.22 + 1.9 * dmNight );
if ( vDmRoom > 0.5 ) totalEmissiveRadiance += diffuseColor.rgb * ( vDmRoom > 1.5 ? vec3( 1.34, 1.49, 1.6 ) : vec3( 1.0, 0.86, 0.68 ) ) * dmRoom;
`;

/** install the hook on a MeshStandardMaterial that draws kind geometries with vertex + instance colours (idempotent) */
export function propFx(mat) {
  if (!mat || !mat.isMeshStandardMaterial || mat.userData.dmPropFx) return mat; mat.userData.dmPropFx = true;
  const prev = mat.onBeforeCompile;
  mat.onBeforeCompile = (sh, r) => {
    if (prev) prev.call(mat, sh, r);
    sh.uniforms.dmNight = PROP_FX.night; sh.uniforms.dmRoom = PROP_FX.room;
    sh.vertexShader = sh.vertexShader.replace('#include <common>', '#include <common>' + VERT_HEAD).replace('#include <color_vertex>', COLOR_VERT)
      .replace('#include <beginnormal_vertex>', NORMAL_VERT).replace('#include <begin_vertex>', BEGIN_VERT);
    sh.fragmentShader = sh.fragmentShader.replace('#include <common>', '#include <common>' + FRAG_HEAD).replace('#include <color_fragment>', GRAIN_COL).replace('#include <normal_fragment_maps>', GRAIN_NRM).replace('#include <roughnessmap_fragment>', ROUGH_FRAG)
      .replace('#include <metalnessmap_fragment>', METAL_FRAG).replace('#include <emissivemap_fragment>', EMIS_FRAG);
  };
  const pk = mat.customProgramCacheKey ? mat.customProgramCacheKey.bind(mat) : null;
  mat.customProgramCacheKey = () => (pk ? pk() : '') + '|dm-prop-fx-4';
  mat.needsUpdate = true; return mat;
}

/* ---- GFX ---- grit: a grain locked to the ground but sized by the screen (each grain 3 to 6 pixels wide at any distance, two sizes cross-faded), so sand,
   soil, grass and asphalt stay crisp whether the monster is 20 cm or 200 m tall. Colour and a little relief. Not on the low tiers. */
const GRIT_HEAD = `
varying vec3 vDmGW;
float dmGH( vec2 p ) { return fract( sin( dot( p, vec2( 127.1, 311.7 ) ) ) * 43758.5453 ); }
float dmGV( vec2 p ) { vec2 i = floor( p ), f = fract( p ); f = f * f * ( 3.0 - 2.0 * f ); return mix( mix( dmGH( i ), dmGH( i + vec2( 1.0, 0.0 ) ), f.x ), mix( dmGH( i + vec2( 0.0, 1.0 ) ), dmGH( i + vec2( 1.0, 1.0 ) ), f.x ), f.y ); }
float dmGrit( vec2 p, out float cell ) { float fw = clamp( length( fwidth( p ) ), 1e-5, 1e3 ); float l = log2( 1.0 / ( fw * 3.0 ) ), l0 = floor( l ), t = l - l0, f0 = exp2( l0 ); cell = fw * 3.0;
  return mix( dmGV( p * f0 ) + 0.5 * dmGV( p * f0 * 0.25 + 3.7 ), dmGV( p * f0 * 2.0 ) + 0.5 * dmGV( p * f0 * 0.5 + 3.7 ), t ) / 1.5 - 0.5; }
vec3 dmGritN( vec3 sp, vec3 N, float h, float fd ) { vec3 sx = dFdx( sp ), sy = dFdy( sp ), R1 = cross( sy, N ), R2 = cross( N, sx ); float det = dot( sx, R1 ) * fd;
  vec3 g = sign( det ) * ( dFdx( h ) * R1 + dFdy( h ) * R2 ), n = abs( det ) * N - g; float l = length( n ); return l > 1e-12 ? n / l : N; }
`;
export function addGrit(mat, { amp = 0.2, relief = 0.5, key = 'g' } = {}) {
  if (LO || !mat || mat.userData.dmGrit) return mat; mat.userData.dmGrit = true;
  const prev = mat.onBeforeCompile;
  mat.onBeforeCompile = (sh, r) => {
    if (prev) prev.call(mat, sh, r);
    sh.vertexShader = sh.vertexShader.replace('#include <common>', '#include <common>\nvarying vec3 vDmGW;').replace('#include <project_vertex>', '#include <project_vertex>\n vDmGW = ( modelMatrix * vec4( transformed, 1.0 ) ).xyz;');
    sh.fragmentShader = sh.fragmentShader.replace('#include <common>', '#include <common>' + GRIT_HEAD)
      .replace('#include <color_fragment>', '#include <color_fragment>\n float dmGc; float dmGr = dmGrit( vDmGW.xz, dmGc ); diffuseColor.rgb *= 1.0 + ' + amp.toFixed(3) + ' * 2.0 * dmGr;')
      .replace('#include <normal_fragment_maps>', '#include <normal_fragment_maps>\n normal = dmGritN( - vViewPosition, normal, dmGr * dmGc * ' + relief.toFixed(3) + ', faceDirection );');
  };
  const pk = mat.customProgramCacheKey ? mat.customProgramCacheKey.bind(mat) : null;
  mat.customProgramCacheKey = () => (pk ? pk() : '') + '|dm-grit-1-' + key + '-' + amp + '-' + relief;
  mat.needsUpdate = true; return mat;
}
