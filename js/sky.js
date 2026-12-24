/* THE SKY (round 33): colour of the air, clouds with volume, sun, moon and stars, on one sphere, in one program. js/world.js builds the sphere and owns the uniforms, js/weather.js changes them.
   - Clouds are a layer with a flat base and lumpy tops: a ray walks through it in 16 steps, so far clouds show their sides and tops and near ones their undersides, and each step asks how much cloud
     stands between it and the sun. That is far too much for every pixel of every frame, so it is done for a picture of the whole dome (class Dome), one small tile now and then: a picture is finished in
     about six seconds, during which the last one fades over into it. The picture holds shapes only (how much body, how much sunlight, how much of the sky is covered), no colours: those are put on in the
     sky's own shader from the uniforms of the moment, so dusk, weather, lightning and the later stages act at once.
   - The noise is one tile, made once per page (skySheet).
   - Stars lie on the sphere itself (no rows, no stretching toward the horizon), few bright and many faint, a pixel or two wide at every resolution.
   - At night the "sun" of the world is the moon: a disc with its dark seas and a halo.
   Low and phones: one look into the tile for the clouds, one layer of stars.
   MARKERS: the comments with an @ are the places where the stages after the city put their own lines (js/tiers/skydeck.js, and see js/world.js): keep decl, hor and air, and the names col, h, d, uCloud, uStars in main(). uCloud only after decl. */
import * as THREE from 'three';
import { UW_GLSL } from './deepblue.js';

export const SKY_VERT = `varying vec3 vDir; void main(){ vDir = normalize(position); vec4 p = modelViewMatrix*vec4(position,1.); gl_Position = projectionMatrix*p; gl_Position.z = gl_Position.w; }`;
export const SKY_FRAG = `
varying vec3 vDir; uniform vec3 uTop,uHor,uGround,uSunDir,uSunCol,uCloudCol,uFogCol; uniform float uTime,uStars,uCloud,uBelow,uDisc,uMoon; uniform vec4 uFl; /* lightning: where to, how bright */ uniform sampler2D uSkyT;
#ifndef DM_SKYL
uniform sampler2D uSkyA,uSkyB; uniform vec3 uSkyK; /* how far A has faded over into B, the moment each was seen */
#endif
${UW_GLSL}
float sh(vec3 p){ p = fract(p*vec3(.1031,.1030,.0973)); p += dot(p,p.yzx+33.33); return fract((p.x+p.y)*p.z); }
/* stars of one size of cell: n cells along the radius, share of cells that hold one, steepness of the distribution of brightness. px: width of a pixel (radians) */
vec3 stars(vec3 d, float n, float share, float steep, float px){
  vec3 q = d*n, id = floor(q); float r = sh(id); if (r > share) return vec3(0.); vec3 o = vec3(sh(id+17.3),sh(id+41.7),sh(id+73.1)); vec3 s = normalize(id+.2+.6*o); vec3 e = cross(d,s); float a2 = dot(e,e);
  float m = pow(fract(r*917.3/share+o.x),steep), w = px*(.44+.42*m), c = fract(o.y*7.+o.z*13.); float tw = 1.-.35*(1.-smoothstep(.1,.6,d.y))*(.5+.5*sin(uTime*(2.+3.*o.z)+o.x*40.));
  return mix(vec3(1.,.80,.62),vec3(.72,.84,1.),smoothstep(.1,.75,c))*(.05+1.9*m)*exp(-a2/(w*w))*tw; }
/* the direction in which a picture that is some seconds old (age) shows what is now at p: the clouds have drifted on since */
vec3 domeAt(vec2 p, float age){ p += vec2(.0050,.0026)*age; float P = dot(p,p), h = (sqrt(max(.0196*P*P-(1.+P)*(.0196*P-1.),0.))-.14*P)/(1.+P); h = max(h,0.); return vec3(p.x*(h+.14),h,p.y*(h+.14)); }
vec2 domeUV(vec3 d){ float l = length(d.xz), t = atan(max(d.y,0.),max(l,1e-5))*.63662; return d.xz/max(l,1e-5)*(1.-pow(t,.7))*.5+.5; }
/*@decl*/
void main(){
  vec3 d = normalize(vDir); float h = d.y; if (uUw.x > 0.) { gl_FragColor = vec4(uwWater(d, 1.), 1.); return; }   /* the lens is under water (js/deepblue.js) */ /*@hor*/
  float s = max(dot(d,uSunDir),0.), low = (1.-smoothstep(.2,.55,uSunDir.y))*(1.-uMoon), px = length(fwidth(d))*.8;
  float az = dot(normalize(d.xz+1e-5),normalize(uSunDir.xz+1e-5));
  /* an evening is not orange all the way round: opposite the sun the horizon is rose and slate */
  vec3 hz = mix(uHor, uHor*vec3(.50,.66,1.35), low*smoothstep(.55,-.9,az)); float gt = pow(max(h,0.), mix(.42,.5,low));
  vec3 col = mix(hz, uTop, gt); col += low*gt*(1.-gt)*vec3(-.10,.16,.17)*min(uHor.r,1.);   /* between the orange and the blue lies a pale green-gold, not magenta */
  col = mix(col, uGround, smoothstep(0.0,-0.25,h));
  col = mix(col, uFogCol, uBelow*smoothstep(0.0,-0.004,h));   // far-clipped water (camera.far = 2.4/fogDen): below the horizon show the fog colour the water would have had (uBelow = 0: unchanged)
  /*@air*/
  float up = smoothstep(-.01,.12,h); vec3 disc = vec3(0.);
  if (uMoon > .5) {
    col += uSunCol*(pow(s,40.)*.05 + pow(s,900.)*.22*uDisc)*up;
    vec3 mx = normalize(cross(uSunDir,vec3(0.,1.,0.))), my = cross(mx,uSunDir); vec2 m = vec2(dot(d,mx),dot(d,my))/.021; float r2 = dot(m,m);
    if (s > .9 && r2 < 1.6) { float z = sqrt(max(1.-r2,0.)); vec3 n = vec3(m,z); float lit = smoothstep(-.12,.5,dot(n,normalize(vec3(-.62,.28,.74)))); vec2 q = m/(1.+z); float sea = textureLod(uSkyT,q*.13+vec2(.31,.62),2.5).a, cr = textureLod(uSkyT,q*.32+.17,1.).g;
      disc = vec3(1.,.965,.89)*(mix(.42,1.,smoothstep(.36,.60,sea))*(.86+.28*cr))*(.02+.78*lit)*smoothstep(1.+px*50.,1.-px*20.,sqrt(r2))*uDisc; }
  } else {
    col += uSunCol*(pow(s,8.)*mix(.13,.24,low) + pow(s,64.)*mix(.32,.30,low)*(.3+.7*uDisc) + pow(s,900.)*mix(3.,1.2,low)*uDisc);
    disc = uSunCol*smoothstep(mix(.9993,.99955,low),mix(.9998,.99975,low),s)*10.*uDisc;   /* uDisc 0: the picture the water mirrors, it makes the sun's glitter itself (js/shore.js) */
  }
  if (uStars > .01 && h > 0.) {
    float sk = uStars*smoothstep(.02,.35,h)*(1.-.75*uMoon*pow(s,14.)); vec3 st = stars(d,40.,.05,3.,px);
#ifndef DM_SKYL
    st += stars(d,105.,.085,4.,px*.9)*.40; { vec3 pn = normalize(vec3(.62,.34,-.71)); float b = dot(d,pn); vec2 q = vec2(dot(d,normalize(cross(pn,vec3(0.,1.,0.)))),d.y)*1.1; vec4 mw = texture2D(uSkyT,q*.42), mf = texture2D(uSkyT,q*1.7+.4);
      float g = exp(-b*b*22.)*(.35+1.1*mw.a)*smoothstep(.25,.75,mf.r*.45+mw.r*.6); disc += vec3(.30,.36,.52)*g*.05*sk; }
#endif
    disc += st*sk; }
  float open = 1., lum = .5;
  if (h > -.02) {
    float ov = clamp(uCloud-1.,0.,1.) /* WEATHER: above 1 the sky is overcast: the gaps close, the undersides stay uneven */, uc = min(uCloud,1.);
    vec3 dk = mix(uTop,hz,mix(.62,.30,low)), shade = mix(dk*mix(.72,.62,low) + uCloudCol*mix(.13,.05,low)*(1.-.6*uMoon), uCloudCol*.72 + vec3(.052,.038,.028)*uMoon*(1.-.55*max(h,0.)) /* at night the lights of the city stand in low clouds */, ov), sunny = uCloudCol*mix(mix(1.12,.42,uMoon),.46,low) + uSunCol*(.10+.36*low + pow(s,5.)*.35);
#ifdef DM_SKYL
    vec2 p = d.xz/(max(h,0.)+.14) + vec2(uTime*.0050,uTime*.0026), sd = uSunDir.xz/max(uSunDir.y+.25,.3); const float S = .15; float cov = mix(mix(.06,.40,uc), 1.3, smoothstep(0.,.55,ov)) + (textureLod(uSkyT,p*.021+.4,0.).a-.5)*mix(.62,.12,ov);
    { float v = texture2D(uSkyT,p*S).r, a = smoothstep(1.-cov,1.-cov+.26+.3*ov,v)*smoothstep(0.,.2,h)*mix(uc,1.,ov), lt = clamp(.62+(v-textureLod(uSkyT,(p+sd*.35)*S,2.).r)*1.4,0.,1.); col = mix(col,mix(shade,sunny,mix(lt,lt*.12,ov))*(1.-.35*ov*v),a*.94); open *= 1.-a; }
#else
    { vec2 dp = d.xz/(max(h,0.)+.14); vec4 c = mix(texture2D(uSkyA,domeUV(domeAt(dp,uTime-uSkyK.y))),texture2D(uSkyB,domeUV(domeAt(dp,uTime-uSkyK.z))),uSkyK.x); c *= c;   /* x body, y sunlight (both times cover), z cover, w ice */
      float on = smoothstep(0.,.2,uCloud), ci = c.w*on; col = mix(col, mix(uCloudCol*.98,sunny,low), ci); open *= 1.-ci*.6;
      /* the picture is a little coarser than the screen: the finest frays of the edges are put back here */
      float a = c.z, fr = texture2D(uSkyT,(dp+vec2(.0050,.0026)*uTime)*1.9).g-.5, a1 = clamp(a+fr*1.5*a*(1.-a),0.,1.); c.xy *= (a1/max(a,.004)); a = a1*on; c.xy *= on;
      vec3 L = (shade*c.x + sunny*c.y)*1.6; float f = smoothstep(.0,.17,h); /* far clouds stand in the haze */ L = mix(mix(hz*a,L,.35),L,f); a *= 1.; col = col*(1.-a) + L; open *= 1.-a; lum = smoothstep(.15,.75,(c.x+c.y)*1.6/max(a,.05)); }
#endif
    /* lightning stands in the clouds: bright round the bolt, thick parts darker, a weak light far round */
    if (uFl.w > .002) { vec3 fd = normalize(vec3(uFl.x,.32,uFl.z)); float fa = max(dot(d,fd),0.); col += vec3(.62,.70,1.)*uFl.w*(1.-open)*(.55*pow(fa,26.)+.20*pow(fa,5.)+.03)*(1.-.45*uMoon)*(.18+1.1*lum*lum)*smoothstep(0.,.12,h); }
    /* the edge of a cloud before the sun shines */
    col += uSunCol*pow(s,mix(26.,60.,uMoon))*4.*open*(1.-open)*mix(.45,.30,uMoon);
  }
  col += disc*open*open;
  gl_FragColor = vec4(col,1.);
}`;

/* ------------------------------------------------------------------ the dome picture ------------------------------------------------------------------ */
const DOME_V = `varying vec2 vU; void main(){ vU = position.xy*.5+.5; gl_Position = vec4(position.xy,0.,1.); }`;
const DOME_F = `
varying vec2 vU; uniform sampler2D uSkyT; uniform vec3 uSunDir; uniform float uTime,uCloud,uTx;
#define S .15
/* integral of clamp(x, 0, 1) */ float skI(float x){ return x <= 0. ? 0. : x < 1. ? .5*x*x : x-.5; }
void main(){
  vec2 e = vU*2.-1.; float rr = length(e); if (rr > 1.02) { gl_FragColor = vec4(0.); return; } float n = 1.-min(rr,1.), t = pow(n,1.42857)/.63662; float h = sin(t); vec2 dx = e/max(rr,1e-5)*cos(t);
  float low = 1.-smoothstep(.2,.55,uSunDir.y), ov = clamp(uCloud-1.,0.,1.), uc = min(uCloud,1.), dy = 1./16.; vec2 p = dx/(h+.14) + vec2(uTime*.0050,uTime*.0026), sd = uSunDir.xz/max(uSunDir.y+.25,.3);
  /* how much of the plane of the clouds one texel of this picture covers (its angle, over the slant of the ray) */
  float ang = uTx*2./max(.7*pow(max(n,.004),-.42857)*.63662,.3), l0 = log2(max(ang*.6/pow(h+.14,1.6),1e-5)*512.);
  float ci; { vec2 q = p*mat2(.86,.5,-.5,.86)*.62; float w = textureLod(uSkyT,q*.07,max(l0-4.4,0.)).a-.5; ci = textureLod(uSkyT,(q+w*.7)*vec2(.045,.13)+.13,max(l0-2.9,0.)).b; ci = smoothstep(.55,1.05,ci)*smoothstep(-.15,.3,w)*uc*(1.-ov)*smoothstep(.03,.4,h)*(.30+.25*low); }
  float cov = mix(mix(.06,.40,uc), 1.3, smoothstep(0.,.55,ov)) + (textureLod(uSkyT,p*.021+.4,0.).a-.5)*mix(.62,.12,ov);
  /* walk from the base (y 0) to the highest tops (y 1). g: how far inside the cloud, straight between two steps, so the light a stretch lets through is worked out exactly and no edge shows the steps */
  float T = 1., lb = max(l0+log2(S),0.), pl = 1./sqrt(h+.10), g0 = -1., lm = max(lb,log2(max(length(p)*.36*dy*S*512.,1.))-.6), X = 0., Y = 0.;
  float f0 = textureLod(uSkyT,p*1.13*S*3.1+.23,max(lb+1.63,0.)).g-.5, f1 = textureLod(uSkyT,p*1.13*S*9.7+.61,max(lb+3.28,0.)).g-.5, fr = (f0*.14+f1*.085)*(1.-.75*ov);   /* the fine lumps are the same for the whole walk: they would slide past one another as terraces */
  /* under a closed sky: how heavy the cloud hangs here, broad masses with ragged lower ones */ float bl = 0.; if (ov > 0.) bl = smoothstep(.2,.8,.5*textureLod(uSkyT,p*vec2(.075,.055)+.31,max(l0-3.8,0.)).a+.5*textureLod(uSkyT,p*vec2(.062,.05)+.7,max(l0-4.,0.)).r+.16*f0+.1*f1);
  for (int i = 0; i <= 16; i++) { float y = float(i)*dy; vec2 q = p*(1.+.36*y); float v = textureLod(uSkyT,q*S,lm).r, thr = 1.-cov+y*y*mix(.42,.55,ov)+.10*(1.-smoothstep(0.,.14,y)), g = (v-thr+fr)*mix(9.,6.,ov);
    if (i > 0 && max(g,g0) > 0.) { float e = abs(g-g0) < 1e-3 ? clamp(g,0.,1.) : (skI(g)-skI(g0))/(g-g0), al = 1.-exp(-e*pl*dy*9.), my = y-.5*dy;
      float oc = textureLod(uSkyT,(q+sd*(.16+.22*low))*S,lb+1.).r - (thr+.10), o2 = textureLod(uSkyT,(q+sd*.55)*S,lb+2.).r - (thr+.22);
      float lt = exp(-max(oc,0.)*mix(7.,10.,low)-max(o2,0.)*mix(3.5,6.,low)-(1.-my)*e*mix(1.1,.35,low)-max(v-thr,0.)*mix(.5,2.4,low))*(1.+(.45*f0+.3*f1)*(1.-.6*ov));
      lt = clamp(lt,0.,1.2)*(1.-.88*ov); float w = T*al*mix(1.,mix(1.55,.30,bl),ov); X += w*(.74+.42*my)*(1.+.16*f0*(1.-.5*ov))*(1.-lt); Y += w*lt; T *= 1.-al; if (T < .02) break; }
    g0 = g; }
  float k = smoothstep(.004,mix(.06,.02,ov),h)*mix(uc > .01 ? 1. : 0.,1.,ov); gl_FragColor = sqrt(clamp(vec4(X*k/1.6,Y*k/1.6,(1.-T)*k,ci),0.,1.));
}`;
/** the lightning of the moment, shared by every sky: unit vector to it from the lens, brightness (js/weather.js) */
export const SKYU = { uFl: { value: new THREE.Vector4(0, 1, 0, 0) } };
const TILES = 8;
class Dome {
  constructor() { this.n = 0; this.rt = []; this.i = 0; this.tile = 0; this.t = 0; this.key = ''; this.A = { value: null }; this.B = { value: null }; this.K = { value: new THREE.Vector3() }; this.at = [0, 0, 0]; this.fills = 0; }
  size(n) { if (this.n === n) return; for (const r of this.rt) r.dispose(); this.n = n; this.key = ''; this.tile = 0; this.rt = [0, 1, 2].map(() => { const r = new THREE.WebGLRenderTarget(n, n, { depthBuffer: false, minFilter: THREE.LinearFilter, magFilter: THREE.LinearFilter, generateMipmaps: false }); r.texture.userData.shared = true; return r; });
    if (!this.scene) { const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.BufferAttribute(new Float32Array([-1, -1, 0, 3, -1, 0, -1, 3, 0]), 3)); this.U = { uSkyT: { value: TEX }, uSunDir: { value: new THREE.Vector3(0, 1, 0) }, uTime: { value: 0 }, uCloud: { value: 0.8 }, uTx: { value: 1 / n } };
      this.mat = new THREE.ShaderMaterial({ uniforms: this.U, vertexShader: DOME_V, fragmentShader: DOME_F, depthTest: false, depthWrite: false, blending: THREE.NoBlending, toneMapped: false, fog: false }); this.scene = new THREE.Scene(); const m = new THREE.Mesh(g, this.mat); m.frustumCulled = false; this.scene.add(m); this.cam = new THREE.Camera(); }
    this.U.uTx.value = 1 / n; }
  /** tiles a (inclusive) to b of the picture i */
  draw(r, i, a, b) {
    const rt = this.rt[i], c = this.n / TILES, old = r.getRenderTarget(), ar = r.info.autoReset, ac = r.autoClear; r.info.autoReset = false; r.autoClear = false; rt.scissorTest = true;
    if (b - a === TILES * TILES - 1) { rt.scissor.set(0, 0, this.n, this.n); r.setRenderTarget(rt); r.render(this.scene, this.cam); } else for (let t = a; t <= b; t++) { rt.scissor.set((t % TILES) * c, Math.floor(t / TILES) * c, c, c); r.setRenderTarget(rt); r.render(this.scene, this.cam); }
    r.setRenderTarget(old); r.info.autoReset = ar; r.autoClear = ac;
  }
  see(U) { this.U.uSunDir.value.copy(U.uSunDir.value); this.U.uTime.value = U.uTime.value; this.U.uCloud.value = U.uCloud.value; }
  /** the whole picture at once: behind the loading screen */
  fill(r, U) { this.see(U); this.i = 0; this.draw(r, 0, 0, TILES * TILES - 1); this.A.value = this.B.value = this.rt[0].texture; this.at[0] = U.uTime.value; this.K.value.set(0, this.at[0], this.at[0]); this.tile = 0; this.fills++; }
}
let DOME = null;
const keyOf = (U) => { const d = U.uSunDir.value; return `${d.x.toFixed(3)},${d.y.toFixed(3)},${d.z.toFixed(3)}`; };
/** a world's sky gets the picture (generator step of World.build; one picture for all worlds of the page). size: 1024 on Medium, more above */
export function skyDome(r, mat, size) { if (mat.defines.DM_SKYL) return; if (!DOME) DOME = new Dome(); const D = DOME, U = mat.uniforms; D.size(size || D.n || 1024); U.uSkyA = D.A; U.uSkyB = D.B; U.uSkyK = D.K; const k = keyOf(U); if (D.key !== k) { D.key = k; D.fill(r, U); } }
/** drawn again as a whole: the weather of a match was set, or the graphics context came back */
export function skyFill(r, mat) { if (DOME && mat && mat.uniforms.uSkyA && DOME.n) DOME.fill(r, mat.uniforms); }
/** once per frame, before the picture is drawn: a tile every tenth of a second at most */
export function skyTick(r, mat, dt) {
  const D = DOME; if (!D || !mat || !mat.uniforms.uSkyA || !D.n) return; const U = mat.uniforms, N2 = TILES * TILES; if (Math.abs(U.uCloud.value - D.U.uCloud.value) > 0.35) { D.fill(r, U); return; }   /* a sudden change (a match begins under another sky): not over six seconds */ D.t += dt; if (D.t < 0.1) return; D.t = Math.min(D.t - 0.1, 0.1);
  if (D.tile === 0) { D.w = (D.i + 1) % 3; D.see(U); D.at[D.w] = U.uTime.value; } D.draw(r, D.w, D.tile, D.tile); D.tile++;
  D.K.value.x = D.A.value === D.B.value ? 0 : D.tile / N2; if (D.tile >= N2) { D.A.value = D.rt[D.i].texture; D.K.value.y = D.at[D.i]; D.i = D.w; D.B.value = D.rt[D.i].texture; D.K.value.x = 0; D.K.value.z = D.at[D.i]; D.tile = 0; }
}

/* ------------------------------------------------------------------ the tile ------------------------------------------------------------------
   512 x 512, repeats without a seam, mip-mapped. r: cloud, round lumps on slow hills, spread evenly over 0..1 (so "how much of the sky" is a plain threshold)   g: fine lumps for the edges   b: fibres   a: slow hills alone */
let TEX = null, busy = null;
const N = 512;
function lattice(P, s) { const a = new Float32Array(P * P * 2); let q = (s * 2654435761) >>> 0; for (let i = 0; i < P * P; i++) { q ^= q << 13; q >>>= 0; q ^= q >>> 17; q ^= q << 5; q >>>= 0; const t = q / 4294967296 * 6.2832; a[i * 2] = Math.cos(t); a[i * 2 + 1] = Math.sin(t); } return a; }
/** adds gradient noise with Px by Py cells to f, row by row */
function* grad(f, Px, Py, s, k) {
  const A = lattice(Math.max(Px, Py), s), M = Math.max(Px, Py), xi = new Int32Array(N), xf = new Float32Array(N), xs = new Float32Array(N); for (let i = 0; i < N; i++) { const x = i / N * Px; xi[i] = Math.floor(x); xf[i] = x - xi[i]; const a = xf[i]; xs[i] = a * a * a * (a * (a * 6 - 15) + 10); }
  for (let j = 0; j < N; j++) { const y = j / N * Py, Y = Math.floor(y), b = y - Y, t = b * b * b * (b * (b * 6 - 15) + 10), r0 = Y * M, r1 = ((Y + 1) % Py) * M;
    for (let i = 0; i < N; i++) { const X = xi[i], X1 = X + 1 === Px ? 0 : X + 1, a = xf[i], p = (r0 + X) * 2, q = (r0 + X1) * 2, u = (r1 + X) * 2, v = (r1 + X1) * 2, w = xs[i], e = A[p] * a + A[p + 1] * b, g = A[q] * (a - 1) + A[q + 1] * b, h = A[u] * a + A[u + 1] * (b - 1), l = A[v] * (a - 1) + A[v + 1] * (b - 1), m = e + (g - e) * w; f[j * N + i] += k * (m + (h + (l - h) * w - m) * t); }
    if ((j & 63) === 63) yield; }
}
/** adds round lumps: 1 at the middle of each of about P * P scattered points, 0 a cell away */
function* cells(f, P, s, k) {
  const d = new Float32Array(N * N).fill(1), c = N / P, R = Math.ceil(c * 1.05); let q = (s * 40503 + 7) >>> 0; const rnd = () => { q ^= q << 13; q >>>= 0; q ^= q >>> 17; q ^= q << 5; q >>>= 0; return q / 4294967296; };
  for (let b = 0; b < P; b++) { for (let a = 0; a < P; a++) { const x = (a + rnd()) * c, y = (b + rnd()) * c, X = Math.round(x), Y = Math.round(y); for (let j = -R; j <= R; j++) { const dy = (Y + j - y) / c, o = ((Y + j) & (N - 1)) * N; for (let i = -R; i <= R; i++) { const dx = (X + i - x) / c, e = dx * dx + dy * dy, n = o + ((X + i) & (N - 1)); if (e < d[n]) d[n] = e; } } } if (b % 8 === 7) yield; }
  for (let i = 0; i < f.length; i++) f[i] += k * (1 - Math.sqrt(d[i]));
}
/** spreads the values evenly over 0..1 */
function even(f) { const s = Float32Array.from({ length: 4096 }, (_, i) => f[(i * 2654435761 >>> 0) % f.length]).sort(), g = new Float32Array(1025); const a = s[0], b = s[4095]; let j = 0; for (let i = 0; i <= 1024; i++) { const v = a + (b - a) * i / 1024; while (j < 4095 && s[j] < v) j++; g[i] = j / 4095; } for (let i = 0; i < f.length; i++) { const t = Math.max(0, Math.min(1023.99, (f[i] - a) / (b - a) * 1024)), n = t | 0; f[i] = g[n] + (g[n + 1] - g[n]) * (t - n); } }
function* make() {
  const F = () => new Float32Array(N * N), r = F(), g = F(), b = F(), a = F();
  yield* grad(a, 3, 3, 11, 1); yield* grad(a, 7, 7, 12, 0.5); yield* grad(a, 15, 15, 13, 0.25);
  yield* grad(r, 5, 5, 21, 1.15); yield* grad(r, 11, 11, 22, 0.55); yield* cells(r, 11, 23, 0.42); yield* cells(r, 23, 24, 0.27); yield* cells(r, 47, 25, 0.15); yield* cells(r, 97, 26, 0.075);
  yield* cells(g, 16, 31, 0.5); yield* cells(g, 37, 32, 0.3); yield* cells(g, 79, 33, 0.2);
  yield* grad(b, 3, 9, 41, 1); yield* grad(b, 5, 29, 42, 0.6); yield* grad(b, 9, 71, 43, 0.4); yield* grad(b, 13, 151, 44, 0.25);
  even(r); yield; even(g); yield; even(b); yield; even(a); const D = new Uint8Array(N * N * 4); for (let i = 0; i < N * N; i++) { D[i * 4] = r[i] * 255; D[i * 4 + 1] = g[i] * 255; D[i * 4 + 2] = b[i] * 255; D[i * 4 + 3] = a[i] * 255; }
  const t = new THREE.DataTexture(D, N, N, THREE.RGBAFormat); t.wrapS = t.wrapT = THREE.RepeatWrapping; t.minFilter = THREE.LinearMipmapLinearFilter; t.magFilter = THREE.LinearFilter; t.generateMipmaps = true; t.needsUpdate = true; t.userData.shared = true; TEX = t;
}
/** generator, in slices of a few ms; made once per page, shared by every world, never thrown away */
export function* skySheet() { while (!TEX) { if (!busy) busy = make(); const q = busy.next(); if (q.done) busy = null; if (!TEX) yield; } return TEX; }
/** the defines of the sky's program. lite: low and phones */
export const skyDefines = (lite) => (lite ? { DM_SKYL: 1 } : {});
