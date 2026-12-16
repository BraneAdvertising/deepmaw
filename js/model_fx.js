// ---- MODELS ---- shared look of the instanced props (people, cars, street furniture): one shader hook on the entity material + the detail level.
// Every kind geometry (kinds.js Model) carries a per-vertex attribute aFx = (code, swing, pivotY, pivotZ):
//   code  = tint + 4 * surf
//           tint 0: the instance colour does not touch this vertex   1: multiplied by it (car paint, shirts)   2: multiplied by a trouser colour picked by it (navy .. charcoal .. khaki)
//           surf 0: matte   1: paint (glossy)   2: glass   3: chrome / bare metal   4: lamp (self-lit, stronger at night)
//           surf 5: foliage (leaf clumps)   6: bark   7: frond (a leaf blade). These three never swing, so their last two numbers carry the pattern instead of a pivot:
//                   foliage (vertical squeeze of the clumps, clump frequency)   bark (0 furrows .. 1 rings, -)   frond (across the blade 0 rib .. 1 edge, along it 0 .. 1).
//                   Use leafFx / barkFx / frondFx: on phones and the low tier they return plain matte, so those tiers never see the codes.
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

/** ---- GFX ---- plant surfaces (tinted by the instance colour like every plant). sq: the pattern's frequency up the tree relative to across it (1.2 = slightly flat leaf layers, 0.25 = long hanging needles), f: frequency (1 = clumps about 0.9 m, leaves about 0.2 m), spray: a loose blade of leaves standing out of a crown (holes between its leaves) */
export const leafFx = (sq = 1, f = 1, spray = false) => (LO ? fxc(1, 0) : [1 + 4 * 5, 0, spray ? -sq : sq, f]);
/** ring 0: furrowed bark, 1: ringed trunk (palm) */
export const barkFx = (ring = 0) => (LO ? fxc(1, 0) : [1 + 4 * 6, 0, ring, 0]);
/** a point of a leaf blade: u 0 on the rib .. 1 on the edge, v 0 at the stem .. 1 at the tip */
export const frondFx = (u = 0, v = 0) => (LO ? fxc(1, 0) : [1 + 4 * 7, 0, u, v]);

/** shared uniforms: night 0 (day) .. 1 (night); set by trafficViz.js every frame from the mood */
export const PROP_FX = { night: { value: 0 }, room: { value: 0 } /* ---- NIGHT ---- how strongly room-lit instances (furniture: Entities.add o.lit) emit their own colour; 0 by day and at sunset */ };

const VERT_HEAD = `
attribute vec4 aFx; varying float vDmSurf; varying vec3 vDmOP; varying float vDmRoom;
` + (LO ? '' : `varying vec2 vDmLf;
`);
const COLOR_VERT = `
#if defined( USE_COLOR ) || defined( USE_INSTANCING_COLOR )
  vColor = vec3( 1.0 );
#endif
#ifdef USE_COLOR
  vColor *= color;
#endif
float dmSurf = floor( aFx.x * 0.25 + 0.01 ), dmTint = aFx.x - 4.0 * dmSurf, dmAng = 0.0;
vDmSurf = dmSurf; vDmRoom = 0.0;
` + (LO ? '' : `vDmLf = aFx.zw;
`) + `#ifdef USE_INSTANCING_COLOR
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
/* ---- GFX ---- plants (surf 5 .. 7, tagged where the trees are built: never guessed from the colour). Leaves: two sizes of scattered cells in the tree's
   own space (it stays put on a tree that is knocked over): big ones are the clumps of a crown, with dark between them, small ones are single leaves, each with its own shade,
   lit from above and gone here and there. Each size fades to its mean before it gets finer than a pixel. Bark: plates between furrows running up the trunk, or the rings of a palm. */
varying vec2 vDmLf;
vec3 dmH33( vec3 p ) { p = fract( p * vec3( 0.1031, 0.1030, 0.0973 ) ); p += dot( p, p.yxz + 33.33 ); return fract( ( p.xxy + p.yxx ) * p.zyx ); }
/* cells: the nearest two of the 8 scattered points around p. x: distance to the nearest, y: to the second, z: a random number of the nearest one's cell, w: how far p is above that point */
vec4 dmCell( vec3 p ) { vec3 i = floor( p - 0.5 ), f = p - i; float d1 = 8.0, d2 = 8.0, id = 0.0, up = 0.0;
  for ( int k = 0; k < 8; k ++ ) { vec3 o = vec3( float( k & 1 ), float( ( k >> 1 ) & 1 ), float( k >> 2 ) ), h = dmH33( i + o ), r = o + 0.15 + 0.7 * h - f; float d = dot( r, r );
    if ( d < d1 ) { d2 = d1; d1 = d; id = h.x + h.y; up = - r.y; } else if ( d < d2 ) d2 = d; }
  return vec4( sqrt( d1 ), sqrt( d2 ), fract( id * 7.31 ), up ); }
/* leaves. x: light 0 (deep between clumps) .. 1 (a leaf on a clump's crown), y: a random number per leaf, z: relief height 0 .. 1, w: how solid 0 (a hole) .. 1 */
vec4 dmLeafH( vec3 p, float fw, vec2 k ) { vec3 q = p * vec3( 1.0, k.x, 1.0 ) * k.y; float f = fw * k.y * max( 1.0, k.x );
  q += 0.3 * sin( q.yzx * 2.9 + vec3( 0.0, 2.1, 4.2 ) );
  float w1 = 1.0 - smoothstep( 0.2, 0.55, f * 1.1 ), w2 = 1.0 - smoothstep( 0.2, 0.55, f * 5.0 ), dome = 0.5, gap = 0.8, disc = 0.72, lr = 0.5;
  if ( w1 > 0.0 ) { vec4 c = dmCell( q * 1.1 ); dome = mix( dome, 1.0 - c.x * 1.15, w1 ); gap = mix( gap, smoothstep( 0.0, 0.45, c.y - c.x ), w1 ); }
  if ( w2 > 0.0 ) { vec4 c = dmCell( q * vec3( 5.6, 3.6, 5.6 ) + 3.7 ); disc = mix( disc, ( 1.0 - smoothstep( 0.44, 0.57, c.x ) ) * step( 0.1, c.z ) * ( 0.72 + 0.56 * smoothstep( - 0.3, 0.3, c.w ) ), w2 ); lr = mix( lr, c.z, w2 ); }
  return vec4( gap * ( 0.4 + 0.6 * disc ) * ( 0.7 + 0.3 * dome ), lr, dome * gap, gap * ( 0.45 + 0.55 * min( disc, 1.0 ) ) ); }
float dmBil( float n, float e ) { return smoothstep( 0.0, e, abs( n - 0.5 ) * 2.0 ); }
float dmBarkH( vec3 p, float fw, float ring ) { vec3 q = p * vec3( 13.0, 1.5, 13.0 ); float f = fw * 13.0, w1 = 1.0 - smoothstep( 0.22, 0.6, f ), w2 = 1.0 - smoothstep( 0.22, 0.6, f * 2.6 );
  float n = w1 > 0.0 ? dmN3( q ) : 0.5, a = dmBil( n, 0.3 ); if ( ring > 0.5 ) a = dmBil( fract( p.y * 4.3 + n * 0.5 ), 0.4 );
  return 0.7 * mix( 0.7, a, w1 ) + 0.3 * ( w2 > 0.0 ? mix( 0.5, dmN3( q * vec3( 2.6, 5.0, 2.6 ) + 2.3 ), w2 ) : 0.5 ); }
`;
const FRAG_HEAD = `
varying float vDmSurf; varying vec3 vDmOP; uniform float dmNight; varying float vDmRoom; uniform float dmRoom;
` + GRAIN;
/* dmHt: relief height (model metres) of the grain or the plant pattern; dmPl: 1 on leaves and fronds (they pass light), dmOpen: 0 in the dark between leaf clumps .. 1 on a clump */
const GRAIN_COL = LO ? '#include <color_fragment>' : `#include <color_fragment>
float dmG = 0.0, dmHt = 0.0, dmPl = 0.0, dmOpen = 1.0, dmFw = length( fwidth( vDmOP ) );
if ( vDmSurf < 0.5 ) { dmG = dmGrain( vDmOP ); diffuseColor.rgb *= 1.0 + 0.62 * dmG; dmHt = dmG * 0.05; }
else if ( vDmSurf > 6.5 ) {   /* frond: leaflets cut into the blade's edge, a pale rib, darker between leaflets */
  float u = vDmLf.x, st = vDmLf.y * 17.0 - u * 1.7, lod = 1.0 - smoothstep( 0.35, 0.9, fwidth( st ) ), t = abs( fract( st ) - 0.5 ) * 2.0;
  if ( u > mix( 0.78, 1.0 - 0.66 * t * t, lod ) ) discard;
  diffuseColor.rgb *= mix( 1.0, mix( 1.14, 0.5, smoothstep( 0.5, 1.0, t ) ), lod * smoothstep( 0.06, 0.3, u ) ) * ( 1.0 + vec3( 0.5, 0.42, 0.1 ) * ( 1.0 - smoothstep( 0.02, 0.1, u ) ) );
  dmHt = lod * ( 1.0 - t ) * 0.012; dmPl = 1.0; dmOpen = 0.85; }
else if ( vDmSurf > 5.5 ) { float h = dmBarkH( vDmOP, dmFw, vDmLf.x ); diffuseColor.rgb *= mix( 0.4, 1.22, h ); dmHt = h * 0.02; }
else if ( vDmSurf > 4.5 ) {   /* foliage: dark gaps, sunlit crowns, leaves of their own shade, and an outline that the gaps eat into */
  vec4 lf = dmLeafH( vDmOP, dmFw, vec2( abs( vDmLf.x ), vDmLf.y ) ); vec3 vd = normalize( vViewPosition ); float nv = abs( dot( normalize( vNormal ), vd ) ), nf = abs( dot( normalize( cross( dFdx( vViewPosition ), dFdy( vViewPosition ) ) ), vd ) );   /* nf: the facet itself seen edge-on is cut away whole, or it would show as a sliver */
  if ( lf.w < ( vDmLf.x < 0.0 ? 0.46 : 0.56 * ( 1.0 - smoothstep( 0.06, 0.34, nv ) ) + ( 1.0 - smoothstep( 0.02, 0.09, nv ) ) ) + ( 1.0 - smoothstep( 0.05, 0.17, nf ) ) ) discard;   /* a spray (negative squeeze) is holed all over, a crown only along its outline */
  dmOpen = smoothstep( 0.1, 0.85, lf.x ); diffuseColor.rgb *= mix( vec3( 0.46, 0.54, 0.6 ), vec3( 1.28, 1.24, 0.94 ), dmOpen ) * mix( vec3( 0.74, 0.86, 1.0 ), vec3( 1.26, 1.16, 0.78 ), lf.y );
  dmHt = lf.z * 0.2 / max( vDmLf.y, 0.2 ); dmPl = 1.0; }`;
const GRAIN_NRM = LO ? '#include <normal_fragment_maps>' : `#include <normal_fragment_maps>
if ( vDmSurf < 0.5 || vDmSurf > 4.5 ) normal = dmGrainN( - vViewPosition, normal, vDmOP, dmHt, faceDirection );`;
const ROUGH_FRAG = LO ? `
float roughnessFactor = roughness;
if ( vDmSurf > 0.5 ) roughnessFactor = vDmSurf < 1.5 ? 0.34 : vDmSurf < 2.5 ? 0.07 : vDmSurf < 3.5 ? 0.28 : 0.6;
` : `
float roughnessFactor = roughness;
if ( vDmSurf > 4.5 ) roughnessFactor = dmPl > 0.5 ? 0.96 - 0.2 * dmOpen : 0.94;
else if ( vDmSurf > 0.5 ) roughnessFactor = vDmSurf < 1.5 ? 0.34 : vDmSurf < 2.5 ? 0.07 : vDmSurf < 3.5 ? 0.28 : 0.6;
`;
const METAL_FRAG = LO ? `
float metalnessFactor = metalness;
if ( vDmSurf > 0.5 ) metalnessFactor = vDmSurf < 1.5 ? 0.28 : vDmSurf < 2.5 ? 0.6 : vDmSurf < 3.5 ? 0.95 : 0.0;
` : `
float metalnessFactor = metalness;
if ( vDmSurf > 4.5 ) metalnessFactor = 0.0;
else if ( vDmSurf > 0.5 ) metalnessFactor = vDmSurf < 1.5 ? 0.28 : vDmSurf < 2.5 ? 0.6 : vDmSurf < 3.5 ? 0.95 : 0.0;
`;
/* ---- NIGHT ---- furniture in a lit room gives back a share of its own colour (warm lamp or cool tube light), on every tier */
const ROOM_FRAG = `if ( vDmRoom > 0.5 ) totalEmissiveRadiance += diffuseColor.rgb * ( vDmRoom > 1.5 ? vec3( 1.34, 1.49, 1.6 ) : vec3( 1.0, 0.86, 0.68 ) ) * dmRoom;
`;
const EMIS_FRAG = (LO ? `
#include <emissivemap_fragment>
if ( vDmSurf > 3.5 ) totalEmissiveRadiance += diffuseColor.rgb * ( 0.22 + 1.9 * dmNight );
` : `
#include <emissivemap_fragment>
if ( vDmSurf > 3.5 && vDmSurf < 4.5 ) totalEmissiveRadiance += diffuseColor.rgb * ( 0.22 + 1.9 * dmNight );
`) + ROOM_FRAG;
/* leaves pass light: the sun wraps a little way round a clump, and a canopy seen against the sun glows yellow-green. The sun is the scene's one directional light;
   half of the term follows its shadow (directLight still holds it after the light loop), so a tree in a tower's shade only glows faintly. */
const LEAF_LIGHT = `#include <lights_fragment_end>
#if NUM_DIR_LIGHTS > 0
if ( dmPl > 0.5 ) { vec3 dmL = directionalLights[ 0 ].direction; float dmNL = dot( normal, dmL ), dmVL = saturate( dot( geometryViewDir, - dmL ) );
  float dmWrap = saturate( ( dmNL + 0.5 ) / 1.5 ) - saturate( dmNL ), dmThru = dmVL * dmVL * ( 0.25 + 0.75 * saturate( - dmNL ) );
  reflectedLight.directDiffuse += mix( directionalLights[ 0 ].color, directLight.color, 0.4 ) * diffuseColor.rgb * RECIPROCAL_PI * ( 0.4 * dmWrap + 0.9 * dmThru * vec3( 1.3, 1.25, 0.4 ) ) * ( 0.3 + 0.7 * dmOpen ); reflectedLight.directSpecular *= 0.3; reflectedLight.indirectSpecular *= 0.4; }   /* leaves are not mirrors: no white sheen where a crown turns away */
#endif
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
    if (!LO) sh.fragmentShader = sh.fragmentShader.replace('#include <lights_fragment_end>', LEAF_LIGHT);
  };
  const pk = mat.customProgramCacheKey ? mat.customProgramCacheKey.bind(mat) : null;
  mat.customProgramCacheKey = () => (pk ? pk() : '') + '|dm-prop-fx-5';
  mat.needsUpdate = true; return mat;
}

/* ---- GFX ---- facades by day (the city's atlas material; not on phones / low). Three things, all from what the atlas already says and where the wall stands in the world:
   * glass (the atlas tags it in its roughness / metalness texture: smooth and metallic) mirrors the sky: more at a glancing angle, hardly at all when the mirrored ray
     points down into the street, and a slow wobble of the pane normals makes neighbouring panes catch different sky
   * the glass sits 11 cm behind the wall: where the line of sight through an opening ends on the wall beside it, the reveal (jamb, head or sill) is drawn there with its
     own normal, so the sun lights one side of every window and the reveals shift as the camera moves
   * walls weather: rain streaks down the vertical faces and slow blotches, in world space so no two bays match. Not indoors: the atlas marks its indoor tiles in the
     otherwise unused red channel of that texture (textures.js) */
const FAC_HEAD = `
varying vec3 vDmCW;
float dmCH( vec3 p ) { p = fract( p * 0.3183099 + 0.1 ); p *= 17.0; return fract( p.x * p.y * p.z * ( p.x + p.y + p.z ) ); }
float dmCN( vec3 x ) { vec3 i = floor( x ), f = fract( x ); f = f * f * ( 3.0 - 2.0 * f );
  return mix( mix( mix( dmCH( i ), dmCH( i + vec3( 1, 0, 0 ) ), f.x ), mix( dmCH( i + vec3( 0, 1, 0 ) ), dmCH( i + vec3( 1, 1, 0 ) ), f.x ), f.y ),
              mix( mix( dmCH( i + vec3( 0, 0, 1 ) ), dmCH( i + vec3( 1, 0, 1 ) ), f.x ), mix( dmCH( i + vec3( 0, 1, 1 ) ), dmCH( i + vec3( 1, 1, 1 ) ), f.x ), f.y ), f.z ); }
float dmGlass( vec4 orm ) { return ( 1.0 - smoothstep( 0.16, 0.3, orm.g ) ) * smoothstep( 0.3, 0.45, orm.b ); }
`;
const FAC_SURF = `#include <metalnessmap_fragment>
float dmGl = 0.0, dmJamb = 0.0, dmOut = 1.0; vec3 dmJN = vec3( 0.0 ), dmFN = normalize( cross( dFdx( vDmCW ), dFdy( vDmCW ) ) );
#if defined( USE_ROUGHNESSMAP ) && defined( USE_MAP )
{ dmGl = dmGlass( texelRoughness ); dmOut = texelRoughness.r;
  /* in view space (so it holds on a bent sea world too): the wall's own normal and the directions in which the atlas' u and v run across it */
  vec3 wx = - dFdx( vViewPosition ), wy = - dFdy( vViewPosition ), fn = normalize( cross( wx, wy ) ); vec2 s0 = dFdx( vMapUv ), s1 = dFdy( vMapUv ); float det = s0.x * s1.y - s1.x * s0.y; vec3 U = wx * s1.y - wy * s0.y, V = wy * s0.x - wx * s1.x; float uu = dot( U, U ), vv = dot( V, V );
  if ( uu > 1e-24 && vv > 1e-24 ) { vec3 vw = normalize( vViewPosition ); float nv = dot( vw, fn ); vec3 dt = ( fn * nv - vw ) * ( 0.11 / max( abs( nv ), 0.5 ) );   /* where the line of sight is, 11 cm deeper (held back at glancing angles, or narrow panes would close up) */
    vec2 o = vec2( dot( dt, U ) / uu, dot( dt, V ) / vv ) * det; o += sign( o ) * 0.002;   /* and a texel or two further, so the sample is well inside the frame and its colour is the frame's, not a blend with the glass */
    vec2 t0 = floor( vMapUv * 8.0 ) / 8.0, ua = t0 + fract( ( vMapUv + vec2( o.x, 0.0 ) - t0 ) * 8.0 ) / 8.0, ub = t0 + fract( ( vMapUv + vec2( 0.0, o.y ) - t0 ) * 8.0 ) / 8.0;
    float ga = dmGlass( texture2D( roughnessMap, ua ) ), gb = dmGlass( texture2D( roughnessMap, ub ) ), side = step( ga, gb ); vec3 jc = texture2D( map, mix( ub, ua, side ) ).rgb;
    dmJamb = dmGl * ( 1.0 - min( ga, gb ) ); dmJN = normalize( mix( V * - sign( o.y * det ), U * - sign( o.x * det ), side ) );
    vec3 jt = jc * 0.9;
    #ifdef USE_COLOR
    jt *= vColor.rgb;
    #endif
    diffuseColor.rgb = mix( diffuseColor.rgb, jt, dmJamb ); roughnessFactor = mix( roughnessFactor, 0.85, dmJamb ); metalnessFactor *= 1.0 - dmJamb; dmGl *= 1.0 - dmJamb; } }
#endif
{ float fw = length( fwidth( vDmCW ) ), sw = 1.0 - smoothstep( 0.25, 0.7, fw * 2.3 ), wall = ( 1.0 - dmGl ) * dmOut, up = 1.0 - abs( dmFN.y );
  float st = sw > 0.0 ? smoothstep( 0.52, 0.92, dmCN( vec3( vDmCW.x * 2.3, vDmCW.y * 0.12, vDmCW.z * 2.3 ) ) ) * sw * up : 0.0, bl = dmCN( vDmCW * 0.17 + 7.3 ) - 0.5;
  diffuseColor.rgb *= mix( vec3( 1.0 ), vec3( 0.8, 0.78, 0.73 ), wall * st * 0.9 ) * ( 1.0 + wall * bl * ( 0.2 + 0.12 * abs( dmFN.y ) ) ); }
`;
const FAC_NRM = `#include <normal_fragment_maps>
if ( dmJamb > 0.0 ) normal = normalize( mix( normal, dmJN, dmJamb ) );
if ( dmGl > 0.01 ) { vec3 q = vDmCW * 0.42; normal = normalize( normal + dmGl * 0.085 * ( vec3( dmCN( q + 3.1 ), dmCN( q + 11.7 ), dmCN( q.zxy + 5.5 ) ) - 0.5 ) ); }
`;
const FAC_SPEC = `#include <lights_physical_fragment>
if ( dmGl > 0.01 ) { vec3 rw = inverseTransformDirection( reflect( - normalize( vViewPosition ), normal ), viewMatrix );
  material.specularColor = mix( material.specularColor, vec3( 0.4, 0.43, 0.46 ) * ( 0.14 + 0.86 * smoothstep( - 0.08, 0.36, rw.y ) ), dmGl ); }   /* seen from above a pane mirrors the street, not the sky: it stays dark */
`;
export function facadeFx(mat) {
  if (LO || !mat || mat.userData.dmFacade) return mat; mat.userData.dmFacade = true;
  const prev = mat.onBeforeCompile;
  mat.onBeforeCompile = (sh, r) => {
    if (prev) prev.call(mat, sh, r);
    sh.vertexShader = sh.vertexShader.replace('#include <common>', '#include <common>\nvarying vec3 vDmCW;').replace('#include <project_vertex>', '#include <project_vertex>\n vDmCW = ( modelMatrix * vec4( transformed, 1.0 ) ).xyz;');
    sh.fragmentShader = sh.fragmentShader.replace('#include <common>', '#include <common>' + FAC_HEAD).replace('#include <metalnessmap_fragment>', FAC_SURF).replace('#include <normal_fragment_maps>', FAC_NRM).replace('#include <lights_physical_fragment>', FAC_SPEC);
  };
  const pk = mat.customProgramCacheKey ? mat.customProgramCacheKey.bind(mat) : null;
  mat.customProgramCacheKey = () => (pk ? pk() : '') + '|dm-facade-1';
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
