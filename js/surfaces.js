/* SURFACES: glass with a city in it and rooms behind it, and streets after the rain.
   facadeFx (City.mat): every pane mirrors the real sky (the scene's environment map) and an invented skyline (two rows of houses at true distances, so it slides as the viewer
     moves), more at a glancing angle, each pane tilted a little on its own; behind it lies a room worked out per pixel (a box with a back wall, floor, ceiling, furniture, blinds),
     dark by day and lit where the atlas says the pane is lit. The atlas' own light level is kept: a room only spreads it. Panes get finer than a pixel far away: everything runs
     into the tile's mean first, so distant towers stay calm.
   streetFx (City.groundMat): worn asphalt (patches, cracks, tyre tracks, worn paint, manholes), paving joints, and puddles in the gutters and a few hollows that mirror the
     same sky and skyline, and the street lamps at night (nightlight.js light map looked up where the mirrored ray passes lamp height).
   All patterns hang on the geometry's own coordinates (city metres), so they stay put when the island shrinks into the next, bigger world and on a falling piece of facade.
   No textures of its own, no lights, no extra draw calls. Phones and the low tier: untouched materials. */
import { NL_U } from './nightlight.js';   /* CITY LIFE: the lamps the wet street mirrors */
import * as THREE from 'three';
import { LO, DETAIL, WIND } from './model_fx.js';
import { TILE } from './textures.js';
import { SSR_GLSL, ssrUniforms } from './ultra_glsl.js';   /* ULTRA: true mirrors, only in programs of that level */
import { WXU } from './wx.js';   /* rain, wet: read by the DM_WX parts, compiled only in a match with weather (js/weather.js) */

export const SURF = { wet: { value: 1 } /* 0 dries the streets (tests) */, rain: { value: 0 } /* js/weather.js: 0 dry .. 1 soaked, on top of wet */, glass: { value: 1 } /* 0: the plain tile colour in the panes (tests) */, det: DETAIL.u /* 1 full; 0: no rooms, no mirrored houses, no puddle mirror, no window reveals or wall streaks (skipped by a branch on this uniform: no recompile). The governor's ladder drops it on a slow GPU (LADDER_DESKTOP `surf`, eased in windTick) */ };
const PLAT = 4;            /* m: street level (world.js) */
const C3 = (h) => { const c = new THREE.Color(h); return `vec3( ${c.r.toFixed(5)}, ${c.g.toFixed(5)}, ${c.b.toFixed(5)} )`; };

/* shared by both: hashes, noise, a row of mirrored houses */
const LIB = `
float dmR1( vec2 p ) { vec3 q = fract( vec3( p.xyx ) * 0.1031 ); q += dot( q, q.yzx + 33.33 ); return fract( ( q.x + q.y ) * q.z ); }
vec3 dmR3( vec3 p ) { p = fract( p * vec3( 0.1031, 0.1030, 0.0973 ) ); p += dot( p, p.yxz + 33.33 ); return fract( ( p.xxy + p.yxx ) * p.zyx ); }
float dmSN( vec2 p ) { vec2 i = floor( p ), f = fract( p ); f = f * f * ( 3.0 - 2.0 * f ); return mix( mix( dmR1( i ), dmR1( i + vec2( 1.0, 0.0 ) ), f.x ), mix( dmR1( i + vec2( 0.0, 1.0 ) ), dmR1( i + vec2( 1.0, 1.0 ) ), f.x ), f.y ); }
/* how much of the road paint is left at p; how far the ground at p lies under water (above 0: a puddle; low: 1 at the kerb .. 0 at the crown of the road; th: the height it takes) */
float dmPaintLeft( vec2 p, float n1, float n3, float fw ) { return smoothstep( 0.4, 0.56, 0.5 * dmSN( p * 1.7 + 5.0 ) + 0.3 * n3 + 0.2 * mix( 0.5, dmSN( p * 13.0 ), 1.0 - smoothstep( 0.02, 0.09, fw ) ) - 0.1 + 0.1 * n1 ); }
float dmWater( vec2 p, float n3, float low, float th ) { return 0.36 * dmSN( p * 0.11 + 19.0 ) + 0.42 * dmSN( p * 0.29 + 5.0 ) + 0.22 * dmSN( p * 0.55 + 7.7 ) + 0.035 * ( n3 - 0.5 ) + 0.17 * low - th; }
const float DM_RW = 7.0;   /* half the width of a road */
/* a dry day leaves a few small puddles in the gutters (0.3 % of the road, 5 % after a shower); r: SURF.rain */
float dmDry( float r ) { return 0.13 * ( 1.0 - smoothstep( 0.0, 0.25, r ) ); }
/* how low the ground lies: 1 at the kerb, 0 at the crown of the road; crossings drain to their corners */
float dmLow( vec2 a ) { bool x = a.x < DM_RW, z = a.y < DM_RW; float k = x && z ? length( DM_RW - a ) + 0.8 : x ? DM_RW - a.x : z ? DM_RW - a.y : 4.0; return exp( - max( k, 0.0 ) * 0.85 ); }
float dmLum( vec3 c ) { return dot( c, vec3( 0.3, 0.59, 0.11 ) ); }
/* how much of a pixel w wide round x lies between a and b: a hard edge that does not flicker */
float dmBox( float x, float a, float b, float w ) { return clamp( ( min( x + 0.5 * w, b ) - max( x - 0.5 * w, a ) ) / w, 0.0, 1.0 ); }
/* one house of a mirrored row. s: along the row, y: height over the street, w: metres per pixel there, row: which row, tall: height of the tallest; amb / sun: light on its face; glow: what a lit window gives off. rgb, a = is there a house */
vec4 dmRow( float s, float y, float w, float row, float tall, vec3 amb, vec3 sun, vec3 glow ) {
  float k = s / 19.0, i = floor( k ), e = abs( fract( k ) - 0.5 ) * 19.0; vec3 h = dmR3( vec3( i, row, 7.0 ) );
  float top = mix( 0.22, 1.0, h.x * h.x ) * tall - smoothstep( 8.6 - 2.6 * h.z - 0.5 * w, 8.6 - 2.6 * h.z + 0.5 * w + 0.01, e ) * ( 0.12 + 0.2 * h.y ) * tall;
  float a = step( 0.07, h.y ) * ( 1.0 - smoothstep( top - w, top + w, y ) ); if ( a <= 0.0 ) return vec4( 0.0 );
  vec3 alb = h.z < 0.35 ? vec3( 0.46, 0.43, 0.38 ) : h.z < 0.6 ? vec3( 0.32, 0.17, 0.12 ) : h.z < 0.8 ? vec3( 0.16, 0.2, 0.26 ) : vec3( 0.52, 0.5, 0.47 );
  vec2 c = vec2( s, y ) / vec2( 2.7, 3.2 ), f = fract( c ), ic = floor( c ); float lod = 1.0 - smoothstep( 0.25, 0.9, w );
  float win = mix( 0.34, dmBox( f.x, 0.18, 0.82, max( w * 0.37, 0.01 ) ) * dmBox( f.y, 0.26, 0.8, max( w * 0.31, 0.01 ) ), lod ), on = mix( 0.42, step( 0.58, dmR1( ic + row * 7.0 ) ), lod );
  vec3 col = alb * ( amb + sun * smoothstep( 3.0, 20.0, y ) ); col = mix( col, amb * vec3( 0.3, 0.34, 0.4 ), win * 0.85 );
  col += glow * win * on * mix( vec3( 1.0, 0.7, 0.38 ), vec3( 0.75, 0.86, 1.0 ), step( 0.72, h.y ) );
  if ( y < 4.2 ) { vec3 n = h.y < 0.4 ? vec3( 1.0, 0.8, 0.52 ) : h.y < 0.62 ? vec3( 0.86, 0.92, 1.0 ) : h.y < 0.82 ? vec3( 0.95, 0.3, 0.2 ) : vec3( 0.3, 0.72, 0.68 );   /* signs: mostly warm or cool white, some red, some teal */
    col += glow * ( 0.1 + mix( 0.62, 0.16, smoothstep( 0.08, 0.7, w ) ) * n * dmBox( y, 2.9, 3.8, max( w, 0.02 ) ) ) * step( 0.35, h.x ) * mix( 1.0, step( 0.12, fract( s / 4.7 ) ), lod ); }   /* shop fronts and their signs */
  return vec4( col, a ); }
`;

/* ------------------------------------------------------------------ facades ------------------------------------------------------------------ */
const FAC_HEAD = `
varying vec3 vDmLP, vDmLN, vDmUp; uniform float uDmGlass, uDmDet;
#ifdef DM_WX
uniform vec4 uDmWx; uniform vec4 uDmWnd;
#endif
` + LIB + SSR_GLSL + `
float dmCH( vec3 p ) { p = fract( p * 0.3183099 + 0.1 ); p *= 17.0; return fract( p.x * p.y * p.z * ( p.x + p.y + p.z ) ); }
float dmCN( vec3 x ) { vec3 i = floor( x ), f = fract( x ); f = f * f * ( 3.0 - 2.0 * f );
  return mix( mix( mix( dmCH( i ), dmCH( i + vec3( 1, 0, 0 ) ), f.x ), mix( dmCH( i + vec3( 0, 1, 0 ) ), dmCH( i + vec3( 1, 1, 0 ) ), f.x ), f.y ),
              mix( mix( dmCH( i + vec3( 0, 0, 1 ) ), dmCH( i + vec3( 1, 0, 1 ) ), f.x ), mix( dmCH( i + vec3( 0, 1, 1 ) ), dmCH( i + vec3( 1, 1, 1 ) ), f.x ), f.y ), f.z ); }
float dmGlass( vec4 orm ) { return ( 1.0 - smoothstep( 0.16, 0.3, orm.g ) ) * smoothstep( 0.3, 0.45, orm.b ); }
/* the room behind a pane. p: where the line of sight enters (x along the wall, y above the floor), d: its direction (x, y, z into the house), W: width of the room, h: its random numbers, id: its number,
   day: daylight outside, sun: sunlight on the wall, sl: the way to the sun (x, y, z out of the wall), lamp: light of its lamps. Returns what is seen; mean over a lit room is about lamp. */
float dmRw = 0.01;   /* metres per pixel on the pane: what the edges in the room are softened by */
vec3 dmRoomAt( vec2 p, vec3 d, float W, vec3 h, float id, vec3 day, vec3 sun, vec3 sl, vec3 lamp ) {
  float D = 3.0 + 3.2 * h.y; vec3 k = vec3( ( ( d.x > 0.0 ? W : 0.0 ) - p.x ) / ( abs( d.x ) < 1e-4 ? 1e-4 : d.x ), ( ( d.y > 0.0 ? 2.86 : 0.12 ) - p.y ) / ( abs( d.y ) < 1e-4 ? 1e-4 : d.y ), D / d.z ); k = max( k, 0.0 );
  float t = min( k.x, min( k.y, k.z ) ); vec3 q = vec3( p, 0.0 ) + d * t, alb, e = vec3( 0.0 ); float g = 1.0, up = 0.35;
  vec3 paint = h.x < 0.3 ? vec3( 0.62, 0.56, 0.46 ) : h.x < 0.55 ? vec3( 0.5, 0.56, 0.58 ) : h.x < 0.75 ? vec3( 0.58, 0.44, 0.34 ) : vec3( 0.62, 0.61, 0.58 );
  if ( t == k.z ) { alb = paint; float a = abs( q.x - W * ( 0.22 + 0.56 * h.z ) ); if ( a < 0.46 && q.y < 2.15 ) { alb = vec3( 0.2, 0.13, 0.08 ); } else if ( a > 0.8 && a < 1.5 && q.y > 1.25 && q.y < 1.95 ) alb = mix( vec3( 0.5, 0.2, 0.12 ), vec3( 0.12, 0.25, 0.4 ), h.y ); g = 1.15; }   /* a door, a picture */
  else if ( t == k.x ) { alb = paint * 0.86; g = 1.0; }
  else if ( d.y < 0.0 ) { alb = h.z < 0.5 ? vec3( 0.26, 0.16, 0.09 ) : vec3( 0.2, 0.22, 0.25 ); g = 0.9; up = 1.0; }
  else { alb = vec3( 0.7 ); g = 0.85; vec2 c = abs( fract( vec2( q.x / 1.5, q.z / 1.6 ) ) - 0.5 ); e = lamp * 2.6 * ( 1.0 - smoothstep( 0.34 - dmRw, 0.34 + dmRw, c.x ) ) * ( 1.0 - smoothstep( 0.14 - dmRw, 0.14 + dmRw, c.y ) ); }
  /* two rows of furniture: desks, chairs, shelves as plain shapes standing across the line of sight */
  for ( int j = 0; j < 2; j ++ ) { float z = j == 0 ? 0.75 + 0.5 * h.z : 1.9 + 0.9 * h.x, tf = z / d.z; if ( tf >= t ) break; vec2 f = p + d.xy * tf; float c = floor( f.x / 0.62 ), r = dmR1( vec2( c + id * 3.7, float( j ) * 9.0 + h.x * 57.0 ) );
    float top = r < 0.42 ? 0.0 : r < 0.7 ? 0.82 : r < 0.84 ? 1.2 : j == 1 ? 1.95 : 0.6; float fx = abs( fract( f.x / 0.62 ) - 0.5 );
    if ( r > 0.55 && r < 0.7 && fx < 0.33 && f.y < 1.22 ) top = 1.22;   /* a screen on the desk */
    if ( f.y < top && f.y > 0.12 ) { q = vec3( f, z ); t = tf; e = vec3( 0.0 ); up = 0.3; g = 0.55; float v = fract( r * 13.7 ); alb = v < 0.4 ? vec3( 0.24, 0.15, 0.09 ) : v < 0.7 ? vec3( 0.16, 0.17, 0.2 ) : mix( vec3( 0.4, 0.12, 0.08 ), vec3( 0.1, 0.24, 0.3 ), fract( v * 9.0 ) );
      if ( top > 0.9 && top < 1.23 && f.y > 0.86 && r < 0.7 ) { alb = vec3( 0.03 ); e = lamp * vec3( 0.35, 0.55, 0.8 ); } break; } }
  vec3 L = day * ( 0.62 * exp( - q.z * 0.5 ) + 0.1 );
  if ( sl.z > 0.05 ) { vec2 w = q.xy + sl.xy * ( q.z / sl.z ); L += sun * up * dmBox( w.y, 0.75, 2.45, dmRw * 1.5 ) * dmBox( fract( w.x / 1.5 ), 0.25, 1.0, dmRw ); }   /* the sun comes in through the window and lies on floor and walls */
  return alb * ( L + lamp * g * 2.9 ) * ( 1.0 - 0.25 * smoothstep( 0.4, 0.0, min( min( q.x, W - q.x ), min( q.y - 0.12, 2.86 - q.y ) ) + 0.12 ) ) + e; }
`;
const FAC_SURF = `#include <metalnessmap_fragment>
float dmGl = 0.0, dmJamb = 0.0, dmOut = 1.0, dmFar = 0.0, dmPane = 0.0, dmCoat = 0.0, dmFarR = 1.0, dmTf = 1.0; vec3 dmJN = vec3( 0.0 ), dmLN = normalize( vDmLN ), dmMean = vec3( 0.0 ), dmId = vec3( 0.0 ); vec2 dmTuv = vec2( 0.0 ); float dmMpu = length( vDmUp );   /* view units per city metre */
#if defined( USE_ROUGHNESSMAP ) && defined( USE_MAP )
{ dmGl = dmGlass( texelRoughness ); dmOut = texelRoughness.r;
  vec2 fw8 = fwidth( vMapUv ) * 8.0, tl = floor( vMapUv * 8.0 ); dmFar = smoothstep( 0.11, 0.32, max( fw8.x, fw8.y ) );   /* 0: a tile is wider than 9 pixels, 1: narrower than 3 */ dmTf = max( fw8.x, fw8.y ); dmFarR = smoothstep( 0.03, 0.08, max( fw8.x, fw8.y ) );   /* rooms go flat earlier: they are full of small bright things */
  dmGl = mix( dmGl, clamp( ( 0.45 - texelRoughness.g ) / 0.35, 0.0, 1.0 ) * clamp( texelRoughness.b / 0.45, 0.0, 1.0 ), smoothstep( 0.012, 0.035, dmTf ) );   /* window bars thinner than a pixel: take the share of glass in it, not a yes or no that flickers */
  /* in view space (so it holds on a bent sea world too): the wall's own normal and the directions in which the atlas' u and v run across it */
  vec3 wx = - dFdx( vViewPosition ), wy = - dFdy( vViewPosition ), fn = normalize( cross( wx, wy ) ); vec2 s0 = dFdx( vMapUv ), s1 = dFdy( vMapUv ); float det = s0.x * s1.y - s1.x * s0.y; vec3 U = wx * s1.y - wy * s0.y, V = wy * s0.x - wx * s1.x; float uu = dot( U, U ), vv = dot( V, V );
  if ( uDmDet > 0.0 && dmTf < 0.085 && uu > 1e-24 && vv > 1e-24 ) { vec3 vw = normalize( vViewPosition ); float nv = dot( vw, fn ); vec3 dt = ( fn * nv - vw ) * ( 0.11 * dmMpu / max( abs( nv ), 0.5 ) );   /* where the line of sight is, 11 cm deeper (held back at glancing angles, or narrow panes would close up) */
    vec2 o = vec2( dot( dt, U ) / uu, dot( dt, V ) / vv ) * det; o += sign( o ) * 0.002;   /* and a texel or two further, so the sample is well inside the frame and its colour is the frame's, not a blend with the glass */
    vec2 t0 = tl / 8.0, ua = t0 + fract( ( vMapUv + vec2( o.x, 0.0 ) - t0 ) * 8.0 ) / 8.0, ub = t0 + fract( ( vMapUv + vec2( 0.0, o.y ) - t0 ) * 8.0 ) / 8.0;
    float ga = dmGlass( texture2D( roughnessMap, ua ) ), gb = dmGlass( texture2D( roughnessMap, ub ) ), side = step( ga, gb ); vec3 jc = texture2D( map, mix( ub, ua, side ) ).rgb;
    dmJamb = uDmDet * dmGl * ( 1.0 - min( ga, gb ) ) * ( 1.0 - smoothstep( 0.03, 0.085, dmTf ) ); dmJN = normalize( mix( V * - sign( o.y * det ), U * - sign( o.x * det ), side ) );
    vec3 jt = jc * 0.9;
    #ifdef USE_COLOR
    jt *= vColor.rgb;
    #endif
    diffuseColor.rgb = mix( diffuseColor.rgb, jt, dmJamb ); roughnessFactor = mix( roughnessFactor, 0.85, dmJamb ); metalnessFactor *= 1.0 - dmJamb; dmGl *= 1.0 - dmJamb; }
  dmGl *= uDmGlass;
  if ( dmFar > 0.0 || dmGl > 0.01 ) {   /* the tile's mean colour and how much of it is glass */
    vec2 tc = ( tl + 0.5 ) / 8.0; float lv = log2( float( textureSize( map, 0 ).x ) / 8.0 ); dmMean = textureLod( map, tc, lv ).rgb; vec4 om = textureLod( roughnessMap, tc, lv ); float gf = clamp( ( 0.85 - om.g ) / 0.75, 0.0, 1.0 ), gr = om.b / max( gf, 0.02 ) / 0.6, gm = gf * step( 0.4, om.r ) * step( 0.05, gf ) * smoothstep( 0.4, 0.7, gr ) * ( 1.0 - smoothstep( 1.35, 1.7, gr ) );   /* sheet metal has the same red and blue but is rougher for its share */
    dmCoat = smoothstep( 0.98, 1.14, gr );
    vec3 mc = dmMean;
    #ifdef USE_COLOR
    mc *= vColor.rgb;
    #endif
    diffuseColor.rgb = mix( diffuseColor.rgb, mc, dmFar * dmOut ); dmGl = mix( dmGl, gm * uDmGlass, dmFar ); }
  if ( dmGl > 0.01 ) { diffuseColor.rgb = mix( diffuseColor.rgb, vec3( 0.2 ), dmGl ); metalnessFactor *= 1.0 - dmGl; roughnessFactor = mix( roughnessFactor, 0.07, dmGl );   /* its own colour is worked out at the end (FAC_OUT); this much is left to the lights so the sun's glint and the shadow on the pane can be read back */
    dmTuv = clamp( ( fract( vMapUv * 8.0 ) - 0.012 ) / 0.976, 0.0, 1.0 ); vec3 lt = vec3( dmLN.z, 0.0, - dmLN.x );
    dmId = vec3( floor( ( dot( vDmLP, lt ) - dmTuv.x * 3.0 ) / 3.0 + 0.3719 ), floor( ( vDmLP.y - dmTuv.y * 3.6 - ${(PLAT + 0.2).toFixed(1)} ) / 3.0 + 0.5 ), floor( dot( vDmLP, dmLN ) / 3.0 + 0.3719 ) + dmLN.x * 131.0 + dmLN.z * 67.0 );
    ivec2 ts = textureSize( roughnessMap, 0 ); dmPane = fract( texelFetch( roughnessMap, ivec2( vMapUv * vec2( ts ) ), 0 ).r * 61.7 + dot( dmId, vec3( 0.137, 0.271, 0.379 ) ) ); } }
#endif
{ float fw = length( fwidth( vDmLP ) ), sw = 1.0 - smoothstep( 0.25, 0.7, fw * 2.3 ), wall = ( 1.0 - dmGl ) * dmOut, up = 1.0 - abs( dmLN.y );
  float st = sw * uDmDet > 0.0 ? uDmDet * smoothstep( 0.52, 0.92, dmCN( vec3( vDmLP.x * 2.3, vDmLP.y * 0.12, vDmLP.z * 2.3 ) ) ) * sw * up : 0.0, bl = dmCN( vDmLP * 0.17 + 7.3 ) - 0.5;
  diffuseColor.rgb *= mix( vec3( 1.0 ), vec3( 0.8, 0.78, 0.73 ), wall * st * 0.9 ) * ( 1.0 + wall * bl * ( 0.2 + 0.12 * abs( dmLN.y ) ) );
#ifdef DM_WX
  /* rain: flat roofs hold water in their hollows and shine all over, walls darken in long streaks from the top down */
  if ( uDmWx.y > 0.0 ) { float tn = floor( vMapUv.x * 8.0 ) + 8.0 * ( 7.0 - floor( vMapUv.y * 8.0 ) ), rfT = dmLN.y > 0.3 && ( abs( tn - ${TILE.ROOF}.0 ) < 0.5 || abs( tn - ${TILE.EDGE}.0 ) < 0.5 ) ? uDmWx.y : 0.0;
    if ( rfT > 0.0 ) { float pw = 0.6 * dmSN( vDmLP.xz * 0.19 + 3.0 ) + 0.4 * dmSN( vDmLP.xz * 0.6 + 9.0 ), pu = dmLN.y > 0.98 ? smoothstep( 0.56, 0.62, pw + 0.06 * rfT ) * rfT : 0.0; diffuseColor.rgb *= mix( 1.0, 0.52, rfT ) * mix( 1.0, 0.6, pu ); roughnessFactor = mix( mix( roughnessFactor, 0.34, rfT ), 0.06, pu ); }
    else if ( up > 0.7 ) { float s1 = dmCN( vec3( vDmLP.x * 0.9, vDmLP.y * 0.07, vDmLP.z * 0.9 ) ), w1 = uDmWx.y * wall * smoothstep( 0.75 - 0.6 * uDmWx.y, 0.95 - 0.3 * uDmWx.y, s1 + 0.12 ); diffuseColor.rgb *= 1.0 - 0.42 * w1; roughnessFactor = mix( roughnessFactor, 0.42, 0.75 * w1 ); } }
#endif
}
`;
const FAC_DAY = `
#ifdef SHADOWMAP_TYPE_PCF
/* ULTRA, DAYLIGHT: walls and roofs that have stood in the weather. Every size of it fades before it gets finer than a pixel */
float dmRel = 0.0;
if ( uUlD.z > 0.0 ) { float fw = length( fwidth( vDmLP ) ), tn = floor( vMapUv.x * 8.0 ) + 8.0 * ( 7.0 - floor( vMapUv.y * 8.0 ) ), hy = vDmLP.y - PLATF, al = dot( vDmLP, vec3( dmLN.z, 0.0, - dmLN.x ) ), wall = ( 1.0 - dmGl ) * dmOut, up = 1.0 - abs( dmLN.y ), k = uUlD.z; bool roof = dmLN.y > 0.3;
  float w1 = 1.0 - smoothstep( 0.5, 2.0, fw ), w2 = 1.0 - smoothstep( 0.12, 0.5, fw ), w3 = 1.0 - smoothstep( 0.012, 0.05, fw ), a = dmCN( vDmLP * 0.06 + 3.0 ), b = mix( 0.5, dmCN( vDmLP * 0.45 + 9.0 ), w1 ), c = mix( 0.5, dmCN( vDmLP * 3.1 ), w2 ), d = mix( 0.5, dmCN( vDmLP * 24.0 ), w3 );
  if ( roof ) { /* felt and gravel: warm grey, sheets laid side by side, ponds that dried and left a rim */
    float g = dmLum( diffuseColor.rgb ), sheet = dmR1( floor( vec2( vDmLP.x / 1.1, vDmLP.z / 9.0 ) ) ), pond = dmSN( vDmLP.xz * 0.16 + 11.0 ); vec3 felt = vec3( 1.04, 1.0, 0.93 ) * clamp( g * 2.1 + 0.035, 0.0, 0.62 ); diffuseColor.rgb = mix( diffuseColor.rgb, mix( felt, diffuseColor.rgb * 1.3, 0.35 ), uUlD.y * ( 1.0 - dmGl ) );
    diffuseColor.rgb *= mix( 1.0, ( 0.84 + 0.24 * sheet * w1 + 0.08 * ( 1.0 - w1 ) ) * ( 0.72 + 0.56 * a ) * ( 0.8 + 0.4 * b ) * ( 0.88 + 0.24 * c ) * ( 1.0 - 0.3 * smoothstep( 0.62, 0.72, pond ) + 0.18 * smoothstep( 0.05, 0.0, abs( pond - 0.63 ) ) ), min( k, 1.0 ) * ( 1.0 - dmGl ) ); roughnessFactor = mix( roughnessFactor, 0.8 + 0.18 * b, 1.0 - dmGl ); dmRel = ( c * 0.02 + d * 0.004 ) * ( 1.0 - dmGl ); }
  else { float col = floor( al / 3.0 ), st = mix( 0.5, dmCN( vec3( al * 1.9, vDmLP.y * 0.09, dmLN.x * 9.0 + dmLN.z * 5.0 ) ), w1 ), pan = mix( 0.5, dmR1( vec2( col, floor( hy / 3.0 ) + dmLN.x * 31.0 ) ), w1 ), hb = dmR1( floor( vDmLP.xz / 40.0 + 0.5 ) );
    float base = exp( - max( hy, 0.0 ) * 0.55 ), run = smoothstep( 0.5, 0.86, st ) * smoothstep( 0.35, 0.75, a + 0.35 * hb ), tile = dmTuv.y;
    vec3 t = vec3( 1.0 ) * ( 0.86 + 0.2 * a + 0.14 * ( b - 0.5 ) + 0.13 * ( pan - 0.5 ) + 0.1 * ( c - 0.5 ) + 0.16 * ( d - 0.5 ) ); t *= mix( vec3( 1.0 ), vec3( 0.62, 0.57, 0.5 ), 0.75 * run ); t *= mix( vec3( 1.0 ), vec3( 0.55, 0.5, 0.44 ), base * ( 0.55 + 0.45 * b ) );
    diffuseColor.rgb *= mix( vec3( 1.0 ), t, wall * up * min( k, 1.0 ) ); roughnessFactor = mix( roughnessFactor, clamp( roughnessFactor + 0.3 * ( b - 0.5 ) + 0.25 * run, 0.35, 1.0 ), wall ); dmRel = ( c * 0.014 + d * 0.0035 ) * wall * up; }
}
#else
if ( uUlD.y > 0.0 && dmLN.y > 0.3 ) { float g = dmLum( diffuseColor.rgb ); diffuseColor.rgb = mix( diffuseColor.rgb, mix( vec3( 1.04, 1.0, 0.93 ) * clamp( g * 1.9 + 0.03, 0.0, 0.62 ), diffuseColor.rgb * 1.2, 0.35 ), uUlD.y * ( 1.0 - dmGl ) ); }
#endif
`.replace('PLATF', PLAT.toFixed(1));
const FAC_NRM = `#include <normal_fragment_maps>
#ifdef SHADOWMAP_TYPE_PCF
if ( dmRel > 0.0 && uUlD.w > 0.0 ) { vec3 sx = dFdx( vViewPosition ), sy = dFdy( vViewPosition ), r1 = cross( sy, normal ), r2 = cross( normal, sx ); float dt = dot( sx, r1 ), hx = dFdx( dmRel ) * dmMpu * uUlD.w, hy = dFdy( dmRel ) * dmMpu * uUlD.w; vec3 n = abs( dt ) * normal + sign( dt ) * ( hx * r1 + hy * r2 ); if ( dot( n, n ) > 1e-20 ) normal = normalize( mix( normal, normalize( n ), 0.8 ) ); }
#endif
if ( dmJamb > 0.0 ) normal = normalize( mix( normal, dmJN, dmJamb ) );
if ( dmGl > 0.01 ) { vec3 fnv = normalize( vNormal ), q = vDmLP * 0.42, wb = vec3( 0.0 ), tl = dmR3( vec3( dmPane * 97.0, dmId.x, dmId.y ) ) - 0.5; if ( uDmDet > 0.0 && dmFar < 1.0 ) wb = ( vec3( dmCN( q + 3.1 ), dmCN( q + 11.7 ), dmCN( q.zxy + 5.5 ) ) - 0.5 ) * uDmDet;
  normal = normalize( mix( normal, fnv + ( 0.05 * wb + 0.03 * tl ) * ( 1.0 - 0.8 * dmFar ), dmGl ) );
#ifdef DM_WX
  /* water running down the panes */
  { float fw = length( fwidth( vDmLP ) ), k = uDmWx.x * uDmDet * ( 1.0 - smoothstep( 0.02, 0.07, fw ) ); if ( k > 0.0 ) { float al = dot( vDmLP, vec3( dmLN.z, 0.0, - dmLN.x ) ), x = al * 9.0 + 0.5 * dmSN( vec2( al * 3.0, vDmLP.y * 1.7 ) ), i = floor( x ), r = dmR1( vec2( i, dmId.y ) ), y = vDmLP.y * ( 0.7 + r ) + uDmWnd.x * ( 0.5 + 1.6 * r ) + r * 17.0, on = step( 0.45, dmR1( vec2( i, floor( y ) ) ) ), f = fract( y ), b = fract( x ) - 0.5; normal = normalize( normal + normalize( cross( normalize( vDmUp ), fnv ) ) * ( b * 1.3 * smoothstep( 0.42, 0.2, abs( b ) ) * smoothstep( 0.0, 0.05, f ) * ( 1.0 - f ) * on * k * dmGl ) ); } }
#endif
 }   /* the sheet is a little uneven, and each pane sits in its frame at its own slight tilt */
`;
const FAC_OUT = `
outgoingLight -= totalEmissiveRadiance * dmJamb * 0.72;
if ( dmGl > 0.01 ) {
  vec3 gN = normalize( vNormal ), gU = normalize( vDmUp ), gT = normalize( cross( gU, gN ) ), gV = normalize( vViewPosition ); float cv = max( dot( gV, gN ), 0.02 );
  vec3 amb = vec3( 0.0 ), sun = vec3( 0.0 ), sl = vec3( 0.0, 1.0, 0.0 );
  #if NUM_HEMI_LIGHTS > 0
  amb = getHemisphereLightIrradiance( hemisphereLights[ 0 ], gN ) * RECIPROCAL_PI;
  #endif
  #if defined( USE_ENVMAP ) && defined( ENVMAP_TYPE_CUBE_UV )
  { vec3 a0 = iblIrradiance * RECIPROCAL_PI;   /* what a wall in the shade really gets; at the reduced level the lookups three has already made are used again */
  if ( uDmDet > 0.0 ) a0 = mix( a0, textureCubeUV( envMap, envMapRotation * inverseTransformDirection( normalize( gN + gU * 0.3 ), viewMatrix ), 1.0 ).rgb * envMapIntensity, uDmDet ); amb += a0; }
  #endif
  #if NUM_DIR_LIGHTS > 0
  sun = directionalLights[ 0 ].color * RECIPROCAL_PI; sl = directionalLights[ 0 ].direction; sl = vec3( dot( sl, gT ), dot( sl, gU ), dot( sl, gN ) );
  #endif
  float glow = emissive.r, coat = dmCoat;
  vec3 tint = dmMean / max( max( dmMean.r, max( dmMean.g, dmMean.b ) ), 0.02 ); tint = mix( vec3( 1.0 ), tint, 0.45 );
  /* the mirrored city: down into the street, a row of houses across it, a taller row behind, or the sky */
  vec3 rv = reflect( - gV, normal ), rl = vec3( dot( rv, gT ), dot( rv, gU ), max( dot( rv, gN ), 0.03 ) ); float hy = max( vDmLP.y - ${PLAT.toFixed(1)}, 0.5 ), al = dot( vDmLP, vec3( dmLN.z, 0.0, - dmLN.x ) ), dist = length( vViewPosition ) / dmMpu, px = length( fwidth( vViewPosition ) ) / length( vViewPosition ) * 0.7 / max( cv, 0.2 );
  float t1 = 23.0 / rl.z, t2 = 105.0 / rl.z, backlit = max( - sl.z, 0.0 ); vec3 refl;
  #if defined( USE_ENVMAP ) && defined( ENVMAP_TYPE_CUBE_UV )
  refl = radiance / max( envMapIntensity, 0.01 ); if ( uDmDet > 0.0 ) refl = mix( refl, textureCubeUV( envMap, envMapRotation * inverseTransformDirection( rv, viewMatrix ), 0.0 ).rgb, uDmDet );
  #else
  refl = amb * 2.0;
  #endif
  /* without the houses: their mean colour, thinning out towards the height of the roofs, over the sky */
  vec3 rs = refl; if ( uDmDet < 1.0 ) rs = mix( refl, amb * 0.36 + sun * backlit * 0.22 + glow * vec3( 0.017, 0.013, 0.009 ), ( 1.0 - smoothstep( 6.0, 44.0, hy + rl.y * t1 ) ) * 0.93 );
  if ( uDmDet > 0.0 ) { vec3 hz = mix( refl, amb * 1.6, 0.5 ), g1 = vec3( 0.12 ) * glow; float y2 = hy + rl.y * t2, y1 = hy + rl.y * t1, tg = rl.y < -0.001 ? hy / - rl.y : 1e6;
    if ( y2 < 150.0 && y2 > 0.0 ) { vec4 r2 = dmRow( al + rl.x * t2, y2, px * ( dist + t2 ), dmId.z + 5.0, 125.0, amb, sun * backlit, g1 ); refl = mix( refl, mix( r2.rgb, hz, 0.35 ), r2.a ); }
    if ( y1 < 50.0 ) { if ( tg < t1 ) refl = vec3( 0.1, 0.1, 0.105 ) * ( amb + sun * 0.3 * max( sl.y, 0.0 ) ) * ( 1.0 + 1.4 * step( 0.55, abs( tg * rl.z / 23.0 - 0.5 ) * 2.0 ) ); else { vec4 r1 = dmRow( al + rl.x * t1, y1, px * ( dist + t1 ), dmId.z, 48.0, amb, sun * backlit, g1 ); refl = mix( refl, r1.rgb, r1.a ); } } } refl = mix( rs, refl, uDmDet );
#ifdef SHADOWMAP_TYPE_PCF
  if ( dmGl > 0.05 && uDmDet > 0.0 ) { vec4 sr = dmSSR( - vViewPosition, normalize( mix( rv, reflect( - gV, gN ), 0.5 * dmFar ) ), gN, 0.03 ); refl = mix( refl, sr.rgb, sr.a ); }   /* ULTRA: what really stands across the street */
#endif
  /* the room: one or two bays wide */
  vec3 raw = totalEmissiveRadiance, inn = amb * 0.15 + raw;
  float sh = sl.z > 0.02 ? clamp( dmLum( reflectedLight.directDiffuse ) / max( dmLum( sun ) * sl.z * dmLum( diffuseColor.rgb ) * ( 1.0 - metalnessFactor ), 1e-4 ), 0.0, 1.0 ) * smoothstep( 0.02, 0.1, sl.z ) : 0.0;   /* how much sun reaches the pane (its shadows, clouds) */
  if ( dmFarR < 1.0 && uDmDet > 0.0 ) {
    vec3 pr = dmR3( vec3( floor( dmId.x * 0.5 ), dmId.yz ) ); float two = step( 0.5, pr.x ), rid = mix( dmId.x, floor( dmId.x * 0.5 ) + 0.5, two ), W = 3.0 + 3.0 * two; vec3 rh = dmR3( vec3( rid * 2.0, dmId.y, dmId.z + 5.0 ) );
    vec2 rp = vec2( ( dmTuv.x + two * mod( dmId.x, 2.0 ) ) * 3.0, dmTuv.y * 3.0 ); vec3 rd = vec3( - dot( gV, gT ), - dot( gV, gU ), cv ), te = textureLod( emissiveMap, ( floor( vMapUv * 8.0 ) + 0.5 ) / 8.0, log2( float( textureSize( map, 0 ).x ) / 8.0 ) ).rgb * emissive;
    float tel = dmLum( te ), on = tel > 0.004 ? smoothstep( 0.35, 0.8, dmLum( raw ) / ( tel * 1.2 ) ) : 0.0;
    /* lit rooms: warm lamps, office tubes, a few in between, brighter and darker ones; the mean of all rooms stays what the atlas gives */
    vec3 hue = rh.z < 0.5 ? vec3( 1.06, 0.98, 0.82 ) : rh.z < 0.72 ? vec3( 1.16, 0.9, 0.56 ) : rh.z < 0.93 ? vec3( 0.86, 1.03, 1.22 ) : vec3( 0.62, 1.0, 1.7 ); vec3 lamp = raw * on * hue * ( 0.5 + 1.0 * rh.y );
    if ( glow < 0.05 ) lamp = vec3( 1.0, 0.93, 0.8 ) * 0.3 * step( 0.8, rh.x );   /* by day a fifth of the rooms have the light on */
    dmRw = max( dmTf * 3.0, 0.004 ); vec3 room = dmRoomAt( rp, rd, W, rh, rid, amb * 1.25, sun * sl.z * sh * 0.8, sl, lamp );
    /* blinds: some rooms have them half down, some panes their own shade closed (and every unlit pane of a lit storey does) */
    float sd = step( 0.8, dmPane ), bh = pr.y < 0.36 ? 2.7 - 1.9 * pr.z : 9.0, bl = max( sd, smoothstep( bh - 0.5 * dmRw, bh + 0.5 * dmRw, rp.y - rd.y * 0.1 ) ); if ( tel > 0.004 ) bl = max( bl * on, 1.0 - on );
    float sf = 1.0 - smoothstep( 0.15, 0.45, fwidth( rp.y ) * 11.0 ), slat = mix( 0.8, 0.62 + 0.38 * smoothstep( 0.1, 0.5, abs( fract( rp.y * 11.0 ) - 0.5 ) * 2.0 ), sf );
    room = mix( room, vec3( 0.44, 0.42, 0.38 ) * slat * ( amb * 0.55 + sun * sl.z * sh * 0.5 ) + ( te * 0.3 + raw * on * hue * ( 0.8 + 0.4 * rh.y ) ) * slat, bl );
    inn = mix( inn, room, ( 1.0 - dmFarR ) * uDmDet ); }
  /* the sun in the glass: every pane sits at its own slight tilt, so the flash breaks up into panes that catch it and panes that do not. Far away, where panes are finer than a pixel, blocks of 2, 4, 8 ..
     storeys (at least three pixels wide, blended from size to size) sparkle in their place */
  vec3 glint = vec3( 0.0 );
  if ( sh > 0.0 ) { vec3 vl = vec3( dot( gV, gT ), dot( gV, gU ), cv ), hv = normalize( vl + sl ); vec2 sp = hv.xy / max( hv.z, 0.05 );
    if ( dot( sp, sp ) < 0.25 ) { vec3 nl = vec3( dot( normal, gT ), dot( normal, gU ), max( dot( normal, gN ), 0.1 ) ); vec2 d1 = sp - nl.xy / nl.z - ( dmR3( vec3( dmPane * 97.0, dmId.xy + 3.0 ) ).xy - 0.5 ) * 0.15; float g = 1.0 / ( 1.0 + 420.0 * dot( d1, d1 ) ); g *= g * mix( 1.6, 4.5, smoothstep( 25.0, 110.0, dist ) );
      if ( dmFar > 0.0 ) { float l = max( log2( dmTf * 3.0 ), 0.0 ), l0 = floor( l ), e0 = exp2( l0 ); vec2 ca = floor( dmId.xy / e0 ), cb = floor( dmId.xy / ( e0 * 2.0 ) ), da = sp - ( dmR3( vec3( ca, l0 + dmId.z ) ).xy - 0.5 ) * 0.17, db = sp - ( dmR3( vec3( cb, l0 + 1.0 + dmId.z ) ).xy - 0.5 ) * 0.17;
        vec2 k = 1.0 / ( 1.0 + 260.0 * vec2( dot( da, da ), dot( db, db ) ) ); k *= k; g = mix( g, mix( k.x, k.y, l - l0 ) * 4.0, dmFar ); }
      float fh = 0.3 + 0.7 * pow( 1.0 - max( dot( vl, hv ), 0.0 ), 4.0 ); glint = min( sun * sh * g * ( 1.0 - smoothstep( 0.1, 0.25, dot( sp, sp ) ) ) * fh * 5.0, vec3( mix( 2.4, 5.2, smoothstep( 25.0, 110.0, dist ) ) ) ); } }
  float F = mix( 0.13, 0.4, coat ); F = F + ( 1.0 - F ) * pow( 1.0 - cv, 4.0 ); vec3 rt = mix( vec3( 1.0 ), tint, coat * 0.7 );
  outgoingLight = mix( outgoingLight, inn * tint * ( 1.0 - F ) + refl * rt * F * 0.95 + glint, dmGl ); }
`;
export function facadeFx(mat) {
  if (LO || !mat || mat.userData.dmFacade) return mat; mat.userData.dmFacade = true;
  const prev = mat.onBeforeCompile;
  mat.onBeforeCompile = (sh, r) => {
    if (prev) prev.call(mat, sh, r);
    ssrUniforms(sh); sh.uniforms.uDmGlass = SURF.glass; sh.uniforms.uDmDet = SURF.det; sh.uniforms.uDmWx = WXU; sh.uniforms.uDmWnd = WIND.w;
    sh.vertexShader = sh.vertexShader.replace('#include <common>', '#include <common>\nvarying vec3 vDmLP, vDmLN, vDmUp; uniform vec4 uDmWnd;').replace('#include <project_vertex>', '\n#ifdef USE_MAP\nif ( uv.x > 0.875 && uv.y < 0.125 ) { float w = 1.0 - uv.y * 8.0, p = position.x * 1.3 + position.z * 1.7, t = uDmWnd.x; transformed.xz += vec2( cos( p * 0.7 ), sin( p * 0.7 ) ) * ( 0.6 * sin( t * 1.9 + p ) + 0.4 * sin( t * 3.3 + p * 1.7 ) ) * 0.24 * w * w; }   /* TILE.CLOTH: torn curtains and cables swing */\n#endif\n#include <project_vertex>\n vDmLP = position; vDmLN = normal; vDmUp = ( modelViewMatrix * vec4( 0.0, 1.0, 0.0, 0.0 ) ).xyz;');
    sh.fragmentShader = sh.fragmentShader.replace('#include <common>', '#include <common>' + FAC_HEAD).replace('#include <metalnessmap_fragment>', FAC_SURF + FAC_DAY).replace('#include <normal_fragment_maps>', FAC_NRM).replace('#include <opaque_fragment>', FAC_OUT + '#include <opaque_fragment>\n#ifdef SHADOWMAP_TYPE_PCF\ngl_FragColor.a = 1.0 - 0.85 * dmGl;\n#endif');
  };
  const pk = mat.customProgramCacheKey ? mat.customProgramCacheKey.bind(mat) : null;
  mat.customProgramCacheKey = () => (pk ? pk() : '') + '|dm-facade-9';
  mat.needsUpdate = true; return mat;
}

/* ------------------------------------------------------------------ streets ------------------------------------------------------------------ */
/* City ground quads say what they are by their colour (city.js): asphalt, paint on it, light grey paving. The street grid is known (80 m apart, 14 m wide, crossings at 40 + 80 n). */
const STR_VERT = `
 vDmLP = position; vDmUp = ( modelViewMatrix * vec4( 0.0, 1.0, 0.0, 0.0 ) ).xyz; vDmEx = ( modelViewMatrix * vec4( 1.0, 0.0, 0.0, 0.0 ) ).xyz;
 { vec3 c = color; float mx = max( c.r, max( c.g, c.b ) ), mn = min( c.r, min( c.g, c.b ) ); vDmSf = distance( c, ${C3(0x4b4b4d)} ) < 0.004 ? 1.0 : distance( c, ${C3(0x56575b)} ) < 0.004 ? 4.0 : ( distance( c, ${C3(0xe8e4d0)} ) < 0.01 || distance( c, ${C3(0xe0b020)} ) < 0.01 ) ? 2.0 : mx - mn < 0.09 && mn > 0.1 ? 3.0 : 0.0; }
`;
const STR_HEAD = `
varying vec3 vDmLP, vDmUp, vDmEx; varying float vDmSf; uniform float uDmWet, uDmDet, uDmRn;
#ifdef DM_WX
uniform vec4 uDmWx; uniform vec4 uDmWnd;
#endif
#ifdef DM_NL
uniform vec4 uDmNLr;
#endif
` + LIB + SSR_GLSL + `
#ifdef DM_NL
uniform vec4 uDmLp[ 14 ];
/* lamps mirrored in the street. P: the point on the ground, r: the mirrored ray (x, up, z), film: 1 rough wet stone (a long broken streak toward the viewer) .. 0 a puddle (the lamp itself, trembling) */
vec3 dmLamps( vec3 P, vec3 r, float film, float fw ) { float rh = max( length( r.xz ), 1e-4 ), s = r.y / rh; vec2 u = r.xz / rh; vec3 o = vec3( 0.0 );
  float br = mix( 0.6, 0.12 + 1.15 * smoothstep( 0.34, 0.7, 0.62 * dmSN( P.xz * 2.3 ) + 0.38 * dmSN( P.xz * 7.0 + 13.0 ) ), 1.0 - smoothstep( 0.08, 0.5, fw ) );
  for ( int i = 0; i < 14; i ++ ) { vec4 L = uDmLp[ i ]; if ( L.w < 0.5 ) continue; vec2 d = L.xz - P.xz; float a = dot( d, u ); if ( a < 0.4 ) continue; float w = mix( 0.14 + 0.006 * a, 0.2 + 0.024 * a, film ), c = ( d.x * u.y - d.y * u.x ) / w; if ( abs( c ) > 2.6 ) continue;
    float v = log2( max( a * s, 0.01 ) / max( L.y - P.y, 0.5 ) ) / mix( 0.2, 1.15, film ), k = floor( L.w ); vec3 col = k < 1.5 ? vec3( 1.0, 0.74, 0.42 ) : k < 2.5 ? vec3( 1.0, 0.07, 0.03 ) : k < 3.5 ? vec3( 1.0, 0.5, 0.05 ) : vec3( 0.06, 0.95, 0.5 );
    o += col * ( exp( - c * c - v * v ) * fract( L.w ) * ( k < 1.5 ? 1.0 : 0.8 ) ); }
  return min( o * mix( 3.2, 3.4 * br, film ), vec3( 4.0 ) ); }
#endif
#ifdef DM_WX
/* rings of raindrops on standing water: slope of the surface at p (metres); three sizes of cell, each drop at its own place and moment */
vec2 dmDrops( vec2 p, float t, float n ) { vec2 s = vec2( 0.0 ); for ( int j = 0; j < 3; j ++ ) { float cs = 0.34 + 0.13 * float( j ); vec2 g = p / cs + float( j ) * 17.3, c = floor( g ); float r0 = dmR1( c + 3.0 ), tt = t * ( 1.5 + 0.7 * r0 ) + r0 * 9.0, k = fract( tt ), e = floor( tt ); vec3 h = dmR3( vec3( c, mod( e, 613.0 ) ) ); if ( h.z > n ) continue;
    vec2 d = ( fract( g ) - 0.5 - ( h.xy - 0.5 ) * 0.4 ); float l = length( d ), q = l - 0.46 * k, w = 0.055; s += d / max( l, 0.02 ) * ( q / w ) * exp( - q * q / ( w * w ) ) * ( 1.0 - k ) * smoothstep( 0.5, 0.4, l ); } return s; }
#endif
`;
const STR_COL = `#include <color_fragment>
float dmPud = 0.0, dmDamp = 0.0, dmPol = 0.0; int dmCls = int( vDmSf + 0.5 ); vec2 dmQ = mod( vDmLP.xz, 80.0 ) - 40.0; float dmFwp = length( fwidth( vDmLP.xz ) );
if ( dmCls > 0 ) {
  vec2 p = vDmLP.xz, aq = abs( dmQ ); float n1 = dmSN( p * 0.11 + 3.1 ), n2 = mix( 0.5, dmSN( p * 0.55 + 7.7 ), 1.0 - smoothstep( 0.4, 1.4, dmFwp ) ), n3 = mix( 0.5, dmSN( p * 2.6 ), 1.0 - smoothstep( 0.1, 0.35, dmFwp ) ), low = dmLow( aq );
  bool rx = aq.x < DM_RW + 0.05, rz = aq.y < DM_RW + 0.05, road = ( dmCls == 1 || dmCls == 2 ) && ( rx || rz );
  if ( dmCls != 3 ) {
    float l = rx && ! rz ? dmQ.x : dmQ.y, a = rx && ! rz ? p.y : p.x, ln = rx && ! rz ? 0.0 : 1.0; bool lane = road && rx != rz;
    vec3 asph = dmCls == 2 ? ${C3(0x4b4b4d)} * ( diffuseColor.rgb / max( vColor.rgb, vec3( 0.01 ) ) ) : diffuseColor.rgb; float m = 0.86 + 0.5 * n1 + 0.3 * n2 + 0.24 * ( n3 - 0.5 );
    /* mended places: rectangles of newer (darker) or older asphalt with a sealed edge */
    { vec2 g = vec2( a / 9.0, ( l + DM_RW ) / 3.5 ), c = floor( g ), f = ( g - c ) * vec2( 9.0, 3.5 ); vec3 h = dmR3( vec3( c, 3.0 + ln * 5.0 + floor( ( rx && ! rz ? p.x : p.y ) / 80.0 ) ) );
      if ( road && h.x < 0.26 ) { vec2 sz = vec2( 1.5 + 6.0 * h.y, 1.1 + 2.2 * h.z ), o = vec2( ( 9.0 - sz.x ) * h.z, ( 3.5 - sz.y ) * h.y ), d2 = min( f - o, o + sz - f ); float d = min( d2.x, d2.y ), w = max( dmFwp, 0.03 );
        m *= mix( 1.0, h.y < 0.6 ? 0.6 : 1.36, smoothstep( 0.0, w, d ) ); m *= 1.0 - 0.45 * ( 1.0 - smoothstep( 0.02, 0.06 + w, abs( d ) ) ) * ( 1.0 - smoothstep( 0.1, 0.4, dmFwp ) ); } }
    /* two worn, dark tracks in each lane, a drip line between them */
    if ( lane ) { float s = abs( l ) - 2.5, tr = exp( - pow( ( abs( s ) - 0.82 ) * 2.6, 2.0 ) ); m *= 1.0 - 0.24 * tr * ( 0.6 + 0.8 * n1 ); dmPol = 0.3 * tr; m *= 1.0 - 0.28 * exp( - s * s * 9.0 ) * smoothstep( 0.45, 0.75, dmSN( vec2( a * 0.7, ln + floor( l ) ) ) ); m *= 1.0 - 0.3 * smoothstep( 5.6, 7.0, abs( l ) ) * ( 0.5 + n2 ); }
    /* cracks: thin wandering lines in some places */
    { float fd = 1.0 - smoothstep( 0.025, 0.11, dmFwp ); fd *= uDmDet; if ( fd > 0.0 ) { vec2 q = p + 1.4 * ( vec2( dmSN( p * 0.7 ), dmSN( p * 0.7 + 31.0 ) ) - 0.5 ) + 0.16 * vec2( dmSN( p * 5.0 ), dmSN( p * 5.0 + 9.0 ) );
        float c1 = abs( dmSN( q * 0.42 + 11.0 ) - 0.5 ), c2 = abs( dmSN( q * 1.1 + 47.0 ) - 0.5 ), in1 = smoothstep( 0.4, 0.62, n1 ), in2 = smoothstep( 0.6, 0.75, dmSN( p * 0.16 + 90.0 ) ); float w = 0.006 + dmFwp * 0.35;
        m *= 1.0 - fd * 0.62 * max( in1 * ( 1.0 - smoothstep( w * 0.5, w * 1.6, c1 ) ), in2 * ( 1.0 - smoothstep( w * 0.9, w * 2.6, c2 ) ) ); } }
    asph *= m;
    if ( dmCls == 2 ) { float wo = dmPaintLeft( p, n1, n3, dmFwp ); asph = mix( asph, diffuseColor.rgb * ( 0.62 + 0.2 * n2 ), 0.22 + 0.7 * wo ); }   /* paint: traffic has rubbed it down to the stone in places */
    if ( lane ) { float i = floor( a / 26.0 ), h = dmR1( vec2( i, floor( p.x / 80.0 ) + ln * 3.0 + floor( p.y / 80.0 ) * 7.0 ) ); vec2 c = vec2( a - ( i + 0.2 + 0.6 * h ) * 26.0, l - ( h < 0.5 ? 2.5 : -2.5 ) ); float d = length( c ), w = max( dmFwp, 0.012 );
      if ( h > 0.25 && h < 0.8 && d < 0.6 ) { float inr = 1.0 - smoothstep( 0.4 - w, 0.4, d ), rim = 1.0 - smoothstep( 0.52 - w, 0.52, d ); vec2 t = abs( fract( c * 7.0 ) - 0.5 ); float tx = mix( 0.8, step( 0.18, max( t.x, t.y ) - min( t.x, t.y ) * 0.4 ), 1.0 - smoothstep( 0.02, 0.06, dmFwp ) ); asph = mix( asph, vec3( 0.045 ), rim ); asph = mix( asph, vec3( 0.085, 0.08, 0.075 ) * ( 0.55 + 0.6 * tx ), inr ); dmPol = max( dmPol, 0.55 * inr ); } }
    diffuseColor.rgb = asph;
  } else {   /* paving: joints and slabs that are not all the same grey */
    vec2 b = abs( mod( p + 40.0, 80.0 ) - 40.0 ); float sz = max( b.x, b.y ) > 30.0 ? 1.5 : 3.0; vec2 g = p / sz, f = abs( fract( g ) - 0.5 ) * sz; float d = sz * 0.5 - max( f.x, f.y ), fd = 1.0 - smoothstep( 0.1, 0.45, dmFwp / sz * 1.5 );
    diffuseColor.rgb *= ( 0.8 + 0.26 * n1 + 0.14 * n2 ) * mix( 1.0, 0.92 + 0.16 * dmR1( floor( g ) ), fd ) * ( 1.0 - 0.42 * fd * ( 1.0 - smoothstep( 0.012, 0.03 + dmFwp, d ) ) ) * ( 1.0 - 0.2 * smoothstep( 0.62, 0.8, dmSN( p * 0.8 + 60.0 ) ) );
  }
  /* rain water that has not dried yet: thin films in the gutters, in the corners of crossings and in a few hollows; damp asphalt round them */
  if ( uDmWet > 0.0 ) { float v = dmWater( p, n3, dmCls == 3 ? 0.0 : low, dmCls == 3 ? 0.81 : 0.74 /* about 6 % of the road is wet, no puddle over some 60 m2 */ ) - ( 1.0 - uDmWet ) - dmDry( uDmRn )
#ifdef DM_WX
      + 0.075 * uDmWx.y   /* rain: the hollows fill and run together */
#endif
      , w = max( 0.012, dmFwp * 0.3 );   /* the edge of a puddle is never sharper than a pixel (v rises by up to 0.4 in a metre) */
#ifdef DM_WX
    w = max( w, 0.13 * uDmWx.y ); v += 0.03 * uDmWx.y;   /* on a soaked road a puddle has no rim: the film runs into it */
#endif
       dmPud = smoothstep( 0.0, w, v ); dmDamp = smoothstep( -0.085, 0.004, v + 0.05 * ( n3 - 0.5 ) ); 
#ifdef DM_WX
    dmDamp = max( dmDamp, uDmWx.y * ( 0.86 + 0.14 * n2 ) );
#endif
    diffuseColor.rgb *= mix( 1.0, dmCls == 2 ? 0.8 : 0.5, dmDamp ) * mix( 1.0, 0.72, dmPud ); }
}
`;
const STR_DAY = `
#ifdef DM_NL
#define DM_DAYK 0.16   /* under street lamps there is no sun on the stones: without this the road was four times as bright as its colour, and sandy */
#define DM_DAYT vec3( 0.93, 1.0, 1.1 )
#else
#define DM_DAYK 1.0
#define DM_DAYT vec3( 1.0 )
#endif
#ifdef SHADOWMAP_TYPE_PCF
/* ULTRA, DAYLIGHT: a dry road is mid grey and warm; near by it is made of stones in tar */
if ( dmCls > 0 && uUlD.y > 0.0 ) { float dry = 1.0 - max( 0.8 * dmDamp, dmPud ), w = 1.0 - smoothstep( 0.006, 0.03, dmFwp ), w2 = 1.0 - smoothstep( 0.04, 0.16, dmFwp ); vec2 p = vDmLP.xz; float s1 = mix( 0.5, dmSN( p * 62.0 ), w ), s2 = mix( 0.5, dmSN( p * 17.0 + 5.0 ), w2 ), big = dmSN( p * 0.045 + 21.0 );
  if ( dmCls != 3 ) { float paint = dmCls == 2 ? 0.0 : 1.0; vec3 c = diffuseColor.rgb * mix( 1.15, 2.15, paint ) * vec3( 1.05, 1.0, 0.93 ) + 0.012 * paint; c *= 0.86 + 0.3 * big; c *= 1.0 + paint * ( 0.95 * ( s1 - 0.5 ) + 0.4 * ( s2 - 0.5 ) ); diffuseColor.rgb = mix( diffuseColor.rgb, c * DM_DAYT, mix( DM_DAYK, 1.0, 0.35 ) * uUlD.y * ( 0.45 + 0.55 * dry ) ); }
  else diffuseColor.rgb = mix( diffuseColor.rgb, diffuseColor.rgb * vec3( 1.27, 1.21, 1.11 ) * ( 0.88 + 0.26 * big ) * ( 1.0 + 0.35 * ( s1 - 0.5 ) + 0.3 * ( s2 - 0.5 ) ), uUlD.y * ( 0.45 + 0.55 * dry ) ); }
#else
if ( dmCls > 0 && uUlD.y > 0.0 ) diffuseColor.rgb *= mix( vec3( 1.0 ), dmCls == 3 ? vec3( 1.2, 1.15, 1.06 ) : dmCls == 2 ? vec3( 1.15 ) : vec3( 1.95, 1.86, 1.73 ), DM_DAYK * uUlD.y * ( 1.0 - 0.55 * max( 0.8 * dmDamp, dmPud ) ) );
#endif
`;
const STR_ROUGH = `#include <roughnessmap_fragment>
roughnessFactor = mix( roughnessFactor, 0.52, max( dmPol, dmDamp * 0.85 ) ); 
#ifdef DM_WX
roughnessFactor = mix( roughnessFactor, 0.27, uDmWx.y * dmDamp );
#endif
roughnessFactor = mix( roughnessFactor, 0.05, dmPud );
`;
const STR_NRM = `
#ifdef DM_WX
normal = normalize( mix( normal, normalize( vDmUp ), 0.72 * uDmWx.y * dmDamp ) );   /* the film fills the grain */
#endif
if ( dmPud > 0.0 ) { float k = 1.0 - smoothstep( 0.03, 0.2, dmFwp ); vec2 q = vDmLP.xz * 3.1; vec2 e = k > 0.0 ? ( vec2( dmSN( q ), dmSN( q + 27.0 ) ) - 0.5 ) * 0.022 * k : vec2( 0.0 ); vec3 up = normalize( vDmUp ), ex = normalize( vDmEx );
#ifdef DM_WX
  { float kr = uDmWx.x * uDmDet * ( 1.0 - smoothstep( 0.018, 0.06, dmFwp ) ); if ( kr > 0.0 ) e += 0.16 * kr * dmDrops( vDmLP.xz, uDmWnd.x, 0.25 + 0.7 * uDmWx.x ); e += ( vec2( dmSN( vDmLP.xz * 7.0 + uDmWnd.x * 2.0 ), dmSN( vDmLP.xz * 7.0 - uDmWnd.x * 2.0 + 40.0 ) ) - 0.5 ) * 0.05 * uDmWx.x * ( 1.0 - smoothstep( 0.02, 0.1, dmFwp ) ); }
  e *= mix( 1.0, clamp( 3.5 * dot( normalize( vViewPosition ), normalize( vDmUp ) ), 0.12, 1.0 ), uDmWx.y );   /* seen flat, the ripples hide each other: the mirror stays whole */
#endif
  normal = normalize( mix( normal, up + ex * e.x + cross( ex, up ) * e.y, dmPud ) ); }
#include <clearcoat_normal_fragment_begin>`;
const STR_OUT = `
if ( uDmDet > 0.0 && ( dmPud > 0.0 || dmDamp > 0.01 ) ) {
  vec3 gU = normalize( vDmUp ), gX = normalize( vDmEx ), gZ = cross( gX, gU ), gV = normalize( vViewPosition ); float cv = max( dot( gV, gU ), 0.02 ), mpu = length( vDmUp );
  vec3 amb = vec3( 0.0 ), sun = vec3( 0.0 ), sl = vec3( 0.0, 1.0, 0.0 );
  #if NUM_HEMI_LIGHTS > 0
  amb = getHemisphereLightIrradiance( hemisphereLights[ 0 ], gX ) * RECIPROCAL_PI;
  #endif
  #if defined( USE_ENVMAP ) && defined( ENVMAP_TYPE_CUBE_UV )
  amb += textureCubeUV( envMap, envMapRotation * inverseTransformDirection( normalize( gU + gX ), viewMatrix ), 1.0 ).rgb * envMapIntensity;
  #endif
  #if NUM_DIR_LIGHTS > 0
  sun = directionalLights[ 0 ].color * RECIPROCAL_PI; sl = directionalLights[ 0 ].direction; sl = vec3( dot( sl, gX ), dot( sl, gU ), dot( sl, gZ ) );
  #endif
  float nk = dmPud, fk = 0.0;
#ifdef DM_WX
  fk = uDmWx.y * dmDamp;
  /* a film of water has a skin of its own, smooth and slightly wavy. The grain of the road under it must not bend the mirrored ray pixel by pixel (at a flat angle that cut every reflection into blocks); what the grain does is blur, along the line of sight most of all: the streaks below */
  vec2 fe = ( vec2( dmSN( vDmLP.xz * 0.8 + 3.0 ), dmSN( vDmLP.xz * 0.8 + 61.0 ) ) - 0.5 ) * 0.014; { float k = 1.0 - smoothstep( 0.04, 0.2, dmFwp ); if ( k > 0.0 ) fe += ( vec2( dmSN( vDmLP.xz * 3.7 ), dmSN( vDmLP.xz * 3.7 + 27.0 ) ) - 0.5 ) * 0.022 * k; } fe *= clamp( 3.0 * cv, 0.08, 1.0 );
  vec3 nn = normalize( mix( gU, normal, nk ) ); nn = normalize( mix( nn, normalize( gU + gX * fe.x + gZ * fe.y ), fk * ( 1.0 - dmPud ) ) );
#else
  vec3 nn = normalize( mix( gU, normal, nk ) );
#endif
  vec3 rv = reflect( - gV, nn ), rl = vec3( dot( rv, gX ), max( dot( rv, gU ), 0.01 ), dot( rv, gZ ) ), refl;
  #if defined( USE_ENVMAP ) && defined( ENVMAP_TYPE_CUBE_UV )
  refl = textureCubeUV( envMap, envMapRotation * inverseTransformDirection( rv, viewMatrix ), 0.4 * fk * ( 1.0 - dmPud ) ).rgb;
  #else
  refl = amb * 1.6;
  #endif
  #ifdef DM_NL
  vec3 glow = vec3( 0.95 );
  #else
  vec3 glow = vec3( 0.0 );
  #endif
  { /* the houses along this street: walls 13 m from its middle, gaps at the side streets */
    vec2 r = rl.xz, sg = sign( r + 1e-5 ), q = dmQ, ar = max( abs( r ), vec2( 1e-3 ) ), tt = ( 13.0 - q * sg ) / ar; float dist = length( vViewPosition ) / mpu, px = length( fwidth( vViewPosition ) ) / length( vViewPosition ) * 0.7; glow *= 1.0 - 0.6 * smoothstep( 16.0, 60.0, dist ) * ( 1.0 - dmPud );   /* far off the lit windows run together: a dark sheen, not a pale fog over the road */
    vec2 cr = abs( mod( vDmLP.zx + r.yx * tt + 40.0, 80.0 ) - 40.0 ); bool ox = abs( q.x ) < 13.0 && cr.x < 27.5, oz = abs( q.y ) < 13.0 && cr.y < 27.5; if ( ox && oz ) { ox = tt.x < tt.y; oz = ! ox; }
    if ( ox || oz ) { float t = ox ? tt.x : tt.y, s = ox ? vDmLP.z + r.y * t : vDmLP.x + r.x * t, y = rl.y * t, face = max( ox ? - sg.x * sl.x : - sg.y * sl.z, 0.0 ); float bl = fk * ( 1.0 - 0.8 * dmPud ), so = ( 0.35 + 0.035 * t ) * bl; vec4 h = dmRow( s - so, y, px * ( dist + t ) + ( 0.25 + 0.045 * t ) * bl, floor( ( ox ? vDmLP.x : vDmLP.z ) / 80.0 ) * 2.0 + ( ox ? sg.x * 0.5 : sg.y * 0.5 + 40.0 ), 62.0, amb * 1.3, sun * face, glow );
#ifdef DM_WX
      if ( bl > 0.02 ) { vec4 h2 = dmRow( s + so, y * 1.06, px * ( dist + t ) + ( 0.25 + 0.045 * t ) * bl, floor( ( ox ? vDmLP.x : vDmLP.z ) / 80.0 ) * 2.0 + ( ox ? sg.x * 0.5 : sg.y * 0.5 + 40.0 ), 62.0, amb * 1.3, sun * face, glow ), h3 = dmRow( s + 0.2 * so, y * 0.94, px * ( dist + t ) + ( 0.25 + 0.045 * t ) * bl, floor( ( ox ? vDmLP.x : vDmLP.z ) / 80.0 ) * 2.0 + ( ox ? sg.x * 0.5 : sg.y * 0.5 + 40.0 ), 62.0, amb * 1.3, sun * face, glow ); h = vec4( h.rgb * h.a + h2.rgb * h2.a + h3.rgb * h3.a, h.a + h2.a + h3.a ); h.rgb /= max( h.a, 1e-3 ); h.a /= 3.0; }   /* the edges of the mirrored houses are blurred too */
#endif
      refl = mix( refl, h.rgb, h.a ); } }
  float F = 0.05 + 0.95 * pow( 1.0 - cv, 3.6 );
  vec3 lampR = vec3( 0.0 );
  #ifdef DM_NL
  { vec3 lv = reflect( - gV, normalize( mix( gU, nn, 0.4 ) ) ); lampR = dmLamps( vDmLP, vec3( dot( lv, gX ), max( dot( lv, gU ), 0.004 ), dot( lv, gZ ) ), 1.0 - dmPud, dmFwp ); }   /* the heads of the lamps and the lit signals themselves (js/nightlight.js), each its own streak */
  #endif
#ifdef DM_WX
  F += 0.07 * fk; outgoingLight -= totalEmissiveRadiance * 0.74 * fk;   /* wet asphalt gives a lamp's light back as a mirror, not as a grey glow: long broken streaks toward the viewer */
  #endif
#ifdef SHADOWMAP_TYPE_PCF
  /* ULTRA: what really stands there. Wet stone without a puddle smears it along the line of sight: each pixel looks through its own tilt of the film, and the temporal filter makes a streak of them */
  { float sm = 1.0 - dmPud; vec3 sn = nn; if ( sm > 0.0 ) { float a = dmIgn( gl_FragCoord.xy + 17.0 ) - 0.5, b = dmIgn( gl_FragCoord.yx + 71.0 ) - 0.5; vec3 vh = normalize( gV - gU * dot( gV, gU ) ); sn = normalize( mix( nn, normal, 0.12 * sm ) + ( vh * a * 0.16 + cross( gU, vh ) * b * 0.035 ) * sm * clamp( 3.0 * cv, 0.15, 1.0 ) ); }
    vec3 sv = reflect( - gV, sn ); sv += gU * max( 0.01 - dot( sv, gU ), 0.0 ); vec4 sr = dmSSR( - vViewPosition + gU * 0.01 * mpu, normalize( sv ), gU, 0.25 * sm ); refl = mix( refl, sr.rgb, sr.a ); lampR *= 1.0 - sr.a * ( 1.0 - smoothstep( 10.0, 28.0, dmSrD / mpu ) ); /* lamp heads are too small for the ray and keep their own streaks, unless something stands close by */ F = mix( F, min( F * 1.25, 1.0 ), sr.a ); }
#endif
  outgoingLight = mix( outgoingLight, outgoingLight * 0.45 + ( refl + lampR ) * F + reflectedLight.directSpecular, dmPud * uDmDet );
  outgoingLight += ( refl * ( 0.22 + 0.5 * fk ) + lampR * ( 0.05 + 0.4 * fk ) ) * F * uDmDet * dmDamp * ( 1.0 - dmPud );
}
#if defined( DM_WX ) && ! defined( DM_NL )
outgoingLight = mix( outgoingLight, dmLum( outgoingLight ) * vec3( 0.97, 1.0, 1.06 ), 0.55 * uDmWx.z * dmDamp );   /* under a grey sky a wet road is grey, not the blue of a shadow on a clear day */
#endif
`;
export function streetFx(mat) {
  if (LO || !mat || mat.userData.dmStreet) return mat; mat.userData.dmStreet = true;
  const prev = mat.onBeforeCompile;
  mat.onBeforeCompile = (sh, r) => {
    if (prev) prev.call(mat, sh, r);
    ssrUniforms(sh); sh.uniforms.uDmLp = NL_U.uDmLp; sh.uniforms.uDmWet = SURF.wet; sh.uniforms.uDmRn = SURF.rain; sh.uniforms.uDmDet = SURF.det; sh.uniforms.uDmWx = WXU; sh.uniforms.uDmWnd = WIND.w;
    sh.vertexShader = sh.vertexShader.replace('#include <common>', '#include <common>\nvarying vec3 vDmLP, vDmUp, vDmEx; varying float vDmSf;').replace('#include <project_vertex>', '#include <project_vertex>' + STR_VERT);
    sh.fragmentShader = sh.fragmentShader.replace('#include <common>', '#include <common>' + STR_HEAD).replace('#include <color_fragment>', STR_COL + STR_DAY).replace('#include <roughnessmap_fragment>', STR_ROUGH).replace('#include <clearcoat_normal_fragment_begin>', STR_NRM).replace('#include <opaque_fragment>', STR_OUT + '#include <opaque_fragment>\n#ifdef SHADOWMAP_TYPE_PCF\ngl_FragColor.a = 1.0 - 0.6 * dmPud;\n#endif');
  };
  const pk = mat.customProgramCacheKey ? mat.customProgramCacheKey.bind(mat) : null;
  mat.customProgramCacheKey = () => (pk ? pk() : '') + '|dm-street-7';
  mat.needsUpdate = true; return mat;
}

/* the stop lines of the crossings (trafficViz.js) are quads of their own just above the road: the same wear as the paint in the ground, worn through by blending to the road below; under water where a puddle lies over them */
export function paintFx(mat) {
  if (LO || !mat || mat.userData.dmPaint) return mat; mat.userData.dmPaint = true; mat.transparent = true; mat.depthWrite = false;
  mat.onBeforeCompile = (sh) => {
    sh.uniforms.uDmWet = SURF.wet; sh.uniforms.uDmRn = SURF.rain;
    sh.vertexShader = sh.vertexShader.replace('#include <common>', '#include <common>\nvarying vec2 vDmPx;').replace('#include <project_vertex>', '#include <project_vertex>\n{ vec4 q = vec4( transformed, 1.0 );\n#ifdef USE_INSTANCING\nq = instanceMatrix * q;\n#endif\nvDmPx = ( modelMatrix * q ).xz; }');
    sh.fragmentShader = sh.fragmentShader.replace('#include <common>', '#include <common>\nvarying vec2 vDmPx; uniform float uDmWet, uDmRn;' + LIB).replace('#include <color_fragment>', `#include <color_fragment>
{ vec2 p = vDmPx; float fw = length( fwidth( p ) ), n1 = dmSN( p * 0.11 + 3.1 ), n2 = mix( 0.5, dmSN( p * 0.55 + 7.7 ), 1.0 - smoothstep( 0.4, 1.4, fw ) ), n3 = mix( 0.5, dmSN( p * 2.6 ), 1.0 - smoothstep( 0.1, 0.35, fw ) ), v = dmWater( p, n3, dmLow( abs( mod( p, 80.0 ) - 40.0 ) ), 0.74 ) - ( 1.0 - uDmWet ) - dmDry( uDmRn ) + 0.075 * uDmRn;
  diffuseColor.rgb *= ( 0.62 + 0.2 * n2 ) * mix( 1.0, 0.8, max( smoothstep( -0.085, 0.004, v ), 0.9 * uDmRn ) ); diffuseColor.a = ( 0.22 + 0.7 * dmPaintLeft( p, n1, n3, fw ) ) * ( 1.0 - 0.7 * smoothstep( 0.0, max( 0.012, fw * 0.02 ), v ) ); }`);
  };
  mat.customProgramCacheKey = () => 'dm-paint-3'; mat.needsUpdate = true; return mat;
}
