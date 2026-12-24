/* ---- BREAK ---- the look of every loose piece (FX debris, torn-off building blocks): one box whose corners and faces are pushed about in the vertex shader by a number each piece carries,
   so no two pieces have the same shape and all of them are one draw call. Kinds:
     0 plain     broken shape in the piece's own colour
     1 masonry   one face keeps the facade colour (or the building's own window tile, `aTile`), the rest is raw concrete
     2 glass     flat smooth pane that flashes when it turns through the sun
     3 exact     an undistorted box (tree stumps, bars, husks that are placed by hand)
   The shadow map sees the undistorted core (0.8 of the size), so a piece never shadows its own faces. */
import * as THREE from 'three';

export const SHARD = { plain: 0, masonry: 1, glass: 2, exact: 3 };
const CORE = 0.8;
/** seg 1: 8 corners and a raised centre on each face (24 triangles); seg 2: 26 points (48 triangles) for big blocks */
export function shardGeometry(cap, seg = 1, tiled = false) {
  let g;
  if (seg > 1) g = new THREE.BoxGeometry(CORE, CORE, CORE, seg, seg, seg);
  else {
    const P = [], N = [], U = [], I = [], h = CORE / 2, ax = [[1, 0, 0], [-1, 0, 0], [0, 1, 0], [0, -1, 0], [0, 0, 1], [0, 0, -1]];
    for (const n of ax) { const u = n[1] ? [1, 0, 0] : [n[2] || 0, 0, -n[0] || 0], v = [n[1] * u[2] - n[2] * u[1], n[2] * u[0] - n[0] * u[2], n[0] * u[1] - n[1] * u[0]], o = P.length / 3; for (const [a, b] of [[-1, -1], [1, -1], [1, 1], [-1, 1], [0, 0]]) { P.push((n[0] + u[0] * a + v[0] * b) * h, (n[1] + u[1] * a + v[1] * b) * h, (n[2] + u[2] * a + v[2] * b) * h); N.push(...n); U.push((a + 1) / 2, (b + 1) / 2); } for (let k = 0; k < 4; k++) I.push(o + k, o + (k + 1) % 4, o + 4); }
    g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.Float32BufferAttribute(P, 3)); g.setAttribute('normal', new THREE.Float32BufferAttribute(N, 3)); g.setAttribute('uv', new THREE.Float32BufferAttribute(U, 2)); g.setIndex(I);
  }
  const v = new THREE.InstancedBufferAttribute(new Float32Array(cap * 2), 2); v.setUsage(THREE.DynamicDrawUsage); g.setAttribute('aVar', v);
  if (tiled) { const t = new THREE.InstancedBufferAttribute(new Float32Array(cap * 4), 4); t.setUsage(THREE.DynamicDrawUsage); for (let i = 0; i < cap; i++) { t.array[i * 4 + 2] = t.array[i * 4 + 3] = 1; } g.setAttribute('aTile', t); }
  return g;
}
const VH = `
attribute vec2 aVar; varying vec3 vShO; varying vec3 vShN; varying vec2 vShV;
#ifdef DM_TILE
attribute vec4 aTile; varying vec4 vShT;
#endif
vec3 dmSh( vec3 p, float s, float k ) { vec3 q = floor( p * 5.0 + 0.5 ); vec3 h = fract( sin( vec3( dot( q, vec3( 12.99, 78.23, 37.72 ) ), dot( q, vec3( 39.35, 11.14, 83.16 ) ), dot( q, vec3( 73.16, 52.24, 9.15 ) ) ) + s * 6.2831 ) * 43758.5453 );
  float mid = step( 0.5, 3.0 - dot( abs( sign( q ) ), vec3( 1.0 ) ) );   /* a point inside a face or edge (not a corner) */
  if ( k > 1.5 ) return vec3( p.x * mix( 0.12 + 0.5 * fract( s * 7.3 ), 1.0, step( 0.0, p.z ) ) + ( fract( s * 3.7 ) - 0.5 ) * 0.5 * step( p.z, 0.0 ), p.yz ) / ${CORE};   /* glass: a flat splinter, pointed at one end */
  return p * ( mix( 0.82, 0.86, mid ) + mix( 0.6, 0.62, mid ) * h.x ) / ${CORE} + ( h.yzx - 0.5 ) * vec3( 0.46, 0.34, 0.46 ); }
`;
const FH = `
varying vec3 vShO; varying vec3 vShN; varying vec2 vShV;
#ifdef DM_TILE
varying vec4 vShT;
#endif
uniform float uShLit;
float dmShN( vec3 p ) { vec3 i = floor( p ), f = fract( p ); f = f * f * ( 3.0 - 2.0 * f ); vec4 k = vec4( 0.0, 1.0, 0.0, 0.0 );
#define dmH0( q ) fract( sin( dot( i + q, vec3( 127.1, 311.7, 74.7 ) ) ) * 43758.5453 )
 return mix( mix( mix( dmH0( k.xxx ), dmH0( k.yxx ), f.x ), mix( dmH0( k.xyx ), dmH0( k.yyx ), f.x ), f.y ), mix( mix( dmH0( k.xxy ), dmH0( k.yxy ), f.x ), mix( dmH0( k.xyy ), dmH0( k.yyy ), f.x ), f.y ), f.z ); }
`;
/** the material of the pieces. tiled: masonry shows the facade tile aTile of `map` on its outer face */
/** by night the loose pieces get some of the light of the lamps and the lit rooms they fall past (they are too small and too quick for the map of js/nightlight.js): set by Game.build */
export const SHARD_LIT = { value: 0 };
export function shardMaterial({ map = null, tiled = false, glass = true } = {}) {
  const m = new THREE.MeshStandardMaterial({ map: tiled ? map : null, roughness: 0.88, metalness: 0.02, flatShading: true });
  if (tiled) m.defines = { ...(m.defines || {}), DM_TILE: '' };
  m.onBeforeCompile = (sh) => {
    sh.uniforms.uShLit = SHARD_LIT;
    sh.vertexShader = sh.vertexShader.replace('#include <common>', '#include <common>' + VH).replace('#include <begin_vertex>', `vec3 transformed = aVar.y > 2.5 ? position / ${CORE} : dmSh( position, aVar.x, aVar.y ); vShO = transformed + aVar.x * 7.0; vShN = normal; vShV = aVar;
#ifdef DM_TILE
vShT = aTile;
#endif
`);
    let f = sh.fragmentShader.replace('#include <common>', '#include <common>' + FH);
    f = f.replace('#include <map_fragment>', '').replace('#include <color_fragment>', `
#if defined( USE_COLOR ) || defined( USE_INSTANCING_COLOR )
 vec3 dmC = vColor;
#else
 vec3 dmC = vec3( 1.0 );
#endif
 float dmK = vShV.y, dmG = dmShN( vShO * 6.0 ) * 0.6 + dmShN( vShO * 19.0 ) * 0.4; float dmOut = 0.0;
 if ( dmK < 0.5 || dmK > 2.5 ) dmC *= 0.86 + 0.62 * dmG;   /* the instance colours reach this shader only since round 33: tuned with them */
 else if ( dmK < 1.5 ) { dmOut = step( 0.5, vShN.z ); float dmB = step( 0.5, - vShN.z ) * step( 0.5, fract( vShV.x * 3.0 ) );
   float dmDt = dmShN( vShO * 2.3 + 3.0 ); vec3 dmR = vec3( 0.27, 0.248, 0.215 ) * ( 0.45 + 0.9 * dmG ) * ( 0.7 + 0.5 * dmDt ); float dmHi = max( dmC.r, max( dmC.g, dmC.b ) ); dmR = mix( dmR, dmC * ( 0.55 + 0.6 * dmG ), max( 0.18 + 0.4 * dmB, smoothstep( 0.45, 0.7, ( dmHi - min( dmC.r, min( dmC.g, dmC.b ) ) ) / max( dmHi, 1e-3 ) ) ) );   /* RUBBLE: brick and wood are brick and wood all the way through, only a painted wall is concrete inside */
#ifdef DM_TILE
   vec3 dmF = dmC * texture2D( map, vShT.xy + clamp( vMapUv, 0.02, 0.98 ) * vShT.zw ).rgb;
#else
   vec3 dmF = dmC * ( 0.72 + 0.6 * dmG );
#endif
   dmC = mix( dmR, mix( dmF * 0.72, dmR, smoothstep( 0.56, 0.68, dmDt * 0.7 + dmG * 0.3 ) ), dmOut ); }   /* what comes down is dirty, and its paint has come off in places */
 diffuseColor.rgb *= dmC;
`).replace('#include <emissivemap_fragment>', '#include <emissivemap_fragment>\n if ( dmK < 1.5 || dmK > 2.5 ) totalEmissiveRadiance += diffuseColor.rgb * vec3( 1.0, 0.8, 0.55 ) * uShLit * ( 0.55 + 0.45 * normal.y );').replace('#include <roughnessmap_fragment>', '#include <roughnessmap_fragment>\n if ( dmK > 1.5 && dmK < 2.5 ) roughnessFactor = 0.08;');
    if (glass) f = f.replace('#include <emissivemap_fragment>', `#include <emissivemap_fragment>
#if NUM_DIR_LIGHTS > 0
 if ( dmK > 1.5 && dmK < 2.5 ) { vec3 dmV = normalize( vViewPosition ), dmHv = normalize( dmV + directionalLights[ 0 ].direction ); float dmS = abs( dot( normal, dmHv ) ); totalEmissiveRadiance += directionalLights[ 0 ].color * ( smoothstep( 0.93, 0.995, dmS ) * 1.7 ); }
#endif
`);
    sh.fragmentShader = f;
  };
  m.customProgramCacheKey = () => 'dm-shard-4' + (tiled ? 't' : '') + (glass ? 'g' : '');
  return m;
}
