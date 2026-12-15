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
export const PROP_FX = { night: { value: 0 } };

const VERT_HEAD = `
attribute vec4 aFx; varying float vDmSurf;
`;
const COLOR_VERT = `
#if defined( USE_COLOR ) || defined( USE_INSTANCING_COLOR )
  vColor = vec3( 1.0 );
#endif
#ifdef USE_COLOR
  vColor *= color;
#endif
float dmSurf = floor( aFx.x * 0.25 + 0.01 ), dmTint = aFx.x - 4.0 * dmSurf, dmAng = 0.0;
vDmSurf = dmSurf;
#ifdef USE_INSTANCING_COLOR
  { vec3 ic = instanceColor.xyz; if ( dmTint > 1.5 ) { float t = fract( dot( ic, vec3( 3.71, 5.33, 7.17 ) ) ); ic = t < 0.5 ? mix( vec3( 0.03, 0.05, 0.13 ), vec3( 0.045, 0.045, 0.055 ), t * 2.0 ) : mix( vec3( 0.045, 0.045, 0.055 ), vec3( 0.36, 0.29, 0.18 ), t * 2.0 - 1.0 ); } vColor.xyz *= mix( vec3( 1.0 ), ic, min( dmTint, 1.0 ) ); }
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
`;
const FRAG_HEAD = `
varying float vDmSurf; uniform float dmNight;
`;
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
`;

/** install the hook on a MeshStandardMaterial that draws kind geometries with vertex + instance colours (idempotent) */
export function propFx(mat) {
  if (!mat || !mat.isMeshStandardMaterial || mat.userData.dmPropFx) return mat; mat.userData.dmPropFx = true;
  const prev = mat.onBeforeCompile;
  mat.onBeforeCompile = (sh, r) => {
    if (prev) prev.call(mat, sh, r);
    sh.uniforms.dmNight = PROP_FX.night;
    sh.vertexShader = sh.vertexShader.replace('#include <common>', '#include <common>' + VERT_HEAD).replace('#include <color_vertex>', COLOR_VERT)
      .replace('#include <beginnormal_vertex>', NORMAL_VERT).replace('#include <begin_vertex>', BEGIN_VERT);
    sh.fragmentShader = sh.fragmentShader.replace('#include <common>', '#include <common>' + FRAG_HEAD).replace('#include <roughnessmap_fragment>', ROUGH_FRAG)
      .replace('#include <metalnessmap_fragment>', METAL_FRAG).replace('#include <emissivemap_fragment>', EMIS_FRAG);
  };
  const pk = mat.customProgramCacheKey ? mat.customProgramCacheKey.bind(mat) : null;
  mat.customProgramCacheKey = () => (pk ? pk() : '') + '|dm-prop-fx-2';
  mat.needsUpdate = true; return mat;
}
