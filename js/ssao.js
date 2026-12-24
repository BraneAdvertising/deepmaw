// Desktop-only screen-space ambient occlusion / contact shading (SSAO). Depth-only: it adds ZERO scene re-renders.
//
//   RenderPass (colour + DEPTH TEXTURE, both composer buffers) -> SSAOPass -> [UnrealBloom] -> GRADE -> Output
//
// SSAOPass runs four tiny full-screen draws (no scene geometry is drawn again):
//   1. raw AO    half resolution   16 depth taps (4 slice directions x 2 sides x 2 steps, horizon search), normal rebuilt from depth (min-difference side), SAO-style range falloff
//   2. blur H    half resolution   5 taps (0.5,1,1,1,0.5) = one full period of the fixed 4x4 Bayer pattern, depth-aware (edge stopping)
//   3. blur V    half resolution   same, vertical
//   4. composite full resolution   scene colour * AO, depth-aware (bilateral) upsample of the half-res AO; writes the composer's write buffer
// No temporal accumulation: the sample rotation is a fixed 4x4 ordered-dither tile that the blur cancels exactly, so nothing shimmers.
//
// Scale handling: the view-space position is rebuilt from the CURRENT camera near/far/projection (they change every frame: near 0.028 .. 3, far 40000)
// with e = 1-d (exact) so the linear depth stays accurate with a 24-bit depth buffer; the world radius is radiusK (2) x the monster radius (game.js feeds the radius every frame) and is
// converted to pixels per fragment; it is capped to a fraction of the screen height (the effective world radius shrinks with it, so the range test stays
// consistent), and the effect fades out when its screen radius gets small, with distance from the hero (fadeFrom/fadeTo) and below the sea surface.
//
// Gating (game.js): QUALITY[q].ao (medium / high) and AO_DEFAULT, URL override ?ao=0 / ?ao=1. Any failure (shader, GL error) disables the pass and the
// frame in flight is passed through untouched (needsSwap = false), so rendering never breaks.
import * as THREE from 'three';
import { Pass, FullScreenQuad } from 'three/addons/postprocessing/Pass.js';
import { AIR_GLSL, airUniforms, setAir } from './air_glsl.js';   /* LIGHT AND AIR */

export const AO_DEFAULT = true;   // on for the desktop medium / high tiers (QUALITY[q].ao); false = opt-in only (?ao=1); ?ao=0 always switches it off

// is AO wanted for this quality tier? ?ao=0 / ?ao=1 in the URL wins over everything (QA / opt-out)
export function aoWanted(Q) {
  let o = null; try { o = new URLSearchParams(location.search).get('ao'); } catch (e) { /* no location */ }
  if (o === '0' || o === 'off' || o === 'false') return false;
  if (o === '1' || o === 'on' || o === 'true') return true;
  return AO_DEFAULT && !!(Q && Q.ao);
}

// Both composer buffers need a depth texture: the RenderPass writes into whichever one is the read buffer this frame (the composer swaps them).
// Two separate DepthTexture objects on purpose: RenderTarget.clone() would share one image/source between them in r170.
export function attachDepthTextures(composer) {
  for (const rt of [composer.renderTarget1, composer.renderTarget2]) rt.depthTexture = new THREE.DepthTexture(Math.max(1, rt.width | 0), Math.max(1, rt.height | 0));
}

export const COMMON = `
uniform sampler2D tDepth;
uniform vec2 uNF;          // camera near, far
uniform vec2 uFull;        // full-resolution size in pixels (= the depth texture)
uniform vec2 uProjS;       // projection[0][0], projection[1][1]
float linZ(float d){ float e = 1.0 - d; return uNF.x * uNF.y / (uNF.y * e + uNF.x * d); }   // distance along the view axis; e = 1-d is exact for d >= 0.5
float fetchD(ivec2 p){ return texelFetch(tDepth, clamp(p, ivec2(0), ivec2(uFull) - 1), 0).r; }
vec3 viewPos(ivec2 p, float Z){ vec2 ndc = (vec2(p) + 0.5) / uFull * 2.0 - 1.0; return vec3(ndc / uProjS * Z, -Z); }
float bayer(ivec2 p){
  const float B[16] = float[16](0.,8.,2.,10., 12.,4.,14.,6., 3.,11.,1.,9., 15.,7.,13.,5.);
  return (B[(p.y & 3) * 4 + (p.x & 3)] + 0.5) / 16.0;
}
`;
export const VERT = 'varying vec2 vUv; void main(){ vUv = uv; gl_Position = vec4(position.xy, 0.0, 1.0); }';

/* LIGHT AND AIR: the red channel is the AO, the green one how much of the air along the view ray stands in the sun (js/air_glsl.js); both go through the same blur and upsample */
const RAW_FRAG = '#include <packing>\n' + COMMON + AIR_GLSL + `
uniform float uAoOn;
uniform float uRadius, uPxScale, uMaxPx, uIntensity, uBias, uPower, uSea, uFadeFrom, uFadeTo, uMinPx;
uniform vec4 uCamY;
varying vec2 vUv;
const int ND = 4, NS = 2;     // 4 slices x 2 sides x 2 steps = 16 depth taps
float aoAt(ivec2 hp, ivec2 fp, float d){
  if (d >= 1.0 || uAoOn < 0.5) return 1.0;                       // sky / open sea: nothing there
  float Z = linZ(d);
  float rpxU = uRadius * uPxScale / Z;                                         // screen radius (full-res px) of the world radius at this depth
  float fade = smoothstep(uMinPx, uMinPx * 3.5, rpxU) * (1.0 - smoothstep(uFadeFrom, uFadeTo, Z));
  if (fade <= 0.0) return 1.0;
  vec3 P = viewPos(fp, Z);
  float yw = dot(uCamY, vec4(P, 1.0));                                         // world height of the point: the water plane is transparent (no depth), so what is under it must not be darkened
  fade *= smoothstep(uSea - 0.15 * uRadius, uSea + 0.06 * uRadius, yw);
  if (fade <= 0.0) return 1.0;
  // normal from the depth buffer: on each axis use the neighbour with the smaller depth step (keeps silhouettes clean)
  float Zl = linZ(fetchD(fp + ivec2(-1, 0))), Zr = linZ(fetchD(fp + ivec2(1, 0))), Zd = linZ(fetchD(fp + ivec2(0, -1))), Zu = linZ(fetchD(fp + ivec2(0, 1)));
  vec3 dx = abs(Zr - Z) < abs(Z - Zl) ? viewPos(fp + ivec2(1, 0), Zr) - P : P - viewPos(fp + ivec2(-1, 0), Zl);
  vec3 dy = abs(Zu - Z) < abs(Z - Zd) ? viewPos(fp + ivec2(0, 1), Zu) - P : P - viewPos(fp + ivec2(0, -1), Zd);
  vec3 n = normalize(cross(dx, dy));
  float rpx = min(rpxU, uMaxPx);
  float R = rpx * Z / uPxScale;                                                // effective world radius (smaller than uRadius when the pixel radius was capped)
  float invR2 = 1.0 / (R * R);
  float ang0 = bayer(hp) * (3.14159265 / float(ND)), jit = bayer(hp + ivec2(1, 2));
  float occ = 0.0;
  // horizon search: ND slice directions x 2 sides x NS steps; per side the highest occluder elevation (sine, from the rebuilt normal), faded out towards the radius
  for (int k = 0; k < ND; k++) {
    float ang = ang0 + float(k) * (3.14159265 / float(ND));
    vec2 dir = vec2(cos(ang), sin(ang));
    for (int sd = 0; sd < 2; sd++) {
      vec2 dd = sd == 0 ? dir : -dir;
      float hm = 0.0;
      for (int j = 0; j < NS; j++) {
        float t = (float(j) + jit) / float(NS);
        ivec2 sp = fp + ivec2(round(dd * max(1.5, rpx * t)));
        if (sp.x < 0 || sp.y < 0 || sp.x >= int(uFull.x) || sp.y >= int(uFull.y)) continue;   // off screen: no occluder
        float d2 = texelFetch(tDepth, sp, 0).r;
        if (d2 >= 1.0) continue;
        vec3 v = viewPos(sp, linZ(d2)) - P;
        float vv = dot(v, v);
        float w = max(1.0 - vv * invR2, 0.0);                                  // range falloff: nothing beyond the radius (no halos from far geometry)
        hm = max(hm, dot(v, n) * inversesqrt(vv + 1e-12) * w);
      }
      occ += max(hm - uBias, 0.0);
    }
  }
  float ao = clamp(1.0 - uIntensity * occ / float(2 * ND), 0.0, 1.0);
  ao = pow(ao, uPower);
  return mix(1.0, ao, fade);
}
void main(){
  ivec2 hp = ivec2(gl_FragCoord.xy), fp = hp * 2; float d = fetchD(fp);
  vec3 vp = viewPos(fp, linZ(d));
  gl_FragColor = vec4(aoAt(hp, fp, d), uAir.x > 0.0 && uAirS.z > 0.0 ? airLit(vp, bayer(hp)) : 1.0, 0.0, 1.0);
}`;

const BLUR_FRAG = COMMON + `
uniform sampler2D tAO; uniform vec2 uDir; uniform vec2 uHalf; uniform float uSig;
void main(){
  ivec2 hp = ivec2(gl_FragCoord.xy);
  float d0 = fetchD(hp * 2);
  float Z0 = linZ(d0), ws = 0.0; vec2 sum = vec2(0.0);
  for (int k = -2; k <= 2; k++) {
    ivec2 q = clamp(hp + ivec2(uDir) * k, ivec2(0), ivec2(uHalf) - 1);
    float dq = fetchD(q * 2);
    float w = (k == 2 || k == -2) ? 0.5 : 1.0;
    { float t = (linZ(dq) - Z0) / (Z0 * uSig); w *= exp(-0.5 * t * t); }  // edge stopping on the relative depth step
    sum += texelFetch(tAO, q, 0).rg * w; ws += w;
  }
  gl_FragColor = vec4(sum / ws, 0.0, 1.0);
}`;

const COMP_FRAG = COMMON + AIR_GLSL + `
uniform sampler2D tColor, tAO; uniform vec2 uHalf; uniform float uStrength, uSig, uLumLo, uLumHi; uniform int uDebug;
void main(){
  ivec2 fp = ivec2(gl_FragCoord.xy);
  vec4 c = texelFetch(tColor, fp, 0);
  float d = texelFetch(tDepth, fp, 0).r;
  float a = 1.0, lit = 1.0, Z0 = linZ(d);
  {
    vec2 hc = (vec2(fp) + 0.5) * 0.5 - 0.5;                                  // half-res texel q sits exactly on full-res texel 2q
    ivec2 b = ivec2(floor(hc)); vec2 f = hc - vec2(b);
    float ws = 0.0, best = 1e9; vec2 sum = vec2(0.0), bestAO = vec2(1.0);
    for (int j = 0; j < 4; j++) {
      ivec2 o = ivec2(j & 1, j >> 1);
      ivec2 q = clamp(b + o, ivec2(0), ivec2(uHalf) - 1);
      float dq = fetchD(q * 2);
      vec2 aoq = texelFetch(tAO, q, 0).rg;
      float bil = (o.x == 1 ? f.x : 1.0 - f.x) * (o.y == 1 ? f.y : 1.0 - f.y);
      float t = (linZ(dq) - Z0) / (Z0 * uSig);
      float dist = abs(t);
      if (dist < best) { best = dist; bestAO = aoq; }
      float w = bil * exp(-0.5 * t * t);
      sum += aoq * w; ws += w;
    }
    vec2 al = ws > 1e-3 ? sum / ws : bestAO; a = d < 1.0 ? al.x : 1.0; lit = al.y;                                         // silhouette: no sample with a similar depth -> take the closest one
  }
  if (isnan(a) || isinf(a)) a = 1.0; a = clamp(a, 0.0, 1.0); if (isnan(lit) || isinf(lit)) lit = 1.0;   /* ---- FLICKER ---- a degenerate depth sample never darkens (or NaNs) the frame */
  if (uDebug == 1) { gl_FragColor = vec4(vec3(a * a * a), 1.0); return; }
  // AO only dims the ambient light: bright pixels (emissive windows / lamps / glow sources, hard sun) keep their light, so night lights and the bloom they feed are not dirtied
  float lum = dot(c.rgb, vec3(0.2126, 0.7152, 0.0722));
  vec3 o = c.rgb * mix(1.0, a, uStrength * (1.0 - smoothstep(uLumLo, uLumHi, lum)));
  if (uDebug == 2) { gl_FragColor = vec4(vec3(lit), 1.0); return; }
  if (uAir.x > 0.0) o = airMix(o, viewPos(fp, Z0), d >= 1.0, clamp(lit, 0.0, 1.0));   /* LIGHT AND AIR */
  gl_FragColor = vec4((any(isnan(o)) || any(isinf(o))) ? vec3(0.0) : clamp(o, vec3(0.0), vec3(64.0)), c.a);
}`;

export class SSAOPass extends Pass {
  constructor(camera, onFail) {
    super();
    this.camera = camera; this.onFail = onFail || null; this.needsSwap = true; this.failed = false; this._checked = false; this.didSwap = false;   // didSwap: this frame's AO'd image is in the read buffer and the AO-free scene in the write buffer (the bloom feeds its high-pass from the latter)
    // tunables (live: game.ao.intensity = 1.5 ...)
    this.scale = 1;           // the viewer's scale = the monster radius (set per frame by the game): the world radius and the distance fade follow it
    this.sea = 0;             // y of the water surface
    this.radiusK = 2.0;       // AO world radius = radiusK x scale
    this.fadeFromK = 40; this.fadeToK = 110;   // distance fade (view-axis distance) = K x scale: full effect up to 40 x, gone at 110 x
    this.intensity = 2.4; this.bias = 0.1; this.power = 1.0; this.strength = 1.0;
    this.minPx = 2.0;         // below this screen radius (in 720p pixels) the effect is off, fully on at 3.5 x
    this.maxPxK = 0.13;       // screen-radius cap as a fraction of the buffer height
    this.sigma = 0.035;       // relative depth step that counts as an edge (blur + upsample)
    this.lumLo = 0.9; this.lumHi = 3;   // scene luminance (linear HDR) above which the AO is faded out (emissive / bloom sources); lo = start, hi = fully off
    this.debug = 0;           // 1: show the AO only
    this.W = 0; this.H = 0;
    const mk = (frag, uniforms) => new THREE.ShaderMaterial({ vertexShader: VERT, fragmentShader: frag, defines: frag === RAW_FRAG ? { DM_AIR_MARCH: 1 } : {}, uniforms, depthTest: false, depthWrite: false, blending: THREE.NoBlending });
    const sh = {   // uniforms shared by the three materials that read the depth
      tDepth: { value: null }, uNF: { value: new THREE.Vector2(0.1, 1000) }, uFull: { value: new THREE.Vector2(1, 1) }, uProjS: { value: new THREE.Vector2(1, 1) },
    };
    this.air = airUniforms(); this.aoOn = true;   /* LIGHT AND AIR: aoOn false keeps the air when the governor drops the AO */
    this.mRaw = mk(RAW_FRAG, { ...sh, ...this.air, uAoOn: { value: 1 }, uRadius: { value: 1 }, uPxScale: { value: 1 }, uMaxPx: { value: 64 }, uIntensity: { value: 1 }, uBias: { value: 0.1 }, uPower: { value: 1 }, uSea: { value: 0 }, uFadeFrom: { value: 1e8 }, uFadeTo: { value: 2e8 }, uMinPx: { value: 2 }, uCamY: { value: new THREE.Vector4() } });
    this.mBlur = mk(BLUR_FRAG, { ...sh, tAO: { value: null }, uDir: { value: new THREE.Vector2(1, 0) }, uHalf: { value: new THREE.Vector2(1, 1) }, uSig: { value: 0.035 } });
    this.mComp = mk(COMP_FRAG, { ...sh, ...this.air, tColor: { value: null }, tAO: { value: null }, uHalf: { value: new THREE.Vector2(1, 1) }, uStrength: { value: 1 }, uSig: { value: 0.035 }, uLumLo: { value: 0.9 }, uLumHi: { value: 3 }, uDebug: { value: 0 } });
    this.mats = [this.mRaw, this.mBlur, this.mComp];
    const rtOpt = { type: THREE.UnsignedByteType, format: THREE.RGBAFormat, minFilter: THREE.NearestFilter, magFilter: THREE.NearestFilter, depthBuffer: false, stencilBuffer: false, generateMipmaps: false };
    this.rtA = new THREE.WebGLRenderTarget(2, 2, rtOpt); this.rtB = new THREE.WebGLRenderTarget(2, 2, rtOpt);
    this.rtA.texture.name = 'SSAO.a'; this.rtB.texture.name = 'SSAO.b';
    this.quad = new FullScreenQuad(this.mRaw);
  }
  // the composer passes the effective (pixel-ratio-multiplied, maybe fractional) size; the real size is read from the buffers every frame
  setSize(w, h) { this._resize(Math.max(1, Math.floor(w)), Math.max(1, Math.floor(h))); }
  _resize(W, H) {
    this.W = W; this.H = H; const hw = Math.ceil(W / 2), hh = Math.ceil(H / 2);
    this.rtA.setSize(hw, hh); this.rtB.setSize(hw, hh);
    this.mRaw.uniforms.uFull.value.set(W, H); this.mBlur.uniforms.uFull.value.set(W, H); this.mComp.uniforms.uFull.value.set(W, H);
    this.mBlur.uniforms.uHalf.value.set(hw, hh); this.mComp.uniforms.uHalf.value.set(hw, hh);
  }
  fail(e) {
    if (this.failed) return; this.failed = true; this.enabled = false; this.needsSwap = false; this.didSwap = false;
    try { console.warn('SSAO disabled:', e && e.message ? e.message : e); } catch (x) { /* no console */ }
    if (this.onFail) { try { this.onFail(e); } catch (x) { /* ignore */ } }
  }
  _programsOK(renderer) {
    for (const m of this.mats) { const p = renderer.properties.get(m).currentProgram; if (!p || (p.diagnostics && p.diagnostics.runnable === false)) return false; }
    return true;
  }
  render(renderer, writeBuffer, readBuffer) {
    this.needsSwap = !this.failed; this.didSwap = false;
    if (this.failed) return;
    const depth = readBuffer.depthTexture;
    if (!depth) { this.fail(new Error('no depth texture on the composer buffer')); return; }
    try {
      const cam = this.camera, W = readBuffer.width | 0, H = readBuffer.height | 0;
      if (W !== this.W || H !== this.H) this._resize(W, H);
      const pe = cam.projectionMatrix.elements, me = cam.matrixWorld.elements;
      const R = this.radiusK * this.scale, pxScale = pe[5] * 0.5 * H;
      const mr = this.mRaw.uniforms, mb = this.mBlur.uniforms, mc = this.mComp.uniforms;
      for (const u of [mr, mb, mc]) { u.tDepth.value = depth; u.uNF.value.set(cam.near, cam.far); u.uProjS.value.set(pe[0], pe[5]); }
      // screen-radius cap: relative to the height, and never more than 150 px (texture-cache friendly at 4K)
      mr.uRadius.value = R; mr.uPxScale.value = pxScale; mr.uMaxPx.value = Math.max(8, Math.min(this.maxPxK * H, 150));
      mr.uIntensity.value = this.intensity; mr.uBias.value = this.bias; mr.uPower.value = this.power;
      mr.uSea.value = this.sea; mr.uFadeFrom.value = this.fadeFromK * this.scale; mr.uFadeTo.value = this.fadeToK * this.scale; mr.uMinPx.value = this.minPx * H / 720;   // thresholds are in 720p pixels, so the fade distance must not grow with the resolution
      mr.uCamY.value.set(me[1], me[5], me[9], me[13]);
      mb.uSig.value = mc.uSig.value = this.sigma; mc.uStrength.value = this.strength; mc.uLumLo.value = this.lumLo; mc.uLumHi.value = this.lumHi; mc.uDebug.value = this.debug | 0;
      mr.uAoOn.value = this.aoOn ? 1 : 0; mc.uStrength.value = this.aoOn ? this.strength : 0; setAir(this.air, this.world, cam, this.scale);
      const q = this.quad;
      q.material = this.mRaw; renderer.setRenderTarget(this.rtA); q.render(renderer);
      q.material = this.mBlur; mb.tAO.value = this.rtA.texture; mb.uDir.value.set(1, 0); renderer.setRenderTarget(this.rtB); q.render(renderer);
      mb.tAO.value = this.rtB.texture; mb.uDir.value.set(0, 1); renderer.setRenderTarget(this.rtA); q.render(renderer);
      q.material = this.mComp; mc.tColor.value = readBuffer.texture; mc.tAO.value = this.rtA.texture;
      renderer.setRenderTarget(this.renderToScreen ? null : writeBuffer); q.render(renderer);
      if (!this._checked) { this._checked = true; if (!this._programsOK(renderer)) this.fail(new Error('shader program failed')); }
      this.didSwap = this.needsSwap;
    } catch (e) { this.fail(e); }
  }
  dispose() {
    this.rtA.dispose(); this.rtB.dispose(); for (const m of this.mats) m.dispose(); this.quad.dispose();
  }
}

// builds the pass for a freshly created composer (the render targets must still be unused); returns null (and logs) when anything goes wrong
export function createAO(composer, camera, onFail) {
  try {
    attachDepthTextures(composer); const pass = new SSAOPass(camera, onFail);
    // kick the three programs off now (synchronous compile() only starts them when KHR_parallel_shader_compile exists) so the first AO frame does not hitch; same render-target state as the real draws
    try {
      const r = composer.renderer, sc = new THREE.Scene(), prev = r.getRenderTarget(), geo = pass.quad._mesh.geometry;
      for (const m of pass.mats) { const me = new THREE.Mesh(geo, m); me.frustumCulled = false; sc.add(me); }
      r.setRenderTarget(pass.rtA); try { r.compile(sc, camera); } finally { r.setRenderTarget(prev); }
    } catch (e) { /* the first frame compiles them anyway */ }
    return pass;
  } catch (e) { try { console.warn('SSAO unavailable:', e); } catch (x) { /* ignore */ } return null; }
}
