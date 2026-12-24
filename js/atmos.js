// LIGHT AND AIR (round 29). Three things the sun does to a city, for the desktop tiers:
//   * FAR SHADOWS: a second, coarse shadow map over the whole city (a directional light of intensity 0 that only lends its shadow map), redrawn now and then, takes over where the sharp map
//     around the hero ends. Both maps are read in the lights chunk of the built-in materials, so far shadows are lit exactly like near ones.
//   * CLOUD SHADOWS: patches of shade drifting over the land. The field lives in the plane facing the sun (the shadow map's own coordinates), so walls and streets agree about it.
//   * AIR: haze that thickens with distance and thins with height, brighter toward the sun, and shafts of light between the towers (the sharp shadow map marched along the view ray). It is part of
//     the AO pass (js/ssao.js), which already owns the depth of the frame.
// Everything is measured in the hero's size and the world's city metre (UNIT.u), so nothing jumps when the world is swapped for the next bigger one.
import * as THREE from 'three';
import { UNIT, clamp, smoothstep } from './util.js';
import { skyTick } from './sky.js'; import './ultra_glsl.js';   /* ULTRA: soft shadows by distance, only in programs of that level */

export const AIR = {
  a: new Float32Array(4),   // cloud shade: plane offset x, y, 1 / cell size, strength
  b: new Float32Array(4),   // width of the sharp shadow map, drift, far shadows on (0..1), -
};
/* look per mood. haze: optical length as a multiple of the base (smaller = thicker), dust: how much thicker the near air is for the shafts, h: height falloff in the same measure, sun: how much sunlight the air scatters, shaft: visibility of the shafts, cloud: depth of the cloud shade,
   con: contrast around mid grey, sh / hi: tint of the shadows / lights, sat */
export const LOOK = {
  day: { haze: 5.5, h: 0.45, sun: 0.36, shaft: 1, dust: 6, cloud: 0.6, con: 1.1, sh: [1.0, 0.995, 1.0], hi: [1.035, 1.005, 0.96], sat: 1.16, amb: [0.5, 0.74, 1.0], ambK: 0.9 },
  sunset: { haze: 1.8, h: 0.5, sun: 0.34, shaft: 1, dust: 4, cloud: 0.35, con: 1.1, sh: [0.9, 1.01, 1.12], hi: [1.06, 1.015, 0.84] /* what the low sun lights is gold, not pink */, sat: 1.08, amb: [0.8, 0.72, 0.86], ambK: 0.8 },
  night: { haze: 1.6, h: 0.45, sun: 0.13, shaft: 1, dust: 4, cloud: 0, con: 1.0, sh: [1.04, 1.02, 1.0], hi: [1.05, 1.0, 0.94], sat: 0.98, amb: [0.55, 0.7, 1.0], ambK: 1 },
};
export const lookOf = (w) => LOOK[w && w.moodKey] || LOOK.day;

// ---- the built-in materials: one patch of the lights chunk, active only in scenes with a second shadow-casting directional light (the far map) ----
const C = THREE.ShaderChunk;
if (!C._dmAir) {
  C._dmAir = true;
  C.shadowmap_pars_fragment += `
#if defined( USE_SHADOWMAP ) && NUM_DIR_LIGHT_SHADOWS > 1
uniform vec4 dmAirA, dmAirB;
float dmH2( vec2 p ) { p = fract( p * vec2( 123.34, 456.21 ) ); p += dot( p, p + 45.32 ); return fract( p.x * p.y ); }
float dmVn( vec2 p ) { vec2 i = floor( p ), f = fract( p ); f = f * f * ( 3. - 2. * f ); return mix( mix( dmH2( i ), dmH2( i + vec2( 1, 0 ) ), f.x ), mix( dmH2( i + vec2( 0, 1 ) ), dmH2( i + vec2( 1, 1 ) ), f.x ), f.y ); }
float dmCloud( vec2 uv ) { vec2 p = ( uv * dmAirB.x + dmAirA.xy ) * dmAirA.z + vec2( dmAirB.y, dmAirB.y * 0.4 ); float n = dmVn( p ) * 0.62 + dmVn( p * 2.3 + 7.7 ) * 0.27 + dmVn( p * 5.1 + 3.1 ) * 0.11; return 1. - dmAirA.w * smoothstep( 0.46, 0.68, n ); }
#endif
`;
  const src = C.lights_fragment_begin, a = src.indexOf('directLight.color *= ( directLight.visible && receiveShadow ) ? getShadow( directionalShadowMap[ i ]'), e = a < 0 ? -1 : src.indexOf(': 1.0;', a) + 6;
  const re = 'RE_Direct( directLight, geometryPosition, geometryNormal, geometryViewDir, geometryClearcoatNormal, material, reflectedLight );', r = e < 0 ? -1 : src.indexOf(re, e);
  if (r > 0) {
    const old = src.slice(a, e);
    C.lights_fragment_begin = src.slice(0, a) + `
		#if NUM_DIR_LIGHT_SHADOWS > 1 && UNROLLED_LOOP_INDEX == 0
		if ( directLight.visible && receiveShadow ) {
			vec3 dmC = vDirectionalShadowCoord[ 0 ].xyz / vDirectionalShadowCoord[ 0 ].w; vec2 dmE = abs( dmC.xy * 2. - 1. ); float dmF = smoothstep( 0.86, 0.98, max( dmE.x, dmE.y ) ), dmS = 1.;
			#ifdef SHADOWMAP_TYPE_PCF
			dmPenK = dmUlS.x;
			#endif
			if ( dmF < 1. ) dmS = getShadow( directionalShadowMap[ 0 ], directionalLightShadow.shadowMapSize, directionalLightShadow.shadowIntensity, directionalLightShadow.shadowBias, directionalLightShadow.shadowRadius, vDirectionalShadowCoord[ 0 ] );
			#ifdef SHADOWMAP_TYPE_PCF
			dmPenK = dmUlS.y;
			#endif
			if ( dmF > 0. && dmAirB.z > 0. ) { DirectionalLightShadow dmL = directionalLightShadows[ 1 ]; dmS = mix( dmS, getShadow( directionalShadowMap[ 1 ], dmL.shadowMapSize, dmL.shadowIntensity, dmL.shadowBias, dmL.shadowRadius, vDirectionalShadowCoord[ 1 ] ), dmF * dmAirB.z ); }
			if ( dmAirA.w > 0. ) dmS *= dmCloud( dmC.xy );
			directLight.color *= dmS;
		}
		#elif UNROLLED_LOOP_INDEX == 0
		${old}
		#endif` + src.slice(e, r) + `
		#if ! ( defined( USE_SHADOWMAP ) && NUM_DIR_LIGHT_SHADOWS > 1 && UNROLLED_LOOP_INDEX == 1 )
		${re}
		#endif` + src.slice(r + re.length);
  } else console.warn('atmos: lights chunk not patched');
  for (const k in THREE.ShaderLib) { const u = THREE.ShaderLib[k].uniforms; if (u) { u.dmAirA = { value: AIR.a }; u.dmAirB = { value: AIR.b }; } }
}

const CELL = 170;          // m: size of a cloud's shade
const FAR_MIN = 2.4;       // s between two redraws of the far map while buildings are being eaten

/** the light that lends the far shadow map: same direction as the sun, no light of its own. Part of the world from the start (the number of lights is baked into every program). */
export function makeFarSun(size = 2048) {
  const l = new THREE.DirectionalLight(0xffffff, 0); l.castShadow = true; l.userData.far = true; const s = l.shadow; s.mapSize.set(size, size); s.autoUpdate = false; s.needsUpdate = false; s.radius = 1.4; return l;
}

/** the air of the live world, once per frame before it is drawn */
export class Air {
  constructor(game) { this.g = game; this.off = []; this.on = []; this.t = 0; this.last = -99; this.ver = -1; this.key = null; this.n = 0; this._r = new THREE.Vector3(); this._u = new THREE.Vector3(); }
  frame(dt) {
    const g = this.g, w = g.world, P = g.player, A = AIR.a, B = AIR.b; this.t += dt; if (w && w.skyMat && w.mode !== 'space' && g.camera.position.y > 0) skyTick(g.renderer, w.skyMat, dt); if (!w || !w.sun || !w.sun.castShadow || !w.farSun) { A[3] = 0; B[2] = 0; return; }
    const u = UNIT.u, R = P ? P.R / u : 1, S = w.shadowS || 47, L = lookOf(w), city = g.city && !g.city.isTierCity && g.tier === 0 && !w.def;
    // cloud shade: the plane that faces the sun, in world units
    const T = w.sun.target.position, d = w.sunDir, r = this._r.set(d.z, 0, -d.x).normalize(), up = this._u.crossVectors(d, r);
    A[0] = r.dot(T) - S; A[1] = up.dot(T) - S; A[2] = 1 / (CELL * u); B[0] = 2 * S; B[1] = (g.t * 0.012) % 4096; A[3] = city ? L.cloud * (1 - smoothstep(35, 100, R)) : 0;
    this.far(w, city, S, T, d);
  }
  /** redraw the far map when it is out of date: once at the start, then only when a building changed, and never often */
  far(w, city, S, T, d) {
    const B = AIR.b, l = w.farSun, sh = l.shadow, g = this.g; if (!city) { B[2] = 0; return; }
    const F = this.cityHalf(g.city); if (S > F * 0.95) { B[2] = 0; return; }
    const v = g.city.meshV | 0, stale = this.key !== w || (v !== this.ver && this.t - this.last > FAR_MIN);
    if (stale) {
      const c = sh.camera, D = F * 1.5 + 260, o = this.c0; l.target.position.set(o.x, 0, o.z); l.position.set(o.x + d.x * D, d.y * D, o.z + d.z * D); l.updateMatrixWorld(); l.target.updateMatrixWorld();
      c.left = -F; c.right = F; c.top = F; c.bottom = -F; c.near = 1; c.far = D * 2; c.updateProjectionMatrix(); sh.normalBias = 0.5 * (2 * F) / sh.mapSize.x + 0.3; sh.bias = -0.0006;
      if (this.key !== w) { const up = sh.updateMatrices; if (!sh._dm) { sh._dm = true; sh.updateMatrices = (li) => { this.hide(); up.call(sh, li); }; } }
      sh.needsUpdate = true; this.key = w; this.ver = v; this.last = this.t; this.n++;
    }
    B[2] = 1;
  }
  cityHalf(c) {
    if (this._c === c) return this._F; let x0 = 1e9, x1 = -1e9, z0 = 1e9, z1 = -1e9; for (const b of c.buildings) { x0 = Math.min(x0, b.x0 ?? b.x); x1 = Math.max(x1, b.x1 ?? b.x); z0 = Math.min(z0, b.z0 ?? b.z); z1 = Math.max(z1, b.z1 ?? b.z); }
    if (x1 < x0) { x0 = z0 = -300; x1 = z1 = 300; } this._c = c; this.c0 = { x: (x0 + x1) / 2, z: (z0 + z1) / 2 }; this._F = clamp(Math.hypot(x1 - x0, z1 - z0) / 2 + 30, 150, 900); return this._F;
  }
  /** called by the renderer right before the far map is drawn: every house casts into it and nothing that moves does; after() puts the flags back */
  hide() { const off = this.off, on = this.on; off.length = on.length = 0; this.g.scene.traverse((o) => { if (o.isLight) return; if (o.userData.bld) { if (!o.castShadow) { o.castShadow = true; on.push(o); } } else if (o.castShadow) { o.castShadow = false; off.push(o); } }); }
  after() { if (this.off.length) { for (const o of this.off) o.castShadow = true; this.off.length = 0; } if (this.on.length) { for (const o of this.on) o.castShadow = false; this.on.length = 0; } }
}
