import * as THREE from 'three';
import { Noise, RNG, clamp, lerp, smoothstep, TAU, skR, skU, UNIT } from './util.js';
import { BEND, BEND_GLSL } from './bend.js';
import { makeDetailTexture } from './textures.js';
import { addGrit, LO } from './model_fx.js';
import { makeFarSun } from './atmos.js';   /* LIGHT AND AIR */
import { FarSea, guestTop } from './farsea.js';   /* OPEN SEA */
import { Shore, tilesGen, SURF_GLSL, SEA_GLSL, SHORE_VERT } from './shore.js'; import { WX } from './wx.js'; import { Beach, sandShader, sandGrit } from './beach.js'; import { UW, UW_GLSL } from './deepblue.js';   /* SHORE: the sea seen from the beach */
import { BLAST_GLSL, blastUniforms } from './nuke_sea.js';   // ---- ATOMIC SEA ---- the wave an atomic blast drives across the sea

export const SEA = 0;
export const FAR_E = 5200;   /* OPEN SEA: half extent of the coarse map of the far floor (m) */
export const PLAT = 4;

export const MOODS = {
  day: {
    name: 'Day', elev: 41, sunColor: 0xffecc8, sunI: 5.2, hemiSky: 0xacc6e8, hemiGround: 0x8a7658, hemiI: 0.72, fog: 0xb4d0ec, skyTop: 0x2a78d6, skyHor: 0xbddcf6, skyGround: 0x8a9aa8,
    glow: 0, exposure: 1.0, bloom: 0.22, cloud: 0.8, stars: 0, deep: 0x0a4668, shallow: 0x35bccb, env: 0.72, cloudCol: 0xffffff,
  },
  sunset: {
    name: 'Sunset', elev: 14, sunColor: 0xff9448, sunI: 6.2, hemiSky: 0x6888dc, hemiGround: 0x6a5450, hemiI: 1.1, fog: 0xd09a8c, skyTop: 0x34498e, skyHor: 0xffa066, skyGround: 0x6a5060,
    glow: 0.5, exposure: 1.1, bloom: 0.42, cloud: 0.9, stars: 0.1, deep: 0x16385a, shallow: 0x70a0a8, env: 0.55, cloudCol: 0xffc8a0,
    street: { hemiSky: 0x5a9ee0, hemiGround: 0x74543c, hemiI: 1.8, sunI: 6.2, env: 0.36 },   /* the home island: cool sky light from above in the shade; the warmth comes back from the lit walls (js/bounce.js) */
  },
  night: {
    name: 'Night', elev: 42, sunColor: 0x9cb8ff, sunI: 1.1, hemiSky: 0x2a3e78, hemiGround: 0x141a2c, hemiI: 1.0, fog: 0x0b1632, skyTop: 0x020610, skyHor: 0x16294d, skyGround: 0x0a1020,
    glow: 1.25, exposure: 1.25, bloom: 0.5, cloud: 0.3, stars: 1, deep: 0x02101c, shallow: 0x18465c, env: 0.4, cloudCol: 0x6a7aa8,
    /* ---- NIGHT ---- the home island (streets, houses, the beach) gets a brighter, cooler moonlit ambient than the bare mood above: asphalt, pavements and walls stay readable
       between the lamp pools. The bigger scales (TierWorld) keep the values above. */
    street: { hemiSky: 0x64789e, hemiGround: 0x3a3e50, hemiI: 1.75, sunI: 2.1 },
  },
};

const SKY_VERT = `varying vec3 vDir; void main(){ vDir = normalize(position); vec4 p = modelViewMatrix*vec4(position,1.); gl_Position = projectionMatrix*p; gl_Position.z = gl_Position.w; }`;
// MARKERS: /*@name*/ in the two shaders below are the places where the stages after the city put their own lines in (js/tiers/skydeck.js): keep them when a line moves.
const SKY_FRAG = `
varying vec3 vDir; uniform vec3 uTop,uHor,uGround,uSunDir,uSunCol,uCloudCol,uFogCol; uniform float uTime,uStars,uCloud,uBelow,uDisc;
${UW_GLSL}
float h21(vec2 p){ p=fract(p*vec2(123.34,456.21)); p+=dot(p,p+45.32); return fract(p.x*p.y); }
float vn(vec2 p){ vec2 i=floor(p),f=fract(p); f=f*f*(3.-2.*f); return mix(mix(h21(i),h21(i+vec2(1,0)),f.x),mix(h21(i+vec2(0,1)),h21(i+vec2(1,1)),f.x),f.y); }
float fbm(vec2 p){ float a=.5,s=0.; for(int i=0;i<5;i++){ s+=a*vn(p); p=p*2.03+17.1; a*=.5; } return s; }
/*@decl*/
void main(){
  vec3 d = normalize(vDir); float h = d.y; if (uUw.x > 0.) { gl_FragColor = vec4(uwWater(d, 1.), 1.); return; }   /* the lens is under water (js/deepblue.js) */ /*@hor*/
  vec3 col = mix(uHor, uTop, pow(max(h,0.), 0.42));
  col = mix(col, uGround, smoothstep(0.0,-0.25,h));
  col = mix(col, uFogCol, uBelow*smoothstep(0.0,-0.004,h));   // far-clipped water (camera.far = 2.4/fogDen): below the horizon show the fog colour the water would have had (uBelow = 0: unchanged)
  /*@air*/
  float s = max(dot(d,uSunDir),0.);
  col += uSunCol*(pow(s,6.)*0.22 + pow(s,64.)*0.5*(0.3+0.7*uDisc) + pow(s,900.)*3.0*uDisc);
  col += uSunCol*smoothstep(0.9993,0.9998,s)*10.*uDisc;   /* uDisc 0: the picture the water mirrors, it makes the sun's glitter itself (js/shore.js) */
  if(h>-0.02){
    vec2 p = d.xz/(max(h,0.)+0.18)*0.9 + vec2(uTime*0.006,uTime*0.003);
#ifdef DM_HI
    /* ---- GFX ---- clouds with shape: a warped field, lit from the sun's side (the same field sampled a step toward the sun says how much cloud is in the way), dark cores, bright rims, and a thin high layer */
    vec2 q = p*1.3; float w = fbm(q*0.45+3.1); vec2 qw = q + (w-0.5)*1.5; float c0 = fbm(qw);
    float ov = clamp(uCloud-1.,0.,1.) /* WEATHER: above 1 the sky is overcast: the gaps close, the undersides stay uneven */, uc = min(uCloud,1.); float c = smoothstep(0.46-0.5*ov,0.80-0.42*ov,c0), c1 = fbm(qw + uSunDir.xz*0.3);
    float lit = clamp(0.55 + (c0-c1)*3.2, 0., 1.), a = c*uc*smoothstep(0.0,0.22-0.12*ov,h);
    vec3 cc = uCloudCol*(0.4+0.72*lit) * mix(1.0, 0.74, smoothstep(0.62-0.3*ov,0.95-0.25*ov,c0)) + uSunCol*(pow(s,5.)*0.35 + pow(s,24.)*0.5*(1.-c));
    float ci = fbm(p*vec2(0.3,1.5)+vec2(11.0,uTime*0.002)); ci = smoothstep(0.56,0.92,ci)*0.3*uc*(1.-ov)*smoothstep(0.06,0.45,h);
    col = mix(col, mix(col, uCloudCol*1.05, 0.85), ci);
    col = mix(col, cc, a*(0.92+0.08*ov));
#else
    float ov = clamp(uCloud-1.,0.,1.); float c = fbm(p*1.3); c = smoothstep(0.48-0.5*ov,0.82-0.4*ov,c)*min(uCloud,1.)*smoothstep(0.0,0.22,h);
    vec3 cc = uCloudCol*(0.55+0.55*pow(s,3.)) + uSunCol*pow(s,5.)*0.35;
    col = mix(col, cc, c*(0.85+0.13*ov));
#endif
  }
  if(uStars>0.01 && h>0.){
    vec2 sp = d.xz/(h+0.4)*180.; vec2 id = floor(sp); float r = h21(id); float tw = step(0.985,r)*smoothstep(0.5,0.,length(fract(sp)-.5));
    col += vec3(.9,.95,1.)*tw*uStars*(0.6+0.4*sin(uTime*2.+r*50.))*smoothstep(0.,0.15,h);
  }
  gl_FragColor = vec4(col,1.);
}`;

// ONE SEA AT EVERY SIZE: uU is the sea's length unit (1 in the city; it grows with a monster bigger than the city's reference size, in steps: uVA / uVB are the
// units of the current and the previous step, cross-faded by uMix). Every metric constant below is measured in that unit, so the sea of a world that is the
// old one scaled down looks exactly like the old sea.
const WATER_VERT = `
#ifdef DM_SHORE
varying vec2 vP; varying float vGr; uniform vec4 uPc, uPd; uniform float uCell;
#endif
uniform float uTime,uSc,uAmp,uU,uVA,uVB,uMix; uniform vec3 uSunDir; varying vec3 vWorld,vView,vSun;
${BEND_GLSL}
${BLAST_GLSL}
#ifdef DM_SHORE
${SURF_GLSL}
#endif
float swell(vec2 p){ return sin(p.x*0.011+uTime*0.6)*0.32 + sin(p.y*0.017-uTime*0.5+p.x*0.004)*0.26 + sin((p.x+p.y)*0.031+uTime*0.9)*0.11; }
void main(){ vec4 wp = modelMatrix*vec4(position,1.);
  float dcam = length(wp.xz - cameraPosition.xz)/uU;
  float fade = 1. - smoothstep(600.,1800.,dcam);
  float h = swell(wp.xz/uVA); if (uMix > 0.002) h = mix(h, swell(wp.xz/uVB), uMix);
  wp.y += h*fade*uAmp; { vec2 bg; float bf; wp.y += dmBlast(wp.xz, uTime, bg, bf); } vWorld = wp.xyz;   // ---- ATOMIC SEA ----
#ifdef DM_SHORE
  vP = wp.xz; vGr = 0.; if (uSfA.w > 0. && fade > 0. && uSfB.w > 0.01 /* the calm swell is a hand high: only the fan near the lens carries it */) { float si = swIn(coastAt(vP).s); if (si > 0.) wp.y += swell2(vP).x*si*fade*uSfA.w*1.55*uSfB.w; } vWorld.y = wp.y;
#endif
  // on the globe the sea is lit and seen in its own flat frame: the view ray and the sun are brought back into it
  vec3 bp = dmBendP(wp.xyz); vView = dmFlatV(cameraPosition - bp, wp.xyz); vSun = dmBend.x > 0. ? normalize(dmFlatV(uSunDir, wp.xyz)) : uSunDir;
  gl_Position = projectionMatrix*viewMatrix*vec4(bp,1.);
#ifdef DM_SHORE
  if (uSfA.w > 0. && uPd.y > 0. && length(vP - uPc.xy) < uPd.y*0.985*(1. - clamp(uPd.y*0.0025/max(cameraPosition.y, 0.05), 0.03, 0.35)) - uCell) { float z = uCell - uCell; gl_Position = vec4(z/z); }   /* wholly under the fan (or beside the picture): not a pixel of it is shaded */
#endif
}`;
export const ISL_MAX = 16;
export const WMON = 6, WRIP = 16, WMON_LITE = 3, WRIP_LITE = 6;   // ---- WATER TOUCH ---- bodies and rings the sea shader reacts to (phones: fewer)
const WATER_FRAG = `
precision highp sampler2DArray;
varying vec3 vWorld,vView,vSun; uniform sampler2D uDepthTex,uSeaTex,uSea2Tex,uSea3Tex,uBathy; uniform vec3 uBathyA; uniform float uMpu; uniform vec3 uSeaA,uSea2A,uSea3A; uniform float uDepthK,uExt,uTime,uFogDen,uNight,uScale,uSc,uU,uKA,uKB,uWA,uWB,uMix,uCalm,uGale; uniform vec3 uSunDir,uSunCol,uSkyTop,uSkyHor,uDeep,uShallow,uFogCol;
uniform sampler2DArray uIslTex; uniform vec4 uIslA[${ISL_MAX}]; uniform float uIslK[${ISL_MAX}]; uniform int uIslN;
// ---- WATER TOUCH ---- things standing in the sea: uMon = x, z, waterline radius, how deep in (0..1); uMonV = heading x, z, speed (0..1.3), phase. uRip = x, z, birth time, size (rings spreading from steps and splashes)
uniform vec4 uMon[WMON]; uniform vec4 uMonV[WMON]; uniform vec4 uRip[WRIP]; uniform int uMonN, uRipN; uniform vec4 uTB;   /* a circle round all of them */
${BLAST_GLSL}
float h21(vec2 p){ p=fract(p*vec2(123.34,456.21)); p+=dot(p,p+45.32); return fract(p.x*p.y); }
float vn(vec2 p){ vec2 i=floor(p),f=fract(p); f=f*f*(3.-2.*f); return mix(mix(h21(i),h21(i+vec2(1,0)),f.x),mix(h21(i+vec2(0,1)),h21(i+vec2(1,1)),f.x),f.y); }
// THE SURFACE: one tile of random waves (js/shore.js tilesGen: 64 of them, the same the beach uses), laid three times, turned and at sizes that share no divisor, in patches of wind and of calm: no train
// of waves reads as a ruler line and nothing repeats in sight. x = height, yz = slope. SIZE-STEADY: the pattern scale is constant between size levels (uK*) and cross-fades at a level change.
uniform sampler2D uRipT;
vec3 seaw(vec2 p, float t, float px){   // px: size of a pixel in p units; what is finer than a pixel is averaged away by the tile's smaller copies instead of shimmering
  float w = 0.55 + 0.9*vn(p*0.021 + vec2(t*0.013, 3.1)), l = log2(max(px, 1e-5)) + 8.; vec3 o;
  vec3 a = textureLod(uRipT, vec2(0.94*p.x + 0.34*p.y, -0.34*p.x + 0.94*p.y)/61. + vec2(-0.012, 0.004)*t, l - 5.93).rgb; o = vec3(a.b*61., 0.94*a.x - 0.34*a.y, 0.34*a.x + 0.94*a.y)*0.17;
  a = textureLod(uRipT, vec2(0.62*p.x - 0.785*p.y, 0.785*p.x + 0.62*p.y)/22.3 + vec2(-0.028, -0.009)*t, l - 4.48).rgb; o += vec3(a.b*22.3, 0.62*a.x + 0.785*a.y, -0.785*a.x + 0.62*a.y)*0.16*w;
  a = textureLod(uRipT, vec2(0.21*p.x + 0.978*p.y, -0.978*p.x + 0.21*p.y)/7.1 + vec2(-0.07, 0.03)*t, l - 2.83).rgb; o += vec3(a.b*7.1, 0.21*a.x - 0.978*a.y, 0.978*a.x + 0.21*a.y)*0.13*w;
  return o*vec3(1.5, 1., 1.); }
// foam is lace, not paint: two drifting noise fields multiplied and thresholded
float lace(vec2 p, float t, float px){ float a = vn(p*1.35+vec2(t*0.11,-t*0.07)), b = vn(p*2.9-vec2(t*0.09,t*0.13)+a*1.7); return mix(smoothstep(0.16,0.42,a*b+0.12*b), 0.42, smoothstep(0.08,0.4,px)); }
// ---- WATER TOUCH ---- foam collar, bow wave, V wake and spreading rings of everything that stands or moves in the water; lf: lace
void touchW(float t, float lf, inout vec2 tN, inout float tFoam, inout float tDark){
  for (int i = 0; i < WMON; i++) { if (i >= uMonN) break; vec4 m = uMon[i]; vec2 q = vWorld.xz - m.xy; float r = m.z, d = length(q); if (d > max(r*16., uMonV[i].w*26.)) continue; float k = m.w; vec2 rd = q/max(d,1e-5);
    float rr = (d-r)/r;
    float collar = exp(-(rr-0.05)*(rr-0.05)/0.05)*(0.35+0.65*lf)*(0.75+0.25*sin(t*2.3+float(i)));                                    // broken foam hugging the body
    float ring = sin(rr*8.5 - t*5.2 + float(i)*2.1)*exp(-max(rr,0.)*1.25)*step(-0.3,rr);         // rings it pushes out all the time
    tN += rd*ring*0.85*k; tDark += smoothstep(1.8,0.,rr)*0.5*k;
    vec4 v = uMonV[i]; float sp = v.z;
    if (sp > 0.02) { float sa = dot(q,-v.xy), l = abs(q.x*v.y - q.y*v.x), B = max(v.w, r);   /* B: the whole body, r: what parts the water (a swimmer's head) */
      if (sa > 0.) { float sn = sa/B, go = min(sp*1.4, 1.)*k, w = r*0.85 + 0.32*sa, aw = 0.07*B + 0.05*sa, x = w - l, on = smoothstep(0., 0.35, sn);
        float len = exp(-sn/(1.6 + 4.2*sp))*on, prof = x > 0. ? exp(-x/(aw*1.5)) : smoothstep(-0.4*aw, 0., x);
        float fe = 0.5 + 0.5*sin((sa*0.8 + l*1.7)/B*4.2 - t*1.7), arm = prof*len*(0.35 + 0.65*smoothstep(0.25, 0.8, fe));   /* the two arms: rows of short crests, one behind the other, soft on the inside */
        float tw = B*(0.30 + 0.055*sn), trail = smoothstep(tw, tw*0.25, l)*exp(-sn/(1.8 + 5.5*sp))*on;   /* the water it has churned up lies behind it for a long while */
        float inV = smoothstep(w*1.05, w*0.5, l)*len;
        tFoam += (arm*0.62*(0.4 + 0.6*lf) + trail*(0.45 + 0.4*lf))*go; tDark += trail*0.25*go;
        tN += (rd*arm*cos((sa*0.8 + l*1.7)/B*4.2 - t*1.7)*0.9 - v.xy*inV*sin(sn*4.2 - t*2.6)*0.45)*go; } }
    if (sp > 0.02) {
      float bow = smoothstep(0.75, 0.05, rr)*step(-0.2,rr)*max(dot(rd,v.xy),0.)*sp; tFoam += bow*(0.35+0.65*lf)*0.8*k; }   // piled up in front
    tFoam += collar*0.9*k; }
  for (int i = 0; i < WRIP; i++) { if (i >= uRipN) break; vec4 rp = uRip[i]; float age = t - rp.z, sz = rp.w; if (age < 0. || age > 3.6 || sz <= 0.) continue; vec2 q = vWorld.xz - rp.xy; float d = length(q);
    float rad = sz*(0.35+age*1.9), wd = sz*(0.22+age*0.3), x = (d-rad)/wd; if (abs(x) > 3.) continue; float env = exp(-x*x)*exp(-age*1.05)*smoothstep(0.,0.12,age);
    tN += (q/max(d,1e-5))*sin(x*3.1416)*env*1.1; tFoam += env*smoothstep(1.5,0.1,age)*0.55*(0.3+0.7*lf); }
}
#ifdef DM_SHORE
${SEA_GLSL}
#endif
/*@decl*/
void main(){
  vec3 V = vView; float dist = length(V); V /= dist; float dM = dist/uU;
  float t = uTime;
#ifdef DM_SHORE
  vec4 shc = vec4(0.);
  if (uSfA.w > 0.) {   /* SHORE: the sea seen from the beach (js/shore.js); below, the look of the open sea takes over with the hero's size */
    gX = dFdx(vP); gY = dFdy(vP);
#ifdef DM_FAN
    if (!inFan(vP, 1.)) discard;
    float gd = vGr;
#else
    if (inFan(vP, 1. - clamp(uPd.y*0.0025/max(cameraPosition.y, 0.05), 0.03, 0.35) /* two pixels of overlap */)) discard;
    vec2 uv0 = vP/(2.*uExt)+0.5; float gd = (uv0.x>0.&&uv0.x<1.&&uv0.y>0.&&uv0.y<1.) ? texture2D(uDepthTex, uv0).r*uDepthK : -60.; if (uSea3A.z > 0.) { vec2 sv = vP/(2.*uSea3A.x)+0.5; if (sv.x>0.&&sv.x<1.&&sv.y>0.&&sv.y<1.) gd = max(gd, texture2D(uSea3Tex, sv).r*uSea3A.y); }
#endif
    float sF = 0., sD = 0., bF = 0.; vec2 sN = vec2(0.), bN = vec2(0.); if (uMonN + uRipN > 0 && distance(vP, uTB.xy) < uTB.z) touchW(t, 0.75, sN, sF, sD); dmBlast(vP, t, bN, bF);
#if defined(DM_FAN) && defined(DM_MID)
    shc = plainSea(V, sN, sF, sD, bN, bF); if (uSfA.w >= 1.) { gl_FragColor = shc; return; }
#else
    shc = shoreSea(V, dist, gd, sN, sF, sD, bN, bF); float f0 = 1.-exp(-pow(dist*uFogDen,2.)); shc = vec4(mix(shc.rgb, uFogCol*shc.a, f0), shc.a); f0 = 1.-exp(-pow(dist/(4600. - 3300.*min(uGale, 1.)), 1.7)); if (f0 > 0.004) shc.rgb = mix(shc.rgb, skyAt(vec3(-V.x, 0.02, -V.z), 0.01)*shc.a, f0);   /* the far sea melts into the haze over the horizon */
#endif
    if (uSfA.w >= 1.) { gl_FragColor = shc; return; }
  }
#endif
  vec2 PA = vWorld.xz*uScale*uKA;
  float pxA = max(length(dFdx(PA)), length(dFdy(PA)));
  vec3 sw = vec3(0.); float lc = 0.; /*@waves*/{ sw = seaw(PA, t, pxA); lc = lace(PA, t, pxA);
  if (uMix > 0.002) { vec2 PB = vWorld.xz*uScale*uKB; float pxB = pxA*uKB/uKA; sw = mix(sw, seaw(PB, t, pxB), uMix); lc = mix(lc, lace(PB, t, pxB), uMix); } }
  float w0 = sw.x*0.55+0.5;
  float rough = mix(1.0, 0.22, smoothstep(40.,900.,dM))*(1.-0.9*uCalm);   // uCalm: the sea of a whole planet, seen from space
  vec2 slope = sw.yz*1.05*rough; if (uGale > 0.) slope *= 1.+0.6*uGale;   // WEATHER: a heavy sea is steeper and breaks
  // ---- WATER TOUCH ----
  float tFoam = 0.; vec2 tN = vec2(0.); float tDark = 0.; float lf = lc; /*@near*/ if (uMonN + uRipN > 0) lf = 0.45*lc + 0.55*lace(PA*2.6+vec2(3.7,9.1), t*1.4, pxA*2.6);   // finer lace for foam made by bodies
  touchW(t, lf, tN, tFoam, tDark);
  { vec2 bg; float bf; dmBlast(vWorld.xz, t, bg, bf); tN += bg; tFoam += bf*(0.35+0.65*lf); }   // ---- ATOMIC SEA ---- the blast wave's slope and white water (js/nuke_sea.js)
  /*@touch*/ slope += tN*mix(1., 0.4, smoothstep(40.,900.,dM));
  /*@normal*/
  vec3 N = normalize(vec3(-slope.x, 1., -slope.y));
  vec2 uv = vWorld.xz/(2.*uExt)+0.5;
  float th = (uExt>0.&&uv.x>0.&&uv.x<1.&&uv.y>0.&&uv.y<1.) ? texture2D(uDepthTex, uv).r*uDepthK : -60.*uU;
  // islands that are not part of this world's own height grid (the islands of a sea world; the far islands of the next, bigger world shown before the growth): the nearest
  // ${ISL_MAX} have a fine depth layer each, every island is in the coarse depth texture of its sea (uSeaA / uSea2A: half extent, value scale, on). Where a fine layer covers the
  // point the coarse one is not used (its blur would fatten the shore).
  float tf = -1e6; /*@isles*/
  for (int i = 0; i < ${ISL_MAX}; i++) { if (i >= uIslN) break; /*@isle*/ if (uIslK[i] <= 0.) continue; vec4 a = uIslA[i]; vec2 d = vWorld.xz - a.xy; vec2 q = vec2(d.x*a.z - d.y*a.w, d.x*a.w + d.y*a.z) + 0.5;
    if (q.x>0.&&q.x<1.&&q.y>0.&&q.y<1.) tf = max(tf, texture(uIslTex, vec3(q, float(i))).r*uIslK[i]); }
  if (tf > -1e5) th = max(th, tf);
  else {
    if (uSeaA.z > 0.) { vec2 sv = vWorld.xz/(2.*uSeaA.x)+0.5; if (sv.x>0.&&sv.x<1.&&sv.y>0.&&sv.y<1.) th = max(th, texture2D(uSeaTex, sv).r*uSeaA.y); }
    if (uSea2A.z > 0.) { vec2 sv = vWorld.xz/(2.*uSea2A.x)+0.5; if (sv.x>0.&&sv.x<1.&&sv.y>0.&&sv.y<1.) th = max(th, texture2D(uSea2Tex, sv).r*uSea2A.y); }
    if (uSea3A.z > 0.) { vec2 sv = vWorld.xz/(2.*uSea3A.x)+0.5; if (sv.x>0.&&sv.x<1.&&sv.y>0.&&sv.y<1.) th = max(th, texture2D(uSea3Tex, sv).r*uSea3A.y); }
  }
  float depth = max(-th, 0.);
  // ---- DEEP SEA ---- the depth in real metres (uMpu: metres per unit); out past the shallows a sea world's floor grid (uBathy) knows the real ocean, kilometres down
  float dR = depth*uMpu;
  if (uBathyA.z > 0.) { vec2 bv = vWorld.xz/(2.*uBathyA.x)+0.5; if (uBathyA.z>1.5||(bv.x>0.&&bv.x<1.&&bv.y>0.&&bv.y<1.)) dR = mix(dR, max(dR, max(-texture2D(uBathy, bv).r*uBathyA.y, 0.)*uMpu), smoothstep(15.,45.,dR)); }
  float fres = 0.03 + 0.97*pow(1.-max(dot(N,V),0.), 5.);
  vec3 R = reflect(-V, N); R.y = abs(R.y);
  vec3 sky = mix(uSkyHor, uSkyTop, pow(clamp(R.y,0.,1.), 0.45));
  vec3 L = normalize(vSun); float s = max(dot(R,L),0.);
  // sun on the water: a soft sheen, a tight core, and glitter where single facets catch it (near the camera only: it aliases far away)
  float glit = pow(s, 90.)*smoothstep(0.62,0.9, vn(PA*5.5+sw.yz*3.+t*0.6))*(1.-smoothstep(60.,400.,dM));
  sky += uSunCol*(pow(s,60.)*0.9 + pow(s,500.)*5. + pow(s,8.)*0.08 + glit*3.)*(1.-0.85*uCalm);
  float dS = depth/uSc;
  // body colour by depth: clear shallows over the sand, a saturated mid band, then the deep
  vec3 mid = mix(uShallow, uDeep, 0.52)*vec3(0.82,1.06,1.08);
  vec3 body = mix(mix(uShallow, mid, smoothstep(0.3,5.5,dS)), uDeep, smoothstep(4.,24.,dS));
  body = mix(body, uDeep*vec3(0.42,0.56,0.8), 0.82*smoothstep(3.4, 8.5, log(max(dR, 1.))));   // ---- DEEP SEA ---- past ~30 m the blue keeps deepening, down to the abyss (~5 km)
  body *= 1. - 0.28*tDark*(1.-uCalm);                                             // stirred water is darker around a body
  // light through the backs of the waves, towards the sun
  float sss = pow(max(dot(V, normalize(vec3(-L.x, 0.25, -L.z))), 0.), 3.)*smoothstep(0.35,0.95,w0)*(1.-uNight)*(1.-uCalm);
  body += mix(uShallow, vec3(0.55,1.,0.9), 0.4)*sss*0.22;
  float wob = 0.5; /*@near*/ { wob = vn(vWorld.xz*0.35*uWA+t*0.2); if (uMix > 0.002) wob = mix(wob, vn(vWorld.xz*0.35*uWB+t*0.2), uMix); }
  // the shore: a wash that runs up and falls back, and bands of lace peeling off it
  float swash = 0.5+0.5*sin(t*0.9 + wob*4.);
  float foamBand = smoothstep(3.4,0.,dS + wob*0.8)*(0.4+0.6*sin(dS*2.6 - t*1.8 + wob*5.));
  float foamEdge = smoothstep(0.75+0.5*swash,0.,dS+wob*0.4);
  float crest = smoothstep(0.86,1.0, w0 + (lc-0.5)*0.16 + wob*0.08)*0.34*lc*(1.-smoothstep(160.,700.,dM))*(1.-uCalm); if (uGale > 0.) crest += uGale*smoothstep(0.66,0.95, w0 + (lc-0.5)*0.3 + wob*0.12)*0.5*lc*(1.-smoothstep(260.,1100.,dM));
  /*@foam*/
  float foam = clamp(foamBand*0.7*(0.35+0.65*lc) + foamEdge*0.9*(0.6+0.4*lc) + crest + tFoam*(1.-uCalm), 0., 1.);
  // light netting on the sand under clear shallows
  float cau = 0.; /*@near*/ cau = vn(PA*1.7 + slope*2.2 + vec2(t*0.23,-t*0.19)); cau = smoothstep(0.34,0.5,cau)*smoothstep(0.66,0.5,cau);
  body += uSunCol*cau*0.20*(1.-smoothstep(0.2,5.,dS))*(1.-uNight)*(1.-uCalm);
  vec3 col = mix(body, sky, fres);
  vec3 foamCol = vec3(0.93,0.97,1.0)*(0.35+0.65*(1.-uNight*0.8))*max(max(uSunCol.r,uSunCol.g),0.25)*0.52 + sky*0.2;
  col = mix(col, foamCol, foam);
  /*@light*/
  float alpha = clamp(0.26 + 0.71*(1.-exp(-depth/uU*0.62)), 0., 0.97);
  alpha = max(alpha, max(foam*0.95, fres*0.6));
  float f = 1.-exp(-pow(dist*uFogDen,2.)); col = mix(col, uFogCol, f);
#ifdef DM_SHORE
  gl_FragColor = mix(vec4(col*alpha, alpha), shc, uSfA.w);
#else
  gl_FragColor = vec4(col, alpha);
#endif
}`;

const T_SAND = new THREE.Color(0xd8c48e), T_WET = new THREE.Color(0x9c8c64), T_GRASS = new THREE.Color(0x5f8f3e), T_GRASS2 = new THREE.Color(0x4a7a34), T_FOREST = new THREE.Color(0x2f5a2c), T_ROCK = new THREE.Color(0x77736a), T_UNDER = new THREE.Color(0x7aa8a0), T_DEEP = new THREE.Color(0x24506a);
/** vertex colour of the island terrain at (x, z): height h, slope. One function for the city island and for every miniature island of the bigger worlds (js/tiers/mini.js). */
export function terrainColor(n, x, z, h, slope, c) {
  const noise = h >= 2.2 ? n.fbm(x * 0.03, z * 0.03, 3) * 0.5 + 0.5 : 0, fine = n.n2(x * 0.3, z * 0.3) * 0.08;   // the grass-mix noise is only used above 2.2 m (~80 % of the grid is sea)
  if (h < -0.3) c.copy(T_UNDER).lerp(T_DEEP, smoothstep(2, 30, -h));
  else if (h < 0.5) c.copy(T_WET).lerp(T_SAND, smoothstep(-0.3, 0.5, h));
  else if (h < 2.2) c.copy(T_SAND).lerp(T_GRASS, smoothstep(1.6, 2.2, h) * 0.8);
  else { c.copy(T_GRASS).lerp(T_GRASS2, noise); if (h > PLAT + 5) c.lerp(T_FOREST, smoothstep(PLAT + 5, PLAT + 15, h) * (0.4 + 0.6 * noise)); }
  if (h > PLAT + 1 && slope > 0.5) c.lerp(T_ROCK, smoothstep(0.5, 0.9, slope)); if (h > PLAT + 28) c.lerp(T_ROCK, smoothstep(PLAT + 28, PLAT + 40, h) * 0.7);
  c.multiplyScalar(1 + fine); return c;
}
/** the beach of the first island (js/beach.js paints finer sand over it on Medium and up). The detail map takes two thirds of the light, so these are brighter than 1: with the colours above the beach was
 *  dark mud, and where the fine sand ends, toward the grass and under the edge of the sea, it showed as a black border. dim: at night */
const B_DRY = [1.55, 1.24, 0.80], B_WET = [1.05, 0.84, 0.55], B_SUB = [0.62, 0.74, 0.62];
export function beachColor(h, c, dim, n = 0) {
  { const d = clamp(smoothstep(4.4, 2.3, h) * smoothstep(1.5, 2.2, h) * (0.62 + 0.55 * n), 0, 0.85); if (d > 0) { c.r += (0.62 * dim - c.r) * d; c.g += (0.61 * dim - c.g) * d; c.b += (0.27 * dim - c.b) * d; } }   /* dry dune grass between the sand and the dark green */
  const k = smoothstep(2.2, 1.7, h) * smoothstep(-7, -2, h); if (k <= 0) return c; const w = smoothstep(0.55, -0.1, h), s = smoothstep(-0.3, -2.4, h), m = (i) => { const a = B_DRY[i] + (B_WET[i] - B_DRY[i]) * w; return (a + (B_SUB[i] - a) * s) * dim; };
  c.r += (m(0) - c.r) * k; c.g += (m(1) - c.g) * k; c.b += (m(2) - c.b) * k; return c;
}
const T_DRY = new THREE.Color(0x9a8f5e), T_SNOW = new THREE.Color(0xf1f3f5);
/** the same palette on a land far bigger than an island (h in the land's own model metres, top: its highest ground): beach, grass, forest patches, dry highland, rock, snow */
export function landColor(n, x, z, h, slope, c, top = 150) {
  if (h < 2.2) return terrainColor(n, x, z, h, slope, c);
  const a = n.fbm(x * 0.006, z * 0.006, 3) * 0.5 + 0.5, f = n.fbm(x * 0.017 + 31, z * 0.017 + 17, 3) * 0.5 + 0.5, t = h / top;
  c.copy(T_GRASS).lerp(T_GRASS2, a); c.lerp(T_FOREST, smoothstep(0.44, 0.6, f) * 0.9 * (1 - smoothstep(0.42, 0.66, t)));
  c.lerp(T_DRY, smoothstep(0.26, 0.55, t) * 0.55);
  if (slope > 0.3) c.lerp(T_ROCK, smoothstep(0.3, 0.75, slope) * 0.85);
  c.lerp(T_ROCK, smoothstep(0.5, 0.7, t) * 0.8); c.lerp(T_SNOW, smoothstep(0.72, 0.84, t + 0.08 * (a - 0.5)));
  c.multiplyScalar(1 + n.n2(x * 0.3, z * 0.3) * 0.06); return c;
}
/** a flat square frame (half-size H, square hole of half-size h), facing up */
function frameGeo(H, h) {
  const g = new THREE.BufferGeometry(), P = [], I = [], S = 12;
  for (let k = 0; k < 4; k++) { const c = Math.cos(k * Math.PI / 2), s = Math.sin(k * Math.PI / 2);
    for (let i = 0; i <= S; i++) { const t = -1 + 2 * i / S; for (const r of [h, H]) { const x = r, z = t * r; P.push(x * c - z * s, 0, x * s + z * c); } }
    for (let i = 0; i < S; i++) { const a = k * (S + 1) * 2 + i * 2; I.push(a, a + 2, a + 1, a + 1, a + 2, a + 3); } }
  g.setAttribute('position', new THREE.Float32BufferAttribute(P, 3)); g.setAttribute('normal', new THREE.Float32BufferAttribute(P.map((_, i) => i % 3 === 1 ? 1 : 0), 3));
  g.setAttribute('uv', new THREE.Float32BufferAttribute(P.filter((_, i) => i % 3 !== 1).map(v => v / (2 * H) + 0.5), 2)); g.setIndex(I); g.computeBoundingSphere(); return g;
}
/** the sea floor the WATER is drawn with: the island's own heights near its shore, falling away to an abyss toward the edge of the island's grid (round, so no grid outline
 *  shows when a far bigger monster looks down on it). The floor monsters walk on is unchanged. d: distance from the island's centre, E: half size of its grid. */
// ---- DEEP SEA ---- the city's sea floor, s metres off the shore: the beach and the surf as before (5 m deep 50 m out, 46 m at 200 m), a shelf to 69 m at 250 m out, then
// the slope (steep: the whole island is a kilometre across, a real slope would not fit) down to SEA_DMAX. A monster can hide under the surface where the water is
// about 1.5 times its radius deep (js/swim.js), so even the biggest city monster (R 120) finds water deep enough ~350 m off the beach. The colours of the sea
// only see the first ~25 m of depth (world.js WATER_FRAG), so the deeper floor changes nothing on screen.
export const SHELF_S = 250, SEA_DMAX = 600;
export const seaDepth = (s) => (s <= SHELF_S ? 0.05 * s + 0.0009 * s * s : Math.min(SEA_DMAX, 68.75 + 0.5 * (s - SHELF_S) + 0.006 * (s - SHELF_S) * (s - SHELF_S)));
export const abyss = (h, d, E, t0 = 0.6) => { if (h >= 0) return h; const t = (d / E - t0) / (0.98 - t0); if (t <= 0) return h; const u = t > 1 ? 1 : t; return Math.max(-30000, h * (1 + 500 * u * u * u)); };
let _islDummy = null;
const islDummy = () => { if (!_islDummy) { _islDummy = new THREE.DataArrayTexture(new Uint16Array([THREE.DataUtils.toHalfFloat(-60)]), 1, 1, 1); _islDummy.format = THREE.RedFormat; _islDummy.type = THREE.HalfFloatType; _islDummy.minFilter = _islDummy.magFilter = THREE.LinearFilter; _islDummy.needsUpdate = true; } return _islDummy; };
export class World {
  constructor(seed, opts = {}) {
    this.seed = seed; this.opts = opts; this.noise = new Noise(seed); this.rng = new RNG(seed ^ 0x9e3779b9);
    this.sizeMul = opts.sizeMul ?? 1;
    this.scale = opts.scale ?? 1;                // ---- CITY ---- island scale (desktop default 1.45 -> ~2.1x the land area of the original island; mobile 1)
    this.R0 = 560 * Math.pow(this.sizeMul, 0.85) * this.scale;
    // height grid: the original island keeps its 1150 m / 4 m grid; a bigger one grows the grid so the coast (<= ~1.42 R0) never reaches its edge, and uses 5 m cells to keep the build cost in check
    const need = Math.ceil((this.R0 * 1.42 + 260) / 50) * 50;
    if (need <= 1150) { this.E = 1150; this.cs = 4; } else { this.E = need; this.cs = 5; }
    this.N = Math.round((2 * this.E) / this.cs) + 1;
    this.ph1 = this.rng.range(0, TAU); this.ph2 = this.rng.range(0, TAU);
    this.hth = new RNG(((seed * 2654435761) ^ 0x51ed27) >>> 0).range(0, TAU);   // ---- CITY ---- angle of the harbour valley: no hills and a short steep shore, so the street grid reaches the sea there
    this.moodKey = opts.mood || 'day'; this.mood = MOODS[this.moodKey];
    this.waterSeg = opts.waterSeg ?? 340;        // inner water plane grid (mobile: 113)
    this.terrainLod = !!opts.terrainLod;         // build the stride-4 LOD index sets + skirts (needed for setTerrainLod)
    if (!opts.defer) this.buildHeights();        // opts.defer: the caller runs buildHeightsGen() in time slices
  }
  coastR(th) {
    const n = this.noise;
    return this.R0 * (1 + 0.27 * n.fbm(Math.cos(th) * 1.25 + 3.1, Math.sin(th) * 1.25 + 7.7, 3) + 0.09 * Math.sin(3 * th + this.ph1) + 0.05 * Math.sin(5 * th + this.ph2));
  }
  harbourW(th) { let a = Math.abs(th - this.hth) % TAU; if (a > Math.PI) a = TAU - a; return 1 - smoothstep(0.14, 0.3, a); }   // ---- CITY ---- 1 inside the harbour valley, 0 outside
  rawHeight(x, z, crIn) {                        // crIn: optional precomputed coastR(atan2(z, x)) (buildHeightsGen interpolates a table: the 3-octave noise in coastR was ~40 % of the grid cost)  ---- CITY ----
    const d = Math.hypot(x, z), th = Math.atan2(z, x), cr = crIn !== undefined ? crIn : this.coastR(th), u = cr - d;
    if (u < 0) return this.far ? this.far.at(x, z, -u) : -seaDepth(-u);   /* ---- DEEP SEA ---- */
    const t = d / cr, hw = this.harbourW(th), ramp = 90 - 74 * hw;   // ---- CITY ---- shore ramp 90 m, in the harbour valley 16 m (a quay-like drop)
    let h = PLAT * smoothstep(0, ramp, u) - 0.0;
    if (u < 90) h = PLAT * smoothstep(0, ramp, u) * (0.96 + 0.04) + 0.15 * this.noise.fbm(x * 0.05, z * 0.05, 2) * smoothstep(0, 30, u);
    const hm = smoothstep(0.62, 0.92, t) * smoothstep(70, 190, u) * (1 - hw);
    if (hm > 0) {
      const ridge = Math.abs(this.noise.fbm(x * 0.0045 + 40, z * 0.0045 + 40, 4));
      const hill = (0.25 + 1.5 * (0.5 + 0.5 * this.noise.fbm(x * 0.006 + 10, z * 0.006 - 20, 3))) * 22;
      h += hm * (hill + ridge * 18 + this.noise.fbm(x * 0.04, z * 0.04, 3) * 3);
    }
    return h;
  }
  buildHeights() { for (const _ of this.buildHeightsGen()); }
  *buildHeightsGen() {                           // yields once per grid row so the caller can slice the 332k height evaluations
    if (!this.def) this.far = new FarSea(this, !!this.opts.isle);   /* OPEN SEA: the floor goes on past the grid */
    const N = this.N, E = this.E, cs = this.cs; this.hg = new Float32Array(N * N);
    const NA = 16384, tab = new Float64Array(NA + 2); for (let k = 0; k <= NA + 1; k++) tab[k] = this.coastR((k / NA) * TAU - Math.PI);   // coast radius table (linear interpolation error < 1e-3 m)
    for (let j = 0; j < N; j++) {
      const z = -E + j * cs;
      for (let i = 0; i < N; i++) {
        const x = -E + i * cs, f = ((Math.atan2(z, x) + Math.PI) / TAU) * NA, k0 = f | 0, w = f - k0;
        this.hg[j * N + i] = this.rawHeight(x, z, tab[k0] * (1 - w) + tab[k0 + 1] * w);
      }
      this.prog = (j + 1) / N; yield;
    }
  }
  heightAt(x, z) {
    const E = this.E, N = this.N, cs = this.cs;
    let fx = (x + E) / cs, fz = (z + E) / cs;
    if (fx < 0 || fz < 0 || fx >= N - 1 || fz >= N - 1) { const h = this.far ? this.far.at(x, z) : -SEA_DMAX; return this.guests ? guestTop(this.guests, x, z, h) : h; }   /* ---- DEEP SEA ---- off the grid: the open sea (js/farsea.js) */
    const i = fx | 0, j = fz | 0; fx -= i; fz -= j; const g = this.hg, k = j * N + i;
    const h = (g[k] * (1 - fx) + g[k + 1] * fx) * (1 - fz) + (g[k + N] * (1 - fx) + g[k + N + 1] * fx) * fz; return this.guests && h < -5 ? guestTop(this.guests, x, z, h) : h;
  }
  slopeAt(x, z) { const e = 2; return Math.hypot(this.heightAt(x + e, z) - this.heightAt(x - e, z), this.heightAt(x, z + e) - this.heightAt(x, z - e)) / (2 * e); }
  inlandDist(x, z) { return this.coastR(Math.atan2(z, x)) - Math.hypot(x, z); }
  isLand(x, z) { return this.heightAt(x, z) > 0.3; }
  /** ---- DEEP SEA ---- depth of the deepest water in this world (local units; js/swim.js: how big a monster can still hide under the surface) */
  deepest() { if (this._deep === undefined && this.hg) { let m = 0; const g = this.hg; for (let i = 0; i < g.length; i++) if (g[i] < m) m = g[i]; this._deep = Math.max(-m, this.far ? this.far.deepest() : 0); } return this._deep || 0; }

  // ---------- visuals ----------
  build(scene, renderer) { for (const _ of this.buildGen(scene, renderer)); }
  *buildGen(scene, renderer) { this.rend = renderer;                   // generator form of build(): yields between phases and per terrain/water row
    const mood = this.mood; this.scene = scene; const group = (this.group = new THREE.Group());
    scene.add(group);
    // lighting
    const lit = (!this.def && mood.street) || mood;   /* ---- NIGHT ---- see MOODS.night.street */
    this.hemi = new THREE.HemisphereLight(lit.hemiSky, lit.hemiGround, lit.hemiI); group.add(this.hemi);
    const sun = (this.sun = new THREE.DirectionalLight(mood.sunColor, lit.sunI)); sun.castShadow = true;
    sun.shadow.mapSize.set(2048, 2048); sun.shadow.bias = -0.0004; sun.shadow.normalBias = 0.6; sun.shadow.radius = 2.2;
    group.add(sun); group.add(sun.target);
    if (this.waterSeg >= 200) { const f = (this.farSun = makeFarSun()); group.add(f); group.add(f.target); }   /* LIGHT AND AIR: after the sun, it is the second shadow light */
    const az = this.opts.sunAz !== undefined ? this.opts.sunAz : this.rng.range(0, TAU), el = (mood.elev * Math.PI) / 180; this.sunAz = az;
    this.sunDir = new THREE.Vector3(Math.cos(az) * Math.cos(el), Math.sin(el), Math.sin(az) * Math.cos(el)).normalize();
    scene.fog = new THREE.FogExp2(mood.fog, 0.0008);

    // sky
    const skyUniforms = {
      uTop: { value: new THREE.Color(mood.skyTop) }, uHor: { value: new THREE.Color(mood.skyHor) }, uGround: { value: new THREE.Color(mood.skyGround) }, uSunDir: { value: this.sunDir },
      uSunCol: { value: new THREE.Color(mood.sunColor).multiplyScalar(this.moodKey === 'night' ? 0.5 : 1.0) }, uCloudCol: { value: new THREE.Color(mood.cloudCol) }, uTime: { value: 0 }, uStars: { value: mood.stars }, uCloud: { value: mood.cloud },
      uFogCol: { value: new THREE.Color(mood.fog) }, uBelow: { value: 0 }, uDisc: { value: 1 }, ...UW,
    };
    this.skyMat = new THREE.ShaderMaterial({ defines: this.waterSeg < 200 ? {} : { DM_HI: 1 }, uniforms: skyUniforms, vertexShader: SKY_VERT, fragmentShader: SKY_FRAG, side: THREE.BackSide, depthWrite: false, depthTest: false, fog: false });
    this.sky = new THREE.Mesh(new THREE.SphereGeometry(10000, 32, 16), this.skyMat); this.sky.renderOrder = -10; this.sky.frustumCulled = false; group.add(this.sky);
    yield;
    this.buildEnv(renderer);                     // environment map from sky
    yield;
    yield* this.buildTerrainGen(group);
    yield* this.buildWaterGen(group);
  }

  buildEnv(renderer) {
    const scene = this.scene, mood = this.mood;
    try {
      const pm = new THREE.PMREMGenerator(renderer); const es = new THREE.Scene();
      const em = new THREE.Mesh(new THREE.SphereGeometry(50, 32, 16), this.skyMat); es.add(em);
      const dt = this.skyMat.depthTest; this.skyMat.depthTest = false;   // late-sky mode must not change the env capture
      const rt = pm.fromScene(es, 0, 1, 200); this.skyMat.depthTest = dt; scene.environment = rt.texture; scene.environmentIntensity = (!this.def && mood.street && mood.street.env) || mood.env; pm.dispose(); em.geometry.dispose();   // the capture sphere is never in the scene, so teardown cannot free it
      this.envRT = rt;
    } catch (e) { console.warn('env failed', e); }
  }
  // after a lost WebGL context the PMREM render target comes back blank: regenerate it (call from the dm-contextrestored handler)
  rebuildEnv(renderer) { this.envRT = null; this.buildEnv(renderer); }   // no dispose(): the old target's GL objects died with the lost context (disposing them logs 3 'object does not belong to this context' warnings)

  // late sky (mobile): draw the sky after the opaque geometry with depth test so covered pixels skip the 5-octave cloud shader
  setLateSky(on) { this.skyMat.depthTest = !!on; this.sky.renderOrder = on ? 10 : -10; }
  // far-clipped water (camera.far = 2.4/fogDen): below the horizon the sky shows the fog colour the water would have had
  setFarClip(on) { this.skyMat.uniforms.uBelow.value = on ? 1 : 0; }

  buildTerrain(group) { for (const _ of this.buildTerrainGen(group)); }
  *buildTerrainGen(group) {
    const N = this.N, E = this.E, cs = this.cs, hg = this.hg;
    const NV = N * N + (this.terrainLod ? 2 * 11 * N : 0);   // + skirt copies of tile-border vertices (only when the LOD index sets are built)
    const pos = new Float32Array(NV * 3), nor = new Float32Array(NV * 3), col = new Float32Array(NV * 3), uv = new Float32Array(NV * 2);
    const c = new THREE.Color(), bdim = this.moodKey === 'night' ? 0.6 : 1;
    for (let j = 0; j < N; j++) { this.prog = 0.1 + 0.6 * (j / N); yield; for (let i = 0; i < N; i++) {
      const k = j * N + i, x = -E + i * cs, z = -E + j * cs, h = hg[k];
      pos[k * 3] = x; pos[k * 3 + 1] = h; pos[k * 3 + 2] = z; uv[k * 2] = x / 14; uv[k * 2 + 1] = z / 14;
      const hl = hg[j * N + Math.max(0, i - 1)], hr = hg[j * N + Math.min(N - 1, i + 1)], hu = hg[Math.max(0, j - 1) * N + i], hd = hg[Math.min(N - 1, j + 1) * N + i];
      const dx = (hr - hl) / (2 * cs), dz = (hd - hu) / (2 * cs); const il = 1 / Math.hypot(dx, 1, dz);
      nor[k * 3] = -dx * il; nor[k * 3 + 1] = il; nor[k * 3 + 2] = -dz * il;
      terrainColor(this.noise, x, z, h, Math.hypot(dx, dz), c); if (!this.def && h < 4.4 && h > -7) { const q = this.noise.n2(x * 0.13, z * 0.13); beachColor(h, c, bdim * (1 + 0.16 * q), q); } col[k * 3] = c.r; col[k * 3 + 1] = c.g; col[k * 3 + 2] = c.b;
    } }
    const posA = new THREE.BufferAttribute(pos, 3), norA = new THREE.BufferAttribute(nor, 3), colA = new THREE.BufferAttribute(col, 3), uvA = new THREE.BufferAttribute(uv, 2);
    { const dt = makeDetailTexture(11, 256, 150, 28); this.terrainMat = new THREE.MeshStandardMaterial({ vertexColors: true, map: dt, bumpMap: this.waterSeg < 200 ? null : dt, bumpScale: 1.4 /* ---- GFX ---- the ground's grain catches the light */, roughness: 0.95, metalness: 0, envMapIntensity: 0.5 }); }
    // ---- SMALL START ---- the terrain detail map repeats every 14 m (5 cm / texel): fine for a 2.5 m monster, a smear for a 23 cm one. Finer copies of the same map
    // fade in as the focus shrinks. Their scales are FIXED (x3, x9, x27 of the base uv); only the blend weights follow the monster's size, so the ground never
    // slides when the monster grows (rescaling the uv itself moved the whole pattern with every bite). All weights are 0 at R >= 1.1: the M3-scale look is untouched.
    this.terrainMat.onBeforeCompile = (sh) => {
      sh.uniforms.uDetW = { value: new THREE.Vector3() }; this.terrainShader = sh;
      sh.fragmentShader = sh.fragmentShader.replace('void main() {', 'uniform vec3 uDetW;\nvoid main() {')
        .replace('#include <map_fragment>', '#include <map_fragment>\n#ifdef USE_MAP\nif (uDetW.x + uDetW.y + uDetW.z > 0.001 DM_NOSAND) { vec3 iv = 1.0 / max(textureLod(map, vec2(0.5), 8.0).rgb, vec3(0.02)); vec3 c1 = clamp(texture2D(map, vMapUv * 3.0).rgb * iv, 0.45, 1.9), c2 = clamp(texture2D(map, vMapUv * 9.0 + 0.37).rgb * iv, 0.45, 1.9), c3 = clamp(texture2D(map, vMapUv * 27.0 + 0.71).rgb * iv, 0.45, 1.9); diffuseColor.rgb *= mix(vec3(1.0), c1, uDetW.x) * mix(vec3(1.0), c2, uDetW.y) * mix(vec3(1.0), c3, uDetW.z); }\n#endif');
      sh.fragmentShader = sh.fragmentShader.replace('DM_NOSAND', this.shore ? '&& ( uSandK < 0.5 || vSandW.y > 1.1 || vSandW.y < -0.8 )' : '');   /* sand has grains of its own */
      if (this.shore) sandShader(sh, this.shore);   /* SHORE */
      else if (!this.def) { sh.uniforms.uUw = UW.uUw; sh.vertexShader = sh.vertexShader.replace('#include <common>', '#include <common>\nvarying vec3 vUwW;').replace('#include <project_vertex>', '#include <project_vertex>\n vUwW = ( modelMatrix * vec4( transformed, 1.0 ) ).xyz;');
        sh.fragmentShader = sh.fragmentShader.replace('void main() {', 'uniform vec4 uUw; varying vec3 vUwW;\nvoid main() {\n if ( uUw.x > 0. && vUwW.y + 0.4 * sin( vUwW.x * 0.41 + sin( vUwW.z * 0.23 ) ) < -2.8 ) discard;'); }   /* seen from under water the sea life's own floor takes over, as in js/beach.js */
    };
    this.terrainMat.customProgramCacheKey = () => 'terrain' + (this.shore ? 'S' + (this.shore.lite ? 'L' : this.shore.mid ? 'M' : '') : this.def ? '' : 'U');
    if (this.waterSeg >= 200) addGrit(this.terrainMat, { amp: 0.2, relief: 0.55, key: 'terrain' }); { const M = this.terrainMat, pb = M.onBeforeCompile; M.onBeforeCompile = (sh, r) => { pb.call(M, sh, r); if (this.shore) sandGrit(sh); }; }   /* ---- GFX ---- sand and soil with grains at every size */
    this.terrainMeshes = []; this.terrainTiles = [];
    // skirts (terrainLod only): every tile border vertex gets a copy 4 m lower; strips between them hide the cracks that appear where a
    // stride-1 tile meets a stride-4 tile (the lower-res edge line can sit up to ~1-2 m above the full-res edge)
    const SKD = 4, skMap = new Map(); let nv = N * N;
    const skirtOf = (v) => {
      let s = skMap.get(v); if (s !== undefined) return s; s = nv++; skMap.set(v, s);
      pos[s * 3] = pos[v * 3]; pos[s * 3 + 1] = pos[v * 3 + 1] - SKD; pos[s * 3 + 2] = pos[v * 3 + 2]; nor[s * 3] = nor[v * 3]; nor[s * 3 + 1] = nor[v * 3 + 1]; nor[s * 3 + 2] = nor[v * 3 + 2];
      col[s * 3] = col[v * 3]; col[s * 3 + 1] = col[v * 3 + 1]; col[s * 3 + 2] = col[v * 3 + 2]; uv[s * 2] = uv[v * 2]; uv[s * 2 + 1] = uv[v * 2 + 1]; return s;
    };
    const strip = (out, list, flip) => {         // list: border vertex indices in increasing coordinate; flip: outward normal is +z / -x
      for (let q = 0; q + 1 < list.length; q++) {
        const u = list[q], v = list[q + 1]; if (Math.max(hg[u], hg[v]) < -18) continue;
        const su = skirtOf(u), sv = skirtOf(v); if (flip) out.push(u, sv, v, u, su, sv); else out.push(u, v, sv, u, sv, su);
      }
    };
    const T = 10, per = Math.ceil((N - 1) / T);
    for (let ty = 0; ty < T; ty++) for (let tx = 0; tx < T; tx++) {
      const idx = []; let minH = 1e9, maxH = -1e9;
      const i0 = tx * per, i1 = Math.min(N - 1, i0 + per), j0 = ty * per, j1 = Math.min(N - 1, j0 + per);
      for (let j = j0; j < j1; j++) for (let i = i0; i < i1; i++) {
        const a = j * N + i, b = a + 1, c2 = a + N, d = c2 + 1;
        const m = Math.max(hg[a], hg[b], hg[c2], hg[d]); if (m < -18) continue;
        minH = Math.min(minH, hg[a], hg[d]); maxH = Math.max(maxH, hg[a], hg[d]);
        idx.push(a, c2, b, b, c2, d);
      }
      if (!idx.length) continue;
      let idxHiA = null, idxLoA = null;
      if (this.terrainLod) {                     // stride-4 index set for tiles farther than ~100 m from the camera (same vertex attributes) + skirts on both sets
        const iss = [], jss = [], hiI = [], hiJ = []; for (let i = i0; i < i1; i += 4) iss.push(i); iss.push(i1); for (let j = j0; j < j1; j += 4) jss.push(j); jss.push(j1);
        for (let i = i0; i <= i1; i++) hiI.push(i); for (let j = j0; j <= j1; j++) hiJ.push(j);
        const lo = [];
        for (let q = 0; q + 1 < jss.length; q++) for (let p = 0; p + 1 < iss.length; p++) {
          const a = jss[q] * N + iss[p], b = jss[q] * N + iss[p + 1], c2 = jss[q + 1] * N + iss[p], d = jss[q + 1] * N + iss[p + 1];
          if (Math.max(hg[a], hg[b], hg[c2], hg[d]) < -18) continue; lo.push(a, c2, b, b, c2, d);
        }
        const row = (j, l) => l.map((i) => j * N + i), colm = (i, l) => l.map((j) => j * N + i);
        strip(idx, row(j0, hiI), false); strip(idx, row(j1, hiI), true); strip(idx, colm(i0, hiJ), true); strip(idx, colm(i1, hiJ), false);
        strip(lo, row(j0, iss), false); strip(lo, row(j1, iss), true); strip(lo, colm(i0, jss), true); strip(lo, colm(i1, jss), false);
        idxHiA = new THREE.BufferAttribute(new Uint32Array(idx), 1); idxLoA = new THREE.BufferAttribute(new Uint32Array(lo), 1);
      }
      const g = new THREE.BufferGeometry(); g.setAttribute('position', posA); g.setAttribute('normal', norA); g.setAttribute('color', colA); g.setAttribute('uv', uvA); g.setIndex(idxHiA || idx);
      const cx = -E + (i0 + i1) * 0.5 * cs, cz = -E + (j0 + j1) * 0.5 * cs, rad = Math.hypot((i1 - i0) * cs, (j1 - j0) * cs, maxH - minH) * 0.55;
      g.boundingSphere = new THREE.Sphere(new THREE.Vector3(cx, (minH + maxH) / 2, cz), rad);
      const mesh = new THREE.Mesh(g, this.terrainMat); mesh.receiveShadow = true; group.add(mesh); this.terrainMeshes.push(mesh);
      this.prog = 0.7 + 0.1 * ((ty * T + tx) / (T * T));
      if (idxLoA) this.terrainTiles.push({ g, hi: idxHiA, lo: idxLoA, isLo: false, x0: -E + i0 * cs, x1: -E + i1 * cs, z0: -E + j0 * cs, z1: -E + j1 * cs, y0: minH, y1: maxH });
      yield;
    }
    this.lodOn = false; this.lodNear = 100;
  }
  // terrain LOD (mobile): tiles whose nearest point is farther than lodNear from the camera draw the stride-4 index set. 15 % hysteresis.
  setTerrainLod(on, near = 100, yK = 0) { this.lodOn = !!on && !!(this.terrainTiles && this.terrainTiles.length); this.lodNear = this.lodBase = near; this.lodYK = yK; if (!this.lodOn) for (const t of this.terrainTiles || []) if (t.isLo) { t.isLo = false; t.g.setIndex(t.hi); } }
  updateTerrainLod(cp) {
    const near = this.lodNear;
    for (const t of this.terrainTiles) {
      const dx = Math.max(t.x0 - cp.x, 0, cp.x - t.x1), dy = Math.max(t.y0 - cp.y, 0, cp.y - t.y1), dz = Math.max(t.z0 - cp.z, 0, cp.z - t.z1);
      const d = Math.sqrt(dx * dx + dy * dy + dz * dz), lo = t.isLo ? d >= near : d > near * 1.15;
      if (lo !== t.isLo) { t.isLo = lo; t.g.setIndex(lo ? t.lo : t.hi); }
    }
  }

  buildWater(group) { for (const _ of this.buildWaterGen(group)); }
  *buildWaterGen(group) {
    const mood = this.mood, E = this.E + 100, N = this.noDepth ? 2 : Math.min(768, Math.max(512, Math.round(E * 2 / 4.9 / 16) * 16)); const data = new Uint16Array(N * N);   // depth texture: 4.9 m texels for any island size (noDepth: a world whose land is only miniature islands, see setIslands)
    for (let j = 0; j < N; j++) { for (let i = 0; i < N; i++) { const x = -E + (i / (N - 1)) * 2 * E, z = -E + (j / (N - 1)) * 2 * E; data[j * N + i] = THREE.DataUtils.toHalfFloat(abyss(this.heightAt(x, z), Math.hypot(x, z), this.E)); } if ((j & 3) === 3) { this.prog = 0.8 + 0.2 * (j / N); yield; } }
    const tex = new THREE.DataTexture(data, N, N, THREE.RedFormat, THREE.HalfFloatType); tex.magFilter = tex.minFilter = THREE.LinearFilter; tex.wrapS = tex.wrapT = THREE.ClampToEdgeWrapping; tex.needsUpdate = true;
    const ripT = (yield* tilesGen(LO || this.waterSeg < 200)).rip;   /* SEA: made once per session */
    this.waterMat = new THREE.ShaderMaterial({
      uniforms: { uRipT: { value: ripT },
        uDepthTex: { value: tex }, uDepthK: { value: 1 }, uSeaTex: { value: tex }, uSeaA: { value: new THREE.Vector3(1, 1, 0) }, uSea2Tex: { value: tex }, uSea2A: { value: new THREE.Vector3(1, 1, 0) }, uSea3Tex: { value: tex }, uSea3A: { value: new THREE.Vector3(1, 1, 0) }, uBathy: { value: tex }, uBathyA: { value: new THREE.Vector3(1, 1, 0) }, uMpu: { value: 1 / (this.unit || 1) } /* ---- DEEP SEA ---- */, uExt: { value: this.noDepth ? 0 : E }, dmBend: { value: BEND.v }, dmBendM: { value: BEND.m }, uTime: { value: 0 }, uFogDen: { value: 0.001 }, uNight: { value: this.moodKey === 'night' ? 1 : 0 }, uScale: { value: 0.5 }, uSc: { value: 1 }, uAmp: { value: 1 }, uU: { value: 1 }, uVA: { value: 1 }, uVB: { value: 1 }, uKA: { value: 1 }, uKB: { value: 1 }, uWA: { value: 1 }, uWB: { value: 1 }, uMix: { value: 0 },
        uIslTex: { value: islDummy() }, uIslA: { value: Array.from({ length: ISL_MAX }, () => new THREE.Vector4()) }, uIslK: { value: new Float32Array(ISL_MAX) }, uIslN: { value: 0 },
        uMon: { value: new Float32Array(WMON * 4) }, uMonV: { value: new Float32Array(WMON * 4) }, uRip: { value: new Float32Array(WRIP * 4) }, uMonN: { value: 0 }, uRipN: { value: 0 }, uTB: { value: new THREE.Vector4(0, 0, 0, 1) }, uCell: { value: 15 },   // ---- WATER TOUCH ---- filled by js/water_fx.js
        uCalm: { value: 0 }, uGale: { value: 0 }, uSunDir: { value: this.sunDir }, uSunCol: { value: new THREE.Color(mood.sunColor) }, uSkyTop: { value: new THREE.Color(mood.skyTop) }, uSkyHor: { value: new THREE.Color(mood.skyHor) },
        uDeep: { value: new THREE.Color(mood.deep) }, uShallow: { value: new THREE.Color(mood.shallow) }, uFogCol: { value: new THREE.Color(mood.fog) },
      },
      defines: { WMON: this.waterSeg < 200 ? WMON_LITE : WMON, WRIP: this.waterSeg < 200 ? WRIP_LITE : WRIP }, vertexShader: WATER_VERT, fragmentShader: WATER_FRAG, transparent: true, depthWrite: false,
    });
    Object.assign(this.waterMat.uniforms, blastUniforms(this.waterSeg));   // ---- ATOMIC SEA ----
    if (this.far && !this.def && !this.opts.isle && this.rend && (this.opts.sea ?? 2) > 0) {   /* SHORE: the first island seen from its beach (js/shore.js) */
      const lite = LO || this.waterSeg < 200, S = (this.shore = yield* Shore.make(this, lite)); S.mid = lite || (this.opts.sea ?? 2) < 2; S.beach = yield* Beach.make(this, S, lite); S.cube(this.rend, this.skyMat); Object.assign(this.waterMat.uniforms, S.U); this.waterMat.defines.DM_SHORE = 1; if (lite) this.waterMat.defines.DM_LITE = 1; if (lite || (this.opts.sea ?? 2) < 2) this.waterMat.defines.DM_MID = 1; this.waterMat.premultipliedAlpha = true;
      this.fanMat = new THREE.ShaderMaterial({ uniforms: this.waterMat.uniforms, defines: { ...this.waterMat.defines, DM_FAN: 1 }, vertexShader: SHORE_VERT, fragmentShader: WATER_FRAG, transparent: true, depthWrite: true /* a lip hangs in front of its own wave */, side: THREE.DoubleSide, premultipliedAlpha: true, polygonOffset: true, polygonOffsetFactor: -1, polygonOffsetUnits: -2 });
      group.add(S.mesh(this.fanMat)); this.waterMat.addEventListener('dispose', () => S.dispose()); yield;
    }
    const isz = Math.max(3400, 2 * (this.E + 200)), iseg = Math.round(this.waterSeg * isz / 3400); const inner = new THREE.PlaneGeometry(isz, isz, iseg, iseg); inner.rotateX(-Math.PI / 2);
    this.water = new THREE.Mesh(inner, this.waterMat); this.water.position.y = SEA; this.water.renderOrder = 2; group.add(this.water); if (this.far && !this.def && !this.noDepth) this.splitWater(inner, isz, iseg);
    // the far sea is a FRAME around the fine sheet, never under it: two 40,000-unit triangles cannot hold a height to better than a few
    // thousandths of a unit, which at the widest seas is taller than a whole inherited island — the far sheet drew over the land
    const outer = frameGeo(20000, isz * 0.49);
    this.waterFar = new THREE.Mesh(outer, this.waterMat); this.waterFar.position.y = SEA - 0.4 * (this.uBase ?? 1); this.waterFar.renderOrder = 1; group.add(this.waterFar);
    if (this.far) {   /* OPEN SEA: the sheets go along with the camera (World.update), in steps of the fine sheet's cell so its vertices keep their places; the floor beyond the depth texture comes from a coarse map */
      this.waterCell = isz / iseg; if (this.shore) this.waterMat.uniforms.uCell.value = 1.5 * this.waterCell; const FN = this.waterSeg < 200 ? 160 : 256, FE = FAR_E, fd = new Uint16Array(FN * FN); for (const _ of this.far.grid(fd, FN, FE, THREE.DataUtils.toHalfFloat)) yield;
      const ft = (this.farTex = new THREE.DataTexture(fd, FN, FN, THREE.RedFormat, THREE.HalfFloatType)); ft.magFilter = ft.minFilter = THREE.LinearFilter; ft.wrapS = ft.wrapT = THREE.ClampToEdgeWrapping; ft.needsUpdate = true;
      const U = this.waterMat.uniforms; U.uBathy.value = ft; U.uBathyA.value.set(FE, 1, 2); this.setSea(ft, FE, 1, 3);
    }
  }

  /** SEA: the fine sheet in blocks (its children; the sheet itself then draws nothing), so that what is behind the lens is not worked on. They share its corners. A block that lies wholly inland is hidden: nobody sees water under the town */
  splitWater(geo, size, seg) {
    const B = 8, src = geo.index.array, per = Math.ceil(seg / B), c = size / seg; this.waterBlocks = []; let m = 1e9; for (let k = 0; k < 720; k++) m = Math.min(m, this.coastR(k * TAU / 720)); this.innerR = m - 45;
    for (let by = 0; by < B; by++) for (let bx = 0; bx < B; bx++) {
      const x0 = bx * per, x1 = Math.min(seg, x0 + per), y0 = by * per, y1 = Math.min(seg, y0 + per); if (x1 <= x0 || y1 <= y0) continue; const ix = new Uint32Array((x1 - x0) * (y1 - y0) * 6); let o = 0;
      for (let y = y0; y < y1; y++) { const a = (y * seg + x0) * 6, n = (x1 - x0) * 6; ix.set(src.subarray ? src.subarray(a, a + n) : src.slice(a, a + n), o); o += n; }
      const g = new THREE.BufferGeometry(); for (const k in geo.attributes) g.setAttribute(k, geo.attributes[k]); g.setIndex(new THREE.BufferAttribute(ix, 1)); const w = (x1 - x0) * c, h = (y1 - y0) * c, cx = -size / 2 + x0 * c + w / 2, cz = -size / 2 + y0 * c + h / 2, r = 0.5 * Math.hypot(w, h);
      g.boundingSphere = new THREE.Sphere(new THREE.Vector3(cx, 0, cz), r + 12); const me = new THREE.Mesh(g, this.waterMat); me.renderOrder = 2; me.name = 'seaBlock'; this.water.add(me); this.waterBlocks.push({ me, x: cx, z: cz, r });
    }
    geo.setDrawRange(0, 0);
  }
  setFog(density) { const d = density * (this.fogK ?? 1); this.scene.fog.density = d; this.waterMat.uniforms.uFogDen.value = d; this.fogFar = 2.4 / density; }   // fogFar: view depth where exp(-(d*den)^2) < 0.4 %

  /** The water's pattern scale must NOT follow the monster's size continuously: every bite changes R, and a scale applied to world coordinates in the hundreds
   *  slides the whole pattern. Instead the scale is quantised to levels (x1.3 apart, with hysteresis); the ripple layers of the current and the previous
   *  level are cross-faded for 0.7 s after a change, the swell / foam scale eases to the new level. */
  updateWaterScale(dt, focusR) {
    const U = this.waterMat.uniforms, ks = Math.max(0.1, skR(focusR)), ex = Math.log(1 / ks) / Math.log(1.3);
    // big monsters: the sea's unit grows with the monster above uRef (x1.3 steps), so the sea of a giant is the same sea seen from higher up; a world that is the old one in miniature
    // takes over the old unit (TierRuntime.swap sets uBase / uRef / wUn), which is why nothing moves at that moment
    const uRef = this.uRef ?? 30, uBase = this.uBase ?? 1, eu = Math.max(0, Math.log(Math.max(1, focusR / uRef)) / Math.log(1.3));
    if (this.wLv === undefined) { this.wLv = this.wLvPrev = Math.round(ex); this.wUn = this.wUnPrev = this.wUn ?? Math.round(eu); this.wMix = 0; this.wSq = Math.pow(1.3, -this.wLv) * uBase * Math.pow(1.3, this.wUn); this.wU = uBase * Math.pow(1.3, this.wUn); }
    if (Math.abs(ex - this.wLv) > 0.8 || Math.abs(eu - this.wUn) > 0.8) { this.wLvPrev = this.wLv; this.wUnPrev = this.wUn; if (Math.abs(ex - this.wLv) > 0.8) this.wLv = Math.round(ex); if (Math.abs(eu - this.wUn) > 0.8) this.wUn = Math.round(eu); this.wMix = 1; }
    const d = Math.min(0.1, dt || 0.016), uA = uBase * Math.pow(1.3, this.wUn), uB = uBase * Math.pow(1.3, this.wUnPrev), kk = 1 - Math.exp(-3 * d);
    this.wMix = Math.max(0, this.wMix - d / 0.7); this.wSq += (Math.pow(1.3, -this.wLv) * uA - this.wSq) * kk; this.wU += (uA - this.wU) * kk;
    U.uSc.value = this.wSq; U.uU.value = this.wU; U.uVA.value = uA; U.uVB.value = uB;
    // the swell's real height stops growing where the city's sea ends (a 120 m monster): a sea that kept rising with a mountain-sized monster would roll over every island
    // and it is laid flat before the city becomes an island of the sea world (R 60 to 110 city metres): that world's sea mesh has cells of about 900 m and cannot carry a 2.6 m swell,
    // so the surf that ran over the beaches would be gone from one frame to the next
    this.swA = Math.min(this.wSq, 3.72 * uBase) * (this.ampK ?? 1);   // the swell that lifts a floating body (js/swim.js seaH): it goes on at every size, only the drawn surface is laid flat
    U.uAmp.value = this.swA * (1 - smoothstep(60, 110, focusR / (this.unit || 1)));
    this.wadeK = this.unit ? 0 : smoothstep(60, 112, focusR);   // how far the wading rule of the sea worlds has come in (js/water_fx.js wadeFloor)
    U.uKA.value = Math.pow(1.3, 0.6 * this.wLv) / uA; U.uKB.value = Math.pow(1.3, 0.6 * this.wLvPrev) / uB; U.uWA.value = Math.pow(1.3, this.wLv) / uA; U.uWB.value = Math.pow(1.3, this.wLvPrev) / uB;
    U.uMix.value = this.wMix * this.wMix * (3 - 2 * this.wMix);
  }
  /** depth layers of islands outside this world's own height grid: list of { tex layer i, cx, cz, rot, k (local units per island metre), E (half extent in island metres), on }.
   *  f: extra scale of the whole set (the far islands of the next, bigger world are shown in this one at 1 / K) */
  /** the coarse depth texture of a sea of islands (half extent E in its own units, shown at scale f); null: off */
  setSea(tex, E = 1, f = 1, slot = 1) { const U = this.waterMat.uniforms, T = slot === 3 ? U.uSea3Tex : slot === 2 ? U.uSea2Tex : U.uSeaTex, A = slot === 3 ? U.uSea3A : slot === 2 ? U.uSea2A : U.uSeaA; if (!tex) { A.value.z = 0; T.value = U.uDepthTex.value; return; } T.value = tex; A.value.set(E * f, f, 1); }
  setIslands(tex, list, f = 1) {
    const U = this.waterMat.uniforms; U.uIslTex.value = tex || islDummy(); const n = Math.min(ISL_MAX, list ? list.length : 0); U.uIslN.value = n;
    for (let i = 0; i < n; i++) { const o = list[i], k = o.k * f, inv = 1 / (2 * o.E * k); U.uIslA.value[i].set(o.cx * f, o.cz * f, Math.cos(o.rot) * inv, Math.sin(o.rot) * inv); U.uIslK.value[i] = o.on === false ? 0 : k; }
  }
  update(dt, time, camera, focus, focusR, quality = 1) {
    if (this.terrainShader) { const L = Math.log(1 / Math.max(0.1, skR(focusR))) / Math.log(3), a = 0.85, hat = (j) => a * Math.max(0, 1 - Math.abs(L - j)); this.terrainShader.uniforms.uDetW.value.set(hat(1), hat(2), hat(3)); }   // L = size in steps of x3 below the reference size
    this.skyMat.uniforms.uTime.value = time; this.waterMat.uniforms.uTime.value = time; this.updateWaterScale(dt, focusR);   // ---- SMALL START ---- the sea's swell / ripples / foam follow the monster's size, in steps (see updateWaterScale)
    this.sky.position.copy(camera.position);
    if (this.waterCell && this.water) { const c = this.waterCell, wx = Math.round(camera.position.x / c) * c, wz = Math.round(camera.position.z / c) * c; this.water.position.x = this.waterFar.position.x = wx; this.water.position.z = this.waterFar.position.z = wz; { const bl = this.waterBlocks && this.waterMat.uniforms.uBlast.value, on = !!bl && (bl[3] > 0 || bl[7] > 0); if (this.waterBlocks && on !== this._bBl) { this._bBl = on; for (const b of this.waterBlocks) b.me.frustumCulled = !on; } }   /* a blast wave stands far over the blocks' own bounds */ if (this.waterBlocks && (wx !== this._bx || wz !== this._bz)) { this._bx = wx; this._bz = wz; for (const b of this.waterBlocks) b.me.visible = Math.hypot(b.x + wx, b.z + wz) + b.r > this.innerR; } }   /* OPEN SEA */
    if (this.far && !this.def && this.water && this.waterFar) this.water.visible = this.waterFar.visible = !(camera.position.y < SEA - 0.01);   /* from below the surface is drawn by js/swim.js (UnderView.ceil) */
    if (this.shore) { const wd = WX.on ? 0.9 * smoothstep(0.3, 0.85, WX.wind.length()) : 0; this.shGale = (this.shGale ?? wd) + (wd - (this.shGale ?? wd)) * (1 - Math.exp(-0.4 * dt)); this.shore.update(dt, time, camera, focusR, Math.max(this.waterMat.uniforms.uGale.value, this.shGale)); /* js/weather.js raises uGale only for a chapter's own weather: here the wind of any storm does */ this.shore.beach.update(focus); }   /* SHORE */
    // shadow frustum follows the focus (snapped to texel grid)
    const uu = UNIT.u, S0 = 34 * uu * Math.max(0.25, Math.min(1, focusR / (1.1 * uu))) + 13 * focusR, sh = this.sun.shadow, cam = sh.camera;
    // the shadow map's texel grid depends on S, so a frustum that follows R continuously makes every shadow edge crawl with each bite: S only changes in jumps (1.2x apart, hysteresis 1.0-1.45x of the ideal)
    if (this._sLog === undefined || Math.exp(this._sLog) < S0 || Math.exp(this._sLog) > S0 * 1.45) this._sLog = Math.log(S0 * 1.2);
    const S = Math.exp(this._sLog); sh.normalBias = Math.max(0.6 * Math.max(0.05 * uu, skU(focusR)), 0.3 * (2 * S) / sh.mapSize.x); sh.bias = -0.0004 * Math.max(0.1, skR(focusR)); const sd = this.sunDir; this.shadowS = S;
    const dist = S * 2.2 + 120 * uu;
    cam.left = -S; cam.right = S; cam.top = S; cam.bottom = -S; cam.near = uu; cam.far = dist * 2 + 200 * uu; cam.updateProjectionMatrix();
    const texel = (2 * S) / sh.mapSize.x; let fx = Math.round(focus.x / texel) * texel, fy = Math.round(focus.y / texel) * texel, fz = Math.round(focus.z / texel) * texel;
    this.sun.target.position.set(fx, fy, fz); this.sun.position.set(fx + sd.x * dist, fy + sd.y * dist, fz + sd.z * dist);
    this.sun.target.updateMatrixWorld();
    if (this.lodOn) { if (this.lodYK) this.lodNear = this.lodBase + this.lodYK * Math.max(0, camera.position.y); this.updateTerrainLod(camera.position); }
  }
}
