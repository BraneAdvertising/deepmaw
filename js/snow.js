/* SNOW ON THINGS (round 33): whatever faces up under the open sky turns white, in patches that close as it goes on. A part of js/weather.js, which sets the numbers.
   Compiled only in a match with snow (define DM_SNOW, set before the warm-up); every other match neither compiles nor computes anything of it.
   What stands under a roof stays bare: the weather's own height map of the houses round the camera is asked (js/weather.js fillMap). */
import * as THREE from 'three';
export const SNU = { uSn: { value: new THREE.Vector4(0, 1, 0, 0) } /* how far it lies 0..1, metres per unit */, uSnRoof: { value: null }, uSnRc: { value: new THREE.Vector4() } };
const VH = '\n#ifdef DM_SNOW\nvarying vec3 vSnP, vSnN;\n#endif\n';
const VB = '\n#ifdef DM_SNOW\n{ vec4 q = vec4( transformed, 1.0 ); vec3 n = objectNormal;\n#ifdef USE_INSTANCING\nq = instanceMatrix * q; n = mat3( instanceMatrix ) * n;\n#endif\nvSnP = ( modelMatrix * q ).xyz; vSnN = mat3( modelMatrix ) * n; }\n#endif\n';
const FH = `
#ifdef DM_SNOW
varying vec3 vSnP, vSnN; uniform vec4 uSn, uSnRc; uniform highp sampler2D uSnRoof;
float snH( vec2 p ) { p = fract( p * vec2( 123.34, 456.21 ) ); p += dot( p, p + 45.32 ); return fract( p.x * p.y ); }
float snN( vec2 p ) { vec2 i = floor( p ), f = fract( p ); f = f * f * ( 3.0 - 2.0 * f ); return mix( mix( snH( i ), snH( i + vec2( 1.0, 0.0 ) ), f.x ), mix( snH( i + vec2( 0.0, 1.0 ) ), snH( i + vec2( 1.0, 1.0 ) ), f.x ), f.y ); }
#endif
`;
const FB = `
#ifdef DM_SNOW
{ vec3 sN = normalize( vSnN ); float up = smoothstep( 0.35, 0.8, sN.y ); if ( up > 0.0 && uSn.x > 0.0 ) {
    vec2 p = vSnP.xz * uSn.y; float px = length( fwidth( p ) ), n = 0.55 * snN( p * 0.23 ) + 0.3 * snN( p * 0.9 ) + 0.15 * mix( snN( p * 5.1 ), 0.5, smoothstep( 0.1, 0.4, px ) );
    if ( uSnRc.z > 0.0 && max( abs( vSnP.x - uSnRc.x ), abs( vSnP.z - uSnRc.y ) ) < uSnRc.z ) { float r = texelFetch( uSnRoof, ivec2( floor( vSnP.xz / uSnRc.w ) ) & 63, 0 ).x; if ( r > vSnP.y + 1.3 / uSn.y ) up = 0.0; }
    float k = up * smoothstep( 1.0 - uSn.x, 1.3 - uSn.x * 0.9, n + 0.2 ) * min( 1.0, uSn.x * 1.6 ); vec3 w = vec3( 0.80, 0.85, 0.93 ) * ( 0.9 + 0.16 * n );
#if DM_SNOW == 1
    /* the streets of the home city (every 80 m, their middle at 40): wheels have pressed two dark wet lines into each lane, not over the crossings */
    { vec2 c = abs( mod( p, 80.0 ) - 40.0 ); vec2 t = abs( abs( c - 3.4 ) - 0.85 ); t.x += step( c.y, 9.0 ) * 9.0; t.y += step( c.x, 9.0 ) * 9.0; float tr = smoothstep( 0.62, 0.22, min( t.x, t.y ) + 0.5 * ( n - 0.5 ) ) * smoothstep( 0.25, 0.5, snN( p * 0.11 + 9.0 ) + 0.18 ); k *= 1.0 - 0.72 * tr; w *= 1.0 - 0.3 * tr; }
#endif
    diffuseColor.rgb = mix( diffuseColor.rgb, w, 0.94 * k ); roughnessFactor = mix( roughnessFactor, 0.82, k ); metalnessFactor *= 1.0 - k; } }
#endif
`;
/** switch it on or off for a material. Its program is compiled when it is next drawn (the warm-up does that) */
export function snowFx(m, on, kind = 0) {
  if (!m || !m.isMeshStandardMaterial) return; const has = !!(m.defines && m.defines.DM_SNOW !== undefined); if (has === on) return;
  if (on && !m.userData.dmSnow) {
    m.userData.dmSnow = true; const prev = m.onBeforeCompile, pk = m.customProgramCacheKey ? m.customProgramCacheKey.bind(m) : null;
    m.onBeforeCompile = (sh, r) => { if (prev) prev.call(m, sh, r); if (!m.defines || m.defines.DM_SNOW === undefined) return; const at = '#include <emissivemap_fragment>'; if (!sh.fragmentShader.includes(at) || !sh.vertexShader.includes('#include <project_vertex>')) { console.warn('snow: shader not patched'); return; }
      Object.assign(sh.uniforms, SNU); sh.vertexShader = sh.vertexShader.replace('#include <common>', '#include <common>' + VH).replace('#include <project_vertex>', '#include <project_vertex>' + VB); sh.fragmentShader = sh.fragmentShader.replace('#include <common>', '#include <common>' + FH).replace(at, FB + at); };
    m.customProgramCacheKey = () => (pk ? pk() : '') + (m.defines && m.defines.DM_SNOW !== undefined ? '|snow' + m.defines.DM_SNOW : '');
  }
  m.defines = m.defines || {}; if (on) m.defines.DM_SNOW = kind; else delete m.defines.DM_SNOW; m.needsUpdate = true;
}
