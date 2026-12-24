/* ULTRA (round 33): what the highest graphics level draws after the scene. For real graphics cards; every other level never makes any of this.
     UltraAO   takes the place of the AO pass (js/ssao.js, whose air and shafts it keeps). Around every point the horizon is searched in slices, at all sizes from a hand's width (a tyre on the road, a kerb)
               to a street canyon, and stored as 32 directions that are free or blocked ("visibility bitmask"). Blocked directions darken, and what blocks them gives its own light back: lit windows and
               lamps reach the street and the bodies, red bricks tint the pavement. The sun's own light is left alone (asked from the shadow map).
     Ultra     the temporal filter: each picture is taken a part of a pixel beside the last (jitter) and laid over the ones before, moved to where things are now (camera from the depth, monsters by their own
               motion). Thin facades stop shimmering, all noise above settles. Its history, with the depths, is also what wet streets, glass and paint mirror (js/ultra_glsl.js).
   Order: scene -> UltraAO -> smoke -> Ultra -> bloom -> grade -> output. Everything is compiled when the composer is made. The governor may drop the bounce light, the mirrors and the resolution. */
import * as THREE from 'three';
import { Pass, FullScreenQuad } from 'three/addons/postprocessing/Pass.js';
import { SSAOPass, COMMON, VERT, attachDepthTextures } from './ssao.js';
import { AIR_GLSL, setAir } from './air_glsl.js';
import { UL } from './ultra_glsl.js';
import { dayState } from './daylight.js';
import { UNIT } from './util.js';
import { SEA } from './world.js';

const ZSKY = 6e4;
const RAW = COMMON + `
uniform sampler2D tHist; uniform vec2 uHalf; uniform vec4 uCamY; uniform float uRadius, uPxScale, uMaxPx, uSea, uThick, uFrame, uMip, uFar;
const float PI = 3.14159265;
uint bitsOf(uint v){ v = v - ((v >> 1u) & 0x55555555u); v = (v & 0x33333333u) + ((v >> 2u) & 0x33333333u); return (((v + (v >> 4u)) & 0x0F0F0F0Fu) * 0x01010101u) >> 24u; }
uint span(float a, float b){ uint i = uint(clamp(a, 0., 1.) * 31.999), n = uint(ceil(clamp(b - a, 0., 1.) * 32.)); return n == 0u ? 0u : (0xFFFFFFFFu >> (32u - min(n, 32u))) << i; }
float ign(vec2 p){ return fract(52.9829189 * fract(dot(p, vec2(0.06711056, 0.00583715)))); }
void main(){
  ivec2 hp = ivec2(gl_FragCoord.xy), fp = hp * 2; float d = fetchD(fp); gl_FragColor = vec4(0., 0., 0., 1.); if (d >= 1.) return;
  float Z = linZ(d); if (Z > uFar) return; vec3 P = viewPos(fp, Z); float yw = dot(uCamY, vec4(P, 1.)); if (yw < uSea - 0.1 * uRadius) return;
  float Zl = linZ(fetchD(fp + ivec2(-1, 0))), Zr = linZ(fetchD(fp + ivec2(1, 0))), Zd = linZ(fetchD(fp + ivec2(0, -1))), Zu = linZ(fetchD(fp + ivec2(0, 1)));
  vec3 dx = abs(Zr - Z) < abs(Z - Zl) ? viewPos(fp + ivec2(1, 0), Zr) - P : P - viewPos(fp + ivec2(-1, 0), Zl), dy = abs(Zu - Z) < abs(Z - Zd) ? viewPos(fp + ivec2(0, 1), Zu) - P : P - viewPos(fp + ivec2(0, -1), Zd);
  vec3 n = normalize(cross(dx, dy)), V = normalize(-P); P += n * Z * 0.0012;
  float rpx = min(uRadius * uPxScale / Z, uMaxPx), n0 = bayer(hp + ivec2(int(uFrame) * 1, int(uFrame) * 2)), n1 = ign(vec2(hp) + 5.588238 * uFrame), ao = 0.; vec3 gi = vec3(0.);
  const int ND = 3, NS = 7;
  for (int k = 0; k < ND; k++) {
    float an = (float(k) + n0) * PI / float(ND); vec2 om = vec2(cos(an), sin(an)); vec3 dir = vec3(om, 0.), od = dir - dot(dir, V) * V, ax = cross(dir, V); ax = normalize(ax); vec3 pn = n - ax * dot(n, ax); float pl = max(length(pn), 1e-4);
    float na = sign(dot(od, pn)) * acos(clamp(dot(pn, V) / pl, -1., 1.)); uint occ = 0u;
    for (int s = 0; s < 2; s++) { float sg = s == 0 ? 1. : -1.;
      for (int j = 0; j < NS; j++) {
        float t = (float(j) + 0.15 + 0.85 * n1) / float(NS); t = t * t * t * 0.9 + 0.1 * t; ivec2 sp = fp + ivec2(round(om * sg * max(1.5 + float(j), rpx * t)));   /* small steps near, long ones far: both sizes in one search */
        if (sp.x < 0 || sp.y < 0 || sp.x >= int(uFull.x) || sp.y >= int(uFull.y)) break; float d2 = texelFetch(tDepth, sp, 0).r; if (d2 >= 1.) continue;
        vec3 v = viewPos(sp, linZ(d2)) - P; float l = length(v); if (l > uRadius * 1.6) continue; vec3 vb = v - V * (uThick + 0.12 * l);
        vec2 fb = acos(clamp(vec2(dot(v / l, V), dot(normalize(vb), V)), -1., 1.)); fb = clamp((-sg * fb - na + 0.5 * PI) / PI, 0., 1.); if (sg > 0.) fb = fb.yx;
        uint m = span(fb.x, fb.y), nw = m & ~occ; occ |= m;
        if (nw != 0u) { float c = max(dot(n, v / l), 0.); if (c > 0.) { vec3 q = textureLod(tHist, (vec2(sp) + 0.5) / uFull, clamp(1. + 5. * t, 0., uMip)).rgb; gi += min(q, vec3(6.)) * (c * float(bitsOf(nw)) / 32.); } } } }
    ao += float(bitsOf(occ)) / 32.; }
  ao = 1. - ao / float(ND); gi /= float(ND); float fd = 1. - smoothstep(0.6 * uFar, uFar, Z); vec4 o = vec4(gi * 2. * fd, mix(1., ao, fd)); gl_FragColor = any(isnan(o)) || any(isinf(o)) ? vec4(0., 0., 0., 1.) : o;
}`;
const BLUR = COMMON + `
uniform sampler2D tIn; uniform vec2 uDir, uHalf;
void main(){ ivec2 hp = ivec2(gl_FragCoord.xy); float Z0 = linZ(fetchD(hp * 2)), ws = 0.; vec4 s = vec4(0.); if (Z0 > 1e9) { gl_FragColor = vec4(0., 0., 0., 1.); return; }
  float gz = (linZ(fetchD(hp * 2 + 2 * ivec2(uDir))) - linZ(fetchD(hp * 2 - 2 * ivec2(uDir)))) * 0.5; gz = abs(gz) > 0.04 * Z0 ? 0. : gz;   /* a floor seen at a flat angle is not an edge */
  for (int k = -3; k <= 3; k++) { ivec2 q = clamp(hp + ivec2(uDir) * k, ivec2(0), ivec2(uHalf) - 1); float t = (linZ(fetchD(q * 2)) - Z0 - gz * float(k)) / (Z0 * 0.012), w = exp(-0.5 * t * t - 0.09 * float(k * k)); s += texelFetch(tIn, q, 0) * w; ws += w; }
  gl_FragColor = s / max(ws, 1e-4); }`;
const COMP = '#include <packing>\n' + COMMON + AIR_GLSL + `
uniform sampler2D tColor, tAO, tGI; uniform vec2 uHalf; uniform vec4 uCamY; uniform float uSig, uSea, uAo, uGi, uAoS; uniform vec3 uAmb; uniform vec4 uSkyD; uniform int uDebug;
void main(){
  ivec2 fp = ivec2(gl_FragCoord.xy); vec4 c = texelFetch(tColor, fp, 0); float d = texelFetch(tDepth, fp, 0).r, Z0 = linZ(d), lit = 1.; vec4 g = vec4(0., 0., 0., 1.);
  { vec2 hc = (vec2(fp) + 0.5) * 0.5 - 0.5; ivec2 b = ivec2(floor(hc)); vec2 f = hc - vec2(b); float ws = 0., best = 1e9; vec4 s = vec4(0.), sb = g; float ls = 0., lb = 1.;
    for (int j = 0; j < 4; j++) { ivec2 o = ivec2(j & 1, j >> 1), q = clamp(b + o, ivec2(0), ivec2(uHalf) - 1); float t = (linZ(fetchD(q * 2)) - Z0) / (Z0 * uSig), w = (o.x == 1 ? f.x : 1. - f.x) * (o.y == 1 ? f.y : 1. - f.y) * exp(-0.5 * t * t); vec4 v = texelFetch(tGI, q, 0); float l = texelFetch(tAO, q, 0).g; s += v * w; ls += l * w; ws += w; if (abs(t) < best) { best = abs(t); sb = v; lb = l; } }
    g = ws > 1e-3 ? s / ws : sb; lit = ws > 1e-3 ? ls / ws : lb; if (d >= 1.) g = vec4(0., 0., 0., 1.); }
  if (any(isnan(g)) || any(isinf(g))) g = vec4(0., 0., 0., 1.); if (isnan(lit) || isinf(lit)) lit = 1.;
  vec3 vp = viewPos(fp, Z0), o = c.rgb; float lum = dot(o, vec3(0.2126, 0.7152, 0.0722));
  if (d < 1.) {
    float yw = dot(uCamY, vec4(vp, 1.)), dry = smoothstep(uSea - 0.02, uSea + 0.02, yw);   /* the sea is drawn over its floor and has no depth of its own */
    /* the part of the light that comes from everywhere: all of it in the shade, little of it in the sun */
    float amb = 1.; if (uAir.x > 0. && uAirS.z > 0.) { vec4 q = uAirM * (uAirW * vec4(vp, 1.)); q.xyz /= q.w; float s = 0.; if (q.x > 0. && q.x < 1. && q.y > 0. && q.y < 1. && q.z < 1.) s = step(q.z - 0.0022, unpackRGBAToDepth(texture2D(tShadow, q.xy))); else if (uAirX.x > 0.) { q = uAirF * (uAirW * vec4(vp, 1.)); if (q.x > 0. && q.x < 1. && q.y > 0. && q.y < 1. && q.z < 1.) s = step(q.z - 0.003, unpackRGBAToDepth(texture2D(tShadowF, q.xy))); }
      amb = 1. - uAoS * s; }
    amb *= 1. - smoothstep(0.9, 3., lum);
    amb *= clamp(c.a, 0., 1.);   /* panes and puddles say how much of them is a mirror: a mirror has no shaded corners */
    float a = pow(clamp(g.a * 1.32, 0., 1.), uAo);   /* a street between houses is the normal case: what the light of the place already allows for */ vec3 alb = clamp(o / uAmb, vec3(0.03), vec3(0.75));   /* what the surface throws back, guessed from how bright it is under the light of the place */
    vec3 ma = pow(vec3(a), mix(vec3(1.), vec3(0.62), alb));   /* light that bounces about in a bright corner */
    o = o * mix(vec3(1.), ma, amb * dry) + g.rgb * alb * uGi * dry;
  }
  if (uDebug == 1) { gl_FragColor = vec4(vec3(g.a), 1.); return; } if (uDebug == 2) { gl_FragColor = vec4(g.rgb, 1.); return; }
  if (d >= 1. && uSkyD.x > 0.) { vec3 dr = normalize((uAirW * vec4(vp, 0.)).xyz); float b = clamp((o.b - o.r) / max(o.b, 1e-3) * 1.7, 0., 1.), k = uSkyD.x * smoothstep(0.0, 0.4, dr.y); o *= mix(vec3(1.), uSkyD.yzw, k * b); }   /* DAYLIGHT: the blue deepens overhead, the clouds stay white */
  if (uAir.x > 0.) o = airMix(o, vp, d >= 1., clamp(lit, 0., 1.));
  gl_FragColor = vec4((any(isnan(o)) || any(isinf(o))) ? vec3(0.) : clamp(o, vec3(0.), vec3(64.)), c.a);
}`;
const fsm = (frag, uniforms, defines = {}) => new THREE.ShaderMaterial({ vertexShader: VERT, fragmentShader: frag, uniforms, defines, depthTest: false, depthWrite: false, blending: THREE.NoBlending });
const F = (v = 0) => ({ value: v }), V2 = (x = 1, y = 1) => ({ value: new THREE.Vector2(x, y) });
const rtOpt = { type: THREE.HalfFloatType, format: THREE.RGBAFormat, minFilter: THREE.NearestFilter, magFilter: THREE.NearestFilter, depthBuffer: false, stencilBuffer: false, generateMipmaps: false };

export class UltraAO extends SSAOPass {
  constructor(camera, onFail) {
    super(camera, onFail); const sh = { tDepth: this.mComp.uniforms.tDepth, uNF: this.mComp.uniforms.uNF, uFull: V2(), uProjS: this.mComp.uniforms.uProjS }, cy = { value: new THREE.Vector4() }; this.sh = sh;
    this.mComp.dispose(); this.u1 = { ...sh, tHist: UL.hist, uHalf: V2(), uCamY: cy, uRadius: F(1), uPxScale: F(1), uMaxPx: F(100), uSea: F(0), uThick: F(0.5), uFrame: F(0), uMip: F(0), uFar: F(1e4) }; this.u2 = { ...sh, tIn: { value: null }, uDir: V2(1, 0), uHalf: this.u1.uHalf };
    this.u3 = { ...sh, ...this.air, tColor: { value: null }, tAO: { value: null }, tGI: { value: null }, uHalf: this.u1.uHalf, uCamY: cy, uSig: F(0.02), uSea: this.u1.uSea, uAo: F(1.6), uGi: F(2), uAoS: F(0.72), uAmb: { value: new THREE.Color(1, 1, 1) }, uDebug: F(0), uSkyD: { value: new THREE.Vector4(0, 0, 0, 0) } };
    this.mG = fsm(RAW, this.u1); this.mB2 = fsm(BLUR, this.u2); this.mComp = fsm(COMP, this.u3); this.mats = [this.mRaw, this.mBlur, this.mG, this.mB2, this.mComp]; this.gA = new THREE.WebGLRenderTarget(2, 2, rtOpt); this.gB = new THREE.WebGLRenderTarget(2, 2, rtOpt); this.bounce = 1; this.frame = 0;
  }
  _resize(W, H) { this.W = W; this.H = H; const hw = Math.ceil(W / 2), hh = Math.ceil(H / 2); this.rtA.setSize(hw, hh); this.rtB.setSize(hw, hh); if (this.gA) { this.gA.setSize(hw, hh); this.gB.setSize(hw, hh); this.sh.uFull.value.set(W, H); this.u1.uHalf.value.set(hw, hh); } this.mRaw.uniforms.uFull.value.set(W, H); this.mBlur.uniforms.uFull.value.set(W, H); this.mBlur.uniforms.uHalf.value.set(hw, hh); }
  /** the parent draws the air into rtA (its own AO switched off) and calls the composite with this.mComp; here the bounce light goes in between */
  render(r, write, read) {
    this.needsSwap = !this.failed; this.didSwap = false; if (this.failed) return; const depth = read.depthTexture; if (!depth) return this.fail(new Error('no depth texture'));
    try {
      const cam = this.camera, W = read.width | 0, H = read.height | 0; if (W !== this.W || H !== this.H) this._resize(W, H); const pe = cam.projectionMatrix.elements, me = cam.matrixWorld.elements, q = this.quad, mr = this.mRaw.uniforms, mb = this.mBlur.uniforms, u = UNIT.u, R = this.scale, w = this.world;
      for (const m of [mr, mb, this.sh]) { m.tDepth.value = depth; m.uNF.value.set(cam.near, cam.far); m.uProjS.value.set(pe[0], pe[5]); }
      mr.uAoOn.value = 0; setAir(this.air, w, cam, R); mr.uCamY.value.set(me[1], me[5], me[9], me[13]); this.u1.uCamY.value.copy(mr.uCamY.value); mb.uSig.value = this.sigma;
      if (R > 12 * u && !(w && w.airWx)) this.air.uAir.value.x *= 1 - 0.4 * Math.min(1, (R / u - 12) / 40);   /* a giant looks over a clear city: depth comes from the shade between the towers, not from mist */
      { const D = dayState, L = D.L, k = D.k; this.air.uAir.value.x *= 1 + (L.haze - 1) * k; this.air.uAir.value.z *= 1 + (L.scat - 1) * k; this.u3.uSkyD.value.set(L.sky[0] * k, L.sky[1], L.sky[2], L.sky[3]); }   /* DAYLIGHT */
      const airOn = this.air.uAir.value.x > 0 && this.air.uAirS.value.z > 0; if (airOn || !this._checked) { q.material = this.mRaw; r.setRenderTarget(this.rtA); q.render(r); q.material = this.mBlur; mb.tAO.value = this.rtA.texture; mb.uDir.value.set(1, 0); r.setRenderTarget(this.rtB); q.render(r); mb.tAO.value = this.rtB.texture; mb.uDir.value.set(0, 1); r.setRenderTarget(this.rtA); q.render(r); this._w = false; }
      else if (!this._w) { this._w = true; r.setRenderTarget(this.rtA); const c = r.getClearColor(this._cc || (this._cc = new THREE.Color())).getHex(), a = r.getClearAlpha(); r.setClearColor(0xffffff, 1); r.clear(true, false, false); r.setClearColor(c, a); }   /* no air: all of it is lit */
      /* the search: from a tyre's gap to a street canyon, for a giant to the gaps between towers */
      const u1 = this.u1, on = this.aoOn; u1.uRadius.value = 5 * u + 1.7 * R; u1.uPxScale.value = pe[5] * 0.5 * H; u1.uMaxPx.value = Math.max(16, 0.24 * H); u1.uSea.value = this.sea; u1.uThick.value = 0.25 * u + 0.06 * R; u1.uFrame.value = this.frame; u1.uMip.value = UL.K.value.w; u1.uFar.value = 260 * u + 60 * R;
      if (on) { q.material = this.mG; r.setRenderTarget(this.gA); q.render(r); q.material = this.mB2; this.u2.tIn.value = this.gA.texture; this.u2.uDir.value.set(1, 0); r.setRenderTarget(this.gB); q.render(r); this.u2.tIn.value = this.gB.texture; this.u2.uDir.value.set(0, 1); r.setRenderTarget(this.gA); q.render(r); this._g = false; }
      else if (!this._g) { this._g = true; const c = r.getClearColor(this._cc || (this._cc = new THREE.Color())).getHex(), a = r.getClearAlpha(); r.setRenderTarget(this.gA); r.setClearColor(0x000000, 1); r.clear(true, false, false); r.setClearColor(c, a); }
      const u3 = this.u3; u3.uGi.value = on ? this.bounce : 0; u3.uDebug.value = this.debug | 0; u3.tColor.value = read.texture; u3.tAO.value = this.rtA.texture; u3.tGI.value = this.gA.texture; { const h = w && w.hemi, s = w && w.sun, a = u3.uAmb.value; if (h) a.copy(h.color).multiplyScalar(0.34 * h.intensity); else a.setScalar(0.5); if (s) { const k = 0.1 * s.intensity; a.r += s.color.r * k; a.g += s.color.g * k; a.b += s.color.b * k; } a.r = Math.max(a.r, 0.05); a.g = Math.max(a.g, 0.05); a.b = Math.max(a.b, 0.05); }
      q.material = this.mComp; r.setRenderTarget(this.renderToScreen ? null : write); q.render(r); if (!this._checked) { this._checked = true; if (!this._programsOK(r)) this.fail(new Error('shader program failed')); } this.didSwap = this.needsSwap;
    } catch (e) { this.fail(e); }
  }
  dispose() { super.dispose(); if (this.gA) { this.gA.dispose(); this.gB.dispose(); } }
}

/* ---------------- the temporal filter ---------------- */
const TAA = COMMON + `
uniform sampler2D tCur, tHist; uniform mat4 uCamW, uPrevVP, uPrevV; uniform vec2 uJit; uniform float uSea, uReset, uBlend; uniform vec4 uMon[4]; uniform vec3 uMonV[4]; uniform int uMonN; varying vec2 vUv;
vec3 ycc(vec3 c){ return vec3(dot(c, vec3(0.25, 0.5, 0.25)), dot(c, vec3(0.5, 0., -0.5)), dot(c, vec3(-0.25, 0.5, -0.25))); } vec3 rgb(vec3 c){ return vec3(c.x + c.y - c.z, c.x + c.z, c.x - c.y - c.z); }
vec3 tm(vec3 c){ return c / (1. + max(c.r, max(c.g, c.b))); } vec3 itm(vec3 c){ return c / max(1. - max(c.r, max(c.g, c.b)), 1e-3); }
vec3 safe(vec3 c){ return any(isnan(c)) || any(isinf(c)) ? vec3(0.) : clamp(c, vec3(0.), vec3(64.)); }
/* the history between its pixels, five taps, no blur building up from picture to picture */
vec3 hist(vec2 uv){ vec2 p = uv * uFull, c = floor(p - 0.5) + 0.5, f = p - c, w0 = f * (-0.5 + f * (1. - 0.5 * f)), w1 = 1. + f * f * (-2.5 + 1.5 * f), w2 = f * (0.5 + f * (2. - 1.5 * f)), w3 = f * f * (-0.5 + 0.5 * f), w12 = w1 + w2, t0 = (c - 1.) / uFull, t3 = (c + 2.) / uFull, t12 = (c + w2 / w12) / uFull;
  vec4 s = vec4(textureLod(tHist, vec2(t12.x, t0.y), 0.).rgb, 1.) * (w12.x * w0.y) + vec4(textureLod(tHist, vec2(t0.x, t12.y), 0.).rgb, 1.) * (w0.x * w12.y) + vec4(textureLod(tHist, t12, 0.).rgb, 1.) * (w12.x * w12.y) + vec4(textureLod(tHist, vec2(t3.x, t12.y), 0.).rgb, 1.) * (w3.x * w12.y) + vec4(textureLod(tHist, vec2(t12.x, t3.y), 0.).rgb, 1.) * (w12.x * w3.y); return max(s.rgb / s.a, vec3(0.)); }
void main(){
  ivec2 fp = ivec2(gl_FragCoord.xy); vec4 c0 = texelFetch(tCur, fp, 0); float dc = fetchD(fp), dn = dc; ivec2 dp = ivec2(0); vec3 m1 = vec3(0.), m2 = vec3(0.), lo = vec3(1e9), hi = vec3(-1e9), cs = vec3(0.); float ws = 0., react = 0.;
  for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) { ivec2 o = ivec2(x, y), q = clamp(fp + o, ivec2(0), ivec2(uFull) - 1); vec4 s = texelFetch(tCur, q, 0); vec3 v = ycc(tm(safe(s.rgb))); m1 += v; m2 += v * v; lo = min(lo, v); hi = max(hi, v); react = max(react, x == 0 && y == 0 ? max(s.a - 1., -s.a) : 0.);
    vec2 e = vec2(o) - uJit; float w = exp(-1.9 * dot(e, e)); cs += v * w; ws += w; float d = fetchD(q); if (d < dn) { dn = d; dp = o; } }   /* the nearest neighbour decides the motion: edges move with what is in front */
  cs /= ws; float Z = linZ(dc), Zn = linZ(dn); bool sky = dn >= 1.; vec3 vp = viewPos(fp + dp, sky ? 3e4 : Zn), w = (uCamW * vec4(vp, 1.)).xyz, o = uCamW[3].xyz;
  if (o.y > uSea && w.y < uSea) w = o + (w - o) * ((o.y - uSea) / max(o.y - w.y, 1e-5));   /* the sea has no depth: what is seen there is its surface */
  for (int i = 0; i < 4; i++) { if (i >= uMonN) break; if (distance(w, uMon[i].xyz) < uMon[i].w) { w -= uMonV[i]; break; } }
  vec4 pc = uPrevVP * vec4(w, 1.); vec2 uv = pc.xy / pc.w * 0.5 + 0.5 - vec2(dp) / uFull; vec3 cur = cs; vec3 col;
  if (uReset > 0. || pc.w <= 0. || uv.x < 0. || uv.y < 0. || uv.x > 1. || uv.y > 1.) col = cur;
  else { m1 /= 9.; m2 /= 9.; vec3 sg = sqrt(max(m2 - m1 * m1, 0.)); float mv = length((uv - vUv) * uFull); vec3 a = max(lo, m1 - 1.15 * sg), b = min(hi, m1 + 1.15 * sg); vec3 h = ycc(tm(hist(uv)));
    vec3 ce = 0.5 * (a + b), ex = 0.5 * (b - a) + 1e-4, dv = (h - ce) / ex; float mx = max(abs(dv.x), max(abs(dv.y), abs(dv.z))); float off = clamp((mx - 1.) * 0.25, 0., 1.); if (mx > 1.) h = ce + (h - ce) / mx;
    float k = uBlend; k = mix(k, max(k, 0.16), clamp(mv / 24., 0., 1.)); k = mix(k, 0.22, off * step(0.5, mv)); k = max(k, smoothstep(0.015, 0.25, react)); 
    col = mix(h, cur, k); }
  gl_FragColor = vec4(safe(itm(clamp(rgb(col), vec3(0.), vec3(0.984)))), dc >= 1. ? ${ZSKY.toFixed(1)} : min(Z, ${ZSKY.toFixed(1)}));
}`;
/* what is shown of the filtered picture: with the smear of a camera's shutter (half a frame, camera and monsters; what stands still on the screen stays sharp and does not bleed into what rushes past) and, in
   cut-scenes only, with a lens that is sharp at one distance. Neither goes into the history */
const COPY = COMMON + `uniform sampler2D tIn; uniform mat4 uCamW, uPrevVP; uniform float uSea, uShut; uniform vec4 uDof /* on, distance, width of the blur far away (share of the height), - */; uniform vec4 uMon[4]; uniform vec3 uMonV[4]; uniform int uMonN; varying vec2 vUv;
float ign(vec2 p){ return fract(52.9829189 * fract(dot(p, vec2(0.06711056, 0.00583715)))); }
float coc(float z){ return clamp((z - uDof.y) / max(z, 1e-4), -1., 1.) * uDof.z * uFull.y; }
vec3 T(vec2 p, out float z){ vec4 s = textureLod(tIn, p, 0.); z = s.a; return s.rgb; }
void main(){ vec4 c = texelFetch(tIn, ivec2(gl_FragCoord.xy), 0); vec3 o = c.rgb; float Z = c.a;
  if (uShut > 0.) { vec2 nd = vUv * 2. - 1.; vec3 vp = vec3(nd / uProjS * min(Z, 3e4), -min(Z, 3e4)), w = (uCamW * vec4(vp, 1.)).xyz, e = uCamW[3].xyz; if (e.y > uSea && w.y < uSea) w = e + (w - e) * ((e.y - uSea) / max(e.y - w.y, 1e-5));
    for (int i = 0; i < 4; i++) { if (i >= uMonN) break; if (distance(w, uMon[i].xyz) < uMon[i].w) { w -= uMonV[i]; break; } }
    vec4 pc = uPrevVP * vec4(w, 1.); vec2 v = pc.w > 0. ? (vUv - (pc.xy / pc.w * 0.5 + 0.5)) * uShut : vec2(0.); float l = length(v * uFull) , mx = 0.03 * uFull.y; if (l > mx) v *= mx / l;
    if (l > 1.) { float n = ign(gl_FragCoord.xy) - 0.5, ws = 1.; for (int i = 0; i < 8; i++) { float z; vec3 s = T(vUv + v * ((float(i) + 0.5 + n) / 8. - 0.5), z); float k = smoothstep(0.82, 0.95, z / Z); o += s * k; ws += k; } o /= ws; } }
  if (uDof.x > 0.) { float r0 = abs(coc(Z)), R = uDof.z * uFull.y; vec3 s = o; float ws = 1., n = ign(gl_FragCoord.xy) * 6.283; for (int i = 1; i <= 28; i++) { float q = sqrt(float(i) / 28.), a = float(i) * 2.39996 + n, z; vec2 d = vec2(cos(a), sin(a)) * q * R; vec3 t = T(vUv + d / uFull, z); float rs = abs(coc(z)); if (z > Z) rs = min(rs, r0 * 1.5); float k = smoothstep(q * R - 1., q * R + 1., rs); s += t * k; ws += k; } o = mix(o, s / ws, uDof.x); }
  gl_FragColor = vec4(o, 1.); }`;
/* the eye: mean brightness (logarithmic, the middle counts more) of the last picture, followed slowly; one pixel */
const EYEF = `uniform sampler2D tHist, tOld; uniform float uLod, uK; void main(){ float s = 0., w = 0.; for (int y = 0; y < 5; y++) for (int x = 0; x < 8; x++) { vec2 p = (vec2(float(x), float(y)) + 0.5) / vec2(8., 5.); float k = exp(-2.2 * dot(p - vec2(0.5, 0.45), p - vec2(0.5, 0.45))); s += k * log(clamp(dot(textureLod(tHist, p, uLod).rgb, vec3(0.2126, 0.7152, 0.0722)), 0.01, 3.)); w += k; }
  float v = s / w, o = texelFetch(tOld, ivec2(0), 0).r; if (isnan(v) || isinf(v)) v = o; if (isnan(o) || isinf(o)) o = v; gl_FragColor = vec4(uK >= 1. ? v : mix(o, v, v > o ? min(uK * 2., 1.) : uK), 0., 0., 1.); }`;
export const EYE = { tex: { value: null }, k: { value: new THREE.Vector2(0.3, 0) } };   /* x: the brightness that is shown as it is, y: how much of it (0: js/light.js decides) */
const HAL = []; for (let i = 1; i <= 16; i++) { const h = (b) => { let f = 1, r = 0, n = i; while (n > 0) { f /= b; r += f * (n % b); n = Math.floor(n / b); } return r; }; HAL.push([h(2) - 0.5, h(3) - 0.5]); }

export class Ultra extends Pass {
  constructor(game) {
    super(); this.G = game; this.needsSwap = true; this.taa = true; this.mirror = 1; this.n = 0; this.reset = 2; this.j = [0, 0]; this.key = null; this.pv = new THREE.Matrix4(); this.pvp = new THREE.Matrix4(); this.pr = new THREE.Matrix4(); this.pri = new THREE.Matrix4(); this.view = new THREE.Matrix4(); this.last = new Map();
    const hOpt = { ...rtOpt, minFilter: THREE.LinearMipmapLinearFilter, magFilter: THREE.LinearFilter, generateMipmaps: true }; this.h = [new THREE.WebGLRenderTarget(2, 2, hOpt), new THREE.WebGLRenderTarget(2, 2, hOpt)];
    this.u = { tDepth: { value: null }, uNF: V2(), uFull: V2(), uProjS: V2(), tCur: { value: null }, tHist: { value: null }, uCamW: { value: new THREE.Matrix4() }, uPrevVP: { value: new THREE.Matrix4() }, uPrevV: { value: new THREE.Matrix4() }, uJit: V2(0, 0), uSea: F(SEA), uReset: F(1), uBlend: F(0.08), uMon: { value: [0, 0, 0, 0].map(() => new THREE.Vector4()) }, uMonV: { value: [0, 0, 0, 0].map(() => new THREE.Vector3()) }, uMonN: { value: 0 } };
    this.m = fsm(TAA, this.u); const U0 = this.u; this.uc = { tIn: { value: null }, uFull: U0.uFull, uProjS: U0.uProjS, uCamW: U0.uCamW, uPrevVP: U0.uPrevVP, uSea: U0.uSea, uMon: U0.uMon, uMonV: U0.uMonV, uMonN: U0.uMonN, uShut: F(0), uDof: { value: new THREE.Vector4(0, 1, 0.012, 0) } }; this.blur = 1; this.focus = 0; this.mc = fsm(COPY, this.uc); this.quad = new FullScreenQuad(this.m);
    this.ey = [0, 1].map(() => new THREE.WebGLRenderTarget(1, 1, rtOpt)); this.ue = { tHist: UL.hist, tOld: { value: null }, uLod: F(4), uK: F(1) }; this.me = fsm(EYEF, this.ue); EYE.tex.value = this.ey[0].texture; this.dt = 1 / 60;
  }
  setSize() { this.reset = 2; }
  /** before the scene is drawn: move the picture a part of a pixel, tell the materials where the last one is */
  begin() {
    const g = this.G, cam = g.camera, w = g.world, u = UNIT.u, R = g.player ? g.player.R : 1, W = g.composer.readBuffer.width, H = g.composer.readBuffer.height; cam.updateMatrixWorld(); this.view.copy(cam.matrixWorldInverse); this.pr.copy(cam.projectionMatrix); this.pri.copy(cam.projectionMatrixInverse); this.n = (this.n + 1) % 4096;
    const key = g.sessionId + '|' + (g.tier | 0) + '|' + u, e = this.pr.elements; if (key !== this.key || (g.cine && g.cine.cut)) { this.key = key; this.reset = 2; this.last.clear(); } { const a = cam.matrixWorld.elements, p = this.cp || (this.cp = [0, 0, 0]); if (Math.hypot(a[12] - p[0], a[13] - p[1], a[14] - p[2]) > 6 * R + 30 * u) this.reset = Math.max(this.reset, 1); p[0] = a[12]; p[1] = a[13]; p[2] = a[14]; }   /* a cut: nothing of the last picture fits */
    UL.V.value.multiplyMatrices(this.pv, cam.matrixWorld); const on = this.reset < 1 && this.enabled; UL.P.value.set(this.pvP0 || e[0], this.pvP5 || e[5], 70 * u + 22 * R, 0.5 * u + 0.1 * R); UL.K.value.set(on ? this.mirror : 0, this.n % 64, H, Math.max(0, Math.min(6, Math.floor(Math.log2(Math.max(2, Math.min(W, H)))) - 2)));
    const s = w && w.sun && w.sun.shadow, S = UL.S; if (s) { const c = s.camera, wd = c.right - c.left, f = w.farSun && w.farSun.shadow.camera; S[0] = (c.far - c.near) * 0.015 / wd; S[1] = f ? (f.far - f.near) * 0.015 / (f.right - f.left) : S[0]; S[2] = this.n % 64; S[3] = (1.6 * u + 0.05 * R) / wd; }
    if (this.taa && this.enabled) { const q = HAL[this.n % 16]; this.j[0] = q[0]; this.j[1] = q[1]; const m = cam.projectionMatrix.elements; m[8] += 2 * q[0] / W; m[9] += 2 * q[1] / H; cam.projectionMatrixInverse.copy(cam.projectionMatrix).invert(); } else this.j[0] = this.j[1] = 0;
    if (g.ao) g.ao.frame = this.n % 8; this.rain(g);
  }
  /** rain and splashes last one picture: they mark their pixels (alpha under 0; panes and puddles use 0.15 .. 1, glowing things go over 1) so the filter does not average them away */
  rain(g) { if (this.rs === g.scene && this.rk === g.sessionId) return; this.rs = g.scene; this.rk = g.sessionId; for (const o of g.scene.children) if (/^wx-(rain|splash)$/.test(o.name) && o.material.blending === THREE.NormalBlending) { const m = o.material; m.blending = THREE.CustomBlending; m.blendSrc = THREE.SrcAlphaFactor; m.blendDst = THREE.OneMinusSrcAlphaFactor; m.blendSrcAlpha = THREE.OneFactor; m.blendDstAlpha = THREE.ZeroFactor; m.blendEquationAlpha = THREE.ReverseSubtractEquation; } }
  /** shutter and lens for this frame. Reduced motion: no smear. The lens only in cut-scenes; it follows the hero, or what the scene names (cine.active.focus) */
  lens(g, cam) {
    const red = g.hud && g.hud.feel && g.hud.feel.reduced; this.uc.uShut.value = red || this.reset > 0 || !(this.dt > 0) ? 0 : 0.5 * this.blur * Math.min(1.5, (1 / 60) / this.dt * 1);   /* the shutter stays open for a 120th of a second, whatever the frame rate */
    const D = this.uc.uDof.value, c = g.cine && g.cine.active, P = c && c.focus && c.focus.x !== undefined ? c.focus : g.player, on = c && P && !(g.player && g.player.human && P === g.player) ? 1 : 0; D.x += (on - D.x) * Math.min(1, this.dt * 4); if (D.x < 0.01) D.x = 0; if (on) { const e = cam.matrixWorld.elements, z = Math.max(cam.near * 2, -((P.x - e[12]) * e[8] + ((P.y || 0) + (P.R || 0) - e[13]) * e[9] + (P.z - e[14]) * e[10])); D.y += (z - D.y) * (D.x < 0.05 || this.reset > 0 ? 1 /* a cut: the new shot is sharp at once */ : Math.min(1, this.dt * 5)); }
  }
  end() { const c = this.G.camera; c.projectionMatrix.copy(this.pr); c.projectionMatrixInverse.copy(this.pri); }
  render(r, write, read, dt) {
    this.dt = dt > 0 ? Math.min(dt, 0.1) : 0; const g = this.G, ao = g.ao, cam = g.camera, W = read.width | 0, H = read.height | 0, depth = (ao && ao.didSwap ? write : read).depthTexture; this.needsSwap = false; if (!depth) return; const U = this.u, e = this.pr.elements;
    if (this.h[0].width !== W || this.h[0].height !== H) { for (const t of this.h) t.setSize(W, H); this.reset = 2; }
    const a = this.h[this.n & 1], b = this.h[(this.n + 1) & 1]; U.tDepth.value = depth; U.uNF.value.set(cam.near, cam.far); U.uFull.value.set(W, H); U.uProjS.value.set(e[0], e[5]); U.tCur.value = read.texture; U.tHist.value = b.texture; U.uCamW.value.copy(cam.matrixWorld); U.uPrevVP.value.copy(this.pvp); U.uJit.value.set(-this.j[0], -this.j[1]); U.uReset.value = this.reset > 0 || !this.taa ? 1 : 0; U.uSea.value = g.world && g.world.mode === 'space' ? -1e9 : SEA;
    let n = 0; for (const m of g.monsters) { const c = m.chest, l = this.last.get(m); if (!c) continue; if (l && n < 4 && m.alive) { U.uMon.value[n].set(m.x, m.y + 1.1 * m.R, m.z, 2.4 * m.R); const v = U.uMonV.value[n].set(m.x - l.x, m.y - l.y, m.z - l.z); if (v.length() > 3 * m.R) v.set(0, 0, 0); n++; } if (l) l.set(m.x, m.y, m.z); else if (this.last.size < 12) this.last.set(m, new THREE.Vector3(m.x, m.y, m.z)); } U.uMonN.value = n;
    this.quad.material = this.m; r.setRenderTarget(a); this.quad.render(r); this.quad.material = this.mc; this.uc.tIn.value = a.texture; this.lens(g, cam); r.setRenderTarget(write); this.quad.render(r); this.needsSwap = true;
    UL.hist.value = a.texture; { const i = this.n & 1; this.ue.tOld.value = this.ey[1 - i].texture; this.ue.uLod.value = Math.max(0, Math.log2(H / 10)); this.ue.uK.value = this.reset > 0 || (g.t < 0.4 && !g.attract) ? 1 : 1 - Math.exp(-0.9 * this.dt); this.quad.material = this.me; r.setRenderTarget(this.ey[i]); this.quad.render(r); EYE.tex.value = this.ey[i].texture; } this.pv.copy(this.view); this.pvp.multiplyMatrices(this.pr, this.view); this.pvP0 = e[0]; this.pvP5 = e[5]; if (this.reset > 0) this.reset--;
  }
  dispose() { UL.K.value.x = 0; UL.hist.value = BLANK; for (const t of this.h) t.dispose(); for (const t of this.ey) t.dispose(); this.me.dispose(); this.m.dispose(); this.mc.dispose(); this.quad.dispose(); }
}
const BLANK = UL.hist.value;

/** both passes for a freshly made composer, or null; every program is compiled here */
export function createUltra(game, composer, camera, onFail) {
  try {
    attachDepthTextures(composer); const ao = new UltraAO(camera, onFail), ul = new Ultra(game);
    try { const r = composer.renderer, prev = r.getRenderTarget(), geo = ao.quad._mesh.geometry, go = (ms, rt) => { const sc = new THREE.Scene(); for (const m of ms) { const q = new THREE.Mesh(geo, m); q.frustumCulled = false; sc.add(q); } r.setRenderTarget(rt); r.compile(sc, camera); }; try { go(ao.mats, ao.gA); go([ul.m, ul.mc, ul.me], ul.h[0]); } finally { r.setRenderTarget(prev); } } catch (e) { /* the first frame compiles them */ }
    return { ao, ul };
  } catch (e) { console.warn('ultra unavailable:', e); return null; }
}
