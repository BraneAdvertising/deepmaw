// THE AIR SEEN FROM ABOVE (sea worlds, stages 1 to 3). What changes with height, as one continuous function of the monster's real size in metres, so no re-base shows:
//   deck    a cloud layer about 1.5 km up. A 300 m monster looks up at it, a 2 km one stands in it to the chest, a 100 km one wades through a film round its ankles. Five octaves of the
//           shared noise, always the five that suit the size on screen; bodies tear holes that close slowly behind them; blows and landings push a ring outward; cyclones wind it up.
//   water   (a patch on this world's own copy of the sea shader) from high up waves shorter than the eye can see are no longer drawn as ripples: broad sun glint, wind lanes, currents,
//           the shadows of the clouds
//   sky     (a patch on this world's own copy of the sky shader) the blue thins to black above a bright rim
//   lights  the cities at night: a card of street lights per town, one draw call
// Everything hangs in the island group: it goes round the globe with the sea and rides along with the home planet into space.
import * as THREE from 'three';
import { BEND, BEND_GLSL } from '../bend.js';
import { LO } from '../model_fx.js';
import { clamp, lerp, smoothstep } from '../util.js';
import { noise3, N3_GLSL, cloudSheet } from './noise3.js';
import { SPU } from './spacemat.js';

const NH = 8, NS = 3, H0 = 1500, L3 = Math.log(3);
/** the cloud field at flat map point p (world units): x 0 clear .. 1 thick, y the same blurred, z wind lanes. Two reads of the baked sheet (noise3.js), three times apart in scale and turned against each
 *  other; uCS = 1 / tile length of both, uCM = their weights: they slide with the size on screen, so the pattern always has the detail the eye expects and never jumps */
const FIELD = `
#define SHN ${LO ? '256.' : '512.'}
uniform sampler2D uSheet; uniform vec2 uCS, uCM; uniform float uCov, uCT, uHoR; uniform int uStN; uniform vec4 uHole[${NH}], uShock; uniform vec4 uStorm[${NS}];
vec4 sheetAt(vec2 u){ u = u*SHN+.5; vec2 i = floor(u), f = u-i; f = f*f*f*(f*(f*6.-15.)+10.); return texture2D(uSheet,(i+f-.5)/SHN,-.4); }   // close by, a texel is wider than a pixel: round corners instead of facets
vec4 cloudAt(vec2 p){
  float st = 0., eye = 1.; vec2 q = p;
  if (uStN>0) for (int i=0;i<${NS};i++){ vec4 s = uStorm[i]; if (s.z<=0.) continue; vec2 d = p-s.xy; float r = length(d)/s.z; if (r>=1.) continue; float k = (1.-r)*(1.-r)*abs(s.w), a = sign(s.w)*k*4.2, c = cos(a), z = sin(a); q = s.xy+mat2(c,-z,z,c)*d; float th = atan(d.y,d.x)*sign(s.w), arm = .5+.5*cos(th*2.+log(r+.05)*7.5-uCT*.25); st += abs(s.w)*(smoothstep(1.,.55,r)*(-.13+.36*arm)+.34*smoothstep(.58,.22,r)); eye *= mix(1.,smoothstep(.025,.06,r),abs(s.w)); }   // a closed shield of cloud with a small eye, and bands that wind out of it and fray
  vec2 dr = vec2(uCT*.0004,0.); vec4 a = vec4(.5), b = vec4(.5); if (uCM.x>0.) a = sheetAt((mat2(.921,.390,-.390,.921)*q)*uCS.x+dr); if (uCM.y>0.) b = texture2D(uSheet,(mat2(.391,.920,-.920,.391)*q)*uCS.y+dr+.37);
  vec4 v = ((a-.5)*uCM.x+(b-.5)*uCM.y)/sqrt(uCM.x*uCM.x+uCM.y*uCM.y); float base = .5+v.a*.55+st; return vec4((v.r+base)*eye,(v.g+base)*eye,.5+v.b,a.g-.5); }
float holes(vec2 p, float w){ float o = 1.; if (length(p-uHole[0].xy)>uHoR) return o; for (int i=0;i<${NH};i++){ vec4 h = uHole[i]; if (h.w<=0.) continue; float d = length(p-h.xy)/h.z*(1.+1.5*w); o *= 1.-h.w*smoothstep(1.,.45,d); } return o; }
float thick(float v){ return smoothstep(uCov,uCov+.16,v); }
`;
const DECK_V = `varying vec3 vW, vP, vL, vU; uniform vec3 uSunDir; ${BEND_GLSL} void main(){ vec4 w = modelMatrix*vec4(position,1.); vW = w.xyz; vec3 b = dmBendP(w.xyz); vP = b; vL = normalize(dmFlatV(uSunDir,vW)); vec3 u = dmFlatV(cameraPosition-b,vW); vU = u; gl_Position = projectionMatrix*viewMatrix*vec4(b,1.); }`;
const DECK_F = `varying vec3 vW, vP, vL, vU; uniform vec3 uSunDir, uSunCol, uAmb, uFogCol; uniform float uA, uFogDen, uH, uNight, uRl, uAbove; ${FIELD}
void main(){
  if (vU.y*uAbove<0.) discard;   // from above only the near side of the shell: the sea writes no depth, so the clouds of the far side of the globe shone through it as lace
  vec3 V = cameraPosition-vP; float dist = length(V); V /= dist; vec4 F = cloudAt(vW.xz); float v = F.x; vec2 lg = max(abs(dFdx(vW.xz)),abs(dFdy(vW.xz))); float l0 = log2(max(lg.x,lg.y)*SHN+1e-9); if (v<uCov-.13 && uShock.w<=0.) { gl_FragColor = vec4(0.); return; }   // clear air: most of the sheet. (Below here no texture may rely on derivatives.)
  // close by a texel of the sheet is wider than a pixel: the same sheet, much finer, cuts billows into the edge and folds into the top
  vec2 qa = uCM.x>=uCM.y ? (mat2(.921,.390,-.390,.921)*vW.xz)*uCS.x : (mat2(.391,.920,-.920,.391)*vW.xz)*uCS.y; float la = l0+log2(uCM.x>=uCM.y?uCS.x:uCS.y), nw = smoothstep(1.2,-1.2,la), fold = 0.; qa += vec2(uCT*.0004,0.);
  if (nw>0.) { vec2 qd = qa*5.3+.21, qs = normalize(vL.xz+1e-5); vec4 D = textureLod(uSheet,qd,max(la+2.4,0.)); float E = textureLod(uSheet,qd+qs*.010,max(la+2.4,0.)).r, D2 = textureLod(uSheet,qd*4.7+.4,max(la+4.6,0.)).r; v += nw*((D.r-.5)*.34+(D2-.5)*.13); fold = nw*clamp((D.r-E)*9.+(D2-.5)*1.1,-.62,.30); }
  float ho = holes(vW.xz,F.w), d = smoothstep(uCov,uCov+mix(.16,.075,nw),v)*ho; { float r = length(vW.xz-uShock.xy)/max(uShock.z,1e-5), k = uShock.w; if (k>0.) { d *= 1.-k*smoothstep(1.,.80,r)*.9; d += k*exp(-pow((r-1.06)/.07,2.))*.5; } }
  // the wall of cloud pushed up round a body
  float rim = 0.; for (int i=0;i<2;i++){ vec4 h = uHole[i]; if (h.w<=0.) continue; float q = length(vW.xz-h.xy)/h.z; rim += h.w*exp(-pow((q-1.02)/.16,2.)); }
  d = clamp(d+rim*.55*smoothstep(uCov-.07,uCov+.04,v),0.,1.); if (d<.012) discard;
  vec3 L = normalize(vL), up = vU; float s1 = clamp(d+(F.y-F.x)*3.,0.,1.);   // deep in the cloud and lower than what surrounds it: in shade
  vec2 so = L.xz/max(length(L.xz),.01); float rl; { vec2 q = vW.xz; float k = .012; vec2 o1 = mat2(.921,.390,-.390,.921)*so*k, o2 = mat2(.391,.920,-.920,.391)*so*k, u1 = (mat2(.921,.390,-.390,.921)*q)*uCS.x+vec2(uCT*.0004,0.), u2 = (mat2(.391,.920,-.920,.391)*q)*uCS.y+vec2(uCT*.0004,0.)+.37;
    rl = 0.; if (uCM.x>0.) { float l = max(l0+log2(uCS.x),1.); rl += (textureLod(uSheet,u1-o1,l).g-textureLod(uSheet,u1+o1,l).g)*uCM.x; } if (uCM.y>0.) { float l = max(l0+log2(uCS.y),1.); rl += (textureLod(uSheet,u2-o2,l).g-textureLod(uSheet,u2+o2,l).g)*uCM.y; } rl = clamp(.78+rl*uRl,.12,1.5); }   // the slope towards the sun, over a few texels (a derivative of the filtered texture shows the filter's own steps)
  float lit = exp(-max(s1-d*.35,0.)*1.5)*mix(.8,rl,.8)*(1.+fold), core = d*d;
  vec3 c = uSunCol*lit*mix(.95,.72,core*(1.-lit)) + uAmb*(.55+.35*d); float sc = pow(max(dot(-V,normalize(uSunDir)),0.),6.); c += uSunCol*sc*(1.-d)*.7;
  // seen edge on, a layer is a wall: let it dissolve instead of drawing a line; the same where the eye passes through it
  float gz = smoothstep(.015,.10,abs(up.y)/length(up)), nr = smoothstep(.12,.55,dist/(uH*1.0+1e-6)); float f = 1.-exp(-pow(dist*uFogDen,2.));
  float a = d*mix(.96,.90,smoothstep(.3,1.,abs(up.y)))*uA*gz*nr; gl_FragColor = vec4(mix(c,uFogCol,f*.9),a*(1.-f*.65)); }`;

// SPEED: how a cloud looks does not depend on what stands in front of it. So the deck is shaded into a picture of half the size (a quarter of the pixels) at the start of the frame, and the
// deck in the scene only looks that picture up, pixel by pixel, with its own depth test. On the curling globe the deck is drawn the direct way.
const OUT = 'gl_FragColor = vec4(mix(c,uFogCol,f*.9),a*(1.-f*.65)); }'; if (!DECK_F.includes(OUT)) console.warn('skydeck: half size hook missing');
const LOW_F = DECK_F.replace(OUT, '{ float A = a*(1.-f*.65); gl_FragColor = vec4(mix(c,uFogCol,f*.9)*A,A); } }').replace('*SHN+1e-9);', '*SHN+1e-9)-.6;');
const COMP_V = `${BEND_GLSL} void main(){ vec4 w = modelMatrix*vec4(position,1.); gl_Position = projectionMatrix*viewMatrix*vec4(dmBendP(w.xyz),1.); }`;
const COMP_F = 'uniform sampler2D uPic; uniform vec2 uPx; void main(){ vec4 c = textureLod(uPic,gl_FragCoord.xy*uPx,0.); if (c.a<.004) discard; gl_FragColor = c; }';
const _sz = new THREE.Vector2(), _cc = new THREE.Color();

/** rings with geometric spacing: fine round the monster, wide at the horizon, right round the globe */
function deckGeo(r0, r1, nr, na) {
  const P = [0, 0, 0], I = []; for (let j = 0; j < nr; j++) { const r = r0 * Math.pow(r1 / r0, j / (nr - 1)); for (let i = 0; i < na; i++) { const a = 2 * Math.PI * (i + (j & 1) * 0.5) / na; P.push(Math.cos(a) * r, 0, Math.sin(a) * r); } }
  for (let i = 0; i < na; i++) I.push(0, 1 + (i + 1) % na, 1 + i); for (let j = 0; j + 1 < nr; j++) for (let i = 0; i < na; i++) { const a = 1 + j * na + i, b = 1 + j * na + (i + 1) % na, c = a + na, d = b + na; I.push(a, b, c, b, d, c); }
  const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.Float32BufferAttribute(P, 3)); g.setIndex(I); g.boundingSphere = new THREE.Sphere(new THREE.Vector3(), 1e6); return g;
}

const LIGHT_V = `attribute vec3 aP; attribute vec4 aQ; varying vec2 vQ; varying float vS, vK, vD; uniform float uUp; ${BEND_GLSL} void main(){ float r = aP.z*aQ.y; r = clamp(.0085*length(cameraPosition-vec3(aP.x,aQ.x,aP.y)), r, r*7.);   /* a town's glow stays a few pixels wide from any height */ vec3 w = vec3(aP.x+position.x*r, aQ.x+uUp*r, aP.y+position.z*r); vQ = position.xz; vS = aQ.z; vK = aQ.w; vec3 b = dmBendP((modelMatrix*vec4(w,1.)).xyz); { vec3 e = cameraPosition-b; float l = length(e); b += e/l*min(r*1.2,l*.02); } vD = r/max(length(cameraPosition-b),1e-5); gl_Position = aQ.y<=0. ? vec4(2.,2.,2.,1.) : projectionMatrix*viewMatrix*vec4(b,1.); }`;
const LIGHT_F = `varying vec2 vQ; varying float vS, vK, vD; uniform float uA; ${N3_GLSL}
void main(){ float r = length(vQ); if (r>1.) discard; float a = vS*6.283; mat2 R = mat2(cos(a),-sin(a),sin(a),cos(a)); vec2 q = R*vQ; float n = n4(vec3(q*2.2,vS*31.)).r, den = smoothstep(.05,.9,(1.-r)*1.25+(n-.5)*.9);
  // streets: a grid in the middle, arteries that run out into the land; lamps along them; a few white blocks of light
  float g = mix(14.,26.,vK), px = clamp(.55/(vD*180.),.02,.9); vec2 f = abs(fract(q*g)-.5), id = floor(q*g); float ln = smoothstep(.10+px,.02,min(f.x,f.y)), av = smoothstep(.030+px*.05,.004,min(abs(q.x+.10*sin(q.y*4.)),abs(q.y-.12*sin(q.x*3.+1.))))+smoothstep(.026+px*.05,.004,abs(r-.52+.05*sin(atan(q.y,q.x)*3.)));
  float lamp = .55+.9*n4(vec3(q*g*3.1,2.5)).g, blk = step(.80,n4(vec3(id+.5,vS*17.)).b)*smoothstep(.5,.2,max(f.x,f.y)); vec3 na = vec3(1.,.56,.22), wh = vec3(.86,.92,1.);
  float far = smoothstep(.05,.012,vD); vec3 c = na*(ln*den*den*1.1*lamp + av*(1.-smoothstep(.55,1.,r))*1.7*lamp) + wh*blk*den*.9; c = mix(c, na*den*1.15+wh*den*den*.45, far); c += na*.16*exp(-r*r*3.)*(1.-smoothstep(.7,1.,r)); gl_FragColor = vec4(c*uA*smoothstep(.30,.10,vD),1.); }`   /* right under the monster the town has its own windows: no drawn streets over it */;

/** lines put into a shader at its markers; every marker must be there, or nothing is changed */
function insert(f, what, at) {
  const miss = Object.keys(at).filter((k) => !f.includes('/*@' + k + '*/')); if (miss.length) { console.warn('skydeck: ' + what + ' shader hooks missing: ' + miss.join(', ')); return null; }
  for (const k in at) f = f.split('/*@' + k + '*/').join(at[k]); return f;
}
export class SkyDeck {
  /** sheet: the baked cloud sheet (yield* SkyDeck.sheet() in the world's generator) */
  static *sheet() { return yield* cloudSheet(LO ? 256 : 512); }
  constructor(world, sheet) {
    this.w = world; this.unit = world.unit; const m = world.mood, U = world.waterMat.uniforms, night = world.moodKey === 'night'; this.night = night;
this.F = { uSheet: { value: sheet }, uCS: { value: new THREE.Vector2(1, 1) }, uCM: { value: new THREE.Vector2(1, 0) }, uCov: { value: 0.5 }, uHole: { value: Array.from({ length: NH }, () => new THREE.Vector4()) }, uShock: { value: new THREE.Vector4() }, uStorm: { value: Array.from({ length: NS }, () => new THREE.Vector4()) }, uCT: SPU.uTime, uStN: { value: 0 }, uHoR: { value: 0 } };
    const amb = new THREE.Color(m.hemiSky).lerp(new THREE.Color(m.skyHor), 0.5).multiplyScalar(night ? 0.30 : 0.42), sun = new THREE.Color(m.sunColor).lerp(new THREE.Color(0xffffff), world.moodKey === 'day' ? 0.6 : 0).multiplyScalar(night ? 0.17 : world.moodKey === 'sunset' ? 0.72 : 0.72);
    this.mat = new THREE.ShaderMaterial({ name: 'deck', uniforms: { ...this.F, dmBend: { value: BEND.v }, dmBendM: { value: BEND.m }, uSunDir: { value: world.sunDir }, uSunCol: { value: sun }, uAmb: { value: amb }, uFogCol: U.uFogCol, uFogDen: U.uFogDen, uA: { value: 0 }, uH: { value: 1 }, uRl: { value: 1 }, uAbove: { value: 1 }, uNight: U.uNight }, vertexShader: DECK_V, fragmentShader: DECK_F, transparent: true, depthWrite: false, side: THREE.DoubleSide });
    this.mesh = new THREE.Mesh(deckGeo(0.6, 700, LO ? 26 : 40, LO ? 40 : 64), this.mat); this.mesh.frustumCulled = false; this.mesh.renderOrder = 3; this.mesh.visible = false; this.mesh.name = 'skydeck'; world.isleGroup.add(this.mesh);
    this.compMat = new THREE.ShaderMaterial({ name: 'deckPic', uniforms: { uPic: { value: null }, uPx: { value: new THREE.Vector2(1, 1) }, dmBend: { value: BEND.v }, dmBendM: { value: BEND.m } }, vertexShader: COMP_V, fragmentShader: COMP_F, transparent: true, depthWrite: false, side: THREE.DoubleSide, blending: THREE.CustomBlending, blendSrc: THREE.OneFactor, blendDst: THREE.OneMinusSrcAlphaFactor });
    this.comp = new THREE.Mesh(this.mesh.geometry, this.compMat); this.comp.frustumCulled = false; this.comp.renderOrder = 3; this.comp.visible = false; this.comp.name = 'skydeckPic'; world.isleGroup.add(this.comp);
    this.lowMat = new THREE.ShaderMaterial({ name: 'deckLow', uniforms: this.mat.uniforms, vertexShader: DECK_V, fragmentShader: LOW_F, blending: THREE.NoBlending, depthTest: false, depthWrite: false, side: THREE.DoubleSide });
    this.low = new THREE.Mesh(this.mesh.geometry, this.lowMat); this.low.frustumCulled = false; this.low.matrixAutoUpdate = this.low.matrixWorldAutoUpdate = false; this.lowScene = new THREE.Scene(); this.lowScene.matrixWorldAutoUpdate = false; this.lowScene.add(this.low);
    this.rt = new THREE.WebGLRenderTarget(4, 4, { type: THREE.HalfFloatType, depthBuffer: false, generateMipmaps: false }); this.compMat.uniforms.uPic.value = this.rt.texture; this.camM = new Float32Array(32); this.stamp = this.done = 0;
    this.mat.addEventListener('dispose', () => { this.rt.dispose(); this.lowMat.dispose(); this.unhook(); });
    this.hook = (gl, scene, cam, rt) => this.shade(gl, cam, rt);
    { const w = new THREE.Mesh(this.mesh.geometry, this.lowMat); w.visible = false; w.frustumCulled = false; w.name = 'skydeckWarm'; w.userData.ownScene = this.lowScene; world.isleGroup.add(w); }   /* never shown: it is there so that the warm-up links the small picture's program with all the others, in slices */
    this.trail = []; this.shT = 0; this.storms = []; this.hi = 0; this.alt = 0; this.dk = 0; this.lights = null; this.patchWater(world.waterMat); this.patchSky(world.skyMat); this.coarseSea(world.water);
  }
  unhook() { const S = this.hooked; if (S && S.onBeforeRender === this.hook) S.onBeforeRender = THREE.Object3D.prototype.onBeforeRender; this.hooked = null; }
  /** half: the deck comes from the small picture, painted before the scene that shows it; else it is drawn directly */
  mode(half, on) { this.mesh.visible = on && !half; this.comp.visible = on && half; const S = half && on ? this.w.scene : null; if (S !== this.hooked) { this.unhook(); if (S) { S.onBeforeRender = this.hook; this.hooked = S; } } }
  shade(gl, cam, rt) {
    if (!this.comp.visible || !cam.isPerspectiveCamera) return; if (rt) _sz.set(rt.width, rt.height); else gl.getDrawingBufferSize(_sz); const w = Math.max(4, Math.ceil(_sz.x / 2)), h = Math.max(4, Math.ceil(_sz.y / 2)), M = this.camM, a = cam.matrixWorldInverse.elements, b = cam.projectionMatrix.elements; let same = this.done === this.stamp && this.rt.width === w && this.rt.height === h;
    for (let i = 0; i < 16; i++) { const p = Math.fround(a[i]), q = Math.fround(b[i]); if (M[i] !== p || M[i + 16] !== q) { same = false; M[i] = p; M[i + 16] = q; } } if (same) return; this.done = this.stamp;   /* several passes may show the scene: one picture a frame */
    this.rt.setSize(w, h); this.compMat.uniforms.uPx.value.set(1 / _sz.x, 1 / _sz.y); this.comp.updateWorldMatrix(true, false); this.low.matrixWorld.copy(this.comp.matrixWorld); this.paint(gl, cam);
  }
  paint(gl, cam) { const t = gl.getRenderTarget(), f = gl.getActiveCubeFace(), l = gl.getActiveMipmapLevel(), al = gl.getClearAlpha(), ac = gl.autoClear; gl.getClearColor(_cc); gl.setRenderTarget(this.rt); gl.setClearColor(0x000000, 0); gl.autoClear = true; gl.render(this.lowScene, cam); gl.autoClear = ac; gl.setClearColor(_cc, al); gl.setRenderTarget(t, f, l); }
  /** SPEED: from high up a wave is far below a pixel: the sea is drawn with every fourth line of its grid (a sixteenth of the triangles). Both sets lie in one index buffer; the draw range chooses */
  coarseSea(m) {
    const p = m && m.geometry && m.geometry.parameters, n = p && p.widthSegments, I = m && m.geometry.index; if (!n || n !== p.heightSegments || !I || n < 32) return; const S = 4, v = n + 1, L = []; for (let i = 0; i < n; i += S) L.push(i); L.push(n);
    const k = L.length - 1, f = I.count, A = v * v > 65535 ? new Uint32Array(f + 6 * k * k) : new Uint16Array(f + 6 * k * k); A.set(I.array); let o = f; for (let j = 0; j < k; j++) for (let i = 0; i < k; i++) { const a = L[j] * v + L[i], b = L[j + 1] * v + L[i], c = L[j + 1] * v + L[i + 1], d = L[j] * v + L[i + 1]; A[o++] = a; A[o++] = b; A[o++] = d; A[o++] = b; A[o++] = c; A[o++] = d; }
    m.geometry.setIndex(new THREE.BufferAttribute(A, 1)); m.geometry.setDrawRange(0, f); this.sea = { m, f, n: A.length - f, on: false, g: this.w.waterMat.uniforms.uBlastG, g0: this.w.waterMat.uniforms.uBlastG.value };
  }
  /** this world's copy of the sea shader: own lines at the markers of js/world.js (slash, star, @name). A marker that is gone is named in a warning, and the sea stays the plain one */
  patchWater(mat) {
    const f = insert(mat.fragmentShader, 'sea', {
      decl: `#define OFFSH 24.\nuniform float uHi, uDk, uDH, uFar; ${FIELD}`,
      // from here up, and far out at any height (hiL), the ripples are below a pixel: the six wave trains, the lace and their second copy are not computed at all
      waves: 'float hiL = max(uHi, uFar*smoothstep(70., 480., dM)); bool nearSea = hiL < .985; if (nearSea) ', near: 'if (nearSea)', touch: 'lc *= 1.-hiL; tN *= 1.-.88*uHi;',
      normal: 'vec4 hiF = vec4(.5); vec2 hiO = normalize(vSun).xz/max(normalize(vSun).y,.22)*uDH; if (uHi+uFar>.01) hiF = cloudAt(vWorld.xz+hiO); float wind = hiF.z; slope *= mix(1.,.02,hiL);',
      foam: 'crest *= 1.-hiL; tFoam *= mix(1.,.25+.5*smoothstep(.4,.7,wind),uHi);',
      light: `if (uHi+uFar>.01) { vec3 Ng = normalize(vec3(hiF.w*1.1,1.,(wind-.5)*.42)); float gl = pow(max(dot(reflect(-V,Ng),L),0.),mix(40.,11.,wind)); col += uSunCol*gl*hiL*(.10+.75*smoothstep(.30,.72,wind))*(1.-foam)*(1.-.75*uNight)*(1.-uCalm*.35); col *= 1.+hiL*.42*(wind-.5); }
  if (uDk>.01) { float cs = thick(hiF.y)*holes(vWorld.xz+hiO,hiF.w); col *= 1.-cs*uDk*mix(.62,.25,uNight); }`,
      // the fine depth layers of the sixteen nearest islands: from high up only looked at where the coarse depth of the whole sea says that a shore is near
      isles: 'bool offSh = false; if (!nearSea && uSeaA.z > 0.) { float cz = -1e6; vec2 sv = vWorld.xz/(2.*uSeaA.x)+0.5; cz = texture2D(uSeaTex, sv).r*uSeaA.y; if (uSea2A.z > 0.) { vec2 s2 = vWorld.xz/(2.*uSea2A.x)+0.5; if (s2.x>0.&&s2.x<1.&&s2.y>0.&&s2.y<1.) cz = max(cz, texture2D(uSea2Tex, s2).r*uSea2A.y); } offSh = sv.x>0.&&sv.x<1.&&sv.y>0.&&sv.y<1. && cz < -OFFSH*uSc; }',
      isle: 'if (offSh) break;',
    }); if (!f) return;
    mat.fragmentShader = f; this.WU = { uHi: { value: 0 }, uFar: { value: 0 }, uDk: { value: 0 }, uDH: { value: 1 } }; Object.assign(mat.uniforms, this.F, this.WU); mat.needsUpdate = true;
  }
  patchSky(mat) {
    const f = insert(mat.fragmentShader, 'sky', {
      // a macro does not expand inside itself: from here on the names mean the weather's value as it looks from this height
      decl: 'uniform float uAlt,uDkS,uDip;\n#define uCloud (uCloud*(1.-uDkS))\n#define uStars max(uStars,uAlt*smoothstep(.12,.4,h)*.8)',
      hor: 'h += uDip;', air: '{ float k = smoothstep(-.01,.20,h)*uAlt; col = mix(col, uTop*.55, smoothstep(0.,.45,k)*.8); col = mix(col, uTop*vec3(.02,.03,.055), smoothstep(.2,1.,k)); }',
    }); if (!f) return;
    mat.fragmentShader = f; this.SU = { uAlt: { value: 0 }, uDkS: { value: 0 }, uDip: { value: 0 } };   /* uDip: on a globe the horizon lies below eye level, all the way round */ Object.assign(mat.uniforms, this.SU); mat.needsUpdate = true;
  }
  /** a ring runs through the clouds from (x, z): a landing, a roar, a blast. r: how far it goes (world units) */
  shock(x, z, r, k = 1) { const S = this.F.uShock.value; S.set(x, z, r * 0.12, k); this.shR = r; this.shT = 1; this.shK = k; }
  /** per frame, before the picture: x, z, R of the monster the camera follows */
  update(dt, x, z, R, others, cam) {
    const u = this.unit, Rp = Math.max(1, R / u), F = this.F, ls = Math.log(Rp) / L3, l0 = Math.floor(ls), fr = ls - l0; this.hi = smoothstep(Math.log(125), Math.log(800), Math.log(Rp)); this.dk = smoothstep(Math.log(380), Math.log(1100), Math.log(Rp)); this.alt = smoothstep(Math.log(1800), Math.log(60000), Math.log(Rp));
    F.uCS.value.set(1 / (12 * Math.pow(3, l0) * u), 1 / (36 * Math.pow(3, l0) * u)); { const q = smoothstep(0.4, 0.66, fr); F.uCM.value.set(1 - q, q); }   /* the finer sheet leaves before its cells are flakes */
    const h = (H0 + 0.05 * Math.max(0, Rp - 3000)) * u, M = this.mesh; this.h = h; M.position.set(x, h, z); { const s = Math.max(0.02, R * 0.45); M.scale.set(s, 1, s); } this.mat.uniforms.uH.value = Math.max(h, 0.10 * R); this.mat.uniforms.uA.value = this.dk; this.mat.uniforms.uRl.value = 4.2; this.mat.uniforms.uAbove.value = !cam || cam.position.y > h ? 1 : 0; this.comp.position.copy(M.position); this.comp.scale.copy(M.scale); this.stamp++; this.mode(!(BEND.v[0] > 0) && !!this.w.scene && !SkyDeck.direct, this.dk > 0.004 && this.live !== false);
    F.uCov.value = 0.60;
    // the holes: the bodies themselves, then a trail of older ones that close
    const L = F.uHole.value, wade = smoothstep(h * 0.35, h * 1.1, 2.3 * R); L[0].set(x, z, 1.75 * R, wade); let o = null; if (others) for (const m of others) if (m.alive && !m.leftBehind && Math.hypot(m.x - x, m.z - z) > 0.01 && (!o || m.R > o.R)) o = m; if (o) L[1].set(o.x, o.z, 1.75 * o.R, smoothstep(h * 0.35, h * 1.1, 2.3 * o.R)); else L[1].w = 0;
    const T = this.trail, q = T[0]; if (!q || Math.hypot(q.x - x, q.z - z) > 1.1 * R) { const n = T.length >= NH - 2 ? T.pop() : {}; n.x = x; n.z = z; n.r = 1.6 * R; n.a = 1; T.unshift(n); } for (let i = 0; i < NH - 2; i++) { const t = T[i]; if (!t) { L[i + 2].w = 0; continue; } t.a = Math.max(0, t.a - dt / 9); L[i + 2].set(t.x, t.z, t.r * (0.75 + 0.35 * t.a), wade * t.a * 0.92); }
    if (this.shT > 0) { this.shT = Math.max(0, this.shT - dt / 3.2); const S = F.uShock.value, e = 1 - this.shT; S.z = this.shR * (0.12 + 0.88 * (1 - (1 - e) * (1 - e))); S.w = this.shK * this.shT * this.dk; } else F.uShock.value.w = 0;
    for (let i = 0; i < NS; i++) { const s = this.storms[i], S = F.uStorm.value[i]; if (s && s.r > 0) S.set(s.x, s.z, s.r, s.spin); else S.z = 0; }
    F.uStN.value = this.storms.some((s) => s && s.r > 0 && Math.hypot(s.x - x, s.z - z) < s.r + 60 * R) ? 1 : 0; F.uHoR.value = this.trail.length ? 3 * R + this.trail.reduce((m, t) => Math.max(m, Math.hypot(t.x - x, t.z - z) + 1.4 * t.r), o ? Math.hypot(o.x - x, o.z - z) + 2.5 * o.R : 0) : 3 * R;
    if (this.WU) { this.WU.uHi.value = this.hi; this.WU.uFar.value = smoothstep(Math.log(122), Math.log(210), Math.log(Rp));   /* the ripples stay round the monster and do not run to the horizon; at the hand-off from the city this is still 0 */ this.WU.uDk.value = this.dk * 0.9; this.WU.uDH.value = Math.max(h, 0.10 * R);   /* the shadow stands clear of its cloud at every size */ } if (this.SU) { this.SU.uAlt.value = this.alt; this.SU.uDkS.value = this.dk; const k = BEND.v[0]; let dip = 0; if (k > 0 && cam) { const c = 1 / (1 + Math.max(0, cam.position.y) * k); dip = Math.sqrt(Math.max(0, 1 - c * c)); } this.SU.uDip.value = this.dip = dip; }
    const Z = this.sea; if (Z) { const on = this.hi >= 0.985 && !(BEND.v[0] > 0); if (on !== Z.on) { Z.on = on; if (on) Z.m.geometry.setDrawRange(Z.f, Z.n); else Z.m.geometry.setDrawRange(0, Z.f); Z.g.value = Z.g0 * (on ? 4 : 1); } }   /* on the globe the full grid: it has to bend */
    if (this.spray) this.spray.uThin.value = 1 - 0.72 * this.hi;
    if (this.lights) { const k = this.w.level > 1 ? 1 : this.hi; this.lights.visible = k > 0.01; this.lights.material.uniforms.uA.value = (this.night ? 3 : 0.8) * k; this.tickLights(); }
  }
  /** street lights of every town: list of { x, z, y, r, on() }. Night and dusk only */
  buildLights(list) {
    if (this.lights || !list.length || this.w.moodKey === 'day') return; const n = Math.min(list.length, LO ? 90 : 420), g = new THREE.InstancedBufferGeometry(), S = LO ? 1 : 4, P = [], I = []; for (let j = 0; j <= S; j++) for (let i = 0; i <= S; i++) P.push(2 * i / S - 1, 0, 2 * j / S - 1); for (let j = 0; j < S; j++) for (let i = 0; i < S; i++) { const a = j * (S + 1) + i; I.push(a, a + S + 1, a + 1, a + 1, a + S + 1, a + S + 2); }
    g.setAttribute('position', new THREE.Float32BufferAttribute(P, 3)); g.setIndex(I); const a = new Float32Array(n * 3), b = new Float32Array(n * 4); list.sort((p, q) => q.r - p.r); for (let i = 0; i < n; i++) { const t = list[i]; a.set([t.x, t.z, t.r * 1.7], i * 3); b.set([t.y, 1, (Math.abs(t.x * 12.9898 + t.z * 78.233) * 43.7) % 1, clamp(t.r / 1.5, 0, 1)], i * 4); }
    g.setAttribute('aP', new THREE.InstancedBufferAttribute(a, 3)); g.setAttribute('aQ', new THREE.InstancedBufferAttribute(b, 4)); g.instanceCount = n; g.boundingSphere = new THREE.Sphere(new THREE.Vector3(), 1e6);
    const m = new THREE.ShaderMaterial({ name: 'lights', uniforms: { uA: { value: this.night ? 3 : 0.8 }, uUp: { value: 0.06 }, uN3: { value: noise3() }, dmBend: { value: BEND.v }, dmBendM: { value: BEND.m } }, vertexShader: LIGHT_V, fragmentShader: LIGHT_F, transparent: true, depthWrite: false, blending: THREE.AdditiveBlending, polygonOffset: true, polygonOffsetFactor: -6, polygonOffsetUnits: -20 });
    this.lights = new THREE.Mesh(g, m); this.lights.frustumCulled = false; this.lights.renderOrder = 2.5; this.lights.name = 'citylights'; this.w.isleGroup.add(this.lights); this.LL = list.slice(0, n); this.li = 0;
  }
  tickLights() { const A = this.lights.geometry.attributes.aQ, L = this.LL, n = Math.min(40, L.length); let ch = false; for (let i = 0; i < n; i++) { this.li = (this.li + 1) % L.length; const o = L[this.li], k = o.on() ? 1 : 0, j = this.li * 4 + 1; if (A.array[j] !== k) { A.array[j] = k; ch = true; } } if (ch) A.needsUpdate = true; }
}
