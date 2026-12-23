/* ULTRA (round 33), the part that lives inside the materials. A program knows that it is built for the Ultra level by SHADOWMAP_TYPE_PCF: the renderer's shadow type, which is part of three's program
   key and which no other level uses (js/game.js sets it when a world is built). In lower levels everything here falls out in the preprocessor.
     UL    shared uniforms (js/ultra.js writes them once per frame)
     SSR   dmSSR: a ray is followed through the LAST picture and its depths (the history of the temporal filter), so what is mirrored is what stands there: the truck, the hero, the lit windows. What the
           picture does not hold keeps the invented mirror world of js/surfaces.js
     PCSS  the sun's shadows: sharp where a thing touches the ground, softer the further away it is */
import * as THREE from 'three';
export const UL = {
  hist: { value: null },                       /* rgb: last picture (light, before bloom and grade), a: distance along its view axis */
  V: { value: new THREE.Matrix4() },            /* this frame's view space -> the last one's */
  P: { value: new THREE.Vector4(1, 1, 0, 0) },  /* the last projection: x, y scale; reach of a ray, thickness of things, both in world units */
  K: { value: new THREE.Vector4(0, 0, 1, 0) },  /* reflections on (0..1), frame number for the noise, height of the picture in pixels, highest mip */
  D: { value: new THREE.Vector4(0, 1, 1, 1) },  /* DAYLIGHT: how much of it (0 night .. 1), colour of road and roof, wear of walls, relief of near surfaces (1 = as designed) */
  S: new Float32Array(4),                       /* sun: penumbra in map widths per unit of depth (sharp map, far map), frame number, widest blur of the search in map widths */
};
{ const t = new THREE.DataTexture(new Uint8Array(4), 1, 1); t.needsUpdate = true; UL.hist.value = t; }
export const ssrUniforms = (sh) => { sh.uniforms.uUlH = UL.hist; sh.uniforms.uUlV = UL.V; sh.uniforms.uUlP = UL.P; sh.uniforms.uUlK = UL.K; sh.uniforms.uUlD = UL.D; };
export const SSR_GLSL = `
#ifdef SHADOWMAP_TYPE_PCF
uniform highp sampler2D uUlH; uniform mat4 uUlV; uniform vec4 uUlP, uUlK, uUlD;
float dmSrD = 1e9;   /* how far away the last hit was */
float dmIgn( vec2 p ) { return fract( 52.9829189 * fract( dot( p + 5.588238 * uUlK.y, vec2( 0.06711056, 0.00583715 ) ) ) ); }
/* P, D: where the ray starts and where it goes (view space), pl: the mirror's own plane (what lies in it or behind it is not a hit), blur: 0 a mirror .. 1 rough. rgb: what it meets, a: how sure */
vec4 dmSSR( vec3 P, vec3 D, vec3 pl, float blur ) {
  dmSrD = 1e9; if ( uUlK.x <= 0.0 ) return vec4( 0.0 );
  vec3 o = ( uUlV * vec4( P, 1.0 ) ).xyz, d = mat3( uUlV ) * D, pn = mat3( uUlV ) * pl; float L = uUlP.z, zo = - o.z; if ( zo <= 0.0 ) return vec4( 0.0 ); if ( d.z > 0.0 ) L = min( L, 0.9 * zo / d.z );
  vec3 e = o + d * L; float k0 = 1.0 / zo, k1 = 1.0 / max( - e.z, 1e-5 ); vec2 s0 = o.xy * uUlP.xy * k0 * 0.5 + 0.5, s1 = e.xy * uUlP.xy * k1 * 0.5 + 0.5, dl = s1 - s0;
  /* cut at the edge of the picture; at least two pixels long */
  vec2 q = max( ( vec2( 1.0 ) - s0 ) / max( dl, 1e-6 ), vec2( 0.0 ) ), r = max( s0 / max( - dl, 1e-6 ), vec2( 0.0 ) ); float cut = min( 1.0, min( dl.x > 0.0 ? q.x : r.x, dl.y > 0.0 ? q.y : r.y ) );
  if ( length( dl ) * cut * uUlK.z < 3.0 ) return vec4( 0.0 );
  const int N = 28; float n = dmIgn( gl_FragCoord.xy ), f0 = 0.0, f = 0.0, zp = zo, hit = -1.0;
  for ( int i = 0; i < N; i ++ ) { float t = ( float( i ) + 0.25 + 0.75 * n ) / float( N ); f = cut * t * ( 0.35 + 0.65 * t ); float z = 1.0 / mix( k0, k1, f ), h = textureLod( uUlH, s0 + dl * f, 0.0 ).a;
    if ( z > h * 1.002 + 0.002 * uUlP.w && z - h < max( uUlP.w, 1.6 * abs( z - zp ) ) && dot( vec3( ( ( s0 + dl * f ) * 2.0 - 1.0 ) / uUlP.xy * h, - h ) - o, pn ) > 0.01 * h + 0.3 * uUlP.w ) { hit = f; break; } f0 = f; zp = z; }
  if ( hit < 0.0 ) return vec4( 0.0 );
  float a = f0, b = hit; for ( int i = 0; i < 5; i ++ ) { float m = 0.5 * ( a + b ), z = 1.0 / mix( k0, k1, m ); if ( z > textureLod( uUlH, s0 + dl * m, 0.0 ).a * 1.001 ) b = m; else a = m; }
  vec2 uv = s0 + dl * b; float z = 1.0 / mix( k0, k1, b ), h = textureLod( uUlH, uv, 0.0 ).a; if ( abs( z - h ) > max( uUlP.w, 0.06 * h ) || h > 5e4 ) return vec4( 0.0 );
  float hd = length( vec3( ( uv * 2.0 - 1.0 ) / uUlP.xy * h, - h ) - o ), far = hd / uUlP.z; dmSrD = hd;   /* a rough surface smears more what is further away from it */
  vec2 ed = smoothstep( vec2( 0.0 ), vec2( 0.07, 0.1 ), uv ) * smoothstep( vec2( 0.0 ), vec2( 0.07, 0.03 ), 1.0 - uv );
  vec3 c = textureLod( uUlH, uv, clamp( blur * ( 1.5 + 14.0 * far ), 0.0, uUlK.w ) ).rgb; return vec4( min( c, vec3( 12.0 ) ), ed.x * ed.y * ( 1.0 - smoothstep( 0.75, 1.0, far ) ) * uUlK.x );
}
#else
uniform vec4 uUlD;   /* DAYLIGHT: the colour of road and roof is for every desktop level */
#endif
`;
/* ---- the sun's shadows: the branch of three's getShadow that belongs to SHADOWMAP_TYPE_PCF, replaced ---- */
const C = THREE.ShaderChunk;
if (!C._dmUltra) {
  C._dmUltra = true; const src = C.shadowmap_pars_fragment, a = src.indexOf('#if defined( SHADOWMAP_TYPE_PCF )'), b = a < 0 ? -1 : src.indexOf('#elif defined( SHADOWMAP_TYPE_PCF_SOFT )', a), h = src.indexOf('float getShadow( sampler2D shadowMap');
  if (b > 0 && h > 0 && h < a) {
    C.shadowmap_pars_fragment = src.slice(0, h) + `
	#if defined( SHADOWMAP_TYPE_PCF )
	uniform vec4 dmUlS; float dmPenK = 0.0;
	vec2 dmVogel( int i, float n, float a ) { float r = sqrt( ( float( i ) + 0.5 ) / n ), t = float( i ) * 2.399963 + a; return r * vec2( cos( t ), sin( t ) ); }
	#endif
	` + src.slice(h, a) + `#if defined( SHADOWMAP_TYPE_PCF )
			float dmTx = 1.0 / shadowMapSize.x, dmA = 6.2831853 * fract( 52.9829189 * fract( dot( gl_FragCoord.xy + 5.588238 * dmUlS.z, vec2( 0.06711056, 0.00583715 ) ) ) ), dmWm = max( dmUlS.w, 2.5 * dmTx ), dmZb = 0.0, dmNb = 0.0;
			/* how far away is what stands in the light? Only as much of the slope is allowed for as the search is wide */
			float dmSl = dmPenK > 0.0 ? 0.004 / dmPenK : 0.0; vec2 dmGr;
			/* the lit surface's own slope in the map: a wall the sun only brushes must not count as its own shade */
			{ vec3 a = dFdx( shadowCoord.xyz ), b = dFdy( shadowCoord.xyz ); float det = a.x * b.y - a.y * b.x; dmGr = abs( det ) > 1e-14 ? vec2( a.z * b.y - b.z * a.y, b.z * a.x - a.z * b.x ) / det : vec2( 0.0 ); float l = length( dmGr ), mx = 45.0 * dmSl; if ( l > mx ) dmGr *= mx / l; }
			for ( int i = 0; i < 9; i ++ ) { vec2 q = dmVogel( i, 9.0, dmA ) * dmWm; float z = unpackRGBAToDepth( texture2D( shadowMap, shadowCoord.xy + q ) ); if ( z < shadowCoord.z + dot( dmGr, q ) - length( q ) * dmSl ) { dmZb += z; dmNb += 1.0; } }
			if ( dmNb > 0.0 ) { float w = clamp( ( shadowCoord.z - dmZb / dmNb ) * dmPenK * ( 1.0 + 0.5 * max( shadowRadius - 2.2, 0.0 ) ), 0.9 * dmTx, dmWm ); shadow = 0.0;
				for ( int i = 0; i < 14; i ++ ) { vec2 q = dmVogel( i, 14.0, dmA + 1.7 ) * w; shadow += texture2DCompare( shadowMap, shadowCoord.xy + q, shadowCoord.z + dot( dmGr, q ) - length( q ) * dmSl ); } shadow /= 14.0; }
		` + src.slice(b);
  } else console.warn('ultra: shadow chunk not patched');
  for (const k in THREE.ShaderLib) { const u = THREE.ShaderLib[k].uniforms; if (u && u.directionalShadowMap) u.dmUlS = { value: UL.S }; }
}
