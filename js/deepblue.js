// THE LIGHT UNDER WATER (round 33, sea lane): water is not one flat colour. Looking up it is bright round the place where the sun comes in, level it is the colour of the depth, down it falls away into the dark;
// shafts of light fan out from the sun's place and wander; what is near keeps its reds, what is far has lost them and stands as a shape in the haze.
//  * UW: the uniforms (one set for the page), filled once a frame by uwLook (js/swim.js deepLook calls it) while the lens is under water; uUw.x = 0 above: then nothing here does anything.
//  * UW_GLSL: uwWater(v): the colour of endless water in the direction v (world, unit length). uwFog(col, world position): what stands in it.
//  * uwPatch(sh): puts uwFog in the place of the ordinary fog of a built-in material whose shader has a varying with the world position. Used by the sea life, its floor and the first island's ground; the sky sphere and the
//    surface seen from below (CEIL_GLSL) take uwWater itself, so the far end of everything is the same water. Other materials (monsters, hulls) keep the plain fog, whose colour is the level one.
// No passes, no lights. In real metres (uUwP.w: units per metre), so it is the same at every scale.
import * as THREE from 'three';
import { clamp, smoothstep } from './util.js';
import { LO } from './model_fx.js';

const V4 = () => ({ value: new THREE.Vector4() }), C = () => ({ value: new THREE.Color() }), V3 = () => ({ value: new THREE.Vector3(0, 1, 0) });
/** uUw: on, strength of the sun (0 at night and deep down), time, fog density; uUwP: the lens, units per metre; uUwS, uUwU, uUwV: where the sun stands seen through the surface, and two directions across it; uUwA down, uUwB level, uUwC up */
export const UW = { uUw: V4(), uUwP: V4(), uUwS: V3(), uUwU: V3(), uUwV: V3(), uUwA: C(), uUwB: C(), uUwC: C() };

export const UW_GLSL = `
uniform vec4 uUw, uUwP; uniform vec3 uUwS, uUwU, uUwV, uUwA, uUwB, uUwC;
float uwH(float n){ return fract(sin(n*12.9898)*43758.5453); }
float uwN(float x, float s){ float i = floor(x), f = x - i; f = f*f*(3. - 2.*f); return mix(uwH(i + s), uwH(i + 1. + s), f); }
/* rays: k 0..1, how much water lies in that direction */
vec3 uwWater(vec3 v, float k){
  float h = v.y, s = max(dot(v, uUwS), 0.); vec3 c = mix(uUwB, uUwC, smoothstep(0.02, 0.95, h)*0.85); c = mix(c, uUwA, smoothstep(0.05, -0.75, h));
  c += uUwC*uUw.y*(0.30*pow(s, 5.) + 0.55*pow(s, 28.));
#ifndef SL_LO
  if (uUw.y > 0.02) { float a = atan(dot(v, uUwV), dot(v, uUwU)), t = uUw.z; vec2 q = uUwP.xz/uUwP.w; float o = dot(q, uUwU.xz)*0.05, p = dot(q, uUwV.xz)*0.05;
    float r = uwN(a*7. + o + t*0.11, 3.)*uwN(a*17. - p - t*0.17, 41.) + 0.55*uwN(a*31. + p*2. + t*0.23, 7.)*uwN(a*11. - o + t*0.07, 23.);
    r = smoothstep(0.34, 1.05, r); c += (uUwC*0.75 + 0.12)*uUw.y*r*smoothstep(1.0, 0.72, s)*smoothstep(-0.42, 0.62, h + 0.25*s)*k; }
#endif
  return c; }
/* col: a lit surface at w (world). Red goes first, then the shape melts into the water behind it */
vec3 uwFog(vec3 col, vec3 w){ vec3 d = w - cameraPosition; float l = length(d), m = l/uUwP.w; vec3 v = d/max(l, 1e-5); float f = 1. - exp(-pow(l*uUw.w, 1.45)*1.25); col *= exp(-m*vec3(0.085, 0.016, 0.012)); return mix(col, uwWater(v, f), f); }
`;
/** wp: the name of the varying with the world position */
export function uwPatch(sh, wp) {
  Object.assign(sh.uniforms, UW); sh.fragmentShader = sh.fragmentShader.replace('#include <fog_pars_fragment>', '#include <fog_pars_fragment>\n' + UW_GLSL).replace('#include <fog_fragment>', `if (uUw.x > 0.) gl_FragColor.rgb = uwFog(gl_FragColor.rgb, ${wp}); else {\n#include <fog_fragment>\n}`);
}
/** the surface seen from below (js/swim.js CEIL_F): the world above squeezed into a round window whose rim the waves break up, the mirror of the deep round it, threads of light running over it */
export const CEIL_GLSL = `uniform vec3 uCol, uSky, uFogC, uCam, uSunD, uSunC; uniform float uFogD, uK, uT, uU;
varying vec3 vW;
${UW_GLSL}
float dmH(vec2 p){ p = fract(p*vec2(123.34,456.21)); p += dot(p,p+45.32); return fract(p.x*p.y); }
vec3 dmN3(vec2 p){ vec2 i = floor(p), f = fract(p), u = f*f*(3.-2.*f), du = 6.*f*(1.-f); float a = dmH(i), b = dmH(i+vec2(1.,0.)), c = dmH(i+vec2(0.,1.)), d = dmH(i+vec2(1.,1.)); return vec3(a+(b-a)*u.x+(c-a)*u.y+(a-b-c+d)*u.x*u.y, du*(vec2(b-a,c-a)+(a-b-c+d)*u.yx)); }
void main(){
  vec3 d = vW - cameraPosition; /* the camera that draws, also a staged one */ float L = length(d); vec3 v = d/max(L,1e-6); vec2 p = vW.xz/uU; float px = max(length(dFdx(p)), length(dFdy(p)));
  vec2 g = vec2(0.); float f = 0.55, a = 0.30, cr = 0.; mat2 m = mat2(0.8,0.6,-0.6,0.8); vec2 q = p;
  for (int i = 0; i < 4; i++) { float lod = 1. - smoothstep(0.15, 0.6, px*f); if (lod <= 0.) break; vec3 n = dmN3(q*f + vec2(uT*0.22*float(i+1), -uT*0.17)); vec2 s = (n.yz)*a*lod; for (int j = 0; j < i; j++) s = s*m; g += s; cr += (1. - abs(2.*n.x - 1.))*lod; q = m*q; f *= 2.1; a *= 0.62; }
  vec3 N = normalize(vec3(g.x*0.55, 1., g.y*0.55)); float c = dot(v, N);   /* from the water side: the way out is up */
  float win = smoothstep(0.655, 0.70, c)*uK; vec3 T = refract(v, -N, 1.33); float up = clamp(T.y, 0., 1.);
  vec3 sky = mix(uSky*1.25, uSky*0.85, up) + uSunC*(pow(max(dot(normalize(vec3(v.x, v.y, v.z) + vec3(g.x, 0., g.y)*0.35), uUwS), 0.), 90.)*7. + pow(max(dot(v, uUwS), 0.), 9.)*0.5)*uUw.y;
  vec3 r = reflect(v, -N); r.y = -abs(r.y); vec3 mir = uwWater(r, 0.12 /* the shafts are not mirrored: they would stand there as arrow heads */)*1.12 + uUwC*0.30*uUw.y*pow(clamp(cr*0.42, 0., 1.), 5.)*uK;   /* total reflection: the deep, brightened where the waves gather light */
  vec3 col = mix(mir, sky, win); float fo = 1. - exp(-pow(L*uFogD*(1. - 0.35*win), 1.45)*1.25); col = mix(col, uwWater(v, fo), fo);
  gl_FragColor = vec4(col, mix(1.0, 0.72, win)); }`;

const DN = [[0, 0x06323f], [40, 0x04263f], [200, 0x02132e], [1000, 0x010716], [4000, 0x000105]].map(([d, h]) => [Math.log(1 + d), new THREE.Color(h)]), TQD = new THREE.Color(0x0c4a52), TQL = new THREE.Color(0x1f8f96), UPC = new THREE.Color(0xa5efe6), UPB = new THREE.Color(0x58c0e6), _c = new THREE.Color(), _s = new THREE.Vector3();
const ramp = (T, d, out) => { const x = Math.log(1 + Math.max(0, d)); for (let i = 1; i < T.length; i++) if (x <= T[i][0]) return out.copy(T[i - 1][1]).lerp(T[i][1], clamp((x - T[i - 1][0]) / (T[i][0] - T[i - 1][0]), 0, 1)); return out.copy(T[T.length - 1][1]); };
/** once a frame under water. col: the fog colour js/swim.js worked out from the depth (it is changed: level water is darker than the light from above); cam; dm: depth of the lens (m), bedM: depth of the floor there (m), u: units per metre */
export function uwLook(W, fog, cam, dm, bedM, nt, u, t) {
  const U = UW, sh = (1 - smoothstep(12, 60, bedM)) * (1 - smoothstep(4, 32, dm)), k = Math.exp(-dm / 60), gale = (W.waterMat && W.waterMat.uniforms.uGale && W.waterMat.uniforms.uGale.value) || 0, n = nt ? 0.2 : 1 - 0.45 * Math.min(1, gale);
  if (!nt) { fog.color.multiplyScalar(0.62); fog.color.lerp(TQL, 0.65 * sh); fog.color.multiplyScalar(1 - 0.4 * Math.min(1, gale)); }
  if (nt) { const f = fog.color; f.setRGB(f.r * 0.34, f.g * 0.40, f.b * 0.66); }   /* moonlight: dark and blue, never turquoise */
  U.uUwB.value.copy(fog.color); ramp(DN, dm, U.uUwA.value).lerp(TQD, 0.8 * sh).multiplyScalar(n); U.uUwC.value.copy(fog.color).multiplyScalar(1.35).lerp(_c.copy(UPB).lerp(UPC, 0.35 + 0.5 * sh).multiplyScalar(n), 0.75 * k);
  const S = _s.copy(W.sunDir || U.uUwS.value); { const h = Math.hypot(S.x, S.z) || 1e-3, si = Math.min(0.72, h / 1.33 / Math.max(1e-3, S.length())); S.set(S.x / h * si, Math.sqrt(1 - si * si), S.z / h * si); }   /* the sun stands higher seen from the water */
  U.uUwS.value.copy(S); U.uUwU.value.set(S.y, -Math.hypot(S.x, S.z), 0); { const h = Math.hypot(S.x, S.z) || 1, cx = S.x / h, cz = S.z / h; U.uUwU.value.set(cx * S.y, -h, cz * S.y); U.uUwV.value.set(-cz, 0, cx); }
  const c = cam.position; U.uUwP.value.set(c.x, c.y, c.z, u); U.uUw.value.set(1, (nt ? 0.16 : 1 - 0.75 * Math.min(1, gale)) * Math.exp(-dm / 48), t, fog.density);
}
export function uwOff() { UW.uUw.value.x = 0; }
void LO;
