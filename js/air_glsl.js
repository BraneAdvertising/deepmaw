// LIGHT AND AIR: the air between the camera and what it sees. Used by the AO pass (js/ssao.js), which has the depth of the frame; see js/atmos.js for the overview.
//   airLit   : half resolution. Marches the view ray through the sharp shadow map: share of the near air that stands in the sun, weighted by its density.
//   airMix   : full resolution. Height haze (thick near the ground, thin above the roofs) + sunlight scattered toward the eye, cut into shafts by airLit.
import * as THREE from 'three';
import { UNIT } from './util.js';
import { AIR, lookOf } from './atmos.js';

export const AIR_GLSL = `
uniform vec4 uAir;        // 1 / haze length (0: no air), 1 / height falloff, sun scatter, shaft depth
uniform vec4 uAirS;       // reach of the march, sea level, shafts on (0 / 1), most haze anything can get
uniform mat4 uAirW, uAirM, uAirF; // view -> world, world -> sharp shadow map, world -> far shadow map
uniform vec2 uAirX;        // far map on (0 / 1), how thick the air is for the shafts (1 / length)
uniform vec3 uAirSun, uAirCol, uAirDir; uniform sampler2D tShadow, tShadowF;
float airTau(vec3 o, vec3 dir, float d){ float k = dir.y * uAir.y; float g = exp(-max(o.y - uAirS.y, 0.) * uAir.y); float x = k * d; return uAir.x * g * d * (abs(x) < 1e-3 ? 1. : (1. - exp(-clamp(x, -40., 40.))) / x); }
float airPhase(float c){ return 0.07 + 0.42 * pow(max(c, 0.), 5.) + 1.1 * pow(max(c, 0.), 24.); }
#ifdef DM_AIR_MARCH
float airLit(vec3 vp, float jit){
  vec3 o = uAirW[3].xyz, w = (uAirW * vec4(vp, 1.)).xyz - o; float d = length(w); vec3 dir = w / max(d, 1e-6); d = min(d, uAirS.x);
  const int N = 16; float s = 0., ws = 0.;
  for (int i = 0; i < N; i++) { float t = (float(i) + jit) / float(N); t *= t; float dt = 2. * sqrt(t);   /* steps grow with the distance: the near air is where the shafts read */
    vec3 p = o + dir * (d * t); float k = dt * exp(-max(p.y - uAirS.y, 0.) * uAir.y); vec4 c = uAirM * vec4(p, 1.); vec3 q = c.xyz / c.w;
    float l = 1.; if (q.x > 0. && q.x < 1. && q.y > 0. && q.y < 1. && q.z < 1.) l = step(q.z - 0.0012, unpackRGBAToDepth(texture2D(tShadow, q.xy)));
    else if (uAirX.x > 0.) { c = uAirF * vec4(p, 1.); q = c.xyz; if (q.x > 0. && q.x < 1. && q.y > 0. && q.y < 1. && q.z < 1.) l = step(q.z - 0.0015, unpackRGBAToDepth(texture2D(tShadowF, q.xy))); }
    s += l * k; ws += k; }
  return ws > 0. ? s / ws : 1.;
}
#endif
vec3 airMix(vec3 c, vec3 vp, bool sky, float lit){
  vec3 o = uAirW[3].xyz, w = (uAirW * vec4(vp, 1.)).xyz - o; float d = length(w); vec3 dir = w / max(d, 1e-6);
  if (sky) d = 1e6 * uAirS.x;                                        // the sky fades into the same haze at the horizon as the last of the land and the sea
  if (dir.y < -1e-4) d = min(d, (o.y - uAirS.y) / -dir.y);          // the sea writes no depth: the air ends at its surface, not at its floor
  float tau = airTau(o, dir, d) * (sky ? 0.5 : 1.), T = max(exp(-tau), 1. - uAirS.w), dn = min(d, uAirS.x), ph = airPhase(dot(dir, uAirDir));
  float near = 1. - exp(-airTau(o, dir, dn) * uAirX.y);              // the shafts live in the near air, a few times thicker than the haze: dust and spray over a city under attack
  float lt = mix(1., lit, uAir.w); vec3 sun = uAirSun * (uAir.z * ph);
  return c * T * (1. - 0.22 * near * (1. - lt)) + uAirCol * (1. - T) + sun * (near * lt + 0.6 * (1. - T));
}
`;
const _c = new THREE.Color();
export function airUniforms() {
  return { uAir: { value: new THREE.Vector4() }, uAirS: { value: new THREE.Vector4(1, 0, 0, 0.8) }, uAirW: { value: new THREE.Matrix4() }, uAirM: { value: new THREE.Matrix4() }, uAirSun: { value: new THREE.Color(1, 1, 1) }, uAirCol: { value: new THREE.Color(0.7, 0.8, 1) }, uAirDir: { value: new THREE.Vector3(0, 1, 0) }, tShadow: { value: null }, tShadowF: { value: null }, uAirF: { value: new THREE.Matrix4() }, uAirX: { value: new THREE.Vector2(0, 4) } };
}
/** the frame's air for world w seen from cam by a hero of radius R (world units). No air under water, in space, or without a sun that casts shadows. */
export function setAir(U, w, cam, R) {
  const sun = w && w.sun, sh = sun && sun.castShadow && sun.shadow, map = sh && sh.map, on = !!(w && w.skyMat && sh && w.airOn !== false), sea = 0; let k = on ? (w.airK ?? 1) : 0; if (cam.position.y < sea + 0.02 * R) k = 0;
  if (!(k > 0)) { U.uAir.value.x = 0; return; }
  const L = lookOf(w), u = UNIT.u, r = R / u, len = u * (420 + 34 * r) * L.haze, S = w.shadowS || 47 * u;
  U.uAir.value.set(k / len, 1 / (u * (60 + 11 * r) * (L.h / 0.5) * (w.airH ?? 1 /* WEATHER: mist lies low */)), L.sun * sun.intensity, L.shaft); { const f = w.farSun, fm = f && f.shadow.map, far = !!(fm && AIR.b[2] > 0); U.uAirX.value.set(far ? 1 : 0, L.dust); if (far) { U.uAirF.value.copy(f.shadow.matrix); U.tShadowF.value = fm.texture; } else U.tShadowF.value = map ? map.texture : null; }
  U.uAirS.value.set(Math.min(S * (AIR.b[2] > 0 ? 5 : 1.9), 460 * u + 12 * R), sea, map ? 1 : 0, 0.95);
  U.uAirW.value.copy(cam.matrixWorld); U.uAirDir.value.copy(w.sunDir); U.uAirSun.value.copy(sun.color);
  const F = w.skyMat.uniforms.uHor ? w.skyMat.uniforms.uHor.value : _c.setRGB(0.6, 0.7, 0.85); U.uAirCol.value.setRGB(F.r * lerpK(L.amb[0], L.ambK), F.g * lerpK(L.amb[1], L.ambK), F.b * lerpK(L.amb[2], L.ambK));
  if (map) { U.uAirM.value.copy(sh.matrix); U.tShadow.value = map.texture; } else U.tShadow.value = null;
}
const lerpK = (a, k) => 1 + (a - 1) * k;
