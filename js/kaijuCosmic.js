// KAIJU COSMIC: the space look of chapters 12 SOLAR FEAST and 13 EVENT HORIZON on the kaiju GLB models (js/kaijuModel.js), the counterpart of
// story_cosmic.js applyCosmic on the procedural hide: the hide sinks into deep space, nebula clouds drift through it, stars twinkle in it, the rim glows in the
// species' nebula colours; teeth, plates and armour take the lighter feature look; glowing parts and eyes take the cosmic glow / star colour.
// Driven by the same uniforms (uCosK blends it in, uCosA/B/C/S colours, uCosSc nebula scale, uCosSt star cells per model unit): applyCosmic hands them to
// model.kz.cosmic(CU, C), which patches every kaiju material of the monster here (in place, once per material). The patch happens in Cosmic.prewarm, before
// Game.warmup compiles the scene, so the programs are built behind the loading screen.
import * as THREE from 'three';

const DECL = `uniform vec3 uCosA, uCosB, uCosC, uCosS, uCzGlow; uniform float uCosK, uCosSc, uCosSt, uCzT; varying vec3 vCzP;
float czH( vec3 p ) { p = fract( p * 0.3183099 + 0.1 ); p *= 17.0; return fract( p.x * p.y * p.z * ( p.x + p.y + p.z ) ); }
float czN( vec3 x ) { vec3 i = floor( x ), f = fract( x ); f = f * f * ( 3.0 - 2.0 * f );
  return mix( mix( mix( czH( i ), czH( i + vec3( 1.0, 0.0, 0.0 ) ), f.x ), mix( czH( i + vec3( 0.0, 1.0, 0.0 ) ), czH( i + vec3( 1.0, 1.0, 0.0 ) ), f.x ), f.y ),
              mix( mix( czH( i + vec3( 0.0, 0.0, 1.0 ) ), czH( i + vec3( 1.0, 0.0, 1.0 ) ), f.x ), mix( czH( i + vec3( 0.0, 1.0, 1.0 ) ), czH( i + vec3( 1.0, 1.0, 1.0 ) ), f.x ), f.y ), f.z ); }
float czF( vec3 p ) { float a = 0.5, s = 0.0; for ( int i = 0; i < 4; i++ ) { s += a * czN( p ); p = p * 2.03 + vec3( 1.7, 9.2, 3.1 ); a *= 0.5; } return s; }
`;
/* colour, before the material is set up for lighting (kaiju/runtime.js has already mixed in the wounded maps: `injury` is its wound mask) */
const COL = {
  hide: `vec3 czP = vCzP * uCosSc; float czA = czF( czP + vec3( 0.0, uCzT * 0.05, 0.0 ) ), czB = czF( czP * 1.8 + vec3( 5.2, 1.3, 7.7 ) - vec3( uCzT * 0.03 ) );
 { float czL = dot( diffuseColor.rgb, vec3( 0.3, 0.59, 0.11 ) ); diffuseColor.rgb = mix( diffuseColor.rgb, uCosA * ( 0.75 + 1.1 * czL ) * ( 1.0 - 0.6 * injury ), uCosK ); }`,
  feat: 'diffuseColor.rgb = mix( diffuseColor.rgb, diffuseColor.rgb * 0.3 + uCosA * 0.9, uCosK );',
  glow: '', eye: '',
};
/* light, after the kaiju glow / flash / rim line (so the game's glow amount does not scale it) */
const EM = {
  hide: `{ float n1 = smoothstep( 0.42, 0.74, czA ), n2 = smoothstep( 0.5, 0.8, czB );
 vec3 ce = uCosB * n1 * 0.8 + uCosC * n2 * 0.75 + ( uCosB + uCosC ) * n1 * n2 * 0.6;
 vec3 sp = vCzP * uCosSt, si = floor( sp ), sf = fract( sp ) - 0.5; float sh = czH( si + 0.37 ); vec3 so = vec3( czH( si + 3.1 ), czH( si + 7.3 ), czH( si + 1.9 ) ) - 0.5;
 float sd = length( sf - so * 0.5 ), st = step( 0.62, sh ) * ( smoothstep( 0.2, 0.02, sd ) + 0.35 * smoothstep( 0.42, 0.1, sd ) ) * ( 0.45 + 0.55 * sin( uCzT * ( 1.5 + 3.0 * sh ) + sh * 60.0 ) );
 ce += uCosS * st * 4.0;
 float czR = pow( 1.0 - clamp( dot( normal, normalize( vViewPosition ) ), 0.0, 1.0 ), 2.0 ); ce += mix( uCosB, uCosC, 0.35 + 0.3 * n2 ) * czR * 0.85;
 totalEmissiveRadiance = mix( totalEmissiveRadiance, uCzGlow * dot( totalEmissiveRadiance, vec3( 0.4 ) ), 0.7 * uCosK ) + ce * uCosK * ( 1.0 - 0.7 * injury ); }`,
  feat: `{ float czR = pow( 1.0 - clamp( dot( normal, normalize( vViewPosition ) ), 0.0, 1.0 ), 2.0 ); totalEmissiveRadiance = mix( totalEmissiveRadiance, uCzGlow * dot( totalEmissiveRadiance, vec3( 0.4 ) ), 0.7 * uCosK ) + ( uCosB * 0.6 + uCosC * 0.4 ) * ( 0.08 + czR * 0.9 ) * uCosK; }`,
  glow: 'totalEmissiveRadiance = mix( totalEmissiveRadiance, uCzGlow * ( 0.25 + 1.6 * dot( totalEmissiveRadiance, vec3( 0.34 ) ) ), 0.85 * uCosK );',
  eye: 'totalEmissiveRadiance = mix( totalEmissiveRadiance, uCosS * ( 0.2 + 1.4 * dot( totalEmissiveRadiance, vec3( 0.34 ) ) ), 0.8 * uCosK ); diffuseColor.rgb = mix( diffuseColor.rgb, uCosS * 0.6, 0.5 * uCosK );',
};
const KIND = { skin: 'hide', armor: 'hide', hard: 'feat', mouth: 'feat', glow: 'glow', throat_glow: 'glow', visor: 'glow', eye: 'eye' };
const rep = (s, a, b) => { if (!s.includes(a)) { console.warn('kaiju cosmic: shader hook missing', a); return s; } return s.replace(a, b); };

/** give creature c (kaijuModel creature(): c.mats, the pack's materials) the cosmic look with applyCosmic's uniforms CU and palette C; M = the procedural model (its uTime) */
export function kzCosmic(c, CU, C, M) {
  if (!c || !c.mats || c.cz === CU) return; c.cz = CU;
  const U = (M && M.U) || {}, XU = { uCzGlow: { value: new THREE.Color(C && C.glow != null ? C.glow : 0xffffff) }, uCzT: { get value() { return U.uTime ? U.uTime.value : 0; }, set value(v) { /* read only */ } } };
  for (const mat of c.mats) {
    if (!mat || (mat.userData && mat.userData.kcz)) continue; const kind = KIND[mat.name] || 'feat', ob = mat.onBeforeCompile, key = mat.customProgramCacheKey ? mat.customProgramCacheKey() : '';
    mat.onBeforeCompile = function (sh, r) {
      if (ob) ob.call(this, sh, r); Object.assign(sh.uniforms, CU, XU);
      sh.vertexShader = 'varying vec3 vCzP;\n' + rep(sh.vertexShader, '#include <begin_vertex>', '#include <begin_vertex>\n vCzP = position;');
      let f = rep(sh.fragmentShader, '#include <lights_physical_fragment>', COL[kind] + '\n#include <lights_physical_fragment>');
      f = rep(f, '#include <lights_fragment_begin>', EM[kind] + '\n#include <lights_fragment_begin>'); sh.fragmentShader = DECL + f;
    };
    mat.customProgramCacheKey = () => key + '-kcz-' + kind; mat.userData.kcz = true; mat.needsUpdate = true;
  }
}
